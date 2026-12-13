"""友達を殴れるハンマー（PlayHammer）の見た目を作る（Blender 5.3 をコマンドで動かす。家具 12 品と同じ書き出し）。

    "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup --python ArtSource/Hammer/blender/build_hammer.py
    （-- --no-render で確かめる絵を省く）

12/9 15:23 の釘抜き付き金づち（コミット 16941f1）を、ゆせさん 15:59「もっとポップなおっきいピコピコハンマーみたいな見た目にして」で
おもちゃのピコピコハンマーに作り直した。

作る物：
  ArtSource/Hammer/blender/hammer.blend  … 元のファイル（形・確かめる絵のカメラと明かり）
  Assets/_Art/Props/Hammer/hammer.fbx     … Unity で使う形（メッシュ名 "hammer"。書き出しは furniture_common.finish）
  ArtSource/Hammer/preview/hammer_*.png   … 確かめる絵（Cycles。色は Unity の材質に近い仮の色）

形の決まり：
  ・Blender の中では Z が上、-Y が Unity の +Z。1 単位 = 1m。原点はプレハブのルート（PlayHammer）と同じ所。
  ・プレハブの当たり判定の箱（Unity で 幅 0.34 × 高さ 0.12 × 奥 0.68、中心 z 0.03 = Blender の
    x ±0.17・z ±0.06・y -0.37〜+0.31）の中に収める。床に置くと箱の底（z -0.06）に頭の山と持ち手の端が着く。
  ・頭の太さは箱の高さ 12cm で決まる（箱に収まるいちばん大きな太さ）。頭は横 ±0.168、蛇腹の円柱（山 8 つ）と、
    両端の赤いカップ・黄色の輪・少しふくらんだ打つ面。持ち手は青の太い軸、黄色のゴムの握り（みぞ付き）、赤い端の玉。全長 0.6m。
  ・形はすべて「輪郭を回した形」（head_profile・handle_profile の表）。数字を直して実行し直す。
  ・材質の枠：fx_piko_red・fx_piko_yellow・fx_piko_white（蛇腹）・fx_piko_blue・fx_piko_grip（ゴム）。
    Unity の材質は RoomiesHammerBuilder の表（部屋と同じテンプレの子）。
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Furniture", "blender"))
import furniture_common as fc  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "_Art", "Props", "Hammer")
BLEND = os.path.join(ROOT, "ArtSource", "Hammer", "blender", "hammer.blend")
PREVIEW = os.path.join(ROOT, "ArtSource", "Hammer", "preview")

FLOOR = -0.06
HEAD_Y = -0.31           # 頭の真ん中（持ち手の向き。Unity の z 0.31）
HEAD_R = 0.06            # 頭のいちばん太い所の半径（箱の高さの半分）
HEAD_Z = FLOOR + HEAD_R  # = 0（箱の真ん中）
BUTT_R = 0.0285          # 端の玉の半径
AROUND = 48              # 頭の周りの分割
AROUND_HANDLE = 32

SLOTS = ["fx_piko_red", "fx_piko_yellow", "fx_piko_white", "fx_piko_blue", "fx_piko_grip"]
RED, YELLOW, WHITE, BLUE, GRIP = range(5)


def head_profile():
    """頭の輪郭（真ん中から外へ：x, 半径, 材質）。左右は同じ形を裏返す。"""
    pts = []
    # 蛇腹：山 4 つ（片側）。谷 → 山の肩 → 山 → 山の肩 → 谷
    folds, pitch = 4, 0.020
    valley, peak = 0.0475, 0.0585
    for k in range(folds):
        x0 = k * pitch
        for t, r in ((0.00, valley), (0.18, valley + 0.004), (0.36, peak - 0.0015), (0.50, peak),
                     (0.64, peak - 0.0015), (0.82, valley + 0.004)):
            pts.append((x0 + t * pitch, r, WHITE))
    x = folds * pitch       # 0.08
    pts.append((x, valley, WHITE))
    # 赤いカップ（蛇腹を受ける口 → 胴）
    pts += [(x + 0.0005, valley, RED), (x + 0.004, 0.0535, RED), (x + 0.010, 0.0565, RED),
            (x + 0.030, 0.0572, RED), (x + 0.048, 0.0575, RED)]
    # 黄色の輪（丸い帯）
    x = 0.128
    for a in range(0, 181, 30):
        s = math.radians(a)
        pts.append((x + 0.011 - 0.011 * math.cos(s), 0.0575 + 0.0025 * math.sin(s), YELLOW))
    # 打つ面（赤。少しふくらんだ丸い面）
    x = 0.150
    pts.append((x + 0.0005, 0.0545, RED))
    for a in range(10, 91, 10):
        s = math.radians(a)
        pts.append((x + 0.018 * math.sin(s), 0.0545 * math.cos(s), RED))
    return pts


GRIP_FROM, GRIP_TO = 0.320, 0.478


def handle_profile():
    """持ち手の輪郭（頭の真ん中からの距離, 半径, 材質）。"""
    pts = [(0.020, 0.0195, BLUE), (0.044, 0.0195, BLUE)]
    # 頭の下の付け根の太い輪（青）
    for d, r in ((0.050, 0.0255), (0.055, 0.0275), (0.064, 0.0280), (0.072, 0.0262), (0.078, 0.0215), (0.086, 0.0200)):
        pts.append((d, r, BLUE))
    pts += [(0.200, 0.0205, BLUE), (0.316, 0.0212, BLUE)]
    # 握り（黄色のゴム。みぞ 8 本）
    g0, g1 = GRIP_FROM, GRIP_TO
    pts += [(g0, 0.0212, GRIP), (g0 + 0.004, 0.0245, GRIP)]
    n = 8
    step = (g1 - g0 - 0.012) / n
    for k in range(n):
        y = g0 + 0.006 + k * step
        pts += [(y + step * 0.15, 0.0250, GRIP), (y + step * 0.35, 0.0252, GRIP),
                (y + step * 0.55, 0.0250, GRIP), (y + step * 0.70, 0.0232, GRIP), (y + step * 0.85, 0.0232, GRIP)]
    pts += [(g1 - 0.004, 0.0250, GRIP), (g1, 0.0236, GRIP)]
    # 端の玉（赤）
    pts += [(g1 + 0.0005, 0.0236, RED), (g1 + 0.004, 0.0275, RED)]
    c = g1 + 0.020
    for a in range(-60, 91, 15):
        s = math.radians(a)
        pts.append((c + BUTT_R * math.sin(s), BUTT_R * math.cos(s), RED))
    return pts


def revolve(name, profile, origin, axis, around, mirror=False):
    """輪郭を軸の周りに回した形。半径 0 の点は極（1 点）にする。mirror=True で反対側にも同じ形を付ける。"""
    axis = Vector(axis).normalized()
    up = Vector((0, 0, 1)) if abs(axis.z) < 0.9 else Vector((1, 0, 0))
    u = axis.cross(up).normalized()
    v = axis.cross(u).normalized()
    origin = Vector(origin)
    prof = profile
    if mirror:
        prof = [(-x, r, m) for x, r, m in reversed(profile)] + [p for p in profile if p[0] > 1e-9]
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    rings = []
    for x, r, m in prof:
        c = origin + axis * x
        if r < 1e-7:
            rings.append(([bm.verts.new(c)], m))
        else:
            rings.append(([bm.verts.new(c + (u * math.cos(2 * math.pi * i / around) + v * math.sin(2 * math.pi * i / around)) * r)
                           for i in range(around)], m))
    for (a, _), (b, m) in zip(rings, rings[1:]):
        if len(a) == 1 and len(b) == 1:
            continue
        for i in range(around):
            j = (i + 1) % around
            if len(a) == 1:
                f = bm.faces.new((a[0], b[j], b[i]))
            elif len(b) == 1:
                f = bm.faces.new((a[i], a[j], b[0]))
            else:
                f = bm.faces.new((a[i], a[j], b[j], b[i]))
            f.material_index = m
    for ring, m in (rings[0], rings[-1]):   # 開いた端はふさぐ
        if len(ring) > 1:
            f = bm.faces.new(ring)
            f.material_index = m
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    for s in SLOTS:
        o.data.materials.append(fc.mat(s))
    fc.smooth(o, 46)
    return o


def build():
    revolve("head", head_profile(), (0, HEAD_Y, HEAD_Z), (1, 0, 0), AROUND, mirror=True)
    # 持ち手：頭の真ん中から +Y へ。端の玉の下が床に着くよう少し下へ傾ける
    butt_c = GRIP_TO + 0.020
    drop = (FLOOR + BUTT_R) - HEAD_Z
    axis = Vector((0, math.sqrt(butt_c ** 2 - drop ** 2), drop)).normalized()
    revolve("handle", handle_profile(), (0, HEAD_Y, HEAD_Z), axis, AROUND_HANDLE)


PREVIEW_COLORS = {
    "fx_piko_red": ((0.86, 0.12, 0.10, 1), 0.35, 0.0),
    "fx_piko_yellow": ((1.00, 0.72, 0.06, 1), 0.35, 0.0),
    "fx_piko_white": ((0.92, 0.90, 0.86, 1), 0.45, 0.0),
    "fx_piko_blue": ((0.08, 0.32, 0.86, 1), 0.32, 0.0),
    "fx_piko_grip": ((1.00, 0.66, 0.04, 1), 0.70, 0.0),
}


def color_materials():
    for m in bpy.data.materials:
        if m.name not in PREVIEW_COLORS:
            continue
        col, rough, metal = PREVIEW_COLORS[m.name]
        m.use_nodes = True
        bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        bsdf.inputs["Base Color"].default_value = col
        bsdf.inputs["Roughness"].default_value = rough
        bsdf.inputs["Metallic"].default_value = metal
        m.diffuse_color = col


def setup_render_scene():
    sc = bpy.context.scene
    try:
        sc.render.engine = 'CYCLES'
    except TypeError as e:
        print("[hammer] engine:", e)
    sc.cycles.samples = 96
    sc.cycles.use_denoising = True
    sc.render.resolution_x, sc.render.resolution_y = 1600, 1000
    try:
        sc.view_settings.view_transform = 'Standard'
    except TypeError:
        pass
    world = bpy.data.worlds.new("hammer_world"); sc.world = world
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
    bg_env = nt.nodes.new("ShaderNodeBackground"); bg_env.inputs["Strength"].default_value = 0.6
    nt.links.new(env.outputs["Color"], bg_env.inputs["Color"])
    bg_cam = nt.nodes.new("ShaderNodeBackground"); bg_cam.inputs["Color"].default_value = (0.16, 0.15, 0.17, 1)
    lp = nt.nodes.new("ShaderNodeLightPath")
    mix = nt.nodes.new("ShaderNodeMixShader")
    nt.links.new(lp.outputs["Is Camera Ray"], mix.inputs[0])
    nt.links.new(bg_env.outputs[0], mix.inputs[1])
    nt.links.new(bg_cam.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs[0])
    bpy.ops.mesh.primitive_plane_add(size=4, location=(0, 0, FLOOR))
    floor = bpy.context.active_object
    floor.name = "preview_floor"
    fm = bpy.data.materials.new("preview_floor")
    fm.use_nodes = True
    fb = next(n for n in fm.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    fb.inputs["Base Color"].default_value = (0.55, 0.43, 0.32, 1)
    fb.inputs["Roughness"].default_value = 0.6
    floor.data.materials.append(fm)
    for name, loc, energy, size in (("key", (-0.6, 0.7, 0.9), 14, 0.6), ("fill", (0.9, -0.5, 0.4), 5, 0.7),
                                    ("rim", (0.1, -1.1, 0.5), 6, 0.5)):
        l = bpy.data.objects.new(name, bpy.data.lights.new(name, 'AREA'))
        l.data.energy = energy; l.data.size = size
        l.location = loc
        l.rotation_euler = (Vector((0, -0.05, FLOOR)) - l.location).to_track_quat('-Z', 'Y').to_euler()
        sc.collection.objects.link(l)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.lens = 60
    sc.collection.objects.link(cam)
    sc.camera = cam
    return cam


def look_from(cam, target, direction, dist):
    cam.location = Vector(target) + Vector(direction).normalized() * dist
    cam.rotation_euler = (Vector(target) - cam.location).to_track_quat('-Z', 'Y').to_euler()


def render(path):
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("[hammer] render", path)


def main():
    fc.reset()
    for s in SLOTS:
        fc.mat(s)
    build()
    o = fc.finish("hammer", OUT_DIR)
    lo = [min(v.co[i] for v in o.data.vertices) for i in range(3)]
    hi = [max(v.co[i] for v in o.data.vertices) for i in range(3)]
    print(f"[hammer] bounds min={tuple(round(x, 4) for x in lo)} max={tuple(round(x, 4) for x in hi)}")

    color_materials()
    cam = setup_render_scene()
    os.makedirs(os.path.dirname(BLEND), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND)
    print("[hammer] saved", BLEND)
    if "--no-render" in sys.argv:
        return
    os.makedirs(PREVIEW, exist_ok=True)
    old = os.path.join(PREVIEW, "hammer_claw.png")   # 金づちの版だけにあった絵
    if os.path.exists(old):
        os.remove(old)
    look_from(cam, (0.0, -0.05, -0.02), (0.55, 0.75, 0.75), 1.25)
    render(os.path.join(PREVIEW, "hammer_floor.png"))
    look_from(cam, (0.0, HEAD_Y, HEAD_Z), (0.9, -0.6, 0.45), 0.55)
    render(os.path.join(PREVIEW, "hammer_head.png"))


main()
