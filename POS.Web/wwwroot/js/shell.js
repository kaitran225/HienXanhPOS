// Theme toggle
document.querySelectorAll('#theme-btn, [data-theme-toggle]').forEach((btn) => {
  btn.addEventListener('click', () => {
    const root = document.documentElement;
    const next = root.dataset.theme === 'dark' ? 'light' : 'dark';
    root.dataset.theme = next;
    document.querySelector('meta[name="theme-color"]')?.setAttribute('content', next === 'dark' ? '#0E110F' : '#F6F6F4');
    try { localStorage.setItem('hx-theme-v2', next); } catch { /* storage unavailable */ }
  });
});

// Unified toast notifications: convert server-rendered status/error blocks into floating toasts.
const toastRoot = document.querySelector('#toast-root');
function showToast(message, type = 'success', timeout = 3500) {
  if (!toastRoot || !message) return;
  const toast = document.createElement('div');
  toast.className = `toast ${type}`;
  toast.setAttribute('role', type === 'error' ? 'alert' : 'status');
  toast.textContent = message;
  toastRoot.appendChild(toast);
  window.setTimeout(() => {
    toast.classList.add('leaving');
    window.setTimeout(() => toast.remove(), 200);
  }, timeout);
}
window.hxToast = showToast;

document.querySelectorAll('#main > .card[role="status"], #main > .form-error[role="alert"]').forEach((node) => {
  const text = (node.textContent || '').trim();
  if (!text) return;
  const isError = node.classList.contains('form-error');
  node.hidden = true;
  node.setAttribute('aria-hidden', 'true');
  showToast(text, isError ? 'error' : 'success', isError ? 5000 : 3500);
});

// Top loading bar for internal navigation
const progress = document.querySelector('#nav-progress');
function startProgress() {
  if (!progress) return;
  progress.classList.remove('done');
  progress.classList.add('show');
}
function finishProgress() {
  if (!progress) return;
  progress.classList.add('done');
  window.setTimeout(() => progress.classList.remove('show', 'done'), 260);
}
document.addEventListener('click', (event) => {
  const link = event.target.closest('a[href]');
  if (!link || event.defaultPrevented || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
  if (link.target && link.target !== '_self') return;
  if (link.hasAttribute('download')) return;
  const href = link.getAttribute('href') || '';
  if (!href || href.startsWith('#') || href.startsWith('javascript:') || href.startsWith('mailto:') || href.startsWith('tel:')) return;
  if (link.origin !== window.location.origin) return;
  if (link.pathname === window.location.pathname && link.search === window.location.search && link.hash) return;
  startProgress();
});
window.addEventListener('pageshow', finishProgress);
window.addEventListener('beforeunload', startProgress);

// POS keyboard shortcut: "/" focuses search
const posSearch = document.querySelector('#pos-search');
if (posSearch) {
  document.addEventListener('keydown', (event) => {
    const tag = (event.target?.tagName || '').toLowerCase();
    const typing = tag === 'input' || tag === 'textarea' || tag === 'select' || event.target?.isContentEditable;
    if (event.key === '/' && !typing && !event.ctrlKey && !event.metaKey && !event.altKey) {
      event.preventDefault();
      posSearch.focus();
      posSearch.select();
    }
  });
}
