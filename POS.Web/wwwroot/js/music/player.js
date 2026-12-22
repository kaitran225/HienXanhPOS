export const musicAudio = window.__hxMusicAudio || new Audio();
if (!window.__hxMusicAudio) {
  musicAudio.preload = 'metadata';
  musicAudio.setAttribute('playsinline', '');
  musicAudio.setAttribute('webkit-playsinline', '');
  musicAudio.setAttribute('x-webkit-airplay', 'allow');
  window.__hxMusicAudio = musicAudio;
}
try { if (navigator.audioSession) navigator.audioSession.type = 'playback'; } catch { /* ignore */ }

const STORAGE_KEY = 'hx-music-playback-v1';
let lastMetaId = null;

function normalizeTrack(raw) {
  if (!raw || typeof raw.id !== 'string' || typeof raw.url !== 'string') return null;
  if (!raw.id || !raw.url || raw.url.startsWith('blob:')) return null;
  return {
    id: raw.id,
    name: String(raw.name || raw.id),
    url: raw.url,
    isLocal: Boolean(raw.isLocal),
    duration: Number(raw.duration) > 0 ? Number(raw.duration) : 0
  };
}

export function isPlayableTrack(track) {
  return Boolean(track && typeof track.url === 'string' && !track.url.startsWith('blob:'));
}

export function loadPlaybackState() {
  try {
    const parsed = JSON.parse(localStorage.getItem(STORAGE_KEY) || 'null');
    if (!parsed || typeof parsed !== 'object') return null;
    const track = normalizeTrack(parsed.track);
    const tracks = Array.isArray(parsed.tracks) ? parsed.tracks.map(normalizeTrack).filter(Boolean) : [];
    if (track && !tracks.some((t) => t.id === track.id)) tracks.push(track);
    const volume = Number(parsed.volume);
    return {
      track,
      tracks,
      position: Math.max(0, Number(parsed.position) || 0),
      playing: Boolean(parsed.playing),
      volume: Number.isFinite(volume) ? Math.min(1, Math.max(0, volume)) : 0.8,
      shuffle: Boolean(parsed.shuffle),
      repeat: ['all', 'one', 'off'].includes(parsed.repeat) ? parsed.repeat : 'all'
    };
  } catch {
    return null;
  }
}

export function savePlayback({ audio, tracks, track, volume, shuffle, repeat }) {
  const list = (tracks || []).map(normalizeTrack).filter(Boolean);
  const current = normalizeTrack(track);
  if (current && !list.some((t) => t.id === current.id)) list.push(current);
  const payload = {
    track: current,
    tracks: list,
    position: current && audio && Number.isFinite(audio.currentTime) ? Math.max(0, audio.currentTime) : 0,
    playing: Boolean(current && audio && !audio.paused && !audio.ended),
    volume: Math.min(1, Math.max(0, Number(volume) || 0)),
    shuffle: Boolean(shuffle),
    repeat: ['all', 'one', 'off'].includes(repeat) ? repeat : 'all',
    updatedAt: Date.now()
  };
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(payload));
    if (current) localStorage.setItem('hx-music-current', current.id);
  } catch { /* storage unavailable */ }
  return payload;
}

export function restorePlayback({ saved, tracks, state, audio, beforePlay, onBlocked }) {
  if (!saved || !saved.track || !saved.track.url) return null;
  const track = (tracks || []).find((t) => t.id === saved.track.id) || (tracks || []).find((t) => t.url === saved.track.url);
  if (!track || !isPlayableTrack(track)) return null;
  state.currentId = track.id;
  const boot = window.__hxMusicBoot;
  const booted = Boolean(boot && boot.url === track.url && window.__hxMusicAudio === audio);
  if (booted) {
    if (saved.playing) {
      beforePlay?.();
      if (audio.paused) {
        const bootPromise = audio.play();
        if (bootPromise && typeof bootPromise.catch === 'function') bootPromise.catch(() => onBlocked?.());
      }
    }
    return track;
  }
  audio.src = track.url;
  audio.volume = saved.volume;
  const position = Math.max(0, Number(saved.position) || 0);
  if (position > 0) {
    const seek = () => { try { audio.currentTime = position; } catch { /* ignore seek errors */ } };
    audio.addEventListener('loadedmetadata', seek, { once: true });
    try { audio.currentTime = position; } catch { /* ignore seek errors */ }
  }
  if (saved.playing) {
    beforePlay?.();
    const promise = audio.play();
    if (promise && typeof promise.catch === 'function') promise.catch(() => onBlocked?.());
  }
  return track;
}

export function updateMediaMetadata(track, audio) {
  if (!('mediaSession' in navigator)) return;
  try {
    if (!track) {
      navigator.mediaSession.metadata = null;
      return;
    }
    if (lastMetaId !== track.id) {
      lastMetaId = track.id;
      navigator.mediaSession.metadata = new MediaMetadata({
        title: track.name || track.id,
        artist: 'Thư viện nhạc Hiên Xanh',
        album: 'Hiên Xanh POS'
      });
    }
    const dur = audio && Number.isFinite(audio.duration) && audio.duration > 0 ? audio.duration : 0;
    if (dur > 0 && typeof navigator.mediaSession.setPositionState === 'function') {
      try {
        navigator.mediaSession.setPositionState({
          duration: dur,
          playbackRate: audio.playbackRate || 1,
          position: Math.min(Math.max(0, audio.currentTime || 0), dur)
        });
      } catch { /* ignore */ }
    }
  } catch { /* ignore */ }
}

export function setMediaSessionState(playing) {
  if (!('mediaSession' in navigator)) return;
  try { navigator.mediaSession.playbackState = playing ? 'playing' : 'paused'; } catch { /* ignore */ }
}

function bindMediaSession({ onPlay, onPause, onPrev, onNext, onSeek }) {
  if (!('mediaSession' in navigator)) return;
  const safe = (action, handler) => { try { navigator.mediaSession.setActionHandler(action, handler); } catch { /* ignore */ } };
  const clampSeek = (value) => {
    const dur = Number.isFinite(musicAudio.duration) && musicAudio.duration > 0 ? musicAudio.duration : Number.MAX_SAFE_INTEGER;
    return Math.min(Math.max(0, Number(value) || 0), dur);
  };
  safe('play', onPlay);
  safe('pause', onPause);
  safe('previoustrack', onPrev);
  safe('nexttrack', onNext);
  safe('seekto', (details) => onSeek?.(clampSeek(details?.seekTime)));
  safe('seekbackward', (details) => onSeek?.(clampSeek(musicAudio.currentTime - (Number(details?.seekOffset) || 10))));
  safe('seekforward', (details) => onSeek?.(clampSeek(musicAudio.currentTime + (Number(details?.seekOffset) || 10))));
  safe('stop', onPause);
}

export function createPlaybackBridge({ audio, snapshot, beforePlay, onPrev, onNext }) {
  let lastSave = 0;
  const persist = () => {
    const current = snapshot();
    return savePlayback({ audio, ...current });
  };
  const syncMedia = () => {
    const current = snapshot();
    updateMediaMetadata(current.track, audio);
    setMediaSessionState(Boolean(current.track && !audio.paused && !audio.ended));
  };
  const onAudioEvent = () => {
    persist();
    syncMedia();
  };
  audio.addEventListener('play', onAudioEvent);
  audio.addEventListener('pause', onAudioEvent);
  audio.addEventListener('ended', onAudioEvent);
  audio.addEventListener('loadedmetadata', onAudioEvent);
  audio.addEventListener('seeked', onAudioEvent);
  audio.addEventListener('volumechange', persist);
  audio.addEventListener('timeupdate', () => {
    const now = Date.now();
    if (now - lastSave < 1000) return;
    lastSave = now;
    persist();
    updateMediaMetadata(snapshot().track, audio);
  });
  const persistOnLeave = () => persist();
  window.addEventListener('pagehide', persistOnLeave);
  window.addEventListener('beforeunload', persistOnLeave);
  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'hidden') persistOnLeave();
  });
  bindMediaSession({
    onPlay: () => { beforePlay?.(); audio.play().catch(() => {}); },
    onPause: () => audio.pause(),
    onPrev: onPrev || (() => {}),
    onNext: onNext || (() => {}),
    onSeek: (time) => { try { audio.currentTime = time; } catch { /* ignore */ } }
  });
  return { persist, syncMedia };
}
