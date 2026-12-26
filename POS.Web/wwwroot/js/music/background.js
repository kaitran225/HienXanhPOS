import {
  musicAudio as audio,
  loadPlaybackState,
  restorePlayback,
  createPlaybackBridge,
  isPlayableTrack
} from './player.js';
import { createMusicEq } from '../pages/music/eq.js';

export function initMusicBackground() {
  if (!document.body || document.querySelector('#music-now')) return;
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

  const bento = document.querySelector('#music-bento');
  const titleEl = bento?.querySelector('[data-bento-title]');
  const subEl = bento?.querySelector('[data-bento-sub]');
  const controlsEl = bento?.querySelector('[data-bento-controls]');
  const toggleBtn = bento?.querySelector('[data-bento-action="toggle"]');
  const progressWrap = bento?.querySelector('[data-bento-progress-wrap]');
  const progressEl = bento?.querySelector('[data-bento-progress]');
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

  function render() {
    if (!bento) return;
    const track = currentTrack();
    if (!track) return;
    const playing = !audio.paused && !audio.ended;
    if (titleEl) titleEl.textContent = track.name;
    if (subEl) subEl.textContent = playing ? 'Đang phát' : 'Tạm dừng';
    if (controlsEl) controlsEl.hidden = false;
    if (progressWrap) progressWrap.hidden = false;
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
    if (promise && typeof promise.catch === 'function') promise.catch(() => { pendingResume = true; render(); });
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
    render();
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

  if (bento) {
    bento.addEventListener('click', (event) => {
      const action = event.target.closest('[data-bento-action]')?.dataset.bentoAction;
      if (action === 'toggle') {
        if (audio.paused) playNow(); else audio.pause();
      } else if (action === 'prev') {
        nextTrack(-1);
      } else if (action === 'next') {
        nextTrack(1);
      }
    });
  }

  audio.addEventListener('loadedmetadata', render);
  audio.addEventListener('play', () => { pendingResume = false; render(); });
  audio.addEventListener('pause', render);
  audio.addEventListener('seeked', render);
  audio.addEventListener('timeupdate', render);
  audio.addEventListener('ended', () => {
    if (state.repeat === 'one') {
      audio.currentTime = 0;
      playNow();
      return;
    }
    if (state.repeat === 'off' && !state.shuffle) {
      const idx = state.tracks.findIndex((t) => t.id === state.currentId);
      if (idx >= state.tracks.length - 1) { render(); return; }
    }
    nextTrack(1, true);
  });

  const kick = (event) => {
    if (!pendingResume || !audio.paused) return;
    if (event.target?.closest?.('[data-bento-action]')) return;
    playNow();
  };
  ['pointerdown', 'keydown', 'touchstart'].forEach((ev) => document.addEventListener(ev, kick, { passive: true }));

  const restored = restorePlayback({
    saved,
    tracks: state.tracks,
    state,
    audio,
    beforePlay: () => eq.ensure(),
    onBlocked: () => { pendingResume = true; render(); }
  });
  if (bento && restored) bento.hidden = false;
  bridge.syncMedia();
  render();
}
