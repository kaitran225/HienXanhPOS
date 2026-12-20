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

// Unified toast notifications
const toastRoot = document.querySelector('#toast-root');
function showToast(message, type = 'success', timeout = 3500) {
  if (!toastRoot || !message) return;
  const toast = document.createElement('div');
  toast.className = `toast ${type}`;
  toast.setAttribute('role', type === 'error' ? 'alert' : 'status');
  toast.textContent = message;
  toastRoot.appendChild(toast);
  window.setTimeout(() => { toast.classList.add('leaving'); window.setTimeout(() => toast.remove(), 200); }, timeout);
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

// VI/EN shell + page label toggle
const translations = {
  vi: {
    sell: 'Bán hàng', home: 'Trang chủ', orders: 'Đơn hàng', menu: 'Thực đơn', saleslog: 'Sổ bán',
    dashboard: 'Bảng điều khiển', brandHome: 'Hiên Xanh', todayLower: 'hôm nay', thisWeek: 'tuần này',
    today: 'Hôm nay', week7: '7 ngày', storeInfo: 'Thông tin quán', themeToggle: 'Sáng / tối',
    taxLoyalty: 'Thuế và tích điểm', music: 'Nhạc', languageInstall: 'Ngôn ngữ & cài đặt ứng dụng',
    langToggle: 'VI | EN', installPwa: 'Tải ứng dụng',
    backupTitle: 'Sao lưu & khôi phục dữ liệu', backupHint: 'Xuất danh mục, thực đơn, nguyên liệu, công thức, khách hàng và bàn dưới dạng JSON. Khôi phục sẽ thay thế các bảng này.',
    exportJson: 'Xuất JSON', importJson: 'Nhập JSON'
  },
  en: {
    sell: 'Sell', home: 'Home', orders: 'Orders', menu: 'Menu', saleslog: 'Sales log',
    dashboard: 'Dashboard', brandHome: 'Hien Xanh', todayLower: 'today', thisWeek: 'this week',
    today: 'Today', week7: '7 days', storeInfo: 'Store information', themeToggle: 'Light / dark',
    taxLoyalty: 'Tax & loyalty', music: 'Music', languageInstall: 'Language & app install',
    langToggle: 'EN | VI', installPwa: 'Download app',
    backupTitle: 'Backup & restore data', backupHint: 'Exports categories, menu, ingredients, recipes, customers and tables as JSON. Restoring replaces these tables.',
    exportJson: 'Export JSON', importJson: 'Import JSON'
  }
};
function applyLang(lang) {
  const safe = lang === 'en' ? 'en' : 'vi';
  document.documentElement.lang = safe;
  document.querySelectorAll('[data-i18n]').forEach((el) => {
    const key = el.getAttribute('data-i18n');
    if (translations[safe][key]) el.textContent = translations[safe][key];
  });
  try { localStorage.setItem('hx-lang', safe); } catch { /* ignore */ }
}
let currentLang = 'vi';
try { currentLang = localStorage.getItem('hx-lang') === 'en' ? 'en' : 'vi'; } catch { /* ignore */ }
applyLang(currentLang);
document.querySelector('#lang-toggle')?.addEventListener('click', () => {
  currentLang = currentLang === 'vi' ? 'en' : 'vi';
  applyLang(currentLang);
});

// PWA install flow: the /install page drives the UI; this keeps the deferred prompt and shell worker.
let deferredPrompt = null;
window.addEventListener('beforeinstallprompt', (event) => {
  event.preventDefault();
  deferredPrompt = event;
  window.dispatchEvent(new CustomEvent('hx:install-available'));
});
window.hxInstallAvailable = () => Boolean(deferredPrompt);
window.hxInstallApp = async () => {
  if (!deferredPrompt) return { outcome: 'unavailable' };
  const prompt = deferredPrompt;
  deferredPrompt = null;
  prompt.prompt();
  let outcome = 'dismissed';
  try { outcome = (await prompt.userChoice)?.outcome || 'dismissed'; } catch { /* ignore */ }
  return { outcome };
};
window.addEventListener('appinstalled', () => {
  deferredPrompt = null;
  window.dispatchEvent(new CustomEvent('hx:installed'));
  showToast(currentLang === 'en' ? 'App installed.' : 'Đã cài ứng dụng.');
});
if ('serviceWorker' in navigator) {
  const registerShell = () => {
    navigator.serviceWorker.register('/sw.js', { scope: '/' }).catch(() => { /* insecure context or unsupported */ });
  };
  if (document.readyState === 'complete') registerShell();
  else window.addEventListener('load', registerShell, { once: true });
}

// Top loading bar for internal navigation
const progress = document.querySelector('#nav-progress');
function startProgress() { if (!progress) return; progress.classList.remove('done'); progress.classList.add('show'); }
function finishProgress() { if (!progress) return; progress.classList.add('done'); window.setTimeout(() => progress.classList.remove('show', 'done'), 260); }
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
      event.preventDefault(); posSearch.focus(); posSearch.select();
    }
  });
}

// Modal focus management: remember trigger, move focus inside, trap Tab, restore on close
let lastFocused = null;
let activeModal = null;
const focusableSelector = 'a[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';
function visibleFocusable(root) {
  return Array.from(root.querySelectorAll(focusableSelector)).filter((el) => {
    const r = el.getBoundingClientRect();
    return r.width > 0 && r.height > 0 && getComputedStyle(el).visibility !== 'hidden';
  });
}
function syncModalFocus() {
  const open = document.querySelector('.modal-root.open');
  if (open && open !== activeModal) {
    activeModal = open;
    lastFocused = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    const items = visibleFocusable(open);
    if (items.length > 0 && !open.contains(document.activeElement)) items[0].focus();
  } else if (!open && activeModal) {
    activeModal = null;
    if (lastFocused && document.contains(lastFocused)) lastFocused.focus();
    lastFocused = null;
  }
}
const modalObserver = new MutationObserver(syncModalFocus);
document.querySelectorAll('.modal-root').forEach((root) => modalObserver.observe(root, { attributes: true, attributeFilter: ['class'] }));
document.addEventListener('keydown', (event) => {
  const open = document.querySelector('.modal-root.open');
  if (!open) return;
  if (event.key === 'Escape') {
    // Pages handle their own Escape close; focus restore runs via observer.
    return;
  }
  if (event.key !== 'Tab') return;
  const items = visibleFocusable(open);
  if (items.length === 0) return;
  const first = items[0];
  const last = items[items.length - 1];
  if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last.focus(); }
  else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first.focus(); }
});
