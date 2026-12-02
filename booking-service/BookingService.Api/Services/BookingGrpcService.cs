using BookingService.Api.Data;
using Contracts.Booking.V1;
using Contracts.Order.V1;
using Grpc.Core;

namespace BookingService.Api.Services;

public sealed class BookingGrpcService(
    InMemoryBookingStore store,
    OrderService.OrderServiceClient orderClient,
    ILogger<BookingGrpcService> logger)
    : Contracts.Booking.V1.BookingService.BookingServiceBase
{
    public override Task<BookingResponse> CreateBooking(CreateBookingRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "customer_name is required."));
        }

        if (string.IsNullOrWhiteSpace(request.Origin) || string.IsNullOrWhiteSpace(request.Destination))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "origin and destination are required."));
        }

        var created = store.Create(request.CustomerName, request.Origin, request.Destination, request.AutoConfirm);
        return Task.FromResult(new BookingResponse { Booking = created });
    }

    public override Task<BookingResponse> GetBooking(GetBookingRequest request, ServerCallContext context)
    {
        var booking = store.GetById(request.BookingId);
        if (booking is null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"Booking '{request.BookingId}' was not found."));
        }

        return Task.FromResult(new BookingResponse { Booking = booking });
    }

    public override Task<ListBookingsResponse> ListBookings(ListBookingsRequest request, ServerCallContext context)
    {
        var bookings = store.List(request.StatusFilter);
        var response = new ListBookingsResponse();
        response.Bookings.AddRange(bookings);
        return Task.FromResult(response);
    }

    public override Task<BookingResponse> ConfirmBooking(ConfirmBookingRequest request, ServerCallContext context)
    {
        try
        {
            var confirmed = store.Confirm(request.BookingId);
            if (confirmed is null)
            {
                throw new RpcException(new Status(StatusCode.NotFound, $"Booking '{request.BookingId}' was not found."));
            }

            return Task.FromResult(new BookingResponse { Booking = confirmed });
        }
        catch (InvalidOperationException ex)
        {
            throw new RpcException(new Status(StatusCode.FailedPrecondition, ex.Message));
        }
    }

    public override Task<ValidateBookingResponse> ValidateBooking(ValidateBookingRequest request, ServerCallContext context)
    {
        var booking = store.GetById(request.BookingId);
        if (booking is null)
        {
            return Task.FromResult(new ValidateBookingResponse
            {
                IsValid = false,
                Reason = $"Booking '{request.BookingId}' does not exist."
            });
        }

        if (booking.Status != BookingStatus.Confirmed)
        {
            return Task.FromResult(new ValidateBookingResponse
            {
                IsValid = false,
                Reason = $"Booking '{request.BookingId}' is in status '{booking.Status}'. Only CONFIRMED bookings accept orders.",
                Booking = booking
            });
        }

        return Task.FromResult(new ValidateBookingResponse
        {
            IsValid = true,
            Reason = "Booking is confirmed and eligible for orders.",
            Booking = booking
        });
    }

    public override async Task<CancelBookingResponse> CancelBooking(
        CancelBookingRequest request,
        ServerCallContext context)
    {
        var existing = store.GetById(request.BookingId);
        if (existing is null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"Booking '{request.BookingId}' was not found."));
        }

        if (existing.Status == BookingStatus.Cancelled)
        {
            throw new RpcException(new Status(StatusCode.FailedPrecondition, $"Booking '{request.BookingId}' is already CANCELLED."));
        }

        // SERVICE-TO-SERVICE gRPC CALL (booking-service -> order-service):
        // Check if this booking still has active orders before cancelling.
        logger.LogInformation(
            "[booking-service] Calling order-service.GetOrdersByBooking for BookingId={BookingId} via gRPC...",
            request.BookingId);

        var ordersReply = await orderClient.GetOrdersByBookingAsync(
            new GetOrdersByBookingRequest { BookingId = request.BookingId },
            deadline: DateTime.UtcNow.AddSeconds(5),
            cancellationToken: context.CancellationToken);

        var activeOrdersCount = ordersReply.Orders.Count(o => o.Status == OrderStatus.Created);
        var cancelledOrdersCount = 0;

        if (activeOrdersCount > 0)
        {
            if (!request.ForceCancel)
            {
                throw new RpcException(new Status(
                    StatusCode.FailedPrecondition,
                    $"Cannot cancel booking '{request.BookingId}' because it has {activeOrdersCount} active order(s). Cancel them first or pass force=true."));
            }

            logger.LogInformation(
                "[booking-service] force_cancel=true: calling order-service.CancelOrdersByBooking for BookingId={BookingId} via gRPC...",
                request.BookingId);

            var cascadeReply = await orderClient.CancelOrdersByBookingAsync(
                new CancelOrdersByBookingRequest { BookingId = request.BookingId },
                deadline: DateTime.UtcNow.AddSeconds(5),
                cancellationToken: context.CancellationToken);

            cancelledOrdersCount = cascadeReply.CancelledCount;
        }

        var cancelled = store.Cancel(request.BookingId)!;
        return new CancelBookingResponse
        {
            Booking = cancelled,
            CancelledOrdersCount = cancelledOrdersCount
        };
    }
}
