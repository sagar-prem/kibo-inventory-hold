# Inventory Hold Microservice — High-Level Architecture

> Single source of truth: `Senior Assignment - Dotnet Full Stack.pdf`.
> This document only adds clarification needed for implementation. It does
> not introduce layers, patterns, or services beyond those required by the PDF.

## 1. System Context

```
+-------------------+        HTTP/JSON         +-----------------------------+
|   React + Vite    |  <--------------------> |   InventoryHold.WebApi      |
|   (TypeScript)    |                          |   (.NET 10, REST)           |
+-------------------+                          +--------------+--------------+
                                                              |
                              +-------------------------------+-------------------------------+
                              |                               |                               |
                       +------v------+                 +------v------+                 +------v------+
                       |  MongoDB    |                 |   Redis     |                 |  RabbitMQ   |
                       |  (durable)  |                 |  (cache)    |                 |  (events)   |
                       +-------------+                 +-------------+                 +-------------+
```

All four backend services + the API run via `docker-compose up --build`.
The React app may run in Docker or via `npm run dev` (PDF allows both).

## 2. Solution Layering (exact PDF structure)

```
src/
├── InventoryHold.Contracts/        # DTOs, enums, request/response models
├── InventoryHold.Domain/
│   ├── Services/                   # Business logic (hold lifecycle, inventory rules)
│   └── Repositories/               # Data-access INTERFACES only
├── InventoryHold.Infrastructure/   # MongoDB, Redis, RabbitMQ implementations
├── InventoryHold.WebApi/           # Controllers, DI, middleware, Program.cs
└── InventoryHold.UnitTests/        # nUnit / xUnit tests
```

Rules enforced:
- No "Application" layer. Use-case orchestration lives in `Domain/Services`.
- No CQRS / MediatR (would not improve this small surface area).
- `Domain` has zero references to Mongo/Redis/RabbitMQ packages.
- `Contracts` is referenced by `WebApi` and (if needed) by external consumers; it has no dependency on Domain.
- `Infrastructure` references `Domain` (to implement repository interfaces) and `Contracts` (for event payloads).
- `WebApi` references `Domain`, `Infrastructure`, and `Contracts`.

## 3. Request Flow (POST /api/holds)

```
Controller -> FluentValidation -> HoldService
   -> InventoryRepository.TryDeductAtomic(items)   (Mongo findAndModify)
   -> HoldRepository.Insert(hold)                  (TTL index on expiresAt)
   -> EventPublisher.Publish(HoldCreated)          (RabbitMQ topic exchange)
   -> CacheInvalidator.InvalidateInventory()       (Redis DEL inventory:*)
   <- 201 Created (HoldResponse)
```

## 4. Cross-Cutting Concerns

| Concern              | Implementation                                                |
| -------------------- | ------------------------------------------------------------- |
| Validation           | FluentValidation validators registered in DI                  |
| Error handling       | Global Exception Middleware -> RFC 7807 ProblemDetails        |
| Logging              | `ILogger<T>` (built-in), structured JSON in containerised env |
| Configuration        | `appsettings.json` + env-var overrides (`__` separator)       |
| Health checks        | `/healthz` (liveness), `/readyz` (Mongo+Redis+Rabbit pings)   |
| Concurrency          | MongoDB atomic `$inc` with conditional `$gte` filter          |
| Cache invalidation   | Write-through DEL on every inventory mutation                 |

## 5. Mapping to PDF Requirements

| PDF requirement                     | Where it lives                                              |
| ----------------------------------- | ----------------------------------------------------------- |
| Atomic stock deduction              | `Infrastructure/Repositories/InventoryRepository`           |
| 15-min configurable expiry          | `appsettings.json` -> `Hold:DefaultTtlMinutes`              |
| Expired-hold handling on GET/DELETE | `Domain/Services/HoldService`                               |
| 4 endpoints                         | `WebApi/Controllers/HoldsController`, `InventoryController` |
| Seed >= 5 products                  | `Infrastructure/Seed/InventorySeeder` (hosted service)      |
| Events HoldCreated/Released/Expired | `Infrastructure/Messaging/RabbitMqEventPublisher`           |
| Redis caching                       | `Infrastructure/Caching/RedisCache` for inventory reads     |
| Unit tests (>= 5, mocks)            | `UnitTests/` using NSubstitute + nUnit                      |
| React/TS SPA with sync on mutations | `frontend/` with Zustand store + invalidation on success    |

## 6. Non-Goals (per PDF)

- No authentication / authorization
- No client-side routing
- No pixel-perfect UI / CSS framework requirement
- No microservice decomposition beyond the one service
