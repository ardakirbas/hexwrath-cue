#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Hexwrath — B-10 müzik üreticisi (Dalga 4, görsel/atmosfer sprinti).

Beş dosya, hepsi bu betikle numpy ile sentezlenir (örnek yok, dış varlık yok):
  music_combat_loop.ogg           80 BPM, 4/4, 18 ölçü, 54,000 sn  — savaş odası ana döngüsü
  music_combat_intensity_loop.ogg aynı ızgara — savaş yoğunluk katmanı (Sfx.SetMusicIntensity)
  music_boss_loop.ogg             72 BPM, 4/4, 16 ölçü, 53,333 sn  — boss ana döngüsü
  music_boss_phase2_loop.ogg      aynı ızgara — 2. faz katmanı (Sfx.PlayMusicLayer)
  music_hub_loop.ogg              60 BPM, 4/4, 12 ölçü, 48,000 sn  — Kor Çemberi (hub)

Tasarım kuralları
-----------------
* Döngüsel kurgu: her ses döngü tamponuna mod N sarılarak eklenir; reverb FFT dairesel
  konvolüsyonla çalışır. Böylece nota kuyrukları ve katedral yankısı döngünün başına
  sarılır → son örnekten ilk örneğe süreklilik (tık yok).
* Katmanlar aynı örnek sayısına sahiptir (boss/phase2 ve combat/intensity birebir aynı N);
  Sfx bunları aynı dspTime'a PlayScheduled ile başlatır → örnek-hassas hizalı kalır.
* Yükseklik: her dosya aynı hedefe master'lanır — ~-18 LUFS (mobil), örnek tepe ≤ -1 dBFS,
  RMS 0,08-0,10. Ölçüm ffmpeg ebur128=peak=true ile yapılır (bkz. docs/audio/music_NOTES.md).

Yeniden üretim
--------------
    python3 unity/Tools/audio/make_music.py                 # hepsi (OGG'leri yazar)
    python3 unity/Tools/audio/make_music.py --only combat   # tek parça
    python3 unity/Tools/audio/make_music.py --wav-only      # kodlama yok, sadece WAV + ölçüm
    python3 unity/Tools/audio/make_music.py --preview       # docs/audio/music_preview.ogg
Ara WAV'lar /tmp/hwmusic altında tutulur (depoya girmez); --work ile değiştirilebilir.
Gereksinimler: python3 + numpy + scipy, ffmpeg (libvorbis, ebur128).
"""
from __future__ import annotations

import argparse
import json
import math
import os
import re
import shutil
import subprocess
import sys
import wave
from pathlib import Path

import numpy as np
from scipy.ndimage import minimum_filter1d, uniform_filter1d

SR = 44100
TWO_PI = 2.0 * math.pi
REPO = Path(__file__).resolve().parents[3]          # <depo>/unity/Tools/audio/make_music.py
DEFAULT_OUT = REPO / "unity" / "Assets" / "Resources" / "Audio"
DEFAULT_WORK = Path("/tmp/hwmusic")

# ═══════════════════════════════════════════════════════════════════════════════════
#  Nota / zaman yardımcıları
# ═══════════════════════════════════════════════════════════════════════════════════
_SEMI = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


def M(name: str) -> int:
    """'D2', 'Eb4', 'F#3' → MIDI numarası."""
    s = name.strip()
    semi = _SEMI[s[0].upper()]
    i = 1
    while i < len(s) and s[i] in "#b":
        semi += 1 if s[i] == "#" else -1
        i += 1
    return 12 * (int(s[i:]) + 1) + semi


def hz(m) -> float:
    """MIDI numarası ya da nota adı → Hz."""
    if isinstance(m, str):
        m = M(m)
    return 440.0 * (2.0 ** ((m - 69) / 12.0))


# ═══════════════════════════════════════════════════════════════════════════════════
#  Döngüsel tampon ve FFT yardımcıları
# ═══════════════════════════════════════════════════════════════════════════════════
class Bus:
    """Döngüsel stereo karıştırma tamponu: eklenen her ses mod N sarılır."""

    def __init__(self, n: int):
        self.n = n
        self.buf = np.zeros((n, 2), dtype=np.float64)

    def add(self, start, sig, gain: float = 1.0, pan: float = 0.0):
        n = self.n
        if sig.ndim == 1:
            ang = (pan + 1.0) * math.pi / 4.0
            st = np.empty((len(sig), 2), dtype=np.float64)
            st[:, 0] = sig * math.cos(ang)
            st[:, 1] = sig * math.sin(ang)
        else:
            st = sig
        m = len(st)
        s0 = int(round(start)) % n
        pos = 0
        while pos < m:
            take = min(n - s0, m - pos)
            self.buf[s0:s0 + take] += st[pos:pos + take] * gain
            pos += take
            s0 = 0


def eq_circ(x, gain_fn):
    """Döngüsel (FFT) frekans yanıtı. x: (n,) ya da (n,2); gain_fn(f) → doğrusal kazanç."""
    n = len(x)
    f = np.fft.rfftfreq(n, 1.0 / SR)
    g = gain_fn(f)
    if x.ndim == 1:
        return np.fft.irfft(np.fft.rfft(x) * g, n=n)
    return np.fft.irfft(np.fft.rfft(x, axis=0) * g[:, None], n=n, axis=0)


def eq_local(x, gain_fn):
    """Nota/olay boyu (kısa) tampon için sıradan FFT EQ; kenarlar zarf nedeniyle sıfır."""
    return eq_circ(x, gain_fn)


def g_lp(fc, order=2.0):
    return lambda f: 1.0 / np.sqrt(1.0 + (f / fc) ** (2.0 * order))


def g_hp(fc, order=2.0):
    return lambda f: 1.0 / np.sqrt(1.0 + (fc / np.maximum(f, 1e-3)) ** (2.0 * order))


def g_peak(fc, gain_db, bw_oct=0.6):
    a = 10.0 ** (gain_db / 20.0) - 1.0
    return lambda f: 1.0 + a * np.exp(-0.5 * (np.log2(np.maximum(f, 1.0) / fc) / bw_oct) ** 2)


def g_shelf_hi(fc, gain_db, slope=1.0):
    a = 10.0 ** (gain_db / 20.0)
    return lambda f: 1.0 + (a - 1.0) / (1.0 + (fc / np.maximum(f, 1.0)) ** (2.0 * slope))


def g_shelf_lo(fc, gain_db, slope=1.0):
    a = 10.0 ** (gain_db / 20.0)
    return lambda f: 1.0 + (a - 1.0) / (1.0 + (np.maximum(f, 1.0) / fc) ** (2.0 * slope))


def g_chain(*fns):
    def fn(f):
        g = np.ones_like(f)
        for h in fns:
            g = g * h(f)
        return g
    return fn


def band_noise(rng, n, lo, hi, order=2.0):
    """Bant sınırlı gürültü, RMS 1'e normalize (FFT ile şekillendirilir, döngüsel)."""
    x = rng.standard_normal(n)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1.0 / SR)
    w = 1.0 / np.sqrt(1.0 + (lo / np.maximum(f, 1e-3)) ** (2 * order))
    w = w / np.sqrt(1.0 + (f / hi) ** (2 * order))
    y = np.fft.irfft(X * w, n=n)
    return y / (np.sqrt(np.mean(y ** 2)) + 1e-12)


# ── Reverb ───────────────────────────────────────────────────────────────────────
def make_ir(rt60=3.2, seed=1, predelay=0.03, early=0.35, dur=None, sr=SR):
    """Katedral dürtü yanıtı: bant başına farklı sönüm (tizler daha çabuk ölür) + erken yansımalar.

    Döner: (m, 2) — her kanalın enerjisi 1'e normalize edilmiştir.
    """
    length = int((dur if dur else rt60 * 1.15) * sr)
    rng = np.random.default_rng(seed)
    t = np.arange(length) / sr
    bands = [(0.0, 180.0, 1.20), (180.0, 700.0, 1.00), (700.0, 2500.0, 0.80),
             (2500.0, 6000.0, 0.55), (6000.0, 20000.0, 0.30)]
    ir = np.zeros((length, 2))
    for ch in range(2):
        noise = rng.standard_normal(length)
        spec = np.fft.rfft(noise)
        freqs = np.fft.rfftfreq(length, 1.0 / sr)
        acc = np.zeros(length)
        for lo, hi, fac in bands:
            w = np.ones_like(freqs)
            if lo > 0:
                w = 1.0 / np.sqrt(1.0 + (lo / np.maximum(freqs, 1e-3)) ** 4)
            w = w / np.sqrt(1.0 + (freqs / hi) ** 4)
            b = np.fft.irfft(spec * w, n=length)
            acc += b * np.exp(-6.9078 * t / max(rt60 * fac, 0.05))
        # yumuşak açılış (ilk 4 ms) ve pre-delay
        k = int(0.004 * sr)
        acc[:k] *= np.linspace(0.0, 1.0, k)
        pd = int(predelay * sr)
        acc = np.concatenate([np.zeros(pd), acc[: length - pd]])
        ir[:, ch] = acc
    if early > 0.0:
        # taş kubbe sekişleri: birkaç seyrek, azalan kısa darbe
        taps = [(0.011, 0.55), (0.017, 0.45), (0.024, 0.38), (0.034, 0.30), (0.049, 0.24), (0.063, 0.18), (0.081, 0.13)]
        for i, (d, g) in enumerate(taps):
            idx = int((predelay + d) * sr)
            if idx + 8 < length:
                ch = i % 2
                w = np.hanning(9)
                ir[idx:idx + 9, ch] += early * g * w
                ir[idx:idx + 9, 1 - ch] += early * g * 0.45 * w
    e = np.sqrt(np.mean(np.sum(ir ** 2, axis=0))) + 1e-12
    return ir / e


def conv_circ(x, ir, cross=0.35):
    """Döngüsel konvolüsyon: IR kuyruğu döngünün başına sarılır (yankı taşması = dikişsiz)."""
    n = len(x)
    m = min(len(ir), n)
    in_l = x[:, 0] + cross * x[:, 1]
    in_r = x[:, 1] + cross * x[:, 0]
    out = np.empty_like(x)
    out[:, 0] = np.fft.irfft(np.fft.rfft(in_l) * np.fft.rfft(_pad(ir[:m, 0], n)), n=n) / (1.0 + cross)
    out[:, 1] = np.fft.irfft(np.fft.rfft(in_r) * np.fft.rfft(_pad(ir[:m, 1], n)), n=n) / (1.0 + cross)
    return out


def _pad(v, n):
    out = np.zeros(n)
    out[: len(v)] = v
    return out


# ═══════════════════════════════════════════════════════════════════════════════════
#  Osilatörler ve zarflar
# ═══════════════════════════════════════════════════════════════════════════════════
_TAB = {}


def saw_table(f0, bright_hz=2500.0, k_max=48):
    """Bant-sınırlı testere: 1/k harmonikler, bright_hz üstünde dik iniş (tek çevrim, 4096 örnek)."""
    key = (int(round(f0 * 4.0)), int(round(bright_hz)))
    tab = _TAB.get(key)
    if tab is not None:
        return tab
    k_top = max(1, min(k_max, int(0.45 * SR / max(f0, 20.0))))
    ks = np.arange(1, k_top + 1, dtype=np.float64)
    amps = (1.0 / ks) / (1.0 + (ks * f0 / max(bright_hz, 40.0)) ** 2.2)
    size = 4096
    x = TWO_PI * np.arange(size) / size
    tab = np.zeros(size)
    for k, a in zip(ks, amps):
        tab += a * np.sin(k * x)
    tab /= (np.max(np.abs(tab)) + 1e-12)
    _TAB[key] = tab
    return tab


def osc(tab, phase):
    """Tek çevrim tablosundan okuma; phase: çevrim cinsinden faz (birikebilir)."""
    m = len(tab)
    idx = (phase % 1.0) * m
    i0 = idx.astype(np.int32)
    frac = idx - i0
    i0 %= m
    return tab[i0] * (1.0 - frac) + tab[(i0 + 1) % m] * frac


def env_ar(n, attack, release, sr=SR):
    """Raised-cosine atak ve bırakış; ortada 1."""
    e = np.ones(n)
    a = min(n, max(1, int(attack * sr)))
    r = min(n, max(1, int(release * sr)))
    e[:a] = 0.5 - 0.5 * np.cos(np.pi * np.arange(a) / a)
    e[n - r:] *= 0.5 + 0.5 * np.cos(np.pi * np.arange(r) / r)
    return e


def env_perc(n, attack, tau, sr=SR):
    t = np.arange(n) / sr
    return (1.0 - np.exp(-t / max(attack, 1e-4))) * np.exp(-t / tau)


def bowed(f0, n, bright=2600.0, cents=0.0, vib_hz=5.2, vib_depth=0.0035, vib_delay=0.12, seed=0):
    """Tek yaylı ses: akort kayması, gecikmeli vibrato."""
    rng = np.random.default_rng(seed)
    t = np.arange(n) / SR
    f = f0 * 2.0 ** (cents / 1200.0)
    if vib_depth > 0.0:
        ramp = np.clip((t - vib_delay) / 0.3, 0.0, 1.0)
        f_t = f * (1.0 + vib_depth * ramp * np.sin(TWO_PI * vib_hz * t + rng.uniform(0, TWO_PI)))
    else:
        f_t = np.full(n, f)
    tab = saw_table(f, bright)
    ph = rng.uniform(0.0, 1.0) + np.cumsum(f_t) / SR
    return osc(tab, ph)


def _pan_gains(pan):
    ang = (pan + 1.0) * math.pi / 4.0
    return math.cos(ang), math.sin(ang)


# ═══════════════════════════════════════════════════════════════════════════════════
#  Enstrümanlar — yaylılar, koro, pirinç, arp, çan
# ═══════════════════════════════════════════════════════════════════════════════════
def strings(note, dur, vel=1.0, attack=0.06, release=0.2, bright=2600.0, voices=4, spread=0.55,
            detune=7.0, vib=0.0035, seed=0, spiccato=False, tau=0.11, bow=0.12, tremolo=0.0, trem_hz=10.5):
    """Yaylı topluluğu (stereo). spiccato=True → kısa tok yay vuruşu; tremolo>0 → yay titremesi (0..1)."""
    f0 = hz(note)
    n = max(32, int(dur * SR))
    out = np.zeros((n, 2))
    rng = np.random.default_rng(seed)
    for v in range(voices):
        c = rng.uniform(-detune, detune)
        vd = 0.0 if spiccato else vib * rng.uniform(0.6, 1.2)
        sig = bowed(f0, n, bright=bright * rng.uniform(0.85, 1.15), cents=c, vib_hz=rng.uniform(4.6, 5.8),
                    vib_depth=vd, vib_delay=rng.uniform(0.06, 0.22), seed=seed * 131 + v)
        gl, gr = _pan_gains(rng.uniform(-spread, spread))
        out[:, 0] += sig * gl
        out[:, 1] += sig * gr
    out /= math.sqrt(voices)
    if spiccato:
        t = np.arange(n) / SR
        out *= env_perc(n, 0.008, tau)[:, None]
        if bow > 0.0:
            nz = band_noise(rng, n, 700.0, 3800.0) * np.exp(-t / 0.018) * bow * env_ar(n, 0.001, min(0.05, dur * 0.2))
            out[:, 0] += nz * 0.7
            out[:, 1] += nz * 0.7
    else:
        out *= env_ar(n, attack, release)[:, None]
        if tremolo > 0.0:
            t = np.arange(n) / SR
            lfo = 1.0 - tremolo * (0.5 + 0.5 * np.sin(TWO_PI * trem_hz * t + rng.uniform(0, TWO_PI)))
            out *= lfo[:, None]
    return out * vel


def choir_raw(note, dur, vel=1.0, attack=0.45, release=0.7, bright=2600.0, voices=8, detune=11.0,
              vib=0.006, spread=0.85, seed=0, breath=0.05):
    """Ham koro sesi (ünsüz formant EQ'su kanalda uygulanır)."""
    f0 = hz(note)
    n = max(32, int(dur * SR))
    out = np.zeros((n, 2))
    rng = np.random.default_rng(seed)
    for v in range(voices):
        sig = bowed(f0, n, bright=bright * rng.uniform(0.8, 1.2), cents=rng.uniform(-detune, detune),
                    vib_hz=rng.uniform(4.6, 5.9), vib_depth=vib * rng.uniform(0.6, 1.3),
                    vib_delay=rng.uniform(0.05, 0.3), seed=seed * 97 + v)
        gl, gr = _pan_gains(rng.uniform(-spread, spread))
        out[:, 0] += sig * gl
        out[:, 1] += sig * gr
    out /= math.sqrt(voices)
    if breath > 0.0:
        for ch in range(2):
            out[:, ch] += band_noise(rng, n, 400.0, 3200.0) * breath
    out *= env_ar(n, attack, release)[:, None]
    return out * vel


VOWELS = {
    "ah": [(800.0, 11.0, 0.30), (1150.0, 9.0, 0.30), (2900.0, 7.0, 0.35)],
    "oh": [(450.0, 11.0, 0.30), (800.0, 9.0, 0.30), (2830.0, 6.0, 0.35)],
    "oo": [(325.0, 11.0, 0.30), (700.0, 8.0, 0.30), (2700.0, 5.0, 0.35)],
    "eh": [(530.0, 10.0, 0.28), (1840.0, 8.0, 0.28), (2480.0, 7.0, 0.3)],
}


def vowel_eq(vowel="ah", top=4200.0, low=170.0):
    """Koro kanalı için ünlü formantları (tepe + araları hafif boğan alçak geçiren)."""
    peaks = [g_peak(fc, g, bw) for fc, g, bw in VOWELS[vowel]]
    return g_chain(g_hp(low, 2.0), *peaks, g_lp(top, 1.5))


def brass(note, dur, vel=1.0, attack=0.09, release=0.18, bright=2400.0, voices=3, detune=5.0,
          seed=0, spread=0.35, swell=0.0):
    """Pirinç: atakta açılan parlaklık, hafif perde süzülmesi, gövde formantı."""
    f0 = hz(note)
    n = max(32, int(dur * SR))
    t = np.arange(n) / SR
    out = np.zeros((n, 2))
    rng = np.random.default_rng(seed)
    scoop = 1.0 - 0.016 * np.exp(-t / 0.045)
    for v in range(voices):
        f = f0 * 2.0 ** (rng.uniform(-detune, detune) / 1200.0) * scoop
        ph = rng.uniform(0.0, 1.0) + np.cumsum(f) / SR
        dark = osc(saw_table(f0, 420.0), ph)
        bri = osc(saw_table(f0, bright * rng.uniform(0.85, 1.15)), ph)
        open_ = np.clip(t / max(attack, 1e-3), 0.0, 1.0) ** 1.3
        if swell > 0.0:
            open_ = open_ * (1.0 + swell * np.sin(np.pi * np.clip(t / max(dur, 1e-3), 0.0, 1.0)))
        sig = dark + (bri - dark) * np.clip(open_, 0.0, 1.2)
        gl, gr = _pan_gains(rng.uniform(-spread, spread))
        out[:, 0] += sig * gl
        out[:, 1] += sig * gr
    out /= math.sqrt(voices)
    out *= env_ar(n, attack, release)[:, None]
    out = eq_local(out, g_chain(g_hp(55.0), g_peak(650.0, 4.0, 0.8), g_peak(1900.0, 3.0, 0.7), g_lp(4800.0, 1.5)))
    return out * vel


def pluck(note, dur=3.5, vel=1.0, seed=0, bright=1800.0, tau=1.5, damp=0.55):
    """Arp/çıplak tel: hızla sönümlenen harmonikler + kısa tık (harp benzeri)."""
    f0 = hz(note)
    n = max(32, int(dur * SR))
    t = np.arange(n) / SR
    rng = np.random.default_rng(seed)
    sig = np.zeros(n)
    kmax = int(min(14, 0.45 * SR / f0))
    for k in range(1, kmax + 1):
        fk = k * f0
        a = (1.0 / k ** 1.5) / (1.0 + (fk / bright) ** 2)
        if a < 1e-4:
            continue
        sig += a * np.sin(TWO_PI * fk * t + rng.uniform(0, TWO_PI)) * np.exp(-t / (tau / (1.0 + damp * (k - 1))))
    sig *= (1.0 - np.exp(-t / 0.0025))
    click = band_noise(rng, n, 800.0, 3500.0) * np.exp(-t / 0.004) * 0.06
    return (sig + click) * env_ar(n, 0.0005, 0.15) * vel * 0.6


def bell(note, dur=7.0, vel=1.0, seed=0, kind="church", decay=1.0, beat=0.0015):
    """Çan: inharmonik kısmi serisi + hafif akort vuruşu + darbe tıkırtısı."""
    f0 = hz(note)
    if kind == "church":
        parts = [(0.5, 0.50, 1.10), (1.0, 0.85, 0.80), (1.19, 0.60, 0.60), (1.5, 0.25, 0.45), (2.0, 0.50, 0.38),
                 (2.52, 0.18, 0.24), (3.02, 0.20, 0.18), (4.1, 0.12, 0.11), (5.4, 0.06, 0.07)]
    else:  # "small" — sunak/el çanı
        parts = [(1.0, 1.0, 0.9), (2.0, 0.45, 0.5), (2.76, 0.3, 0.3), (4.07, 0.2, 0.2), (5.4, 0.1, 0.12)]
    n = max(32, int(dur * SR))
    t = np.arange(n) / SR
    rng = np.random.default_rng(seed)
    sig = np.zeros(n)
    for r, a, tau in parts:
        f = f0 * r
        if f > 0.45 * SR:
            continue
        t2 = tau * decay
        sig += a * 0.5 * (np.sin(TWO_PI * f * (1.0 - beat) * t + rng.uniform(0, TWO_PI))
                          + 0.6 * np.sin(TWO_PI * f * (1.0 + beat * 1.3) * t + rng.uniform(0, TWO_PI))) * np.exp(-t / t2)
    strike = band_noise(rng, n, 1500.0, 6000.0) * np.exp(-t / 0.006) * 0.25
    return (sig + strike) * env_ar(n, 0.002, 0.2) * vel * 0.5


# ═══════════════════════════════════════════════════════════════════════════════════
#  Enstrümanlar — vurmalar
# ═══════════════════════════════════════════════════════════════════════════════════
def drum_taiko(f0=58.0, dur=1.2, seed=0, punch=1.0, bright=1.0, decay=0.30):
    """Ağır deri davul: perde düşüşlü gövde + deri toku + değnek tıkırtısı."""
    n = int(dur * SR)
    t = np.arange(n) / SR
    rng = np.random.default_rng(seed)
    glide = 1.0 + 1.5 * punch * np.exp(-t / 0.03)
    ph = TWO_PI * np.cumsum(f0 * glide) / SR
    body = np.sin(ph) * np.exp(-t / decay)
    body += 0.33 * np.sin(1.58 * ph + 0.5) * np.exp(-t / (decay * 0.45))
    body += 0.16 * np.sin(2.3 * ph + 1.2) * np.exp(-t / (decay * 0.22))
    thump = band_noise(rng, n, 45.0, 260.0) * np.exp(-t / 0.04) * 0.38
    stick = band_noise(rng, n, 900.0, 3600.0) * np.exp(-t / 0.006) * 0.22 * bright
    sig = np.tanh((body + thump + stick) * 1.35) / 1.35
    return sig * env_ar(n, 0.0015, 0.03)


def drum_kick(f0=46.0, dur=1.0, seed=0, punch=1.0, decay=0.26):
    n = int(dur * SR)
    t = np.arange(n) / SR
    rng = np.random.default_rng(seed)
    glide = 1.0 + 2.4 * punch * np.exp(-t / 0.024)
    ph = TWO_PI * np.cumsum(f0 * glide) / SR
    body = np.sin(ph) * np.exp(-t / decay) + 0.25 * np.sin(2.0 * ph) * np.exp(-t / 0.05)
    click = band_noise(rng, n, 400.0, 3200.0) * np.exp(-t / 0.004) * 0.18
    sig = np.tanh((body + click) * 1.5) / 1.5
    return sig * env_ar(n, 0.001, 0.02)


def drum_snare(dur=0.55, seed=0, tone=165.0, snap=1.0, tail=0.09):
    """Savaş trampeti: gövde tonu + geniş bant gürültü patlaması."""
    n = int(dur * SR)
    t = np.arange(n) / SR
    rng = np.random.default_rng(seed)
    noise = band_noise(rng, n, 220.0, 7000.0, order=1.5) * (np.exp(-t / tail) + 0.45 * np.exp(-t / 0.018))
    body = (np.sin(TWO_PI * np.cumsum(tone * (1.0 + 0.6 * np.exp(-t / 0.012))) / SR) * np.exp(-t / 0.05)
            + 0.4 * np.sin(TWO_PI * 2.15 * tone * t) * np.exp(-t / 0.03))
    sig = np.tanh((noise * 0.55 * snap + body * 0.8) * 1.3) / 1.3
    return sig * env_ar(n, 0.001, 0.02)


def drum_anvil(f0=540.0, dur=1.4, seed=0, decay=1.0, bright=1.0):
    """Örs/çelik: inharmonik metalik kısmi kümesi + keskin darbe."""
    n = int(dur * SR)
    t = np.arange(n) / SR
    rng = np.random.default_rng(seed)
    ratios = [1.0, 2.32, 3.88, 5.41, 7.06, 8.9, 11.2]
    amps = [1.0, 0.75, 0.55, 0.4, 0.3, 0.2, 0.12]
    taus = [0.75, 0.5, 0.32, 0.22, 0.15, 0.1, 0.07]
    sig = np.zeros(n)
    for r, a, tau in zip(ratios, amps, taus):
        f = f0 * r * (1.0 + rng.uniform(-0.004, 0.004))
        if f > 0.45 * SR:
            continue
        sig += a * np.sin(TWO_PI * f * t + rng.uniform(0, TWO_PI)) * np.exp(-t / (tau * decay))
    hit = band_noise(rng, n, 2200.0, 9000.0) * np.exp(-t / 0.012) * 0.5 * bright
    sig = np.tanh((sig * 0.45 + hit) * 1.2) / 1.2
    return sig * env_ar(n, 0.0008, 0.03)


def cymbal_crash(dur=3.5, seed=0, decay=1.1, lo=2800.0, hi=12000.0):
    """Karanlık zil: geniş bant gürültü, yavaş sönüm + kısa parlak şahlanma."""
    n = int(dur * SR)
    t = np.arange(n) / SR
    rng = np.random.default_rng(seed)
    noise = band_noise(rng, n, lo, hi, order=1.5)
    sig = noise * (np.exp(-t / decay) + 0.5 * np.exp(-t / 0.08)) * env_ar(n, 0.004, 0.1)
    return sig * 0.5


def swell(dur=2.0, seed=0, lo=250.0, hi=5500.0, curve=2.2):
    """Ters zil/gürültü kabarması: bir ölçü başına doğru yükselir, tepe noktasında kesilir."""
    n = int(dur * SR)
    t = np.arange(n) / SR
    nz = band_noise(np.random.default_rng(seed), n, lo, hi, order=1.5)
    return nz * (t / dur) ** curve * env_ar(n, 0.001, 0.035) * 0.5


def drum_boom(f0=37.0, dur=3.0, seed=0, decay=1.1):
    """Uzak gök gürültüsü / büyük sub vuruşu."""
    n = int(dur * SR)
    t = np.arange(n) / SR
    rng = np.random.default_rng(seed)
    glide = 1.0 + 0.5 * np.exp(-t / 0.08)
    ph = TWO_PI * np.cumsum(f0 * glide) / SR
    body = np.sin(ph) * np.exp(-t / decay) + 0.5 * np.sin(1.5 * ph + 0.3) * np.exp(-t / (decay * 0.5))
    rumble = band_noise(rng, n, 30.0, 130.0) * np.exp(-t / 0.22) * 0.45
    sig = np.tanh((body + rumble) * 1.3) / 1.3
    return sig * env_ar(n, 0.003, 0.05)


def chains(dur=0.9, seed=0, grains=26):
    """Zincir şakırtısı: rastgele kısa metalik tanecikler."""
    n = int(dur * SR)
    out = np.zeros(n)
    rng = np.random.default_rng(seed)
    glen = int(0.05 * SR)
    tt = np.arange(glen) / SR
    for _ in range(grains):
        t0 = rng.uniform(0.0, dur * 0.75)
        g = band_noise(rng, glen, rng.uniform(1200, 2500), rng.uniform(4500, 8500)) \
            * np.exp(-tt / rng.uniform(0.006, 0.02)) * rng.uniform(0.2, 1.0)
        i0 = int(t0 * SR)
        m = min(glen, n - i0)
        if m > 0:
            out[i0:i0 + m] += g[:m]
    return out * 0.3


def drone_layer(f0, n, harmonics=((1, 1.0), (2, 0.5), (3, 0.33), (4, 0.25), (5, 0.2), (6, 0.16)),
                seed=0, beat_hz=0.16):
    """Döngü boyunca süren pedal tonu: her harmonik N örnekte tam sayı çevrim yapar (dikiş birebir),
    ikinci kopya ±beat_hz komşu çevrimle hafif vuruş verir."""
    t = np.arange(n) / n
    rng = np.random.default_rng(seed)
    sig = np.zeros(n)
    off = max(1, int(round(beat_hz * n / SR)))
    for k, a in harmonics:
        kk = int(round(f0 * k * n / SR))
        sig += a * np.sin(TWO_PI * kk * t + rng.uniform(0, TWO_PI))
        sig += 0.6 * a * np.sin(TWO_PI * (kk + off) * t + rng.uniform(0, TWO_PI))
    return sig


def loop_lfo(n, cycles=1.0, depth=0.3, phase=0.0):
    """Döngüyle uyumlu yavaş genlik salınımı (tam sayı çevrim → dikişsiz)."""
    t = np.arange(n) / n
    return 1.0 - depth * (0.5 + 0.5 * np.sin(TWO_PI * cycles * t + phase))


def bass_pulse(note, dur=0.8, vel=1.0, seed=0, bright=300.0, tau=0.45, attack=0.012):
    """Alt tel: testere gövde + sinüs sub; yumuşak atak, hızlı sönüm."""
    f0 = hz(note)
    n = max(32, int(dur * SR))
    t = np.arange(n) / SR
    rng = np.random.default_rng(seed)
    ph = rng.uniform(0, 1) + f0 * t
    body = 0.55 * osc(saw_table(f0, bright), ph) + 0.85 * np.sin(TWO_PI * f0 * t)
    body += 0.25 * np.sin(TWO_PI * 2.0 * f0 * t + 0.4)
    env = (1.0 - np.exp(-t / attack)) * np.exp(-t / tau) * env_ar(n, 0.001, min(0.08, dur * 0.25))
    sig = np.tanh(body * 1.2) / 1.2
    return sig * env * vel


# ═══════════════════════════════════════════════════════════════════════════════════
#  Partisyon ve vurma kiti
# ═══════════════════════════════════════════════════════════════════════════════════
class Score:
    """Döngü ızgarası: bpm, ölçü sayısı → örnek sayısı N ve bar/beat → örnek dönüşümü."""

    def __init__(self, key, stem, title, bpm, bars, beats_per_bar=4):
        self.key = key
        self.stem = stem
        self.title = title
        self.bpm = float(bpm)
        self.bars = bars
        self.bpb = beats_per_bar
        self.beat = 60.0 / self.bpm
        self.bar_len = self.beat * beats_per_bar
        self.dur = self.bars * self.bar_len
        self.n = int(round(self.dur * SR))
        self.buses = {}

    def bus(self, name):
        b = self.buses.get(name)
        if b is None:
            b = Bus(self.n)
            self.buses[name] = b
        return b

    def s(self, bar, beat=0.0):
        return int(round((bar * self.bpb + beat) * self.beat * SR))


class Kit:
    """Vurma sesleri: her tür için 2-3 varyant; her vuruş rastgele varyant ve ±%6 hızla çalar."""

    def __init__(self, seed=0):
        self.rng = np.random.default_rng(seed)
        self.sounds = {}

    def add(self, name, *arrs):
        self.sounds[name] = list(arrs)

    def hit(self, bus, sc, bar, beat, name, vel=1.0, gain=1.0, pan=0.0, offset=0.0):
        arrs = self.sounds[name]
        a = arrs[int(self.rng.integers(0, len(arrs)))]
        v = vel * self.rng.uniform(0.94, 1.06)
        bus.add(sc.s(bar, beat) + int(round(offset * SR)), a, gain=gain * v, pan=pan)


def _place(fn, bus, sc, notes, bar, nbars, gain, seed, tail=0.0, **kw):
    """Bir akoru/nota kümesini ölçüye yerleştirir (her notaya ayrı tohum)."""
    start = sc.s(bar)
    dur = nbars * sc.bar_len + tail
    for i, nt in enumerate(notes):
        bus.add(start, fn(nt, dur, seed=seed + 17 * i, **kw), gain=gain)


def _oct(nt, k):
    return nt[:-1] + str(int(nt[-1]) + k)


# ═══════════════════════════════════════════════════════════════════════════════════
#  1) SAVAŞ — 80 BPM, 18 ölçü, 54,000 sn, Re minör (Frigyen renkli)
# ═══════════════════════════════════════════════════════════════════════════════════
def build_combat():
    sc = Score("combat", "music_combat_loop", "Savaş odası", 80.0, 18)
    n = sc.n

    # ── Pedal / drone: D1 + D2 + A2, 2 ölçüde bir nefes ─────────────────────────
    dr = sc.bus("drone")
    d = drone_layer(hz("D1"), n, harmonics=((1, 1.0), (2, 0.35)), seed=11, beat_hz=0.11)
    d += 0.55 * drone_layer(hz("D2"), n, harmonics=((1, 1.0), (2, 0.5), (3, 0.3), (4, 0.18), (5, 0.1)), seed=12, beat_hz=0.17)
    d += 0.35 * drone_layer(hz("A2"), n, harmonics=((1, 1.0), (2, 0.45), (3, 0.22), (4, 0.1)), seed=13, beat_hz=0.23)
    env = np.ones(n)
    for bar in range(sc.bars):
        env[sc.s(bar): sc.s(bar + 1)] = 0.72 if bar in (4, 5, 6, 7) else 1.0
    env = uniform_filter1d(env, size=int(0.4 * SR), mode="wrap")
    env *= loop_lfo(n, cycles=9.0, depth=0.22, phase=0.7)
    dr.add(0, np.stack([d * env, d * env], axis=1), gain=0.13)

    # ── Akor yürüyüşü ─────────────────────────────────────────────────────────────
    prog = ["Dm"] * 4 + ["Bb"] * 2 + ["C"] * 2 + ["Dm"] * 4 + ["Eb"] * 2 + ["Dm"] * 2 + ["A"] * 2

    # ── Alt telli ostinato (8'lik spiccato; Frigyen komşu sesler) ───────────────
    ost = sc.bus("ost")
    motif = {
        "Dm": ["D2", "D2", "Eb2", "D2", "D2", "D2", "C2", "D2"],
        "Bb": ["Bb1", "Bb1", "C2", "Bb1", "Bb1", "Bb1", "D2", "Bb1"],
        "C": ["C2", "C2", "D2", "C2", "C2", "C2", "Bb1", "C2"],
        "Eb": ["Eb2", "Eb2", "F2", "Eb2", "Eb2", "Eb2", "D2", "Eb2"],
        "A": ["A1", "A1", "Bb1", "A1", "A1", "A1", "C#2", "A1"],
    }
    vel8 = [1.0, 0.58, 0.76, 0.62, 0.92, 0.58, 0.80, 0.66]
    for bar, ch in enumerate(prog):
        for i, nt in enumerate(motif[ch]):
            v = vel8[i]
            ost.add(sc.s(bar, i * 0.5), strings(nt, 0.30, vel=v, bright=2500.0, voices=4, spread=0.4, detune=6.0,
                                                 seed=1000 + bar * 13 + i, spiccato=True, tau=0.095, bow=0.15), gain=0.30)
            if bar >= 8:
                ost.add(sc.s(bar, i * 0.5), strings(_oct(nt, 1), 0.28, vel=v, bright=3000.0, voices=3, spread=0.55, detune=5.0,
                                                    seed=5000 + bar * 13 + i, spiccato=True, tau=0.08, bow=0.12), gain=0.16)

    # ── Bas: kök vuruşları + alt oktav sub ──────────────────────────────────────
    bass = sc.bus("bass")
    roots = {"Dm": "D2", "Bb": "Bb1", "C": "C2", "Eb": "Eb2", "A": "A1"}
    for bar, ch in enumerate(prog):
        for beat, v in ((0.0, 1.0), (2.0, 0.8)):
            bass.add(sc.s(bar, beat), bass_pulse(roots[ch], 0.8, vel=v, seed=700 + bar), gain=0.30)
        sub = _oct(roots[ch], -1)
        if hz(sub) < 33.0:
            sub = roots[ch]
        bass.add(sc.s(bar, 0.0), bass_pulse(sub, 1.2, vel=0.9, seed=800 + bar, bright=140.0, tau=0.6), gain=0.22)

    # ── Orta yaylı akorları (Bb–C, Eb–Dm, A) ────────────────────────────────────
    pad = sc.bus("pad")
    for bar, nb, notes in ((4, 2, ["Bb2", "F3", "Bb3", "D4"]), (6, 2, ["C3", "G3", "C4", "E4"]),
                           (12, 2, ["Eb3", "Bb3", "Eb4", "G4"]), (14, 2, ["D3", "A3", "D4", "F4"]),
                           (16, 2, ["A2", "E3", "A3", "C#4"])):
        _place(strings, pad, sc, notes, bar, nb, 0.16, 2000 + bar * 31, tail=0.35, attack=0.22, release=0.45,
               bright=1500.0, voices=3, spread=0.7, detune=6.0, vib=0.003)

    # ── Tiz yaylı pedalları (8-11 Dm, 12-13 Eb, 14-15 Dm, 16-17 A) ──────────────
    hi = sc.bus("hi")
    for bar, nb, notes, g in ((8, 4, ["D4", "A4"], 0.10), (12, 2, ["G4", "Bb4"], 0.11),
                              (14, 2, ["F4", "A4"], 0.11), (16, 2, ["A4", "C#5"], 0.12)):
        _place(strings, hi, sc, notes, bar, nb, g, 3000 + bar * 31, tail=0.3, attack=0.5, release=0.7,
               bright=2400.0, voices=3, spread=0.75, detune=5.0, vib=0.004, tremolo=0.22)

    # ── Koro (oh → oo → ah) ─────────────────────────────────────────────────────
    coh, coo, cah = sc.bus("choir_oh"), sc.bus("choir_oo"), sc.bus("choir_ah")
    _place(choir_raw, coh, sc, ["Bb2", "F3", "Bb3", "D4"], 4, 2, 0.15, 4000, tail=0.4, attack=0.5, release=0.7)
    _place(choir_raw, coh, sc, ["C3", "G3", "C4", "E4"], 6, 2, 0.15, 4100, tail=0.4, attack=0.3, release=0.6)
    _place(choir_raw, coo, sc, ["D3", "A3", "D4", "A4"], 8, 4, 0.13, 4200, tail=0.4, attack=0.7, release=0.8)
    _place(choir_raw, cah, sc, ["Eb3", "Bb3", "Eb4", "G4"], 12, 2, 0.15, 4300, tail=0.4, attack=0.35, release=0.6)
    _place(choir_raw, cah, sc, ["D3", "A3", "D4", "F4"], 14, 2, 0.15, 4400, tail=0.4, attack=0.25, release=0.5)
    _place(choir_raw, cah, sc, ["A3", "E4", "A4", "C#5"], 16, 2, 0.17, 4500, tail=0.4, attack=0.3, release=0.5)

    # ── Pirinç: son perde (Eb → Dm → A) kabaran akorlar ─────────────────────────
    br = sc.bus("brass")
    _place(brass, br, sc, ["Eb3", "Bb3"], 12, 2, 0.30, 5100, tail=0.3, attack=0.25, release=0.3, swell=0.5)
    _place(brass, br, sc, ["D3", "A3"], 14, 2, 0.30, 5200, tail=0.3, attack=0.2, release=0.3, swell=0.5)
    _place(brass, br, sc, ["A2", "E3", "A3"], 16, 2, 0.34, 5300, tail=0.25, attack=0.25, release=0.25, swell=0.6)

    # ── Vurmalar ────────────────────────────────────────────────────────────────
    kit = Kit(seed=77)
    kit.add("taiko", drum_taiko(56.0, 1.2, seed=1, punch=1.0, decay=0.30),
            drum_taiko(56.0, 1.2, seed=2, punch=1.06, decay=0.31),
            drum_taiko(56.0, 1.2, seed=3, punch=0.96, decay=0.29))
    kit.add("tom", drum_taiko(94.0, 0.8, seed=4, punch=0.85, decay=0.16, bright=1.3),
            drum_taiko(94.0, 0.8, seed=5, punch=0.9, decay=0.17, bright=1.25))
    kit.add("tom2", drum_taiko(128.0, 0.6, seed=6, punch=0.7, decay=0.11, bright=1.45),
            drum_taiko(128.0, 0.6, seed=7, punch=0.75, decay=0.12, bright=1.4))
    kit.add("kick", drum_kick(48.0, 0.9, seed=8, punch=1.0), drum_kick(48.0, 0.9, seed=9, punch=1.05))
    kit.add("snare", drum_snare(0.5, seed=10, tone=168.0), drum_snare(0.5, seed=11, tone=162.0))
    kit.add("anvil", drum_anvil(520.0, 1.5, seed=12), drum_anvil(520.0, 1.5, seed=13, decay=0.92))
    kit.add("anvil_hi", drum_anvil(880.0, 1.1, seed=14, decay=0.6), drum_anvil(830.0, 1.1, seed=15, decay=0.55))
    kit.add("boom", drum_boom(37.0, 3.0, seed=16), drum_boom(37.0, 3.0, seed=17, decay=1.0))
    kit.add("crash", cymbal_crash(3.6, seed=18), cymbal_crash(3.6, seed=19, decay=1.0))
    kit.add("chain", chains(0.9, seed=20), chains(0.9, seed=21))

    dm, pc, bl, fx = sc.bus("drums"), sc.bus("perc"), sc.bus("bell"), sc.bus("fx")

    def pat(bus, bar, pattern, name, gain=1.0, pan=0.0, vel=1.0):
        for i, ch in enumerate(pattern):
            if ch in "123456789":
                kit.hit(bus, sc, bar, i * 0.25, name, vel=(int(ch) / 9.0) * vel, gain=gain, pan=pan)

    taiko_pats = [
        "9...4...8...4.6.", "9...4...8...4.6.", "9...4...8...4.6.", "9...4...8...4567",
        "9...4...8.4.5.6.", "9...4...8...4.6.", "9...4...8.4.5.6.", "9...4...8..45678",
        "9...4.6.8...4.6.", "9...4.6.8...4.6.", "9...4.6.8...4.6.", "9...4.6.8..45678",
        "9...4.6.8...4.6.", "9...4.6.8...4.6.", "9...4...8...4.6.", "9..4..6.8..4.678",
        "9...4...8...4.6.", "9...4...8.456789",
    ]
    for bar in range(sc.bars):
        pat(dm, bar, taiko_pats[bar], "taiko", gain=0.95)
        pat(dm, bar, "8...............", "kick", gain=0.45)
    for bar in range(4, 8):
        pat(dm, bar, ".5.5.5.5.5.5.5.5.", "tom", gain=0.40)
        pat(dm, bar, "...6.......6....", "snare", gain=0.48)
    for bar in range(8, 12):
        pat(dm, bar, "..4...4...4...4.", "tom", gain=0.40)
        pat(dm, bar, "...6..2....6..2.", "snare", gain=0.48)
    for bar in range(12, 16):
        pat(dm, bar, ".5.5.5.5.5.5.5.5.", "tom", gain=0.42)
        pat(dm, bar, "...6.......6....", "snare", gain=0.52)
    for bar in (16, 17):
        pat(dm, bar, "..5...5...5...56", "tom", gain=0.44)
        pat(dm, bar, "...6.......6.6..", "snare", gain=0.52)
    pat(dm, 7, "..............67", "tom2", gain=0.45)
    pat(dm, 11, "............3456", "tom2", gain=0.45)
    pat(dm, 15, "............5678", "tom2", gain=0.50)
    pat(dm, 17, "..........6789..", "tom2", gain=0.45)

    # örs / çelik / zil / zincir
    kit.hit(pc, sc, 4, 0.0, "anvil", vel=0.55, gain=0.42, pan=-0.25)
    kit.hit(pc, sc, 8, 0.0, "anvil", vel=0.70, gain=0.42, pan=0.20)
    kit.hit(pc, sc, 12, 0.0, "anvil", vel=0.75, gain=0.44, pan=-0.20)
    kit.hit(pc, sc, 12, 2.5, "anvil", vel=0.50, gain=0.42, pan=0.25)
    kit.hit(pc, sc, 16, 0.0, "anvil", vel=0.65, gain=0.42, pan=0.15)
    kit.hit(pc, sc, 6, 3.5, "anvil_hi", vel=0.42, gain=0.34, pan=0.45)
    kit.hit(pc, sc, 10, 3.5, "anvil_hi", vel=0.40, gain=0.34, pan=-0.45)
    kit.hit(pc, sc, 14, 3.5, "anvil_hi", vel=0.45, gain=0.34, pan=0.4)
    kit.hit(pc, sc, 8, 0.0, "crash", vel=0.42, gain=0.40, pan=0.0)
    kit.hit(pc, sc, 16, 0.0, "crash", vel=0.38, gain=0.40, pan=0.0)
    kit.hit(pc, sc, 3, 3.25, "chain", vel=0.32, gain=0.34, pan=0.45)
    kit.hit(pc, sc, 11, 3.25, "chain", vel=0.30, gain=0.34, pan=-0.45)
    kit.hit(pc, sc, 15, 2.5, "chain", vel=0.30, gain=0.34, pan=0.3)
    for bar, seed, g in ((0, 31, 0.5), (8, 32, 0.45), (12, 33, 0.45), (16, 34, 0.45)):
        sw = swell(1.6, seed=seed)
        fx.add(sc.s(bar, 0.0) - len(sw), sw, gain=g, pan=0.0)
    # büyük boom'lar
    for bar in (0, 8, 12, 16):
        kit.hit(dm, sc, bar, 0.0, "boom", vel=0.85, gain=0.75)

    # ── Çanlar (seyrek) ─────────────────────────────────────────────────────────
    for bar, nt, v, pan in ((0, "D4", 0.30, -0.15), (8, "F4", 0.26, 0.2), (12, "Eb4", 0.28, -0.2), (16, "A3", 0.26, 0.15)):
        bl.add(sc.s(bar, 0.0), bell(nt, 7.0, seed=600 + bar, kind="church", decay=1.0), gain=v, pan=pan)
    bl.add(sc.s(6, 3.0), bell("E5", 4.0, seed=650, kind="small", decay=0.9), gain=0.13, pan=0.35)

    spec = [
        ("drone", -8.5, 0.08, 0.0, g_chain(g_hp(28.0), g_lp(240.0, 2.0))),
        ("bass", 3.5, 0.0, 0.04, g_chain(g_hp(30.0), g_lp(320.0, 2.0))),
        ("ost", 7.0, 0.14, 0.12, g_chain(g_hp(45.0), g_peak(220.0, 2.0, 0.8), g_lp(4200.0, 1.5))),
        ("pad", -5.5, 0.30, 0.08, g_chain(g_hp(120.0), g_lp(3600.0, 1.5))),
        ("hi", 0.0, 0.40, 0.08, g_chain(g_hp(200.0), g_shelf_hi(2600.0, 2.5), g_lp(7200.0, 1.5))),
        ("choir_oh", -7.5, 0.55, 0.0, vowel_eq("oh")),
        ("choir_ah", -12.0, 0.55, 0.0, vowel_eq("ah")),
        ("choir_oo", -9.5, 0.55, 0.0, vowel_eq("oo")),
        ("brass", -9.0, 0.35, 0.08, None),
        ("drums", -9.0, 0.10, 0.28, g_chain(g_hp(42.0), g_peak(80.0, 0.5, 1.0), g_lp(9000.0, 1.0))),
        ("perc", 6.0, 0.45, 0.15, g_chain(g_hp(180.0), g_shelf_hi(3000.0, 2.0), g_lp(11000.0, 1.0))),
        ("bell", 6.0, 0.70, 0.0, g_chain(g_hp(140.0), g_shelf_hi(2400.0, 2.0), g_lp(9000.0, 1.0))),
        ("fx", 3.0, 0.50, 0.0, g_chain(g_hp(150.0), g_lp(6500.0, 1.0))),
    ]
    return sc, spec


# ═══════════════════════════════════════════════════════════════════════════════════
#  2) SAVAŞ YOĞUNLUK KATMANI — aynı ızgara (80 BPM, 18 ölçü), tabana EKLEME
# ═══════════════════════════════════════════════════════════════════════════════════
def build_combat_layer():
    sc = Score("combat_layer", "music_combat_intensity_loop", "Savaş yoğunluk katmanı", 80.0, 18)
    prog = ["Dm"] * 4 + ["Bb"] * 2 + ["C"] * 2 + ["Dm"] * 4 + ["Eb"] * 2 + ["Dm"] * 2 + ["A"] * 2

    # ── Savaş davulları: çift hızda tomlar + trampet + örs ──────────────────────
    kit = Kit(seed=177)
    kit.add("tom", drum_taiko(94.0, 0.8, seed=41, punch=0.85, decay=0.15, bright=1.35),
            drum_taiko(94.0, 0.8, seed=42, punch=0.9, decay=0.16, bright=1.3))
    kit.add("tom2", drum_taiko(128.0, 0.6, seed=43, punch=0.7, decay=0.10, bright=1.5),
            drum_taiko(128.0, 0.6, seed=44, punch=0.75, decay=0.11, bright=1.45))
    kit.add("snare", drum_snare(0.45, seed=45, tone=172.0), drum_snare(0.45, seed=46, tone=166.0))
    kit.add("anvil_hi", drum_anvil(900.0, 1.0, seed=47, decay=0.55), drum_anvil(860.0, 1.0, seed=48, decay=0.5))
    kit.add("crash", cymbal_crash(3.2, seed=49, decay=0.9), cymbal_crash(3.2, seed=50, decay=0.85))
    kit.add("chain", chains(0.9, seed=51), chains(0.9, seed=52))
    dm, pc, fx = sc.bus("drums"), sc.bus("perc"), sc.bus("fx")

    def pat(bus, bar, pattern, name, gain=1.0, pan=0.0, vel=1.0):
        for i, ch in enumerate(pattern):
            if ch in "123456789":
                kit.hit(bus, sc, bar, i * 0.25, name, vel=(int(ch) / 9.0) * vel, gain=gain, pan=pan)

    for bar in range(sc.bars):
        pat(dm, bar, "5...5...5...5...", "tom", gain=0.42)
        pat(dm, bar, "..4...4...4...4.", "tom2", gain=0.36)
        pat(dm, bar, "...6.......6....", "snare", gain=0.48)
        pat(dm, bar, "..2...2...2...2.", "snare", gain=0.30)
    for bar in (7, 15):
        pat(dm, bar, "..............56", "tom2", gain=0.40)
    for i, bar in enumerate(range(0, 18, 2)):
        kit.hit(pc, sc, bar, 0.0, "anvil_hi", vel=0.34, gain=0.30, pan=0.35 if i % 2 else -0.35)
    kit.hit(pc, sc, 0, 0.0, "crash", vel=0.30, gain=0.34)
    kit.hit(pc, sc, 8, 0.0, "crash", vel=0.32, gain=0.34)
    kit.hit(pc, sc, 4, 3.0, "chain", vel=0.30, gain=0.30, pan=0.4)
    kit.hit(pc, sc, 12, 3.0, "chain", vel=0.30, gain=0.30, pan=-0.4)
    for bar, seed in ((4, 61), (8, 62), (12, 63)):
        sw = swell(1.4, seed=seed)
        fx.add(sc.s(bar, 0.0) - len(sw), sw, gain=0.34)

    # ── Üst oktav yaylı itişi (8'lik spiccato, akora göre 5'li–kök) ─────────────
    drive = sc.bus("drive")
    pair = {"Dm": ("A3", "D4"), "Bb": ("F3", "Bb3"), "C": ("G3", "C4"), "Eb": ("Bb3", "Eb4"), "A": ("E3", "A3")}
    vel8 = [1.0, 0.55, 0.72, 0.58, 0.9, 0.55, 0.72, 0.62]
    for bar, ch in enumerate(prog):
        f_, r_ = pair[ch]
        for i in range(8):
            nt = f_ if i % 2 == 0 else r_
            drive.add(sc.s(bar, i * 0.5), strings(nt, 0.22, vel=vel8[i], bright=3200.0, voices=3, spread=0.5, detune=5.0,
                                                  seed=7000 + bar * 13 + i, spiccato=True, tau=0.06, bow=0.12), gain=0.15)

    # ── Titreşen tiz yaylılar: D5 + A5, bölüm bölüm kabarır ─────────────────────
    tr = sc.bus("trem")
    for bar, nb, g in ((0, 2, 0.07), (2, 2, 0.075), (4, 2, 0.085), (6, 2, 0.09), (8, 2, 0.10),
                       (10, 2, 0.105), (12, 2, 0.11), (14, 2, 0.115), (16, 2, 0.12)):
        _place(strings, tr, sc, ["D5", "A5"], bar, nb, g, 7500 + bar * 31, tail=0.15, attack=0.18, release=0.25,
               bright=3400.0, voices=3, spread=0.7, detune=4.0, vib=0.004, tremolo=0.5)

    # ── Pirinç darbeleri (her ölçü 1. ve 2.5 vuruş) ─────────────────────────────
    br = sc.bus("brass")
    chord_brass = {"Dm": ["D3", "A3", "D4"], "Bb": ["Bb2", "F3", "Bb3"], "C": ["C3", "G3", "C4"],
                   "Eb": ["Eb3", "Bb3", "Eb4"], "A": ["A2", "E3", "A3"]}
    for bar, ch in enumerate(prog):
        for beat, v in ((0.0, 0.9), (2.5, 0.7)):
            for i, nt in enumerate(chord_brass[ch]):
                br.add(sc.s(bar, beat), brass(nt, 0.42, vel=v, attack=0.025, release=0.10, bright=2600.0,
                                              voices=2, detune=4.0, seed=8000 + bar * 19 + i), gain=0.16)

    # ── Koro: üstte "ah" hattı ───────────────────────────────────────────────────
    ca = sc.bus("choir_ah")
    _place(choir_raw, ca, sc, ["A4"], 8, 4, 0.11, 8500, tail=0.3, attack=0.5, release=0.6)
    _place(choir_raw, ca, sc, ["Bb4"], 12, 2, 0.11, 8600, tail=0.3, attack=0.3, release=0.5)
    _place(choir_raw, ca, sc, ["A4"], 14, 2, 0.11, 8700, tail=0.3, attack=0.25, release=0.45)
    _place(choir_raw, ca, sc, ["A4", "C#5"], 16, 2, 0.12, 8800, tail=0.3, attack=0.3, release=0.45)

    # ── Seyrek çelik/çan tıngırtıları ───────────────────────────────────────────
    bl = sc.bus("bell")
    for bar in (2, 6, 10, 14):
        bl.add(sc.s(bar, 2.0), bell("D6", 3.5, seed=900 + bar, kind="small", decay=0.7), gain=0.10, pan=0.3 if bar % 4 == 2 else -0.3)

    spec = [
        ("drums", 5.5, 0.12, 0.25, g_chain(g_hp(50.0), g_lp(9000.0, 1.0))),
        ("perc", 10.0, 0.40, 0.15, g_chain(g_hp(250.0), g_shelf_hi(3200.0, 2.0), g_lp(11000.0, 1.0))),
        ("fx", 6.5, 0.45, 0.0, g_chain(g_hp(200.0), g_lp(7000.0, 1.0))),
        ("drive", 10.5, 0.20, 0.10, g_chain(g_hp(140.0), g_peak(600.0, 2.0, 0.8), g_lp(5500.0, 1.5))),
        ("trem", -1.5, 0.45, 0.10, g_chain(g_hp(400.0), g_shelf_hi(3200.0, 2.0), g_lp(8000.0, 1.5))),
        ("brass", -2.5, 0.35, 0.10, g_chain(g_hp(100.0), g_lp(6000.0, 1.0))),
        ("choir_ah", -9.5, 0.55, 0.0, vowel_eq("ah", top=5000.0, low=250.0)),
        ("bell", 13.0, 0.60, 0.0, g_chain(g_hp(400.0), g_shelf_hi(2800.0, 2.0), g_lp(10000.0, 1.0))),
    ]
    return sc, spec


# ═══════════════════════════════════════════════════════════════════════════════════
#  3) BOSS — 72 BPM, 16 ölçü, 53,333 sn, Re minör + triton (La♭)
# ═══════════════════════════════════════════════════════════════════════════════════
def build_boss():
    sc = Score("boss", "music_boss_loop", "Boss", 72.0, 16)
    n = sc.n

    # ── Derin pedal: D1 + D2 + A2 + sessiz triton (La♭3) ────────────────────────
    dr = sc.bus("drone")
    d = drone_layer(hz("D1"), n, harmonics=((1, 1.0), (2, 0.4)), seed=21, beat_hz=0.09)
    d += 0.6 * drone_layer(hz("D2"), n, harmonics=((1, 1.0), (2, 0.55), (3, 0.32), (4, 0.2), (5, 0.12)), seed=22, beat_hz=0.14)
    d += 0.38 * drone_layer(hz("A2"), n, harmonics=((1, 1.0), (2, 0.45), (3, 0.25), (4, 0.12)), seed=23, beat_hz=0.21)
    trit = drone_layer(hz("Ab3"), n, harmonics=((1, 1.0), (2, 0.3), (3, 0.15)), seed=24, beat_hz=0.27)
    env = np.ones(n)
    for bar in range(sc.bars):
        env[sc.s(bar): sc.s(bar + 1)] = 0.78 if bar in (4, 5) else (0.86 if bar == 15 else 1.0)
    env = uniform_filter1d(env, size=int(0.5 * SR), mode="wrap")
    env *= loop_lfo(n, cycles=4.0, depth=0.2, phase=0.3)
    t_env = loop_lfo(n, cycles=4.0, depth=0.55, phase=2.1)
    dr.add(0, np.stack([d * env, d * env], axis=1), gain=0.16)
    dr.add(0, np.stack([trit * t_env, trit * t_env * 0.9], axis=1), gain=0.035)

    prog = ["Dm"] * 4 + ["Bb"] * 2 + ["Eb"] * 2 + ["Dm"] * 4 + ["Bb"] * 2 + ["C"] + ["A"]

    # ── Ağır alt tel ostinatosu (8'lik, uzun yay; 5 ses) ────────────────────────
    ost = sc.bus("ost")
    motif = {
        "Dm": ["D2", "D2", "Eb2", "D2", "D2", "D2", "C2", "D2"],
        "Bb": ["Bb1", "Bb1", "C2", "Bb1", "Bb1", "Bb1", "D2", "Bb1"],
        "Eb": ["Eb2", "Eb2", "F2", "Eb2", "Eb2", "Eb2", "D2", "Eb2"],
        "C": ["C2", "C2", "D2", "C2", "C2", "C2", "Bb1", "C2"],
        "A": ["A1", "A1", "Bb1", "A1", "A1", "A1", "C#2", "A1"],
    }
    vel8 = [1.0, 0.52, 0.82, 0.58, 0.96, 0.52, 0.86, 0.7]
    for bar, ch in enumerate(prog):
        for i, nt in enumerate(motif[ch]):
            v = vel8[i]
            ost.add(sc.s(bar, i * 0.5), strings(nt, 0.36, vel=v, bright=1900.0, voices=5, spread=0.4, detune=7.0,
                                                 seed=1100 + bar * 13 + i, spiccato=True, tau=0.15, bow=0.18), gain=0.34)
            if i in (0, 4):
                low = _oct(nt, -1)
                if hz(low) >= 33.0:
                    ost.add(sc.s(bar, i * 0.5), strings(low, 0.42, vel=v, bright=1200.0, voices=3, spread=0.25, detune=6.0,
                                                         seed=6100 + bar * 13 + i, spiccato=True, tau=0.2, bow=0.2), gain=0.20)

    # ── Bas: ağır kök vuruşları ──────────────────────────────────────────────────
    bass = sc.bus("bass")
    roots = {"Dm": "D2", "Bb": "Bb1", "Eb": "Eb2", "C": "C2", "A": "A1"}
    for bar, ch in enumerate(prog):
        for beat, v in ((0.0, 1.0), (1.5, 0.65), (2.0, 0.9), (3.5, 0.6)):
            bass.add(sc.s(bar, beat), bass_pulse(roots[ch], 0.9, vel=v, seed=1700 + bar * 5 + int(beat * 2), tau=0.5), gain=0.30)

    # ── Alçak pirinç: uzun kabaran akorlar ───────────────────────────────────────
    br = sc.bus("brass")
    for bar, nb, notes, g, sw in ((0, 4, ["D2", "A2", "D3"], 0.34, 0.55), (4, 2, ["Bb2", "F3", "Bb3"], 0.34, 0.5),
                                  (6, 2, ["Eb2", "Bb2", "Eb3"], 0.36, 0.55), (8, 4, ["D2", "A2", "D3"], 0.34, 0.6),
                                  (12, 2, ["Bb2", "F3", "Bb3"], 0.34, 0.5), (14, 1, ["C3", "G3", "C4"], 0.36, 0.6),
                                  (15, 1, ["A2", "E3", "A3"], 0.38, 0.7)):
        _place(brass, br, sc, notes, bar, nb, g, 2300 + bar * 31, tail=0.35, attack=0.35, release=0.35, swell=sw, bright=1900.0)
    # son ölçü pirinç darbeleri (geri dönüşü hazırlar)
    for beat, v in ((2.5, 0.8), (3.0, 0.9), (3.5, 1.0)):
        for i, nt in enumerate(["A2", "E3", "A3"]):
            br.add(sc.s(15, beat), brass(nt, 0.38, vel=v, attack=0.025, release=0.1, bright=2400.0, voices=2,
                                          seed=2600 + i * 7 + int(beat * 4)), gain=0.30)

    # ── Alçak koro: "oh" / "oo" kümeleri ────────────────────────────────────────
    coh, coo = sc.bus("choir_oh"), sc.bus("choir_oo")
    _place(choir_raw, coh, sc, ["D3", "A3", "D4"], 0, 4, 0.16, 3000, tail=0.5, attack=0.7, release=0.8)
    _place(choir_raw, coh, sc, ["Bb2", "F3", "Bb3", "D4"], 4, 2, 0.16, 3100, tail=0.5, attack=0.5, release=0.7)
    _place(choir_raw, coh, sc, ["Eb3", "Bb3", "Eb4"], 6, 2, 0.16, 3200, tail=0.5, attack=0.4, release=0.6)
    _place(choir_raw, coo, sc, ["D3", "A3", "D4", "Eb4"], 8, 4, 0.15, 3300, tail=0.5, attack=0.7, release=0.8)
    _place(choir_raw, coh, sc, ["Bb3", "D4", "F4"], 12, 2, 0.17, 3400, tail=0.5, attack=0.4, release=0.6)
    _place(choir_raw, coh, sc, ["C4", "E4", "G4"], 14, 1, 0.18, 3500, tail=0.4, attack=0.25, release=0.4)
    _place(choir_raw, coh, sc, ["A3", "E4", "A4"], 15, 1, 0.20, 3600, tail=0.4, attack=0.25, release=0.35)

    # ── Yaylı tiz pedalları (az; taban karanlık kalsın) ─────────────────────────
    hi = sc.bus("hi")
    _place(strings, hi, sc, ["A4"], 8, 4, 0.08, 3700, tail=0.3, attack=0.8, release=0.9, bright=2200.0, voices=3,
           spread=0.7, detune=5.0, vib=0.004, tremolo=0.25)
    _place(strings, hi, sc, ["A4", "C#5"], 15, 1, 0.10, 3800, tail=0.25, attack=0.4, release=0.3, bright=2400.0, voices=3,
           spread=0.7, detune=5.0, vib=0.004, tremolo=0.3)

    # ── Vurmalar: ağır yarı-zamanlı taiko + boom + örs + zincir ─────────────────
    kit = Kit(seed=277)
    kit.add("taiko", drum_taiko(49.0, 1.6, seed=71, punch=1.1, decay=0.42),
            drum_taiko(49.0, 1.6, seed=72, punch=1.16, decay=0.44),
            drum_taiko(49.0, 1.6, seed=73, punch=1.05, decay=0.40))
    kit.add("tom", drum_taiko(88.0, 1.0, seed=74, punch=0.85, decay=0.20, bright=1.25),
            drum_taiko(88.0, 1.0, seed=75, punch=0.9, decay=0.21, bright=1.2))
    kit.add("kick", drum_kick(42.0, 1.1, seed=76, punch=1.0, decay=0.32), drum_kick(42.0, 1.1, seed=77, punch=1.05, decay=0.33))
    kit.add("snare", drum_snare(0.6, seed=78, tone=150.0, tail=0.12), drum_snare(0.6, seed=79, tone=145.0, tail=0.11))
    kit.add("anvil", drum_anvil(470.0, 1.8, seed=80, decay=1.1), drum_anvil(470.0, 1.8, seed=81, decay=1.0))
    kit.add("anvil_hi", drum_anvil(820.0, 1.2, seed=82, decay=0.6), drum_anvil(780.0, 1.2, seed=83, decay=0.55))
    kit.add("boom", drum_boom(35.0, 3.4, seed=84, decay=1.25), drum_boom(35.0, 3.4, seed=85, decay=1.15))
    kit.add("crash", cymbal_crash(4.0, seed=86, decay=1.25), cymbal_crash(4.0, seed=87, decay=1.15))
    kit.add("chain", chains(1.0, seed=88), chains(1.0, seed=89))

    dm, pc, bl, fx = sc.bus("drums"), sc.bus("perc"), sc.bus("bell"), sc.bus("fx")

    def pat(bus, bar, pattern, name, gain=1.0, pan=0.0, vel=1.0):
        for i, ch in enumerate(pattern):
            if ch in "123456789":
                kit.hit(bus, sc, bar, i * 0.25, name, vel=(int(ch) / 9.0) * vel, gain=gain, pan=pan)

    taiko_pats = [
        "9.......8...6.5.", "9.......8...6.5.", "9.....6.8...6.5.", "9.......8..45678",
        "9.....6.8...6.5.", "9.....6.8...6.5.", "9.....6.8.6.5.6.", "9...6...8..45678",
        "9...5...8...6.56", "9...5.6.8...6.56", "9...5.6.8...6.56", "9...5.6.8..45678",
        "9.....6.8.6.5.6.", "9.....6.8.6.5.6.", "9...5.6.8.6.5678", "9..4..6.8465789.",
    ]
    for bar in range(sc.bars):
        pat(dm, bar, taiko_pats[bar], "taiko", gain=0.95)
        pat(dm, bar, "8...............", "kick", gain=0.55)
    for bar in range(8, 12):
        pat(dm, bar, "..4...4...4...4.", "tom", gain=0.38)
    for bar in range(8, 16):
        pat(dm, bar, "...6.......6....", "snare", gain=0.45)
    pat(dm, 15, "............3456", "tom", gain=0.45)
    kit.hit(pc, sc, 0, 0.0, "anvil", vel=0.80, gain=0.44, pan=-0.2)
    kit.hit(pc, sc, 8, 0.0, "anvil", vel=0.85, gain=0.44, pan=0.2)
    kit.hit(pc, sc, 12, 0.0, "anvil", vel=0.75, gain=0.44, pan=-0.15)
    kit.hit(pc, sc, 15, 2.5, "anvil", vel=0.65, gain=0.42, pan=0.25)
    for bar in (2, 6, 10, 14):
        kit.hit(pc, sc, bar, 3.5, "anvil_hi", vel=0.38, gain=0.32, pan=0.4 if bar % 4 == 2 else -0.4)
    kit.hit(pc, sc, 0, 0.0, "crash", vel=0.50, gain=0.42)
    kit.hit(pc, sc, 8, 0.0, "crash", vel=0.45, gain=0.42)
    kit.hit(pc, sc, 4, 2.5, "chain", vel=0.36, gain=0.36, pan=0.45)
    kit.hit(pc, sc, 12, 2.5, "chain", vel=0.36, gain=0.36, pan=-0.45)
    kit.hit(pc, sc, 14, 3.0, "chain", vel=0.32, gain=0.34, pan=0.3)
    for bar, seed, g in ((0, 91, 0.5), (4, 92, 0.42), (8, 93, 0.5), (12, 94, 0.45), (14, 95, 0.4)):
        sw = swell(2.0, seed=seed, lo=180.0, hi=4200.0, curve=2.4)
        fx.add(sc.s(bar, 0.0) - len(sw), sw, gain=g)
    for bar in (0, 4, 8, 12, 14):
        kit.hit(dm, sc, bar, 0.0, "boom", vel=0.9, gain=0.8)

    # ── Büyük çanlar: D3, La♭3 (triton), D3 ─────────────────────────────────────
    for bar, nt, v, pan in ((0, "D3", 0.36, -0.1), (8, "Ab3", 0.34, 0.15), (12, "D3", 0.30, -0.15)):
        bl.add(sc.s(bar, 0.0), bell(nt, 9.0, seed=1000 + bar, kind="church", decay=1.35), gain=v, pan=pan)
    bl.add(sc.s(6, 2.0), bell("Eb5", 5.0, seed=1050, kind="small", decay=1.0), gain=0.12, pan=0.3)

    spec = [
        ("drone", -9.5, 0.08, 0.0, g_chain(g_hp(26.0), g_lp(230.0, 2.0))),
        ("bass", 3.0, 0.0, 0.04, g_chain(g_hp(30.0), g_lp(300.0, 2.0))),
        ("ost", 3.5, 0.16, 0.12, g_chain(g_hp(38.0), g_peak(180.0, 2.0, 0.8), g_lp(3200.0, 1.5))),
        ("hi", 2.0, 0.40, 0.08, g_chain(g_hp(220.0), g_shelf_hi(2400.0, 2.5), g_lp(6200.0, 1.5))),
        ("choir_oh", -13.0, 0.55, 0.0, vowel_eq("oh")),
        ("choir_oo", -11.5, 0.55, 0.0, vowel_eq("oo")),
        ("brass", -13.0, 0.32, 0.08, g_chain(g_hp(45.0), g_lp(5000.0, 1.0))),
        ("drums", -9.5, 0.10, 0.28, g_chain(g_hp(40.0), g_peak(75.0, 0.5, 1.0), g_lp(9000.0, 1.0))),
        ("perc", 6.0, 0.48, 0.15, g_chain(g_hp(170.0), g_shelf_hi(3000.0, 2.0), g_lp(11000.0, 1.0))),
        ("bell", 6.0, 0.70, 0.0, g_chain(g_hp(110.0), g_shelf_hi(2200.0, 2.0), g_lp(8500.0, 1.0))),
        ("fx", 1.5, 0.50, 0.0, g_chain(g_hp(120.0), g_lp(6000.0, 1.0))),
    ]
    return sc, spec


def _melody(tokens):
    """8'lik ızgara: nota başlatır, '-' önceki notayı uzatır, '.' sus. Döner: (slot, uzunluk, notadır)."""
    out = []
    i = 0
    while i < len(tokens):
        tok = tokens[i]
        if tok in ("-", "."):
            i += 1
            continue
        j = i + 1
        while j < len(tokens) and tokens[j] == "-":
            j += 1
        out.append((i, j - i, tok))
        i = j
    return out


# ═══════════════════════════════════════════════════════════════════════════════════
#  4) BOSS 2. FAZ KATMANI — aynı ızgara (72 BPM, 16 ölçü), tabana EKLEME
# ═══════════════════════════════════════════════════════════════════════════════════
def build_boss_layer():
    sc = Score("boss_layer", "music_boss_phase2_loop", "Boss 2. faz katmanı", 72.0, 16)

    # ── Savaş davulları: 16'lık tomlar, çift vuruşlu trampet, örsler ────────────
    kit = Kit(seed=377)
    kit.add("tom", drum_taiko(88.0, 0.9, seed=101, punch=0.85, decay=0.18, bright=1.3),
            drum_taiko(88.0, 0.9, seed=102, punch=0.9, decay=0.19, bright=1.25))
    kit.add("tom2", drum_taiko(122.0, 0.7, seed=103, punch=0.75, decay=0.12, bright=1.45),
            drum_taiko(122.0, 0.7, seed=104, punch=0.8, decay=0.13, bright=1.4))
    kit.add("snare", drum_snare(0.5, seed=105, tone=158.0), drum_snare(0.5, seed=106, tone=152.0))
    kit.add("anvil_hi", drum_anvil(840.0, 1.2, seed=107, decay=0.6), drum_anvil(800.0, 1.2, seed=108, decay=0.55))
    kit.add("anvil", drum_anvil(500.0, 1.6, seed=109, decay=1.0), drum_anvil(500.0, 1.6, seed=110, decay=0.95))
    kit.add("crash", cymbal_crash(3.6, seed=111, decay=1.1), cymbal_crash(3.6, seed=112, decay=1.0))
    kit.add("chain", chains(1.0, seed=113), chains(1.0, seed=114))
    dm, pc, fx = sc.bus("drums"), sc.bus("perc"), sc.bus("fx")

    def pat(bus, bar, pattern, name, gain=1.0, pan=0.0, vel=1.0):
        for i, ch in enumerate(pattern):
            if ch in "123456789":
                kit.hit(bus, sc, bar, i * 0.25, name, vel=(int(ch) / 9.0) * vel, gain=gain, pan=pan)

    for bar in range(sc.bars):
        pat(dm, bar, "6..46..46..46..4", "tom", gain=0.42)
        pat(dm, bar, "..5...5...5...5.", "tom2", gain=0.34)
        pat(dm, bar, "...6.......6....", "snare", gain=0.50)
        pat(dm, bar, "..2...2...2...2.", "snare", gain=0.28)
    for bar in (7, 15):
        pat(dm, bar, "..........56789.", "tom2", gain=0.40)
    for i, bar in enumerate(range(0, 16, 2)):
        kit.hit(pc, sc, bar, 0.0, "anvil_hi", vel=0.38, gain=0.32, pan=0.4 if i % 2 else -0.4)
    kit.hit(pc, sc, 0, 0.0, "anvil", vel=0.5, gain=0.38, pan=-0.2)
    kit.hit(pc, sc, 8, 0.0, "anvil", vel=0.55, gain=0.38, pan=0.2)
    kit.hit(pc, sc, 0, 0.0, "crash", vel=0.38, gain=0.38)
    kit.hit(pc, sc, 8, 0.0, "crash", vel=0.38, gain=0.38)
    kit.hit(pc, sc, 4, 3.0, "chain", vel=0.34, gain=0.32, pan=0.4)
    kit.hit(pc, sc, 12, 3.0, "chain", vel=0.34, gain=0.32, pan=-0.4)
    for bar, seed in ((4, 121), (8, 122), (12, 123)):
        sw = swell(1.6, seed=seed, lo=200.0, hi=5200.0)
        fx.add(sc.s(bar, 0.0) - len(sw), sw, gain=0.36)

    # ── Titreşen tiz yaylılar: D5 + A5, bölüm bölüm kabarır ─────────────────────
    tr = sc.bus("trem")
    gains = {0: 0.075, 2: 0.08, 4: 0.085, 6: 0.09, 8: 0.10, 10: 0.105, 12: 0.11, 14: 0.12}
    for bar in range(0, 16, 2):
        _place(strings, tr, sc, ["D5", "A5"], bar, 2, gains[bar], 4000 + bar * 31, tail=0.15, attack=0.2, release=0.25,
               bright=3400.0, voices=3, spread=0.7, detune=4.0, vib=0.004, tremolo=0.5)

    # ── Yükselen melodi (kemanlar + alt oktav viyolalar + koro "ah") ────────────
    mel = [
        "D5 D5 E5 F5 E5 - D5 -",
        "D5 D5 F5 G5 F5 - E5 -",
        "A5 - G5 F5 G5 - F5 E5",
        "F5 E5 D5 E5 F5 - A5 -",
        "Bb5 - A5 G5 A5 - G5 F5",
        "G5 F5 E5 F5 G5 - Bb5 -",
        "Bb5 - A5 G5 A5 - G5 F5",
        "Eb5 F5 G5 A5 Bb5 - A5 G5",
        "D6 - C6 Bb5 A5 - G5 A5",
        "Bb5 - A5 G5 F5 - E5 F5",
        "G5 - A5 Bb5 A5 - G5 F5",
        "E5 F5 G5 A5 D5 - - -",
        "F5 - F5 G5 A5 - Bb5 -",
        "A5 G5 F5 G5 A5 - C6 -",
        "C6 - Bb5 A5 G5 - E5 G5",
        "A5 - G5 E5 C#5 - A4 -",
    ]
    vio, cahl = sc.bus("violins"), sc.bus("choir_ah")
    for bar, line in enumerate(mel):
        toks = line.split()
        for slot, length, nt in _melody(toks):
            beat = slot * 0.5
            dur = length * 0.5 * sc.beat * 0.93 + 0.05
            v = 0.92 if slot % 4 == 0 else 0.78
            vio.add(sc.s(bar, beat), strings(nt, dur, vel=v, attack=0.025, release=0.10, bright=4300.0, voices=4,
                                             spread=0.6, detune=5.0, vib=0.0038, seed=9000 + bar * 23 + slot), gain=0.21)
            vio.add(sc.s(bar, beat), strings(_oct(nt, -1), dur, vel=v, attack=0.03, release=0.10, bright=2800.0, voices=3,
                                             spread=0.5, detune=5.0, vib=0.003, seed=9500 + bar * 23 + slot), gain=0.11)
            cahl.add(sc.s(bar, beat), choir_raw(nt, dur + 0.05, vel=v * 0.9, attack=0.05, release=0.14, bright=3000.0,
                                                voices=5, detune=9.0, vib=0.005, seed=9800 + bar * 23 + slot), gain=0.10)

    # ── Korno hattı: 8-15 arası pedal La + final darbeleri ──────────────────────
    br = sc.bus("brass")
    _place(brass, br, sc, ["A3"], 8, 4, 0.16, 5200, tail=0.3, attack=0.5, release=0.4, swell=0.5, bright=2000.0)
    _place(brass, br, sc, ["D4"], 12, 2, 0.16, 5300, tail=0.3, attack=0.4, release=0.4, swell=0.5, bright=2200.0)
    _place(brass, br, sc, ["E4"], 14, 1, 0.17, 5400, tail=0.3, attack=0.25, release=0.3, swell=0.5, bright=2400.0)
    for beat, v in ((2.5, 0.8), (3.0, 0.9), (3.5, 1.0)):
        for i, nt in enumerate(["A3", "E4", "A4"]):
            br.add(sc.s(15, beat), brass(nt, 0.4, vel=v, attack=0.025, release=0.1, bright=2600.0, voices=2,
                                         seed=5600 + i * 7 + int(beat * 4)), gain=0.20)

    # ── Çan: yüksek sunak çanı her 4 ölçüde ─────────────────────────────────────
    bl = sc.bus("bell")
    for bar in (0, 4, 8, 12):
        bl.add(sc.s(bar, 0.0), bell("A5", 4.0, seed=1200 + bar, kind="small", decay=0.8), gain=0.13, pan=0.25 if bar % 8 else -0.25)

    spec = [
        ("drums", 3.0, 0.12, 0.25, g_chain(g_hp(50.0), g_lp(9000.0, 1.0))),
        ("perc", 7.0, 0.42, 0.15, g_chain(g_hp(220.0), g_shelf_hi(3200.0, 2.0), g_lp(11000.0, 1.0))),
        ("fx", 5.0, 0.45, 0.0, g_chain(g_hp(180.0), g_lp(7000.0, 1.0))),
        ("trem", -2.5, 0.45, 0.10, g_chain(g_hp(400.0), g_shelf_hi(3200.0, 2.0), g_lp(8000.0, 1.5))),
        ("violins", -4.5, 0.38, 0.10, g_chain(g_hp(220.0), g_peak(1200.0, 1.5, 0.9), g_shelf_hi(3200.0, 2.0), g_lp(8500.0, 1.5))),
        ("choir_ah", -12.5, 0.55, 0.0, vowel_eq("ah", top=5000.0, low=250.0)),
        ("brass", -4.0, 0.35, 0.10, g_chain(g_hp(120.0), g_lp(6000.0, 1.0))),
        ("bell", 11.0, 0.60, 0.0, g_chain(g_hp(400.0), g_shelf_hi(2800.0, 2.0), g_lp(10000.0, 1.0))),
    ]
    return sc, spec


# ═══════════════════════════════════════════════════════════════════════════════════
#  5) HUB (Kor Çemberi) — 60 BPM, 12 ölçü, 48,000 sn, sakin
# ═══════════════════════════════════════════════════════════════════════════════════
def build_hub():
    sc = Score("hub", "music_hub_loop", "Kor Çemberi (hub)", 60.0, 12)
    n = sc.n

    # ── Sıcak pedal: D2 + A2 + D3, yavaş nefes ──────────────────────────────────
    dr = sc.bus("drone")
    d = drone_layer(hz("D2"), n, harmonics=((1, 1.0), (2, 0.4), (3, 0.2), (4, 0.1)), seed=31, beat_hz=0.12)
    d += 0.5 * drone_layer(hz("A2"), n, harmonics=((1, 1.0), (2, 0.35), (3, 0.15)), seed=32, beat_hz=0.18)
    d += 0.3 * drone_layer(hz("D3"), n, harmonics=((1, 1.0), (2, 0.3)), seed=33, beat_hz=0.25)
    env = loop_lfo(n, cycles=3.0, depth=0.28, phase=0.4)
    dr.add(0, np.stack([d * env, d * env], axis=1), gain=0.085)

    # ── Akorlar (2 ölçüde bir): Dm(add9) – Bb – F(add9) – Am(add9) – Bb – Dm ────
    chords = [
        (0, ["D3", "A3", "E4", "F4"]),
        (2, ["Bb2", "F3", "A3", "D4"]),
        (4, ["F3", "C4", "G4", "A4"]),
        (6, ["A3", "C4", "E4", "B4"]),
        (8, ["Bb2", "F3", "D4", "F4"]),
        (10, ["D3", "A3", "E4", "F4"]),
    ]
    pad = sc.bus("pad")
    for bar, notes in chords:
        _place(strings, pad, sc, notes, bar, 2, 0.20, 2000 + bar * 31, tail=0.9, attack=0.9, release=1.4,
               bright=950.0, voices=4, spread=0.8, detune=6.0, vib=0.0022)

    # ── Koro "oo": iki sesli yumuşak hat ────────────────────────────────────────
    coo = sc.bus("choir_oo")
    for bar, notes in ((0, ["D4", "A4"]), (2, ["D4", "F4"]), (4, ["C4", "G4"]), (6, ["E4", "B4"]),
                       (8, ["D4", "F4"]), (10, ["D4", "A4"])):
        _place(choir_raw, coo, sc, notes, bar, 2, 0.15, 3000 + bar * 31, tail=0.8, attack=0.7, release=1.1,
               bright=2400.0, voices=6, detune=10.0, vib=0.005, breath=0.03)

    # ── Arp (harp benzeri çıplak tel): her ölçü 4 nota ──────────────────────────
    arp = sc.bus("arp")
    arps = {
        0: ["D4", "A4", "F4", "E5"], 1: ["D4", "A4", "E4", "D5"],
        2: ["D4", "A4", "F4", "D5"], 3: ["Bb3", "F4", "D4", "A4"],
        4: ["F4", "C5", "A4", "G5"], 5: ["F4", "C5", "G4", "A4"],
        6: ["E4", "B4", "C5", "E5"], 7: ["E4", "C5", "A4", "B4"],
        8: ["D4", "A4", "F4", "D5"], 9: ["Bb3", "F4", "D4", "A4"],
        10: ["D4", "A4", "F4", "E5"], 11: ["D4", "A4", "E4", "D5"],
    }
    arp_beats = [0.0, 1.0, 1.5, 2.5]
    arp_vel = [0.82, 0.6, 0.7, 0.56]
    arp_pan = [-0.45, 0.35, -0.25, 0.45]
    for bar in range(12):
        for i, nt in enumerate(arps[bar]):
            arp.add(sc.s(bar, arp_beats[i]), pluck(nt, 3.6, vel=arp_vel[i], seed=4000 + bar * 7 + i, bright=1500.0, tau=1.9),
                    gain=0.20, pan=arp_pan[i])

    # ── Seyrek çanlar ───────────────────────────────────────────────────────────
    bl = sc.bus("bell")
    for bar, nt, v, pan in ((0, "D5", 0.24, -0.2), (4, "C5", 0.20, 0.25), (8, "D5", 0.22, -0.15), (11, "A4", 0.20, 0.2)):
        bl.add(sc.s(bar, 0.0), bell(nt, 7.5, seed=5000 + bar, kind="church", decay=0.8), gain=v, pan=pan)

    # ── Yumuşak nabız: uzak boom + alçak yumuşak davul ──────────────────────────
    pu = sc.bus("pulse")
    boom = drum_boom(40.0, 2.8, seed=51, decay=0.85)
    taiko_soft = drum_taiko(52.0, 1.0, seed=52, punch=0.5, decay=0.34, bright=0.45)
    for bar in (0, 2, 4, 6, 8, 10):
        pu.add(sc.s(bar, 0.0), boom, gain=0.30)
    for bar in (1, 3, 5, 7, 9, 11):
        pu.add(sc.s(bar, 2.5), taiko_soft, gain=0.20, pan=0.1)

    # ── Hava dokusu: çok kısık, çok yavaş soluyan bant gürültüsü ────────────────
    air = sc.bus("air")
    rng = np.random.default_rng(61)
    lfo = loop_lfo(n, cycles=3.0, depth=0.55, phase=1.1)
    for ch in range(2):
        nz = band_noise(rng, n, 260.0, 2000.0, order=1.5) * lfo
        air.buf[:, ch] += nz * 0.035

    spec = [
        ("drone", -3.5, 0.10, 0.0, g_chain(g_hp(32.0), g_lp(260.0, 2.0))),
        ("pad", -7.0, 0.45, 0.10, g_chain(g_hp(90.0), g_shelf_hi(1800.0, 2.0), g_lp(4400.0, 1.5))),
        ("choir_oo", -12.5, 0.60, 0.0, vowel_eq("oo", top=4000.0, low=160.0)),
        ("arp", 6.0, 0.50, 0.10, g_chain(g_hp(120.0), g_peak(900.0, 1.5, 0.9), g_shelf_hi(2600.0, 2.0), g_lp(7000.0, 1.5))),
        ("bell", 11.0, 0.75, 0.0, g_chain(g_hp(160.0), g_shelf_hi(2200.0, 2.0), g_lp(8500.0, 1.0))),
        ("pulse", 5.0, 0.15, 0.10, g_chain(g_hp(30.0), g_lp(220.0, 2.0))),
        ("air", -1.0, 0.35, 0.0, g_chain(g_hp(200.0), g_lp(3200.0, 1.5))),
    ]
    return sc, spec


# ═══════════════════════════════════════════════════════════════════════════════════
#  Karışım (bus → send → master)
# ═══════════════════════════════════════════════════════════════════════════════════
def rms_lin(x):
    return float(np.sqrt(np.mean(np.square(x))))


def db(x):
    return 20.0 * math.log10(max(float(x), 1e-12))


def band_shares(x):
    """Spektral denge: sub (<80), low (80-250), mid (250-2k), high (2k-8k), air (>8k) yüzde."""
    m = x.mean(axis=1)
    X = np.abs(np.fft.rfft(m)) ** 2
    f = np.fft.rfftfreq(len(m), 1.0 / SR)
    tot = X.sum() + 1e-20
    edges = [(0, 80), (80, 250), (250, 2000), (2000, 8000), (8000, 22050)]
    return [float(X[(f >= a) & (f < b)].sum() / tot * 100.0) for a, b in edges]


def mixdown(sc, spec, ir_long, ir_room, verbose=True):
    n = sc.n
    dry = np.zeros((n, 2))
    w_long = np.zeros((n, 2))
    w_room = np.zeros((n, 2))
    for name, gain_db, send_long, send_room, eq in spec:
        b = sc.buses.get(name)
        if b is None:
            continue
        x = b.buf
        if eq is not None:
            x = eq_circ(x, eq)
        x = x * (10.0 ** (gain_db / 20.0))
        if verbose:
            print(f"    bus {name:<11s} rms {db(rms_lin(x)):7.1f} dBFS  tepe {db(np.max(np.abs(x))):6.1f} dBFS")
        dry += x
        if send_long > 0.0:
            w_long += conv_circ(x, ir_long) * send_long
        if send_room > 0.0:
            w_room += conv_circ(x, ir_room) * send_room
    return dry + w_long + w_room


def limit_circ(x, ceiling_db=-1.3, lookahead_ms=3.0, hold_ms=110.0):
    """Döngüsel tepe sınırlayıcı: ileriye bakış + tutma (yavaş açılma) + yumuşak kenar."""
    ceil = 10.0 ** (ceiling_db / 20.0)
    peak = np.max(np.abs(x), axis=1)
    need = np.minimum(1.0, ceil / np.maximum(peak, 1e-12))
    w = max(1, int(lookahead_ms * 1e-3 * SR))
    h = max(1, int(hold_ms * 1e-3 * SR))
    g = minimum_filter1d(need, size=w, mode="wrap")
    g = minimum_filter1d(g, size=h, mode="wrap")
    g = uniform_filter1d(g, size=max(1, w), mode="wrap")
    g = np.minimum(g, need)
    return x * g[:, None], g


def write_wav(path, x, dither=True):
    y = np.clip(x, -1.0, 1.0).astype(np.float64)
    if dither:
        rng = np.random.default_rng(7)
        y = y + (rng.random(y.shape) - rng.random(y.shape)) / 32768.0
    y = np.clip(y, -1.0, 32767.0 / 32768.0)
    pcm = np.round(y * 32767.0).astype("<i2")
    with wave.open(str(path), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


def ff_measure(path):
    """ffmpeg ebur128=peak=true → (LUFS integral, true peak dBFS, LRA)."""
    p = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", str(path), "-af", "ebur128=peak=true", "-f", "null", "-"],
                       capture_output=True, text=True)
    txt = p.stderr
    i = re.findall(r"I:\s+(-?[\d.]+)\s+LUFS", txt)
    tp = re.findall(r"Peak:\s+(-?[\d.]+)\s+dBFS", txt)
    lra = re.findall(r"LRA:\s+([\d.]+)\s+LU", txt)
    if not i or not tp:
        raise RuntimeError("ebur128 ölçümü okunamadı:\n" + txt[-1500:])
    return float(i[-1]), float(tp[-1]), float(lra[-1]) if lra else float("nan")


def decode_audio(path):
    """Herhangi bir ses dosyasını float32 stereo PCM'e çözer (dikiş/uzunluk doğrulaması için)."""
    p = subprocess.run(["ffmpeg", "-v", "error", "-i", str(path), "-f", "f32le", "-acodec", "pcm_f32le", "-"],
                       capture_output=True)
    x = np.frombuffer(p.stdout, dtype="<f4")
    return x.reshape(-1, 2).astype(np.float64)


def seam_stats(x):
    """Dikiş (son örnek → ilk örnek) sürekliliği: farkın iç dağılımdaki yeri + tık ölçütü."""
    n = len(x)
    d = np.abs(np.diff(np.vstack([x, x[:1]]), axis=0))      # N fark; sonuncusu dikiş
    seam = float(np.max(d[-1]))
    adj = d[:-1].max(axis=1)
    med = float(np.median(adj))
    p999 = float(np.percentile(adj, 99.9))
    mx = float(adj.max())
    pct = float((adj < seam).mean() * 100.0)
    # tık ölçütü: 6 kHz üstü enerjinin dikiş çevresindeki 128 örneklik pencerede ortalamaya oranı
    m = x.mean(axis=1)
    hp = eq_circ(m, g_hp(6000.0, 4.0))
    e = hp ** 2
    win = 128
    k = n // win
    blocks = e[: k * win].reshape(k, win).sum(axis=1)
    seam_e = np.concatenate([e[-(win // 2):], e[: win // 2]]).sum()
    click_db = 10.0 * math.log10((seam_e + 1e-20) / (float(np.mean(blocks)) + 1e-20))
    return dict(seam=seam, seam_dbfs=db(seam), adj_median=med, adj_p999=p999, adj_max=mx, seam_percentile=pct, click_db=click_db)


# ═══════════════════════════════════════════════════════════════════════════════════
#  Master + kodlama + doğrulama
# ═══════════════════════════════════════════════════════════════════════════════════
TRACKS = {
    "combat": dict(build=build_combat, desc="Savaş (taban)", lufs=-18.0, pair="combat_intensity"),
    "combat_intensity": dict(build=build_combat_layer, desc="Savaş yoğunluk katmanı", lufs=-19.0, pair="combat"),
    "boss": dict(build=build_boss, desc="Boss (taban)", lufs=-18.0, pair="boss_phase2"),
    "boss_phase2": dict(build=build_boss_layer, desc="Boss 2. faz katmanı", lufs=-19.0, pair="boss"),
    "hub": dict(build=build_hub, desc="Kor Çemberi (hub)", lufs=-18.0, pair=None),
}
_IR = {}


def get_irs():
    """Paylaşılan iki impulse response: uzun katedral (rt60 3,2 sn) + kısa oda (rt60 0,8 sn)."""
    if not _IR:
        _IR["long"] = make_ir(rt60=3.2, seed=101, predelay=0.035, early=0.35)
        _IR["room"] = make_ir(rt60=0.8, seed=202, predelay=0.012, early=0.5)
    return _IR["long"], _IR["room"]


def master_chain(x, target_lufs, ceiling_db, work, stem, verbose=True, max_iter=12):
    """24 Hz alt kesim + hafif high shelf (3,5 kHz +1,5 dB) → hedef RMS'e ölçek → döngüsel sınırlayıcı + ebur128 ölçümüyle LUFS oturtma."""
    x = eq_circ(x, g_chain(g_hp(24.0, 2.0), g_shelf_hi(3500.0, 1.5)))
    x = x - x.mean(axis=0, keepdims=True)
    x = x * (0.09 / rms_lin(x))
    wav = work / (stem + "_master.wav")
    gain = 1.0
    y = x
    lufs = tp = lra = float("nan")
    for it in range(max_iter):
        y, g = limit_circ(x * gain, ceiling_db)
        write_wav(wav, y)
        lufs, tp, lra = ff_measure(wav)
        err = target_lufs - lufs
        if verbose:
            print(f"    master {it + 1:2d}: LUFS {lufs:6.2f}  TP {tp:5.2f} dBFS  kazanç {db(gain):+5.2f} dB  (hata {err:+.2f})")
        if abs(err) < 0.1:
            break
        gain *= 10.0 ** (err / 20.0)
    wav.unlink(missing_ok=True)
    return y, dict(lufs=lufs, tp=tp, lra=lra, gain_db=db(gain))


def encode_ogg(wav, ogg, q=5):
    subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", str(wav),
                    "-c:a", "libvorbis", "-q:a", str(q), "-ar", str(SR), "-ac", "2", "-map_metadata", "-1", str(ogg)],
                   check=True)


def render_track(key, out_dir, work, wav_only=False, keep_wav=False, verbose=True):
    tr = TRACKS[key]
    sc, spec = tr["build"]()
    n = sc.n
    if verbose:
        print(f"[{key}] {tr['desc']} — {sc.bpm:g} BPM, {sc.bars} ölçü, {sc.dur:.4f} sn, N={n}")
    ir_long, ir_room = get_irs()
    mix = mixdown(sc, spec, ir_long, ir_room, verbose=verbose)
    ceiling = -1.6
    ogg = out_dir / (sc.stem + ".ogg")
    wav = work / (sc.stem + ".wav")
    for attempt in range(5):
        y, m = master_chain(mix, tr["lufs"], ceiling, work, sc.stem, verbose=verbose)
        write_wav(wav, y)
        if wav_only:
            break
        encode_ogg(wav, ogg)
        lufs_o, tp_o, lra_o = ff_measure(ogg)
        if tp_o <= -1.0:
            break
        ceiling -= (tp_o + 1.05)
        if verbose:
            print(f"    OGG true peak {tp_o:+.2f} dBFS > -1.0 → master tavanı {ceiling:.2f} dBFS, yeniden kodlanıyor")
    lufs_w, tp_w, lra_w = ff_measure(wav)
    target = wav if wav_only else ogg
    dec = decode_audio(target)
    rec = dict(
        key=key, stem=sc.stem, title=sc.title, bpm=sc.bpm, bars=sc.bars, beats_per_bar=sc.bpb,
        duration_s=round(sc.dur, 4), samples=n, decoded_samples=int(len(dec)),
        format="wav" if wav_only else "ogg (libvorbis q5, stereo 44.1 kHz)",
        lufs=round(lufs_w if wav_only else lufs_o, 2), true_peak_dbfs=round(tp_w if wav_only else tp_o, 2),
        lra=round(lra_w if wav_only else lra_o, 2),
        rms=round(rms_lin(dec), 4), rms_dbfs=round(db(rms_lin(dec)), 2), peak_dbfs=round(db(np.max(np.abs(dec))), 2),
        seam={k: round(v, 5) for k, v in seam_stats(dec).items()},
        bands_pct={k: round(v, 1) for k, v in zip(("sub", "low", "mid", "high", "air"), band_shares(dec))},
        bytes=int(target.stat().st_size), kbps=round(target.stat().st_size * 8.0 / sc.dur / 1000.0, 1),
        wav_bytes=int(wav.stat().st_size), master_ceiling_db=round(ceiling, 2),
        wav_lufs=round(lufs_w, 2), wav_true_peak_dbfs=round(tp_w, 2),
    )
    if not keep_wav:
        wav.unlink(missing_ok=True)
    if verbose:
        s = rec["seam"]
        print(f"    → {target.name}: {rec['bytes'] / 1024:.0f} KB ({rec['kbps']:.0f} kbps), rms {rec['rms']:.4f} ({rec['rms_dbfs']:.1f} dBFS), "
              f"LUFS {rec['lufs']}, TP {rec['true_peak_dbfs']} dBFS, LRA {rec['lra']}")
        print(f"      dikiş farkı {s['seam']:.5f} ({s['seam_dbfs']:.1f} dBFS) — iç medyan {s['adj_median']:.5f}, p99.9 {s['adj_p999']:.5f}, "
              f"max {s['adj_max']:.5f} → yüzdelik {s['seam_percentile']:.1f}; tık ölçütü {s['click_db']:+.1f} dB")
        print(f"      bantlar: {rec['bands_pct']}  çözülen örnek: {rec['decoded_samples']}")
    return rec


def make_preview(out_dir, path, segs=(("music_combat_loop", 0.0, 10.0), ("music_boss_loop", 0.0, 10.0), ("music_hub_loop", 0.0, 8.0)),
                 xfade=1.0):
    """Üç parçanın kısa birleşik önizlemesi (eşit güçlü geçişlerle); docs/audio için."""
    parts = []
    for stem, t0, t1 in segs:
        x = decode_audio(out_dir / (stem + ".ogg"))
        parts.append(x[int(t0 * SR): int(t1 * SR)])
    out = parts[0]
    for p in parts[1:]:
        k = int(xfade * SR)
        a, b = out[-k:], p[:k]
        w = np.linspace(0.0, 1.0, k)[:, None]
        out = np.vstack([out[:-k], a * np.cos(w * math.pi / 2) + b * np.sin(w * math.pi / 2), p[k:]])
    out = out * (0.085 / rms_lin(out))
    out, _ = limit_circ(out, -1.6)
    tmp = path.with_suffix(".wav")
    write_wav(tmp, out)
    subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", str(tmp), "-c:a", "libvorbis", "-q:a", "2",
                    "-ar", str(SR), "-ac", "2", "-map_metadata", "-1", str(path)], check=True)
    tmp.unlink(missing_ok=True)
    lufs, tp, lra = ff_measure(path)
    return dict(path=str(path), duration_s=round(len(out) / SR, 2), bytes=int(path.stat().st_size), lufs=lufs, true_peak_dbfs=tp)


def _fmt_table(recs):
    hdr = f"{'dosya':<32s} {'BPM':>4s} {'ölçü':>4s} {'sn':>7s} {'LUFS':>6s} {'TP':>6s} {'LRA':>5s} {'rms':>6s} {'dikiş':>7s} {'yüzdelik':>8s} {'tık dB':>7s} {'KB':>6s} {'kbps':>5s}"
    lines = [hdr, "-" * len(hdr)]
    for r in recs:
        lines.append(f"{r['stem']:<32s} {r['bpm']:>4g} {r['bars']:>4d} {r['duration_s']:>7.3f} {r['lufs']:>6.2f} {r['true_peak_dbfs']:>6.2f} "
                     f"{r['lra']:>5.1f} {r['rms']:>6.4f} {r['seam']['seam']:>7.5f} {r['seam']['seam_percentile']:>7.1f}% "
                     f"{r['seam']['click_db']:>+7.1f} {r['bytes'] / 1024:>6.0f} {r['kbps']:>5.0f}")
    return "\n".join(lines)


def main(argv=None):
    ap = argparse.ArgumentParser(description="Hexwrath B-10 müzik üreticisi (numpy sentezi → OGG)")
    ap.add_argument("--only", nargs="*", choices=list(TRACKS), help="yalnız bu parçalar")
    ap.add_argument("--wav-only", action="store_true", help="OGG kodlama yok (yalnız WAV + ölçüm)")
    ap.add_argument("--keep-wav", action="store_true", help="ara WAV'ı silme")
    ap.add_argument("--preview", action="store_true", help="docs/audio/music_preview.ogg üret (OGG'ler hazır olmalı)")
    ap.add_argument("--work", default=str(DEFAULT_WORK))
    ap.add_argument("--out", default=str(DEFAULT_OUT))
    ap.add_argument("--report", default=str(REPO / "docs" / "audio" / "music_measure.json"))
    ap.add_argument("--no-report", action="store_true")
    ap.add_argument("--quiet", action="store_true")
    a = ap.parse_args(argv)
    out_dir, work = Path(a.out), Path(a.work)
    work.mkdir(parents=True, exist_ok=True)
    report_path = Path(a.report)
    report = {}
    if report_path.exists():
        try:
            report = json.loads(report_path.read_text(encoding="utf-8"))
        except Exception:
            report = {}
    recs = []
    keys = a.only if a.only else ([] if a.preview else list(TRACKS))
    for key in keys:
        rec = render_track(key, out_dir, work, wav_only=a.wav_only, keep_wav=a.keep_wav, verbose=not a.quiet)
        report.setdefault("tracks", {})[rec["stem"]] = rec
        recs.append(rec)
    # katman eşleşmesi denetimi
    tracks = report.get("tracks", {})
    for k1, k2 in (("music_combat_loop", "music_combat_intensity_loop"), ("music_boss_loop", "music_boss_phase2_loop")):
        if k1 in tracks and k2 in tracks:
            ok = tracks[k1]["samples"] == tracks[k2]["samples"]
            tracks[k1]["layer_pair"] = k2
            tracks[k1]["layer_samples_match"] = ok
            tracks[k2]["layer_pair"] = k1
            tracks[k2]["layer_samples_match"] = ok
            if not ok:
                print(f"UYARI: {k1} ({tracks[k1]['samples']}) ve {k2} ({tracks[k2]['samples']}) örnek sayıları farklı!", file=sys.stderr)
    if a.preview:
        pv = make_preview(out_dir, report_path.parent / "music_preview.ogg")
        report["preview"] = pv
        print(f"önizleme: {pv}")
    if recs and not a.quiet:
        print()
        print(_fmt_table(recs))
    if not a.no_report and (recs or a.preview):
        report["targets"] = dict(lufs_base=-18.0, lufs_layer=-19.0, true_peak_max_dbfs=-1.0, rms_range=[0.08, 0.10],
                                 generator="unity/Tools/audio/make_music.py", ffmpeg_filter="ebur128=peak=true")
        report_path.parent.mkdir(parents=True, exist_ok=True)
        report_path.write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
        print(f"rapor: {report_path}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
