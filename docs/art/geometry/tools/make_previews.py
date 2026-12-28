#!/usr/bin/env python3
"""Hexwrath geometri onizlemeleri (yazilimsal rasterizer; Unity render'i degil).
  python3 make_previews.py sheet      -> docs/art/geometry/kaykit_selection_themed.png (24 KayKit parcasi, temali atlas)
  python3 make_previews.py carved     -> docs/art/geometry/carved/preview_carved.png (18 oyma parcasi)
  python3 make_previews.py room       -> docs/art/geometry/sample_room_corner.png (+ sample_room_corner_before.png)
  python3 make_previews.py all
"""
import os, sys, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from render_obj import load_obj, render, trs, luma_stats

GEO = os.path.abspath(os.path.join(HERE, '..'))
KK = os.path.join(GEO, 'kaykit')
CARVED = os.path.join(GEO, 'carved', 'out')
TEX_T = Image.open(os.path.join(GEO, 'kaykit_atlas_themed.png')).convert('RGB')
TEX_O = Image.open(os.path.join(KK, 'dungeon_texture_original.png')).convert('RGB')
FONT_B = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
FONT_R = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'

STUDIO = dict(ambient=(0.17, 0.16, 0.20), dir_dir=(-0.45, -0.7, -0.55), dir_col=(1.0, 0.9, 0.8), dir_int=1.25,
              fill_dir=(0.55, -0.25, -0.55), fill_col=(0.42, 0.50, 0.80), fill_int=0.5, fog_d=0.0)


def font(sz, bold=True):
    return ImageFont.truetype(FONT_B if bold else FONT_R, sz)


def bounds(path):
    p, _, _ = load_obj(path)
    return p.reshape(-1, 3).min(0), p.reshape(-1, 3).max(0)


def frame_item(path, M, tex, W, H, fov=30, two_sided=True, light=None, pad=1.08):
    """Nesneyi kameraya sigdir: 3x3 yon taramasiyla en yakin tam sigdiran kamerayi bul (kaba ama yeterli)."""
    mn, mx = bounds(path)
    c = (mn + mx) / 2
    R = float(np.linalg.norm(mx - mn)) / 2
    best = None
    for az in (-0.55, -0.25, 0.0, 0.25, 0.55):
        for el in (0.25, 0.45, 0.7):
            d = 3.0 * R
            eye = (c[0] + math.sin(az) * math.cos(el) * d, c[1] + math.sin(el) * d, c[2] + math.cos(az) * math.cos(el) * d)
            im = render([dict(obj=path, M=M, tex=tex)], eye, c, W=W // 3, H=H // 3, fov=fov, light=light or STUDIO, bg=(17, 16, 22), ss=1)
            a = np.asarray(im.convert('L')).astype(float)
            bgv = 0.2126 * 17 + 0.7152 * 16 + 0.0722 * 22
            cover = (np.abs(a - bgv) > 6).mean()
            if cover > 0.45:
                # kapsama bak: kac piksel dolu + kenarlara degiyor mu
                m = np.abs(a - bgv) > 6
                edge = m[0].sum() + m[-1].sum() + m[:, 0].sum() + m[:, -1].sum()
                score = cover - 0.01 * edge
                if best is None or score > best[0]:
                    best = (score, eye, c, d)
    if best is None:
        az, el = 0.25, 0.45
        eye = (c[0] + math.sin(az) * math.cos(el) * 2.6 * R, c[1] + math.sin(el) * 2.6 * R, c[2] + math.cos(az) * math.cos(el) * 2.6 * R)
        return render([dict(obj=path, M=M, tex=tex)], eye, c, W=W, H=H, fov=fov, light=light or STUDIO, bg=(17, 16, 22))
    _, eye, c, d = best
    # mesafeyi yumusak ayarla (kapsama ~0.55 hedef)
    for _ in range(5):
        im = render([dict(obj=path, M=M, tex=tex)], eye, c, W=W // 2, H=H // 2, fov=fov, light=light or STUDIO, bg=(17, 16, 22))
        a = np.asarray(im.convert('L')).astype(float); bgv = 0.2126 * 17 + 0.7152 * 16 + 0.0722 * 22
        m = np.abs(a - bgv) > 6
        if not m.any():
            break
        ys, xs = np.nonzero(m)
        span = max((xs.max() - xs.min()) / (W / 2), (ys.max() - ys.min()) / (H / 2))
        k = float(np.clip(span / 0.86, 0.75, 1.35))
        eye = tuple(c[i] + (eye[i] - c[i]) * k for i in range(3))
    return render([dict(obj=path, M=M, tex=tex)], eye, c, W=W, H=H, fov=fov, light=light or STUDIO, bg=(17, 16, 22))


def label(d, x, y, text, sub=None, col=(232, 222, 204)):
    d.text((x, y), text, font=font(19), fill=col)
    if sub:
        d.text((x, y + 24), sub, font=font(14, False), fill=(150, 146, 150))


# ====================================================================== 1. KayKit temali seçki
def sheet():
    names = ['wall_pillar', 'wall', 'wall_arched', 'wall_corner', 'pillar', 'pillar_decorated', 'column', 'wall_window_closed',
             'wall_doorway', 'wall_doorway_door', 'wall_gated', 'wall_broken', 'stairs', 'floor_tile_large', 'floor_tile_large_rocks',
             'floor_tile_big_grate', 'barrel_large', 'chest_gold', 'crates_stacked', 'torch_mounted', 'banner_patternA_red',
             'rubble_large', 'table_long', 'keyring_hanging']
    cols, rows = 6, 4
    cw, ch = 380, 360
    sheet_im = Image.new('RGB', (cols * cw, rows * ch + 54), (14, 13, 18))
    d = ImageDraw.Draw(sheet_im)
    d.text((18, 12), 'KayKit Dungeon Remastered 1.0 · temali atlas (kaykit_atlas_themed.png) · 24 parca', font=font(22), fill=(232, 222, 204))
    for i, n in enumerate(names):
        r, c = divmod(i, cols)
        x0, y0 = c * cw, 54 + r * ch
        im = frame_item(os.path.join(KK, n + '.obj'), np.eye(4), TEX_T, cw - 8, ch - 48, fov=30)
        sheet_im.paste(im, (x0 + 4, y0 + 2))
        label(d, x0 + 12, y0 + ch - 44, n)
    out = os.path.join(GEO, 'kaykit_selection_themed.png')
    sheet_im.save(out, optimize=True)
    print('yazildi', out, sheet_im.size, os.path.getsize(out) // 1024, 'KB')


# ====================================================================== 2. Oyma sayfasi
def carved():
    names = ['arch_pointed_gothic', 'niche_pointed', 'arch_rib', 'cornice', 'column_capital', 'column_plinth',
             'balustrade', 'statue_plinth', 'relief_frieze_skull', 'relief_frieze_rune', 'relief_frieze_chain', 'broken_block',
             'rubble_pile', 'ice_outcrop', 'ice_stalactite', 'ice_stalagmite', 'chain', 'ivy']
    info = {}
    cols, rows = 6, 3
    cw, ch = 400, 380
    sheet_im = Image.new('RGB', (cols * cw, rows * ch + 54), (14, 13, 18))
    d = ImageDraw.Draw(sheet_im)
    d.text((18, 12), 'Hexwrath prosedurel oyma kiti · 18 parca · 4 m modul · atlas: kaykit_atlas_themed.png', font=font(22), fill=(232, 222, 204))
    for i, n in enumerate(names):
        r, c = divmod(i, cols)
        x0, y0 = c * cw, 54 + r * ch
        p = os.path.join(CARVED, n + '.obj')
        tri = len(load_obj(p)[0])
        im = frame_item(p, np.eye(4), TEX_T, cw - 8, ch - 48, fov=32)
        sheet_im.paste(im, (x0 + 4, y0 + 2))
        label(d, x0 + 12, y0 + ch - 44, n, '%d ucgen' % tri)
        info[n] = tri
    out = os.path.join(GEO, 'carved', 'preview_carved.png')
    sheet_im.save(out, optimize=True)
    print('yazildi', out, sheet_im.size, os.path.getsize(out) // 1024, 'KB')


# ====================================================================== 3. Ornek oda kosesi
def room_light(after=True):
    if not after:  # ONCESI: orijinal canli atlas + eski koyu isik
        return dict(ambient=(0.045, 0.042, 0.06), dir_int=0.7, fill_int=0.2, fog_col=(0.035, 0.035, 0.055), fog_d=0.02,
                    points=[((-1.25, 2.7, -3.5), (1.0, 0.55, 0.26), 5.0, 8.0)])
    return dict(ambient=(0.10, 0.095, 0.13), dir_dir=(-0.35, -0.75, -0.55), dir_col=(1.0, 0.86, 0.74), dir_int=1.0,
                fill_dir=(0.5, -0.3, -0.6), fill_col=(0.40, 0.48, 0.78), fill_int=0.45,
                fog_col=(0.07, 0.065, 0.10), fog_d=0.016,
                points=[((-1.25, 2.72, -3.5), (1.0, 0.55, 0.26), 8.0, 8.5),     # arka duvar mesalesi (sicak)
                        ((6.3, 2.3, -2.0), (0.42, 0.56, 0.95), 10.0, 8.5),      # kemerin arkasindaki koridor (soguk)
                        ((-1.4, 2.4, 2.6), (1.0, 0.58, 0.30), 4.0, 9.0)])       # kameranin yanindaki ikinci mesale (on plan)


def room_scene(tex, carved=True):
    """Oda kosesi. Arka duvar z=-4 (ic yuz), sag duvar x=+4 (ic yuz, sivri gecisli), sol duvar x=-4.
    Kamera (-1.9, 1.72, 3.6) -> hedef (0.6, 2.05, -3.0)."""
    K = os.path.join(KK, '')
    C = os.path.join(CARVED, '')
    S = []
    A = lambda p, M, tint=(1, 1, 1): S.append(dict(obj=p, M=M, tex=tex, tint=tint))
    C_ = lambda n: C + n + '.obj'
    K_ = lambda n: K + n + '.obj'
    # --- zemin (4 m dosemeler) + gecis koridoru
    for ix in range(-2, 2):
        for iz in range(-2, 2):
            A(K_('floor_tile_large'), trs((ix * 4.0 + 2.0, 0, iz * 4.0 + 2.0), ry=((ix * 7 + iz * 3) % 4) * math.pi / 2), tint=(0.94, 0.94, 0.97))
    A(K_('floor_tile_large'), trs((6.0, 0, -2.0)))
    A(K_('floor_tile_large'), trs((10.0, 0, -2.0)))
    # --- tavan (4 m yukseklik; ters cevrilmis doseme, koyu)
    for ix in range(-2, 2):
        for iz in range(-2, 2):
            A(K_('floor_tile_large'), trs((ix * 4.0 + 2.0, 4.06, iz * 4.0 + 2.0), rx=math.pi), tint=(0.42, 0.42, 0.48))
    # --- ARKA DUVAR (z=-4.5 modul merkezi, ic yuz z=-4.0)
    wz = -4.5
    A(K_('wall'), trs((-2.0, 0, wz), ry=0.0), tint=(0.97, 0.97, 1.0))                # x -4..0 duz panel
    A(K_('wall_pillar'), trs((2.0, 0, wz), ry=0.0))                                   # x 0..4, pilastir x=2
    if carved:
        A(C_('niche_pointed'), trs((-3.05, 0.70, wz + 0.5 + 0.14), ry=0.0, s=0.8))    # sivri nis (sol)
        A(C_('relief_frieze_rune'), trs((2.0, 2.72, wz + 0.5), ry=0.0))               # run kabartma frizi (pilastirin ardinda)
        A(C_('cornice'), trs((-2.0, 3.64, wz + 0.5), ry=0.0))
        A(C_('cornice'), trs((2.0, 3.64, wz + 0.5), ry=0.0))
        A(C_('ivy'), trs((-3.93, 0.35, wz + 0.5 + 0.02), ry=0.0, s=1.0))              # sol kose sarmasigi
        A(C_('ivy'), trs((3.86, 0.4, -3.72), ry=-math.pi / 2, s=0.62))                # gecis sol kenari
        A(C_('chain'), trs((2.0, 3.92, -3.33), s=1.0))                                # pilastirin onunden zincir
        A(C_('rubble_pile'), trs((0.75, 0, -2.12), s=0.5, ry=0.4))                    # sutun dibinde moloz
        A(C_('broken_block'), trs((-2.3, 0, -2.9), s=0.62, ry=0.9))
    A(K_('torch_mounted'), trs((-1.25, 2.05, -4.0), s=1.25))                          # mesale
    A(K_('banner_patternA_red'), trs((3.3, 0.25, -3.5), s=0.9))                     # sancak (pilastir saginda)
    # --- SUTUN (KayKit pillar + oyma kaide/baslik; 4 m'e sigmasi icin dikey 0.72)
    cx, cz = 0.95, -3.35
    if carved:
        A(C_('column_plinth'), trs((cx, 0, cz), s=(0.86, 0.8, 0.86)))
    A(K_('pillar'), trs((cx, 0.55, cz), s=(1, 0.72, 1)))
    if carved:
        A(C_('column_capital'), trs((cx, 0.55 + 4 * 0.72, cz), s=(0.9, 0.9, 0.9)))
    # --- SAG DUVAR x=4.5 (ic yuz x=4.0), ry=-pi/2: sivri gecis + koridor
    A(K_('wall_pillar'), trs((4.5, 0, 2.0), ry=-math.pi / 2))
    if carved:
        A(C_('arch_pointed_gothic'), trs((4.5, 0, -2.0), ry=-math.pi / 2))
    else:
        A(K_('wall_doorway'), trs((4.5, 0, -2.0), ry=-math.pi / 2))
    A(K_('wall'), trs((9.9, 0, -2.0), ry=-math.pi / 2), tint=(0.6, 0.6, 0.7))        # koridor ucu (karanlik)
    A(K_('wall_pillar'), trs((6.5, 0, -4.5), ry=0.0), tint=(0.7, 0.7, 0.8))
    A(K_('wall_pillar'), trs((6.5, 0, 0.5), ry=math.pi), tint=(0.7, 0.7, 0.8))
    # --- SOL DUVAR x=-4.5 (ic yuz x=-4.0)
    A(K_('wall'), trs((-4.5, 0, -2.0), ry=math.pi / 2), tint=(0.95, 0.95, 0.98))
    A(K_('wall'), trs((-4.5, 0, 2.0), ry=math.pi / 2), tint=(0.95, 0.95, 0.98))
    # --- PROP: ficilar (mesale alti), sandik (nis alti), heykel kaidesi + kirik blok (sag on)
    A(K_('barrel_large'), trs((-0.75, 0, -3.42), s=0.86, ry=0.2))
    A(K_('barrel_small'), trs((-1.42, 0, -2.78), s=0.95, ry=0.5))
    A(K_('chest'), trs((-3.0, 0, -3.42), ry=0.18, s=0.88))
    if carved:
        A(C_('statue_plinth'), trs((3.15, 0, 0.75), ry=-math.pi / 2))
        A(C_('broken_block'), trs((3.15, 1.5, 0.75), ry=0.5, s=0.72))
    return S


def room():
    W, H = 1280, 720
    eye, tgt = (-1.55, 1.72, 2.9), (0.55, 2.05, -3.0)
    sc = room_scene(TEX_T, carved=True)
    im = render(sc, eye, tgt, W=W, H=H, fov=56, light=room_light(True), bg=(11, 10, 15))
    out = os.path.join(GEO, 'sample_room_corner.png')
    im.save(out, optimize=True)
    st = luma_stats(im)
    print('AFTER ', out, 'med %.1f p90 %.1f dark %.1f%% sat %.2f' % (st['med'], st['p90'], st['dark'], st['sat']))
    sc0 = [s for s in room_scene(TEX_O, carved=False) if 'carved/' not in s['obj']]
    im0 = render(sc0, eye, tgt, W=W, H=H, fov=56, light=room_light(False), bg=(11, 10, 15))
    out0 = os.path.join(GEO, 'sample_room_corner_before.png')
    im0.save(out0, optimize=True)
    st0 = luma_stats(im0)
    print('BEFORE', out0, 'med %.1f p90 %.1f dark %.1f%% sat %.2f' % (st0['med'], st0['p90'], st0['dark'], st0['sat']))
    cmp_im = Image.new('RGB', (W, H // 2), (10, 9, 13))
    cmp_im.paste(im0.resize((W // 2, H // 2), Image.LANCZOS), (0, 0)); cmp_im.paste(im.resize((W // 2, H // 2), Image.LANCZOS), (W // 2, 0))
    cmp_im.save(os.path.join(GEO, 'sample_room_corner_before_after.png'), optimize=True)


if __name__ == '__main__':
    what = sys.argv[1] if len(sys.argv) > 1 else 'all'
    if what in ('sheet', 'all'): sheet()
    if what in ('carved', 'all'): carved()
    if what in ('room', 'all'): room()
