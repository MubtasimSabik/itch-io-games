/**
 * Music and sound effects, with the Web Audio API.
 *
 * - Music: the original's three tracks (calm, tense, danger). Like the
 *   original, the track follows the water: it switches when the surface
 *   passes two heights, with a short crossfade.
 * - Sound effects: made in code from oscillators and noise, so there are no
 *   sound files and nothing to license. Each one is a few lines below.
 * - Browsers only allow sound after the player taps something, so the
 *   context starts suspended and unlock() is called from button handlers.
 */

export type MusicTrack = 'calm' | 'tense' | 'danger';
export type Sound =
  | 'caught'
  | 'landed'
  | 'pour'
  | 'partnerPour'
  | 'fullLeaf'
  | 'waterRose'
  | 'drowned'
  | 'countdown'
  | 'go'
  | 'jump';

const TRACKS: MusicTrack[] = ['calm', 'tense', 'danger'];
const MUSIC_VOLUME = 0.45;
const SFX_VOLUME = 0.6;
const CROSSFADE_S = 0.5; // the original faded out and in over 0.5 s each
const MUTED_KEY = 'flood:muted';

// Water heights where the music changes (the original's mid and danger thresholds).
const TENSE_FROM_Y = -3.28;
const DANGER_FROM_Y = -1.29;

/** Which track fits the water: calm until it rises past the thresholds. */
export function trackForWater(surfaceY: number | null): MusicTrack {
  if (surfaceY === null) return 'calm';
  if (surfaceY >= DANGER_FROM_Y) return 'danger';
  if (surfaceY >= TENSE_FROM_Y) return 'tense';
  return 'calm';
}

class GameAudio {
  private readonly context = new AudioContext();
  private readonly master = this.context.createGain();
  private readonly musicBus = this.context.createGain();
  private readonly sfxBus = this.context.createGain();
  private readonly buffers = new Map<MusicTrack, AudioBuffer>();
  private readonly trackGains = new Map<MusicTrack, GainNode>();
  private noise: AudioBuffer | null = null;
  private current: MusicTrack | null = null;
  private musicStarted = false;
  private wanted: MusicTrack | null = null;
  private unlocked = false;

  muted = localStorage.getItem(MUTED_KEY) === '1';

  constructor() {
    this.musicBus.gain.value = MUSIC_VOLUME;
    this.sfxBus.gain.value = SFX_VOLUME;
    this.musicBus.connect(this.master);
    this.sfxBus.connect(this.master);
    this.master.connect(this.context.destination);
    this.master.gain.value = this.muted ? 0 : 1;

    // A phone that locks or switches apps shouldn't keep playing.
    document.addEventListener('visibilitychange', () => {
      if (document.hidden) void this.context.suspend();
      else if (this.unlocked) void this.context.resume();
    });
  }

  /** Call from a tap or click handler: browsers only start audio after a user gesture. */
  unlock(): void {
    this.unlocked = true;
    void this.context.resume();
    if (!this.musicStarted && this.buffers.size === TRACKS.length) this.startMusic();
  }

  /** Downloads and decodes the music. Safe to call before unlock(). */
  async load(): Promise<void> {
    const base = import.meta.env.BASE_URL;
    await Promise.all(
      TRACKS.map(async (track) => {
        const response = await fetch(`${base}audio/${track}.mp3`);
        this.buffers.set(track, await this.context.decodeAudioData(await response.arrayBuffer()));
      }),
    );
    this.noise = makeNoise(this.context);
    if (this.unlocked) this.startMusic();
  }

  setMuted(muted: boolean): void {
    this.muted = muted;
    localStorage.setItem(MUTED_KEY, muted ? '1' : '0');
    this.master.gain.setTargetAtTime(muted ? 0 : 1, this.context.currentTime, 0.05);
  }

  /** Switches the music, crossfading. Does nothing if that track is already playing. */
  playMusic(track: MusicTrack): void {
    this.wanted = track;
    if (!this.musicStarted || track === this.current) return;
    const now = this.context.currentTime;
    for (const [name, gain] of this.trackGains) {
      gain.gain.cancelScheduledValues(now);
      gain.gain.setValueAtTime(gain.gain.value, now);
      gain.gain.linearRampToValueAtTime(name === track ? 1 : 0, now + CROSSFADE_S);
    }
    this.current = track;
  }

  /**
   * All three tracks loop from the start, silent except the current one, so
   * a switch only moves volumes and never has to restart a track.
   */
  private startMusic(): void {
    this.musicStarted = true;
    const start = this.context.currentTime + 0.05;
    for (const track of TRACKS) {
      const buffer = this.buffers.get(track);
      if (!buffer) continue;
      const source = this.context.createBufferSource();
      source.buffer = buffer;
      source.loop = true;
      const gain = this.context.createGain();
      gain.gain.value = 0;
      source.connect(gain).connect(this.musicBus);
      source.start(start);
      this.trackGains.set(track, gain);
    }
    this.current = null;
    this.playMusic(this.wanted ?? 'calm');
  }

  /** Plays a sound effect. Each is a tiny synth patch. */
  play(sound: Sound, pitch = 1): void {
    if (!this.unlocked || this.context.state !== 'running') return;
    const t = this.context.currentTime;
    switch (sound) {
      case 'caught': // a bright plink, higher as the leaf fills
        this.tone('sine', 700 * pitch, 1100 * pitch, t, 0.12, 0.35);
        break;
      case 'landed': // a soft splat
        this.noiseBurst(t, 0.12, 1800, 0.25);
        break;
      case 'pour': // a gurgle pouring down
        this.noiseBurst(t, 0.45, 900, 0.3);
        this.tone('triangle', 500, 180, t, 0.4, 0.25);
        break;
      case 'partnerPour': // a friendly two-note chime
        this.tone('sine', 660, 660, t, 0.12, 0.3);
        this.tone('sine', 990, 990, t + 0.1, 0.18, 0.3);
        break;
      case 'fullLeaf': // a low buzz: empty me!
        this.tone('square', 160, 150, t, 0.18, 0.15);
        break;
      case 'waterRose': // a deep wash
        this.tone('sine', 120, 70, t, 0.6, 0.5);
        this.noiseBurst(t, 0.6, 400, 0.25);
        break;
      case 'drowned': // bubbles sinking
        for (let i = 0; i < 5; i++)
          this.tone('sine', 500 - i * 60, 300 - i * 40, t + i * 0.09, 0.08, 0.3);
        break;
      case 'countdown':
        this.tone('square', 440, 440, t, 0.1, 0.18);
        break;
      case 'go':
        this.tone('square', 880, 880, t, 0.25, 0.2);
        break;
      case 'jump':
        this.tone('triangle', 260, 520, t, 0.1, 0.15);
        break;
    }
  }

  /** An oscillator gliding from one pitch to another, with a quick fade-out. */
  private tone(
    type: OscillatorType,
    from: number,
    to: number,
    start: number,
    length: number,
    volume: number,
  ): void {
    const osc = this.context.createOscillator();
    osc.type = type;
    osc.frequency.setValueAtTime(from, start);
    osc.frequency.exponentialRampToValueAtTime(to, start + length);
    const gain = this.envelope(start, length, volume);
    osc.connect(gain);
    osc.start(start);
    osc.stop(start + length + 0.05);
  }

  /** A burst of filtered noise: splashes and water sounds. */
  private noiseBurst(start: number, length: number, cutoff: number, volume: number): void {
    if (!this.noise) return;
    const source = this.context.createBufferSource();
    source.buffer = this.noise;
    const filter = this.context.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.value = cutoff;
    source.connect(filter).connect(this.envelope(start, length, volume));
    source.start(start, Math.random() * 0.5);
    source.stop(start + length + 0.05);
  }

  /** A gain node that starts at `volume` and dies away over `length` seconds, into the SFX bus. */
  private envelope(start: number, length: number, volume: number): GainNode {
    const gain = this.context.createGain();
    gain.gain.setValueAtTime(0.0001, start);
    gain.gain.exponentialRampToValueAtTime(volume, start + 0.01);
    gain.gain.exponentialRampToValueAtTime(0.0001, start + length);
    gain.connect(this.sfxBus);
    return gain;
  }
}

/** One second of white noise, reused by every noisy sound. */
function makeNoise(context: AudioContext): AudioBuffer {
  const buffer = context.createBuffer(1, context.sampleRate, context.sampleRate);
  const data = buffer.getChannelData(0);
  for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1;
  return buffer;
}

/** The one audio player for the whole game. */
export const audio = new GameAudio();
