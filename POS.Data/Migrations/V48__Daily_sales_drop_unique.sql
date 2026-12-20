-- Allow editing/adding multiple manual sales log rows for the same date and item.
CREATE TABLE daily_sales_new (
    id         INTEGER PRIMARY KEY AUTOINCREMENT,
    sale_date  TEXT NOT NULL,
    item_name  TEXT NOT NULL,
    quantity   INTEGER NOT NULL DEFAULT 0,
    unit_price REAL NOT NULL DEFAULT 0,
    note       TEXT,
    created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    report_mode TEXT NOT NULL DEFAULT 'auto'
);
INSERT INTO daily_sales_new (id, sale_date, item_name, quantity, unit_price, note, created_at, report_mode)
SELECT id, sale_date, item_name, quantity, unit_price, note, created_at, COALESCE(report_mode, 'auto') FROM daily_sales;
DROP TABLE daily_sales;
ALTER TABLE daily_sales_new RENAME TO daily_sales;
CREATE INDEX IF NOT EXISTS ix_daily_sales_date ON daily_sales(sale_date);
