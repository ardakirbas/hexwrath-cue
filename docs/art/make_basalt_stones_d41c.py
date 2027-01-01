#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
D41-C — fırlatılabilir taşlar ("kara küre") için 512x512 KUSURSUZ DÖŞENEBİLİR
bazalt/kömür albedo + normal dokusu.

Çıktı: unity/Assets/Resources/Art/Env/Stones/basalt_albedo.png  (sRGB)
       unity/Assets/Resources/Art/Env/Stones/basalt_normal.png  (lineer, normal map)

Tasarım hedefi (D41-C brief):
  - soğuk-kömür/bazalt gri taban (R <= B, düşük doygunluk), iri taneler, ince çatlak ağı,
    çatlak dibinde hafif sıcak toz (sıcak ışıkta turuncuya boğulmamak için çok düşük pay)
  - karanlıkta kara delik olmayacak orta ton: medyan ~0,42 sRGB (107), p5 ~0,24, p95 ~0,66
  - normal: taneli + çatlak oluklu, eğim sınırlı (x^2+y^2 < 0,7 -> z asla 0'a düşmez)

Döşenebilirlik: FFT gürültüsü, dairesel (wrap) Worley ve mode='wrap' Gauss bulanıklığı
kullanıldığı için kenarlar birebir örtüşür (kenar dikişi yok).

Kullanım:  python3 docs/art/make_basalt_stones_d41c.py
"""
import os
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

S = 512
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "unity", "Assets", "Resources", "Art", "Env", "Stones")


def periodic_noise(n, beta, rng, fmin=1.0, fmax=None):
    """1/f^beta güç spektrumlu, tamamen periyodik (döşenebilir) gürültü, 0..1'e normalize."""
    f = np.fft.fftfreq(n) * n
    fx, fy = np.meshgrid(f, f)
    r = np.sqrt(fx * fx + fy * fy)
    r[0, 0] = 1.0
    amp = 1.0 / np.power(r, beta)
    amp[r < fmin] = 0.0
    if fmax is not None:
        amp[r > fmax] = 0.0
    amp[0, 0] = 0.0
    spec = amp * np.exp(2j * np.pi * rng.random((n, n)))
    img = np.real(np.fft.ifft2(spec))
    img -= img.min()
    img /= max(img.max(), 1e-9)
    return img


def worley_edges(n, cells, rng, jitter=0.85):
    """Dairesel (wrap) Worley: F2-F1 -> hücre kenarları. 0 = kenar (çatlak), 1 = hücre içi."""
    pts = []
    for cy in range(cells):
        for cx in range(cells):
            px = (cx + 0.5 + (rng.random() - 0.5) * jitter) / cells
            py = (cy + 0.5 + (rng.random() - 0.5) * jitter) / cells
            pts.append((px % 1.0, py % 1.0))
    pts = np.array(pts)
    ys, xs = np.mgrid[0:n, 0:n] / float(n)
    f1 = np.full((n, n), 9.0)
    f2 = np.full((n, n), 9.0)
    for (px, py) in pts:
        dx = np.abs(xs - px)
        dx = np.minimum(dx, 1.0 - dx)
        dy = np.abs(ys - py)
        dy = np.minimum(dy, 1.0 - dy)
        d = np.sqrt(dx * dx + dy * dy)
        f2 = np.where(d < f1, f1, np.minimum(f2, d))
        f1 = np.minimum(f1, d)
    return f2 - f1


def worley_cells(n, cells, rng, jitter=0.9):
    """Dairesel Worley: her piksel için en yakın hücrenin (F1, hücre rastgele değeri 0..1)."""
    pts = []
    vals = []
    for cy in range(cells):
        for cx in range(cells):
            pts.append(((cx + 0.5 + (rng.random() - 0.5) * jitter) / cells % 1.0,
                        (cy + 0.5 + (rng.random() - 0.5) * jitter) / cells % 1.0))
            vals.append(rng.random())
    pts = np.array(pts); vals = np.array(vals)
    ys, xs = np.mgrid[0:n, 0:n] / float(n)
    f1 = np.full((n, n), 9.0)
    idv = np.zeros((n, n))
    for k, (px, py) in enumerate(pts):
        dx = np.abs(xs - px); dx = np.minimum(dx, 1.0 - dx)
        dy = np.abs(ys - py); dy = np.minimum(dy, 1.0 - dy)
        d = np.sqrt(dx * dx + dy * dy)
        m = d < f1
        f1 = np.where(m, d, f1)
        idv = np.where(m, vals[k], idv)
    return f1, idv


def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0 + 1e-9), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def main():
    os.makedirs(OUT, exist_ok=True)
    rng = np.random.default_rng(4103)  # D41-C sabit tohum

    # ── 1) Yükseklik alanı: iri taneler + orta taneler + ince toz + çatlak olukları ──
    big = periodic_noise(S, 2.2, rng, fmin=2, fmax=10)       # iri kütle dalgalanması
    mid = periodic_noise(S, 1.5, rng, fmin=6, fmax=48)       # tane kümeleri
    fine = periodic_noise(S, 1.0, rng, fmin=40, fmax=180)    # ince tane
    grit = periodic_noise(S, 0.2, rng, fmin=120, fmax=255)   # kum/pürüz

    # çatlak ağı: iki ölçek, kırık/kopuk (düşük frekans maskesiyle seyreltildi) — düzenli "çamur" ağı değil
    edge_big = worley_edges(S, 4, rng, jitter=1.0)
    edge_small = worley_edges(S, 9, rng, jitter=1.0)
    crack_big = 1.0 - smoothstep(0.0, 0.014, edge_big)
    crack_small = 1.0 - smoothstep(0.0, 0.009, edge_small)
    keep_big = smoothstep(0.30, 0.62, periodic_noise(S, 1.9, rng, fmin=1, fmax=5))
    keep_small = smoothstep(0.50, 0.80, periodic_noise(S, 1.7, rng, fmin=2, fmax=9))
    crack = np.clip(crack_big * keep_big * 0.95 + crack_small * keep_small * 0.55, 0.0, 1.0)

    # taneler: Worley hücreleri = iri kristal taneleri (her hücre farklı ton), + seyrek benek/gözenek
    f1g, gid = worley_cells(S, 26, rng, jitter=1.0)
    grain = (gid - 0.5) * 0.55 + 0.45 * (1.0 - smoothstep(0.0, 0.055, f1g)) * (gid - 0.35)
    speck = smoothstep(0.80, 0.98, periodic_noise(S, 0.6, rng, fmin=90, fmax=250))
    pore = smoothstep(0.82, 0.99, periodic_noise(S, 0.6, rng, fmin=70, fmax=200))

    height = (0.34 * big + 0.32 * mid + 0.15 * fine + 0.06 * grit)
    height = height - 0.38 * crack                            # çatlak = oluk
    height = height + 0.14 * grain + 0.10 * speck - 0.08 * pore
    height = (height - height.min()) / (height.max() - height.min() + 1e-9)

    # ── 2) Albedo: soğuk-kömür/bazalt gri, hafif sıcak toz çatlak omuzlarında ──
    tone = 0.62 + 0.42 * (big - 0.5) + 0.36 * (mid - 0.5) + 0.20 * (fine - 0.5)
    tone = np.clip(tone, 0.0, 1.6)
    tone *= (1.0 - 0.46 * crack)                              # çatlak dibi koyu
    tone *= (1.0 - 0.18 * pore)
    tone += 0.20 * grain + 0.14 * speck                       # iri kristal taneleri + açık benekler
    # hedef medyan ~0,42 sRGB
    tone = tone / max(np.median(tone), 1e-6) * 0.42
    tone = np.clip(tone, 0.10, 0.86)

    # soğuk taban: B > G > R (bazalt), hafif sıcak toz: çatlak omzunun 1-2 px dışı
    shoulder = np.clip(gaussian_filter(crack, 2.2, mode="wrap") - crack * 0.85, 0.0, 1.0)
    dust = shoulder * (0.35 + 0.65 * periodic_noise(S, 1.8, rng, fmin=3, fmax=24))
    dust = np.clip(dust, 0.0, 1.0)

    r = tone * (0.965 + 0.085 * dust) + 0.020 * dust
    g = tone * (1.000 + 0.010 * dust)
    b = tone * (1.045 - 0.050 * dust)
    alb = np.stack([r, g, b], axis=-1)
    alb = np.clip(alb, 0.0, 1.0)

    # ── 3) Normal: yükseklik gradyanı (dairesel türev -> dikişsiz) ──
    hs = gaussian_filter(height, 0.9, mode="wrap")
    dx = (np.roll(hs, -1, axis=1) - np.roll(hs, 1, axis=1)) * 0.5
    dy = (np.roll(hs, -1, axis=0) - np.roll(hs, 1, axis=0)) * 0.5
    strength = 14.0
    nx = -dx * strength * S * 0.01
    ny = -dy * strength * S * 0.01
    nz = np.ones_like(nx)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    nx, ny, nz = nx / ln, ny / ln, nz / ln
    # eğim tavanı: x^2+y^2 <= 0.62 (z en az ~0.61 -> asla sıfır normal üretmez)
    r2 = nx * nx + ny * ny
    cap = 0.62
    k = np.where(r2 > cap, np.sqrt(cap / np.maximum(r2, 1e-9)), 1.0)
    nx, ny = nx * k, ny * k
    nz = np.sqrt(np.clip(1.0 - nx * nx - ny * ny, 0.0, 1.0))
    nrm = np.stack([nx * 0.5 + 0.5, ny * 0.5 + 0.5, nz * 0.5 + 0.5], axis=-1)

    # ── 4) Kaydet ──
    a8 = np.clip(alb * 255.0 + 0.5, 0, 255).astype(np.uint8)
    n8 = np.clip(nrm * 255.0 + 0.5, 0, 255).astype(np.uint8)
    pa = os.path.join(OUT, "basalt_albedo.png")
    pn = os.path.join(OUT, "basalt_normal.png")
    Image.fromarray(a8, "RGB").save(pa, optimize=True)
    Image.fromarray(n8, "RGB").save(pn, optimize=True)

    # ── 5) Ölçüm ──
    def stats(name, arr8):
        v = arr8.reshape(-1, 3).astype(np.float32)
        lum = v.mean(axis=1)
        p = np.percentile(lum, [5, 50, 95])
        sat = (v.max(axis=1) - v.min(axis=1)) / np.maximum(v.max(axis=1), 1.0)
        print(f"{name}: ort RGB ({v[:,0].mean():.1f},{v[:,1].mean():.1f},{v[:,2].mean():.1f}) "
              f"medyan {p[1]:.0f}  p5 {p[0]:.0f}  p95 {p[2]:.0f}  doygunluk ort {sat.mean():.3f} "
              f"R-B ort {(v[:,0]-v[:,2]).mean():+.1f}")

    stats("basalt_albedo", a8)
    stats("basalt_normal", n8)
    n = nrm.reshape(-1, 3) * 2 - 1
    print("normal: x2+y2 max %.3f  z min %.3f" % ((n[:, 0] ** 2 + n[:, 1] ** 2).max(), n[:, 2].min()))
    # dikiş kontrolü: ilk/son satır-sütun farkı (dikişsizlik ölçüsü)
    for nm, arr in (("albedo", alb), ("normal", nrm)):
        seam_x = np.abs(arr[:, 0, :] - arr[:, -1, :]).mean()
        seam_y = np.abs(arr[0, :, :] - arr[-1, :, :]).mean()
        inner = np.abs(arr[:, 1, :] - arr[:, 0, :]).mean()
        print(f"{nm}: dikiş farkı x {seam_x*255:.1f} y {seam_y*255:.1f} (iç komşuluk {inner*255:.1f}) /255")
    print("yazıldı:", pa, pn)


if __name__ == "__main__":
    main()
