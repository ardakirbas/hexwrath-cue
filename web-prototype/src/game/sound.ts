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

    if (form === 'vortex') {
      this.playVortexCast();
      return;
    }
    if (form === 'chain') {
      this.playChainCast();
      return;
    }
    if (form === 'groundSlam') {
      this.playGroundSlam();
      return;
    }
    if (form === 'flail') {
      this.playFlailSwing();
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

    if (essence === 'light') {
      // Kutsal çan: parlak, temiz bir armonik
      this.blip('sine', 1046, 1568, 0.32, 0.11);
      this.blip('triangle', 784, 1175, 0.26, 0.07, 0.02);
      this.playFilteredNoise(3200, 0.1, 0.05);
      return;
    }

    if (essence === 'stone') {
      // Tok taş darbe: kısa gümleme + çakıl hışırtısı
      this.playSubThump(150, 44, 0.26, 0.3);
      this.playFilteredNoise(340, 0.18, 0.2);
      return;
    }

    if (essence === 'lightning') {
      // Şimşek çakması: hızlı, cızırtılı testere düşüşü
      this.blip('sawtooth', 2400, 380, 0.14, 0.09);
      this.blip('square', 1500, 620, 0.09, 0.05, 0.03);
      this.playFilteredNoise(4200, 0.12, 0.12);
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

  /** Öze göre isabet sesi: her özün kendine has rengi vardır. */
  playEssenceHit(essence: EssenceId, strength = 1): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const s = Math.min(1.5, Math.max(0.5, strength));
    switch (essence) {
      case 'fire':
        this.playFilteredNoise(900, 0.2, 0.16 * s);
        this.blip('sawtooth', 240, 90, 0.14, 0.06 * s);
        break;
      case 'frost':
        // Kristal çıngırak: yüksek, kısa cam pingleri
        this.blip('triangle', 2100, 1500, 0.12, 0.09 * s);
        this.blip('sine', 2900, 2400, 0.09, 0.05 * s, 0.025);
        break;
      case 'void':
        this.blip('sawtooth', 260, 60, 0.24, 0.1 * s);
        this.playFilteredNoise(300, 0.16, 0.1 * s);
        break;
      case 'light':
        this.blip('sine', 1320, 1320, 0.26, 0.09 * s);
        this.blip('sine', 1980, 1980, 0.22, 0.05 * s, 0.02);
        break;
      case 'stone':
        this.playSubThump(120, 34, 0.2, 0.26 * s);
        this.playFilteredNoise(300, 0.14, 0.16 * s);
        break;
      case 'lightning':
        this.blip('sawtooth', 2600, 520, 0.1, 0.08 * s);
        this.playFilteredNoise(5000, 0.08, 0.12 * s);
        break;
      default:
        this.playFilteredNoise(1200, 0.1, 0.08 * s);
        break;
    }
  }

  /** Düşman öldürme: kısa yükselen "kırılma" + bas tokası. */
  playKill(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.playSubThump(140, 30, 0.26, 0.3);
    this.playFilteredNoise(900, 0.16, 0.14);
    this.blip('triangle', 420, 880, 0.16, 0.07);
  }

  /** Shielder kalkanına çarpma: boğuk metalik "clank". */
  playShieldClank(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.blip('square', 620, 480, 0.1, 0.06);
    this.blip('triangle', 1240, 940, 0.16, 0.07, 0.01);
    this.playSubThump(190, 70, 0.1, 0.14);
    this.playFilteredNoise(2600, 0.08, 0.08);
  }

  /** Kalkan kırılması: metalik çatırtı + parça şangırtısı. */
  playShieldBreak(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.playArmorBreak();
    this.blip('sawtooth', 1600, 220, 0.24, 0.08);
  }

  /** Bomber fitili tik sesi. */
  playFuseTick(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.blip('square', 1800, 1500, 0.04, 0.045);
  }

  /** Bomber patlaması: ağır patlama + kor hışırtısı. */
  playBomberExplode(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.playSubThump(120, 22, 0.46, 0.42);
    this.playFilteredNoise(520, 0.36, 0.3);
    this.playFilteredNoise(3200, 0.14, 0.12);
    this.blip('sawtooth', 300, 50, 0.3, 0.08);
  }

  /** Işık özü kutsal patlaması: parlak, yükselen çan akoru. */
  playLightBurst(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    [523, 784, 1046, 1568].forEach((f, i) => {
      this.blip('sine', f, f * 1.02, 0.55, 0.085 / (i * 0.5 + 1), i * 0.035);
    });
    this.playFilteredNoise(3600, 0.2, 0.06);
  }

  /** Yıldırım özü zinciri: hızlı cızz + kıvılcım. */
  playZap(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.blip('sawtooth', 2800, 420, 0.11, 0.08);
    this.blip('square', 1100, 2400, 0.06, 0.04, 0.05);
    this.playFilteredNoise(5200, 0.1, 0.1);
  }

  /** Buz kristali çıtırtısı: kısa, ince cam kırığı. */
  playFrostCrackle(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.blip('triangle', 2600, 1900, 0.08, 0.055);
    this.blip('sine', 3300, 2800, 0.07, 0.04, 0.035);
  }

  /** Kaya özü ezici darbe: derin tok gümleme + toz hışırtısı. */
  playStoneCrush(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.playSubThump(95, 28, 0.3, 0.34);
    this.playFilteredNoise(260, 0.24, 0.22);
  }

  /** Boşluk özü: alçak, karanlık uğultu. */
  playVoidPulse(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.blip('sine', 120, 70, 0.34, 0.12);
    this.blip('sawtooth', 180, 55, 0.3, 0.05, 0.02);
  }

  /** Girdap Küresi: alçalan, dönen uğultu. */
  playVortexCast(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(340, now);
    osc.frequency.exponentialRampToValueAtTime(70, now + 0.5);
    gain.gain.setValueAtTime(0.001, now);
    gain.gain.linearRampToValueAtTime(0.15, now + 0.08);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.55);
    osc.connect(gain).connect(this.ctx.destination);
    osc.start(now);
    osc.stop(now + 0.57);
    this.blip('triangle', 520, 260, 0.36, 0.05, 0.02);
    this.playFilteredNoise(700, 0.32, 0.09);
  }
  playVortexTick(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.blip('sine', 240, 110, 0.12, 0.06);
  }
  playVortexImplode(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.playSubThump(150, 26, 0.38, 0.36);
    this.playFilteredNoise(1400, 0.24, 0.16);
    this.blip('sawtooth', 520, 90, 0.2, 0.06);
  }
  /** Zincir formu: metalik zincir şıngırtısı. */
  playChainCast(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.blip('square', 1900, 1250, 0.05, 0.05);
    this.blip('square', 2350, 1500, 0.05, 0.045, 0.04);
    this.blip('triangle', 1500, 900, 0.07, 0.05, 0.08);
    this.playFilteredNoise(3600, 0.14, 0.07);
  }
  playChainHit(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.blip('square', 1200, 600, 0.06, 0.06);
    this.blip('triangle', 800, 420, 0.1, 0.06, 0.02);
    this.playSubThump(140, 50, 0.14, 0.14);
  }
  /** Zincirleme mührü: bağ kurulunca kısa enerji cızırtısı. */
  playChainLink(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.blip('sawtooth', 700, 1300, 0.12, 0.045);
    this.blip('sine', 1100, 1700, 0.16, 0.04, 0.04);
  }
  playChainZap(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.blip('sawtooth', 1500, 520, 0.08, 0.04);
  }
  playChainSnap(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.blip('square', 1600, 400, 0.07, 0.04);
    this.playFilteredNoise(2600, 0.09, 0.05);
  }
  /** Yere Çakılan Çekiç: derin yere çakılma gümlemesi + taş çatlaması. */
  playGroundSlam(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.playSubThump(110, 18, 0.48, 0.44);
    this.playFilteredNoise(320, 0.34, 0.26);
    this.playFilteredNoise(2400, 0.1, 0.08);
  }
  /** Zincirli Gürz: havada dönen ağır metal uğultusu. */
  playFlailSwing(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.playFilteredNoise(900, 0.26, 0.14);
    this.blip('triangle', 180, 320, 0.22, 0.05);
    this.blip('square', 1500, 1100, 0.05, 0.035, 0.06);
  }
  /** Şarapnel Duvarı eseri: keskin metalik saçılma. */
  playShrapnel(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.playFilteredNoise(4200, 0.16, 0.18);
    this.blip('square', 2100, 900, 0.06, 0.06);
    this.blip('square', 2600, 1200, 0.05, 0.05, 0.05);
    this.playSubThump(130, 44, 0.16, 0.2);
  }
  /** Duran Kum Saati eseri: zamanın yavaşladığı an. */
  playTimeSlow(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(880, now);
    osc.frequency.exponentialRampToValueAtTime(110, now + 0.85);
    gain.gain.setValueAtTime(0.001, now);
    gain.gain.linearRampToValueAtTime(0.14, now + 0.05);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.9);
    osc.connect(gain).connect(this.ctx.destination);
    osc.start(now);
    osc.stop(now + 0.92);
    this.blip('triangle', 660, 165, 0.7, 0.05, 0.03);
  }
  /** Kan Dikişi eseri: sıcak, kısa iyileşme tonu. */
  playLeech(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.blip('sine', 520, 780, 0.14, 0.06);
    this.blip('sine', 780, 1040, 0.12, 0.04, 0.08);
  }
  private blip(
    type: OscillatorType,
    startFreq: number,
    endFreq: number,
    duration: number,
    volume: number,
    delay = 0
  ): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const t0 = this.ctx.currentTime + delay;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = type;
    osc.frequency.setValueAtTime(startFreq, t0);
    if (endFreq !== startFreq) osc.frequency.exponentialRampToValueAtTime(Math.max(20, endFreq), t0 + duration);
    gain.gain.setValueAtTime(volume, t0);
    gain.gain.exponentialRampToValueAtTime(0.001, t0 + duration);
    osc.connect(gain).connect(this.ctx.destination);
    osc.start(t0);
    osc.stop(t0 + duration + 0.02);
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
