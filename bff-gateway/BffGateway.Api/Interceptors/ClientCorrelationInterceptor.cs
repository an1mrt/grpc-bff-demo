using BffGateway.Api.Middleware;
using Grpc.Core;
using Grpc.Core.Interceptors;

namespace BffGateway.Api.Interceptors;

/// <summary>
/// Attaches x-correlation-id and x-caller-service metadata to every outgoing
/// gRPC call from the BFF to backend microservices.
/// </summary>
public sealed class ClientCorrelationInterceptor(IHttpContextAccessor httpContextAccessor) : Interceptor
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

        var correlationId = httpContextAccessor.HttpContext?.Items[CorrelationIdMiddleware.ItemKey]?.ToString();
        if (!string.IsNullOrWhiteSpace(correlationId) && clonedHeaders.GetValue("x-correlation-id") is null)
        {
            clonedHeaders.Add("x-correlation-id", correlationId);
        }

        clonedHeaders.Add("x-caller-service", "bff-gateway");

        var newOptions = context.Options.WithHeaders(clonedHeaders);
        var newContext = new ClientInterceptorContext<TRequest, TResponse>(
            context.Method, context.Host, newOptions);

        return continuation(request, newContext);
    }
}
