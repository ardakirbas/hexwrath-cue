#!/usr/bin/env python3
"""Dalga 2 (eller / Kör Pala / sol el büyü küresi) önizleme sayfası — SİMÜLASYON.

Unity bu ortamda çalışmadığı için buradaki görseller gerçek kare değil, HandsModel.cs'teki
materyal değerlerinin aynı sayılarla CPU'da yaklaşık olarak ışıklandırılmasıdır:
  * eller/pala: Lambert difüz + Blinn-Phong spekülar, iki viewmodel ışığı (VmKey/VmRim), düşük ortam;
  * küre: URP/Lit çekirdek + iki eklemeli billboard hale (halo_soft.png alfa profili) formülü.
Ton eşleme yok, sadece doğrusal → sRGB ve kırpma; Unity'nin gerçek kareleri bulut hattında ölçülmeli.

Çıktı: docs/art/hands/wave2_hands_preview.png
Kullanım: python3 docs/art/hands/wave2_preview.py
"""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
RES = os.path.join(ROOT, "unity", "Assets", "Resources", "Hands", "Drillimpact")
LIGHT = os.path.join(ROOT, "unity", "Assets", "Resources", "Art", "Light")

FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
FONT_B = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"

BG = (20, 22, 26)


def font(size, bold=False):
    return ImageFont.truetype(FONT_B if bold else FONT, size)


def srgb_to_lin(c):
    c = np.asarray(c, dtype=np.float32)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def lin_to_srgb(c):
    c = np.clip(np.asarray(c, dtype=np.float32), 0.0, 1.0)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * (c ** (1 / 2.4)) - 0.055)


def hex_lin(h):
    h = h.lstrip("#")
    srgb = np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], dtype=np.float32) / 255.0
    return srgb_to_lin(srgb)


def load_lin(path, mode="RGB"):
    im = Image.open(path).convert(mode)
    a = np.asarray(im, dtype=np.float32) / 255.0
    return srgb_to_lin(a[..., :3])


def load_normal(path):
    a = np.asarray(Image.open(path).convert("RGB"), dtype=np.float32) / 255.0
    return a * 2.0 - 1.0


def normalize(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-6)


# ---------------------------------------------------------------- ışıklandırma
KEY_DIR = normalize(np.array([0.30, 0.22, 0.92], dtype=np.float32))
KEY_COL = np.array([1.0, 0.94, 0.86], dtype=np.float32) * 0.72
RIM_DIR = normalize(np.array([-0.46, 0.26, 0.85], dtype=np.float32))
RIM_COL = np.array([0.70, 0.77, 0.90], dtype=np.float32) * 0.98
AMB_SKY = np.array([0.075, 0.085, 0.105], dtype=np.float32)
AMB_EQ = np.array([0.055, 0.052, 0.048], dtype=np.float32)
VIEW = np.array([0.0, 0.0, 1.0], dtype=np.float32)


def shade(albedo, normal_ts, bump, metallic, smoothness, emission=None, crop=512, size=384):
    """albedo: (H,W,3) doğrusal; normal_ts: (H,W,3) -1..1; dönüş: sRGB uint8 (size,size,3)."""
    albedo = albedo * 1.0
    H = albedo.shape[0]
    o = (H - crop) // 2
    a = albedo[o:o + crop, o:o + crop]
    n = normal_ts[o:o + crop, o:o + crop].copy()
    n[..., 0] *= bump
    n[..., 1] *= bump
    n[..., 2] = 1.0
    n = normalize(n)

    f0 = 0.04 * (1.0 - metallic) + a * metallic
    diff = a * (1.0 - metallic)
    up = np.clip(n[..., 1] * 0.5 + 0.5, 0.0, 1.0)[..., None]
    amb = AMB_EQ * (1.0 - up) + AMB_SKY * up
    col = diff * amb

    shin = float(np.exp2(10.0 * min(max(smoothness, 0.0), 1.0) + 1.0))
    for ldir, lcol in ((KEY_DIR, KEY_COL), (RIM_DIR, RIM_COL)):
        ndl = np.clip((n * ldir).sum(-1), 0.0, 1.0)[..., None]
        col = col + diff * lcol * ndl
        hv = normalize(ldir + VIEW)
        ndh = np.clip((n * hv).sum(-1), 0.0, 1.0)
        # Blinn-Phong, normalized: (s+8)/8 * ndh^s * ndl
        spec = ((shin + 8.0) / 8.0) * np.power(ndh, shin) * ndl[..., 0]
        col = col + f0 * lcol * spec[..., None] * (1.0 - metallic * 0.55)
    if emission is not None:
        col = col + np.asarray(emission, dtype=np.float32)
    out = lin_to_srgb(col)
    img = Image.fromarray((out * 255.0 + 0.5).astype(np.uint8), "RGB")
    return img.resize((size, size), Image.LANCZOS)


def patch(page, draw, x, y, label, sub, f_small, f_tiny, lines=None):
    page.paste_placeholder = None
    draw.rectangle([x - 2, y - 2, x + 1, y + 1], outline=(60, 64, 72))
    draw.text((x, y + page.tile_h + 8), label, font=f_small, fill=(228, 230, 235))
    yy = y + page.tile_h + 8 + f_small.size + 6
    for line in (lines or ([sub] if sub else [])):
        draw.text((x, yy), line, font=f_tiny, fill=(150, 156, 166))
        yy += f_tiny.size + 4


# ---------------------------------------------------------------- küre
def halo_profile():
    a = np.asarray(Image.open(os.path.join(LIGHT, "halo_soft.png")).convert("RGBA"), dtype=np.float32) / 255.0
    al = a[..., 3]
    n = al.shape[0]
    # merkezden sağa doğru alfa (doku radyal olarak simetrik) → prof[k] = yarıçap k piksel
    return al[n // 2, n // 2:]


HALO_PROF = halo_profile()


def halo_alpha(r01):
    """r01: kuad yarı-genişliğine göre 0..1+ yarıçap → alfa."""
    idx = np.clip((r01 * (len(HALO_PROF) - 1)).astype(np.int32), 0, len(HALO_PROF) - 1)
    return np.where(r01 <= 1.0, HALO_PROF[idx], 0.0)


def orb_panel(essence_hex, k, flare, settle, new_style, px=200, orb_px=54.0):
    c = hex_lin(essence_hex)
    white = np.array([1.0, 1.0, 1.0], dtype=np.float32)
    live = max(k, 0.55 * settle)
    size = 0.048 * (0.42 + 0.58 * live) * (1.0 + 0.35 * flare)
    yy, xx = np.mgrid[0:px, 0:px].astype(np.float32)
    cx = cy = (px - 1) / 2.0
    dx, dy = (xx - cx) / orb_px, (yy - cy) / orb_px   # orb yarıçapı = 0,5 → dx^2+dy^2 = 0,25 yüzeyde
    rr = np.sqrt(dx * dx + dy * dy)

    room = np.array([0.012, 0.013, 0.015], dtype=np.float32)
    col = np.broadcast_to(room, (px, px, 3)).copy()

    if not new_style:
        hot = c + (white - c) * (0.5 * flare)
        inten = 0.35 + 0.80 * k + 1.25 * flare + 0.25 * settle
        emis = hot * inten
        base = c + (hot - c) * 0.5
    else:
        hot = c + (white - c) * (0.08 + 0.55 * flare)
        inten = 0.35 + 0.80 * k + 1.25 * flare + 0.25 * settle
        emis = hot * (inten * 0.55)
        base = (c * 0.30) + (hot - c * 0.30) * 0.35

    # --- hale (eklemeli, kuad küre çapının önünde; küre merkezine göre) ---
    if new_style:
        layers = (
            (size * (2.30 + 1.00 * flare + 0.35 * k), c + (white - c) * (0.20 * flare),
             0.42 + 0.38 * k + 0.30 * flare + 0.12 * settle, 0.80 + 0.20 * flare),
            (size * (1.15 + 0.65 * flare), c + (white - c) * (0.55 + 0.35 * flare),
             0.28 + 0.30 * k + 0.34 * flare + 0.08 * settle, 0.85),
        )
        for quad_d, tint, gain, alpha in layers:
            r01 = rr * (size / quad_d)            # orb yarıçapı size/2 → r01 = rr*size/quad_d
            a = halo_alpha(r01) * alpha
            col = col + (tint * gain)[None, None, :] * a[..., None]

    # --- çekirdek (opak küre): yarıçap 0,5 ---
    inside = rr <= 0.5
    nz = np.sqrt(np.clip(0.25 - rr * rr, 0.0, None)) / 0.5      # küre normali z
    nx = dx / 0.5
    ny = -dy / 0.5
    nrm = normalize(np.stack([nx, ny, nz], axis=-1))
    ndl = np.clip((nrm * KEY_DIR).sum(-1), 0.0, 1.0)
    ndr = np.clip((nrm * RIM_DIR).sum(-1), 0.0, 1.0)
    lit = 0.55 + 0.55 * ndl + 0.45 * ndr
    core = base[None, None, :] * lit[..., None] + emis[None, None, :]
    edge = np.clip((rr - 0.42) / 0.08, 0.0, 1.0)[..., None]
    core = core * (1.0 - 0.35 * edge) + emis[None, None, :] * 0.35 * edge
    col = np.where(inside[..., None], core, col)

    out = (lin_to_srgb(col) * 255.0 + 0.5).astype(np.uint8)
    return Image.fromarray(out, "RGB")


# ---------------------------------------------------------------- sayfa
def build():
    W = 1700
    margin = 40
    page = Image.new("RGB", (W, 2400), BG)
    d = ImageDraw.Draw(page)
    f_title = font(34, True)
    f_h = font(24, True)
    f_small = font(15)
    f_tiny = font(12)
    f_tiny_b = font(12, True)

    d.text((margin, 26), "Hexwrath · Dalga 2 — eller, Kör Pala ve sol el büyü küresi", font=f_title, fill=(240, 238, 232))
    d.text((margin, 72), "Materyal / renk / doku cilası · SİMÜLASYON (Unity karesi değil; HandsModel.cs değerleri CPU'da ışıklandırıldı)",
           font=f_small, fill=(168, 172, 182))

    y = 116

    # ---------------- 1) ELLER
    d.text((margin, y), "1 · Eller (d32_hand) — eski sıcak tint + gürültü normal  →  yeni nötr-soğuk tint + deri normal", font=f_h, fill=(232, 226, 214))
    y += 46
    alb = load_lin(os.path.join(RES, "d32_hand_albedo.png"))
    n_old = load_normal(os.path.join(RES, "d32_hand_normal.png"))
    n_new = load_normal(os.path.join(RES, "d32_hand_normal_leather.png"))
    orm_new = np.asarray(Image.open(os.path.join(RES, "d32_hand_orm.png")).convert("RGBA"), dtype=np.float32) / 255.0
    orm_old = np.asarray(Image.open(os.path.join(HERE, "backup", "d32_hand_orm_orig.png")).convert("RGBA"), dtype=np.float32) / 255.0
    smooth_old = float(orm_old[..., 3].mean())
    smooth_new = float(orm_new[..., 3].mean())
    metal = float(orm_old[..., 0].mean())

    t_old = np.array([0.80, 0.68, 0.58], dtype=np.float32)
    t_new = np.array([0.95, 0.98, 1.03], dtype=np.float32)
    tile = 340
    page.tile_h = tile
    im_old = shade(alb * t_old, n_old, 0.45, metal, smooth_old, size=tile)
    im_new = shade(alb * t_new, n_new, 0.95, metal, smooth_new, size=tile)
    page.paste(im_old, (margin, y))
    page.paste(im_new, (margin + tile + 30, y))
    patch(page, d, margin, y, "ESKİ", "", f_small, f_tiny,
          ["_BaseColor (0,80 · 0,68 · 0,58) · Bump 0,45 · smooth 0,32",
           "albedo sRGB ~(58,56,57): sıcak kahve kütle",
           "mavi kenar ışığıyla mor leke, gürültü normali",
           "kürk gibi titriyor"])
    patch(page, d, margin + tile + 30, y, "YENİ", "", f_small, f_tiny,
          ["_BaseColor (0,95 · 0,98 · 1,03) · Bump 0,95 · smooth 0,41",
           "albedo sRGB ~(64,67,76): soğuk kömür",
           "ince deri tanesi, sakin kenar ışığı; eldiven/sargı",
           "ayrımı dokunun kendisinden geliyor"])
    d.rectangle([margin - 2, y - 2, margin + tile + 1, y + tile + 1], outline=(60, 64, 72))
    d.rectangle([margin + tile + 28, y - 2, margin + 2 * tile + 31, y + tile + 1], outline=(60, 64, 72))

    # sağ sütun: ton şeritleri + normal haritaları
    sx = margin + 2 * tile + 90
    d.text((sx, y), "Doku tonları (sRGB, ort.)", font=f_small, fill=(228, 230, 235))
    glove = alb[:512, :, :]
    wrap = alb[512:, :, :]
    rows = [
        ("eldiven dokusu", glove, np.ones(3, np.float32)),
        ("eldiven + eski tint", glove, t_old),
        ("eldiven + yeni tint", glove, t_new),
        ("sargı dokusu", wrap, np.ones(3, np.float32)),
        ("sargı + eski tint", wrap, t_old),
        ("sargı + yeni tint", wrap, t_new),
    ]
    ry = y + 28
    for label, tex, tint in rows:
        m = tex.mean(axis=(0, 1)) * tint
        srgb = [int(v) for v in (lin_to_srgb(m) * 255)]
        d.rectangle([sx, ry, sx + 56, ry + 26], fill=tuple(srgb))
        d.text((sx + 68, ry + 6), "%s — (%d, %d, %d)" % (label, srgb[0], srgb[1], srgb[2]), font=f_tiny, fill=(190, 194, 202))
        ry += 32

    ry += 12
    d.text((sx, ry), "Normal haritası (1024², ortalama eğim)", font=f_small, fill=(228, 230, 235))
    ry += 26
    for label, path in (("eski d32_hand_normal — 26,7° (yüksek frekans gürültü)", os.path.join(RES, "d32_hand_normal.png")),
                        ("yeni d32_hand_normal_leather — 7,7° (deri tanesi)", os.path.join(RES, "d32_hand_normal_leather.png"))):
        nimg = Image.open(path).convert("RGB").resize((96, 96), Image.LANCZOS)
        page.paste(nimg, (sx, ry))
        d.text((sx + 108, ry + 40), label, font=f_tiny, fill=(190, 194, 202))
        ry += 104
    d.text((sx, ry + 2), "d32_hand_orm: R metalik 0,02 · G AO ~1 · A smoothness 0,32 → 0,41", font=f_tiny, fill=(150, 156, 166))
    d.text((sx, ry + 20), "d32_hand_normal_leather: yeni dosya (guid ffd23103…), orijinaller değişmedi", font=f_tiny, fill=(150, 156, 166))

    y += 560

    # ---------------- 2) KÖR PALA
    d.text((margin, y), "2 · Kör Pala (D32) — soğuk çelik gövde okunur, ağız parlak, balçak eski bronz, kabza koyu", font=f_h, fill=(232, 226, 214))
    y += 44
    mats = [
        ("Çelik gövde", "d32_pala_steel", (0.46, 0.48, 0.53), 0.38, 0.55, (0, 0, 0), (1.85, 1.92, 2.00), 0.20, 1.00, (0.010, 0.012, 0.016)),
        ("Ağız şeridi", "d32_pala_edge", (1, 1, 1), 1.00, 1.00, (0.11, 0.10, 0.08), (0.95, 0.99, 1.08), 0.55, 1.00, (0.075, 0.081, 0.094)),
        ("Balçak (pirinç)", "d32_pala_brass", (1, 1, 1), 1.00, 1.00, (0.055, 0.040, 0.018), (0.58, 0.78, 1.30), 0.40, 0.92, (0.022, 0.018, 0.010)),
        ("Kabza derisi", "d32_pala_leather", (1, 1, 1), 1.00, 1.00, (0, 0, 0), (0.78, 0.83, 0.92), 0.00, 1.00, (0, 0, 0)),
    ]
    px_size = 150
    for i, (label, pre, t_o, m_o, s_o, e_o, t_n, m_n, s_n, e_n) in enumerate(mats):
        a = load_lin(os.path.join(RES, pre + "_albedo.png"))
        nm = load_normal(os.path.join(RES, pre + "_normal.png"))
        orm = np.asarray(Image.open(os.path.join(RES, pre + "_orm.png")).convert("RGBA"), dtype=np.float32) / 255.0
        mo = float(orm[..., 0].mean()) * m_o
        so = float(orm[..., 3].mean()) * s_o
        mn = float(orm[..., 0].mean()) * m_n
        sn = float(orm[..., 3].mean()) * s_n
        io = shade(a * np.array(t_o, np.float32), nm, 1.0, mo, so, np.array(e_o, np.float32), crop=384, size=px_size)
        inn = shade(a * np.array(t_n, np.float32), nm, 1.0, mn, sn, np.array(e_n, np.float32), crop=384, size=px_size)
        cx, cy = margin, y
        d.text((cx, cy), label, font=f_small, fill=(228, 230, 235))
        d.text((cx + 176, cy + 2), "eski", font=f_tiny, fill=(150, 156, 166))
        d.text((cx + 346, cy + 2), "yeni", font=f_tiny, fill=(150, 156, 166))
        page.paste(io, (cx, cy + 24))
        page.paste(inn, (cx + 170, cy + 24))
        d.rectangle([cx - 2, cy + 22, cx + px_size + 1, cy + 24 + px_size + 1], outline=(58, 62, 70))
        d.rectangle([cx + 168, cy + 22, cx + 170 + px_size + 1, cy + 24 + px_size + 1], outline=(58, 62, 70))
        tx = cx + 380
        d.text((tx, cy + 26), "metalik  %.2f → %.2f      smoothness  %.2f → %.2f" % (mo, mn, so, sn), font=f_tiny, fill=(190, 194, 202))
        d.text((tx, cy + 48), "emissive  (%.3f, %.3f, %.3f) → (%.3f, %.3f, %.3f)" % (e_o + e_n), font=f_tiny, fill=(190, 194, 202))
        d.text((tx, cy + 70), "tint  (%.2f, %.2f, %.2f) → (%.2f, %.2f, %.2f)" % (t_o + t_n), font=f_tiny, fill=(190, 194, 202))
        ao = [int(v) for v in (lin_to_srgb(a.mean(axis=(0, 1)) * np.array(t_o, np.float32)) * 255)]
        an = [int(v) for v in (lin_to_srgb(a.mean(axis=(0, 1)) * np.array(t_n, np.float32)) * 255)]
        d.text((tx, cy + 92), "albedo ort. sRGB  (%d, %d, %d) → (%d, %d, %d)" % (ao[0], ao[1], ao[2], an[0], an[1], an[2]), font=f_tiny, fill=(150, 156, 166))
        y += px_size + 24 + 22

    y += 10

    # ---------------- 3) KÜRE
    d.text((margin, y), "3 · Sol el büyü küresi — düz beyaz-leylak disk  →  koyu öz çekirdeği + yumuşak eklemeli hale", font=f_h, fill=(232, 226, 214))
    y += 44
    essences = [("Zaman  #e6b8ff", "#e6b8ff"), ("Ateş  #ff6429", "#ff6429"), ("Yıldırım  #78d5ff", "#78d5ff")]
    states = ((0.60, 0.05, 0.0, "k 0,60 · flare 0,05 — sakin atış"),
              (1.00, 1.00, 0.0, "k 1,00 · flare 1,00 — parlama"),
              (0.30, 0.00, 0.0, "k 0,30 · flare 0 — sönüm"))
    pw = 200
    for name, hx in essences:
        d.text((margin, y), name, font=f_tiny_b, fill=(210, 214, 222))
        y += 20
        for j, (k, fl, st, cap) in enumerate(states):
            x0 = margin + j * (2 * pw + 26)
            d.text((x0, y), cap + "  ·  eski / yeni", font=f_tiny, fill=(140, 146, 156))
            old = orb_panel(hx, k, fl, st, False, px=pw)
            new = orb_panel(hx, k, fl, st, True, px=pw)
            page.paste(old, (x0, y + 18))
            page.paste(new, (x0 + pw + 6, y + 18))
        y += pw + 18 + 26

    y += 10
    d.text((margin, y), "Not: simülasyon; ton eşleme/bloom yok. Gerçek karelerde el ROI medyanı 45–55 ve >220 parlama kontrolü bulut hattında ölçülmeli.",
           font=f_tiny, fill=(140, 146, 156))

    page = page.crop((0, 0, W, y + 40))
    out = os.path.join(HERE, "wave2_hands_preview.png")
    page.save(out, optimize=True)
    print("wrote", out, page.size)


if __name__ == "__main__":
    build()
