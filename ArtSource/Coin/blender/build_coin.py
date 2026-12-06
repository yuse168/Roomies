"""金色のコインの 3D モデルを作る（2026/12/06。家具と同じく Blender 5.3 をコマンドで動かす）。

    python ArtSource/Coin/make_coin_textures.py          # 先にテクスチャ
    "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup --python ArtSource/Coin/blender/build_coin.py

作る物：
  ArtSource/Coin/blender/coin.blend      … 元のファイル（形・材質・カメラと明かり）
  Assets/_Art/Props/Coin/coin.fbx         … Unity で使う形（メッシュ名 "coin"）
  ArtSource/Coin/preview/coin_*.png       … 確かめる絵（Cycles）

形の決まり：
  ・Blender の中では Z が上、表は -Y（Unity では +Z が表）。1 単位 = 1m。直径 5cm、厚さ 9mm。原点はコインの真ん中。
  ・デフォルメ寄り（12/6 夕方に作り直し）：厚めで、太く丸い縁。縁の刻みは大きく丸い 18 個。
    刻み・丸い面取り・盛り上がった縁と一段低い地は形で作る。
    地の模様（表：王冠、裏：星）はノーマルマップ（make_coin_textures.py）。
  ・UV：表の円 = u 0〜0.5・v 0.5〜1、裏の円 = u 0.5〜1・v 0.5〜1、側面の帯 = v 0〜0.25。
"""
import math
import os
import sys
import bmesh
import bpy
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "_Art", "Props", "Coin")
BLEND = os.path.join(ROOT, "ArtSource", "Coin", "blender", "coin.blend")
PREVIEW = os.path.join(ROOT, "ArtSource", "Coin", "preview")

N = 72               # 周りの分割（NOTCHES の倍数）
NOTCHES = 18         # 縁の丸い刻みの数（1 つに頂点 4 つ）
R = 0.025            # 半径
T = 0.0045           # 厚さの半分
ROUND = 0.0018       # 縁の丸み（面取り）の大きさ
NOTCH = 0.0009       # 刻みの深さ
RIM_TOP = 0.80       # 縁の上の内側（半径に対する割合）
RIM_ROUND = 0.77     # 縁の内側の丸み
RIM_SLOPE = 0.75     # 縁の坂の下 = 地の外側（make_coin_textures.py の RIM_IN と同じ）
RECESS = 0.0014      # 地が縁より低い量


def build_mesh():
    me = bpy.data.meshes.new("coin")
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")

    def ring(r_fn, y):
        vs = []
        for i in range(N):
            a = 2 * math.pi * i / N
            r = r_fn(i)
            vs.append(bm.verts.new((r * math.cos(a), y, r * math.sin(a))))
        return vs

    per = N // NOTCHES
    off = lambda i: NOTCH * math.cos(math.pi * (i % per) / per) ** 2   # 刻みの谷 = 各刻みの最初の頂点
    sides = {}
    for side, s in (("front", -1), ("back", 1)):
        sides[side] = dict(
            edge=ring(lambda i: R - off(i), s * (T - ROUND)),
            round1=ring(lambda i: R - ROUND * 0.33 - off(i) * 0.4, s * (T - ROUND * 0.33)),
            top=ring(lambda i: R - ROUND, s * T),
            rim=ring(lambda i: RIM_TOP * R, s * (T - 0.0001)),
            rim_round=ring(lambda i: RIM_ROUND * R, s * (T - RECESS * 0.45)),
            slope=ring(lambda i: RIM_SLOPE * R, s * (T - RECESS)),
            center=bm.verts.new((0, s * (T - RECESS), 0)),
            s=s,
        )

    def face_uv(v, side):
        x, z = v.co.x, v.co.z
        if side == "front":   # 前（-Y）から見て右が +X
            return (0.25 + x / R * 0.25, 0.75 + z / R * 0.25)
        return (0.75 - x / R * 0.25, 0.75 + z / R * 0.25)   # 後ろから見ると右が -X

    def add(verts, uvs):
        f = bm.faces.new(verts)
        for loop, t in zip(f.loops, uvs):
            loop[uv].uv = t
        return f

    sharp_rings = []
    for side, d in sides.items():
        rings = [d["edge"], d["round1"], d["top"], d["rim"], d["rim_round"], d["slope"]]
        sharp_rings.append(d["slope"])   # 角にするのは地との境だけ（縁は丸く見せる）
        for a, b in zip(rings, rings[1:]):
            for i in range(N):
                j = (i + 1) % N
                q = [a[i], a[j], b[j], b[i]]
                add(q, [face_uv(v, side) for v in q])
        for i in range(N):
            j = (i + 1) % N
            t = [d["slope"][i], d["slope"][j], d["center"]]
            add(t, [face_uv(v, side) for v in t])

    # 側面の帯（刻み）。u は周り、v は厚さ。
    fe, be = sides["front"]["edge"], sides["back"]["edge"]
    v0, v1 = 0.02, 0.23
    for i in range(N):
        j = (i + 1) % N
        u0, u1 = i / N, (i + 1) / N
        add([fe[i], fe[j], be[j], be[i]], [(u0, v0), (u1, v0), (u1, v1), (u0, v1)])

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.verts.index_update()
    ring_sets = [set(v.index for v in r) for r in sharp_rings]
    bm.to_mesh(me)
    bm.free()

    # なめらかに。地と縁の境だけ角にする。
    for p in me.polygons:
        p.use_smooth = True
    sharp_ids = set()
    for e in me.edges:
        a, b = e.vertices
        if any(a in s and b in s for s in ring_sets):
            sharp_ids.add(e.index)
    attr = me.attributes.get("sharp_edge") or me.attributes.new("sharp_edge", 'BOOLEAN', 'EDGE')
    for e in me.edges:
        attr.data[e.index].value = e.index in sharp_ids
    return me


def preview_material():
    """Blender で見るための材質（Unity では Coin.mat を使う。同じ 3 枚のテクスチャ）。"""
    m = bpy.data.materials.new("coin")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")

    def tex(name, non_color):
        n = nt.nodes.new("ShaderNodeTexImage")
        img = bpy.data.images.load(os.path.join(OUT_DIR, name))
        if non_color:
            img.colorspace_settings.is_data = True
        n.image = img
        return n

    base = tex("coin_basecolor.png", False)
    nt.links.new(base.outputs["Color"], bsdf.inputs["Base Color"])
    ms = tex("coin_metallic_smoothness.png", True)
    sep = nt.nodes.new("ShaderNodeSeparateColor")
    nt.links.new(ms.outputs["Color"], sep.inputs["Color"])
    nt.links.new(sep.outputs[0], bsdf.inputs["Metallic"])
    inv = nt.nodes.new("ShaderNodeMath"); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1.0
    nt.links.new(ms.outputs["Alpha"], inv.inputs[1])
    nt.links.new(inv.outputs[0], bsdf.inputs["Roughness"])
    nrm = tex("coin_normal.png", True)
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(nrm.outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    return m


def setup_render_scene(coin):
    sc = bpy.context.scene
    try:
        sc.render.engine = 'CYCLES'
    except TypeError as e:
        print("[coin] engine:", e)
    sc.cycles.samples = 128
    sc.cycles.use_denoising = True
    sc.render.resolution_x, sc.render.resolution_y = 1600, 900
    try:
        sc.view_settings.view_transform = 'Standard'   # Unity の画面に近い色で見る
    except TypeError:
        pass

    # 明かり：Blender に入っているスタジオの HDRI（映り込み用）。カメラに映る背景は暗いグレー。
    world = bpy.data.worlds.new("coin_world"); sc.world = world
    world.use_nodes = True
    nt = world.node_tree
    out = next((n for n in nt.nodes if n.type == "OUTPUT_WORLD"), None) or nt.nodes.new("ShaderNodeOutputWorld")
    for n in list(nt.nodes):
        if n is not out:
            nt.nodes.remove(n)
    env = nt.nodes.new("ShaderNodeTexEnvironment")
    hdr_dir = bpy.utils.system_resource('DATAFILES', path="studiolights/world")
    hdr = next((os.path.join(hdr_dir, f) for f in ("interior.exr", "studio.exr", "city.exr") if os.path.exists(os.path.join(hdr_dir, f))), None)
    if hdr:
        env.image = bpy.data.images.load(hdr)
    bg_env = nt.nodes.new("ShaderNodeBackground"); bg_env.inputs["Strength"].default_value = 1.2
    nt.links.new(env.outputs["Color"], bg_env.inputs["Color"])
    bg_cam = nt.nodes.new("ShaderNodeBackground"); bg_cam.inputs["Color"].default_value = (0.035, 0.03, 0.04, 1)
    lp = nt.nodes.new("ShaderNodeLightPath")
    mix = nt.nodes.new("ShaderNodeMixShader")
    nt.links.new(lp.outputs["Is Camera Ray"], mix.inputs[0])
    nt.links.new(bg_env.outputs[0], mix.inputs[1])
    nt.links.new(bg_cam.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs[0])

    for name, loc, energy, size in (("key", (-0.15, -0.2, 0.2), 5, 0.2), ("fill", (0.25, -0.15, -0.05), 2.5, 0.3),
                                    ("top", (0.0, -0.12, 0.3), 3, 0.3)):
        l = bpy.data.objects.new(name, bpy.data.lights.new(name, 'AREA'))
        l.data.energy = energy; l.data.size = size
        l.location = loc
        l.rotation_euler = (Vector((0, 0, 0)) - l.location).to_track_quat('-Z', 'Y').to_euler()
        sc.collection.objects.link(l)

    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.lens = 85
    sc.collection.objects.link(cam)
    sc.camera = cam
    return cam


def look_from(cam, target, direction, dist):
    cam.location = Vector(target) + Vector(direction).normalized() * dist
    cam.rotation_euler = (Vector(target) - cam.location).to_track_quat('-Z', 'Y').to_euler()


def render(path):
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("[coin] render", path)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    me = build_mesh()
    coin = bpy.data.objects.new("coin", me)
    bpy.context.scene.collection.objects.link(coin)
    me.materials.append(preview_material())
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    print(f"[coin] verts={len(me.vertices)} tris={tris} size={tuple(round(x, 4) for x in coin.dimensions)}")

    # 書き出し（家具と同じ設定）
    os.makedirs(OUT_DIR, exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    coin.select_set(True)
    bpy.context.view_layer.objects.active = coin
    fbx = os.path.join(OUT_DIR, "coin.fbx")
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE',
                             use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    print("[coin] wrote", fbx)

    cam = setup_render_scene(coin)
    os.makedirs(os.path.dirname(BLEND), exist_ok=True)
    bpy.ops.file.make_paths_relative()
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, relative_remap=True)
    print("[coin] saved", BLEND)

    if "--no-render" in sys.argv:
        return
    os.makedirs(PREVIEW, exist_ok=True)
    # 1 枚目：表を斜めから（縁のギザギザと面取りが見える角度）
    coin.rotation_euler = (0, 0, math.radians(-28))
    look_from(cam, (0, 0, 0), (0.25, -1.0, 0.32), 0.24)
    render(os.path.join(PREVIEW, "coin_front.png"))

    # 2 枚目：表・裏・側面を並べる
    coin.rotation_euler = (0, 0, math.radians(-12))
    back = coin.copy(); bpy.context.scene.collection.objects.link(back)
    back.location = (0.062, 0, 0); back.rotation_euler = (0, 0, math.radians(180 - 16))
    edge = coin.copy(); bpy.context.scene.collection.objects.link(edge)
    edge.location = (-0.062, 0, 0); edge.rotation_euler = (math.radians(15), 0, math.radians(-72))
    look_from(cam, (0, 0, 0), (0.0, -1.0, 0.12), 0.42)
    render(os.path.join(PREVIEW, "coin_lineup.png"))


main()
