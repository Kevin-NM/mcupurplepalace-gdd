"""檢查 cover.py 的每個候選、剪成無縫循環、排名。
python tools/campus_music/pick.py [曲名 ...]      -> local_test/BGM/loop/<曲名>_<代號>.ogg、local_test/BGM/report/
譜的長度是已知的，所以循環一定剛好是整首的小節數；接點在前後多出來的幾小節裡，挑兩邊聽起來最像的一個重音，再對到取樣。"""
import sys, os, json, glob, subprocess, warnings; warnings.filterwarnings('ignore')
import numpy as np, soundfile as sf
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../..'); D = ROOT + '/local_test/BGM/'; sys.path.insert(0, ROOT + '/tools/court_music'); sys.path.insert(0, ROOT + '/tools/stop_music')
from loop import features, lufs, SR
from synth import limit, filt
from scipy.signal import correlate, resample_poly
import librosa
def load(p): x, r = sf.read(p, always_2d=True); x = x.T.astype(float); x = np.repeat(x, 2, 0) if len(x) == 1 else x; return resample_poly(x, SR, r, axis=1) if r != SR else x
def chroma(x):      # 先去掉鼓，只看有音高的部分
    y = librosa.resample(x.mean(0), orig_sr=SR, target_sr=22050); S = librosa.stft(y, n_fft=8192, hop_length=2205); return librosa.feature.chroma_stft(S=np.abs(librosa.decompose.hpss(S, margin=(1, 3))[0]) ** 2, sr=22050)
def bend(x):      # 每 0.1 秒的音量（dB）
    n = x.shape[1] // 4800; return 10 * np.log10((x[:, :n * 4800].reshape(2, n, 4800) ** 2).mean((0, 2)) + 1e-9)
def shift(a, b, most):      # b 比 a 晚幾格
    c = correlate(b - b.mean(), a - a.mean(), 'full'); k = len(a) - 1; z = c[k - most:k + most + 1]; return int(np.argmax(z)) - most, float(z.max() / (np.linalg.norm(a - a.mean()) * np.linalg.norm(b - b.mean()) + 1e-9))
def study(song, code):
    j = json.load(open(f'{D}draft/{song}.json')); bar = j['bar']; L = j['bars'] * bar; src = load(f'{D}draft/{song}_src.wav'); x = load(f'{D}take/{song}_{code}.wav'); n = min(src.shape[1], x.shape[1]); src, x = src[:, :n], x[:, :n]; r = dict(song=song, code=code)
    if x.shape[1] < L + bar: r['fault'] = '太短'; return r, None
    Ms, os_ = features(src); Mx, ox = features(x); late, r['tight'] = shift(os_, ox, 12); r['late_ms'] = late * 10
    q = len(ox) // 4; parts = [shift(os_[i * q:(i + 1) * q], ox[i * q:(i + 1) * q], 15)[0] for i in range(4)]; r['drift_ms'] = (max(parts) - min(parts)) * 10
    a, b = chroma(src), chroma(x); w = min(a.shape[1], b.shape[1]); r['notes'] = float(np.mean([np.corrcoef(a[:, i:i + 10].mean(1), b[:, i:i + 10].mean(1))[0, 1] for i in range(0, w - 10, 10)]))      # 每秒的和聲像不像譜
    r['clip'] = int((np.abs(x) > .9985).sum()); lo = bend(x); ref = bend(src); hole = (lo < np.median(lo) - 22) & (ref > np.median(ref) - 14)
    S = np.abs(librosa.stft(librosa.resample(x.mean(0), orig_sr=SR, target_sr=22050), n_fft=2048)) ** 2; f = librosa.fft_frequencies(sr=22050); r['hiss'] = float(10 * np.log10(S[f > 6000].sum() / S.sum())); r['flat'] = float(np.median(librosa.feature.spectral_flatness(S=S)))
    # 接點：從第 0 到第 pre+post 小節的每一拍都試，看接點前後各 1.5 秒和一整輪之後的 1.5 秒有多像
    M = Mx / (np.linalg.norm(Mx, axis=0) + 1e-9); best = (-9, 0, 0); beat = bar // 4; Lf = L // 480
    for k in range(2, (j['pre'] + j['post']) * 4 - 2):
        s = k * beat // 480 + late; t = s + Lf
        if s < 150 or t + 160 > M.shape[1]: continue
        c = (M[:, s - 150:s + 150:3] * M[:, t - 150:t + 150:3]).sum(0).mean() + (.02 if k % 4 == 0 else 0)
        if c > best[0]: best = (c, s, k)
    r['joint'] = float(best[0]); r['beat'] = best[2] - j['pre'] * 4; s = best[1] * 480; w = int(.4 * SR); m = x.mean(0); e = m[s + L - w - 1200:s + L + w + 1200]
    if len(e) < 2 * w + 2400: r['fault'] = '接點太靠近結尾'; return r, None
    z = np.concatenate([[0], hole[s // 4800:(s + L) // 4800], [0]]).astype(int); e0 = np.flatnonzero(np.diff(z) == 1); e1 = np.flatnonzero(np.diff(z) == -1); r['holes'] = int(sum(e1 - e0 >= 5)); k = int(np.argmax(correlate(e, m[s - w:s + w], 'valid'))) - 1200; r['slip_ms'] = k * 1000 / SR; end = s + L + (k if abs(k) < 960 else 0); y = x[:, s:end].copy(); h = int((.045 if r['joint'] > .93 else .22) * SR); a = np.linspace(0, np.pi / 2, h); p = 2 if r['joint'] > .93 else 1      # 兩邊不太像時用長一點、等能量的交疊
    y[:, :h] = x[:, end:end + h] * np.cos(a) ** p + y[:, :h] * np.sin(a) ** p; return r, y
def finish(y, out):
    wrap = lambda f, v: f(np.concatenate([v, v], 1))[:, v.shape[1]:]; y = wrap(lambda v: filt(v, 'high', 30), y); w = out[:-4] + '.wav'; sf.write(w, y.T, SR, 'PCM_24'); i, _, _ = lufs(w); y = wrap(lambda v: limit(v * 10 ** ((-18 - i) / 20), .84), y); sf.write(w, y.T, SR, 'PCM_24')
    subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', w, '-map_metadata', '-1', '-c:a', 'libvorbis', '-b:a', '160k', out], check=True); i, lra, p = lufs(out); seam = np.abs(np.diff(np.concatenate([y[0, -500:], y[0, :500]])))[490:510].max(); return dict(lufs=i, lra=lra, peak=p, seconds=y.shape[1] / SR, seam=float(seam), usual=float(np.percentile(np.abs(np.diff(y[0])), 99.9)))
def main(names):
    os.makedirs(D + 'loop', exist_ok=True); os.makedirs(D + 'report', exist_ok=True)
    for p in sorted(glob.glob(D + 'take/*.wav')):
        song, code = os.path.basename(p)[:-4].rsplit('_', 1)
        if names and song not in names and song + '_' + code not in names: continue
        r, y = study(song, code)
        if y is not None:
            r.update(finish(y, f'{D}loop/{song}_{code}.ogg')); bad = []
            if r['clip'] > 200: bad.append('破音')
            if r['holes'] > 0: bad.append('突然中斷')
            if r['joint'] < .80: bad.append('接點不像')
            if r['seam'] > r['usual'] * 1.5: bad.append('接縫跳動')
            if r['drift_ms'] > 80 and song not in ('DormNight', 'LibraryNight'): bad.append('速度跑掉')      # 這兩首沒有固定拍子
            if r['notes'] < .35: bad.append('和聲跑掉')
            if r['flat'] > .05: bad.append('雜訊')
            if bad: r['fault'] = '、'.join(bad)
        r['score'] = -9 if 'fault' in r else r['joint'] * 1.2 + r['notes'] + r['tight'] * .5 - max(0, r['hiss'] + 14) * .02
        print(f"{song:13s}{code} 分 {r['score']:5.2f}｜貼譜 {r.get('tight', 0):.2f} 和聲 {r.get('notes', 0):.2f} 飄移 {r.get('drift_ms', 0):3d}ms｜接點 {r.get('joint', 0):.3f} 差 {r.get('slip_ms', 0):5.1f}ms 縫 {r.get('seam', 0):.3f}/{r.get('usual', 0):.3f}｜洞 {r.get('holes', 0)} 破 {r.get('clip', 0)} 高頻 {r.get('hiss', 0):.0f}dB｜{r.get('seconds', 0):.1f} 秒 {r.get('fault', '')}", flush=True)
        json.dump(r, open(f'{D}report/{song}_{code}.json', 'w', encoding='utf8'), ensure_ascii=False)      # 一個候選一個檔，同時跑好幾個也不會互相蓋掉

if __name__ == '__main__': main(sys.argv[1:])
