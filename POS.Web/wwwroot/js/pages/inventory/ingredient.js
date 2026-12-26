import { enhanceIngredientCombo } from './ingredient-combo.js';
// Ingredient detail modal, search filters, packaging sub-unit conversion and total sync.
document.addEventListener('click', (event) => {
  if (event.target.closest('summary [data-action="open-modal"], summary a')) event.preventDefault();
}, true);

function openModal(modal) {
  if (!modal) return;
  modal.classList.add('open');
  document.body.classList.add('modal-open');
  setTimeout(() => modal.querySelector('input:not([type="hidden"])')?.focus(), 0);
}

const infoModalCache = new Map();
async function openInfoModal(id) {
  const host = document.getElementById('info-modal-host');
  if (!host) return;
  let html = infoModalCache.get(id);
  if (!html) {
    host.setAttribute('aria-busy', 'true');
    try {
      const res = await fetch(`/inventory?handler=InfoModal&id=${encodeURIComponent(id)}`, { credentials: 'same-origin' });
      if (!res.ok) throw new Error('load failed');
      html = await res.text();
      infoModalCache.set(id, html);
    } catch {
      host.removeAttribute('aria-busy');
      window.hxToast?.('Không tải được thông tin nguyên liệu.', 'error');
      return;
    } finally {
      host.removeAttribute('aria-busy');
    }
  }
  host.innerHTML = html;
  const modal = host.querySelector('.modal-root');
  if (!modal) return;
  const form = modal.querySelector('form');
  if (form) syncSubunit(form);
  openModal(modal);
}

function closeModals() {
  document.querySelectorAll('.modal-root.open').forEach((modal) => modal.classList.remove('open'));
  document.body.classList.remove('modal-open');
}

function syncKanban() {
  document.querySelectorAll('[data-kanban-col]').forEach((col) => {
    const cards = Array.from(col.querySelectorAll('[data-search]'));
    const shown = cards.filter((card) => !card.hidden).length;
    const count = col.querySelector('[data-kanban-count]');
    if (count) count.textContent = String(shown);
    const empty = col.querySelector('[data-kanban-empty]');
    if (empty) empty.hidden = shown > 0;
  });
}
function syncImportGroups() {
  document.querySelectorAll('#ingredients-list [data-ingredient-group]').forEach((group) => {
    const cards = Array.from(group.querySelectorAll('[data-search]'));
    const shown = cards.filter((card) => !card.hidden).length;
    group.hidden = shown === 0;
    const count = group.querySelector('[data-batch-count]');
    if (count) count.textContent = `${shown} lô`;
  });
}
function filterList(input, listSelector) {
  if (!input) return;
  const list = document.querySelector(listSelector);
  if (!list) return;
  const q = input.value.trim().toLocaleLowerCase();
  list.querySelectorAll('[data-search]').forEach((row) => {
    row.hidden = q.length > 0 && !String(row.dataset.search || '').toLocaleLowerCase().includes(q);
  });
  if (list.id === 'ingredient-catalog-list') syncKanban();
  if (list.id === 'ingredients-list') syncImportGroups();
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
    const target = open.dataset.target ? document.getElementById(open.dataset.target) : null;
    if (target) { openModal(target); return; }
    if (open.dataset.infoId) { openInfoModal(open.dataset.infoId); return; }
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
  const openBatch = event.target.closest('[data-open-batch]');
  if (openBatch) {
    const modal = document.getElementById('open-batch-modal');
    const idInput = document.getElementById('open-batch-id');
    const qtyInput = document.getElementById('open-qty');
    const unitLabel = document.getElementById('open-unit-label');
    const daysInput = document.getElementById('open-shelf-days');
    const dateInput = document.getElementById('open-date');
    const desc = document.getElementById('open-batch-desc');
    const available = openBatch.dataset.available || '0';
    if (idInput) idInput.value = openBatch.dataset.id || '';
    if (qtyInput) { qtyInput.value = '1'; qtyInput.max = available; }
    if (unitLabel) unitLabel.textContent = openBatch.dataset.unit || '';
    if (daysInput) daysInput.value = openBatch.dataset.days || '0';
    if (dateInput) dateInput.value = openBatch.dataset.today || dateInput.value;
    if (desc) desc.textContent = `${openBatch.dataset.name || ''}: còn ${available} ${openBatch.dataset.unit || ''}. Tách phần đã mở thành thẻ riêng; phần còn lại giữ nguyên là bao bì mới.`;
    openModal(modal);
    syncOpenPreview();
    return;
  }
  if (event.target.closest('[data-action="close-modal"]')) closeModals();
});

function pad2(n) { return String(n).padStart(2, '0'); }
function addDaysIso(dateStr, days) {
  if (!dateStr || !(days > 0)) return null;
  const parts = dateStr.split('-').map(Number);
  if (parts.length !== 3 || parts.some((n) => !Number.isFinite(n))) return null;
  const d = new Date(parts[0], parts[1] - 1, parts[2]);
  d.setDate(d.getDate() + Math.round(days));
  return `${d.getFullYear()}-${pad2(d.getMonth() + 1)}-${pad2(d.getDate())}`;
}
function formatVnDate(iso) {
  if (!iso) return '';
  const parts = iso.split('-');
  return parts.length === 3 ? `${parts[2]}/${parts[1]}/${parts[0]}` : iso;
}
function syncOpenPreview() {
  const dateInput = document.querySelector('#open-date');
  const daysInput = document.querySelector('#open-shelf-days');
  const preview = document.querySelector('#open-expiry-preview');
  if (!dateInput || !daysInput || !preview) return;
  const computed = addDaysIso(dateInput.value, Number(daysInput.value) || 0);
  preview.textContent = computed ? formatVnDate(computed) : 'Giữ hạn sử dụng hiện tại';
}
document.querySelector('#open-date')?.addEventListener('change', syncOpenPreview);
document.querySelector('#open-shelf-days')?.addEventListener('input', syncOpenPreview);

document.addEventListener('change', (event) => {
  if (event.target.matches?.('[data-unit-select]')) syncSubunit(event.target.closest('form'));
});

document.addEventListener('keydown', (event) => {
  if (event.key === 'Escape') closeModals();
});

document.querySelectorAll('#ing-cat-search, #ing-import-search').forEach((input) => {
  const searchStorageKey = `hx.inv.search:${location.pathname}:${input.id}`;
  const target = input.id === 'ing-cat-search' ? '#ingredient-catalog-list' : '#ingredients-list';
  input.addEventListener('input', () => {
    try { sessionStorage.setItem(searchStorageKey, input.value); } catch { /* ignore storage errors */ }
    filterList(input, target);
  });
  try {
    const savedSearch = sessionStorage.getItem(searchStorageKey);
    if (savedSearch) {
      input.value = savedSearch;
      filterList(input, target);
    }
  } catch { /* ignore storage errors */ }
});
const backLinkIngredient = new URLSearchParams(window.location.search).get('ingredient');
if (backLinkIngredient) {
  const searchInput = document.querySelector('#ing-cat-search');
  const monitorPanel = document.querySelector('.page-panel:not([hidden]) #ingredient-catalog-list');
  if (searchInput && monitorPanel) {
    searchInput.value = backLinkIngredient;
    filterList(searchInput, '#ingredient-catalog-list');
  }
}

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
    const openedDays = form?.querySelector('#opened-shelf-days');
    if (openedDays && Number(match.dataset.openedDays) > 0) {
      openedDays.value = match.dataset.openedDays;
    }
    const setField = (selector, value) => { const field = document.querySelector(selector); if (field) field.value = value || ''; };
    setField('#item-sku', match.dataset.sku);
    setField('#item-brand', match.dataset.brand);
    setField('#item-category', match.dataset.category);
    setField('#item-storage', match.dataset.storage);
    setField('#item-catalog-note', match.dataset.catalogNote);
    const minStock = document.querySelector('#item-min-stock');
    if (minStock) minStock.value = match.dataset.minStock || '0';
  });
}
const useReasonInput = document.querySelector('#use-reason');
if (useReasonInput) enhanceIngredientCombo(useReasonInput, 'use-reason-list');

if (importNameInput) enhanceIngredientCombo(importNameInput, 'ingredient-name-list');
syncAllSubunits();

// Kanban column visibility: let users hide columns; persisted across visits.
const kanbanColumns = ['unopened', 'opened', 'soon', 'done'];
const kanbanHidden = new Set();
try {
  const saved = JSON.parse(localStorage.getItem('hx.ingredient.kanbanHidden') || '[]');
  if (Array.isArray(saved)) kanbanColumns.forEach((c) => { if (saved.includes(c)) kanbanHidden.add(c); });
} catch { /* ignore storage errors */ }
function applyKanbanColumns() {
  const hide = [...kanbanHidden].join(' ');
  document.querySelectorAll('.master-kanban').forEach((grid) => { grid.dataset.hide = hide; });
  document.querySelectorAll('[data-col-toggle]').forEach((btn) => {
    const on = !kanbanHidden.has(btn.dataset.colToggle);
    btn.classList.toggle('is-off', !on);
    btn.setAttribute('aria-pressed', on ? 'true' : 'false');
  });
}
applyKanbanColumns();
document.querySelectorAll('[data-col-toggle]').forEach((btn) => {
  btn.addEventListener('click', () => {
    const key = btn.dataset.colToggle;
    if (kanbanHidden.has(key)) kanbanHidden.delete(key);
    else if (kanbanHidden.size < kanbanColumns.length - 1) kanbanHidden.add(key);
    else return;
    try { localStorage.setItem('hx.ingredient.kanbanHidden', JSON.stringify([...kanbanHidden])); } catch { /* ignore storage errors */ }
    applyKanbanColumns();
  });
});
