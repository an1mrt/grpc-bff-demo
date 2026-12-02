using Contracts.Booking.V1;
using Contracts.Order.V1;
using Grpc.Core;
using OrderService.Api.Data;

namespace OrderService.Api.Services;

public sealed class OrderGrpcService(
    InMemoryOrderStore store,
    BookingService.BookingServiceClient bookingClient,
    ILogger<OrderGrpcService> logger)
    : Contracts.Order.V1.OrderService.OrderServiceBase
{
    public override async Task<OrderResponse> CreateOrder(CreateOrderRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.BookingId))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "booking_id is required."));
        }

        if (string.IsNullOrWhiteSpace(request.ItemName))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "item_name is required."));
        }

        if (request.Quantity <= 0 || request.UnitPrice <= 0)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "quantity and unit_price must be greater than zero."));
        }

        // SERVICE-TO-SERVICE gRPC CALL:
        // Validate the booking with booking-service before creating the order.
        logger.LogInformation(
            "[order-service] Calling booking-service.ValidateBooking for BookingId={BookingId} via gRPC...",
            request.BookingId);

        var validation = await bookingClient.ValidateBookingAsync(
            new ValidateBookingRequest { BookingId = request.BookingId },
            deadline: DateTime.UtcNow.AddSeconds(5),
            cancellationToken: context.CancellationToken);

        if (!validation.IsValid)
        {
            var statusCode = validation.Booking is null
                ? StatusCode.NotFound
                : StatusCode.FailedPrecondition;

            throw new RpcException(new Status(statusCode, validation.Reason));
        }

        var order = store.Create(
            validation.Booking.BookingId,
            validation.Booking.CustomerName,
            request.ItemName,
            request.Quantity,
            request.UnitPrice);

        return new OrderResponse { Order = order };
    }

    public override Task<OrderResponse> GetOrder(GetOrderRequest request, ServerCallContext context)
    {
        var order = store.GetById(request.OrderId);
        if (order is null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"Order '{request.OrderId}' was not found."));
        }

        return Task.FromResult(new OrderResponse { Order = order });
    }

    public override Task<GetOrdersByBookingResponse> GetOrdersByBooking(
        GetOrdersByBookingRequest request,
        ServerCallContext context)
    {
        var orders = store.GetByBookingId(request.BookingId);
        var response = new GetOrdersByBookingResponse
        {
            TotalOrderAmount = Math.Round(
                orders.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => o.TotalAmount), 2)
        };
        response.Orders.AddRange(orders);

        return Task.FromResult(response);
    }

    public override Task<OrderResponse> CancelOrder(CancelOrderRequest request, ServerCallContext context)
    {
        try
        {
            var cancelled = store.Cancel(request.OrderId);
            if (cancelled is null)
            {
                throw new RpcException(new Status(StatusCode.NotFound, $"Order '{request.OrderId}' was not found."));
            }

            return Task.FromResult(new OrderResponse { Order = cancelled });
        }
        catch (InvalidOperationException ex)
        {
            throw new RpcException(new Status(StatusCode.FailedPrecondition, ex.Message));
        }
    }

    public override Task<CancelOrdersByBookingResponse> CancelOrdersByBooking(
        CancelOrdersByBookingRequest request,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.BookingId))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "booking_id is required."));
        }

        var cancelledIds = store.CancelByBookingId(request.BookingId);
        logger.LogInformation(
            "[order-service] Cascade-cancelled {Count} active order(s) for BookingId={BookingId}",
            cancelledIds.Count, request.BookingId);

        var response = new CancelOrdersByBookingResponse
        {
            CancelledCount = cancelledIds.Count
        };
        response.CancelledOrderIds.AddRange(cancelledIds);

        return Task.FromResult(response);
    }
}
