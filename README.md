# Hiên Xanh Coffee POS

Web-only point-of-sale for a café: ASP.NET Core Razor Pages + REST API, responsive
web UI and installable mobile PWA (vanilla JS/CSS, no build step), SQLite with
DbUp migrations. .NET 9.

## Build and run

```bash
dotnet build HienXanh.sln
dotnet run --project POS.Web          # dev: http://localhost:5088, binds 0.0.0.0

node scripts/check-file-lines.mjs     # file-size gate (<= 500 lines)
dotnet test HienXanh.sln              # unit, integration, architecture tests
```

The database is `data/hienxanh.db` (gitignored), resolved by walking up from the
output directory; pending migrations run on startup.

Ports:
- `5088` — dev server (`dotnet run --project POS.Web`).
- `5080` — live instance, run from the published copy in `staging/app` (gitignored,
  DB in `staging/app/data`). After code changes:
  `dotnet publish POS.Web/POS.Web.csproj -c Release -o staging/app`, then restart
  `POS.Web.exe`.
- `5090` — Download Hub (`E:\Development\DownloadHub`).

## Layout

| Project | Responsibility |
| --- | --- |
| `POS.Web` | Razor Pages, API controllers, hosting, PWA (`wwwroot/`) |
| `POS.Application` | Use-case handlers, features, security rules |
| `POS.Core` | Models and repository contracts (UI-free) |
| `POS.Data` | SQLite repositories and schema migrations |

Inside `POS.Web`: `Pages/` (Razor screens), `Controllers/Api/`, `Services/`,
`Infrastructure/` (middleware), `wwwroot/` (`css/`, `js/`, `images/`, `studio/`,
`manifest.webmanifest`, `sw.js`).

## Features

- **Bán hàng**: category filter, customisation, cart, dine-in/takeaway/delivery,
  tables, customers, coupons, loyalty, split payments, receipt print.
- **Đơn hàng**: history, kitchen status, receipt reprint, refunds/edit, audit.
- **Thực đơn, kho, công thức, thu chi, báo cáo, ca làm, khách hàng**: full CRUD
  and reporting over SQLite.
- **Nhạc**: in-app player, equalizer, tag filters, YouTube→MP3 (ffmpeg/yt-dlp).
- **Poster Studio** (`/studio`): standalone canvas poster/banner editor with 4K
  PNG export, linked from the home bento tile.
- **PWA**: bottom navigation, dark/light themes, offline app shell.

## Docs

- [`docs/README.md`](docs/README.md) — documentation index (architecture ADRs,
  security/deployment notes).
- [`AGENTS.md`](AGENTS.md) — conventions and pitfalls for contributors/agents.

## Conventions

- UI copy is Vietnamese, sentence case; money `{0:N0} ₫`, dates `dd/MM/yyyy`.
- Colour/spacing tokens are CSS variables in `wwwroot/css/tokens.css`.
- Dynamic `innerHTML` is escaped with `esc()`; the service worker bypasses `/api/`.
- Every hand-written `.cs`, `.cshtml`, `.js`, `.css`, `.sql` file stays <= 500 lines.
- Never use coloured left/right side-border accent strips in CSS; use badges,
  chips, icons or dots.
