# ADR-0005: Authentication, sessions, cookie deployment profiles, and CSRF

- Status: Accepted baseline for Revision 2.1
- Date: 2026-12-19
- Source: `docs/superpowers/plans/2026-12-19-enterprise-razor-mvc-refactor.md` Baseline E and G

## Context

The legacy API has no authentication; the app is exposed on LAN. The migration must add login/RBAC immediately without leaving a CSRF gap or permitting insecure production cookies, and login must resist lockout races and password/role changes during verification.

## Decision

- **V33 users schema:** `users(id, username UNIQUE COLLATE NOCASE, display_name, role CHECK IN ('Admin','Manager','Cashier'), password_hash, security_stamp TEXT NOT NULL, is_active INTEGER NOT NULL DEFAULT 1, failed_attempts INTEGER NOT NULL DEFAULT 0, lockout_until TEXT NULL, created_at, updated_at)`.
- **Password hashing:** `IPasswordHasher` port in Application; `AspNetPasswordHasher` wraps `PasswordHasher<AppUser>`. Login runs `Verify` against a fixed dummy hash for unknown users to reduce timing/user enumeration.
- **Roles/policies:** `AdminOnly` (Admin); `ManagerOrAdmin` (Manager, Admin); default fallback requires authenticated user. All authenticated: POS/Orders/Customers/Shift/Music. `ManagerOrAdmin`: Menu/Inventory/Recipes/Finance/SalesLog/Reports. `AdminOnly`: Admin/Settings. Refund action and shift ownership checks are handled in Application/PageModel authorization service calls; no per-page ad-hoc role attributes.
- **Cookie security profiles (`Auth:CookieSecurityMode`):**

| Deployment profile | Setting | Cookie `SecurePolicy` | Notes |
|---|---|---|---|
| Local development (`Development`) | default `SameAsRequest` | `SameAsRequest` | localhost HTTP allowed |
| Production HTTPS | default `Always` | `Always` | HTTPS/reverse proxy/Tailscale HTTPS; configure forwarded headers if proxy |
| Trusted LAN HTTP | explicit `TrustedLanHttp` | `SameAsRequest` | explicit opt-in; logs startup warning; documented risk |

Production fails startup unless `CookieSecurityMode` is explicitly `TrustedLanHttp` or HTTPS-only `Always`; never silently allow insecure cookies in Production.

- **Session lifecycle:** 8-hour absolute session (`ExpireTimeSpan = 8h`, `SlidingExpiration = false`), HttpOnly, `SameSite=Lax`, no persistent remember-me. Cookie carries user id/username/role + `security_stamp`. `OnValidatePrincipal` loads the user on each request and rejects if missing, `is_active = 0`, role changed, or stamp mismatch; rejects sign-out + clears cookie. Password/role change/disable rotates `security_stamp` (invalidates all sessions; password change requires re-login). Logout POST is antiforgery-protected.
- **AJAX auth challenges:** cookie events `OnRedirectToLogin`/`OnRedirectToAccessDenied` return 401/403 JSON `{ error, code }` for `/api/*`, `X-Requested-With: XMLHttpRequest`, or JSON Accept; otherwise redirect to `/Account/Login` or `/Account/AccessDenied`.
- **Lockout/login race (P1-01/P1-02):** failed logins use atomic `UPDATE users SET failed_attempts = failed_attempts + 1, lockout_until = CASE ... END WHERE id=@Id RETURNING ...`. Success uses observed stamp in one conditional update:
  ```sql
  UPDATE users
  SET failed_attempts = 0, lockout_until = NULL
  WHERE id = @Id
    AND is_active = 1
    AND security_stamp = @ExpectedSecurityStamp
    AND (lockout_until IS NULL OR lockout_until <= @NowUtc);
  ```
  Zero rows updated (password reset/role change/disable/lockout landed during verification) rejects login with the generic message and no cookie. Threshold 5 failures, 15 minutes lockout. Initial admin seed uses one immediate transaction with `INSERT ... WHERE NOT EXISTS (SELECT 1 FROM users)`; concurrency-safe.
- **Immediate CSRF protection from Task 4:** `GET /api/antiforgery/token` returns `{ token }` from `IAntiforgery.GetAndStoreTokens` and sets antiforgery cookie. Global `AntiforgeryValidationMiddleware` after authentication rejects every unsafe method (`POST/PUT/PATCH/DELETE`) on `/api/*` and all cookie-authenticated page/controller endpoints unless `IAntiforgery.ValidateRequestAsync` succeeds (header `RequestVerificationToken` or form field `__RequestVerificationToken`). Only GET/HEAD/OPTIONS and explicitly anonymous `/api/health` are exempt. Login/logout and all Razor forms include tokens. Legacy `app.js` `api()` wrapper fetches/caches the token after login, sends header on every mutation, retries once with refreshed token on token failure. No progressive postponement to Task 19.
- **Authorization conventions from Task 4:** `PageAuthorizationConvention` maps page folders to policies (`Account/Login`, `Account/AccessDenied` anonymous; `Admin`/`Settings` AdminOnly; `Menu`/`Inventory`/`Recipes`/`Finance`/`SalesLog`/`Reports` ManagerOrAdmin; `Pos`/`Orders`/`Customers`/`Shift`/`Music` authenticated default; unmapped fails closed). `AuthorizationCoverageTests` enumerates all Razor Pages and asserts policy/anonymous metadata; feature tasks update the map before adding pages and extend role-matrix tests.

## Consequences

- All existing cookie-auth mutations require token changes in legacy SPA wrapper at the same task as auth enablement.
- Changing a user's role/password/active flag invalidates existing cookies immediately.
- Production LAN HTTP requires explicit opt-in and warning.

## Tests

`AuthTests`, `AuthConcurrencyTests`, `SessionLifecycleTests`, `AntiforgeryTests`, `AuthorizationCoverageTests`: concurrent failed logins cannot bypass lockout; password/role change during login verification rejects login (barrier `IPasswordHasher` decorator); disabled user with existing cookie rejected; old cookie rejected after password change; 8h absolute/no sliding; unauthenticated API 401 JSON vs HTML redirect; all legacy mutations without token rejected; cross-session/invalid tokens rejected; valid token works; coverage test for every page.
