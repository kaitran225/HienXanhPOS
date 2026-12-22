import {
  musicAudio as audio,
  loadPlaybackState,
  restorePlayback,
  createPlaybackBridge,
  isPlayableTrack
} from './player.js';
import { createMusicEq } from '../pages/music/eq.js';

export function initMusicDock() {
  if (!document.body || document.querySelector('#music-now') || document.querySelector('#music-dock')) return;
  const saved = loadPlaybackState();
  if (!saved || !saved.track || !saved.track.url || !isPlayableTrack(saved.track)) return;

  const tracks = saved.tracks.length ? saved.tracks.slice() : [saved.track];
  if (!tracks.some((t) => t.id === saved.track.id)) tracks.push(saved.track);
  const state = {
    tracks,
    currentId: saved.track.id,
    volume: saved.volume,
    shuffle: saved.shuffle,
    repeat: saved.repeat
  };
  function currentTrack() {
    return state.tracks.find((t) => t.id === state.currentId) || state.tracks[0] || null;
  }

  const dock = document.createElement('div');
  dock.id = 'music-dock';
  dock.className = 'music-dock';
  dock.setAttribute('role', 'region');
  dock.setAttribute('aria-label', 'Trình phát nhạc');
  dock.innerHTML = `<div class="music-dock-inner">
      <button type="button" class="music-dock-info" data-dock-action="open" aria-label="Mở trang nhạc">
        <span class="music-dock-art" aria-hidden="true"><svg class="icon" aria-hidden="true"><use href="#i-music"></use></svg></span>
        <span class="music-dock-meta"><strong data-dock-title></strong><span data-dock-sub></span></span>
      </button>
      <div class="music-dock-controls">
        <button type="button" class="icon-btn" data-dock-action="prev" aria-label="Bài trước"><svg class="icon icon-sm" aria-hidden="true"><use href="#i-prev"></use></svg></button>
        <button type="button" class="music-play-btn" data-dock-action="toggle" aria-label="Phát hoặc tạm dừng"></button>
        <button type="button" class="icon-btn" data-dock-action="next" aria-label="Bài sau"><svg class="icon icon-sm" aria-hidden="true"><use href="#i-next"></use></svg></button>
      </div>
    </div>
    <div class="music-dock-progress"><span data-dock-progress></span></div>`;
  document.body.appendChild(dock);
  document.body.classList.add('has-player');

  const titleEl = dock.querySelector('[data-dock-title]');
  const subEl = dock.querySelector('[data-dock-sub]');
  const toggleBtn = dock.querySelector('[data-dock-action="toggle"]');
  const progressEl = dock.querySelector('[data-dock-progress]');
  const eq = createMusicEq({ audio });
  eq.setVolume(state.volume);
  let pendingResume = false;

  const bridge = createPlaybackBridge({
    audio,
    snapshot: () => ({
      tracks: state.tracks,
      track: currentTrack(),
      volume: state.volume,
      shuffle: state.shuffle,
      repeat: state.repeat
    }),
    beforePlay: () => eq.ensure(),
    onPrev: () => nextTrack(-1),
    onNext: () => nextTrack(1)
  });

  function renderDock() {
    const track = currentTrack();
    if (!track) return;
    const playing = !audio.paused && !audio.ended;
    if (titleEl) titleEl.textContent = track.name;
    if (subEl) subEl.textContent = playing ? 'Đang phát' : 'Tạm dừng';
    if (toggleBtn) {
      toggleBtn.innerHTML = `<svg class="icon" aria-hidden="true"><use href="#i-${playing ? 'pause' : 'play'}"></use></svg>`;
      toggleBtn.setAttribute('aria-label', playing ? 'Tạm dừng' : 'Phát');
    }
    if (progressEl) {
      const dur = Number.isFinite(audio.duration) && audio.duration > 0 ? audio.duration : (track.duration || 0);
      const pct = dur > 0 ? Math.min(100, Math.max(0, (audio.currentTime / dur) * 100)) : 0;
      progressEl.style.width = `${pct}%`;
    }
  }

  function playNow() {
    pendingResume = false;
    eq.ensure();
    const promise = audio.play();
    if (promise && typeof promise.catch === 'function') promise.catch(() => { pendingResume = true; renderDock(); });
  }

  function playTrack(id) {
    const track = state.tracks.find((t) => t.id === id);
    if (!track) return;
    state.currentId = track.id;
    audio.src = track.url;
    audio.volume = state.volume;
    eq.ensure();
    playNow();
    bridge.persist();
    renderDock();
  }

  function nextTrack(direction, auto = false) {
    if (!state.tracks.length) return;
    if (state.shuffle && state.tracks.length > 1) {
      let idx = state.tracks.findIndex((t) => t.id === state.currentId);
      let next = idx;
      while (next === idx) next = Math.floor(Math.random() * state.tracks.length);
      playTrack(state.tracks[next].id);
      return;
    }
    const idx = state.tracks.findIndex((t) => t.id === state.currentId);
    if (auto && state.repeat === 'off' && idx >= state.tracks.length - 1) {
      audio.pause();
      return;
    }
    const next = (idx + direction + state.tracks.length) % state.tracks.length;
    playTrack(state.tracks[next].id);
  }

  dock.addEventListener('click', (event) => {
    const action = event.target.closest('[data-dock-action]')?.dataset.dockAction;
    if (action === 'toggle') {
      if (audio.paused) playNow(); else audio.pause();
    } else if (action === 'prev') {
      nextTrack(-1);
    } else if (action === 'next') {
      nextTrack(1);
    } else if (action === 'open') {
      bridge.persist();
      window.location.href = '/music';
    }
  });

  audio.addEventListener('loadedmetadata', renderDock);
  audio.addEventListener('play', () => { pendingResume = false; renderDock(); });
  audio.addEventListener('pause', renderDock);
  audio.addEventListener('seeked', renderDock);
  audio.addEventListener('timeupdate', renderDock);
  audio.addEventListener('ended', () => {
    if (state.repeat === 'one') {
      audio.currentTime = 0;
      playNow();
      return;
    }
    if (state.repeat === 'off' && !state.shuffle) {
      const idx = state.tracks.findIndex((t) => t.id === state.currentId);
      if (idx >= state.tracks.length - 1) { renderDock(); return; }
    }
    nextTrack(1, true);
  });

  const kick = (event) => {
    if (!pendingResume || audio.paused === false) return;
    if (event.target?.closest?.('[data-dock-action]')) return;
    playNow();
  };
  ['pointerdown', 'keydown', 'touchstart'].forEach((ev) => document.addEventListener(ev, kick, { passive: true }));

  restorePlayback({
    saved,
    tracks: state.tracks,
    state,
    audio,
    beforePlay: () => eq.ensure(),
    onBlocked: () => { pendingResume = true; renderDock(); }
  });
  bridge.syncMedia();
  renderDock();
}
