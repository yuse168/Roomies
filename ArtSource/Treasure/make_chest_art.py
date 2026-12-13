"""レアな宝箱の質感の絵（木・鉄・真鍮）。何度実行しても同じ絵。
プロジェクト直下で: python ArtSource/Treasure/make_chest_art.py
出力: Assets/_Art/Treasure/  *_albedo（色）・*_normal（凹凸）・*_mg（R=金属、A=つや）
館の木・金具にも使う（RoomiesMansionBuilder の素材表）。
"""
import math
import os

import numpy as np
from PIL import Image

OUT = os.path.join("Assets", "_Art", "Treasure")


def noise(h, w, scale, octaves=4, seed=0):
    r = np.random.default_rng(seed)
    out = np.zeros((h, w)); amp = 1.0; tot = 0.0
    for o in range(octaves):
        gh, gw = max(2, int(h / scale * 2 ** o)), max(2, int(w / scale * 2 ** o))
        g = r.random((gh, gw))
        ys = np.linspace(0, gh, h, endpoint=False); xs = np.linspace(0, gw, w, endpoint=False)
        y0 = np.floor(ys).astype(int); x0 = np.floor(xs).astype(int)
        fy = ys - y0; fx = xs - x0
        fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)
        y1 = (y0 + 1) % gh; x1 = (x0 + 1) % gw
        a = g[y0][:, x0]; b = g[y0][:, x1]; c = g[y1][:, x0]; d = g[y1][:, x1]
        top = a + (b - a) * fx[None, :]; bot = c + (d - c) * fx[None, :]
        out += (top + (bot - top) * fy[:, None]) * amp; tot += amp; amp *= .5
    return out / tot


def mix(a, b, t):
    t = np.clip(t, 0, 1)[..., None]
    return a * (1 - t) + b * t


def img(rgb):
    return Image.fromarray(np.clip(rgb * 255, 0, 255).astype(np.uint8))


def normal(hm, strength):
    gy, gx = np.gradient(hm)
    nx, ny = -gx * strength, gy * strength
    nz = np.ones_like(hm)
    l = np.sqrt(nx ** 2 + ny ** 2 + nz ** 2)
    return img(np.stack([nx / l, ny / l, nz / l], -1) * .5 + .5)


def mg(metal, gloss):
    m = np.clip(metal, 0, 1); g = np.clip(gloss, 0, 1)
    rgba = np.stack([m, m, m, g], -1)
    return Image.fromarray((rgba * 255).astype(np.uint8), "RGBA")


def save(name, im):
    im.save(os.path.join(OUT, name))


def wood(name, base, dark, seed, size=1024):
    """木目は u 方向（横）に流れる。くり返し。年輪・導管・摩耗・汚れ。"""
    h = w = size
    y = np.linspace(0, 1, h, endpoint=False)[:, None] * np.ones((1, w))
    x = np.linspace(0, 1, w, endpoint=False)[None, :] * np.ones((h, 1))
    # 横（木目の向き）に長く伸びた揺らぎ：縦に細かく、横にゆっくり変わるノイズ
    long1 = noise(h * 6, w, 220, 4, seed)[::6, :]
    long2 = noise(h * 10, w, 520, 3, seed + 1)[::10, :]
    warp = long1 * 3.0 + noise(h, w, 200, 2, seed + 7) * 1.2
    rings = np.sin((y * 11 + warp) * math.pi * 2)
    rings = np.sign(rings) * np.abs(rings) ** 1.6          # 年輪の線は細く、間はやわらかく
    streak = (long2 - .5) * 2
    pores = noise(h * 8, w, 900, 2, seed + 2)[::8, :]
    pores = (pores > .64).astype(float) * .45
    t = .55 + .16 * rings + .22 * streak - .22 * pores + .12 * (noise(h, w, 90, 3, seed + 3) - .5)
    rgb = mix(np.zeros((h, w, 3)) + base, np.zeros((h, w, 3)) + dark, 1 - t)
    # 使い込んだ明るい摩耗と、黒い汚れ
    wear = np.clip((noise(h, w, 60, 4, seed + 4) - .66) * 4, 0, 1)
    rgb = mix(rgb, np.zeros((h, w, 3)) + base * 1.35, wear * .55)
    grime = np.clip((noise(h, w, 120, 4, seed + 5) - .58) * 3, 0, 1)
    rgb = mix(rgb, np.zeros((h, w, 3)) + dark * .5, grime * .45)
    scratches = np.zeros((h, w))
    r = np.random.default_rng(seed + 6)
    for _ in range(90):
        x0, y0 = r.integers(0, w), r.integers(0, h)
        L = r.integers(20, 140); a = r.uniform(-.2, .2)
        for k in range(L):
            xx = int(x0 + k * math.cos(a)) % w; yy = int(y0 + k * math.sin(a)) % h
            scratches[yy, xx] = 1
    rgb = mix(rgb, np.zeros((h, w, 3)) + base * 1.5, scratches * .5)
    save(f"{name}_albedo.png", img(rgb))
    hm = rings * .18 - pores * .6 - scratches * .5 + wear * .1
    save(f"{name}_normal.png", normal(hm, 3.2))
    gloss = .32 + .14 * rings - .12 * grime + .1 * wear
    save(f"{name}_mg.png", mg(np.zeros((h, w)), gloss))


def iron(size=512, seed=20):
    h = w = size
    hammer = noise(h, w, 18, 3, seed)
    base = np.zeros((h, w, 3)) + np.array([.11, .11, .12])
    rgb = base * (0.75 + .5 * hammer)[..., None]
    rust = np.clip((noise(h, w, 50, 5, seed + 1) - .6) * 3.5, 0, 1)
    rust_c = mix(np.zeros((h, w, 3)) + [.36, .16, .07], np.zeros((h, w, 3)) + [.55, .27, .1], noise(h, w, 15, 3, seed + 2))
    rgb = mix(rgb, rust_c, rust)
    edge_polish = np.clip((noise(h, w, 30, 3, seed + 3) - .7) * 4, 0, 1)
    rgb = mix(rgb, np.zeros((h, w, 3)) + [.42, .42, .44], edge_polish * .5)
    save("iron_albedo.png", img(rgb))
    save("iron_normal.png", normal(hammer * .7 + rust * .4, 4.0))
    save("iron_mg.png", mg(.85 * (1 - rust), .42 - rust * .3 + edge_polish * .2))


def brass(size=512, seed=30):
    h = w = size
    n1 = noise(h, w, 40, 4, seed)
    rgb = mix(np.zeros((h, w, 3)) + [.55, .38, .14], np.zeros((h, w, 3)) + [.85, .66, .3], n1)
    patina = np.clip((noise(h, w, 60, 5, seed + 1) - .62) * 3, 0, 1)
    rgb = mix(rgb, np.zeros((h, w, 3)) + [.25, .42, .33], patina * .7)
    dirt = np.clip((noise(h, w, 25, 3, seed + 2) - .55) * 2, 0, 1)
    rgb = mix(rgb, np.zeros((h, w, 3)) + [.2, .14, .06], dirt * .4)
    save("brass_albedo.png", img(rgb))
    save("brass_normal.png", normal(n1 * .3 + patina * .4, 3.0))
    save("brass_mg.png", mg(1 - patina * .8, .62 - patina * .4 - dirt * .2))


def velvet(size=512, seed=40):
    """宝箱の内張り（暗い赤のビロード）。"""
    h = w = size
    n1 = noise(h, w, 10, 4, seed)
    rgb = np.zeros((h, w, 3)) + np.array([.32, .05, .07])
    rgb *= (0.75 + .5 * n1)[..., None]
    save("velvet_albedo.png", img(rgb))
    save("velvet_normal.png", normal(n1, 1.5))
    save("velvet_mg.png", mg(np.zeros((h, w)), .08 + .05 * n1))


def main():
    os.makedirs(OUT, exist_ok=True)
    wood("walnut", np.array([.42, .25, .13]), np.array([.17, .09, .045]), 1)
    wood("oak", np.array([.62, .44, .26]), np.array([.32, .2, .1]), 11)
    iron()
    brass()
    velvet()
    print("ok", OUT)


if __name__ == "__main__":
    main()
