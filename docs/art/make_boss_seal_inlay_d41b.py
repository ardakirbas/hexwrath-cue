#!/usr/bin/env python3
"""D41-B — boss mührü için iki kanallı kazınmış zemin dokusu (1024² RGBA).

Kaynak: unity/Assets/Resources/Art/Env/BossFloor/boss_seal_broken.png (1024² RGBA, RGB tamamen
beyaz, A = mühür maskesi: eşkenar altıgen çerçeve + rünler + ortada heks ızgara + merkez rün + çatlaklar;
alfa geniş yumuşak bir ışıma halesi taşır — A>0,02 pikselerin %57'si, A>0,5 %8,1'i).

Çıktı: unity/Assets/Resources/Art/Env/BossFloor/seal_inlay.png — Hexwrath/RuneInlay shader'ının
beklediği kanal anlamı (docs/art/make_rune_circles_a06.py ile aynı dil):
  RGB : ışık sızması — oluğun orta hattına oturan ince sıcak çekirdek (1,0) + çevresine sönümlenen hale
  A   : oyma oluk — kaynak alfanın dışa doğru genişletilmiş hali (1 = oluk dibi koyu) + dışa doğru pah

Neden: boss mührü eklemeli (beyaz + alfa) bir parlama katmanıydı; LateUpdate'te bpulse 0,02–0,03 ile
neredeyse görünmüyordu (wave37). Kazınmış dilde önce koyu oluk açılır, sonra oluğun içine ışık sızar;
açık zeminde koyu kanal, karanlık zeminde ince sıcak çizgi okunur — zemin rün çemberiyle aynı taşa
oyulmuş görünüm.

Ölçüler (1024 px tuval; kuad 20 m → 1 px ≈ 1,95 cm):
  GROOVE_GROW_PX 1,5  oluk kaynak çizginin dışına 1,5 px taşar (kaynak çizgi medyan 4 px → oluk ~7 px ≈ 13,7 cm,
                      rune_circle_* ile aynı oyma genişliği: 15 m tuvalde 9,4 px = 13,8 cm)
  GROOVE_HALF_PX 3,5  oluk yarı genişliği hedefi (iç kenar 1,75 px'te 1'e doyar)
  SEAM_HALF_PX   1,05 ince çekirdek yarı genişliği (oluk genişliğinin %30'u — rune_circle ile aynı oran)
  BEVEL          0,30 dış pah tepe değeri (rune_circle outer ile aynı)

Üretici: python3 docs/art/make_boss_seal_inlay_d41b.py
"""
import os
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

HERE = os.path.dirname(os.path.abspath(__file__))
ENV_DIR = os.path.join(HERE, "..", "..", "unity", "Assets", "Resources", "Art", "Env", "BossFloor")
SRC = os.path.join(ENV_DIR, "boss_seal_broken.png")
OUT = os.path.join(ENV_DIR, "seal_inlay.png")

OUT_N = 1024
SS = 2                    # süper örnekleme (2048 hesap → 1024 LANCZOS)
N = OUT_N * SS

# ── ayarlar (1024 px tuvalinde, SS ile ölçeklenir) ───────────────────────────────────────────
SOLID_LO, SOLID_HI = 0.45, 0.85    # kaynak alfa → katı çizgi geçişi (geniş ışıma halesi atılır)
GROOVE_GROW_PX = 1.5               # oluğun kaynak çizgi dışına taşması
GROOVE_HALF_PX = 3.5               # hedef oluk yarı genişliği
SEAM_HALF_PX = 1.05                # ışık çekirdeği yarı genişliği
BEVEL = 0.30                       # dış pah tepe değeri
GLOW = 0.55                        # çekirdek çevresi hale tepe değeri
GLOW_SIGMA = 0.90                  # hale sigma = 0,90 × oluk yarı genişliği


def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def build():
    src = Image.open(SRC).convert("RGBA")
    a0 = np.asarray(src, np.float32)[..., 3] / 255.0
    if a0.shape[0] != OUT_N or a0.shape[1] != OUT_N:
        raise SystemExit("beklenmeyen kaynak boyutu: %s" % (a0.shape,))
    # alfa 2048'e yumuşak büyütülür (kenar konumu iki kat duyarlı)
    al = np.asarray(Image.fromarray(a0, "F").resize((N, N), Image.BILINEAR), np.float32)

    # 1) katı çizgi maskesi — kaynak alfanın geniş ışıma halesi (A<0,45) dışarıda kalır
    solid = smoothstep(SOLID_LO, SOLID_HI, al)
    m = solid > 0.5

    # 2) işaretli mesafe (px, SS ölçeği): çizgi içi +, dışı −
    d_in = ndi.distance_transform_edt(m).astype(np.float32)
    d_out = ndi.distance_transform_edt(~m).astype(np.float32)
    s = d_in - d_out

    # 3) oluk (A): kaynak çizgiyi GROOVE_GROW_PX dışa genişlet, dışa doğru yumuşak pah bırak
    delta = GROOVE_GROW_PX * SS
    W = GROOVE_HALF_PX * SS
    u = s + delta                                 # u = 0 → yeni oluk kenarı, içeride +
    g = np.clip(u / (W * 0.5), 0.0, 1.0)          # kenardan 1,75 px içeride 1'e doyar
    outer = np.clip((u + W) / W, 0.0, 1.0) * BEVEL
    groove = np.maximum(g, outer)

    # 4) ışık sızması (RGB): oluğun orta hattı (medial eksen) üzerinde ince çekirdek + çevresine hale
    #    rmax = yerel çizgi yarı genişliği (d_in'in komşuluk maksimumu) → orta hattan uzaklık = rmax − d_in
    win = int(round(W * 2.0)) * 2 + 1
    rmax = ndi.maximum_filter(d_in, size=win)
    d_axis = np.clip(rmax - d_in, 0.0, None)
    sw = SEAM_HALF_PX * SS
    seam = np.clip((sw - d_axis) / (sw * 0.55), 0.0, 1.0)
    glow = np.exp(-(d_axis / (W * GLOW_SIGMA)) ** 2) * GLOW
    core = np.maximum(seam, glow * (1.0 - seam))
    core *= np.clip(u / (W * 0.5), 0.0, 1.0)      # ışık yalnız oluğun içinde (oluk kenarında söner)

    # 5) 1024'e indir (LANCZOS) ve RGBA kaydet: RGB = çekirdek (gri), A = oluk
    core1 = np.asarray(Image.fromarray(np.clip(core, 0.0, 1.0), "F").resize((OUT_N, OUT_N), Image.LANCZOS), np.float32)
    groove1 = np.asarray(Image.fromarray(np.clip(groove, 0.0, 1.0), "F").resize((OUT_N, OUT_N), Image.LANCZOS), np.float32)
    v8 = np.clip(core1 * 255.0 + 0.5, 0, 255).astype(np.uint8)
    a8 = np.clip(groove1 * 255.0 + 0.5, 0, 255).astype(np.uint8)
    img = np.zeros((OUT_N, OUT_N, 4), np.uint8)
    img[..., 0] = v8
    img[..., 1] = v8
    img[..., 2] = v8
    img[..., 3] = a8
    im = Image.fromarray(img, "RGBA")
    im.save(OUT, optimize=True)

    arr = np.asarray(im).astype(np.float32) / 255.0
    print("kaynak  : %s  A ort %.3f · A>0,5 %.2f%% · A>0,9 %.2f%%" % (
        os.path.normpath(SRC), float(a0.mean()), 100.0 * float((a0 > 0.5).mean()), 100.0 * float((a0 > 0.9).mean())))
    print("seal_inlay -> %s  %dx%d RGBA" % (os.path.normpath(OUT), im.size[0], im.size[1]))
    print("  RGB (ışık sızması): ort %.4f · max %.2f · >0,5 %.2f%% · >0,9 %.2f%%" % (
        float(arr[..., 0].mean()), float(arr[..., 0].max()),
        100.0 * float((arr[..., 0] > 0.5).mean()), 100.0 * float((arr[..., 0] > 0.9).mean())))
    print("  A   (oluk)        : ort %.4f · max %.2f · >0,5 %.2f%% · 0,05<A<=0,5 (pah) %.2f%%" % (
        float(arr[..., 3].mean()), float(arr[..., 3].max()), 100.0 * float((arr[..., 3] > 0.5).mean()),
        100.0 * float(((arr[..., 3] > 0.05) & (arr[..., 3] <= 0.5)).mean())))
    # çekirdek oluğun içinde mi? (oluk dışında ışık kalmamalı)
    out_leak = float(arr[..., 0][arr[..., 3] < 0.02].max()) if (arr[..., 3] < 0.02).any() else 0.0
    print("  oluk dışı ışık sızması (max RGB, A<0,02): %.3f" % out_leak)


if __name__ == "__main__":
    build()
