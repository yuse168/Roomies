"""警察と売人の新しい衣装（B）の絵。何度実行しても同じ絵。
プロジェクト直下で: python ArtSource/Npc/make_outfit_art.py
出力: Assets/_Art/Npc/  police_checker.png（帽子の白黒の市松の帯）・police_back.png（ベストの背中の札）
"""
import os

from PIL import Image, ImageDraw, ImageFont

OUT = os.path.join("Assets", "_Art", "Npc")


def checker():
    """2×2 の市松（帽子の帯に横へくり返して貼る。縦は 1 回）。"""
    s = 128
    im = Image.new("RGB", (s, s), (20, 22, 30))
    d = ImageDraw.Draw(im)
    h = s // 2
    for y in range(2):
        for x in range(2):
            if (x + y) % 2 == 0:
                d.rectangle([x * h, y * h, x * h + h - 1, y * h + h - 1], fill=(236, 236, 232))
    im.save(os.path.join(OUT, "police_checker.png"))


def back_patch():
    """ベストの背中の札：紺の地に白い POLICE と、上下の反射の線。"""
    w, h = 512, 144
    im = Image.new("RGB", (w, h), (24, 34, 74))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, w, 10], fill=(200, 205, 210))
    d.rectangle([0, h - 11, w, h], fill=(200, 205, 210))
    font = None
    for name in ("arialbd.ttf", "Arial Bold.ttf", "DejaVuSans-Bold.ttf"):
        try:
            font = ImageFont.truetype(name, 96)
            break
        except OSError:
            continue
    if font is None:
        font = ImageFont.load_default()
    text = "POLICE"
    box = d.textbbox((0, 0), text, font=font)
    tw, th = box[2] - box[0], box[3] - box[1]
    d.text(((w - tw) / 2 - box[0], (h - th) / 2 - box[1]), text, fill=(245, 245, 240), font=font)
    im.save(os.path.join(OUT, "police_back.png"))


def main():
    os.makedirs(OUT, exist_ok=True)
    checker()
    back_patch()
    print("ok", OUT)


if __name__ == "__main__":
    main()
