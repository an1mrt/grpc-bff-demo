using System.Collections.Concurrent;
using Contracts.Booking.V1;
using Google.Protobuf.WellKnownTypes;

namespace BookingService.Api.Data;

public sealed class InMemoryBookingStore
{
    private readonly ConcurrentDictionary<string, Booking> _bookings = new(StringComparer.OrdinalIgnoreCase);
    private int _sequence = 1003;

    public InMemoryBookingStore()
    {
        Seed(new Booking
        {
            BookingId = "BKG-1001",
            CustomerName = "PT Meratus Line",
            Origin = "SUB",
            Destination = "JKT",
            Status = BookingStatus.Confirmed,
            CreatedAt = Timestamp.FromDateTime(DateTime.UtcNow.AddDays(-2))
        });

        Seed(new Booking
        {
            BookingId = "BKG-1002",
            CustomerName = "PT Nusantara Logistics",
            Origin = "JKT",
            Destination = "SBY",
            Status = BookingStatus.Pending,
            CreatedAt = Timestamp.FromDateTime(DateTime.UtcNow.AddDays(-1))
        });

        Seed(new Booking
        {
            BookingId = "BKG-1003",
            CustomerName = "CV Samudra Jaya",
            Origin = "SUB",
            Destination = "MKS",
            Status = BookingStatus.Cancelled,
            CreatedAt = Timestamp.FromDateTime(DateTime.UtcNow.AddHours(-6))
        });
    }

    private void Seed(Booking booking) => _bookings[booking.BookingId] = booking;

    public Booking Create(string customerName, string origin, string destination, bool autoConfirm)
    {
        var id = $"BKG-{Interlocked.Increment(ref _sequence)}";
        var booking = new Booking
        {
            BookingId = id,
            CustomerName = customerName.Trim(),
            Origin = origin.Trim().ToUpperInvariant(),
            Destination = destination.Trim().ToUpperInvariant(),
            Status = autoConfirm ? BookingStatus.Confirmed : BookingStatus.Pending,
            CreatedAt = Timestamp.FromDateTime(DateTime.UtcNow)
        };

        _bookings[id] = booking;
        return booking.Clone();
    }

    public Booking? GetById(string bookingId) =>
        _bookings.TryGetValue(bookingId, out var booking) ? booking.Clone() : null;

    public IReadOnlyList<Booking> List(BookingStatus statusFilter)
    {
        var query = _bookings.Values.AsEnumerable();
        if (statusFilter != BookingStatus.Unspecified)
        {
            query = query.Where(b => b.Status == statusFilter);
        }

        return query
            .OrderBy(b => b.BookingId, StringComparer.OrdinalIgnoreCase)
            .Select(b => b.Clone())
            .ToList();
    }

    public Booking? Confirm(string bookingId)
    {
        if (!_bookings.TryGetValue(bookingId, out var existing))
        {
            return null;
        }

        if (existing.Status == BookingStatus.Cancelled)
        {
            throw new InvalidOperationException($"Booking '{bookingId}' is already CANCELLED and cannot be confirmed.");
        }

        var updated = existing.Clone();
        updated.Status = BookingStatus.Confirmed;
        _bookings[bookingId] = updated;
        return updated.Clone();
    }

    public Booking? Cancel(string bookingId)
    {
        if (!_bookings.TryGetValue(bookingId, out var existing))
        {
            return null;
        }

        if (existing.Status == BookingStatus.Cancelled)
        {
            throw new InvalidOperationException($"Booking '{bookingId}' is already CANCELLED.");
        }

        var updated = existing.Clone();
        updated.Status = BookingStatus.Cancelled;
        _bookings[bookingId] = updated;
        return updated.Clone();
    }
}
