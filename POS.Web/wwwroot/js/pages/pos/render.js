const nf = new Intl.NumberFormat('vi-VN');
export const money = (n) => `${nf.format(Math.round(Number(n) || 0))} ₫`;
export const esc = (s) => String(s ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

export function icon(name, cls = '') {
  return `<svg class="icon ${cls}" aria-hidden="true"><use href="#i-${name}"></use></svg>`;
}

export function productCardsHtml(items) {
  if (!items.length) {
    return `<div class="empty-state" style="grid-column:1/-1"><div class="empty-icon">${icon('search')}</div><h3>Không tìm thấy món</h3><p>Thử từ khoá khác hoặc chọn danh mục khác.</p></div>`;
  }
  return items.map((i) => {
    const initial = esc((i.name || '?').trim().charAt(0));
    const unavailable = i.isAvailable === false;
    const outOfStock = i.estimatedStock === 0;
    const lowStock = !outOfStock && !unavailable && Number.isInteger(i.estimatedStock) && i.estimatedStock <= 10;
    const dimmed = unavailable || outOfStock;
    const stockLabel = unavailable ? 'Ngừng bán' : outOfStock ? 'Hết hàng' : lowStock ? `Còn ~${i.estimatedStock}` : '';
    return `<button type="button" class="product-card ${dimmed ? 'out-of-stock' : ''}" data-action="product-add" data-id="${i.id}" aria-label="${esc(i.name)} — ${money(i.sellPrice)}${stockLabel ? ` — ${stockLabel}` : ''}" ${unavailable ? 'data-unavailable="true"' : ''}>
      <div class="product-thumb">
        ${i.isFeatured ? '<span class="product-flag">Nổi bật</span>' : ''}
        ${i.imageUrl ? `<img src="${esc(i.imageUrl)}" alt="${esc(i.name)}" loading="lazy">` : `<span class="product-initial">${initial}</span>`}
      </div>
      <div class="product-body">
        <div class="product-name">${esc(i.name)}</div>
        <div class="product-meta"><span class="price">${money(i.sellPrice)}</span>${stockLabel ? `<span class="stock">${stockLabel}</span>` : ''}</div>
      </div>
    </button>`;
  }).join('');
}

export function categoryChipsHtml(categories, activeId) {
  const all = activeId === 'all' || activeId === null;
  return `<button type="button" class="chip ${all ? 'active' : ''}" data-action="set-category" data-id="all">Tất cả</button>` +
    categories.map((c) => `<button type="button" class="chip ${String(activeId) === String(c.id) ? 'active' : ''}" data-action="set-category" data-id="${c.id}">${esc(c.name)}</button>`).join('');
}

export function cartHtml(cart, totals, taxRate, heldCount = 0, taxName = 'VAT') {
  const lines = cart.lines;
  const body = lines.length === 0
    ? `<div class="cart-empty"><div class="empty-icon">${icon('sell')}</div><strong>Chưa có món nào</strong><p class="hint">Chọn món ở bên trái để bắt đầu đơn hàng.</p></div>`
    : lines.map((l) => `<div class="cart-line">
        <div>
          <div class="cart-line-name">${esc(l.name)}</div>
          ${l.options?.length ? `<div class="cart-line-opts">${esc(l.options.map((o) => `${o.groupName}: ${o.valueName}`).join(' · '))}</div>` : ''}
          <div class="cart-line-price">${money(l.unitPrice)} / món</div>
        </div>
        <div class="cart-line-controls">
          <div class="qty-stepper">
            <button type="button" data-action="cart-dec" data-uid="${l.uid}" aria-label="Giảm">${icon('minus', 'icon-sm')}</button>
            <span>${l.qty}</span>
            <button type="button" data-action="cart-inc" data-uid="${l.uid}" aria-label="Tăng">${icon('plus', 'icon-sm')}</button>
          </div>
          <button type="button" class="icon-btn" style="width:36px;height:36px" data-action="cart-remove" data-uid="${l.uid}" aria-label="Xoá">${icon('trash', 'icon-sm')}</button>
        </div>
        <div class="cart-line-total">${money(l.unitPrice * l.qty)}</div>
      </div>`).join('');
  return `
    <div class="cart-head">
      <div><h2>Giỏ hàng</h2><p>${totals.qty} món</p></div>
      <div class="row-actions">
        ${lines.length ? `<button type="button" class="btn btn-ghost btn-sm" data-action="clear-cart">Xoá hết</button>` : ''}
        <button type="button" class="icon-btn mobile-only" data-action="close-cart" aria-label="Đóng giỏ">${icon('close')}</button>
      </div>
    </div>
    <div class="cart-body">
      ${body}
      ${lines.length ? `<div class="cart-summary">
        <div class="totals-row"><span>Tạm tính</span><strong>${money(totals.subtotal)}</strong></div>
        <div class="totals-row"><span>${esc(taxName)} (${Math.round(Number(taxRate) * 100)}%)</span><strong>${money(totals.tax)}</strong></div>
        <div class="totals-row grand"><span>Tổng cộng</span><strong>${money(totals.grand)}</strong></div>
      </div>` : ''}
    </div>
    <div class="cart-foot">
      <div class="cart-quick-actions">
        ${lines.length ? `<button type="button" class="btn btn-secondary btn-sm" data-action="hold-cart">${icon('tag', 'icon-sm')} Giữ đơn</button>
        <button type="button" class="btn btn-secondary btn-sm" data-action="split-bill">${icon('cash', 'icon-sm')} Chia bill</button>` : ''}
        <button type="button" class="btn btn-secondary btn-sm" data-action="open-tabs">${icon('orders', 'icon-sm')} Đơn giữ${heldCount ? ` (${heldCount})` : ''}</button>
      </div>
      <button type="button" class="btn btn-primary btn-lg btn-block" id="open-checkout" ${lines.length ? '' : 'disabled'}>${icon('cash')} Thanh toán • ${money(totals.grand)}</button>
      ${lines.length ? '<p class="hint cart-shortcut">F2 thanh toán • Ctrl+Enter xác nhận • / tìm món</p>' : ''}
    </div>`;
}

export function mobileCartBarHtml(cart, totals) {
  if (!cart.lines.length) return '';
  return `<button type="button" data-action="open-cart"><span class="bar-count">${icon('sell')} Xem giỏ • ${totals.qty} món</span><span>${money(totals.grand)}</span></button>`;
}
