document.addEventListener('click', (event) => {
  const add = event.target.closest('[data-action="recipe-add-item"]');
  if (!add) return;
  const container = document.querySelector('#recipe-items');
  if (!container) return;
  const index = container.querySelectorAll('.recipe-item-row').length;
  const row = document.createElement('div');
  row.className = 'recipe-item-row';
  row.innerHTML = `
    <input name="Items[${index}].IngredientName" class="input" placeholder="Nguyên liệu" aria-label="Nguyên liệu">
    <input name="Items[${index}].Quantity" type="number" step="0.01" min="0.01" class="input" value="1" placeholder="SL" aria-label="Số lượng">
    <input name="Items[${index}].Unit" class="input" placeholder="Đơn vị" aria-label="Đơn vị">
    <input name="Items[${index}].Note" class="input" placeholder="Ghi chú" aria-label="Ghi chú">`;
  container.appendChild(row);
});
