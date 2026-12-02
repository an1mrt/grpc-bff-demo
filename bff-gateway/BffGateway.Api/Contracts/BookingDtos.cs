using Contracts.Booking.V1;

namespace BffGateway.Api.Contracts;

public sealed record CreateBookingBody(
    string CustomerName,
    string Origin,
    string Destination,
    bool AutoConfirm = false);

public sealed record BookingDto(
    string BookingId,
    string CustomerName,
    string Origin,
    string Destination,
    string Status,
    DateTime CreatedAtUtc);

/// <summary>
/// Aggregated BFF response tailored for the frontend screen:
/// merges Booking details (booking-service) + Orders list &amp; total (order-service).
/// </summary>
public sealed record BookingSummaryDto(
    BookingDto Booking,
    IReadOnlyList<OrderDto> Orders,
    int OrderCount,
    double TotalActiveOrderAmount);

public sealed record CancelBookingResultDto(
    BookingDto Booking,
    int CancelledOrdersCount);

public static class BookingMappings
{
    public static BookingDto ToDto(this Booking proto) => new(
        proto.BookingId,
        proto.CustomerName,
        proto.Origin,
        proto.Destination,
        proto.Status switch
        {
            BookingStatus.Pending => "PENDING",
            BookingStatus.Confirmed => "CONFIRMED",
            BookingStatus.Cancelled => "CANCELLED",
            _ => "UNSPECIFIED"
        },
        proto.CreatedAt?.ToDateTime() ?? DateTime.MinValue);

    public static BookingStatus ParseStatusFilter(string? status) =>
        status?.Trim().ToUpperInvariant() switch
        {
            "PENDING" => BookingStatus.Pending,
            "CONFIRMED" => BookingStatus.Confirmed,
            "CANCELLED" => BookingStatus.Cancelled,
            _ => BookingStatus.Unspecified
        };
}
