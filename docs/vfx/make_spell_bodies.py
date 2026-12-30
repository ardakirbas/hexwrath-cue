#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Dalga 21: büyü gövde dokuları — 12 öz × 4 mermi formu = 48 doku.

Her öz kendi motifiyle (alev damarı, buz yüzeyi, dişli halka...), her form kendi
düzen işlemesiyle (küre = merkezden yayılan, mızrak = boyuna akış, burgaç = spiral,
zincir = halka bantları) çizilir. Çıktı: unity/Assets/Resources/Art/Vfx/spell_<oz>_<form>.png
(256², RGB — gövde materyalinde hem _BaseMap hem _EmissionMap olarak kullanılır).
Kontak sayfası: docs/vfx/out/spell_bodies_contact.png

Çalıştır: python3 docs/vfx/make_spell_bodies.py
"""
import os
import numpy as np
from PIL import Image, ImageDraw

SIZE = 256
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "unity", "Assets", "Resources", "Art", "Vfx")
PREV = os.path.join(ROOT, "docs", "vfx", "out")

ESSENCES = ["light", "fire", "stone", "lightning", "wind", "water",
            "blood", "acid", "bone", "void", "frost", "time"]
KINDS = ["orb", "spear", "vortex", "chain"]

# (koyu, orta, parlak) — öz başına üç ton
PALETTE = {
    "light":     ((0.10, 0.06, 0.02), (0.86, 0.56, 0.18), (1.00, 0.96, 0.80)),
    "fire":      ((0.10, 0.02, 0.01), (0.74, 0.17, 0.04), (1.00, 0.80, 0.44)),
    "stone":     ((0.06, 0.05, 0.04), (0.38, 0.30, 0.22), (0.76, 0.66, 0.52)),
    "lightning": ((0.02, 0.05, 0.12), (0.22, 0.46, 0.86), (0.86, 0.96, 1.00)),
    "wind":      ((0.03, 0.09, 0.07), (0.24, 0.58, 0.44), (0.86, 1.00, 0.94)),
    "water":     ((0.02, 0.06, 0.14), (0.10, 0.42, 0.74), (0.74, 0.92, 1.00)),
    "blood":     ((0.10, 0.01, 0.02), (0.62, 0.07, 0.09), (1.00, 0.64, 0.56)),
    "acid":      ((0.04, 0.08, 0.01), (0.36, 0.64, 0.10), (0.86, 1.00, 0.56)),
    "bone":      ((0.10, 0.09, 0.07), (0.58, 0.52, 0.40), (0.98, 0.95, 0.84)),
    "void":      ((0.03, 0.01, 0.06), (0.30, 0.11, 0.52), (0.76, 0.56, 1.00)),
    "frost":     ((0.03, 0.08, 0.12), (0.32, 0.64, 0.80), (0.90, 0.98, 1.00)),
    "time":      ((0.06, 0.02, 0.09), (0.44, 0.21, 0.60), (0.90, 0.74, 1.00)),
}


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a + 1e-9), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def gnoise(seed, sigma):
    """Periyodik gauss gürültüsü (FFT ile), 0..1 aralığına normalize."""
    rng = np.random.default_rng(seed)
    n = rng.standard_normal((SIZE, SIZE))
    fy = np.fft.fftfreq(SIZE)[:, None]
    fx = np.fft.fftfreq(SIZE)[None, :]
    k = np.exp(-2.0 * (np.pi ** 2) * (sigma ** 2) * (fx ** 2 + fy ** 2))
    out = np.real(np.fft.ifft2(np.fft.fft2(n) * k))
    out -= out.mean()
    out /= (out.std() + 1e-9)
    return np.clip(0.5 + out * 0.24, 0.0, 1.0)


def fbm(seed, sigma=26.0, octaves=4):
    out = np.zeros((SIZE, SIZE))
    amp, tot = 1.0, 0.0
    for o in range(octaves):
        out += amp * gnoise(seed + o * 37, sigma / (2 ** o))
        tot += amp
        amp *= 0.55
    out /= tot
    return np.clip((out - out.min()) / (out.max() - out.min() + 1e-9), 0.0, 1.0)


def ridge(n):
    return 1.0 - np.abs(2.0 * n - 1.0)


# ── form düzenleri ──────────────────────────────────────────────────────────────
def warp(kind, X, Y):
    """Form başına koordinat bükmesi: küre düzlemsel, mızrak boyuna, burgaç spiral, zincir düzlemsel."""
    if kind == "spear":
        return X * 2.6, Y * 0.85
    if kind == "vortex":
        r = np.hypot(X, Y)
        a = np.arctan2(Y, X) + 2.7 * r
        return r * np.cos(a), r * np.sin(a)
    return X, Y


def form_post(kind, val, X, Y, r):
    """Form başına son rötuş: küre/burgaç kenar vurgusu, zincir halka bantları, mızrak orta şerit."""
    if kind == "orb":
        rings = 0.5 + 0.5 * np.cos(r * 11.0)
        val = val * (0.74 + 0.26 * rings) + 0.32 * smoothstep(0.55, 1.0, r)
    elif kind == "vortex":
        a = np.arctan2(Y, X)
        arms = 0.5 + 0.5 * np.cos(3.0 * (a - 2.4 * r))
        val = val * (0.52 + 0.48 * arms) + 0.24 * smoothstep(0.50, 1.0, r)
    elif kind == "chain":
        bands = 0.5 + 0.5 * np.cos(Y * 9.2)
        val = val * (0.42 + 0.58 * bands) + 0.12 * smoothstep(0.6, 1.0, r)
    else:  # spear
        val = val * (0.60 + 0.40 * (0.5 + 0.5 * np.cos(X * 3.2)))
    return val


# ── öz motifleri ────────────────────────────────────────────────────────────────
def motif(es, x, y, r, a, n1, n2, n3, seed):
    if es == "light":
        rays = 0.5 + 0.5 * np.cos(a * 8.0 + 2.2 * n1)
        rings = 0.5 + 0.5 * np.cos(r * 15.0 - 0.8 + 2.0 * n2)
        return np.clip(0.52 * rays * rings + 0.42 * n2 + 0.16 * n3, 0, 1)
    if es == "fire":
        vein = ridge(fbm(seed, 18.0, 4)) ** 3.2
        return np.clip(0.80 * vein + 0.42 * n2 - 0.16 * r + 0.10 * n3, 0, 1)
    if es == "stone":
        blocks = np.sin(x * 4.6 + 3.0 * n1) * np.sin(y * 4.6 + 3.0 * n1)
        crack = 1.0 - smoothstep(0.0, 0.30, np.abs(blocks))
        return np.clip(0.30 + 0.26 * n2 + 0.55 * crack + 0.12 * n3, 0, 1)
    if es == "lightning":
        f = ridge(fbm(seed, 9.0, 4))
        return np.clip((f ** 5.0) * 1.75 + 0.18 * n2 + 0.10 * n3, 0, 1)
    if es == "wind":
        s = 0.5 + 0.5 * np.sin(x * 3.4 + y * 1.1 + 5.0 * n1)
        return np.clip((s ** 1.6) * 0.74 + 0.30 * n2 + 0.08 * n3, 0, 1)
    if es == "water":
        c = np.abs(np.sin(x * 4.0 + 5.0 * n1) * np.sin(y * 4.0 + 5.0 * n2))
        return np.clip((c ** 0.7) * 0.86 + 0.18 * n1 + 0.10 * n3, 0, 1)
    if es == "blood":
        vein = ridge(fbm(seed, 13.0, 4)) ** 2.4
        drops = smoothstep(0.66, 0.92, fbm(seed + 5, 30.0, 3))
        return np.clip(0.78 * vein + 0.52 * drops + 0.10 * n2, 0, 1)
    if es == "acid":
        blob = fbm(seed, 17.0, 3)
        rings = smoothstep(0.60, 0.66, blob) - smoothstep(0.70, 0.78, blob)
        return np.clip(0.58 * rings + 0.42 * blob + 0.18 * n2, 0, 1)
    if es == "bone":
        crack = 1.0 - smoothstep(0.0, 0.14, np.abs(np.sin(x * 3.1 + 4.0 * n1) * np.sin(y * 3.1 + 4.0 * n2)))
        return np.clip(0.46 * n1 + 0.30 * n2 + 0.34 * crack + 0.10 * n3, 0, 1)
    if es == "void":
        rim = smoothstep(0.50, 1.02, r)
        wisp = ridge(fbm(seed, 12.0, 3)) ** 3.0
        return np.clip(0.12 + 0.58 * rim + 0.34 * wisp + 0.08 * n2, 0, 1)
    if es == "frost":
        d = np.abs(np.sin(x * 4.2 + 2.2 * n1)) + np.abs(np.sin(y * 4.2 + 2.2 * n2))
        facet = 1.0 - np.clip(d * 0.85, 0, 1)
        return np.clip(facet * 0.86 + 0.22 * smoothstep(0.5, 1.0, r) + 0.10 * n3, 0, 1)
    # time
    rings = 0.5 + 0.5 * np.cos(r * 23.0 + 1.4 * n1)
    ticks = 0.5 + 0.5 * np.cos(a * 12.0)
    return np.clip(0.52 * rings * ticks + 0.40 * n2 + 0.12 * n3, 0, 1)


def make(es, kind):
    u = np.linspace(-1.0, 1.0, SIZE)
    X, Y = np.meshgrid(u, u)
    r = np.hypot(X, Y)
    a = np.arctan2(Y, X)
    x, y = warp(kind, X, Y)
    seed = ESSENCES.index(es) * 101 + 7
    n1 = fbm(seed, 22.0, 3)
    n2 = fbm(seed + 13, 8.0, 3)
    n3 = gnoise(seed + 29, 2.2)
    val = motif(es, x, y, r, a, n1, n2, n3, seed)
    val = form_post(kind, val, X, Y, r)
    t = np.clip(val, 0.0, 1.0)
    dark, mid, bright = PALETTE[es]
    rgb = np.zeros((SIZE, SIZE, 3))
    for c in range(3):
        rgb[..., c] = np.interp(t, [0.0, 0.52, 1.0], [dark[c], mid[c], bright[c]])
    return (np.clip(rgb, 0.0, 1.0) * 255.0 + 0.5).astype(np.uint8)


def main():
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(PREV, exist_ok=True)
    cell, pad = 128, 4
    sheet = Image.new("RGB", (len(KINDS) * (cell + pad) + pad, len(ESSENCES) * (cell + pad) + pad), (10, 9, 12))
    for i, es in enumerate(ESSENCES):
        for j, kind in enumerate(KINDS):
            arr = make(es, kind)
            img = Image.fromarray(arr, "RGB")
            img.save(os.path.join(OUT, "spell_%s_%s.png" % (es, kind)))
            sheet.paste(img.resize((cell, cell), Image.LANCZOS), (pad + j * (cell + pad), pad + i * (cell + pad)))
    sheet.save(os.path.join(PREV, "spell_bodies_contact.png"))
    print("48 doku yazıldı:", OUT)


if __name__ == "__main__":
    main()
