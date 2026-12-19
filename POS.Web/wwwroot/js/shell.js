const themeBtn = document.querySelector('#theme-btn');
themeBtn?.addEventListener('click', () => {
  const root = document.documentElement;
  const next = root.dataset.theme === 'dark' ? 'light' : 'dark';
  root.dataset.theme = next;
  try { localStorage.setItem('hx-theme-v2', next); } catch { /* storage unavailable */ }
});

const sidebar = document.querySelector('#sidebar');
const drawerBackdrop = document.querySelector('#drawer-backdrop');
const bottomMore = document.querySelector('#bottom-more');
function setDrawer(open) {
  sidebar?.classList.toggle('open', open);
  drawerBackdrop?.classList.toggle('show', open);
  bottomMore?.classList.toggle('open', open);
  bottomMore?.setAttribute('aria-expanded', open ? 'true' : 'false');
}
document.addEventListener('click', (event) => {
  if (event.target.closest('[data-action="open-drawer"]')) setDrawer(true);
  else if (event.target.closest('[data-action="close-drawer"]')) setDrawer(false);
  else if (event.target.closest('#drawer-backdrop')) setDrawer(false);
  else if (event.target.closest('.side-nav .nav-item')) setDrawer(false);
});
