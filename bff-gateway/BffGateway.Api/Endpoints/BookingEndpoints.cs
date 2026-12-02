using BffGateway.Api.Contracts;
using Contracts.Booking.V1;
using Contracts.Order.V1;

namespace BffGateway.Api.Endpoints;

public static class BookingEndpoints
{
    private static readonly TimeSpan GrpcTimeout = TimeSpan.FromSeconds(5);

    public static RouteGroupBuilder MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/bookings").WithTags("Bookings");

        group.MapGet("/", async (
            string? status,
            BookingService.BookingServiceClient bookingClient,
            CancellationToken ct) =>
        {
            var reply = await bookingClient.ListBookingsAsync(
                new ListBookingsRequest { StatusFilter = BookingMappings.ParseStatusFilter(status) },
                deadline: DateTime.UtcNow.Add(GrpcTimeout),
                cancellationToken: ct);

            return Results.Ok(reply.Bookings.Select(b => b.ToDto()));
        })
        .WithSummary("List all bookings (optional ?status=PENDING|CONFIRMED|CANCELLED)");

        group.MapPost("/", async (
            CreateBookingBody body,
            BookingService.BookingServiceClient bookingClient,
            CancellationToken ct) =>
        {
            var reply = await bookingClient.CreateBookingAsync(
                new CreateBookingRequest
                {
                    CustomerName = body.CustomerName ?? string.Empty,
                    Origin = body.Origin ?? string.Empty,
                    Destination = body.Destination ?? string.Empty,
                    AutoConfirm = body.AutoConfirm
                },
                deadline: DateTime.UtcNow.Add(GrpcTimeout),
                cancellationToken: ct);

            var dto = reply.Booking.ToDto();
            return Results.Created($"/api/bookings/{dto.BookingId}", dto);
        })
        .WithSummary("Create a new booking via BookingService gRPC");

        group.MapGet("/{bookingId}", async (
            string bookingId,
            BookingService.BookingServiceClient bookingClient,
            CancellationToken ct) =>
        {
            var reply = await bookingClient.GetBookingAsync(
                new GetBookingRequest { BookingId = bookingId },
                deadline: DateTime.UtcNow.Add(GrpcTimeout),
                cancellationToken: ct);

            return Results.Ok(reply.Booking.ToDto());
        })
        .WithSummary("Get a booking by ID via BookingService gRPC");

        group.MapPost("/{bookingId}/confirm", async (
            string bookingId,
            BookingService.BookingServiceClient bookingClient,
            CancellationToken ct) =>
        {
            var reply = await bookingClient.ConfirmBookingAsync(
                new ConfirmBookingRequest { BookingId = bookingId },
                deadline: DateTime.UtcNow.Add(GrpcTimeout),
                cancellationToken: ct);

            return Results.Ok(reply.Booking.ToDto());
        })
        .WithSummary("Confirm a PENDING booking via BookingService gRPC");

        // BFF AGGREGATION PATTERN:
        // Calls booking-service and order-service IN PARALLEL over gRPC,
        // then merges both responses into a single client-ready JSON payload.
        group.MapGet("/{bookingId}/summary", async (
            string bookingId,
            BookingService.BookingServiceClient bookingClient,
            OrderService.OrderServiceClient orderClient,
            CancellationToken ct) =>
        {
            var deadline = DateTime.UtcNow.Add(GrpcTimeout);

            var bookingTask = bookingClient.GetBookingAsync(
                new GetBookingRequest { BookingId = bookingId },
                deadline: deadline,
                cancellationToken: ct).ResponseAsync;

            var ordersTask = orderClient.GetOrdersByBookingAsync(
                new GetOrdersByBookingRequest { BookingId = bookingId },
                deadline: deadline,
                cancellationToken: ct).ResponseAsync;

            await Task.WhenAll(bookingTask, ordersTask);

            var bookingReply = await bookingTask;
            var ordersReply = await ordersTask;
            var orders = ordersReply.Orders.Select(o => o.ToDto()).ToList();

            var summary = new BookingSummaryDto(
                Booking: bookingReply.Booking.ToDto(),
                Orders: orders,
                OrderCount: orders.Count,
                TotalActiveOrderAmount: ordersReply.TotalOrderAmount);

            return Results.Ok(summary);
        })
        .WithSummary("BFF Aggregation: fetches Booking + Orders in parallel over gRPC");

        // Triggers: Client --REST--> BFF --gRPC--> booking-service --gRPC--> order-service
        group.MapDelete("/{bookingId}", async (
            string bookingId,
            BookingService.BookingServiceClient bookingClient,
            CancellationToken ct,
            bool force = false) =>
        {
            var reply = await bookingClient.CancelBookingAsync(
                new CancelBookingRequest
                {
                    BookingId = bookingId,
                    ForceCancel = force
                },
                deadline: DateTime.UtcNow.Add(GrpcTimeout),
                cancellationToken: ct);

            return Results.Ok(new CancelBookingResultDto(
                reply.Booking.ToDto(),
                reply.CancelledOrdersCount));
        })
        .WithSummary("Cancel a booking (BFF -> BookingService -> OrderService gRPC check/cascade; pass ?force=true to cascade-cancel orders)");

        return group;
    }
}
