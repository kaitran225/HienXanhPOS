import { initMusicBackground } from './music/background.js';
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
// In-app confirmation dialog (works in installed PWA/WebView where native confirm can be suppressed).
let confirmResolve = null;
let confirmRoot = null;
function ensureConfirmRoot() {
  if (confirmRoot) return confirmRoot;
  confirmRoot = document.createElement('div');
  confirmRoot.id = 'hx-confirm-root';
  confirmRoot.className = 'modal-root';
  document.body.appendChild(confirmRoot);
  modalObserver.observe(confirmRoot, { attributes: true, attributeFilter: ['class'] });
  confirmRoot.addEventListener('click', (event) => {
    const action = event.target.closest?.('[data-confirm-action]')?.dataset.confirmAction;
    if (action === 'cancel') closeHxConfirm(false);
    else if (action === 'ok') closeHxConfirm(true);
  });
  confirmRoot.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') { event.preventDefault(); closeHxConfirm(false); }
  });
  return confirmRoot;
}
function closeHxConfirm(result) {
  if (!confirmRoot || !confirmRoot.classList.contains('open')) return;
  confirmRoot.classList.remove('open');
  confirmRoot.innerHTML = '';
  document.body.classList.remove('modal-open');
  const resolve = confirmResolve;
  confirmResolve = null;
  if (resolve) resolve(result);
}
window.hxConfirm = (message, options = {}) => new Promise((resolve) => {
  if (confirmResolve) closeHxConfirm(false);
  const rootEl = ensureConfirmRoot();
  const title = options.title || 'Xác nhận xoá';
  const confirmLabel = options.confirmLabel || 'Xoá';
  confirmResolve = resolve;
  rootEl.setAttribute('role', 'alertdialog');
  rootEl.setAttribute('aria-modal', 'true');
  rootEl.setAttribute('aria-labelledby', 'hx-confirm-title');
  rootEl.setAttribute('aria-describedby', 'hx-confirm-message');
  rootEl.innerHTML = `<div class="backdrop" data-confirm-action="cancel"></div>
    <div class="modal-card confirm-card" role="document">
      <div class="modal-head">
        <div><h2 id="hx-confirm-title">${title}</h2><p>Thao tác này không thể hoàn tác.</p></div>
        <button type="button" class="icon-btn" data-confirm-action="cancel" aria-label="Đóng"><svg class="icon icon-sm" aria-hidden="true"><use href="#i-close"></use></svg></button>
      </div>
      <div class="modal-body"><p id="hx-confirm-message" class="confirm-message"></p></div>
      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" data-confirm-action="cancel">Huỷ</button>
        <button type="button" class="btn btn-danger" data-confirm-action="ok">${confirmLabel}</button>
      </div>
    </div>`;
  rootEl.querySelector('#hx-confirm-message').textContent = message || 'Bạn có chắc muốn tiếp tục?';
  rootEl.classList.add('open');
  document.body.classList.add('modal-open');
  requestAnimationFrame(() => rootEl.querySelector('.modal-actions [data-confirm-action="cancel"]')?.focus());
});
// Centered result dialog for server-side save/delete success or error messages.
let noticeRoot = null;
let noticeTimer = null;
function ensureNoticeRoot() {
  if (noticeRoot) return noticeRoot;
  noticeRoot = document.createElement('div');
  noticeRoot.id = 'hx-notice-root';
  noticeRoot.className = 'modal-root';
  document.body.appendChild(noticeRoot);
  noticeRoot.addEventListener('click', (event) => {
    if (event.target.closest?.('[data-notice-action="close"], .backdrop')) closeHxNotice();
  });
  noticeRoot.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') { event.preventDefault(); closeHxNotice(); }
  });
  return noticeRoot;
}
function closeHxNotice() {
  if (noticeTimer) { window.clearTimeout(noticeTimer); noticeTimer = null; }
  if (!noticeRoot || !noticeRoot.classList.contains('open')) return;
  noticeRoot.classList.remove('open');
  noticeRoot.innerHTML = '';
  if (!confirmRoot?.classList.contains('open')) document.body.classList.remove('modal-open');
}
window.hxNotice = (message, options = {}) => {
  const text = String(message || '').trim();
  if (!text) return;
  const isError = options.type === 'error';
  const defaultTitle = isError ? 'Không lưu được' : (text.startsWith('Đã xoá') ? 'Đã xoá' : text.startsWith('Đã nhập') ? 'Đã nhập' : 'Đã lưu thành công');
  const title = options.title || defaultTitle;
  const rootEl = ensureNoticeRoot();
  if (noticeTimer) window.clearTimeout(noticeTimer);
  rootEl.setAttribute('role', 'alertdialog');
  rootEl.setAttribute('aria-modal', 'true');
  rootEl.setAttribute('aria-labelledby', 'hx-notice-title');
  rootEl.setAttribute('aria-describedby', 'hx-notice-message');
  rootEl.innerHTML = `<div class="backdrop" data-notice-action="close"></div>
    <div class="modal-card notice-card ${isError ? 'error' : 'success'}" role="document">
      <div class="notice-icon" aria-hidden="true">${isError ? '!' : '✓'}</div>
      <div class="notice-body">
        <h2 id="hx-notice-title"></h2>
        <p id="hx-notice-message"></p>
      </div>
      <div class="modal-actions">
        <button type="button" class="btn btn-primary" data-notice-action="close">Đóng</button>
      </div>
    </div>`;
  rootEl.querySelector('#hx-notice-title').textContent = title;
  rootEl.querySelector('#hx-notice-message').textContent = text;
  rootEl.classList.add('open');
  document.body.classList.add('modal-open');
  requestAnimationFrame(() => rootEl.querySelector('[data-notice-action="close"].btn')?.focus());
  if (!isError) noticeTimer = window.setTimeout(closeHxNotice, 5000);
};
// Custom confirmation for destructive forms/buttons (capture phase).
document.addEventListener('submit', (event) => {
  const form = event.target.closest?.('form');
  const trigger = event.submitter?.closest?.('[data-confirm]') ?? event.target.closest?.('form[data-confirm]');
  if (!form || !trigger) return;
  if (form.dataset.confirmBypass === '1') { delete form.dataset.confirmBypass; return; }
  event.preventDefault();
  event.stopImmediatePropagation();
  const submitter = event.submitter;
  const message = trigger.dataset.confirm || 'Bạn có chắc muốn tiếp tục?';
  window.hxConfirm(message, { confirmLabel: trigger.dataset.confirmLabel || 'Xoá' }).then((ok) => {
    if (!ok) return;
    form.dataset.confirmBypass = '1';
    if (typeof form.requestSubmit === 'function') form.requestSubmit(submitter && form.contains(submitter) ? submitter : undefined);
    else form.submit();
    setTimeout(() => { delete form.dataset.confirmBypass; }, 0);
  });
}, true);
// Natural pull-to-refresh gesture for touch devices / installed PWA.
async function refreshApp() {
  try {
    if ('serviceWorker' in navigator) {
      const registrations = await navigator.serviceWorker.getRegistrations();
      await Promise.all(registrations.map((registration) => registration.update().catch(() => null)));
    }
  } catch { /* reload anyway */ }
  window.location.reload();
}
const PULL_TRIGGER = 52;
const pullIndicator = document.createElement('div');
pullIndicator.id = 'pull-refresh';
pullIndicator.className = 'pull-refresh';
pullIndicator.setAttribute('aria-hidden', 'true');
pullIndicator.innerHTML = '<svg class="icon icon-sm" aria-hidden="true"><use href="#i-refresh"></use></svg><span class="pull-refresh-label">Kéo để tải lại</span>';
document.body.appendChild(pullIndicator);
const pullLabel = pullIndicator.querySelector('.pull-refresh-label');
let pullStart = null;
let pullDistance = 0;
let pullArmed = true;
function canPullFrom(target) {
  if (document.body.classList.contains('modal-open') || document.querySelector('.modal-root.open')) return false;
  if (target?.closest?.('.bottom-nav, input, textarea, select, [contenteditable="true"]')) return false;
  if ((window.scrollY || document.documentElement.scrollTop || 0) > 0) return false;
  let node = target instanceof Element ? target : null;
  while (node && node !== document.body) {
    const style = getComputedStyle(node);
    if (/(auto|scroll)/.test(style.overflowY) && node.scrollHeight > node.clientHeight + 2 && node.scrollTop > 0) return false;
    node = node.parentElement;
  }
  return true;
}
function resetPull() {
  pullStart = null;
  pullDistance = 0;
  pullIndicator.classList.remove('visible', 'ready');
  pullIndicator.style.removeProperty('--pull');
  if (!pullIndicator.classList.contains('loading')) pullLabel.textContent = 'Kéo để tải lại';
}
document.addEventListener('touchstart', (event) => {
  if (event.touches.length !== 1 || !canPullFrom(event.target)) { pullStart = null; return; }
  const touch = event.touches[0];
  pullStart = { x: touch.clientX, y: touch.clientY };
  pullDistance = 0;
  pullArmed = true;
}, { passive: true });
document.addEventListener('touchmove', (event) => {
  if (!pullStart || !pullArmed || event.touches.length !== 1) return;
  const touch = event.touches[0];
  const dx = touch.clientX - pullStart.x;
  const dy = touch.clientY - pullStart.y;
  if (dy <= 0) { if (pullDistance > 0) resetPull(); return; }
  if (Math.abs(dx) > Math.abs(dy) && pullDistance === 0) { pullArmed = false; return; }
  if ((window.scrollY || document.documentElement.scrollTop || 0) > 0) { resetPull(); return; }
  if (pullDistance === 0) pullIndicator.classList.remove('loading');
  pullDistance = dy;
  const pull = Math.min(84, pullDistance * 0.55);
  pullIndicator.style.setProperty('--pull', `${pull}px`);
  pullIndicator.classList.add('visible');
  const ready = pull >= PULL_TRIGGER;
  pullIndicator.classList.toggle('ready', ready);
  pullLabel.textContent = ready ? 'Thả để tải lại' : 'Kéo để tải lại';
  if (event.cancelable) event.preventDefault();
}, { passive: false });
document.addEventListener('touchend', () => {
  if (!pullStart) return;
  const ready = pullDistance * 0.55 >= PULL_TRIGGER;
  pullStart = null;
  if (!ready) { resetPull(); return; }
  pullIndicator.classList.add('loading');
  pullIndicator.classList.remove('visible', 'ready');
  pullIndicator.style.setProperty('--pull', '0px');
  pullLabel.textContent = 'Đang tải lại...';
  refreshApp();
}, { passive: true });
document.addEventListener('touchcancel', resetPull, { passive: true });
document.querySelectorAll('#main > .card[role="status"], #main > .form-error[role="alert"]').forEach((node) => {
  const text = (node.textContent || '').trim();
  if (!text) return;
  const isError = node.classList.contains('form-error');
  node.hidden = true;
  node.setAttribute('aria-hidden', 'true');
  window.hxNotice(text, { type: isError ? 'error' : 'success' });
});

// VI/EN shell + page label toggle
const translations = {
  vi: {
    sell: 'Bán hàng', home: 'Trang chủ', orders: 'Đơn hàng', menu: 'Thực đơn', saleslog: 'Sổ bán',
    dashboard: 'Bảng điều khiển', brandHome: 'Hiên Xanh', todayLower: 'hôm nay', thisWeek: 'tuần này',
    today: 'Hôm nay', week7: '7 ngày', storeInfo: 'Thông tin quán', themeToggle: 'Sáng / tối',
    taxLoyalty: 'Thuế và tích điểm', music: 'Nhạc', languageInstall: 'Ngôn ngữ & cài đặt ứng dụng',
    langToggle: 'VI | EN',
    backupTitle: 'Sao lưu & khôi phục dữ liệu', backupHint: 'Xuất danh mục, thực đơn, nguyên liệu, công thức, khách hàng và bàn dưới dạng JSON. Khôi phục sẽ thay thế các bảng này.',
    exportJson: 'Xuất JSON', importJson: 'Nhập JSON'
  },
  en: {
    sell: 'Sell', home: 'Home', orders: 'Orders', menu: 'Menu', saleslog: 'Sales log',
    dashboard: 'Dashboard', brandHome: 'Hien Xanh', todayLower: 'today', thisWeek: 'this week',
    today: 'Today', week7: '7 days', storeInfo: 'Store information', themeToggle: 'Light / dark',
    taxLoyalty: 'Tax & loyalty', music: 'Music', languageInstall: 'Language & app install',
    langToggle: 'EN | VI',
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

// App-shell service worker: caches the shell so the installed app opens fast and stays current.
function showUpdateBar() {
  if (document.querySelector('#hx-update-bar')) return;
  const bar = document.createElement('div');
  bar.id = 'hx-update-bar';
  bar.className = 'update-bar';
  bar.setAttribute('role', 'status');
  bar.innerHTML = '<span>Đã có bản cập nhật mới</span><button type="button" class="btn btn-primary btn-sm">Tải lại</button>';
  bar.querySelector('button')?.addEventListener('click', () => window.location.reload());
  document.body.appendChild(bar);
}
if ('serviceWorker' in navigator) {
  const registerShell = () => {
    const hadController = Boolean(navigator.serviceWorker.controller);
    let notified = false;
    navigator.serviceWorker.addEventListener('controllerchange', () => {
      if (!hadController || notified) return;
      notified = true;
      showUpdateBar();
    });
    navigator.serviceWorker.register('/sw.js', { scope: '/' }).then((registration) => {
      const check = () => registration.update().catch(() => null);
      check();
      window.setInterval(check, 30 * 60 * 1000);
      document.addEventListener('visibilitychange', () => { if (!document.hidden) check(); });
    }).catch(() => { /* insecure context or unsupported */ });
  };
  if (document.readyState === 'complete') registerShell();
  else window.addEventListener('load', registerShell, { once: true });
}
// Returning to the installed app after a while reloads safe list pages so data stays fresh across devices.
let hiddenAt = 0;
const SAFE_SYNC_PATHS = new Set(['/', '/orders', '/saleslog', '/finance', '/reports', '/barista', '/customers', '/inventory', '/recipes', '/menu', '/menu/products', '/menu/categories', '/menu/discounts']);
function canAutoRefresh() {
  const url = new URL(window.location.href);
  if (!SAFE_SYNC_PATHS.has(url.pathname)) return false;
  if (url.searchParams.get('tab') === 'entry' || url.searchParams.has('editId') || url.searchParams.has('editPhone') || url.searchParams.has('handler')) return false;
  if (document.body.classList.contains('modal-open') || document.querySelector('.modal-root.open')) return false;
  if (window.__hxMusicAudio && !window.__hxMusicAudio.paused && !window.__hxMusicAudio.ended) return false;
  const active = document.activeElement;
  if (active && (/^(INPUT|TEXTAREA|SELECT)$/.test(active.tagName) || active.isContentEditable)) return false;
  return true;
}
document.addEventListener('visibilitychange', () => {
  if (document.hidden) { hiddenAt = Date.now(); return; }
  if (hiddenAt && Date.now() - hiddenAt >= 60000 && canAutoRefresh()) window.location.reload();
});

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
// Shared form UX: mobile numeric keyboards and double-submit protection.
function syncNumberInputMode(input) {
  if (!input || input.getAttribute('inputmode')) return;
  const step = input.getAttribute('step') || '1';
  input.setAttribute('inputmode', step === 'any' || step.includes('.') ? 'decimal' : 'numeric');
}
document.querySelectorAll('input[type="number"]').forEach(syncNumberInputMode);
document.addEventListener('focusin', (event) => {
  if (event.target.matches?.('input[type="number"]')) syncNumberInputMode(event.target);
});
document.addEventListener('submit', (event) => {
  const form = event.target;
  if (!(form instanceof HTMLFormElement)) return;
  if (form.dataset.submitting === '1') { event.preventDefault(); return; }
  const submitter = event.submitter || form.querySelector('button[type="submit"]:not([disabled]), input[type="submit"]:not([disabled])');
  if (!submitter) return;
  window.setTimeout(() => {
    if (event.defaultPrevented) return;
    form.dataset.submitting = '1';
    submitter.dataset.submitting = '1';
    if ('disabled' in submitter) submitter.disabled = true;
  }, 0);
});
window.addEventListener('pageshow', () => {
  document.querySelectorAll('[data-submitting="1"]').forEach((el) => {
    delete el.dataset.submitting;
    if ('disabled' in el && el.tagName !== 'FORM') el.disabled = false;
  });
});
initMusicBackground();
