"""館（片付けバイト）の質感の絵。何度実行しても同じ絵（乱数の種は固定）。
プロジェクト直下で: python ArtSource/Mansion/make_mansion_art.py
出力: Assets/_Art/Mansion/  *_albedo（色）・*_normal（凹凸）・*_mg（R=金属、A=つや）
配色はコンセプト 01（綺麗な館）・06/07（ボロい館）：深い赤の壁紙と金の模様、赤い敷物に金の縁、クリーム色の木の飾り、紫の屋根、桃色がかった砂漠。
肖像画・風景画は仮の絵（Codex の本物が来たら Assets/_Art/Mansion/Paintings/ の同じ名前で差し替える。依頼は kuro2/image_requests.md）。
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "Treasure"))
from make_chest_art import noise, mix, img, normal, mg  # noqa: E402

OUT = os.path.join("Assets", "_Art", "Mansion")
PAINT = os.path.join(OUT, "Paintings")


def save(name, im, folder=OUT):
    im.save(os.path.join(folder, name))


def grid(h, w):
    y = np.linspace(0, 1, h, endpoint=False)[:, None] * np.ones((1, w))
    x = np.linspace(0, 1, w, endpoint=False)[None, :] * np.ones((h, 1))
    return x, y


def solid(h, w, c):
    return np.zeros((h, w, 3)) + np.array(c, dtype=float)


# ---------------------------------------------------------------- 壁紙（ダマスク柄）
def damask_mask(size, reps=2):
    """くり返しの模様（花の形のメダリオン + 間の小さな菱形）。0〜1。"""
    x, y = grid(size, size)
    u = (x * reps) % 1.0 - .5
    v = (y * reps) % 1.0 - .5
    # 半分ずらした格子（市松に並ぶ）
    u2 = ((x * reps + .5) % 1.0) - .5
    v2 = ((y * reps + .5) % 1.0) - .5
    def medallion(u, v):
        r = np.sqrt((u * 1.25) ** 2 + v ** 2)
        a = np.arctan2(v, u)
        petals = .26 + .07 * np.cos(a * 6) + .03 * np.cos(a * 12)
        outer = np.clip((petals - r) * 60, 0, 1)
        inner = np.clip((r - (petals - .045)) * 60, 0, 1)        # 縁取り
        core = np.clip((.07 - np.sqrt((u * 1.25) ** 2 + (v + .02) ** 2)) * 70, 0, 1)
        stem = np.clip((.012 - np.abs(u)) * 120, 0, 1) * np.clip((np.abs(v) - .26) * 40, 0, 1) * (np.abs(v) < .48)
        leaf = np.clip((.06 - np.sqrt((np.abs(u) - .09) ** 2 * 3 + (np.abs(v) - .33) ** 2 * 9)) * 50, 0, 1)
        return np.clip(outer * (.55 + .45 * inner) + core + stem + leaf, 0, 1)
    def diamond(u, v):
        d = np.abs(u) + np.abs(v) * 1.2
        return np.clip((.09 - d) * 60, 0, 1) + np.clip((.13 - d) * 60, 0, 1) * np.clip((d - .11) * 60, 0, 1)
    return np.clip(medallion(u, v) + diamond(u2, v2) * .9, 0, 1)


def wallpaper(size=1024):
    h = w = size
    m = damask_mask(size)
    base = solid(h, w, [.40, .055, .10])
    base *= (.88 + .2 * noise(h, w, 80, 4, 101))[..., None]
    gold = solid(h, w, [.62, .38, .15]) * (.85 + .3 * noise(h, w, 30, 3, 102))[..., None]
    rgb = mix(base, gold, m * .85)
    # 縦の細い地紋（織り目）
    x, _ = grid(h, w)
    rgb *= (.97 + .03 * np.sin(x * math.pi * 2 * 160))[..., None]
    # すす・日焼け（上ほど少し暗い）
    _, y = grid(h, w)
    rgb *= (.92 + .08 * y)[..., None]
    save("wallpaper_albedo.png", img(rgb))
    save("wallpaper_normal.png", normal(m * .35 + noise(h, w, 6, 2, 103) * .1, 2.0))
    save("wallpaper_mg.png", mg(m * .15, .18 + m * .28))
    return rgb, m


def wallpaper_torn(rgb, m, size=1024):
    """ボロい館の壁紙：はがれて下の板と漆喰が見える。しみと黒ずみ。"""
    h = w = size
    tear = noise(h, w, 90, 5, 111)
    hole = np.clip((tear - .6) * 10, 0, 1)
    edge = np.clip(1 - np.abs(tear - .6) * 25, 0, 1)      # はがれた縁（めくれて明るい）
    # 下地：縦の板と漆喰
    x, y = grid(h, w)
    board = (np.floor(x * 7) % 2)
    boards = mix(solid(h, w, [.36, .24, .15]), solid(h, w, [.28, .18, .11]), board)
    boards *= (.8 + .4 * noise(h * 6, w, 260, 3, 112)[::6, :])[..., None]
    plaster = solid(h, w, [.72, .63, .52]) * (.85 + .25 * noise(h, w, 40, 4, 113))[..., None]
    under = mix(plaster, boards, np.clip((noise(h, w, 120, 3, 114) - .45) * 4, 0, 1))
    out = rgb * (.78 + .1 * noise(h, w, 60, 4, 115))[..., None]           # 色あせ
    stain = np.clip((noise(h, w, 150, 4, 116) - .55) * 3, 0, 1)
    out = mix(out, solid(h, w, [.2, .1, .07]), stain * .4)
    # 上から垂れたしみ
    drip = np.clip((noise(h * 12, w, 900, 2, 117)[::12, :] - .62) * 5, 0, 1) * (1 - y) * .5
    out = mix(out, solid(h, w, [.18, .11, .08]), drip)
    out = mix(out, solid(h, w, [.86, .76, .6]), edge * .7)
    out = mix(out, under, hole)
    save("wallpaper_torn_albedo.png", img(out))
    save("wallpaper_torn_normal.png", normal(m * .3 - hole * .8 + edge * .5 + board * hole * .2, 3.0))
    save("wallpaper_torn_mg.png", mg(np.zeros((h, w)), .14 + m * .2 * (1 - hole)))


# ---------------------------------------------------------------- 床板
def floorboards(name, worn, seed, size=1024):
    """幅 18cm の板を 8 枚（1 枚の絵で 1.44m 四方）。板ごとに色と長さが違う。"""
    h = w = size
    planks = 8
    x, y = grid(h, w)
    row = np.floor(y * planks).astype(int)
    r = np.random.default_rng(seed)
    offsets = r.random(planks)
    lengths = r.uniform(.35, .7, planks)
    seg = np.floor((x + offsets[row]) / lengths[row]).astype(int)
    tone = (np.sin(row * 12.9898 + seg * 78.233) * 43758.5453) % 1.0
    long1 = noise(h * 6, w, 260, 4, seed + 1)[::6, :]
    rings = np.sin((y * planks * 3 + long1 * 4) * math.pi * 2) * .5 + .5
    base = mix(solid(h, w, [.50, .31, .17]), solid(h, w, [.30, .17, .09]), tone * .7 + rings * .3)
    # 継ぎ目（板の間の黒い線と端）
    fy = (y * planks) % 1.0
    fx = ((x + offsets[row]) / lengths[row]) % 1.0
    seam = np.clip(1 - np.minimum(fy, 1 - fy) * 90, 0, 1) + np.clip(1 - np.minimum(fx, 1 - fx) * lengths[row] * 400, 0, 1)
    seam = np.clip(seam, 0, 1)
    rgb = base * (1 - seam * .7)[..., None]
    nails = np.zeros((h, w))
    for p in range(planks):
        for k in range(6):
            cx = int(((k / 6 + r.random() * .05) % 1) * w); cy = int((p + .5) / planks * h)
            nails[max(0, cy - 3):cy + 3, max(0, cx - 3):cx + 3] = 1
    rgb = mix(rgb, solid(h, w, [.12, .1, .09]), nails * .8)
    wear = np.clip((noise(h, w, 70, 4, seed + 2) - .6) * 3, 0, 1)
    rgb = mix(rgb, rgb * 1.3, wear * .4)
    gloss = .42 + .1 * rings - .25 * seam
    if worn:
        dust = np.clip((noise(h, w, 100, 5, seed + 3) - .4) * 2, 0, 1)
        rgb = mix(rgb, solid(h, w, [.42, .36, .3]), dust * .55)
        grime = np.clip((noise(h, w, 30, 4, seed + 4) - .62) * 4, 0, 1)
        rgb = mix(rgb, solid(h, w, [.1, .07, .05]), grime * .5)
        gloss = gloss * .45 + .05
    save(f"{name}_albedo.png", img(rgb))
    save(f"{name}_normal.png", normal(rings * .15 - seam * .9 - nails * .3, 3.0))
    save(f"{name}_mg.png", mg(nails * .8, gloss))


# ---------------------------------------------------------------- 赤い敷物（u が長さ、v が幅 0〜1）
def carpet(name, torn, seed, size=1024):
    h = w = size
    x, y = grid(h, w)
    v = y
    base = solid(h, w, [.50, .06, .1]) * (.85 + .25 * noise(h, w, 14, 3, seed))[..., None]
    gold = solid(h, w, [.72, .5, .2])
    border = ((v > .05) & (v < .11)) | ((v > .89) & (v < .95))
    fine = ((v > .14) & (v < .155)) | ((v > .845) & (v < .86))
    # 縁の中の唐草（波線）
    wave = np.abs((v - .5) - .38 * np.sign(v - .5) - .0) < .02
    # 中の菱形の連続
    u = (x * 4) % 1.0 - .5
    vv = (v - .5) / .3
    d = np.abs(u) * 2 + np.abs(vv)
    diamond = (np.abs(d - .7) < .06) & (np.abs(vv) < 1)
    dot = (np.sqrt(u ** 2 + vv ** 2 * .25) < .06)
    motif = np.clip(border * 1.0 + fine * .9 + diamond * .8 + dot * .9, 0, 1).astype(float)
    rgb = mix(base, gold, motif * .9)
    edge = (v < .03) | (v > .97)
    rgb = mix(rgb, solid(h, w, [.3, .04, .06]), edge.astype(float))
    pile = noise(h, w, 3, 2, seed + 1)
    rgb *= (.9 + .15 * pile)[..., None]
    hm = pile * .3 + motif * .15
    if torn:
        worn = np.clip((noise(h, w, 50, 5, seed + 2) - .5) * 3, 0, 1)
        rgb = mix(rgb, solid(h, w, [.42, .3, .26]), worn * .6)          # すり切れて糸が見える
        holes = np.clip((noise(h, w, 70, 5, seed + 3) - .7) * 12, 0, 1)
        rgb = mix(rgb, solid(h, w, [.14, .09, .07]), holes)              # 穴（下の床の影）
        dirt = np.clip((noise(h, w, 120, 4, seed + 4) - .5) * 2, 0, 1)
        rgb = mix(rgb, solid(h, w, [.3, .22, .18]), dirt * .35)
        hm = hm - holes * .8
    save(f"{name}_albedo.png", img(rgb))
    save(f"{name}_normal.png", normal(hm, 2.5))
    save(f"{name}_mg.png", mg(motif * .3, .08 + motif * .15))


# ---------------------------------------------------------------- 外壁（下見板）・飾り・屋根・土台・砂
def siding(name, worn, seed, size=1024):
    h = w = size
    x, y = grid(h, w)
    rows = 5                      # 1m に 5 枚（20cm）
    fy = (y * rows) % 1.0
    shade = .78 + .22 * fy        # 板の下の端が影になる（重なり）
    paint = solid(h, w, [.52, .1, .15])
    wood = solid(h, w, [.46, .32, .2]) * (.8 + .4 * noise(h * 6, w, 300, 3, seed)[::6, :])[..., None]
    chip = np.clip((noise(h, w, 40, 5, seed + 1) - (.5 if worn else .7)) * 6, 0, 1)
    rgb = mix(paint * (.9 + .15 * noise(h, w, 60, 3, seed + 2))[..., None], wood, chip)
    rgb *= shade[..., None]
    lip = np.clip(1 - fy * 25, 0, 1)
    rgb *= (1 - lip * .45)[..., None]
    if worn:
        stain = np.clip((noise(h, w, 150, 4, seed + 3) - .5) * 2, 0, 1)
        rgb = mix(rgb, solid(h, w, [.2, .12, .1]), stain * .4)
    save(f"{name}_albedo.png", img(rgb))
    save(f"{name}_normal.png", normal(fy * .6 - lip * .8 - chip * .15, 3.0))
    save(f"{name}_mg.png", mg(np.zeros((h, w)), .3 - chip * .2))


def trim(name, worn, seed, size=512):
    h = w = size
    base = solid(h, w, [.9, .82, .66]) * (.92 + .12 * noise(h, w, 50, 4, seed))[..., None]
    grain = noise(h * 8, w, 300, 3, seed + 1)[::8, :]
    rgb = base * (.96 + .06 * grain)[..., None]
    chip = np.clip((noise(h, w, 30, 5, seed + 2) - (.55 if worn else .75)) * 6, 0, 1)
    rgb = mix(rgb, solid(h, w, [.42, .3, .2]), chip)
    dirt = np.clip((noise(h, w, 80, 4, seed + 3) - .5) * 2, 0, 1)
    rgb = mix(rgb, solid(h, w, [.4, .32, .26]), dirt * (.45 if worn else .15))
    save(f"{name}_albedo.png", img(rgb))
    save(f"{name}_normal.png", normal(grain * .2 - chip * .3, 2.5))
    save(f"{name}_mg.png", mg(np.zeros((h, w)), .45 - chip * .3 - dirt * .1))


def shingles(name, worn, seed, size=1024):
    """うろこ形の屋根板（1m に 6 段）。"""
    h = w = size
    x, y = grid(h, w)
    rows, cols = 6, 6
    ry = y * rows
    row = np.floor(ry)
    fx = (x * cols + (row % 2) * .5) % 1.0 - .5
    fy = ry % 1.0
    # 丸い下端：円の中なら手前の板
    circle = np.sqrt(fx ** 2 + (fy - .35) ** 2)
    scale_edge = np.clip(1 - np.abs(circle - .52) * 30, 0, 1) * (fy > .3)
    tone = (np.sin(row * 7.1 + np.floor(x * cols + (row % 2) * .5) * 3.7) * 9137.13) % 1.0
    rgb = mix(solid(h, w, [.36, .24, .42]), solid(h, w, [.24, .15, .3]), tone)
    rgb *= (.75 + .3 * fy)[..., None]
    rgb *= (1 - scale_edge * .5)[..., None]
    rgb *= (.9 + .2 * noise(h, w, 20, 3, seed))[..., None]
    if worn:
        missing = np.clip((noise(h, w, 60, 4, seed + 1) - .66) * 8, 0, 1)
        rgb = mix(rgb, solid(h, w, [.3, .22, .16]), missing)
        moss = np.clip((noise(h, w, 90, 4, seed + 2) - .55) * 3, 0, 1)
        rgb = mix(rgb, solid(h, w, [.4, .38, .3]), moss * .35)
    save(f"{name}_albedo.png", img(rgb))
    save(f"{name}_normal.png", normal(fy * .6 - scale_edge * .5, 3.0))
    save(f"{name}_mg.png", mg(np.zeros((h, w)), .28 + .1 * tone))


def stone(size=1024, seed=60):
    h = w = size
    x, y = grid(h, w)
    rows = 4
    row = np.floor(y * rows)
    fx = (x * 3 + (row % 2) * .5) % 1.0
    fy = (y * rows) % 1.0
    mortar = np.clip(1 - np.minimum(np.minimum(fx, 1 - fx) * 3, np.minimum(fy, 1 - fy)) * 40, 0, 1)
    tone = (np.sin(row * 4.1 + np.floor(x * 3 + (row % 2) * .5) * 9.3) * 4375.5) % 1.0
    rock = mix(solid(h, w, [.6, .46, .42]), solid(h, w, [.45, .34, .32]), tone)
    rock *= (.8 + .35 * noise(h, w, 25, 5, seed))[..., None]
    rgb = mix(rock, solid(h, w, [.32, .26, .24]), mortar)
    save("stone_albedo.png", img(rgb))
    save("stone_normal.png", normal(noise(h, w, 25, 5, seed) * .5 - mortar * .8, 3.5))
    save("stone_mg.png", mg(np.zeros((h, w)), .2 - mortar * .1))


def sand(size=1024, seed=70):
    h = w = size
    n1 = noise(h, w, 120, 5, seed)
    ripple = np.sin((grid(h, w)[1] * 30 + n1 * 6) * math.pi * 2) * .5 + .5
    rgb = mix(solid(h, w, [.78, .52, .42]), solid(h, w, [.66, .4, .34]), n1 * .8 + ripple * .2)
    pebbles = np.clip((noise(h, w, 5, 2, seed + 1) - .7) * 6, 0, 1)
    rgb = mix(rgb, solid(h, w, [.5, .34, .3]), pebbles * .6)
    save("sand_albedo.png", img(rgb))
    save("sand_normal.png", normal(ripple * .25 + pebbles * .5, 3.0))
    save("sand_mg.png", mg(np.zeros((h, w)), .12 + pebbles * .1))


def gilt(size=512, seed=80):
    """金の飾り（シャンデリア・額縁・燭台）。真鍮より明るく、くぼみに黒ずみ。"""
    h = w = size
    n1 = noise(h, w, 30, 4, seed)
    rgb = mix(solid(h, w, [.75, .5, .18]), solid(h, w, [1.0, .8, .42]), n1)
    dirt = np.clip((noise(h, w, 20, 3, seed + 1) - .6) * 3, 0, 1)
    rgb = mix(rgb, solid(h, w, [.3, .2, .08]), dirt * .5)
    save("gilt_albedo.png", img(rgb))
    save("gilt_normal.png", normal(n1 * .2, 2.0))
    save("gilt_mg.png", mg(np.ones((h, w)) * .95, .72 - dirt * .3))


def porcelain(size=1024, seed=90):
    """白地に青い花の磁器（壺と皿）。u が周り、v が高さ。"""
    h = w = size
    x, y = grid(h, w)
    rgb = solid(h, w, [.93, .93, .96])
    blue = np.zeros((h, w))
    # 帯
    for c in (.08, .16, .84, .92):
        blue += np.clip(1 - np.abs(y - c) * 120, 0, 1)
    # 花（6 つずつ 2 段）
    for row, cy in enumerate((.36, .62)):
        for k in range(6):
            cx = (k + (row * .5)) / 6
            dx = ((x - cx + .5) % 1.0) - .5
            dy = (y - cy) * 1.6
            r = np.sqrt(dx ** 2 + dy ** 2)
            a = np.arctan2(dy, dx)
            petal = .06 + .025 * np.cos(a * 8)
            blue += np.clip((petal - r) * 90, 0, 1) * .9
            blue += np.clip((.018 - r) * 200, 0, 1)
            blue += np.clip(1 - np.abs(r - .1) * 200, 0, 1) * .5
    # つる（波線）
    blue += np.clip(1 - np.abs(y - .5 - .03 * np.sin(x * math.pi * 2 * 6)) * 220, 0, 1) * .8
    blue = np.clip(blue, 0, 1)
    rgb = mix(rgb, solid(h, w, [.17, .25, .62]), blue)
    save("porcelain_albedo.png", img(rgb))
    save("porcelain_normal.png", normal(blue * .05, 1.0))
    save("porcelain_mg.png", mg(np.zeros((h, w)), .86 - blue * .1))


def plastic_bag(size=512, seed=95):
    h = w = size
    wr = noise(h, w, 12, 5, seed)
    rgb = solid(h, w, [.07, .07, .08]) * (.7 + .6 * wr)[..., None]
    save("trashbag_albedo.png", img(rgb))
    save("trashbag_normal.png", normal(wr, 6.0))
    save("trashbag_mg.png", mg(np.zeros((h, w)), .55 + .2 * wr))


def cobweb(size=512, seed=97):
    """クモの巣（白い線、透明の地）。隅に貼る三角の板に使う。"""
    im = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    r = np.random.default_rng(seed)
    cx, cy = 0, 0
    spokes = 9
    angles = [math.pi / 2 * (i + .5 * r.random()) / spokes for i in range(spokes + 1)]
    for a in angles:
        d.line([(cx, cy), (cx + math.cos(a) * size * 1.4, cy + math.sin(a) * size * 1.4)], fill=(255, 255, 255, 200), width=2)
    for k in range(1, 14):
        rr = k * size / 13 * (.9 + .2 * r.random())
        pts = [(cx + math.cos(a) * rr * (1 + .06 * r.random()), cy + math.sin(a) * rr * (1 + .06 * r.random())) for a in angles]
        for i in range(len(pts) - 1):
            mx = (pts[i][0] + pts[i + 1][0]) / 2 * .97; my = (pts[i][1] + pts[i + 1][1]) / 2 * .97
            d.line([pts[i], (mx, my), pts[i + 1]], fill=(255, 255, 255, 170), width=1)
    im = im.filter(ImageFilter.GaussianBlur(.6))
    im.save(os.path.join(OUT, "cobweb_albedo.png"))


# ---------------------------------------------------------------- 仮の絵（Codex の本物で差し替え）
def painting(name, kind, seed, w=768, h=1024):
    r = np.random.default_rng(seed)
    x, y = grid(h, w)
    if kind == "landscape":
        w, h = 1024, 704
        x, y = grid(h, w)
        sky = mix(solid(h, w, [.98, .62, .42]), solid(h, w, [.48, .34, .62]), (1 - y) ** 1.4)
        mesa_h = .52 + .12 * (np.abs(np.sin(x * 7 + 1)) > .6) + .05 * noise(h, w, 80, 3, seed)[0][None, :]
        ground = y > mesa_h
        rgb = mix(sky, solid(h, w, [.62, .3, .26]) * (.8 + .3 * noise(h, w, 30, 3, seed + 1))[..., None], ground.astype(float))
        floor_ = y > .78
        rgb = mix(rgb, solid(h, w, [.82, .5, .36]) * (.85 + .2 * noise(h, w, 20, 3, seed + 2))[..., None], floor_.astype(float))
        sun = np.clip((.07 - np.sqrt((x - .72) ** 2 + ((y - .42) * .7) ** 2)) * 60, 0, 1)
        rgb = mix(rgb, solid(h, w, [1, .9, .6]), sun)
    else:
        bg = mix(solid(h, w, [.18, .1, .12]), solid(h, w, [.4, .22, .2]), np.clip(1 - np.sqrt((x - .5) ** 2 + (y - .45) ** 2) * 1.6, 0, 1))
        rgb = bg
        lady = kind == "portrait_lady"
        coat = [.55, .35, .6] if lady else [.3, .22, .16]
        body = ((x - .5) ** 2 / .16 + (y - 1.05) ** 2 / .2) < 1
        rgb = mix(rgb, solid(h, w, coat) * (.8 + .3 * noise(h, w, 20, 3, seed))[..., None], body.astype(float))
        head = ((x - .5) ** 2 / .018 + (y - .4) ** 2 / .03) < 1
        rgb = mix(rgb, solid(h, w, [.92, .72, .58]), head.astype(float))
        hat_c = [.6, .3, .5] if lady else [.35, .25, .18]
        hat = ((np.abs(x - .5) < .2) & (np.abs(y - .25) < .02)) | ((np.abs(x - .5) < .1) & (y > .14) & (y < .25))
        rgb = mix(rgb, solid(h, w, hat_c), hat.astype(float))
        if not lady:
            stache = ((x - .5) ** 2 / .006 + (y - .47) ** 2 / .0004) < 1
            rgb = mix(rgb, solid(h, w, [.25, .15, .1]), stache.astype(float))
    # 筆の跡とニス
    strokes = noise(h, w, 6, 3, seed + 9)
    rgb = rgb * (.9 + .15 * strokes)[..., None]
    rgb = mix(rgb, solid(h, w, [.5, .38, .2]), np.full((h, w), .12))
    os.makedirs(PAINT, exist_ok=True)
    save(f"{name}.png", img(rgb), PAINT)


def main():
    os.makedirs(OUT, exist_ok=True)
    rgb, m = wallpaper()
    wallpaper_torn(rgb, m)
    floorboards("floorboards", False, 200)
    floorboards("floorboards_worn", True, 200)
    carpet("carpet", False, 300)
    carpet("carpet_torn", True, 300)
    siding("siding", False, 400)
    siding("siding_worn", True, 400)
    trim("trim", False, 500)
    trim("trim_worn", True, 500)
    shingles("shingles", False, 600)
    shingles("shingles_worn", True, 600)
    stone()
    sand()
    gilt()
    porcelain()
    plastic_bag()
    cobweb()
    painting("portrait_gentleman", "portrait_man", 1)
    painting("portrait_lady", "portrait_lady", 2)
    painting("landscape_mesa", "landscape", 3)
    painting("landscape_dusk", "landscape", 4)
    print("ok", OUT)


if __name__ == "__main__":
    main()


def window_light(w=64, h=256):
    """窓の光（夕方の外の光）。上は桃色がかった橙、下は明るい金色、縁は少し暗い。Unlit の窓ガラスに貼る。"""
    y = np.linspace(0, 1, h)[:, None] * np.ones((1, w))
    x = np.linspace(0, 1, w)[None, :] * np.ones((h, 1))
    top = np.array([1.0, .62, .42]); bottom = np.array([1.0, .9, .62])
    rgb = top[None, None, :] * (1 - y[..., None]) + bottom[None, None, :] * y[..., None]
    edge = 1 - .22 * (np.abs(x - .5) * 2) ** 3
    rgb = rgb * edge[..., None]
    img(rgb[::-1]).save(os.path.join(OUT, "window_light.png"))   # 画像の上 = v の 1（窓の上）


if __name__ == "__main__":
    window_light()   # main() のあとに作る（この関数は main より後ろで定義している）


# ---------------------------------------------------------------- Codex の絵（12/14 届いた本物）で置き替える
CODEX = os.path.join(os.path.dirname(__file__), "codex")


def _load_rgb(name):
    im = Image.open(os.path.join(CODEX, name)).convert("RGBA")
    a = np.asarray(im).astype(float) / 255
    return a[..., :3]   # 透けは使わない（クモの巣以外は不透明の絵）


def apply_codex():
    """ArtSource/Mansion/codex/ にある絵で、仮の絵を置き替える。壁紙と敷物は、凹凸・つやと「破れた版」もこの絵から作り直す。"""
    if not os.path.isdir(CODEX):
        return
    os.makedirs(PAINT, exist_ok=True)
    for n in ("portrait_gentleman", "portrait_lady", "landscape_mesa", "landscape_dusk"):
        p = os.path.join(CODEX, n + ".png")
        if os.path.exists(p):
            img(_load_rgb(n + ".png")).save(os.path.join(PAINT, n + ".png"))
    p = os.path.join(CODEX, "cobweb_albedo.png")
    if os.path.exists(p):
        Image.open(p).convert("RGBA").save(os.path.join(OUT, "cobweb_albedo.png"))
    p = os.path.join(CODEX, "wallpaper_albedo.png")
    if os.path.exists(p):
        rgb = _load_rgb("wallpaper_albedo.png")
        lum = rgb.mean(-1)
        m = np.clip((lum - np.percentile(lum, 55)) * 4, 0, 1)   # 明るい所＝金の模様
        save("wallpaper_albedo.png", img(rgb))
        save("wallpaper_normal.png", normal(m * .3 + noise(*lum.shape, 6, 2, 103) * .08, 2.0))
        save("wallpaper_mg.png", mg(m * .15, .18 + m * .28))
        wallpaper_torn(rgb, m, size=rgb.shape[0])
    p = os.path.join(CODEX, "carpet_albedo.png")
    if os.path.exists(p):
        rgb = _load_rgb("carpet_albedo.png")
        h, w = rgb.shape[:2]
        lum = rgb.mean(-1)
        motif = np.clip((lum - np.percentile(lum, 70)) * 4, 0, 1)
        pile = noise(h, w, 3, 2, 301)
        save("carpet_albedo.png", img(rgb))
        save("carpet_normal.png", normal(pile * .3 + motif * .15, 2.5))
        save("carpet_mg.png", mg(motif * .3, .08 + motif * .15))
        # 破れた版（すり切れ・穴・汚れ）
        worn = np.clip((noise(h, w, 50, 5, 302) - .5) * 3, 0, 1)
        out = mix(rgb, np.zeros((h, w, 3)) + [.42, .3, .26], worn * .6)
        holes = np.clip((noise(h, w, 70, 5, 303) - .7) * 12, 0, 1)
        out = mix(out, np.zeros((h, w, 3)) + [.14, .09, .07], holes)
        dirt = np.clip((noise(h, w, 120, 4, 304) - .5) * 2, 0, 1)
        out = mix(out, np.zeros((h, w, 3)) + [.3, .22, .18], dirt * .35)
        save("carpet_torn_albedo.png", img(out))
        save("carpet_torn_normal.png", normal(pile * .3 + motif * .15 - holes * .8, 2.5))
        save("carpet_torn_mg.png", mg(motif * .3 * (1 - holes), .08 + motif * .15))


if __name__ == "__main__":
    apply_codex()   # 仮の絵を作ったあとに、届いた本物で置き替える
