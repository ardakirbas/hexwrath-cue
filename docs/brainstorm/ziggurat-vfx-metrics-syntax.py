#!/usr/bin/env python3
"""Syntax — Ziggurat 2 karelerinin ışık / atmosfer / VFX / post ölçümü (S01–S22).

Ölçümler 1280×720 JPEG'ler üzerinde, tam karede (HUD ve eller dahil) yapılır.
sRGB baytları kullanılır; Y' = 0.2126R + 0.7152G + 0.0722B (gamma-kodlu luma).
Çıktı: kare başına satır içeren Markdown tablo + toplu özet. Tahmin içermez;
"tahmin" notları raporda ayrıca belirtilir.

Kullanım: python3 docs/brainstorm/ziggurat-vfx-metrics-syntax.py [--json]
"""
from __future__ import annotations

import colorsys
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage as ndi

ROOT = Path(__file__).resolve().parents[2]
REF = ROOT / "docs" / "art" / "references" / "ziggurat2"
W, H = 1280, 720


def luma(rgb: np.ndarray) -> np.ndarray:
    return rgb[..., 0] * 0.2126 + rgb[..., 1] * 0.7152 + rgb[..., 2] * 0.0722


def hue_family(h_deg: np.ndarray, s: np.ndarray, v: np.ndarray, mask: np.ndarray) -> dict:
    """Doygun pikselleri kaba hue ailelerine ayırır (ağırlık = piksel sayısı)."""
    sel = mask & (s >= 0.40) & (v >= 0.25)
    h = h_deg[sel]
    fam = {
        "kirmizi": ((h >= 330) | (h < 12)),
        "turuncu": ((h >= 12) & (h < 38)),
        "sari": ((h >= 38) & (h < 68)),
        "yesil": ((h >= 68) & (h < 165)),
        "camgobegi": ((h >= 165) & (h < 200)),
        "mavi": ((h >= 200) & (h < 262)),
        "mor": ((h >= 262) & (h < 305)),
        "magenta": ((h >= 305) & (h < 330)),
    }
    n = max(1, sel.sum())
    return {k: float(vv.sum() / n * 100) for k, vv in fam.items()}


def measure(path: Path) -> dict:
    im = Image.open(path).convert("RGB")
    if im.size != (W, H):
        im = im.resize((W, H), Image.Resampling.LANCZOS)
    rgb = np.asarray(im, dtype=np.float32)
    y = luma(rgb)
    hsv = np.asarray(im.convert("HSV"), dtype=np.float32)
    hh, ss, vv = hsv[..., 0] / 255.0 * 360.0, hsv[..., 1] / 255.0, hsv[..., 2] / 255.0
    tot = y.size

    # 1) Parlaklık dağılımı
    med = float(np.median(y))
    p90 = float(np.percentile(y, 90))
    p99 = float(np.percentile(y, 99))
    dark = float((y < 12).mean() * 100)
    bright = float((y > 220).mean() * 100)
    verybright = float((y > 240).mean() * 100)

    # 2) "Işıma" adayı pikseller: parlak ve/veya doygun-parlak (kaynak + hale + VFX çekirdeği)
    glow = (y >= 165) & (vv >= 0.55)
    glow_pct = float(glow.mean() * 100)
    # Hale bandı: kaynağa bitişik orta-parlak (80–165) piksellerin %'si
    halo_band = (y >= 80) & (y < 165)
    halo_pct = float(halo_band.mean() * 100)

    # 3) Görünür ışık kaynağı blobları: 9 px Gaussian sonrası Y>=150 eşiği, en az 120 px
    ys = ndi.gaussian_filter(y, 3.0)
    lab, n = ndi.label(ys >= 150)
    if n:
        sizes = ndi.sum(np.ones_like(ys), lab, index=np.arange(1, n + 1))
        keep = [i + 1 for i, s in enumerate(sizes) if s >= 120]
    else:
        keep = []
    blobs = []
    for k in keep:
        m = lab == k
        yy, xx = np.nonzero(m)
        cy, cx = yy.mean(), xx.mean()
        peak = float(y[m].max())
        # hale yayılımı: aynı merkezli, peak'in %20'sine kadar büyüyen alanın yarıçapı (kare cinsinden)
        r_area = float(np.sqrt(m.sum() / np.pi))
        halo = (y >= peak * 0.20) & (y < peak * 0.60)
        hl, _ = ndi.label(halo)
        hl_id = hl[int(round(cy)), int(round(cx))]
        if hl_id:
            halo_area = float((hl == hl_id).sum())
        else:
            # merkez piksel karanlıksa en yakın hale bileşenini al
            ring = ndi.binary_dilation(m, iterations=4) & halo
            halo_area = float(ring.sum())
        halo_ratio = halo_area / max(1.0, float(m.sum()))
        hr, hs, hv = colorsys.rgb_to_hsv(*(rgb[m].mean(axis=0) / 255.0))
        blobs.append({
            "cx": round(cx / W, 2), "cy": round(cy / H, 2),
            "area_pct": round(float(m.sum()) / tot * 100, 2),
            "peak": round(peak, 0),
            "halo_ratio": round(halo_ratio, 2),
            "hue": round(hr * 360), "sat": round(hs, 2),
        })
    blobs.sort(key=lambda b: -b["area_pct"])
    blobs = blobs[:6]

    # 4) Renk ailesi payları (doygun pikseller) ve sıcak/soğuk oranı
    fam = hue_family(hh, ss, vv, np.ones_like(y, dtype=bool))
    warm = fam["kirmizi"] + fam["turuncu"] + fam["sari"]
    cool = fam["camgobegi"] + fam["mavi"]
    green = fam["yesil"]
    purple = fam["mor"] + fam["magenta"]

    # 5) Yüzeyin renkli ışık taşıması: orta tonlu (Y' 25–120) piksellerde ortalama S ve baskın hue
    mid = (y >= 25) & (y < 120)
    mid_s = float(ss[mid].mean()) if mid.any() else 0.0
    mid_fam = hue_family(hh, ss, vv, mid)
    top_fam = max(mid_fam.items(), key=lambda kv: kv[1])

    # 6) Yön: üst/alt ve sol/sağ yarı parlaklığı (Y' ortalaması)
    top = float(y[: H // 2].mean())
    bot = float(y[H // 2:].mean())
    lef = float(y[:, : W // 2].mean())
    rig = float(y[:, W // 2:].mean())
    # merkez / köşe (vinyet + odak)
    cen = float(y[H // 4: 3 * H // 4, W // 4: 3 * W // 4].mean())
    cor = float(np.mean([y[: H // 6, : W // 6].mean(), y[: H // 6, -W // 6:].mean(),
                         y[-H // 6:, : W // 6].mean(), y[-H // 6:, -W // 6:].mean()]))

    # 7) Doku/detay enerjisi: yüksek frekans std (Y - 3px blur) orta ton bölgede
    hf = y - ndi.gaussian_filter(y, 3.0)
    detail = float(hf[(y > 20) & (y < 180)].std()) if ((y > 20) & (y < 180)).any() else 0.0

    # 8) Kenar yoğunluğu (kontur zenginliği): Sobel büyüklük ortalaması
    gx = ndi.sobel(y, axis=1)
    gy = ndi.sobel(y, axis=0)
    edge = float(np.hypot(gx, gy).mean() / 8.0)

    return {
        "id": path.stem.replace("steam_", "S").replace("review_", "S"),
        "med": round(med, 1), "p90": round(p90, 1), "p99": round(p99, 1),
        "dark": round(dark, 1), "bright": round(bright, 2), "vbright": round(verybright, 2),
        "glow": round(glow_pct, 2), "halo": round(halo_pct, 1),
        "nblob": len(keep), "blobs": blobs,
        "warm": round(warm, 1), "cool": round(cool, 1), "green": round(green, 1), "purple": round(purple, 1),
        "fam": {k: round(v, 1) for k, v in fam.items()},
        "mid_s": round(mid_s, 2), "mid_top": top_fam[0], "mid_top_pct": round(top_fam[1], 1),
        "top": round(top, 1), "bot": round(bot, 1), "left": round(lef, 1), "right": round(rig, 1),
        "center": round(cen, 1), "corner": round(cor, 1),
        "detail": round(detail, 1), "edge": round(edge, 1),
    }


def main() -> None:
    files = sorted(REF.glob("steam_*.jpg")) + sorted(REF.glob("review_*.jpg"))
    rows = [measure(f) for f in files]
    if "--json" in sys.argv:
        print(json.dumps(rows, ensure_ascii=False, indent=1, default=float))
        return
    print("| Kare | Med | p90 | p99 | Koyu% | >220% | Işıma% | Hale% | Blob | Sıcak% | Soğuk% | Yeşil% | Mor% | Orta S | Yüzey ışığı | Üst/Alt | Merkez/Köşe | Detay |")
    print("|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---:|---:|---:|")
    for r in rows:
        print("| {id} | {med} | {p90} | {p99} | {dark} | {bright} | {glow} | {halo} | {nblob} | {warm} | {cool} | {green} | {purple} | {mid_s} | {mid_top} {mid_top_pct}% | {top}/{bot} | {center}/{corner} | {detail} |".format(**r))
    def med_of(k):
        return float(np.median([r[k] for r in rows]))
    print()
    print("Özet (medyan):", {k: round(med_of(k), 2) for k in ["med", "p90", "p99", "dark", "bright", "glow", "halo", "warm", "cool", "green", "purple", "mid_s", "detail", "edge"]})
    print("\nBlob ayrıntısı (ilk 3, kare başına):")
    for r in rows:
        bs = "; ".join("(%s,%s) alan %s%% tepe %d hale×%s hue %d" % (b["cx"], b["cy"], b["area_pct"], b["peak"], b["halo_ratio"], b["hue"]) for b in r["blobs"][:3])
        print(r["id"], bs)


if __name__ == "__main__":
    main()
