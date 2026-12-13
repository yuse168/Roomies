"""ショップの家具の形を作って FBX に書き出す（2026/12/05）。

    "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup --python ArtSource/Furniture/blender/build_furniture.py -- piggy_bank vending_machine

大きさは Unity の家具のプレハブ（Resources/RoomiesArt/Furniture/<id>.prefab の当たり判定の箱）に合わせる。Unity 側でも箱に合わせて置き直す。
Blender の中：Z が上、正面は -Y、原点は箱の真ん中。
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import furniture_common as fc  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Art", "Furniture", "Models")
R = math.radians


# ================================================================ 貯金箱（0.4 × 0.5 × 0.4。陶器のぶた）
def piggy_bank():
    fc.reset()
    body = fc.sphere("Body", .2, (0, .01, .02), "fx_ceramic", scale=(.95, 1.02, .86), segments=40, rings=20)
    fc.subsurf(body, 1)
    # 鼻（前に出た平たい円柱）と鼻の穴
    fc.cyl("Snout", .064, .06, (0, -.215, -.005), "fx_ceramic", verts=32, rot=(R(90), 0, 0), bevel_w=.018, seg=4)
    fc.cyl("Snout tip", .052, .006, (0, -.246, -.005), "fx_ceramic_dark", verts=32, rot=(R(90), 0, 0))
    for x in (-.02, .02):
        fc.sphere("Nostril", .011, (x, -.247, -.004), "fx_dark", scale=(1, .5, 1.3), segments=12, rings=8)
    # 目（黒くつやのある小さな玉）とほおの赤み
    for x in (-.072, .072):
        fc.sphere("Eye", .017, (x, -.188, .08), "fx_eye", segments=16, rings=10)
        fc.sphere("Eye glint", .005, (x - .006, -.203, .088), "fx_white", segments=8, rings=6)
        fc.sphere("Cheek", .03, (x * 1.45, -.19, .01), "fx_blush", scale=(1, .25, .7), segments=16, rings=8)
    # 耳（三角を前へ折る）
    for s in (-1, 1):
        ear = fc.cone("Ear", .055, .006, .075, (s * .098, -.09, .168), "fx_ceramic", verts=20, rot=(R(-35), R(s * 18), 0))
        ear.scale = (1, .45, 1)
        fc.cone("Ear inner", .036, .004, .05, (s * .098, -.1, .162), "fx_blush", verts=16, rot=(R(-35), R(s * 18), 0)).scale = (1, .25, 1)
    # 脚（短い円柱。先に小さな蹄）
    for x in (-.1, .1):
        for y in (-.115, .125):
            fc.cyl("Leg", .036, .07, (x, y, -.148), "fx_ceramic", verts=24, bevel_w=.012, seg=3)
            fc.cyl("Hoof", .033, .012, (x, y, -.186), "fx_ceramic_dark", verts=24, bevel_w=.004, seg=2)
    # しっぽ（くるっと巻く）
    pts = []
    for i in range(14):
        t = i / 13
        a = t * math.pi * 2.6
        pts.append((math.cos(a) * .022 * (1 - t * .4), .208 + t * .025, .05 + math.sin(a) * .022 * (1 - t * .4)))
    fc.tube("Tail", pts, .007, "fx_ceramic", segments=8)
    # 背中の硬貨の入れ口と、さしかけの硬貨
    fc.box("Slot rim", (.13, .036, .012), (0, .02, .188), "fx_ceramic_dark", bevel_w=.005, seg=2)
    fc.box("Slot", (.11, .016, .014), (0, .02, .19), "fx_dark")
    fc.cyl("Coin", .03, .006, (.02, .02, .214), "fx_gold", verts=32, rot=(R(90), 0, 0), bevel_w=.0015, seg=2)
    # お腹の花の絵付け（小さな花びら）
    # 体の表面（楕円の上）に乗せる：x .13・z .02 のあたりの前の面は y ≒ -0.153
    for i in range(5):
        a = i * math.pi * 2 / 5
        fc.sphere("Petal", .015, (.13 + math.cos(a) * .019, -.152, .02 + math.sin(a) * .019), "fx_paint", scale=(1, .3, 1), segments=10, rings=6)
    fc.sphere("Flower center", .009, (.13, -.156, .02), "fx_gold", scale=(1, .35, 1), segments=10, rings=6)
    return fc.finish("piggy_bank", OUT)


# ================================================================ 自販機（1 × 0.7 × 2。正面に飲み物の窓と操作盤）
def vending_machine():
    fc.reset()
    W, D, H = .96, .64, 2.0
    fy = -D / 2   # 正面の面
    cab = fc.box("Cabinet", (W, D, H - .06), (0, 0, -.03), "fx_body", bevel_w=.03, seg=3)
    fc.box("Top cap", (W + .02, D + .02, .06), (0, 0, H / 2 - .03), "fx_trim", bevel_w=.02, seg=3)
    for sx in (-1, 1):
        for sy in (-1, 1):
            fc.box("Corner trim", (.03, .03, H - .1), (sx * (W / 2 - .005), sy * (D / 2 - .005), -.02), "fx_trim", bevel_w=.01)
    # 上の光る看板（絵はラベルの板）
    fc.box("Header frame", (.94, .05, .24), (0, fy - .02, .86), "fx_trim_dark", bevel_w=.012)
    fc.plane("Label header", .88, .19, (0, fy - .047, .86), "fx_header", rot=(R(90), 0, R(0)))
    # 飲み物の窓：本体を 18cm 掘り込み、奥に明るい板・棚・飲み物・値段のボタン。ガラスは正面の面にそろえる
    wx, wz, ww, wh, depth = -.12, .27, .6, 1.08, .18
    win_cut = fc.box("Cut window", (ww, depth * 2, wh), (wx, fy, wz), "fx_dark")
    pick_cut = fc.box("Cut pickup", (.64, .24, .22), (-.06, fy, -.66), "fx_dark")
    fc.boolean_cut(cab, [win_cut, pick_cut])
    fc.box("Window frame top", (ww + .07, .03, .035), (wx, fy - .01, wz + wh / 2 + .017), "fx_trim_dark", bevel_w=.008)
    fc.box("Window frame bottom", (ww + .07, .03, .035), (wx, fy - .01, wz - wh / 2 - .017), "fx_trim_dark", bevel_w=.008)
    fc.box("Window frame left", (.035, .03, wh + .07), (wx - ww / 2 - .017, fy - .01, wz), "fx_trim_dark", bevel_w=.008)
    fc.box("Window frame right", (.035, .03, wh + .07), (wx + ww / 2 + .017, fy - .01, wz), "fx_trim_dark", bevel_w=.008)
    fc.box("Window back", (ww, .01, wh), (wx, fy + depth - .005, wz), "fx_light")
    for x in (wx - ww / 2 + .005, wx + ww / 2 - .005):
        fc.box("Window side", (.01, depth, wh), (x, fy + depth / 2, wz), "fx_shelf")
    rows = [wz + .34, wz + .0, wz - .34]
    cols = [wx - .25 + i * .1 for i in range(6)]
    iy = fy + .1   # 飲み物の奥行きの位置
    for r, z in enumerate(rows):
        fc.box("Shelf", (ww, depth - .01, .012), (wx, fy + depth / 2, z - .085), "fx_shelf", bevel_w=.003)
        fc.box("Shelf lip", (ww, .012, .03), (wx, fy + .02, z - .1), "fx_trim", bevel_w=.003)
        for c, x in enumerate(cols):
            kind = (r + c) % 3
            base = z - .079
            if kind == 2:
                # ペットボトル（胴・肩・首・ふた）
                fc.cyl("Can bottle", .027, .13, (x, iy, base + .065), f"fx_can{(r * 2 + c) % 6}", verts=14)
                fc.cone("Bottle shoulder", .027, .012, .035, (x, iy, base + .148), "fx_pet", verts=14)
                fc.cyl("Bottle cap", .012, .016, (x, iy, base + .172), "fx_cap", verts=10)
            else:
                # 缶（ふたとふちを少し細く）
                fc.cyl("Can", .03, .11, (x, iy, base + .055), f"fx_can{(r * 2 + c) % 6}", verts=14)
                fc.cyl("Can lid", .026, .008, (x, iy, base + .114), "fx_chrome", verts=14)
            fc.box("Price button", (.05, .012, .02), (x, fy + .01, z - .1), "fx_button")
            fc.box("Price tag", (.05, .004, .014), (x, fy + .02, z - .072), "fx_price")
    fc.box("Glass", (ww, .006, wh), (wx, fy + .004, wz), "fx_glass")
    # 操作盤（右）：表示・硬貨の入れ口・お札の入れ口・カードの読み取り・返却のレバー
    px = .33
    fc.box("Panel", (.25, .04, wh + .06), (px, fy - .02, wz), "fx_trim_dark", bevel_w=.015)
    fc.box("Display", (.16, .01, .06), (px, fy - .042, wz + .42), "fx_display", bevel_w=.004)
    fc.box("Coin plate", (.1, .012, .12), (px, fy - .045, wz + .25), "fx_chrome", bevel_w=.006)
    fc.box("Coin slot", (.008, .01, .045), (px, fy - .052, wz + .25), "fx_dark")
    fc.box("Bill slot", (.15, .016, .05), (px, fy - .046, wz + .08), "fx_chrome", bevel_w=.006)
    fc.box("Bill mouth", (.11, .01, .006), (px, fy - .055, wz + .08), "fx_dark")
    fc.cyl("Card reader", .045, .012, (px, fy - .046, wz - .12), "fx_card", verts=32, rot=(R(90), 0, 0), bevel_w=.004)
    fc.cyl("Return lever", .014, .07, (px + .05, fy - .07, wz - .3), "fx_chrome", verts=16, rot=(R(90), 0, 0), bevel_w=.004)
    fc.box("Return cup", (.09, .04, .07), (px - .04, fy - .05, wz - .45), "fx_dark", bevel_w=.01)
    # 取り出し口（下）：くぼみと、斜めのふた
    for z in (-.66 + .125, -.66 - .125):
        fc.box("Pickup frame", (.72, .03, .03), (-.06, fy - .01, z), "fx_trim_dark", bevel_w=.008)
    for x in (-.06 - .335, -.06 + .335):
        fc.box("Pickup frame", (.03, .03, .28), (x, fy - .01, -.66), "fx_trim_dark", bevel_w=.008)
    fc.box("Pickup back", (.64, .01, .22), (-.06, fy + .115, -.66), "fx_dark")
    fc.box("Pickup flap", (.62, .012, .2), (-.06, fy + .03, -.65), "fx_flap", bevel_w=.006, rot=(R(-12), 0, 0))
    fc.box("Kick plate", (W - .04, .02, .14), (0, fy - .006, -.93), "fx_trim_dark", bevel_w=.005)
    # 横の絵（ラベルの板）と脚
    fc.plane("Label side", D - .1, 1.3, (W / 2 + .002, 0, .1), "fx_side", rot=(R(90), 0, R(90)))
    fc.plane("Label side B", D - .1, 1.3, (-W / 2 - .002, 0, .1), "fx_side", rot=(R(90), 0, R(-90)))
    for x in (-.4, .4):
        for y in (-.26, .26):
            fc.cyl("Foot", .03, .04, (x, y, -H / 2 + .02), "fx_trim_dark", verts=16, bevel_w=.006)
    return fc.finish("vending_machine", OUT, keep_uv_names=("Can", "Label"))


BUILDERS = {"piggy_bank": lambda: piggy_bank(), "vending_machine": lambda: vending_machine()}
import build_furniture_more as more  # noqa: E402
for _k, _f in more.BUILDERS.items():
    BUILDERS[_k] = (lambda f: (lambda: f(OUT)))(_f)

if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else list(BUILDERS)
    for a in args:
        BUILDERS[a]()
