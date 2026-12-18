-- Link ingredient management with recipes:
-- master ingredient catalog + recipe_ingredients junction + tracking FK.

CREATE TABLE IF NOT EXISTS ingredients (
    id   INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL UNIQUE COLLATE NOCASE,
    unit TEXT NOT NULL DEFAULT '',
    note TEXT
);

ALTER TABLE ingredient_tracking ADD COLUMN ingredient_id INTEGER REFERENCES ingredients(id);

INSERT OR IGNORE INTO ingredients (name, unit)
SELECT item_name, MAX(unit) FROM ingredient_tracking GROUP BY item_name;

INSERT OR IGNORE INTO ingredients (name, unit) VALUES
('Bột cà phê', 'g'),
('Nước sôi', 'ml'),
('Nước cam', 'ml'),
('Nước suối', 'chai'),
('Nước ngọt', 'lon');

UPDATE ingredient_tracking
SET ingredient_id = (
    SELECT i.id FROM ingredients i WHERE lower(i.name) = lower(trim(ingredient_tracking.item_name))
)
WHERE ingredient_id IS NULL;

UPDATE ingredient_tracking
SET item_name = (SELECT i.name FROM ingredients i WHERE i.id = ingredient_tracking.ingredient_id)
WHERE ingredient_id IS NOT NULL;

CREATE TABLE IF NOT EXISTS recipe_ingredients (
    id            INTEGER PRIMARY KEY AUTOINCREMENT,
    recipe_id     INTEGER NOT NULL REFERENCES notebook_recipes(id) ON DELETE CASCADE,
    ingredient_id INTEGER NOT NULL REFERENCES ingredients(id),
    quantity      REAL NOT NULL DEFAULT 0,
    unit          TEXT NOT NULL DEFAULT '',
    note          TEXT
);
CREATE INDEX IF NOT EXISTS ix_recipe_ingredients_recipe ON recipe_ingredients(recipe_id);
CREATE INDEX IF NOT EXISTS ix_recipe_ingredients_ingredient ON recipe_ingredients(ingredient_id);

CREATE TEMP TABLE _seed_ri (
    recipe_title TEXT,
    ingredient_name TEXT,
    quantity REAL,
    unit TEXT,
    note TEXT
);

INSERT INTO _seed_ri (recipe_title, ingredient_name, quantity, unit, note) VALUES
('Cà phê đen (nóng / đá)', 'Bột cà phê', 15, 'g', NULL),
('Cà phê đen (nóng / đá)', 'Nước sôi', 60, 'ml', '92-95°C; nóng dùng 100-120ml'),
('Cà phê đen (nóng / đá)', 'Đá viên', 200, 'g', 'Nếu uống đá'),

('Cà phê sữa (nóng / đá)', 'Bột cà phê', 15, 'g', NULL),
('Cà phê sữa (nóng / đá)', 'Nước sôi', 60, 'ml', '92-95°C'),
('Cà phê sữa (nóng / đá)', 'Sữa đặc', 15, 'ml', NULL),
('Cà phê sữa (nóng / đá)', 'Đá viên', 200, 'g', NULL),

('Bạc xỉu', 'Bột cà phê', 15, 'g', NULL),
('Bạc xỉu', 'Nước sôi', 60, 'ml', '92-95°C'),
('Bạc xỉu', 'Sữa đặc', 15, 'ml', NULL),
('Bạc xỉu', 'Sữa tươi', 30, 'ml', NULL),
('Bạc xỉu', 'Đá viên', 200, 'g', NULL),

('Cà phê muối', 'Bột cà phê', 15, 'g', NULL),
('Cà phê muối', 'Nước sôi', 60, 'ml', '92-95°C'),
('Cà phê muối', 'Sữa đặc', 15, 'ml', NULL),
('Cà phê muối', 'Đá viên', 200, 'g', NULL),
('Cà phê muối', 'Kem béo', 40, 'ml', NULL),
('Cà phê muối', 'Muối hồng', 1, 'g', NULL),

('Cà phê sữa tươi', 'Bột cà phê', 15, 'g', NULL),
('Cà phê sữa tươi', 'Nước sôi', 60, 'ml', '92-95°C'),
('Cà phê sữa tươi', 'Sữa tươi', 100, 'ml', NULL),
('Cà phê sữa tươi', 'Sữa đặc', 15, 'ml', NULL),
('Cà phê sữa tươi', 'Đá viên', 200, 'g', NULL),

('Cacao sữa đá', 'Bột cacao', 8, 'g', NULL),
('Cacao sữa đá', 'Nước sôi', 50, 'ml', '85-90°C'),
('Cacao sữa đá', 'Sữa đặc', 15, 'ml', NULL),
('Cacao sữa đá', 'Sữa tươi', 80, 'ml', NULL),
('Cacao sữa đá', 'Đá viên', 200, 'g', NULL),

('Cacao latte', 'Bột cacao', 5, 'g', NULL),
('Cacao latte', 'Nước sôi', 50, 'ml', '85-90°C'),
('Cacao latte', 'Sữa đặc', 20, 'ml', NULL),
('Cacao latte', 'Sữa tươi', 80, 'ml', NULL),
('Cacao latte', 'Đá viên', 200, 'g', NULL),

('Matcha latte', 'Bột matcha', 2.5, 'g', NULL),
('Matcha latte', 'Nước sôi', 30, 'ml', '75-80°C'),
('Matcha latte', 'Sữa đặc', 20, 'ml', NULL),
('Matcha latte', 'Sữa tươi', 80, 'ml', NULL),
('Matcha latte', 'Đá viên', 200, 'g', NULL),

('Matcha nước dừa', 'Bột matcha', 3.5, 'g', NULL),
('Matcha nước dừa', 'Nước sôi', 40, 'ml', '75-80°C'),
('Matcha nước dừa', 'Nước dừa', 150, 'ml', NULL),
('Matcha nước dừa', 'Đường', 20, 'ml', NULL),
('Matcha nước dừa', 'Đá viên', 200, 'g', NULL),

('Nước cam', 'Nước cam', 150, 'ml', NULL),
('Nước cam', 'Đường', 20, 'ml', NULL),
('Nước cam', 'Đá viên', 200, 'g', NULL),

('Soda chanh', 'Soda', 1, 'chai', NULL),
('Soda chanh', 'Chanh tươi', 1, 'quả', NULL),
('Soda chanh', 'Đường', 4, 'thìa', NULL),
('Soda chanh', 'Đá viên', 200, 'g', NULL),

('Nước suối', 'Nước suối', 1, 'chai', NULL),
('Nước suối', 'Đá viên', 0, 'g', 'Tuỳ chọn'),

('Lipton chanh', 'Trà Lipton', 1, 'gói', NULL),
('Lipton chanh', 'Nước sôi', 150, 'ml', NULL),
('Lipton chanh', 'Chanh tươi', 0.5, 'quả', NULL),
('Lipton chanh', 'Đường', 20, 'ml', NULL),
('Lipton chanh', 'Đá viên', 200, 'g', NULL),

('Nước dừa', 'Nước dừa', 150, 'ml', NULL),
('Nước dừa', 'Đá viên', 200, 'g', NULL),

('Nước ngọt các loại', 'Nước ngọt', 1, 'lon', NULL),
('Nước ngọt các loại', 'Đá viên', 200, 'g', NULL);

INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit, note)
SELECT r.id, i.id, s.quantity, s.unit, s.note
FROM _seed_ri s
JOIN notebook_recipes r ON r.title = s.recipe_title
JOIN ingredients i ON lower(i.name) = lower(s.ingredient_name)
WHERE NOT EXISTS (
    SELECT 1 FROM recipe_ingredients ri
    WHERE ri.recipe_id = r.id AND ri.ingredient_id = i.id AND ri.unit = s.unit AND ri.quantity = s.quantity
);

DROP TABLE _seed_ri;
