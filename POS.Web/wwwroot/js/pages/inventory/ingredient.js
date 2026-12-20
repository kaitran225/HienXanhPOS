// Ingredient detail modal, search filters, packaging sub-unit conversion and total sync.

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

const UNIT_RANKS = {
  mg: 0, g: 0, kg: 0, ml: 0, l: 0,
  'thìa': 1,
  'gói': 2, 'cái': 2, 'quả': 2,
  'hộp': 3, 'lon': 3, 'chai': 3,
  'thùng': 4
};

function syncSubunit(form) {
  if (!form) return;
  const unitSelect = form.querySelector('[data-unit-select]');
  const wrap = form.querySelector('.subunit-field');
  if (!unitSelect || !wrap) return;
  const unit = (unitSelect.value || '').trim().toLocaleLowerCase();
  const rank = UNIT_RANKS[unit];
  const packaging = rank !== undefined && rank > 0;
  const subSelect = wrap.querySelector('select');
  const subFactor = wrap.querySelector('input');
  wrap.hidden = !packaging;
  if (subSelect) {
    for (const opt of subSelect.options) {
      if (!opt.value) { opt.disabled = false; opt.hidden = false; continue; }
      const value = opt.value.toLocaleLowerCase();
      const optRank = UNIT_RANKS[value];
      const allowed = packaging && optRank !== undefined && value !== unit && (optRank === 0 || optRank < rank);
      opt.disabled = !allowed;
      opt.hidden = !allowed;
    }
    if (packaging) {
      const current = subSelect.selectedOptions[0];
      if (!current || current.disabled) {
        const first = Array.from(subSelect.options).find((o) => o.value && !o.disabled);
        if (first) subSelect.value = first.value;
      }
    } else {
      subSelect.value = '';
    }
    subSelect.required = packaging;
    subSelect.disabled = !packaging;
  }
  if (subFactor) {
    subFactor.required = packaging;
    subFactor.disabled = !packaging;
    if (packaging && (!subFactor.value || Number(subFactor.value) <= 0)) subFactor.value = '1';
  }
  const fromLabel = wrap.querySelector('[data-subunit-from]');
  if (fromLabel) fromLabel.textContent = unitSelect.value || '—';
}

function syncAllSubunits() {
  document.querySelectorAll('form').forEach((form) => {
    if (form.querySelector('[data-unit-select]')) syncSubunit(form);
  });
}

function reindexConversions(list) {
  if (!list) return;
  list.querySelectorAll('.unit-conv-row').forEach((row, index) => {
    row.querySelectorAll('[name^="InfoConversions["]').forEach((field) => {
      field.name = field.name.replace(/InfoConversions\[\d+\]/, `InfoConversions[${index}]`);
    });
  });
}
document.addEventListener('click', (event) => {
  const open = event.target.closest('[data-action="open-modal"]');
  if (open) {
    openModal(document.getElementById(open.dataset.target || ''));
    return;
  }
  const addConv = event.target.closest('[data-action="add-conversion"]');
  if (addConv) {
    const template = document.getElementById(addConv.dataset.template || '');
    const list = addConv.closest('form')?.querySelector('[data-conversion-rows]');
    if (!template || !list) return;
    const index = list.querySelectorAll('.unit-conv-row').length;
    const row = template.content.firstElementChild.cloneNode(true);
    row.innerHTML = row.innerHTML.replaceAll('__index__', String(index));
    list.appendChild(row);
    reindexConversions(list);
    return;
  }
  const removeConv = event.target.closest('[data-action="remove-conversion"]');
  if (removeConv) {
    const list = removeConv.closest('[data-conversion-rows]');
    removeConv.closest('.unit-conv-row')?.remove();
    reindexConversions(list);
    return;
  }
  if (event.target.closest('[data-action="close-modal"]')) closeModals();
});

document.addEventListener('change', (event) => {
  if (event.target.matches?.('[data-unit-select]')) syncSubunit(event.target.closest('form'));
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
    if (!match) return;
    const unit = match.dataset.unit || match.textContent?.trim();
    if (unit && Array.from(importUnitSelect.options).some((o) => o.value === unit)) importUnitSelect.value = unit;
    const form = importUnitSelect.closest('form');
    syncSubunit(form);
    const subSelect = form?.querySelector('.subunit-field select');
    const subFactor = form?.querySelector('.subunit-field input');
    if (match.dataset.subUnit && subSelect && Array.from(subSelect.options).some((o) => o.value === match.dataset.subUnit && !o.disabled)) {
      subSelect.value = match.dataset.subUnit;
      if (subFactor && match.dataset.subFactor) subFactor.value = match.dataset.subFactor;
    }
    syncSubunit(form);
  });
}

syncAllSubunits();
