"""第 01 關《語法改寫室》的配樂：安靜的校稿時間。G 大調，84 拍，40 小節無縫循環。沿用 tools/stop_music/synth.py 的樂器與混音。
python tools/rewrite_music/compose.py      -> local_test/RewriteAudio/Rewrite.wav、LocalMusic/Rewrite.ogg（不進 Git），並印出量測"""
import os, sys, subprocess
import numpy as np, soundfile as sf
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../..'); sys.path.insert(0, ROOT + '/tools/stop_music')
from synth import *
SPB = int(round(SR * 60 / 84)); B = SPB / SR; BARS = 40; R = np.random.default_rng(1); LEN = BARS * 4 * SPB; TAIL = 4 * SR
N = {k: v for v, k in enumerate(('C', 'C#', 'D', 'D#', 'E', 'F', 'F#', 'G', 'G#', 'A', 'A#', 'B'))}
def m(s): return N[s[:-1]] + 12 * (int(s[-1]) + 1)
# 和弦：根音、左手低音、中音區排列。避開大跳，讓外聲部一格一格走
CH = dict(G=('G2', 'B3 D4 A4'), Em=('E2', 'B3 D4 G4'), Am=('A2', 'C4 E4 G4'), D=('D3', 'C4 E4 A4'), C=('C3', 'B3 E4 G4'), Bm=('B2', 'A3 D4 F#4'), GB=('B2', 'B3 D4 G4'), Dsus=('D2', 'A3 D4 G4'))
A1 = 'G Em Am D G Em C Dsus'.split(); A2 = 'G GB C D Em Bm C Dsus'.split(); B1 = 'C Bm Am D C Bm Em Dsus'.split(); C1 = 'Em C G D Em C Am Dsus'.split()
FORM = A1 + A2 + B1 + A2 + C1

@lru_cache(None)
def felt(n, d):
    """隔著毛氈的直立鋼琴：高次泛音很少、很快就暗下去，敲弦前有一點木頭聲。"""
    k = int((d + .9) * SR); t = np.arange(k) / SR; f = hz(n); y = np.zeros(k)
    for i, a in enumerate((1, .42, .17, .08, .035, .015), 1): y += a * np.sin(2 * np.pi * f * i * np.sqrt(1 + .00035 * i * i) * t + i * .7) * np.exp(-t * (1.15 + .55 * i) * (f / 260) ** .45)
    y += .22 * np.sin(2 * np.pi * f * 1.0016 * t) * np.exp(-t * 1.5); knock = filt(np.random.default_rng(n).normal(size=k), 'band', (180, 900)) * np.exp(-t * 90) * .05
    return fade((y + knock) * np.minimum(1, t / .004) * np.clip((d + .9 - t) / .9, 0, 1) ** 1.2 * .5, .02)
@lru_cache(None)
def upright(n, d):
    k = int((d + .12) * SR); t = np.arange(k) / SR; f = hz(n) * (1 + .006 * np.exp(-t * 30)); y = rich(f, k, [1, .5, .22, .10, .05], 2.6); return fade((y * np.exp(-t * 1.5) + .06 * filt(np.random.default_rng(n + 9).normal(size=k), 'band', (300, 1400)) * np.exp(-t * 70)) * np.minimum(1, t / .006) * np.clip((d + .12 - t) / .12, 0, 1) * .7, .01)
@lru_cache(None)
def brush(k): t = T(.16); return fade(filt(np.random.default_rng(k).normal(size=len(t)), 'band', (2200, 7000)) * np.sin(np.pi * np.clip(t / .16, 0, 1)) ** 2 * .5)
@lru_cache(None)
def block(k): t = T(.12); f = (820, 640)[k]; return fade((np.sin(2 * np.pi * f * t) + .3 * np.sin(2 * np.pi * f * 2.7 * t)) * np.exp(-t * 60) * .5)

mix = Mix(LEN / SR + TAIL / SR); put = lambda s, b, y, g=1., p=0., r=.16: mix.put(s, max(0, b + R.normal(0, .007)), y, g * R.uniform(.90, 1.06), p, r, SPB)
for bar, name in enumerate(FORM):
    at = bar * 4; root, mid = CH[name]; mid = [m(x) for x in mid.split()]; part = bar // 8; low = m(root)
    # 低音：第一拍與第三拍後半，留很多空
    put('bass', at, upright(low, 1.9 * B), .50, -.04, .04)
    if part in (1, 2, 3): put('bass', at + 2.5, upright(low + (7 if bar % 2 else 12), 1.1 * B), .32, -.04, .04)
    # 左右手分解和弦，每兩小節換一個走法
    pat = ((0, .75, 1.5, 2.5, 3.25), (0, 1, 1.75, 2.5, 3.5))[bar % 2]; order = ((0, 1, 2, 1, 2), (0, 2, 1, 2, 1))[(bar // 2) % 2]
    for i, (b, k) in enumerate(zip(pat, order)):
        if part == 4 and i in (1, 3): continue
        put('felt', at + b + (.06 if b % 1 else 0), felt(mid[k], 1.6 * B), (.34, .22, .25, .20, .21)[i], (-.22, .02, .20)[k], .26)
    if part in (1, 2, 3):
        for b in (1, 3): put('perc', at + b, brush(bar * 2 + b), .055, .18, .10)
    if part in (1, 3) and bar % 2 == 0: put('perc', at + 3.5, block(0), .045, -.30, .25); put('perc', at + 3.75 + .04, block(1), .032, -.30, .25)      # 時鐘與打字機
    if part == 2: [put('pad', at, strings(n, 3.8 * B), .16, p, .35) for n, p in zip(mid, (-.4, 0, .4))]
# 旋律：鐵琴，像邊想邊哼，每句後面都留兩拍以上的空白
TUNE = {8: [(0, 'D5', 1.5), (1.5, 'E5', .5), (2, 'B4', 2)], 10: [(.5, 'G4', 1), (1.5, 'A4', .5), (2, 'E5', 2)], 12: [(0, 'B4', 1), (1, 'D5', 1), (2, 'G5', 2)], 14: [(1, 'E5', 1), (2, 'D5', .5), (2.5, 'A4', 2)],
        16: [(0, 'E5', 1.5), (1.5, 'G5', 2)], 17: [(1, 'F#5', 1), (2, 'D5', 2)], 19: [(.5, 'A4', .5), (1, 'C5', 1), (2, 'E5', 2)], 20: [(0, 'E5', 1.5), (1.5, 'D5', 2)], 22: [(0, 'B4', 1), (1, 'G4', 2.5)],
        24: [(0, 'D5', 1.5), (1.5, 'E5', .5), (2, 'G5', 2)], 26: [(.5, 'E5', 1), (1.5, 'D5', .5), (2, 'B4', 2)], 28: [(0, 'G4', 1), (1, 'B4', 1), (2, 'D5', 2)], 30: [(0, 'E5', 1), (1, 'D5', 3)],
        33: [(0, 'E5', 2), (2, 'G4', 2)], 35: [(1, 'A4', 2.5)], 37: [(0, 'G4', 1), (1, 'B4', 2.5)]}
for bar, ns in TUNE.items():
    for b, n, d in ns: put('vibes', bar * 4 + b, filt(vibes(m(n), 1.9), 'low', 3600), .165, .14, .42); bar < 32 and bar % 8 == 4 and put('felt', bar * 4 + b, felt(m(n) - 12, d * B), .12, -.1, .3)
x = sum(mix.stem(k) for k in mix.stems); y = x[:, :LEN].copy(); y[:, :x.shape[1] - LEN] += x[:, LEN:]          # 尾音折回開頭，循環點聽不到接縫
loop = lambda f, y: f(np.concatenate([y, y], 1))[:, LEN:]      # 處理也要繞一圈，開頭才不會有濾波器剛啟動的跳動
y = loop(lambda v: squash(filt(filt(v, 'high', 38), 'low', 9000, 1) / np.abs(y).max() * .8, .42, 1.8), y)
OUT = ROOT + '/local_test/RewriteAudio'; os.makedirs(OUT, exist_ok=True)
def lufs(p): r = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-i', p, '-af', 'ebur128=peak=true', '-f', 'null', '-'], capture_output=True, text=True, encoding='utf8').stderr; g = lambda k: float(r.rsplit(k, 1)[1].split()[0]); return g('I:'), g('LRA:'), g('Peak:')
sf.write(OUT + '/Rewrite.wav', y.T, SR, 'PCM_24'); i, _, _ = lufs(OUT + '/Rewrite.wav'); y = loop(lambda v: limit(v * 10 ** ((-18 - i) / 20), .84), y); sf.write(OUT + '/Rewrite.wav', y.T, SR, 'PCM_24')
subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', OUT + '/Rewrite.wav', '-map_metadata', '-1', '-c:a', 'libvorbis', '-b:a', '176k', OUT + '/Rewrite.ogg'], check=True); i, r_, p = lufs(OUT + '/Rewrite.ogg')
seam = np.abs(np.diff(np.concatenate([y[0, -2000:], y[0, :2000]]))); body = np.percentile(np.abs(np.diff(y[0])), 99.9)
F = np.abs(np.fft.rfft(y.mean(0))) ** 2; fr = np.fft.rfftfreq(y.shape[1], 1 / SR); b = lambda a, c: 10 * np.log10(F[(fr >= a) & (fr < c)].sum() / F.sum())
print(f'{y.shape[1] / SR:.1f} 秒，{i:.1f} LUFS，響度起伏 {r_:.1f} LU，真峰值 {p:.1f} dBTP；接縫最大跳動 {seam[1990:2010].max():.4f}（全曲 99.9% 是 {body:.4f}）；低 {b(40, 250):.1f}、中 {b(250, 2000):.1f}、2–5k {b(2000, 5000):.1f}、高 {b(5000, 20000):.1f} dB')
os.makedirs(ROOT + '/LocalMusic', exist_ok=True); import shutil; shutil.copy(OUT + '/Rewrite.ogg', ROOT + '/LocalMusic/Rewrite.ogg')
