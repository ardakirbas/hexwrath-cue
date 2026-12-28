"""Hexwrath yüzey dokuları (el/silah viewmodel + düşman yüzeyleri).
Kullanım: python3 make_textures.py <çıktı_klasörü> [önizleme_öneki]
Tüm dokular tileable'dır (kenarlarda periyodik gürültü). Gri çarpan dokular URP/Lit
_BaseMap'e takılır, renk _BaseColor'dan gelir; ortalama parlaklık ~0.80–0.86
(böylece mevcut düz renk tonu korunur, doku yalnız yüzeyde ışık kırılması ekler).
İstisna: plate_hammered.png (sıcak bronz) ve blade_pala.png (bronz-çelik) renklidir;
onlarda _BaseColor beyaz (1,1,1) önerilir.
"""
import sys, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont

# ---------------------------------------------------------------- yardımcılar
def periodic_noise(n, freq, seed, octaves=4, persistence=0.5):
    """Periyodik değer gürültüsü (tileable), 0..1 arası."""
    rng = np.random.default_rng(seed)
    out = np.zeros((n, n), dtype=np.float32); amp = 1.0; tot = 0.0
    f = max(2, int(freq))
    for _ in range(octaves):
        grid = rng.random((f, f)).astype(np.float32)
        xs = np.linspace(0, f, n, endpoint=False)
        x0 = np.floor(xs).astype(int) % f; x1 = (x0 + 1) % f
        tx = xs - np.floor(xs); tx = (1 - np.cos(tx * np.pi)) / 2
        a = grid[x0][:, x0] * (1 - tx)[None, :] + grid[x0][:, x1] * tx[None, :]
        b = grid[x1][:, x0] * (1 - tx)[None, :] + grid[x1][:, x1] * tx[None, :]
        out += (a * (1 - tx)[:, None] + b * tx[:, None]) * amp; tot += amp
        amp *= persistence; f *= 2
        if f > n // 2: break
    return out / tot

def periodic_noise_aniso(n, fx, fy, seed, octaves=3, persistence=0.5):
    """Yönlü (anizotropik) periyodik gürültü: fx, fy tam sayı olmalı."""
    rng = np.random.default_rng(seed)
    out = np.zeros((n, n), dtype=np.float32); amp = 1.0; tot = 0.0
    for _ in range(octaves):
        g = rng.random((max(2, fy), max(2, fx))).astype(np.float32)
        xs = np.linspace(0, fx, n, endpoint=False); ys = np.linspace(0, fy, n, endpoint=False)
        x0 = np.floor(xs).astype(int) % fx; x1 = (x0 + 1) % fx; tx = xs - np.floor(xs); tx = (1 - np.cos(tx * np.pi)) / 2
        y0 = np.floor(ys).astype(int) % fy; y1 = (y0 + 1) % fy; ty = ys - np.floor(ys); ty = (1 - np.cos(ty * np.pi)) / 2
        a = g[y0][:, x0] * (1 - tx)[None, :] + g[y0][:, x1] * tx[None, :]
        b = g[y1][:, x0] * (1 - tx)[None, :] + g[y1][:, x1] * tx[None, :]
        out += (a * (1 - ty)[:, None] + b * ty[:, None]) * amp; tot += amp
        amp *= persistence; fx *= 2; fy *= 2
        if fx > n // 2: break
    return out / tot

def warp(field, n, freq, seed, amount):
    """Periyodik alanı başka bir periyodik gürültüyle kaydır (organik kıvrılma)."""
    dx = (periodic_noise(n, freq, seed, 3) - 0.5) * 2 * amount
    dy = (periodic_noise(n, freq, seed + 7, 3) - 0.5) * 2 * amount
    ys, xs = np.mgrid[0:n, 0:n].astype(np.float32)
    xi = np.floor(xs + dx).astype(int) % n; yi = np.floor(ys + dy).astype(int) % n
    return field[yi, xi]

def voronoi(n, cells, seed, jitter=0.9):
    """Periyodik voronoi: F1, F2-F1, hücre id (0..1)."""
    rng = np.random.default_rng(seed)
    pts = []
    for cy in range(cells):
        for cx in range(cells):
            pts.append((cx + 0.5 + (rng.random() - 0.5) * jitter, cy + 0.5 + (rng.random() - 0.5) * jitter))
    pts = np.array(pts, dtype=np.float32); cid = rng.random(len(pts)).astype(np.float32)
    ys, xs = np.mgrid[0:n, 0:n].astype(np.float32)
    xs = (xs + 0.5) / n * cells; ys = (ys + 0.5) / n * cells
    f1 = np.full((n, n), 1e9, np.float32); f2 = np.full((n, n), 1e9, np.float32); ident = np.zeros((n, n), np.float32)
    for i, (px, py) in enumerate(pts):
        dx = np.abs(xs - px); dx = np.minimum(dx, cells - dx)
        dy = np.abs(ys - py); dy = np.minimum(dy, cells - dy)
        d = np.sqrt(dx * dx + dy * dy)
        m = d < f1
        f2 = np.where(m, f1, np.minimum(f2, d)); ident = np.where(m, cid[i], ident); f1 = np.where(m, d, f1)
    return f1, f2 - f1, ident

def normalize(v, lo=2, hi=98):
    a, b = np.percentile(v, lo), np.percentile(v, hi)
    return np.clip((v - a) / (b - a + 1e-6), 0, 1)

def cracks_from_noise(n, freq, seed, width, mask_freq=None, mask_thresh=0.5):
    """Periyodik gürültünün 0.5 izo-çizgisi = ince çatlak ağı; maske ile seyreltilir."""
    f = periodic_noise(n, freq, seed, 3, 0.55)
    f = warp(f, n, max(2, freq // 2), seed + 3, n / max(2, freq) * 0.9)
    c = np.clip(1 - np.abs(f - 0.5) / width, 0, 1)
    c = c * c
    if mask_freq:
        m = normalize(periodic_noise(n, mask_freq, seed + 11, 3))
        c *= np.clip((m - mask_thresh) / 0.25, 0, 1)
    return c

def save_rgb(rgb, path):
    Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8), 'RGB').save(path, optimize=True)

def gray(v, tint=(1, 1, 1)):
    return np.stack([np.clip(v, 0, 1) * tint[0], np.clip(v, 0, 1) * tint[1], np.clip(v, 0, 1) * tint[2]], -1)

# ---------------------------------------------------------------- viewmodel
def make_glove(out):
    """Eldiven derisi: ince tanecikli dana derisi + orta ton bulutları. Gri çarpan (mean ~0.82)."""
    n = 512
    f1, edge, ident = voronoi(n, 72, 11, 0.95)
    pebble = np.clip(edge * 6.0, 0, 1)                 # hücre içi açık, kenar ince koyu
    n1 = normalize(periodic_noise(n, 4, 12, 5, 0.55))
    n2 = periodic_noise(n, 64, 13, 2, 0.5)
    v = 0.80 + 0.09 * (pebble - 0.5) + 0.10 * (n1 - 0.5) + 0.05 * (n2 - 0.5) + 0.04 * (ident - 0.5)
    save_rgb(gray(v, (1.0, 0.985, 1.0)), os.path.join(out, 'glove_leather.png'))

def make_plate(out):
    """Dövme bronz plaka: rastgele çekiç çukurları (kenarı kabarık) + ince tanecik. Renkli (bronz)."""
    n = 512; rng = np.random.default_rng(21)
    ys, xs = np.mgrid[0:n, 0:n].astype(np.float32)
    dent = np.zeros((n, n), np.float32)
    for _ in range(140):
        cx, cy = rng.uniform(0, n), rng.uniform(0, n); r = rng.uniform(10, 26)
        dx = np.abs(xs - cx); dx = np.minimum(dx, n - dx)
        dy = np.abs(ys - cy); dy = np.minimum(dy, n - dy)
        d = np.sqrt(dx * dx + dy * dy) / r
        dent += -np.exp(-d * d * 1.6) + 0.42 * np.exp(-((d - 1.05) ** 2) / 0.05)   # çukur + kenar kabartısı
    dent = normalize(dent, 1, 99)
    n1 = normalize(periodic_noise(n, 8, 22, 4, 0.5))
    n2 = periodic_noise(n, 96, 23, 2, 0.5)
    v = 0.60 + 0.30 * (dent - 0.5) + 0.16 * (n1 - 0.5) + 0.05 * (n2 - 0.5)
    save_rgb(gray(v, (1.0, 0.74, 0.46)), os.path.join(out, 'plate_hammered.png'))

def make_blade(out):
    """Kör Pala: bronz-çelik bıçak. Sol=sırt (kalın, koyu), sağ=keskin ağız (parlak çizgi), alt=uç. Renkli."""
    w, h = 256, 1024; rng = np.random.default_rng(31)
    ys, xs = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xs / (w - 1); v = ys / (h - 1)
    # uzunlamasına fırça/çekme izleri (bıçak boyunca) — 1024 boyunda periyodik
    streak = periodic_noise_aniso(1024, 64, 6, 32, 3, 0.55)[:h, :w]
    streak = normalize(streak) * 0.20 + 0.80
    cloud = normalize(periodic_noise(1024, 4, 33, 4, 0.55))[:h, :w] * 0.16 + 0.84
    along = 0.70 + 0.30 * np.sin(np.clip(v, 0, 1) * np.pi)
    along *= 1 - 0.30 * np.exp(-(v / 0.05) ** 2)                 # kabza ağzı koyu (ricasso)
    shade = along * streak * cloud
    # çizikler: ince, kısa, açık izler (uzunlamasına)
    for _ in range(34):
        x0 = rng.integers(14, w - 16); y0 = rng.integers(60, h - 120)
        L = rng.integers(30, 150); slope = rng.uniform(-0.08, 0.08); bright = rng.uniform(0.08, 0.22)
        for t in range(L):
            yy = y0 + t
            if yy >= h: break
            xx = int(x0 + slope * t)
            if 0 <= xx < w:
                shade[yy, xx] *= 1 + bright
    # ağız çentikleri (sağ kenar) — keskin, 2–4 px
    for _ in range(8):
        y0 = rng.integers(int(h * 0.42), h - 40); depth = rng.integers(8, 22); hh = rng.integers(2, 5)
        shade[y0:y0 + hh, w - depth:] *= 0.40
    # keskin ağız: ince parlak çizgi (u>0.93), sırt: koyu kalın kenar (u<0.09)
    shade *= 1 + 0.85 * np.clip((u - 0.92) / 0.08, 0, 1) ** 1.5
    shade *= 1 - 0.38 * np.clip((0.10 - u) / 0.10, 0, 1)
    # orta oluk (kan oluğu): u~0.42 hafif koyu şerit
    shade *= 1 - 0.16 * np.exp(-((u - 0.42) / 0.05) ** 2)
    # yıpranma lekeleri (soğuk, soluk) — pas yerine mat lekeler
    blot = normalize(periodic_noise(1024, 5, 34, 4, 0.55))[:h, :w]
    wear = np.clip((blot - 0.66) / 0.10, 0, 1) * 0.30
    base = np.array([0.58, 0.47, 0.33], np.float32)
    rgb = base[None, None, :] * shade[..., None]
    rgb = rgb * (1 - wear[..., None] * 0.35) + np.array([0.42, 0.40, 0.38], np.float32)[None, None, :] * wear[..., None] * 0.35
    save_rgb(rgb, os.path.join(out, 'blade_pala.png'))

# ---------------------------------------------------------------- düşman yüzeyleri (gri çarpan)
def make_basalt(out):
    """Bazalt: gözenekli koyu volkanik taş; geniş ton bulutları, ince tanecik, seyrek kılcal çatlak."""
    n = 512
    cloud = normalize(periodic_noise(n, 4, 41, 5, 0.55))
    med = normalize(periodic_noise(n, 16, 42, 3, 0.5))
    fine = periodic_noise(n, 128, 43, 2, 0.5)
    c = cracks_from_noise(n, 6, 44, 0.022, mask_freq=3, mask_thresh=0.48)
    # gözenekler (küçük koyu delikler)
    rng = np.random.default_rng(45); ys, xs = np.mgrid[0:n, 0:n].astype(np.float32)
    pores = np.zeros((n, n), np.float32)
    for _ in range(220):
        cx, cy = rng.uniform(0, n), rng.uniform(0, n); r = rng.uniform(1.0, 2.8)
        dx = np.abs(xs - cx); dx = np.minimum(dx, n - dx); dy = np.abs(ys - cy); dy = np.minimum(dy, n - dy)
        pores = np.maximum(pores, np.exp(-(dx * dx + dy * dy) / (r * r)))
    v = 0.78 + 0.16 * (cloud - 0.5) + 0.12 * (med - 0.5) + 0.05 * (fine - 0.5) - 0.36 * c - 0.16 * pores
    save_rgb(gray(v), os.path.join(out, 'enemy_basalt.png'))

def make_armor(out):
    """Zırh / paslı bronz: yatay fırçalanmış metal, geniş patina lekeleri, ince çizikler, perçin sırası."""
    n = 512; rng = np.random.default_rng(51)
    ys, xs = np.mgrid[0:n, 0:n].astype(np.float32)
    brush = normalize(periodic_noise_aniso(n, 4, 96, 52, 3, 0.55))
    cloud = normalize(periodic_noise(n, 4, 53, 4, 0.55))
    patina = np.clip((cloud - 0.54) / 0.18, 0, 1)             # geniş koyu patina adaları
    patina = warp(patina, n, 8, 54, 10)
    fine = periodic_noise(n, 128, 55, 2, 0.5)
    v = 0.86 + 0.10 * (brush - 0.5) + 0.05 * (fine - 0.5) - 0.22 * patina
    # ince çizikler (kısa, hafif eğik)
    for _ in range(60):
        y0 = rng.integers(0, n); x0 = rng.integers(0, n); L = rng.integers(14, 70); sl = rng.uniform(-0.25, 0.25)
        for t in range(L):
            yy = int(y0 + sl * t) % n; xx = (x0 + t) % n
            v[yy, xx] = min(1.02, v[yy, xx] * 1.14)
    # perçin sıraları (üst ve alt kenara yakın 2 sıra, 6 perçin)
    for row in (0.18, 0.82):
        for k in range(6):
            cx = (k + 0.5) * n / 6; cy = row * n
            dx = np.abs(xs - cx); dx = np.minimum(dx, n - dx); dy = np.abs(ys - cy); dy = np.minimum(dy, n - dy)
            d = np.sqrt(dx * dx + dy * dy)
            v += 0.14 * np.exp(-((d - 0.0) ** 2) / 22.0) - 0.16 * np.exp(-((d - 6.0) ** 2) / 3.0)
    # ek yeri: yatay ince koyu çizgi (orta)
    v *= 1 - 0.22 * np.exp(-(((ys / n * 2) % 1.0 - 0.5) ** 2) / 0.00012)
    save_rgb(gray(v), os.path.join(out, 'enemy_armor.png'))

def make_bone(out):
    """Kemik: uzunlamasına lif çizgileri, gözenekler, seyrek kılcal çatlaklar. Gri çarpan (sıcak)."""
    n = 512; rng = np.random.default_rng(61)
    ys, xs = np.mgrid[0:n, 0:n].astype(np.float32)
    fibers = normalize(periodic_noise_aniso(n, 96, 4, 62, 3, 0.55))   # dikey lifler
    cloud = normalize(periodic_noise(n, 4, 63, 4, 0.55))
    c = cracks_from_noise(n, 5, 64, 0.012, mask_freq=3, mask_thresh=0.55)
    pores = np.zeros((n, n), np.float32)
    for _ in range(180):
        cx, cy = rng.uniform(0, n), rng.uniform(0, n); r = rng.uniform(0.8, 2.2)
        dx = np.abs(xs - cx); dx = np.minimum(dx, n - dx); dy = np.abs(ys - cy); dy = np.minimum(dy, n - dy)
        pores = np.maximum(pores, np.exp(-(dx * dx + dy * dy) / (r * r)))
    v = 0.87 + 0.10 * (fibers - 0.5) + 0.10 * (cloud - 0.5) - 0.34 * c - 0.14 * pores
    save_rgb(gray(v, (1.0, 0.975, 0.92)), os.path.join(out, 'enemy_bone.png'))

def make_mushroom(out):
    """Mantar / küf: organik lekeler, gözenek delikleri, kıvrık damar ağı. Gri çarpan (hafif yeşilimsi)."""
    n = 512
    cloud = warp(normalize(periodic_noise(n, 4, 71, 5, 0.55)), n, 6, 72, 16)
    blot = np.clip((cloud - 0.58) / 0.12, 0, 1)                # açık mantar adacıkları
    f1, edge, ident = voronoi(n, 30, 73, 0.95)
    pore = np.clip(1 - f1 * 2.2, 0, 1) ** 2                    # hücre merkezleri = gözenek
    med = normalize(periodic_noise(n, 16, 74, 3, 0.5))
    vein = cracks_from_noise(n, 4, 75, 0.035, mask_freq=2, mask_thresh=0.40)
    v = 0.76 + 0.16 * blot + 0.08 * (med - 0.5) - 0.26 * pore - 0.16 * vein + 0.04 * (ident - 0.5)
    save_rgb(gray(v, (0.98, 1.0, 0.94)), os.path.join(out, 'enemy_mushroom.png'))

# ---------------------------------------------------------------- önizleme
def shade_sphere(tex_path, tint, size=300, seed=0):
    """Doku + renk tonuyla basit küre aydınlatması (değerlendirme amaçlı)."""
    t = np.asarray(Image.open(tex_path).convert('RGB').resize((size, size), Image.LANCZOS)).astype(np.float32) / 255.0
    ys, xs = np.mgrid[0:size, 0:size].astype(np.float32)
    nx = (xs / (size - 1) * 2 - 1); ny = (ys / (size - 1) * 2 - 1)
    r2 = nx * nx + ny * ny; mask = r2 <= 1.0
    nz = np.sqrt(np.clip(1 - r2, 0, 1))
    # küre UV'si: x,y → u,v
    u = (np.arctan2(nx, nz + 1e-4) / np.pi * 0.5 + 0.5) * (size - 1)
    v = (np.arccos(np.clip(-ny, -1, 1)) / np.pi) * (size - 1)
    tx = t[v.astype(int) % size, u.astype(int) % size]
    L = np.array([-0.45, -0.6, 0.66]); L = L / np.linalg.norm(L)
    diff = np.clip(nx * L[0] + ny * L[1] + nz * L[2], 0, 1)
    amb = 0.22
    lit = tx * np.array(tint, np.float32)[None, None, :] * (amb + 0.95 * diff)[..., None]
    bg = np.array([11, 9, 14], np.float32) / 255.0
    out = np.where(mask[..., None], lit, bg[None, None, :])
    return (np.clip(out, 0, 1) * 255).astype(np.uint8)

def contact(out, dst, items, cols=3, cell=300, label_h=34, title=None):
    try:
        fnt = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 17)
        big = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 22)
    except Exception:
        fnt = big = ImageFont.load_default()
    rows = (len(items) + cols - 1) // cols
    top = 54 if title else 16
    W = cols * (cell + 24) + 24; H = top + rows * (cell + label_h + 16) + 10
    im = Image.new('RGB', (W, H), (11, 9, 14)); d = ImageDraw.Draw(im)
    if title:
        d.text((24, 16), title, font=big, fill=(255, 217, 125))
    for i, (fn, label, tint, mode) in enumerate(items):
        x = 24 + (i % cols) * (cell + 24); y = top + (i // cols) * (cell + label_h + 16)
        p = os.path.join(out, fn)
        if mode == 'sphere':
            arr = shade_sphere(p, tint, cell)
            im.paste(Image.fromarray(arr, 'RGB'), (x, y))
        elif mode == 'tall':
            t = Image.open(p).convert('RGB'); hh = cell * 2 - 8
            ww = int(hh * t.width / t.height); t = t.resize((ww, hh), Image.LANCZOS)
            im.paste(t, (x, y))
        else:
            t = Image.open(p).convert('RGB'); t = t.resize((cell, cell), Image.LANCZOS)
            im.paste(t, (x, y))
        d.text((x, y + cell + 6), label, font=fnt, fill=(240, 233, 221))
    im.save(dst)

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    make_glove(out); make_plate(out); make_blade(out)
    make_basalt(out); make_armor(out); make_bone(out); make_mushroom(out)
    if len(sys.argv) > 2:
        pre = sys.argv[2]
        contact(out, pre + '_enemies.png', [
            ('enemy_basalt.png', 'Bazalt — #141018 tonu, düz', (0.078, 0.063, 0.094), 'sphere'),
            ('enemy_armor.png', 'Zırh — bronz #a47c53 tonu', (0.643, 0.486, 0.325), 'sphere'),
            ('enemy_bone.png', 'Kemik — #d4ccb8 tonu', (0.831, 0.800, 0.722), 'sphere'),
            ('enemy_mushroom.png', 'Mantar — Küf Anası #6b4a33 tonu', (0.42, 0.29, 0.20), 'sphere'),
            ('enemy_basalt.png', 'Bazalt düz doku (512²)', (1, 1, 1), 'flat'),
            ('enemy_mushroom.png', 'Mantar düz doku (512²)', (1, 1, 1), 'flat'),
        ], cols=3, title='Düşman yüzeyleri — _BaseMap dokusu × _BaseColor tonu (küre testi)')
        contact(out, pre + '_hands.png', [
            ('glove_leather.png', 'Eldiven — deri tanecik (gri)', (1, 1, 1), 'flat'),
            ('plate_hammered.png', 'Plaka — dövme bronz (renkli)', (1, 1, 1), 'flat'),
            ('glove_leather.png', 'Eldiven — ViewmodelGlove tonuyla', (0.23, 0.195, 0.29), 'sphere'),
            ('plate_hammered.png', 'Plaka — _BaseColor beyaz', (1, 1, 1), 'sphere'),
            ('enemy_bone.png', 'Kemik — omurga/rün plakası', (0.75, 0.72, 0.66), 'sphere'),
            ('blade_pala.png', 'Kör Pala 256×1024 (sol sırt, sağ ağız)', (1, 1, 1), 'tall'),
        ], cols=3, title='El / silah yüzeyleri (viewmodel)')
    print('done', sorted(os.listdir(out)))

