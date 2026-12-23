# Level 12 sound effects. The sound is the game here: you sit still in the dark and turn to whatever you heard, so every side of the room is one material and nothing else uses it.
#   door      hard shoes on a stone corridor, a metal handle, a heavy hinge
#   window    glass: three knocks on the pane, a rubbed squeak, the aluminium door on its rail, wind made of cloth
#   wardrobe  a row of wooden and wire hangers clacking together, a small dry hinge
#   bunk      slats: slow deep creaks and scraps of paper
#   the cat   one tiny pure bell, two notes going up, and a meow. No ghost has a pure note
# Creepy but never sharp: nothing is louder above 4 kHz than below it, the scares are low. Cut and woven from Kenney's CC0 recordings. The rules' own notes are D minor (the level's music,
# DormNight.ogg), turning to F major when the sun comes up. There are no insects, birds, breath or cats among the recordings: see exam/make.py for the crickets, moving/make.py for the cat.
#   python tools/sound/dorm/make.py [name ...]     then python tools/sound/dorm/check.py
import os, sys
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from weave import *
W = 'impactWood_'; S = 'impactSoft_'; C = 'footstep_concrete_00'; HALL = (.20, 1.0); hz = lambda n: 440 * 2 ** ((midi(n) - 69) / 12)

# ---------------------------------------------------------------- the door, on your left
add('step', [[cut(f'{C}{k}', 0, .24, rate=.92, lo=60, hi=7500, env=(.001, .10, .14, 1.4)), cut(f'{W}medium_00{w}', -8, .20, rate=.85, hi=3600), cut(f'{S}medium_00{k}', -7, .16, hi=500)] for k, w in ((0, 1), (1, 2), (2, 0), (3, 3), (4, 4))], -23, room=HALL, hp=50, pitch=.02, gain=.6, gap=.1, voices=3)
add('knob', [[cut('metalLatch', 0, .11, rate=.82, hi=4000), cut('metalClick', -5, .10, rate=.75, hi=3400, at=.085), cut('metalLatch', -3, .12, rate=.72, hi=3400, at=.18), cut(f'{W}light_00{k}', -7, .14, hi=1300, at=.185)] for k in (0, 2)], -22, room=(.12, .7), hp=110, pitch=.02, gap=.1, voices=2)
add('creak', [[cut('creak1', 0, .80, rate=.66, lo=90, hi=2100, env=(.03, .40, .36, 1.3)), cut('doorOpen_1', -5, .5, rate=.8, hi=1500), cut('metalLatch', -8, .09, hi=3200)], [cut('creak2', 0, .80, rate=.62, lo=90, hi=2100, env=(.03, .40, .36, 1.3)), cut('doorOpen_2', -5, .5, rate=.8, hi=1500), cut('metalLatch', -8, .09, hi=3200)]], -22, room=(.16, .9), hp=60, pitch=.02, gap=.2, voices=1)
add('slam', [[snap('doorClose_2', 0, .5, hi=2800), snap(f'{W}heavy_001', -2, .34, hi=1500), snap(f'{S}heavy_002', 0, .34, hi=170), cut('metalLatch', -9, .10, hi=3400, at=.05)]], -18, room=(.22, 1.2), hp=40, pitch=.02, gap=.2, voices=1)
# ---------------------------------------------------------------- the balcony window, in front
AIR = [('cloth1', 0), ('cloth3', 0), ('cloth2', -2)]
woven('wind', [shot(AIR, 1.8, 34, 130, 1500, -26, [(0, .30), (.12, .55), (.6, .9), (.9, 1), (1.3, .6), (1.8, 0)], seed=q, size=(.22, .45), pitch=(.5, .85), warp=[(0, .8), (.9, 1.25), (1.8, .75)]) for q in (3, 5)], bus='Effects', gap=.3, loop=False)
add('knock', [[cut(f'impactGlass_medium_00{g}', 0, .22, rate=r, lo=180, hi=7000, env=(.001, .05, .17, 1.9)), cut(f'{W}light_00{k}', -4, .14, hi=5200)] for g, r, k in ((0, .70, 1), (1, .72, 3), (2, .66, 0), (4, .70, 2))], -21, room=(.12, .6), hp=140, pitch=.012, gap=.05, voices=3)
add('squeak', [[cut(f'creak{k}', 0, .42, rate=r, lo=420, hi=2600, env=(.03, .16, .22, 1.5)), cut('impactGlass_light_002', -14, .20, rate=.7, hi=2400), cut('cloth4', -8, .4, lo=300, hi=1800)] for k, r in ((3, 1.55), (1, 1.70))], -27, room=(.10, .5), hp=250, pitch=.03, gap=.2, voices=1)
RAIL = [('metalLatch', -3), ('dice-shake-2', -4), ('card-shove-2', 0), ('drawKnife2', -9)]
woven('slide', [shot(RAIL, .82, [(0, 36), (.6, 62), (.82, 30)], 160, 3200, -22, [(0, .6), (.1, .8), (.6, 1), (.72, .5), (.82, 0)], seed=q, size=(.02, .06), pitch=(.6, .9), also=[('impactPlate_light_001', .66, -9, .7, 2200), (f'{S}medium_001', .66, -5, .9, 400)]) for q in (2, 6)], gap=.3, loop=False)
# ---------------------------------------------------------------- the wardrobe, on your right. dull and rattling, nothing like the clear little bell of the cat
def rattle(ts, g=0, r=1.): return [cut(('impactTin_medium_002', 'metalPot1', 'impactMetal_light_001', 'metalPot3', 'impactMetal_light_003')[i % 5], g - 3 - (i % 3) * 2, .16, rate=round(r * (.86 + .07 * (i % 3)), 3), lo=420, hi=2500, at=t, env=(.001, .03, .12, 2.2)) for i, t in enumerate(ts)] + [cut(f'{W}light_00{i % 5}', g - i % 2 * 2, .10, rate=1.15, hi=2400, at=round(t + .012, 3)) for i, t in enumerate(ts)]
add('jingle', [rattle((0, .07, .16, .27, .40, .47)), rattle((0, .06, .19, .25, .37, .50), 0, .94)], -22, room=(.08, .4), hp=200, pitch=.02, gap=.2, voices=2)
add('wardrobe', [[cut(f'creak{k}', 0, .5, rate=r, lo=230, hi=2500, env=(.012, .22, .24, 1.4)), cut(f'{W}light_00{w}', -3, .14, hi=1900), cut('beltHandle1', -10, .3, hi=1700, at=.1)] for k, r, w in ((3, 1.02, 1), (2, 1.16, 4))], -23, room=(.08, .4), hp=140, pitch=.03, gap=.2, voices=2)
# ---------------------------------------------------------------- the bunk above and behind
add('groan', [[cut(f'creak{k}', 0, 1.15, rate=r, lo=55, hi=950, env=(.015, .55, .58, 1.3)), cut(f'{W}heavy_00{w}', -9, .4, rate=.55, hi=300), cut(f'{W}medium_00{w}', -13, .2, rate=.6, hi=700, at=.62)] for k, r, w in ((1, .40, 0), (2, .37, 2), (3, .42, 3))], -21, room=(.12, .7), hp=45, pitch=.02, gap=.2, voices=2)
PAP = [('cards-pack-open-1', -1), ('card-slide-7', 0), ('bookFlip3', 0), ('cards-pack-take-out-2', -1)]
woven('rustle', [shot(PAP, .70, 46, 300, 4200, -24, [(0, .8), (.06, 1), (.2, .3), (.3, .95), (.45, .35), (.55, .7), (.70, 0)], seed=q, size=(.02, .06), pitch=(.7, 1.1)) for q in (4, 7, 9)], gap=.2, voices=2, loop=False)
# ---------------------------------------------------------------- the campus cat: a clear bell and a voice
add('bell', [[x for n, t, g in (('A5', 0, 0), ('D6', .16, -2)) for x in [cut('impactGlass_medium_000', g, .5, rate=round(2 ** ((midi(n) - 81.42) / 12), 4), lo=600, hi=5200, at=t, env=(.001, .06, .42, 2)), dict(wave='sine', freq=hz(n), at=[t], gain_db=g - 7, partials=[[1, 0, 1], [2.4, -20, .3]], env=dict(attack=.002, hold=.02, release=.45, curve=2.4))]]], -26, room=(.12, .7), hp=500, pitch=0, gap=.2, voices=1)
def meow(a, b, c, long): return dict(wave='saw', freq=[[0, hz(a)], [long * .3, hz(b)], [long, hz(c)]], gain_db=0, partials=[[1, 0, 1], [2, -8, .9]], env=dict(attack=.05, hold=long * .45, release=long * .5, curve=1.5), vibrato=dict(rate=6, depth=.15), filters=[dict(type='highpass', cutoff=380), dict(type='lowpass', cutoff=1500)])
add('meow', [[meow('F4', 'C5', 'A4', .48), cut('cloth2', -16, .5, rate=1.2, lo=500, hi=2600)], [meow('G4', 'D5', 'A4', .42), cut('cloth4', -16, .4, rate=1.2, lo=500, hi=2600)]], -25, room=(.14, .7), hp=250, pitch=.02, gap=.2, voices=1)
# ---------------------------------------------------------------- what paper ghosts say: breath through cloth, crumpled paper, never a scream
def breath(z, f0, f1, g):
    t = np.arange(len(z)) / SR; T = t[-1]; f = f0 + (f1 - f0) * t / T + 5 * np.sin(2 * np.pi * 5.5 * t); e = np.sin(np.pi * np.clip(t / T, 0, 1)) ** 1.2; return z + g * np.sin(2 * np.pi * np.cumsum(f) / SR) * e
def ghostly(seconds, lufs, f0, f1, level, seed, lo=160, hi=1700, g=.10):
    def make(path):
        import doctor
        z = soften(band(strew(AIR, seconds, 46, seed, (.12, .3), (.55, .95), False, 0, level, 1), lo, hi, False), .2); z = z / np.abs(z).max() * .5; z = breath(z, f0, f1, g); k = int(.05 * SR); z[-k:] *= np.linspace(1, 0, k); z[:300] *= np.linspace(0, 1, 300)
        z *= 10 ** ((lufs - doctor.loudness(list(z), SR)) / 20); sf.write(path, np.clip(z, -.85, .85), SR, 'PCM_16'); print(os.path.basename(path), 'peak', round(float(np.abs(z).max()), 2))
    make.grains = [f for f, _ in AIR]; return make
woven('hoot', [ghostly(1.0, -25, 175, 220, [(0, 0), (.25, .9), (.6, 1), (1, 0)], 2), ghostly(1.0, -25, 165, 208, [(0, 0), (.3, 1), (.6, .8), (1, 0)], 5)], gap=.1, loop=False)
CR = [('cards-pack-open-1', 0), ('cards-pack-open-2', 0), ('card-fan-1', -3)]
woven('eek', [shot(CR, .30, [(0, 110), (.3, 60)], 420, 4200, -24, [(0, 1), (.08, .7), (.2, .5), (.3, 0)], seed=q, size=(.012, .035), pitch=(.9, 1.4), warp=[(0, .9), (.3, 1.5)], also=[('creak3', 0, -7, 1.9, 2300)]) for q in (1, 2, 3)], gap=.1, voices=2, loop=False)
woven('whimper', [shot(CR + [('bookFlip2', 0)], .92, [(0, 34), (.4, 24), (.92, 10)], 260, 3400, -24, [(0, .8), (.12, 1), (.25, .4), (.36, .8), (.5, .3), (.62, .6), (.92, 0)], seed=q, size=(.03, .08), pitch=(.8, 1.2), warp=[(0, 1.25), (.92, .7)], also=[('creak2', .02, -8, 1.35, 1500), ('creak3', .34, -10, 1.15, 1300)]) for q in (6, 8)], gap=.1, voices=2, loop=False)
woven('windup', shot(AIR + [('card-shove-3', -2)], .70, [(0, 40), (.7, 150)], 110, 2600, -20, [(0, .08), (.3, .3), (.55, .75), (.66, 1), (.70, 0)], seed=4, size=(.03, .10), pitch=(.6, 1.0), warp=[(0, .7), (.7, 1.5)], also=[('impactSoft_heavy_001', 0, -14, .7, 180)], trim=True), gap=.1, voices=2, loop=False)
woven('boo', [snarl(.66, [(0, .9), (.10, 1), (.35, .6), (.66, 0)], -15.5, seed=q, rate=[(0, 34), (.66, 20)], warp=[(0, 1.25), (.66, .8)], hi=1700, lo=80, room=(.14, .8), also=[('cards-pack-open-2', 0, -2, .9, 3600), ('impactSoft_heavy_002', 0, 0, .9, 220), ('impactPlank_medium_002', 0, -6, .8, 1500)]) for q in (2, 5)], gap=.2, loop=False)
add('poof', [[cut(f'cloth{k}', 0, .34, lo=120, hi=2400, env=(.004, .10, .22, 1.7)), cut(f'{S}medium_00{k}', -4, .16, hi=320), cut('card-fan-2', -8, .3, lo=500, hi=4200, at=.05)] for k in (1, 2, 4)], -25, room=(.14, .7), hp=80, pitch=.04, gap=.1, voices=2)
# ---------------------------------------------------------------- the plastic torch
add('click', [[cut('switch12', 0, .05, rate=.8, lo=250, hi=2600), cut(f'{W}light_00{k}', -10, .06, hi=1600)] for k in (0, 2)], -29, hp=250, pitch=.03, gap=.05, voices=2)
add('flash', [[cut('switch7', 0, .06, hi=4200), snap(f'{S}heavy_001', 0, .24, hi=420), cut('impactGlass_light_001', -9, .5, rate=.8, lo=400, hi=2600), cut('card-shove-4', -6, .30, lo=400, hi=3800, env=(.004, .08, .2, 1.8))]], -20, room=(.14, .8), hp=60, pitch=.02, gap=.2, voices=1)
add('fizzle', [[cut(f, g, .05, rate=r, lo=300, hi=3600, at=t) for f, t, g, r in (('switch12', 0, 0, 1), ('metalClick', .06, -4, 1.2), ('switch7', .10, -3, .9), ('switch12', .19, -6, 1.1), ('metalClick', .31, -8, .9), ('switch7', .45, -11, .8))]], -28, hp=250, pitch=.03, gap=.2, voices=1)
add('beep', [[x for t in (0, .16) for x in mallet(hz('A4'), t, 0, .10, 2400) + [cut('switch7', -8, .04, hi=3000, at=t or .0)]]], -28, hp=200, pitch=0, gap=.4, voices=1)
# ---------------------------------------------------------------- the night's own voice
add('hurt', [[cut(f'{S}heavy_003', 0, .3, hi=200)] + [x for n, t in (('A4', .04), ('F4', .20), ('D4', .38)) for x in chime(n, t, -4, -6, .5, 1500, t < .1, 2200)]], -22, room=(.18, 1), hp=60, pitch=0, gap=.4, voices=1)
add('chord', [[x for i, n in enumerate(('D4', 'F4', 'A4', 'D5')) for x in chime(n, round(i * .12, 2), -2 - (i == 3) * -2, -5, .7 if i < 3 else 1.5, 1900, i == 0, 3000)] + chord((hz('D3'), hz('A3')), .36, -8)], -23, room=(.22, 1.2), hp=80, pitch=0, gap=.5, voices=1)
def ring(t0): return [cut('impactBell_heavy_000', -(i % 2) * 2, .16, rate=1.5, lo=400, hi=3400, at=round(t0 + i * .055, 3), env=(.001, .04, .11, 1.8)) for i in range(7)] + [cut('metalClick', -9, .04, hi=3000, at=round(t0 + i * .055, 3)) for i in range(0, 7, 2)]
add('alarm', [[x for t in (0, .6, 1.2, 1.8) for x in ring(t)]], -23, room=(.12, .7), hp=250, pitch=0, gap=.5, voices=1)
def tweet(t, a, b, g=0, long=.09): return dict(wave='sine', freq=[[0, a], [long * .5, b], [long, a * 1.05]], at=[t], gain_db=g, env=dict(attack=.012, hold=long * .35, release=long * .5, curve=1.6))
BIRD = [(0, 2300, 3000, 0), (.14, 2400, 3150, -2), (.28, 2300, 3000, -3), (.80, 1900, 2500, -7), (.93, 2000, 2600, -8), (1.35, 2350, 3050, -1), (1.48, 2450, 3200, -2), (1.61, 2350, 3000, -3), (1.74, 2250, 2850, -5), (2.2, 1900, 2450, -8)]
add('birds', [[tweet(*b) for b in BIRD] + [cut('cloth3', -20, .6, lo=300, hi=2200, env=(.1, .2, .3, 1.4))]], -31, room=(.30, 1.4), hp=600, pitch=0, gap=1, voices=1)
add('morning', [[x for i, n in enumerate(('F4', 'A4', 'C5', 'F5')) for x in chime(n, round(i * .30, 2), -2, -5, 1.0 if i < 3 else 2.0, 2300, i == 0, 3600)] + chord((hz('F3'), hz('C4'), hz('A4')), .9, -8) + chord((hz('F2'),), 0, -9)], -20, room=(.22, 1.2), hp=60, pitch=0, gap=1, voices=1)
# ---------------------------------------------------------------- beds: crickets over the balcony, the little fridge, your own heart
def chirps(seconds, seed):
    def make(path):
        n = int(seconds * SR); y = np.zeros(n); R = np.random.default_rng(seed)
        for f, base, beat, off, g in (('impactGlass_light_000', 3600, 1.15, 0, 1), ('impactGlass_light_002', 4150, 1.7, .5, .45), ('impactGlass_medium_001', 3250, 2.4, 1.1, .3)):
            kit.used.add(f); d = raw(f)[int(on(f) * SR):][:int(.12 * SR)]; F = np.fft.rfftfreq(len(d) * 4, 1 / SR); m = F[np.abs(np.fft.rfft(d, len(d) * 4)).argmax()]; k = round(seconds / beat); L = int(.02 * SR)
            c = np.interp(np.arange(0, len(d) - 1, base / max(m, 300)), np.arange(len(d)), d); c = np.resize(c, L) if len(c) < L else c[:L]; c = .5 * c / np.abs(c).max() * np.hanning(L) + .5 * np.sin(2 * np.pi * base * np.arange(L) / SR) * np.hanning(L)
            for j in range(k):
                t0 = (off + j * seconds / k + R.uniform(-.05, .05)) % seconds
                for q in range(3): i = (np.arange(L) + int((t0 + q * .036) * SR)) % n; y[i] += c * g * (.7, 1, .75)[q]
        y = band(y, 2400, 5200, True); y = y / np.sqrt((y ** 2).mean()) * 10 ** (-42 / 20) * .6; sf.write(path, np.clip(y, -.9, .9), SR, 'PCM_16'); print(os.path.basename(path), 'peak', round(float(np.abs(y).max()), 3))
    make.grains = ['impactGlass_light_000', 'impactGlass_light_002', 'impactGlass_medium_001']; return make
woven('crickets', chirps(11.5, 7), bus='Ambience')
def motor(z): t = np.arange(len(z)) / SR; return z + .034 * np.sin(2 * np.pi * 73.5 * t) + .012 * np.sin(2 * np.pi * 147 * t) * (1 + .4 * np.sin(2 * np.pi * .25 * t))
woven('fridge', weave([('cloth1', 0), ('beltHandle2', -5), ('impactPlate_light_000', -12)], 8.0, 50, 60, 620, -40, 13, size=(.2, .4), pitch=(.4, .7), extra=motor, flat=.5), bus='Ambience')
def thump(path):
    kit.used.add('impactSoft_heavy_003'); n = int(.9 * SR); y = np.zeros(n); d = raw('impactSoft_heavy_003')[int(on('impactSoft_heavy_003') * SR):]
    for t, g, r in ((0, 1, .72), (.24, .7, .80)): c = np.interp(np.arange(0, len(d) - 1, r), np.arange(len(d)), d)[:int(.22 * SR)]; c = c * (1 - np.linspace(0, 1, len(c))) ** 1.6; c = c / np.abs(c).max(); i = int(t * SR); y[i:i + len(c)] += c * g
    from scipy.signal import butter, sosfiltfilt
    y = sosfiltfilt(butter(2, 150, fs=SR, output='sos'), y); y[-400:] *= np.linspace(1, 0, 400); y *= .30 / np.abs(y).max(); sf.write(path, y, SR, 'PCM_16'); print('heart ok')
thump.grains = ['impactSoft_heavy_003']; woven('heart', thump, bus='Ambience')
SAYS = dict(step='門外走廊的皮鞋聲', knob='轉門把', creak='房門慢慢打開', slam='房門砰地關上', wind='陽台的風', knock='敲玻璃', squeak='玻璃被抹過', slide='落地窗拉開', jingle='衣櫃裡的衣架互相撞', wardrobe='衣櫃小門吱嘎', groan='上舖床板下沉', rustle='紙屑沙沙', bell='校貓的鈴鐺', meow='校貓叫', hoot='紙鬼露面的氣聲', eek='紙鬼被照到僵住', whimper='紙鬼嗚咽逃走', windup='紙鬼要撲上來',
            boo='紙鬼撲到臉上', poof='紙鬼散成紙屑', click='手電筒開關', flash='強光閃', fizzle='手電筒沒電', beep='電量剩兩成', hurt='少一顆膽量', chord='撐過一段', alarm='六點的鬧鐘', birds='早晨的鳥', morning='天亮了', crickets='陽台外的蟲（循環）', fridge='小冰箱（循環）', heart='心跳（循環）')
if __name__ == '__main__': finish(__file__, 'Dorm', SAYS)
