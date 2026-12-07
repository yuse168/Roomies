"""書き出した FBX を読み込んで、形を確かめる絵を描く（Workbench。色は材質の名前から仮に付ける）。

    blender.exe -b --factory-startup --python ArtSource/Furniture/blender/preview.py -- piggy_bank vending_machine
絵は ArtSource/Furniture/preview/<id>.png（Git の対象。前と後を比べるため）。
"""
import math
import os
import sys
import bpy
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
MODELS = os.path.join(ROOT, "Assets", "_Art", "Furniture", "Models")
OUT = os.path.join(ROOT, "ArtSource", "Furniture", "preview")
COLORS = {
    "ceramic": (.95, .62, .7), "ceramic_dark": (.85, .45, .55), "dark": (.08, .07, .08), "eye": (.02, .02, .03), "white": (1, 1, 1),
    "blush": (1, .45, .55), "gold": (.95, .75, .25), "paint": (1, .95, .9), "body": (.85, .25, .25), "trim": (.9, .9, .92),
    "trim_dark": (.18, .18, .2), "header": (.4, .75, 1), "light": (.95, .97, 1), "shelf": (.75, .75, .78), "chrome": (.8, .8, .85),
    "button": (.3, .7, 1), "price": (.98, .98, .9), "pet": (.7, .9, 1), "cap": (.9, .3, .3), "glass": (.6, .8, .9), "display": (.2, 1, .5),
    "card": (.3, .5, 1), "flap": (.12, .12, .14), "side": (.95, .5, .4),
    "fridge": (.12, .12, .14), "fridge_header": (.3, 1, .4), "ecan0": (.1, .9, .3), "ecan1": (.1, .1, .1), "ecan2": (.2, .6, 1),
    "cm_body": (.15, .15, .17), "glass_tint": (.5, .6, .65), "coffee": (.25, .12, .05), "cm_button": (.2, .8, 1), "cm_display": (.3, 1, .5),
    "cushion": (.8, .15, .2), "cat": (.98, .97, .94), "cat_pink": (1, .6, .7), "gold_dark": (.6, .45, .1), "red": (.85, .1, .12),
    "cat_spot": (.25, .2, .18), "mirror": (.85, .88, .95), "grout": (.15, .15, .17), "arcade_side": (.3, .15, .6),
    "arcade_body": (.1, .1, .12), "arcade_dark": (.05, .05, .06), "coin_glow": (1, .5, .1), "btn0": (1, .2, .2), "btn1": (.2, .6, 1),
    "btn2": (1, .85, .2), "arcade_screen": (.2, .3, .9), "arcade_marquee": (1, .4, .8), "clock_rim": (.55, .35, .2),
    "clock_face": (.98, .96, .9), "bed_wood": (.6, .42, .28), "bed_pad": (.85, .78, .7), "sheet": (.96, .96, .96),
    "duvet": (.45, .62, .85), "duvet_light": (.9, .93, .98), "pillow": (.98, .98, .98), "tramp_frame": (.6, .62, .66),
    "tramp_mat": (.05, .05, .06), "tramp_pad": (.2, .5, .95), "term_dark": (.12, .13, .15), "term_body": (.9, .9, .92),
    "term_screen": (.2, .6, 1), "term_key": (.8, .8, .82), "paper": (1, 1, .97), "term_lamp": (1, .6, .1), "term_accent": (1, .45, .1),
    "mat_rubber": (.12, .12, .12), "mat_coir": (.65, .45, .25), "mat_print": (.3, .2, .12),
}


def color_for(name):
    key = name.replace("fx_", "")
    if key.startswith("can"):
        i = int(key[3:] or 0)
        return [(.9, .2, .2), (.2, .5, .9), (.95, .8, .2), (.3, .75, .4), (.95, .5, .15), (.6, .3, .8)][i % 6]
    return COLORS.get(key, (.7, .7, .7))


def render(item_id):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(MODELS, item_id + ".fbx"))
    objs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    for o in objs:
        for m in o.data.materials:
            c = color_for(m.name)
            m.diffuse_color = (c[0], c[1], c[2], 1)
    mn = Vector((1e9, 1e9, 1e9)); mx = -mn
    for o in objs:
        for v in o.bound_box:
            w = o.matrix_world @ Vector(v)
            mn = Vector(map(min, mn, w)); mx = Vector(map(max, mx, w))
    c = (mn + mx) / 2; size = (mx - mn).length
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    bpy.context.scene.collection.objects.link(cam)
    d = Vector((.75, -1.3, .55)).normalized() * size * 1.5
    cam.location = c + d
    cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.camera = cam
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'STUDIO'
    sc.display.shading.color_type = 'MATERIAL'
    sc.display.shading.show_cavity = True
    sc.display.shading.show_shadows = True
    sc.render.resolution_x = 900; sc.render.resolution_y = 900
    sc.render.film_transparent = False
    os.makedirs(OUT, exist_ok=True)
    sc.render.filepath = os.path.join(OUT, item_id + ".png")
    bpy.ops.render.render(write_still=True)
    print("[preview]", sc.render.filepath, "size", tuple(round(x, 3) for x in (mx - mn)))


args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
for a in args:
    render(a)
