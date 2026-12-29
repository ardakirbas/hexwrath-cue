#!/usr/bin/env python3
"""Biyom atlaslari: wall_atlas_v2.png (8x8) hucre duzenini koruyarak tas/harc/nis/yosun hucrelerini biyom tonuna cevirir.
Cikti: out_props/wall_atlas_v2_ice.png, _ash.png, _acid.png (1024x1024, ayni UV; metal/ahsap/kemik/cam/kor/sancak hucreleri korunur).
Kullanim: python3 make_biome_atlas.py [--out DIR]
Not: Unity kopyasi Models/WallBays/ altina ayni adlarla konur; materyal WallBay_VC_{Ice,Ash,Acid}.mat bu atlasi _BaseMap yapar.
"""
import os, sys
import numpy as np
from PIL import Image
import wmesh

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, 'out', 'wall_atlas_v2.png')

# biyom tonlari (sRGB 0..1): koyu / orta / acik tas; yosun icin koyu / acik
BIOMES = {
    'ice': dict(dark=(0.150, 0.235, 0.330), mid=(0.385, 0.540, 0.660), light=(0.710, 0.840, 0.905),
                moss_dark=(0.190, 0.290, 0.350), moss_light=(0.500, 0.640, 0.700), keep=0.12),
    'ash': dict(dark=(0.125, 0.108, 0.105), mid=(0.385, 0.340, 0.300), light=(0.670, 0.605, 0.540),
                moss_dark=(0.180, 0.150, 0.130), moss_light=(0.500, 0.420, 0.340), keep=0.14),
    'acid': dict(dark=(0.105, 0.140, 0.085), mid=(0.325, 0.405, 0.235), light=(0.590, 0.690, 0.430),
                 moss_dark=(0.160, 0.250, 0.090), moss_light=(0.520, 0.700, 0.250), keep=0.10),
}
STONE = set(wmesh.STONE_ALL) | {wmesh.MORTAR, wmesh.MORTAR_D, wmesh.NICHE_D, wmesh.NICHE_DD, (4, 7), (5, 0), (5, 1)}
MOSSC = {wmesh.MOSS, wmesh.MOSS_D}


def grad(a, dark, mid, light, lo=0.12, hi=0.62):
    """luma -> 3 duraki renk gradyani (sRGB uzayinda)."""
    Y = 0.2126 * a[..., 0] + 0.7152 * a[..., 1] + 0.0722 * a[..., 2]
    t = np.clip((Y - lo) / (hi - lo), 0.0, 1.0)
    d = np.array(dark); m = np.array(mid); l = np.array(light)
    out = np.where(t[..., None] < 0.5, d + (m - d) * (t[..., None] * 2.0), m + (l - m) * ((t[..., None] - 0.5) * 2.0))
    return out


def make(name, out_dir):
    P = BIOMES[name]
    src = Image.open(SRC).convert('RGB')
    a = np.asarray(src).astype(np.float64) / 255.0
    H = a.shape[0] // 8; W = a.shape[1] // 8
    res = a.copy()
    for r in range(8):
        for c in range(8):
            if (r, c) in STONE:
                cell = a[r * H:(r + 1) * H, c * W:(c + 1) * W]
                g = grad(cell, P['dark'], P['mid'], P['light'])
                res[r * H:(r + 1) * H, c * W:(c + 1) * W] = g * (1 - P['keep']) + cell * P['keep']
            elif (r, c) in MOSSC:
                cell = a[r * H:(r + 1) * H, c * W:(c + 1) * W]
                g = grad(cell, P['moss_dark'], [(P['moss_dark'][i] + P['moss_light'][i]) / 2 for i in range(3)], P['moss_light'], 0.10, 0.50)
                res[r * H:(r + 1) * H, c * W:(c + 1) * W] = g * (1 - P['keep']) + cell * P['keep']
            elif name == 'ice' and (r, c) in ((4, 0), (4, 1)):          # buz hucresi: daha parlak, mavi-beyaz
                cell = a[r * H:(r + 1) * H, c * W:(c + 1) * W]
                res[r * H:(r + 1) * H, c * W:(c + 1) * W] = np.clip(cell * 0.82 + np.array([0.10, 0.16, 0.20]) * 0.8, 0, 1)
            elif name == 'ash' and (r, c) in ((4, 2), (4, 3)):          # kor hucresi: daha sicak/doygun
                cell = a[r * H:(r + 1) * H, c * W:(c + 1) * W]
                res[r * H:(r + 1) * H, c * W:(c + 1) * W] = np.clip(cell * np.array([1.05, 0.92, 0.80]), 0, 1)
            elif name == 'acid' and (r, c) in ((4, 0), (4, 1)):         # buz hucresi: asit kristali yesili
                cell = a[r * H:(r + 1) * H, c * W:(c + 1) * W]
                g = grad(cell, (0.10, 0.18, 0.08), (0.36, 0.56, 0.22), (0.70, 0.88, 0.44), 0.20, 0.85)
                res[r * H:(r + 1) * H, c * W:(c + 1) * W] = g * 0.9 + cell * 0.1
    im = Image.fromarray((np.clip(res, 0, 1) * 255).astype(np.uint8))
    p = os.path.join(out_dir, 'wall_atlas_v2_%s.png' % name)
    im.save(p, optimize=True)
    print(p, os.path.getsize(p) // 1024, 'KB')


if __name__ == '__main__':
    out = sys.argv[sys.argv.index('--out') + 1] if '--out' in sys.argv else os.path.join(HERE, 'out_props')
    os.makedirs(out, exist_ok=True)
    for n in BIOMES:
        make(n, out)
