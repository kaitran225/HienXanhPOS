-- Assign the existing milk ingredients to the "Sữa" group so cards show it.
UPDATE ingredients
SET category = 'Sữa'
WHERE name IN ('Sữa tươi', 'Sữa đặc')
  AND (category IS NULL OR TRIM(category) = '');
