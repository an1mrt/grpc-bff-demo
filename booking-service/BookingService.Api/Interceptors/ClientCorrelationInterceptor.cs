using Grpc.Core;
using Grpc.Core.Interceptors;

namespace BookingService.Api.Interceptors;

/// <summary>
/// Outgoing gRPC client interceptor that attaches x-correlation-id and x-caller-service
/// metadata when booking-service calls order-service.
/// </summary>
public sealed class ClientCorrelationInterceptor : Interceptor
{
    public override AsyncUnaryCall<TResponse> AsyncUnaryCall<TRequest, TResponse>(
        TRequest request,
        ClientInterceptorContext<TRequest, TResponse> context,
        AsyncUnaryCallContinuation<TRequest, TResponse> continuation)
    {
        var headers = context.Options.Headers ?? new Metadata();
        var clonedHeaders = new Metadata();
        foreach (var entry in headers)
        {
            clonedHeaders.Add(entry);
        }

        if (!string.IsNullOrWhiteSpace(CorrelationContext.CorrelationId) &&
            clonedHeaders.GetValue(CorrelationContext.CorrelationIdHeader) is null)
        {
            clonedHeaders.Add(CorrelationContext.CorrelationIdHeader, CorrelationContext.CorrelationId);
        }

        clonedHeaders.Add(CorrelationContext.CallerServiceHeader, "booking-service");

        var newOptions = context.Options.WithHeaders(clonedHeaders);
        var newContext = new ClientInterceptorContext<TRequest, TResponse>(
            context.Method, context.Host, newOptions);

        return continuation(request, newContext);
    }
}
