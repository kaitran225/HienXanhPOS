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

const NODE_W = 180, HEAD_H = 26, ROW_H = 15, PAD_B = 8, COL_GAP = 96, ROW_GAP = 22, MARGIN = 18;

function renderErd() {
  if (!erdRoot) return;
  if (!Array.isArray(schema) || schema.length === 0) {
    erdRoot.innerHTML = '<p class="hint">Không đọc được lược đồ dữ liệu.</p>';
    return;
  }
  const tableMap = new Map(schema.map((t) => [t.name, t]));
  const fkList = [];
  for (const t of schema) {
    for (const fk of t.foreignKeys || []) {
      if (fk.toTable === t.name || !tableMap.has(fk.toTable)) continue;
      fkList.push({ from: t.name, fromCol: fk.fromColumn, to: fk.toTable, toCol: fk.toColumn });
    }
  }
  const memo = new Map();
  const depthOf = (name, stack = new Set()) => {
    if (memo.has(name)) return memo.get(name);
    if (stack.has(name)) return 0;
    stack.add(name);
    let depth = 0;
    for (const fk of fkList) if (fk.from === name) depth = Math.max(depth, depthOf(fk.to, stack) + 1);
    stack.delete(name);
    memo.set(name, depth);
    return depth;
  };
  const layers = new Map();
  for (const t of schema) {
    const depth = depthOf(t.name);
    if (!layers.has(depth)) layers.set(depth, []);
    layers.get(depth).push(t);
  }
  const orderedLayers = [...layers.keys()].sort((a, b) => a - b);
  const nodes = new Map();
  let maxY = MARGIN;
  orderedLayers.forEach((layer, colIdx) => {
    const list = layers.get(layer).slice().sort((a, b) => a.name.localeCompare(b.name));
    let y = MARGIN;
    for (const t of list) {
      const columns = t.columns || [];
      const h = HEAD_H + columns.length * ROW_H + PAD_B;
      nodes.set(t.name, { x: MARGIN + colIdx * (NODE_W + COL_GAP), y, w: NODE_W, h, table: t, columns });
      y += h + ROW_GAP;
    }
    maxY = Math.max(maxY, y - ROW_GAP + MARGIN);
  });
  const maxX = MARGIN + orderedLayers.length * (NODE_W + COL_GAP) - COL_GAP + MARGIN;

  const colY = (node, colName) => {
    const idx = node.columns.findIndex((c) => c.toLowerCase() === String(colName || '').toLowerCase());
    return node.y + HEAD_H + (idx >= 0 ? idx : 0) * ROW_H + ROW_H / 2;
  };
  const edges = fkList.map((fk) => {
    const child = nodes.get(fk.from);
    const parent = nodes.get(fk.to);
    if (!child || !parent) return '';
    const x1 = child.x;
    const y1 = colY(child, fk.fromCol);
    const x2 = parent.x + parent.w;
    const y2 = colY(parent, fk.toCol);
    const bend = Math.max(30, Math.abs(x1 - x2) * 0.38);
    const d = `M ${x1} ${y1} C ${x1 - bend} ${y1}, ${x2 + bend} ${y2}, ${x2} ${y2}`;
    return `<path class="erd-edge" d="${d}" marker-end="url(#erd-arrow)"><title>${escapeHtml(fk.from)}.${escapeHtml(fk.fromCol)} → ${escapeHtml(fk.to)}.${escapeHtml(fk.toCol)}</title></path>`;
  }).join('');

  const nodeMarkup = [...nodes.values()].map((node) => {
    const fkCols = new Set(fkList.filter((fk) => fk.from === node.table.name).map((fk) => fk.fromCol.toLowerCase()));
    const cols = node.columns.map((c, i) => {
      const y = node.y + HEAD_H + i * ROW_H + 11;
      const isFk = fkCols.has(c.toLowerCase());
      return `<text x="${node.x + 12}" y="${y}" class="erd-col${isFk ? ' erd-col-fk' : ''}">${escapeHtml(c)}</text>`;
    }).join('');
    const head = `M ${node.x} ${node.y + HEAD_H} L ${node.x} ${node.y + 12} Q ${node.x} ${node.y} ${node.x + 12} ${node.y} L ${node.x + node.w - 12} ${node.y} Q ${node.x + node.w} ${node.y} ${node.x + node.w} ${node.y + 12} L ${node.x + node.w} ${node.y + HEAD_H} Z`;
    return `<g class="erd-node" data-query-table="${escapeHtml(node.table.name)}">
      <title>${escapeHtml(node.table.name)}: ${escapeHtml(node.columns.join(', '))}</title>
      <rect class="erd-box" x="${node.x}" y="${node.y}" width="${node.w}" height="${node.h}" rx="12"></rect>
      <path class="erd-head" d="${head}"></path>
      <text x="${node.x + 12}" y="${node.y + 17}" class="erd-title">${escapeHtml(node.table.name)}</text>
      ${cols}
    </g>`;
  }).join('');

  erdRoot.innerHTML = `<svg class="erd-svg" xmlns="http://www.w3.org/2000/svg" width="${maxX}" height="${maxY}" viewBox="0 0 ${maxX} ${maxY}" role="img" aria-label="Sơ đồ quan hệ dữ liệu">
    <defs>
      <marker id="erd-arrow" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="7" markerHeight="7" orient="auto-start-reverse">
        <path d="M 0 0 L 10 5 L 0 10 z" class="erd-arrow-head"></path>
      </marker>
    </defs>
    <g class="erd-edges">${edges}</g>
    <g class="erd-nodes">${nodeMarkup}</g>
  </svg>`;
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
renderErd();
let pendingSql = '';
try { pendingSql = sessionStorage.getItem('hx-admin-sql') || ''; sessionStorage.removeItem('hx-admin-sql'); } catch { /* ignore */ }
if (sqlInput) {
  if (pendingSql) sqlInput.value = pendingSql;
  else if (!sqlInput.value.trim()) sqlInput.value = templates[0].sql;
}
if (!queryPanel || !queryPanel.hidden) runQuery();
