using System.Diagnostics;
using Grpc.Core;
using Grpc.Core.Interceptors;

namespace BookingService.Api.Interceptors;

/// <summary>
/// Server-side gRPC interceptor that extracts x-correlation-id from incoming
/// gRPC metadata headers and logs request latency and outcome.
/// </summary>
public sealed class CorrelationLoggingInterceptor(ILogger<CorrelationLoggingInterceptor> logger) : Interceptor
{
    public const string CorrelationIdHeader = "x-correlation-id";

    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        var correlationId = context.RequestHeaders.GetValue(CorrelationIdHeader)
            ?? Guid.NewGuid().ToString("N")[..8];
        var caller = context.RequestHeaders.GetValue("x-caller-service") ?? "unknown";

        CorrelationContext.CorrelationId = correlationId;
        var sw = Stopwatch.StartNew();

        logger.LogInformation(
            "[booking-service] --> gRPC {Method} | Caller={Caller} | CorrelationId={CorrelationId}",
            context.Method, caller, correlationId);

        try
        {
            var response = await continuation(request, context);
            sw.Stop();

            logger.LogInformation(
                "[booking-service] <-- gRPC {Method} OK ({ElapsedMs}ms) | CorrelationId={CorrelationId}",
                context.Method, sw.ElapsedMilliseconds, correlationId);

            return response;
        }
        catch (RpcException ex)
        {
            sw.Stop();
            logger.LogWarning(
                "[booking-service] <-- gRPC {Method} FAILED {StatusCode}: {Detail} ({ElapsedMs}ms) | CorrelationId={CorrelationId}",
                context.Method, ex.StatusCode, ex.Status.Detail, sw.ElapsedMilliseconds, correlationId);
            throw;
        }
        finally
        {
            CorrelationContext.CorrelationId = null;
        }
    }
}
