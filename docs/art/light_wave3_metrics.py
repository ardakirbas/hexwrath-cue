#!/usr/bin/env python3
"""Wave 3 — "Işık Kaynağından Dağılan Işık" ölçüm betiği.

Ziggurat 2 referans kareleri (docs/art/references/ziggurat2/*.jpg) ile
Hexwrath Dalga 18 karelerini (docs/reviews/wave18-visual/*.png) aynı metriklerle ölçer:

  Y          = Rec.709 luma, sRGB kodlu 0..255 (make_light_wave2.py ile aynı tanım)
  koyu       = Y < 12 (ek: <20, <28, <35)
  aydınlık   = Y > 160 / >200 / >220
  düzlük     = std(blur40(Y)) / mean(Y)       (büyük ölçekli ışık değişimi; düz ortam ışığında küçük)
  yerel std  = 16 px bloklarda std(Y) ortalaması (doku + yerel kontrast)
  gradyan    = Sobel |∇Y| ortalaması
  kaynak     = Y >= max(140, p98.5) bağlantılı bileşenleri (alanı karenin %0,03–12'si)
  düşüş      = kaynağa olan Öklid uzaklığı bantlarında ortalama Y (0-24, 24-48, 48-96, 96-192, 192-384, >384 px)
               düşüş_endeksi = 1 - Y(>192 px) / Y(0-24 px);  yarı_menzil = Y'nin yarıya indiği uzaklık (px)
  havuz      = blur24(Y) yerel maksimumları (min 90 px ayrık, eşik medyan+22, çıkıntı >= 10)
  sıcak/soğuk= S>=0.30 & V>=0.15 piksellerde hue: sıcak [330,360)∪[0,68), soğuk [165,262)
  üst/alt    = blur40(Y) üst üçte bir ortalaması / alt üçte bir ortalaması
  merkez/kenar = blur40(Y) merkez %50 alan / dış çerçeve

Kullanım: python3 docs/art/light_wave3_metrics.py > docs/art/lighting-preview/wave3/olcum-luma.txt
"""
import glob
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage as ndi

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ZIG = sorted(glob.glob(os.path.join(ROOT, "docs/art/references/ziggurat2/*.jpg")))
D18 = sorted(glob.glob(os.path.join(ROOT, "docs/reviews/wave18-visual/*.png")))

# make_light_wave2.py'deki HUD dikdörtgenleri (1280x720): x0,y0,x1,y1
HUD = [(0, 0, 350, 210), (0, 0, 1280, 78), (930, 0, 1280, 80), (895, 350, 1280, 720), (0, 690, 1280, 720)]


def load(path):
    im = Image.open(path).convert("RGB")
    if im.size != (1280, 720):
        im = im.resize((1280, 720), Image.LANCZOS)
    return np.asarray(im, dtype=np.float32)


def luma(rgb):
    return 0.2126 * rgb[..., 0] + 0.7152 * rgb[..., 1] + 0.0722 * rgb[..., 2]


def hsv(rgb):
    r, g, b = rgb[..., 0] / 255.0, rgb[..., 1] / 255.0, rgb[..., 2] / 255.0
    mx = rgb.max(-1) / 255.0
    mn = rgb.min(-1) / 255.0
    d = mx - mn
    s = np.where(mx > 0, d / np.maximum(mx, 1e-6), 0.0)
    h = np.zeros_like(mx)
    m = d > 1e-6
    rm = m & (mx == r)
    gm = m & (mx == g) & ~rm
    bm = m & ~rm & ~gm
    h[rm] = ((g - b)[rm] / d[rm]) % 6.0
    h[gm] = ((b - r)[gm] / d[gm]) + 2.0
    h[bm] = ((r - g)[bm] / d[bm]) + 4.0
    h = (h * 60.0) % 360.0
    return h, s, mx


def hud_mask(h=720, w=1280):
    m = np.ones((h, w), dtype=bool)
    for x0, y0, x1, y1 in HUD:
        m[y0:y1, x0:x1] = False
    return m


def pct(a, q):
    return float(np.percentile(a, q))


def falloff(Y):
    """Parlak kaynak/pencere maskesinden uzaklık bantlarında luma düşüşü."""
    h, w = Y.shape
    p985 = pct(Y, 98.5)
    thr = max(140.0, p985)
    m = Y >= thr
    lab, n = ndi.label(m)
    if n == 0:
        return None
    areas = ndi.sum(np.ones_like(Y), lab, index=np.arange(1, n + 1))
    keep = np.zeros(n + 1, dtype=bool)
    total = h * w
    for i, a in enumerate(areas, start=1):
        if 0.0003 * total <= a <= 0.12 * total:
            keep[i] = True
    if not keep.any():
        return None
    src = keep[lab]
    dist = ndi.distance_transform_edt(~src)
    bands = [(0, 24), (24, 48), (48, 96), (96, 192), (192, 384), (384, 1e9)]
    means, counts = [], []
    for lo, hi in bands:
        sel = (dist >= lo) & (dist < hi)
        counts.append(int(sel.sum()))
        means.append(float(Y[sel].mean()) if sel.sum() > 200 else float("nan"))
    # yarı menzil: Y(0-24) yarısına ilk düşüş (bant içi enterpolasyonlu kaba)
    y0 = means[0]
    half = None
    prev_d, prev_y = 12.0, y0
    for (lo, hi), my in zip(bands[1:], means[1:]):
        if np.isnan(my):
            break
        cd = 0.5 * (lo + min(hi, 500))
        if my <= y0 * 0.5 and half is None:
            t = (prev_y - y0 * 0.5) / max(prev_y - my, 1e-6)
            half = prev_d + t * (cd - prev_d)
        prev_d, prev_y = cd, my
    far = np.nanmean([means[4], means[5]]) if not (np.isnan(means[4]) and np.isnan(means[5])) else float("nan")
    idx = 1.0 - far / max(y0, 1e-6) if not np.isnan(far) else float("nan")
    return dict(thr=thr, src_frac=float(src.mean()), means=means, counts=counts, half=half, idx=idx)


def pools(Y):
    b = ndi.gaussian_filter(Y, 24.0)
    med = float(np.median(Y))
    mx = ndi.maximum_filter(b, size=90)
    peaks = (b == mx) & (b > med + 22.0)
    lab, n = ndi.label(peaks)
    cnt, prom = 0, []
    if n:
        vals = ndi.maximum(b, lab, index=np.arange(1, n + 1))
        # çıkıntı: tepe - çevre halkası (r 60..120 px) ortancası
        yy, xx = np.nonzero(peaks)
        for (y, x), v in zip(zip(yy, xx), vals):
            y0, y1 = max(0, y - 110), min(Y.shape[0], y + 110)
            x0, x1 = max(0, x - 110), min(Y.shape[1], x + 110)
            ring = np.median(Y[y0:y1, x0:x1])
            if v - ring >= 10.0:
                cnt += 1
                prom.append(float(v - ring))
    return cnt, prom, b


def measure(rgb, mask=None):
    Y = luma(rgb)
    h, w = Y.shape
    hh, ss, vv = hsv(rgb)
    sel = np.ones_like(Y, dtype=bool) if mask is None else mask
    y = Y[sel]
    d = {}
    d["mean"] = float(y.mean())
    for q in (1, 5, 10, 25, 50, 75, 90, 95, 99):
        d["p%d" % q] = pct(y, q)
    d["std"] = float(y.std())
    d["dark12"] = float((y < 12).mean() * 100)
    d["dark20"] = float((y < 20).mean() * 100)
    d["dark28"] = float((y < 28).mean() * 100)
    d["dark35"] = float((y < 35).mean() * 100)
    d["mid40"] = float(((y >= 40) & (y < 120)).mean() * 100)
    d["b160"] = float((y > 160).mean() * 100)
    d["b200"] = float((y > 200).mean() * 100)
    d["b220"] = float((y > 220).mean() * 100)
    # düzlük: büyük ölçekli alan (HUD maskeli hesaplanır: maskeli pikseller en-yakın ile doldurulur)
    Yf = Y.copy()
    if mask is not None:
        idx = ndi.distance_transform_edt(~mask, return_distances=False, return_indices=True)
        Yf = Y[idx[0], idx[1]]
    b40 = ndi.gaussian_filter(Yf, 40.0)
    d["flat"] = float(b40.std() / max(b40.mean(), 1e-6))
    # yerel std: 16px bloklar
    hb, wb = h // 16, w // 16
    blk = Yf[: hb * 16, : wb * 16].reshape(hb, 16, wb, 16).transpose(0, 2, 1, 3).reshape(hb, wb, 256)
    ls = blk.std(-1)
    d["lstd"] = float(ls.mean())
    d["lstd_p90"] = float(np.percentile(ls, 90))
    # gradyan
    gx = ndi.sobel(Yf, axis=1) / 8.0
    gy = ndi.sobel(Yf, axis=0) / 8.0
    d["grad"] = float(np.hypot(gx, gy).mean())
    # kaynak düşüşü (HUD maskeli görüntüde; HUD pikselleri maskeye eklenir)
    fo = falloff(Yf)
    d["fo"] = fo
    # havuzlar
    c, prom, b24 = pools(Yf)
    d["pools"] = c
    d["pool_prom"] = float(np.mean(prom)) if prom else 0.0
    # sıcak/soğuk
    chroma = (ss >= 0.30) & (vv >= 0.15) & sel
    hsel = hh[chroma]
    n = max(int(chroma.sum()), 1)
    warm = ((hsel >= 330) | (hsel < 68)).sum() / n * 100
    cool = ((hsel >= 165) & (hsel < 262)).sum() / n * 100
    green = ((hsel >= 68) & (hsel < 165)).sum() / n * 100
    purple = ((hsel >= 262) & (hsel < 330)).sum() / n * 100
    d["warm"], d["cool"], d["green"], d["purple"] = warm, cool, green, purple
    d["chroma_frac"] = float(chroma.sum() / max(sel.sum(), 1) * 100)
    s_all = ss[vv >= 0.15]
    d["sat"] = float(s_all.mean()) if s_all.size else 0.0
    mid = (y >= 25) & (y < 120)
    d["midS"] = float(ss[sel][mid].mean()) if mid.any() else 0.0
    # üst/alt, merkez/kenar
    d["top"] = float(b40[: h // 3].mean())
    d["bot"] = float(b40[2 * h // 3 :].mean())
    d["tb"] = d["top"] / max(d["bot"], 1e-6)
    cy0, cy1, cx0, cx1 = h // 4, 3 * h // 4, w // 4, 3 * w // 4
    cm = np.zeros_like(Yf, dtype=bool)
    cm[cy0:cy1, cx0:cx1] = True
    d["center"] = float(b40[cm].mean())
    d["edge"] = float(b40[~cm].mean())
    d["ce"] = d["center"] / max(d["edge"], 1e-6)
    # en parlak %3'ün konumu (üst yarı oranı)
    thr = pct(Yf, 97)
    yy, xx = np.nonzero(Yf >= thr)
    d["hot_top"] = float((yy < h * 0.45).mean() * 100)
    d["hot_cx"] = float((xx - w / 2).mean() / (w / 2))
    return d


def fmt(name, d):
    fo = d["fo"]
    fo_s = "yok" if fo is None else ("%.0f→%s | idx %.2f | yarı %s px | src %.1f%%" % (
        fo["means"][0], "/".join("nan" if np.isnan(m) else "%.0f" % m for m in fo["means"][1:]), fo["idx"],
        "-" if fo["half"] is None else "%.0f" % fo["half"], fo["src_frac"] * 100))
    return (
        "%-30s mean %5.1f p1 %4.1f p5 %4.1f p25 %4.1f med %4.1f p75 %4.1f p90 %5.1f p99 %5.1f | "
        "koyu<12 %4.1f <20 %4.1f <28 %4.1f <35 %4.1f | mid40 %4.1f | >160 %4.1f >200 %4.1f >220 %4.1f | "
        "std %4.1f flat %.2f lstd %4.1f/%4.1f grad %4.1f | havuz %d (%.0f) | sıcak %4.1f soğuk %4.1f yeşil %4.1f mor %4.1f kroma%% %4.1f | "
        "S %.2f midS %.2f | üst/alt %.2f merkez/kenar %.2f | düşüş %s\n"
        % (name, d["mean"], d["p1"], d["p5"], d["p25"], d["p50"], d["p75"], d["p90"], d["p99"],
           d["dark12"], d["dark20"], d["dark28"], d["dark35"], d["mid40"], d["b160"], d["b200"], d["b220"],
           d["std"], d["flat"], d["lstd"], d["lstd_p90"], d["grad"], d["pools"], d["pool_prom"],
           d["warm"], d["cool"], d["green"], d["purple"], d["chroma_frac"], d["sat"], d["midS"],
           d["tb"], d["ce"], fo_s))


def main():
    hm = hud_mask()
    print("# Wave 3 ışık dağılımı ölçümü — 1280x720, Y=sRGB luma 0..255")
    print("# Ziggurat: HUD maskesi YOK (kare içindeki el/kitap dahil). Hexwrath: 'HUD' = make_light_wave2 maskesi.")
    print("# kaynak = Y>=max(140,p98.5) bileşenleri; düşüş bantları px: 0-24/24-48/48-96/96-192/192-384/>384\n")
    print("== ZIGGURAT 2 ==")
    for p in ZIG:
        rgb = load(p)
        print(fmt("Z " + os.path.basename(p)[:-4], measure(rgb, None)).rstrip())
    print("\n== HEXWRATH DALGA 18 (HUD maskeli) ==")
    for p in D18:
        rgb = load(p)
        print(fmt("H18 " + os.path.basename(p)[:-4], measure(rgb, hm)).rstrip())
    print("\n== HEXWRATH DALGA 18 (masksiz, karşılaştırma) ==")
    for p in D18:
        if "/room_" in p:
            rgb = load(p)
            print(fmt("H18u " + os.path.basename(p)[:-4], measure(rgb, None)).rstrip())


if __name__ == "__main__":
    main()
