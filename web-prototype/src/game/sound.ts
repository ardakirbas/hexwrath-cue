import type { EssenceId, SpellFormId } from './data';

/**
 * Harici ses dosyası gerektirmeyen prosedürel Web Audio API motoru.
 *
 * Tüm sesler tek bir "master" veri yolundan geçer (hafif kompresörlü). Bu sayede
 * "boğuk sessizlik" gibi efektler için dünya bir anlığına kısılabilir (duck).
 * İmza sesler:
 *  - Kıyamet Güllesi (Ateş + Ağır Küre): göğsü titreten düşük frekanslı patlama.
 *  - Sessiz Mızrak (Buz + İnce Mızrak): dünya nefesini tutar (boğuk sessizlik), isabet cam kırılması.
 */
export class SoundEngine {
  private static readonly NOMINAL = 0.9;
  private ctx: AudioContext | null = null;
  private noiseBuffer: AudioBuffer | null = null;
  private master: GainNode | null = null;
  private duckUntil = 0;

  unlock(): void {
    if (!this.ctx) {
      const AudioCtx = window.AudioContext || (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext;
      if (!AudioCtx) return;
      this.ctx = new AudioCtx();
      this.master = this.ctx.createGain();
      this.master.gain.value = SoundEngine.NOMINAL;
      const comp = this.ctx.createDynamicsCompressor();
      comp.threshold.value = -14;
      comp.knee.value = 18;
      comp.ratio.value = 5;
      comp.attack.value = 0.004;
      comp.release.value = 0.18;
      this.master.connect(comp).connect(this.ctx.destination);
      this.createNoiseBuffer();
    }
    if (this.ctx.state === 'suspended') {
      void this.ctx.resume();
    }
  }

  /** Test ve hata ayıklama için: master veri yolu düğümü. */
  getMasterGain(): GainNode | null {
    return this.master;
  }
  getContext(): AudioContext | null {
    return this.ctx;
  }
  /** Şu anda boğuk sessizlik (duck) penceresi açık mı? */
  isDucking(): boolean {
    return !!this.ctx && this.ctx.currentTime < this.duckUntil;
  }

  private out(): AudioNode {
    return this.master ?? (this.ctx as AudioContext).destination;
  }

  /** Dünyanın sesini bir an kıs: boğuk sessizlik / nefes tutma efekti. */
  private duck(depth = 0.14, hold = 0.24): void {
    if (!this.ctx || !this.master) return;
    const now = this.ctx.currentTime;
    const g = this.master.gain;
    g.cancelScheduledValues(now);
    g.setValueAtTime(Math.max(0.02, g.value), now);
    g.linearRampToValueAtTime(Math.max(0.03, depth), now + 0.02);
    this.duckUntil = now + hold;
    g.setTargetAtTime(SoundEngine.NOMINAL, now + hold, 0.09);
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

  // ─────────────────────────── BÜYÜ FIRLATMA ───────────────────────────

  playCast(essence: EssenceId, form: SpellFormId): void {
    if (!this.ctx || this.ctx.state !== 'running') return;

    // İmza çiftleri: form + öz birlikte kendi kimliğini taşır
    if (essence === 'frost' && form === 'thinSpear') {
      this.playSilentSpearCast();
      return;
    }
    if (essence === 'fire' && form === 'heavyOrb') {
      this.playApocalypseOrbCast();
      return;
    }

    // Form artikülasyonu: her form kendi hareketini duyurur
    switch (form) {
      case 'heavyOrb':
        this.playHeavyOrbCast();
        break;
      case 'thinSpear':
        this.playThinSpearCast();
        break;
      case 'shockwave':
        this.playShockwaveCast();
        break;
      case 'cleaveScythe':
        this.playScytheCast();
        break;
      case 'totem':
        this.playTotemCast();
        break;
      case 'heavyFist':
        this.playSubThump(130, 38, 0.22, 0.28);
        this.playFilteredNoise(600, 0.12, 0.18);
        break;
      case 'vortex':
        this.playVortexCast();
        break;
      case 'chain':
        this.playChainCast();
        break;
      case 'groundSlam':
        this.playGroundSlam();
        break;
      case 'flail':
        this.playFlailSwing();
        break;
    }

    // Öz katmanı: aynı form, farklı öz → farklı renk
    this.playEssenceCast(essence, 0.55);
  }

  /** Öz rengini veren fırlatma katmanı (form sesinin üstüne biner). */
  private playEssenceCast(essence: EssenceId, vol = 1): void {
    if (!this.ctx) return;
    const now = this.ctx.currentTime;

    if (essence === 'fire') {
      this.playSubThump(165, 34, 0.34, 0.32 * vol);
      this.playFilteredNoise(420, 0.26, 0.2 * vol);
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
      gain.gain.setValueAtTime(0.14 * vol, now);
      gain.gain.exponentialRampToValueAtTime(0.001, now + 0.3);
      osc.connect(filter).connect(gain).connect(this.out());
      osc.start(now);
      osc.stop(now + 0.31);
      return;
    }

    if (essence === 'light') {
      // Kutsal çan: parlak, temiz bir armonik
      this.blip('sine', 1046, 1568, 0.32, 0.11 * vol);
      this.blip('triangle', 784, 1175, 0.26, 0.07 * vol, 0.02);
      this.playFilteredNoise(3200, 0.1, 0.05 * vol);
      return;
    }

    if (essence === 'stone') {
      // Tok taş darbe: kısa gümleme + çakıl hışırtısı
      this.playSubThump(150, 44, 0.26, 0.3 * vol);
      this.playFilteredNoise(340, 0.18, 0.2 * vol);
      return;
    }

    if (essence === 'lightning') {
      // Şimşek çakması: hızlı, cızırtılı testere düşüşü
      this.blip('sawtooth', 2400, 380, 0.14, 0.09 * vol);
      this.blip('square', 1500, 620, 0.09, 0.05 * vol, 0.03);
      this.playFilteredNoise(4200, 0.12, 0.12 * vol);
      return;
    }

    if (essence === 'wind') {
      // Rüzgar: geniş, boğuk "vuuş" + ince ıslık
      this.playFilteredNoise(1100, 0.22, 0.14 * vol, 'bandpass');
      this.blip('sine', 900, 1500, 0.16, 0.035 * vol);
      return;
    }
    if (essence === 'water') {
      // Su: kabarcık gibi yükselen damla + şıpırtı
      this.blip('sine', 420, 860, 0.16, 0.07 * vol);
      this.blip('sine', 640, 1180, 0.12, 0.04 * vol, 0.05);
      this.playFilteredNoise(1500, 0.16, 0.08 * vol, 'bandpass');
      return;
    }
    if (essence === 'blood') {
      // Kan: ağır, ıslak "gulp" + boğuk darbe
      this.playSubThump(120, 52, 0.22, 0.2 * vol);
      this.playFilteredNoise(520, 0.18, 0.14 * vol, 'bandpass');
      return;
    }
    if (essence === 'acid') {
      // Asit: tıslayan, kıvılcımlı cızırtı
      this.playFilteredNoise(4200, 0.2, 0.11 * vol, 'highpass');
      this.blip('sawtooth', 520, 180, 0.18, 0.045 * vol);
      return;
    }
    if (essence === 'bone') {
      // Kemik: kuru takırtı (kısa, sert tık tık)
      this.blip('square', 1100, 720, 0.05, 0.05 * vol);
      this.blip('square', 860, 560, 0.06, 0.04 * vol, 0.05);
      this.playFilteredNoise(1400, 0.08, 0.06 * vol, 'bandpass');
      return;
    }
    if (essence === 'time') {
      // Zaman: ters akan saat tıkırtısı + cam armonik
      this.blip('triangle', 1320, 660, 0.22, 0.055 * vol);
      this.blip('sine', 1980, 990, 0.2, 0.035 * vol, 0.04);
      return;
    }
    // Buz: ince kristal tık
    this.playSubThump(260, 80, 0.2, 0.16 * vol);
    this.playFilteredNoise(1800, 0.12, 0.08 * vol);
    this.blip('triangle', 1900, 1400, 0.08, 0.05 * vol);
  }

  // ─────────────────────── FORM ARTİKÜLASYONLARI ───────────────────────

  /** Ağır Küre: tok, ağır bir fırlatma "vınlaması". */
  private playHeavyOrbCast(): void {
    if (!this.ctx) return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(140, now);
    osc.frequency.exponentialRampToValueAtTime(52, now + 0.3);
    gain.gain.setValueAtTime(0.3, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.36);
    osc.connect(gain).connect(this.out());
    osc.start(now);
    osc.stop(now + 0.38);
    this.playFilteredNoise(520, 0.22, 0.16);
    this.blip('triangle', 320, 140, 0.24, 0.06, 0.01);
  }

  /** İnce Mızrak: keskin, ince bir "vınn" — mızrak hava yarar. */
  private playThinSpearCast(): void {
    if (!this.ctx) return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'triangle';
    osc.frequency.setValueAtTime(2400, now);
    osc.frequency.exponentialRampToValueAtTime(900, now + 0.14);
    gain.gain.setValueAtTime(0.07, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.16);
    osc.connect(gain).connect(this.out());
    osc.start(now);
    osc.stop(now + 0.17);
    this.playFilteredNoise(2600, 0.1, 0.07);
  }

  /** Şok Dalgası: genişleyen, alçak bir "vuuş". */
  private playShockwaveCast(): void {
    if (!this.ctx) return;
    this.playSubThump(170, 46, 0.34, 0.26);
    this.playFilteredNoise(480, 0.34, 0.2);
    this.blip('sine', 420, 120, 0.3, 0.05, 0.02);
  }

  /** Orakl Biçme: metalik tırpanın geniş süpürme sesi. */
  private playScytheCast(): void {
    if (!this.ctx || !this.noiseBuffer) return;
    const now = this.ctx.currentTime;
    const src = this.ctx.createBufferSource();
    src.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.Q.value = 1.4;
    filter.frequency.setValueAtTime(600, now);
    filter.frequency.exponentialRampToValueAtTime(2600, now + 0.12);
    filter.frequency.exponentialRampToValueAtTime(500, now + 0.26);
    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(0.001, now);
    gain.gain.linearRampToValueAtTime(0.2, now + 0.08);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.28);
    src.connect(filter).connect(gain).connect(this.out());
    src.start(now);
    src.stop(now + 0.3);
    this.blip('triangle', 1700, 900, 0.14, 0.04, 0.04);
  }

  /** Totem: yere saplanan ağır bir direk + alçak, kalıcı bir uğultu. */
  private playTotemCast(): void {
    if (!this.ctx) return;
    const now = this.ctx.currentTime;
    this.playSubThump(120, 36, 0.3, 0.34);
    this.playFilteredNoise(360, 0.2, 0.18);
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(98, now + 0.05);
    osc.frequency.linearRampToValueAtTime(92, now + 0.5);
    gain.gain.setValueAtTime(0.001, now + 0.05);
    gain.gain.linearRampToValueAtTime(0.12, now + 0.12);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.55);
    osc.connect(gain).connect(this.out());
    osc.start(now + 0.05);
    osc.stop(now + 0.57);
  }

  // ────────────────────────── İMZA ÇİFTLERİ ──────────────────────────

  /** KIYAMET GÜLLESİ (Ateş + Ağır Küre) fırlatma: felaketin yaklaşan uğultusu. */
  playApocalypseOrbCast(): void {
    if (!this.ctx) return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(96, now);
    osc.frequency.exponentialRampToValueAtTime(42, now + 0.5);
    gain.gain.setValueAtTime(0.001, now);
    gain.gain.linearRampToValueAtTime(0.44, now + 0.08);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.62);
    osc.connect(gain).connect(this.out());
    osc.start(now);
    osc.stop(now + 0.64);
    this.blip('sawtooth', 150, 50, 0.46, 0.14, 0.01);
    this.playFilteredNoise(250, 0.5, 0.24);
    this.blip('sine', 620, 170, 0.26, 0.05, 0.03);
  }

  /** KIYAMET GÜLLESİ isabet: göğsü titreten, yere oturan düşük frekans patlama. */
  playApocalypseOrbHit(strength = 1): void {
    if (!this.ctx) return;
    const s = Math.min(1.4, Math.max(0.6, strength));
    this.playSubThump(88, 17, 0.85, 0.62 * s);
    this.playSubThump(150, 30, 0.42, 0.34 * s);
    this.playFilteredNoise(170, 0.7, 0.36 * s);
    this.playFilteredNoise(900, 0.3, 0.12 * s);
    this.blip('sawtooth', 60, 22, 0.6, 0.2 * s);
    this.blip('sine', 1200, 240, 0.18, 0.05 * s);
  }

  /** SESSİZ MIYZRAK fırlatma: dünya bir an nefesini tutar — boğuk sessizlik. */
  playSilentSpearCast(): void {
    if (!this.ctx) return;
    this.duck(0.1, 0.26);
    this.playSubThump(72, 40, 0.2, 0.18);
    this.blip('sine', 3600, 5200, 0.1, 0.025);
    this.playFilteredNoise(700, 0.12, 0.05);
  }

  /** SESSİZ MIYZRAK isabet: sessizlik çatlar, cam paramparça olur. */
  playSilentSpearHit(strength = 1): void {
    if (!this.ctx) return;
    const s = Math.min(1.4, Math.max(0.6, strength));
    this.playShards(7, s);
    this.playFilteredNoise(6200, 0.1, 0.16 * s, 'highpass');
    this.playSubThump(160, 48, 0.16, 0.16 * s);
  }

  /** Cam kırılması: rastgele yükseklikte, kısa, birbirine binen cam parçaları. */
  private playShards(count: number, strength = 1): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const now = this.ctx.currentTime;
    for (let i = 0; i < count; i++) {
      const f = 2200 + Math.random() * 3400;
      const t = now + i * (0.012 + Math.random() * 0.02);
      const osc = this.ctx.createOscillator();
      const gain = this.ctx.createGain();
      osc.type = i % 2 === 0 ? 'triangle' : 'sine';
      osc.frequency.setValueAtTime(f, t);
      osc.frequency.exponentialRampToValueAtTime(f * (0.72 + Math.random() * 0.2), t + 0.14);
      gain.gain.setValueAtTime((0.075 * strength) / (1 + i * 0.18), t);
      gain.gain.exponentialRampToValueAtTime(0.0008, t + 0.16);
      osc.connect(gain).connect(this.out());
      osc.start(t);
      osc.stop(t + 0.18);
    }
  }

  // ─────────────────────────── TEMEL VURUŞLAR ───────────────────────────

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
    osc.connect(gain).connect(this.out());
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
      osc.connect(gain).connect(this.out());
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
      osc.connect(gain).connect(this.out());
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
      osc.connect(gain).connect(this.out());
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
    osc.connect(gain).connect(this.out());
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
      osc.connect(gain).connect(this.out());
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
    osc.connect(gain).connect(this.out());
    osc.start(now);
    osc.stop(now + 0.16);
  }

  /** Öze göre isabet sesi: her özün kendine has rengi vardır; form isabete kendi dokunuşunu ekler. */
  playEssenceHit(essence: EssenceId, strength = 1, form?: SpellFormId): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const s = Math.min(1.5, Math.max(0.5, strength));

    // İmza çiftleri isabette de kendi sesini taşır
    if (essence === 'fire' && form === 'heavyOrb') {
      this.playApocalypseOrbHit(s);
      return;
    }
    if (essence === 'frost' && form === 'thinSpear') {
      this.playSilentSpearHit(s);
      return;
    }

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
      case 'wind':
        this.playFilteredNoise(1600, 0.16, 0.13 * s, 'bandpass');
        this.blip('sine', 700, 1300, 0.1, 0.04 * s);
        break;
      case 'water':
        this.blip('sine', 380, 760, 0.14, 0.08 * s);
        this.playFilteredNoise(1200, 0.14, 0.1 * s, 'bandpass');
        break;
      case 'blood':
        this.playSubThump(140, 48, 0.16, 0.22 * s);
        this.playFilteredNoise(600, 0.14, 0.12 * s, 'bandpass');
        break;
      case 'acid':
        this.playFilteredNoise(4600, 0.16, 0.1 * s, 'highpass');
        this.blip('sawtooth', 620, 200, 0.12, 0.04 * s);
        break;
      case 'bone':
        this.blip('square', 1300, 800, 0.05, 0.055 * s);
        this.blip('square', 900, 520, 0.06, 0.04 * s, 0.04);
        break;
      case 'time':
        this.blip('triangle', 1500, 620, 0.2, 0.06 * s);
        this.playFilteredNoise(2400, 0.1, 0.05 * s, 'highpass');
        break;
      default:
        this.playFilteredNoise(1200, 0.1, 0.08 * s);
        break;
    }

    // Form isabet katmanı
    if (form === 'vortex') this.playVortexTick();
    else if (form === 'chain') this.playChainHit();
    else if (form === 'flail') {
      this.blip('triangle', 1300, 700, 0.1, 0.05 * s);
      this.blip('square', 2100, 1400, 0.06, 0.035 * s, 0.01);
    } else if (form === 'groundSlam') this.playSubThump(80, 24, 0.3, 0.22 * s);
    else if (form === 'heavyOrb') this.playSubThump(90, 26, 0.36, 0.3 * s);
    else if (form === 'heavyFist') this.playSubThump(120, 36, 0.16, 0.16 * s);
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
    osc.connect(gain).connect(this.out());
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
  /** Dikenli Zırh eseri: bloklanan darbenin metalik "geri teperek" sesi. */
  playThorns(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.blip('square', 2200, 900, 0.05, 0.06);
    this.blip('triangle', 1400, 800, 0.12, 0.06, 0.01);
    this.playFilteredNoise(3600, 0.08, 0.08);
    this.playSubThump(160, 60, 0.1, 0.12);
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
    osc.connect(gain).connect(this.out());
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

  // ───────────── TUR 5: YENİ İSTİSNA REAKSİYONLARI + KIRIK UYUM ─────────────
  /** Zaman Kanaması (Kan↔Zaman): yavaşlayan kalp atışı + ters akan tıkırtı. */
  playTemporalBleed(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.playThermalShock();
    this.playSubThump(96, 36, 0.7, 0.3);
    this.blip('triangle', 1800, 420, 0.65, 0.07, 0.05);
    this.blip('sine', 520, 260, 0.5, 0.06, 0.18);
  }
  /** Deprem Akıntısı (Kaya↔Su): derin yer gürültüsü + yükselen su dalgası. */
  playQuakeTide(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.playSubThump(88, 22, 0.75, 0.44);
    this.playFilteredNoise(260, 0.6, 0.3);
    this.playFilteredNoise(1500, 0.5, 0.16, 'bandpass');
    this.blip('sine', 300, 900, 0.4, 0.06, 0.12);
  }
  /** Ruh Şoku (Yıldırım↔Kemik): çatlayan şimşek + kemik takırtısı + yükselen ruh tonu. */
  playSoulShock(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.playThermalShock();
    this.blip('sawtooth', 3200, 300, 0.22, 0.09);
    this.blip('square', 1400, 700, 0.06, 0.06, 0.06);
    this.blip('square', 900, 500, 0.07, 0.05, 0.12);
    this.blip('sine', 440, 1320, 0.5, 0.06, 0.1);
  }
  /** Zehir Fırtınası (Rüzgar↔Asit): uğuldayan fırtına + tıslayan asit bulutu. */
  playPlagueTempest(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.playFilteredNoise(900, 0.7, 0.24, 'bandpass');
    this.playFilteredNoise(5200, 0.5, 0.14, 'highpass');
    this.playSubThump(140, 40, 0.5, 0.28);
    this.blip('sawtooth', 700, 180, 0.35, 0.06, 0.04);
  }
  /** Daireyi Kır / kırık uyum: cam çatlaması + uğursuz, geniş armonik. */
  playBrokenResonance(): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    this.blip('triangle', 2400, 900, 0.12, 0.06);
    this.blip('sine', 880, 440, 0.4, 0.05, 0.03);
    this.blip('sawtooth', 330, 165, 0.32, 0.05, 0.02);
    this.playFilteredNoise(3600, 0.18, 0.06, 'highpass');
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
    osc.connect(gain).connect(this.out());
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
    osc.connect(gain).connect(this.out());
    osc.start(now);
    osc.stop(now + duration + 0.02);
  }

  private playFilteredNoise(cutoff: number, duration: number, volume: number, type: BiquadFilterType = 'lowpass'): void {
    if (!this.ctx || !this.noiseBuffer) return;
    const now = this.ctx.currentTime;
    const src = this.ctx.createBufferSource();
    src.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = type;
    filter.frequency.setValueAtTime(cutoff, now);
    if (type === 'lowpass') filter.frequency.exponentialRampToValueAtTime(Math.max(80, cutoff * 0.2), now + duration);
    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(volume, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + duration);
    src.connect(filter).connect(gain).connect(this.out());
    src.start(now);
    src.stop(now + duration + 0.02);
  }
}
