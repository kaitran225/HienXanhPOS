-- Move product option definitions and menu image paths into the database.
ALTER TABLE menu_items ADD COLUMN image_path TEXT;
ALTER TABLE product_option_values ADD COLUMN is_default INTEGER NOT NULL DEFAULT 0;

UPDATE menu_items SET image_path = CASE name
    WHEN 'Cà phê đen' THEN '/images/menu/ca-phe-den.jpg'
    WHEN 'Cà phê sữa' THEN '/images/menu/ca-phe-sua.jpg'
    WHEN 'Bạc xỉu' THEN '/images/menu/bac-xiu.jpg'
    WHEN 'Cà phê muối' THEN '/images/menu/ca-phe-muoi.jpg'
    WHEN 'Cà phê sữa tươi' THEN '/images/menu/ca-phe-sua-tuoi.jpg'
    WHEN 'Cacao sữa đá' THEN '/images/menu/cacao-sua-da.jpg'
    WHEN 'Cacao latte' THEN '/images/menu/cacao-latte.jpg'
    WHEN 'Matcha latte' THEN '/images/menu/matcha-latte.jpg'
    WHEN 'Matcha nước dừa' THEN '/images/menu/matcha-nuoc-dua.jpg'
    WHEN 'Nước cam' THEN '/images/menu/nuoc-cam.jpg'
    WHEN 'Soda chanh' THEN '/images/menu/soda-chanh.jpg'
    WHEN 'Nước suối' THEN '/images/menu/nuoc-suoi.jpg'
    WHEN 'Lipton chanh' THEN '/images/menu/lipton-chanh.jpg'
    WHEN 'Nước dừa' THEN '/images/menu/nuoc-dua.jpg'
    WHEN 'Nước ngọt các loại' THEN '/images/menu/nuoc-ngot-cac-loai.jpg'
    ELSE image_path END
WHERE name IN (
    'Cà phê đen', 'Cà phê sữa', 'Bạc xỉu', 'Cà phê muối', 'Cà phê sữa tươi',
    'Cacao sữa đá', 'Cacao latte', 'Matcha latte', 'Matcha nước dừa', 'Nước cam',
    'Soda chanh', 'Nước suối', 'Lipton chanh', 'Nước dừa', 'Nước ngọt các loại'
);

INSERT INTO product_option_groups (name, option_type)
SELECT 'Nóng / Đá', 'temperature'
WHERE NOT EXISTS (SELECT 1 FROM product_option_groups WHERE option_type = 'temperature');
INSERT INTO product_option_groups (name, option_type)
SELECT 'Đá', 'ice'
WHERE NOT EXISTS (SELECT 1 FROM product_option_groups WHERE option_type = 'ice');
INSERT INTO product_option_groups (name, option_type)
SELECT 'Đường', 'sugar'
WHERE NOT EXISTS (SELECT 1 FROM product_option_groups WHERE option_type = 'sugar');
INSERT INTO product_option_groups (name, option_type)
SELECT 'Size', 'size'
WHERE NOT EXISTS (SELECT 1 FROM product_option_groups WHERE option_type = 'size');

INSERT INTO product_option_values (option_group_id, name, extra_price, is_default)
SELECT id, 'Đá', 0, 1 FROM product_option_groups WHERE option_type = 'temperature'
  AND NOT EXISTS (SELECT 1 FROM product_option_values v WHERE v.option_group_id = product_option_groups.id AND v.name = 'Đá');
INSERT INTO product_option_values (option_group_id, name, extra_price, is_default)
SELECT id, 'Nóng', 0, 0 FROM product_option_groups WHERE option_type = 'temperature'
  AND NOT EXISTS (SELECT 1 FROM product_option_values v WHERE v.option_group_id = product_option_groups.id AND v.name = 'Nóng');
INSERT INTO product_option_values (option_group_id, name, extra_price, is_default)
SELECT id, 'Thường', 0, 1 FROM product_option_groups WHERE option_type = 'ice'
  AND NOT EXISTS (SELECT 1 FROM product_option_values v WHERE v.option_group_id = product_option_groups.id AND v.name = 'Thường');
INSERT INTO product_option_values (option_group_id, name, extra_price, is_default)
SELECT id, 'Ít đá', 0, 0 FROM product_option_groups WHERE option_type = 'ice'
  AND NOT EXISTS (SELECT 1 FROM product_option_values v WHERE v.option_group_id = product_option_groups.id AND v.name = 'Ít đá');
INSERT INTO product_option_values (option_group_id, name, extra_price, is_default)
SELECT id, 'Không đá', 0, 0 FROM product_option_groups WHERE option_type = 'ice'
  AND NOT EXISTS (SELECT 1 FROM product_option_values v WHERE v.option_group_id = product_option_groups.id AND v.name = 'Không đá');
INSERT INTO product_option_values (option_group_id, name, extra_price, is_default)
SELECT id, 'Thường', 0, 1 FROM product_option_groups WHERE option_type = 'sugar'
  AND NOT EXISTS (SELECT 1 FROM product_option_values v WHERE v.option_group_id = product_option_groups.id AND v.name = 'Thường');
INSERT INTO product_option_values (option_group_id, name, extra_price, is_default)
SELECT id, 'Ít đường', 0, 0 FROM product_option_groups WHERE option_type = 'sugar'
  AND NOT EXISTS (SELECT 1 FROM product_option_values v WHERE v.option_group_id = product_option_groups.id AND v.name = 'Ít đường');
INSERT INTO product_option_values (option_group_id, name, extra_price, is_default)
SELECT id, 'Không đường', 0, 0 FROM product_option_groups WHERE option_type = 'sugar'
  AND NOT EXISTS (SELECT 1 FROM product_option_values v WHERE v.option_group_id = product_option_groups.id AND v.name = 'Không đường');
INSERT INTO product_option_values (option_group_id, name, extra_price, is_default)
SELECT id, 'S', 0, 0 FROM product_option_groups WHERE option_type = 'size'
  AND NOT EXISTS (SELECT 1 FROM product_option_values v WHERE v.option_group_id = product_option_groups.id AND v.name = 'S');
INSERT INTO product_option_values (option_group_id, name, extra_price, is_default)
SELECT id, 'M', 0, 1 FROM product_option_groups WHERE option_type = 'size'
  AND NOT EXISTS (SELECT 1 FROM product_option_values v WHERE v.option_group_id = product_option_groups.id AND v.name = 'M');
INSERT INTO product_option_values (option_group_id, name, extra_price, is_default)
SELECT id, 'L', 0, 0 FROM product_option_groups WHERE option_type = 'size'
  AND NOT EXISTS (SELECT 1 FROM product_option_values v WHERE v.option_group_id = product_option_groups.id AND v.name = 'L');

INSERT OR IGNORE INTO menu_item_option_groups (menu_item_id, option_group_id)
SELECT m.id, g.id FROM menu_items m CROSS JOIN product_option_groups g;
