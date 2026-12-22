# Level 06 sound effects: a library at night. Being quiet is the game, so loud and quiet are different materials, not the same file turned down: a careless step is a shoe on
# floorboards, a tiptoe is cloth on carpet. Books, paper, the portrait and the lantern are cut from Kenney's CC0 recordings. Only the owl's voice and the few notes are designed
# (A minor pentatonic, the key of the level's music).
#   python tools/sound/library/make.py [name ...]
import os, sys
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from weave import *
A_ = 'A minor pentatonic'; W = 'impactWood_'; S = 'impactSoft_'; C = 'footstep_carpet_00'

# ---------------------------------------------------------------- your own noise: quiet, careless, much too loud
add('tiptoe', [[cut(f'{C}{k}', 0, .16, lo=60, hi=3200, env=(.004, .05, .10, 1.7)), cut(c, -7, .22, skip=s, lo=180, hi=4200, env=(.03, .08, .11, 1.5))] for k, c, s in ((0, 'cloth1', .05), (1, 'cloth2', .03), (3, 'cloth4', .02), (0, 'cloth2', .10), (3, 'cloth3', .06), (1, 'cloth4', .12))], -34, room=(.06, .4), hp=60, pitch=.05, gain=1.2, gap=.12, voices=2)
add('step', [[cut(f'footstep0{f}', 0, .17, lo=90, hi=4600, env=(.002, .06, .11, 1.8)), cut(f'{W}medium_00{w}', -5, .20, hi=1500, env=(.002, .05, .14, 2)), cut(f'{S}medium_00{w}', -5, .12, hi=260)] for f, w in ((0, 0), (1, 1), (2, 2), (3, 3), (7, 4), (8, 0), (4, 2))], -26, room=(.09, .5), hp=50, pitch=.05, gain=1.2, gap=.12, voices=3)
add('paper_soft', [[cut(c, 0, .20, skip=s, lo=500, hi=4200, env=(.02, .07, .11, 1.6))] for c, s in (('card-slide-4', 0), ('cards-pack-take-out-1', .05), ('bookFlip3', .02))], -33, hp=200, pitch=.05, gap=.3)
CR = [('cards-pack-open-1', 0), ('cards-pack-open-2', 0), ('cards-pack-take-out-2', -2), ('bookFlip3', -1), ('card-fan-1', -5)]
woven('crumple', [shot(CR, .46, [(0, 90), (.12, 60), (.46, 22)], 260, 7500, -19, [(0, .9), (.03, 1), (.10, .55), (.17, .95), (.26, .35), (.46, .05)], seed=q, size=(.02, .07), pitch=(.75, 1.25), room=(.10, .6), also=[(f'{C}{k}', 0, -7, .9, 900)]) for q, k in ((3, 0), (7, 1), (11, 3))], gap=.3, voices=2, pitch=.03)
add('land', [[cut(f'{S}heavy_00{k}', 0, .30, hi=300, env=(.002, .10, .18, 2)), cut(f'impactPlank_medium_00{k}', -4, .30, hi=2600), cut(f'footstep0{k}', -6, .16, hi=3600), cut('creak3', -15, .24, lo=250, hi=2200, at=.10)] for k in (0, 1, 3)], -20, room=(.12, .6), hp=42, gap=.3)

# ---------------------------------------------------------------- the owl. there is no owl among the recordings, so its voice is a soft whistle over breath made of cloth
def hoo(a, b, t=0., long=.34, gain=0, breath=-15): return [dict(wave='sine', freq=[[0, a * .93], [.05, a], [long * .55, a], [long, b]], at=[t], gain_db=gain, partials=[[1, 0, 1], [2, -19, .7], [3, -30, .5]], vibrato=dict(rate=6.2, depth=.18), env=dict(attack=.05, hold=long * .45, release=long * .5, curve=1.5), filters=[dict(type='lowpass', cutoff=1300)]),
    cut('cloth3', gain + breath, long * 1.1, rate=1.15, lo=250, hi=1500, at=t, env=(.05, long * .4, long * .55, 1.5))]
N = dict(E4=329.63, D4=293.66, C4=261.63, G4=392.0, A4=440.0, A3=220.0)
flap = lambda t, k, g: cut(f'cloth{k}', g, .26, rate=1.1, hi=2600, env=(.012, .08, .16, 1.6), at=t)
add('owl_stir', [[cut('cloth4', 0, .32, lo=150, hi=2600, env=(.03, .12, .17, 1.5)), cut('handleSmallLeather', -5, .22, hi=1900, at=.12)] + hoo(N['D4'], N['C4'], .22, .22, -13), [cut('cloth2', 0, .32, lo=150, hi=2600, env=(.03, .12, .17, 1.5)), cut('dropLeather', -8, .2, hi=1400, at=.10)] + hoo(N['E4'], N['D4'], .20, .20, -13)], -27, room=(.14, .8), hp=90, pitch=.01, gap=1.2, voices=1)
add('owl_wake', [[flap(0, 1, -5), flap(.17, 4, -3)] + hoo(N['D4'], N['E4'], .14, .20, -2) + hoo(N['G4'], N['G4'] * .97, .42, .30, 0), [flap(0, 2, -4), flap(.16, 1, -6)] + hoo(N['E4'], N['G4'], .14, .20, -2) + hoo(N['A4'], N['G4'], .42, .30, 0)], -24, room=(.14, .8), hp=90, pitch=0, gap=1.2, voices=1)
add('owl_hoot', [hoo(N['E4'], N['D4'], 0, .20, -3) + hoo(N['E4'], N['D4'], .30, .42, 0), hoo(N['D4'], N['C4'], 0, .20, -3) + hoo(N['G4'], N['E4'], .30, .42, 0)], -25, room=(.18, .9), hp=100, pitch=0, gap=.5, voices=1)
HISS = [('card-slide-3', 0), ('card-slide-7', 0), ('card-shove-1', -1), ('card-slide-4', -1), ('knifeSlice2', -5)]
woven('owl_hush', shot(HISS, 1.25, 260, 1500, 7000, -18, [(0, 0), (.09, 1), (.45, .85), (.75, .5), (1.25, 0)], seed=5, size=(.03, .08), pitch=(.8, 1.3), room=(.12, .8), also=[('cloth1', 0, -3, 1.0, 1800), ('cloth2', .20, -5, 1.05, 1800), ('impactSoft_heavy_001', .02, -5, 1, 240)]), gap=1, pitch=0)
def breathe(z):
    t = np.arange(len(z)) / SR; T = len(z) / SR; inn = np.clip(np.sin(np.pi * np.clip((t - .2) / 1.7, 0, 1)), 0, 1) ** 1.3; out = np.clip(np.sin(np.pi * np.clip((t - 2.5) / 1.5, 0, 1)), 0, 1) ** 1.2
    slow = band(z, 140, 700, True); slow *= np.abs(z).mean() / np.abs(slow).mean(); f = 220 - 14 * np.clip((t - 2.5) / 1.5, 0, 1); y = z * inn * .8 + slow * out * .7 + .055 * np.sin(2 * np.pi * np.cumsum(f) / SR) * out; return y
woven('owl_sleep', weave([('cloth1', 0), ('cloth2', 0), ('cloth4', -2)], 5.2, 60, 260, 1500, -36, 9, size=(.10, .25), pitch=(.7, 1.1), extra=breathe), bus='Ambience')

# ---------------------------------------------------------------- books and other things in the hall
add('lamp_on', [[cut('metalLatch', 0, .10, hi=4600), cut(f'{W}light_00{k}', -9, .12, hi=1600)] for k in (1, 3)], -31, hp=200, pitch=.03, gap=.08, voices=1)
add('lamp_off', [[cut('metalClick', 0, .12, hi=3400), cut(f'{W}light_00{k}', -8, .12, hi=1300)] for k in (0, 4)], -33, hp=180, pitch=.03, gap=.08, voices=1)
add('peek', [[cut(c, 0, .22, skip=s, lo=200, hi=3600, env=(.02, .09, .11, 1.6)), cut(f'bookPlace{b}', -10, .10, hi=1800, at=.13)] for c, s, b in (('card-slide-1', 0, 1), ('card-slide-2', 0, 2), ('card-slide-5', 0, 3), ('card-slide-8', .02, 1))], -31, room=(.10, .5), hp=140, pitch=.05, gap=.2, voices=2)
add('startle', [[cut('bookClose', 0, .15, hi=3200, rate=r), cut(f'card-place-{c}', -7, .10, lo=300, hi=4600), cut(f'{W}light_00{w}', -8, .14, hi=1500, at=.03)] for r, c, w in ((1.12, 1, 0), (1.22, 2, 2), (1.05, 4, 4))], -26, room=(.10, .5), hp=110, pitch=.04, gap=.12, voices=2)
def flips(times, r0=1.2, up=.05, g=0): return [cut(f'bookFlip{2 + i % 2}', g - (i % 2) * 2, .075, rate=round(r0 + up * i, 3), lo=420, hi=5200, env=(.002, .03, .04, 1.6), at=t) for i, t in enumerate(times)]
add('giggle', [flips((0, .085, .17, .255, .40, .485, .57), r, .05) + [cut('chip-lay-3', -14, .06, hi=2000, at=t) for t in (0, .17, .40)] for r in (1.05, 1.2)], -28, room=(.12, .6), hp=250, pitch=.02, gap=.5, voices=1)                         # pages chattering in the rhythm of a laugh
woven('flutter', [shot([('bookFlip2', 0), ('bookFlip3', 0), ('bookFlip1', -2)], 1.45, [(0, 17), (.9, 15), (1.45, 8)], 300, 5200, -25, [(0, 1), (.7, .7), (1.2, .4), (1.45, .15)], seed=q, size=(.045, .075), pitch=(.95, 1.15), even=1, warp=[(0, 1.15), (.5, 1.3), (1.45, .85)], room=(.12, .6), also=[('bookPlace2', 1.38, -6, 1, 2400)]) for q in (2, 6)], gap=.8, pitch=.03)
add('dizzy', [[cut('bookPlace1', -3, .16, hi=2400)] + [x for i, (n, t) in enumerate((('E5', .10), ('C5', .24), ('D5', .38), ('A4', .54), ('C5', .72))) for x in chime(n, t, -2 - i, -8, .30, 2000, i == 0, 3400)] + flips((.62, .80, 1.0), .8, -.05, -8)], -25, room=(.14, .7), hp=130, key=A_, pitch=0, gap=1, voices=1)
add('take', [[cut('bookOpen', 0, .13, hi=2600), cut('handleSmallLeather', -3, .20, hi=2600, at=.04), cut('bookFlip2', -9, .14, lo=400, hi=4200, at=.10)] + chime('E5', .09, -16, -9, .4, 2200, False, 3600)], -28, room=(.10, .5), hp=100, pitch=0, gap=.3)
add('step_paper', [[cut(c, 0, .24, skip=s, lo=220, hi=6500, env=(.004, .10, .13, 1.5)), cut(f'bookPlace{b}', -9, .12, hi=2400, at=.10)] for c, s, b in (('card-fan-1', .40, 1), ('card-slide-7', 0, 2), ('bookFlip3', 0, 3), ('card-shove-1', 0, 1), ('card-slide-4', 0, 2))], -30, room=(.10, .5), hp=140, pitch=.04, gap=.09, voices=3)
add('portrait', [[cut('metalLatch', -4, .11, hi=4600), cut('creak1', -5, .40, rate=.72, lo=160, hi=2200, at=.08, env=(.03, .20, .20, 1.5)), cut('doorOpen_1', -4, .50, hi=2200, at=.20)] + [x for i, n in enumerate(('A4', 'C5', 'E5', 'A5')) for x in chime(n, .34 + i * .13, -4, -7, .7 if i < 3 else 1.2, 2400, i == 3, 4200)]], -22, room=(.18, 1.0), hp=80, key=A_, pitch=0, gap=1, voices=1)
add('book_home', [[cut(f'bookPlace{k}', 0, .22, hi=3200), cut(f'{W}medium_00{k}', -5, .24, hi=1600)] + [x for i, n in enumerate(ns) for x in chime(n, .15 + i * .11, -5, -7, .5 if i < 2 else 1.0, 2400, i == 2, 4000)] for k, ns in ((1, ('A4', 'C5', 'E5')), (2, ('C5', 'D5', 'G5')))], -23, room=(.15, .8), hp=70, key=A_, pitch=0, gap=.5, voices=1)
add('finale', [[cut('bookPlace3', -2, .22, hi=3200), cut(f'{W}medium_003', -7, .24, hi=1600)] + [dict(x, at=[round(x['at'][0] + .28, 3)]) for x in phrase(('A4', 'C5', 'E5', 'D5', 'E5', 'G5', 'A5'), .19, 1.0) + chord(('A2', 'E3', 'C4'), 0, -8) + chord(('F3', 'C4', 'A4'), .57, -9) + chord(('A2', 'A3', 'E4', 'C5'), 1.14, -6)]], -19, room=(.20, 1.2), hp=60, pitch=0, gap=1, voices=1)

SAYS = dict(tiptoe='踮腳：布鞋輕碰地毯', step='一般走路：鞋底踩木地板', paper_soft='踮腳碰到紙團', crumple='踩爛紙團', land='從二樓重重落地', owl_stir='館長動了一下，還沒醒', owl_wake='館長醒了，盯著你', owl_hoot='館長的叫聲', owl_hush='「噓———！」', owl_sleep='館長睡著的呼吸（循環）',
            lamp_on='提燈聚光', lamp_off='提燈放開', peek='書從書架探頭', startle='書嚇一跳縮回去', giggle='晨曦之書偷笑：書頁抖動', flutter='晨曦之書飛走', dizzy='晨曦之書頭昏眼花', take='拿起一本書', step_paper='紙階被照亮', portrait='畫像打開暗格', book_home='書放回館長桌上', finale='三本書都回來了')
if __name__ == '__main__': finish(__file__, 'LibraryHall', SAYS)          # not 'Library': git ignores every folder of that name
