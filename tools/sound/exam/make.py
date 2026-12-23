# Level 11 sound effects: an exam room where nothing is louder than the clock. Pencils, paper, a wall clock, an old air conditioner, and outside the window cicadas, rain or crickets
# depending on the hour. Oddities whisper: each has a clue you may hear once you are close, never one you need. Cut and woven from Kenney's CC0 recordings; the only notes are the
# answer, the bell and the closing phrase, on E G A B D, the E minor pentatonic (the level's music, ExamLoop.ogg, is in E minor). There are no insects or water among the recordings: cicadas are hundreds
# of tiny metal clicks a second, crickets are glass ticks in groups, rain is thousands of small taps over cloth.
#   python tools/sound/exam/make.py [name ...]
import os, sys
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from weave import *
W = 'impactWood_'; S = 'impactSoft_'; C = 'footstep_concrete_00'; G = 'impactGlass_light_00'; ST = 1 / 1

# ---------------------------------------------------------------- the room
add('tick', [[cut(a, 0, .05, rate=r, lo=500, hi=8200, env=(.001, .012, .037, 1.8)), cut(f'{W}light_00{w}', -9, .06, rate=1.4, lo=260, hi=4200)] for a, r, w in (('metalLatch', 1.30, 0), ('metalLatch', 1.18, 1), ('metalLatch', 1.24, 2), ('metalLatch', 1.08, 3))], -31, hp=250, pitch=.004, gain=.4, gap=.05, voices=2)
PEN = [('card-slide-1', 0), ('card-slide-4', 0), ('card-shove-2', -2), ('cloth4', -3)]
def strokes(q, n, seconds):                                                        # a word written with a pencil: a few quick strokes on paper with a desk under it
    R = np.random.default_rng(q); pts = [(0, 0)]; t = .015
    for k in range(n): L = R.uniform(.035, .085); pts += [(t, .02), (t + L * .3, R.uniform(.6, 1)), (t + L, .05)]; t += L + R.uniform(.012, .05)
    return pts + [(seconds, 0)]
woven('scratch', [shot(PEN, T, 150, 1100, 7800, -34, strokes(q, n, T), seed=q, size=(.008, .02), pitch=(1.15, 1.7), also=[(f'{W}light_00{q % 5}', .01, -19, 1.2, 1200)]) for q, n, T in ((1, 3, .36), (2, 4, .44), (3, 2, .28), (4, 5, .52), (5, 3, .33), (6, 4, .40))], pitch=.04, gain=1.5, gap=.12, voices=3, loop=False)
add('page', [[cut(f, 0, L, lo=260, hi=6400, env=(.01, L * .4, L * .55, 1.5)), cut(f'card-slide-{k}', -9, .20, lo=300, hi=4600, at=.05)] for f, L, k in (('bookFlip1', .34, 2), ('bookFlip2', .30, 5), ('bookFlip3', .36, 6), ('cards-pack-take-out-2', .30, 7))], -31, room=(.10, .7), hp=180, pitch=.05, gap=.3, voices=2)
add('seat', [[cut(f'creak{k}', 0, L, rate=r, lo=220, hi=2600, env=(.03, L * .4, L * .55, 1.6)), cut(f'{W}medium_00{w}', -9, .16, hi=900, at=L * .7)] for k, L, r, w in ((1, .42, .9, 0), (2, .36, 1.1, 2), (3, .30, 1.0, 4))], -34, room=(.14, .8), hp=140, pitch=.05, gap=1, voices=1)
add('step', [[cut(f'{C}{k}', 0, .16, lo=80, hi=4200, env=(.002, .05, .10, 1.8)), cut(f'{S}medium_00{k}', -7, .12, hi=260)] for k in (0, 1, 2, 3, 4)] + [[cut(f'{C}{k}', 0, .15, rate=.94, lo=80, hi=3800, env=(.002, .05, .10, 1.8)), cut(f'{S}medium_00{k}', -7, .12, hi=240)] for k in (1, 3)], -30, room=(.10, .7), hp=65, pitch=.04, gap=.15)
HUM = [('cloth1', 0), ('cloth3', 0), ('beltHandle1', -4)]
def motor(z): t = np.arange(len(z)) / SR; return z * (1 + .05 * np.sin(2 * np.pi * .5 * t)) + .020 * np.sin(2 * np.pi * 98 * t) + .010 * np.sin(2 * np.pi * 196 * t) * (1 + .3 * np.sin(2 * np.pi * .25 * t))
woven('air', weave(HUM, 8.0, 60, 90, 1300, -40, 11, size=(.2, .45), pitch=(.45, .75), extra=motor, flat=.5), bus='Ambience')

# ---------------------------------------------------------------- outside, by the hour
CK = [('metalClick', 0), ('metalLatch', 0), ('switch12', -1), ('switch7', -2)]
def choir(z): t = np.arange(len(z)) / SR; T = len(z) / SR; swell = .42 + .58 * np.clip(np.sin(2 * np.pi * 2 * t / T - .6), 0, 1) ** .8; return z * swell * (.75 + .25 * np.sin(2 * np.pi * 12 * t))
woven('cicada', weave(CK, 10.0, 210, 2600, 6800, -41, 21, size=(.004, .010), pitch=(.95, 1.25), even=.7, extra=choir), bus='Ambience')
def chirps(seconds, seed):
    """four crickets, each with its own pulse and its own place in the bar, made of short glass ticks"""
    def make(path):
        n = int(seconds * SR); y = np.zeros(n); R = np.random.default_rng(seed)
        for f, base, beat, off, g in (('impactGlass_light_000', 4100, .92, 0, 1), ('impactGlass_light_002', 4650, 1.25, .4, .5), ('impactGlass_medium_001', 3700, 1.6, .9, .32), ('impactGlass_light_003', 5100, 2.0, 1.3, .22)):
            kit.used.add(f); d = raw(f)[int(on(f) * SR):][:int(.12 * SR)]; F = np.fft.rfftfreq(len(d) * 4, 1 / SR); m = F[np.abs(np.fft.rfft(d, len(d) * 4)).argmax()]; k = round(seconds / beat)
            q = base / max(m, 300); c = np.interp(np.arange(0, len(d) - 1, q), np.arange(len(d)), d); L = int(.017 * SR); c = np.resize(c, L) if len(c) < L else c[:L]; c = c / np.abs(c).max() * np.hanning(L)
            tone = np.sin(2 * np.pi * base * np.arange(L) / SR) * np.hanning(L); c = .55 * c + .45 * tone
            for j in range(k):
                t0 = (off + j * seconds / k + R.uniform(-.02, .02)) % seconds
                for p in range(4): i = (np.arange(L) + int((t0 + p * .031) * SR)) % n; y[i] += c * g * (.6, .85, 1, .8)[p] * R.uniform(.85, 1)
        y = band(y, 2800, 6400, True); y = y / np.sqrt((y ** 2).mean()) * 10 ** (-41 / 20) * .55; sf.write(path, np.clip(y, -.9, .9), SR, 'PCM_16'); print(os.path.basename(path), 'peak', round(float(np.abs(y).max()), 3))
    make.grains = ['impactGlass_light_000', 'impactGlass_light_002', 'impactGlass_medium_001', 'impactGlass_light_003']; return make
woven('cricket', chirps(9.0, 5), bus='Ambience')
DROP = [('chip-lay-1', 0), ('chip-lay-2', 0), ('die-throw-1', -2), ('die-throw-3', -2), ('card-place-2', 0), ('card-place-4', 0)]
def shower(z): low = band(strew([('cloth2', 0), ('cloth4', 0)], len(z) / SR, 60, 8, (.2, .45), (.6, .95), True, 0, 1, 1), 250, 2600, True); low *= np.sqrt((z ** 2).mean()) / np.sqrt((low ** 2).mean()); return z * .55 + low * .75
woven('rain', weave(DROP, 9.0, 520, 700, 8200, -35, 31, size=(.006, .02), pitch=(1.0, 1.9), extra=shower), bus='Ambience')
RUMB = [('impactSoft_heavy_001', 0), ('impactSoft_heavy_003', 0), ('doorClose_2', -3), ('impactPlate_heavy_002', -9)]
woven('thunder', [shot(RUMB, 3.4, [(0, 22), (.8, 30), (3.4, 10)], 38, 420, -31, [(0, 0), (.25, .7), (.7, 1), (1.3, .5), (1.8, .7), (3.4, 0)], seed=q, size=(.15, .4), pitch=(.32, .55), room=(.25, 1.0)) for q in (1, 2)], bus='Ambience', gap=3, loop=False)

# ---------------------------------------------------------------- handing in, leaving, opening your eyes again
add('submit', [[cut(f'card-slide-{k}', 0, .30, lo=280, hi=6200, env=(.01, .14, .14, 1.4)), cut(f'bookPlace{b}', -1, .20, hi=2200, at=.26), cut(f'{S}medium_00{b}', -6, .16, hi=300, at=.265), cut(f'card-place-{b}', -6, .10, lo=400, hi=4600, at=.26)] for k, b in ((3, 1), (7, 2))], -24, room=(.10, .6), hp=80, pitch=.02, gap=.4, voices=1)
add('door', [[cut('metalLatch', -3, .10, hi=4800), cut(f'doorOpen_{k}', 0, .62, hi=3400, at=.05), cut(f'creak{c}', -10, .40, rate=.85, lo=220, hi=2400, at=.12)] for k, c in ((1, 2), (2, 1))], -24, room=(.12, .7), hp=70, pitch=.02, gap=.3, voices=2)
add('blink', [[cut(f'cloth{k}', 0, .22, skip=s, lo=120, hi=1900, env=(.05, .06, .11, 1.5))] for k, s in ((1, .05), (2, .03), (4, .02))], -34, hp=100, pitch=.05, gap=.1, voices=2)
add('right', [[dict(x, at=[round(x.get('at', [0])[0] + t, 3)]) for n, t, g in ((a, .10, 0), (b, .21, 1)) for x in chime(n, 0, g, -9, .5, 2300, t < .15, 3800)] + [cut('bookPlace1', -11, .12, hi=2200)] for a, b in (('D5', 'G5'), ('B4', 'E5'))], -26, room=(.14, .8), hp=130, pitch=0, gap=.4, voices=1)
add('wrong', [[cut(f'{W}medium_002', -3, .20, hi=1400), cut('bookClose', -5, .16, hi=2200)] + [x for n, t in (('D5', .08), ('B4', .24), ('G4', .44)) for x in chime(n, t, -3, -7, .55, 1700, t < .1, 2600)]], -24, room=(.16, .9), hp=90, pitch=0, gap=.6, voices=1)
woven('rewind', shot([('bookFlip1', 0), ('bookFlip2', 0), ('bookFlip3', 0), ('card-shuffle', -3)], .95, [(0, 9), (.5, 30), (.95, 12)], 300, 5600, -27, [(0, .3), (.2, .8), (.6, 1), (.95, .1)], seed=4, size=(.04, .08), pitch=(.9, 1.2), even=.8, warp=[(0, .8), (.6, 1.35), (.95, .9)], room=(.10, .6)), gap=.6, loop=False)
CH = [('card-shove-1', 0), ('card-shove-3', 0), ('card-slide-8', 0)]
woven('circle', shot(CH, .62, 170, 900, 6800, -27, [(0, 0), (.04, .8), (.18, .55), (.32, 1), (.48, .6), (.60, .9), (.62, 0)], seed=7, size=(.012, .03), pitch=(1.0, 1.5), also=[(f'{W}light_001', 0, -9, 1.1, 2200)], room=(.10, .6)), gap=.5, loop=False)

# ---------------------------------------------------------------- the clues, all of them faint
add('zap', [[cut('switch12', 0, .06, hi=2600), cut('metalClick', -4, .06, hi=2200, at=.03), cut('switch7', -5, .05, hi=2400, at=.075), cut('impactPlate_light_002', -14, .16, lo=500, hi=3600)], [cut('switch7', 0, .06, hi=2600), cut('switch12', -4, .06, hi=2200, at=.05), cut('metalClick', -6, .05, hi=2400, at=.10), cut('impactPlate_light_004', -14, .16, lo=500, hi=3600)]], -31, hp=250, pitch=.05, gap=.3, voices=1)
add('flicker', [[cut('switch12', 0, .06, hi=5200), cut('impactPlate_light_001', -9, .18, lo=300, hi=2600, at=.01), cut(f'{C}{k}', -3, .20, hi=5200, at=.12), cut(f'{C}{(k + 1) % 5}', -4, .20, hi=5200, at=.30), cut('cloth2', -12, .40, lo=300, hi=5200, at=.08)] for k in (0, 2)], -29, room=(.12, .7), hp=90, pitch=.03, gap=.4, voices=1)
add('prof', [[cut(f'{C}{k}', 0, .20, hi=5600), cut(f'{W}light_00{k}', -9, .12, hi=3200), cut(f'{C}{(k + 2) % 5}', -2, .20, hi=5600, at=.21), cut(f'cloth{1 + k}', -10, .42, lo=300, hi=5600)] for k in (0, 1, 3)], -30, room=(.12, .7), hp=80, pitch=.04, gap=.4, voices=1)
add('flutter', [[cut(f, 0, .26, lo=320, hi=5600, env=(.01, .10, .15, 1.5)), cut(g, -5, .20, lo=300, hi=4200, at=.09)] for f, g in (('card-fan-1', 'bookFlip2'), ('card-fan-2', 'bookFlip1'), ('bookFlip3', 'card-slide-4'), ('bookFlip1', 'card-fan-2'))], -30, room=(.10, .6), hp=200, pitch=.06, gap=.15)
add('creak', [[cut(f'creak{k}', 0, .5, rate=r, lo=170, hi=2100, env=(.05, .2, .24, 1.5))] for k, r in ((1, .8), (2, .72), (3, .7))], -33, room=(.18, 1), hp=120, pitch=.05, gap=.8, voices=1)
add('chalk', [[cut(f'{W}light_00{k}', -5, .07, rate=1.4, lo=500, hi=8600), cut(f'card-slide-{c}', 0, .19, lo=450, hi=9000, env=(.004, .08, .10, 1.4), at=.02)] for k, c in ((0, 1), (1, 2), (2, 5), (3, 6), (4, 8))], -30, room=(.08, .5), hp=300, pitch=.05, gap=.2)
add('lick', [[cut('cloth3', 0, .26, rate=.8, lo=150, hi=1700, env=(.04, .10, .12, 1.5)), cut('dropLeather', -9, .12, rate=1.3, hi=1500, at=.20)], [cut('cloth1', 0, .28, rate=.75, lo=150, hi=1700, env=(.04, .11, .12, 1.5)), cut('handleSmallLeather', -9, .14, rate=1.2, hi=1500, at=.20)]], -33, room=(.12, .6), hp=110, pitch=.05, gap=.8, voices=1)
add('paw', [[cut(f'{S}heavy_00{k}', 0, .45, rate=.62, hi=190), cut(f'footstep_grass_00{k}', -9, .22, rate=.7, hi=1500)] for k in (0, 1, 3)], -29, room=(.18, .9), hp=38, pitch=.05, gap=.5, voices=2)
add('snicker', [[cut(f'card-place-{1 + i % 4}', -i, .06, rate=r + .06 * i, lo=350, hi=3200, at=t) for i, t in enumerate((0, .085, .17, .29, .36, .43))] + [cut('cloth2', -11, .4, lo=200, hi=1600)] for r in (.85, 1.0)], -33, room=(.20, 1), hp=200, pitch=.03, gap=1.5, voices=1)
add('snore', [[cut('creak1', -4, .6, rate=.42, lo=90, hi=620, env=(.16, .2, .24, 1.4)), cut('cloth1', 0, .7, rate=.6, lo=120, hi=800, env=(.2, .25, .25, 1.4)), cut('cloth3', -3, .7, rate=.8, lo=400, hi=2200, env=(.2, .2, .3, 1.4), at=.85)], [cut('creak2', -4, .6, rate=.40, lo=90, hi=620, env=(.16, .2, .24, 1.4)), cut('cloth2', 0, .7, rate=.6, lo=120, hi=800, env=(.2, .25, .25, 1.4)), cut('cloth4', -3, .7, rate=.8, lo=400, hi=2200, env=(.2, .2, .3, 1.4), at=.85)]], -34, room=(.14, .7), hp=80, pitch=.03, gap=2, voices=1)
def bub(ts, fs, g=0): return [dict(wave='sine', freq=[[0, f], [.05, f * 1.5], [.075, f * 1.9]], at=[round(t, 3)], gain_db=g - (i % 3) * 2, env=dict(attack=.006, hold=.02, release=.05, curve=2)) for i, (t, f) in enumerate(zip(ts, fs))]
add('bubble', [bub(ts, fs) + [cut(f'cloth{k}', -9, .4, rate=.6, hi=900, env=(.05, .15, .2, 1.5))] for ts, fs, k in (((0, .09, .15, .27), (330, 420, 380, 520), 1), ((0, .06, .19), (260, 340, 460), 2), ((0, .11, .17, .22, .34), (300, 370, 450, 410, 560), 4))], -31, room=(.22, 1), hp=140, pitch=.08, gap=.4, voices=2)
woven('under', weave([('cloth1', 0), ('cloth2', 0), ('impactSoft_heavy_002', -4)], 8.0, 26, 50, 420, -37, 41, size=(.3, .5), pitch=(.32, .55), level=[(0, .7), (2.5, 1), (5, .6), (8, .7)]), bus='Ambience')

# ---------------------------------------------------------------- the corridor and the last bell
add('broom', [[cut(f'{W}medium_00{k}', -i * 1.5, .22, hi=2600, rate=1 + .07 * i, at=t) for i, (k, t) in enumerate(((0, .10), (2, .24), (3, .33), (1, .52), (4, .60)))] + [cut('metalPot2', -7, .5, hi=3000, at=.70), cut('cloth4', -8, .4, hi=2400)]], -25, room=(.12, .7), hp=80, pitch=.02, gap=.5, voices=1)
add('brick', [[cut('impactMining_001', 0, .30, hi=2200), cut(f'{S}heavy_002', -2, .26, hi=260), cut('footstep_concrete_004', -5, .16, hi=3200, at=.01)]], -24, room=(.10, .6), hp=55, pitch=.02, gap=.5, voices=1)
woven('pages', shot([('bookFlip1', 0), ('bookFlip2', 0), ('card-fan-1', 0), ('card-slide-5', -2)], 1.3, [(0, 10), (.3, 34), (1.3, 6)], 260, 6000, -27, [(0, .3), (.25, 1), (.7, .6), (1.3, .05)], seed=9, size=(.05, .14), pitch=(.8, 1.2), room=(.12, .7), also=[('bookPlace2', .22, -4, .9, 1800)]), gap=.6, loop=False)
add('plane', [[cut(f'card-slide-{k}', 0, .42, rate=.85, lo=300, hi=4200, env=(.10, .12, .20, 1.5)), cut('cloth2', -6, .4, lo=300, hi=2600, env=(.10, .12, .18, 1.5))] for k in (2, 4, 6)], -33, hp=200, pitch=.08, gap=.08, voices=4)
CLAP = [(f'card-place-{k}', 0) for k in (1, 2, 3, 4)] + [(f'{S}medium_00{k}', -4) for k in (0, 2, 4)]
woven('cheer', shot(CLAP, 3.4, [(0, 14), (.4, 46), (2.2, 40), (3.4, 9)], 260, 5200, -22, [(0, .5), (.4, 1), (2.2, .9), (3.4, .08)], seed=13, size=(.03, .06), pitch=(.85, 1.25), room=(.18, .9), also=[('bookFlip1', .1, -10, 1, 5000), ('bookFlip3', .5, -10, 1.1, 5000), ('creak2', .25, -14, .9, 2200)]), gap=1, loop=False)
BELL = ['impactBell_heavy_002', 'impactBell_heavy_003']
def toll(n, t, g=0): return [cut('impactBell_heavy_002', g, 1.7, rate=round(2 ** ((midi(n) - 57.47) / 12), 5), lo=120, hi=3000, at=t, env=(.002, .5, 1.2, 1.9))] + mallet(n, t, g - 12, 1.2, 1800)
TUNE = (('B4', 0), ('G4', .62), ('A4', 1.24), ('D4', 1.86), ('D4', 3.1), ('A4', 3.72), ('B4', 4.34), ('G4', 4.96))                                    # the school bell everybody knows, in the key of the level
add('bell', [[x for i, (n, t) in enumerate(TUNE) for x in toll(n, t, 0 if i % 4 == 3 else -1.5)]], -20, room=(.20, 1), hp=90, pitch=0, gap=2, voices=1)

# ---------------------------------------------------------------- the power cut, the disguises, the mirror, the slips and the stamps
add('power', [[cut('switch12', 0, .08, rate=.7, hi=3600), cut('impactPlate_heavy_001', -5, .5, rate=.7, lo=60, hi=1500, at=.02), cut(f'{S}heavy_001', -3, .5, rate=.6, hi=220, at=.03), cut('creak2', -12, .7, rate=.5, lo=90, hi=700, at=.12, env=(.02, .2, .45, 1.6))]], -25, room=(.24, 1.1), hp=45, pitch=.02, gap=1, voices=1)
woven('strike', [shot(RUMB + [('impactMining_002', -3)], 2.6, [(0, 60), (.18, 44), (.7, 26), (2.6, 8)], 45, 1500, -27, [(0, .1), (.05, 1), (.3, .55), (.7, .75), (1.5, .35), (2.6, 0)], seed=q, size=(.06, .26), pitch=(.40, .80), room=(.24, 1.1)) for q in (5, 6, 8)], bus='Ambience', gap=1.5, loop=False)
woven('poof', shot([('cloth1', 0), ('cloth3', 0), ('cloth4', 0), ('card-fan-1', -5)], .75, [(0, 60), (.12, 40), (.75, 8)], 180, 5200, -26, [(0, .2), (.04, 1), (.18, .6), (.75, 0)], seed=17, size=(.03, .10), pitch=(.7, 1.2), room=(.14, .8), also=[(f'{S}medium_002', 0, -5, .8, 700)]), gap=.4, loop=False)
add('slip', [[cut('card-slide-2', 0, .32, lo=280, hi=6800, env=(.02, .14, .16, 1.5)), cut('bookFlip2', -6, .28, lo=300, hi=5200, at=.10), cut('card-place-2', -7, .10, hi=3600, at=.36)]], -28, room=(.12, .7), hp=160, pitch=.03, gap=.5, voices=1)
add('stamp', [[cut('bookPlace2', 0, .16, hi=2600), cut(f'{S}heavy_000', -3, .18, hi=300), cut('impactPlank_medium_001', -5, .12, hi=2400), cut('card-place-3', -10, .10, lo=600, hi=5200, at=.09)]], -26, room=(.08, .5), hp=70, pitch=.02, gap=.3, voices=1)
add('glass', [[x for n, t, g in ((a, 0, 0), (b, .10, -1)) for x in chime(n, t, g, -10, .6, 3000, t < .05, 4200)] + [cut('impactGlass_light_001', -14, .18, lo=1200, hi=6400)] for a, b in (('G5', 'B5'), ('A5', 'D6'))], -28, room=(.20, 1), hp=200, pitch=0, gap=.4, voices=1)

SAYS = dict(power='停電', strike='閃電落在遠處', poof='偽裝散成紫煙', slip='撿到紫色字條', stamp='圖鑑蓋章、點名表寫上名字', glass='指出鏡子裡不一樣的東西', tick='牆上的時鐘', scratch='同學寫字', page='翻考卷', seat='椅子吱嘎', step='走在磨石子地', air='冷氣（循環）', cicada='窗外的蟬（循環）', cricket='入夜的蟲（循環）', rain='窗外下雨（循環）', thunder='遠遠的悶雷', submit='考卷放進交卷箱', door='後門、走廊的門', blink='眨眼', right='判斷正確',
            wrong='判斷錯誤', rewind='倒回第 1 節：考卷往回翻', circle='粉筆圈出漏看的東西', zap='日光燈閃洋紅色', flicker='燈一閃，教授走近', prof='教授趁你沒看時走近', flutter='考卷在空中飛', creak='課桌飄著', chalk='粉筆自己寫字', lick='冷氣舔舌頭', paw='巨貓的腳步', snicker='紫色同學偷笑', snore='安全門小人打呼', bubble='窗外冒泡',
            under='窗外的海（循環）', broom='掃具倒下來', brick='撞到牆', pages='整屋子的考卷', plane='紙飛機', cheer='全班鼓掌', bell='下課鐘')
if __name__ == '__main__': finish(__file__, 'Exam', SAYS)
