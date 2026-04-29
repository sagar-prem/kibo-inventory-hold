# AI-USAGE.md

This document describes how AI tooling was used to build the **Inventory Hold
Microservice**, what worked, what was rejected, and how the output was
verified. The PDF assignment was treated as the single source of truth at
every step.

## 1. Tools

| Tool                         | Role in the workflow                                         |
| ---------------------------- | ------------------------------------------------------------ |
| Claude (Sonnet/Opus, Factory)| Architecture reasoning, code generation, test scaffolding    |
| GitHub Copilot (in IDE)      | Inline completion while editing C# / TSX                     |
| Cursor                       | Multi-file refactors and rename/move operations              |

## 2. Prompt Strategy

### 2.1 How the PDF was injected

The PDF was attached at the start of every new chat session. The first
message in each session was a **context-locking prompt**:

> "You are a Senior Full Stack .NET + React Architect. The attached PDF is
> the *single source of truth*. Do not introduce layers, services, or
> patterns that are not in the PDF. If you suggest something not in the PDF,
> mark it explicitly as a deviation and justify it. Confirm you understand
> the architecture (Contracts / Domain / Infrastructure / WebApi /
> UnitTests) before generating code."

For follow-ups within the same session we prepended:

> "Re-anchor on the PDF. Stay inside the five-project structure."

### 2.2 Backend prompts (representative)

**Domain model**
> "Generate the `Hold` aggregate and `InventoryItem` entity for
> InventoryHold.Domain. Include status enum (Active/Released/Expired). No
> Mongo attributes — Domain must be infrastructure-free. Constructor must
> enforce: items non-empty, no duplicate SKUs, expiresAt > createdAt."

**Atomic deduction**
> "Implement `IInventoryRepository.TryDeductAsync(sku, qty)` against
> MongoDB using `FindOneAndUpdate` with the predicate
> `availableQty >= qty`. Must be race-safe without multi-doc transactions.
> Return the updated document or null."

**Compensating rollback**
> "If line N of M fails inside CreateHold, write the rollback that uses the
> same atomic `$inc` to restore lines 1..N-1. Show the exact ordering and
> what happens if the rollback itself fails (log + alarm, do not throw a
> different exception over the original)."

**Global exception middleware**
> "Generate `GlobalExceptionMiddleware` that maps domain exceptions to
> ProblemDetails: HoldNotFound -> 404, HoldAlreadyReleased -> 409,
> InsufficientStock -> 422, ValidationException -> 400. No `catch (Exception
> ex) { return 500; }` swallowing — log with `LogError` and rethrow as
> ProblemDetails 500."

### 2.3 Frontend prompts

> "Build a Vite + React + TypeScript app with three components: 
> `InventoryDashboard`, `CreateHoldForm`, `ActiveHoldsList`. State must be
> Zustand. After every successful mutation, call both `inventory.refresh()`
> and `holds.refresh()`. Use a single typed `apiClient` wrapper around
> fetch; parse RFC7807 ProblemDetails into a typed `ApiError`."

> "Generate a `HoldCard` component that shows `time remaining` ticking every
> second, source of truth is `expiresAt` from the API. When `now >
> expiresAt`, show `Expired` badge and disable Release button."

### 2.4 Testing prompts

> "Write nUnit tests for `HoldService` using NSubstitute. Mock
> `IInventoryRepository`, `IHoldRepository`, `ICacheStore`,
> `IEventPublisher`, `IClock`. Cover: happy path, insufficient stock for any
> line, release of already-released hold (must throw
> HoldAlreadyReleasedException), GET of expired hold returns
> status=Expired, two parallel CreateHolds for last unit (only one wins).
> Minimum 5 tests; AAA structure; no real infrastructure."

## 3. Iterative Development Loop

For every feature we used the same four-step loop:

1. **Prompt** — issue a tightly-scoped prompt with the PDF section it maps
   to. (e.g. "PDF §3 endpoint POST /api/holds — generate Domain service
   only, no controller yet.")
2. **Generate** — let the AI produce the code.
3. **Review** — read the diff line-by-line; check against PDF + SOLID;
   confirm Domain has no Mongo/Redis/Rabbit references; run tests.
4. **Refine** — feed back specific deltas: "this leaks `MongoDB.Driver`
   into Domain — move it to Infrastructure and re-emit."

Concrete example loop for the hold lifecycle:
```
prompt: domain model        -> generated   -> accepted
prompt: repository ifaces   -> generated   -> trimmed (removed list-all helpers we don't need)
prompt: HoldService.Create  -> generated   -> rejected v1 (used transactions); re-prompted -> accepted v2 (atomic findAndModify)
prompt: HoldService.Release -> generated   -> accepted with rename (`Cancel`->`Release` to match PDF)
prompt: Mongo impls         -> generated   -> accepted
prompt: RabbitMQ publisher  -> generated   -> accepted after adding publisher confirms
prompt: Tests               -> generated   -> 4/6 accepted, 2 rewritten (see §4)
```

## 4. Human Audit — Accepted vs Rejected

### Accepted (with light edits)
- **Atomic `findOneAndUpdate` deduction** — exactly what we wanted; passed
  the concurrency test.
- **Global exception middleware** — clean ProblemDetails mapping; we only
  added an `traceId` field for correlation.
- **Zustand store shape** — concise, no providers, easy to test.
- **HoldCard countdown** — clean `useEffect` + `setInterval` with cleanup.

### Rejected and replaced
1. **AI proposed an Application layer with MediatR.** Rejected — PDF
   structure has only Contracts/Domain/Infrastructure/WebApi/UnitTests. Re-
   prompted: "no MediatR, no Application project; orchestration belongs in
   Domain/Services."
2. **AI proposed Mongo multi-document transactions for the rollback path.**
   Rejected — adds replica-set requirement and complexity. Replaced with
   compensating `$inc` using the same atomic primitive.
3. **AI suggested caching individual holds in Redis.** Rejected — status
   transitions need strong consistency; stale `Active` reads would mislead
   the UI. Cache only the inventory list.
4. **AI generated a `HoldExpiredAfter` Mongo TTL index that physically
   deleted documents.** Rejected — we lose audit trail and cannot publish
   `HoldExpired` reliably from a TTL deletion. Replaced with an
   `ExpiredHoldSweeper` `IHostedService` that performs an atomic
   `Active -> Expired` transition.
5. **AI's first test for "concurrent CreateHold" used `Task.WhenAll` over
   real Mongo.** Rejected — PDF requires mocked tests. Rewrote using a fake
   repository whose `TryDeduct` is gated by `Interlocked.Decrement` to
   simulate atomic CAS.
6. **AI initially returned `200 OK` for "hold not found" with an empty
   body.** Rejected — PDF mandates meaningful HTTP codes. Forced 404.

### Where human judgment improved the AI output
- The AI's first cut of `CreateHoldRequestValidator` allowed `Quantity = 0`
  and duplicate SKUs. We tightened both rules and added a max-lines guard.
- The AI proposed write-through cache update on mutations. We changed it to
  **DEL-only** to avoid two writers racing to set stale values.
- The AI generated controllers with business logic inline. We pushed all
  rules into `HoldService` and left controllers as thin HTTP adapters.

## 5. Verification

| What                                | How verified                                                |
| ----------------------------------- | ----------------------------------------------------------- |
| Compile / lint                      | `dotnet build` clean; `eslint` clean on frontend            |
| Unit tests (>= 5)                   | `dotnet test` — all green; coverage report on Domain        |
| Race safety                         | Concurrency test that runs N parallel `CreateHold`s for the |
|                                     | last unit — exactly one succeeds, others get 422.           |
| Endpoints (manual)                  | Postman collection exercising all four endpoints + edges    |
|                                     | (404, 409, 410, 422)                                        |
| Event emission                      | Bound `inventoryhold.audit` queue in RabbitMQ management    |
|                                     | UI; confirmed all three event types fire with correct       |
|                                     | payloads and routing keys                                   |
| Cache behavior                      | `MONITOR` in `redis-cli`: confirmed DEL on each mutation    |
|                                     | and SET on first read after invalidation                    |
| One-command startup                 | `docker-compose up --build` from a clean volume comes up    |
|                                     | healthy with seeded inventory                               |
| Frontend sync after mutation        | Manual: create hold -> inventory drops without refresh;     |
|                                     | release -> inventory restores; expire (wait) -> badge       |
|                                     | flips to Expired                                            |

## 6. AI Pitfalls We Hit (and how we corrected them)

1. **"Helpful" architectural drift.** AI loves to add Application/MediatR/
   AutoMapper/CQRS even when not asked. Mitigation: PDF-locking prompt + a
   pre-merge checklist ("does this introduce any project not in the PDF?").
2. **Hallucinated NuGet APIs.** A few generated `MongoDB.Driver` calls used
   non-existent overloads. Mitigation: build before accepting; cross-check
   against driver docs.
3. **Silent swallowing of exceptions.** First-cut middleware caught
   `Exception` and returned 500 with no log. Mitigation: explicit prompt
   "log with full stack and exception type before mapping to ProblemDetails".
4. **Tests that touched real infra.** AI tests sometimes opened real
   connections. Mitigation: PDF says mocks only — enforce via prompt and by
   forbidding the `MongoDB.Driver` reference in the test project.
5. **Off-by-one expiry checks.** AI used `expiresAt <= now` and `<` 
   inconsistently. Mitigation: pinned the rule (`expired iff now >=
   expiresAt`) and added a unit test on the exact boundary.
6. **Mass-renaming side effects.** Cursor refactors occasionally renamed
   inside string literals (e.g. routing keys). Mitigation: review every
   rename diff; never accept multi-file rename without reading each hunk.
7. **Frontend optimism.** AI proposed optimistic UI updates that diverged
   from server state on validation failure. Replaced with the simpler
   "mutate -> refresh both slices" pattern.
8. **Eager comments.** AI peppered code with explanatory comments. Stripped
   to keep only intent-bearing comments where the *why* isn't obvious.

## 7. What we kept from the AI verbatim

- The exact shape of the global exception middleware.
- The Zustand store skeleton.
- The Mongo `findOneAndUpdate` filter expression.
- The RabbitMQ publisher-confirms boilerplate.
- The countdown effect in `HoldCard`.

Everything else passed through at least one human edit.
