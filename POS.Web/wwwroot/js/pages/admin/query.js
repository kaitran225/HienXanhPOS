import { apiFetch } from '../../core/api.js';

const form = document.querySelector('#admin-query-form');
const sqlInput = document.querySelector('#admin-sql');
const resultRoot = document.querySelector('#admin-result');
const resultMeta = document.querySelector('#admin-result-meta');
const errorRoot = document.querySelector('#admin-error');
const templateSelect = document.querySelector('#admin-template');
const clearBtn = document.querySelector('#admin-clear');
const erdRoot = document.querySelector('#admin-erd');
const schemaEl = document.querySelector('#admin-schema-data');
const queryPanel = document.querySelector('#admin-query-panel');
let schema = [];
try { schema = JSON.parse(schemaEl?.textContent || '[]'); } catch { schema = []; }

const templates = [
  { id: 'menu', label: 'Thực đơn & giá', sql: 'SELECT id, name, sell_price, quantity\nFROM menu_items\nORDER BY id\nLIMIT 50' },
  { id: 'top-items', label: 'Món bán chạy', sql: 'SELECT od.item_name AS mon, SUM(od.quantity) AS so_luong, SUM(od.price * od.quantity) AS doanh_thu\nFROM order_details od\nJOIN orders o ON o.id = od.order_id\nGROUP BY od.item_name\nORDER BY so_luong DESC\nLIMIT 20' },
  { id: 'revenue', label: 'Doanh thu 7 ngày', sql: "SELECT date(created_at) AS ngay, COUNT(*) AS so_don, SUM(total_price) AS doanh_thu\nFROM orders\nWHERE created_at >= date('now', '-7 day')\nGROUP BY date(created_at)\nORDER BY ngay DESC" },
  { id: 'orders', label: 'Đơn gần đây', sql: 'SELECT id, created_at, total_price, payment_method, kitchen_status\nFROM orders\nORDER BY id DESC\nLIMIT 30' },
  { id: 'low-stock', label: 'Món tồn kho thấp', sql: 'SELECT id, name, quantity, reorder_level, sell_price\nFROM menu_items\nWHERE quantity <= COALESCE(reorder_level, 0)\nORDER BY quantity ASC\nLIMIT 50' },
  { id: 'finance', label: 'Sổ thu chi', sql: 'SELECT entry_date, description, income, expense\nFROM finance_entries\nORDER BY entry_date DESC, id DESC\nLIMIT 50' },
  { id: 'ingredients', label: 'Nguyên liệu & tồn', sql: 'SELECT i.id, i.name, i.unit, it.quantity, it.expiry_date\nFROM ingredients i\nLEFT JOIN ingredient_tracking it ON it.ingredient_id = i.id\nORDER BY i.name\nLIMIT 100' },
  { id: 'customers', label: 'Khách hàng thân thiết', sql: 'SELECT id, name, phone_number, point\nFROM customer\nORDER BY point DESC\nLIMIT 50' },
  { id: 'sales', label: 'Sổ bán hàng', sql: 'SELECT sale_date, item_name, quantity, unit_price, note\nFROM daily_sales\nORDER BY sale_date DESC, id DESC\nLIMIT 50' },
  { id: 'audit', label: 'Nhật ký thao tác', sql: 'SELECT created_at, username, action, entity_type, entity_id\nFROM audit_log\nORDER BY id DESC\nLIMIT 50' }
];

function escapeHtml(value) {
  return String(value ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
}

function populateTemplates() {
  if (!templateSelect) return;
  const tplGroup = document.createElement('optgroup');
  tplGroup.label = 'Mẫu truy vấn';
  for (const tpl of templates) {
    const option = document.createElement('option');
    option.value = tpl.id;
    option.textContent = tpl.label;
    tplGroup.appendChild(option);
  }
  templateSelect.appendChild(tplGroup);
  if (schema.length) {
    const tableGroup = document.createElement('optgroup');
    tableGroup.label = 'Bảng dữ liệu';
    for (const t of schema) {
      const option = document.createElement('option');
      option.value = 'tbl:' + t.name;
      option.textContent = `${t.name} (${(t.columns || []).length} cột)`;
      tableGroup.appendChild(option);
    }
    templateSelect.appendChild(tableGroup);
  }
}

function renderTable(result) {
  if (!resultRoot) return;
  if (!result || !result.columns?.length) {
    resultRoot.innerHTML = '<p class="hint" style="padding:10px">Không có kết quả.</p>';
    return;
  }
  const header = result.columns.map((c) => `<th>${escapeHtml(c)}</th>`).join('');
  const rows = result.rows || [];
  const body = rows.length === 0
    ? `<tr><td colspan="${result.columns.length}" class="hint">Không có dòng nào.</td></tr>`
    : rows.map((row) => `<tr>${row.map((v) => `<td>${v === null || v === undefined ? '<span class="muted">NULL</span>' : escapeHtml(v)}</td>`).join('')}</tr>`).join('');
  resultRoot.innerHTML = `<table class="sql-result-table"><thead><tr>${header}</tr></thead><tbody>${body}</tbody></table>`;
}

async function runQuery() {
  const sql = (sqlInput?.value || '').trim();
  if (errorRoot) errorRoot.textContent = '';
  if (!sql) {
    if (errorRoot) errorRoot.textContent = 'Vui lòng nhập câu lệnh SQL.';
    return;
  }
  if (resultMeta) resultMeta.textContent = 'Đang chạy...';
  if (resultRoot) resultRoot.innerHTML = '<p class="hint" style="padding:10px">Đang chạy truy vấn...</p>';
  try {
    const result = await apiFetch('/api/admin/query', { method: 'POST', body: { sql } });
    if (resultMeta) resultMeta.textContent = `${result.rowCount} dòng${result.truncated ? ' · đã cắt bớt' : ''}`;
    renderTable(result);
  } catch (err) {
    if (resultMeta) resultMeta.textContent = '';
    if (errorRoot) errorRoot.textContent = err.message;
    if (resultRoot) resultRoot.innerHTML = '<p class="hint" style="padding:10px">Truy vấn lỗi.</p>';
  }
}

form?.addEventListener('submit', (event) => {
  event.preventDefault();
  runQuery();
});

clearBtn?.addEventListener('click', () => {
  if (sqlInput) { sqlInput.value = ''; sqlInput.focus(); }
  if (resultRoot) resultRoot.innerHTML = '<p class="hint" style="padding:10px">Chưa chạy truy vấn.</p>';
  if (resultMeta) resultMeta.textContent = '';
  if (errorRoot) errorRoot.textContent = '';
  if (templateSelect) templateSelect.value = '';
});

templateSelect?.addEventListener('change', () => {
  const value = templateSelect.value;
  if (value.startsWith('tbl:')) {
    const name = value.slice(4);
    if (sqlInput) sqlInput.value = `SELECT *\nFROM "${name.replace(/"/g, '""')}"\nLIMIT 100`;
  } else {
    const tpl = templates.find((t) => t.id === value);
    if (!tpl) return;
    if (sqlInput) sqlInput.value = tpl.sql;
  }
  runQuery();
});

sqlInput?.addEventListener('keydown', (event) => {
  if ((event.ctrlKey || event.metaKey) && event.key === 'Enter') {
    event.preventDefault();
    runQuery();
  }
});

document.addEventListener('click', (event) => {
  const el = event.target instanceof Element ? event.target.closest('[data-query-table]') : null;
  if (!el) return;
  const name = el.getAttribute('data-query-table');
  if (!name) return;
  const sql = `SELECT *\nFROM "${name.replace(/"/g, '""')}"\nLIMIT 100`;
  if (queryPanel && queryPanel.hidden) {
    try { sessionStorage.setItem('hx-admin-sql', sql); } catch { /* ignore */ }
    location.href = '/admin?tab=query';
    return;
  }
  if (sqlInput) sqlInput.value = sql;
  if (templateSelect) templateSelect.value = '';
  runQuery();
});

populateTemplates();
let pendingSql = '';
try { pendingSql = sessionStorage.getItem('hx-admin-sql') || ''; sessionStorage.removeItem('hx-admin-sql'); } catch { /* ignore */ }
if (sqlInput) {
  if (pendingSql) sqlInput.value = pendingSql;
  else if (!sqlInput.value.trim()) sqlInput.value = templates[0].sql;
}
if (!queryPanel || !queryPanel.hidden) runQuery();
