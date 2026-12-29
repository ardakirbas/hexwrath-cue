#!/usr/bin/env python3
"""Duvar 2.0 heykel sinifi parcalari (prosedurel, atlas wall_atlas_v2.png).
Her parca WMesh dondurur; taban y=0, duvara bakan arka -z, on yuz +z (kaykit duvari gibi).
"""
import math, random
import numpy as np
from wmesh import WMesh, auv, cell_rgb, rot_y, rot_x, rot_z, trans
from prims import lathe, tube, ellipsoid, box, prism, _col

ST = (0, 0)      # taban tas #5b6c7b
ST_L = (0, 1)    # acik tas #7a8b99
ST_D = (0, 2)    # koyu tas #3f4d5c
ST_M = (0, 3)    # orta tas
ST_W = (1, 0)    # sicak tas
ST_XD = (4, 7)   # en koyu
BRZ = (3, 0); BRZ_D = (3, 1); GOLD = (3, 2)
WOOD = (3, 3); WOOD_D = (3, 4); IRON = (3, 5); IRON_L = (3, 6)
BONE = (3, 7); BONE_L = (4, 4); RED = (4, 5); RED_L = (4, 6); FIRE = (4, 2); FIRE_D = (4, 3); MOSS = (2, 6); MOSS_D = (2, 7)


def _shade(cell):
    return lambda y: 0.80 + 0.28 * max(0.0, min(1.0, y))


# ---------------------------------------------------------------- 1. NIS HEYKELI: AZIZ (baslikli, asali)
def statue_saint(seed=1):
    m = WMesh('statue_saint'); rng = random.Random(seed)
    # kaya/tabani blok (heykel ayaklarinin oturdugu kaba tas)
    box(m, -0.55, 0.55, 0.0, 0.22, -0.42, 0.42, ST_D, jitter=0.04, rng=rng)
    # cuppe (govde): uzun kefen, tabanda genis -> omuzda dar
    prof = [(0.52, 0.22), (0.50, 0.45), (0.42, 0.85), (0.36, 1.15), (0.34, 1.32), (0.42, 1.52), (0.44, 1.66), (0.30, 1.76), (0.16, 1.80)]
    lathe(m, prof, 0.0, 0.02, 0.0, n=10, cell=ST_L, cap_top=True, sx=1.0, sz=0.72, shade_fn=_shade(ST_L))
    # gogus kirikligi: kefenin onunde bir kat daha (drapeli)
    box(m, -0.24, 0.24, 0.95, 1.62, 0.24, 0.34, ST_M, jitter=0.06, rng=rng)
    # baslik (kukuleta): kafa + onu acik koyu yuz
    ellipsoid(m, (0.0, 1.98, 0.05), 0.26, cell=ST_L, nu=10, nv=6, sy=1.18, sz=0.95)
    lathe(m, [(0.30, 1.84), (0.27, 2.05), (0.16, 2.26), (0.0, 2.34)], 0.0, 0.0, 0.0, n=10, cell=ST_M, sx=1.0, sz=0.95, shade_fn=_shade(ST_M))
    # yuz oyugu (koyu ic yuz) - kukuletin onunde hafif cokuk
    ellipsoid(m, (0.0, 1.96, 0.215), 0.15, cell=ST_XD, nu=8, nv=4, sy=1.25, sz=0.45)
    # omuzlar / pelerin
    ellipsoid(m, (0.0, 1.66, 0.0), 0.50, cell=ST_M, nu=10, nv=4, sy=0.32, sz=0.62)
    # kollar: dirseklerde kirik, eller goguste birlesik (dua)
    for sx in (-1, 1):
        tube(m, [(sx * 0.44, 1.62, 0.02), (sx * 0.52, 1.25, 0.12), (sx * 0.30, 1.10, 0.30), (sx * 0.06, 1.20, 0.38)], [0.15, 0.13, 0.12, 0.09], cell=ST_L, sides=6)
    # dua eden eller
    ellipsoid(m, (0.0, 1.24, 0.40), 0.11, cell=ST_L, nu=8, nv=4, sy=1.2, sz=0.8)
    # asa (sol elde): uzun, ucunda halka
    tube(m, [(-0.56, 0.22, 0.18), (-0.58, 1.4, 0.20), (-0.56, 2.5, 0.18), (-0.50, 2.72, 0.16)], 0.045, cell=ST_D, sides=6)
    # asa halkasi (basit 8-gen halka)
    _ring(m, (-0.50, 2.86, 0.16), 0.15, 0.035, cell=BRZ, plane='yz')
    # hale: bas arkasinda ince disk halkasi
    _ring(m, (0.0, 2.10, -0.22), 0.42, 0.05, cell=BRZ_D, plane='xy')
    return m


def _ring(m, c, R, r, cell=BRZ, plane='xy', seg=12, sides=5):
    """Torus halkasi (disk/hale/zincir baklasi)."""
    c = np.asarray(c, float); P = []
    for i in range(seg + 1):
        a = 2 * math.pi * i / seg
        if plane == 'xy': p = c + np.array([math.cos(a) * R, math.sin(a) * R, 0])
        elif plane == 'yz': p = c + np.array([0, math.sin(a) * R, math.cos(a) * R])
        else: p = c + np.array([math.cos(a) * R, 0, math.sin(a) * R])
        P.append(p)
    tube(m, P, r, cell=cell, sides=sides, cap=False)


# ---------------------------------------------------------------- 2. NIS HEYKELI: MELEK (kanatli, kilicli)
def statue_angel(seed=2):
    m = WMesh('statue_angel'); rng = random.Random(seed)
    box(m, -0.55, 0.55, 0.0, 0.20, -0.40, 0.40, ST_D, jitter=0.04, rng=rng)
    # uzun elbise: belden asagi genisleyen, hafif saga egik
    prof = [(0.46, 0.20), (0.44, 0.60), (0.34, 1.05), (0.27, 1.30), (0.26, 1.50), (0.34, 1.68), (0.36, 1.80), (0.22, 1.90), (0.12, 1.94)]
    lathe(m, prof, 0.0, 0.0, 0.0, n=10, cell=ST_L, sx=1.0, sz=0.70, shade_fn=_shade(ST_L))
    # bas + sac (arkada topuz)
    ellipsoid(m, (0.0, 2.10, 0.03), 0.19, cell=ST_L, nu=10, nv=6, sy=1.15)
    ellipsoid(m, (0.0, 2.14, -0.14), 0.15, cell=ST_M, nu=8, nv=4, sy=1.2)
    # kollar: biri yukarida kilic tutar, biri asagi
    tube(m, [(-0.32, 1.74, 0.0), (-0.44, 1.52, 0.12), (-0.36, 1.36, 0.34), (-0.22, 1.44, 0.44)], [0.11, 0.10, 0.09, 0.08], cell=ST_L, sides=6)
    tube(m, [(0.32, 1.74, 0.0), (0.46, 1.50, 0.08), (0.42, 1.20, 0.20), (0.30, 0.98, 0.30)], [0.11, 0.10, 0.09, 0.08], cell=ST_L, sides=6)
    # kilic: asagi dogru, ucu yerde (buyuk, gotik)
    tube(m, [(0.30, 1.02, 0.32), (0.26, 0.55, 0.40), (0.22, 0.24, 0.42)], [0.055, 0.07, 0.005], cell=IRON_L, sides=4)
    box(m, 0.12, 0.48, 0.96, 1.04, 0.30, 0.38, BRZ, rng=rng)
    # kanatlar: her iki yanda yelpaze seklinde 3 katman tuyler (arkada yukari acik)
    for sx in (-1, 1):
        for k in range(3):
            # katman: uzun yassı prizma, yukari-disa acik
            base = np.array([sx * (0.28 + 0.04 * k), 1.62 - 0.10 * k, -0.18 - 0.06 * k])
            tip = np.array([sx * (0.95 + 0.25 * k), 2.45 - 0.30 * k, -0.30 - 0.06 * k])
            w = 0.10
            dirv = tip - base; side = np.array([0, 0.55 * w, -0.6 * w]) * sx
            p0 = base + side; p1 = base - side; p2 = tip - side * 0.3; p3 = tip + side * 0.3
            nrm = np.cross(p1 - p0, p3 - p0); nrm = nrm / max(1e-9, np.linalg.norm(nrm))
            cc = _col(ST_L if k != 1 else ST_M, 0.95, 0.6)
            th = np.array([0, 0, 0.06])
            for sgn in (1, -1):
                a, b, c, d = p0 + th * sgn, p1 + th * sgn, p2 + th * sgn, p3 + th * sgn
                if sgn < 0: m.quad(a, d, c, b, ST_L if k != 1 else ST_M, cols=[cc] * 4)
                else: m.quad(a, b, c, d, ST_L if k != 1 else ST_M, cols=[cc] * 4)
            m.quad(p0, p1, p2, p3, ST_L if k != 1 else ST_M, cols=[cc] * 4) if False else None
            # uc yuzleri kapat
            for (a, b, c, d) in ((p0, p1, p1 + th, p0 + th), (p3, p2, p2 + th, p3 + th), (p0, p3, p3 + th, p0 + th), (p1, p2, p2 + th, p1 + th)):
                pass
    # hale (altin, bas arkasinda)
    _ring(m, (0.0, 2.22, -0.20), 0.34, 0.045, cell=GOLD, plane='xy')
    return m


# ---------------------------------------------------------------- 3. NIS HEYKELI: SFENKS (oturan, kanatli)
def statue_sphinx(seed=3):
    m = WMesh('statue_sphinx'); rng = random.Random(seed)
    box(m, -0.62, 0.62, 0.0, 0.24, -0.42, 0.46, ST_D, jitter=0.03, rng=rng)
    # govde: oturan aslan (kalca yuksek arkada, gogus onde)
    ellipsoid(m, (0.0, 0.74, -0.08), 0.50, cell=ST_L, nu=12, nv=6, sx=0.72, sy=0.95, sz=1.35)
    # gogus (onde dik)
    ellipsoid(m, (0.0, 0.92, 0.36), 0.34, cell=ST_L, nu=10, nv=5, sx=0.95, sy=1.25, sz=0.75)
    # on bacaklar: uzun, ileri uzanmis pencler
    for sx in (-1, 1):
        tube(m, [(sx * 0.22, 0.70, 0.42), (sx * 0.23, 0.40, 0.62), (sx * 0.23, 0.29, 0.98), (sx * 0.23, 0.27, 1.12)], [0.17, 0.15, 0.13, 0.12], cell=ST_L, sides=6)
        ellipsoid(m, (sx * 0.23, 0.27, 1.16), 0.12, cell=ST_M, nu=6, nv=4, sx=0.9, sy=0.7, sz=1.4)
    # arka ayak / kalca kivrimi
    for sx in (-1, 1):
        ellipsoid(m, (sx * 0.36, 0.42, -0.30), 0.26, cell=ST_M, nu=8, nv=4, sx=0.7, sy=0.9, sz=1.3)
    # bas + nemes basligi (firavun): trapez prizma + on panel
    ellipsoid(m, (0.0, 1.42, 0.42), 0.25, cell=ST_L, nu=10, nv=6, sy=1.05, sz=0.95)
    # nemes: yanlardan sarkan kanatlar + tepe duzlemi
    for sx in (-1, 1):
        rb = [(sx * 0.22, 1.08, 0.30), (sx * 0.44, 1.08, 0.30), (sx * 0.44, 1.08, 0.62), (sx * 0.22, 1.08, 0.62)]
        rt = [(sx * 0.24, 1.62, 0.30), (sx * 0.36, 1.62, 0.32), (sx * 0.36, 1.62, 0.58), (sx * 0.24, 1.62, 0.58)]
        if sx > 0: rb = rb[::-1]; rt = rt[::-1]
        prism(m, rb, rt, cell=ST_M, cap_top=False, cap_bottom=False, shade=0.95)
    box(m, -0.24, 0.24, 1.60, 1.72, 0.28, 0.62, ST_M)
    # yuz: cene cikintisi, goz cukurlari (koyu), alin bandi (bronz)
    ellipsoid(m, (0.0, 1.36, 0.60), 0.12, cell=ST_M, nu=8, nv=4, sy=0.8, sz=0.8)
    for sx in (-1, 1):
        ellipsoid(m, (sx * 0.09, 1.46, 0.645), 0.045, cell=ST_XD, nu=6, nv=3, sy=0.6, sz=0.4)
    box(m, -0.25, 0.25, 1.55, 1.62, 0.36, 0.66, BRZ)
    # kanatlar: govdenin yanlarina yatay katmanli tuyler (geriye dogru)
    for sx in (-1, 1):
        for k in range(2):
            base = np.array([sx * 0.36, 0.96 - 0.14 * k, 0.10])
            tip = np.array([sx * 0.52, 1.34 - 0.20 * k, -0.78])
            w = np.array([0, 0.10, 0.0]); th = np.array([sx * 0.05, 0, 0])
            cc = _col(ST_M, 0.95, 0.5)
            a, b, c, d = base + w, base - w, tip - w * 0.4, tip + w * 0.4
            m.quad(a, b, c, d, ST_M, cols=[cc] * 4) if sx < 0 else m.quad(a, d, c, b, ST_M, cols=[cc] * 4)
            m.quad(a + th, b + th, c + th, d + th, ST_M, cols=[cc] * 4) if sx > 0 else m.quad(a + th, d + th, c + th, b + th, ST_M, cols=[cc] * 4)
    # kuyruk (arkada kivrik)
    tube(m, [(0.0, 0.50, -0.72), (0.10, 0.34, -0.82), (0.30, 0.28, -0.70), (0.40, 0.30, -0.52)], [0.07, 0.07, 0.06, 0.04], cell=ST_M, sides=5)
    return m


# ---------------------------------------------------------------- 4. GARGOYLE (kornis uzerinde comelmis)
def gargoyle(seed=4):
    m = WMesh('gargoyle'); rng = random.Random(seed)
    # taban konsolu (kornisten tasan)
    box(m, -0.30, 0.30, 0.0, 0.14, -0.42, 0.26, ST_D, jitter=0.03, rng=rng)
    # govde: onunde egik, kambur
    ellipsoid(m, (0.0, 0.46, -0.05), 0.30, cell=ST_M, nu=10, nv=6, sx=0.9, sy=0.95, sz=1.25)
    # gogus/kaburga cikintisi
    ellipsoid(m, (0.0, 0.42, 0.24), 0.20, cell=ST_L, nu=8, nv=4, sx=1.0, sy=1.0, sz=0.8)
    # bas: onde, boynuzlu, acik agiz
    ellipsoid(m, (0.0, 0.66, 0.42), 0.18, cell=ST_L, nu=10, nv=5, sx=1.05, sy=0.9, sz=1.15)
    # burun/uzun cene (agiz acik: iki cene)
    box(m, -0.09, 0.09, 0.60, 0.68, 0.52, 0.74, ST_M, jitter=0.1, rng=rng)
    box(m, -0.08, 0.08, 0.50, 0.56, 0.52, 0.72, ST_M, jitter=0.1, rng=rng)
    # boynuzlar: geriye kivrik
    for sx in (-1, 1):
        tube(m, [(sx * 0.11, 0.78, 0.38), (sx * 0.16, 0.90, 0.28), (sx * 0.18, 0.96, 0.12)], [0.045, 0.035, 0.008], cell=ST_D, sides=5)
        # kulaklar
        tube(m, [(sx * 0.17, 0.68, 0.38), (sx * 0.30, 0.74, 0.30)], [0.04, 0.006], cell=ST_D, sides=4)
        # gozler (oyuk)
        ellipsoid(m, (sx * 0.075, 0.70, 0.565), 0.032, cell=ST_XD, nu=6, nv=3)
    # on pencler: konsola tutunur
    for sx in (-1, 1):
        tube(m, [(sx * 0.20, 0.44, 0.26), (sx * 0.26, 0.26, 0.34), (sx * 0.27, 0.14, 0.40)], [0.08, 0.065, 0.05], cell=ST_M, sides=5)
    # kanatlar: yarasa, acik V, 3 parmakli zar
    for sx in (-1, 1):
        root = np.array([sx * 0.14, 0.62, -0.10])
        tips = [np.array([sx * 0.55, 1.05, -0.30]), np.array([sx * 0.78, 0.86, -0.34]), np.array([sx * 0.82, 0.58, -0.36]), np.array([sx * 0.62, 0.30, -0.30])]
        cc = _col(ST_D if sx > 0 else ST_M, 0.95, 0.5)
        for k in range(len(tips) - 1):
            a, b, c = root, tips[k], tips[k + 1]
            if sx < 0: m.tri(a, b, c, auv(ST_M, .5, .5), auv(ST_M, .2, .8), auv(ST_M, .8, .8), col=(cc, cc, cc))
            else: m.tri(a, c, b, auv(ST_M, .5, .5), auv(ST_M, .8, .8), auv(ST_M, .2, .8), col=(cc, cc, cc))
        tube(m, [root, tips[0]], [0.035, 0.012], cell=ST_D, sides=4)
        tube(m, [root, tips[1]], [0.03, 0.012], cell=ST_D, sides=4)
        tube(m, [root, tips[2]], [0.03, 0.012], cell=ST_D, sides=4)
    # kuyruk: arkada sarkik, ucunda ok
    tube(m, [(0.0, 0.30, -0.42), (0.06, 0.12, -0.52), (0.14, 0.06, -0.62)], [0.05, 0.04, 0.02], cell=ST_M, sides=5)
    return m


# ---------------------------------------------------------------- 5. KONSOL (kornis alti payanda)
def corbel(seed=5):
    m = WMesh('corbel'); rng = random.Random(seed)
    # ust tabla (duvara gomulu; z 0..0.62 disa)
    box(m, -0.24, 0.24, -0.16, 0.0, -0.05, 0.62, ST_L, cell_top=ST_L)
    # kademeli govde: yukarida genis, asagida daralan
    levels = [(0.0, 0.62, -0.16), (-0.16, 0.54, -0.12), (-0.32, 0.44, -0.08), (-0.50, 0.32, -0.02), (-0.66, 0.22, 0.02), (-0.80, 0.14, 0.06)]
    for k in range(len(levels) - 1):
        y0, d0, w0 = levels[k]; y1, d1, w1 = levels[k + 1]
        # y0 ust, y1 alt (y azaliyor)
        rb = [(-w1, y1, -0.16), (w1, y1, -0.16), (w1, y1, d1), (-w1, y1, d1)]
        rt = [(-w0, y0, -0.16), (w0, y0, -0.16), (w0, y0, d0), (-w0, y0, d0)]
        prism(m, rb, rt, cell=ST_M if k % 2 == 0 else ST_L, cap_top=False, cap_bottom=True, shade=0.95 + 0.05 * (k % 2))
    # volut (sarmal) on yuzde: kucuk bronz disk
    _lathe_at(m, [(0.0, 0.0), (0.11, 0.0), (0.11, 0.06), (0.0, 0.06)], trans(0.0, -0.20, 0.50) @ rot_x(math.pi / 2), n=10, cell=BRZ_D)
    # yaprak (akan) kabartmasi alt kismin onunde
    box(m, -0.06, 0.06, -0.62, -0.30, 0.20, 0.30, ST_L, jitter=0.08, rng=rng)
    return m


# ---------------------------------------------------------------- 6. MADALYON (duvar kabartma diski)
def medallion(seed=6, R=0.62):
    m = WMesh('medallion'); rng = random.Random(seed)
    n = 20
    # dis cember (cerceve): on yuz halkasi z=0.10..0.14, arka z=0
    r_out, r_in = R, R * 0.78
    zf, zb = 0.14, 0.0
    for i in range(n):
        a0 = 2 * math.pi * i / n; a1 = 2 * math.pi * (i + 1) / n
        o0 = np.array([math.cos(a0) * r_out, math.sin(a0) * r_out, 0]); o1 = np.array([math.cos(a1) * r_out, math.sin(a1) * r_out, 0])
        i0 = np.array([math.cos(a0) * r_in, math.sin(a0) * r_in, 0]); i1 = np.array([math.cos(a1) * r_in, math.sin(a1) * r_in, 0])
        up = np.array([0, 0, zf - zb])
        cc = _col(ST_L, 1.0, 0.5 + 0.4 * math.sin(a0))
        # cerceve on yuzu
        m.quad(i0 + up, i1 + up, o1 + up, o0 + up, ST_L, cols=[cc] * 4)
        # dis yan
        c2 = _col(ST_M, 0.9, 0.5)
        m.quad(o0 + up, o1 + up, o1, o0, ST_M, cols=[c2] * 4)
        # ic yan (iceri bakan duvar)
        c3 = _col(ST_D, 0.8, 0.3)
        m.quad(i1 + up, i0 + up, i0, i1, ST_D, cols=[c3] * 4)
    # ic disk (girisimli): merkezde sis kabartma
    c0 = np.array([0, 0, 0.05]); cc = _col(ST_M, 1.0, 0.7)
    for i in range(n):
        a0 = 2 * math.pi * i / n; a1 = 2 * math.pi * (i + 1) / n
        i0 = np.array([math.cos(a0) * r_in, math.sin(a0) * r_in, 0.02]); i1 = np.array([math.cos(a1) * r_in, math.sin(a1) * r_in, 0.02])
        m.tri(c0, i0, i1, auv(ST_M, .5, .7), auv(ST_M, .3, .4), auv(ST_M, .6, .4), col=(cc, cc, cc))
    # merkez gulse (8 yaprakli) + yildiz
    _lathe_at(m, [(0.0, 0.20), (0.08, 0.18), (0.15, 0.12), (0.18, 0.04), (0.0, 0.03)], trans(0, 0, 0.02) @ rot_x(math.pi / 2), n=10, cell=ST_L)
    for k in range(8):
        a = 2 * math.pi * k / 8
        c = np.array([math.cos(a) * 0.34, math.sin(a) * 0.34, 0.06])
        ellipsoid(m, c, 0.085, cell=ST_L if k % 2 else ST_M, nu=6, nv=3, sx=1.0, sy=1.0, sz=0.45)
    # dort yonde bronz percin
    for k in range(4):
        a = 2 * math.pi * (k + 0.5) / 4
        _lathe_at(m, [(0.0, 0.0), (0.055, 0.0), (0.055, 0.05), (0.0, 0.07)], trans(math.cos(a) * (R - 0.07), math.sin(a) * (R - 0.07), 0.14) @ rot_x(math.pi / 2), n=8, cell=BRZ)
    return m


# ---------------------------------------------------------------- 7. ZINCIRLI FENER (tavandan sarkan)
def chained_lantern(seed=7, drop=1.4):
    m = WMesh('chained_lantern'); rng = random.Random(seed)
    # zincir: 5 bakla (y 0 -> -drop)
    links = 5; step = drop / links
    for i in range(links):
        cy = -step * (i + 0.5)
        plane = 'xy' if i % 2 == 0 else 'yz'
        _ring(m, (0, cy, 0), step * 0.48, 0.028, cell=IRON, plane=plane, seg=8, sides=4)
    y0 = -drop
    # fener ust kapagi (koni) + halka
    _ring(m, (0, y0 - 0.02, 0), 0.07, 0.025, cell=IRON, plane='xy', seg=8, sides=4)
    lathe(m, [(0.02, 0.0), (0.10, -0.06), (0.30, -0.22), (0.32, -0.26)], 0, 0, y0 - 0.08, n=6, cell=IRON, cap_top=True, cap_bottom=True)
    # govde: 6 kenarli kafes (bronz dikmeler + cam paneller) y: y0-0.26 .. y0-0.74
    yt = y0 - 0.26; yb = y0 - 0.74; R = 0.27
    for k in range(6):
        a = 2 * math.pi * k / 6
        p_top = np.array([math.cos(a) * R, yt, math.sin(a) * R]); p_bot = np.array([math.cos(a) * R * 0.92, yb, math.sin(a) * R * 0.92])
        tube(m, [p_top, p_bot], 0.022, cell=BRZ_D, sides=4)
        a2 = 2 * math.pi * (k + 1) / 6
        q_top = np.array([math.cos(a2) * R, yt, math.sin(a2) * R]); q_bot = np.array([math.cos(a2) * R * 0.92, yb, math.sin(a2) * R * 0.92])
        # cam panel (ates hucresi; hafif iceride)
        cc = _col(FIRE, 1.0, 0.6)
        ci = [0.86, 1.0, 0.86]
        m.quad(p_top * np.array([ci[0], 1, ci[0]]) + np.array([0, -0.02, 0]), q_top * np.array([ci[0], 1, ci[0]]) + np.array([0, -0.02, 0]),
               q_bot * np.array([ci[0], 1, ci[0]]) + np.array([0, 0.02, 0]), p_bot * np.array([ci[0], 1, ci[0]]) + np.array([0, 0.02, 0]), FIRE, cols=[cc] * 4)
    # iceride alev cekirdegi (sicak turuncu, parlak)
    ellipsoid(m, (0, (yt + yb) / 2 - 0.02, 0), 0.11, cell=FIRE_D, nu=8, nv=4, sy=1.6)
    ellipsoid(m, (0, (yt + yb) / 2 + 0.04, 0), 0.06, cell=GOLD, nu=6, nv=3, sy=2.0)
    # alt tabla + damla ucu
    lathe(m, [(0.30, 0.0), (0.32, -0.06), (0.22, -0.14), (0.06, -0.22), (0.0, -0.34)], 0, 0, yb, n=6, cell=IRON, cap_top=True, cap_bottom=False)
    return m


# ---------------------------------------------------------------- 8. SANCAK DIREGI (duvarda, sancak asili)
def banner_pole(seed=8, H=3.9):
    m = WMesh('banner_pole'); rng = random.Random(seed)
    # duvar montaji (iki dirsek)
    for y in (H - 0.35, 0.35):
        box(m, -0.06, 0.06, y - 0.05, y + 0.05, -0.02, 0.16, IRON)
    # direk
    tube(m, [(0, 0.0, 0.12), (0, H, 0.12)], 0.045, cell=WOOD_D, sides=6)
    # tepe mizrak ucu (bronz)
    _lathe_at(m, [(0.0, 0.36), (0.09, 0.12), (0.06, 0.0), (0.045, -0.06)], trans(0, H, 0.12), n=6, cell=BRZ, cap_top=False, cap_bottom=False)
    _ring(m, (0, H - 0.10, 0.12), 0.09, 0.022, cell=BRZ_D, plane='xy', seg=8, sides=4)
    # ust yatay kol (sancak asma cubugu)
    ytop = H - 0.55
    tube(m, [(-0.72, ytop, 0.16), (0.72, ytop, 0.16)], 0.035, cell=WOOD_D, sides=6)
    for sx in (-1, 1):
        ellipsoid(m, (sx * 0.74, ytop, 0.16), 0.06, cell=BRZ, nu=6, nv=4)
    # sancak: 1.1 x 2.3 m, ucgen yirtik alt, dalgali (3x7 izgara), kirmizi + altin serit + siyah amblem
    W, Hc = 1.1, 2.35; nx, ny = 4, 8
    def pt(i, j):
        u = i / nx; v = j / ny
        x = -W / 2 + u * W + 0.05 * math.sin(v * 5.0 + 0.6) * (0.3 + v)
        y = ytop - 0.02 - v * Hc * (1.0 - 0.22 * (1 - abs(u - 0.5) * 2) * v)
        z = 0.19 + 0.07 * math.sin(u * 3.4 + v * 4.0) * (0.3 + 0.7 * v)
        return np.array([x, y, z])
    for j in range(ny):
        for i in range(nx):
            p00, p10, p11, p01 = pt(i, j), pt(i + 1, j), pt(i + 1, j + 1), pt(i, j + 1)
            u_mid = (i + 0.5) / nx; v_mid = (j + 0.5) / ny
            cell = RED
            if v_mid < 0.10: cell = BRZ_D
            elif 0.38 < v_mid < 0.62 and 0.28 < u_mid < 0.72: cell = RED_L if (i + j) % 2 == 0 else GOLD
            elif abs(u_mid - 0.5) < 0.12 and 0.18 < v_mid < 0.82: cell = BRZ_D
            cc = [_col(cell, 0.95, 0.3 + 0.5 * v_mid)] * 4
            m.quad(p00, p01, p11, p10, cell, cols=cc)
    return m


# ---------------------------------------------------------------- 9. MEZAR TASI (sivri kemerli bas tasi, egik)
def tombstone(seed=9):
    m = WMesh('tombstone'); rng = random.Random(seed)
    # taban plakasi
    box(m, -0.48, 0.48, 0.0, 0.14, -0.28, 0.30, ST_D, jitter=0.05, rng=rng)
    # govde: sivri kemerli levha (on/arka yuz + yan), 1.25 m, hafif sola egik
    w = 0.36; th = 0.11; H = 1.25; spring = 0.82
    def arch_pts(n=5):
        pts = [(-w, 0.14), (w, 0.14), (w, spring)]
        for k in range(1, n):   # sag omuzdan tepeye sivri kemer
            t = k / n; pts.append((w * (1 - t), spring + (H - spring) * math.sin(t * math.pi / 2) ** 1.0))
        pts.append((0.0, H))
        for k in range(1, n):
            t = k / n; pts.append((-w * t, H - (H - spring) * (1 - math.cos(t * math.pi / 2))))
        pts.append((-w, spring))
        return pts
    pts = arch_pts(5)
    front = [np.array([p[0], p[1], th]) for p in pts]; back = [np.array([p[0], p[1], -th]) for p in pts]
    cc = _col(ST_L, 0.95, 0.5)
    m.poly(front, ST_L, cols=[cc] * len(front))
    m.poly(back[::-1], ST_M, cols=[_col(ST_M, 0.85, 0.4)] * len(back))
    for i in range(len(pts)):
        j = (i + 1) % len(pts)
        c2 = _col(ST_M, 0.9, 0.5)
        m.quad(front[j], front[i], back[i], back[j], ST_M, cols=[c2] * 4)
    # kabartma: sivri kemer cercevesi (ince dis kaburga) + rün/çentikler + kuru kafa
    cc2 = _col(ST_M, 1.05, 0.6)
    for sx in (-1, 1):
        a = np.array([sx * 0.24, 0.22, th + 0.02]); b = np.array([sx * 0.24, spring, th + 0.02]); c = np.array([0.0, H - 0.12, th + 0.02])
        m.quad(a - np.array([0.03, 0, 0]) * sx, b - np.array([0.03, 0, 0]) * sx, b + np.array([0.03, 0, 0]) * sx, a + np.array([0.03, 0, 0]) * sx, ST_M, cols=[cc2] * 4)
        m.quad(b - np.array([0.03, 0, 0]) * sx, c, c + np.array([0.06 * sx, 0, 0]), b + np.array([0.03, 0, 0]) * sx, ST_M, cols=[cc2] * 4)
    # kuru kafa kabartmasi (disk + iki goz + cene)
    _lathe_at(m, [(0.0, 0.05), (0.10, 0.04), (0.13, 0.0), (0.13, -0.03)], trans(0, 0.62, th + 0.01) @ rot_x(math.pi / 2), n=10, cell=BONE_L)
    for sx in (-1, 1):
        ellipsoid(m, (sx * 0.05, 0.63, th + 0.05), 0.032, cell=ST_XD, nu=6, nv=3)
    box(m, -0.055, 0.055, 0.50, 0.58, th, th + 0.06, BONE_L)
    # catlak (koyu ince cizgi: hafif cokuk serit)
    tube(m, [(0.12, 1.05, th + 0.005), (0.05, 0.92, th + 0.005), (0.10, 0.82, th + 0.005), (0.02, 0.74, th + 0.005)], 0.012, cell=ST_XD, sides=4, cap=False)
    # egim: biraz yana yatmis
    m.transform(trans(0, 0, 0) @ rot_z(0.05))
    return m


# ---------------------------------------------------------------- 10. LAHIT (kapakli, uzerinde yatan heykel kütlesi)
def sarcophagus(seed=10):
    m = WMesh('sarcophagus'); rng = random.Random(seed)
    # taban kademesi
    box(m, -1.25, 1.25, 0.0, 0.14, -0.52, 0.52, ST_D, jitter=0.02, rng=rng)
    # sanduka govdesi (kenarlar hafif disa egik: alt dar ust genis)
    rb = [(-1.12, 0.14, -0.44), (1.12, 0.14, -0.44), (1.12, 0.14, 0.44), (-1.12, 0.14, 0.44)]
    rt = [(-1.16, 0.86, -0.50), (1.16, 0.86, -0.50), (1.16, 0.86, 0.50), (-1.16, 0.86, 0.50)]
    prism(m, rb, rt, cell=ST_M, cap_top=True, cap_bottom=False, shade=1.0, shade_top=0.85)
    # yan panel kabartmalari: 5 dikey sutun + ortada madalyon
    for sx in (-1, 1):
        for k in range(5):
            x = -0.92 + k * 0.46
            c = _col(ST_L, 0.95, 0.5)
            pts = [np.array([x - 0.06, 0.26, sx * 0.47]), np.array([x + 0.06, 0.26, sx * 0.47]), np.array([x + 0.06, 0.76, sx * 0.50]), np.array([x - 0.06, 0.76, sx * 0.50])]
            if sx > 0: m.quad(pts[0], pts[1], pts[2], pts[3], ST_L, cols=[c] * 4)
            else: m.quad(pts[1], pts[0], pts[3], pts[2], ST_L, cols=[c] * 4)
    # kapak: iki kademeli, ustunde yatan figur (bas + govde + ayaklar kaba kütle)
    box(m, -1.24, 1.24, 0.86, 1.00, -0.56, 0.56, ST_L, cell_top=ST_L, jitter=0.015, rng=rng)
    box(m, -1.10, 1.10, 1.00, 1.08, -0.42, 0.42, ST_M)
    # yatan figur: bas (bati tarafi -x), omuz, govde, bacaklar
    ellipsoid(m, (-0.86, 1.20, 0.0), 0.17, cell=ST_L, nu=8, nv=5, sx=1.1, sy=0.8, sz=0.9)
    ellipsoid(m, (-0.55, 1.22, 0.0), 0.24, cell=ST_L, nu=8, nv=4, sx=1.0, sy=0.55, sz=1.35)
    ellipsoid(m, (-0.05, 1.20, 0.0), 0.26, cell=ST_M, nu=8, nv=4, sx=1.9, sy=0.42, sz=1.15)
    ellipsoid(m, (0.62, 1.17, 0.0), 0.24, cell=ST_M, nu=8, nv=4, sx=2.1, sy=0.36, sz=0.95)
    # eller (goguste birlesik) + kilic kabartmasi govde boyunca
    ellipsoid(m, (-0.30, 1.34, 0.05), 0.10, cell=ST_L, nu=6, nv=4, sy=0.6, sz=1.4)
    tube(m, [(-0.42, 1.36, 0.10), (0.95, 1.30, 0.06)], 0.035, cell=BRZ_D, sides=4)
    # ayak ucunda kalkan kabartmasi
    ellipsoid(m, (1.02, 1.16, 0.0), 0.20, cell=BRZ_D, nu=8, nv=4, sx=0.4, sy=1.0, sz=0.8)
    return m


# ---------------------------------------------------------------- 11. KIRIK SUTUN BASLIGI (devrik, kirik)
def broken_capital(seed=11):
    m = WMesh('broken_capital'); rng = random.Random(seed)
    # yerde yan yatmış kırık baslik: abakus yarisi + ekinezyon + govde kirigi
    box(m, -0.70, 0.70, 0.0, 0.42, -0.70, 0.70, ST_L, jitter=0.07, rng=rng)   # abakus (devrik)
    # kirik ekinezyon (yamuk prizma)
    rb = [(-0.62, 0.42, -0.62), (0.62, 0.42, -0.62), (0.55, 0.42, 0.30), (-0.20, 0.42, 0.55)]
    rt = [(-0.48, 0.86, -0.48), (0.48, 0.86, -0.48), (0.40, 0.70, 0.22), (-0.16, 0.80, 0.40)]
    prism(m, rb, rt, cell=ST_M, cap_top=True, cap_bottom=False, shade=0.95)
    # govde kirigi: yamuk sutun parcasi yana devrik (egik)
    prof = [(0.40, 0.0), (0.38, 0.5), (0.36, 1.0)]
    sub = WMesh('s'); lathe(sub, prof, 0, 0, 0, n=10, cell=ST_M, cap_top=False, cap_bottom=True, shade_fn=_shade(ST_M))
    sub.transform(trans(0.05, 0.80, -0.05) @ rot_z(0.35) @ rot_x(0.25))
    _merge(m, sub)
    # yaprak / volut kabartmasi (kirik, 2 yaprak kalmis)
    for k in (-1, 1):
        box(m, k * 0.28 - 0.10, k * 0.28 + 0.10, 0.42, 0.74, 0.55, 0.66, ST_L, jitter=0.12, rng=rng)
    # moloz parcalari
    for i in range(4):
        cx = rng.uniform(-0.9, 0.9); cz = rng.uniform(0.6, 1.0)
        s = rng.uniform(0.12, 0.22)
        box(m, cx - s, cx + s, 0.0, s * 1.2, cz - s, cz + s, ST_D, jitter=0.15, rng=rng)
    m.transform(rot_z(0.0))
    return m


# ---------------------------------------------------------------- 12. DIKENLI SARMASIK DUVARI (3.2 x 3.6 m, duvar onu)
def thorn_ivy_wall(seed=12, width=3.2, height=3.6):
    m = WMesh('thorn_ivy_wall'); rng = random.Random(seed)
    stems = 7
    for s in range(stems):
        x0 = -width / 2 + width * (s + 0.5) / stems + rng.uniform(-0.1, 0.1)
        y0 = rng.uniform(0.0, 0.25)
        path = [np.array([x0, y0, 0.06 + rng.uniform(0, 0.05)])]
        ang = math.pi / 2 + rng.uniform(-0.3, 0.3)
        L = height * rng.uniform(0.75, 1.0); steps = 7
        for k in range(steps):
            ang += rng.uniform(-0.5, 0.5)
            ang = max(0.5, min(math.pi - 0.5, ang))
            nx = path[-1][0] + math.cos(ang) * L / steps; ny = path[-1][1] + math.sin(ang) * L / steps
            nx = max(-width / 2, min(width / 2, nx))
            path.append(np.array([nx, ny, 0.06 + 0.05 * math.sin(k * 1.3 + s) + rng.uniform(0, 0.03)]))
        rad = [0.055 - 0.006 * k for k in range(steps + 1)]
        tube(m, path, rad, cell=WOOD_D if s % 3 else MOSS_D, sides=5, cap=False)
        # dikenler + yapraklar her bogumda
        for k in range(1, steps + 1):
            p = path[k]; p_prev = path[k - 1]; d = p - p_prev; d = d / max(1e-9, np.linalg.norm(d))
            side = np.array([-d[1], d[0], 0.0])
            # diken: yan/donuk ucgen
            for sgn in (-1, 1):
                if rng.random() < 0.7:
                    tip = p + side * sgn * rng.uniform(0.09, 0.16) + d * rng.uniform(-0.03, 0.05) + np.array([0, 0, 0.05])
                    b0 = p + d * 0.035; b1 = p - d * 0.035
                    cc = _col(WOOD_D, 1.0, 0.4)
                    m.tri(b0, b1, tip, auv(WOOD_D, .3, .3), auv(WOOD_D, .6, .3), auv(WOOD_D, .5, .9), col=(cc, cc, cc))
                    m.tri(b1, b0, tip, auv(WOOD_D, .3, .3), auv(WOOD_D, .6, .3), auv(WOOD_D, .5, .9), col=(cc, cc, cc))
            # yaprak: 2-3 yaprak (ucgen cifti, iki yuzlu)
            for _ in range(rng.randint(2, 3)):
                a = rng.uniform(0, 2 * math.pi)
                base = p + np.array([rng.uniform(-0.04, 0.04), rng.uniform(-0.04, 0.04), rng.uniform(0.0, 0.05)])
                sz = rng.uniform(0.14, 0.22)
                dv = np.array([math.cos(a), math.sin(a), 0.0]); lat = np.array([-math.sin(a), math.cos(a), 0.25])
                tip = base + dv * sz + np.array([0, 0, rng.uniform(0.02, 0.08)])
                l = base + dv * sz * 0.45 + lat * sz * 0.36; r = base + dv * sz * 0.45 - lat * sz * 0.36
                cc = _col(MOSS if rng.random() < 0.6 else MOSS_D, rng.uniform(0.8, 1.05), 0.5)
                m.tri(base, l, tip, auv(MOSS, .3, .3), auv(MOSS, .2, .8), auv(MOSS, .8, .8), col=(cc, cc, cc))
                m.tri(base, tip, r, auv(MOSS, .3, .3), auv(MOSS, .8, .8), auv(MOSS, .8, .2), col=(cc, cc, cc))
                cc2 = _col(MOSS_D, 0.9, 0.4)
                m.tri(base, tip, l, auv(MOSS_D, .3, .3), auv(MOSS_D, .8, .8), auv(MOSS_D, .2, .8), col=(cc2, cc2, cc2))
                m.tri(base, r, tip, auv(MOSS_D, .3, .3), auv(MOSS_D, .8, .2), auv(MOSS_D, .8, .8), col=(cc2, cc2, cc2))
    return m


# ---------------------------------------------------------------- 13. NIS HEYKELI: TAHTINDA KRAL (oturan)
def statue_king(seed=13):
    m = WMesh('statue_king'); rng = random.Random(seed)
    # taht: oturak + yuksek arkalik (sivri) + kolcaklar
    box(m, -0.58, 0.58, 0.0, 0.24, -0.45, 0.48, ST_D, jitter=0.03, rng=rng)
    box(m, -0.52, 0.52, 0.24, 0.72, -0.42, 0.30, ST_M)                   # oturak blogu
    rb = [(-0.52, 0.72, -0.42), (0.52, 0.72, -0.42), (0.52, 0.72, -0.30), (-0.52, 0.72, -0.30)]
    rt = [(-0.46, 2.45, -0.42), (0.46, 2.45, -0.42), (0.0, 2.85, -0.42), (0.0, 2.85, -0.42)]
    prism(m, rb, rt, cell=ST_M, cap_top=False, cap_bottom=False, shade=0.9)
    # arkalik on yuzu (sivri kemer formu)
    for sx in (-1, 1):
        box(m, sx * 0.50 - 0.07, sx * 0.50 + 0.07, 0.72, 1.30, -0.44, 0.10, ST_L, jitter=0.04, rng=rng)  # kolcak destek
        ellipsoid(m, (sx * 0.50, 1.34, 0.0), 0.10, cell=BRZ_D, nu=8, nv=4)                                    # kolcak topuzu
    # kral: bacaklar (dizler onde), govde, pelerin, kollar kolcakta
    for sx in (-1, 1):
        tube(m, [(sx * 0.20, 0.78, 0.10), (sx * 0.22, 0.80, 0.42), (sx * 0.20, 0.34, 0.46), (sx * 0.20, 0.26, 0.56)], [0.15, 0.15, 0.12, 0.11], cell=ST_L, sides=6)
        tube(m, [(sx * 0.46, 1.30, 0.0), (sx * 0.48, 1.06, 0.18), (sx * 0.30, 1.00, 0.34)], [0.10, 0.09, 0.08], cell=ST_L, sides=6)
    lathe(m, [(0.36, 0.78), (0.34, 1.10), (0.30, 1.30), (0.38, 1.52), (0.40, 1.66), (0.26, 1.76), (0.14, 1.80)], 0.0, 0.02, 0.0, n=10, cell=ST_L, sx=1.0, sz=0.72, shade_fn=_shade(ST_L))
    # pelerin: omuzdan iki yana tasan kütle + kucakta
    ellipsoid(m, (0.0, 1.62, -0.06), 0.52, cell=ST_M, nu=10, nv=4, sx=1.05, sy=0.34, sz=0.62)
    ellipsoid(m, (0.0, 1.0, 0.24), 0.30, cell=ST_M, nu=8, nv=4, sx=1.15, sy=1.2, sz=0.55)
    # bas + tac (5 sivri uc, bronz)
    ellipsoid(m, (0.0, 2.00, 0.06), 0.21, cell=ST_L, nu=10, nv=6, sy=1.12)
    lathe(m, [(0.24, 0.0), (0.25, 0.10), (0.22, 0.12)], 0.0, 0.0, 2.16, n=10, cell=BRZ, cap_top=True, cap_bottom=True)
    for k in range(5):
        a = math.pi * (k / 4 - 0.5) * 1.2 + math.pi / 2
        x = math.cos(a) * 0.22; z = math.sin(a) * 0.22
        tube(m, [(x, 2.27, z), (x * 1.05, 2.48, z * 1.05)], [0.05, 0.008], cell=BRZ, sides=4)
    # asa (sag elde, yerde): uzun, ucunda kure
    tube(m, [(0.30, 0.26, 0.56), (0.34, 1.2, 0.50), (0.36, 2.0, 0.46)], 0.035, cell=WOOD_D, sides=5)
    ellipsoid(m, (0.36, 2.08, 0.46), 0.08, cell=GOLD, nu=8, nv=4)
    # sakal (goguste kama)
    ellipsoid(m, (0.0, 1.86, 0.22), 0.14, cell=ST_M, nu=8, nv=4, sy=1.6, sz=0.6)
    return m


# ---------------------------------------------------------------- 14. NIS HEYKELI: SOVALYE (kalkan + kilic)
def statue_knight(seed=14):
    m = WMesh('statue_knight'); rng = random.Random(seed)
    box(m, -0.52, 0.52, 0.0, 0.20, -0.38, 0.40, ST_D, jitter=0.04, rng=rng)
    # zirehli bacaklar
    for sx in (-1, 1):
        tube(m, [(sx * 0.17, 0.20, 0.0), (sx * 0.17, 0.70, 0.03), (sx * 0.16, 0.95, 0.0)], [0.12, 0.13, 0.12], cell=ST_M, sides=6)
        ellipsoid(m, (sx * 0.17, 0.28, 0.12), 0.12, cell=ST_M, nu=6, nv=4, sy=0.6, sz=1.5)  # dizlik
    # etek (zireh etegi) + govde (zirh)
    lathe(m, [(0.36, 0.86), (0.34, 1.05), (0.30, 1.25), (0.34, 1.42)], 0.0, 0.0, 0.0, n=10, cell=ST_M, sx=1.0, sz=0.66, shade_fn=_shade(ST_M))
    ellipsoid(m, (0.0, 1.50, 0.0), 0.40, cell=ST_L, nu=10, nv=6, sx=1.0, sy=0.85, sz=0.62)
    # omuz zirlari (buyuk, yuvarlak)
    for sx in (-1, 1):
        ellipsoid(m, (sx * 0.42, 1.66, 0.0), 0.20, cell=ST_L, nu=8, nv=5, sx=1.0, sy=0.75, sz=1.0)
    # kask: miğfer + burun siperligi + tepelik
    ellipsoid(m, (0.0, 1.98, 0.0), 0.20, cell=ST_L, nu=10, nv=6, sy=1.2)
    box(m, -0.035, 0.035, 1.86, 2.06, 0.17, 0.23, ST_M)
    tube(m, [(0.0, 2.16, -0.02), (0.0, 2.26, -0.10), (0.0, 2.28, -0.22)], [0.04, 0.03, 0.012], cell=BRZ_D, sides=5)
    # sol kol: kalkan tutar (gogus onunde), sag kol: kilic kabzasi (ucu yerde)
    tube(m, [(-0.44, 1.62, 0.0), (-0.50, 1.32, 0.16), (-0.30, 1.22, 0.38)], [0.11, 0.10, 0.09], cell=ST_L, sides=6)
    tube(m, [(0.44, 1.62, 0.0), (0.52, 1.30, 0.14), (0.40, 1.06, 0.34)], [0.11, 0.10, 0.09], cell=ST_L, sides=6)
    # kalkan (sivri alt, gogus hizasi): disbukey prizma
    kc = np.array([-0.26, 1.08, 0.50]); kw, kh = 0.34, 0.62
    shield = [(-kw, kh * 0.6), (0.0, kh * 0.95), (kw, kh * 0.6), (kw * 0.85, -kh * 0.2), (0.0, -kh * 0.95), (-kw * 0.85, -kh * 0.2)]
    front = [kc + np.array([p[0], p[1], 0.06]) for p in shield]; back = [kc + np.array([p[0], p[1], -0.04]) for p in shield]
    cc = _col(ST_M, 1.0, 0.55); cc2 = _col(BRZ_D, 1.0, 0.5)
    m.poly(front, ST_M, cols=[cc] * len(front))
    for i in range(len(shield)):
        j = (i + 1) % len(shield)
        m.quad(back[j], back[i], front[i], front[j], ST_M, cols=[cc2] * 4)
    # kalkan kabartmasi: bronz kaburga + gulse
    ellipsoid(m, kc + np.array([0, 0.06, 0.10]), 0.11, cell=BRZ, nu=8, nv=4, sz=0.45)
    # kilic: kabza + siperlik + genis cift kenarli bicak yere iner
    tube(m, [(0.40, 1.08, 0.36), (0.36, 1.22, 0.40)], 0.035, cell=WOOD_D, sides=5)
    box(m, 0.26, 0.54, 1.20, 1.26, 0.36, 0.42, BRZ)
    tube(m, [(0.39, 1.06, 0.38), (0.36, 0.60, 0.44), (0.34, 0.24, 0.46)], [0.05, 0.065, 0.004], cell=IRON_L, sides=4)
    return m


# ---------------------------------------------------------------- 15. KURUKAFA YIGINI (nis/köşe dolgusu)
def skull_pile(seed=15):
    m = WMesh('skull_pile'); rng = random.Random(seed)
    def skull(cx, cy, cz, s=1.0, rot=0.0, cell=BONE):
        M = trans(cx, cy, cz) @ rot_y(rot) @ rot_x(rng.uniform(-0.3, 0.3))
        sub = WMesh('sk')
        ellipsoid(sub, (0, 0.07 * s, 0), 0.11 * s, cell=cell, nu=8, nv=5, sx=1.0, sy=1.05, sz=1.15)
        box(sub, -0.07 * s, 0.07 * s, -0.11 * s, 0.0, 0.05 * s, 0.15 * s, cell, jitter=0.06, rng=rng)   # cene
        for sx in (-1, 1):
            ellipsoid(sub, (sx * 0.045 * s, 0.075 * s, 0.105 * s), 0.032 * s, cell=ST_XD, nu=6, nv=3)
        _merge(m, _xf(sub, M))
    # alt sira (5 kafatasi) + ust sira (3) + ustte 1
    for i in range(5):
        skull(-0.44 + i * 0.22 + rng.uniform(-0.03, 0.03), 0.10, 0.05 + rng.uniform(-0.06, 0.08), 1.0 + rng.uniform(-0.08, 0.1), rng.uniform(-0.5, 0.5), cell=BONE if i % 2 else BONE_L)
    for i in range(4):
        skull(-0.33 + i * 0.22 + rng.uniform(-0.03, 0.03), 0.30, 0.02 + rng.uniform(-0.06, 0.06), 1.0 + rng.uniform(-0.08, 0.1), rng.uniform(-0.6, 0.6), cell=BONE_L if i % 2 else BONE)
    for i in range(2):
        skull(-0.12 + i * 0.24, 0.50, 0.0 + rng.uniform(-0.04, 0.04), 0.98, rng.uniform(-0.5, 0.5), cell=BONE)
    skull(0.0, 0.68, 0.0, 0.95, 0.2, cell=BONE_L)
    # kemikler (uzun)
    for i in range(5):
        x = rng.uniform(-0.5, 0.5); y = 0.04 + 0.03 * i
        tube(m, [(x - 0.16, y, 0.20), (x + 0.16, y + rng.uniform(-0.04, 0.04), 0.24)], [0.028, 0.028], cell=BONE_L, sides=5)
    return m


# ---------------------------------------------------------------- 16. BUHURDAN / KASE (sunak uzeri)
def censer(seed=16):
    m = WMesh('censer'); rng = random.Random(seed)
    # taban + govde (kase) + kapak (kubbe, delikli his) + zincir halkasi
    lathe(m, [(0.26, 0.0), (0.24, 0.05), (0.12, 0.10), (0.10, 0.20), (0.24, 0.30), (0.30, 0.42), (0.26, 0.50), (0.24, 0.52)], 0, 0, 0, n=10, cell=BRZ, shade_fn=_shade(BRZ))
    lathe(m, [(0.26, 0.52), (0.22, 0.62), (0.10, 0.72), (0.0, 0.78)], 0, 0, 0, n=10, cell=BRZ_D, cap_top=False, shade_fn=_shade(BRZ_D))
    # kapak ustu halka + 3 zincir
    _ring(m, (0, 0.86, 0), 0.06, 0.018, cell=BRZ, plane='xy', seg=8, sides=4)
    for k in range(3):
        a = 2 * math.pi * k / 3
        tube(m, [(math.cos(a) * 0.25, 0.50, math.sin(a) * 0.25), (math.cos(a) * 0.10, 0.74, math.sin(a) * 0.10), (0, 0.84, 0)], 0.012, cell=IRON, sides=4)
    # icerde kor (turuncu)
    ellipsoid(m, (0, 0.54, 0), 0.12, cell=FIRE, nu=6, nv=3, sy=0.4)
    # ayaklar
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.5
        tube(m, [(math.cos(a) * 0.20, 0.10, math.sin(a) * 0.20), (math.cos(a) * 0.28, 0.0, math.sin(a) * 0.28)], 0.035, cell=BRZ_D, sides=4)
    return m


# ---------------------------------------------------------------- yardimcilar
def _merge(dst, src):
    dst.p += src.p; dst.uv += src.uv; dst.n += src.n; dst.c += src.c


def _lathe_at(m, profile, M, cx=0.0, cz=0.0, y0=0.0, **kw):
    sub = WMesh('l'); lathe(sub, profile, cx, cz, y0, **kw); _merge(m, _xf(sub, M))


def _xf(src, M):
    out = WMesh(src.name)
    R = M[:3, :3]; t = M[:3, 3]
    for ti in range(len(src.p)):
        out.p.append(tuple(R @ p + t for p in src.p[ti]))
        out.uv.append(src.uv[ti])
        out.n.append(tuple(R @ n for n in src.n[ti]))
        out.c.append(src.c[ti])
    return out


PIECES = [
    ('statue_saint', lambda: statue_saint()),
    ('statue_angel', lambda: statue_angel()),
    ('statue_sphinx', lambda: statue_sphinx()),
    ('statue_king', lambda: statue_king()),
    ('statue_knight', lambda: statue_knight()),
    ('gargoyle', lambda: gargoyle()),
    ('corbel', lambda: corbel()),
    ('medallion', lambda: medallion()),
    ('chained_lantern', lambda: chained_lantern()),
    ('banner_pole', lambda: banner_pole()),
    ('tombstone', lambda: tombstone()),
    ('sarcophagus', lambda: sarcophagus()),
    ('broken_capital', lambda: broken_capital()),
    ('thorn_ivy_wall', lambda: thorn_ivy_wall()),
    ('skull_pile', lambda: skull_pile()),
    ('censer', lambda: censer()),
]

if __name__ == '__main__':
    import sys, os
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), 'out')
    os.makedirs(out, exist_ok=True)
    only = sys.argv[2].split(',') if len(sys.argv) > 2 else None
    for name, fn in PIECES:
        if only and name not in only: continue
        m = fn(); mn, mx = m.bounds()
        v, t, f = m.save(os.path.join(out, name + '.obj'), mtl='wall_bay.mtl', usemtl='wall', vc=True)
        print('%-18s %5d ucgen  x[%.2f,%.2f] y[%.2f,%.2f] z[%.2f,%.2f]  %d KB' % (name, m.count(), mn[0], mx[0], mn[1], mx[1], mn[2], mx[2], os.path.getsize(os.path.join(out, name + '.obj')) // 1024))
