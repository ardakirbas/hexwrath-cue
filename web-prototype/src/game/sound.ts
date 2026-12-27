import type { EssenceId, SpellFormId } from './data';

/**
 * Harici ses dosyası gerektirmeyen prosedürel Web Audio API motoru.
 * Kıyamet Güllesi için ağır bass gümleme, Sessiz Mızrak için cam/kristal çıtlaması,
 * Parry için metalik çan ve duvar çarpması için tok taş sesi üretir.
 */
export class SoundEngine {
  private ctx: AudioContext | null = null;
  private noiseBuffer: AudioBuffer | null = null;

  unlock(): void {
    if (!this.ctx) {
      const AudioCtx = window.AudioContext || (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext;
      if (!AudioCtx) return;
      this.ctx = new AudioCtx();
      this.createNoiseBuffer();
    }
    if (this.ctx.state === 'suspended') {
      void this.ctx.resume();
    }
  }

  private createNoiseBuffer(): void {
    if (!this.ctx) return;
    const len = this.ctx.sampleRate * 0.5;
    const buffer = this.ctx.createBuffer(1, len, this.ctx.sampleRate);
    const data = buffer.getChannelData(0);
    for (let i = 0; i < len; i++) {
      data[i] = Math.random() * 2 - 1;
    }
    this.noiseBuffer = buffer;
  }

  playCast(essence: EssenceId, form: SpellFormId): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const now = this.ctx.currentTime;

    if (essence === 'frost' && form === 'thinSpear') {
      // Sessiz, keskin kristal çıtlaması
      const osc = this.ctx.createOscillator();
      const gain = this.ctx.createGain();
      osc.type = 'triangle';
      osc.frequency.setValueAtTime(1400, now);
      osc.frequency.exponentialRampToValueAtTime(340, now + 0.14);
      gain.gain.setValueAtTime(0.09, now);
      gain.gain.exponentialRampToValueAtTime(0.001, now + 0.16);
      osc.connect(gain).connect(this.ctx.destination);
      osc.start(now);
      osc.stop(now + 0.17);
      return;
    }

    if (form === 'heavyFist') {
      this.playSubThump(130, 38, 0.22, 0.28);
      this.playFilteredNoise(600, 0.12, 0.18);
      return;
    }

    if (essence === 'fire') {
      this.playSubThump(165, 34, 0.34, 0.32);
      this.playFilteredNoise(420, 0.26, 0.2);
      return;
    }

    if (essence === 'void') {
      const osc = this.ctx.createOscillator();
      const gain = this.ctx.createGain();
      osc.type = 'sawtooth';
      osc.frequency.setValueAtTime(190, now);
      osc.frequency.exponentialRampToValueAtTime(48, now + 0.28);
      const filter = this.ctx.createBiquadFilter();
      filter.type = 'lowpass';
      filter.frequency.setValueAtTime(520, now);
      gain.gain.setValueAtTime(0.14, now);
      gain.gain.exponentialRampToValueAtTime(0.001, now + 0.3);
      osc.connect(filter).connect(gain).connect(this.ctx.destination);
      osc.start(now);
      osc.stop(now + 0.31);
      return;
    }

    // Default frost/other
    this.playSubThump(260, 80, 0.2, 0.16);
    this.playFilteredNoise(1800, 0.12, 0.08);
  }

  playImpact(strength = 1): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const s = Math.min(1.6, Math.max(0.35, strength));
    this.playSubThump(110 * s, 28, 0.18, 0.2 * s);
    this.playFilteredNoise(500, 0.1, 0.12 * s);
  }

  playWallSlam(intensity = 1): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const s = Math.min(1.5, Math.max(0.4, intensity));
    this.playSubThump(92, 24, 0.24, 0.26 * s);
    this.playFilteredNoise(280, 0.18, 0.2 * s);
  }

  playThermalShock(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const now = this.ctx.currentTime;
    // Deep boom + high glass shatter
    this.playSubThump(140, 22, 0.52, 0.4);
    this.playFilteredNoise(2800, 0.32, 0.26);
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'square';
    osc.frequency.setValueAtTime(1900, now);
    osc.frequency.exponentialRampToValueAtTime(160, now + 0.26);
    gain.gain.setValueAtTime(0.08, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.28);
    osc.connect(gain).connect(this.ctx.destination);
    osc.start(now);
    osc.stop(now + 0.29);
  }

  playParry(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const now = this.ctx.currentTime;
    const freqs = [520, 780, 1180];
    freqs.forEach((f, i) => {
      if (!this.ctx) return;
      const osc = this.ctx.createOscillator();
      const gain = this.ctx.createGain();
      osc.type = 'triangle';
      osc.frequency.setValueAtTime(f, now);
      osc.frequency.exponentialRampToValueAtTime(f * 0.92, now + 0.42);
      gain.gain.setValueAtTime(0.11 / (i + 1), now);
      gain.gain.exponentialRampToValueAtTime(0.001, now + 0.45);
      osc.connect(gain).connect(this.ctx.destination);
      osc.start(now);
      osc.stop(now + 0.46);
    });
    this.playSubThump(150, 42, 0.22, 0.25);
  }

  playBash(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.playSubThump(120, 32, 0.24, 0.26);
    this.playFilteredNoise(460, 0.16, 0.18);
  }

  playGrab(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.playSubThump(180, 260, 0.1, 0.1);
  }

  playThrow(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.playFilteredNoise(780, 0.16, 0.16);
    this.playSubThump(160, 52, 0.16, 0.18);
  }

  playRoomClear(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const now = this.ctx.currentTime;
    [220, 277, 330].forEach((f, i) => {
      if (!this.ctx) return;
      const osc = this.ctx.createOscillator();
      const gain = this.ctx.createGain();
      osc.type = 'triangle';
      osc.frequency.setValueAtTime(f, now + i * 0.08);
      gain.gain.setValueAtTime(0.09, now + i * 0.08);
      gain.gain.exponentialRampToValueAtTime(0.001, now + i * 0.08 + 0.7);
      osc.connect(gain).connect(this.ctx.destination);
      osc.start(now + i * 0.08);
      osc.stop(now + i * 0.08 + 0.72);
    });
  }

  /** Muhafız yer sarsıntısı: derin gümleme + taş uğultusu. */
  playBossSlam(intensity = 1): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const s = Math.min(1.6, Math.max(0.5, intensity));
    this.playSubThump(86, 20, 0.5, 0.42 * s);
    this.playFilteredNoise(240, 0.34, 0.28 * s);
    this.playSubThump(140, 46, 0.16, 0.16 * s);
  }

  /** Zırh plakası kırılması: metalik çatlama + parça sesi. */
  playArmorBreak(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const now = this.ctx.currentTime;
    [920, 1380, 640].forEach((f, i) => {
      if (!this.ctx) return;
      const osc = this.ctx.createOscillator();
      const gain = this.ctx.createGain();
      osc.type = i === 2 ? 'square' : 'triangle';
      osc.frequency.setValueAtTime(f, now + i * 0.03);
      osc.frequency.exponentialRampToValueAtTime(f * 0.55, now + i * 0.03 + 0.22);
      gain.gain.setValueAtTime(0.09 / (i + 1), now + i * 0.03);
      gain.gain.exponentialRampToValueAtTime(0.001, now + i * 0.03 + 0.24);
      osc.connect(gain).connect(this.ctx.destination);
      osc.start(now + i * 0.03);
      osc.stop(now + i * 0.03 + 0.26);
    });
    this.playFilteredNoise(3200, 0.16, 0.16);
    this.playSubThump(120, 38, 0.24, 0.22);
  }

  /** Kapı açılırken ağır taş sürtünmesi + yükselen portal tonu. */
  playDoorOpen(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const now = this.ctx.currentTime;
    this.playFilteredNoise(420, 0.7, 0.14);
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(110, now);
    osc.frequency.exponentialRampToValueAtTime(330, now + 0.55);
    gain.gain.setValueAtTime(0.001, now);
    gain.gain.linearRampToValueAtTime(0.08, now + 0.2);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.75);
    osc.connect(gain).connect(this.ctx.destination);
    osc.start(now);
    osc.stop(now + 0.78);
  }

  /** Sunak etkileşimi: yükselen koro benzeri arpej. */
  playAltar(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const now = this.ctx.currentTime;
    [330, 415, 494, 660].forEach((f, i) => {
      if (!this.ctx) return;
      const osc = this.ctx.createOscillator();
      const gain = this.ctx.createGain();
      osc.type = 'sine';
      osc.frequency.setValueAtTime(f, now + i * 0.09);
      gain.gain.setValueAtTime(0.001, now + i * 0.09);
      gain.gain.linearRampToValueAtTime(0.075, now + i * 0.09 + 0.04);
      gain.gain.exponentialRampToValueAtTime(0.001, now + i * 0.09 + 0.6);
      osc.connect(gain).connect(this.ctx.destination);
      osc.start(now + i * 0.09);
      osc.stop(now + i * 0.09 + 0.62);
    });
  }

  /** Kor toplama / satın alma tıngırtısı. */
  playEmber(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'triangle';
    osc.frequency.setValueAtTime(880, now);
    osc.frequency.exponentialRampToValueAtTime(1320, now + 0.08);
    gain.gain.setValueAtTime(0.06, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.14);
    osc.connect(gain).connect(this.ctx.destination);
    osc.start(now);
    osc.stop(now + 0.16);
  }

  private playSubThump(startFreq: number, endFreq: number, duration: number, volume: number): void {
    if (!this.ctx) return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(startFreq, now);
    osc.frequency.exponentialRampToValueAtTime(Math.max(18, endFreq), now + duration);
    gain.gain.setValueAtTime(volume, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + duration);
    osc.connect(gain).connect(this.ctx.destination);
    osc.start(now);
    osc.stop(now + duration + 0.02);
  }

  private playFilteredNoise(cutoff: number, duration: number, volume: number): void {
    if (!this.ctx || !this.noiseBuffer) return;
    const now = this.ctx.currentTime;
    const src = this.ctx.createBufferSource();
    src.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.setValueAtTime(cutoff, now);
    filter.frequency.exponentialRampToValueAtTime(Math.max(80, cutoff * 0.2), now + duration);
    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(volume, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + duration);
    src.connect(filter).connect(gain).connect(this.ctx.destination);
    src.start(now);
    src.stop(now + duration + 0.02);
  }
}
