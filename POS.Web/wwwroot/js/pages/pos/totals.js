export function computeTotals(lines, taxRate = 0) {
  const subtotal = lines.reduce((sum, line) => sum + line.unitPrice * line.qty, 0);
  const tax = Math.round(subtotal * Number(taxRate || 0) * 100) / 100;
  const grand = Math.max(0, Math.round((subtotal + tax) * 100) / 100);
  const qty = lines.reduce((sum, line) => sum + line.qty, 0);
  return { subtotal, tax, grand, qty };
}
