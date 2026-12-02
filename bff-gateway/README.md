# bff-gateway

**.NET 10 Backend-for-Frontend (BFF)** exposing a client-friendly **REST / JSON API** with Swagger UI while communicating with internal backend microservices (`booking-service` and `order-service`) strictly over **gRPC (HTTP/2 + Protobuf)**.

- **Client Protocol**: REST / JSON (`http://localhost:5000`, Swagger UI at `http://localhost:5000/swagger`)
- **Backend Protocol**: gRPC (`booking-service:5001`, `order-service:5002`)
- **Contracts**: `booking/v1/booking.proto` & `order/v1/order.proto` (`GrpcServices="Client"`)

## REST Endpoints

| Method | Path | Backend gRPC Call(s) |
|---|---|---|
| `GET` | `/api/bookings?status=...` | `BookingService.ListBookings` |
| `POST` | `/api/bookings` | `BookingService.CreateBooking` |
| `GET` | `/api/bookings/{id}` | `BookingService.GetBooking` |
| `POST` | `/api/bookings/{id}/confirm` | `BookingService.ConfirmBooking` |
| `DELETE` | `/api/bookings/{id}?force=false\|true` | `BookingService.CancelBooking` *(calls `OrderService.GetOrdersByBooking` / `CancelOrdersByBooking`)* |
| `GET` | `/api/bookings/{id}/summary` | **Parallel**: `BookingService.GetBooking` + `OrderService.GetOrdersByBooking` |
| `POST` | `/api/orders` | `OrderService.CreateOrder` *(which calls `BookingService.ValidateBooking`)* |
| `GET` | `/api/orders/{id}` | `OrderService.GetOrder` |
| `DELETE` | `/api/orders/{id}` | `OrderService.CancelOrder` |

## Run Locally

```bash
cd BffGateway.Api
dotnet run
```
