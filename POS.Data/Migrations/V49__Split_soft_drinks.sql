-- Replace generic "Nước ngọt các loại" with Coca, Pepsi and Sting.
UPDATE menu_items SET name = 'Coca', sell_price = 15000 WHERE name = 'Nước ngọt các loại';
UPDATE ingredients SET name = 'Coca', unit = 'lon' WHERE name = 'Nước ngọt';
INSERT INTO ingredients (name, unit, note, min_stock)
SELECT 'Pepsi', 'lon', NULL, 0 WHERE NOT EXISTS (SELECT 1 FROM ingredients WHERE name = 'Pepsi');
INSERT INTO ingredients (name, unit, note, min_stock)
SELECT 'Sting', 'lon', NULL, 0 WHERE NOT EXISTS (SELECT 1 FROM ingredients WHERE name = 'Sting');

UPDATE notebook_recipes SET title = 'Coca', ingredients = 'Coca 1lon, Đá viên 200g'
WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Coca');

INSERT INTO menu_items (name, sell_price, quantity, category_id, reorder_level, is_featured, is_available)
SELECT 'Pepsi', 15000, 0, COALESCE((SELECT id FROM categories WHERE name = 'thức uống khác' LIMIT 1), 4), 0, 0, 1
WHERE NOT EXISTS (SELECT 1 FROM menu_items WHERE name = 'Pepsi');
INSERT INTO menu_items (name, sell_price, quantity, category_id, reorder_level, is_featured, is_available)
SELECT 'Sting', 15000, 0, COALESCE((SELECT id FROM categories WHERE name = 'thức uống khác' LIMIT 1), 4), 0, 0, 1
WHERE NOT EXISTS (SELECT 1 FROM menu_items WHERE name = 'Sting');

INSERT INTO notebook_recipes (title, menu_item_id, ingredients, steps, note)
SELECT 'Pepsi', m.id, 'Pepsi 1lon, Đá viên 200g', '', NULL FROM menu_items m
WHERE m.name = 'Pepsi' AND NOT EXISTS (SELECT 1 FROM notebook_recipes r WHERE r.menu_item_id = m.id);
INSERT INTO notebook_recipes (title, menu_item_id, ingredients, steps, note)
SELECT 'Sting', m.id, 'Sting 1lon, Đá viên 200g', '', NULL FROM menu_items m
WHERE m.name = 'Sting' AND NOT EXISTS (SELECT 1 FROM notebook_recipes r WHERE r.menu_item_id = m.id);

DELETE FROM recipe_ingredients WHERE recipe_id IN (
  SELECT r.id FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id WHERE m.name IN ('Pepsi', 'Sting'));

INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 1, 'lon'
FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Pepsi'
WHERE m.name = 'Pepsi';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 200, 'g'
FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên'
WHERE m.name = 'Pepsi';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 1, 'lon'
FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Sting'
WHERE m.name = 'Sting';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 200, 'g'
FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên'
WHERE m.name = 'Sting';

UPDATE daily_sales SET item_name = 'Coca' WHERE item_name = 'Nước ngọt các loại';
