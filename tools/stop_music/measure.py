"""量測成品：拍點誤差、破音、提示音有沒有被伴奏蓋住、頻段與段落響度。
python measure.py <合成輸出資料夾> <Stop.ogg> [其他要比頻段的曲子…]"""
import sys, subprocess
import numpy as np, soundfile as sf
import chart as C
from scipy.signal import stft
from compose import LEVEL, BASE, MUSIC, bend, loud
SR = 48000; B = C.SPB; D = sys.argv[1]; F = sys.argv[2]


def read(p):
    r = subprocess.run(['ffmpeg', '-v', 'error', '-i', p, '-f', 'f32le', '-ar', str(SR), '-ac', '2', '-'], capture_output=True, check=True).stdout; return np.frombuffer(r, 'f4').reshape(-1, 2).T.astype(float)


def onsets(x, hop=48, win=512):
    """1 毫秒一格的高頻能量上升量。回傳起音的取樣點。"""
    m = x.mean(0) if x.ndim > 1 else x; f, t, Z = stft(m, SR, nperseg=win, noverlap=win - hop, boundary='zeros'); a = np.log1p(200 * np.abs(Z[f > 1500])); fl = np.maximum(0, a[:, 4:] - a[:, :-4]).mean(0); fl = np.pad(fl, (4, 0))
    k = 40; med = np.array([np.median(fl[max(0, i - 150):i + 150]) for i in range(0, len(fl), k)]); th = np.interp(np.arange(len(fl)), np.arange(len(med)) * k, med) * 2 + .02
    out = [i for i in range(25, len(fl) - 25) if fl[i] > th[i] and fl[i] == fl[i - 25:i + 26].max()]; return np.array(out) * hop, fl


def beat_error(x, name):
    """每一拍附近 60 毫秒內最強的那個起音，離譜面拍點多遠。刮葫蘆與拍手內部的碎顆粒本來就不在格線上，所以不拿全部起音來算。"""
    e = np.zeros(SR); e[SR // 2:SR // 2 + 200] = np.random.default_rng(1).normal(size=200) * np.exp(-np.arange(200) / 60); bias = int(np.argmax(onsets(e)[1])) - 500   # 偵測器自己的偏移（毫秒）
    _, fl = onsets(x); err = []; at = []; ref = np.median(fl[fl > 0]) * 4
    for k in range(int(x.shape[1] / B)):
        c = k * B // 48 + bias; seg = fl[max(0, c - 60):c + 61]
        if len(seg) == 121 and seg.max() > ref: err.append(int(np.argmax(seg)) - 60); at.append(k)
    q = np.array(err, float); at = np.array(at); h = len(q) // 2; s = np.polyfit(at, q, 1)
    print(f'[{name}] 有明顯起音的拍 {len(q)}；誤差中位數 {np.median(q):+.1f} ms，絕對值中位數 {np.median(abs(q)):.1f}，95% 內 {np.percentile(abs(q),95):.1f}，最大 {abs(q).max():.1f} ms（第 {at[abs(q).argmax()]} 拍）；全曲漂移 {s[0]*(at.max()-at.min()):+.2f} ms，前半 {np.median(q[:h]):+.1f} 後半 {np.median(q[h:]):+.1f}'); return at, q


def bands(x, edges=(40, 90, 180, 350, 700, 1400, 2800, 5600, 11000)):
    m = x.mean(0); f, _, Z = stft(m, SR, nperseg=4096); p = (np.abs(Z) ** 2).mean(1); v = [10 * np.log10(p[(f >= a) & (f < b)].sum() + 1e-15) for a, b in zip(edges, edges[1:])]; return np.array(v) - 10 * np.log10(sum(10 ** (np.array(v) / 10)))


x = read(F); w = sf.read(D + '/Stop.wav')[0].T
n = min(x.shape[1], w.shape[1]); a, b = x[:, :n].mean(0), w[:, :n].mean(0); s = slice(SR * 20, SR * 24); L = 4000
c = np.correlate(a[s], b[slice(s.start - L, s.stop + L)], 'valid'); print(f'Ogg 與原始波形的時間差 {L - int(np.argmax(c))} 個取樣點；長度 {x.shape[1]/SR:.3f} 秒（原始 {w.shape[1]/SR:.3f}）')
# 真峰值：四倍超取樣
from scipy.signal import resample_poly
pk = max(np.abs(resample_poly(x[c, i:i + SR * 10], 4, 1)).max() for c in (0, 1) for i in range(0, x.shape[1], SR * 10)); flat = max(int((np.abs(np.diff(np.flatnonzero(np.abs(x[c]) > .985))) == 1).sum()) for c in (0, 1))
print(f'整合響度 {loud(x):.1f} LUFS，真峰值 {20*np.log10(pk):+.2f} dBTP，連續頂到滿刻度的取樣 {flat}')
beat_error(x, '伴奏')
beat_error(read(D + '/StopDemo.wav'), '完整示範')
sec = [(n, int(at * B)) for n, at in ((d['name'], d['at']) for d in __import__('json').load(open(D + '/StopChart.json', encoding='utf-8'))['sections'])] + [('end', len(C.slots()) * 8 * B)]
print('段落響度', '  '.join(f'{n} {loud(x[:, a:b]):.1f}' for (n, a), (_, b) in zip(sec, sec[1:])))
print('頻段 40-90-180-350-700-1.4k-2.8k-5.6k-11k（dB，占全部）'); print('  Stop    ', np.round(bands(x), 1))
for p in sys.argv[3:]: print('  ' + p.split('/')[-1][:8].ljust(8), np.round(bands(read(p)), 1), f'{loud(read(p)[:, :SR*150]):.1f} LUFS')


# 提示音可聽度：每一聲在自己的 1/3 倍頻程裡比伴奏高多少；取最突出的三個頻帶平均
ed = 100 * 2 ** (np.arange(0, 21) / 3)
def third(y): p = np.abs(np.fft.rfft(y * np.hanning(len(y)), 16384)) ** 2; f = np.fft.rfftfreq(16384, 1 / SR); return np.array([p[(f >= a) & (f < b)].sum() for a, b in zip(ed, ed[1:])])
res = {}
for e in C.song():
    for h in e['horns'] + e['chimes'] + [dict(b=t['b'], n=t['n'], clip='tap') for t in e['taps']] + [dict(b=t['b'], n=t['n'], clip='wave') for t in ([] if e['hold'] else e['waves'])]:
        k = h['clip']; z = bend(sf.read(f'{D}/Stop_{k}.wav')[0], h['n'] - BASE[k]) * LEVEL[k]; m = int(.16 * SR); z = np.pad(z, (0, m))[:m]; at = int(round((e['at'] + h['b']) * B))
        bg = third(x[:, at:at + m].mean(0) * MUSIC); cu = third(z); r = np.sort(10 * np.log10(cu / (bg + 1e-9)))[::-1]; res.setdefault(k, []).append((r[:3].mean(), e['at'] + h['b'], (r > 6).sum(), 10 * np.log10(cu.sum() / bg.sum())))
print('提示音比伴奏高多少（最突出三個 1/3 倍頻程的平均 dB；最小值，在第幾拍；高出 6 dB 以上的頻帶數；整體能量比）')
for k, v in res.items(): q = [i[0] for i in v]; j = int(np.argmin(q)); print(f'  {k:5s} n={len(v):2d}  中位 {np.median(q):5.1f}  最小 {q[j]:5.1f} @ {v[j][1]:g}  頻帶 {min(i[2] for i in v)}+  整體 {min(i[3] for i in v):.1f}..{max(i[3] for i in v):.1f}')
