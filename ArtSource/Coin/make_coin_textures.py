"""金色のコインのテクスチャを作る（2026/12/06。同じ日の夕方にデフォルメ寄りへ作り直し）。ふつうの Python（Pillow と numpy）で動かす。

    python ArtSource/Coin/make_coin_textures.py

模様はここで描く（ゲームらしく、太くシンプルな形。遠くからでも形が読めるように浮き彫りを深く）。
  12/6 18 時：メリハリ版。浮き彫りは上の面を平らにし、側面を急な細い面取りにする（光の面と影の面をはっきり分ける）。
  表：王冠（3 つの山と玉、帯に 3 つの宝石）。裏：太い星と 5 つの点。両面とも内側に太い輪。
  地の色はスロットのコインの絵（ArtSource/Casino/Screen/codex/slot_fx_coin.png）の赤紫（中央値）に合わせた。
  外側の縁（半径の 75% より外）は 3D の形で作るので、テクスチャでは平らにする。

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
OUT = os.path.join(ROOT, "Assets", "_Art", "Props", "Coin")

SIZE = 1024
DISC = SIZE // 2          # 1 面の円の大きさ（px）
WORK = DISC * 2           # 描くときは 2 倍で描いて縮める
RIM_IN = 0.75             # これより外は 3D の縁（build_coin.py の RIM_SLOPE と同じ）

GOLD = np.array([1.00, 0.84, 0.30])      # 金の色（sRGB 0〜1。明るく黄色寄り）
GOLD_DARK = np.array([0.86, 0.62, 0.16])
FIELD = np.array([0.44, 0.02, 0.12])      # 赤紫の地（fx_coin の赤紫の中央値）
GEM = np.array([0.95, 0.22, 0.52])        # 王冠の宝石
NORMAL_STRENGTH = 14.0                    # 浮き彫りの側面の急さ（BEVEL と組で決まる）
BEVEL = 11                                # 浮き彫りの側面の幅（描くときの px）
SMOOTH_GOLD, SMOOTH_FIELD, SMOOTH_GEM = 0.68, 0.45, 0.78   # 光沢は残し、映り込みは控えめ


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


def rounded(img, r):
    """形の角を丸める（ぼかして半分で切る）。"""
    return img.filter(ImageFilter.GaussianBlur(r)).point(lambda v: 255 if v >= 128 else 0)


def arr(img):
    return np.asarray(img, float) / 255


def plateau(mask, steps=BEVEL):
    """角の立った浮き彫り：ふちから steps px だけ急な斜面、その内側は平ら。"""
    return np.clip(soft_distance(mask > 0.5, steps), 0, 1)


def ring(n, c, R):
    img = Image.new("L", (n, n), 0)
    w = 0.045 * R
    ImageDraw.Draw(img).ellipse([c - 0.69 * R, c - 0.69 * R, c + 0.69 * R, c + 0.69 * R], outline=255, width=int(w))
    return img


def star_points(cx, cy, r_out, r_in, n=5, rot=-90):
    pts = []
    for i in range(n * 2):
        ang = np.radians(rot + i * 180 / n)
        rad = r_out if i % 2 == 0 else r_in
        pts.append((cx + np.cos(ang) * rad, cy + np.sin(ang) * rad))
    return pts


def field_color(n):
    """地：赤紫。真ん中を少し明るく（平らに見えないように）。"""
    rr = radius_grid(n)
    k = (1.12 - 0.22 * np.clip(rr / RIM_IN, 0, 1))[..., None]
    return np.clip(FIELD[None, None, :] * k, 0, 1)


def front_disc():
    """表：太い王冠。"""
    n = WORK; c = (n - 1) / 2; R = n / 2; S = 0.92 * R
    crown = Image.new("L", (n, n), 0)
    d = ImageDraw.Draw(crown)
    P = lambda x, y: (c + x * S, c + y * S)
    # 山の部分（3 つの山）
    d.polygon([P(-0.43, 0.06), P(-0.52, -0.24), P(-0.22, -0.02), P(0, -0.34), P(0.22, -0.02), P(0.52, -0.24), P(0.43, 0.06)], fill=255)
    # 帯（山とは細いすき間で分ける → 形が読みやすい）
    band = Image.new("L", (n, n), 0)
    ImageDraw.Draw(band).rounded_rectangle([*P(-0.47, 0.10), *P(0.47, 0.34)], radius=0.07 * S, fill=255)
    # 山の上の玉
    for x, y, r in ((-0.52, -0.29, 0.085), (0, -0.40, 0.095), (0.52, -0.29, 0.085)):
        d.ellipse([*P(x - r, y - r), *P(x + r, y + r)], fill=255)
    crown = rounded(crown, 0.008 * S)
    band = rounded(band, 0.004 * S)
    # 帯の宝石（金の中にはめ込む）
    gems = Image.new("L", (n, n), 0)
    dg = ImageDraw.Draw(gems)
    for x, r in ((-0.25, 0.055), (0, 0.07), (0.25, 0.055)):
        dg.ellipse([*P(x - r, 0.21 - r), *P(x + r, 0.21 + r)], fill=255)
    gem = arr(gems)
    body_m, band_m = arr(crown), np.clip(arr(band) - gem, 0, 1)
    ring_m = arr(ring(n, c, R))
    gold = np.clip(body_m + band_m + ring_m, 0, 1)

    height = np.maximum.reduce([plateau(body_m), plateau(band_m), plateau(ring_m)])
    height = np.maximum(height, gem * (0.35 + 0.65 * plateau(gem, 5)))   # 宝石：金の穴の底から立ち上がる、角の立った粒
    return compose(gold, gem, height)


def back_disc():
    """裏：太い星（面取りした稜線）と 5 つの点。"""
    n = WORK; c = (n - 1) / 2; R = n / 2
    star = Image.new("L", (n, n), 0)
    ImageDraw.Draw(star).polygon(star_points(c, c, 0.56 * R, 0.29 * R), fill=255)
    star = rounded(star, 0.006 * R)
    dots = Image.new("L", (n, n), 0)
    dd = ImageDraw.Draw(dots)
    for i in range(5):
        ang = np.radians(-90 + 36 + i * 72)
        x, y = c + np.cos(ang) * 0.53 * R, c + np.sin(ang) * 0.53 * R
        s = 0.055 * R
        dd.ellipse([x - s, y - s, x + s, y + s], fill=255)
    star_m, dot_m, ring_m = arr(star), arr(dots), arr(ring(n, c, R))
    # 星：ふちからの距離をそのまま高さに → 稜線が立った面取りの星。てっぺんは少し丸める
    height = np.maximum.reduce([plateau(star_m), plateau(dot_m), plateau(ring_m)])
    gold = np.clip(star_m + dot_m + ring_m, 0, 1)
    return compose(gold, np.zeros_like(gold), height)


def compose(gold, gem, height):
    n = gold.shape[0]
    rr = radius_grid(n)
    gold_s = blur(gold, 0.6); gem_s = blur(gem, 0.6)
    # 金：高い所ほど少し明るく（デフォルメの塗りのような明暗）
    gold_col = GOLD_DARK * 0.25 + GOLD * 0.75 * (0.9 + 0.2 * np.clip(height, 0, 1))[..., None]
    col = field_color(n) * (1 - gold_s - gem_s)[..., None] + gold_col * gold_s[..., None] + GEM * gem_s[..., None]
    metal = gold_s
    smooth = SMOOTH_FIELD + (SMOOTH_GOLD - SMOOTH_FIELD) * gold_s + (SMOOTH_GEM - SMOOTH_FIELD) * gem_s
    # 縁（RIM_IN より外）は 3D の形の金。テクスチャでは平らで一定の金にする。
    rim = np.clip((rr - RIM_IN) / 0.01, 0, 1)
    col = col * (1 - rim[..., None]) + GOLD * rim[..., None]
    height = height * (1 - rim)
    metal = np.maximum(metal, rim)
    smooth = smooth * (1 - rim) + SMOOTH_GOLD * rim
    return np.clip(col, 0, 1), height, metal, smooth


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
    base = np.zeros((SIZE, SIZE, 3)); base[:] = GOLD
    nrm = np.zeros((SIZE, SIZE, 3)); nrm[:] = (0.5, 0.5, 1.0)
    ms = np.zeros((SIZE, SIZE, 4)); ms[..., 0] = 1.0; ms[..., 3] = SMOOTH_GOLD

    # 側面の帯（v 0〜0.25 = 画像の下 1/4）：金。刻みは 3D の形。少しだけ明るさの揺らぎを足す。
    rng = np.random.default_rng(6)
    band = slice(SIZE * 3 // 4, SIZE)
    noise = np.asarray(Image.fromarray((rng.random((SIZE // 4, SIZE)) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2)), float) / 255
    base[band] = GOLD_DARK * 0.2 + GOLD * 0.8 * (0.95 + 0.08 * noise[..., None])
    ms[band, :, 3] = SMOOTH_GOLD - 0.06 + 0.06 * noise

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
