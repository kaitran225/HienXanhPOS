export function computeTotals(lines, taxRate = 0, couponPercentage = 0) {
  const subtotal = lines.reduce((sum, line) => sum + line.unitPrice * line.qty, 0);
  const pct = Math.max(0, Math.min(100, Number(couponPercentage || 0)));
  const discount = pct > 0 ? Math.min(subtotal, Math.round(subtotal * pct / 100)) : 0;
  const taxable = Math.max(0, subtotal - discount);
  const tax = Math.round(taxable * Number(taxRate || 0) * 100) / 100;
  const grand = Math.max(0, Math.round((taxable + tax) * 100) / 100);
  const qty = lines.reduce((sum, line) => sum + line.qty, 0);
  return { subtotal, discount, tax, grand, qty };
}
