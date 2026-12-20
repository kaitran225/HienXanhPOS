// Recipes browser: filterable drink grid on the left, single selected recipe on the right.
if (document.querySelector('.page-panel:not([hidden]) .recipe-browser')) {
  document.body.classList.add('recipes-fixed-page');
}
const search = document.querySelector('#recipe-search');
const filterButtons = Array.from(document.querySelectorAll('[data-recipe-filter]'));
const tiles = Array.from(document.querySelectorAll('[data-recipe-tile]'));
const details = Array.from(document.querySelectorAll('[data-recipe-detail]'));
const emptyGrid = document.querySelector('#recipe-empty');
const emptyDetail = document.querySelector('#recipe-detail-empty');
const countEl = document.querySelector('#recipe-result-count');
const panelMeta = document.querySelector('#recipe-panel-meta');
let activeCat = 'all';
let selectedId = tiles.find((t) => t.classList.contains('active'))?.dataset.recipeId || null;

function paintSelection() {
  for (const tile of tiles) {
    const on = tile.dataset.recipeId === selectedId;
    tile.classList.toggle('active', on);
    tile.setAttribute('aria-pressed', on ? 'true' : 'false');
  }
  for (const detail of details) detail.hidden = detail.dataset.recipeId !== selectedId;
  const selectedTile = tiles.find((t) => t.dataset.recipeId === selectedId);
  if (panelMeta) panelMeta.textContent = selectedTile?.dataset.categoryName || '';
  if (emptyDetail) emptyDetail.hidden = selectedId !== null;
}

function applyFilters() {
  const q = (search?.value || '').trim().toLocaleLowerCase();
  const visibleTiles = [];
  for (const tile of tiles) {
    const catOk = activeCat === 'all' || tile.dataset.category === activeCat;
    const hay = (tile.dataset.search || '').toLocaleLowerCase();
    const queryOk = q.length === 0 || hay.includes(q);
    const visible = catOk && queryOk;
    tile.hidden = !visible;
    if (visible) visibleTiles.push(tile);
  }
  if (!visibleTiles.some((t) => t.dataset.recipeId === selectedId)) {
    selectedId = visibleTiles[0]?.dataset.recipeId || null;
  }
  if (emptyGrid) emptyGrid.hidden = visibleTiles.length > 0;
  if (countEl) countEl.textContent = `${visibleTiles.length} công thức`;
  paintSelection();
}

for (const tile of tiles) {
  tile.addEventListener('click', () => {
    selectedId = tile.dataset.recipeId || null;
    paintSelection();
  });
}
for (const btn of filterButtons) {
  btn.addEventListener('click', () => {
    activeCat = btn.dataset.recipeFilter || 'all';
    for (const b of filterButtons) {
      const on = b === btn;
      b.classList.toggle('active', on);
      b.setAttribute('aria-pressed', on ? 'true' : 'false');
    }
    applyFilters();
  });
}
search?.addEventListener('input', applyFilters);
applyFilters();
