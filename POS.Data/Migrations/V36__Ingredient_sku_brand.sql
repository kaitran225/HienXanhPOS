-- Add SKU and brand metadata to the ingredient catalog.
ALTER TABLE ingredients ADD COLUMN sku TEXT;
ALTER TABLE ingredients ADD COLUMN brand TEXT;

CREATE UNIQUE INDEX IF NOT EXISTS ux_ingredients_sku
    ON ingredients(sku COLLATE NOCASE)
    WHERE sku IS NOT NULL AND TRIM(sku) <> '';
