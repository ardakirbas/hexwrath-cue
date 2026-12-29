#!/usr/bin/env python3
"""PropsV3b: eksik prop'lar (11) + zayif 4 heykelin elden gecirilmis surumleri (statue_*_v2, 4; <=3k ucgen).
Ayni atlas wall_atlas_v2.png, ayni p3_ semasi. Taban y=0, on yuz +z, duvar arkası z~0.
Kullanim: python3 props_v3b.py [out_props] [ad,ad,...| -] [--unity DIR]
"""
import math, random, os, sys
import numpy as np
from wmesh import WMesh, auv, cell_rgb, rot_y, rot_x, rot_z, trans
from prims import lathe as _L0, tube as _T0, ellipsoid, box, prism as _P0, _col
from statues import (_ring as _R0, _shade, _merge, _xf, ST, ST_L, ST_D, ST_M, ST_W, ST_XD, BRZ, BRZ_D, GOLD,
                     WOOD, WOOD_D, IRON, IRON_L, BONE, BONE_L, RED, RED_L, FIRE, FIRE_D, MOSS, MOSS_D)
from wmesh import GLASS, GLASS_L, ICE, ICE_D
from props_v3 import _jag_top as _JT0, _disc as _D0

# ================================================================ DISA BAKAN YUZ NORMALLERI
# prims.lathe (yukselen profil), prims.tube, statues._ring, _jag_top, _disc eski cagrilarda ice bakan
# winding uretiyor (onizlemeler iki yuzlu render ettigi icin gorunmuyordu; Unity _Cull:2 ile yuzler kaybolur).
# Bu turdaki TUM yeni parcalar tek yuzlu (dis normal) uretilsin diye sarmalayicilar: primle uret, gerekirse ters cevir.
def _signed_vol(sub):
    P = np.asarray(sub.p)
    return float((P[:, 0] * np.cross(P[:, 1], P[:, 2])).sum() / 6.0)


def _flip_into(dst, sub, force=False):
    flip = force or _signed_vol(sub) < 0.0
    for ti in range(len(sub.p)):
        a, b, c = sub.p[ti]; ua, ub, uc = sub.uv[ti]; ca, cb, cc = sub.c[ti]
        if flip:
            dst.tri(a, c, b, ua, uc, ub, col=(ca, cc, cb))
        else:
            dst.tri(a, b, c, ua, ub, uc, col=(ca, cb, cc))


def lathe(m, prof, cx, cz, y0=0.0, **kw):
    sub = WMesh('l'); _L0(sub, prof, cx, cz, y0, **kw); _flip_into(m, sub, force=True)


def tube(m, path, radii, **kw):
    sub = WMesh('t'); _T0(sub, path, radii, **kw); _flip_into(m, sub, force=True)


def prism(m, rb, rt, **kw):
    sub = WMesh('p'); _P0(sub, rb, rt, **kw); _flip_into(m, sub)


def _ring(m, c, R, r, cell=BRZ, plane='xy', seg=12, sides=5):
    sub = WMesh('r'); _R0(sub, c, R, r, cell=cell, plane=plane, seg=seg, sides=sides); _flip_into(m, sub, force=True)


def _jag_top(m, cx, cz, y, r, rng, cell, **kw):
    sub = WMesh('j'); _JT0(sub, cx, cz, y, r, rng, cell, **kw); _flip_into(m, sub, force=True)


def _disc(m, c, r, cell, n=8, up=True, shade=1.0):
    sub = WMesh('d'); _D0(sub, c, r, cell, n=n, up=up, shade=shade); _flip_into(m, sub, force=True)


def _shaft(m, cx, cz, r, y0, y1, cell, rng, n=10, shade_fn=None, taper=0.92, jag=True, hmax=0.3, ybreak=None):
    """Sutun govdesi (disa bakan normal): tabanda r, ustte r*taper; ust kirik ya da duz."""
    yb = y1 if ybreak is None else ybreak
    prof = [(r, y0), (r * 0.99, y0 + (yb - y0) * 0.35), (r * (0.5 + 0.5 * taper), y0 + (yb - y0) * 0.7), (r * taper, yb)]
    lathe(m, prof, cx, cz, 0.0, n=n, cell=cell, cap_top=not jag, cap_bottom=False, shade_fn=shade_fn or _shade(cell))
    if jag:
        _jag_top(m, cx, cz, yb, r * taper, rng, cell, hmax=hmax, n=n)

# ================================================================ yardimcilar
def _flame(m, x, y, z, h=0.30, r=0.07, n=5, cell=FIRE, lean=(0.0, 0.0)):
    lathe(m, [(r, 0.0), (r * 0.62, h * 0.45), (0.0, h)], x + lean[0], z + lean[1], y, n=n, cell=cell, cap_top=False, cap_bottom=False)


def _firebed(m, rng, x, y, z, r=0.16, n=5, h=(0.18, 0.34)):
    ellipsoid(m, (x, y, z), r, cell=FIRE_D, nu=8, nv=3, sy=0.32)
    for k in range(n):
        a = 2 * math.pi * k / n + rng.uniform(-0.3, 0.3); rr = r * rng.uniform(0.15, 0.62)
        _flame(m, x + math.cos(a) * rr, y + 0.02, z + math.sin(a) * rr, h=rng.uniform(*h), r=rng.uniform(0.05, 0.085), cell=FIRE if k % 2 == 0 else GOLD,
               lean=(rng.uniform(-0.02, 0.02), rng.uniform(-0.02, 0.02)))


def _shield(m, c, w, h, cell=ST_M, rim=BRZ_D, boss=BRZ, rune=None, thick=0.07, n_rim=6, dome=0.09, k=1.0):
    """Sivri altli (heater) kalkan: disbukey on yuz (fan) + rim + kabartma. c = merkez, +z'ye bakar."""
    c = np.asarray(c, float)
    # dis hat (saat yonunde degil, CCW: sag ust -> sol ust -> sol yan -> alt uc -> sag yan)
    out = [(w, h * 0.62), (w * 0.55, h * 0.86), (0.0, h * 0.92), (-w * 0.55, h * 0.86), (-w, h * 0.62),
           (-w * 0.92, h * 0.05), (-w * 0.62, -h * 0.42), (-w * 0.28, -h * 0.74), (0.0, -h * 0.98),
           (w * 0.28, -h * 0.74), (w * 0.62, -h * 0.42), (w * 0.92, h * 0.05)]
    out = out[::-1]
    rimP = [c + np.array([p[0] * k, p[1] * k, 0.0]) for p in out]
    midP = [c + np.array([p[0] * 0.74 * k, p[1] * 0.74 * k, dome * 0.72]) for p in out]
    top = c + np.array([0, 0, dome])
    cc_r = _col(rim, 1.0, 0.6); cc_m = _col(cell, 1.0, 0.55)
    n = len(out)
    for i in range(n):
        j = (i + 1) % n
        m.quad(rimP[i], rimP[j], midP[j], midP[i], rim, cols=[cc_r] * 4)
        m.tri(midP[i], midP[j], top, auv(cell, .3, .3), auv(cell, .7, .3), auv(cell, .5, .8), col=(cc_m, cc_m, cc_m))
    # arka yuz (duz, koyu) + yan
    back = [p - np.array([0, 0, thick]) for p in rimP]
    m.poly(back[::-1], ST_D, cols=[_col(ST_D, 0.7, 0.4)] * n)
    dk = _col(rim, 0.55, 0.3)
    for i in range(n):
        j = (i + 1) % n
        m.quad(rimP[j], rimP[i], back[i], back[j], rim, cols=[dk] * 4)
    # gulse + percinler
    if boss is not None:
        ellipsoid(m, c + np.array([0, h * 0.05, dome + 0.01]), w * 0.22, cell=boss, nu=8, nv=4, sz=0.55)
    for i in range(0, n, max(1, n // n_rim)):
        p = c + np.array([out[i][0] * 0.86 * k, out[i][1] * 0.86 * k, 0.035])
        ellipsoid(m, p, w * 0.06, cell=GOLD, nu=5, nv=3, sz=0.5)
    if rune is not None:
        # altin cit: dikey + capraz kollar (kalkan yuzeyi uzerinde ince tube)
        for (a, b) in [((0, h * 0.55), (0, -h * 0.55)), ((-w * 0.45, h * 0.28), (w * 0.45, h * 0.28)), ((-w * 0.30, -h * 0.18), (w * 0.30, -h * 0.18))]:
            pa = c + np.array([a[0] * k, a[1] * k, dome * 0.86 + 0.012]); pb = c + np.array([b[0] * k, b[1] * k, dome * 0.86 + 0.012])
            tube(m, [pa, pb], w * 0.05, cell=rune, sides=4, cap=True)


def _feather(m, base, tip, w, cell, cc=None, bend=None):
    """Tek tuy: tabanda dar, ortada genis, ucu sivri (4 kenarli yassi kutu, hafif kavisli)."""
    base = np.asarray(base, float); tip = np.asarray(tip, float)
    d = tip - base; L = np.linalg.norm(d); dn = d / max(L, 1e-9)
    side = np.cross(dn, np.array([0.0, 0.0, 1.0]))
    if np.linalg.norm(side) < 1e-3: side = np.cross(dn, np.array([0.0, 1.0, 0.0]))
    side = side / np.linalg.norm(side)
    nrm = np.cross(side, dn)
    mid = base + d * 0.55 + (np.asarray(bend, float) if bend is not None else 0)
    cc = cc if cc is not None else _col(cell, 1.0, 0.6)
    def ring(p, hw, ht):
        return [p + side * hw + nrm * ht, p - side * hw + nrm * ht, p - side * hw - nrm * ht, p + side * hw - nrm * ht]
    r0 = ring(base, w * 0.32, w * 0.16); r1 = ring(mid, w, w * 0.26); r2 = ring(tip, w * 0.06, w * 0.06)
    for (A, B) in ((r0, r1), (r1, r2)):
        for i in range(4):
            j = (i + 1) % 4
            # dis normal: B-A yonu ile cevre
            m.quad(A[i], A[j], B[j], B[i], cell, cols=[cc] * 4) if np.dot(np.cross(A[j] - A[i], B[i] - A[i]), A[i] + A[j] + B[i] + B[j] - 4 * (base + mid + tip) / 3) > 0 else m.quad(A[j], A[i], B[i], B[j], cell, cols=[cc] * 4)


def _face(m, c, s=1.0, cell=ST_L, brow=True, beard=None, hair=None, eyes=True):
    """Kaba ama okunur yuz: kafa kure + burun + kas cikintisi + goz cukurlari (+ sakal/sac). c = kafa merkezi."""
    c = np.asarray(c, float)
    ellipsoid(m, c, 0.20 * s, cell=cell, nu=10, nv=6, sy=1.16, sz=0.95)
    # cene
    ellipsoid(m, c + np.array([0, -0.135 * s, 0.065 * s]), 0.105 * s, cell=cell, nu=8, nv=4, sy=0.85, sz=0.95)
    # burun
    tube(m, [c + np.array([0, 0.035 * s, 0.165 * s]), c + np.array([0, -0.045 * s, 0.215 * s]), c + np.array([0, -0.075 * s, 0.185 * s])], [0.028 * s, 0.040 * s, 0.030 * s], cell=cell, sides=4)
    if brow:
        box(m, c[0] - 0.15 * s, c[0] + 0.15 * s, c[1] + 0.045 * s, c[1] + 0.085 * s, c[2] + 0.135 * s, c[2] + 0.185 * s, cell, jitter=0.0)
    if eyes:
        for sx in (-1, 1):
            ellipsoid(m, c + np.array([sx * 0.085 * s, 0.0, 0.155 * s]), 0.040 * s, cell=ST_XD, nu=6, nv=3, sy=0.55, sz=0.45)
    if hair is not None:
        ellipsoid(m, c + np.array([0, 0.055 * s, -0.075 * s]), 0.215 * s, cell=hair, nu=10, nv=5, sy=1.05, sz=0.95)
        for sx in (-1, 1):
            ellipsoid(m, c + np.array([sx * 0.175 * s, -0.06 * s, -0.02 * s]), 0.11 * s, cell=hair, nu=7, nv=4, sy=1.35, sz=0.9)
    if beard is not None:
        ellipsoid(m, c + np.array([0, -0.225 * s, 0.085 * s]), 0.115 * s, cell=beard, nu=8, nv=4, sy=1.7, sz=0.75)
        tube(m, [c + np.array([0, -0.33 * s, 0.11 * s]), c + np.array([0, -0.52 * s, 0.14 * s])], [0.07 * s, 0.012 * s], cell=beard, sides=5)


# ================================================================ A. EKSIK PROP'LAR
# ---------------------------------------------------------------- 1. MESALE (duvar): tas konsol + demir dirsek + bakir sepet + alev
def torch_wall(seed=71):
    """Duvara monteli mesale: y=0 montaj noktasi, duvar z=0; sepet z~0.42, alev ucu y~0.8."""
    m = WMesh('torch_wall'); rng = random.Random(seed)
    box(m, -0.13, 0.13, -0.16, 0.24, -0.02, 0.06, ST_D, jitter=0.04, rng=rng)                 # tas arkalik
    box(m, -0.09, 0.09, -0.10, 0.18, 0.06, 0.11, ST_M, jitter=0.03, rng=rng)
    # demir dirsek: arkadan one, sonra yukari kivrilir
    tube(m, [(0, 0.04, 0.08), (0, 0.00, 0.24), (0, 0.02, 0.38), (0, 0.12, 0.43), (0, 0.20, 0.43)], [0.040, 0.040, 0.038, 0.036, 0.040], cell=IRON, sides=5)
    tube(m, [(0, 0.20, 0.09), (0, 0.10, 0.22), (0, 0.01, 0.31)], [0.028, 0.026, 0.024], cell=IRON, sides=5)   # alt payanda
    # sepet (lathe, cx=0 cz=0.43)
    lathe(m, [(0.05, 0.0), (0.10, 0.02), (0.15, 0.07), (0.185, 0.15), (0.19, 0.18)], 0.0, 0.43, 0.20, n=8, cell=BRZ_D, cap_top=False, cap_bottom=True, shade_fn=_shade(BRZ_D))
    _ring(m, (0, 0.38, 0.43), 0.185, 0.022, cell=BRZ, plane='xz', seg=10, sides=4)
    for k in range(4):   # sepet uzerinde ince demir kusaklar
        a = math.pi * k / 4 + math.pi / 8
        tube(m, [(math.cos(a) * 0.19, 0.20, 0.43 + math.sin(a) * 0.19), (math.cos(a) * 0.15, 0.27, 0.43 + math.sin(a) * 0.15)], 0.018, cell=IRON, sides=4)
    _firebed(m, rng, 0.0, 0.36, 0.43, r=0.145, n=4, h=(0.20, 0.36))
    return m


# ---------------------------------------------------------------- 2. MESALE (ayakli): ince demir direk, uc demir ayak, zincir halkalari
def torch_stand(seed=72):
    """Zemine dik mesale: 2.15 m; ince direk, uc ayak, bakir sepet, alev."""
    m = WMesh('torch_stand'); rng = random.Random(seed)
    lathe(m, [(0.30, 0.0), (0.30, 0.06), (0.24, 0.10), (0.14, 0.15), (0.09, 0.19)], 0, 0, 0.0, n=8, cell=ST_D, cap_top=True, cap_bottom=False, shade_fn=_shade(ST_D))
    for k in range(3):   # uc demir ayak: kaideden direge
        a = 2 * math.pi * k / 3 + 0.5
        tube(m, [(math.cos(a) * 0.30, 0.10, math.sin(a) * 0.30), (math.cos(a) * 0.26, 0.30, math.sin(a) * 0.26), (math.cos(a) * 0.07, 0.46, math.sin(a) * 0.07)], [0.032, 0.028, 0.026], cell=IRON, sides=5)
    tube(m, [(0, 0.15, 0), (0, 0.80, 0), (0, 1.45, 0), (0, 1.86, 0)], [0.052, 0.044, 0.042, 0.050], cell=IRON, sides=6)
    for y in (0.50, 0.95, 1.40):    # direk bogumlari
        _ring(m, (0, y, 0), 0.058, 0.022, cell=IRON_L, plane='xz', seg=8, sides=4)
    _ring(m, (0.07, 1.62, 0), 0.055, 0.018, cell=IRON_L, plane='yz', seg=8, sides=4)
    # sepet
    lathe(m, [(0.06, 0.0), (0.12, 0.03), (0.21, 0.10), (0.265, 0.20), (0.27, 0.24)], 0, 0, 1.86, n=8, cell=BRZ_D, cap_top=False, cap_bottom=True, shade_fn=_shade(BRZ_D))
    _ring(m, (0, 2.09, 0), 0.27, 0.028, cell=BRZ, plane='xz', seg=10, sides=4)
    _firebed(m, rng, 0.0, 2.06, 0.0, r=0.20, n=5, h=(0.26, 0.46))
    return m


# ---------------------------------------------------------------- 3. SILAH / KALKAN ASKISI (duvarda, 1.8 x 2.5)
def weapon_rack(seed=73):
    """Ahsap arkalik + demir kancalar: mizrak, kilic, kalkan, migfer; duvar z=0, one +z."""
    m = WMesh('weapon_rack'); rng = random.Random(seed)
    # arkalik: uc dikey tahta + iki yatay kusak
    for x0 in (-0.86, -0.30, 0.26):
        box(m, x0, x0 + 0.56, 0.52, 2.20, 0.0, 0.06, WOOD, jitter=0.015, rng=rng)
    for y in (0.62, 1.22, 1.98):
        box(m, -0.90, 0.90, y, y + 0.09, 0.055, 0.095, IRON, jitter=0.01, rng=rng)
        for x in (-0.84, 0.84):
            ellipsoid(m, (x, y + 0.045, 0.10), 0.028, cell=IRON_L, nu=5, nv=3, sz=0.6)
    # kancalar
    for x in (-0.62, -0.20, 0.24, 0.62):
        tube(m, [(x, 1.86, 0.07), (x, 1.86, 0.20), (x, 1.94, 0.235)], [0.026, 0.024, 0.020], cell=IRON_L, sides=5)
        tube(m, [(x, 1.34, 0.07), (x, 1.34, 0.19), (x, 1.41, 0.22)], [0.024, 0.022, 0.018], cell=IRON_L, sides=5)
    # mizrak (sagda, hafif egik dayali)
    tube(m, [(0.70, 0.02, 0.20), (0.66, 1.20, 0.15), (0.60, 2.32, 0.12)], [0.030, 0.030, 0.028], cell=WOOD, sides=6)
    tube(m, [(0.60, 2.32, 0.12), (0.59, 2.50, 0.12), (0.585, 2.74, 0.115)], [0.040, 0.060, 0.004], cell=IRON_L, sides=4, twist=math.pi / 4)
    _ring(m, (0.60, 2.28, 0.12), 0.05, 0.018, cell=BRZ_D, plane='xz', seg=8, sides=4)
    # kilic (ortada, kabzasi yukarida, iki kancaya yasli)
    box(m, -0.245, -0.155, 0.78, 1.78, 0.135, 0.175, IRON_L)                 # bicak
    tube(m, [(-0.20, 0.80, 0.155), (-0.20, 0.62, 0.155)], [0.050, 0.004], cell=IRON_L, sides=4, twist=math.pi / 4)   # uc
    box(m, -0.36, -0.04, 1.78, 1.85, 0.12, 0.19, BRZ)                        # siperlik
    tube(m, [(-0.20, 1.85, 0.155), (-0.20, 2.08, 0.155)], [0.034, 0.032], cell=WOOD_D, sides=6)   # kabza
    ellipsoid(m, (-0.20, 2.12, 0.155), 0.055, cell=GOLD, nu=7, nv=4)
    # kalkan (solda, biraz egik)
    sub = WMesh('sh'); _shield(sub, (0, 0, 0), 0.36, 0.44, cell=ST_M, rim=BRZ_D, boss=BRZ, rune=GOLD, k=1.0, n_rim=6)
    _merge(m, _xf(sub, trans(-0.52, 1.30, 0.13) @ rot_y(-0.10) @ rot_z(0.06)))
    # migfer (ust orta, kancada)
    lathe(m, [(0.17, 0.0), (0.19, 0.06), (0.18, 0.16), (0.13, 0.25), (0.0, 0.30)], 0.10, 0.30, 1.86, n=8, cell=ST_M, cap_top=False, cap_bottom=False, shade_fn=_shade(ST_M))
    box(m, 0.07, 0.13, 1.93, 2.06, 0.27, 0.32, ST_L)
    return m


# ---------------------------------------------------------------- 4. KIRIK MERDIVEN BASAMAKLARI (2.0 m genis, 4 basamak + kirik yan)
def stairs_broken(seed=74):
    """Tas merdiven: 4 basamak yukselen, sag yani kirik, basamaklarda catlak + moloz."""
    m = WMesh('stairs_broken'); rng = random.Random(seed)
    rise, run = 0.22, 0.36
    for i in range(4):
        y1 = rise * (i + 1); z0 = i * run; z1 = z0 + run + (0.10 if i == 3 else 0.0)
        if i < 3:
            xa, xb = -0.95, 0.95
        else:
            xa, xb = -0.95, 0.55                      # ust basamak sagda kirik
        # basamak blogu (on yuz + ust)
        box(m, xa, xb, max(0.0, y1 - 0.30), y1, z0, z1, ST_M if i % 2 else ST, cell_top=ST_L, jitter=0.025, rng=rng)
        # burun cizgisi (acik tas serit)
        box(m, xa + 0.01, xb - 0.01, y1 - 0.045, y1 - 0.02, z1 - 0.03, z1 + 0.012, ST_L)
        if i == 3:   # kirik uc: duzensiz kirik taslar
            for k in range(3):
                xx = xb + rng.uniform(0.02, 0.3); s = rng.uniform(0.07, 0.14)
                box(m, xx - s, xx + s, y1 - 0.30 + rng.uniform(-0.05, 0.04), y1 - rng.uniform(0.02, 0.12), z0 + rng.uniform(0.0, 0.2) - s, z0 + 0.2 + s, ST_D, jitter=0.25, rng=rng)
    # sol yan duvar (kupeste): yukselen, ustu basamaklari izler
    for i in range(4):
        y1 = rise * (i + 1) + 0.16; z0 = i * run; z1 = z0 + run
        box(m, -1.10, -0.95, 0.0, y1, z0, z1, ST_D, cell_top=ST_M, jitter=0.02, rng=rng)
    # sag yan duvar: alcalan kirik
    for i in range(2):
        y1 = rise * (i + 1) + 0.16; z0 = i * run; z1 = z0 + run
        box(m, 0.95, 1.10, 0.0, y1, z0, z1, ST_D, cell_top=ST_M, jitter=0.03, rng=rng)
    for k in range(3):
        s = rng.uniform(0.06, 0.13); xx = rng.uniform(0.6, 1.25); zz = rng.uniform(0.6, 1.5)
        box(m, xx - s, xx + s, 0.0, s * 1.3, zz - s, zz + s, ST_D, jitter=0.25, rng=rng)
    # catlaklar
    tube(m, [(-0.5, rise * 2 + 0.012, 0.55), (-0.3, rise * 2 + 0.012, 0.68), (-0.36, rise * 2 + 0.012, 0.84)], 0.018, cell=ST_XD, sides=4, cap=False)
    tube(m, [(0.2, rise * 4 + 0.012, 1.2), (0.05, rise * 4 + 0.012, 1.32), (0.12, rise * 4 + 0.012, 1.45)], 0.018, cell=ST_XD, sides=4, cap=False)
    return m


# ---------------------------------------------------------------- 5. OYMALI PENCERE CERCEVESI (sivri gotik kemer + vitray)
def window_frame(seed=75):
    """Sivri gotik pencere: 1.7 x 2.6; tas denizlik + sutunlar + tek tek kemer taslari + ortada kayit + quatrefoil + vitray (GLASS/GLASS_L, emissive)."""
    m = WMesh('window_frame'); rng = random.Random(seed)
    W2 = 0.62; ys = 1.42; c = 0.30; R = W2 + c; th = 0.17; zf = 0.17
    # denizlik (sill) + alt konsollar
    box(m, -0.92, 0.92, 0.0, 0.15, 0.0, 0.26, ST_L, jitter=0.02, rng=rng)
    box(m, -0.86, 0.86, 0.15, 0.21, 0.0, 0.19, ST_M)
    for sx in (-1, 1):
        box(m, sx * 0.70 - 0.14, sx * 0.70 + 0.14, -0.10, 0.0, 0.0, 0.20, ST_D, jitter=0.03, rng=rng)
    # yan dikmeler: iki dis sutun + ince ic kayit
    for sx in (-1, 1):
        box(m, sx * 0.72 - 0.115, sx * 0.72 + 0.115, 0.21, ys, 0.0, zf, ST_M, jitter=0.015, rng=rng)
        box(m, sx * 0.72 - 0.13, sx * 0.72 + 0.13, 0.21, 0.29, 0.0, zf + 0.03, ST_L)     # taban bilezigi
        box(m, sx * 0.72 - 0.13, sx * 0.72 + 0.13, ys - 0.08, ys, 0.0, zf + 0.03, ST_L)  # baslik
    # sivri kemer: iki tarafta 7'seer kemer tasi (voussoir), acik/koyu ardisik
    for sx in (-1, 1):
        cx0 = -sx * c                         # sag yay sol tarafta merkezli (sivri kemer)
        a0 = math.acos(max(-1.0, min(1.0, (sx * W2 - cx0) / R)))   # W2 tarafi
        a1 = math.acos(max(-1.0, min(1.0, (0.0 - cx0) / R)))       # tepe
        n = 7
        for k in range(n):
            t0 = a0 + (a1 - a0) * k / n; t1 = a0 + (a1 - a0) * (k + 1) / n
            t0 += 0.012; t1 -= 0.012
            def P(a, r, z):
                return np.array([cx0 + r * math.cos(a), ys + r * math.sin(a), z])
            Ri, Ro = R, R + th
            # 6 yuz: on (z=zf), arka (z=0), ic alt (soffit), dis ust, iki yan (derz) — hepsi disari bakan normal
            cell = ST_L if k % 2 == 0 else ST_M
            tm = 0.5 * (t0 + t1); rm = 0.5 * (Ri + Ro)
            ctr = np.array([cx0 + rm * math.cos(tm), ys + rm * math.sin(tm), zf * 0.5])
            def face(pts, cc, nrm_hint=None):
                pts = [np.asarray(p, float) for p in pts]
                fc = sum(pts) / len(pts)
                nrm = np.cross(pts[1] - pts[0], pts[2] - pts[0])
                hint = (fc - ctr) if nrm_hint is None else nrm_hint
                if np.dot(nrm, hint) < 0: pts = pts[::-1]
                m.quad(pts[0], pts[1], pts[2], pts[3], cc, uvs=[(0.1, 0.1), (0.9, 0.1), (0.9, 0.9), (0.1, 0.9)])
            face([P(t0, Ri, zf), P(t1, Ri, zf), P(t1, Ro, zf), P(t0, Ro, zf)], cell, np.array([0, 0, 1.0]))
            face([P(t0, Ri, 0.0), P(t1, Ri, 0.0), P(t1, Ro, 0.0), P(t0, Ro, 0.0)], ST_D, np.array([0, 0, -1.0]))
            face([P(t0, Ri, 0.0), P(t1, Ri, 0.0), P(t1, Ri, zf), P(t0, Ri, zf)], ST_D, np.array([-math.cos(tm), -math.sin(tm), 0.0]))
            face([P(t0, Ro, 0.0), P(t1, Ro, 0.0), P(t1, Ro, zf), P(t0, Ro, zf)], ST_D, np.array([math.cos(tm), math.sin(tm), 0.0]))
            face([P(t0, Ri, 0.0), P(t0, Ro, 0.0), P(t0, Ro, zf), P(t0, Ri, zf)], ST_D)
            face([P(t1, Ri, 0.0), P(t1, Ro, 0.0), P(t1, Ro, zf), P(t1, Ri, zf)], ST_D)
    # kilit tasi (tepe)
    box(m, -0.10, 0.10, ys + R - 0.02, ys + R + th + 0.08, 0.0, zf + 0.05, ST_L, jitter=0.02, rng=rng)
    ellipsoid(m, (0, ys + R + 0.12, zf + 0.05), 0.06, cell=BRZ, nu=6, nv=3, sz=0.5)
    # ic kayit (mullion) + quatrefoil pencere ustu
    box(m, -0.045, 0.045, 0.21, 2.02, 0.02, 0.12, ST_L)
    for sx in (-1, 1):   # mullion basligi: iki kucuk sutun basi
        box(m, sx * 0.045 - 0.05 if sx < 0 else 0.045 - 0.02, (0.045 + 0.02) if sx < 0 else 0.10, 1.90, 1.98, 0.01, 0.14, ST_M)
    _ring(m, (0.0, 2.14, 0.075), 0.155, 0.034, cell=ST_L, plane='xy', seg=10, sides=4)
    for k in range(4):
        a = math.pi / 2 * k + math.pi / 4
        _ring(m, (math.cos(a) * 0.09, 2.14 + math.sin(a) * 0.09, 0.075), 0.055, 0.024, cell=ST_M, plane='xy', seg=7, sides=4)
    # vitray: arka duzlemde 4 bolme (sol/ust/sag/alt) — GLASS, GLASS_L ve kirmizi/bronz vurgu parcalari
    def pane(x0, x1, y0, y1, cell, u=0.0, v=0.0, z=0.035):
        cc = _col(cell, 1.0, 0.7)
        m.quad((x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z), cell, cols=[cc] * 4)
    pane(-W2 + 0.02, -0.05, 0.23, ys, GLASS); pane(0.05, W2 - 0.02, 0.23, ys, GLASS)
    pane(-W2 + 0.02, -0.05, ys, 2.0, GLASS_L); pane(0.05, W2 - 0.02, ys, 2.0, GLASS_L)
    # renkli baklava desenleri (kirmizi/altin) — iki yan sutunda
    for sx in (-1, 1):
        for k in range(3):
            cy = 0.55 + k * 0.42
            cx = sx * 0.33
            pts = [(cx, cy - 0.16, 0.045), (cx + 0.15, cy, 0.045), (cx, cy + 0.16, 0.045), (cx - 0.15, cy, 0.045)]
            cell = RED if k == 1 else BRZ
            m.poly(pts, cell, cols=[_col(cell, 1.0, 0.7)] * 4)
    # tepe bolme (kemer icindeki lyunet): GLASS_L + altin cember
    pane(-0.28, 0.28, 2.0, 2.26, GLASS_L, z=0.03)
    for k in range(3):   # yatay vitray kayitlari (kursun cubuk)
        yy = 0.62 + k * 0.40
        box(m, -W2 + 0.02, -0.05, yy, yy + 0.03, 0.04, 0.065, ST_XD)
        box(m, 0.05, W2 - 0.02, yy, yy + 0.03, 0.04, 0.065, ST_XD)
    return m


# ---------------------------------------------------------------- 6. TAS SUNAK / SUSLU KAIDE (1.7 x 1.0, arka ikonostasis)
def altar_ornate(seed=76):
    """Suslu tas sunak: kademeli taban, altin rünlu uc pano, kose pilastrlari, cikma ust tabla, arka sivri ikonostasis + altin madalyon."""
    m = WMesh('altar_ornate'); rng = random.Random(seed)
    box(m, -0.90, 0.90, 0.0, 0.13, -0.42, 0.46, ST_D, jitter=0.02, rng=rng)
    box(m, -0.80, 0.80, 0.13, 0.23, -0.38, 0.40, ST_M, cell_top=ST_L, jitter=0.015, rng=rng)
    box(m, -0.72, 0.72, 0.23, 0.88, -0.32, 0.34, ST_M, jitter=0.012, rng=rng)
    # on yuz: uc girintili pano + altin rün
    for k, xc in enumerate((-0.44, 0.0, 0.44)):
        box(m, xc - 0.17, xc + 0.17, 0.34, 0.78, 0.34, 0.365, ST_D)
        box(m, xc - 0.19, xc + 0.19, 0.78, 0.815, 0.34, 0.385, ST_L)
        box(m, xc - 0.19, xc + 0.19, 0.305, 0.34, 0.34, 0.385, ST_L)
        if k == 1:
            _ring(m, (xc, 0.56, 0.375), 0.105, 0.022, cell=GOLD, plane='xy', seg=10, sides=4)
            tube(m, [(xc, 0.47, 0.375), (xc, 0.65, 0.375)], 0.020, cell=GOLD, sides=4)
            tube(m, [(xc - 0.05, 0.56, 0.375), (xc + 0.05, 0.56, 0.375)], 0.020, cell=GOLD, sides=4)
        else:
            ellipsoid(m, (xc, 0.56, 0.37), 0.05, cell=GOLD, nu=6, nv=3, sz=0.4)
            for sxx in (-1, 1):
                tube(m, [(xc + sxx * 0.09, 0.56, 0.37), (xc + sxx * 0.04, 0.56, 0.37)], 0.016, cell=BRZ, sides=4)
    # kose pilastrlari (ince yuvarlak sutun + bronz baslik)
    for sx in (-1, 1):
        lathe(m, [(0.065, 0.23), (0.06, 0.50), (0.055, 0.80), (0.065, 0.88)], sx * 0.70, 0.36, 0.0, n=8, cell=ST_L, cap_top=False, cap_bottom=False, shade_fn=_shade(ST_L))
        lathe(m, [(0.09, 0.0), (0.085, 0.05), (0.06, 0.08)], sx * 0.70, 0.36, 0.86, n=8, cell=BRZ_D, cap_top=True, cap_bottom=False)
    # ust tabla (cikma) + altin kakma
    box(m, -0.86, 0.86, 0.88, 0.99, -0.40, 0.44, ST_L, jitter=0.012, rng=rng, cell_top=ST_L)
    box(m, -0.80, 0.80, 0.99, 1.03, -0.36, 0.40, ST_M)
    _ring(m, (0.0, 1.035, 0.02), 0.27, 0.022, cell=GOLD, plane='xz', seg=12, sides=4)
    for sx in (-1, 1):
        for sz in (-1, 1):
            ellipsoid(m, (sx * 0.72, 1.03, 0.02 + sz * 0.30), 0.04, cell=GOLD, nu=6, nv=3, sy=0.5)
    # arka ikonostasis: sivri alinlik + uc kulecik + altin madalyon
    rb = [(-0.70, 1.03, -0.36), (0.70, 1.03, -0.36), (0.70, 1.03, -0.26), (-0.70, 1.03, -0.26)]
    rt = [(-0.66, 1.42, -0.36), (0.66, 1.42, -0.36), (0.66, 1.42, -0.27), (-0.66, 1.42, -0.27)]
    prism(m, rb, rt, cell=ST_M, cap_top=True, cap_bottom=False, shade=0.95)
    for xc, hh in ((-0.62, 1.74), (0.0, 2.05), (0.62, 1.74)):
        lathe(m, [(0.12, 0.0), (0.11, 0.10), (0.07, hh - 1.42 - 0.08), (0.0, hh - 1.42)], xc, -0.31, 1.42, n=4, cell=ST_L, cap_top=False, cap_bottom=False, phase=math.pi / 4, shade_fn=_shade(ST_L))
        ellipsoid(m, (xc, hh + 0.03, -0.31), 0.05, cell=BRZ, nu=6, nv=3)
    _ring(m, (0.0, 1.70, -0.255), 0.17, 0.035, cell=GOLD, plane='xy', seg=12, sides=4)
    ellipsoid(m, (0.0, 1.70, -0.255), 0.07, cell=BRZ, nu=8, nv=4, sz=0.5)
    return m


# ---------------------------------------------------------------- 7. HEYKEL KAIDESI (suslu, sekizgen, 1.05 m)
def pedestal_carved(seed=77):
    """Sekizgen kademeli kaide: 0.62 taban, 0.44 govde, 0.56 ust tabla; bronz kusak + altin gulse dizisi."""
    m = WMesh('pedestal_carved'); rng = random.Random(seed)
    ph = math.pi / 8
    lathe(m, [(0.64, 0.0), (0.64, 0.10), (0.56, 0.15), (0.50, 0.20)], 0, 0, 0.0, n=8, cell=ST_D, cap_top=False, cap_bottom=False, phase=ph, shade_fn=_shade(ST_D))
    lathe(m, [(0.46, 0.20), (0.46, 0.26), (0.43, 0.30), (0.43, 0.74), (0.47, 0.78), (0.50, 0.84), (0.56, 0.90), (0.56, 0.97)], 0, 0, 0.0, n=8, cell=ST_M, cap_top=True, cap_bottom=False, phase=ph, shade_fn=_shade(ST_M))
    lathe(m, [(0.60, 0.97), (0.60, 1.03)], 0, 0, 0.0, n=8, cell=ST_L, cap_top=True, cap_bottom=False, phase=ph)
    # bronz kusak (govde ustu ve alti)
    for y in (0.31, 0.75):
        _ring(m, (0, y, 0), 0.445, 0.024, cell=BRZ_D, plane='xz', seg=8, sides=4, )
    # govde yuzlerinde altin gulse + dikey oyma kanal
    for k in range(8):
        a = ph + 2 * math.pi * k / 8
        r = 0.435
        px, pz = math.cos(a) * r, math.sin(a) * r
        ellipsoid(m, (px, 0.53, pz), 0.055, cell=GOLD if k % 2 == 0 else BRZ, nu=6, nv=3, sz=0.5, rot=rot_y(-a))
        tube(m, [(px, 0.34, pz), (px, 0.72, pz)], 0.020, cell=ST_D, sides=4)
    # ust tablada kose kabaralari
    for k in range(4):
        a = 2 * math.pi * k / 4 + math.pi / 4
        ellipsoid(m, (math.cos(a) * 0.50, 1.035, math.sin(a) * 0.50), 0.035, cell=GOLD, nu=5, nv=3, sy=0.5)
    return m


# ---------------------------------------------------------------- 8. KIRIK SUTUN BASLIGI (yere devrilmis, akantus yaprakli)
def capital_cracked(seed=78):
    """Devrik kirik sutun basligi: abacus yerde, can kasesi, 8 akantus yapragi, kirik govde boynu."""
    m = WMesh('capital_cracked'); rng = random.Random(seed)
    box(m, -0.52, 0.52, 0.0, 0.20, -0.50, 0.50, ST_L, jitter=0.035, rng=rng)
    box(m, -0.46, 0.46, 0.20, 0.27, -0.44, 0.44, ST_D, jitter=0.03, rng=rng)
    lathe(m, [(0.44, 0.27), (0.42, 0.40), (0.34, 0.56), (0.31, 0.66), (0.29, 0.70)], 0, 0, 0.0, n=10, cell=ST_M, cap_top=False, cap_bottom=False, shade_fn=_shade(ST_M))
    _shaft(m, 0, 0, 0.285, 0.68, 0.98, ST_M, rng, n=10, jag=True, hmax=0.24)
    # akantus yapraklari: 8 yaprak, disa dogru kivrilan kalin yaprak
    for k in range(8):
        a = 2 * math.pi * k / 8 + 0.2
        dx, dz = math.cos(a), math.sin(a)
        cell = ST_L if k % 2 == 0 else ST_M
        path = [(dx * 0.36, 0.28, dz * 0.36), (dx * 0.45, 0.40, dz * 0.45), (dx * 0.47, 0.53, dz * 0.47), (dx * 0.42, 0.64, dz * 0.42)]
        tube(m, path, [0.075, 0.095, 0.085, 0.035], cell=cell, sides=4, twist=math.pi / 4)
        # yaprak damari (koyu ince serit)
        tube(m, [(dx * 0.42, 0.30, dz * 0.42), (dx * 0.50, 0.50, dz * 0.50)], 0.018, cell=ST_D, sides=4)
    # catlaklar
    tube(m, [(0.30, 0.30, 0.26), (0.18, 0.46, 0.36), (0.28, 0.62, 0.30), (0.16, 0.80, 0.24)], 0.020, cell=ST_XD, sides=4, cap=False)
    for k in range(3):
        s = rng.uniform(0.07, 0.14); xx = rng.uniform(-0.75, 0.75); zz = rng.uniform(0.35, 0.8)
        box(m, xx - s, xx + s, 0.0, s * 1.1, zz - s, zz + s, ST_D, jitter=0.25, rng=rng)
    return m


# ---------------------------------------------------------------- 9. DEMIR PARMAKLIK / KAPI KANADI (1.5 x 2.7)
def gate_iron(seed=79):
    """Demir kapı kanadı: kasa + 7 dik cubuk (mizrak uc) + ara kayitlar + kivrim halkalar + kilit plakasi + mentese kuşaklari."""
    m = WMesh('gate_iron'); rng = random.Random(seed)
    # dis kasa
    for sx in (-1, 1):
        box(m, sx * 0.70 - 0.05, sx * 0.70 + 0.05, 0.04, 2.40, 0.0, 0.07, IRON)
    for y in (0.06, 1.18, 2.24):
        box(m, -0.72, 0.72, y, y + 0.10, 0.005, 0.075, IRON)
    # dik cubuklar + mizrak uclari
    for k in range(7):
        x = -0.54 + k * 0.18
        tube(m, [(x, 0.10, 0.04), (x, 1.25, 0.04), (x, 2.30, 0.04)], [0.032, 0.030, 0.030], cell=IRON, sides=4)
        tube(m, [(x, 2.34, 0.04), (x, 2.52, 0.04), (x, 2.74, 0.04)], [0.050, 0.058, 0.004], cell=IRON_L, sides=4, twist=math.pi / 4)
        if k in (1, 5):
            _ring(m, (x, 0.62, 0.04), 0.075, 0.020, cell=IRON_L, plane='xy', seg=8, sides=4)
            _ring(m, (x, 1.72, 0.04), 0.075, 0.020, cell=IRON_L, plane='xy', seg=8, sides=4)
    # ust orta madalyon + kivrimlar
    _ring(m, (0.0, 1.80, 0.04), 0.20, 0.026, cell=IRON_L, plane='xy', seg=12, sides=4)
    _ring(m, (0.0, 1.80, 0.04), 0.10, 0.022, cell=BRZ_D, plane='xy', seg=10, sides=4)
    ellipsoid(m, (0.0, 1.80, 0.055), 0.05, cell=GOLD, nu=6, nv=3, sz=0.5)
    for sx in (-1, 1):   # alt kose kivrimlari (S)
        tube(m, [(sx * 0.66, 0.30, 0.04), (sx * 0.52, 0.34, 0.04), (sx * 0.48, 0.46, 0.04), (sx * 0.56, 0.54, 0.04), (sx * 0.64, 0.48, 0.04)], 0.022, cell=IRON, sides=4)
    # mentese kuşaklari (sol) + kilit plakasi (sag)
    for y in (0.48, 1.92):
        box(m, -0.80, -0.58, y, y + 0.12, -0.01, 0.085, IRON_L)
        ellipsoid(m, (-0.78, y + 0.06, 0.04), 0.045, cell=IRON, nu=6, nv=3, sx=0.9)
    box(m, 0.56, 0.70, 1.10, 1.34, 0.07, 0.11, BRZ_D)
    ellipsoid(m, (0.63, 1.24, 0.11), 0.035, cell=ST_XD, nu=6, nv=3, sz=0.4)
    ellipsoid(m, (0.63, 1.17, 0.11), 0.022, cell=GOLD, nu=5, nv=3, sz=0.4)
    return m


# ---------------------------------------------------------------- 10. ASILI ZINCIR SALKIMI (duvarda, 2.0 m genis, sarkit)
def chain_swag(seed=80):
    """Iki duvar kancasi arasinda sarkan zincir (catenary) + ortada agirlik/sarkit; y=0 kanca hizasi."""
    m = WMesh('chain_swag'); rng = random.Random(seed)
    span, drop, n = 1.0, 0.62, 15
    pts = []
    for i in range(n + 1):
        t = i / n * 2 - 1
        pts.append(np.array([t * span, -drop * (1 - t * t) ** 0.9, 0.06 + 0.03 * (1 - t * t)]))
    for i in range(n):
        p = (pts[i] + pts[i + 1]) / 2
        R = 0.070
        if i % 2 == 0:
            _ring(m, p, R, 0.022, cell=IRON if i % 4 else IRON_L, plane='xy', seg=8, sides=4)
        else:
            # kenardan gorunen bakla: xy duzleminde ama ince (xz)
            _ring(m, p, R * 0.95, 0.024, cell=IRON, plane='xz', seg=8, sides=4)
    # duvar kancalari
    for sx in (-1, 1):
        box(m, sx * span - 0.09, sx * span + 0.09, -0.09, 0.12, -0.02, 0.05, ST_D, jitter=0.03, rng=rng)
        _ring(m, (sx * span, 0.02, 0.075), 0.06, 0.024, cell=IRON_L, plane='yz', seg=8, sides=4)
        tube(m, [(sx * span, 0.0, 0.05), (sx * span, 0.0, 0.09)], 0.034, cell=IRON, sides=5)
    # ortada sarkan agirlik: kisa zincir + damla bicimli bronz topuz + altin uc
    cy = -drop
    for i in range(3):
        _ring(m, (0, cy - 0.08 - i * 0.13, 0.06), 0.058, 0.020, cell=IRON_L, plane='xy' if i % 2 else 'yz', seg=8, sides=4)
    lathe(m, [(0.035, 0.0), (0.10, -0.06), (0.15, -0.18), (0.12, -0.30), (0.05, -0.40), (0.0, -0.46)], 0.0, 0.06, cy - 0.44, n=8, cell=BRZ_D, cap_top=True, cap_bottom=False, shade_fn=_shade(BRZ_D))
    _ring(m, (0, cy - 0.52, 0.06), 0.13, 0.026, cell=BRZ, plane='xz', seg=10, sides=4)
    ellipsoid(m, (0, cy - 0.90, 0.06), 0.055, cell=GOLD, nu=7, nv=4, sy=1.4)
    return m


# ---------------------------------------------------------------- 11. BUYUK KALKAN SUSU (duvarda, capraz iki kilic arkasinda)
def shield_trophy(seed=81):
    """Duvarda buyuk arma kalkani (1.0 x 1.3) + arkasinda capraz iki kilic (1.9 x 2.3); z=0 duvar."""
    m = WMesh('shield_trophy'); rng = random.Random(seed)
    # capraz kiliclar (kalkanin arkasinda, z=0.035)
    for sx in (-1, 1):
        a = np.array([-sx * 0.52, 0.10, 0.04]); b = np.array([sx * 0.42, 1.72, 0.04])
        tube(m, [a, b], [0.052, 0.040], cell=IRON_L, sides=4, twist=math.pi / 4)
        tube(m, [b, b + np.array([sx * 0.045, 0.14, 0])], [0.060, 0.004], cell=IRON_L, sides=4, twist=math.pi / 4)
        d = (b - a) / np.linalg.norm(b - a); n = np.array([-d[1], d[0], 0])
        tube(m, [b - n * 0.14, b + n * 0.14], 0.030, cell=BRZ, sides=4)
        tube(m, [b, b + d * 0.22], 0.030, cell=WOOD_D, sides=6)
        ellipsoid(m, b + d * 0.25, 0.05, cell=GOLD, nu=6, nv=3)
    # buyuk kalkan (onunde)
    _shield(m, (0.0, 1.08, 0.085), 0.50, 0.66, cell=ST_M, rim=BRZ_D, boss=BRZ, rune=GOLD, thick=0.08, n_rim=12, dome=0.14)
    # ust tac: uc yaprakli bronz sus
    for k, (dx, dy) in enumerate(((-0.20, 0.0), (0.0, 0.10), (0.20, 0.0))):
        tube(m, [(dx * 0.6, 1.66, 0.10), (dx * 1.25, 1.66 + 0.10 + dy, 0.10)], [0.05, 0.012], cell=BRZ, sides=4)
    _ring(m, (0.0, 1.72, 0.105), 0.10, 0.026, cell=GOLD, plane='xy', seg=10, sides=4)
    # alt kalkan altinda puskul (3 tane)
    for dx in (-0.12, 0.0, 0.12):
        tube(m, [(dx, 0.40 - abs(dx) * 0.5, 0.10), (dx * 1.1, 0.16 - abs(dx) * 0.3, 0.10)], [0.035, 0.012], cell=RED, sides=4)
    return m


# ================================================================ B. YENIDEN TASARLANAN HEYKELLER (<=3k ucgen)
def statue_knight_v2(seed=14):
    """Sovalye (2.6 m): buyuk migfer (vizor yarigi + nefes delikleri), kaburgali gogus zirhi, buyuk omuz zirlari, tabard, dizlikler,
    kalkan (arma + altin rün) ve ucu yerde kilic; kaide uzerinde."""
    m = WMesh('statue_knight_v2'); rng = random.Random(seed)
    # kaide
    box(m, -0.62, 0.62, 0.0, 0.14, -0.50, 0.52, ST_D, jitter=0.03, rng=rng)
    box(m, -0.54, 0.54, 0.14, 0.26, -0.42, 0.44, ST_M, cell_top=ST_L, jitter=0.025, rng=rng)
    y0 = 0.26
    # bacaklar: kalca, uyluk zirhi, dizlik (kure), baldir zirhi, demir pabuç
    for sx in (-1, 1):
        tube(m, [(sx * 0.17, y0 + 0.10, 0.0), (sx * 0.19, y0 + 0.42, 0.04), (sx * 0.19, y0 + 0.62, 0.10), (sx * 0.18, y0 + 0.92, 0.02), (sx * 0.17, y0 + 1.10, 0.0)],
             [0.115, 0.125, 0.115, 0.105, 0.125], cell=ST_M, sides=7)
        ellipsoid(m, (sx * 0.19, y0 + 0.64, 0.14), 0.105, cell=ST_L, nu=8, nv=4, sz=0.85)                 # dizlik
        tube(m, [(sx * 0.19, y0 + 0.60, 0.15), (sx * 0.20, y0 + 0.42, 0.22)], 0.022, cell=BRZ_D, sides=4)  # diz mahmuzu
        box(m, sx * 0.17 - 0.10, sx * 0.17 + 0.10, y0, y0 + 0.10, -0.10, 0.26, ST_D, jitter=0.03, rng=rng)  # pabuç
        ellipsoid(m, (sx * 0.17, y0 + 0.07, 0.24), 0.085, cell=ST_M, nu=7, nv=3, sy=0.7, sz=1.0)
        _ring(m, (sx * 0.18, y0 + 0.36, 0.03), 0.125, 0.022, cell=BRZ_D, plane='xz', seg=8, sides=4)       # diz alti kusak
    # zireh etegi (tassets): belden dizlere acilan kisa etek, katmanli
    lathe(m, [(0.37, y0 + 0.96), (0.38, y0 + 1.08), (0.34, y0 + 1.22), (0.31, y0 + 1.30)], 0.0, 0.02, 0.0, n=10, cell=ST_M, cap_top=False, cap_bottom=False, shade_fn=_shade(ST_M), sx=1.0, sz=0.72)
    lathe(m, [(0.30, y0 + 1.28), (0.31, y0 + 1.42), (0.33, y0 + 1.56), (0.39, y0 + 1.66)], 0.0, 0.0, 0.0, n=10, cell=ST_L, cap_top=False, cap_bottom=False, shade_fn=_shade(ST_L), sx=1.0, sz=0.68)
    # gogus: kaburga cikintisi (orta sirt) + gogus ziri
    ellipsoid(m, (0.0, y0 + 1.58, 0.02), 0.34, cell=ST_L, nu=10, nv=6, sx=1.05, sy=0.80, sz=0.70)
    tube(m, [(0.0, y0 + 1.30, 0.25), (0.0, y0 + 1.55, 0.275), (0.0, y0 + 1.80, 0.18)], [0.045, 0.05, 0.035], cell=ST_M, sides=4)   # kaburga
    _ring(m, (0, y0 + 1.24, 0.0), 0.325, 0.032, cell=BRZ_D, plane='xz', seg=12, sides=4)                                             # bel kemeri
    ellipsoid(m, (0, y0 + 1.24, 0.24), 0.075, cell=GOLD, nu=7, nv=4, sz=0.45)                                                       # toka
    # tabard (gogusten asagi inen kumas serit, kivrimli)
    for k in range(3):
        x = -0.11 + k * 0.11
        tube(m, [(x, y0 + 1.22, 0.255), (x * 1.15, y0 + 0.90, 0.30), (x * 1.25, y0 + 0.62, 0.31)], [0.05, 0.055, 0.04], cell=RED if k != 1 else RED_L, sides=4, twist=0.0)
    # omuz zirlari: buyuk, uc katmanli (ust kubbe + iki lamel) + bronz kenar
    for sx in (-1, 1):
        ellipsoid(m, (sx * 0.47, y0 + 1.72, 0.0), 0.215, cell=ST_L, nu=9, nv=5, sx=1.05, sy=0.72, sz=1.0)
        for k in range(2):
            ellipsoid(m, (sx * (0.52 + 0.04 * k), y0 + 1.66 - 0.10 * k, 0.0), 0.19 - 0.02 * k, cell=ST_M, nu=8, nv=4, sx=0.9, sy=0.42, sz=0.95)
        ellipsoid(m, (sx * 0.45, y0 + 1.84, 0.0), 0.07, cell=BRZ, nu=6, nv=3, sy=0.6)                                                 # omuz togmasi
        tube(m, [(sx * 0.47, y0 + 1.62, 0.06), (sx * 0.42, y0 + 1.40, 0.24)], 0.035, cell=ST_D, sides=4)                               # kol deligi kenar
    # kollar
    tube(m, [(-0.50, y0 + 1.62, 0.02), (-0.56, y0 + 1.32, 0.12), (-0.44, y0 + 1.12, 0.32), (-0.30, y0 + 1.10, 0.44)], [0.115, 0.105, 0.10, 0.09], cell=ST_L, sides=6)
    tube(m, [(0.50, y0 + 1.62, 0.02), (0.56, y0 + 1.34, 0.14), (0.50, y0 + 1.10, 0.32), (0.42, y0 + 1.02, 0.42)], [0.115, 0.105, 0.10, 0.095], cell=ST_L, sides=6)
    for sx in (-1, 1):   # dirseklik
        ellipsoid(m, (sx * 0.55, y0 + 1.30, 0.16), 0.085, cell=ST_M, nu=7, nv=3, sz=1.1)
    # buyuk migfer (bucket helm): silindir-kubbe, vizor yarigi, nefes delikleri, tepelik + yan boynuzlar
    hy = y0 + 1.98
    lathe(m, [(0.205, hy - 0.20), (0.215, hy - 0.06), (0.215, hy + 0.10), (0.19, hy + 0.22), (0.10, hy + 0.31), (0.0, hy + 0.34)], 0.0, 0.0, 0.0, n=10, cell=ST_L, cap_top=False, cap_bottom=True, shade_fn=_shade(ST_L))
    _ring(m, (0, hy - 0.18, 0), 0.212, 0.026, cell=BRZ_D, plane='xz', seg=10, sides=4)                     # boyun bilezigi
    box(m, -0.15, 0.15, hy + 0.01, hy + 0.065, 0.185, 0.225, ST_XD)                                        # vizor yarigi
    box(m, -0.035, 0.035, hy - 0.17, hy + 0.09, 0.205, 0.245, ST_L)                                         # burun siperligi
    for sx in (-1, 1):   # nefes delikleri (koyu noktalar)
        for k in range(3):
            ellipsoid(m, (sx * (0.06 + 0.035 * (k % 2)), hy - 0.10 + 0.05 * (k // 2), 0.207), 0.018, cell=ST_XD, nu=5, nv=3, sz=0.4)
    tube(m, [(0.0, hy + 0.33, 0.0), (0.02, hy + 0.44, -0.04), (0.05, hy + 0.52, -0.12)], [0.045, 0.035, 0.012], cell=BRZ_D, sides=5)   # tepelik sorgucu
    for sx in (-1, 1):   # yan boynuzlar (bronz, yukari kivrik)
        tube(m, [(sx * 0.19, hy + 0.10, 0.0), (sx * 0.30, hy + 0.20, 0.0), (sx * 0.33, hy + 0.36, -0.02)], [0.05, 0.04, 0.01], cell=BRZ, sides=5)
    # kalkan (sol kol onunde): arma + altin cit + gulse
    sub = WMesh('sh')
    _shield(sub, (0, 0, 0), 0.34, 0.44, cell=ST_M, rim=BRZ_D, boss=BRZ, rune=GOLD, thick=0.07, n_rim=6, dome=0.11)
    _merge(m, _xf(sub, trans(-0.27, y0 + 1.08, 0.42) @ rot_y(-0.14) @ rot_z(0.05)))
    # kilic (sag el kabzada, ucu yerde)
    tube(m, [(0.43, y0 + 1.04, 0.40), (0.41, y0 + 0.60, 0.44), (0.40, y0 + 0.05, 0.47)], [0.060, 0.070, 0.006], cell=IRON_L, sides=4, twist=math.pi / 4)
    box(m, 0.30, 0.56, y0 + 1.03, y0 + 1.09, 0.37, 0.43, BRZ)
    tube(m, [(0.43, y0 + 1.09, 0.40), (0.44, y0 + 1.26, 0.39)], [0.034, 0.032], cell=WOOD_D, sides=6)
    ellipsoid(m, (0.44, y0 + 1.29, 0.39), 0.05, cell=GOLD, nu=6, nv=3)
    return m


def statue_king_v2(seed=13):
    """Tahtinda kral (2.75 m): sivri gotik taht (uc kulecik, oymalı arkalik), pelerin, kivrimli kaftan, tac, sakal, kure + asa."""
    m = WMesh('statue_king_v2'); rng = random.Random(seed)
    # taht tabani + basamak
    box(m, -0.66, 0.66, 0.0, 0.16, -0.52, 0.62, ST_D, jitter=0.025, rng=rng)
    box(m, -0.58, 0.58, 0.16, 0.28, -0.46, 0.54, ST_M, cell_top=ST_L, jitter=0.02, rng=rng)
    # arkalik: yuksek, sivri kemerli, kalin (z -0.46..-0.30)
    rb = [(-0.54, 0.28, -0.46), (0.54, 0.28, -0.46), (0.54, 0.28, -0.30), (-0.54, 0.28, -0.30)]
    rt = [(-0.50, 2.10, -0.46), (0.50, 2.10, -0.46), (0.50, 2.10, -0.30), (-0.50, 2.10, -0.30)]
    prism(m, rb, rt, cell=ST_M, cap_top=True, cap_bottom=False, shade=0.95)
    # arkalik tepesi: sivri alinlik (iki egik yuz)
    for sx in (-1, 1):
        p0 = np.array([sx * 0.50, 2.10, -0.46]); p1 = np.array([sx * 0.50, 2.10, -0.30]); pk0 = np.array([0, 2.62, -0.46]); pk1 = np.array([0, 2.62, -0.30])
        m.quad(p0, pk0, pk1, p1, ST_L) if sx < 0 else m.quad(p1, pk1, pk0, p0, ST_L)
        m.quad(p0, p1, pk1, pk0, ST_D) if sx > 0 else m.quad(p1, p0, pk0, pk1, ST_D)
    # arkalik yan kulecikleri (4) + tepelikler
    for sx in (-1, 1):
        for k, (zz, hh) in enumerate(((-0.44, 2.95), (-0.32, 2.70))):
            lathe(m, [(0.075, 0.0), (0.07, 0.16), (0.05, hh - 2.10 - 0.10), (0.0, hh - 2.10)], sx * 0.52, zz, 2.10, n=6, cell=ST_L, cap_top=False, cap_bottom=False, shade_fn=_shade(ST_L))
    # arkalik on yuzunde oyma: sivri kemer cizgisi (kabartma) + altin madalyon
    for sx in (-1, 1):
        tube(m, [(sx * 0.34, 0.95, -0.295), (sx * 0.34, 1.55, -0.295), (sx * 0.22, 2.0, -0.295), (0.0, 2.28, -0.295)], 0.035, cell=ST_D, sides=4)
    _ring(m, (0.0, 1.72, -0.285), 0.20, 0.038, cell=GOLD, plane='xy', seg=12, sides=4)
    ellipsoid(m, (0.0, 1.72, -0.285), 0.085, cell=BRZ, nu=8, nv=4, sz=0.45)
    # kolcaklar: destek bloklari + ust armut topuzlar + on sutuncuklar
    for sx in (-1, 1):
        box(m, sx * 0.50 - 0.075, sx * 0.50 + 0.075, 0.28, 1.24, -0.30, 0.16, ST_M, jitter=0.02, rng=rng)
        box(m, sx * 0.50 - 0.09, sx * 0.50 + 0.09, 1.24, 1.32, -0.32, 0.20, ST_L)
        ellipsoid(m, (sx * 0.50, 1.38, 0.0), 0.085, cell=BRZ, nu=8, nv=4, sy=0.9)
        lathe(m, [(0.055, 0.28), (0.05, 0.5), (0.055, 0.76), (0.08, 0.80)], sx * 0.50, 0.17, 0.0, n=6, cell=ST_L, cap_top=True, cap_bottom=False, shade_fn=_shade(ST_L))
    # oturak
    box(m, -0.46, 0.46, 0.28, 0.72, -0.30, 0.24, ST_M, cell_top=ST_L, jitter=0.02, rng=rng)
    # kral: bacaklar (dizler onde) + botlar
    for sx in (-1, 1):
        tube(m, [(sx * 0.20, 0.74, 0.14), (sx * 0.22, 0.76, 0.44), (sx * 0.20, 0.34, 0.50), (sx * 0.20, 0.27, 0.60)], [0.145, 0.145, 0.115, 0.11], cell=ST_L, sides=6)
        box(m, sx * 0.20 - 0.10, sx * 0.20 + 0.10, 0.28, 0.37, 0.44, 0.76, ST_D, jitter=0.03, rng=rng)   # bot
    # kaftan govdesi (genis gogus, bel dar)
    lathe(m, [(0.36, 0.72), (0.34, 0.95), (0.30, 1.16), (0.38, 1.42), (0.42, 1.60), (0.30, 1.72), (0.16, 1.78)], 0.0, 0.04, 0.0, n=10, cell=ST_L, cap_top=True, cap_bottom=False, shade_fn=_shade(ST_L), sx=1.0, sz=0.72)
    # kaftan kivrimlari (gogusten kucaga inen 4 dikey kivrim)
    for k, x in enumerate((-0.24, -0.08, 0.08, 0.24)):
        tube(m, [(x, 1.56, 0.24), (x * 1.1, 1.20, 0.30), (x * 1.25, 0.90, 0.34)], [0.055, 0.06, 0.05], cell=ST_M if k % 2 else ST_L, sides=4)
    # kucakta pelerin dokusu (kivrimli yigin)
    ellipsoid(m, (0.0, 0.92, 0.30), 0.30, cell=ST_M, nu=10, nv=4, sx=1.15, sy=0.9, sz=0.55)
    for k in range(3):
        tube(m, [(-0.26 + 0.26 * k, 1.02, 0.40), (-0.20 + 0.20 * k, 0.72, 0.46), (-0.16 + 0.16 * k, 0.50, 0.42)], [0.045, 0.05, 0.04], cell=ST_D, sides=4)
    # omuz pelerini: genis, kalin kenarli
    ellipsoid(m, (0.0, 1.62, -0.02), 0.52, cell=ST_M, nu=10, nv=4, sx=1.08, sy=0.34, sz=0.66)
    _ring(m, (0.0, 1.66, 0.05), 0.44, 0.04, cell=GOLD, plane='xz', seg=14, sides=4) if False else None
    ellipsoid(m, (0.0, 1.56, 0.33), 0.085, cell=GOLD, nu=8, nv=4, sz=0.5)                             # pelerin togmasi
    for sx in (-1, 1):   # pelerin kollarindan asagi dokulen kivrimlar
        tube(m, [(sx * 0.42, 1.60, -0.04), (sx * 0.56, 1.20, 0.02), (sx * 0.60, 0.74, 0.04), (sx * 0.58, 0.34, 0.06)], [0.10, 0.11, 0.10, 0.075], cell=ST_M, sides=5)
    # kollar: dirsekler kolcakta, eller kucakta (biri asada kure tutar)
    tube(m, [(-0.46, 1.62, 0.0), (-0.50, 1.34, 0.16), (-0.34, 1.18, 0.34), (-0.20, 1.12, 0.44)], [0.10, 0.095, 0.085, 0.08], cell=ST_L, sides=6)
    tube(m, [(0.46, 1.62, 0.0), (0.50, 1.34, 0.16), (0.38, 1.16, 0.34), (0.26, 1.08, 0.44)], [0.10, 0.095, 0.085, 0.08], cell=ST_L, sides=6)
    ellipsoid(m, (-0.20, 1.12, 0.46), 0.07, cell=ST_L, nu=7, nv=4)                                    # el
    ellipsoid(m, (0.26, 1.08, 0.46), 0.07, cell=ST_L, nu=7, nv=4)
    # kure (sol el ustunde, altin) + haç kabartmasi
    ellipsoid(m, (-0.20, 1.27, 0.48), 0.115, cell=GOLD, nu=9, nv=5)
    _ring(m, (-0.20, 1.27, 0.48), 0.13, 0.022, cell=BRZ, plane='xy', seg=10, sides=4)
    tube(m, [(-0.20, 1.36, 0.585), (-0.20, 1.50, 0.585)], 0.018, cell=GOLD, sides=4)
    tube(m, [(-0.26, 1.44, 0.585), (-0.14, 1.44, 0.585)], 0.018, cell=GOLD, sides=4)
    # asa (sag elde): uzun, burgulu, ucunda elmas + halka
    tube(m, [(0.34, 0.26, 0.62), (0.36, 1.10, 0.54), (0.40, 1.90, 0.50), (0.40, 2.28, 0.48)], [0.040, 0.038, 0.038, 0.042], cell=WOOD_D, sides=6)
    _ring(m, (0.40, 2.36, 0.48), 0.11, 0.032, cell=GOLD, plane='xy', seg=10, sides=4)
    ellipsoid(m, (0.40, 2.36, 0.48), 0.05, cell=GOLD, nu=6, nv=3, sy=1.4)
    _ring(m, (0.38, 1.70, 0.51), 0.055, 0.022, cell=BRZ, plane='xz', seg=8, sides=4)
    # bas + tac + sakal + sac
    hc = np.array([0.0, 2.00, 0.08])
    _face(m, hc, s=1.02, cell=ST_L, beard=ST_M, hair=ST_M)
    # tac: genis halka + 5 sivri uc (onde 3, yanlarda 2) + altin togmeler
    lathe(m, [(0.235, 0.0), (0.245, 0.08), (0.255, 0.12), (0.245, 0.15)], 0.0, 0.07, 2.15, n=10, cell=BRZ, cap_top=False, cap_bottom=True, shade_fn=_shade(BRZ))
    for k, ang in enumerate((-1.0, -0.5, 0.0, 0.5, 1.0)):
        a = ang * 1.05
        x = math.sin(a) * 0.235; z = 0.07 + math.cos(a) * 0.235
        hh = 0.34 - 0.10 * abs(ang)
        tube(m, [(x, 2.28, z), (x * 1.02, 2.28 + hh * 0.5, z * 1.02 + 0.01), (x * 1.03, 2.28 + hh, z * 1.03)], [0.055, 0.045, 0.008], cell=BRZ, sides=4)
        ellipsoid(m, (x, 2.30, z + 0.01), 0.026, cell=GOLD, nu=5, nv=3, sz=0.5)
    return m


def statue_angel_v2(seed=2):
    """Melek (2.7 m): uzun kivrimli elbise, kemer, sac, yuz, iki kanat (3 sira tuy), altin hale, iki elde asagi bakan kilic."""
    m = WMesh('statue_angel_v2'); rng = random.Random(seed)
    box(m, -0.60, 0.60, 0.0, 0.16, -0.46, 0.48, ST_D, jitter=0.03, rng=rng)
    box(m, -0.52, 0.52, 0.16, 0.26, -0.40, 0.42, ST_M, cell_top=ST_L, jitter=0.025, rng=rng)
    # elbise: tabana dogru acilan, hafif kontrapposto (sag kalca)
    lathe(m, [(0.50, 0.26), (0.47, 0.52), (0.42, 0.86), (0.34, 1.20), (0.28, 1.42), (0.27, 1.56), (0.36, 1.72), (0.38, 1.84), (0.24, 1.94), (0.13, 1.98)], 0.02, 0.02, 0.0, n=12, cell=ST_L, cap_top=True, cap_bottom=False, shade_fn=_shade(ST_L), sx=1.0, sz=0.70)
    # elbise kivrimlari: tabandan belde toplanan 6 dikey kivrim
    for k in range(6):
        a = 2 * math.pi * k / 6 + 0.35
        x0, z0 = math.cos(a) * 0.47 + 0.02, math.sin(a) * 0.33 + 0.02
        tube(m, [(x0, 0.28, z0), (x0 * 0.86 + 0.02, 0.70, z0 * 0.86 + 0.02), (x0 * 0.60 + 0.02, 1.16, z0 * 0.66 + 0.02)], [0.07, 0.06, 0.035], cell=ST_M, sides=4)
    # kemer + altin toka
    _ring(m, (0.02, 1.24, 0.02), 0.30, 0.038, cell=BRZ_D, plane='xz', seg=12, sides=4)
    ellipsoid(m, (0.02, 1.24, 0.235), 0.06, cell=GOLD, nu=7, nv=4, sz=0.45)
    # gogus ziri / korsaj oymasi
    ellipsoid(m, (0.02, 1.62, 0.16), 0.26, cell=ST_M, nu=10, nv=4, sx=1.05, sy=0.55, sz=0.55)
    # omuzlar + pelerin (arkada yanlara dokulen)
    ellipsoid(m, (0.02, 1.80, 0.0), 0.40, cell=ST_M, nu=10, nv=4, sx=1.0, sy=0.32, sz=0.62)
    for sx in (-1, 1):
        tube(m, [(sx * 0.30 + 0.02, 1.80, -0.06), (sx * 0.44 + 0.02, 1.46, -0.14), (sx * 0.48 + 0.02, 0.98, -0.16), (sx * 0.50 + 0.02, 0.50, -0.12)], [0.075, 0.085, 0.08, 0.06], cell=ST_M, sides=5)
    # kollar: sol kol goguste (el kalp hizasi), sag kol asada kilicin kabzasinda
    tube(m, [(-0.30, 1.80, 0.0), (-0.44, 1.56, 0.08), (-0.34, 1.44, 0.28), (-0.12, 1.52, 0.33)], [0.10, 0.09, 0.085, 0.075], cell=ST_L, sides=6)
    tube(m, [(0.34, 1.80, 0.0), (0.46, 1.54, 0.08), (0.44, 1.24, 0.24), (0.30, 1.06, 0.36)], [0.10, 0.09, 0.085, 0.08], cell=ST_L, sides=6)
    ellipsoid(m, (-0.10, 1.54, 0.35), 0.065, cell=ST_L, nu=7, nv=4)
    ellipsoid(m, (0.29, 1.06, 0.38), 0.065, cell=ST_L, nu=7, nv=4)
    # kilic: kabza elde, genis bicak asagi, ucu kagide yakin; siperlik altin, kabza kahve
    tube(m, [(0.30, 1.10, 0.39), (0.29, 0.74, 0.44), (0.28, 0.40, 0.47), (0.28, 0.22, 0.48)], [0.058, 0.075, 0.066, 0.006], cell=IRON_L, sides=4, twist=math.pi / 4)
    box(m, 0.12, 0.48, 1.05, 1.11, 0.36, 0.42, BRZ)
    tube(m, [(0.30, 1.11, 0.39), (0.31, 1.30, 0.38)], [0.034, 0.032], cell=WOOD_D, sides=6)
    ellipsoid(m, (0.31, 1.33, 0.38), 0.05, cell=GOLD, nu=6, nv=3)
    # bas + sac + yuz
    hc = np.array([0.02, 2.14, 0.05])
    _face(m, hc, s=0.95, cell=ST_L, hair=ST_M)
    ellipsoid(m, hc + np.array([0, -0.02, -0.16]), 0.14, cell=ST_M, nu=8, nv=4, sy=1.5, sz=0.8)     # arkada uzun sac
    # hale: bas arkasinda, ince disli altin halka (12 isin) + ic halka
    _ring(m, (0.02, 2.26, -0.20), 0.36, 0.040, cell=GOLD, plane='xy', seg=16, sides=4)
    _ring(m, (0.02, 2.26, -0.20), 0.27, 0.024, cell=BRZ, plane='xy', seg=12, sides=4)
    for k in range(12):
        a = 2 * math.pi * k / 12
        tube(m, [(0.02 + math.cos(a) * 0.38, 2.26 + math.sin(a) * 0.38, -0.20), (0.02 + math.cos(a) * 0.47, 2.26 + math.sin(a) * 0.47, -0.20)], [0.03, 0.008], cell=GOLD, sides=4)
    # kanatlar: iki kanat, her biri 3 sira tuy (uzun primer, orta sekonder, kisa ortü) — arkada, yukari ve disa acik
    for sx in (-1, 1):
        root = np.array([sx * 0.22 + 0.02, 1.78, -0.20])
        # kanat kemigi (ust kol)
        tube(m, [root, root + np.array([sx * 0.34, 0.42, -0.06]), root + np.array([sx * 0.62, 0.86, -0.10])], [0.085, 0.07, 0.05], cell=ST_M, sides=5)
        # primer tuy (uzun, asagi-disa yelpaze)
        for k in range(5):
            t = k / 4.0
            base = root + np.array([sx * (0.16 + 0.46 * t), 0.20 + 0.62 * t, -0.07 - 0.02 * k])
            tip = base + np.array([sx * (0.30 + 0.20 * t), -0.42 - 0.50 * (1 - t) * 0.6, -0.04])
            _feather(m, base, tip, 0.085, ST_L if k % 2 else ST_M, bend=np.array([sx * 0.06, 0.0, 0.0]))
        # sekonder tuy (orta, yukari-disa)
        for k in range(5):
            t = k / 4.0
            base = root + np.array([sx * (0.10 + 0.36 * t), 0.30 + 0.36 * t, -0.02])
            tip = base + np.array([sx * (0.44 + 0.24 * t), 0.46 - 0.10 * t, 0.0])
            _feather(m, base, tip, 0.08, ST_L if k % 2 == 0 else ST_M, bend=np.array([0.0, 0.06, 0.0]))
        # kisa ortü tuy (kök uzerinde, asagi)
        for k in range(4):
            t = k / 3.0
            base = root + np.array([sx * (0.04 + 0.16 * t), 0.26 + 0.18 * t, 0.03])
            tip = base + np.array([sx * (0.12 + 0.08 * t), -0.20, 0.02])
            _feather(m, base, tip, 0.075, ST_M)
    return m


def statue_sphinx_v2(seed=3):
    """Kanatli sfenks (1.75 m): oturan aslan govdesi (on pencler onde, arka butlar), nemes basligi (seritli), yuz, kraliyet sakali,
    yana yatik kanatlar (2 sira tuy), kivrik kuyruk; kaide."""
    m = WMesh('statue_sphinx_v2'); rng = random.Random(seed)
    box(m, -0.66, 0.66, 0.0, 0.20, -0.62, 0.90, ST_D, jitter=0.025, rng=rng)
    box(m, -0.58, 0.58, 0.20, 0.28, -0.54, 0.82, ST_M, cell_top=ST_L, jitter=0.02, rng=rng)
    y0 = 0.28
    # govde: arka kalca yuksek, gogus dik (aslan)
    ellipsoid(m, (0.0, y0 + 0.44, -0.22), 0.42, cell=ST_M, nu=12, nv=6, sx=0.86, sy=0.95, sz=1.25)
    ellipsoid(m, (0.0, y0 + 0.62, 0.28), 0.34, cell=ST_L, nu=12, nv=6, sx=0.95, sy=1.15, sz=0.80)
    # gogus yelesi / gogus ziri (katmanli)
    for k in range(3):
        ellipsoid(m, (0.0, y0 + 0.42 + k * 0.16, 0.54 - k * 0.03), 0.26 - k * 0.03, cell=ST_M if k % 2 else ST_L, nu=8, nv=3, sx=1.0, sy=0.40, sz=0.42)
    # on bacaklar: uzun, one uzanmis, pencler
    for sx in (-1, 1):
        tube(m, [(sx * 0.26, y0 + 0.62, 0.36), (sx * 0.27, y0 + 0.34, 0.60), (sx * 0.27, y0 + 0.15, 0.92), (sx * 0.27, y0 + 0.13, 1.10)], [0.165, 0.145, 0.125, 0.115], cell=ST_L, sides=7)
        ellipsoid(m, (sx * 0.27, y0 + 0.12, 1.18), 0.13, cell=ST_M, nu=8, nv=4, sx=1.0, sy=0.75, sz=1.35)     # pençe
        for t in (-1, 0, 1):   # parmaklar
            ellipsoid(m, (sx * 0.27 + t * 0.07, y0 + 0.10, 1.30), 0.05, cell=ST_L, nu=5, nv=3, sz=1.2)
        # arka but: yanda, kivrik diz
        ellipsoid(m, (sx * 0.40, y0 + 0.30, -0.36), 0.26, cell=ST_M, nu=9, nv=5, sx=0.72, sy=0.95, sz=1.30)
        ellipsoid(m, (sx * 0.44, y0 + 0.12, 0.02), 0.15, cell=ST_L, nu=7, nv=4, sy=0.6, sz=1.3)              # arka pençe
    # kuyruk: sag kalcadan kivrilip govdenin yanina yatar
    tube(m, [(0.28, y0 + 0.30, -0.70), (0.48, y0 + 0.20, -0.74), (0.62, y0 + 0.12, -0.48), (0.64, y0 + 0.10, -0.14), (0.58, y0 + 0.12, 0.14)], [0.07, 0.07, 0.065, 0.06, 0.05], cell=ST_M, sides=5)
    ellipsoid(m, (0.58, y0 + 0.12, 0.20), 0.065, cell=ST_L, nu=6, nv=3, sz=1.3)                              # kuyruk pusku
    # boyun + bas: insan yuzu, nemes basligi
    tube(m, [(0.0, y0 + 0.86, 0.32), (0.0, y0 + 1.06, 0.34)], [0.20, 0.185], cell=ST_L, sides=8)
    hc = np.array([0.0, y0 + 1.22, 0.38])
    _face(m, hc, s=0.92, cell=ST_L, hair=None)
    # nemes: alin bandi + iki yana sarkan seritli kanatlar (ST_L/ST_M ardisik); yuzun onu acik kalir
    box(m, -0.21, 0.21, hc[1] + 0.16, hc[1] + 0.23, hc[2] - 0.24, hc[2] + 0.13, ST_L, jitter=0.008, rng=rng)
    box(m, -0.215, 0.215, hc[1] + 0.145, hc[1] + 0.165, hc[2] - 0.02, hc[2] + 0.155, GOLD)                    # altin alin bandi
    for sx in (-1, 1):
        for k in range(4):
            yy = hc[1] + 0.14 - k * 0.115
            w = 0.10 + 0.022 * k
            xc = sx * (0.165 + 0.018 * k)
            box(m, xc - w * 0.5, xc + w * 0.5, yy - 0.105, yy, hc[2] - 0.24 + k * 0.025, hc[2] + 0.065 + k * 0.006, ST_L if k % 2 == 0 else ST_M)
    # kraliyet sakali (ince, bronz-koyu) + alin yilani (altin)
    lathe(m, [(0.040, 0.0), (0.058, 0.06), (0.046, 0.15), (0.022, 0.22)], 0.0, hc[2] + 0.155, hc[1] - 0.21, n=6, cell=BRZ_D, cap_top=True, cap_bottom=True, shade_fn=_shade(BRZ_D))
    ellipsoid(m, (0.0, hc[1] + 0.075, hc[2] + 0.19), 0.032, cell=GOLD, nu=6, nv=3, sy=1.8, sz=0.7)            # alin yilani
    # kanatlar: govdenin yanlarinda, geriye yatik, 2 sira tuy (uzun dis + kisa ust)
    for sx in (-1, 1):
        root = np.array([sx * 0.36, y0 + 0.72, 0.16])
        for k in range(5):
            t = k / 4.0
            base = root + np.array([sx * 0.02 * k, -0.04 * k, -0.02 - 0.10 * k])
            tip = base + np.array([sx * (0.26 + 0.10 * t), 0.42 - 0.10 * k, -0.78 + 0.08 * k])
            _feather(m, base, tip, 0.095, ST_L if k % 2 == 0 else ST_M, bend=np.array([sx * 0.07, 0.05, 0.0]))
        for k in range(4):
            base = root + np.array([sx * 0.04, 0.06 - 0.02 * k, -0.06 - 0.12 * k])
            tip = base + np.array([sx * 0.24, 0.30 - 0.04 * k, -0.48 + 0.04 * k])
            _feather(m, base, tip, 0.085, ST_M, bend=np.array([sx * 0.05, 0.04, 0.0]))
    return m


# ================================================================ kayit
PIECES = [
    ('torch_wall', lambda: torch_wall()),
    ('torch_stand', lambda: torch_stand()),
    ('weapon_rack', lambda: weapon_rack()),
    ('stairs_broken', lambda: stairs_broken()),
    ('window_frame', lambda: window_frame()),
    ('altar_ornate', lambda: altar_ornate()),
    ('pedestal_carved', lambda: pedestal_carved()),
    ('capital_cracked', lambda: capital_cracked()),
    ('gate_iron', lambda: gate_iron()),
    ('chain_swag', lambda: chain_swag()),
    ('shield_trophy', lambda: shield_trophy()),
    ('statue_knight_v2', lambda: statue_knight_v2()),
    ('statue_king_v2', lambda: statue_king_v2()),
    ('statue_angel_v2', lambda: statue_angel_v2()),
    ('statue_sphinx_v2', lambda: statue_sphinx_v2()),
]

if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 and not sys.argv[1].startswith('--') else os.path.join(os.path.dirname(os.path.abspath(__file__)), 'out_props')
    os.makedirs(out, exist_ok=True)
    only = sys.argv[2].split(',') if len(sys.argv) > 2 and not sys.argv[2].startswith('--') and sys.argv[2] != '-' else None
    uni = sys.argv[sys.argv.index('--unity') + 1] if '--unity' in sys.argv else None
    if uni: os.makedirs(uni, exist_ok=True)
    for name, fn in PIECES:
        if only and name not in only: continue
        m = fn(); mn, mx = m.bounds()
        m.save(os.path.join(out, name + '.obj'), mtl='wall_bay.mtl', usemtl='wall', vc=True,
               header='PropsV3b %s (atlas wall_atlas_v2)' % name, title='Hexwrath PropsV3b - eksik proplar + yenilenen heykeller (docs/art/geometry/wallgen)')
        if uni:
            m.save(os.path.join(uni, 'p3_' + name + '.obj'), mtl='wall_bay.mtl', usemtl='wall', vc=False,
                   header='PropsV3b %s (atlas wall_atlas_v2)' % name, title='Hexwrath PropsV3b - eksik proplar + yenilenen heykeller (docs/art/geometry/wallgen)')
        print('%-20s %5d ucgen  x[%.2f,%.2f] y[%.2f,%.2f] z[%.2f,%.2f]  %d KB' % (name, m.count(), mn[0], mx[0], mn[1], mx[1], mn[2], mx[2], os.path.getsize(os.path.join(out, name + '.obj')) // 1024))
