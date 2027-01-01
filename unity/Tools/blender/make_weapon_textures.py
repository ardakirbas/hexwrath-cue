#!/usr/bin/env python3
"""Dalga 3 / D40 - 6 silah icin 512 px PBR doku setleri (grimdark palet).
Cikti: Assets/Resources/Hands/Weapons/wpn_<key>_<slot>_<albedo|normal|orm>.png
ORM: R metalik, G AO, B 0, A smoothness. Dosya boyutu icin kanallar niceleyilir.
Kullanim: python3 make_weapon_textures.py [--preview-only] [--no-save] [--out DIR]

D40 palet hedefleri (sRGB, doku albedo ortalamasi):
  celik  : koyu-grim dovme demir, ort ~50-62, soguk ama maviye kacmadan (R/B ~0.95)
  pas    : koyu kahve-oksit lekeler (turuncu degil, dusuk doygunluk, kucuk alan)
  agiz   : acik gri celik, ort ~140-155, parlak beyaz degil, dar kontrast
  kemik  : eski fildisi, sicak-gri (sari-beyaz degil)
  ahsap  : koyu yagli ceviz, ort ~40-55, R/B ~1.3
  pirinc : eski koyu bronz, R/G ~1.3-1.4, yesilimsi altin degil
  deri   : koyu, notr-kahve
ORM: metalik R dogrudan URP/Lit'e gider (17.7'de _Metallic haritayla carpilmaz), smoothness A.
  celik metalik ~0.68 / smoothness ~0.47; agiz metalik ~0.80 / smoothness ~0.53;
  bronz metalik ~0.62 / smoothness ~0.38; kemik-tas metalik 0; deri-ahsap metalik 0 / smoothness ~0.26-0.31
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Hands', 'Weapons')
S = 512
BITS = {'albedo': 6, 'normal': 4, 'orm': 4}
NORMAL_SMOOTH = 1.15   # normal hesabindan once yukseklik alanina bulaniklik (gurultu/sikisma)
ALBEDO_SMOOTH = 0.55
ORM_SMOOTH = 0.7

KEYS = ['pala', 'battleaxe', 'spear', 'flail', 'sickle', 'hammer']
SLOTS = ['leather', 'brass', 'steel', 'edge']

# Grimdark palet sabitleri (sRGB 0..1)
RUST_COL = (0.192, 0.150, 0.120)      # koyu kahve-oksit (eski pas), sRGB ~49,38,31
STAIN_COL = (0.165, 0.135, 0.110)     # genis tav/iskele lekesi (dusuk doz)
EDGE_BRIGHT = (0.600, 0.615, 0.635)   # agiz bileme parlamasi (beyaz degil)
BONE_BASE = (0.600, 0.565, 0.505)     # eski fildisi: sicak-gri, R/B 1.19
BONE_STAIN = (0.300, 0.250, 0.190)    # kahve leke
BRASS_BASE = (0.385, 0.288, 0.203)    # eski koyu bronz, R/G 1.33
BRASS_TARNISH = (0.185, 0.160, 0.130)
VERDIGRIS_COL = (0.215, 0.250, 0.225) # soluk, koyu yesil-gri oksit
LEATHER_BASE = (0.132, 0.118, 0.104)  # koyu, notr deri
WOOD_BASE = (0.228, 0.186, 0.170)     # koyu yagli ceviz, R/B ~1.34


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


def forge_marks(seed, dents=12, folds=6):
    """Buyuk olcekli dovme cekic izi (genis, yassi cukurlar) ve katlama cizgileri (genis, hafif dalgali
    sirtlar). Kucuk gurultu degil: ozellik olcegi 40-110 px, yumusak gecisli. Ortalamasi 0, std 1."""
    r = np.random.default_rng(seed)
    im = Image.new('L', (S, S), 0)
    d = ImageDraw.Draw(im)
    for _ in range(dents):
        cx, cy = r.uniform(0, S), r.uniform(0, S)
        rx, ry = r.uniform(40, 92), r.uniform(26, 58)
        ang = r.uniform(0, np.pi)
        v = int(r.uniform(50, 205))
        ca, sa = np.cos(ang), np.sin(ang)
        pts = []
        for t in np.linspace(0, 2 * np.pi, 24, endpoint=False):
            x, y = np.cos(t) * rx, np.sin(t) * ry
            pts.append((cx + x * ca - y * sa, cy + x * sa + y * ca))
        d.polygon(pts, fill=v)
    a = np.asarray(im.filter(ImageFilter.GaussianBlur(14.0)), np.float32) / 255.0
    a = a - a.mean()
    a = a / (a.std() + 1e-6)

    im2 = Image.new('L', (S, S), 0)
    d2 = ImageDraw.Draw(im2)
    for _ in range(folds):
        x, y = r.uniform(-60, S), r.uniform(-60, S)
        ang = r.uniform(0, np.pi)
        pts = [(x, y)]
        for _s in range(26):
            ang += r.normal(0, 0.09)
            x += np.cos(ang) * 30
            y += np.sin(ang) * 30
            pts.append((x, y))
        d2.line(pts, fill=int(r.uniform(130, 240)), width=int(r.uniform(9, 18)), joint='curve')
    b = np.asarray(im2.filter(ImageFilter.GaussianBlur(6.0)), np.float32) / 255.0
    b = b - b.mean()
    b = b / (b.std() + 1e-6)
    out = a * 0.85 + b * 0.45
    return out / (out.std() + 1e-6)


def coverage_mask(v, cov, soft=0.09):
    """v alaninin ust (1-cov) dilimini yumusak esikle maskeler; kaplama alani tam kontrol edilir."""
    cov = float(np.clip(cov, 0.0, 0.9))
    if cov <= 1e-4:
        return np.zeros_like(v, np.float32)
    thr = float(np.quantile(v, 1.0 - cov))
    return np.clip((v - thr) / soft, 0.0, 1.0).astype(np.float32)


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
    """Koyu dovme demir / celik. rust 0..1 koyu oksit kaplama orani, pitted cukur,
    forge dovme izi (normalde buyuk olcekli cekic izi + katlama cizgisi), bright agiz bilemesi."""
    g = fbm(seed)
    dent = blotch(seed + 1, 18.0) - 0.5
    sc = scratches(seed + 2, 70 if edge else 95)
    fm = forge_marks(seed + 7) if forge > 0 else None
    base = np.array(base, np.float32)
    # D40: kontrast genligi daraltildi (eski 0.86 +-0.26 karede tebesir gibi patliyordu)
    val = 0.95 + 0.045 * g + 0.07 * dent * (1.0 + forge * 1.2)
    if fm is not None:
        val = val + 0.028 * forge * fm
    albedo = base[None, None, :] * val[..., None]
    albedo += sc[..., None] * (0.060 if edge else 0.040) * np.array([0.88, 0.89, 0.91], np.float32)
    height = g * 0.018 + dent * (0.05 + 0.03 * forge) + sc * (0.02 if edge else 0.03)
    if fm is not None:
        height = height + fm * (0.150 * forge)
    ao = 1.0 - np.clip(sc * 0.14 + np.clip(-g, 0, 2) * 0.05, 0, 0.4)
    smooth = (0.53 if edge else 0.48) + g * 0.028 + dent * 0.035
    metal = 0.80 if edge else 0.68
    if fm is not None:
        smooth = smooth + 0.030 * forge * fm
    if bright > 0:
        albedo = albedo * (1 - bright) + np.array(EDGE_BRIGHT, np.float32) * bright * (0.97 + 0.05 * g[..., None])
    if pitted > 0:
        pits = speckle(seed + 3, 0.025 + 0.04 * pitted, 1.1)
        albedo *= (1 - 0.40 * pits[..., None])
        height = height - pits * 0.10
        ao = ao * (1 - 0.45 * pits)
        smooth = smooth - pits * 0.10
    if rust > 0:
        # genis, dusuk dozda tav/is lekesi (yama degil, sadece renk sicakligini kirar)
        stain = np.clip((blotch(seed + 6, 30.0) - 0.45) * 2.2, 0, 1)
        albedo = albedo * (1 - 0.10 * stain[..., None]) + np.array(STAIN_COL, np.float32) * 0.10 * stain[..., None]
        # koyu kahve-oksit lekeler: kucuk, daginik, dusuk doygunluk (turuncu boya degil)
        rb = blotch(seed + 4, 10.0)
        rs = blotch(seed + 5, 2.6)
        v = rb * 0.72 + rs * 0.28
        mask = coverage_mask(v, 0.015 + 0.26 * rust, 0.10)
        rust_col = np.stack([RUST_COL[0] + 0.028 * g, RUST_COL[1] + 0.020 * g, RUST_COL[2] + 0.014 * g], -1)
        rb_k = 0.45 if edge else 0.60   # agizda pas sadece ince leke; govdede daha belirgin
        albedo = albedo * (1 - rb_k * mask[..., None]) + rust_col * rb_k * mask[..., None]
        metal = metal * (1 - 0.80 * mask)
        smooth = smooth * (1 - 0.50 * mask)
        height = height + mask * (0.03 + 0.025 * rs)
        ao = ao * (1 - 0.18 * mask)
    return pack(albedo, height_to_normal(height, 22 if edge else 26), metal, ao, np.clip(smooth, 0.08, 0.92))


def tex_bone(seed, dark=0.0, smooth0=0.36):
    """Eski fildisi: sicak-gri zemin, ince gozenek, catlak, dusuk kontrastli yas lekesi (sari-beyaz degil)."""
    g = fbm(seed)
    stain = blotch(seed + 1, 26.0)
    pore = speckle(seed + 2, 0.05, 0.8)
    cr = cracks(seed + 3, 16)
    base = np.array(BONE_BASE, np.float32)
    # D40: yas lekesi genligi kisildi (eski 0.22 + kahve yamalar kamuflaj gibi duruyordu)
    val = 0.95 + 0.035 * g - 0.085 * (stain - 0.5) * (0.7 + dark)
    albedo = base[None, None, :] * val[..., None] * (1.0 - 0.14 * dark)
    albedo *= (1 - 0.24 * pore[..., None])
    albedo *= (1 - 0.45 * cr[..., None])
    lk = np.clip((blotch(seed + 4, 38.0) - 0.58) * 3.0, 0, 1)
    albedo = albedo * (1 - 0.30 * lk[..., None]) + np.array(BONE_STAIN, np.float32) * 0.30 * lk[..., None]
    height = g * 0.025 - pore * 0.05 - cr * 0.10 + (stain - 0.5) * 0.02
    ao = 1.0 - np.clip(pore * 0.5 + cr * 0.6 + np.clip(-g, 0, 2) * 0.04, 0, 0.6)
    smooth = smooth0 + g * 0.03 - pore * 0.08 - cr * 0.08 + dark * 0.04
    return pack(albedo, height_to_normal(height, 24), 0.0, ao, np.clip(smooth, 0.1, 0.85))


def tex_stone(seed, tone=(0.225, 0.222, 0.218), speck=0.08, rough=0.80):
    """Kaba taneli koyu tas (cekic basi): grimdark bazalt, mat; benek kontrasti kisik."""
    g = fbm(seed, ((0.8, 0.45), (3.0, 0.30), (12.0, 0.25)))
    cr = cracks(seed + 1, 10)
    sp1 = speckle(seed + 2, speck, 0.6)
    sp2 = speckle(seed + 3, speck * 0.6, 0.6)
    fm = forge_marks(seed + 4, dents=10, folds=4)
    base = np.array(tone, np.float32)
    albedo = base[None, None, :] * (0.94 + 0.09 * g[..., None] + 0.05 * fm[..., None])
    albedo = albedo * (1 + 0.20 * sp1[..., None]) + np.array([0.33, 0.32, 0.30], np.float32) * 0.14 * sp2[..., None]
    albedo *= (1 - 0.40 * cr[..., None])
    height = g * 0.06 - cr * 0.10 + sp1 * 0.02 + fm * 0.07
    ao = 1.0 - np.clip(cr * 0.55 + np.clip(-g, 0, 2) * 0.08, 0, 0.6)
    smooth = (1.0 - rough) + g * 0.03
    return pack(albedo, height_to_normal(height, 22), 0.0, ao, np.clip(smooth, 0.08, 0.6))


def tex_brass(seed, base=BRASS_BASE, patina=0.0, verdigris=0.0):
    """Eski koyu bronz. D40: sert lekeli patina (kamuflaj gibi) yerine yumusak, dusuk genlikli kararma;
    parlaklik farki albedo yamasi yerine metalik/smoothness degisimiyle verilir."""
    g = fbm(seed, ((1.2, 0.5), (5.0, 0.3), (18.0, 0.2)))
    tar = blotch(seed + 1, 34.0)
    t = np.clip((tar - 0.5) * 2.0, -1.0, 1.0)
    sc = scratches(seed + 2, 45)
    base = np.array(base, np.float32)
    albedo = base[None, None, :] * (0.975 + 0.035 * g[..., None]) * (1.0 - (0.030 + 0.045 * patina) * t[..., None])
    albedo += sc[..., None] * 0.045 * np.array([0.86, 0.80, 0.68], np.float32)
    height = g * 0.03 + tar * 0.015 + sc * 0.02
    metal = 0.68 * (1 - 0.22 * patina * np.clip(t, 0, 1))
    smooth = 0.40 - 0.06 * tar + g * 0.03
    ao = 1.0 - np.clip(tar * 0.08 + sc * 0.10, 0, 0.4)
    if verdigris > 0:
        vb = blotch(seed + 3, 14.0)
        vs = blotch(seed + 4, 4.0)
        mask = coverage_mask(vb * 0.7 + vs * 0.3, 0.10 * verdigris, 0.10)
        col = np.stack([VERDIGRIS_COL[0] + 0.03 * g, VERDIGRIS_COL[1] + 0.035 * g, VERDIGRIS_COL[2] + 0.03 * g], -1)
        albedo = albedo * (1 - 0.60 * mask[..., None]) + col * 0.60 * mask[..., None]
        metal = metal * (1 - 0.85 * mask)
        smooth = smooth * (1 - 0.45 * mask)
        height = height + mask * 0.02
        ao = ao * (1 - 0.10 * mask)
    return pack(albedo, height_to_normal(height, 20), metal, ao, np.clip(smooth, 0.1, 0.85))


def tex_leather(seed, base=LEATHER_BASE, ribs=12, rib_amp=0.18, wear=0.0, wood=0.0):
    """Kabza sargisi: yatay sargi oluklari + deri tanesi; wood>0 ise koyu yagli ceviz damari karisir."""
    g = fbm(seed, ((1.0, 0.45), (3.5, 0.35), (12.0, 0.2)))
    sc = scratches(seed + 1, 30, (8, 30), 1, 0.3)
    yy = np.mgrid[0:S, 0:S][0].astype(np.float32)
    rb = 0.5 + 0.5 * np.sin(yy / S * 2 * np.pi * ribs + 0.6 * np.sin(yy / S * 2 * np.pi * 2.0))
    base = np.array(base, np.float32)
    albedo = base[None, None, :] * (0.90 + 0.14 * g[..., None]) * (1.0 - rib_amp * 0.5 + rib_amp * rb[..., None])
    albedo += sc[..., None] * 0.045 * np.array([0.88, 0.85, 0.80], np.float32)
    height = g * 0.05 + rb * 0.10 + sc * 0.02
    ao = 1.0 - 0.25 * (1 - rb)
    smooth = 0.26 + g * 0.03
    if wood > 0:
        wg = grain_vertical(seed + 2)
        wcol = np.array(WOOD_BASE, np.float32) * (0.85 + 0.20 * wg[..., None])
        albedo = albedo * (1 - wood) + wcol * wood
        height = height * (1 - wood) + wg * 0.06 * wood
        smooth = smooth * (1 - wood) + 0.31 * wood
    if wear > 0:
        wb = blotch(seed + 3, 20.0)
        albedo = albedo * (1 + wear * 0.35 * (wb[..., None] - 0.5)) + np.array([0.26, 0.235, 0.21], np.float32) * wear * 0.16 * np.clip(wb[..., None] - 0.60, 0, 1)
    return pack(albedo, height_to_normal(height, 26), 0.0, ao, np.clip(smooth, 0.08, 0.6))


# ── silah başına tema tablosu ────────────────────────────────────────────────
def make_set(key):
    """Her silah icin 4 slot: {slot: (albedo, normal, orm)}. Palet D40 (grimdark)."""
    s = {k: i * 17 + 3 for i, k in enumerate(KEYS)}[key]
    if key == 'pala':   # Pasli Pala: koyu cukur pasli demir, eski bronz balcak, koyu deri (D32 pala paletiyle ayni aile)
        return {
            'steel': tex_metal(s + 1, (0.206, 0.214, 0.226), rust=0.50, pitted=0.45, forge=0.35),
            'edge': tex_metal(s + 2, (0.578, 0.586, 0.596), rust=0.02, bright=0.30, forge=0.2, edge=True),
            'brass': tex_brass(s + 3, (0.360, 0.270, 0.192), patina=0.50, verdigris=0.22),
            'leather': tex_leather(s + 4, (0.128, 0.115, 0.104), ribs=12, wear=0.5),
        }
    if key == 'battleaxe':   # Savas Baltasi: kararmis dovme demir, cekic izli balta basi
        return {
            'steel': tex_metal(s + 1, (0.232, 0.240, 0.249), rust=0.14, forge=0.85, pitted=0.15),
            'edge': tex_metal(s + 2, (0.603, 0.611, 0.621), rust=0.01, bright=0.35, forge=0.25, edge=True),
            'brass': tex_brass(s + 3, (0.385, 0.288, 0.203), patina=0.60),
            'leather': tex_leather(s + 4, (0.130, 0.115, 0.100), ribs=11, wear=0.3),
        }
    if key == 'spear':   # Kirik Mizrak: koyu yagli ahsap sap + deri sargi, koyu demir yaprak bas
        return {
            'steel': tex_metal(s + 1, (0.222, 0.228, 0.236), rust=0.22, pitted=0.30, forge=0.40),
            'edge': tex_metal(s + 2, (0.588, 0.596, 0.606), rust=0.01, bright=0.32, forge=0.25, edge=True),
            'brass': tex_brass(s + 3, (0.375, 0.283, 0.203), patina=0.45, verdigris=0.12),
            'leather': tex_leather(s + 4, (0.160, 0.140, 0.125), ribs=9, rib_amp=0.12, wear=0.4, wood=0.55),
        }
    if key == 'flail':   # Zincirli Topuz: yagli kararmis demir, kalin koyu deri
        return {
            'steel': tex_metal(s + 1, (0.222, 0.229, 0.238), rust=0.18, pitted=0.40, forge=0.40),
            'edge': tex_metal(s + 2, (0.593, 0.601, 0.611), rust=0.01, bright=0.38, forge=0.2, edge=True),
            'brass': tex_brass(s + 3, (0.370, 0.278, 0.198), patina=0.45),
            'leather': tex_leather(s + 4, (0.118, 0.106, 0.096), ribs=13, rib_amp=0.22, wear=0.25),
        }
    if key == 'sickle':   # Kemik Orak: eski fildisi bicak (sicak-gri), bileylenmis fildisi agiz, eski bronz
        return {
            'steel': tex_bone(s + 1, dark=0.6),
            'edge': tex_bone(s + 2, dark=0.0, smooth0=0.42),
            'brass': tex_brass(s + 3, (0.335, 0.252, 0.180), patina=0.70, verdigris=0.25),
            'leather': tex_leather(s + 4, (0.125, 0.110, 0.098), ribs=12, wear=0.55),
        }
    if key == 'hammer':   # Tas Cekic: koyu bazalt bas, asinmis mat vurucu yuz, eski bronz kusak, ahsap haft
        return {
            'steel': tex_stone(s + 1, (0.225, 0.222, 0.218), speck=0.08, rough=0.82),
            'edge': tex_stone(s + 2, (0.335, 0.330, 0.320), speck=0.05, rough=0.68),
            'brass': tex_brass(s + 3, (0.370, 0.278, 0.198), patina=0.55),
            'leather': tex_leather(s + 4, (0.145, 0.128, 0.112), ribs=11, wear=0.45, wood=0.30),
        }
    raise KeyError(key)


def save_set(key, sets, preview_only=False, out_dir=None):
    out_dir = out_dir or OUT
    total = 0
    rows_ = []
    for slot in SLOTS:
        albedo, normal, orm = sets[slot]
        alb = blur_u(albedo, ALBEDO_SMOOTH)
        a = quantize(np.uint8(np.clip(alb, 0, 1) * 255 + 0.5), BITS['albedo'])
        n = quantize(normal, BITS['normal'])
        o = quantize(np.uint8(np.clip(blur_u(orm, ORM_SMOOTH), 0, 1) * 255 + 0.5), BITS['orm'])
        for suffix, arr, mode in (('albedo', a, 'RGB'), ('normal', n, 'RGB'), ('orm', o, 'RGBA')):
            path = os.path.join(out_dir, 'wpn_%s_%s_%s.png' % (key, slot, suffix))
            if not preview_only:
                Image.fromarray(arr, mode).save(path, optimize=True, compress_level=9)
                sz = os.path.getsize(path)
                total += sz
                rows_.append((os.path.basename(path), sz))
    return total, rows_


def main():
    global OUT
    preview_only = '--preview-only' in sys.argv
    out_dir = OUT
    if '--out' in sys.argv:
        out_dir = os.path.abspath(sys.argv[sys.argv.index('--out') + 1])
    os.makedirs(out_dir, exist_ok=True)
    grand = 0
    for key in KEYS:
        sets = make_set(key)
        total, rows_ = save_set(key, sets, preview_only, out_dir)
        grand += total
        print('[TEX] %-10s %6.0f KB  (%s)' % (key, total / 1024.0, ' '.join('%s:%.0f' % (n.split('_')[-1].split('.')[0], s / 1024.0) for n, s in rows_)))
    print('[TEX] TOTAL %.2f MB' % (grand / 1048576.0))


if __name__ == '__main__':
    main()
