#!/usr/bin/env python3
"""Duvar 3.0 yan seti: prop/heykel cesidi + zemin/tavan dosemesi + tonoz/kiris.
Atlas: wall_atlas_v2.png (wall_atlas.py CELLS). Cikti: out_props/<ad>.obj (vertex color'li).
Kullanim: python3 props_v3.py [out_props] [ad,ad,...| -] [--unity DIR]
  --unity DIR: ayni parcalari vertex color'siz 'p3_<ad>.obj' olarak da yazar (Unity Models/WallBaysV3/).
Notlar:
- Zemin dosemeleri 4x4 m, ust yuz y=+0.05 (KayKit floor_tile_large gibi; Unity FloorGrid topY-0.05'e koyar).
- Tavan dosemeleri 4x4 m, alt yuz y=0, kaburgalar -y'ye sarkar: cevrilmeden (identity rot) tavan yuksekligine konur.
- Tonoz kaburgasi x -2..2, ayaklar y=0, tepe +2.2; kiris 4 m x ekseninde.
"""
import math, random, os, sys
import numpy as np
from wmesh import WMesh, auv, cell_rgb, rot_y, rot_x, rot_z, trans, ICE, ICE_D
from prims import box, _col
from winding import lathe, tube, prism, ring as _ring, lathe_at as _lathe_at, jag_top as _wjag_top, orient_out, ellipsoid   # disa bakan normaller
from statues import (_shade, _merge, _xf, ST, ST_L, ST_D, ST_M, ST_W, ST_XD,
                     BRZ, BRZ_D, GOLD, WOOD, WOOD_D, IRON, IRON_L, BONE, BONE_L, RED, RED_L, FIRE, FIRE_D,
                     MOSS, MOSS_D)
from wmesh import MORTAR, MORTAR_D, GLASS_L

# ---------------------------------------------------------------- yardimcilar
def _qup(m, x0, x1, z0, z1, y, cell, cols=None, uvs=None):
    """Yukari bakan (+y) dortgen."""
    m.quad((x0, y, z1), (x1, y, z1), (x1, y, z0), (x0, y, z0), cell, cols=cols, uvs=uvs)


def _qdn(m, x0, x1, z0, z1, y, cell, cols=None, uvs=None):
    """Asagi bakan (-y) dortgen (normal -y; eski sira +y bakiyordu -> tavanlar alttan gorunmuyordu)."""
    m.quad((x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1), cell, cols=cols, uvs=uvs)


def _shade_cols(cell, shade, n=4):
    return [_col(cell, shade, 0.5)] * n


def _jag_top(m, cx, cz, y, r, rng, cell, hmin=0.06, hmax=0.36, n=10, tilt=0.0):
    """Lathe govdenin ustunu duzensiz kirik halka ile kapatir (disaridan CCW)."""
    ring = []
    for i in range(n):
        a = 2 * math.pi * i / n
        ring.append(np.array([cx + math.cos(a) * r, y, cz + math.sin(a) * r]))
    peaks = []
    for i in range(n):
        a = 2 * math.pi * (i + 0.5) / n
        rr = r * rng.uniform(0.55, 0.95)
        h = rng.uniform(hmin, hmax) + (rng.uniform(0.0, 0.25) if rng.random() < 0.3 else 0.0)
        peaks.append(np.array([cx + math.cos(a) * rr + tilt, y + h, cz + math.sin(a) * rr]))
    c = np.array([cx, y + rng.uniform(0.02, 0.08), cz])
    for i in range(n):
        j = (i + 1) % n
        cc = _col(cell, rng.uniform(0.85, 1.0), 0.7)
        m.tri(ring[i], ring[j], peaks[i], auv(cell, .2, .2), auv(cell, .6, .2), auv(cell, .4, .8), col=(cc, cc, cc))
        cc2 = _col(cell, rng.uniform(0.95, 1.1), 0.9)
        m.tri(ring[j], peaks[j], peaks[i], auv(cell, .6, .2), auv(cell, .8, .8), auv(cell, .4, .8), col=(cc2, cc2, cc2))
        m.tri(peaks[i], peaks[j], c, auv(cell, .4, .8), auv(cell, .8, .8), auv(cell, .5, .95), col=(cc2, cc2, cc2))


def _annulus_up(m, r_in, r_out, y, cell, n=10, shade=1.0, phase=0.0):
    """Yatay halka, normali +y (yukaridan gorunur). phase: lathe ile ayni kose donusu."""
    cc = _col(cell, shade, 0.5)
    for i in range(n):
        a0 = phase + 2 * math.pi * i / n; a1 = phase + 2 * math.pi * (i + 1) / n
        pi0 = np.array([math.cos(a0) * r_in, y, math.sin(a0) * r_in]); po0 = np.array([math.cos(a0) * r_out, y, math.sin(a0) * r_out])
        pi1 = np.array([math.cos(a1) * r_in, y, math.sin(a1) * r_in]); po1 = np.array([math.cos(a1) * r_out, y, math.sin(a1) * r_out])
        m.tri(pi0, po1, po0, auv(cell, .2, .2), auv(cell, .8, .2), auv(cell, .8, .8), col=(cc, cc, cc))
        m.tri(pi0, pi1, po1, auv(cell, .2, .2), auv(cell, .8, .8), auv(cell, .2, .8), col=(cc, cc, cc))


def _disc(m, c, r, cell, n=8, up=True, shade=1.0):
    c = np.asarray(c, float); cc = _col(cell, shade, 0.6)
    for i in range(n):
        a0 = 2 * math.pi * i / n; a1 = 2 * math.pi * (i + 1) / n
        p0 = c + np.array([math.cos(a0) * r, 0, math.sin(a0) * r]); p1 = c + np.array([math.cos(a1) * r, 0, math.sin(a1) * r])
        if up: m.tri(c, p0, p1, auv(cell, .5, .5), auv(cell, .2, .2), auv(cell, .8, .2), col=(cc, cc, cc))
        else: m.tri(c, p1, p0, auv(cell, .5, .5), auv(cell, .8, .2), auv(cell, .2, .2), col=(cc, cc, cc))


def _shaft(m, cx, cz, r, y0, y1, cell, rng, n=10, shade_fn=None, taper=0.92, jag=True, hmax=0.3, ybreak=None):
    """Sutun govdesi: tabanda r, ustte r*taper; ust kirik ya da duz."""
    yb = y1 if ybreak is None else ybreak
    prof = [(r, y0), (r * 0.99, y0 + (yb - y0) * 0.35), (r * (0.5 + 0.5 * taper), y0 + (yb - y0) * 0.7), (r * taper, yb)]
    lathe(m, prof, cx, cz, 0.0, n=n, cell=cell, cap_top=not jag, cap_bottom=False, shade_fn=shade_fn or _shade(cell))
    if jag:
        _wjag_top(m, cx, cz, yb, r * taper, rng, cell, hmax=hmax, n=n)


# ---------------------------------------------------------------- 1-2. SANCAK CESITLERI (duvarda, z=0 duvar)
def banner_tatter(seed=21):
    """Yirtik sancak: demir cubuk + parcali bez, alt kenari yirtik/puskullu."""
    m = WMesh('banner_tatter'); rng = random.Random(seed)
    ytop = 3.1
    tube(m, [(-0.66, ytop, 0.14), (0.66, ytop, 0.14)], 0.035, cell=IRON, sides=6)
    for sx in (-1, 1):
        ellipsoid(m, (sx * 0.68, ytop, 0.14), 0.065, cell=BRZ, nu=6, nv=4)
        box(m, sx * 0.5 - 0.04, sx * 0.5 + 0.04, ytop - 0.03, ytop + 0.03, 0.0, 0.12, IRON)
    nx, ny = 5, 10
    W = 1.02
    lens = [rng.uniform(0.72, 1.0) for _ in range(nx)]
    def pt(i, j):
        u = i / nx; v = j / ny
        x = -W / 2 + u * W + 0.045 * math.sin(v * 4.2 + 0.5) * (0.25 + v)
        ln = lens[min(int(i), nx - 1)]
        y = ytop - 0.03 - v * 2.35 * ln
        z = 0.16 + 0.085 * math.sin(u * 3.2 + v * 3.6) * (0.3 + 0.7 * v)
        return np.array([x, y, z])
    holes = {(1, 5), (3, 7), (2, 8), (4, 6)}
    for j in range(ny):
        for i in range(nx):
            if (i, j) in holes: continue
            p00, p10, p11, p01 = pt(i, j), pt(i + 1, j), pt(i + 1, j + 1), pt(i, j + 1)
            um, vm = (i + 0.5) / nx, (j + 0.5) / ny
            cell = RED
            if vm > 0.93: cell = BRZ_D
            elif abs(um - 0.5) < 0.10 and 0.2 < vm < 0.85: cell = GOLD
            elif vm > 0.80 and 0.25 < um < 0.75: cell = BRZ_D
            elif (i + j) % 3 == 0: cell = RED_L
            cc = [_col(cell, rng.uniform(0.88, 1.02), 0.3 + 0.5 * vm)] * 4
            m.quad(p00, p01, p11, p10, cell, cols=cc)
    # puskuller
    for i in range(nx):
        p = pt(i + 0.5, ny); p[1] -= 0.02
        tube(m, [p, p + np.array([rng.uniform(-0.03, 0.03), -rng.uniform(0.12, 0.22), 0.02])], 0.016, cell=GOLD, sides=4)
    return m


def banner_rune(seed=22):
    """Kuyruk lu (iki uclu) rün sancagi: altin halka + elmas rün, yesil-altin serit."""
    m = WMesh('banner_rune'); rng = random.Random(seed)
    ytop = 3.0; W = 0.92; L = 2.5
    tube(m, [(-0.58, ytop, 0.13), (0.58, ytop, 0.13)], 0.032, cell=WOOD_D, sides=6)
    for sx in (-1, 1):
        _lathe_at(m, [(0.0, 0.14), (0.07, 0.05), (0.05, 0.0)], trans(sx * 0.6, ytop, 0.13) @ rot_z(-sx * math.pi / 2), n=6, cell=BRZ)
    nx, ny = 5, 11
    def pt(i, j):
        u = i / nx; v = j / ny
        tail = 0.42 * (1 - abs(u - 0.5) * 2) * max(0.0, (v - 0.62) / 0.38) ** 1.3
        x = -W / 2 + u * W + 0.035 * math.sin(v * 5.0) * v
        y = ytop - 0.03 - v * (L - tail)
        z = 0.15 + 0.07 * math.sin(u * 3.6 + v * 3.0) * (0.25 + 0.75 * v)
        return np.array([x, y, z])
    for j in range(ny):
        for i in range(nx):
            if (i, j) in {(0, 9), (4, 8), (2, 10)}: continue
            p00, p10, p11, p01 = pt(i, j), pt(i + 1, j), pt(i + 1, j + 1), pt(i, j + 1)
            um, vm = (i + 0.5) / nx, (j + 0.5) / ny
            d = math.hypot(um - 0.5, (vm - 0.42) * 1.15)
            cell = RED
            if vm > 0.9: cell = BRZ_D
            elif abs(d - 0.26) < 0.085: cell = GOLD
            elif abs(um - 0.5) < 0.09 and abs(vm - 0.42) < 0.16: cell = GOLD
            elif vm < 0.14 or vm > 0.84: cell = BRZ_D
            elif abs(vm - 0.70) < 0.035: cell = MOSS_D
            cc = [_col(cell, rng.uniform(0.9, 1.03), 0.3 + 0.5 * vm)] * 4
            m.quad(p00, p01, p11, p10, cell, cols=cc)
    return m


# ---------------------------------------------------------------- 3. ASILI KAFES (tavandan)
def cage_hanging(seed=23):
    """Tavandan zincirle asilan demir kafes; icinde kafatasi ve kemikler."""
    m = WMesh('cage_hanging'); rng = random.Random(seed)
    # zincir 4 bakla (y 0 -> -0.55)
    for i in range(4):
        cy = -0.07 - i * 0.135
        _ring(m, (0, cy, 0), 0.075, 0.024, cell=IRON, plane='xy' if i % 2 == 0 else 'yz', seg=8, sides=4)
    # ust kubbe (kafes kapagi)
    lathe(m, [(0.07, 0.0), (0.16, -0.10), (0.36, -0.26), (0.40, -0.30)], 0, 0, -0.62, n=8, cell=IRON, cap_top=True, cap_bottom=True)
    yt, yb, R = -0.92, -1.95, 0.40
    nb = 8
    for k in range(nb):
        a = 2 * math.pi * k / nb
        p_top = np.array([math.cos(a) * R, yt, math.sin(a) * R]); p_bot = np.array([math.cos(a) * R * 0.86, yb, math.sin(a) * R * 0.86])
        tube(m, [p_top, p_bot], 0.03, cell=IRON, sides=4)
        if k % 2 == 0:   # ara dikey ince cubuk
            a2 = 2 * math.pi * (k + 0.5) / nb
            tube(m, [np.array([math.cos(a2) * R, yt, math.sin(a2) * R]), np.array([math.cos(a2) * R * 0.86, yb, math.sin(a2) * R * 0.86])], 0.018, cell=IRON_L, sides=4)
    for yy, rr in ((yt, R), ((yt + yb) / 2, R * 0.93), (yb, R * 0.86)):
        _ring(m, (0, yy, 0), rr, 0.032, cell=IRON, plane='xz', seg=12, sides=4)
    # alt tabla
    lathe(m, [(0.40, 0.0), (0.42, -0.06), (0.30, -0.12), (0.0, -0.16)], 0, 0, yb + 0.02, n=8, cell=IRON, cap_top=True, cap_bottom=False)
    _disc(m, (0, yb + 0.02, 0), 0.40, IRON, n=8, up=False)   # tepsi ust kapagi (eksikti: tek yuzlu renderda delik gorunuyordu)
    # kafatasi + kemikler (ic)
    ellipsoid(m, (0.02, yb + 0.42, 0.0), 0.15, cell=BONE, nu=8, nv=5, sy=1.1)
    box(m, -0.07, 0.07, yb + 0.18, yb + 0.30, 0.06, 0.15, BONE_L)
    for sx in (-1, 1):
        ellipsoid(m, (sx * 0.055, yb + 0.45, 0.135), 0.035, cell=ST_XD, nu=6, nv=3)
    tube(m, [(-0.24, yb + 0.14, 0.08), (0.18, yb + 0.20, -0.05)], 0.03, cell=BONE_L, sides=5)
    tube(m, [(0.10, yb + 0.12, 0.18), (0.30, yb + 0.16, -0.10)], 0.026, cell=BONE, sides=5)
    # yan kirik kapi cubugu (egik)
    tube(m, [(0.30, yt - 0.08, 0.26), (0.52, yb + 0.25, 0.36)], 0.022, cell=IRON_L, sides=4)
    return m


# ---------------------------------------------------------------- 4-5. MESALE AYAKLARI (zemine)
def brazier_stand(seed=24):
    """Uc ayakli demir mesale: tas kaide + capraz ayaklar + kor kasesi + alev."""
    m = WMesh('brazier_stand'); rng = random.Random(seed)
    lathe(m, [(0.30, 0.0), (0.28, 0.10), (0.17, 0.16), (0.14, 0.24)], 0, 0, 0.0, n=8, cell=ST_D, cap_top=True, shade_fn=_shade(ST_D))
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.3
        p0 = np.array([math.cos(a) * 0.26, 0.12, math.sin(a) * 0.26]); p1 = np.array([math.cos(a) * 0.10, 0.72, math.sin(a) * 0.10])
        tube(m, [p0, (p0 + p1) / 2 + np.array([math.cos(a) * 0.05, 0, math.sin(a) * 0.05]), p1], [0.04, 0.034, 0.03], cell=IRON, sides=5)
    _ring(m, (0, 0.46, 0), 0.19, 0.028, cell=IRON_L, plane='xz', seg=10, sides=4)
    # kase
    lathe(m, [(0.06, 0.70), (0.16, 0.74), (0.34, 0.86), (0.40, 0.98), (0.36, 0.98), (0.30, 0.90), (0.0, 0.86)], 0, 0, 0.0, n=10, cell=IRON, cap_top=False, cap_bottom=True)
    _ring(m, (0, 0.98, 0), 0.39, 0.028, cell=BRZ_D, plane='xz', seg=12, sides=4)
    # kor + alev
    ellipsoid(m, (0, 0.94, 0), 0.30, cell=FIRE_D, nu=10, nv=4, sy=0.35)
    for k, (dx, dz, hh) in enumerate([(0.0, 0.0, 0.44), (0.13, 0.06, 0.30), (-0.10, 0.08, 0.26), (0.02, -0.12, 0.24)]):
        lathe(m, [(0.11, 0.0), (0.075, 0.45 * hh), (0.0, hh)], dx, dz, 0.98, n=6, cell=FIRE if k == 0 else FIRE_D, cap_top=False, cap_bottom=False)
    ellipsoid(m, (0, 1.04, 0), 0.075, cell=GOLD, nu=6, nv=4, sy=1.9)
    return m


def brazier_bowl(seed=25):
    """Alcak genis tas mangal: yuvarlak govde, agiz kenari, kor yatagi, iki demir halka."""
    m = WMesh('brazier_bowl'); rng = random.Random(seed)
    lathe(m, [(0.46, 0.0), (0.50, 0.06), (0.46, 0.16), (0.34, 0.22), (0.30, 0.30), (0.56, 0.46), (0.62, 0.62), (0.60, 0.68)], 0, 0, 0.0, n=10, cell=ST_M, cap_top=False, shade_fn=_shade(ST_M))
    _ring(m, (0, 0.68, 0), 0.60, 0.045, cell=ST_L, plane='xz', seg=14, sides=5)
    lathe(m, [(0.56, 0.68), (0.52, 0.60), (0.0, 0.54)], 0, 0, 0.0, n=10, cell=ST_XD, cap_top=False, cap_bottom=False, inner=True)   # kase ici yukari bakar
    _annulus_up(m, 0.56, 0.60, 0.68, ST_L, n=10)   # agiz halkasi (ic kase kenari -> dis dudak, yukari bakar)
    ellipsoid(m, (0, 0.60, 0), 0.44, cell=FIRE_D, nu=10, nv=4, sy=0.28)
    for k in range(5):
        a = 2 * math.pi * k / 5 + rng.uniform(-0.2, 0.2); rr = rng.uniform(0.05, 0.24)
        lathe(m, [(0.085, 0.0), (0.05, rng.uniform(0.12, 0.24)), (0.0, rng.uniform(0.22, 0.40))], math.cos(a) * rr, math.sin(a) * rr, 0.66, n=5, cell=FIRE if k % 2 == 0 else GOLD, cap_top=False, cap_bottom=False)
    for sx in (-1, 1):
        _ring(m, (sx * 0.60, 0.42, 0), 0.11, 0.03, cell=IRON, plane='yz', seg=8, sides=4)
    return m


# ---------------------------------------------------------------- 6-7. LAHIT CESITLERI
def _sarc_body(m, rng, cell=ST_M):
    box(m, -1.25, 1.25, 0.0, 0.14, -0.52, 0.52, ST_D, jitter=0.02, rng=rng)
    rb = [(-1.12, 0.14, -0.44), (1.12, 0.14, -0.44), (1.12, 0.14, 0.44), (-1.12, 0.14, 0.44)]
    rt = [(-1.16, 0.86, -0.50), (1.16, 0.86, -0.50), (1.16, 0.86, 0.50), (-1.16, 0.86, 0.50)]
    prism(m, rb, rt, cell=cell, cap_top=True, cap_bottom=False, shade=1.0, shade_top=0.6)
    for sx in (-1, 1):
        for k in range(5):
            x = -0.92 + k * 0.46
            c = _col(ST_L, 0.95, 0.5)
            pts = [np.array([x - 0.06, 0.26, sx * 0.47]), np.array([x + 0.06, 0.26, sx * 0.47]), np.array([x + 0.06, 0.76, sx * 0.50]), np.array([x - 0.06, 0.76, sx * 0.50])]
            if sx > 0: m.quad(pts[0], pts[1], pts[2], pts[3], ST_L, cols=[c] * 4)
            else: m.quad(pts[1], pts[0], pts[3], pts[2], ST_L, cols=[c] * 4)


def sarcophagus_cracked(seed=26):
    """Kapagi ortadan catlamis lahit: iki yarim kapak hafif aralik, karanlik yarik, egik ust blok."""
    m = WMesh('sarcophagus_cracked'); rng = random.Random(seed)
    _sarc_body(m, rng)
    # ic karanlik
    _qup(m, -1.10, 1.10, -0.42, 0.42, 0.87, ST_XD, cols=[_col(ST_XD, 0.5, 0.2)] * 4)
    # sol kapak (tam), sag kapak (kirik, hafif kaymis ve egik)
    box(m, -1.24, -0.06, 0.87, 1.00, -0.56, 0.56, ST_L, cell_top=ST_L, jitter=0.012, rng=rng)
    tmp = WMesh('lid')
    box(tmp, 0.0, 1.12, 0.0, 0.13, -0.56, 0.56, ST_M, cell_top=ST_M, jitter=0.03, rng=rng)
    box(tmp, 0.08, 0.86, 0.13, 0.20, -0.40, 0.40, ST_L, jitter=0.02, rng=rng)
    _merge(m, _xf(tmp, trans(0.10, 0.875, 0.03) @ rot_z(-0.045) @ rot_y(0.035)))
    # yarik (koyu)
    _qup(m, -0.06, 0.14, -0.50, 0.50, 0.985, ST_XD, cols=[_col(ST_XD, 0.45, 0.2)] * 4)
    # catlaklar
    tube(m, [(-0.55, 1.005, 0.30), (-0.40, 1.005, 0.10), (-0.50, 1.005, -0.08), (-0.30, 1.005, -0.30)], 0.02, cell=ST_XD, sides=4, cap=False)
    tube(m, [(0.42, 1.005, 0.24), (0.60, 1.005, 0.05), (0.50, 1.005, -0.20)], 0.02, cell=ST_XD, sides=4, cap=False)
    # kirik kose molozlari
    for i in range(3):
        s = rng.uniform(0.10, 0.2)
        box(m, 1.28 + rng.uniform(-0.05, 0.3) - s, 1.28 + rng.uniform(-0.05, 0.3) + s, 0.0, s * 1.1, rng.uniform(-0.3, 0.3) - s, rng.uniform(-0.3, 0.3) + s, ST_D, jitter=0.18, rng=rng)
    return m


def sarcophagus_open(seed=27):
    """Kaldirilmis lahit: bos karanlik ic, kapak yana devrik, icinde bir iki kemik."""
    m = WMesh('sarcophagus_open'); rng = random.Random(seed)
    _sarc_body(m, rng)
    # ic bosluk: taban + duvarlar (koyu)
    _qup(m, -1.06, 1.06, -0.38, 0.38, 0.50, ST_XD, cols=[_col(ST_XD, 0.35, 0.1)] * 4)
    for (a, b, c, d) in [((-1.06, 0.50, 0.38), (1.06, 0.50, 0.38), (1.06, 0.84, 0.44), (-1.06, 0.84, 0.44)),
                         ((1.06, 0.50, -0.38), (-1.06, 0.50, -0.38), (-1.06, 0.84, -0.44), (1.06, 0.84, -0.44))]:
        m.quad(a, b, c, d, ST_XD, cols=[_col(ST_XD, 0.45, 0.3), _col(ST_XD, 0.45, 0.3), _col(ST_XD, 0.7, 0.7), _col(ST_XD, 0.7, 0.7)])
    m.quad((1.06, 0.50, 0.38), (1.06, 0.50, -0.38), (1.06, 0.84, -0.44), (1.06, 0.84, 0.44), ST_XD, cols=[_col(ST_XD, 0.45, 0.3)] * 4)
    m.quad((-1.06, 0.50, -0.38), (-1.06, 0.50, 0.38), (-1.06, 0.84, 0.44), (-1.06, 0.84, -0.44), ST_XD, cols=[_col(ST_XD, 0.45, 0.3)] * 4)
    # icinde kemikler
    ellipsoid(m, (-0.62, 0.60, 0.02), 0.14, cell=BONE, nu=8, nv=4, sy=0.95)
    tube(m, [(-0.40, 0.57, 0.12), (0.50, 0.58, 0.02)], 0.032, cell=BONE_L, sides=5)
    tube(m, [(0.10, 0.57, -0.14), (0.72, 0.58, -0.20)], 0.028, cell=BONE, sides=5)
    for k in range(3):
        tube(m, [(0.55 + k * 0.05, 0.57, -0.05 + k * 0.05), (0.70 + k * 0.05, 0.57, -0.02 + k * 0.05)], 0.022, cell=BONE_L, sides=4)
    # kapak yana devrik, duvara yaslanmis (x ekseninde uzun, egik)
    tmp = WMesh('lid')
    box(tmp, -1.24, 1.24, 0.0, 0.14, -0.56, 0.56, ST_L, cell_top=ST_L, jitter=0.015, rng=rng)
    box(tmp, -1.05, 1.05, 0.14, 0.22, -0.40, 0.40, ST_M, jitter=0.02, rng=rng)
    ellipsoid(tmp, (-0.70, 0.30, 0.0), 0.15, cell=ST_L, nu=8, nv=4, sx=1.1, sy=0.75, sz=0.9)
    ellipsoid(tmp, (-0.20, 0.31, 0.0), 0.22, cell=ST_M, nu=8, nv=4, sx=2.0, sy=0.45, sz=1.0)
    M = trans(0.0, 0.62, -1.28) @ rot_x(-1.18) @ rot_z(0.06)
    _merge(m, _xf(tmp, M))
    return m


# ---------------------------------------------------------------- 8-10. KIRIK SUTUNLAR
def _col_base(m, rng, cell=ST_M):
    box(m, -0.46, 0.46, 0.0, 0.16, -0.46, 0.46, ST_D, jitter=0.03, rng=rng)
    box(m, -0.40, 0.40, 0.16, 0.28, -0.40, 0.40, ST_M, cell_top=ST_L, jitter=0.03, rng=rng)
    _ring(m, (0, 0.32, 0), 0.33, 0.055, cell=ST_L, plane='xz', seg=10, sides=5)


def column_broken(seed=28):
    """Dik kirik sutun (2.6 m): kirik ust, ince catlak, tabanda moloz."""
    m = WMesh('column_broken'); rng = random.Random(seed)
    _col_base(m, rng)
    _shaft(m, 0, 0, 0.30, 0.34, 2.15, ST_M, rng, n=10, jag=True, hmax=0.42)
    tube(m, [(0.12, 0.9, 0.285), (0.02, 1.25, 0.30), (0.14, 1.6, 0.29)], 0.02, cell=ST_XD, sides=4, cap=False)
    for i in range(3):
        s = rng.uniform(0.08, 0.16)
        box(m, rng.uniform(-0.6, 0.6) - s, rng.uniform(-0.6, 0.6) + s, 0.0, s * 1.2, rng.uniform(0.3, 0.7) - s, rng.uniform(0.3, 0.7) + s, ST_D, jitter=0.2, rng=rng)
    return m


def column_stump(seed=29):
    """Kisa sutun kutugu (0.8 m) + yaninda iki devrik tambur."""
    m = WMesh('column_stump'); rng = random.Random(seed)
    _col_base(m, rng)
    _shaft(m, 0, 0, 0.30, 0.34, 0.78, ST_M, rng, n=10, jag=True, hmax=0.30)
    for k, (dx, dz, ry) in enumerate([(0.86, 0.42, 0.5), (1.05, -0.18, -0.25)]):
        tmp = WMesh('d')
        lathe(tmp, [(0.29, -0.26), (0.295, 0.0), (0.29, 0.26)], 0, 0, 0.0, n=10, cell=ST_M, cap_top=True, cap_bottom=True, shade_fn=_shade(ST_M))
        M = trans(dx, 0.29, dz) @ rot_y(ry) @ rot_z(math.pi / 2)
        _merge(m, _xf(tmp, M))
    return m


def colonnade_broken(seed=30):
    """Kirik sutun dizisi (4 m genislik): tam sutun + yarim + kutuk + devrik tamburlar; ortak kaide."""
    m = WMesh('colonnade_broken'); rng = random.Random(seed)
    # ortak kaide (4 m)
    box(m, -2.0, 2.0, 0.0, 0.20, -0.52, 0.52, ST_D, jitter=0.02, rng=rng)
    box(m, -1.96, 1.96, 0.20, 0.32, -0.46, 0.46, ST_M, cell_top=ST_L, jitter=0.02, rng=rng)
    xs = [-1.45, -0.1, 1.25]
    hs = [3.05, 1.85, 0.55]
    for x, h in zip(xs, hs):
        _ring(m, (x, 0.36, 0), 0.34, 0.055, cell=ST_L, plane='xz', seg=10, sides=5)
        _shaft(m, x, 0, 0.31, 0.38, 0.38 + h, ST_M, rng, n=10, jag=(h < 2.9), hmax=0.40)
        if h > 2.9:   # tam sutun basligi
            box(m, x - 0.42, x + 0.42, 0.38 + h, 0.38 + h + 0.16, -0.42, 0.42, ST_L, jitter=0.02, rng=rng)
            box(m, x - 0.50, x + 0.50, 0.38 + h + 0.16, 0.38 + h + 0.30, -0.50, 0.50, ST_M, cell_top=ST_L, jitter=0.02, rng=rng)
    # devrik tamburlar (0.9 m'lik)
    for k, (dx, dz, ry, s) in enumerate([(0.62, 0.55, 0.35, 1.0), (1.05, 0.15, -0.2, 0.92), (-0.82, 0.62, 0.9, 0.85)]):
        tmp = WMesh('d')
        lathe(tmp, [(0.30 * s, -0.28), (0.305 * s, 0.0), (0.30 * s, 0.28)], 0, 0, 0.0, n=10, cell=ST_M, cap_top=True, cap_bottom=True, shade_fn=_shade(ST_M))
        M = trans(dx, 0.30 * s, dz) @ rot_y(ry) @ rot_z(math.pi / 2)
        _merge(m, _xf(tmp, M))
    # kirik baslik parcasi
    tmp = WMesh('c')
    box(tmp, -0.36, 0.36, 0.0, 0.34, -0.36, 0.36, ST_L, jitter=0.12, rng=rng)
    _merge(m, _xf(tmp, trans(-1.35, 0.0, 0.72) @ rot_y(0.6) @ rot_z(0.25)))
    return m


# ---------------------------------------------------------------- 11-12. BUZ KUTLESI
def _ice_shard(m, rng, x, z, r, h, tilt, cell):
    sub = WMesh('i')
    n = rng.choice([5, 6])
    prof = [(r * rng.uniform(0.85, 1.0), 0.0), (r * rng.uniform(0.9, 1.15), h * 0.35), (r * rng.uniform(0.55, 0.8), h * 0.72), (r * 0.12, h)]
    lathe(sub, prof, 0, 0, 0.0, n=n, cell=cell, cap_top=True, cap_bottom=False, phase=rng.uniform(0, 1), shade_fn=_shade(cell))
    _merge(m, _xf(sub, trans(x, 0, z) @ rot_y(rng.uniform(0, 6.28)) @ rot_z(tilt) @ rot_x(tilt * rng.uniform(-0.6, 0.6))))


def ice_cluster(seed=31):
    """Zeminde buz kutlesi: 7-9 cok yuzlu dikit, yatay buz sirti, kirik parcalar."""
    m = WMesh('ice_cluster'); rng = random.Random(seed)
    ellipsoid(m, (0, 0.0, 0), 1.0, cell=ICE_D, nu=9, nv=3, sy=0.22, sx=1.15, sz=0.95)
    specs = [(-0.55, 0.10, 0.36, 1.75, 0.10), (0.05, -0.20, 0.44, 2.25, -0.05), (0.52, 0.12, 0.34, 1.55, 0.16),
             (-0.20, 0.42, 0.30, 1.25, -0.22), (0.30, -0.48, 0.28, 1.10, 0.24), (-0.85, -0.32, 0.24, 0.85, -0.3), (0.88, -0.22, 0.22, 0.72, 0.34)]
    for k, (x, z, r, h, tl) in enumerate(specs):
        _ice_shard(m, rng, x, z, r, h * rng.uniform(0.85, 1.1), tl, ICE if k % 3 else ICE_D)
    for i in range(5):
        a = rng.uniform(0, 6.28); rr = rng.uniform(0.8, 1.25)
        s = rng.uniform(0.10, 0.2)
        tmp = WMesh('b')
        box(tmp, -s, s, 0, s * 0.9, -s, s, ICE_D, cell_top=ICE, jitter=0.25, rng=rng)
        _merge(m, _xf(tmp, trans(math.cos(a) * rr, 0.03, math.sin(a) * rr) @ rot_y(rng.uniform(0, 3)) @ rot_z(rng.uniform(-0.3, 0.3))))
    return m


def ice_wall(seed=32):
    """Duvardan fiskiyan buzul kutlesi (2.8 m genis, 2.4 m yuksek, 0.9 m derin) + sarkitlar."""
    m = WMesh('ice_wall'); rng = random.Random(seed)
    # arka buz sirti (duvara yapisik)
    rb = [(-1.4, 0.0, 0.0), (1.4, 0.0, 0.0), (1.2, 1.9, 0.0), (-1.3, 1.6, 0.0)]
    rt = [(-1.25, 0.0, 0.55), (1.3, 0.0, 0.50), (1.05, 1.75, 0.36), (-1.15, 1.45, 0.40)]
    prism(m, rb, rt, cell=ICE_D, cap_top=True, cap_bottom=False, shade=0.95)
    for k, (x, y, r, h) in enumerate([(-0.95, 0.25, 0.34, 1.9), (-0.35, 0.35, 0.42, 2.3), (0.30, 0.30, 0.38, 2.0), (0.90, 0.22, 0.30, 1.5)]):
        tmp = WMesh('i'); n = rng.choice([5, 6])
        lathe(tmp, [(r, 0.0), (r * 1.05, h * 0.3), (r * 0.6, h * 0.7), (r * 0.1, h)], 0, 0, 0.0, n=n, cell=ICE if k % 2 else ICE_D, cap_top=True, cap_bottom=False, shade_fn=_shade(ICE))
        _merge(m, _xf(tmp, trans(x, y, 0.48 + 0.1 * math.sin(k * 2.1)) @ rot_z(rng.uniform(-0.14, 0.14)) @ rot_x(-0.10)))
    # sarkan buz dikenleri (sarkit)
    for k in range(7):
        x = -1.15 + k * 0.38 + rng.uniform(-0.08, 0.08); ln = rng.uniform(0.35, 0.95); r = rng.uniform(0.08, 0.15)
        tmp = WMesh('s')
        lathe(tmp, [(0.0, -ln), (r * 0.5, -ln * 0.45), (r, 0.0)], 0, 0, 0.0, n=5, cell=ICE, cap_top=True, cap_bottom=False, flip=True)
        _merge(m, _xf(tmp, trans(x, 1.95 + rng.uniform(-0.2, 0.15), 0.52 + rng.uniform(-0.1, 0.14))))
    return m


# ---------------------------------------------------------------- 13-15. KOK / SARMASIK DUVARI
def _root(m, rng, p0, p1, r0, r1, cell, sway=0.12, seg=6):
    p0 = np.asarray(p0, float); p1 = np.asarray(p1, float)
    pts = []
    for k in range(seg + 1):
        t = k / seg
        p = p0 + (p1 - p0) * t + np.array([rng.uniform(-sway, sway) * math.sin(t * 3.1), 0, rng.uniform(-sway, sway) * math.sin(t * 2.3)]) * (0.4 + 0.6 * t)
        pts.append(p)
    rad = [r0 + (r1 - r0) * (k / seg) ** 0.8 for k in range(seg + 1)]
    tube(m, pts, rad, cell=cell, sides=5, cap=False)
    return pts


def _leaves(m, rng, p, n=4, size=0.16):
    for _ in range(n):
        a = rng.uniform(0, 2 * math.pi)
        base = np.asarray(p, float) + np.array([rng.uniform(-0.08, 0.08), rng.uniform(-0.08, 0.08), rng.uniform(0.0, 0.06)])
        dv = np.array([math.cos(a), math.sin(a) * 0.6, rng.uniform(0.2, 0.8)]); dv /= np.linalg.norm(dv)
        lat = np.array([-dv[1], dv[0], 0.3]); lat /= np.linalg.norm(lat)
        sz = size * rng.uniform(0.7, 1.3); tip = base + dv * sz; l = base + dv * sz * 0.45 + lat * sz * 0.36; r = base + dv * sz * 0.45 - lat * sz * 0.36
        cc = _col(MOSS if rng.random() < 0.6 else MOSS_D, rng.uniform(0.8, 1.05), 0.5)
        m.tri(base, l, tip, auv(MOSS, .3, .3), auv(MOSS, .2, .8), auv(MOSS, .8, .8), col=(cc, cc, cc))
        m.tri(base, tip, r, auv(MOSS, .3, .3), auv(MOSS, .8, .8), auv(MOSS, .8, .2), col=(cc, cc, cc))
        cc2 = _col(MOSS_D, 0.9, 0.4)
        m.tri(base, tip, l, auv(MOSS_D, .3, .3), auv(MOSS_D, .8, .8), auv(MOSS_D, .2, .8), col=(cc2, cc2, cc2))
        m.tri(base, r, tip, auv(MOSS_D, .3, .3), auv(MOSS_D, .8, .2), auv(MOSS_D, .8, .8), col=(cc2, cc2, cc2))


def root_curtain(seed=33):
    """Tavandan sarkan kok perdesi (3.2 m genis, 0 -> -3.0 m): kalin kokler + ince sarmasiklar + yapraklar."""
    m = WMesh('root_curtain'); rng = random.Random(seed)
    for k in range(7):
        x = -1.45 + k * 0.48 + rng.uniform(-0.1, 0.1); ln = rng.uniform(1.4, 3.0); r = rng.uniform(0.06, 0.13)
        pts = _root(m, rng, (x, 0.05, 0.1 + rng.uniform(-0.05, 0.08)), (x + rng.uniform(-0.25, 0.25), -ln, 0.12 + rng.uniform(-0.06, 0.1)), r, r * 0.25, WOOD_D if k % 3 else WOOD, sway=0.14, seg=7)
        _leaves(m, rng, pts[-2], n=rng.randint(2, 4), size=0.15)
        _leaves(m, rng, pts[-1], n=2, size=0.13)
        # yan ince dal
        mid = pts[4]
        _root(m, rng, mid, (mid[0] + rng.uniform(-0.4, 0.4), mid[1] - rng.uniform(0.4, 0.9), mid[2] + 0.05), r * 0.5, r * 0.12, WOOD_D, sway=0.1, seg=4)
    # ust sarma (koklerin cikis noktasi)
    tube(m, [(-1.55, 0.04, 0.08), (-0.5, 0.0, 0.14), (0.6, 0.03, 0.10), (1.55, 0.02, 0.12)], [0.1, 0.13, 0.11, 0.08], cell=WOOD_D, sides=5, cap=False)
    return m


def root_wall(seed=34):
    """Duvari kaplayan kalin kokler (3.0 m genis, 2.8 m yuksek, duvar z=0): alttan yukari ve yana dallanir."""
    m = WMesh('root_wall'); rng = random.Random(seed)
    for k in range(5):
        x0 = -1.2 + k * 0.6 + rng.uniform(-0.15, 0.15); ln = rng.uniform(1.8, 2.8); r = rng.uniform(0.07, 0.15)
        pts = _root(m, rng, (x0, 0.02, 0.1), (x0 + rng.uniform(-0.7, 0.7), ln, 0.14 + rng.uniform(-0.04, 0.08)), r, r * 0.25, WOOD_D if k % 2 else WOOD, sway=0.18, seg=7)
        for bi in (2, 4, 5):
            p = pts[bi]
            q = (p[0] + rng.choice([-1, 1]) * rng.uniform(0.4, 0.9), p[1] + rng.uniform(0.2, 0.8), 0.16)
            _root(m, rng, p, q, r * 0.55, r * 0.12, WOOD_D, sway=0.1, seg=4)
            _leaves(m, rng, q, n=rng.randint(2, 3), size=0.17)
        _leaves(m, rng, pts[-1], n=3, size=0.16)
    # zemin sarmasi (yatay kalin kok)
    tube(m, [(-1.5, 0.07, 0.12), (-0.4, 0.05, 0.2), (0.7, 0.08, 0.14), (1.5, 0.05, 0.18)], [0.1, 0.15, 0.12, 0.08], cell=WOOD_D, sides=5, cap=False)
    return m


def root_mound(seed=35):
    """Zeminden fiskiyan kok yigini: karanlik toprak kubbe + yay gibi kokler + yapraklar (1.6 m)."""
    m = WMesh('root_mound'); rng = random.Random(seed)
    ellipsoid(m, (0, 0.0, 0), 0.72, cell=ST_XD, nu=10, nv=4, sy=0.42, sx=1.15, sz=0.95)
    for k in range(6):
        a = 2 * math.pi * k / 6 + rng.uniform(-0.3, 0.3); r = rng.uniform(0.07, 0.13)
        tipx, tipz = math.cos(a) * rng.uniform(0.75, 1.15), math.sin(a) * rng.uniform(0.6, 0.95)
        top = (math.cos(a) * 0.2, rng.uniform(0.75, 1.25), math.sin(a) * 0.18)
        pts = _root(m, rng, (0, 0.25, 0), top, r, r * 0.6, WOOD_D, sway=0.08, seg=4)
        pts2 = _root(m, rng, top, (tipx, 0.05, tipz), r * 0.6, r * 0.12, WOOD_D if k % 2 else WOOD, sway=0.08, seg=5)
        _leaves(m, rng, top, n=3, size=0.16)
        _leaves(m, rng, pts2[3], n=2, size=0.15)
    return m


# ---------------------------------------------------------------- 16-19. ZEMIN DOSEMELERI (4x4 m, ust y=0.05)
def _slab(m, rng, x0, x1, z0, z1, ytop, cell, cuts=(0.05, 0.05, 0.05, 0.05), thick=0.07, shade=1.0):
    """Ust yuzu +ytop, pahli (kirik kose) doseme plakasi; yanlar koyu. cuts: (x0z0, x1z0, x1z1, x0z1)."""
    w = x1 - x0; d = z1 - z0
    c00, c10, c11, c01 = [min(c, w * 0.3, d * 0.3) for c in cuts]
    P = lambda x, z: (x, z)
    top = [(x0 + c00, z0), (x1 - c10, z0), (x1, z0 + c10), (x1, z1 - c11), (x1 - c11, z1), (x0 + c01, z1), (x0, z1 - c01), (x0, z0 + c00)]
    tc = cell_rgb(cell) * shade
    cols = [tuple(tc * (0.94 + 0.06 * (i % 2))) for i in range(len(top))]
    pts = [np.array([p[0], ytop, p[1]]) for p in top]
    # ust yuz: (x,z) duzleminde CCW disaridan (+y) gorunumu: (x0,z1)->(x1,z1)->(x1,z0)->(x0,z0) yonu
    for i in range(1, len(pts) - 1):
        a, b, c = pts[0], pts[i + 1], pts[i]
        m.tri(a, b, c, auv(cell, .2, .2), auv(cell, .8, .2), auv(cell, .5, .8), col=(cols[0], cols[i + 1], cols[i]))
    # yan yuzler (asagi dogru)
    dk = _col(cell, shade * 0.74, 0.2)   # derzde sert koyu cizgi olmasin: yan yuz plakaya yakin ton
    for i in range(len(top)):
        j = (i + 1) % len(top)
        a, b = pts[i], pts[j]
        a2 = a - np.array([0, thick, 0]); b2 = b - np.array([0, thick, 0])
        m.quad(b, a, a2, b2, cell, cols=[dk] * 4, uvs=[(0.2, 0.1), (0.8, 0.1), (0.8, 0.4), (0.2, 0.4)])


def _paved_tile(name, seed, style='cool', moss=0.0, broken=0.0, cracks=0.25, ytop=0.05):
    m = WMesh(name); rng = random.Random(seed)
    # alt harç yatagi (bosluklarda koyu gorunur)
    box(m, -2.0, 2.0, -0.10, 0.012, -2.0, 2.0, ST_D, skip=('bottom',), cols=[_col(ST_D, 0.82, 0.3)] * 4)   # alt harç: derz soluk, siyah cizgi yok
    kinds = {'cool': ['cool', 'cool', 'light', 'dark'], 'dark': ['dark', 'cool', 'dark', 'light'], 'moss': ['cool', 'moss', 'dark', 'cool']}[style]
    cells = {'cool': [ST, ST_M, ST_L, ST_D], 'light': [ST_L, ST_M, ST_L, ST], 'dark': [ST_D, ST, ST_D, ST_XD], 'moss': [MOSS_D, ST_D, ST_M, MOSS]}
    # sira sira plakalar
    z = -2.0; row = 0
    while z < 2.0 - 0.05:
        dz = rng.uniform(0.75, 1.45)
        if 2.0 - (z + dz) < 0.55: dz = 2.0 - z
        x = -2.0
        while x < 2.0 - 0.05:
            dx = rng.uniform(0.8, 1.9)
            if 2.0 - (x + dx) < 0.6: dx = 2.0 - x
            xa, xb = x + 0.008, x + dx - 0.008; za, zb = z + 0.008, z + dz - 0.008   # ince derz: albedoda derz cizgisi silik
            r = rng.random()
            if r < broken * 0.55:
                x += dx; continue                       # eksik doseme: alt harç gorunur
            k = rng.choice(kinds); cell = rng.choice(cells[k])
            if k == 'moss' or (moss > 0 and rng.random() < moss): cell = rng.choice([MOSS, MOSS_D])
            yt = ytop + rng.uniform(-0.012, 0.012)
            cuts = [rng.uniform(0.03, 0.07) for _ in range(4)]
            if rng.random() < 0.25: cuts[rng.randrange(4)] = rng.uniform(0.1, 0.26)
            if broken > 0 and rng.random() < broken * 0.4: yt -= rng.uniform(0.02, 0.05)
            _ts = WMesh('s'); _slab(_ts, rng, xa, xb, za, zb, yt, cell, cuts=cuts, shade=rng.uniform(0.92, 1.06)); orient_out(_ts); _merge(m, _ts)
            if rng.random() < cracks:
                cx = rng.uniform(xa + 0.2, xb - 0.2); cz = rng.uniform(za + 0.1, zb - 0.1)
                if xb - xa > 0.5 and zb - za > 0.3:
                    tube(m, [(cx, yt + 0.012, cz), (cx + rng.uniform(-0.25, 0.25), yt + 0.012, cz + rng.uniform(0.1, 0.25)), (cx + rng.uniform(-0.35, 0.35), yt + 0.012, cz + rng.uniform(0.2, 0.4))], 0.012, cell=ST_D, sides=4, cap=False)
            x += dx
        z += dz; row += 1
    # yosun & moloz detaylari
    if moss > 0:
        for i in range(int(4 + moss * 6)):
            cx, cz = rng.uniform(-1.8, 1.8), rng.uniform(-1.8, 1.8)
            ellipsoid(m, (cx, ytop + 0.005, cz), rng.uniform(0.08, 0.2), cell=MOSS if rng.random() < 0.6 else MOSS_D, nu=7, nv=3, sy=0.22, sx=rng.uniform(0.8, 1.6), sz=rng.uniform(0.8, 1.4))
    if broken > 0:
        for i in range(int(broken * 14)):
            cx, cz = rng.uniform(-1.7, 1.7), rng.uniform(-1.7, 1.7); s = rng.uniform(0.06, 0.2)
            tmp = WMesh('r')
            box(tmp, -s, s, 0, s * 0.7, -s, s, rng.choice([ST_D, ST_M, ST]), cell_top=ST_L, jitter=0.2, rng=rng)
            _merge(m, _xf(tmp, trans(cx, 0.03, cz) @ rot_y(rng.uniform(0, 3)) @ rot_z(rng.uniform(-0.15, 0.15))))
    return m


def tile_floor_slab_a(seed=41): return _paved_tile('tile_floor_slab_a', seed, 'cool', moss=0.0, broken=0.0, cracks=0.22)
def tile_floor_slab_b(seed=42): return _paved_tile('tile_floor_slab_b', seed, 'dark', moss=0.0, broken=0.03, cracks=0.3)
def tile_floor_slab_c(seed=43): return _paved_tile('tile_floor_slab_c', seed, 'cool', moss=0.0, broken=0.0, cracks=0.12)
def tile_floor_broken(seed=44): return _paved_tile('tile_floor_broken', seed, 'dark', moss=0.08, broken=0.34, cracks=0.4)
def tile_floor_moss(seed=45): return _paved_tile('tile_floor_moss', seed, 'moss', moss=0.38, broken=0.05, cracks=0.2)


def tile_floor_tomb(seed=46):
    """Mezar/sunak dosemesi: iri plakalar arasinda yukseltilmis mezar plakasi + altin rün cizgileri."""
    m = _paved_tile('tile_floor_tomb', seed, 'dark', moss=0.0, broken=0.0, cracks=0.3)
    rng = random.Random(seed + 1)
    y = 0.075
    # orta plaka (1.5 x 3.0), pahli
    _slab(m, rng, -0.78, 0.78, -1.52, 1.52, y, ST_M, cuts=(0.12, 0.12, 0.12, 0.12), thick=0.10, shade=1.04)
    # kabartma cerceve (ince yukselti)
    for (xa, xb, za, zb) in [(-0.66, 0.66, -1.40, -1.30), (-0.66, 0.66, 1.30, 1.40), (-0.66, -0.56, -1.30, 1.30), (0.56, 0.66, -1.30, 1.30)]:
        _slab(m, rng, xa, xb, za, zb, y + 0.03, ST_L, cuts=(0.02, 0.02, 0.02, 0.02), thick=0.04, shade=1.05)
    # altin rün halkasi + elmas + cizgiler
    _ring(m, (0, y + 0.012, 0.0), 0.42, 0.035, cell=GOLD, plane='xz', seg=14, sides=4)
    _ring(m, (0, y + 0.012, 0.0), 0.26, 0.028, cell=BRZ_D, plane='xz', seg=12, sides=4)
    for k in range(4):
        a = k * math.pi / 2
        p0 = np.array([math.cos(a) * 0.5, y + 0.012, math.sin(a) * 0.5]); p1 = np.array([math.cos(a) * 0.9, y + 0.012, math.sin(a) * 0.9])
        tube(m, [p0, p1], 0.03, cell=GOLD, sides=4)
    tube(m, [(0, y + 0.012, -1.15), (0, y + 0.012, -0.52)], 0.03, cell=GOLD, sides=4)
    tube(m, [(0, y + 0.012, 0.52), (0, y + 0.012, 1.15)], 0.03, cell=GOLD, sides=4)
    ellipsoid(m, (0, y + 0.02, 0.0), 0.11, cell=GOLD, nu=6, nv=3, sy=0.35)
    return m


# ---------------------------------------------------------------- 20-21. TAVAN DOSEMELERI (4x4, alt yuz y=0, -y'ye kaburga)
def _ceiling_base(m, cell=ST_XD, y=0.0):
    _qdn(m, -2.0, 2.0, -2.0, 2.0, y + 0.06, cell, cols=[_col(cell, 0.85, 0.3)] * 4)


def _rib_bar(m, rng, x0, x1, z0, z1, y_top, y_bot, cell, long_x=True):
    """Tavandan sarkan kiriş (dikdortgen kesit): alt yuz + iki yan."""
    lc = _col(cell, 0.86, 0.3); sc = _col(cell, 0.92, 0.4)   # izgara kontrasti kisik: alt/yan tonlari birbirine yakin
    _qdn(m, x0, x1, z0, z1, y_bot, cell, cols=[lc] * 4)
    if long_x:
        m.quad((x1, y_bot, z0), (x0, y_bot, z0), (x0, y_top, z0), (x1, y_top, z0), cell, cols=[lc, lc, sc, sc])   # z0 yani -z'ye bakar
        m.quad((x0, y_bot, z1), (x1, y_bot, z1), (x1, y_top, z1), (x0, y_top, z1), cell, cols=[lc, lc, sc, sc])   # z1 yani +z'ye bakar
    else:
        m.quad((x1, y_bot, z1), (x1, y_bot, z0), (x1, y_top, z0), (x1, y_top, z1), cell, cols=[lc, lc, sc, sc])   # x1 yani +x'e bakar
        m.quad((x0, y_bot, z0), (x0, y_bot, z1), (x0, y_top, z1), (x0, y_top, z0), cell, cols=[lc, lc, sc, sc])   # x0 yani -x'e bakar


def tile_ceiling_coffer(seed=51, name='tile_ceiling_coffer_a'):
    """Kasetli tavan (4x4): caprazlasan tas kirişler, koyu kaset gozleri, ortada sarkan rozet.
    Tum yuzeyler notr soguk tas hucreleri (ST/ST_M/ST_D/ST_XD); sicak bronz yok, izgara kontrasti kisik."""
    m = WMesh(name); rng = random.Random(seed)
    _ceiling_base(m, ST_XD, 0.0)
    # kaset tabanlari hafif yukarida (koyu panel)
    for ix in range(3):
        for iz in range(3):
            xa = -2 + ix * 1.333; za = -2 + iz * 1.333
            _qdn(m, xa + 0.1, xa + 1.233, za + 0.1, za + 1.233, -0.06 + rng.uniform(-0.02, 0.02), ST_D if (ix + iz) % 2 else ST_M, cols=[_col(ST_D if (ix + iz) % 2 else ST_M, 0.78, 0.25)] * 4)
    # x yonunde kirişler (tam boy)
    for zc in (-2.0, -0.667, 0.667, 2.0):
        hw = 0.13 if abs(zc) < 1.9 else 0.16
        _rib_bar(m, rng, -2.0, 2.0, max(-2.0, zc - hw), min(2.0, zc + hw), 0.02, -0.24, ST, long_x=True)
    # z yonunde kirişler (x kirişlerin arasinda, biraz daha yukarida)
    for xc in (-2.0, -0.667, 0.667, 2.0):
        hw = 0.13 if abs(xc) < 1.9 else 0.16
        _rib_bar(m, rng, max(-2.0, xc - hw), min(2.0, xc + hw), -2.0, 2.0, 0.02, -0.19, ST_M if rng.random() < 0.5 else ST, long_x=False)
    # ortada sarkan rozet (madalyon)
    lathe(m, [(0.36, 0.0), (0.34, -0.08), (0.24, -0.16), (0.10, -0.22), (0.0, -0.30)], 0, 0, 0.0, n=10, cell=ST_D, cap_top=True, cap_bottom=False, flip=True)
    _ring(m, (0, -0.12, 0), 0.27, 0.04, cell=ST_XD, plane='xz', seg=12, sides=4)
    return m


def tile_ceiling_coffer_b(seed=52):
    return tile_ceiling_coffer(seed, 'tile_ceiling_coffer_b')


def tile_ceiling_plain(seed=53):
    """Duz tas tavan (4x4): buyuk kirikli plakalar, derzler, yer yer eksik siva (koyu)."""
    m = WMesh('tile_ceiling_plain'); rng = random.Random(seed)
    _ceiling_base(m, ST_D, 0.0)
    z = -2.0
    while z < 2.0 - 0.05:
        dz = rng.uniform(0.8, 1.5)
        if 2.0 - (z + dz) < 0.55: dz = 2.0 - z
        x = -2.0
        while x < 2.0 - 0.05:
            dx = rng.uniform(0.9, 2.0)
            if 2.0 - (x + dx) < 0.6: dx = 2.0 - x
            if rng.random() < 0.06:
                x += dx; continue
            xa, xb = x + 0.02, x + dx - 0.02; za, zb = z + 0.02, z + dz - 0.02
            cell = rng.choice([ST_M, ST, ST_D, ST_L, ST_M])
            yb = -0.02 + rng.uniform(-0.02, 0.025)
            c = _col(cell, rng.uniform(0.95, 1.1), 0.4)
            _qdn(m, xa, xb, za, zb, yb, cell, cols=[c] * 4)
            # yan (derz ic yuzu)
            dk = _col(cell, 0.5, 0.2)
            m.quad((xa, yb, za), (xa, yb, zb), (xa, 0.04, zb), (xa, 0.04, za), cell, cols=[dk] * 4)
            m.quad((xb, yb, zb), (xb, yb, za), (xb, 0.04, za), (xb, 0.04, zb), cell, cols=[dk] * 4)
            if rng.random() < 0.3:
                cx = rng.uniform(xa + 0.15, xb - 0.15); cz = rng.uniform(za + 0.15, zb - 0.15)
                tube(m, [(cx, yb - 0.012, cz), (cx + rng.uniform(-0.25, 0.25), yb - 0.012, cz + rng.uniform(-0.2, 0.2)), (cx + rng.uniform(-0.3, 0.3), yb - 0.012, cz + rng.uniform(-0.35, 0.35))], 0.018, cell=ST_XD, sides=4, cap=False)
            x += dx
        z += dz
    return m


# ---------------------------------------------------------------- 22-25. TONOZ / KIRIS SETI
def vault_rib(seed=61):
    """Sivri tonoz kaburgasi (4 m aciklik): ayaklar x=+-2 y=0, tepe y=+2.2; kalinlik 0.24, derinlik 0.36."""
    m = WMesh('vault_rib'); rng = random.Random(seed)
    span, rise, n = 4.0, 2.2, 10
    pts = []
    for k in range(n + 1):
        t = k / n
        if t <= 0.5:
            a = t * 2 * math.pi / 2  # 0..pi/2
            x = -(span / 2) * math.cos(a) ** 0.82; y = rise * math.sin(a) ** 0.9
        else:
            a = (1 - t) * 2 * math.pi / 2
            x = (span / 2) * math.cos(a) ** 0.82; y = rise * math.sin(a) ** 0.9
        pts.append(np.array([x, y, 0.0]))
    tube(m, pts, 0.15, cell=ST_L, sides=4, twist=math.pi / 4, cap=True)
    # kaburga uzerinde koyu ince serit (oyma hissi) + kilit tasi
    tube(m, [p + np.array([0, -0.06, 0]) for p in pts[2:-2]], 0.045, cell=ST_D, sides=4, cap=True)
    ellipsoid(m, (0, rise + 0.02, 0), 0.24, cell=ST_M, nu=8, nv=4, sy=0.8, sz=1.1)
    _ring(m, (0, rise + 0.02, 0.16), 0.14, 0.035, cell=BRZ_D, plane='xy', seg=10, sides=4)
    # ayak basliklari (impost)
    for sx in (-1, 1):
        box(m, sx * 1.96 - 0.24, sx * 1.96 + 0.24, 0.0, 0.22, -0.26, 0.26, ST_M, cell_top=ST_L, jitter=0.02, rng=rng)
        box(m, sx * 1.96 - 0.30, sx * 1.96 + 0.30, 0.22, 0.34, -0.30, 0.30, ST_D, jitter=0.02, rng=rng)
    return m


def vault_keystone(seed=62):
    """Tonoz kilit tasi + sarkan madalyon rozet (tepe noktasina)."""
    m = WMesh('vault_keystone'); rng = random.Random(seed)
    box(m, -0.36, 0.36, -0.24, 0.24, -0.22, 0.22, ST_M, cell_top=ST_L, jitter=0.04, rng=rng)
    lathe(m, [(0.30, 0.0), (0.30, -0.07), (0.22, -0.14), (0.10, -0.20), (0.0, -0.26)], 0, 0, -0.24, n=10, cell=ST_L, cap_top=True, cap_bottom=False, flip=True)
    _ring(m, (0, -0.32, 0), 0.24, 0.04, cell=BRZ_D, plane='xz', seg=12, sides=4)
    ellipsoid(m, (0, -0.40, 0), 0.09, cell=GOLD, nu=6, nv=3, sy=0.8)
    return m


def beam_timber_4m(seed=63):
    """Ahsap kiris (4 m, x ekseni): kaba yonlu kutu, iki demir kusak, uc tas konsollar."""
    m = WMesh('beam_timber_4m'); rng = random.Random(seed)
    box(m, -2.0, 2.0, -0.17, 0.17, -0.13, 0.13, WOOD, cell_top=WOOD, jitter=0.0, rng=rng)
    # ust/alt ince katman (oyma serit)
    box(m, -2.0, 2.0, -0.21, -0.17, -0.10, 0.10, WOOD_D)
    for sx in (-1.25, 1.25):
        box(m, sx - 0.07, sx + 0.07, -0.23, 0.20, -0.155, 0.155, IRON)
        for dz in (-0.155, 0.155):
            for dy in (-0.08, 0.08):
                ellipsoid(m, (sx, dy, dz), 0.035, cell=IRON_L, nu=6, nv=3, sz=0.5)
    for sx in (-1, 1):
        box(m, sx * 1.98 - 0.16, sx * 1.98 + 0.16, -0.36, -0.17, -0.16, 0.16, ST_D, jitter=0.03, rng=rng)
    return m


def beam_stone_4m(seed=64):
    """Tas lento (4 m, x ekseni): 3 bloklu, ortada catlak, hafif sarkma; ust yuz duz."""
    m = WMesh('beam_stone_4m'); rng = random.Random(seed)
    xs = [-2.0, -0.72, 0.66, 2.0]
    for i in range(3):
        cell = [ST_M, ST_L, ST_M][i]
        y0 = -0.26 + rng.uniform(-0.02, 0.0); y1 = 0.24 + rng.uniform(-0.015, 0.015)
        box(m, xs[i] + 0.02, xs[i + 1] - 0.02, y0, y1, -0.24, 0.24, cell, cell_top=ST_L, jitter=0.02, rng=rng)
        # alt oyma serit
        box(m, xs[i] + 0.12, xs[i + 1] - 0.12, y0 - 0.05, y0, -0.16, 0.16, ST_D, jitter=0.02, rng=rng)
        tube(m, [(-0.1, -0.30, 0.25), (-0.22, -0.2, 0.25), (-0.05, -0.05, 0.25), (-0.18, 0.1, 0.25)], 0.02, cell=ST_XD, sides=4, cap=False)
    return m


# ---------------------------------------------------------------- 26+. TONOZ KEMERI KITI (voussoir + yarim kilit + tepe rozeti + ayak)
# Eski tek parca `vault_rib` tavan yuksekligine gore 4-6x geriliyor, acik bej "geyik boynuzu" gibi okunuyordu.
# Yeni kemer: iki merkezli sivri yay uzerine dizilen tas kama bloklar (voussoir). Sablon blogun yarim kama acisi
# beta0 = 5 derece (2*beta0 = 10 derece), intrados kirisi 1.0 m (x -0.5..0.5, y = 0). C# her blogu yayin acisina
# gore olcekler: sx = 2R sin(dthb/2), sy = sx*tan(beta0)/tan(dthb/2), sz = sx  (dthb = dth*(1-V_GAP)).
# Boylece kama acisi tam oturur, germe bozulmasi olmaz. Bloklar arasinda %2 derz boslugu + koyu harç dili vardir.
# Sablon ekseni: x = yay tegeti, y = disa radyal (intrados y=0, ekstrados y=T), z = derinlik (kalinlik).
V_BETA0 = math.radians(5.0)
V_TAN0 = math.tan(V_BETA0)
V_RNOM = 0.5 / V_TAN0          # 5.715 m: kama kenarlarinin kesisim noktasi (y = -V_RNOM)
V_GAP = 0.02                   # derz boslugu orani (GeometryKit.cs VaultGap ile ayni)


def _v_hw(y):
    """Kama sablonunun y yuksekligindeki yarim genisligi (intrados y=0'da 0.5)."""
    return (V_RNOM + y) * V_TAN0


def _vq(m, pts, cell, ref, cols=None, uvs=None):
    """Dortgen; normali ref (govde ici) noktasindan disa bakacak sekilde yonlendirilir."""
    P = [np.asarray(p, float) for p in pts]
    n = np.cross(P[1] - P[0], P[2] - P[0])
    c = (P[0] + P[1] + P[2] + P[3]) / 4.0
    if float(np.dot(n, c - np.asarray(ref, float))) < 0.0:
        P = P[::-1]
        if cols is not None: cols = cols[::-1]
        if uvs is not None: uvs = uvs[::-1]
    m.quad(P[0], P[1], P[2], P[3], cell, uvs=uvs, cols=cols)


def _vt(m, pts, cell, ref, cols=None, uvs=None):
    """Ucgen; normali ref noktasindan disa bakar."""
    P = [np.asarray(p, float) for p in pts]
    n = np.cross(P[1] - P[0], P[2] - P[0])
    c = (P[0] + P[1] + P[2]) / 3.0
    if float(np.dot(n, c - np.asarray(ref, float))) < 0.0:
        P = P[::-1]
        if cols is not None: cols = cols[::-1]
        if uvs is not None: uvs = uvs[::-1]
    if uvs is None:
        uvs = [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0)]
    if cols is None:
        cols = [_col(cell, 1.0, 0.5)] * 3
    m.tri(P[0], P[1], P[2], auv(cell, *uvs[0]), auv(cell, *uvs[1]), auv(cell, *uvs[2]), col=(cols[0], cols[1], cols[2]))


def _v_wedge(m, T, zf, yb, zs, y0, cells, ref, plug=True, plug_cell=None, plug_yp=0.010):
    """Kapali kama blok (6 kenarli kesit x iki radyal uc) + +x ucunda koyu harç dili (derz).
    cells: (face, bevel, soffit, end, top). Kesit (z,y): (zf,T) (zf,yb) (zs,y0) (-zs,y0) (-zf,yb) (-zf,T).
    Ucgen: 6 yan dortgen (12) + 2 uc (4+4) + harç dili (5 dortgen = 10) = 30.
    Harç dili, kesitin `inset` kadar iceri gomulmus kopyasidir; boylece derz yuzeyden tasmaz,
    disaridan koyu ve hafif girintili bir oluk (golge cizgisi) olarak okunur."""
    c_face, c_bev, c_sof, c_end, c_top = cells
    prof = [(zf, T), (zf, yb), (zs, y0), (-zs, y0), (-zf, yb), (-zf, T)]
    ec = [c_face, c_bev, c_sof, c_bev, c_face, c_top]
    es = [1.00, 1.07, 0.80, 1.07, 1.00, 0.52]        # yuz / pah / alt yuz golgelemesi (vertex color; Unity atlas hucresini kullanir)
    k = len(prof)
    for i in range(k):
        z0, ya = prof[i]; z1, yb_ = prof[(i + 1) % k]
        h0, h1 = _v_hw(ya), _v_hw(yb_)
        pts = [(-h0, ya, z0), (h0, ya, z0), (h1, yb_, z1), (-h1, yb_, z1)]
        cc = [_col(ec[i], es[i], 0.15 if j < 2 else 0.85) for j in range(4)]
        _vq(m, pts, ec[i], ref, cols=cc)
    for sx in (-1.0, 1.0):
        cap = [(sx * _v_hw(y), y, z) for (z, y) in prof]
        for t in range(1, k - 1):
            cc = [_col(c_end, 0.62, v) for v in (0.5, 0.2, 0.85)]
            _vt(m, [cap[0], cap[t], cap[t + 1]], c_end, ref, cols=cc)
    if plug:
        pc = plug_cell if plug_cell is not None else MORTAR_D
        d = plug_yp                                        # girinti (yerel birim; sx/sy ile ~1.5-2.5 cm)
        ip = [prof[0]]
        for i in range(1, k - 1):                          # 1..4: yuz, pah, alt yuz, pah (kose noktalari iceri)
            # kose normali: iki komsu kenarin disa normallerinin toplami
            n1 = _v_n2(prof[i][0] - prof[i - 1][0], prof[i][1] - prof[i - 1][1])
            n2 = _v_n2(prof[i + 1][0] - prof[i][0], prof[i + 1][1] - prof[i][1])
            nz, ny = n1[0] + n2[0], n1[1] + n2[1]
            ln = math.hypot(nz, ny) or 1.0
            ip.append((prof[i][0] + nz / ln * d, prof[i][1] + ny / ln * d))
        ip.append(prof[k - 1])
        h = _v_hw(ip[2][1])
        x0, x1 = h - 0.030, h + 0.060
        for i in range(1, k):                              # 5 gorunur kenar: yuz, pah, alt yuz, pah, yuz
            z0, ya = ip[i - 1]; z1, yb_ = ip[i]
            h0, h1 = _v_hw(ya), _v_hw(yb_)
            cc = [_col(pc, 0.92, 0.2 if j < 2 else 0.8) for j in range(4)]
            _vq(m, [(x0, ya, z0), (x1, ya, z0), (x1, yb_, z1), (x0, yb_, z1)], pc, ref, cols=cc)


def _v_n2(dz, dy):
    """(z,y) duzleminde saat yonunde giden kesit kenarinin disa bakan birim normali."""
    ln = math.hypot(dz, dy) or 1.0
    return (-dy / ln, dz / ln)


def _v_boss_face(m, zf, yb, T, out, c_top, c_side, ref, raise_=0.042, xh=0.30, yh=0.118):
    """Yuzde kabartma eskenar dortgen (kesik piramit: ust yuz kucuk, yanlar egimli): 4 yan + ust = 10 ucgen."""
    ym = (yb + T) * 0.5
    base = [(xh, ym, out * zf), (0.0, ym + yh, out * zf), (-xh, ym, out * zf), (0.0, ym - yh, out * zf)]
    top = [(p[0] * 0.62, ym + (p[1] - ym) * 0.62, out * (zf + raise_)) for p in base]
    for i in range(4):
        j = (i + 1) % 4
        cs = [_col(c_side, 0.95, 0.3), _col(c_side, 0.95, 0.3), _col(c_side, 1.05, 0.9), _col(c_side, 1.05, 0.9)]
        _vq(m, [base[i], base[j], top[j], top[i]], c_side, ref, cols=cs)
    cc = [_col(c_top, 1.05, v) for v in (0.2, 0.9, 0.9, 0.2)]
    _vq(m, top, c_top, ref, cols=cc)


def _voussoir(name, T, zf, yb, zs, cells, boss=None):
    m = WMesh(name)
    ref = (0.0, T * 0.45, 0.0)
    _v_wedge(m, T, zf, yb, zs, 0.0, cells, ref)
    if boss is not None:
        _v_boss_face(m, zf, yb, T, 1.0, boss[0], boss[1], ref, raise_=0.030, xh=0.26, yh=0.100)
        _v_boss_face(m, zf, yb, T, -1.0, boss[0], boss[1], ref, raise_=0.030, xh=0.26, yh=0.100)
    return m


def vault_voussoir_a():
    """Kama blok a: orta ton (yuz ST_M, pah 0/5, alt yuz ST_D)."""
    return _voussoir('vault_voussoir_a', 0.360, 0.190, 0.100, 0.085, (ST_M, (0, 5), ST_D, ST_D, ST_XD))


def vault_voussoir_b():
    """Kama blok b: koyu-iri yuz (6/3), acik pah (1/3), alt yuz 0/5."""
    return _voussoir('vault_voussoir_b', 0.355, 0.184, 0.092, 0.093, ((6, 3), (1, 3), (0, 5), ST_XD, ST_XD))


def vault_voussoir_c():
    """Kama blok c: koyu blok (yuz 0/0) + yuzlerde kucuk pahli kabartma (acik tas). 40 ucgen."""
    return _voussoir('vault_voussoir_c', 0.366, 0.196, 0.108, 0.078, ((0, 0), ST_M, ST_XD, ST_D, ST_XD),
                     boss=((1, 3), (0, 5)))


def _keystone(name, T, zf, yb, zs, y0, cells, c_boss, c_bside):
    m = WMesh(name)
    ref = (0.0, T * 0.45, 0.0)
    _v_wedge(m, T, zf, yb, zs, y0, cells, ref)
    _v_boss_face(m, zf, yb, T, 1.0, c_boss, c_bside, ref)
    _v_boss_face(m, zf, yb, T, -1.0, c_boss, c_bside, ref)
    return m


def vault_keystone_a():
    """Yarim kilit tasi a: kalin (T 0.40), 3.5 cm sarkan, yuzlerde kabartma eskenar dortgen. 46 ucgen."""
    return _keystone('vault_keystone_a', 0.400, 0.215, 0.115, 0.098, -0.035, (ST_M, (0, 5), ST_D, ST_D, ST_XD), (1, 5), (0, 5))


def vault_keystone_b():
    return _keystone('vault_keystone_b', 0.396, 0.210, 0.108, 0.104, -0.030, ((6, 3), (1, 3), (0, 5), ST_XD, ST_XD), (0, 6), (0, 5))


def vault_keystone_c():
    return _keystone('vault_keystone_c', 0.404, 0.220, 0.122, 0.092, -0.040, ((0, 0), ST_M, ST_XD, ST_D, ST_XD), (0, 1), (0, 5))


def vault_boss(seed=67):
    """Tepe rozeti: iki yarim kilit tasinin birlestigi yerde sarkan pahli elmas (oktahedron, 8 ucgen)."""
    m = WMesh('vault_boss')
    eq = [(0.27, 0.12), (0.0, 0.37), (-0.27, 0.12), (0.0, -0.34)]     # (x, y) ekvator: alt uc uzun sarkan damla
    ctr = (0.0, 0.12, 0.0)
    for i in range(4):
        j = (i + 1) % 4
        up = i in (0, 1)                                              # ust iki yuz acik tas, alt iki yuz koyu
        cell = ST_M if up else ST_D
        cc = [_col(cell, 1.06 if up else 0.86, v) for v in (0.2, 0.8, 0.5)]
        _vt(m, [(eq[i][0], eq[i][1], 0.25), (eq[j][0], eq[j][1], 0.25), (0.0, 0.12, 0.25)], cell, ctr, cols=cc)
        _vt(m, [(eq[i][0], eq[i][1], -0.25), (eq[j][0], eq[j][1], -0.25), (0.0, 0.12, -0.25)], cell, ctr, cols=cc)
    return m


def vault_impost(seed=68):
    """Kemer ayagi (impost): koyu taban + cikinti kusak + acik ust blok. 32 ucgen, taban kapali."""
    m = WMesh('vault_impost'); rng = random.Random(seed)
    box(m, -0.62, 0.62, 0.0, 0.30, -0.30, 0.30, ST_D, skip=('bottom',), shade=0.95, cell_top=ST_D)
    box(m, -0.66, 0.66, 0.30, 0.38, -0.34, 0.34, ST_XD, shade=1.0, cell_top=ST_XD)
    box(m, -0.50, 0.50, 0.36, 0.52, -0.22, 0.22, ST_M, skip=('bottom',), shade=1.0, cell_top=ST_D)
    return m


# ---------------------------------------------------------------- kayit
PIECES = [
    ('banner_tatter', lambda: banner_tatter()),
    ('banner_rune', lambda: banner_rune()),
    ('cage_hanging', lambda: cage_hanging()),
    ('brazier_stand', lambda: brazier_stand()),
    ('brazier_bowl', lambda: brazier_bowl()),
    ('sarcophagus_cracked', lambda: sarcophagus_cracked()),
    ('sarcophagus_open', lambda: sarcophagus_open()),
    ('column_broken', lambda: column_broken()),
    ('column_stump', lambda: column_stump()),
    ('colonnade_broken', lambda: colonnade_broken()),
    ('ice_cluster', lambda: ice_cluster()),
    ('ice_wall', lambda: ice_wall()),
    ('root_curtain', lambda: root_curtain()),
    ('root_wall', lambda: root_wall()),
    ('root_mound', lambda: root_mound()),
    ('tile_floor_slab_a', lambda: tile_floor_slab_a()),
    ('tile_floor_slab_b', lambda: tile_floor_slab_b()),
    ('tile_floor_slab_c', lambda: tile_floor_slab_c()),
    ('tile_floor_broken', lambda: tile_floor_broken()),
    ('tile_floor_moss', lambda: tile_floor_moss()),
    ('tile_floor_tomb', lambda: tile_floor_tomb()),
    ('tile_ceiling_coffer_a', lambda: tile_ceiling_coffer(51, 'tile_ceiling_coffer_a')),
    ('tile_ceiling_coffer_b', lambda: tile_ceiling_coffer(52, 'tile_ceiling_coffer_b')),
    ('tile_ceiling_plain', lambda: tile_ceiling_plain()),
    ('vault_rib', lambda: vault_rib()),
    ('vault_keystone', lambda: vault_keystone()),
    ('vault_voussoir_a', lambda: vault_voussoir_a()),
    ('vault_voussoir_b', lambda: vault_voussoir_b()),
    ('vault_voussoir_c', lambda: vault_voussoir_c()),
    ('vault_keystone_a', lambda: vault_keystone_a()),
    ('vault_keystone_b', lambda: vault_keystone_b()),
    ('vault_keystone_c', lambda: vault_keystone_c()),
    ('vault_boss', lambda: vault_boss()),
    ('vault_impost', lambda: vault_impost()),
    ('beam_timber_4m', lambda: beam_timber_4m()),
    ('beam_stone_4m', lambda: beam_stone_4m()),
]

if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), 'out_props')
    os.makedirs(out, exist_ok=True)
    only = sys.argv[2].split(',') if len(sys.argv) > 2 and sys.argv[2] != '-' else None
    # --unity DIR: Unity kopyasi (vertex color'siz; GeometryKitBuilder WallBaysV3 icindeki bay3_* disi OBJ'leri 'wb:' prop olarak okur)
    uni = None
    if '--unity' in sys.argv:
        uni = sys.argv[sys.argv.index('--unity') + 1]; os.makedirs(uni, exist_ok=True)
    for name, fn in PIECES:
        if only and name not in only: continue
        m = fn(); mn, mx = m.bounds()
        m.save(os.path.join(out, name + '.obj'), mtl='wall_bay.mtl', usemtl='wall', vc=True,
               header='PropsV3 %s (atlas wall_atlas_v2)' % name, title='Hexwrath PropsV3 - prop/doseme/tonoz seti (docs/art/geometry/wallgen)')
        if uni:
            m.save(os.path.join(uni, 'p3_' + name + '.obj'), mtl='wall_bay.mtl', usemtl='wall', vc=False,
                   header='PropsV3 %s (atlas wall_atlas_v2)' % name, title='Hexwrath PropsV3 - prop/doseme/tonoz seti (docs/art/geometry/wallgen)')
        print('%-22s %5d ucgen  x[%.2f,%.2f] y[%.2f,%.2f] z[%.2f,%.2f]  %d KB' % (name, m.count(), mn[0], mx[0], mn[1], mx[1], mn[2], mx[2], os.path.getsize(os.path.join(out, name + '.obj')) // 1024))
