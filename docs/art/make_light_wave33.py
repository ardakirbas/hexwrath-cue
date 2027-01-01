#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Hexwrath görsel yükseltme — A1 dalgası, A-02 + A-04 dokuları.

A-02  vitrail_lancet_<biyom>.png (512x768 RGBA, 6 biyom)
      Sivri kemer siluetli, taş kayıtlı (archivolt + denizlik + dikme + iki alt nef + dört yapraklı
      gül pencere), kurşun çizgili (cames) mozaik cam. Alfa: 0 = duvar görünür, cam ~0,90, kurşun/taş 1,0.
      Eski vitrail_<biyom>.png'lerin (256x384, yuvarlak kemer) yerine *accent penceresi* olarak kullanılır;
      eski dosyalara dokunulmaz (CourtWarmPool vitrail_pool kullanır, o da ayrı).
A-04  flame_soft.png (192x256 RGBA)
      Yumuşak alfalı alev: çekirdek beyaz-sarı → turuncu → kırmızı kenar, dört kenarda alfa 0.
      Eklemeli (additive) iki çapraz kuadda kullanılır.

Kullanım:  python3 docs/art/make_light_wave33.py
Çıktı:     unity/Assets/Resources/Art/Light/vitrail_lancet_<biyom>.png (+ .meta)
           unity/Assets/Resources/Art/Light/flame_soft.png (+ .meta)
Önizleme:  docs/art/lighting-preview/wave33_vitray_kontak.png, wave33_alev.png
"""
import os
import hashlib
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
LIGHT_DIR = os.path.join(ROOT, "unity", "Assets", "Resources", "Art", "Light")
PREV_DIR = os.path.join(HERE, "lighting-preview")

BIOMES = ["cathedral", "crypt", "belltower", "bonebridges", "acidpit", "timefracture"]

# ── Biyom cam paletleri (koyu → parlak sıralı). Eski vitrail_<biyom>.png kümelerinden türetildi,
#    parlaklık ~1,25× ve doygunluk biraz artırıldı (ışık sızan cam). ─────────────────────────────
PALETTES = {
    "cathedral":     ["#2A3558", "#6E2E1C", "#3B5C9C", "#8A4A1E", "#B5732A", "#C98A2E", "#D9A94E", "#E8C070", "#F2D68A"],
    "crypt":         ["#2B2238", "#3B2A4E", "#54296A", "#6B3E7A", "#8A4A5A", "#A25E30", "#C07C40", "#D89A56", "#EFC684"],
    "belltower":     ["#2A4260", "#395676", "#47708C", "#578AA8", "#8FB6D6", "#B4C6D0", "#D2CDB4", "#E4C688", "#DDA24A"],
    "bonebridges":   ["#3A2E22", "#543C24", "#6A4C2C", "#84643E", "#A08864", "#BAA274", "#D0B886", "#E0CFA8", "#EADCB8"],
    "acidpit":       ["#22361A", "#334E1A", "#41601F", "#556E26", "#69862C", "#87A238", "#A4BC58", "#C6BE48", "#D8B648"],
    "timefracture":  ["#28224C", "#3A2E5C", "#48366C", "#553F7E", "#67548A", "#7A66A4", "#56729E", "#9E96D6", "#D2CBEE"],
}
# Her paletin vurgu (mücevher) renkleri — gül pencere ve nadir hücreler için
ACCENTS = {
    "cathedral":    ["#C8452E", "#4E7AD0"],
    "crypt":        ["#A83A56", "#C98A3A"],
    "belltower":    ["#C24E36", "#3E78B8"],
    "bonebridges":  ["#B5562E", "#4E86B0"],
    "acidpit":      ["#C24A22", "#7AA83A"],
    "timefracture": ["#B24A9A", "#4A8AC8"],
}

GLASS_PEAK = 0.76      # camın 8-bit sRGB luma tavanı (~194). Post (pozlama ×0,9, kontrast 1,14) sonrası ~170-185 beklenir.
GLASS_ALPHA = 0.90     # camın opaklığı (dış duvar %10 sızar → cam "duvara gömülü" okunur)

W, H = 512, 768


# ── Gürültü ──────────────────────────────────────────────────────────────────────────────────
def _h2(ix, iy, seed):
    n = (ix.astype(np.uint64) * np.uint64(374761393) + iy.astype(np.uint64) * np.uint64(668265263)
         + np.uint64(seed * 1442695041 + 1013904223)) & np.uint64(0xFFFFFFFF)
    n = ((n ^ (n >> np.uint64(13))) * np.uint64(1274126177)) & np.uint64(0xFFFFFFFF)
    n = n ^ (n >> np.uint64(16))
    return (n & np.uint64(0xFFFFFF)).astype(np.float64) / float(0xFFFFFF)


def value_noise(x, y, seed=0):
    x0 = np.floor(x)
    y0 = np.floor(y)
    fx = x - x0
    fy = y - y0
    fx = fx * fx * (3 - 2 * fx)
    fy = fy * fy * (3 - 2 * fy)
    ix = x0.astype(np.int64)
    iy = y0.astype(np.int64)
    a = _h2(ix, iy, seed)
    b = _h2(ix + 1, iy, seed)
    c = _h2(ix, iy + 1, seed)
    d = _h2(ix + 1, iy + 1, seed)
    return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy


def fbm(x, y, seed=0, octaves=4, gain=0.5, lac=2.0):
    tot = 0.0
    amp = 1.0
    norm = 0.0
    fx = x
    fy = y
    for o in range(octaves):
        tot = tot + amp * value_noise(fx, fy, seed + o * 17)
        norm += amp
        amp *= gain
        fx = fx * lac
        fy = fy * lac
    return tot / norm


def hexrgb(s):
    s = s.lstrip("#")
    return np.array([int(s[i:i + 2], 16) / 255.0 for i in (0, 2, 4)], dtype=np.float64)


def luma(rgb):
    return 0.2126 * rgb[..., 0] + 0.7152 * rgb[..., 1] + 0.0722 * rgb[..., 2]


# ── Geometri ─────────────────────────────────────────────────────────────────────────────────
def arch_sdf(X, Y, xc, ys, w, rise, sill_y):
    """Sivri kemer: dönüş noktaları (xc±c, ys), yarıçap R. İçeride pozitif (px)."""
    c = (w * w - rise * rise) / (2.0 * w)          # h > w olduğu için negatif
    R = w - c
    dr = R - np.hypot(X - (xc + c), Y - ys)
    dl = R - np.hypot(X - (xc - c), Y - ys)
    d = np.where(Y <= ys, np.minimum(dr, dl), w - np.abs(X - xc))
    return np.minimum(d, sill_y - Y), c, R


def cov(d, aa=1.3):
    return np.clip(d / aa + 0.5, 0.0, 1.0)


def rect_sdf(X, Y, x0, x1, y0, y1):
    return np.minimum(np.minimum(X - x0, x1 - X), np.minimum(Y - y0, y1 - Y))


# ── A-02: sivri kemerli vitray ──────────────────────────────────────────────────────────────
def make_lancet(biome, seed=7):
    X, Y = np.meshgrid(np.arange(W, dtype=np.float64) + 0.5, np.arange(H, dtype=np.float64) + 0.5)
    CX = 256.0
    SILL_Y = 742.0          # denizlik üstü
    SX0, SX1, SILL_B = 8.0, 504.0, 764.0
    YS = 398.0              # ana kemer dönüş hattı
    WO = 222.0              # dış kemer yarı genişliği
    RISE_O = 364.0
    T_FRAME = 30.0          # çerçeve kalınlığı
    YS2 = 338.0             # alt nef kemerleri dönüş hattı
    WL = 91.5               # alt nef yarı genişliği (mullion 9 px + nef 183/2)
    XL = 9.0 + WL
    RISE_L = 158.0
    T_L = 11.0              # alt nef taş bandı
    QX, QY = CX, 116.0      # dört yapraklı gül pencere merkezi
    QD, QRO, QRI = 12.0, 22.0, 13.5

    # dış kemer ve iç açıklık
    d_out, c_o, R_o = arch_sdf(X, Y, CX, YS, WO, RISE_O, SILL_Y)
    WI = WO - T_FRAME
    RI = R_o - T_FRAME
    RISE_I = np.sqrt(RI * RI - c_o * c_o)
    d_in, _, _ = arch_sdf(X, Y, CX, YS, WI, RISE_I, SILL_Y)
    # iki alt nef (aynalı)
    d_lR, c_l, R_l = arch_sdf(X, Y, CX + XL, YS2, WL, RISE_L, SILL_Y)
    d_lL, _, _ = arch_sdf(X, Y, CX - XL, YS2, WL, RISE_L, SILL_Y)
    WLG = WL - T_L
    RLG = R_l - T_L
    RISE_LG = np.sqrt(RLG * RLG - c_l * c_l)
    d_gR, _, _ = arch_sdf(X, Y, CX + XL, YS2, WLG, RISE_LG, SILL_Y)
    d_gL, _, _ = arch_sdf(X, Y, CX - XL, YS2, WLG, RISE_LG, SILL_Y)
    # gül pencere (4 daire birleşimi)
    def quat(r):
        dq = np.full_like(X, -1e9)
        for ox, oy in ((QD, 0), (-QD, 0), (0, QD), (0, -QD)):
            dq = np.maximum(dq, r - np.hypot(X - (QX + ox), Y - (QY + oy)))
        return dq
    d_qo = quat(QRO)
    d_qi = quat(QRI)
    d_sill = rect_sdf(X, Y, SX0, SX1, SILL_Y, SILL_B)

    cov_out = cov(d_out)
    cov_in = cov(d_in)
    cov_sill = cov(d_sill)
    g_lights = np.maximum(cov(d_gR), cov(d_gL))
    cov_glass = np.maximum(g_lights, cov(d_qi)) * cov_in
    stone_cov = cov_out * (1.0 - cov_glass)

    # ── Taş: çerçeve + traverten (kabartma gölgeleme SDF gradyanından) ──────────────────────
    d_stone = np.minimum(np.minimum(d_out, -d_in), np.minimum(np.minimum(-d_gR, -d_gL), -d_qi))
    gx, gy = np.gradient(d_stone)
    gn = np.sqrt(gx * gx + gy * gy) + 1e-6
    nx, ny = -gx / gn, -gy / gn          # dışa bakan normal (görüntü koordinatı, y aşağı)
    Lx, Ly = -0.48, -0.88                # sol-üstten ışık
    shade = nx * Lx + ny * Ly
    bevel = np.exp(-np.clip(d_stone, 0, 99) / 5.0)
    b = 1.0 + 0.46 * np.clip(shade, 0, 1) * bevel - 0.34 * np.clip(-shade, 0, 1) * bevel
    ao = 0.70 + 0.30 * np.clip(d_stone / 7.5, 0, 1)

    # taş derzleri: kemer taşları (voussoir), alt nef kemer taşları, yatay sıra
    CABS = -c_o
    ang_o = np.arctan2(YS - Y, np.abs(X - CX) + CABS)          # 0 (dönüş) → ~62° (tepe)
    step_o = np.radians(8.5)
    uo = ang_o / step_o
    dist_o = np.abs(uo - np.round(uo)) * step_o * np.hypot(np.abs(X - CX) + CABS, YS - Y)
    j_arch = np.clip(1.0 - dist_o / 1.7, 0, 1) * (Y <= YS) * cov(-d_in) * cov(d_out)

    ang_l = np.arctan2(YS2 - Y, np.abs(np.abs(X - CX) - XL) + (-c_l))
    step_l = np.radians(9.5)
    ul = ang_l / step_l
    dist_l = np.abs(ul - np.round(ul)) * step_l * np.hypot(np.abs(np.abs(X - CX) - XL) + (-c_l), YS2 - Y)
    j_sub = np.clip(1.0 - dist_l / 1.6, 0, 1) * (Y <= YS2) * cov_in * (1.0 - cov_glass)

    step_c = 37.0
    yc = (Y - YS2) / step_c
    dist_c = np.abs(yc - np.round(yc)) * step_c
    j_course = np.clip(1.0 - dist_c / 1.6, 0, 1) * (Y > YS2)
    joint = np.clip(j_arch + j_sub + j_course * (1.0 - j_arch), 0, 1)

    n_stone = fbm(X * 0.055, Y * 0.055, seed + 31, 4)
    n_blk = value_noise(X * 0.012, Y * 0.03, seed + 47)        # taş blok tonu (düşük frekans)
    stone_tint = hexrgb(PALETTES[biome][0]) * 0.22 + hexrgb("#7C6E5C") * 0.78
    stone_rgb = stone_tint[None, None, :] * ((0.78 + 0.40 * n_stone) * (0.88 + 0.24 * n_blk) * b * ao * (1.0 - 0.44 * joint))[..., None]
    # denizlik: üst yüzü ışık alır
    sill_grad = np.clip((Y - SILL_Y) / (SILL_B - SILL_Y), 0, 1)
    d_sill_inside = d_sill
    sill_b = 1.0 + 0.22 * np.exp(-np.clip(d_sill_inside, 0, 99) / 4.0) * (1.0 - 2.0 * sill_grad)
    xs = (X - SX0) / 84.0
    dist_xs = np.abs(xs - np.round(xs)) * 84.0
    j_sill = np.clip(1.0 - dist_xs / 1.7, 0, 1)
    sill_rgb = stone_tint[None, None, :] * ((0.80 + 0.36 * n_stone) * sill_b * (1.0 - 0.45 * j_sill) * (1.0 - 0.30 * sill_grad))[..., None]

    # ── Cam: hücre ızgarası ────────────────────────────────────────────────────────────────
    rng = np.random.RandomState(seed + 100 + BIOMES.index(biome) * 13)
    col_edges = [-WL, -45.0, 3.0, 49.0, WL]
    col_edges = np.array([col_edges[0]] + [col_edges[k] + rng.uniform(-3.5, 3.5) for k in range(1, len(col_edges) - 1)] + [col_edges[-1]])
    row_edges = [150.0]
    y = 150.0
    while y < SILL_Y - 20:
        y += rng.uniform(36.0, 46.0)
        row_edges.append(min(y, SILL_Y - 4.0))
    row_edges = np.array(row_edges)
    ncol = len(col_edges) - 1
    nrow = len(row_edges) - 1
    pal = [hexrgb(c) for c in PALETTES[biome]]
    acc = [hexrgb(c) for c in ACCENTS[biome]]

    cell_col = np.zeros((nrow, ncol, 3))
    cell_bright = np.zeros((nrow, ncol))
    for r in range(nrow):
        for k in range(ncol):
            cxc = 0.5 * (col_edges[k] + col_edges[k + 1]) + (CX + XL)
            cyc = 0.5 * (row_edges[r] + row_edges[r + 1])
            bias = 0.50 * fbm(cxc * 0.0042, cyc * 0.0042, seed + 5, 3) + 0.50 * (1.0 - (cyc - 150.0) / (SILL_Y - 150.0))
            h = rng.uniform(0, 1)
            idx = int(round(bias * (len(pal) - 1) + (h - 0.5) * 2.6))
            idx = int(np.clip(idx, 0, len(pal) - 1))
            c = pal[idx].copy()
            if rng.uniform(0, 1) < 0.085:
                c = 0.35 * c + 0.65 * acc[int(rng.uniform(0, 2))]
            cell_col[r, k] = c
            cell_bright[r, k] = rng.uniform(0.90, 1.10)

    # her piksel için hücre indeksi (iki nef ayrı)
    U = X - CX
    colidx = np.zeros((H, W), dtype=np.int32)
    rowidx = np.clip(np.searchsorted(row_edges, Y) - 1, 0, nrow - 1)
    for sgn in (-1, 1):
        xc = sgn * XL
        m = (sgn < 0) if True else None
        sel = (U * sgn) > 0
        u_local = U - xc
        colidx[sel] = np.clip(np.searchsorted(col_edges, u_local[sel]) - 1, 0, ncol - 1)
    # nef içi hücre renkleri: sütun aynı, satır aynı → aynı tablo (simetrik pencere)
    g_rgb = cell_col[rowidx, colidx] * cell_bright[rowidx, colidx][..., None]
    # kutu içi çapraz gradyan (her cam parçası sol-üstten hafif parlak → mozaik derinliği)
    cu = np.zeros((H, W)); cv = np.zeros((H, W))
    for sgn in (-1, 1):
        sel = (U * sgn) > 0
        u_local = U - xc if False else None
    for sgn in (-1, 1):
        sel = (U * sgn) > 0
        u_local = U - sgn * XL
        e0 = col_edges[colidx]; e1 = col_edges[colidx + 1]
        cu[sel] = ((u_local - e0) / np.maximum(e1 - e0, 1.0))[sel]
    r0 = row_edges[rowidx]; r1 = row_edges[rowidx + 1]
    cv = (Y - r0) / np.maximum(r1 - r0, 1.0)
    pane = 1.06 - 0.16 * cu - 0.10 * cv
    g_rgb = g_rgb * pane[..., None]

    # cam dokusu: ince kum deseni + dikey akma + ışık zarfı (üst-orta parlak, alt köşeler koyu)
    tex_n = 0.93 + 0.15 * fbm(X * 0.075, Y * 0.075, seed + 71, 4)
    streak = 0.94 + 0.12 * value_noise(X * 0.11, Y * 0.010, seed + 83)
    env = 0.86 + 0.24 * np.exp(-((X - CX) / 200.0) ** 2 - ((Y - 200.0) / 340.0) ** 2)
    g_rgb = g_rgb * (tex_n * streak * env)[..., None]
    d_glass_edge = np.maximum(np.maximum(d_gR, d_gL), d_qi)      # cam içinde pozitif
    # taşa bitişik cam kenarı gölgesi: pencere duvara *gömülü* okunur (cam kenarı 12 px içeride koyulaşır)
    recess = 0.62 + 0.38 * np.clip(d_glass_edge / 13.0, 0, 1) ** 0.8
    g_rgb = g_rgb * recess[..., None]
    gl = luma(g_rgb)
    over = gl > GLASS_PEAK
    g_rgb[over] *= (GLASS_PEAK / gl[over])[..., None]

    # ── Kurşun çizgiler (cames) ─────────────────────────────────────────────────────────────
    LEAD_W = 2.3
    d_came = np.full((H, W), 1e9)
    for k in range(1, ncol):
        wob = 1.1 * np.sin(Y * 0.043 + k * 2.1 + seed)
        d_came = np.minimum(d_came, np.abs(U - col_edges[k] - wob))
    for r in range(1, nrow):
        wob = 1.1 * np.sin(X * 0.037 + r * 1.7 + seed * 0.5)
        d_came = np.minimum(d_came, np.abs(Y - row_edges[r] - wob))
    lead_grid = np.clip((LEAD_W - d_came) / 1.2 + 0.5, 0, 1)
    # cam kenarına bitişik kenar kurşunu (taşa oturan çerçeve camesi)
    lead_border = np.clip((3.4 - d_glass_edge) / 1.3 + 0.5, 0, 1) * (d_glass_edge > -1.0)
    lead = np.maximum(lead_grid, lead_border)

    # ── Gül pencere (dört yapraklı, 4 dilimli) ──────────────────────────────────────────────
    r_q = np.hypot(X - QX, Y - QY)
    ang_q = np.arctan2(Y - QY, X - QX)
    in_q = d_qi > -1.0
    # dilimler: çapraz cames (|dx|=|dy|) → 4 üçgen dilim
    diag = np.abs(np.abs(X - QX) - np.abs(Y - QY)) / 1.4142
    q_lead = np.maximum(np.clip((LEAD_W - diag) / 1.2 + 0.5, 0, 1), lead_border)
    # yaprak başına renk: 4 lob (sağ, sol, alt, üst)
    lobe_col = np.zeros((H, W, 3))
    for li, (ox, oy) in enumerate(((QD, 0), (-QD, 0), (0, QD), (0, -QD))):
        m = (np.hypot(X - (QX + ox), Y - (QY + oy)) < QRO + 1.0)
        c = 0.30 * pal[len(pal) // 2] + 0.70 * acc[li % 2]
        if li >= 2:
            c = 0.55 * c + 0.45 * pal[-1]
        lobe_col[m] = c
    q_bright = (0.92 + 0.16 * fbm(X * 0.09, Y * 0.09, seed + 97, 3)) * (1.05 - 0.25 * (r_q / (QRO + QD)) ** 2)
    q_rgb = lobe_col * q_bright[..., None]
    ql = luma(q_rgb)
    qover = ql > GLASS_PEAK
    q_rgb[qover] *= (GLASS_PEAK / ql[qover])[..., None]
    # gül pencere camını ana ızgaranın üstüne yaz (kurşun dahil)
    q_in_cov = np.clip(d_qi / 1.3 + 0.5, 0, 1)
    g_rgb = g_rgb * (1.0 - q_in_cov[..., None]) + (q_rgb * (1.0 - q_lead[..., None]) + hexrgb("#17130F") * q_lead[..., None]) * q_in_cov[..., None]
    lead = np.maximum(lead * (1.0 - q_in_cov), q_lead * q_in_cov)

    lead_rgb = hexrgb("#16120E")
    glass_rgb = g_rgb * (1.0 - lead[..., None]) + lead_rgb * lead[..., None]
    glass_a = GLASS_ALPHA + (1.0 - GLASS_ALPHA) * lead

    # ── Birleştir (düz alfa) ────────────────────────────────────────────────────────────────
    a = stone_cov + glass_a * cov_glass * (1.0 - stone_cov)
    rgb = np.zeros((H, W, 3))
    den = np.maximum(a, 1e-5)
    rgb = (stone_rgb * stone_cov[..., None] + glass_rgb * (glass_a * cov_glass * (1.0 - stone_cov))[..., None]) / den[..., None]
    # denizlik en üstte
    a2 = cov_sill + a * (1.0 - cov_sill)
    rgb = (sill_rgb * cov_sill[..., None] + rgb * (a * (1.0 - cov_sill))[..., None]) / np.maximum(a2, 1e-5)[..., None]
    a = a2
    # tamamen saydam piksellerde RGB = taş tonu (mip/bilinear kenar halkası siyah olmasın)
    rgb[a < 1e-4] = stone_tint * 0.85
    rgb = np.clip(rgb, 0, 1)
    return rgb, np.clip(a, 0, 1)


# ── A-04: yumuşak alfa alev ─────────────────────────────────────────────────────────────────
def make_flame(FW=192, FH=256, seed=23):
    x = (np.arange(FW, dtype=np.float64) + 0.5) / FW * 2.0 - 1.0
    y = (np.arange(FH, dtype=np.float64) + 0.5) / FH
    X, Y = np.meshgrid(x, y)
    v = 1.0 - Y                                   # 0 taban → 1 tepe
    VB = 0.30
    WB = 0.76
    w = np.where(v < VB, WB * np.sqrt(np.clip(1.0 - ((VB - v) / VB) ** 2, 0, 1)),
                 WB * np.clip((1.0 - v) / (1.0 - VB), 0, 1) ** 0.74)
    w = np.maximum(w, 1e-3)
    xs = 0.10 * np.sin(v * 3.3 + 0.5) * v ** 1.3 + 0.04 * np.sin(v * 8.0 + 1.1) * v ** 2
    r = np.abs(X - xs) / w
    n1 = fbm(X * 2.4 + 5.1, v * 3.2, seed, 4) - 0.5
    n2 = fbm(X * 5.5 + 1.7, v * 2.2, seed + 9, 3) - 0.5
    rw = r + (0.70 * n1 + 0.30 * n2) * (0.24 + 0.86 * v)
    # tepe dilcikleri: üst yarıda ince dikey yarıklar (alev çatallanır)
    tongue = 0.88 + 0.12 * np.sin((X - xs) * 15.0 + 2.6 * n2 + v * 3.0)
    body = np.clip((1.0 - rw) / 0.38, 0, 1)
    body = body * (1.0 - (1.0 - np.clip(tongue, 0, 1)) * np.clip((v - 0.45) / 0.35, 0, 1))
    body = body * body * (3 - 2 * body)
    t = np.clip(1.0 - rw, 0, 1)                    # sıcaklık: 1 çekirdek → 0 kenar
    # renk rampası
    stops = [(0.00, (0.72, 0.16, 0.03)), (0.30, (1.00, 0.46, 0.10)), (0.58, (1.00, 0.74, 0.30)),
             (0.82, (1.00, 0.90, 0.58)), (1.00, (1.00, 0.97, 0.86))]
    col = np.zeros((FH, FW, 3))
    for i in range(len(stops) - 1):
        t0, c0 = stops[i]
        t1, c1 = stops[i + 1]
        m = (t >= t0) & (t <= t1)
        f = ((t - t0) / (t1 - t0))[..., None]
        col = np.where(m[..., None], np.array(c0) * (1 - f) + np.array(c1) * f, col)
    col = np.where((t < 0)[..., None], np.array(stops[0][1]), col)
    # alfa: gövde + sıcaklık yoğunluğu; dört kenarda sıfıra iner
    a = body * (0.42 + 0.58 * t ** 0.8)
    a *= np.clip(v / 0.07, 0, 1) * np.clip((1.0 - v) / 0.10, 0, 1)
    a *= np.clip((1.0 - np.abs(X)) / 0.08, 0, 1)
    a = np.clip(a * 1.12, 0, 0.97)
    a[0, :] = 0; a[-1, :] = 0; a[:, 0] = 0; a[:, -1] = 0
    return np.clip(col, 0, 1), a


# ── Kayıt + .meta ───────────────────────────────────────────────────────────────────────────
def guid_for(name):
    return hashlib.md5(("hexwrath-light-" + name).encode()).hexdigest()


def write_meta(png_path, maxsize=1024):
    name = os.path.basename(png_path)
    txt = f"""fileFormatVersion: 2
guid: {guid_for(name)}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: {maxsize}
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 0
    wrapV: 0
    wrapW: 0
  nPOTScale: 1
  lightmap: 0
  compressionQuality: 50
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationMethod: 0
  spriteTessellationDetail: -1
  spriteGeometrySubdivision: -1
  textureType: 0
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: {maxsize}
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: 
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
    with open(png_path + ".meta", "w", newline="\n") as f:
        f.write(txt)


def save_rgba(rgb, a, path):
    h, w = a.shape
    arr = np.zeros((h, w, 4), dtype=np.uint8)
    arr[..., 0:3] = (np.clip(rgb, 0, 1) * 255.0 + 0.5).astype(np.uint8)
    arr[..., 3] = (np.clip(a, 0, 1) * 255.0 + 0.5).astype(np.uint8)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    Image.fromarray(arr, "RGBA").save(path, optimize=True)


# ── Önizleme + ölçüm ────────────────────────────────────────────────────────────────────────
def srgb_to_lin(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def lin_to_srgb(c):
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.clip(c, 0, None) ** (1 / 2.4) - 0.055)


def post_estimate(rgb, exposure=0.90, contrast=1.14):
    """Kaba URP ColorAdjustments tahmini: lineer × pozlama, log kontrast, sRGB. (LUT hesaba katılmaz.)"""
    lin = srgb_to_lin(rgb) * exposure
    lg = np.log2(np.clip(lin, 1e-5, None)) * contrast
    return np.clip(lin_to_srgb(2.0 ** lg), 0, 1)


def preview_wall(h, w, seed=3):
    yy, xx = np.meshgrid(np.arange(h, dtype=np.float64), np.arange(w, dtype=np.float64), indexing="ij")
    n = fbm(xx * 0.012, yy * 0.012, seed, 4)
    base = hexrgb("#3A322A")
    return base[None, None, :] * (0.55 + 0.9 * n[..., None])


def _load_rgba(path, size):
    im = Image.open(path).convert("RGBA").resize(size, Image.LANCZOS)
    a = np.asarray(im, dtype=np.float64) / 255.0
    return a[..., :3], a[..., 3]


def flame_context_preview(frgb, fa):
    """A-04 bağlam mock'u: karanlık taş duvar önünde hale + iki çapraz alev kuadı (45° bakış), lineer ekleme → post tahmini.
    Kuadlar sabit yönlü (billboard değil): 45°'den bakınca ikisi de cos45 genişlikte görünür, eklemeli toplanır."""
    PPM = 230.0
    PW, PH = 460, 620
    halo_path = os.path.join(LIGHT_DIR, "halo_soft.png")
    have_halo = os.path.exists(halo_path)
    # (ad, w, h, hale boyu, hale alfa, renk, gain)
    srcs = [
        ("ocak 0,64x1,15", 0.64, 1.15, 1.9, 0.56, hexrgb("#FF8C42"), 1.18),
        ("meşale 0,30x0,62", 0.30, 0.62, 0.9, 0.46, hexrgb("#FFC38A"), 1.18),
        ("şamdan 0,055x0,105", 0.055, 0.105, 0.34, 0.46, hexrgb("#FFD9A0"), 0.95),
    ]
    panels = []
    for si, (nm, fw, fh, hs, ha, tint, gain) in enumerate(srcs):
        wall = srgb_to_lin(np.clip(preview_wall(PH, PW, 5 + si) * 0.42, 0, 1))   # loş taş duvar (lineer)
        add = np.zeros((PH, PW, 3))
        cy = PH - 40.0   # kaynak tabanı (alevin oturduğu kase ağzı)
        cx = PW * 0.5
        if have_halo:
            hr, hal = _load_rgba(halo_path, (int(hs * PPM), int(hs * PPM)))
            hh, hw = hal.shape
            y0 = int(cy - hh * 0.62); x0 = int(cx - hw * 0.5)
            ys0, xs0 = max(0, y0), max(0, x0); ys1, xs1 = min(PH, y0 + hh), min(PW, x0 + hw)
            if ys1 > ys0 and xs1 > xs0:
                add[ys0:ys1, xs0:xs1] += (srgb_to_lin(hr[y0 - ys0:ys1 - ys0, x0 - xs0:xs1 - xs0])
                                          * hal[y0 - ys0:ys1 - ys0, x0 - xs0:xs1 - xs0, None] * ha * tint * 0.55)
        for k in range(2):   # iki çapraz kuad aynı dikey eksende; 45° bakışta her biri cos45 genişlikte, eklemeli toplanır
            wpx = max(2, int(fw * 0.707 * PPM)); hpx = max(2, int(fh * PPM))
            fr, fal = _load_rgba(os.path.join(LIGHT_DIR, "flame_soft.png"), (wpx, hpx))
            y0 = int(cy - hpx); x0 = int(cx - wpx * 0.5)
            ys0, xs0 = max(0, y0), max(0, x0); ys1, xs1 = min(PH, y0 + hpx), min(PW, x0 + wpx)
            if ys1 > ys0 and xs1 > xs0:
                add[ys0:ys1, xs0:xs1] += (srgb_to_lin(fr[y0 - ys0:ys1 - ys0, x0 - xs0:xs1 - xs0])
                                          * fal[y0 - ys0:ys1 - ys0, x0 - xs0:xs1 - xs0, None] * tint * gain)
        # kaba bloom: parlak kısmın bulanık hali eklenir
        if have_blur():
            b = gaussian_blur(add, 14)
            add = add + np.clip(b - 0.85, 0, None) * 0.55
        lin = wall + add
        srgb = np.clip(lin_to_srgb(lin), 0, 1)
        out = post_estimate(srgb)
        panels.append(Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8), "RGB"))
    sheet = Image.new("RGB", (PW * len(panels), PH), (0, 0, 0))
    for i, p in enumerate(panels):
        sheet.paste(p, (i * PW, 0))
    return sheet


def have_blur():
    try:
        from scipy.ndimage import gaussian_filter  # noqa: F401
        return True
    except Exception:
        return False


def gaussian_blur(arr, sigma):
    from scipy.ndimage import gaussian_filter
    return gaussian_filter(arr, sigma=(sigma, sigma, 0))


def main():
    os.makedirs(LIGHT_DIR, exist_ok=True)
    os.makedirs(PREV_DIR, exist_ok=True)
    print("== A-02: vitrail_lancet_<biyom>.png ==")
    tiles = []
    for i, b in enumerate(BIOMES):
        rgb, a = make_lancet(b, seed=7 + i * 11)
        p = os.path.join(LIGHT_DIR, "vitrail_lancet_%s.png" % b)
        save_rgba(rgb, a, p)
        write_meta(p, maxsize=1024)
        # ölçüm: cam pikselleri (a>0.5 & luma>0.2)
        gl = luma(rgb)
        m = (a > 0.5) & (gl > 0.22)
        st = (a > 0.5) & (gl <= 0.22)
        est = post_estimate(rgb)
        el = luma(est)
        q = np.percentile(el[m], [50, 90, 99, 99.8, 100])
        print("  %-13s cam p50 %.0f p90 %.0f p99 %.0f p99.8 %.0f max %.0f | taş/kurşun ort %.0f | post>220: %%%0.3f | cam alanı %%%.1f"
              % (b, q[0] * 255, q[1] * 255, q[2] * 255, q[3] * 255, q[4] * 255, gl[st].mean() * 255,
                 (el > 220 / 255.0).mean() * 100, m.mean() * 100))
        wall = preview_wall(H, W)
        comp = rgb * a[..., None] + wall * (1 - a[..., None])
        # sağ yarı: tahmini post
        comp2 = np.concatenate([comp, post_estimate(comp)], axis=1)
        tiles.append(Image.fromarray((np.clip(comp2, 0, 1) * 255).astype(np.uint8), "RGB"))
    # kontak sayfası: 6 biyom, her karo 1024x768 → 3x2
    tw, th = tiles[0].size
    sheet = Image.new("RGB", (tw * 3, th * 2), (0, 0, 0))
    for i, t in enumerate(tiles):
        sheet.paste(t, ((i % 3) * tw, (i // 3) * th))
    sheet = sheet.resize((tw * 3 // 2, th * 2 // 2), Image.LANCZOS)
    sp = os.path.join(PREV_DIR, "wave33_vitray_kontak.png")
    sheet.save(sp, optimize=True)
    print("  önizleme:", sp, sheet.size)

    print("== A-04: flame_soft.png ==")
    frgb, fa = make_flame()
    fp = os.path.join(LIGHT_DIR, "flame_soft.png")
    save_rgba(frgb, fa, fp)
    write_meta(fp, maxsize=256)
    print("  boyut", frgb.shape, "alfa max %.2f ortalama %.3f" % (fa.max(), fa.mean()),
          "kenar alfa max %.3f" % max(fa[0].max(), fa[-1].max(), fa[:, 0].max(), fa[:, -1].max()),
          "RGB tepe (sRGB) %s" % np.round(frgb[fa > 0.9].max(0) * 255).astype(int))
    # önizleme: siyah zemin üzerinde eklemeli (RGB*alfa) + 2 kuad çapraz görünüm
    add = frgb * fa[..., None]
    bg = np.zeros_like(add) + 0.02
    prev = np.clip(bg + add, 0, 1)
    prev2 = np.clip(bg + add * 1.25, 0, 1)      # HDR 1,25 kazanç sonrası
    side = np.concatenate([prev, prev2], axis=1)
    ip = os.path.join(PREV_DIR, "wave33_alev.png")
    Image.fromarray((side * 255).astype(np.uint8), "RGB").save(ip, optimize=True)
    print("  önizleme:", ip)
    cp = os.path.join(PREV_DIR, "wave33_alev_kontak.png")
    flame_context_preview(frgb, fa).save(cp, optimize=True)
    print("  önizleme:", cp)


if __name__ == "__main__":
    main()
