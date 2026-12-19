# Full browser audit — 20/12/2026

Tooling: headless Chrome via Playwright + axe-core (WCAG 2 A/AA) against the live app on `http://127.0.0.1:5080`.

Scope:
- 20 pages: `/`, `/pos`, `/orders`, `/barista`, `/menu/products`, `/menu/products?tab=entry`, `/inventory`, `/inventory?tab=imports`, `/recipes`, `/finance`, `/saleslog`, `/reports`, `/customers`, `/shift`, `/music`, `/music?tab=import`, `/admin?tab=query|erd|data`, `/settings`.
- 33 runs: desktop `1440×900` light, mobile `390×844` light, plus dark theme for home/POS/inventory.
- Interactive checks: POS product click → customizer modal; inventory edit modal; mobile ERD.
- Evidence: 36 screenshots in this folder + `audit.json` (raw metrics, axe results, console/network logs).

## Final result

| Check | Result |
|---|---|
| HTTP status | 33/33 = 200 |
| Console errors | 0 |
| Page errors | 0 |
| Failed requests | 0 |
| Horizontal overflow (desktop + 390px mobile) | 0 |
| Broken images | 0 |
| Duplicate IDs | 0 |
| Unlabeled form fields | 0 |
| Unnamed buttons | 0 |
| axe-core (wcag2a / wcag2aa) | 0 violations |
| POS interactive | 15 cards rendered, customizer modal opens |
| Inventory interactive | edit modal opens |
| Tests / file-size gate | 7 + 9 + 48 pass, 259 files ≤ 500 lines |

## Issues found and fixed during the audit

1. **External Google Fonts blocked by CSP (33 runs)** — `fonts.googleapis.com` was rejected by `style-src 'self'`, so Plus Jakarta Sans / JetBrains Mono never loaded.
   - Self-hosted 34 woff2 files (435 KB) under `wwwroot/fonts/` and added local `css/fonts.css`; removed external font links. CSP stays strict and console is clean.
2. **`aria-required-parent` — 47 nodes across 14 pages** — page tabs used `role="tab"` without a `tablist`/tabpanel relationship.
   - Converted `_PageTabs` to navigation links using `aria-current="page"`; removed `role="tab"`/`aria-selected`.
3. **Color contrast — 99 nodes on POS** — `.product-card.out-of-stock` used `opacity: .55`, lowering card text contrast.
   - Removed card opacity; only the thumbnail is dimmed; text uses accessible muted color and the “Hết hàng” label is highlighted.
4. **`scrollable-region-focusable` — admin ERD + schema table** — overflow containers were not keyboard reachable.
   - Added `tabindex="0"`, `role="region"`, and `aria-label` to `.schema-table-wrap` and `#admin-erd`.
5. **Duplicate ID `storage-options`** — datalist was rendered inside every ingredient edit modal.
   - Moved one shared datalist outside the loop.
6. **Report date format** — report headings displayed ISO `2026-12-20` instead of `dd/MM/yyyy`.
   - Added `VnDate()` formatter for KPI label and hourly chart heading.
7. **Mobile page tabs wrapping** — “Nhập thực đơn” wrapped to two lines on 390px.
   - Nowrap, horizontally scrollable segmented tabs on ≤600px.
8. **POS regression caught during audit** — a skeleton cleanup line referenced an undefined `$` helper (`ReferenceError`), leaving 8 skeleton cards and breaking product rendering.
   - Fixed to use the existing `grid` reference; verified 15 product cards + customizer modal open.

## Follow-up: mobile card/text alignment repair

User reported misaligned POS cards and wrapped category chips on phone. Root cause was malformed CSS left from the earlier split-CSS refactor:

- `components.css` began with orphan declarations + `}` that swallowed the `.category-chips` rule, so chips fell back to block layout and wrapped onto a second row.
- An unclosed `@media (max-width: 420px)` at the end of `components.css` swallowed the touch-target rules.
- An old mobile override `.product-card { padding: 0 }` stripped card padding on phones, making images and text inconsistent with desktop.
- `layout.css`, `finance.css`, `orders.css`, and `pos.css` also contained unclosed/orphan brace fragments.

Fixes: restored the `.search-box .input` closing block, removed orphan fragments, closed all media queries, removed the zero-padding mobile override, made category chips a single-row flex strip sized to fit 390px, and centered price/stock alignment in `.product-meta`. All CSS files now pass a brace-balance check; Playwright re-audit still reports 0 console/page/network errors and 0 axe violations.

## Visual review notes

- Light and dark themes use the reference palette and self-hosted typography consistently; dark surfaces (`#0E110F` / `#141816`) render correctly on home, POS, inventory.
- POS customizer modal and inventory edit modal render cleanly with blurred backdrop, 24px radii, focused controls, readable buttons.
- Mobile home, POS, barista, inventory, reports, menu list, and admin ERD fit 390px with the floating bottom nav and no horizontal scroll.
- Data-dependent empty states (Customers = 0 rows, Shift = no current shift, Music playlist empty) are expected for the current local database.
- Native `<input type="date">` values follow the browser locale (Chrome en-US shows `MM/DD/YYYY`) while all app-rendered dates use `dd/MM/YYYY`.

## Screenshot index

- Desktop light: `*-desktop-light.png` (20 pages) + `pos-after-click-desktop.png` + `inventory-edit-modal-desktop.png`
- Desktop dark: `home-desktop-dark.png`, `pos-desktop-dark.png`, `inventory-desktop-dark.png`
- Mobile light: `*-mobile-light.png` (10 pages) + `admin-erd-mobile.png`
- Raw data: `audit.json`
