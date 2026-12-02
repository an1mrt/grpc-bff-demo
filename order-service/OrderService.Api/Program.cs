using Contracts.Booking.V1;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using OrderService.Api.Data;
using OrderService.Api.Interceptors;
using OrderService.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Configure Kestrel explicitly for HTTP/2 cleartext (h2c) on port 5002.
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5002, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

builder.Services.AddSingleton<InMemoryOrderStore>();
builder.Services.AddSingleton<ClientCorrelationInterceptor>();

builder.Services.AddGrpc(options =>
{
    options.Interceptors.Add<ServerCorrelationInterceptor>();
});
builder.Services.AddGrpcReflection();

// Typed gRPC client for service-to-service calls to booking-service
var bookingServiceUrl = builder.Configuration["GrpcClients:BookingServiceUrl"] ?? "http://localhost:5001";
builder.Services
    .AddGrpcClient<BookingService.BookingServiceClient>(options =>
    {
        options.Address = new Uri(bookingServiceUrl);
    })
    .AddInterceptor<ClientCorrelationInterceptor>();

var app = builder.Build();

app.MapGrpcService<OrderGrpcService>();
app.MapGrpcReflectionService();

app.Logger.LogInformation(
    "order-service (gRPC HTTP/2) listening on http://localhost:5002 | booking-service -> {BookingUrl}",
    bookingServiceUrl);
app.Run();
