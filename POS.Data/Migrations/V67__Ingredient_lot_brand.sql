-- Per-lot brand/type so the same ingredient can track different products (e.g. TH true milk vs Vinamilk).
ALTER TABLE ingredient_tracking ADD COLUMN brand TEXT;
ALTER TABLE ingredient_import_schedules ADD COLUMN brand TEXT;

UPDATE ingredient_tracking
SET brand = (SELECT i.brand FROM ingredients i WHERE i.id = ingredient_tracking.ingredient_id)
WHERE brand IS NULL AND ingredient_id IS NOT NULL;
