# Deployment profiles and security settings

## Cookie security (`Auth:CookieSecurityMode`)

| Deployment profile | Setting | Cookie `SecurePolicy` | Behaviour |
|---|---|---|---|
| Local development (`Development`) | default `SameAsRequest` (or explicitly set) | `SameAsRequest` | localhost HTTP permitted |
| Production HTTPS | default `Always` | `Always` | Requires HTTPS/reverse proxy/Tailscale HTTPS; configure forwarded headers if TLS terminates at proxy |
| Trusted LAN HTTP | explicit `TrustedLanHttp` | `SameAsRequest` | Explicit opt-in; startup logs a warning; only for a trusted private LAN |

Production fails startup unless `Auth:CookieSecurityMode` is explicitly `TrustedLanHttp` or HTTPS-only `Always`. Never silently allow insecure cookies in Production.

## Session lifecycle

- Cookie authentication: `ExpireTimeSpan = Auth:SessionHours` (default 8h), `SlidingExpiration = false`, `HttpOnly = true`, `SameSite = Lax`, no persistent "remember me".
- Cookie carries user id/username/role + `security_stamp`. `OnValidatePrincipal` loads the user on each request and rejects if missing, `is_active = 0`, role changed, or stamp mismatch.
- Password change, role change, and disable rotate `security_stamp` and invalidate all existing sessions.
- Logout is POST-only and antiforgery-protected.
- AJAX/API authentication challenges return JSON 401/403; Razor page requests redirect to `/Account/Login` or `/Account/AccessDenied`.

## CSRF

- From authentication enablement onward, every cookie-authenticated mutation (`POST`/`PUT`/`PATCH`/`DELETE`) requires a valid ASP.NET Core antiforgery token.
- `GET /api/antiforgery/token` returns `{ token }` and sets the antiforgery cookie; the legacy SPA `api()` wrapper sends `RequestVerificationToken` on mutating requests.
- Razor forms include the token automatically; login/logout POSTs are protected too.
- Only GET/HEAD/OPTIONS and anonymous `/api/health` are exempt.

## Initial administrator

- On startup after migrations, if the `users` table is empty, `Auth:InitialAdminPassword` must be set (for example in `appsettings.Local.json` or environment `Auth__InitialAdminPassword`).
- Missing password with no users aborts startup; never use a hard-coded default password.
- `POS.Web/appsettings.Local.json` is gitignored; see `appsettings.Local.json.example`.

## Backups

- `scripts/backup-db.mjs` uses Node 24 `node:sqlite`, checkpoints WAL, and writes `backups/hienxanh-YYYYMMDD-HHmmss.db` with a `VACUUM INTO` snapshot.
- `backups/` is gitignored. On Unix the file/dir are created with `0600`/`0700`; on Windows restrict the folder ACL to the service account and Administrators (for example `icacls backups /inheritance:r /grant:r "%USERNAME%":(OI)(CI)F /grant:r "Administrators":(OI)(CI)F`).
- Verify restores with `PRAGMA integrity_check` and smoke queries before relying on a backup.

## Security headers

- `SecurityHeadersMiddleware` sets `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy`, and CSP:
  `default-src 'self'; img-src 'self' data: blob:; style-src 'self' 'unsafe-inline'; script-src 'self'; connect-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'`.
- `style-src 'unsafe-inline'` is temporary for existing inline style attributes; `script-src 'self'` is enforced (the legacy inline theme script moved to `/js/theme-init.js`). No `unsafe-eval`.
- Kestrel sends no `Server` header.
