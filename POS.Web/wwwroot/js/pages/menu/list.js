// Menu product list: live client-side search.
const input = document.querySelector('#menu-product-search');
const list = document.querySelector('#menu-product-list');
input?.addEventListener('input', () => {
  if (!list) return;
  const q = input.value.trim().toLocaleLowerCase();
  list.querySelectorAll('[data-search]').forEach((row) => {
    const hay = String(row.dataset.search || '').toLocaleLowerCase();
    row.hidden = q.length > 0 && !hay.includes(q);
  });
});
