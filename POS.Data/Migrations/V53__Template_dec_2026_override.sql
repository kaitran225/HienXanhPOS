-- Override master cost/recipe data from updated Bang ke tinh cost nguyen lieu.xlsx (Thang 12.2026)
-- and replace template finance rows with detailed Bang ke chi phi.xlsx ledger.
UPDATE cost_settings SET days_per_month = 30, cups_per_day = 30, daily_labor = 250000, supplies_json = '[{"name":"Ly nhựa 500 ml","packPrice":42500,"packQuantity":50,"perCup":1},{"name":"Ống hút nhựa d6","packPrice":37000,"packQuantity":100,"perCup":1},{"name":"Túi đựng 1 ngăn","packPrice":61000,"packQuantity":150,"perCup":1}]', operating_json = '[{"name":"Điện","monthlyAmount":1000000},{"name":"Nước","monthlyAmount":500000},{"name":"Wifi","monthlyAmount":325000},{"name":"Khấu hao","monthlyAmount":1000000}]', updated_at = datetime('now') WHERE id = 1;
INSERT INTO cost_settings (id, days_per_month, cups_per_day, daily_labor, supplies_json, operating_json, updated_at, vat_name, vat_rate) SELECT 1, 30, 30, 250000, '[{"name":"Ly nhựa 500 ml","packPrice":42500,"packQuantity":50,"perCup":1},{"name":"Ống hút nhựa d6","packPrice":37000,"packQuantity":100,"perCup":1},{"name":"Túi đựng 1 ngăn","packPrice":61000,"packQuantity":150,"perCup":1}]', '[{"name":"Điện","monthlyAmount":1000000},{"name":"Nước","monthlyAmount":500000},{"name":"Wifi","monthlyAmount":325000},{"name":"Khấu hao","monthlyAmount":1000000}]', datetime('now'), 'VAT', 0.1 WHERE NOT EXISTS (SELECT 1 FROM cost_settings WHERE id = 1);
UPDATE ingredients SET unit = 'gói', note = 'Cà phê rang xay chế phin 1 Trung Nguyên (gói 500 g)' WHERE name = 'Bột cà phê';
UPDATE ingredients SET unit = 'gói', note = 'Bột cacao Dans (gói 500 g)' WHERE name = 'Bột cacao';
UPDATE ingredients SET unit = 'gói', note = 'Pha trộn 50% mũ đỏ (370.000/gói 500 g) + 50% UJI (107.000/gói 100 g)' WHERE name = 'Bột matcha';
UPDATE ingredients SET unit = 'hộp', note = 'Sữa đặc Ngôi Sao Phương Nam (hộp 380 ml)' WHERE name = 'Sữa đặc';
UPDATE ingredients SET unit = 'chai', note = 'Sữa tươi không đường thanh trùng Long Thành (chai 857 ml)' WHERE name = 'Sữa tươi';
UPDATE ingredients SET unit = 'gói', note = 'Muối hồng himalaya (gói 325 g)' WHERE name = 'Muối hồng';
UPDATE ingredients SET unit = 'kg', note = 'Kem béo thực vật Tân Nhất Hương (kg)' WHERE name = 'Kem béo thực vật';
UPDATE ingredients SET unit = 'hộp', note = 'Nước dừa tươi Vinamilk (hộp 1 lít)' WHERE name = 'Nước dừa';
UPDATE ingredients SET unit = 'kg', note = 'Cam tươi 1 kg ép 400 ml (bảng cost /400)' WHERE name = 'Nước cam';
UPDATE ingredients SET unit = 'lon', note = 'Soda Schweppes lốc 6 lon 320 ml' WHERE name = 'Soda';
UPDATE ingredients SET unit = 'kg', note = 'Chanh tươi 1 kg 16 trái' WHERE name = 'Chanh tươi';
UPDATE ingredients SET unit = 'gói', note = 'Đường que Biên Hòa gói 100 que' WHERE name = 'Đường que';
UPDATE ingredients SET unit = 'lon', note = 'Coca lốc 6 lon 320 ml' WHERE name = 'Coca';
UPDATE ingredients SET unit = 'lon', note = 'Pepsi lốc 6 lon 320 ml' WHERE name = 'Pepsi';
UPDATE ingredients SET unit = 'lon', note = 'Sting lốc 6 lon 320 ml' WHERE name = 'Sting';
UPDATE ingredients SET unit = 'hộp', note = 'Trà Lipton vàng hộp 50 gói' WHERE name = 'Trà Lipton';
UPDATE ingredients SET unit = 'chai', note = 'Nước Aquafina thùng 24 chai 500 ml' WHERE name = 'Nước suối';
UPDATE ingredients SET unit = 'chai', note = 'Nước đóng bình (miễn phí theo bảng cost)' WHERE name = 'Nước sôi';
UPDATE ingredients SET unit = 'kg', note = 'Đường cát Biên Hòa gói 1 kg' WHERE name = 'Đường';
UPDATE ingredients SET unit = 'kg', note = 'Đá viên bao 20 kg' WHERE name = 'Đá viên';
UPDATE ingredients SET unit = 'cái', note = 'Ly nhựa 500 ml cây 50 cái' WHERE name = 'Ly nhựa';
UPDATE ingredients SET unit = 'cái', note = 'Ống hút nhựa d6 bịch 100 cái' WHERE name = 'Ống hút';
UPDATE ingredients SET unit = 'kg', note = 'Túi đựng 1 ngăn 1 kg 150 cái' WHERE name = 'Túi đựng';
DELETE FROM ingredient_conversions WHERE ingredient_id IN (SELECT id FROM ingredients WHERE name IN ('Bột cà phê', 'Bột cacao', 'Bột matcha', 'Sữa đặc', 'Sữa tươi', 'Muối hồng', 'Kem béo thực vật', 'Nước dừa', 'Nước cam', 'Soda', 'Chanh tươi', 'Đường que', 'Coca', 'Pepsi', 'Sting', 'Trà Lipton', 'Nước suối', 'Nước sôi', 'Đường', 'Đá viên', 'Ly nhựa', 'Ống hút', 'Túi đựng'));
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'gói', 'g', 500 FROM ingredients WHERE name = 'Bột cà phê';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'gói', 'g', 500 FROM ingredients WHERE name = 'Bột cacao';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'gói', 'g', 500 FROM ingredients WHERE name = 'Bột matcha';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'kg', 'quả', 16 FROM ingredients WHERE name = 'Chanh tươi';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'kg', 'ml', 1000 FROM ingredients WHERE name = 'Đường';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'kg', 'ml', 1000 FROM ingredients WHERE name = 'Kem béo thực vật';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'gói', 'g', 325 FROM ingredients WHERE name = 'Muối hồng';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'hộp', 'ml', 1000 FROM ingredients WHERE name = 'Nước dừa';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'chai', 'ml', 857 FROM ingredients WHERE name = 'Sữa tươi';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'hộp', 'ml', 380 FROM ingredients WHERE name = 'Sữa đặc';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'gói', 'cái', 100 FROM ingredients WHERE name = 'Ống hút';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'kg', 'ml', 400 FROM ingredients WHERE name = 'Nước cam';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'chai', 'ml', 20000 FROM ingredients WHERE name = 'Nước sôi';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'gói', 'cái', 100 FROM ingredients WHERE name = 'Đường que';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'kg', 'cái', 150 FROM ingredients WHERE name = 'Túi đựng';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'hộp', 'gói', 50 FROM ingredients WHERE name = 'Trà Lipton';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'lon', 'ml', 320 FROM ingredients WHERE name = 'Soda';
INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) SELECT id, 'chai', 'ml', 500 FROM ingredients WHERE name = 'Nước suối';
DELETE FROM ingredient_tracking WHERE note IN ('Bảng cost nguyên liệu mẫu', 'Bảng cost 12/2026');
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Cà phê rang xay chế phin 1 Trung Nguyên', 'gói', 1, 1, 115000, 115000, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Bột cà phê';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Đường cát Biên Hòa', 'kg', 1, 1, 30000, 30000, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Đường';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Bột matcha pha trộn 50% mũ đỏ + 50% UJI', 'gói', 1, 1, 452500, 452500, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Bột matcha';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Đá viên', 'kg', 20, 20, 1100, 22000, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Đá viên';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Sữa đặc Ngôi Sao Phương Nam', 'hộp', 1, 1, 22000, 22000, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Sữa đặc';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Sữa tươi không đường thanh trùng Long Thành', 'chai', 1, 1, 50000, 50000, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Sữa tươi';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Muối hồng himalaya', 'gói', 1, 1, 24000, 24000, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Muối hồng';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Kem béo thực vật Tân Nhất Hương', 'kg', 1, 1, 47000, 47000, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Kem béo thực vật';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Bột cacao Dans', 'gói', 1, 1, 142000, 142000, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Bột cacao';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Nước dừa tươi Vinamilk', 'hộp', 1, 1, 45000, 45000, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Nước dừa';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Cam tươi', 'kg', 1, 1, 13000, 13000, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Nước cam';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Soda Schweppes', 'lon', 6, 6, 7000, 42000, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Soda';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Chanh tươi', 'kg', 1, 1, 30000, 30000, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Chanh tươi';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Đường que Biên Hòa', 'gói', 1, 1, 35000, 35000, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Đường que';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Coca lốc 6 lon', 'lon', 6, 6, 9500, 57000, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Coca';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Pepsi lốc 6 lon', 'lon', 6, 6, 9500, 57000, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Pepsi';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Sting lốc 6 lon', 'lon', 6, 6, 10350, 62100, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Sting';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Trà Lipton vàng', 'hộp', 1, 1, 70000, 70000, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Trà Lipton';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Nước Aquafina thùng 24 chai', 'chai', 24, 24, 4375, 105000, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Nước suối';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Nước đóng bình (miễn phí)', 'chai', 1, 1, 0, 0, 'Pha chế', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Nước sôi';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Ly nhựa 500 ml', 'cái', 50, 50, 850, 42500, 'Đóng gói', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Ly nhựa';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Ống hút nhựa d6', 'cái', 100, 100, 370, 37000, 'Đóng gói', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Ống hút';
INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at) SELECT id, '2026-12-22', 'Túi đựng 1 ngăn', 'kg', 1, 1, 61000, 61000, 'Đóng gói', 'Bảng cost 12/2026', datetime('now') FROM ingredients WHERE name = 'Túi đựng';
UPDATE menu_items SET sell_price = 20000 WHERE name = 'Cà phê đen nóng';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê đen nóng' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 20, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Bột cà phê' WHERE m.name = 'Cà phê đen nóng';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 80, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Nước sôi' WHERE m.name = 'Cà phê đen nóng';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 1, 'cái' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đường que' WHERE m.name = 'Cà phê đen nóng';
UPDATE notebook_recipes SET ingredients = 'Bột cà phê 20g\nNước sôi 80ml\nĐường que 1cái' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê đen nóng' LIMIT 1);
UPDATE menu_items SET sell_price = 20000 WHERE name = 'Cà phê đen đá';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê đen đá' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 20, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Bột cà phê' WHERE m.name = 'Cà phê đen đá';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 80, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Nước sôi' WHERE m.name = 'Cà phê đen đá';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 1, 'cái' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đường que' WHERE m.name = 'Cà phê đen đá';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên' WHERE m.name = 'Cà phê đen đá';
UPDATE notebook_recipes SET ingredients = 'Bột cà phê 20g\nNước sôi 80ml\nĐường que 1cái\nĐá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê đen đá' LIMIT 1);
UPDATE menu_items SET sell_price = 22000 WHERE name = 'Cà phê sữa nóng';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa nóng' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 20, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Bột cà phê' WHERE m.name = 'Cà phê sữa nóng';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 80, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Nước sôi' WHERE m.name = 'Cà phê sữa nóng';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 15, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Sữa đặc' WHERE m.name = 'Cà phê sữa nóng';
UPDATE notebook_recipes SET ingredients = 'Bột cà phê 20g\nNước sôi 80ml\nSữa đặc 15ml' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa nóng' LIMIT 1);
UPDATE menu_items SET sell_price = 22000 WHERE name = 'Cà phê sữa đá';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa đá' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 20, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Bột cà phê' WHERE m.name = 'Cà phê sữa đá';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 80, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Nước sôi' WHERE m.name = 'Cà phê sữa đá';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 15, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Sữa đặc' WHERE m.name = 'Cà phê sữa đá';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên' WHERE m.name = 'Cà phê sữa đá';
UPDATE notebook_recipes SET ingredients = 'Bột cà phê 20g\nNước sôi 80ml\nSữa đặc 15ml\nĐá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa đá' LIMIT 1);
UPDATE menu_items SET sell_price = 25000 WHERE name = 'Cà phê sữa tươi';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa tươi' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 20, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Bột cà phê' WHERE m.name = 'Cà phê sữa tươi';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 80, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Nước sôi' WHERE m.name = 'Cà phê sữa tươi';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 15, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Sữa đặc' WHERE m.name = 'Cà phê sữa tươi';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 100, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Sữa tươi' WHERE m.name = 'Cà phê sữa tươi';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên' WHERE m.name = 'Cà phê sữa tươi';
UPDATE notebook_recipes SET ingredients = 'Bột cà phê 20g\nNước sôi 80ml\nSữa đặc 15ml\nSữa tươi 100ml\nĐá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê sữa tươi' LIMIT 1);
UPDATE menu_items SET sell_price = 25000 WHERE name = 'Bạc xỉu';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Bạc xỉu' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 20, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Bột cà phê' WHERE m.name = 'Bạc xỉu';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 80, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Nước sôi' WHERE m.name = 'Bạc xỉu';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 20, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Sữa đặc' WHERE m.name = 'Bạc xỉu';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 30, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Sữa tươi' WHERE m.name = 'Bạc xỉu';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên' WHERE m.name = 'Bạc xỉu';
UPDATE notebook_recipes SET ingredients = 'Bột cà phê 20g\nNước sôi 80ml\nSữa đặc 20ml\nSữa tươi 30ml\nĐá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Bạc xỉu' LIMIT 1);
UPDATE menu_items SET sell_price = 28000 WHERE name = 'Cà phê kem muối';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê kem muối' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 20, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Bột cà phê' WHERE m.name = 'Cà phê kem muối';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 80, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Nước sôi' WHERE m.name = 'Cà phê kem muối';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 15, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Sữa đặc' WHERE m.name = 'Cà phê kem muối';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên' WHERE m.name = 'Cà phê kem muối';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 40, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Kem béo thực vật' WHERE m.name = 'Cà phê kem muối';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 0.3, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Muối hồng' WHERE m.name = 'Cà phê kem muối';
UPDATE notebook_recipes SET ingredients = 'Bột cà phê 20g\nNước sôi 80ml\nSữa đặc 15ml\nĐá viên 200g\nKem béo thực vật 40ml\nMuối hồng 0.3g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cà phê kem muối' LIMIT 1);
UPDATE menu_items SET sell_price = 20000 WHERE name = 'Cacao sữa đá';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cacao sữa đá' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 7, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Bột cacao' WHERE m.name = 'Cacao sữa đá';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 50, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Nước sôi' WHERE m.name = 'Cacao sữa đá';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 15, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Sữa đặc' WHERE m.name = 'Cacao sữa đá';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 15, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Sữa tươi' WHERE m.name = 'Cacao sữa đá';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên' WHERE m.name = 'Cacao sữa đá';
UPDATE notebook_recipes SET ingredients = 'Bột cacao 7g\nNước sôi 50ml\nSữa đặc 15ml\nSữa tươi 15ml\nĐá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cacao sữa đá' LIMIT 1);
UPDATE menu_items SET sell_price = 25000 WHERE name = 'Cacao latte';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cacao latte' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 5, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Bột cacao' WHERE m.name = 'Cacao latte';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 50, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Nước sôi' WHERE m.name = 'Cacao latte';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 20, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Sữa đặc' WHERE m.name = 'Cacao latte';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 60, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Sữa tươi' WHERE m.name = 'Cacao latte';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên' WHERE m.name = 'Cacao latte';
UPDATE notebook_recipes SET ingredients = 'Bột cacao 5g\nNước sôi 50ml\nSữa đặc 20ml\nSữa tươi 60ml\nĐá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Cacao latte' LIMIT 1);
UPDATE menu_items SET sell_price = 25000 WHERE name = 'Matcha latte';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Matcha latte' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 2.5, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Bột matcha' WHERE m.name = 'Matcha latte';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 30, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Nước sôi' WHERE m.name = 'Matcha latte';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 60, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Sữa tươi' WHERE m.name = 'Matcha latte';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 20, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đường' WHERE m.name = 'Matcha latte';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên' WHERE m.name = 'Matcha latte';
UPDATE notebook_recipes SET ingredients = 'Bột matcha 2.5g\nNước sôi 30ml\nSữa tươi 60ml\nĐường 20ml\nĐá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Matcha latte' LIMIT 1);
UPDATE menu_items SET sell_price = 30000 WHERE name = 'Matcha nước dừa';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Matcha nước dừa' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 3, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Bột matcha' WHERE m.name = 'Matcha nước dừa';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 30, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Nước sôi' WHERE m.name = 'Matcha nước dừa';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 150, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Nước dừa' WHERE m.name = 'Matcha nước dừa';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 20, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đường' WHERE m.name = 'Matcha nước dừa';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên' WHERE m.name = 'Matcha nước dừa';
UPDATE notebook_recipes SET ingredients = 'Bột matcha 3g\nNước sôi 30ml\nNước dừa 150ml\nĐường 20ml\nĐá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Matcha nước dừa' LIMIT 1);
UPDATE menu_items SET sell_price = 20000 WHERE name = 'Nước cam';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Nước cam' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 150, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Nước cam' WHERE m.name = 'Nước cam';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 20, 'ml' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đường' WHERE m.name = 'Nước cam';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên' WHERE m.name = 'Nước cam';
UPDATE notebook_recipes SET ingredients = 'Nước cam 150ml\nĐường 20ml\nĐá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Nước cam' LIMIT 1);
UPDATE menu_items SET sell_price = 25000 WHERE name = 'Soda chanh';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Soda chanh' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 1, 'lon' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Soda' WHERE m.name = 'Soda chanh';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 2, 'quả' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Chanh tươi' WHERE m.name = 'Soda chanh';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 3, 'cái' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đường que' WHERE m.name = 'Soda chanh';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên' WHERE m.name = 'Soda chanh';
UPDATE notebook_recipes SET ingredients = 'Soda 1lon\nChanh tươi 2quả\nĐường que 3cái\nĐá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Soda chanh' LIMIT 1);
UPDATE menu_items SET sell_price = 20000 WHERE name = 'Lipton chanh';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Lipton chanh' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 1, 'gói' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Trà Lipton' WHERE m.name = 'Lipton chanh';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 0.5, 'quả' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Chanh tươi' WHERE m.name = 'Lipton chanh';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 3, 'cái' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đường que' WHERE m.name = 'Lipton chanh';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên' WHERE m.name = 'Lipton chanh';
UPDATE notebook_recipes SET ingredients = 'Trà Lipton 1gói\nChanh tươi 0.5quả\nĐường que 3cái\nĐá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Lipton chanh' LIMIT 1);
UPDATE menu_items SET sell_price = 15000 WHERE name = 'Coca';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Coca' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 1, 'lon' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Coca' WHERE m.name = 'Coca';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên' WHERE m.name = 'Coca';
UPDATE notebook_recipes SET ingredients = 'Coca 1lon\nĐá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Coca' LIMIT 1);
UPDATE menu_items SET sell_price = 15000 WHERE name = 'Pepsi';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Pepsi' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 1, 'lon' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Pepsi' WHERE m.name = 'Pepsi';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên' WHERE m.name = 'Pepsi';
UPDATE notebook_recipes SET ingredients = 'Pepsi 1lon\nĐá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Pepsi' LIMIT 1);
UPDATE menu_items SET sell_price = 15000 WHERE name = 'Sting';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Sting' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 1, 'lon' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Sting' WHERE m.name = 'Sting';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên' WHERE m.name = 'Sting';
UPDATE notebook_recipes SET ingredients = 'Sting 1lon\nĐá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Sting' LIMIT 1);
UPDATE menu_items SET sell_price = 10000 WHERE name = 'Nước suối';
DELETE FROM recipe_ingredients WHERE recipe_id = (SELECT id FROM notebook_recipes WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Nước suối' LIMIT 1) LIMIT 1);
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 1, 'chai' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Nước suối' WHERE m.name = 'Nước suối';
INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit) SELECT r.id, i.id, 200, 'g' FROM notebook_recipes r JOIN menu_items m ON m.id = r.menu_item_id JOIN ingredients i ON i.name = 'Đá viên' WHERE m.name = 'Nước suối';
UPDATE notebook_recipes SET ingredients = 'Nước suối 1chai\nĐá viên 200g' WHERE menu_item_id = (SELECT id FROM menu_items WHERE name = 'Nước suối' LIMIT 1);
DELETE FROM finance_entries WHERE note = 'Theo sổ tay' OR description LIKE 'Tổng chi tháng%';
DELETE FROM finance_entries WHERE description LIKE 'Vốn tháng%' AND expense > 0;
UPDATE finance_entries SET description = 'Vốn chủ sở hữu tháng 12/2026', note = 'Vốn góp chủ quán', entry_kind = 'capital' WHERE entry_kind = 'capital' AND income > 0;
DELETE FROM finance_entries WHERE note LIKE 'Bảng kê chi phí %';
INSERT INTO finance_entries (entry_date, description, income, expense, note, created_at, entry_kind) VALUES
('2026-09-25', 'Xúc đá inox lớn', 0, 70000, 'Thiết bị/Dụng cụ • 1 Cái × 70000 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-25', 'Máy tạo bọt 2 đầu sạc pin', 0, 135000, 'Thiết bị/Dụng cụ • 1 Cái × 135000 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-25', 'Ca đong 250 ml', 0, 25000, 'Thiết bị/Dụng cụ • 1 Cái × 25000 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-25', 'Muỗng khuấy 26 cm', 0, 18000, 'Thiết bị/Dụng cụ • 1 Cái × 18000 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-25', 'Bột matcha UJI Culinary mùa hè thu', 0, 107000, 'Nguyên liệu • 1 Gói 100 g × 107000 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-25', 'Bột matcha mũ đỏ Đài Loan', 0, 95000, 'Nguyên liệu • 1 Gói 100 g × 95000 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-25', 'Bộ 4 muỗng đong inox 304', 0, 38000, 'Thiết bị/Dụng cụ • 1 Bộ × 38000 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-25', 'Whiping base Tân Nhất Hương', 0, 73500, 'Nguyên liệu • 1 Hộp × 73500 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-25', 'Kem béo thực vật Tân Nhất Hương', 0, 47000, 'Nguyên liệu • 1 Hộp 1 kg × 47000 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-25', 'Sữa tươi thanh trùng Barista Vovo', 0, 78000, 'Nguyên liệu • 1 Bình 1.8 l × 78000 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-25', 'Muỗng khuấy 32 cm', 0, 20000, 'Thiết bị/Dụng cụ • 1 Cái × 20000 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-25', 'Túi đựng 1 ngăn', 0, 61000, 'Thiết bị/Dụng cụ • 1 Kg × 61000 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-25', 'Ống hút nhựa d6', 0, 37000, 'Thiết bị/Dụng cụ • 1 Bịch 500 g × 37000 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-25', 'Muỗng định lượng 10g', 0, 7000, 'Thiết bị/Dụng cụ • 1 Cái × 7000 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-25', 'Vòi bơm syrup Monin', 0, 76000, 'Thiết bị/Dụng cụ • 2 Cái × 38000 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-25', 'Ly nhựa 500 ml', 0, 42500, 'Thiết bị/Dụng cụ • 50 Cái × 850 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-25', 'Bình lắc mica 530 ml', 0, 44000, 'Thiết bị/Dụng cụ • 1 Cái × 44000 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-27', 'Cà phê rang xay chế phin 1 Trung Nguyên', 0, 148400, 'Nguyên liệu • 1 Gói 500 g × 148400 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal'),
('2026-09-27', 'Sữa đặc Ngôi Sao Phương Nam', 0, 21700, 'Nguyên liệu • 1 Hộp 380 g × 21700 ₫ • Bảng kê chi phí 09/2026', datetime('now'), 'normal');
INSERT INTO finance_entries (entry_date, description, income, expense, note, created_at, entry_kind) VALUES
('2026-10-06', 'Ghế gấp gọn Pandora', 0, 746800, 'Thiết bị/Dụng cụ • 6 Cái × 124467 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-06', 'Ghế quầy bar', 0, 1189945, 'Thiết bị/Dụng cụ • 4 Cái × 297486 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-06', 'Khay bê đồ quán café', 0, 44102, 'Thiết bị/Dụng cụ • 2 Cái × 22051 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-06', 'Ca đong chia vạch 100 ml', 0, 29610, 'Thiết bị/Dụng cụ • 1 Cái × 29610 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-06', 'Đế lót ly vải nỉ', 0, 80000, 'Thiết bị/Dụng cụ • 1 Set 10 cái × 80000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-06', 'Chia đựng sữa đặc 620 ml', 0, 34056, 'Thiết bị/Dụng cụ • 2 Cái × 17028 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-06', 'Kệ úp cốc nghiêng', 0, 95100, 'Thiết bị/Dụng cụ • 1 Cái × 95100 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-07', 'Tranh coffee', 0, 69750, 'Thiết bị/Dụng cụ • 1 Set 6 tranh × 69750 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-07', 'Miếng lót ly', 0, 25650, 'Thiết bị/Dụng cụ • 1 Combo 3 miếng × 25650 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-09', 'Ly uống trà đá', 0, 55440, 'Thiết bị/Dụng cụ • 1 Hộp 6 cái × 55440 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-09', 'Vỏ chai Monin thủy tinh', 0, 46000, 'Thiết bị/Dụng cụ • 2 Cái × 23000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-09', 'Hũ rắc cacao', 0, 29555, 'Thiết bị/Dụng cụ • 1 Cái × 29555 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-13', 'Ghế gấp gọn Pandora', 0, 680064, 'Thiết bị/Dụng cụ • 4 Cái × 170016 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-13', 'Ly uống matcha', 0, 78372, 'Thiết bị/Dụng cụ • 1 Hộp 6 cái × 78372 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-13', 'Ly uống trà đá', 0, 63000, 'Thiết bị/Dụng cụ • 1 Hộp 6 cái × 63000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-13', 'Kệ treo tường', 0, 223980, 'Thiết bị/Dụng cụ • 3 Cái × 74660 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-14', 'Miếng lót thềm', 0, 323000, 'Thiết bị/Dụng cụ • 1 Hộp 36 tấm × 323000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-14', 'Dây thừng cotton 2mm', 0, 23750, 'Thiết bị/Dụng cụ • 1 Dây 10 m × 23750 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-15', 'Cân điện tử Uniblend DC-5000', 0, 275700, 'Thiết bị/Dụng cụ • 1 Cái × 275700 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-15', 'Ấm cổ ngỗng điều chỉnh nhiệt độ FOFO', 0, 530500, 'Thiết bị/Dụng cụ • 1 Cái × 530500 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-15', 'Nút áo decor', 0, 39000, 'Thiết bị/Dụng cụ • 1 Set 100 nút × 39000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-15', 'Hũ rắc matcha', 0, 26000, 'Thiết bị/Dụng cụ • 1 Cái × 26000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-15', 'Khay nhựa để xà bông', 0, 27319, 'Thiết bị/Dụng cụ • 2 Cái × 13659.5 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-16', 'Thùng đá nhựa đúc cứng cao cấp Duy Tân 16 L', 0, 364353, 'Thiết bị/Dụng cụ • 1 Cái × 364353 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-16', 'Thùng rác có nắp', 0, 79912, 'Thiết bị/Dụng cụ • 1 Cái × 79912 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-16', 'Nút áo décor', 0, 93500, 'Thiết bị/Dụng cụ • 3 Set 100 nút × 31166.7 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-18', 'Keo dán B6000', 0, 58020, 'Thiết bị/Dụng cụ • 1 Ống × 58020 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-19', 'Phí chuyển phát Giấy chứng nhận hộ kinh doanh', 0, 30000, 'Thiết bị/Dụng cụ • 1 Lần × 30000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-20', 'Mặt đá quầy pha chế', 0, 2750000, 'Thiết bị/Dụng cụ • 1 Tấm × 2.75e+06 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-20', 'Thay cửa kính và dán decal', 0, 1400000, 'Thiết bị/Dụng cụ • 1 Bộ × 1.4e+06 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-20', 'Miếng lót thềm', 0, 323000, 'Thiết bị/Dụng cụ • 1 Hộp 360 tấm × 323000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-21', 'Hộp đựng giấy vệ sinh', 0, 31440, 'Thiết bị/Dụng cụ • 1 Cái × 31440 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-21', 'Kệ úp ly 2 tầng', 0, 98000, 'Thiết bị/Dụng cụ • 1 Cái × 98000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-21', 'Khay nhựa 5 ngăn', 0, 64167, 'Thiết bị/Dụng cụ • 2 Cái × 32083.5 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-22', 'Bàn cờ tướng', 0, 230000, 'Thiết bị/Dụng cụ • 1 Cái × 230000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-23', 'Đường cát Biên Hòa', 0, 30000, 'Nguyên liệu • 1 Kg × 30000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-23', 'Sữa đặc Ngôi Sao Phương Nam', 0, 43400, 'Nguyên liệu • 2 Hộp 380 g × 21700 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-23', 'Sữa tươi không đường thanh trùng Long Thành', 0, 39000, 'Nguyên liệu • 1 Chai 857 ml × 39000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-24', 'Thảm cao su quầy bar 45x30cm', 0, 136000, 'Thiết bị/Dụng cụ • 2 Cái × 68000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-28', 'Hộp đựng giấy vệ sinh', 0, 35000, 'Thiết bị/Dụng cụ • 1 Cái × 35000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal');
INSERT INTO finance_entries (entry_date, description, income, expense, note, created_at, entry_kind) VALUES
('2026-10-28', 'Bột cacao Dans', 0, 142000, 'Nguyên liệu • 1 Hộp 500 g × 142000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-28', 'Trà hương sâm dứa', 0, 80000, 'Nguyên liệu • 1 Gói 350 g + vận chuyển × 80000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-30', 'Miếng lót thềm', 0, 163840, 'Thiết bị/Dụng cụ • 1 Hộp 14 tấm × 163840 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-31', 'Sơn Jotun timless 1024', 0, 340000, 'Thiết bị/Dụng cụ • 4 Hộp 1 lít × 85000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-31', 'Màu đen pha sơn nước', 0, 154000, 'Thiết bị/Dụng cụ • 7 Hũ × 22000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-31', 'Màu nâu pha sơn nước', 0, 55000, 'Thiết bị/Dụng cụ • 1 Hũ × 55000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-31', 'Lăn', 0, 25000, 'Thiết bị/Dụng cụ • 1 Cái × 25000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal'),
('2026-10-31', 'Sữa tươi không đường thanh trùng Long Thành', 0, 78000, 'Nguyên liệu • 2 Chai 857 ml × 39000 ₫ • Bảng kê chi phí 10/2026', datetime('now'), 'normal');
INSERT INTO finance_entries (entry_date, description, income, expense, note, created_at, entry_kind) VALUES
('2026-11-02', 'Khám sức khỏe + chụp hình', 0, 725000, 'Thiết bị/Dụng cụ • 1 Lần × 725000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-03', 'Phí xin Giấy ATTP', 0, 350000, 'Thiết bị/Dụng cụ • 1 Lần × 350000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-05', 'Quạt sàn', 0, 765452, 'Thiết bị/Dụng cụ • 2 Cái × 382726 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-05', 'Quạt treo tường', 0, 385132, 'Thiết bị/Dụng cụ • 1 Cái × 385132 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-05', 'Keo màu gỗ', 0, 7507, 'Thiết bị/Dụng cụ • 1 Ống × 7507 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-05', 'Nước dừa VicoFresh', 0, 39000, 'Nguyên liệu • 1 Hộp 1 L × 39000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-06', 'Sơn tường', 0, 79500, 'Thiết bị/Dụng cụ • 1 Hộp 1 L × 79500 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-06', 'Miếng gắn mã QR', 0, 25300, 'Thiết bị/Dụng cụ • 1 Cái × 25300 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-06', 'Miếng gỗ WC', 0, 35000, 'Thiết bị/Dụng cụ • 1 Cái × 35000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-07', 'Bút sơn dầu màu trắng', 0, 13927, 'Thiết bị/Dụng cụ • 1 Cái × 13927 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-07', 'Gạt tàn thuốc', 0, 79000, 'Thiết bị/Dụng cụ • 3 Cái × 26333.3 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-07', 'Miếng gỗ ghi pass wifi', 0, 92000, 'Thiết bị/Dụng cụ • 1 Cái × 92000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-07', 'Sơn kệ  + cọ', 0, 150000, 'Thiết bị/Dụng cụ • 1 Hộp 1 L × 150000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-07', 'Cửa quầy pha chế', 0, 2800000, 'Thiết bị/Dụng cụ • 1 Bộ × 2.8e+06 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-07', 'Dán decal cửa sổ', 0, 644000, 'Thiết bị/Dụng cụ • 2 Cái × 322000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-09', 'Khăn lau ly', 0, 23100, 'Thiết bị/Dụng cụ • 1 Cái × 23100 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-09', 'Túi đựng rác', 0, 38900, 'Thiết bị/Dụng cụ • 1 3 Túi set 3 × 38900 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-09', 'Chậu nhựa trắng', 0, 69000, 'Thiết bị/Dụng cụ • 1 Set 4 cái × 69000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-09', 'Đất trồng sen đá', 0, 35999, 'Thiết bị/Dụng cụ • 1 Kg × 35999 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-09', 'Sen đá', 0, 89999, 'Thiết bị/Dụng cụ • 1 Set 30 cây × 89999 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-09', 'Khăn lau bàn', 0, 19999, 'Thiết bị/Dụng cụ • 1 Set 10 khăn × 19999 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-09', 'Lọ nhựa trồng cây thủy sinh', 0, 29000, 'Thiết bị/Dụng cụ • 1 Cái × 29000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-09', 'Chậu cây tự tưới', 0, 30000, 'Thiết bị/Dụng cụ • 1 Cái × 30000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-11', 'Hộ đựng xà bông', 0, 46000, 'Thiết bị/Dụng cụ • 2 Cái × 23000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-11', 'Đế lót ly', 0, 30543, 'Thiết bị/Dụng cụ • 1 Set 10 cái × 30543 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-11', 'Dây đèn LED 10 m', 0, 311599, 'Thiết bị/Dụng cụ • 1 Dây × 311599 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-11', 'Đèn lồng', 0, 130000, 'Thiết bị/Dụng cụ • 1 Cái × 130000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-11', 'Đèn tường không dây', 0, 191200, 'Thiết bị/Dụng cụ • 1 Cái × 191200 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-11', 'Thanh treo rèm', 0, 134900, 'Thiết bị/Dụng cụ • 1 Thanh 3 m × 134900 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-11', 'Đèn tường lồng kính', 0, 531900, 'Thiết bị/Dụng cụ • 2 Cái × 265950 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-11', 'Đèn LED rọi cây', 0, 269250, 'Thiết bị/Dụng cụ • 2 Cái × 134625 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-11', 'Tạp dề', 0, 45580, 'Thiết bị/Dụng cụ • 2 Cái × 22790 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-11', 'Rèm màu đen 2.0 x 2.7 m', 0, 584600, 'Thiết bị/Dụng cụ • 2 Tấm × 292300 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-13', 'Hộp đựng giấy', 0, 21133, 'Thiết bị/Dụng cụ • 1 Cái × 21133 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-13', 'Bình lắc inox 550 ml', 0, 82900, 'Thiết bị/Dụng cụ • 1 Cái × 82900 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-14', 'Đá pumice phủ mặt chậu sen đá', 0, 20324, 'Thiết bị/Dụng cụ • 1 Kg × 20324 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-14', 'Sỏi trắng phủ mặt chậu cây', 0, 50000, 'Thiết bị/Dụng cụ • 1 Bịch 10 kg × 50000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-14', 'Chỉ sơ dừa', 0, 20000, 'Thiết bị/Dụng cụ • 1 Bịch × 20000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-14', 'Sơn bóng không màu ATM A10', 0, 32000, 'Thiết bị/Dụng cụ • 1 Chai × 32000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-14', 'Sơn xám ATM A220', 0, 66000, 'Thiết bị/Dụng cụ • 2 Chai × 33000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal');
INSERT INTO finance_entries (entry_date, description, income, expense, note, created_at, entry_kind) VALUES
('2026-11-14', 'Chậu đất nung lớn', 0, 45000, 'Thiết bị/Dụng cụ • 1 Cái × 45000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-14', 'Sữa đặc Ngôi Sao Phương Nam', 0, 21500, 'Nguyên liệu • 1 Hộp 380 g × 21500 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-29', 'Sơn bóng không màu ATM A10', 0, 32000, 'Thiết bị/Dụng cụ • 1 Chai × 32000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-29', 'Sơn đen mờ ATM A212', 0, 32000, 'Thiết bị/Dụng cụ • 1 Chai × 32000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-29', 'Màu trắng Titanium white', 0, 26183, 'Thiết bị/Dụng cụ • 1 Lọ × 26183 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-29', 'Cọ vẽ', 0, 5900, 'Thiết bị/Dụng cụ • 1 Cây × 5900 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-29', 'Sàn nhựa giả gỗ', 0, 291251, 'Thiết bị/Dụng cụ • 1 Hộp 36 tấm × 291251 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-29', 'Dung dịch chống trơn trượt', 0, 99000, 'Thiết bị/Dụng cụ • 1 Chai × 99000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-29', 'Sơn nâu ATM A265', 0, 43600, 'Thiết bị/Dụng cụ • 1 Chai × 43600 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-29', 'Ván gỗ cao su 50 x 80 cm', 0, 127000, 'Thiết bị/Dụng cụ • 1 Tấm × 127000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-29', 'Sơn gạch men màu nâu quế', 0, 340000, 'Thiết bị/Dụng cụ • 1 Kg × 340000 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-29', 'Vách ngăn bình phong 165 x 40 cm', 0, 951195, 'Thiết bị/Dụng cụ • 1 Sét 4 tấm × 951195 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-29', 'Rèm chia phòng màu be 200 x 240 cm', 0, 697546, 'Thiết bị/Dụng cụ • 1 Tấm × 697546 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal'),
('2026-11-29', 'Sàn nhựa giả gỗ', 0, 611893, 'Thiết bị/Dụng cụ • 1 Hộp 72 tấm × 611893 ₫ • Bảng kê chi phí 11/2026', datetime('now'), 'normal');
INSERT INTO finance_entries (entry_date, description, income, expense, note, created_at, entry_kind) VALUES
('2026-12-02', 'Phí xin Giấy ATTP lần 2', 0, 350000, 'Thiết bị/Dụng cụ • 1 Lần × 350000 ₫ • Bảng kê chi phí 12/2026', datetime('now'), 'normal'),
('2026-12-02', 'Sơn gạch men màu nâu quế', 0, 340000, 'Thiết bị/Dụng cụ • 1 Kg × 340000 ₫ • Bảng kê chi phí 12/2026', datetime('now'), 'normal'),
('2026-12-02', 'Ve màu Galant đen', 0, 28000, 'Thiết bị/Dụng cụ • 1 Hũ × 28000 ₫ • Bảng kê chi phí 12/2026', datetime('now'), 'normal'),
('2026-12-06', 'Màn cửa đen 100 x 210 cm', 0, 67150, 'Thiết bị/Dụng cụ • 1 Cái × 67150 ₫ • Bảng kê chi phí 12/2026', datetime('now'), 'normal'),
('2026-12-06', 'Rèm chia phòng màu be 200 x 240 cm', 0, 672633, 'Thiết bị/Dụng cụ • 1 Tấm × 672633 ₫ • Bảng kê chi phí 12/2026', datetime('now'), 'normal'),
('2026-12-06', 'Ván gỗ cao su 15 x 30 cm', 0, 44912, 'Thiết bị/Dụng cụ • 1 Tấm × 44912 ₫ • Bảng kê chi phí 12/2026', datetime('now'), 'normal'),
('2026-12-06', 'Kẹp menu nghiêng A4', 0, 119952, 'Thiết bị/Dụng cụ • 1 Cái × 119952 ₫ • Bảng kê chi phí 12/2026', datetime('now'), 'normal'),
('2026-12-06', 'Sơn nâu ATM A265', 0, 40976, 'Thiết bị/Dụng cụ • 1 Chai × 40976 ₫ • Bảng kê chi phí 12/2026', datetime('now'), 'normal');
