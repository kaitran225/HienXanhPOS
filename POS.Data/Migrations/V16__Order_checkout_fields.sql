-- Checkout breakdown stored on the order so receipts, reports and the web/mobile
-- surfaces can show the same numbers the desktop checkout calculated.

ALTER TABLE orders ADD COLUMN subtotal REAL NOT NULL DEFAULT 0;
ALTER TABLE orders ADD COLUMN discount_amount REAL NOT NULL DEFAULT 0;
ALTER TABLE orders ADD COLUMN tax_amount REAL NOT NULL DEFAULT 0;
ALTER TABLE orders ADD COLUMN payment_method TEXT NOT NULL DEFAULT 'Cash';
ALTER TABLE orders ADD COLUMN amount_paid REAL NOT NULL DEFAULT 0;
ALTER TABLE orders ADD COLUMN change_amount REAL NOT NULL DEFAULT 0;
ALTER TABLE orders ADD COLUMN points_redeemed INTEGER NOT NULL DEFAULT 0;
ALTER TABLE orders ADD COLUMN coupon_code TEXT;
