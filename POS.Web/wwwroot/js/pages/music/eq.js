const BAND_COUNT = 20;
const STORAGE_KEY = 'hx-music-eq-v1';
const FREQUENCIES = Array.from(
  { length: BAND_COUNT },
  (_, i) => Math.round(25 * Math.pow(16000 / 25, i / (BAND_COUNT - 1)))
);
const LABEL_INDEXES = new Set([0, 4, 8, 12, 16, 19]);
const PRESETS = {
  flat: [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0],
  bass: [7, 7, 6, 6, 5, 4, 3, 2, 1, 0, 0, 0, -1, -1, -1, -2, -2, -2, -2, -2],
  vocal: [-3, -3, -2, -2, -1, 0, 0, 1, 2, 3, 4, 4, 4, 3, 3, 2, 1, 0, 0, 0],
  treble: [-3, -3, -2, -2, -1, -1, 0, 0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 5, 5]
};
const clampGain = (value) => Math.max(-12, Math.min(12, Math.round(Number(value) || 0)));
const formatFreq = (freq) => {
  if (freq < 1000) return String(freq);
  const k = freq / 1000;
  return `${k >= 10 ? Math.round(k) : k.toFixed(1).replace(/\.0$/, '')}k`;
};

export function createMusicEq({ audio }) {
  const section = document.querySelector('#music-eq');
  const bars = document.querySelector('#music-eq-bars');
  const toggle = document.querySelector('#music-eq-toggle');
  const readout = document.querySelector('#music-eq-readout');
  let ctx = null;
  let gainNode = null;
  let filters = [];
  let volume = 0.8;
  let gestureResumeBound = false;

  function resumeOnGesture() {
    if (gestureResumeBound) return;
    gestureResumeBound = true;
    const resume = () => { if (ctx && ctx.state === 'suspended') ctx.resume().catch(() => {}); };
    ['pointerdown', 'keydown', 'touchstart'].forEach((ev) => document.addEventListener(ev, resume, { passive: true }));
    document.addEventListener('visibilitychange', () => { if (!document.hidden) resume(); });
    window.addEventListener('pageshow', resume);
    audio.addEventListener('play', resume);
  }

  function loadState() {
    try {
      const parsed = JSON.parse(localStorage.getItem(STORAGE_KEY) || 'null');
      const gains = Array.from({ length: BAND_COUNT }, (_, i) => clampGain(parsed?.gains?.[i] ?? 0));
      return { enabled: Boolean(parsed?.enabled), gains };
    } catch {
      return { enabled: false, gains: Array(BAND_COUNT).fill(0) };
    }
  }
  const state = loadState();

  function persist() {
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify({ enabled: state.enabled, gains: state.gains }));
    } catch { /* ignore storage errors */ }
  }

  function applyFilters() {
    filters.forEach((node, i) => {
      node.gain.value = state.enabled ? state.gains[i] : 0;
    });
    if (gainNode) gainNode.gain.value = volume;
  }

  function ensure() {
    if (!ctx) {
      if (!state.enabled) return;
      try {
        const Ctor = window.AudioContext || window.webkitAudioContext;
        if (!Ctor) return;
        ctx = new Ctor();
        const source = ctx.createMediaElementSource(audio);
        let prev = source;
        filters = FREQUENCIES.map((freq) => {
          const node = ctx.createBiquadFilter();
          node.type = 'peaking';
          node.frequency.value = freq;
          node.Q.value = 1.2;
          node.gain.value = 0;
          prev.connect(node);
          prev = node;
          return node;
        });
        gainNode = ctx.createGain();
        gainNode.gain.value = volume;
        prev.connect(gainNode);
        gainNode.connect(ctx.destination);
        // HTMLMediaElement volume can still be applied upstream; keep it at 1 and use our gain node.
        audio.volume = 1;
        resumeOnGesture();
      } catch {
        ctx = null;
        gainNode = null;
        filters = [];
        return;
      }
    }
    if (ctx.state === 'suspended') {
      ctx.resume().catch(() => {});
      resumeOnGesture();
    }
    applyFilters();
  }

  function setVolume(value) {
    volume = Math.max(0, Math.min(1, Number(value) || 0));
    if (ctx && gainNode) {
      gainNode.gain.value = volume;
      audio.volume = 1;
    } else {
      audio.volume = volume;
    }
  }

  function setReadout(index) {
    if (!readout || index == null) return;
    const gain = state.gains[index];
    readout.textContent = `${formatFreq(FREQUENCIES[index])} Hz · ${gain > 0 ? '+' : ''}${gain} dB`;
  }

  function renderBars() {
    if (!bars) return;
    bars.innerHTML = FREQUENCIES.map((freq, i) => `<label class="music-eq-band" title="${formatFreq(freq)} Hz">
        <input type="range" min="-12" max="12" step="1" value="${state.gains[i]}" data-eq-band="${i}" aria-label="Dải ${formatFreq(freq)} Hz">
        <span class="music-eq-label" aria-hidden="true">${LABEL_INDEXES.has(i) ? formatFreq(freq) : ''}</span>
      </label>`).join('');
  }

  function updateControls() {
    if (section) section.classList.toggle('is-on', state.enabled);
    if (toggle) {
      toggle.classList.toggle('active', state.enabled);
      toggle.setAttribute('aria-pressed', state.enabled ? 'true' : 'false');
      toggle.textContent = state.enabled ? 'Tắt EQ' : 'Bật EQ';
    }
  }

  bars?.addEventListener('input', (event) => {
    const input = event.target.closest('[data-eq-band]');
    if (!input) return;
    const index = Number(input.dataset.eqBand);
    if (!Number.isInteger(index) || index < 0 || index >= BAND_COUNT) return;
    state.gains[index] = clampGain(input.value);
    applyFilters();
    persist();
    setReadout(index);
  });

  toggle?.addEventListener('click', () => {
    state.enabled = !state.enabled;
    ensure();
    updateControls();
    persist();
    if (readout) readout.textContent = state.enabled ? 'EQ đang bật · kéo các thanh để chỉnh âm.' : 'EQ đang tắt · âm thanh phát ở dạng gốc.';
  });

  document.querySelectorAll('[data-eq-preset]').forEach((button) => {
    button.addEventListener('click', () => {
      const preset = PRESETS[button.dataset.eqPreset];
      if (!preset) return;
      state.gains = preset.slice();
      state.enabled = true;
      ensure();
      renderBars();
      updateControls();
      persist();
      if (readout) readout.textContent = `Đã áp dụng: ${button.textContent.trim()}`;
    });
  });

  renderBars();
  updateControls();

  return { ensure, setVolume, applyFilters };
}
