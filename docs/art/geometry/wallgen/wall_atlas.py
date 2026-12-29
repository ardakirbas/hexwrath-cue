#!/usr/bin/env python3
"""Duvar 2.0 atlasi (wall_atlas_v2.png, 1024^2, 8x8 hucre) + tileable tas normal haritasi (wall_normal_v2.png).
Hucreler: tas tonlari (satir 0-1), harc/nis/cam/yosun (2), bronz/ahsap/demir/kemik (3), buz/kor/kemik/kirmizi/koyu (4).
Hucre ici: hafif dikey gradyan + leke + grain (+ taslarda ince catlak, metal/ahsapta cizgi).
Normal haritasi OpenGL (yesil yukari), yukseklik alanindan Sobel.
Kullanim: python3 wall_atlas.py [--out DIR]
"""
import os, sys, argparse, math
import numpy as np
from PIL import Image

N = 1024
C = 128
HERE = os.path.dirname(os.path.abspath(__file__))

def hx(h):
    h = h.lstrip('#')
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float)

# (satir, sutun): (renk, tur)
CELLS = {
    # tas tonlari (16)
    (0, 0): ('#5b6c7b', 'stone'), (0, 1): ('#7a8b99', 'stone'), (0, 2): ('#3f4d5c', 'stone'), (0, 3): ('#66788a', 'stone'),
    (0, 4): ('#526273', 'stone'), (0, 5): ('#4a5868', 'stone'), (0, 6): ('#70818f', 'stone'), (0, 7): ('#455362', 'stone'),
    (1, 0): ('#6e5a4a', 'stone'), (1, 1): ('#7d6a58', 'stone'), (1, 2): ('#5a4a3e', 'stone'), (1, 3): ('#647684', 'stone'),
    (1, 4): ('#3a4755', 'stone'), (1, 5): ('#5f6f7d', 'stone'), (1, 6): ('#55636f', 'stone'), (1, 7): ('#4e5c6b', 'stone'),
    # harc / nis ici / cam / yosun
    (2, 0): ('#2c3440', 'mortar'), (2, 1): ('#232a34', 'mortar'), (2, 2): ('#1c232d', 'dark'), (2, 3): ('#242c38', 'dark'),
    (2, 4): ('#3b5a9c', 'glass'), (2, 5): ('#4a6ab4', 'glass'),
    (2, 6): ('#4a5a2a', 'moss'), (2, 7): ('#33401f', 'moss'),
    # metal / ahsap / kemik
    (3, 0): ('#a48867', 'metal'), (3, 1): ('#7a6048', 'metal'), (3, 2): ('#b39258', 'metal'),
    (3, 3): ('#483225', 'wood'), (3, 4): ('#38271c', 'wood'),
    (3, 5): ('#2a2a2c', 'metal'), (3, 6): ('#55585c', 'metal'),
    (3, 7): ('#8a7f6c', 'bone'),
    # buz / kor / kemik acik / kirmizi / koyu tas
    (4, 0): ('#91b3cc', 'ice'), (4, 1): ('#5c82a2', 'ice'),
    (4, 2): ('#d07a3a', 'fire'), (4, 3): ('#8a4a26', 'fire'),
    (4, 4): ('#b0a48c', 'bone'),
    (4, 5): ('#6e1f22', 'cloth'), (4, 6): ('#8e2a2c', 'cloth'),
    (4, 7): ('#2a333f', 'stone'),
    # 5. satir: yedek tas tonlari (yesilimsi nemli / sicak koyu)
    (5, 0): ('#586a66', 'stone'), (5, 1): ('#4c5f5e', 'stone'), (5, 2): ('#665a52', 'stone'), (5, 3): ('#6f6a60', 'stone'),
    (5, 4): ('#3c4856', 'stone'), (5, 5): ('#566470', 'stone'), (5, 6): ('#627280', 'stone'), (5, 7): ('#39434f', 'stone'),
}
# secim listeleri (duvar ureticisi kullanir)
STONE_CELLS = [(r, c) for (r, c), v in CELLS.items() if v[1] == 'stone']
STONE_COOL = [(0, 0), (0, 3), (0, 4), (0, 5), (0, 6), (0, 7), (1, 3), (1, 5), (1, 6), (1, 7), (5, 4), (5, 5), (5, 6)]
STONE_LIGHT = [(0, 1), (0, 3), (0, 6), (1, 1), (1, 3), (1, 5)]
STONE_DARK = [(0, 2), (0, 4), (0, 7), (1, 2), (1, 4), (1, 7), (4, 7), (5, 7)]
STONE_WARM = [(1, 0), (1, 1), (1, 2), (5, 2), (5, 3)]
MORTAR = (2, 0); MORTAR_D = (2, 1); NICHE_D = (2, 2); NICHE_DD = (2, 3)
GLASS = (2, 4); GLASS_L = (2, 5); MOSS = (2, 6); MOSS_D = (2, 7)
BRONZE = (3, 0); BRONZE_D = (3, 1); GOLD = (3, 2); WOOD = (3, 3); WOOD_D = (3, 4)
IRON = (3, 5); IRON_L = (3, 6); BONE = (3, 7); BONE_L = (4, 4)
ICE = (4, 0); ICE_D = (4, 1); FIRE = (4, 2); FIRE_D = (4, 3); RED = (4, 5); RED_L = (4, 6)


def smooth_noise(n, cell, rng, octaves=3):
    out = np.zeros((n, n)); amp = 1.0; tot = 0.0
    for o in range(octaves):
        g = max(2, cell * (2 ** o))
        grid = rng.random((g, g))
        # periyodik bilinear (wrap)
        ys = np.linspace(0, g, n, endpoint=False); xs = ys
        y0 = np.floor(ys).astype(int) % g; x0 = np.floor(xs).astype(int) % g
        fy = (ys - np.floor(ys))[:, None]; fx = (xs - np.floor(xs))[None, :]
        fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)
        a = grid[np.ix_(y0, x0)]; b = grid[np.ix_(y0, (x0 + 1) % g)]; c = grid[np.ix_((y0 + 1) % g, x0)]; d = grid[np.ix_((y0 + 1) % g, (x0 + 1) % g)]
        out += amp * ((a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy)
        tot += amp; amp *= 0.5
    return out / tot


def make_cell(kind, base, rng, idx):
    yy, xx = np.mgrid[0:C, 0:C].astype(float)
    v = (yy / (C - 1))
    img = np.ones((C, C, 3)) * base[None, None, :]
    # dikey gradyan: ust +%6, alt -%8
    img *= (1.06 - 0.14 * v)[..., None]
    if kind in ('stone', 'mortar', 'dark', 'bone'):
        n1 = smooth_noise(C, 3, rng, 3) - 0.5
        n2 = smooth_noise(C, 12, rng, 2) - 0.5
        grain = (rng.random((C, C)) - 0.5)
        g = 1.0 + 0.16 * n1 + 0.10 * n2 + (0.07 if kind == 'stone' else 0.04) * grain
        img *= g[..., None]
        if kind == 'stone':
            # ince catlaklar: 1-3 yuruyus
            for _ in range(rng.integers(1, 4)):
                x = rng.integers(8, C - 8); y = rng.integers(8, C - 8); a = rng.uniform(0, 2 * math.pi)
                for _ in range(rng.integers(14, 40)):
                    if 2 <= x < C - 2 and 2 <= y < C - 2:
                        img[y, x] *= 0.80; img[y, x + 1] *= 0.88
                    a += rng.uniform(-0.6, 0.6); x += int(round(math.cos(a))); y += int(round(math.sin(a)))
            # acik leke (kalker damari)
            k = smooth_noise(C, 2, rng, 2)
            img += (np.clip(k - 0.62, 0, 1) * 38)[..., None]
    elif kind == 'moss':
        n1 = smooth_noise(C, 4, rng, 3) - 0.5; grain = rng.random((C, C)) - 0.5
        img *= (1.0 + 0.30 * n1 + 0.12 * grain)[..., None]
        img[..., 1] *= 1.0 + 0.10 * (smooth_noise(C, 2, rng, 2) - 0.5)
    elif kind in ('metal', 'wood', 'glass', 'cloth', 'ice', 'fire'):
        if kind == 'wood':
            stripes = (np.sin(xx * rng.uniform(0.35, 0.6) + smooth_noise(C, 3, rng, 2) * 6.0) * 0.5 + 0.5)
            img *= (0.86 + 0.26 * stripes + 0.08 * (rng.random((C, C)) - 0.5))[..., None]
        elif kind == 'metal':
            n = smooth_noise(C, 4, rng, 2) - 0.5
            img *= (1.0 + 0.22 * n + 0.10 * (rng.random((C, C)) - 0.5))[..., None]
            # parlak aşınma noktaları
            k = smooth_noise(C, 8, rng, 2); img += (np.clip(k - 0.66, 0, 1) * 70)[..., None]
        elif kind == 'glass':
            # vitray: koyu kursun kayit izgarasi + hucre basina renkli cam parcalari
            yy0 = np.arange(C)[:, None]; xx0 = np.arange(C)[None, :]
            gx = (xx0 // 32); gy = (yy0 // 32)
            pal = [np.array([34, 62, 128]), np.array([86, 52, 118]), np.array([34, 104, 120]), np.array([150, 108, 48]), np.array([40, 76, 150]), np.array([120, 40, 52])]
            hsh = ((gx * 7 + gy * 13 + (idx[0] * 5 + idx[1] * 3)) % len(pal))
            base = np.array(img, float)
            for k_, pc in enumerate(pal):
                mk = (hsh == k_)[..., None]
                base = np.where(mk, base * 0.55 + pc[None, None, :] * 0.55, base)
            img = base
            n = smooth_noise(C, 3, rng, 2) - 0.5
            img *= (1.0 + 0.40 * n)[..., None]
            lead = (np.abs((xx0 % 32) - 1) < 1.7) | (np.abs((yy0 % 32) - 1) < 1.7)
            img[lead] = np.array([14, 13, 16])
        elif kind == 'cloth':
            stripes = (np.sin(xx * 0.5) * 0.5 + 0.5) * (np.sin(yy * 0.12) * 0.5 + 0.5)
            img *= (0.85 + 0.25 * stripes + 0.10 * (rng.random((C, C)) - 0.5))[..., None]
        elif kind == 'ice':
            n = smooth_noise(C, 2, rng, 3) - 0.5
            img *= (1.0 + 0.35 * n + 0.06 * (rng.random((C, C)) - 0.5))[..., None]
            img += (np.clip(smooth_noise(C, 6, rng, 2) - 0.6, 0, 1) * 90)[..., None]
        elif kind == 'fire':
            n = smooth_noise(C, 5, rng, 3) - 0.5
            img *= (1.0 + 0.45 * n)[..., None]
    return np.clip(img, 0, 255)


def build_atlas(out_dir):
    rng = np.random.default_rng(20261229)
    atlas = np.zeros((N, N, 3), float) + 40.0
    for (r, c), (h, kind) in CELLS.items():
        cell = make_cell(kind, hx(h), rng, (r, c))
        atlas[r * C:(r + 1) * C, c * C:(c + 1) * C] = cell
    # bos hucreler: notr tas (kullanilmaz)
    for r in range(8):
        for c in range(8):
            if (r, c) not in CELLS:
                atlas[r * C:(r + 1) * C, c * C:(c + 1) * C] = make_cell('stone', hx('#55636f'), rng, (r, c))
    im = Image.fromarray(atlas.astype(np.uint8))
    p = os.path.join(out_dir, 'wall_atlas_v2.png'); im.save(p, optimize=True)
    # olcum
    a = np.asarray(im).astype(float); Y = 0.2126 * a[..., 0] + 0.7152 * a[..., 1] + 0.0722 * a[..., 2]
    mx = a.max(2); mn = a.min(2); S = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1), 0)
    print('atlas', p, os.path.getsize(p) // 1024, 'KB  medyan Y %.1f p5 %.0f p95 %.0f S %.2f' % (np.median(Y), np.percentile(Y, 5), np.percentile(Y, 95), S.mean()))
    return p


def build_normal(out_dir, n=N):
    """Tileable tas normal haritasi (OpenGL, yesil yukari). Yukseklik: fbm + tane + catlak oluklari."""
    rng = np.random.default_rng(77)
    h = np.zeros((n, n))
    for cell, amp in ((4, 1.0), (8, 0.55), (16, 0.3), (32, 0.16), (64, 0.09)):
        h += amp * (smooth_noise(n, cell, rng, 1) - 0.5)
    # tane: hafif yumusatilmis gurultu
    g = rng.random((n, n)) - 0.5
    g = (g + np.roll(g, 1, 0) + np.roll(g, 1, 1) + np.roll(g, -1, 0) + np.roll(g, -1, 1)) / 5.0
    h += 0.22 * g
    # catlak oluklari: kapali donguler halinde rastgele yuruyusler (wrap)
    for _ in range(26):
        x = rng.integers(0, n); y = rng.integers(0, n); a = rng.uniform(0, 2 * math.pi)
        for _ in range(rng.integers(30, 110)):
            for dx, dy in ((0, 0), (1, 0), (0, 1)):
                h[(y + dy) % n, (x + dx) % n] -= 0.28
            a += rng.uniform(-0.55, 0.55); x += int(round(math.cos(a))); y += int(round(math.sin(a)))
    # Sobel (periyodik)
    def gx(a): return (np.roll(a, -1, 1) - np.roll(a, 1, 1))
    def gy(a): return (np.roll(a, -1, 0) - np.roll(a, 1, 0))
    dx = (gx(np.roll(h, 1, 0)) + 2 * gx(h) + gx(np.roll(h, -1, 0))) / 8.0
    dy = (gy(np.roll(h, 1, 1)) + 2 * gy(h) + gy(np.roll(h, -1, 1))) / 8.0
    strength = 5.5
    nx = -dx * strength; ny = dy * strength      # OpenGL: +v yukari -> goruntu satiri asagi oldugundan isaret ters
    nz = np.ones_like(h)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    nx /= ln; ny /= ln; nz /= ln
    rgb = np.stack([(nx * 0.5 + 0.5) * 255, (ny * 0.5 + 0.5) * 255, (nz * 0.5 + 0.5) * 255], -1)
    p = os.path.join(out_dir, 'wall_normal_v2.png')
    Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8)).save(p, optimize=True)
    print('normal', p, os.path.getsize(p) // 1024, 'KB  ort (%.0f,%.0f,%.0f)' % tuple(rgb.reshape(-1, 3).mean(0)))
    return p


if __name__ == '__main__':
    ap = argparse.ArgumentParser(); ap.add_argument('--out', default=os.path.join(HERE, 'out')); a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    build_atlas(a.out); build_normal(a.out)
