-- Dedicated ingredient groups managed from /inventory/categories.
CREATE TABLE IF NOT EXISTS ingredient_categories (
    id   INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL UNIQUE COLLATE NOCASE
);

-- Keep any existing free-text ingredient categories.
INSERT OR IGNORE INTO ingredient_categories (name)
SELECT DISTINCT TRIM(category)
FROM ingredients
WHERE category IS NOT NULL AND TRIM(category) <> '';

-- Default groups for the Nhóm nguyên liệu dropdown.
INSERT OR IGNORE INTO ingredient_categories (name) VALUES
('Cà phê'),
('Trà'),
('Sữa'),
('Bao bì'),
('Gia vị'),
('Đá'),
('Nước giải khát'),
('Khác');
