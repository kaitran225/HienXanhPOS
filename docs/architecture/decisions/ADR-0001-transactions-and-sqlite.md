# ADR-0001: Transaction ownership and SQLite strategy

- Status: Accepted baseline for Revision 2.1 (implementation gated on plan approval)
- Date: 2026-12-19
- Source: `docs/superpowers/plans/2026-12-19-enterprise-razor-mvc-refactor.md` Baseline A

## Context

Checkout, refunds, login failure/lockout updates, initial admin seeding, and shift close touch multiple tables and must be atomic. The app keeps SQLite + DbUp + parameterized raw SQL; concurrent writers and stock checks must not oversell or lose updates.

## Decision

- **Transaction ownership:** Application handlers own use-case boundaries through Application ports implemented by Data (`ICheckoutStore`, `IOrderTransactionStore`, etc.). Application never opens connections or runs SQL; Data never makes pricing/policy decisions.
- **Connections:** every SQLite connection uses `ForeignKeys = true` and `DefaultTimeout = 5`. Initializer runs `PRAGMA journal_mode=WAL;`, `PRAGMA synchronous=NORMAL;`, `PRAGMA busy_timeout=5000;` and verifies `PRAGMA foreign_keys=1` / `journal_mode=wal`.
- **Single write transaction mechanism:** `Microsoft.Data.Sqlite` `connection.BeginTransaction(deferred: false)` (issues `BEGIN IMMEDIATE`). Do not run manual `BEGIN`/`COMMIT`/`ROLLBACK` SQL or mix raw SQL transactions with `SqliteTransaction`. All commands inside use `SqliteTransactionContext.CreateCommand(sql)`, which sets `command.Transaction = Transaction`.
- **Runner contract (`POS.Data/Persistence/SqliteTransactionRunner.cs`):**

```csharp
public static async Task<Result<T>> ExecuteImmediateAsync<T>(
    IDbConnectionFactory factory,
    Func<SqliteTransactionContext, CancellationToken, Task<Result<T>>> work,
    CancellationToken ct = default);
```

- `SqliteTransactionContext` is Data-internal: `SqliteConnection Connection`, `SqliteTransaction Transaction` (never leaked to Application), and `SqliteCommand CreateCommand(string sql)`.
- Runner owns open, begin, commit, rollback, and disposal. It commits **only** when `work` returns `Result.IsSuccess`; `Result.Failure`, exception, or cancellation rolls back. `await using` disposal always runs. Rollback failure is logged without hiding the original error. If commit throws, rollback is attempted and failure reported.
- **Retry policy (`SqliteRetry`):** retry only read-only or standalone operations on `SqliteException` codes 5/6 (`SQLITE_BUSY`/`SQLITE_LOCKED`), max 3 attempts with 50/100/200 ms + jitter. Never wrap a whole checkout or refund transaction in retry; a checkout retry must re-enter the idempotency-key check.
- **Stock:** conditional SQL `UPDATE menu_items SET quantity = quantity - @Qty WHERE id = @Id AND quantity >= @Qty`; 0 rows affected is `out_of_stock` and rolls back. Required quantity is aggregated per `menuItemId` across all cart lines. No clamping to zero.
- **FK/integrity:** FK enabled on every connection; duplicate/constraint errors map to 409 Vietnamese message; exhausted busy maps to 503/409 retryable JSON. Multi-table operations (checkout, refund, initial admin seed, shift close, conversion replace where atomic) run in one immediate transaction.

## Consequences

- Application code cannot accidentally commit or leak transactions; Data must pass `SqliteTransactionContext` to all statements.
- No blind retry of money mutations; callers handle retryable failures explicitly.
- Tests must prove rollback on failure/cancellation and concurrent serialization.

## Tests

`TransactionContractTests`, `CheckoutConcurrencyTests`, `RefundConcurrencyTests`, `DatabaseHardeningTests`: business `Result.Failure` after partial INSERT rolls back; exception after partial INSERT rolls back/disposes; cancellation rolls back; connection usable after failure; two concurrent immediate transactions serialize; conditional stock update prevents oversell; FK rejects orphan rows; WAL/FK pragmas verified.
