-- Remove duplicated detailed finance rows caused by V54 pattern mismatch; keep earliest exact row per key.
DELETE FROM finance_entries
WHERE note LIKE '%Bảng kê chi phí %'
  AND id NOT IN (
    SELECT MIN(id) FROM finance_entries
    WHERE note LIKE '%Bảng kê chi phí %'
    GROUP BY entry_date, description, income, expense, note
  );
