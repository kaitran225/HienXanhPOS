// Add/remove menu items while editing a saved POS order.
const linesBox = document.querySelector('#order-edit-lines');
const itemSelect = document.querySelector('#order-add-item');
const qtyInput = document.querySelector('#order-add-qty');
const priceInput = document.querySelector('#order-add-price');
const addBtn = document.querySelector('#order-add-item-btn');
const template = document.querySelector('#order-new-line-template');
function reindexOrderLines() {
  if (!linesBox) return;
  Array.from(linesBox.querySelectorAll('[data-order-line], .data-row')).forEach((row, index) => {
    row.querySelectorAll('[name^="lines["]').forEach((field) => {
      field.name = field.name.replace(/^lines\[\d+\]/, `lines[${index}]`);
    });
  });
}
itemSelect?.addEventListener('change', () => {
  const opt = itemSelect.selectedOptions[0];
  if (priceInput && opt?.dataset.price) priceInput.value = opt.dataset.price;
});
addBtn?.addEventListener('click', () => {
  if (!linesBox || !template) return;
  const opt = itemSelect?.selectedOptions[0];
  if (!opt?.value) { window.hxToast?.('Chọn món cần thêm.', 'warn'); return; }
  const qty = Math.max(1, Math.trunc(Number(qtyInput?.value) || 1));
  const price = Math.max(0, Number(priceInput?.value) || Number(opt.dataset.price) || 0);
  const index = Array.from(linesBox.querySelectorAll('[data-order-line], .data-row')).length;
  const row = template.content.firstElementChild.cloneNode(true);
  row.innerHTML = row.innerHTML.replaceAll('__index__', String(index));
  row.querySelector('input[name$=".MenuItemId"]').value = opt.value;
  row.querySelector('.order-new-line-name').textContent = opt.dataset.name || opt.textContent.trim();
  row.querySelector('input[name$=".Quantity"]').value = String(qty);
  row.querySelector('input[name$=".UnitPrice"]').value = String(price);
  linesBox.appendChild(row);
  if (itemSelect) itemSelect.value = '';
  if (qtyInput) qtyInput.value = '1';
  if (priceInput) priceInput.value = '';
  reindexOrderLines();
});
linesBox?.addEventListener('click', (event) => {
  const remove = event.target.closest('[data-remove-new-line]');
  if (!remove) return;
  remove.closest('[data-order-line]')?.remove();
  reindexOrderLines();
});
