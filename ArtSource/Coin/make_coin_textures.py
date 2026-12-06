"""金色のコインのテクスチャを作る（2026/12/06）。ふつうの Python（Pillow と numpy）で動かす。

    python ArtSource/Coin/make_coin_textures.py

表の模様はスロットのコインの絵（ArtSource/Casino/Screen/codex/slot_fx_coin.png）から取る。
  ・金の所と赤紫の所を色で分け、金の所を盛り上げる（レリーフの高さ）。高さからノーマルマップを作る。
  ・外側の縁（半径の 83% より外）は 3D の形で作るので、テクスチャでは平らにする。
裏は星と点の輪（ここで描く）。

書き出し（1024px、Assets/_Art/Props/Coin/）：
  coin_basecolor.png        … 色（sRGB）
  coin_normal.png           … ノーマルマップ（OpenGL 向き = Unity と同じ。緑が上）
  coin_metallic_smoothness.png … R = 金属、A = なめらかさ（URP Lit の Metallic マップ）
UV の割り付け（build_coin.py と同じ）：
  表の円 = u 0〜0.5・v 0.5〜1、裏の円 = u 0.5〜1・v 0.5〜1、側面の帯 = v 0〜0.25。
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
SRC = os.path.join(ROOT, "ArtSource", "Casino", "Screen", "codex", "slot_fx_coin.png")
OUT = os.path.join(ROOT, "Assets", "_Art", "Props", "Coin")

SIZE = 1024
DISC = SIZE // 2          # 1 面の円の大きさ（px）
WORK = DISC * 2           # 描くときは 2 倍で描いて縮める
RIM_IN = 0.83             # これより外は 3D の縁（build_coin.py の RIM_SLOPE と同じ）

GOLD = np.array([1.00, 0.77, 0.34])      # 金の色（sRGB 0〜1）
GOLD_DARK = np.array([0.80, 0.55, 0.20])
FIELD = np.array([0.50, 0.06, 0.24])      # 赤紫の地
NORMAL_STRENGTH = 6.0


def radius_grid(n):
    y, x = np.mgrid[0:n, 0:n].astype(float)
    c = (n - 1) / 2
    return np.hypot(x - c, y - c) / (n / 2)


def soft_distance(mask, steps):
    """白い所の、ふちからの距離（0〜1）。けずり（MinFilter）を重ねて近似する。"""
    img = Image.fromarray((mask * 255).astype(np.uint8))
    acc = np.zeros(mask.shape)
    for _ in range(steps):
        acc += np.asarray(img, float) / 255
        img = img.filter(ImageFilter.MinFilter(3))
    return acc / steps


def blur(a, r):
    """ガウスぼかし（numpy で縦横に分けて）。"""
    k = int(np.ceil(r * 3))
    x = np.arange(-k, k + 1)
    w = np.exp(-x * x / (2 * r * r)); w /= w.sum()
    p = np.pad(a, k, mode="edge")
    p = sum(w[i] * p[:, i:i + a.shape[1]] for i in range(len(w)))
    return sum(w[i] * p[i:i + a.shape[0], :] for i in range(len(w)))


def front_disc():
    """表：スロットのコインの絵 → 色・高さ・金属の割合。"""
    im = Image.open(SRC).convert("RGBA")
    a = np.asarray(im, float) / 255
    ys, xs = np.nonzero(a[..., 3] > 0.5)
    cx, cy = (xs.min() + xs.max()) / 2, (ys.min() + ys.max()) / 2
    r = max(xs.max() - xs.min(), ys.max() - ys.min()) / 2
    crop = im.crop((int(cx - r), int(cy - r), int(cx + r), int(cy + r))).resize((WORK, WORK), Image.LANCZOS)
    c = np.asarray(crop, float)[..., :3] / 255
    mx, mn = c.max(-1), c.min(-1)
    lum = c @ np.array([0.299, 0.587, 0.114])
    # 金：赤＞緑＞青で、緑がそこそこある。赤紫：緑がとても少ない。
    goldness = np.clip((c[..., 1] - c[..., 2] * 0.6 - 0.12) * 4.0, 0, 1)
    goldness = np.maximum(goldness, np.clip((mn - 0.75) * 6, 0, 1))  # 白く光った所も金
    goldness = blur(goldness, 1.2)
    rr = radius_grid(WORK)

    # 色：金は塗った明るさを少し残して一定の金へ。地は暗めの赤紫にそろえる（光の描き込みを弱める）。
    shade = np.clip(lum / max(lum[goldness > 0.5].mean(), 1e-3), 0.6, 1.3)[..., None]
    gold_col = GOLD * (0.82 + 0.18 * shade)
    field_col = c * 0.45 + FIELD * 0.55
    col = gold_col * goldness[..., None] + field_col * (1 - goldness[..., None])

    # 高さ：金の所が盛り上がる。ふちからの距離で丸みを付け、塗りの明るさで細かい起伏を足す。
    dist = soft_distance(goldness > 0.5, 10)
    height = 0.55 * dist + 0.25 * blur(goldness, 2.0) + 0.20 * goldness * np.clip(lum, 0, 1)
    metal = goldness
    return finish_disc(col, height, metal, rr)


def star_points(cx, cy, r_out, r_in, n=5, rot=-90):
    pts = []
    for i in range(n * 2):
        ang = np.radians(rot + i * 180 / n)
        rad = r_out if i % 2 == 0 else r_in
        pts.append((cx + np.cos(ang) * rad, cy + np.sin(ang) * rad))
    return pts


def back_disc():
    """裏：赤紫の地に、面取りした星・点の輪・細い輪（金）。"""
    n = WORK
    c = (n - 1) / 2
    R = n / 2
    mask = Image.new("L", (n, n), 0)
    d = ImageDraw.Draw(mask)
    # 内側の細い輪（表の 0.72R の輪とそろえる）
    d.ellipse([c - 0.75 * R, c - 0.75 * R, c + 0.75 * R, c + 0.75 * R], outline=255, width=int(0.022 * R))
    # 点の輪
    for i in range(24):
        ang = np.radians(i * 15)
        x, y = c + np.cos(ang) * 0.65 * R, c + np.sin(ang) * 0.65 * R
        s = 0.028 * R
        d.ellipse([x - s, y - s, x + s, y + s], fill=255)
    ring_mask = np.asarray(mask, float) / 255
    # 星（大きい星と、その間の小さな光）
    star = Image.new("L", (n, n), 0)
    ds = ImageDraw.Draw(star)
    ds.polygon(star_points(c, c, 0.52 * R, 0.22 * R), fill=255)
    for i in range(5):
        ang = np.radians(-90 + 36 + i * 72)
        x, y = c + np.cos(ang) * 0.46 * R, c + np.sin(ang) * 0.46 * R
        ds.polygon(star_points(x, y, 0.07 * R, 0.022 * R, n=4, rot=ang * 180 / np.pi), fill=255)
    star_mask = np.asarray(star, float) / 255
    rr = radius_grid(n)

    # 星は面取りした形（ふちからの距離をそのまま高さに → 稜線が立つ）
    star_h = soft_distance(star_mask > 0.5, 70)
    ring_h = soft_distance(ring_mask > 0.5, 8)
    height = np.maximum(star_h * 2.5, ring_h * 0.7)
    gold = np.clip(np.maximum(star_mask, ring_mask), 0, 1)
    gold = blur(gold, 1.0)
    # 色：星の面ごとに少し明るさを変えると面取りが読みやすい
    facet = 0.85 + 0.15 * np.clip(star_h, 0, 1)
    gold_col = GOLD[None, None, :] * facet[..., None]
    # 地はわずかに放射状の筋（つや消しの地）
    ang = np.arctan2(*np.mgrid[0:n, 0:n] - c)
    field_col = FIELD[None, None, :] * (0.92 + 0.08 * np.sin(ang * 90))[..., None]
    col = gold_col * gold[..., None] + field_col * (1 - gold[..., None])
    return finish_disc(col, height, gold, rr)


def finish_disc(col, height, metal, rr):
    """縁（RIM_IN より外）は 3D の形の金。テクスチャでは平らで一定の金にする。"""
    rim = np.clip((rr - RIM_IN) / 0.01, 0, 1)
    rim_col = GOLD * 0.95
    col = col * (1 - rim[..., None]) + rim_col * rim[..., None]
    height = height * (1 - rim)
    metal = np.maximum(metal, rim)
    # 地のつや：金 0.82、赤紫のエナメル 0.55
    smooth = 0.55 + 0.27 * metal
    return col, height, metal, smooth


def normal_from_height(h, strength):
    gy, gx = np.gradient(h)
    nx, ny = -gx * strength, gy * strength   # 画像は下向きが +y なので、上向き（OpenGL）に直す
    nz = np.ones_like(h)
    l = np.sqrt(nx * nx + ny * ny + nz * nz)
    return np.stack([nx / l, ny / l, nz / l], -1)


def to_img(a, mode="RGB"):
    return Image.fromarray(np.clip(np.round(a * 255), 0, 255).astype(np.uint8), mode)


def main():
    os.makedirs(OUT, exist_ok=True)
    base = np.zeros((SIZE, SIZE, 3)); base[:] = GOLD * 0.95
    nrm = np.zeros((SIZE, SIZE, 3)); nrm[:] = (0.5, 0.5, 1.0)
    ms = np.zeros((SIZE, SIZE, 4)); ms[..., 0] = 1.0; ms[..., 3] = 0.78

    # 側面の帯（v 0〜0.25 = 画像の下 1/4）：金。縁のギザギザは 3D の形。少しだけ擦れた明るさの揺らぎを足す。
    rng = np.random.default_rng(6)
    band = slice(SIZE * 3 // 4, SIZE)
    noise = np.asarray(Image.fromarray((rng.random((SIZE // 4, SIZE)) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2)), float) / 255
    base[band] = GOLD_DARK * 0.25 + GOLD * 0.75 * (0.95 + 0.1 * noise[..., None])
    ms[band, :, 3] = 0.70 + 0.08 * noise

    def put(disc, x0):
        col, h, metal, smooth = disc
        n = normal_from_height(h, NORMAL_STRENGTH * (WORK / 1024))
        sl = (slice(0, DISC), slice(x0, x0 + DISC))  # 画像の上半分 = v 0.5〜1
        down = lambda a: np.asarray(Image.fromarray(a.astype(np.float32), "F").resize((DISC, DISC), Image.LANCZOS), float)
        base[sl] = np.stack([down(col[..., i]) for i in range(3)], -1)
        nn = np.stack([down(n[..., i]) for i in range(3)], -1)
        nn /= np.linalg.norm(nn, axis=-1, keepdims=True)
        nrm[sl] = nn * 0.5 + 0.5
        ms[sl[0], sl[1], 0] = down(metal)
        ms[sl[0], sl[1], 3] = down(smooth)

    put(front_disc(), 0)
    put(back_disc(), DISC)

    to_img(base).save(os.path.join(OUT, "coin_basecolor.png"))
    to_img(nrm).save(os.path.join(OUT, "coin_normal.png"))
    to_img(ms, "RGBA").save(os.path.join(OUT, "coin_metallic_smoothness.png"))
    print("[coin] textures ->", OUT)


if __name__ == "__main__":
    main()
