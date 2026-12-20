-- Batch-level remaining stock and low-stock thresholds.
ALTER TABLE ingredients ADD COLUMN min_stock REAL NOT NULL DEFAULT 0;
ALTER TABLE ingredient_tracking ADD COLUMN remaining_qty REAL;

UPDATE ingredient_tracking SET remaining_qty = quantity WHERE remaining_qty IS NULL;
