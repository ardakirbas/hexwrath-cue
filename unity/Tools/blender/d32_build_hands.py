#!/usr/bin/env python3
"""Dalga 32 — D27 Drillimpact ellerinden yüksek kaliteli D32 varyantı üretir.

Kaynak: unity/Assets/Resources/Hands/Drillimpact/arms_rig.fbx (Dokunulmaz; animasyonlar ve iskelet ondan gelir.)
İşlem : ArmsMesh kopyası → Catmull-Clark 1 seviye (596 → 2.726 köşe, 1.176 → 5.424 üçgen),
        tüm yüzeyler smooth, aynı vertex grupları / armature / UV korunur.
Çıktı : unity/Assets/Resources/Hands/Drillimpact/arms_d32.fbx (yalnız yeni mesh + aynı iskelet).
Kullanım: blender -b --python unity/Tools/blender/d32_build_hands.py
"""
import os
import bpy

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
RES = os.path.join(ROOT, 'Assets', 'Resources', 'Hands', 'Drillimpact')
SRC = os.path.join(RES, 'arms_rig.fbx')
DST = os.path.join(RES, 'arms_d32.fbx')

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC)
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
src = [o for o in bpy.data.objects if o.type == 'MESH'][0]
arm.animation_data_clear()
for pb in arm.pose.bones:
    pb.matrix_basis.identity()
bpy.context.view_layer.update()

bpy.ops.object.select_all(action='DESELECT')
src.select_set(True)
bpy.context.view_layer.objects.active = src
bpy.ops.object.duplicate()
mesh = bpy.context.object
mesh.name = 'ArmsMesh_D32'
mesh.data.name = 'ArmsMesh_D32'
mesh.hide_render = False
mesh.hide_set(False)

# Alt bölme yalnız mesh'e uygulanır; armature modifier sonra geri eklenir.
for mod in list(mesh.modifiers):
    if mod.type == 'ARMATURE':
        mesh.modifiers.remove(mod)
sub = mesh.modifiers.new('D32_Subdiv', 'SUBSURF')
sub.subdivision_type = 'CATMULL_CLARK'
sub.levels = 1
sub.render_levels = 1
bpy.ops.object.modifier_apply(modifier=sub.name)

for poly in mesh.data.polygons:
    poly.use_smooth = True
mesh.data.update()

arm_mod = mesh.modifiers.new('Armature', 'ARMATURE')
arm_mod.object = arm
mesh.parent = arm
mesh.matrix_parent_inverse = arm.matrix_world.inverted()

tri_count = sum(len(p.vertices) - 2 for p in mesh.data.polygons)
print('[D32] ArmsMesh_D32 verts=%d tris=%d vgroups=%d' % (len(mesh.data.vertices), tri_count, len(mesh.vertex_groups)))

# Eski mesh'i dışa aktarım dışında bırak.
src.hide_render = True
src.select_set(False)
arm.select_set(True)
mesh.select_set(True)
bpy.context.view_layer.objects.active = mesh
bpy.ops.export_scene.fbx(
    filepath=DST,
    use_selection=True,
    object_types={'ARMATURE', 'MESH'},
    use_mesh_modifiers=False,
    add_leaf_bones=False,
    bake_anim=False,
    mesh_smooth_type='FACE',
    use_tspace=True,
    use_custom_props=False,
    path_mode='STRIP',
    embed_textures=False,
    axis_forward='-Z',
    axis_up='Y',
    apply_scale_options='FBX_SCALE_NONE',
    use_space_transform=True,
    bake_space_transform=False,
)
print('[D32] exported', DST, os.path.getsize(DST), 'bytes')
