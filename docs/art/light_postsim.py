#!/usr/bin/env python3
"""Hexwrath — URP 17 post zinciri ileri/geri simülatörü (wave3 ışık dengesi ayarı için).

Neden: kareler Unity bulut hattından geliyor; bir ayarı denemek için build beklemek yerine
kareyi post zincirinden geri çözüp (sahne lineer ışığı), yeni ayarla ileri sürmek.

Zincir (PC_RPAsset / Mobile_RPAsset: m_ColorGradingMode 0 = LDR grading; ArenaBuilder profili:
Tonemapping = ACES; HookPostProcessing: ColorAdjustments + Bloom + Vignette + FilmGrain + Chroma + WB + ColorLookup):

  frame_srgb = sRGB( InternalLut( UserLut( sRGB( ACES( scene_lin * 2^postExposure ) ) ) ) )

  * postExposure: ColorAdjustments.postExposure = tema.exposure + CalExp (+ boss cezası), EV → çarpan 2^EV.
  * ACES: Color.hlsl AcesTonemap (glow + red modifier + ACEScg + RRT/ODT fit + darkSurround + ODT sat).
  * UserLut: Resources/Art/Light/lut_<tema>.png, 1024×32 = 32³, x = B*32 + R, y = 31 − G, sRGB uzayında trilineer.
  * InternalLut (LutBuilderLdr): kontrast LogC uzayında ACEScc_MIDGRAY 0.4135884 çevresinde (k = 1 + kontrast/100),
    sonra doygunluk lineer uzayda (lum + sat*(c−lum)), sonuç [0,1] lineer. LUT 8-bit lineer (R8G8B8A8_UNorm).
  * Vignette 0.22 lineer çarpanı köşede ~%1,2 ((1−0,0242)^0,48) → simüle edilmez.
  * Bloom, film greni, kromatik sapma: simüle edilmez (küçük / eşik üstü piksellerde).

Kullanım:
  python3 docs/art/light_postsim.py selftest
  python3 docs/art/light_postsim.py sweep   <klasör> [--n 8] [--gain ...] [--add ...] [--ev ...] [--con ...] [--vcw ...]
  python3 docs/art/light_postsim.py table   <klasör> [--n 8] --gain G --add A --ev EV --con C --vcw W [--out dosya]
"""
import os, sys, glob
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
LUT_DIR = os.path.join(ROOT, "unity", "Assets", "Resources", "Art", "Light")


# ── sRGB ─────────────────────────────────────────────────────────────────────
def srgb_to_lin(c):
    c = np.clip(c, 0.0, None)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def lin_to_srgb(c):
    c = np.clip(c, 0.0, None)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(np.maximum(c, 1e-9), 1 / 2.4) - 0.055)


# ── ACES LogC (Color.hlsl LinearToLogC_Precise) ──────────────────────────────
LC_CUT, LC_A, LC_B, LC_C, LC_D, LC_E, LC_F = 0.011361, 5.555556, 0.047996, 0.244161, 0.386036, 5.301883, 0.092819
ACESCC_MIDGRAY = 0.4135884


def logc(x):
    x = np.maximum(x, 0.0)
    return np.where(x > LC_CUT, LC_C * np.log10(np.maximum(LC_A * x + LC_B, 1e-9)) + LC_D, LC_E * x + LC_F)


def logc_inv(x):
    return np.where(x > LC_E * LC_CUT + LC_F, (np.power(10.0, (x - LC_D) / LC_C) - LC_B) / LC_A, (x - LC_F) / LC_E)


# ── ACES tonemap (Color.hlsl AcesTonemap + ACES.hlsl) ────────────────────────
S2AP0 = np.array([[0.4397010, 0.3829780, 0.1773350],
                  [0.0897923, 0.8134230, 0.0967616],
                  [0.0175440, 0.1115440, 0.8707040]], np.float32)
AP0_2_AP1 = np.array([[1.4514393161, -0.2365107469, -0.2149285693],
                      [-0.0765537734, 1.1762296998, -0.0996759264],
                      [0.0083161484, -0.0060324498, 0.9977163014]], np.float32)
AP1_RGB2Y = np.array([0.272229, 0.674082, 0.0536895], np.float32)
AP1_2_XYZ = np.array([[0.6624541811, 0.1340042065, 0.1561876870],
                      [0.2722287168, 0.6740817658, 0.0536895174],
                      [-0.0055746495, 0.0040607335, 1.0103391003]], np.float32)
XYZ_2_AP1 = np.array([[1.6410233797, -0.3248032942, -0.2364246952],
                      [-0.6636628587, 1.6153315917, 0.0167563477],
                      [0.0117218943, -0.0082844420, 0.9883948585]], np.float32)
D60_2_D65 = np.array([[0.98722400, -0.00611327, 0.0159533],
                      [-0.00759836, 1.00186000, 0.0053302],
                      [0.00307257, -0.00509595, 1.0816800]], np.float32)
XYZ_2_REC709 = np.array([[3.2409699419, -1.5373831776, -0.4986107603],
                         [-0.9692436363, 1.8759675015, 0.0415550574],
                         [0.0556300797, -0.2039769589, 1.0569715142]], np.float32)
LUMA = np.array([0.2126, 0.7152, 0.0722], np.float32)


def _smoothstep01(x):
    t = np.clip(x, 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def _lum(c):
    return c @ LUMA


def aces_tm(x):
    """Color.hlsl AcesTonemap (TONEMAPPING_USE_FULL_ACES 0). Girdi lineer sRGB → çıktı lineer [0,1] (kırpılmamış)."""
    x = np.maximum(x, 0.0).astype(np.float32)
    aces = x @ S2AP0.T
    mi = aces.min(-1)
    ma = aces.max(-1)
    sat = (np.maximum(ma, 1e-4) - np.maximum(mi, 1e-4)) / np.maximum(ma, 1e-2)
    r, g, b = aces[..., 0], aces[..., 1], aces[..., 2]
    k = np.maximum(b * (b - g) + g * (g - r) + r * (r - b), 0.0)
    yc = (r + g + b + 1.75 * np.sqrt(k)) / 3.0
    xs = (sat - 0.4) / 0.2
    t = np.maximum(1.0 - np.abs(xs / 2.0), 0.0)
    s = (1.0 + np.sign(xs) * (1.0 - t * t)) / 2.0
    gain = 0.05 * s
    mid = 0.08
    glow = np.where(yc <= (2.0 / 3.0) * mid, gain,
                    np.where(yc >= 2.0 * mid, 0.0, gain * (mid / np.maximum(yc, 1e-6) - 0.5)))
    aces = aces * (1.0 + glow)[..., None]
    # red modifier
    r, g, b = aces[..., 0], aces[..., 1], aces[..., 2]
    hue = np.where((r == g) & (g == b), 0.0,
                   (180.0 / np.pi) * np.arctan2(np.sqrt(3.0) * (g - b), 2.0 * r - g - b))
    hue = np.where(hue < 0.0, hue + 360.0, hue)
    cen = np.where(hue < -180.0, hue + 360.0, hue)
    cen = np.where(cen > 180.0, cen - 360.0, cen)
    hw = _smoothstep01(1.0 - np.abs(2.0 * cen / 135.0))
    hw = hw * hw
    aces[..., 0] = r + hw * sat * (0.03 - r) * (1.0 - 0.82)
    # ACES → ACEScg, global desat
    acescg = np.maximum(aces @ AP0_2_AP1.T, 0.0)
    Y = acescg @ AP1_RGB2Y
    acescg = Y[..., None] + 0.96 * (acescg - Y[..., None])
    a, bb, c, d, e = 0.0245786, 0.000090537, 0.983729, 0.4329510, 0.238081
    rgb = (acescg * (acescg + a) - bb) / (acescg * (c * acescg + d) + e)
    # darkSurround_to_dimSurround
    XYZ = rgb @ AP1_2_XYZ.T
    div = np.maximum(XYZ.sum(-1), 1e-4)
    xy = XYZ[..., 0] / div
    yy = XYZ[..., 1] / div
    Yc = np.power(np.clip(XYZ[..., 1], 0.0, None), 0.9811)
    m = Yc / np.maximum(yy, 1e-4)
    XYZ2 = np.stack([xy * m, Yc, (1.0 - xy - yy) * m], -1)
    lin = XYZ2 @ XYZ_2_AP1.T
    Y = lin @ AP1_RGB2Y
    lin = Y[..., None] + 0.93 * (lin - Y[..., None])
    XYZ = lin @ AP1_2_XYZ.T
    XYZ = XYZ @ D60_2_D65.T
    out = XYZ @ XYZ_2_REC709.T
    return out.astype(np.float32)


def aces_inv(y, iters=7):
    """ACES çıktısından lineer sahne girdisini geri çözme: damped Gauss-Newton (3×3, sayısal Jacobian).

    ACES kanalları matrislerle karıştırdığı için kanal başına oran iterasyonu ıraksıyor; GN yakınsar.
    """
    shp = y.shape
    y = np.clip(y, 0.0, 1.0).astype(np.float32).reshape(-1, 3)
    x = np.clip(y * 2.4 + 0.004, 0.0, 64.0).astype(np.float32)
    I3 = np.eye(3, dtype=np.float32)
    for _ in range(iters):
        f = aces_tm(x)
        r = f - y
        J = np.empty(x.shape[:-1] + (3, 3), np.float32)
        for j in range(3):
            e = np.zeros_like(x)
            e[..., j] = x[..., j] * 0.02 + 1e-4
            J[..., :, j] = (aces_tm(x + e) - f) / e[..., j:j + 1]
        JTJ = np.einsum('...ki,...kj->...ij', J, J)
        JTr = np.einsum('...ki,...k->...i', J, r)
        tr = np.trace(JTJ, axis1=-2, axis2=-1)
        lam = (1e-4 * tr + 1e-9)[..., None, None]
        step = np.linalg.solve(JTJ + lam * I3, -JTr[..., None])[..., 0]
        x = np.clip(x + step, 0.0, 64.0)
    return x.reshape(shp)


# ── Kullanıcı LUT (32³, 1024×32 şerit) ──────────────────────────────────────
_N = 32
_LUT_CACHE = {}


def load_lut(theme):
    """1024×32 PNG → tab[r, g, b] (32³, 0..1)."""
    if theme in _LUT_CACHE:
        return _LUT_CACHE[theme]
    im = Image.open(os.path.join(LUT_DIR, "lut_%s.png" % theme)).convert("RGB")
    a = np.asarray(im, np.float32) / 255.0  # (32, 1024, 3): satır = 31−G, sütun = B*32+R
    tab = np.zeros((_N, _N, _N, 3), np.float32)
    for g in range(_N):
        row = a[_N - 1 - g].reshape(_N, _N, 3)   # [b, r, 3]
        tab[:, g, :, :] = row.transpose(1, 0, 2)
    _LUT_CACHE[theme] = tab
    return tab


def trilinear(tab, x):
    f = np.clip(x, 0.0, 1.0) * (_N - 1)
    i0 = np.clip(f.astype(np.int32), 0, _N - 2)
    w = f - i0
    R0, G0, B0 = i0[..., 0], i0[..., 1], i0[..., 2]
    wR, wG, wB = w[..., 0:1], w[..., 1:2], w[..., 2:3]
    out = 0
    for dr in (0, 1):
        for dg in (0, 1):
            for db in (0, 1):
                out = out + ((wR if dr else 1 - wR) * (wG if dg else 1 - wG) * (wB if db else 1 - wB)) * tab[R0 + dr, G0 + dg, B0 + db]
    return out.astype(np.float32)


_INV_CACHE = {}


def invert_tab(tab_key, iters=80, damp=0.8):
    if tab_key in _INV_CACHE:
        return _INV_CACHE[tab_key]
    tab = load_lut(tab_key)
    v = np.linspace(0, 1, _N, dtype=np.float32)
    R, G, B = np.meshgrid(v, v, v, indexing="ij")
    c = np.stack([R, G, B], -1).reshape(-1, 3)
    x = c.copy()
    for _ in range(iters):
        x = np.clip(x + damp * (c - trilinear(tab, x)), 0.0, 1.0)
    _INV_CACHE[tab_key] = x.reshape(_N, _N, _N, 3).astype(np.float32)
    return _INV_CACHE[tab_key]


# ── İç LUT (LutBuilderLdr): kontrast LogC + doygunluk lineer ─────────────────
def internal_grade(c, contrast_value, sat_value):
    k = 1.0 + contrast_value / 100.0
    c = np.maximum(c, 0.0)
    lc = (logc(c) - ACESCC_MIDGRAY) * k + ACESCC_MIDGRAY
    lin = np.maximum(logc_inv(lc), 0.0)
    Y = _lum(lin)
    lin = Y[..., None] + (1.0 + sat_value / 100.0) * (lin - Y[..., None])
    return np.clip(lin, 0.0, 1.0)


def internal_grade_inv(c, contrast_value, sat_value):
    """c: lineer [0,1] (iç LUT çıkışı) → iç LUT girişi."""
    c = np.clip(c, 0.0, 1.0)
    Y = _lum(c)
    lin = np.maximum(Y[..., None] + (c - Y[..., None]) / (1.0 + sat_value / 100.0), 0.0)
    k = 1.0 + contrast_value / 100.0
    lc = (logc(lin) - ACESCC_MIDGRAY) / k + ACESCC_MIDGRAY
    return np.maximum(logc_inv(lc), 0.0)


# ── Bant ölçümü (light_wave3_bands.py ile aynı tanım) ───────────────────────
HUD_HEX = [(0, 0, 350, 210), (0, 0, 1280, 78), (930, 0, 1280, 80), (895, 350, 1280, 720), (0, 690, 1280, 720)]


def hud_mask(w=160, h=90):
    m = np.zeros((h, w), dtype=bool)
    sx, sy = w / 1280.0, h / 720.0
    for (x0, y0, x1, y1) in HUD_HEX:
        m[int(round(y0 * sy)):int(round(y1 * sy)), int(round(x0 * sx)):int(round(x1 * sx))] = True
    return m


_MASK = hud_mask()


def bands_from_srgb(img):
    """img: (H,W,3) float 0..1 sRGB → 160×90'a indirip HUD dışı bantlar."""
    im = Image.fromarray((np.clip(img, 0, 1) * 255.0 + 0.5).astype(np.uint8), "RGB").resize((160, 90), Image.BOX)
    L = _lum(np.asarray(im, np.float64))[~_MASK]
    return dict(med=float(np.median(L)), p5=float(np.percentile(L, 5)), p90=float(np.percentile(L, 90)),
                dark=float((L < 40).mean() * 100), mid=float(((L >= 40) & (L <= 120)).mean() * 100),
                hi=float((L > 120).mean() * 100), p220=float((L > 220).mean() * 100))


def load_frame(path, size=(640, 360)):
    return np.asarray(Image.open(path).convert("RGB").resize(size, Image.BOX), np.float32) / 255.0


# ── Kare başına eski/yeni ayarlar ────────────────────────────────────────────
SHAPES = {  # RoomShapes.cs: (lightScale × ambScale, viewContrast)
    "square": (0.602, 1.00), "longhall": (0.68, 1.10), "pillarforest": (0.88, 1.55), "lshape": (0.781, 1.00),
    "pit": (0.92, 1.18), "cross": (0.903, 1.02), "terraces": (0.874, 1.55), "octagon": (0.873, 1.72),
    "gallery": (0.739, 1.30), "bridge": (0.87, 1.12), "nave": (0.66, 1.00), "court": (0.36, 1.30),
    "start": (0.62, 1.00), "service": (0.22, 1.00), "warden": (0.93, 1.64),
    "combat": (0.602, 1.00), "hands": (0.602, 1.00), "kinds": (0.602, 1.00), "hud": (0.602, 1.00),
}
OLD = dict(cal_exp=-0.35, cal_contrast=1.14, theme_exp=0.20, theme_contrast=15.0, theme_sat=6.0)


def shape_of(path):
    b = os.path.basename(path).replace(".png", "")
    if b.startswith("room_"):
        return b.split("_")[1]
    return b.split("_")[0]


def old_params(shape):
    ls, vc = SHAPES[shape]
    return dict(ev=OLD["theme_exp"] + OLD["cal_exp"],
                contrast=OLD["theme_contrast"] * OLD["cal_contrast"] * vc,
                sat=OLD["theme_sat"] * 0.84)


CLIP_EPS = 0.0006   # ACES çıkış luması bunun altındaysa tonemap siyaha kırpmış sayılır
CLIP_X = 0.0035     # ACES girdisinde siyah kırpma sınırı (gri)
CLIP_K = 0.5        # kırpılmış pikselin gerçek sahne değeri = sınır × CLIP_K varsayımı
SCENE_CACHE = "/tmp/scenes_wave3"
def recover(path, theme="cathedral"):
    """Kare → (sahne lineer, eski parametreler). Kırpılmış siyahlar CLIP_X×CLIP_K ile temsil edilir."""
    op = old_params(shape_of(path))
    fr = load_frame(path)
    itab = invert_tab(theme)
    lin = srgb_to_lin(fr)
    pre_int = internal_grade_inv(lin, op["contrast"], op["sat"])
    pre_lut = lin_to_srgb(pre_int)
    post_aces = srgb_to_lin(np.clip(trilinear(itab, pre_lut), 0.0, 1.0))
    clipped = _lum(fr) < 0.5 / 255.0
    post_aces = np.where(clipped[..., None], np.float32(CLIP_X), post_aces)
    scene = aces_inv(post_aces) / (2.0 ** op["ev"])
    scene = np.where(clipped[..., None], scene * np.float32(CLIP_K), scene)
    return scene.astype(np.float32), op
def recover_cached(path, folder, theme="cathedral"):
    """recover + /tmp önbelleği (klasör adı + kare adı anahtar)."""
    key = os.path.basename(os.path.normpath(folder)) + "__" + os.path.basename(path)[:-4]
    cf = os.path.join(SCENE_CACHE, key + ".npy")
    op = old_params(shape_of(path))
    if os.path.exists(cf):
        return np.load(cf).astype(np.float32), op
    sc, op = recover(path, theme)
    try:
        os.makedirs(SCENE_CACHE, exist_ok=True)
        np.save(cf, sc.astype(np.float16))
    except Exception:
        pass
    return sc, op


def forward(scene, shape, p, theme="cathedral", tab=None):
    """Yeni ayarlarla sahne → kare (sRGB float)."""
    ls, vc = SHAPES[shape]
    ev = p["theme_exp"] + p["cal_exp"]
    contrast = p["theme_contrast"] * p["cal_contrast"] * (1.0 + (vc - 1.0) * p["vcw"])
    sat = p["theme_sat"] * 0.84
    x = scene * (2.0 ** ev)
    tm = np.clip(aces_tm(x), 0.0, 1.0)
    s = lin_to_srgb(tm)
    lut = trilinear(load_lut(theme) if tab is None else tab, s)
    lin = srgb_to_lin(lut)
    out = internal_grade(lin, contrast, sat)
    return np.clip(lin_to_srgb(out), 0.0, 1.0)


def collect(folder, n=None):
    fs = sorted(glob.glob(os.path.join(folder, "*.png")))
    if n and len(fs) > n:
        idx = np.linspace(0, len(fs) - 1, n).round().astype(int)
        fs = [fs[i] for i in sorted(set(idx.tolist()))]
    return fs


def parse_list(args, flag, default):
    if flag in args:
        i = args.index(flag)
        v = [float(x) for x in args[i + 1].split(",")]
        del args[i:i + 2]
        return v
    return default


def main():
    args = sys.argv[1:]
    if not args:
        print(__doc__)
        return
    mode = args[0]
    rest = args[1:]
    if mode == "selftest":
        f = os.path.join(ROOT, "docs/reviews/wave33-cloud/rooms/room_nave_1.png")
        fr = load_frame(f)
        op = old_params("nave")
        rng = np.random.default_rng(1)
        t = (10 ** rng.uniform(-3, 0.6, (20000, 3))).astype(np.float32)
        r = aces_inv(np.clip(aces_tm(t), 0, 1))
        rr = (r / t).ravel()
        print("ACES round-trip oran: medyan %.4f  p5 %.4f  p95 %.4f" % (np.median(rr), np.percentile(rr, 5), np.percentile(rr, 95)))
        c = (10 ** rng.uniform(-3, 0, (20000, 3))).astype(np.float32)
        ci = internal_grade_inv(internal_grade(c, op["contrast"], op["sat"]), op["contrast"], op["sat"])
        print("İç LUT round-trip oran medyanı: %.4f" % np.median((ci / np.maximum(c, 1e-6)).ravel()))
        s = rng.uniform(0, 1, (20000, 3)).astype(np.float32)
        s2 = trilinear(invert_tab("cathedral"), trilinear(load_lut("cathedral"), s))
        print("User LUT round-trip |hata|: medyan %.4f  p95 %.4f" % (np.median(np.abs(s2 - s)), np.percentile(np.abs(s2 - s), 95)))
        sc, op = recover(f)
        back = forward(sc, "nave", dict(cal_exp=OLD["cal_exp"], cal_contrast=OLD["cal_contrast"], vcw=1.0,
                                        theme_exp=OLD["theme_exp"], theme_contrast=OLD["theme_contrast"], theme_sat=OLD["theme_sat"]))
        L0, L1 = _lum(fr) * 255.0, _lum(back) * 255.0
        print("Tam zincir round-trip |Δluma|: medyan %.2f  p95 %.2f  (kare medyanı %.1f)" % (
            np.median(np.abs(L1 - L0)), np.percentile(np.abs(L1 - L0), 95), np.median(L0)))
        print("Sahne lineer luma: medyan %.5f  p5 %.5f  p95 %.5f" % (
            np.median(_lum(sc)), np.percentile(_lum(sc), 5), np.percentile(_lum(sc), 95)))
        print("Ölçüm orijinal:", {k: round(v, 2) for k, v in bands_from_srgb(fr).items()})
        print("Ölçüm geri dönen:", {k: round(v, 2) for k, v in bands_from_srgb(back).items()})
        return

    folder = rest[0]
    rest = rest[1:]
    n = int(parse_list(rest, "--n", [0])[0]) or None
    gains = parse_list(rest, "--gain", [1.0])
    adds = parse_list(rest, "--add", [0.0])
    addws = parse_list(rest, "--addw", [None])
    mulws = parse_list(rest, "--mulw", [None])
    evs = parse_list(rest, "--ev", [0.0])
    cons = parse_list(rest, "--con", [1.0])
    vcws = parse_list(rest, "--vcw", [1.0])
    files = collect(folder, n)
    cache = []
    for f in files:
        sc, op = recover_cached(f, folder)
        cache.append((os.path.basename(f)[:-4], shape_of(f), sc))
    base = {k: [] for k in ("med", "dark", "mid", "p5", "p90", "p220")}
    for name, shape, sc in cache:
        b = bands_from_srgb(load_frame(os.path.join(folder, name + ".png")))
        for k in base:
            base[k].append(b[k])
    def agg(d):
        return dict(med=float(np.median(d["med"])), dark=float(np.median(d["dark"])), mid=float(np.median(d["mid"])),
                    p5=float(np.median(d["p5"])), p90=float(np.median(d["p90"])), p220=float(np.median(d["p220"])))
    A = agg(base)
    print("ÖNCE  (n=%d)  med %5.1f  koyu %5.1f  orta %5.1f  p5 %5.1f  p90 %5.1f  >220 %4.2f" % (
        len(files), A["med"], A["dark"], A["mid"], A["p5"], A["p90"], A["p220"]))
    def lift2(sc, g, a, aw, mw):
        """mw verilirse: ambient'ın gölge ağırlıklı payı m katına çıkarılır → scene×(1+(m−1)·w)."""
        if mw is not None:
            L = _lum(sc)
            w = 1.0 / (1.0 + (L / 0.04) ** 2)
            sc = sc * (1.0 + (mw - 1.0) * w)[..., None]
        return lift(sc, g, a, aw)
    def lift(sc, g, a, aw):
        """Sahneye yeni pozlama (g) + dolgu: aw verilirse gölge ağırlıklı (L<0.04), yoksa düz a."""
        if aw is None:
            return sc * g + a
        L = _lum(sc)
        w = 1.0 / (1.0 + (L / 0.04) ** 2)
        return sc * g + (aw * w)[..., None]
    if mode == "sweep":
        print("calExp  gain    mulw    con   vcw |   med   koyu  orta    p5   p90  >220")
        for cev in evs:
            for g in gains:
                for mw in mulws:
                    for con in cons:
                        for vcw in vcws:
                            d = {k: [] for k in base}
                            for name, shape, sc in cache:
                                p = dict(cal_exp=cev, cal_contrast=con, vcw=vcw, theme_exp=OLD["theme_exp"],
                                         theme_contrast=OLD["theme_contrast"], theme_sat=OLD["theme_sat"])
                                img = forward(lift2(sc, g, 0.0, None, mw), shape, p)
                                b = bands_from_srgb(img)
                                for k in d:
                                    d[k].append(b[k])
                            R = agg(d)
                            print("%6.2f %4.2f %7.2f %5.2f %4.2f | %5.1f %5.1f %5.1f %5.1f %5.1f %5.2f" % (
                                cev, g, 1.0 if mw is None else mw, con, vcw, R["med"], R["dark"], R["mid"], R["p5"], R["p90"], R["p220"]))
        return
    # table
    g = gains[0]; a = adds[0]; ev = evs[0]; con = cons[0]; vcw = vcws[0]
    out = []
    out.append("Post simülasyonu — %s (n=%d)" % (folder, len(files)))
    out.append("Yeni ayar: sahne ×%.3f, ambient ×%.2f (gölge ağırlıklı), CalContrast ×%.2f, vc ağırlığı %.2f" % (g, 1.0 if mulws[0] is None else mulws[0], con, vcw))
    out.append("%-30s | %5s %5s %5s %5s %5s %5s | %5s %5s %5s %5s %5s %5s" % (
        "kare", "med", "koyu", "orta", "p5", "p90", ">220", "med", "koyu", "orta", "p5", "p90", ">220"))
    agg2 = {k: [] for k in base}
    for name, shape, sc in cache:
        b0 = bands_from_srgb(load_frame(os.path.join(folder, name + ".png")))
        p = dict(cal_exp=ev, cal_contrast=con, vcw=vcw, theme_exp=OLD["theme_exp"],
                 theme_contrast=OLD["theme_contrast"], theme_sat=OLD["theme_sat"])
        b1 = bands_from_srgb(forward(lift2(sc, g, a, addws[0], mulws[0]), shape, p))
        for k in agg2:
            agg2[k].append(b1[k])
        out.append("%-30s | %5.1f %5.1f %5.1f %5.1f %5.1f %5.2f | %5.1f %5.1f %5.1f %5.1f %5.1f %5.2f" % (
            name, b0["med"], b0["dark"], b0["mid"], b0["p5"], b0["p90"], b0["p220"],
            b1["med"], b1["dark"], b1["mid"], b1["p5"], b1["p90"], b1["p220"]))
    R = agg(agg2)
    out.append("%-30s | %5.1f %5.1f %5.1f %5.1f %5.1f %5.2f | %5.1f %5.1f %5.1f %5.1f %5.1f %5.2f" % (
        "MEDYAN", A["med"], A["dark"], A["mid"], A["p5"], A["p90"], A["p220"], R["med"], R["dark"], R["mid"], R["p5"], R["p90"], R["p220"]))
    text = "\n".join(out)
    print(text)
    if "--out" in sys.argv:
        op_ = sys.argv[sys.argv.index("--out") + 1]
        os.makedirs(os.path.dirname(op_), exist_ok=True)
        open(op_, "w").write(text + "\n")


if __name__ == "__main__":
    main()
