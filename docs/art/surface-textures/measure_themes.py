"""Hexwrath — tema dokuları ölçümü (öncesi → sonrası).
Kullanım: python3 measure_themes.py [unity_themes_klasörü] [--md]
Öncesi değerler git HEAD'deki (eski) albedolardan okunur: git show HEAD:<yol>.
Ölçüler: sRGB luma Y' = 0.2126R + 0.7152G + 0.0722B (0–255); p5 / medyan / ortalama / p95 / p99,
ortalama RGB, dosya boyutu (KB). Normal haritaları için: kanal ortalaması, +Y (yeşil) işareti testi
(yükseklik korelasyonu), kenar dikişi (tileable) farkı.
"""
import sys, os, io, subprocess
import numpy as np
from PIL import Image

IDS = ['cathedral', 'crypt', 'belltower', 'bonebridges', 'acidpit', 'timefracture']
KINDS = ['wall', 'floor']
REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
REL = 'unity/Assets/Resources/Art/Env/Themes'


def luma(rgb):
    return 0.2126 * rgb[..., 0] + 0.7152 * rgb[..., 1] + 0.0722 * rgb[..., 2]


def load_git(path):
    try:
        raw = subprocess.check_output(['git', '-C', REPO, 'show', 'HEAD:' + path], stderr=subprocess.DEVNULL)
    except subprocess.CalledProcessError:
        return None
    return np.asarray(Image.open(io.BytesIO(raw)).convert('RGB'), np.float32)


def load_disk(path):
    if not os.path.exists(path):
        return None
    return np.asarray(Image.open(path).convert('RGB'), np.float32)


def stats(rgb):
    y = luma(rgb).ravel()
    p = np.percentile(y, [5, 50, 95, 99])
    m = rgb.reshape(-1, 3).mean(0)
    return dict(p5=p[0], med=p[1], mean=y.mean(), p95=p[2], p99=p[3], rgb=m)


def main():
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    unity = args[0] if args else os.path.join(REPO, REL)
    md = '--md' in sys.argv
    out = []
    for i in IDS:
        for k in KINDS:
            name = f'{i}_{k}'
            old = load_git(f'{REL}/{name}.png')
            new = load_disk(os.path.join(unity, name + '.png'))
            o = stats(old) if old is not None else None
            n = stats(new) if new is not None else None
            out.append((name, o, n, os.path.getsize(os.path.join(unity, name + '.png')) if new is not None else 0))
    if md:
        print('| Doku | Öncesi medyan | Öncesi p5 / p95 | Sonrası medyan | Sonrası ortalama | Sonrası p5 / p95 / p99 | Sonrası RGB ort. | Boyut |')
        print('|---|---:|---|---:|---:|---|---|---:|')
    for name, o, n, size in out:
        if n is None:
            print(f'{name}: YOK'); continue
        rgb = n['rgb']
        if md:
            oo = f"{o['med']:.0f} | {o['p5']:.0f} / {o['p95']:.0f}" if o else '– | –'
            print(f"| `{name}` | {oo} | **{n['med']:.0f}** | {n['mean']:.1f} | {n['p5']:.0f} / {n['p95']:.0f} / {n['p99']:.0f} | {rgb[0]:.0f},{rgb[1]:.0f},{rgb[2]:.0f} | {size/1024:.0f} KB |")
        else:
            print(f"{name:22s} önce med {o['med'] if o else -1:5.1f} p5 {o['p5'] if o else -1:4.0f} p95 {o['p95'] if o else -1:4.0f} | sonra med {n['med']:5.1f} ort {n['mean']:5.1f} p5 {n['p5']:4.1f} p95 {n['p95']:4.1f} p99 {n['p99']:4.1f} rgb {rgb[0]:.0f},{rgb[1]:.0f},{rgb[2]:.0f} {size/1024:.0f}KB")
    # normaller
    print()
    if md:
        print('| Normal | 1024² | R ort (std) | G ort (std) | B ort (std) | G ekseni: üst yarı − alt yarı | Kenar dikişi (tileable) |')
        print('|---|---|---|---|---|---|---:|')
    for i in IDS:
        for k in KINDS:
            name = f'{i}_{k}_n'
            p = os.path.join(unity, name + '.png')
            a = load_disk(p)
            if a is None:
                print(name, 'YOK'); continue
            n = a / 255.0 * 2.0 - 1.0
            h, w = a.shape[:2]
            top = n[:h // 2, :, 1].mean(); bot = n[h // 2:, :, 1].mean()
            seam = np.abs(a[0] - a[-1]).mean() + np.abs(a[:, 0] - a[:, -1]).mean()
            if md:
                print(f"| `{name}` | {w}×{h} | {n[...,0].mean():+.3f} ({n[...,0].std():.3f}) | {n[...,1].mean():+.3f} ({n[...,1].std():.3f}) | {n[...,2].mean():+.3f} ({n[...,2].std():.3f}) | {top:+.3f} − {bot:+.3f} | {seam:.1f} |")
            else:
                print(f"{name:24s} {w}x{h} R {n[...,0].mean():+.3f}({n[...,0].std():.3f}) G {n[...,1].mean():+.3f}({n[...,1].std():.3f}) B {n[...,2].mean():+.3f}({n[...,2].std():.3f}) G üst-alt {top:+.3f}-{bot:+.3f} dikiş {seam:.1f} {os.path.getsize(p)/1024:.0f}KB")
    g = os.path.join(unity, 'grunge_blend.png')
    if os.path.exists(g):
        a = np.asarray(Image.open(g), np.float32) / 255.0
        seam = np.abs(a[0] - a[-1]).mean() + np.abs(a[:, 0] - a[:, -1]).mean()
        print(f"grunge_blend: {a.shape[1]}x{a.shape[0]} mod={Image.open(g).mode} ort {a.mean():.3f} std {a.std():.3f} min {a.min():.2f} max {a.max():.2f} p5 {np.percentile(a,5):.2f} p95 {np.percentile(a,95):.2f} dikiş {seam:.3f} {os.path.getsize(g)/1024:.0f}KB")


if __name__ == '__main__':
    main()
