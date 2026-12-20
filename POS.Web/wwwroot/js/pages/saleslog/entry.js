// Sales log entry: choosing a menu item fills its current selling price.
const itemSelect = document.querySelector('#s-item');
const priceInput = document.querySelector('#s-price');

itemSelect?.addEventListener('change', () => {
  const option = itemSelect.selectedOptions[0];
  const price = option?.dataset.price;
  if (priceInput && price !== undefined && price !== '') priceInput.value = price;
});
