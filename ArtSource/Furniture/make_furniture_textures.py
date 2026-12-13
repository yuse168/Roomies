"""家具の絵（ラベル・看板）を計算で作る（2026/12/05）。実在の商品名・ロゴは入れない。

    python ArtSource/Furniture/make_furniture_textures.py
書き出し先：Assets/_Art/Furniture/Textures/
  can_0〜5.png      … 自販機の缶・ペットボトルのラベル（512×512。Blender の円柱の UV：上半分が胴の帯、下半分はふた＝アルミ色）
  vend_header.png   … 自販機の上の光る看板（1024×224。「つめた〜い」と水しぶき）
  vend_side.png     … 自販機の横の絵（512×1024。大きな缶と波）
  vend_price.png    … 値段の札（128×48。白地に赤い数字）
  ecan_0〜2.png     … エナドリ冷蔵庫の缶（can と同じ並び）
  fridge_header.png … 冷蔵庫の上の光る帯「げんき MAX」
  arcade_screen.png / arcade_marquee.png … アーケード台の画面と看板（架空のゲーム「STAR RUSH」）
  clock_face.png    … 時計の文字盤（正方形の中に丸。針は形で付ける）
  term_screen.png   … 配達端末の画面
  mat_print.png     … げんかんマット（毛の地＋「おかえり」）
"""
import math
import os
import random
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Art", "Furniture", "Textures")
FONT = os.path.join(ROOT, "Assets", "TextMesh Pro", "Resources", "Fonts & Materials", "MPLUSU-Black.ttf")
os.makedirs(OUT, exist_ok=True)
rnd = random.Random(1205)

CANS = [  # 地の色, 帯の色, 印
    ((214, 52, 58), (255, 236, 214), "drop"),
    ((40, 110, 205), (230, 244, 255), "wave"),
    ((246, 196, 48), (120, 70, 20), "sun"),
    ((60, 160, 90), (240, 250, 225), "leaf"),
    ((240, 128, 40), (255, 245, 225), "orange"),
    ((120, 70, 180), (245, 230, 255), "star"),
]


def font(size):
    return ImageFont.truetype(FONT, size)


def can(i, base, band, mark):
    W = 512
    im = Image.new("RGB", (W, W), (190, 192, 198))
    d = ImageDraw.Draw(im)
    # 下半分：ふたと底（アルミのすじ）
    for y in range(W // 2, W, 3):
        g = 175 + int(25 * math.sin(y * .7))
        d.line((0, y, W, y), fill=(g, g + 2, g + 6))
    # 上半分：胴のラベル（v 0.5〜1 → 画像の上半分）
    top = 0
    d.rectangle((0, top, W, W // 2), fill=base)
    # 斜めの帯と細い線
    d.polygon([(0, 120), (W, 70), (W, 150), (0, 200)], fill=band)
    d.line((0, 212, W, 162), fill=tuple(min(255, c + 40) for c in base), width=6)
    # 印（2 か所。一周で 2 回見える）
    for cx in (128, 384):
        cy = 150 if mark != "sun" else 140
        col = base if mark != "sun" else (230, 120, 30)
        if mark == "drop":
            d.ellipse((cx - 26, cy - 10, cx + 26, cy + 42), fill=col)
            d.polygon([(cx, cy - 46), (cx - 24, cy + 6), (cx + 24, cy + 6)], fill=col)
        elif mark == "wave":
            for k in range(3):
                d.arc((cx - 60, cy - 20 + k * 16, cx + 60, cy + 20 + k * 16), 200, 340, fill=col, width=8)
        elif mark == "sun":
            d.ellipse((cx - 30, cy - 30, cx + 30, cy + 30), fill=col)
            for a in range(12):
                r = math.radians(a * 30)
                d.line((cx + math.cos(r) * 38, cy + math.sin(r) * 38, cx + math.cos(r) * 52, cy + math.sin(r) * 52), fill=col, width=6)
        elif mark == "leaf":
            d.ellipse((cx - 22, cy - 40, cx + 22, cy + 40), fill=col)
            d.line((cx, cy - 36, cx, cy + 46), fill=band, width=4)
        elif mark == "orange":
            d.ellipse((cx - 34, cy - 34, cx + 34, cy + 34), fill=col)
            for a in range(8):
                r = math.radians(a * 45)
                d.line((cx, cy, cx + math.cos(r) * 30, cy + math.sin(r) * 30), fill=band, width=3)
        elif mark == "star":
            pts = []
            for k in range(10):
                r = 36 if k % 2 == 0 else 15
                a = math.radians(-90 + k * 36)
                pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
            d.polygon(pts, fill=col)
    # 上と下のふちの細い帯
    d.rectangle((0, 0, W, 14), fill=tuple(max(0, c - 50) for c in base))
    d.rectangle((0, W // 2 - 16, W, W // 2), fill=tuple(max(0, c - 50) for c in base))
    # 光の当たり（縦の明るい筋）と細かいむら
    hl = Image.new("L", (W, W // 2), 0)
    hd = ImageDraw.Draw(hl)
    for x in range(W):
        a = max(0.0, math.cos((x / W) * math.pi * 4)) ** 8
        hd.line((x, 0, x, W // 2), fill=int(70 * a))
    im.paste(Image.new("RGB", (W, W // 2), (255, 255, 255)), (0, 0), hl)
    im.save(os.path.join(OUT, f"can_{i}.png"))


def header():
    W, H = 1024, 224
    im = Image.new("RGB", (W, H))
    d = ImageDraw.Draw(im)
    for y in range(H):
        t = y / H
        d.line((0, y, W, y), fill=(int(40 + 50 * t), int(140 + 60 * t), int(235 + 15 * t)))
    # 水しぶきの丸
    for _ in range(60):
        x, y, r = rnd.randint(0, W), rnd.randint(0, H), rnd.randint(4, 18)
        d.ellipse((x - r, y - r, x + r, y + r), outline=(220, 245, 255), width=3)
    # 波
    for k in range(3):
        pts = [(x, H - 40 - k * 18 + 10 * math.sin(x / 60 + k)) for x in range(0, W + 1, 8)]
        d.line(pts, fill=(255, 255, 255), width=6)
    f = font(112)
    text = "つめた〜い"
    tw = d.textlength(text, font=f)
    d.text(((W - tw) / 2 + 6, 26 + 6), text, font=f, fill=(20, 60, 140))
    d.text(((W - tw) / 2, 26), text, font=f, fill=(255, 255, 255), stroke_width=4, stroke_fill=(30, 90, 190))
    im.save(os.path.join(OUT, "vend_header.png"))


def side():
    W, H = 512, 1024
    im = Image.new("RGB", (W, H), (205, 60, 60))
    d = ImageDraw.Draw(im)
    for y in range(H):
        t = y / H
        d.line((0, y, W, y), fill=(int(220 - 40 * t), int(70 - 20 * t), int(66 - 10 * t)))
    # 大きな缶の絵
    cx, cy = W // 2, 430
    d.rounded_rectangle((cx - 120, cy - 260, cx + 120, cy + 260), radius=40, fill=(40, 110, 205))
    d.rectangle((cx - 120, cy - 230, cx + 120, cy - 200), fill=(200, 210, 220))
    d.polygon([(cx - 120, cy - 20), (cx + 120, cy - 70), (cx + 120, cy + 10), (cx - 120, cy + 60)], fill=(230, 244, 255))
    for k in range(3):
        d.arc((cx - 80, cy + 80 + k * 30, cx + 80, cy + 140 + k * 30), 200, 340, fill=(230, 244, 255), width=10)
    # 波と水しぶき
    for k in range(4):
        pts = [(x, 820 + k * 34 + 14 * math.sin(x / 40 + k)) for x in range(0, W + 1, 8)]
        d.line(pts, fill=(255, 235, 230), width=8)
    for _ in range(30):
        x, y, r = rnd.randint(0, W), rnd.randint(0, 760), rnd.randint(5, 16)
        d.ellipse((x - r, y - r, x + r, y + r), outline=(255, 220, 215), width=3)
    im.save(os.path.join(OUT, "vend_side.png"))


def price():
    W, H = 128, 48
    im = Image.new("RGB", (W, H), (250, 250, 244))
    d = ImageDraw.Draw(im)
    f = font(34)
    t = "120"
    tw = d.textlength(t, font=f)
    d.text(((W - tw) / 2, 2), t, font=f, fill=(210, 40, 40))
    im.save(os.path.join(OUT, "vend_price.png"))


# ---------------------------------------------------------------- 2026/12/05 追加（残りの 10 品）
ECANS = [((18, 18, 20), (90, 255, 120)), ((30, 30, 36), (255, 210, 40)), ((20, 70, 190), (240, 248, 255))]


def add_glow(im, draw_fn, blur):
    import numpy as np
    glow = Image.new("RGB", im.size, (0, 0, 0))
    draw_fn(ImageDraw.Draw(glow))
    glow = glow.filter(ImageFilter.GaussianBlur(blur))
    a = np.asarray(im, dtype="int32") + np.asarray(glow, dtype="int32")
    return Image.fromarray(np.clip(a, 0, 255).astype("uint8"))


def ecan(i, base, accent):
    W = 512
    im = Image.new("RGB", (W, W), (190, 192, 198))
    d = ImageDraw.Draw(im)
    for y in range(W // 2, W, 3):
        g = 175 + int(25 * math.sin(y * .7))
        d.line((0, y, W, y), fill=(g, g + 2, g + 6))
    d.rectangle((0, 0, W, W // 2), fill=base)
    stripe = tuple(int(c * .8 + a * .2) for c, a in zip(base, accent))
    for k in range(-2, 8):
        x = k * 80
        d.polygon([(x, W // 2), (x + 30, W // 2), (x + 110, 0), (x + 80, 0)], fill=stripe)
    for cx in (128, 384):
        cy = 128
        d.polygon([(cx + 10, cy - 70), (cx - 34, cy + 8), (cx - 2, cy + 8), (cx - 14, cy + 70),
                   (cx + 34, cy - 12), (cx + 2, cy - 12), (cx + 18, cy - 70)], fill=accent)
    d.rectangle((0, 0, W, 12), fill=accent)
    d.rectangle((0, W // 2 - 14, W, W // 2), fill=accent)
    im.save(os.path.join(OUT, f"ecan_{i}.png"))


def fridge_header():
    W, H = 1024, 160
    im = Image.new("RGB", (W, H), (10, 12, 14))
    d = ImageDraw.Draw(im)
    for k in range(-4, 30):
        x = k * 48
        d.polygon([(x, H), (x + 14, H), (x + 60, 0), (x + 46, 0)], fill=(16, 30, 20))
    f = font(96)
    t = "げんき MAX"
    tw = d.textlength(t, font=f)
    im = add_glow(im, lambda g: g.text(((W - tw) / 2, 18), t, font=f, fill=(60, 255, 110)), 10)
    ImageDraw.Draw(im).text(((W - tw) / 2, 18), t, font=f, fill=(200, 255, 210))
    im.save(os.path.join(OUT, "fridge_header.png"))


def arcade_screen():
    W, H = 512, 384
    im = Image.new("RGB", (W, H), (8, 6, 30))
    d = ImageDraw.Draw(im)
    for _ in range(90):
        x, y = rnd.randint(0, W), rnd.randint(0, H)
        c = rnd.choice([(255, 255, 255), (150, 180, 255), (255, 220, 150)])
        d.rectangle((x, y, x + 2, y + 2), fill=c)
    P = 8   # ドットの大きさ

    def sprite(rows, ox, oy, col):
        for j, r in enumerate(rows):
            for i, ch in enumerate(r):
                if ch != ".":
                    cc = {"X": col, "B": (90, 200, 255), "R": (255, 70, 70)}[ch]
                    d.rectangle((ox + i * P, oy + j * P, ox + i * P + P - 1, oy + j * P + P - 1), fill=cc)
    sprite(["...X...", "..XXX..", "..XBX..", ".XXXXX.", "XXRXRXX", "X..X..X"], 228, 300, (230, 230, 240))
    # 敵はオリジナルの「くらげ」（実在のゲームのキャラに似せない）
    alien = ["....XXX....", "..XXXXXXX..", ".XXBXXXBXX.", ".XXXXXXXXX.", "XXXXXXXXXXX", "X.X.X.X.X.X", ".X..X.X..X.", "X...X.X...X"]
    for k, col in enumerate([(120, 255, 120), (255, 120, 220), (120, 220, 255)]):
        for n in range(4):
            sprite(alien, 40 + n * 115, 60 + k * 70, col)
    d.rectangle((252, 200, 255, 290), fill=(255, 240, 120))
    f = font(28)
    d.text((14, 8), "SCORE 004200", font=f, fill=(255, 255, 255))
    d.text((340, 8), "HI 099999", font=f, fill=(255, 200, 80))
    for y in range(0, H, 3):
        d.line((0, y, W, y), fill=(0, 0, 0))
    im = im.filter(ImageFilter.GaussianBlur(.6))
    im.save(os.path.join(OUT, "arcade_screen.png"))


def arcade_marquee():
    W, H = 1024, 320
    im = Image.new("RGB", (W, H))
    d = ImageDraw.Draw(im)
    for y in range(H):
        t = y / H
        d.line((0, y, W, y), fill=(int(70 + 120 * t), int(20 + 10 * t), int(140 - 40 * t)))
    for k in range(12):
        r = 40 + k * 60
        d.ellipse((W / 2 - r, H + 40 - r, W / 2 + r, H + 40 + r), outline=(255, 150 + (k * 8) % 100, 230), width=4)
    f = font(130)
    t = "STAR RUSH"
    tw = d.textlength(t, font=f)
    d.text(((W - tw) / 2 + 8, 70 + 8), t, font=f, fill=(40, 0, 60))
    d.text(((W - tw) / 2, 70), t, font=f, fill=(255, 240, 120), stroke_width=6, stroke_fill=(255, 60, 160))
    im.save(os.path.join(OUT, "arcade_marquee.png"))


def clock_face():
    W = 512
    im = Image.new("RGB", (W, W), (90, 60, 34))
    d = ImageDraw.Draw(im)
    c = W / 2
    d.ellipse((0, 0, W - 1, W - 1), fill=(250, 245, 232))
    d.ellipse((14, 14, W - 15, W - 15), outline=(200, 190, 170), width=3)
    for k in range(60):
        a = math.radians(k * 6 - 90)
        r1 = 226 if k % 5 else 210
        d.line((c + math.cos(a) * r1, c + math.sin(a) * r1, c + math.cos(a) * 236, c + math.sin(a) * 236),
               fill=(40, 36, 34), width=6 if k % 5 == 0 else 2)
    f = font(56)
    for n in range(1, 13):
        a = math.radians(n * 30 - 90)
        t = str(n)
        tw = d.textlength(t, font=f)
        d.text((c + math.cos(a) * 172 - tw / 2, c + math.sin(a) * 172 - 36), t, font=f, fill=(40, 36, 34))
    f2 = font(22)
    t = "ROOMIES"
    tw = d.textlength(t, font=f2)
    d.text((c - tw / 2, c + 70), t, font=f2, fill=(160, 120, 80))
    im.save(os.path.join(OUT, "clock_face.png"))


def term_screen():
    W, H = 512, 416
    im = Image.new("RGB", (W, H))
    d = ImageDraw.Draw(im)
    for y in range(H):
        t = y / H
        d.line((0, y, W, y), fill=(int(14 + 20 * t), int(80 + 40 * t), int(170 + 30 * t)))
    d.rectangle((0, 0, W, 58), fill=(255, 140, 30))
    f, f2, f3 = font(34), font(24), font(20)
    d.text((18, 8), "はいたつ", font=f, fill=(255, 255, 255))
    d.text((W - 120, 14), "12:00", font=f2, fill=(255, 255, 255))
    rows = (("しょくざい", "とうちゃく"), ("かぐ", "はいたつちゅう"), ("ざっか", "じゅんびちゅう"))
    for i, (name, st) in enumerate(rows):
        y = 80 + i * 106
        d.rounded_rectangle((16, y, W - 16, y + 90), radius=14, fill=(240, 246, 255))
        d.rounded_rectangle((28, y + 14, 88, y + 74), radius=10, fill=(255, 190, 90))
        d.text((104, y + 8), name, font=f, fill=(20, 40, 80))
        d.text((104, y + 56), st, font=f3, fill=(70, 110, 170))
        d.ellipse((W - 60, y + 33, W - 36, y + 57), fill=[(60, 200, 100), (255, 170, 40), (160, 170, 190)][i])
    im.save(os.path.join(OUT, "term_screen.png"))


def mat_print():
    import numpy as np
    W, H = 1024, 576
    noise = np.random.default_rng(5).normal(0, 1, (H, W))
    base = np.zeros((H, W, 3))
    for i, c in enumerate((172, 124, 74)):
        base[..., i] = c + noise * 18
    base += (np.sin(np.arange(W)[None, :] * 1.7) * 6)[..., None]   # 毛の筋
    im = Image.fromarray(np.clip(base, 0, 255).astype("uint8"))
    d = ImageDraw.Draw(im)
    ink = (52, 34, 22)
    d.rounded_rectangle((26, 26, W - 26, H - 26), radius=30, outline=ink, width=14)
    f = font(150)
    t = "おかえり"
    tw = d.textlength(t, font=f)
    d.text(((W - tw) / 2, 130), t, font=f, fill=ink)
    f2 = font(46)
    t = "WELCOME HOME"
    tw = d.textlength(t, font=f2)
    d.text(((W - tw) / 2, 410), t, font=f2, fill=ink)
    for x in (130, W - 130):
        d.ellipse((x - 22, 422, x + 22, 466), fill=ink)
    im = im.filter(ImageFilter.GaussianBlur(.8))
    im.save(os.path.join(OUT, "mat_print.png"))


for i, (b, band, mark) in enumerate(CANS):
    can(i, b, band, mark)
header()
side()
price()
for i, (b, acc) in enumerate(ECANS):
    ecan(i, b, acc)
fridge_header()
arcade_screen()
arcade_marquee()
clock_face()
term_screen()
mat_print()
print("ok", OUT)
