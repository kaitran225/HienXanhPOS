// Ingredient detail modal, search filters and purchase total sync.

function openModal(modal) {
  if (!modal) return;
  modal.classList.add('open');
  document.body.classList.add('modal-open');
  setTimeout(() => modal.querySelector('input:not([type="hidden"])')?.focus(), 0);
}

function closeModals() {
  document.querySelectorAll('.modal-root.open').forEach((modal) => modal.classList.remove('open'));
  document.body.classList.remove('modal-open');
}

function filterList(input, listSelector) {
  if (!input) return;
  const list = document.querySelector(listSelector);
  if (!list) return;
  const q = input.value.trim().toLocaleLowerCase();
  list.querySelectorAll('[data-search]').forEach((row) => {
    row.hidden = q.length > 0 && !String(row.dataset.search || '').toLocaleLowerCase().includes(q);
  });
}

document.addEventListener('click', (event) => {
  const open = event.target.closest('[data-action="open-modal"]');
  if (open) {
    openModal(document.getElementById(open.dataset.target || ''));
    return;
  }
  if (event.target.closest('[data-action="close-modal"]')) closeModals();
});

document.addEventListener('keydown', (event) => {
  if (event.key === 'Escape') closeModals();
});

document.querySelector('#ing-cat-search')?.addEventListener('input', (e) => filterList(e.target, '#ingredient-catalog-list'));
document.querySelector('#ing-import-search')?.addEventListener('input', (e) => filterList(e.target, '#ingredients-list'));

const totalInput = document.querySelector('#total-price');
const qtyInput = document.querySelector('#qty');
const priceInput = document.querySelector('#unit-price');
if (totalInput && qtyInput && priceInput) {
  totalInput.addEventListener('input', () => { totalInput.dataset.touched = '1'; });
  const syncTotal = () => {
    if (totalInput.dataset.touched === '1') return;
    totalInput.value = String((Number(qtyInput.value) || 0) * (Number(priceInput.value) || 0));
  };
  qtyInput.addEventListener('input', syncTotal);
  priceInput.addEventListener('input', syncTotal);
}

const importNameInput = document.querySelector('#item-name');
const importUnitSelect = document.querySelector('#unit');
const importNameList = document.querySelector('#ingredient-name-list');
if (importNameInput && importUnitSelect) {
  importNameInput.addEventListener('change', () => {
    const picked = importNameInput.value.trim().toLocaleLowerCase();
    const match = Array.from(importNameList?.options || []).find((o) => o.value.toLocaleLowerCase() === picked);
    const unit = match?.textContent?.trim();
    if (!unit) return;
    if (Array.from(importUnitSelect.options).some((o) => o.value === unit)) importUnitSelect.value = unit;
  });
}
