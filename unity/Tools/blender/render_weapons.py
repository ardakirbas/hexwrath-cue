#!/usr/bin/env python3
"""Dalga 3 - silah onizleme kareleri (Cycles CPU, bassiz Blender).
Kullanim: blender -b --python unity/Tools/blender/render_weapons.py -- <outdir> [clay|pbr] [zoom]
  clay: dokusuz kil gorunum (geometri QA)
  pbr : albedo/normal/orm dokulariyla (Resources/Hands/Weapons) URP benzeri gorunum
  zoom: (3. arguman) bas bolgesine yakin cekim kareleri
Cikti: <outdir>/wpn_<key>_<mode>[_zoom].png (512 kare)
"""
import os
import sys
import bpy
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SRC = os.path.join(ROOT, 'Assets', 'Resources', 'Hands', 'Weapons')
argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = argv[0] if argv else '/tmp/wpn_preview'
MODE = argv[1] if len(argv) > 1 else 'clay'
ZOOM = len(argv) > 2 and argv[2] == 'zoom'
os.makedirs(OUT, exist_ok=True)

WEAPONS = [
    ('wpn_pala', 'Pala'), ('wpn_battleaxe', 'Battleaxe'), ('wpn_spear', 'Spear'),
    ('wpn_flail', 'Flail'), ('wpn_sickle', 'Sickle'), ('wpn_hammer', 'Hammer'),
]
HEAD = ('wpn_flail_head', 'FlailHead')

CLAY = {
    'PalaSteel': ((0.30, 0.32, 0.36, 1), 0.75, 0.42),
    'PalaEdge': ((0.78, 0.76, 0.70, 1), 0.85, 0.45),
    'PalaBrass': ((0.62, 0.46, 0.22, 1), 0.8, 0.45),
    'PalaLeather': ((0.20, 0.13, 0.09, 1), 0.0, 0.55),
}

PBR_TINT = {
    'PalaSteel': ((1.85, 1.92, 2.00), 0.20, 0.00),
    'PalaEdge': ((0.95, 0.99, 1.08), 0.55, 0.00),
    'PalaBrass': ((0.58, 0.78, 1.30), 0.40, 0.08),
    'PalaLeather': ((0.78, 0.83, 0.92), 0.0, 0.00),
}
SLOT = {'steel': 'PalaSteel', 'edge': 'PalaEdge', 'brass': 'PalaBrass', 'leather': 'PalaLeather'}


def setup_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.cycles.samples = 32
    sc.cycles.use_denoising = False
    sc.render.resolution_x = 512
    sc.render.resolution_y = 512
    sc.render.film_transparent = False
    sc.view_settings.view_transform = 'Filmic'
    sc.view_settings.look = 'Medium High Contrast'
    w = bpy.data.worlds.new('W')
    sc.world = w
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (0.030, 0.034, 0.045, 1)
    w.node_tree.nodes['Background'].inputs[1].default_value = 1.0


def add_light(name, loc, energy, color, size):
    d = bpy.data.lights.new(name, 'AREA')
    d.energy = energy
    d.color = color
    d.size = size
    o = bpy.data.objects.new(name, d)
    bpy.context.scene.collection.objects.link(o)
    o.location = loc
    return o


def look_at(obj, target):
    d = Vector(target) - obj.location
    obj.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()


def make_clay(name):
    col, metal, rough = CLAY.get(name, ((0.5, 0.5, 0.5, 1), 0.0, 0.5))
    m = bpy.data.materials.new(name + '_clay')
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = col
    b.inputs['Metallic'].default_value = metal
    b.inputs['Roughness'].default_value = rough
    return m


def make_pbr(slot_name, key):
    tint, metal, rough_bias = PBR_TINT[slot_name]
    slot = {v: k for k, v in SLOT.items()}[slot_name]
    m = bpy.data.materials.new(slot_name + '_pbr')
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes['Principled BSDF']
    tex = {}
    for suffix in ('albedo', 'normal', 'orm'):
        path = os.path.join(SRC, 'wpn_%s_%s_%s.png' % (key, slot, suffix))
        if not os.path.exists(path):
            continue
        img = bpy.data.images.load(path)
        if suffix != 'albedo':
            img.colorspace_settings.name = 'Non-Color'
        n = nt.nodes.new('ShaderNodeTexImage')
        n.image = img
        tex[suffix] = n
    if 'albedo' in tex:
        mix = nt.nodes.new('ShaderNodeMixRGB')
        mix.blend_type = 'MULTIPLY'
        mix.inputs[0].default_value = 1.0
        mix.inputs[2].default_value = (tint[0], tint[1], tint[2], 1)
        nt.links.new(tex['albedo'].outputs['Color'], mix.inputs[1])
        nt.links.new(mix.outputs['Color'], b.inputs['Base Color'])
    if 'normal' in tex:
        nm = nt.nodes.new('ShaderNodeNormalMap')
        nm.inputs['Strength'].default_value = 1.0
        nt.links.new(tex['normal'].outputs['Color'], nm.inputs['Color'])
        nt.links.new(nm.outputs['Normal'], b.inputs['Normal'])
    if 'orm' in tex:
        sep = nt.nodes.new('ShaderNodeSeparateColor')
        nt.links.new(tex['orm'].outputs['Color'], sep.inputs['Color'])
        mul = nt.nodes.new('ShaderNodeMath')
        mul.operation = 'MULTIPLY'
        mul.inputs[1].default_value = metal
        nt.links.new(sep.outputs['Red'], mul.inputs[0])
        nt.links.new(mul.outputs[0], b.inputs['Metallic'])
        inv = nt.nodes.new('ShaderNodeMath')
        inv.operation = 'SUBTRACT'
        inv.inputs[0].default_value = 1.0
        nt.links.new(tex['orm'].outputs['Alpha'], inv.inputs[1])
        nt.links.new(inv.outputs[0], b.inputs['Roughness'])
    else:
        b.inputs['Metallic'].default_value = metal
        b.inputs['Roughness'].default_value = 0.4 + rough_bias
    return m


def world_verts(objs):
    out = []
    for o in objs:
        mw = o.matrix_world
        for v in o.data.vertices:
            out.append(mw @ v.co)
    return out


def bbox(pts):
    mn = Vector((1e9, 1e9, 1e9))
    mx = Vector((-1e9, -1e9, -1e9))
    for p in pts:
        mn = Vector((min(mn.x, p.x), min(mn.y, p.y), min(mn.z, p.z)))
        mx = Vector((max(mx.x, p.x), max(mx.y, p.y), max(mx.z, p.z)))
    return mn, mx


def frame_camera(cam, pts, view):
    ctr = sum(pts, Vector((0, 0, 0))) / len(pts)
    cam.location = ctr + view * 10.0
    look_at(cam, ctr)
    bpy.context.view_layer.update()
    R = cam.matrix_world.to_3x3()
    xs, ys = [], []
    for p in pts:
        d = p - ctr
        xs.append(d.dot(R.col[0]))
        ys.append(d.dot(R.col[1]))
    cx = (min(xs) + max(xs)) * 0.5
    cy = (min(ys) + max(ys)) * 0.5
    ctr = ctr + R.col[0] * cx + R.col[1] * cy
    cam.location = ctr + view * 10.0
    look_at(cam, ctr)
    cam.data.ortho_scale = max(max(xs) - min(xs), max(ys) - min(ys)) * 1.12
    return ctr, cam.data.ortho_scale


def main():
    for fname, oname in WEAPONS + [HEAD]:
        setup_scene()
        bpy.ops.import_scene.fbx(filepath=os.path.join(SRC, fname + '.fbx'))
        objs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
        for o in objs:
            for sl in o.material_slots:
                base = sl.material.name.split('.')[0]
                sl.material = make_clay(base) if MODE == 'clay' else make_pbr(base, fname.replace('wpn_', '').replace('_head', ''))
        pts = world_verts(objs)
        if ZOOM:
            mn, mx = bbox(pts)
            ext = mx - mn
            axis = max(range(3), key=lambda i: ext[i])
            lo = mn[axis] + ext[axis] * 0.55
            pts = [p for p in pts if p[axis] >= lo]
        cam_d = bpy.data.cameras.new('Cam')
        cam_d.type = 'ORTHO'
        cam = bpy.data.objects.new('Cam', cam_d)
        bpy.context.scene.collection.objects.link(cam)
        view = Vector((0.62, -1.0, 0.34)).normalized()
        ctr, scale = frame_camera(cam, pts, view)
        bpy.context.scene.camera = cam
        r = scale * 0.5
        dist = r * 3.0
        k = 52.0 * dist * dist
        key = add_light('Key', ctr + Vector((0.9, -1.1, 0.9)) * dist * 0.75, k * 1.0, (1.0, 0.93, 0.84), r * 1.4)
        rim = add_light('Rim', ctr + Vector((-1.1, 0.7, 0.5)) * dist * 0.75, k * 0.7, (0.66, 0.76, 0.95), r * 1.4)
        fill = add_light('Fill', ctr + Vector((0.2, -1.4, -0.9)) * dist * 0.75, k * 0.25, (0.9, 0.85, 0.8), r * 1.4)
        for l in (key, rim, fill):
            look_at(l, ctr)
        suffix = '_zoom' if ZOOM else ''
        bpy.context.scene.render.filepath = os.path.join(OUT, '%s_%s%s.png' % (fname, MODE, suffix))
        bpy.ops.render.render(write_still=True)
        print('[RENDER]', bpy.context.scene.render.filepath)


main()
