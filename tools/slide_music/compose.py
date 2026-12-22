"""第 03 關《滑盤特快車》的配樂：學校餐廳中午的忙。C 大調，126 拍，48 小節無縫循環。沿用 tools/stop_music/synth.py 的樂器與混音。
分成兩個等長的檔案：Slide 是平常聽到的，SlideRush 是尖峰時疊上去的一層（拍手、刷子、十六分的木琴、短促的手風琴）。
python tools/slide_music/compose.py      -> local_test/SlideAudio/*.wav、LocalMusic/Slide.ogg、LocalMusic/SlideRush.ogg（不進 Git），並印出量測"""
import os, sys, subprocess, shutil
import numpy as np, soundfile as sf
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../..'); sys.path.insert(0, ROOT + '/tools/stop_music')
from synth import *
SPB = int(round(SR * 60 / 126)); B = SPB / SR; BARS = 48; R = np.random.default_rng(3); LEN = BARS * 4 * SPB; TAIL = 3 * SR
N = {k: v for v, k in enumerate(('C', 'C#', 'D', 'Eb', 'E', 'F', 'F#', 'G', 'G#', 'A', 'Bb', 'B'))}
def m(s): return N[s[:-1]] + 12 * (int(s[-1]) + 1)
CH = dict(C=('C2', 'G3 C4 E4'), Am=('A1', 'A3 C4 E4'), F=('F2', 'A3 C4 F4'), G=('G2', 'G3 B3 D4'), Dm=('D2', 'A3 D4 F4'), Em=('E2', 'G3 B3 E4'), G7=('G2', 'B3 D4 F4'), D7=('D2', 'A3 C4 F#4'), CE=('E2', 'G3 C4 E4'), Fm=('F2', 'G#3 C4 F4'))
A = 'C C F G C Am Dm G7'.split(); A2 = 'C CE F D7 C Am G7 C'.split(); Bp = 'F G Em Am Dm G7 C C'.split(); Cp = 'Am Em F C Dm Am D7 G7'.split(); E_ = 'F Fm C Am Dm G7 C G7'.split()
FORM = A + A2 + Bp + A + Cp + E_; LEVEL = (0, 1, 2, 1, 0, 2)                    # 擺盤、進人、熱鬧、再來一輪、喘口氣、收攤前

@lru_cache(None)
def marimba(n, d=.42):
    """玫瑰木琴：基音加四倍音，很快就乾"""
    t = T(d); f = hz(n); y = np.sin(2 * np.pi * f * t) * np.exp(-t * 9 * (f / 300) ** .35) + .22 * np.sin(2 * np.pi * f * 3.94 * t) * np.exp(-t * 28); knock = filt(np.random.default_rng(n).normal(size=len(t)), 'band', (300, 1500)) * np.exp(-t * 140) * .10; return fade((y + knock) * np.minimum(1, t / .0025) * .6, .01)
@lru_cache(None)
def pizz(n, d=.36): t = T(d); f = hz(n) * (1 + .008 * np.exp(-t * 40)); return fade(rich(f, len(t), [1, .55, .28, .12, .05], 5.0) * np.exp(-t * 7.0) * np.minimum(1, t / .004) * .8, .01)
@lru_cache(None)
def reed(n, d):
    """小手風琴：兩片差一點點的簧片，悶一些"""
    k = int((d + .05) * SR); t = np.arange(k) / SR; y = sum(np.sin(2 * np.pi * hz(n) * c * h * t + h) / h ** 1.25 for c in (.9985, 1.0018) for h in range(1, 9)); return fade(filt(y, 'low', 2300) * np.minimum(1, t / .02) * np.clip((d + .05 - t) / .05, 0, 1) * (1 + .05 * np.sin(2 * np.pi * 5.6 * t)) * .22, .01)
@lru_cache(None)
def clar(n, d):
    """單簧管味道的主旋律：只有奇數泛音"""
    k = int((d + .06) * SR); t = np.arange(k) / SR; f = hz(n) * (1 - .012 * np.exp(-t * 45) + .004 * np.sin(2 * np.pi * 5.0 * t) * np.clip((t - .15) * 5, 0, 1)); p = 2 * np.pi * np.cumsum(f) / SR; y = np.sin(p) + .34 * np.sin(3 * p) + .13 * np.sin(5 * p) + .05 * np.sin(7 * p); return fade(filt(y, 'low', 2600) * np.minimum(1, t / .022) * np.clip((d + .06 - t) / .06, 0, 1) * .42, .01)
@lru_cache(None)
def wood(k): t = T(.09); f = (900, 680, 1180, 1420)[k]; return fade((np.sin(2 * np.pi * f * t) + .3 * np.sin(2 * np.pi * f * 2.7 * t)) * np.exp(-t * 75) * .5)
@lru_cache(None)
def brush(k): t = T(.10); return fade(filt(np.random.default_rng(k % 64).normal(size=len(t)), 'band', (2400, 6800)) * np.exp(-t * 40) * np.minimum(1, t / .005) * .5)
@lru_cache(None)
def clap(k):
    t = T(.16); g = np.random.default_rng(k % 32); y = filt(g.normal(size=len(t)), 'band', (900, 3400)); e = sum(np.where(t >= o, np.exp(-(t - o) * 110), 0) for o in (0, .009, .019)) + .5 * np.exp(-t * 26); return fade(y * e * .26, .01)
@lru_cache(None)
def thump(k): t = T(.20); return fade(np.sin(2 * np.pi * np.cumsum(72 + 55 * np.exp(-t * 45)) / SR) * np.exp(-t * 18) * .8)

main = Mix(LEN / SR + TAIL / SR); rush = Mix(LEN / SR + TAIL / SR)
def put(mix, s, b, y, g=1., p=0., r=.10): mix.put(s, max(0, b + (.022 if (b * 2) % 2 == 1 else 0) + R.normal(0, .004)), y, g * R.uniform(.90, 1.06), p, r, SPB)
for bar, name in enumerate(FORM):
    at = bar * 4; root, mid = CH[name]; mid = [m(x) for x in mid.split()]; low = m(root); low = low + 12 if low < 36 else low; lv = LEVEL[bar // 8]; fifth = low + 7 if low + 7 < 50 else low - 5; nx = m(CH[FORM[(bar + 1) % BARS]][0]); nx = nx + 12 if nx < 36 else nx
    for b, n, g in ((0, low, .60), (1, fifth, .38), (2, low, .52), (3, fifth if bar % 2 == 0 else nx + (1 if nx < low else -1), .40)): put(main, 'bass', at + b, pizz(n), g, -.05, .04)       # 走路低音
    for b in ((.5, 1.5, 2.5, 3.5) if lv else (1.5, 3.5)): [put(main, 'reed', at + b, reed(n, .13), .15 if lv else .12, .28, .10) for n in mid]                                                     # 反拍的手風琴
    for b, k in (((0, 0), (.75, 1), (1.5, 2), (2, 1), (2.75, 0), (3.5, 2)) if bar % 2 == 0 else ((0, 2), (.75, 1), (1.5, 0), (2.5, 1), (3, 2))): put(main, 'marimba', at + b, marimba(mid[k] + 12), .19, (-.35, -.1, .15)[k], .14)
    if lv: put(main, 'perc', at, thump(0), .30, 0, .03); put(main, 'perc', at + 2, thump(0), .24, 0, .03); [put(main, 'perc', at + b, brush(bar * 2 + b), .10, .15, .07) for b in (1, 3)]
    if bar % 4 == 3: [put(main, 'perc', at + b, wood(k), .08, -.4, .18) for b, k in ((2, 0), (2.5, 2), (2.75, 2), (3, 1))]                                                                          # 鍋鏟敲兩下
    # ---- 尖峰的一層
    for i in range(16): put(rush, 'perc', at + i * .25, brush(bar * 16 + i), (.13, .05, .08, .05)[i % 4], .28 * (-1) ** i, .05)
    for b in (1, 3): put(rush, 'clap', at + b, clap(bar * 2 + b), .42, -.12, .12)
    for i in range(16): k = (0, 1, 2, 1, 2, 1, 0, 1)[i % 8]; put(rush, 'marimba', at + i * .25, marimba(mid[k] + 12 + (12 if i % 8 == 4 else 0)), .15 if i % 4 == 0 else .10, (.38, .1, -.25)[k], .12)
    for b in (0, 1.5, 3) if bar % 2 == 0 else (0, 2, 2.75): [put(rush, 'reed', at + b, reed(n + 12, .11), .10, -.30, .12) for n in mid]
    for b in (.5, 2.5): put(rush, 'bass', at + b, pizz(low + 12), .20, .05, .04)
    if bar % 8 == 7: [put(rush, 'perc', at + 2 + i * .25, wood((1, 0, 2, 0, 2, 3, 2, 3)[i]), .07 + .006 * i, .35, .15) for i in range(8)]
# 旋律只在一半的小節出現，句尾留空，讓盤子和碗的聲音有位置
P1 = {0: [(0, 'G4', .5), (.5, 'A4', .5), (1, 'C5', .5), (1.5, 'E5', .5), (2, 'D5', .5), (2.5, 'C5', 1)], 2: [(0, 'A4', .5), (.5, 'C5', .5), (1, 'F5', 1), (2, 'E5', .5), (2.5, 'D5', 1)], 4: [(0, 'E5', .5), (.5, 'E5', .5), (1, 'D5', .5), (1.5, 'C5', .5), (2, 'A4', 1)], 6: [(0, 'D5', .5), (.5, 'F5', .5), (1, 'E5', .5), (1.5, 'D5', .5)], 7: [(0, 'B4', .5), (.5, 'D5', .5), (1, 'G4', 1)]}
P2 = {0: [(0, 'A4', 1), (1, 'C5', .5), (1.5, 'F5', 1.5)], 1: [(0, 'D5', 1), (1, 'B4', .5), (1.5, 'G4', 1)], 2: [(0, 'B4', .5), (.5, 'E5', 1), (1.5, 'D5', .5), (2, 'B4', 1)], 3: [(0, 'C5', 1.5)], 4: [(0, 'F5', .5), (.5, 'E5', .5), (1, 'D5', .5), (1.5, 'A4', 1)], 5: [(1, 'B4', .5), (1.5, 'D5', .5), (2, 'F5', 1)], 6: [(0, 'E5', 2)]}
P3 = {0: [(0, 'A4', 1.5), (1.5, 'C5', 1)], 2: [(0, 'C5', 1), (1, 'A4', 1.5)], 4: [(0, 'D5', 1), (1, 'F5', 1.5)], 6: [(0, 'F#5', 1), (1, 'D5', 1)], 7: [(0, 'D5', .5), (.5, 'B4', 1)]}
P4 = {0: [(0, 'C5', .5), (.5, 'F5', .5), (1, 'A5', 1)], 1: [(0, 'G#5', 1), (1, 'F5', 1)], 2: [(0, 'E5', .5), (.5, 'G5', 1.5)], 4: [(0, 'D5', .5), (.5, 'E5', .5), (1, 'F5', .5), (1.5, 'A4', 1)], 5: [(0, 'B4', .5), (.5, 'D5', .5), (1, 'G5', 1)], 6: [(0, 'E5', .5), (.5, 'C5', 1.5)]}
for part, tune in ((1, P1), (2, P2), (3, P1), (4, P3), (5, P4)):
    for bar, ns in tune.items():
        for b, n, d in ns: at = (part * 8 + bar) * 4 + b; put(main, 'lead', at, clar(m(n), d * B * .88), .15 if part != 4 else .12, .08, .26)
for bar in (0, 4, 32, 36): [put(main, 'vibes', bar * 4 + b, filt(vibes(m(n), 1.4), 'low', 3200), .09, .2, .35) for b, n in ((0, 'E5'), (1.5, 'C5'), (3, 'G4'))]

OUT = ROOT + '/local_test/SlideAudio'; os.makedirs(OUT, exist_ok=True)
def wrap(mix): x = sum(mix.stem(k) for k in mix.stems); y = x[:, :LEN].copy(); y[:, :x.shape[1] - LEN] += x[:, LEN:]; return y          # 尾音折回開頭
loop = lambda f, y: f(np.concatenate([y, y], 1))[:, LEN:]
def lufs(p): r = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-i', p, '-af', 'ebur128=peak=true', '-f', 'null', '-'], capture_output=True, text=True, encoding='utf8').stderr; g = lambda k: float(r.rsplit(k, 1)[1].split()[0]); return g('I:'), g('LRA:'), g('Peak:')
def master(y, name, goal):
    y = loop(lambda v: squash(filt(filt(v, 'high', 40), 'low', 8500, 1) / np.abs(y).max() * .8, .42, 1.9), y); sf.write(f'{OUT}/{name}.wav', y.T, SR, 'PCM_24'); i, _, _ = lufs(f'{OUT}/{name}.wav'); y = loop(lambda v: limit(v * 10 ** ((goal - i) / 20), .80), y); sf.write(f'{OUT}/{name}.wav', y.T, SR, 'PCM_24')
    subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', f'{OUT}/{name}.wav', '-map_metadata', '-1', '-c:a', 'libvorbis', '-b:a', '176k', f'{OUT}/{name}.ogg'], check=True); i, r_, p = lufs(f'{OUT}/{name}.ogg'); seam = np.abs(np.diff(np.concatenate([y[0, -2000:], y[0, :2000]]))); body = np.percentile(np.abs(np.diff(y[0])), 99.9); F = np.abs(np.fft.rfft(y.mean(0))) ** 2; fr = np.fft.rfftfreq(y.shape[1], 1 / SR); b = lambda a, c: 10 * np.log10(F[(fr >= a) & (fr < c)].sum() / F.sum())
    print(f'{name}: {y.shape[1] / SR:.2f} 秒，{i:.1f} LUFS，響度起伏 {r_:.1f} LU，真峰值 {p:.1f} dBTP；接縫最大跳動 {seam[1990:2010].max():.4f}（全曲 99.9% 是 {body:.4f}）；低 {b(40, 250):.1f}、中 {b(250, 2000):.1f}、2–5k {b(2000, 5000):.1f}、高 {b(5000, 20000):.1f} dB'); os.makedirs(ROOT + '/LocalMusic', exist_ok=True); shutil.copy(f'{OUT}/{name}.ogg', f'{ROOT}/LocalMusic/{name}.ogg'); return y
a = master(wrap(main), 'Slide', -18); c = master(wrap(rush), 'SlideRush', -21); s = a + c; sf.write(OUT + '/both.wav', s.T, SR, 'PCM_24'); print('兩層一起', lufs(OUT + '/both.wav'))
