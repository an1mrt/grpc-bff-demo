using Grpc.Core;
using Microsoft.AspNetCore.Mvc;

namespace BffGateway.Api.Middleware;

/// <summary>
/// Translates internal gRPC RpcExceptions into client-friendly HTTP ProblemDetails responses.
/// </summary>
public sealed class GrpcExceptionMiddleware(RequestDelegate next, ILogger<GrpcExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (RpcException ex)
        {
            var correlationId = context.Items[CorrelationIdMiddleware.ItemKey]?.ToString() ?? "none";

            var (httpStatus, title) = ex.StatusCode switch
            {
                StatusCode.InvalidArgument => (StatusCodes.Status400BadRequest, "Invalid Request"),
                StatusCode.NotFound => (StatusCodes.Status404NotFound, "Resource Not Found"),
                StatusCode.AlreadyExists => (StatusCodes.Status409Conflict, "Resource Already Exists"),
                StatusCode.FailedPrecondition => (StatusCodes.Status409Conflict, "Business Precondition Failed"),
                StatusCode.PermissionDenied => (StatusCodes.Status403Forbidden, "Forbidden"),
                StatusCode.Unauthenticated => (StatusCodes.Status401Unauthorized, "Unauthorized"),
                StatusCode.DeadlineExceeded => (StatusCodes.Status504GatewayTimeout, "Backend Service Timeout"),
                StatusCode.Unavailable => (StatusCodes.Status503ServiceUnavailable, "Backend Service Unavailable"),
                _ => (StatusCodes.Status502BadGateway, "Backend gRPC Error")
            };

            logger.LogWarning(
                "[bff-gateway] Mapped gRPC {GrpcStatus} -> HTTP {HttpStatus}: {Detail} | CorrelationId={CorrelationId}",
                ex.StatusCode, httpStatus, ex.Status.Detail, correlationId);

            context.Response.StatusCode = httpStatus;
            context.Response.ContentType = "application/problem+json";

            var problem = new ProblemDetails
            {
                Status = httpStatus,
                Title = title,
                Detail = ex.Status.Detail,
                Instance = context.Request.Path
            };
            problem.Extensions["grpcStatusCode"] = ex.StatusCode.ToString();
            problem.Extensions["correlationId"] = correlationId;

            await context.Response.WriteAsJsonAsync(problem);
        }
    }
}
