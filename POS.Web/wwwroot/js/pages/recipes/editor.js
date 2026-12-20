const standardUnits = Array.from(
  document.querySelectorAll('#recipe-item-template select[name$=".Unit"] option')
).map((o) => o.value).filter(Boolean);

function parseConversions(option) {
  return (option?.dataset.conversions || '')
    .split(';')
    .map((part) => part.trim())
    .filter(Boolean)
    .map((part) => {
      const [units, factorRaw] = part.split(':');
      const [from, to] = (units || '').split('>');
      return { from, to, factor: Number(factorRaw) };
    })
    .filter((c) => c.from && c.to && c.factor > 0);
}

function formatFactor(value) {
  return Number.isInteger(value) ? String(value) : String(Number(value.toFixed(4)));
}

function buildUnitOptions(row, preferred) {
  const ingredientSelect = row.querySelector('[data-recipe-ingredient]');
  const unitSelect = row.querySelector('select[name$=".Unit"]');
  if (!unitSelect) return;
  const option = ingredientSelect?.selectedOptions[0];
  const base = option?.dataset.unit || '';
  const conversions = parseConversions(option);
  const entries = [];
  const add = (value, label) => {
    if (!value || entries.some((e) => e.value.toLowerCase() === value.toLowerCase())) return;
    entries.push({ value, label });
  };
  if (base) add(base, `${base} · đơn vị gốc`);
  for (const c of conversions) {
    if (c.from.toLowerCase() === base.toLowerCase()) {
      add(c.to, `${c.to} · 1 ${base} = ${formatFactor(c.factor)} ${c.to}`);
    }
  }
  for (const c of conversions) {
    if (c.to.toLowerCase() === base.toLowerCase() && c.from.toLowerCase() !== base.toLowerCase()) {
      add(c.from, `${c.from} · 1 ${c.from} = ${formatFactor(c.factor)} ${base}`);
    }
  }
  for (const unit of standardUnits) add(unit, unit);
  const current = preferred ?? unitSelect.value;
  if (current && !entries.some((e) => e.value.toLowerCase() === current.toLowerCase())) {
    entries.push({ value: current, label: current });
  }
  unitSelect.innerHTML = '';
  const placeholder = document.createElement('option');
  placeholder.value = '';
  placeholder.textContent = '— Đơn vị —';
  unitSelect.appendChild(placeholder);
  for (const entry of entries) {
    const opt = document.createElement('option');
    opt.value = entry.value;
    opt.textContent = entry.label;
    unitSelect.appendChild(opt);
  }
  unitSelect.value = entries.some((e) => e.value === current) ? current : (base || '');
}

document.querySelectorAll('#recipe-items .recipe-item-row').forEach((row) => {
  const unitSelect = row.querySelector('select[name$=".Unit"]');
  buildUnitOptions(row, unitSelect?.value || '');
});

document.addEventListener('click', (event) => {
  const add = event.target.closest('[data-action="recipe-add-item"]');
  if (!add) return;
  const container = document.querySelector('#recipe-items');
  const template = document.querySelector('#recipe-item-template');
  if (!container || !template) return;
  const index = container.querySelectorAll('.recipe-item-row').length;
  const row = template.content.firstElementChild.cloneNode(true);
  row.innerHTML = row.innerHTML.replaceAll('__index__', String(index));
  container.appendChild(row);
});

document.addEventListener('change', (event) => {
  const select = event.target.closest?.('[data-recipe-ingredient]');
  if (!select) return;
  const row = select.closest('.recipe-item-row');
  if (!row) return;
  buildUnitOptions(row, '');
});
