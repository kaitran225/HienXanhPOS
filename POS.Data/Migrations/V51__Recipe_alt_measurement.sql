-- Optional alternate measurement for a recipe ingredient (e.g. 200 ml hoặc 2 quả).
ALTER TABLE recipe_ingredients ADD COLUMN alt_quantity REAL;
ALTER TABLE recipe_ingredients ADD COLUMN alt_unit TEXT;
