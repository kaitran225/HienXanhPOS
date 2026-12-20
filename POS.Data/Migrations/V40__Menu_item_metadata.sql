-- Menu item metadata for richer menus, search and storefront/self-order display.
ALTER TABLE menu_items ADD COLUMN description TEXT;
ALTER TABLE menu_items ADD COLUMN english_name TEXT;
ALTER TABLE menu_items ADD COLUMN code TEXT;
ALTER TABLE menu_items ADD COLUMN barcode TEXT;
ALTER TABLE menu_items ADD COLUMN is_featured INTEGER NOT NULL DEFAULT 0;
ALTER TABLE menu_items ADD COLUMN is_available INTEGER NOT NULL DEFAULT 1;

CREATE UNIQUE INDEX IF NOT EXISTS ux_menu_items_code
    ON menu_items(code COLLATE NOCASE)
    WHERE code IS NOT NULL AND TRIM(code) <> '';
