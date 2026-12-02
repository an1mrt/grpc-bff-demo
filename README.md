# REST BFF + gRPC Microservices Demo (.NET 10)

A hands-on 4-repository architecture example demonstrating:

> **Client (Vue / Mobile / Swagger) --[REST/JSON]--> BFF --[gRPC/Protobuf]--> Backend Services (Booking & Order)**, including **service-to-service gRPC** calls between backend services.

---

## Architecture

```mermaid
flowchart LR
    Client["Client (Web / Mobile / Swagger)"]
    BFF["bff-gateway\nREST API (:5000)\nHTTP/1.1 + JSON"]
    Booking["booking-service\ngRPC Server + Client (:5001)\nHTTP/2 + Protobuf"]
    Order["order-service\ngRPC Server + Client (:5002)\nHTTP/2 + Protobuf"]
    Proto["proto-contracts\nShared .proto Repo"]

    Client -->|"REST / JSON"| BFF
    BFF -->|"gRPC"| Booking
    BFF -->|"gRPC"| Order
    Order -->|"gRPC: ValidateBooking"| Booking
    Booking -->|"gRPC: GetOrders / CancelOrdersByBooking"| Order
    Proto -.->|"Client stubs"| BFF
    Proto -.->|"Server + Order Client stubs"| Booking
    Proto -.->|"Server + Booking Client stubs"| Order
```

## Why This Architecture?

| Layer | Protocol | Why? |
|---|---|---|
| **Client <-> BFF** | **REST / JSON** (HTTP/1.1 or HTTP/2) | Universal browser/mobile compatibility, easy debugging in DevTools, OpenAPI/Swagger docs, cacheable, frontend-friendly payloads. |
| **BFF <-> Backend** & **Backend <-> Backend** | **gRPC / Protobuf** (HTTP/2) | Strongly typed contract-first APIs, compact binary serialization, multiplexed HTTP/2 connections, built-in deadlines & cancellation, cross-language codegen. |
| **BFF Pattern** | Aggregation & Translation | Prevents chatty frontend calls (`GET /api/bookings/{id}/summary` fans out in parallel), decouples internal microservice schemas from UI contracts, centralizes auth & gRPC-to-HTTP error mapping. |

---

## Repositories

Each folder below is structured as its own independent repository (bundled together in this demo repo so your team can clone and run everything in one step):

1. **`proto-contracts/`** — Central `.proto` source of truth (`booking/v1/booking.proto`, `order/v1/order.proto`).
2. **`booking-service/`** — Internal gRPC service (`:5001`). Owns booking state and exposes `ValidateBooking` for internal callers.
3. **`order-service/`** — Internal gRPC service (`:5002`). Owns orders and calls `booking-service` over gRPC before creating an order.
4. **`bff-gateway/`** — Client-facing REST BFF (`:5000`, Swagger UI at `/swagger`). Translates REST <-> gRPC, aggregates responses, maps gRPC errors to HTTP `ProblemDetails`, and propagates `X-Correlation-Id`.

---

## Quick Start (Live Demo)

### Option 1: Launch All 3 Services in Separate Terminals (Recommended for Presentation)

From `C:\Users\ardi.nugraha\Documents\MRT\grpc-bff-demo`:
```powershell
.\start-all.ps1
```
Position the 3 terminal windows side by side so your team can watch the exact same `CorrelationId` flow across `bff-gateway` -> `order-service` -> `booking-service` in real time!

### Option 2: Run Manually in 3 Terminals

```powershell
# Terminal 1 - Booking Service (gRPC :5001)
dotnet run --project .\booking-service\BookingService.Api

# Terminal 2 - Order Service (gRPC :5002)
dotnet run --project .\order-service\OrderService.Api

# Terminal 3 - BFF Gateway (REST :5000)
dotnet run --project .\bff-gateway\BffGateway.Api
```

Then open Swagger UI at **http://localhost:5000/swagger** or run requests directly from **`demo-requests.http`**.

---

## Recommended 5-Minute Presentation Script

1. **Show `proto-contracts/`**: Open `booking.proto` and `order.proto`. Explain contract-first design and how `BookingService.Api.csproj`, `OrderService.Api.csproj`, and `BffGateway.Api.csproj` selectively generate `Server` vs `Client` stubs at build time.
2. **Run Scenario 1 — List Seeded Bookings (`GET /api/bookings`)**:
   - Shows simple `Client --REST--> BFF --gRPC--> booking-service`.
   - Point out `BKG-1001` (`CONFIRMED`) and `BKG-1002` (`PENDING`).
3. **Run Scenario 2 — BFF Parallel Aggregation (`GET /api/bookings/BKG-1001/summary`)**:
   - One REST call from frontend triggers **parallel gRPC calls** (`Task.WhenAll`) to `booking-service` + `order-service`.
   - Show the merged JSON response containing booking info, orders list, and `totalActiveOrderAmount`.
4. **Run Scenario 3 — Service-to-Service gRPC (`POST /api/orders` for `BKG-1001`)**:
   - Send with custom header `X-Correlation-Id: demo-trace-001`.
   - Point to all 3 terminal logs:
     - `bff-gateway` receives REST -> calls `order-service.CreateOrder` (`CorrelationId=demo-trace-001`)
     - `order-service` calls `booking-service.ValidateBooking` (`Caller=order-service`, `CorrelationId=demo-trace-001`)
     - `booking-service` validates `BKG-1001` is `CONFIRMED` -> order is created (`201 Created`).
5. **Run Scenario 4 — Cross-Service Business Error -> HTTP Translation (`POST /api/orders` for `BKG-1002`)**:
   - `BKG-1002` is `PENDING`.
   - `order-service` gets `isValid=false` from `booking-service` and throws `RpcException(StatusCode.FailedPrecondition)`.
   - `bff-gateway`'s `GrpcExceptionMiddleware` maps it cleanly to **HTTP `409 Conflict`** RFC 7807 `ProblemDetails` (with `grpcStatusCode: "FailedPrecondition"`).
   - Now call `POST /api/bookings/BKG-1002/confirm`, then retry `POST /api/orders` for `BKG-1002` -> **`201 Created`**!
6. **Run Scenario 5 — Reverse Service-to-Service gRPC (`booking-service` -> `order-service`)**:
   - Call `DELETE /api/bookings/BKG-1001?force=false` (`X-Correlation-Id: demo-cancel-guard-001`):
     - `booking-service` calls `order-service.GetOrdersByBooking` over gRPC (`Caller=booking-service`).
     - Sees active orders -> rejects with `FailedPrecondition` -> BFF returns **HTTP `409 Conflict`**.
   - Now call `DELETE /api/bookings/BKG-1001?force=true` (`X-Correlation-Id: demo-cancel-force-001`):
     - `booking-service` calls `order-service.CancelOrdersByBooking` over gRPC to cascade-cancel all active orders, then marks `BKG-1001` as `CANCELLED` -> **HTTP `200 OK`** with `cancelledOrdersCount`.
7. **Run Scenario 6 — Not Found Error (`GET /api/bookings/BKG-9999`)**:
   - `booking-service` throws `StatusCode.NotFound` -> BFF returns **HTTP `404 Not Found`**.

> **Architecture Talking Point (Bidirectional Dependencies):** Both `order-service -> booking-service` and `booking-service -> order-service` work cleanly here because individual RPC call paths are **acyclic** (`CancelBooking -> CancelOrdersByBooking` does not call back into `booking-service`). In production, always guard against runtime call cycles and consider async events (Kafka / RabbitMQ) for long-running cascade workflows.

---

## Sequence Diagram (Key Flows)

```mermaid
sequenceDiagram
    participant Client
    participant BFF as bff-gateway (:5000)
    participant Order as order-service (:5002)
    participant Booking as booking-service (:5001)

    Note over Client,Booking: Service-to-Service gRPC (Create Order)
    Client->>BFF: POST /api/orders (X-Correlation-Id: demo-trace-001)
    BFF->>Order: gRPC CreateOrder (metadata: x-correlation-id)
    Order->>Booking: gRPC ValidateBooking (metadata: x-correlation-id, x-caller-service=order-service)
    Booking-->>Order: ValidateBookingResponse { isValid: true }
    Order-->>BFF: OrderResponse
    BFF-->>Client: 201 Created (JSON)

    Note over Client,Booking: BFF Parallel Aggregation (Booking Summary)
    Client->>BFF: GET /api/bookings/BKG-1001/summary
    par Task.WhenAll
        BFF->>Booking: gRPC GetBooking("BKG-1001")
    and
        BFF->>Order: gRPC GetOrdersByBooking("BKG-1001")
    end
    Booking-->>BFF: BookingResponse
    Order-->>BFF: GetOrdersByBookingResponse
    BFF-->>Client: 200 OK { booking, orders, orderCount, totalActiveOrderAmount }
```

---

## Moving to Production Checklist

- **Transport Security**: Replace cleartext HTTP/2 (`h2c`) with TLS / mTLS (or service mesh mTLS via Istio/Linkerd).
- **Contract Distribution**: Publish `proto-contracts` as a Git submodule or versioned NuGet package in your internal registry (see `proto-contracts/README.md`).
- **Load Balancing**: HTTP/2 multiplexes over a single TCP connection, so Kubernetes `ClusterIP` L4 load balancers stick to one pod; use L7 gRPC load balancing (Envoy/Linkerd/Istio or client-side DNS round-robin).
- **Observability**: Replace the demo correlation interceptors with OpenTelemetry (`Mrt.OpenTelemetry.NetCore` / W3C `traceparent` automatic gRPC instrumentation).
- **Resilience**: Configure gRPC retry policies / Polly circuit breakers for idempotent read RPCs and always enforce deadlines.
