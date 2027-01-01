#!/usr/bin/env python3
"""Dalga 32 — Pala_D32 için 4 malzemelik PBR doku seti (512 px) üretir.
Çıktı: d32_pala_{steel,edge,brass,leather}_{albedo,normal,orm}.png
ORM: R metalik, G AO, B 0, A smoothness.
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Hands', 'Drillimpact')
S = 512


def noise(sigma, seed, size=S):
    r = np.random.default_rng(seed).normal(0, 1, (size, size)).astype(np.float32)
    im = Image.fromarray(np.uint8(np.clip(r * 0.18 + 0.5, 0, 1) * 255), 'L').filter(ImageFilter.GaussianBlur(sigma))
    a = np.asarray(im, np.float32) / 255.0
    return (a - a.mean()) / (a.std() + 1e-6)


def height_to_normal(height, strength):
    gy, gx = np.gradient(height.astype(np.float32))
    nx = -gx * strength
    ny = gy * strength
    nz = np.ones_like(nx)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    return np.stack([nx / ln, ny / ln, nz / ln], -1) * 0.5 + 0.5


def save(name, albedo, normal, metallic, ao, smoothness):
    metallic = np.broadcast_to(np.asarray(metallic, np.float32), (S, S))
    ao = np.broadcast_to(np.asarray(ao, np.float32), (S, S))
    smoothness = np.broadcast_to(np.asarray(smoothness, np.float32), (S, S))
    rgb = np.uint8(np.clip(albedo, 0, 1) * 255)
    Image.fromarray(rgb, 'RGB').save(os.path.join(OUT, 'd32_pala_%s_albedo.png' % name))
    Image.fromarray(np.uint8(np.clip(normal, 0, 1) * 255), 'RGB').save(os.path.join(OUT, 'd32_pala_%s_normal.png' % name))
    orm = np.stack([metallic, ao, np.zeros_like(ao), smoothness], -1)
    Image.fromarray(np.uint8(np.clip(orm, 0, 1) * 255), 'RGBA').save(os.path.join(OUT, 'd32_pala_%s_orm.png' % name))
    print('wrote', name)


def scratches(seed, count, length=(12, 70), width=1, blur=0.4):
    im = Image.new('L', (S, S), 0)
    d = ImageDraw.Draw(im)
    r = np.random.default_rng(seed)
    for _ in range(count):
        x, y = int(r.uniform(0, S)), int(r.uniform(0, S))
        ln = int(r.uniform(*length))
        ang = r.normal(0.0, 0.25) if r.random() < 0.7 else r.uniform(0, np.pi)
        d.line([(x, y), (x + int(np.cos(ang) * ln), y + int(np.sin(ang) * ln))], fill=int(r.uniform(60, 190)), width=width)
    return np.asarray(im.filter(ImageFilter.GaussianBlur(blur)), np.float32) / 255.0


# --- 1. Kararmış dövme çelik gövde ---
# Dalga 37: eski gövde 0,205 taban + 0,94/0,97/1,08 mavi ton + _BaseColor 1,85-2,0 ile karede açık gri-mavi
# bir patlama veriyordu. Yeni gövde daha koyu, daha az mavi (R/B 0,91), benek/leke kontrastı yarıya indirildi;
# grimdark koyu çelik, detay yine okunur.
g = noise(1.0, 1) * 0.5 + noise(4.0, 2) * 0.3 + noise(16.0, 3) * 0.2
dents = noise(22.0, 4)
sc = scratches(5, 85)
base = 0.175 + 0.018 * g + 0.020 * dents
albedo = np.stack([base * 0.955, base * 0.98, base * 1.045], -1)
albedo += sc[..., None] * 0.07 * np.array([0.85, 0.90, 0.97], np.float32)
# dövme tavı/sıcak pas lekeleri (azaltıldı)
stain = np.clip(noise(30.0, 6), 0, 2)[..., None] * 0.5
albedo = albedo * (1 - 0.06 * stain) + np.array([0.17, 0.14, 0.11], np.float32) * 0.06 * stain
height = g * 0.035 + dents * 0.055 + sc * 0.025
save('steel', albedo, height_to_normal(height, 26), 0.78, 1 - np.clip(sc * 0.15 + np.clip(-g, 0, 2) * 0.05, 0, 0.4),
     0.36 + g * 0.035 + dents * 0.02)

# --- 2. Açık çelik ağız (bileme izleri v) ---
lines = noise(0.8, 11, S)
lines = np.asarray(Image.fromarray(np.uint8(np.clip(lines * 0.18 + 0.5, 0, 1) * 255)).resize((S, S))).astype(np.float32) / 255.0
r = np.random.default_rng(12)
row = r.normal(0, 1, (S, 1)).astype(np.float32)
row = np.repeat(row, S, axis=1)
row = np.asarray(Image.fromarray(np.uint8(np.clip(row * 0.18 + 0.5, 0, 1) * 255)).filter(ImageFilter.GaussianBlur(0.6)), np.float32) / 255.0
row = (row - row.mean()) / (row.std() + 1e-6)
sc = scratches(13, 55, (20, 90), 1)
# Ağız: ince parlak soğuk çelik şerit — sıcak sarı tonu (0,965/0,88) nötr-soğuğa çekildi, taban 0,69 -> 0,60.
base = 0.60 + 0.026 * row + 0.020 * g + 0.02 * sc
albedo = np.stack([base * 0.97, base * 0.985, base * 1.00], -1)
height = row * 0.03 + g * 0.018 + sc * 0.015
save('edge', albedo, height_to_normal(height, 18), 0.85, 1 - np.clip(sc * 0.2, 0, 0.3), 0.56 + row * 0.03 + g * 0.02)

# --- 3. Eski bronz (balçak, topuz, perçin) ---
# Dalga 37: eski parlak pirinç (0,47/0,355/0,175 = sRGB 120,91,45) + _BaseColor (0,58/0,78/1,30) karede
# yeşilimsi altın halka gibi okuyordu. Yeni: koyu, eskitilmiş bronz (sRGB ~88,70,48), R>G>B, mat.
g = noise(1.2, 21) * 0.5 + noise(5.0, 22) * 0.3 + noise(18.0, 23) * 0.2
tarnish = np.clip(noise(26.0, 24), 0, 2)
sc = scratches(25, 40)
base = np.array([0.345, 0.275, 0.190], np.float32) + (g * 0.028)[..., None]
albedo = base * (1 - 0.28 * tarnish[..., None]) + np.array([0.17, 0.15, 0.125], np.float32) * 0.28 * tarnish[..., None]
albedo += sc[..., None] * 0.05 * np.array([0.82, 0.78, 0.70], np.float32)
height = g * 0.035 + tarnish * 0.01 + sc * 0.02
save('brass', albedo, height_to_normal(height, 20), 0.72 * (1 - 0.15 * tarnish), 1 - np.clip(tarnish * 0.12 + sc * 0.1, 0, 0.4),
     0.40 - 0.06 * tarnish + g * 0.035)

# --- 4. Deri kabza sargısı ---
g = noise(1.0, 31) * 0.45 + noise(3.5, 32) * 0.35 + noise(12.0, 33) * 0.2
sc = scratches(35, 30, (8, 30), 1, 0.3)
# Dalga 37: sıcak kahve (1,12/0,90/0,72) sargı karede turuncuya kaçıyordu; eldiven ailesiyle aynı nötr-koyu deri.
base = 0.135 + 0.026 * g
albedo = np.stack([base * 1.02, base * 0.94, base * 0.86], -1)
albedo += sc[..., None] * 0.045 * np.array([0.86, 0.84, 0.80], np.float32)
# sargı halkası olukları (yatay)
yy = np.mgrid[0:S, 0:S][0].astype(np.float32)
ribs = 0.5 + 0.5 * np.sin(yy / S * 2 * np.pi * 12)
albedo *= (0.82 + 0.18 * ribs)[..., None]
height = g * 0.05 + ribs * 0.10 + sc * 0.02
save('leather', albedo, height_to_normal(height, 24), np.zeros((S, S), np.float32), 1 - 0.25 * (1 - ribs),
     0.26 + g * 0.035)
