# Level 15 is played by ear, so its new sounds have to speak at the same moment as the old ones. python tools/sound/stop/check.py   exits with 1 if anything moved
#   1. onset (10 % of the peak) of every file within 1 ms of the old one as it was heard, i.e. after the old file was sped up or slowed down to that note
#   2. every note the chart, the lessons and the players use has a file within a semitone, tuned within 12 cents; nothing needs more volume than a source has
#   5. told apart: the file most like any cue is always another note of the same thing
#   3. each cue against the finished music in its own third-octaves, old (if local_test/OldStop has them) and new; 4. the masked bus is a real bus for its first 80 ms
import os, sys, json; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import numpy as np, soundfile as sf
import make as M
SR = M.SR; bad = []; man = {s['name']: s for s in json.load(open(M.OUT + '/sounds.json'))['sounds']}; LEVEL = dict(horn=.42, mini=.36, ding=.36, gold=.46, twin=.46, ghost=.46, mask=.46, hey=.46, wave=.5, tap=.32, waveoff=.5, tapoff=.36, nope=.32, swish=.35, count=.5, zoom=.42, cough=.36, lick=.46, phew=.34, clap=.34, win=.40, lose=.40); LOUD = .85
at = lambda x, f: float(np.flatnonzero(np.abs(x) >= np.abs(x).max() * f)[0]) / SR * 1000; off = []
print('name      files  moved ms (10 %)     to half: old  new   volume')
for name, s in man.items():
    o = M.OLD[name]; d = []; h = []; old = f'{M.ROOT}/local_test/OldStop/Stop_{name}.wav'; oh = at(sf.read(old)[0], .5) if os.path.exists(old) else np.nan
    for c, n, g in zip(s['clips'], s['notes'], s['gains']):
        x, r = sf.read(f'{M.OUT}/{c}.wav'); want = o['onset'] / (2 ** ((n - o['root']) / 12) if o['root'] else 1); d.append(at(x, .1) - want); h.append(at(x, .5)); v = g * LEVEL[name] * LOUD
        if r != SR or x.ndim > 1: bad.append(c + ' format')
        if abs(d[-1]) > 1: bad.append(f'{c} moved {d[-1]:.2f} ms')
        if v > 1: bad.append(f'{c} needs volume {v:.2f}')
        if name in ('horn', 'gold', 'mini', 'twin', 'ding', 'wave', 'tap', 'hey'):                          # pitch: the strongest line near the note (or near its octave below)
            y = x[int(.012 * SR):int(.14 * SR)]; F = np.abs(np.fft.rfft(y * np.hanning(len(y)), 1 << 18)); f = np.fft.rfftfreq(1 << 18, 1 / SR); q = n + 12 if name == 'wave' and n < 72 else n; b = (f > M.hz(q - .8)) & (f < M.hz(q + .8)); e = 1200 * np.log2(f[b][F[b].argmax()] / M.hz(q))
            if abs(e) > 12: bad.append(f'{c} is {e:+.0f} cents off')
            off.append(abs(e))
    print(f'{name:9s} {len(d):3d}   {min(d):+.2f} .. {max(d):+.2f}   {oh:10.2f} {np.median(h):6.2f}   {max(s["gains"]) * LEVEL[name] * LOUD:.2f}')
print('largest tuning error %.1f cents' % max(off))
C = json.load(open(M.ROOT + '/Starter/Assets/LibraryHall/Resources/StopChart.json', encoding='utf-8')); runs = list(C['song']) + [b for l in C.get('lessons', []) for b in l.get('buses', l.get('song', []))]
def pick(name, n): s = man[name]; i = int(np.argmin([abs(k - n) for k in s['notes']])); return s['clips'][i], s['notes'][i], s['gains'][i]
hits = [(b['at'] + h['b'], h['clip'], h['n']) for b in runs for h in b['horns'] + b['chimes']] + [(b['at'] + t['b'], k, t['n']) for b in runs for key, k in (('taps', 'tap'), ('waves', 'wave')) if not (key == 'waves' and b.get('hold')) for t in b.get(key, [])]
for _, k, n in hits:
    if abs(pick(k, n)[1] - n) > 1: bad.append(f'{k} has no file near {n}')
ed = 100 * 2 ** (np.arange(0, 21) / 3)
def third(y): p = np.abs(np.fft.rfft(y * np.hanning(len(y)), 16384)) ** 2; f = np.fft.rfftfreq(16384, 1 / SR); return np.array([p[(f >= a) & (f < b)].sum() for a, b in zip(ed, ed[1:])])
song = M.ROOT + '/LocalMusic/Stop.ogg'
if os.path.exists(song):
    mus = sf.read(song)[0].mean(1) * .40; L = int(.16 * SR); new, old = {}, {}
    for t, k, n in [(b['at'] + h['b'], h['clip'], h['n']) for b in C['song'] for h in b['horns'] + b['chimes']] + [(b['at'] + t['b'], c, t['n']) for b in C['song'] for key, c in (('taps', 'tap'), ('waves', 'wave')) if not (key == 'waves' and b.get('hold')) for t in b.get(key, [])]:
        i = int(round(t * .5 * SR)); bg = third(mus[i:i + L]); score = lambda z: np.sort(10 * np.log10(third(np.pad(z, (0, L))[:L]) / (bg + 1e-9)))[::-1][:3].mean(); c, m, g = pick(k, n); r = 2 ** ((n - m) / 12); x = sf.read(f'{M.OUT}/{c}.wav')[0]; new.setdefault(k, []).append(score(np.interp(np.arange(0, len(x) - 1, r), np.arange(len(x)), x) * g * LEVEL[k]))
        f = f'{M.ROOT}/local_test/OldStop/Stop_{k}.wav'
        if os.path.exists(f): x = sf.read(f)[0]; r = 2 ** ((n - M.OLD[k]['root']) / 12); old.setdefault(k, []).append(score(np.interp(np.arange(0, len(x) - 1, r), np.arange(len(x)), x) * LEVEL[k]))
    print('dB over the music in its three clearest third-octaves, median / lowest'); 
    for k, v in new.items():
        print(f'  {k:6s} n={len(v):2d}  new {np.median(v):5.1f} / {min(v):5.1f}' + (f'   old {np.median(old[k]):5.1f} / {min(old[k]):5.1f}' if k in old else ''))
        if min(v) < 8: bad.append(f'{k} is only {min(v):.1f} dB over the music')
w = int(.08 * SR)
for n in (67, 71, 72):
    a, b = (sf.read(f'{M.OUT}/{k}_{n}.wav')[0][:w] * man[k]['gains'][man[k]['notes'].index(n)] * LEVEL[k] for k in ('horn', 'mask')); q = np.dot(a, b) / np.sqrt(np.dot(a, a) * np.dot(b, b)); d = 10 * np.log10(np.dot(b, b) / np.dot(a, a)); print(f'mask {n}: first 80 ms match the real bus {q:.3f}, level {d:+.1f} dB')
    if q < .97 or abs(d) > 1: bad.append(f'mask {n} gives itself away')
feats = []
for k in ('horn', 'mini', 'twin', 'gold', 'ghost', 'ding', 'tap', 'wave', 'hey', 'count'):
    for c in man[k]['clips']:
        x = sf.read(f'{M.OUT}/{c}.wav')[0]; x = np.pad(x, (0, SR // 2))[:SR // 2]; b = np.log10(third(x[:SR // 5]) + 1e-9) * 10; e = np.log10(np.array([(p ** 2).mean() for p in np.split(x, 25)]) + 1e-6) * 10; feats.append((k, c, np.concatenate([np.maximum(b - b.max(), -40), .8 * np.maximum(e - e.max(), -40)])))
mix = []; near = 99
for k, c, a in feats:
    d = sorted((float(np.sqrt(((a - q) ** 2).mean())), j) for j, z, q in feats if z != c); other = min(v for v, j in d if j != k); near = min(near, other)
    if len(man[k]['clips']) > 2 and d[0][1] != k: mix.append(f'{c} is closer to {d[0][1]}')
print(f'told apart: nearest two different cues {near:.1f} dB, mixed up {mix or "none"}'); bad += mix
print('FAILED\n  ' + '\n  '.join(bad) if bad else 'ALL GOOD'); sys.exit(bool(bad))
