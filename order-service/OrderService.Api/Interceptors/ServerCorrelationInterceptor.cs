using System.Diagnostics;
using Grpc.Core;
using Grpc.Core.Interceptors;

namespace OrderService.Api.Interceptors;

public sealed class ServerCorrelationInterceptor(ILogger<ServerCorrelationInterceptor> logger) : Interceptor
{
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        var correlationId = context.RequestHeaders.GetValue(CorrelationContext.CorrelationIdHeader)
            ?? Guid.NewGuid().ToString("N")[..8];
        var caller = context.RequestHeaders.GetValue(CorrelationContext.CallerServiceHeader) ?? "unknown";

        CorrelationContext.CorrelationId = correlationId;
        var sw = Stopwatch.StartNew();

        logger.LogInformation(
            "[order-service] --> gRPC {Method} | Caller={Caller} | CorrelationId={CorrelationId}",
            context.Method, caller, correlationId);

        try
        {
            var response = await continuation(request, context);
            sw.Stop();

            logger.LogInformation(
                "[order-service] <-- gRPC {Method} OK ({ElapsedMs}ms) | CorrelationId={CorrelationId}",
                context.Method, sw.ElapsedMilliseconds, correlationId);

            return response;
        }
        catch (RpcException ex)
        {
            sw.Stop();
            logger.LogWarning(
                "[order-service] <-- gRPC {Method} FAILED {StatusCode}: {Detail} ({ElapsedMs}ms) | CorrelationId={CorrelationId}",
                context.Method, ex.StatusCode, ex.Status.Detail, sw.ElapsedMilliseconds, correlationId);
            throw;
        }
        finally
        {
            CorrelationContext.CorrelationId = null;
        }
    }
}
