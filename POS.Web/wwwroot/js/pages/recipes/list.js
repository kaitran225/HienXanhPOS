// Recipes browser: category tiles + live search over title, drink, ingredients, steps and note.
const search = document.querySelector('#recipe-search');
const tiles = Array.from(document.querySelectorAll('[data-recipe-cat]'));
const cards = Array.from(document.querySelectorAll('#recipe-list .recipe-bento-card'));
const empty = document.querySelector('#recipe-empty');
const countEl = document.querySelector('#recipe-result-count');
let activeCat = 'all';

function applyFilters() {
  const q = (search?.value || '').trim().toLocaleLowerCase();
  let shown = 0;
  for (const card of cards) {
    const catOk = activeCat === 'all' || card.dataset.category === activeCat;
    const hay = (card.dataset.search || '').toLocaleLowerCase();
    const queryOk = q.length === 0 || hay.includes(q);
    const visible = catOk && queryOk;
    card.hidden = !visible;
    if (visible) shown++;
  }
  if (empty) empty.hidden = shown > 0;
  if (countEl) countEl.textContent = `${shown} công thức`;
}

for (const tile of tiles) {
  tile.addEventListener('click', () => {
    activeCat = tile.dataset.recipeCat || 'all';
    for (const t of tiles) {
      const on = t === tile;
      t.classList.toggle('active', on);
      t.setAttribute('aria-pressed', on ? 'true' : 'false');
    }
    applyFilters();
  });
}
search?.addEventListener('input', applyFilters);
applyFilters();
