# Frontend Design — React + TypeScript (Vite)

> Status: **implemented** under `frontend/`. `npm run build` is clean.
> Beginner-friendly stack. No routing, no auth, no CSS framework required by PDF.

## 1. Folder Structure (as built)

```
frontend/
├── public/
├── src/
│   ├── api/
│   │   ├── client.ts                # axios/fetch wrapper, baseURL from env
│   │   ├── inventory.ts             # getInventory()
│   │   └── holds.ts                 # createHold, getHold, releaseHold, listHolds
│   ├── types/
│   │   ├── inventory.ts
│   │   └── hold.ts                  # mirrors Contracts DTOs
│   ├── state/
│   │   └── store.ts                 # Zustand store (inventory + holds slices)
│   ├── hooks/
│   │   ├── useInventory.ts
│   │   └── useHolds.ts
│   ├── components/
│   │   ├── InventoryDashboard.tsx
│   │   ├── CreateHoldForm.tsx
│   │   ├── ActiveHoldsList.tsx
│   │   ├── HoldCard.tsx
│   │   ├── ConfirmDialog.tsx
│   │   ├── ErrorBanner.tsx
│   │   └── Loader.tsx
│   ├── App.tsx
│   ├── main.tsx
│   └── index.css
├── .env                             # VITE_API_BASE_URL=http://localhost:8080
├── tsconfig.json
├── vite.config.ts
└── package.json
```

## 2. Components (mapped to PDF requirements)

| PDF requirement      | Component(s)                                  |
| -------------------- | --------------------------------------------- |
| Inventory Dashboard  | `InventoryDashboard` -> rows of product+qty   |
| Create Hold form     | `CreateHoldForm` (multi-line: sku + qty rows) |
| Active Holds list    | `ActiveHoldsList` + `HoldCard` (countdown)    |
| Release Hold button  | `HoldCard` -> `ConfirmDialog`                 |

`HoldCard` shows `time remaining` via a simple `setInterval(1s)` that ticks
local state; the source of truth is the API `expiresAt`.

## 3. State Management — Zustand (chosen)

Why Zustand over Context/Redux:
- Tiny API, no providers/boilerplate (matches "beginner-friendly" + "no
  over-engineering").
- Allows targeted selectors so `InventoryDashboard` only re-renders when
  inventory changes, not when holds change.

Single store with two slices:
```ts
type Store = {
  inventory: { items: InventoryItem[]; loading: boolean; error?: string;
               refresh: () => Promise<void>; };
  holds:     { items: Hold[]; loading: boolean; error?: string;
               refresh: () => Promise<void>;
               create: (req: CreateHoldRequest) => Promise<void>;
               release: (id: string) => Promise<void>; };
};
```

### Sync rule (PDF: "without manual page refresh")
Every successful mutation calls **both** `inventory.refresh()` and
`holds.refresh()` before resolving. This is the simplest possible
"invalidate after mutation" pattern and avoids adding React Query.

A 10-second polling fallback on the holds slice keeps countdowns honest
and surfaces server-side expirations.

## 4. API Client

`src/api/client.ts` — single `fetch` wrapper:
- Reads base URL from `import.meta.env.VITE_API_BASE_URL`.
- Throws a typed `ApiError { status, code, message, details }` parsed from
  the backend's ProblemDetails payload.
- All callers go through this — never raw `fetch` in components.

## 5. UX Details

- Loading: each component reads `loading` flag from its slice; show `<Loader/>`.
- Errors: each slice exposes `error`; rendered as `<ErrorBanner/>` above the
  affected component. Validation errors map field-by-field where possible.
- Confirmation: releasing a hold opens `ConfirmDialog` to prevent accidental
  clicks (PDF says "with confirmation").
- TypeScript: `Hold`, `HoldItem`, `InventoryItem`, `HoldStatus`, request and
  response types live in `src/types/` and mirror `InventoryHold.Contracts`
  exactly.

## 6. Out of Scope (per PDF)

- Authentication / login screens
- React Router / multiple pages
- Pixel-perfect design / CSS framework
- SSR / Next.js
