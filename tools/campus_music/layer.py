"""05 大逃跑時疊上去的第二層 GymRelayRush：拍手、滾奏、十六分木琴與銅管短句，照同一份譜寫。
長度和起點都跟著 picks.json 選到的 GymRelay 那個版本對齊，換了版本要重跑：python tools/campus_music/layer.py"""
import json, os, subprocess, sys
import numpy as np, soundfile as sf
MY = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, MY); sys.path.append(MY + "/../court_music")
from compose import *
D = ROOT + '/local_test/BGM/'; take = json.load(open(MY + "/picks.json", encoding='utf8'))['GymRelay']['take']; base = SONGS['GymRelay'](); s = Tune(146, ' '.join(base.form), 'C', 44)
for i, at, low, mid in s.bars():
    for k in range(16): s.put('mar', at + k * .25, marimba(mid[(0, 1, 2, 1)[k % 4]] + 12, .22), .20 if k % 4 == 0 else .12, -.35 + .7 * (k % 2), .12, .001)
    for b in (.5, 1.5, 2.5, 3.5): s.put('perc', at + b, clap(), .20, .2, .15, .001)
    for k in range(16): s.put('perc', at + k * .25, snare(), .10 if k % 4 == 2 else .045, -.15, .06, .001)
    for b, n in ((0, 0), (1.5, 1), (3, 2)): s.put('brass', at + b, brass(mid[n] + 12, .18 * s.b, .9), .12, .3, .18, .002)
    if i % 4 == 3: [s.put('perc', at + 2 + k * .25, timp(m('G2') + (0, 0, 5, 5)[k % 4]), .14, -.2, .15, .001) for k in range(8)]
y = s.loop(); song, r = sf.read(f'{D}loop/GymRelay_{take}.wav'); beat = json.load(open(f'{D}report/GymRelay_{take}.json', encoding='utf8'))['beat']; y = np.roll(y, -beat * s.spb, 1)
x = np.linspace(0, y.shape[1], len(song), endpoint=False); y = np.stack([np.interp(x, np.arange(y.shape[1] + 1), np.append(c, c[0])) for c in y])      # 演奏版一輪可能差幾毫秒，拉到同樣的取樣數
y = squash(filt(y, 'high', 120), .4, 2.2); y = y / np.abs(y).max() * .5; w = D + 'loop/GymRelayRush.wav'; sf.write(w, y.T, SR, 'PCM_24'); i, _, _ = K.lufs(w); y = limit(y * 10 ** ((-20 - i) / 20), .8); sf.write(w, y.T, SR, 'PCM_24')
out = ROOT + '/Starter/Assets/StreamingAssets/Music/GymRelayRush.ogg'; subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', w, '-map_metadata', '-1', '-c:a', 'libvorbis', '-b:a', '144k', out], check=True)
from loop import features; a = features(song.T)[1]; b = features(y)[1]; n = min(len(a), len(b)); c = [float(np.corrcoef(np.roll(b[:n], k), a[:n])[0, 1]) for k in range(-20, 21)]
import soundfile; print('GymRelayRush', take, '起點第', beat, '拍', len(song), '取樣；主曲與疊層最合的錯開是', (int(np.argmax(c)) - 20) * 10, 'ms；檔案長度', soundfile.info(out).frames, soundfile.info(ROOT + '/Starter/Assets/StreamingAssets/Music/GymRelay.ogg').frames)
