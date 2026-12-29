#!/usr/bin/env python3
"""Işık dağılımı ölçümü (Byte) — "eşit ışıklı oda" denetimi, Dalga 18'e karşı Ziggurat 2.
Kullanım:
  python3 docs/reviews/isik_dagilimi.py hex  <png...|klasör> [--overlay <çıktı_klasörü>]
  python3 docs/reviews/isik_dagilimi.py zig  <jpg...|klasör> [--overlay <çıktı_klasörü>] [--json <çıktı.json>]
Tüm kareler 1280×720'ye getirilir; luma = 0.2126R+0.7152G+0.0722B, sRGB kod değeri 0–255.
Birim: 1 birim = 160 tam piksel = kare genişliğinin 1/8'i (160×90 ızgarada 20 piksel).
HUD maskesi: Hexwrath'ta ekranın üst şeridi + sol üst harita + sağ alt el/düğmeler + alt şerit
(/tmp/mhud.py ile aynı kutular). Ziggurat'ta üst boss barı + sol alt el/kitap + sağ alt silah + üst sağ.
Maskeli piksellerin yerine değer konmaz: yumuşatmalar yalnız geçerli pikseller üzerinden
normalize edilerek yapılır (sıfır dolgu). Ölçüler sahnenin görünen kısmına aittir.

(1) Döşeme dağılımı: 16×16 px döşeme ortalamaları (geçerli pikseli ≥%75 olan döşemeler).
    p10/p25/p50/p75/p90, std, eşitlik = medyanın ±%15'i içindeki döşeme yüzdesi. 8×8 için de eşitlik.
(2) Ton alanı: koyu <40, orta 40–120, aydınlık >120 yüzde; piksel p5/p50/p95.
(3) Kaynak çevresinde düşüş: 160×90 ızgarada Gauss sigma 1 ızgara px (0,05 birim). Kaynak = havuz
    içindeki en parlak ince piksel (sıcak çekirdek; havuz yoksa kare tepe noktası). Halka ortalamaları 0–0,25 / 0,25–0,5 / 0,5–1 /
    1–1,5 / 1,5–2 / 2–3 / 3–4 birim; tepeye oranı. r50: halkanın (tepe + uzak zemin)/2 altına düştüğü
    yarıçap (0,05 birim adım, uzak zemin 4–6 birim). Düşüş(2b) = (tepe − 2 birim halka)/tepe.
(4) Işık havuzu: 160×90 ızgara, Gauss sigma 10 px (0,5 birim) → ışık haritası I. Havuz = 2 birim
    komşulukta yerel tepe, I ≥ medyan+15 ve 4 birim içindeki çukuruna (min) göre ≥20 parlak.
    FWHM çapı = I'nin (tepe+çukur)/2 üstündeki alanının eşdeğer çapı. Büyük havuz: çap ≥2 birim.
    Havuz kontrastı = havuz tepeleri medyanı / I'nin kare p10'u.
(5) Yerel kontrast: 16×16 döşeme içi luma std ortalaması; 160×90 Sobel |∇L| ort ve p90.
(6) Gölge yönü: gradyan vektörlerinin ağırlıklı dairesel ortalaması (R = yön birliği 0..1, açı);
    en parlak %15 döşemenin merkezinden en karanlık %15 döşemenin merkezine vektör (birim, açı).
Ek: ışık haritası I'da eşitlik (medyan ±%15) ve (p90−p10)/medyan; karanlık döşeme (<0,6×med) %.
Açılar ekran koordinatı: 0° = sağ, 90° = aşağı.
ISIK_FINE=1 ortam değişkeni: havuz tespiti ince ölçekte (Gauss 0,25 birim, yarıçap 1,25 birim, eşik
medyan+8, çukur farkı ≥12) — meşale ölçeği havuz sayımı için; varsayılan oda ölçeği (0,5 birim).
"""
import sys, os, glob, math
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi

W, H = 1280, 720
TILE = 16
NX, NY = W // TILE, H // TILE
GX, GY = 160, 90
UNIT = 20.0
HUD_HEX = [(0, 0, 350, 210), (0, 0, 1280, 78), (930, 0, 1280, 80), (895, 350, 1280, 720), (0, 690, 1280, 720)]
HUD_ZIG = [(0, 0, 1280, 50), (0, 560, 430, 720), (1000, 500, 1280, 720), (1200, 0, 1280, 60), (0, 690, 1280, 720)]
FINE = os.environ.get('ISIK_FINE') == '1'   # ince ölçek: 0,25 birim bulanıklık, meşale ölçeği havuz sayımı
PSIG, PXW, PMW, PADD, PCON, PRAD = (5.0, 25, 49, 8, 12, 50) if FINE else (10.0, 41, 81, 15, 20, 80)
RINGS = [(0.0, 0.25), (0.25, 0.5), (0.5, 1.0), (1.0, 1.5), (1.5, 2.0), (2.0, 3.0), (3.0, 4.0)]


def hud_mask(boxes):
    m = np.zeros((H, W), bool)
    for x0, y0, x1, y1 in boxes:
        m[y0:y1, x0:x1] = True
    return m


def load(path):
    im = Image.open(path).convert('RGB')
    if im.size != (W, H):
        im = im.resize((W, H), Image.LANCZOS)
    a = np.asarray(im).astype(np.float32)
    return a[..., 0] * 0.2126 + a[..., 1] * 0.7152 + a[..., 2] * 0.0722


def grid(L, valid, ny, nx):
    fy, fx = H // ny, W // nx
    a = L.reshape(ny, fy, nx, fx).astype(np.float64)
    v = valid.reshape(ny, fy, nx, fx)
    n = v.sum(axis=(1, 3))
    s = (a * v).sum(axis=(1, 3))
    with np.errstate(invalid='ignore', divide='ignore'):
        return np.where(n > 0, s / np.maximum(n, 1), np.nan), n / (fy * fx)


def gsmooth(g, ok, sigma):
    """Yalnız geçerli piksellerle normalize Gauss."""
    w = ok.astype(np.float64)
    den = ndi.gaussian_filter(w, sigma=sigma, mode='constant', cval=0.0)
    num = ndi.gaussian_filter(np.where(ok, g, 0.0), sigma=sigma, mode='constant', cval=0.0)
    out = num / np.maximum(den, 1e-9)
    out[den < 0.90] = np.nan
    return out, den


def ring_means(vals, ok, cx, cy, radii, unit):
    yy, xx = np.mgrid[0:vals.shape[0], 0:vals.shape[1]]
    d = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2) / unit
    out = []
    for r0, r1 in radii:
        sel = (d >= r0) & (d < r1) & ok
        tot = ((d >= r0) & (d < r1)).sum()
        out.append(float(vals[sel].mean()) if tot > 0 and sel.sum() >= max(2, 0.20 * tot) else float('nan'))
    return out


def r50_of(vals, ok, cx, cy, center, far, unit, rmax, step):
    if not np.isfinite(far):
        return float('nan')
    half = 0.5 * (center + far)
    yy, xx = np.mgrid[0:vals.shape[0], 0:vals.shape[1]]
    d = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2) / unit
    r = step
    while r <= rmax + 1e-9:
        sel = (d >= r - step) & (d < r + step) & ok
        if sel.sum() >= 3 and vals[sel].mean() <= half:
            return r
        r += step
    return float('nan')


def analyze(path, kind, overlay=None):
    L = load(path)
    valid = ~hud_mask(HUD_HEX if kind == 'hex' else HUD_ZIG)
    # ---------- (1) döşemeler
    t, tfrac = grid(L, valid, NY, NX)
    tv = (tfrac >= 0.75) & np.isfinite(t)
    tvv = t[tv]
    tmed = float(np.median(tvv))
    tq = np.percentile(tvv, [10, 25, 50, 75, 90])
    eq15 = float((np.abs(tvv - tmed) <= 0.15 * tmed).mean() * 100)
    t8, f8 = grid(L, valid, H // 8, W // 8)
    t8v = t8[(f8 >= 0.75) & np.isfinite(t8)]
    med8 = float(np.median(t8v))
    eq15_8 = float((np.abs(t8v - med8) <= 0.15 * med8).mean() * 100)
    a = L.reshape(NY, TILE, NX, TILE).transpose(0, 2, 1, 3)
    vv = valid.reshape(NY, TILE, NX, TILE).transpose(0, 2, 1, 3)
    tstd = np.array([[a[y, x][vv[y, x]].std() if tv[y, x] else np.nan for x in range(NX)] for y in range(NY)])
    tstd_mean = float(np.nanmean(tstd))
    # ---------- (2) ton alanı
    pv = L[valid]
    dark = float((pv < 40).mean() * 100); mid = float(((pv >= 40) & (pv <= 120)).mean() * 100); bright = float((pv > 120).mean() * 100)
    p5, p50, p95 = [float(x) for x in np.percentile(pv, [5, 50, 95])]
    # ---------- ızgara
    g, gf = grid(L, valid, GY, GX)
    gok = (gf >= 0.5) & np.isfinite(g)
    # ---------- (4) ışık havuzları: ışık haritası I (Gauss 0,5 birim)
    sm, _ = gsmooth(g, gok, 1.0)            # ince (0,05 birim) — tepe ve halka profili için
    sok = np.isfinite(sm)
    I, _ = gsmooth(g, gok, PSIG)            # 10 ızgara px = 0,5 birim (ince ölçekte 5 px = 0,25 birim)
    Iok = np.isfinite(I)
    Imed = float(np.nanmedian(I))
    Ifmax = np.where(Iok, I, -1e9)
    Ifmin = np.where(Iok, I, 1e9)
    imx = ndi.maximum_filter(Ifmax, size=PXW, mode='constant', cval=-1e9)   # 2 birim yarıçap (ince: 1,25)
    imn = ndi.minimum_filter(Ifmin, size=PMW, mode='constant', cval=1e9)    # 4 birim (ince: 2,45)
    pools = []
    yy, xx = np.mgrid[0:GY, 0:GX]
    for cy, cx in np.argwhere((Ifmax == imx) & Iok & (I >= Imed + PADD)):
        if cy < 20 or cy >= GY - 20 or cx < 20 or cx >= GX - 20:
            continue
        lo = float(imn[cy, cx])
        if lo > 1e8 or I[cy, cx] - lo < PCON:
            continue
        half = 0.5 * (I[cy, cx] + lo)
        near = ((xx - cx) ** 2 + (yy - cy) ** 2) <= PRAD ** 2
        lab, _ = ndi.label((I >= half) & Iok & near)
        lbl = lab[cy, cx]
        area = float((lab == lbl).sum()) if lbl > 0 else 0.0
        diam = 2.0 * math.sqrt(area / math.pi) / UNIT
        # kaynak (sıcak çekirdek): havuz içindeki en parlak ince piksel
        m = (lab == lbl) & sok if lbl > 0 else near & sok
        if m.any():
            vals = np.where(m, sm, -1e9)
            iy, ix = np.unravel_index(np.argmax(vals), vals.shape)
        else:
            iy, ix = cy, cx
        pools.append((int(ix), int(iy), int(cx), int(cy), float(sm[iy, ix]), float(I[cy, cx]), float(lo), diam))
    pools.sort(key=lambda p: -p[5])
    npool = len(pools)
    diams = np.array([p[7] for p in pools], float)
    big = int((diams >= 2.0).sum()) if len(diams) else 0
    pool_diam = float(np.median(diams)) if len(diams) else float('nan')
    pool_contrast = float(np.median([p[5] for p in pools]) / max(np.nanpercentile(I[Iok], 10), 1e-6)) if pools else float('nan')
    peaks = [(p[0], p[1]) for p in pools]
    # ---------- (3) kaynak çevresinde düşüş (havuzun sıcak çekirdeğinden)
    prof = np.full((len(peaks), len(RINGS)), np.nan); r50s = []; drop2 = []
    for i, (cx, cy) in enumerate(peaks):
        rm = ring_means(sm, sok, cx, cy, RINGS, UNIT)
        prof[i] = rm
        far = ring_means(sm, sok, cx, cy, [(4.0, 6.0)], UNIT)[0]
        r50s.append(r50_of(sm, sok, cx, cy, rm[0], far, UNIT, 6.0, 0.05))
        if np.isfinite(rm[0]) and np.isfinite(rm[4]):
            drop2.append((rm[0] - rm[4]) / rm[0])
    if peaks:
        rel = prof / prof[:, [0]]
        rel[~np.isfinite(rel)] = np.nan
        rel_m = np.nanmedian(rel, axis=0)
        pk_m = float(np.nanmedian(prof[:, 0]))
    else:
        rel_m = np.full(len(RINGS), np.nan); pk_m = float('nan')
    r50s = np.array(r50s, float); drop2 = np.array(drop2, float)
    # ---------- ışık haritası eşitliği
    # ışık haritası eşitliği
    Iv = I[Iok]
    lmed = float(np.median(Iv)); lq = np.percentile(Iv, [10, 25, 75, 90])
    leq15 = float((np.abs(Iv - lmed) <= 0.15 * lmed).mean() * 100)
    lstd = float(Iv.std()); lrel = float((lq[3] - lq[0]) / max(lmed, 1e-6))
    # ---------- (5) gradyan
    gf2 = np.where(gok, g, np.nanmedian(g))
    gy, gx = np.gradient(gf2)
    gm = np.sqrt(gx ** 2 + gy ** 2); gv = gm[gok]
    gmean = float(gv.mean()); gp90 = float(np.percentile(gv, 90))
    # ---------- (6) yön
    wgt = gm * gok; th = np.arctan2(gy, gx)
    C = (wgt * np.cos(th)).sum(); S = (wgt * np.sin(th)).sum(); T = wgt.sum()
    R = float(math.hypot(C, S) / T) if T > 0 else 0.0
    ang = float(math.degrees(math.atan2(S, C)) % 360) if T > 0 else float('nan')
    ys, xs = np.nonzero(tv)
    lo, hi = np.percentile(tvv, [15, 85])
    bx, by = xs[tvv >= hi].mean() * 0.1, ys[tvv >= hi].mean() * 0.1
    dx, dy = xs[tvv <= lo].mean() * 0.1, ys[tvv <= lo].mean() * 0.1
    off = math.hypot(dx - bx, dy - by); oang = math.degrees(math.atan2(dy - by, dx - bx)) % 360
    darkt = float((tvv < 0.6 * tmed).mean() * 100); brightt = float((tvv > 1.6 * tmed).mean() * 100)
    res = dict(name=os.path.basename(path), npool=npool, big=big, diam=pool_diam, pcon=pool_contrast,
               pk=pk_m, r50=float(np.nanmedian(r50s)) if np.isfinite(r50s).any() else float('nan'),
               r50ok=float(np.isfinite(r50s).mean() * 100) if len(r50s) else float('nan'),
               drop2=float(np.nanmedian(drop2)) if np.isfinite(drop2).any() else float('nan'),
               rel=rel_m, tmed=tmed, tp10=float(tq[0]), tp25=float(tq[1]), tp50=float(tq[2]), tp75=float(tq[3]), tp90=float(tq[4]),
               tstd=float(tvv.std()), eq15=eq15, eq15_8=eq15_8, dark=dark, mid=mid, bright=bright, p5=p5, p50=p50, p95=p95,
               tstd_mean=tstd_mean, gmean=gmean, gp90=gp90, R=R, ang=ang, off=off, oang=oang, darkt=darkt, brightt=brightt,
               lmed=lmed, lp10=float(lq[0]), lp90=float(lq[3]), lstd=lstd, lrel=lrel, leq15=leq15, validpct=float(valid.mean() * 100))
    if overlay:
        im = Image.open(path).convert('RGB'); d = ImageDraw.Draw(im)
        for y in range(NY):
            for x in range(NX):
                if not tv[y, x]:
                    d.rectangle([x * TILE, y * TILE, x * TILE + TILE - 1, y * TILE + TILE - 1], outline=(70, 0, 0))
        for ix, iy, cx, cy, pk, Ip, lo, dm in pools:
            x, y = cx * 8, cy * 8; rad = dm * 80
            d.ellipse([x - rad, y - rad, x + rad, y + rad], outline=(0, 255, 0), width=2)
            d.ellipse([ix * 8 - 5, iy * 8 - 5, ix * 8 + 5, iy * 8 + 5], outline=(0, 220, 255), width=2)
        im.save(overlay)
    return res


def fmt(r):
    rel = '/'.join(f"{v:.2f}" if np.isfinite(v) else '-' for v in r['rel'][1:])
    return (f"{r['name']:34s} | havuz {r['npool']} (büyük {r['big']}) çap {r['diam']:4.1f} kontrast {r['pcon']:4.1f} | "
            f"kaynak tepe {r['pk']:5.1f} halka {rel} r50 {r['r50']:4.2f} düşüş2b {r['drop2']:5.2f} | "
            f"döşeme p10/25/50/75/90 {r['tp10']:4.1f}/{r['tp25']:4.1f}/{r['tp50']:4.1f}/{r['tp75']:4.1f}/{r['tp90']:5.1f} std {r['tstd']:4.1f} eşit±15 {r['eq15']:4.1f}% (8px {r['eq15_8']:4.1f}%) | "
            f"koyu/orta/aydın {r['dark']:4.1f}/{r['mid']:4.1f}/{r['bright']:4.1f} p5/50/95 {r['p5']:4.1f}/{r['p50']:4.1f}/{r['p95']:5.1f} | "
            f"yerel std {r['tstd_mean']:4.1f} |∇| {r['gmean']:4.1f}/{r['gp90']:4.1f} | yön {r['ang']:5.1f}° R {r['R']:.2f} kayma {r['off']:.2f}b {r['oang']:5.1f}° | "
            f"karanlık döş {r['darkt']:4.1f}% parlak döş {r['brightt']:4.1f}% | Işık haritası p10/med/p90 {r['lp10']:4.1f}/{r['lmed']:4.1f}/{r['lp90']:4.1f} std {r['lstd']:4.1f} (p90-p10)/med {r['lrel']:.2f} eşit±15 {r['leq15']:4.1f}% | geçerli {r['validpct']:.0f}%")


def summarize(rows, label):
    keys = [('npool', 'havuz sayısı'), ('big', 'büyük havuz (≥2 birim)'), ('diam', 'havuz FWHM çapı (birim)'), ('pcon', 'havuz kontrastı (tepe/p10)'),
            ('pk', 'kaynak tepe luma (sıcak çekirdek)'),
            ('rel1', 'halka 0,25–0,5 / tepe'), ('rel2', 'halka 0,5–1 / tepe'), ('rel3', 'halka 1–1,5 / tepe'), ('rel4', 'halka 1,5–2 / tepe'), ('rel5', 'halka 2–3 / tepe'), ('rel6', 'halka 3–4 / tepe'),
            ('r50', 'r50 (birim)'), ('drop2', 'düşüş 2 birim (%)'),
            ('tp10', 'döşeme p10'), ('tp25', 'döşeme p25'), ('tp50', 'döşeme p50'), ('tp75', 'döşeme p75'), ('tp90', 'döşeme p90'), ('tstd', 'döşeme std'),
            ('eq15', 'eşitlik ±%15 (16px) %'), ('eq15_8', 'eşitlik ±%15 (8px) %'),
            ('dark', 'koyu <40 %'), ('mid', 'orta 40–120 %'), ('bright', 'aydınlık >120 %'), ('p5', 'piksel p5'), ('p50', 'piksel p50'), ('p95', 'piksel p95'),
            ('tstd_mean', 'yerel std (16px)'), ('gmean', '|∇| ort'), ('gp90', '|∇| p90'), ('R', 'yön birliği R'), ('off', 'parlak→karanlık kayma (birim)'),
            ('darkt', 'karanlık döşeme <0,6×med %'), ('brightt', 'parlak döşeme >1,6×med %'),
            ('lp10', 'ışık haritası p10'), ('lmed', 'ışık haritası medyan'), ('lp90', 'ışık haritası p90'), ('lstd', 'ışık haritası std'),
            ('lrel', 'ışık haritası (p90-p10)/med'), ('leq15', 'ışık haritası eşit ±%15 %')]
    out = [f"== {label} (n={len(rows)}) — medyan [çeyrekler]"]
    for k, nm in keys:
        if k.startswith('rel'):
            v = np.array([r['rel'][int(k[3:])] for r in rows], float)
        else:
            v = np.array([r[k] for r in rows], float)
        v = v[np.isfinite(v)]
        if len(v) == 0:
            out.append(f"  {nm:30s}     -"); continue
        out.append(f"  {nm:30s} {np.median(v):7.2f}  [{np.percentile(v, 25):7.2f} – {np.percentile(v, 75):7.2f}]  (n={len(v)})")
    return '\n'.join(out)


def main():
    kind = sys.argv[1]
    args = sys.argv[2:]
    overlay = None
    if '--overlay' in args:
        i = args.index('--overlay'); overlay = args[i + 1]; args = args[:i] + args[i + 2:]
        os.makedirs(overlay, exist_ok=True)
    files = []
    for a in args:
        if os.path.isdir(a):
            files += sorted(glob.glob(os.path.join(a, '*.png')) + glob.glob(os.path.join(a, '*.jpg')))
        else:
            files += sorted(glob.glob(a))
    rows = []
    jout = None
    if '--json' in args:
        i = args.index('--json'); jout = args[i + 1]; args = args[:i] + args[i + 2:]
        files = []
        for a in args:
            if os.path.isdir(a):
                files += sorted(glob.glob(os.path.join(a, '*.png')) + glob.glob(os.path.join(a, '*.jpg')))
            else:
                files += sorted(glob.glob(a))
    for f in files:
        ov = os.path.join(overlay, os.path.splitext(os.path.basename(f))[0] + '.png') if overlay else None
        r = analyze(f, kind, ov); rows.append(r)
        print(fmt(r), flush=True)
    if rows:
        print(summarize(rows, kind))
    if jout:
        import json
        for r in rows:
            r['rel'] = [float(v) for v in r['rel']]
        json.dump(rows, open(jout, 'w'), ensure_ascii=False, indent=1, default=float)


if __name__ == '__main__':
    main()
