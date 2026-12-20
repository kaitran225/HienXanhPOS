-- Port the cost template workbook (Bang ke tinh cost nguyen lieu, Thang 11.2026)
-- into the database: ingredient purchase prices + conversions, drink prices and recipes.

-- New ingredients from the template
INSERT INTO ingredients (name, unit, note, min_stock)
SELECT 'Nước sôi', 'chai', 'Nước đóng bình Victory 20 lít', 0
WHERE NOT EXISTS (SELECT 1 FROM ingredients WHERE name = 'Nước sôi');
INSERT INTO ingredients (name, unit, note, min_stock)
SELECT 'Đường que', 'gói', 'Đường que Biên Hòa 100 que', 0
WHERE NOT EXISTS (SELECT 1 FROM ingredients WHERE name = 'Đường que');
INSERT INTO ingredients (name, unit, note, min_stock)
SELECT 'Túi đựng', 'kg', 'Túi đựng 1 ngăn 1 kg = 150 cái', 0
WHERE NOT EXISTS (SELECT 1 FROM ingredients WHERE name = 'Túi đựng');

-- Align names and base units with the template
UPDATE ingredients SET name = 'Kem béo thực vật', unit = 'kg' WHERE name = 'Kem béo';
UPDATE ingredients SET unit = 'gói' WHERE name IN ('Bột cacao', 'Bột matcha', 'Bột cà phê', 'Muối hồng', 'Đường que');
UPDATE ingredients SET unit = 'kg' WHERE name IN ('Đá viên', 'Đường', 'Chanh tươi', 'Nước cam', 'Túi đựng');
UPDATE ingredients SET unit = 'hộp' WHERE name IN ('Sữa đặc', 'Nước dừa');
UPDATE ingredients SET unit = 'chai' WHERE name = 'Sữa tươi';
UPDATE ingredients SET unit = 'lon' WHERE name = 'Soda';
UPDATE ingredients SET unit = 'cái' WHERE name IN ('Ly nhựa', 'Ống hút');

-- Replace conversions for the template ingredients
DELETE FROM ingredient_conversions WHERE ingredient_id IN (
  SELECT id FROM ingredients WHERE name IN (
    'Bột cà phê', 'Bột cacao', 'Bột matcha', 'Chanh tươi', 'Kem béo thực vật',
    'Muối hồng', 'Nước dừa', 'Soda', 'Sữa tươi', 'Sữa đặc', 'Ống hút',
    'Nước cam', 'Nước sôi', 'Đường que', 'Túi đựng', 'Đường'));
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'gói', 'g', 500 FROM ingredients WHERE name = 'Bột cà phê';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'gói', 'g', 500 FROM ingredients WHERE name = 'Bột cacao';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'gói', 'g', 100 FROM ingredients WHERE name = 'Bột matcha';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'kg', 'quả', 15 FROM ingredients WHERE name = 'Chanh tươi';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'kg', 'ml', 1000 FROM ingredients WHERE name = 'Kem béo thực vật';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'gói', 'g', 100 FROM ingredients WHERE name = 'Muối hồng';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'hộp', 'ml', 1000 FROM ingredients WHERE name = 'Nước dừa';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'lon', 'ml', 320 FROM ingredients WHERE name = 'Soda';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'chai', 'ml', 857 FROM ingredients WHERE name = 'Sữa tươi';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'hộp', 'ml', 380 FROM ingredients WHERE name = 'Sữa đặc';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'gói', 'cái', 100 FROM ingredients WHERE name = 'Ống hút';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'kg', 'ml', 400 FROM ingredients WHERE name = 'Nước cam';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'chai', 'ml', 20000 FROM ingredients WHERE name = 'Nước sôi';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'gói', 'cái', 100 FROM ingredients WHERE name = 'Đường que';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'kg', 'cái', 150 FROM ingredients WHERE name = 'Túi đựng';

-- Latest purchase price rows from the template ingredient table
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Cà phê rang xay chế phin 1 Trung Nguyên', 'gói', 1, 1, 148400, 148400, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Bột cà phê';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Đường cát Biên Hòa', 'kg', 1, 1, 30000, 30000, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Đường';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Nước đóng bình Victory', 'chai', 1, 1, 33000, 33000, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Nước sôi';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Đá viên', 'kg', 1, 1, 5000, 5000, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Đá viên';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Sữa đặc Ngôi Sao Phương Nam', 'hộp', 1, 1, 21700, 21700, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Sữa đặc';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Sữa tươi không đường thanh trùng Long Thành', 'chai', 1, 1, 39000, 39000, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Sữa tươi';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Muối hồng himalaya', 'gói', 1, 1, 10000, 10000, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Muối hồng';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Kem béo thực vật Tân Nhất Hương', 'kg', 1, 1, 47000, 47000, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Kem béo thực vật';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Bột cacao Dans', 'gói', 1, 1, 142000, 142000, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Bột cacao';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Bột matcha UJI Culinary mùa hè thu', 'gói', 1, 1, 107000, 107000, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Bột matcha';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Nước dừa VicoFresh', 'hộp', 1, 1, 39000, 39000, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Nước dừa';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Cam tươi (1 kg ép 400 ml)', 'kg', 1, 1, 20000, 20000, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Nước cam';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Soda lon 320 ml', 'lon', 1, 1, 8000, 8000, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Soda';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Chanh tươi (1 kg 15 trái)', 'kg', 1, 1, 30000, 30000, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Chanh tươi';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Đường que Biên Hòa', 'gói', 1, 1, 37000, 37000, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Đường que';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Ly nhựa 500 ml', 'cái', 50, 50, 850, 42500, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Ly nhựa';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Ống hút nhựa d6', 'cái', 100, 100, 370, 37000, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Ống hút';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-20', 'Túi đựng 1 ngăn', 'kg', 1, 1, 61000, 61000, 'Pha chế', 'Bảng cost nguyên liệu mẫu', datetime('now') FROM ingredients WHERE name = 'Túi đựng';

-- Drinks: overwrite names and selling prices, add the missing template drinks
UPDATE menu_items SET name = 'Cà phê đen nóng', sell_price = 20000 WHERE id = 1;
UPDATE menu_items SET name = 'Cà phê sữa nóng', sell_price = 22000 WHERE id = 2;
UPDATE menu_items SET name = 'Cà phê kem muối', sell_price = 28000 WHERE id = 4;
UPDATE menu_items SET sell_price = 30000 WHERE id = 5;
UPDATE menu_items SET sell_price = 25000 WHERE id = 3;
UPDATE menu_items SET sell_price = 20000 WHERE id = 6;
UPDATE menu_items SET sell_price = 25000 WHERE id IN (7, 8);
UPDATE menu_items SET sell_price = 30000 WHERE id = 9;
UPDATE menu_items SET sell_price = 20000 WHERE id = 10;
UPDATE menu_items SET sell_price = 25000 WHERE id = 11;
INSERT INTO menu_items (name, sell_price, quantity, category_id, reorder_level, is_featured, is_available)
SELECT 'Cà phê đen đá', 20000, 0, 1, 0, 0, 1
WHERE NOT EXISTS (SELECT 1 FROM menu_items WHERE name = 'Cà phê đen đá');
INSERT INTO menu_items (name, sell_price, quantity, category_id, reorder_level, is_featured, is_available)
SELECT 'Cà phê sữa đá', 22000, 0, 1, 0, 0, 1
WHERE NOT EXISTS (SELECT 1 FROM menu_items WHERE name = 'Cà phê sữa đá');

-- Sync recipe titles with menu item names and add recipes for new drinks
UPDATE notebook_recipes SET title = (SELECT name FROM menu_items WHERE id = notebook_recipes.menu_item_id)
WHERE menu_item_id BETWEEN 1 AND 11;
INSERT INTO notebook_recipes (title, menu_item_id, ingredients, steps, note)
SELECT 'Cà phê đen đá', m.id, '', '', NULL FROM menu_items m
WHERE m.name = 'Cà phê đen đá' AND NOT EXISTS (SELECT 1 FROM notebook_recipes r WHERE r.menu_item_id = m.id);
INSERT INTO notebook_recipes (title, menu_item_id, ingredients, steps, note)
SELECT 'Cà phê sữa đá', m.id, '', '', NULL FROM menu_items m
WHERE m.name = 'Cà phê sữa đá' AND NOT EXISTS (SELECT 1 FROM notebook_recipes r WHERE r.menu_item_id = m.id);

-- Recipes from the template (ingredient, quantity, unit)
DELETE FROM recipe_ingredients WHERE recipe_id IN (
  SELECT r.id FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id
  WHERE m.name IN ('Cà phê đen nóng', 'Cà phê đen đá', 'Cà phê sữa nóng', 'Cà phê sữa đá', 'Cà phê sữa tươi', 'Bạc xỉu', 'Cà phê kem muối', 'Cacao sữa đá', 'Cacao latte', 'Matcha latte', 'Matcha nước dừa', 'Nước cam', 'Soda chanh'));
UPDATE notebook_recipes SET ingredients = 'Bột cà phê 15g, Nước sôi 60ml, Đường 10g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê đen nóng');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 15, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Bột cà phê'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê đen nóng');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 60, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Nước sôi'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê đen nóng');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 10, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Đường'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê đen nóng');
UPDATE notebook_recipes SET ingredients = 'Bột cà phê 15g, Nước sôi 60ml, Đường 10g, Đá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê đen đá');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 15, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Bột cà phê'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê đen đá');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 60, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Nước sôi'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê đen đá');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 10, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Đường'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê đen đá');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Đá viên'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê đen đá');
UPDATE notebook_recipes SET ingredients = 'Bột cà phê 15g, Nước sôi 60ml, Sữa đặc 15ml' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa nóng');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 15, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Bột cà phê'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa nóng');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 60, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Nước sôi'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa nóng');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 15, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Sữa đặc'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa nóng');
UPDATE notebook_recipes SET ingredients = 'Bột cà phê 15g, Nước sôi 60ml, Sữa đặc 15ml, Đá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa đá');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 15, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Bột cà phê'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa đá');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 60, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Nước sôi'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa đá');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 15, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Sữa đặc'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa đá');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Đá viên'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa đá');
UPDATE notebook_recipes SET ingredients = 'Bột cà phê 15g, Nước sôi 60ml, Sữa đặc 15ml, Sữa tươi 100ml, Đá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa tươi');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 15, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Bột cà phê'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa tươi');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 60, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Nước sôi'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa tươi');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 15, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Sữa đặc'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa tươi');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 100, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Sữa tươi'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa tươi');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Đá viên'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa tươi');
UPDATE notebook_recipes SET ingredients = 'Bột cà phê 15g, Nước sôi 60ml, Sữa đặc 15ml, Sữa tươi 15ml, Đá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Bạc xỉu');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 15, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Bột cà phê'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Bạc xỉu');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 60, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Nước sôi'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Bạc xỉu');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 15, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Sữa đặc'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Bạc xỉu');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 15, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Sữa tươi'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Bạc xỉu');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Đá viên'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Bạc xỉu');
UPDATE notebook_recipes SET ingredients = 'Bột cà phê 15g, Nước sôi 60ml, Sữa đặc 15ml, Đá viên 200g, Kem béo thực vật 40ml, Muối hồng 1g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê kem muối');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 15, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Bột cà phê'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê kem muối');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 60, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Nước sôi'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê kem muối');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 15, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Sữa đặc'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê kem muối');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Đá viên'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê kem muối');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 40, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Kem béo thực vật'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê kem muối');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 1, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Muối hồng'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê kem muối');
UPDATE notebook_recipes SET ingredients = 'Bột cacao 7g, Nước sôi 50ml, Sữa đặc 15ml, Sữa tươi 15ml, Đá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cacao sữa đá');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 7, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Bột cacao'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cacao sữa đá');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 50, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Nước sôi'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cacao sữa đá');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 15, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Sữa đặc'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cacao sữa đá');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 15, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Sữa tươi'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cacao sữa đá');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Đá viên'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cacao sữa đá');
UPDATE notebook_recipes SET ingredients = 'Bột cacao 5g, Nước sôi 50ml, Sữa đặc 20ml, Sữa tươi 70ml, Đá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cacao latte');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 5, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Bột cacao'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cacao latte');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 50, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Nước sôi'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cacao latte');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 20, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Sữa đặc'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cacao latte');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 70, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Sữa tươi'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cacao latte');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Đá viên'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cacao latte');
UPDATE notebook_recipes SET ingredients = 'Bột matcha 2.5g, Nước sôi 30ml, Sữa tươi 60ml, Kem béo thực vật 30ml, Đường 25g, Đá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Matcha latte');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 2.5, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Bột matcha'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Matcha latte');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 30, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Nước sôi'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Matcha latte');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 60, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Sữa tươi'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Matcha latte');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 30, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Kem béo thực vật'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Matcha latte');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 25, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Đường'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Matcha latte');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Đá viên'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Matcha latte');
UPDATE notebook_recipes SET ingredients = 'Bột matcha 2.5g, Nước sôi 30ml, Nước dừa 150ml, Đường 10g, Đá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Matcha nước dừa');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 2.5, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Bột matcha'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Matcha nước dừa');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 30, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Nước sôi'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Matcha nước dừa');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 150, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Nước dừa'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Matcha nước dừa');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 10, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Đường'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Matcha nước dừa');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Đá viên'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Matcha nước dừa');
UPDATE notebook_recipes SET ingredients = 'Nước cam 150ml, Đường 20g, Đá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Nước cam');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 150, 'ml' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Nước cam'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Nước cam');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 20, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Đường'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Nước cam');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Đá viên'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Nước cam');
UPDATE notebook_recipes SET ingredients = 'Soda 1lon, Chanh tươi 1quả, Đường que 4cái, Đá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Soda chanh');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 1, 'lon' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Soda'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Soda chanh');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 1, 'quả' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Chanh tươi'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Soda chanh');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 4, 'cái' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Đường que'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Soda chanh');
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit)
SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN ingredients i ON i.name = 'Đá viên'
WHERE r.menu_item_id = (SELECT id FROM menu_items WHERE name = 'Soda chanh');
