using BffGateway.Api.Contracts;
using Contracts.Order.V1;

namespace BffGateway.Api.Endpoints;

public static class OrderEndpoints
{
    private static readonly TimeSpan GrpcTimeout = TimeSpan.FromSeconds(5);

    public static RouteGroupBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/orders").WithTags("Orders");

        // Triggers: Client --REST--> BFF --gRPC--> order-service --gRPC--> booking-service
        group.MapPost("/", async (
            CreateOrderBody body,
            OrderService.OrderServiceClient orderClient,
            CancellationToken ct) =>
        {
            var reply = await orderClient.CreateOrderAsync(
                new CreateOrderRequest
                {
                    BookingId = body.BookingId ?? string.Empty,
                    ItemName = body.ItemName ?? string.Empty,
                    Quantity = body.Quantity,
                    UnitPrice = body.UnitPrice
                },
                deadline: DateTime.UtcNow.Add(GrpcTimeout),
                cancellationToken: ct);

            var dto = reply.Order.ToDto();
            return Results.Created($"/api/orders/{dto.OrderId}", dto);
        })
        .WithSummary("Create an order (BFF -> OrderService -> BookingService gRPC validation)");

        group.MapGet("/{orderId}", async (
            string orderId,
            OrderService.OrderServiceClient orderClient,
            CancellationToken ct) =>
        {
            var reply = await orderClient.GetOrderAsync(
                new GetOrderRequest { OrderId = orderId },
                deadline: DateTime.UtcNow.Add(GrpcTimeout),
                cancellationToken: ct);

            return Results.Ok(reply.Order.ToDto());
        })
        .WithSummary("Get an order by ID via OrderService gRPC");

        group.MapDelete("/{orderId}", async (
            string orderId,
            OrderService.OrderServiceClient orderClient,
            CancellationToken ct) =>
        {
            var reply = await orderClient.CancelOrderAsync(
                new CancelOrderRequest { OrderId = orderId },
                deadline: DateTime.UtcNow.Add(GrpcTimeout),
                cancellationToken: ct);

            return Results.Ok(reply.Order.ToDto());
        })
        .WithSummary("Cancel an order via OrderService gRPC");

        return group;
    }
}
