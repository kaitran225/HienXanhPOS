import { getCsrfToken } from '../../core/api.js';

export function createMusicTags({ initialTags, getTracks, onChange, esc, icon }) {
  const tags = Array.isArray(initialTags) ? initialTags.map((t) => ({ id: Number(t.id), name: String(t.name || '') })) : [];
  const bar = document.querySelector('#music-tag-bar');
  const trackModal = document.querySelector('#track-tags-modal');
  const trackForm = document.querySelector('#track-tags-form');
  const trackTitle = document.querySelector('#track-tags-track');
  const trackOptions = document.querySelector('#track-tags-options');
  const trackNewInput = document.querySelector('#track-tag-new');
  const trackError = document.querySelector('#track-tags-error');
  const trackSave = document.querySelector('#track-tags-save');
  const managerModal = document.querySelector('#tag-manager-modal');
  const managerForm = document.querySelector('#tag-manager-add-form');
  const managerNew = document.querySelector('#tag-manager-new');
  const managerList = document.querySelector('#tag-manager-list');
  const managerError = document.querySelector('#tag-manager-error');
  const managerTitle = document.querySelector('#tag-manager-title');
  let filter = 'all';
  let editingTagId = null;
  let activeTrackId = null;

  const tagById = (id) => tags.find((t) => t.id === Number(id));
  const trackTagIds = (track) => (Array.isArray(track?.tagIds) ? track.tagIds.map(Number) : []);
  const cleanName = (value) => String(value || '').trim().replace(/\s+/g, ' ');
  const setError = (el, message) => { if (el) el.textContent = message || ''; };

  function closeModals(clearBody = true) {
    [trackModal, managerModal].forEach((m) => m?.classList.remove('open'));
    if (clearBody) document.body.classList.remove('modal-open');
  }
  function openModal(el) {
    if (!el) return;
    closeModals(false);
    el.classList.add('open');
    document.body.classList.add('modal-open');
  }
  function closeAll() {
    editingTagId = null;
    activeTrackId = null;
    closeModals(true);
  }

  function visible(tracks) {
    if (filter === 'all') return tracks;
    if (filter === 'none') return tracks.filter((t) => trackTagIds(t).length === 0);
    const id = Number(filter);
    return tracks.filter((t) => trackTagIds(t).includes(id));
  }

  function chipsFor(track) {
    return trackTagIds(track)
      .map((id) => tagById(id))
      .filter(Boolean)
      .map((tag) => `<span class="music-tag-chip">${esc(tag.name)}</span>`)
      .join('');
  }

  function renderBar() {
    if (!bar) return;
    const tracks = getTracks();
    const counts = new Map(tags.map((t) => [t.id, 0]));
    let untagged = 0;
    tracks.forEach((track) => {
      const ids = trackTagIds(track);
      if (!ids.length) untagged += 1;
      ids.forEach((id) => { if (counts.has(id)) counts.set(id, counts.get(id) + 1); });
    });
    if (filter !== 'all' && filter !== 'none' && !counts.has(Number(filter))) filter = 'all';
    const filterBtn = (key, label, count) =>
      `<button type="button" class="music-tag-filter ${String(filter) === String(key) ? 'active' : ''}" data-tag-filter="${esc(key)}">${esc(label)} <span class="music-tag-count">${count}</span></button>`;
    const filters = tracks.length
      ? [
          filterBtn('all', 'Tất cả', tracks.length),
          ...tags.map((tag) => filterBtn(tag.id, tag.name, counts.get(tag.id) || 0)),
          untagged > 0 ? filterBtn('none', 'Chưa gắn thẻ', untagged) : ''
        ].join('')
      : '';
    bar.innerHTML = `<div class="music-tag-filters">${filters}</div>
      <button type="button" class="btn btn-secondary btn-sm music-tag-manage" data-action="manage-tags">${icon('tag', 'icon-sm')} Quản lý thẻ</button>`;
  }

  function renderTrackTagsModal() {
    if (!trackModal) return;
    const track = getTracks().find((t) => t.id === activeTrackId);
    if (!track) { closeAll(); return; }
    const selected = new Set(trackTagIds(track));
    if (trackTitle) trackTitle.textContent = track.name;
    if (trackOptions) {
      trackOptions.innerHTML = tags.length
        ? tags.map((tag) => `<label class="music-tag-option">
            <input type="checkbox" value="${tag.id}" ${selected.has(tag.id) ? 'checked' : ''}>
            <span>${esc(tag.name)}</span>
          </label>`).join('')
        : `<p class="hint">Chưa có thẻ nào. Tạo thẻ đầu tiên bên dưới.</p>`;
    }
  }

  function renderManager() {
    if (!managerList) return;
    if (managerTitle) managerTitle.textContent = `Quản lý thẻ (${tags.length})`;
    if (!tags.length) {
      managerList.innerHTML = `<p class="hint">Chưa có thẻ nào. Nhập tên thẻ ở trên để tạo mới.</p>`;
      return;
    }
    const tracks = getTracks();
    managerList.innerHTML = tags.map((tag) => {
      const count = tracks.filter((t) => trackTagIds(t).includes(tag.id)).length;
      if (editingTagId === tag.id) {
        return `<div class="music-tag-manage-row is-editing">
          <form class="music-tag-edit-form" data-tag-edit-form data-id="${tag.id}">
            <input class="input" data-tag-edit-input value="${esc(tag.name)}" maxlength="40" aria-label="Tên thẻ" required>
            <button type="submit" class="btn btn-primary btn-sm">Lưu</button>
            <button type="button" class="btn btn-ghost btn-sm" data-action="tag-edit-cancel">Huỷ</button>
          </form>
        </div>`;
      }
      return `<div class="music-tag-manage-row" data-tag-row="${tag.id}">
        <div class="music-tag-manage-info">
          <span class="music-tag-chip">${esc(tag.name)}</span>
          <span class="muted">${count} bài</span>
        </div>
        <div class="row-actions">
          <button type="button" class="btn btn-secondary btn-sm" data-action="tag-edit" data-id="${tag.id}">${icon('edit', 'icon-sm')} Sửa</button>
          <button type="button" class="btn btn-secondary btn-sm" data-action="tag-delete" data-id="${tag.id}">${icon('trash', 'icon-sm')} Xoá</button>
        </div>
      </div>`;
    }).join('');
  }

  async function apiJson(url, method, body) {
    const token = await getCsrfToken();
    const res = await fetch(url, {
      method,
      credentials: 'same-origin',
      headers: { 'Content-Type': 'application/json', RequestVerificationToken: token },
      body: JSON.stringify(body)
    });
    const data = await res.json().catch(() => null);
    if (!res.ok) throw new Error(data?.error || `Lỗi ${res.status}`);
    return data;
  }

  async function createTag(rawName, errorEl) {
    const name = cleanName(rawName);
    setError(errorEl, '');
    if (!name) { setError(errorEl, 'Nhập tên thẻ.'); return null; }
    if (name.length > 40) { setError(errorEl, 'Tên thẻ tối đa 40 ký tự.'); return null; }
    try {
      const created = await apiJson('/api/music/tags', 'POST', { name });
      if (!tags.some((t) => t.id === Number(created.id))) {
        tags.push({ id: Number(created.id), name: created.name });
        tags.sort((a, b) => a.name.localeCompare(b.name, 'vi'));
      }
      return tags.find((t) => t.id === Number(created.id)) || { id: Number(created.id), name: created.name };
    } catch (err) {
      setError(errorEl, err.message);
      return null;
    }
  }

  function openTrackTags(id) {
    activeTrackId = id;
    setError(trackError, '');
    if (trackNewInput) trackNewInput.value = '';
    renderTrackTagsModal();
    openModal(trackModal);
  }

  function openManager() {
    editingTagId = null;
    setError(managerError, '');
    if (managerNew) managerNew.value = '';
    renderManager();
    openModal(managerModal);
  }

  async function saveTrackTags() {
    const track = getTracks().find((t) => t.id === activeTrackId);
    if (!track) { closeAll(); return; }
    const checked = Array.from(trackOptions?.querySelectorAll('input[type="checkbox"]:checked') || []).map((el) => Number(el.value));
    setError(trackError, '');
    if (trackSave) trackSave.disabled = true;
    try {
      const result = await apiJson('/api/music/tracks/tags', 'PUT', { fileName: track.id, tagIds: checked });
      track.tagIds = (Array.isArray(result.tagIds) ? result.tagIds : checked).map(Number);
      closeAll();
      onChange();
    } catch (err) {
      setError(trackError, err.message);
    } finally {
      if (trackSave) trackSave.disabled = false;
    }
  }

  managerForm?.addEventListener('submit', async (event) => {
    event.preventDefault();
    const created = await createTag(managerNew?.value, managerError);
    if (!created) return;
    if (managerNew) managerNew.value = '';
    renderManager();
    renderBar();
    onChange();
  });

  document.querySelector('#track-tag-add')?.addEventListener('click', async () => {
    const created = await createTag(trackNewInput?.value, trackError);
    if (!created) return;
    if (trackNewInput) trackNewInput.value = '';
    renderTrackTagsModal();
    const box = trackOptions?.querySelector(`input[type="checkbox"][value="${created.id}"]`);
    if (box) box.checked = true;
  });

  trackNewInput?.addEventListener('keydown', (event) => {
    if (event.key !== 'Enter') return;
    event.preventDefault();
    document.querySelector('#track-tag-add')?.click();
  });

  trackForm?.addEventListener('submit', (event) => {
    event.preventDefault();
    saveTrackTags();
  });

  document.addEventListener('submit', async (event) => {
    const form = event.target.closest('[data-tag-edit-form]');
    if (!form) return;
    event.preventDefault();
    const id = Number(form.dataset.id);
    const input = form.querySelector('[data-tag-edit-input]');
    const name = cleanName(input?.value);
    setError(managerError, '');
    if (!name) { setError(managerError, 'Nhập tên thẻ.'); return; }
    if (name.length > 40) { setError(managerError, 'Tên thẻ tối đa 40 ký tự.'); return; }
    try {
      const updated = await apiJson(`/api/music/tags/${id}`, 'PUT', { name });
      const tag = tagById(id);
      if (tag) tag.name = updated.name || name;
      tags.sort((a, b) => a.name.localeCompare(b.name, 'vi'));
      editingTagId = null;
      renderManager();
      renderBar();
      onChange();
    } catch (err) {
      setError(managerError, err.message);
    }
  });

  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape' && (trackModal?.classList.contains('open') || managerModal?.classList.contains('open'))) closeAll();
  });

  document.addEventListener('click', async (event) => {
    const filterBtn = event.target.closest('[data-tag-filter]');
    if (filterBtn) {
      const value = filterBtn.dataset.tagFilter;
      filter = value === 'all' || value === 'none' ? value : Number(value);
      onChange();
      return;
    }
    if (event.target.closest('[data-action="manage-tags"]')) { openManager(); return; }
    const trackTagsBtn = event.target.closest('[data-action="track-tags"]');
    if (trackTagsBtn) { openTrackTags(trackTagsBtn.dataset.id); return; }
    if (event.target.closest('[data-action="tag-manager-cancel"]')) { closeAll(); return; }
    if (event.target.closest('[data-action="track-tags-cancel"]')) { closeAll(); return; }
    const edit = event.target.closest('[data-action="tag-edit"]');
    if (edit) { editingTagId = Number(edit.dataset.id); setError(managerError, ''); renderManager(); return; }
    if (event.target.closest('[data-action="tag-edit-cancel"]')) { editingTagId = null; setError(managerError, ''); renderManager(); return; }
    const del = event.target.closest('[data-action="tag-delete"]');
    if (del) {
      const id = Number(del.dataset.id);
      const tag = tagById(id);
      if (!tag) return;
      const message = `Xoá thẻ “${tag.name}”? Thẻ sẽ được gỡ khỏi tất cả bài hát.`;
      const ok = window.hxConfirm
        ? await window.hxConfirm(message, { title: 'Xoá thẻ', confirmLabel: 'Xoá' })
        : confirm(message);
      if (!ok) return;
      setError(managerError, '');
      try {
        await apiJson(`/api/music/tags/${id}`, 'DELETE');
        const idx = tags.findIndex((t) => t.id === id);
        if (idx >= 0) tags.splice(idx, 1);
        getTracks().forEach((track) => {
          if (Array.isArray(track.tagIds)) track.tagIds = track.tagIds.map(Number).filter((x) => x !== id);
        });
        if (String(filter) === String(id)) filter = 'all';
        if (editingTagId === id) editingTagId = null;
        renderManager();
        renderBar();
        onChange();
      } catch (err) {
        setError(managerError, err.message);
      }
    }
  });

  return { visible, chipsFor, renderBar, openManager, closeAll };
}
