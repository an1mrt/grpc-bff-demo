using System.Collections.Concurrent;
using Contracts.Order.V1;
using Google.Protobuf.WellKnownTypes;

namespace OrderService.Api.Data;

public sealed class InMemoryOrderStore
{
    private readonly ConcurrentDictionary<string, Order> _orders = new(StringComparer.OrdinalIgnoreCase);
    private int _sequence = 5002;

    public InMemoryOrderStore()
    {
        Seed(new Order
        {
            OrderId = "ORD-5001",
            BookingId = "BKG-1001",
            CustomerName = "PT Meratus Line",
            ItemName = "20ft Dry Container Slot",
            Quantity = 2,
            UnitPrice = 600.00,
            TotalAmount = 1200.00,
            Status = OrderStatus.Created,
            CreatedAt = Timestamp.FromDateTime(DateTime.UtcNow.AddDays(-1))
        });

        Seed(new Order
        {
            OrderId = "ORD-5002",
            BookingId = "BKG-1001",
            CustomerName = "PT Meratus Line",
            ItemName = "Port Handling & Seal Fee",
            Quantity = 1,
            UnitPrice = 150.00,
            TotalAmount = 150.00,
            Status = OrderStatus.Created,
            CreatedAt = Timestamp.FromDateTime(DateTime.UtcNow.AddHours(-12))
        });
    }

    private void Seed(Order order) => _orders[order.OrderId] = order;

    public Order Create(string bookingId, string customerName, string itemName, int quantity, double unitPrice)
    {
        var id = $"ORD-{Interlocked.Increment(ref _sequence)}";
        var order = new Order
        {
            OrderId = id,
            BookingId = bookingId.Trim().ToUpperInvariant(),
            CustomerName = customerName,
            ItemName = itemName.Trim(),
            Quantity = quantity,
            UnitPrice = unitPrice,
            TotalAmount = Math.Round(quantity * unitPrice, 2),
            Status = OrderStatus.Created,
            CreatedAt = Timestamp.FromDateTime(DateTime.UtcNow)
        };

        _orders[id] = order;
        return order.Clone();
    }

    public Order? GetById(string orderId) =>
        _orders.TryGetValue(orderId, out var order) ? order.Clone() : null;

    public IReadOnlyList<Order> GetByBookingId(string bookingId) =>
        _orders.Values
            .Where(o => string.Equals(o.BookingId, bookingId, StringComparison.OrdinalIgnoreCase))
            .OrderBy(o => o.OrderId, StringComparer.OrdinalIgnoreCase)
            .Select(o => o.Clone())
            .ToList();

    public Order? Cancel(string orderId)
    {
        if (!_orders.TryGetValue(orderId, out var existing))
        {
            return null;
        }

        if (existing.Status == OrderStatus.Cancelled)
        {
            throw new InvalidOperationException($"Order '{orderId}' is already CANCELLED.");
        }

        var updated = existing.Clone();
        updated.Status = OrderStatus.Cancelled;
        _orders[orderId] = updated;
        return updated.Clone();
    }

    public IReadOnlyList<string> CancelByBookingId(string bookingId)
    {
        var cancelledIds = new List<string>();
        foreach (var order in _orders.Values)
        {
            if (string.Equals(order.BookingId, bookingId, StringComparison.OrdinalIgnoreCase) &&
                order.Status != OrderStatus.Cancelled)
            {
                var updated = order.Clone();
                updated.Status = OrderStatus.Cancelled;
                _orders[order.OrderId] = updated;
                cancelledIds.Add(order.OrderId);
            }
        }

        cancelledIds.Sort(StringComparer.OrdinalIgnoreCase);
        return cancelledIds;
    }
}
