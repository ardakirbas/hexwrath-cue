"""Hexwrath — Dalga 25: PBR harita seti (ORM + yüzey normal haritaları).

Kullanım:
    python3 make_pbr_maps.py <unity_Resources_Art_klasörü> [--only ad] [--preview dosya.png]

Girdi (zaten var olan albedo PNG'leri):
    Env/Themes/<id>_wall.png, <id>_floor.png            (1024², normal haritaları mevcut)
    Env/bronze_trim_strip.png                            (1024x256, paslı bronz)
    Surfaces/glove_leather|plate_hammered|blade_pala|enemy_*.png  (512² / 256x1024)

Çıktı (aynı klasörlere):
    <ad>_orm.png   RGBA, sRGB KAPALI — R = metallic, G = AO (occlusion), B = 0, A = smoothness
                   (URP/Lit: _MetallicGlossMap = ORM (R metallic, A smoothness), _OcclusionMap = ORM (G))
    Surfaces için ayrıca <ad>_n.png (teğet uzayı normal haritası, OpenGL/+Y yukarı, sRGB kapalı)

Yöntem: ORM ve yükseklik mevcut albedodan türetilir (albedo değişmez → D24 tonu korunur):
    · Yükseklik = parlaklık (koyu = derz/gözenek/çatlak = çukur)
    · AO        = geniş bulanıklık − kendi parlaklığı (oyuklar koyulaşır; URP'de yalnız dolaylı ışığı etkiler)
    · smoothness= malzeme tabanı + aşınma (parlak) − oyuk (mat), hafif gürültüyle
    · metallic  = malzemeye göre (taş/deri/kemik/mantar 0; bronz/çelik/zırh 0.5–0.9; patina bölgeleri daha az)
    · normal    = yükseklikten periyodik Sobel (yalnız normali olmayan Surfaces yüzeyleri için)
"""
import sys, os, uuid
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

THEMES = ["cathedral", "crypt", "belltower", "bonebridges", "acidpit", "timefracture"]

# ad -> (kaynak yol (Env/ veya Surfaces/ altı), hedef boyut (w,h) ya da None = aynı, sınıf)
# sınıf: stone_wall, stone_floor, bronze, leather, plate, blade, bone, basalt, mushroom
SURFACES = [
    ("glove_leather",   "Surfaces/glove_leather.png",   None, "leather"),
    ("plate_hammered",  "Surfaces/plate_hammered.png",  None, "plate"),
    ("blade_pala",      "Surfaces/blade_pala.png",      None, "blade"),
    ("enemy_armor",     "Surfaces/enemy_armor.png",     None, "armor"),
    ("enemy_basalt",    "Surfaces/enemy_basalt.png",    None, "basalt"),
    ("enemy_bone",      "Surfaces/enemy_bone.png",      None, "bone"),
    ("enemy_mushroom",  "Surfaces/enemy_mushroom.png",  None, "mushroom"),
    ("bronze_trim_strip", "Env/bronze_trim_strip.png",  None, "bronze"),
]

# sınıf -> parametreler
#   ao_k: oyuk koyulaştırma katsayısı; ao_max: en koyu AO; sm_base/gain/ks: smoothness; sm_lo/hi: sınır
#   met: (taban, parlaklık kazancı, patina kaybı)  |  normal: (kuvvet, sigma)
PARAMS = {
    "stone_wall":  dict(ao_k=2.6, ao_max=0.55, sm_base=0.30, sm_gain=0.55, sm_ks=0.90, sm_lo=0.08, sm_hi=0.56, met=(0.0, 0.0, 0.0), normal=None),
    "stone_floor": dict(ao_k=2.4, ao_max=0.52, sm_base=0.40, sm_gain=0.55, sm_ks=0.90, sm_lo=0.10, sm_hi=0.64, met=(0.0, 0.0, 0.0), normal=None),
    "bronze":      dict(ao_k=2.2, ao_max=0.50, sm_base=0.40, sm_gain=0.50, sm_ks=1.00, sm_lo=0.12, sm_hi=0.62, met=(0.55, 0.9, 0.55), normal=(5.5, 1.1)),
    "leather":     dict(ao_k=2.8, ao_max=0.50, sm_base=0.22, sm_gain=0.45, sm_ks=0.90, sm_lo=0.06, sm_hi=0.38, met=(0.0, 0.0, 0.0), normal=(7.0, 0.9)),
    "plate":       dict(ao_k=2.6, ao_max=0.55, sm_base=0.42, sm_gain=0.55, sm_ks=1.00, sm_lo=0.12, sm_hi=0.68, met=(0.85, 0.5, 0.35), normal=(8.5, 1.0)),
    "blade":       dict(ao_k=1.8, ao_max=0.35, sm_base=0.48, sm_gain=0.60, sm_ks=0.80, sm_lo=0.18, sm_hi=0.78, met=(0.88, 0.4, 0.30), normal=(5.0, 0.8)),
    "armor":       dict(ao_k=2.4, ao_max=0.52, sm_base=0.44, sm_gain=0.50, sm_ks=1.00, sm_lo=0.12, sm_hi=0.70, met=(0.78, 0.5, 0.45), normal=(7.5, 1.0)),
    "basalt":      dict(ao_k=3.4, ao_max=0.62, sm_base=0.28, sm_gain=0.40, sm_ks=1.00, sm_lo=0.06, sm_hi=0.46, met=(0.0, 0.0, 0.0), normal=(8.0, 0.9)),
    "bone":        dict(ao_k=3.0, ao_max=0.55, sm_base=0.30, sm_gain=0.45, sm_ks=0.90, sm_lo=0.08, sm_hi=0.50, met=(0.0, 0.0, 0.0), normal=(7.0, 0.9)),
    "mushroom":    dict(ao_k=3.0, ao_max=0.55, sm_base=0.24, sm_gain=0.45, sm_ks=0.95, sm_lo=0.06, sm_hi=0.44, met=(0.0, 0.0, 0.0), normal=(7.0, 0.9)),
}

def load_rgb(path):
    im = Image.open(path).convert("RGB")
    return np.asarray(im, np.float32) / 255.0

def lum_of(rgb):
    return 0.299 * rgb[..., 0] + 0.587 * rgb[..., 1] + 0.114 * rgb[..., 2]

def resize(arr, w, h, mode="RGB"):
    """numpy float 0..1 dizisini PIL ile ölçekle (Lanczos)."""
    if arr.ndim == 2:
        im = Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8), "L")
        return np.asarray(im.resize((w, h), Image.LANCZOS), np.float32) / 255.0
    im = Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8), "RGB")
    return np.asarray(im.resize((w, h), Image.LANCZOS), np.float32) / 255.0

def normal_from_height(H, strength, sigma):
    """Periyodik Sobel; OpenGL/Unity kuralı (+Y yukarı). H: 0..1 yükseklik."""
    Hs = gaussian_filter(H.astype(np.float32), sigma=sigma, mode="wrap")
    gx = (np.roll(Hs, -1, 1) - np.roll(Hs, 1, 1)) * 0.5
    gy = (np.roll(Hs, -1, 0) - np.roll(Hs, 1, 0)) * 0.5
    nx = -gx * strength * 10.0
    ny = gy * strength * 10.0
    nz = np.ones_like(nx)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    rgb = np.stack([nx / ln * 0.5 + 0.5, ny / ln * 0.5 + 0.5, nz / ln * 0.5 + 0.5], -1)
    return np.clip(rgb * 255.0, 0, 255).astype(np.uint8)

def make_orm(rgb, kind, seed=0):
    """rgb: 0..1 sRGB albedo. Döner: orm (uint8 HxWx4), normal (uint8 HxWx3 ya da None)."""
    p = PARAMS[kind]
    h, w = rgb.shape[:2]
    lum = lum_of(rgb)
    sig = max(2.0, min(w, h) / 96.0)                  # 512 → 5,3 px; 1024 → 10,7 px
    lb = gaussian_filter(lum, sigma=sig, mode="wrap")
    cav = np.clip(lb - lum, 0, 1)                    # oyuklar (derz, çatlak, gözenek)
    bump = np.clip(lum - lb, 0, 1)                   # çıkıntı / aşınmış kenar
    mean = float(lum.mean())
    rel = lum - mean

    # AO: oyuk koyulaşır; hafif geniş gürültüyle organik
    rng = np.random.default_rng(seed + 7)
    nlow = gaussian_filter(rng.random((h, w)).astype(np.float32), sigma=max(2.0, sig * 2.2), mode="wrap")
    nlow = (nlow - nlow.min()) / max(1e-5, float(nlow.max() - nlow.min()))
    ao = 1.0 - np.clip(cav * p["ao_k"] * (0.85 + 0.3 * nlow), 0, p["ao_max"])
    ao = np.clip(ao, 0.25, 1.0)

    # smoothness: taban + aşınma − oyuk + ince gürültü
    fine = gaussian_filter(rng.random((h, w)).astype(np.float32), sigma=0.8, mode="wrap")
    fine = (fine - fine.mean()) / max(1e-5, float(fine.std()))
    sm = p["sm_base"] + p["sm_gain"] * rel + 0.5 * p["sm_gain"] * bump - p["sm_ks"] * cav + 0.035 * fine
    sm = np.clip(sm, p["sm_lo"], p["sm_hi"])

    # metallic: taban + parlak aşınma − koyu patina
    mb, mg, mp = p["met"]
    if mb > 0.0:
        patina = np.clip((mean - lum) / max(0.05, mean * 0.55), 0, 1)
        met = mb + mg * rel - mp * patina + 0.05 * bump
        met = np.clip(met, 0.08, 0.97)
    else:
        met = np.zeros_like(lum)

    orm = np.zeros((h, w, 4), np.float32)
    orm[..., 0] = met
    orm[..., 1] = ao
    orm[..., 3] = sm
    orm8 = (np.clip(orm, 0, 1) * 255.0 + 0.5).astype(np.uint8)

    nm8 = None
    if p["normal"] is not None:
        # yükseklik: parlaklık (çıkıntı/aşınma) + hafif geniş taban; ince gürültü sakinleştirilir
        H = gaussian_filter(lum, sigma=0.6, mode="wrap")
        H = (H - H.min()) / max(1e-5, float(H.max() - H.min()))
        nm8 = normal_from_height(H, p["normal"][0], p["normal"][1])
    return orm8, nm8

def write_meta(path, template_meta, sRGB, texture_type, aniso=4):
    if os.path.exists(path):
        return
    txt = open(template_meta, "r", encoding="utf-8").read()
    txt = txt.replace(txt.split("\n")[1], "guid: " + uuid.uuid4().hex, 1)
    if sRGB:
        txt = txt.replace("    sRGBTexture: 0\n", "    sRGBTexture: 1\n", 1)
    else:
        txt = txt.replace("    sRGBTexture: 1\n", "    sRGBTexture: 0\n", 1)
    if texture_type == 0:
        txt = txt.replace("  textureType: 1\n", "  textureType: 0\n", 1)
    txt = txt.replace("    aniso: 1\n", "    aniso: %d\n" % aniso, 1)
    open(path, "w", encoding="utf-8").write(txt)

def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    root = args[0] if args else "/workspace/hexwrath-web/unity/Assets/Resources/Art"
    only = None
    preview = None
    for i, a in enumerate(sys.argv):
        if a == "--only" and i + 1 < len(sys.argv): only = sys.argv[i + 1]
        if a == "--preview" and i + 1 < len(sys.argv): preview = sys.argv[i + 1]
    template = os.path.join(root, "Env/Themes/cathedral_wall_n.png.meta")
    if not os.path.exists(template):
        print("normal meta şablonu yok:", template); sys.exit(1)

    jobs = []
    for tid in THEMES:
        jobs.append((tid + "_wall", "Env/Themes/" + tid + "_wall.png", (512, 512), "stone_wall"))
        jobs.append((tid + "_floor", "Env/Themes/" + tid + "_floor.png", (512, 512), "stone_floor"))
    jobs += SURFACES

    thumbs = []
    for name, rel, size, kind in jobs:
        if only and only not in name: continue
        src = os.path.join(root, rel)
        if not os.path.exists(src):
            print("  atlandı (kaynak yok):", src); continue
        rgb = load_rgb(src)
        h, w = rgb.shape[:2]
        orm8, nm8 = make_orm(rgb, kind, seed=sum(ord(c) for c in name))
        out_dir = os.path.dirname(src)
        if size is not None:
            tw, th = size
            # ORM'yi hedef boyuta indir (kanallar bağımsız: float kanallarla resize)
            f = orm8.astype(np.float32) / 255.0
            f2 = np.stack([resize(f[..., c], tw, th) for c in range(4)], -1)
            orm8 = (np.clip(f2, 0, 1) * 255.0 + 0.5).astype(np.uint8)
        op = os.path.join(out_dir, name + "_orm.png")
        Image.fromarray(orm8, "RGBA").save(op, optimize=True)
        write_meta(op + ".meta", template, sRGB=False, texture_type=0)
        if nm8 is not None:
            npth = os.path.join(out_dir, name + "_n.png")
            Image.fromarray(nm8, "RGB").save(npth, optimize=True)
            write_meta(npth + ".meta", template, sRGB=False, texture_type=1)
        thumbs.append((name, orm8))
        print("  %-24s %s  met=%.2f ao=%.2f sm=%.2f  (%.0f KB)" % (
            name, orm8.shape[1::-1], orm8[..., 0].mean() / 255.0, orm8[..., 1].mean() / 255.0, orm8[..., 3].mean() / 255.0,
            os.path.getsize(op) / 1024.0), flush=True)

    if preview and thumbs:
        # Önizleme: 4 sütun (metallic, AO, smoothness, normal?) — her satır bir doku
        cell = 160; pad = 4
        cols = 3
        W = cols * (cell + pad) + pad
        H = len(thumbs) * (cell + pad) + pad
        sheet = Image.new("RGB", (W, H), (12, 10, 14))
        for i, (name, orm) in enumerate(thumbs):
            for c, ch in enumerate((0, 1, 3)):
                a = (orm[..., ch].astype(np.float32) / 255.0)
                im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), "L").resize((cell, cell), Image.LANCZOS)
                sheet.paste(Image.merge("RGB", (im, im, im)), (pad + c * (cell + pad), pad + i * (cell + pad)))
        sheet.save(preview, optimize=True)
        print("önizleme:", preview)
    print("done")

if __name__ == "__main__":
    main()
