-- Product cost derives from the linked recipe; cache derived cost and keep an optional manual override.
ALTER TABLE menu_items ADD COLUMN cost_price REAL;
ALTER TABLE menu_items ADD COLUMN cost_override REAL;
