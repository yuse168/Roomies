"""家具の形を Blender で作るときの共通の道具（Blender 5.3 をコマンドで動かす。2026/12/04〜05）。

使い方：
    "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup --python ArtSource/Furniture/blender/build_furniture.py -- piggy_bank vending_machine

決まり：
  ・Blender の中では Z が上、正面は -Y。1 単位 = 1m。家具の原点は箱の真ん中（Unity の家具のプレハブと同じ）。
  ・部品は最後に 1 つのメッシュにまとめ、材質の枠の名前（"fx_〇〇"）で Unity の材質に付け替える（RoomiesFurnitureArtBuilder の表）。
  ・角は丸める（ベベル）。丸い物はなめらかに（細分化・スムーズ）。UV は円柱の帯（ラベル）以外は Smart UV。
  ・書き出しは Assets/_Art/Furniture/Models/<id>.fbx。
"""
import math
import bpy
import bmesh
from mathutils import Vector

MAT_CACHE = {}


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MAT_CACHE.clear()


def mat(name):
    """材質の枠（色は Unity 側で付ける。Blender では見分けるための仮の色だけ）。"""
    if name not in MAT_CACHE:
        m = bpy.data.materials.new(name)
        MAT_CACHE[name] = m
    return MAT_CACHE[name]


def assign(obj, material_name):
    obj.data.materials.clear()
    obj.data.materials.append(mat(material_name))
    return obj


def bevel(obj, width, segments=3, angle=40):
    mod = obj.modifiers.new("bevel", 'BEVEL')
    mod.width = width
    mod.segments = segments
    mod.limit_method = 'ANGLE'
    mod.angle_limit = math.radians(angle)
    mod.harden_normals = False
    return obj


def subsurf(obj, levels=2):
    mod = obj.modifiers.new("subsurf", 'SUBSURF')
    mod.levels = levels
    mod.render_levels = levels
    return obj


def smooth(obj, angle=35):
    for p in obj.data.polygons:
        p.use_smooth = True
    try:
        obj.data.set_sharp_from_angle(angle=math.radians(angle))
    except Exception:
        pass
    return obj


def box(name, size, loc, material, bevel_w=0.0, seg=3, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign(o, material)
    if bevel_w > 0:
        bevel(o, bevel_w, seg)
    return o


def plane(name, w, h, loc, material, rot=(0, 0, 0)):
    """絵を貼る板（UV は 0〜1 のまま）。回さなければ +Z を向く。正面（-Y）へ向けるなら rot=(90°, 0, 0)。"""
    bpy.ops.mesh.primitive_plane_add(size=1, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = (w, h, 1)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign(o, material)
    return o


def cyl(name, radius, depth, loc, material, verts=32, rot=(0, 0, 0), bevel_w=0.0, seg=2, cap=True):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot,
                                        end_fill_type='NGON' if cap else 'NOTHING')
    o = bpy.context.active_object
    o.name = name
    assign(o, material)
    if bevel_w > 0:
        bevel(o, bevel_w, seg)
    smooth(o)
    return o


def sphere(name, radius, loc, material, scale=(1, 1, 1), segments=32, rings=16, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=radius, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign(o, material)
    smooth(o, 80)
    return o


def cone(name, r1, r2, depth, loc, material, verts=24, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    assign(o, material)
    smooth(o)
    return o


def tube(name, points, radius, material, segments=8):
    """点を結ぶ管（しっぽ・取っ手など）。"""
    curve = bpy.data.curves.new(name, 'CURVE')
    curve.dimensions = '3D'
    curve.bevel_depth = radius
    curve.bevel_resolution = max(1, segments // 4)
    curve.use_fill_caps = True
    sp = curve.splines.new('BEZIER')
    sp.bezier_points.add(len(points) - 1)
    for p, c in zip(sp.bezier_points, points):
        p.co = c
        p.handle_left_type = p.handle_right_type = 'AUTO'
    o = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bpy.ops.object.convert(target='MESH')
    o = bpy.context.active_object
    assign(o, material)
    smooth(o, 80)
    return o


def boolean_cut(target, cutters):
    """target から cutters の形をくり抜く（くり抜いた面には target の材質が付く）。cutters は消す。"""
    # ベベルを先に確定してから穴をあける（穴のふちは角のまま）
    apply_all(target)
    for c in cutters:
        mod = target.modifiers.new("cut", 'BOOLEAN')
        mod.operation = 'DIFFERENCE'
        mod.solver = 'EXACT'
        mod.object = c
        apply_all(target)
        bpy.data.objects.remove(c, do_unlink=True)
    return target


def apply_all(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    for m in list(obj.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)


def smart_uv(obj, keep_existing=False):
    if keep_existing and obj.data.uv_layers:
        return
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.02)
    bpy.ops.object.mode_set(mode='OBJECT')


def finish(item_id, out_dir, keep_uv_names=()):
    """全部の部品の変形を確定 → UV → 1 つにまとめる → 書き出す。keep_uv_names の部品は自分の UV（ラベルの帯）のまま。"""
    objs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    for o in objs:
        apply_all(o)
        smart_uv(o, keep_existing=any(o.name.startswith(k) for k in keep_uv_names))
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = item_id
    # まとめた先の部品が回っていても、メッシュそのものを正しい向きにする（Unity はメッシュだけを使う）
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    # 頂点の数（三角形にしたとき）を表示
    me = o.data
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    print(f"[furniture] {item_id}: verts={len(me.vertices)} tris={tris} materials={[m.name for m in me.materials]}")
    import os
    os.makedirs(out_dir, exist_ok=True)
    path = os.path.join(out_dir, item_id + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE',
                             use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False)
    print(f"[furniture] wrote {path}")
    return o
