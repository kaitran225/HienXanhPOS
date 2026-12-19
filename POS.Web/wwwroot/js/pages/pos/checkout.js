import { apiFetch } from '../../core/api.js';
import { createCart } from './cart.js';
import { computeTotals } from './totals.js';
import { cartHtml, categoryChipsHtml, esc, icon, mobileCartBarHtml, money, productCardsHtml } from './render.js';
import { closeModal, openCustomizer, productOptionGroups } from './customizer.js';

const dataEl = document.querySelector('#pos-data');
const catalog = dataEl ? JSON.parse(dataEl.textContent || '{}') : { items: [], categories: [], optionGroups: [] };
const cart = createCart();
const state = { search: '', categoryId: 'all', taxRate: Number(catalog.taxRate || 0), checkout: null };
let requestKey = null;
let requestSignature = null;

const grid = document.querySelector('#product-grid');
const chips = document.querySelector('#category-chips');
const panel = document.querySelector('#cart-panel');
const modalRoot = document.querySelector('#modal-root');
const searchInput = document.querySelector('#pos-search');
const toolbar = document.querySelector('.pos-toolbar');
const cartBar = document.querySelector('#mobile-cart-bar');

function filteredItems() {
  const q = state.search.trim().toLowerCase();
  return (catalog.items || []).filter((i) => {
    if (state.categoryId !== 'all' && String(i.categoryId) !== String(state.categoryId)) return false;
    return !q || i.name.toLowerCase().includes(q);
  });
}

function totals() {
  return computeTotals(cart.lines, state.taxRate);
}

function renderProducts() {
  grid?.removeAttribute('aria-busy');
  if (grid) grid.innerHTML = productCardsHtml(filteredItems());
  if (chips) chips.innerHTML = categoryChipsHtml(catalog.categories || [], state.categoryId);
}

function renderCart() {
  const t = totals();
  if (panel) panel.innerHTML = cartHtml(cart, t, state.taxRate);
  if (cartBar) cartBar.innerHTML = mobileCartBarHtml(cart, t);
}

function renderAll() {
  renderProducts();
  renderCart();
}

function newKey() {
  if (globalThis.crypto?.randomUUID) return crypto.randomUUID();
  return 'req-' + Date.now().toString(36) + '-' + Math.random().toString(36).slice(2, 12);
}

function openCheckoutModal() {
  if (!cart.lines.length) return;
  const t = totals();
  state.checkout = { method: 'Cash', amount: t.grand };
  modalRoot.innerHTML = `<div class="backdrop" data-action="close-modal"></div>
    <div class="modal-card" role="dialog" aria-modal="true" aria-label="Thanh toán">
      <div class="modal-head"><div><h2>Thanh toán</h2><p>${t.qty} món • ${money(t.grand)}</p></div>
        <button type="button" class="icon-btn" data-action="close-modal" aria-label="Đóng">${icon('close')}</button></div>
      <div class="modal-body">
        <div class="payment-methods">
          ${[['Cash', 'Tiền mặt', 'cash'], ['Transfer', 'Chuyển khoản', 'transfer'], ['QR', 'QR', 'qr'], ['Card', 'Thẻ', 'card']].map(([id, label, ic]) =>
            `<button type="button" class="payment-method ${id === 'Cash' ? 'active' : ''}" data-action="payment-method" data-method="${id}">${icon(ic)}<span>${label}</span></button>`).join('')}
        </div>
        <div class="field"><label for="checkout-amount">Khách đưa <span class="hint">(mặc định đúng tiền)</span></label>
          <input id="checkout-amount" class="input" type="number" min="0" step="1000" value="${t.grand}"></div>
        ${['Cash'].includes('Cash') ? `<div class="quick-amounts">${[t.grand, 50000, 100000, 200000, 500000].map((v) => `<button type="button" class="btn btn-secondary btn-sm" data-action="quick-amount" data-amount="${v}">${v === t.grand ? 'Đủ tiền' : money(v)}</button>`).join('')}</div>` : ''}
        <div class="change-line"><span>Tiền thừa</span><span id="change-amount">${money(0)}</span></div>
        <div class="field"><label for="checkout-note">Ghi chú đơn</label><input id="checkout-note" class="input" placeholder="Ghi chú cho quầy/bếp (tuỳ chọn)"></div>
        <div class="form-error" id="checkout-error" role="alert"></div>
      </div>
      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" data-action="close-modal">Huỷ</button>
        <button type="button" class="btn btn-primary" id="confirm-checkout">${icon('check')} Xác nhận thanh toán</button>
      </div>
    </div>`;
  modalRoot.classList.add('open');
  document.body.classList.add('modal-open');
  const amountInput = document.querySelector('#checkout-amount');
  const updateChange = () => {
    const amount = Number(amountInput?.value) || 0;
    state.checkout.amount = amount;
    const change = Math.max(0, amount - t.grand);
    const el = document.querySelector('#change-amount');
    if (el) el.textContent = money(change);
  };
  amountInput?.addEventListener('input', updateChange);
  updateChange();
  document.querySelector('#confirm-checkout')?.addEventListener('click', submitCheckout);
}

async function submitCheckout() {
  const t = totals();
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
    serviceType: 'Takeaway',
    deliveryAddress: null,
    deliveryFee: 0,
    phoneNumber: null,
    customerId: null,
    customerName: null,
    couponCode: null,
    redeemPoints: 0,
    note: document.querySelector('#checkout-note')?.value.trim() || null,
    paymentMethod: state.checkout.method,
    amountPaid
  };
  const signature = JSON.stringify(payload);
  if (!requestKey || requestSignature !== signature) {
    requestSignature = signature;
    requestKey = newKey();
  }
  payload.clientRequestId = requestKey;
  if (btn) btn.disabled = true;
  try {
    const res = await apiFetch('/api/pos/checkout', { method: 'POST', body: payload });
    cart.clear();
    requestKey = null;
    requestSignature = null;
    state.checkout = null;
    renderAll();
    showReceipt(res.receipt);
  } catch (err) {
    if (errorEl) errorEl.textContent = err.message;
    if (btn) btn.disabled = false;
  }
}

function showReceipt(receipt) {
  modalRoot.innerHTML = `<div class="backdrop" data-action="close-modal"></div>
    <div class="modal receipt-modal" role="dialog" aria-modal="true" aria-label="Hoá đơn">
      <div class="modal-head"><div><h2>Hoá đơn #${receipt?.orderId ?? ''}</h2><p>${esc(receipt?.createdAt ? new Date(receipt.createdAt).toLocaleString('vi-VN') : '')}</p></div>
        <button type="button" class="icon-btn" data-action="close-modal" aria-label="Đóng">${icon('close')}</button></div>
      <div class="modal-body"><pre class="receipt-text">${esc(receipt?.text || '')}</pre></div>
      <div class="modal-actions"><button type="button" class="btn btn-primary" data-action="close-modal">Xong</button></div>
    </div>`;
  modalRoot.classList.add('open');
  document.body.classList.add('modal-open');
}

function addToCart(item, options = [], note = null) {
  cart.add(item, options, note);
  renderAll();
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
  if (event.target.closest('[data-action="clear-cart"]')) { cart.clear(); renderAll(); return; }
  if (event.target.closest('[data-action="open-cart"]')) { panel?.classList.add('open'); document.querySelector('#cart-backdrop')?.classList.add('show'); return; }
  if (event.target.closest('[data-action="close-cart"]')) { panel?.classList.remove('open'); document.querySelector('#cart-backdrop')?.classList.remove('show'); return; }
  if (event.target.closest('#open-checkout')) { openCheckoutModal(); return; }
  const method = event.target.closest('[data-action="payment-method"]');
  if (method && state.checkout) {
    state.checkout.method = method.dataset.method;
    modalRoot.querySelectorAll('.payment-method').forEach((b) => b.classList.toggle('active', b === method));
    return;
  }
  const quick = event.target.closest('[data-action="quick-amount"]');
  if (quick) {
    const input = document.querySelector('#checkout-amount');
    if (input) { input.value = quick.dataset.amount; input.dispatchEvent(new Event('input', { bubbles: true })); }
  }
});

searchInput?.addEventListener('input', () => { state.search = searchInput.value; renderProducts(); });
document.querySelector('#pos-search-close')?.addEventListener('click', () => {
  state.search = ''; if (searchInput) searchInput.value = ''; toolbar?.classList.remove('search-open'); renderProducts();
});
document.addEventListener('keydown', (event) => { if (event.key === 'Escape') { closeModal(); panel?.classList.remove('open'); document.querySelector('#cart-backdrop')?.classList.remove('show'); } });

renderAll();
