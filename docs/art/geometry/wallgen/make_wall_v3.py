#!/usr/bin/env python3
"""Duvar 3.0 — DUSENSUZLUK: parametrik duvar bolmesi ureticisi (Python -> OBJ).
Duvar 2.0'in duzenli gorunumunu kirar: dalgalanan sira yukseklikleri (0.28-0.75 m), 0.5-2.0 m
bloklar, iki sira boyu dusey bloklar, erken kesilen siralar, egik/kaymis derzler, 10-18 cm
degisken kabartma, kirik koseler/catlaklar, eksik bloklar (oyuk), yosun/nem, asimetrik pilastir /
nis / kornis kirilmasi / duzensiz konsol / mazgalli kirik ust siluet, moloz ve devrik sutun.

Kullanim: python3 make_wall_v3.py [--out out_v3] [--h 9.5] [--only hero:0,hero:1] [--all]
"""
import math, os, sys, random
import numpy as np
from wmesh import *
from prims import box, ellipsoid, tube, lathe
import statues as STT
import make_wall as MW
from make_wall import _sub, BACK, TONES, CELLS_BY, MTL

STATUE_KINDS = MW.STATUE_KINDS
V3_VARIANTS = ['hero', 'plain', 'pilastered', 'niche', 'window', 'portal', 'broken', 'arcade', 'corner']


def _tone_v3(rng, rel, total):
    r = rng.random()
    k = 'cool' if r < 0.52 else 'light' if r < 0.68 else 'dark' if r < 0.90 else 'warm'
    t = np.array(TONES[k]) * rng.uniform(0.86, 1.10)
    pm = max(0.0, 0.5 - rel / 3.0) * 0.6 + 0.06
    if rng.random() < pm:
        t = t * np.array([0.76, 0.97, 0.68])
    elif rng.random() < 0.05:
        t = t * np.array([0.82, 0.92, 0.82])
    return k, t


def block_v3(m, x0, x1, y0, y1, zf, cell, tone, rng, cuts=None, zb=BACK, top_ao=1.0, bot_ao=0.66,
             tilt=(0.0, 0.0), sides=True, side_cell=(4, 7), side_shade=0.6):
    """Kirik/duzensiz koseli blok: her kose icin ayri pah, hafif egimli on yuz."""
    w = x1 - x0; h = y1 - y0
    if w < 0.05 or h < 0.05: return
    cx = (x0 + x1) / 2; cy = (y0 + y1) / 2
    def zz(x, y): return zf + tilt[0] * (x - cx) + tilt[1] * (y - cy) + rng.uniform(-0.006, 0.006)
    P = [(x0, y0, zz(x0, y0)), (x1, y0, zz(x1, y0)), (x1, y1, zz(x1, y1)), (x0, y1, zz(x0, y1))]
    if cuts is None:
        c = rng.uniform(0.02, 0.045); cuts = (c, c, c, c)
    bl, br, tr, tl = [min(c, w * 0.32, h * 0.32) for c in cuts]
    ix0, ix1, iy0, iy1 = x0 + bl, x1 - br, y0 + bl, y1 - tr
    zi = zf + 0.022 + rng.uniform(-0.004, 0.012)
    def zii(x, y): return zi + tilt[0] * (x - cx) + tilt[1] * (y - cy)
    I = [(ix0, iy0, zii(ix0, iy0)), (ix1, iy0, zii(ix1, iy0)), (ix1, iy1, zii(ix1, iy1)), (ix0, iy1, zii(ix0, iy1))]
    tb = np.array(tone, float)
    C = lambda ao: tuple(tb * ao)
    m.quad(P[0], P[1], I[1], I[0], cell, cols=[C(bot_ao), C(bot_ao), C(0.86), C(0.86)], uvs=[(0, 0.02), (1, 0.02), (1, 0.14), (0, 0.14)])
    m.quad(P[1], P[2], I[2], I[1], cell, cols=[C(bot_ao), C(top_ao), C(top_ao), C(0.86)], uvs=[(0.98, 0), (0.98, 1), (0.86, 1), (0.86, 0)])
    m.quad(P[2], P[3], I[3], I[2], cell, cols=[C(top_ao), C(top_ao), C(0.92), C(0.92)], uvs=[(1, 0.98), (0, 0.98), (0, 0.86), (1, 0.86)])
    m.quad(P[3], P[0], I[0], I[3], cell, cols=[C(top_ao), C(bot_ao), C(0.86), C(0.92)], uvs=[(0.02, 1), (0.02, 0), (0.14, 0), (0.14, 1)])
    u0, u1 = rng.uniform(0.04, 0.12), rng.uniform(0.88, 0.96)
    m.quad(I[0], I[1], I[2], I[3], cell, cols=[C(0.88), C(0.88), C(1.02), C(1.02)], uvs=[(u0, 0.04), (u1, 0.04), (u1, 0.96), (u0, 0.96)])
    if sides:
        sc = tuple(np.clip(cell_rgb(side_cell) * side_shade * 2.0, 0, 1))
        sv = [sc] * 4; uv = [(0.1, 0.1), (0.4, 0.1), (0.4, 0.9), (0.1, 0.9)]
        m.quad((x0, y0, zb), (x1, y0, zb), P[1], P[0], side_cell, cols=sv, uvs=uv)
        m.quad((x1, y1, zb), (x0, y1, zb), P[3], P[2], side_cell, cols=sv, uvs=uv)
        m.quad((x1, y0, zb), (x1, y1, zb), P[2], P[1], side_cell, cols=sv, uvs=uv)
        m.quad((x0, y1, zb), (x0, y0, zb), P[0], P[3], side_cell, cols=sv, uvs=uv)


def slab(m, x0, x1, y0, y1, zf, cell, tone, rng, zf_front=0.20, thick=0.05, cuts=None):
    """Blok onune binen ince cikik plaka (katman hissi): on yuz + alt/ust/yan sasirtma."""
    w = x1 - x0; h = y1 - y0
    if w < 0.2 or h < 0.16: return
    z0 = zf_front; z1 = zf_front + thick
    tb = np.array(tone, float); C = lambda ao: tuple(tb * ao)
    c = [rng.uniform(0.02, 0.06) for _ in range(4)] if cuts is None else cuts
    bl, br, tr, tl = [min(ci, w * 0.3, h * 0.3) for ci in c]
    # on yuz (pahli 5-gen poligon)
    P = [(x0 + bl, y0, z0), (x1 - br, y0, z0), (x1, y0 + br, z0), (x1, y1 - tr, z0), (x1 - tr, y1, z0), (x0 + tl, y1, z0), (x0, y1 - tl, z0), (x0, y0 + bl, z0)]
    I = [(x0 + bl + 0.03, y0 + bl + 0.03, z0 + 0.018), (x1 - br - 0.03, y0 + br + 0.03, z0 + 0.018), (x1 - 0.03, y0 + br + 0.03, z0 + 0.018), (x1 - 0.03, y1 - tr - 0.03, z0 + 0.018),
         (x1 - tr - 0.03, y1 - 0.03, z0 + 0.018), (x0 + tl + 0.03, y1 - 0.03, z0 + 0.018), (x0 + 0.03, y1 - tl - 0.03, z0 + 0.018), (x0 + 0.03, y0 + bl + 0.03, z0 + 0.018)]
    n = len(P)
    for i in range(n):
        j = (i + 1) % n
        # pah seridi (dis P -> ic I)
        m.quad(P[i], P[j], I[j], I[i], cell, cols=[C(0.82), C(0.82), C(0.95), C(0.95)], uvs=[(0.02 + 0.1 * i / n, 0.02), (0.02 + 0.1 * (i + 1) / n, 0.02), (0.02 + 0.1 * (i + 1) / n, 0.12), (0.02 + 0.1 * i / n, 0.12)])
        # yan (derz) yuzu: P'den arkaya z0-0.06
        a0 = (P[i][0], P[i][1], z0 - 0.05); a1 = (P[j][0], P[j][1], z0 - 0.05)
        m.quad(a0, a1, P[j], P[i], (4, 7), cols=[(0.42, 0.44, 0.50)] * 4, uvs=[(0.2, 0.2), (0.4, 0.2), (0.4, 0.4), (0.2, 0.4)])
    for k in range(1, n - 1):
        m.tri(I[0], I[k], I[k + 1], auv(cell, 0.2 + 0.6 * k / n, 0.25), auv(cell, 0.2 + 0.6 * (k + 1) / n, 0.25), auv(cell, 0.2 + 0.6 * (k + 1) / n, 0.8),
               col=(C(0.95), C(1.02), C(1.02)))


def crack(m, x, y0, y1, z, rng, w=0.04):
    """Blok on yuzunde kirik/catlak izi (koyu ince serit)."""
    pts = []
    y = rng.uniform(y0, y0 + max(0.01, (y1 - y0) * 0.4)); xc = x + rng.uniform(-0.12, 0.12)
    pts.append((xc, y))
    for i in range(rng.randint(3, 5)):
        xc += rng.uniform(-0.17, 0.17); y += rng.uniform(0.06, 0.15)
        if y > y1: break
        pts.append((xc, y))
    for (xa, ya), (xb, yb) in zip(pts[:-1], pts[1:]):
        dx, dy = xb - xa, yb - ya; ln = math.hypot(dx, dy) + 1e-9
        nx, ny = -dy / ln * w * 0.5, dx / ln * w * 0.5
        m.quad((xa - nx, ya - ny, z), (xb - nx, yb - ny, z), (xb + nx, yb + ny, z), (xa + nx, ya + ny, z), NICHE_DD,
               cols=[(0.5, 0.52, 0.6)] * 4, uvs=[(0.2, 0.2)] * 4)


def cavity(m, x0, x1, y0, y1, rng, depth=0.12, zf=0.09):
    """Eksik blok oyugu: koyu ic panel + ic yuzler."""
    zb2 = -depth; c = (0.50, 0.52, 0.62); hi = (0.85, 0.86, 0.95)
    m.quad((x0, y0, zb2), (x1, y0, zb2), (x1, y1, zb2), (x0, y1, zb2), NICHE_D, cols=[c] * 4, uvs=[(0.05, 0.05), (0.95, 0.05), (0.95, 0.95), (0.05, 0.95)])
    m.quad((x0, y0, zf), (x1, y0, zf), (x1, y0, zb2), (x0, y0, zb2), NICHE_D, cols=[hi, hi, c, c], uvs=[(0.1, 0.1), (0.9, 0.1), (0.9, 0.5), (0.1, 0.5)])
    m.quad((x1, y1, zf), (x0, y1, zf), (x0, y1, zb2), (x1, y1, zb2), NICHE_D, cols=[hi, hi, c, c], uvs=[(0.1, 0.1), (0.9, 0.1), (0.9, 0.5), (0.1, 0.5)])
    m.quad((x1, y0, zf), (x1, y1, zf), (x1, y1, zb2), (x1, y0, zb2), NICHE_D, cols=[hi, hi, c, c], uvs=[(0.1, 0.1), (0.9, 0.1), (0.9, 0.5), (0.1, 0.5)])
    m.quad((x0, y1, zf), (x0, y0, zf), (x0, y0, zb2), (x0, y1, zb2), NICHE_D, cols=[hi, hi, c, c], uvs=[(0.1, 0.1), (0.9, 0.1), (0.9, 0.5), (0.1, 0.5)])


def field_v3(m, xa, xb, ya, yb, rng, excl_fn, ymax_fn=None, p=None):
    p = p or {}
    tall_prob = p.get('tall', 0.11); gap_prob = p.get('gap', 0.12); miss_prob = p.get('miss', 0.035)
    crack_prob = p.get('crack', 0.13); chip_prob = p.get('chip', 0.22)
    wave = rng.uniform(0, 6.28); wamp = rng.uniform(0.06, 0.16); wlen = rng.uniform(1.5, 2.6)
    def hits(bx0, bx1, ya_, yb_):
        for k in range(5):
            yy = ya_ + (yb_ - ya_) * (k + 0.5) / 5.0
            for (ea, eb) in excl_fn(yy - 0.02, yy + 0.02):
                if not (bx1 < ea or bx0 > eb): return True
        return False
    y = ya; carry = []; nblk = 0
    while y < yb - 0.2:
        h = rng.uniform(0.28, 0.75) * (1.0 + wamp * math.sin(y / wlen * 6.28 + wave))
        h = min(max(h, 0.26), 0.80)
        if y + h > yb - 0.18: h = yb - y
        y0 = y; y1 = y + h
        newcarry = [c for c in carry if c[3] > y0 + 0.12]
        occ = [(c[0], c[1]) for c in newcarry]
        ex = excl_fn(y0, y1) + occ
        for a, b in _sub([(xa, xb)], ex):
            x = a
            if gap_prob and b - a > 1.2 and rng.random() < gap_prob * 0.6:
                x = a + rng.uniform(0.35, 0.8)          # sira ortada boslukla baslar
            while x < b - 0.08:
                L = rng.uniform(0.5, 2.0)
                if b - (x + L) < 0.42: L = b - x
                bx0, bx1 = x, min(x + L, b)
                if gap_prob and b - bx1 > 0.6 and rng.random() < gap_prob * 0.55:
                    x += rng.uniform(0.25, 0.6)         # sira kesilir: kisa bosluk + yeni blok
                    continue
                derz = rng.uniform(0.025, 0.06)
                bx0 += derz * 0.5; bx1 -= derz * 0.5
                tall = (rng.random() < tall_prob and (y1 + 0.34 < yb) and (bx1 - bx0) < 1.25)
                hh = h + (rng.uniform(0.32, 0.62) if tall else 0.0)
                jy0 = rng.uniform(-0.028, 0.028) if y0 > ya + 0.06 else 0.0
                jy1 = rng.uniform(-0.032, 0.032)
                yy0 = y0 + 0.02 + jy0; yy1 = y0 + hh - 0.02 + jy1
                if tall: yy1 = min(yy1, yb - 0.02)
                if ymax_fn: yy1 = min(yy1, ymax_fn((bx0 + bx1) / 2))
                if yy1 - yy0 > 0.14 and not hits(bx0, bx1, yy0, yy1):
                    k, t = _tone_v3(rng, yy0 - ya, yb - ya)
                    if rng.random() < miss_prob and (yy1 - yy0) < 0.85:
                        cavity(m, bx0, bx1, yy0, yy1, rng)
                    else:
                        cell = rng.choice(CELLS_BY[k])
                        if (yy0 - ya) < 1.3 and rng.random() < 0.10: cell = rng.choice([MOSS, MOSS_D])
                        zf = rng.uniform(0.10, 0.18)
                        tilt = (rng.uniform(-0.04, 0.04), rng.uniform(-0.035, 0.035))
                        cuts = [rng.uniform(0.022, 0.05) for _ in range(4)]
                        if rng.random() < chip_prob:
                            ci = rng.randrange(4)
                            cuts[ci] = rng.uniform(0.09, max(0.10, min(0.22, (yy1 - yy0) * 0.45, (bx1 - bx0) * 0.45)))
                        block_v3(m, bx0, bx1, yy0, yy1, zf, cell, t, rng, cuts=cuts, top_ao=1.02, bot_ao=rng.uniform(0.56, 0.70), tilt=tilt)
                        if rng.random() < crack_prob:
                            crack(m, (bx0 + bx1) / 2, yy0 + 0.05, yy1 - 0.04, zf + 0.03, rng)
                        if rng.random() < p.get('slab', 0.22) and (bx1 - bx0) > 0.45 and (yy1 - yy0) > 0.3:
                            # blok onune ince cikik plaka (katman)
                            ks = rng.choice(['cool', 'light', 'dark']); cs = rng.choice(CELLS_BY[ks])
                            sx0 = bx0 + rng.uniform(0.0, 0.12); sx1 = bx1 - rng.uniform(0.0, 0.12)
                            sy0 = yy0 + rng.uniform(0.0, 0.06); sy1 = yy1 - rng.uniform(0.0, 0.06)
                            if sx1 - sx0 > 0.3 and sy1 - sy0 > 0.2:
                                slab(m, sx0, sx1, sy0, sy1, zf, cs, np.array(TONES[ks]) * rng.uniform(0.86, 1.05), rng, zf_front=zf + 0.035, thick=rng.uniform(0.035, 0.06))
                    nblk += 1
                    if tall: newcarry.append((bx0 - 0.03, bx1 + 0.03, yy0, yy1))
                x += L + derz + rng.uniform(0.0, 0.02)
        carry = newcarry
        y = y1 + 0.02
    return nblk


def plinth_v3(m, pl, rng, excl):
    for a, b in _sub([(-2.0, 2.0)], excl):
        x = a
        while x < b - 0.05:
            L = rng.uniform(0.6, 1.5)
            if b - (x + L) < 0.4: L = b - x
            k = rng.choice(['cool', 'dark', 'cool', 'light'])
            cell = rng.choice(CELLS_BY[k]); t = np.array(TONES[k]) * rng.uniform(0.9, 1.05)
            if rng.random() < 0.28: t = t * np.array([0.78, 0.96, 0.70])
            hh = pl + rng.uniform(-0.03, 0.04); zf = rng.uniform(0.20, 0.27)
            if rng.random() < 0.09:
                cavity(m, x + 0.03, x + L - 0.03, 0.0, hh, rng, depth=0.12)
            else:
                block_v3(m, x + 0.025, x + L - 0.025, 0.0, hh, zf, cell, t, rng, cuts=[rng.uniform(0.025, 0.06) for _ in range(4)],
                         top_ao=1.06, bot_ao=0.55, tilt=(rng.uniform(-0.03, 0.03), 0), side_shade=0.75)
                if rng.random() < 0.22: crack(m, x + L / 2, 0.04, hh - 0.04, zf + 0.03, rng)
                m.quad((x + 0.025, hh, zf + 0.03), (x + L - 0.025, hh, zf + 0.03), (x + L - 0.025, hh, 0.05), (x + 0.025, hh, 0.05), cell,
                       cols=[(0.95, 0.97, 1.0)] * 4, uvs=[(0.1, 0.1), (0.9, 0.1), (0.9, 0.2), (0.1, 0.2)])
            x += L


def pilaster_v3(m, px, pw, cy, pl, rng, broken=False):
    block_v3(m, px - pw / 2 - 0.14, px + pw / 2 + 0.14, 0.0, pl * 0.58, 0.36, STONE_DARK[3], np.array(TONES['dark']), rng,
             cuts=(0.04, 0.05, 0.03, 0.04), top_ao=1.05, bot_ao=0.60, tilt=(rng.uniform(-0.04, 0.04), 0), side_shade=0.75)
    block_v3(m, px - pw / 2 - 0.09, px + pw / 2 + 0.09, pl * 0.58, pl + 0.04, 0.32, STONE_COOL[0], np.array(TONES['cool']), rng,
             cuts=(0.03, 0.03, 0.05, 0.03), top_ao=1.05, bot_ao=0.68, side_shade=0.75)
    y = pl + 0.10; top = cy - 0.48
    if broken: top = pl + (cy - pl) * 0.60
    while y < top - 0.1:
        h = rng.uniform(0.5, 0.85)
        if y + h > top - 0.1: h = top - y
        k = rng.choice(['cool', 'cool', 'light', 'dark']); cell = rng.choice(CELLS_BY[k])
        yy1 = y + h - 0.04
        if broken and yy1 > top - 0.28: yy1 -= rng.uniform(0.0, 0.24)
        zf = 0.25 + rng.uniform(-0.02, 0.03)
        block_v3(m, px - pw / 2 + rng.uniform(-0.025, 0.025), px + pw / 2 + rng.uniform(-0.025, 0.025), y, yy1, zf, cell,
                 np.array(TONES[k]) * rng.uniform(0.9, 1.08), rng, cuts=[rng.uniform(0.025, 0.07) for _ in range(4)],
                 top_ao=1.04, bot_ao=0.62, tilt=(rng.uniform(-0.05, 0.05), rng.uniform(-0.03, 0.03)), side_cell=STONE_DARK[1], side_shade=0.8)
        if rng.random() < 0.22: crack(m, px, y + 0.05, yy1 - 0.03, zf + 0.03, rng, w=0.03)
        y += h
    if not broken:
        block_v3(m, px - pw / 2 - 0.07, px + pw / 2 + 0.07, top, top + 0.22, 0.30, STONE_LIGHT[0], np.array(TONES['light']), rng,
                 cuts=(0.03, 0.04, 0.04, 0.03), top_ao=1.05, bot_ao=0.66, side_cell=STONE_DARK[1], side_shade=0.8)
        block_v3(m, px - pw / 2 - 0.16, px + pw / 2 + 0.16, top + 0.22, cy, 0.35, STONE_COOL[2], np.array(TONES['cool']), rng,
                 cuts=(0.04, 0.03, 0.04, 0.04), top_ao=1.06, bot_ao=0.68, side_cell=STONE_DARK[1], side_shade=0.8)
    else:
        # kirik pilastir tepesi: egik devrik tas
        tmp = WMesh('p'); k = rng.choice(['cool', 'dark'])
        block_v3(tmp, -pw * 0.45, pw * 0.45, 0, 0.34, 0.0, rng.choice(CELLS_BY[k]), np.array(TONES[k]) * 0.95, rng, cuts=(0.05, 0.1, 0.12, 0.03), side_cell=STONE_DARK[1], side_shade=0.8)
        M = trans(px + rng.uniform(-0.06, 0.06), top - 0.02, 0.30) @ rot_z(rng.uniform(-0.45, 0.45)) @ rot_y(rng.uniform(-0.2, 0.2))
        STT._merge(m, STT._xf(tmp, M))


def corbels_v3(m, cy, rng, skip_x=(), xmax=1.78):
    xs = []; x = -1.75 + rng.uniform(0, 0.3)
    while x < min(1.78, xmax):
        xs.append(x); x += rng.uniform(0.5, 1.15)
    for x in xs:
        if any(abs(x - s) < 0.5 for s in skip_x): continue
        if rng.random() < 0.15: continue
        w = rng.uniform(0.09, 0.14); h = rng.uniform(0.36, 0.5); z1 = rng.uniform(0.16, 0.24)
        MW.stone_block(m, x - w, x + w, cy - h, cy - 0.2, z1, STONE_DARK[2], np.array(TONES['dark']) * rng.uniform(0.9, 1.05), rng, bevel=0.025, side_shade=0.7)
        MW.stone_block(m, x - w * 1.4, x + w * 1.4, cy - 0.2, cy, z1 + 0.09, STONE_COOL[3], np.array(TONES['cool']) * rng.uniform(0.9, 1.05), rng, bevel=0.03, side_shade=0.7)
        m.quad((x - w, cy - h, BACK), (x + w, cy - h, BACK), (x + w, cy - h, z1), (x - w, cy - h, z1), STONE_DARK[0], cols=[(0.45, 0.47, 0.52)] * 4, uvs=[(0.1, 0.1), (0.3, 0.1), (0.3, 0.2), (0.1, 0.2)])


def cornice_v3(m, cy, rng, breaks=()):
    bands = [(cy, cy + 0.15, 0.20, 0.26, 'cool', 0.14), (cy + 0.15, cy + 0.30, 0.33, 0.42, 'light', 0.20), (cy + 0.30, cy + 0.42, 0.25, 0.33, 'cool', 0.34)]
    for bi, (a, b, z0, z1, tn, zp) in enumerate(bands):
        x = -2.0
        while x < 2.0 - 0.1:
            L = rng.uniform(0.5, 1.25)
            if 2.0 - (x + L) < 0.4: L = 2.0 - x
            xa, xb_ = x, min(x + L, 2.0)
            x += L + rng.uniform(0.02, 0.04)
            mid = (xa + xb_) / 2
            if any(s0 <= mid <= s1 for s0, s1 in breaks): continue
            k = 'light' if rng.random() < 0.5 else tn
            cell = rng.choice(CELLS_BY[k]); tone = np.array(TONES[k]) * rng.uniform(0.93, 1.06)
            zf = rng.uniform(z0, z1); jy = rng.uniform(-0.018, 0.018)
            block_v3(m, xa + 0.02, xb_ - 0.02, a + jy + 0.02, b + jy * 0.5, zf, cell, tone, rng, cuts=(0.03, 0.03, 0.025, 0.025), top_ao=1.06, bot_ao=0.70, tilt=(rng.uniform(-0.03, 0.03), 0))
            m.quad((xa + 0.02, a + jy + 0.02, zp), (xb_ - 0.02, a + jy + 0.02, zp), (xb_ - 0.02, a + jy + 0.02, zf), (xa + 0.02, a + jy + 0.02, zf), STONE_DARK[1],
                   cols=[(0.55, 0.57, 0.64)] * 4, uvs=[(0.05, 0.05), (0.95, 0.05), (0.95, 0.25), (0.05, 0.25)])


def merlons_v3(m, xa, xb, y_base, y_top, rng, skip=()):
    x = xa + rng.uniform(0.0, 0.25)
    while x < xb - 0.22:
        w = rng.uniform(0.34, 0.62)
        if x + w > xb: w = xb - x
        gap = rng.uniform(0.2, 0.42)
        if any(not (x + w < s0 or x > s1) for s0, s1 in skip):
            x += w + gap; continue
        hmax = y_top - y_base
        h = rng.uniform(0.55, 1.0) * hmax
        if rng.random() < 0.3: h = min(h, rng.uniform(0.3, 0.55) * hmax)   # kirik alcak mazgal
        yt = y_base + h
        k = rng.choice(['cool', 'cool', 'dark', 'light']); cell = rng.choice(CELLS_BY[k])
        tone = np.array(TONES[k]) * rng.uniform(0.88, 1.05)
        zf = rng.uniform(0.08, 0.17)
        block_v3(m, x + 0.012, x + w - 0.012, y_base - 0.02, yt, zf, cell, tone, rng, cuts=(0.03, 0.03, rng.uniform(0.03, 0.14), rng.uniform(0.03, 0.14)),
                 top_ao=1.05, bot_ao=0.72, tilt=(rng.uniform(-0.04, 0.04), rng.uniform(-0.06, 0.06)))
        if rng.random() < 0.3: crack(m, x + w / 2, y_base + 0.05, yt - 0.05, zf + 0.03, rng, w=0.03)
        x += w + gap


def rubble_v3(m, rng, cx, spread, n, z=0.5):
    for i in range(n):
        sx = rng.uniform(0.14, 0.5) * (1.0 if rng.random() < 0.75 else 1.45)
        sy = sx * rng.uniform(0.45, 0.9); sz = sx * rng.uniform(0.7, 1.2)
        k = rng.choice(['cool', 'dark', 'dark', 'warm', 'cool'])
        tmp = WMesh('r')
        box(tmp, -sx / 2, sx / 2, 0, sy, -sz / 2, sz / 2, cell=rng.choice(CELLS_BY[k]), jitter=0.13, rng=rng,
            cols=[tuple(np.array(TONES[k]) * rng.uniform(0.8, 1.0))] * 4, cell_top=rng.choice(CELLS_BY['light']))
        M = trans(cx + rng.uniform(-spread, spread), rng.uniform(0, 0.14) if i > 2 else 0.0, z + rng.uniform(0.0, 0.45)) @ rot_y(rng.uniform(-1.2, 1.2)) @ rot_z(rng.uniform(-0.45, 0.45)) @ rot_x(rng.uniform(-0.3, 0.3))
        STT._merge(m, STT._xf(tmp, M))


def leaning_column(m, rng, x, lean, tilt, length=1.0):
    r = rng.uniform(0.17, 0.22)
    z0 = 1.0; z1 = 0.30
    x1 = x + lean * 0.25
    y1 = r + (z0 - z1) * math.tan(tilt) * 0.9 + 0.1
    cell = rng.choice([STONE_COOL[0], STONE_COOL[4], STONE_LIGHT[0]])
    tube(m, [(x, r, z0), ((x + x1) / 2 + rng.uniform(-0.03, 0.03), (r + y1) / 2, (z0 + z1) / 2), (x1, y1, z1)], [r * 1.08, r, r * 0.92], cell=cell, sides=9, cap=True, shade=0.95)
    # ikinci kisa parca yerde
    tmp = WMesh('c')
    tube(tmp, [(0, 0, -0.3), (0, 0, 0.3)], [r * 0.95, r * 0.9], cell=rng.choice(CELLS_BY['cool']), sides=9, cap=True, shade=0.9)
    M = trans(x + lean * rng.uniform(0.45, 0.75), r * 0.9, z0 + rng.uniform(0.25, 0.5)) @ rot_y(rng.uniform(0.6, 1.4)) @ rot_z(rng.uniform(-0.1, 0.1))
    STT._merge(m, STT._xf(tmp, M))


def moss_clumps(m, rng, n=4, xr=(-1.6, 1.6), zr=(0.3, 0.8)):
    for i in range(n):
        x = rng.uniform(*xr); z = rng.uniform(*zr)
        ellipsoid(m, (x, 0.02, z), rng.uniform(0.16, 0.3), rng.choice([MOSS_D, MOSS]), nu=8, nv=4, shade=rng.uniform(0.62, 0.8), sx=rng.uniform(1.2, 1.9), sy=rng.uniform(0.32, 0.5), sz=rng.uniform(0.8, 1.2))


# ------------------------------------------------------------------ varyant tarifi
def spec_v3(variant, H, seed):
    big = H > 6
    cy = H - (1.15 if big else 0.85)
    pl = 0.42 if big else 0.30
    rng = random.Random('spec3:%s:%d:%.1f' % (variant, seed, H))
    S = dict(cy=cy, pl=pl, pil=[], opens=[], medal=None, garg=None, ivy=None, cut=None, ret=False, corbels=True,
             rubble=None, col=None, breaks=[], merlon_skip=[], moss=3)
    v = 'hero' if variant == 'hero' else variant
    # asimetrik pilastirler (duz varyantta da duzenli degil)
    if v in ('hero', 'plain', 'pilastered', 'niche', 'window'):
        S['pil'] = [(rng.uniform(-1.75, -1.35), rng.uniform(0.44, 0.62), rng.random() < 0.2),
                    (rng.uniform(1.5, 1.8), rng.uniform(0.30, 0.46), rng.random() < 0.65)]
    if v == 'hero':
        sill = pl + (0.50 if big else 0.34)
        hw = 0.56 if big else 0.44
        ncx = rng.uniform(-0.12, 0.18)
        S['opens'] = [dict(kind='niche', cx=ncx, hw=hw, sill=sill, ys=(3.3 if big else 1.95) + rng.uniform(-0.25, 0.3),
                           d=0.62 if big else 0.55, statue=(STATUE_KINDS[seed % len(STATUE_KINDS)], 0.74 if big else 0.66, -0.10 if big else 0.0)),
                      dict(kind='niche', cx=ncx + rng.uniform(1.0, 1.22), hw=(0.25 if big else 0.21), sill=sill + rng.uniform(0.15, 0.45),
                           ys=(2.2 if big else 1.62) + rng.uniform(-0.2, 0.3), d=0.42, statue=None)]
        S['medal'] = (ncx + rng.uniform(0.15, 0.95), cy - (2.0 if big else 1.5) + rng.uniform(-0.35, 0.35))
        S['garg'] = (rng.choice([-1.0, 1.05]) + rng.uniform(-0.2, 0.2), rng.uniform(0.82, 0.95))
        bx = rng.uniform(-1.7, 1.7); S['breaks'] = [(bx - rng.uniform(0.22, 0.45), bx + rng.uniform(0.22, 0.45))]
        side = rng.choice([-1, 1])
        S['rubble'] = (side * rng.uniform(1.0, 1.35), rng.uniform(0.55, 0.85), rng.randint(8, 12))
        S['col'] = (-side * rng.uniform(0.75, 1.25), rng.choice([-1, 1]), rng.uniform(0.35, 0.6))
        S['ivy'] = (rng.uniform(-1.58, -1.42), 1.05)
        S['moss'] = 5
    elif v == 'plain':
        bx = rng.uniform(-1.3, 1.3); w_ = rng.uniform(0.25, 0.45)
        S['breaks'] = [(bx - w_, bx + w_)]
        side = rng.choice([-1, 1]); S['rubble'] = (side * rng.uniform(1.1, 1.4), rng.uniform(0.5, 0.8), rng.randint(5, 9))
        S['ivy'] = (rng.uniform(0.5, 1.3) * rng.choice([-1, 1]), rng.uniform(0.55, 0.9))
        S['col'] = (-side * rng.uniform(0.6, 1.3), rng.choice([-1, 1]), rng.uniform(0.3, 0.55)) if rng.random() < 0.6 else None
    elif v == 'pilastered':
        S['pil'] = [(rng.uniform(-1.6, -1.1), rng.uniform(0.5, 0.68), rng.random() < 0.25),
                    (rng.uniform(1.25, 1.8), rng.uniform(0.42, 0.6), rng.random() < 0.4)]
        S['medal'] = (rng.uniform(-0.6, 0.6), cy - (2.0 if big else 1.45) + rng.uniform(-0.3, 0.3))
        bx = rng.uniform(-1.6, 1.6); S['breaks'] = [(bx - 0.35, bx + 0.35)]
        side = rng.choice([-1, 1]); S['rubble'] = (side * rng.uniform(1.0, 1.4), rng.uniform(0.4, 0.7), rng.randint(4, 8))
        S['ivy'] = (rng.uniform(-1.6, 1.6), rng.uniform(0.6, 0.95))
    elif v == 'niche':
        S['pil'] = [(rng.uniform(-1.72, -1.3), rng.uniform(0.46, 0.6), rng.random() < 0.25),
                    (rng.uniform(1.45, 1.8), rng.uniform(0.32, 0.48), rng.random() < 0.55)]
        sill = pl + (0.48 if big else 0.32); hw = (0.52 if big else 0.42)
        ncx = rng.uniform(-0.3, 0.3)
        S['opens'] = [dict(kind='niche', cx=ncx, hw=hw, sill=sill, ys=(3.15 if big else 1.92) + rng.uniform(-0.2, 0.25),
                           d=0.62 if big else 0.55, statue=(STATUE_KINDS[seed % len(STATUE_KINDS)], 0.74 if big else 0.66, -0.10 if big else 0.0))]
        if rng.random() < 0.5:
            S['opens'].append(dict(kind='niche', cx=ncx + rng.choice([-1, 1]) * rng.uniform(0.95, 1.15), hw=(0.22 if big else 0.19),
                                   sill=sill + rng.uniform(0.1, 0.4), ys=(2.0 if big else 1.5) + rng.uniform(-0.15, 0.2), d=0.4, statue=None))
        S['medal'] = (ncx + rng.choice([-1, 1]) * rng.uniform(0.3, 0.9), cy - (2.0 if big else 1.45) + rng.uniform(-0.3, 0.3))
        bx = rng.uniform(-1.6, 1.6); S['breaks'] = [(bx - 0.3, bx + 0.3)]
        S['rubble'] = (rng.choice([-1, 1]) * rng.uniform(1.0, 1.35), rng.uniform(0.4, 0.7), rng.randint(4, 8))
        S['ivy'] = (rng.uniform(-1.6, 1.6), rng.uniform(0.55, 0.9))
    elif v == 'window':
        S['pil'] = [(rng.uniform(-1.7, -1.3), rng.uniform(0.46, 0.6), rng.random() < 0.2),
                    (rng.uniform(1.45, 1.8), rng.uniform(0.34, 0.48), rng.random() < 0.5)]
        whw = 0.50 if big else 0.38
        S['opens'] = [dict(kind='window', cx=rng.uniform(-0.2, 0.2), hw=whw, sill=(3.5 if big else pl + 0.62),
                           ys=(5.5 if big else cy - 2 * whw - 0.38) + rng.uniform(-0.2, 0.2), d=0.55)]
        bx = rng.uniform(-1.6, 1.6); S['breaks'] = [(bx - 0.3, bx + 0.3)]
        side = rng.choice([-1, 1]); S['rubble'] = (side * rng.uniform(1.0, 1.35), rng.uniform(0.4, 0.7), rng.randint(4, 8))
        S['ivy'] = (rng.uniform(-1.6, 1.6), rng.uniform(0.55, 0.9))
    elif v == 'portal':
        S['pil'] = [(rng.uniform(-1.78, -1.45), rng.uniform(0.44, 0.56), False), (rng.uniform(1.5, 1.8), rng.uniform(0.36, 0.5), rng.random() < 0.4)]
        S['corbels'] = False
        phw = 0.82 if big else 0.70
        pys = rng.uniform(3.1, 4.5) if big else cy - 2 * phw - 0.42 + rng.uniform(-0.08, 0.08)
        S['opens'] = [dict(kind='portal', cx=rng.uniform(-0.18, 0.18), hw=phw, sill=0.0, ys=pys, d=0.9)]
        S['rubble'] = (rng.choice([-1, 1]) * rng.uniform(0.95, 1.3), rng.uniform(0.35, 0.6), rng.randint(4, 7))
        S['ivy'] = (rng.choice([-1, 1]) * rng.uniform(1.1, 1.4), rng.uniform(0.5, 0.8))
    elif v == 'broken':
        S['pil'] = [(rng.uniform(-1.6, -1.2), rng.uniform(0.46, 0.6), False)]
        S['ivy'] = (rng.uniform(-1.5, -1.1), 1.0)
        xc = rng.uniform(-0.35, 0.15)
        S['cut'] = (xc, rng.uniform(0.9, 1.3) * (1.0 if big else 0.8))
        S['breaks'] = [(xc, 2.2)]; S['merlon_skip'] = [(xc - 0.15, 2.2)]
        S['rubble'] = (rng.uniform(0.7, 1.1), rng.uniform(0.9, 1.3), rng.randint(10, 14))
        S['opens'] = [dict(kind='niche', cx=rng.uniform(-0.75, -0.4), hw=(0.40 if big else 0.34), sill=pl + (0.42 if big else 0.3),
                           ys=(2.5 if big else 1.66) + rng.uniform(-0.2, 0.2), d=0.5, statue=None)]
        S['col'] = (rng.uniform(0.3, 0.9), rng.choice([-1, 1]), rng.uniform(0.35, 0.6))
        S['medal'] = None
        S['corbels'] = False
    elif v == 'arcade':
        S['pil'] = [(rng.uniform(-1.85, -1.6), rng.uniform(0.52, 0.66), False), (rng.uniform(1.55, 1.82), rng.uniform(0.5, 0.62), rng.random() < 0.3)]
        S['medal'] = (rng.uniform(-0.5, 0.5), cy - (2.0 if big else 1.45) + rng.uniform(-0.3, 0.3))
        bx = rng.uniform(-1.4, 1.4); S['breaks'] = [(bx - 0.3, bx + 0.3)]
        side = rng.choice([-1, 1]); S['rubble'] = (side * rng.uniform(0.9, 1.3), rng.uniform(0.4, 0.7), rng.randint(4, 7))
        S['ivy'] = (rng.uniform(-1.4, 1.4), rng.uniform(0.55, 0.9))
    elif v == 'corner':
        S['ret'] = True; S['corbels'] = False
        bx = rng.uniform(-1.4, 1.4); S['breaks'] = [(bx - 0.3, bx + 0.3)]
        S['rubble'] = (rng.uniform(-1.2, 1.2), rng.uniform(0.4, 0.7), rng.randint(4, 7))
    if S['ivy']:
        w_ = S['ivy'][1]
        def bad(x):
            for op in S['opens']:
                if x + w_ * 0.3 > op['cx'] - op['hw'] - 0.3 and x - w_ * 0.3 < op['cx'] + op['hw'] + 0.3: return True
            for px, pw, _b in S['pil']:
                if abs(x - px) < pw / 2 + w_ * 0.3: return True
            return False
        x = S['ivy'][0]
        if bad(x):
            x = None
            for c in (1.45, -1.45, 1.25, -1.25, 1.6, -1.6, 0.95, -0.95):
                if not bad(c): x = c; break
        S['ivy'] = (x, w_) if x is not None else None
    if S['medal']:
        mx, my = S['medal']
        hit = False
        for op in S['opens']:
            if abs(mx - op['cx']) < op['hw'] + 0.62 and op['sill'] - 0.3 < my < op['ys'] + 2 * op['hw'] + 0.62: hit = True
        if hit:
            if big:
                top = max(op['ys'] + 2 * op['hw'] for op in S['opens'])
                ny = min(cy - 0.62, max(my, top + 0.72))
                S['medal'] = (mx, ny)
            else:
                S['medal'] = None
    return S


def opening_excl(op, y0, y1):
    ym = (y0 + y1) / 2
    if y1 <= op['sill'] - 0.2: return []
    if op['kind'] == 'portal' and y1 <= op['ys'] + 0.05:
        return [(op['cx'] - op['hw'] - 0.34, op['cx'] + op['hw'] + 0.34)]
    R = 2 * op['hw']; dy = ym - op['ys']
    if dy < 0: w = op['hw']
    elif dy < R - 0.02: w = math.sqrt(max(0.0, R * R - dy * dy)) - op['hw']
    else: w = None
    if w is None or w <= -0.2: return []
    w = max(w, 0.0)
    return [(op['cx'] - w - 0.34, op['cx'] + w + 0.34)]


def build_bay_v3(variant, seed=0, H=9.5, half=2.0):
    rng = random.Random('v3:%s:%d:%.1f' % (variant, seed, H))
    S = spec_v3(variant, H, seed)
    m = WMesh('bay3_%s_s%d' % (variant, seed))
    cy, pl = S['cy'], S['pl']
    opens = S['opens']
    ptop = cy + 0.42
    # --- harç paneli (aciklik varsa arkasinda)
    zp = -(max(op['d'] for op in opens) + 0.04) if opens else BACK
    ymax_fn = None
    if S['cut']:
        xc, sl = S['cut']
        ymax_fn = lambda x: (cy - 0.1) if x < xc else max(pl + 0.9, (cy - 0.1) - sl * (x - xc))
    for i in range(4):
        x0 = -half + 2 * half * i / 4; x1 = -half + 2 * half * (i + 1) / 4
        y0p = min(ptop, ymax_fn(x0)) if ymax_fn else ptop; y1p = min(ptop, ymax_fn(x1)) if ymax_fn else ptop
        m.quad((x0, 0, zp), (x1, 0, zp), (x1, y1p, zp), (x0, y0p, zp), MORTAR, cols=[(0.95, 0.95, 0.98)] * 4, uvs=[(0.05, 0.05), (0.95, 0.05), (0.95, 0.95), (0.05, 0.95)])
    def excl_fn(y0, y1):
        ex = [(px - pw / 2 - 0.14, px + pw / 2 + 0.14) for px, pw, _b in S['pil'] if (not _b) or y0 < pl + (cy - pl) * 0.60 - 0.05]
        for op in opens: ex += opening_excl(op, y0, y1)
        return ex
    # --- govde
    field_v3(m, -half, half, pl + 0.03, cy, rng, excl_fn, ymax_fn)
    # --- supurgelik
    plinth_v3(m, pl, rng, [(px - pw / 2 - 0.16, px + pw / 2 + 0.16) for px, pw, _b in S['pil']] + [(op['cx'] - op['hw'] - 0.34, op['cx'] + op['hw'] + 0.34) for op in opens if op['kind'] == 'portal'])
    # --- pilastirler
    for px, pw, brk in S['pil']:
        pilaster_v3(m, px, pw, cy, pl, rng, broken=brk)
    # --- acikliklar
    for op in opens:
        MW.build_opening(m, op, rng, zf_wall=0.12)
    # --- konsol + kornis + mazgal
    if S['corbels']:
        sk = [px for px, pw, _b in S['pil']]
        corbels_v3(m, cy, rng, skip_x=sk, xmax=(S['cut'][0] - 0.12) if S['cut'] else 1.78)
    cornice_v3(m, cy, rng, S['breaks'])
    merlons_v3(m, -half, half, ptop, H, rng, S['merlon_skip'])
    # --- madalyon, gargoyle
    if S['medal']:
        src = STT.medallion(seed=seed + 6, R=0.54)
        STT._merge(m, STT._xf(src, trans(S['medal'][0], S['medal'][1], 0.14)))
    if S['garg']:
        src = STT.gargoyle(seed=seed + 4)
        M = trans(S['garg'][0], ptop - 0.03, 0.24); M[:3, :3] *= S['garg'][1] * 0.85
        STT._merge(m, STT._xf(src, M))
    # --- sarmasik
    if S['ivy']:
        w_, h_ = S['ivy'][1], 3.4
        src = STT.thorn_ivy_wall(seed=seed + 12, width=w_, height=h_)
        STT._merge(m, STT._xf(src, trans(S['ivy'][0] - w_ / 2, 0.0, 0.17)))
    # --- moloz, devrik sutun, yosun
    if S['rubble']:
        cx, spread, n = S['rubble']; rubble_v3(m, rng, cx=cx, spread=spread, n=n)
    if S['col']:
        x, lean, tilt = S['col']; leaning_column(m, rng, x, lean, tilt)
    moss_clumps(m, rng, n=S.get('moss', 3), xr=(-1.6, 1.6))
    # --- kose: dondurulmus ikinci yuz
    if S['ret']:
        sub = build_bay_v3('plain', seed + 7, H, half=1.5)
        M = trans(half - 0.02, 0.0, 0.0) @ rot_y(math.pi / 2) @ trans(0.0, 0.0, -1.5)
        STT._merge(m, STT._xf(sub, M))
    m.name = 'bay3_%s_s%d' % (variant, seed)
    return m


if __name__ == '__main__':
    args = sys.argv[1:]
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'out_v3')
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
        for v in V3_VARIANTS:
            for s in range(3): jobs.append((v, s))
    elif only:
        for tok in only.split(','):
            v, s = tok.split(':'); jobs.append((v, int(s)))
    else:
        for s in range(3): jobs.append(('hero', s))
    sfx = '' if abs(H - 9.5) < 0.01 else ('_%dm' % int(round(H)))
    for v, s in jobs:
        m = build_bay_v3(v, s, H)
        fn = os.path.join(out, 'bay3_%s_s%d%s.obj' % (v, s, sfx))
        m.save(fn, mtl='wall_bay.mtl', usemtl='wall', vc=vc, header='Duvar 3.0 %s seed=%d H=%.1f' % (v, s, H), title='Hexwrath Duvar 3.0 - duzensuz duvar bolmesi (docs/art/geometry/wallgen)')
        mn, mx = m.bounds()
        print('%-28s %5d ucgen  x[%.2f,%.2f] y[%.2f,%.2f] z[%.2f,%.2f]  %d KB' % (os.path.basename(fn), m.count(), mn[0], mx[0], mn[1], mx[1], mn[2], mx[2], os.path.getsize(fn) // 1024))
