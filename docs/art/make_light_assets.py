#!/usr/bin/env python3
"""
Hexwrath — ışık/atmosfer varlıkları (Syntax).
Üretir (beyaz RGB + alfa maske; renk kodla _BaseColor ile verilir):
  unity/Assets/Resources/Art/Light/
    shaft_cone.png     256×512  dikey ışık huzmesi konisi (üst dar parlak, alt geniş yumuşak sönüm)
    shaft_godray.png   256×512  eğik pencere/çatı huzmesi (yumuşak kenar + iç toz şeritleri)
    dust_speck.png      64×64   tek toz zerresi
    dust_swirl.png     128×128  dönen toz kıvrımı (billboard)
    oculus_ring.png    512×512  okulus / ışık halkası (dış halka + iç çekirdek + taş dişleri)
    pool_radial.png    256×256  zemin ışık havuzu (yatay quad)
    halo_soft.png      256×256  kaynak çevresi halesi (çekirdek + geniş sönümlü hale)
    halo_streak.png    256×256  ince yatay ışık şeridi
    cookie_grate.png   256×256  GRİ ışık cookie'si: parmaklık/mazgal
    cookie_windows.png 256×256  GRİ ışık cookie'si: gül pencere
    cookie_fan.png     256×256  GRİ ışık cookie'si: yelpaze tonoz kaburgaları
  docs/art/lighting-preview/
    _contact_sheet.png  iletişim sayfası (koyu zemin, biyom renkleriyle)
    <ad>_preview.png    tek tek önizleme
Cookie'ler hariç hepsi RGB=255 + alfa; cookie'ler R=G=B gri (beyaz=ışık geçer).
Kullanım: python3 docs/art/make_light_assets.py [--no-unity]
"""
import os, sys, hashlib, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
UNITY = os.path.join(ROOT, "unity", "Assets", "Resources", "Art", "Light")
OUT = os.path.join(ROOT, "docs", "art", "lighting-preview")


def save_alpha(a, path):
    a = np.clip(a, 0.0, 1.0)
    h, w = a.shape
    rgba = np.zeros((h, w, 4), dtype=np.uint8)
    rgba[..., 0:3] = 255
    rgba[..., 3] = (a * 255.0 + 0.5).astype(np.uint8)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    Image.fromarray(rgba, "RGBA").save(path, optimize=True)


def save_gray(g, path):
    g = np.clip(g, 0.0, 1.0)
    v = (g * 255.0 + 0.5).astype(np.uint8)
    rgb = np.dstack([v, v, v])
    os.makedirs(os.path.dirname(path), exist_ok=True)
    Image.fromarray(rgb, "RGB").save(path, optimize=True)


def meta(png_path, wu, wv, cookie=False, maxsize=512):
    name = os.path.basename(png_path)
    guid = hashlib.md5(("hexwrath-light-" + name).encode()).hexdigest()
    txt = f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: {'0' if cookie else '1'}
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
    wrapU: {wu}
    wrapV: {wv}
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
  cookieLightType: {'2' if cookie else '0'}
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


# ── 1. Huzme konisi 256×512 (üst dar parlak → alt geniş sönük) ────────────────
def shaft_cone(w=256, h=512):
    y = np.linspace(0, 1, h)[:, None]            # 0 üst (kaynak), 1 alt (zemin)
    x = np.linspace(-1, 1, w)[None, :]
    rad = 0.14 + 0.74 * np.power(y, 0.92)        # üstte 0,14 → altta 0,88
    d = np.abs(x) / np.maximum(rad, 1e-4)
    edge = np.power(1.0 - smoothstep(0.25, 1.0, d), 1.6)
    fall = np.power(1.0 - y, 1.35) * (0.25 + 0.75 * smoothstep(0.0, 0.06, y))
    n = fbm(h, w, 3, 11, octaves=3, aniso_x=3.0, aniso_y=0.5)
    a = edge * fall * (0.80 + 0.20 * n)
    a *= smoothstep(0.0, 0.03, y)
    a *= 1.0 - smoothstep(0.86, 1.0, np.abs(x))
    a *= smoothstep(1.0, 0.94, y)
    return a.astype(np.float32)


# ── 2. Eğik godray 256×512 ──────────────────────────────────────────────────
def shaft_godray(w=256, h=512):
    y = np.linspace(0, 1, h)[:, None]
    x = np.linspace(-1, 1, w)[None, :]
    xx = x - 0.10 * y
    lanes = np.zeros((h, w), np.float32)
    for c, wd, amp in ((-0.42, 0.20, 0.75), (0.0, 0.26, 1.0), (0.44, 0.18, 0.62), (-0.78, 0.10, 0.35), (0.80, 0.10, 0.30)):
        lanes += amp * np.exp(-0.5 * ((xx - c) / (wd * (0.7 + 0.5 * y))) ** 2)
    lanes = np.clip(lanes, 0, 1.0)
    fall = np.power(1.0 - y, 1.15) * (0.35 + 0.65 * smoothstep(0.0, 0.07, y))
    n = fbm(h, w, 2.5, 23, octaves=3, aniso_x=4.0, aniso_y=0.35)
    a = lanes * fall * (0.72 + 0.28 * n)
    a *= 1.0 - smoothstep(0.90, 1.0, np.abs(x))
    a *= smoothstep(1.0, 0.93, y)
    return a.astype(np.float32)


# ── 3. Toz zerresi 64×64 ─────────────────────────────────────────────────────
def dust_speck(n=64):
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    cx = cy = (n - 1) / 2.0
    r = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2) / (n * 0.5)
    core = np.exp(-(r / 0.30) ** 2)
    halo = 0.35 * np.exp(-(r / 0.62) ** 2)
    ang = np.arctan2(yy - cy, xx - cx)
    wob = 1.0 + 0.10 * np.sin(ang * 3.0 + 0.7) + 0.06 * np.sin(ang * 5.0 + 2.1)
    a = (core + halo) * wob
    a *= 1.0 - smoothstep(0.80, 1.0, r)
    return np.clip(a / a.max(), 0, 1).astype(np.float32)


# ── 4. Dönen toz kıvrımı 128×128 ────────────────────────────────────────────
def dust_swirl(n=128):
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    cx = cy = (n - 1) / 2.0
    dx = (xx - cx) / (n * 0.5); dy = (yy - cy) / (n * 0.5)
    r = np.sqrt(dx * dx + dy * dy)
    th = np.arctan2(dy, dx)
    arms = np.zeros((n, n), np.float32)
    for k in range(2):
        s = np.sin(2.0 * (th - k * math.pi) + 4.2 * np.log(r + 0.08))
        arms += np.power(np.clip(0.5 + 0.5 * s, 0, 1), 3.0)
    arms = np.clip(arms, 0, 1)
    fall = np.exp(-(r / 0.52) ** 2) * smoothstep(0.04, 0.22, r)
    nz = fbm(n, n, 4, 41, octaves=3)
    a = arms * fall * (0.65 + 0.35 * nz)
    a *= 1.0 - smoothstep(0.82, 1.0, r)
    return np.clip(a / a.max(), 0, 1).astype(np.float32)


# ── 5. Okulus / ışık halkası 512×512 ────────────────────────────────────────
def oculus_ring(n=512):
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    cx = cy = (n - 1) / 2.0
    dx = (xx - cx) / (n * 0.5); dy = (yy - cy) / (n * 0.5)
    r = np.sqrt(dx * dx + dy * dy)
    th = np.arctan2(dy, dx)
    ring = np.exp(-((r - 0.70) / 0.070) ** 2)
    ring_inner = 0.55 * np.exp(-((r - 0.585) / 0.022) ** 2)
    core = 0.85 * np.exp(-(r / 0.30) ** 2.4)
    core_hot = 0.55 * np.exp(-(r / 0.12) ** 2)
    teeth = 0.5 + 0.5 * np.cos(th * 16.0)
    teeth = smoothstep(0.15, 0.55, teeth)
    ring_teeth = ring * (0.35 + 0.65 * teeth)
    rays = np.zeros((n, n), np.float32)
    for i in range(12):
        a0 = i * (2 * math.pi / 12) + 0.13
        da = np.abs(np.angle(np.exp(1j * (th - a0))))
        rays += np.exp(-(da / 0.085) ** 2) * np.exp(-((r - 0.80) / 0.085) ** 2)
    rays = np.clip(rays, 0, 1) * 0.42
    halo = 0.22 * np.exp(-((r - 0.58) / 0.42) ** 2)
    a = ring_teeth + ring_inner + core + core_hot + rays + halo
    a *= 1.0 - smoothstep(0.92, 1.0, r)
    return np.clip(a / a.max(), 0, 1).astype(np.float32)


# ── 6. Zemin ışık havuzu 256×256 ────────────────────────────────────────────
def pool_radial(n=256):
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    c = (n - 1) / 2.0
    r = np.sqrt((xx - c) ** 2 + (yy - c) ** 2) / (n * 0.5)
    a = np.exp(-(r / 0.42) ** 2.2) * 0.85 + 0.15 * np.exp(-(r / 0.72) ** 2)
    a *= 1.0 - smoothstep(0.86, 1.0, r)
    return np.clip(a / a.max(), 0, 1).astype(np.float32)


# ── 7. Kaynak çevresi halesi 256×256 ────────────────────────────────────────
def halo_soft(n=256):
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    c = (n - 1) / 2.0
    r = np.sqrt((xx - c) ** 2 + (yy - c) ** 2) / (n * 0.5)
    a = 0.55 * np.exp(-(r / 0.11) ** 2) + 0.45 * np.exp(-(r / 0.38) ** 1.7) + 0.10 * np.exp(-(r / 0.66) ** 2)
    a *= 1.0 - smoothstep(0.88, 1.0, r)
    return np.clip(a / a.max(), 0, 1).astype(np.float32)


# ── 8. İnce ışık şeridi 256×256 (yatay) ────────────────────────────────────
def halo_streak(n=256):
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    c = (n - 1) / 2.0
    u = (xx - c) / (n * 0.5)
    v = (yy - c) / (n * 0.5)
    across = np.exp(-(v / 0.085) ** 2) + 0.35 * np.exp(-(v / 0.24) ** 2)
    along = np.power(np.clip(1.0 - np.abs(u), 0, 1), 1.3)
    a = across * along
    a *= 1.0 - smoothstep(0.92, 1.0, np.abs(u))
    return np.clip(a / a.max(), 0, 1).astype(np.float32)


# ── 9–11. GRİ ışık cookie'leri 256×256 (beyaz = ışık geçer) ─────────────────
def _cookie_finish(g, blur=1.2):
    im = Image.fromarray((np.clip(g, 0, 1) * 255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(blur))
    g = np.asarray(im, dtype=np.float32) / 255.0
    n = g.shape[0]
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    c = (n - 1) / 2.0
    r = np.sqrt((xx - c) ** 2 + (yy - c) ** 2) / (n * 0.5)
    g *= 1.0 - smoothstep(0.80, 1.0, r)
    return g


def cookie_grate(n=256):
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    u = xx / (n - 1); v = yy / (n - 1)
    bars = 7
    sx = np.abs(np.sin(math.pi * u * bars))
    gap = smoothstep(0.16, 0.42, sx)
    cross = np.ones((n, n), np.float32)
    for c in (0.34, 0.66):
        cross *= 1.0 - np.exp(-((v - c) / 0.028) ** 2)
    nz = fbm(n, n, 5, 61, octaves=3)
    g = gap * cross * (0.82 + 0.18 * nz)
    return _cookie_finish(g, 1.0)


def cookie_windows(n=256):
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    c = (n - 1) / 2.0
    dx = (xx - c) / (n * 0.5); dy = (yy - c) / (n * 0.5)
    r = np.sqrt(dx * dx + dy * dy)
    th = np.arctan2(dy, dx)
    ring = 1.0 - smoothstep(0.58, 0.66, r) + smoothstep(0.80, 0.90, r)
    ring *= 1.0 - smoothstep(0.86, 0.95, r)
    petal = smoothstep(0.0, 0.08, 0.5 + 0.5 * np.cos(th * 8.0) - 0.22)
    ring *= (0.35 + 0.65 * petal)
    glass = (1.0 - smoothstep(0.10, 0.18, r))
    for i in range(8):
        a0 = i * (math.pi / 4.0) + math.pi / 8.0
        da = np.abs(np.angle(np.exp(1j * (th - a0))))
        glass += np.exp(-(da / 0.14) ** 2) * smoothstep(0.12, 0.22, r) * (1.0 - smoothstep(0.46, 0.56, r))
    glass = np.clip(glass, 0, 1)
    nz = fbm(n, n, 6, 77, octaves=3)
    g = np.clip(ring * (0.80 + 0.20 * nz) + glass * 0.92, 0, 1)
    return _cookie_finish(g, 1.0)


def cookie_fan(n=256):
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    u = xx / (n - 1); v = yy / (n - 1)
    ribs = np.ones((n, n), np.float32)
    for k in range(5):
        rr = 0.28 + 0.13 * k
        dist = np.sqrt((u - 0.5) ** 2 + (v - 0.95) ** 2)
        ribs *= 1.0 - np.exp(-((dist - rr) / 0.022) ** 2)
    for k in range(4):
        uc = 0.24 + 0.17 * k
        ribs *= 1.0 - 0.55 * np.exp(-((u - uc) / 0.016) ** 2)
    nz = fbm(n, n, 5, 91, octaves=3)
    g = ribs * (0.82 + 0.18 * nz) * smoothstep(0.0, 0.12, v)
    return _cookie_finish(g, 1.0)


def main():
    to_unity = "--no-unity" not in sys.argv
    os.makedirs(OUT, exist_ok=True)
    assets = []  # (name, arr, wrapU, wrapV, cookie, maxsize)

    cone = shaft_cone(); assets.append(("shaft_cone", cone, 1, 0, False, 512))
    god = shaft_godray(); assets.append(("shaft_godray", god, 1, 0, False, 512))
    speck = dust_speck(); assets.append(("dust_speck", speck, 1, 1, False, 64))
    swirl = dust_swirl(); assets.append(("dust_swirl", swirl, 1, 1, False, 128))
    ocu = oculus_ring(); assets.append(("oculus_ring", ocu, 1, 1, False, 512))
    pool = pool_radial(); assets.append(("pool_radial", pool, 1, 1, False, 256))
    halo = halo_soft(); assets.append(("halo_soft", halo, 1, 1, False, 256))
    streak = halo_streak(); assets.append(("halo_streak", streak, 1, 1, False, 256))
    cg = cookie_grate(); assets.append(("cookie_grate", cg, 1, 1, True, 256))
    cw = cookie_windows(); assets.append(("cookie_windows", cw, 1, 1, True, 256))
    cf = cookie_fan(); assets.append(("cookie_fan", cf, 1, 1, True, 256))

    for name, arr, wu, wv, cookie, ms in assets:
        fn = name + ".png"
        if cookie:
            save_gray(arr, os.path.join(OUT, fn))
            if to_unity:
                p = os.path.join(UNITY, fn); save_gray(arr, p); meta(p, wu, wv, True, ms)
        else:
            save_alpha(arr, os.path.join(OUT, fn))
            if to_unity:
                p = os.path.join(UNITY, fn); save_alpha(arr, p); meta(p, wu, wv, False, ms)
        print(f"{name:16s} {arr.shape[1]}x{arr.shape[0]}  max {arr.max():.2f}  mean {arr.mean():.3f}")

    def preview_alpha(arr, color, bg=(16, 13, 20), gain=1.0):
        c = np.array(color, np.float32) / 255.0
        b = np.array(bg, np.float32) / 255.0
        rgb = np.clip(b[None, None, :] + arr[..., None] * c[None, None, :] * gain, 0, 1)
        return (rgb * 255).astype(np.uint8)

    def preview_gray(arr, bg=(16, 13, 20), light=(255, 200, 130)):
        l = np.array(light, np.float32) / 255.0
        b = np.array(bg, np.float32) / 255.0
        rgb = np.clip(b[None, None, :] + arr[..., None] * l[None, None, :], 0, 1)
        return (rgb * 255).astype(np.uint8)

    tiles = [
        ("shaft_cone", preview_alpha(cone, (223, 139, 73)), "shaft_cone (katedral kor)"),
        ("shaft_godray", preview_alpha(god, (168, 213, 74), bg=(20, 26, 16)), "shaft_godray (asit)"),
        ("oculus_ring", preview_alpha(ocu, (255, 220, 160), bg=(18, 14, 20)), "oculus_ring (okulus)"),
        ("halo_soft", preview_alpha(halo, (255, 180, 100)), "halo_soft"),
        ("halo_streak", preview_alpha(streak, (255, 200, 120)), "halo_streak"),
        ("pool_radial", preview_alpha(pool, (255, 170, 90)), "pool_radial"),
        ("dust_speck", preview_alpha(speck, (255, 230, 190)), "dust_speck"),
        ("dust_swirl", preview_alpha(swirl, (200, 180, 230), bg=(14, 12, 20)), "dust_swirl"),
        ("cookie_grate", preview_gray(cg), "cookie_grate (gri)"),
        ("cookie_windows", preview_gray(cw), "cookie_windows (gri)"),
        ("cookie_fan", preview_gray(cf), "cookie_fan (gri)"),
    ]
    for name, rgb, _ in tiles:
        Image.fromarray(rgb, "RGB").save(os.path.join(OUT, name + "_preview.png"), optimize=True)
    cell = 256; cols = 4; rows = (len(tiles) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * cell, rows * cell), (10, 8, 12))
    dr = ImageDraw.Draw(sheet)
    for i, (name, rgb, label) in enumerate(tiles):
        im = Image.fromarray(rgb, "RGB").resize((cell, cell), Image.LANCZOS)
        x = (i % cols) * cell; y = (i // cols) * cell
        sheet.paste(im, (x, y))
        dr.rectangle([x, y, x + cell - 1, y + cell - 1], outline=(40, 34, 44))
        dr.text((x + 6, y + 6), label, fill=(210, 200, 190))
    sheet.save(os.path.join(OUT, "_contact_sheet.png"), optimize=True)
    print("preview ->", os.path.join(OUT, "_contact_sheet.png"))


if __name__ == "__main__":
    main()
