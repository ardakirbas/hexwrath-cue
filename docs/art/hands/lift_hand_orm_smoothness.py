#!/usr/bin/env python3
"""Dalga 2 (eller): d32_hand_orm.png alfa (smoothness) kanalını hafifçe kaldırır.

Ölçüm: R (metalik) ort 6 → 0,02; G (AO) ort 253 → ~1; A (smoothness) ort 80,9 → 0,317.
URP/Lit'te etkin smoothness = ORM.a × _Smoothness (0..1). _Smoothness 1,0'da el 0,32 ile
fazla mattı, kenar ışığı neredeyse hiç okunmuyordu. Alfa gama 0,78 ile yükseltilir:
0,317^0,78 = 0,408 (ort ~104), tepe 0,68^0,78 = 0,74. R ve G'ye dokunulmaz.

Orijinal docs/art/hands/backup/d32_hand_orm_orig.png olarak yedeklenir (ilk çalıştırmada).
Kullanım: python3 docs/art/hands/lift_hand_orm_smoothness.py
"""
import os
import shutil

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
TEX = os.path.join(ROOT, "unity", "Assets", "Resources", "Hands", "Drillimpact", "d32_hand_orm.png")
BACKUP = os.path.join(os.path.dirname(__file__), "backup", "d32_hand_orm_orig.png")
GAMMA = 0.78

os.makedirs(os.path.dirname(BACKUP), exist_ok=True)
if not os.path.exists(BACKUP):
    shutil.copyfile(TEX, BACKUP)

im = Image.open(BACKUP).convert("RGBA")
a = np.asarray(im).astype(np.float32)
before = a[..., 3].mean()
lifted = 255.0 * np.power(np.clip(a[..., 3] / 255.0, 0.0, 1.0), GAMMA)
a[..., 3] = np.clip(np.rint(lifted), 0, 255)
out = Image.fromarray(a.astype(np.uint8), "RGBA")
out.save(TEX, optimize=True)
print("smoothness mean %.1f -> %.1f (0..255)" % (before, a[..., 3].mean()))
