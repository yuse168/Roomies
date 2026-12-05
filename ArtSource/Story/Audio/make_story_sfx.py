"""導入コミックと貧乏神ずもうの効果音を、計算だけで作る（録音や外部の素材は使っていない。2026/12/04）。

使い方（プロジェクトの直下で）:
    python ArtSource/Story/Audio/make_story_sfx.py

Assets/Resources/Audio/comic/ と Assets/Resources/Audio/sumo/ に WAV（44.1kHz・16bit・モノラル）を書き出す。乱数の種は固定。
"""
import os
import wave
import numpy as np

SR = 44100
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "Assets", "Resources", "Audio")
rng = np.random.default_rng(20261204)


def t(seconds):
    return np.arange(int(SR * seconds)) / SR


def tone(freq, seconds, tau, harmonics=((1, 1.0),)):
    x = t(seconds)
    return sum(a * np.sin(2 * np.pi * freq * h * x) for h, a in harmonics) * np.exp(-x / tau)


def noise(seconds):
    return rng.standard_normal(int(SR * seconds))


def lowpass(x, a):
    y = np.zeros_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc += a * (v - acc)
        y[i] = acc
    return y


def place(buf, sound, at, gain=1.0):
    i = int(SR * at)
    j = min(len(buf), i + len(sound))
    buf[i:j] += sound[: j - i] * gain


def save(folder, name, x, peak=0.8, fade=0.03):
    x = np.asarray(x, dtype=np.float64)
    x = x - x.mean()
    x = x / max(1e-9, np.abs(x).max()) * peak
    n = int(SR * fade)
    x[-n:] *= np.cos(np.linspace(0, np.pi / 2, n)) ** 2
    f = int(SR * 0.003)
    x[:f] *= np.linspace(0, 1, f)
    out = os.path.join(ROOT, folder)
    os.makedirs(out, exist_ok=True)
    with wave.open(os.path.join(out, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())
    print(f"{folder}/{name}.wav  {len(x) / SR:.2f}s")


def page():
    """ページをめくる：紙がこすれる音（ザッ）＋最後にパサッ。"""
    d = 0.45
    x = t(d)
    env = np.interp(x, [0, 0.05, 0.3, 0.45], [0, 1, 0.5, 0])
    swish = lowpass(noise(d), 0.35) * env
    y = swish + lowpass(noise(d), 0.08) * env * 0.6
    place(y, lowpass(noise(0.06), 0.5) * np.exp(-t(0.06) / 0.015), 0.33, 1.2)
    return y


def panel():
    """コマが出る：短い紙のタッ。"""
    d = 0.12
    return lowpass(noise(d), 0.4) * np.exp(-t(d) / 0.02) + tone(180, d, 0.02) * 0.4


def pop():
    """吹き出しがはじける：ポン（上がる高さ）。"""
    d = 0.16
    x = t(d)
    f = 520 + 600 * (x / d)
    y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-x / 0.05)
    return y + noise(d) * np.exp(-x / 0.006) * 0.2


def shove():
    """体当たり：ドスッ（低い音と布のこすれ）。"""
    d = 0.3
    x = t(d)
    thump = np.sin(2 * np.pi * np.cumsum(120 - 60 * x / d) / SR) * np.exp(-x / 0.07)
    return thump + lowpass(noise(d), 0.25) * np.exp(-x / 0.04) * 0.5


def whiff():
    """体当たりの空振り：ヒュッ。"""
    d = 0.22
    x = t(d)
    env = np.sin(np.pi * x / d) ** 2
    return lowpass(noise(d), 0.6) * env * 0.7


def swap():
    """貧乏神がうつる：ふわっと下がる不気味な音（ヒュルル）。"""
    d = 0.7
    x = t(d)
    f = 900 * np.exp(-x * 2.2) + 220
    wob = 1 + 0.03 * np.sin(2 * np.pi * 9 * x)
    y = np.sin(2 * np.pi * np.cumsum(f * wob) / SR) * np.exp(-x / 0.35)
    return y + np.sin(2 * np.pi * np.cumsum(f * 1.5 * wob) / SR) * np.exp(-x / 0.25) * 0.3


def fall():
    """奈落へ落ちる：ヒュー……と下がる音。"""
    d = 1.1
    x = t(d)
    f = 1200 * np.exp(-x * 1.6) + 160
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.interp(x, [0, 0.1, 0.9, 1.1], [0, 1, 0.6, 0])


def bell():
    """試合の始まりと終わり：拍子木（カン、カン）。"""
    y = np.zeros(int(SR * 0.6))
    for at in (0.0, 0.22):
        hit = tone(1850, 0.3, 0.035, ((1, 1.0), (2.7, 0.35), (5.1, 0.12))) + noise(0.3) * np.exp(-t(0.3) / 0.004) * 0.3
        place(y, hit, at)
    return y


def crumble():
    """土俵のふちが崩れる：ゴロゴロ。"""
    d = 0.9
    x = t(d)
    rumble = lowpass(noise(d), 0.03) * np.interp(x, [0, 0.1, 0.9], [0, 1, 0])
    y = rumble * 3
    for i in range(7):
        place(y, lowpass(noise(0.08), 0.3) * np.exp(-t(0.08) / 0.02), 0.05 + i * 0.1 + rng.random() * 0.05, 0.6)
    return y


def laugh():
    """貧乏神の笑い（ヒッヒッヒ）：鼻にかかった高い声のような 3 音。"""
    y = np.zeros(int(SR * 0.8))
    for i in range(3):
        d = 0.16
        x = t(d)
        f0 = 620 - i * 40
        v = sum(a * np.sin(2 * np.pi * f0 * h * x) for h, a in ((1, 1), (2, 0.5), (3, 0.35), (4, 0.2)))
        v *= np.sin(np.pi * x / d) ** 1.5
        v += lowpass(noise(d), 0.5) * np.sin(np.pi * x / d) * 0.25
        place(y, v, i * 0.2)
    return y


save("comic", "page", page())
save("comic", "panel", panel(), peak=0.5)
save("comic", "pop", pop(), peak=0.55)
save("sumo", "shove", shove())
save("sumo", "whiff", whiff(), peak=0.5)
save("sumo", "swap", swap(), peak=0.7)
save("sumo", "fall", fall(), peak=0.6)
save("sumo", "bell", bell(), peak=0.75)
save("sumo", "crumble", crumble(), peak=0.7)
save("sumo", "laugh", laugh(), peak=0.65)
