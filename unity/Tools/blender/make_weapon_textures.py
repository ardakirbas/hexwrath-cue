#!/usr/bin/env python3
"""Dalga 3 - 6 yeni silah icin 512 px PBR doku setleri.
Cikti: Assets/Resources/Hands/Weapons/wpn_<key>_<slot>_<albedo|normal|orm>.png
ORM: R metalik, G AO, B 0, A smoothness. Dosya boyutu icin kanallar niceleyilir.
Kullanim: python3 make_weapon_textures.py [--preview-only] [--no-save]
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Hands', 'Weapons')
S = 512
BITS = {'albedo': 5, 'normal': 4, 'orm': 4}
NORMAL_SMOOTH = 1.15   # normal hesabindan once yukseklik alanina bulaniklik (gurultu/sikisma)
ALBEDO_SMOOTH = 0.55
ORM_SMOOTH = 0.7

KEYS = ['pala', 'battleaxe', 'spear', 'flail', 'sickle', 'hammer']
SLOTS = ['leather', 'brass', 'steel', 'edge']


def fbm(seed, octaves=((1.0, 0.5), (4.0, 0.3), (16.0, 0.2))):
    out = None
    for i, (sigma, w) in enumerate(octaves):
        r = np.random.default_rng(seed * 131 + i).normal(0, 1, (S, S)).astype(np.float32)
        im = Image.fromarray(np.uint8(np.clip(r * 0.18 + 0.5, 0, 1) * 255), 'L').filter(ImageFilter.GaussianBlur(sigma))
        a = np.asarray(im, np.float32) / 255.0
        a = (a - a.mean()) / (a.std() + 1e-6)
        out = a * w if out is None else out + a * w
    return out / (out.std() + 1e-6)


def blotch(seed, sigma):
    r = np.random.default_rng(seed).normal(0, 1, (S, S)).astype(np.float32)
    im = Image.fromarray(np.uint8(np.clip(r * 0.18 + 0.5, 0, 1) * 255), 'L').filter(ImageFilter.GaussianBlur(sigma))
    a = np.asarray(im, np.float32) / 255.0
    return np.clip((a - a.mean()) / (a.std() + 1e-6), -3, 3) * 0.5 + 0.5


def blur_u(arr, radius):
    """0..1 aralığındaki L ya da RGB diziyi hafifçe bulanıklaştırır (PNG sıkışması + parıltı azaltma)."""
    src = np.asarray(arr)
    if radius <= 0:
        return src.astype(np.float32) / (255.0 if src.dtype == np.uint8 else 1.0)
    a = src.astype(np.float32) / (255.0 if src.dtype == np.uint8 else 1.0)
    mode = 'L' if a.ndim == 2 else ('RGBA' if a.shape[-1] == 4 else 'RGB')
    im = Image.fromarray(np.uint8(np.clip(a, 0, 1) * 255), mode).filter(ImageFilter.GaussianBlur(radius))
    return np.asarray(im, np.float32) / 255.0


def height_to_normal(height, strength):
    h = height.astype(np.float32)
    if NORMAL_SMOOTH > 0:
        lo, hi = float(h.min()), float(h.max())
        rng = max(hi - lo, 1e-6)
        h = blur_u((h - lo) / rng, NORMAL_SMOOTH) * rng + lo
    gy, gx = np.gradient(h)
    nx = -gx * strength
    ny = gy * strength
    nz = np.ones_like(nx)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    return np.stack([nx / ln, ny / ln, nz / ln], -1) * 0.5 + 0.5


def scratches(seed, count, length=(12, 70), width=1, blur=0.4):
    im = Image.new('L', (S, S), 0)
    d = ImageDraw.Draw(im)
    r = np.random.default_rng(seed)
    for _ in range(count):
        x, y = int(r.uniform(0, S)), int(r.uniform(0, S))
        ln = int(r.uniform(*length))
        ang = r.normal(0.0, 0.3) if r.random() < 0.7 else r.uniform(0, np.pi)
        d.line([(x, y), (x + int(np.cos(ang) * ln), y + int(np.sin(ang) * ln))], fill=int(r.uniform(60, 190)), width=width)
    return np.asarray(im.filter(ImageFilter.GaussianBlur(blur)), np.float32) / 255.0


def cracks(seed, count=14, width=1):
    im = Image.new('L', (S, S), 0)
    d = ImageDraw.Draw(im)
    r = np.random.default_rng(seed)
    for _ in range(count):
        x, y = r.uniform(0, S), r.uniform(0, S)
        ang = r.uniform(0, 2 * np.pi)
        steps = int(r.uniform(6, 18))
        for _s in range(steps):
            ang += r.normal(0, 0.45)
            nx, ny = x + np.cos(ang) * 14, y + np.sin(ang) * 14
            d.line([(x, y), (nx, ny)], fill=int(r.uniform(110, 220)), width=width)
            x, y = nx, ny
    return np.asarray(im.filter(ImageFilter.GaussianBlur(0.5)), np.float32) / 255.0


def speckle(seed, density=0.06, blur=0.5):
    r = np.random.default_rng(seed).random((S, S)).astype(np.float32)
    m = (r < density).astype(np.float32)
    im = Image.fromarray(np.uint8(m * 255), 'L').filter(ImageFilter.GaussianBlur(blur))
    return np.asarray(im, np.float32) / 255.0


def rows(seed, count, blur=0.6):
    r = np.random.default_rng(seed).normal(0, 1, (S, 1)).astype(np.float32)
    row = np.repeat(r, S, axis=1)
    row = np.asarray(Image.fromarray(np.uint8(np.clip(row * 0.18 + 0.5, 0, 1) * 255)).filter(ImageFilter.GaussianBlur(blur)), np.float32) / 255.0
    return (row - row.mean()) / (row.std() + 1e-6)


def grain_vertical(seed):
    """Ahşap damarı: dikey uzatılmış fbm (v boyunca)."""
    r = np.random.default_rng(seed).normal(0, 1, (S, S // 16)).astype(np.float32)
    im = Image.fromarray(np.uint8(np.clip(r * 0.18 + 0.5, 0, 1) * 255), 'L').resize((S, S), Image.BICUBIC).filter(ImageFilter.GaussianBlur(0.8))
    a = np.asarray(im, np.float32) / 255.0
    return (a - a.mean()) / (a.std() + 1e-6)


def quantize(img_u8, bits, dither=False):
    levels = (1 << bits) - 1
    x = img_u8.astype(np.float32) / 255.0
    if dither:
        rng = np.random.default_rng(7)
        x = x + (rng.random(x.shape).astype(np.float32) - 0.5) / levels
    x = np.round(np.clip(x, 0, 1) * levels) / levels
    return np.uint8(np.clip(x, 0, 1) * 255 + 0.5)


def pack(albedo, normal, metallic, ao, smoothness):
    metallic = np.broadcast_to(np.asarray(metallic, np.float32), (S, S))
    ao = np.broadcast_to(np.asarray(ao, np.float32), (S, S))
    smoothness = np.broadcast_to(np.asarray(smoothness, np.float32), (S, S))
    orm = np.stack([metallic, ao, np.zeros_like(ao), smoothness], -1)
    return np.uint8(np.clip(albedo, 0, 1) * 255 + 0.5), np.uint8(np.clip(normal, 0, 1) * 255 + 0.5), np.uint8(np.clip(orm, 0, 1) * 255 + 0.5)


# ── slot üreticileri ─────────────────────────────────────────────────────────
def tex_metal(seed, base, rust=0.0, pitted=0.0, forge=0.0, bright=0.0, edge=False):
    """Koyu dövme demir / çelik. rust 0..1 pas, pitted çukur, forge dövme izi, bright ağız."""
    g = fbm(seed)
    dent = blotch(seed + 1, 18.0) - 0.5
    sc = scratches(seed + 2, 70 if edge else 95)
    base = np.array(base, np.float32)
    val = 0.86 + 0.10 * g + 0.16 * dent * (1.0 + forge * 1.4) + 0.05 * forge * np.clip(g, 0, 2)
    albedo = base[None, None, :] * val[..., None]
    albedo += sc[..., None] * (0.16 if edge else 0.09) * np.array([0.85, 0.88, 0.96], np.float32)
    height = g * 0.03 + dent * (0.05 + 0.08 * forge) + sc * (0.02 if edge else 0.03)
    ao = 1.0 - np.clip(sc * 0.14 + np.clip(-g, 0, 2) * 0.05, 0, 0.4)
    smooth = (0.58 if edge else 0.36) + g * 0.04 + dent * 0.05
    metal = 0.90 if edge else 0.82
    if bright > 0:
        albedo = albedo * (1 - bright) + np.array([0.72, 0.74, 0.78], np.float32) * bright * (0.95 + 0.08 * g[..., None])
    if pitted > 0:
        pits = speckle(seed + 3, 0.035 + 0.05 * pitted, 1.0)
        albedo *= (1 - 0.45 * pits[..., None])
        height -= pits * 0.12
        ao = ao * (1 - 0.5 * pits)
        smooth = smooth - pits * 0.12
    if rust > 0:
        rb = blotch(seed + 4, 26.0)
        rs = blotch(seed + 5, 6.0)
        v = rb * 0.75 + rs * 0.25
        thr = 0.80 - 0.40 * rust
        mask = np.clip((v - thr) * 5.0, 0, 1)
        rust_col = np.stack([0.30 + 0.08 * g, 0.145 + 0.05 * g, 0.075 + 0.03 * g], -1)
        albedo = albedo * (1 - 0.72 * mask[..., None]) + rust_col * 0.72 * mask[..., None]
        metal = metal * (1 - 0.85 * mask)
        smooth = smooth * (1 - 0.55 * mask)
        height += mask * (0.04 + 0.035 * rs)
        ao = ao * (1 - 0.22 * mask)
    return pack(albedo, height_to_normal(height, 22 if edge else 26), metal, ao, np.clip(smooth, 0.08, 0.92))


def tex_bone(seed, dark=0.0):
    """Yaşlı kemik: fildişi zemin, gözenek, çatlak, sarı-kahve lekeler (ağız için parlak)."""
    g = fbm(seed)
    stain = blotch(seed + 1, 22.0)
    pore = speckle(seed + 2, 0.05, 0.8)
    cr = cracks(seed + 3, 16)
    base = np.array([0.74, 0.68, 0.55], np.float32)
    val = 0.92 + 0.07 * g - 0.22 * (stain - 0.5) * (0.7 + dark)
    albedo = base[None, None, :] * val[..., None]
    albedo *= (1 - 0.30 * pore[..., None])
    albedo *= (1 - 0.55 * cr[..., None])
    # kahverengi lekeler
    lk = np.clip((blotch(seed + 4, 30.0) - 0.52) * 3.0, 0, 1)
    albedo = albedo * (1 - 0.5 * lk[..., None]) + np.array([0.36, 0.27, 0.17], np.float32) * 0.5 * lk[..., None]
    height = g * 0.03 - pore * 0.05 - cr * 0.10 + (stain - 0.5) * 0.02
    ao = 1.0 - np.clip(pore * 0.5 + cr * 0.6 + np.clip(-g, 0, 2) * 0.04, 0, 0.6)
    smooth = 0.44 + g * 0.03 - pore * 0.1 - cr * 0.1 + dark * 0.1
    return pack(albedo, height_to_normal(height, 24), 0.0, ao, np.clip(smooth, 0.1, 0.85))


def tex_stone(seed, tone=(0.30, 0.30, 0.31), speck=0.10, rough=0.80):
    """Kaba taneli taş (çekiç başı)."""
    g = fbm(seed, ((0.8, 0.45), (3.0, 0.30), (12.0, 0.25)))
    cr = cracks(seed + 1, 10)
    sp1 = speckle(seed + 2, speck, 0.6)
    sp2 = speckle(seed + 3, speck * 0.6, 0.6)
    base = np.array(tone, np.float32)
    albedo = base[None, None, :] * (0.90 + 0.16 * g[..., None])
    albedo = albedo * (1 + 0.55 * sp1[..., None]) + np.array([0.42, 0.40, 0.36], np.float32) * 0.30 * sp2[..., None]
    albedo *= (1 - 0.45 * cr[..., None])
    height = g * 0.075 - cr * 0.10 + sp1 * 0.02
    ao = 1.0 - np.clip(cr * 0.55 + np.clip(-g, 0, 2) * 0.08, 0, 0.6)
    smooth = (1.0 - rough) + g * 0.04
    return pack(albedo, height_to_normal(height, 22), 0.0, ao, np.clip(smooth, 0.08, 0.6))


def tex_brass(seed, base=(0.47, 0.355, 0.175), patina=0.0, verdigris=0.0):
    """Eski pirinç; patina karartma, verdigris yeşil oksit."""
    g = fbm(seed, ((1.2, 0.5), (5.0, 0.3), (18.0, 0.2)))
    tar = blotch(seed + 1, 26.0)
    sc = scratches(seed + 2, 40)
    base = np.array(base, np.float32)
    albedo = base[None, None, :] * (0.94 + 0.07 * g[..., None]) * (1 - (0.20 + 0.25 * patina) * (tar[..., None] - 0.3))
    albedo = albedo * (1 - 0.25 * patina * tar[..., None]) + np.array([0.17, 0.14, 0.10], np.float32) * 0.25 * patina * tar[..., None]
    albedo += sc[..., None] * 0.08 * np.array([0.9, 0.8, 0.55], np.float32)
    height = g * 0.03 + tar * 0.02 + sc * 0.02
    metal = 0.84 * (1 - 0.25 * patina * tar)
    smooth = 0.48 - 0.08 * tar + g * 0.03
    ao = 1.0 - np.clip(tar * 0.10 + sc * 0.10, 0, 0.4)
    if verdigris > 0:
        vb = blotch(seed + 3, 14.0)
        vs = blotch(seed + 4, 4.0)
        mask = np.clip((vb * 0.7 + vs * 0.3 - (1.0 - verdigris) * 0.60) * 3.4, 0, 1)
        col = np.stack([0.22 + 0.06 * g, 0.40 + 0.08 * g, 0.33 + 0.06 * g], -1)
        albedo = albedo * (1 - 0.8 * mask[..., None]) + col * 0.8 * mask[..., None]
        metal = metal * (1 - 0.9 * mask)
        smooth = smooth * (1 - 0.5 * mask)
        height += mask * 0.03
        ao = ao * (1 - 0.15 * mask)
    return pack(albedo, height_to_normal(height, 20), metal, ao, np.clip(smooth, 0.1, 0.85))


def tex_leather(seed, base=(0.16, 0.115, 0.08), ribs=12, rib_amp=0.18, wear=0.0, wood=0.0):
    """Kabza sargısı: yatay sargı olukları + deri tanesi; wood>0 ise ahşap damarı karışır."""
    g = fbm(seed, ((1.0, 0.45), (3.5, 0.35), (12.0, 0.2)))
    sc = scratches(seed + 1, 30, (8, 30), 1, 0.3)
    yy = np.mgrid[0:S, 0:S][0].astype(np.float32)
    rb = 0.5 + 0.5 * np.sin(yy / S * 2 * np.pi * ribs + 0.6 * np.sin(yy / S * 2 * np.pi * 2.0))
    base = np.array(base, np.float32)
    albedo = base[None, None, :] * (0.88 + 0.16 * g[..., None]) * (1.0 - rib_amp * 0.5 + rib_amp * rb[..., None])
    albedo += sc[..., None] * 0.06 * np.array([0.9, 0.8, 0.65], np.float32)
    height = g * 0.05 + rb * 0.10 + sc * 0.02
    ao = 1.0 - 0.25 * (1 - rb)
    smooth = 0.26 + g * 0.035
    if wood > 0:
        wg = grain_vertical(seed + 2)
        wcol = np.array([0.30, 0.22, 0.14], np.float32) * (0.85 + 0.20 * wg[..., None])
        albedo = albedo * (1 - wood) + wcol * wood
        height = height * (1 - wood) + wg * 0.06 * wood
        smooth = smooth * (1 - wood) + 0.30 * wood
    if wear > 0:
        wb = blotch(seed + 3, 20.0)
        albedo = albedo * (1 + wear * 0.5 * (wb[..., None] - 0.5)) + np.array([0.28, 0.24, 0.20], np.float32) * wear * 0.22 * np.clip(wb[..., None] - 0.55, 0, 1)
    return pack(albedo, height_to_normal(height, 26), 0.0, ao, np.clip(smooth, 0.08, 0.6))


# ── silah başına tema tablosu ────────────────────────────────────────────────
def make_set(key):
    """Her silah icin 4 slot: {slot: (albedo, normal, orm)}."""
    s = {k: i * 17 + 3 for i, k in enumerate(KEYS)}[key]
    if key == 'pala':   # Pasli Pala: çukur paslı demir, yeşil-aşındı pirinç, yıpranmış deri
        return {
            'steel': tex_metal(s + 1, (0.235, 0.225, 0.225), rust=0.62, pitted=0.55),
            'edge': tex_metal(s + 2, (0.52, 0.50, 0.45), rust=0.16, bright=0.25, edge=True),
            'brass': tex_brass(s + 3, (0.44, 0.35, 0.18), patina=0.5, verdigris=0.45),
            'leather': tex_leather(s + 4, (0.175, 0.125, 0.085), ribs=12, wear=0.5),
        }
    if key == 'battleaxe':   # Savaş Baltası: kararmış dövme demir, balta başı dövme izli
        return {
            'steel': tex_metal(s + 1, (0.205, 0.215, 0.235), rust=0.16, forge=0.7, pitted=0.2),
            'edge': tex_metal(s + 2, (0.56, 0.57, 0.60), rust=0.05, bright=0.45, edge=True),
            'brass': tex_brass(s + 3, (0.42, 0.33, 0.17), patina=0.7),
            'leather': tex_leather(s + 4, (0.155, 0.075, 0.060), ribs=11, wear=0.3),
        }
    if key == 'spear':   # Kırık Mızrak: deri kaplı ahşap sap, koyu demir yaprak baş
        return {
            'steel': tex_metal(s + 1, (0.215, 0.220, 0.230), rust=0.30, pitted=0.35, forge=0.3),
            'edge': tex_metal(s + 2, (0.50, 0.52, 0.55), rust=0.10, bright=0.35, edge=True),
            'brass': tex_brass(s + 3, (0.46, 0.37, 0.20), patina=0.45, verdigris=0.2),
            'leather': tex_leather(s + 4, (0.30, 0.215, 0.135), ribs=9, rib_amp=0.12, wear=0.4, wood=0.45),
        }
    if key == 'flail':   # Zincirli Topuz: yağlı kararmış demir, kalın koyu deri
        return {
            'steel': tex_metal(s + 1, (0.185, 0.190, 0.205), rust=0.22, pitted=0.45, forge=0.35),
            'edge': tex_metal(s + 2, (0.58, 0.59, 0.62), rust=0.06, bright=0.5, edge=True),
            'brass': tex_brass(s + 3, (0.48, 0.37, 0.18), patina=0.4),
            'leather': tex_leather(s + 4, (0.125, 0.085, 0.062), ribs=13, rib_amp=0.22, wear=0.25),
        }
    if key == 'sickle':   # Kemik Orak: bıçak yaşlı kemik, ağız bileylenmiş fildişi
        return {
            'steel': tex_bone(s + 1, dark=0.6),
            'edge': tex_bone(s + 2, dark=0.0),
            'brass': tex_brass(s + 3, (0.36, 0.29, 0.17), patina=0.8, verdigris=0.40),
            'leather': tex_leather(s + 4, (0.150, 0.100, 0.070), ribs=12, wear=0.55),
        }
    if key == 'hammer':   # Taş Çekiç: granit baş, aşınmış vurucu yüz, kalın pirinç kuşak
        return {
            'steel': tex_stone(s + 1, (0.255, 0.250, 0.245), speck=0.09, rough=0.82),
            'edge': tex_stone(s + 2, (0.34, 0.335, 0.325), speck=0.05, rough=0.58),
            'brass': tex_brass(s + 3, (0.45, 0.35, 0.17), patina=0.6),
            'leather': tex_leather(s + 4, (0.215, 0.150, 0.095), ribs=11, wear=0.45, wood=0.25),
        }
    raise KeyError(key)


def save_set(key, sets, preview_only=False):
    total = 0
    rows_ = []
    for slot in SLOTS:
        albedo, normal, orm = sets[slot]
        alb = blur_u(albedo, ALBEDO_SMOOTH)
        a = quantize(np.uint8(np.clip(alb, 0, 1) * 255 + 0.5), BITS['albedo'])
        n = quantize(normal, BITS['normal'])
        o = quantize(np.uint8(np.clip(blur_u(orm, ORM_SMOOTH), 0, 1) * 255 + 0.5), BITS['orm'])
        for suffix, arr, mode in (('albedo', a, 'RGB'), ('normal', n, 'RGB'), ('orm', o, 'RGBA')):
            path = os.path.join(OUT, 'wpn_%s_%s_%s.png' % (key, slot, suffix))
            if not preview_only:
                Image.fromarray(arr, mode).save(path, optimize=True, compress_level=9)
                sz = os.path.getsize(path)
                total += sz
                rows_.append((os.path.basename(path), sz))
    return total, rows_


def main():
    preview_only = '--preview-only' in sys.argv
    os.makedirs(OUT, exist_ok=True)
    grand = 0
    for key in KEYS:
        sets = make_set(key)
        total, rows_ = save_set(key, sets, preview_only)
        grand += total
        print('[TEX] %-10s %6.0f KB  (%s)' % (key, total / 1024.0, ' '.join('%s:%.0f' % (n.split('_')[-1].split('.')[0], s / 1024.0) for n, s in rows_)))
    print('[TEX] TOTAL %.2f MB' % (grand / 1048576.0))


if __name__ == '__main__':
    main()
