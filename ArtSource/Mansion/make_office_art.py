"""館の送迎受付（MansionOffice）の絵を作る。何度実行しても同じ絵。
プロジェクト直下で: python ArtSource/Mansion/make_office_art.py
出力: Assets/_Art/Mansion/Office/
  office_siding_*  … 板張りの壁（青緑のペンキ・はがれ・下の汚れ・釘の錆のすじ）。横は 1.2m ごとにくり返し、縦は壁の高さで 1 枚
  office_roof_*    … 波板の屋根（亜鉛のくすみ・錆のまだら・流れたすじ・軒先のこけ）
  office_wood_*    … 使い込んだ木（カウンター・ベンチ・板）
  office_iron_*    … 黒い鉄（柱・枠・雨どい。錆の点）
  office_concrete_*… 土台のコンクリート
  office_glass     … 汚れたガラス（透明度つき）
  office_interior  … ガラス越しに見える中（暗い事務所）
  office_signs / office_signs_emit … 看板・貼り紙・ネオンのアトラス（2048。範囲は RoomiesMansionOfficeBuilder の表）
文字は M PLUS（ゲームに入っているフォント。OFL）だけを使う。
"""
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

OUT = os.path.join("Assets", "_Art", "Mansion", "Office")
FONT_BLACK = os.path.join("Assets", "TextMesh Pro", "Resources", "Fonts & Materials", "MPLUSU-Black.ttf")
FONT_BOLD = os.path.join("Assets", "TextMesh Pro", "MPLUSU-Bold.ttf")
rng = np.random.default_rng(1213)


# ---------------------------------------------------------------- 道具
def noise(h, w, scale, octaves=4, seed=0):
    """くり返す値ノイズ（端と端がつながる）。0..1。"""
    r = np.random.default_rng(seed)
    out = np.zeros((h, w))
    amp, total = 1.0, 0.0
    for o in range(octaves):
        gh, gw = max(2, int(h / scale * 2 ** o)), max(2, int(w / scale * 2 ** o))
        g = r.random((gh, gw))
        ys = np.linspace(0, gh, h, endpoint=False)
        xs = np.linspace(0, gw, w, endpoint=False)
        y0 = np.floor(ys).astype(int); x0 = np.floor(xs).astype(int)
        fy = ys - y0; fx = xs - x0
        fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)
        y1 = (y0 + 1) % gh; x1 = (x0 + 1) % gw
        a = g[y0][:, x0]; b = g[y0][:, x1]; c = g[y1][:, x0]; d = g[y1][:, x1]
        top = a + (b - a) * fx[None, :]
        bot = c + (d - c) * fx[None, :]
        out += (top + (bot - top) * fy[:, None]) * amp
        total += amp
        amp *= 0.5
    return out / total


def to_img(rgb):
    return Image.fromarray(np.clip(rgb * 255, 0, 255).astype(np.uint8))


def normal_from_height(hm, strength=4.0):
    gy, gx = np.gradient(hm)
    nx, ny = -gx * strength, gy * strength
    nz = np.ones_like(hm)
    l = np.sqrt(nx * nx + ny * ny + nz * nz)
    n = np.stack([nx / l, ny / l, nz / l], -1)
    return to_img(n * 0.5 + 0.5)


def mix(a, b, t):
    t = np.clip(t, 0, 1)[..., None]
    return a * (1 - t) + b * t


def col(*c):
    return np.array(c, dtype=float)


def save(name, img):
    img.save(os.path.join(OUT, name))


# ---------------------------------------------------------------- 板張りの壁
def siding(size=1024):
    h = w = size
    y = np.linspace(1, 0, h)[:, None] * np.ones((1, w))  # 上が 1
    x = np.linspace(0, 1, w, endpoint=False)[None, :] * np.ones((h, 1))
    boards = 6
    bi = np.floor(x * boards).astype(int)
    bx = x * boards - bi
    tone = rng.random(boards)
    paint = col(.13, .34, .33)
    paint_rgb = np.zeros((h, w, 3)) + paint
    paint_rgb *= (0.86 + 0.18 * tone[bi])[..., None]
    grain = noise(h, w, 18, 3, 1)
    streak = noise(h, w * 8, 300, 2, 2)[:, ::8]
    wood = mix(col(.36, .23, .13) * np.ones((h, w, 3)), col(.52, .36, .2) * np.ones((h, w, 3)), grain * .8 + streak * .3)
    # ペンキのはがれ：板のふち・下ほど多い
    chip_n = noise(h, w, 70, 5, 3)
    edge = np.minimum(bx, 1 - bx)
    chip = (chip_n + (0.06 - edge).clip(0) * 5 + (0.35 - y).clip(0) * .7) > 0.78
    rgb = np.where(chip[..., None], wood, paint_rgb)
    # 溝（板の境目）
    groove = (edge < 0.025)
    rgb = np.where(groove[..., None], rgb * .35, rgb)
    # 縦の木目をうっすら（ペンキの上にも）
    rgb *= (0.94 + 0.1 * noise(h, w, 40, 2, 4))[..., None]
    # 下の汚れ（土はね）と上のすす
    dirt = np.clip((0.3 - y) / 0.3, 0, 1) ** 1.6 * (0.6 + 0.5 * noise(h, w, 30, 4, 5))
    rgb = mix(rgb, col(.24, .19, .12) * np.ones((h, w, 3)), dirt * .85)
    soot = np.clip((y - 0.86) / 0.14, 0, 1) * (0.5 + 0.5 * noise(h, w, 25, 3, 6))
    rgb = mix(rgb, col(.05, .06, .06) * np.ones((h, w, 3)), soot * .55)
    # 横の胴縁の釘から下へ錆のすじ
    img = to_img(rgb)
    d = ImageDraw.Draw(img, "RGBA")
    for row in (0.18, 0.55, 0.9):
        for b in range(boards):
            cx = int((b + .5) / boards * w + rng.normal(0, 6))
            cy = int((1 - row) * h)
            d.ellipse([cx - 5, cy - 5, cx + 5, cy + 5], fill=(40, 30, 24, 255))
            length = int(rng.uniform(40, 160))
            for k in range(length):
                a = int(150 * (1 - k / length) ** 1.5)
                d.line([cx - 3, cy + k, cx + 3, cy + k], fill=(120, 60, 25, a))
    img = img.filter(ImageFilter.GaussianBlur(0.6))
    save("office_siding_albedo.png", img)
    hm = np.where(groove, 0, 1.0) * .8 + np.where(chip, -.25, 0) + grain * .1
    save("office_siding_normal.png", normal_from_height(hm, 3.0))


# ---------------------------------------------------------------- 波板の屋根
def roof(size=1024):
    h = w = size
    y = np.linspace(1, 0, h)[:, None] * np.ones((1, w))  # v=1 が棟、v=0 が軒先
    x = np.linspace(0, 1, w, endpoint=False)[None, :] * np.ones((h, 1))
    ridges = 14
    wave = np.sin(x * ridges * 2 * math.pi)
    base = col(.50, .54, .55)
    rgb = np.zeros((h, w, 3)) + base
    rgb *= (0.88 + 0.12 * wave * .5 + 0.1 * noise(h, w, 60, 3, 11))[..., None]
    # 錆のまだら（重なり目と軒先に多い）
    seam = (np.abs(((x * 3) % 1) - .5) < .03)
    rust_n = noise(h, w, 90, 5, 12)
    rust = np.clip((rust_n - .52) * 4 + (0.25 - y).clip(0) * 2 + seam * .6, 0, 1)
    rust_col = mix(col(.45, .2, .08) * np.ones((h, w, 3)), col(.62, .33, .14) * np.ones((h, w, 3)), noise(h, w, 20, 3, 13))
    rgb = mix(rgb, rust_col, rust)
    # 下へ流れたすじ（谷に沿って）
    trough = np.clip(-wave, 0, 1) ** 3
    streaks = noise(h, w * 4, 400, 2, 14)[:, ::4]
    rgb = mix(rgb, col(.28, .17, .1) * np.ones((h, w, 3)), trough * streaks * (1 - y) * .7)
    # 軒先のこけ
    moss = np.clip((0.12 - y) / 0.12, 0, 1) * np.clip(noise(h, w, 25, 4, 15) * 1.6 - .4, 0, 1)
    rgb = mix(rgb, col(.22, .32, .14) * np.ones((h, w, 3)), moss * .8)
    save("office_roof_albedo.png", to_img(rgb))
    save("office_roof_normal.png", normal_from_height(wave * .5 + rust * .05, 9.0))


# ---------------------------------------------------------------- 木・鉄・コンクリート
def wood(size=1024):
    h = w = size
    planks = 5
    y = np.linspace(0, 1, h, endpoint=False)[:, None] * np.ones((1, w))
    pi = np.floor(y * planks).astype(int)
    py = y * planks - pi
    grain = noise(h, w * 6, 260, 3, 21)[:, ::6]
    rings = np.sin((grain * 30 + pi[:, :1] * 3) * 1.0)
    tone = rng.random(planks)[pi]
    rgb = mix(col(.30, .18, .10) * np.ones((h, w, 3)), col(.55, .36, .19) * np.ones((h, w, 3)), .5 + .25 * rings + .3 * (tone - .5))
    worn = noise(h, w, 50, 4, 22)
    rgb = mix(rgb, col(.62, .48, .32) * np.ones((h, w, 3)), np.clip(worn - .62, 0, 1) * 2)
    gap = np.minimum(py, 1 - py) < .02
    rgb = np.where(gap[..., None], rgb * .3, rgb)
    img = to_img(rgb)
    d = ImageDraw.Draw(img, "RGBA")
    for _ in range(70):  # 引っかき傷
        x0, y0 = rng.uniform(0, w), rng.uniform(0, h)
        a = rng.uniform(-.25, .25)
        L = rng.uniform(20, 120)
        d.line([x0, y0, x0 + math.cos(a) * L, y0 + math.sin(a) * L], fill=(230, 200, 160, 50), width=1)
    save("office_wood_albedo.png", img)
    save("office_wood_normal.png", normal_from_height(np.where(gap, 0, 1.0) + rings * .04, 4.0))


def iron(size=512):
    h = w = size
    n = noise(h, w, 40, 4, 31)
    rgb = np.zeros((h, w, 3)) + col(.09, .1, .1)
    rgb *= (0.8 + 0.4 * n)[..., None]
    rust = np.clip((noise(h, w, 30, 5, 32) - .6) * 5, 0, 1)
    rgb = mix(rgb, col(.42, .19, .08) * np.ones((h, w, 3)), rust)
    save("office_iron_albedo.png", to_img(rgb))
    save("office_iron_normal.png", normal_from_height(rust * .6 + n * .2, 3.0))


def concrete(size=512):
    h = w = size
    n = noise(h, w, 50, 5, 41)
    rgb = np.zeros((h, w, 3)) + col(.47, .46, .43)
    rgb *= (0.8 + 0.35 * n)[..., None]
    stains = np.clip((noise(h, w, 80, 4, 42) - .55) * 3, 0, 1)
    rgb = mix(rgb, col(.25, .24, .2) * np.ones((h, w, 3)), stains * .6)
    pores = rng.random((h, w)) > .992
    rgb[pores] *= .5
    save("office_concrete_albedo.png", to_img(rgb))
    save("office_concrete_normal.png", normal_from_height(n * .5 - pores * .5, 2.0))


# ---------------------------------------------------------------- ガラスと中
def glass(w=1536, h=512):   # 窓の 3 枚で 1 枚の絵
    y = np.linspace(1, 0, h)[:, None] * np.ones((1, w))
    x = np.linspace(0, 1, w)[None, :] * np.ones((h, 1))
    edge = np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y))
    grime = np.clip((0.12 - edge) / 0.12, 0, 1) ** 1.5 + np.clip((0.3 - y) / 0.3, 0, 1) * .6
    grime *= 0.6 + 0.6 * noise(h, w, 40, 4, 51)
    smudge = np.clip((noise(h, w, 60, 3, 52) - .6) * 2.5, 0, 1)
    rgb = mix(np.zeros((h, w, 3)) + col(.55, .62, .62), col(.33, .3, .24) * np.ones((h, w, 3)), np.clip(grime, 0, 1))
    alpha = np.clip(.06 + grime * .5 + smudge * .14, 0, .85)
    img = Image.fromarray(np.dstack([np.clip(rgb * 255, 0, 255), alpha * 255]).astype(np.uint8), "RGBA")
    d = ImageDraw.Draw(img)
    f = ImageFont.truetype(FONT_BOLD, 40)
    d.text((w * .5, h * .8), "受付  18:00 ─ 翌5:00", font=f, fill=(225, 190, 110, 215), anchor="mm")
    save("office_glass.png", img)


def interior(w=1024, h=512):
    rgb = np.zeros((h, w, 3)) + col(.13, .1, .09)
    yy, xx = np.mgrid[0:h, 0:w]
    lamp = np.exp(-(((xx - w * .7) / (w * .28)) ** 2 + ((yy - h * .55) / (h * .5)) ** 2))
    rgb += lamp[..., None] * col(.55, .35, .16)
    img = to_img(rgb)
    d = ImageDraw.Draw(img)
    d.rectangle([0, int(h * .72), w, h], fill=(48, 34, 26))           # 机
    d.rectangle([int(w * .64), int(h * .42), int(w * .76), int(h * .72)], fill=(30, 26, 22))  # 電気スタンド
    d.polygon([(w * .6, h * .44), (w * .8, h * .44), (w * .74, h * .3), (w * .66, h * .3)], fill=(210, 160, 70))
    d.rectangle([int(w * .1), int(h * .18), int(w * .3), int(h * .5)], fill=(205, 198, 175))   # 壁のカレンダー
    for i in range(5):
        d.line([w * .12, h * (.24 + i * .05), w * .28, h * (.24 + i * .05)], fill=(150, 120, 110), width=3)
    d.rectangle([int(w * .38), int(h * .15), int(w * .54), int(h * .42)], fill=(70, 55, 40))     # 鍵の板
    for i in range(3):
        for j in range(3):
            cx, cy = w * (.41 + j * .05), h * (.2 + i * .07)
            d.ellipse([cx - 6, cy - 6, cx + 6, cy + 6], fill=(200, 170, 80))
    d.rectangle([int(w * .2), int(h * .62), int(w * .36), int(h * .74)], fill=(225, 220, 205))  # 書類
    d.text((w * .28, h * .66), "誓約書", font=ImageFont.truetype(FONT_BOLD, 22), fill=(60, 40, 40), anchor="mm")
    save("office_interior.png", img.filter(ImageFilter.GaussianBlur(1.2)))


# ---------------------------------------------------------------- 看板・貼り紙・ネオン（アトラス）
# 範囲（ピクセル、左上原点）。RoomiesMansionOfficeBuilder.Atlas と同じ数字にする
ATLAS = {
    "neon": (0, 0, 1024, 384),
    "plate": (1024, 0, 1024, 384),
    "poster1": (0, 384, 512, 704),
    "poster2": (512, 384, 512, 704),
    "poster3": (1024, 384, 512, 704),
    "poster4": (1536, 384, 512, 704),
    "stop": (0, 1088, 512, 256),
    "open": (512, 1088, 512, 192),
    "tape": (1024, 1088, 128, 64),
    "dark": (1152, 1088, 64, 64),
    "paperback": (1216, 1088, 64, 64),
}


def paper(w, h, color, seed):
    n = noise(h, w, 30, 4, seed)
    rgb = np.zeros((h, w, 3)) + col(*color)
    rgb *= (0.9 + 0.15 * n)[..., None]
    yy, xx = np.mgrid[0:h, 0:w]
    edge = np.minimum(np.minimum(xx, w - 1 - xx), np.minimum(yy, h - 1 - yy)) / min(w, h)
    rgb = mix(rgb, col(.55, .45, .3) * np.ones((h, w, 3)), np.clip((0.05 - edge) * 12, 0, 1) * .6)  # 日焼けのふち
    stain = np.clip((noise(h, w, 80, 3, seed + 1) - .62) * 3, 0, 1)
    rgb = mix(rgb, col(.55, .42, .25) * np.ones((h, w, 3)), stain * .45)
    return to_img(rgb)


def torn(img, seed):
    """角を 1 つちぎり、ふちをぎざぎざに（透明で抜く）。"""
    r = np.random.default_rng(seed)
    w, h = img.size
    mask = Image.new("L", (w, h), 255)
    d = ImageDraw.Draw(mask)
    pts = [(w, h * r.uniform(.72, .85))]
    for i in range(1, 9):
        t = i / 9
        pts.append((w - w * .28 * t + r.uniform(-8, 8), h * (r.uniform(.72, .85) + .2 * t) + r.uniform(-8, 8)))
    pts += [(w * .7, h), (w, h)]
    d.polygon(pts, fill=0)
    for x in range(0, w, 6):
        d.line([x, 0, x, int(r.uniform(0, 4))], fill=0)
        d.line([x, h - 1, x, h - 1 - int(r.uniform(0, 4))], fill=0)
    img = img.convert("RGBA")
    img.putalpha(mask)
    return img


def text(d, xy, s, size, fill, font=FONT_BLACK, anchor="mm", stroke=0, stroke_fill=None, spacing=6):
    f = ImageFont.truetype(font, size)
    d.multiline_text(xy, s, font=f, fill=fill, anchor=anchor, align="center", spacing=spacing,
                     stroke_width=stroke, stroke_fill=stroke_fill)


def neon_board(w, h):
    """暗い板にネオン管。「受」の管だけ消えかけ（胡散臭さ）。albedo と発光を別に返す。"""
    base = np.zeros((h, w, 3)) + col(.06, .05, .07)
    base *= (0.8 + 0.4 * noise(h, w, 40, 3, 61))[..., None]
    alb = to_img(base)
    emit = Image.new("RGB", (w, h), (0, 0, 0))
    da, de = ImageDraw.Draw(alb), ImageDraw.Draw(emit)
    for (x, y) in [(18, 18), (w - 18, 18), (18, h - 18), (w - 18, h - 18)]:
        da.ellipse([x - 7, y - 7, x + 7, y + 7], fill=(110, 105, 95))
    f = ImageFont.truetype(FONT_BLACK, 150)
    chars = "館 送迎受付"
    total = sum(f.getlength(c) for c in chars)
    x = (w - total) / 2
    for c in chars:
        cw = f.getlength(c)
        dead = c == "受"
        tube = (255, 120, 200) if not dead else (120, 70, 100)
        glow_layer = Image.new("RGB", (w, h), (0, 0, 0))
        dg = ImageDraw.Draw(glow_layer)
        dg.text((x, h * .43), c, font=f, fill=tube, anchor="lm")
        if not dead:
            glow = glow_layer.filter(ImageFilter.GaussianBlur(14))
            emit = Image.fromarray(np.clip(np.array(emit, float) + np.array(glow, float) * .9, 0, 255).astype(np.uint8))
        # 管そのもの（細い白っぽい芯）
        core = Image.new("L", (w, h), 0)
        ImageDraw.Draw(core).text((x, h * .43), c, font=f, fill=255, anchor="lm", stroke_width=0)
        edge = core.filter(ImageFilter.FIND_EDGES).filter(ImageFilter.MaxFilter(5))
        core_col = (255, 210, 240) if not dead else (90, 60, 80)
        emit.paste(Image.new("RGB", (w, h), core_col if not dead else (25, 10, 20)), (0, 0), edge)
        alb.paste(Image.new("RGB", (w, h), (200, 150, 180) if not dead else (110, 80, 100)), (0, 0), edge)
        x += cw
    # 下の英字（紫）
    sub = Image.new("L", (w, h), 0)
    ImageDraw.Draw(sub).text((w / 2, h * .82), "MANOR  SHUTTLE  ·  NIGHT  WORK", font=ImageFont.truetype(FONT_BOLD, 40), fill=255, anchor="mm")
    glow = Image.new("RGB", (w, h), (150, 90, 255))
    emit.paste(glow, (0, 0), sub.filter(ImageFilter.GaussianBlur(3)))
    emit.paste(Image.new("RGB", (w, h), (230, 210, 255)), (0, 0), sub)
    alb.paste(Image.new("RGB", (w, h), (170, 150, 210)), (0, 0), sub)
    return alb, emit


def build_atlas():
    S = 2048
    alb = Image.new("RGBA", (S, S), (20, 18, 22, 0))   # 何も無い所は透明（貼り紙のちぎれた角を抜くため、マテリアルは切り抜き）
    emit = Image.new("RGB", (S, S), (0, 0, 0))

    def put(key, img, e=None):
        x, y, w, h = ATLAS[key]
        img = img.resize((w, h)) if img.size != (w, h) else img
        alb.paste(img.convert("RGBA"), (x, y))   # 透明もそのまま写す
        if e is not None:
            emit.paste(e.resize((w, h)), (x, y))

    a, e = neon_board(*ATLAS["neon"][2:])
    put("neon", a, e)

    # 片付けバイトのほうろう看板（赤・欠け・錆）
    w, h = ATLAS["plate"][2:]
    p = paper(w, h, (.55, .1, .1), 71)
    d = ImageDraw.Draw(p, "RGBA")
    d.rounded_rectangle([10, 10, w - 10, h - 10], radius=26, outline=(235, 220, 200), width=8)
    text(d, (w / 2, h * .4), "片付けバイト", 120, (245, 235, 220))
    text(d, (w / 2, h * .78), "日払い ・ 即日 ・ 送迎つき", 44, (245, 215, 120), FONT_BOLD)
    arr = np.array(p, float) / 255
    chips = noise(h, w, 25, 4, 72) > .74
    arr[chips] = mix(arr[chips][None], col(.2, .17, .15)[None], np.ones((1, chips.sum())) * .9)[0]
    rust = np.clip((noise(h, w, 50, 4, 73) - .66) * 4, 0, 1)
    arr = mix(arr, col(.4, .18, .07) * np.ones_like(arr), rust)
    put("plate", to_img(arr))

    # 貼り紙 4 枚
    w, h = ATLAS["poster1"][2:]
    p = paper(w, h, (.96, .86, .3), 81)
    d = ImageDraw.Draw(p)
    d.polygon([(w * .5 + math.cos(a) * (200 if i % 2 == 0 else 150), h * .3 + math.sin(a) * (200 if i % 2 == 0 else 150))
               for i, a in enumerate(np.linspace(0, 2 * math.pi, 25)[:-1])], fill=(225, 40, 40))
    text(d, (w * .5, h * .3), "高収入\n!!", 92, (255, 245, 210), spacing=0)
    text(d, (w * .5, h * .64), "日払いOK", 80, (30, 20, 20))
    text(d, (w * .5, h * .78), "夜の片付け\n未経験歓迎", 44, (180, 30, 30), FONT_BOLD)
    put("poster1", torn(p, 1))

    p = paper(w, h, (.93, .92, .87), 82)
    d = ImageDraw.Draw(p)
    d.polygon([(w * .18, h * .44), (w * .5, h * .2), (w * .82, h * .44)], fill=(30, 28, 34))
    d.rectangle([w * .24, h * .44, w * .76, h * .6], fill=(30, 28, 34))
    for i in range(4):
        d.rectangle([w * (.29 + i * .12), h * .48, w * (.29 + i * .12) + 26, h * .54], fill=(240, 200, 90))
    text(d, (w * .5, h * .1), "送迎あり", 74, (20, 20, 20))
    text(d, (w * .5, h * .72), "館まで直行", 58, (20, 20, 20))
    text(d, (w * .5, h * .87), "詮索無用", 56, (170, 20, 20))
    d.line([w * .24, h * .93, w * .76, h * .93], fill=(170, 20, 20), width=5)
    put("poster2", torn(p, 2).rotate(0))

    p = paper(w, h, (.78, .66, .48), 83)
    d = ImageDraw.Draw(p)
    text(d, (w * .5, h * .16), "求ム", 110, (40, 25, 15))
    text(d, (w * .5, h * .38), "片付け人", 82, (40, 25, 15))
    d.line([w * .12, h * .5, w * .88, h * .5], fill=(60, 40, 25), width=5)
    text(d, (w * .5, h * .7), "荷物の中身は\n見ないこと", 50, (120, 20, 20), FONT_BOLD)
    text(d, (w * .5, h * .9), "― 館の主人", 34, (60, 40, 25), FONT_BOLD)
    put("poster3", torn(p, 3))

    p = paper(w, h, (.9, .9, .9), 84)
    d = ImageDraw.Draw(p)
    d.rectangle([0, 0, w, h * .22], fill=(30, 30, 30))
    text(d, (w * .5, h * .11), "注意", 90, (250, 210, 40))
    text(d, (w * .5, h * .42), "関係者以外\n立入禁止", 72, (20, 20, 20))
    text(d, (w * .5, h * .78), "STAFF ONLY", 60, (160, 20, 20), FONT_BOLD)
    put("poster4", torn(p, 4))

    # のりばの札（青いほうろう）
    w, h = ATLAS["stop"][2:]
    p = paper(w, h, (.12, .26, .55), 91)
    d = ImageDraw.Draw(p)
    d.rounded_rectangle([8, 8, w - 8, h - 8], radius=20, outline=(240, 240, 240), width=6)
    text(d, (w / 2, h * .42), "送迎車のりば", 78, (250, 250, 250))
    text(d, (w / 2, h * .8), "館ゆき  ・  夜のみ", 34, (250, 215, 90), FONT_BOLD)
    put("stop", p)

    # 営業中の小さなネオン（緑）
    w, h = ATLAS["open"][2:]
    a = Image.new("RGB", (w, h), (16, 16, 18))
    e = Image.new("RGB", (w, h), (0, 0, 0))
    m = Image.new("L", (w, h), 0)
    ImageDraw.Draw(m).text((w / 2, h / 2), "営業中", font=ImageFont.truetype(FONT_BLACK, 120), fill=255, anchor="mm")
    e.paste(Image.new("RGB", (w, h), (90, 255, 150)), (0, 0), m.filter(ImageFilter.GaussianBlur(10)))
    e.paste(Image.new("RGB", (w, h), (215, 255, 225)), (0, 0), m)
    a.paste(Image.new("RGB", (w, h), (150, 220, 170)), (0, 0), m)
    put("open", a, e)

    # 養生テープ・暗い面・紙の裏
    tape = paper(*ATLAS["tape"][2:], (.86, .8, .62), 95)
    put("tape", tape)
    put("dark", Image.new("RGB", ATLAS["dark"][2:], (24, 22, 26)))
    put("paperback", paper(*ATLAS["paperback"][2:], (.8, .76, .66), 96))
    save("office_signs.png", alb)
    save("office_signs_emit.png", emit)


def main():
    os.makedirs(OUT, exist_ok=True)
    siding()
    roof()
    wood()
    iron()
    concrete()
    glass()
    interior()
    build_atlas()
    print("ok", OUT)


if __name__ == "__main__":
    main()
