import { apiFetch } from '../../core/api.js';
import { createCart } from './cart.js';
import { computeTotals } from './totals.js';
import { cartHtml, categoryChipsHtml, esc, icon, mobileCartBarHtml, money, productCardsHtml } from './render.js';
import { closeModal, openCustomizer, productOptionGroups } from './customizer.js';

const dataEl = document.querySelector('#pos-data');
const catalog = dataEl ? JSON.parse(dataEl.textContent || '{}') : { items: [], categories: [], optionGroups: [] };
const cart = createCart();
const state = { search: '', categoryId: 'all', taxRate: Number(catalog.taxRate || 0), taxName: catalog.taxName || 'VAT', checkout: null };
let requestKey = null;
let requestSignature = null;
let splitCount = 2;
const grid = document.querySelector('#product-grid');
const chips = document.querySelector('#category-chips');
const panel = document.querySelector('#cart-panel');
const modalRoot = document.querySelector('#modal-root');
const searchInput = document.querySelector('#pos-search');
const toolbar = document.querySelector('.pos-toolbar');
const cartBar = document.querySelector('#mobile-cart-bar');
const TABS_KEY = 'hx-pos-tabs';

function filteredItems() {
  const q = state.search.trim().toLowerCase();
  return (catalog.items || []).filter((i) => {
    if (state.categoryId !== 'all' && String(i.categoryId) !== String(state.categoryId)) return false;
    if (!q) return true;
    return [i.name, i.englishName, i.description, i.code, i.barcode].some((v) => String(v || '').toLowerCase().includes(q));
  });
}
function totals() { return computeTotals(cart.lines, state.taxRate); }
function heldTabs() {
  try { const value = JSON.parse(localStorage.getItem(TABS_KEY) || '[]'); return Array.isArray(value) ? value : []; } catch { return []; }
}
function saveHeldTabs(tabs) { try { localStorage.setItem(TABS_KEY, JSON.stringify(tabs)); } catch { /* ignore */ } }
function renderProducts() {
  grid?.removeAttribute('aria-busy');
  if (grid) grid.innerHTML = productCardsHtml(filteredItems());
  if (chips) chips.innerHTML = categoryChipsHtml(catalog.categories || [], state.categoryId);
}
function renderCart() {
  const t = totals();
  if (panel) panel.innerHTML = cartHtml(cart, t, state.taxRate, heldTabs().length, state.taxName);
  if (cartBar) cartBar.innerHTML = mobileCartBarHtml(cart, t);
}
function renderAll() { renderProducts(); renderCart(); }
function newKey() {
  if (globalThis.crypto?.randomUUID) return crypto.randomUUID();
  return 'req-' + Date.now().toString(36) + '-' + Math.random().toString(36).slice(2, 12);
}
function openModal(html) {
  modalRoot.innerHTML = html;
  modalRoot.classList.add('open');
  document.body.classList.add('modal-open');
}

function localToday() {
  const d = new Date();
  const pad = (n) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}
function activeCoupons() {
  const today = localToday();
  return (catalog.discounts || []).filter((d) => !d.isDisabled && String(d.startDate || '') <= today && today <= String(d.endDate || ''));
}
function checkoutTotals() {
  return computeTotals(cart.lines, state.taxRate, state.checkout?.coupon?.percentage || 0);
}
function quickAmountsHtml(grand) {
  return [grand, 50000, 100000, 200000, 500000].map((v) =>
    `<button type="button" class="btn btn-secondary btn-sm" data-action="quick-amount" data-amount="${v}">${v === grand ? 'Đủ tiền' : money(v)}</button>`).join('');
}
function openCheckoutModal() {
  if (!cart.lines.length) return;
  const t = totals();
  state.checkout = { method: 'Cash', amount: t.grand, content: `HX${Date.now().toString(36).toUpperCase()}`, coupon: null };
  const bankLines = [catalog.bankName, catalog.bankAccountNo, catalog.bankAccountName].filter(Boolean);
  const coupons = activeCoupons();
  openModal(`<div class="backdrop" data-action="close-modal"></div>
    <div class="modal-card" role="dialog" aria-modal="true" aria-label="Thanh toán">
      <div class="modal-head"><div><h2>Thanh toán</h2><p id="checkout-summary">${t.qty} món • ${money(t.grand)}</p></div>
        <button type="button" class="icon-btn" data-action="close-modal" aria-label="Đóng">${icon('close')}</button></div>
      <div class="modal-body">
        <div class="payment-methods">
          ${[['Cash', 'Tiền mặt', 'cash'], ['Transfer', 'Chuyển khoản', 'transfer'], ['QR', 'VietQR', 'qr'], ['Card', 'Thẻ', 'card']].map(([id, label, ic]) =>
            `<button type="button" class="payment-method ${id === 'Cash' ? 'active' : ''}" data-action="payment-method" data-method="${id}">${icon(ic)}<span>${label}</span></button>`).join('')}
        </div>
        <div class="qr-panel" id="qr-panel" hidden>
          <div><strong>${icon('qr', 'icon-sm')} Chuyển khoản / VietQR</strong></div>
          <div class="qr-line"><span>Số tiền</span><strong id="qr-amount">${money(t.grand)}</strong></div>
          <div class="qr-line"><span>Nội dung</span><code id="qr-content">${esc(state.checkout.content)}</code></div>
          ${bankLines.length ? `<div class="qr-line"><span>Ngân hàng</span><span>${esc(bankLines.join(' • '))}</span></div>` : '<p class="hint">Quét mã VietQR hoặc chuyển khoản đúng số tiền và nội dung.</p>'}
          <button type="button" class="btn btn-secondary btn-sm" data-action="copy-qr">Chép nội dung</button>
        </div>
        <div class="field">
          <label for="checkout-coupon">Mã giảm giá</label>
          <div class="coupon-apply">
            <input id="checkout-coupon" class="input" list="checkout-coupon-list" placeholder="${coupons.length ? 'Nhập mã giảm giá' : 'Chưa có mã giảm giá'}" autocomplete="off">
            <button type="button" class="btn btn-secondary" id="apply-coupon">Áp dụng</button>
          </div>
          <datalist id="checkout-coupon-list">${coupons.map((d) => `<option value="${esc(d.name)}">${esc(d.percentage)}%</option>`).join('')}</datalist>
          <div class="hint" id="coupon-status" role="status"></div>
        </div>
        <div class="field"><label for="checkout-amount">Khách đưa <span class="hint">(mặc định đúng tiền)</span></label>
          <input id="checkout-amount" class="input" type="number" min="0" step="1000" value="${t.grand}"></div>
        <div class="quick-amounts" id="checkout-quick">${quickAmountsHtml(t.grand)}</div>
        <div class="coupon-line" id="coupon-line" hidden><span>Giảm giá (<span id="coupon-label"></span>)</span><strong id="coupon-amount"></strong></div>
        <div class="change-line"><span>Tiền thừa</span><span id="change-amount">${money(0)}</span></div>
        <div class="field"><label for="checkout-note">Ghi chú đơn</label><input id="checkout-note" class="input" placeholder="Ghi chú cho quầy/bếp (tuỳ chọn)"></div>
        <div class="form-error" id="checkout-error" role="alert"></div>
      </div>
      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" data-action="close-modal">Huỷ</button>
        <button type="button" class="btn btn-primary" id="confirm-checkout">${icon('card', 'icon-sm')} Xác nhận thanh toán</button>
      </div>
    </div>`);
  const amountInput = document.querySelector('#checkout-amount');
  const updateChange = () => {
    const amount = Number(amountInput?.value) || 0;
    state.checkout.amount = amount;
    const current = checkoutTotals();
    const el = document.querySelector('#change-amount');
    if (el) el.textContent = money(Math.max(0, amount - current.grand));
  };
  const refreshCheckout = () => {
    const current = checkoutTotals();
    const summary = document.querySelector('#checkout-summary');
    if (summary) summary.textContent = `${current.qty} món • ${money(current.grand)}`;
    const qrAmount = document.querySelector('#qr-amount');
    if (qrAmount) qrAmount.textContent = money(current.grand);
    const discountLine = document.querySelector('#coupon-line');
    const discountLabel = document.querySelector('#coupon-label');
    const discountAmount = document.querySelector('#coupon-amount');
    if (discountLine) discountLine.hidden = !(current.discount > 0);
    if (discountLabel) discountLabel.textContent = state.checkout.coupon?.code || '';
    if (discountAmount) discountAmount.textContent = `-${money(current.discount)}`;
    const quickEl = document.querySelector('#checkout-quick');
    if (quickEl) quickEl.innerHTML = quickAmountsHtml(current.grand);
    if (amountInput) amountInput.value = current.grand;
    updateChange();
  };
  const applyCoupon = () => {
    if (!state.checkout) return;
    const input = document.querySelector('#checkout-coupon');
    const status = document.querySelector('#coupon-status');
    const code = (input?.value || '').trim();
    if (!code) {
      state.checkout.coupon = null;
      if (status) status.textContent = '';
      refreshCheckout();
      return;
    }
    const coupon = activeCoupons().find((d) => String(d.name || '').toLowerCase() === code.toLowerCase());
    if (!coupon) {
      state.checkout.coupon = null;
      if (status) status.textContent = 'Mã giảm giá không hợp lệ hoặc đã hết hạn.';
      refreshCheckout();
      return;
    }
    state.checkout.coupon = { code: coupon.name, percentage: Number(coupon.percentage || 0) };
    if (input) input.value = coupon.name;
    if (status) status.textContent = `Đã áp dụng ${coupon.name}: giảm ${coupon.percentage}%`;
    refreshCheckout();
  };
  document.querySelector('#apply-coupon')?.addEventListener('click', applyCoupon);
  document.querySelector('#checkout-coupon')?.addEventListener('keydown', (event) => {
    if (event.key === 'Enter') { event.preventDefault(); applyCoupon(); }
  });
  amountInput?.addEventListener('input', updateChange);
  updateChange();
  document.querySelector('#confirm-checkout')?.addEventListener('click', submitCheckout);
}
async function submitCheckout() {
  const t = checkoutTotals();
  const errorEl = document.querySelector('#checkout-error');
  const btn = document.querySelector('#confirm-checkout');
  if (errorEl) errorEl.textContent = '';
  const amountPaid = Number(document.querySelector('#checkout-amount')?.value ?? t.grand) || 0;
  if (state.checkout.method === 'Cash' && amountPaid < t.grand) {
    if (errorEl) errorEl.textContent = 'Tiền khách đưa chưa đủ.';
    return;
  }
  const payload = {
    lines: cart.lines.map((l) => ({ menuItemId: l.menuItemId, quantity: l.qty, isCombo: false, note: l.note, optionValueIds: l.options.map((o) => o.id) })),
    serviceType: 'Takeaway', deliveryAddress: null, deliveryFee: 0, phoneNumber: null, customerId: null, customerName: null,
    couponCode: state.checkout.coupon?.code || null, redeemPoints: 0,
    note: document.querySelector('#checkout-note')?.value.trim() || null,
    paymentMethod: state.checkout.method, amountPaid
  };
  const signature = JSON.stringify(payload);
  if (!requestKey || requestSignature !== signature) { requestSignature = signature; requestKey = newKey(); }
  payload.clientRequestId = requestKey;
  if (btn) btn.disabled = true;
  try {
    const res = await apiFetch('/api/pos/checkout', { method: 'POST', body: payload });
    cart.clear(); requestKey = null; requestSignature = null; state.checkout = null;
    renderAll(); showReceipt(res.receipt);
  } catch (err) {
    if (errorEl) errorEl.textContent = err.message;
    if (btn) btn.disabled = false;
  }
}
function showReceipt(receipt) {
  openModal(`<div class="backdrop" data-action="close-modal"></div>
    <div class="modal receipt-modal" role="dialog" aria-modal="true" aria-label="Hoá đơn">
      <div class="modal-head"><div><h2>Hoá đơn #${receipt?.orderId ?? ''}</h2><p>${esc(receipt?.createdAt ? new Date(receipt.createdAt).toLocaleString('vi-VN') : '')}</p></div>
        <button type="button" class="icon-btn" data-action="close-modal" aria-label="Đóng">${icon('close')}</button></div>
      <div class="modal-body"><pre class="receipt-text receipt-paper">${esc(receipt?.text || '')}</pre></div>
      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" data-action="print-receipt">${icon('print', 'icon-sm')} In hoá đơn</button>
        <button type="button" class="btn btn-primary" data-action="close-modal">Xong</button>
      </div>
    </div>`);
}

function openTabsModal() {
  const tabs = heldTabs();
  const rows = tabs.length === 0
    ? '<p class="hint">Chưa có đơn nào được giữ.</p>'
    : tabs.map((tab) => `<div class="held-tab-row">
        <div><strong>${esc(tab.label || 'Đơn giữ')}</strong><div class="muted">${new Date(tab.createdAt).toLocaleString('vi-VN')} • ${tab.qty} món • ${money(tab.grand)}</div></div>
        <div class="row-actions">
          <button type="button" class="btn btn-primary btn-sm" data-action="tab-restore" data-id="${esc(tab.id)}">Mở</button>
          <button type="button" class="btn btn-ghost btn-sm" data-action="tab-delete" data-id="${esc(tab.id)}" aria-label="Xoá đơn giữ">Xoá</button>
        </div>
      </div>`).join('');
  openModal(`<div class="backdrop" data-action="close-modal"></div>
    <div class="modal-card" role="dialog" aria-modal="true" aria-label="Đơn đã giữ">
      <div class="modal-head"><div><h2>Đơn đã giữ</h2><p>Mở lại để tiếp tục thanh toán</p></div>
        <button type="button" class="icon-btn" data-action="close-modal" aria-label="Đóng">${icon('close')}</button></div>
      <div class="modal-body held-tab-list">${rows}</div>
    </div>`);
}

function openSplitModal() {
  const t = totals();
  if (!cart.lines.length) return;
  const render = () => {
    const per = Math.round(t.grand / splitCount);
    const remainder = Math.round(t.grand) - per * splitCount;
    const box = document.querySelector('#split-values');
    if (box) box.innerHTML = `<div class="split-row"><span>Số người</span><div class="qty-stepper">
        <button type="button" data-action="split-step" data-delta="-1" aria-label="Giảm">${icon('minus', 'icon-sm')}</button>
        <span>${splitCount}</span>
        <button type="button" data-action="split-step" data-delta="1" aria-label="Tăng">${icon('plus', 'icon-sm')}</button>
      </div></div>
      <div class="split-row total"><span>Mỗi người</span><strong>${money(per)}</strong></div>
      ${remainder > 0 ? `<p class="hint">Còn lẻ ${money(remainder)} (làm tròn).</p>` : ''}`;
    const lbl = document.querySelector('#split-people');
    if (lbl) lbl.textContent = String(splitCount);
  };
  openModal(`<div class="backdrop" data-action="close-modal"></div>
    <div class="modal-card" role="dialog" aria-modal="true" aria-label="Chia bill">
      <div class="modal-head"><div><h2>Chia bill</h2><p>Tổng ${money(t.grand)}</p></div>
        <button type="button" class="icon-btn" data-action="close-modal" aria-label="Đóng">${icon('close')}</button></div>
      <div class="modal-body" id="split-values"></div>
      <div class="modal-actions"><button type="button" class="btn btn-primary" data-action="close-modal">Xong</button></div>
    </div>`);
  render();
  state.splitRender = render;
}

function openScanModal() {
  openModal(`<div class="backdrop" data-action="close-modal"></div>
    <div class="modal-card" role="dialog" aria-modal="true" aria-label="Quét mã sản phẩm">
      <div class="modal-head"><div><h2>Quét mã sản phẩm</h2><p>Nhập hoặc quét barcode/mã món</p></div>
        <button type="button" class="icon-btn" data-action="close-modal" aria-label="Đóng">${icon('close')}</button></div>
      <div class="modal-body">
        <div class="field"><label for="scan-code">Mã vạch / mã món</label>
          <input id="scan-code" class="input" autocomplete="off" placeholder="VD: CF-DEN hoặc barcode..."></div>
        <div class="form-error" id="scan-error" role="alert"></div>
        <p class="hint">Máy quét USB/Bluetooth hoạt động như bàn phím: quét mã rồi nhấn Enter.</p>
      </div>
      <div class="modal-actions"><button type="button" class="btn btn-secondary" data-action="close-modal">Huỷ</button>
        <button type="button" class="btn btn-primary" data-action="scan-submit">Tìm món</button></div>
    </div>`);
  setTimeout(() => document.querySelector('#scan-code')?.focus(), 0);
}
function submitScan() {
  const input = document.querySelector('#scan-code');
  const error = document.querySelector('#scan-error');
  const code = (input?.value || '').trim().toLowerCase();
  if (!code) return;
  const item = (catalog.items || []).find((i) =>
    String(i.code || '').toLowerCase() === code || String(i.barcode || '').toLowerCase() === code || String(i.id) === code) ||
    (catalog.items || []).find((i) => String(i.name || '').toLowerCase().includes(code));
  if (!item) { if (error) error.textContent = 'Không tìm thấy sản phẩm với mã này.'; return; }
  if (item.isAvailable === false) { if (error) error.textContent = 'Món này đang ngừng bán.'; return; }
  closeModal();
  if (productOptionGroups(catalog, item).length > 0) openCustomizer(catalog, item, addToCart);
  else addToCart(item);
  window.hxToast?.(`Đã thêm ${item.name}`);
}

function addToCart(item, options = [], note = null) { cart.add(item, options, note); renderAll(); }

function updateQrPanel() {
  const panelEl = document.querySelector('#qr-panel');
  if (!panelEl || !state.checkout) return;
  const isQr = ['QR', 'Transfer'].includes(state.checkout.method);
  panelEl.hidden = !isQr;
}

document.addEventListener('click', (event) => {
  const close = event.target.closest('[data-action="close-modal"]');
  if (close) { closeModal(); return; }
  const cat = event.target.closest('[data-action="set-category"]');
  if (cat) { state.categoryId = cat.dataset.id; renderProducts(); return; }
  const add = event.target.closest('[data-action="product-add"]');
  if (add) {
    const item = (catalog.items || []).find((i) => String(i.id) === add.dataset.id);
    if (!item) return;
    if (item.isAvailable === false) { window.hxToast?.('Món này đang ngừng bán.', 'warn'); return; }
    if (productOptionGroups(catalog, item).length > 0) openCustomizer(catalog, item, addToCart);
    else addToCart(item);
    return;
  }
  const inc = event.target.closest('[data-action="cart-inc"]');
  if (inc) { cart.inc(inc.dataset.uid); renderAll(); return; }
  const dec = event.target.closest('[data-action="cart-dec"]');
  if (dec) { cart.dec(dec.dataset.uid); renderAll(); return; }
  const remove = event.target.closest('[data-action="cart-remove"]');
  if (remove) { cart.remove(remove.dataset.uid); renderAll(); return; }
  if (event.target.closest('[data-action="clear-cart"]')) {
    if (!cart.lines.length) return;
    const message = 'Xoá toàn bộ giỏ hàng hiện tại?';
    const clear = () => { cart.clear(); renderAll(); };
    if (window.hxConfirm) window.hxConfirm(message, { title: 'Xoá giỏ hàng', confirmLabel: 'Xoá hết' }).then((ok) => { if (ok) clear(); });
    else if (window.confirm(message)) clear();
    return;
  }
  if (event.target.closest('[data-action="open-cart"]')) { panel?.classList.add('open'); document.querySelector('#cart-backdrop')?.classList.add('show'); return; }
  if (event.target.closest('[data-action="close-cart"]')) { panel?.classList.remove('open'); document.querySelector('#cart-backdrop')?.classList.remove('show'); return; }
  if (event.target.closest('#open-checkout')) { openCheckoutModal(); return; }
  if (event.target.closest('[data-action="hold-cart"]')) {
    if (!cart.lines.length) return;
    const t = totals();
    const tabs = heldTabs();
    tabs.unshift({ id: Date.now().toString(36) + Math.random().toString(36).slice(2, 5), label: `Đơn giữ ${new Date().toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' })}`, createdAt: new Date().toISOString(), qty: t.qty, grand: t.grand, lines: JSON.parse(JSON.stringify(cart.lines)) });
    saveHeldTabs(tabs); cart.clear(); renderAll(); window.hxToast?.('Đã giữ đơn. Mở "Đơn giữ" để tiếp tục.');
    return;
  }
  if (event.target.closest('[data-action="open-tabs"]')) { openTabsModal(); return; }
  const restore = event.target.closest('[data-action="tab-restore"]');
  if (restore) {
    const tabs = heldTabs();
    const idx = tabs.findIndex((tab) => tab.id === restore.dataset.id);
    if (idx === -1) return;
    const tab = tabs[idx];
    tabs.splice(idx, 1); saveHeldTabs(tabs);
    cart.clear();
    const base = Date.now();
    (tab.lines || []).forEach((line, i) => cart.lines.push({ ...line, uid: `l${base}${i}` }));
    closeModal(); renderAll(); window.hxToast?.('Đã mở lại đơn giữ.');
    return;
  }
  const deleteTab = event.target.closest('[data-action="tab-delete"]');
  if (deleteTab) {
    saveHeldTabs(heldTabs().filter((tab) => tab.id !== deleteTab.dataset.id));
    openTabsModal(); renderCart(); return;
  }
  if (event.target.closest('[data-action="split-bill"]')) { openSplitModal(); return; }
  const splitStep = event.target.closest('[data-action="split-step"]');
  if (splitStep) {
    splitCount = Math.min(20, Math.max(2, splitCount + Number(splitStep.dataset.delta || 0)));
    state.splitRender?.();
    return;
  }
  if (event.target.closest('[data-action="open-scan"]')) { openScanModal(); return; }
  if (event.target.closest('[data-action="scan-submit"]')) { submitScan(); return; }
  if (event.target.closest('[data-action="print-receipt"]')) { window.print(); return; }
  const method = event.target.closest('[data-action="payment-method"]');
  if (method && state.checkout) {
    state.checkout.method = method.dataset.method;
    modalRoot.querySelectorAll('.payment-method').forEach((b) => b.classList.toggle('active', b === method));
    updateQrPanel();
    return;
  }
  const quick = event.target.closest('[data-action="quick-amount"]');
  if (quick) {
    const input = document.querySelector('#checkout-amount');
    if (input) { input.value = quick.dataset.amount; input.dispatchEvent(new Event('input', { bubbles: true })); }
    return;
  }
  if (event.target.closest('[data-action="copy-qr"]')) {
    const content = state.checkout?.content || '';
    navigator.clipboard?.writeText(content).then(() => window.hxToast?.('Đã chép nội dung chuyển khoản.')).catch(() => {});
  }
});
searchInput?.addEventListener('input', () => { state.search = searchInput.value; renderProducts(); });
document.querySelector('#pos-search-close')?.addEventListener('click', () => {
  state.search = ''; if (searchInput) searchInput.value = ''; toolbar?.classList.remove('search-open'); renderProducts();
});
document.addEventListener('keydown', (event) => {
  if (event.key === 'Escape') { closeModal(); panel?.classList.remove('open'); document.querySelector('#cart-backdrop')?.classList.remove('show'); return; }
  if (event.key === 'Enter' && (event.ctrlKey || event.metaKey) && document.querySelector('#confirm-checkout')) {
    event.preventDefault();
    document.querySelector('#confirm-checkout')?.click();
    return;
  }
  if (event.key === 'F2') {
    event.preventDefault();
    if (!modalRoot.classList.contains('open') && cart.lines.length) openCheckoutModal();
    return;
  }
  if (event.key === 'Enter' && document.activeElement?.id === 'scan-code') { event.preventDefault(); submitScan(); }
});
renderAll();
