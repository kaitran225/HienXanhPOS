-- Remove the legacy one-off ice purchase; daily 25 kg / 22,000 VND entries replaced it.
DELETE FROM ingredient_tracking
WHERE item_name = 'Đá viên'
  AND purchase_date = '2026-12-09'
  AND quantity = 5
  AND total_price = 40000;
