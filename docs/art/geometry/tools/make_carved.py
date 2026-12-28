#!/usr/bin/env python3
"""Hexwrath prosedurel oyma ureticisi (KayKit'te olmayan geometri).

Cikti: docs/art/geometry/carved/out/<ad>.obj (+ .mtl kopyasi) ve onizleme sayfasi.
Tum parcalar KayKit Dungeon olcusuyle uyumlu: Y yukari, metre, duvar modulu 4 x 4 x 1 m,
duvarin on yuzu z=+0.5, arka yuzu z=-0.5 (KayKit wall.obj ile ayni).

Atlas: kaykit_atlas_themed.png hucreleri (meshlib.cuv) - ek doku gerekmez.

Kullanim: python3 make_carved.py [--out ../carved/out] [--only ad1,ad2]
"""
import argparse, math, os, sys, random
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from meshlib import *   # noqa
from render_obj import render, trs, luma_stats

GEO = os.path.dirname(HERE)
OUT = os.path.join(GEO, 'carved', 'out')
ATLAS = os.path.join(GEO, 'kaykit_atlas_themed.png')


# ============================================================ yardimcilar
def tube(m, path, radii, cell, sides=6, cap=True, twist=0.0, v_scale=1.0, cell_alt=None):
    """Yol boyunca (noktalar, yaricap) degisken kesitli tup. cell_alt: sira degisimi."""
    pts = [np.asarray(p, float) for p in path]
    rings = []
    prev_ref = None
    total = 0.0
    for i, p in enumerate(pts):
        if i == 0:
            t = pts[1] - pts[0]
        elif i == len(pts) - 1:
            t = pts[-1] - pts[-2]
        else:
            t = pts[i + 1] - pts[i - 1]
        t = t / max(1e-9, np.linalg.norm(t))
        ref = np.array([0, 0, 1.0]) if abs(t[2]) < 0.9 else np.array([1.0, 0, 0])
        if prev_ref is not None and abs(np.dot(ref, t)) < 0.9:
            pass
        n1 = np.cross(t, ref); n1 /= max(1e-9, np.linalg.norm(n1))
        n2 = np.cross(t, n1)
        if i > 0:
            total += np.linalg.norm(p - pts[i - 1])
        ring = []
        for k in range(sides):
            a = 2 * math.pi * k / sides + twist * i
            r = radii[i] if hasattr(radii, '__len__') else radii
            ring.append(p + (n1 * math.cos(a) + n2 * math.sin(a)) * r)
        rings.append(ring)
    for i in range(len(rings) - 1):
        cc = cell if cell_alt is None else (cell if i % 2 == 0 else cell_alt)
        for k in range(sides):
            j = (k + 1) % sides
            p0, p1, p2, p3 = rings[i][k], rings[i][j], rings[i + 1][j], rings[i + 1][k]
            u0, u1 = k / sides, (k + 1) / sides
            m.quad(p0, p1, p2, p3, cc, uvs=[(u0, 0), (u1, 0), (u1, 1), (u0, 1)])
    if cap:
        # basit fan kapaklar
        for ring, flip, cc in ((rings[0], True, cell), (rings[-1], False, cell)):
            c = np.mean(np.array(ring), axis=0)
            for k in range(sides):
                j = (k + 1) % sides
                if flip:
                    m.tri(c, ring[j], ring[k], cuv(cc, .5, .5), cuv(cc, .3, .3), cuv(cc, .7, .3))
                else:
                    m.tri(c, ring[k], ring[j], cuv(cc, .5, .5), cuv(cc, .3, .3), cuv(cc, .7, .3))


def grid_surface(m, fn, nu, nv, cell, close_u=False, flip=False):
    """fn(u,v)->nokta; nu x nv grid. flip: normal yonu."""
    for i in range(nu if close_u else nu - 1):
        for j in range(nv - 1):
            u0, u1 = i / nu, (i + 1) / nu
            v0, v1 = j / (nv - 1), (j + 1) / (nv - 1)
            p00, p10, p11, p01 = fn(u0, v0), fn(u1, v0), fn(u1, v1), fn(u0, v1)
            if flip:
                p00, p10, p11, p01 = p00, p01, p11, p10
            m.quad(p00, p10, p11, p01, cell, uvs=[(0, 0), (1, 0), (1, 1), (0, 1)])


# ============================================================ 1. SIVRI GOTIK KEMER (4 m modul, acik gecis)
def arch_pointed_gothic(width=4.0, height=4.0, depth=1.0, opening=2.4, spring=2.2, n=7, blocks=True, seed=3):
    """KayKit wall_arched muadili: 4x4x1 m duvar blogu, ortada sivri gotik gecis.
    Gecis: genislik `opening`, yan dikmeler `spring` yuksekliginde, sonra iki yay sivri ucta birlesir.
    Yuzler: on z=+depth/2, arka z=-depth/2. Bloklar harclanmis (derz girintisi 2.5 cm)."""
    rng = random.Random(seed)
    m = Mesh('arch_pointed_gothic')
    hw, hd = width / 2, depth / 2
    ow = opening / 2
    # gecis egrsi: x(t) = ow*(1-t^2)?  Sivri kemer: iki yayin merkezi karsi ayak ucunda.
    # Basitlestirilmis: x = ow * (1 - s)^0.8 , y = spring + (height-spring) * s  -> tepe sivri
    def open_x(y):
        if y <= spring:
            return ow
        s = min(1.0, (y - spring) / max(1e-6, height - spring))
        return ow * (1 - s) ** 0.72
    ys = sorted(set([0.0, 0.9, spring] + [spring + (height - spring) * k / n for k in range(1, n)] + [height]))
    # --- yan dikmeler (jambs) ve yay bloklari: sol ve sag, on ve arka yuz + gecis ic yuzu (sova)
    for side in (-1, 1):
        for k in range(len(ys) - 1):
            y0, y1 = ys[k], ys[k + 1]
            x0 = side * open_x(y0); x1 = side * open_x(y1)
            xa, xb = sorted([x0, x1])
            xin0, xin1 = x0, x1
            # blok: dis sinir duvar kenari (hw), ic sinir gecis
            xo = side * hw
            xa_, xb_ = sorted([xo, xin0 if abs(xin0 - xin1) < 1e-9 else xin0])
            # on yuz blogu (kabartmali, hafif geri cekilmis harcla)
            inset = 0.012 if k % 2 else 0.0
            zf = hd - inset
            # dortgen (x dis..ic, y0..y1) egik ust kenar icin: on yuz
            A = np.array([xo, y0, zf]); B = np.array([xin0, y0, zf])
            C = np.array([xin1, y1, zf]); D = np.array([xo, y1, zf])
            cell = STONE_L if (k + side) % 3 else STONE_M
            if side < 0:
                m.quad(A, D, C, B, cell, uvs=[(0, 0), (0, 1), (1, 1), (1, 0)])
            else:
                m.quad(A, B, C, D, cell, uvs=[(0, 0), (1, 0), (1, 1), (0, 1)])
            # arka yuz (duz)
            za = -hd
            A2 = np.array([xo, y0, za]); B2 = np.array([xin0, y0, za]); C2 = np.array([xin1, y1, za]); D2 = np.array([xo, y1, za])
            if side < 0:
                m.quad(A2, B2, C2, D2, STONE_M)
            else:
                m.quad(A2, D2, C2, B2, STONE_M)
            # gecis ic yuzu (sove) - onden arkaya
            if abs(xin0 - xin1) < 1e-6:
                p0 = np.array([xin0, y0, hd]); p1 = np.array([xin0, y0, -hd]); p2 = np.array([xin0, y1, -hd]); p3 = np.array([xin0, y1, hd])
                if side > 0:
                    m.quad(p0, p3, p2, p1, STONE_M)
                else:
                    m.quad(p0, p1, p2, p3, STONE_M)
            else:
                # egik sove yuzu
                p0 = np.array([xin0, y0, hd]); p1 = np.array([xin0, y0, -hd]); p2 = np.array([xin1, y1, -hd]); p3 = np.array([xin1, y1, hd])
                if side > 0:
                    m.quad(p0, p3, p2, p1, STONE_M)
                else:
                    m.quad(p0, p1, p2, p3, STONE_M)
    # --- ust dolgu (tepe sivrinin ustu duvar ustune kadar) ve alt etek (yok; gecis zemine kadar)
    # tepe: son yay noktasi x=0, y=height. Ustte kalan bosluk yok (height=duvar yuksekligi).
    # --- yan kenar kapaklari (x=±hw, dis yuz) - modul birlestiginde gorunmez ama kapali olsun
    for side in (-1, 1):
        x = side * hw
        p0 = np.array([x, 0, hd]); p1 = np.array([x, 0, -hd]); p2 = np.array([x, height, -hd]); p3 = np.array([x, height, hd])
        if side > 0:
            m.quad(p0, p3, p2, p1, STONE_M)
        else:
            m.quad(p0, p1, p2, p3, STONE_M)
    # --- ust yuz (kalınlık)
    m.quad((-hw, height, -hd), (hw, height, -hd), (hw, height, hd), (-hw, height, hd), STONE_M)
    # --- kabartma sovyeler: gecis kenarinda disa tasan tas cerceve (sivri kemeri okutur)
    for side in (-1, 1):
        prev = None
        for k in range(len(ys) - 1):
            y0, y1 = ys[k], ys[k + 1]
            x0 = side * open_x(y0); x1 = side * open_x(y1)
            # cerceve seridi: gecis kenarindan disa 0.22 m, on yuzden 0.06 m one
            w = 0.20
            xo0 = x0 + side * w; xo1 = x1 + side * w
            z0 = hd + 0.055; z1 = hd - 0.01
            p0 = np.array([x0, y0, z0]); p1 = np.array([xo0, y0, z0]); p2 = np.array([xo1, y1, z0]); p3 = np.array([x1, y1, z0])
            cc = BRONZE_D if False else STONE_L
            if side < 0:
                m.quad(p0, p3, p2, p1, cc)
                # dis yan (xo) ve ust
                m.quad((xo0, y0, z0), (xo0, y0, z1), (xo1, y1, z1), (xo1, y1, z0), STONE_M)
                m.quad((x0, y0, z0), (x0, y0, z1), (xo0, y0, z1), (xo0, y0, z0), STONE_D) if k == 0 else None
            else:
                m.quad(p0, p1, p2, p3, cc)
                m.quad((xo0, y0, z0), (xo1, y1, z0), (xo1, y1, z1), (xo0, y0, z1), STONE_M)
                m.quad((x0, y0, z0), (xo0, y0, z0), (xo0, y0, z1), (x0, y0, z1), STONE_D) if k == 0 else None
    # --- kilit tasi (tepede, hafif cikik)
    m.box(-0.22, 0.22, height - 0.55, height - 0.05, hd - 0.01, hd + 0.11, STONE_L, top=STONE_L, skip=('back',))
    # --- harclar: yatay sira cizgileri icin ince girintili bantlar (on yuz)
    for y in ys[1:-1]:
        for side in (-1, 1):
            xin = side * open_x(y); xo = side * hw
            xa, xb = sorted([xin, xo])
            m.box(xa, xb, y - 0.02, y + 0.02, hd - 0.02, hd + 0.004, STONE_XD, skip=('back', 'top', 'bottom', 'left', 'right'))
    return m


# ============================================================ 2. SIVRI NIS (duvara oyulmus, 2.4 m)
def niche_pointed(width=2.2, height=3.4, depth=0.42, seed=5):
    """Duvara girintili sivri nis: cerceve, ic bosluk (arka duvar koyu), ic yuzler, taban konsolu."""
    m = Mesh('niche_pointed')
    hw = width / 2
    spring = height * 0.52
    z0 = 0.0          # duvar yuzu
    zb = -depth       # nis arka duvari

    def ox(y):
        if y <= spring:
            return hw
        s = min(1.0, (y - spring) / (height - spring))
        return hw * (1 - s) ** 0.72
    n = 7
    ys = [spring + (height - spring) * k / n for k in range(n + 1)]
    # ic arka duvar (koyu)
    pts = [(-hw, 0.0)] + [(-ox(y), y) for y in ys] + [(ox(y), y) for y in reversed(ys)] + [(hw, 0.0)]
    # arka duvar poligonu: taban -hw..hw (y=0.18), tepe (0,height)
    base_y = 0.22
    fan = [(-hw, base_y), (-ox(ys[0]), ys[0])] + [(-ox(y), y) for y in ys[1:]] + [(ox(y), y) for y in reversed(ys)] + [(ox(ys[0]), ys[0]), (hw, base_y)]
    c = np.array([0, base_y + 0.2, zb])
    for i in range(len(fan) - 1):
        a = fan[i]; b = fan[i + 1]
        m.tri(c, (b[0], b[1], zb), (a[0], a[1], zb), cuv(STONE_XD, .5, .5), cuv(STONE_XD, .3, .3), cuv(STONE_XD, .7, .3))
    # ic yan yuzler (sova): nis kenarindan duvar yuzune
    def wall_side(side):
        # dikdortgen bolge: x = side*hw, y 0..spring ; yay bolgesi: egik serit
        yb = base_y
        p = [(side * hw, yb, zb), (side * hw, yb, z0), (side * hw, spring, z0), (side * hw, spring, zb)]
        if side > 0:
            m.quad(p[0], p[3], p[2], p[1], STONE_M)
        else:
            m.quad(p[0], p[1], p[2], p[3], STONE_M)
        for k in range(len(ys) - 1):
            y0, y1 = ys[k], ys[k + 1]
            x0 = side * ox(y0); x1 = side * ox(y1)
            a = (x0, y0, zb); b = (x0, y0, z0); c2 = (x1, y1, z0); d = (x1, y1, zb)
            if side > 0:
                m.quad(a, d, c2, b, STONE_M)
            else:
                m.quad(a, b, c2, d, STONE_M)
    wall_side(-1); wall_side(1)
    # taban (konsol yuzeyi) + onunde oyulmus konsol tasi
    m.quad((-hw, base_y, zb), (hw, base_y, zb), (hw, base_y, z0 + 0.10), (-hw, base_y, z0 + 0.10), STONE_D)
    m.box(-hw - 0.16, hw + 0.16, base_y - 0.14, base_y, z0 - 0.02, z0 + 0.14, STONE_M, top=STONE_L, skip=('back',))
    m.box(-hw * 0.6, hw * 0.6, base_y - 0.34, base_y - 0.14, z0 - 0.02, z0 + 0.05, STONE_D, skip=('back',))
    # cerceve: disa tasan 0.16 m serit, 6 cm one
    w = 0.16
    for side in (-1, 1):
        xo = side * (hw + w); xi = side * hw
        # dikdortgen cerceve parcasi
        m.box(min(xo, xi), max(xo, xi), base_y - 0.14, spring, z0 - 0.01, z0 + 0.065, STONE_L, skip=('back', 'bottom'))
        for k in range(len(ys) - 1):
            y0, y1 = ys[k], ys[k + 1]
            xi0 = side * ox(y0); xi1 = side * ox(y1); xo0 = side * (ox(y0) + w); xo1 = side * (ox(y1) + w)
            p0 = (xi0, y0, z0 + 0.065); p1 = (xo0, y0, z0 + 0.065); p2 = (xo1, y1, z0 + 0.065); p3 = (xi1, y1, z0 + 0.065)
            if side < 0:
                m.quad(p0, p3, p2, p1, STONE_L)
                m.quad((xo0, y0, z0 + 0.065), (xo0, y0, z0 - 0.01), (xo1, y1, z0 - 0.01), (xo1, y1, z0 + 0.065), STONE_M)
            else:
                m.quad(p0, p1, p2, p3, STONE_L)
                m.quad((xo0, y0, z0 + 0.065), (xo1, y1, z0 + 0.065), (xo1, y1, z0 - 0.01), (xo0, y0, z0 - 0.01), STONE_M)
    # kilit tasi (bronz kapak)
    m.box(-0.16, 0.16, height - 0.30, height + 0.06, z0 - 0.01, z0 + 0.10, BRONZE_D, top=BRONZE_L, skip=('back',))
    return m


# ============================================================ 3. KIRIK BLOK + MOLOZ KUMESI
def rubble_pile(seed=11, radius=1.6, count=14, height=0.9):
    """KayKit rubble_large'tan daha kucuk, harclanmis kirik blok yigini (duvar dibi)."""
    rng = random.Random(seed)
    m = Mesh('rubble_pile')
    for i in range(count):
        ang = rng.uniform(0, 2 * math.pi)
        d = radius * (rng.random() ** 0.7)
        x = d * math.cos(ang); z = d * math.sin(ang) * 0.75
        sx = rng.uniform(0.28, 0.85); sy = rng.uniform(0.18, 0.5); sz = rng.uniform(0.22, 0.6)
        y = (1 - d / radius) * height * rng.uniform(0.3, 0.9) + sy * 0.35
        M = trans(x, y, z) @ rot_y(rng.uniform(0, 6.28)) @ rot_x(rng.uniform(-0.35, 0.35)) @ rot_z(rng.uniform(-0.3, 0.3))
        cell = rng.choice([STONE_M, STONE_D, STONE_XD, RUBBLE_L, RUBBLE])
        m.box(-sx / 2, sx / 2, -sy / 2, sy / 2, -sz / 2, sz / 2, cell, top=cell, xf=M, jitter=0.10, rng=rng)
    return m


def broken_block(seed=17):
    """Tek kirik buyuk blok (yarik duvar parcasi): 1.6 x 1.1 x 0.9 m, kirik ust, ic harci acik."""
    rng = random.Random(seed)
    m = Mesh('broken_block')
    # alt iki saglam blok
    m.box(-0.8, 0.0, 0.0, 0.55, -0.45, 0.45, STONE_M, top=STONE_L, jitter=0.03, rng=rng)
    m.box(0.0, 0.82, 0.0, 0.52, -0.42, 0.44, STONE_D, top=STONE_M, jitter=0.035, rng=rng)
    # kirik ust parcalar (egik, bosluklu)
    m.box(-0.78, -0.12, 0.56, 0.86, -0.40, 0.40, STONE_L, top=STONE_M, xf=trans(0, 0.56, 0) @ rot_z(0.08) @ trans(0, -0.56, 0), jitter=0.07, rng=rng)
    m.box(0.10, 0.78, 0.53, 0.72, -0.40, 0.38, STONE_M, top=STONE_D, xf=trans(0, 0.53, 0) @ rot_z(-0.14) @ trans(0, -0.53, 0), jitter=0.08, rng=rng)
    # kopmus kucuk parcalar
    for (x, y, z, s) in [(-0.55, 0.95, 0.1, 0.18), (0.5, 0.80, 0.25, 0.14), (0.9, 0.25, 0.1, 0.22), (-0.95, 0.15, 0.2, 0.2)]:
        M = trans(x, y, z) @ rot_y(rng.uniform(0, 6)) @ rot_x(rng.uniform(-.5, .5))
        m.box(-s, s, -s * .7, s * .7, -s, s, STONE_XD, xf=M, jitter=0.12, rng=rng)
    # kirik ic yuzu: harç/acik tas (duz koyu panel, yarik)
    m.box(-0.10, 0.10, 0.56, 0.80, 0.12, 0.42, STONE_XD, skip=('bottom',), jitter=0.05, rng=rng)
    return m


# ============================================================ 4. BUZ CIKINTISI / SARKIT
def ice_speleothem(seed=23, height=1.8, radius=0.28, hanging=True, n=6):
    """Buz sarkiti (hanging) veya buz dikiti: kivrimli, fasetli, keskin uc; 3-4 katman buz."""
    rng = random.Random(seed)
    m = Mesh('ice_stalactite' if hanging else 'ice_stalagmite')
    # omurga: hafif kivrim
    pts = []; radii = []
    for k in range(n + 1):
        t = k / n
        y = height * (1 - t) if hanging else height * t
        bend = math.sin(t * math.pi * 1.3 + seed) * 0.10 * radius * 3
        pts.append((bend + rng.uniform(-.03, .03), y, rng.uniform(-.04, .04)))
        if hanging:
            radii.append(radius * (0.25 + 0.75 * (t ** 0.75)) * (1 + 0.12 * math.sin(t * 9 + seed)))
        else:
            radii.append(radius * (0.25 + 0.75 * ((1 - t) ** 0.75)) * (1 + 0.12 * math.sin(t * 9 + seed)))
    # 6 kenarli tup, her halkada donus kaymasi (faset)
    tube(m, pts, radii, ICE_L, sides=6, cap=True, twist=0.18, cell_alt=ICE_D)
    # ek buz pullari (kucuk prizmalar) - isik kirilimi
    for i in range(3):
        a = rng.uniform(0, 6.28); t = rng.uniform(0.25, 0.7)
        y = height * (1 - t) if hanging else height * t
        r = radius * (0.3 + 0.5 * t)
        M = trans(math.cos(a) * r * 0.6, y, math.sin(a) * r * 0.6) @ rot_y(a) @ rot_x(rng.uniform(-0.5, 0.5))
        m.box(-r * 0.35, r * 0.35, -0.22, 0.22, -r * 0.25, r * 0.25, ICE_D, top=ICE_L, xf=M, jitter=0.10, rng=rng)
    return m


def ice_outcrop(seed=31, width=3.2, height=2.6, depth=0.8):
    """Duvardan/zeminden cikan buzul cikinti: 4-6 dikit birlesimi + yatay buz sirti."""
    rng = random.Random(seed)
    m = Mesh('ice_outcrop')
    cols = 5
    for i in range(cols):
        x = -width / 2 + width * (i + 0.5) / cols + rng.uniform(-.12, .12)
        h = height * rng.uniform(0.45, 1.0) * (1 - abs(x) / width * 0.9)
        r = rng.uniform(0.22, 0.42) * (0.7 + 0.3 * (1 - abs(x) / width))
        sub = ice_speleothem(seed + i * 7, height=h, radius=r, hanging=False, n=5)
        sub.transform(trans(x, 0, rng.uniform(-.05, .15)))
        _merge(m, sub)
    # yatay buz sirti (arka)
    m.box(-width / 2, width / 2, 0.0, 0.5, -depth / 2, 0.15, ICE_D, top=ICE_L, jitter=0.10, rng=rng)
    # iki kucuk sarkit
    for i in range(2):
        x = rng.uniform(-width / 3, width / 3)
        sub = ice_speleothem(seed + 50 + i, height=rng.uniform(0.5, 0.9), radius=0.14, hanging=True, n=4)
        sub.transform(trans(x, height * 0.75, 0.25))
        _merge(m, sub)
    return m


def _merge(a, b):
    a.P += b.P; a.UV += b.UV; a.N += b.N


# ============================================================ 5. ZINCIR
def chain(seed=41, links=9, link_len=0.34, link_w=0.17, wire=0.045, sides=5, along='y'):
    """Gerçek 3D halka zinciri (KayKit'te yok): her halka 90° donuk, hafif salinim."""
    rng = random.Random(seed)
    m = Mesh('chain')
    step = link_len * 0.72
    for i in range(links):
        M = trans(0, -i * step, 0) @ rot_y((math.pi / 2) * (i % 2)) @ rot_z(rng.uniform(-0.06, 0.06))
        # elips halka: 8 noktali yol, kapali
        pts = []
        K = 10
        for k in range(K + 1):
            a = 2 * math.pi * k / K
            pts.append((math.cos(a) * link_w * 0.5, math.sin(a) * link_len * 0.5, 0.0))
        for k in range(K):
            p0 = np.array(pts[k]); p1 = np.array(pts[k + 1])
            t = (p1 - p0); ln = np.linalg.norm(t); t = t / max(ln, 1e-9)
            nrm = np.array([0, 0, 1.0])
            a1 = p0 + nrm * wire; a2 = p1 + nrm * wire; b1 = p0 - nrm * wire; b2 = p1 - nrm * wire
            w1 = np.cross(t, nrm) * wire
            # 4 yuzlu halka: ust, alt, ic, dis
            q = [p0 + w1, p0 - w1, p1 - w1, p1 + w1]
            for j in range(4):
                pa = q[j] + nrm * wire; pb = q[(j + 1) % 4] + nrm * wire; pc = q[(j + 1) % 4] - nrm * wire; pd = q[j] - nrm * wire
                for tri in ((pa, pb, pc), (pa, pc, pd)):
                    P = [M[:3, :3] @ x + M[:3, 3] for x in tri]
                    nn = np.cross(P[1] - P[0], P[2] - P[0]); ln2 = np.linalg.norm(nn)
                    if ln2 < 1e-12:
                        continue
                    nn /= ln2
                    cc = IRON if j % 2 == 0 else IRON_D
                    m.tri(P[0], P[1], P[2], cuv(cc, .2, .3), cuv(cc, .8, .3), cuv(cc, .8, .7), nn)
    # ust kanca halkasi
    return m


# ============================================================ 6. SARMASIK
def ivy(seed=53, width=2.6, height=3.2, stems=5, leaf=0.17, depth=0.18):
    """Duvara tutunan sarmaşık: ince govde + 3D yaprak kartlari (cift yuzlu, hafif egik)."""
    rng = random.Random(seed)
    m = Mesh('ivy')
    for s in range(stems):
        x = -width / 2 + width * (s + 0.5) / stems + rng.uniform(-.2, .2)
        y0 = rng.uniform(0.0, height * 0.25)
        h = height * rng.uniform(0.55, 1.0)
        n = 9
        path = []
        for k in range(n + 1):
            t = k / n
            path.append((x + math.sin(t * 5 + s * 1.7) * 0.22, y0 + t * h, depth * (0.3 + 0.7 * rng.random()) + 0.02))
        tube(m, path, [0.028 * (1 - 0.5 * k / n) for k in range(n + 1)], MOSS_D, sides=4, cap=False)
        # yapraklar
        for k in range(1, n + 1):
            t = k / n
            bx, by, bz = path[k]
            for q in range(rng.randint(2, 4)):
                ang = rng.uniform(-1.2, 1.2) + (0.6 if q % 2 else -0.6)
                sz = leaf * rng.uniform(0.75, 1.25)
                cx = bx + math.cos(ang) * sz * 1.1; cy = by + rng.uniform(-.12, .12); cz = bz + rng.uniform(-0.02, 0.14)
                # yaprak: ortadan iki ucgen, hafif V kirilmasi
                d1 = np.array([math.cos(ang), math.sin(ang) * 0.9, 0.35]); d1 = d1 / np.linalg.norm(d1) * sz
                d2 = np.array([-math.sin(ang), math.cos(ang) * 0.9, 0.2]); d2 = d2 / np.linalg.norm(d2) * sz * 0.62
                base = np.array([bx, by, bz]); tip = base + d1; l = base + d2 * 0.9 + d1 * 0.45 + np.array([0, 0, 0.05]); r = base - d2 * 0.9 + d1 * 0.45 + np.array([0, 0, 0.05])
                cc = LEAF if rng.random() < 0.6 else LEAF_D
                m.tri(base, l, tip, cuv(cc, .3, .3), cuv(cc, .2, .8), cuv(cc, .8, .8))
                m.tri(base, tip, r, cuv(cc, .3, .3), cuv(cc, .8, .8), cuv(cc, .8, .2))
                # ters yuz (ince)
                m.tri(base, tip, l, cuv(MOSS_D, .3, .3), cuv(MOSS_D, .8, .8), cuv(MOSS_D, .2, .8))
                m.tri(base, r, tip, cuv(MOSS_D, .3, .3), cuv(MOSS_D, .8, .2), cuv(MOSS_D, .8, .8))
    return m


# ============================================================ 7. DUVAR KABARTMASI / FRIZ
def relief_frieze(seed=61, width=4.0, height=0.9, style='skull', depth=0.11):
    """Yatay kabartma panel: 4 m friz, 0.9 m yukseklik, 11 cm kabartma. Uslup: 'skull' (kafatasi-kemik), 'rune' (oyma run dizisi), 'chain' (zincir orgusu)."""
    m = Mesh('relief_frieze_' + style)
    hw = width / 2
    # arka panel (duz)
    m.box(-hw, hw, 0, height, -0.06, 0.0, STONE_M, top=STONE_L, front=STONE_M)
    # ust/alt cerceve silmesi
    m.box(-hw, hw, 0, 0.09, 0.0, depth * 0.75, STONE_L, skip=('back',))
    m.box(-hw, hw, height - 0.09, height, 0.0, depth * 0.75, STONE_L, skip=('back',))
    # motif alani
    yc = height / 2
    n = 5 if style != 'rune' else 7
    slot = width / n
    for i in range(n):
        cx = -hw + slot * (i + 0.5)
        if style == 'skull':
            # stilize kafatasi: kafatası kubbe (4gen prizma) + cene blogu + iki goz cukuru (koyu kutu)
            s = min(slot * 0.32, 0.26)
            m.box(cx - s, cx + s, yc - s * 0.2, yc + s * 0.95, 0.0, depth, STONE_L, top=STONE_L, skip=('back',), jitter=0.06, rng=random.Random(seed + i))
            m.box(cx - s * 0.62, cx + s * 0.62, yc - s * 0.9, yc - s * 0.15, 0.0, depth * 0.78, STONE_M, skip=('back',))
            for sx in (-1, 1):
                m.box(cx + sx * s * 0.42 - s * 0.2, cx + sx * s * 0.42 + s * 0.2, yc + s * 0.22, yc + s * 0.55, depth - 0.005, depth + 0.012, STONE_XD, skip=('back', 'top', 'bottom', 'left', 'right'))
            # burun/kemik cizgisi
            m.box(cx - s * 0.1, cx + s * 0.1, yc - s * 0.12, yc + s * 0.18, depth - 0.004, depth + 0.012, STONE_XD, skip=('back', 'top', 'bottom', 'left', 'right'))
        elif style == 'rune':
            # oyma run: dikey cubuk + 2 capraz (her run farkli aci)
            s = 0.24
            m.box(cx - 0.03, cx + 0.03, yc - s, yc + s, 0.0, depth * 0.9, STONE_L, skip=('back',))
            a = (i * 1.1 + seed * 0.1) % 1.6 - 0.8
            M = trans(cx, yc + 0.06, depth * 0.45) @ rot_z(a)
            m.box(-0.028, 0.028, -s * 0.55, s * 0.55, -depth * 0.45, depth * 0.45, STONE_L, xf=M, skip=())
            M2 = trans(cx, yc - 0.06, depth * 0.45) @ rot_z(-a * 0.8)
            m.box(-0.026, 0.026, -s * 0.45, s * 0.45, -depth * 0.42, depth * 0.42, STONE_M, xf=M2)
            # arka oyuk (koyu)
            m.box(cx - 0.2, cx + 0.2, yc - 0.34, yc + 0.34, -0.002, 0.012, STONE_XD, skip=('back', 'top', 'bottom', 'left', 'right'))
        else:
            # zincir orgusu: 3 egik halka parcasi
            for k in range(3):
                M = trans(cx + (k - 1) * slot * 0.22, yc, depth * 0.5) @ rot_z(0.6 if k % 2 else -0.6)
                m.box(-slot * 0.17, slot * 0.17, -0.055, 0.055, -depth * 0.5, depth * 0.5, STONE_L if k == 1 else STONE_M, xf=M)
    # ara ayiricilar (dikey cita)
    for i in range(n + 1):
        cx = -hw + slot * i
        m.box(cx - 0.045, cx + 0.045, 0.09, height - 0.09, 0.0, depth * 0.55, STONE_D, skip=('back', 'top', 'bottom'))
    return m


# ============================================================ 8. KORNIS (duvar ustu silme, 4 m)
def cornice(width=4.0, depth=0.30, height=0.36, seed=67):
    """Duvardan cikan katli kornis/silme (KayKit'te yok): alt egik pah, orta cikma, ust damlalik, 5 disli modilyon."""
    m = Mesh('cornice')
    hw = width / 2
    # alt pah (egik yuz)
    m.box(-hw, hw, 0.0, 0.10, 0.0, depth * 0.45, STONE_D, top=STONE_M, skip=('back',))
    m.box(-hw, hw, 0.10, 0.24, 0.0, depth, STONE_L, top=STONE_L, skip=('back',), front=STONE_M)
    m.box(-hw, hw, 0.24, height, 0.0, depth * 1.12, STONE_L, top=STONE_L, skip=('back',))
    # modilyon disleri (alt sira)
    for i in range(5):
        cx = -hw + width * (i + 0.5) / 5
        m.box(cx - 0.14, cx + 0.14, 0.02, 0.10, 0.0, depth * 0.78, STONE_M, skip=('back',))
    # golge girintisi (koyu cizgi)
    m.box(-hw, hw, 0.235, 0.25, depth - 0.004, depth + 0.006, STONE_XD, skip=('back', 'top', 'bottom', 'left', 'right'))
    return m


# ============================================================ 9. SUTUN BASI + KAIDE (KayKit pillar 1.5 m ile uyumlu)
def column_capital(width=1.7, height=0.62, depth=1.7):
    """Kare sutun basligi: boyun silmesi -> konik ekinezyon (4 yuzde yaprak/volut kabartmasi) -> abakus.
    KayKit pillar (1,5x1,5) ustune oturur; alt yuz 1,5x1,5'e, ust abakus 1,7'ye tasar."""
    m = Mesh('column_capital')
    h = width / 2
    hn = 0.75          # boyun yari genisligi (1,5 m)
    # boyun silmesi
    m.box(-hn * 0.94, hn * 0.94, 0.0, 0.08, -hn * 0.94, hn * 0.94, STONE_D, top=STONE_M)
    # konik ekinezyon: 4 halkali prizma
    ys = [0.08, 0.20, 0.32, 0.44]; hs = [hn, hn * 1.02, hn * 1.10, hn * 1.24]
    for k in range(len(ys) - 1):
        h0, h1 = hs[k], hs[k + 1]; y0, y1 = ys[k], ys[k + 1]
        r0 = [(-h0, y0, h0), (h0, y0, h0), (h0, y0, -h0), (-h0, y0, -h0)]
        r1 = [(-h1, y1, h1), (h1, y1, h1), (h1, y1, -h1), (-h1, y1, -h1)]
        for i in range(4):
            j = (i + 1) % 4
            m.quad(r0[j], r0[i], r1[i], r1[j], STONE_L if k != 1 else STONE_M, uvs=[(0, 0), (1, 0), (1, 1), (0, 1)])
    # abakus (ust plaka) + alt golge cizgisi
    m.box(-h, h, 0.44, height, -h, h, STONE_M, top=STONE_L)
    m.box(-h * 1.02, h * 1.02, 0.44, 0.47, -h * 1.02, h * 1.02, STONE_D, skip=('top', 'bottom'))
    # dort yuzde yaprak/volut kabartmasi: ortada palmet (3 yaprak), koselerde volut kubbe
    for side in range(4):
        M = rot_y(side * math.pi / 2)
        # yuz duzlemi: yerel z = ~h1 (0.86..1.03) arasi disa tasan yapraklar
        for k in (-1, 0, 1):
            cx = k * 0.30
            zc = hn * (1.06 + 0.07 * (1 - abs(k)))
            Mf = M @ trans(cx, 0.12, zc) @ rot_x(-0.22)
            m.box(-0.11, 0.11, 0.0, 0.30, -0.02, 0.075, STONE_L, top=STONE_L, xf=Mf, skip=('back',), jitter=0.03, rng=random.Random(side * 10 + k + 5))
            m.box(-0.035, 0.035, 0.05, 0.24, 0.07, 0.095, BRONZE_D, xf=Mf)
        for sx in (-1, 1):
            Mv = M @ trans(sx * (hn * 1.12), 0.34, 0.0)
            m.box(-0.09, 0.09, -0.09, 0.09, -0.09, 0.09, BRONZE_D, top=BRONZE_L, xf=Mv @ trans(0, 0, 0.0))
    return m


def column_plinth(width=1.9, height=0.55):
    """Kare sutun kaidesi: iki kademe + bantsiz alt."""
    m = Mesh('column_plinth')
    h = width / 2
    m.box(-h, h, 0.0, 0.18, -h, h, STONE_M, top=STONE_L)
    m.box(-h * 0.86, h * 0.86, 0.18, 0.34, -h * 0.86, h * 0.86, STONE_L, top=STONE_L)
    m.box(-h * 0.76, h * 0.76, 0.34, height, -h * 0.76, h * 0.76, STONE_M, top=STONE_L)
    return m


# ============================================================ 10. KORKULUK (4 m, tas)
def balustrade(width=4.0, height=1.05, depth=0.42, posts=2):
    """Tas korkuluk/parapet: alt bant, ust kusak, aralarda oyma dikmeler (baluster) ve koyu bosluk."""
    m = Mesh('balustrade')
    hw = width / 2
    m.box(-hw, hw, 0.0, 0.16, -depth / 2, depth / 2, STONE_M, top=STONE_L)
    m.box(-hw, hw, height - 0.16, height, -depth / 2 - 0.04, depth / 2 + 0.04, STONE_L, top=STONE_L)
    n = 7
    for i in range(n):
        cx = -hw + width * (i + 0.5) / n
        # baluster: govde 4gen prizma + orta siskinlik (iki kademe)
        m.box(cx - 0.10, cx + 0.10, 0.16, height - 0.16, -0.10, 0.10, STONE_L)
        m.box(cx - 0.15, cx + 0.15, 0.42, 0.68, -0.15, 0.15, STONE_M, top=STONE_L)
    for p in range(posts):
        cx = -hw + width * p / max(1, posts - 1)
        m.box(cx - 0.22, cx + 0.22, 0.0, height + 0.18, -depth / 2 - 0.06, depth / 2 + 0.06, STONE_M, top=STONE_L)
        m.box(cx - 0.27, cx + 0.27, height + 0.18, height + 0.28, -depth / 2 - 0.10, depth / 2 + 0.10, STONE_L, top=STONE_L)
        m.box(cx - 0.15, cx + 0.15, height + 0.28, height + 0.42, -0.15, 0.15, BRONZE_D, top=BRONZE_L)
    return m


# ============================================================ 11. HEYKEL BLOGU / KAIDE
def statue_plinth(seed=71, width=1.9, height=1.5, depth=1.4):
    """Sunak/heykel kaidesi: kademeli taban, oyulmus govde (nişli on yuz), ust plaka, koselerde bronz klampler."""
    m = Mesh('statue_plinth')
    hw, hd = width / 2, depth / 2
    m.box(-hw * 1.12, hw * 1.12, 0.0, 0.22, -hd * 1.12, hd * 1.12, STONE_M, top=STONE_L)
    m.box(-hw, hw, 0.22, height - 0.26, -hd, hd, STONE_L, top=STONE_L, front=STONE_M)
    m.box(-hw * 1.08, hw * 1.08, height - 0.26, height, -hd * 1.08, hd * 1.08, STONE_L, top=STONE_L)
    # on yuzde oyulmus panel: cerceve + ic girinti (koyu) + ortada kemerli motif
    zf = hd + 0.001
    m.box(-hw * 0.72, hw * 0.72, 0.48, height - 0.52, zf - 0.01, zf + 0.04, STONE_M, skip=('back',))
    m.box(-hw * 0.60, hw * 0.60, 0.58, height - 0.62, zf + 0.04, zf + 0.055, STONE_XD, skip=('back', 'top', 'bottom', 'left', 'right'))
    # kemerli kabartma (icte)
    m.box(-0.10, 0.10, 0.66, height - 0.70, zf + 0.055, zf + 0.095, STONE_L, skip=('back',))
    m.box(-0.32, 0.32, 0.66, 0.76, zf + 0.055, zf + 0.095, STONE_L, skip=('back',))
    # koselerde bronz klampler
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.box(sx * hw - 0.09, sx * hw + 0.09, 0.22, 0.42, sz * hd - 0.09, sz * hd + 0.09, BRONZE_D, top=BRONZE_L)
            m.box(sx * hw - 0.09, sx * hw + 0.09, height - 0.42, height - 0.26, sz * hd - 0.09, sz * hd + 0.09, BRONZE_D, top=BRONZE_L)
    return m


# ============================================================ 12. DIKIS KEMERI / PAYANDA (kemerli gecis icin destek)
def arch_rib(span=2.4, rise=1.6, depth=0.36, thickness=0.22, n=7, seed=73):
    """Sivri kemer kaburgasi (payanda): gecis ustunde one cikan tas kaburga. Tek parca, 0..rise+? yukseklik.
    X: -span/2..span/2, Y: 0..rise, Z: -depth/2..depth/2."""
    m = Mesh('arch_rib')
    pts_o = []; pts_i = []
    for k in range(n + 1):
        t = k / n
        ang = t * math.pi / 2
        x = -(span / 2) * math.cos(ang) ** 0.8 if True else 0
        # iki yarim yay: sol yari t 0..0.5, sag yari 0.5..1
        if t <= 0.5:
            a = t * math.pi  # 0..pi/2
            x = -(span / 2) * math.cos(a); y = rise * math.sin(a) ** 0.9
        else:
            a = (1 - t) * math.pi          # 0.5 -> pi/2 (tepe), 1 -> 0 (sag ayak)
            x = (span / 2) * math.cos(a); y = rise * math.sin(a) ** 0.9
        # dis ve ic nokta (merkezden isinla)
        d = np.array([x, y]); ln = np.linalg.norm(d); d = d / max(ln, 1e-9)
        pts_o.append((x + d[0] * thickness, y + d[1] * thickness)); pts_i.append((x, y))
    # duzelt: t=0 ve 1 alt uclari (ayaklar) - dis nokta yukarida kalir
    for k in range(n):
        o0, o1 = pts_o[k], pts_o[k + 1]; i0, i1 = pts_i[k], pts_i[k + 1]
        for z0, z1, cc in ((depth / 2, -depth / 2, STONE_L),):
            p = [(i0[0], i0[1], depth / 2), (o0[0], o0[1], depth / 2), (o1[0], o1[1], depth / 2), (i1[0], i1[1], depth / 2)]
            m.quad(*p, cc)
            p = [(i0[0], i0[1], -depth / 2), (o0[0], o0[1], -depth / 2), (o1[0], o1[1], -depth / 2), (i1[0], i1[1], -depth / 2)]
            m.quad(*p[::-1], STONE_M)
            # dis yuz
            m.quad((o0[0], o0[1], depth / 2), (o0[0], o0[1], -depth / 2), (o1[0], o1[1], -depth / 2), (o1[0], o1[1], depth / 2), STONE_M)
            # ic yuz (alt)
            m.quad((i0[0], i0[1], depth / 2), (i1[0], i1[1], depth / 2), (i1[0], i1[1], -depth / 2), (i0[0], i0[1], -depth / 2), STONE_D)
    # ucta kilit tasi
    m.box(-0.14, 0.14, rise - 0.10, rise + thickness + 0.08, -depth / 2 - 0.05, depth / 2 + 0.05, BRONZE_D, top=BRONZE_L)
    return m


# ============================================================ kayit listesi
PIECES = [
    ('arch_pointed_gothic', lambda: arch_pointed_gothic()),
    ('arch_rib', lambda: arch_rib()),
    ('niche_pointed', lambda: niche_pointed()),
    ('cornice', lambda: cornice()),
    ('relief_frieze_skull', lambda: relief_frieze(style='skull')),
    ('relief_frieze_rune', lambda: relief_frieze(style='rune')),
    ('relief_frieze_chain', lambda: relief_frieze(style='chain')),
    ('column_capital', lambda: column_capital()),
    ('column_plinth', lambda: column_plinth()),
    ('balustrade', lambda: balustrade()),
    ('statue_plinth', lambda: statue_plinth()),
    ('broken_block', lambda: broken_block()),
    ('rubble_pile', lambda: rubble_pile()),
    ('ice_stalactite', lambda: ice_speleothem(23, 1.8, 0.28, True)),
    ('ice_stalagmite', lambda: ice_speleothem(29, 1.5, 0.30, False)),
    ('ice_outcrop', lambda: ice_outcrop()),
    ('chain', lambda: chain()),
    ('ivy', lambda: ivy()),
]

MTL = """# Hexwrath - KayKit atlasli oyma parcalari icin materyal (KayKit_Themed.mat ile ayni atlas)
newmtl texture
Ka 1.0 1.0 1.0
Kd 1.0 1.0 1.0
Ks 0.05 0.05 0.05
Ns 20
d 1.0
illum 2
map_Kd kaykit_atlas_themed.png
"""


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--out', default=OUT)
    ap.add_argument('--only', default='')
    ap.add_argument('--preview', default='')
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    open(os.path.join(a.out, 'kaykit_themed.mtl'), 'w').write(MTL)
    only = [s for s in a.only.split(',') if s]
    rows = []
    for name, fn in PIECES:
        if only and name not in only:
            continue
        m = fn()
        path = os.path.join(a.out, name + '.obj')
        m.save(path)
        mn, mx = m.bounds()
        rows.append((name, len(m.P), mn, mx))
        print('%-22s %5d ucgen  x[%.2f,%.2f] y[%.2f,%.2f] z[%.2f,%.2f]  %.0f KB' % (
            name, len(m.P), mn[0], mx[0], mn[1], mx[1], mn[2], mx[2], os.path.getsize(path) / 1024))
    return rows


if __name__ == '__main__':
    main()
