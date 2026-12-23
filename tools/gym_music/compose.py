"""第 05 關《地板是紫霧》的備用配樂：校園運動會的鼓號樂隊在跑大隊接力。C 大調，138 拍，48 小節無縫循環。沿用 tools/stop_music/synth.py 的樂器與混音。
正式的曲子是隨遊戲附的 GymRelay.ogg 與 GymRelayRush.ogg（tools/campus_music），這一首已經沒有用到，留作備份。分成兩個等長的檔案：GymTune 是平常聽到的，GymTuneRush 是大逃跑時疊上去的一層。
python tools/gym_music/compose.py      -> local_test/GymAudio/*.wav、LocalMusic/GymTune.ogg、LocalMusic/GymTuneRush.ogg（不進 Git），並印出量測"""
import os, sys, subprocess, shutil
import numpy as np, soundfile as sf
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../..'); sys.path.insert(0, ROOT + '/tools/stop_music')
from synth import *
SPB = int(round(SR * 60 / 138)); B = SPB / SR; BARS = 48; R = np.random.default_rng(5); LEN = BARS * 4 * SPB; TAIL = 3 * SR
N = {k: v for v, k in enumerate(('C', 'C#', 'D', 'Eb', 'E', 'F', 'F#', 'G', 'G#', 'A', 'Bb', 'B'))}
def m(s): return N[s[:-1]] + 12 * (int(s[-1]) + 1)
CH = dict(C=('C2', 'G3 C4 E4'), F=('F2', 'A3 C4 F4'), G=('G2', 'G3 B3 D4'), Am=('A1', 'A3 C4 E4'), Dm=('D2', 'A3 D4 F4'), Em=('E2', 'G3 B3 E4'), Bb=('Bb1', 'F3 Bb3 D4'), G7=('G2', 'G3 B3 F4'), C7=('C2', 'G3 Bb3 E4'))
A = 'C C F C C Am Dm G7'.split(); A2 = 'C C7 F F C G C G7'.split(); Bp = 'Am Em F C Dm Am Bb G7'.split(); D_ = 'C C Bb Bb F F G7 G7'.split()
FORM = A + A2 + Bp + A + D_ + A2; LEVEL = (0, 1, 1, 2, 0, 2)          # 進場、起跑、過彎、交棒、換氣、最後直線
@lru_cache(None)
def horn(n, d, bright=2100):
    """圓圓的銅管：起頭亮一下，之後悶下來"""
    k = int((d + .06) * SR); t = np.arange(k) / SR; f = hz(n) * (1 - .02 * np.exp(-t * 50)); p = 2 * np.pi * np.cumsum(f) / SR; y = sum(np.sin(h * p) / h ** (1.0 + .5 * np.minimum(1, t * 9)) for h in range(1, 10)); return fade(filt(y, 'low', bright) * np.minimum(1, t / .014) * (.72 + .28 * np.exp(-t * 9)) * np.clip((d + .05 - t) / .05, 0, 1) * .30, .012)
@lru_cache(None)
def pizz(n, d=.30): t = T(d); f = hz(n) * (1 + .010 * np.exp(-t * 40)); return fade(rich(f, len(t), [1, .6, .3, .12], 5.0) * np.exp(-t * 7.5) * np.minimum(1, t / .003) * .8, .01)
@lru_cache(None)
def bars(n, d=.30): t = T(d); f = hz(n); return fade((np.sin(2 * np.pi * f * t) * np.exp(-t * 10) + .2 * np.sin(2 * np.pi * f * 3.94 * t) * np.exp(-t * 34)) * np.minimum(1, t / .002) * .6)
@lru_cache(None)
def snare(k, long=False): t = T(.24 if long else .13); g = np.random.default_rng(k % 48); return fade((filt(g.normal(size=len(t)), 'band', (1100, 5600)) * np.exp(-t * (15 if long else 34)) * .42 + .5 * np.sin(2 * np.pi * 196 * t) * np.exp(-t * 34)) * np.minimum(1, t / .0015), .01)
@lru_cache(None)
def boom(k): t = T(.30); return fade(np.sin(2 * np.pi * np.cumsum(58 + 62 * np.exp(-t * 38)) / SR) * np.exp(-t * 12) * .9, .01)
@lru_cache(None)
def tom(k): t = T(.26); return fade(np.sin(2 * np.pi * np.cumsum((104, 132, 165)[k] * (1 + .35 * np.exp(-t * 30))) / SR) * np.exp(-t * 14) * .7, .01)
@lru_cache(None)
def clap(k):
    t = T(.16); g = np.random.default_rng(k % 32); y = filt(g.normal(size=len(t)), 'band', (900, 3400)); e = sum(np.where(t >= o, np.exp(-(t - o) * 110), 0) for o in (0, .009, .019)) + .5 * np.exp(-t * 26); return fade(y * e * .26, .01)
main = Mix(LEN / SR + TAIL / SR); rush = Mix(LEN / SR + TAIL / SR)
KEEP = dict(bass=.42, drum=.34)          # 筆電喇叭上低音會糊，鼓和低音留在底下
def put(mix, s, b, y, g=1., p=0., r=.10): mix.put(s, max(0, b + R.normal(0, .0035)), y, g * KEEP.get(s, 1) * R.uniform(.90, 1.06), p, r, SPB)
for bar, name in enumerate(FORM):
    at = bar * 4; root, mid = CH[name]; mid = [m(x) for x in mid.split()]; low = m(root); low = low + 12 if low < 34 else low; lv = LEVEL[bar // 8]; nx = m(CH[FORM[(bar + 1) % BARS]][0]); nx = nx + 12 if nx < 34 else nx
    for b, n, g in ((0, low, .62), (.5, low + 12, .30), (1, low + 7, .40), (1.5, low + 12, .28), (2, low, .54), (2.5, low + 12, .30), (3, low + 7, .40), (3.5, nx + (2 if nx < low else -1), .34)): put(main, 'bass', at + b, pizz(n), g, -.04, .04)
    for b in ((0, 1.5, 3) if bar % 2 == 0 else (0, 1.5, 2.5, 3.5)): [put(main, 'horns', at + b, horn(n, .16 if b else .28), .17 if lv else .13, .30, .12) for n in mid]
    put(main, 'drum', at, boom(0), .46, 0, .03); put(main, 'drum', at + 2, boom(0), .40, 0, .03); lv and put(main, 'drum', at + 2.5, boom(0), .24, 0, .03)
    for i in range(16): put(main, 'snare', at + i * .25, snare(bar * 16 + i, i in (4, 12)), {4: .34, 12: .36, 6: .10, 7: .13, 14: .12, 15: .16, 10: .09}.get(i, .045 if lv else .0), -.12, .08)
    if bar % 8 == 7: [put(main, 'snare', at + 3 + i / 6, snare(bar + i), .12 + .03 * i, -.1, .10) for i in range(6)]; [put(main, 'drum', at + 2 + i * .5, tom(2 - i % 3), .24, .2 * (i - 1), .08) for i in range(3)]
    for b, k in (((0, 0), (.5, 1), (1, 2), (1.5, 1), (2.5, 2), (3, 1)) if bar % 2 == 0 else ((.5, 2), (1, 1), (2, 0), (2.5, 1), (3.5, 2))): put(main, 'bars', at + b, bars(mid[k] + 24), .11, (-.4, -.1, .25)[k], .16)
    # ---- 大逃跑的一層：小鼓滾十六分、拍手、上面八度的木琴、低音加倍
    for i in range(16): put(rush, 'snare', at + i * .25, snare(bar * 16 + i + 7), (.22, .10, .15, .10)[i % 4], .22 * (-1) ** i, .06); put(rush, 'bars', at + i * .25, bars(mid[(0, 1, 2, 1, 2, 1, 0, 2)[i % 8]] + (36 if i % 4 == 0 else 24)), .11 if i % 2 == 0 else .07, .35 * (-1) ** (i // 2), .12)
    for b in (1, 3): put(rush, 'clap', at + b, clap(bar * 2 + b), .46, -.1, .12)
    for b in (.5, 1.5, 2.5, 3.5): put(rush, 'drum', at + b, tom(int(b) % 3), .20, .15, .05)
    for b in (0, .75, 1.5, 2.25, 3): [put(rush, 'horns', at + b, horn(n + 12, .10, 2600), .075, -.32, .12) for n in mid[1:]]
P1 = {0: [(0, 'C5', .5), (.5, 'E5', .5), (1, 'G5', 1), (2, 'E5', .5), (2.5, 'G5', 1)], 1: [(0, 'A5', .5), (.5, 'G5', .5), (1, 'E5', 1)], 2: [(0, 'F5', .5), (.5, 'A5', .5), (1, 'C6', 1), (2, 'A5', .5), (2.5, 'F5', 1)], 3: [(0, 'G5', 1), (1, 'E5', 1)], 4: [(0, 'C5', .5), (.5, 'E5', .5), (1, 'G5', 1), (2, 'E5', .5), (2.5, 'C5', 1)], 5: [(0, 'A4', .5), (.5, 'C5', .5), (1, 'E5', 1.5)], 6: [(0, 'D5', .5), (.5, 'E5', .5), (1, 'F5', .5), (1.5, 'A5', 1)], 7: [(0, 'G5', 1.5)]}
P2 = {0: [(0, 'G5', .5), (.5, 'G5', .5), (1, 'E5', .5), (1.5, 'C5', 1.5)], 1: [(0, 'Bb5', .5), (.5, 'G5', .5), (1, 'E5', 1)], 2: [(0, 'A5', 1), (1, 'F5', .5), (1.5, 'C5', 1.5)], 4: [(0, 'E5', .5), (.5, 'G5', .5), (1, 'C6', 1.5)], 5: [(0, 'B5', .5), (.5, 'A5', .5), (1, 'G5', 1)], 6: [(0, 'C6', 2)]}
P3 = {0: [(0, 'E5', 1.5), (1.5, 'C5', 1)], 1: [(0, 'B4', .5), (.5, 'D5', .5), (1, 'G5', 1)], 2: [(0, 'A5', 1.5), (1.5, 'F5', 1)], 3: [(0, 'E5', 1.5)], 4: [(0, 'D5', .5), (.5, 'F5', .5), (1, 'A5', 1)], 5: [(0, 'C5', .5), (.5, 'E5', .5), (1, 'A5', 1)], 6: [(0, 'D5', .5), (.5, 'F5', .5), (1, 'Bb5', 1.5)], 7: [(0, 'B5', .5), (.5, 'A5', .5), (1, 'G5', 1)]}
for part, tune, g in ((1, P2, .17), (2, P3, .15), (3, P1, .17), (5, P2, .17)):
    for bar, ns in tune.items():
        for b, n, d in ns: at = (part * 8 + bar) * 4 + b; put(main, 'lead', at, horn(m(n), d * B * .86, 3000), g, .06, .22); part in (3, 5) and put(main, 'lead', at, horn(m(n) - 12, d * B * .86, 1600), g * .55, -.2, .18)
OUT = ROOT + '/local_test/GymAudio'; os.makedirs(OUT, exist_ok=True)
def wrap(mix): x = sum(mix.stem(k) for k in mix.stems); y = x[:, :LEN].copy(); y[:, :x.shape[1] - LEN] += x[:, LEN:]; return y          # 尾音折回開頭
loop = lambda f, y: f(np.concatenate([y, y], 1))[:, LEN:]
def lufs(p): r = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-i', p, '-af', 'ebur128=peak=true', '-f', 'null', '-'], capture_output=True, text=True, encoding='utf8').stderr; g = lambda k: float(r.rsplit(k, 1)[1].split()[0]); return g('I:'), g('LRA:'), g('Peak:')
def master(y, name, goal):
    y = loop(lambda v: squash(filt(filt(v, 'high', 40), 'low', 9000, 1) / np.abs(y).max() * .8, .42, 1.9), y); sf.write(f'{OUT}/{name}.wav', y.T, SR, 'PCM_24'); i, _, _ = lufs(f'{OUT}/{name}.wav'); y = loop(lambda v: limit(v * 10 ** ((goal - i) / 20), .80), y); sf.write(f'{OUT}/{name}.wav', y.T, SR, 'PCM_24')
    subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', f'{OUT}/{name}.wav', '-map_metadata', '-1', '-c:a', 'libvorbis', '-b:a', '176k', f'{OUT}/{name}.ogg'], check=True); i, r_, p = lufs(f'{OUT}/{name}.ogg'); seam = np.abs(np.diff(np.concatenate([y[0, -2000:], y[0, :2000]]))); body = np.quantile(np.abs(np.diff(y[0])), .999); shutil.copy(f'{OUT}/{name}.ogg', ROOT + '/LocalMusic/')
    f = np.abs(np.fft.rfft(y.mean(0))) ** 2; q = np.fft.rfftfreq(y.shape[1], 1 / SR); b = lambda a, c: 10 * np.log10(f[(q >= a) & (q < c)].sum() / f.sum()); print(f'{name}: {y.shape[1] / SR:.2f} 秒，{i:.1f} LUFS，響度起伏 {r_:.1f} LU，真峰值 {p:.1f} dBTP；接縫最大跳動 {seam[1990:2010].max():.4f}（全曲 99.9% 是 {body:.4f}）；低 {b(40, 250):.1f}、中 {b(250, 2000):.1f}、2–5k {b(2000, 5000):.1f} dB'); return y
a = master(wrap(main), 'GymTune', -18); c = master(wrap(rush), 'GymTuneRush', -21); s = a + c; sf.write(OUT + '/both.wav', s.T, SR, 'PCM_24'); print('兩層一起', lufs(OUT + '/both.wav'))
