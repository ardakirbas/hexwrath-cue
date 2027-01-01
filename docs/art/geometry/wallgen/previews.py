#!/usr/bin/env python3
"""Duvar 2.0 onizlemeleri: sample_wall_v2.png (3 bolme + heykel + giydirme), wall_v2_vs_kaykit.png
(KayKit temali duvar vs Duvar 2.0, ayni isik/kamera), preview_statues.png (heykel sinifi kontakt sayfasi).
Kullanim: python3 previews.py [sample|vs|statues|hepsi]
"""
import os, sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE); sys.path.insert(0, os.path.join(HERE, '..', 'tools'))
from render_obj import render, luma_stats, trs  # noqa


def stats_nobg(im, bg=(13, 12, 17)):
    a = np.asarray(im.convert('RGB')).astype(int)
    m = (np.abs(a - np.array(bg)).sum(2) > 6)
    st = luma_stats(im)
    if m.sum() == 0: return st
    Y = 0.2126 * a[..., 0] + 0.7152 * a[..., 1] + 0.0722 * a[..., 2]
    mx = a.max(2); mn = a.min(2); S = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1), 0)
    return dict(med=float(np.median(Y[m])), p90=float(np.percentile(Y[m], 90)), dark=float((Y[m] < 12).mean() * 100), sat=float(S[m].mean()), cov=float(m.mean()))


OUT = os.path.join(HERE, 'out')
KAY = os.path.join(HERE, '..', 'kaykit')
FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'

# bizim isik: sicak anahtar #FFDBBD, soguk dolgu #6679C7, iki mesale noktasi (sicak #FF9E52)
LIGHT = dict(
    ambient=(0.105, 0.10, 0.135),
    dir_dir=(-0.35, -0.75, -0.55), dir_col=(1.0, 0.86, 0.74), dir_int=1.0,
    fill_dir=(0.5, -0.3, -0.6), fill_col=(0.40, 0.48, 0.78), fill_int=0.42,
    points=[((-1.6, 2.6, 1.8), (1.0, 0.58, 0.30), 2.4, 7.0), ((2.2, 3.4, 1.6), (1.0, 0.62, 0.34), 1.6, 6.0)],
    fog_col=(0.06, 0.055, 0.08), fog_d=0.012, exposure=1.0,
)


def _tex(name):
    return Image.open(os.path.join(OUT, name)).convert('RGB')


def label(im, txt, xy=(12, 10), size=17, fill=(232, 222, 204)):
    d = ImageDraw.Draw(im)
    f = ImageFont.truetype(FONT, size)
    w = d.textlength(txt, font=f)
    d.rectangle([xy[0] - 6, xy[1] - 4, xy[0] + w + 6, xy[1] + size + 5], fill=(12, 11, 16))
    d.text(xy, txt, font=f, fill=fill)
    return im


def sample():
    tex = _tex('wall_atlas_v2.png')
    sc = [dict(obj=os.path.join(OUT, 'bay_niche_s0.obj'), M=trs((-4.0, 0, -0.6)), tex=tex),
          dict(obj=os.path.join(OUT, 'bay_window_s0.obj'), M=trs((0.0, 0, 0.0)), tex=tex),
          dict(obj=os.path.join(OUT, 'bay_broken_s0.obj'), M=trs((4.0, 0, -0.6)), tex=tex)]
    # onde: heykel sinifi + giydirme
    sc += [
        dict(obj=os.path.join(OUT, 'statue_sphinx.obj'), M=trs((-2.6, 0, 2.6), ry=0.25, s=1.0), tex=tex),
        dict(obj=os.path.join(OUT, 'statue_knight.obj'), M=trs((-0.9, 0, 2.2), ry=-0.15, s=1.0), tex=tex),
        dict(obj=os.path.join(OUT, 'sarcophagus.obj'), M=trs((1.4, 0, 2.9), ry=-0.2, s=0.9), tex=tex),
        dict(obj=os.path.join(OUT, 'censer.obj'), M=trs((0.4, 1.2, 2.0), s=0.9), tex=tex),
        dict(obj=os.path.join(OUT, 'skull_pile.obj'), M=trs((3.0, 0, 2.4), ry=0.3, s=1.0), tex=tex),
        dict(obj=os.path.join(OUT, 'banner_pole.obj'), M=trs((2.4, 0, 1.5), ry=-0.1, s=1.0), tex=tex),
        dict(obj=os.path.join(OUT, 'broken_capital.obj'), M=trs((-3.6, 0, 2.2), ry=0.5, s=1.1), tex=tex),
        dict(obj=os.path.join(OUT, 'corbel.obj'), M=trs((4.9, 3.9, 0.4), s=1.0), tex=tex),
        dict(obj=os.path.join(OUT, 'gargoyle.obj'), M=trs((4.2, 3.05, 1.3), ry=-0.3, s=1.0), tex=tex),
        dict(obj=os.path.join(OUT, 'medallion.obj'), M=trs((0.0, 7.2, 0.25), s=1.0), tex=tex),
    ]
    im = render(sc, (0.9, 4.4, 12.6), (0.2, 4.35, 0.0), W=1280, H=720, fov=56, light=LIGHT, bg=(13, 12, 17))
    label(im, 'DUVAR 2.0  -  niche / window / broken + heykel sinifi + giydirme', (14, 12), 18)
    p = os.path.join(HERE, 'sample_wall_v2.png'); im.save(p)
    print('sample_wall_v2.png', stats_nobg(im), os.path.getsize(p) // 1024, 'KB')


def vs():
    tex = _tex('wall_atlas_v2.png')
    ktex = Image.open(os.path.join(HERE, '..', 'kaykit_atlas_themed.png')).convert('RGB')
    sc = []
    # sol: KayKit 4 m duvar x2 kat (8 m) + pilastirli duvar; sag: Duvar 2.0 niche_s0 (9.5 m)
    for k in range(2):
        sc.append(dict(obj=os.path.join(KAY, 'wall.obj'), M=trs((-3.4, k * 4.0, -1.2)), tex=ktex, tint=(0.86, 0.88, 0.94)))
        sc.append(dict(obj=os.path.join(KAY, 'wall_pillar.obj'), M=trs((0.6, k * 4.0, -1.2)), tex=ktex, tint=(0.86, 0.88, 0.94)))
    sc.append(dict(obj=os.path.join(OUT, 'bay_niche_s0.obj'), M=trs((3.7, 0, -0.8), s=0.842), tex=tex))
    # zemin (koyu duzlem)
    z = os.path.join(OUT, '_floor.obj')
    if not os.path.exists(z):
        open(z, 'w').write('v -9 0 -3\nv 9 0 -3\nv 9 0 4\nv -9 0 4\nvt 0 0\nvt 1 0\nvt 1 1\nvt 0 1\nvn 0 1 0\nf 1/1/1 2/2/1 3/3/1 4/4/1\n')
    sc.append(dict(obj=z, M=np.eye(4), tex=None, tint=(0.07, 0.075, 0.095), no_vc=True))
    im = render(sc, (-0.2, 4.4, 14.0), (-0.2, 4.0, 0.0), W=1280, H=720, fov=55, light=LIGHT, bg=(13, 12, 17))
    label(im, 'KayKit Duvar (temali atlas, 2 kat = 8 m)', (14, 12), 18)
    label(im, 'Duvar 2.0  niche_s0 (8 m icin x0,84)', (700, 12), 18)
    d = ImageDraw.Draw(im); d.line([(640, 0), (640, 720)], fill=(60, 56, 50), width=2)
    p = os.path.join(HERE, 'wall_v2_vs_kaykit.png'); im.save(p)
    print('wall_v2_vs_kaykit.png', stats_nobg(im), os.path.getsize(p) // 1024, 'KB')


def statues():
    tex = _tex('wall_atlas_v2.png')
    L = dict(ambient=(0.20, 0.19, 0.22), dir_int=1.25, fill_int=0.5, fog_d=0.0)
    names = ['statue_saint', 'statue_angel', 'statue_sphinx', 'statue_king', 'statue_knight', 'gargoyle', 'corbel', 'medallion',
             'chained_lantern', 'banner_pole', 'tombstone', 'sarcophagus', 'broken_capital', 'thorn_ivy_wall', 'skull_pile', 'censer']
    W, H = 300, 320; cols = 6; rows = 3
    sheet = Image.new('RGB', (W * cols, H * rows), (16, 15, 20)); d = ImageDraw.Draw(sheet); f = ImageFont.truetype(FONT, 15)
    from render_obj import load_obj_col
    for i, n in enumerate(names):
        r, c = divmod(i, cols)
        p = os.path.join(OUT, n + '.obj')
        pp, uv, cc = load_obj_col(p); v = pp.reshape(-1, 3); mn = v.min(0); mx = v.max(0); ctr = (mn + mx) / 2; R = np.linalg.norm(mx - mn) / 2
        im = render([dict(obj=p, M=np.eye(4), tex=tex, two_sided=False)], (ctr[0] + R * 0.9, ctr[1] + R * 0.35, ctr[2] + R * 2.6), ctr, W=W, H=H - 22, fov=34, light=L, bg=(17, 16, 22))
        sheet.paste(im, (c * W, r * H)); d.text((c * W + 8, r * H + H - 22), n, font=f, fill=(230, 220, 200))
    p = os.path.join(HERE, 'preview_statues.png'); sheet.save(p)
    print('preview_statues.png', os.path.getsize(p) // 1024, 'KB')


def v3():
    """sample_wall_v3.png: hero varyanti x 3 seed yan yana (bizim isik) + 2.0 kiyas seridi."""
    tex = _tex('wall_atlas_v2.png')
    O3 = os.path.join(HERE, 'out_v3')
    names = ['bay3_hero_s0.obj', 'bay3_hero_s1.obj', 'bay3_hero_s2.obj']
    W, H = 520, 800
    sheet = Image.new('RGB', (W * 3, H), (13, 12, 17))
    L = dict(LIGHT); L['fog_d'] = 0.0
    for i, n in enumerate(names):
        sc = [dict(obj=os.path.join(O3, n), M=np.eye(4), tex=tex)]
        im = render(sc, (0.5, 4.7, 11.4), (0.0, 4.7, 0.0), W=W, H=H, fov=56, light=L, bg=(13, 12, 17))
        label(im, 'Duvar 3.0  hero  seed %d' % i, (12, 10), 16)
        sheet.paste(im, (i * W, 0))
        print('v3 seed', i, stats_nobg(im))
    p = os.path.join(HERE, 'sample_wall_v3.png'); sheet.save(p)
    print('sample_wall_v3.png', os.path.getsize(p) // 1024, 'KB')


def v3_vs():
    """sample_wall_v3_vs_v2.png: Duvar 2.0 niche_s0 vs Duvar 3.0 hero_s0 ayni isik/kamera."""
    tex = _tex('wall_atlas_v2.png')
    O3 = os.path.join(HERE, 'out_v3')
    W, H = 640, 800
    sheet = Image.new('RGB', (W * 2, H), (13, 12, 17))
    L = dict(LIGHT); L['fog_d'] = 0.0
    for i, (nm, lab) in enumerate([(os.path.join(OUT, 'bay_niche_s0.obj'), 'Duvar 2.0  niche_s0 (duzenli)'), (os.path.join(O3, 'bay3_hero_s0.obj'), 'Duvar 3.0  hero_s0 (duzensiz)')]):
        im = render([dict(obj=nm, M=np.eye(4), tex=tex)], (0.5, 4.7, 11.4), (0.0, 4.7, 0.0), W=W, H=H, fov=56, light=L, bg=(13, 12, 17))
        label(im, lab, (12, 10), 17)
        sheet.paste(im, (i * W, 0))
    p = os.path.join(HERE, 'sample_wall_v3_vs_v2.png'); sheet.save(p)
    print('sample_wall_v3_vs_v2.png', os.path.getsize(p) // 1024, 'KB')



def v3_all():
    """sample_wall_v3_all.png: 9 varyant x 3 seed (9,5 m) + 4 m serit; sample_wall_v3_4m.png: 27 x 4 m."""
    tex = _tex('wall_atlas_v2.png')
    O3 = os.path.join(HERE, 'out_v3')
    V = ['hero', 'plain', 'pilastered', 'niche', 'window', 'portal', 'broken', 'arcade', 'corner']
    L = dict(LIGHT); L['fog_d'] = 0.0
    W, H = 300, 450
    sheet = Image.new('RGB', (W * 6, H * 5), (13, 12, 17))
    for i, v in enumerate(V):
        for s in range(3):
            n = os.path.join(O3, 'bay3_%s_s%d.obj' % (v, s))
            eye, tgt = ((6.5, 4.9, 9.0), (-0.2, 4.7, 0.2)) if v == 'corner' else ((0.5, 4.7, 11.4), (0.0, 4.7, 0.0))
            im = render([dict(obj=n, M=np.eye(4), tex=tex, two_sided=False)], eye, tgt, W=W, H=H, fov=56, light=L, bg=(13, 12, 17))
            label(im, '%s  seed %d' % (v, s), (6, 6), 13)
            k = i * 3 + s
            sheet.paste(im, ((k % 6) * W, (k // 6) * H))
    p = os.path.join(HERE, 'sample_wall_v3_all.png'); sheet.save(p)
    print('sample_wall_v3_all.png', os.path.getsize(p) // 1024, 'KB')
    sh2 = Image.new('RGB', (W * 6, H * 5), (13, 12, 17))
    for i, v in enumerate(V):
        for s in range(3):
            n = os.path.join(O3, 'bay3_%s_s%d_4m.obj' % (v, s))
            eye, tgt = ((3.6, 2.6, 5.2), (-0.2, 2.0, 0.2)) if v == 'corner' else ((0.5, 2.0, 5.7), (0.0, 2.0, 0.0))
            im = render([dict(obj=n, M=np.eye(4), tex=tex, two_sided=False)], eye, tgt, W=W, H=H, fov=56, light=L, bg=(13, 12, 17))
            label(im, '%s 4m  seed %d' % (v, s), (6, 6), 13)
            k = i * 3 + s
            sh2.paste(im, ((k % 6) * W, (k // 6) * H))
    p = os.path.join(HERE, 'sample_wall_v3_4m.png'); sh2.save(p)
    print('sample_wall_v3_4m.png', os.path.getsize(p) // 1024, 'KB')


def props():
    """sample_props_v3.png: PropsV3 prop/heykel cesidi (15 parca, atlas wall_atlas_v2, heykel isigi)."""
    tex = _tex('wall_atlas_v2.png')
    OP = os.path.join(HERE, 'out_props')
    L = dict(ambient=(0.20, 0.19, 0.22), dir_int=1.25, fill_int=0.5, fog_d=0.0)
    L['points'] = LIGHT['points']
    names = ['banner_tatter', 'banner_rune', 'cage_hanging', 'brazier_stand', 'brazier_bowl',
             'sarcophagus_cracked', 'sarcophagus_open', 'column_broken', 'column_stump', 'colonnade_broken',
             'ice_cluster', 'ice_wall', 'root_curtain', 'root_wall', 'root_mound']
    W, H = 360, 330; cols = 5; rows = 3
    sheet = Image.new('RGB', (W * cols, H * rows), (16, 15, 20)); d = ImageDraw.Draw(sheet); f = ImageFont.truetype(FONT, 14)
    from render_obj import load_obj_col
    for i, n in enumerate(names):
        r, c = divmod(i, cols)
        p = os.path.join(OP, n + '.obj')
        pp, uv, cc = load_obj_col(p); v = pp.reshape(-1, 3); mn = v.min(0); mx = v.max(0); ctr = (mn + mx) / 2; R = np.linalg.norm(mx - mn) / 2
        im = render([dict(obj=p, M=np.eye(4), tex=tex, two_sided=False)], (ctr[0] + R * 0.85, ctr[1] + R * 0.30, ctr[2] + R * 2.55), ctr, W=W, H=H - 22, fov=36, light=L, bg=(17, 16, 22))
        sheet.paste(im, (c * W, r * H)); d.text((c * W + 8, r * H + H - 22), n, font=f, fill=(230, 220, 200))
    p = os.path.join(HERE, 'sample_props_v3.png'); sheet.save(p)
    print('sample_props_v3.png', os.path.getsize(p) // 1024, 'KB')


def tiles():
    """sample_tiles_v3.png: zemin/tavan dosemeleri + tonoz/kiris seti: ustte 8 kare, altta yeni parcalardan kurulmus oda."""
    tex = _tex('wall_atlas_v2.png')
    OP = os.path.join(HERE, 'out_props'); O3 = os.path.join(HERE, 'out_v3')
    L = dict(LIGHT); L['fog_d'] = 0.0
    W, H = 320, 290
    grid = ['tile_floor_slab_a', 'tile_floor_slab_b', 'tile_floor_slab_c', 'tile_floor_broken',
            'tile_floor_moss', 'tile_floor_tomb', 'tile_ceiling_coffer_a', 'tile_ceiling_plain']
    sheet = Image.new('RGB', (1280, H * 2 + 720), (13, 12, 17)); d = ImageDraw.Draw(sheet); f = ImageFont.truetype(FONT, 14)
    for i, n in enumerate(grid):
        r, c = divmod(i, 4)
        eye, tgt = ((3.2, 4.4, 5.0), (0, 0, 0)) if n.startswith('tile_floor') else ((3.0, -4.2, 4.6), (0, 0, 0))
        im = render([dict(obj=os.path.join(OP, n + '.obj'), M=np.eye(4), tex=tex, two_sided=False)], eye, tgt, W=W, H=H - 22, fov=48, light=L, bg=(13, 12, 17))
        sheet.paste(im, (c * W, r * H)); d.text((c * W + 8, r * H + H - 22), n, font=f, fill=(230, 220, 200))
    # oda: 2x2 zemin (4x4 m kare), arka duvar Duvar 3.0 hero (4.5 m'ye olcekli), 2 kaset tavan, 2 tonoz kaburgasi (sy=2), kirisler, prop'lar
    sc = []
    for ix, fx in enumerate((-2, 2)):
        for iz, fz in enumerate((-2, 2)):
            n = [['tile_floor_slab_a', 'tile_floor_slab_c'], ['tile_floor_slab_b', 'tile_floor_tomb']][iz][ix]
            sc.append(dict(obj=os.path.join(OP, n + '.obj'), M=trs((fx, 0, fz)), tex=tex))
    for ix, fx in enumerate((-2, 2)):
        for iz, fz in enumerate((-2, 2)):
            sc.append(dict(obj=os.path.join(OP, ('tile_ceiling_coffer_a' if (ix + iz) % 2 else 'tile_ceiling_coffer_b') + '.obj'), M=trs((fx, 4.75, fz)), tex=tex))
    sc.append(dict(obj=os.path.join(O3, 'bay3_hero_s0.obj'), M=trs((0, 0, -4.15), s=0.5), tex=tex))
    for z in (-2.9, 1.3):
        sc.append(dict(obj=os.path.join(OP, 'vault_rib.obj'), M=trs((0, 0, z), s=(1.0, 2.0, 1.0)), tex=tex))
    sc.append(dict(obj=os.path.join(OP, 'beam_stone_4m.obj'), M=trs((0, 4.62, -0.8)), tex=tex))
    sc.append(dict(obj=os.path.join(OP, 'beam_timber_4m.obj'), M=trs((0, 4.58, 2.6)), tex=tex))
    sc += [
        dict(obj=os.path.join(OP, 'brazier_stand.obj'), M=trs((-3.2, 0, -2.9), ry=0.4), tex=tex),
        dict(obj=os.path.join(OP, 'brazier_bowl.obj'), M=trs((3.1, 0, 1.4), ry=-0.3), tex=tex),
        dict(obj=os.path.join(OP, 'colonnade_broken.obj'), M=trs((3.4, 0, -3.6), ry=-0.15), tex=tex),
        dict(obj=os.path.join(OP, 'sarcophagus_open.obj'), M=trs((-2.6, 0, -3.5), ry=0.2), tex=tex),
        dict(obj=os.path.join(OP, 'banner_rune.obj'), M=trs((-1.05, 2.0, -3.75)), tex=tex),
        dict(obj=os.path.join(OP, 'cage_hanging.obj'), M=trs((1.2, 4.6, -1.6)), tex=tex),
        dict(obj=os.path.join(OP, 'column_stump.obj'), M=trs((-3.6, 0, 0.4), ry=0.6), tex=tex),
    ]
    im = render(sc, (0.4, 2.6, 8.4), (0.0, 2.15, -2.0), W=1280, H=720, fov=58, light=LIGHT, bg=(13, 12, 17))
    label(im, 'PropsV3 seti: zemin dosemesi + kaset tavan + tonoz kaburgasi (sy 2) + kirisler + yeni proplar', (14, 12), 17)
    sheet.paste(im, (0, H * 2))
    p = os.path.join(HERE, 'sample_tiles_v3.png'); sheet.save(p)
    print('sample_tiles_v3.png', os.path.getsize(p) // 1024, 'KB', stats_nobg(im))


def _hero_light():
    L = dict(ambient=(0.20, 0.19, 0.22), dir_int=1.25, fill_int=0.5, fog_d=0.0)
    L['points'] = LIGHT['points']
    return L


def propsb():
    """sample_props_v3b.png: 11 yeni prop (PropsV3b) tek yuzlu render (culling acik -> dis normaller dogrulanir)."""
    tex = _tex('wall_atlas_v2.png'); OP = os.path.join(HERE, 'out_props')
    L = _hero_light()
    from render_obj import load_obj_col
    items = [('torch_wall', 0.35, 0.15), ('torch_stand', 0.45, 0.12), ('weapon_rack', 0.22, 0.10), ('stairs_broken', 0.62, 0.22),
             ('window_frame', 0.25, 0.08), ('altar_ornate', 0.48, 0.14), ('pedestal_carved', 0.5, 0.2), ('capital_cracked', 0.55, 0.2),
             ('gate_iron', 0.22, 0.08), ('chain_swag', 0.12, 0.10), ('shield_trophy', 0.26, 0.10)]
    W, H = 380, 380; cols = 4; rows = 3
    sheet = Image.new('RGB', (W * cols, H * rows), (16, 15, 20)); d = ImageDraw.Draw(sheet); f = ImageFont.truetype(FONT, 14)
    for i, (n, yaw, pitch) in enumerate(items):
        r, c = divmod(i, cols); p = os.path.join(OP, n + '.obj')
        pp, uv, cc = load_obj_col(p); v = pp.reshape(-1, 3); mn = v.min(0); mx = v.max(0); ctr = (mn + mx) / 2; R = np.linalg.norm(mx - mn) / 2
        ca, sa = math.cos(yaw), math.sin(yaw)
        eye = ctr + np.array([sa * R * 2.3, pitch * R * 2.0, ca * R * 2.3])
        im = render([dict(obj=p, M=np.eye(4), tex=tex, two_sided=False)], eye, ctr, W=W, H=H - 22, fov=36, light=L, bg=(17, 16, 22))
        sheet.paste(im, (c * W, r * H)); d.text((c * W + 8, r * H + H - 22), n, font=f, fill=(230, 220, 200))
    p = os.path.join(HERE, 'sample_props_v3b.png'); sheet.save(p)
    print('sample_props_v3b.png', os.path.getsize(p) // 1024, 'KB')


def statues_v2():
    """sample_statues_v2.png: 4 yenilenen heykel (ust: eski, alt: v2) — ayni isik/kamera, tek yuzlu render."""
    tex = _tex('wall_atlas_v2.png'); OP = os.path.join(HERE, 'out_props'); OUTD = os.path.join(HERE, 'out')
    L = _hero_light()
    from render_obj import load_obj_col
    names = [('statue_sphinx', 'statue_sphinx_v2'), ('statue_knight', 'statue_knight_v2'),
             ('statue_king', 'statue_king_v2'), ('statue_angel', 'statue_angel_v2')]
    W, H = 400, 480
    sheet = Image.new('RGB', (W * 4, H * 2), (16, 15, 20)); d = ImageDraw.Draw(sheet); f = ImageFont.truetype(FONT, 14)
    for row in range(2):
        for i, (old, new) in enumerate(names):
            n = os.path.join(OUTD if row == 0 else OP, (old if row == 0 else new) + '.obj')
            pp, uv, cc = load_obj_col(n); v = pp.reshape(-1, 3); mn = v.min(0); mx = v.max(0); ctr = (mn + mx) / 2; R = np.linalg.norm(mx - mn) / 2
            yaw = 0.38
            eye = ctr + np.array([math.sin(yaw) * R * 2.15, 0.16 * R * 2.0, math.cos(yaw) * R * 2.15])
            im = render([dict(obj=n, M=np.eye(4), tex=tex, two_sided=False)], eye, ctr, W=W, H=H - 22, fov=36, light=L, bg=(17, 16, 22))
            sheet.paste(im, (i * W, row * H)); d.text((i * W + 8, row * H + H - 22), ('eski  ' if row == 0 else 'v2  ') + old, font=f, fill=(230, 220, 200))
    p = os.path.join(HERE, 'sample_statues_v2.png'); sheet.save(p)
    print('sample_statues_v2.png', os.path.getsize(p) // 1024, 'KB')


def biomes():
    """sample_biomes_v3.png: ayni parcalar 4 atlasla (orijinal / ice / ash / acid) — biyom materyali tek adimla _BaseMap degisir."""
    OP = os.path.join(HERE, 'out_props')
    atlases = [('orijinal', os.path.join(HERE, 'out', 'wall_atlas_v2.png')), ('ice', os.path.join(OP, 'wall_atlas_v2_ice.png')),
               ('ash', os.path.join(OP, 'wall_atlas_v2_ash.png')), ('acid', os.path.join(OP, 'wall_atlas_v2_acid.png'))]
    L = dict(LIGHT); L['fog_d'] = 0.0
    from render_obj import load_obj_col
    W, H = 420, 380
    sheet = Image.new('RGB', (W * 4, H * 4), (16, 15, 20)); d = ImageDraw.Draw(sheet); f = ImageFont.truetype(FONT, 14)
    # satir 0: atlas kucuk onizleme; 1-3: parca gruplari
    for j, (nm, fn) in enumerate(atlases):
        t = Image.open(fn).convert('RGB').resize((H - 30, H - 30), Image.LANCZOS)
        sheet.paste(t, (j * W + 10, 24)); d.text((j * W + 8, 4), 'atlas  ' + nm, font=f, fill=(230, 220, 200))
    rows = [('zemin + buz', [('tile_floor_slab_a', (3.2, 4.2, 5.0), (0, 0, 0)), ('ice_cluster', None, None)]),
            ('kök + duvar', [('root_wall', None, None), ('column_broken', None, None)]),
            ('prop', [('brazier_stand', None, None), ('sarcophagus_cracked', None, None)])]
    for j, (nm, fn) in enumerate(atlases):
        tex = Image.open(fn).convert('RGB')
        for r, (lab, parts) in enumerate(rows):
            for k, (pn, eye, tgt) in enumerate(parts):
                p = os.path.join(OP, pn + '.obj'); pp, uv, cc = load_obj_col(p)
                if eye is None:
                    v = pp.reshape(-1, 3); mn = v.min(0); mx = v.max(0); ctr = (mn + mx) / 2; R = np.linalg.norm(mx - mn) / 2
                    eye = tuple(ctr + np.array([0.85 * R, 0.34 * R, 2.4 * R])); tgt = tuple(ctr)
                im = render([dict(obj=p, M=np.eye(4), tex=tex, two_sided=False)], eye, tgt, W=W // 2, H=H - 26, fov=40, light=L, bg=(17, 16, 22))
                sheet.paste(im, (j * W + k * (W // 2), (r + 1) * H))
                d.text((j * W + k * (W // 2) + 6, (r + 1) * H + H - 22), nm + ' · ' + pn.replace('sarcophagus_cracked', 'sarcophagus').replace('tile_floor_', '').replace('brazier_stand', 'brazier'), font=f, fill=(230, 220, 200))
    p = os.path.join(HERE, 'sample_biomes_v3.png'); sheet.save(p)
    print('sample_biomes_v3.png', os.path.getsize(p) // 1024, 'KB')


# ---------------------------------------------------------------- tonoz kemeri (V-02: voussoir kiti)
# C# GeometryKit.VaultArch / props_v3.py sablonlari ile ayni sabitler ve ayni yay geometrisi.
V_BETA0 = math.radians(5.0); V_TAN0 = math.tan(V_BETA0); V_GAP = 0.02; V_LEN = 1.9; V_EMBED = 0.10
V_SPRING = 0.58      # impost yuksekligi 0.52 + 0.06 gomme (GeometryKit.cs VaultSpring)


def vault_params(span, ceil):
    """Iki merkezli sivri yay + voussoir dizilimi (GeometryKit.cs VaultArch ile birebir).
    Kemer ayagi impost tepesinde baslar: spring = (0.52 + 0.06) * sy (impost 0.52 yuksek + 0.06 gomme)."""
    rise = max(ceil - 0.55, 0.5); sy = 1.8
    c = R = tha = dth = sx = 0.0; n = 14; spring = 0.0
    for _ in range(6):
        c = (rise * rise - span * span * 0.25) / span
        R = span * 0.5 + c
        tha = math.atan2(rise, c)
        arc = 2 * R * tha
        n = int(max(12, min(16, 2 * round((arc / V_LEN - 2) / 2))))
        dth = 2 * tha / (n + 2)
        dthb = dth * (1 - V_GAP)
        sx = 2 * R * math.sin(dthb * 0.5)
        sy = sx * V_TAN0 / math.tan(dthb * 0.5)
        spring = V_SPRING * sy
        rise = (ceil + V_EMBED - 0.36 * sy) - spring
    return dict(rise=rise, spring=spring, apex=spring + rise, c=c, R=R, tha=tha, n=n, dth=dth, sx=sx, sy=sy)


def vault_items(tex, tint, span, ceil, cx, z, seed=0, kit='new'):
    """Kemer parcalarini sahne ogeleri olarak dondurur (kit='old': eski tek parca kaburga)."""
    OP = os.path.join(HERE, 'out_props')
    if kit == 'old':
        syo = ceil / 2.41
        return [dict(obj=os.path.join(OP, 'vault_rib.obj'), M=trs((cx, 0, z), s=(span / 4.0, syo, 1.0)), tex=tex, tint=tint, no_vc=True),
                dict(obj=os.path.join(OP, 'vault_keystone.obj'), M=trs((cx, ceil - 0.02, z)), tex=tex, tint=tint, no_vc=True)]
    p = vault_params(span, ceil)
    c, R, tha, n, dth, sx, sy, spring = p['c'], p['R'], p['tha'], p['n'], p['dth'], p['sx'], p['sy'], p['spring']
    j0 = n // 2
    sc = (sx, sy, sx)
    def pt(u):
        if u <= tha:
            return (c - R * math.cos(u), R * math.sin(u))
        th = 2 * tha - u
        return (-c + R * math.cos(th), R * math.sin(th))
    out = []
    for j in range(n + 2):
        u = (j + 0.5) * dth
        px, py = pt(u)
        ax, ay = pt(u + 0.004); bx, by = pt(u - 0.004)
        ang = math.atan2(ay - by, ax - bx)
        iskey = j == j0 or j == j0 + 1
        v = ((j0 + seed) % 3) if iskey else ((j + seed) % 2)
        if not iskey and (j * 7 + seed * 3) % 11 == 0:
            v = 2
        nm = ('vault_keystone_' if iskey else 'vault_voussoir_') + 'abc'[v] + '.obj'
        out.append(dict(obj=os.path.join(OP, nm), M=trs((cx + px, spring + py, z), rz=ang, s=sc), tex=tex, tint=tint, no_vc=True))
    ap = pt(tha)
    out.append(dict(obj=os.path.join(OP, 'vault_boss.obj'), M=trs((cx + ap[0], spring + ap[1], z), s=sc), tex=tex, tint=tint, no_vc=True))
    for sg in (-1, 1):
        out.append(dict(obj=os.path.join(OP, 'vault_impost.obj'), M=trs((cx + sg * span * 0.5, spring - 0.52 * sy, z), s=sc), tex=tex, tint=tint, no_vc=True))
    return out


def vault():
    """sample_vault_v2.png: V-02 voussoir kemeri — tepe yakin, ayak yakin, oyun ici eski/yeni kiyas (Kit_Vault tinti)."""
    tex = _tex('wall_atlas_v2.png'); OP = os.path.join(HERE, 'out_props')
    TINT = (0.70, 0.6916, 0.6958)          # ApplyTheme tema 0: Lerp(white, tone, 0.12) * Bright[Vault] (0.70)
    CEIL_T = (0.978, 1.061, 1.134)         # CeilBay = ceilC * 1.04 (tema 0)
    FLOOR_T = (0.979, 1.006, 1.041)        # FloorBay (tema 0, soguk)
    span, ceil = 10.0, 9.7                 # Kare odasi kemer acikligi / tavan
    p = vault_params(span, ceil)
    W, H = 1280, 1010
    sheet = Image.new('RGB', (W, H), (13, 12, 17)); d = ImageDraw.Draw(sheet); f = ImageFont.truetype(FONT, 15)
    # 1) tepe yakin (alt/yan): kilit taslari + rozet + voussoir derzleri
    sc = vault_items(tex, TINT, span, ceil, 0.0, 0.0)
    im = render(sc, (2.4, p['apex'] - 3.6, 3.4), (0.0, p['apex'] + 0.15, 0.0), W=640, H=420, fov=52, light=LIGHT, bg=(13, 12, 17))
    label(im, 'tepe: 2 yarim kilit + rozet (voussoir derzleri)', (10, 8), 15)
    sheet.paste(im, (0, 0))
    # 2) ayak yakin: impost + alt voussoirler
    im = render(sc, (-0.6, 1.5, 5.6), (-4.5, 2.1, 0.0), W=640, H=420, fov=58, light=LIGHT, bg=(13, 12, 17))
    label(im, 'ayak: impost + alt voussoirler (derz dili koyu harç)', (10, 8), 15)
    sheet.paste(im, (640, 0))
    # 3-4) oyun ici: tavan/duvar/zemin dokusuyla eski vs yeni (goz 1,7 m)
    def room(kit):
        s2 = []
        for ix, fx in enumerate((-4, 0, 4)):
            for iz, fz in enumerate((-2, 2)):
                s2.append(dict(obj=os.path.join(OP, ('tile_ceiling_coffer_a' if (ix + iz) % 2 else 'tile_ceiling_coffer_b') + '.obj'),
                               M=trs((fx, ceil, fz)), tex=tex, tint=CEIL_T, no_vc=True))
                s2.append(dict(obj=os.path.join(OP, 'tile_floor_slab_a.obj'), M=trs((fx, 0, fz)), tex=tex, tint=FLOOR_T, no_vc=True))
        for z in (-4.0, 0.0):
            s2 += vault_items(tex, TINT, span, ceil, 0.0, z, kit=kit)
        return s2
    eye, tgt = (0.0, 1.7, 8.2), (0.0, 6.4, -2.0)
    # ic mekan isigi: yonlu gunes/moon isigi 0.30 (kapali odada tavanin asil isigi alt seviye isiklari)
    LR = dict(LIGHT); LR['dir_int'] = 0.30
    im = render(room('old'), eye, tgt, W=640, H=590, fov=62, light=LR, bg=(13, 12, 17))
    label(im, 'ESKI: p3_vault_rib (sy 4,0) + keystone — bej boynuz', (10, 8), 15)
    sheet.paste(im, (0, 420))
    im = render(room('new'), eye, tgt, W=640, H=590, fov=62, light=LR, bg=(13, 12, 17))
    label(im, 'YENI: voussoir kemer (%d blok + 2 yarim kilit + rozet + 2 impost)' % p['n'], (10, 8), 15)
    sheet.paste(im, (640, 420))
    d.text((8, 420 - 20), 'Kare odasi acikligi 10,0 m / tavan 9,7 m · Kit_Vault tint (0,70, 0,692, 0,696) · ic mekan isigi (yonlu 0.30) · vertex color yok (Unity)',
           font=f, fill=(210, 200, 185))
    pth = os.path.join(HERE, 'sample_vault_v2.png'); sheet.save(pth)
    print('sample_vault_v2.png', os.path.getsize(pth) // 1024, 'KB', 'n=%d dth=%.2f sx=%.2f sy=%.2f' % (p['n'], math.degrees(p['dth']), p['sx'], p['sy']))


if __name__ == '__main__':
    which = sys.argv[1] if len(sys.argv) > 1 else 'hepsi'
    if which in ('sample', 'hepsi'): sample()
    if which in ('vs', 'hepsi'): vs()
    if which in ('statues', 'hepsi'): statues()
    if which in ('v3', 'hepsi'): v3()
    if which in ('v3_vs', 'hepsi'): v3_vs()
    if which in ('v3_all', 'hepsi'): v3_all()
    if which in ('props', 'hepsi'): props()
    if which in ('tiles', 'hepsi'): tiles()
    if which in ('propsb', 'hepsi'): propsb()
    if which in ('statues_v2', 'hepsi'): statues_v2()
    if which in ('biomes', 'hepsi'): biomes()
    if which in ('vault', 'hepsi'): vault()
