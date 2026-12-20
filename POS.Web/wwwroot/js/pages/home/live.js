// Dashboard live refresh: recent orders and barista queue count.
const list = document.querySelector('#home-recent-orders');
const baristaMeta = document.querySelector('[data-barista-meta]');
const money = (n) => `${new Intl.NumberFormat('vi-VN').format(Math.round(Number(n) || 0))} ₫`;
const esc = (s) => String(s ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
function timeOf(iso) {
  const d = new Date(iso);
  return Number.isNaN(d.getTime()) ? '' : d.toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit', hour12: false });
}
function renderRecent(recent) {
  if (!list) return;
  if (!recent?.length) {
    list.innerHTML = '<p class="hint">Chưa có đơn hàng nào.</p>';
    return;
  }
  list.innerHTML = recent.map((o) => {
    const status = o.kitchenStatus === 'done' ? ['Hoàn tất', 'badge-success'] : o.kitchenStatus === 'sent' ? ['Đang pha', 'badge-info'] : ['Chờ pha', 'badge-warning'];
    return `<a class="bento-order-row" href="/orders/${Number(o.id)}" data-order-id="${Number(o.id)}">
      <span class="bento-order-id">#${Number(o.id)}</span>
      <span class="bento-order-meta">${esc(timeOf(o.createdAt))} • ${esc(o.serviceType)}</span>
      <span class="badge ${status[1]}">${status[0]}</span>
      <strong>${money(o.totalPrice)}</strong>
    </a>`;
  }).join('');
}
async function refresh() {
  if (!list) return;
  if (document.visibilityState !== 'visible') return;
  try {
    const res = await fetch(list.dataset.liveUrl || '/api/home/recent', { credentials: 'same-origin' });
    if (!res.ok) return;
    const data = await res.json();
    renderRecent(data.recent || []);
    if (baristaMeta) baristaMeta.textContent = data.preparing > 0 ? `${data.preparing} phiếu chờ pha` : 'Hàng chờ trống';
  } catch { /* keep current data */ }
}
if (list) setInterval(refresh, 30000);
document.addEventListener('visibilitychange', () => { if (document.visibilityState === 'visible') refresh(); });
