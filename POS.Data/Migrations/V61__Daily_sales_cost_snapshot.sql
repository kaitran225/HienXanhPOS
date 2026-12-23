-- Raw material cost snapshot captured when a manual sales-log line is saved.
ALTER TABLE daily_sales ADD COLUMN unit_cost REAL;
ALTER TABLE daily_sales ADD COLUMN raw_cost_total REAL;
ALTER TABLE daily_sales ADD COLUMN cost_status TEXT NOT NULL DEFAULT 'missing';
