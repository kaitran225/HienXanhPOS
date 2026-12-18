# HienXanh POS — docs

| Document | What it covers |
| --- | --- |
| [`design-system.md`](design-system.md) | Tokens, buttons, shared components, and how to add to the system |
| [`../.rules/design.md`](../.rules/design.md) | The design rules a screen must satisfy before it is "done" |
| [`../.report/18-12-26-report_01.md`](../.report/18-12-26-report_01.md) | Design-rule compliance pass: hex/token cleanup, shared button classes, verification |
| [`../.report/18-12-26-report_02.md`](../.report/18-12-26-report_02.md) | Full app audit: security, data integrity, desktop/web correctness, P0–P2 findings |

New to the UI code? Read `design-system.md` first, then `.rules/design.md`, then
the relevant report.

Project conventions:

- Reports are dated and live in `.report/` (`DD-MM-YY-report_NN.md`).
- Rules that must hold for every screen live in `.rules/`.
- Reference documentation lives here, in `docs/`.
