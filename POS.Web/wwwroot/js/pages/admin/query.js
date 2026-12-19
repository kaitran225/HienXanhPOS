import { apiFetch } from '../../core/api.js';

const form = document.querySelector('#admin-query-form');
const sqlInput = document.querySelector('#admin-sql');
const resultRoot = document.querySelector('#admin-result');
const errorRoot = document.querySelector('#admin-error');

function renderTable(result) {
  if (!resultRoot) return;
  if (!result || !result.columns?.length) { resultRoot.innerHTML = '<p class="hint">Không có kết quả.</p>'; return; }
  const header = result.columns.map((c) => `<th>${escapeHtml(c)}</th>`).join('');
  const body = (result.rows || []).map((row) => `<tr>${row.map((v) => `<td>${escapeHtml(v === null || v === undefined ? '' : String(v))}</td>`).join('')}</tr>`).join('');
  resultRoot.innerHTML = `<p class="hint">${result.rowCount} dòng${result.truncated ? ' (đã cắt bớt)' : ''}</p><table class="table"><thead><tr>${header}</tr></thead><tbody>${body}</tbody></table>`;
}

function escapeHtml(value) {
  return value.replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
}

form?.addEventListener('submit', async (event) => {
  event.preventDefault();
  if (errorRoot) errorRoot.textContent = '';
  try {
    const result = await apiFetch('/api/admin/query', { method: 'POST', body: { sql: sqlInput?.value || '' } });
    renderTable(result);
  } catch (err) {
    if (errorRoot) errorRoot.textContent = err.message;
    if (resultRoot) resultRoot.innerHTML = '';
  }
});
