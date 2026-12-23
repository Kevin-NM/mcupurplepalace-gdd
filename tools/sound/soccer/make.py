# Level 04 sound effects: a campus football pitch. The ball is the main character: leather on a boot, on grass, on a post, in a net. The audience has no voices, it is woven from
# hundreds of small claps. Penguins are plush and flippers, the octopus king is wet leather, belts and a creaking hull. Everything you can touch is cut from Kenney's CC0 recordings;
# only the referee's whistle and the few notes are designed (D major pentatonic, the key of the level's music SoccerCup).
#   python tools/sound/soccer/make.py [name ...]
import os, sys
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from weave import *
D_ = 'D major pentatonic'; W = 'impactWood_'; S = 'impactSoft_'; M = 'impactMetal_'; PU = 'impactPunch_'; GR = 'footstep_grass_00'; F5 = 'F#5'
def rub(f, gain, length, rate=1., at=0., lo=220, hi=4200, skip=0.): return cut(f, gain, length, skip=skip, at=at, rate=rate, lo=lo, hi=hi, env=(.02, length * .4, length * .55, 1.6))
# ---------------------------------------------------------------- the boot and the ball: a thump of air, the slap of leather, grass torn a little
thump = lambda k, g=0, hi=2600, r=1.: snap(f'{PU}heavy_00{k}', g, .16, rate=r, lo=70, hi=hi, env=(.001, .04, .11, 2))
slap = lambda k, g=-4: snap(f'{PU}medium_00{k}', g, .09, lo=260, hi=8500, env=(.001, .02, .065, 2))
turf = lambda k, g=-9, at=.0: cut(f'{GR}{k % 5}', g, .16, lo=400, hi=11000, at=at)
add('kick', [[thump(k), slap(k), turf(k)] for k in range(5)], -23, hp=65, pitch=.04, gain=1.0, gap=.06)
add('kick_soft', [[thump(k, -2, 1100, 1.1), slap(k, -7), turf(k + 1, -11)] for k in (0, 2, 3, 4)], -26, hp=75, pitch=.05, gap=.06)
add('kick_fire', [[thump(k, 1, 2000, .82), slap(k, -2), snap(f'{S}heavy_00{k}', -1, .26, hi=420), rub('cloth1', -5, .42, .62, .02, 180, 3200), turf(k, -7)] for k in (0, 1, 3)], -22, room=(.06, .35), hp=48, pitch=.03, gap=.1)
add('kick_final', [[thump(1, 2, 2200, .72), slap(2, -1), snap(f'{S}heavy_003', 1, .40, hi=360), rub('cloth3', -4, .8, .5, .03, 140, 2600), rub('knifeSlice2', -12, .5, .5, .05, 500, 5000)]], -22, room=(.12, .8), hp=42, pitch=0, gap=1)
add('ready', [chime('A5', 0, -3, -9, .20, 3200, True, 5200)], -30, room=(.05, .3), hp=220, key=D_, bus='Interface', pitch=0, gain=0, gap=.2)
add('place', [[cut(f'footstep0{f}', -3, .11, rate=.9, lo=90, hi=5200), turf(k, -2)] for k, f in enumerate((0, 2, 5, 7))], -34, hp=90, pitch=.05, gap=.1, voices=1)
add('bounce', [[snap(f'{PU}medium_00{k}', 0, .13, rate=.95, lo=80, hi=5200), turf(k, -5)] for k in range(5)], -29, hp=75, pitch=.06, gain=1.4, gap=.06, voices=2)
add('step', [[cut(f'footstep0{f}', 0, .13, lo=120, hi=7000, env=(.002, .04, .085, 1.8)), cut(f'{GR}{k}', -3, .15, lo=300, hi=11000, env=(.002, .05, .09, 1.7))] for k, f in enumerate((1, 3, 4, 6, 8))], -34, hp=110, pitch=.07, gain=1.5, gap=.06, voices=2)
add('post', [[snap(f'impactBell_heavy_00{k}', -3, .70, rate=r, lo=260, hi=5200, env=(.001, .08, .60, 2.3)), snap(f'{M}medium_00{k}', -4, .22, hi=5000), thump(k, -5, 1300)] for k, r in ((0, 1.5), (1, 1.42), (3, 1.6))], -23, room=(.10, .7), hp=120, pitch=.02, gap=.15)
add('net', [[rub(('card-fan-1', 'card-fan-2')[k % 2], 0, .34, .95 + .08 * k, 0, 700, 6500, .05), rub(f'cloth{k + 1}', -3, .32, 1.1, .02, 260, 4200), rub('card-shuffle', -11, .28, 1.3, .08, 900, 7000)] for k in range(4)], -23, room=(.05, .3), hp=180, pitch=.04, gap=.1)
# ---------------------------------------------------------------- what stands in the way
add('block', [[snap(f'{S}heavy_00{k}', 0, .16, hi=900), snap(f'{PU}medium_00{k}', -4, .10, lo=120, hi=2400), rub(f'cloth{k % 4 + 1}', -8, .16, .8, .02, 200, 2600)] for k in range(4)], -25, hp=80, pitch=.05, gap=.08)
add('hop', [[rub(f'cloth{k + 1}', 0, .14, 1.4, 0, 300, 4200), cut(f'{GR}{k}', -5, .12, lo=300, hi=5000)] for k in range(4)], -34, hp=200, pitch=.06, gap=.12, voices=2)
add('cone', [[snap(f'impactGeneric_light_00{k}', 0, .14, rate=.8, lo=120, hi=3200), snap(f'impactPlank_medium_00{k}', -6, .18, rate=1.1, hi=2600), cut(f'{W}light_00{k}', -9, .10, hi=2400, at=.09), cut(f'{W}light_00{(k + 2) % 5}', -12, .10, hi=2400, at=.17)] for k in (0, 1, 3)], -25, hp=110, pitch=.05, gap=.1)
def pins(ts, g=-3): return [snap(f'{W}medium_00{i % 5}', g - .7 * i, .13, rate=1.05 + .05 * (i % 3), lo=160, hi=3400, at=round(t, 3)) for i, t in enumerate(ts)]
add('topple', [[thump(k, 0, 1800), snap(f'{S}heavy_00{k}', -3, .22, hi=600)] + pins((.02, .07, .10, .16, .24, .37)) for k in (0, 1, 3)], -24, room=(.07, .4), hp=70, pitch=.03, gap=.15)
add('shield', [[snap(f'impactGlass_medium_00{k}', -2, .34, lo=300, hi=7000, env=(.001, .08, .25, 1.9)), snap(f'impactPlate_medium_00{k}', -3, .20, lo=200, hi=4200), snap(f'impactTin_medium_00{k}', -9, .22, lo=300, hi=5200)] + chime(a, .02, -6, -8, .22, 2800, False) + chime(b, .10, -5, -7, .5, 3000, True) for k, a, b in ((0, 'A4', 'D5'), (1, 'B4', 'E5'), (3, 'D5', 'A5'))], -23, room=(.10, .6), hp=120, key=D_, pitch=0, gap=.12)
add('clang', [[snap(f'{M}heavy_00{k}', 0, .40, lo=160, hi=4600, env=(.001, .06, .33, 2.2)), thump(k, -6, 1100)] for k in (0, 1, 2)], -24, room=(.07, .4), hp=110, pitch=.04, gap=.12)
add('ring', [[rub('card-fan-2', -8, .2, 1.2, 0, 900, 7000)] + chime('D5', 0, -4, -8, .22, 3000, False) + chime(F5, .06, -4, -8, .22, 3000, False) + chime('A5', .12, -3, -8, .5, 3200, True, 5600)], -24, room=(.12, .6), hp=200, key=D_, pitch=0, gap=.3)
# ---------------------------------------------------------------- results
def phrase_(ns, step, last=.9): return [x for i, n in enumerate(ns) if n for x in chime(n, i * step, -2 if i < len(ns) - 1 else 0, -7, .35 if i < len(ns) - 1 else last, 2700, i == len(ns) - 1, 4800)]
add('goal', [phrase_(ns, .085, .6) + [tap(1, 0, -12)] for ns in (('A4', 'D5', F5), ('B4', 'E5', 'A5'), ('D5', F5, 'A5'))], -23, room=(.13, .7), hp=130, key=D_, pitch=0, gap=.3)
add('goal_big', [phrase_(('A4', 'D5', F5, 'A5', 'D6'), .080, 1.0) + chord(('D3', 'A3', 'F#4'), .30, -8) + [tap(0, .32, -10)]], -22, room=(.16, .9), hp=90, key=D_, pitch=0, gain=0, gap=.4)
add('miss', [[rub('cloth2', 0, .34, .7, 0, 160, 2000, .03)] + chime('E4', .0, -9, -5, .2, 1500, False, 2200) + chime('D4', .14, -8, -4, .32, 1300, True, 1900)], -28, room=(.08, .4), hp=110, key=D_, pitch=0, gap=.4, voices=1)
add('oh', [chime('A4', 0, -4, -4, .22, 1500, False, 2200) + chime('F#4', .14, -4, -4, .22, 1400, False, 2000) + chime('E4', .28, -3, -3, .5, 1200, True, 1800)], -26, room=(.12, .6), hp=110, key=D_, pitch=0, gap=.5, voices=1)
def pea(t, long, g=0, f=((1740, 0), (1960, -4))): return [dict(wave='sine', freq=q, at=[t], gain_db=g + r, vibrato=dict(rate=31, depth=.55), env=dict(attack=.012, hold=long * .72, release=long * .28, curve=1.6), filters=[dict(type='lowpass', cutoff=5200)]) for q, r in f] + [rub('cloth3', g - 9, long, 1.6, t, 1500, 6000)]
add('whistle', [pea(0, .11, -2) + pea(.17, .30)], -29, room=(.18, .9), hp=700, pitch=0, gain=0, gap=1, voices=1)
add('clear', [phrase_(('D5', 'D5', 'A4', 'B4', 'D5', 'E5', F5), .105, .9) + chord(('D3', 'A3', 'F#4'), .63, -7) + pea(0, .5, -16)], -21, room=(.15, .9), hp=90, key=D_, pitch=0, gain=0, gap=1)
add('over', [chime(F5, 0, 0, -4, .4, 1500, True, 2100) + chime('D5', .16, -1, -4, .4, 1400, True, 1900) + chime('A4', .32, -1, -3, .8, 1200, True, 1700) + [smp(f'{S}heavy_000', -6, hi=300, at=[.32])]], -24, room=(.14, .7), hp=90, key=D_, pitch=0, gain=0, gap=1)
CLAP = [('card-place-1', 0), ('card-place-2', 0), ('card-place-3', 0), ('card-place-4', 0), (f'{PU}medium_000', -4), (f'{PU}medium_002', -4), ('impactGeneric_light_001', -3), ('impactGeneric_light_003', -3)]
def drums(z):
    """two student drums keep time under the clapping: 136 beats a minute, like the music"""
    b = 60 / 136; n = len(z); y = z.copy()
    for i in range(int(round(n / SR / b * 2))):
        g = (.9, 0, .35, .5, .9, .35, .5, .5)[i % 8]
        if not g: continue
        kit.used.add('impactSoft_heavy_002'); d = raw('impactSoft_heavy_002')[int(on('impactSoft_heavy_002') * SR):][:int(.22 * SR)]; d = band(np.pad(d, (0, 2000)), 60, 520, False); d = d / np.abs(d).max() * g * np.abs(z).max() * .55; k = (np.arange(len(d)) + int(i * b / 2 * SR)) % n; np.add.at(y, k, d)
    return y
woven('crowd', weave(CLAP, 16 * 60 / 136, [(0, 60), (3.5, 100), (7.06, 60)], 420, 4200, -35, 13, size=(.025, .05), pitch=(.8, 1.35), early=.2, flat=.5, extra=drums), bus='Ambience')
WOVEN['crowd_01'].grains.append('impactSoft_heavy_002')
woven('cheer', [shot(CLAP, 2.2, [(0, 50), (.2, 210), (1.2, 150), (2.2, 25)], 380, 5200, -26, [(0, .5), (.15, 1), (1.1, .75), (2.2, .03)], seed=q, size=(.025, .055), pitch=(.8, 1.4), room=(.18, 1.0)) for q in (3, 6, 10)], loop=False, gap=.8, voices=2, pitch=.04, gain=.8)
# ---------------------------------------------------------------- running play and goalkeeping
add('pass', [[thump(k, -1, 1300, 1.05), slap(k, -6), rub('cloth4', -9, .3, 1.2, .04, 500, 5200)] for k in (0, 2, 4)], -26, hp=75, pitch=.04, gap=.2)
add('slide', [[rub(f'footstep_snow_00{k}', 0, .42, .8, .05, 300, 6000), rub(f'cloth{k + 1}', -4, .5, .8, 0, 200, 2600)] for k in range(3)], -29, hp=130, pitch=.05, gap=.2, voices=3)
add('tackled', [[snap(f'{S}heavy_00{k}', 0, .20, hi=2600), thump(k, -3, 4200), rub('cloth1', -6, .3, .8, .04, 200, 2800), turf(k, -5, .10), turf(k + 2, -7, .22)] for k in (0, 1, 3)], -23, hp=65, pitch=.04, gap=.3)
add('receive', [[snap(f'{PU}medium_00{k}', 0, .10, lo=90, hi=2000), rub('cloth2', -5, .22, 1.2, .03, 300, 3800)] + chime('A4', .03, -11, -7, .3, 2400, True, 3600) for k in (1, 3)], -27, hp=90, key=D_, pitch=.02, gap=.2)
add('saved', [[snap(f'{S}heavy_00{k}', 0, .20, hi=700), snap(f'{PU}medium_00{k}', -2, .12, hi=2600), rub('handleSmallLeather', -5, .2, 1., .05, 200, 3200)] for k in (0, 2, 4)], -24, hp=70, pitch=.04, gap=.2)
add('counter', [[thump(k, 1, 2400, .9), slap(k, -1), snap(f'{S}heavy_00{k}', -2, .24, hi=460)] + chime('D5', .03, -7, -7, .2, 2800, False) + chime('A5', .10, -6, -7, .5, 3000, True) for k in (0, 2, 3)], -22, room=(.08, .5), hp=60, key=D_, pitch=.01, gap=.12)
add('fake', [[rub('cloth3', 0, .22, 1.2, 0, 300, 4200), turf(1, -6, .08)] + chime('E5', .05, -9, -7, .12, 2000, False, 2800) + chime('B4', .13, -9, -7, .22, 1800, True, 2400)], -28, hp=150, key=D_, pitch=0, gap=.4)
add('whiff', [[rub('cloth2', 0, .20, 1.5, 0, 420, 5200), rub('cloth4', -5, .18, 1.7, .06, 500, 5600)]], -30, hp=250, pitch=.05, gap=.2, voices=1)
# ---------------------------------------------------------------- the octopus king: wet leather, belts, an old hull
wet = lambda f, g, l, r, at=0., hi=2200: cut(f, g, l, rate=r, lo=70, hi=hi, at=at, env=(.02, l * .4, l * .5, 1.5))
add('throw', [[rub(f'cloth{k + 1}', 0, .30, .72, 0, 160, 3000), wet(('beltHandle1', 'beltHandle2', 'handleSmallLeather')[k], -3, .22, .7, .02), rub('knifeSlice', -14, .2, .8, .08, 600, 4600)] for k in range(3)], -26, hp=90, pitch=.05, gap=.1)
add('gold', [[rub('cloth1', -4, .4, .7, 0, 200, 3200)] + phrase_(('D5', 'A5', 'D6'), .09, .7)], -23, room=(.14, .8), hp=130, key=D_, pitch=0, gain=0, gap=.4)
add('bonk', [[snap(f'{W}heavy_00{k}', 0, .30, rate=.8, hi=1700), snap(f'{S}heavy_00{k}', -2, .24, hi=500), snap(f'impactBell_heavy_00{k}', -10, .5, rate=.9, lo=160, hi=2200)] for k in (0, 2)], -23, room=(.08, .5), hp=60, pitch=.02, gap=.2)
add('dizzy', [[x for i, (n, t) in enumerate((('A5', 0), (F5, .10), ('E5', .20), ('D5', .30), ('B4', .42), ('A4', .56), ('B4', .72), ('A4', .86))) for x in chime(n, t, -4 - .5 * i, -8, .24, 2200, i == 0, 3600)] + [wet('creak2', -9, .8, .5, .1, 900)]], -25, room=(.14, .7), hp=120, key=D_, pitch=0, gap=.6)
add('wake', [[wet('creak1', 0, .5, .42, 0, 800), snap(f'{S}heavy_001', -2, .3, hi=400, at=.20), rub('cloth1', -5, .4, .6, .1, 160, 2000)]], -24, room=(.08, .5), hp=55, pitch=.03, gap=.5)
add('hit', [[snap(f'{S}heavy_00{k}', 0, .20, hi=2400), thump(k, -2, 3800), rub('dropLeather', -5, .2, .8, .04, 120, 2400)] + chime('F#4', .04, -8, -5, .14, 1600, False, 2200) + chime('D4', .15, -8, -4, .26, 1400, True, 1900) for k in (0, 1, 3)], -22, hp=70, key=D_, pitch=0, gap=.3, voices=1)
add('slam_up', [[wet('creak3', 0, .7, .45, 0, 1000), rub('cloth3', -4, .7, .5, .05, 120, 1800), wet('beltHandle2', -6, .3, .6, .35)]], -25, room=(.08, .5), hp=55, pitch=.04, gap=.4, voices=2)
add('slam', [[snap(f'{S}heavy_00{k}', 1, .42, rate=.75, hi=420), thump(k, 0, 1500, .7), snap(f'impactPlank_medium_00{k}', -7, .3, rate=.7, hi=1900), turf(k, -5, .03), turf(k + 1, -7, .10), turf(k + 2, -9, .19)] for k in (0, 1, 3)], -22, room=(.12, .7), hp=40, pitch=.03, gap=.2)
add('king_laugh', [[wet(('beltHandle1', 'beltHandle2')[i % 2], -1 - .6 * i, .15, .62 + .04 * (i % 3), round(.15 * i, 2), 1700) for i in range(7)] + [cut(f'{S}medium_00{i % 5}', -5, .12, hi=420, at=round(.15 * i, 2)) for i in range(7)]], -23, room=(.12, .7), hp=65, pitch=0, gap=1)
add('rage', [[wet('creak2', 0, 1.1, .32, 0, 900), wet('creak1', -2, 1.0, .28, .15, 700), rub('cloth1', -4, 1.1, .45, .05, 100, 1700), snap(f'{S}heavy_001', -1, .5, rate=.7, hi=300, at=.55)]], -23, room=(.16, 1.0), hp=42, pitch=0, gap=2)
add('hush', [[rub('cloth1', 0, 1.0, .5, 0, 120, 1600)] + chord(('D3', 'A3', 'E4'), .25, -4)], -27, room=(.22, 1.3), hp=70, key=D_, pitch=0, gain=0, gap=2)
add('glove', [[snap(f'{S}heavy_00{k}', 0, .16, hi=1100), snap(f'{PU}heavy_00{k}', 0, .13, hi=2600), rub(f'cloth{k % 4 + 1}', -6, .2, 1., .03, 300, 4200), wet('dropLeather', -6, .16, 1.1, .03, 3000)] for k in (0, 1, 2, 3)], -24, room=(.08, .4), hp=70, pitch=0, gap=.05)
add('final_hit', [[thump(1, 1, 2600, .65), snap(f'{S}heavy_003', 2, .6, rate=.7, hi=320), snap(f'{M}heavy_002', -7, .8, lo=120, hi=2600, env=(.001, .1, .68, 2.2)), snap('impactPlank_medium_002', -5, .3, rate=.7, hi=2200)] + pins((.05, .11, .19, .30), -9)], -21, room=(.20, 1.2), hp=38, pitch=0, gain=0, gap=2)
woven('launch', shot([('cloth1', 0), ('cloth3', 0), ('knifeSlice2', -8)], 1.9, [(0, 60), (1.9, 90)], 160, 5200, -26, [(0, 1), (.4, .8), (1.9, .02)], seed=8, size=(.06, .16), pitch=(.6, 1.0), warp=[(0, .7), (1.9, 1.7)], room=(.2, 1.1)), loop=False, gap=2)
add('twinkle', [chime('D6', 0, -4, -10, .3, 4000, True, 6500) + chime('A6', .09, -5, -10, .8, 4000, True, 7000)], -30, room=(.25, 1.4), hp=400, key=D_, pitch=0, gain=0, gap=1)
add('purify', [[rub('cloth1', 0, .9, .5, 0, 160, 2400), rub('card-shuffle', -9, .6, 1., .1, 500, 5200)] + [x for i, n in enumerate(('D4', 'A4', 'B4', 'D5', F5, 'A5')) for x in chime(n, .08 + i * .13, -5, -5, .9, 2200, i == 5, 3800)]], -22, room=(.22, 1.3), hp=80, key=D_, pitch=0, gain=0, gap=2)
add('fanfare', [phrase_(('D5', 'D5', 'A4', 'B4', 'D5', F5, 'E5', F5, 'A5', 'D6'), .135, 1.4) + chord(('D3', 'A3', 'F#4'), 0, -8) + chord(('B2', 'D3', 'F#3'), .54, -8) + chord(('A2', 'E3', 'A3'), .81, -9) + chord(('D2', 'D3', 'A3', 'F#4', 'A4'), 1.21, -5) + [tap(i % 3, t, -12) for i, t in enumerate((0, .54, 1.21))]], -22, room=(.18, 1.1), hp=70, key=D_, pitch=0, gain=0, gap=2)
# ---------------------------------------------------------------- weather
AIR = [('cloth1', 0), ('cloth2', 0), ('cloth3', 0), ('cloth4', 0)]
woven('wind', weave(AIR, 6.0, 46, 160, 1500, -35, 3, size=(.14, .32), pitch=(.5, .9), level=[(0, .5), (2, 1), (4, .6), (6, .5)]), bus='Ambience')
woven('rain', weave([(f'{GR}{k}', 0) for k in range(5)] + [('card-shuffle', -3)], 5.0, 220, 900, 8000, -34, 5, size=(.012, .05), pitch=(.9, 1.6), flat=.4), bus='Ambience')
woven('thunder', [shot([(f'{S}heavy_001', 0), (f'{S}heavy_003', 0), ('creak1', -8)], 3.0, [(0, 26), (.6, 34), (3.0, 10)], 34, 380, -23, [(0, .3), (.12, 1), (.8, .5), (1.3, .7), (3.0, .02)], seed=q, size=(.16, .4), pitch=(.32, .55), room=(.3, 1.8)) for q in (2, 7)], loop=False, gap=3)
woven('rumble', shot([('creak1', 0), ('creak3', 0), (f'{S}heavy_001', 0)], 2.0, [(0, 24), (1.2, 50), (2.0, 20)], 36, 520, -22, [(0, .1), (1.2, 1), (2.0, .05)], seed=4, size=(.12, .3), pitch=(.24, .45), room=(.2, 1.2)), loop=False, gap=2)

SAYS = dict(kick='射門', kick_soft='輕輕一腳', kick_fire='火焰球', kick_final='最後一球出腳', ready='蓄力到橘色', place='擺球', bounce='球落地', step='跑在草皮上', post='打中門柱', net='進網', block='球被企鵝擋下', hop='企鵝跳起來', cone='打中錐塔', topple='撞飛企鵝', shield='星盾破掉', clang='打中鐵盾或木板', ring='穿過星星圈', goal='進球', goal_big='死角或香蕉球', miss='沒進', oh='失分', whistle='裁判哨音', clear='贏下一場', over='這一場輸了', crowd='觀眾拍手與學生大鼓（循環）', cheer='觀眾歡呼：一陣掌聲',
            slide='企鵝肚子滑鏟', tackled='被鏟倒', receive='接到傳球', saved='擋下射門', counter='把球踢回去', fake='假動作', whiff='揮空', throw='章魚王丟球', gold='金球', bonk='正中腦門', dizzy='章魚王暈了', wake='章魚王醒了', hit='被紫球打中', slam_up='觸手舉起來', slam='觸手拍地', king_laugh='章魚王笑', rage='章魚王抓狂', hush='最後一球前的安靜', glove='打飛一隻手套', final_hit='最後一球命中', launch='球門飛上天', twinkle='天邊一閃', purify='紫霧散掉', fanfare='整關淨化完成', wind='風（循環）', rain='雨（循環）', thunder='打雷', rumble='章魚王要出來了')
SAYS['pass'] = '兔子傳球'
if __name__ == '__main__': finish(__file__, 'Soccer', SAYS)
