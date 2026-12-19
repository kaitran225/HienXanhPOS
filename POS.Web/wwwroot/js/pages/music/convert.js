import { apiFetch, getCsrfToken } from '../../core/api.js';

const dataEl = document.querySelector('#music-data');
const initialTracks = dataEl ? JSON.parse(dataEl.textContent || '[]') : [];
const nowRoot = document.querySelector('#music-now');
const listRoot = document.querySelector('#music-list-wrap');
const countRoot = document.querySelector('#music-count');
const clearBtn = document.querySelector('#music-clear-btn');
const ytInput = document.querySelector('#music-yt-urls');
const ytBtn = document.querySelector('#music-yt-convert');
const ytStatus = document.querySelector('#music-yt-status');
const ytError = document.querySelector('#music-yt-error');
const progressWrap = document.querySelector('#music-yt-progress-wrap');
const progressEl = document.querySelector('#music-yt-progress');
const progressBar = document.querySelector('#music-yt-progress-bar');
const progressText = document.querySelector('#music-yt-progress-text');
const progressPct = document.querySelector('#music-yt-progress-pct');
let progressTimer = null;
const fileInput = document.querySelector('#music-file-input');
const audio = new Audio();
audio.preload = 'metadata';

const state = {
  tracks: initialTracks.map((t) => ({ ...t, isLocal: false })),
  currentId: null,
  shuffle: false,
  repeat: 'all',
  volume: 0.8,
  busy: false
};

const esc = (s) => String(s ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
const icon = (name, cls = '') => `<svg class="icon ${cls}" aria-hidden="true"><use href="#i-${name}"></use></svg>`;
const fmtTime = (s) => { const v = Math.max(0, Math.floor(Number(s) || 0)); return `${Math.floor(v / 60)}:${String(v % 60).padStart(2, '0')}`; };
const currentTrack = () => state.tracks.find((t) => t.id === state.currentId) || null;

function renderNow() {
  const track = currentTrack();
  if (!track) {
    nowRoot.innerHTML = `<div class="card music-now">
      <div class="music-art">${icon('music')}</div>
      <div class="music-now-info">
        <div class="music-now-title">Chưa phát bài nào</div>
        <div class="music-now-artist">Chọn một bài trong danh sách phát hoặc thêm nhạc mới.</div>
      </div>
    </div>`;
    return;
  }
  const playing = !audio.paused;
  const cur = Number.isFinite(audio.currentTime) ? audio.currentTime : 0;
  const dur = Number.isFinite(audio.duration) && audio.duration > 0 ? audio.duration : 0;
  nowRoot.innerHTML = `<div class="card music-now" data-now-track="${esc(track.id)}">
    <div class="music-art">${icon('music')}</div>
    <div class="music-now-info">
      <div class="music-now-title">${esc(track.name)}</div>
      <div class="music-now-artist">${esc(track.isLocal ? 'YouTube MP3' : 'Danh sách phát')}</div>
      <div class="music-seek-row">
        <span data-current-time>${fmtTime(cur)}</span>
        <input class="music-range" type="range" min="0" max="${Math.max(1, dur)}" step="0.1" value="${cur}" data-player-seek aria-label="Tiến độ">
        <span data-total-time>${fmtTime(dur)}</span>
      </div>
      <div class="music-controls">
        <button type="button" class="icon-btn ${state.shuffle ? 'active' : ''}" data-action="player-shuffle" aria-label="Phát ngẫu nhiên">${icon('shuffle', 'icon-sm')}</button>
        <button type="button" class="icon-btn" data-action="player-prev" aria-label="Bài trước">${icon('prev', 'icon-sm')}</button>
        <button type="button" class="music-play-large" data-action="player-toggle" aria-label="Phát hoặc tạm dừng">${icon(playing ? 'pause' : 'play')}</button>
        <button type="button" class="icon-btn" data-action="player-next" aria-label="Bài sau">${icon('next', 'icon-sm')}</button>
        <button type="button" class="icon-btn ${state.repeat !== 'off' ? 'active' : ''}" data-action="player-repeat" aria-label="Lặp lại" title="${state.repeat === 'all' ? 'Lặp tất cả' : state.repeat === 'one' ? 'Lặp một bài' : 'Không lặp'}">${icon('repeat', 'icon-sm')}</button>
        <label class="music-volume">${icon('volume', 'icon-sm')}
          <input class="music-range" type="range" min="0" max="1" step="0.01" value="${state.volume}" data-player-volume aria-label="Âm lượng">
        </label>
      </div>
    </div>
  </div>`;
}

function renderList() {
  if (countRoot) countRoot.textContent = String(state.tracks.length);
  clearBtn?.classList.toggle('hidden', state.tracks.length === 0);
  if (!state.tracks.length) {
    listRoot.innerHTML = `<div class="music-empty">
      <div class="music-drop-icon">${icon('music')}</div>
      <strong>Chưa có bài hát nào</strong>
      <p class="hint">Chuyển link YouTube sang MP3 hoặc thêm tệp từ thiết bị.</p>
    </div>`;
    return;
  }
  listRoot.innerHTML = `<div class="music-list">${state.tracks.map((t) => {
    const active = t.id === state.currentId;
    const playing = active && !audio.paused;
    return `<div class="music-track ${active ? 'active' : ''}" data-track-id="${esc(t.id)}">
      <button type="button" class="music-track-play" data-action="track-play" data-id="${esc(t.id)}" aria-label="Phát hoặc tạm dừng">${icon(playing ? 'pause' : 'play', 'icon-sm')}</button>
      <div>
        <div class="music-track-title">${esc(t.name)}</div>
        <div class="music-track-sub">${esc(t.isLocal ? 'YouTube MP3' : 'Tệp nhạc')}</div>
      </div>
      <span class="music-track-dur">${fmtTime(t.duration || 0)}</span>
      <button type="button" class="icon-btn" data-action="track-remove" data-id="${esc(t.id)}" aria-label="Xoá khỏi danh sách">${icon('trash', 'icon-sm')}</button>
    </div>`;
  }).join('')}</div>`;
}

function renderAll() {
  renderNow();
  renderList();
}

function playTrack(id) {
  const track = state.tracks.find((t) => t.id === id);
  if (!track) return;
  if (state.currentId === id) {
    if (audio.paused) audio.play(); else audio.pause();
    renderAll();
    return;
  }
  state.currentId = id;
  audio.src = track.url;
  audio.volume = state.volume;
  audio.play().catch(() => {});
  try { localStorage.setItem('hx-music-current', id); } catch { /* ignore */ }
}

function nextTrack(direction = 1) {
  if (!state.tracks.length) return;
  if (state.shuffle && state.tracks.length > 1) {
    let idx = state.tracks.findIndex((t) => t.id === state.currentId);
    let next = idx;
    while (next === idx) next = Math.floor(Math.random() * state.tracks.length);
    playTrack(state.tracks[next].id);
    return;
  }
  const idx = state.tracks.findIndex((t) => t.id === state.currentId);
  const next = (idx + direction + state.tracks.length) % state.tracks.length;
  playTrack(state.tracks[next].id);
}

audio.addEventListener('timeupdate', () => {
  const track = currentTrack();
  if (track) track.duration = Number.isFinite(audio.duration) && audio.duration > 0 ? audio.duration : track.duration;
  renderNow();
});
audio.addEventListener('loadedmetadata', () => {
  const track = currentTrack();
  if (track) track.duration = Number.isFinite(audio.duration) ? audio.duration : 0;
  renderAll();
});
audio.addEventListener('play', renderAll);
audio.addEventListener('pause', renderAll);
audio.addEventListener('ended', () => {
  if (state.repeat === 'one') { audio.currentTime = 0; audio.play(); return; }
  if (state.repeat === 'off' && !state.shuffle) {
    const idx = state.tracks.findIndex((t) => t.id === state.currentId);
    if (idx >= state.tracks.length - 1) { renderAll(); return; }
  }
  nextTrack(1);
});


function setProgress(pct, text) {
  const value = Math.max(0, Math.min(100, Math.round(pct)));
  if (progressBar) progressBar.style.width = value + '%';
  if (progressEl) progressEl.setAttribute('aria-valuenow', String(value));
  if (progressPct) progressPct.textContent = value + '%';
  if (progressText && text) progressText.textContent = text;
}

function startProgress(total, index) {
  progressWrap?.classList.remove('hidden');
  let local = 0;
  setProgress((index / total) * 100, `Đang chuyển ${index + 1}/${total}...`);
  clearInterval(progressTimer);
  progressTimer = setInterval(() => {
    local = Math.min(90, local + Math.max(0.6, (90 - local) * 0.035));
    const overall = ((index + local / 100) / total) * 100;
    setProgress(overall, `Đang tải và chuyển MP3 (${index + 1}/${total})...`);
  }, 250);
}

function finishProgress(total, index, failed = false) {
  clearInterval(progressTimer);
  progressTimer = null;
  const overall = ((index + 1) / total) * 100;
  setProgress(failed ? overall - 100 / total : overall, failed ? 'Lỗi chuyển đổi' : `Hoàn tất ${index + 1}/${total}`);
}

function addTrack(track, autoplay = true) {
  state.tracks.unshift(track);
  renderAll();
  if (autoplay) playTrack(track.id);
}

async function convertLinks() {
  ytError.textContent = '';
  const urls = (ytInput?.value || '').split(/\r?\n/).map((u) => u.trim()).filter(Boolean);
  if (!urls.length) { ytError.textContent = 'Nhập ít nhất một link YouTube.'; return; }
  if (state.busy) return;
  state.busy = true;
  ytBtn.disabled = true;
  try {
    for (let i = 0; i < urls.length; i++) {
      if (ytStatus) ytStatus.textContent = `Đang chuyển ${i + 1}/${urls.length}...`;
      startProgress(urls.length, i);
      const token = await getCsrfToken();
      const res = await fetch('/api/music/youtube', {
        method: 'POST',
        credentials: 'same-origin',
        headers: { 'Content-Type': 'application/json', RequestVerificationToken: token },
        body: JSON.stringify({ url: urls[i] })
      });
      if (!res.ok) {
        const data = await res.json().catch(() => null);
        throw new Error(data?.error || `Lỗi ${res.status}`);
      }
      const blob = await res.blob();
      const name = decodeURIComponent(res.headers.get('X-Track-Name') || `youtube-${Date.now()}.mp3`).replace(/\.mp3$/i, '');
      const id = name + '-' + Date.now();
      addTrack({ id, name, url: URL.createObjectURL(blob), isLocal: true, duration: 0 }, i === urls.length - 1);
      finishProgress(urls.length, i);
    }
    if (ytStatus) ytStatus.textContent = `Đã thêm ${urls.length} bài.`;
    if (ytInput) ytInput.value = '';
  } catch (err) {
    clearInterval(progressTimer);
    progressTimer = null;
    setProgress(0, 'Lỗi chuyển đổi');
    progressWrap?.classList.add('hidden');
    ytError.textContent = err.message;
    if (ytStatus) ytStatus.textContent = '';
  } finally {
    clearInterval(progressTimer);
    progressTimer = null;
    state.busy = false;
    ytBtn.disabled = false;
  }
}

ytBtn?.addEventListener('click', convertLinks);
document.querySelector('#music-add-btn')?.addEventListener('click', () => fileInput?.click());
fileInput?.addEventListener('change', () => {
  const files = Array.from(fileInput.files || []);
  fileInput.value = '';
  for (const file of files) {
    const id = file.name + '-' + Date.now() + '-' + Math.random().toString(36).slice(2, 6);
    addTrack({ id, name: file.name.replace(/\.[^.]+$/, ''), url: URL.createObjectURL(file), isLocal: false, duration: 0 }, false);
  }
});

document.addEventListener('click', (event) => {
  const play = event.target.closest('[data-action="track-play"]');
  if (play) { playTrack(play.dataset.id); return; }
  if (event.target.closest('[data-action="player-toggle"]')) {
    if (!state.currentId && state.tracks.length) playTrack(state.tracks[0].id);
    else if (audio.paused) audio.play(); else audio.pause();
    return;
  }
  if (event.target.closest('[data-action="player-prev"]')) { nextTrack(-1); return; }
  if (event.target.closest('[data-action="player-next"]')) { nextTrack(1); return; }
  if (event.target.closest('[data-action="player-shuffle"]')) { state.shuffle = !state.shuffle; renderNow(); return; }
  if (event.target.closest('[data-action="player-repeat"]')) {
    state.repeat = state.repeat === 'all' ? 'one' : state.repeat === 'one' ? 'off' : 'all';
    renderNow();
    return;
  }
  const remove = event.target.closest('[data-action="track-remove"]');
  if (remove) {
    const id = remove.dataset.id;
    const idx = state.tracks.findIndex((t) => t.id === id);
    if (idx === -1) return;
    state.tracks.splice(idx, 1);
    if (state.currentId === id) {
      audio.pause();
      audio.removeAttribute('src');
      state.currentId = null;
    }
    renderAll();
  }
});

document.addEventListener('input', (event) => {
  if (event.target.matches('[data-player-seek]')) {
    const value = Number(event.target.value);
    if (Number.isFinite(value)) audio.currentTime = value;
  }
  if (event.target.matches('[data-player-volume]')) {
    state.volume = Number(event.target.value);
    audio.volume = state.volume;
  }
});

clearBtn?.addEventListener('click', () => {
  if (!state.tracks.length || !confirm('Xoá toàn bộ danh sách phát đang hiển thị?')) return;
  audio.pause();
  audio.removeAttribute('src');
  state.currentId = null;
  state.tracks = [];
  renderAll();
});

renderAll();
