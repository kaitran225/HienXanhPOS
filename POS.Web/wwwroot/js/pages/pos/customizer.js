import { esc, icon, money } from './render.js';

export function productOptionGroups(catalog, item) {
  const ids = new Set(item.optionGroupIds || []);
  return (catalog.optionGroups || []).filter((g) => ids.has(g.id));
}

export function openCustomizer(catalog, item, onAdd) {
  const root = document.querySelector('#modal-root');
  const groups = productOptionGroups(catalog, item);
  const groupHtml = groups.map((g) => `
    <div class="field">
      <label>${esc(g.name)}</label>
      <div class="option-choices" data-group="${g.id}">
        ${g.values.map((v) => `<label class="option-choice">
          <input type="radio" name="opt-${g.id}" value="${v.id}" data-extra="${Number(v.extraPrice || 0)}" data-group-name="${esc(g.name)}" data-value-name="${esc(v.name)}" ${v.isDefault ? 'checked' : ''}>
          <span>${esc(v.name)}${Number(v.extraPrice || 0) > 0 ? ` <em>+${money(v.extraPrice)}</em>` : ''}</span>
        </label>`).join('')}
      </div>
    </div>`).join('');
  const presetsHtml = groups.length ? `<div class="preset-row" aria-label="Chọn nhanh tuỳ chọn">
      ${['Nóng', 'Ít đá', 'Không đá', 'Không đường', 'Ít đường'].map((label) => `<button type="button" class="btn btn-secondary btn-sm preset-btn" data-preset="${label}">${label}</button>`).join('')}
    </div>` : '';
  root.innerHTML = `<div class="backdrop" data-action="close-modal"></div>
    <div class="modal-card" role="dialog" aria-modal="true" aria-label="${esc(item.name)}">
      <div class="modal-head"><div><h2>${esc(item.name)}</h2><p>${money(item.sellPrice)}</p></div>
        <button type="button" class="icon-btn" data-action="close-modal" aria-label="Đóng">${icon('close')}</button></div>
      <div class="modal-body">
        ${presetsHtml}
        ${groupHtml || '<p class="hint">Món này không có tuỳ chọn thêm.</p>'}
        <div class="field"><label for="customizer-note">Ghi chú</label><input id="customizer-note" class="input" placeholder="Ví dụ: ít đá, không đường..."></div>
      </div>
      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" data-action="close-modal">Huỷ</button>
        <button type="button" class="btn btn-primary" id="customizer-add">${icon('plus')} Thêm vào giỏ</button>
      </div>
    </div>`;
  root.classList.add('open');
  document.body.classList.add('modal-open');
  root.querySelectorAll('.preset-btn').forEach((btn) => btn.addEventListener('click', () => {
    const key = (btn.dataset.preset || '').toLocaleLowerCase();
    let any = false;
    root.querySelectorAll('.option-choices input').forEach((input) => {
      const value = (input.dataset.valueName || '').toLocaleLowerCase();
      if (value === key || value.includes(key)) { input.checked = true; any = true; }
    });
    if (!any) {
      const target = Array.from(root.querySelectorAll('.option-choices input')).find((input) => {
        const value = (input.dataset.valueName || '').toLocaleLowerCase();
        return key.includes('không đá') ? value.includes('không đá') : key.includes('ít đá') ? value.includes('ít đá') : false;
      });
      if (target) target.checked = true;
    }
  }));
  root.querySelector('#customizer-add')?.addEventListener('click', () => {
    const options = Array.from(root.querySelectorAll('.option-choices input:checked')).map((input) => ({
      id: Number(input.value),
      groupName: input.dataset.groupName,
      valueName: input.dataset.valueName,
      extraPrice: Number(input.dataset.extra || 0)
    }));
    const note = root.querySelector('#customizer-note')?.value.trim() || null;
    onAdd(item, options, note);
    closeModal();
  });
}

export function closeModal() {
  const root = document.querySelector('#modal-root');
  if (!root) return;
  root.classList.remove('open');
  root.innerHTML = '';
  document.body.classList.remove('modal-open');
}
