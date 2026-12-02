namespace BookingService.Api.Interceptors;

/// <summary>
/// Ambient async-local holder for propagating correlation IDs from incoming
/// gRPC server calls to outgoing service-to-service gRPC calls to order-service.
/// </summary>
public static class CorrelationContext
{
    public const string CorrelationIdHeader = "x-correlation-id";
    public const string CallerServiceHeader = "x-caller-service";

    private static readonly AsyncLocal<string?> CurrentId = new();

    public static string? CorrelationId
    {
        get => CurrentId.Value;
        set => CurrentId.Value = value;
    }
}
