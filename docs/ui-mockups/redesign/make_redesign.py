"""Hexwrath arayüz yeniden tasarım mockup'ları (referans dersleriyle).
Çıktı: combat_hud_1280x800.png, hub_1280x800.png (+ 844x390 varyantları)
Palet: docs/ui-mockups/palette.json. Fontlar: Metamorphous (başlık) + Alegreya (gövde).
Çalıştırma: python3 make_redesign.py
"""
import os, json, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
UI = os.path.join(ROOT, 'docs', 'ui-mockups')
FONT_D = os.path.join(UI, 'fonts', 'runic', 'Metamorphous-Regular.ttf')
FONT_R = os.path.join(UI, 'fonts', 'runic', 'Alegreya-500.ttf')
FONT_B = os.path.join(UI, 'fonts', 'runic', 'Alegreya-700.ttf')
PAL = json.load(open(os.path.join(UI, 'palette.json'), encoding='utf-8'))

def hexc(h, a=255):
    h = h.lstrip('#')
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)

BG = hexc(PAL['base']['bg']); BG_DEEP = hexc(PAL['base']['bgDeep'])
PANEL = hexc(PAL['base']['panel']); PANEL2 = hexc(PAL['base']['panel2'])
INK = hexc(PAL['base']['ink']); MUTED = hexc(PAL['base']['muted'])
BRONZE = hexc(PAL['metal']['bronze']); BRONZE_L = hexc(PAL['metal']['bronzeLight'])
GOLD = hexc(PAL['metal']['gold']); EMBER = hexc(PAL['metal']['ember'])
HP_LOW = hexc(PAL['states']['hpLow']); HP_HIGH = hexc(PAL['states']['hpHigh'])
BOSS_LOW = hexc(PAL['states']['bossLow']); BOSS_HIGH = hexc(PAL['states']['bossHigh'])
LOCKED = hexc(PAL['states']['locked'])
ESS = {k: hexc(v) for k, v in PAL['essences'].items()}

def with_a(c, a):
    return (c[0], c[1], c[2], int(a))

def font(path, size):
    return ImageFont.truetype(path, size)

def tracked(d, xy, text, fnt, fill, tracking=0.0, anchor='l'):
    """Harf aralıklı yazı. tracking: piksel. anchor: 'l' | 'm' | 'r' | 'c' (merkez)."""
    widths = [d.textlength(ch, font=fnt) for ch in text]
    total = sum(widths) + tracking * max(0, len(text) - 1)
    x, y = xy
    if anchor in ('m', 'c'): x -= total / 2
    elif anchor == 'r': x -= total
    for ch, w in zip(text, widths):
        d.text((x, y), ch, font=fnt, fill=fill)
        x += w + tracking
    return total

def text_w(d, text, fnt, tracking=0.0):
    return sum(d.textlength(ch, font=fnt) for ch in text) + tracking * max(0, len(text) - 1)

# ---------------------------------------------------------------- şekiller
def chamfer_poly(x0, y0, x1, y1, cut=10, corners=(1, 1, 1, 1)):
    """Kesik köşeli (chamfer) dikdörtgen. corners: sol-üst, sağ-üst, sağ-alt, sol-alt."""
    tl, tr, br, bl = corners
    c = cut
    pts = []
    pts += [(x0 + (c if tl else 0), y0)]
    pts += [(x1 - (c if tr else 0), y0)]
    if tr: pts += [(x1, y0 + c)]
    pts += [(x1, y1 - (c if br else 0))]
    if br: pts += [(x1 - c, y1)]
    pts += [(x0 + (c if bl else 0), y1)]
    if bl: pts += [(x0, y1 - c)]
    pts += [(x0, y0 + (c if tl else 0))]
    return pts

def grad_panel(w, h, top, bottom, alpha_top, alpha_bot, horizontal=False):
    """Dikey ya da yatay alfa gradyanlı panel katmanı (RGBA)."""
    n = w if horizontal else h
    ramp = np.linspace(0, 1, n, dtype=np.float32)
    a = alpha_top + (alpha_bot - alpha_top) * ramp
    arr = np.zeros((h, w, 4), np.float32)
    for c in range(3):
        arr[..., c] = top[c] + (bottom[c] - top[c]) * ramp[:, None] if not horizontal else top[c] + (bottom[c] - top[c]) * ramp[None, :]
    arr[..., 3] = a[:, None] if not horizontal else a[None, :]
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), 'RGBA')

def paste_poly_mask(canvas, layer, pts):
    mask = Image.new('L', canvas.size, 0)
    ImageDraw.Draw(mask).polygon(pts, fill=255)
    canvas.paste(layer, (0, 0), Image.composite(layer.split()[3], Image.new('L', canvas.size, 0), mask))

def hairline(d, pts, col, w=1):
    d.line(pts, fill=col, width=w)

def diamond(d, cx, cy, r, fill=None, outline=None, w=1):
    p = [(cx, cy - r), (cx + r, cy), (cx, cy + r), (cx - r, cy)]
    if fill: d.polygon(p, fill=fill)
    if outline: d.line(p + [p[0]], fill=outline, width=w)

def corner_ornament(d, x, y, size, col, sx=1, sy=1, w=2):
    """Köşe süsü: L biçimli çift çizgi + küçük elmas."""
    d.line([(x, y), (x + sx * size, y)], fill=col, width=w)
    d.line([(x, y), (x, y + sy * size)], fill=col, width=w)
    d.line([(x + sx * 5, y + sy * 5), (x + sx * (size * 0.55), y + sy * 5)], fill=with_a(col, 120), width=1)
    d.line([(x + sx * 5, y + sy * 5), (x + sx * 5, y + sy * (size * 0.55))], fill=with_a(col, 120), width=1)
    diamond(d, x + sx * (size * 0.72), y + sy * (size * 0.72), 3, fill=col)

def notch_ticks(d, x, y, n, col, step=7, h=6, w=1, vertical=False):
    for i in range(n):
        if vertical: d.line([(x, y + i * step), (x + h, y + i * step)], fill=col, width=w)
        else: d.line([(x + i * step, y), (x + i * step, y + h)], fill=col, width=w)

# ---------------------------------------------------------------- arka planlar
def tex(name):
    return Image.open(os.path.join(ROOT, 'unity', 'Assets', 'Resources', 'Art', 'Env', name)).convert('RGB')

def arena_backdrop(W, H, warm=(255, 120, 50)):
    """Sentetik arena zemini: bazalt duvar + kor halkası + sis + vinyet."""
    rng = np.random.default_rng(7)
    wall = tex('basalt_wall_seamless.png').resize((W, H), Image.LANCZOS)
    arr = np.asarray(wall).astype(np.float32) / 255.0
    arr *= np.array([0.26, 0.21, 0.22], np.float32)          # koyu, sıcak-kahve taş
    ys, xs = np.mgrid[0:H, 0:W].astype(np.float32)
    cx, cy = W * 0.5, H * 0.46
    # ocak sıcak ışıkları (sol/sağ sütun dibi)
    for lx, ly, r, k in [(W * 0.20, H * 0.42, W * 0.26, 0.85), (W * 0.80, H * 0.42, W * 0.26, 0.85), (W * 0.5, H * 0.40, W * 0.30, 0.35)]:
        g = np.exp(-(((xs - lx) ** 2 + (ys - ly) ** 2) / (r * r)))
        arr += g[..., None] * np.array([k, k * 0.45, k * 0.18], np.float32) * 0.30
    # zemin: alt yarı daha koyu düzlem + kor halka
    floor_mask = np.clip((ys - H * 0.62) / (H * 0.10), 0, 1)
    floor = np.zeros((H, W, 3), np.float32) + np.array([0.055, 0.042, 0.05], np.float32)
    arr = arr * (1 - floor_mask[..., None]) + floor * floor_mask[..., None]
    # elips kor halka (zemine yayılmış rün halkası izlenimi)
    ex = (xs - cx) / (W * 0.36); ey = (ys - H * 0.80) / (H * 0.15)
    rr = np.sqrt(ex * ex + ey * ey)
    ring = np.exp(-((rr - 1.0) ** 2) / 0.0009) + 0.35 * np.exp(-((rr - 0.72) ** 2) / 0.0012)
    arr += ring[..., None] * np.array([0.95, 0.45, 0.16], np.float32) * 0.55
    arr += np.exp(-(rr ** 2) / 1.6)[..., None] * np.array([0.20, 0.10, 0.05], np.float32)
    # sis (üstte hafif)
    arr += np.exp(-((ys - H * 0.30) ** 2) / (H * 0.22) ** 2)[..., None] * np.array([0.05, 0.035, 0.05], np.float32)
    # vinyet
    vx = (xs - W / 2) / (W * 0.62); vy = (ys - H / 2) / (H * 0.62)
    vig = np.clip(1 - 0.85 * (vx * vx + vy * vy), 0.18, 1)
    arr *= vig[..., None]
    return Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8), 'RGB').convert('RGBA')

def hub_backdrop(W, H):
    """Hub arka planı: koyu panel + hafif taş doku + merkez sıcak sis."""
    wall = tex('basalt_wall_seamless.png').resize((W, H), Image.LANCZOS)
    arr = np.asarray(wall).astype(np.float32) / 255.0 * np.array([0.20, 0.16, 0.20], np.float32)
    ys, xs = np.mgrid[0:H, 0:W].astype(np.float32)
    g = np.exp(-(((xs - W * 0.26) ** 2) / (W * 0.20) ** 2 + ((ys - H * 0.5) ** 2) / (H * 0.45) ** 2))
    arr += g[..., None] * np.array([0.24, 0.15, 0.10], np.float32) * 0.55
    base = np.asarray(Image.new('RGB', (W, H), BG[:3])).astype(np.float32) / 255.0
    arr = base * 0.55 + arr * 0.45
    vx = (xs - W / 2) / (W * 0.62); vy = (ys - H / 2) / (H * 0.62)
    arr *= np.clip(1 - 0.55 * (vx * vx + vy * vy), 0.35, 1)[..., None]
    return Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8), 'RGB').convert('RGBA')

def grain(canvas, amount=6, seed=3):
    rng = np.random.default_rng(seed)
    a = np.asarray(canvas.convert('RGB')).astype(np.float32)
    n = rng.normal(0, amount, a.shape[:2]).astype(np.float32)
    a = np.clip(a + n[..., None], 0, 255).astype(np.uint8)
    out = Image.fromarray(a, 'RGB').convert('RGBA')
    return out

def icon(name, size):
    p = os.path.join(UI, 'icons', name)
    im = Image.open(p).convert('RGBA')
    return im.resize((size, size), Image.LANCZOS)

def tint(im, col):
    r, g, b, a = im.split()
    solid = Image.new('RGBA', im.size, (col[0], col[1], col[2], 255))
    solid.putalpha(a.point(lambda v: int(v * (col[3] / 255.0))))
    return solid

def emblem(canvas, cx, cy, R, icon_name, ring_col, glow_col=None, icon_col=None, charge=None, label=None, sub=None, lf=None):
    """Dairesel yüzük + ikon (hap buton değil; oyulmuş mühür). charge 0..1 yay."""
    d = ImageDraw.Draw(canvas)
    if glow_col:
        gl = Image.new('RGBA', canvas.size, (0, 0, 0, 0)); gd = ImageDraw.Draw(gl)
        gd.ellipse([cx - R * 1.25, cy - R * 1.25, cx + R * 1.25, cy + R * 1.25], fill=with_a(glow_col, 55))
        gl = gl.filter(ImageFilter.GaussianBlur(R * 0.45))
        canvas.alpha_composite(gl)
    d = ImageDraw.Draw(canvas)
    # iç disk (koyu, hafif gradyan hissi için iki daire)
    d.ellipse([cx - R, cy - R, cx + R, cy + R], fill=with_a(BG_DEEP, 215))
    d.ellipse([cx - R * 0.86, cy - R * 0.86, cx + R * 0.86, cy + R * 0.86], outline=with_a(ring_col, 90), width=1)
    # dış yüzük: iki çizgi + rün tırnakları
    d.ellipse([cx - R, cy - R, cx + R, cy + R], outline=with_a(ring_col, 235), width=2)
    for k in range(24):
        ang = k / 24 * 2 * math.pi
        r0 = R + 3; r1 = R + (7 if k % 6 else 11)
        d.line([(cx + math.cos(ang) * r0, cy + math.sin(ang) * r0), (cx + math.cos(ang) * r1, cy + math.sin(ang) * r1)], fill=with_a(ring_col, 150 if k % 6 else 230), width=1)
    if charge is not None and charge > 0:
        d.arc([cx - R - 10, cy - R - 10, cx + R + 10, cy + R + 10], start=90, end=90 + 360 * charge, fill=GOLD, width=3)
    if icon_name:
        ic = icon(icon_name, int(R * 1.15))
        ic = tint(ic, icon_col or INK)
        canvas.alpha_composite(ic, (int(cx - ic.width / 2), int(cy - ic.height / 2)))
    d = ImageDraw.Draw(canvas)
    if label:
        tracked(d, (cx, cy + R + 14), label, lf or font(FONT_D, 17), INK, tracking=1.5, anchor='m')
    if sub:
        tracked(d, (cx, cy + R + 36), sub, font(FONT_R, 14), MUTED, tracking=1.2, anchor='m')

# ---------------------------------------------------------------- SAVAŞ HUD
def combat(W=1280, H=800, s=1.0, out='combat_hud.png'):
    canvas = arena_backdrop(W, H)
    d = ImageDraw.Draw(canvas)
    k = W / 1280.0                                        # ölçek
    F = lambda p, sz: font(p, max(8, int(sz * k)))
    # --- üst-sol: CAN (kesik köşeli şerit, hap değil)
    x0, y0 = int(34 * k), int(26 * k); bw = int(300 * k); bh = int(34 * k); cut = int(10 * k)
    tracked(d, (x0 + 2, y0 - int(2 * k)), 'CAN', F(FONT_B, 15), MUTED, tracking=3)
    d.text((x0 + int(52 * k), y0 - int(9 * k)), '100', font=F(FONT_B, 26), fill=INK)
    d.text((x0 + int(96 * k), y0 - int(4 * k)), '/ 100', font=F(FONT_R, 17), fill=MUTED)
    # şerit gövdesi
    poly = chamfer_poly(x0, y0 + int(24 * k), x0 + bw, y0 + int(24 * k) + bh, cut, (0, 1, 1, 0))
    d.polygon(poly, fill=with_a(BG_DEEP, 220))
    # dolgu (kırmızı gradyan, hafif eğik uç)
    fw = int((bw - 6 * k) * 1.0); fx0 = x0 + int(3 * k); fy0 = y0 + int(27 * k); fh = bh - int(6 * k)
    fillp = chamfer_poly(fx0, fy0, fx0 + fw, fy0 + fh, int(7 * k), (0, 1, 1, 0))
    bar = grad_panel(int(fw), int(fh), HP_HIGH[:3], HP_LOW[:3], 255, 255, horizontal=True)
    mask = Image.new('L', canvas.size, 0); ImageDraw.Draw(mask).polygon(fillp, fill=255)
    # eğik kesit: yalnız polygon bölgesine yerleştir
    layer = Image.new('RGBA', canvas.size, (0, 0, 0, 0)); layer.paste(bar, (fx0, fy0))
    canvas.paste(layer, (0, 0), Image.composite(mask, Image.new('L', canvas.size, 0), layer.split()[3]))
    d = ImageDraw.Draw(canvas)
    # bölme çentikleri (4 dilim) ve üstte ince parlak çizgi
    for i in range(1, 4):
        xx = fx0 + int(fw * i / 4)
        d.line([(xx, fy0 + 2), (xx - int(3 * k), fy0 + fh - 2)], fill=with_a(BG_DEEP, 200), width=max(1, int(2 * k)))
    d.line([(fx0 + 2, fy0 + 2), (fx0 + fw - int(10 * k), fy0 + 2)], fill=with_a(INK, 90), width=1)
    d.line(poly + [poly[0]], fill=with_a(BRONZE, 235), width=max(1, int(2 * k)))
    corner_ornament(d, x0 - int(10 * k), y0 + int(16 * k), int(16 * k), BRONZE_L, 1, 1, max(1, int(2 * k)))
    # KOR / ESER: ikon + sayı (hap yok)
    iy = y0 + int(72 * k)
    ic = icon('essence_fire.png', int(22 * k)); canvas.alpha_composite(tint(ic, EMBER), (x0, iy - int(4 * k)))
    d = ImageDraw.Draw(canvas)
    tracked(d, (x0 + int(28 * k), iy), 'KOR', F(FONT_B, 14), MUTED, tracking=2.5)
    d.text((x0 + int(28 * k) + int(40 * k), iy - int(6 * k)), '0', font=F(FONT_B, 22), fill=INK)
    ix2 = x0 + int(118 * k)
    diamond(d, ix2 + int(8 * k), iy + int(8 * k), int(6 * k), fill=with_a(GOLD, 210))
    tracked(d, (ix2 + int(22 * k), iy), 'ESER', F(FONT_B, 14), MUTED, tracking=2.5)
    d.text((ix2 + int(22 * k) + int(50 * k), iy - int(6 * k)), '0', font=F(FONT_B, 22), fill=INK)

    # --- üst-orta: oda adı (Metamorphous) + ince süs çizgisi
    tcx = W // 2
    title = 'KÜLLÜ KATEDRAL'
    fs = 30
    while True:
        ft = F(FONT_D, fs)
        tw = text_w(d, title, ft, 2.5 * k)
        if tw <= 330 * k or fs <= 18: break
        fs -= 1
    tracked(d, (tcx, int(12 * k)), title, ft, INK, tracking=2.5 * k, anchor='m')
    sub = 'KAT 1  ·  ODA 1/7  ·  GİRİŞ'
    tracked(d, (tcx, int(50 * k)), sub, F(FONT_R, 15), MUTED, tracking=3 * k, anchor='m')
    ly = int(74 * k)
    d.line([(tcx - tw / 2 - int(40 * k), ly), (tcx - int(14 * k), ly)], fill=with_a(BRONZE, 200), width=1)
    d.line([(tcx + int(14 * k), ly), (tcx + tw / 2 + int(40 * k), ly)], fill=with_a(BRONZE, 200), width=1)
    diamond(d, tcx, ly, int(5 * k), fill=GOLD)
    notch_ticks(d, tcx - int(10 * k), ly + int(4 * k), 3, with_a(BRONZE, 180), int(7 * k), int(5 * k), 1)

    # --- üst-sağ: tuşlar (hap yerine düz yazı + tuş çentiği)
    keys = [('ESC', 'DURAKLAT'), ('C', 'BÜYÜ ÇEMBERİ'), ('♪', 'SES AÇIK')]
    rx = W - int(30 * k)
    ky = int(22 * k)
    for key, lab in reversed(keys):
        lf_ = F(FONT_B, 13)
        lw = text_w(d, lab, lf_, 1.6 * k)
        tracked(d, (rx, ky + int(3 * k)), lab, lf_, MUTED, tracking=1.6 * k, anchor='r')
        kw = max(int(30 * k), int(text_w(d, key, F(FONT_B, 12), 1) + 14 * k)); kh = int(21 * k)
        kx = rx - lw - int(8 * k) - kw
        poly = chamfer_poly(kx, ky, kx + kw, ky + kh, int(4 * k))
        d.polygon(poly, fill=with_a(PANEL, 230))
        d.line(poly + [poly[0]], fill=with_a(BRONZE, 200), width=1)
        tracked(d, (kx + kw / 2, ky + int(3 * k)), key, F(FONT_B, 12), BRONZE_L, tracking=1, anchor='m')
        rx = kx - int(14 * k)
    # ince alt çizgi (tuşların altı)
    d.line([(W - int(30 * k) - int(420 * k), int(50 * k)), (W - int(30 * k), int(50 * k))], fill=with_a(BRONZE, 110), width=1)

    # --- mini harita: kesik köşeli koyu panel, köşe süsü, başlık yok
    mx, my, mw, mh = int(34 * k), int(128 * k), int(190 * k), int(132 * k)
    layer = grad_panel(mw, mh, PANEL[:3], BG_DEEP[:3], 235, 225)
    canvas.paste(layer, (mx, my), Image.new('L', (mw, mh), 0).point(lambda v: 0) if False else None) if False else None
    mask = Image.new('L', (mw, mh), 0); ImageDraw.Draw(mask).polygon(chamfer_poly(0, 0, mw, mh, int(12 * k), (1, 0, 1, 0)), fill=255)
    canvas.paste(layer, (mx, my), mask)
    d = ImageDraw.Draw(canvas)
    d.line(chamfer_poly(mx, my, mx + mw, my + mh, int(12 * k), (1, 0, 1, 0)) + [(mx + int(12 * k), my)], fill=with_a(BRONZE, 190), width=1)
    corner_ornament(d, mx + mw - int(14 * k), my + int(10 * k), int(14 * k), BRONZE_L, -1, 1, max(1, int(2 * k)))
    # düğümler: mevcut oda (altın elmas), savaş (x), giriş
    nodes = [(0.18, 0.72, 'cur'), (0.34, 0.50, 'x'), (0.50, 0.72, 'x'), (0.66, 0.50, 'x'), (0.84, 0.50, 'boss')]
    pts = [(mx + mw * u, my + mh * v) for u, v, _ in nodes]
    for a, b in [(0, 1), (1, 2), (2, 3), (1, 3), (3, 4)]:
        d.line([pts[a], pts[b]], fill=with_a(BRONZE, 120), width=1)
    for (px, py), (_, _, kind) in zip(pts, nodes):
        if kind == 'cur':
            diamond(d, px, py, int(8 * k), fill=GOLD); diamond(d, px, py, int(12 * k), outline=with_a(GOLD, 150))
        elif kind == 'boss':
            d.ellipse([px - int(8 * k), py - int(8 * k), px + int(8 * k), py + int(8 * k)], outline=with_a(HP_HIGH, 220), width=2)
            diamond(d, px, py, int(3 * k), fill=with_a(HP_HIGH, 230))
        else:
            r = int(8 * k)
            d.polygon(chamfer_poly(px - r, py - r, px + r, py + r, int(3 * k)), fill=with_a(LOCKED, 140))
            d.line([(px - r + int(3 * k), py - r + int(3 * k)), (px + r - int(3 * k), py + r - int(3 * k))], fill=with_a(MUTED, 160), width=1)
            d.line([(px + r - int(3 * k), py - r + int(3 * k)), (px - r + int(3 * k), py + r - int(3 * k))], fill=with_a(MUTED, 160), width=1)

    # --- alt-sol: sol el büyüsü (mühür) — yüzük + buz ikonu, şarj yayı 1/3
    R1 = int(52 * k)
    emblem(canvas, int(92 * k), H - int(122 * k), R1, 'essence_frost.png', ESS['frost'], glow_col=ESS['frost'], icon_col=ESS['frost'], charge=1 / 3,
           label='BUZ', sub='SOL EL  ·  YÜK 1/3', lf=F(FONT_D, 20))
    # --- alt-sağ: sağ el silah + blok (asimetrik: silah büyük, blok küçük ve yukarıda)
    emblem(canvas, W - int(92 * k), H - int(122 * k), int(56 * k), 'weapons/weapon_korPala.png', BRONZE_L, glow_col=EMBER, icon_col=BRONZE_L,
           label='KÖR PALA', sub='SAĞ EL  ·  AĞIR GÜLLE', lf=F(FONT_D, 19))
    emblem(canvas, W - int(210 * k), H - int(176 * k), int(34 * k), None, with_a(BRONZE_L, 200), glow_col=None, icon_col=None,
           label='BLOK', sub='ATILMA', lf=F(FONT_D, 15))
    d = ImageDraw.Draw(canvas)
    # blok yüzüğünde parry halkası ikonu (VFX'ten)
    pp = Image.open(os.path.join(ROOT, 'unity', 'Assets', 'Resources', 'Art', 'Vfx', 'parry_ring_gold.png')).convert('RGBA')
    pp = pp.resize((int(30 * k), int(30 * k)), Image.LANCZOS)
    canvas.alpha_composite(tint(pp, BRONZE_L), (W - int(210 * k) - int(15 * k), H - int(176 * k) - int(15 * k)))
    d = ImageDraw.Draw(canvas)
    # --- nişan: ince elmas + 4 tırnak
    cx, cy = W // 2, int(H * 0.52)
    diamond(d, cx, cy, int(3 * k), fill=with_a(INK, 220))
    for dx, dy in [(1, 0), (-1, 0), (0, 1), (0, -1)]:
        d.line([(cx + dx * int(8 * k), cy + dy * int(8 * k)), (cx + dx * int(15 * k), cy + dy * int(15 * k))], fill=with_a(INK, 130), width=1)
    canvas = grain(canvas, 2)
    canvas.convert('RGB').save(out, optimize=True)
    return canvas

# ---------------------------------------------------------------- HUB (ÇEMBER)
def hub(W=1280, H=800, s=1.0, out='hub.png'):
    canvas = hub_backdrop(W, H)
    d = ImageDraw.Draw(canvas)
    k = W / 1280.0
    F = lambda p, sz: font(p, max(8, int(sz * k)))
    # --- üst şerit
    tracked(d, (int(36 * k), int(18 * k)), 'ÇEMBER', F(FONT_D, 34), INK, tracking=4 * k)
    tracked(d, (int(232 * k), int(36 * k)), 'DAİREYİ SEN ÇİZ  ·  12 DİLİM  ·  KOR KIRIĞI 9', F(FONT_R, 15), MUTED, tracking=2.2 * k)
    d.line([(int(36 * k), int(74 * k)), (W - int(36 * k), int(74 * k))], fill=with_a(BRONZE, 150), width=1)
    diamond(d, int(36 * k), int(74 * k), int(4 * k), fill=GOLD)
    tracked(d, (W - int(44 * k), int(30 * k)), 'GERİ', F(FONT_D, 17), BRONZE_L, tracking=2 * k, anchor='r')
    d.line([(W - int(44 * k) - int(58 * k), int(54 * k)), (W - int(44 * k), int(54 * k))], fill=with_a(BRONZE, 200), width=1)

    # --- sol: çark
    wx, wy = int(250 * k), int(376 * k)
    wheel = Image.open(os.path.join(ROOT, 'unity', 'Assets', 'Resources', 'Art', 'Env', 'RuneCircles', 'rune_circle_wheel.png')).convert('RGBA')
    ws = int(380 * k); wheel = wheel.resize((ws, ws), Image.LANCZOS)
    wheel = tint(wheel, with_a(BRONZE, 210))
    gl = Image.new('RGBA', canvas.size, (0, 0, 0, 0)); ImageDraw.Draw(gl).ellipse([wx - ws // 2, wy - ws // 2, wx + ws // 2, wy + ws // 2], fill=with_a(EMBER, 34))
    canvas.alpha_composite(gl.filter(ImageFilter.GaussianBlur(44 * k)))
    canvas.alpha_composite(wheel, (wx - ws // 2, wy - ws // 2))
    d = ImageDraw.Draw(canvas)
    open_slots = {9: ('Buz', ESS['frost'], 'essence_frost.png', 3), 11: ('Ateş', ESS['fire'], 'essence_fire.png', 2)}
    R = int(150 * k); sz = int(46 * k)
    for i in range(12):
        ang = -math.pi / 2 + (i + 0.5) / 12 * 2 * math.pi
        px = wx + math.cos(ang) * R; py = wy + math.sin(ang) * R
        poly = chamfer_poly(px - sz / 2, py - sz / 2, px + sz / 2, py + sz / 2, int(9 * k))
        if i in open_slots:
            nm, col, icn, charge = open_slots[i]
            d.polygon(poly, fill=with_a(BG_DEEP, 240))
            d.line(poly + [poly[0]], fill=with_a(col, 240), width=max(1, int(2 * k)))
            ic = tint(icon(icn, int(sz * 0.56)), col)
            canvas.alpha_composite(ic, (int(px - ic.width / 2), int(py - ic.height / 2)))
            d = ImageDraw.Draw(canvas)
            tracked(d, (px, py + sz / 2 + int(3 * k)), nm, F(FONT_B, 14), col, tracking=1, anchor='m')
            for q in range(3):
                diamond(d, px - int(8 * k) + q * int(8 * k), py + sz / 2 + int(24 * k), int(2.6 * k), fill=GOLD if q < charge else with_a(LOCKED, 220))
        else:
            d.polygon(poly, fill=with_a(PANEL, 200))
            d.line(poly + [poly[0]], fill=with_a(LOCKED, 210), width=1)
            lw_ = int(11 * k)
            d.arc([px - lw_ // 2, py - int(14 * k), px + lw_ // 2, py - int(0 * k)], 180, 360, fill=with_a(LOCKED, 235), width=max(1, int(2 * k)))
            d.rectangle([px - int(8 * k), py - int(4 * k), px + int(8 * k), py + int(8 * k)], fill=with_a(LOCKED, 225))
    # merkez
    d.ellipse([wx - int(88 * k), wy - int(88 * k), wx + int(88 * k), wy + int(88 * k)], fill=with_a(BG_DEEP, 240), outline=with_a(BRONZE, 170), width=1)
    tracked(d, (wx, wy - int(32 * k)), 'DAİREYİ', F(FONT_D, 19), INK, tracking=1.5 * k, anchor='m')
    tracked(d, (wx, wy - int(6 * k)), 'SEN ÇİZ', F(FONT_D, 19), INK, tracking=1.5 * k, anchor='m')
    tracked(d, (wx, wy + int(26 * k)), '3/36 OYMA  ·  DÖNGÜ 1', F(FONT_R, 12), MUTED, tracking=1.2 * k, anchor='m')
    # açıklama
    ly = int(640 * k)
    tracked(d, (int(40 * k), ly), 'ATEŞ DİLİMİ', F(FONT_D, 18), ESS['fire'], tracking=2 * k)
    d.text((int(40 * k) + text_w(d, 'ATEŞ DİLİMİ', F(FONT_D, 18), 2 * k) + int(14 * k), ly + int(3 * k)), 'öz rengiyle yanıyor  ·  2/3 oyma', font=F(FONT_R, 16), fill=MUTED)
    # efsane satırı (düz nokta + yazı; hap yok)
    leg = [(GOLD, 'Seçili dilim'), (ESS['void'], 'Oyulmuş'), (EMBER, 'Canlı dilim'), (LOCKED, 'Kilitli taş')]
    lx = int(40 * k); ly2 = int(684 * k)
    for col, lab in leg:
        diamond(d, lx + int(4 * k), ly2 + int(10 * k), int(4 * k), fill=col)
        tracked(d, (lx + int(14 * k), ly2), lab, F(FONT_R, 14), MUTED, tracking=0.6 * k)
        lx += int(14 * k) + text_w(d, lab, F(FONT_R, 14), 0.6 * k) + int(18 * k)
    tracked(d, (int(40 * k), int(724 * k)), 'KİLİTLİ TAŞ İÇİN OYMA GEREK  ·  DÖNGÜ SONU: 4 DİLİM SIFIRLANIR', F(FONT_R, 12), with_a(MUTED, 170), tracking=1.2 * k)

    # --- sağ sütun
    rx0 = int(492 * k); rx1 = W - int(36 * k)
    hy = int(96 * k)
    tracked(d, (rx0, hy), 'BU KOŞU HEDEFİ', F(FONT_B, 14), MUTED, tracking=2.5 * k)
    d.text((rx0 + int(170 * k), hy - int(5 * k)), 'Küf gör', font=F(FONT_B, 19), fill=INK)
    diamond(d, rx0 + int(300 * k), hy + int(10 * k), int(4 * k), fill=GOLD)
    d.text((rx0 + int(314 * k), hy - int(5 * k)), '8 kırık', font=F(FONT_B, 19), fill=GOLD)
    tracked(d, (rx1, hy + int(2 * k)), 'EN İYİ: K3 · DÖNGÜ 1', F(FONT_R, 13), MUTED, tracking=1.5 * k, anchor='r')
    d.line([(rx0, hy + int(30 * k)), (rx1, hy + int(30 * k))], fill=with_a(BRONZE, 120), width=1)

    sections = [
        ('I', 'ATEŞ DİLİMİ', 'Oyma 2/3  ·  Oynuldu  ·  oyma 3 kuralı değiştirir', ESS['fire'], 'KOR KIRIĞI  ◆ 9', [
            ('Havza yeni seçenek', 'Ateş: dışarı ilk bitiş fırını ya da asit havuzuna girer. Uyandırır: Hızlı Koşucu.', '◆ 2 kırık', 'OYULDU', None),
            ('Başlangıç havuzuna sabit', 'Ateş başlangıç havuzuna sabitlenir; rünü bu daire açmayı seçmezsin. Uyandırır: Kül Yarasası.', '◆ 4 kırık', 'OYULDU', None),
            ('Kuralı değiştir', 'Ateş: dışarı ilk bitiş fırını ya da asit havuzuna girer. Uyandırır: Kül Yarasası · Kırık İzi.', '◆ 7 kırık', 'OY', 'seçili'),
        ]),
        ('II', 'ELDİVEN OCAĞI', 'Silahın büyüyle bağı  ·  4 katman sırayla açılır  ·  toplam 28 kırık', BRONZE_L, '2/4 AÇIK', [
            ('Aplama', 'Sol el dışı eldiven vuruşuna işler (12 hasar).', '◆ 3 kırık', 'AÇIK', None),
            ('Mühür Taşıma', 'Sol el mühürlü ağır vuruşa biner (6 mühür).', '◆ 5 kırık', 'AÇIK', None),
            ('Öz Yükü', 'Vuruşlar sol el büyüsüne 1 yük eder (1 yük).', '◆ 8 kırık', 'OY', None),
            ('Fırlatma', 'Silah çarkı olup uçar, ele döner (1,5 sn).', '◆ 12 kırık', 'KİLİTLİ', None),
        ]),
    ]
    y = int(140 * k)
    for num, name, desc, accent, badge, rows in sections:
        tracked(d, (rx0, y + int(4 * k)), num, F(FONT_D, 14), accent, tracking=1)
        tracked(d, (rx0 + int(28 * k), y - int(4 * k)), name, F(FONT_D, 25), INK, tracking=2.5 * k)
        tracked(d, (rx1, y + int(4 * k)), badge, F(FONT_B, 13), accent, tracking=2 * k, anchor='r')
        d.line([(rx0, y + int(30 * k)), (rx1, y + int(30 * k))], fill=with_a(accent, 170), width=1)
        y += int(36 * k)
        tracked(d, (rx0 + int(2 * k), y), desc, F(FONT_R, 13), with_a(MUTED, 200), tracking=0.6 * k)
        y += int(20 * k)
        for idx, (rt, rd, cost, state, sel) in enumerate(rows):
            rh = int(46 * k)
            if sel:
                layer = grad_panel(rx1 - rx0, rh, hexc(PAL['base']['chipSelBg'])[:3], BG_DEEP[:3], 235, 30, horizontal=True)
                mask = Image.new('L', (rx1 - rx0, rh), 0)
                ImageDraw.Draw(mask).polygon([(0, 0), (rx1 - rx0, 0), (rx1 - rx0 - int(26 * k), rh), (0, rh)], fill=255)
                canvas.paste(layer, (rx0, y), mask)
                d = ImageDraw.Draw(canvas)
                d.rectangle([rx0, y, rx0 + int(3 * k), y + rh], fill=GOLD)
                d.line([(rx0, y), (rx1, y)], fill=with_a(GOLD, 120), width=1)
                d.line([(rx0, y + rh - 1), (rx1 - int(26 * k), y + rh - 1)], fill=with_a(GOLD, 120), width=1)
            dim = (state == 'KİLİTLİ')
            tracked(d, (rx0 + int(18 * k), y + int(8 * k)), str(idx + 1), F(FONT_D, 21), accent if sel else (LOCKED if dim else MUTED), tracking=1)
            d.text((rx0 + int(48 * k), y + int(1 * k)), rt, font=F(FONT_B, 19), fill=INK if not dim else with_a(MUTED, 170))
            d.text((rx0 + int(48 * k), y + int(23 * k)), rd, font=F(FONT_R, 13), fill=MUTED if not dim else with_a(MUTED, 140))
            if state == 'OY' and sel:
                bw_, bh_ = int(62 * k), int(26 * k); bx_ = rx1 - int(14 * k) - bw_; by_ = y + int(10 * k)
                d.polygon(chamfer_poly(bx_, by_, bx_ + bw_, by_ + bh_, int(7 * k)), fill=with_a(GOLD, 240))
                tracked(d, (bx_ + bw_ / 2, by_ + int(3 * k)), 'OY', F(FONT_D, 15), hexc(PAL['base']['onColor']), tracking=2, anchor='m')
                tracked(d, (bx_ - int(14 * k), y + int(13 * k)), cost, F(FONT_B, 15), GOLD, tracking=1, anchor='r')
            else:
                scol = {'OYULDU': MUTED, 'AÇIK': BRONZE_L, 'OY': GOLD, 'KİLİTLİ': LOCKED}[state]
                tracked(d, (rx1 - int(6 * k), y + int(13 * k)), state, F(FONT_B, 13), scol, tracking=2 * k, anchor='r')
                tracked(d, (rx1 - int(82 * k), y + int(13 * k)), cost, F(FONT_B, 15), with_a(MUTED if state == 'OYULDU' else INK, 225), tracking=1, anchor='r')
            if not sel:
                d.line([(rx0, y + rh), (rx1, y + rh)], fill=with_a(BRONZE, 60), width=1)
            y += rh
        y += int(20 * k)

    # --- SİLAH RAFI: tek sıra, kesik kare yuvalar; seçili olan tek vurgu (altın alt çizgi + kor halesi)
    tracked(d, (rx0, y + int(4 * k)), 'SİLAH RAFI', F(FONT_D, 22), INK, tracking=2.5 * k)
    tracked(d, (rx1, y + int(8 * k)), '7 SİLAH  ·  KİLİTLİLER BRONZ IŞIR', F(FONT_B, 12), MUTED, tracking=1.8 * k, anchor='r')
    d.line([(rx0, y + int(30 * k)), (rx1, y + int(30 * k))], fill=with_a(BRONZE, 170), width=1)
    weapons = [('Kör Pala', 'weapon_pala.png', 'SEÇ', False), ('Paslı Pala', 'weapon_korPala.png', 'KUŞANILDI', True), ('Kırık Mızrak', 'weapon_spear.png', '5', False),
               ('Savaş Baltası', 'weapon_battleaxe.png', '6', False), ('Zincirli Topuz', 'weapon_flail.png', '7', False), ('Kemik Orak', 'weapon_sickle.png', '8', False), ('Taş Çekiç', 'weapon_hammer.png', '10', False)]
    ty = y + int(38 * k); tw_ = int((rx1 - rx0 - int(6 * k) * 7) / 7); th_ = int(108 * k)
    for i, (nm, icn, cost, sel) in enumerate(weapons):
        tx = rx0 + i * (tw_ + int(6 * k))
        if sel:
            gl = Image.new('RGBA', canvas.size, (0, 0, 0, 0)); ImageDraw.Draw(gl).rectangle([tx, ty, tx + tw_, ty + th_], fill=with_a(EMBER, 70))
            canvas.alpha_composite(gl.filter(ImageFilter.GaussianBlur(16 * k)))
            d = ImageDraw.Draw(canvas)
        poly = chamfer_poly(tx, ty, tx + tw_, ty + th_, int(10 * k), (1, 1, 0, 0))
        d.polygon(poly, fill=with_a(PANEL, 235) if not sel else with_a(hexc(PAL['base']['chipSelBg']), 245))
        d.line(poly, fill=with_a(GOLD if sel else BRONZE, 240 if sel else 140), width=max(1, int(2 * k)) if sel else 1)
        ic = tint(icon('weapons/' + icn, int(52 * k)), GOLD if sel else (BRONZE_L if cost != '10' else with_a(BRONZE, 170)))
        canvas.alpha_composite(ic, (int(tx + (tw_ - ic.width) / 2), int(ty + 14 * k)))
        d = ImageDraw.Draw(canvas)
        tracked(d, (tx + tw_ / 2, ty + int(74 * k)), nm, F(FONT_B, 12), INK if sel else with_a(INK, 210), tracking=0.6 * k, anchor='m')
        if cost in ('SEÇ', 'KUŞANILDI'):
            tracked(d, (tx + tw_ / 2, ty + int(90 * k)), cost, F(FONT_B, 11), GOLD if sel else MUTED, tracking=1.6 * k, anchor='m')
        else:
            tw2 = text_w(d, cost, F(FONT_B, 13), 1)
            diamond(d, tx + tw_ / 2 - tw2 / 2 - int(6 * k), ty + int(96 * k), int(3.2 * k), fill=GOLD if cost != '10' else with_a(BRONZE, 170))
            tracked(d, (tx + tw_ / 2 - tw2 / 2, ty + int(88 * k)), cost, F(FONT_B, 13), GOLD if cost != '10' else with_a(BRONZE, 170), tracking=1)
    canvas = grain(canvas, 2)
    canvas.convert('RGB').save(out, optimize=True)
    return canvas

if __name__ == '__main__':
    out = os.path.dirname(os.path.abspath(__file__))
    combat(1280, 800, 1.0, os.path.join(out, 'combat_hud_1280x800.png'))
    hub(1280, 800, 1.0, os.path.join(out, 'hub_1280x800.png'))
    print('ok')
