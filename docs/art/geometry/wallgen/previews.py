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
        im = render([dict(obj=p, M=np.eye(4), tex=tex)], (ctr[0] + R * 0.9, ctr[1] + R * 0.35, ctr[2] + R * 2.6), ctr, W=W, H=H - 22, fov=34, light=L, bg=(17, 16, 22))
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
            im = render([dict(obj=n, M=np.eye(4), tex=tex)], eye, tgt, W=W, H=H, fov=56, light=L, bg=(13, 12, 17))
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
            im = render([dict(obj=n, M=np.eye(4), tex=tex)], eye, tgt, W=W, H=H, fov=56, light=L, bg=(13, 12, 17))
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
        im = render([dict(obj=p, M=np.eye(4), tex=tex)], (ctr[0] + R * 0.85, ctr[1] + R * 0.30, ctr[2] + R * 2.55), ctr, W=W, H=H - 22, fov=36, light=L, bg=(17, 16, 22))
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
        im = render([dict(obj=os.path.join(OP, n + '.obj'), M=np.eye(4), tex=tex)], eye, tgt, W=W, H=H - 22, fov=48, light=L, bg=(13, 12, 17))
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
