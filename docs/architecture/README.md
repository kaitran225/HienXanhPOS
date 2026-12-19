# Architecture decisions

Source plan: [`docs/superpowers/plans/2026-12-19-enterprise-razor-mvc-refactor.md`](../superpowers/plans/2026-12-19-enterprise-razor-mvc-refactor.md)
(Revision 2.1).

These ADR records are the Gate 0 (Task 0) checkpoint from that plan. Implementation starts at Task 1 only after plan approval; these records mirror the approved baseline so code/tests cite one decision source.

| ADR | Decision |
|---|---|
| [ADR-0001](decisions/ADR-0001-transactions-and-sqlite.md) | Transaction ownership, `BeginTransaction(deferred:false)` contract, SQLite FK/WAL/busy timeout, bounded retry, conditional stock |
| [ADR-0002](decisions/ADR-0002-idempotency.md) | Checkout idempotency key, duplicate/conflict semantics, fingerprint `v1` canonicalization + fixed vectors |
| [ADR-0003](decisions/ADR-0003-money-rules.md) | VND decimal rounding, whole-đồng persistence (`Money`), pricing/points/tax/delivery/payment rules |
| [ADR-0004](decisions/ADR-0004-timezone.md) | Configured business timezone, UTC storage, `IBusinessClock`, midnight/DST tests |
| [ADR-0005](decisions/ADR-0005-auth-session-cookie-profiles.md) | Users/roles, cookie security profiles, 8h session + stamp invalidation, atomic lockout, immediate CSRF and page authorization conventions |
| [ADR-0006](decisions/ADR-0006-admin-sql-security.md) | Read-only authorizer-protected admin SQL, sensitive table denial, streaming resource limits |
| [ADR-0007](decisions/ADR-0007-legacy-compatibility.md) | Legacy SPA parity, checkout adapter ownership without DI cycles, CSRF migration, final cleanup |

## Plan gate

- Revision 2.1 awaits final audit/approval.
- Task 0 recorded these ADRs only; no source, tests, migrations, or runtime behavior changed.
- Next after approval: Task 1 (`scripts/check-file-lines.mjs` + legacy allowlist).
