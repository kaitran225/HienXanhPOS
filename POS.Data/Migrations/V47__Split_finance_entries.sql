-- Split legacy finance rows that stored both income and expense into separate entries.
INSERT INTO finance_entries (entry_date, description, income, expense, note)
SELECT entry_date, description, 0, expense, note
FROM finance_entries
WHERE income > 0 AND expense > 0;
UPDATE finance_entries SET expense = 0 WHERE income > 0 AND expense > 0;
