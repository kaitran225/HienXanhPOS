-- Keep the latest exact detailed finance row per date/description/note (drops legacy truncated duplicates).
DELETE FROM finance_entries
WHERE note LIKE '%Bảng kê chi phí %'
  AND id NOT IN (
    SELECT MAX(id) FROM finance_entries
    WHERE note LIKE '%Bảng kê chi phí %'
    GROUP BY entry_date, description, note
  );
