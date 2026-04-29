# Backend Design — InventoryHold (.NET 10)

> Status: **implemented** under `src/`. All projects build and 13 unit tests pass.

## 1. Folder Structure (as built)

```
src/
├── InventoryHold.slnx
├── InventoryHold.Contracts/
│   ├── Enums/HoldStatus.cs
│   ├── Requests/{CreateHoldRequest, HoldItemDto}.cs
│   ├── Responses/{HoldResponse, InventoryItemResponse, ErrorResponse}.cs
│   └── Events/{HoldCreatedEvent, HoldReleasedEvent, HoldExpiredEvent}.cs
│
├── InventoryHold.Domain/
│   ├── Entities/{Hold, HoldLine, InventoryItem}.cs
│   ├── Repositories/{IHoldRepository, IInventoryRepository}.cs
│   ├── Services/
│   │   ├── IHoldService.cs / HoldService.cs
│   │   └── IInventoryService.cs / InventoryService.cs
│   ├── Abstractions/{IClock, ICacheStore, IEventPublisher}.cs
│   ├── Configuration/HoldOptions.cs
│   └── Exceptions/DomainException.cs
│
├── InventoryHold.Infrastructure/
│   ├── Configuration/MongoOptions.cs (+ Redis + RabbitMq option types)
│   ├── Persistence/
│   │   ├── MongoContext.cs
│   │   ├── HoldDocument.cs                  # Mongo document + mapper
│   │   ├── MongoIndexInitializer.cs         # IHostedService — creates indexes
│   │   ├── HoldRepository.cs
│   │   └── InventoryRepository.cs
│   ├── Caching/RedisCacheStore.cs
│   ├── Messaging/RabbitMqEventPublisher.cs  # topic exchange, durable
│   ├── Seed/InventorySeeder.cs              # IHostedService, idempotent (6 SKUs)
│   ├── BackgroundJobs/ExpiredHoldSweeper.cs # BackgroundService, atomic transitions
│   └── DependencyInjection.cs
│
├── InventoryHold.WebApi/
│   ├── Dockerfile
│   ├── Program.cs
│   ├── Controllers/{HoldsController, InventoryController, HealthController}.cs
│   ├── Middleware/GlobalExceptionMiddleware.cs
│   ├── Validators/CreateHoldRequestValidator.cs
│   ├── Filters/ValidationFilter.cs
│   ├── appsettings.json
│   └── appsettings.Development.json
│
└── InventoryHold.UnitTests/
    ├── TestHelpers/{FakeClock, HoldServiceFactory}.cs
    ├── Domain/HoldServiceTests.cs                 # 7 tests
    ├── Validators/CreateHoldRequestValidatorTests.cs # 5 tests
    └── Concurrency/ConcurrentHoldTests.cs            # 1 race test
```

## 2. Domain Models

### Hold (aggregate root)
| Field        | Type                  | Notes                                      |
| ------------ | --------------------- | ------------------------------------------ |
| Id           | `string` (Guid v4)    | Primary key                                |
| Items        | `List<HoldLine>`      | sku + quantity                             |
| Status       | `HoldStatus`          | Active / Released / Expired                |
| CreatedAt    | `DateTime` (UTC)      |                                            |
| ExpiresAt    | `DateTime` (UTC)      | TTL index target                           |
| ReleasedAt   | `DateTime?` (UTC)     | set on release                             |

### HoldLine (value object)
`Sku: string`, `Quantity: int (>0)`

### InventoryItem
| Field          | Type     | Notes                                   |
| -------------- | -------- | --------------------------------------- |
| Sku            | `string` | unique key                              |
| Name           | `string` | display name                            |
| AvailableQty   | `int`    | decremented atomically when held        |
| UpdatedAt      | `DateTime` (UTC) |                                  |

## 3. Hold Lifecycle (core flow)

```
                 ┌──────────────┐
   POST /holds → │   Active     │  expiresAt = now + ttl
                 └──────┬───────┘
                        │ DELETE /holds/{id}
                        ▼
                 ┌──────────────┐
                 │   Released   │  inventory restored
                 └──────────────┘
                        ▲
                        │  ExpiredHoldSweeper detects expiresAt < now
                        │
                 ┌──────┴───────┐
                 │   Expired    │  inventory restored
                 └──────────────┘
```

### POST /api/holds
1. Validate request (FluentValidation).
2. For each line, call `InventoryRepository.TryDeduct(sku, qty)` which executes:
   ```js
   db.inventory.findOneAndUpdate(
     { sku: <sku>, availableQty: { $gte: <qty> } },
     { $inc: { availableQty: -<qty> }, $set: { updatedAt: ISODate() } },
     { returnDocument: "after" }
   )
   ```
   Returns `null` => insufficient stock. If any line fails, **roll back** previously-deducted lines via `$inc` with positive delta (compensating action — same atomic primitive).
3. Persist the `Hold` document with `expiresAt = now + ttl`.
4. Publish `HoldCreated` to RabbitMQ.
5. DEL `inventory:list` cache key.
6. Return `201 Created` + `HoldResponse`.

### GET /api/holds/{id}
- 404 if not found.
- If `status == Active` but `expiresAt < now`, treat as expired: response `status = Expired`, return `200`. (The sweeper will eventually publish `HoldExpired` and restore stock; reads must be safe regardless of sweeper timing.)

### DELETE /api/holds/{id}
- 404 if not found.
- 409 Conflict if already `Released`.
- If `Active` and not yet expired: atomic transition `Active -> Released` via `findOneAndUpdate({ _id, status: "Active" }, { $set: { status: "Released", releasedAt: now } })`. Restore inventory with `$inc`. Publish `HoldReleased`. DEL inventory cache. Return 200.
- If currently expired (status active, expiresAt past): treat as expired -> return 410 Gone (already released by expiry path) — never double-restore stock.

### Background: ExpiredHoldSweeper
- Periodically (configurable, e.g. every 30s) scans for `status = Active AND expiresAt < now`.
- Atomic transition `Active -> Expired` with `findOneAndUpdate` (so only one worker wins).
- Restores inventory `$inc`, publishes `HoldExpired`, invalidates cache.
- Mongo TTL index (`expireAfterSeconds: 0` on `expiresAt`) is **NOT** used to physically delete; we keep records for audit. The sweeper handles status transitions deterministically.

## 4. Validation (FluentValidation)

`CreateHoldRequestValidator`:
- `Items` not null, not empty, max 50 lines.
- Each `Sku` not empty.
- Each `Quantity > 0` and `<= 1000`.
- No duplicate SKUs in the same request.
- Optional `TtlMinutes` 1..60 (defaults to config).

## 5. Error Mapping (Global Middleware)

| Exception                          | HTTP | Code                  |
| ---------------------------------- | ---- | --------------------- |
| ValidationException (Fluent)       | 400  | `validation_error`    |
| HoldNotFoundException              | 404  | `hold_not_found`      |
| HoldAlreadyReleasedException       | 409  | `hold_already_released` |
| InsufficientStockException         | 422  | `insufficient_stock`  |
| Anything else                      | 500  | `internal_error`      |

Body uses RFC 7807 ProblemDetails (`type`, `title`, `status`, `detail`, `errors`).

## 6. Configuration (appsettings.json shape)

```jsonc
{
  "Mongo":   { "ConnectionString": "...", "Database": "inventoryhold" },
  "Redis":   { "ConnectionString": "redis:6379" },
  "RabbitMq":{ "Host": "rabbitmq", "User": "guest", "Pass": "guest",
               "Exchange": "inventoryhold.events" },
  "Hold":    { "DefaultTtlMinutes": 15, "SweeperIntervalSeconds": 30 },
  "Cache":   { "InventoryTtlSeconds": 30 }
}
```

Override via env vars: `Mongo__ConnectionString`, etc.

## 7. Testing Strategy (delivered: 13 tests, mocks only)

NUnit + NSubstitute. No real Mongo / Redis / RabbitMQ touched.

| Area                  | Tests                                                                     |
| --------------------- | ------------------------------------------------------------------------- |
| HoldService happy path| Create succeeds, deducts, persists, publishes, invalidates cache          |
| HoldService rollback  | Insufficient stock on 2nd line restores 1st line and does not persist     |
| HoldService reads     | Get returns Expired when ExpiresAt < now; Get on missing throws NotFound  |
| HoldService release   | Happy path restores stock + publishes; AlreadyReleased -> 409; AlreadyExpired -> 410 |
| Validator             | Happy path; empty items; duplicate SKUs; qty <= 0; TTL out of range       |
| Concurrency           | Two parallel CreateHolds for last unit — exactly one wins (Interlocked CAS) |
