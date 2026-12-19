-- Remove boiled water from the ingredient catalog/recipes and track daily ice purchases:
-- 25 kg of ice per day at 22,000 VND/day (880 VND/kg).
DELETE FROM recipe_ingredients
WHERE ingredient_id IN (SELECT id FROM ingredients WHERE lower(trim(name)) = 'nước sôi');
DELETE FROM ingredients WHERE lower(trim(name)) = 'nước sôi';

DELETE FROM ingredient_tracking
WHERE lower(trim(item_name)) IN ('đá viên', 'đá')
  AND purchase_date BETWEEN '2026-12-09' AND '2026-12-18';

INSERT OR IGNORE INTO ingredients (name, unit) VALUES ('Đá viên', 'kg');

WITH RECURSIVE days(day) AS (
    SELECT '2026-12-09'
    UNION ALL
    SELECT date(day, '+1 day') FROM days WHERE day < '2026-12-18'
)
INSERT INTO ingredient_tracking
    (purchase_date, item_name, unit, quantity, unit_price, total_price,
     opened_date, used_date, use_reason, supplier, note, ingredient_id)
SELECT d.day, 'Đá viên', 'kg', 25, 880, 22000,
       d.day, d.day, 'Pha chế', 'Đại lý đá', 'Mỗi ngày 25kg',
       (SELECT id FROM ingredients WHERE lower(trim(name)) = 'đá viên' LIMIT 1)
FROM days d;
