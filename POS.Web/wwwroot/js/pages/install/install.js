// Custom PWA install flow: own button triggers the deferred install prompt when available,
// with a short platform-specific fallback instead of pointing at browser menus.
const btn = document.querySelector('#install-app-btn');
const btnLabel = document.querySelector('#install-btn-label');
const statusEl = document.querySelector('#install-status');
const guide = document.querySelector('#install-guide');
const guideLead = document.querySelector('#install-guide-lead');
const tipEl = document.querySelector('#install-tip');
const installedNote = document.querySelector('#install-installed-note');

const ua = navigator.userAgent || '';
const touchMac = /Macintosh/.test(ua) && navigator.maxTouchPoints > 1;
const platform = /iPhone|iPad|iPod/i.test(ua) || touchMac ? 'ios' : /Android/i.test(ua) ? 'android' : 'desktop';
const secure = window.isSecureContext !== false;
const readyLead = 'Bấm Tải ứng dụng phía trên rồi chọn Cài đặt trong hộp thoại hiện ra.';
const tips = {
  ios: 'Mở trang này bằng Safari, bấm nút Chia sẻ rồi chọn “Thêm vào MH chính”.',
  android: secure
    ? 'Mở trang này bằng Chrome rồi bấm lại “Tải ứng dụng”.'
    : 'Trình duyệt chỉ cài ứng dụng khi máy chủ chạy HTTPS. Bạn vẫn có thể dùng ứng dụng trực tiếp trên trình duyệt.',
  desktop: secure
    ? 'Mở trang này bằng Chrome hoặc Edge rồi bấm lại “Tải ứng dụng”.'
    : 'Trình duyệt chỉ cài ứng dụng khi trang chạy HTTPS hoặc trên localhost. Bạn vẫn có thể dùng ứng dụng trực tiếp trên trình duyệt.'
};

function isStandalone() {
  return window.matchMedia('(display-mode: standalone)').matches || window.navigator.standalone === true;
}

function setStatus(text) {
  if (statusEl) statusEl.textContent = text;
}

function setGuide({ lead, tip = null, note = null }) {
  if (guideLead) {
    guideLead.hidden = lead == null;
    if (lead != null) guideLead.textContent = lead;
  }
  if (tipEl) {
    tipEl.hidden = !tip;
    tipEl.textContent = tip || '';
  }
  if (installedNote) installedNote.hidden = !note;
}

function renderReady() {
  if (!btn) return;
  btn.disabled = false;
  if (btnLabel) btnLabel.textContent = 'Tải ứng dụng';
  setStatus('Có thể cài ứng dụng lên thiết bị này.');
  setGuide({ lead: readyLead });
}

function renderInstalled() {
  if (!btn) return;
  btn.disabled = true;
  if (btnLabel) btnLabel.textContent = 'Đã cài ứng dụng';
  setStatus('Ứng dụng đã được cài trên thiết bị này.');
  setGuide({ lead: null, note: true });
}

function renderUnavailable(message) {
  if (btn) btn.disabled = false;
  if (btnLabel) btnLabel.textContent = 'Tải ứng dụng';
  setStatus(message || 'Trình duyệt chưa hỗ trợ cài trực tiếp.');
  setGuide({ lead: `Trên thiết bị này: ${tips[platform]}` });
}

function boot() {
  if (isStandalone()) renderInstalled();
  else if (window.hxInstallAvailable?.()) renderReady();
  else renderUnavailable('Trình duyệt chưa sẵn sàng cài đặt. Bấm Tải ứng dụng để xem hướng dẫn.');
}

window.addEventListener('hx:install-available', () => {
  if (!isStandalone()) renderReady();
});
window.addEventListener('hx:installed', renderInstalled);

btn?.addEventListener('click', async () => {
  if (isStandalone()) {
    renderInstalled();
    return;
  }
  if (!window.hxInstallAvailable?.()) {
    renderUnavailable('Xem hướng dẫn bên dưới để thêm ứng dụng vào thiết bị.');
    guide?.scrollIntoView({ behavior: 'smooth', block: 'start' });
    return;
  }
  setStatus('Đang mở hộp thoại cài đặt…');
  const result = await window.hxInstallApp?.();
  if (result?.outcome === 'accepted' || isStandalone()) renderInstalled();
  else if (result?.outcome === 'dismissed') renderUnavailable('Bạn đã huỷ cài đặt. Bấm Tải ứng dụng để thử lại.');
  else renderUnavailable();
});

boot();
