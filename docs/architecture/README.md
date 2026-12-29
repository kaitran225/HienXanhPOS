# Architecture decisions

| Doc | Decision |
| --- | --- |
| [ADR-0001](decisions/ADR-0001-transactions-and-sqlite.md) | Transaction ownership, `BeginTransaction(deferred:false)`, SQLite FK/WAL/busy timeout, bounded retry, conditional stock |
| [ADR-0002](decisions/ADR-0002-idempotency.md) | Checkout idempotency key, duplicate/conflict semantics, fingerprint `v1` canonicalization |
| [ADR-0003](decisions/ADR-0003-money-rules.md) | VND rounding, whole-đồng persistence (`Money`), pricing/points/tax/delivery/payment rules |
| [ADR-0004](decisions/ADR-0004-timezone.md) | Configured business timezone, UTC storage, `IBusinessClock`, midnight/DST tests |
| [ADR-0005](decisions/ADR-0005-auth-session-cookie-profiles.md) | Users/roles, cookie security profiles, 8h session + stamp invalidation, lockout, CSRF/page authorization |
| [ADR-0006](decisions/ADR-0006-admin-sql-security.md) | Read-only authorizer-protected admin SQL, sensitive-table denial, streaming limits |
| [ADR-0007](decisions/ADR-0007-legacy-compatibility.md) | Legacy SPA parity, checkout adapter ownership, CSRF migration, cleanup |
