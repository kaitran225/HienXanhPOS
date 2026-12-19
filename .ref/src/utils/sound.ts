const SOUND_PREF_KEY = 'hien_xanh_sound_enabled';

let sharedCtx: AudioContext | null = null;

function getAudioContext(): AudioContext | null {
  try {
    const AudioCtx =
      window.AudioContext ||
      (window as unknown as { webkitAudioContext?: typeof AudioContext }).webkitAudioContext;
    if (!AudioCtx) return null;
    if (!sharedCtx || sharedCtx.state === 'closed') {
      sharedCtx = new AudioCtx();
    }
    if (sharedCtx.state === 'suspended') {
      sharedCtx.resume().catch(() => undefined);
    }
    return sharedCtx;
  } catch {
    return null;
  }
}

export function isSoundEnabled(): boolean {
  try {
    const saved = window.localStorage.getItem(SOUND_PREF_KEY);
    return saved === null ? true : saved === 'true';
  } catch {
    return true;
  }
}

export function setSoundEnabled(enabled: boolean): void {
  try {
    window.localStorage.setItem(SOUND_PREF_KEY, String(enabled));
  } catch {
    // Ignore storage errors
  }
}

/**
 * Plays a subtle tone using Web Audio with smooth fade-in/out to prevent clicks.
 */
function playTone(
  ctx: AudioContext,
  options: {
    type: OscillatorType;
    startFreq: number;
    endFreq?: number;
    startTime: number;
    duration: number;
    gainPeak: number;
  }
) {
  const { type, startFreq, endFreq, startTime, duration, gainPeak } = options;
  const osc = ctx.createOscillator();
  const gain = ctx.createGain();

  osc.type = type;
  osc.frequency.setValueAtTime(startFreq, startTime);
  if (endFreq && endFreq !== startFreq) {
    osc.frequency.exponentialRampToValueAtTime(endFreq, startTime + duration);
  }

  gain.gain.setValueAtTime(0.0001, startTime);
  gain.gain.linearRampToValueAtTime(gainPeak, startTime + 0.01);
  gain.gain.exponentialRampToValueAtTime(0.0001, startTime + duration);

  osc.connect(gain);
  gain.connect(ctx.destination);
  osc.start(startTime);
  osc.stop(startTime + duration + 0.02);
}

/** Subtle barcode scanner beep (crisp high chirp on hit, soft low buzz on miss). */
export function playScanBeep(success: boolean, forceEnabled?: boolean): void {
  if (!(forceEnabled ?? isSoundEnabled())) return;
  try {
    const ctx = getAudioContext();
    if (!ctx) return;
    const now = ctx.currentTime;
    if (success) {
      playTone(ctx, {
        type: 'sine',
        startFreq: 1180,
        endFreq: 1320,
        startTime: now,
        duration: 0.085,
        gainPeak: 0.065,
      });
    } else {
      playTone(ctx, {
        type: 'triangle',
        startFreq: 280,
        endFreq: 220,
        startTime: now,
        duration: 0.14,
        gainPeak: 0.055,
      });
    }
  } catch {
    // Fail silently if Web Audio is blocked
  }
}

/** Subtle two-note confirmation chime on successful POS order checkout. */
export function playCheckoutChime(): void {
  if (!isSoundEnabled()) return;
  try {
    const ctx = getAudioContext();
    if (!ctx) return;
    const now = ctx.currentTime;
    playTone(ctx, {
      type: 'sine',
      startFreq: 659.25, // E5
      startTime: now,
      duration: 0.18,
      gainPeak: 0.055,
    });
    playTone(ctx, {
      type: 'sine',
      startFreq: 987.77, // B5
      startTime: now + 0.085,
      duration: 0.28,
      gainPeak: 0.065,
    });
  } catch {
    // Fail silently if Web Audio is blocked
  }
}
