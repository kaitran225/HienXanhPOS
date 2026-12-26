-- Repair unit conversions required by recipes and ensure the free boiled-water lot exists.
INSERT OR IGNORE INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor)
SELECT id, 'hộp', 'ml', 380 FROM ingredients WHERE name = 'Sữa đặc';

INSERT OR IGNORE INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor)
SELECT id, 'gói', 'cái', 100 FROM ingredients WHERE name = 'Đường que';

INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, use_reason, note, created_at)
SELECT id, '2026-12-07', 'Nước đóng bình (miễn phí)', 'chai', 1, 1, 0, 0, 'Pha chế', 'Bảng cost 12/2026', datetime('now')
FROM ingredients
WHERE name = 'Nước sôi'
  AND NOT EXISTS (SELECT 1 FROM ingredient_tracking WHERE ingredient_id = ingredients.id);
