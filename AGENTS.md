# HienXanh POS — agent notes

Web-only POS for a café: ASP.NET Core Razor Pages + REST API, responsive web UI
and installable mobile PWA (vanilla JS/CSS, no build step), SQLite with DbUp
migrations. .NET 9.

Projects: `POS.Web` (Razor Pages, API, `wwwroot/`), `POS.Application` (handlers,
features), `POS.Core` (models, contracts, UI-free), `POS.Data` (repositories,
migrations), `tests/` (unit, integration, architecture).

UI copy is Vietnamese, sentence case. Money `{0:N0} ₫`, dates `dd/MM/yyyy`.

## Build, run, publish

```bash
dotnet build HienXanh.sln
dotnet test HienXanh.sln
node scripts/check-file-lines.mjs          # required before committing
dotnet run --project POS.Web               # dev on 0.0.0.0:5088
dotnet publish POS.Web/POS.Web.csproj -c Release -o staging/app   # live on :5080
```

Reload the live instance after publishing: stop the `POS.Web.exe` on `:5080`,
then start `staging/app/POS.Web.exe --urls http://0.0.0.0:5080` from `staging/app`.
Port `5090` is Download Hub (`E:\Development\DownloadHub`).

## Code map

- Pages: `POS.Web/Pages/**` (`@page "/route"`), logic in `*.cshtml.cs` models;
  shared layout `Pages/Shared/_Layout.cshtml`.
- API controllers: `POS.Web/Controllers/Api/`; handlers in
  `POS.Application/Features/**`; repositories implement `POS.Core.Contracts.*`
  in `POS.Data/Repositories/`; singletons registered in `POS.Web/Program.cs`.
- UI: `POS.Web/wwwroot/css/` (tokens in `tokens.css`, page sheets in
  `css/pages/`), `wwwroot/js/pages/**` + `core/api.js` + `shell.js`.
  Dynamic `innerHTML` must be escaped with `esc()`.
- Uses SQLite error mapping in `POS.Web/Program.cs` middleware (19/787/1811 →
  409 with Vietnamese message).

## Rules

- Every hand-written `.cs`, `.cshtml`, `.js`, `.css`, `.sql` file <= 500 physical
  lines. `scripts/legacy-large-files.json` must stay empty; never raise a baseline.
- Never use coloured left/right side-border accent strips on cards, rows, tiles,
  toasts or panels (`border-left`/`border-right` accent CSS); use badges, chips,
  icons or dots. Architecture test scans `POS.Web/wwwroot/css/`.
- Migrations: new files `POS.Data/Migrations/V<number>__description.sql`; never
  edit an applied migration. Rebuild after adding one (runner reads the output
  dir) or startup fails with "No database migrations found".
- `POS.Core` and `POS.Data` stay UI-free (no ASP.NET types).
- DB `data/hienxanh.db` is gitignored; a stale incompatible DB fails startup —
  delete it to restart fresh.
- Large binaries stay out of git: `POS.Web/wwwroot/studio/assets/`,
  `shared/image/*.png`, `wwwroot/music/*.mp3`; `wwwroot/studio` code/data is tracked.

## Docs

- `docs/README.md` — documentation index; `docs/architecture/` — ADRs;
  `docs/security/` — deployment profiles and auth/cookie rules.
