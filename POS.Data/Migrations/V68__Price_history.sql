-- Price change history for menu item prices and option extras.
CREATE TABLE IF NOT EXISTS price_history (
    id            INTEGER PRIMARY KEY AUTOINCREMENT,
    entity_type   TEXT NOT NULL,
    entity_id     INTEGER NOT NULL,
    entity_name   TEXT,
    field         TEXT NOT NULL,
    old_value     REAL,
    new_value     REAL,
    changed_by    TEXT NOT NULL,
    changed_at    TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    reason        TEXT
);

CREATE INDEX IF NOT EXISTS ix_price_history_entity ON price_history(entity_type, entity_id);
CREATE INDEX IF NOT EXISTS ix_price_history_changed_at ON price_history(changed_at);

-- Seed a baseline row for every current price so the history page is useful immediately.
INSERT INTO price_history (entity_type, entity_id, entity_name, field, old_value, new_value, changed_by, reason)
SELECT 'menu_item', id, name, 'sell_price', NULL, sell_price, 'system', 'Khởi tạo'
FROM menu_items;

INSERT INTO price_history (entity_type, entity_id, entity_name, field, old_value, new_value, changed_by, reason)
SELECT 'menu_item', id, name, 'cost_override', NULL, cost_override, 'system', 'Khởi tạo'
FROM menu_items
WHERE cost_override IS NOT NULL;

INSERT INTO price_history (entity_type, entity_id, entity_name, field, old_value, new_value, changed_by, reason)
SELECT 'option_value', id, name, 'extra_price', NULL, extra_price, 'system', 'Khởi tạo'
FROM product_option_values
WHERE extra_price IS NOT NULL;
