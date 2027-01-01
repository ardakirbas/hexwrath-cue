#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Dalga 22: büyü gövde dokuları — 12 öz × 4 mermi formu = 48 doku.

Her öz kendi malzemesini ve motifini taşır (Işık = kutsal yıldız/ışın tacı, Ateş =
bazalt kabuk arası kor damarı, Kaya = yontulmuş çatlak kütle ...), her form kendi
düzenini (küre = merkezden yayılan, mızrak = boyuna/sarmal akış, burgaç = spiral,
zincir = halka bantları + düğümler). Doku iki katmandan kurulur:
  * kabuk (shade): koyu, kabartma gölgeli malzeme — ışımayı yemez
  * ışıma (hot): damar/hat/faset/çekirdek — özün gövde renginden çekirdek rengine
Materyalde hem _BaseMap hem _EmissionMap olarak kullanılır (taban renk nötr 0,82 gri).
Çıktı: unity/Assets/Resources/Art/Vfx/spell_<oz>_<form>.png (256², RGB, alfa yok).
Kontak sayfası: docs/vfx/out/spell_bodies_contact.png (128 px hücre, 12×4).
Ek çıktılar: spell_bodies_scale64.png (64 px "oyun ölçeği" şeridi),
spell_bodies_emissive_preview.png (emissive renk × çarpan ile kaba ton eşlemeli önizleme),
spell_bodies_metrics.txt (medyan / p95 / >220 oranı — ışıma bütçesi denetimi).
Işıma bütçesi: paletin "mid" tepe kanalı 200, "hot" 214'te tutulur; 220 üstü yalnız
"core"a yaklaşan en sıcak çekirdekte oluşur (hedef: doku başına ortalama ~%1-2).

Çalıştır: python3 docs/vfx/make_spell_bodies.py
"""
import os
import math
import numpy as np
from PIL import Image, ImageDraw

SIZE = 256
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "unity", "Assets", "Resources", "Art", "Vfx")
PREV = os.path.join(ROOT, "docs", "vfx", "out")

ESSENCES = ["light", "fire", "stone", "lightning", "wind", "water",
            "blood", "acid", "bone", "void", "frost", "time"]
KINDS = ["orb", "spear", "vortex", "chain"]
TR_NAME = {"light": "Işık", "fire": "Ateş", "stone": "Kaya", "lightning": "Yıldırım",
           "wind": "Rüzgâr", "water": "Su", "blood": "Kan", "acid": "Asit",
           "bone": "Kemik", "void": "Boşluk", "frost": "Buz", "time": "Zaman"}
TAU = 2.0 * math.pi

# ── koordinat ızgarası: UV uzayı (triplanar projeksiyon: UV = konum + 0.5) ──────
_ax = (np.arange(SIZE) + 0.5) / SIZE
U, V = np.meshgrid(_ax, _ax)
X = U * 2.0 - 1.0
Y = V * 2.0 - 1.0
R = np.hypot(X, Y)
TH = np.arctan2(Y, X)
# Mızrak: +z (uç) UV'de ya U=1 ya V=1 kenarına düşer (yüz normali ±x ise U, ±y ise V).
# Bu yüzden akış çapraz eksende (sağ üst = uç) kurulur; doku mesh üstünde sarmal okunur.
S = (X - Y) * 0.70710678          # boyuna (sağ üst köşe = +1.414 = uç)
T = (X + Y) * 0.70710678          # enine
SL = S / 1.41421356               # boyuna, -1..1
TL = T / 1.41421356


# ── temel yardımcılar ────────────────────────────────────────────────────────────
def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a + 1e-9), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def angdiff(a):
    return np.arctan2(np.sin(a), np.cos(a))


def hex2rgb(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], dtype=np.float64) / 255.0


def pnoise(seed, sigma, aniso=1.0):
    """Periyodik Gauss gürültüsü (FFT): ortalama 0, std 1. aniso>1: X'te ince, Y'de uzun."""
    rng = np.random.default_rng(seed)
    w = rng.standard_normal((SIZE, SIZE))
    fx = np.fft.fftfreq(SIZE)[None, :]
    fy = np.fft.fftfreq(SIZE)[:, None]
    k = np.exp(-2.0 * np.pi ** 2 * sigma ** 2 * ((fx * aniso) ** 2 + (fy / aniso) ** 2))
    o = np.real(np.fft.ifft2(np.fft.fft2(w) * k))
    o -= o.mean()
    return o / (o.std() + 1e-9)


def fbm(seed, sigma, octaves=4, aniso=1.0, gain=0.55):
    o = np.zeros((SIZE, SIZE))
    amp, var = 1.0, 0.0
    for i in range(octaves):
        o += amp * pnoise(seed + 31 * i, sigma / (2.0 ** i), aniso)
        var += amp * amp
        amp *= gain
    return o / math.sqrt(var)


def sample(f, x, y):
    """f alanını [-1,1] koordinatlarında çift doğrusal örnekle (periyodik)."""
    px = (x * 0.5 + 0.5) * SIZE - 0.5
    py = (y * 0.5 + 0.5) * SIZE - 0.5
    x0 = np.floor(px).astype(np.int32)
    y0 = np.floor(py).astype(np.int32)
    tx = px - x0
    ty = py - y0
    x0 %= SIZE
    y0 %= SIZE
    x1 = (x0 + 1) % SIZE
    y1 = (y0 + 1) % SIZE
    return (f[y0, x0] * (1 - tx) * (1 - ty) + f[y0, x1] * tx * (1 - ty) +
            f[y1, x0] * (1 - tx) * ty + f[y1, x1] * tx * ty)


# ── geometri alanları ────────────────────────────────────────────────────────────
def ray(r, th, ang, L, w, r0=0.0, taper=1.3, base=0.22):
    """Merkezden `ang` yönüne uzanan, L boyunda, tabanı w genişliğinde ışın (0..1)."""
    da = angdiff(th - ang)
    along = r * np.cos(da)
    perp = r * np.sin(da)
    t = np.clip((along - r0) / (L - r0 + 1e-9), 0.0, 1.0)
    prof = (1.0 - t) ** taper
    weff = w * (base + (1.0 - base) * (1.0 - t))
    return np.exp(-(perp / (weff + 1e-9)) ** 2) * prof * (along > r0)


def ring(r, rad, w):
    return np.exp(-((r - rad) / w) ** 2)


def dring(r, rad, w, k=0.0, phase=0.0, th=TH):
    """Kırıklı/desenli halka: k = halka üstündeki dalga sayısı."""
    m = np.exp(-((r - rad) / w) ** 2)
    if k:
        m = m * (0.55 + 0.45 * np.cos(th * k + phase))
    return m


def seg_d(x, y, ax, ay, bx, by):
    vx, vy = bx - ax, by - ay
    t = np.clip(((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy + 1e-12), 0.0, 1.0)
    return np.hypot(x - (ax + t * vx), y - (ay + t * vy))


def poly_d(pts, x=X, y=Y):
    d = np.full(x.shape, 9.0)
    for i in range(len(pts) - 1):
        d = np.minimum(d, seg_d(x, y, pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1]))
    return d


def voronoi(seed, nx, ny, x=X, y=Y, jitter=0.9):
    """Jitterli ızgara Voronoi: F1, F2 (hücre birimi), hücre rastgele 0..1, hücre id."""
    rng = np.random.default_rng(seed)
    jx = (rng.random((ny + 2, nx + 2)) - 0.5) * jitter
    jy = (rng.random((ny + 2, nx + 2)) - 0.5) * jitter
    rv = rng.random((ny + 2, nx + 2))
    gx = (x * 0.5 + 0.5) * nx
    gy = (y * 0.5 + 0.5) * ny
    ix = np.floor(gx).astype(np.int32)
    iy = np.floor(gy).astype(np.int32)
    fx = gx - ix
    fy = gy - iy
    F1 = np.full(x.shape, 9.0)
    F2 = np.full(x.shape, 9.0)
    val = np.zeros(x.shape)
    ids = np.zeros(x.shape, np.int32)
    for dj in (-1, 0, 1):
        for di in (-1, 0, 1):
            cx = np.clip(ix + di, -1, nx)
            cy = np.clip(iy + dj, -1, ny)
            px = di + 0.5 + jx[cy + 1, cx + 1]
            py = dj + 0.5 + jy[cy + 1, cx + 1]
            d = np.hypot(fx - px, fy - py)
            closer = d < F1
            F2 = np.where(closer, F1, np.minimum(F2, d))
            val = np.where(closer, rv[cy + 1, cx + 1], val)
            ids = np.where(closer, (cy + 1) * 1000 + (cx + 1), ids)
            F1 = np.where(closer, d, F1)
    return F1, F2, val, ids


def bolt(p0, p1, seed, rough=0.24, depth=5, branches=0, blen=0.35):
    """Orta nokta kaydırmalı şimşek: [(noktalar, kalınlık çarpanı), ...]."""
    rng = np.random.default_rng(seed)

    def rec(a, b, d, r):
        if d <= 0:
            return [a, b]
        mx, my = (a[0] + b[0]) * 0.5, (a[1] + b[1]) * 0.5
        dx, dy = b[0] - a[0], b[1] - a[1]
        L = math.hypot(dx, dy) + 1e-9
        off = (rng.random() - 0.5) * 2.0 * r * L
        m = (mx - dy / L * off, my + dx / L * off)
        return rec(a, m, d - 1, r * 0.55)[:-1] + rec(m, b, d - 1, r * 0.55)

    main = rec(p0, p1, depth, rough)
    out = [(main, 1.0)]
    ang0 = math.atan2(p1[1] - p0[1], p1[0] - p0[0])
    for _ in range(branches):
        i = int(len(main) * (0.22 + 0.55 * rng.random()))
        a = main[i]
        ang = ang0 + (1.0 if rng.random() > 0.5 else -1.0) * (0.35 + 0.75 * rng.random())
        L = math.hypot(p1[0] - p0[0], p1[1] - p0[1]) * blen * (0.45 + 0.55 * rng.random())
        b = (a[0] + math.cos(ang) * L, a[1] + math.sin(ang) * L)
        out.append((rec(a, b, max(depth - 2, 2), rough * 0.9), 0.55))
    return out


def bolt_field(bolts, width=0.012, glow=0.055, x=X, y=Y):
    core = np.zeros(x.shape)
    halo = np.zeros(x.shape)
    for pts, wm in bolts:
        d = poly_d(pts, x, y)
        core = np.maximum(core, np.exp(-(d / (width * wm)) ** 2) * (0.45 + 0.55 * wm))
        halo = np.maximum(halo, np.exp(-d / (glow * (0.55 + 0.45 * wm))) * wm)
    return core, halo


def knot(x0, y0, n=8, L=0.2, w=0.032, phase=0.0, ring_r=0.13, ring_k=0.0, taper=1.25):
    """Yıldız düğümü: merkez + n ışın + kırıklı halka (zincir formu ve ışık/zaman için)."""
    dx, dy = X - x0, Y - y0
    rr = np.hypot(dx, dy)
    aa = np.arctan2(dy, dx)
    out = np.exp(-(rr / (L * 0.30)) ** 2)
    for i in range(n):
        Lr = L if i % 2 == 0 else L * 0.60
        out = np.maximum(out, ray(rr, aa, phase + i * TAU / n, Lr, w, L * 0.06, taper=taper))
    if ring_r > 0:
        out = np.maximum(out, ring(rr, ring_r, 0.013) * (0.55 + 0.45 * np.cos(aa * 16 + ring_k)))
    return out


def gear(th, rad0, tooth, teeth, phase=0.0, sharp=5.0):
    """Dişli yarıçapı: rad0 ± tooth."""
    return rad0 + tooth * np.tanh(sharp * np.sin(teeth * th + phase))


# ── palet ve kompozit ───────────────────────────────────────────────────────────
# Renkler docs/vfx/spell-vfx-package.md §1 tablosundan: edge (kuyruk), mid (gövde), core (çekirdek).
PAL_RAW = {
    "light":     ("#7a4a12", "#ffd97d", "#fff6d8"),
    "fire":      ("#5a1406", "#ff6429", "#ffe0a8"),
    "stone":     ("#3a2616", "#c48f5a", "#f0d2a8"),
    "lightning": ("#10386a", "#78d5ff", "#e8f8ff"),
    "wind":      ("#1e5a42", "#a8f0c6", "#f0fff6"),
    "water":     ("#0a2a66", "#3b9eff", "#d6ecff"),
    "blood":     ("#3a0610", "#d92638", "#ffb0a8"),
    "acid":      ("#1e4a08", "#8ef02c", "#f0ffc8"),
    "bone":      ("#4a4236", "#d4ccb8", "#fffaf0"),
    "void":      ("#1a0630", "#a65eff", "#e8ccff"),
    "frost":     ("#0a3a55", "#5ef2ff", "#f2fdff"),
    "time":      ("#3a1a55", "#e6b8ff", "#fbf0ff"),
}


def mkpal(es, cap=200.0):
    """Gövde rengi tepe kanalı `cap`e çekilir: >220 yalnız sıcak çekirdekte kalır."""
    e, m, c = (hex2rgb(h) for h in PAL_RAW[es])
    # hepsi 0..1 ölçeğinde; "mid" tepe kanalı cap/255'e çekilir
    m = m * ((cap / 255.0) / max(m.max(), 1e-6))
    # "hot" tepe kanalı 214'te tutulur: >220 yalnızca "core"a yaklaşan en sıcak çekirdekte
    hot = m * 0.42 + c * 0.58
    hot = hot * ((214.0 / 255.0) / max(hot.max(), 1e-6))
    out = {
        "deep": e * 0.20,
        "dark": e * 0.52,
        "lit": m * 0.50,
        "lit2": m * 0.74,
        "mid": m,
        "hot": hot,
        "core": c,
    }
    return {k: v * 255.0 for k, v in out.items()}


def ramp(t, stops):
    t = np.clip(t, 0.0, 1.0)
    out = np.zeros(t.shape + (3,))
    xs = [s[0] for s in stops]
    for ch in range(3):
        out[..., ch] = np.interp(t, xs, [s[1][ch] for s in stops])
    return out


def compose(hot, shade, pal, glow_from=0.04, glow_to=0.50):
    """Kabuk (shade) + ışıma (hot) → RGB 0..1."""
    hot = np.clip(hot, 0.0, 1.0)
    shade = np.clip(shade, 0.0, 1.0)
    cs = ramp(shade, [(0.0, pal["deep"]), (0.32, pal["dark"]), (0.66, pal["lit"]), (1.0, pal["lit2"])])
    cg = ramp(hot, [(0.0, pal["dark"]), (0.20, pal["lit"]), (0.48, pal["mid"]),
                    (0.82, pal["hot"]), (1.0, pal["core"])])
    w = smoothstep(glow_from, glow_to, hot)
    return cs * (1.0 - w)[..., None] + cg * w[..., None]


def tongue(x, y, cx, cy, ang, L, w0, wob=0.03, freq=16.0, phase=0.0, taper=0.75):
    """Bir noktadan `ang` yönüne uzanan, kenarı dalgalı alev/akış dili (0..1)."""
    dx, dy = x - cx, y - cy
    ca, sa = math.cos(ang), math.sin(ang)
    along = dx * ca + dy * sa
    perp = -dx * sa + dy * ca
    t = np.clip(along / L, 0.0, 1.0)
    weff = w0 * (1.0 - t) ** taper + 0.004
    wobx = wob * np.sin(along * freq + phase) * t
    prof = np.clip(1.0 - t, 0.0, 1.0) ** 0.9 * ((along > -0.02) & (along < L))
    return np.exp(-((perp + wobx) / weff) ** 2) * prof


def edge_of(F1, F2, w):
    """Voronoi hücre sınırı: F2-F1 → 0'da 1, sınır kalınlığı w."""
    return np.exp(-((F2 - F1) / w) ** 2)


# ════════════════════════════════════════════════════════════════════════════════
# 1) IŞIK — kutsal yıldız / ışın tacı · bronz kabuk, altın ışık
# ════════════════════════════════════════════════════════════════════════════════
def es_light(kind):
    n1 = fbm(1101, 22, 3)
    n2 = fbm(1102, 6, 3)
    g = pnoise(1103, 1.1)
    if kind == "orb":
        hot = np.exp(-(R / 0.105) ** 2) + 0.42 * np.exp(-(R / 0.30) ** 2)
        for i in range(12):
            a = i * TAU / 12 + 0.13
            hot = np.maximum(hot, ray(R, TH, a, 0.97 if i % 2 == 0 else 0.66, 0.060, 0.04, taper=1.25))
        for i in range(12):
            a = (i + 0.5) * TAU / 12 + 0.13
            hot = np.maximum(hot, ray(R, TH, a, 0.40, 0.034, 0.05, taper=1.15) * 0.85)
        hot = np.maximum(hot, dring(R, 0.55, 0.014, 24, 0.4) * 0.75)
        hot = np.maximum(hot, dring(R, 0.87, 0.012, 36, 0.0) * 0.55)
        shade = (0.30 + 0.26 * (0.5 + 0.5 * np.cos(TH * 36 + 0.6 * n1)) * smoothstep(0.10, 0.55, R)
                 + 0.10 * n1 + 0.04 * g) * (1.0 - 0.30 * smoothstep(0.75, 1.12, R))
    elif kind == "spear":
        env = smoothstep(-1.10, -0.40, SL) * (0.45 + 0.55 * smoothstep(-0.7, 0.75, SL))
        core = np.exp(-(T / 0.080) ** 2) * env
        shaft = np.exp(-(T / 0.028) ** 2) * smoothstep(-0.25, 0.55, SL)
        wings = np.exp(-((np.abs(T) - 0.20) / 0.022) ** 2) * (0.35 + 0.65 * np.exp(-((SL - 0.25) / 0.45) ** 2))
        wings = np.maximum(wings, np.exp(-((np.abs(T) - 0.33) / 0.016) ** 2) * 0.7 * np.exp(-((SL - 0.1) / 0.35) ** 2))
        bars = np.zeros_like(X)
        for c, wd, hw in ((0.30, 0.016, 0.26), (0.05, 0.012, 0.20), (-0.22, 0.010, 0.15)):
            bars = np.maximum(bars, np.exp(-((SL - c) / wd) ** 2) * np.exp(-(T / hw) ** 2) * 0.8)
        tip = knot(0.52, -0.52, 8, 0.20, 0.030, 0.2)
        hot = np.maximum.reduce([core, shaft, wings, bars, tip * 0.95])
        shade = (0.20 + 0.20 * (0.5 + 0.5 * np.cos(T * 26 + 0.5 * n1)) * env + 0.10 * n1 + 0.04 * g)
        shade *= 1.0 - 0.35 * smoothstep(0.80, 1.25, np.abs(T)) * 0.6
    elif kind == "vortex":
        hot = 0.92 * np.exp(-(R / 0.085) ** 2) + 0.26 * np.exp(-(R / 0.26) ** 2)
        arms = np.zeros_like(X)
        for i in range(3):
            arms = np.maximum(arms, smoothstep(0.885, 0.997, 0.5 + 0.5 * np.cos(TH - i * TAU / 3 - 3.05 * R)))
        arms *= smoothstep(0.06, 0.24, R) * (1 - smoothstep(0.72, 0.96, R))
        thin = np.zeros_like(X)
        for i in range(6):
            thin = np.maximum(thin, smoothstep(0.95, 0.998, 0.5 + 0.5 * np.cos(TH - i * TAU / 6 - 3.05 * R)))
        thin *= smoothstep(0.10, 0.30, R) * (1 - smoothstep(0.55, 0.88, R))
        hot = np.maximum.reduce([hot, arms * 0.80, thin * 0.62, dring(R, 0.46, 0.014, 18, 0.5) * 0.5,
                                 dring(R, 0.88, 0.012, 30, 0.0) * 0.42])
        shade = (0.28 + 0.24 * (0.5 + 0.5 * np.cos(3.0 * TH - 9.15 * R)) * smoothstep(0.10, 0.5, R)
                 + 0.10 * n1 + 0.04 * g) * (1.0 - 0.30 * smoothstep(0.78, 1.12, R))
    else:  # chain — yıldız düğümleri ve bağlantı halkaları
        hot = np.exp(-(X / 0.05) ** 2) * (0.30 + 0.25 * (0.5 + 0.5 * np.cos(Y * 14.0)))
        for k, yc in enumerate((-0.66, -0.22, 0.22, 0.66)):
            hot = np.maximum(hot, knot(0.0, yc, 8, 0.23, 0.034, 0.2 * k, 0.135, 0.8 * k))
        for yc in (-0.44, 0.0, 0.44):
            rr = np.hypot(X / 0.085, (Y - yc) / 0.15)
            hot = np.maximum(hot, np.exp(-((rr - 1.0) / 0.09) ** 2) * 0.75)
        shade = (0.28 + 0.20 * (0.5 + 0.5 * np.cos(Y * 30.0)) * smoothstep(0.15, 0.55, np.abs(X)) + 0.10 * n1 + 0.04 * g)
        shade *= 1.0 - 0.35 * smoothstep(0.75, 1.12, R)
    return hot, shade


# ════════════════════════════════════════════════════════════════════════════════
# 2) ATEŞ — bazalt plakalar arası kor damarı, alev dilleri
# ════════════════════════════════════════════════════════════════════════════════
def es_fire(kind):
    n1 = fbm(1201, 26, 4)
    n2 = fbm(1202, 9, 3)
    g = pnoise(1203, 1.1)
    rng = np.random.default_rng(1220)
    if kind == "orb":
        wx = X + 0.15 * sample(n1, X, Y)
        wy = Y + 0.15 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1210, 5, 5, wx, wy, 0.95)
        crack = edge_of(F1, F2, 0.070)
        bevel = smoothstep(0.0, 0.34, F2 - F1)
        flame = np.zeros_like(X)
        for i in range(9):
            a = i * TAU / 9 + 0.25 + (rng.random() - 0.5) * 0.22
            flame = np.maximum(flame, tongue(X, Y, 0, 0, a, 0.74 + 0.20 * rng.random(), 0.085,
                                             0.045, 15.0, i * 1.7))
        hot = np.maximum.reduce([np.exp(-(R / 0.12) ** 2) + 0.35 * np.exp(-(R / 0.32) ** 2),
                                 crack * 0.72, flame * 0.95])
        shade = 0.14 + 0.34 * bevel * (0.50 + 0.50 * cv) + 0.10 * n2 + 0.04 * g
        shade = shade * (1.0 - 0.55 * crack) * (1.0 - 0.25 * smoothstep(0.85, 1.2, R))
    elif kind == "spear":
        wx = TL * 2.1 + 0.12 * sample(n1, X, Y)
        wy = SL * 0.55 + 0.12 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1211, 5, 4, wx, wy, 0.95)
        crack = edge_of(F1, F2, 0.060)
        bevel = smoothstep(0.0, 0.34, F2 - F1)
        env = smoothstep(-1.10, -0.45, SL) * (0.40 + 0.60 * smoothstep(-0.8, 0.8, SL))
        flame = np.zeros_like(X)
        for i, off in enumerate((-0.34, -0.19, -0.06, 0.07, 0.20, 0.35)):
            # eğik eksende akan alev dili: T sabit, S boyunca
            along = SL
            perp = TL - off - 0.05 * np.sin(SL * 6.0 + i * 1.3)
            wdt = (0.075 if i in (2, 3) else 0.050) * (0.55 + 0.45 * np.exp(-((SL - 0.2) / 0.6) ** 2))
            flame = np.maximum(flame, np.exp(-(perp / wdt) ** 2) * env * (0.55 + 0.45 * smoothstep(-0.5, 0.6, SL)))
        tip = knot(0.55, -0.55, 6, 0.22, 0.038, 0.3)
        hot = np.maximum.reduce([crack * 0.70 * env, flame * 0.95, tip * 0.9,
                                 np.exp(-(TL / 0.09) ** 2) * smoothstep(-0.3, 0.7, SL) * 0.85])
        shade = 0.12 + 0.32 * bevel * (0.50 + 0.50 * cv) + 0.10 * n2 + 0.04 * g
        shade = shade * (1.0 - 0.5 * crack)
    elif kind == "vortex":
        ang = TH + 2.6 * R
        wx = R * np.cos(ang) + 0.10 * sample(n1, X, Y)
        wy = R * np.sin(ang) + 0.10 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1212, 5, 5, wx, wy, 0.95)
        crack = edge_of(F1, F2, 0.065)
        bevel = smoothstep(0.0, 0.34, F2 - F1)
        flame = np.zeros_like(X)
        for i in range(3):
            # spiral alev kolu: her kolda T'yi sarmal boyunca ölç
            a0 = i * TAU / 3
            d = angdiff(TH - a0 - 3.0 * R)
            wob = 0.05 * np.sin(R * 18.0 + i * 2.0)
            flame = np.maximum(flame, np.exp(-((d * R + wob) / (0.085 * R + 0.015)) ** 2)
                               * smoothstep(0.05, 0.25, R) * (1 - smoothstep(0.70, 0.95, R)))
        hot = np.maximum.reduce([np.exp(-(R / 0.11) ** 2) + 0.35 * np.exp(-(R / 0.30) ** 2),
                                 crack * 0.68, flame * 0.95, dring(R, 0.86, 0.012, 20, 0.5) * 0.5])
        shade = 0.14 + 0.34 * bevel * (0.50 + 0.50 * cv) + 0.10 * n2 + 0.04 * g
        shade = shade * (1.0 - 0.55 * crack) * (1.0 - 0.25 * smoothstep(0.85, 1.2, R))
    else:  # chain — kor kafası: yatay çatlak bantları + alev düğümleri
        wx = X * 0.9 + 0.14 * sample(n1, X, Y)
        wy = Y * 1.5 + 0.14 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1213, 3, 6, wx, wy, 0.95)
        crack = edge_of(F1, F2, 0.055)
        bevel = smoothstep(0.0, 0.34, F2 - F1)
        hot = np.maximum(crack * 0.60, np.exp(-(X / 0.055) ** 2) * (0.30 + 0.25 * (0.5 + 0.5 * np.cos(Y * 12.0))))
        for k, yc in enumerate((-0.66, -0.22, 0.22, 0.66)):
            hot = np.maximum(hot, np.exp(-((X / 0.09) ** 2 + ((Y - yc) / 0.11) ** 2)))
            for j in range(4):
                a = j * TAU / 4 + 0.45 * k
                hot = np.maximum(hot, tongue(X, Y, 0.0, yc, a, 0.20, 0.055, 0.03, 18.0, j + k) * 0.9)
        shade = 0.14 + 0.34 * bevel * (0.50 + 0.50 * cv) + 0.10 * n2 + 0.04 * g
        shade = shade * (1.0 - 0.55 * crack) * (1.0 - 0.30 * smoothstep(0.75, 1.15, R))
    return hot, shade


# ════════════════════════════════════════════════════════════════════════════════
# 3) KAYA — yontulmuş çatlak kütle, damarlı mermer (en düşük ışıma)
# ════════════════════════════════════════════════════════════════════════════════
def es_stone(kind):
    n1 = fbm(1301, 20, 4)
    n2 = fbm(1302, 7, 3)
    g = pnoise(1303, 1.0)
    vein_src = 1.0 - np.abs(fbm(1304, 15, 3))
    vein = smoothstep(0.905, 0.995, vein_src)
    if kind == "orb":
        wx = X + 0.20 * sample(n1, X, Y)
        wy = Y + 0.20 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1310, 4, 4, wx, wy, 0.95)
        edge = F2 - F1
        crack = edge_of(F1, F2, 0.048)
        plate = smoothstep(0.0, 0.30, edge)
        shade = (0.14 + 0.54 * plate * (0.45 + 0.55 * cv) + 0.10 * n2 + 0.05 * g)
        shade = shade * (1.0 - 0.78 * crack) * (1.0 - 0.25 * smoothstep(0.85, 1.2, R))
        # çatlak dibi: kor damarı — ince, doygun, merkeze yakın daha güçlü
        hot = np.maximum(crack * (0.58 + 0.30 * (0.4 + 0.6 * smoothstep(0.12, 0.72, R))), vein * 0.52)
        hot = np.maximum(hot, np.exp(-(R / 0.10) ** 2) * 0.72)
    elif kind == "spear":
        wx = TL * 2.0 + 0.14 * sample(n1, X, Y)
        wy = SL * 0.50 + 0.14 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1311, 4, 3, wx, wy, 0.95)
        edge = F2 - F1
        crack = edge_of(F1, F2, 0.042)
        plate = smoothstep(0.0, 0.30, edge)
        # yontu yivleri: boyuna çizgiler
        flute = 0.5 + 0.5 * np.cos(TL * 16.0 + 0.8 * np.sin(SL * 4.0))
        shade = (0.12 + 0.42 * plate * (0.45 + 0.55 * cv) + 0.20 * flute * (0.4 + 0.6 * plate) + 0.09 * n2 + 0.04 * g)
        shade = shade * (1.0 - 0.74 * crack)
        hot = np.maximum(crack * 0.68, vein * 0.46)
        hot = np.maximum(hot, np.exp(-(TL / 0.030) ** 2) * smoothstep(-0.5, 0.8, SL) * 0.82)
    elif kind == "vortex":
        ang = TH + 2.4 * R
        wx = R * np.cos(ang) + 0.12 * sample(n1, X, Y)
        wy = R * np.sin(ang) + 0.12 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1312, 5, 4, wx, wy, 0.95)
        edge = F2 - F1
        crack = edge_of(F1, F2, 0.048)
        plate = smoothstep(0.0, 0.30, edge)
        shade = (0.14 + 0.52 * plate * (0.45 + 0.55 * cv) + 0.10 * n2 + 0.05 * g)
        shade = shade * (1.0 - 0.78 * crack) * (1.0 - 0.25 * smoothstep(0.85, 1.2, R))
        hot = np.maximum(crack * (0.58 + 0.30 * (0.4 + 0.6 * smoothstep(0.12, 0.72, R))), vein * 0.50)
        hot = np.maximum(hot, np.exp(-(R / 0.10) ** 2) * 0.72)
        hot = np.maximum(hot, dring(R, 0.86, 0.012, 24, 0.3) * 0.55)
    else:  # chain — yontulmuş taş bloklar + taş topuz
        wx = X * 0.8 + 0.16 * sample(n1, X, Y)
        wy = Y * 1.7 + 0.16 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1313, 3, 6, wx, wy, 0.95)
        edge = F2 - F1
        crack = edge_of(F1, F2, 0.045)
        plate = smoothstep(0.0, 0.30, edge)
        shade = (0.14 + 0.52 * plate * (0.45 + 0.55 * cv) + 0.10 * n2 + 0.05 * g)
        shade = shade * (1.0 - 0.76 * crack) * (1.0 - 0.28 * smoothstep(0.75, 1.15, R))
        hot = np.maximum(crack * 0.62, vein * 0.46)
        # zincir halkaları: kalın yontulmuş taş baklalar (içi koyu, kenarı kor)
        for k, yc in enumerate((-0.66, -0.22, 0.22, 0.66)):
            rr = np.hypot(X / 0.165, (Y - yc) / 0.105)
            aa = np.arctan2((Y - yc) / 0.105, X / 0.165)
            link = np.exp(-((rr - 0.86) / 0.20) ** 2) * (0.62 + 0.38 * np.cos(aa * 2.0 + k))
            hot = np.maximum(hot, link * 0.80)
            # bakla içi oyuk: koyu taş yüzey, kenar kor gibi parlar
            shade = np.where(rr < 0.80, shade * 0.66, shade)
            shade = np.maximum(shade, np.exp(-((rr - 0.86) / 0.13) ** 2) * 0.52)
    return hot, shade


# ════════════════════════════════════════════════════════════════════════════════
# 4) YILDIRIM — ince dallanan şimşek, lacivert kabuk
# ════════════════════════════════════════════════════════════════════════════════
def es_lightning(kind):
    n1 = fbm(1401, 18, 3)
    g = pnoise(1403, 1.0)
    fil = smoothstep(0.86, 0.995, 1.0 - np.abs(fbm(1405, 11, 3)))
    core = np.zeros_like(X)
    halo = np.zeros_like(X)
    if kind == "orb":
        rng = np.random.default_rng(1410)
        bolts = []
        for i in range(6):
            a = i * TAU / 6 + 0.22 + (rng.random() - 0.5) * 0.3
            L = 0.93 if i % 2 == 0 else 0.64
            bolts += bolt((0.05 * math.cos(a), 0.05 * math.sin(a)),
                          (L * math.cos(a), L * math.sin(a)), 1420 + i, 0.20, 5, 2, 0.34)
        c, h = bolt_field(bolts, 0.013, 0.050)
        core = np.maximum(core, c)
        halo = np.maximum(halo, h)
        core = np.maximum(core, np.exp(-(R / 0.105) ** 2))
        halo = np.maximum(halo, 0.45 * np.exp(-(R / 0.26) ** 2))
        core = np.maximum(core, dring(R, 0.62, 0.010, 20, 0.3) * 0.55)
        shade = 0.20 + 0.26 * fil * (0.35 + 0.65 * smoothstep(0.1, 0.7, R)) + 0.12 * n1 + 0.05 * g
        shade *= 1.0 - 0.30 * smoothstep(0.80, 1.15, R)
    elif kind == "spear":
        bolts = bolt((-1.00, 1.00), (1.06, -1.06), 1431, 0.22, 6, 6, 0.30)
        c, h = bolt_field(bolts, 0.014, 0.055)
        core = np.maximum(core, c)
        halo = np.maximum(halo, h)
        # yan kıvılcım yayları
        for j, off in enumerate((-0.26, 0.26)):
            bolts2 = bolt((-0.75 - 0.1 * j, 0.75 - 0.26 + 0.1 * j), (0.62 + 0.12 * j, -0.62 + 0.26 - 0.12 * j),
                          1440 + j, 0.26, 5, 2, 0.30)
            c2, h2 = bolt_field(bolts2, 0.010, 0.042)
            core = np.maximum(core, c2 * 0.80)
            halo = np.maximum(halo, h2 * 0.75)
        tip = knot(0.55, -0.55, 6, 0.22, 0.030, 0.4)
        core = np.maximum(core, tip * 0.92)
        shade = 0.18 + 0.24 * fil + 0.12 * n1 + 0.05 * g
        shade *= 1.0 - 0.35 * smoothstep(0.85, 1.25, np.abs(TL)) * 0.7
    elif kind == "vortex":
        rng = np.random.default_rng(1450)
        bolts = []
        for k in range(3):
            a0 = k * TAU / 3 + 0.4
            pts = []
            for j in range(9):
                t = j / 8.0
                rr = 0.06 + 0.82 * t
                aa = a0 + 3.4 * t + (rng.random() - 0.5) * 0.16 * (j > 0)
                pts.append((rr * math.cos(aa), rr * math.sin(aa)))
            bolts.append((pts, 1.0))
        c, h = bolt_field(bolts, 0.013, 0.050)
        core = np.maximum(core, c)
        halo = np.maximum(halo, h)
        core = np.maximum(core, np.exp(-(R / 0.105) ** 2))
        halo = np.maximum(halo, 0.45 * np.exp(-(R / 0.26) ** 2))
        core = np.maximum(core, dring(R, 0.88, 0.011, 26, 0.2) * 0.50)
        shade = 0.20 + 0.26 * fil + 0.12 * n1 + 0.05 * g
        shade *= 1.0 - 0.30 * smoothstep(0.80, 1.15, R)
    else:  # chain — düğümler arası zikzak kıvılcım kordonu
        ys = (-0.92, -0.44, 0.0, 0.44, 0.92)
        for j in range(len(ys) - 1):
            bolts = bolt((0.04 * (j % 2 * 2 - 1), ys[j]), (-0.04 * (j % 2 * 2 - 1), ys[j + 1]),
                         1460 + j, 0.30, 4, 1, 0.4)
            c, h = bolt_field(bolts, 0.013, 0.048)
            core = np.maximum(core, c)
            halo = np.maximum(halo, h)
        for k, yc in enumerate((-0.66, -0.22, 0.22, 0.66)):
            core = np.maximum(core, knot(0.0, yc, 6, 0.20, 0.030, 0.3 * k, 0.10, 0.0) * 0.92)
        shade = 0.20 + 0.24 * fil + 0.12 * n1 + 0.05 * g
        shade *= 1.0 - 0.32 * smoothstep(0.75, 1.15, R)
    hot = np.maximum(core, halo * 0.62)
    return hot, shade


# ════════════════════════════════════════════════════════════════════════════════
# 5) RÜZGÂR — akıntı çizgileri, girdap tüyleri
# ════════════════════════════════════════════════════════════════════════════════
def es_wind(kind):
    n1 = fbm(1501, 20, 3)
    n2 = fbm(1502, 8, 3)
    g = pnoise(1503, 1.1)
    if kind == "orb":
        # loblu eş merkezli akım çizgileri + 3 tüy kolu
        phi = R * 1.0 + 0.10 * np.sin(3.0 * TH + 1.4 * R) + 0.05 * np.sin(5.0 * TH - 2.0 * R + 1.0)
        lines = smoothstep(0.90, 0.995, 0.5 + 0.5 * np.cos(TAU * 6.0 * phi))
        lines *= smoothstep(0.10, 0.22, R) * (1.0 - smoothstep(0.80, 0.97, R))
        arms = np.zeros_like(X)
        for i in range(3):
            a0 = i * TAU / 3 + 0.5
            d = angdiff(TH - a0 - 2.2 * R)
            arms = np.maximum(arms, np.exp(-((d * R) / (0.10 * R + 0.03)) ** 2)
                              * smoothstep(0.08, 0.25, R) * (1 - smoothstep(0.68, 0.95, R)))
        hot = np.maximum.reduce([lines * 0.85, arms * 0.70, ring(R, 0.14, 0.020) * 0.85,
                                 np.exp(-(R / 0.06) ** 2) * 0.9])
        shade = (0.22 + 0.20 * (0.5 + 0.5 * np.cos(TAU * 3.0 * phi)) * smoothstep(0.12, 0.4, R)
                 + 0.10 * n1 + 0.05 * g) * (1.0 - 0.30 * smoothstep(0.78, 1.12, R))
    elif kind == "spear":
        # boyuna akan şeritler: sabit T'de salınan çizgiler
        wave = 0.045 * np.sin(SL * 5.0 + 0.8) + 0.02 * np.sin(SL * 11.0 + 2.0)
        lines = smoothstep(0.90, 0.995, 0.5 + 0.5 * np.cos(TAU * 3.5 * (TL + wave)))
        lines *= smoothstep(-1.15, -0.55, SL) * (0.45 + 0.55 * smoothstep(-0.7, 0.8, SL))
        streak = np.zeros_like(X)
        for i, off in enumerate((-0.42, -0.14, 0.10, 0.38)):
            perp = TL - off - 0.06 * np.sin(SL * 4.0 + i * 1.4)
            streak = np.maximum(streak, np.exp(-(perp / 0.055) ** 2) * smoothstep(-0.95, -0.2, SL)
                                * (1 - smoothstep(0.55, 1.05, SL)) * (0.55 + 0.45 * np.cos(SL * 9.0 + i)))
        hot = np.maximum.reduce([lines * 0.85, streak * 0.80,
                                 np.exp(-(TL / 0.04) ** 2) * smoothstep(-0.4, 0.85, SL) * 0.9,
                                 knot(0.55, -0.55, 6, 0.20, 0.030, 0.2) * 0.85])
        shade = (0.20 + 0.18 * (0.5 + 0.5 * np.cos(TAU * 1.75 * (TL + wave))) + 0.10 * n1 + 0.05 * g)
        shade *= 1.0 - 0.35 * smoothstep(0.80, 1.22, np.abs(TL)) * 0.6
    elif kind == "vortex":
        # sıkı sarmal akım çizgileri
        phi = TH - 2.6 * R
        lines = smoothstep(0.90, 0.995, 0.5 + 0.5 * np.cos(TAU * 4.0 * phi))
        lines *= smoothstep(0.08, 0.22, R) * (1.0 - smoothstep(0.78, 0.96, R))
        phi2 = TH - 2.6 * R
        arms = smoothstep(0.80, 0.995, 0.5 + 0.5 * np.cos(2.0 * phi2)) * smoothstep(0.06, 0.2, R) * (1 - smoothstep(0.70, 0.95, R))
        hot = np.maximum.reduce([lines * 0.80, arms * 0.75, np.exp(-(R / 0.075) ** 2) * 0.95,
                                 dring(R, 0.88, 0.012, 22, 0.4) * 0.55, ring(R, 0.30, 0.016) * 0.6])
        shade = (0.22 + 0.22 * (0.5 + 0.5 * np.cos(4.0 * phi)) * smoothstep(0.10, 0.4, R)
                 + 0.10 * n1 + 0.05 * g) * (1.0 - 0.30 * smoothstep(0.78, 1.12, R))
    else:  # chain — her düğümün etrafında akım halkaları, arada S kıvrımları
        hot = np.zeros_like(X)
        for k, yc in enumerate((-0.66, -0.22, 0.22, 0.66)):
            dx, dy = X, Y - yc
            rr = np.hypot(dx, dy)
            aa = np.arctan2(dy, dx)
            swirl = smoothstep(0.88, 0.995, 0.5 + 0.5 * np.cos(3.0 * (aa - 2.4 * rr) * 2.0))
            swirl *= smoothstep(0.05, 0.14, rr) * (1 - smoothstep(0.30, 0.42, rr))
            hot = np.maximum(hot, swirl * 0.80)
            hot = np.maximum(hot, np.exp(-(rr / 0.075) ** 2) * 0.95)
        # arada akan bağ şeritleri
        for yc in (-0.44, 0.0, 0.44):
            band = np.exp(-((X - 0.07 * np.sin((Y - yc) * 22.0)) / 0.030) ** 2) * np.exp(-((Y - yc) / 0.11) ** 2)
            hot = np.maximum(hot, band * 0.85)
        shade = (0.22 + 0.18 * (0.5 + 0.5 * np.cos(Y * 22.0)) * smoothstep(0.10, 0.45, np.abs(X)) + 0.10 * n1 + 0.05 * g)
        shade *= 1.0 - 0.32 * smoothstep(0.75, 1.12, R)
    return hot, shade


# ════════════════════════════════════════════════════════════════════════════════
# 6) SU — kabarcıklı akış, dalga kırılması, kostik ağı
# ════════════════════════════════════════════════════════════════════════════════
def es_water(kind):
    n1 = fbm(1601, 24, 4)
    n2 = fbm(1602, 8, 3)
    g = pnoise(1603, 1.1)
    rng = np.random.default_rng(1620)
    if kind == "orb":
        wx = X + 0.22 * sample(n1, X, Y)
        wy = Y + 0.22 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1610, 5, 5, wx, wy, 0.95)
        caustic = edge_of(F1, F2, 0.050) * (0.55 + 0.45 * cv)
        ripple = np.zeros_like(X)
        for j, (rad, w, k) in enumerate(((0.24, 0.022, 0), (0.44, 0.020, 9), (0.66, 0.018, 14), (0.88, 0.016, 20))):
            wob = rad * (1.0 + 0.045 * np.sin(k * TH + j * 1.3))
            ripple = np.maximum(ripple, np.exp(-((R - wob) / w) ** 2) * (0.9 - 0.14 * j))
        drops = np.zeros_like(X)
        for _ in range(11):
            a = rng.random() * TAU
            rr = 0.16 + rng.random() * 0.70
            s = 0.028 + rng.random() * 0.035
            dx, dy = X - rr * math.cos(a), Y - rr * math.sin(a)
            drops = np.maximum(drops, np.exp(-(dx * dx + dy * dy) / (s * s)))
        hot = np.maximum.reduce([np.exp(-(R / 0.11) ** 2) + 0.40 * np.exp(-(R / 0.30) ** 2),
                                 caustic * 0.62, ripple * 0.88, drops * 0.85])
        shade = (0.16 + 0.24 * (0.5 + 0.5 * np.cos(2.0 * R * 7.0 + 2.0 * n1)) * (0.4 + 0.6 * smoothstep(0.1, 0.7, R))
                 + 0.12 * n2 + 0.04 * g) * (1.0 - 0.30 * smoothstep(0.82, 1.15, R))
    elif kind == "spear":
        wx = TL * 2.0 + 0.18 * sample(n1, X, Y)
        wy = SL * 0.55 + 0.18 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1611, 5, 4, wx, wy, 0.95)
        caustic = edge_of(F1, F2, 0.045) * (0.55 + 0.45 * cv)
        env = smoothstep(-1.10, -0.50, SL) * (0.40 + 0.60 * smoothstep(-0.8, 0.8, SL))
        ribbons = np.zeros_like(X)
        for i, off in enumerate((-0.30, -0.05, 0.18, 0.40)):
            perp = TL - off - 0.07 * np.sin(SL * 5.0 + i * 1.1)
            wdt = (0.085 if i == 1 else 0.060)
            ribbons = np.maximum(ribbons, np.exp(-(perp / wdt) ** 2) * env * (0.6 + 0.4 * np.cos(SL * 8.0 + i)))
        drops = np.zeros_like(X)
        for _ in range(10):
            sl = -0.85 + rng.random() * 1.7
            tl = (rng.random() - 0.5) * 1.1
            s = 0.030 + rng.random() * 0.030
            sx = (sl + tl) * 0.7071; sy = (tl - sl) * 0.7071
            drops = np.maximum(drops, np.exp(-((X - sx) ** 2 + (Y - sy) ** 2) / (s * s)))
        hot = np.maximum.reduce([caustic * 0.55 * env, ribbons * 0.90, drops * 0.85,
                                 np.exp(-(TL / 0.045) ** 2) * smoothstep(-0.4, 0.85, SL) * 0.9,
                                 knot(0.55, -0.55, 6, 0.22, 0.034, 0.3) * 0.9])
        shade = (0.14 + 0.22 * (0.5 + 0.5 * np.cos(TL * 15.0 + 0.9 * np.sin(SL * 5.0))) * env + 0.12 * n2 + 0.04 * g)
        shade *= 1.0 - 0.30 * smoothstep(0.82, 1.25, np.abs(TL)) * 0.5
    elif kind == "vortex":
        ang = TH + 2.5 * R
        wx = R * np.cos(ang) + 0.16 * sample(n1, X, Y)
        wy = R * np.sin(ang) + 0.16 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1612, 5, 5, wx, wy, 0.95)
        caustic = edge_of(F1, F2, 0.050) * (0.55 + 0.45 * cv)
        arms = np.zeros_like(X)
        for i in range(3):
            d = angdiff(TH - i * TAU / 3 - 3.0 * R)
            arms = np.maximum(arms, np.exp(-((d * R) / (0.075 * R + 0.02)) ** 2)
                              * smoothstep(0.05, 0.22, R) * (1 - smoothstep(0.70, 0.95, R)))
        hot = np.maximum.reduce([np.exp(-(R / 0.11) ** 2) + 0.40 * np.exp(-(R / 0.30) ** 2),
                                 caustic * 0.58, arms * 0.92, dring(R, 0.88, 0.012, 22, 0.4) * 0.55])
        shade = (0.16 + 0.24 * (0.5 + 0.5 * np.cos(3.0 * TH - 9.0 * R + 1.0)) * smoothstep(0.08, 0.4, R)
                 + 0.12 * n2 + 0.04 * g) * (1.0 - 0.30 * smoothstep(0.82, 1.15, R))
    else:  # chain — damla dizisi ve halkaları
        hot = np.zeros_like(X)
        for k, yc in enumerate((-0.66, -0.22, 0.22, 0.66)):
            dx, dy = X, Y - yc
            rr = np.hypot(dx / 0.30, dy / 0.20)
            aa = np.arctan2(dy / 0.20, dx / 0.30)
            # sıvı damla: koyu gövde, altta kalın parlak kenar, sol üstte ışık noktası
            body = smoothstep(1.02, 0.86, rr) * (0.28 + 0.24 * smoothstep(0.95, 0.15, rr) + 0.14 * smoothstep(-0.1, 0.9, dy / 0.20))
            rim = np.exp(-((rr - 0.92) / 0.075) ** 2) * (0.62 + 0.38 * np.cos(aa * 2.0 + k * 1.1))
            hi = np.exp(-(((dx + 0.095) ** 2 + (dy + 0.070) ** 2) / 0.050 ** 2))
            hot = np.maximum.reduce([hot, body * 0.68, rim * 0.92, hi * 0.94])
        for yc in (-0.44, 0.0, 0.44):
            hot = np.maximum(hot, np.exp(-(X / 0.032) ** 2) * np.exp(-((Y - yc) / 0.09) ** 2) * 0.72)
        shade = (0.16 + 0.22 * (0.5 + 0.5 * np.cos(Y * 20.0 + 2.0 * np.sin(X * 6.0))) * smoothstep(0.12, 0.5, np.abs(X))
                 + 0.12 * n2 + 0.04 * g) * (1.0 - 0.30 * smoothstep(0.75, 1.15, R))
    return hot, shade


# ════════════════════════════════════════════════════════════════════════════════
# 7) KAN — koyu damar ağı, pıhtı, ıslak parlama (en ağır öz)
# ════════════════════════════════════════════════════════════════════════════════
def es_blood(kind):
    n1 = fbm(1701, 24, 4)
    n2 = fbm(1702, 8, 3)
    g = pnoise(1703, 1.1)
    rng = np.random.default_rng(1720)

    def bead(cx, cy, rx, ry, hi=True):
        d = np.hypot((X - cx) / rx, (Y - cy) / ry)
        body = smoothstep(1.05, 0.80, d)
        out = body * 0.55
        if hi:
            hx = (X - cx + rx * 0.32) / (rx * 0.26)
            hy = (Y - cy + ry * 0.34) / (ry * 0.26)
            out = np.maximum(out, np.exp(-(hx * hx + hy * hy)) * body * 1.0)
        return out

    if kind == "orb":
        wx = X + 0.18 * sample(n1, X, Y)
        wy = Y + 0.18 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1710, 3, 3, wx, wy, 0.95)
        vbody = edge_of(F1, F2, 0.16)
        vcore = edge_of(F1, F2, 0.045)
        hot = np.maximum(vbody * 0.62, vcore * 0.95)
        hot = np.maximum(hot, bead(0.0, 0.0, 0.26, 0.26, True) * 0.9)
        for _ in range(9):
            a = rng.random() * TAU
            rr = 0.42 + rng.random() * 0.45
            s = 0.035 + rng.random() * 0.055
            hot = np.maximum(hot, bead(rr * math.cos(a), rr * math.sin(a), s, s * (0.85 + 0.3 * rng.random())) * 0.95)
        hot *= 1.0 - 0.45 * smoothstep(0.88, 1.15, R)
        shade = (0.12 + 0.26 * (0.5 + 0.5 * np.cos(2.0 * R * 6.0 + 2.0 * n1)) * smoothstep(0.15, 0.7, R)
                 + 0.10 * n2 + 0.04 * g) * (1.0 - 0.30 * smoothstep(0.82, 1.15, R))
    elif kind == "spear":
        wx = TL * 2.0 + 0.16 * sample(n1, X, Y)
        wy = SL * 0.50 + 0.16 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1711, 4, 3, wx, wy, 0.95)
        vbody = edge_of(F1, F2, 0.14)
        vcore = edge_of(F1, F2, 0.040)
        env = smoothstep(-1.10, -0.50, SL) * (0.45 + 0.55 * smoothstep(-0.8, 0.8, SL))
        hot = np.maximum(vbody * 0.58 * env, vcore * 0.92 * env)
        for i, off in enumerate((-0.30, -0.06, 0.16, 0.36)):
            perp = TL - off - 0.05 * np.sin(SL * 6.0 + i * 1.5)
            hot = np.maximum(hot, np.exp(-(perp / (0.07 if i == 1 else 0.045)) ** 2) * env
                             * (0.55 + 0.45 * smoothstep(-0.5, 0.7, SL)))
        # sarkan damlalar
        for sl, tl, s in ((0.55, 0.02, 0.075), (-0.30, -0.16, 0.05), (0.15, 0.22, 0.055), (0.80, -0.10, 0.04)):
            sx = (sl + tl) * 0.7071
            sy = (tl - sl) * 0.7071
            hot = np.maximum(hot, bead(sx, sy, s * 0.8, s * 1.25, True) * 0.95)
        shade = (0.10 + 0.24 * (0.5 + 0.5 * np.cos(TL * 16.0 + 0.8 * np.sin(SL * 5.0))) * env + 0.10 * n2 + 0.04 * g)
        shade *= 1.0 - 0.30 * smoothstep(0.82, 1.25, np.abs(TL)) * 0.5
    elif kind == "vortex":
        ang = TH + 2.6 * R
        wx = R * np.cos(ang) + 0.14 * sample(n1, X, Y)
        wy = R * np.sin(ang) + 0.14 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1712, 4, 4, wx, wy, 0.95)
        vbody = edge_of(F1, F2, 0.16)
        vcore = edge_of(F1, F2, 0.045)
        hot = np.maximum(vbody * 0.62, vcore * 0.95)
        for i in range(3):
            d = angdiff(TH - i * TAU / 3 - 3.0 * R)
            hot = np.maximum(hot, np.exp(-((d * R) / (0.085 * R + 0.02)) ** 2)
                             * smoothstep(0.05, 0.22, R) * (1 - smoothstep(0.70, 0.95, R)))
        hot = np.maximum(hot, bead(0.0, 0.0, 0.24, 0.24, True) * 0.9)
        for _ in range(7):
            a = rng.random() * TAU
            rr = 0.5 + rng.random() * 0.38
            s = 0.035 + rng.random() * 0.05
            hot = np.maximum(hot, bead(rr * math.cos(a), rr * math.sin(a), s, s) * 0.95)
        hot *= 1.0 - 0.45 * smoothstep(0.88, 1.15, R)
        shade = (0.12 + 0.26 * (0.5 + 0.5 * np.cos(3.0 * TH - 9.0 * R)) * smoothstep(0.10, 0.5, R)
                 + 0.10 * n2 + 0.04 * g) * (1.0 - 0.30 * smoothstep(0.82, 1.15, R))
    else:  # chain — pıhtı boncukları, ince tel ve sarkan damlalar
        hot = np.zeros_like(X)
        for k, yc in enumerate((-0.66, -0.22, 0.22, 0.66)):
            hot = np.maximum(hot, bead(0.0, yc, 0.20, 0.165, True) * 0.95)
        for yc in (-0.44, 0.0, 0.44):
            hot = np.maximum(hot, np.exp(-(X / 0.032) ** 2) * np.exp(-((Y - yc) / 0.13) ** 2) * 0.85)
        for _ in range(10):
            a = rng.random() * TAU
            rr = 0.34 + rng.random() * 0.55
            s = 0.025 + rng.random() * 0.04
            hot = np.maximum(hot, bead(rr * math.cos(a), rr * math.sin(a), s, s * 1.1) * 0.9)
        hot *= 1.0 - 0.40 * smoothstep(0.85, 1.15, R)
        shade = (0.12 + 0.22 * (0.5 + 0.5 * np.cos(Y * 22.0)) * smoothstep(0.12, 0.5, np.abs(X)) + 0.10 * n2 + 0.04 * g)
        shade *= 1.0 - 0.30 * smoothstep(0.80, 1.15, R)
    return hot, shade


# ════════════════════════════════════════════════════════════════════════════════
# 8) ASİT — kabarcık hücreleri, asit damlaları, köpük ağı
# ════════════════════════════════════════════════════════════════════════════════
def bubble(cx, cy, rad, rim=0.22, hi=0.75, fill=0.30):
    d = np.hypot(X - cx, Y - cy) / rad
    out = np.exp(-((d - 1.0) / rim) ** 2) + fill * smoothstep(1.0, 0.80, d)
    hx = (X - cx + rad * 0.36) / (rad * 0.26)
    hy = (Y - cy + rad * 0.36) / (rad * 0.26)
    out = np.maximum(out, hi * np.exp(-(hx * hx + hy * hy)) * (d < 0.92))
    return out


def es_acid(kind):
    n1 = fbm(1801, 24, 4)
    n2 = fbm(1802, 8, 3)
    g = pnoise(1803, 1.1)
    rng = np.random.default_rng(1820)
    if kind == "orb":
        wx = X + 0.20 * sample(n1, X, Y)
        wy = Y + 0.20 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1810, 5, 5, wx, wy, 0.95)
        foam = edge_of(F1, F2, 0.075) * (0.55 + 0.45 * cv)
        hot = np.maximum(np.exp(-(R / 0.13) ** 2), foam * 0.42)
        hot = np.maximum(hot, bubble(0.0, 0.0, 0.17, 0.16, 0.85, 0.42))
        for ring_r, count, r0, jit in ((0.36, 7, 0.085, 0.10), (0.62, 10, 0.070, 0.14), (0.83, 12, 0.048, 0.16)):
            for i in range(count):
                a = i * TAU / count + rng.random() * 0.4
                rr = ring_r + (rng.random() - 0.5) * jit
                rad = r0 * (0.65 + 0.7 * rng.random())
                hot = np.maximum(hot, bubble(rr * math.cos(a), rr * math.sin(a), rad) * 0.95)
        hot *= 1.0 - 0.35 * smoothstep(0.90, 1.12, R)
        shade = (0.14 + 0.26 * (0.5 + 0.5 * np.cos(2.0 * R * 7.0 + 2.0 * n1)) * smoothstep(0.15, 0.7, R)
                 + 0.10 * n2 + 0.04 * g) * (1.0 - 0.30 * smoothstep(0.82, 1.15, R))
    elif kind == "spear":
        wx = TL * 2.0 + 0.16 * sample(n1, X, Y)
        wy = SL * 0.50 + 0.16 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1811, 4, 3, wx, wy, 0.95)
        foam = edge_of(F1, F2, 0.065) * (0.55 + 0.45 * cv)
        env = smoothstep(-1.10, -0.50, SL) * (0.45 + 0.55 * smoothstep(-0.8, 0.8, SL))
        hot = np.maximum(foam * 0.40 * env, np.exp(-(TL / 0.075) ** 2) * env * 0.85)
        for sl, tl, rad in ((-0.55, 0.10, 0.075), (-0.25, -0.16, 0.060), (0.05, 0.20, 0.070), (0.28, -0.06, 0.090),
                            (0.55, 0.14, 0.060), (0.78, -0.02, 0.055), (-0.75, -0.05, 0.050)):
            sx = (sl + tl) * 0.7071
            sy = (tl - sl) * 0.7071
            hot = np.maximum(hot, bubble(sx, sy, rad) * 0.95)
        shade = (0.12 + 0.24 * (0.5 + 0.5 * np.cos(TL * 16.0 + 0.8 * np.sin(SL * 5.0))) * env + 0.10 * n2 + 0.04 * g)
        shade *= 1.0 - 0.30 * smoothstep(0.82, 1.25, np.abs(TL)) * 0.5
    elif kind == "vortex":
        ang = TH + 2.5 * R
        wx = R * np.cos(ang) + 0.16 * sample(n1, X, Y)
        wy = R * np.sin(ang) + 0.16 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1812, 5, 5, wx, wy, 0.95)
        foam = edge_of(F1, F2, 0.075) * (0.55 + 0.45 * cv)
        hot = np.maximum(np.exp(-(R / 0.12) ** 2), foam * 0.42)
        hot = np.maximum(hot, bubble(0.0, 0.0, 0.15, 0.16, 0.85, 0.42))
        for i in range(3):
            for j in range(5):
                rr = 0.24 + 0.15 * j + (rng.random() - 0.5) * 0.05
                a = i * TAU / 3 + 2.7 * rr + (rng.random() - 0.5) * 0.2
                rad = (0.095 - 0.012 * j) * (0.7 + 0.5 * rng.random())
                hot = np.maximum(hot, bubble(rr * math.cos(a), rr * math.sin(a), rad) * 0.95)
        hot *= 1.0 - 0.35 * smoothstep(0.90, 1.12, R)
        shade = (0.14 + 0.26 * (0.5 + 0.5 * np.cos(3.0 * TH - 9.0 * R)) * smoothstep(0.10, 0.5, R)
                 + 0.10 * n2 + 0.04 * g) * (1.0 - 0.30 * smoothstep(0.82, 1.15, R))
    else:  # chain — dikey kabarcık dizisi
        hot = np.zeros_like(X)
        for k, yc in enumerate((-0.66, -0.22, 0.22, 0.66)):
            rad = 0.155 if k % 2 == 0 else 0.130
            hot = np.maximum(hot, bubble(0.0, yc, rad, 0.20, 0.85, 0.38) * 0.95)
        for _ in range(14):
            a = rng.random() * TAU
            rr = 0.26 + rng.random() * 0.60
            s = 0.028 + rng.random() * 0.045
            hot = np.maximum(hot, bubble(rr * math.cos(a), rr * math.sin(a), s) * 0.9)
        for yc in (-0.44, 0.0, 0.44):
            hot = np.maximum(hot, np.exp(-(X / 0.045) ** 2) * np.exp(-((Y - yc) / 0.12) ** 2) * 0.8)
        hot *= 1.0 - 0.35 * smoothstep(0.88, 1.12, R)
        shade = (0.14 + 0.24 * (0.5 + 0.5 * np.cos(Y * 22.0)) * smoothstep(0.12, 0.5, np.abs(X)) + 0.10 * n2 + 0.04 * g)
        shade *= 1.0 - 0.30 * smoothstep(0.80, 1.15, R)
    return hot, shade


# ════════════════════════════════════════════════════════════════════════════════
# 9) KEMİK — gözenekli kalsiyum, çatlak, omur/uzun kemik (düşük ışıma)
# ════════════════════════════════════════════════════════════════════════════════
def pores(seed, count, rmin, rmax, xmask=None):
    """Rastgele gözenek maskesi (1 = delik içi) ve kenar halkası."""
    rng = np.random.default_rng(seed)
    d = np.full(X.shape, 9.0)
    for _ in range(count):
        cx = rng.random() * 2.0 - 1.0
        cy = rng.random() * 2.0 - 1.0
        rad = rmin + rng.random() * (rmax - rmin)
        if xmask is not None and not xmask(cx, cy):
            continue
        d = np.minimum(d, np.hypot(X - cx, Y - cy) / rad)
    return smoothstep(1.0, 0.72, d), np.exp(-((d - 1.0) / 0.30) ** 2)


def es_bone(kind):
    n1 = fbm(1901, 22, 4)
    n2 = fbm(1902, 7, 3)
    g = pnoise(1903, 1.0)
    if kind == "orb":
        wx = X + 0.16 * sample(n1, X, Y)
        wy = Y + 0.16 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1910, 4, 4, wx, wy, 0.95)
        edge = F2 - F1
        crack = edge_of(F1, F2, 0.050)
        plate = smoothstep(0.0, 0.28, edge)
        pm, prim = pores(1911, 58, 0.016, 0.040)
        shade = (0.24 + 0.44 * plate * (0.45 + 0.55 * cv) + 0.10 * n2 + 0.05 * g)
        shade = shade * (1.0 - 0.78 * crack) * (1.0 - 0.90 * pm) * (1.0 - 0.25 * smoothstep(0.85, 1.2, R))
        # kırık çizgileri: kemiğin içinden sızan soluk ışık
        hot = np.maximum(crack * (0.46 + 0.18 * smoothstep(0.1, 0.7, R)), prim * pm * 0.26)
        hot = np.maximum(hot, np.exp(-(R / 0.11) ** 2) * 0.66)
        hot = hot * (1.0 - pm)
    elif kind == "spear":
        # uzun kemik: eğik gövde + iki topuz
        ax, ay, bx, by = -0.80, 0.80, 0.80, -0.80
        dseg = seg_d(X, Y, ax, ay, bx, by)
        wsh = 0.155
        bone = np.maximum(smoothstep(wsh + 0.035, wsh - 0.01, dseg),
                          np.maximum(smoothstep(0.235, 0.19, np.hypot(X - ax, Y - ay)),
                                     smoothstep(0.235, 0.19, np.hypot(X - bx, Y - by))))
        F1, F2, cv, _ = voronoi(1912, 5, 3, TL * 1.6 + 0.1 * n1, SL * 0.6 + 0.1 * n1, 0.95)
        crack = edge_of(F1, F2, 0.045)
        pm, prim = pores(1913, 46, 0.013, 0.034, lambda cx, cy: seg_d(np.array([cx]), np.array([cy]), ax, ay, bx, by)[0] < 0.20)
        # boyuna kemik lifleri (periost çizgileri)
        fiber = 0.5 + 0.5 * np.cos(TL * 40.0 + 1.4 * np.sin(SL * 7.0) + 0.6 * n1)
        # ana kırık: gövde boyunca zikzak çatlak
        fr = SL * 0.55 + 0.13 * np.sin(SL * 9.0 + 1.0) + 0.06 * n1
        fracture = np.exp(-((fr - 0.02) / 0.035) ** 2)
        shade = (0.10 + bone * (0.30 + 0.28 * (0.5 + 0.5 * cv) + 0.16 * fiber * (0.5 + 0.5 * n2) + 0.10 * n2 + 0.05 * g))
        shade = shade * (1.0 - 0.74 * crack * bone) * (1.0 - 0.80 * pm * bone) * (1.0 - 0.55 * fracture * bone)
        # uzun kemiğin bel kemiği: ortada ince boğum, uçlarda topuz
        waist = 1.0 - 0.30 * np.exp(-(SL / 0.20) ** 2)
        shade = shade * (0.40 + 0.60 * waist) + 0.10 * np.exp(-((np.abs(TL) - wsh * 0.80) / 0.05) ** 2) * bone * waist
        hot = np.maximum(crack * 0.56 * bone, fracture * 0.62 * bone)
        hot = np.maximum(hot, np.exp(-((np.abs(TL) - wsh * 0.80) / 0.045) ** 2) * bone * waist * 0.36)
        hot = np.maximum(hot, np.exp(-(TL / 0.030) ** 2) * smoothstep(-0.55, 0.75, SL) * 0.60)
        hot = hot * (1.0 - pm)
    elif kind == "vortex":
        ang = TH + 2.3 * R
        wx = R * np.cos(ang) + 0.14 * sample(n1, X, Y)
        wy = R * np.sin(ang) + 0.14 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(1914, 5, 4, wx, wy, 0.95)
        crack = edge_of(F1, F2, 0.050)
        plate = smoothstep(0.0, 0.28, F2 - F1)
        pm, prim = pores(1915, 70, 0.020, 0.048)
        # omur halkası: 9 dilim, aralarında koyu boşluk
        seg = 0.5 + 0.5 * np.cos(9.0 * (TH + 1.6 * R))
        ringm = smoothstep(0.30, 0.42, R) * (1.0 - smoothstep(0.86, 0.96, R))
        gap = smoothstep(0.18, 0.34, seg)
        shade = (0.10 + 0.54 * ringm * gap * (0.45 + 0.55 * plate * (0.5 + 0.5 * cv)) + 0.10 * n2 + 0.05 * g)
        shade = shade * (1.0 - 0.70 * crack * ringm) * (1.0 - 0.85 * pm * ringm)
        hot = np.maximum(crack * 0.54 * ringm, np.exp(-(R / 0.10) ** 2) * 0.60)
        hot = np.maximum(hot, ring(R, 0.30, 0.018) * 0.42)
        hot = hot * (1.0 - pm * ringm)
    else:  # chain — omur dizisi: 4 kemik topuzu
        hot = np.zeros_like(X)
        shade = np.full(X.shape, 0.12)
        pm, prim = pores(1916, 60, 0.016, 0.040)
        F1, F2, cv, _ = voronoi(1917, 4, 6, X + 0.1 * n1, Y * 1.2 + 0.1 * n1, 0.95)
        crack = edge_of(F1, F2, 0.045)
        for k, yc in enumerate((-0.66, -0.22, 0.22, 0.66)):
            d = np.hypot(X / 0.20, (Y - yc) / 0.135)
            body = smoothstep(1.05, 0.82, d)
            shade = np.maximum(shade, body * (0.42 + 0.26 * (0.5 + 0.5 * cv) + 0.10 * n2 + 0.05 * g))
            hot = np.maximum(hot, body * (0.30 + 0.34 * np.exp(-((d - 0.62) / 0.28) ** 2)))
            hot = np.maximum(hot, np.exp(-(((X + 0.05) ** 2 + (Y - yc + 0.02) ** 2) / 0.032 ** 2)) * 0.85)
        # arada ince kıkırdak tel
        for yc in (-0.44, 0.0, 0.44):
            hot = np.maximum(hot, np.exp(-(X / 0.030) ** 2) * np.exp(-((Y - yc) / 0.10) ** 2) * 0.62)
        shade = shade * (1.0 - 0.65 * crack) * (1.0 - 0.85 * pm) * (1.0 - 0.28 * smoothstep(0.78, 1.15, R))
        hot = hot * (1.0 - pm)
    return hot, shade


# ════════════════════════════════════════════════════════════════════════════════
# 10) BOŞLUK — içe çöken karanlık + mor kenar halesi
# ════════════════════════════════════════════════════════════════════════════════
def es_void(kind):
    n1 = fbm(2001, 22, 3)
    n2 = fbm(2002, 7, 3)
    g = pnoise(2003, 1.1)
    rng = np.random.default_rng(2020)
    if kind == "orb":
        rc = 0.30
        hole = smoothstep(rc, rc + 0.035, R)
        ring1 = np.exp(-((R - rc - 0.04) / 0.026) ** 2)
        halo = np.exp(-((R - rc - 0.04) / 0.17) ** 2) * 0.50 * hole
        wisp = np.zeros_like(X)
        for i in range(14):
            a = i * TAU / 14 + 0.2
            wisp = np.maximum(wisp, tongue(X, Y, 0.95 * math.cos(a), 0.95 * math.sin(a), a + math.pi,
                                           0.52 + 0.12 * rng.random(), 0.050, 0.03, 16.0, i * 1.3))
        outer = dring(R, 0.86, 0.014, 20, 0.5) * 0.55
        hot = np.maximum.reduce([ring1, halo, wisp * 0.75 * hole, outer * hole]) * hole
        shade = (0.16 + 0.22 * (0.5 + 0.5 * np.cos(TH * 3.0 + 6.0 * R)) * smoothstep(0.15, 0.6, R)
                 + 0.12 * n1 + 0.05 * g) * hole
    elif kind == "spear":
        # kara kılıç: eğik bıçak + mor kenar halesi
        wbl = 0.24 * np.clip(1.0 - np.abs(SL) ** 1.7, 0.0, 1.0) + 0.015
        inside = smoothstep(wbl + 0.012, wbl - 0.012, np.abs(T)) * (np.abs(SL) < 0.98)
        hole = 1.0 - inside
        rim = np.exp(-((np.abs(T) - wbl) / 0.024) ** 2) * (np.abs(SL) < 0.99)
        halo = np.exp(-((np.abs(T) - wbl) / 0.14) ** 2) * 0.42 * hole
        wisp = np.zeros_like(X)
        for i in range(8):
            a = i * TAU / 8 + 0.3
            wisp = np.maximum(wisp, tongue(X, Y, 0.55 * math.cos(a), 0.55 * math.sin(a), a, 0.42, 0.045, 0.03, 15.0, i))
        hot = np.maximum.reduce([rim, halo, wisp * 0.65 * hole]) * hole
        hot = np.maximum(hot, np.exp(-((SL - 0.0) / 0.5) ** 2) * 0.0)
        shade = (0.15 + 0.20 * (0.5 + 0.5 * np.cos(TL * 14.0 + 1.0)) + 0.12 * n1 + 0.05 * g) * hole
    elif kind == "vortex":
        rc = 0.26
        hole = smoothstep(rc, rc + 0.05, R)
        ring1 = np.exp(-((R - rc - 0.04) / 0.026) ** 2)
        arms = np.zeros_like(X)
        for i in range(3):
            d = angdiff(TH - i * TAU / 3 - 3.1 * R)
            arms = np.maximum(arms, np.exp(-((d * R) / (0.085 * R + 0.02)) ** 2)
                              * smoothstep(0.0, 0.16, R - rc) * (1 - smoothstep(0.72, 0.96, R)))
        halo = np.exp(-((R - rc - 0.04) / 0.17) ** 2) * 0.45 * hole
        outer = dring(R, 0.88, 0.014, 22, 0.4) * 0.55
        hot = np.maximum.reduce([ring1, arms * 0.95, halo, outer * hole]) * hole
        shade = (0.16 + 0.22 * (0.5 + 0.5 * np.cos(3.0 * TH - 9.3 * R)) * smoothstep(0.10, 0.5, R)
                 + 0.12 * n1 + 0.05 * g) * hole
    else:  # chain — kara küreler, mor halka ve bağ yayları
        hot = np.zeros_like(X)
        hole = np.ones_like(X)
        for k, yc in enumerate((-0.66, -0.22, 0.22, 0.66)):
            rr = np.hypot(X, Y - yc)
            h = smoothstep(0.115, 0.155, rr)
            ring1 = np.exp(-((rr - 0.150) / 0.024) ** 2)
            halo = np.exp(-((rr - 0.150) / 0.10) ** 2) * 0.40
            hot = np.maximum(hot, np.maximum(ring1, halo) * (1.0 if k == 0 else 1.0))
            hole = hole * np.maximum(h, 0.0) if False else np.minimum(hole, h)
        for yc in (-0.44, 0.0, 0.44):
            arc = np.exp(-((np.hypot(X / 0.055, (Y - yc) / 0.13) - 1.0) / 0.12) ** 2) * 0.75
            hot = np.maximum(hot, arc)
        hot = hot * hole
        shade = (0.15 + 0.20 * (0.5 + 0.5 * np.cos(Y * 20.0)) + 0.12 * n1 + 0.05 * g) * hole
    return hot, shade


# ════════════════════════════════════════════════════════════════════════════════
# 11) BUZ — keskin kristal fasetler, çatlaklar, altıgen buz
# ════════════════════════════════════════════════════════════════════════════════
def es_frost(kind):
    n1 = fbm(2101, 22, 3)
    n2 = fbm(2102, 7, 3)
    g = pnoise(2103, 1.0)
    rng = np.random.default_rng(2120)
    if kind == "orb":
        wx = X + 0.10 * sample(n1, X, Y)
        wy = Y + 0.10 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(2110, 5, 5, wx, wy, 0.98)
        edge = F2 - F1
        facet = smoothstep(0.0, 0.22, edge)
        edge_line = edge_of(F1, F2, 0.045)
        cracks = np.zeros_like(X)
        for i in range(6):
            a = i * TAU / 6 + 0.3 + (rng.random() - 0.5) * 0.2
            cracks += 0.0
            pts = [(0.0, 0.0)]
            for j in range(1, 5):
                rr = 0.95 * j / 4.0
                aa = a + (rng.random() - 0.5) * 0.30
                pts.append((rr * math.cos(aa), rr * math.sin(aa)))
            d = poly_d(pts)
            cracks = np.maximum(cracks, np.exp(-(d / 0.016) ** 2) * (0.95 - 0.12 * np.minimum(R, 1.0)))
        hot = np.maximum.reduce([np.exp(-(R / 0.10) ** 2) + 0.30 * np.exp(-(R / 0.24) ** 2),
                                 edge_line * (0.45 + 0.40 * cv) * facet, cracks * 0.92,
                                 dring(R, 0.90, 0.012, 6, 0.5) * 0.45])
        hot *= 1.0 - 0.40 * smoothstep(0.88, 1.15, R)
        shade = (0.14 + 0.50 * facet * (0.35 + 0.65 * cv) + 0.10 * n2 + 0.04 * g)
        shade *= (1.0 - 0.35 * edge_line) * (1.0 - 0.30 * smoothstep(0.84, 1.15, R))
    elif kind == "spear":
        wx = TL * 2.1 + 0.08 * sample(n1, X, Y)
        wy = SL * 0.55 + 0.08 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(2111, 5, 4, wx, wy, 0.98)
        edge = F2 - F1
        facet = smoothstep(0.0, 0.22, edge)
        edge_line = edge_of(F1, F2, 0.040)
        env = smoothstep(-1.10, -0.50, SL) * (0.45 + 0.55 * smoothstep(-0.8, 0.8, SL))
        ridge = np.exp(-(TL / 0.032) ** 2) * env
        cracks = np.zeros_like(X)
        for i, off in enumerate((-0.22, 0.18)):
            pts = [((s + off) * 0.7071, (off - s) * 0.7071) for s in (-0.7, -0.3, 0.1, 0.5, 0.85)]
            cracks = np.maximum(cracks, np.exp(-(poly_d(pts) / 0.014) ** 2) * env)
        hot = np.maximum.reduce([edge_line * (0.45 + 0.40 * cv) * facet * env, ridge * 0.95, cracks * 0.85,
                                 knot(0.55, -0.55, 6, 0.22, 0.032, 0.3) * 0.9])
        shade = (0.10 + 0.48 * facet * (0.35 + 0.65 * cv) * env + 0.08 * n2 + 0.04 * g)
        shade *= (1.0 - 0.35 * edge_line) + 0.0
    elif kind == "vortex":
        ang = TH + 2.4 * R
        wx = R * np.cos(ang) + 0.10 * sample(n1, X, Y)
        wy = R * np.sin(ang) + 0.10 * sample(n1, Y, X)
        F1, F2, cv, _ = voronoi(2112, 5, 5, wx, wy, 0.98)
        edge = F2 - F1
        facet = smoothstep(0.0, 0.22, edge)
        edge_line = edge_of(F1, F2, 0.045)
        arms = np.zeros_like(X)
        for i in range(6):
            d = angdiff(TH - i * TAU / 6 - 3.0 * R)
            arms = np.maximum(arms, np.exp(-((d * R) / (0.05 * R + 0.012)) ** 2)
                              * smoothstep(0.04, 0.20, R) * (1 - smoothstep(0.72, 0.96, R)))
        hot = np.maximum.reduce([np.exp(-(R / 0.10) ** 2) + 0.30 * np.exp(-(R / 0.24) ** 2),
                                 edge_line * (0.45 + 0.40 * cv) * facet, arms * 0.85,
                                 dring(R, 0.90, 0.012, 6, 0.5) * 0.45])
        hot *= 1.0 - 0.40 * smoothstep(0.88, 1.15, R)
        shade = (0.14 + 0.50 * facet * (0.35 + 0.65 * cv) + 0.10 * n2 + 0.04 * g)
        shade *= (1.0 - 0.35 * edge_line) * (1.0 - 0.30 * smoothstep(0.84, 1.15, R))
    else:  # chain — kristal boncuklar (altıgen fasetli)
        hot = np.zeros_like(X)
        shade = np.full(X.shape, 0.12)
        F1, F2, cv, _ = voronoi(2113, 4, 5, X + 0.08 * n1, Y * 1.15 + 0.08 * n1, 0.98)
        edge = F2 - F1
        facet = smoothstep(0.0, 0.22, edge)
        edge_line = edge_of(F1, F2, 0.045)
        for k, yc in enumerate((-0.66, -0.22, 0.22, 0.66)):
            rr = np.hypot(X, Y - yc)
            body = smoothstep(0.185, 0.155, rr)
            hexr = rr * np.maximum(np.abs(np.cos((np.arctan2(Y - yc, X) % (math.pi / 3)) - math.pi / 6)), 0.5) * 2.0
            hexline = np.exp(-((hexr - 0.155) / 0.016) ** 2)
            shade = np.maximum(shade, body * (0.30 + 0.46 * facet * (0.4 + 0.6 * cv) + 0.10 * n2 + 0.04 * g))
            hot = np.maximum(hot, body * (0.30 + 0.55 * facet * edge_line) + hexline * 0.80 + np.exp(-(rr / 0.07) ** 2) * 0.95)
        for yc in (-0.44, 0.0, 0.44):
            hot = np.maximum(hot, np.exp(-(X / 0.035) ** 2) * np.exp(-((Y - yc) / 0.11) ** 2) * 0.70)
        hot *= 1.0 - 0.40 * smoothstep(0.85, 1.15, R)
        shade *= (1.0 - 0.35 * edge_line) * (1.0 - 0.30 * smoothstep(0.80, 1.15, R))
    return hot, shade


# ════════════════════════════════════════════════════════════════════════════════
# 12) ZAMAN — dişliler, ibreler, rün halkaları (soluk leylak)
# ════════════════════════════════════════════════════════════════════════════════
def ticks(r0, r1, n, phase=0.0, soft=0.99):
    m = smoothstep(soft, 0.9995, 0.5 + 0.5 * np.cos(n * (TH - phase)))
    m = m * smoothstep(r0 - 0.012, r0 + 0.012, R) * (1.0 - smoothstep(r1 - 0.012, r1 + 0.012, R))
    return m


def hand(ang, L, w, tail=0.10):
    """İbre: merkezden ang yönüne uca doğru sivrilen çubuk + karşı ağırlık."""
    m = ray(R, TH, ang, L, w, 0.0, taper=0.55, base=0.55)
    m = np.maximum(m, ray(R, TH, ang + math.pi, tail, w * 0.8, 0.0, taper=0.4, base=0.9) * 0.8)
    return m


def es_time(kind):
    n1 = fbm(2201, 22, 3)
    n2 = fbm(2202, 7, 3)
    g = pnoise(2203, 1.1)
    rng = np.random.default_rng(2220)
    if kind == "orb":
        Rg = gear(TH, 0.64, 0.055, 12, 0.2)
        gear_ring = np.exp(-((R - Rg) / 0.030) ** 2) * 0.95
        inner = np.exp(-((R - 0.44) / 0.016) ** 2) * 0.80
        tk = ticks(0.50, 0.58, 12, 0.0, 0.985) * 0.85 + ticks(0.84, 0.90, 48, 0.0, 0.995) * 0.50
        hands = np.maximum(hand(0.70, 0.60, 0.030), hand(2.25, 0.42, 0.036) * 0.95)
        hub = np.exp(-(R / 0.09) ** 2) + np.exp(-((R - gear(TH, 0.12, 0.025, 8, 0.0)) / 0.020) ** 2) * 0.8
        runes = np.zeros_like(X)
        for i in range(24):
            a = i * TAU / 24 + (rng.random() - 0.5) * 0.10
            rr0 = 0.90 + 0.02 * rng.random()
            runes = np.maximum(runes, ray(R, TH, a, 0.07 + 0.04 * rng.random(), 0.026, rr0, taper=0.25, base=0.8))
        hot = np.maximum.reduce([gear_ring, inner, tk, hands, hub, runes * 0.72,
                                 dring(R, 0.30, 0.012, 12, 0.5) * 0.5])
        shade = (0.20 + 0.20 * (0.5 + 0.5 * np.cos(TH * 24.0)) * smoothstep(0.20, 0.5, R)
                 + 0.10 * n1 + 0.04 * g) * (1.0 - 0.30 * smoothstep(0.86, 1.15, R))
    elif kind == "spear":
        # uzun ibre: eğik akrep + cetvel çentikleri + dişli baş
        env = smoothstep(-1.05, -0.55, SL) * (0.45 + 0.55 * smoothstep(-0.7, 0.85, SL))
        pointer = np.exp(-(TL / 0.045) ** 2) * env
        bar = np.zeros_like(X)
        for i, c in enumerate(np.arange(-0.75, 0.86, 0.16)):
            hl = 0.24 if i % 4 == 0 else (0.16 if i % 2 == 0 else 0.10)
            bar = np.maximum(bar, np.exp(-((SL - c) / 0.012) ** 2) * (np.abs(TL) < hl) * 0.85)
        Rg = gear(TH, 0.50, 0.07, 10, 0.3)
        hub = np.exp(-((np.hypot(X + 0.62, Y - 0.62) - Rg) / 0.035) ** 2)
        hot = np.maximum.reduce([pointer * 0.95, bar, hub * 0.85,
                                 knot(0.55, -0.55, 6, 0.22, 0.032, 0.3) * 0.9,
                                 np.exp(-((np.hypot(X + 0.62, Y - 0.62)) / 0.10) ** 2) * 0.85])
        shade = (0.18 + 0.18 * (0.5 + 0.5 * np.cos(TL * 26.0)) * env + 0.10 * n1 + 0.04 * g)
        shade *= 1.0 - 0.35 * smoothstep(0.82, 1.25, np.abs(TL)) * 0.5
    elif kind == "vortex":
        Rg1 = gear(TH, 0.70, 0.060, 16, 0.2)
        Rg2 = gear(TH, 0.36, 0.045, 9, 0.0)
        g1 = np.exp(-((R - Rg1) / 0.030) ** 2) * 0.95
        g2 = np.exp(-((R - Rg2) / 0.026) ** 2) * 0.85
        tk = ticks(0.80, 0.86, 40, 0.0, 0.995) * 0.45 + ticks(0.24, 0.29, 9, 0.0, 0.99) * 0.6
        arms = np.zeros_like(X)
        for i in range(3):
            d = angdiff(TH - i * TAU / 3 - 2.6 * R)
            arms = np.maximum(arms, np.exp(-((d * R) / (0.030 * R + 0.012)) ** 2)
                              * smoothstep(0.02, 0.14, R) * (1 - smoothstep(0.78, 0.95, R)))
        hub = np.exp(-(R / 0.075) ** 2)
        hot = np.maximum.reduce([g1, g2, tk, arms * 0.85, hub,
                                 dring(R, 0.90, 0.012, 20, 0.4) * 0.45])
        shade = (0.20 + 0.20 * (0.5 + 0.5 * np.cos(3.0 * TH - 7.8 * R)) * smoothstep(0.10, 0.45, R)
                 + 0.10 * n1 + 0.04 * g) * (1.0 - 0.30 * smoothstep(0.86, 1.15, R))
    else:  # chain — dikey dişli dizisi
        hot = np.zeros_like(X)
        for k, yc in enumerate((-0.66, -0.22, 0.22, 0.66)):
            dx, dy = X, Y - yc
            rr = np.hypot(dx, dy)
            aa = np.arctan2(dy, dx)
            Rg = gear(aa, 0.135, 0.032, 10 if k % 2 == 0 else 8, 0.2 * k)
            hot = np.maximum(hot, np.exp(-((rr - Rg) / 0.018) ** 2) * 0.92)
            hot = np.maximum(hot, np.exp(-((rr - 0.060) / 0.014) ** 2) * 0.80)
            for j in range(4):
                hot = np.maximum(hot, ray(rr, aa, j * TAU / 4 + 0.5 * k, 0.085, 0.018, 0.0, taper=0.3, base=0.6) * 0.75)
            hot = np.maximum(hot, np.exp(-(rr / 0.035) ** 2))
        for yc in (-0.44, 0.0, 0.44):
            hot = np.maximum(hot, np.exp(-(X / 0.035) ** 2) * np.exp(-((Y - yc) / 0.12) ** 2) * 0.75)
        hot *= 1.0 - 0.35 * smoothstep(0.86, 1.15, R)
        shade = (0.20 + 0.18 * (0.5 + 0.5 * np.cos(Y * 24.0)) * smoothstep(0.12, 0.5, np.abs(X)) + 0.10 * n1 + 0.04 * g)
        shade *= 1.0 - 0.30 * smoothstep(0.82, 1.15, R)
    return hot, shade


BUILDERS = {
    "light": es_light, "fire": es_fire, "stone": es_stone, "lightning": es_lightning,
    "wind": es_wind, "water": es_water, "blood": es_blood, "acid": es_acid,
    "bone": es_bone, "void": es_void, "frost": es_frost, "time": es_time,
}
# docs/vfx/spell-vfx-package.md §1: nokta ışık/ışıma rengi ve gövde ışıma çarpanı (önizleme simülasyonu için)
EMISSIVE = {"light": ("#ffc84a", 2.2), "fire": ("#ff4500", 3.0), "stone": ("#9c6734", 1.6),
            "lightning": ("#2fb3ff", 3.2), "wind": ("#4fd18e", 1.9), "water": ("#1669d9", 2.2),
            "blood": ("#9e0c1d", 2.2), "acid": ("#5cbf08", 2.4), "bone": ("#968c76", 1.6),
            "void": ("#6f22d9", 3.0), "frost": ("#0eb8d4", 2.6), "time": ("#a25ad9", 2.0)}


def make(es, kind):
    hot, shade = BUILDERS[es](kind)
    hot = np.clip(hot, 0.0, 1.0)
    shade = np.clip(shade, 0.0, 1.0)
    rgb = compose(hot, shade, mkpal(es)) / 255.0
    # ince film greni: bantlaşmayı önler, kumaş/malzeme hissi verir
    gr = pnoise(9000 + ESSENCES.index(es) * 8 + KINDS.index(kind), 0.9)
    rgb = np.clip(rgb * (1.0 + 0.030 * gr[..., None]), 0.0, 1.0)
    return (rgb * 255.0 + 0.5).astype(np.uint8)


def metrics(arr):
    a = arr.astype(np.float32)
    mx = a.max(axis=2)
    lum = 0.2126 * a[..., 0] + 0.7152 * a[..., 1] + 0.0722 * a[..., 2]
    return (float(np.median(mx)), float(np.percentile(mx, 95)), float((mx > 220).mean() * 100.0),
            float(np.median(lum)), float(a.mean(axis=2).std()))


def load_font(size=14):
    for p in ("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
              "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
              "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf"):
        if os.path.exists(p):
            from PIL import ImageFont
            return ImageFont.truetype(p, size)
    from PIL import ImageFont
    return ImageFont.load_default()


def emissive_preview(arr, es):
    """Karanlık sahnede gövde: emission = doku × emissive renk × çarpan (kaba ton eşleme)."""
    c, mul = EMISSIVE[es]
    col = hex2rgb(c)
    e = (arr.astype(np.float32) / 255.0) * col[None, None, :] * mul
    return (255.0 * (1.0 - np.exp(-1.25 * e))).astype(np.uint8)


def main():
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(PREV, exist_ok=True)
    data = {}
    rows = []
    for es in ESSENCES:
        for kind in KINDS:
            arr = make(es, kind)
            data[(es, kind)] = arr
            Image.fromarray(arr, "RGB").save(os.path.join(OUT, "spell_%s_%s.png" % (es, kind)), optimize=True)
            rows.append((es, kind) + metrics(arr))

    # ── kontak sayfası: 12 sütun (öz) × 4 satır (form), 128 px hücre ─────────────
    cell, pad, head, lab = 128, 4, 26, 18
    W = pad + len(ESSENCES) * (cell + pad)
    H = head + pad + len(KINDS) * (cell + lab + pad)
    sheet = Image.new("RGB", (W, H), (10, 9, 12))
    dr = ImageDraw.Draw(sheet)
    f_head = load_font(15)
    f_small = load_font(12)
    for j, es in enumerate(ESSENCES):
        dr.text((pad + j * (cell + pad) + 4, 5), TR_NAME[es], fill=(236, 226, 210), font=f_head)
    for i, kind in enumerate(KINDS):
        y = head + pad + i * (cell + lab + pad)
        for j, es in enumerate(ESSENCES):
            x = pad + j * (cell + pad)
            im = Image.fromarray(data[(es, kind)], "RGB").resize((cell, cell), Image.LANCZOS)
            sheet.paste(im, (x, y))
            dr.text((x + 4, y + cell + 2), "%s · %s" % (es, kind), fill=(170, 160, 148), font=f_small)
    sheet.save(os.path.join(PREV, "spell_bodies_contact.png"), optimize=True)

    # ── 64 px oyun ölçeği şeridi (mermi ekranda ~40–64 px) ──────────────────────
    c2, h2 = 64, 20
    W2 = pad + len(ESSENCES) * (c2 + pad)
    H2 = h2 + pad + len(KINDS) * (c2 + pad)
    s64 = Image.new("RGB", (W2, H2), (10, 9, 12))
    for j, es in enumerate(ESSENCES):
        for i, kind in enumerate(KINDS):
            im = Image.fromarray(data[(es, kind)], "RGB").resize((c2, c2), Image.LANCZOS)
            s64.paste(im, (pad + j * (c2 + pad), h2 + pad + i * (c2 + pad)))
    s64.save(os.path.join(PREV, "spell_bodies_scale64.png"), optimize=True)

    # ── karanlık sahne ışıma önizlemesi (64 px, emission simülasyonu) ───────────
    s64e = Image.new("RGB", (W2, H2), (6, 6, 8))
    for j, es in enumerate(ESSENCES):
        for i, kind in enumerate(KINDS):
            im = Image.fromarray(emissive_preview(data[(es, kind)], es), "RGB").resize((c2, c2), Image.LANCZOS)
            s64e.paste(im, (pad + j * (c2 + pad), h2 + pad + i * (c2 + pad)))
    s64e.save(os.path.join(PREV, "spell_bodies_emissive_preview.png"), optimize=True)

    # ── ölçüm tablosu ────────────────────────────────────────────────────────────
    lines = ["öz.form           medyan   p95   >220%   medLum  std"]
    for r in rows:
        lines.append("%-14s %7.1f %5.1f %6.2f %7.1f %6.1f" % (r[0] + "." + r[1], r[2], r[3], r[4], r[5], r[6]))
    with open(os.path.join(PREV, "spell_bodies_metrics.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    print("\n".join(lines))
    print("48 doku yazıldı:", OUT)


if __name__ == "__main__":
    main()
