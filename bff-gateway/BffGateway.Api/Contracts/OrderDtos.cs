using Contracts.Order.V1;

namespace BffGateway.Api.Contracts;

public sealed record CreateOrderBody(
    string BookingId,
    string ItemName,
    int Quantity,
    double UnitPrice);

public sealed record OrderDto(
    string OrderId,
    string BookingId,
    string CustomerName,
    string ItemName,
    int Quantity,
    double UnitPrice,
    double TotalAmount,
    string Status,
    DateTime CreatedAtUtc);

public static class OrderMappings
{
    public static OrderDto ToDto(this Order proto) => new(
        proto.OrderId,
        proto.BookingId,
        proto.CustomerName,
        proto.ItemName,
        proto.Quantity,
        proto.UnitPrice,
        proto.TotalAmount,
        proto.Status switch
        {
            OrderStatus.Created => "CREATED",
            OrderStatus.Cancelled => "CANCELLED",
            _ => "UNSPECIFIED"
        },
        proto.CreatedAt?.ToDateTime() ?? DateTime.MinValue);
}
