ALTER TABLE orders ADD COLUMN client_request_id TEXT NULL;
ALTER TABLE orders ADD COLUMN request_fingerprint TEXT NULL;
CREATE UNIQUE INDEX UX_orders_client_request_id ON orders(client_request_id) WHERE client_request_id IS NOT NULL;
