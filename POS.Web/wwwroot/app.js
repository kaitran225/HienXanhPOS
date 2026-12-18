/* HienXanh POS — responsive web + PWA client.
   Talks to POS.Web (/api) which shares POS.Core / POS.Data / SQLite with the desktop app. */

const $ = (sel, root = document) => root.querySelector(sel);
const $$ = (sel, root = document) => Array.from(root.querySelectorAll(sel));
const nf = new Intl.NumberFormat('vi-VN');
const money = (n) => `${nf.format(Math.round(Number(n) || 0))} ₫`;
const num = (n) => nf.format(Number(n) || 0);
const esc = (s) => String(s ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
const MENU_IMAGES = {
  'cà phê đen': '/images/menu/ca-phe-den.jpg',
  'cà phê sữa': '/images/menu/ca-phe-sua.jpg',
  'bạc xỉu': '/images/menu/bac-xiu.jpg',
  'cà phê muối': '/images/menu/ca-phe-muoi.jpg',
  'cà phê sữa tươi': '/images/menu/ca-phe-sua-tuoi.jpg',
  'cacao sữa đá': '/images/menu/cacao-sua-da.jpg',
  'cacao latte': '/images/menu/cacao-latte.jpg',
  'matcha latte': '/images/menu/matcha-latte.jpg',
  'matcha nước dừa': '/images/menu/matcha-nuoc-dua.jpg',
  'nước cam': '/images/menu/nuoc-cam.jpg',
  'soda chanh': '/images/menu/soda-chanh.jpg',
  'nước suối': '/images/menu/nuoc-suoi.jpg',
  'lipton chanh': '/images/menu/lipton-chanh.jpg',
  'nước dừa': '/images/menu/nuoc-dua.jpg',
  'nước ngọt các loại': '/images/menu/nuoc-ngot-cac-loai.jpg',
};
function itemImageUrl(item) {
  if (!item) return null;
  if (item.imageUrl) return item.imageUrl;
  return MENU_IMAGES[String(item.name || '').trim().toLowerCase()] || null;
}

const icon = (name, cls = '') => `<svg class="icon ${cls}" aria-hidden="true"><use href="#i-${name}"></use></svg>`;

const NAV = [
  { id: 'pos', label: 'Bán hàng', icon: 'sell', title: 'Bán hàng', subtitle: 'Chọn món, thêm vào giỏ và thanh toán' },
  { id: 'orders', label: 'Đơn hàng', icon: 'orders', title: 'Đơn hàng', subtitle: 'Lịch sử đơn, bếp, in hoá đơn và hoàn tiền' },
  { id: 'menu', label: 'Thực đơn', icon: 'menu', title: 'Thực đơn', subtitle: 'Sản phẩm, danh mục và giảm giá' },
  { id: 'inventory', label: 'Nguyên liệu', icon: 'leaf', title: 'Quản lý nguyên liệu', subtitle: 'Theo dõi nhập kho và ước tính định lượng theo công thức' },
  { id: 'music', label: 'Nhạc', icon: 'music', title: 'Nhạc nền', subtitle: 'Phát nhạc lưu cục bộ trong trình duyệt' },
  { id: 'finance', label: 'Thu chi', icon: 'wallet', title: 'Bảng kê thu/chi', subtitle: 'Thu, chi và cân đối theo ngày' },
  { id: 'saleslog', label: 'Sổ bán hàng', icon: 'orders', title: 'Sổ bán hàng', subtitle: 'Số lượng món bán theo từng ngày' },
  { id: 'recipes', label: 'Công thức', icon: 'book', title: 'Công thức pha chế', subtitle: 'Công thức đồ uống theo sổ tay' },
  { id: 'reports', label: 'Báo cáo', icon: 'reports', title: 'Báo cáo', subtitle: 'Doanh thu, đơn hàng và món bán chạy' },
  { id: 'customers', label: 'Khách hàng', icon: 'customers', title: 'Khách hàng', subtitle: 'Khách quen và điểm tích luỹ', future: true },
  { id: 'shift', label: 'Ca làm việc', icon: 'shift', title: 'Ca làm việc', subtitle: 'Mở ca, đóng ca và tiền mặt đầu/cuối ca', future: true },
  { id: 'admin', label: 'Admin', icon: 'admin', title: 'Admin', subtitle: 'SQL viewer và công cụ quản trị' },
  { id: 'settings', label: 'Cài đặt', icon: 'settings', title: 'Cài đặt', subtitle: 'Giao diện, cài đặt ứng dụng và thông tin quán' },
];

const state = {
  data: null,
  route: 'pos',
  theme: localStorage.getItem('hx-theme-v2') || 'light',
  deferredPrompt: null,
  renderToken: 0,
  activeOrderId: null,
  lastReceiptText: '',
  pos: {
    search: '',
    searchOpen: false,
    categoryId: 'all',
    serviceType: 'Dine-in',
    deliveryAddress: '',
    deliveryFee: 0,
    cart: [],
    cartOpen: false,
    customerPhone: '',
    customer: null,
    couponCode: '',
    appliedDiscount: null,
    redeemPoints: 0,
  },
  menu: { q: '', activeTab: 'list', formType: 'product', editingId: null },
  orders: { q: '' },
  reports: { range: 'today', customFrom: '', customTo: '' },
  customers: { q: '', list: [], activeTab: 'list', editingPhone: null },
  finance: { from: todayIso().slice(0, 7) + '-01', to: todayIso(), entries: [], summary: null, activeTab: 'list', editingId: null },
  ingredients: { activeTab: 'monitor', monitorQ: '', q: '', from: '', to: '', entries: [], summary: null, catalog: [], recipes: [], selectedRecipeId: null, estimatePortions: 1 },
  saleslog: { from: todayIso().slice(0, 7) + '-01', to: todayIso(), entries: [], summary: null, activeTab: 'list', editingId: null },
  recipes: { q: '', list: [], catalog: [], activeTab: 'list', editingId: null },
  shift: { activeTab: 'list' },
  health: null,
};

const music = {
  audio: new Audio(),
  tracks: [],
  currentId: null,
  objectUrl: null,
  loadSeq: 0,
  volume: 0.8,
  shuffle: false,
  repeat: 'all',
  savedTime: 0,
  saveTimer: null,
};

/* ---------------- API / utils ---------------- */
async function api(path, options = {}) {
  const opts = { ...options, headers: { ...(options.headers || {}) } };
  if (opts.body !== undefined && typeof opts.body !== 'string') {
    opts.headers['Content-Type'] = 'application/json';
    opts.body = JSON.stringify(opts.body);
  }
  const res = await fetch(`/api${path}`, opts);
  if (res.status === 204) return null;
  let data = null;
  try { data = await res.json(); } catch { /* empty body */ }
  if (!res.ok) throw new Error(data?.error || data?.detail || `Lỗi ${res.status}`);
  return data;
}

function toast(message, type = 'success') {
  const el = document.createElement('div');
  el.className = `toast ${type === 'error' ? 'error' : type === 'warn' ? 'warn' : ''}`;
  el.textContent = message;
  $('#toast-root').appendChild(el);
  setTimeout(() => el.remove(), 3200);
}

function dateTime(value) {
  if (!value) return '—';
  const d = new Date(String(value).replace(' ', 'T'));
  if (Number.isNaN(d.getTime())) return String(value);
  return d.toLocaleString('vi-VN', { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit' });
}
function dateOnly(value) {
  if (!value) return '';
  const d = value instanceof Date ? value : new Date(String(value).replace(' ', 'T'));
  if (Number.isNaN(d.getTime())) return String(value).slice(0, 10);
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}
function todayIso() { return dateOnly(new Date()); }
function serviceLabel(type) { return type === 'Takeaway' ? 'Mang đi' : type === 'Delivery' ? 'Giao hàng' : 'Tại quán'; }
function paymentLabel(method) {
  return { Cash: 'Tiền mặt', Card: 'Thẻ', Transfer: 'Chuyển khoản', QR: 'QR', Split: 'Chia hoá đơn' }[method] || method || 'Tiền mặt';
}
function kitchenLabel(status) { return { pending: 'Chờ bếp', sent: 'Đã gửi bếp', done: 'Bếp xong' }[status] || status; }
function kitchenClass(status) { return status === 'done' ? 'badge-success' : status === 'sent' ? 'badge-info' : 'badge-warning'; }
function tableStatusLabel(status) { return { empty: 'Trống', occupied: 'Đang dùng', reserved: 'Đặt trước' }[status] || status; }
function tableStatusClass(status) { return status === 'empty' ? 'badge-success' : status === 'occupied' ? 'badge-warning' : 'badge-info'; }

function applyTheme(theme) {
  state.theme = theme;
  document.documentElement.dataset.theme = theme;
  localStorage.setItem('hx-theme-v2', theme);
  const meta = document.querySelector('meta[name="theme-color"]');
  if (meta) meta.content = theme === 'light' ? '#F5F4F0' : '#0B0B0A';
  updateThemeButtons();
}
function updateThemeButtons() {
  const isDark = state.theme === 'dark';
  const label = isDark ? `${icon('sun', 'icon-sm')} Chế độ sáng` : `${icon('moon', 'icon-sm')} Chế độ tối`;
  const sidebarBtn = $('#theme-btn');
  if (sidebarBtn) sidebarBtn.innerHTML = label;
  const settingsDark = $('[data-theme-choice="dark"]');
  const settingsLight = $('[data-theme-choice="light"]');
  if (settingsDark) settingsDark.classList.toggle('btn-primary', isDark);
  if (settingsLight) settingsLight.classList.toggle('btn-primary', !isDark);
}
function updateStaffUI() {
  if (!state.data) return;
  const name = state.data.staff.displayName || 'HienXanh';
  const firstName = name.trim().split(/\s+/).pop() || name;
  const nameEl = $('#staff-name');
  const avatarEl = $('#staff-avatar');
  if (nameEl) nameEl.textContent = name;
  if (avatarEl) avatarEl.textContent = firstName.charAt(0).toUpperCase();
}
function updateInstallButtons() {
  const standalone = window.matchMedia('(display-mode: standalone)').matches || window.navigator.standalone;
  const canInstall = Boolean(state.deferredPrompt) && !standalone;
  const top = $('#install-btn-top');
  if (top) {
    top.classList.toggle('hidden', !canInstall);
    top.innerHTML = `${icon('install', 'icon-sm')} Cài ứng dụng`;
  }
  const settingsBtn = $('#install-btn-settings');
  if (settingsBtn) {
    settingsBtn.classList.toggle('hidden', !canInstall);
    settingsBtn.innerHTML = `${icon('install', 'icon-sm')} Cài ứng dụng`;
  }
}

/* ---------------- Shell / navigation ---------------- */
function buildNav() {
  $('#side-nav').innerHTML = NAV.map((n) =>
    `<button type="button" class="nav-item${n.future ? ' future' : ''}" data-action="navigate" data-route="${n.id}"${n.future ? ' disabled aria-disabled="true" title="Tính năng sắp ra mắt"' : ''}>${icon(n.icon)}<span>${n.label}</span>${n.future ? '<span class="nav-badge">Sắp ra mắt</span>' : ''}</button>`
  ).join('');
  const bottomItems = NAV.slice(0, 4).map((n) =>
    `<button type="button" class="bottom-item" data-action="navigate" data-route="${n.id}">${icon(n.icon)}<span>${n.label}</span></button>`
  ).join('');
  $('#bottom-nav').innerHTML = `${bottomItems}<button type="button" class="bottom-item" data-action="open-drawer">${icon('more')}<span>Khác</span></button>`;
}

function updateNav() {
  const current = NAV.find((n) => n.id === state.route) || NAV[0];
  $('#page-title').textContent = current.title;
  $('#page-subtitle').textContent = current.subtitle;
  $$('.nav-item').forEach((el) => el.classList.toggle('active', el.dataset.route === state.route));
  $$('.bottom-item').forEach((el) => el.classList.toggle('active', el.dataset.route === state.route));
}

function openDrawer() {
  $('#sidebar').classList.add('open');
  $('#drawer-backdrop').classList.add('show');
}
function closeDrawer() {
  $('#sidebar').classList.remove('open');
  $('#drawer-backdrop').classList.remove('show');
}
function resetFormTabs() {
  state.menu.activeTab = 'list';
  state.menu.editingId = null;
  state.customers.activeTab = 'list';
  state.customers.editingPhone = null;
  state.finance.activeTab = 'list';
  state.finance.editingId = null;
  state.saleslog.activeTab = 'list';
  state.saleslog.editingId = null;
  state.recipes.activeTab = 'list';
  state.recipes.editingId = null;
  state.shift.activeTab = 'list';
}
function navigate(route) {
  closeDrawer();
  const item = NAV.find((entry) => entry.id === route);
  if (!item || item.future) {
    if (item?.future) toast('Tính năng đang phát triển');
    return;
  }
  if (state.route !== route) resetFormTabs();
  const target = route === 'pos' ? '/' : `/${route}`;
  if (location.pathname !== target || location.hash) {
    history.pushState(null, '', target);
  }
  state.route = route;
  renderRoute();
}

function routeFromLocation() {
  const hashRoute = location.hash.replace(/^#\/?/, '').split('?')[0];
  const pathRoute = location.pathname.replace(/^\/+|\/+$/g, '');
  const route = hashRoute || pathRoute || 'pos';
  state.route = NAV.some((n) => n.id === route && !n.future) ? route : 'pos';
  const canonicalPath = state.route === 'pos' ? '/' : `/${state.route}`;
  if (location.pathname !== canonicalPath || location.hash) {
    history.replaceState(history.state, '', `${canonicalPath}${location.search}`);
  }
  renderRoute();
}

async function refreshBootstrap() {
  state.data = await api('/bootstrap');
  updateStaffUI();
}

async function renderRoute() {
  if (!state.data) return;
  const token = ++state.renderToken;
  updateNav();
  closeDrawer();
  state.pos.cartOpen = false;
  $('#cart-backdrop').classList.remove('show');
  window.scrollTo(0, 0);

  try {
    switch (state.route) {
      case 'pos': renderPos(); break;
      case 'orders': await renderOrders(token); break;
      case 'menu': renderMenu(); break;
      case 'inventory': await renderIngredients(token); break;
      case 'music': renderMusic(); break;
      case 'finance': await renderFinance(token); break;
      case 'ingredients': await renderIngredients(token); break;
      case 'saleslog': await renderSalesLog(token); break;
      case 'recipes': await renderRecipes(token); break;
      case 'reports': await renderReports(token); break;
      case 'customers': await renderCustomers(token); break;
      case 'shift': await renderShift(token); break;
      case 'admin': await renderAdmin(token); break;
      case 'settings': await renderSettings(token); break;
      default: renderPos();
    }
  } catch (err) {
    if (token === state.renderToken) {
      $('#main').innerHTML = `<div class="card empty-state"><div class="empty-icon">${icon('warning')}</div><h3>Không tải được dữ liệu</h3><p>${esc(err.message)}</p><button type="button" class="btn btn-secondary" data-action="refresh-route">${icon('refresh')} Thử lại</button></div>`;
    }
  }
}

/* ---------------- POS ---------------- */
function computeTotals() {
  const settings = state.data.settings;
  const subtotal = state.pos.cart.reduce((sum, l) => sum + l.unitPrice * l.qty, 0);
  const coupon = state.pos.appliedDiscount;
  const couponDiscount = coupon ? Math.round(subtotal * (Number(coupon.percentage) || 0) / 100) : 0;
  const remainingAfterCoupon = Math.max(0, subtotal - couponDiscount);
  const valuePerPoint = Number(settings.loyaltyValuePerPoint) || 0;
  const customerPoints = state.pos.customer?.point || 0;
  const maxPoints = customerPoints > 0 && valuePerPoint > 0
    ? Math.min(customerPoints, Math.floor(remainingAfterCoupon / valuePerPoint))
    : 0;
  const redeemPoints = Math.min(Math.max(0, Number(state.pos.redeemPoints) || 0), maxPoints);
  const pointsDiscount = redeemPoints * valuePerPoint;
  const discount = Math.min(subtotal, couponDiscount + pointsDiscount);
  const taxRate = Number(settings.taxRate) || 0;
  const tax = Math.round((subtotal - discount) * taxRate * 100) / 100;
  const deliveryFee = state.pos.serviceType === 'Delivery' ? Math.max(0, Number(state.pos.deliveryFee) || 0) : 0;
  const grand = Math.round((subtotal - discount + tax + deliveryFee) * 100) / 100;
  return { subtotal, couponDiscount, pointsDiscount, discount, tax, deliveryFee, grand: Math.max(0, grand), maxPoints, redeemPoints };
}

function filteredPosItems() {
  const q = state.pos.search.trim().toLowerCase();
  return state.data.items.filter((i) => {
    if (state.pos.categoryId !== 'all' && i.categoryId !== Number(state.pos.categoryId)) return false;
    if (q && !i.name.toLowerCase().includes(q)) return false;
    return true;
  });
}

function productCardsHtml(items) {
  if (!items.length) {
    return `<div class="empty-state" style="grid-column:1/-1"><div class="empty-icon">${icon('search')}</div><h3>Không tìm thấy món</h3><p>Thử từ khoá khác hoặc chọn danh mục khác.</p></div>`;
  }
  return items.map((i) => {
    const img = itemImageUrl(i);
    const initial = esc((i.name || '?').trim().charAt(0));
    return `
    <button type="button" class="product-card ${i.quantity <= 0 ? 'out-of-stock' : ''}" data-action="product-add" data-id="${i.id}" aria-label="${esc(i.name)} — ${money(i.sellPrice)}">
      <div class="product-thumb">
        ${img ? `<img src="${esc(img)}" alt="${esc(i.name)}" loading="lazy">` : `<span class="product-initial">${initial}</span>`}
        ${i.isLowStock && i.quantity > 0 ? '<span class="product-flag">Sắp hết</span>' : ''}
      </div>
      <div class="product-body">
        <div class="product-name">${esc(i.name)}</div>
        <div class="product-meta">
          <span class="price">${money(i.sellPrice)}</span>
          ${i.quantity <= 0 ? '<span class="stock">Hết hàng</span>' : ''}
        </div>
      </div>
    </button>`;
  }).join('');
}

function categoryChipsHtml() {
  const cats = state.data.categories;
  const allActive = state.pos.categoryId === 'all';
  return `<button type="button" class="chip ${allActive ? 'active' : ''}" data-action="set-category" data-id="all">Tất cả</button>` +
    cats.map((c) => `<button type="button" class="chip ${Number(state.pos.categoryId) === c.id ? 'active' : ''}" data-action="set-category" data-id="${c.id}">${esc(c.name)}</button>`).join('');
}

function renderPos() {
  const pos = state.pos;
  const items = filteredPosItems();
  const activeDiscounts = (state.data.discounts || []).filter((d) => d.isActive);
  const searchOpen = pos.searchOpen || Boolean(pos.search);
  $('#main').innerHTML = `
    <div class="pos-layout">
      <section class="pos-menu">
        <div class="pos-toolbar ${searchOpen ? 'search-open' : ''}">
          <div class="search-box">
            ${icon('search')}
            <input id="pos-search" class="input" type="search" placeholder="Tìm món theo tên..." value="${esc(pos.search)}" autocomplete="off">
            <button type="button" class="pos-search-close" id="pos-search-close" aria-label="Đóng tìm kiếm">${icon('close')}</button>
          </div>
        </div>
        <div class="pos-category-row">
          <div class="category-chips" id="category-chips">${categoryChipsHtml()}</div>
          <button type="button" class="btn btn-secondary pos-search-toggle" id="pos-search-toggle"
                  aria-label="Tìm món" title="Tìm món" aria-controls="pos-search" aria-expanded="${searchOpen}">
            ${icon('search')}
          </button>
        </div>
        <div class="product-grid" id="product-grid">${productCardsHtml(items)}</div>
      </section>
      <aside class="cart-panel" id="cart-panel" aria-label="Giỏ hàng">${cartHtml(activeDiscounts)}</aside>
    </div>
    <div class="mobile-cart-bar" id="mobile-cart-bar">${mobileCartBarHtml()}</div>`;

  bindPosInputs();
}

function bindPosInputs() {
  const search = $('#pos-search');
  const searchToggle = $('#pos-search-toggle');
  const searchClose = $('#pos-search-close');
  const searchToolbar = search?.closest('.pos-toolbar');
  const closeSearch = () => {
    state.pos.search = '';
    state.pos.searchOpen = false;
    search.value = '';
    searchToolbar?.classList.remove('search-open');
    searchToggle?.setAttribute('aria-expanded', 'false');
    refreshPosProducts();
    searchToggle?.focus();
  };
  if (searchToggle) {
    searchToggle.addEventListener('click', () => {
      state.pos.searchOpen = true;
      searchToolbar?.classList.add('search-open');
      searchToggle.setAttribute('aria-expanded', 'true');
      search.focus();
    });
  }
  if (searchClose) searchClose.addEventListener('click', closeSearch);
  if (search) {
    search.addEventListener('input', (e) => {
      state.pos.search = e.target.value;
      refreshPosProducts();
    });
    search.addEventListener('keydown', (e) => {
      if (e.key === 'Escape') closeSearch();
    });
  }
  const address = $('#pos-address');
  if (address) address.addEventListener('input', (e) => { state.pos.deliveryAddress = e.target.value; });
  const fee = $('#pos-delivery-fee');
  if (fee) fee.addEventListener('input', (e) => { state.pos.deliveryFee = Math.max(0, Number(e.target.value) || 0); refreshCart(); });
  bindCartInputs();
}

function refreshPosProducts() {
  const grid = $('#product-grid');
  if (grid) grid.innerHTML = productCardsHtml(filteredPosItems());
  const chips = $('#category-chips');
  if (chips) chips.innerHTML = categoryChipsHtml();
}

function cartLinesHtml() {
  const pos = state.pos;
  if (!pos.cart.length) {
    return `<div class="cart-empty"><div class="empty-icon">${icon('sell')}</div><strong>Chưa có món nào</strong><p class="hint">Chọn món ở bên trái để bắt đầu đơn hàng.</p></div>`;
  }
  return pos.cart.map((l) => `
    <div class="cart-line">
      <div>
        <div class="cart-line-name">${esc(l.name)}</div>
        <div class="cart-line-opts">${esc(customizationSummary(l))}</div>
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
}
function customizationSummary(l) {
  const parts = [];
  if (l.temperature === 'Nóng') parts.push('Nóng');
  else if (l.ice) parts.push(`Đá: ${l.ice}`);
  else if (l.temperature) parts.push(l.temperature);
  if (l.sugar) parts.push(`Đường: ${l.sugar}`);
  if (l.size) parts.push(`Size: ${l.size}`);
  if (l.note) parts.push(l.note);
  return parts.join(' · ');
}

function cartHtml(activeDiscounts) {
  const pos = state.pos;
  const t = computeTotals();
  const discounts = activeDiscounts || (state.data.discounts || []).filter((d) => d.isActive);
  const totalQty = pos.cart.reduce((s, l) => s + l.qty, 0);
  return `
    <div class="cart-head">
      <div>
        <h2>Giỏ hàng</h2>
        <p>${totalQty} món</p>
      </div>
      <div style="display:flex;gap:6px;align-items:center">
        ${pos.cart.length ? `<button type="button" class="btn btn-ghost btn-sm" data-action="clear-cart">Xoá hết</button>` : ''}
        <button type="button" class="icon-btn mobile-only" style="width:36px;height:36px" data-action="close-cart" aria-label="Đóng giỏ">${icon('close')}</button>
      </div>
    </div>
    <div class="cart-body">
      ${cartLinesHtml()}
      ${pos.cart.length ? `
        <div class="cart-section">
          <div>
            <div class="label" style="margin-bottom:5px">Khách hàng</div>
            <div class="inline-form">
              <input id="customer-phone" class="input" inputmode="tel" placeholder="Số điện thoại" value="${esc(pos.customerPhone)}" autocomplete="off">
              <button type="button" class="btn btn-secondary btn-sm" data-action="lookup-customer">Tìm</button>
            </div>
            ${pos.customer ? `
              <div class="customer-chip" style="margin-top:8px">
                <div><strong>${esc(pos.customer.name || 'Khách ' + pos.customer.phoneNumber)}</strong><span>${esc(pos.customer.phoneNumber)} • ${num(pos.customer.point)} điểm</span></div>
                <button type="button" class="icon-btn" data-action="clear-customer" aria-label="Bỏ khách">${icon('close', 'icon-sm')}</button>
              </div>` : ''}
            ${pos.customer && pos.customer.point > 0 ? `
              <div class="points-row" style="margin-top:8px">
                <label for="redeem-points">Dùng điểm (tối đa ${num(t.maxPoints)} điểm • ${money(state.data.settings.loyaltyValuePerPoint)}/điểm)</label>
                <input id="redeem-points" class="input" type="number" min="0" max="${t.maxPoints}" value="${t.redeemPoints}">
              </div>` : ''}
          </div>
          <div>
            <div class="label" style="margin-bottom:5px">Mã giảm giá</div>
            <div class="inline-form">
              <input id="coupon-code" class="input" placeholder="Nhập mã giảm giá" value="${esc(pos.couponCode)}" autocomplete="off">
              <button type="button" class="btn btn-secondary btn-sm" data-action="apply-coupon">Áp dụng</button>
            </div>
            ${pos.appliedDiscount ? `<div class="hint success" style="margin-top:6px">Đã áp dụng ${esc(pos.appliedDiscount.name)} (-${num(pos.appliedDiscount.percentage)}%) <button type="button" class="link-btn" data-action="clear-coupon">Bỏ</button></div>` : ''}
            ${discounts.length && !pos.appliedDiscount ? `<div class="chip-list" style="margin-top:8px">${discounts.map((d) => `<button type="button" class="chip" data-action="use-discount" data-name="${esc(d.name)}">${icon('tag', 'icon-sm')} ${esc(d.name)} -${num(d.percentage)}%</button>`).join('')}</div>` : ''}
          </div>
        </div>` : ''}
    </div>
    ${pos.cart.length ? `
      <div class="cart-foot">
        <div class="totals-row"><span>Tạm tính</span><span>${money(t.subtotal)}</span></div>
        ${t.discount > 0 ? `<div class="totals-row"><span>Giảm giá</span><span class="positive">-${money(t.discount)}</span></div>` : ''}
        <div class="totals-row"><span>${esc(state.data.settings.taxName || 'VAT')} (${Math.round((Number(state.data.settings.taxRate) || 0) * 100)}%)</span><span>${money(t.tax)}</span></div>
        ${t.deliveryFee > 0 ? `<div class="totals-row"><span>Phí giao hàng</span><span>${money(t.deliveryFee)}</span></div>` : ''}
        <div class="totals-row total"><span>Tổng cộng</span><span>${money(t.grand)}</span></div>
        <button type="button" class="btn btn-primary btn-lg btn-block" data-action="open-checkout">${icon('cash')} Thanh toán • ${money(t.grand)}</button>
      </div>` : ''}`;
}

function mobileCartBarHtml() {
  const pos = state.pos;
  if (!pos.cart.length) return '';
  const t = computeTotals();
  const qty = pos.cart.reduce((s, l) => s + l.qty, 0);
  return `<button type="button" data-action="toggle-cart">
    <span class="bar-count">${icon('sell')} ${qty} món</span>
    <span>${money(t.grand)} ${icon('chevron')}</span>
  </button>`;
}

function refreshCart() {
  const panel = $('#cart-panel');
  if (panel) panel.innerHTML = cartHtml((state.data.discounts || []).filter((d) => d.isActive));
  const bar = $('#mobile-cart-bar');
  if (bar) bar.innerHTML = mobileCartBarHtml();
  bindCartInputs();
}

function bindCartInputs() {
  const phone = $('#customer-phone');
  if (phone) {
    phone.addEventListener('input', (e) => { state.pos.customerPhone = e.target.value; });
    phone.addEventListener('keydown', (e) => {
      if (e.key === 'Enter') { e.preventDefault(); lookupCustomer(); }
    });
  }
  const coupon = $('#coupon-code');
  if (coupon) {
    coupon.addEventListener('input', (e) => { state.pos.couponCode = e.target.value; });
    coupon.addEventListener('keydown', (e) => {
      if (e.key === 'Enter') { e.preventDefault(); applyCoupon(); }
    });
  }
  const points = $('#redeem-points');
  if (points) {
    points.addEventListener('change', (e) => {
      state.pos.redeemPoints = Math.max(0, parseInt(e.target.value || '0', 10) || 0);
      refreshCart();
    });
  }
}

function openCustomize(menuItemId) {
  const item = state.data.items.find((i) => i.id === Number(menuItemId));
  if (!item) return;
  let qty = 1;
  const tempOptions = ['Đá', 'Nóng'];
  const iceOptions = ['Thường', 'Ít đá', 'Không đá'];
  const sugarOptions = ['Thường', 'Ít đường', 'Không đường'];
  const sizeOptions = ['S', 'M', 'L'];

  const radioGroup = (name, label, options, selected, id = '') => `
    <div class="option-group"${id ? ` id="${id}"` : ''}>
      <div class="label">${label}</div>
      <div class="option-pills">
        ${options.map((o) => `<label class="option-pill"><input type="radio" name="${name}" value="${esc(o)}" ${o === selected ? 'checked' : ''}><span>${esc(o)}</span></label>`).join('')}
      </div>
    </div>`;

  const html = `
    <form id="customize-form">
      <div class="modal-head">
        <div>
          <h2>${esc(item.name)}</h2>
          <p>${money(item.sellPrice)} • còn ${num(item.quantity)}</p>
        </div>
        <button type="button" class="icon-btn" data-action="close-modal" aria-label="Đóng">${icon('close')}</button>
      </div>
      <div class="option-group">
        <div class="label">Số lượng</div>
        <div class="qty-stepper">
          <button type="button" id="cust-minus" aria-label="Giảm">${icon('minus', 'icon-sm')}</button>
          <span id="cust-qty">1</span>
          <button type="button" id="cust-plus" aria-label="Tăng">${icon('plus', 'icon-sm')}</button>
        </div>
      </div>
      ${radioGroup('cust-temp', 'Nóng / Đá', tempOptions, 'Đá')}
      ${radioGroup('cust-ice', 'Đá', iceOptions, 'Thường', 'cust-ice-group')}
      ${radioGroup('cust-sugar', 'Đường', sugarOptions, 'Thường')}
      ${radioGroup('cust-size', 'Size', sizeOptions, 'M')}
      <div class="field"><label for="cust-note">Ghi chú</label><textarea id="cust-note" class="input" placeholder="Ví dụ: ít ngọt, không bọt..."></textarea></div>
      <div class="modal-total-row"><span>Tạm tính</span><strong id="cust-total">${money(item.sellPrice)}</strong></div>
      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" data-action="close-modal">Huỷ</button>
        <button type="submit" class="btn btn-primary">Thêm vào giỏ</button>
      </div>
    </form>`;

  openModal(html, () => {
    const update = () => {
      $('#cust-qty').textContent = String(qty);
      $('#cust-total').textContent = money(item.sellPrice * qty);
    };
    const updateTemp = () => {
      const temp = $('input[name="cust-temp"]:checked')?.value || 'Đá';
      const iceGroup = $('#cust-ice-group');
      if (iceGroup) iceGroup.style.display = temp === 'Nóng' ? 'none' : '';
    };
    $('#cust-minus').addEventListener('click', () => { qty = Math.max(1, qty - 1); update(); });
    $('#cust-plus').addEventListener('click', () => { qty = Math.min(999, qty + 1); update(); });
    $$('input[name="cust-temp"]').forEach((input) => input.addEventListener('change', updateTemp));
    updateTemp();
    $('#customize-form').addEventListener('submit', (e) => {
      e.preventDefault();
      const temperature = $('input[name="cust-temp"]:checked')?.value || 'Đá';
      const ice = temperature === 'Nóng' ? '' : ($('input[name="cust-ice"]:checked')?.value || 'Thường');
      const sugar = $('input[name="cust-sugar"]:checked')?.value || 'Thường';
      const size = $('input[name="cust-size"]:checked')?.value || 'M';
      const note = $('#cust-note').value.trim();
      addToCart(item, { qty, ice, sugar, size, note, temperature });
      closeModal();
      toast(`Đã thêm ${item.name}`);
    });
  });
}

function addToCart(item, { qty, ice, sugar, size, note, temperature }) {
  const existing = state.pos.cart.find((l) =>
    l.menuItemId === item.id && l.temperature === temperature && l.ice === ice && l.sugar === sugar && l.size === size && l.note === note && !l.isCombo);
  if (existing) {
    existing.qty += qty;
  } else {
    state.pos.cart.push({
      uid: `${Date.now().toString(36)}${Math.random().toString(36).slice(2, 7)}`,
      menuItemId: item.id,
      name: item.name,
      unitPrice: Number(item.sellPrice) || 0,
      qty,
      temperature, ice, sugar, size, note,
      isCombo: false,
    });
  }
  refreshCart();
}

async function lookupCustomer() {
  const phone = ($('#customer-phone')?.value || state.pos.customerPhone || '').trim();
  state.pos.customerPhone = phone;
  if (!phone) { toast('Vui lòng nhập số điện thoại', 'warn'); return; }
  try {
    const customer = await api(`/customers/lookup?phone=${encodeURIComponent(phone)}`);
    if (customer) {
      state.pos.customer = customer;
      state.pos.redeemPoints = 0;
      refreshCart();
      toast(`Khách hàng: ${customer.name || customer.phoneNumber}`);
    } else {
      openCreateCustomerForPos(phone);
    }
  } catch (err) { toast(err.message, 'error'); }
}

function openCreateCustomerForPos(phone) {
  const html = `
    <form id="pos-customer-form">
      <div class="modal-head">
        <div><h2>Khách hàng mới</h2><p>Số điện thoại ${esc(phone)} chưa có trong hệ thống.</p></div>
        <button type="button" class="icon-btn" data-action="close-modal">${icon('close')}</button>
      </div>
      <div class="field"><label for="new-cust-name">Tên khách hàng</label><input id="new-cust-name" class="input" placeholder="Tên khách" autocomplete="name"></div>
      <div class="field"><label for="new-cust-email">Email (tuỳ chọn)</label><input id="new-cust-email" class="input" type="email" autocomplete="email"></div>
      <div class="form-error" id="pos-cust-error"></div>
      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" data-action="close-modal">Bỏ qua</button>
        <button type="submit" class="btn btn-primary">Tạo khách hàng</button>
      </div>
    </form>`;
  openModal(html, () => {
    $('#pos-customer-form').addEventListener('submit', async (e) => {
      e.preventDefault();
      const name = $('#new-cust-name').value.trim();
      const email = $('#new-cust-email').value.trim();
      try {
        const customer = await api('/customers', { method: 'POST', body: { name, phoneNumber: phone, email: email || null, address: null, point: 0 } });
        state.pos.customer = customer;
        state.pos.customerPhone = phone;
        state.pos.redeemPoints = 0;
        closeModal();
        refreshCart();
        toast('Đã tạo khách hàng');
      } catch (err) {
        $('#pos-cust-error').textContent = err.message;
      }
    });
  });
}

function applyCoupon() {
  const input = $('#coupon-code');
  const code = (input?.value ?? state.pos.couponCode ?? '').trim();
  state.pos.couponCode = code;
  if (!code) { toast('Nhập mã giảm giá', 'warn'); return; }
  const discount = (state.data.discounts || []).find((d) => d.isActive && String(d.name || '').trim().toLowerCase() === code.toLowerCase());
  if (!discount) { toast('Mã giảm giá không hợp lệ hoặc đã hết hạn', 'error'); return; }
  state.pos.appliedDiscount = discount;
  state.pos.couponCode = discount.name;
  refreshCart();
  toast(`Đã áp dụng ${discount.name}`);
}

function openCheckout() {
  const t = computeTotals();
  if (!state.pos.cart.length) return;
  state.checkout = { method: 'Cash', amount: t.grand };
  const methods = [['Cash', 'Tiền mặt', 'cash'], ['Transfer', 'Chuyển khoản', 'transfer'], ['QR', 'QR', 'qr'], ['Card', 'Thẻ', 'card']];
  const html = `
    <form id="checkout-form">
      <div class="modal-head">
        <div><h2>Thanh toán</h2><p>${state.pos.cart.reduce((s, l) => s + l.qty, 0)} món</p></div>
        <button type="button" class="icon-btn" data-action="close-modal">${icon('close')}</button>
      </div>
      <div class="modal-total-row"><span>Tổng thanh toán</span><strong>${money(t.grand)}</strong></div>
      <div class="label">Phương thức thanh toán</div>
      <div class="payment-methods" id="payment-methods">
        ${methods.map(([id, label, ic]) => `<button type="button" class="payment-method ${id === 'Cash' ? 'active' : ''}" data-action="set-payment" data-method="${id}">${icon(ic)} ${label}</button>`).join('')}
      </div>
      <div class="field">
        <label for="checkout-amount">Khách đưa <span class="hint">(mặc định đúng tiền)</span></label>
        <input id="checkout-amount" class="input" type="number" min="0" step="1000" value="${t.grand}">
      </div>
      <div class="quick-amounts">
        <button type="button" class="btn btn-secondary btn-sm" data-action="quick-amount" data-amount="${t.grand}">Đủ tiền</button>
        ${[50000, 100000, 200000, 500000].map((v) => `<button type="button" class="btn btn-secondary btn-sm" data-action="quick-amount" data-amount="${v}">${num(v / 1000)}k</button>`).join('')}
      </div>
      <div class="change-line" id="change-line"><span>Tiền thừa</span><span id="change-amount">${money(0)}</span></div>
      <div class="field"><label for="checkout-note">Ghi chú đơn</label><input id="checkout-note" class="input" placeholder="Ghi chú cho quầy/bếp (tuỳ chọn)"></div>
      <div class="form-error" id="checkout-error"></div>
      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" data-action="close-modal">Huỷ</button>
        <button type="submit" class="btn btn-primary" id="confirm-payment-btn">${icon('check')} Xác nhận thanh toán</button>
      </div>
    </form>`;

  openModal(html, () => {
    const amountInput = $('#checkout-amount');
    const updateChange = () => {
      const amount = Number(amountInput.value) || 0;
      state.checkout.amount = amount;
      $('#change-amount').textContent = money(Math.max(0, amount - t.grand));
    };
    amountInput.addEventListener('input', updateChange);
    updateChange();
    $('#checkout-form').addEventListener('submit', submitCheckout);
  });
}

async function submitCheckout(e) {
  e.preventDefault();
  const btn = $('#confirm-payment-btn');
  const errorEl = $('#checkout-error');
  if (errorEl) errorEl.textContent = '';
  const t = computeTotals();
  const amountPaid = Number(state.checkout?.amount ?? t.grand) || 0;
  if (state.checkout?.method === 'Cash' && amountPaid < t.grand - 0.01) {
    if (errorEl) errorEl.textContent = 'Tiền khách đưa chưa đủ.';
    return;
  }
  const payload = {
    lines: state.pos.cart.map((l) => ({
      menuItemId: l.menuItemId,
      quantity: l.qty,
      isCombo: Boolean(l.isCombo),
      temperature: l.temperature || null,
      ice: l.ice || null,
      sugar: l.sugar || null,
      size: l.size || null,
      note: l.note || null,
      optionValueIds: [],
    })),
    serviceType: state.pos.serviceType,
    tableId: null,
    deliveryAddress: state.pos.serviceType === 'Delivery' ? state.pos.deliveryAddress.trim() : null,
    deliveryFee: state.pos.serviceType === 'Delivery' ? Math.max(0, Number(state.pos.deliveryFee) || 0) : 0,
    phoneNumber: state.pos.customer?.phoneNumber || state.pos.customerPhone.trim() || null,
    customerId: state.pos.customer?.id ?? null,
    customerName: state.pos.customer?.name || null,
    couponCode: state.pos.appliedDiscount?.name || null,
    redeemPoints: t.redeemPoints || 0,
    note: ($('#checkout-note')?.value || '').trim() || null,
    paymentMethod: state.checkout?.method || 'Cash',
    amountPaid,
    username: state.data.staff.username,
  };
  btn.disabled = true;
  btn.textContent = 'Đang xử lý...';
  try {
    const res = await api('/orders/checkout', { method: 'POST', body: payload });
    closeModal();
    state.pos.cart = [];
    state.pos.customer = null;
    state.pos.customerPhone = '';
    state.pos.couponCode = '';
    state.pos.appliedDiscount = null;
    state.pos.redeemPoints = 0;
    state.pos.deliveryAddress = '';
    state.pos.deliveryFee = 0;
    state.pos.cartOpen = false;
    $('#cart-backdrop').classList.remove('show');
    await refreshBootstrap();
    if (state.route === 'pos') renderPos();
    toast(`Đã thanh toán đơn #${res.result.orderId}`);
    if (res.receipt) openReceiptModal(res.receipt);
  } catch (err) {
    if (errorEl) errorEl.textContent = err.message;
    btn.disabled = false;
    btn.innerHTML = `${icon('check')} Xác nhận thanh toán`;
  }
}

function openReceiptModal(receipt) {
  state.lastReceiptText = receipt.text || '';
  const html = `
    <div class="modal-head">
      <div><h2>Hoá đơn #${receipt.orderId}</h2><p>${dateTime(receipt.createdAt)} • ${paymentLabel(receipt.paymentMethod)}</p></div>
      <button type="button" class="icon-btn" data-action="close-modal">${icon('close')}</button>
    </div>
    <pre class="receipt-paper">${esc(receipt.text)}</pre>
    <div class="modal-actions">
      <button type="button" class="btn btn-secondary" data-action="close-modal">Đóng</button>
      <button type="button" class="btn btn-primary" data-action="print-current-receipt">${icon('print')} In hoá đơn</button>
    </div>`;
  openModal(html);
}

function printText(text) {
  const win = window.open('', '_blank', 'width=420,height=680');
  if (!win) { toast('Trình duyệt đã chặn cửa sổ in', 'warn'); return; }
  win.document.write(`<!doctype html><html lang="vi"><head><meta charset="utf-8"><title>Hoá đơn</title><style>body{font-family:Consolas,"Courier New",monospace;font-size:13px;white-space:pre-wrap;padding:14px;color:#111}@media print{@page{margin:5mm}}</style></head><body>${esc(text)}</body></html>`);
  win.document.close();
  win.focus();
  setTimeout(() => { win.print(); }, 120);
}

/* ---------------- Tables ---------------- */
async function renderTables(token) {
  const tables = await api('/tables');
  if (token !== state.renderToken) return;
  state.data.tables = tables;
  $('#main').innerHTML = `
    <div class="toolbar-row">
      <div><h2 style="font-size:17px">${tables.length} bàn</h2><p class="hint">Bấm “Mở bàn” để chọn bàn đó trong màn hình bán hàng.</p></div>
      <div class="row-actions">
        ${tables.length === 0 ? `<button type="button" class="btn btn-secondary" data-action="seed-tables">${icon('plus')} Tạo bàn mẫu</button>` : ''}
        <button type="button" class="btn btn-primary" data-action="add-table">${icon('plus')} Thêm bàn</button>
      </div>
    </div>
    ${tables.length === 0 ? `
      <div class="card empty-state">
        <div class="empty-icon">${icon('tables')}</div>
        <h3>Chưa có bàn nào</h3>
        <p>Thêm bàn thủ công hoặc tạo nhanh 8 bàn mẫu (Bàn 1–8) để bắt đầu.</p>
        <div class="row-actions" style="justify-content:center">
          <button type="button" class="btn btn-primary" data-action="seed-tables">${icon('plus')} Tạo bàn mẫu</button>
          <button type="button" class="btn btn-secondary" data-action="add-table">Thêm bàn</button>
        </div>
      </div>` : `
      <div class="table-grid">
        ${tables.map((t) => `
          <article class="table-card" data-status="${esc(t.status)}">
            <div class="table-card-head">
              <div><h3>${esc(t.name)}</h3><p>${num(t.capacity)} chỗ${t.zone ? ` • ${esc(t.zone)}` : ''}</p></div>
              <span class="badge ${tableStatusClass(t.status)}">${tableStatusLabel(t.status)}</span>
            </div>
            <div class="table-card-actions">
              <select class="input" data-action="table-status" data-id="${t.id}" aria-label="Trạng thái bàn">
                ${['empty', 'occupied', 'reserved'].map((s) => `<option value="${s}" ${t.status === s ? 'selected' : ''}>${tableStatusLabel(s)}</option>`).join('')}
              </select>
              <button type="button" class="btn btn-primary btn-sm" data-action="open-table" data-id="${t.id}">Mở bàn</button>
              <button type="button" class="icon-btn" style="width:36px;height:36px" data-action="delete-table" data-id="${t.id}" aria-label="Xoá bàn">${icon('trash', 'icon-sm')}</button>
            </div>
          </article>`).join('')}
      </div>`}`;
}

function openTableModal() {
  const html = `
    <form id="table-form">
      <div class="modal-head"><div><h2>Thêm bàn</h2><p>Tên bàn, sức chứa và khu vực.</p></div><button type="button" class="icon-btn" data-action="close-modal">${icon('close')}</button></div>
      <div class="field"><label for="table-name">Tên bàn</label><input id="table-name" class="input" placeholder="Ví dụ: Bàn 9" required></div>
      <div class="form-grid">
        <div class="field"><label for="table-capacity">Sức chứa</label><input id="table-capacity" class="input" type="number" min="1" value="4"></div>
        <div class="field"><label for="table-zone">Khu vực</label><input id="table-zone" class="input" placeholder="Tầng 1"></div>
      </div>
      <div class="form-error" id="table-error"></div>
      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" data-action="close-modal">Huỷ</button>
        <button type="submit" class="btn btn-primary">Lưu bàn</button>
      </div>
    </form>`;
  openModal(html, () => {
    $('#table-form').addEventListener('submit', async (e) => {
      e.preventDefault();
      try {
        await api('/tables', { method: 'POST', body: {
          name: $('#table-name').value.trim(),
          capacity: Number($('#table-capacity').value) || 4,
          zone: $('#table-zone').value.trim() || null,
          status: 'empty',
        } });
        closeModal();
        toast('Đã thêm bàn');
        await refreshBootstrap();
        renderRoute();
      } catch (err) { $('#table-error').textContent = err.message; }
    });
  });
}

async function seedTables() {
  try {
    const existing = state.data.tables.map((t) => t.name);
    const names = Array.from({ length: 8 }, (_, i) => `Bàn ${i + 1}`).filter((n) => !existing.includes(n));
    for (const [idx, name] of names.entries()) {
      await api('/tables', { method: 'POST', body: { name, capacity: 4, zone: idx < 4 ? 'Tầng 1' : 'Tầng 2', status: 'empty' } });
    }
    toast('Đã tạo bàn mẫu');
    await refreshBootstrap();
    renderRoute();
  } catch (err) { toast(err.message, 'error'); }
}

/* ---------------- Orders ---------------- */
async function renderOrders(token) {
  $('#main').innerHTML = `<div class="loading">Đang tải đơn hàng...</div>`;
  const query = state.orders.q ? `&q=${encodeURIComponent(state.orders.q)}` : '';
  const orders = await api(`/orders?limit=100${query}`);
  if (token !== state.renderToken) return;
  $('#main').innerHTML = `
    <form id="orders-search-form" class="toolbar-row">
      <div class="search-box" style="flex:1;min-width:220px">
        ${icon('search')}
        <input id="orders-q" class="input" type="search" placeholder="Tìm theo mã đơn, SĐT, hình thức..." value="${esc(state.orders.q)}">
      </div>
      <button type="submit" class="btn btn-secondary">${icon('search')} Tìm</button>
      <button type="button" class="icon-btn" data-action="refresh-route" aria-label="Làm mới">${icon('refresh')}</button>
    </form>
    ${orders.length === 0 ? `
      <div class="card empty-state">
        <div class="empty-icon">${icon('orders')}</div>
        <h3>Chưa có đơn hàng</h3>
        <p>${state.orders.q ? 'Không tìm thấy đơn phù hợp.' : 'Đơn thanh toán từ quầy sẽ xuất hiện tại đây.'}</p>
      </div>` : `
      <div class="order-list">
        ${orders.map((o) => `
          <button type="button" class="order-card" data-action="view-order" data-id="${o.id}">
            <div class="order-id">#${o.id}</div>
            <div class="order-main">
              <div class="order-title">
                <span>${esc(serviceLabel(o.serviceType))}</span>
                <span class="badge ${kitchenClass(o.kitchenStatus)}">${kitchenLabel(o.kitchenStatus)}</span>
              </div>
              <div class="order-sub">
                <span>${o.itemCount} món</span>
                <span>${esc(paymentLabel(o.paymentMethod))}</span>
                ${o.phoneNumber ? `<span>${esc(o.phoneNumber)}</span>` : ''}
              </div>
            </div>
            <div class="order-right">
              <span class="amount">${money(o.totalPrice)}</span>
              <span class="time">${dateTime(o.createdAt)}</span>
            </div>
          </button>`).join('')}
      </div>`}`;

  $('#orders-search-form').addEventListener('submit', (e) => {
    e.preventDefault();
    state.orders.q = $('#orders-q').value.trim();
    renderRoute();
  });
}

function orderDetailHtml(o) {
  const linesHtml = (o.lines || []).map((l) => {
    const opts = (l.options || []).map((opt) => {
      const value = opt.valueName || opt.note || '';
      return value ? `${opt.label}: ${value}` : opt.label;
    }).join(' · ');
    return `<div class="order-detail-line">
      <div><strong>${esc(l.name)}</strong> <span class="muted">×${l.quantity}</span>${opts ? `<div class="opts">${esc(opts)}</div>` : ''}</div>
      <div>${money(l.lineTotal)}</div>
    </div>`;
  }).join('');
  const remaining = Math.max(0, Number(o.totalPrice) - Number(o.refundedTotal || 0));
  const refundsHtml = (o.refunds || []).length
    ? `<div class="summary-box"><div class="label" style="margin:0">Đã hoàn tiền</div>${o.refunds.map((r) => `<div class="totals-row"><span>${dateTime(r.createdAt)} • ${esc(paymentLabel(r.method))}${r.reason ? ` • ${esc(r.reason)}` : ''}</span><strong>-${money(r.amount)}</strong></div>`).join('')}</div>`
    : '';
  return `
    <div class="modal-head">
      <div><h2>Đơn #${o.id}</h2><p>${dateTime(o.createdAt)} • ${esc(serviceLabel(o.serviceType))}</p></div>
      <button type="button" class="icon-btn" data-action="close-modal">${icon('close')}</button>
    </div>
    <div class="status-actions">
      ${['pending', 'sent', 'done'].map((s) => `<button type="button" class="btn btn-sm ${o.kitchenStatus === s ? 'btn-primary' : 'btn-secondary'}" data-action="set-kitchen" data-id="${o.id}" data-status="${s}">${kitchenLabel(s)}</button>`).join('')}
    </div>
    <div class="order-detail-lines">${linesHtml || '<p class="hint">Không có chi tiết món.</p>'}</div>
    <div class="summary-box">
      <div class="totals-row"><span>Tạm tính</span><strong>${money(o.subtotal || lines_html_subtotal(o))}</strong></div>
      ${o.discountAmount > 0 ? `<div class="totals-row"><span>Giảm giá${o.couponCode ? ` (${esc(o.couponCode)})` : ''}</span><strong>-${money(o.discountAmount)}</strong></div>` : ''}
      ${o.taxAmount > 0 ? `<div class="totals-row"><span>VAT</span><strong>${money(o.taxAmount)}</strong></div>` : ''}
      ${o.deliveryFee > 0 ? `<div class="totals-row"><span>Phí giao hàng</span><strong>${money(o.deliveryFee)}</strong></div>` : ''}
      <div class="totals-row total" style="padding-top:5px;margin-top:2px"><span>Tổng cộng</span><strong>${money(o.totalPrice)}</strong></div>
      <div class="totals-row"><span>Thanh toán</span><strong>${esc(paymentLabel(o.paymentMethod))}</strong></div>
      ${o.amountPaid > 0 ? `<div class="totals-row"><span>Khách đưa / tiền thừa</span><strong>${money(o.amountPaid)} / ${money(o.changeAmount)}</strong></div>` : ''}
      ${o.pointsRedeemed > 0 ? `<div class="totals-row"><span>Điểm đã dùng</span><strong>${num(o.pointsRedeemed)}</strong></div>` : ''}
    </div>
    ${o.phoneNumber ? `<p class="hint" style="margin-bottom:6px">Khách: ${esc(o.phoneNumber)}</p>` : ''}
    ${o.deliveryAddress ? `<p class="hint" style="margin-bottom:6px">Địa chỉ giao: ${esc(o.deliveryAddress)}</p>` : ''}
    ${o.note ? `<p class="hint" style="margin-bottom:10px">Ghi chú: ${esc(o.note)}</p>` : ''}
    ${refundsHtml}
    ${remaining > 0 ? `
      <form id="refund-form" class="card" style="padding:12px;margin-top:8px">
        <div class="label" style="margin-bottom:8px">Hoàn tiền (còn tối đa ${money(remaining)})</div>
        <div class="form-grid">
          <div class="field"><label for="refund-amount">Số tiền</label><input id="refund-amount" class="input" type="number" min="0" max="${remaining}" step="1000" value="${remaining}"></div>
          <div class="field"><label for="refund-method">Phương thức</label><select id="refund-method" class="input"><option value="Cash">Tiền mặt</option><option value="Transfer">Chuyển khoản</option><option value="Card">Thẻ</option></select></div>
        </div>
        <div class="field" style="margin-bottom:6px"><label for="refund-reason">Lý do</label><input id="refund-reason" class="input" placeholder="Lý do hoàn tiền"></div>
        <div class="form-error" id="refund-error"></div>
        <button type="submit" class="btn btn-danger btn-sm">${icon('refresh', 'icon-sm')} Xác nhận hoàn tiền</button>
      </form>` : ''}
    <div class="modal-actions">
      <button type="button" class="btn btn-secondary" data-action="close-modal">Đóng</button>
      <button type="button" class="btn btn-primary" data-action="print-order-receipt" data-id="${o.id}">${icon('print')} In hoá đơn</button>
    </div>`;
}
function lines_html_subtotal(o) { return (o.lines || []).reduce((s, l) => s + l.lineTotal, 0); }

async function openOrderDetail(id) {
  try {
    const order = await api(`/orders/${id}`);
    state.activeOrderId = Number(id);
    openModal(orderDetailHtml(order), () => {
      const form = $('#refund-form');
      if (form) {
        form.addEventListener('submit', async (e) => {
          e.preventDefault();
          try {
            await api(`/orders/${id}/refund`, { method: 'POST', body: {
              amount: Number($('#refund-amount').value) || 0,
              method: $('#refund-method').value,
              reason: $('#refund-reason').value.trim() || null,
              username: state.data.staff.username,
            } });
            toast('Đã ghi nhận hoàn tiền');
            await openOrderDetail(id);
            if (state.route === 'orders') renderRoute();
          } catch (err) { $('#refund-error').textContent = err.message; }
        });
      }
    });
  } catch (err) { toast(err.message, 'error'); }
}

async function printOrderReceipt(id) {
  try {
    const receipt = await api(`/orders/${id}/receipt`);
    state.lastReceiptText = receipt.text;
    printText(receipt.text);
  } catch (err) { toast(err.message, 'error'); }
}

/* ---------------- Menu management ---------------- */
function renderMenu() {
  const items = state.data.items || [];
  const cats = state.data.categories || [];
  const discounts = state.data.discounts || [];
  const activeTab = state.menu.activeTab === 'entry' ? 'entry' : 'list';
  const formType = ['product', 'category', 'discount'].includes(state.menu.formType) ? state.menu.formType : 'product';
  const editingId = activeTab === 'entry' && state.menu.editingId ? Number(state.menu.editingId) : null;
  const editingItem = formType === 'product' && editingId ? items.find((i) => i.id === editingId) : null;
  const editingCat = formType === 'category' && editingId ? cats.find((c) => c.id === editingId) : null;
  const editingDiscount = formType === 'discount' && editingId ? discounts.find((d) => d.id === editingId) : null;
  let entryHtml = '';
  if (formType === 'product') {
    entryHtml = cats.length
      ? productFormHtml(editingItem)
      : `<div class="empty-state"><div class="empty-icon">${icon('menu')}</div><h3>Chưa có danh mục</h3><p>Thêm danh mục trước khi thêm sản phẩm.</p><button type="button" class="btn btn-primary btn-sm" data-action="menu-form" data-form="category">${icon('plus', 'icon-sm')} Thêm danh mục</button></div>`;
  } else if (formType === 'category') {
    entryHtml = categoryFormHtml(editingCat);
  } else {
    entryHtml = discountFormHtml(editingDiscount);
  }
  $('#main').innerHTML = `
    ${pageTabsHtml('menu', [{ id: 'list', label: 'Thực đơn' }, { id: 'entry', label: editingId ? 'Sửa thực đơn' : 'Nhập thực đơn' }], activeTab)}
    <section class="page-panel" ${activeTab === 'list' ? '' : 'hidden'}>
      <div class="page-actions">
        <button type="button" class="btn btn-primary" data-action="add-product">${icon('plus')} Thêm sản phẩm</button>
        <button type="button" class="btn btn-secondary" data-action="add-category">${icon('plus')} Thêm danh mục</button>
        <button type="button" class="btn btn-secondary" data-action="add-discount">${icon('plus')} Thêm giảm giá</button>
      </div>
      <div class="menu-columns">
        <div>
          <div class="card">
            <div class="section-title"><h2>Sản phẩm (${items.length})</h2></div>
            <div class="search-box" style="margin-bottom:10px">
              ${icon('search')}
              <input id="menu-search" class="input" type="search" placeholder="Tìm sản phẩm..." value="${esc(state.menu.q)}">
            </div>
            <div class="data-list" id="menu-items-list">${menuItemsListHtml()}</div>
          </div>
        </div>
        <div>
          <div class="card">
            <div class="section-title"><h2>Danh mục (${cats.length})</h2></div>
            ${cats.length === 0 ? '<p class="hint">Chưa có danh mục.</p>' : `<div class="chip-list">${cats.map((c) => `
              <span class="chip">${esc(c.name)}
                <button type="button" class="chip-action" data-action="edit-category" data-id="${c.id}" aria-label="Sửa">${icon('edit', 'icon-sm')}</button>
                <button type="button" class="chip-action" data-action="delete-category" data-id="${c.id}" aria-label="Xoá">${icon('close', 'icon-sm')}</button>
              </span>`).join('')}</div>`}
          </div>
          <div class="card">
            <div class="section-title"><h2>Giảm giá (${discounts.length})</h2></div>
            ${discounts.length === 0 ? '<p class="hint">Chưa có mã giảm giá.</p>' : `<div class="data-list">${discounts.map((d) => `
              <div class="data-row">
                <div>
                  <div class="data-row-title">${esc(d.name)} ${d.isActive ? '<span class="badge badge-success">Đang chạy</span>' : d.isDisabled ? '<span class="badge badge-muted">Đã tắt</span>' : '<span class="badge badge-warning">Ngoài thời gian</span>'}</div>
                  <div class="data-row-sub">${num(d.percentage)}% • ${dateOnly(d.startDate)} → ${dateOnly(d.endDate)}${d.description ? ` • ${esc(d.description)}` : ''}</div>
                </div>
                <div class="row-actions">
                  <button type="button" class="icon-btn" data-action="edit-discount" data-id="${d.id}" aria-label="Sửa">${icon('edit', 'icon-sm')}</button>
                  <button type="button" class="icon-btn" data-action="delete-discount" data-id="${d.id}" aria-label="Xoá">${icon('trash', 'icon-sm')}</button>
                </div>
              </div>`).join('')}</div>`}
          </div>
        </div>
      </div>
    </section>
    <section class="page-panel" ${activeTab === 'entry' ? '' : 'hidden'}>
      <div class="segmented sub-tabs" role="tablist" aria-label="Loại nhập liệu">
        ${[['product', 'Sản phẩm'], ['category', 'Danh mục'], ['discount', 'Giảm giá']].map(([id, label]) => `<button type="button" class="page-tab ${formType === id ? 'active' : ''}" role="tab" aria-selected="${formType === id}" data-action="menu-form" data-form="${id}">${label}</button>`).join('')}
      </div>
      <div class="card form-card">${entryHtml}</div>
    </section>`;
  const search = $('#menu-search');
  if (search) {
    search.addEventListener('input', (e) => {
      state.menu.q = e.target.value;
      const list = $('#menu-items-list');
      if (list) list.innerHTML = menuItemsListHtml();
    });
  }
  if (activeTab === 'entry') {
    if (formType === 'product' && cats.length) bindProductForm(editingItem);
    else if (formType === 'category') bindCategoryForm(editingCat);
    else if (formType === 'discount') bindDiscountForm(editingDiscount);
  }
}
function menuItemsListHtml() {
  const q = state.menu.q.trim().toLowerCase();
  const catNames = Object.fromEntries((state.data.categories || []).map((c) => [c.id, c.name]));
  const items = (state.data.items || []).filter((i) => !q || i.name.toLowerCase().includes(q));
  if (!items.length) return `<div class="empty-state"><div class="empty-icon">${icon('menu')}</div><h3>Không có sản phẩm</h3><p>Thêm sản phẩm mới hoặc đổi từ khoá tìm kiếm.</p></div>`;
  return items.map((i) => `
    <div class="data-row">
      <div>
        <div class="data-row-title">${esc(i.name)}</div>
        <div class="data-row-sub">${esc(catNames[i.categoryId] || 'Không rõ danh mục')} • <span class="price-tag">${money(i.sellPrice)}</span> • vốn ${money(i.capitalPrice)} • tồn ${num(i.quantity)}${i.isLowStock ? ' <span class="badge badge-warning">Sắp hết</span>' : ''}</div>
      </div>
      <div class="row-actions">
        <button type="button" class="icon-btn" data-action="edit-product" data-id="${i.id}" aria-label="Sửa">${icon('edit', 'icon-sm')}</button>
        <button type="button" class="icon-btn" data-action="delete-product" data-id="${i.id}" aria-label="Xoá">${icon('trash', 'icon-sm')}</button>
      </div>
    </div>`).join('');
}

function productFormHtml(item) {
  return `
    <form id="product-form">
      ${formHeadHtml(item ? 'Sửa sản phẩm' : 'Thêm sản phẩm', 'Giá bán, giá vốn và tồn kho hiện tại.')}
      <div class="field"><label for="prod-name">Tên sản phẩm</label><input id="prod-name" class="input" value="${esc(item?.name || '')}" required></div>
      <div class="field"><label for="prod-category">Danh mục</label><select id="prod-category" class="input">${(state.data.categories || []).map((c) => `<option value="${c.id}" ${item?.categoryId === c.id ? 'selected' : ''}>${esc(c.name)}</option>`).join('')}</select></div>
      <div class="form-grid">
        <div class="field"><label for="prod-sell">Giá bán</label><input id="prod-sell" class="input" type="number" min="0" step="1000" value="${item?.sellPrice ?? 0}"></div>
        <div class="field"><label for="prod-capital">Giá vốn</label><input id="prod-capital" class="input" type="number" min="0" step="1000" value="${item?.capitalPrice ?? 0}"></div>
        <div class="field"><label for="prod-qty">Tồn kho</label><input id="prod-qty" class="input" type="number" min="0" value="${item?.quantity ?? 0}"></div>
        <div class="field"><label for="prod-reorder">Định mức cảnh báo</label><input id="prod-reorder" class="input" type="number" min="0" value="${item?.reorderLevel ?? 5}"></div>
      </div>
      <div class="form-error" id="product-error"></div>
      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" data-action="page-tab" data-page="menu" data-tab="list">Huỷ</button>
        <button type="submit" class="btn btn-primary">Lưu sản phẩm</button>
      </div>
    </form>`;
}
function bindProductForm(item) {
  const form = $('#product-form');
  if (!form) return;
  form.addEventListener('submit', async (e) => {
    e.preventDefault();
    const payload = {
      name: $('#prod-name').value.trim(),
      categoryId: Number($('#prod-category').value),
      sellPrice: Number($('#prod-sell').value) || 0,
      capitalPrice: Number($('#prod-capital').value) || 0,
      quantity: Number($('#prod-qty').value) || 0,
      reorderLevel: Number($('#prod-reorder').value) || 0,
      image: null,
    };
    try {
      if (item) await api(`/menu-items/${item.id}`, { method: 'PUT', body: { ...payload, id: item.id } });
      else await api('/menu-items', { method: 'POST', body: payload });
      state.menu.activeTab = 'list';
      state.menu.editingId = null;
      await refreshBootstrap();
      toast(item ? 'Đã cập nhật sản phẩm' : 'Đã thêm sản phẩm');
      renderRoute();
    } catch (err) { $('#product-error').textContent = err.message; }
  });
}
function categoryFormHtml(cat) {
  return `
    <form id="category-form">
      ${formHeadHtml(cat ? 'Sửa danh mục' : 'Thêm danh mục', 'Tên danh mục hiển thị trong thực đơn.')}
      <div class="field"><label for="cat-name">Tên danh mục</label><input id="cat-name" class="input" value="${esc(cat?.name || '')}" required></div>
      <div class="form-error" id="category-error"></div>
      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" data-action="page-tab" data-page="menu" data-tab="list">Huỷ</button>
        <button type="submit" class="btn btn-primary">Lưu danh mục</button>
      </div>
    </form>`;
}
function bindCategoryForm(cat) {
  const form = $('#category-form');
  if (!form) return;
  form.addEventListener('submit', async (e) => {
    e.preventDefault();
    const name = $('#cat-name').value.trim();
    try {
      if (cat) await api(`/categories/${cat.id}`, { method: 'PUT', body: { id: cat.id, name } });
      else await api('/categories', { method: 'POST', body: { name } });
      state.menu.activeTab = 'list';
      state.menu.editingId = null;
      await refreshBootstrap();
      toast(cat ? 'Đã cập nhật danh mục' : 'Đã thêm danh mục');
      renderRoute();
    } catch (err) { $('#category-error').textContent = err.message; }
  });
}
function discountFormHtml(d) {
  return `
    <form id="discount-form">
      ${formHeadHtml(d ? 'Sửa giảm giá' : 'Thêm giảm giá', 'Mã giảm giá chính là tên chương trình.')}
      <div class="field"><label for="disc-name">Tên / mã giảm giá</label><input id="disc-name" class="input" value="${esc(d?.name || '')}" required></div>
      <div class="field"><label for="disc-desc">Mô tả</label><input id="disc-desc" class="input" value="${esc(d?.description || '')}"></div>
      <div class="field"><label for="disc-pct">Phần trăm giảm (%)</label><input id="disc-pct" class="input" type="number" min="1" max="100" step="0.5" value="${d?.percentage ?? 10}"></div>
      <div class="form-grid">
        <div class="field"><label for="disc-start">Ngày bắt đầu</label><input id="disc-start" class="input" type="date" value="${dateOnly(d?.startDate) || todayIso()}"></div>
        <div class="field"><label for="disc-end">Ngày kết thúc</label><input id="disc-end" class="input" type="date" value="${dateOnly(d?.endDate) || dateOnly(new Date(Date.now() + 30 * 86400000))}"></div>
      </div>
      <label style="display:flex;align-items:center;gap:8px;margin-bottom:10px"><input id="disc-disabled" type="checkbox" ${d?.isDisabled ? 'checked' : ''}> Tạm tắt chương trình</label>
      <div class="form-error" id="discount-error"></div>
      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" data-action="page-tab" data-page="menu" data-tab="list">Huỷ</button>
        <button type="submit" class="btn btn-primary">Lưu giảm giá</button>
      </div>
    </form>`;
}
function bindDiscountForm(d) {
  const form = $('#discount-form');
  if (!form) return;
  form.addEventListener('submit', async (e) => {
    e.preventDefault();
    const start = $('#disc-start').value;
    const end = $('#disc-end').value;
    const payload = {
      id: d?.id ?? 0,
      name: $('#disc-name').value.trim(),
      description: $('#disc-desc').value.trim() || null,
      percentage: Number($('#disc-pct').value) || 0,
      isDisabled: $('#disc-disabled').checked,
      startDate: `${start}T00:00:00`,
      endDate: `${end}T23:59:59`,
    };
    try {
      if (d) await api(`/discounts/${d.id}`, { method: 'PUT', body: payload });
      else await api('/discounts', { method: 'POST', body: payload });
      state.menu.activeTab = 'list';
      state.menu.editingId = null;
      await refreshBootstrap();
      toast(d ? 'Đã cập nhật giảm giá' : 'Đã thêm giảm giá');
      renderRoute();
    } catch (err) { $('#discount-error').textContent = err.message; }
  });
}
/* ---------------- Reports ---------------- */
function reportRange() {
  const today = new Date();
  const end = todayIso();
  if (state.reports.range === 'week') {
    const from = new Date(today.getTime() - 6 * 86400000);
    return { from: dateOnly(from), to: end };
  }
  if (state.reports.range === 'month') {
    const from = new Date(today.getTime() - 29 * 86400000);
    return { from: dateOnly(from), to: end };
  }
  if (state.reports.range === 'custom' && state.reports.customFrom && state.reports.customTo) {
    return { from: state.reports.customFrom, to: state.reports.customTo };
  }
  return { from: end, to: end };
}

async function renderReports(token) {
  $('#main').innerHTML = `<div class="loading">Đang tính báo cáo...</div>`;
  const range = reportRange();
  const data = await api(`/analytics/summary?from=${range.from}&to=${range.to}`);
  if (token !== state.renderToken) return;
  const summary = data.summary || {};
  const top = data.topSelling || [];
  const hourly = data.hourly || new Array(24).fill(0);
  const finance = data.finance || {};
  const posRevenue = Number(summary.posRevenue) || 0;
  const salesLogRevenue = Number(summary.salesLogRevenue) || 0;
  const orderCount = Number(summary.orderCount) || 0;
  const salesLogCount = Number(summary.salesLogCount) || 0;
  const rangeText = data.from === data.to ? data.to : `${data.from} → ${data.to}`;
  const averageSub = summary.averageBasis === 'order' ? 'Theo đơn POS' : summary.averageBasis === 'saleslog' ? 'Theo dòng sổ bán hàng' : 'Chưa có dữ liệu';
  const maxHour = Math.max(1, ...hourly);
  const maxTop = Math.max(1, ...top.map((t) => Number(t.revenue) || 0));
  const rangeLabel = { today: 'Hôm nay', week: '7 ngày', month: '30 ngày', custom: `${data.from} → ${data.to}` }[state.reports.range] || 'Hôm nay';
  const topItem = top[0];

  $('#main').innerHTML = `
    <div class="toolbar-row">
      <div class="segmented" style="max-width:420px;flex:1">
        ${[['today', 'Hôm nay'], ['week', '7 ngày'], ['month', '30 ngày']].map(([id, label]) => `<button type="button" class="${state.reports.range === id ? 'active' : ''}" data-action="report-range" data-range="${id}">${label}</button>`).join('')}
      </div>
      <form id="report-custom-form" style="display:flex;gap:6px;align-items:center;flex-wrap:wrap">
        <input type="date" id="report-from" class="input" style="width:auto;min-height:40px" value="${data.from}">
        <span class="muted">→</span>
        <input type="date" id="report-to" class="input" style="width:auto;min-height:40px" value="${data.to}">
        <button type="submit" class="btn btn-secondary btn-sm">Xem</button>
      </form>
    </div>
    <div class="kpi-grid">
      <div class="kpi"><div class="kpi-label">Doanh thu • ${esc(rangeLabel)}</div><div class="kpi-value">${money(summary.totalRevenue)}</div><div class="kpi-sub">POS ${money(posRevenue)} · Sổ bán hàng ${money(salesLogRevenue)}</div></div>
      <div class="kpi"><div class="kpi-label">Số đơn</div><div class="kpi-value">${num(orderCount)}</div><div class="kpi-sub">Sổ bán hàng: ${num(salesLogCount)} dòng</div></div>
      <div class="kpi"><div class="kpi-label">Giá trị trung bình</div><div class="kpi-value">${money(summary.averageTicket)}</div><div class="kpi-sub">${averageSub}</div></div>
      <div class="kpi"><div class="kpi-label">Bán chạy nhất</div><div class="kpi-value" style="font-size:17px">${esc(topItem ? topItem.name : '—')}</div><div class="kpi-sub">${topItem ? money(topItem.revenue) : 'Chưa có dữ liệu'}</div></div>
    </div>
    <div class="card">
      <div class="section-title"><h2>Doanh thu theo giờ (${esc(rangeText)})</h2></div>
      <p class="hint" style="margin:-4px 0 10px">Từ đơn POS, theo giờ địa phương.</p>
      <div class="chart-bars">
        ${hourly.map((v, i) => `<div class="chart-bar-wrap" title="${i}:00 — ${money(v)}">
          <div class="chart-bar" style="height:${Math.max(2, Math.round((Number(v) / maxHour) * 100))}%"></div>
          <span class="chart-label">${i % 3 === 0 ? `${i}h` : ''}</span>
        </div>`).join('')}
      </div>
    </div>
    <div class="card">
      <div class="section-title"><h2>Top món bán chạy</h2></div>
      ${top.length === 0 ? '<p class="hint">Chưa có đơn hàng hoặc số liệu bán trong khoảng thời gian này.</p>' : `<div class="top-list">${top.map((t) => `
        <div class="top-item">
          <div class="top-item-head"><strong>${esc(t.name)}</strong><span>${money(t.revenue)}</span></div>
          <div class="top-track"><div class="top-fill" style="width:${Math.max(3, Math.round((Number(t.revenue) / maxTop) * 100))}%"></div></div>
        </div>`).join('')}</div>`}
    </div>
    <div class="card">
      <div class="section-title"><h2>Thu chi trong khoảng</h2></div>
      <div class="kpi-grid">
        <div class="kpi"><div class="kpi-label">Tổng thu</div><div class="kpi-value" style="color:var(--success)">${money(finance.income)}</div><div class="kpi-sub">${num(finance.count)} dòng sổ</div></div>
        <div class="kpi"><div class="kpi-label">Tổng chi</div><div class="kpi-value" style="color:var(--error)">${money(finance.expense)}</div></div>
        <div class="kpi"><div class="kpi-label">Cân đối</div><div class="kpi-value" style="color:var(--accent)">${money(finance.balance)}</div></div>
      </div>
    </div>`;

  $('#report-custom-form').addEventListener('submit', (e) => {
    e.preventDefault();
    const from = $('#report-from').value;
    const to = $('#report-to').value;
    if (!from || !to) return;
    state.reports.range = 'custom';
    state.reports.customFrom = from;
    state.reports.customTo = to;
    renderRoute();
  });
}

/* ---------------- Customers ---------------- */
async function renderCustomers(token) {
  $('#main').innerHTML = `<div class="loading">Đang tải khách hàng...</div>`;
  const q = state.customers.q ? `?q=${encodeURIComponent(state.customers.q)}` : '';
  const list = await api(`/customers${q}`);
  if (token !== state.renderToken) return;
  state.customers.list = list;
  const activeTab = state.customers.activeTab === 'entry' ? 'entry' : 'list';
  const existing = activeTab === 'entry' && state.customers.editingPhone
    ? list.find((c) => c.phoneNumber === state.customers.editingPhone)
    : null;
  $('#main').innerHTML = `
    ${pageTabsHtml('customers', [{ id: 'list', label: 'Khách hàng' }, { id: 'entry', label: existing ? 'Sửa khách hàng' : 'Thêm khách hàng' }], activeTab)}
    <section class="page-panel" ${activeTab === 'list' ? '' : 'hidden'}>
      <div class="toolbar-row">
        <form id="customer-search-form" style="display:flex;gap:6px;flex:1;min-width:220px">
          <div class="search-box" style="flex:1">
            ${icon('search')}
            <input id="customer-q" class="input" type="search" placeholder="Tìm theo tên hoặc số điện thoại..." value="${esc(state.customers.q)}">
          </div>
          <button type="submit" class="btn btn-secondary">Tìm</button>
        </form>
        <button type="button" class="btn btn-primary" data-action="add-customer">${icon('plus')} Thêm khách hàng</button>
      </div>
      ${list.length === 0 ? `
        <div class="card empty-state"><div class="empty-icon">${icon('customers')}</div><h3>Chưa có khách hàng</h3><p>Khách hàng được tạo từ quầy bán hàng hoặc thêm thủ công tại đây.</p><button type="button" class="btn btn-primary" data-action="add-customer">${icon('plus')} Thêm khách hàng</button></div>` : `
        <div class="card data-list">
          ${list.map((c) => `
            <div class="data-row">
              <div>
                <div class="data-row-title">${esc(c.name || 'Khách ' + c.phoneNumber)} <span class="badge badge-info">${num(c.point)} điểm</span></div>
                <div class="data-row-sub">${esc(c.phoneNumber)}${c.email ? ` • ${esc(c.email)}` : ''}${c.address ? ` • ${esc(c.address)}` : ''}</div>
              </div>
              <div class="row-actions">
                <button type="button" class="icon-btn" data-action="edit-customer" data-phone="${esc(c.phoneNumber)}" aria-label="Sửa">${icon('edit', 'icon-sm')}</button>
                <button type="button" class="icon-btn" data-action="delete-customer" data-phone="${esc(c.phoneNumber)}" aria-label="Xoá">${icon('trash', 'icon-sm')}</button>
              </div>
            </div>`).join('')}
        </div>`}
    </section>
    <section class="page-panel" ${activeTab === 'entry' ? '' : 'hidden'}>
      <div class="card form-card">${customerFormHtml(existing)}</div>
    </section>`;
  $('#customer-search-form').addEventListener('submit', (e) => {
    e.preventDefault();
    state.customers.q = $('#customer-q').value.trim();
    renderRoute();
  });
  if (activeTab === 'entry') bindCustomerForm(existing);
}
function customerFormHtml(existing) {
  return `
    <form id="customer-form">
      ${formHeadHtml(existing ? 'Sửa khách hàng' : 'Thêm khách hàng', existing ? 'Cập nhật thông tin và điểm tích luỹ.' : 'Tạo khách hàng mới để tích điểm.')}
      <div class="field"><label for="fc-name">Tên khách hàng</label><input id="fc-name" class="input" value="${esc(existing?.name || '')}"></div>
      <div class="field"><label for="fc-phone">Số điện thoại</label><input id="fc-phone" class="input" inputmode="tel" value="${esc(existing?.phoneNumber || '')}" ${existing ? 'disabled' : ''} required></div>
      <div class="field"><label for="fc-email">Email</label><input id="fc-email" class="input" type="email" value="${esc(existing?.email || '')}"></div>
      <div class="field"><label for="fc-address">Địa chỉ</label><input id="fc-address" class="input" value="${esc(existing?.address || '')}"></div>
      ${existing ? `<div class="field"><label for="fc-point">Điểm tích luỹ</label><input id="fc-point" class="input" type="number" min="0" value="${existing.point}"></div>` : ''}
      <div class="form-error" id="customer-error"></div>
      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" data-action="page-tab" data-page="customers" data-tab="list">Huỷ</button>
        <button type="submit" class="btn btn-primary">Lưu khách hàng</button>
      </div>
    </form>`;
}
function bindCustomerForm(existing) {
  const form = $('#customer-form');
  if (!form) return;
  form.addEventListener('submit', async (e) => {
    e.preventDefault();
    const payload = {
      name: $('#fc-name').value.trim() || null,
      phoneNumber: $('#fc-phone').value.trim(),
      email: $('#fc-email').value.trim() || null,
      address: $('#fc-address').value.trim() || null,
      point: existing ? Number($('#fc-point').value) || 0 : 0,
    };
    try {
      if (existing) await api(`/customers/${encodeURIComponent(existing.phoneNumber)}`, { method: 'PUT', body: payload });
      else await api('/customers', { method: 'POST', body: payload });
      state.customers.activeTab = 'list';
      state.customers.editingPhone = null;
      toast(existing ? 'Đã cập nhật khách hàng' : 'Đã thêm khách hàng');
      renderRoute();
    } catch (err) { $('#customer-error').textContent = err.message; }
  });
}
/* ---------------- Shift ---------------- */
async function renderShift(token) {
  $('#main').innerHTML = `<div class="loading">Đang tải ca làm việc...</div>`;
  const username = state.data.staff.username;
  const day = todayIso();
  const [current, sessions] = await Promise.all([
    api(`/shifts/current?username=${encodeURIComponent(username)}`),
    api(`/shifts?date=${day}`),
  ]);
  if (token !== state.renderToken) return;
  const activeTab = state.shift.activeTab === 'entry' ? 'entry' : 'list';
  $('#main').innerHTML = `
    ${pageTabsHtml('shift', [{ id: 'list', label: 'Ca trong ngày' }, { id: 'entry', label: current ? 'Kết thúc ca' : 'Mở ca' }], activeTab)}
    <section class="page-panel" ${activeTab === 'list' ? '' : 'hidden'}>
      <div class="module-head card">
        <div><div class="music-kicker">Ca làm việc</div><h2>Ca trong ngày (${day})</h2><p class="hint">${current ? `Ca hiện tại đang mở cho ${esc(username)}.` : 'Chưa mở ca cho hôm nay.'}</p></div>
        <button type="button" class="btn btn-primary" data-action="shift-form">${icon('shift')} ${current ? 'Kết thúc ca' : 'Mở ca'}</button>
      </div>
      <div class="card">
        <div class="section-title"><h2>Ca trong ngày (${day})</h2></div>
        ${sessions.length === 0 ? '<p class="hint">Chưa có ca làm việc nào hôm nay.</p>' : `<div class="data-list">${sessions.map((s) => `
          <div class="data-row">
            <div>
              <div class="data-row-title">${esc(s.username)} ${s.endAt ? '<span class="badge badge-muted">Đã kết thúc</span>' : '<span class="badge badge-success">Đang mở</span>'}</div>
              <div class="data-row-sub">${dateTime(s.startAt)} → ${s.endAt ? dateTime(s.endAt) : '...'} • đầu ca ${money(s.openingCash)}${s.closingCash != null ? ` • cuối ca ${money(s.closingCash)}` : ''}</div>
            </div>
          </div>`).join('')}</div>`}
      </div>
    </section>
    <section class="page-panel" ${activeTab === 'entry' ? '' : 'hidden'}>
      <div class="card form-card">
        <div class="section-title"><h2>Ca hiện tại • ${esc(username)}</h2>${current ? '<span class="badge badge-success">Đang mở</span>' : '<span class="badge badge-muted">Chưa mở ca</span>'}</div>
        ${current ? `
          <div class="kpi-grid" style="margin-bottom:12px">
            <div class="kpi"><div class="kpi-label">Bắt đầu</div><div class="kpi-value" style="font-size:17px">${dateTime(current.startAt)}</div></div>
            <div class="kpi"><div class="kpi-label">Tiền đầu ca</div><div class="kpi-value" style="font-size:20px">${money(current.openingCash)}</div></div>
          </div>
          <form id="end-shift-form">
            <div class="field"><label for="closing-cash">Tiền mặt cuối ca</label><input id="closing-cash" class="input" type="number" min="0" step="1000" value="${current.openingCash}" required></div>
            <div class="form-error" id="shift-error"></div>
            <div class="modal-actions">
              <button type="button" class="btn btn-secondary" data-action="page-tab" data-page="shift" data-tab="list">Huỷ</button>
              <button type="submit" class="btn btn-primary">${icon('check')} Kết thúc ca</button>
            </div>
          </form>` : `
          <form id="start-shift-form">
            <div class="field"><label for="opening-cash">Tiền mặt đầu ca</label><input id="opening-cash" class="input" type="number" min="0" step="1000" value="0" required></div>
            <div class="form-error" id="shift-error"></div>
            <div class="modal-actions">
              <button type="button" class="btn btn-secondary" data-action="page-tab" data-page="shift" data-tab="list">Huỷ</button>
              <button type="submit" class="btn btn-primary">${icon('shift')} Bắt đầu ca</button>
            </div>
          </form>`}
      </div>
    </section>`;
  const startForm = $('#start-shift-form');
  if (startForm) startForm.addEventListener('submit', async (e) => {
    e.preventDefault();
    try {
      await api('/shifts/start', { method: 'POST', body: { username, openingCash: Number($('#opening-cash').value) || 0 } });
      state.shift.activeTab = 'list';
      toast('Đã bắt đầu ca');
      renderRoute();
    } catch (err) { $('#shift-error').textContent = err.message; }
  });
  const endForm = $('#end-shift-form');
  if (endForm) endForm.addEventListener('submit', async (e) => {
    e.preventDefault();
    try {
      await api(`/shifts/${current.id}/end`, { method: 'POST', body: { closingCash: Number($('#closing-cash').value) || 0 } });
      state.shift.activeTab = 'list';
      toast('Đã kết thúc ca');
      renderRoute();
    } catch (err) { $('#shift-error').textContent = err.message; }
  });
}
/* ---------------- Settings ---------------- */
async function renderSettings(token) {
  try {
    state.health = await api('/health');
  } catch { state.health = null; }
  if (token !== state.renderToken) return;
  const s = state.data.settings;
  $('#main').innerHTML = `
    <div class="card">
      <div class="section-title"><h2>Giao diện</h2></div>
      <p class="hint" style="margin-bottom:10px">Chọn giao diện sáng hoặc tối cho thiết bị này.</p>
      <div class="row-actions">
        <button type="button" class="btn btn-secondary" data-action="set-theme" data-theme-choice="dark">${icon('moon')} Tối</button>
        <button type="button" class="btn btn-secondary" data-action="set-theme" data-theme-choice="light">${icon('sun')} Sáng</button>
      </div>
    </div>
    <div class="card">
      <div class="section-title"><h2>Cài ứng dụng (PWA)</h2></div>
      <p class="hint" style="margin-bottom:10px">Cài HienXanh POS lên màn hình chính để dùng như ứng dụng trên điện thoại, máy tính bảng hoặc máy tính.</p>
      <button type="button" class="btn btn-primary hidden" data-action="install-app" id="install-btn-settings"></button>
      <p class="hint" id="install-hint">${state.deferredPrompt ? '' : 'Nếu nút cài đặt không hiện, hãy dùng menu trình duyệt → “Thêm vào màn hình chính” / “Cài ứng dụng”.'}</p>
    </div>
    <div class="card">
      <div class="section-title"><h2>Thông tin cửa hàng</h2></div>
      <div class="data-list">
        <div class="data-row"><div><div class="data-row-title">Tên quán</div><div class="data-row-sub">${esc(s.businessName)}</div></div></div>
        <div class="data-row"><div><div class="data-row-title">Địa chỉ</div><div class="data-row-sub">${esc(s.address || 'Chưa cấu hình')}</div></div></div>
        <div class="data-row"><div><div class="data-row-title">Thuế</div><div class="data-row-sub">${esc(s.taxName || 'VAT')} ${Math.round((Number(s.taxRate) || 0) * 100)}%</div></div></div>
        <div class="data-row"><div><div class="data-row-title">Tích điểm</div><div class="data-row-sub">${money(s.loyaltyEarnPerAmount)} = ${num(s.loyaltyEarnPoints)} điểm • 1 điểm = ${money(s.loyaltyValuePerPoint)}</div></div></div>
        <div class="data-row"><div><div class="data-row-title">Nhân viên</div><div class="data-row-sub">${esc(state.data.staff.displayName)} (${esc(state.data.staff.username)})</div></div></div>
        <div class="data-row"><div><div class="data-row-title">Cơ sở dữ liệu</div><div class="data-row-sub">SQLite • ${esc(state.health?.path || 'data/hienxanh.db')} • API ${state.health ? 'hoạt động' : 'không phản hồi'}</div></div></div>
      </div>
    </div>
    <div class="card">
      <div class="section-title"><h2>Dữ liệu</h2></div>
      <div class="row-actions">
        <button type="button" class="btn btn-secondary" data-action="reload-data">${icon('refresh')} Tải lại dữ liệu</button>
      </div>
    </div>`;
  updateThemeButtons();
  updateInstallButtons();
}

/* ---------------- Modal ---------------- */
function openModal(html, onMount) {
  const root = $('#modal-root');
  root.innerHTML = `<div class="modal-backdrop backdrop show" data-action="close-modal"></div><div class="modal-card" role="dialog" aria-modal="true">${html}</div>`;
  root.classList.add('open');
  document.body.classList.add('modal-open');
  if (onMount) onMount(root);
}
function closeModal() {
  const root = $('#modal-root');
  root.classList.remove('open');
  root.innerHTML = '';
  document.body.classList.remove('modal-open');
}

function pageTabsHtml(page, tabs, active) {
  return `<div class="segmented page-tabs" role="tablist" aria-label="Chuyển chế độ xem">
    ${tabs.map((t) => `<button type="button" class="page-tab ${t.id === active ? 'active' : ''}" role="tab" aria-selected="${t.id === active}" data-action="page-tab" data-page="${page}" data-tab="${t.id}">${esc(t.label)}</button>`).join('')}
  </div>`;
}
function formHeadHtml(title, subtitle = '') {
  return `<div class="modal-head"><div><h2>${esc(title)}</h2>${subtitle ? `<p>${esc(subtitle)}</p>` : ''}</div></div>`;
}

/* ---------------- Admin SQL viewer ---------------- */
async function renderAdmin(token) {
  $('#main').innerHTML = `<div class="loading">Đang tải SQL viewer...</div>`;
  let schema = [];
  try { schema = await api('/admin/schema'); } catch { schema = []; }
  if (token !== state.renderToken) return;
  const defaultSql = 'SELECT name, sell_price, quantity\nFROM menu_items\nORDER BY id\nLIMIT 50';
  $('#main').innerHTML = `
    <div class="module-head card">
      <div><div class="music-kicker">Admin</div><h2>SQL viewer</h2><p class="hint">Chỉ đọc dữ liệu (SELECT / WITH / EXPLAIN / PRAGMA), tối đa 200 dòng mỗi lần chạy.</p></div>
    </div>
    <div class="sql-layout">
      <aside class="card sql-schema">
        <div class="section-title"><h2>Bảng (${num(schema.length)})</h2></div>
        <div class="sql-schema-list">
          ${schema.length === 0 ? '<p class="hint">Không đọc được schema.</p>' : schema.map((t) => `<button type="button" class="sql-table-btn" data-table="${esc(t.name)}" title="${esc((t.columns || []).join(', '))}"><strong>${esc(t.name)}</strong><span>${num((t.columns || []).length)} cột</span></button>`).join('')}
        </div>
      </aside>
      <div class="sql-main">
        <div class="card">
          <div class="field"><label for="admin-sql">Câu lệnh SQL</label><textarea id="admin-sql" class="input sql-editor" rows="6" spellcheck="false">${esc(defaultSql)}</textarea></div>
          <div class="toolbar-row" style="margin:10px 0 0">
            <button type="button" class="btn btn-primary" id="admin-run">${icon('play', 'icon-sm')} Chạy</button>
            <button type="button" class="btn btn-secondary" id="admin-clear">Xoá</button>
            <span class="hint" style="margin-left:auto">Ctrl + Enter để chạy</span>
          </div>
          <div class="form-error" id="admin-sql-error"></div>
        </div>
        <div class="card">
          <div class="section-title"><h2>Kết quả</h2><span class="hint" id="admin-result-meta"></span></div>
          <div id="admin-result" class="sql-result-wrap"><p class="hint">Chưa chạy truy vấn.</p></div>
        </div>
      </div>
    </div>`;
  const runQuery = async () => {
    const sql = $('#admin-sql').value.trim();
    const errEl = $('#admin-sql-error');
    const resultEl = $('#admin-result');
    const metaEl = $('#admin-result-meta');
    if (!sql) { errEl.textContent = 'Vui lòng nhập câu lệnh SQL.'; return; }
    errEl.textContent = '';
    resultEl.innerHTML = '<div class="loading">Đang chạy truy vấn...</div>';
    metaEl.textContent = '';
    try {
      const res = await api('/admin/query', { method: 'POST', body: { sql } });
      const cols = res.columns || [];
      const rows = res.rows || [];
      metaEl.textContent = `${num(res.rowCount)} dòng · ${num(res.elapsedMs)} ms${res.truncated ? ' · đã cắt còn 200 dòng' : ''}`;
      if (!cols.length) {
        resultEl.innerHTML = '<p class="hint">Câu lệnh không trả về cột dữ liệu.</p>';
        return;
      }
      resultEl.innerHTML = `<table class="sql-result-table"><thead><tr>${cols.map((c) => `<th>${esc(c)}</th>`).join('')}</tr></thead><tbody>${rows.length === 0 ? `<tr><td colspan="${cols.length}" class="hint">Không có dòng nào.</td></tr>` : rows.map((row) => `<tr>${cols.map((_, i) => {
        const v = row[i];
        return `<td>${v === null || v === undefined ? '<span class="muted">NULL</span>' : esc(String(v))}</td>`;
      }).join('')}</tr>`).join('')}</tbody></table>`;
    } catch (err) {
      metaEl.textContent = '';
      resultEl.innerHTML = '<p class="hint">Truy vấn lỗi.</p>';
      errEl.textContent = err.message || 'Lỗi truy vấn.';
    }
  };
  $('#admin-run').addEventListener('click', runQuery);
  $('#admin-clear').addEventListener('click', () => {
    $('#admin-sql').value = '';
    $('#admin-result').innerHTML = '<p class="hint">Chưa chạy truy vấn.</p>';
    $('#admin-result-meta').textContent = '';
    $('#admin-sql-error').textContent = '';
    $('#admin-sql').focus();
  });
  $('#admin-sql').addEventListener('keydown', (e) => {
    if ((e.ctrlKey || e.metaKey) && e.key === 'Enter') { e.preventDefault(); runQuery(); }
  });
  document.querySelectorAll('.sql-table-btn').forEach((btn) => btn.addEventListener('click', () => {
    const name = String(btn.dataset.table || '').replace(/"/g, '""');
    $('#admin-sql').value = `SELECT * FROM "${name}"\nLIMIT 100`;
    runQuery();
  }));
  await runQuery();
}

/* ---------------- Notebook modules: finance, ingredients, sales log, recipes ---------------- */
function shortDate(value) {
  if (!value) return '—';
  const s = String(value).slice(0, 10);
  const p = s.split('-');
  return p.length === 3 ? `${p[2]}/${p[1]}/${p[0]}` : s;
}
function addDaysIso(iso, days) {
  const d = new Date(`${iso}T00:00:00`);
  if (Number.isNaN(d.getTime())) return iso;
  d.setDate(d.getDate() + days);
  return dateOnly(d);
}
function expiryState(expiry, finished) {
  if (finished) return { label: 'Đã kết thúc', cls: 'badge-muted' };
  if (!expiry) return { label: 'Không HSD', cls: 'badge-muted' };
  const today = todayIso();
  if (expiry < today) return { label: 'Đã hết hạn', cls: 'badge-error' };
  if (expiry <= addDaysIso(today, 7)) return { label: 'Sắp hết hạn', cls: 'badge-warning' };
  return { label: 'Còn hạn', cls: 'badge-success' };
}

/* Finance ledger */
async function renderFinance(token) {
  $('#main').innerHTML = `<div class="loading">Đang tải sổ thu/chi...</div>`;
  const params = new URLSearchParams();
  if (state.finance.from) params.set('from', state.finance.from);
  if (state.finance.to) params.set('to', state.finance.to);
  const qs = params.toString();
  const data = await api(`/finance${qs ? `?${qs}` : ''}`);
  if (token !== state.renderToken) return;
  const entries = data.entries || [];
  const summary = data.summary || {};
  state.finance.entries = entries;
  state.finance.summary = summary;
  const activeTab = state.finance.activeTab === 'entry' ? 'entry' : 'list';
  const entry = activeTab === 'entry' && state.finance.editingId
    ? entries.find((e) => e.id === Number(state.finance.editingId))
    : null;
  let running = 0;
  const rows = entries.map((e) => {
    running += (Number(e.income) || 0) - (Number(e.expense) || 0);
    return `<div class="ledger-row">
      <span class="ledger-date">${shortDate(e.entryDate)}</span>
      <div class="ledger-desc"><strong>${esc(e.description || 'Thu/chi')}</strong>${e.note ? `<span>${esc(e.note)}</span>` : ''}</div>
      <span class="num amount income">${e.income > 0 ? `+${money(e.income)}` : '—'}</span>
      <span class="num amount expense">${e.expense > 0 ? `-${money(e.expense)}` : '—'}</span>
      <span class="num balance">${money(running)}</span>
      <div class="row-actions">
        <button type="button" class="icon-btn" data-action="finance-edit" data-id="${e.id}" aria-label="Sửa">${icon('edit', 'icon-sm')}</button>
        <button type="button" class="icon-btn" data-action="finance-delete" data-id="${e.id}" aria-label="Xoá">${icon('trash', 'icon-sm')}</button>
      </div>
    </div>`;
  }).join('');
  $('#main').innerHTML = `
    ${pageTabsHtml('finance', [{ id: 'list', label: 'Sổ thu/chi' }, { id: 'entry', label: entry ? 'Sửa thu/chi' : 'Nhập thu/chi' }], activeTab)}
    <section class="page-panel" ${activeTab === 'list' ? '' : 'hidden'}>
      <div class="module-head card">
        <div><div class="music-kicker">Sổ tay</div><h2>Bảng kê thu/chi</h2><p class="hint">Theo dõi thu, chi và số dư theo ngày. Dữ liệu lưu trong SQLite và có thể sửa/xoá.</p></div>
        <button type="button" class="btn btn-primary" data-action="finance-add">${icon('plus')} Thêm thu/chi</button>
      </div>
      <form id="finance-filter" class="filter-bar card">
        <label class="field-inline"><span>Từ ngày</span><input type="date" id="fin-from" class="input" value="${esc(state.finance.from)}"></label>
        <label class="field-inline"><span>Đến ngày</span><input type="date" id="fin-to" class="input" value="${esc(state.finance.to)}"></label>
        <button type="submit" class="btn btn-secondary btn-sm">${icon('search', 'icon-sm')} Lọc</button>
        <button type="button" class="btn btn-ghost btn-sm" data-action="finance-reset">Tất cả</button>
      </form>
      <div class="kpi-grid">
        <div class="kpi"><div class="kpi-label">Tổng thu</div><div class="kpi-value" style="color:var(--success)">${money(summary.income)}</div><div class="kpi-sub">${entries.filter((e) => e.income > 0).length} khoản thu</div></div>
        <div class="kpi"><div class="kpi-label">Tổng chi</div><div class="kpi-value" style="color:var(--error)">${money(summary.expense)}</div><div class="kpi-sub">${entries.filter((e) => e.expense > 0).length} khoản chi</div></div>
        <div class="kpi"><div class="kpi-label">Cân đối</div><div class="kpi-value" style="color:var(--accent)">${money(summary.balance)}</div><div class="kpi-sub">${entries.length} dòng</div></div>
      </div>
      <div class="card">
        <div class="section-title"><h2>Chi tiết (${entries.length})</h2></div>
        ${entries.length === 0 ? `<div class="empty-state"><div class="empty-icon">${icon('wallet')}</div><h3>Chưa có khoản thu chi nào</h3><p>Thêm khoản thu hoặc chi đầu tiên.</p><button type="button" class="btn btn-primary btn-sm" data-action="finance-add">${icon('plus', 'icon-sm')} Thêm thu/chi</button></div>` : `
          <div class="ledger-head"><span>Ngày</span><span>Diễn giải</span><span class="num">Thu</span><span class="num">Chi</span><span class="num">Cân đối</span><span></span></div>
          <div class="ledger-list">${rows}</div>`}
      </div>
    </section>
    <section class="page-panel" ${activeTab === 'entry' ? '' : 'hidden'}>
      <div class="card form-card">${financeFormHtml(entry)}</div>
    </section>`;
  $('#finance-filter').addEventListener('submit', (e) => {
    e.preventDefault();
    state.finance.from = $('#fin-from').value;
    state.finance.to = $('#fin-to').value;
    renderRoute();
  });
  if (activeTab === 'entry') bindFinanceForm(entry);
}
function financeFormHtml(entry) {
  return `
    <form id="finance-form">
      ${formHeadHtml(entry ? 'Sửa khoản thu/chi' : 'Thêm khoản thu/chi', 'Điền ngày, diễn giải và số tiền thu hoặc chi.')}
      <div class="form-grid">
        <div class="field"><label for="fin-date">Ngày</label><input id="fin-date" class="input" type="date" value="${dateOnly(entry?.entryDate) || todayIso()}" required></div>
        <div class="field"><label for="fin-desc">Diễn giải</label><input id="fin-desc" class="input" value="${esc(entry?.description || '')}" placeholder="Thu bán hàng / Chi nguyên liệu..."></div>
      </div>
      <div class="form-grid">
        <div class="field"><label for="fin-income">Thu (₫)</label><input id="fin-income" class="input" type="number" min="0" step="1000" value="${entry?.income ?? 0}"></div>
        <div class="field"><label for="fin-expense">Chi (₫)</label><input id="fin-expense" class="input" type="number" min="0" step="1000" value="${entry?.expense ?? 0}"></div>
      </div>
      <div class="field"><label for="fin-note">Ghi chú</label><input id="fin-note" class="input" value="${esc(entry?.note || '')}"></div>
      <div class="form-error" id="finance-error"></div>
      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" data-action="page-tab" data-page="finance" data-tab="list">Huỷ</button>
        <button type="submit" class="btn btn-primary">Lưu</button>
      </div>
    </form>`;
}
function bindFinanceForm(entry) {
  const form = $('#finance-form');
  if (!form) return;
  form.addEventListener('submit', async (e) => {
    e.preventDefault();
    const payload = {
      id: entry?.id ?? 0,
      entryDate: $('#fin-date').value,
      description: $('#fin-desc').value.trim(),
      income: Number($('#fin-income').value) || 0,
      expense: Number($('#fin-expense').value) || 0,
      note: $('#fin-note').value.trim() || null,
    };
    try {
      if (entry) await api(`/finance/${entry.id}`, { method: 'PUT', body: payload });
      else await api('/finance', { method: 'POST', body: payload });
      state.finance.activeTab = 'list';
      state.finance.editingId = null;
      toast(entry ? 'Đã cập nhật khoản thu/chi' : 'Đã thêm khoản thu/chi');
      renderRoute();
    } catch (err) { $('#finance-error').textContent = err.message; }
  });
}
/* Ingredient tracking */
function catalogForEntry(e) {
  const catalog = state.ingredients.catalog || [];
  return catalog.find((c) => (e.ingredientId && c.id === e.ingredientId) || c.name.toLowerCase() === String(e.itemName || '').trim().toLowerCase()) || null;
}
function catalogStatus(cat) {
  if (!cat || !cat.trackingCount) return { label: 'Chưa nhập', cls: 'badge-muted' };
  if (!cat.expiryDate) return { label: 'Đã nhập', cls: 'badge-info' };
  return expiryState(cat.expiryDate, null);
}
function recipePillsHtml(titles) {
  if (!titles || !titles.length) return '';
  return `<details class="ingredient-recipes">
    <summary>Dùng trong ${titles.length} công thức</summary>
    <div class="ingredient-recipe-list">${titles.map((t) => `<button type="button" class="recipe-pill" data-action="goto-recipe" data-title="${esc(t)}">${esc(t)}</button>`).join('')}</div>
  </details>`;
}
function ingredientsRowsHtml() {
  const q = state.ingredients.q.trim().toLowerCase();
  const entries = state.ingredients.entries.filter((e) => !q || [e.itemName, e.unit, e.supplier, e.note, e.useReason].some((v) => String(v || '').toLowerCase().includes(q)));
  if (!entries.length) {
    return `<div class="empty-state"><div class="empty-icon">${icon('leaf')}</div><h3>Không có nguyên liệu</h3><p>Thêm lần nhập nguyên liệu mới hoặc đổi từ khoá tìm kiếm.</p><button type="button" class="btn btn-primary btn-sm" data-action="ingredient-add">${icon('plus', 'icon-sm')} Thêm nguyên liệu</button></div>`;
  }
  const factsHtml = (facts, className) => facts.length
    ? `<div class="ingredient-facts ${className}">${facts.map(([label, value, modifier = '']) => `<div class="ingredient-fact ${modifier}"><span>${label}</span><strong>${esc(String(value))}</strong></div>`).join('')}</div>`
    : '';
  return entries.map((e) => {
    const status = expiryState(e.expiryDate, e.finishedDate);
    const cat = catalogForEntry(e);
    const purchaseFacts = [
      ['Ngày mua', shortDate(e.purchaseDate)],
      ['Số lượng', `${num(e.quantity)} ${e.unit || ''}`.trim()],
      ['Đơn giá', money(e.unitPrice)],
      ['Thành tiền', money(e.totalPrice), 'ingredient-fact-total'],
    ];
    if (e.supplier) purchaseFacts.push(['Nhà cung cấp', e.supplier, 'ingredient-fact-wide']);
    const details = [
      ['Ngày sản xuất', e.productionDate ? shortDate(e.productionDate) : null],
      ['Hạn sử dụng', e.expiryDate ? shortDate(e.expiryDate) : null],
      ['Mở bao bì', e.openedDate ? shortDate(e.openedDate) : null],
      ['Ngày dùng', e.usedDate ? shortDate(e.usedDate) : null],
      ['Dùng hết', e.finishedDate ? shortDate(e.finishedDate) : null],
      ['Lý do dùng', e.useReason, 'ingredient-fact-wide'],
    ].filter(([, value]) => value);
    const note = String(e.note || '').trim();
    return `<div class="ingredient-row">
      <div class="ingredient-main">
        <div class="ingredient-title"><strong>${esc(e.itemName)}</strong><span class="badge ${status.cls}">${status.label}</span></div>
        ${factsHtml(purchaseFacts, 'ingredient-purchase-facts')}
        ${factsHtml(details, 'ingredient-date-facts')}
        ${note && note.toLocaleLowerCase() !== status.label.toLocaleLowerCase() ? `<div class="ingredient-note">${esc(note)}</div>` : ''}
        ${recipePillsHtml(cat?.recipeTitles || [])}
      </div>
      <div class="row-actions">
        <button type="button" class="icon-btn" data-action="ingredient-edit" data-id="${e.id}" aria-label="Sửa">${icon('edit', 'icon-sm')}</button>
        <button type="button" class="icon-btn" data-action="ingredient-delete" data-id="${e.id}" aria-label="Xoá">${icon('trash', 'icon-sm')}</button>
      </div>
    </div>`;
  }).join('');
}

function ingredientMonitorRowsHtml() {
  const q = state.ingredients.monitorQ.trim().toLocaleLowerCase();
  const items = state.ingredients.catalog.filter((item) =>
    !q || [item.name, item.unit, ...(item.recipeTitles || [])].some((value) => String(value || '').toLocaleLowerCase().includes(q)));
  if (!items.length) {
    return `<div class="empty-state"><div class="empty-icon">${icon('leaf')}</div><h3>Không tìm thấy nguyên liệu</h3><p>Thử từ khoá khác hoặc kiểm tra tab Nhập nguyên liệu.</p></div>`;
  }
  return items.map((item) => {
    const status = catalogStatus(item);
    const hasImports = Number(item.trackingCount) > 0;
    const meta = [
      item.unit ? `Đơn vị: ${esc(item.unit)}` : null,
      hasImports ? `${num(item.trackingCount)} lần nhập` : 'Chưa có lịch sử nhập',
    ].filter(Boolean).join(' • ');
    const details = [
      item.lastPurchaseDate ? `Nhập gần nhất ${shortDate(item.lastPurchaseDate)}` : null,
      item.expiryDate ? `HSD gần nhất ${shortDate(item.expiryDate)}` : null,
    ].filter(Boolean).join(' • ');
    return `<article class="ingredient-row ingredient-monitor-row">
      <div class="ingredient-main">
        <div class="ingredient-title"><strong>${esc(item.name)}</strong><span class="badge ${status.cls}">${status.label}</span></div>
        <div class="ingredient-meta">${meta}</div>
        ${details ? `<div class="ingredient-dates">${esc(details)}</div>` : ''}
        ${recipePillsHtml(item.recipeTitles || [])}
      </div>
    </article>`;
  }).join('');
}

function ingredientEstimateHtml(recipe, portions) {
  if (!recipe) {
    return `<div class="empty-state"><div class="empty-icon">${icon('book')}</div><h3>Chưa có công thức</h3><p>Thêm công thức để ước tính lượng nguyên liệu cần chuẩn bị.</p><button type="button" class="btn btn-secondary btn-sm" data-action="goto-recipes">Quản lý công thức</button></div>`;
  }
  const grouped = new Map();
  for (const item of recipe.items || []) {
    const name = String(item.ingredientName || '').trim();
    const quantity = Number(item.quantity);
    if (!name || !Number.isFinite(quantity) || quantity <= 0) continue;
    const catalogItem = state.ingredients.catalog.find((entry) => entry.id === item.ingredientId
      || entry.name.toLocaleLowerCase() === name.toLocaleLowerCase());
    const unit = String(item.unit || catalogItem?.unit || '').trim();
    const key = `${String(item.ingredientId || name.toLocaleLowerCase())}|${unit.toLocaleLowerCase()}`;
    const current = grouped.get(key) || { name, unit, quantityPerServing: 0 };
    current.quantityPerServing += quantity;
    grouped.set(key, current);
  }
  if (!grouped.size) {
    return `<div class="empty-state"><div class="empty-icon">${icon('leaf')}</div><h3>Chưa có định lượng nguyên liệu</h3><p>Thêm nguyên liệu và số lượng vào công thức để xem ước tính.</p><button type="button" class="btn btn-secondary btn-sm" data-action="goto-recipes">Cập nhật công thức</button></div>`;
  }
  return `
    <div class="estimate-context">Ước tính cho <strong>${num(portions)} phần</strong> · ${esc(recipe.title)}</div>
    <div class="estimate-list">
      ${Array.from(grouped.values()).map((item) => `
        <div class="estimate-row">
          <strong>${esc(item.name)}</strong>
          <span>${num(item.quantityPerServing)} × ${num(portions)} = <strong>${num(item.quantityPerServing * portions)} ${esc(item.unit)}</strong></span>
        </div>`).join('')}
    </div>`;
}

async function renderIngredients(token) {
  $('#main').innerHTML = `<div class="loading">Đang tải nguyên liệu...</div>`;
  const params = new URLSearchParams();
  if (state.ingredients.from) params.set('from', state.ingredients.from);
  if (state.ingredients.to) params.set('to', state.ingredients.to);
  const qs = params.toString();
  const [data, catalog, recipes] = await Promise.all([
    api(`/ingredients${qs ? `?${qs}` : ''}`),
    api('/ingredients/catalog'),
    api('/recipes'),
  ]);
  if (token !== state.renderToken) return;
  state.ingredients.entries = data.entries || [];
  state.ingredients.summary = data.summary || {};
  state.ingredients.catalog = catalog || [];
  state.ingredients.recipes = recipes || [];
  if (!state.ingredients.recipes.some((r) => r.id === state.ingredients.selectedRecipeId)) {
    const firstEstimable = state.ingredients.recipes.find((r) => (r.items || []).some((item) => Number(item.quantity) > 0));
    state.ingredients.selectedRecipeId = (firstEstimable || state.ingredients.recipes[0])?.id ?? null;
  }
  const summary = state.ingredients.summary;
  const activeTab = state.ingredients.activeTab === 'imports' ? 'imports' : 'monitor';
  const expiringCatalogCount = state.ingredients.catalog.filter((item) =>
    item.expiryDate && catalogStatus(item).label === 'Sắp hết hạn').length;
  const untrackedCatalogCount = state.ingredients.catalog.filter((item) => !Number(item.trackingCount)).length;
  $('#main').innerHTML = `
    <div class="segmented ingredient-tabs" role="tablist" aria-label="Quản lý nguyên liệu">
      <button type="button" id="ingredient-tab-monitor" class="ingredient-tab ${activeTab === 'monitor' ? 'active' : ''}" role="tab" aria-selected="${activeTab === 'monitor'}" aria-controls="ingredient-monitor-panel" tabindex="${activeTab === 'monitor' ? '0' : '-1'}" data-ingredient-tab="monitor">Nguyên liệu</button>
      <button type="button" id="ingredient-tab-imports" class="ingredient-tab ${activeTab === 'imports' ? 'active' : ''}" role="tab" aria-selected="${activeTab === 'imports'}" aria-controls="ingredient-import-panel" tabindex="${activeTab === 'imports' ? '0' : '-1'}" data-ingredient-tab="imports">Nhập nguyên liệu</button>
    </div>
    <section class="ingredient-tab-panel" id="ingredient-monitor-panel" role="tabpanel" aria-labelledby="ingredient-tab-monitor" ${activeTab === 'monitor' ? '' : 'hidden'}>
      <p class="hint ingredient-panel-hint">Theo dõi hạn dùng, lần nhập gần nhất và công thức sử dụng.</p>
      <div class="kpi-grid ingredient-kpis">
        <div class="kpi"><div class="kpi-label">Nguyên liệu</div><div class="kpi-value">${num(state.ingredients.catalog.length)}</div><div class="kpi-sub">Trong danh mục</div></div>
        <div class="kpi"><div class="kpi-label">Sắp hết hạn (7 ngày)</div><div class="kpi-value" style="color:var(--warning)">${num(expiringCatalogCount)}</div><div class="kpi-sub">Cần dùng sớm</div></div>
        <div class="kpi"><div class="kpi-label">Chưa nhập</div><div class="kpi-value">${num(untrackedCatalogCount)}</div><div class="kpi-sub">Chưa có lần nhập</div></div>
      </div>
      <div class="filter-bar card ingredient-filter ingredient-monitor-filter">
        <label class="field-inline grow"><span>Tìm nguyên liệu</span><input id="ingredient-catalog-q" class="input" type="search" value="${esc(state.ingredients.monitorQ)}" placeholder="Tên, đơn vị hoặc công thức"></label>
      </div>
      <section class="ingredient-history">
        <div class="section-title"><h2>Danh mục nguyên liệu (${state.ingredients.catalog.length})</h2></div>
        <div id="ingredient-catalog-list">${ingredientMonitorRowsHtml()}</div>
      </section>
      <details class="card recipe-estimate ingredient-estimate">
        <summary class="ingredient-estimate-summary">
          <span><strong>Ước tính theo công thức</strong><small>Chọn công thức và số phần; không tự trừ tồn kho.</small></span>
        </summary>
        <div class="ingredient-estimate-body">
          <div class="estimate-head">
            <button type="button" class="btn btn-secondary btn-sm" data-action="goto-recipes">Quản lý công thức</button>
          </div>
          <div class="estimate-controls">
            <label class="field-inline grow"><span>Công thức</span>
              <select id="ingredient-estimate-recipe" class="input" ${state.ingredients.recipes.length ? '' : 'disabled'}>
                ${state.ingredients.recipes.map((r) => `<option value="${r.id}" ${r.id === state.ingredients.selectedRecipeId ? 'selected' : ''}>${esc(r.title)}</option>`).join('')}
              </select>
            </label>
            <label class="field-inline"><span>Số phần dự kiến</span>
              <input id="ingredient-estimate-portions" class="input" type="number" min="1" step="1" value="${state.ingredients.estimatePortions}">
            </label>
          </div>
          <div id="ingredient-estimate-results">${ingredientEstimateHtml(state.ingredients.recipes.find((r) => r.id === state.ingredients.selectedRecipeId), state.ingredients.estimatePortions)}</div>
        </div>
      </details>
    </section>
    <section class="ingredient-tab-panel" id="ingredient-import-panel" role="tabpanel" aria-labelledby="ingredient-tab-imports" ${activeTab === 'imports' ? '' : 'hidden'}>
      <div class="module-head card ingredient-module-head">
        <div class="ingredient-header-copy"><h2>Lịch sử nhập kho</h2><p class="hint">Thêm lần nhập mới hoặc sửa thông tin từng lô.</p></div>
        <button type="button" class="btn btn-primary btn-sm" data-action="ingredient-add">${icon('plus', 'icon-sm')} Nhập kho</button>
      </div>
      <div class="kpi-grid ingredient-kpis">
        <div class="kpi"><div class="kpi-label">Tổng chi nhập</div><div class="kpi-value">${money(summary.totalSpent)}</div><div class="kpi-sub">${num(summary.count)} lần nhập</div></div>
        <div class="kpi"><div class="kpi-label">Lô sắp hết hạn</div><div class="kpi-value" style="color:var(--warning)">${num(summary.expiringSoon)}</div><div class="kpi-sub">Trong 7 ngày tới</div></div>
        <div class="kpi"><div class="kpi-label">Đã dùng hết</div><div class="kpi-value">${num(state.ingredients.entries.filter((e) => e.finishedDate).length)}</div><div class="kpi-sub">Lượt nhập đã kết thúc</div></div>
      </div>
      <form id="ingredient-filter" class="filter-bar card ingredient-filter">
        <label class="field-inline grow"><span>Tìm nguyên liệu</span><input id="ing-q" class="input" type="search" value="${esc(state.ingredients.q)}" placeholder="Tên, nhà cung cấp hoặc ghi chú"></label>
        <label class="field-inline"><span>Từ ngày mua</span><input type="date" id="ing-from" class="input" value="${esc(state.ingredients.from)}"></label>
        <label class="field-inline"><span>Đến ngày</span><input type="date" id="ing-to" class="input" value="${esc(state.ingredients.to)}"></label>
        <button type="submit" class="btn btn-secondary btn-sm">${icon('search', 'icon-sm')} Lọc</button>
        <button type="button" class="btn btn-ghost btn-sm" data-action="ingredient-reset">Xoá lọc</button>
      </form>
      <section class="ingredient-history">
        <div class="section-title"><h2>Lịch sử nhập kho (${state.ingredients.entries.length})</h2></div>
        <div id="ingredients-list">${ingredientsRowsHtml()}</div>
      </section>
    </section>`;
  document.querySelectorAll('.ingredient-tab').forEach((button) => {
    button.addEventListener('click', () => {
      const tab = button.dataset.ingredientTab === 'imports' ? 'imports' : 'monitor';
      state.ingredients.activeTab = tab;
      document.querySelectorAll('.ingredient-tab').forEach((tabButton) => {
        const selected = tabButton.dataset.ingredientTab === tab;
        tabButton.classList.toggle('active', selected);
        tabButton.setAttribute('aria-selected', String(selected));
        tabButton.tabIndex = selected ? 0 : -1;
      });
      $('#ingredient-monitor-panel').hidden = tab !== 'monitor';
      $('#ingredient-import-panel').hidden = tab !== 'imports';
    });
    button.addEventListener('keydown', (event) => {
      const tabs = Array.from(document.querySelectorAll('.ingredient-tab'));
      const index = tabs.indexOf(button);
      let nextIndex;
      if (event.key === 'ArrowRight') nextIndex = (index + 1) % tabs.length;
      else if (event.key === 'ArrowLeft') nextIndex = (index + tabs.length - 1) % tabs.length;
      else if (event.key === 'Home') nextIndex = 0;
      else if (event.key === 'End') nextIndex = tabs.length - 1;
      if (nextIndex === undefined) return;
      event.preventDefault();
      tabs[nextIndex].focus();
      tabs[nextIndex].click();
    });
  });
  $('#ingredient-catalog-q').addEventListener('input', (e) => {
    state.ingredients.monitorQ = e.target.value;
    $('#ingredient-catalog-list').innerHTML = ingredientMonitorRowsHtml();
  });
  const estimateRecipe = $('#ingredient-estimate-recipe');
  const estimatePortions = $('#ingredient-estimate-portions');
  const updateEstimate = () => {
    const portions = Number(estimatePortions.value);
    if (!Number.isInteger(portions) || portions < 1) {
      $('#ingredient-estimate-results').innerHTML = `<p class="estimate-validation">Nhập số phần từ 1 trở lên.</p>`;
      return;
    }
    state.ingredients.estimatePortions = portions;
    const recipe = state.ingredients.recipes.find((r) => r.id === Number(estimateRecipe.value));
    $('#ingredient-estimate-results').innerHTML = ingredientEstimateHtml(recipe, portions);
  };
  estimateRecipe.addEventListener('change', () => {
    state.ingredients.selectedRecipeId = Number(estimateRecipe.value) || null;
    updateEstimate();
  });
  estimatePortions.addEventListener('input', updateEstimate);
  $('#ing-q').addEventListener('input', (e) => {
    state.ingredients.q = e.target.value;
    $('#ingredients-list').innerHTML = ingredientsRowsHtml();
  });
  $('#ingredient-filter').addEventListener('submit', (e) => {
    e.preventDefault();
    state.ingredients.q = $('#ing-q').value;
    state.ingredients.from = $('#ing-from').value;
    state.ingredients.to = $('#ing-to').value;
    renderRoute();
  });
}

function openIngredientModal(id) {
  const e = id ? state.ingredients.entries.find((x) => x.id === Number(id)) : null;
  const html = `
    <form id="ingredient-form">
      <div class="modal-head"><div><h2>${e ? 'Sửa nguyên liệu' : 'Thêm nguyên liệu'}</h2><p>Theo dõi ngày mua, hạn dùng và sử dụng.</p></div><button type="button" class="icon-btn" data-action="close-modal">${icon('close')}</button></div>
      <div class="form-grid">
        <div class="field"><label for="ing-name">Tên nguyên liệu</label><input id="ing-name" class="input" list="ingredient-name-list" autocomplete="off" value="${esc(e?.itemName || '')}" placeholder="Chọn nguyên liệu có sẵn hoặc nhập tên mới" required>
          <datalist id="ingredient-name-list">${(state.ingredients.catalog || []).map((c) => `<option value="${esc(c.name)}">${esc(c.unit || '')}</option>`).join('')}</datalist>
        </div>
        <div class="field"><label for="ing-purchase">Ngày mua</label><input id="ing-purchase" class="input" type="date" value="${dateOnly(e?.purchaseDate) || todayIso()}"></div>
      </div>
      <div class="form-grid-3">
        <div class="field"><label for="ing-unit">ĐVT</label><input id="ing-unit" class="input" value="${esc(e?.unit || '')}" placeholder="gói, kg, lít..."></div>
        <div class="field"><label for="ing-qty">Số lượng</label><input id="ing-qty" class="input" type="number" min="0" step="0.01" value="${e?.quantity ?? 1}"></div>
        <div class="field"><label for="ing-price">Đơn giá</label><input id="ing-price" class="input" type="number" min="0" step="1000" value="${e?.unitPrice ?? 0}"></div>
      </div>
      <div class="form-grid">
        <div class="field"><label for="ing-total">Thành tiền</label><input id="ing-total" class="input" type="number" min="0" step="1000" value="${e?.totalPrice ?? 0}"></div>
        <div class="field"><label for="ing-supplier">Nhà cung cấp</label><input id="ing-supplier" class="input" value="${esc(e?.supplier || '')}"></div>
      </div>
      <div class="form-grid-3">
        <div class="field"><label for="ing-prod">Ngày sản xuất</label><input id="ing-prod" class="input" type="date" value="${dateOnly(e?.productionDate)}"></div>
        <div class="field"><label for="ing-expiry">Hạn sử dụng</label><input id="ing-expiry" class="input" type="date" value="${dateOnly(e?.expiryDate)}"></div>
        <div class="field"><label for="ing-opened">Ngày mở bao bì</label><input id="ing-opened" class="input" type="date" value="${dateOnly(e?.openedDate)}"></div>
      </div>
      <div class="form-grid-3">
        <div class="field"><label for="ing-used">Ngày dùng</label><input id="ing-used" class="input" type="date" value="${dateOnly(e?.usedDate)}"></div>
        <div class="field"><label for="ing-finished">Ngày kết thúc</label><input id="ing-finished" class="input" type="date" value="${dateOnly(e?.finishedDate)}"></div>
        <div class="field"><label for="ing-reason">Lý do dùng</label><input id="ing-reason" class="input" value="${esc(e?.useReason || '')}" placeholder="Pha chế / Hết hạn..."></div>
      </div>
      <div class="field"><label for="ing-note">Ghi chú</label><input id="ing-note" class="input" value="${esc(e?.note || '')}"></div>
      <div class="form-error" id="ingredient-error"></div>
      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" data-action="close-modal">Huỷ</button>
        <button type="submit" class="btn btn-primary">Lưu nguyên liệu</button>
      </div>
    </form>`;
  openModal(html, () => {
    let totalTouched = !!e;
    const syncTotal = () => {
      if (totalTouched) return;
      const total = (Number($('#ing-qty').value) || 0) * (Number($('#ing-price').value) || 0);
      $('#ing-total').value = String(total);
    };
    $('#ing-qty').addEventListener('input', syncTotal);
    $('#ing-price').addEventListener('input', syncTotal);
    $('#ing-total').addEventListener('input', () => { totalTouched = true; });
    $('#ingredient-form').addEventListener('submit', async (ev) => {
      ev.preventDefault();
      const qty = Number($('#ing-qty').value) || 0;
      const price = Number($('#ing-price').value) || 0;
      const itemName = $('#ing-name').value.trim();
      const matched = (state.ingredients.catalog || []).find((c) => c.name.toLowerCase() === itemName.toLowerCase());
      const payload = {
        id: e?.id ?? 0,
        ingredientId: matched ? matched.id : null,
        purchaseDate: $('#ing-purchase').value || null,
        itemName,
        unit: $('#ing-unit').value.trim(),
        quantity: qty,
        unitPrice: price,
        totalPrice: Number($('#ing-total').value) || 0,
        productionDate: $('#ing-prod').value || null,
        expiryDate: $('#ing-expiry').value || null,
        openedDate: $('#ing-opened').value || null,
        usedDate: $('#ing-used').value || null,
        finishedDate: $('#ing-finished').value || null,
        useReason: $('#ing-reason').value.trim() || null,
        supplier: $('#ing-supplier').value.trim() || null,
        note: $('#ing-note').value.trim() || null,
      };
      try {
        if (e) await api(`/ingredients/${e.id}`, { method: 'PUT', body: payload });
        else await api('/ingredients', { method: 'POST', body: payload });
        closeModal();
        toast(e ? 'Đã cập nhật nguyên liệu' : 'Đã thêm nguyên liệu');
        renderRoute();
      } catch (err) { $('#ingredient-error').textContent = err.message; }
    });
  });
}

/* Daily sales log */
async function renderSalesLog(token) {
  $('#main').innerHTML = `<div class="loading">Đang tải sổ bán hàng...</div>`;
  const params = new URLSearchParams();
  if (state.saleslog.from) params.set('from', state.saleslog.from);
  if (state.saleslog.to) params.set('to', state.saleslog.to);
  const qs = params.toString();
  const data = await api(`/sales-log${qs ? `?${qs}` : ''}`);
  if (token !== state.renderToken) return;
  const entries = data.entries || [];
  const summary = data.summary || {};
  state.saleslog.entries = entries;
  state.saleslog.summary = summary;
  const activeTab = state.saleslog.activeTab === 'entry' ? 'entry' : 'list';
  const entry = activeTab === 'entry' && state.saleslog.editingId
    ? entries.find((x) => x.id === Number(state.saleslog.editingId))
    : null;
  const byDate = {};
  for (const e of entries) (byDate[e.saleDate] ||= []).push(e);
  const dates = Object.keys(byDate).sort().reverse();
  const daysHtml = dates.map((day) => {
    const rows = byDate[day];
    const qty = rows.reduce((s, e) => s + e.quantity, 0);
    const revenue = rows.reduce((s, e) => s + e.lineTotal, 0);
    return `<div class="sales-day">
      <div class="sales-day-head"><strong>${shortDate(day)}</strong><span>${num(qty)} ly • ${money(revenue)}</span></div>
      ${rows.map((e) => `<div class="sales-row">
        <span class="sales-item">${esc(e.itemName)}</span>
        <span class="muted">${num(e.quantity)} × ${money(e.unitPrice)}</span>
        <span class="num sales-total">${money(e.lineTotal)}</span>
        <div class="row-actions">
          <button type="button" class="icon-btn" data-action="sale-edit" data-id="${e.id}" aria-label="Sửa">${icon('edit', 'icon-sm')}</button>
          <button type="button" class="icon-btn" data-action="sale-delete" data-id="${e.id}" aria-label="Xoá">${icon('trash', 'icon-sm')}</button>
        </div>
      </div>`).join('')}
    </div>`;
  }).join('');
  $('#main').innerHTML = `
    ${pageTabsHtml('saleslog', [{ id: 'list', label: 'Sổ bán hàng' }, { id: 'entry', label: entry ? 'Sửa số liệu' : 'Nhập số liệu' }], activeTab)}
    <section class="page-panel" ${activeTab === 'list' ? '' : 'hidden'}>
      <div class="module-head card">
        <div><div class="music-kicker">Sổ bán hàng</div><h2>Số lượng món bán theo ngày</h2><p class="hint">Ghi nhận số ly từng món mỗi ngày và đối chiếu với doanh thu.</p></div>
        <button type="button" class="btn btn-primary" data-action="sale-add">${icon('plus')} Thêm số liệu</button>
      </div>
      <form id="saleslog-filter" class="filter-bar card">
        <label class="field-inline"><span>Từ ngày</span><input type="date" id="sale-from" class="input" value="${esc(state.saleslog.from)}"></label>
        <label class="field-inline"><span>Đến ngày</span><input type="date" id="sale-to" class="input" value="${esc(state.saleslog.to)}"></label>
        <button type="submit" class="btn btn-secondary btn-sm">${icon('search', 'icon-sm')} Lọc</button>
        <button type="button" class="btn btn-ghost btn-sm" data-action="saleslog-reset">Tất cả</button>
      </form>
      <div class="kpi-grid">
        <div class="kpi"><div class="kpi-label">Doanh thu theo sổ</div><div class="kpi-value">${money(summary.totalRevenue)}</div></div>
        <div class="kpi"><div class="kpi-label">Tổng ly</div><div class="kpi-value">${num(summary.totalQuantity)}</div><div class="kpi-sub">${num(summary.items)} món</div></div>
        <div class="kpi"><div class="kpi-label">Ngày có bán</div><div class="kpi-value">${num(summary.days)}</div></div>
      </div>
      <div class="card">
        <div class="section-title"><h2>Theo ngày (${dates.length})</h2></div>
        ${dates.length === 0 ? `<div class="empty-state"><div class="empty-icon">${icon('orders')}</div><h3>Chưa có số liệu bán hàng</h3><p>Thêm số ly bán được cho một ngày.</p><button type="button" class="btn btn-primary btn-sm" data-action="sale-add">${icon('plus', 'icon-sm')} Thêm số liệu</button></div>` : `<div class="sales-days">${daysHtml}</div>`}
      </div>
    </section>
    <section class="page-panel" ${activeTab === 'entry' ? '' : 'hidden'}>
      <div class="card form-card">${saleFormHtml(entry)}</div>
    </section>`;
  $('#saleslog-filter').addEventListener('submit', (e) => {
    e.preventDefault();
    state.saleslog.from = $('#sale-from').value;
    state.saleslog.to = $('#sale-to').value;
    renderRoute();
  });
  if (activeTab === 'entry') bindSaleForm(entry);
}
function saleFormHtml(e) {
  const items = state.data.items || [];
  const options = items.map((i) => `<option value="${esc(i.name)}" data-price="${i.sellPrice}" ${e?.itemName === i.name ? 'selected' : ''}>${esc(i.name)} — ${money(i.sellPrice)}</option>`).join('');
  return `
    <form id="sale-form">
      ${formHeadHtml(e ? 'Sửa số liệu bán' : 'Thêm số liệu bán', 'Chọn món, ngày bán và số lượng ly.')}
      <div class="form-grid">
        <div class="field"><label for="sale-date">Ngày bán</label><input id="sale-date" class="input" type="date" value="${dateOnly(e?.saleDate) || todayIso()}" required></div>
        <div class="field"><label for="sale-item">Món</label><select id="sale-item" class="input">${e && !items.some((i) => i.name === e.itemName) ? `<option value="${esc(e.itemName)}" selected>${esc(e.itemName)}</option>` : ''}${options}</select></div>
      </div>
      <div class="form-grid">
        <div class="field"><label for="sale-qty">Số lượng (ly)</label><input id="sale-qty" class="input" type="number" min="1" step="1" value="${e?.quantity ?? 1}" required></div>
        <div class="field"><label for="sale-price">Đơn giá</label><input id="sale-price" class="input" type="number" min="0" step="1000" value="${e?.unitPrice ?? items[0]?.sellPrice ?? 0}"></div>
      </div>
      <div class="field"><label for="sale-note">Ghi chú</label><input id="sale-note" class="input" value="${esc(e?.note || '')}"></div>
      <div class="form-error" id="sale-error"></div>
      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" data-action="page-tab" data-page="saleslog" data-tab="list">Huỷ</button>
        <button type="submit" class="btn btn-primary">Lưu số liệu</button>
      </div>
    </form>`;
}
function bindSaleForm(e) {
  const form = $('#sale-form');
  if (!form) return;
  $('#sale-item').addEventListener('change', (ev) => {
    const price = ev.target.selectedOptions[0]?.dataset.price;
    if (price) $('#sale-price').value = price;
  });
  form.addEventListener('submit', async (ev) => {
    ev.preventDefault();
    const payload = {
      id: e?.id ?? 0,
      saleDate: $('#sale-date').value,
      itemName: $('#sale-item').value,
      quantity: Number($('#sale-qty').value) || 0,
      unitPrice: Number($('#sale-price').value) || 0,
      note: $('#sale-note').value.trim() || null,
    };
    try {
      if (e) await api(`/sales-log/${e.id}`, { method: 'PUT', body: payload });
      else await api('/sales-log', { method: 'POST', body: payload });
      state.saleslog.activeTab = 'list';
      state.saleslog.editingId = null;
      toast(e ? 'Đã cập nhật số liệu' : 'Đã thêm số liệu');
      renderRoute();
    } catch (err) { $('#sale-error').textContent = err.message; }
  });
}
/* Recipes */
const RECIPE_UNIT_ALIASES = {
  gram: 'g', grams: 'g', gam: 'g', gr: 'g',
  kilogram: 'kg', kilograms: 'kg', kilogam: 'kg', kilôgam: 'kg', 'ký': 'kg', 'kí': 'kg',
  milliliter: 'ml', milliliters: 'ml', mililit: 'ml',
  liter: 'l', liters: 'l', litre: 'l', litres: 'l', lit: 'l', lít: 'l',
};
const RECIPE_METRIC_UNITS = {
  mg: { dimension: 'mass', factor: 0.001 },
  g: { dimension: 'mass', factor: 1 },
  kg: { dimension: 'mass', factor: 1000 },
  ml: { dimension: 'volume', factor: 1 },
  l: { dimension: 'volume', factor: 1000 },
};
function recipeUnitKey(unit) {
  const key = String(unit || '').trim().toLocaleLowerCase().replace(/\s+/g, '').replace(/\./g, '');
  return RECIPE_UNIT_ALIASES[key] || key;
}
function recipeCatalogItem(item) {
  const catalog = state.recipes.catalog || [];
  const name = String(item.ingredientName || '').trim().toLocaleLowerCase();
  return catalog.find((entry) => item.ingredientId && entry.id === item.ingredientId)
    || catalog.find((entry) => entry.name.toLocaleLowerCase() === name);
}
function recipeIngredientCost(item) {
  const quantity = Number(item.quantity);
  if (!Number.isFinite(quantity) || quantity <= 0) return { amount: null, reason: 'quantity' };

  const catalogItem = recipeCatalogItem(item);
  const unitPrice = Number(catalogItem?.latestUnitPrice);
  if (!Number.isFinite(unitPrice) || unitPrice <= 0) return { amount: null, reason: 'price' };

  const recipeUnit = String(item.unit || catalogItem?.unit || '').trim();
  const purchaseUnit = String(catalogItem?.latestPriceUnit || '').trim();
  const recipeKey = recipeUnitKey(recipeUnit);
  const purchaseKey = recipeUnitKey(purchaseUnit);
  if (!recipeKey || !purchaseKey) return { amount: null, reason: 'unit', recipeUnit, purchaseUnit };

  const recipeMeasure = RECIPE_METRIC_UNITS[recipeKey];
  const purchaseMeasure = RECIPE_METRIC_UNITS[purchaseKey];
  if (recipeMeasure && purchaseMeasure && recipeMeasure.dimension === purchaseMeasure.dimension) {
    return {
      amount: quantity * unitPrice * recipeMeasure.factor / purchaseMeasure.factor,
      reason: null,
    };
  }
  if (recipeKey === purchaseKey) return { amount: quantity * unitPrice, reason: null };
  return { amount: null, reason: 'mismatch', recipeUnit, purchaseUnit };
}
function recipeItemsHtml(r) {
  const items = r.items || [];
  if (!items.length) return `<div class="recipe-text">${esc(r.ingredients || '—')}</div>`;
  return `<div class="recipe-ing-list">${items.map((it) => {
    const cat = recipeCatalogItem(it);
    const st = catalogStatus(cat);
    const cost = recipeIngredientCost(it);
    const costLabel = cost.amount !== null
      ? `Vốn: ${money(cost.amount)}`
      : cost.reason === 'mismatch'
        ? `Chưa khớp ĐVT: ${cost.recipeUnit} / ${cost.purchaseUnit}`
        : cost.reason === 'quantity'
          ? 'Thiếu định lượng'
          : cost.reason === 'unit'
            ? 'Thiếu đơn vị'
            : 'Chưa có giá nhập';
    return `<button type="button" class="recipe-ing" data-action="goto-ingredient" data-name="${esc(it.ingredientName)}" title="Xem trong quản lý nguyên liệu">
      <span class="recipe-ing-name">${esc(it.ingredientName)}</span>
      <span class="recipe-ing-qty"><span>${it.quantity > 0 ? num(it.quantity) : ''} ${esc(it.unit || '')}${it.note ? ` <span class="muted">(${esc(it.note)})</span>` : ''}</span><span class="recipe-ing-cost ${cost.amount !== null ? 'is-priced' : 'is-missing'}">${esc(costLabel)}</span></span>
      <span class="badge ${st.cls}">${st.label}</span>
    </button>`;
  }).join('')}</div>`;
}
function recipeIngredientsDisclosureHtml(r) {
  const items = r.items || [];
  return `<details class="recipe-section recipe-ingredients-disclosure">
    <summary class="recipe-ingredients-summary">
      <span class="label">Nguyên liệu</span>
      ${items.length ? `<span class="recipe-disclosure-count">${num(items.length)} mục</span>` : ''}
    </summary>
    ${recipeItemsHtml(r)}
  </details>`;
}
function escapeRegExp(value) {
  return value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
}
function inlineRecipeIngredientLinks(text, names) {
  if (!names.length) return esc(text);
  const pattern = new RegExp(`(${names.map(escapeRegExp).join('|')})`, 'gi');
  return String(text).split(pattern).map((part) => {
    const name = names.find((candidate) => candidate.toLocaleLowerCase() === part.toLocaleLowerCase());
    return name
      ? `<button type="button" class="recipe-inline-ingredient-link" data-action="goto-ingredient" data-name="${esc(name)}" title="Mở nguyên liệu trong kho">${esc(part)}</button>`
      : esc(part);
  }).join('');
}
function recipeStepsHtml(r) {
  const steps = String(r.steps || '').split(/\r?\n/).map((step) => step.trim()).filter(Boolean);
  if (!steps.length) return `<div class="recipe-text">—</div>`;
  const names = Array.from(new Set((r.items || [])
    .map((item) => String(item.ingredientName || '').trim())
    .filter(Boolean)))
    .sort((a, b) => b.length - a.length);
  return `<ol class="recipe-steps">${steps.map((step) => `<li>${inlineRecipeIngredientLinks(step, names)}</li>`).join('')}</ol>`;
}
function recipeCostSummaryHtml(r) {
  const items = (r.items || []).filter((item) => String(item.ingredientName || '').trim());
  const costs = items.map(recipeIngredientCost);
  const knownCosts = costs.filter((cost) => cost.amount !== null);
  const missingCount = costs.length - knownCosts.length;
  const rawCost = knownCosts.reduce((sum, cost) => sum + cost.amount, 0);
  const complete = items.length > 0 && missingCount === 0;
  const menuItem = (state.data.items || []).find((item) => item.id === r.menuItemId);
  const hasSellingPrice = menuItem && Number.isFinite(Number(menuItem.sellPrice));
  const profit = complete && hasSellingPrice ? Number(menuItem.sellPrice) - rawCost : null;
  const rawCostLabel = complete ? 'Giá vốn / phần' : knownCosts.length ? 'Giá vốn tạm tính / phần' : 'Giá vốn / phần';
  const rawCostValue = complete ? money(rawCost) : knownCosts.length ? `${money(rawCost)} · tạm tính` : 'Chưa đủ dữ liệu';

  return `<section class="recipe-cost-panel" aria-label="Chi phí công thức">
    <div class="recipe-cost-grid">
      <div class="recipe-cost-stat"><span>Giá bán / phần</span><strong>${hasSellingPrice ? money(menuItem.sellPrice) : 'Chưa gắn món bán'}</strong></div>
      <div class="recipe-cost-stat"><span>${rawCostLabel}</span><strong>${rawCostValue}</strong></div>
      <div class="recipe-cost-stat recipe-cost-profit"><span>Lợi nhuận / phần</span><strong>${profit !== null ? money(profit) : 'Chưa đủ dữ liệu'}</strong></div>
    </div>
    <p class="recipe-cost-note">Tính theo giá nhập gần nhất; tự quy đổi g ↔ kg và ml ↔ l. Chưa gồm nhân công, hao hụt và chi phí khác.</p>
    ${missingCount ? `<p class="recipe-cost-warning">Thiếu giá nhập hoặc đơn vị chưa khớp cho ${num(missingCount)} nguyên liệu.</p>` : ''}
    ${!items.length ? '<p class="recipe-cost-warning">Thêm định lượng nguyên liệu để tính giá vốn.</p>' : ''}
    ${items.length && !hasSellingPrice ? '<p class="recipe-cost-warning">Gắn công thức với món bán có giá để tính lợi nhuận.</p>' : ''}
  </section>`;
}
function recipeCardsHtml() {
  const q = state.recipes.q.trim().toLowerCase();
  const list = state.recipes.list.filter((r) => !q || [r.title, r.ingredients, r.steps, r.note, ...(r.items || []).map((i) => i.ingredientName)].some((v) => String(v || '').toLowerCase().includes(q)));
  if (!list.length) {
    return `<div class="empty-state" style="grid-column:1/-1"><div class="empty-icon">${icon('book')}</div><h3>Không có công thức</h3><p>Thêm công thức pha chế mới hoặc đổi từ khoá tìm kiếm.</p><button type="button" class="btn btn-primary btn-sm" data-action="recipe-add">${icon('plus', 'icon-sm')} Thêm công thức</button></div>`;
  }
  return list.map((r) => `
    <article class="recipe-card card">
      <div class="recipe-card-head">
        <div><div class="music-kicker">Công thức</div><h3>${esc(r.title)}</h3></div>
        <div class="row-actions">
          <button type="button" class="icon-btn" data-action="recipe-edit" data-id="${r.id}" aria-label="Sửa">${icon('edit', 'icon-sm')}</button>
          <button type="button" class="icon-btn" data-action="recipe-delete" data-id="${r.id}" aria-label="Xoá">${icon('trash', 'icon-sm')}</button>
        </div>
      </div>
      ${recipeIngredientsDisclosureHtml(r)}
      ${recipeCostSummaryHtml(r)}
      <div class="recipe-section"><div class="label">Cách pha</div>${recipeStepsHtml(r)}</div>
      ${r.note ? `<div class="hint">${esc(r.note)}</div>` : ''}
    </article>`).join('');
}

async function renderRecipes(token) {
  $('#main').innerHTML = `<div class="loading">Đang tải công thức...</div>`;
  const [list, catalog] = await Promise.all([
    api('/recipes'),
    api('/ingredients/catalog'),
  ]);
  if (token !== state.renderToken) return;
  state.recipes.list = list || [];
  state.recipes.catalog = catalog || [];
  if (!state.ingredients.catalog.length) state.ingredients.catalog = catalog || [];
  const activeTab = state.recipes.activeTab === 'entry' ? 'entry' : 'list';
  const r = activeTab === 'entry' && state.recipes.editingId
    ? state.recipes.list.find((x) => x.id === Number(state.recipes.editingId))
    : null;
  $('#main').innerHTML = `
    ${pageTabsHtml('recipes', [{ id: 'list', label: 'Công thức' }, { id: 'entry', label: r ? 'Sửa công thức' : 'Thêm công thức' }], activeTab)}
    <section class="page-panel" ${activeTab === 'list' ? '' : 'hidden'}>
      <div class="module-head card">
        <div><div class="music-kicker">Sổ tay pha chế</div><h2>Công thức đồ uống</h2><p class="hint">${state.recipes.list.length} công thức — nguyên liệu và cách pha theo sổ tay.</p></div>
        <button type="button" class="btn btn-primary" data-action="recipe-add">${icon('plus')} Thêm công thức</button>
      </div>
      <div class="filter-bar card">
        <label class="field-inline grow"><span>Tìm công thức</span><input id="recipe-q" class="input" type="search" value="${esc(state.recipes.q)}" placeholder="Tìm theo tên món, nguyên liệu..."></label>
      </div>
      <div class="recipe-grid" id="recipes-grid">${recipeCardsHtml()}</div>
    </section>
    <section class="page-panel" ${activeTab === 'entry' ? '' : 'hidden'}>
      <div class="card form-card">${recipeFormHtml(r)}</div>
    </section>`;
  $('#recipe-q').addEventListener('input', (e) => {
    state.recipes.q = e.target.value;
    $('#recipes-grid').innerHTML = recipeCardsHtml();
  });
  if (activeTab === 'entry') bindRecipeForm(r);
}
function recipeFormHtml(r) {
  const items = state.data.items || [];
  const catalog = state.recipes.catalog || state.ingredients.catalog || [];
  const rowHtml = (item = {}) => `<div class="recipe-ing-row">
    <input class="input ing-row-name" list="recipe-ing-names" autocomplete="off" placeholder="Chọn hoặc nhập nguyên liệu" value="${esc(item.ingredientName || '')}">
    <input class="input ing-row-qty" type="number" min="0" step="0.01" placeholder="SL" value="${item.quantity > 0 ? item.quantity : ''}">
    <input class="input ing-row-unit" placeholder="ĐVT" value="${esc(item.unit || '')}">
    <button type="button" class="icon-btn ing-row-remove" aria-label="Xoá dòng nguyên liệu">${icon('close', 'icon-sm')}</button>
  </div>`;
  const initialRows = r?.items && r.items.length ? r.items.map((it) => rowHtml(it)).join('') : rowHtml();
  return `
    <form id="recipe-form">
      ${formHeadHtml(r ? 'Sửa công thức' : 'Thêm công thức', 'Nhập nguyên liệu, định lượng và cách pha.')}
      <div class="form-grid">
        <div class="field"><label for="rec-title">Tên món / công thức</label><input id="rec-title" class="input" value="${esc(r?.title || '')}" required></div>
        <div class="field"><label for="rec-item">Gắn với món (tuỳ chọn)</label><select id="rec-item" class="input"><option value="">Không gắn</option>${items.map((i) => `<option value="${i.id}" ${r?.menuItemId === i.id ? 'selected' : ''}>${esc(i.name)}</option>`).join('')}</select></div>
      </div>
      <div class="field">
        <div class="label">Nguyên liệu (liên kết với quản lý nguyên liệu)</div>
        <div id="recipe-ing-rows">${initialRows}</div>
        <button type="button" class="btn btn-secondary btn-sm" id="recipe-add-ing" style="margin-top:8px">${icon('plus', 'icon-sm')} Thêm nguyên liệu</button>
        <datalist id="recipe-ing-names">${catalog.map((c) => `<option value="${esc(c.name)}">${esc(c.unit || '')}</option>`).join('')}</datalist>
      </div>
      <div class="field"><label for="rec-steps">Cách pha (mỗi dòng một bước)</label><textarea id="rec-steps" class="input" rows="5">${esc(r?.steps || '')}</textarea></div>
      <div class="field"><label for="rec-note">Ghi chú</label><input id="rec-note" class="input" value="${esc(r?.note || '')}"></div>
      <div class="form-error" id="recipe-error"></div>
      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" data-action="page-tab" data-page="recipes" data-tab="list">Huỷ</button>
        <button type="submit" class="btn btn-primary">Lưu công thức</button>
      </div>
    </form>`;
}
function bindRecipeForm(r) {
  const form = $('#recipe-form');
  if (!form) return;
  const catalog = state.recipes.catalog || state.ingredients.catalog || [];
  const rowHtml = () => `<div class="recipe-ing-row">
    <input class="input ing-row-name" list="recipe-ing-names" autocomplete="off" placeholder="Chọn hoặc nhập nguyên liệu">
    <input class="input ing-row-qty" type="number" min="0" step="0.01" placeholder="SL">
    <input class="input ing-row-unit" placeholder="ĐVT">
    <button type="button" class="icon-btn ing-row-remove" aria-label="Xoá dòng nguyên liệu">${icon('close', 'icon-sm')}</button>
  </div>`;
  const rows = $('#recipe-ing-rows');
  rows.addEventListener('click', (ev) => {
    const btn = ev.target.closest('.ing-row-remove');
    if (btn) btn.closest('.recipe-ing-row')?.remove();
  });
  rows.addEventListener('change', (ev) => {
    const input = ev.target.closest('.ing-row-name');
    if (!input) return;
    const cat = catalog.find((c) => c.name.toLowerCase() === input.value.trim().toLowerCase());
    const unitInput = input.closest('.recipe-ing-row')?.querySelector('.ing-row-unit');
    if (cat && unitInput && !unitInput.value.trim()) unitInput.value = cat.unit || '';
  });
  $('#recipe-add-ing').addEventListener('click', () => {
    rows.insertAdjacentHTML('beforeend', rowHtml());
    rows.lastElementChild?.querySelector('.ing-row-name')?.focus();
  });
  form.addEventListener('submit', async (ev) => {
    ev.preventDefault();
    const lineItems = Array.from(rows.querySelectorAll('.recipe-ing-row')).map((row) => {
      const name = row.querySelector('.ing-row-name').value.trim();
      if (!name) return null;
      const unit = row.querySelector('.ing-row-unit').value.trim();
      const cat = catalog.find((c) => c.name.toLowerCase() === name.toLowerCase());
      return { ingredientId: cat?.id ?? null, ingredientName: name, quantity: Number(row.querySelector('.ing-row-qty').value) || 0, unit, note: null };
    }).filter(Boolean);
    const payload = {
      id: r?.id ?? 0,
      title: $('#rec-title').value.trim(),
      menuItemId: $('#rec-item').value ? Number($('#rec-item').value) : null,
      ingredients: r?.ingredients || '',
      steps: $('#rec-steps').value.trim(),
      note: $('#rec-note').value.trim() || null,
      items: lineItems,
    };
    try {
      if (r) await api(`/recipes/${r.id}`, { method: 'PUT', body: payload });
      else await api('/recipes', { method: 'POST', body: payload });
      state.recipes.activeTab = 'list';
      state.recipes.editingId = null;
      toast(r ? 'Đã cập nhật công thức' : 'Đã thêm công thức');
      renderRoute();
    } catch (err) { $('#recipe-error').textContent = err.message; }
  });
}
/* ---------------- Music player (browser local storage) ---------------- */
const MUSIC_DB = 'hienxanh-music';
let musicDbPromise = null;

function fmtTime(sec) {
  const s = Number(sec);
  if (!Number.isFinite(s) || s <= 0) return '0:00';
  const m = Math.floor(s / 60);
  const r = Math.floor(s % 60);
  return `${m}:${String(r).padStart(2, '0')}`;
}
function formatBytes(bytes) {
  const b = Number(bytes) || 0;
  if (b < 1024 * 1024) return `${Math.max(1, Math.round(b / 1024))} KB`;
  return `${(b / (1024 * 1024)).toFixed(1)} MB`;
}
function newId() {
  return (typeof crypto !== 'undefined' && crypto.randomUUID) ? crypto.randomUUID() : `${Date.now()}-${Math.random().toString(36).slice(2, 10)}`;
}
function parseTrackName(filename) {
  const base = String(filename || 'Không tên').replace(/\.[^.]+$/, '');
  const parts = base.split(/\s+-\s+/);
  if (parts.length >= 2) return { artist: parts[0].trim() || 'Chưa rõ', title: parts.slice(1).join(' - ').trim() || base };
  return { artist: 'Tệp cục bộ', title: base.trim() || 'Không tên' };
}
function repeatLabel() {
  return music.repeat === 'all' ? 'Lặp tất cả' : music.repeat === 'one' ? 'Lặp một bài' : 'Không lặp';
}
function currentTrack() {
  return music.tracks.find((t) => t.id === music.currentId) || null;
}

function openMusicDb() {
  if (!musicDbPromise) {
    musicDbPromise = new Promise((resolve, reject) => {
      const req = indexedDB.open(MUSIC_DB, 1);
      req.onupgradeneeded = () => {
        const db = req.result;
        if (!db.objectStoreNames.contains('meta')) db.createObjectStore('meta', { keyPath: 'id' });
        if (!db.objectStoreNames.contains('blobs')) db.createObjectStore('blobs');
      };
      req.onsuccess = () => resolve(req.result);
      req.onerror = () => reject(req.error);
    });
  }
  return musicDbPromise;
}
function idbReq(req) {
  return new Promise((resolve, reject) => { req.onsuccess = () => resolve(req.result); req.onerror = () => reject(req.error); });
}
function txDone(tx) {
  return new Promise((resolve, reject) => {
    tx.oncomplete = () => resolve();
    tx.onerror = () => reject(tx.error);
    tx.onabort = () => reject(tx.error);
  });
}
async function getAllTracksDb() {
  const db = await openMusicDb();
  const tx = db.transaction('meta', 'readonly');
  const rows = await idbReq(tx.objectStore('meta').getAll());
  return rows.sort((a, b) => (a.addedAt || 0) - (b.addedAt || 0));
}
async function putTrackDb(track, blob) {
  const db = await openMusicDb();
  const tx = db.transaction(['meta', 'blobs'], 'readwrite');
  tx.objectStore('meta').put(track);
  tx.objectStore('blobs').put(blob, track.id);
  await txDone(tx);
}
async function getTrackBlob(id) {
  const db = await openMusicDb();
  const tx = db.transaction('blobs', 'readonly');
  return idbReq(tx.objectStore('blobs').get(id));
}
async function deleteTrackDb(id) {
  const db = await openMusicDb();
  const tx = db.transaction(['meta', 'blobs'], 'readwrite');
  tx.objectStore('meta').delete(id);
  tx.objectStore('blobs').delete(id);
  await txDone(tx);
}
async function clearTracksDb() {
  const db = await openMusicDb();
  const tx = db.transaction(['meta', 'blobs'], 'readwrite');
  tx.objectStore('meta').clear();
  tx.objectStore('blobs').clear();
  await txDone(tx);
}

function savePlayerState() {
  try {
    localStorage.setItem('hx-player-state', JSON.stringify({
      volume: music.volume,
      shuffle: music.shuffle,
      repeat: music.repeat,
      currentId: music.currentId,
      time: Number.isFinite(music.audio.currentTime) ? music.audio.currentTime : 0,
    }));
  } catch { /* storage unavailable */ }
}
function schedulePlayerStateSave() {
  if (music.saveTimer) return;
  music.saveTimer = setTimeout(() => { music.saveTimer = null; savePlayerState(); }, 5000);
}

function getAudioDuration(file) {
  return new Promise((resolve) => {
    const url = URL.createObjectURL(file);
    const probe = new Audio();
    let settled = false;
    const finish = (value) => {
      if (settled) return;
      settled = true;
      URL.revokeObjectURL(url);
      resolve(value);
    };
    probe.preload = 'metadata';
    probe.onloadedmetadata = () => finish(Number.isFinite(probe.duration) ? probe.duration : 0);
    probe.onerror = () => finish(0);
    setTimeout(() => finish(0), 5000);
    probe.src = url;
  });
}

function updateMediaSession() {
  if (!('mediaSession' in navigator)) return;
  const track = currentTrack();
  try {
    navigator.mediaSession.metadata = track ? new MediaMetadata({
      title: track.title,
      artist: track.artist,
      album: 'Hiên Xanh Coffee',
      artwork: [
        { src: '/icons/icon-192.png', sizes: '192x192', type: 'image/png' },
        { src: '/icons/icon-512.png', sizes: '512x512', type: 'image/png' },
      ],
    }) : null;
  } catch { /* ignore */ }
}

async function selectTrack(id, autoplay = false, startAt = 0) {
  const track = music.tracks.find((t) => t.id === id);
  if (!track) return;
  if (music.currentId === id && music.audio.src) {
    if (autoplay) playCurrent();
    return;
  }
  const seq = ++music.loadSeq;
  try {
    const blob = await getTrackBlob(id);
    if (seq !== music.loadSeq) return;
    if (!blob) { toast('Không tìm thấy tệp nhạc đã lưu', 'error'); return; }
    music.audio.pause();
    if (music.objectUrl) { URL.revokeObjectURL(music.objectUrl); music.objectUrl = null; }
    music.currentId = id;
    music.savedTime = startAt || 0;
    music.objectUrl = URL.createObjectURL(blob);
    music.audio.src = music.objectUrl;
    music.audio.load();
    music.audio.volume = music.volume;
    const applyStart = () => {
      if (startAt > 0) {
        try {
          const max = Number.isFinite(music.audio.duration) ? music.audio.duration : startAt;
          music.audio.currentTime = Math.min(startAt, Math.max(0, max - 0.25));
        } catch { /* ignore */ }
      }
    };
    if (music.audio.readyState >= 1) applyStart();
    else music.audio.addEventListener('loadedmetadata', applyStart, { once: true });
    renderDock();
    refreshMusicDom();
    updatePlayerUI();
    updateMediaSession();
    savePlayerState();
    if (autoplay) playCurrent();
  } catch (err) {
    console.warn('selectTrack', err);
    toast('Không mở được bài hát', 'error');
  }
}

function playCurrent() {
  if (!music.currentId) {
    if (music.tracks.length) { selectTrack(music.tracks[0].id, true); return; }
    navigate('music');
    return;
  }
  if (!music.audio.src) { selectTrack(music.currentId, true); return; }
  const p = music.audio.play();
  if (p && p.catch) {
    p.catch(() => toast('Không thể phát nhạc. Hãy bấm phát lại.', 'warn'));
  }
}

function togglePlay() {
  if (!music.currentId) {
    if (music.tracks.length) selectTrack(music.tracks[0].id, true);
    else navigate('music');
    return;
  }
  if (music.audio.paused) playCurrent();
  else music.audio.pause();
}

function stopPlayback(clearCurrent = false) {
  music.loadSeq++;
  music.audio.pause();
  if (clearCurrent) music.currentId = null;
  music.audio.removeAttribute('src');
  try { music.audio.load(); } catch { /* ignore */ }
  if (music.objectUrl) { URL.revokeObjectURL(music.objectUrl); music.objectUrl = null; }
  music.savedTime = 0;
  updateMediaSession();
  savePlayerState();
  renderDock();
  refreshMusicDom();
  updatePlayerUI();
}

function nextTrack(auto = false) {
  const tracks = music.tracks;
  if (!tracks.length) return;
  if (auto && music.repeat === 'one') {
    music.audio.currentTime = 0;
    playCurrent();
    return;
  }
  const idx = tracks.findIndex((t) => t.id === music.currentId);
  if (auto && music.repeat === 'off' && !music.shuffle && idx >= tracks.length - 1) {
    music.audio.pause();
    music.audio.currentTime = 0;
    savePlayerState();
    updatePlayerUI();
    return;
  }
  let nextIdx;
  if (music.shuffle && tracks.length > 1) {
    do { nextIdx = Math.floor(Math.random() * tracks.length); } while (nextIdx === idx);
  } else {
    nextIdx = (idx + 1) % tracks.length;
  }
  selectTrack(tracks[nextIdx].id, true);
}

function prevTrack() {
  if (!music.tracks.length) return;
  if (music.currentId && music.audio.currentTime > 3) {
    music.audio.currentTime = 0;
    updatePlayerUI();
    return;
  }
  const idx = music.tracks.findIndex((t) => t.id === music.currentId);
  const prevIdx = (idx - 1 + music.tracks.length) % music.tracks.length;
  selectTrack(music.tracks[prevIdx].id, true);
}

function toggleShuffle() {
  music.shuffle = !music.shuffle;
  savePlayerState();
  updatePlayerUI();
  toast(music.shuffle ? 'Phát ngẫu nhiên: bật' : 'Phát ngẫu nhiên: tắt');
}
function cycleRepeat() {
  music.repeat = music.repeat === 'all' ? 'one' : music.repeat === 'one' ? 'off' : 'all';
  savePlayerState();
  updatePlayerUI();
  toast(repeatLabel());
}

async function addMusicFiles(fileList, quiet = false) {
  const files = Array.from(fileList || []).filter((f) => f && (String(f.type).startsWith('audio/') || /\.(mp3|wav|ogg|m4a|aac|flac|opus|webm)$/i.test(f.name)));
  if (!files.length) { if (!quiet) toast('Không có tệp âm thanh hợp lệ', 'warn'); return false; }
  let added = 0;
  let firstId = null;
  for (const file of files) {
    try {
      const duration = await getAudioDuration(file);
      const parsed = parseTrackName(file.name);
      const track = {
        id: newId(),
        title: parsed.title,
        artist: parsed.artist,
        name: file.name,
        size: file.size,
        type: file.type || 'audio/mpeg',
        duration: Number.isFinite(duration) ? duration : 0,
        addedAt: Date.now() + added,
      };
      await putTrackDb(track, file);
      music.tracks.push(track);
      added++;
      if (!firstId) firstId = track.id;
    } catch (err) {
      console.warn('addMusicFiles', err);
    }
  }
  if (!added) { if (!quiet) toast('Không thể lưu tệp nhạc', 'error'); return false; }
  if (!quiet) toast(`Đã thêm ${added} bài hát`);
  if (!music.currentId && firstId) await selectTrack(firstId, false);
  else { renderDock(); refreshMusicDom(); updatePlayerUI(); }
  return true;
}
async function convertYoutubeLinks() {
  const input = $('#music-yt-urls');
  const btn = $('#music-yt-convert');
  const status = $('#music-yt-status');
  const errEl = $('#music-yt-error');
  if (!input || !btn) return;
  const urls = input.value.split(/\r?\n/).map((s) => s.trim()).filter(Boolean);
  if (!urls.length) { errEl.textContent = 'Vui lòng dán ít nhất một link YouTube.'; return; }
  errEl.textContent = '';
  const errors = [];
  let added = 0;
  const oldLabel = btn.innerHTML;
  btn.disabled = true;
  btn.textContent = 'Đang chuyển...';
  for (let i = 0; i < urls.length; i++) {
    if (status) status.textContent = `Đang chuyển ${i + 1}/${urls.length}...`;
    try {
      const res = await fetch('/api/music/youtube', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ url: urls[i] }),
      });
      if (!res.ok) {
        let msg = 'Không chuyển được link.';
        try { const j = await res.json(); if (j?.error) msg = j.error; } catch { /* ignore */ }
        errors.push(`${urls[i]}: ${msg}`);
        continue;
      }
      const blob = await res.blob();
      const encoded = res.headers.get('X-Track-Name');
      let name = encoded ? decodeURIComponent(encoded) : `youtube-${i + 1}.mp3`;
      if (!/\.mp3$/i.test(name)) name += '.mp3';
      const file = new File([blob], name, { type: 'audio/mpeg' });
      if (await addMusicFiles([file], true)) added++;
      if (status) status.textContent = `Đã chuyển ${i + 1}/${urls.length}`;
    } catch (err) {
      errors.push(`${urls[i]}: ${err.message || 'Lỗi mạng'}`);
    }
  }
  btn.disabled = false;
  btn.innerHTML = oldLabel;
  if (status) status.textContent = added ? `Đã thêm ${added}/${urls.length} bài từ YouTube` : '';
  if (errors.length) errEl.textContent = errors.join(' | ');
  if (added) {
    input.value = errors.length ? urls.filter((u) => errors.some((e) => e.startsWith(u + ':'))).join('\n') : '';
    toast(`Đã thêm ${added} bài từ YouTube`);
  }
}

async function deleteMusicTrack(id) {
  if (!confirm('Xoá bài hát này khỏi bộ nhớ cục bộ?')) return;
  if (id === music.currentId) stopPlayback(true);
  try { await deleteTrackDb(id); } catch (err) { console.warn(err); }
  music.tracks = music.tracks.filter((t) => t.id !== id);
  renderDock();
  refreshMusicDom();
  updatePlayerUI();
  savePlayerState();
  toast('Đã xoá bài hát');
}

async function clearMusic() {
  if (!music.tracks.length) return;
  if (!confirm('Xoá toàn bộ danh sách nhạc đã lưu?')) return;
  stopPlayback(true);
  try { await clearTracksDb(); } catch (err) { console.warn(err); }
  music.tracks = [];
  renderDock();
  refreshMusicDom();
  updatePlayerUI();
  savePlayerState();
  toast('Đã xoá toàn bộ nhạc');
}

function musicListHtml() {
  if (!music.tracks.length) {
    return `<div class="music-empty">
      <div class="music-drop-icon">${icon('music')}</div>
      <strong>Chưa có bài hát nào</strong>
      <p class="hint">Kéo thả tệp âm thanh vào đây hoặc bấm “Thêm nhạc”. Hỗ trợ MP3, WAV, OGG, M4A...</p>
      <button type="button" class="btn btn-primary btn-sm" data-action="music-add">${icon('plus', 'icon-sm')} Chọn tệp nhạc</button>
    </div>`;
  }
  return `<div class="music-list">${music.tracks.map((t) => {
    const active = t.id === music.currentId;
    const playing = active && !music.audio.paused;
    return `<div class="music-track ${active ? 'active' : ''}" data-track-id="${esc(t.id)}">
      <button type="button" class="music-track-play" data-action="player-track" data-id="${esc(t.id)}" aria-label="Phát ${esc(t.title)}">${icon(playing ? 'pause' : 'play', 'icon-sm')}</button>
      <div style="min-width:0">
        <div class="music-track-title">${esc(t.title)}</div>
        <div class="music-track-sub">${esc(t.artist)} • ${formatBytes(t.size)}</div>
      </div>
      <span class="music-track-dur">${fmtTime(t.duration)}</span>
      <button type="button" class="icon-btn" data-action="music-delete" data-id="${esc(t.id)}" aria-label="Xoá bài hát">${icon('trash', 'icon-sm')}</button>
    </div>`;
  }).join('')}</div>`;
}

function nowPlayingHtml() {
  const loaded = currentTrack();
  const track = loaded || music.tracks[0] || null;
  if (!track) {
    return `<div class="card music-now" style="grid-template-columns:1fr">
      <div class="music-now-info">
        <div class="music-now-title">Chưa chọn bài hát</div>
        <div class="music-now-artist">Thêm nhạc hoặc chọn một bài trong danh sách phát bên dưới.</div>
      </div>
    </div>`;
  }
  const cur = loaded ? (Number.isFinite(music.audio.currentTime) ? music.audio.currentTime : 0) : 0;
  const dur = loaded && Number.isFinite(music.audio.duration) && music.audio.duration > 0 ? music.audio.duration : (track.duration || 0);
  const playing = loaded && !music.audio.paused;
  return `<div class="card music-now">
    <div class="music-art">${icon('music')}</div>
    <div class="music-now-info">
      <div class="music-now-title" id="music-now-title">${esc(track.title)}</div>
      <div class="music-now-artist">${esc(track.artist)}${loaded ? '' : ' • Bấm phát để bắt đầu'}</div>
      <div class="music-seek-row">
        <span data-current-time>${fmtTime(cur)}</span>
        <input class="music-range" type="range" min="0" max="${Math.max(1, dur)}" step="0.1" value="${cur}" data-player-seek aria-label="Tiến độ bài hát">
        <span data-total-time>${fmtTime(dur)}</span>
      </div>
      <div class="music-controls">
        <button type="button" class="icon-btn ${music.shuffle ? 'active' : ''}" data-action="player-shuffle" aria-label="Phát ngẫu nhiên" title="Phát ngẫu nhiên">${icon('shuffle', 'icon-sm')}</button>
        <button type="button" class="icon-btn" data-action="player-prev" aria-label="Bài trước">${icon('prev')}</button>
        <button type="button" class="music-play-large" data-action="player-toggle" data-playpause aria-label="Phát hoặc tạm dừng">${icon(playing ? 'pause' : 'play')}</button>
        <button type="button" class="icon-btn" data-action="player-next" aria-label="Bài tiếp theo">${icon('next')}</button>
        <button type="button" class="icon-btn ${music.repeat !== 'off' ? 'active' : ''}" data-action="player-repeat" aria-label="${repeatLabel()}" title="${repeatLabel()}">${icon('repeat', 'icon-sm')}</button>
        <div class="music-volume">${icon('volume', 'icon-sm')}<input class="music-range" type="range" min="0" max="1" step="0.01" value="${music.volume}" data-player-volume aria-label="Âm lượng"></div>
      </div>
    </div>
  </div>`;
}

function renderMusic() {
  $('#main').innerHTML = `
    <div class="music-hero card">
      <div>
        <div class="music-kicker">Nhạc nền</div>
        <h2>Trình phát nhạc</h2>
        <p class="hint">Thêm tệp MP3/WAV từ thiết bị hoặc chuyển link YouTube sang MP3. Nhạc được lưu cục bộ trong trình duyệt (IndexedDB).</p>
      </div>
      <div class="row-actions">
        <button type="button" class="btn btn-primary" data-action="music-add">${icon('plus')} Thêm nhạc</button>
        <input type="file" id="music-file-input" class="hidden" accept="audio/*" multiple>
      </div>
    </div>
    <div class="card music-yt">
      <div class="section-title"><h2>Chuyển YouTube sang MP3</h2></div>
      <p class="hint">Dán một hoặc nhiều link YouTube (mỗi dòng một link). Máy chủ dùng yt-dlp + ffmpeg để chuyển thành MP3 rồi thêm vào danh sách phát.</p>
      <textarea id="music-yt-urls" class="input music-yt-urls" rows="3" spellcheck="false" placeholder="https://www.youtube.com/watch?v=..." aria-label="Link YouTube"></textarea>
      <div class="row-actions" style="margin-top:10px;align-items:center">
        <button type="button" class="btn btn-primary" id="music-yt-convert">${icon('install')} Chuyển sang MP3</button>
        <span class="hint" id="music-yt-status"></span>
      </div>
      <div class="form-error" id="music-yt-error"></div>
    </div>
    <div id="music-now"></div>
    <div class="card">
      <div class="section-title">
        <h2>Danh sách phát (<span id="music-count">${music.tracks.length}</span>)</h2>
        <button type="button" class="btn btn-ghost btn-sm ${music.tracks.length ? '' : 'hidden'}" data-action="music-clear" id="music-clear-btn">${icon('trash', 'icon-sm')} Xoá tất cả</button>
      </div>
      <div id="music-list-wrap"></div>
    </div>`;
  refreshMusicDom();
  const ytBtn = $('#music-yt-convert');
  if (ytBtn) ytBtn.addEventListener('click', convertYoutubeLinks);
  const input = $('#music-file-input');
  if (input) {
    input.addEventListener('change', async (e) => {
      const files = Array.from(e.target.files || []);
      e.target.value = '';
      await addMusicFiles(files);
    });
  }
  const wrap = $('#music-list-wrap');
  if (wrap) {
    wrap.addEventListener('dragover', (e) => {
      if (e.dataTransfer && Array.from(e.dataTransfer.types || []).includes('Files')) {
        e.preventDefault();
        wrap.querySelector('.music-empty')?.classList.add('dragover');
      }
    });
    wrap.addEventListener('dragleave', () => wrap.querySelector('.music-empty')?.classList.remove('dragover'));
    wrap.addEventListener('drop', async (e) => {
      e.preventDefault();
      wrap.querySelector('.music-empty')?.classList.remove('dragover');
      await addMusicFiles(e.dataTransfer?.files);
    });
  }
}

function refreshMusicDom() {
  if (state.route !== 'music') return;
  const now = $('#music-now');
  if (now) now.innerHTML = nowPlayingHtml();
  const list = $('#music-list-wrap');
  if (list) list.innerHTML = musicListHtml();
  const count = $('#music-count');
  if (count) count.textContent = String(music.tracks.length);
  const clearBtn = $('#music-clear-btn');
  if (clearBtn) clearBtn.classList.toggle('hidden', music.tracks.length === 0);
  updatePlayerUI();
}

function renderDock() {
  const dock = $('#music-dock');
  if (!dock) return;
  const track = currentTrack();
  if (!track) {
    dock.classList.add('hidden');
    dock.innerHTML = '';
    document.body.classList.remove('has-player');
    return;
  }
  dock.classList.remove('hidden');
  document.body.classList.add('has-player');
  const playing = !music.audio.paused;
  dock.innerHTML = `<div class="music-dock-inner">
    <button type="button" class="music-dock-info" data-action="navigate" data-route="music" aria-label="Mở trình phát nhạc">
      <span class="music-dock-art">${icon('music')}</span>
      <span class="music-dock-meta"><strong>${esc(track.title)}</strong><span>${esc(track.artist)}</span></span>
    </button>
    <div class="music-dock-controls">
      <button type="button" class="icon-btn" data-action="player-prev" aria-label="Bài trước">${icon('prev', 'icon-sm')}</button>
      <button type="button" class="music-play-btn" data-action="player-toggle" data-playpause aria-label="Phát hoặc tạm dừng">${icon(playing ? 'pause' : 'play', 'icon-sm')}</button>
      <button type="button" class="icon-btn" data-action="player-next" aria-label="Bài tiếp theo">${icon('next', 'icon-sm')}</button>
      <button type="button" class="icon-btn" data-action="player-close" aria-label="Tắt trình phát">${icon('close', 'icon-sm')}</button>
    </div>
    <div class="music-dock-progress"><span data-progress-fill></span></div>
  </div>`;
  updatePlayerUI();
}

function updatePlayerUI() {
  const loaded = currentTrack();
  const playing = !!loaded && !music.audio.paused;
  $$('[data-playpause]').forEach((el) => {
    el.innerHTML = icon(playing ? 'pause' : 'play', el.classList.contains('music-play-btn') ? 'icon-sm' : '');
  });
  const cur = Number.isFinite(music.audio.currentTime) ? music.audio.currentTime : 0;
  const dur = Number.isFinite(music.audio.duration) && music.audio.duration > 0 ? music.audio.duration : (loaded?.duration || 0);
  const pct = dur > 0 ? Math.min(100, (cur / dur) * 100) : 0;
  $$('[data-progress-fill]').forEach((el) => { el.style.width = `${pct}%`; });
  $$('[data-current-time]').forEach((el) => { el.textContent = fmtTime(cur); });
  $$('[data-total-time]').forEach((el) => { el.textContent = fmtTime(dur); });
  $$('[data-player-seek]').forEach((el) => {
    if (document.activeElement !== el) {
      el.max = String(Math.max(1, dur));
      el.value = String(cur);
    }
  });
  $$('[data-player-volume]').forEach((el) => {
    if (document.activeElement !== el) el.value = String(music.volume);
  });
  $$('[data-action="player-shuffle"]').forEach((el) => el.classList.toggle('active', music.shuffle));
  $$('[data-action="player-repeat"]').forEach((el) => {
    el.classList.toggle('active', music.repeat !== 'off');
    el.title = repeatLabel();
    el.setAttribute('aria-label', repeatLabel());
  });
  $$('.music-track').forEach((el) => {
    const active = el.dataset.trackId === music.currentId;
    el.classList.toggle('active', active);
    const btn = el.querySelector('.music-track-play');
    if (btn) btn.innerHTML = icon(active && playing ? 'pause' : 'play', 'icon-sm');
  });
}

function setupAudioEvents() {
  const a = music.audio;
  a.preload = 'metadata';
  a.addEventListener('play', () => { updatePlayerUI(); updateMediaSession(); });
  a.addEventListener('pause', () => { updatePlayerUI(); savePlayerState(); });
  a.addEventListener('timeupdate', () => { updatePlayerUI(); schedulePlayerStateSave(); });
  a.addEventListener('loadedmetadata', () => updatePlayerUI());
  a.addEventListener('durationchange', () => updatePlayerUI());
  a.addEventListener('ended', () => nextTrack(true));
  a.addEventListener('volumechange', () => updatePlayerUI());
  a.addEventListener('error', () => { if (music.currentId) toast('Không phát được bài này', 'error'); });
  window.addEventListener('beforeunload', savePlayerState);
  if ('mediaSession' in navigator) {
    try {
      navigator.mediaSession.setActionHandler('play', () => playCurrent());
      navigator.mediaSession.setActionHandler('pause', () => music.audio.pause());
      navigator.mediaSession.setActionHandler('previoustrack', () => prevTrack());
      navigator.mediaSession.setActionHandler('nexttrack', () => nextTrack(false));
    } catch { /* ignore */ }
  }
}

async function initMusic() {
  setupAudioEvents();
  try {
    const saved = JSON.parse(localStorage.getItem('hx-player-state') || '{}');
    if (typeof saved.volume === 'number') music.volume = Math.min(1, Math.max(0, saved.volume));
    music.shuffle = Boolean(saved.shuffle);
    music.repeat = ['all', 'one', 'off'].includes(saved.repeat) ? saved.repeat : 'all';
    music.savedTime = Number(saved.time) || 0;
    music.currentId = saved.currentId || null;
  } catch { /* ignore corrupt state */ }
  music.audio.volume = music.volume;
  try {
    music.tracks = await getAllTracksDb();
  } catch (err) {
    console.warn('music db unavailable', err);
    music.tracks = [];
  }
  if (music.currentId && !music.tracks.some((t) => t.id === music.currentId)) {
    music.currentId = null;
    music.savedTime = 0;
  }
  if (music.currentId) await selectTrack(music.currentId, false, music.savedTime);
  else { renderDock(); updatePlayerUI(); }
}

/* ---------------- Actions ---------------- */
async function handleAction(action, el, event) {
  switch (action) {
    case 'navigate': navigate(el.dataset.route); break;
    case 'refresh-route': renderRoute(); break;
    case 'page-tab': {
      const page = el.dataset.page;
      const tab = el.dataset.tab === 'entry' ? 'entry' : 'list';
      if (page === 'menu') {
        state.menu.activeTab = tab;
        state.menu.editingId = null;
      } else if (page === 'customers') {
        state.customers.activeTab = tab;
        state.customers.editingPhone = null;
      } else if (page === 'finance') {
        state.finance.activeTab = tab;
        state.finance.editingId = null;
      } else if (page === 'saleslog') {
        state.saleslog.activeTab = tab;
        state.saleslog.editingId = null;
      } else if (page === 'recipes') {
        state.recipes.activeTab = tab;
        state.recipes.editingId = null;
      } else if (page === 'shift') {
        state.shift.activeTab = tab;
      }
      renderRoute();
      break;
    }
    case 'menu-form': {
      state.menu.activeTab = 'entry';
      state.menu.formType = ['product', 'category', 'discount'].includes(el.dataset.form) ? el.dataset.form : 'product';
      state.menu.editingId = null;
      renderRoute();
      break;
    }
    case 'shift-form':
      state.shift.activeTab = 'entry';
      renderRoute();
      break;
    case 'open-drawer': openDrawer(); break;
    case 'close-drawer': closeDrawer(); break;
    case 'toggle-theme': applyTheme(state.theme === 'dark' ? 'light' : 'dark'); break;
    case 'set-theme': applyTheme(el.dataset.themeChoice); break;
    case 'install-app': {
      if (!state.deferredPrompt) { toast('Dùng menu trình duyệt để cài ứng dụng', 'warn'); break; }
      state.deferredPrompt.prompt();
      try { await state.deferredPrompt.userChoice; } catch { /* ignore */ }
      state.deferredPrompt = null;
      updateInstallButtons();
      break;
    }
    case 'reload-data': await refreshBootstrap(); toast('Đã tải lại dữ liệu'); renderRoute(); break;

    // POS
    case 'set-category':
      state.pos.categoryId = el.dataset.id === 'all' ? 'all' : Number(el.dataset.id);
      refreshPosProducts();
      break;
    case 'product-add': openCustomize(el.dataset.id); break;
    case 'toggle-cart': {
      state.pos.cartOpen = !state.pos.cartOpen;
      $('#cart-panel')?.classList.toggle('open', state.pos.cartOpen);
      $('#cart-backdrop').classList.toggle('show', state.pos.cartOpen);
      break;
    }
    case 'close-cart':
      state.pos.cartOpen = false;
      $('#cart-panel')?.classList.remove('open');
      $('#cart-backdrop').classList.remove('show');
      break;
    case 'cart-inc': {
      const line = state.pos.cart.find((l) => l.uid === el.dataset.uid);
      if (line) { line.qty += 1; refreshCart(); }
      break;
    }
    case 'cart-dec': {
      const line = state.pos.cart.find((l) => l.uid === el.dataset.uid);
      if (line) { line.qty = Math.max(1, line.qty - 1); refreshCart(); }
      break;
    }
    case 'cart-remove':
      state.pos.cart = state.pos.cart.filter((l) => l.uid !== el.dataset.uid);
      refreshCart();
      break;
    case 'clear-cart':
      state.pos.cart = [];
      state.pos.appliedDiscount = null;
      state.pos.couponCode = '';
      state.pos.redeemPoints = 0;
      refreshCart();
      break;
    case 'lookup-customer': await lookupCustomer(); break;
    case 'clear-customer':
      state.pos.customer = null;
      state.pos.customerPhone = '';
      state.pos.redeemPoints = 0;
      refreshCart();
      break;
    case 'apply-coupon': applyCoupon(); break;
    case 'use-discount': {
      const d = (state.data.discounts || []).find((x) => x.isActive && x.name === el.dataset.name);
      if (d) { state.pos.appliedDiscount = d; state.pos.couponCode = d.name; refreshCart(); toast(`Đã áp dụng ${d.name}`); }
      break;
    }
    case 'clear-coupon':
      state.pos.appliedDiscount = null;
      state.pos.couponCode = '';
      refreshCart();
      break;
    case 'open-checkout': openCheckout(); break;
    case 'set-payment': {
      state.checkout.method = el.dataset.method;
      $$('#payment-methods .payment-method').forEach((b) => b.classList.toggle('active', b.dataset.method === el.dataset.method));
      const amountInput = $('#checkout-amount');
      if (amountInput && el.dataset.method !== 'Cash') {
        const t = computeTotals();
        amountInput.value = t.grand;
        state.checkout.amount = t.grand;
        $('#change-amount').textContent = money(0);
      }
      break;
    }
    case 'quick-amount': {
      const amount = Number(el.dataset.amount) || 0;
      const amountInput = $('#checkout-amount');
      if (amountInput) {
        amountInput.value = amount;
        state.checkout.amount = amount;
        const t = computeTotals();
        $('#change-amount').textContent = money(Math.max(0, amount - t.grand));
      }
      break;
    }
    case 'close-modal': closeModal(); break;
    case 'print-current-receipt': if (state.lastReceiptText) printText(state.lastReceiptText); break;
    case 'print-order-receipt': await printOrderReceipt(el.dataset.id); break;

    // Tables
    case 'add-table': openTableModal(); break;
    case 'seed-tables': await seedTables(); break;
    case 'open-table': {
      state.pos.serviceType = 'Dine-in';
      state.pos.tableId = Number(el.dataset.id);
      navigate('pos');
      break;
    }
    case 'delete-table': {
      if (!confirm('Xoá bàn này?')) break;
      await api(`/tables/${el.dataset.id}`, { method: 'DELETE' });
      toast('Đã xoá bàn');
      await refreshBootstrap();
      renderRoute();
      break;
    }

    // Orders
    case 'view-order': await openOrderDetail(el.dataset.id); break;
    case 'set-kitchen': {
      const id = el.dataset.id;
      await api(`/orders/${id}/kitchen-status`, { method: 'PATCH', body: { status: el.dataset.status } });
      toast('Đã cập nhật trạng thái bếp');
      await openOrderDetail(id);
      if (state.route === 'orders') renderRoute();
      break;
    }

    // Menu
    case 'add-product':
      state.menu.activeTab = 'entry';
      state.menu.formType = 'product';
      state.menu.editingId = null;
      renderRoute();
      break;
    case 'edit-product':
      state.menu.activeTab = 'entry';
      state.menu.formType = 'product';
      state.menu.editingId = Number(el.dataset.id);
      renderRoute();
      break;
    case 'delete-product': {
      if (!confirm('Xoá sản phẩm này?')) break;
      await api(`/menu-items/${el.dataset.id}`, { method: 'DELETE' });
      toast('Đã xoá sản phẩm');
      await refreshBootstrap();
      renderRoute();
      break;
    }
    case 'add-category':
      state.menu.activeTab = 'entry';
      state.menu.formType = 'category';
      state.menu.editingId = null;
      renderRoute();
      break;
    case 'edit-category':
      state.menu.activeTab = 'entry';
      state.menu.formType = 'category';
      state.menu.editingId = Number(el.dataset.id);
      renderRoute();
      break;
    case 'delete-category': {
      if (!confirm('Xoá danh mục này?')) break;
      await api(`/categories/${el.dataset.id}`, { method: 'DELETE' });
      toast('Đã xoá danh mục');
      await refreshBootstrap();
      renderRoute();
      break;
    }
    case 'add-discount':
      state.menu.activeTab = 'entry';
      state.menu.formType = 'discount';
      state.menu.editingId = null;
      renderRoute();
      break;
    case 'edit-discount':
      state.menu.activeTab = 'entry';
      state.menu.formType = 'discount';
      state.menu.editingId = Number(el.dataset.id);
      renderRoute();
      break;
    case 'delete-discount': {
      if (!confirm('Xoá chương trình giảm giá này?')) break;
      await api(`/discounts/${el.dataset.id}`, { method: 'DELETE' });
      toast('Đã xoá giảm giá');
      await refreshBootstrap();
      renderRoute();
      break;
    }
    // Reports
    case 'report-range':
      state.reports.range = el.dataset.range;
      renderRoute();
      break;

    // Music
    case 'music-add': $('#music-file-input')?.click(); break;
    case 'music-clear': await clearMusic(); break;
    case 'music-delete': await deleteMusicTrack(el.dataset.id); break;
    case 'player-track': {
      const id = el.dataset.id;
      if (id === music.currentId) togglePlay();
      else await selectTrack(id, true);
      break;
    }
    case 'player-toggle': togglePlay(); break;
    case 'player-prev': prevTrack(); break;
    case 'player-next': nextTrack(false); break;
    case 'player-shuffle': toggleShuffle(); break;
    case 'player-repeat': cycleRepeat(); break;
    case 'player-close': stopPlayback(true); break;

    // Finance
    case 'finance-add':
      state.finance.activeTab = 'entry';
      state.finance.editingId = null;
      renderRoute();
      break;
    case 'finance-edit':
      state.finance.activeTab = 'entry';
      state.finance.editingId = Number(el.dataset.id);
      renderRoute();
      break;
    case 'finance-reset':
      state.finance.from = '';
      state.finance.to = '';
      renderRoute();
      break;
    case 'finance-delete': {
      if (!confirm('Xoá khoản thu/chi này?')) break;
      await api(`/finance/${el.dataset.id}`, { method: 'DELETE' });
      toast('Đã xoá khoản thu/chi');
      renderRoute();
      break;
    }

    // Ingredients
    case 'ingredient-add': openIngredientModal(); break;
    case 'ingredient-edit': openIngredientModal(el.dataset.id); break;
    case 'ingredient-reset':
      state.ingredients.q = '';
      state.ingredients.from = '';
      state.ingredients.to = '';
      renderRoute();
      break;
    case 'ingredient-delete': {
      if (!confirm('Xoá dòng nguyên liệu này?')) break;
      await api(`/ingredients/${el.dataset.id}`, { method: 'DELETE' });
      toast('Đã xoá nguyên liệu');
      renderRoute();
      break;
    }

    // Daily sales log
    case 'sale-add':
      state.saleslog.activeTab = 'entry';
      state.saleslog.editingId = null;
      renderRoute();
      break;
    case 'sale-edit':
      state.saleslog.activeTab = 'entry';
      state.saleslog.editingId = Number(el.dataset.id);
      renderRoute();
      break;
    case 'saleslog-reset':
      state.saleslog.from = '';
      state.saleslog.to = '';
      renderRoute();
      break;
    case 'sale-delete': {
      if (!confirm('Xoá dòng số liệu bán này?')) break;
      await api(`/sales-log/${el.dataset.id}`, { method: 'DELETE' });
      toast('Đã xoá số liệu bán');
      renderRoute();
      break;
    }

    // Recipes
    case 'recipe-add':
      state.recipes.activeTab = 'entry';
      state.recipes.editingId = null;
      renderRoute();
      break;
    case 'recipe-edit':
      state.recipes.activeTab = 'entry';
      state.recipes.editingId = Number(el.dataset.id);
      renderRoute();
      break;
    case 'goto-recipe':
      state.recipes.q = el.dataset.title || '';
      state.recipes.activeTab = 'list';
      navigate('recipes');
      break;
    case 'goto-ingredient':
      state.ingredients.activeTab = 'monitor';
      state.ingredients.monitorQ = el.dataset.name || '';
      state.ingredients.q = '';
      state.ingredients.from = '';
      state.ingredients.to = '';
      navigate('inventory');
      break;
    case 'goto-recipes':
      navigate('recipes');
      break;
    case 'recipe-delete': {
      if (!confirm('Xoá công thức này?')) break;
      await api(`/recipes/${el.dataset.id}`, { method: 'DELETE' });
      toast('Đã xoá công thức');
      renderRoute();
      break;
    }

    // Customers
    case 'add-customer':
      state.customers.activeTab = 'entry';
      state.customers.editingPhone = null;
      renderRoute();
      break;
    case 'edit-customer':
      state.customers.activeTab = 'entry';
      state.customers.editingPhone = el.dataset.phone;
      renderRoute();
      break;
    case 'delete-customer': {
      if (!confirm('Xoá khách hàng này?')) break;
      await api(`/customers/${encodeURIComponent(el.dataset.phone)}`, { method: 'DELETE' });
      toast('Đã xoá khách hàng');
      renderRoute();
      break;
    }
    default: break;
  }
}

/* ---------------- Bootstrap ---------------- */
function bindGlobalEvents() {
  document.addEventListener('click', async (e) => {
    const el = e.target.closest('[data-action]');
    if (!el) return;
    const action = el.dataset.action;
    if (el.tagName === 'BUTTON' || el.tagName === 'A') e.preventDefault();
    try {
      await handleAction(action, el, e);
    } catch (err) {
      toast(err.message || 'Có lỗi xảy ra', 'error');
    }
  });

  document.addEventListener('change', async (e) => {
    const el = e.target.closest('[data-action="table-status"]');
    if (!el) return;
    try {
      await api(`/tables/${el.dataset.id}/status`, { method: 'PATCH', body: { status: el.value } });
      toast('Đã cập nhật trạng thái bàn');
      await refreshBootstrap();
      if (state.route === 'tables') renderRoute();
    } catch (err) {
      toast(err.message, 'error');
      renderRoute();
    }
  });

  document.addEventListener('keydown', (e) => {
    if (e.key !== 'Escape') return;
    if ($('#modal-root').classList.contains('open')) closeModal();
    else if ($('#sidebar').classList.contains('open')) closeDrawer();
    else if (state.pos.cartOpen) {
      state.pos.cartOpen = false;
      $('#cart-panel')?.classList.remove('open');
      $('#cart-backdrop').classList.remove('show');
    }
  });

  document.addEventListener('input', (e) => {
    const seek = e.target.closest('[data-player-seek]');
    if (seek) {
      const val = Number(seek.value) || 0;
      if (Number.isFinite(music.audio.duration) && music.audio.duration > 0) {
        music.audio.currentTime = Math.min(val, music.audio.duration);
      }
      updatePlayerUI();
      return;
    }
    const vol = e.target.closest('[data-player-volume]');
    if (vol) {
      music.volume = Math.min(1, Math.max(0, Number(vol.value) || 0));
      music.audio.volume = music.volume;
      updatePlayerUI();
      savePlayerState();
    }
  });

  window.addEventListener('beforeinstallprompt', (e) => {
    e.preventDefault();
    state.deferredPrompt = e;
    updateInstallButtons();
  });
  window.addEventListener('appinstalled', () => {
    state.deferredPrompt = null;
    updateInstallButtons();
    toast('Đã cài ứng dụng');
  });
}

function normalizeAppUrl() {
  const url = new URL(window.location.href);
  if (!url.searchParams.has('v')) return;
  url.searchParams.delete('v');
  const query = url.searchParams.toString();
  history.replaceState(history.state, '', `${url.pathname}${query ? `?${query}` : ''}${url.hash}`);
}

async function init() {
  normalizeAppUrl();
  applyTheme(state.theme);
  buildNav();
  bindGlobalEvents();

  if ('serviceWorker' in navigator) {
    window.addEventListener('load', () => {
      navigator.serviceWorker.register('/sw.js').catch(() => { /* PWA optional */ });
    });
  }

  window.addEventListener('popstate', routeFromLocation);
  window.addEventListener('hashchange', routeFromLocation);
  try {
    await refreshBootstrap();
  } catch (err) {
    $('#main').innerHTML = `<div class="card empty-state"><div class="empty-icon">${icon('warning')}</div><h3>Không kết nối được máy chủ</h3><p>${esc(err.message)}</p><button type="button" class="btn btn-primary" onclick="location.reload()">Thử lại</button></div>`;
    return;
  }
  await initMusic();
  routeFromLocation();
}

init();
