-- Shelf life after opening (days) on ingredient config and on each import batch.
ALTER TABLE ingredients ADD COLUMN opened_shelf_life_days REAL NOT NULL DEFAULT 0;
ALTER TABLE ingredient_tracking ADD COLUMN opened_shelf_life_days REAL NOT NULL DEFAULT 0;
