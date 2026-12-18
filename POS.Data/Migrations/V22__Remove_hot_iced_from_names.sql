-- Serve "Nóng / Đá" as an order option instead of baking it into product names.
UPDATE menu_items
SET name = TRIM(REPLACE(name, ' (nóng / đá)', ''))
WHERE name LIKE '% (nóng / đá)';

UPDATE daily_sales
SET item_name = TRIM(REPLACE(item_name, ' (nóng / đá)', ''))
WHERE item_name LIKE '% (nóng / đá)';

UPDATE notebook_recipes
SET title = TRIM(REPLACE(title, ' (nóng / đá)', ''))
WHERE title LIKE '% (nóng / đá)';
