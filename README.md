# Hiên Xanh Coffee POS
Point-of-sale for a café as a responsive website and installable mobile PWA,
backed by SQLite with DbUp migrations. ASP.NET Core on .NET 9.
## Build and run
```bash
dotnet build HienXanh.sln
dotnet run --project POS.Web           # website + PWA at http://localhost:5080
```
`POS.Web` binds `0.0.0.0:5080` by default, so a phone or tablet on the same
network can open `http://<PC-IP>:5080` and "Add to Home Screen" / install it as a
PWA. If port 5080 is taken, pass `--urls http://0.0.0.0:<port>`.
The app resolves its database from `data/hienxanh.db` (walking up from the output
directory) and applies any pending migrations on startup.
To point the web server at an absolute database path or a separate database,
create `POS.Web/appsettings.Local.json` (gitignored):
```json
{ "Database": { "Path": "D:/hienxanh/data/hienxanh.db" } }
```
## Layout
| Project | Responsibility |
| --- | --- |
| `POS.Web` | ASP.NET Core API + responsive web/mobile PWA (`wwwroot/`) |
| `POS.Core` | models and repository contracts (UI-free) |
| `POS.Data` | SQLite repositories and schema migrations |
Inside `POS.Web`:
- `Program.cs` — DI, shared SQLite bootstrap + migrations, static files, SPA fallback
- `ApiEndpoints.cs` — REST API for POS, menu, tables, orders, customers, shifts,
  inventory, reports and audit
- `Services/ReceiptBuilder.cs` — receipt data/text shared by checkout and reprint
- `wwwroot/` — dependency-free SPA: `index.html`, `styles.css`, `app.js`,
  `manifest.webmanifest`, `sw.js`, `icons/`
## Web & mobile features
- **Sell (`Bán hàng`)**: category filter/search, item customisation (ice, sugar,
  size, note), cart, dine-in/takeaway/delivery, table, customer lookup/creation,
  coupons, loyalty point redemption, split-ready payment methods, receipt print.
- **Tables (`Bàn`)**: status map, open table into the POS screen, add/seed/delete.
- **Orders (`Đơn hàng`)**: search history, line/option detail, kitchen status,
  receipt reprint, partial refunds with audit log.
- **Menu / Inventory**: product, category and discount management; stock
  adjustments, low-stock warnings and stock value.
- **Reports**: revenue, order count, average ticket, hourly chart, top sellers,
  today / 7 days / 30 days / custom range.
- **Customers & Shifts**: customer CRUD with points, clock-in/out with cash totals.
- **Mobile PWA**: responsive bottom navigation, off-canvas cart, touch targets,
  safe-area padding, installable manifest, offline app-shell service worker,
  dark/light themes.
## Documentation
- [`docs/README.md`](docs/README.md) — documentation index
- [`.report/`](.report/) — dated audits and change reports
## Conventions
- Colour and shape tokens live in `POS.Web/wwwroot/styles.css` (`--bg`,
  `--surface`, `--primary`, …); screens use semantic CSS variables.
- UI copy is Vietnamese, sentence case, with `{0:N0} ₫` for money and
  `dd/MM/yyyy` for dates.
- `wwwroot` is vanilla JS/CSS with no build step; `node --check
  POS.Web/wwwroot/app.js` is the JS syntax gate.
