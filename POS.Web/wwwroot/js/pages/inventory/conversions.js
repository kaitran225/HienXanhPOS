// Ingredient conversions modal, dynamic rows, search filters and total sync.

function renumber(container) {
  container.querySelectorAll('.conversion-row').forEach((row, index) => {
    const inputs = row.querySelectorAll('input');
    if (inputs[0]) inputs[0].name = `Conversions[${index}].FromUnit`;
    if (inputs[1]) inputs[1].name = `Conversions[${index}].Factor`;
    if (inputs[2]) inputs[2].name = `Conversions[${index}].ToUnit`;
  });
}

function openModal(modal) {
  if (!modal) return;
  modal.classList.add('open');
  document.body.classList.add('modal-open');
  setTimeout(() => modal.querySelector('.conversion-row input')?.focus(), 0);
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
  const open = event.target.closest('[data-action="open-modal"], [data-action="open-conv"]');
  if (open) {
    openModal(document.getElementById(open.dataset.target || ''));
    return;
  }
  if (event.target.closest('[data-action="close-conv"]')) {
    closeModals();
    return;
  }
  const add = event.target.closest('[data-action="conv-add"]');
  if (add) {
    const form = add.closest('form');
    const container = form?.querySelector('.conversion-rows');
    if (!container) return;
    const template = container.querySelector('.conversion-row');
    if (template) {
      const clone = template.cloneNode(true);
      const inputs = clone.querySelectorAll('input');
      if (inputs[0]) inputs[0].value = '';
      if (inputs[1]) inputs[1].value = '1';
      if (inputs[2]) inputs[2].value = form.dataset.unit || '';
      container.appendChild(clone);
      renumber(container);
      inputs[0]?.focus();
    }
    return;
  }
  const remove = event.target.closest('[data-action="conv-remove"]');
  if (remove) {
    const container = remove.closest('.conversion-rows');
    const row = remove.closest('.conversion-row');
    if (row && container && container.querySelectorAll('.conversion-row').length > 1) {
      row.remove();
      renumber(container);
    }
  }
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
