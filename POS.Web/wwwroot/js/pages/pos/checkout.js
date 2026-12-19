import { apiFetch } from '../../core/api.js';
import { createCart } from './cart.js';
import { computeTotals } from './totals.js';
import { renderCart } from './render.js';

const dataEl = document.querySelector('#pos-data');
const catalog = dataEl ? JSON.parse(dataEl.textContent || '{}') : { items: [] };
const cart = createCart();
const cartRoot = document.querySelector('#pos-cart');
const receiptRoot = document.querySelector('#pos-receipt');
const errorRoot = document.querySelector('#pos-error');
let requestKey = null;
let requestSignature = null;

function refresh() {
  const totals = computeTotals(cart.lines);
  renderCart(cartRoot, cart.lines, totals);
  const payBtn = document.querySelector('#pos-pay');
  if (payBtn) payBtn.disabled = cart.lines.length === 0;
}

function newKey() {
  if (globalThis.crypto?.randomUUID) return crypto.randomUUID();
  return 'req-' + Date.now().toString(36) + '-' + Math.random().toString(36).slice(2, 12);
}

document.addEventListener('click', async (event) => {
  const add = event.target.closest('[data-action="pos-add"]');
  if (add) {
    const id = Number(add.dataset.id);
    const item = catalog.items.find((i) => i.id === id);
    if (item) { cart.add(item); refresh(); }
    return;
  }
  const remove = event.target.closest('[data-action="cart-remove"]');
  if (remove) {
    cart.remove(Number(remove.dataset.index));
    refresh();
    return;
  }
  if (event.target.closest('#pos-pay')) {
    if (errorRoot) errorRoot.textContent = '';
    const payload = {
      lines: cart.lines.map((l) => ({ menuItemId: l.menuItemId, quantity: l.quantity, optionValueIds: [] })),
      serviceType: 'Takeaway',
      paymentMethod: 'Cash',
      amountPaid: computeTotals(cart.lines).grand
    };
    const signature = JSON.stringify(payload);
    if (!requestKey || signature !== requestSignature) {
      requestSignature = signature;
      requestKey = newKey();
    }
    payload.clientRequestId = requestKey;
    try {
      const res = await apiFetch('/api/pos/checkout', { method: 'POST', body: payload });
      cart.clear();
      refresh();
      requestKey = null;
      requestSignature = null;
      if (receiptRoot) receiptRoot.textContent = res?.receipt?.text || `Đã thanh toán đơn #${res?.result?.orderId}`;
    } catch (err) {
      if (errorRoot) errorRoot.textContent = err.message;
    }
  }
});

refresh();
