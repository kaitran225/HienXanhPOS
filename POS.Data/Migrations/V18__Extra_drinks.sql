-- Add extra drinks to the poster menu.

INSERT INTO menu_items (name, sell_price, capital_price, quantity, category_id, reorder_level)
SELECT 'Lipton chanh', 20000, 8000, 100, id, 10 FROM categories WHERE name = 'thức uống khác' LIMIT 1;

INSERT INTO menu_items (name, sell_price, capital_price, quantity, category_id, reorder_level)
SELECT 'Nước dứa', 20000, 8000, 100, id, 10 FROM categories WHERE name = 'thức uống khác' LIMIT 1;

INSERT INTO menu_items (name, sell_price, capital_price, quantity, category_id, reorder_level)
SELECT 'Nước ngọt các loại', 15000, 7000, 100, id, 10 FROM categories WHERE name = 'thức uống khác' LIMIT 1;
