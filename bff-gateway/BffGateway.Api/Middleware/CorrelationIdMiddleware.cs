namespace BffGateway.Api.Middleware;

/// <summary>
/// Ensures every incoming REST request has a correlation ID, echoes it in the
/// HTTP response header, and stores it on HttpContext for gRPC propagation.
/// </summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-Id";
    public const string ItemKey = "CorrelationId";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[HeaderName].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            correlationId = Guid.NewGuid().ToString("N")[..12];
        }

        context.Items[ItemKey] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        logger.LogInformation(
            "[bff-gateway] --> REST {Method} {Path} | CorrelationId={CorrelationId}",
            context.Request.Method, context.Request.Path, correlationId);

        await next(context);
    }
}
