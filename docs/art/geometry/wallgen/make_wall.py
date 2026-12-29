#!/usr/bin/env python3
"""Duvar 2.0 — parametrik duvar bolmesi ureticisi (Python -> OBJ, Blender yok).

4 m genislik (x -2..2) x H yukseklik (9.5 varsayilan, 4 m varyant), on yuz +z odaya bakar.
Katmanlar:
  govde   : harç paneli (z=-0.02) + iri kesme tas sirasi (sira 0.36-0.58 m, blok 0.8-1.6 m,
            on yuz kabartmasi 12-17 cm, derzler 5 cm, pahli ic panel + kirik egim)
  yapisal : supurgelik, 1-2 pilastir (govde 0.25 -> 10-13 cm one), sivri gotik nis / vitray
            pencere / kemerli gecis (ic 0.55-0.9 m gomulu, voussoir kemer taslari tek tek), kornis
  sus     : nis icinde heykel, kornis alti konsol dizisi, madalyon, kornis ustu gargoyle
  giydirme: dipte moloz, cikik/kirik bloklar, yosun tonu (vertex color yesilimsi), sarmasik
Vertex color: blok tonu (taban #5b6c7b / acik #7a8b99 / koyu #3f4d5c / sicak #6e5a4a) + AO.
Atlas: wall_atlas_v2.png (8x8), normal: wall_normal_v2.png, MTL: wall_bay.mtl.

Kullanim: python3 make_wall.py [--out out] [--h 9.5] [--only niche:0,plain:1] [--all]
"""
import math, os, sys, random
import numpy as np
from wmesh import *
from prims import box, ellipsoid, tube, lathe
import statues as STT

BACK = -0.02
TONES = {'cool': (0.90, 0.95, 1.0), 'light': (1.08, 1.10, 1.12), 'dark': (0.68, 0.73, 0.80), 'warm': (0.97, 0.88, 0.79)}
CELLS_BY = {'cool': STONE_COOL, 'light': STONE_LIGHT, 'dark': STONE_DARK, 'warm': STONE_WARM}
VARIANTS = ['plain', 'pilastered', 'niche', 'window', 'portal', 'broken', 'arcade', 'corner']
STATUE_KINDS = ['statue_saint', 'statue_angel', 'statue_king', 'statue_sphinx', 'statue_knight']


def _sub(ivs, excl):
    """[(-2,2)] eksi engeller -> aralik listesi."""
    out = []
    for a, b in ivs:
        cur = [(a, b)]
        for ea, eb in excl:
            nxt = []
            for x, y in cur:
                if eb <= x or ea >= y:
                    nxt.append((x, y)); continue
                if ea > x: nxt.append((x, ea))
                if eb < y: nxt.append((eb, y))
            cur = nxt
        out += [(x, y) for x, y in cur if y - x > 0.08]
    return out


# ------------------------------------------------------------------ blok
def stone_block(m, x0, x1, y0, y1, zf, cell, tone, rng, top_ao=1.0, bot_ao=0.66, bevel=0.045,
                zb=BACK, sides=True, side_cell=(4, 7), side_shade=0.6):
    w = x1 - x0; h = y1 - y0
    if w < 0.06 or h < 0.06: return
    z = [zf + rng.uniform(-0.014, 0.014) for _ in range(4)]
    P = [(x0, y0, z[0]), (x1, y0, z[1]), (x1, y1, z[2]), (x0, y1, z[3])]
    tb = np.array(tone, float)
    C = lambda ao: tuple(tb * ao)
    b = min(bevel, w * 0.2, h * 0.2) if bevel > 0 else 0.0
    if b > 0:
        ix0, ix1, iy0, iy1 = x0 + b, x1 - b, y0 + b, y1 - b
        zi = zf + 0.028 + rng.uniform(-0.006, 0.006)
        I = [(ix0, iy0, zi), (ix1, iy0, zi), (ix1, iy1, zi), (ix0, iy1, zi)]
        m.quad(P[0], P[1], I[1], I[0], cell, cols=[C(bot_ao), C(bot_ao), C(0.86), C(0.86)], uvs=[(0, 0.02), (1, 0.02), (1, 0.14), (0, 0.14)])
        m.quad(P[1], P[2], I[2], I[1], cell, cols=[C(bot_ao), C(top_ao), C(top_ao), C(0.86)], uvs=[(0.98, 0), (0.98, 1), (0.86, 1), (0.86, 0)])
        m.quad(P[2], P[3], I[3], I[2], cell, cols=[C(top_ao), C(top_ao), C(0.92), C(0.92)], uvs=[(1, 0.98), (0, 0.98), (0, 0.86), (1, 0.86)])
        m.quad(P[3], P[0], I[0], I[3], cell, cols=[C(top_ao), C(bot_ao), C(0.86), C(0.92)], uvs=[(0.02, 1), (0.02, 0), (0.14, 0), (0.14, 1)])
        u0, u1 = rng.uniform(0.05, 0.12), rng.uniform(0.88, 0.95)
        m.quad(I[0], I[1], I[2], I[3], cell, cols=[C(0.88), C(0.88), C(1.02), C(1.02)], uvs=[(u0, 0.04), (u1, 0.04), (u1, 0.96), (u0, 0.96)])
    else:
        m.quad(P[0], P[1], P[2], P[3], cell, cols=[C(bot_ao), C(bot_ao), C(top_ao), C(top_ao)], uvs=[(0.04, 0.04), (0.96, 0.04), (0.96, 0.96), (0.04, 0.96)])
    if sides:
        sc = tuple(cell_rgb(side_cell) * side_shade * 2.0)   # vertex color ~0.5-0.6 -> atlas koyu tas karesiyle derz golgesi
        sv = [sc] * 4
        uv = [(0.1, 0.1), (0.4, 0.1), (0.4, 0.9), (0.1, 0.9)]
        m.quad((x0, y0, zb), (x1, y0, zb), P[1], P[0], side_cell, cols=sv, uvs=uv)
        m.quad((x1, y1, zb), (x0, y1, zb), P[3], P[2], side_cell, cols=sv, uvs=uv)
        m.quad((x1, y0, zb), (x1, y1, zb), P[2], P[1], side_cell, cols=sv, uvs=uv)
        m.quad((x0, y1, zb), (x0, y0, zb), P[0], P[3], side_cell, cols=sv, uvs=uv)


def _tone(rng, mossy=False):
    r = rng.random()
    k = 'cool' if r < 0.56 else 'light' if r < 0.72 else 'dark' if r < 0.93 else 'warm'
    t = np.array(TONES[k]) * rng.uniform(0.92, 1.08)
    if mossy and rng.random() < 0.5:
        t = t * np.array([0.78, 0.98, 0.70])
    return k, t


# ------------------------------------------------------------------ govde
def stone_field(m, xa, xb, ya, yb, rng, excl_fn, ymax_fn=None):
    """Iri kesme tas sirasi. excl_fn(y0,y1) -> [(x0,x1)] engeller (pilastir, aciklik)."""
    y = ya
    blocks = []
    while y < yb - 0.18:
        h = rng.uniform(0.36, 0.58)
        if y + h > yb - 0.18: h = yb - y
        y0, y1 = y, y + h
        ex = excl_fn(y0, y1)
        for a, b in _sub([(xa, xb)], ex):
            x = a + rng.uniform(0.0, 0.25) if a <= xa + 1e-6 else a
            if x > b - 0.5: x = a
            # ilk blok kisa olabilir -> baslangic boslugunu harç gosterir (duzensiz duvar)
            while x < b - 0.08:
                L = rng.uniform(0.80, 1.60)
                if b - (x + L) < 0.5: L = b - x
                bx0, bx1 = x, min(x + L, b)
                ym = ymax_fn((bx0 + bx1) / 2) if ymax_fn else 1e9
                yy1 = min(y1, ym)
                if yy1 - y0 > 0.16:
                    k, t = _tone(rng, mossy=(y0 < ya + 1.3))
                    cell = rng.choice(CELLS_BY[k])
                    if y0 < ya + 0.7 and rng.random() < 0.12: cell = rng.choice([MOSS, MOSS_D])
                    zf = rng.uniform(0.10, 0.15)
                    if rng.random() < 0.05: zf += 0.055       # cikik blok
                    stone_block(m, bx0 + 0.025, bx1 - 0.025, y0 + 0.025, yy1 - 0.025, zf, cell, t, rng,
                                top_ao=1.02, bot_ao=rng.uniform(0.58, 0.70))
                    blocks.append((bx0, bx1, y0, yy1, zf))
                x += L + 0.05
        y = y1 + 0.05
    return blocks


def plinth(m, pl, rng, excl):
    for a, b in _sub([(-2.0, 2.0)], excl):
        x = a
        while x < b - 0.05:
            L = rng.uniform(1.0, 1.7)
            if b - (x + L) < 0.5: L = b - x
            k = rng.choice(['cool', 'dark', 'cool'])
            cell = rng.choice(CELLS_BY[k])
            stone_block(m, x + 0.025, x + L - 0.025, 0.0, pl, 0.22, cell, np.array(TONES[k]) * rng.uniform(0.95, 1.05), rng,
                        bevel=0.055, top_ao=1.05, bot_ao=0.58, side_shade=0.75)
            m.quad((x + 0.025, pl, 0.225), (x + L - 0.025, pl, 0.225), (x + L - 0.025, pl, 0.05), (x + 0.025, pl, 0.05), cell,
                   cols=[(0.95, 0.97, 1.0)] * 4, uvs=[(0.1, 0.1), (0.9, 0.1), (0.9, 0.2), (0.1, 0.2)])
            x += L


def pilaster(m, px, pw, cy, pl, rng):
    stone_block(m, px - pw / 2 - 0.13, px + pw / 2 + 0.13, 0.0, pl * 0.62, 0.34, STONE_DARK[3], np.array(TONES['dark']), rng, bevel=0.05, side_shade=0.75)
    stone_block(m, px - pw / 2 - 0.08, px + pw / 2 + 0.08, pl * 0.62, pl + 0.05, 0.31, STONE_COOL[0], np.array(TONES['cool']), rng, bevel=0.05, side_shade=0.75)
    y = pl + 0.10
    top = cy - 0.50
    while y < top - 0.12:
        h = rng.uniform(0.55, 0.8)
        if y + h > top - 0.12: h = top - y
        k = rng.choice(['cool', 'cool', 'light'])
        cell = rng.choice(CELLS_BY[k])
        stone_block(m, px - pw / 2, px + pw / 2, y, y + h, 0.25 + rng.uniform(-0.01, 0.015), cell,
                    np.array(TONES[k]) * rng.uniform(0.94, 1.06), rng, bevel=0.06, side_cell=STONE_DARK[1], side_shade=0.8)
        y += h + 0.05
    stone_block(m, px - pw / 2 - 0.07, px + pw / 2 + 0.07, top, top + 0.24, 0.29, STONE_LIGHT[0], np.array(TONES['light']), rng, bevel=0.05, side_shade=0.8)
    stone_block(m, px - pw / 2 - 0.16, px + pw / 2 + 0.16, top + 0.24, cy, 0.33, STONE_COOL[2], np.array(TONES['cool']), rng, bevel=0.05, side_shade=0.8)


def corbels(m, cy, rng, skip_x=()):
    for x in (-1.6, -0.8, 0.0, 0.8, 1.6):
        if any(abs(x - s) < 0.48 for s in skip_x): continue
        stone_block(m, x - 0.11, x + 0.11, cy - 0.44, cy - 0.24, 0.19, STONE_DARK[2], np.array(TONES['dark']), rng, bevel=0.03, side_shade=0.7)
        stone_block(m, x - 0.16, x + 0.16, cy - 0.24, cy, 0.28, STONE_COOL[3], np.array(TONES['cool']), rng, bevel=0.035, side_shade=0.7)
        # alt yuz koyu
        m.quad((x - 0.11, cy - 0.44, BACK), (x + 0.11, cy - 0.44, BACK), (x + 0.11, cy - 0.44, 0.19), (x - 0.11, cy - 0.44, 0.19), STONE_DARK[0],
               cols=[(0.45, 0.47, 0.52)] * 4, uvs=[(0.1, 0.1), (0.3, 0.1), (0.3, 0.2), (0.1, 0.2)])


def cornice(m, cy, H, rng, z_prev=0.22):
    bands = [(cy, cy + 0.20, 0.22, 'cool', z_prev), (cy + 0.20, cy + 0.40, 0.34, 'light', 0.22), (cy + 0.40, H, 0.26, 'cool', 0.34)]
    xs = np.linspace(-2.0, 2.0, 5)
    for bi, (a, b, zf, tn, zp) in enumerate(bands):
        for i in range(4):
            k = 'light' if (i + bi) % 2 else 'cool'
            cell = rng.choice(CELLS_BY[k])
            stone_block(m, xs[i] + 0.022, xs[i + 1] - 0.022, a + 0.02, b, zf, cell, np.array(TONES[k]) * rng.uniform(0.95, 1.05), rng,
                        bevel=0.03, side_shade=0.8)
        m.quad((-2.0, a, zp), (2.0, a, zp), (2.0, a, zf), (-2.0, a, zf), STONE_DARK[1], cols=[(0.52, 0.55, 0.62)] * 4, uvs=[(0.05, 0.05), (0.95, 0.05), (0.95, 0.3), (0.05, 0.3)])
    # ust yuz (bant arasi yatay yuz)
    m.quad((-2.0, cy + 0.20, 0.34), (2.0, cy + 0.20, 0.34), (2.0, cy + 0.20, 0.22), (-2.0, cy + 0.20, 0.22), STONE_LIGHT[0], cols=[(0.9, 0.92, 0.95)] * 4, uvs=[(0.05, 0.05), (0.95, 0.05), (0.95, 0.2), (0.05, 0.2)])


# ------------------------------------------------------------------ aciklik (nis / pencere / gecis)
def arch_P(cx, hw, ys, t, rad=0.0, z=0.0):
    R = 2 * hw
    if t <= 0.5:
        th = math.pi - (math.pi / 3) * (t / 0.5); ox, oy = cx + hw, ys
    else:
        th = (math.pi / 3) * (1 - (t - 0.5) / 0.5); ox, oy = cx - hw, ys
    return np.array([ox + (R + rad) * math.cos(th), oy + (R + rad) * math.sin(th), z])


def build_opening(m, op, rng, zf_wall=0.12):
    cx, hw, ys, sill, d, kind = op['cx'], op['hw'], op['ys'], op['sill'], op['d'], op['kind']
    zf = zf_wall + 0.05
    tth = 0.30
    # --- voussoir kemer taslari (tek tek)
    nv = 10
    for i in range(nv):
        t0, t1 = i / nv, (i + 1) / nv
        k = 'light' if i % 2 else 'cool'
        cell = rng.choice(CELLS_BY[k])
        tone = np.array(TONES[k]) * rng.uniform(0.96, 1.06)
        a0, a1 = arch_P(cx, hw, ys, t0, 0, zf), arch_P(cx, hw, ys, t1, 0, zf)
        b0 = arch_P(cx, hw, ys, t0, tth + rng.uniform(-0.025, 0.025), zf + rng.uniform(-0.012, 0.012))
        b1 = arch_P(cx, hw, ys, t1, tth + rng.uniform(-0.025, 0.025), zf + rng.uniform(-0.012, 0.012))
        C = lambda ao: tuple(tone * ao)
        m.quad(a0, a1, b1, b0, cell, cols=[C(0.86), C(0.86), C(1.05), C(1.05)],
               uvs=[(0.06, 0.06), (0.94, 0.06), (0.94, 0.94), (0.06, 0.94)])
        # ic soffit (kavis ic yuzu, nise bakar)
        m.quad(arch_P(cx, hw, ys, t0, 0, zf), arch_P(cx, hw, ys, t0, 0, -d), arch_P(cx, hw, ys, t1, 0, -d), arch_P(cx, hw, ys, t1, 0, zf),
               NICHE_D, cols=[(0.95, 0.95, 1.0), (0.6, 0.62, 0.7), (0.6, 0.62, 0.7), (0.95, 0.95, 1.0)], uvs=[(0.1, 0.1), (0.5, 0.1), (0.5, 0.6), (0.1, 0.6)])
        # dis kenar (duvara dogru)
        m.quad(b0, b1, arch_P(cx, hw, ys, t1, tth, 0.0), arch_P(cx, hw, ys, t0, tth, 0.0), STONE_DARK[1], cols=[C(0.5)] * 4)
    # --- sokve taslari (jamb) tek tek
    ns = max(3, int(round((ys - sill) / 0.72)))
    for sx in (-1, 1):
        for j in range(ns):
            ya = sill + (ys - sill) * j / ns; yb = sill + (ys - sill) * (j + 1) / ns
            k = 'cool' if (j + (sx > 0)) % 2 else 'light'
            x0, x1 = (cx + hw, cx + hw + tth) if sx > 0 else (cx - hw - tth, cx - hw)
            stone_block(m, x0 + 0.02, x1 - 0.02, ya + 0.025, yb - 0.025, zf + rng.uniform(-0.01, 0.015), rng.choice(CELLS_BY[k]),
                        np.array(TONES[k]) * rng.uniform(0.96, 1.06), rng, bevel=0.045, side_shade=0.8)
        # ic sokve yuzu
        x = cx + sx * hw
        p = [(x, sill, zf), (x, sill, -d), (x, ys, -d), (x, ys, zf)] if sx > 0 else [(x, sill, -d), (x, sill, zf), (x, ys, zf), (x, ys, -d)]
        cols = [(0.9, 0.9, 0.96), (0.58, 0.60, 0.70), (0.62, 0.64, 0.74), (0.9, 0.9, 0.96)] if sx > 0 else [(0.58, 0.60, 0.70), (0.9, 0.9, 0.96), (0.9, 0.9, 0.96), (0.62, 0.64, 0.74)]
        m.quad(*p, NICHE_D, cols=cols, uvs=[(0.1, 0.1), (0.5, 0.1), (0.5, 0.9), (0.1, 0.9)])
    # --- arka panel (nis: koyu; pencere: vitray; gecis: en koyu)
    pts = [np.array([cx - hw, sill, -d]), np.array([cx + hw, sill, -d])]
    for kk in range(0, 13):
        pts.append(arch_P(cx, hw, ys, kk / 12.0, 0, -d))
    if kind == 'window':
        m.poly(pts, GLASS_L, cols=[(1.35, 1.45, 1.75)] * len(pts))
    elif kind == 'portal':
        m.poly(pts, NICHE_DD, cols=[(0.8, 0.82, 0.9)] * len(pts))
    else:
        m.poly(pts, NICHE_D, cols=[(0.85, 0.87, 0.95)] * len(pts))
    # --- pencere kayitlari (tas dikme + yatay)
    if kind == 'window':
        for mx in (cx - hw * 0.34, cx + hw * 0.34):
            box(m, mx - 0.045, mx + 0.045, sill, ys + hw * 0.55, -d + 0.03, -d + 0.12, cell=STONE_LIGHT[0], skip=('bottom', 'top'), cols=[(0.95, 0.96, 1.0)] * 4)
        for j in range(1, 4):
            ty = sill + (ys - sill) * j / 4.0
            box(m, cx - hw, cx + hw, ty - 0.035, ty + 0.035, -d + 0.05, -d + 0.11, cell=STONE_LIGHT[0], skip=('left', 'right', 'top', 'bottom'), cols=[(0.95, 0.96, 1.0)] * 4)
    # --- denizlik
    if kind != 'portal':
        stone_block(m, cx - hw - tth - 0.07, cx + hw + tth + 0.07, sill - 0.15, sill, 0.24, STONE_LIGHT[0], np.array(TONES['light']), rng, bevel=0.045, side_shade=0.8)
        m.quad((cx - hw, sill, -d), (cx + hw, sill, -d), (cx + hw, sill, 0.24), (cx - hw, sill, 0.24), NICHE_D, cols=[(0.8, 0.82, 0.9)] * 4, uvs=[(0.1, 0.1), (0.9, 0.1), (0.9, 0.4), (0.1, 0.4)])
    # --- nis heykeli
    st = op.get('statue')
    if st:
        fn = dict(STT.PIECES)[st[0]]
        src = fn()
        s = st[1]; z0 = st[2]; y0 = sill + (0.0 if kind == 'portal' else 0.0)
        M = trans(cx, y0, z0) @ rot_y(st[3] if len(st) > 3 else 0.0)
        M[:3, :3] *= s
        STT._merge(m, STT._xf(src, M))


# ------------------------------------------------------------------ giydirme
def rubble(m, rng, cx=0.0, spread=1.6, n=6, z=0.42):
    for i in range(n):
        sx = rng.uniform(0.16, 0.42); sy = sx * rng.uniform(0.5, 0.85); sz = sx * rng.uniform(0.7, 1.1)
        k = rng.choice(['cool', 'dark', 'dark', 'warm'])
        tmp = WMesh('r')
        box(tmp, -sx / 2, sx / 2, 0, sy, -sz / 2, sz / 2, cell=rng.choice(CELLS_BY[k]), jitter=0.10, rng=rng,
            cols=[tuple(np.array(TONES[k]) * 0.92)] * 4, cell_top=rng.choice(CELLS_BY['light']))
        M = trans(cx + rng.uniform(-spread, spread), 0.0, z + rng.uniform(0.0, 0.3)) @ rot_y(rng.uniform(-0.9, 0.9)) @ rot_z(rng.uniform(-0.3, 0.3))
        STT._merge(m, STT._xf(tmp, M))


# ------------------------------------------------------------------ bolme
def spec(variant, H, seed):
    big = H > 6
    cy = H - (0.58 if big else 0.50)
    pl = 0.44 if big else 0.32
    hw = 0.62 if big else 0.50
    S = dict(cy=cy, pl=pl, pil=[], open=None, medal=False, garg=False, ivy=False, cut=None, ret=False, corbels=True, rubble=None)
    if variant == 'plain':
        pass
    elif variant == 'pilastered':
        S['pil'] = [(-1.15, 0.66), (1.15, 0.66)]; S['medal'] = True
    elif variant == 'niche':
        S['pil'] = [(-1.25, 0.60), (1.25, 0.60)]
        sill = (pl + 0.50) if big else (pl + 0.30)
        ys = 3.2 if big else 1.98
        s = 0.76 if big else 0.68
        S['open'] = dict(kind='niche', cx=0.0, hw=hw, sill=sill, ys=ys, d=0.62 if big else 0.55,
                         statue=(STATUE_KINDS[seed % len(STATUE_KINDS)], s, -(0.12 if big else -0.02)))
    elif variant == 'window':
        S['pil'] = [(-1.42, 0.56), (1.42, 0.56)]
        S['open'] = dict(kind='window', cx=0.0, hw=hw * 0.92, sill=(3.55 if big else pl + 0.72), ys=(5.55 if big else 2.32), d=0.55)
    elif variant == 'portal':
        S['pil'] = [(-1.60, 0.52), (1.60, 0.52)]; S['corbels'] = False
        S['open'] = dict(kind='portal', cx=0.0, hw=(0.86 if big else 0.78), sill=0.0, ys=(3.3 if big else 1.92), d=0.9)
    elif variant == 'broken':
        S['pil'] = [(-1.25, 0.62)]; S['ivy'] = True; S['cut'] = (0.35, 1.05); S['rubble'] = (0.9, 1.2, 8)
        S['open'] = dict(kind='niche', cx=-0.55, hw=0.46 if big else 0.40, sill=pl + 0.42, ys=(2.6 if big else 1.72), d=0.5, statue=None)
    elif variant == 'arcade':
        S['pil'] = [(-1.68, 0.62), (1.68, 0.62)]; S['medal'] = True
    elif variant == 'corner':
        S['ret'] = True; S['corbels'] = False
    return S


def build_bay(variant, seed=0, H=9.5, half=2.0, _sub_bay=False):
    rng = random.Random('%s:%d:%.1f:%s' % (variant, seed, H, 'sub' if _sub_bay else 'main'))
    S = spec(variant, H, seed)
    if _sub_bay:
        S['ret'] = False; S['cut'] = None; S['rubble'] = None; S['pil'] = [(1.30, 0.60)]; S['medal'] = False; S['ivy'] = False
    m = WMesh('bay_%s_s%d' % (variant, seed))
    cy, pl = S['cy'], S['pl']
    op = S['open']
    xa, xb = -half, half
    # --- harç paneli (derzlerde gorunur)
    nseg = 4
    zp = -(op['d'] + 0.04) if op else BACK     # aciklik varsa harç paneli nisin arkasinda kalir
    for i in range(nseg):
        x0 = xa + (xb - xa) * i / nseg; x1 = xa + (xb - xa) * (i + 1) / nseg
        m.quad((x0, 0, zp), (x1, 0, zp), (x1, H, zp), (x0, H, zp), MORTAR_D, cols=[(0.9, 0.9, 0.92)] * 4, uvs=[(0.05, 0.05), (0.95, 0.05), (0.95, 0.95), (0.05, 0.95)])
    # --- engeller: pilastir kolonlari + aciklik
    pil_ivs = [(px - pw / 2 - 0.03, px + pw / 2 + 0.03) for px, pw in S['pil']]
    def excl_fn(y0, y1):
        ex = list(pil_ivs)
        if op:
            ym = (y0 + y1) / 2
            if y1 > op['sill'] - 0.2:
                R = 2 * op['hw']; dy = ym - op['ys']
                if dy < 0:
                    w = op['hw']
                elif dy < R - 0.02:
                    w = math.sqrt(max(0.0, R * R - dy * dy)) - op['hw']
                else:
                    w = None
                if w is not None and w > -0.2:
                    ex.append((op['cx'] - max(w, 0.0) - 0.34, op['cx'] + max(w, 0.0) + 0.34))
        return ex
    ymax_fn = None
    if S['cut']:
        xc, sl = S['cut']
        ymax_fn = lambda x: (cy - 0.1) if x < xc else max(pl + 0.9, (cy - 0.1) - sl * (x - xc))
    # --- govde
    stone_field(m, xa, xb, pl + 0.03, cy - 0.02, rng, excl_fn, ymax_fn)
    # --- supurgelik
    plinth(m, pl, rng, [(px - pw / 2 - 0.16, px + pw / 2 + 0.16) for px, pw in S['pil']] + ([(op['cx'] - op['hw'] - 0.32, op['cx'] + op['hw'] + 0.32)] if op and op['kind'] == 'portal' else []))
    # --- pilastirler
    for px, pw in S['pil']:
        pilaster(m, px, pw, cy, pl, rng)
    # --- aciklik
    if op: build_opening(m, op, rng)
    # --- konsol dizisi + kornis
    if S['corbels']: corbels(m, cy, rng, skip_x=[px for px, pw in S['pil']])
    cornice(m, cy, H, rng)
    # --- madalyon
    if S['medal']:
        src = STT.medallion(seed=seed + 6, R=0.56)
        STT._merge(m, STT._xf(src, trans(0.0, cy - 1.85 if H > 6 else cy - 1.35, 0.12)))
    # --- gargoyle (kornis ustunde)
    if S['garg']:
        src = STT.gargoyle(seed=seed + 4)
        M = trans(rng.choice([-1.2, 1.2]), H - 0.04, 0.22); M[:3, :3] *= 0.85
        STT._merge(m, STT._xf(src, M))
    # --- sarmasik
    if S['ivy']:
        src = STT.thorn_ivy_wall(seed=seed + 12, width=2.6, height=3.4)
        STT._merge(m, STT._xf(src, trans(-0.9 if S['cut'] else 0.6, 0.0, 0.15)))
    # --- moloz
    if S['rubble']:
        cx, spread, n = S['rubble']; rubble(m, rng, cx=cx, spread=spread, n=n)
    else:
        rubble(m, rng, cx=rng.choice([-1.5, 1.5]), spread=0.4, n=rng.randint(2, 4))
    # --- kose: dondurulmus ikinci yuz
    if S['ret']:
        sub = build_bay('plain', seed + 7, H, half=1.5, _sub_bay=True)
        M = trans(half - 0.02, 0.0, -0.0) @ rot_y(math.pi / 2) @ trans(0.0, 0.0, -1.5)
        STT._merge(m, STT._xf(sub, M))
    m.name = 'bay_%s_s%d' % (variant, seed)
    return m


MTL = """# Duvar 2.0 atlas materyali (wall_atlas_v2.png + wall_normal_v2.png)
newmtl wall
Ka 0.2 0.2 0.2
Kd 1.0 1.0 1.0
Ks 0.05 0.05 0.05
Ns 12
map_Kd wall_atlas_v2.png
map_Bump wall_normal_v2.png
"""

if __name__ == '__main__':
    args = sys.argv[1:]
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'out')
    H = 9.5; only = None; allv = False; vc = True
    i = 0
    while i < len(args):
        if args[i] == '--out': out = args[i + 1]; i += 2
        elif args[i] == '--h': H = float(args[i + 1]); i += 2
        elif args[i] == '--only': only = args[i + 1]; i += 2
        elif args[i] == '--all': allv = True; i += 1
        elif args[i] == '--novc': vc = False; i += 1
        else: i += 1
    os.makedirs(out, exist_ok=True)
    open(os.path.join(out, 'wall_bay.mtl'), 'w').write(MTL)
    jobs = []
    if allv:
        for v in VARIANTS:
            for s in range(3): jobs.append((v, s))
    elif only:
        for tok in only.split(','):
            v, s = tok.split(':'); jobs.append((v, int(s)))
    else:
        for v in ('plain', 'niche', 'window'): jobs.append((v, 0))
    sfx = '' if abs(H - 9.5) < 0.01 else ('_%dm' % int(round(H)))
    for v, s in jobs:
        m = build_bay(v, s, H)
        fn = os.path.join(out, 'bay_%s_s%d%s.obj' % (v, s, sfx))
        m.save(fn, mtl='wall_bay.mtl', usemtl='wall', vc=vc, header='Duvar 2.0 %s seed=%d H=%.1f' % (v, s, H))
        mn, mx = m.bounds()
        print('%-26s %5d ucgen  x[%.2f,%.2f] y[%.2f,%.2f] z[%.2f,%.2f]  %d KB' % (os.path.basename(fn), m.count(), mn[0], mx[0], mn[1], mx[1], mn[2], mx[2], os.path.getsize(fn) // 1024))
