function reindexRecipeItems() {
  const container = document.querySelector('#recipe-items');
  if (!container) return;
  container.querySelectorAll('.recipe-item-row').forEach((row, index) => {
    row.querySelectorAll('[name]').forEach((field) => {
      field.name = field.name.replace(/^Items\[\d+\]/, `Items[${index}]`);
    });
  });
}
document.addEventListener('click', (event) => {
  const add = event.target.closest('[data-action="recipe-add-item"]');
  if (add) {
    const container = document.querySelector('#recipe-items');
    const template = document.querySelector('#recipe-item-template');
    if (!container || !template) return;
    const index = container.querySelectorAll('.recipe-item-row').length;
    const row = template.content.firstElementChild.cloneNode(true);
    row.innerHTML = row.innerHTML.replaceAll('__index__', String(index));
    container.appendChild(row);
    return;
  }
  const remove = event.target.closest('[data-action="recipe-remove-item"]');
  if (remove) {
    const row = remove.closest('.recipe-item-row');
    const container = document.querySelector('#recipe-items');
    if (!row || !container) return;
    row.remove();
    reindexRecipeItems();
  }
});
document.addEventListener('change', (event) => {
  const select = event.target.closest?.('[data-recipe-ingredient]');
  if (!select) return;
  const row = select.closest('.recipe-item-row');
  const unitSelect = row?.querySelector('select[name$=".Unit"]');
  const unit = select.selectedOptions[0]?.dataset.unit || '';
  if (unitSelect && unit && !unitSelect.value) unitSelect.value = unit;
});

// Bulk-import measurement lines ("Bột cà phê 20 g", optionally "hoặc 0.5 quả").
const unitAliases = { 'trái': 'quả', 'que': 'cái', 'gram': 'g', 'gam': 'g', 'ml': 'ml', 'lít': 'l', 'lit': 'l' };
function parseMeasurementLines(text, catalogNames) {
  const entries = [];
  const errors = [];
  for (const raw of (text || '').split(/\r?\n/)) {
    const line = raw.trim().replace(/^[-*+]\s*/, '');
    if (!line) continue;
    const lower = line.toLocaleLowerCase();
    const matchName = catalogNames.find((name) => lower.startsWith(name.toLocaleLowerCase()) && /\s/.test(line.charAt(name.length)));
    if (!matchName) { errors.push(line); continue; }
    let rest = line.slice(matchName.length).trim();
    const altMatch = rest.match(/^(\d+(?:[.,]\d+)?)\s*(\S+)\s+hoặc\s+(\d+(?:[.,]\d+)?)\s*(\S+)$/i);
    const mainMatch = altMatch || rest.match(/^(\d+(?:[.,]\d+)?)\s*(\S+)$/);
    if (!mainMatch) { errors.push(line); continue; }
    const qty = Number(mainMatch[1].replace(',', '.'));
    let unit = unitAliases[mainMatch[2].toLocaleLowerCase()] || mainMatch[2];
    if (!qty || qty <= 0) { errors.push(line); continue; }
    const entry = { name: matchName, qty, unit };
    if (altMatch) {
      entry.altQty = Number(altMatch[3].replace(',', '.'));
      entry.altUnit = unitAliases[altMatch[4].toLocaleLowerCase()] || altMatch[4];
    }
    entries.push(entry);
  }
  return { entries, errors };
}
document.addEventListener('click', (event) => {
  const trigger = event.target.closest('[data-action="recipe-import"]');
  if (!trigger) return;
  const box = document.querySelector('#recipe-import-text');
  const container = document.querySelector('#recipe-items');
  const template = document.querySelector('#recipe-item-template');
  const sampleSelect = container?.querySelector('select[data-recipe-ingredient]');
  if (!box || !container || !template || !sampleSelect) return;
  const options = Array.from(sampleSelect.options).filter((o) => o.value);
  const catalogNames = options.map((o) => o.textContent.trim()).sort((a, b) => b.length - a.length);
  const { entries, errors } = parseMeasurementLines(box.value, catalogNames);
  if (entries.length === 0) {
    window.hxToast?.(errors.length ? 'Không đọc được định lượng. Kiểm tra tên nguyên liệu và đơn vị.' : 'Chưa nhập dòng định lượng nào.', 'error');
    return;
  }
  const existingRows = container.querySelectorAll('.recipe-item-row');
  if (existingRows.length === 1 && !existingRows[0].querySelector('select[data-recipe-ingredient]')?.value) {
    existingRows[0].remove();
  }
  for (const entry of entries) {
    const index = container.querySelectorAll('.recipe-item-row').length;
    const row = template.content.firstElementChild.cloneNode(true);
    row.innerHTML = row.innerHTML.replaceAll('__index__', String(index));
    const option = Array.from(row.querySelector('select[data-recipe-ingredient]').options).find((o) => o.value && o.textContent.trim().toLocaleLowerCase() === entry.name.toLocaleLowerCase());
    if (option) row.querySelector('select[data-recipe-ingredient]').value = option.value;
    row.querySelector('input[name$=".Quantity"]').value = String(entry.qty);
    const unitSelect = row.querySelector('select[name$=".Unit"]');
    const unitOption = Array.from(unitSelect.options).find((o) => o.value.toLocaleLowerCase() === entry.unit.toLocaleLowerCase());
    if (unitOption) unitSelect.value = unitOption.value; else errors.push(entry.name + ': đơn vị ' + entry.unit);
    if (entry.altQty) {
      row.querySelector('input[name$=".AltQuantity"]').value = String(entry.altQty);
      const altSelect = row.querySelector('select[name$=".AltUnit"]');
      const altOpt = Array.from(altSelect.options).find((o) => o.value.toLocaleLowerCase() === entry.altUnit.toLocaleLowerCase());
      if (altOpt) altSelect.value = altOpt.value;
    }
    container.appendChild(row);
  }
  reindexRecipeItems();
  box.value = '';
  window.hxToast?.(`Đã nhập ${entries.length} dòng định lượng.` + (errors.length ? ` Bỏ qua ${errors.length} dòng.` : ''), errors.length ? 'warn' : 'success');
});
