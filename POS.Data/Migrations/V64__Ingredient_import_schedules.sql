-- Daily recurring ingredient import templates ("Đúng như lần trước").
CREATE TABLE IF NOT EXISTS ingredient_import_schedules (
    id              INTEGER PRIMARY KEY AUTOINCREMENT,
    ingredient_id   INTEGER NOT NULL UNIQUE REFERENCES ingredients(id) ON DELETE CASCADE,
    quantity        REAL NOT NULL DEFAULT 0,
    unit            TEXT NOT NULL DEFAULT '',
    unit_price      REAL NOT NULL DEFAULT 0,
    total_price     REAL NOT NULL DEFAULT 0,
    supplier        TEXT,
    note            TEXT,
    post_to_finance INTEGER NOT NULL DEFAULT 1,
    active          INTEGER NOT NULL DEFAULT 1,
    last_run_date   TEXT,
    updated_at      TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);
