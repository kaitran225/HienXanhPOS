ALTER TABLE order_details ADD COLUMN item_name TEXT NULL;
ALTER TABLE order_detail_options ADD COLUMN option_label TEXT NULL;
ALTER TABLE order_detail_options ADD COLUMN option_value_label TEXT NULL;
ALTER TABLE order_detail_options ADD COLUMN extra_price INTEGER NULL;
ALTER TABLE orders ADD COLUMN receipt_snapshot TEXT NULL;
