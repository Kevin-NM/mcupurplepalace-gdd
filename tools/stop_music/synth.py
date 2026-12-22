"""小型合成器：每個樂器都回傳從起音那一格開始的單聲道波形，放上拍格時不需要補償。"""
import numpy as np
from functools import lru_cache
from scipy.signal import butter, sosfilt, fftconvolve
SR = 48000
rng = np.random.default_rng(15)


def hz(n): return 440.0 * 2 ** ((n - 69) / 12)
def T(d): return np.arange(int(round(d * SR))) / SR
def filt(x, kind, f, order=2): return sosfilt(butter(order, f, kind, fs=SR, output='sos'), x)
def noise(d): return rng.uniform(-1, 1, int(round(d * SR)))
def fade(x, d=.004):
    n = min(len(x), int(d * SR)); x = x.copy(); x[-n:] *= np.linspace(1, 0, n); return x
def gate(n, d, atk, rel):
    """d 秒後放開，rel 秒內收乾淨。"""
    t = np.arange(n) / SR; return np.clip(t / atk, 0, 1) * np.clip((d + rel - t) / rel, 0, 1) ** 1.5
def phase(f, n):
    f = np.broadcast_to(f, (n,)); return 2 * np.pi * (np.cumsum(f) - f[0]) / SR


def rich(f, n, amps, damp=0., power=.8, ph0=0.):
    """加法合成；damp 讓高次泛音先消失，聽起來像濾波包絡。f 可以隨時間變化。"""
    p = phase(f, n); t = np.arange(n) / SR; top = float(np.max(f)); y = np.zeros(n)
    for k, a in enumerate(amps, 1):
        if k * top > 15000: break
        if a: y += a * np.sin(k * p + ph0 * k) * (np.exp(-t * damp * k ** power) if damp else 1)
    return y


SAW = [1 / k for k in range(1, 48)]
SQR = [(1 / k if k % 2 else 0) for k in range(1, 48)]
REED = [1, .55, .75, .38, .42, .2, .24, .12, .13, .08, .07, .04, .04, .02]


# ---------------------------------------------------------------- 打擊
@lru_cache(None)
def kick():
    t = T(.34); f = 47 + 105 * np.exp(-t * 34); y = np.sin(phase(f, len(t))) * np.exp(-t * 11) + .35 * filt(noise(.34), 'high', 2500) * np.exp(-t * 260)
    return fade(np.tanh(y * 1.5) * .8)
@lru_cache(None)
def conga(kind):
    f, d = dict(open=(212, 9), low=(152, 8), slap=(330, 38), heel=(118, 34))[kind]; t = T(.4)
    y = np.sin(phase(f * (1 + .10 * np.exp(-t * 45)), len(t))) * np.exp(-t * d) + .4 * np.sin(2 * np.pi * f * 1.58 * t) * np.exp(-t * d * 2.2)
    return fade(y * .8 + filt(noise(.4), 'band', (900, 5200)) * np.exp(-t * (130 if kind != 'slap' else 70)) * (.5 if kind != 'slap' else 1.6))
@lru_cache(None)
def bell(accent):
    t = T(.22); y = rich(562, len(t), SQR, 9) * .5 + rich(845, len(t), SQR, 11) * .55
    return fade(filt(y, 'band', (480, 5200)) * np.exp(-t * (15 if accent else 26)))
@lru_cache(None)
def guiro(d):
    """刮葫蘆：一串越來越密的小顆粒。"""
    n = int((d + .05) * SR); y = np.zeros(n); k = int(d * 92); g = filt(noise(.012), 'band', (2300, 7800)) * np.exp(-T(.012) * 300)
    for i in range(k):
        a = int((i / k) ** .85 * d * SR); y[a:a + len(g)] += g[:n - a] * (.55 + .45 * i / k) * (1 if i else 1.6)
    return fade(y)
@lru_cache(None)
def shaker(accent): t = T(.09); return fade(filt(noise(.09), 'high', 6200) * np.minimum(1, t / .002) * np.exp(-t * (48 if accent else 80)))
@lru_cache(None)
def hat(op): t = T(.30 if op else .07); return fade(filt(noise(len(t) / SR), 'high', 7600) * np.exp(-t * (13 if op else 75)))
@lru_cache(None)
def clap():
    t = T(.24); n = filt(noise(.24), 'band', (900, 4200)); e = np.exp(-t * 26) * .8
    for a in (.0, .009, .019): e += (t >= a) * np.exp(-np.maximum(0, t - a) * 240)
    return fade(n * e)
@lru_cache(None)
def timbale(f):
    t = T(.36); y = np.sin(phase(f * (1 + .05 * np.exp(-t * 60)), len(t))) * np.exp(-t * 12) + .6 * np.sin(2 * np.pi * f * 1.51 * t) * np.exp(-t * 17) + .35 * np.sin(2 * np.pi * f * 2.33 * t) * np.exp(-t * 24)
    return fade(y * .7 + filt(noise(.36), 'high', 2800) * np.exp(-t * 60) * .5)
@lru_cache(None)
def snare(): t = T(.22); return fade(filt(noise(.22), 'high', 1400) * np.exp(-t * 24) * .8 + np.sin(phase(188 * (1 + .3 * np.exp(-t * 50)), len(t))) * np.exp(-t * 24) * .7)
@lru_cache(None)
def crash(): t = T(2.4); return fade(filt(noise(2.4), 'high', 4200) * np.exp(-t * 1.9) + .25 * filt(noise(2.4), 'band', (1800, 4200)) * np.exp(-t * 4), .3)
def swell(d): t = T(d); return filt(noise(d), 'high', 3800) * (t / d) ** 3 * np.clip((d - t) / .004, 0, 1)


# ---------------------------------------------------------------- 有音高的樂器
@lru_cache(None)
def bass(n, d):
    N = int((d + .06) * SR); f = hz(n); y = rich(f, N, [1, .55, .36, .22, .14, .09, .06], 4.5) + .35 * np.sin(phase(f, N)); t = np.arange(N) / SR
    return np.tanh(y * 1.25) * gate(N, d, .004, .05) * (.72 + .28 * np.exp(-t * 9)) + .10 * filt(noise(N / SR), 'band', (700, 2600)) * np.exp(-t * 140)
@lru_cache(None)
def organ(n, d, wob=6.3):
    """電子琴：拉桿音色加旋轉喇叭。"""
    N = int((d + .06) * SR); t = np.arange(N) / SR; f = hz(n) * (1 + .0028 * np.sin(2 * np.pi * wob * t)); p = phase(f, N)
    y = .55 * np.sin(p * .5) + np.sin(p) + .62 * np.sin(2 * p) + .30 * np.sin(3 * p) + .32 * np.sin(4 * p) + .10 * np.sin(6 * p) + .12 * np.sin(8 * p)
    return y * (1 + .16 * np.sin(2 * np.pi * wob * t + 1)) * gate(N, d, .003, .035) * .42 + .05 * filt(noise(N / SR), 'high', 3000) * np.exp(-t * 300)
@lru_cache(None)
def brass(n, d, bright=1.0):
    N = int((d + .08) * SR); t = np.arange(N) / SR; y = np.zeros(N); sc = 1 - .022 * np.exp(-t * 55)
    for c in (-.09, 0, .08): y += rich(hz(n + c) * sc, N, SAW[:int(10 + 16 * bright)], 2.2 / bright, .7, c * 9)
    y = y + .5 * rich(hz(n) * sc, N, SAW[:30], 26, .5); return filt(np.tanh(y * .5), 'high', 160) * gate(N, d, .007, .06) * .8
@lru_cache(None)
def reed(n, d, vib=.005):
    """口風琴：兩片簧片，稍微走開一點。"""
    N = int((d + .07) * SR); t = np.arange(N) / SR; w = 1 + vib * np.clip((t - .12) / .15, 0, 1) * np.sin(2 * np.pi * 5.6 * t)
    y = rich(hz(n) * w, N, REED) + .7 * rich(hz(n) * 1.0035 * w, N, REED, ph0=.6); return filt(y, 'low', 5200) * gate(N, d, .010, .05) * .26
@lru_cache(None)
def vibes(n, d=1.2): t = T(d); f = hz(n); return fade((np.sin(2 * np.pi * f * t) * np.exp(-t * 3.6) + .30 * np.sin(2 * np.pi * f * 3.98 * t) * np.exp(-t * 13) + .10 * np.sin(2 * np.pi * f * 9.9 * t) * np.exp(-t * 40)) * (1 + .18 * np.sin(2 * np.pi * 5.5 * t)) * np.minimum(1, t * 900), .05)
@lru_cache(None)
def keys(n, d):
    """電鋼琴（FM）。"""
    N = int((d + .10) * SR); t = np.arange(N) / SR; p = 2 * np.pi * hz(n) * t
    return (np.sin(p + (1.7 * np.exp(-t * 9) + .25) * np.sin(p)) + .22 * np.sin(p * 2 + .8 * np.exp(-t * 26) * np.sin(p * 14))) * np.exp(-t * 2.4) * gate(N, d, .002, .09) * .55
@lru_cache(None)
def strings(n, d):
    N = int((d + .35) * SR); y = np.zeros(N); t = np.arange(N) / SR
    for i, c in enumerate((-.12, -.05, .04, .11)): y += rich(hz(n + c) * (1 + .0025 * np.sin(2 * np.pi * (5.1 + i * .3) * t + i)), N, SAW[:16], ph0=i * 1.7)
    return filt(y, 'low', 3400) * gate(N, d, .09, .33) * .16
def theremin(ns, ds, vib=.022):
    """一串音滑過去。"""
    f = np.concatenate([np.full(int(d * SR), hz(n)) for n, d in zip(ns, ds)]); f = np.exp(filt(np.log(f) - np.log(f[0]), 'low', 5, 1) + np.log(f[0])); N = len(f); t = np.arange(N) / SR
    p = phase(f * (1 + vib * np.sin(2 * np.pi * 6.1 * t)), N); return (np.sin(p) + .22 * np.sin(2 * p) + .08 * np.sin(3 * p)) * gate(N, N / SR - .2, .06, .2) * .5


# ---------------------------------------------------------------- 混音
def room(seconds=1.3, bright=5200, seed=3):
    """左右不同的尾音；前 12 毫秒留空，起音保持清楚。"""
    r = np.random.default_rng(seed); n = int(seconds * SR); t = np.arange(n) / SR; out = []
    for _ in range(2):
        y = r.normal(size=n) * np.exp(-t * 6.9 / seconds) * (t > .012); y = filt(filt(y, 'low', bright), 'high', 260); out.append(y / np.sqrt(np.sum(y ** 2)))
    return out


class Mix:
    def __init__(s, seconds): s.n = int(seconds * SR); s.stems = {}; s.log = []
    def put(s, stem, beat, y, gain=1., pan=0., send=.12, spb=24000):
        a = int(round(beat * spb)); y = y[:max(0, s.n - a)]
        if a < 0 or not len(y): return
        d = s.stems.setdefault(stem, [np.zeros((2, s.n)), np.zeros((2, s.n))]); th = (pan + 1) * np.pi / 4; l, r = np.cos(th) * 1.4142 * gain, np.sin(th) * 1.4142 * gain
        d[0][0, a:a + len(y)] += y * l; d[0][1, a:a + len(y)] += y * r
        if send: d[1][0, a:a + len(y)] += y * l * send; d[1][1, a:a + len(y)] += y * r * send
    def stem(s, k):
        dry, wet = s.stems[k]; ir = room(); return dry + np.stack([fftconvolve(wet[c], ir[c])[:s.n] for c in (0, 1)])


def squash(x, thr=.5, ratio=2.5, atk=.012, rel=.16):
    """溫和的總線壓縮：先慢後快會出現唧筒聲，所以用 5 毫秒一格的峰值包絡。"""
    h = int(.005 * SR); n = x.shape[1] // h + 1; e = np.array([np.abs(x[:, i * h:(i + 1) * h]).max() if i * h < x.shape[1] else 0 for i in range(n)]); g = np.empty(n); s = 0.
    for i, v in enumerate(e): s += (v - s) * (1 - np.exp(-.005 / (atk if v > s else rel))); g[i] = 1 if s <= thr else (thr + (s - thr) / ratio) / s
    return x * np.interp(np.arange(x.shape[1]), np.arange(n) * h, g)


def limit(x, ceil=.86):
    """預看 3 毫秒的峰值限制器，不剪波形。"""
    from scipy.ndimage import minimum_filter1d, uniform_filter1d
    g = np.minimum(1, ceil / np.maximum(1e-9, np.abs(x).max(0))); w = int(.006 * SR); return x * uniform_filter1d(minimum_filter1d(g, w), w // 2)
