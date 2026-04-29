# Key Design Decisions & Trade-offs

All decisions below are scoped to the PDF requirements. Anything the PDF
does not call for is intentionally **out**.

| # | Decision                                                               | Trade-off / Why                                                                                                          |
| - | ---------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------ |
| 1 | Use the exact 5-project structure from the PDF — no Application layer. | Avoids over-engineering. Domain services orchestrate use cases directly. Lighter cognitive load.                         |
| 2 | No MediatR / CQRS.                                                     | Surface area is 4 endpoints; MediatR would add ceremony with no payoff.                                                  |
| 3 | FluentValidation in WebApi; rules referenced from Domain invariants.   | Keeps controllers thin, reuses messages, and matches "validation logic" testing requirement.                             |
| 4 | Atomic `findOneAndUpdate` for stock deduction (no Mongo transactions). | Race-safe single-doc operation; no replica-set requirement; simpler local dev. Trade-off: rollback is compensating.      |
| 5 | Compensating `$inc` for partial failures inside multi-line holds.      | Same atomic primitive both ways. Failure window is bounded and logged. Mongo transactions rejected (added complexity).   |
| 6 | `ExpiredHoldSweeper` IHostedService instead of Mongo TTL deletion.     | Preserves audit history and lets us publish `HoldExpired` reliably from app code. Trade-off: small periodic polling cost. |
| 7 | Cache only `GET /api/inventory`, not individual holds.                 | Inventory is read-heavy and tolerant of 30s staleness; holds need strong consistency for status transitions.             |
| 8 | DEL on mutation (not write-through).                                   | Simpler invalidation; eliminates write-write races between concurrent mutations.                                          |
| 9 | RabbitMQ topic exchange + per-event routing keys.                      | Lets future consumers subscribe selectively (`hold.created` vs `hold.#`). Persistent messages + publisher confirms.       |
| 10| Publish-after-commit (not outbox).                                     | DB stays the source of truth; PDF doesn't require exactly-once delivery. An outbox can be added later without changing controllers. |
| 11| Zustand on the frontend (not Context, not Redux, not React Query).     | Simplest API that supports per-slice loading/error and selective re-renders. Beginner-friendly per PDF.                  |
| 12| Refresh both slices after every mutation; 10s polling fallback.        | Guarantees inventory + holds stay in sync without adding a websocket layer. PDF only requires "no manual refresh".       |
| 13| Single typed `apiClient` parsing ProblemDetails -> typed `ApiError`.   | Keeps components free of HTTP concerns; surfaces backend error codes uniformly to the UI.                                |
| 14| Exception-driven control flow in Domain; mapped to HTTP in middleware. | Cleaner service code; ensures meaningful HTTP statuses (PDF requirement: not just 200/500).                              |
| 15| `IClock` abstraction for time.                                         | Lets tests pin "now" deterministically for expiry boundary cases.                                                        |
| 16| Mocks-only tests (NSubstitute + nUnit).                                | PDF mandates "tests must mock the repository, cache, and messaging interfaces — they should not require running infrastructure". |
| 17| Healthchecks (`/healthz`, `/readyz`) gating compose startup order.     | Makes `docker-compose up --build` reliable on first run; avoids API failing because Mongo isn't yet listening.           |
| 18| Frontend ships in compose as an optional service.                      | PDF allows either; including it makes the "single command" demo end-to-end.                                              |

## Things explicitly NOT done (PDF says no / not required)

- Authentication / authorization
- React Router or multi-page navigation
- CSS framework / pixel-perfect design
- gRPC, GraphQL, or any non-REST surface
- Multi-service decomposition beyond the one microservice
- Eventually-consistent outbox / CDC pipelines
- Distributed tracing infra (basic correlation id + logs only)
