// Dynamic conversion rows are rendered server-side; this module adds/renumbers rows.
function renumber(container) {
  container.querySelectorAll('.conversion-row').forEach((row, index) => {
    const inputs = row.querySelectorAll('input');
    if (inputs[0]) inputs[0].name = `Conversions[${index}].FromUnit`;
    if (inputs[1]) inputs[1].name = `Conversions[${index}].Factor`;
    if (inputs[2]) inputs[2].name = `Conversions[${index}].ToUnit`;
  });
}
document.addEventListener('click', (event) => {
  const add = event.target.closest('[data-action="conv-add"]');
  if (add) {
    const form = add.closest('form');
    const container = form?.querySelector('.conversion-rows');
    if (!container) return;
    const template = container.querySelector('.conversion-row');
    if (template) {
      const clone = template.cloneNode(true);
      container.appendChild(clone);
      renumber(container);
    }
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
