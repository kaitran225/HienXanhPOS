-- Product cost is now derived from the linked recipe (cost_price) with optional cost_override.
-- Drop the legacy unlinked manual column to avoid a second source of truth.
ALTER TABLE menu_items DROP COLUMN capital_price;
