-- Restore recipe-unit conversion (recipe uses "cái") alongside package weight.
INSERT OR IGNORE INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor)
SELECT id, 'gói', 'cái', 100 FROM ingredients WHERE name = 'Đường que';
