// Accessible ingredient combobox: works on mobile/PWA where native datalist popups are missing.
const esc = (value) => String(value ?? '').replace(/[&<>"']/g, (ch) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[ch]));
let comboIndex = 0;

export function enhanceIngredientCombo(input, datalistId) {
  if (!input || input.dataset.comboReady === '1') return;
  const source = document.getElementById(datalistId);
  if (!source) return;
  const options = Array.from(source.options || [])
    .map((option) => ({
      value: option.value,
      brand: option.dataset.brand || '',
      unit: option.dataset.unit || option.textContent?.trim() || ''
    }))
    .filter((option) => option.value);
  if (!options.length) return;

  input.dataset.comboReady = '1';
  input.removeAttribute('list');
  input.setAttribute('autocomplete', 'off');
  input.setAttribute('role', 'combobox');
  input.setAttribute('aria-autocomplete', 'list');
  input.setAttribute('aria-expanded', 'false');

  const wrap = document.createElement('div');
  wrap.className = 'ingredient-combo';
  input.parentNode.insertBefore(wrap, input);
  wrap.appendChild(input);

  const toggle = document.createElement('button');
  toggle.type = 'button';
  toggle.className = 'ingredient-combo-toggle';
  toggle.setAttribute('aria-label', 'Mở danh sách nguyên liệu');
  toggle.innerHTML = '<svg class="icon icon-sm" aria-hidden="true"><use href="#i-chevron"></use></svg>';
  wrap.appendChild(toggle);

  const menu = document.createElement('div');
  menu.className = 'ingredient-combo-menu';
  menu.id = `ingredient-combo-menu-${++comboIndex}`;
  menu.setAttribute('role', 'listbox');
  menu.hidden = true;
  wrap.appendChild(menu);
  input.setAttribute('aria-controls', menu.id);

  let visible = [];
  let active = -1;
  let lastFilter = '';

  function close() {
    menu.hidden = true;
    wrap.classList.remove('open');
    input.setAttribute('aria-expanded', 'false');
    input.removeAttribute('aria-activedescendant');
    active = -1;
  }

  function render(filter = lastFilter) {
    lastFilter = filter;
    const query = String(filter || '').trim().toLocaleLowerCase();
    visible = query
      ? options.filter((option) => `${option.value} ${option.brand}`.toLocaleLowerCase().includes(query))
      : options.slice();
    if (!visible.length) {
      menu.innerHTML = '<div class="ingredient-combo-empty">Không có nguyên liệu phù hợp — nhập tên mới rồi lưu.</div>';
      active = -1;
      input.removeAttribute('aria-activedescendant');
      return;
    }
    if (active >= visible.length) active = -1;
    const meta = (option) => [option.brand, option.unit].filter(Boolean).join(' · ');
    menu.innerHTML = visible.map((option, index) =>
      `<button type="button" class="ingredient-combo-option${index === active ? ' active' : ''}" role="option" id="${menu.id}-opt-${index}" data-index="${index}">
        <strong>${esc(option.value)}</strong>${meta(option) ? `<span>${esc(meta(option))}</span>` : ''}
      </button>`).join('');
    if (active >= 0) input.setAttribute('aria-activedescendant', `${menu.id}-opt-${active}`);
    else input.removeAttribute('aria-activedescendant');
  }

  function open(filter = '') {
    wrap.classList.add('open');
    menu.hidden = false;
    input.setAttribute('aria-expanded', 'true');
    render(filter);
    active = visible.findIndex((option) => option.value.toLocaleLowerCase() === input.value.trim().toLocaleLowerCase());
    if (active >= 0) render(filter);
  }

  function pick(option) {
    input.value = option.value;
    close();
    input.dispatchEvent(new Event('change', { bubbles: true }));
    input.blur();
  }

  input.addEventListener('focus', () => open(''));
  input.addEventListener('click', () => open(''));
  input.addEventListener('input', () => open(input.value));
  input.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') { close(); return; }
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      if (menu.hidden) open('');
      if (!visible.length) return;
      event.preventDefault();
      const delta = event.key === 'ArrowDown' ? 1 : -1;
      active = active < 0 ? (delta > 0 ? 0 : visible.length - 1) : (active + delta + visible.length) % visible.length;
      render(lastFilter);
      const optionEl = menu.querySelector(`[data-index="${active}"]`);
      input.setAttribute('aria-activedescendant', optionEl?.id || '');
      optionEl?.scrollIntoView({ block: 'nearest' });
      return;
    }
    if (event.key === 'Enter' && !menu.hidden && active >= 0 && visible[active]) {
      event.preventDefault();
      pick(visible[active]);
    }
  });
  toggle.addEventListener('mousedown', (event) => event.preventDefault());
  toggle.addEventListener('click', () => {
    if (menu.hidden) { input.focus(); open(''); } else close();
  });
  menu.addEventListener('mousedown', (event) => event.preventDefault());
  menu.addEventListener('click', (event) => {
    const optionEl = event.target.closest('[data-index]');
    if (!optionEl) return;
    const option = visible[Number(optionEl.dataset.index)];
    if (option) pick(option);
  });
  document.addEventListener('pointerdown', (event) => { if (!wrap.contains(event.target)) close(); });
}
