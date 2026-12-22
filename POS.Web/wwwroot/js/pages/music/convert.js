import { apiFetch, getCsrfToken } from '../../core/api.js';
import { createMusicTags } from './tags.js';
import { createMusicRename } from './rename.js';
import { createMusicEq } from './eq.js';
import { musicAudio as audio, loadPlaybackState, restorePlayback, createPlaybackBridge } from '../../music/player.js';

const dataEl = document.querySelector('#music-data');
const initialTracks = dataEl ? JSON.parse(dataEl.textContent || '[]') : [];
const tagsEl = document.querySelector('#music-tags-data');
const initialTags = tagsEl ? JSON.parse(tagsEl.textContent || '[]') : [];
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

const state = {
  tracks: initialTracks.map((t) => ({ ...t, isLocal: false, tagIds: Array.isArray(t.tagIds) ? t.tagIds.map(Number) : [] })),
  currentId: null,
  shuffle: false,
  repeat: 'all',
  volume: 0.8,
  busy: false,
  addedJobFiles: new Set(),
  pollTimer: null
};
const saved = loadPlaybackState();
if (saved) {
  state.volume = saved.volume;
  state.shuffle = saved.shuffle;
  state.repeat = saved.repeat;
}

const esc = (s) => String(s ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
const icon = (name, cls = '') => `<svg class="icon ${cls}" aria-hidden="true"><use href="#i-${name}"></use></svg>`;
const fmtTime = (s) => { const v = Math.max(0, Math.floor(Number(s) || 0)); return `${Math.floor(v / 60)}:${String(v % 60).padStart(2, '0')}`; };
const currentTrack = () => state.tracks.find((t) => t.id === state.currentId) || null;
const tagStore = createMusicTags({
  initialTags,
  getTracks: () => state.tracks,
  onChange: () => renderAll(),
  esc,
  icon
});
const eq = createMusicEq({ audio });
eq.setVolume(state.volume);
const bridge = createPlaybackBridge({
  audio,
  snapshot: () => ({ tracks: state.tracks, track: currentTrack(), volume: state.volume, shuffle: state.shuffle, repeat: state.repeat }),
  beforePlay: () => eq.ensure(),
  onPrev: () => nextTrack(-1),
  onNext: () => nextTrack(1)
});
const rename = createMusicRename({ state, audio, renderAll, onRenamed: () => bridge.persist() });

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
  const tracks = tagStore.visible(state.tracks);
  if (!tracks.length) {
    const hasTracks = state.tracks.length > 0;
    listRoot.innerHTML = `<div class="music-empty">
      <div class="music-drop-icon">${icon(hasTracks ? 'tag' : 'music')}</div>
      <strong>${hasTracks ? 'Không có bài phù hợp thẻ' : 'Chưa có bài hát nào'}</strong>
      <p class="hint">${hasTracks ? 'Chọn thẻ khác hoặc “Tất cả” để xem toàn bộ danh sách.' : 'Chuyển link YouTube sang MP3 hoặc thêm tệp từ thiết bị.'}</p>
    </div>`;
    tagStore.renderBar();
    return;
  }
  listRoot.innerHTML = `<div class="music-list">${tracks.map((t) => {
    const active = t.id === state.currentId;
    const playing = active && !audio.paused;
    const isBlob = String(t.url || '').startsWith('blob:');
    return `<div class="music-track ${active ? 'active' : ''}" data-track-id="${esc(t.id)}">
      <button type="button" class="music-track-play" data-action="track-play" data-id="${esc(t.id)}" aria-label="Phát hoặc tạm dừng">${icon(playing ? 'pause' : 'play', 'icon-sm')}</button>
      <div>
        <div class="music-track-title">${esc(t.name)}</div>
        <div class="music-track-sub"><span>${esc(t.isLocal ? 'YouTube MP3' : 'Tệp nhạc')}</span>${tagStore.chipsFor(t)}</div>
      </div>
      <span class="music-track-dur">${fmtTime(t.duration || 0)}</span>
      <div class="music-track-actions">
        ${isBlob ? '' : `<button type="button" class="icon-btn" data-action="track-tags" data-id="${esc(t.id)}" aria-label="Gắn thẻ cho bài">${icon('tag', 'icon-sm')}</button>`}
        ${isBlob ? '' : `<button type="button" class="icon-btn" data-action="track-rename" data-id="${esc(t.id)}" aria-label="Đổi tên bài">${icon('edit', 'icon-sm')}</button>`}
        <button type="button" class="icon-btn" data-action="track-remove" data-id="${esc(t.id)}" aria-label="Xoá khỏi danh sách">${icon('trash', 'icon-sm')}</button>
      </div>
    </div>`;
  }).join('')}</div>`;
  tagStore.renderBar();
}

function renderAll() {
  renderNow();
  renderList();
}

function playTrack(id) {
  const track = state.tracks.find((t) => t.id === id);
  if (!track) return;
  if (state.currentId === id) {
    if (audio.paused) { eq.ensure(); audio.play().catch(() => {}); } else audio.pause();
    renderAll();
    return;
  }
  state.currentId = id;
  audio.src = track.url;
  audio.volume = state.volume;
  eq.ensure();
  audio.play().catch(() => {});
  bridge.persist();
  try { localStorage.setItem('hx-music-current', id); } catch { /* ignore */ }
}

function nextTrack(direction = 1) {
  const tracks = tagStore.visible(state.tracks);
  if (!tracks.length) return;
  if (state.shuffle && tracks.length > 1) {
    let idx = tracks.findIndex((t) => t.id === state.currentId);
    let next = idx;
    while (next === idx) next = Math.floor(Math.random() * tracks.length);
    playTrack(tracks[next].id);
    return;
  }
  const idx = tracks.findIndex((t) => t.id === state.currentId);
  const next = (idx + direction + tracks.length) % tracks.length;
  playTrack(tracks[next].id);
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
  if (state.repeat === 'one') { audio.currentTime = 0; eq.ensure(); audio.play().catch(() => {}); return; }
  if (state.repeat === 'off' && !state.shuffle) {
    const visible = tagStore.visible(state.tracks);
    const idx = visible.findIndex((t) => t.id === state.currentId);
    if (idx >= visible.length - 1) { renderAll(); bridge.persist(); bridge.syncMedia(); return; }
  }
  nextTrack(1);
});


function setProgress(pct, text, isError = false) {
  const value = Math.max(0, Math.min(100, Math.round(pct)));
  if (progressBar) progressBar.style.width = value + '%';
  if (progressEl) {
    progressEl.setAttribute('aria-valuenow', String(value));
    progressEl.classList.toggle('error', isError);
  }
  if (progressPct) progressPct.textContent = value + '%';
  if (progressText && text) progressText.textContent = text;
}

async function refreshTracks() {
  try {
    const res = await fetch('/api/music/tracks', { credentials: 'same-origin' });
    if (!res.ok) return;
    const list = await res.json();
    let changed = false;
    for (const track of list || []) {
      const existing = state.tracks.find((t) => t.url === track.url || t.id === track.id);
      const nextTags = Array.isArray(track.tagIds) ? track.tagIds.map(Number) : [];
      if (existing) {
        const prevTags = Array.isArray(existing.tagIds) ? existing.tagIds : [];
        if (nextTags.join(',') !== prevTags.join(',')) { existing.tagIds = nextTags; changed = true; }
        continue;
      }
      state.tracks.push({ ...track, isLocal: true, tagIds: nextTags });
      changed = true;
    }
    if (changed) renderAll();
  } catch { /* ignore refresh errors */ }
}

function addJobTrack(job) {
  if (!job.fileName || state.addedJobFiles.has(job.id)) return null;
  state.addedJobFiles.add(job.id);
  const url = '/music/' + encodeURIComponent(job.fileName);
  if (state.tracks.some((t) => t.url === url)) return null;
  const name = job.fileName.replace(/\.mp3$/i, '');
  const track = { id: job.fileName, name, url, isLocal: true, duration: 0, tagIds: [] };
  state.tracks.unshift(track);
  renderAll();
  return track;
}

async function pollJobs(ids) {
  clearInterval(state.pollTimer);
  let lastAdded = null;
  const poll = async () => {
    try {
      const statuses = await Promise.all(ids.map(async (id) => {
        const res = await fetch('/api/music/youtube/jobs/' + encodeURIComponent(id), { credentials: 'same-origin' });
        if (!res.ok) throw new Error('Không đọc được tiến độ chuyển nhạc.');
        return res.json();
      }));
      const total = statuses.length;
      const terminal = statuses.filter((j) => j.status === 'done' || j.status === 'error');
      const running = statuses.find((j) => j.status === 'running') || statuses.find((j) => j.status === 'queued');
      const doneCount = statuses.filter((j) => j.status === 'done').length;
      const failedCount = statuses.filter((j) => j.status === 'error').length;
      for (const job of statuses) {
        if (job.status === 'done') {
          const track = addJobTrack(job);
          if (track) lastAdded = track;
        }
      }
      const currentPct = running ? Math.max(2, Number(running.progress || 0)) : 100;
      const overall = ((doneCount + failedCount + (running ? currentPct / 100 : 0)) / total) * 100;
      const failedOnly = terminal.length === total && failedCount > 0;
      const label = running
        ? (running.status === 'queued' ? `Đang chờ chuyển (${doneCount + failedCount + 1}/${total})...` : `Đang tải và chuyển MP3 (${doneCount + failedCount + 1}/${total})...`)
        : (failedCount ? `Không chuyển được ${failedCount}/${total} link` : `Hoàn tất ${doneCount}/${total}`);
      const pct = failedOnly ? (doneCount / total) * 100 : Math.min(100, terminal.length === total ? 100 : overall);
      setProgress(pct, label, failedOnly);
      if (terminal.length === total) {
        clearInterval(state.pollTimer);
        state.pollTimer = null;
        state.busy = false;
        ytBtn.disabled = false;
        const failed = statuses.find((j) => j.status === 'error');
        if (failed) ytError.textContent = failed.error || 'Không thể chuyển video này.';
        if (ytStatus) ytStatus.textContent = failedCount ? `Đã thêm ${doneCount}/${total} bài.` : `Đã thêm ${doneCount} bài.`;
        if (lastAdded) playTrack(lastAdded.id);
      }
    } catch (err) {
      clearInterval(state.pollTimer);
      state.pollTimer = null;
      state.busy = false;
      ytBtn.disabled = false;
      progressWrap?.classList.add('hidden');
      ytError.textContent = err.message;
    }
  };
  await poll();
  if (state.busy) state.pollTimer = setInterval(poll, 600);
}

async function resumeRunningJobs() {
  try {
    const res = await fetch('/api/music/youtube/jobs', { credentials: 'same-origin' });
    if (!res.ok) return;
    const list = await res.json();
    const active = (list || []).filter((j) => j.status === 'queued' || j.status === 'running').map((j) => j.id);
    if (!active.length) return;
    state.busy = true;
    ytBtn.disabled = true;
    progressWrap?.classList.remove('hidden');
    setProgress(2, 'Đang khôi phục tiến độ chuyển nhạc...', false);
    await pollJobs(active);
  } catch { /* ignore resume errors */ }
}

async function convertLinks() {
  ytError.textContent = '';
  const urls = (ytInput?.value || '').split(/\r?\n/).map((u) => u.trim()).filter(Boolean);
  if (!urls.length) { ytError.textContent = 'Nhập ít nhất một link YouTube.'; return; }
  if (state.busy) return;
  state.busy = true;
  ytBtn.disabled = true;
  progressWrap?.classList.remove('hidden');
  setProgress(1, 'Đang gửi yêu cầu chuyển nhạc...', false);
  try {
    const token = await getCsrfToken();
    const res = await fetch('/api/music/youtube/jobs', {
      method: 'POST',
      credentials: 'same-origin',
      headers: { 'Content-Type': 'application/json', RequestVerificationToken: token },
      body: JSON.stringify({ urls })
    });
    const data = await res.json().catch(() => null);
    if (!res.ok) throw new Error(data?.error || `Lỗi ${res.status}`);
    const ids = data?.jobs || [];
    if (!ids.length) throw new Error('Không tạo được tác vụ chuyển nhạc.');
    if (ytInput) ytInput.value = '';
    if (ytStatus) ytStatus.textContent = `Đang chuyển ${ids.length} link...`;
    await pollJobs(ids);
  } catch (err) {
    clearInterval(state.pollTimer);
    state.pollTimer = null;
    setProgress(0, 'Lỗi chuyển đổi', true);
    progressWrap?.classList.remove('hidden');
    ytError.textContent = err.message;
    if (ytStatus) ytStatus.textContent = '';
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

document.addEventListener('click', async (event) => {
  if (event.target.closest('[data-action="rename-cancel"]')) { rename.close(); return; }
  const renameBtn = event.target.closest('[data-action="track-rename"]');
  if (renameBtn) { rename.open(renameBtn.dataset.id); return; }
  const play = event.target.closest('[data-action="track-play"]');
  if (play) { playTrack(play.dataset.id); return; }
  if (event.target.closest('[data-action="player-toggle"]')) {
    if (!state.currentId && state.tracks.length) {
      const first = tagStore.visible(state.tracks)[0] || state.tracks[0];
      playTrack(first.id);
    }
    else if (audio.paused) { eq.ensure(); audio.play().catch(() => {}); } else audio.pause();
    return;
  }
  if (event.target.closest('[data-action="player-prev"]')) { nextTrack(-1); return; }
  if (event.target.closest('[data-action="player-next"]')) { nextTrack(1); return; }
  if (event.target.closest('[data-action="player-shuffle"]')) { state.shuffle = !state.shuffle; bridge.persist(); renderNow(); return; }
  if (event.target.closest('[data-action="player-repeat"]')) {
    state.repeat = state.repeat === 'all' ? 'one' : state.repeat === 'one' ? 'off' : 'all';
    bridge.persist();
    renderNow();
    return;
  }
  const remove = event.target.closest('[data-action="track-remove"]');
  if (remove) {
    const id = remove.dataset.id;
    const track = state.tracks.find((t) => t.id === id);
    if (!track) return;
    const isBlob = String(track.url || '').startsWith('blob:');
    if (!isBlob) {
      const ok = window.hxConfirm
        ? await window.hxConfirm(`Xoá bài “${track.name}” khỏi thư viện nhạc? Tệp MP3 sẽ bị xoá.`, { title: 'Xoá bài hát', confirmLabel: 'Xoá' })
        : confirm(`Xoá bài “${track.name}” khỏi thư viện nhạc?`);
      if (!ok) return;
      try {
        const token = await getCsrfToken();
        const res = await fetch('/api/music/tracks', {
          method: 'DELETE',
          credentials: 'same-origin',
          headers: { 'Content-Type': 'application/json', RequestVerificationToken: token },
          body: JSON.stringify({ fileName: id })
        });
        const data = await res.json().catch(() => null);
        if (!res.ok) throw new Error(data?.error || `Lỗi ${res.status}`);
        window.hxToast?.(`Đã xoá “${track.name}”.`);
      } catch (err) {
        window.hxToast?.(err.message, 'error');
        return;
      }
    }
    const idx = state.tracks.findIndex((t) => t.id === id);
    if (idx === -1) return;
    state.tracks.splice(idx, 1);
    if (state.currentId === id) {
      audio.pause();
      audio.removeAttribute('src');
      state.currentId = null;
    }
    renderAll();
    bridge.persist();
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
    eq.setVolume(state.volume);
  }
});

clearBtn?.addEventListener('click', async () => {
  if (!state.tracks.length) return;
  const ok = window.hxConfirm
    ? await window.hxConfirm('Xoá toàn bộ danh sách phát và các tệp MP3 trong thư viện nhạc?', { title: 'Xoá tất cả nhạc', confirmLabel: 'Xoá tất cả' })
    : confirm('Xoá toàn bộ danh sách phát và các tệp MP3 trong thư viện nhạc?');
  if (!ok) return;
  if (state.tracks.some((t) => !String(t.url || '').startsWith('blob:'))) {
    try {
      const token = await getCsrfToken();
      const res = await fetch('/api/music/tracks', {
        method: 'DELETE',
        credentials: 'same-origin',
        headers: { 'Content-Type': 'application/json', RequestVerificationToken: token },
        body: JSON.stringify({ all: true })
      });
      const data = await res.json().catch(() => null);
      if (!res.ok) throw new Error(data?.error || `Lỗi ${res.status}`);
    } catch (err) {
      window.hxToast?.(err.message, 'error');
      return;
    }
  }
  audio.pause();
  audio.removeAttribute('src');
  state.currentId = null;
  state.tracks = [];
  renderAll();
  bridge.persist();
});

restorePlayback({
  saved,
  tracks: state.tracks,
  state,
  audio,
  beforePlay: () => eq.ensure()
});
bridge.syncMedia();
renderAll();
resumeRunningJobs();
refreshTracks();
document.addEventListener('visibilitychange', () => { if (document.visibilityState === 'visible') refreshTracks(); });
window.addEventListener('pageshow', (event) => { if (event.persisted) refreshTracks(); });
