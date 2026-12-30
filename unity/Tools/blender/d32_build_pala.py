#!/usr/bin/env python3
"""Dalga 32 — Blender Python ile kavisli, çok malzemeli Kör Pala mesh'i üretir.

Eksenler (Blender): X = bıçak genişliği, Y = kalınlık, Z = kabzadan uca uzunluk.
FBX'e -Z ileri / Y yukarı ekseniyle aktarılır → Unity'de X genişlik, Y uzunluk, Z kalınlık.
Pivot: kabza ortası (Unity'de HandsModel palayı aynı kök dönüşüyle bağlar).
Malzeme yuvaları: 0 PalaSteel (kararmış gövde), 1 PalaEdge (açık çelik ağız),
                  2 PalaBrass (balçak/pirunç), 3 PalaLeather (kabza sargısı).
Çıktı: unity/Assets/Resources/Hands/Drillimpact/pala_d32.fbx
Kullanım: blender -b --python unity/Tools/blender/d32_build_pala.py
"""
import math
import os
import bpy
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
RES = os.path.join(ROOT, 'Assets', 'Resources', 'Hands', 'Drillimpact')
DST = os.path.join(RES, 'pala_d32.fbx')
MAT_NAMES = ['PalaSteel', 'PalaEdge', 'PalaBrass', 'PalaLeather']

verts, faces, uvs, mats, smooths = [], [], [], [], []


def add_vert(p):
    verts.append(tuple(p))
    return len(verts) - 1


def add_face(idx, uv, mat, smooth=False):
    faces.append(tuple(idx))
    uvs.append([tuple(u) for u in uv])
    mats.append(mat)
    smooths.append(smooth)


def smoothstep(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def add_lathe(center, radii, rings, segs, mat, smooth=True, v_repeat=1.0):
    cx, cy, cz = center
    rx, ry, rz = radii
    loops = []
    for i in range(rings + 1):
        th = math.pi * i / rings
        st, ct = math.sin(th), math.cos(th)
        row = []
        for j in range(segs):
            ph = 2 * math.pi * j / segs
            p = (cx + rx * st * math.cos(ph), cy + ry * st * math.sin(ph), cz + rz * ct)
            row.append(add_vert(p))
        loops.append(row)
    for i in range(rings):
        for j in range(segs):
            j2 = (j + 1) % segs
            a, b, c, d = loops[i][j], loops[i][j2], loops[i + 1][j2], loops[i + 1][j]
            add_face([a, b, c, d], [(j / segs, 1 - i / rings * v_repeat), ((j + 1) / segs, 1 - i / rings * v_repeat),
                                    ((j + 1) / segs, 1 - (i + 1) / rings * v_repeat), (j / segs, 1 - (i + 1) / rings * v_repeat)], mat, smooth)


def add_grip(z0=-0.070, z1=0.034, segs=20, rings=36):
    loops = []
    for i in range(rings + 1):
        z = z0 + (z1 - z0) * i / rings
        # deri sargı halkaları: hafif helisel kabartma
        wrap = 1.0 + 0.085 * math.sin(2 * math.pi * (z - z0) / 0.0135 + 0.9 * math.sin(i * 0.4))
        bulge = 1.0 + 0.08 * math.sin(math.pi * i / rings)
        rx = 0.0155 * wrap * bulge
        ry = 0.0135 * wrap * bulge
        row = []
        for j in range(segs):
            ph = 2 * math.pi * j / segs
            row.append(add_vert((rx * math.cos(ph), ry * math.sin(ph), z)))
        loops.append(row)
    for i in range(rings):
        for j in range(segs):
            j2 = (j + 1) % segs
            a, b, c, d = loops[i][j], loops[i][j2], loops[i + 1][j2], loops[i + 1][j]
            add_face([a, b, c, d], [(j / segs, i * 0.25), ((j + 1) / segs, i * 0.25),
                                    ((j + 1) / segs, (i + 1) * 0.25), (j / segs, (i + 1) * 0.25)], 3, True)
    # kapaklar
    add_face(list(reversed(loops[0])), [(0.5, 0.5)] * segs, 3, False)
    add_face(loops[-1], [(0.5, 0.5)] * segs, 3, False)


def add_collar(z0=-0.074, z1=-0.058, segs=20):
    loops = []
    for i, (z, sc) in enumerate(((z0, 0.86), (z0 + 0.004, 1.0), (z1 - 0.004, 1.0), (z1, 0.86))):
        row = []
        for j in range(segs):
            ph = 2 * math.pi * j / segs
            row.append(add_vert((0.020 * sc * math.cos(ph), 0.017 * sc * math.sin(ph), z)))
        loops.append(row)
    for i in range(len(loops) - 1):
        for j in range(segs):
            j2 = (j + 1) % segs
            a, b, c, d = loops[i][j], loops[i][j2], loops[i + 1][j2], loops[i + 1][j]
            add_face([a, b, c, d], [(j / segs, i / 3), ((j + 1) / segs, i / 3),
                                    ((j + 1) / segs, (i + 1) / 3), (j / segs, (i + 1) / 3)], 2, True)
    add_face(list(reversed(loops[0])), [(0.5, 0.5)] * segs, 2, False)
    add_face(loops[-1], [(0.5, 0.5)] * segs, 2, False)


def add_guard(x_half=0.078, stations=25, pseg=12):
    loops = []
    for i in range(stations):
        x = -x_half + 2 * x_half * i / (stations - 1)
        u = abs(x) / x_half
        cz = 0.047 + 0.015 * (u ** 1.8)
        hz = 0.0130 * (1.0 - 0.28 * u * u)
        hy = 0.0150 * (1.0 - 0.42 * u * u)
        row = []
        for j in range(pseg):
            th = 2 * math.pi * j / pseg
            cy, sz = math.cos(th), math.sin(th)
            y = hy * (1 if cy >= 0 else -1) * (abs(cy) ** 0.62)
            z = cz + hz * (1 if sz >= 0 else -1) * (abs(sz) ** 0.62)
            row.append(add_vert((x, y, z)))
        loops.append(row)
    for i in range(stations - 1):
        for j in range(pseg):
            j2 = (j + 1) % pseg
            a, b, c, d = loops[i][j], loops[i][j2], loops[i + 1][j2], loops[i + 1][j]
            add_face([a, b, c, d], [(i / (stations - 1), j / pseg), (i / (stations - 1), (j + 1) / pseg),
                                    ((i + 1) / (stations - 1), (j + 1) / pseg), ((i + 1) / (stations - 1), j / pseg)], 2, True)
    add_face(list(reversed(loops[0])), [(0.5, 0.5)] * pseg, 2, False)
    add_face(loops[-1], [(0.5, 0.5)] * pseg, 2, False)
    # uçlarda pirinç topuzlar
    for sx in (-1, 1):
        add_lathe((sx * (x_half + 0.004), 0.0, 0.047 + 0.015), (0.0135, 0.0135, 0.0135), 8, 12, 2, True)


def add_blade(nrings=46):
    tip_x = 0.060
    loops = []
    tvals = []
    for i in range(nrings):
        t = (i / (nrings - 1)) * 0.985
        tvals.append(t)
        xc = 0.045 * (t ** 2.2)
        half_f = 0.0305 * (0.82 + 0.26 * math.sin(math.pi * min(1.0, t * 1.05)))
        half_b = 0.0185 * (1.0 - 0.52 * t)
        edge = xc + half_f
        back = xc - half_b
        s = smoothstep(0.80, 1.0, t)
        edge = edge * (1 - s) + (tip_x + 0.0006) * s
        back = back * (1 - s) + (tip_x - 0.0006) * s
        th = 0.0112 * (1.0 - 0.58 * t) + 0.0008
        xm = back + (edge - back) * 0.52
        profile = [
            (back, 0.0),
            (back + 0.0025, 0.36 * th),
            (back + 0.0075, 0.50 * th),
            (xm, 0.47 * th),
            (edge - 0.0090, 0.25 * th),
            (edge - 0.0028, 0.075 * th),
            (edge, 0.0),
            (edge - 0.0028, -0.075 * th),
            (edge - 0.0090, -0.25 * th),
            (xm, -0.47 * th),
            (back + 0.0075, -0.50 * th),
            (back + 0.0025, -0.36 * th),
        ]
        row = [add_vert((px, py, 0.050 + (0.475 - 0.050) * t)) for px, py in profile]
        loops.append(row)
    pn = len(loops[0])
    xmin, xmax = -0.025, 0.072
    for i in range(nrings - 1):
        t0, t1 = tvals[i], tvals[i + 1]
        for j in range(pn):
            j2 = (j + 1) % pn
            a, b, c, d = loops[i][j], loops[i][j2], loops[i + 1][j2], loops[i + 1][j]
            # ağız pahı: kesme kenarına komşu iki şerit (j=5 ve j=6) parlak çelik
            mat = 1 if j in (5, 6) else 0
            ua = max(0.0, min(1.0, (verts[a][0] - xmin) / (xmax - xmin)))
            ub = max(0.0, min(1.0, (verts[b][0] - xmin) / (xmax - xmin)))
            add_face([a, b, c, d], [(ua, t0), (ub, t0), (ub, t1), (ua, t1)], mat, False)
    add_face(list(reversed(loops[0])), [(0.5, 0.5)] * pn, 0, False)
    # keskin uç: son halkadan tek tepe noktasına yelpaze
    tip = add_vert((tip_x, 0.0, 0.475))
    for j in range(pn):
        j2 = (j + 1) % pn
        mat = 1 if j in (5, 6) else 0
        add_face([loops[-1][j], loops[-1][j2], tip], [(0.5, 0.99), (0.5, 0.99), (0.5, 1.0)], mat, False)


def build_materials():
    specs = {
        'PalaSteel': ((0.115, 0.125, 0.145, 1), 0.88, 0.40),
        'PalaEdge': ((0.68, 0.65, 0.58, 1), 0.92, 0.62),
        'PalaBrass': ((0.42, 0.31, 0.15, 1), 0.82, 0.44),
        'PalaLeather': ((0.10, 0.066, 0.048, 1), 0.0, 0.26),
    }
    out = []
    for name in MAT_NAMES:
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get('Principled BSDF')
        col, metal, rough = specs[name]
        bsdf.inputs['Base Color'].default_value = col
        bsdf.inputs['Metallic'].default_value = metal
        bsdf.inputs['Roughness'].default_value = 1.0 - rough
        out.append(m)
    return out


add_grip()
add_collar()
add_lathe((0.0, 0.0, -0.086), (0.024, 0.0185, 0.0195), 10, 20, 2, True)
add_guard()
add_blade()

# Unity yerel ekseni: X genişlik, Y uzunluk, Z kalınlık (Blender Z → Y dönüşü).
verts = [(x, z, -y) for (x, y, z) in verts]

bpy.ops.wm.read_factory_settings(use_empty=True)
mats_bl = build_materials()
mesh = bpy.data.meshes.new('PalaD32')
mesh.from_pydata(verts, [], faces)
mesh.update()
uv_layer = mesh.uv_layers.new(name='UVMap')
for poly, uv, mi, sm in zip(mesh.polygons, uvs, mats, smooths):
    poly.material_index = mi
    poly.use_smooth = sm
    for li, u in zip(poly.loop_indices, uv):
        uv_layer.data[li].uv = u
for m in mats_bl:
    mesh.materials.append(m)
obj = bpy.data.objects.new('Pala_D32', mesh)
bpy.context.scene.collection.objects.link(obj)
bpy.context.view_layer.objects.active = obj
obj.select_set(True)

tri_count = sum(len(p.vertices) - 2 for p in mesh.polygons)
bb = [Vector(c) for c in obj.bound_box]
print('[D32] Pala_D32 verts=%d tris=%d mats=%d bounds x[%.3f,%.3f] y[%.3f,%.3f] z[%.3f,%.3f]' % (
    len(mesh.vertices), tri_count, len(mesh.materials),
    min(v.x for v in bb), max(v.x for v in bb), min(v.y for v in bb), max(v.y for v in bb), min(v.z for v in bb), max(v.z for v in bb)))

bpy.ops.export_scene.fbx(
    filepath=DST, use_selection=True, object_types={'MESH'}, use_mesh_modifiers=True,
    add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE', use_tspace=True,
    path_mode='STRIP', embed_textures=False, axis_forward='-Z', axis_up='Y',
    apply_scale_options='FBX_SCALE_ALL', use_space_transform=True, bake_space_transform=False)
print('[D32] exported', DST, os.path.getsize(DST), 'bytes')
