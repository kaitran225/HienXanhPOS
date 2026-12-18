-- Replace the café menu with the HienXanh poster menu (4 categories, 12 drinks).
-- Old menu rows and their recipes/options/order history are cleared first so
-- foreign-key references cannot block the reset.

DELETE FROM order_detail_options;
DELETE FROM order_details;
DELETE FROM refunds;
DELETE FROM orders;
DELETE FROM drink_recipes;
DELETE FROM combo_items;
DELETE FROM combo_menu_items;
DELETE FROM menu_item_discount;
DELETE FROM menu_item_option_groups;
DELETE FROM menu_items;
DELETE FROM categories;
DELETE FROM sqlite_sequence WHERE name IN ('categories', 'menu_items');

INSERT INTO categories (name) VALUES
  ('cà phê'),
  ('cacao'),
  ('matcha'),
  ('thức uống khác');

-- cà phê
INSERT INTO menu_items (name, sell_price, capital_price, quantity, category_id, reorder_level)
SELECT 'Cà phê đen (nóng / đá)', 20000, 8000, 100, id, 10 FROM categories WHERE name = 'cà phê' LIMIT 1;
INSERT INTO menu_items (name, sell_price, capital_price, quantity, category_id, reorder_level)
SELECT 'Cà phê sữa (nóng / đá)', 22000, 9000, 100, id, 10 FROM categories WHERE name = 'cà phê' LIMIT 1;
INSERT INTO menu_items (name, sell_price, capital_price, quantity, category_id, reorder_level)
SELECT 'Bạc xỉu', 25000, 10000, 100, id, 10 FROM categories WHERE name = 'cà phê' LIMIT 1;
INSERT INTO menu_items (name, sell_price, capital_price, quantity, category_id, reorder_level)
SELECT 'Cà phê muối', 28000, 11000, 100, id, 10 FROM categories WHERE name = 'cà phê' LIMIT 1;
INSERT INTO menu_items (name, sell_price, capital_price, quantity, category_id, reorder_level)
SELECT 'Cà phê sữa tươi', 25000, 10000, 100, id, 10 FROM categories WHERE name = 'cà phê' LIMIT 1;

-- cacao
INSERT INTO menu_items (name, sell_price, capital_price, quantity, category_id, reorder_level)
SELECT 'Cacao sữa đá', 20000, 8000, 100, id, 10 FROM categories WHERE name = 'cacao' LIMIT 1;
INSERT INTO menu_items (name, sell_price, capital_price, quantity, category_id, reorder_level)
SELECT 'Cacao latte', 25000, 10000, 100, id, 10 FROM categories WHERE name = 'cacao' LIMIT 1;

-- matcha
INSERT INTO menu_items (name, sell_price, capital_price, quantity, category_id, reorder_level)
SELECT 'Matcha latte', 25000, 10000, 100, id, 10 FROM categories WHERE name = 'matcha' LIMIT 1;
INSERT INTO menu_items (name, sell_price, capital_price, quantity, category_id, reorder_level)
SELECT 'Matcha nước dừa', 30000, 12000, 100, id, 10 FROM categories WHERE name = 'matcha' LIMIT 1;

-- thức uống khác
INSERT INTO menu_items (name, sell_price, capital_price, quantity, category_id, reorder_level)
SELECT 'Nước cam', 20000, 8000, 100, id, 10 FROM categories WHERE name = 'thức uống khác' LIMIT 1;
INSERT INTO menu_items (name, sell_price, capital_price, quantity, category_id, reorder_level)
SELECT 'Soda chanh', 25000, 10000, 100, id, 10 FROM categories WHERE name = 'thức uống khác' LIMIT 1;
INSERT INTO menu_items (name, sell_price, capital_price, quantity, category_id, reorder_level)
SELECT 'Nước suối', 10000, 4000, 100, id, 10 FROM categories WHERE name = 'thức uống khác' LIMIT 1;
