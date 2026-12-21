-- Distinguish owner capital contributions from operating income.
ALTER TABLE finance_entries ADD COLUMN entry_kind TEXT NOT NULL DEFAULT 'normal';
UPDATE finance_entries
SET entry_kind = 'capital'
WHERE income > 0 AND (
  lower(description) LIKE '%vốn%' OR lower(description) LIKE '%von%' OR
  lower(description) LIKE '%góp%' OR lower(description) LIKE '%gop%'
);
