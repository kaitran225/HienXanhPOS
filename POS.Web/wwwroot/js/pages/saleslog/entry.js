// Sales log entry: choosing a menu item fills its current selling price and cost preview.
const itemSelect = document.querySelector('#s-item');
const priceInput = document.querySelector('#s-price');
const qtyInput = document.querySelector('#s-qty');
const unitCostEl = document.querySelector('[data-sales-unit-cost]');
const rawCostEl = document.querySelector('[data-sales-raw-cost]');
const profitEl = document.querySelector('[data-sales-profit]');
const missingCostEl = document.querySelector('[data-sales-cost-warning]');
const numberFormat = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
const money = (value) => `${numberFormat.format(Math.round(Number(value) || 0))} ₫`;
function selectedCost() {
  const option = itemSelect?.selectedOptions[0];
  const value = option?.dataset.cost;
  if (value === undefined || value === '') return null;
  const parsed = Number(value);
  return Number.isFinite(parsed) ? parsed : null;
}
function updateCostPreview() {
  if (!unitCostEl || !rawCostEl || !profitEl) return;
  const cost = selectedCost();
  const qty = Math.max(0, Number(qtyInput?.value) || 0);
  const price = Number(priceInput?.value) || 0;
  if (cost === null) {
    unitCostEl.textContent = '—';
    rawCostEl.textContent = '—';
    profitEl.textContent = '—';
    if (missingCostEl) missingCostEl.hidden = false;
    return;
  }
  const rawCost = cost * qty;
  unitCostEl.textContent = money(cost);
  rawCostEl.textContent = money(rawCost);
  profitEl.textContent = money(qty * price - rawCost);
  if (missingCostEl) missingCostEl.hidden = true;
}
itemSelect?.addEventListener('change', () => {
  const option = itemSelect.selectedOptions[0];
  const price = option?.dataset.price;
  if (priceInput && price !== undefined && price !== '') priceInput.value = price;
  updateCostPreview();
});
qtyInput?.addEventListener('input', updateCostPreview);
priceInput?.addEventListener('input', updateCostPreview);
updateCostPreview();
