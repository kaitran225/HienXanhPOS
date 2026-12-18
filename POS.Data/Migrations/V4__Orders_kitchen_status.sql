-- Orders gain kitchen/customer columns (restored so fresh databases migrate cleanly).

ALTER TABLE orders ADD COLUMN kitchen_status TEXT DEFAULT 'pending';
