"""Codex の絵（2026/12/04）を Roomies の Assets へ取り込む。元のフォルダは消さない・書きかえない。

使い方（プロジェクトの直下で）:
    python ArtSource/Story/make_story_art.py

元：D:\\TK230088\\Leica\\research\\roomies_art_20261204\\（comic・gameover・sumo・textures・delivery）
先：
  Assets/_Art/Comic/<コマID>.jpg        … 導入コミック 16 枚と、ゲームオーバーのつなぎ G1・G2（そのまま写す）
  Assets/_Art/Sumo/sumo_clay_T1.jpg     … 土俵の土（そのまま）
  Assets/_Art/Sumo/sumo_rope_T2.jpg     … 俵の縄。左右の端を 160px なじませて、横にくり返したときの継ぎ目を消す（Codex の申告：編み目の継ぎ目）
  Assets/_Art/Sumo/sumo_rock_T3.jpg     … 浮いた岩（そのまま）
  Assets/_Art/Sumo/sumo_abyss_T4.jpg    … 奈落の空（正距円筒）。左右の端を 96px なじませて、球の継ぎ目を消す
  Assets/_Art/Delivery/yard_sign_S1.jpg … 配達所の看板の地（そのまま）
  Assets/_Art/Delivery/yard_floor_S2.jpg… 配達所の床。黄色い線が端で切れているので、床 1 枚に 1 回だけ貼る（くり返さない）。そのまま写す
  Assets/_Art/Delivery/paperbag_S3.jpg  … 紙袋の展開図から、前の面だけを切り出す（箱の形に 1 面ずつ貼るため。上の口のギザギザは入れない）
取り込みの設定（種類・圧縮・くり返し）は、使う配置ツール（RoomiesIntroComicBuilder・RoomiesSumoBuilder・RoomiesFinishBuilder）が合わせる。

どれも透明の無い絵なので、リポジトリを重くしないよう高画質の JPG（品質 92・色の間引きなし）にして、長い辺を最大 2048px（空の T4 だけ 4096px）に縮めて入れる。
ゲームの中ではどれも 2048px 以下で使う（取り込みの最大の大きさ）。元の PNG は元のフォルダにある。
"""
import os
from PIL import Image

SRC = r"D:\TK230088\Leica\research\roomies_art_20261204"
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
COMIC = os.path.join(ROOT, "Assets", "_Art", "Comic")
SUMO = os.path.join(ROOT, "Assets", "_Art", "Sumo")
DELIVERY = os.path.join(ROOT, "Assets", "_Art", "Delivery")


def save_jpg(im, dst, max_side=2048):
    im = im.convert("RGB")
    if max(im.size) > max_side:
        k = max_side / max(im.size)
        im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    im.save(dst, quality=92, subsampling=0, optimize=True)


def copy(src, dst, max_side=2048):
    save_jpg(Image.open(src), dst, max_side)
    print("copy", os.path.relpath(dst, ROOT))


def blend_wrap_x(src, dst, band, max_side=2048):
    """左右の端をなじませて、横にくり返したときの継ぎ目を消す（右の端 band px を左の端へ重ねて、右を切る）。"""
    im = Image.open(src).convert("RGB")
    w, h = im.size
    out = im.crop((0, 0, w - band, h))
    tail = im.crop((w - band, 0, w, h))
    for x in range(band):
        a = x / (band - 1)   # 0 = 右の端の絵だけ、1 = 左の端の絵だけ
        col_tail = tail.crop((x, 0, x + 1, h))
        col_head = out.crop((x, 0, x + 1, h))
        out.paste(Image.blend(col_tail, col_head, a), (x, 0))
    out = out.resize((w, h), Image.LANCZOS)
    save_jpg(out, dst, max_side)
    print("blend", os.path.relpath(dst, ROOT), f"(band {band}px)")


def main():
    for name in sorted(os.listdir(os.path.join(SRC, "comic"))):
        if name.endswith(".png"):
            copy(os.path.join(SRC, "comic", name), os.path.join(COMIC, name[:-4] + ".jpg"))
    for name in ("G1.png", "G2.png"):
        copy(os.path.join(SRC, "gameover", name), os.path.join(COMIC, name[:-4] + ".jpg"))

    copy(os.path.join(SRC, "textures", "T1.png"), os.path.join(SUMO, "sumo_clay_T1.jpg"))
    blend_wrap_x(os.path.join(SRC, "textures", "T2.png"), os.path.join(SUMO, "sumo_rope_T2.jpg"), 160)
    copy(os.path.join(SRC, "textures", "T3.png"), os.path.join(SUMO, "sumo_rock_T3.jpg"))
    blend_wrap_x(os.path.join(SRC, "textures", "T4.png"), os.path.join(SUMO, "sumo_abyss_T4.jpg"), 96, 4096)

    copy(os.path.join(SRC, "delivery", "S1.png"), os.path.join(DELIVERY, "yard_sign_S1.jpg"))
    copy(os.path.join(SRC, "delivery", "S2.png"), os.path.join(DELIVERY, "yard_floor_S2.jpg"))
    # 紙袋：展開図の左から 2 つ目の大きな面（前の面）。1024px の絵で x 118〜497、y 40〜815（上の口のギザギザと黒い地は入れない）
    bag = Image.open(os.path.join(SRC, "delivery", "S3.png")).convert("RGB")
    s = bag.size[0] / 1024
    front = bag.crop((int(118 * s), int(40 * s), int(497 * s), int(815 * s))).resize((512, 1024), Image.LANCZOS)
    os.makedirs(DELIVERY, exist_ok=True)
    save_jpg(front, os.path.join(DELIVERY, "paperbag_S3.jpg"))
    print("crop", "Assets/_Art/Delivery/paperbag_S3.jpg")


if __name__ == "__main__":
    main()
