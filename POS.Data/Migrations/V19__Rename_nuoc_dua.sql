-- Correct the coconut water item name (was pineapple juice).

UPDATE menu_items
SET name = 'Nước dừa'
WHERE name = 'Nước dứa';
