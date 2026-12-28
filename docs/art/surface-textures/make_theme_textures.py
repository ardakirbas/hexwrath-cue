"""Hexwrath — tema duvar/zemin dokuları (T1/T2) + normal haritaları + grunge katmanı.

Kullanım:
    python3 make_theme_textures.py <out_themes_klasörü> [unity_themes_klasörü] [--only cathedral] [--preview dosya.png] [--unity-albedo]
    (unity_themes_klasörü verilirse oraya yalnız *_n.png + .meta ve grunge_blend.png yazılır; albedo için --unity-albedo)

Üretir (her tema için, 6 tema × 2 yüzey = 12 albedo + 12 normal):
    <id>_wall.png, <id>_wall_n.png, <id>_floor.png, <id>_floor_n.png   (1024², tileable)
    grunge_blend.png                                                  (1024², tileable gri, tek kanal)
Albedo: stilize boyanmış taş (büyük bloklar → düşük tekrar), fırça/grunge/çatlak/kenar aşınması;
luminans histogramı hedefe eşlenir (p5≈62, medyan≈100, p95≈172; sRGB 0–255).
Normal: yükseklikten periyodik Sobel; OpenGL/Unity kuralı (yeşil = +Y yukarı), sRGB kapalı.
Biçim: albedo RGB (sRGB), normal RGB (lineer). Renk tonu biyoma göre korunur.

Not: make_textures.py (el/silah/düşman yüzeyleri) ayrı kalır; bu betik yalnız dünya temaları içindir.
"""
import sys, os, time, uuid, shutil
import numpy as np
from PIL import Image

N = 1024
TARGET_Q = [1, 5, 25, 50, 75, 95, 99]
TARGET_V = [40, 62, 86, 100, 116, 172, 202]   # hedef luminans kantilleri (sRGB 0–255)

# id, duvar tint, zemin tint, aksan (kor/yosun/kül/pas), tohum
# Renk tonları docs/art/ziggurat2-target.md "Altı mevcut biyom için önerilen palet" hâkim/aksan sRGB
# örneklerinden alınır (zemin, duvarın ~%5 koyu ve hafif kaymış hâli). Luminans match_luma ile hedefe eşlenir.
THEMES = [
    dict(id='cathedral',     wall=(112, 98, 102),  floor=(106, 94, 96),   accent=(223, 139, 73),  seed=101),  # #706266 kül taşı / #DF8B49 kor
    dict(id='crypt',         wall=(110, 88, 90),   floor=(104, 84, 86),   accent=(209, 122, 85),  seed=202),  # #6E5759 paslı kül / #D17A55 kor
    dict(id='belltower',     wall=(90, 107, 132),  floor=(84, 100, 124),  accent=(221, 153, 91),  seed=303),  # #596A83 arduvaz buz / #DD995B sıcak ocak
    dict(id='bonebridges',   wall=(128, 118, 106), floor=(122, 112, 100), accent=(183, 137, 84),  seed=404),  # #80766A soluk taş-kemik / #B78954 altın
    dict(id='acidpit',       wall=(90, 101, 77),   floor=(85, 96, 74),    accent=(168, 213, 74),  seed=505),  # #59644C zeytin / #A8D54A asit yeşili
    dict(id='timefracture',  wall=(100, 91, 116),  floor=(95, 86, 110),   accent=(196, 156, 222), seed=606),  # #635A73 mor-gri / #C49CDE soluk mor
]

# ---------------------------------------------------------------- gürültü (tileable)
def _fade(t):
    return t * t * (3 - 2 * t)

def pnoise(n, freq, seed, octaves=4, persistence=0.5):
    """Periyodik değer gürültüsü, 0..1."""
    rng = np.random.default_rng(seed)
    out = np.zeros((n, n), np.float32); amp = 1.0; tot = 0.0
    f = max(2, int(freq))
    for _ in range(octaves):
        grid = rng.random((f, f)).astype(np.float32)
        xs = np.linspace(0, f, n, endpoint=False)
        x0 = np.floor(xs).astype(int) % f; x1 = (x0 + 1) % f
        tx = _fade(xs - np.floor(xs)).astype(np.float32)
        a = grid[x0][:, x0] * (1 - tx)[None, :] + grid[x0][:, x1] * tx[None, :]
        b = grid[x1][:, x0] * (1 - tx)[None, :] + grid[x1][:, x1] * tx[None, :]
        out += (a * (1 - tx)[:, None] + b * tx[:, None]) * amp; tot += amp
        amp *= persistence; f *= 2
        if f > n // 2: break
    return out / tot

def pnoise_aniso(n, fx, fy, seed, octaves=3, persistence=0.55):
    """Yönlü periyodik gürültü (fx, fy tam sayı)."""
    rng = np.random.default_rng(seed)
    out = np.zeros((n, n), np.float32); amp = 1.0; tot = 0.0
    for _ in range(octaves):
        g = rng.random((max(2, fy), max(2, fx))).astype(np.float32)
        xs = np.linspace(0, fx, n, endpoint=False); ys = np.linspace(0, fy, n, endpoint=False)
        x0 = np.floor(xs).astype(int) % fx; x1 = (x0 + 1) % fx; tx = _fade(xs - np.floor(xs)).astype(np.float32)
        y0 = np.floor(ys).astype(int) % fy; y1 = (y0 + 1) % fy; ty = _fade(ys - np.floor(ys)).astype(np.float32)
        a = g[y0][:, x0] * (1 - tx)[None, :] + g[y0][:, x1] * tx[None, :]
        b = g[y1][:, x0] * (1 - tx)[None, :] + g[y1][:, x1] * tx[None, :]
        out += (a * (1 - ty)[:, None] + b * ty[:, None]) * amp; tot += amp
        amp *= persistence; fx *= 2; fy *= 2
        if fx > n // 2: break
    return out / tot

def warp(field, n, freq, seed, amount):
    """Periyodik alanı başka bir periyodik gürültüyle kaydır (organik kıvrılma)."""
    dx = (pnoise(n, freq, seed, 3) - 0.5) * 2 * amount
    dy = (pnoise(n, freq, seed + 7, 3) - 0.5) * 2 * amount
    ys, xs = np.mgrid[0:n, 0:n].astype(np.float32)
    xi = np.floor(xs + dx).astype(int) % n; yi = np.floor(ys + dy).astype(int) % n
    return field[yi, xi]

def voronoi(n, cells, seed, jitter=0.95):
    """Periyodik voronoi: F1, F2-F1, hücre id (0..1)."""
    rng = np.random.default_rng(seed)
    pts = []
    for cy in range(cells):
        for cx in range(cells):
            pts.append((cx + 0.5 + (rng.random() - 0.5) * jitter, cy + 0.5 + (rng.random() - 0.5) * jitter))
    pts = np.array(pts, dtype=np.float32); cid = rng.random(len(pts)).astype(np.float32)
    ys, xs = np.mgrid[0:n, 0:n].astype(np.float32)
    xs = (xs + 0.5) / n * cells; ys = (ys + 0.5) / n * cells
    f1 = np.full((n, n), 1e9, np.float32); f2 = np.full((n, n), 1e9, np.float32); ident = np.zeros((n, n), np.float32)
    for i, (px, py) in enumerate(pts):
        dx = np.abs(xs - px); dx = np.minimum(dx, cells - dx)
        dy = np.abs(ys - py); dy = np.minimum(dy, cells - dy)
        d = np.sqrt(dx * dx + dy * dy)
        m = d < f1
        f2 = np.where(m, f1, np.minimum(f2, d)); ident = np.where(m, cid[i], ident); f1 = np.where(m, d, f1)
    return f1, f2 - f1, ident

def normalize(v, lo=2, hi=98):
    a, b = np.percentile(v, lo), np.percentile(v, hi)
    return np.clip((v - a) / (b - a + 1e-6), 0, 1)

def cracks(n, freq, seed, width, mask_freq=None, mask_thresh=0.5):
    """Periyodik gürültünün 0.5 izo-çizgisi = ince çatlak ağı; maske ile seyreltilir."""
    f = pnoise(n, freq, seed, 3, 0.55)
    f = warp(f, n, max(2, freq // 2), seed + 3, n / max(2, freq) * 0.9)
    c = np.clip(1 - np.abs(f - 0.5) / width, 0, 1)
    c = c * c
    if mask_freq:
        m = normalize(pnoise(n, mask_freq, seed + 11, 3))
        c *= np.clip((m - mask_thresh) / 0.25, 0, 1)
    return c.astype(np.float32)

def fracture(n, cells, seed, width, mask_freq=3, mask_thresh=0.5, jitter=1.0):
    """Kırılma çatlağı: küçük voronoi hücrelerinin kenarları (düz, köşeli çizgiler), maske ile seyreltilir."""
    f1, ed, ident = voronoi(n, cells, seed, jitter)
    ed = warp(ed, n, max(2, cells), seed + 1, 2.2)
    c = np.clip(1 - ed / width, 0, 1) ** 1.4
    m = normalize(pnoise(n, mask_freq, seed + 11, 3))
    c *= smoothstep(mask_thresh, mask_thresh + 0.20, m)
    return c.astype(np.float32)

def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a + 1e-9), 0, 1)
    return t * t * (3 - 2 * t)

def luma(rgb):
    return 0.2126 * rgb[..., 0] + 0.7152 * rgb[..., 1] + 0.0722 * rgb[..., 2]

# ---------------------------------------------------------------- ton hedefleme
def match_luma(rgb, chroma_k=1.0):
    """Luminansı hedef kantillere eşle (monoton parça-parça lineer), chroma'yı koru."""
    L = luma(rgb)
    cur = np.percentile(L, TARGET_Q)
    # kantilleri kesin artan yap
    for i in range(1, len(cur)):
        if cur[i] <= cur[i - 1]: cur[i] = cur[i - 1] + 1e-3
    L2 = np.interp(L, cur, np.array(TARGET_V, np.float32)).astype(np.float32)
    C = rgb - L[..., None]
    out = L2[..., None] + C * chroma_k
    return np.clip(out, 0, 255)

def save_rgb(arr, path, quality_png=True):
    Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), 'RGB').save(path, optimize=True)

# ---------------------------------------------------------------- albedo ortak dili
def paint(seed, tint, accent, kind, bevel, edge_id, mortar_mask, crack, height):
    H = height
    """tint (3,) sRGB 0–255; bevel 0..1 (1 taş içi); edge_id 0..1 blok başına; mortar_mask 0..1 derz."""
    n = N
    rng = np.random.default_rng(seed + 900)
    tintf = np.array(tint, np.float32)
    accf = np.array(accent, np.float32)

    # ── boyama: fırça darbeleri (iki yön), geniş bulut, ince tanecik
    brush_h = normalize(pnoise_aniso(n, 5, 22, seed + 11, 3, 0.55))      # yatay süpürme
    brush_v = normalize(pnoise_aniso(n, 20, 4, seed + 12, 3, 0.55))      # dikey süpürme
    brush = 0.55 * brush_h + 0.45 * brush_v
    brush = normalize(brush, 1, 99)
    cloud = normalize(pnoise(n, 3, seed + 13, 5, 0.58))
    cloud = warp(cloud, n, 4, seed + 14, 26)
    med = normalize(pnoise(n, 12, seed + 15, 4, 0.55))
    fine = pnoise(n, 128, seed + 16, 2, 0.5)

    # grunge: geniş koyu lekeler (ıslaklık / is / yosun gölgesi)
    dark = np.clip((0.47 - cloud) / 0.22, 0, 1)
    dark = warp(dark, n, 5, seed + 17, 18)
    # açık aşınma adacıkları
    light = warp(np.clip((cloud - 0.64) / 0.16, 0, 1), n, 9, seed + 18, 22)

    # ── blok/taş başına ton (edge_id 0..1) ve sıcaklık kayması
    tv = (edge_id - 0.5) * 2.0
    ton = 1.0 + 0.11 * tv
    warm = 1.0 + 0.035 * tv
    cool = 1.0 - 0.035 * tv

    # ── temel taş rengi
    base = tintf[None, None, :] * ton[..., None]
    base[..., 0] *= warm
    base[..., 2] *= cool
    # boyama modülasyonu: fırça ±%13, bulut ±%8, tanecik ±%4
    mod = (1.0 + 0.32 * (brush - 0.5)) * (1.0 + 0.16 * (cloud - 0.5)) * (1.0 + 0.09 * (fine - 0.5))
    alb = base * mod[..., None]
    # grunge koyulaşma ve aşınma açılması
    alb *= (1.0 - 0.28 * dark)[..., None]
    alb = alb * (1.0 - 0.11 * light[..., None]) + np.minimum(base * 1.20, 250.0) * (0.11 * light[..., None])
    # boyanmış ışık: yükseklik alanının sol-üst yönlü türevi (fırça vurgusu / gölge)
    from scipy.ndimage import gaussian_filter as _gf
    Hs = _gf(H.astype(np.float32), sigma=1.2, mode='wrap')
    gx = (np.roll(Hs, -1, 1) - np.roll(Hs, 1, 1)) * 0.5
    gy = (np.roll(Hs, -1, 0) - np.roll(Hs, 1, 0)) * 0.5
    lit = np.clip((-gx * 0.55 - gy * 0.85) * 9.0, -1.0, 1.0)
    alb = alb * (1.0 + 0.16 * lit)[..., None]

    # ── kenar aşınması: bevel şeridinde açık, hemen içinde ince gölge
    rim = np.clip(1.0 - np.abs(bevel - 0.35) / 0.28, 0, 1) ** 1.6
    alb *= (1.0 + 0.20 * rim)[..., None]
    # kenar altı hafif koyu çizgi (bevel'in hemen dışı)
    under = np.clip(1.0 - np.abs(bevel - 0.06) / 0.08, 0, 1)
    alb *= (1.0 - 0.16 * under)[..., None]

    # ── çatlaklar: koyu çizgi + hafif açık kenar
    if crack is not None:
        alb *= (1.0 - 0.62 * crack)[..., None]

    # ── derz / harç: koyu, kirli, ince aksan (yosun/kor/kül) birikintisi
    m = mortar_mask
    mortar_col = tintf * 0.44 + np.array([10, 8, 9], np.float32)
    mortar_col = mortar_col[None, None, :] * (0.80 + 0.40 * med)[..., None] * (0.90 + 0.20 * fine)[..., None]
    alb = alb * (1.0 - m[..., None]) + mortar_col * m[..., None]
    # derz kenarına aksan sızması (yosun/kor): m kenarları
    seep = np.clip(1.0 - np.abs(m - 0.5) / 0.25, 0, 1) * np.clip((cloud - 0.50) / 0.20, 0, 1)
    alb = alb * (1.0 - 0.22 * seep[..., None]) + (accf[None, None, :] * 0.72) * (0.22 * seep[..., None])
    # geniş aksan yıkaması (çok düşük oran)
    wash = np.clip((cloud - 0.70) / 0.12, 0, 1) * (0.10 if kind == 'wall' else 0.13)
    alb = alb * (1.0 - wash[..., None]) + (accf[None, None, :] * 0.85) * wash[..., None]

    return alb.astype(np.float32)

# ---------------------------------------------------------------- duvar: büyük blok sıraları
def make_wall(theme):
    n = N; seed = theme['seed']; rng = np.random.default_rng(seed)
    rows = 5
    heights = [n // rows] * rows
    for i in range(n - sum(heights)): heights[i] += 1
    chip = (pnoise(n, 28, seed + 5, 3, 0.55) - 0.5) * 15.0
    hfield = np.full((n, n), 0.10, np.float32)
    bevel = np.zeros((n, n), np.float32)
    edge_id = np.zeros((n, n), np.float32)
    mortar = np.ones((n, n), np.float32)
    y0 = 0
    for r in range(rows):
        h = heights[r]
        k = int(rng.integers(4, 6))
        ws = rng.integers(170, 320, size=k).astype(np.float32)
        ws = ws / ws.sum() * n
        ws = np.floor(ws).astype(int); ws[-1] += n - int(ws.sum())
        off = int(rng.integers(0, n))
        x = off
        for w in ws:
            sy = (np.arange(y0, y0 + h)) % n
            sx = (np.arange(x, x + w)) % n
            iy = np.ix_(sy, sx)
            ly = (np.arange(h, dtype=np.float32) + 0.5)[:, None]
            lx = (np.arange(w, dtype=np.float32) + 0.5)[None, :]
            d = np.minimum(np.minimum(lx, w - lx), np.minimum(ly, h - ly))
            d = d + chip[iy]
            b = smoothstep(1.5, 17.0, d)
            bh = 0.70 + rng.uniform(-0.08, 0.08)
            hfield[iy] = 0.10 + (bh - 0.10) * (b ** 0.5)
            bevel[iy] = np.maximum(bevel[iy], b)
            edge_id[iy] = rng.random()
            mortar[iy] = np.minimum(mortar[iy], 1.0 - np.clip(b * 1.8, 0, 1))
            x += w
        y0 += h

    # yüzey pürüzü + çatlaklar
    surf = 0.050 * (pnoise(n, 14, seed + 21, 4, 0.55) - 0.5) + 0.022 * (pnoise(n, 64, seed + 22, 2, 0.5) - 0.5)
    crack = fracture(n, 9, seed + 23, 0.030, mask_freq=3, mask_thresh=0.52)
    # ikinci, daha geniş tek tük yarık
    crack2 = fracture(n, 6, seed + 24, 0.045, mask_freq=2, mask_thresh=0.64)
    H = hfield + surf * (0.35 + 0.65 * bevel) - 0.085 * crack * bevel - 0.06 * crack2 * bevel
    H = np.clip(H, 0, 1.2)

    alb = paint(seed, theme['wall'], theme['accent'], 'wall', bevel, edge_id, mortar, np.maximum(crack, crack2 * 0.8), H)
    return alb, H

# ---------------------------------------------------------------- zemin: düzensiz kaldırım taşları
def make_floor(theme):
    n = N; seed = theme['seed'] + 50
    f1, ed, ident = voronoi(n, 5, seed, 0.95)
    ed = warp(ed, n, 9, seed + 1, 7.0)                      # organik derz
    ed = warp(ed, n, 20, seed + 2, 2.2)
    bevel = smoothstep(0.020, 0.105, ed)
    mortar = 1.0 - smoothstep(0.018, 0.060, ed)
    # taş yükseklikleri (hücre başına) + yüzey pürüzü + çatlak
    hstone = 0.62 + 0.20 * (ident - 0.5) * 2.0
    surf = 0.050 * (pnoise(n, 12, seed + 31, 4, 0.55) - 0.5) + 0.022 * (pnoise(n, 56, seed + 32, 2, 0.5) - 0.5)
    crack = fracture(n, 11, seed + 33, 0.030, mask_freq=3, mask_thresh=0.55)
    crack2 = fracture(n, 7, seed + 34, 0.045, mask_freq=2, mask_thresh=0.66)
    H = 0.10 + (hstone - 0.10) * (bevel ** 0.5) + surf * (0.35 + 0.65 * bevel) - 0.07 * crack * bevel - 0.05 * crack2 * bevel
    H = np.clip(H, 0, 1.2)
    alb = paint(seed, theme['floor'], theme['accent'], 'floor', bevel, ident, mortar, np.maximum(crack, crack2 * 0.8), H)
    return alb, H

# ---------------------------------------------------------------- normal haritası (OpenGL / Unity, +Y yukarı)
def normal_map(H, strength=13.0):
    # hafif yumuşatma (ince gürültünün türevini sakinleştir) — periyodik Gaussian
    from scipy.ndimage import gaussian_filter
    Hs = gaussian_filter(H.astype(np.float32), sigma=0.75, mode='wrap')
    gx = ((np.roll(Hs, -1, 1) - np.roll(Hs, 1, 1)) * 0.5)     # d/dcol
    gy = ((np.roll(Hs, -1, 0) - np.roll(Hs, 1, 0)) * 0.5)     # d/drow (satır aşağı = +)
    nx = -gx * strength
    ny = gy * strength                                         # görüntüde satır aşağı; +Y yukarı → tepe kuzeye bakar (+ny)
    nz = np.ones_like(nx)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    nx /= ln; ny /= ln; nz /= ln
    rgb = np.stack([nx * 0.5 + 0.5, ny * 0.5 + 0.5, nz * 0.5 + 0.5], -1)
    return np.clip(rgb * 255.0, 0, 255)

# ---------------------------------------------------------------- grunge katmanı (tek tileable)
def make_grunge():
    """Ziggurat usulü grunge blend için tek gri katman: 0.5 = nötr, <0.5 koyu kir, >0.5 açık aşınma.
    Shader: albedo *= lerp(1, grunge*2, strength) gibi; dünya-uzayı UV (iki eksen farklı ölçek) önerilir."""
    n = N; s = 700
    big = normalize(pnoise(n, 3, s, 5, 0.6)); big = warp(big, n, 5, s + 1, 30)
    med = normalize(pnoise(n, 9, s + 2, 4, 0.55)); med = warp(med, n, 14, s + 3, 10)
    streak = normalize(pnoise_aniso(n, 4, 30, s + 4, 3, 0.55))
    fine = pnoise(n, 96, s + 5, 2, 0.5)
    g = 0.5 + 0.42 * (big - 0.5) + 0.26 * (med - 0.5) + 0.14 * (streak - 0.5) + 0.06 * (fine - 0.5)
    g = np.clip(g, 0, 1)
    # ortalama 0.5'e hizala
    g = np.clip(g - (g.mean() - 0.5), 0, 1)
    return g

# ---------------------------------------------------------------- meta şablonları
def write_normal_meta(path, template_meta):
    if os.path.exists(path):
        return
    txt = open(template_meta, 'r', encoding='utf-8').read()
    txt = txt.replace(txt.split('\n')[1], 'guid: ' + uuid.uuid4().hex, 1)
    txt = txt.replace('    sRGBTexture: 1\n', '    sRGBTexture: 0\n', 1)
    txt = txt.replace('  textureType: 0\n', '  textureType: 1\n', 1)
    txt = txt.replace('    aniso: 1\n', '    aniso: 4\n', 1)
    open(path, 'w', encoding='utf-8').write(txt)

def write_plain_meta(path, template_meta):
    if os.path.exists(path):
        return
    txt = open(template_meta, 'r', encoding='utf-8').read()
    txt = txt.replace(txt.split('\n')[1], 'guid: ' + uuid.uuid4().hex, 1)
    open(path, 'w', encoding='utf-8').write(txt)

# ---------------------------------------------------------------- önizleme
def lit(rgb, nm, light=(-0.42, 0.52, 0.74)):
    """Basit Lambert: albedo × (ortam + N·L). Normal OpenGL (+Y yukarı) → görüntü satırı aşağı olduğundan Y ters."""
    L = np.array(light, np.float32); L /= np.linalg.norm(L)
    nx = nm[..., 0] / 127.5 - 1.0; ny = nm[..., 1] / 127.5 - 1.0; nz = nm[..., 2] / 127.5 - 1.0
    # görüntü uzayı: x sağ, y aşağı → ışığın y bileşenini ters çevir
    d = np.clip(nx * L[0] - ny * L[1] + nz * L[2], 0, 1)
    out = rgb * (0.30 + 1.05 * d)[..., None]
    return np.clip(out, 0, 255)

def contact(out_dir, dst, results):
    """6 tema sütunu × 4 satır: duvar albedo, duvar lit, zemin albedo, zemin lit (+ normal küçük şerit)."""
    cell = 256; pad = 6
    W = 6 * (cell + pad) + pad; H = 4 * (cell + pad) + pad
    im = Image.new('RGB', (W, H), (11, 9, 14))
    for i, r in enumerate(results):
        for j, (key, arr) in enumerate([('wall', r['wall']), ('wall_lit', r['wall_lit']), ('floor', r['floor']), ('floor_lit', r['floor_lit'])]):
            t = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), 'RGB').resize((cell, cell), Image.LANCZOS)
            im.paste(t, (pad + i * (cell + pad), pad + j * (cell + pad)))
    im.save(dst, optimize=True)

def main():
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    out_dir = args[0] if len(args) > 0 else 'out/themes'
    unity_dir = args[1] if len(args) > 1 else None
    only = None; preview = None
    unity_albedo = '--unity-albedo' in sys.argv
    for i, a in enumerate(sys.argv):
        if a == '--only' and i + 1 < len(sys.argv): only = sys.argv[i + 1]
        if a == '--preview' and i + 1 < len(sys.argv): preview = sys.argv[i + 1]
    os.makedirs(out_dir, exist_ok=True)
    template = None
    if unity_dir:
        os.makedirs(unity_dir, exist_ok=True)
        template = os.path.join(unity_dir, 'cathedral_wall.png.meta')
        if not os.path.exists(template): template = None

    results = []
    t0 = time.time()
    for th in THEMES:
        if only and th['id'] != only: continue
        for kind, fn in (('wall', make_wall), ('floor', make_floor)):
            alb, H = fn(th)
            alb = match_luma(alb, 1.0)
            nm = normal_map(H)
            name = f"{th['id']}_{kind}"
            save_rgb(alb, os.path.join(out_dir, name + '.png'))
            save_rgb(nm, os.path.join(out_dir, name + '_n.png'))
            if unity_dir:
                # Unity klasöründeki mevcut albedoların üzerine YAZILMAZ (Ordis: "üzerine yazma; _n.png ekle").
                # Yeni albedoyu Unity'ye kurmak isteyen --unity-albedo bayrağını verir.
                if unity_albedo:
                    save_rgb(alb, os.path.join(unity_dir, name + '.png'))
                save_rgb(nm, os.path.join(unity_dir, name + '_n.png'))
                if template:
                    write_normal_meta(os.path.join(unity_dir, name + '_n.png.meta'), template)
            results.append(dict(id=th['id'], kind=kind, alb=alb, nm=nm))
            print(f"  {name}: {time.time()-t0:.1f}s", flush=True)
    # grunge
    if not only:
        g = make_grunge()
        g8 = (g * 255).astype(np.uint8)
        Image.fromarray(g8, 'L').save(os.path.join(out_dir, 'grunge_blend.png'), optimize=True)
        if unity_dir:
            Image.fromarray(g8, 'L').save(os.path.join(unity_dir, 'grunge_blend.png'), optimize=True)
            if template: write_plain_meta(os.path.join(unity_dir, 'grunge_blend.png.meta'), template)
    if preview and results:
        by = {}
        for r in results: by.setdefault(r['id'], {})[r['kind']] = r
        rows = []
        for th in THEMES:
            if th['id'] not in by: continue
            w = by[th['id']]['wall']; f = by[th['id']]['floor']
            rows.append(dict(wall=w['alb'], wall_lit=lit(w['alb'], w['nm']), floor=f['alb'], floor_lit=lit(f['alb'], f['nm'])))
        contact(out_dir, preview, rows)
    print('done', round(time.time() - t0, 1), 's')

if __name__ == '__main__':
    main()
