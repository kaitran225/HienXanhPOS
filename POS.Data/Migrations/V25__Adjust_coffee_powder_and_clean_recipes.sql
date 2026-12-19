-- Coffee powder dose 15 g -> 20 g in all coffee recipes; keep recipe text aligned
-- with the ingredient links and remove stale boiled-water lines.
UPDATE recipe_ingredients
SET quantity = 20
WHERE ingredient_id IN (SELECT id FROM ingredients WHERE name = 'Bột cà phê')
  AND quantity = 15
  AND unit = 'g';

UPDATE notebook_recipes
SET ingredients = replace(ingredients, 'Bột cà phê 15g', 'Bột cà phê 20g')
WHERE ingredients LIKE '%Bột cà phê 15g%';

UPDATE notebook_recipes
SET ingredients = replace(ingredients, 'Nước sôi 92-95°C 60ml (nóng: 100-120ml)' || char(10), '')
WHERE ingredients LIKE '%Nước sôi 92-95°C 60ml (nóng: 100-120ml)%';

UPDATE notebook_recipes
SET ingredients = replace(ingredients, 'Nước sôi 92-95°C 60ml' || char(10), '')
WHERE ingredients LIKE '%Nước sôi 92-95°C 60ml%';

UPDATE notebook_recipes
SET ingredients = replace(ingredients, 'Nước sôi 85-90°C 50ml' || char(10), '')
WHERE ingredients LIKE '%Nước sôi 85-90°C 50ml%';

UPDATE notebook_recipes
SET ingredients = replace(ingredients, 'Nước sôi 80°C 30ml' || char(10), '')
WHERE ingredients LIKE '%Nước sôi 80°C 30ml%';

UPDATE notebook_recipes
SET ingredients = replace(ingredients, 'Nước sôi 75-80°C 40ml' || char(10), '')
WHERE ingredients LIKE '%Nước sôi 75-80°C 40ml%';

UPDATE notebook_recipes
SET ingredients = replace(ingredients, 'Nước sôi 150ml' || char(10), '')
WHERE ingredients LIKE '%Nước sôi 150ml%';
