-- Customer contact columns and the order -> customer link (restored for fresh databases).

ALTER TABLE customer ADD COLUMN email TEXT;
ALTER TABLE customer ADD COLUMN address TEXT;
ALTER TABLE orders ADD COLUMN customer_id INTEGER REFERENCES customer(id);
