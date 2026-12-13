"""ショップの家具の形（残りの 10 品。2026/12/05）。build_furniture.py から読み込む。
寸法は Unity の家具の箱の座標（x = 横、y = 高さ、z = 奥行き。正面は +z、原点は箱の真ん中）で書き、U() で Blender の座標（x, -z, y）に直す。
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import furniture_common as fc  # noqa: E402

R = math.radians


def U(x, y, z):
    """Unity の箱の座標 → Blender の座標。"""
    return (x, -z, y)


def S(x, y, z):
    """Unity の大きさ（横・高さ・奥行き）→ Blender の大きさ。"""
    return (x, z, y)


def planar_uv(obj, r):
    """正面（Blender の -Y 向き）から見た平らな UV（-r〜r → 0〜1）。丸い文字盤に正方形の絵を貼る。"""
    import bpy  # noqa: F401
    me = obj.data
    if not me.uv_layers:
        me.uv_layers.new()
    uv = me.uv_layers.active.data
    mw = obj.matrix_world
    for loop in me.loops:
        co = mw @ me.vertices[loop.vertex_index].co
        uv[loop.index].uv = ((co.x - mw.translation.x) / (2 * r) + .5, (co.z - mw.translation.z) / (2 * r) + .5)


# ================================================================ エナドリ冷蔵庫（0.7 × 1.6 × 0.7。ガラス扉、中に缶 3 段）
def energy_drink_fridge(out):
    fc.reset()
    W, H, D = .66, 1.56, .64
    cab = fc.box("Cabinet", S(W, H, D), U(0, 0, 0), "fx_fridge", bevel_w=.03)
    cut = fc.box("Cut", S(W - .1, H - .3, .5), U(0, .06, D / 2), "fx_dark")
    fc.boolean_cut(cab, [cut])
    fc.box("Inner back", S(W - .1, H - .3, .01), U(0, .06, D / 2 - .24), "fx_light")
    for sx in (-1, 1):
        fc.box("Door frame side", S(.03, H - .26, .04), U(sx * (W / 2 - .03), .06, D / 2 + .01), "fx_trim_dark", bevel_w=.008)
    for sy in (-1, 1):
        fc.box("Door frame top", S(W - .04, .03, .04), U(0, .06 + sy * (H - .3) / 2, D / 2 + .01), "fx_trim_dark", bevel_w=.008)
    fc.box("Glass", S(W - .1, H - .3, .006), U(0, .06, D / 2 + .012), "fx_glass")
    fc.box("Handle", S(.025, .5, .03), U(W / 2 - .07, .1, D / 2 + .05), "fx_chrome", bevel_w=.01)
    for y in (-.1, .3):
        fc.box("Handle post", S(.02, .02, .04), U(W / 2 - .07, y, D / 2 + .03), "fx_chrome", bevel_w=.006)
    # 上の光る帯（絵）と下の通気口
    fc.box("Header", S(W - .04, .13, .03), U(0, H / 2 - .085, D / 2 + .005), "fx_trim_dark", bevel_w=.01)
    fc.plane("Label fridge", W - .1, .1, U(0, H / 2 - .085, D / 2 + .022), "fx_fridge_header", rot=(R(90), 0, 0))
    for i in range(6):
        fc.box("Vent", S(W - .16, .012, .01), U(0, -H / 2 + .05 + i * .025, D / 2 + .002), "fx_dark")
    # 棚と缶（3 段 × 4 列）
    for r, y in enumerate((.42, .07, -.28)):
        fc.box("Shelf", S(W - .12, .012, .4), U(0, y - .1, D / 2 - .2), "fx_shelf")
        for c in range(4):
            x = -.21 + c * .14
            for depth in (.0, .12):
                fc.cyl("Can", .033, .16, U(x, y - .014, D / 2 - .08 - depth), f"fx_ecan{(r + c) % 3}", verts=14)
                fc.cyl("Can lid", .029, .008, U(x, y + .07, D / 2 - .08 - depth), "fx_chrome", verts=14)
    for x in (-.27, .27):
        for z in (-.27, .27):
            fc.cyl("Foot", .025, .03, U(x, -H / 2 - .005, z), "fx_trim_dark", verts=12)
    return fc.finish("energy_drink_fridge", out, keep_uv_names=("Can", "Label"))


# ================================================================ コーヒーメーカー（0.4 × 0.6 × 0.4）
def coffee_maker(out):
    fc.reset()
    fc.box("Base", S(.36, .05, .29), U(0, -.275, .0), "fx_cm_body", bevel_w=.02)
    fc.box("Back column", S(.36, .5, .13), U(0, .0, -.08), "fx_cm_body", bevel_w=.03)
    fc.box("Top", S(.36, .1, .29), U(0, .245, .0), "fx_cm_body", bevel_w=.03)
    fc.box("Lid seam", S(.3, .006, .24), U(0, .297, .0), "fx_dark")
    fc.box("Tank window", S(.03, .26, .1), U(.181, .05, -.08), "fx_glass_tint", bevel_w=.008)
    fc.box("Spout", S(.08, .03, .08), U(0, .18, .045), "fx_dark", bevel_w=.01)
    fc.cyl("Warm plate", .1, .012, U(0, -.245, .045), "fx_dark", verts=32, bevel_w=.003)
    # ガラスのポット（下が広く、上が細い。中にコーヒー）
    prof_r = [.085, .095, .095, .088, .07, .062]
    prof_h = [-.24, -.22, -.15, -.09, -.05, -.02]
    for i in range(len(prof_r) - 1):
        fc.cone("Carafe", prof_r[i], prof_r[i + 1], prof_h[i + 1] - prof_h[i], U(0, (prof_h[i] + prof_h[i + 1]) / 2, .045), "fx_glass_tint", verts=28)
    fc.cyl("Coffee", .088, .07, U(0, -.205, .045), "fx_coffee", verts=28)
    fc.cyl("Carafe rim", .066, .02, U(0, -.01, .045), "fx_dark", verts=28, bevel_w=.004)
    fc.tube("Carafe handle", [U(.07, -.04, .045), U(.13, -.06, .045), U(.13, -.18, .045), U(.085, -.2, .045)], .012, "fx_dark")
    # 操作：ボタンと小さな表示
    fc.box("Panel", S(.12, .07, .02), U(.09, .245, .15), "fx_dark", bevel_w=.006)
    fc.cyl("Power button", .014, .012, U(.06, .245, .165), "fx_cm_button", verts=16, rot=(R(90), 0, 0))
    fc.box("Display", S(.05, .025, .006), U(.115, .245, .161), "fx_cm_display")
    for x in (-.15, .15):
        for z in (-.11, .11):
            fc.cyl("Foot", .015, .012, U(x, -.3, z), "fx_dark", verts=12)
    return fc.finish("coffee_maker", out)


# ================================================================ まねきねこ（0.4 × 0.6 × 0.4。白い陶器、赤い首輪と鈴、小判）
def lucky_cat(out):
    fc.reset()
    fc.box("Cushion", S(.36, .07, .34), U(0, -.265, 0), "fx_cushion", bevel_w=.03, seg=4)
    for x in (-.16, .16):
        for z in (-.15, .15):
            fc.sphere("Tassel", .016, U(x, -.24, z), "fx_gold", segments=12, rings=8)
    body = fc.sphere("Body", .16, U(0, -.1, 0), "fx_cat", scale=(1.05, 1.15, .95), segments=32, rings=16)
    head = fc.sphere("Head", .13, U(0, .135, .01), "fx_cat", scale=(1.08, .95, .95), segments=32, rings=16)
    for s in (-1, 1):
        fc.cone("Ear", .05, .006, .07, U(s * .075, .235, .0), "fx_cat", verts=16, rot=(0, R(s * 22), 0)).scale = (1, .55, 1)
        fc.cone("Ear inner", .034, .004, .05, U(s * .075, .232, .012), "fx_cat_pink", verts=12, rot=(0, R(s * 22), 0)).scale = (1, .3, 1)
        fc.sphere("Eye", .016, U(s * .045, .15, .118), "fx_eye", scale=(1, .5, 1.25), segments=12, rings=8)
        for k in (-1, 1):
            fc.box("Whisker", S(.07, .004, .004), U(s * .09, .105 + k * .012, .108), "fx_dark", rot=(0, R(s * k * 8), 0))
    fc.sphere("Nose", .012, U(0, .118, .125), "fx_cat_pink", scale=(1.2, .8, .8), segments=12, rings=8)
    # 上げた手（左）と、小判を持つ右手
    fc.tube("Raised arm", [U(-.1, -.03, .07), U(-.14, .04, .08), U(-.155, .12, .08)], .042, "fx_cat")
    fc.sphere("Raised paw", .05, U(-.155, .155, .08), "fx_cat", segments=16, rings=10)
    for k in (-1, 0, 1):
        fc.sphere("Paw pad", .011, U(-.155 + k * .018, .17, .125), "fx_cat_pink", scale=(1, .5, 1), segments=10, rings=6)
    fc.sphere("Paw", .05, U(.1, -.08, .13), "fx_cat", segments=16, rings=10)
    fc.cyl("Koban", .06, .012, U(0, -.11, .165), "fx_gold", verts=32, rot=(R(90), 0, 0), bevel_w=.004)
    fc.box("Koban mark", S(.05, .008, .004), U(0, -.11, .174), "fx_gold_dark")
    # 赤い首輪と金の鈴
    fc.cyl("Collar", .122, .025, U(0, .03, .01), "fx_red", verts=32, bevel_w=.006)
    fc.sphere("Bell", .028, U(0, .0, .12), "fx_gold", segments=16, rings=10)
    # 体のぶちと耳の中
    fc.sphere("Spot", .05, U(.09, .2, -.03), "fx_cat_spot", scale=(1, .9, .6), segments=16, rings=8)
    fc.sphere("Spot", .06, U(-.08, -.15, -.1), "fx_cat_spot", scale=(1, .8, .5), segments=16, rings=8)
    return fc.finish("lucky_cat", out)


# ================================================================ ミラーボール（直径 0.6。四角い鏡のタイル、上に吊り金具）
def disco_ball(out):
    fc.reset()
    import bpy
    import bmesh
    bpy.ops.mesh.primitive_uv_sphere_add(segments=28, ring_count=16, radius=.27, location=(0, 0, -.02))
    ball = bpy.context.active_object
    ball.name = "Ball"
    fc.assign(ball, "fx_mirror")
    # タイル：面ごとに内側へ少し縮め、すき間を暗い面にする
    bm = bmesh.new()
    bm.from_mesh(ball.data)
    faces = [f for f in bm.faces]
    res = bmesh.ops.inset_individual(bm, faces=faces, thickness=.004, depth=.003)
    grout_mat = len(ball.data.materials)
    ball.data.materials.append(fc.mat("fx_grout"))
    inner = set(res.get("faces", []))
    for f in bm.faces:
        if f not in faces:
            f.material_index = grout_mat
    bm.to_mesh(ball.data)
    bm.free()
    fc.cyl("Cap", .035, .03, (0, 0, .26), "fx_chrome", verts=20, bevel_w=.005)
    fc.cyl("Ring", .02, .006, (0, 0, .288), "fx_chrome", verts=16, rot=(R(90), 0, 0))
    fc.cyl("Chain", .005, .02, (0, 0, .3), "fx_chrome", verts=8)
    return fc.finish("disco_ball", out)


# ================================================================ アーケード台（0.8 × 1.8 × 0.8）
def arcade_machine(out):
    fc.reset()
    # 横の板（横から見た形：上が前へ出る）は押し出しで作る
    import bpy
    def side_panel(x):
        pts = [(-.4, -.9), (.4, -.9), (.4, -.18), (.3, .0), (.18, .55), (.38, .62), (.38, .9), (-.4, .9)]   # (z, y) Unity
        verts = [(x, -z, y) for z, y in pts]
        me = bpy.data.meshes.new("side")
        me.from_pydata(verts, [], [list(range(len(verts)))])
        o = bpy.data.objects.new("Side panel", me)
        bpy.context.collection.objects.link(o)
        bpy.context.view_layer.objects.active = o
        o.select_set(True)
        sol = o.modifiers.new("solid", 'SOLIDIFY'); sol.thickness = .04; sol.offset = 0
        fc.assign(o, "fx_arcade_side")
        fc.bevel(o, .01, 2)
        return o
    side_panel(-.38); side_panel(.38)
    fc.box("Back", S(.72, 1.8, .04), U(0, 0, -.38), "fx_arcade_body")
    fc.box("Lower front", S(.72, .72, .04), U(0, -.54, .38), "fx_arcade_body", bevel_w=.01)
    fc.box("Coin door", S(.24, .22, .02), U(0, -.5, .405), "fx_arcade_dark", bevel_w=.008)
    for x in (-.05, .05):
        fc.box("Coin slot", S(.02, .05, .01), U(x, -.46, .418), "fx_coin_glow")
    fc.box("Kick plate", S(.72, .1, .03), U(0, -.85, .39), "fx_chrome", bevel_w=.006)
    # 操作盤（少し斜め）
    fc.box("Control deck", S(.74, .08, .26), U(0, -.15, .36), "fx_arcade_dark", bevel_w=.012, rot=(R(-12), 0, 0))
    fc.cyl("Stick base", .03, .02, U(-.15, -.1, .38), "fx_arcade_dark", verts=16)
    fc.cyl("Stick", .009, .09, U(-.15, -.05, .38), "fx_chrome", verts=10)
    fc.sphere("Stick ball", .028, U(-.15, .005, .38), "fx_red", segments=16, rings=10)
    for i, (x, z) in enumerate(((.05, .4), (.13, .42), (.21, .4), (.05, .32), (.13, .34), (.21, .32))):
        fc.cyl("Button", .022, .02, U(x, -.105, z), f"fx_btn{i % 3}", verts=16, bevel_w=.004)
    # 画面（斜め）と枠、上の光る看板
    fc.box("Screen bezel", S(.66, .52, .04), U(0, .27, .14), "fx_arcade_dark", rot=(R(-12), 0, 0), bevel_w=.01)
    fc.plane("Label screen", .58, .44, U(0, .27, .165), "fx_arcade_screen", rot=(R(90 - 12), 0, 0))
    fc.box("Marquee box", S(.72, .26, .2), U(0, .77, .26), "fx_arcade_body", bevel_w=.01)
    fc.plane("Label marquee", .66, .2, U(0, .77, .362), "fx_arcade_marquee", rot=(R(90), 0, 0))
    fc.box("Top", S(.8, .03, .8), U(0, .905, 0), "fx_arcade_dark", bevel_w=.01)
    return fc.finish("arcade_machine", out, keep_uv_names=("Label",))


# ================================================================ かべ掛け時計（直径 0.5、厚さ 0.1。正面は +z）
def wall_clock(out):
    fc.reset()
    fc.cyl("Rim", .25, .06, U(0, 0, 0), "fx_clock_rim", verts=48, rot=(R(90), 0, 0), bevel_w=.012, seg=3)
    fc.cyl("Rim back", .235, .03, U(0, 0, -.035), "fx_clock_rim", verts=48, rot=(R(90), 0, 0))
    face = fc.cyl("Label face", .215, .004, U(0, 0, .032), "fx_clock_face", verts=48, rot=(R(90), 0, 0))
    planar_uv(face, .215)
    fc.box("Hour hand", S(.022, .11, .004), U(0, .045, .036), "fx_dark")
    fc.box("Minute hand", S(.014, .16, .004), U(.055, .02, .039), "fx_dark", rot=(0, R(70), 0))
    fc.box("Second hand", S(.004, .17, .003), U(-.03, -.05, .042), "fx_red", rot=(0, R(-30), 0))
    fc.cyl("Pin", .012, .016, U(0, 0, .044), "fx_gold", verts=16, rot=(R(90), 0, 0))
    fc.sphere("Glass", .215, U(0, 0, .03), "fx_glass", scale=(1, .1, 1), segments=40, rings=12)
    return fc.finish("wall_clock", out, keep_uv_names=("Label",))


# ================================================================ ふかふかベッド（1.1 × 0.45 × 2。頭は +z）
def comfy_bed(out):
    fc.reset()
    fc.box("Frame", S(1.1, .16, 2.0), U(0, -.12, 0), "fx_bed_wood", bevel_w=.02)
    fc.box("Headboard", S(1.1, .62, .07), U(0, .08, .965), "fx_bed_wood", bevel_w=.025, seg=4)
    fc.box("Headboard pad", S(.96, .38, .03), U(0, .14, .925), "fx_bed_pad", bevel_w=.015, seg=4)
    fc.box("Footboard", S(1.1, .26, .05), U(0, -.1, -.975), "fx_bed_wood", bevel_w=.02)
    for x in (-.5, .5):
        for z in (-.93, .93):
            fc.box("Leg", S(.07, .1, .07), U(x, -.25, z), "fx_bed_wood", bevel_w=.01)
    m = fc.box("Mattress", S(1.02, .2, 1.86), U(0, .04, -.01), "fx_sheet", bevel_w=.07, seg=5)
    fc.box("Duvet", S(1.06, .1, 1.2), U(0, .15, -.33), "fx_duvet", bevel_w=.05, seg=5)
    fc.box("Duvet fold", S(1.06, .06, .22), U(0, .2, .25), "fx_duvet_light", bevel_w=.03, seg=4)
    for x in (-.25, .25):
        p = fc.box("Pillow", S(.44, .12, .3), U(x, .19, .72), "fx_pillow", bevel_w=.055, seg=5)
        fc.subsurf(p, 1)
    return fc.finish("comfy_bed", out)


# ================================================================ トランポリン（直径 1.5、高さ 0.3）
def trampoline(out):
    fc.reset()
    import bpy
    # 外の輪（管）
    bpy.ops.mesh.primitive_torus_add(major_radius=.7, minor_radius=.025, major_segments=48, minor_segments=10, location=U(0, .06, 0))
    t = bpy.context.active_object; t.name = "Frame ring"; fc.assign(t, "fx_tramp_frame")
    # 黒いマット・青いふちのカバー
    fc.cyl("Mat", .58, .01, U(0, .06, 0), "fx_tramp_mat", verts=48)
    bpy.ops.mesh.primitive_torus_add(major_radius=.66, minor_radius=.06, major_segments=48, minor_segments=10, location=U(0, .085, 0))
    pad = bpy.context.active_object; pad.name = "Pad"; pad.scale = (1, 1, .35); fc.assign(pad, "fx_tramp_pad")
    # ばね（マットと輪をつなぐ）
    for i in range(24):
        a = i * math.pi * 2 / 24
        fc.cyl("Spring", .006, .1, U(math.cos(a) * .635, .055, math.sin(a) * .635), "fx_chrome", verts=6, rot=(0, R(90), -a))
    # 脚（W の形の 6 本）
    for i in range(6):
        a = i * math.pi * 2 / 6
        x, z = math.cos(a) * .66, math.sin(a) * .66
        fc.cyl("Leg", .018, .19, U(x, -.055, z), "fx_tramp_frame", verts=10)
        fc.cyl("Leg foot", .025, .02, U(x, -.145, z), "fx_dark", verts=10)
    return fc.finish("trampoline", out)


# ================================================================ 配達端末（0.6 × 1.2 × 0.5。画面・テンキー・カード・レシート）
def delivery_terminal(out):
    fc.reset()
    fc.box("Base", S(.6, .14, .5), U(0, -.53, 0), "fx_term_dark", bevel_w=.03)
    fc.box("Body", S(.56, 1.0, .3), U(0, 0, -.02), "fx_term_body", bevel_w=.04, seg=4)
    fc.box("Screen bezel", S(.48, .4, .03), U(0, .26, .14), "fx_term_dark", bevel_w=.015)
    fc.plane("Label screen", .42, .34, U(0, .26, .157), "fx_term_screen", rot=(R(90), 0, 0))
    fc.box("Keypad", S(.3, .2, .03), U(-.06, -.1, .14), "fx_term_dark", bevel_w=.01, rot=(R(-15), 0, 0))
    for r in range(4):
        for c in range(3):
            fc.box("Key", S(.06, .03, .016), U(-.15 + c * .09, -.04 - r * .042, .16 - r * .011), "fx_term_key", bevel_w=.004)
    fc.box("Card slot", S(.12, .03, .03), U(.17, -.1, .14), "fx_chrome", bevel_w=.006)
    fc.box("Receipt slot", S(.3, .03, .03), U(0, -.33, .14), "fx_chrome", bevel_w=.006)
    fc.box("Receipt", S(.2, .005, .06), U(0, -.36, .16), "fx_paper", rot=(R(25), 0, 0))
    fc.box("Lamp base", S(.2, .03, .06), U(0, .51, .04), "fx_term_dark", bevel_w=.008)
    fc.cyl("Lamp", .04, .07, U(0, .56, .04), "fx_term_lamp", verts=20, bevel_w=.01)
    fc.box("Logo plate", S(.2, .05, .01), U(0, -.25, .135), "fx_term_accent", bevel_w=.004)
    return fc.finish("delivery_terminal", out, keep_uv_names=("Label",))


# ================================================================ げんかんマット（1 × 0.05 × 0.6）
def welcome_mat(out):
    fc.reset()
    fc.box("Rubber", S(1.0, .02, .6), U(0, -.015, 0), "fx_mat_rubber", bevel_w=.01)
    m = fc.box("Coir", S(.94, .035, .54), U(0, .0, 0), "fx_mat_coir", bevel_w=.012)
    fc.plane("Label mat", .9, .5, U(0, .019, 0), "fx_mat_print")
    return fc.finish("welcome_mat", out, keep_uv_names=("Label",))


BUILDERS = {
    "energy_drink_fridge": energy_drink_fridge, "coffee_maker": coffee_maker, "lucky_cat": lucky_cat, "disco_ball": disco_ball,
    "arcade_machine": arcade_machine, "wall_clock": wall_clock, "comfy_bed": comfy_bed, "trampoline": trampoline,
    "delivery_terminal": delivery_terminal, "welcome_mat": welcome_mat,
}
