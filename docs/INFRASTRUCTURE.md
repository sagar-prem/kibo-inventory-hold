# Infrastructure Design Decisions

## 1. MongoDB

### Collections

**`inventory`**
```js
{
  _id: ObjectId,
  sku: "SKU-001",          // unique
  name: "Mechanical Keyboard",
  availableQty: 25,
  updatedAt: ISODate
}
```
Indexes:
- `{ sku: 1 }` unique — primary lookup + seed idempotency.

**`holds`**
```js
{
  _id: "uuid-v4",
  items: [ { sku: "SKU-001", quantity: 2 } ],
  status: "Active" | "Released" | "Expired",
  createdAt: ISODate,
  expiresAt: ISODate,
  releasedAt: ISODate | null
}
```
Indexes:
- `{ status: 1, expiresAt: 1 }` — used by sweeper to find expired actives efficiently.
- `{ createdAt: -1 }` — for the "active holds" list endpoint sort if needed by FE.

### Atomic Stock Operations
The decisive design choice: **never** read-then-write. Use `findOneAndUpdate`
with the predicate `availableQty >= requestedQty` so the deduction either
happens atomically or returns `null`. This is race-condition safe without
multi-document transactions.

Rollback for partial failures uses the same primitive: `$inc` with the
positive delta on lines that already succeeded. This keeps the design
single-collection-atomic; we accept the brief window of "extra stock returned"
in a rollback as preferable to engaging Mongo replica-set transactions for a
small assignment.

## 2. Redis

### What we cache
- `inventory:list` — full inventory snapshot for `GET /api/inventory`.
- TTL: 30 seconds (configurable). Short TTL bounds staleness even if an
  invalidation event is missed.

### Cache strategy
- **Read-through** on `GET /api/inventory`.
- **Explicit DEL on every mutation** (create/release/expire of a hold).
  No `SET` from the writer — the next reader repopulates. Avoids stale
  writes from racing mutations.

### What we do NOT cache
- Individual hold reads. They are low-frequency and need strong consistency
  for status transitions. Caching here would risk stale `Active` reads.

## 3. RabbitMQ

### Topology
- **Exchange:** `inventoryhold.events` — type `topic`, durable.
- **Routing keys:**
  - `hold.created`
  - `hold.released`
  - `hold.expired`
- **Queues:** consumers bind their own queues (this service publishes only).
  For local dev a single bound queue `inventoryhold.audit` with binding `hold.#`
  is created so events are observable in the management UI.

### Event payload (shared shape)
```json
{
  "eventId": "uuid",
  "occurredAt": "2026-04-27T10:15:00Z",
  "holdId": "uuid",
  "items": [{ "sku": "SKU-001", "quantity": 2 }],
  "expiresAt": "2026-04-27T10:30:00Z"   // present where relevant
}
```
Messages are persistent (`delivery_mode = 2`) and published with
`mandatory = true` plus publisher confirms enabled.

### Failure handling
- Publish runs **after** the DB mutation has committed. If publish fails the
  operation still returns success to the user (DB is the source of truth) but
  logs `EventPublishFailed` with full payload. A future outbox can be slotted
  in without changing the controller.

## 4. Containerisation

`docker-compose.yml` brings up: `mongo`, `redis`, `rabbitmq` (with management
UI on 15672), `api` (multi-stage Dockerfile), and optionally `frontend`.

Healthchecks gate `api` startup on the three dependencies. All connection
strings come from env vars set in compose; no value is hard-coded in code.
