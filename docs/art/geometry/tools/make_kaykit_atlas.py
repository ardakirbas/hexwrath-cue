#!/usr/bin/env python3
"""KayKit Dungeon Remastered atlasini Hexwrath paletine boyar.

Girdi : dungeon_texture_original.png (1024x1024, 8x8 hucre, her hucre dikey gradyan)
Cikti : kaykit_atlas_themed.png (1024x1024 RGB, ayni UV), before/after onizleme PNG

Yontem: her hucrenin kendi parlaklik dagilimi (p3..p97) korunur; hucreye bir
hedef rampa (koyu -> acik) atanir ve piksel o rampada konumlandirilir. Boylece
desen/kontrast kaybolmaz, yalniz renk ve ton degisir. Ustune tas/ahşap hucrelerine
dusuk frekansli leke (boyalı tas hissi) ve ince grain eklenir.

Kullanim:
  python3 make_kaykit_atlas.py [--src ...] [--out ...] [--preview ...]
"""
import argparse, os, colorsys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
GEO = os.path.dirname(HERE)
REPO = os.path.abspath(os.path.join(GEO, '..', '..', '..'))

# (satir, sutun) -> (koyu, acik). KayKit atlasinda satir 0 ustte; OBJ vt v'si
# 1-v ile satira cevrilir (vt 0..1, v yukari).
RAMP = {
    # --- tas (soguk, az doygun; acik tas ~#5a6a78, golge ~#2a3644) ---
    (0, 0): ('#263240', '#4a5a6a'),   # orta-koyu tas
    (0, 1): ('#435463', '#6f8090'),   # acik tas (en cok kullanilan)
    (0, 5): ('#36414e', '#5f6b78'),   # zemin dosemesi (sicak gri -> soguk tas)
    (1, 0): ('#1f2935', '#3a4858'),   # koyu tas
    (1, 1): ('#2e3a48', '#56677a'),   # orta tas
    (1, 5): ('#313c48', '#586572'),   # zemin dosemesi
    (2, 2): ('#40505f', '#6a7b8a'),   # mavi-gri tas
    (3, 2): ('#2f3d4b', '#526374'),   # mavi-gri tas koyu
    (0, 7): ('#262a32', '#4a4f58'),   # moloz / kirli tas
    (1, 7): ('#1f232b', '#3a3f48'),   # moloz koyu
    # --- ahsap (eski mesе #4a3526) ---
    (0, 4): ('#33231a', '#5c4130'),
    (1, 4): ('#2a1c15', '#4a3526'),
    (1, 2): ('#2f2119', '#553c2c'),
    (0, 2): ('#4a2e22', '#74503a'),   # kiremit / tugla
    (2, 1): ('#4a3526', '#6b4d36'),
    (3, 1): ('#4a3526', '#6b4d36'),
    (2, 7): ('#6b5a48', '#9a8870'),   # soluk ahsap / kemik tonu
    (3, 7): ('#5a2a1e', '#8a4a30'),   # pas / kizil ahsap
    (0, 6): ('#57412e', '#8a6c4c'),   # bakir / bronz aksan (koyu, az doygun)
    (1, 6): ('#453224', '#6e543a'),   # koyu bronz
    # --- demir (demir #2a2320) ---
    (0, 3): ('#12100f', '#2a2320'),
    (1, 3): ('#0c0b0a', '#1c1816'),
    (3, 0): ('#4a4f52', '#7c8286'),   # celik / demir acik
    (6, 1): ('#2a2320', '#6a6e70'),
    (6, 2): ('#2a2320', '#6a6e70'),
    (6, 3): ('#2a2320', '#6a6e70'),
    (6, 4): ('#2a2320', '#6a6e70'),
    (6, 5): ('#2a2320', '#6a6e70'),
    (6, 6): ('#2a2320', '#6a6e70'),
    (6, 7): ('#2a2320', '#6a6e70'),
    (7, 1): ('#14110f', '#3a3836'),
    (7, 2): ('#14110f', '#3a3836'),
    (7, 3): ('#14110f', '#3a3836'),
    (7, 4): ('#14110f', '#3a3836'),
    (7, 5): ('#14110f', '#3a3836'),
    (7, 6): ('#14110f', '#3a3836'),
    (7, 7): ('#14110f', '#3a3836'),
    # --- kemik / mum ---
    (6, 0): ('#8a7f6c', '#c2b59c'),   # mum / kemik acik
    (7, 0): ('#5f5648', '#8a7f6c'),   # kemik #8a7f6c
    # --- sancak (yirtik kizil #6e1f22) ---
    (2, 0): ('#8a7f6c', '#b9ad95'),   # sancak acik serit -> kirli keten
    (4, 3): ('#4f1719', '#8e2a2c'),   # kizil acik
    (5, 3): ('#3a1214', '#6e1f22'),   # kizil koyu
    # --- altin / bronz ---
    (4, 7): ('#8a6e50', '#bfa27e'),   # bronz acik (sicak isikta turuncuya kacmasin)
    (5, 7): ('#5a4532', '#8e7052'),   # bronz koyu
    (4, 4): ('#6a5232', '#b39258'),
    (5, 4): ('#4d3a26', '#8a6c42'),
    (4, 5): ('#75603e', '#ab9160'),
    (5, 5): ('#5a4930', '#8c744e'),
    # --- yesil / yosun / sarmasik ---
    (4, 0): ('#2f4526', '#5a7440'),
    (5, 0): ('#22341f', '#3f5a32'),
    (4, 1): ('#3d552b', '#6f8a45'),
    (5, 1): ('#2c4226', '#4f6a38'),
    (2, 6): ('#3a5a2e', '#7a9a4a'),
    # --- buz (kaykit'te mavi hucreler) ---
    (4, 6): ('#6f96b4', '#b4d2e6'),
    (5, 6): ('#2f4c68', '#5c82a2'),
    # --- patina (yesilimsi bakir) ---
    (2, 5): ('#2f5a4e', '#5a9c88'),
    (3, 5): ('#28493f', '#4f8f7a'),
    (3, 6): ('#2a4a3e', '#4c8a76'),
    # --- mor / eflatun (seckide az kullanilir; koyu buyu tonlari) ---
    (2, 3): ('#3a2a4a', '#6a5580'),
    (3, 3): ('#2a1e38', '#4f3f66'),
    (2, 4): ('#4a1a2c', '#8a3350'),
    (3, 4): ('#35121f', '#5c2233'),
    (4, 2): ('#6a4a4a', '#9a7470'),
    (5, 2): ('#5a2a2c', '#8a4548'),
}
DEFAULT = ('#2a2320', '#6a6e70')

# Leke/grain uygulanacak aileler (tas, ahsap, tugla, kemik)
MOTTLE = {(0, 0), (0, 1), (0, 5), (1, 0), (1, 1), (1, 5), (2, 2), (3, 2), (0, 7), (1, 7),
          (0, 4), (1, 4), (1, 2), (0, 2), (2, 1), (3, 1), (0, 6), (1, 6), (6, 0), (7, 0),
          (4, 3), (5, 3), (4, 7), (5, 7), (4, 0), (5, 0), (4, 1), (5, 1), (4, 6), (5, 6),
          (3, 5), (3, 6), (2, 5)}


def hex_rgb(h):
    h = h.lstrip('#')
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float)


def luma(rgb):
    return 0.2126 * rgb[..., 0] + 0.7152 * rgb[..., 1] + 0.0722 * rgb[..., 2]


def smooth_noise(n, cell, rng, octaves=2):
    """n x n, 0..1 arasi dusuk frekansli puruzsuz gurultu (bilinear buyutme)."""
    out = np.zeros((n, n))
    amp = 1.0
    tot = 0.0
    for o in range(octaves):
        g = cell * (2 ** o)
        g = max(2, g)
        grid = rng.random((g + 1, g + 1))
        xs = np.linspace(0, g, n, endpoint=False)
        i = xs.astype(int); f = xs - i
        f = f * f * (3 - 2 * f)
        a = grid[i][:, i]; b = grid[i][:, i + 1]; c = grid[i + 1][:, i]; d = grid[i + 1][:, i + 1]
        v = (a * (1 - f)[None, :] + b * f[None, :]) * (1 - f)[:, None] + (c * (1 - f)[None, :] + d * f[None, :]) * f[:, None]
        out += amp * v
        tot += amp
        amp *= 0.5
    return out / tot


def recolor(src_path, seed=7):
    im = Image.open(src_path).convert('RGB')
    a = np.asarray(im).astype(float)
    h, w = a.shape[:2]
    ch, cw = h // 8, w // 8
    out = a.copy()
    rng = np.random.default_rng(seed)
    for r in range(8):
        for c in range(8):
            cell = a[r * ch:(r + 1) * ch, c * cw:(c + 1) * cw]
            dk, lt = RAMP.get((r, c), DEFAULT)
            dk = hex_rgb(dk); lt = hex_rgb(lt)
            L = luma(cell)
            p3, p97 = np.percentile(L, [3, 97])
            t = np.clip((L - p3) / max(1e-3, p97 - p3), 0, 1)
            new = dk[None, None, :] + (lt - dk)[None, None, :] * t[..., None]
            if (r, c) in MOTTLE:
                m = smooth_noise(ch, 4, rng) - 0.5          # -0.5..0.5 leke
                g = rng.normal(0, 1, (ch, cw)) * 0.012       # ince grain
                new *= (1.0 + 0.11 * m + g)[..., None]
            out[r * ch:(r + 1) * ch, c * cw:(c + 1) * cw] = new
    return np.clip(out, 0, 255).astype(np.uint8), a.astype(np.uint8)


def stats(a, name):
    L = luma(a.astype(float))
    mx = a.max(2).astype(float); mn = a.min(2).astype(float)
    S = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1), 0)
    print(f'{name}: Y medyan {np.median(L):.1f}  ort {L.mean():.1f}  p5 {np.percentile(L,5):.0f}  p95 {np.percentile(L,95):.0f}  S ort {S.mean():.2f}')
    for (r, c), nm in [((0, 1), 'tas acik'), ((1, 1), 'tas orta'), ((1, 0), 'tas koyu'),
                       ((0, 4), 'ahsap'), ((1, 4), 'ahsap koyu'), ((1, 3), 'demir koyu'),
                       ((5, 3), 'sancak'), ((4, 3), 'sancak acik'), ((3, 5), 'patina'),
                       ((7, 0), 'kemik'), ((4, 7), 'bronz'), ((4, 6), 'buz')]:
        cell = a[r * 128:(r + 1) * 128, c * 128:(c + 1) * 128].reshape(-1, 3).mean(0)
        hh, ss, vv = colorsys.rgb_to_hsv(*(cell / 255))
        print(f'   {nm:11s} ({r},{c}) #{int(cell[0]):02x}{int(cell[1]):02x}{int(cell[2]):02x}  Y {luma(cell):.0f}  S {ss:.2f}')


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--src', default=os.path.join(GEO, 'kaykit', 'dungeon_texture_original.png'))
    ap.add_argument('--out', default=os.path.join(GEO, 'kaykit_atlas_themed.png'))
    ap.add_argument('--preview', default=os.path.join(GEO, 'kaykit_atlas_before_after.png'))
    ap.add_argument('--unity-dir', default=os.path.join(REPO, 'unity', 'Assets', 'ArtGenerated', 'Models', 'KayKit'))
    a = ap.parse_args()
    new, old = recolor(a.src)
    Image.fromarray(new).save(a.out, optimize=True)
    if os.path.isdir(a.unity_dir):
        Image.fromarray(new).save(os.path.join(a.unity_dir, 'kaykit_atlas_themed.png'), optimize=True)
    stats(old, 'ONCE')
    stats(new, 'SONRA')
    # onizleme: 512 kopya, yan yana + basliklar
    from PIL import ImageDraw
    s = 512
    im_o = Image.fromarray(old).resize((s, s), Image.LANCZOS)
    im_n = Image.fromarray(new).resize((s, s), Image.LANCZOS)
    pad = 16
    sheet = Image.new('RGB', (s * 2 + pad * 3, s + 54), (18, 16, 22))
    sheet.paste(im_o, (pad, 46)); sheet.paste(im_n, (pad * 2 + s, 46))
    d = ImageDraw.Draw(sheet)
    d.text((pad, 14), 'KayKit Dungeon Remastered - orijinal atlas (karton renkler)', fill=(220, 210, 200))
    d.text((pad * 2 + s, 14), 'kaykit_atlas_themed.png - Hexwrath paleti (soguk tas, eski ahsap, demir, kirli kizil)', fill=(220, 210, 200))
    sheet.save(a.preview, optimize=True)
    print('yazildi:', a.out, a.preview)


if __name__ == '__main__':
    main()
