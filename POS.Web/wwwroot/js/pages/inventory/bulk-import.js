import { enhanceIngredientCombo } from './ingredient-combo.js';
// Bulk ingredient import: add/remove independent rows, auto-fill unit and total.
const rows = document.querySelector('#bulk-import-rows');
const template = document.querySelector('#bulk-row-template');
const datalist = document.querySelector('#bulk-ingredient-list');

function reindexBulk() {
  if (!rows) return;
  rows.querySelectorAll('.bulk-import-row').forEach((row, index) => {
    row.querySelectorAll('[name^="BulkRows["]').forEach((field) => {
      field.name = field.name.replace(/BulkRows\[\d+\]/, `BulkRows[${index}]`);
    });
  });
}
function syncRowTotal(row) {
  const qty = row.querySelector('[data-bulk-qty]');
  const price = row.querySelector('[data-bulk-price]');
  const total = row.querySelector('[data-bulk-total]');
  if (!qty || !price || !total) return;
  if (total.dataset.touched === '1') return;
  total.value = String(Math.round((Number(qty.value) || 0) * (Number(price.value) || 0)));
}
document.addEventListener('click', (event) => {
  const add = event.target.closest('[data-action="add-bulk-row"]');
  if (add && rows && template) {
    const row = template.content.firstElementChild.cloneNode(true);
    row.innerHTML = row.innerHTML.replaceAll('__index__', String(rows.querySelectorAll('.bulk-import-row').length));
    rows.appendChild(row);
    reindexBulk();
    enhanceIngredientCombo(row.querySelector('[data-bulk-name]'), 'bulk-ingredient-list');
    row.querySelector('[data-bulk-name]')?.focus();
    return;
  }
  const remove = event.target.closest('[data-action="remove-bulk-row"]');
  if (remove) {
    const row = remove.closest('.bulk-import-row');
    const list = row?.parentElement;
    if (list && list.querySelectorAll('.bulk-import-row').length > 1) {
      row.remove();
      reindexBulk();
    }
  }
});
document.addEventListener('input', (event) => {
  const target = event.target;
  if (target.closest('#bulk-import-rows')) {
    if (target.matches('[data-bulk-total]')) target.dataset.touched = '1';
    else if (target.matches('[data-bulk-qty], [data-bulk-price]')) syncRowTotal(target.closest('.bulk-import-row'));
  }
});
document.addEventListener('change', (event) => {
  const nameInput = event.target.closest?.('[data-bulk-name]');
  if (!nameInput) return;
  const picked = nameInput.value.trim().toLocaleLowerCase();
  const match = Array.from(datalist?.options || []).find((o) => o.value.toLocaleLowerCase() === picked);
  const row = nameInput.closest('.bulk-import-row');
  const unit = row?.querySelector('[data-bulk-unit]');
  if (match && unit) {
    const value = match.dataset.unit || match.textContent?.trim();
    if (value && Array.from(unit.options).some((o) => o.value === value)) unit.value = value;
  }
});
rows?.querySelectorAll('[data-bulk-name]').forEach((input) => enhanceIngredientCombo(input, 'bulk-ingredient-list'));
reindexBulk();
