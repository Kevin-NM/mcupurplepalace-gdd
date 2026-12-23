# Level 15 sound effects. The music, the drums, the chart and every beat stay as they are; only the sounds laid on top of them are new. Everything here is a cue somebody plays by ear, so
# each one keeps the moment the old one spoke (old_onsets.json, checked by check.py to within a millisecond) and has its own body:
#   bus = a warm reed-organ "ba", minibus = a tin squeaker, two-carriage bus = a low bup with a thump, ghost = the same reeds sagging over breath, mask = a perfect bus for 0.09 s, then it
#   melts, last bus = a full chord with glass on it, door bell = struck glass, card = a small click with a short tin note, hand = a clap with a note.
# The reeds are struck glass from Kenney's CC0 recordings kept ringing: grains of the ring laid over each other in phase, then pushed until they buzz a little. One file per note, because
# stretching one file over an octave would move its attack.
#   python tools/sound/stop/make.py [name ...]
import os, sys, json, glob, functools, shutil
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import weave as wv, kit
import numpy as np, soundfile as sf, doctor
from scipy.signal import butter, sosfilt, sosfiltfilt, resample_poly
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = kit.ROOT; SR = 48000; OUT = ROOT + '/Starter/Assets/Sound/Resources/Sound/Stop'
hz = lambda n: 440 * 2 ** ((n - 69) / 12); T = lambda d: np.arange(int(round(d * SR))) / SR; used = set()
def filt(x, lo=None, hi=None, order=2):
    if lo: x = sosfilt(butter(order, lo, 'high', fs=SR, output='sos'), x)
    return sosfilt(butter(order, hi, 'low', fs=SR, output='sos'), x) if hi else x

@functools.lru_cache(None)
def rec(f): used.add(f); return resample_poly(wv.raw(f), 160, 147)
def hit(f, gain=0, length=.3, rate=1., lo=None, hi=None, curve=2.0):
    """a recording from just before its loudest swing, so it speaks within a fraction of a millisecond"""
    used.add(f); x = rec(f); p = int(np.abs(x[:int(.16 * SR)]).argmax()); a = np.abs(x); s = p
    while s > 0 and a[s] > a[p] * .06 and p - s < 40: s -= 1
    y = x[s:]; y = np.interp(np.arange(0, len(y) - 1, rate), np.arange(len(y)), y)[:int(length * SR)]; y = filt(y, lo, hi); n = len(y); y = y * (1 - np.arange(n) / n) ** curve * 1.; y[:6] *= np.linspace(.2, 1, 6); return y / (np.abs(y).max() + 1e-9) * 10 ** (gain / 20)
def rub(fs, d, shape, lo, hi, rate=90, seed=1, size=(.04, .12), pitch=(.8, 1.2), even=0, warp=1):
    """cloth, card and doors as breath, wind and engines. shape is the loudness over time"""
    y = wv.strew([(f, 0) for f in fs], d, rate, seed, size, pitch, False, even, 1, warp); used.update(fs); y = resample_poly(y, 160, 147)[:len(T(d))]; y = np.pad(y, (0, len(T(d)) - len(y))); y = filt(y, lo, hi); y = wv.soften(y, .25); y = y / (np.abs(y).max() + 1e-9); t, v = zip(*shape); return y * np.interp(T(d), t, v)

RING = {'impactGlass_medium_004': 81.34, 'impactGlass_medium_000': 81.42}
@functools.lru_cache(None)
def ring(f):
    """the ringing part of a glass and its period"""
    x = rec(f)[int(.030 * SR):int(.42 * SR)]; x = sosfiltfilt(butter(2, (hz(RING[f]) * .55, hz(RING[f]) * 5), 'band', fs=SR, output='sos'), x); return x
def pitch(y, note):
    F = np.abs(np.fft.rfft(y * np.hanning(len(y)), 1 << 18)); q = np.fft.rfftfreq(1 << 18, 1 / SR); b = (q > hz(note - .8)) & (q < hz(note + .8)); return 1200 * np.log2(q[b][F[b].argmax()] / hz(note))
@functools.lru_cache(None)
def tuned(note, f):
    """laying grains over each other lets the pitch wander a little: of a dozen ways to lay them, the one that is on its note both in the first 0.13 s and over half a second"""
    best = (99, 0)
    for seed in range(12):
        y = strand(note, .5, f, seed); best = min(best, (abs(pitch(y[600:6700], note)) + abs(pitch(y, note)), seed))
        if best[0] < 4: break
    return best[1]
def reed(note, d, bend=None, f='impactGlass_medium_004'):
    y = strand(note, d, f, tuned(note, f)); N = len(T(d))
    if bend is not None: pos = np.cumsum(bend(T(d))); y = np.interp(pos, np.arange(len(y)), y)
    return y[:N]
def strand(note, d, f, seed):
    """one steady voice: grains of the ring, each slid until it is in step with what is already there. bend is a pitch factor over time"""
    r0 = hz(note) / hz(RING[f]); src = ring(f); N = len(T(d)); hop = int(.022 * SR); L = int(.066 * SR); y = np.zeros(N + 4 * L); ph = lambda s: s
    R = np.random.default_rng(int(note * 10) + 1000 * seed); w = np.hanning(L); base = int(SR / hz(RING[f])) + 1
    for i, a in enumerate(range(0, N + L, hop)):
        o = R.integers(0, max(1, len(src) - int(L * r0) - 4 * base)); idx = o + np.arange(L + base * 2) * r0; g = np.interp(np.minimum(idx, len(src) - 1), np.arange(len(src)), src); per = int(round(SR / hz(note)))
        if i:                                                                      # the shift within one period that fits best
            ov = y[a:a + hop * 2]; best = max(range(0, min(per, len(g) - L), max(1, per // 48)), key=lambda s: float(np.dot(ov, g[s:s + hop * 2])))
        else: best = 0
        g = g[best:best + L]; g = g / (np.sqrt((g ** 2).mean()) + 1e-9); y[a:a + L] += g * w
    y = y[L // 2:]; return y / (np.sqrt(np.convolve(y ** 2, np.ones(961) / 961, 'same')) + 1e-6)
def gate(d, atk=.0012, rel=.045, total=None):
    t = T(total or d + rel); return np.clip(t / atk, 0, 1) * np.clip((d + rel - t) / rel, 0, 1) ** 1.5
def chord(voices, d, drive=1.6, lo=140, hi=3200, bend=None, rel=.045, atk=.0012):
    """voices: [(note, level)], pushed together so they buzz against each other the way two horns do"""
    n = len(T(d + rel)); y = sum(reed(v, d + rel, bend)[:n] * g for v, g in voices); y = y / np.sqrt((y ** 2).mean()); y = np.tanh(y * drive * .7); return filt(filt(y, None, hi), lo) * gate(d, atk, rel) * .8
def mix(d, *parts):
    y = np.zeros(len(T(d)))
    for p in parts:
        at, x = p if isinstance(p, tuple) else (0, p); i = int(at * SR); m = min(len(x), len(y) - i); y[i:i + m] += x[:m]
    return y
def strike(note, gain=0, length=.3, hi=6000, f=None, curve=2.5):
    f = f or min(kit.BARS, key=lambda k: abs(kit.BARS[k] - note)); return hit(f, gain, length, hz(note) / hz(kit.BARS[f]), 150, hi, curve)

# ---------------------------------------------------------------- what comes down the road
def alive(y, fall=.8, air=.12, seed=1):
    """a blown horn sinks and wavers a little and lets some air past; a level line sounds like a machine"""
    n = len(y); d = n / SR; r = np.random.default_rng(seed); y = y * np.interp(np.arange(n), np.arange(24) * .024 * SR, 1 + r.normal(size=24) * .10) * np.exp(-np.arange(n) / SR / .27 * fall)
    a = rub(('cloth1', 'cloth3'), d, ((0, .6), (min(.05, d / 3), 1), (d * .8, .6), (d, 0)), 700, 6000, 170, 3) * air; return y + np.pad(a, (0, n))[:n]
BAS = lambda n: [(n, 1), (n - 12, .75), (n + 7, .22)]
def horn(n, bend=None, d=.27): return mix(d + .06, alive(chord(BAS(n), d, 1.7, 150, 5000, bend)), strike(n, -5, .2, 6000), hit('impactWood_medium_000', -10, .08, 1, 200, 3600))
def gold(n):
    v = {66: (54, 62, 66, 69), 69: (57, 62, 66, 69)}.get(n, (n - 12, n - 5, n)); return mix(.42, alive(chord([(k, 1 if k == n else .7) for k in v], .30, 1.7, 110, 5200, None, .07)), strike(n, -4, .3, 6500), strike(n + 12, -9, .4, 8000, 'impactGlass_medium_004'), hit('impactPlank_medium_001', -9, .1, 1, 120, 3500))
def mini(n): return mix(.15, alive(chord([(n, 1), (n + 12, .45)], .10, 2.6, 420, 6500, lambda t: 1.035 - .035 * np.clip(t / .03, 0, 1), .035), .6, .2), strike(n, -5, .08, 6500), hit('chip-lay-3', -9, .05, 1.2, 500, 6500))
def twin(n): return mix(.22, alive(chord([(n, 1), (n - 12, .9), (n + 12, .20)], .15, 2.2, 55, 2400, None, .05), .7, .10), hit('impactPunch_medium_000', -3, .12, 1, 60, 1500), hit('impactSoft_medium_000', -5, .1, 1, 45, 400), hit('impactTin_medium_001', -12, .1, hz(n + 12) / hz(71.99), 200, 2200))
def ghost(n):
    b = lambda t: (1.045 - .10 * t / .42) * (1 + .035 * np.sin(2 * np.pi * 7 * t)); d = .30; y = chord([(n, 1), (n + .35, .8), (n - 12, .35)], d, .9, 150, 2100, b, .12); u = T(.42)
    return mix(.44, y * (1 + .3 * np.sin(2 * np.pi * 23 * u[:len(y)])) * .9, rub(('cloth1', 'cloth3'), .42, ((0, .10), (.03, .30), (.30, .26), (.42, 0)), 500, 2600, 130, 3), hit('impactGlass_light_001', -16, .06, .7, 300, 2600))
def mask(n):
    slide = lambda t: np.where(t < .09, 1, 1 - .30 * np.clip((t - .09) / .30, 0, 1) ** .8) * (1 + .05 * np.sin(2 * np.pi * 8 * t) * (t > .09)); a = horn(n, slide, .33); b = chord([(n + 1.25, 1)], .33, 1.4, 200, 2400, slide, .09); k = np.interp(T(.42), (0, .085, .13, .42), (0, 0, .55, .55))
    return mix(.42, a, b * k[:len(b)], rub(('cloth2', 'cloth4'), .42, ((0, 0), (.09, 0), (.16, .28), (.42, 0)), 400, 2600, 120, 5))
def ding(n):
    ringing = reed(n, .7) * np.exp(-T(.7) * 6.5) * np.minimum(1, T(.7) * 900)                       # the glass alone dies too soon; its own ring carries on under it
    return mix(.7, strike(n, 0, .7, 9000, 'impactGlass_medium_004', 3), ringing * .30, hit('impactTin_medium_003', -11, .25, hz(n) / hz(77.5), 500, 7000))

# ---------------------------------------------------------------- the player and the friends
CL = ('bookPlace1', 'bookPlace2', 'bookPlace3', 'impactPlank_medium_000', 'impactPlank_medium_002', 'chop')
def clap(k=0, gain=0): return mix(.2, hit(CL[k % 3], gain, .10, 1.25, 500, 7000), hit(CL[3 + k % 3], gain - 3, .08, 1.35, 600, 7500))
def wave(n):                                                      # a clap first, then the note rings like a struck glass: nothing that could pass for a horn
    m = n if n >= 72 else n + 12; bell = reed(m, .33) * np.exp(-T(.33) * 11) * (1 - T(.33) / .33) * np.minimum(1, T(.33) * 900)
    return mix(.34, clap(0, 0), clap(1, -5), bell * .24, strike(m, -3, .3, 6500), rub(('cloth2', 'cloth4'), .2, ((0, .1), (.05, .26), (.2, 0)), 500, 4200, 120, 4))
def waveoff():
    b = lambda t: 1 - .16 * np.clip(t / .3, 0, 1) + .03 * np.sin(2 * np.pi * 13 * t); return mix(.3, chord([(72, 1), (72.6, .7), (60, .4)], .20, 1.1, 180, 1700, b, .09), hit('bookPlace3', -8, .08, 1, 200, 2400), rub(('cloth3', 'cloth1'), .3, ((0, .25), (.1, .3), (.3, 0)), 300, 2200, 100, 6))
def tap(n):                                                       # a card on the reader: click, tin, gone in a tenth of a second
    m = n - 12; ping = reed(n, .17) * np.exp(-T(.17) * 20) * np.minimum(1, T(.17) * 1500) * (1 - T(.17) / .17)
    return mix(.17, hit('switch24', -6, .04, 1.1, 700, 9000), hit('metalLatch', -11, .05, 1.3, 1200, 9000), strike(m, -4, .10, 8000), strike(n, -3, .11, 9000), ping * .40)
def tapoff():
    b = lambda t: 1 - .13 * (t > .05) + .02 * np.sin(2 * np.pi * 34 * t); return mix(.25, hit('switch22', -3, .06, .9, 300, 4200), chord([(81, 1), (81.7, .8), (69, .5)], .17, 2.2, 250, 2600, b, .05) * .8, hit('metalLatch', -9, .05, .8, 400, 4200))
def nope(k): return mix(.26, hit(f'impactWood_medium_00{k}', 0, .16, .72, 80, 1700), hit('dropLeather', -5, .16, .8, 80, 1300), hit(f'impactSoft_medium_00{k}', -4, .1, 1, 45, 300))
def swish(k): return rub((('cloth1', 'cloth2'), ('cloth4', 'cloth2'), ('cloth3', 'cloth4'))[k], .20, ((0, 0), (.013, .05), (.094, 1), (.20, 0)), 450, 4200, 170, 3 + k, (.03, .07), (.95, 1.35))
def hey(n): return mix(.36, *[(a, clap(k, g)) for k, (a, g) in enumerate(((0, -2), (.004, -4), (.009, -5), (.014, -6)))], alive(chord([(n, 1), (n + 4, .75), (n + 7, .6), (n - 12, .8)], .20, 1.8, 180, 5000, lambda t: 1.03 - .03 * np.clip(t / .025, 0, 1), .08), .8, .2) * .8)
def count(): return mix(.12, hit('impactWood_light_000', 0, .12, 1.3, 200, 12000), hit('chop', -6, .08, 1.3, 500, 12000), strike(86, -14, .09, 6500))

# ---------------------------------------------------------------- things that happen
def zoom(): return mix(.95, rub(('doorClose_2', 'impactPunch_medium_000', 'footstep_concrete_001'), .9, ((0, .12), (.10, .3), (.28, 1), (.55, .35), (.9, 0)), 60, 1500, 26, 4, (.04, .06), (.7, .85), .85, [(0, 1.25), (.3, 1.1), (.9, .7)]) * .8, rub(('cloth1', 'cloth3', 'card-slide-3'), .9, ((0, .02), (.12, .25), (.285, 1), (.5, .3), (.9, 0)), 300, 3200, 150, 5) * .8, hit('impactPunch_medium_001', -16, .08))
def cough(): return mix(.62, *[(a, mix(.2, hit('impactPunch_medium_00' + str(k), g, .11, 1.3, 220, 1700), hit('cloth4', g - 3, .16, 1.2, 350, 2600), rub(wv.THROAT[k][0:1] + ('doorOpen_1',), .14, ((0, 1), (.03, .8), (.14, 0)), 180, 1700, 60, 3 + k, (.03, .05), (.9, 1.1), .7) * 10 ** ((g - 4) / 20))) for k, (a, g) in enumerate(((0, 0), (.21, -2), (.38, -5)))])
def lick():
    u = T(.55); w = [(0, .8), (.27, 1.7), (.55, .8)]; return mix(.55, rub(('dropLeather', 'cloth3', 'handleSmallLeather'), .55, ((0, .5), (.05, .8), (.27, 1), (.42, .8), (.55, 0)), 200, 2400, 27, 5, (.03, .05), (.8, 1.0), .85, w), *[(a, reed(k, .07, lambda t: 1 + 8 * t) * np.sin(np.pi * T(.07) / .07) * g) for a, k, g in ((.05, 60, .22), (.16, 64, .22), (.27, 68, .26), (.37, 64, .18))], hit('bookPlace2', -12, .06, .8, 200, 1800))
def phew(): u = T(.5); return mix(.5, rub(('cloth1', 'cloth2', 'cloth3'), .5, ((0, .02), (.044, .10), (.25, 1), (.5, 0)), 450, 2600, 130, 7, (.06, .14), (.8, 1.1)), chord([(76, 1)], .45, .8, 300, 1800, lambda t: 1 - .3 * t / .5, .05)[:len(u)] * .22 * np.sin(np.pi * np.minimum(1, u / .5)) ** 2)
def crowd(): R = np.random.default_rng(4); return mix(.36, *[(.0055 + a, clap(k, -k * .7)) for k, a in enumerate((0, .004, .009, .012, .017, .023, .031))])
def tune(notes, good):
    y = np.zeros(len(T(3.2)))
    for i, (b, p) in enumerate(notes):
        last = i == len(notes) - 1; d = (.18 if good else .38) * ((3.6 if good else 1.8) if last else 1); x = chord([(p, 1), (p - 12, .5)] + ([(p - 5 if p != 84 else 76, .6)] if good else [(p - .3, .4)]), d, 1.5 if good else 1.1, 150, 3400 if good else 1900, None if good else (lambda t: 1 - .012 * np.clip((t - .1) / .4, 0, 1)), .5 if last else .09); s = strike(p if p < 84 else 72, -4 if good else -9, .8 if last else .35, 6000 if good else 2600); k = int(b * .5 * SR); m = mix(1.6, x, s, hit('impactWood_medium_00' + str(i % 4), -9, .1)); m = m[:len(y) - k]; y[k:k + len(m)] += m
    return y

NOTES = dict(horn=(64, 66, 67, 69, 71, 72, 74), gold=(66, 69), mini=(72, 74, 76, 78, 79, 81), twin=(53, 55, 57, 59, 60, 64), ghost=tuple(range(58, 60 + 1)) + tuple(range(62, 69 + 1)), mask=(67, 71, 72, 76), ding=(79, 81, 83, 84, 85, 86, 88, 90), hey=(71, 73, 75), wave=(60, 64, 67, 69, 71, 72, 74, 76, 77, 78, 79, 81, 83), tap=(86, 88, 89, 90, 91, 93, 95, 96, 98))
PLAIN = dict(waveoff=[waveoff], tapoff=[tapoff], nope=[lambda: nope(0), lambda: nope(2), lambda: nope(3)], swish=[lambda: swish(0), lambda: swish(1), lambda: swish(2)], count=[count], zoom=[zoom], cough=[cough], lick=[lick], phew=[phew], clap=[crowd], win=[lambda: tune(((0, 67), (.5, 72), (1, 76), (1.5, 79), (2.5, 76), (3, 84)), True)], lose=[lambda: tune(((0, 67), (1, 66), (2, 65), (3, 64)), False)])
OLD = json.load(open(HERE + '/old_onsets.json'))                # measured on the files this replaces: root note, onset in ms, loudness in LUFS, how loud the game played it
def onset(x): a = np.abs(x); return float(np.flatnonzero(a >= a.max() * .1)[0]) / SR * 1000

def finish(name, y, note):
    """same moment, same loudness as the old one. Peaks are pressed down only as far as the game's volume needs"""
    o = OLD[name]; want = o['onset'] / (2 ** ((note - o['root']) / 12) if o['root'] else 1); raw = np.asarray(y, float); raw = raw / np.abs(raw).max(); goal = o['lufs'] + EASE.get(name, 0)
    for drive in (1.15, 1.6, 2.2, 3, 4):
        y = np.tanh(raw * drive); n = min(len(y), int(.012 * SR)); y[-n:] *= np.linspace(1, 0, n)
        for _ in range(4):
            k = int(round((onset(y) - want) / 1000 * SR))
            if k > 0: y = y[k:]; y[:3] *= (.3, .6, .9)
            elif k < 0: y = np.concatenate([np.zeros(-k), y])
        y = y / np.abs(y).max() * .9; g = 10 ** ((goal - doctor.loudness(list(y), SR)) / 20)
        if g <= 1.9: break
    return y, g
EASE = dict(ding=4, nope=-6, tap=-2, tapoff=-3)                       # the old buzzer, beep and wrong beep were pure tones at full level; recordings carry over the music without that much; the glass bell has nothing but its one note to be heard by

if __name__ == '__main__':
    only = sys.argv[1:]; os.makedirs(OUT, exist_ok=True); man = json.load(open(OUT + '/sounds.json')) if only and os.path.exists(OUT + '/sounds.json') else dict(sounds=[]); by = {s['name']: s for s in man['sounds']}; fn = globals()
    for name in list(NOTES) + list(PLAIN):
        if only and name not in only: continue
        e = dict(name=name, clips=[], notes=[], gains=[])
        for i, (n, make) in enumerate([(n, functools.partial(fn[name], n)) for n in NOTES[name]] if name in NOTES else [(0, m) for m in PLAIN[name]], 1):
            y, g = finish(name, make(), n)
            if name == 'mask' and n < 75: h, k = finish('horn', horn(n), n); w = int(.08 * SR); g = k * .42 / .46 * float(np.sqrt((h[:w] ** 2).sum() / (y[:w] ** 2).sum()))        # as loud as the bus it pretends to be until it slips (.42 and .46: StopBand.Level)
            c = f'{name}_{n if n else f"{i:02d}"}'; sf.write(f'{OUT}/{c}.wav', y, SR, 'PCM_16'); e['clips'].append(c); e['notes'].append(n); e['gains'].append(round(g, 3))
        by[name] = e; print(f"{name:8s} {len(e['clips']):2d} files, gain {min(e['gains']):.2f}..{max(e['gains']):.2f}")
    man['sounds'] = [by[n] for n in list(NOTES) + list(PLAIN) if n in by]; json.dump(man, open(OUT + '/sounds.json', 'w'), indent=1)
    if not only:
        keep = {c for s in man['sounds'] for c in s['clips']}
        for f in glob.glob(OUT + '/*.wav'):
            if os.path.basename(f)[:-4] not in keep: os.remove(f)
        os.makedirs(HERE + '/kenney', exist_ok=True)
        for f in sorted(used): shutil.copy(f'{kit.RAW}/{kit.pack(f)}/Audio/{f}.ogg', HERE + '/kenney/')
        json.dump(sorted(used), open(HERE + '/kenney/used.json', 'w'))
