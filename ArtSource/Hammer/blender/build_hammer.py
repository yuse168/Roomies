"""友達を殴れるハンマー（PlayHammer）の見た目を作る（2026/12/09。家具 12 品と同じく Blender 5.3 をコマンドで動かす）。

    "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup --python ArtSource/Hammer/blender/build_hammer.py
    （-- --no-render で確かめる絵を省く）

作る物：
  ArtSource/Hammer/blender/hammer.blend  … 元のファイル（形・確かめる絵のカメラと明かり）
  Assets/_Art/Props/Hammer/hammer.fbx     … Unity で使う形（メッシュ名 "hammer"。書き出しの設定は家具と同じ：furniture_common.finish）
  ArtSource/Hammer/preview/hammer_*.png   … 確かめる絵（Cycles。色は仮）

形の決まり：
  ・Blender の中では Z が上、-Y が Unity の +Z。1 単位 = 1m。原点はプレハブのルート（PlayHammer）と同じ所。
  ・プレハブの当たり判定の箱（Unity で 幅 0.34 × 高さ 0.12 × 奥 0.68、中心 z 0.03）の中に収め、床に置いたとき
    （ルートが箱の真ん中なので、箱の底 = Blender の z -0.06）に頭の丸い面と持ち手の端が底に着くようにする。
  ・ハンマーは横に寝かせた向き（頭の打つ面と釘抜きが ±X、持ち手が Y、頭の横の面が上下）。持ったときもこの向きのまま
    前へ突き出す（振る処理は Visual を X 軸で回すだけ）。
  ・家にある釘抜き付きの金づち。下の数字は実物に近い 42cm で作り、最後に床の高さを基準に GAME_SCALE 倍する（全長 54cm）。
    持つと 2m 先に浮かぶので、実物の大きさだと小さく見えるため（家具と同じデフォルメ寄りの太さ）。
    持ち手は木（だ円の断面で、首は細く握りは太く、端は少し広がる）。端は赤く塗り、ひもの穴がある。
    頭は鋼（八角の首 → 丸い打つ面。面のふちは大きく面取り。反対は曲がった二股の釘抜き）。上の面に持ち手の木口とくさび。
  ・材質の枠：fx_hammer_wood（木）・fx_hammer_paint（赤い塗り）・fx_hammer_steel（頭）・fx_hammer_polish（磨いた面とくさび）。
    Unity の材質は RoomiesHammerBuilder の表（部屋と同じテンプレの子。物体の座標で模様を貼るので UV は Smart UV のまま）。
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Furniture", "blender"))
import furniture_common as fc  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "_Art", "Props", "Hammer")
BLEND = os.path.join(ROOT, "ArtSource", "Hammer", "blender", "hammer.blend")
PREVIEW = os.path.join(ROOT, "ArtSource", "Hammer", "preview")

FLOOR = -0.06          # 当たり判定の箱の底（Blender の z）
HEAD_Y = -0.205        # 頭の真ん中（持ち手の向き）
HEAD_H = 0.064         # 頭の高さ（持ち手の向き）
HEAD_T = 0.036         # 頭の厚さ（寝かせたときの上下）
FACE_R = 0.0205        # 打つ面の半径
ZC = FLOOR + FACE_R    # 頭の真ん中の高さ（打つ面の下が床に着く）
BUTT_Y = 0.18          # 持ち手の端
PAINT_FROM = 0.100     # ここから端まで赤く塗る
GAME_SCALE = 1.3       # 最後に全体を大きくする（床の高さと箱の中心を基準。当たり判定の箱の中に収まる）
SCALE_PIVOT = (0.0, -0.03, -0.06)
HOLE_Y = 0.158         # ひもの穴

# 持ち手の断面（y, X 方向の半径, Z 方向の半径）。間はなめらかにつなぐ
HANDLE_KEYS = [
    (HEAD_Y - 0.030, 0.0125, 0.0094),   # 頭の中（見えない）
    (HEAD_Y + 0.026, 0.0125, 0.0094),   # 頭の下の面
    (HEAD_Y + 0.036, 0.0142, 0.0108),   # 頭の下の付け根（少しふくらむ）
    (HEAD_Y + 0.090, 0.0124, 0.0097),   # 首（いちばん細い）
    (0.035, 0.0170, 0.0122),
    (0.115, 0.0186, 0.0134),            # 握り
    (0.150, 0.0178, 0.0129),            # 少しくびれる
    (0.170, 0.0196, 0.0143),            # 端の広がり
]
BUTT_ROUND = 0.0085                     # 端の丸み（y 方向の長さ）
AROUND = 28                             # 持ち手の周りの分割


def smoothstep(t):
    return t * t * (3 - 2 * t)


def handle_radius(y):
    keys = HANDLE_KEYS
    if y <= keys[0][0]:
        return keys[0][1], keys[0][2]
    for (y0, a0, b0), (y1, a1, b1) in zip(keys, keys[1:]):
        if y <= y1:
            t = smoothstep((y - y0) / (y1 - y0))
            return a0 + (a1 - a0) * t, b0 + (b1 - b0) * t
    return keys[-1][1], keys[-1][2]


def handle_z(y):
    """持ち手の芯の高さ。端の下が床に着くよう、まっすぐのまま少し傾ける。"""
    y0, y1 = HEAD_Y + 0.036, 0.170
    z1 = FLOOR + HANDLE_KEYS[-1][2]
    return ZC + (z1 - ZC) * (y - y0) / (y1 - y0)


def section(rx, rz, n=AROUND, power=2.3):
    """少し角ばっただ円（スーパー楕円）。持ち手らしく横が平らぎみ。"""
    pts = []
    for i in range(n):
        a = 2 * math.pi * i / n
        c, s = math.cos(a), math.sin(a)
        x = rx * math.copysign(abs(c) ** (2 / power), c)
        z = rz * math.copysign(abs(s) ** (2 / power), s)
        pts.append((x, z))
    return pts


def build_handle(wood, paint):
    me = bpy.data.meshes.new("handle")
    bm = bmesh.new()
    ys = []
    y = HANDLE_KEYS[0][0]
    while y < HANDLE_KEYS[-1][0]:
        ys.append(y)
        step = 0.004 if (HEAD_Y + 0.02 < y < HEAD_Y + 0.05 or abs(y - PAINT_FROM) < 0.006 or y > 0.14) else 0.009
        y += step
    ys.append(HANDLE_KEYS[-1][0])
    # 塗りの境目：同じ高さに 2 つの輪（塗りの側を 0.35mm 太くして、塗った厚みを見せる）
    if PAINT_FROM not in ys:
        ys.append(PAINT_FROM)
    ys.sort()
    rings, paint_ring = [], []
    for y in ys:
        rx, rz = handle_radius(y)
        for painted in ((False, True) if abs(y - PAINT_FROM) < 1e-6 else (y > PAINT_FROM,)):
            d = 0.00035 if painted else 0
            z0 = handle_z(y)
            rings.append([bm.verts.new((x, y, z0 + z)) for x, z in section(rx + d, rz + d)])
            paint_ring.append(painted)
    # 端の丸み（だ円の輪をだんだん小さく）
    rx, rz = handle_radius(HANDLE_KEYS[-1][0])
    for k in range(1, 6):
        a = (math.pi / 2) * k / 6
        y = HANDLE_KEYS[-1][0] + BUTT_ROUND * math.sin(a)
        s = math.cos(a)
        d = 0.00035
        rings.append([bm.verts.new((x, y, handle_z(y) + z)) for x, z in section((rx + d) * s, (rz + d) * s)])
        paint_ring.append(True)
    tip = bm.verts.new((0, HANDLE_KEYS[-1][0] + BUTT_ROUND, handle_z(HANDLE_KEYS[-1][0] + BUTT_ROUND)))
    first = bm.faces.new(list(reversed(rings[0])))   # 頭の中の端（見えないが閉じておく）
    first.material_index = 0
    for r0, r1, p in zip(rings, rings[1:], paint_ring[1:]):
        for i in range(AROUND):
            j = (i + 1) % AROUND
            f = bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
            f.material_index = 1 if p else 0
    for i in range(AROUND):
        f = bm.faces.new((rings[-1][i], rings[-1][(i + 1) % AROUND], tip))
        f.material_index = 1
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-7)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new("handle", me)
    bpy.context.scene.collection.objects.link(o)
    o.data.materials.append(wood)
    o.data.materials.append(paint)
    for p in me.polygons:
        p.use_smooth = True
    # ひもの穴（上下に抜ける）
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=0.0042, depth=0.08, location=(0, HOLE_Y, handle_z(HOLE_Y)))
    cutter = bpy.context.active_object
    fc.boolean_cut(o, [cutter])
    fc.smooth(o, 50)
    return o


def build_claw():
    """釘抜き：頭から曲がって細くなる板を断面でつなぐ。あとで二股に切る。"""
    me = bpy.data.meshes.new("claw")
    bm = bmesh.new()
    n_path, n_sec = 22, 20
    path = []
    for k in range(n_path + 1):
        t = k / n_path
        x = -0.018 - 0.092 * t
        y = HEAD_Y - 0.004 + 0.034 * t ** 1.8          # 持ち手の側へ曲がる
        path.append(Vector((x, y, ZC)))
    rings = []
    for k, p in enumerate(path):
        t = k / n_path
        tan = (path[min(k + 1, n_path)] - path[max(k - 1, 0)]).normalized()
        nrm = Vector((-tan.y, tan.x, 0))               # 道の横（XY の面の中）
        half_w = 0.0175 - 0.0035 * t                    # Z 方向の幅の半分
        half_t = 0.0130 * (1 - t) ** 0.85 + 0.0016      # 厚さの半分（先は薄い刃）
        # 断面：角を丸めた四角（上下の面は平ら）
        ring = []
        for i in range(n_sec):
            a = 2 * math.pi * i / n_sec
            c, s = math.cos(a), math.sin(a)
            e = 2 / 3.2
            u = half_t * math.copysign(abs(c) ** e, c)
            v = half_w * math.copysign(abs(s) ** e, s)
            ring.append(bm.verts.new(p + nrm * u + Vector((0, 0, v))))
        rings.append(ring)
    bm.faces.new(list(reversed(rings[0])))
    for r0, r1 in zip(rings, rings[1:]):
        for i in range(n_sec):
            j = (i + 1) % n_sec
            bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new("claw", me)
    bpy.context.scene.collection.objects.link(o)
    fc.assign(o, "fx_hammer_steel")
    # 二股の切れ目：先へ行くほど開く V の形（上下 Z に開く）。持ち手の向きには突き抜ける
    cbm = bmesh.new()
    x0, x1 = -0.050, -0.125
    w0, w1 = 0.0006, 0.0075
    ylo, yhi = HEAD_Y - 0.04, HEAD_Y + 0.07
    vs = []
    for y in (ylo, yhi):
        vs += [cbm.verts.new((x0, y, ZC - w0)), cbm.verts.new((x1, y, ZC - w1)),
               cbm.verts.new((x1, y, ZC + w1)), cbm.verts.new((x0, y, ZC + w0))]
    a, b = vs[:4], vs[4:]
    cbm.faces.new(a)
    cbm.faces.new(list(reversed(b)))
    for i in range(4):
        j = (i + 1) % 4
        cbm.faces.new((a[i], b[i], b[j], a[j]))
    bmesh.ops.recalc_face_normals(cbm, faces=cbm.faces)
    cme = bpy.data.meshes.new("slot")
    cbm.to_mesh(cme)
    cbm.free()
    cutter = bpy.data.objects.new("slot", cme)
    bpy.context.scene.collection.objects.link(cutter)
    fc.boolean_cut(o, [cutter])
    fc.smooth(o, 38)
    return o


def build_head():
    parts = []
    # 胴（持ち手が入る所）。角は丸く
    body = fc.box("head_body", (0.050, HEAD_H, HEAD_T), (0, HEAD_Y, ZC), "fx_hammer_steel", bevel_w=0.0085, seg=5)
    fc.smooth(body, 40)
    parts.append(body)
    # 胴から首へのつなぎ（なだらかに細く）
    parts.append(fc.cone("head_neck_base", 0.0176, 0.0168, 0.014, (0.030, HEAD_Y, ZC), "fx_hammer_steel",
                         verts=32, rot=(0, math.radians(90), 0)))
    # 八角の首（面は少し丸める）
    neck = fc.cone("head_neck", 0.0184, 0.0160, 0.050, (0.061, HEAD_Y, ZC), "fx_hammer_steel",
                   verts=8, rot=(math.radians(22.5), math.radians(90), 0))
    fc.bevel(neck, 0.0022, 3, angle=30)
    parts.append(neck)
    # 打つ面のつば（ふちを大きく面取り）
    collar = fc.cyl("head_face", FACE_R, 0.022, (0.095, HEAD_Y, ZC), "fx_hammer_steel", verts=40,
                    rot=(0, math.radians(90), 0), bevel_w=0.0032, seg=4)
    parts.append(collar)
    # 磨いた打つ面（少しふくらんだ円盤）
    face = fc.sphere("head_face_polish", 0.0178, (0.1048, HEAD_Y, ZC), "fx_hammer_polish", scale=(0.12, 1, 1), segments=40, rings=12)
    parts.append(face)
    # 首とつばの間の細い溝のふち（つばの付け根）
    parts.append(fc.cyl("head_face_ring", 0.0172, 0.004, (0.0835, HEAD_Y, ZC), "fx_hammer_steel", verts=40,
                        rot=(0, math.radians(90), 0), bevel_w=0.0012, seg=2))
    # 上の面：持ち手の木口と鋼のくさび
    top = HEAD_Y - HEAD_H / 2
    parts.append(fc.cyl("head_eye_wood", 1, 0.0016, (0, top - 0.0002, ZC), "fx_hammer_wood", verts=28,
                        rot=(math.radians(90), 0, 0)))
    parts[-1].scale = (0.0128, 0.0094, 1)
    wedge = fc.box("head_wedge", (0.0034, 0.0024, 0.0175), (0, top - 0.0009, ZC), "fx_hammer_polish",
                   bevel_w=0.0008, seg=2, rot=(0, math.radians(32), 0))
    parts.append(wedge)
    parts.append(build_claw())
    return parts


PREVIEW_COLORS = {
    "fx_hammer_wood": ((0.78, 0.50, 0.27, 1), 0.45, 0.0),
    "fx_hammer_paint": ((0.80, 0.17, 0.14, 1), 0.30, 0.0),
    "fx_hammer_steel": ((0.30, 0.32, 0.35, 1), 0.38, 1.0),
    "fx_hammer_polish": ((0.86, 0.87, 0.89, 1), 0.18, 1.0),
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
    # 床（影を見るため）
    bpy.ops.mesh.primitive_plane_add(size=3, location=(0, 0, FLOOR))
    floor = bpy.context.active_object
    floor.name = "preview_floor"
    fm = bpy.data.materials.new("preview_floor")
    fm.use_nodes = True
    fb = next(n for n in fm.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    fb.inputs["Base Color"].default_value = (0.55, 0.43, 0.32, 1)
    fb.inputs["Roughness"].default_value = 0.6
    floor.data.materials.append(fm)
    for name, loc, energy, size in (("key", (-0.5, 0.6, 0.7), 9, 0.5), ("fill", (0.7, -0.4, 0.3), 3, 0.6),
                                    ("rim", (0.1, -0.9, 0.4), 4, 0.4)):
        l = bpy.data.objects.new(name, bpy.data.lights.new(name, 'AREA'))
        l.data.energy = energy; l.data.size = size
        l.location = loc
        l.rotation_euler = (Vector((0, -0.03, FLOOR)) - l.location).to_track_quat('-Z', 'Y').to_euler()
        sc.collection.objects.link(l)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.lens = 70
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
    wood, paint = fc.mat("fx_hammer_wood"), fc.mat("fx_hammer_paint")
    fc.mat("fx_hammer_steel"); fc.mat("fx_hammer_polish")
    build_handle(wood, paint)
    build_head()
    # くり抜いた穴の面に空の材質の枠が付くことがあるので、その部品のはじめの材質にする（穴の中は木・鋼のまま）
    for ob in bpy.context.scene.objects:
        if ob.type != 'MESH':
            continue
        base = next((m for m in ob.data.materials if m is not None), None)
        for i, m in enumerate(ob.data.materials):
            if m is None:
                ob.data.materials[i] = base
    from mathutils import Matrix
    S = Matrix.Translation(SCALE_PIVOT) @ Matrix.Scale(GAME_SCALE, 4) @ Matrix.Translation([-c for c in SCALE_PIVOT])
    for ob in bpy.context.scene.objects:
        if ob.type == 'MESH':
            ob.matrix_world = S @ ob.matrix_world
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
    target = (0.0, -0.03, ZC)
    look_from(cam, target, (0.55, 0.75, 0.75), 0.98)
    render(os.path.join(PREVIEW, "hammer_floor.png"))
    look_from(cam, (0.0, -0.265, ZC), (0.9, -0.55, 0.45), 0.46)
    render(os.path.join(PREVIEW, "hammer_head.png"))
    look_from(cam, (-0.08, -0.265, ZC), (-0.8, -0.3, 0.75), 0.46)
    render(os.path.join(PREVIEW, "hammer_claw.png"))


main()
