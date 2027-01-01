#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Hexwrath — Dalga 34 çevre dokuları (üretici).

Üretilenler
-----------
1) Resources/Art/Env/Portals/portal_<biyom>.png   (512x768, opak)
   Sivri gotik kemerin arkasına gerilen "geçit perdesi": kapı boşluğundan bakınca
   uzakta ikinci bir kemer, sütun dizisi ve içeriden sızan ışık görünür.
   Tepe parlaklığı düşük tutulur (>0.60 sRGB yok) → bloom'da erimez.
2) Resources/Art/Env/Stones/rock_albedo.png        (512x512, döşenebilir, sRGB)
   Resources/Art/Env/Stones/rock_normal.png        (512x512, döşenebilir, lineer)
   Fırlatılabilir taşlar (Materials/Greybox_Stone.mat) için soğuk-gri kireç taşı.
   Albedo ortalaması yüksek (~0.80 sRGB) çünkü oyun içinde _BaseColor ~0.36 lineer
   ile çarpılıyor; sonuç ~0.22 lineer (sRGB ~0.50) — zeminden ayrışır, delik gibi durmaz.

Kullanım:  python3 docs/art/make_env_wave34.py
Önizlemeler: docs/art/env-preview/
"""
import os
import hashlib
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
ART = os.path.join(ROOT, "unity", "Assets", "Resources", "Art", "Env")
PORTAL_DIR = os.path.join(ART, "Portals")
STONE_DIR = os.path.join(ART, "Stones")
PREV_DIR = os.path.join(HERE, "env-preview")
GUID_PREFIX = "hexwrath-env-"

BIOMES = ["cathedral", "crypt", "belltower", "bonebridges", "acidpit", "timefracture"]
# ArenaVisuals.Themes[i].rune ile aynı
RUNE = {
    "cathedral":    "#FF9E42",
    "crypt":        "#E0684A",
    "belltower":    "#6BD6EA",
    "bonebridges":  "#FFD98A",
    "acidpit":      "#A8D54A",
    "timefracture": "#B98CFF",
}
PORTAL_W, PORTAL_H = 512, 768
PORTAL_PEAK = 0.60          # sRGB luma tavanı (bloom eşiği altında kalır)

try:
    from scipy.ndimage import gaussian_filter as _gf
except Exception:                                    # scipy yoksa numpy FFT ile
    _gf = None


# ── Gürültü ────────────────────────────────────────────────────────────────────────────────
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
    fx, fy = x, y
    for o in range(octaves):
        tot = tot + amp * value_noise(fx, fy, seed + o * 17)
        norm += amp
        amp *= gain
        fx = fx * lac
        fy = fy * lac
    return tot / norm


def pnoise(x, y, seed, per):
    """Periyodik value noise: kafes indeksleri per'e göre sarılır → döşenebilir."""
    x0 = np.floor(x)
    y0 = np.floor(y)
    fx = x - x0
    fy = y - y0
    fx = fx * fx * (3 - 2 * fx)
    fy = fy * fy * (3 - 2 * fy)
    ix = x0.astype(np.int64)
    iy = y0.astype(np.int64)
    a = _h2(ix % per, iy % per, seed)
    b = _h2((ix + 1) % per, iy % per, seed)
    c = _h2(ix % per, (iy + 1) % per, seed)
    d = _h2((ix + 1) % per, (iy + 1) % per, seed)
    return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy


def pfbm(u, v, seed, octaves=5, gain=0.5, per0=4):
    tot = 0.0
    amp = 1.0
    norm = 0.0
    per = per0
    for o in range(octaves):
        tot = tot + amp * pnoise(u * per, v * per, seed + o * 17, per)
        norm += amp
        amp *= gain
        per *= 2
    return tot / norm


def hexrgb(s):
    s = s.lstrip("#")
    return np.array([int(s[i:i + 2], 16) / 255.0 for i in (0, 2, 4)], dtype=np.float64)


def luma(rgb):
    return 0.2126 * rgb[..., 0] + 0.7152 * rgb[..., 1] + 0.0722 * rgb[..., 2]


def srgb_to_lin(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def lin_to_srgb(c):
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.clip(c, 0, None) ** (1 / 2.4) - 0.055)


def blur(a, sigma):
    if _gf is not None:
        return _gf(a, sigma=sigma, mode="nearest")
    h, w = a.shape[:2]
    fy = np.fft.fftfreq(h)[:, None]
    fx = np.fft.fftfreq(w)[None, :]
    k = np.exp(-2.0 * (np.pi ** 2) * (sigma ** 2) * (fx ** 2 + fy ** 2))
    return np.real(np.fft.ifft2(np.fft.fft2(a) * k))


# ── Geometri ───────────────────────────────────────────────────────────────────────────────
def arch_sdf(X, Y, xc, ys, w, rise, sill_y):
    """Sivri kemer: içeride pozitif (px). ys = yay başlangıcı, rise = tepe yüksekliği."""
    c = (w * w - rise * rise) / (2.0 * w)
    R = w - c
    dr = R - np.hypot(X - (xc + c), Y - ys)
    dl = R - np.hypot(X - (xc - c), Y - ys)
    d = np.where(Y <= ys, np.minimum(dr, dl), w - np.abs(X - xc))
    return np.minimum(d, sill_y - Y)


def cov(d, aa=1.3):
    return np.clip(d / aa + 0.5, 0.0, 1.0)


# ── A-01: portal perdesi ───────────────────────────────────────────────────────────────────
def make_portal(biome, seed=11):
    W, H = PORTAL_W, PORTAL_H
    X = (np.arange(W) + 0.5)[None, :] * np.ones((H, 1))
    Y = (np.arange(H) + 0.5)[:, None] * np.ones((1, W))
    rune = hexrgb(RUNE[biome])

    # 1) Boşluk: neredeyse siyah, biyom tonuna hafif çalan, düşük frekanslı pus
    base = rune * 0.040 + np.array([0.010, 0.012, 0.018])
    img = np.zeros((H, W, 3)) + base[None, None, :]
    haze = fbm(X / W * 3.0, Y / H * 4.0, seed, 4)
    img *= (0.70 + 0.62 * haze)[..., None]

    # 2) İçerideki ikinci kemer (uzak kapı): tepe noktası yukarıda, eşik altta
    xc = W * 0.50
    ys = H * 0.520
    w = W * 0.170
    rise = H * 0.265
    sill = H * 0.790
    d = arch_sdf(X, Y, xc, ys, w, rise, sill)
    M = cov(d, 2.2)

    # 3) İç ışık: eşiğin hemen üstünde, merkezde sıcak çekirdek
    dxn = (X - xc) / W
    cyn = (Y - (sill - H * 0.115)) / H
    core = np.exp(-((dxn / 0.110) ** 2 + (cyn / 0.200) ** 2))

    # 4) Uzaktaki sütun dizisi: ince dikey koyu bantlar (derinlik hissi)
    bars = np.zeros((H, W))
    for bx, bw, strength in ((0.055, 0.0090, 0.42), (0.110, 0.0075, 0.60), (0.152, 0.0055, 0.80)):
        for sgn in (-1.0, 1.0):
            bars = np.maximum(bars, strength * np.exp(-(((X - (xc + sgn * bx * W)) / (bw * W)) ** 2)))
    bars = blur(bars, 1.6)

    # 5) Işık rengi: çekirdekte sıcak-akik, dışa doğru biyom rengi
    core_col = np.array([1.00, 0.90, 0.76])
    mid_col = np.clip(rune * 0.80 + 0.10, 0.0, 1.0)
    t = np.clip(core * 1.15, 0.0, 1.0)[..., None]
    lightcol = mid_col[None, None, :] * (1.0 - t) + core_col[None, None, :] * t

    inner = M * (0.24 + 0.76 * core) * (1.0 - 0.62 * bars)
    img = img + lightcol * inner[..., None] * 0.60

    # 6) Kemerin dışına taşan yumuşak hale
    halo = blur(M, 13.0) * 0.55 + blur(M, 40.0) * 0.55
    halo = halo * (1.0 - M)
    img = img + (rune * 0.62 + 0.05)[None, None, :] * halo[..., None] * 0.30

    # 7) Eşik zeminine sızan ışık (kemerin altı)
    below = np.clip(Y - sill, 0.0, None)
    spill = np.exp(-below / (H * 0.150)) * np.exp(-((X - xc) / (W * 0.150)) ** 2) * (Y > sill)
    img = img + lightcol * spill[..., None] * 0.14

    # 8) Havada asılı toz zerreleri (çok soluk)
    rng = np.random.default_rng(seed * 7 + 5)
    for _ in range(46):
        px = xc + rng.normal(0.0, W * 0.115)
        py = sill - abs(rng.normal(0.0, H * 0.20))
        r = rng.uniform(0.8, 2.2)
        a = rng.uniform(0.05, 0.15)
        g = np.exp(-(((X - px) ** 2 + (Y - py) ** 2) / (r * r)))
        img = img + lightcol * g[..., None] * a

    # 9) Vinyet (kenarlar zaten kemerin arkasında kalır) + ince grain
    r2 = ((X / W - 0.5) * 2.0) ** 2 + ((Y / H - 0.5) * 2.0) ** 2
    vig = 1.0 - 0.45 * np.clip(r2 - 0.25, 0.0, 1.0)
    img *= vig[..., None]
    img += ((value_noise(X * 0.9, Y * 0.9, seed + 3) - 0.5) * 0.012)[..., None]

    # 10) Tepe parlaklık tavanı
    img = np.clip(img, 0.0, 1.0)
    L = luma(img)
    if L.max() > PORTAL_PEAK:
        img *= (PORTAL_PEAK / L.max())
    img = np.clip(img, 0.0, 0.66)
    a = np.ones((H, W), dtype=np.float64)
    return img, a


# ── A-02: fırlatılabilir taş (albedo + normal) ────────────────────────────────────────────
def make_rock(seed=41, size=512):
    n = size
    u = (np.arange(n) + 0.5) / n
    U, V = np.meshgrid(u, u)                       # U: sütun, V: satır (aşağı)

    base = pfbm(U, V, seed, 5, 0.55, 2)
    rid = 1.0 - np.abs(2.0 * pfbm(U, V, seed + 16, 5, 0.55, 4) - 1.0)      # sırtlar
    cracks = np.clip((rid - 0.900) / 0.085, 0.0, 1.0)                       # sırt tepesi = çatlak
    fine = pfbm(U, V, seed + 37, 4, 0.60, 16)
    pits = np.clip((0.58 - pfbm(U, V, seed + 58, 3, 0.60, 32)) * 4.5, 0.0, 1.0)
    cracks = blur(cracks, 1.2)
    pits = blur(pits, 0.6)

    h = 0.62 * base + 0.24 * fine - 0.22 * cracks - 0.14 * pits
    h = (h - h.mean()) / (h.std() + 1e-9) * 0.16 + 0.5
    h = np.clip(h, 0.0, 1.0)

    # Renk: soğuk-gri kireç taşı, hafif sıcak/soğuk lekeler
    tone = pfbm(U, V, seed + 91, 3, 0.5, 3)[..., None]
    cool = np.array([0.79, 0.80, 0.84])
    warm = np.array([0.85, 0.82, 0.77])
    col = cool[None, None, :] * (1.0 - tone) + warm[None, None, :] * tone

    val = 0.90 + 0.34 * (h - h.mean())
    val = val * (1.0 - 0.26 * cracks) * (1.0 - 0.24 * pits)
    alb = np.clip(col * val[..., None], 0.0, 1.0)
    # ortalama sRGB luma ~0.80'e sabitle (oyun içi _BaseColor ~0.36 ile çarpılıyor)
    cur = luma(alb).mean()
    alb = np.clip(alb * (0.82 / max(cur, 1e-6)), 0.0, 1.0)
    alb = np.clip(alb, 0.0, 0.97)
    a = np.ones((n, n), dtype=np.float64)

    # Normal map (döşenebilir türev: np.roll)
    hb = blur(h, 0.7)
    gx = (np.roll(hb, -1, axis=1) - np.roll(hb, 1, axis=1)) * 0.5
    gy = (np.roll(hb, -1, axis=0) - np.roll(hb, 1, axis=0)) * 0.5
    k = 0.30 / (np.std(gx) + 1e-9)
    nx = -gx * k
    ny = gy * k                                  # doku V'si yukarı → satır aşağı, işaret ters
    nz = np.ones_like(nx)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    nrm = np.stack([nx / ln, ny / ln, nz / ln], axis=-1) * 0.5 + 0.5
    return alb, a, np.clip(nrm, 0.0, 1.0)


# ── Kayıt ──────────────────────────────────────────────────────────────────────────────────
def save_rgb(rgb, a, path):
    h, w = a.shape
    arr = np.zeros((h, w, 4), dtype=np.uint8)
    arr[..., 0:3] = (np.clip(rgb, 0, 1) * 255.0 + 0.5).astype(np.uint8)
    arr[..., 3] = (np.clip(a, 0, 1) * 255.0 + 0.5).astype(np.uint8)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    Image.fromarray(arr, "RGBA").save(path, optimize=True)


def save_np_rgb(rgb, path):
    arr = (np.clip(rgb, 0, 1) * 255.0 + 0.5).astype(np.uint8)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    Image.fromarray(arr, "RGB").save(path, optimize=True)


def guid_for(name):
    return hashlib.md5((GUID_PREFIX + name).encode()).hexdigest()


_META = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: {srgb}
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
    aniso: 4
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
  alphaIsTransparency: {alphais}
  spriteTessellationMethod: 0
  spriteTessellationDetail: -1
  spriteGeometrySubdivision: -1
  textureType: {ttype}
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


def write_meta(png_path, maxsize=1024, normal=False):
    name = os.path.basename(png_path)
    txt = _META.format(
        guid=guid_for(name),
        srgb=0 if normal else 1,
        alphais=0 if normal else 1,
        ttype=1 if normal else 0,
        maxsize=maxsize,
    )
    with open(png_path + ".meta", "w", newline="\n") as f:
        f.write(txt)
    return guid_for(name)


# ── Önizleme ───────────────────────────────────────────────────────────────────────────────
def contact(portals, rock, nrm, path):
    pw, ph = PORTAL_W // 2, PORTAL_H // 2
    tiles = []
    for b in BIOMES:
        im = Image.fromarray((np.clip(portals[b], 0, 1) * 255).astype(np.uint8), "RGB").resize((pw, ph), Image.LANCZOS)
        tiles.append(np.asarray(im).astype(np.float64) / 255.0)
    row1 = np.concatenate(tiles[:3], axis=1)
    row2 = np.concatenate(tiles[3:], axis=1)
    grid = np.concatenate([row1, row2], axis=0)
    # sağ blok: kaya albedo, 2x2 döşenmiş hali, normal
    def tile2(a):
        return np.tile(a, (2, 2, 1))
    rs = 256
    ra = np.asarray(Image.fromarray((rock * 255).astype(np.uint8), "RGB").resize((rs, rs), Image.LANCZOS)).astype(np.float64) / 255.0
    rt = np.asarray(Image.fromarray((tile2(rock) * 255).astype(np.uint8), "RGB").resize((rs, rs), Image.LANCZOS)).astype(np.float64) / 255.0
    rn = np.asarray(Image.fromarray((nrm * 255).astype(np.uint8), "RGB").resize((rs, rs), Image.LANCZOS)).astype(np.float64) / 255.0
    # sağ blok: 2x2 döşenmiş albedo | normal / oyun içi tintli örnek (lineer 0.36,0.33,0.30 → sRGB) | tek albedo
    tint = np.array([0.36, 0.33, 0.30])
    tinted = np.clip(lin_to_srgb(srgb_to_lin(rt) * tint), 0, 1)
    side = np.concatenate([np.concatenate([rt, rn], axis=1), np.concatenate([tinted, ra], axis=1)], axis=0)
    hh = max(grid.shape[0], side.shape[0])
    canvas = np.zeros((hh, grid.shape[1] + side.shape[1] + 8, 3)) + 0.04
    canvas[:grid.shape[0], :grid.shape[1]] = grid
    canvas[:side.shape[0], grid.shape[1] + 8:] = side
    Image.fromarray((np.clip(canvas, 0, 1) * 255).astype(np.uint8), "RGB").save(path, optimize=True)


def main():
    os.makedirs(PREV_DIR, exist_ok=True)
    portals = {}
    print("== A-01: portal perdeleri ==")
    for i, b in enumerate(BIOMES):
        rgb, a = make_portal(b, seed=11 + i * 3)
        p = os.path.join(PORTAL_DIR, "portal_%s.png" % b)
        save_rgb(rgb, a, p)
        g = write_meta(p, maxsize=1024)
        portals[b] = rgb
        L = luma(rgb)
        print("  %-14s %dx%d  luma ort %.3f tepe %.3f  rgb tepe %s  guid %s"
              % (b, rgb.shape[1], rgb.shape[0], L.mean(), L.max(),
                 np.round(rgb.reshape(-1, 3).max(0) * 255).astype(int), g))

    print("== A-02: kaya dokusu ==")
    alb, a, nrm = make_rock(41, 512)
    pa = os.path.join(STONE_DIR, "rock_albedo.png")
    pn = os.path.join(STONE_DIR, "rock_normal.png")
    save_np_rgb(alb, pa)
    ga = write_meta(pa, maxsize=512, normal=False)
    save_np_rgb(nrm, pn)
    gn = write_meta(pn, maxsize=512, normal=True)
    print("  albedo %s luma ort %.3f tepe %.3f guid %s" % (alb.shape, luma(alb).mean(), luma(alb).max(), ga))
    print("  normal %s xy std %.3f/%.3f  guid %s" % (nrm.shape, nrm[..., 0].std(), nrm[..., 1].std(), gn))

    cp = os.path.join(PREV_DIR, "wave34_portal_kaya.png")
    contact(portals, alb, nrm, cp)
    print("  önizleme:", cp)


if __name__ == "__main__":
    main()
