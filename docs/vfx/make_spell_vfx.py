#!/usr/bin/env python3
"""Hexwrath — 12 öz için büyü VFX dokuları (Ziggurat 2 seviyesi reçete, docs/vfx/spell-vfx-package.md).

Üretir (her öz için 3 dosya, 256x256 RGBA, beyaz RGB + alfa maske; renk materyalde tint'lenir):
  ess_<id>_trail.png  — iz şeridi; V ekseninde kusursuz döngü (TrailRenderer / Stretch), U ekseninde kenarlar şeffaf
  ess_<id>_burst.png  — isabet çakması; merkezde sıcak çekirdek + öze özgü ışın/halka/parçacık silueti
  ess_<id>_mote.png   — 2x2 parçacık atlası (128px hücre): 0 çekirdek, 1 damla/kırık, 2 halka/kıvrım, 3 kıvılcım kümesi

Kullanım:
  python3 docs/vfx/make_spell_vfx.py                # out/ + unity/Assets/Resources/Art/Vfx/ (+ .meta)
  python3 docs/vfx/make_spell_vfx.py --no-unity     # yalnız docs/vfx/out/
Gereksinim: pillow, numpy.
"""
import os, sys, math, hashlib
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "docs", "vfx", "out")
UNITY = os.path.join(ROOT, "unity", "Assets", "Resources", "Art", "Vfx")
N = 256

# id, Türkçe ad, saat, çekirdek(core), gövde(mid), kenar/koyu(edge), ışıma çarpanı, iz ailesi, çakma biçimi
ESSENCES = [
    ("light",     "Işık",     "12:00", "#fff6d8", "#ffd97d", "#7a4a12", 3.0, "dust",    "sun"),
    ("fire",      "Ateş",     "01:00", "#ffe0a8", "#ff6429", "#5a1406", 3.6, "streak",  "ember"),
    ("stone",     "Kaya",     "02:00", "#f0d2a8", "#c48f5a", "#3a2616", 2.0, "grain",   "shards"),
    ("lightning", "Yıldırım", "03:00", "#e8f8ff", "#78d5ff", "#10386a", 4.2, "streak",  "bolt"),
    ("wind",      "Rüzgar",   "04:00", "#f0fff6", "#a8f0c6", "#1e5a42", 2.4, "ribbon",  "swirl"),
    ("water",     "Su",       "05:00", "#d6ecff", "#3b9eff", "#0a2a66", 2.6, "wisp",    "splash"),
    ("blood",     "Kan",      "06:00", "#ffb0a8", "#d92638", "#3a0610", 2.6, "droplet", "splatter"),
    ("acid",      "Asit",     "07:00", "#f0ffc8", "#8ef02c", "#1e4a08", 2.8, "wisp",    "bubbles"),
    ("bone",      "Kemik",    "08:00", "#fffaf0", "#d4ccb8", "#4a4236", 2.0, "grain",   "splinters"),
    ("void",      "Boşluk",   "09:00", "#e8ccff", "#a65eff", "#1a0630", 4.0, "wisp",    "implode"),
    ("frost",     "Buz",      "10:00", "#f2fdff", "#5ef2ff", "#0a3a55", 3.0, "crystal", "crystal"),
    ("time",      "Zaman",    "11:00", "#fbf0ff", "#e6b8ff", "#3a1a55", 2.6, "ribbon",  "gear"),
]

def hex2rgb(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], dtype=np.float32) / 255.0

def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a + 1e-9), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)

# ── periyodik gürültü (FFT) ───────────────────────────────────────────────────
def pnoise(n, seed, cut, aniso=1.0):
    """Kusursuz döngülü gürültü (0..1). aniso>1: X ekseninde daha ince, Y ekseninde daha uzun damarlar."""
    rng = np.random.default_rng(seed)
    w = rng.standard_normal((n, n))
    F = np.fft.fft2(w)
    fy = np.fft.fftfreq(n)[:, None] * n
    fx = np.fft.fftfreq(n)[None, :] * n
    filt = np.exp(-(fx ** 2 / (cut * aniso) ** 2 + fy ** 2 / (cut / aniso) ** 2))
    o = np.real(np.fft.ifft2(F * filt))
    o -= o.mean()
    o /= (o.std() + 1e-9)
    return o

def fbm(n, seed, cut, octaves=3, aniso=1.0):
    o = np.zeros((n, n))
    amp = 1.0
    for k in range(octaves):
        o += amp * pnoise(n, seed + 17 * k, cut * (2 ** k), aniso)
        amp *= 0.5
    return o / 1.75

# ── iz dokusu ────────────────────────────────────────────────────────────────
def make_trail(family, seed):
    n = N
    v = (np.arange(n) + 0.5) / n
    u = (np.arange(n) + 0.5) / n
    U, V = np.meshgrid(u, v)          # U: satır boyunca (enine), V: sütun boyunca (boyuna)
    wob = 0.035 * np.sin(2 * math.pi * V + seed)
    uc = U - 0.5 - wob
    if family == "streak":
        sig = 0.055 + 0.018 * np.sin(2 * math.pi * 2 * V + seed)
        core = np.exp(-(uc / sig) ** 2)
        fil = fbm(n, seed + 3, 5.0, 3, aniso=0.28)     # boyuna uzun damarlar
        wisps = smoothstep(0.35, 1.1, fil) * np.exp(-(uc / 0.20) ** 2)
        sparks = smoothstep(1.25, 1.9, pnoise(n, seed + 9, 26, aniso=0.35)) * np.exp(-(uc / 0.22) ** 2)
        m = np.clip(core * 1.0 + wisps * 0.55 + sparks * 0.9, 0, 1)
    elif family == "dust":
        sig = 0.085 + 0.02 * np.sin(2 * math.pi * V + seed)
        core = np.exp(-(uc / sig) ** 2) * (0.82 + 0.18 * np.sin(2 * math.pi * 3 * V + seed))
        glow = np.exp(-(uc / 0.21) ** 2) * 0.35
        dust = smoothstep(0.9, 1.8, pnoise(n, seed + 5, 30)) * np.exp(-(uc / 0.24) ** 2) * 0.95
        m = np.clip(core * 0.95 + glow + dust, 0, 1)
    elif family == "ribbon":
        sig = 0.10 + 0.035 * np.sin(2 * math.pi * V + seed)
        core = np.exp(-(uc / sig) ** 2)
        # şerit içi akış çizgileri (boyuna periyodik)
        flow = 0.72 + 0.28 * np.sin((uc / 0.11) * 2 * math.pi + 2 * math.pi * V + seed)
        band = np.exp(-(uc / 0.16) ** 2) * 0.55
        m = np.clip(core * flow + band * (0.5 + 0.5 * np.sin(2 * math.pi * 2 * V + seed)), 0, 1)
    elif family == "grain":
        sig = 0.07 + 0.025 * np.sin(2 * math.pi * 2 * V + seed)
        core = np.exp(-(uc / sig) ** 2) * 0.75
        grit = smoothstep(0.2, 1.4, fbm(n, seed + 2, 22, 2)) * np.exp(-(uc / 0.22) ** 2)
        chunks = smoothstep(1.1, 1.7, pnoise(n, seed + 4, 16)) * np.exp(-(uc / 0.26) ** 2)
        m = np.clip(core + grit * 0.55 + chunks * 0.9, 0, 1)
    elif family == "droplet":
        sig = 0.05 + 0.015 * np.sin(2 * math.pi * V + seed)
        core = np.exp(-(uc / sig) ** 2)
        beads = smoothstep(0.8, 1.6, pnoise(n, seed + 6, 14)) * np.exp(-(uc / 0.19) ** 2)
        tail = np.exp(-(uc / 0.15) ** 2) * (0.35 + 0.15 * np.sin(2 * math.pi * V + seed))
        m = np.clip(core + beads * 0.85 + tail, 0, 1)
    elif family == "crystal":
        sig = 0.06 + 0.02 * np.sin(2 * math.pi * 2 * V + seed)
        core = np.exp(-(uc / sig) ** 2)
        # keskin faset kenarları: |uc| üstünde dar çizgiler
        facet = np.exp(-((np.abs(uc) - 0.10) / 0.018) ** 2) * (0.55 + 0.45 * np.sin(2 * math.pi * 4 * V + seed))
        flakes = smoothstep(1.2, 1.8, pnoise(n, seed + 8, 20)) * np.exp(-(uc / 0.24) ** 2)
        m = np.clip(core + facet * 0.8 + flakes * 0.8, 0, 1)
    else:  # wisp — kıvrılan akış iplikleri
        sig = 0.05
        core = np.exp(-(uc / sig) ** 2) * 0.85
        curl = np.sin(2 * math.pi * (uc / 0.16 + 0.35 * np.sin(2 * math.pi * V + seed)))
        fil = np.exp(-(uc / 0.18) ** 2) * smoothstep(0.15, 0.9, curl) * (0.6 + 0.4 * pnoise(n, seed + 1, 6, 0.4))
        m = np.clip(core + fil * 0.75, 0, 1)
    return m.astype(np.float32)

# ── isabet çakması ───────────────────────────────────────────────────────────
def polar(n=N):
    y, x = np.mgrid[0:n, 0:n].astype(np.float32)
    x = (x + 0.5) / n * 2 - 1
    y = (y + 0.5) / n * 2 - 1
    r = np.sqrt(x * x + y * y)
    th = np.arctan2(y, x)
    return x, y, r, th

def ang_diff(th, a):
    return np.abs(np.arctan2(np.sin(th - a), np.cos(th - a)))

def rays(r, th, count, length, width, jitter_seed=0, phase=0.0, inward=False, core_r=0.0):
    rng = np.random.default_rng(jitter_seed + 1000)
    out = np.zeros_like(r)
    for k in range(count):
        a = phase + 2 * math.pi * k / count + (rng.random() - 0.5) * 0.25 * (2 * math.pi / count)
        L = length * (0.72 + 0.28 * rng.random())
        w = width * (0.75 + 0.5 * rng.random())
        da = ang_diff(th, a)
        along = r / L
        prof = np.where(along < 1.0, (1.0 - along) ** 1.6, 0.0)
        if inward:
            prof = np.where((r > core_r) & (along < 1.0), (1.0 - along) ** 1.2 * smoothstep(core_r, core_r + 0.05, r), 0.0)
        ray = np.exp(-(da * r / w) ** 2) * prof
        out = np.maximum(out, ray)
    return out

def ring(r, rad, width, breakup=None, th=None):
    m = np.exp(-((r - rad) / width) ** 2)
    if breakup is not None:
        m = m * (0.55 + 0.45 * np.sin(th * breakup[0] + breakup[1]))
    return m

def dots(r, th, seed, count, rmin, rmax, size, smin=None, smax=None):
    rng = np.random.default_rng(seed)
    out = np.zeros_like(r)
    for _ in range(count):
        a = rng.random() * 2 * math.pi
        rr = rmin + rng.random() * (rmax - rmin)
        cx, cy = rr * math.cos(a), rr * math.sin(a)
        s = size * (0.6 + 0.8 * rng.random())
        if smin is not None:
            # radyal damla: merkezden dışa doğru uzun
            dx, dy = cx - 0 * 1, cy
            px = (r * np.cos(th) - cx) * math.cos(a) + (r * np.sin(th) - cy) * math.sin(a)
            py = -(r * np.cos(th) - cx) * math.sin(a) + (r * np.sin(th) - cy) * math.cos(a)
            out = np.maximum(out, np.exp(-((px / (s * smax)) ** 2 + (py / s) ** 2)))
        else:
            px = r * np.cos(th) - cx
            py = r * np.sin(th) - cy
            out = np.maximum(out, np.exp(-((px * px + py * py) / (s * s))))
    return out

def zigzag_bolts(r, th, seed, count, length):
    """Zikzak yıldırım kolları: her kol 6 parçalı, açısal sapmalı."""
    rng = np.random.default_rng(seed)
    x = r * np.cos(th); y = r * np.sin(th)
    out = np.zeros_like(r)
    for k in range(count):
        a0 = 2 * math.pi * k / count + rng.random() * 0.5
        pts = [(0.0, 0.0)]
        rr = 0.0
        for s in range(6):
            rr += length / 6 * (0.75 + 0.5 * rng.random())
            ang = a0 + (rng.random() - 0.5) * 0.55
            pts.append((rr * math.cos(ang), rr * math.sin(ang)))
        for i in range(len(pts) - 1):
            ax, ay = pts[i]; bx, by = pts[i + 1]
            vx, vy = bx - ax, by - ay
            L2 = vx * vx + vy * vy + 1e-9
            t = np.clip(((x - ax) * vx + (y - ay) * vy) / L2, 0, 1)
            dx = x - (ax + t * vx); dy = y - (ay + t * vy)
            d = np.sqrt(dx * dx + dy * dy)
            seg_i = i / (len(pts) - 1)
            w = 0.014 * (1.0 - 0.65 * seg_i)
            out = np.maximum(out, np.exp(-(d / w) ** 2) * (1.0 - 0.55 * seg_i))
    return out

def make_burst(style, seed):
    n = N
    x, y, r, th = polar(n)
    rng = np.random.default_rng(seed)
    m = np.zeros_like(r)
    if style == "sun":
        m = np.maximum(m, np.exp(-(r / 0.085) ** 2))
        m = np.maximum(m, np.exp(-(r / 0.20) ** 2) * 0.42)
        m = np.maximum(m, rays(r, th, 12, 0.50, 0.022, seed, phase=0.13))
        m = np.maximum(m, rays(r, th, 12, 0.30, 0.014, seed + 1, phase=0.13 + math.pi / 12) * 0.7)
        m = np.maximum(m, ring(r, 0.36, 0.012, (12, 0.4), th) * 0.65)
    elif style == "ember":
        m = np.maximum(m, np.exp(-(r / 0.075) ** 2))
        m = np.maximum(m, np.exp(-(r / 0.17) ** 2) * 0.35)
        m = np.maximum(m, rays(r, th, 9, 0.48, 0.030, seed, phase=0.2))
        m = np.maximum(m, rays(r, th, 7, 0.28, 0.018, seed + 1, phase=0.5) * 0.8)
        m = np.maximum(m, dots(r, th, seed + 2, 16, 0.24, 0.47, 0.016, smin=True, smax=2.6))
        m = np.maximum(m, ring(r, 0.29, 0.02, (9, 1.1), th) * 0.45)
    elif style == "shards":
        # kaya kırılması: küt kaya kolları, iri moloz taneleri, toz bulutu ve ince çakıl
        m = np.maximum(m, np.exp(-(r / 0.075) ** 2) * 0.80)
        m = np.maximum(m, rays(r, th, 7, 0.44, 0.090, seed, phase=0.35) ** 1.5)
        m = np.maximum(m, rays(r, th, 6, 0.27, 0.075, seed + 3, phase=0.35 + math.pi / 7) * 0.65)
        m = np.maximum(m, dots(r, th, seed + 2, 20, 0.16, 0.45, 0.024))
        m = np.maximum(m, dots(r, th, seed + 7, 26, 0.12, 0.46, 0.010))
        m = np.maximum(m, ring(r, 0.25, 0.030, (6, 0.7), th) * 0.28)
    elif style == "bolt":
        m = np.maximum(m, np.exp(-(r / 0.08) ** 2))
        m = np.maximum(m, np.exp(-(r / 0.22) ** 2) * 0.4)
        m = np.maximum(m, zigzag_bolts(r, th, seed, 5, 0.52))
        m = np.maximum(m, zigzag_bolts(r, th, seed + 3, 4, 0.34) * 0.6)
        m = np.maximum(m, ring(r, 0.32, 0.01, (5, 0.6), th) * 0.5)
        m = np.maximum(m, dots(r, th, seed + 2, 10, 0.2, 0.46, 0.012))
    elif style == "swirl":
        m = np.maximum(m, np.exp(-(r / 0.07) ** 2))
        for k in range(3):
            a0 = k * 2 * math.pi / 3 + 0.3
            tt = ((th - a0) % (2 * math.pi)) / (2 * math.pi)
            rr = 0.10 + 0.40 * tt
            arm = np.exp(-((r - rr) / (0.016 + 0.02 * tt)) ** 2) * (1.0 - 0.6 * tt) * (tt > 0.02)
            m = np.maximum(m, arm)
            arm2 = np.exp(-((r - (rr + 0.05)) / 0.012) ** 2) * 0.55 * (1.0 - 0.6 * tt) * (tt > 0.02)
            m = np.maximum(m, arm2)
        m = np.maximum(m, ring(r, 0.30, 0.01, (3, 0.9), th) * 0.3)
    elif style == "splash":
        # su sıçraması: düzensiz darbe halkası, kıvrılan fıskiyeler, taç dalgası, saçılan damlalar
        m = np.maximum(m, np.exp(-(r / 0.060) ** 2) * 0.90)
        # darbe halkası: düzgün çember değil, üç harmonikli düzensiz dalga
        crown = ring(r, 0.115, 0.022) * (0.50 + 0.32 * np.sin(th * 3 + 0.4) + 0.20 * np.sin(th * 5 - 1.1))
        m = np.maximum(m, crown * 0.85)
        # fıskiyeler: eşit aralıklı değil; boy, kıvrım ve kalınlık rastgele
        a = 0.15
        for k in range(8):
            a0 = a + rng.random() * 0.55
            a = a0 + 0.62 + rng.random() * 0.30
            L = 0.30 + 0.22 * rng.random()
            bend = (rng.random() - 0.5) * 1.5
            t = np.clip(r / L, 0.0, 1.0)
            da = ang_diff(th, a0 + bend * t ** 1.5)
            w = (0.026 + 0.014 * rng.random()) * (1.0 - 0.80 * t) + 0.005
            jet = np.exp(-(da * r / w) ** 2) * np.where(t < 1.0, (1.0 - t) ** 0.6, 0.0) * smoothstep(0.06, 0.11, r)
            m = np.maximum(m, jet * (0.70 + 0.28 * rng.random()))
            # fıskiyenin ucundaki kopan damla
            ex, ey = L * math.cos(a0 + bend), L * math.sin(a0 + bend)
            m = np.maximum(m, np.exp(-(((x - ex) ** 2 + (y - ey) ** 2) / (0.020 + 0.010 * rng.random()) ** 2)) * 0.85)
        # dış taç dalgası: ince, düzensiz, kopuk
        wob = 0.34 * (1.0 + 0.07 * np.sin(th * 4 + 2.1) + 0.05 * np.sin(th * 7 - 0.5))
        m = np.maximum(m, np.exp(-((r - wob) / 0.014) ** 2) * (0.42 + 0.25 * np.sin(th * 6 + 0.9)) * 0.80)
        m = np.maximum(m, dots(r, th, seed + 2, 18, 0.30, 0.48, 0.013))
        m = np.maximum(m, dots(r, th, seed + 9, 10, 0.16, 0.46, 0.007))
    elif style == "splatter":
        m = np.maximum(m, np.exp(-(r / 0.07) ** 2))
        m = np.maximum(m, rays(r, th, 13, 0.42, 0.045, seed, phase=0.1) ** 1.3)
        m = np.maximum(m, dots(r, th, seed + 2, 18, 0.2, 0.47, 0.018, smin=True, smax=2.4))
        m = np.maximum(m, dots(r, th, seed + 5, 10, 0.3, 0.47, 0.012))
        m = np.maximum(m, ring(r, 0.24, 0.03, (7, 0.3), th) * 0.35)
    elif style == "bubbles":
        m = np.maximum(m, np.exp(-(r / 0.06) ** 2))
        m = np.maximum(m, ring(r, 0.30, 0.014, (11, 0.5), th) * 0.55)
        # halka biçimli kabarcıklar (içi boş)
        for _ in range(14):
            a = rng.random() * 2 * math.pi
            rr = 0.14 + rng.random() * 0.33
            s = 0.028 + rng.random() * 0.04
            px = r * np.cos(th) - rr * math.cos(a); py = r * np.sin(th) - rr * math.sin(a)
            d = np.sqrt(px * px + py * py)
            b = np.exp(-((d - s) / (s * 0.32)) ** 2) * 0.9 + np.exp(-(d / (s * 0.5)) ** 2) * 0.25
            m = np.maximum(m, b)
        m = np.maximum(m, dots(r, th, seed + 2, 14, 0.2, 0.46, 0.010))
    elif style == "splinters":
        # kemik kırılması: kalın kama biçimli kıymıklar, kırık halka, uzun kıymık taneleri
        m = np.maximum(m, np.exp(-(r / 0.050) ** 2) * 0.90)
        m = np.maximum(m, rays(r, th, 9, 0.46, 0.058, seed, phase=0.25) ** 1.9)
        m = np.maximum(m, rays(r, th, 6, 0.29, 0.040, seed + 1, phase=0.65) ** 1.6 * 0.80)
        m = np.maximum(m, dots(r, th, seed + 2, 16, 0.22, 0.46, 0.016, smin=True, smax=3.2) * 0.85)
        m = np.maximum(m, dots(r, th, seed + 5, 14, 0.16, 0.44, 0.009))
        m = np.maximum(m, ring(r, 0.21, 0.017, (5, 0.5), th) ** 2 * 0.55)
    elif style == "implode":
        # koyu merkez (maske 0), ince parlak halka, içe akan iplikler, dış halka
        hole = smoothstep(0.085, 0.125, r)
        m = np.maximum(m, ring(r, 0.125, 0.014) * 1.0)
        m = np.maximum(m, rays(r, th, 12, 0.48, 0.026, seed, phase=0.15, inward=True, core_r=0.125))
        m = np.maximum(m, ring(r, 0.36, 0.010, (12, 0.8), th) * 0.6)
        m = np.maximum(m, dots(r, th, seed + 2, 12, 0.18, 0.40, 0.011))
        m = m * hole
    elif style == "crystal":
        m = np.maximum(m, np.exp(-(r / 0.06) ** 2))
        m = np.maximum(m, rays(r, th, 6, 0.50, 0.034, seed, phase=0.0) ** 1.1)
        m = np.maximum(m, rays(r, th, 6, 0.32, 0.022, seed + 1, phase=math.pi / 6) * 0.85)
        # altıgen halka
        hexr = r * np.maximum(np.abs(np.cos((th % (math.pi / 3)) - math.pi / 6)), 0.5)
        m = np.maximum(m, np.exp(-((hexr - 0.26) / 0.012) ** 2) * 0.7)
        m = np.maximum(m, dots(r, th, seed + 2, 14, 0.2, 0.46, 0.011))
    elif style == "gear":
        teeth = 0.5 + 0.5 * np.tanh(4.0 * np.sin(th * 12))
        rr = 0.30 + 0.03 * teeth
        m = np.maximum(m, np.exp(-((r - rr) / 0.016) ** 2) * 0.95)
        m = np.maximum(m, ring(r, 0.19, 0.012) * 0.8)
        m = np.maximum(m, ring(r, 0.42, 0.008, (12, 0.0), th) * 0.45)
        # akrep yelkovan
        hand = np.exp(-(ang_diff(th, 0.7) * r / 0.014) ** 2) * (r < 0.26) * smoothstep(0.02, 0.06, r)
        hand2 = np.exp(-(ang_diff(th, 2.2) * r / 0.012) ** 2) * (r < 0.18) * smoothstep(0.02, 0.05, r)
        m = np.maximum(m, hand * 0.95)
        m = np.maximum(m, hand2 * 0.8)
        m = np.maximum(m, np.exp(-(r / 0.04) ** 2) * 0.9)
        m = np.maximum(m, dots(r, th, seed + 2, 10, 0.24, 0.44, 0.010))
    # kenar yumuşatma: dış sınırda güvenli soluklaşma (doku sınırı görünmesin)
    m = m * (1.0 - smoothstep(0.86, 0.99, r))
    return np.clip(m, 0, 1).astype(np.float32)

# ── parçacık atlası (2x2, 128px hücre) ──────────────────────────────────────
def make_mote(style, seed):
    n = N
    cell = n // 2
    out = np.zeros((n, n), dtype=np.float32)
    for ci in range(4):
        y0, x0 = (ci // 2) * cell, (ci % 2) * cell
        yy, xx = np.mgrid[0:cell, 0:cell].astype(np.float32)
        x = (xx + 0.5) / cell * 2 - 1
        y = (yy + 0.5) / cell * 2 - 1
        r = np.sqrt(x * x + y * y)
        th = np.arctan2(y, x)
        if ci == 0:   # çekirdek kıvılcım
            if style in ("sun", "gear"):
                c = np.exp(-(r / 0.16) ** 2) + rays(r, th, 4, 0.78, 0.035, seed) * 0.8 + ring(r, 0.30, 0.02) * 0.4
            elif style in ("bolt",):
                c = np.exp(-(r / 0.18) ** 2) + zigzag_bolts(r, th, seed, 3, 0.8) * 0.9
            else:
                c = np.exp(-(r / 0.22) ** 2) + rays(r, th, 6, 0.72, 0.05, seed) * 0.55
        elif ci == 1:  # damla / kırık
            if style in ("shards", "crystal", "splinters"):
                c = rays(r, th, 3, 0.82, 0.16, seed + 1, phase=0.4) ** 0.8
            elif style in ("splash", "splatter", "bubbles"):
                px, py = x, y + 0.12
                rr = np.sqrt(px * px + (py * 1.25) ** 2)
                c = smoothstep(0.62, 0.30, rr)
            elif style == "implode":
                c = ring(r, 0.42, 0.10) * smoothstep(0.2, 0.4, r) + np.exp(-(r / 0.2) ** 2) * 0.5
            else:
                c = smoothstep(0.66, 0.26, r) * (0.6 + 0.4 * np.cos(th * 3 + seed))
        elif ci == 2:  # halka / kıvrım
            if style in ("swirl",):
                tt = ((th + math.pi) % (2 * math.pi)) / (2 * math.pi)
                c = np.exp(-((r - (0.12 + 0.62 * tt)) / 0.07) ** 2) * (1 - 0.5 * tt)
            elif style in ("ember", "splash", "bubbles"):
                c = ring(r, 0.46, 0.075, (6, 0.6), th)
            else:
                c = ring(r, 0.48, 0.06, (5, 0.4), th) * 0.9 + ring(r, 0.30, 0.035) * 0.4
        else:          # kıvılcım kümesi
            c = dots(r, th, seed + 5, 5, 0.0, 0.5, 0.07) + dots(r, th, seed + 9, 6, 0.2, 0.65, 0.04)
        c = c * (1.0 - smoothstep(0.88, 1.0, r))
        out[y0:y0 + cell, x0:x0 + cell] = np.clip(c, 0, 1)
    return out.astype(np.float32)

# ── kaydetme ─────────────────────────────────────────────────────────────────
def save_mask(mask, path):
    a = np.clip(mask, 0, 1)
    rgba = np.zeros((mask.shape[0], mask.shape[1], 4), dtype=np.uint8)
    rgba[..., 0:3] = 255
    rgba[..., 3] = (a * 255.0 + 0.5).astype(np.uint8)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    Image.fromarray(rgba, "RGBA").save(path, optimize=True)

META_TEMPLATE = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 256
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: {wu}
    wrapV: {wv}
    wrapW: 0
  nPOTScale: 1
  lightmap: 0
  compressionQuality: 50
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationMethod: 0
  spriteTessellationDetail: -1
  spriteGeometrySubdivision: -1
  textureType: 0
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 256
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: 
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""

def write_meta(png_path, wu, wv):
    name = os.path.basename(png_path)
    guid = hashlib.md5(("hexwrath-spellfx-" + name).encode()).hexdigest()
    with open(png_path + ".meta", "w", newline="\n") as f:
        f.write(META_TEMPLATE.format(guid=guid, wu=wu, wv=wv))

def preview(mask, color, bg=(11, 9, 14)):
    """Eklemeli yaklaşım: bg + mask * color."""
    c = hex2rgb(color)
    a = mask[..., None] * c[None, None, :]
    rgb = np.clip(np.array(bg, dtype=np.float32) / 255.0 + a, 0, 1)
    return (rgb * 255).astype(np.uint8)

def main():
    to_unity = "--no-unity" not in sys.argv
    os.makedirs(OUT, exist_ok=True)
    trails, bursts, motes = {}, {}, {}
    for i, (eid, tr, hour, core, mid, edge, emis, fam, style) in enumerate(ESSENCES):
        # TrailRenderer/LineRenderer (LineTextureMode.Stretch): U iz boyunca (döngülü), V enine (kenarlar şeffaf) -> transpoze
        t = make_trail(fam, 100 + i * 7).T.copy()
        b = make_burst(style, 200 + i * 11)
        mo = make_mote(style, 300 + i * 13)
        trails[eid], bursts[eid], motes[eid] = t, b, mo
        for kind, arr, (wu, wv) in (("trail", t, (0, 1)), ("burst", b, (1, 1)), ("mote", mo, (1, 1))):
            fn = f"ess_{eid}_{kind}.png"
            p_out = os.path.join(OUT, fn)
            save_mask(arr, p_out)
            if to_unity:
                p_u = os.path.join(UNITY, fn)
                save_mask(arr, p_u)
                write_meta(p_u, wu, wv)
        print(f"{eid:10s} trail rms {float(np.sqrt((t**2).mean())):.3f}  burst max {float(b.max()):.2f}  mote max {float(mo.max()):.2f}")

    # İletişim sayfası: 12 sütun (öz) × 3 satır (iz 256x64, çakma 128, parçacık 128)
    W, H = 12 * 128, 3 * 128 + 40
    sheet = Image.new("RGB", (W, H), (11, 9, 14))
    dr = ImageDraw.Draw(sheet)
    for i, (eid, tr, hour, core, mid, edge, emis, fam, style) in enumerate(ESSENCES):
        x = i * 128
        # iz: 256x256 maskeyi 256x64'e sıkıştır (enine 128, boyuna 128 -> iki tekrar)
        timg = Image.fromarray(preview(trails[eid], mid)).resize((128, 32), Image.LANCZOS)
        sheet.paste(timg, (x, 0))
        # ikinci yarı: çekirdek tonuyla (daha parlak)
        timg2 = Image.fromarray(preview(np.clip(trails[eid] * 1.2, 0, 1), core)).resize((128, 32), Image.LANCZOS)
        sheet.paste(timg2, (x, 32))
        bimg = Image.fromarray(preview(bursts[eid], mid)).resize((128, 128), Image.LANCZOS)
        sheet.paste(bimg, (x, 128))
        mimg = Image.fromarray(preview(motes[eid], mid)).resize((128, 128), Image.LANCZOS)
        sheet.paste(mimg, (x, 256))
        dr.text((x + 4, 3), f"{hour} {eid}", fill=(230, 220, 210))
    sheet.save(os.path.join(OUT, "_contact_sheet_spellfx.png"), optimize=True)
    print("OK ->", OUT)

if __name__ == "__main__":
    main()
