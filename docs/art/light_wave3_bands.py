#!/usr/bin/env python3
"""Wave 3 ışık bant tablosu — kare başına HUD maskeli medyan / koyu / orta ton / p5 / p90 / >220.

Kullanım:
  python3 docs/art/light_wave3_bands.py <kare.png | klasör> [...] [--csv <dosya>] [--no-mask]
Yöntem: kare 160×90'a (BOX) indirilir; luma = 0.2126R+0.7152G+0.0722B (sRGB kod değeri 0–255).
HUD maskesi docs/reviews/isik_dagilimi.py ile aynı kutular (HUD_HEX): üst şerit + sol üst harita +
sağ alt el/düğmeler + alt şerit. Maskelenen pikseller dağılıma girmez.
Hedef bantlar (docs/art/lighting-recipe-wave3.md §3, Arda'nın grimdark ayarı):
  medyan 45–55 · koyu <40 %19–24 · orta ton 40–120 %64–70 · p5 12–18 · p90 115–130 · >220 (HUD dışı) <%0,5 (boss)
"""
import sys, os, glob
import numpy as np
from PIL import Image

HUD_HEX = [(0, 0, 350, 210), (0, 0, 1280, 78), (930, 0, 1280, 80), (895, 350, 1280, 720), (0, 690, 1280, 720)]


def hud_mask(boxes, w=160, h=90):
    m = np.zeros((h, w), dtype=bool)
    sx, sy = w / 1280.0, h / 720.0
    for (x0, y0, x1, y1) in boxes:
        m[int(round(y0 * sy)):int(round(y1 * sy)), int(round(x0 * sx)):int(round(x1 * sx))] = True
    return m


def lum(a):
    return 0.2126 * a[..., 0] + 0.7152 * a[..., 1] + 0.0722 * a[..., 2]


def measure(path, mask=True):
    im = Image.open(path).convert("RGB").resize((160, 90), Image.BOX)
    L = lum(np.array(im).astype(float))
    if mask:
        L = L[~hud_mask(HUD_HEX)]
    else:
        L = L.ravel()
    return {
        "med": float(np.median(L)),
        "p5": float(np.percentile(L, 5)),
        "p90": float(np.percentile(L, 90)),
        "dark": float((L < 40).mean() * 100),
        "mid": float(((L >= 40) & (L <= 120)).mean() * 100),
        "hi": float((L > 120).mean() * 100),
        "p220": float((L > 220).mean() * 100),
    }


def collect(args):
    out = []
    for a in args:
        if os.path.isdir(a):
            out += sorted(glob.glob(os.path.join(a, "*.png")))
        elif os.path.isfile(a):
            out.append(a)
    return out


def main():
    argv = sys.argv[1:]
    csv = None
    mask = True
    if "--csv" in argv:
        i = argv.index("--csv")
        csv = argv[i + 1]
        del argv[i:i + 2]
    if "--no-mask" in argv:
        mask = False
        argv.remove("--no-mask")
    files = collect(argv)
    rows = []
    print(f"{'kare':34s} {'med':>5s} {'koyu%':>6s} {'orta%':>6s} {'p5':>5s} {'p90':>6s} {'>220%':>6s}")
    for f in files:
        r = measure(f, mask)
        r["name"] = os.path.splitext(os.path.basename(f))[0]
        rows.append(r)
        print(f"{r['name']:34s} {r['med']:5.1f} {r['dark']:6.1f} {r['mid']:6.1f} {r['p5']:5.1f} {r['p90']:6.1f} {r['p220']:6.2f}")
    if rows:
        def med(k):
            return float(np.median([r[k] for r in rows]))
        print(f"{'MEDYAN (n=' + str(len(rows)) + ')':34s} {med('med'):5.1f} {med('dark'):6.1f} {med('mid'):6.1f} {med('p5'):5.1f} {med('p90'):6.1f} {med('p220'):6.2f}")
        print(f"{'en iyi→en kötü koyu%':34s} {min(r['dark'] for r in rows):5.1f} – {max(r['dark'] for r in rows):5.1f}")
        print(f"{'medyan aralık':34s} {min(r['med'] for r in rows):5.1f} – {max(r['med'] for r in rows):5.1f}")
    if csv:
        with open(csv, "w") as fh:
            fh.write("kare,medyan,koyu40,orta40_120,p5,p90,gt220\n")
            for r in rows:
                fh.write(f"{r['name']},{r['med']:.1f},{r['dark']:.1f},{r['mid']:.1f},{r['p5']:.1f},{r['p90']:.1f},{r['p220']:.2f}\n")


if __name__ == "__main__":
    main()
