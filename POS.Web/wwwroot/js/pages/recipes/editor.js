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
