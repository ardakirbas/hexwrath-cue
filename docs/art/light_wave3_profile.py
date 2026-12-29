#!/usr/bin/env python3
"""Wave 3 — ikinci ölçüm: dağılım profili (dikey bantlar, zemin/duvar/tavan, sıcak-soğuk ayrımı, medyan çevresi).

light_wave3_metrics.py'nin (p5..p99, koyu, havuz, düşüş) tamamlayıcısı.
Kullanım: python3 docs/art/light_wave3_profile.py > docs/art/lighting-preview/wave3/olcum-profil.txt
"""
import glob
import os

import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
HUD = [(0, 0, 350, 210), (0, 0, 1280, 78), (930, 0, 1280, 80), (895, 350, 1280, 720), (0, 690, 1280, 720)]


def mask_hud():
    m = np.ones((720, 1280), bool)
    for x0, y0, x1, y1 in HUD:
        m[y0:y1, x0:x1] = False
    return m


def load(p):
    im = Image.open(p).convert("RGB")
    if im.size != (1280, 720):
        im = im.resize((1280, 720), Image.LANCZOS)
    return np.asarray(im, dtype=np.float32)


def Yof(rgb):
    return 0.2126 * rgb[..., 0] + 0.7152 * rgb[..., 1] + 0.0722 * rgb[..., 2]


def hsv(rgb):
    r, g, b = rgb[..., 0] / 255, rgb[..., 1] / 255, rgb[..., 2] / 255
    mx = rgb.max(-1) / 255
    mn = rgb.min(-1) / 255
    d = mx - mn
    s = np.where(mx > 0, d / np.maximum(mx, 1e-6), 0)
    h = np.zeros_like(mx)
    ok = d > 1e-6
    rm = ok & (mx == r)
    gm = ok & (mx == g) & ~rm
    bm = ok & ~rm & ~gm
    h[rm] = ((g - b)[rm] / d[rm]) % 6
    h[gm] = ((b - r)[gm] / d[gm]) + 2
    h[bm] = ((r - g)[bm] / d[bm]) + 4
    return (h * 60) % 360, s, mx


def row(name, rgb, sel):
    Y = Yof(rgb)
    h, s, v = hsv(rgb)
    y = Y[sel]
    p25, p50, p75 = np.percentile(y, [25, 50, 75])
    w15 = ((y >= p50 - 15) & (y <= p50 + 15)).mean() * 100
    w25 = ((y >= p50 - 25) & (y <= p50 + 25)).mean() * 100
    ch = (s >= 0.30) & (v >= 0.15) & sel
    hs = h[ch]
    warm = (hs >= 330) | (hs < 68)
    cool = (hs >= 165) & (hs < 262)
    yw = Y[ch][warm].mean() if warm.any() else float("nan")
    yc = Y[ch][cool].mean() if cool.any() else float("nan")
    lo, hi = np.percentile(Y, [10, 90])
    bands = []
    for i in range(6):
        b = Y[i * 120:(i + 1) * 120][sel[i * 120:(i + 1) * 120]]
        bands.append(b.mean() if b.size else float("nan"))
    fl = Y[515:700, 320:960][sel[515:700, 320:960]]
    wy = np.concatenate([Y[235:460, 0:260][sel[235:460, 0:260]], Y[235:460, 1020:1280][sel[235:460, 1020:1280]]])
    top = Y[80:240][sel[80:240]]
    return ("%-30s p75/p25 %.2f | med±15 %4.1f%% ±25 %4.1f%% | sıcak %4.1f soğuk %4.1f | sıcakY %s soğukY %s | "
            "koyu10 %5.1f parlak10 %5.1f | bantlar %s | zemin %5.1f (zemin/med %.2f) | duvar %5.1f | tavan %5.1f | üst/zemin %.2f"
            % (name, p75 / max(p25, 1.0), w15, w25, warm.sum() / max(ch.sum(), 1) * 100, cool.sum() / max(ch.sum(), 1) * 100,
               "nan" if np.isnan(yw) else "%.1f" % yw, "nan" if np.isnan(yc) else "%.1f" % yc,
               Y[Y <= lo].mean(), Y[Y >= hi].mean(), " ".join("%4.0f" % x for x in bands),
               fl.mean(), fl.mean() / max(np.median(y), 1e-6), wy.mean() if wy.size else float("nan"), top.mean(),
               top.mean() / max(fl.mean(), 1e-6)))


def main():
    hm = mask_hud()
    print("# Wave 3 dağılım profili — 1280x720, Y=sRGB luma 0..255")
    print("# Ziggurat: HUD maskesi yok. Hexwrath: HUD maskeli.")
    print("# bantlar = 120 px'lik 6 yatay şerit (üst→alt) ort Y. zemin = alt %26, orta %50. duvar = orta %31, sol+sağ kenar %20. tavan = üst %22.")
    print("# sıcak/soğuk = S>=0.30 & V>=0.15 piksellerde hue; sıcakY/soğukY = o piksellerin ort Y'si (ışık renklerinin parlaklık ayrımı).\n")
    print("== ZIGGURAT 2 ==")
    for p in sorted(glob.glob(os.path.join(ROOT, "docs/art/references/ziggurat2/*.jpg"))):
        print(row("Z " + os.path.basename(p)[:-4], load(p), np.ones((720, 1280), bool)))
    print("\n== HEXWRATH DALGA 18 ==")
    for p in sorted(glob.glob(os.path.join(ROOT, "docs/reviews/wave18-visual/*.png"))):
        print(row("H " + os.path.basename(p)[:-4], load(p), hm))


if __name__ == "__main__":
    main()
