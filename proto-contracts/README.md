# proto-contracts

Central **Protobuf contract repository** defining all internal gRPC service interfaces and message schemas.

## Directory Layout

```text
protos/
├── booking/
│   └── v1/
│       └── booking.proto    # Contracts.Booking.V1
└── order/
    └── v1/
        └── order.proto      # Contracts.Order.V1
```

## Contract Ownership & Stub Generation Matrix

Each consuming repository only generates the stubs it needs via `<Protobuf GrpcServices="..." />` in its `.csproj`:

| Repository | `booking/v1/booking.proto` | `order/v1/order.proto` |
|---|---|---|
| `booking-service` | **Server** | **Client** *(service-to-service)* |
| `order-service` | **Client** *(service-to-service)* | **Server** |
| `bff-gateway` | **Client** | **Client** |

## Backward Compatibility Rules (Team Guidelines)

Protobuf wire compatibility relies on **field numbers**, not field names:

1. **Never change or reuse a field number** once published. Use `reserved 4, 5;` if removing a field.
2. **Never change a field's wire type** (e.g., `string` -> `int32`). Add a new field instead.
3. **Prefix enum values** with the enum name and always keep `0` as `*_UNSPECIFIED`.
4. **Use package versioning** (`booking.v1`, `booking.v2`) for breaking contract changes so old and new clients can coexist during migrations.

## How to Share This Repo in Production

In this local demo, sibling repos reference `../../proto-contracts/protos/...` directly so everything builds with zero setup. In real multi-repo CI/CD environments (GitLab / GitHub), choose one of two standard patterns:

### Option A: Git Submodule (Source-Based Sharing)
Add `proto-contracts` as a submodule in each consumer repo:
```bash
git submodule add git@gitlab.company.com:platform/proto-contracts.git protos
```
Then update `ProtoRoot` in the consumer `.csproj` from `../../proto-contracts/protos` to `../protos/protos`.
- **Pros**: Works across any language (.NET, Go, Node.js, Java, Python); pinned to an exact commit SHA.
- **Cons**: Developers must remember `git submodule update --init`.

### Option B: Internal Package Registry (NuGet / npm)
Add a CI pipeline in `proto-contracts` that compiles `.proto` files into a versioned NuGet package (e.g., `Company.Contracts.Grpc` `1.2.0`) and publishes it to your internal GitLab/GitHub NuGet feed.
- **Pros**: Consuming `.NET` services simply add `<PackageReference Include="Company.Contracts.Grpc" Version="1.2.0" />` — zero `.proto` compilation overhead per service.
- **Cons**: Requires publishing a package per language ecosystem if you adopt polyglot services later (tools like [Buf BSR](https://buf.build/) solve this automatically).
