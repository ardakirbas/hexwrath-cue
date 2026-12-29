#!/usr/bin/env python3
"""
Hexwrath — ışık/atmosfer ikinci dalga varlıkları (Syntax).
Üretir:
  unity/Assets/Resources/Art/Light/
    lut_<biyom>.png          1024×32  32³ renk arama tablosu (LINEAR, RGBA32, 32 dilim yatayda B)
    vitrail_<biyom>.png       256×384  biyom paletli vitray pencere (RGB renkli cam + alfa, sRGB)
    vitrail_pool.png          512×512  zemine düşen vitray ışık lekesi (beyaz RGB + alfa; renk kodla)
    spell_spill.png           256×256  büyü ışığının taşa vurduğu yumuşak leke (beyaz RGB + alfa)
  docs/art/lighting-preview/wave2/
    vitrail_<biyom>.png, vitrail_pool.png, spell_spill.png, lut_<biyom>_strip.png
    lut_<biyom>_on_<kare>.png (Dalga 10 karesine uygulanmış önce/sonra yan yana)
    _contact_sheet_wave2.png
  docs/art/lighting-preview/wave2/lut_simulation.txt  (HUD maskeli önce→sonra ölçümleri)

LUT düzeni (URP ColorLookup / ApplyLut2D): x = B*32 + R, y = 31 − G (PIL satır 0 = üst = G 31).
Kullanım: python3 docs/art/make_light_wave2.py [--no-preview]
"""
import os, sys, hashlib, math
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
UNITY = os.path.join(ROOT, "unity", "Assets", "Resources", "Art", "Light")
OUT = os.path.join(ROOT, "docs", "art", "lighting-preview", "wave2")
WAVE10 = os.path.join(ROOT, "docs", "reviews", "wave10")

# ── yardımcılar ──────────────────────────────────────────────────────────────
def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)

def value_noise(h, w, cells, seed, aniso_x=1.0, aniso_y=1.0):
    rng = np.random.default_rng(seed)
    gh = max(2, int(cells * aniso_y) + 1)
    gw = max(2, int(cells * aniso_x) + 1)
    g = rng.random((gh, gw)).astype(np.float32)
    ys = np.linspace(0, gh - 1.0001, h)
    xs = np.linspace(0, gw - 1.0001, w)
    y0 = np.floor(ys).astype(int); x0 = np.floor(xs).astype(int)
    fy = (ys - y0)[:, None]; fx = (xs - x0)[None, :]
    fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)
    a = g[y0][:, x0]; b = g[y0][:, x0 + 1]; c = g[y0 + 1][:, x0]; d = g[y0 + 1][:, x0 + 1]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy

def fbm(h, w, cells, seed, octaves=3, aniso_x=1.0, aniso_y=1.0):
    out = np.zeros((h, w), np.float32); amp = 1.0; tot = 0.0
    for o in range(octaves):
        out += amp * value_noise(h, w, cells * (2 ** o), seed + 17 * o, aniso_x, aniso_y)
        tot += amp; amp *= 0.5
    return out / tot

def guid_for(name):
    return hashlib.md5(("hexwrath-light-" + name).encode()).hexdigest()

def write_meta(png_path, sRGB=True, alpha_transp=True, maxsize=512, linear_lut=False):
    """Unity TextureImporter .meta. LUT için: linear, sıkıştırmasız RGBA32, mip kapalı, clamp, bilinear."""
    name = os.path.basename(png_path)
    mip = 0 if linear_lut else 1
    srgb = 0 if linear_lut else (1 if sRGB else 0)
    a_tr = 0 if linear_lut else (1 if alpha_transp else 0)
    comp = 0 if linear_lut else 1
    txt = f"""fileFormatVersion: 2
guid: {guid_for(name)}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: {mip}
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
  alphaIsTransparency: {a_tr}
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
    textureCompression: {comp}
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
    rgb = np.clip(rgb, 0.0, 1.0); a = np.clip(a, 0.0, 1.0)
    h, w = a.shape
    arr = np.zeros((h, w, 4), dtype=np.uint8)
    arr[..., 0:3] = (rgb * 255.0 + 0.5).astype(np.uint8)
    arr[..., 3] = (a * 255.0 + 0.5).astype(np.uint8)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    Image.fromarray(arr, "RGBA").save(path, optimize=True)

def save_white_alpha(a, path):
    save_rgba(np.ones(a.shape + (3,), np.float32), a, path)

# ── 1. Ton LUT'u ─────────────────────────────────────────────────────────────
def hsv_of(c):
    mx = np.max(c, axis=-1); mn = np.min(c, axis=-1); d = mx - mn
    S = np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0.0)
    r, g, b = c[..., 0], c[..., 1], c[..., 2]
    dd = np.maximum(d, 1e-6)
    h = np.where(mx == r, ((g - b) / dd) % 6, np.where(mx == g, (b - r) / dd + 2, (r - g) / dd + 4)) * 60
    return h, S, mx

def yluma(c):
    return c[..., 0] * 0.2126 + c[..., 1] * 0.7152 + c[..., 2] * 0.0722

def apply_lut(rgb, P):
    """rgb sRGB 0..1 float (...,3) → ayarlanmış sRGB 0..1. LUT üretimi ve simülasyon aynı fonksiyonu kullanır."""
    c = np.clip(rgb, 0, 1).astype(np.float32)
    c = c * P["gain"]
    # 1) parlak uç dizgini (luma üzerinde): V'yi kırpmak yerine Y'yi yumuşat, ton korunur
    Y = yluma(c); t = P["ht"]; C = P["ceil"]; k = P["hk"]
    Yk = np.where(Y > t, C - (C - t) * np.exp(-k * (Y - t) / (C - t)), Y)
    c = c * np.where(Y > 1e-6, Yk / np.maximum(Y, 1e-6), 1.0)[..., None]
    c = np.clip(c, 0, 1.2)
    # 2) canlılık (vibrance): S'yi sabit V'de artır; sıcak tonlar ayrıca; mor tonlar korunur
    hh, S, V = hsv_of(c)
    r, g, b = c[..., 0], c[..., 1], c[..., 2]
    warm = np.clip((r - np.minimum(g, b)) / np.maximum(V, 1e-6) * 1.6, 0, 1)
    wV = smoothstep(P["vlo0"], P["vlo1"], V) * (1 - smoothstep(P["vhi0"], P["vhi1"], V))
    Sv = S * (1 + P["vib"] * wV * (1 - S)) * (1 + (P["sat_warm"] - 1) * warm * wV)
    purple = np.clip(1 - np.minimum(np.abs(hh - 295), np.abs(hh - 295 - 360)) / 45, 0, 1)
    Sv = S + (Sv - S) * (1 - P["purple_guard"] * purple)
    Sv = np.clip(Sv, 0, 1)
    keep = np.where(S > 1e-5, Sv / np.maximum(S, 1e-5), 1.0)
    c = np.clip(V[..., None] - (V[..., None] - c) * keep[..., None], 0, 1)
    # 3) split-tone dolgu: nötr orta tonları biyomun karşıt tonuna çek (sıcak odada soğuk gölge)
    _, S2, V2 = hsv_of(c)
    wN = 1 - smoothstep(P["neu0"], P["neu1"], S2)
    wL = smoothstep(P["lo0"], P["lo1"], V2) * (1 - smoothstep(P["hi0"], P["hi1"], V2))
    amt = P["fill_amt"] * wN * wL
    fill = np.array(P["fill_mul"], dtype=np.float32)
    c = c * (1 + amt[..., None] * (fill[None, :] - 1))
    return np.clip(c, 0, 1)

# 6 biyom LUT parametreleri. Katedral Dalga 10 kareleri üzerinde HUD maskeli simülasyonla kalibre edildi;
# diğerleri reçetedeki (lighting-recipe.md §1) ana/dolgu/aksat renklerinden türetilmiş başlangıç değerleridir.
LUT_PARAMS = {
    "cathedral": dict(gain=1.08, ht=0.76, ceil=0.86, hk=1.5, vib=0.80, vlo0=0.04, vlo1=0.12, vhi0=0.80, vhi1=0.95,
                      sat_warm=0.98, purple_guard=0.92, neu0=0.30, neu1=0.55, lo0=0.10, lo1=0.24, hi0=0.60, hi1=0.86,
                      fill_amt=0.34, fill_mul=(0.66, 0.86, 1.38)),
    "crypt": dict(gain=1.08, ht=0.76, ceil=0.86, hk=1.5, vib=0.86, vlo0=0.04, vlo1=0.12, vhi0=0.80, vhi1=0.95,
                  sat_warm=1.04, purple_guard=0.70, neu0=0.30, neu1=0.55, lo0=0.10, lo1=0.24, hi0=0.60, hi1=0.86,
                  fill_amt=0.38, fill_mul=(0.80, 0.72, 1.38)),
    "belltower": dict(gain=1.08, ht=0.76, ceil=0.86, hk=1.5, vib=0.80, vlo0=0.04, vlo1=0.12, vhi0=0.80, vhi1=0.95,
                      sat_warm=1.14, purple_guard=0.92, neu0=0.28, neu1=0.52, lo0=0.10, lo1=0.24, hi0=0.60, hi1=0.86,
                      fill_amt=0.30, fill_mul=(1.30, 1.00, 0.76)),
    "bonebridges": dict(gain=1.08, ht=0.76, ceil=0.86, hk=1.5, vib=0.78, vlo0=0.04, vlo1=0.12, vhi0=0.80, vhi1=0.95,
                        sat_warm=1.00, purple_guard=0.92, neu0=0.30, neu1=0.55, lo0=0.10, lo1=0.24, hi0=0.60, hi1=0.86,
                        fill_amt=0.32, fill_mul=(0.74, 0.90, 1.26)),
    "acidpit": dict(gain=1.08, ht=0.76, ceil=0.86, hk=1.5, vib=0.90, vlo0=0.04, vlo1=0.12, vhi0=0.80, vhi1=0.95,
                    sat_warm=1.12, purple_guard=0.92, neu0=0.30, neu1=0.55, lo0=0.10, lo1=0.24, hi0=0.60, hi1=0.86,
                    fill_amt=0.36, fill_mul=(0.80, 0.82, 1.36)),
    "timefracture": dict(gain=1.08, ht=0.76, ceil=0.86, hk=1.5, vib=0.82, vlo0=0.04, vlo1=0.12, vhi0=0.80, vhi1=0.95,
                         sat_warm=1.10, purple_guard=0.55, neu0=0.28, neu1=0.52, lo0=0.10, lo1=0.24, hi0=0.60, hi1=0.86,
                         fill_amt=0.26, fill_mul=(1.24, 1.00, 0.80)),
}

def build_lut(P, size=32):
    """32³ LUT → 1024×32 PNG dizisi. x = B*32 + R, y = 31 − G."""
    v = np.arange(size, dtype=np.float32) / (size - 1)
    R, G, B = np.meshgrid(v, v, v, indexing="ij")  # [R,G,B]
    rgb = np.stack([R, G, B], axis=-1).reshape(-1, 3)
    out = apply_lut(rgb, P).reshape(size, size, size, 3)  # [R,G,B,3]
    img = np.zeros((size, size * size, 3), dtype=np.float32)  # satır=31-G, sütun=B*32+R
    for g in range(size):
        row = size - 1 - g
        for b in range(size):
            img[row, b * size:(b + 1) * size, :] = out[:, g, b, :]
    return (np.clip(img, 0, 1) * 255.0 + 0.5).astype(np.uint8)

# ── 2. Vitray pencere (biyom paletli) ────────────────────────────────────────
# Geometri ProceduralTextures.GothicWindow() ile aynı: sivri kemer v>0.66, 3 mullion, 5 transom, gül (0.5, 0.80).
# Biyom paleti: 4 cam tonu (koyu→parlak sıralı) + kurşun kayıt rengi.
VITRAIL = {
    "cathedral":   dict(glass=[(0.56, 0.26, 0.10), (0.78, 0.44, 0.12), (0.86, 0.62, 0.20), (0.84, 0.74, 0.52), (0.24, 0.40, 0.62)], lead=(0.05, 0.04, 0.05), seed=11),
    "crypt":       dict(glass=[(0.46, 0.24, 0.58), (0.62, 0.36, 0.66), (0.80, 0.50, 0.22), (0.70, 0.56, 0.34), (0.38, 0.20, 0.26)], lead=(0.04, 0.03, 0.05), seed=23),
    "belltower":   dict(glass=[(0.34, 0.58, 0.78), (0.44, 0.70, 0.80), (0.62, 0.80, 0.82), (0.78, 0.80, 0.74), (0.74, 0.52, 0.24)], lead=(0.04, 0.05, 0.07), seed=37),
    "bonebridges": dict(glass=[(0.76, 0.62, 0.38), (0.82, 0.72, 0.50), (0.66, 0.46, 0.24), (0.80, 0.78, 0.66), (0.50, 0.36, 0.22)], lead=(0.06, 0.05, 0.04), seed=41),
    "acidpit":     dict(glass=[(0.36, 0.58, 0.18), (0.52, 0.70, 0.22), (0.72, 0.76, 0.28), (0.42, 0.50, 0.20), (0.78, 0.48, 0.16)], lead=(0.04, 0.05, 0.03), seed=53),
    "timefracture":dict(glass=[(0.48, 0.36, 0.72), (0.60, 0.48, 0.82), (0.44, 0.58, 0.80), (0.70, 0.62, 0.80), (0.36, 0.52, 0.64)], lead=(0.04, 0.04, 0.07), seed=67),
}

def vitrail_window(biome, w=256, h=384):
    P = VITRAIL[biome]
    glass = np.array(P["glass"], dtype=np.float32)
    lead = np.array(P["lead"], dtype=np.float32)
    # Unity doku v=0 = PNG alt satırı → satır 0 = v=1 (kemer tepede)
    v, u = np.meshgrid(1.0 - (np.arange(h) + 0.5) / h, (np.arange(w) + 0.5) / w, indexing="ij")
    # pencere gövdesi: sivri kemer
    archH = 0.34
    t = 1.0 - np.clip((v - (1 - archH)) / archH, 0, 1)  # v=1 tepede dar (sivri uç), v=0.66 tabanda geniş
    maxU = np.where(v > 1 - archH, np.sqrt(np.maximum(1 - (1 - t) ** 2, 0)) + 0.02, 1.0)
    du = np.abs(u - 0.5)
    inside = (du <= maxU * 0.46) & (v >= 0.02) & (v <= 0.985)
    # kayıtlar
    bars = np.zeros_like(u)
    for k in (1, 2, 3):
        bars = np.maximum(bars, (np.abs(du - k * 0.115) < 0.014).astype(np.float32))
    for k in range(1, 6):
        bars = np.maximum(bars, (np.abs(v - k * 0.155) < 0.008).astype(np.float32))
    # gül pencere
    gu = (u - 0.5) / 0.17; gv = (v - 0.80) / 0.11
    gr = np.sqrt(gu * gu + gv * gv)
    rose = gr < 1.0
    spoke = np.abs(np.sin(np.arctan2(gv, gu) * 4)) < 0.22
    ring = (np.abs(gr - 0.34) < 0.06) | (gr > 0.93)
    bars = np.where(rose, np.maximum(bars * 0.0, (spoke | ring).astype(np.float32)), bars)
    # cam tonu: hücre başına deterministik seçim
    cx = np.floor(u * 8).astype(int); cy = np.floor(v * 12).astype(int)
    rng_hash = (np.sin(cx * 12.9898 + cy * 78.233 + P["seed"]) * 43758.5453) % 1.0
    idx = np.minimum((rng_hash * len(glass)).astype(int), len(glass) - 1)
    col = glass[idx]
    # cam içi hafif doku ve parlama (merkeze yakın daha parlak)
    tex = fbm(h, w, 6, P["seed"], 3) * 0.16 + 0.84
    glow = 1.0 - 0.32 * (du / 0.46) ** 2 - 0.16 * np.abs(v - 0.55)
    pane = 0.86 + 0.14 * rng_hash
    col = col * (tex * glow * pane)[..., None]
    # gül bölgesi: merkez daha sıcak/parlak, ışınlar dönüşümlü
    rose_col = glass[[2, 0, 2, 4]][((np.floor((np.arctan2(gv, gu) + math.pi) / (2 * math.pi) * 8).astype(int)) % 4)]
    col = np.where(rose[..., None], rose_col * (0.70 + 0.30 * (1 - gr))[..., None] * tex[..., None], col)
    # tepe sınırı: V ≤ 0.82 (beyaza doyma yok)
    mx = col.max(axis=-1, keepdims=True)
    col = col * np.minimum(1.0, 0.82 / np.maximum(mx, 1e-6))
    # kayıtlar koyu kurşun
    col = col * (1 - bars[..., None] * 0.94) + lead[None, None, :] * bars[..., None] * 0.5
    # alfa: cam içinde 0.42–0.78 (kayıt ince, additive'de koyu RGB ışık geçirmez), dışı 0
    a = inside.astype(np.float32) * (0.66 + 0.12 * (1 - gr.clip(0, 1))) * (1 - bars * 0.55)
    a = np.where(rose, inside * (0.74 - 0.20 * gr.clip(0, 1)), a)
    a = a * (0.90 + 0.10 * tex)
    return col.astype(np.float32), np.clip(a, 0, 1)

# ── 3. Vitray zemine düşen leke (beyaz + alfa; renk kodla) ──────────────────
def vitrail_pool(n=512):
    v, u = np.meshgrid((np.arange(n) + 0.5) / n, (np.arange(n) + 0.5) / n, indexing="ij")
    # yamuk: üst dar (kaynak), alt geniş (zemine yayılmış)
    halfw = 0.24 + 0.20 * v
    du = np.abs(u - 0.5)
    body = smoothstep(halfw, halfw * 0.55, du) * smoothstep(0.02, 0.16, v) * smoothstep(0.99, 0.72, v)
    # vitray kayıt gölgeleri: 3 dikey + 4 yatay (yumuşak, perspektifle genişleyen)
    grid = np.ones_like(u)
    for k in (-0.55, 0.0, 0.55):
        grid *= 1 - 0.42 * np.exp(-((u - 0.5 - k * (0.5 + 0.5 * v) * 0.62) / (0.020 + 0.014 * v)) ** 2)
    for k in (0.28, 0.46, 0.64, 0.82):
        grid *= 1 - 0.34 * np.exp(-((v - k) / 0.018) ** 2)
    # leke: düzensiz bulut (tozlu taş)
    cloud = 0.72 + 0.28 * fbm(n, n, 4, 91, 3)
    a = body * grid * cloud
    a = a * 0.92
    return np.clip(a, 0, 1)

# ── 4. Büyü ışığı lekesi (beyaz + alfa) ──────────────────────────────────────
def spell_spill(n=256):
    v, u = np.meshgrid((np.arange(n) + 0.5) / n, (np.arange(n) + 0.5) / n, indexing="ij")
    d = np.sqrt((u - 0.5) ** 2 + (v - 0.5) ** 2) * 2.0
    core = np.exp(-(d / 0.30) ** 2)
    wide = np.exp(-(d / 0.72) ** 2) * 0.55
    grain = 0.78 + 0.22 * fbm(n, n, 5, 7, 3)
    a = np.clip((core + wide) * grain, 0, 1) * smoothstep(1.0, 0.72, d)
    return np.clip(a, 0, 1)

# ── 5. Simülasyon ve ölçüm ───────────────────────────────────────────────────
HUD = [(0, 0, 350, 210), (0, 0, 1280, 78), (930, 0, 1280, 80), (895, 350, 1280, 720), (0, 690, 1280, 720)]
def hud_mask(h, w):
    m = np.zeros((h, w), bool)
    for x0, y0, x1, y1 in HUD:
        m[y0:y1, x0:x1] = True
    return m

def metrics(c):
    """c: float 0..1 (...,3). Ölçüm ziggurat-vfx-metrics-syntax.py ile aynı tanımlar (Y=0..255 luma)."""
    y = yluma(c) * 255.0
    h, S, V = hsv_of(c)
    sel = (S >= 0.40) & (V >= 0.25)
    n = max(int(sel.sum()), 1)
    hh = h[sel]
    warm = (((hh >= 330) | (hh < 12)) | ((hh >= 12) & (hh < 38)) | ((hh >= 38) & (hh < 68))).sum() / n * 100
    cool = (((hh >= 165) & (hh < 200)) | ((hh >= 200) & (hh < 262))).sum() / n * 100
    green = ((hh >= 68) & (hh < 165)).sum() / n * 100
    purple = (((hh >= 262) & (hh < 305)) | ((hh >= 305) & (hh < 330))).sum() / n * 100
    mid = (y >= 25) & (y < 120)
    return dict(med=float(np.median(y)), p90=float(np.percentile(y, 90)), dark=float((y < 12).mean() * 100),
                b220=float((y > 220).mean() * 100), mid40=float(((y >= 40) & (y < 120)).mean() * 100),
                halo=float(((y >= 80) & (y < 165)).mean() * 100), warm=float(warm), cool=float(cool),
                green=float(green), purple=float(purple), midS=float(S[mid].mean()) if mid.any() else 0.0)

def simulate(frames, params, outdir):
    lines = []
    for biome, P in params.items():
        lines.append(f"[{biome}] LUT simülasyonu — HUD maskeli, Dalga 10 kareleri")
        for name, arr in frames.items():
            m = hud_mask(*arr.shape[:2])
            src = arr.astype(np.float32) / 255.0
            dst = src.copy()
            dst[~m] = apply_lut(src[~m], P)
            r0 = metrics(src[~m]); r1 = metrics(dst[~m])
            lines.append("  %-16s med %4.1f→%4.1f  p90 %5.1f→%5.1f  koyu %4.1f→%4.1f  >220 %4.2f→%4.2f  orta40 %4.1f→%4.1f  hale %4.1f→%4.1f  midS %.2f→%.2f  sıcak %4.0f→%4.0f  soğuk %4.0f→%4.0f  yeşil %4.1f→%4.1f  mor %4.1f→%4.1f" % (
                name, r0["med"], r1["med"], r0["p90"], r1["p90"], r0["dark"], r1["dark"], r0["b220"], r1["b220"],
                r0["mid40"], r1["mid40"], r0["halo"], r1["halo"], r0["midS"], r1["midS"], r0["warm"], r1["warm"],
                r0["cool"], r1["cool"], r0["green"], r1["green"], r0["purple"], r1["purple"]))
            if biome == "cathedral" and name in ("room_nave_1", "room_cross_1", "combat_3_cast", "hands_1_idle"):
                out = (np.clip(dst, 0, 1) * 255.0 + 0.5).astype(np.uint8)
                Image.fromarray(out, "RGB").save(os.path.join(outdir, f"lut_cathedral_on_{name}.png"), optimize=True)
        lines.append("")
    return "\n".join(lines)

# ── 6. Önizleme sayfası ──────────────────────────────────────────────────────
def checker(h, w, s=16, a=0.16, b=0.24):
    yy, xx = np.meshgrid(np.arange(h), np.arange(w), indexing="ij")
    return np.where(((xx // s + yy // s) % 2) == 0, a, b).astype(np.float32)

def on_dark(rgb, a, bg=0.07, tint=None):
    base = np.full(rgb.shape[:2] + (3,), bg, dtype=np.float32)
    col = rgb if tint is None else rgb * np.array(tint, dtype=np.float32)[None, None, :]
    return np.clip(base + col * a[..., None], 0, 1)

def main():
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(UNITY, exist_ok=True)
    preview = "--no-preview" not in sys.argv
    made = []

    # LUT'lar
    for biome, P in LUT_PARAMS.items():
        arr = build_lut(P)
        path = os.path.join(UNITY, f"lut_{biome}.png")
        Image.fromarray(arr, "RGB").save(path, optimize=True)
        write_meta(path, linear_lut=True, maxsize=1024)
        made.append(path)
        if preview:
            Image.fromarray(arr, "RGB").resize((1024, 96), Image.NEAREST).save(os.path.join(OUT, f"lut_{biome}_strip.png"))
            # dilim önizlemesi: R→X, G→Y, B = dilimler (32 küçük kare 8×8)
            tiles = []
            for b in range(0, 32, 4):
                tile = arr[31 - np.arange(32)[::-1], b * 32:(b + 1) * 32]  # [G,R]
                tiles.append(np.repeat(np.repeat(tile, 6, 0), 6, 1))
            row = np.concatenate(tiles, axis=1)
            Image.fromarray(row, "RGB").save(os.path.join(OUT, f"lut_{biome}_slices.png"))

    # Vitray pencereler
    win_tiles = []
    for biome in VITRAIL:
        rgb, a = vitrail_window(biome)
        path = os.path.join(UNITY, f"vitrail_{biome}.png")
        save_rgba(rgb, a, path)
        write_meta(path, sRGB=True, alpha_transp=True, maxsize=512)
        made.append(path)
        if preview:
            img = on_dark(rgb, a, bg=0.055)
            Image.fromarray((img * 255 + 0.5).astype(np.uint8), "RGB").save(os.path.join(OUT, f"vitrail_{biome}.png"))
            win_tiles.append((biome, img))

    # Vitray lekesi + büyü lekesi
    pa = vitrail_pool(512)
    p1 = os.path.join(UNITY, "vitrail_pool.png"); save_white_alpha(pa, p1); write_meta(p1, sRGB=True, alpha_transp=True, maxsize=512); made.append(p1)
    sa = spell_spill(256)
    p2 = os.path.join(UNITY, "spell_spill.png"); save_white_alpha(sa, p2); write_meta(p2, sRGB=True, alpha_transp=True, maxsize=256); made.append(p2)
    if preview:
        tint_cat = np.array([0.86, 0.62, 0.30])
        Image.fromarray((on_dark(np.ones((512, 512, 3), np.float32), pa, bg=0.10, tint=tint_cat) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, "vitrail_pool.png"))
        Image.fromarray((on_dark(np.ones((256, 256, 3), np.float32), sa, bg=0.10, tint=np.array([1.0, 0.55, 0.25])) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, "spell_spill.png"))

    # Simülasyon + contact sheet
    frames = {}
    for n in ("room_nave_1", "room_cross_1", "room_lshape_1", "combat_3_cast", "hands_1_idle", "room_pit_1", "room_octagon_2"):
        fp = os.path.join(WAVE10, n + ".png")
        if os.path.exists(fp):
            frames[n] = np.array(Image.open(fp).convert("RGB"))
    if preview and frames:
        txt = simulate(frames, LUT_PARAMS, OUT)
        with open(os.path.join(OUT, "lut_simulation.txt"), "w", newline="\n") as f:
            f.write(txt + "\n")
        print(txt)

        # contact sheet: üst sıra 6 vitray; alt sıra leke + büyü lekesi + 2 LUT dilim şeridi
        W, H = 256 * 6, 384 + 300
        sheet = Image.new("RGB", (W, H), (14, 12, 16))
        for i, (biome, img) in enumerate(win_tiles):
            sheet.paste(Image.fromarray((img * 255 + 0.5).astype(np.uint8), "RGB").resize((256, 384), Image.LANCZOS), (i * 256, 0))
        y0 = 384 + 6
        pool_prev = on_dark(np.ones((512, 512, 3), np.float32), pa, bg=0.10, tint=tint_cat)
        sheet.paste(Image.fromarray((pool_prev * 255 + 0.5).astype(np.uint8)).resize((280, 280), Image.LANCZOS), (8, y0))
        spill_prev = on_dark(np.ones((256, 256, 3), np.float32), sa, bg=0.10, tint=np.array([1.0, 0.55, 0.25]))
        sheet.paste(Image.fromarray((spill_prev * 255 + 0.5).astype(np.uint8)).resize((280, 280), Image.LANCZOS), (300, y0))
        x0 = 596
        for biome in ("cathedral", "crypt", "belltower", "bonebridges", "acidpit", "timefracture"):
            arr = build_lut(LUT_PARAMS[biome])
            strip = Image.fromarray(arr, "RGB").resize((430, 34), Image.NEAREST)
            sheet.paste(strip, (x0, y0 + 6 + (list(LUT_PARAMS).index(biome) % 6) * 0)) if False else None
        # LUT şeritleri 3 sütun × 2 satır
        for k, biome in enumerate(LUT_PARAMS):
            arr = build_lut(LUT_PARAMS[biome])
            strip = Image.fromarray(arr, "RGB").resize((404, 40), Image.NEAREST)
            cx0 = 596 + (k % 2) * 416
            cy0 = y0 + 10 + (k // 2) * 88
            sheet.paste(strip, (cx0, cy0))
            d = ImageDraw.Draw(sheet)
            d.text((cx0 + 4, cy0 + 46), biome, fill=(220, 210, 200))
        sheet.save(os.path.join(OUT, "_contact_sheet_wave2.png"), optimize=True)

    print(f"yazıldı: {len(made)} varlık + meta → {UNITY}")
    for p in made:
        print("  ", os.path.basename(p), os.path.getsize(p), "bayt")

if __name__ == "__main__":
    main()
