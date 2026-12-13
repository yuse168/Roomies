"""朝の切り替えと今日の収支の絵を作る（何度実行しても同じ絵）。
プロジェクト直下で: python ArtSource/Day/make_day_art.py
出力: Assets/_Art/UI/Day/ （取り込みの設定は DayScreenKit が直す）
"""
import math
import os
from PIL import Image

OUT = os.path.join("Assets", "_Art", "UI", "Day")


def lerp(a, b, t):
    return tuple(a[i] + (b[i] - a[i]) * t for i in range(len(a)))


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def gradient(path, stops, h=512, w=4):
    """縦のグラデーション。stops は (下からの位置 0..1, RGBA 0..1)。"""
    im = Image.new("RGBA", (w, h))
    px = im.load()
    for y in range(h):
        t = 1.0 - (y + 0.5) / h  # 画像の上が 1
        for i in range(len(stops) - 1):
            p0, c0 = stops[i]
            p1, c1 = stops[i + 1]
            if p0 <= t <= p1:
                c = lerp(c0, c1, smooth((t - p0) / (p1 - p0)))
                break
        else:
            c = stops[-1][1] if t > stops[-1][0] else stops[0][1]
        for x in range(w):
            px[x, y] = tuple(int(round(v * 255)) for v in c)
    im.save(path)


def ring(path, size=64, width=4.0):
    im = Image.new("RGBA", (size, size))
    px = im.load()
    r = size / 2 - 1
    c = size / 2
    for y in range(size):
        for x in range(size):
            d = math.hypot(x + 0.5 - c, y + 0.5 - c)
            a = max(0.0, min(1.0, r - d + 0.5)) * max(0.0, min(1.0, d - (r - width) + 0.5))
            px[x, y] = (255, 255, 255, int(a * 255))
    im.save(path)


def sun(path, size=512):
    """芯のくっきりした丸 ＋ やわらかい光の輪。色は白（Image の色で温かくする）。"""
    im = Image.new("RGBA", (size, size))
    px = im.load()
    c = size / 2
    core = size * 0.16
    for y in range(size):
        for x in range(size):
            d = math.hypot(x + 0.5 - c, y + 0.5 - c)
            disc = max(0.0, min(1.0, core - d + 1.0))
            halo = math.exp(-((d / (size * 0.22)) ** 2)) * 0.55 + math.exp(-((d / (size * 0.42)) ** 2)) * 0.25
            a = min(1.0, disc + halo * (1 - disc))
            px[x, y] = (255, 255, 255, int(a * 255))
    im.save(path)


def main():
    os.makedirs(OUT, exist_ok=True)
    ring(os.path.join(OUT, "day_ring.png"))
    # 夜：上は深い藍、下は少し紫がかる（HUD の濃い面と同じ系統）
    gradient(os.path.join(OUT, "day_night_sky.png"), [
        (0.0, (0.10, 0.07, 0.20, 1.0)),
        (0.45, (0.05, 0.06, 0.16, 1.0)),
        (1.0, (0.02, 0.03, 0.09, 1.0)),
    ])
    # 夜明け：地平線は橙、上へ桃色 → 透明（夜の上に重ねる）
    gradient(os.path.join(OUT, "day_dawn_sky.png"), [
        (0.0, (1.00, 0.62, 0.30, 1.0)),
        (0.22, (1.00, 0.72, 0.45, 0.95)),
        (0.5, (0.93, 0.55, 0.62, 0.65)),
        (0.8, (0.55, 0.45, 0.80, 0.25)),
        (1.0, (0.40, 0.40, 0.80, 0.0)),
    ])
    sun(os.path.join(OUT, "day_sun.png"))


if __name__ == "__main__":
    main()
