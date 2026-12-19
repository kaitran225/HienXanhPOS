# ADR-0003: Money and rounding rules

- Status: Accepted baseline for Revision 2.1
- Date: 2026-12-19
- Source: `docs/superpowers/plans/2026-12-19-enterprise-razor-mvc-refactor.md` Baseline C

## Context

Checkout must have one authoritative pricing implementation shared by POS page, legacy adapter, receipt, and tests. Existing SQLite monetary columns are `REAL`; new columns should avoid floating-point persistence.

## Decision

- Currency is VND (0 decimals). All authoritative math uses `decimal` in `POS.Core`/`POS.Application`; never `double`/`float`. Every checkpoint rounds with `MidpointRounding.AwayFromZero` to 0 decimal places.
- **Persistence:** new monetary columns from V34 onward use SQLite `INTEGER` đồng (e.g. snapshot option extra price). Existing `REAL` monetary columns remain compatible but Data writes/reads whole đồng via `POS.Data/Persistence/Money.cs`:
  - `decimal Normalize(decimal value)` — round AwayFromZero to 0 decimals.
  - `long ToDb(decimal value)` — normalize; require whole đồng; reject fractional/out-of-range; return `long`.
  - `decimal FromDb(long value)` / `FromDb(object dbValue)` — convert integer/whole `REAL` to decimal without double rounding; reject non-whole legacy REAL values.
  - Never pass binary float into pricing; never do decimal money math in SQLite `REAL` arithmetic. Report sums in C# decimal; SQL aggregation of legacy REAL must cast to integer đồng (`CAST(ROUND(col) AS INTEGER)`) and be exact-tested.
- **Pricing order:**
  1. Line unit price = `menu_items.sell_price` + sum of `product_option_values.extra_price` for selected option values linked to that item (per-unit surcharge; negative rejected; unknown/unlinked option rejected; quantity ≤ 0 rejected).
  2. Subtotal = sum over lines of `Round(unitPrice * quantity, 0)`.
  3. Discount = one coupon code (trimmed case-insensitive against `discounts`; `is_disabled = 0` and `start_date <= businessToday <= end_date` using business timezone). Percentage applies to entire subtotal including option surcharges: `Round(subtotal * percentage / 100, 0)`, capped at subtotal. `discounts.menu_item_id` is not used for order coupons unless a future rule scopes it.
  4. Points redemption only for attached customer, `Loyalty:ValuePerPoint`; `pointsDiscount = Round(redeeming * valuePerPoint, 0)`; `redeem cap = min(requested, available customer points, floor((subtotal - couponDiscount) / valuePerPoint))`; applied after coupon and before tax; cannot reduce taxable base below zero; `orders.discount_amount = couponDiscount + pointsDiscount`; `points_redeemed` stored separately.
  5. Tax exclusive: `Round((subtotal - discount_amount) * Tax:Rate, 0)`; option surcharges taxable; delivery fee **not taxable**.
  6. Delivery fee = `max(0, request.DeliveryFee)` added after tax. Total = `subtotal - discount_amount + tax_amount + delivery_fee`; total never negative.
  7. Payment methods canonical `Cash`, `Card`, `Transfer`, `QR`. Cash requires `amountPaid >= total` (`insufficient_payment` otherwise); `change = amountPaid - total`. Non-cash requires `amountPaid == total` or omitted/0 normalized to total; no change; below-total rejected. Negative or fractional-đồng amounts rejected. Client defaults cash input to total.
  8. Points earned only when customer attached and payment complete: `floor(total / Loyalty:EarnPerAmount) * Loyalty:EarnPoints`, awarded atomically in checkout transaction.
  9. `DiscountAmount` remains total discount (coupon + points value) for legacy response compatibility.
  10. Duplicate cart lines: line-level pricing keeps each line, but stock validation/deduction aggregates required quantity per `menuItemId` across all lines (including different options/combos). Combined required > stock ⇒ whole checkout fails `out_of_stock` and rolls back; no partial decrement.

## Consequences

- Application computes totals once; Web/UI does display-only client arithmetic; server is authoritative.
- Existing API shapes (`subtotal`, `discountAmount`, `taxAmount`, `deliveryFee`, `grandTotal`, `amountPaid`, `changeAmount`, `pointsRedeemed`, `pointsEarned`) remain.

## Tests

`OrderPricingTests`/`Checkout*`: underpayment rejected, exact/overpay cash change, option surcharge included/taxable, coupon active window fixed clock, points cap and non-negative taxable base, delivery non-taxable, tax exclusive, duplicate line combined stock failure, decimal whole-đồng round-trip in `MoneyPrecisionTests`.
