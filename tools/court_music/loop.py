"""把一段生成的配樂剪成無縫循環：找兩個聽起來最像的地方，從後面那個接回前面那個，再對齊響度。
python tools/court_music/loop.py 來源.mp3 輸出.ogg [最短秒數 最長秒數 每分鐘拍數]      給了拍數，長度就一定是兩小節的倍數。印出循環長度、接點相似度與量測"""
import sys, subprocess, os
import numpy as np, soundfile as sf
from scipy.signal import stft, correlate
SR = 48000
def load(p): return np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', p, '-f', 'f32le', '-ac', '2', '-ar', str(SR), '-'], capture_output=True, check=True).stdout, 'f4').reshape(-1, 2).T.astype(float)
def features(x, hop=480):
    """每 10 毫秒一格：96 個對數頻帶，加上起音強度"""
    f, _, Z = stft(x.mean(0), SR, nperseg=4096, noverlap=4096 - hop); P = np.abs(Z) ** 2; e = np.geomspace(50, 12000, 97); B = np.stack([P[(f >= a) & (f < max(b, a + 12))].sum(0) for a, b in zip(e, e[1:])]); M = np.log(B + 1e-7 * P.max()); on = np.maximum(0, np.diff(M, axis=1, prepend=M[:, :1])).sum(0); return M - M.mean(1, keepdims=True), on / (on.max() + 1e-9)
def lufs(p): r = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-i', p, '-af', 'ebur128=peak=true', '-f', 'null', '-'], capture_output=True, text=True, encoding='utf8').stderr; g = lambda k: float(r.rsplit(k, 1)[1].split()[0]); return g('I:'), g('LRA:'), g('Peak:')
def bar(on, bpm):
    """真正的一小節有幾格：在標示速度附近，找起音自己和自己最合的長度"""
    o = on - on.mean(); n = len(o); base = 24000 / bpm; return max(np.linspace(base * .965, base * 1.035, 281), key=lambda b: sum(np.interp(np.arange(n - int(b * k) - 2) + b * k, np.arange(n), o) @ o[:n - int(b * k) - 2] / (n - b * k) for k in (1, 2, 4, 8, 12)))
def find(x, lo, hi, bpm=0):
    M, on = features(x); B = bar(on, bpm) if bpm else 0; W = 400; n = M.shape[1]; last = n - W - 150; M = M / (np.linalg.norm(M, axis=0) + 1e-9); best = (-1,)
    strong = [i for i in range(300, last) if on[i] == on[max(0, i - 12):i + 13].max() and on[i] > np.percentile(on, 93)]      # 接點放在重音上，耳朵不會注意到
    for s in strong:
        for t in strong:
            L = t - s
            if not lo * 100 <= L <= hi * 100: continue
            if B and abs(L / (2 * B) - round(L / (2 * B))) * 2 * B > 5: continue
            c = (M[:, s - 80:s + W:4] * M[:, t - 80:t + W:4]).sum(0).mean() + .0006 * L / 100 + (.03 if B and round(L / B) % 8 == 0 else 0)
            if c > best[0]: best = (c, s, t)
    return best
def cut(x, s, t):
    a, b = s * 480, t * 480; w = int(.35 * SR); m = x.mean(0); q = m[b - w - 1500:b + w + 1500]; k = np.argmax(correlate(q, m[a - w:a + w], 'valid')) - 1500; b += k      # 對到取樣
    n = int(.030 * SR); L = b - a; y = x[:, a:b].copy(); r = np.linspace(0, np.pi / 2, n); y[:, :n] = x[:, b:b + n] * np.cos(r) ** 2 + y[:, :n] * np.sin(r) ** 2 if x.shape[1] >= b + n else y[:, :n]; return y, k
def main(src, out, lo=38, hi=80, bpm=0):
    from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'stop_music')); from synth import limit
    x = load(src); c, s, t = find(x, float(lo), float(hi), float(bpm)); y, k = cut(x, s, t); w = out[:-4] + '.wav'; wrap = lambda f, v: f(np.concatenate([v, v], 1))[:, v.shape[1]:]
    sf.write(w, y.T, SR, 'PCM_24'); i, _, _ = lufs(w); y = wrap(lambda v: limit(v * 10 ** ((-18 - i) / 20), .84), y); sf.write(w, y.T, SR, 'PCM_24'); subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', w, '-map_metadata', '-1', '-c:a', 'libvorbis', '-b:a', '160k', out], check=True); i, r, p = lufs(out)
    j = np.abs(np.diff(np.concatenate([y[0, -500:], y[0, :500]])))[490:510].max(); b = np.percentile(np.abs(np.diff(y[0])), 99.9); print(f'{os.path.basename(out)}　{s / 100:.1f}→{t / 100:.1f} 秒，長 {y.shape[1] / SR:.2f} 秒（{y.shape[1] / SR * float(bpm) / 240:.2f} 小節），相似度 {c:.3f}，{i:.1f} LUFS，起伏 {r:.1f} LU，峰值 {p:.1f} dBTP，接縫 {j:.4f}（全曲 99.9% {b:.4f}）')
if __name__ == '__main__': main(*sys.argv[1:])
