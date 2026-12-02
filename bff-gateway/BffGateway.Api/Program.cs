using BffGateway.Api.Endpoints;
using BffGateway.Api.Interceptors;
using BffGateway.Api.Middleware;
using Contracts.Booking.V1;
using Contracts.Order.V1;
using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5000, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http1;
    });
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "BFF Gateway (REST -> gRPC Demo)",
        Version = "v1",
        Description = "Client-facing REST BFF that communicates with booking-service and order-service over gRPC."
    });
});

builder.Services.AddTransient<ClientCorrelationInterceptor>();

var bookingUrl = builder.Configuration["GrpcClients:BookingServiceUrl"] ?? "http://localhost:5001";
var orderUrl = builder.Configuration["GrpcClients:OrderServiceUrl"] ?? "http://localhost:5002";

builder.Services
    .AddGrpcClient<BookingService.BookingServiceClient>(o => o.Address = new Uri(bookingUrl))
    .AddInterceptor<ClientCorrelationInterceptor>();

builder.Services
    .AddGrpcClient<OrderService.OrderServiceClient>(o => o.Address = new Uri(orderUrl))
    .AddInterceptor<ClientCorrelationInterceptor>();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GrpcExceptionMiddleware>();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "BFF Gateway v1");
    options.RoutePrefix = "swagger";
});

app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "bff-gateway" })).WithTags("Health");

app.MapBookingEndpoints();
app.MapOrderEndpoints();

app.Logger.LogInformation(
    "bff-gateway (REST) listening on http://localhost:5000 (Swagger: http://localhost:5000/swagger) | booking={BookingUrl}, order={OrderUrl}",
    bookingUrl, orderUrl);
app.Run();
