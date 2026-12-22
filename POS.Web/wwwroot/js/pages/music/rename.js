import { getCsrfToken } from '../../core/api.js';

export function createMusicRename({ state, audio, renderAll, onRenamed }) {
  const modal = document.querySelector('#rename-modal');
  const form = document.querySelector('#rename-form');
  const input = document.querySelector('#rename-input');
  const error = document.querySelector('#rename-error');
  const save = document.querySelector('#rename-save');
  let renamingId = null;

  function open(id) {
    const track = state.tracks.find((t) => t.id === id);
    if (!track || String(track.url || '').startsWith('blob:')) return;
    renamingId = id;
    if (error) error.textContent = '';
    if (input) input.value = track.name || '';
    modal?.classList.add('open');
    document.body.classList.add('modal-open');
    setTimeout(() => { input?.focus(); input?.select(); }, 0);
  }

  function close() {
    renamingId = null;
    modal?.classList.remove('open');
    if (!document.querySelector('.modal-root.open')) document.body.classList.remove('modal-open');
  }

  async function submit(event) {
    event.preventDefault();
    const track = state.tracks.find((t) => t.id === renamingId);
    if (!track) { close(); return; }
    const name = (input?.value || '').trim();
    if (!name) { if (error) error.textContent = 'Nhập tên mới cho bài hát.'; return; }
    if (error) error.textContent = '';
    if (save) save.disabled = true;
    try {
      const token = await getCsrfToken();
      const res = await fetch('/api/music/tracks/rename', {
        method: 'POST',
        credentials: 'same-origin',
        headers: { 'Content-Type': 'application/json', RequestVerificationToken: token },
        body: JSON.stringify({ fileName: track.id, name })
      });
      const data = await res.json().catch(() => null);
      if (!res.ok) throw new Error(data?.error || `Lỗi ${res.status}`);
      const oldId = track.id;
      const isCurrent = state.currentId === oldId;
      const wasPlaying = isCurrent && !audio.paused;
      const position = isCurrent ? audio.currentTime : 0;
      track.id = data.id;
      track.name = data.name;
      track.url = data.url;
      if (Array.isArray(data.tagIds)) track.tagIds = data.tagIds.map(Number);
      if (isCurrent) {
        state.currentId = data.id;
        audio.src = data.url;
        const restore = () => {
          try { audio.currentTime = position; } catch { /* ignore */ }
          if (wasPlaying) audio.play().catch(() => {});
        };
        audio.addEventListener('loadedmetadata', restore, { once: true });
        try { localStorage.setItem('hx-music-current', data.id); } catch { /* ignore */ }
      }
      close();
      renderAll();
      onRenamed?.();
      window.hxToast?.('Đã đổi tên bài hát.');
    } catch (err) {
      if (error) error.textContent = err.message;
    } finally {
      if (save) save.disabled = false;
    }
  }

  form?.addEventListener('submit', submit);
  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape' && modal?.classList.contains('open')) close();
  });

  return { open, close };
}
