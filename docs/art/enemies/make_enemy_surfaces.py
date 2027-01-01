"""Hexwrath — Dalga 3 (B-04): grimdark düşman modelleri için ek yüzey dokuları.

Üretir (Resources/Art/Surfaces):
    enemy_rag.png    + _n + _orm   — yırtık bez/pelerin: dikey dokuma lifleri, yıpranmış delikler, koyu kir
    enemy_iron.png   + _n + _orm   — dövme kara demir: çekiç izleri, çizikler, perçin sırası (zırh/bronz'dan daha koyu)
    enemy_ember.png  + _n + _orm   — yanmış kül kabuğu: parlak kor damarları (emissive haritası olarak da kullanılır)

Gri çarpan dokulardır: URP/Lit _BaseMap'e takılır, renk _BaseColor'dan gelir (ortalama ~0.78–0.86).
_orm / _n haritaları ve .meta dosyaları docs/art/surface-textures/make_pbr_maps.py'deki
make_orm()/write_meta() ile aynı kurallarla üretilir (sRGB kapalı, benzersiz guid).

Kullanım:  python3 docs/art/enemies/make_enemy_surfaces.py [unity/Assets/Resources/Art/Surfaces]
"""
import os
import sys
import uuid

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'surface-textures'))
import make_textures as mt          # noqa: E402  (periodic_noise, normalize, cracks, gray, save_rgb ...)
import make_pbr_maps as pm          # noqa: E402  (make_orm, write_meta)

N = 512


def fit_mean(v, target):
    """Gri çarpan dokusunu hedef ortalama parlaklığa ölçekle (mevcut enemy_* dokuları gibi ~0.80)."""
    m = float(np.mean(v))
    return np.clip(v * (target / max(1e-5, m)), 0.0, 1.06)


def make_rag(out):
    """Yırtık bez: dikey dokuma lifleri + yatay atkı izleri, yıpranmış delikler, geniş kir bulutları."""
    rng = np.random.default_rng(101)
    ys, xs = np.mgrid[0:N, 0:N].astype(np.float32)
    warp = mt.normalize(mt.periodic_noise_aniso(N, 96, 6, 102, 3, 0.55))       # dikey lifler
    weft = mt.normalize(mt.periodic_noise_aniso(N, 6, 96, 103, 3, 0.55))       # yatay atkı
    weave = np.where(((xs.astype(int) // 4 + ys.astype(int) // 4) % 2) == 0, warp, weft)
    cloud = mt.normalize(mt.periodic_noise(N, 4, 104, 4, 0.55))
    dirt = mt.warp(np.clip((cloud - 0.52) / 0.20, 0, 1), N, 7, 105, 14)
    tear = mt.cracks_from_noise(N, 5, 106, 0.020, mask_freq=3, mask_thresh=0.52)
    holes = np.zeros((N, N), np.float32)
    for _ in range(26):
        cx, cy = rng.uniform(0, N), rng.uniform(0, N)
        rx, ry = rng.uniform(3, 11), rng.uniform(4, 16)
        dx = np.abs(xs - cx); dx = np.minimum(dx, N - dx)
        dy = np.abs(ys - cy); dy = np.minimum(dy, N - dy)
        holes = np.maximum(holes, np.exp(-((dx / rx) ** 2 + (dy / ry) ** 2)))
    v = 0.84 + 0.13 * (weave - 0.5) + 0.07 * (cloud - 0.5) - 0.20 * dirt - 0.30 * tear - 0.42 * holes
    mt.save_rgb(mt.gray(fit_mean(v, 0.82), (1.0, 0.97, 0.94)), os.path.join(out, 'enemy_rag.png'))


def make_iron(out):
    """Dövme kara demir: çekiç izleri (yuvarlak çukurlar), yağlı parlaklık lekeleri, çizikler, perçin sırası."""
    rng = np.random.default_rng(111)
    ys, xs = np.mgrid[0:N, 0:N].astype(np.float32)
    brush = mt.normalize(mt.periodic_noise_aniso(N, 3, 96, 112, 3, 0.55))
    cloud = mt.normalize(mt.periodic_noise(N, 4, 113, 4, 0.55))
    rust = mt.warp(np.clip((0.56 - cloud) / 0.16, 0, 1), N, 8, 114, 12)         # koyu pas adaları
    fine = mt.periodic_noise(N, 128, 115, 2, 0.5)
    hammer = np.zeros((N, N), np.float32)
    for _ in range(150):
        cx, cy = rng.uniform(0, N), rng.uniform(0, N); r = rng.uniform(7, 18)
        dx = np.abs(xs - cx); dx = np.minimum(dx, N - dx)
        dy = np.abs(ys - cy); dy = np.minimum(dy, N - dy)
        hammer -= 0.075 * np.exp(-(dx * dx + dy * dy) / (r * r))
    v = 0.82 + 0.10 * (brush - 0.5) + 0.05 * (fine - 0.5) + hammer - 0.13 * rust
    for _ in range(80):
        y0 = rng.integers(0, N); x0 = rng.integers(0, N); L = rng.integers(18, 90); sl = rng.uniform(-0.3, 0.3)
        for t in range(L):
            v[int(y0 + sl * t) % N, (x0 + t) % N] = min(1.02, v[int(y0 + sl * t) % N, (x0 + t) % N] * 1.10)
    for row in (0.16, 0.84):
        for k in range(8):
            cx = (k + 0.5) * N / 8; cy = row * N
            dx = np.abs(xs - cx); dx = np.minimum(dx, N - dx)
            dy = np.abs(ys - cy); dy = np.minimum(dy, N - dy)
            d = np.sqrt(dx * dx + dy * dy)
            v += 0.15 * np.exp(-(d ** 2) / 26.0) - 0.20 * np.exp(-((d - 7.0) ** 2) / 3.5)
    mt.save_rgb(mt.gray(fit_mean(v, 0.80), (0.97, 0.98, 1.0)), os.path.join(out, 'enemy_iron.png'))


def make_ember(out):
    """Yanmış kül kabuğu: koyu çatlaklı kabuk, çatlaklarda parlak kor damarları (emissive'da da parlar)."""
    ys, xs = np.mgrid[0:N, 0:N].astype(np.float32)
    f1, edge, ident = mt.voronoi(N, 22, 121, 0.95)
    shell = np.clip(1 - f1 * 1.7, 0, 1) ** 1.4                      # kabuk adacıkları
    vein = mt.cracks_from_noise(N, 6, 122, 0.018, mask_freq=3, mask_thresh=0.46)
    med = mt.normalize(mt.periodic_noise(N, 16, 123, 3, 0.5))
    cloud = mt.normalize(mt.periodic_noise(N, 4, 124, 4, 0.55))
    hot = np.clip(vein * 1.5 + 0.10 * np.clip(1 - f1 * 3.2, 0, 1), 0, 1)   # kor damarları
    v = 0.50 + 0.22 * shell + 0.10 * (med - 0.5) + 0.08 * (cloud - 0.5) + 0.55 * hot
    mt.save_rgb(mt.gray(fit_mean(v, 0.62), (1.0, 0.86, 0.74)), os.path.join(out, 'enemy_ember.png'))


JOBS = [
    ('enemy_rag', make_rag, 'leather'),
    ('enemy_iron', make_iron, 'armor'),
    ('enemy_ember', make_ember, 'basalt'),
]


def main():
    root = sys.argv[1] if len(sys.argv) > 1 else os.path.join(
        HERE, '..', '..', '..', 'unity', 'Assets', 'Resources', 'Art', 'Surfaces')
    root = os.path.abspath(root)
    albedo_meta = os.path.join(root, 'enemy_basalt.png.meta')
    normal_meta = os.path.join(root, '..', 'Env', 'Themes', 'cathedral_wall_n.png.meta')
    for name, fn, kind in JOBS:
        fn(root)
        alb = os.path.join(root, name + '.png')
        rgb = pm.load_rgb(alb)
        orm8, nm8 = pm.make_orm(rgb, kind, seed=sum(ord(c) for c in name))
        op = os.path.join(root, name + '_orm.png')
        for old in (op, op + '.meta', os.path.join(root, name + '_n.png'), os.path.join(root, name + '_n.png.meta')):
            if os.path.exists(old):
                os.remove(old)
        Image.fromarray(orm8, 'RGBA').save(op, optimize=True)
        pm.write_meta(op + '.meta', normal_meta, sRGB=False, texture_type=0)
        if nm8 is not None:
            npth = os.path.join(root, name + '_n.png')
            Image.fromarray(nm8, 'RGB').save(npth, optimize=True)
            pm.write_meta(npth + '.meta', normal_meta, sRGB=False, texture_type=1)
        # albedo meta: mevcut enemy_* şablonundan benzersiz guid ile
        am = alb + '.meta'
        if not os.path.exists(am):
            txt = open(albedo_meta, 'r', encoding='utf-8').read()
            txt = txt.replace(txt.split('\n')[1], 'guid: ' + uuid.uuid4().hex, 1)
            open(am, 'w', encoding='utf-8').write(txt)
        print('  %-14s albedo ort=%.2f  orm ort met=%.2f ao=%.2f sm=%.2f  (%.0f KB)' % (
            name, float(rgb.mean()), orm8[..., 0].mean() / 255.0, orm8[..., 1].mean() / 255.0,
            orm8[..., 3].mean() / 255.0, os.path.getsize(alb) / 1024.0))


if __name__ == '__main__':
    main()
