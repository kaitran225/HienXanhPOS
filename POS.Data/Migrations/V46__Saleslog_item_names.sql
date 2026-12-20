-- Align manual sales log item names with the current menu items.
UPDATE daily_sales SET item_name = 'Cà phê đen đá' WHERE item_name = 'Cà phê đen';
UPDATE daily_sales SET item_name = 'Cà phê sữa đá' WHERE item_name = 'Cà phê sữa';
UPDATE daily_sales SET item_name = 'Cà phê kem muối' WHERE item_name = 'Cà phê muối';
