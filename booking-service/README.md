# booking-service

Internal **.NET 10 gRPC microservice** responsible for managing Bookings and validating booking eligibility for downstream services (such as `order-service`).

- **Protocol**: gRPC over HTTP/2 (`http://localhost:5001`)
- **Server Contract**: `booking/v1/booking.proto` (`GrpcServices="Server"`)
- **Client Contract**: `order/v1/order.proto` (`GrpcServices="Client"`) — calls `order-service` (`:5002`) during `CancelBooking` to guard against or cascade-cancel active orders
- **gRPC Reflection**: Enabled (inspectable with Postman or `grpcurl`)

## Run Locally

```bash
cd BookingService.Api
dotnet run
```

## Seeded Sample Data

| Booking ID | Customer | Route | Status |
|---|---|---|---|
| `BKG-1001` | PT Meratus Line | SUB -> JKT | `CONFIRMED` *(ready for orders)* |
| `BKG-1002` | PT Nusantara Logistics | JKT -> SBY | `PENDING` *(triggers 409 when ordering)* |
| `BKG-1003` | CV Samudra Jaya | SUB -> MKS | `CANCELLED` *(triggers 409 when ordering)* |
