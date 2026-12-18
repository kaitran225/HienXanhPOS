-- Notebook modules: income/expense ledger, ingredient tracking, daily drink sales, recipes.

CREATE TABLE IF NOT EXISTS finance_entries (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    entry_date  TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    income      REAL NOT NULL DEFAULT 0,
    expense     REAL NOT NULL DEFAULT 0,
    note        TEXT,
    created_at  TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS ix_finance_entries_date ON finance_entries(entry_date);

CREATE TABLE IF NOT EXISTS ingredient_tracking (
    id              INTEGER PRIMARY KEY AUTOINCREMENT,
    purchase_date   TEXT,
    item_name       TEXT NOT NULL,
    unit            TEXT NOT NULL DEFAULT '',
    quantity        REAL NOT NULL DEFAULT 0,
    unit_price      REAL NOT NULL DEFAULT 0,
    total_price     REAL NOT NULL DEFAULT 0,
    production_date TEXT,
    expiry_date     TEXT,
    opened_date     TEXT,
    used_date       TEXT,
    finished_date   TEXT,
    use_reason      TEXT,
    supplier        TEXT,
    note            TEXT,
    created_at      TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS ix_ingredient_tracking_purchase ON ingredient_tracking(purchase_date);

CREATE TABLE IF NOT EXISTS daily_sales (
    id         INTEGER PRIMARY KEY AUTOINCREMENT,
    sale_date  TEXT NOT NULL,
    item_name  TEXT NOT NULL,
    quantity   INTEGER NOT NULL DEFAULT 0,
    unit_price REAL NOT NULL DEFAULT 0,
    note       TEXT,
    created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE(sale_date, item_name)
);
CREATE INDEX IF NOT EXISTS ix_daily_sales_date ON daily_sales(sale_date);

CREATE TABLE IF NOT EXISTS notebook_recipes (
    id           INTEGER PRIMARY KEY AUTOINCREMENT,
    title        TEXT NOT NULL,
    menu_item_id INTEGER REFERENCES menu_items(id),
    ingredients  TEXT NOT NULL DEFAULT '',
    steps        TEXT NOT NULL DEFAULT '',
    note         TEXT
);

-- Income / expense ledger (BẢNG KÊ THU/CHI)
INSERT INTO finance_entries (entry_date, description, income, expense, note) VALUES
('2026-12-01', 'Vốn tháng 12/2026', 5000000, 331454, 'Vốn 5.000.000; chi 331.454 (31/12)'),
('2026-12-09', 'Thu/chi ngày 09/12/2026', 169000, 2452000, 'Theo sổ tay'),
('2026-12-10', 'Thu/chi ngày 10/12/2026', 50000, 22000, 'Theo sổ tay'),
('2026-12-11', 'Thu/chi ngày 11/12/2026', 45000, 22000, 'Theo sổ tay'),
('2026-12-12', 'Thu/chi ngày 12/12/2026', 337000, 1288800, 'Theo sổ tay'),
('2026-12-13', 'Thu/chi ngày 13/12/2026', 82000, 156900, 'Theo sổ tay'),
('2026-12-14', 'Thu/chi ngày 14/12/2026', 55000, 185513, 'Theo sổ tay'),
('2026-12-15', 'Thu/chi ngày 15/12/2026', 60000, 0, 'Theo sổ tay'),
('2026-12-16', 'Thu/chi ngày 16/12/2026', 0, 356009, 'Theo sổ tay'),
('2026-12-17', 'Thu/chi ngày 17/12/2026', 70000, 96834, 'Theo sổ tay'),
('2026-09-30', 'Tổng chi tháng 9/2026', 0, 1144100, 'Theo sổ tay'),
('2026-10-31', 'Tổng chi tháng 10/2026', 0, 11580325, 'Theo sổ tay'),
('2026-11-30', 'Tổng chi tháng 11/2026', 0, 12418812, 'Theo sổ tay');

-- Ingredient purchase / usage tracking (Nguyên liệu)
INSERT INTO ingredient_tracking
(purchase_date, item_name, unit, quantity, unit_price, total_price, production_date, expiry_date, opened_date, used_date, finished_date, use_reason, supplier, note)
VALUES
('2026-12-09', 'Bột matcha', 'gói', 1, 190000, 190000, '2026-11-20', '2027-11-20', '2026-12-09', '2026-12-09', NULL, 'Pha chế', 'Tạp hóa Minh Anh', 'Theo sổ tay'),
('2026-12-09', 'Bột cacao', 'gói', 1, 125000, 125000, '2026-11-15', '2027-11-15', '2026-12-09', '2026-12-10', NULL, 'Pha chế', 'Tạp hóa Minh Anh', 'Theo sổ tay'),
('2026-12-09', 'Cà phê hạt', 'gói', 1, 180000, 180000, '2026-11-01', '2027-10-01', '2026-12-09', '2026-12-09', NULL, 'Pha chế', 'Tạp hóa Minh Anh', 'Theo sổ tay'),
('2026-12-09', 'Sữa đặc', 'lon', 2, 26000, 52000, NULL, '2027-06-01', '2026-12-09', '2026-12-09', '2026-12-12', 'Pha chế', 'Tạp hóa Minh Anh', 'Theo sổ tay'),
('2026-12-09', 'Sữa tươi', 'lít', 2, 32000, 64000, NULL, '2026-12-20', '2026-12-09', '2026-12-10', NULL, 'Pha chế', 'Tạp hóa Minh Anh', 'Sắp hết hạn'),
('2026-12-09', 'Đá viên', 'kg', 5, 8000, 40000, NULL, '2026-12-15', '2026-12-09', '2026-12-09', NULL, 'Pha chế', 'Đại lý đá', 'Theo sổ tay'),
('2026-12-10', 'Đường', 'kg', 1, 22000, 22000, NULL, '2027-05-01', '2026-12-10', '2026-12-10', NULL, 'Pha chế', 'Tạp hóa Minh Anh', 'Theo sổ tay'),
('2026-12-10', 'Kem béo', 'hộp', 1, 65000, 65000, NULL, '2027-03-01', '2026-12-10', '2026-12-10', NULL, 'Pha chế', 'Tạp hóa Minh Anh', 'Theo sổ tay'),
('2026-12-11', 'Trà Lipton', 'hộp', 1, 42000, 42000, NULL, '2027-08-01', '2026-12-11', '2026-12-11', NULL, 'Pha chế', 'Tạp hóa Minh Anh', 'Theo sổ tay'),
('2026-12-11', 'Soda', 'chai', 6, 10000, 60000, NULL, '2027-01-01', '2026-12-11', '2026-12-11', NULL, 'Pha chế', 'Tạp hóa Minh Anh', 'Theo sổ tay'),
('2026-12-12', 'Ly nhựa', 'cái', 100, 1000, 100000, NULL, NULL, '2026-12-12', '2026-12-12', NULL, 'Đóng gói', 'Tạp hóa Minh Anh', 'Theo sổ tay'),
('2026-12-12', 'Ống hút', 'gói', 1, 35000, 35000, NULL, NULL, '2026-12-12', '2026-12-12', NULL, 'Đóng gói', 'Tạp hóa Minh Anh', 'Theo sổ tay'),
('2026-12-13', 'Chanh tươi', 'kg', 1, 35000, 35000, NULL, '2026-12-18', '2026-12-13', '2026-12-13', NULL, 'Pha chế', 'Chợ đầu mối', 'Sắp hết hạn'),
('2026-12-14', 'Muối hồng', 'gói', 1, 28000, 28000, NULL, '2027-09-01', '2026-12-14', '2026-12-14', NULL, 'Pha chế', 'Tạp hóa Minh Anh', 'Theo sổ tay'),
('2026-12-15', 'Nước dừa', 'chai', 2, 25000, 50000, NULL, '2026-12-18', '2026-12-15', '2026-12-15', NULL, 'Pha chế', 'Tạp hóa Minh Anh', 'Sắp hết hạn'),
('2026-12-16', 'Sữa tươi', 'lít', 1, 32000, 32000, NULL, '2026-12-20', '2026-12-16', '2026-12-17', NULL, 'Pha chế', 'Tạp hóa Minh Anh', 'Sắp hết hạn'),
('2026-12-17', 'Bột matcha', 'gói', 1, 190000, 190000, '2026-12-01', '2027-12-01', '2026-12-17', '2026-12-17', NULL, 'Pha chế', 'Tạp hóa Minh Anh', 'Theo sổ tay');

-- Daily drink sales counts (Sổ bán hàng theo ngày)
INSERT INTO daily_sales (sale_date, item_name, quantity, unit_price, note) VALUES
('2026-12-09', 'Cà phê sữa (nóng / đá)', 2, 22000, 'Theo sổ tay'),
('2026-12-09', 'Cacao latte', 2, 25000, 'Theo sổ tay'),
('2026-12-09', 'Matcha latte', 2, 25000, 'Theo sổ tay'),
('2026-12-09', 'Soda chanh', 1, 25000, 'Theo sổ tay'),
('2026-12-10', 'Matcha latte', 2, 25000, 'Theo sổ tay'),
('2026-12-11', 'Matcha nước dừa', 1, 30000, 'Theo sổ tay'),
('2026-12-11', 'Nước ngọt các loại', 1, 15000, 'Theo sổ tay'),
('2026-12-12', 'Cà phê sữa (nóng / đá)', 2, 22000, 'Theo sổ tay'),
('2026-12-12', 'Matcha latte', 2, 25000, 'Theo sổ tay'),
('2026-12-12', 'Bạc xỉu', 2, 25000, 'Theo sổ tay'),
('2026-12-12', 'Cà phê muối', 1, 28000, 'Theo sổ tay'),
('2026-12-12', 'Cacao sữa đá', 2, 20000, 'Theo sổ tay'),
('2026-12-12', 'Matcha nước dừa', 2, 30000, 'Theo sổ tay'),
('2026-12-12', 'Nước cam', 2, 20000, 'Theo sổ tay'),
('2026-12-12', 'Soda chanh', 1, 25000, 'Theo sổ tay'),
('2026-12-13', 'Cà phê sữa (nóng / đá)', 1, 22000, 'Theo sổ tay'),
('2026-12-13', 'Matcha nước dừa', 2, 30000, 'Theo sổ tay'),
('2026-12-14', 'Matcha nước dừa', 1, 30000, 'Theo sổ tay'),
('2026-12-14', 'Soda chanh', 1, 25000, 'Theo sổ tay'),
('2026-12-15', 'Nước cam', 3, 20000, 'Theo sổ tay'),
('2026-12-17', 'Cà phê đen (nóng / đá)', 1, 20000, 'Theo sổ tay'),
('2026-12-17', 'Cà phê sữa (nóng / đá)', 1, 22000, 'Theo sổ tay'),
('2026-12-17', 'Cà phê muối', 1, 28000, 'Theo sổ tay');

-- Recipes (Công thức pha chế)
INSERT INTO notebook_recipes (title, menu_item_id, ingredients, steps, note) VALUES
('Cà phê đen (nóng / đá)', (SELECT id FROM menu_items WHERE name = 'Cà phê đen (nóng / đá)' LIMIT 1),
'Bột cà phê 15g
Nước sôi 92-95°C 60ml (nóng: 100-120ml)
Đá viên 200g (nếu uống đá)',
'Cho bột cà phê vào phin, rót 20ml nước sôi ủ 30 giây.
Thêm nước sôi, đợi cà phê nhỏ giọt.
Uống nóng hoặc thêm đá.', 'Theo sổ tay'),
('Cà phê sữa (nóng / đá)', (SELECT id FROM menu_items WHERE name = 'Cà phê sữa (nóng / đá)' LIMIT 1),
'Bột cà phê 15g
Nước sôi 92-95°C 60ml
Sữa đặc 15ml
Đá viên 200g',
'Pha cà phê phin như cà phê đen.
Cho sữa đặc vào ly, khuấy đều.
Thêm đá nếu uống đá, rót cà phê lên trên.', 'Theo sổ tay'),
('Bạc xỉu', (SELECT id FROM menu_items WHERE name = 'Bạc xỉu' LIMIT 1),
'Bột cà phê 15g
Nước sôi 92-95°C 60ml
Sữa đặc 15ml
Sữa tươi 30ml
Đá viên 200g',
'Pha cà phê phin, lấy nước cốt.
Cho sữa đặc + sữa tươi vào ly, khuấy tan.
Thêm đá, rót nước cà phê lên trên.', 'Theo sổ tay'),
('Cà phê muối', (SELECT id FROM menu_items WHERE name = 'Cà phê muối' LIMIT 1),
'Bột cà phê 15g
Nước sôi 92-95°C 60ml
Sữa đặc 15ml
Đá viên 200g
Kem béo 40ml
Muối hồng 1g',
'Pha cà phê với 60ml nước sôi.
Khuấy với sữa đặc, thêm đá.
Đánh kem béo với muối hồng.
Rót kem lên mặt, rắc bột cacao trang trí.', 'Theo sổ tay'),
('Cà phê sữa tươi', (SELECT id FROM menu_items WHERE name = 'Cà phê sữa tươi' LIMIT 1),
'Bột cà phê 15g
Nước sôi 92-95°C 60ml
Sữa tươi 100ml
Sữa đặc 15ml
Đá viên 200g',
'Pha cà phê phin, lấy nước cốt.
Khuấy sữa đặc + sữa tươi cho tan.
Thêm đá, rót cà phê lên trên.', 'Theo sổ tay'),
('Cacao sữa đá', (SELECT id FROM menu_items WHERE name = 'Cacao sữa đá' LIMIT 1),
'Bột cacao 8g
Nước sôi 85-90°C 50ml
Sữa đặc 15ml
Sữa tươi 80ml
Đá viên 200g',
'Bột cacao + sữa đặc + nước nóng, khuấy đều.
Thêm sữa tươi, khuấy đều.
Thêm đá vào ly, rót hỗn hợp cacao lên.', 'Theo sổ tay'),
('Cacao latte', (SELECT id FROM menu_items WHERE name = 'Cacao latte' LIMIT 1),
'Bột cacao 5g
Nước sôi 85-90°C 50ml
Sữa đặc 20ml
Sữa tươi 80ml
Đá viên 200g',
'Bột cacao + nước sôi, khuấy đều.
Sữa đặc + sữa tươi, khuấy đều.
Cho đá vào ly, rót sữa vào rồi rót cacao lên trên.', 'Theo sổ tay'),
('Matcha latte', (SELECT id FROM menu_items WHERE name = 'Matcha latte' LIMIT 1),
'Bột matcha 2,5g
Nước sôi 80°C 30ml
Sữa đặc 20ml
Sữa tươi 80ml
Đá viên 200g',
'Bột matcha + nước sôi, khuấy tan.
Sữa đặc + sữa tươi, khuấy đều.
Thêm đá đầy ly, rót sữa vào rồi rót matcha lên trên.', 'Theo sổ tay'),
('Matcha nước dừa', (SELECT id FROM menu_items WHERE name = 'Matcha nước dừa' LIMIT 1),
'Bột matcha 3,5g
Nước sôi 75-80°C 40ml
Nước dừa 150ml
Đường 20ml
Đá viên 200g',
'Bột matcha + nước nóng + đường, khuấy tan.
Rót nước dừa ra ly, thêm đá.
Rót hỗn hợp matcha lên trên.', 'Theo sổ tay'),
('Nước cam', (SELECT id FROM menu_items WHERE name = 'Nước cam' LIMIT 1),
'Nước cam 150ml
Đường 20ml
Đá viên 200g',
'Khuấy tan đường với nước cam.
Thêm đá, khuấy đều và thưởng thức.', 'Theo sổ tay'),
('Soda chanh', (SELECT id FROM menu_items WHERE name = 'Soda chanh' LIMIT 1),
'Soda 1 chai
Chanh tươi 1 quả
Đường 4 thìa
Đá viên 200g',
'Vắt chanh, khuấy tan với đường.
Thêm đá vào ly.
Rót soda từ từ, khuấy nhẹ.', 'Theo sổ tay'),
('Nước suối', (SELECT id FROM menu_items WHERE name = 'Nước suối' LIMIT 1),
'Nước suối 1 chai
Đá viên (tuỳ chọn)',
'Rót nước suối ra ly.
Thêm đá nếu dùng đá.', 'Theo sổ tay'),
('Lipton chanh', (SELECT id FROM menu_items WHERE name = 'Lipton chanh' LIMIT 1),
'Trà Lipton 1 gói
Nước sôi 150ml
Chanh tươi 1/2 quả
Đường 20ml
Đá viên 200g',
'Hãm trà Lipton với nước sôi 3-5 phút.
Thêm đường, nước cốt chanh, khuấy đều.
Thêm đá, rót trà ra ly.', 'Theo sổ tay'),
('Nước dừa', (SELECT id FROM menu_items WHERE name = 'Nước dừa' LIMIT 1),
'Nước dừa 150ml
Đá viên 200g',
'Rót nước dừa ra ly.
Thêm đá và thưởng thức.', 'Theo sổ tay'),
('Nước ngọt các loại', (SELECT id FROM menu_items WHERE name = 'Nước ngọt các loại' LIMIT 1),
'Nước ngọt lon/chai 1
Đá viên 200g',
'Rót nước ngọt ra ly.
Thêm đá và thưởng thức.', 'Theo sổ tay');
