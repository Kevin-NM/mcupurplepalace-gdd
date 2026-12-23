# The sound is the game in level 12, so this checks what the ear needs. python tools/sound/dorm/check.py
#   1. every cue starts as early as the old one did (old_onsets.json, measured from the sounds this level had before)   2. every direction can be told from every other one
#   3. nothing is sharp: more energy below 4 kHz than above, no file peaks over -1 dB   4. the cat's bell is a pure note, the hangers are not
import json, os, sys, glob
import numpy as np, soundfile as sf
H = os.path.dirname(os.path.abspath(__file__)); D = os.path.abspath(H + '/../../../Starter/Assets/Sound/Resources/Sound/Dorm') + '/'
WHO = dict(door=('step', 'knob', 'creak', 'slam'), window=('wind', 'knock', 'squeak', 'slide'), wardrobe=('jingle', 'wardrobe'), bunk=('groan', 'rustle'), cat=('bell', 'meow')); SIDE = {n: w for w, ns in WHO.items() for n in ns}
E = {e['name']: e['clips'] for e in json.load(open(D + 'sounds.json', encoding='utf8'))['sounds']}
def load(f): d, r = sf.read(f); return (d.mean(1) if d.ndim > 1 else d), r
def onset(d, r, k=.10): a = np.abs(d); w = max(1, int(.002 * r)); a = np.convolve(a, np.ones(w) / w, 'same'); return float(np.flatnonzero(a > a.max() * k)[0] / r)
if len(sys.argv) > 1: json.dump({os.path.basename(f)[:-4]: round(onset(*load(f)), 4) for f in sorted(glob.glob(sys.argv[1] + '/*.wav'))}, open(H + '/old_onsets.json', 'w'), indent=1); print('measured', sys.argv[1]); sys.exit()
old = json.load(open(H + '/old_onsets.json')); ok = True
def say(good, t): global ok; ok &= good; print(('ok   ' if good else 'BAD  ') + t)
edges = np.geomspace(90, 9000, 25)
def look(d, r):
    """how it sounds: the spectrum in 24 bands, how it is spread over time, how noisy"""
    s = np.abs(np.fft.rfft(d, 1 << 17)) ** 2; f = np.fft.rfftfreq(1 << 17, 1 / r); b = np.log10([s[(f >= a) & (f < c)].sum() + 1e-9 for a, c in zip(edges, edges[1:])]); b = b - b.max(); b = np.maximum(b, -4)
    e = np.array([np.sqrt((x ** 2).mean()) for x in np.array_split(d[:int(1.2 * r)], 12)]); e = e / e.max(); n = np.array([np.abs(np.diff(np.abs(d[:int(1.2 * r)]) > np.abs(d).max() * .25)).sum() / 40]); return np.concatenate([b * .5, e * .8, n * .3])
feats = {}
for name, clips in E.items():
    for c in clips:
        d, r = load(D + c + '.wav'); s = np.abs(np.fft.rfft(d)) ** 2; f = np.fft.rfftfreq(len(d), 1 / r); hi = s[f > 4000].sum() / s.sum()
        if hi > .35 and name not in ('birds', 'crickets'): say(False, f'{c}: {hi:.0%} above 4 kHz')
        if np.abs(d).max() > .9: say(False, f'{c}: peak {np.abs(d).max():.2f}')
        if name in SIDE:
            feats[c] = look(d, r); t = onset(d, r); say(abs(t - old[name]) <= .020 or t < old[name], f'{c}: starts at {t * 1000:.0f} ms, before {old[name] * 1000:.0f} ms')
for c, v in feats.items():
    mine = SIDE[c.rsplit('_', 1)[0]]; near = sorted((float(np.linalg.norm(v - w)), k) for k, w in feats.items() if SIDE[k.rsplit('_', 1)[0]] != mine); say(near[0][0] > .85, f'{c} ({mine}): the closest sound from another side is {near[0][1]}, distance {near[0][0]:.2f}')
def purity(c): d, r = load(D + c + '.wav'); s = np.abs(np.fft.rfft(d)) ** 2; f = np.fft.rfftfreq(len(d), 1 / r); p = np.argsort(s)[::-1][:1]; q = f[p[0]]; return sum(s[np.abs(f - x) < 25].sum() for x in (880, 1174.7)) / s.sum() if c.startswith('bell') else s[np.abs(f - q) < 25].sum() / s.sum()
say(purity('bell_01') > .7, f'cat bell: {purity("bell_01"):.0%} of it is its two notes'); [say(purity(c) < .5, f'{c}: {purity(c):.0%} on one note, a rattle') for c in E['jingle']]
print('ALL GOOD' if ok else 'SOMETHING IS OFF'); sys.exit(0 if ok else 1)
