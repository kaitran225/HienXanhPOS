-- Persistent configuration for facility operation, labor and supplies costs.
CREATE TABLE IF NOT EXISTS cost_settings (
    id INTEGER PRIMARY KEY CHECK (id = 1),
    days_per_month REAL NOT NULL,
    cups_per_day REAL NOT NULL,
    daily_labor REAL NOT NULL,
    supplies_json TEXT NOT NULL,
    operating_json TEXT NOT NULL,
    updated_at TEXT NOT NULL
);
