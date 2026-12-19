-- All unit conversion definitions live in the database; the backend reads them at calculation time.
CREATE TABLE IF NOT EXISTS unit_conversions (
    id        INTEGER PRIMARY KEY AUTOINCREMENT,
    from_unit TEXT NOT NULL,
    to_unit   TEXT NOT NULL,
    factor    REAL NOT NULL CHECK (factor > 0),
    UNIQUE (from_unit, to_unit)
);

-- Metric unit relations (reverse direction is inferred by the calculator).
INSERT OR IGNORE INTO unit_conversions (from_unit, to_unit, factor) VALUES
('mg', 'g', 0.001),
('kg', 'g', 1000),
('l', 'ml', 1000);

-- Unit spelling aliases (stored as unit -> canonical unit).
INSERT OR IGNORE INTO unit_conversions (from_unit, to_unit, factor) VALUES
('gram', 'g', 1),
('grams', 'g', 1),
('gam', 'g', 1),
('gr', 'g', 1),
('kilogram', 'kg', 1),
('kilograms', 'kg', 1),
('kilogam', 'kg', 1),
('kilôgam', 'kg', 1),
('ký', 'kg', 1),
('kí', 'kg', 1),
('milliliter', 'ml', 1),
('milliliters', 'ml', 1),
('mililit', 'ml', 1),
('liter', 'l', 1),
('liters', 'l', 1),
('litre', 'l', 1),
('litres', 'l', 1),
('lit', 'l', 1),
('lít', 'l', 1),
('muỗng', 'thìa', 1),
('muỗngcanh', 'thìa', 1),
('muỗngcàphê', 'thìacàphê', 1),
('muỗngcafe', 'thìacàphê', 1);
