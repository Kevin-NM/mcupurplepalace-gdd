# Level 13 sound effects: packing a truck on moving day. Everything is a household thing dropping into a cardboard box, so every landing is two sounds: the thing itself and the carton
# under it. Closing a box is the reward: flaps, one long pull of packing tape, a label slapped on, the stamp. Notes climb the pentatonic shared by G major and C major, which is
# what the level's music sits on.
#   python tools/sound/moving/make.py [name ...]
import os, sys
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from weave import *
G = 'C major pentatonic'; W = 'impactWood_'; S = 'impactSoft_'; PK = 'impactPlank_medium_00'; hz = lambda n: 440 * 2 ** ((kit.midi(n) - 69) / 12)
def box(k, g=0): return [cut(f'{S}medium_00{k % 5}', g, .13, hi=320), snap(f'bookPlace{1 + k % 3}', g - 5, .14, hi=1900)]                                   # the empty carton underneath
D = dict(room=(.05, .25), pitch=.03, gap=.05, voices=3)
add('drop_soft', [[cut(f'cloth{c}', 0, .22, hi=2600, env=(.003, .08, .13, 1.7)), cut('dropLeather', -3, .18, hi=1600)] + box(k, -2) for k, c in enumerate((1, 2, 3, 4))], -25, hp=60, **D)
add('drop_card', [[snap(f'bookPlace{b}', 0, .16, hi=3800), snap(f'card-place-{c}', -5, .10, lo=300, hi=5200)] + box(k) for k, (b, c) in enumerate(((1, 1), (2, 2), (3, 4), (2, 1)))], -24, hp=70, **D)
add('drop_wood', [[cut(f'{W}medium_00{k}', 0, .22, hi=3600), snap(f'{PK}{k}', -6, .18, hi=4200)] + box(k, -3) for k in range(4)], -24, hp=80, **D)
add('drop_metal', [[cut(f'metalPot{p}', -3, .55, hi=3800, env=(.001, .12, .42, 2.2)), cut(f'impactMetal_medium_00{k}', -3, .22, hi=4200)] + box(k, -1) for k, p in ((0, 1), (1, 3), (3, 2), (4, 1))], -25, hp=90, **D)
add('drop_china', [[cut(f'impactPlate_light_00{k}', 0, .34, hi=5200), cut(f'impactGlass_light_00{k}', -10, .20, hi=5200)] + box(k, -2) for k in (0, 1, 3, 4)], -26, hp=100, **D)
def bounce(k): return [x for t, g in ((0, 0), (.17, -6), (.29, -12)) for x in (cut(f'impactPunch_medium_00{k}', g, .15, rate=1.25, hi=1700, at=t), cut('impactTin_medium_001', g - 12, .12, rate=.6, hi=1500, at=t))]
add('drop_ball', [bounce(k) + box(k, -3) for k in (0, 1, 3)], -25, hp=80, **D)
add('pick', [[cut(c, 0, .16, lo=220, hi=4200, env=(.008, .06, .09, 1.6)), cut('handleSmallLeather', -5, .14, hi=2200), cut(f'bookPlace{b}', -10, .08, lo=300, hi=2600)] for c, b in (('card-slide-7', 1), ('card-shove-1', 2), ('card-slide-4', 3), ('card-shove-3', 1))], -30, hp=130, pitch=.04, gap=.06, voices=2)
add('back', [[cut(c, 0, .16, lo=200, hi=3600, env=(.006, .06, .09, 1.6)), snap(f'bookPlace{b}', -2, .12, hi=2400, at=.09)] for c, b in (('card-slide-5', 1), ('card-slide-8', 2), ('card-shove-2', 3))], -30, hp=110, pitch=.04, gap=.1, voices=1)
add('turn', [[cut(c, 0, .15, lo=300, hi=4600, env=(.01, .06, .07, 1.5)), snap(f'card-place-{p}', -5, .07, lo=400, hi=4600, at=.08)] for c, p in (('card-slide-3', 1), ('card-slide-7', 2), ('cloth4', 4), ('card-shove-3', 1))], -31, hp=180, pitch=.04, gap=.05, voices=2)
add('tick', [[cut(c, 0, .09, lo=300, hi=8000, env=(.002, .03, .055, 1.7)), cut(f'{W}light_00{k}', -9, .09, hi=2800)] for k, c in enumerate(('card-place-1', 'card-slide-4', 'card-place-2', 'card-place-4', 'chip-lay-3'))], -38, hp=300, pitch=.05, gap=.04, voices=2, bus='Interface')
add('no', [[cut(f'{W}medium_00{k}', 0, .16, hi=3600), cut(f'{W}medium_00{k + 1}', -1, .18, hi=3200, at=.13), snap('bookPlace3', -7, .10, hi=3600), cut(f'{S}medium_00{k}', -5, .10, hi=280)] for k in (0, 2)], -29, hp=90, pitch=.03, gap=.15, voices=1)
add('spin', [[cut(c, 0, .42, rate=.75, lo=110, hi=2600, env=(.03, .20, .18, 1.5)), cut('cloth3', -7, .40, rate=.8, hi=1200), snap(f'bookPlace{b}', -5, .14, hi=1700, at=.34)] for c, b in (('card-shove-2', 1), ('card-shove-4', 2), ('card-slide-8', 3))], -28, hp=70, pitch=.03, gap=.2, voices=1)      # the whole carton turned on the table
SC = ('G4', 'A4', 'C5', 'D5', 'E5', 'G5', 'A5', 'B5')
for i, n in enumerate(SC): add(f'note_{i}', [chime(n, 0, 0, -9, .45, 2400, True, 4200)], -30, room=(.10, .5), hp=180, pitch=0, gain=.4, gap=.05, voices=2)
def rise(ns, step, ring=.5, g=-3): return [x for i, n in enumerate(ns) for x in chime(n, round(i * step, 2), g, -8, ring if i < len(ns) - 1 else ring * 2, 2600, i == len(ns) - 1, 4600)]
add('snug', [[snap('card-place-1', -4, .09, lo=300, hi=5200), snap('bookPlace3', -4, .12, hi=2600)] + rise(ns, .06) for ns in (('G4', 'D5', 'G5'), ('A4', 'E5', 'A5'), ('C5', 'E5', 'G5'))], -25, room=(.12, .6), hp=140, pitch=0, gap=.15, voices=2)
add('layer', [rise(ns, .08, .6) + [snap('bookPlace1', -6, .12, hi=3200)] for ns in (('G4', 'C5', 'D5', 'G5', 'A5'), ('G4', 'D5', 'E5', 'A5', 'G5'))], -23, room=(.14, .8), hp=130, pitch=0, gap=.3, voices=1)

# ---------------------------------------------------------------- closing a box
CR = [('cards-pack-open-1', 0), ('cards-pack-open-2', 0), ('cards-pack-take-out-1', -2), ('bookFlip3', -2)]
woven('crumple', [shot(CR, .55, [(0, 70), (.2, 55), (.55, 20)], 260, 6500, -26, [(0, .7), (.06, 1), (.18, .5), (.28, .9), (.55, .05)], seed=q, size=(.02, .07), pitch=(.75, 1.2)) for q in (3, 9, 15)], gap=.1, voices=2, pitch=.04)
add('flap', [[cut(c, -2, .15, lo=140, hi=3200, env=(.008, .07, .06, 1.4)), snap(f'bookPlace{b}', 0, .15, hi=2800, at=.11), cut(f'{S}medium_00{b}', -3, .12, hi=300, at=.11)] for c, b in (('card-slide-7', 1), ('card-shove-4', 2), ('card-shove-1', 3))], -25, hp=70, room=(.05, .3), pitch=.03, gap=.1, voices=2)
woven('tape', [shot([('cards-pack-open-1', 0), ('cards-pack-open-2', 0), ('card-slide-4', -3)], .56, [(0, 170), (.5, 300)], 420, 6200, -22, [(0, .3), (.03, .85), (.50, 1), (.53, .2), (.56, 0)], seed=q, size=(.008, .02), pitch=(.8, 1.05), even=.55, warp=[(0, .80), (.52, 1.4)], also=[('metalLatch', .515, -2, 1.15, 6500), ('chop', .52, -10, 1.3, 6000)]) for q in (5, 12)], gap=.3, pitch=.02)                      # the long rising pull, then the cutter bites
add('slap', [[snap(f'bookPlace{b}', 0, .13, lo=220, hi=6500), snap(f'card-place-{c}', -3, .09, lo=300, hi=6000)] for b, c in ((1, 1), (3, 2))], -24, hp=110, room=(.05, .25), pitch=.03, gap=.1, voices=1)
add('stamp', [[cut(f'{W}heavy_00{k}', 0, .30, hi=4000), snap(f'{PK}{b}', -3, .26, hi=5600), snap('bookPlace1', -1, .13, lo=350, hi=7500), snap('chop', -6, .11, hi=6500), dict(cut(f'{S}heavy_00{k}', 0, .34, hi=280), drive=1.2)] for k, b in ((0, 0), (1, 2), (3, 4))], -19, room=(.07, .35), hp=42, pitch=.02, gap=.2, voices=1, limit=8)
add('sweep', [[cut('cloth1', 0, .5, rate=.6, hi=2600, env=(.10, .30, .40, 1.4)), cut('cloth4', -5, .4, rate=.65, lo=250, hi=3400, at=.06, env=(.10, .2, .3, 1.4))] + [x for i, n in enumerate(('G4', 'D5', 'G5', 'A5')) for x in chime(n, round(.14 + i * .11, 2), -7, -8, .6 if i < 3 else 1.2, 2600, i == 3, 4400)]], -24, room=(.16, .9), hp=90, pitch=0, gap=.4, voices=1)

# ---------------------------------------------------------------- the cat, the truck, everyone
def meow(a, b, c, long): return dict(wave='saw', freq=[[0, hz(a)], [long * .3, hz(b)], [long, hz(c)]], gain_db=0, partials=[[1, 0, 1], [2, -8, .9]], env=dict(attack=.05, hold=long * .45, release=long * .5, curve=1.5), vibrato=dict(rate=6, depth=.15), filters=[dict(type='highpass', cutoff=380), dict(type='lowpass', cutoff=1500)])
add('meow', [[meow('E4', 'B4', 'G4', .50), cut('cloth2', -16, .5, rate=1.2, lo=500, hi=2600)], [meow('G4', 'D5', 'A4', .42), cut('cloth4', -16, .4, rate=1.2, lo=500, hi=2600)]], -27, room=(.10, .5), hp=250, pitch=.03, gap=.4, voices=1)
woven('purr', [shot([('footstep_carpet_001', 0), ('footstep_carpet_003', 0), ('cloth3', -4)], 1.3, 25, 60, 1100, -29, [(0, 0), (.2, 1), (.6, .6), (.8, 1), (1.3, 0)], seed=q, size=(.03, .045), pitch=(.75, .95), even=.93) for q in (3, 8)], gap=.5)
add('hop', [[cut('cloth2', 0, .2, rate=1.3, lo=200, hi=3000), cut(f'footstep_carpet_00{k}', -2, .12, hi=900, at=.12)] for k in (0, 1)], -30, hp=100, pitch=.05, gap=.1, voices=1)
def horn(t, long): return [dict(wave='triangle', freq=hz(n), at=[t], gain_db=g, partials=[[1, 0, 1], [2, -7, 1], [3, -11, 1], [4, -17, 1]], env=dict(attack=.02, hold=long - .05, release=.05, curve=1.6), filters=[dict(type='lowpass', cutoff=1700)]) for n, g in (('G3', 0), ('D4', -2))]
add('honk', [horn(0, .14) + horn(.26, .36) + [cut('impactTin_medium_001', -12, .12, rate=.6, hi=1500)]], -26, room=(.16, .9), hp=120, pitch=0, gap=.5, voices=1)
add('wing', [[cut('creak2', -5, .7, rate=.7, hi=1800, env=(.05, .4, .25, 1.4)), cut('doorOpen_1', -6, .7, rate=.75, hi=1800), snap('doorClose_4', 0, .4, rate=.8, hi=2200, at=.86), cut('impactMetal_heavy_001', -4, .3, hi=2400, at=.86), dict(cut(f'{S}heavy_001', -2, .34, hi=260, at=.86), drive=1)]], -22, room=(.12, .7), hp=48, pitch=0, gap=.5, voices=1)                     # the side of the truck comes down and locks
woven('engine', shot([('impactPunch_medium_000', 0), ('impactPunch_medium_002', 0), ('footstep_concrete_001', -2), ('impactTin_medium_002', -10)], 3.2, [(0, 13), (.5, 20), (3.2, 30)], 45, 1500, -26, [(0, 0), (.15, 1), (1.2, .8), (2.4, .5), (3.2, 0)], seed=5, size=(.05, .09), pitch=(.62, .74), even=.94, warp=[(0, .8), (3.2, 1.35)], room=(.08, .5)), gap=1)
add('hint', [rise(('D5', 'A5'), .11, .5, -3)], -29, room=(.14, .7), hp=180, pitch=0, gap=.3, voices=1, bus='Interface')
add('hooray', [[*rise(('G4', 'C5', 'E5', 'G5'), .10, .7), snap('bookPlace1', -6, .12, hi=3200)] + chord(('C3', 'G3', 'E4'), .30, -9), [*rise(('G4', 'D5', 'G5', 'B5'), .10, .7), snap('bookPlace3', -6, .12, hi=3200)] + chord(('G2', 'G3', 'D4'), .30, -9)], -22, room=(.16, .9), hp=80, pitch=0, gap=.4, voices=1)
add('fanfare', [phrase(('G4', 'G4', 'C5', 'E5', 'D5', 'E5', 'G5', 'A5', 'G5'), .16, 1.0) + chord(('C3', 'G3', 'E4'), 0, -8) + chord(('A2', 'E3', 'C4'), .64, -8) + chord(('G2', 'D3', 'G3'), .96, -9) + chord(('C2', 'C3', 'G3', 'E4', 'G4'), 1.28, -5) + [tap(0, 0, -12), tap(1, .64, -12), tap(2, 1.28, -9)]], -18, room=(.18, 1.1), hp=60, pitch=0, gap=1, voices=1)
woven('rollers', weave([('dice-shake-1', 0), ('dice-shake-3', 0), (f'{W}light_001', -3)], 2.0, 14, 90, 4600, -31, 6, size=(.06, .10), pitch=(.55, .70), even=.85))

SAYS = dict(drop='家當放進紙箱', pick='拿起家當', back='放回原位', turn='轉動家當', tick='指到、移動一格', no='放不下去', spin='轉紙箱', note='放好第幾件（一件比一件高）', snug='剛剛好卡進去', layer='一層鋪滿', crumple='揉紙填縫', flap='闔上箱蓋', tape='撕膠帶', slap='貼上標籤', stamp='蓋封箱章', sweep='紫霧散開', meow='宿貓叫', purr='宿貓呼嚕', hop='宿貓跳', honk='卡車喇叭', wing='卡車側板關上', engine='卡車開走', hint='提示', hooray='一箱裝滿', fanfare='淨化完成', rollers='紙箱在滾輪上推（循環）')
if __name__ == '__main__': finish(__file__, 'Moving', SAYS)
