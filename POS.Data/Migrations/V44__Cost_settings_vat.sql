-- VAT configuration persisted with the editable cost settings.
ALTER TABLE cost_settings ADD COLUMN vat_name TEXT NOT NULL DEFAULT 'VAT';
ALTER TABLE cost_settings ADD COLUMN vat_rate REAL NOT NULL DEFAULT 0.1;
