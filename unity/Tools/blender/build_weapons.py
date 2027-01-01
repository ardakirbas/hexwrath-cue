#!/usr/bin/env python3
"""Dalga 3 (B-01) — Elde tutulan 6 silahın viewmodel mesh'leri.

Eksenler (Blender): X = genişlik, Y = kalınlık, Z = uzunluk (kabza ortası = orijin, ağız +Z).
pala_d32.py ile aynı dönüşüm: verts (x, z, -y) → Unity yerel X genişlik, Y uzunluk, Z kalınlık.
Unity alt mesh sırası (pala_d32'de renk kodlu testle doğrulandı) = ilk kullanılan malzeme sırası:
  0 deri (Leather), 1 pirinç (Brass), 2 çelik (Steel), 3 ağız (Edge)
Bu yüzden yüzler bu sırayla üretilir; Blender yuva sırası pala ile aynı tutulur
[PalaSteel, PalaEdge, PalaBrass, PalaLeather] ve aynı adlar kullanılır (içe aktarıcı sırası değişmesin).

Çıktı: unity/Assets/Resources/Hands/Weapons/wpn_<key>.fbx (+ flail için wpn_flail_head.fbx)
Kullanım: blender -b --python unity/Tools/blender/build_weapons.py
"""
import math
import os
import bpy
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
RES = os.path.join(ROOT, 'Assets', 'Resources', 'Hands', 'Weapons')
MAT_NAMES = ['PalaSteel', 'PalaEdge', 'PalaBrass', 'PalaLeather']
SLOT = {'steel': 0, 'edge': 1, 'brass': 2, 'leather': 3}
ORDER = ['leather', 'brass', 'steel', 'edge']


# ── küçük yardımcılar ────────────────────────────────────────────────────────
def clamp01(x):
    return 0.0 if x < 0.0 else (1.0 if x > 1.0 else x)


def smooth(a, b, x):
    t = clamp01((x - a) / (b - a)) if b != a else (0.0 if x < a else 1.0)
    return t * t * (3.0 - 2.0 * t)


def lerp(a, b, t):
    return a + (b - a) * t


class Part:
    def __init__(self, mat):
        self.mat = mat
        self.v = []
        self.f = []
        self.uv = []
        self.sm = []

    def vert(self, p):
        self.v.append(Vector(p))
        return len(self.v) - 1

    def face(self, idx, uv, smooth_shade=True):
        self.f.append(tuple(idx))
        self.uv.append([tuple(u) for u in uv])
        self.sm.append(smooth_shade)


def ring_circle(cx, cy, z, rx, ry, n, phase=0.0, exp=2.0):
    """XY düzleminde elips/süperelips halkası (z sabit)."""
    out = []
    for j in range(n):
        a = 2.0 * math.pi * j / n + phase
        c, s = math.cos(a), math.sin(a)
        if exp == 2.0:
            x, y = c * rx, s * ry
        else:
            x = math.copysign(abs(c) ** (2.0 / exp), c) * rx
            y = math.copysign(abs(s) ** (2.0 / exp), s) * ry
        out.append(Vector((cx + x, cy + y, z)))
    return out


def loft(part, rings, closed=True, cap0=True, cap1=True, smooth_shade=True, vscale=4.0, uscale=1.0):
    n = len(rings[0])
    idx = [[part.vert(p) for p in ring] for ring in rings]
    vv = [0.0]
    for i in range(1, len(rings)):
        d = sum((rings[i][j] - rings[i - 1][j]).length for j in range(n)) / n
        vv.append(vv[-1] + d)
    for i in range(len(rings) - 1):
        for j in range(n if closed else n - 1):
            j2 = (j + 1) % n
            a, b, c, d = idx[i][j], idx[i][j2], idx[i + 1][j2], idx[i + 1][j]
            u0, u1 = j / n * uscale, (j + 1) / n * uscale
            part.face([a, b, c, d], [(u0, vv[i] * vscale), (u1, vv[i] * vscale),
                                     (u1, vv[i + 1] * vscale), (u0, vv[i + 1] * vscale)], smooth_shade)
    if closed and cap0:
        c = sum(rings[0], Vector()) / n
        ci = part.vert(c)
        for j in range(n):
            j2 = (j + 1) % n
            part.face([idx[0][j2], idx[0][j], ci], [(0.5, 0.5)] * 3, False)
    if closed and cap1:
        c = sum(rings[-1], Vector()) / n
        ci = part.vert(c)
        for j in range(n):
            j2 = (j + 1) % n
            part.face([idx[-1][j], idx[-1][j2], ci], [(0.5, 0.5)] * 3, False)
    return idx


def revolve(part, profile, segs, smooth_shade=True, vscale=4.0):
    """profile: [(r, z), ...] → Z ekseni etrafında dönel yüzey."""
    rings = []
    for r, z in profile:
        rings.append([Vector((r * math.cos(2 * math.pi * j / segs), r * math.sin(2 * math.pi * j / segs), z)) for j in range(segs)])
    return loft(part, rings, closed=True, cap0=True, cap1=True, smooth_shade=smooth_shade, vscale=vscale)


def sphere(part, center, radii, rings=6, segs=10, smooth_shade=True):
    cx, cy, cz = center
    rx, ry, rz = radii
    rr = []
    for i in range(1, rings):
        th = math.pi * i / rings
        rr.append([Vector((cx + rx * math.sin(th) * math.cos(2 * math.pi * j / segs),
                           cy + ry * math.sin(th) * math.sin(2 * math.pi * j / segs),
                           cz + rz * math.cos(th))) for j in range(segs)])
    idx = [[part.vert(p) for p in ring] for ring in rr]
    for i in range(len(rr) - 1):
        for j in range(segs):
            j2 = (j + 1) % segs
            a, b, c, d = idx[i][j], idx[i][j2], idx[i + 1][j2], idx[i + 1][j]
            part.face([a, b, c, d], [(j / segs, i / rings), ((j + 1) / segs, i / rings),
                                     ((j + 1) / segs, (i + 1) / rings), (j / segs, (i + 1) / rings)], smooth_shade)
    top = part.vert((cx, cy, cz + rz))
    bot = part.vert((cx, cy, cz - rz))
    for j in range(segs):
        j2 = (j + 1) % segs
        part.face([idx[0][j2], idx[0][j], top], [(0, 0)] * 3, smooth_shade)
        part.face([idx[-1][j], idx[-1][j2], bot], [(0, 0)] * 3, smooth_shade)


def torus(part, center, Rx, Rz, r, segs=10, minor=6, plane='XZ', smooth_shade=True):
    """Oval halka (zincir baklası). plane 'XZ' → halka XZ düzleminde, 'YZ' → YZ düzleminde."""
    cx, cy, cz = center
    rings = []
    for i in range(segs):
        a = 2 * math.pi * i / segs
        ring = []
        for j in range(minor):
            b = 2 * math.pi * j / minor
            # ana çember yönü (dışa) ve halka kesiti
            rr = r * math.cos(b)
            u, v = Rx * math.cos(a), Rz * math.sin(a)
            # dışa normal (elips için yaklaşık)
            nu, nv = math.cos(a) * Rz, math.sin(a) * Rx
            nl = math.hypot(nu, nv)
            nu, nv = nu / nl, nv / nl
            pu, pv = u + nu * rr, v + nv * rr
            off = r * math.sin(b)
            if plane == 'XZ':
                ring.append(Vector((cx + pu, cy + off, cz + pv)))
            else:
                ring.append(Vector((cx + off, cy + pu, cz + pv)))
        rings.append(ring)
    # kapalı torus: son halka ilk halkaya döner
    idx = [[part.vert(p) for p in ring] for ring in rings]
    for i in range(segs):
        i2 = (i + 1) % segs
        for j in range(minor):
            j2 = (j + 1) % minor
            a, b, c, d = idx[i][j], idx[i][j2], idx[i2][j2], idx[i2][j]
            part.face([a, b, c, d], [(i / segs, j / minor), (i / segs, (j + 1) / minor),
                                     ((i + 1) / segs, (j + 1) / minor), ((i + 1) / segs, j / minor)], smooth_shade)


def add_grip(part, z0, z1, rx, ry, rings=30, segs=14, pitch=0.0135, amp=0.075, bulge=0.07, vscale=7.0):
    rr = []
    for i in range(rings + 1):
        t = i / rings
        z = lerp(z0, z1, t)
        wrap = 1.0 + amp * math.sin(2 * math.pi * (z - z0) / pitch + 0.9 * math.sin(i * 0.4))
        b = 1.0 + bulge * math.sin(math.pi * t)
        rr.append(ring_circle(0, 0, z, rx * wrap * b, ry * wrap * b, segs))
    loft(part, rr, vscale=vscale)


def add_pommel(part, z0, z1, r, segs=14):
    """Pirinç kabza başlığı: hafif topuz, altta yuvarlak."""
    prof = [(r * 0.55, z0), (r * 0.88, z0 + (z1 - z0) * 0.18), (r, z0 + (z1 - z0) * 0.45),
            (r * 0.98, z0 + (z1 - z0) * 0.78), (r * 0.86, z1)]
    revolve(part, prof, segs, vscale=8.0)


def add_band(part, z0, z1, r, segs=14, bevel=0.0022):
    prof = [(r * 0.93, z0), (r, z0 + bevel), (r, z1 - bevel), (r * 0.93, z1)]
    revolve(part, prof, segs, vscale=8.0)


def add_blade_loft(part_body, part_edge, stations, edge_faces, vscale=3.0):
    """stations: [{'c':Vector merkez, 'n':Vector genişlik yönü, 'b':Vector kalınlık yönü, 'prof':[(pn,pb)...]}]
    Profil noktaları n (genişlik) ve b (kalınlık) koordinatlarında; her istasyon aynı nokta sayısında.
    edge_faces: ağız malzemesine giden profil kenar indeksleri (j)."""
    rings = []
    for st in stations:
        c, n, b = st['c'], st['n'], st['b']
        rings.append([c + n * pn + b * pb for (pn, pb) in st['prof']])
    n = len(rings[0])
    idx = [[part_body.vert(p) for p in ring] for ring in rings]
    # v koordinatı: istasyonlar arası ortalama uzaklık
    vv = [0.0]
    for i in range(1, len(rings)):
        vv.append(vv[-1] + sum((rings[i][j] - rings[i - 1][j]).length for j in range(n)) / n)
    for i in range(len(rings) - 1):
        for j in range(n):
            j2 = (j + 1) % n
            tgt = part_edge if j in edge_faces else part_body
            if tgt is part_body:
                a, bb, c, d = idx[i][j], idx[i][j2], idx[i + 1][j2], idx[i + 1][j]
            else:
                # ağız şeridi ayrı part'a: kendi köşelerini ekle
                a = tgt.vert(rings[i][j]); bb = tgt.vert(rings[i][j2])
                c = tgt.vert(rings[i + 1][j2]); d = tgt.vert(rings[i + 1][j])
            u0, u1 = j / n, (j + 1) / n
            tgt.face([a, bb, c, d], [(u0, vv[i] * vscale), (u1, vv[i] * vscale),
                                     (u1, vv[i + 1] * vscale), (u0, vv[i + 1] * vscale)], True)
    # uç kapakları (gövde)
    for end, ring in ((0, rings[0]), (len(rings) - 1, rings[-1])):
        c = sum(ring, Vector()) / n
        ci = part_body.vert(c)
        base = [part_body.vert(p) for p in ring]
        for j in range(n):
            j2 = (j + 1) % n
            part_body.face([base[j], base[j2], ci] if end else [base[j2], base[j], ci], [(0.5, 0.5)] * 3, False)


def lens_profile(back, edge, th, spine_round=0.36, belly=0.5):
    """pala_d32'nin 12 noktalı bıçak kesiti: arka (sırt) kalın yuvarlak, ağıza doğru incelen bıçak sırtı.
    Dönüş: (x = genişlik, y = kalınlık). Sıra: sırt-üst → ağız-üst → ağız → ağız-alt → sırt-alt → sırt."""
    xm = lerp(back, edge, 0.52)
    return [
        (back, 0.0),
        (back + 0.0025, spine_round * th),
        (back + 0.0075, belly * th),
        (xm, 0.47 * th),
        (edge - 0.0090, 0.25 * th),
        (edge - 0.0028, 0.075 * th),
        (edge, 0.0),
        (edge - 0.0028, -0.075 * th),
        (edge - 0.0090, -0.25 * th),
        (xm, -0.47 * th),
        (back + 0.0075, -belly * th),
        (back + 0.0025, -spine_round * th),
    ]


def stations_along_z(fn, z0, z1, n):
    out = []
    for i in range(n):
        t = i / (n - 1)
        z = lerp(z0, z1, t)
        out.append(fn(t, z))
    return out


# ── 1) PASLI PALA ────────────────────────────────────────────────────────────
def build_pala():
    P = {k: Part(k) for k in ORDER}
    # deri: kabza sargısı + bıçak dibinde bez şerit
    add_grip(P['leather'], -0.078, 0.026, 0.0162, 0.0140, rings=30, segs=14, pitch=0.0130, amp=0.085)
    # pirinç: topuz, balçak, 2 perçin
    add_pommel(P['brass'], -0.094, -0.074, 0.0215)
    # balçak: hafif öne eğik dövme demir çubuk (süperelips kesit)
    guard = []
    for i in range(9):
        x = lerp(-0.044, 0.040, i / 8)
        u = abs(x) / 0.044
        zc = 0.041 + 0.006 * (u ** 1.6) * (1 if x > 0 else 0.4)
        guard.append(ring_circle(x, 0.0, zc, 0.0085 * (1 - 0.25 * u * u), 0.0125 * (1 - 0.25 * u * u), 8, exp=3.0))
    # ring_circle XY'de: burada X sabit, YZ kesiti gerekiyor → elle YZ halkası
    guard_rings = []
    for i in range(9):
        x = lerp(-0.046, 0.042, i / 8)
        u = abs(x) / 0.046
        zc = 0.041 + 0.007 * (u ** 1.7) * (1.0 if x > 0 else 0.3)
        hz = 0.0105 * (1 - 0.25 * u * u)
        hy = 0.0135 * (1 - 0.25 * u * u)
        ring = []
        for j in range(8):
            a = 2 * math.pi * j / 8
            c, s = math.cos(a), math.sin(a)
            ring.append(Vector((x, math.copysign(abs(c) ** (2 / 3.0), c) * hy,
                                zc + math.copysign(abs(s) ** (2 / 3.0), s) * hz)))
        guard_rings.append(ring)
    loft(P['brass'], guard_rings, vscale=8.0)
    # perçinler (balçak üstü + bıçak dibi)
    for zz in (0.072, 0.098):
        for sy in (-1, 1):
            sphere(P['brass'], (0.0, sy * 0.0085, zz), (0.0042, 0.0028, 0.0042), rings=4, segs=8)
    # çelik: paslı uzun pala (hafif kavisli, kırık uçlu, çentikli ağız)
    def st(t, z):
        # sırt neredeyse düz, uçta ağıza doğru kırpılır (clip point)
        back = -0.019 + 0.006 * t - 0.003 * smooth(0.88, 1.0, t)
        w = 0.030 + 0.036 * math.sin(math.pi * min(1.0, t / 0.82)) ** 0.85
        if t > 0.86:
            w = lerp(w, 0.0015, smooth(0.86, 1.0, t) ** 1.25)
        # ağız çentikleri (3 kırık)
        for tc, dep, wid in ((0.30, 0.0065, 0.030), (0.50, 0.0045, 0.022), (0.68, 0.0075, 0.026)):
            d = (t - tc) / wid
            w -= dep * math.exp(-d * d)
        th = 0.0112 * (1.0 - 0.60 * t) + 0.0009
        edge = back + w
        prof = lens_profile(back, edge, th)
        return {'c': Vector((0, 0, z)), 'n': Vector((1, 0, 0)), 'b': Vector((0, 1, 0)), 'prof': prof}
    sts = stations_along_z(st, 0.050, 0.520, 30)
    add_blade_loft(P['steel'], P['edge'], sts, (5, 6))
    # uç: son istasyonun tepesine küçük sivri tepe
    return P


# ── 2) SAVAŞ BALTASI ─────────────────────────────────────────────────────────
def build_battleaxe():
    P = {k: Part(k) for k in ORDER}
    # deri: alt kabza + baş altı sargı
    add_grip(P['leather'], -0.088, 0.040, 0.0172, 0.0160, rings=26, segs=14, pitch=0.0140, amp=0.08)
    add_grip(P['leather'], 0.330, 0.420, 0.0178, 0.0166, rings=14, segs=14, pitch=0.0125, amp=0.06, bulge=0.03)
    # çelik: haft (sekizgen), baş, arka çivi, tepe çivisi
    haft = []
    for i in range(15):
        t = i / 14
        z = lerp(-0.112, 0.600, t)
        r = 0.0178 + 0.0012 * math.sin(math.pi * t)
        haft.append(ring_circle(0, 0, z, r * 0.96, r * 0.86, 8, phase=math.pi / 8, exp=3.0))
    loft(P['steel'], haft, vscale=3.0)
    # balta başı: Z boyunca hilal; sırt (gövde) x_back, ağız x_edge
    zc, Hz = 0.512, 0.118
    n = 21
    head_sts = []
    for i in range(n):
        u = lerp(-1.0, 1.0, i / (n - 1))
        au = abs(u)
        w = 0.185 * max(0.0, 1.0 - au ** 2.3) ** 0.85 + 0.006
        back = 0.012 + 0.030 * au * au
        edge = back + w
        th = 0.0235 * (1.0 - 0.80 * smooth(0.05, 0.95, au)) + 0.0012
        z = zc + Hz * u
        # kesit: (x, y) sırt kalın → ağıza doğru incelen; profil noktaları x'te
        xm = lerp(back, edge, 0.55)
        prof = [
            (back, 0.0), (back + 0.004, 0.40 * th), (back + 0.018, 0.50 * th), (xm, 0.36 * th),
            (edge - 0.016, 0.20 * th), (edge - 0.006, 0.085 * th), (edge, 0.0),
            (edge - 0.006, -0.085 * th), (edge - 0.016, -0.20 * th), (xm, -0.36 * th),
            (back + 0.018, -0.50 * th), (back + 0.004, -0.40 * th),
        ]
        head_sts.append({'c': Vector((0, 0, z)), 'n': Vector((1, 0, 0)), 'b': Vector((0, 1, 0)), 'prof': prof})
    add_blade_loft(P['steel'], P['edge'], head_sts, (5, 6))
    # arka çivi (geri bakan, hafif aşağı kıvrık)
    spike = []
    for i in range(8):
        t = i / 7
        x = lerp(-0.012, -0.128, t)
        z = 0.512 - 0.020 * t * t
        r = 0.018 * (1 - t) ** 0.75 + 0.0015
        spike.append(ring_circle(0, 0, 0, r * 0.78, r, 8, exp=2.6))
        # YZ halkasını X boyunca taşı
        spike[-1] = [Vector((x, p.y, z + p.x)) for p in spike[-1]]
    loft(P['steel'], spike, vscale=4.0)
    # tepe çivisi (dört yüzlü)
    top = []
    for i in range(6):
        t = i / 5
        z = lerp(0.590, 0.700, t)
        r = 0.0135 * (1 - t) ** 0.8 + 0.0012
        top.append([Vector((r * math.cos(2 * math.pi * j / 4 + math.pi / 4), r * 0.85 * math.sin(2 * math.pi * j / 4 + math.pi / 4), z)) for j in range(4)])
    loft(P['steel'], top, vscale=4.0)
    # pirinç: topuz, göz yuvası (balta başını hafta bağlayan kalın bilezik), langet şeritleri, perçinler
    add_pommel(P['brass'], -0.128, -0.106, 0.0225)
    prof = [(0.0195, 0.462), (0.0275, 0.470), (0.0285, 0.500), (0.0285, 0.524), (0.0275, 0.554), (0.0195, 0.562)]
    revolve(P['brass'], prof, 12, vscale=8.0)
    for sx, sy in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        lang = []
        for i in range(5):
            t = i / 4
            z = lerp(0.300, 0.462, t)
            cx, cy = sx * 0.0178, sy * 0.0158
            ring = [Vector((cx + sx * 0.0022, cy, z)), Vector((cx, cy + sy * 0.0040, z)),
                    Vector((cx - sx * 0.0022, cy, z)), Vector((cx, cy - sy * 0.0040, z))]
            lang.append(ring)
        loft(P['brass'], lang, vscale=8.0)
    # balta başındaki iki perçin
    for zz in (0.486, 0.540):
        for sy in (-1, 1):
            sphere(P['brass'], (0.060, sy * 0.0088, zz), (0.0055, 0.0030, 0.0055), rings=4, segs=8)
    add_band(P['brass'], 0.086, 0.104, 0.0192)
    return P


# ── 3) KIRIK MIZRAK ──────────────────────────────────────────────────────────
def build_spear():
    P = {k: Part(k) for k in ORDER}
    # deri yuvası: ahşap/deri kaplı uzun sap (hafif dalgalı) + kabza sargısı + baş altı bez
    shaft = []
    for i in range(26):
        t = i / 25
        z = lerp(-0.330, 0.600, t)
        r = 0.0132 + 0.0006 * math.sin(t * 17.0) + 0.0009 * math.sin(math.pi * t)
        shaft.append(ring_circle(0.0006 * math.sin(t * 9.0), 0.0, z, r, r * 0.97, 10))
    loft(P['leather'], shaft, vscale=2.5)
    add_grip(P['leather'], -0.082, 0.052, 0.0156, 0.0146, rings=26, segs=12, pitch=0.0150, amp=0.075)
    # pirinç: dip kabza (dikenli), iki bilezik, baş yuvası
    revolve(P['brass'], [(0.0, -0.378), (0.0075, -0.362), (0.0145, -0.340), (0.0165, -0.322), (0.0130, -0.318)], 10, vscale=8.0)
    add_band(P['brass'], -0.094, -0.080, 0.0165)
    add_band(P['brass'], 0.062, 0.076, 0.0160)
    add_band(P['brass'], 0.300, 0.316, 0.0150)
    # baş yuvası: konik pirinç kılıf
    prof = [(0.0150, 0.560), (0.0205, 0.578), (0.0215, 0.600), (0.0185, 0.628), (0.0140, 0.640)]
    revolve(P['brass'], prof, 12, vscale=8.0)
    # çelik: kırık mızrak başı — simetrik yaprak baş; -X kanadından çentikli bir parça kopmuş
    z0, z1 = 0.630, 0.948
    n = 34
    sts = []
    half = 0.094
    for i in range(n):
        t = i / (n - 1)
        z = lerp(z0, z1, t)
        leaf = half * math.sin(math.pi * min(1.0, t * 0.96)) ** 0.80
        xF = 0.007 + leaf
        xB = 0.007 - leaf
        if 0.15 < t < 0.66:
            u = (t - 0.15) / 0.51
            env = math.sin(math.pi * u) ** 0.55
            jag = abs(((t * 23.0) % 1.0) - 0.5) * 2.0
            xB = min(xB + leaf * 1.55 * env * (0.80 + 0.20 * jag), 0.007 + 0.010)
        if xB > xF - 0.004:
            xB = xF - 0.004
        th = 0.0165 * (1.0 - 0.76 * t) + 0.0010
        prof = lens_profile(xB, xF, th, spine_round=0.34, belly=0.5)
        sts.append({'c': Vector((0, 0, z)), 'n': Vector((1, 0, 0)), 'b': Vector((0, 1, 0)), 'prof': prof})
    add_blade_loft(P['steel'], P['edge'], sts, (5, 6))
    # pirinç perçin (yuvada)
    for sy in (-1, 1):
        sphere(P['brass'], (0.0, sy * 0.0185, 0.602), (0.0045, 0.0028, 0.0045), rings=4, segs=8)
    return P


# ── 4) ZİNCİRLİ TOPUZ ────────────────────────────────────────────────────────
FLAIL_ATTACH = 0.318


def build_flail():
    P = {k: Part(k) for k in ORDER}
    # deri: kalın kabza sargısı
    add_grip(P['leather'], -0.090, 0.120, 0.0190, 0.0172, rings=30, segs=14, pitch=0.0150, amp=0.085, bulge=0.06)
    # pirinç: topuz, üst bilezik, zincir bağlantı halkası
    add_pommel(P['brass'], -0.108, -0.086, 0.0245)
    # çelik diken: topuzun altında, düşmana savrulunca batan dip dikeni
    butt = []
    for i in range(7):
        t = i / 6
        z = lerp(-0.104, -0.158, t)
        r = 0.0175 * (1 - t) ** 0.72 + 0.0014
        butt.append(ring_circle(0, 0, z, r, r * 0.92, 8))
    loft(P['edge'], butt, vscale=8.0)
    add_band(P['brass'], 0.118, 0.140, 0.0205)
    torus(P['brass'], (0, 0, 0.160), 0.013, 0.015, 0.0046, segs=10, minor=6, plane='XZ')
    # çelik: zincir baklaları (4 bakla; kalanı + topuz ayrı head mesh'inde)
    torus(P['steel'], (0, 0, 0.190), 0.0115, 0.0175, 0.0044, segs=10, minor=6, plane='YZ')
    torus(P['steel'], (0, 0, 0.224), 0.0115, 0.0175, 0.0044, segs=10, minor=6, plane='XZ')
    torus(P['steel'], (0, 0, 0.258), 0.0115, 0.0175, 0.0044, segs=10, minor=6, plane='YZ')
    torus(P['steel'], (0, 0, 0.292), 0.0115, 0.0175, 0.0044, segs=10, minor=6, plane='XZ')
    return P


def build_flail_head():
    """Yerel orijin = zincir bağlantı noktası (FLAIL_ATTACH). Topuz + 2 bakla + dikenler."""
    P = {k: Part(k) for k in ORDER}
    bc = 0.092
    br = 0.052
    # deri: zincir dibini topuza bağlayan konik sargı (dar uç baklada, geniş uç kürenin içinde)
    neck = []
    for i in range(8):
        t = i / 7
        z = lerp(0.020, 0.050, t)
        r = 0.0120 + 0.0125 * (t ** 1.2) + 0.0010 * math.sin(t * math.pi * 5.0) * t
        neck.append(ring_circle(0, 0, z, r, r, 12))
    loft(P['leather'], neck, vscale=9.0)
    # pirinç: boynun topuza girdiği yerde bilezik
    torus(P['brass'], (0, 0, 0.049), 0.0250, 0.0250, 0.0052, segs=16, minor=6, plane='XZ')
    # çelik: 2 bakla + küre
    torus(P['steel'], (0, 0, 0.014), 0.0115, 0.0175, 0.0044, segs=10, minor=6, plane='YZ')
    torus(P['steel'], (0, 0, 0.048), 0.0115, 0.0175, 0.0044, segs=10, minor=6, plane='XZ')
    sphere(P['steel'], (0, 0, bc), (br, br, br), rings=8, segs=14)
    # pirinç: ekvator kuşağı
    torus(P['brass'], (0, 0, bc), br * 0.985, br * 0.985, 0.0062, segs=18, minor=6, plane='XZ')
    # ağız: dikenler (8 yön)
    dirs = [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0.62, 0, 0.78), (-0.62, 0, 0.78), (0.62, 0, -0.78), (-0.62, 0, -0.78)]
    for dx, dy, dz in dirs:
        d = Vector((dx, dy, dz)).normalized()
        # dikene dik iki eksen
        up = Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0))
        e1 = d.cross(up).normalized()
        e2 = d.cross(e1).normalized()
        rings = []
        for i in range(5):
            t = i / 4
            rr = br * 0.52 * (1 - t) ** 0.85 + 0.0012
            cc = Vector((0, 0, bc)) + d * (br * 0.78 + 0.056 * t)
            rings.append([cc + e1 * (rr * math.cos(2 * math.pi * j / 6)) + e2 * (rr * math.sin(2 * math.pi * j / 6)) for j in range(6)])
        loft(P['edge'], rings, vscale=10.0)
    return P


# ── 5) KEMİK ORAK ────────────────────────────────────────────────────────────
def build_sickle():
    P = {k: Part(k) for k in ORDER}
    # deri: kabza + bıçak dibi bağlama
    add_grip(P['leather'], -0.078, 0.044, 0.0160, 0.0142, rings=28, segs=14, pitch=0.0130, amp=0.085)
    add_grip(P['leather'], 0.060, 0.086, 0.0205, 0.0175, rings=8, segs=12, pitch=0.0110, amp=0.05, bulge=0.02)
    # pirinç: topuz, bilezik, iki perçin
    add_pommel(P['brass'], -0.096, -0.076, 0.0215)
    add_band(P['brass'], 0.044, 0.062, 0.0188)
    for sy in (-1, 1):
        sphere(P['brass'], (0.0, sy * 0.0168, 0.073), (0.0042, 0.0026, 0.0042), rings=4, segs=8)
    # kemik orak: çelik yuvasında kemik dokulu kavisli bıçak (iç kavis = ağız)
    cx, cz = 0.118, 0.088
    R = 0.118
    a0, a1 = math.radians(186.0), math.radians(-38.0)
    n = 30
    sts = []
    for i in range(n):
        t = i / (n - 1)
        a = lerp(a0, a1, t)
        # orta çizgi: ağız kenarı (iç yay), sırt dışa doğru genişler
        C = Vector((cx + R * math.cos(a), 0.0, cz + R * math.sin(a)))
        nout = Vector((math.cos(a), 0.0, math.sin(a)))
        # teğet (a azalırken ilerleme yönü)
        T = Vector((math.sin(a), 0.0, -math.cos(a))).normalized()
        w = 0.024 + 0.030 * math.sin(math.pi * min(1.0, t * 1.15)) ** 0.7
        if t > 0.80:
            w = lerp(w, 0.0035, smooth(0.80, 1.0, t))
        th = 0.0150 * (1.0 - 0.72 * t) + 0.0018
        # profil: n = dışa doğru (0 = ağız, w = sırt)
        prof = [
            (0.0, 0.0), (0.16 * w, 0.30 * th), (0.44 * w, 0.47 * th), (0.78 * w, 0.50 * th),
            (0.95 * w, 0.34 * th), (1.0 * w, 0.0), (0.95 * w, -0.34 * th), (0.78 * w, -0.50 * th),
            (0.44 * w, -0.47 * th), (0.16 * w, -0.30 * th),
        ]
        # prof (pn = nout yönünde genişlik, pb = b = Y kalınlık)
        sts.append({'c': C, 'n': nout, 'b': Vector((0, 1, 0)), 'prof': prof})
    add_blade_loft(P['steel'], P['edge'], sts, (0, 9))
    # sırtta kemik yumruları (3 diş)
    for tt, sz in ((0.20, 0.016), (0.44, 0.013), (0.66, 0.010)):
        a = lerp(a0, a1, tt)
        C = Vector((cx + R * math.cos(a), 0.0, cz + R * math.sin(a)))
        nout = Vector((math.cos(a), 0.0, math.sin(a)))
        w = 0.024 + 0.030 * math.sin(math.pi * min(1.0, tt * 1.15)) ** 0.7
        c = C + nout * (w * 0.86)
        sphere(P['steel'], (c.x, 0, c.z), (sz, 0.0075, sz), rings=5, segs=8)
    return P


# ── 6) TAŞ ÇEKİÇ ─────────────────────────────────────────────────────────────
def build_hammer():
    P = {k: Part(k) for k in ORDER}
    # deri yuvası: ahşap haft (üstte), alt kabza sargısı
    haft = []
    for i in range(14):
        t = i / 13
        z = lerp(-0.108, 0.520, t)
        r = 0.0195 + 0.0016 * math.sin(math.pi * t) + 0.0007 * math.sin(t * 21.0)
        haft.append(ring_circle(0.0008 * math.sin(t * 7.0), 0, z, r * 0.97, r * 0.92, 10))
    loft(P['leather'], haft, vscale=2.8)
    add_grip(P['leather'], -0.098, 0.062, 0.0215, 0.0200, rings=26, segs=14, pitch=0.0160, amp=0.08)
    # pirinç: topuz, iki bilezik, taş baş çevresinde iki kuşak + perçinler
    add_pommel(P['brass'], -0.116, -0.094, 0.0265)
    add_band(P['brass'], 0.072, 0.090, 0.0228)
    add_band(P['brass'], 0.276, 0.296, 0.0232)
    hc = 0.408
    # taş baş: X boyunca loft; YZ kesiti süperelips
    def head_ring(x, hz, hy, n=16, exp=3.4, wob=0.0):
        pts = []
        for j in range(n):
            a = 2 * math.pi * j / n
            c, s = math.cos(a), math.sin(a)
            ex = math.copysign(abs(c) ** (2 / exp), c)
            ez = math.copysign(abs(s) ** (2 / exp), s)
            # elle yontulmuş düzensizlik (deterministik)
            wobble = 1.0 + wob * (0.5 * math.sin(j * 2.3 + x * 55.0) + 0.5 * math.sin(j * 5.1 + x * 31.0))
            pts.append(Vector((x, hy * ex * wobble, hc + hz * ez * wobble)))
        return pts
    # (x, hz, hy, wob)
    st = [(-0.121, 0.066, 0.056, 0.0), (-0.113, 0.082, 0.070, 0.035), (-0.100, 0.088, 0.075, 0.045),
          (-0.072, 0.083, 0.070, 0.05), (-0.040, 0.079, 0.066, 0.055), (-0.010, 0.080, 0.068, 0.04),
          (0.022, 0.077, 0.064, 0.055), (0.052, 0.082, 0.069, 0.05), (0.082, 0.087, 0.074, 0.04),
          (0.104, 0.086, 0.073, 0.035), (0.114, 0.080, 0.068, 0.03), (0.121, 0.066, 0.056, 0.0)]
    # gövde: orta istasyonlar çelik (taş) yuvası, uç bantlar ağız (vurucu yüzler)
    # ayrı part'lara loft: ilk 2 istasyon arası edge, son 2 arası edge, arası steel
    rings = [head_ring(x, hz, hy, 16, 3.4, wob) for (x, hz, hy, wob) in st]
    # taş gövdesi: 0..len-1 tek parça steel; uç yüzler ayrı edge part'ında kopya
    loft(P['steel'], rings, vscale=5.0)
    # vurucu yüzler: her iki uçta hafif dışbükey kapak (edge)
    for sx in (-1, 1):
        base_x = sx * 0.121
        rr = []
        for i in range(4):
            t = i / 3
            rr.append(head_ring(base_x + sx * (0.004 + 0.010 * t), 0.066 * (1 - 0.82 * t) + 0.004 * t, 0.056 * (1 - 0.82 * t) + 0.004 * t, 16, 3.4, 0.0))
        loft(P['edge'], rr, vscale=6.0)
    # pirinç kuşaklar: taş başın çevresini saran iki şerit (x = ±0.045)
    for sx in (-1, 1):
        bx = sx * 0.046
        hz, hy = 0.086, 0.073
        ring = head_ring(bx, hz, hy, 16, 3.4, 0.0)
        ring2 = head_ring(bx + sx * 0.014, hz, hy, 16, 3.4, 0.0)
        # kuşak = içi boş kısa tüp: dış halka + iç halka
        outer1 = [Vector((p.x, p.y * 1.055, hc + (p.z - hc) * 1.055)) for p in ring]
        outer2 = [Vector((p.x, p.y * 1.055, hc + (p.z - hc) * 1.055)) for p in ring2]
        inner1 = [Vector((p.x, p.y * 0.995, hc + (p.z - hc) * 0.995)) for p in ring]
        inner2 = [Vector((p.x, p.y * 0.995, hc + (p.z - hc) * 0.995)) for p in ring2]
        loft(P['brass'], [outer1, outer2], cap0=False, cap1=False, vscale=8.0)
        loft(P['brass'], [inner1, inner2], cap0=False, cap1=False, vscale=8.0)
        # ön yüzler (kuşak kenarları) kapat
        n = len(outer1)
        for (o, inn, rev) in ((outer1, inner1, False), (outer2, inner2, True)):
            oi = [P['brass'].vert(p) for p in o]
            ii = [P['brass'].vert(p) for p in inn]
            for j in range(n):
                j2 = (j + 1) % n
                if rev:
                    P['brass'].face([oi[j], oi[j2], ii[j2], ii[j]], [(0, 0)] * 4, False)
                else:
                    P['brass'].face([oi[j2], oi[j], ii[j], ii[j2]], [(0, 0)] * 4, False)
    # taç: haftın üstünde pirinç kama başlığı
    prof = [(0.0210, 0.498), (0.0265, 0.506), (0.0220, 0.522), (0.0100, 0.534)]
    revolve(P['brass'], prof, 10, vscale=8.0)
    # perçinler (kuşak üstünde, ±Y yüzünde)
    for sx in (-1, 1):
        for sy in (-1, 1):
            sphere(P['brass'], (sx * 0.053, sy * 0.0785, hc), (0.0055, 0.0042, 0.0055), rings=4, segs=8)
    return P


# ── birleştirme + dışa aktarma ───────────────────────────────────────────────
def build_materials():
    specs = {
        'PalaSteel': ((0.115, 0.125, 0.145, 1), 0.88, 0.40),
        'PalaEdge': ((0.68, 0.65, 0.58, 1), 0.92, 0.62),
        'PalaBrass': ((0.42, 0.31, 0.15, 1), 0.82, 0.44),
        'PalaLeather': ((0.10, 0.066, 0.048, 1), 0.0, 0.26),
    }
    out = []
    for name in MAT_NAMES:
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get('Principled BSDF')
        col, metal, rough = specs[name]
        bsdf.inputs['Base Color'].default_value = col
        bsdf.inputs['Metallic'].default_value = metal
        bsdf.inputs['Roughness'].default_value = 1.0 - rough
        out.append(m)
    return out


def export(name, parts, dst):
    verts, faces, uvs, mats, smooths = [], [], [], [], []
    for key in ORDER:                      # Unity alt mesh sırası: deri, pirinç, çelik, ağız
        p = parts[key]
        off = len(verts)
        verts.extend([(v.x, v.z, -v.y) for v in p.v])
        for idx, uv, sm in zip(p.f, p.uv, p.sm):
            faces.append(tuple(i + off for i in idx))
            uvs.append(uv)
            mats.append(SLOT[key])
            smooths.append(sm)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mats_bl = build_materials()
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    uv_layer = mesh.uv_layers.new(name='UVMap')
    for poly, uv, mi, sm in zip(mesh.polygons, uvs, mats, smooths):
        poly.material_index = mi
        poly.use_smooth = sm
        for li, u in zip(poly.loop_indices, uv):
            uv_layer.data[li].uv = u
    for m in mats_bl:
        mesh.materials.append(m)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    # normalleri dışa doğru çevir (winding bağımsız)
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    tri_count = sum(len(p.vertices) - 2 for p in mesh.polygons)
    counts = {}
    for p in mesh.polygons:
        counts[p.material_index] = counts.get(p.material_index, 0) + 1
    bb = [Vector(c) for c in obj.bound_box]
    print('[WPN] %s verts=%d tris=%d mats=%d per-mat-polys=%s bounds x[%.3f,%.3f] y[%.3f,%.3f] z[%.3f,%.3f]' % (
        name, len(mesh.vertices), tri_count, len(mesh.materials), counts,
        min(v.x for v in bb), max(v.x for v in bb), min(v.y for v in bb), max(v.y for v in bb),
        min(v.z for v in bb), max(v.z for v in bb)))
    bpy.ops.export_scene.fbx(
        filepath=dst, use_selection=True, object_types={'MESH'}, use_mesh_modifiers=True,
        add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE', use_tspace=True,
        path_mode='STRIP', embed_textures=False, axis_forward='-Z', axis_up='Y',
        apply_scale_options='FBX_SCALE_ALL', use_space_transform=True, bake_space_transform=False)
    print('[WPN] exported', dst, os.path.getsize(dst), 'bytes')


def main():
    os.makedirs(RES, exist_ok=True)
    jobs = [
        ('wpn_pala', 'Wpn_Pala', build_pala),
        ('wpn_battleaxe', 'Wpn_Battleaxe', build_battleaxe),
        ('wpn_spear', 'Wpn_Spear', build_spear),
        ('wpn_flail', 'Wpn_Flail', build_flail),
        ('wpn_flail_head', 'Wpn_FlailHead', build_flail_head),
        ('wpn_sickle', 'Wpn_Sickle', build_sickle),
        ('wpn_hammer', 'Wpn_Hammer', build_hammer),
    ]
    for fname, oname, fn in jobs:
        parts = fn()
        export(oname, parts, os.path.join(RES, fname + '.fbx'))


main()
