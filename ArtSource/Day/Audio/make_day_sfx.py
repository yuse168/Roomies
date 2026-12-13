"""朝の切り替えで鳴らす鳥の声（計算で作る。録音や外部の素材は使っていない。何度実行しても同じ音）。
プロジェクト直下で: python ArtSource/Day/Audio/make_day_sfx.py
出力: Assets/Resources/Audio/day/birds.wav（GameAudio.Play("day/birds")）
"""
import os
import wave
import numpy as np

SR = 44100
rng = np.random.default_rng(20261213)


def env(n, attack=0.15, release=0.5):
    t = np.linspace(0, 1, n, endpoint=False)
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    r = np.clip((1 - t) / max(release, 1e-4), 0, 1)
    return np.sin(a * np.pi / 2) * np.sin(r * np.pi / 2)


def sweep(f0, f1, dur, curve=1.0, vib=0.0, vib_rate=0.0, harm=0.12):
    n = int(SR * dur)
    t = np.linspace(0, 1, n, endpoint=False)
    f = f0 + (f1 - f0) * (t ** curve)
    if vib:
        f = f * (1 + vib * np.sin(2 * np.pi * vib_rate * t * dur))
    ph = 2 * np.pi * np.cumsum(f) / SR
    return (np.sin(ph) + harm * np.sin(2 * ph) + harm * 0.4 * np.sin(3 * ph)) * env(n, 0.12, 0.55)


def chirp_sparrow():
    """チュン：上がってすぐ落ちる短い声。"""
    a = sweep(3600, 5200, 0.035, 0.7)
    b = sweep(5200, 3100, 0.07, 1.4)
    return np.concatenate([a, b])


def trill(notes=9, lo=4300, hi=5400):
    out = []
    for i in range(notes):
        f0 = hi if i % 2 == 0 else lo
        out.append(sweep(f0, f0 * 0.86, 0.034, 1.0, harm=0.08) * (0.65 + 0.35 * i / notes))
        out.append(np.zeros(int(SR * 0.012)))
    return np.concatenate(out)


def song():
    """ピーピー・ピチュイー：遠くの小鳥のふし。"""
    parts = [sweep(2900, 3300, 0.09, 1.0, vib=0.01, vib_rate=30), np.zeros(int(SR * 0.06)),
             sweep(2900, 3300, 0.09, 1.0, vib=0.01, vib_rate=30), np.zeros(int(SR * 0.05)),
             sweep(3400, 2500, 0.05, 1.0), sweep(2600, 4200, 0.22, 0.6, vib=0.03, vib_rate=40)]
    return np.concatenate(parts)


def place(buf, clip, at, gain, pan):
    i = int(at * SR)
    j = min(len(buf), i + len(clip))
    l = np.cos((pan + 1) * np.pi / 4) * gain
    r = np.sin((pan + 1) * np.pi / 4) * gain
    buf[i:j, 0] += clip[: j - i] * l
    buf[i:j, 1] += clip[: j - i] * r


def main():
    dur = 4.2
    n = int(SR * dur)
    buf = np.zeros((n, 2))

    # 朝の空気：ごく小さい、高い音を削った風の音（入りと終わりはなめらかに）
    noise = rng.standard_normal((n, 2))
    k = np.exp(-np.arange(400) / 60.0)
    k /= k.sum()
    for c in range(2):
        noise[:, c] = np.convolve(noise[:, c], k, mode="same")
    air = noise * 0.06 * env(n, 0.25, 0.35)[:, None]
    buf += air

    # 近くのスズメ（左右から）
    for at, pan, g in [(0.15, -0.5, 0.55), (0.32, -0.45, 0.45), (0.95, 0.55, 0.5), (1.08, 0.6, 0.4),
                       (1.9, -0.35, 0.5), (2.6, 0.4, 0.42), (2.74, 0.45, 0.35), (3.4, -0.55, 0.3)]:
        place(buf, chirp_sparrow() * (0.9 + 0.2 * rng.random()), at, g, pan)
    # さえずり
    place(buf, trill(10), 0.55, 0.28, 0.2)
    place(buf, trill(7, 4600, 5800), 2.15, 0.22, -0.15)
    # 遠くのふし
    place(buf, song(), 1.25, 0.2, 0.75)
    place(buf, song(), 3.0, 0.14, -0.7)

    # 小さな響き（朝の外の広さ）
    d1, d2 = int(SR * 0.071), int(SR * 0.113)
    wet = np.zeros_like(buf)
    wet[d1:, 0] += buf[:-d1, 1] * 0.22
    wet[d2:, 1] += buf[:-d2, 0] * 0.22
    buf += wet

    buf *= env(n, 0.04, 0.12)[:, None]
    buf /= max(1e-6, np.abs(buf).max())
    buf *= 0.8
    out = os.path.join("Assets", "Resources", "Audio", "day", "birds.wav")
    with wave.open(out, "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((buf * 32767).astype("<i2").tobytes())
    print("wrote", out)


if __name__ == "__main__":
    main()
