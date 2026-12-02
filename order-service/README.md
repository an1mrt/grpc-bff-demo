# order-service

Internal **.NET 10 gRPC microservice** responsible for managing Orders.

Demonstrates **service-to-service gRPC**:
- Acts as a **gRPC Server** implementing `order/v1/order.proto` on `http://localhost:5002`
- Acts as a **gRPC Client** calling `booking-service` (`booking/v1/booking.proto`) on `http://localhost:5001` to validate bookings before creating orders, forwarding `x-correlation-id` metadata.

## Run Locally

```bash
cd OrderService.Api
dotnet run
```

## Seeded Sample Data

| Order ID | Booking ID | Item | Qty | Total | Status |
|---|---|---|---|---|---|
| `ORD-5001` | `BKG-1001` | 20ft Dry Container Slot | 2 | 1200.00 | `CREATED` |
| `ORD-5002` | `BKG-1001` | Port Handling & Seal Fee | 1 | 150.00 | `CREATED` |
