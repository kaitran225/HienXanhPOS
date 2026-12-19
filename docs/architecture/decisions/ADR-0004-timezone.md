# ADR-0004: Business timezone and UTC contract

- Status: Accepted baseline for Revision 2.1
- Date: 2026-12-19
- Source: `docs/superpowers/plans/2026-12-19-enterprise-razor-mvc-refactor.md` Baseline D

## Context

Orders are stored in UTC (`created_at`), while reports, sales-log POS-date rules, discounts, shifts, and receipts use local business dates. Relying on host timezone or SQLite `'localtime'` makes behavior environment-dependent and breaks around midnight/DST.

## Decision

- Config `Business:TimeZone` is an IANA ID, default `Asia/Ho_Chi_Minh`, validated at startup with `TimeZoneInfo.FindSystemTimeZoneById`. Invalid configured value fails startup; absence uses default.
- All persisted timestamps are UTC text `yyyy-MM-dd HH:mm:ss` (C# clock formatted or SQLite `datetime('now')`). Timezone conversion always uses `TimeZoneInfo`, never host timezone or SQLite `'localtime'`.
- Application port (`POS.Application/Abstractions/IBusinessClock.cs`):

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

- `SystemBusinessClock` uses `IOptions<BusinessOptions>`; tests use `FixedBusinessClock`.
- Local business date for a UTC timestamp: `TimeZoneInfo.ConvertTimeFromUtc(utc, clock.TimeZone)` → `DateOnly`.
- Report/grid queries derive UTC boundaries as `[from 00:00 local → UTC, (to+1) 00:00 local → UTC)` and filter `created_at >= @FromUtc AND created_at < @ToUtc`.
- Sales-log `hasPosOrders` per `sale_date`: Data checks existence of orders in the UTC range for that business date via `IBusinessClock`; never SQLite `'localtime'`.
- Hourly reports: load order timestamps/totals within UTC range and group by `ConvertTimeFromUtc(created_at, timezone).Hour` in C#, not SQLite `'localtime'`.
- Discount active-date checks, shift dates, receipt display, and backup filenames use the business clock/local time; receipts print local `dd/MM/yyyy HH:mm`.
- Legacy response shapes remain; dates in JSON stay `yyyy-MM-dd`.

## Consequences

- Business logic is deterministic in tests and on servers in another timezone.
- Midnight and DST behavior must be tested with fixed clocks and known store data.

## Tests

`MidnightTests` (Asia/Ho_Chi_Minh UTC+7): order stored `2026-12-18 17:30:00 UTC` = local `2026-12-19 00:30`; sales-log `2026-12-19` auto row is excluded (`hasPosOrders=true`); report range `2026-12-19..2026-12-19` includes order; `2026-12-18..2026-12-18` excludes it; hourly grouping uses local hour. DST test with `America/New_York` across DST boundary verifies boundary conversion. `SalesReportServiceTests` and `OrdersPageTests` use fixed clock for receipt local time.
