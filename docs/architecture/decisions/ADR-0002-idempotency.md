# ADR-0002: Checkout idempotency and deterministic request fingerprint

- Status: Accepted baseline for Revision 2.1
- Date: 2026-12-19
- Source: `docs/superpowers/plans/2026-12-19-enterprise-razor-mvc-refactor.md` Baseline B/B.1

## Context

Concurrent checkout requests, double-submits, and retries after lost HTTP responses must not create duplicate orders. A duplicate key must not return an unrelated order when the payload differs.

## Decision

- **Request key:** `clientRequestId` required for new checkout (`PosCheckoutController` and adapted legacy endpoint). Trimmed, length 8–64, chars `[A-Za-z0-9_-]` (UUID recommended). Missing/empty key is 400.
- **Storage:** `orders.client_request_id TEXT NULL`, `orders.request_fingerprint TEXT NULL`, `orders.receipt_snapshot TEXT NULL`; unique partial index `UX_orders_client_request_id ON orders(client_request_id) WHERE client_request_id IS NOT NULL`.
- **Duplicate behavior:**
  - Same key + same fingerprint: `200 OK` with original persisted `{ result, receipt }` snapshot from `orders.receipt_snapshot` (never recomputed with current menu/price/config). `AlreadyExisted = true`.
  - Same key + different fingerprint: `409 Conflict` `{ error: "Mã yêu cầu đã được dùng cho đơn hàng khác." }`; never return the other order.
- **Retention:** key lives as long as the order row; unique globally; no expiry/cleanup. Refunded/voided orders still return original receipt/result for the same key. New order requires new key.
- **Transaction boundary:** Store checks key/fingerprint and performs pricing/stock/persistence inside one `SqliteTransactionRunner.ExecuteImmediateAsync`. Same-key duplicate-race unique-constraint failures re-read the existing row and compare fingerprint. No blind retry.
- **Legacy SPA:** patch `app.js` first: generate UUID at first submit, store `state.checkout.clientRequestId`, keep key while payload unchanged across retries/timeouts, reset on cart/options/quantity/amount/method/payment/coupon/note change or success. Legacy request includes key; response shape `{ result, receipt }` unchanged. Adapter owns legacy mapping; no server-generated key per attempt.
- **Actor identity:** public `CheckoutRequestDto` has no client `Username`; actor comes from authenticated identity. Legacy adapter ignores legacy `Username`.

## Fingerprint format `v1`

- `requestFingerprint = "v1:" + lowercase hex SHA-256(canonical UTF-8 JSON bytes)`. No BOM.
- Canonical JSON: no whitespace; `System.Text.Json` with `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` (non-ASCII literal, standard escapes for `"`/`\`/control); lowercase `true`/`false`/`null`; integers as JSON numbers. Properties written in listed alphabetical order with `Utf8JsonWriter`. Excludes `clientRequestId`.
- Top-level order: `actorUsername`, `amountPaid`, `couponCode`, `customerId`, `customerName`, `deliveryAddress`, `deliveryFee`, `lines`, `note`, `paymentMethod`, `phoneNumber`, `redeemPoints`, `serviceType`, `tableId`.
- Line order: sort canonical line JSON strings with `StringComparer.Ordinal`. Duplicate identical lines are retained (not merged); duplicate option IDs collapse and sort ascending. Line properties: `isCombo`, `menuItemId`, `note`, `optionValueIds`, `quantity`.
- Strings: Unicode NFC + trim. Required non-blank (`actorUsername`, `paymentMethod`, `serviceType`) reject blank. Optional (`couponCode`, `customerName`, `deliveryAddress`, `note`, line `note`, `phoneNumber`): null/empty/whitespace ⇒ JSON null; otherwise trimmed NFC (internal whitespace preserved).
- Field rules:
  - `actorUsername`: authenticated identity, trim + NFC + lowercase invariant.
  - `amountPaid`, `deliveryFee`: `decimal`, round `AwayFromZero` to whole đồng, reject negative, serialize integer; `-0` ⇒ `0`.
  - `couponCode`: trimmed NFC, uppercase invariant; blank ⇒ null.
  - `customerId`, `tableId`: null or positive int (0/negative rejected).
  - `paymentMethod`: canonical `Cash`, `Card`, `Transfer`, `QR`; unknown rejected.
  - `serviceType`: canonical `Dine-in`, `Takeaway`, `Delivery` (case-insensitive, legacy `dinein` accepted); unknown rejected.
  - `redeemPoints`: int ≥ 0.
  - `lines`: non-empty; quantity > 0, menuItemId > 0, option IDs > 0.
- Stock validation/deduction aggregates quantity per `menuItemId` across all lines; duplicate lines with different options share inventory stock. Two lines qty 1 vs one line qty 2 have different fingerprints but same totals/stock aggregation.
- Any future change requires a new prefix (`v2:`) and compatibility rule; `v1` is frozen.

## Fixed test vectors (pinned)

| Vector | Canonical JSON | Expected fingerprint |
|---|---|---|
| A | `{"actorUsername":"admin","amountPaid":20000,"couponCode":null,"customerId":null,"customerName":null,"deliveryAddress":null,"deliveryFee":0,"lines":[{"isCombo":false,"menuItemId":1,"note":"ít đá","optionValueIds":[2],"quantity":2}],"note":"khách quen","paymentMethod":"Cash","phoneNumber":"0901234567","redeemPoints":0,"serviceType":"Dine-in","tableId":null}` | `v1:3a4245b25e7a2b755a7a1799b665d80b7e394de049bea21627952fe2c5fa3864` |
| B | `{"actorUsername":"cashier","amountPaid":55000,"couponCode":"CODE","customerId":7,"customerName":"An","deliveryAddress":null,"deliveryFee":5000,"lines":[{"isCombo":false,"menuItemId":2,"note":null,"optionValueIds":[3,5],"quantity":1},{"isCombo":true,"menuItemId":1,"note":"bớt đá","optionValueIds":[],"quantity":2}],"note":null,"paymentMethod":"Transfer","phoneNumber":null,"redeemPoints":10,"serviceType":"Takeaway","tableId":3}` | `v1:7fbb897d41222ed1a595d3890cd5c99d094badf0a1c3712ece3504028b0d7392` |

## Tests

`FingerprintTests` (fixed vectors, equivalence inputs, NFC, duplicate option IDs/line order, reverse input order for vector B), `CheckoutIdempotencyTests` (same key/same payload, different payload 409, lost-response retry, concurrent same key), `CheckoutConcurrencyTests` (duplicate cart lines combined stock cannot oversell), `LegacyCheckoutCompatTests`, `LegacyCheckoutDiTests`.
