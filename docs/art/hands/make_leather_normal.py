#!/usr/bin/env python3
"""D32 el normal haritası — dalga 2 doku düzeltmesi.

Eski d32_hand_normal.png tamamen yüksek frekanslı gürültüydü (dikiş/tanecik yapısı yok):
B kanalı ortalaması 239 → ortalama eğim ~20°, 1024²'de piksel-piksel zıplıyor; BumpScale 0,45 ile
ekranda kürk gibi tüylü/titrek okunuyordu.

Bu betik onun yerine karo-döşenebilir (FFT ile periyodik) bir *yıpranmış deri* yükseklik alanı üretir:
  • çakıl taneleri  : 9 px aralıklı, hafif kaydırılmış gaussian kabartmalar (deri gözenek kümeleri)
  • geniş kıvrımlar : 44 px aralıklı, yatayca uzatılmış (ön kol sargısının kat izleri)
  • ince diş        : 3 px aralıklı çok düşük genlikli tanecik
Normal haritası OpenGL (Unity) konvansiyonu: R = -dH/dx, G = +dH/drow, B = 1.

Kullanım: python3 docs/art/hands/make_leather_normal.py <çıktı.png>
"""
import sys
import numpy as np
from PIL import Image

SIZE = 1024
SEED = 3312


def gaussian_kernel(sigma_x, sigma_y):
    """Periyodik FFT için sarmalanmış 2B Gauss çekirdeği (boyut SIZE)."""
    y = np.arange(SIZE)
    y = np.minimum(y, SIZE - y)
    ky = np.exp(-0.5 * (y / sigma_y) ** 2)
    kx = np.exp(-0.5 * (y / sigma_x) ** 2)
    k = np.outer(ky, kx)
    return k / k.sum()


def blurred_impulses(rng, spacing, sigma_x, sigma_y, amp_lo=0.5, amp_hi=1.0, jitter=0.42, positive_only=False):
    """Aralıklı rastgele darbe alanı; FFT ile periyodik gaussian bulanıklık → karo-döşenebilir."""
    field = np.zeros((SIZE, SIZE), dtype=np.float64)
    n = max(1, int(round(SIZE / spacing)))
    step = SIZE / n
    for gy in range(n):
        for gx in range(n):
            cx = (gx + 0.5 + (rng.random() - 0.5) * 2 * jitter) * step
            cy = (gy + 0.5 + (rng.random() - 0.5) * 2 * jitter) * step
            a = amp_lo + (amp_hi - amp_lo) * rng.random()
            if not positive_only and rng.random() < 0.5:
                a = -a
            field[int(round(cy)) % SIZE, int(round(cx)) % SIZE] += a
    k = gaussian_kernel(sigma_x, sigma_y)
    return np.real(np.fft.ifft2(np.fft.fft2(field) * np.fft.fft2(k)))


def norm(a):
    a = a - a.mean()
    s = a.std()
    return a / (s if s > 1e-9 else 1.0)


def build_height():
    rng = np.random.default_rng(SEED)
    pebbles = norm(blurred_impulses(rng, 9.0, 2.3, 2.3, 0.55, 1.0, 0.44, positive_only=True))
    creases = norm(blurred_impulses(rng, 46.0, 7.5, 19.0, 0.5, 1.0, 0.5))
    tooth = norm(blurred_impulses(rng, 3.0, 0.85, 0.85, 0.4, 1.0, 0.3))
    # geniş kıvrımlar yatay kat izleri gibi uzasın: ikinci, dikey olmayan ince şerit
    strips = norm(blurred_impulses(rng, 26.0, 2.0, 30.0, 0.35, 0.8, 0.55))
    h = 1.00 * pebbles + 0.55 * creases + 0.30 * strips + 0.16 * tooth
    # yumuşak sıkıştırma: tepe/koyu uçları kırpılmasın (deri yüzeyi yuvarlak kabartma)
    h = np.tanh(h * 0.75) / 0.75
    return norm(h)


def to_normal(h, slope_gain):
    gx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * 0.5
    gy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * 0.5
    nx = -gx * slope_gain
    ny = gy * slope_gain          # Unity/OpenGL: +G = yukarı (satır azalan yön)
    nz = np.ones_like(h)
    inv = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz)
    return nx * inv, ny * inv, nz * inv


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else "d32_hand_normal_leather.png"
    h = build_height()
    # hedef: normal sapması std 0,12 (ortalama eğim ~8°; eski gürültü haritası ~20°). Kazanç yükseklik
    # alanının kendi gradyan std'sinden hesaplanır, böylece tohum/içerik değişse de şiddet sabit kalır.
    gx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * 0.5
    slope_gain = 0.12 / max(gx.std(), 1e-9)
    nx, ny, nz = to_normal(h, slope_gain)
    tilt = np.degrees(np.arccos(np.clip(nz, -1, 1)))
    rgb = np.stack([nx * 0.5 + 0.5, ny * 0.5 + 0.5, nz * 0.5 + 0.5], axis=-1)
    img = Image.fromarray(np.clip(rgb * 255.0 + 0.5, 0, 255).astype(np.uint8), "RGB")
    img.save(out, optimize=True)
    print("yazıldı:", out, img.size,
          "| eğim ort %.1f° p95 %.1f° | R ort %.1f G ort %.1f B ort %.1f | kazanç %.3f" % (
              tilt.mean(), np.percentile(tilt, 95), rgb[..., 0].mean() * 255, rgb[..., 1].mean() * 255, rgb[..., 2].mean() * 255, slope_gain))


if __name__ == "__main__":
    main()
