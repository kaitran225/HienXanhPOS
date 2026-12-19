-- Repair ingredient link for daily ice rows inserted by V23 (case-sensitive SQLite lower()).
UPDATE ingredient_tracking
SET ingredient_id = (SELECT id FROM ingredients WHERE name = 'Đá viên')
WHERE item_name = 'Đá viên' AND ingredient_id IS NULL;
