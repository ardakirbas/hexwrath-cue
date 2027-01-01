#!/usr/bin/env python3
"""A-06 — zemine kazınmış rün çemberi dokuları (1024² RGBA, 3 biyom varyantı).

Kanallar (Hexwrath/RuneInlay shader'ı bu anlamla okur):
  RGB : ışık sızması maskesi (çekirdek 1,0 → oluk içinde sönümlenen hale)  — gri, beyaz çizgi
  A   : oyma oluk maskesi (1 = oluk dibi koyu; dışa doğru yumuşak gölge pahı)

Neden iki kanal: eski doku yalnız "beyaz + alfa" eklemeli bir parlama katmanıydı; eklemeli ışık
parlak sıcak zeminde (katedral zemin ~0,7–0,9) okunmuyordu. Taşa kazınmış çember ise ÖNCE koyu
bir oluk açar (hedef × (1−A)), sonra oluğun içine ince ışık sızar (ekleme). Böylece açık zeminde
koyu kanal, karanlık zeminde sızan çizgi okunur; neon yok.

Ölçek: doku 15 m'lik çember kuadına 0..1 UV ile kaplanır → r = 1,0 yarıçap 7,5 m, 1024 px'te
1 px ≈ 1,46 cm. Oluk tam genişliği 2·wg·7,5 m.

Üretici: python3 docs/art/make_rune_circles_a06.py
"""
import math
import os
import numpy as np
from PIL import Image

OUT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                       "..", "..", "unity", "Assets", "Resources", "Art", "Env", "RuneCircles")
SS = 2                    # süper örnekleme (2048 → 1024 LANCZOS)
N = 1024 * SS
PX = 2.0 / N              # bir pikselin yarıçap birimi karşılığı

# ── yarıçaplar (r = 1 → 7,5 m) ────────────────────────────────────────────────────────────────
R_OUT_A = 0.978           # dış çift halka
R_OUT_B = 0.945
R_INNER = 0.828           # glif kuşağının iç sınırı
R_GLYPH = 0.893           # glif kuşağı merkezi (0,855–0,931)
WG_RING, WS_RING = 0.0092, 0.0030     # oluk yarı genişliği / ışık çekirdeği yarı genişliği
WG_GLYPH, WS_GLYPH = 0.0068, 0.0023
WG_TICK, WS_TICK = 0.0032, 0.0013
WG_INNER, WS_INNER = 0.0072, 0.0024

# ── rün glifleri: yerel (u: teğet −1..1, v: dışa dönük −1..1) kırık çizgiler ──────────────────
RUNES = [
    [[(0, -1), (0, 1)]],
    [[(0, -1), (0, 1)], [(0, 0.05), (0.62, 0.85)]],
    [[(0, -1), (0, 1)], [(0, 0.45), (0.62, -0.15)]],
    [[(0, -1), (0, 1)], [(0, 0.25), (0.6, 0.8)], [(0, -0.2), (0.6, -0.85)]],
    [[(-0.55, 0.9), (0, -0.2), (0.55, 0.9)]],
    [[(0, -1), (0, 1)], [(-0.55, 0.9), (0.55, 0.15)]],
    [[(0, -1), (0, 1)], [(0, 0.1), (0.55, 0.7), (0, 0.98)]],
    [[(-0.5, -1), (-0.5, 1), (0.5, 0.15), (-0.5, -0.45)]],
    [[(-0.5, -1), (0.5, 0.15), (-0.5, 1)], [(0.5, -1), (-0.5, 0.15), (0.5, 1)]],
    [[(-0.5, 0.35), (0, 1), (0.5, 0.35), (0, -1)]],
    [[(0, -1), (0, 1)], [(-0.5, -0.3), (0.5, 0.45)]],
    [[(-0.5, -1), (-0.5, 1)], [(0.5, -1), (0.5, 1)], [(-0.5, 0.25), (0.5, 0.25)]],
    [[(0, -1), (0.55, 1), (-0.55, 1), (0, -1)]],
    [[(-0.5, 1), (0, -1), (0.5, 1)], [(-0.25, 0.15), (0.25, 0.15)]],
    [[(0, 1), (0, -1)], [(-0.5, -0.15), (0.5, 0.25)]],
    [[(-0.55, 0.8), (0, -0.1), (0.55, 0.8)], [(0, -0.1), (0, -1)]],
    [[(0, -1), (0, 1)], [(-0.5, 0.45), (0.5, 0.9)], [(-0.5, -0.9), (0.5, -0.45)]],
    [[(-0.5, 1), (-0.5, -1), (0.5, -1)], [(0.5, 1), (0.5, -0.35), (0, 0.2)]],
    [[(-0.5, -0.8), (0, 0.2), (0.5, -0.8)], [(-0.5, 0.8), (0.5, 0.8)]],
    [[(0, -1), (0, 1)], [(-0.5, 0.8), (0.5, 0.8)], [(-0.5, -0.8), (0.5, -0.8)]],
    [[(-0.5, 1), (0.5, -1)], [(0.5, 1), (-0.5, -1)]],
    [[(0, -1), (0, 1)], [(-0.5, 0.2), (0, 0.95), (0.5, 0.2)], [(0, -0.95), (0.45, -0.45)]],
    [[(-0.5, 1), (-0.5, -1)], [(0.5, 1), (-0.5, 0), (0.5, -1)]],
    [[(0, -1), (0, 0.2)], [(-0.5, 0.9), (0, 0.2), (0.5, 0.9)], [(-0.5, -0.6), (0.5, -0.6)]],
]


class Canvas:
    def __init__(self):
        c = (np.arange(N, dtype=np.float32) + 0.5) / N * 2.0 - 1.0
        self.x = np.broadcast_to(c[None, :], (N, N)).astype(np.float32)
        self.y = np.broadcast_to(c[:, None], (N, N)).astype(np.float32)
        self.r = np.hypot(self.x, self.y)
        self.groove = np.zeros((N, N), np.float32)
        self.seam = np.zeros((N, N), np.float32)
        self.glow = np.zeros((N, N), np.float32)
        self.outer = np.zeros((N, N), np.float32)
        self.fill = np.zeros((N, N), np.float32)

    def _stroke(self, sl, d, wg, ws, fill=None):
        if fill is not None:
            c = np.clip((ws - d) / (ws * 0.5), 0.0, 1.0) * fill
            np.maximum(self.fill[sl], c, out=self.fill[sl])
            return
        g = np.clip((wg - d) / (wg * 0.5), 0.0, 1.0)
        s = np.clip((ws - d) / (ws * 0.55), 0.0, 1.0)
        gl = np.exp(-(d / (wg * 0.9)) ** 2) * 0.55
        ou = np.clip((wg * 2.0 - d) / wg, 0.0, 1.0) * 0.30
        np.maximum(self.groove[sl], g, out=self.groove[sl])
        np.maximum(self.seam[sl], s, out=self.seam[sl])
        np.maximum(self.glow[sl], gl, out=self.glow[sl])
        np.maximum(self.outer[sl], ou, out=self.outer[sl])

    def ring(self, r0, wg, ws, fill=None):
        self._stroke((slice(None), slice(None)), np.abs(self.r - r0), wg, ws, fill)

    def arc(self, r0, a0, a1, wg, ws, fill=None):
        a = np.arctan2(self.y, self.x)
        da = np.abs(np.mod(a - a0 + math.pi, 2 * math.pi) - math.pi)
        span = abs(a1 - a0)
        # yayın orta açısı ve yarı açıklığı
        mid = (a0 + a1) * 0.5
        dmid = np.abs(np.mod(a - mid + math.pi, 2 * math.pi) - math.pi)
        ang = np.maximum(dmid - span * 0.5, 0.0) * r0
        d = np.hypot(self.r - r0, ang)
        self._stroke((slice(None), slice(None)), d, wg, ws, fill)

    def seg(self, ax, ay, bx, by, wg, ws, fill=None):
        pad = 2.2 * wg + 3 * PX
        x0 = int(max(0, math.floor((min(ax, bx) - pad + 1) * 0.5 * N)))
        x1 = int(min(N, math.ceil((max(ax, bx) + pad + 1) * 0.5 * N)))
        y0 = int(max(0, math.floor((min(ay, by) - pad + 1) * 0.5 * N)))
        y1 = int(min(N, math.ceil((max(ay, by) + pad + 1) * 0.5 * N)))
        if x1 <= x0 or y1 <= y0:
            return
        sl = (slice(y0, y1), slice(x0, x1))
        x, y = self.x[sl], self.y[sl]
        dx, dy = bx - ax, by - ay
        L2 = dx * dx + dy * dy
        if L2 < 1e-12:
            d = np.hypot(x - ax, y - ay)
        else:
            t = np.clip(((x - ax) * dx + (y - ay) * dy) / L2, 0.0, 1.0)
            d = np.hypot(x - (ax + t * dx), y - (ay + t * dy))
        self._stroke(sl, d, wg, ws, fill)

    def poly(self, pts, wg, ws, fill=None):
        for i in range(len(pts) - 1):
            self.seg(pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1], wg, ws, fill)

    def diamond(self, cx, cy, half, wg, ws):
        self.poly([(cx, cy - half), (cx + half, cy), (cx, cy + half), (cx - half, cy), (cx, cy - half)], wg, ws)

    def glyph(self, idx, a0, rg, half_w, half_h, wg, ws, mirror=False):
        erx, ery = math.cos(a0), math.sin(a0)
        etx, ety = -math.sin(a0), math.cos(a0)
        strokes = RUNES[idx % len(RUNES)]
        for st in strokes:
            pts = []
            for (u, v) in st:
                if mirror:
                    u = -u
                pts.append((rg * erx + u * half_w * etx + v * half_h * erx,
                            rg * ery + u * half_w * ety + v * half_h * ery))
            self.poly(pts, wg, ws)


def build(variant):
    cv = Canvas()
    if variant == "wheel":
        n_glyph, tick_step, rune_off, mirror = 24, 6.0, 0, False
    elif variant == "binding":
        n_glyph, tick_step, rune_off, mirror = 16, 9.0, 7, True
    else:  # fracture
        n_glyph, tick_step, rune_off, mirror = 20, 7.5, 13, False

    # ── dış çift halka + kadran çentikleri ────────────────────────────────────────────────
    cv.ring(R_OUT_A, WG_RING, WS_RING)
    cv.ring(R_OUT_B, WG_RING, WS_RING)
    n_tick = int(round(360.0 / tick_step))
    for i in range(n_tick):
        a = 2 * math.pi * (i + 0.5) / n_tick
        ca, sa = math.cos(a), math.sin(a)
        cv.seg(0.951 * ca, 0.951 * sa, 0.972 * ca, 0.972 * sa, WG_TICK, WS_TICK)
    # glif kuşağını çerçeveleyen ince dolgu telleri (oluk yok, sadece sönük ışıma)
    cv.ring(0.861, 0, 0.0030, fill=0.085)
    cv.ring(0.927, 0, 0.0030, fill=0.085)

    # ── glif kuşağı ────────────────────────────────────────────────────────────────────────
    cv.ring(R_INNER, WG_RING, WS_RING)
    for i in range(n_glyph):
        a = 2 * math.pi * i / n_glyph + math.pi / n_glyph
        cv.glyph(rune_off + i, a, R_GLYPH, 0.024, 0.035, WG_GLYPH, WS_GLYPH, mirror=mirror)

    # ── iç geometri (kaide altında kalır; kaidesi olmayan odada ve kaide halkasında görünür) ─
    if variant == "wheel":
        cv.ring(0.585, WG_INNER, WS_INNER)
        cv.ring(0.360, WG_INNER, WS_INNER)
        for i in range(12):
            a = 2 * math.pi * i / 12
            ca, sa = math.cos(a), math.sin(a)
            cv.seg(0.36 * ca, 0.36 * sa, 0.828 * ca, 0.828 * sa, 0.0058, 0.0020)
            cv.diamond(0.585 * ca, 0.585 * sa, 0.034, 0.0048, 0.0018)
        for i in range(8):
            a = 2 * math.pi * i / 8
            cv.seg(0.05 * math.cos(a), 0.05 * math.sin(a), 0.20 * math.cos(a), 0.20 * math.sin(a), 0.0046, 0.0018)
        cv.ring(0.205, 0.0050, 0.0019)
        cv.ring(0.050, 0.0042, 0.0018)
    elif variant == "binding":
        for rot in (0.0, math.pi / 4):
            pts = [(0.828 * math.cos(rot + i * math.pi / 2), 0.828 * math.sin(rot + i * math.pi / 2)) for i in range(4)]
            cv.poly(pts + [pts[0]], WG_INNER, WS_INNER)
            for p in pts:
                cv.diamond(p[0] * 0.965, p[1] * 0.965, 0.030, 0.0046, 0.0017)
        cv.ring(0.300, WG_INNER, WS_INNER)
        for i in range(8):
            a = 2 * math.pi * (i + 0.5) / 8
            cv.diamond(0.300 * math.cos(a), 0.300 * math.sin(a), 0.022, 0.0042, 0.0016)
        cv.diamond(0, 0, 0.130, WG_INNER, WS_INNER)
        cv.ring(0.045, 0.0042, 0.0018)
    else:  # fracture
        pts = [(0.820 * math.cos(-math.pi / 2 + i * 4 * math.pi / 5), 0.820 * math.sin(-math.pi / 2 + i * 4 * math.pi / 5)) for i in range(5)]
        cv.poly(pts + [pts[0]], WG_INNER, WS_INNER)
        for i in range(5):
            a = 2 * math.pi * i / 5 + 0.3
            cv.arc(0.430, a, a + 2 * math.pi / 5 - 0.42, WG_INNER, WS_INNER)
        for i in range(5):
            a = 2 * math.pi * i / 5 + 1.05
            ca, sa = math.cos(a), math.sin(a)
            cv.seg(0.150 * ca, 0.150 * sa, 0.760 * ca, 0.760 * sa, 0.0042, 0.0016)
        cv.ring(0.150, 0.0048, 0.0019)

    rgb = np.maximum(cv.seam, cv.glow * (1.0 - cv.seam))
    rgb = np.maximum(rgb, cv.fill)
    a = np.maximum(cv.groove, cv.outer)
    img = np.zeros((N, N, 4), np.uint8)
    v8 = np.clip(rgb * 255.0 + 0.5, 0, 255).astype(np.uint8)
    img[..., 0] = v8
    img[..., 1] = v8
    img[..., 2] = v8
    img[..., 3] = np.clip(a * 255.0 + 0.5, 0, 255).astype(np.uint8)
    im = Image.fromarray(img, "RGBA").resize((1024, 1024), Image.LANCZOS)
    path = os.path.join(OUT_DIR, "rune_circle_%s.png" % variant)
    im.save(path, optimize=True)
    arr = np.asarray(im).astype(np.float32) / 255.0
    print("%-9s -> %s  RGB mean %.3f max %.2f | A mean %.3f max %.2f | çizgi pikseli (RGB>0,5) %.2f%% | oluk (A>0,5) %.2f%%" % (
        variant, os.path.normpath(path), arr[..., 0].mean(), arr[..., 0].max(), arr[..., 3].mean(), arr[..., 3].max(),
        100.0 * (arr[..., 0] > 0.5).mean(), 100.0 * (arr[..., 3] > 0.5).mean()))


if __name__ == "__main__":
    for v in ("wheel", "binding", "fracture"):
        build(v)
