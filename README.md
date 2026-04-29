# Inventory Hold Microservice

Production-grade Inventory Hold microservice built per the Kibo Commerce
"Senior Full Stack Engineer Assignment". Stack: **.NET 10 + MongoDB + Redis +
RabbitMQ + React/TypeScript (Vite)**, fully containerised with Docker.

> Source of truth: `Senior Assignment - Dotnet Full Stack (1) (8) (1).pdf`.
> Design docs: [`docs/`](./docs). AI workflow: [`AI-USAGE.md`](./AI-USAGE.md).

## Quick start

```bash
docker-compose up --build
```

After containers are healthy:

| Surface           | URL                                              |
| ----------------- | ------------------------------------------------ |
| React frontend    | http://localhost:5173                            |
| API               | http://localhost:8080                            |
| OpenAPI           | http://localhost:8080/openapi/v1.json (Dev only) |
| RabbitMQ UI       | http://localhost:15672 (guest / guest)           |
| MongoDB           | mongodb://localhost:27017                        |
| Redis             | localhost:6379                                   |

The API seeds 6 inventory items on first start and binds an audit queue
`inventoryhold.audit` to the `inventoryhold.events` exchange so all
emitted events are observable in the management UI.

## Repository layout

```
.
├── docker-compose.yml
├── AI-USAGE.md
├── README.md
├── docs/
│   ├── ARCHITECTURE.md
│   ├── BACKEND.md
│   ├── INFRASTRUCTURE.md
│   ├── FRONTEND.md
│   └── DECISIONS.md
├── src/                                # .NET solution (5 projects)
│   ├── InventoryHold.Contracts/
│   ├── InventoryHold.Domain/
│   ├── InventoryHold.Infrastructure/
│   ├── InventoryHold.WebApi/           # contains Dockerfile
│   └── InventoryHold.UnitTests/
└── frontend/                           # React + TS + Vite
    ├── Dockerfile
    ├── nginx.conf
    └── src/
```

## API endpoints

| Method | Path                  | Result                                                                                  |
| ------ | --------------------- | --------------------------------------------------------------------------------------- |
| POST   | `/api/holds`          | Atomically deducts inventory and creates a hold (default TTL 15 min). 201 / 400 / 422.  |
| GET    | `/api/holds/{holdId}` | Returns the hold; status reflects expiry even before sweeper runs. 200 / 404.           |
| GET    | `/api/holds`          | Lists active holds (sorted by createdAt desc). 200.                                     |
| DELETE | `/api/holds/{holdId}` | Releases hold and restores inventory. 200 / 404 / 409 (already released) / 410 (expired). |
| GET    | `/api/inventory`      | Current inventory levels. Backed by Redis (30 s TTL, write-through invalidation). 200.  |
| GET    | `/healthz`            | Liveness probe. 200.                                                                    |

All error bodies use a consistent `ErrorResponse` shape:
```json
{
  "code": "insufficient_stock",
  "message": "Insufficient stock for SKU 'SKU-001' (requested 5).",
  "errors": null,
  "traceId": "0HMV..."
}
```

## Events (RabbitMQ)

- Exchange: `inventoryhold.events` (topic, durable)
- Routing keys: `hold.created`, `hold.released`, `hold.expired`
- Payloads include `eventId`, `eventType`, `occurredAt`, `holdId`, `items`
  (and `expiresAt` / `expiredAt` where relevant). Persistent delivery.

## Configuration

All connection strings come from `appsettings.json` and can be overridden via
environment variables using the `__` separator (e.g. `Mongo__ConnectionString`,
`Redis__ConnectionString`, `RabbitMq__Host`, `Hold__DefaultTtlMinutes`).
`docker-compose.yml` wires them up automatically.

## Local development (without Docker)

```bash
# from repo root
dotnet build src/InventoryHold.slnx

# Run dependencies in Docker even if you run the API locally
docker-compose up -d mongo redis rabbitmq

# Run API
dotnet run --project src/InventoryHold.WebApi --launch-profile https=false

# Run frontend
cd frontend
npm install
npm run dev
```

The dev frontend uses `VITE_API_BASE_URL` (defaults to `http://localhost:8080`).

## Testing

```bash
dotnet test src/InventoryHold.UnitTests/InventoryHold.UnitTests.csproj
```

13 nUnit tests cover:
- Validator rules (5 tests: empty, duplicates, non-positive qty, TTL bounds, happy path)
- Hold lifecycle (create / get / release happy paths + edge cases)
- Insufficient-stock with compensating rollback
- Expired-hold read semantics
- Already-released and already-expired release paths
- Concurrency: two parallel `CreateHold` calls racing for the last unit — exactly one wins

Tests are infrastructure-free: `IInventoryRepository`, `IHoldRepository`,
`ICacheStore`, `IEventPublisher`, `IClock` are all mocked with NSubstitute.

## Design highlights

- 5-project DDD layering exactly as specified in the PDF; no Application layer; no MediatR/CQRS.
- Race-safe stock operations via MongoDB `findOneAndUpdate` with the predicate
  `availableQty >= requestedQty`. No multi-doc transactions required.
- Compensating `$inc` for partial multi-line failures (same atomic primitive).
- `ExpiredHoldSweeper` `IHostedService` performs an atomic `Active -> Expired`
  transition so `HoldExpired` events are emitted reliably and the audit
  trail is preserved (TTL deletions deliberately avoided).
- Redis caches `GET /api/inventory` only (30 s TTL, DEL on every mutation).
  Holds are not cached because status transitions need strong consistency.
- Global exception middleware maps domain exceptions to RFC-shaped
  `ErrorResponse` payloads with meaningful HTTP codes (400/404/409/410/422/500).
- Frontend uses Zustand + a single typed `apiClient`. Every successful
  mutation refreshes both inventory and holds so the UI stays in sync
  without a manual page refresh; a 10 s poll keeps countdowns honest.

See [`docs/DECISIONS.md`](./docs/DECISIONS.md) for the full decision log
and [`AI-USAGE.md`](./AI-USAGE.md) for the AI workflow audit.
