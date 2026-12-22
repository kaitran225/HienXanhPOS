-- Link auto-posted ingredient purchases to finance entries without duplicates.
ALTER TABLE finance_entries ADD COLUMN expense_kind TEXT NOT NULL DEFAULT 'other';
ALTER TABLE finance_entries ADD COLUMN ingredient_entry_id INTEGER;
CREATE UNIQUE INDEX IF NOT EXISTS idx_finance_entries_ingredient_entry
  ON finance_entries(ingredient_entry_id) WHERE ingredient_entry_id IS NOT NULL;
