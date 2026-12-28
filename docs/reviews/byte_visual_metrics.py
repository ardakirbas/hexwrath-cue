#!/usr/bin/env python3
"""Hexwrath görsel hedef ölçümü (Byte) — final-acceptance.md 'Görsel hedef' bölümü için.

Kullanım:
  python3 docs/reviews/byte_visual_metrics.py <kare.png> [<kare.png> ...]
  python3 docs/reviews/byte_visual_metrics.py --crop <kare.png> x0,y0,x1,y1
  python3 docs/reviews/byte_visual_metrics.py --door <kare.png> x0,y0,x1,y1

Yöntem: kare 160×90'a (BOX) indirilir; lum = 0.2126R+0.7152G+0.0722B (sRGB kod değerleri).
  medyan      : kare medyan parlaklığı (0–255)                 hedef 14–22
  p90         : 90. yüzdelik parlaklık                         hedef ≥ 95
  %koyu       : lum < 12 piksel oranı                          hedef ≤ %35
  %kırmızı    : R>90 ve R>2G ve R>2B                           hedef ≤ %20 (boss karesi)
  doygun renk : S>0.5, V>0.30 ve 30°'lik ton kovası ≥ %0,8     hedef ≤ 2
  emissive    : en parlak 10 piksel dışında lum>220 oranı      hedef < %0,5
  kontrast    : WCAG 2.x bağıl parlaklık oranı                 hedef ≥ 2,0:1
  kapı        : kutu içi 16'ya çakılmış tekil RGB sayısı, lum std, aralık; 40×40 blok std ≥ 12
"""
import sys
import numpy as np
from PIL import Image


def lum(a):
    return 0.2126 * a[..., 0] + 0.7152 * a[..., 1] + 0.0722 * a[..., 2]


def srgb_lin(c):
    c = c / 255.0
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def rel_lum(rgb):
    r, g, b = [srgb_lin(float(x)) for x in rgb]
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def contrast(a, b):
    la, lb = rel_lum(a), rel_lum(b)
    hi, lo = max(la, lb), min(la, lb)
    return (hi + 0.05) / (lo + 0.05)


def global_metrics(path):
    im = Image.open(path).convert("RGB")
    sm = im.resize((160, 90), Image.BOX)
    a = np.array(sm).astype(float)
    L = lum(a)
    hsv = np.array(sm.convert("HSV")).astype(float)
    H = hsv[..., 0] * 360 / 255
    S = hsv[..., 1] / 255
    V = hsv[..., 2] / 255
    sat = (S > 0.5) & (V > 0.30)
    idx = ((H // 30).astype(int)) % 12
    bins = [float((sat & (idx == i)).mean() * 100) for i in range(12)]
    fams = sum(1 for b in bins if b >= 0.8)
    full = lum(np.array(im).astype(float)).ravel()
    s = np.sort(full)[::-1]
    return {
        "med": float(np.median(L)),
        "p90": float(np.percentile(L, 90)),
        "dark": float((L < 12).mean() * 100),
        "red": float(((a[..., 0] > 90) & (a[..., 0] > 2.0 * a[..., 1]) & (a[..., 0] > 2.0 * a[..., 2])).mean() * 100),
        "fams": fams,
        "bins": bins,
        "e220": float((s[10:] > 220).mean() * 100),
        "e200": float((s[10:] > 200).mean() * 100),
    }


def crop_mean(path, box):
    a = np.array(Image.open(path).convert("RGB").crop(box)).astype(float).reshape(-1, 3)
    return a.mean(axis=0)


def door_stats(path, box):
    a = np.array(Image.open(path).convert("RGB").crop(box)).astype(float)
    L = lum(a)
    q = (a // 16).astype(int)
    uniq = len({tuple(x) for x in q.reshape(-1, 3)})
    return {"mean": a.reshape(-1, 3).mean(axis=0), "lum": float(L.mean()), "std": float(L.std()),
            "uniq": uniq, "min": float(L.min()), "max": float(L.max())}


def parse_box(s):
    return tuple(int(v) for v in s.split(","))


if __name__ == "__main__":
    args = sys.argv[1:]
    if args and args[0] == "--crop":
        m = crop_mean(args[1], parse_box(args[2]))
        print(f"({m[0]:.0f},{m[1]:.0f},{m[2]:.0f})")
    elif args and args[0] == "--door":
        d = door_stats(args[1], parse_box(args[2]))
        print(f"mean ({d['mean'][0]:.0f},{d['mean'][1]:.0f},{d['mean'][2]:.0f}) lum {d['lum']:.1f} std {d['std']:.1f} "
              f"uniq16 {d['uniq']} range {d['min']:.0f}-{d['max']:.0f}")
    elif args and args[0] == "--contrast":
        a = crop_mean(args[1], parse_box(args[2]))
        b = crop_mean(args[1], parse_box(args[3]))
        print(f"A ({a[0]:.0f},{a[1]:.0f},{a[2]:.0f}) B ({b[0]:.0f},{b[1]:.0f},{b[2]:.0f}) kontrast {contrast(a, b):.2f}:1")
    else:
        for p in args:
            g = global_metrics(p)
            print(f"{p.split('/')[-1]:34s} med {g['med']:5.1f} p90 {g['p90']:5.1f} koyu% {g['dark']:5.1f} "
                  f"kirmizi% {g['red']:5.1f} doygun {g['fams']} >220% {g['e220']:.3f} >200% {g['e200']:.3f}")
