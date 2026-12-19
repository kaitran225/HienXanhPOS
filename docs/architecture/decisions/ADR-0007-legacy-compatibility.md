# ADR-0007: Legacy API compatibility and checkout adapter ownership

- Status: Accepted baseline for Revision 2.1
- Date: 2026-12-19
- Source: `docs/superpowers/plans/2026-12-19-enterprise-razor-mvc-refactor.md` Baseline G and Task 16

## Context

The migration replaces a single-page vanilla JS app with Razor Pages page by page. Unmigrated screens must remain usable, response shapes must stay stable during migration, and legacy checkout must use the new transactional handler without Data repositories invoking Application code or creating DI cycles.

## Decision

- **Legacy SPA/API stays operational until Task 19.** During feature migration, existing legacy endpoint JSON shapes, status codes, and values remain identical; integration tests snapshot them. Each feature task adds a legacy parity test before deleting or retiring corresponding SPA code/route. Old route is retired only after the Razor Page returns equivalent data/actions under auth.
- **Legacy checkout flow (P1-05):**
  ```text
  Legacy API endpoint (POS.Web)
        → LegacyCheckoutRequestAdapter (POS.Application)
        → CheckoutHandler (POS.Application)
        → ICheckoutStore (POS.Application port)
        → SqliteCheckoutStore (POS.Data)
  ```
  Request adaptation lives in Application/Web, never a Data repository. `CheckoutRepository`/`ICheckoutRepository` are deleted in Task 16. Data references Application only for ports/planner, never `CheckoutHandler`/legacy adapter; `LegacyCheckoutDiTests` resolves the graph and an architecture test enforces it.
- **Checkout compatibility:** legacy SPA `app.js` patched **before** enabling the new checkout path to generate/retain `clientRequestId` per payload, reset on payload change/success, and send it in legacy payload. Response remains `{ result, receipt }`. Missing/empty key on `/api/orders/checkout` returns 400 after legacy patch. Legacy `CheckoutRequest.Username` is ignored by adapter; actor is authenticated identity.
- **CSRF compatibility (P1-01):** authentication and global antiforgery are enabled together in Task 4. All legacy mutation endpoints require valid token; legacy `app.js` `api()` wrapper fetches/caches token from `/api/antiforgery/token` and sends `RequestVerificationToken` header, refreshing once on token failure. No migration-window gap.
- **Authorization compatibility:** `PageAuthorizationConvention` and `AuthorizationCoverageTests` start in Task 4; feature tasks update folder map and role-matrix tests before adding pages; Task 19 finalizes coverage and removes temporary mappings rather than adding ad-hoc attributes.
- **Final cleanup (Task 19):** remove legacy SPA (`app.js`, `index.html`, `styles.css`), old endpoint maps, unused contracts, and allowlist entries; keep only controllers/pages: `/api/health`, `/api/pos/checkout`, `/api/admin/schema`, `/api/admin/query`, `/api/music/youtube` (and optional receipt page handler if needed). Program slims below 150 lines; line-limit allowlist empty.

## Consequences

- Two UI surfaces coexist temporarily but both use the same Application handlers/ports and antiforgery/auth.
- Data cleanup is deferred only until parity tests pass; no silent shape changes.
- Final architecture tests lock dependency direction and endpoint inventory.

## Tests

`ParityTestHelpers` + per-feature parity tests (Tasks 8–18), `LegacyCheckoutCompatTests`, `LegacyCheckoutDiTests`, `AntiforgeryTests` (legacy mutations), `AuthorizationCoverageTests`, `FinalArchitectureTests` (dependency graph, no dead legacy references, line-limit gate).
