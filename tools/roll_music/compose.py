"""第 02 關《靈感滾雪球》的配樂：越滾越起勁，但一直留在後面。F 大調，112 拍，48 小節無縫循環。沿用 tools/stop_music/synth.py 的樂器與混音。
python tools/roll_music/compose.py      -> local_test/RollAudio/Roll.wav、LocalMusic/Roll.ogg（不進 Git），並印出量測"""
import os, sys, subprocess, shutil
import numpy as np, soundfile as sf
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../..'); sys.path.insert(0, ROOT + '/tools/stop_music')
from synth import *
SPB = int(round(SR * 60 / 112)); B = SPB / SR; BARS = 48; R = np.random.default_rng(2); LEN = BARS * 4 * SPB; TAIL = 3 * SR
N = {k: v for v, k in enumerate(('C', 'C#', 'D', 'Eb', 'E', 'F', 'F#', 'G', 'G#', 'A', 'Bb', 'B'))}
def m(s): return N[s[:-1]] + 12 * (int(s[-1]) + 1)
CH = dict(F=('F2', 'A3 C4 F4'), Dm=('D2', 'A3 D4 F4'), Bb=('Bb1', 'Bb3 D4 F4'), C=('C2', 'G3 C4 E4'), Gm=('G2', 'Bb3 D4 G4'), Am=('A1', 'A3 C4 E4'), C7=('C2', 'Bb3 C4 E4'), FA=('A1', 'A3 C4 F4'))
A = 'F F Bb C F Dm Gm C7'.split(); A2 = 'F FA Bb C Dm Bb C7 F'.split(); Bp = 'Bb C Am Dm Gm C7 F F'.split(); Cp = 'Dm Am Bb F Gm Dm Bb C7'.split()
FORM = A + A2 + Bp + A + Cp + A2                                    # 輕、進來、往上、收小、轉暗、回家
LEVEL = (0, 1, 2, 1, 0, 2)

@lru_cache(None)
def marimba(n, d=.5):
    """玫瑰木琴：基音加四倍音，很快就乾"""
    t = T(d); f = hz(n); y = np.sin(2 * np.pi * f * t) * np.exp(-t * 7.5 * (f / 300) ** .35) + .24 * np.sin(2 * np.pi * f * 3.94 * t) * np.exp(-t * 26) + .05 * np.sin(2 * np.pi * f * 9.6 * t) * np.exp(-t * 60); knock = filt(np.random.default_rng(n).normal(size=len(t)), 'band', (300, 1500)) * np.exp(-t * 140) * .10
    return fade((y + knock) * np.minimum(1, t / .0025) * .6, .01)
@lru_cache(None)
def pizz(n, d=.42):
    """撥弦低音"""
    t = T(d); f = hz(n) * (1 + .008 * np.exp(-t * 40)); y = rich(f, len(t), [1, .55, .28, .12, .05], 5.0); return fade(y * np.exp(-t * 6.0) * np.minimum(1, t / .004) * .8, .01)
@lru_cache(None)
def uke(n, d=.40):
    k = int(d * SR); p = max(2, int(SR / hz(n))); g = np.random.default_rng(n * 3).uniform(-1, 1, p); g = np.convolve(np.r_[g, g], np.ones(5) / 5, 'same')[:p]; y = np.empty(k); buf = g.copy()
    for i in range(0, k, p): L = min(p, k - i); y[i:i + L] = buf[:L]; buf = .5 * (buf + np.roll(buf, 1)) * .985
    t = np.arange(k) / SR; return fade(filt(y, 'band', (180, 3600)) * np.exp(-t * 5) * .55, .02)
@lru_cache(None)
def whistle(n, d):
    k = int((d + .08) * SR); t = np.arange(k) / SR; f = hz(n) * (1 + .006 * np.sin(2 * np.pi * 5.2 * t) * np.clip((t - .12) * 6, 0, 1)); y = np.sin(2 * np.pi * np.cumsum(f) / SR) + .06 * np.sin(4 * np.pi * np.cumsum(f) / SR) + .03 * filt(np.random.default_rng(n).normal(size=k), 'band', (900, 2600)); return fade(y * np.minimum(1, t / .035) * np.clip((d + .08 - t) / .08, 0, 1) * .5, .01)
@lru_cache(None)
def wood(k): t = T(.10); f = (900, 680, 1180)[k]; return fade((np.sin(2 * np.pi * f * t) + .3 * np.sin(2 * np.pi * f * 2.7 * t)) * np.exp(-t * 70) * .5)
@lru_cache(None)
def brush(k): t = T(.12); return fade(filt(np.random.default_rng(k).normal(size=len(t)), 'band', (2400, 6800)) * np.exp(-t * 34) * np.minimum(1, t / .006) * .5)
@lru_cache(None)
def thump(k): t = T(.22); return fade(np.sin(2 * np.pi * np.cumsum(70 + 50 * np.exp(-t * 45)) / SR) * np.exp(-t * 17) * .8)

mix = Mix(LEN / SR + TAIL / SR); put = lambda s, b, y, g=1., p=0., r=.12: mix.put(s, max(0, b + (.035 if (b * 2) % 2 == 1 else 0) + R.normal(0, .005)), y, g * R.uniform(.88, 1.06), p, r, SPB)
for bar, name in enumerate(FORM):
    at = bar * 4; root, mid = CH[name]; mid = [m(x) for x in mid.split()]; low = m(root); low = low + 12 if low < 36 else low; lv = LEVEL[bar // 8]; fifth = low + 7 if low + 7 < 50 else low - 5
    for b, n, g in ((0, low, .62), (2, fifth, .48)) + (((3.5, fifth, .26),) if lv else ()): put('bass', at + b, pizz(n), g, -.05, .05)
    pat = ((0, 0), (.5, 1), (1, 2), (1.5, 1), (2, 0), (2.5, 2), (3, 1), (3.5, 2)) if lv else ((0, 0), (1, 1), (1.5, 2), (2.5, 1), (3, 2))
    for b, k in pat: put('marimba', at + b, marimba(mid[k] + (12 if (bar % 4 == 3 and b > 2) else 0)), .24 if b % 1 == 0 else .17, (-.35, -.05, .25)[k], .16)
    if lv:
        for b in (1, 3): [put('uke', at + b + i * .018, uke(n), .15, .32, .10) for i, n in enumerate(mid)]; put('perc', at + b, brush(bar * 2 + b), .10, .15, .08)
        put('perc', at, thump(0), .30, 0, .03); put('perc', at + 2.5, thump(0), .17, 0, .03)
    if lv == 2: [put('perc', at + b, brush(int(bar * 8 + b * 2)), .045, -.25, .08) for b in (.5, 1.5, 2.5, 3.5)]; put('pad', at, sum(strings(n, 3.7 * B) for n in mid) / 3, .13, 0, .30)
    if bar % 4 == 3: put('perc', at + 2, wood(0), .07, -.4, .2); put('perc', at + 2.5, wood(2), .06, -.4, .2); put('perc', at + 3, wood(1), .07, -.4, .2)
# 旋律只在一半的小節出現，句尾留空，讓撿東西的聲音有位置
P1 = {0: [(0, 'C5', .5), (.5, 'D5', .5), (1, 'F5', 1), (2.5, 'D5', .5), (3, 'C5', 1)], 2: [(0, 'D5', .5), (.5, 'F5', .5), (1, 'G5', 1), (2.5, 'E5', .5), (3, 'C5', 1)], 4: [(0, 'A4', .5), (.5, 'C5', .5), (1, 'F5', 1), (2, 'E5', .5), (2.5, 'D5', 1.5)], 6: [(0, 'D5', 1), (1, 'C5', .5), (1.5, 'Bb4', .5), (2, 'G4', 1)], 7: [(0, 'C5', 1.5)]}
P2 = {0: [(0, 'F5', 1.5), (1.5, 'D5', 1)], 1: [(0, 'E5', 1.5), (1.5, 'C5', 1)], 2: [(0, 'C5', .5), (.5, 'E5', .5), (1, 'A5', 2)], 3: [(1, 'F5', 1.5)], 4: [(0, 'G5', 1), (1, 'F5', .5), (1.5, 'D5', 1.5)], 6: [(0, 'C5', .5), (.5, 'D5', .5), (1, 'F5', 2.5)]}
P3 = {0: [(0, 'A4', 2)], 2: [(0, 'D5', 1), (1, 'F5', 2)], 4: [(0, 'D5', 1), (1, 'Bb4', 2)], 6: [(0, 'D5', 1), (1, 'C5', 2)]}
for part, tune in ((1, P1), (2, P2), (4, P3), (5, P1)):
    for bar, ns in tune.items():
        for b, n, d in ns: at = (part * 8 + bar) * 4 + b; put('lead', at, whistle(m(n), d * B * .92), .15 if part != 4 else .11, .10, .34); part in (2, 5) and put('vibes', at, filt(vibes(m(n), 1.2), 'low', 3400), .08, -.2, .35)
for bar in (0, 4, 24, 28): [put('vibes', bar * 4 + b, filt(vibes(m(n), 1.6), 'low', 3200), .10, .2, .4) for b, n in ((0, 'F5'), (1.5, 'C5'), (3, 'A4'))]
x = sum(mix.stem(k) for k in mix.stems); y = x[:, :LEN].copy(); y[:, :x.shape[1] - LEN] += x[:, LEN:]          # 尾音折回開頭
loop = lambda f, y: f(np.concatenate([y, y], 1))[:, LEN:]
y = loop(lambda v: squash(filt(filt(v, 'high', 40), 'low', 8500, 1) / np.abs(y).max() * .8, .42, 1.9), y)
OUT = ROOT + '/local_test/RollAudio'; os.makedirs(OUT, exist_ok=True)
def lufs(p): r = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-i', p, '-af', 'ebur128=peak=true', '-f', 'null', '-'], capture_output=True, text=True, encoding='utf8').stderr; g = lambda k: float(r.rsplit(k, 1)[1].split()[0]); return g('I:'), g('LRA:'), g('Peak:')
sf.write(OUT + '/Roll.wav', y.T, SR, 'PCM_24'); i, _, _ = lufs(OUT + '/Roll.wav'); y = loop(lambda v: limit(v * 10 ** ((-18 - i) / 20), .84), y); sf.write(OUT + '/Roll.wav', y.T, SR, 'PCM_24')
subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', OUT + '/Roll.wav', '-map_metadata', '-1', '-c:a', 'libvorbis', '-b:a', '176k', OUT + '/Roll.ogg'], check=True); i, r_, p = lufs(OUT + '/Roll.ogg')
seam = np.abs(np.diff(np.concatenate([y[0, -2000:], y[0, :2000]]))); body = np.percentile(np.abs(np.diff(y[0])), 99.9); F = np.abs(np.fft.rfft(y.mean(0))) ** 2; fr = np.fft.rfftfreq(y.shape[1], 1 / SR); b = lambda a, c: 10 * np.log10(F[(fr >= a) & (fr < c)].sum() / F.sum())
print(f'{y.shape[1] / SR:.1f} 秒，{i:.1f} LUFS，響度起伏 {r_:.1f} LU，真峰值 {p:.1f} dBTP；接縫最大跳動 {seam[1990:2010].max():.4f}（全曲 99.9% 是 {body:.4f}）；低 {b(40, 250):.1f}、中 {b(250, 2000):.1f}、2–5k {b(2000, 5000):.1f}、高 {b(5000, 20000):.1f} dB')
os.makedirs(ROOT + '/LocalMusic', exist_ok=True); shutil.copy(OUT + '/Roll.ogg', ROOT + '/LocalMusic/Roll.ogg')
