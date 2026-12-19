# ADR-0006: Admin SQL console restrictions

- Status: Accepted baseline for Revision 2.1
- Date: 2026-12-19
- Source: `docs/superpowers/plans/2026-12-19-enterprise-razor-mvc-refactor.md` Baseline F

## Context

The admin SQL viewer is an authenticated Admin feature, but keyword filtering is not a security boundary. The console must be read-only even with obfuscated SQL, sensitive auth tables must be unreachable, and expensive queries/large values must not exhaust memory or CPU.

## Decision

- **Primary boundary is SQLite capability restriction**, not text parsing:
  - Dedicated connection `Mode=ReadOnly;Pooling=false`; `PRAGMA query_only=ON;`.
  - Extension loading disabled (never `EnableExtensions`; authorizer denies `load_extension`).
  - Register SQLite authorizer via `SQLitePCL.raw.sqlite3_set_authorizer` allowlisting only `SQLITE_SELECT`, `SQLITE_READ` on explicitly allowed business tables, safe scalar `SQLITE_FUNCTION` (deny `load_extension`, `writefile`, `readfile`, system functions), `SQLITE_RECURSIVE` disabled; deny `INSERT/UPDATE/DELETE/DDL/ATTACH/DETACH/PRAGMA/TRANSACTION/SAVEPOINT/ANALYZE/REINDEX`; deny `SQLITE_READ` on `users`, `sqlite_master`, `sqlite_schema`, `sqlite_temp_master`, `pragma_*` table-valued functions.
  - Schema endpoint uses a separate fixed allowlist query for business tables/columns, excluding `users`/credential columns; never exposes `password_hash`/`security_stamp`.
- **Secondary (defense in depth):** single-statement only (reject any `;` except optional trailing), reject empty/comment-only, strip comments before keyword check; allow only `SELECT`/non-recursive `WITH ... SELECT`; reject `WITH RECURSIVE`; keyword denylist is secondary only.
- **Limits enforced while preparing/stepping/reading:**
  - Raw `SQLitePCL.raw` stepping (`sqlite3_prepare_v2`/`sqlite3_step`/`sqlite3_column_*`) with `sqlite3_progress_handler` during prepare/step aborting on elapsed > 5s, `CancellationToken` cancellation, or accumulated output bytes over cap.
  - `sqlite3_limit` caps: `SQL_LENGTH` 10 KB, `COLUMN` 32, `LENGTH` 64 KB per value, `EXPR_DEPTH` 50, `COMPOUND_SELECT` 4, `VDBE_OP` 100000.
  - Inspect `sqlite3_column_bytes` before copying each value; reject/truncate values > 64 KB without allocating (`Truncated`, `TruncationReason=value_too_large`).
  - Stop mid-stream at 500 rows or 512 KB total result bytes (`Truncated`).
  - Command timeout 5s; rate limit 10 queries/min per Admin user.
- `AdminQueryStore.RunReadOnlyAsync(string sql, int maxRows, TimeSpan timeout, ct)` returns `Result<AdminQueryResult(Columns, Rows, RowCount, Truncated, TruncationReason)>`; errors `forbidden`/`invalid_query`/`timeout`/`value_too_large`. Any large intermediate result / expensive cross join is aborted by progress-handler deadline; cancellation during result materialization aborts.

## Consequences

- Admin SQL cannot read password hashes/auth records even with obfuscated or schema-introspection queries.
- Schema UI must be maintained by allowlist when new business tables are added; auth tables never appear.
- Memory stays bounded during result materialization.

## Tests

`AdminPageTests`/`AdminQueryTests`: SELECT business data works; `users`/password_hash/`sqlite_master`/`pragma_table_info('users')`/`PRAGMA`/`ATTACH`/`load_extension`/DELETE/DDL/`WITH ... DELETE`/`WITH RECURSIVE`/multi-statement/comment-obfuscated SQL rejected; authorizer denies regardless of parser; oversized single text/blob rejected/truncated before allocation; expensive cross join times out via progress handler; cancellation during materialization aborts; row/byte caps mid-stream; Admin only, Manager/Cashier 403; write blocked.
