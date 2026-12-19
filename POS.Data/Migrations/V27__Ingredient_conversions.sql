-- Per-ingredient unit conversions so recipe costs can convert between purchase and usage units.
CREATE TABLE IF NOT EXISTS ingredient_conversions (
    id            INTEGER PRIMARY KEY AUTOINCREMENT,
    ingredient_id INTEGER NOT NULL REFERENCES ingredients(id) ON DELETE CASCADE,
    from_unit     TEXT NOT NULL,
    to_unit       TEXT NOT NULL,
    factor        REAL NOT NULL CHECK (factor > 0),
    UNIQUE (ingredient_id, from_unit, to_unit)
);
CREATE INDEX IF NOT EXISTS ix_ingredient_conversions_ingredient ON ingredient_conversions(ingredient_id);

-- Seed common package conversions (editable in Nguyên liệu → Quy đổi).
INSERT OR IGNORE INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor)
SELECT id, 'gói', 'g', 500 FROM ingredients WHERE name = 'Bột cà phê';
INSERT OR IGNORE INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor)
SELECT id, 'gói', 'g', 500 FROM ingredients WHERE name = 'Bột cacao';
INSERT OR IGNORE INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor)
SELECT id, 'gói', 'g', 100 FROM ingredients WHERE name = 'Bột matcha';
INSERT OR IGNORE INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor)
SELECT id, 'lon', 'ml', 380 FROM ingredients WHERE name = 'Sữa đặc';
INSERT OR IGNORE INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor)
SELECT id, 'hộp', 'ml', 1000 FROM ingredients WHERE name = 'Kem béo';
INSERT OR IGNORE INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor)
SELECT id, 'hộp', 'gói', 25 FROM ingredients WHERE name = 'Trà Lipton';
INSERT OR IGNORE INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor)
SELECT id, 'quả', 'g', 80 FROM ingredients WHERE name = 'Chanh tươi';
INSERT OR IGNORE INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor)
SELECT id, 'gói', 'g', 500 FROM ingredients WHERE name = 'Muối hồng';
INSERT OR IGNORE INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor)
SELECT id, 'chai', 'ml', 500 FROM ingredients WHERE name = 'Nước dừa';
INSERT OR IGNORE INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor)
SELECT id, 'thìa', 'g', 12 FROM ingredients WHERE name = 'Đường';
INSERT OR IGNORE INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor)
SELECT id, 'ml', 'g', 0.85 FROM ingredients WHERE name = 'Đường';
