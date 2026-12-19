const vnd = new Intl.NumberFormat('vi-VN');

export function renderCart(root, lines, totals) {
  if (!root) return;
  if (lines.length === 0) {
    root.innerHTML = '<p class="hint">Chưa có món nào trong giỏ.</p>';
    return;
  }
  root.innerHTML = lines.map((line, index) => `
    <div class="cart-line">
      <span>${line.name} × ${line.quantity}</span>
      <span>${vnd.format(line.price * line.quantity)} ₫</span>
      <button type="button" class="btn btn-secondary btn-sm" data-action="cart-remove" data-index="${index}">Bỏ</button>
    </div>`).join('') + `<div class="cart-total"><strong>Tổng: ${vnd.format(totals.grand)} ₫</strong></div>`;
}
