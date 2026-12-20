// Cost configuration page: add/remove rows, keep model-binding indexes and live preview.
const numberFormat = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
const money = (value) => `${numberFormat.format(Math.round(Number(value) || 0))} ₫`;
const daysInput = document.querySelector('#days');
const cupsInput = document.querySelector('#cups');
const laborInput = document.querySelector('#daily-labor');

function num(el) {
  return Number(el?.value) || 0;
}

function setText(selector, value) {
  const el = document.querySelector(selector);
  if (el) el.textContent = value;
}

function reindex(list, prefix) {
  if (!list) return;
  list.querySelectorAll('.cost-row').forEach((row, index) => {
    row.querySelectorAll(`[name^="${prefix}["]`).forEach((field) => {
      field.name = field.name.replace(new RegExp(`${prefix}\\[\\d+\\]`), `${prefix}[${index}]`);
    });
  });
}

function updatePreview() {
  const days = Math.max(num(daysInput), 0.0001);
  const cups = Math.max(num(cupsInput), 0.0001);
  let supplies = 0;
  document.querySelectorAll('.cost-row-supply').forEach((row) => {
    const price = num(row.querySelector('[data-supply-pack]'));
    const qty = num(row.querySelector('[data-supply-qty]'));
    const per = num(row.querySelector('[data-supply-per]'));
    const cost = qty > 0 ? price / qty * per : 0;
    supplies += cost;
    const totalEl = row.querySelector('[data-supply-total]');
    if (totalEl) totalEl.textContent = money(cost);
  });
  let monthly = 0;
  document.querySelectorAll('.cost-row-operating [data-cost-amount]').forEach((el) => { monthly += num(el); });
  const operating = monthly / days / cups;
  const labor = num(laborInput) / cups;
  setText('#preview-supplies', money(supplies));
  setText('#preview-operating', money(operating));
  setText('#preview-labor', money(labor));
  setText('#preview-total', money(supplies + operating + labor));
}

document.addEventListener('click', (event) => {
  const add = event.target.closest('[data-action="add-cost-row"]');
  if (add) {
    const kind = add.dataset.kind === 'supplies' ? 'supplies' : 'operating';
    const list = document.querySelector(`[data-cost-rows="${kind}"]`);
    const template = document.querySelector(kind === 'supplies' ? '#cost-supply-template' : '#cost-operating-template');
    if (!list || !template) return;
    const prefix = kind === 'supplies' ? 'Supplies' : 'Operating';
    const index = list.querySelectorAll('.cost-row').length;
    const row = template.content.firstElementChild.cloneNode(true);
    row.innerHTML = row.innerHTML.replaceAll('__index__', String(index));
    list.appendChild(row);
    reindex(list, prefix);
    updatePreview();
    return;
  }
  const remove = event.target.closest('[data-action="remove-cost-row"]');
  if (remove) {
    const row = remove.closest('.cost-row');
    const list = row?.parentElement;
    row?.remove();
    if (list) reindex(list, list.dataset.costRows === 'supplies' ? 'Supplies' : 'Operating');
    updatePreview();
  }
});

document.addEventListener('input', (event) => {
  if (event.target.closest('.cost-config-form')) updatePreview();
});

updatePreview();
