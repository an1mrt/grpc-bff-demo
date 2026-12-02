$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

Write-Host "Starting booking-service (gRPC :5001), order-service (gRPC :5002), and bff-gateway (REST :5000)..." -ForegroundColor Cyan

Start-Process powershell -ArgumentList @(
    "-NoProfile",
    "-NoExit",
    "-Command",
    "`$Host.UI.RawUI.WindowTitle = 'booking-service (gRPC :5001)'; dotnet run --project '$root\booking-service\BookingService.Api'"
)

Start-Process powershell -ArgumentList @(
    "-NoProfile",
    "-NoExit",
    "-Command",
    "`$Host.UI.RawUI.WindowTitle = 'order-service (gRPC :5002)'; dotnet run --project '$root\order-service\OrderService.Api'"
)

Start-Sleep -Seconds 2

Start-Process powershell -ArgumentList @(
    "-NoProfile",
    "-NoExit",
    "-Command",
    "`$Host.UI.RawUI.WindowTitle = 'bff-gateway (REST :5000)'; dotnet run --project '$root\bff-gateway\BffGateway.Api'"
)

Write-Host ""
Write-Host "All 3 services launched!" -ForegroundColor Green
Write-Host "  Swagger UI:      http://localhost:5000/swagger" -ForegroundColor Yellow
Write-Host "  Booking gRPC:    http://localhost:5001" -ForegroundColor Gray
Write-Host "  Order gRPC:      http://localhost:5002" -ForegroundColor Gray
