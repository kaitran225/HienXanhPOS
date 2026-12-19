# Enterprise Razor Pages MVC Refactor Implementation Plan — Revision 2.1

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking. **Do not start Task 1 until this plan is audited and approved.**

**Goal:** Convert HienXanh POS from an ASP.NET Core JSON API + single-file vanilla JS SPA into a modular-monolith, three-layer MVC application using Razor Pages, with enterprise security, transaction reliability, observability, tests, and a hard 500-line limit per handwritten file.

**Architecture:** Logical layers: Presentation (`POS.Web` Razor Pages + thin AJAX controllers) → Business (`POS.Application` handlers/validators/pricing/ports) → Data (`POS.Data` SQLite repositories/stores/migrations/integrations). `POS.Core` holds dependency-free domain models and pure rules. The legacy SPA remains operational at unmigrated routes until each Razor Page replaces it, then is deleted.

**Tech Stack:** .NET 9, ASP.NET Core Razor Pages, cookie authentication + `PasswordHasher<T>`, SQLite via `Microsoft.Data.Sqlite` + DbUp (`dbup-sqlite`, existing 32 migrations), xUnit unit/integration/architecture tests, Serilog, Node 24 (`node:sqlite` for backup tooling), native ES modules (no frontend build step).

**Spec:** Decisions were captured in the architecture discussion and audits of 2026-12-19; Revision 2 resolved P0/P1 and additional items, and Revision 2.1 closes the remaining P1 (CSRF migration window, login stamp race, transaction contract, deterministic fingerprint, legacy checkout adapter ownership) and P2 safeguards (checkout actor, duplicate-line stock, admin resource limits, authorization convention rollout, monetary persistence precision). Open decisions locked for this plan:
- Keep SQLite + DbUp + raw parameterized SQL repositories (no EF Core rewrite).
- Keep existing project folder names `POS.Core` and `POS.Data`; add `POS.Application`.
- Auth roles: `Admin`, `Manager`, `Cashier`; custom cookie auth (no ASP.NET Core Identity/EF Core).
- Drop offline PWA; keep `manifest.webmanifest` + `icons/` + minimal static-asset-only `sw.js`.
- All handwritten `.cs`, `.cshtml`, `.js`, `.css`, `.sql` files ≤ 500 physical lines.

## Global Constraints

- UI copy is Vietnamese, sentence case. Money `{0:N0} ₫`, dates `dd/MM/yyyy`.
- Target `net9.0`; `POS.Web` keeps `<RollForward>Major</RollForward>`. Build with `dotnet build HienXanh.sln`; JS syntax with `node --check <file>`.
- Node version is **24.x** everywhere (confirmed Node v24.22.3; `node:sqlite` is available). Add `.nvmrc` with `24`; CI uses Node 24.
- Database: `data/hienxanh.db`; local override `POS.Web/appsettings.Local.json` (gitignored, optional). Backups go to `backups/` (gitignored).
- Migrations: only add new files named strictly `V<number>__description.sql`; next numbers are `V33`, `V34`, `V35` (one per task that needs it). Never edit an applied migration.
- Keep existing API JSON shapes (`/api/bootstrap`, `/api/analytics/summary`, `/api/sales-log`, `/api/orders/checkout`, etc.) working until legacy SPA/endpoints are removed in Task 19. Every feature migration keeps the legacy SPA usable for unmigrated routes and adds an explicit legacy-parity test before deleting old code.
- Dependency direction (enforced by architecture tests):

```text
POS.Core        → no project references (pure domain models, pure rules)
POS.Application → POS.Core only (handlers, validators, pricing, ports)
POS.Data        → POS.Core + POS.Application (implements Application-owned ports)
POS.Web         → POS.Application + POS.Data (presentation + DI composition only)
```

- New repository/store/port interfaces live under `POS.Application/Abstractions`; Data implements them. Legacy `POS.Core.Contracts` interfaces stay until their feature is migrated, then move to `POS.Application/Abstractions`; `POS.Core` ends with no persistence or tech contracts.
- `POS.Core` and `POS.Application` contain no ASP.NET Core, SQLite, file-system, process, or UI types. No `POS.Web` PageModel accesses a repository directly.
- All handwritten source files ≤ 500 physical lines; `scripts/check-file-lines.mjs` is the gate.
- No frontend bundler: native ES modules only. CSS split into files linked from layout.
- Minimal service worker: cache only versioned static assets (`css/`, `js/`, `icons/`, `images/`, manifest), never HTML navigations or `/api/`; activate deletes obsolete cache versions.
- All business money math uses `decimal` in `POS.Core`/`POS.Application`; never `double`/`float` for authoritative totals, discounts, tax, change, or points value.
- Business dates/times use configured business timezone, never host timezone or SQLite `'localtime'` for business rules.
- Audit fixes landing during conversion: reject underpayment/short cash, fix customer search (name OR phone), atomic refunds, option `extra_price` in pricing, receipt local time, category-missing 404, shift ownership/state validation, product save must not wipe cached `cost_price`.

## Architecture Decision Baseline (Gate 0 — settled before Task 1)

### A. Transaction ownership and SQLite strategy (P0-01, P0-03)
- **Ownership:** Application handlers own the use-case transaction boundary through an Application port implemented by Data (`ICheckoutStore`, `IOrderTransactionStore`, etc.). Application never opens connections or runs SQL; Data never makes pricing/policy decisions.
- **SQLite connection settings on every connection:** `ForeignKeys = true`, `DefaultTimeout = 5` (5s busy timeout). Initializer also runs `PRAGMA journal_mode=WAL;`, `PRAGMA synchronous=NORMAL;`, `PRAGMA busy_timeout=5000;` and verifies `PRAGMA foreign_keys`/`PRAGMA journal_mode`.
- **Write transactions (single supported mechanism):** use `Microsoft.Data.Sqlite` `connection.BeginTransaction(deferred: false)` (the non-deferred overload issues `BEGIN IMMEDIATE`). Do **not** execute manual `BEGIN`/`COMMIT`/`ROLLBACK` SQL and do not mix raw SQL transactions with `SqliteTransaction`. All Data commands created inside a transaction must come from `context.CreateCommand(sql)` which sets `command.Transaction = tx`.
  - Runner contract in `POS.Data/Persistence/SqliteTransactionRunner.cs`:
    ```csharp
    public static async Task<Result<T>> ExecuteImmediateAsync<T>(
        IDbConnectionFactory factory,
        Func<SqliteTransactionContext, CancellationToken, Task<Result<T>>> work,
        CancellationToken ct = default);
    ```
    `SqliteTransactionContext` is a Data-internal class exposing `SqliteConnection Connection`, `SqliteTransaction Transaction` (never exposed outside Data), and `SqliteCommand CreateCommand(string sql)` (always sets `Transaction`).
  - Runner owns connection, transaction, commit, rollback, and disposal: it opens connection, starts `BeginTransaction(deferred: false)`, invokes `work`, then **commits only when `work` returns `Result.IsSuccess`**; if `work` returns `Result.Failure`, throws, or `ct` is cancelled, it rolls back and returns/throws accordingly (a `Result.Failure` must roll back, never commit because no exception was thrown). `await using` disposal is guaranteed in every path; `DbTransaction` is never returned to callers. Rollback failures are logged without hiding the original error. Checkout/refund/login failure paths must not swallow exceptions.
  - Used for operations that read-then-write: checkout, refund, login failure/lockout update, initial admin seed, shift close, conversion replace where atomic.
- **Retries:** a shared `SqliteRetry` helper retries only idempotent/read-only or standalone operations on `SQLITE_BUSY`/`SQLITE_LOCKED` (error codes 5/6): max 3 attempts, delays 50/100/200 ms + jitter. **Never retry a whole checkout/refund blindly**; any retry of checkout must re-enter the idempotency-key check. Transaction failures roll back all mutations.
- **Stock:** conditional SQL `UPDATE menu_items SET quantity = quantity - @Qty WHERE id = @Id AND quantity >= @Qty`; 0 rows affected ⇒ failure/rollback (`out_of_stock`). No clamping to zero; no oversell.
- **FK:** enabled on every connection; no orphan lines/options/refunds/audit rows. Duplicate key errors map to 409 Vietnamese message; `SQLITE_BUSY` exhausted maps to 503/409 explicit retryable message (JSON for API).
- **Multi-table operations:** checkout (order, details, options, stock, table, customer points, audit), refund (balance check + insert + audit), initial admin seed all atomic inside Data transactions.

### B. Idempotency semantics and deterministic fingerprint (P0-01, P0-02, P1-04, P2-01, P2-02)

- Request field `clientRequestId` is required for new checkout (`PosCheckoutController` and adapted legacy endpoint). Validate trimmed value, length 8–64, chars `[A-Za-z0-9_-]` (UUID recommended).
- Orders table stores `client_request_id TEXT NULL`, `request_fingerprint TEXT NULL`, `receipt_snapshot TEXT NULL`; unique partial index `UX_orders_client_request_id ON orders(client_request_id) WHERE client_request_id IS NOT NULL`.
- **Same key + same fingerprint:** return the original persisted `{ result, receipt }` snapshot (`orders.receipt_snapshot`; never recompute with current menu/price/config). `200 OK`.
- **Same key + different fingerprint:** `409 Conflict` `{ error: "Mã yêu cầu đã được dùng cho đơn hàng khác." }`; never return the other order.
- **Retention:** keys live as long as the order row (no expiry/cleanup); unique globally. Same key after refund/void still returns original receipt/result with 200. A new order requires a new key.
- **Legacy SPA (P0-02):** patch `app.js` checkout flow **before** enabling the new checkout path: generate UUID at first checkout submit, store `state.checkout.clientRequestId`; keep same key while payload is unchanged across retries/timeouts; reset on cart/options/quantity/amount/method/payment/coupon/note change or successful checkout. Legacy request includes `clientRequestId`; legacy response `{ result, receipt }` shape unchanged. Missing/empty key on `/api/orders/checkout` is 400 after Task 16 (legacy client patched first); never generate a server-side key per attempt.
- **Lost response retry:** client resends same key; server returns persisted receipt snapshot; no second order.

#### B.1 Fingerprint canonicalization (format version `v1`)

- `requestFingerprint = "v1:" + lowercase hex SHA-256(canonical UTF-8 JSON bytes)`; no BOM; UTF-8 without normalization beyond rules below.
- Canonical JSON rules: no whitespace, standard JSON escapes via `System.Text.Json` with `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` (non-ASCII literal; `"`/`\`/control chars escaped), lowercase `true`/`false`/`null`, integers as JSON numbers with no decimal point/exponent. Object properties emitted in the exact alphabetical order listed below using `Utf8JsonWriter` (never rely on reflection/record property order). `clientRequestId` is excluded from the canonical object (key is separate).
- Top-level property order (exact):
  `actorUsername`, `amountPaid`, `couponCode`, `customerId`, `customerName`, `deliveryAddress`, `deliveryFee`, `lines`, `note`, `paymentMethod`, `phoneNumber`, `redeemPoints`, `serviceType`, `tableId`.
- `lines` array: canonical line objects sorted by their own canonical JSON string with `StringComparer.Ordinal` (line order is NOT semantically significant). Duplicate identical lines are retained as repeated entries (not merged) in the array; stock validation/deduction aggregates quantities per `menuItemId` across all lines. Each line property order: `isCombo` (bool), `menuItemId` (int), `note` (string or null), `optionValueIds` (array of ints, deduplicated then sorted ascending numeric; duplicates collapse), `quantity` (int > 0).
- String normalization for all fields: Unicode NFC (`NormalizationForm.FormC`), trim leading/trailing whitespace. Required non-blank fields (`actorUsername`, `paymentMethod`, `serviceType`) reject blank after trim. Optional strings (`couponCode`, `customerName`, `deliveryAddress`, `note`, line `note`, `phoneNumber`): `null`, empty, and whitespace-only all normalize to JSON `null`; otherwise trimmed NFC value (internal whitespace preserved exactly).
- Field-specific normalization:
  - `actorUsername`: from authenticated identity (never client DTO; see P2-01), trim + NFC + lowercase invariant.
  - `amountPaid`, `deliveryFee`: input `decimal`, round `MidpointRounding.AwayFromZero` to 0 decimals; reject negative; serialize as integer JSON number (e.g. `20000`); `-0` normalized to `0`.
  - `couponCode`: trimmed NFC, then uppercase invariant (`ToUpperInvariant`); blank ⇒ null.
  - `customerId`, `tableId`: null or positive int (> 0; 0/negative rejected, never coerced).
  - `customerName`, `deliveryAddress`, `note`, `phoneNumber`: trimmed NFC per optional-string rule; phone digits/format preserved as entered after trim (no punctuation rewrite).
  - `paymentMethod`: trim, case-insensitive map to canonical set `Cash`, `Card`, `Transfer`, `QR`; unknown rejected.
  - `serviceType`: trim, case-insensitive map to canonical set `Dine-in`, `Takeaway`, `Delivery` (accept legacy spellings `Dine-in`/`dinein`; unknown rejected).
  - `redeemPoints`: int ≥ 0 (0 default).
  - `lines`: non-empty; each `quantity` > 0; `menuItemId` > 0; `isCombo` bool; option IDs > 0 deduplicated sorted ascending.
- **Do not merge duplicate cart lines in the fingerprint**; duplicate option IDs collapse; line order ignored via canonical sort. Same logical payload sent with reordered lines or duplicate option IDs produces the same fingerprint; two lines of qty 1 vs one line qty 2 produce different fingerprints (different payloads) but identical pricing and stock aggregation.
- **Versioning:** any future change to fields/order/normalization requires a new prefix (`v2:`) and explicit compatibility rule; `v1:` algorithm must remain frozen and pinned by these fixed test vectors:
  | Vector | Input summary | Canonical JSON (UTF-8, exact) | Expected fingerprint |
  |---|---|---|---|
  | A | actor `Admin`, amount 20000, line item 1 qty 2 options `[2,2]` note `" ít đá "`, note `" khách quen "`, cash, phone `" 0901234567 "`, Dine-in, coupon/table null, fee 0 | `{"actorUsername":"admin","amountPaid":20000,"couponCode":null,"customerId":null,"customerName":null,"deliveryAddress":null,"deliveryFee":0,"lines":[{"isCombo":false,"menuItemId":1,"note":"ít đá","optionValueIds":[2],"quantity":2}],"note":"khách quen","paymentMethod":"Cash","phoneNumber":"0901234567","redeemPoints":0,"serviceType":"Dine-in","tableId":null}` | `v1:3a4245b25e7a2b755a7a1799b665d80b7e394de049bea21627952fe2c5fa3864` |
  | B | actor `cashier`, amount 55000, coupon `" code "`, customer 7 `"An"`, fee 5000, lines item 2 qty 1 options `[5,3,3]` + item 1 qty 2 combo note `" bớt đá "` (reversed input order), note null/blank, Transfer, phone empty, redeemPoints 10, Takeaway, table 3 | `{"actorUsername":"cashier","amountPaid":55000,"couponCode":"CODE","customerId":7,"customerName":"An","deliveryAddress":null,"deliveryFee":5000,"lines":[{"isCombo":false,"menuItemId":2,"note":null,"optionValueIds":[3,5],"quantity":1},{"isCombo":true,"menuItemId":1,"note":"bớt đá","optionValueIds":[],"quantity":2}],"note":null,"paymentMethod":"Transfer","phoneNumber":null,"redeemPoints":10,"serviceType":"Takeaway","tableId":3}` | `v1:7fbb897d41222ed1a595d3890cd5c99d094badf0a1c3712ece3504028b0d7392` |
  Tests must pin both exact canonical strings and hashes, plus equivalence inputs producing the same hash and non-ASCII NFC normalization.
### C. Money and rounding rules (P1-05)
All money is VND (0 decimals), calculated with `decimal`, rounded at every defined checkpoint with `MidpointRounding.AwayFromZero` to 0 decimal places. **Persistence policy (P2-05):** new monetary columns created from V34 onward use SQLite `INTEGER` đồng (e.g. snapshot option extra price). Existing SQLite monetary columns (`REAL` affinity) remain for backward compatibility, but Data only writes/reads whole đồng values through `Money.ToDb(decimal)` → `long` (normalizes/rounds and rejects fractional đồng) and `Money.FromDb(...)` → `decimal`; never pass binary `double`/`float` into pricing, never do decimal money math in SQLite REAL arithmetic. Report reads sum in C# decimal from whole-đồng values; any SQL aggregation of legacy REAL columns must cast to integer đồng (`CAST(ROUND(col) AS INTEGER)`) and is tested for exact values.
1. **Line unit price** = `menu_items.sell_price` + sum of `product_option_values.extra_price` for selected option values belonging to that item (surcharges per unit; negative extra price rejected; stored/priced as whole đồng). Validation rejects option value not linked to item, unknown item, quantity ≤ 0.
2. **Subtotal** = sum over lines of `Round(unitPrice * quantity, 0)`.
3. **Discount** = one coupon code (case-insensitive trim, `discounts` table; must be `is_disabled = 0` and `start_date <= businessToday <= end_date`; date checks use business timezone). Percentage applies to entire subtotal including option surcharges: `Round(subtotal * percentage / 100, 0)`, capped at subtotal. `discounts.menu_item_id` is not used for order-level coupons unless a future rule explicitly scopes it; item-level discounts stay informational for now.
4. **Points redemption** = only for attached customer, configured `Loyalty:ValuePerPoint`; `pointsDiscount = Round(redeeming * valuePerPoint, 0)`; redeem cap = `min(requested, customer available points, floor((subtotal - couponDiscount) / valuePerPoint))`; redeemed points apply after coupon discount and before tax; they cannot reduce the taxable base below zero; `orders.discount_amount` = couponDiscount + pointsDiscount (preserves existing result shape; `points_redeemed` separately records points).
5. **Tax** = exclusive, `Round((subtotal - discount_amount) * Tax:Rate, 0)`; option surcharges are taxable; delivery fee is **not taxable**.
6. **Delivery fee** = `max(0, request.DeliveryFee)`; added after tax. Total = `subtotal - discount_amount + tax_amount + delivery_fee`; total never negative.
7. **Payment validation:** payment methods canonical `Cash`, `Card`, `Transfer`, `QR`. Cash requires `amountPaid >= total` — otherwise reject `insufficient_payment`; `change = amountPaid - total`. Non-cash requires `amountPaid == total`, or omitted/0 normalized to total before validation; no change (`change = 0`); amount below total rejected. Negative amounts, or amounts with fractional đồng after normalization, always rejected. Client defaults cash input to total.
8. **Points earned** = only when a customer is attached and payment is complete: `floor(total / Loyalty:EarnPerAmount) * Loyalty:EarnPoints`; awarded in same checkout transaction; redeemed + earned update done atomically.
9. Optional `DiscountAmount` remains total discount (coupon + points value) for legacy response compatibility.
10. **Duplicate cart lines (P2-02):** line-level pricing keeps each line; stock validation and conditional deduction aggregate total required quantity per `menuItemId` across all lines (including different option combinations/combos). If combined required quantity exceeds stock ⇒ whole checkout fails/rolls back with `out_of_stock`; no line-by-line partial decrement. Test: two lines individually ≤ stock but sum > stock must fail with stock unchanged.

### D. Business timezone and UTC contract (P1-03)
- Config `Business:TimeZone` IANA ID, default `Asia/Ho_Chi_Minh`; validated at startup with `TimeZoneInfo.FindSystemTimeZoneById`; invalid/missing default fallback only if absent? Invalid configured value fails startup; absence uses default.
- All persisted timestamps are UTC text `yyyy-MM-dd HH:mm:ss` (`datetime('now')`/C# UTC formatted via clock). No DST assumption in queries; timezone conversion always via `TimeZoneInfo`.
- Application port `IBusinessClock` (`POS.Application/Abstractions`):
  ```csharp
  public interface IBusinessClock
  {
      TimeZoneInfo TimeZone { get; }
      DateTime UtcNow { get; }
      DateOnly BusinessToday();
      DateTime ToUtc(DateOnly businessDate, TimeOnly localTime);
      (DateTime FromUtcInclusive, DateTime ToUtcExclusive) LocalDateRangeToUtc(DateOnly from, DateOnly to);
  }
  ```
  Implementation `SystemBusinessClock` uses configured `Business:TimeZone`; tests use `FixedBusinessClock`.
- Local business date for a UTC timestamp: `TimeZoneInfo.ConvertTimeFromUtc(utc, clock.TimeZone)` → `DateOnly`.
- Reports/grid queries derive UTC boundaries from local dates: `[from 00:00 local → UTC, (to+1) 00:00 local → UTC)` and use `created_at >= @FromUtc AND created_at < @ToUtc`.
- Sales-log `hasPosOrders` per `sale_date`: Data compares `orders.created_at` against the UTC range for that business date using `IBusinessClock`; never SQLite `'localtime'`.
- Hourly report: load order timestamps + total within UTC range, group by `ConvertTimeFromUtc(created_at, tz).Hour` in C# (Repository/Application using clock), not SQLite `'localtime'`.
- Discount date checks, shift dates, receipt display, and backup filenames use business clock/local time; receipt prints local `dd/MM/yyyy HH:mm`.

### E. Authentication, session lifecycle, cookie deployment profiles (P0-05, P1-01)
- Users schema (V33): `users(id, username UNIQUE COLLATE NOCASE, display_name, role CHECK IN ('Admin','Manager','Cashier'), password_hash, security_stamp TEXT NOT NULL, is_active INTEGER NOT NULL DEFAULT 1, failed_attempts INTEGER NOT NULL DEFAULT 0, lockout_until TEXT NULL, created_at, updated_at)`.
- Password hashing via `PasswordHasher<AppUser>` behind Application port `IPasswordHasher`.
- Roles/policies: `AdminOnly` (Admin), `ManagerOrAdmin` (Manager, Admin); all authenticated users can access POS/Orders/Customers/Shift/Music; `AdminOnly` for Admin/Settings; `ManagerOrAdmin` for Menu/Inventory/Recipes/Finance/SalesLog/Reports; Shift end ownership rules in Task 14.
- **Cookie security modes** configured `Auth:CookieSecurityMode`:
  | Deployment profile | Setting | Cookie `SecurePolicy` | Notes |
  |---|---|---|---|
  | Local development (`Development`) | default `SameAsRequest` | `SameAsRequest` | localhost HTTP allowed |
  | Production HTTPS | default `Always` | `Always` | HTTPS/reverse proxy/Tailscale HTTPS; forwarded headers configured if proxy |
  | Trusted LAN HTTP | explicit `TrustedLanHttp` | `SameAsRequest` | explicit opt-in, logs startup warning; documented risk |
  Production fails startup unless `CookieSecurityMode` is explicitly `TrustedLanHttp` or HTTPS-only `Always`; never silently allow insecure cookies in Production.
- **Session lifecycle:** 8-hour absolute session (`ExpireTimeSpan = 8h`, `SlidingExpiration = false`), HttpOnly, `SameSite=Lax`, no persistent "remember me". Cookie carries `NameIdentifier`/username/role + `security_stamp` claim. `OnValidatePrincipal` loads user each request (short cache not allowed for correctness; SQLite lookup cheap) and rejects if user missing, `is_active = 0`, role changed, or stamp mismatch; rejects sign out + clears cookie. Password change/role change/disable rotates `security_stamp` (invalidates all sessions; password change requires re-login). Logout POST with antiforgery clears cookie.
- **AJAX challenges:** cookie events `OnRedirectToLogin`/`OnRedirectToAccessDenied`: if path starts `/api/` or request has `X-Requested-With: XMLHttpRequest` or `Accept` JSON, return `401`/`403` JSON `{ error, code }`; otherwise redirect to `/Account/Login` / `/Account/AccessDenied`. Applies to all API controller/page-handler AJAX routes.
- **Lockout/login race concurrency (P1-01, P1-02):** failed login updates are atomic SQL `UPDATE ... SET failed_attempts = failed_attempts + 1, lockout_until = CASE ... END WHERE id=@Id RETURNING ...`; success uses the observed security stamp in the conditional update:
  ```sql
  UPDATE users
  SET failed_attempts = 0,
      lockout_until = NULL
  WHERE id = @Id
    AND is_active = 1
    AND security_stamp = @ExpectedSecurityStamp
    AND (lockout_until IS NULL OR lockout_until <= @NowUtc);
  ```
  If 0 rows updated (password reset/role change/disable/lockout landed during verification), reject login with the generic message and do not issue a cookie. Lockout threshold 5 failures, 15 min. Initial admin seeding uses a single immediate transaction with `INSERT ... WHERE NOT EXISTS (SELECT 1 FROM users)` and unique username; concurrency-safe.

### F. Admin SQL console restrictions (P0-04, Task 17)
- Primary protection is SQLite capability restriction, not keyword parsing:
  - Dedicated connection with `Mode=ReadOnly`, `Pooling=false`; `PRAGMA query_only=ON;`.
  - Disable extension loading (never call `EnableExtensions`; authorizer denies `load_extension` function).
  - Register a SQLite authorizer via `SQLitePCL.raw.sqlite3_set_authorizer` on the dedicated connection allowlisting only `SQLITE_SELECT`, `SQLITE_READ` on explicitly allowed business tables, `SQLITE_FUNCTION` for safe scalar functions (deny `load_extension`, `writefile`, `readfile`, system functions), and `SQLITE_RECURSIVE`; deny all `INSERT/UPDATE/DELETE/DDL/ATTACH/DETACH/PRAGMA/TRANSACTION/SAVEPOINT/ANALYZE/REINDEX`, and deny `SQLITE_READ` on `users`, `sqlite_master`, `sqlite_schema`, `sqlite_temp_master`, `pragma_*` table-valued functions. This prevents reading password hashes/auth records even with clever SQL.
  - Schema endpoint uses a separate fixed allowlist query for business table names/columns, excluding `users`/credential columns; never exposes `password_hash`/`security_stamp`.
  - Single-statement execution: reject any `;` except optional trailing, reject empty/comment-only, strip comments before secondary keyword check. Keyword deny list (`INSERT|UPDATE|DELETE|DROP|ALTER|CREATE|ATTACH|DETACH|PRAGMA|VACUUM|REPLACE|REINDEX|ANALYZE|WITH ...` only allow CTE ending in SELECT) is **defense in depth only**.
  - Limits while **stepping/reading**, not after loading (P2-03): dedicated connection uses `SQLitePCL.raw` statement stepping (`sqlite3_prepare_v2`/`sqlite3_step`/`sqlite3_column_*`) with `sqlite3_progress_handler` invoked during prepare/step that aborts when elapsed > 5s, `CancellationToken` is cancelled, or accumulated output bytes exceed cap; set connection limits via `sqlite3_limit` (`SQL_LENGTH` 10 KB, `COLUMN` 32, `LENGTH` 64 KB per value, `EXPR_DEPTH` 50, `COMPOUND_SELECT` 4, `VDBE_OP` 100000); reject `WITH RECURSIVE`; before copying each value inspect `sqlite3_column_bytes` and reject or truncate values > 64 KB (return `truncated=true` for oversized value, do not allocate), stop at 500 rows or 512 KB total result bytes mid-stream; command timeout 5s; rate limit 10 queries/min per user. Tests cover recursive CTE, expensive cross join timeout, oversized single text/blob, cancellation during materialization.

### G. Legacy API compatibility strategy
- Legacy SPA/API stays operational until Task 19. Responses/statuses for legacy endpoints must remain identical during feature migration; integration tests snapshot shapes/values.
- Checkout compatibility: patch legacy SPA idempotency key first; preserve `{ result, receipt }` response object; legacy `CheckoutRequest` gains optional `clientRequestId` mapped by an adapter in `POS.Application`/`POS.Web` into the new `CheckoutHandler`; missing key rejected after Task 16 only when legacy client is already patched. **Adapter ownership (P1-05):** `Legacy API endpoint → LegacyCheckoutRequestAdapter (Application/Web) → CheckoutHandler → ICheckoutStore → SqliteCheckoutStore`; Data repositories never invoke Application handlers. Delete `ICheckoutRepository`/`CheckoutRepository` in Task 16 and prove DI graph resolves without cycles.
- Feature tasks add a parity test before deleting corresponding legacy SPA code/route; old route unreachable only after new Razor Page returns equivalent data/actions under auth.
- **CSRF during migration (P1-01):** from the moment authentication is enabled (Task 4), **every cookie-authenticated mutation endpoint** — legacy `/api/*` POST/PUT/PATCH/DELETE (checkout, refund, customers, ingredients/conversions, menu items, categories, discounts, finance, sales-log, recipes, shifts, music, admin query/schema mutations) and all Razor Page POST handlers/controllers — requires a valid ASP.NET Core antiforgery token. No progressive postponement. Implementation: global `AntiforgeryValidationMiddleware` validates unsafe methods using `IAntiforgery.ValidateRequestAsync` (reads form field `__RequestVerificationToken` or header `RequestVerificationToken`); `GET /api/antiforgery/token` returns `{ token }` from `IAntiforgery.GetAndStoreTokens` and sets the antiforgery cookie; legacy SPA `api()` wrapper fetches/caches token after login and sends `RequestVerificationToken` header on every mutating request (refreshes once on token failure); Razor forms include `<form method="post">`/`@Html.AntiForgeryToken()` automatically; login/logout POST also protected. Exemptions only non-mutating GET/HEAD/OPTIONS and explicitly marked anonymous `/api/health`. Tests prove legacy mutations without token are rejected from Task 4 onward.

## Review Focus

1. **Checkout race/idempotency/fingerprint:** same key + same payload returns persisted receipt once; same key + different payload 409; fixed fingerprint vectors remain stable; duplicate cart lines aggregate stock per menu item; concurrent duplicate/lost-response retry/parallel stock attempts cannot double-order or oversell; failed checkout rolls back every mutation.
2. **Money/timezone correctness:** option surcharges, coupon, points cap, exclusive tax, non-taxable delivery fee, cash underpayment/change, decimal rounding; UTC stored orders around local midnight map to correct business date and hourly bucket.
3. **Auth/session/CSRF:** unauthenticated page redirects, API/AJAX returns 401 JSON; disabled/stamp-changed user rejected on existing cookie; password change invalidates all sessions; password/role change during login verification aborts login; antiforgery required on all cookie-authenticated mutations from Task 4 (legacy API included); central authorization convention coverage test from Task 4; cookie security profile fails closed in Production.
4. **SQLite concurrency/integrity/transactions:** FK rejects orphans on every connection; WAL/busy timeout; single `BeginTransaction(deferred:false)` mechanism; business `Result.Failure`, exceptions, and cancellation roll back and dispose; bounded busy retries only safe operations; migration/integrity/seed/cache failure prevents accepting traffic; whole-đồng decimal persistence round-trips.
5. **Privileged surfaces:** Admin SQL cannot read `users`/credential tables, run DDL/DML/ATTACH/load_extension/recursive CTE, multi-statements, expensive joins or oversized values; limits enforced while stepping/reading; Music converter cannot be abused with non-YouTube/redirect/argument-injection paths or unbounded subprocess output/time.

## Acceptance Test Matrix (required)

| Acceptance test | Owner task |
|---|---|
| Same checkout key + different payload → 409 | Task 16 |
| Concurrent checkout cannot oversell inventory | Task 16 |
| Concurrent refunds cannot exceed order total | Task 15 |
| Checkout retry after lost HTTP response returns original receipt | Task 16 |
| Failed checkout rolls back every DB mutation | Task 16 |
| Concurrent failed logins cannot bypass lockout | Task 4 |
| Disabled user cannot continue existing session | Task 4 |
| Admin SQL cannot read password hashes (or `users`/schema) | Task 17 |
| Orders around local midnight aggregate/date correctly | Tasks 12, 13 (clock tests in Task 4/6) |
| Migration failure prevents startup | Task 6 |
| Legacy SPA remains functional after each migrated feature | Tasks 8–18 parity tests |
| Backup restores and passes integrity check | Task 6 |
| Legacy mutation without antiforgery token rejected | Task 4 |
| Password changed during login verification | Task 4 |
| Role changed during login verification | Task 4 |
| Authorization coverage after every feature migration | Tasks 4, 8–19 |
| Business failure rolls back immediate transaction | Task 6 |
| Cancellation rolls back transaction | Task 6 |
| Transaction exception/disposal cleanup | Task 6 |
| Canonical fingerprint fixed test vectors | Task 16 |
| Legacy checkout adapter resolves without DI cycles | Task 16 |
| Duplicate cart lines cannot oversell stock | Task 16 |
| Admin query oversized value rejected/truncated | Task 17 |

---

## Task 0 (Gate Checkpoint): Record ADRs and lock decisions

**Files:**
- Create: `docs/architecture/decisions/ADR-0001-transactions-and-sqlite.md`, `ADR-0002-idempotency.md`, `ADR-0003-money-rules.md`, `ADR-0004-timezone.md`, `ADR-0005-auth-session-cookie-profiles.md`, `ADR-0006-admin-sql-security.md`, `ADR-0007-legacy-compatibility.md`
- Create: `docs/architecture/README.md` (index + links to this plan)

**Interfaces:**
- Consumes: Architecture Decision Baseline above; approval of this plan.
- Produces: short ADR records (context, decision, consequences, test references) mirroring sections A–G; no source changes.

- [x] **Step 1: Write the seven ADRs** using the exact decisions in Baseline A–G (do not leave TBDs; if audit changes a rule, update ADR and plan before Task 1).
- [x] **Step 2: Verify** every later task references the relevant ADR; `node scripts/check-file-lines.mjs` does not apply to ADR docs but keep each doc <500 lines.
- [x] **Step 3: Commit** `docs/architecture/decisions` and `docs/architecture/README.md` with message `record enterprise architecture decisions`.

## Phase 0 — Guardrails and host foundation

### Task 1: File-size gate with legacy allowlist

**Files:**
- Create: `scripts/check-file-lines.mjs`
- Create: `scripts/legacy-large-files.json`
- Modify: `AGENTS.md` (add check command and 500-line rule)

**Interfaces:**
- Consumes: none.
- Produces: `node scripts/check-file-lines.mjs` exits 0 when every handwritten file ≤ 500 lines or is allowlisted at or below baseline; exits 1 listing violations.

- [ ] **Step 1: Implement exact counting rules**
  - Roots: `POS.Core`, `POS.Data`, `POS.Application` (when present), `POS.Web`, `tests`; skip path segments `bin`, `obj`, `node_modules`, and `POS.Web/wwwroot/Tools`.
  - Extensions case-insensitive: `.cs`, `.cshtml`, `.js`, `.css`, `.sql`.
  - Path normalization: repo-relative, forward slashes (`/`), lowercase for comparison on all OSes; allowlist uses POSIX paths.
  - Physical line count: read UTF-8, strip UTF-8 BOM, split on `\n`; a single trailing newline does not count as an extra line; CRLF/Bare CR normalized to `\n`. Count blank and comment lines. Empty file = 0 lines.
  - Allowlist `scripts/legacy-large-files.json`: `{ "path": lineCount }`. Violations: non-allowlisted file > 500; allowlisted file > recorded baseline; allowlisted file missing (must prune); allowlisted file shrunk → pass with message to lower baseline.
- [ ] **Step 2: Initialize allowlist** with current violators: `POS.Web/wwwroot/app.js: 3572`, `POS.Web/wwwroot/styles.css: 834`, `POS.Web/ApiEndpoints.cs: 764`, `POS.Data/Repositories/NotebookRepository.cs: 579`.
- [ ] **Step 3: Verify** `node scripts/check-file-lines.mjs` exits 0 with four allowed legacy files.
- [ ] **Step 4: Document/commit** `git add scripts/check-file-lines.mjs scripts/legacy-large-files.json AGENTS.md && git commit -m "add file-size guardrail with legacy allowlist"`.

### Task 2: Build hygiene, central packages, solution skeleton, dependency tests

**Files:**
- Create: `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `.nvmrc`
- Create: `POS.Application/POS.Application.csproj`
- Create: `tests/POS.Domain.Tests/POS.Domain.Tests.csproj`, `tests/POS.Application.Tests/POS.Application.Tests.csproj`, `tests/POS.IntegrationTests/POS.IntegrationTests.csproj`, `tests/POS.ArchitectureTests/POS.ArchitectureTests.csproj`
- Create: `tests/POS.ArchitectureTests/LayerDependencyTests.cs`
- Create: `POS.Application/Common/Result.cs`, `POS.Application/Common/Error.cs`, `POS.Application/Common/Exceptions.cs` (`ValidationException`, `NotFoundException`, `ConflictException`)
- Modify: `HienXanh.sln`, `POS.Web/POS.Web.csproj`, `POS.Data/POS.Data.csproj`, `POS.Core/POS.Core.csproj`, `POS.Web/Program.cs` (`public partial class Program { }`)
- Remove unused Core packages (`Newtonsoft.Json`, `PropertyChanged.Fody`, `QRCoder`, `Microsoft.Extensions.Configuration.Abstractions`) after grep confirms zero usage.

**Interfaces:**
- Consumes: Task 0 ADRs, Task 1 script.
- Produces:
```csharp
namespace POS.Application.Common;
public sealed record Error(string Code, string Message);
public readonly record struct Result(bool IsSuccess, Error? Error)
{
    public static Result Success() => new(true, null);
    public static Result Failure(Error error) => new(false, error);
}
public readonly record struct Result<T>(bool IsSuccess, T? Value, Error? Error)
{
    public static Result<T> Success(T value) => new(true, value, null);
    public static Result<T> Failure(Error error) => new(false, default, error);
}
```

- [ ] **Step 1: Build props and central packages**
  - `Directory.Build.props`: `TargetFramework net9.0`, `Nullable enable`, `ImplicitUsings enable`, `TreatWarningsAsErrors true` for src projects (not tests if noisy), analyzers enabled.
  - `Directory.Packages.props`: `ManagePackageVersionsCentrally true`, `CentralPackageTransitivePinningEnabled true`; move all package versions there; add explicit central `PackageVersion`/transitive pin for `SQLitePCLRaw.bundle_e_sqlite3` to latest patched version verified by `dotnet list package --vulnerable --include-transitive` (must report no high/critical before commit). Do not rely on unpinned transitive resolution.
  - `.nvmrc` = `24`; document Node 24 requirement.
- [ ] **Step 2: Create project dependency graph** exactly per Global Constraints: `POS.Data` references `POS.Core` + `POS.Application` (allowed; implements Application ports); `POS.Web` references `POS.Application` + `POS.Data`; `POS.Application` references `POS.Core` only; `POS.Core` references no project. Tests: Domain→Core; Application→Application+Core; Integration→Web; Architecture→all four src. Add all to solution.
- [ ] **Step 3: Dependency tests** assert assembly references:
  - Core: no `POS.*` project refs and no ASP.NET/SQLite assembly names.
  - Application: only `POS.Core` among project assemblies; no ASP.NET/SQLite.
  - Data: only `POS.Core` + `POS.Application` among project assemblies; no `POS.Web`.
  - Web: references only Application/Data among project assemblies.
  - Also scan source files for `using Microsoft.AspNetCore` / `using Microsoft.Data.Sqlite` in Core/Application (test fails if present).
- [ ] **Step 4: Verify** `dotnet build HienXanh.sln` 0 warnings/errors; `dotnet test HienXanh.sln`; `dotnet list package --vulnerable --include-transitive` clean; `node scripts/check-file-lines.mjs`.
- [ ] **Step 5: Commit.**

### Task 3: Strongly typed options, Serilog, correlation id, error handling, health checks

**Files:**
- Create: `POS.Web/Options/PosOptions.cs` (`ReceiptOptions`, `TaxOptions`, `LoyaltyOptions`, `StaffOptions`, `AuthOptions`, `DatabaseOptions`, `BusinessOptions`, `MusicOptions`)
- Create: `POS.Web/Hosting/OptionsRegistration.cs` (`ValidatePosConfiguration(IServiceProvider)` resolves every options value, validates timezone, auth profiles, non-secret requirements), `POS.Web/Hosting/ObservabilityRegistration.cs`
- Create: `POS.Web/Infrastructure/Middleware/CorrelationIdMiddleware.cs`, `ExceptionHandlingMiddleware.cs`
- Modify: `POS.Web/Program.cs`, `POS.Web/appsettings.json`
- Create: `tests/POS.IntegrationTests/TestWebAppFactory.cs`, `HostSmokeTests.cs`

**Interfaces:**
- Consumes: `POS.Application.Common` Result/exceptions.
- Produces:
  - Options as named in Architecture Decision Baseline D/E; `AuthOptions.CookieSecurityMode` enum/string with values `SameAsRequest`, `Always`, `TrustedLanHttp`; `BusinessOptions.TimeZone = "Asia/Ho_Chi_Minh"`.
  - `GET /health/live` → 200 `{"status":"ok"}` without DB; `GET /health/ready` → 200 when `SELECT 1` succeeds, 503 otherwise.
  - Exception handling: `ValidationException` / `NotFoundException` / `ConflictException` → 400/404/409 JSON for `/api` or JSON accept, else error page; `SqliteException` codes 19/787/1811 → 409; codes 5/6 exhausted busy → 503/409 retryable; **generic `InvalidOperationException` is NOT mapped to 400** — it is logged and returns 500; all legacy endpoints that throw `InvalidOperationException` for validation are converted to throw `ValidationException` (or return Result) as part of the same task so current UX preserved. No stack traces in responses.
  - `CorrelationIdMiddleware`: accepts/generates `X-Correlation-ID`, sets response header and log scope.
  - `TestWebAppFactory`: temp SQLite path per class, test configuration overrides, dispose removes temp dir.
- [ ] **Step 1: Add options + startup validation helper** (no DB init yet; `ValidatePosConfiguration` will be called by Task 6 startup runner; `ValidateOnStart` also enabled for host safety).
- [ ] **Step 2: Serilog** (`Serilog.AspNetCore`, console + rolling `logs/pos-.log`, daily, 14 retained, correlation ID enrichment); light up middleware.
- [ ] **Step 3: Health checks + error middleware**; keep `/api/health`; convert legacy validation throws to `ValidationException`/Result with exact existing JSON messages; verify legacy API error shapes.
- [ ] **Step 4: Tests** — health live/ready; `/api/health`; 404 JSON; validation exception mapping 400; generic InvalidOperationException mapping 500 (not 400); correlation ID echoed; options invalid timezone fails provider validation.
- [ ] **Step 5: Verify and commit.**

### Task 4: Authentication, RBAC, antiforgery, concurrency-safe lockout, session lifecycle

**Files:**
- Create: `POS.Data/Migrations/V33__Users_and_roles.sql`
- Create: `POS.Core/Models/AppUser.cs`
- Create: `POS.Application/Abstractions/IUserRepository.cs`, `IPasswordHasher.cs`, `IBusinessClock.cs`
- Create: `POS.Application/Security/UserRole.cs`, `LoginHandler.cs`, `CreateInitialAdminHandler.cs`, `ChangePasswordHandler.cs`, `RegisterUserHandler.cs`
- Create: `POS.Data/Repositories/UserRepository.cs` (atomic SQL update methods)
- Create: `POS.Web/Identity/AspNetPasswordHasher.cs`, `POS.Web/Infrastructure/Time/SystemBusinessClock.cs`, `POS.Web/Hosting/AuthRegistration.cs`, `POS.Web/Infrastructure/Security/InitialAdminSeeder.cs`
- Create: `POS.Web/Infrastructure/Security/AntiforgeryValidationMiddleware.cs`, `POS.Web/Controllers/Api/AntiforgeryController.cs` (`GET /api/antiforgery/token`)
- Create: `POS.Web/Infrastructure/Authorization/PageAuthorizationConvention.cs`
- Create: `POS.Web/Pages/Account/Login.cshtml`, `Login.cshtml.cs`, `Logout.cshtml.cs`, `AccessDenied.cshtml`, `AccessDenied.cshtml.cs`
- Modify: `POS.Web/Program.cs` (minimal `AddRazorPages`/`AddControllers`/`MapRazorPages`/`MapControllers`, middleware ordering), `POS.Web/ApiEndpoints.cs` (`/api/health` explicitly anonymous; all other legacy endpoints rely on fallback auth policy + global antiforgery middleware), `POS.Web/wwwroot/app.js` (legacy `api()` wrapper fetches/caches antiforgery token and sends `RequestVerificationToken` on mutating requests; refresh once on token failure)
- Create: `tests/POS.Application.Tests/Security/*.cs`, `tests/POS.IntegrationTests/AuthTests.cs`, `AuthConcurrencyTests.cs`, `SessionLifecycleTests.cs`, `AntiforgeryTests.cs`, `AuthorizationCoverageTests.cs`

**Interfaces:**
- Consumes: `AuthOptions`, `BusinessOptions`; defines `IBusinessClock` and `SystemBusinessClock` with exact signatures from Baseline D and uses the clock for lockout timestamps.
- Produces:
  - V33 users schema exactly as Baseline E (`security_stamp` included); unique username nocase.
  - `IUserRepository`:
    ```csharp
    Task<AppUser?> GetByUsernameAsync(string username, CancellationToken ct = default);
    Task<AppUser?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<bool> TryCreateInitialAdminAsync(AppUser user, CancellationToken ct = default); // immediate tx INSERT ... WHERE NOT EXISTS
    Task<FailedLoginState?> RecordFailedLoginAsync(int userId, DateTime nowUtc, int maxAttempts, TimeSpan lockoutDuration, CancellationToken ct = default); // atomic UPDATE...RETURNING
    Task<bool> TryCompleteSuccessfulLoginAsync(int userId, DateTime nowUtc, string expectedSecurityStamp, CancellationToken ct = default);
    Task<bool> ChangePasswordAsync(int userId, string newPasswordHash, string newSecurityStamp, CancellationToken ct = default);
    Task<bool> RotateSecurityStampAsync(int userId, string newSecurityStamp, CancellationToken ct = default);
    Task<int> CountAsync(CancellationToken ct = default);
    ```
    `TryCompleteSuccessfulLoginAsync` executes exactly Baseline E's conditional `UPDATE ... WHERE id=@Id AND is_active=1 AND security_stamp=@ExpectedSecurityStamp AND (lockout_until IS NULL OR lockout_until <= @NowUtc)`; 0 rows ⇒ false.
  - `IPasswordHasher { string Hash(string password); bool Verify(string hash, string password); }`; `AspNetPasswordHasher` wraps `PasswordHasher<AppUser>`; handler runs `Verify` even for unknown users against a fixed dummy hash to reduce timing/user enumeration.
  - `IBusinessClock` exact signature as Baseline D; `SystemBusinessClock(IOptions<BusinessOptions>)`.
  - `LoginHandler.HandleAsync(LoginRequest(string Username, string Password), ct)` → `Result<AuthenticatedUser(int Id, string Username, string DisplayName, string Role, string SecurityStamp)>`; max 5 failures/15 min lockout via `RecordFailedLoginAsync`; after password verification success calls `TryCompleteSuccessfulLoginAsync(user.Id, clock.UtcNow, user.SecurityStamp)` using the **observed** stamp; if false reject with generic failure and no cookie; all failures message `"Tên đăng nhập hoặc mật khẩu không đúng."`.
  - `CreateInitialAdminHandler` + `InitialAdminSeeder`: atomic `TryCreateInitialAdminAsync`, fail startup if no users and `InitialAdminPassword` empty, concurrent-safe.
  - Cookie auth: `ExpireTimeSpan=8h`, `SlidingExpiration=false`, `HttpOnly=true`, `SameSite=Lax`, `SecurePolicy` per Baseline E/AuthOptions; `OnValidatePrincipal` checks active + role/stamp match via repository and rejects/signs out; `OnRedirectToLogin/OnRedirectToAccessDenied` return 401/403 JSON for `/api`/AJAX, redirect otherwise.
  - Policies: `AdminOnly` (Admin), `ManagerOrAdmin` (Manager/Admin); fallback policy requires authenticated user; anonymous allow list `/Account/Login`, `/Account/AccessDenied`, `/health/live`, `/health/ready`, `/api/health`, `/api/antiforgery/token`, static files.
  - **Immediate CSRF protection (P1-01):** `GET /api/antiforgery/token` calls `IAntiforgery.GetAndStoreTokens(HttpContext)` and returns `{ token }` while setting the antiforgery cookie. `AntiforgeryValidationMiddleware` runs after authentication and rejects every unsafe HTTP method (`POST/PUT/PATCH/DELETE`) on `/api/*` and all cookie-authenticated page/controller endpoints unless `IAntiforgery.ValidateRequestAsync(context)` succeeds (header `RequestVerificationToken` or form field `__RequestVerificationToken`); only GET/HEAD/OPTIONS and explicitly anonymous `/api/health` are exempt; no mutation endpoint exempt. Login/logout forms include antiforgery tokens. Legacy `app.js` `api()` wrapper fetches/caches the token before first mutation (and after login), sends header on every mutation, retries once with refreshed token on 400 token errors. This applies from Task 4 onward, not Task 19.
  - `PageAuthorizationConvention` registered in `AddRazorPages`: folder→policy map created here and extended by each feature task **before** adding pages: `/Account/Login`, `/Account/AccessDenied` → anonymous; `/Admin`, `/Settings` → `AdminOnly`; `/Menu`, `/Inventory`, `/Recipes`, `/Finance`, `/SalesLog`, `/Reports` → `ManagerOrAdmin`; `/Pos`, `/Orders`, `/Customers`, `/Shift`, `/Music` → authenticated default; unmapped folders fail closed to authenticated default. `AuthorizationCoverageTests` enumerates every Razor Page via `IActionDescriptorCollectionProvider` and asserts exactly one resolved policy/allow-anonymous metadata; integration role matrix asserts expected 200/403 for each page as it is added. No page relies on ad-hoc attributes.
  - Rate limiter policy `login`: 10 POST/min per IP on `/Account/Login`.
- [ ] **Step 1: Migration + repository tests** — atomic failure increments; 20 concurrent failures lose no increments; TryComplete returns false if locked/disabled/stamp mismatch; conditional password/role change rotates stamp; concurrent initial admin seed creates exactly one user.
- [ ] **Step 2: Handler tests** — success/failure/lockout/expiry, disabled rejected, role mapping, dummy hash unknown user, password/role change during login verification: test decorator `IPasswordHasher` pauses inside `Verify`, parallel test calls `ChangePasswordHandler`/`RotateSecurityStampAsync`, then releases Verify → `LoginHandler` returns generic failure, no cookie; same test for role change and disable.
- [ ] **Step 3: Login/Logout pages + antiforgery middleware**; register `PageAuthorizationConvention`; patch legacy `app.js` token wrapper; local-only ReturnUrl; AccessDenied.
- [ ] **Step 4: Wire auth + protect legacy API** (`/api/health` and `/api/antiforgery/token` anonymous); verify login CSS loads; production cookie profile validation. Antiforgery tests: list all mutating legacy endpoints (checkout, refunds, customers, ingredients/conversions, menu items, categories, discounts, finance, sales-log, recipes, shifts, music, admin queries) — each request without token returns 400/403; with same-session token works; token from another session rejected; invalid token rejected; GET endpoints unaffected; token endpoint sets cookie.
- [ ] **Step 5: Session/lockout/auth tests** — disabled user with existing valid cookie rejected on next request (page + API); password change rejects old cookie; 8h absolute/no sliding configured; unauthenticated `/api/bootstrap` JSON 401 (not 302); HTML redirected; role denied 403 JSON/HTML; concurrent failed logins cannot bypass lockout; `AuthorizationCoverageTests` passes for existing pages and asserts every future page must be covered.
- [ ] **Step 6: Verify/commit.**

### Task 5: Security headers, CSP compatibility, deployment profiles docs

**Files:**
- Create: `POS.Web/Infrastructure/Middleware/SecurityHeadersMiddleware.cs`
- Create: `POS.Web/wwwroot/js/theme-init.js` (moved from inline script in legacy `index.html` if CSP requires; or nonce approach)
- Modify: `POS.Web/Program.cs`, `POS.Web/appsettings.json`, `POS.Web/wwwroot/index.html` (only required CSP compatibility change), `docs/` deployment profile doc `docs/security/deployment-profiles.md`
- Create: `tests/POS.IntegrationTests/SecurityHeaderTests.cs`, `CspCompatibilityTests.cs`

**Interfaces:**
- Produces middleware headers: `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy: camera=(), microphone=(), geolocation=(), payment=()`, CSP `default-src 'self'; img-src 'self' data: blob:; style-src 'self' 'unsafe-inline'; script-src 'self'; connect-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'`; `AddServerHeader=false`. `style-src 'unsafe-inline'` retained only while legacy SPA/Razor inline style attributes exist; Task 19 tightens if possible.
- CSP compatibility with legacy SPA: legacy `index.html` has an inline theme script (`document.documentElement.dataset.theme=...`) and inline `style` attributes. Task tests/implementation must move the inline theme script to `/js/theme-init.js` loaded before CSS/app (no inline executable script), keep `style-src 'unsafe-inline'` for existing style attributes, verify no `eval`/`new Function` (none found) and that `/app.js` loads under CSP. Add integration test asserting `/` HTML has no inline `<script>` without `src`, CSP header matches, and theme/bootstrap script responds 200.
- Deployment profiles doc table from Baseline E: Local dev (`SameAsRequest`), Production HTTPS (`Always` + forwarded headers/TLS termination guidance), Trusted LAN HTTP (explicit `Auth:CookieSecurityMode=TrustedLanHttp`, startup warning, risks), session expiry/invalidation, backup permissions, auth setup.
- [ ] **Step 1: Implement headers + CSP**; apply to static, health, error, API responses.
- [ ] **Step 2: Move inline theme script** (keep behavior identical) and verify legacy SPA page loads/theme toggles with CSP enforced (Playwright/manual check documented; no console CSP errors).
- [ ] **Step 3: Tests** — headers on `/health/live`, `/`, 404; no `Server` header; CSP inline-script test; `theme-init.js` 200; `/api` responses still set headers.
- [ ] **Step 4: Verify/commit.**

### Task 6: SQLite hardening, transaction contract, deterministic startup, backup, repository split

**Files:**
- Modify: `POS.Data/ConnectionFactory.cs` (`ForeignKeys=true`, `DefaultTimeout=5`)
- Create: `POS.Data/Persistence/SqliteTransactionRunner.cs`, `POS.Data/Persistence/SqliteTransactionContext.cs`, `POS.Data/Persistence/SqliteRetry.cs`, `POS.Data/Persistence/Money.cs`
- Create: `POS.Data/SqliteDatabaseInitializer.cs` (`Initialize(config)`: create dir/file, run migrations, set/verify WAL/FK/busy pragmas, `PRAGMA quick_check` + `PRAGMA integrity_check`; throws on failure)
- Create: `POS.Application/Abstractions/Persistence/IFinanceRepository.cs`, `ISalesLogRepository.cs`, `IIngredientRepository.cs`, `IRecipeRepository.cs` (move methods 1:1 from legacy Core contract; Data references Application)
- Create: `POS.Data/Repositories/FinanceRepository.cs`, `SalesLogRepository.cs`, `IngredientRepository.cs`, `RecipeRepository.cs` (use `IBusinessClock` for date boundaries; `GetDailySalesAsync` computes `HasPosOrders` via UTC range from clock, no `'localtime'`)
- Create: `POS.Web/Hosting/PosStartupRunner.cs` (deterministic sequence: validate config → initialize DB → migrate → integrity verify → seed initial admin → refresh recipe cost cache → return; any failure throws and aborts before `app.Run()`)
- Create: `scripts/backup-db.mjs` (Node 24 `node:sqlite`: `DatabaseSync` source `--db` default `data/hienxanh.db`, `PRAGMA wal_checkpoint(TRUNCATE)`, `VACUUM INTO` timestamped target under `--out-dir` default `backups/`, `fs.mkdirSync({mode:0o700,recursive:true})`, `fs.chmodSync(target,0o600)`; exit 1 on missing DB or existing target; print path)
- Modify: `.gitignore` (add `backups/`)
- Delete: `POS.Core/Contracts/INotebookRepository.cs`, `POS.Data/Repositories/NotebookRepository.cs`, old `SqliteDatabaseEnsurer`/`DatabaseMigrationRunner` if folded into initializer (keep migration logic in one place)
- Modify: `POS.Web/Program.cs`, `POS.Web/ApiEndpoints.cs`, `POS.Data/Services/SalesReportService.cs`, `POS.Data/Services/RecipeCostService.cs` (DI/repo usage only; no behavior change)
- Create: `tests/POS.IntegrationTests/DatabaseHardeningTests.cs`, `TransactionContractTests.cs`, `StartupOrderTests.cs`, `BackupTests.cs`, `RepositorySplitTests.cs`, `MoneyPrecisionTests.cs`

**Interfaces:**
- `IFinanceRepository`: existing `GetFinanceAsync`, `AddFinanceAsync`, `UpdateFinanceAsync`, `DeleteFinanceAsync`.
- `ISalesLogRepository`: existing 4 daily-sales methods; `HasPosOrders` uses `IBusinessClock.LocalDateRangeToUtc(saleDate, saleDate)` and `created_at >= @FromUtc AND created_at < @ToUtc`.
- `IIngredientRepository`: existing 7 methods; `IRecipeRepository`: existing 4 methods.
- **Transaction contract (P1-03):**
  ```csharp
  // POS.Data/Persistence/SqliteTransactionRunner.cs
  public static async Task<Result<T>> ExecuteImmediateAsync<T>(
      IDbConnectionFactory factory,
      Func<SqliteTransactionContext, CancellationToken, Task<Result<T>>> work,
      CancellationToken ct = default);

  // POS.Data/Persistence/SqliteTransactionContext.cs (Data-internal; never returned to Application)
  public sealed class SqliteTransactionContext
  {
      public SqliteConnection Connection { get; }
      public SqliteTransaction Transaction { get; }
      public SqliteCommand CreateCommand(string sql); // sets cmd.Transaction = Transaction
  }
  ```
  Implementation uses `connection.OpenAsync(ct)` then `await connection.BeginTransactionAsync(deferred: false, ct)` (Microsoft.Data.Sqlite 9.0.4 immediate transaction; no manual `BEGIN`/`COMMIT`/`ROLLBACK` SQL, no mixing raw SQL BEGIN with `SqliteTransaction`). Runner invokes `work`; if `work` throws, is cancelled, or returns `Result.IsSuccess == false`, it calls `await tx.RollbackAsync` and returns `Result.Failure` (or rethrows cancellation/exception) without committing. Commit only on `Result.IsSuccess`; disposal `await using` always disposes tx and connection. If commit throws, rollback attempted then exception/logged failure. Every command inside uses `context.CreateCommand`; no command may omit `Transaction`.
- `SqliteRetry.ExecuteAsync<T>(Func<CancellationToken, Task<T>> op, CancellationToken ct, int maxAttempts = 3)` retries only `SqliteException` with `SqliteErrorCode is 5 or 6` (delay 50/100/200ms + `Random.Shared.Next(0, 25)` jitter) and only read-only/standalone writes; never wraps an entire checkout/refund transaction.
- **Money persistence (P2-05):** `POS.Data/Persistence/Money.cs` static helper: `decimal Normalize(decimal value)` rounds `AwayFromZero` 0 decimals; `long ToDb(decimal value)` requires whole đồng after normalization and returns `long` (throws on fractional/out-of-range); `decimal FromDb(long value)` / `FromDb(object dbValue)` converts SQLite integer/whole REAL to decimal without double rounding (checked `Convert.ToInt64` path; rejects non-whole legacy REAL values). All new money writes use `long` integer đồng parameters; new money columns (V34+) use SQLite `INTEGER`.
- `PosStartupRunner.RunAsync(WebApplication app)` exact order: validate config (`ValidatePosConfiguration`), initialize/migrate/integrity, seed admin, refresh costs; exceptions propagate before listeners start.
- `backup-db.mjs`: CLI `--db <path> --out-dir <path>`; backup test verifies `PRAGMA integrity_check` = `ok`, table/row count match, restore (copy back, run initializer no-op/smoke query) works, file mode/permissions documented/checked.
- [ ] **Step 1: Harden connections + transaction/retry helpers + Money helper**; tests:
  - fresh connection `PRAGMA foreign_keys=1`, invalid FK insert fails code 19, `journal_mode=wal`, busy timeout/concurrent writer retry.
  - **TransactionContractTests:** successful `Result<T>.Success` commits; `Result<T>.Failure` after a partial INSERT rolls back (row absent); exception after partial INSERT rolls back and disposes; cancellation during transaction rolls back; connection returned to usable state/no open transaction after failure; two concurrent immediate transactions serialize (second waits/retries/errors, no lost updates); a command created without context transaction is rejected/never allowed.
  - **MoneyPrecisionTests:** round-trip 0..1.000.000.000 whole đồng exact; fractional rejected; legacy whole REAL reads exact; report sum decimal exact.
- [ ] **Step 2: Split repositories** mechanically; update legacy callers; parity smoke `/api/sales-log?from=2026-12-12&to=2026-12-18` (604000/16 rows), `/api/analytics/summary`, `/api/bootstrap`, recipes/ingredients/finance unchanged.
- [ ] **Step 3: Deterministic startup ordering**; tests `MigrationFailurePreventsStartup` (malformed temp migration/override path throws before listeners/health), `SeedFailurePreventsStartup`, `CostRefreshFailurePreventsStartup`; startup runs via runner before `app.Run()`.
- [ ] **Step 4: Backup tooling + tests**; Node 24; `.gitignore backups/`; verify integrity + restore; document Windows ACL/permissions in deployment doc.
- [ ] **Step 5: Update allowlist** remove `NotebookRepository.cs`; verify/commit.

### Task 7: Razor Pages shell, CSS split, layout/nav, minimal SW, parity harness

**Files:**
- Create: `POS.Web/Pages/_ViewImports.cshtml`, `_ViewStart.cshtml`, `Pages/Shared/_Layout.cshtml`, `_Nav.cshtml`, `_Toast.cshtml`, `_PageTabs.cshtml`, `Pages/Error.cshtml`, `Error.cshtml.cs`
- Create: `POS.Web/Hosting/RazorRegistration.cs`
- Create: `POS.Web/wwwroot/css/tokens.css`, `base.css`, `layout.css`, `components.css`, `pages/pos.css`, `menu.css`, `inventory.css`, `recipes.css`, `reports.css`, `saleslog.css`, `finance.css`, `orders.css`, `admin.css`, `music.css`, `settings.css`
- Modify: `POS.Web/wwwroot/styles.css` (thin `@import` list for legacy SPA until Task 19)
- Rewrite: `POS.Web/wwwroot/sw.js` (minimal static-asset cache)
- Modify: `POS.Web/Program.cs` (`AddRazorPages`, conventions, `MapRazorPages` before fallback), `POS.Web/Infrastructure/Middleware/ExceptionHandlingMiddleware.cs`
- Create: `tests/POS.IntegrationTests/ParityTestHelpers.cs` (seeded temp DB factory helper, `AssertLegacySpaPageServedAsync`, legacy API snapshot helpers)
- Create: `tests/POS.IntegrationTests/RazorShellTests.cs`

**Interfaces:**
- `_Layout` Vietnamese shell with sidebar nav, main, stylesheet links `/css/tokens.css`, `base.css`, `layout.css`, `components.css`, page section `Styles`, scripts; `_Nav` links all routes.
- `sw.js`: `const CACHE='hienxanh-pos-v63'`; install caches static assets list with `response.ok` checks + `skipWaiting`; activate deletes all caches where key !== CACHE (`caches.keys().then(keys => Promise.all(keys.filter(k => k !== CACHE).map(k => caches.delete(k))))`) + `clients.claim`; fetch: skip non-GET/cross-origin/`/api/`; navigation → network only (no cache put, offline returns 503 plain text); static assets network-first, cache on `ok`, fallback cache.
- `ParityTestHelpers`: `CreateSeededClientAsync(role)` logs in test user against temp DB; `LegacySpaClient` with cookie; snapshot legacy endpoints JSON property key sets/known values; every feature task calls helper before removing legacy behavior.
- CSS split keeps visual tokens/classes; files ≤500 lines; `styles.css` only imports new files.
- [ ] **Step 1: Split CSS** mechanically; bump `index.html` style version if needed; verify legacy SPA visually/playwright or curl; update allowlist removing `styles.css`.
- [ ] **Step 2: Razor shell + `/Error`**; layout uses new CSS files; unauthorized page redirects to `/Account/Login`; authenticated `/Error` renders; no `/` Index page yet (SPA remains at `/` during migration).
- [ ] **Step 3: Minimal SW** rewrite with cache version + obsolete deletion; `node --check sw.js`; test source/string assertions that no `/index.html` cache and activate deletes old keys.
- [ ] **Step 4: Tests** shell/error/static; `node scripts/check-file-lines.mjs`; commit.

## Phase 1 — Feature vertical slices

Common rules for Tasks 8–18:
- Each page uses explicit `@page "/route"`, is mapped to its role policy by `PageAuthorizationConvention` from Task 4. Before adding a page folder, update the convention mapping and extend `AuthorizationCoverageTests` + role matrix for the new pages; no ad-hoc per-page role attributes. PageModel calls Application handlers/services only.
- Each feature task includes: handler unit tests, Razor Page integration tests (auth/role/validation/CRUD), a legacy parity test using `ParityTestHelpers` before deleting/retiring the corresponding SPA route/API, JS `node --check` for changed modules, `node scripts/check-file-lines.mjs`, and commit.
- Business dates/times use `IBusinessClock`; money uses `decimal`; ports in `POS.Application/Abstractions`; repositories never called from PageModels.

### Task 8: Inventory feature + RecipeCostService move

**Files:**
- Create: `POS.Application/Features/Inventory/GetInventoryHandler.cs`, `SaveIngredientHandler.cs`, `DeleteIngredientHandler.cs`, `SaveConversionsHandler.cs`, `InventoryDtos.cs`
- Move: `POS.Data/Services/RecipeCostService.cs` → `POS.Application/Features/Recipes/RecipeCostService.cs` (namespace/DI update; keep legacy `IRecipeCostService` Core contract temporarily)
- Create: `POS.Web/Pages/Inventory/Index.cshtml`, `Index.cshtml.cs` (`OnGetAsync`, `OnPostSaveAsync`, `OnPostDeleteAsync`, `OnPostConversionsAsync(int id, List<ConversionRowInput> conversions)`), `_IngredientForm.cshtml`, `_IngredientList.cshtml`, `_ConversionModal.cshtml`
- Create: `POS.Web/ViewModels/Inventory/InventoryPageViewModel.cs`, `ConversionRowInput.cs`
- Create: `POS.Web/wwwroot/js/pages/inventory/conversions.js` (dynamic rows, renumber `conversions[i].FromUnit` etc.)
- Create: `tests/POS.Application.Tests/Inventory/*.cs`, `tests/POS.IntegrationTests/InventoryPageTests.cs`

**Interfaces:**
- `GetInventoryHandler.HandleAsync(string? from, string? to, ct)` → `Result<InventoryDto(IReadOnlyList<IngredientEntry> Ingredients, IReadOnlyList<IngredientCatalogItem> Catalog, IReadOnlyList<UnitConversion> UnitConversions)>`.
- `SaveIngredientHandler.HandleAsync(SaveIngredientRequest(...), ct)` → `Result<int>`; refresh recipe costs after successful save; validation preserves existing messages.
- `DeleteIngredientHandler.HandleAsync(int id, ct)` → `Result`; refresh costs.
- `SaveConversionsHandler.HandleAsync(int id, IReadOnlyList<IngredientConversionInput> conversions, ct)` → `Result`; factor > 0, non-empty units; normalize uppercase/lower consistent existing rules.
- Route `/inventory`; role `ManagerOrAdmin`; conversion modal posts normal Razor form to page handler (no dependency on legacy `/api/ingredients/{id}/conversions`).
- [ ] **Step 1: Handler tests** as above + cost refresh invocation (fake `IRecipeCostService`/repository + real temp DB integration).
- [ ] **Step 2: Move RecipeCostService + implement handlers**; update DI; legacy `/api/ingredients*`, `/api/recipes*` remain working and shape unchanged.
- [ ] **Step 3: Build page/partials/JS**; verify conversion modal saves via page handler; recipe cost updates flow to legacy `/api/bootstrap` and menu pages.
- [ ] **Step 4: Integration + legacy parity tests** — auth/role, CRUD, conversion validation, legacy SPA `/inventory` fallback still works? New page owns `/inventory`; before removing old app.js inventory code (only Task 19 removes old JS, so legacy JS remains but route replaced) parity: legacy `/api/ingredients` response equals handler data; legacy `/api/menu-items` cost projection after save equals prior behavior.
- [ ] **Step 5: Verify (`dotnet test`, node check, line check), commit.**

### Task 9: Menu feature (Products, Categories, Discounts)

**Files:**
- Create: `POS.Application/Features/Menu/Queries/GetMenuCatalogHandler.cs`, `MenuDtos.cs`
- Create: `POS.Application/Features/Menu/Commands/SaveProductHandler.cs`, `DeleteProductHandler.cs`, `SaveCategoryHandler.cs`, `DeleteCategoryHandler.cs`, `SaveDiscountHandler.cs`, `DeleteDiscountHandler.cs`, `Validators/ProductValidator.cs`, `DiscountValidator.cs`
- Create: `POS.Web/Pages/Menu/Index.cshtml`, `Index.cshtml.cs` (redirect to Products), `Products.cshtml`, `Products.cshtml.cs`, `_ProductForm.cshtml`, `Categories.cshtml`, `Categories.cshtml.cs`, `_CategoryForm.cshtml`, `Discounts.cshtml`, `Discounts.cshtml.cs`, `_DiscountForm.cshtml`
- Create: `POS.Web/ViewModels/Menu/*.cs`, `POS.Web/wwwroot/js/pages/menu/products.js`
- Modify: `POS.Data/Repositories/MenuItemRepository.cs` (`UpdateAsync` must not overwrite `cost_price`; only `UpdateCostCacheAsync`/recipe refresh writes it), `CategoryRepository.cs` (update/delete return affected/id lookup so missing id returns not-found failure)
- Create: `tests/POS.Application.Tests/Menu/*.cs`, `tests/POS.IntegrationTests/MenuPageTests.cs`

**Interfaces:**
- `GetMenuCatalogHandler.HandleAsync(ct)` → `Result<MenuCatalogDto(Products, Categories, Discounts)>`.
- `SaveProductHandler.HandleAsync(SaveProductRequest)` validates name, category exists, `sellPrice >= 0`, `quantity >= 0`, `costOverride >= 0`; preserves cached recipe cost on update; triggers cost refresh for new/recipe-relevant changes; returns `Result<int>`.
- `SaveCategoryHandler` rejects empty/duplicate (SQLite conflict mapped to Result conflict 409); `DeleteCategoryHandler` returns `not_found` for missing id (404); `DiscountValidator` mirrors existing percentage/date rules using `IBusinessClock.BusinessToday()` for active date checks.
- Routes `/menu` → redirect `/menu/products`, `/menu/products`, `/menu/categories`, `/menu/discounts`; role `ManagerOrAdmin` via central `PageAuthorizationConvention` mapping + coverage/role-matrix tests added in this task.
- [ ] **Step 1: Handler/validator tests** — product cost-cache regression: update product without `costPrice` leaves cached cost non-null and equals recipe-derived cost; category missing 404; discount validation and active date via fixed clock; duplicate category conflict.
- [ ] **Step 2: Repo fixes + handlers**; legacy `/api/menu-items*`, `/api/categories*`, `/api/discounts*`, `/api/bootstrap` unchanged shapes.
- [ ] **Step 3: Build pages/partials/JS** — image path + cost override; product list shows derived cost.
- [ ] **Step 4: Integration + legacy parity tests** — auth roles, CRUD page posts, validation messages, legacy parity snapshots (`bootstrap.items`, discounts JSON).
- [ ] **Step 5: Verify/commit.**

### Task 10: Recipes feature

**Files:**
- Create: `POS.Application/Features/Recipes/GetRecipesHandler.cs`, `SaveRecipeHandler.cs`, `DeleteRecipeHandler.cs`, `RecipeDtos.cs`
- Create: `POS.Web/Pages/Recipes/Index.cshtml`, `Index.cshtml.cs`, `_RecipeForm.cshtml`, `_RecipeList.cshtml`, `_RecipeItemRow.cshtml`
- Create: `POS.Web/ViewModels/Recipes/RecipesPageViewModel.cs`, `POS.Web/wwwroot/js/pages/recipes/editor.js`
- Create: `tests/POS.Application.Tests/Recipes/*.cs`, `tests/POS.IntegrationTests/RecipesPageTests.cs`

**Interfaces:**
- `GetRecipesHandler.HandleAsync(ct)` → `Result<RecipeCatalogDto(IReadOnlyList<NotebookRecipe> Recipes, IReadOnlyList<IngredientCatalogItem> Catalog)>` with costs from `IRecipeCostService`.
- `SaveRecipeHandler.HandleAsync(SaveRecipeRequest(...))` validates title, item quantities > 0, ingredient exists/unit non-empty; calls cost refresh; returns `Result<int>`.
- `DeleteRecipeHandler.HandleAsync(int id)` → `Result`; refresh costs.
- Route `/recipes`; role `ManagerOrAdmin`.
- [ ] **Step 1: Handler tests** — save recomputes cost; invalid rows failure; delete unknown not-found; missing purchase price marks incomplete with `missingCostCount` matching existing engine.
- [ ] **Step 2: Page/partials/JS** dynamic ingredient rows; derived cost/incomplete badge.
- [ ] **Step 3: Integration + parity tests** — auth/role, CRUD, validation error rendering, legacy `/api/recipes` shape/value parity.
- [ ] **Step 4: Verify/commit.**

### Task 11: Finance feature

**Files:**
- Create: `POS.Application/Features/Finance/GetFinanceHandler.cs`, `SaveFinanceHandler.cs`, `DeleteFinanceHandler.cs`, `FinanceDtos.cs`
- Create: `POS.Web/Pages/Finance/Index.cshtml`, `Index.cshtml.cs`, `_FinanceForm.cshtml`, `_FinanceList.cshtml`
- Create: `POS.Web/ViewModels/Finance/FinancePageViewModel.cs`
- Create: `tests/POS.Application.Tests/Finance/*.cs`, `tests/POS.IntegrationTests/FinancePageTests.cs`

**Interfaces:**
- `GetFinanceHandler.HandleAsync(string? from, string? to, ct)` → `Result<FinancePageDto(IReadOnlyList<FinanceEntry> Entries, decimal Income, decimal Expense, decimal Balance)>`; sums use decimal.
- `SaveFinanceHandler.HandleAsync(SaveFinanceRequest(int? Id, string? EntryDate, string? Description, decimal Income, decimal Expense, string? Note))` validates date `yyyy-MM-dd` (default business today if blank), description non-empty, income/expense ≥ 0, not both zero; returns `Result<int>`.
- `DeleteFinanceHandler.HandleAsync(int id)` → `Result` (not-found on missing).
- Route `/finance`; role `ManagerOrAdmin`.
- [ ] **Step 1: Handler tests** — summary math decimal, validation, update/delete not-found, date filter boundaries using business date strings.
- [ ] **Step 2: Page/partials** server-rendered.
- [ ] **Step 3: Integration + parity tests** — auth/role, CRUD, legacy `/api/finance` shape/value parity.
- [ ] **Step 4: Verify/commit.**

### Task 12: Sales log feature and report-mode rule + business-clock POS-date test

**Files:**
- Create: `POS.Application/Features/SalesLog/GetSalesLogHandler.cs`, `SaveSalesLogHandler.cs`, `DeleteSalesLogHandler.cs`, `SalesLogDtos.cs`
- Create: `POS.Core/Services/SalesLogPolicy.cs`
- Create: `POS.Web/Pages/SalesLog/Index.cshtml`, `Index.cshtml.cs`, `_SalesLogList.cshtml`, `_SalesLogForm.cshtml`
- Create: `POS.Web/ViewModels/SalesLog/SalesLogPageViewModel.cs`
- Modify: `POS.Core/Models/NotebookModels.cs` (`CountsInReport()` delegates to `SalesLogPolicy.Counts(ReportMode, HasPosOrders)`), `POS.Web/ApiEndpoints.cs`, `POS.Data/Services/SalesReportService.cs` (use policy)
- Create: `tests/POS.Domain.Tests/SalesLogPolicyTests.cs`, `tests/POS.Application.Tests/SalesLog/*.cs`, `tests/POS.IntegrationTests/SalesLogPageTests.cs`, `MidnightTests.cs` (shared with Task 13)

**Interfaces:**
- `SalesLogPolicy`:
  ```csharp
  namespace POS.Core.Services;
  public static class SalesLogPolicy
  {
      public static bool IsValidReportMode(string? mode); // blank/auto/include/exclude valid; anything else false
      public static string NormalizeReportMode(string? mode); // trim/lower; include|exclude|auto
      public static bool Counts(string reportMode, bool hasPosOrders); // include true; exclude false; auto => !hasPosOrders
  }
  ```
- `GetSalesLogHandler.HandleAsync(string? from, string? to, ct)` → `Result<SalesLogPageDto>` with `DailySaleEntry.HasPosOrders` computed by repository using `IBusinessClock.LocalDateRangeToUtc(saleDate, saleDate)`; summary totalRevenue (all ledger), countedRevenue, totalQuantity, countedQuantity, excludedCount, autoExcludedCount, days, items.
- `SaveSalesLogHandler.HandleAsync(SaveSalesLogRequest(int? Id, string SaleDate, string ItemName, int Quantity, decimal UnitPrice, string? Note, string? ReportMode))` validates existing rules; invalid mode `validation`; returns `Result<int>`.
- Route `/saleslog`; role `ManagerOrAdmin`; UI badges/mode select/labels matching current behavior.
- [ ] **Step 1: Policy/handler tests** — all mode cases; summary with auto+POS excluded; include counted; invalid mode rejected; manual date defaults business today.
- [ ] **Step 2: Repo/logic update** — `GetDailySalesAsync` `HasPosOrders` uses `orders.created_at >= @FromUtc AND created_at < @ToUtc` per business date; remove SQLite `'localtime'`; legacy `/api/sales-log` summary uses policy and identical summary keys.
- [ ] **Step 3: Page/partials**; server-rendered groups/badges/KPIs/form.
- [ ] **Step 4: Integration + parity tests** — auto row on POS date excluded from report, include counted, legacy `/api/sales-log` and `/api/analytics/summary` parity (604000/16 rows for 12–18/12).
- [ ] **Step 5: Midnights tests** — using `FixedBusinessClock` timezone `Asia/Ho_Chi_Minh` (UTC+7): orders stored at `2026-12-18 17:30:00 UTC` = local `2026-12-19 00:30`; sales-log row `2026-12-19` auto is excluded (`hasPosOrders=true`); report range `2026-12-19..2026-12-19` includes it; range `2026-12-18..2026-12-18` excludes it. Also DST timezone test using `America/New_York` across DST boundary ensures clock helper maps boundaries correctly.
- [ ] **Step 6: Verify/commit.**

### Task 13: Reports feature + move SalesReportService to Application

**Files:**
- Move: `POS.Data/Services/SalesReportService.cs` → `POS.Application/Features/Reports/SalesReportService.cs` (namespace/DI update; uses `IBusinessClock`, `SalesLogPolicy`, new repos)
- Create: `POS.Application/Features/Reports/GetReportHandler.cs` (optional thin wrapper; page may call `ISalesReportService`)
- Create: `POS.Web/Pages/Reports/Index.cshtml`, `Index.cshtml.cs`, `_SummaryCards.cshtml`, `_TopSelling.cshtml`, `_HourlyChart.cshtml`, `_FinanceCard.cshtml`
- Create: `POS.Web/ViewModels/Reports/ReportsPageViewModel.cs`, `POS.Web/wwwroot/js/pages/reports/range.js`
- Create: `tests/POS.Application.Tests/Reports/SalesReportServiceTests.cs`, `tests/POS.IntegrationTests/ReportsPageTests.cs`

**Interfaces:**
- Page route `/reports`; `OnGetAsync(string? range, string? from, string? to)` defaults today/business today; `week` last 7 days inclusive; `month` last 30 days inclusive; custom valid `yyyy-MM-dd` swapped if `to < from`, invalid falls back today; role `ManagerOrAdmin`.
- `ISalesReportService.GetReportAsync(DateTime from, DateTime to, CancellationToken)` returns existing `SalesReportResult` shape; all date range → UTC via `IBusinessClock.LocalDateRangeToUtc`; hourly values grouped by business timezone in C# (Repository returns order timestamps/totals or Data groups using supplied clock); finance/sales-log local date strings unchanged.
- ViewModel `ReportsPageViewModel(SalesReportResult Report, string Range, string From, string To)`.
- [ ] **Step 1: Move service + tests** — date swap, POS + counted manual ledger + excluded counts, finance separate, hourly local-hour grouping with fixed clock across midnight, legacy `/api/analytics/summary` and `/api/bootstrap.todaySummary` shapes unchanged.
- [ ] **Step 2: Page/partials/JS** — KPI cards/notes for excluded rows, hourly CSS bars, top list, finance card, range links GET form.
- [ ] **Step 3: Integration + parity tests** — auth/role, range week values from temp seed, invalid dates fallback, legacy parity snapshot for known date range.
- [ ] **Step 4: Verify/commit.**

### Task 14: Customers and Shifts features (ownership checks)

**Files:**
- Create: `POS.Application/Features/Customers/SearchCustomersHandler.cs`, `SaveCustomerHandler.cs`, `DeleteCustomerHandler.cs`, `CustomerDtos.cs`
- Modify: `POS.Data/Repositories/CustomerRepository.cs` (search matches name OR phone with escaped `LIKE` wildcards; duplicate phone conflict)
- Create: `POS.Web/Pages/Customers/Index.cshtml`, `Index.cshtml.cs`, `_CustomerForm.cshtml`, `_CustomerList.cshtml`
- Create: `POS.Application/Features/Shifts/GetCurrentShiftHandler.cs`, `StartShiftHandler.cs`, `EndShiftHandler.cs`, `ShiftDtos.cs`
- Create: `POS.Web/Pages/Shift/Index.cshtml`, `Index.cshtml.cs`
- Modify: `POS.Data/Repositories/ShiftSessionRepository.cs` (atomic active-shift creation/close checks; close conditional `WHERE id=@Id AND username=@Actor AND closed_at IS NULL` or handler ownership check inside transaction)
- Create: `tests/POS.Application.Tests/Customers/*.cs`, `Shifts/*.cs`, `tests/POS.IntegrationTests/CustomersShiftPageTests.cs`

**Interfaces:**
- `SearchCustomersHandler.HandleAsync(string? q, ct)` → `Result<IReadOnlyList<Customer>>`; name OR phone contains term (case-insensitive), empty q returns all.
- `SaveCustomerHandler.HandleAsync(SaveCustomerRequest(...))` validates name/phone, normalizes phone, rejects duplicates conflict; delete missing → not-found.
- `GetCurrentShiftHandler.HandleAsync(string actorUsername, ct)` → `Result<ShiftSession?>`.
- `StartShiftHandler.HandleAsync(string actorUsername, decimal openingCash, ct)` rejects if actor already has active shift; `EndShiftHandler.HandleAsync(int shiftId, string actorUsername, string actorRole, decimal closingCash, ct)` loads shift and rejects `forbidden` if shift username != actorUsername unless actorRole is Admin/Manager (P Task 14 correction); rejects missing/already closed; closes atomically.
- Routes `/customers`, `/shift`; all authenticated for Customers/Shift; shift page uses authenticated username only (no arbitrary username spoofing; Admin may view others only if needed).
- [ ] **Step 1: Customer tests** — search name-only/phone-only/both/wildcard escaping (`%` literal), duplicate phone, delete missing.
- [ ] **Step 2: Shift tests** — start active, double start fails, end own active closes, cashier cannot end another user's shift → forbidden, manager/admin can? Plan: Admin/Manager can close another user's shift; test both, end closed/missing fails.
- [ ] **Step 3: Pages/partials** + JS if needed; server-rendered lists/forms.
- [ ] **Step 4: Integration + parity tests** — `/customers?q=...` fix, legacy `/api/customers*`, `/api/shifts*` shape/values parity; role/auth tests.
- [ ] **Step 5: Verify/commit.**

### Task 15: Orders feature, historical snapshots, atomic refunds

**Files:**
- Create: `POS.Data/Migrations/V34__Order_snapshots.sql` (add `order_details.item_name TEXT NULL`; `order_detail_options.option_label TEXT NULL`, `option_value_label TEXT NULL`, `extra_price INTEGER NULL` (whole đồng per Baseline C/P2-05); `orders.receipt_snapshot TEXT NULL`)
- Create: `POS.Application/Abstractions/IOrderTransactionStore.cs`, `POS.Data/Stores/SqliteOrderTransactionStore.cs` (uses `SqliteTransactionRunner.ExecuteImmediateAsync`: loads order + sums refunds + validates remaining + inserts refund + audit inside one context; `Result.Failure` triggers rollback)
- Create: `POS.Application/Features/Orders/GetOrdersHandler.cs`, `GetOrderDetailHandler.cs`, `UpdateKitchenStatusHandler.cs`, `RefundOrderHandler.cs`, `OrderDtos.cs`, `OrderPricing.cs` (shared pricing implementation per Baseline C), `OrderSnapshotBuilder.cs` (builds receipt/order snapshot JSON with item names, line unit prices including option extras, option labels/values, totals, local time from clock)
- Modify: `POS.Web/Services/ReceiptBuilder.cs` (options-based; prefers persisted `receipt_snapshot` when present, falls back to legacy current-menu build for old orders; formats local time via `IBusinessClock`), `POS.Data/Repositories/RefundRepository.cs` (legacy wrapper calls store or kept read-only)
- Create: `POS.Web/Pages/Orders/Index.cshtml`, `Index.cshtml.cs`, `_OrderList.cshtml`, `_OrderSearchForm.cshtml`, `Pages/Orders/Details.cshtml`, `Details.cshtml.cs`, `_OrderLines.cshtml`, `_RefundForm.cshtml`
- Create: `POS.Web/wwwroot/js/pages/orders/detail.js` (kitchen status POST / print receipt)
- Create: `tests/POS.Application.Tests/Orders/*.cs`, `tests/POS.IntegrationTests/OrdersPageTests.cs`, `RefundConcurrencyTests.cs`, `OrderSnapshotTests.cs`

**Interfaces:**
- `OrderPricing.Calculate(...)` implements Baseline C exactly; returns `Result<OrderTotals>`; used by checkout Task 16 too.
- `OrderSnapshotBuilder.Build(order, details, options)` → JSON string stored in `orders.receipt_snapshot`; contains product names, quantities, unit/base+option prices, option labels/values/extra prices, subtotal/discount/tax/delivery/total/payment/change/points, business-local formatted timestamp, staff, business info; reprinting uses snapshot and never current `menu_items`/`product_option_values`.
- `GetOrdersHandler.HandleAsync(int limit, string? q, ct)` → `Result<IReadOnlyList<OrderSummaryDto>>`; same projection as legacy `/api/orders`.
- `GetOrderDetailHandler.HandleAsync(int id, ct)` → `Result<OrderDetailDto>` (not-found); option labels from snapshot when present, fallback `OrderOptionLabels` for legacy orders.
- `UpdateKitchenStatusHandler.HandleAsync(int id, string status)` allowed values existing (`pending|sent|done`; verify current code) and not-found.
- `RefundOrderHandler.HandleAsync(RefundRequest request, string actorUsername, ct)` validates amount > 0, method, reason? calls `IOrderTransactionStore.RefundAsync`; returns `Result<Refund>`; over-refund/not-found/conflict failures; concurrency: two parallel refunds cannot exceed total.
- Routes `/orders`, `/orders/{id:int}`; all authenticated via central convention; refund handler action checks `IAuthorizationService.AuthorizeAsync(User, "ManagerOrAdmin")` and returns 403 without policy; no per-page role attribute.
- [ ] **Step 1: Pricing & snapshot tests** — underpayment rejected at 19.000 ₫ paid for 20.000 ₫; exact cash change; option extra price included; coupon active window using fixed clock; points cap and non-negative; delivery non-taxable; tax exclusive; duplicate cart lines aggregate stock? (covered Task 16 via shared `OrderPricing`); snapshot contains historical names/prices/labels; changing menu price/name later does not alter reprinted receipt; snapshot money values stored/read as whole đồng `decimal` exact (option extra price INTEGER).
- [ ] **Step 2: Refund transaction/store tests** — sum of refunds cannot exceed order total (checked inside immediate transaction); two parallel refunds on 100.000 ₫ order (two 60.000 ₫) exactly one succeeds and other fails/conflict; failed refund (`Result.Failure`) rolls back refund + audit rows; cancellation/exception rollback; no blind retry of transaction.
- [ ] **Step 3: Handlers + repo integration**; legacy `/api/orders*`, `/api/orders/{id}/receipt` shape/response preserved; legacy refactor endpoint uses store/handler; receipt local time test with UTC-stored order around midnight.
- [ ] **Step 4: Pages/partials/JS**; list search/detail/refund form/kitchen status/receipt print.
- [ ] **Step 5: Integration + parity tests** — auth/roles, detail not-found, refund role denial, legacy parity; verify snapshot migration applies to existing DB without data loss (legacy rows NULL fallback).
- [ ] **Step 6: Verify/commit.**

### Task 16: POS page + transactional idempotent checkout

**Files:**
- Create: `POS.Data/Migrations/V35__Checkout_idempotency.sql` (`ALTER TABLE orders ADD COLUMN client_request_id TEXT NULL; ALTER TABLE orders ADD COLUMN request_fingerprint TEXT NULL; CREATE UNIQUE INDEX UX_orders_client_request_id ON orders(client_request_id) WHERE client_request_id IS NOT NULL;`)
- Create: `POS.Application/Abstractions/ICheckoutStore.cs`, `ICheckoutPlanner.cs`; `POS.Application/Features/Checkout/CheckoutHandler.cs`, `CheckoutDtos.cs`, `CheckoutValidator.cs`, `RequestFingerprint.cs`, `LegacyCheckoutRequestAdapter.cs`, `CheckoutPricingContext.cs`
- Create: `POS.Data/Stores/SqliteCheckoutStore.cs` using `SqliteTransactionRunner.ExecuteImmediateAsync` + `SqliteTransactionContext.CreateCommand`: idempotency check/fingerprint compare; load pricing snapshot inside tx; call `ICheckoutPlanner.PlanAsync`; persist order + details + options + conditional stock deduction (aggregated per menu item) + table occupancy + customer points + audit + receipt snapshot + idempotency columns; duplicate unique race re-read existing; commit only on Success
- Delete: `POS.Core/Contracts/ICheckoutRepository.cs`, `POS.Data/Repositories/CheckoutRepository.cs` (legacy endpoint uses adapter→handler; no Data repository invokes Application handler)
- Modify: `POS.Web/ApiEndpoints.cs` legacy checkout endpoint: `LegacyCheckoutRequestAdapter.Adapt(legacyRequest, authenticatedUsername) → CheckoutHandler.HandleAsync → ReceiptBuilder`; response `{ result, receipt }` unchanged; require authenticated user.
- Modify: `POS.Web/wwwroot/app.js` **first step before enabling new checkout**: checkout client generates/retains UUID `clientRequestId` per payload; resets on cart/options/quantity/amount/method/payment/coupon/note change or success; sends in legacy payload; preserves response shape; uses antiforgery wrapper from Task 4.
- Create: `POS.Web/Pages/Pos/Index.cshtml`, `Index.cshtml.cs`, `POS.Web/ViewModels/Pos/PosPageViewModel.cs`
- Create: `POS.Web/Controllers/Api/PosCheckoutController.cs` (`POST /api/pos/checkout`, `[Authorize]`, `[ValidateAntiForgeryToken]`, identity from `User`, calls `CheckoutHandler`, returns `{ result, receipt }` or structured 400/404/409/503)
- Create: `POS.Web/wwwroot/js/core/api.js`, `POS.Web/wwwroot/js/pages/pos/cart.js`, `totals.js`, `customizer.js`, `render.js`, `checkout.js` (ES modules each ≤500 lines, no global SPA state)
- Create: `tests/POS.Application.Tests/Checkout/*.cs`, `tests/POS.IntegrationTests/PosPageTests.cs`, `CheckoutIdempotencyTests.cs`, `CheckoutConcurrencyTests.cs`, `LegacyCheckoutCompatTests.cs`, `FingerprintTests.cs`, `LegacyCheckoutDiTests.cs`

**Interfaces:**
- `CheckoutRequestDto` (**no client `Username`; P2-01**): `string ClientRequestId`, `IReadOnlyList<CheckoutLineDto> Lines` (each `MenuItemId`, `Quantity`, `IReadOnlyList<int> OptionValueIds`, `bool IsCombo`, `string? Note`), `string? PhoneNumber`, `int? CustomerId`, `string? CustomerName`, `int? TableId`, `string ServiceType`, `string? DeliveryAddress`, `decimal DeliveryFee`, `string? CouponCode`, `int RedeemPoints`, `string? Note`, `string PaymentMethod`, `decimal AmountPaid`. Legacy `CheckoutRequest` remains only in legacy adapter; `LegacyCheckoutRequestAdapter.Adapt(CheckoutRequest legacy, string authenticatedUsername)` ignores legacy `Username` (actor = authenticated user), maps fields, requires `clientRequestId`.
- `RequestFingerprint.Compute(CheckoutRequestDto request, string actorUsername)` implements Baseline B/B.1 exactly (`v1:` + SHA-256); frozen vectors A/B pinned with exact canonical JSON strings and hashes; equivalence tests for line order/duplicate option IDs/whitespace/null blank/NFC.
- `ICheckoutPlanner.PlanAsync(CheckoutRequestDto request, string actorUsername, CheckoutPricingContext context, CancellationToken ct)` → `Result<CheckoutPlan>`; pure Application logic implementing Baseline C using DB snapshot (menu price/name/stock, linked option values + whole-đồng extra prices, coupon active in business timezone, customer points, tax/loyalty options/clock); no I/O; aggregates required quantity per `menuItemId` across all lines for stock validation; duplicate lines with different option combinations share inventory stock; plan includes `ActorUsername`.
- `ICheckoutStore.ExecuteAsync(CheckoutRequestDto request, string actorUsername, string requestFingerprint, CancellationToken ct)` → `Result<CheckoutExecutionResult(int OrderId, bool AlreadyExisted, CheckoutResult Result, ReceiptDto Receipt)>`; inside one `SqliteTransactionRunner.ExecuteImmediateAsync` transaction (no manual BEGIN):
  1. Handler validates syntax/semantics, actor from auth, computes fingerprint, delegates to store.
  2. Store looks up existing order by `client_request_id` inside tx: found + same fingerprint ⇒ return persisted `CheckoutResult`/`ReceiptDto` from `orders.receipt_snapshot` (`AlreadyExisted=true`, 200); found + different fingerprint ⇒ `Result.Failure("idempotency_conflict")` (409); no writes.
  3. Store loads authoritative DB snapshot inside tx; calls `ICheckoutPlanner.PlanAsync` inside tx; `Result.Failure` is returned to runner so transaction rolls back (business failure must not commit).
  4. Persist order with `client_request_id`/`request_fingerprint` (unique index race caught; re-read existing + compare fingerprint/return or 409), details with historical names/prices, options with labels/extra price snapshot, **aggregated per-menu-item conditional stock deduction**: for each distinct `menuItemId`, `UPDATE menu_items SET quantity = quantity - @TotalQty WHERE id = @Id AND quantity >= @TotalQty`; `rowsAffected != 1` ⇒ `Result.Failure("out_of_stock")` ⇒ rollback all lines/order; table occupancy update check; customer points atomic update; audit log; `OrderSnapshotBuilder` creates persisted receipt snapshot JSON including historical names/prices/labels, totals, business-local time.
  5. Return `CheckoutExecutionResult` with snapshot receipt; any failure/cancellation/exception rolls back every mutation and disposes connection. No blind retry of transaction; busy errors surface as retryable 503/409.
- `CheckoutHandler.HandleAsync(CheckoutRequestDto request, string authenticatedUsername, ct)`: syntax validation, forces actor = authenticated username, computes fingerprint, delegates to store; maps validation→400, idempotency_conflict→409, out_of_stock→409, busy exhausted→503/409.
- [ ] **Step 1: Write failing tests first (acceptance matrix)**:
  - `FingerprintTests`: vector A/B exact canonical JSON + hash; line order/duplicate option IDs/whitespace/null/blank/NFC equivalence; `v1:` prefix; duplicate identical lines retained differently from merged line; unknown payment/service/invalid option rejected before fingerprint; money decimal financial round-trip.
  - `Checkout_HappyPath_PersistsOrderLinesOptionsStockPointsAudit_AndReceiptSnapshot`; `Checkout_ActorIdentity_ComesFromAuthenticatedUser_NotClient`.
  - `Checkout_Underpayment_IsRejected_NoOrderCreated`; `Checkout_OptionExtraPrice_Applied`; cash exact/overpay change.
  - `Checkout_FailedValidation_RollsBack_Stock/Table/Points/Audit_Unchanged` (second line out of stock after first attempted decrement; all untouched; business failure rollback).
  - `Checkout_CancellationDuringTransaction_RollsBackAllMutations`.
  - `Checkout_SameKeySamePayload_ReturnsOriginalReceipt_NoSecondOrder` (modify menu price/config between calls to prove persisted snapshot/receipt).
  - `Checkout_SameKeyDifferentPayload_Returns409_NoSecondOrder`.
  - `Checkout_RetryAfterLostResponse_ReturnsOriginalReceipt`.
  - `Checkout_ConcurrentSameKey_CreatesOneOrder`.
  - `Checkout_ConcurrentDifferentKeys_LastItemCannotOversell` (stock 1, two keys → exactly one success, stock 0, no partial order).
  - `Checkout_DuplicateCartLines_CombinedQuantityCannotOversell` (P2-02: stock 1, two lines same item different option combinations each qty 1 pass individually but combined 2 fails `out_of_stock`; stock/order unchanged; also success case stock 2 decrements 2).
  - `Checkout_OptionValueNotLinkedToItem_Rejected`; `Checkout_InvalidOptionDuplicateCollapsed`; `LegacyCheckoutRequestAdapter` preserves old payload fields and ignores legacy username.
- [ ] **Step 2: Patch legacy SPA idempotency first** (`app.js`), then implement `LegacyCheckoutRequestAdapter` in Application; update legacy endpoint to adapter→handler; delete `CheckoutRepository`/`ICheckoutRepository`; verify legacy `{ result, receipt }` shape and `LegacyCheckoutCompatTests` (same fields; missing key 400 after new handler enabled; legacy username ignored). `LegacyCheckoutDiTests`: build service provider/`WebApplicationFactory`, resolve `CheckoutHandler`, `LegacyCheckoutRequestAdapter`, `ICheckoutStore`, `SqliteCheckoutStore` without circular dependency; static architecture test asserts `POS.Data` does not reference `CheckoutHandler`/legacy adapter (only ports/planner and store).
- [ ] **Step 3: Implement Application planner/handler/fingerprint + Data store + V35**; keep legacy `/api/orders/checkout` using adapter+handler; use `SqliteTransactionRunner.ExecuteImmediateAsync`; verify conditional stock SQL aggregated quantities, unique index race fallback, no blind retry, all mutations rollback on failure/cancel.
- [ ] **Step 4: Build POS Razor page + JS modules**; server renders catalog/config in `<script type="application/json" id="pos-data">`; JS cart/options/totals display, checkout retry same key, receipt print, error toasts; antiforgery token from hidden input/meta via `RequestVerificationToken` header (from Task 4 wrapper); `node --check` each file.
- [ ] **Step 5: Integration tests** — `/pos` auth/role/catalog; `POST /api/pos/checkout` missing antiforgery 400; valid token creates order; duplicate key returns original; mismatched key 409; legacy SPA checkout still works; legacy parity `/api/bootstrap` shape unchanged; authorization coverage includes `/pos`.
- [ ] **Step 6: Verify/commit.**

### Task 17: Admin and Settings pages (authorizer-protected SQL)

**Files:**
- Create: `POS.Application/Features/Admin/AdminQueryService.cs`, `AdminDtos.cs`, `POS.Application/Abstractions/IAdminQueryStore.cs`
- Create: `POS.Data/Stores/AdminQueryStore.cs` (dedicated read-only connection `Mode=ReadOnly;Pooling=false`, `PRAGMA query_only=ON`, SQLite authorizer via `SQLitePCL.raw.sqlite3_set_authorizer`, single statement + defense-in-depth checks, **streaming raw stepping with `sqlite3_progress_handler` during prepare/step** checking 5s deadline/cancellation/output bytes, `sqlite3_limit` caps, reject `WITH RECURSIVE`, inspect `sqlite3_column_bytes` before copying each value (reject/truncate >64KB value without allocating), stop mid-read at 500 rows or 512KB total bytes, only allowlisted business tables, deny `users`/`sqlite_master`/`sqlite_schema`/pragma table-valued functions)
- Create: `POS.Web/Pages/Admin/Index.cshtml`, `Index.cshtml.cs` (Admin only; schema uses fixed allowlist query excluding `users`/credential columns)
- Create: `POS.Web/Controllers/Api/AdminController.cs` (`GET /api/admin/schema`, `POST /api/admin/query`, `[Authorize(Roles="Admin")]`, `[ValidateAntiForgeryToken]`, rate limit 10/min/user)
- Create: `POS.Web/wwwroot/js/pages/admin/query.js`
- Create: `POS.Web/Pages/Settings/Index.cshtml`, `Index.cshtml.cs` (Admin only; read-only options view)
- Create: `tests/POS.Application.Tests/Admin/*.cs`, `tests/POS.IntegrationTests/AdminPageTests.cs`

**Interfaces:**
- `IAdminQueryStore.GetSchemaAsync(ct)` → allowed business tables/columns (schema list must omit `users` and any credential/auth columns; include known business tables).
- `RunReadOnlyAsync(string sql, int maxRows, TimeSpan timeout, ct)` → `Result<AdminQueryResult(Columns, Rows, RowCount, Truncated, TruncationReason)>`; primary security via authorizer; parser checks single statement/comments/recursive CTE denial/SELECT-WITH only; limits enforced **while stepping/reading** via progress handler + column byte inspection (oversized text/blob returns `Truncated`/`value_too_large` without loading; large intermediate results aborted by deadline/progress handler; expensive cross joins time out); errors `forbidden`/`invalid_query`/`timeout`/`value_too_large`; row/byte caps mid-stream.
- Page/controller role Admin only; Settings read-only options from options classes (no secrets/password hashes).
- [ ] **Step 1: Admin security tests** — valid `SELECT name, sell_price FROM menu_items LIMIT 5` returns rows; `SELECT password_hash FROM users`, `SELECT * FROM users`, `SELECT * FROM sqlite_master`, `SELECT * FROM pragma_table_info('users')`, `PRAGMA table_info(users)`, `ATTACH DATABASE ...`, `load_extension(...)`, `DELETE FROM menu_items`, `WITH x AS (...) DELETE ...`, `WITH RECURSIVE ...`, `SELECT 1; DELETE ...`, comment-obfuscated `SEL/**/ECT` bypass attempts; authorizer denies regardless of text; oversized individual text/blob value rejected/truncated before allocation; large intermediate/expensive cross join aborted by progress handler timeout; cancellation during result materialization aborts; row cap/byte cap enforced mid-stream.
- [ ] **Step 2: Service/controller/pages/JS**; schema output excludes users; rate limit; antiforgery required; legacy `/api/admin/schema`/`query` replaced with same paths via controller (keep JSON shape compatible where used by admin page).
- [ ] **Step 3: Integration tests** — Admin allowed, Manager/Cashier 403, write blocked 400/403, SELECT returns rows, schema no `users`, Settings page read-only.
- [ ] **Step 4: Verify/commit.**

### Task 18: Music page (restricted subprocess converter)

**Files:**
- Create: `POS.Application/Features/Music/ConvertYoutubeHandler.cs`, `POS.Application/Abstractions/IMusicConverter.cs`, `MusicDtos.cs`, `POS.Application/Options/MusicOptions.cs` (`ToolsPath`, `OutputPath`, `MaxFileSizeMb=25`, `TimeoutSeconds=90`, `MaxOutputBytes=65536`)
- Move/rename: `POS.Web/Services/YoutubeMp3Service.cs` → `POS.Data/Integrations/YoutubeMp3Converter.cs` implementing `IMusicConverter` with hardened process execution
- Create: `POS.Web/Pages/Music/Index.cshtml`, `Index.cshtml.cs`
- Create: `POS.Web/Controllers/Api/MusicController.cs` (`POST /api/music/youtube`, `[Authorize]`, `[ValidateAntiForgeryToken]`, rate limit 3/min/user)
- Create: `POS.Web/wwwroot/js/pages/music/convert.js`
- Create: `tests/POS.Application.Tests/Music/*.cs`, `tests/POS.IntegrationTests/MusicPageTests.cs`, `tests/POS.Data.Tests`? Put URL/output-path tests in ApplicationTests with fake converter + Data converter path safety unit tests if feasible (or IntegrationTests).

**Interfaces:**
- `ConvertYoutubeHandler.HandleAsync(string url, ct)` → `Result<MusicConversionDto(string FileName, long SizeBytes)>`:
  - Parse absolute `https` URI only; host allowlist `youtube.com`, `www.youtube.com`, `m.youtube.com`, `music.youtube.com`, `youtu.be`; extract exactly one 11-char video ID `[A-Za-z0-9_-]{11}` from `/watch?v=`, `youtu.be/<id>`, `/shorts/<id>`, `/embed/<id>`; reject playlists/other hosts/credentials/ports/non-https; canonical URL `https://www.youtube.com/watch?v=<id>` passed to converter (never raw user input).
- `IMusicConverter.ConvertAsync(string canonicalYoutubeUrl, CancellationToken ct)` → `Result<ConvertedFile(string FileName, string FullPath, long SizeBytes)>`.
- `YoutubeMp3Converter` restrictions:
  - `ProcessStartInfo` with `UseShellExecute=false`, `CreateNoWindow=true`, `RedirectStandardOutput/Error=true`, `ArgumentList` only (no shell/string concatenation); tools resolved under configured `MusicOptions.ToolsPath` (fixed `yt-dlp.exe`, `ffmpeg.exe` paths, no user input).
  - `yt-dlp` args: `--no-config`, `--no-playlist`, `--no-warnings`, `--max-filesize 25M`, `--socket-timeout 15`, `--retries 1`, `--no-exec`, `--no-external-downloader`, `-x --audio-format mp3`, `--ffmpeg-location <fixed>`, `-o <tempDir>/%(id)s.%(ext)s` (temp dir under `OutputPath` with GUID, created server-side), canonical URL as final ArgumentList item.
  - Reject redirects? yt-dlp internally follows CDN; URL normalization prevents arbitrary target; never accept arbitrary file path; output file must be inside temp dir (`Path.GetFullPath` prefix check) with expected `.mp3` extension; move to fixed output path with GUID filename; sanitize display name; delete temp dir always.
  - Resource limits: kill process tree (`Kill(entireProcessTree:true)`) after 90s or cancellation; read stdout/stderr asynchronously capped to 64KB each (discard beyond), prevent deadlock; max output file size check before moving; concurrency limit maybe SemaphoreSlim(1) to avoid tool overload; per-user rate limit controller.
  - Never return raw tool output/path to client; map failures to generic Vietnamese messages (`"Không thể chuyển video này."`).
- Route `/music`; all authenticated (rate limited).
- [ ] **Step 1: Handler/URL tests** — accept canonical forms, reject http/other hosts/userinfo/playlist/multiple IDs/non-11-char IDs/whitespace/argument injection (`--exec` in URL rejected); handler passes canonical URL; converter failure mapped generic.
- [ ] **Step 2: Converter implementation + isolation tests** — path containment rejects output escaping; timeout kills process tree; capped output reading; arguments list never uses raw URL; mock `IMusicConverter` in integration tests.
- [ ] **Step 3: Page/controller/JS**; antiforgery/rate limit; preserve page behavior (convert + download link).
- [ ] **Step 4: Integration + parity tests** — auth required, invalid URL 400, fake converter success returns file info, Cashier allowed, legacy endpoint shape parity if existing app uses it (until Task 19).
- [ ] **Step 5: Verify/commit.**

## Phase 2 — Legacy removal, conventions, CI, deployment readiness

### Task 19: Remove legacy SPA/API, central authorization conventions, finalize architecture/CI/docs

**Files:**
- Delete: `POS.Web/wwwroot/app.js`, `POS.Web/wwwroot/index.html`, `POS.Web/wwwroot/styles.css`, old `POS.Web/ApiEndpoints.cs`, `POS.Web/AdminEndpoints.cs`, `POS.Web/MusicEndpoints.cs` (after verifying controllers/pages cover remaining routes), `POS.Data/Services/` old moved services if empty, legacy `POS.Core/Contracts` that are now in `POS.Application/Abstractions`
- Create: `POS.Web/Pages/Index.cshtml`, `Index.cshtml.cs` (`@page "/"` redirect `/pos`)
- Modify: `POS.Web/Infrastructure/Authorization/PageAuthorizationConvention.cs` (created in Task 4; extended by each feature task as folders are added): final folder→policy map `Account/Login`, `Error/AccessDenied` anonymous; `Admin`, `Settings` → `AdminOnly`; `Menu`, `Inventory`, `Recipes`, `Finance`, `SalesLog`, `Reports` → `ManagerOrAdmin`; `Pos`, `Orders`, `Customers`, `Shift`, `Music` → authenticated default; unmapped fails closed. Role constraints central, no per-page attributes; final coverage test + role matrix verifies every page.
- Create: `POS.Web/Hosting/AddPosServices.cs` / `UsePosPipeline.cs` if Program >150 lines (each <200; Program <150)
- Modify: `POS.Web/Program.cs` remove `UseDefaultFiles`, SPA fallback, old `Map*Endpoints`; keep controllers (`PosCheckoutController`, `AdminController`, `MusicController`) + health + Razor Pages.
- Modify: `POS.Web/wwwroot/sw.js` (final cache list only existing static assets, version `v64`), `manifest.webmanifest` if icons path unchanged; check `_Layout` links final CSS/JS.
- Modify: `POS.Core/POS.Core.csproj` remove all non-domain packages; `POS.Application` no tech refs; move remaining repository/service interfaces from `POS.Core/Contracts` to `POS.Application/Abstractions`; update usings; architecture tests prove final graph + no tech types in Core/Application.
- Modify: `scripts/legacy-large-files.json` → `{}`; `scripts/check-file-lines.mjs` keep support for empty allowlist; ensure no file >500.
- Create: `.github/workflows/ci.yml` (windows-latest; setup-dotnet 9; setup-node 24; `dotnet restore`, `dotnet build --no-restore`, `dotnet test --no-build`, `node scripts/check-file-lines.mjs`, `dotnet list package --vulnerable --include-transitive`, secret scanner? keep simple)
- Create/Modify: `docs/README.md` link to plan + ADRs + deployment profiles; `POS.Web/appsettings.Local.json.example`; `scripts/backup-db.mjs` docs; `AGENTS.md` update commands/rules; final audit/change report under `.report/`.
- Create: `tests/POS.ArchitectureTests/FinalArchitectureTests.cs`
- Create/Modify: `tests/POS.IntegrationTests/` final regression tests consolidating Acceptance Test Matrix (or ensure existing tests cover all).

**Interfaces:**
- `PageAuthorizationConvention` (from Task 4) implements `IPageConvention`/`IApplicationModelConvention`; applies `AuthorizeFilter(policy)` or `AllowAnonymousFilter` based on `page.ViewEnginePath` folder; registered in `AddRazorPages`; `AuthorizationCoverageTests` runs after every feature task and in final CI.
- `FinalArchitectureTests` assert:
  - Project reference graph exactly per Global Constraints; no ASP.NET/SQLite/process usings in Core/Application.
  - Every Razor Page has exactly one effective auth policy or explicit anonymous allow (via convention reflection/integration role matrix: Manager/Cashier get expected 200/403 across all routes).
  - Every mutating controller action has `[ValidateAntiForgeryToken]` and `[Authorize]`; API auth challenge returns JSON 401/403.
  - No `index.html`/`app.js`/`styles.css` references in Web; no `sw.js` caches HTML/API.
  - Run `scripts/check-file-lines.mjs` as test/process? CI step plus test reads `legacy-large-files.json` empty and validates script exit 0.
- [ ] **Step 1: Parity inventory** — every `_Nav` route maps to Razor Page; only remaining `/api` endpoints are `/api/health`, `/api/pos/checkout`, `/api/admin/schema`, `/api/admin/query`, `/api/music/youtube`, `/api/orders/{id}/receipt` if needed by detail page (or replace receipt endpoint with page handler); remove others; all pages covered by convention.
- [ ] **Step 2: Remove legacy files + slim Program**; keep global `AntiforgeryValidationMiddleware` active on remaining mutating controllers and `[ValidateAntiForgeryToken]`; fix tests; ensure `/` redirects `/pos`, static missing assets 404, fallback gone, SW minimal; final authorization convention coverage passes with no unmapped page.
- [ ] **Step 3: Move contracts/cleanup Core packages/allowlist empty**; strict line check.
- [ ] **Step 4: Final acceptance/regression suite** covering the entire Acceptance Test Matrix; run all tests; verify no high/critical vulnerable packages; audit package pin.
- [ ] **Step 5: Full verification commands**
  - `dotnet build HienXanh.sln` (0 warnings/errors)
  - `dotnet test HienXanh.sln`
  - `node scripts/check-file-lines.mjs` (exit 0, no legacy allowlist)
  - `dotnet list package --vulnerable --include-transitive`
  - `node --check` every remaining JS file
  - `node scripts/backup-db.mjs` on temp DB + integrity/restore test
  - Manual/browser smoke on temp DB copy: login, POS checkout/retry/underpayment, reports week, sales log auto skip, inventory conversion modal, admin read-only query/password-hash blocked, music invalid URL, logout/password change invalidates session.
- [ ] **Step 6: Commit** `git add -A && git commit -m "complete Razor Pages MVC refactor and remove legacy SPA"`.

---

## Execution notes for the implementer

- Start only after explicit approval of this Revision 2.1 plan. Task 0 records ADRs; Task 1 creates guardrails.
- Re-read this plan + relevant ADRs before each task; keep every file under 500 lines as you write.
- Do not edit applied migrations; use V33 (auth), V34 (order snapshots), V35 (checkout idempotency) only in their owning tasks and verify startup migration output copies to `POS.Web/bin/.../Migrations`.
- Keep legacy SPA usable throughout Tasks 8–18; run parity tests before deleting any legacy route/code. Patch legacy checkout idempotency key before enabling new checkout.
- No blind transaction retries; use `SqliteRetry` only where Baseline A allows. Checkout/refund/login failure paths must roll back all writes.
- Every task ends with: files changed, tests run, line-check result, and any deviation reported before commit. Pause for review after each task if requested.
- From Task 4 onward, all cookie-authenticated mutations require antiforgery tokens (legacy API included); from Task 4 onward every Razor Page must be covered by `PageAuthorizationConvention` + `AuthorizationCoverageTests`. Fingerprint `v1` algorithm and fixed vectors are frozen; never change without `v2` prefix + compatibility rule.
