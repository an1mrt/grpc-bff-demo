using BookingService.Api.Data;
using BookingService.Api.Interceptors;
using BookingService.Api.Services;
using Contracts.Order.V1;
using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);

// Configure Kestrel explicitly for HTTP/2 cleartext (h2c) on port 5001 for frictionless local demos.
// In production, enable TLS / mTLS or terminate via a service mesh (Istio/Linkerd/Envoy).
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5001, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

builder.Services.AddSingleton<InMemoryBookingStore>();
builder.Services.AddSingleton<ClientCorrelationInterceptor>();
builder.Services.AddGrpc(options =>
{
    options.Interceptors.Add<CorrelationLoggingInterceptor>();
});
builder.Services.AddGrpcReflection();

// Typed gRPC client for service-to-service calls to order-service
var orderServiceUrl = builder.Configuration["GrpcClients:OrderServiceUrl"] ?? "http://localhost:5002";
builder.Services
    .AddGrpcClient<OrderService.OrderServiceClient>(options =>
    {
        options.Address = new Uri(orderServiceUrl);
    })
    .AddInterceptor<ClientCorrelationInterceptor>();

var app = builder.Build();

app.MapGrpcService<BookingGrpcService>();
app.MapGrpcReflectionService();

app.Logger.LogInformation(
    "booking-service (gRPC HTTP/2) listening on http://localhost:5001 | order-service -> {OrderUrl}",
    orderServiceUrl);
app.Run();
