#!/usr/bin/env python3
"""Dalga 32 — Drillimpact D27 atlasından 1024 px PBR el dokusu üretir.
Girdi : unity/Assets/Resources/Hands/Drillimpact/arms_gloves_01.png (512, CC0 D27 atlası)
Çıktı : aynı klasörde d32_hand_albedo.png, d32_hand_normal.png, d32_hand_orm.png
ORM sözleşmesi: R metalik, G AO, B 0, A smoothness (URP/Lit).
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Hands', 'Drillimpact')
SRC = os.path.join(OUT, 'arms_gloves_01.png')
S = 1024
rng = np.random.default_rng(3212)


def smooth_noise(size, sigma, seed):
    r = np.random.default_rng(seed).normal(0.0, 1.0, (size, size)).astype(np.float32)
    im = Image.fromarray(np.uint8(np.clip(r * 0.18 + 0.5, 0, 1) * 255), 'L').filter(ImageFilter.GaussianBlur(sigma))
    a = np.asarray(im, dtype=np.float32) / 255.0
    return (a - a.mean()) / (a.std() + 1e-6)


def fbm(seed):
    n = smooth_noise(S, 1.1, seed) * 0.45 + smooth_noise(S, 3.0, seed + 1) * 0.30 + smooth_noise(S, 9.0, seed + 2) * 0.18 + smooth_noise(S, 28.0, seed + 3) * 0.12
    return n / (n.std() + 1e-6)


def draw_mask():
    """Yükseltilmiş bölgeler ve dikişler için çizim maskeleri (L modunda)."""
    plate = Image.new('L', (S, S), 0)
    d = ImageDraw.Draw(plate)
    for x0 in (205, 1024 - 375):          # sol eldivenin plakası + sağa aynalanmış eşi
        d.rounded_rectangle([x0, 386, x0 + 170, 465], radius=10, fill=255)
    strap = Image.new('L', (S, S), 0)
    d = ImageDraw.Draw(strap)
    for x0, x1 in ((610, 660), (704, 750)):
        d.rectangle([x0, 576, x1, 1012], fill=255)
    buckle = Image.new('L', (S, S), 0)
    d = ImageDraw.Draw(buckle)
    for box in ((618, 772, 654, 828), (712, 816, 744, 866)):
        d.rounded_rectangle(box, radius=5, fill=255)
    stitch = Image.new('L', (S, S), 0)
    d = ImageDraw.Draw(stitch)

    def dashed(p0, p1, dash=11, gap=7, width=3, fill=255):
        x0, y0 = p0; x1, y1 = p1
        dx, dy = x1 - x0, y1 - y0
        ln = max(abs(dx), abs(dy))
        steps = int(ln // (dash + gap)) + 1
        for i in range(steps):
            t0 = (i * (dash + gap)) / max(ln, 1)
            t1 = min((i * (dash + gap) + dash) / max(ln, 1), 1.0)
            d.line([(x0 + dx * t0, y0 + dy * t0), (x0 + dx * t1, y0 + dy * t1)], fill=fill, width=width)

    # eldiven sırt plakalarının dikiş çerçevesi
    for x0 in (205, 1024 - 375):
        dashed((x0 - 10, 376), (x0 + 180, 376)); dashed((x0 - 10, 476), (x0 + 180, 476))
        dashed((x0 - 10, 376), (x0 - 10, 476)); dashed((x0 + 180, 376), (x0 + 180, 476))
    # parmak boğumu dikiş bantları (atlas üst yarısı; parmak kolonları)
    for y in (74, 132, 190):
        for xa, xb in ((104, 432), (592, 920)):
            dashed((xa, y), (xb, y), dash=9, gap=6, width=2)
    # bilek manşeti dikişleri
    for y in (506, 540):
        dashed((36, y), (988, y), dash=13, gap=7, width=3)
    # ön kol kayış dikişleri
    for x in (614, 656, 708, 746):
        dashed((x, 580), (x, 1008), dash=10, gap=6, width=2)
    return (np.asarray(plate.filter(ImageFilter.GaussianBlur(1.2)), np.float32) / 255.0,
            np.asarray(strap.filter(ImageFilter.GaussianBlur(1.2)), np.float32) / 255.0,
            np.asarray(buckle.filter(ImageFilter.GaussianBlur(1.0)), np.float32) / 255.0,
            np.asarray(stitch.filter(ImageFilter.GaussianBlur(0.6)), np.float32) / 255.0)


def main():
    base = Image.open(SRC).convert('RGB').resize((S, S), Image.LANCZOS)
    b = np.asarray(base, np.float32) / 255.0
    lum = b @ np.array([0.299, 0.587, 0.114], np.float32)
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    glove = np.clip((578.0 - yy) / 6.0, 0, 1)[..., None]      # 1 = eldiven (üst), 0 = ön kol
    arm = 1.0 - glove

    g = fbm(11)
    pores = smooth_noise(S, 0.7, 77)
    scratch_src = Image.new('L', (S, S), 0)
    d = ImageDraw.Draw(scratch_src)
    r = np.random.default_rng(808)
    for _ in range(95):
        x, y = int(r.uniform(20, S - 20)), int(r.uniform(20, S - 20))
        ln = int(r.uniform(10, 46)); ang = r.uniform(-0.7, 0.7)
        d.line([(x, y), (x + int(np.cos(ang) * ln), y + int(np.sin(ang) * ln))], fill=int(r.uniform(50, 150)), width=1)
    scratch = np.asarray(scratch_src.filter(ImageFilter.GaussianBlur(0.5)), np.float32) / 255.0

    plate, strap, buckle, stitch = draw_mask()

    # --- Renk: eldiven ve ön kol aynı soğuk-kömür ailesinde (R/B ≈ 0,88) ---
    # Dalga 37 bulgusu: ön kol sıcak kahve (1,02/0,91/0,80) idi; karedeki sıcak ocak ışığı (doğrusal R/B ≈ 2,3)
    # onu turuncu-kahve, benekli yanık tene çeviriyor, soğuk gri eldivenle bilekte renk kopukluğu oluşuyordu.
    # Çözüm: kolu da eldivenin soğuk-kömür/kararmış deri ailesine çek (aynı ton ekseni, biraz daha koyu),
    # mottling kontrastını düşür (benek kaybolur, kırışık/plaka detayı kalır), ortalamayı koyu ama zifiri olmayan
    # aralıkta tut. Sıcak ışıkta ikisi de aynı nötr-koyu gri-kahve tona okunur.
    glum = (lum - lum[glove[..., 0] > 0.5].mean()) * 1.00 + 0.245
    glum = np.clip(glum, 0.05, 0.50)
    glove_col = np.stack([glum * 0.94, glum * 0.98, glum * 1.06], -1)
    # aşınmış kenarlarda soğuk-gri toz (eski sıcak [0,40 0,34 0,26] lekesi kaldırıldı)
    worn = np.clip((lum - 0.30) * 3.2, 0, 1)[..., None]
    glove_col = glove_col * (1 - 0.12 * worn) + np.array([0.34, 0.35, 0.38], np.float32) * 0.12 * worn
    # Ön kol: aynı soğuk-kömür ailesi, eldivenden ~%15 daha koyu (yağlı deri / kararmış zırh kolu)
    alum = (lum - lum[arm[..., 0] > 0.5].mean()) * 0.55 + 0.205
    alum = np.clip(alum, 0.035, 0.44)
    arm_col = np.stack([alum * 0.93, alum * 0.97, alum * 1.06], -1)
    albedo = glove_col * glove + arm_col * arm

    # gözenek / deri tanesi ve ince çizikler (nötr-soğuk, benek yapmayacak düşük genlik)
    grain = (g * 0.015 + pores * 0.007)[..., None]
    albedo = albedo + grain * np.array([0.97, 0.98, 1.00], np.float32)
    albedo = albedo + scratch[..., None] * 0.055 * np.array([0.88, 0.90, 0.94], np.float32)

    # plakalar: kararmış çelik, yönde çekilmiş fırça izi
    brushed = smooth_noise(S, 2.0, 33)
    steel = np.stack([0.275 + 0.024 * brushed, 0.288 + 0.024 * brushed, 0.315 + 0.028 * brushed], -1)
    albedo = albedo * (1 - plate[..., None]) + steel * plate[..., None]
    # plaka kenarı: dış koyu oluk, iç açık pah (geometrik okunurluk)
    edge_dark = np.clip((plate - np.asarray(Image.fromarray(np.uint8(plate * 255)).filter(ImageFilter.GaussianBlur(7)), np.float32) / 255.0) * 6.0, 0, 1)[..., None]
    albedo = albedo * (1 - 0.45 * edge_dark)
    bevel = np.clip((np.asarray(Image.fromarray(np.uint8(plate * 255)).filter(ImageFilter.GaussianBlur(1.5)), np.float32) / 255.0 - 0.55) * 2.2, 0, 1)[..., None]
    albedo = albedo + bevel * 0.075 * np.array([0.92, 0.96, 1.0], np.float32)
    # kayışlar: koyu tabaklanmış deri
    strap_col = np.array([0.070, 0.068, 0.068], np.float32) + (g * 0.020)[..., None]
    albedo = albedo * (1 - strap[..., None]) + strap_col * strap[..., None]
    # tokalar: eskitilmiş koyu bronz (parlak pirinç değil)
    brass = np.array([0.33, 0.27, 0.19], np.float32) + (g * 0.035)[..., None]
    albedo = albedo * (1 - buckle[..., None]) + brass * buckle[..., None]
    # dikişler: koyu iplik oluğu + açık mumlu iplik
    albedo = albedo * (1 - 0.62 * stitch[..., None]) + stitch[..., None] * np.array([0.30, 0.285, 0.27], np.float32) * 0.62

    # --- Yükseklik / normal ---
    height = 0.5 + g * 0.040 + pores * 0.012
    height += plate * 0.085 + strap * 0.075 + buckle * 0.065
    height -= stitch * 0.10
    # plaka çevresi oluk
    hb = np.asarray(Image.fromarray(np.uint8(plate * 255)).filter(ImageFilter.GaussianBlur(4.5)), np.float32) / 255.0
    height -= np.clip((plate - hb) * 2.5, 0, 1) * 0.11
    # perçinler (plaka köşeleri)
    rivet = Image.new('L', (S, S), 0)
    rd = ImageDraw.Draw(rivet)
    for x0 in (205, 1024 - 375):
        for cx, cy in ((x0 + 14, 400), (x0 + 156, 400), (x0 + 14, 451), (x0 + 156, 451), (x0 + 85, 425)):
            rd.ellipse([cx - 5, cy - 5, cx + 5, cy + 5], fill=255)
    riv = np.asarray(rivet.filter(ImageFilter.GaussianBlur(1.0)), np.float32) / 255.0
    height += riv * 0.10
    albedo = albedo * (1 - riv[..., None] * 0.75) + np.array([0.40, 0.36, 0.30], np.float32) * riv[..., None] * 0.75

    gy, gx = np.gradient(height)
    strength = 22.0
    nx = -gx * strength
    ny = gy * strength
    nz = np.ones_like(nx)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    normal = np.stack([nx / ln, ny / ln, nz / ln], -1) * 0.5 + 0.5

    # --- ORM: R metalik, G AO, B 0, A smoothness ---
    # Dalga 37: eldiven 0,38 / kol 0,23 smoothness + BumpScale 0,95 karede yağlı-parlak, benekli bir cila
    # veriyordu. Deri artık mat: kol 0,185, eldiven 0,28; plaka/toka/deri de bir tık daha pürüzlü.
    metallic = plate * 0.72 + buckle * 0.75 + riv * 0.75
    metallic = np.clip(metallic, 0, 1)
    ao = 1.0 - np.clip(stitch * 0.45 + np.clip((plate - hb) * 2.5, 0, 1) * 0.35, 0, 0.75)
    smooth = 0.185 + 0.095 * glove[..., 0]
    smooth = smooth * (1 - plate) + 0.38 * plate
    smooth = smooth * (1 - strap) + 0.24 * strap
    smooth = smooth * (1 - buckle) + 0.40 * buckle
    smooth = smooth * (1 - riv) + 0.40 * riv
    smooth = smooth + g * 0.028 + pores * 0.014
    smooth = np.clip(smooth, 0.05, 0.70)
    orm = np.stack([metallic, ao, np.zeros_like(ao), smooth], -1)

    Image.fromarray(np.uint8(np.clip(albedo, 0, 1) * 255), 'RGB').save(os.path.join(OUT, 'd32_hand_albedo.png'))
    Image.fromarray(np.uint8(np.clip(normal, 0, 1) * 255), 'RGB').save(os.path.join(OUT, 'd32_hand_normal.png'))
    Image.fromarray(np.uint8(np.clip(orm, 0, 1) * 255), 'RGBA').save(os.path.join(OUT, 'd32_hand_orm.png'))
    print('D32 hand textures written to', OUT)


if __name__ == '__main__':
    main()
