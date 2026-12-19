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
