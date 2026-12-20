# HienXanh POS
Web-only point-of-sale for a café: ASP.NET Core API plus a responsive
website and installable mobile PWA (vanilla JS/CSS, no build step), backed by
SQLite with DbUp migrations. .NET 9, three projects:

- `POS.Web` — ASP.NET Core API + web/mobile PWA (`wwwroot/`)
- `POS.Core` — models and repository contracts (must stay UI-free)
- `POS.Data` — SQLite repositories and schema migrations

UI copy is Vietnamese, sentence case. Money `{0:N0} ₫`, dates `dd/MM/yyyy`.

## Build & run

```bash
dotnet build HienXanh.sln
dotnet run --project POS.Web          # dev: http://localhost:5088, binds 0.0.0.0

node --check POS.Web/wwwroot/app.js   # JS syntax gate
```

Tests live under `tests/` (`dotnet test HienXanh.sln`).

Ports:
- `5088` — dev instance from `dotnet run --project POS.Web` (Debug build, repo DB).
- `5080` — staging instance for testing, run from the published copy in
  `staging/app` (gitignored) with its own DB copy in `staging/app/data`; keep it
  alive while developing — rebuild/publish to `staging/app` and restart only
  when promoting a staging build.
- `5090` — Download Hub (`E:\Development\DownloadHub`).

## Dev environment

- Requires the .NET 9 SDK; `POS.Web` also runs on newer runtimes via
  `<RollForward>Major</RollForward>`.
- Config: `POS.Web` reads `appsettings.json` plus an optional
  `appsettings.Local.json` (gitignored, absence is fine).
- DB: `data/hienxanh.db` (gitignored with `*.db-wal` / `*.db-shm`), found by
  walking up from the output directory. DbUp migrations run on startup and
  startup failure aborts the server.
- `**/bin/` and `**/obj/` are gitignored.

## Conventions

- API routes live in `POS.Web/ApiEndpoints.cs`; shared services in
  `POS.Web/Services/`; repository singletons registered in `POS.Web/Program.cs`.
- Repositories implement `POS.Core.Contracts.*` in `POS.Data/Repositories/`.
- SQLite errors are mapped in the error middleware in `POS.Web/Program.cs`
  (19/787/1811 → 409 with Vietnamese message).
- Web UI: vanilla JS/CSS in `POS.Web/wwwroot/`; colour/spacing tokens are CSS
  variables in `styles.css`; dynamic `innerHTML` is escaped with `esc()`;
  the service worker caches the app shell but bypasses `/api/`.
- Migrations: new files in `POS.Data/Migrations` named strictly
  `V<number>__description.sql` (parsed by `DatabaseMigrationRunner`).

## File-size rule
- Every hand-written `.cs`, `.cshtml`, `.js`, `.css`, `.sql` file must stay at or below 500 physical lines.
- Run `node scripts/check-file-lines.mjs` before committing. Legacy oversized files are tracked in `scripts/legacy-large-files.json`; never raise a baseline, and prune entries as files shrink or are removed.

## Docs

- `docs/README.md` — documentation index.
- `.report/` — dated audits/change reports, `DD-MM-YY-report_NN.md`.

## Pitfalls

- Migrations are read from the output dir (`bin/.../Migrations`), so after
  adding `V<next>__...sql` you must rebuild or the runner throws "No database
  migrations found".
- Never edit an already-applied migration to change schema; deployed DBs
  record the old script. Add a new numbered script instead.
- Startup uses the state of `data/hienxanh.db` — a stale local DB with an
  incompatible schema fails migration. Delete the file to start fresh.
- `POS.Core` and `POS.Data` must stay UI-free (no ASP.NET/Avalonia types).

## Global styling rule
- **Never use colored left/right side-border accent strips** on cards, rows, tiles, toasts, or panels (e.g. `border-left: 4px solid var(--success)`, `border-left-color`, `border-left-width`). Status must be shown with badges, chips, icons, or dots instead. This is enforced by an architecture test that scans all CSS under `POS.Web/wwwroot/css/`.
