# Level 09 sound effects: a plastic surfboard on glass fibre, in a city made of servers. The world is digital, so things may sing, but every voice is a struck recording first:
# cyan is glass (high, two notes up), orange is tin (a sixth lower, with a relay click), packets are plastic chips, firewalls are stone and brick, the core is stone, creaking rope and bells.
# All notes come from A minor pentatonic (A C D E G), the key of FiberRush. Kenney's CC0 recordings.
#   python tools/sound/fiber/make.py [name ...]
import os, sys
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from weave import *
KEY = 'A minor pentatonic'; G = 'impactGlass_light_00'; GM = 'impactGlass_medium_00'; T = 'impactTin_medium_00'; MM = 'impactMetal_medium_00'; S = 'impactSoft_heavy_00'; M = 'impactMining_00'; hz = lambda n: 440 * 2 ** ((kit.midi(n) - 69) / 12)
kit.PACK['impa'] = 'impact-sounds'


def bar(kind, note, at=0., gain=0, ring=.45, hi=7000, body=-16):
    """one struck glass or tin bar in tune, so the two phases never share a material"""
    fs = [f for f in BARS if kind in f]; f = sorted(fs, key=lambda f: abs(BARS[f] - kit.midi(note)))[turn[0] % 2]; turn[0] += 1
    return [smp(f, gain, rate=round(2 ** ((kit.midi(note) - BARS[f]) / 12), 5), lo=170, hi=hi, at=[at])] + mallet(note, at, gain + body, ring, 2600 if kind == 'Glass' else 1500, True)
def glide(a, b, sec, gain, at=0., top=2400): return dict(wave='triangle', freq=[[0, hz(a)], [sec, hz(b)]], gain_db=gain, at=[at], env=dict(attack=.01, hold=sec * .4, release=sec * .6, curve=1.6), filters=[dict(type='lowpass', cutoff=top)])
def air(k, gain, sec, at=0., rate=1., lo=250, hi=4200): return cut(f'cloth{k}', gain, sec, rate=rate, lo=lo, hi=hi, at=at, env=(.03, sec * .35, sec * .55, 1.5))


# ---------------------------------------------------------------- riding: two loops, both follow the speed every frame
def seams(z):
    """the joints between lengths of fibre pass under the board: a soft regular tick inside the slide"""
    n = len(z); tick = strew([(f'{G}{k}', 0) for k in range(5)] + [('chip-lay-1', -3), ('chip-lay-2', -3)], n / SR, 7, 12, (.05, .10), (.72, .95), True, .8, 1, 1); tick = band(tick, 200, 6500, True); tick *= np.sqrt((z ** 2).mean() / ((tick ** 2).mean() + 1e-12)); return z + tick * .55
woven('surf', weave([('card-slide-3', 0), ('card-slide-6', 0), ('card-slide-1', 0), ('card-slide-8', -1), ('drawKnife1', -5), ('footstep_concrete_001', -3)], 6.0, 17, 110, 6500, -30, 9, size=(.16, .34), pitch=(.72, 1.0), extra=seams), bus='Ambience')
woven('wind', weave([('cloth1', 0), ('cloth3', 0), ('cloth4', -1), ('clothBelt', -4)], 5.0, 16, 140, 1300, -31, 4, size=(.30, .60), pitch=(.34, .52), flat=.6), bus='Ambience')

# ---------------------------------------------------------------- the board
add('steer', [[cut(f'drawKnife{d}', 0, .17, rate=r, lo=300, hi=3600, env=(.004, .05, .11, 1.6)), cut(f'chip-lay-{c}', -7, .08, hi=3000)] for d, r, c in ((1, 1.15, 1), (2, 1.05, 2), (3, 1.2, 3), (1, .98, 2))], -28, room=(.05, .3), hp=130, pitch=.04, gap=.05, voices=2)
add('edge', [[cut(f'impactPlank_medium_00{k}', 0, .08, hi=1700), cut(f'chip-lay-{k + 1}', -5, .06, hi=2400)] for k in (0, 1, 2)], -32, hp=130, pitch=.04, gap=.12, voices=1)
add('jump', [[air(c, 0, .24, rate=1.15), cut(f'chip-lay-{k}', -5, .08, hi=2600), glide('A3', 'E4', .16, -9, top=1300)] for c, k in ((3, 1), (1, 2), (4, 3))], -27, room=(.05, .3), hp=110, pitch=.03, gap=.1, voices=1)
add('land', [[cut(f'impactPlank_medium_00{k}', 0, .14, hi=1900), cut(f'{G}{k}', -10, .16, rate=.7, hi=3000), cut(f'{S}{k}', -4, .16, hi=300)] for k in (0, 1, 3, 4)], -27, room=(.05, .3), hp=60, pitch=.04, gap=.08, voices=1)
add('fall', [[glide('E4', 'A3', .16, -6, top=1300), glide('A3', 'A4', .26, -3, .16, 1700), cut(f'{S}{k}', 0, .22, hi=420, at=.14), cut(f'beltHandle{b}', -4, .30, rate=.8, hi=2400, at=.15)] for k, b in ((0, 1), (2, 2))], -23, room=(.08, .4), hp=70, key=KEY, pitch=.02, gap=.4, voices=1)
add('launch', [[cut('switch12', -3, .10, hi=4200), cut('drawKnife2', 0, .5, rate=.7, lo=200, hi=3400, at=.03), air(1, 1, .8, .05, .62), cut(f'{MM}1', -6, .28, hi=2200), glide('A3', 'A4', .42, -5, .02, 1700)] + bar('Glass', 'E5', .26, -5, .7) + bar('Glass', 'A5', .36, -4, .9)], -20, room=(.14, .8), hp=60, key=KEY, pitch=0, gap=.5, voices=1)
add('touch', [[cut('impactPlank_medium_002', 0, .20, hi=1700), dict(cut(f'{S}1', 0, .30, hi=280), drive=1), cut('drawKnife3', -5, .30, rate=.7, lo=200, hi=2800, at=.03), cut(f'{GM}2', -10, .3, rate=.6, hi=2600)]], -22, room=(.08, .4), hp=48, pitch=.02, gap=.4, voices=1)

# ---------------------------------------------------------------- the two phases: glass against tin
add('phase_cyan', [bar('Glass', 'E5', 0, 0, .28) + bar('Glass', 'A5', .055, -1, .42) + [cut(f'{G}{k}', -1, .22, hi=9000)] for k in (0, 1, 3)], -26, room=(.10, .5), hp=220, key=KEY, pitch=0, gap=.06, voices=2)
add('phase_orange', [bar('Tin', 'G4', 0, 0, .28, 3800, -13) + bar('Tin', 'C5', .055, -1, .42, 3800, -13) + [cut(f, -3, .09, hi=4200), cut(f'{MM}0', -8, .16, hi=2600)] for f in ('switch12', 'switch24', 'switch12')], -26, room=(.10, .5), hp=120, key=KEY, pitch=0, gap=.06, voices=2)
rush = lambda k, r: [air(k, 0, .55, .02, r, 220, 4600), cut('drawKnife1', -6, .35, rate=.8, lo=300, hi=3600, at=.02)]
add('pass_cyan', [rush(3, .8) + bar('Glass', 'A4', .0, -3, .35) + bar('Glass', 'E5', .07, -2, .4) + bar('Glass', 'A5', .14, 0, .8), rush(1, .85) + bar('Glass', 'C5', .0, -3, .35) + bar('Glass', 'E5', .07, -2, .4) + bar('Glass', 'G5', .14, 0, .8)], -22, room=(.14, .7), hp=170, key=KEY, pitch=0, gap=.1, voices=2)
add('pass_orange', [rush(4, .66) + bar('Tin', 'A3', .0, -2, .35, 2600, -4) + bar('Tin', 'E4', .07, -1, .4, 2600, -5) + bar('Tin', 'A4', .14, 0, .8, 3000, -6), rush(1, .62) + bar('Tin', 'C4', .0, -2, .35, 2600, -4) + bar('Tin', 'E4', .07, -1, .4, 2600, -5) + bar('Tin', 'G4', .14, 0, .8, 3000, -6)], -22, room=(.14, .7), hp=100, key=KEY, pitch=0, gap=.1, voices=2)
add('wrong', [[cut(f'impactGlass_heavy_00{k}', 0, .5, rate=.8, hi=7000), cut(f'{M}{k}', -1, .30, hi=2400), glide('E4', 'A3', .30, -14, .02, 900)] for k in (0, 2)], -21, room=(.10, .5), hp=70, key=KEY, pitch=.02, gap=.3, voices=1)

# ---------------------------------------------------------------- hitting and collecting
add('smash', [[cut(f'chips-collide-{k}', 0, .34, rate=.85, hi=4200), cut(f'impactPunch_medium_00{k}', -1, .18, hi=1700), cut(f'chips-stack-{k}', -6, .30, rate=.8, hi=3600, at=.06), air(3, -8, .3, rate=1.1)] for k in (1, 2, 3, 4)], -22, room=(.07, .35), hp=70, pitch=.04, gap=.08, voices=2)
add('bump', [[cut(f'impactPunch_medium_00{k}', 0, .20, hi=1500), cut(f'chips-collide-{k + 1}', -3, .26, rate=.75, hi=3200), cut(f'{S}{k}', -4, .2, hi=300)] for k in (0, 1, 2)], -23, room=(.06, .3), hp=60, pitch=.04, gap=.1, voices=2)
add('crash', [[cut(f'{M}{k}', 0, .42, hi=2600), dict(cut(f'{S}{k}', 0, .34, hi=280), drive=1), cut(f'impactPlate_heavy_00{k}', -7, .4, hi=2000), cut(f'{M}{k + 1}', -7, .3, rate=.8, hi=2200, at=.12)] for k in (0, 1, 2)], -20, room=(.10, .5), hp=46, pitch=.03, gap=.12, voices=2)
add('hurt', [[glide('A4', 'D4', .26, -9, .05, 1500), cut(f'impactGlass_heavy_00{k}', 0, .30, rate=.9, hi=5200), cut(f'impactPunch_medium_00{k}', -3, .16, hi=1500), cut('switch24', -6, .1, hi=3000, at=.05)] for k in (0, 2, 4)], -25, room=(.10, .5), hp=140, key=KEY, pitch=.02, gap=.3, voices=1)
add('hoop', [bar('Glass', 'A4', 0, -2, .4) + bar('Tin', 'E5', .08, -1, .45, 4600, -9) + bar('Glass', 'A5', .16, 0, 1.0) + [cut(f'handleCoins{k}', -11, .25, hi=4600, at=.03)] for k in ('', '2')], -21, room=(.14, .8), hp=170, key=KEY, pitch=0, gap=.15, voices=2)
for i, n in enumerate(('E4', 'G4', 'A4', 'C5', 'D5', 'E5', 'G5', 'A5'), 1): add(f'bit{i}', [bar('Glass', n, 0, 0, .16, 7000, -15) + [cut(f'{G}{i % 5}', -9, .08, hi=9000)] for _ in range(2)], -31, room=(.06, .3), hp=200, key=KEY, pitch=0, gap=.045, voices=3)
add('slide', [[cut('dice-grab-1', -4, .16, rate=.8, hi=3000), cut(f'card-slide-{k}', 0, .42, rate=.62, lo=140, hi=2500, at=.02), cut('switch12', -8, .08, hi=3200)] for k in (2, 5, 7)], -27, room=(.06, .3), hp=110, pitch=.04, gap=.2, voices=2)

# ---------------------------------------------------------------- the ride itself
add('title', [[air(1, 0, 1.2, 0, .45, 120, 2600), cut('impactBell_heavy_002', -7, 1.8, rate=.84, hi=1500, at=.05)] + bar('Glass', 'A4', .10, -3, .8) + bar('Glass', 'E5', .28, -2, .9) + bar('Glass', 'A5', .46, 0, 1.4) + chord(('A2', 'E3', 'C4'), .46, -8)], -20, room=(.18, 1.0), hp=60, key=KEY, pitch=0, gap=1, voices=1)
add('count', [bar('Glass', 'E5', 0, 0, .22, 3600) + [cut('switch12', -8, .07, hi=3000)]], -25, room=(.08, .4), hp=200, key=KEY, pitch=0, gap=.2, voices=1)
add('go', [bar('Glass', 'A5', 0, 0, .8) + bar('Tin', 'A4', 0, -4, .6, 3000) + [air(3, -2, .5, .02, .8), cut('drawKnife2', -7, .3, rate=.9, lo=300, hi=3000, at=.02)]], -21, room=(.12, .7), hp=120, key=KEY, pitch=0, gap=.3, voices=1)
add('zone', [[air(1, 0, .9, 0, .55, 150, 3200)] + bar('Tin', 'A4', .06, -3, .5, 3000) + bar('Glass', 'D5', .16, -2, .5) + bar('Glass', 'E5', .26, -1, .6) + bar('Glass', 'A5', .36, 0, 1.2) + chord(('A2', 'E3', 'A3'), .36, -9)], -20, room=(.16, .9), hp=60, key=KEY, pitch=0, gap=.8, voices=1)
add('door', [[cut('impactMetal_heavy_002', 0, .4, hi=2000), cut('doorOpen_2', -1, .9, rate=.7, hi=2200, at=.10), cut('impactPlate_heavy_002', -3, .5, rate=.7, hi=1500, at=.05), dict(cut(f'{S}3', -1, .4, hi=260), drive=1), cut('impactMetal_heavy_000', -3, .4, rate=.8, hi=1700, at=1.0)]], -22, room=(.16, .9), hp=48, pitch=0, gap=1, voices=1)
add('down', [bar('Glass', 'E5', 0, -1, .4) + bar('Glass', 'D5', .15, -1, .4) + bar('Tin', 'A4', .30, -1, .5, 2800) + bar('Tin', 'E4', .48, 0, .9, 2400) + [cut('switch24', -5, .1, hi=3000, at=.60), dict(cut(f'{S}0', -3, .4, hi=260, at=.60))]], -21, room=(.14, .8), hp=70, key=KEY, pitch=0, gap=1, voices=1)

# ---------------------------------------------------------------- the firewall core
add('roar', [[dict(cut('creak1', 0, 1.5, rate=.22, hi=460, env=(.10, .6, .75, 1.5)), drive=1.8), dict(cut('creak3', -2, 1.4, rate=.27, hi=620, env=(.12, .5, .75, 1.5)), drive=1.4), cut(f'{M}{k}', -5, .8, rate=.5, hi=900, at=.05), dict(cut(f'{S}{k}', -2, .5, rate=.6, hi=200, at=.03), drive=1), cut('impactBell_heavy_000', -12, 1.4, rate=.5, hi=700, at=.08)] for k in (0, 2)], -18, room=(.18, 1.0), hp=40, pitch=.02, gap=.8, voices=1, limit=8)
add('throw', [[air(k, 0, .5, 0, .5, 100, 2200), dict(cut('creak2', -4, .6, rate=.32, hi=700, env=(.04, .2, .34, 1.5)), drive=1), cut(f'{M}{k}', -6, .24, hi=1700, at=.22)] for k in (1, 3)], -23, room=(.10, .6), hp=60, pitch=.03, gap=.5, voices=1)
add('slam', [[cut(f'{M}{k}', 0, .5, rate=.72, hi=2000), dict(cut(f'{S}{k}', 1, .42, rate=.8, hi=220), drive=1.4), cut(f'impactPlate_heavy_00{k}', -8, .5, rate=.7, hi=1500), cut(f'{M}{(k + 1) % 5}', -9, .3, hi=2600, at=.16)] for k in (0, 1, 2, 3)], -20, room=(.12, .7), hp=40, pitch=.03, gap=.12, voices=2, limit=8)
add('shock', [[cut(f'impactGlass_heavy_00{k}', -4, .5, rate=.5, hi=2200), air(1, 0, .6, 0, .5, 90, 1700), dict(cut(f'{S}{k}', -1, .4, rate=.7, hi=240), drive=1), glide('A2', 'E3', .34, -5, .02, 700)] for k in (0, 1, 3)], -22, room=(.12, .7), hp=46, key=KEY, pitch=0, gap=.3, voices=1)
add('plate', [[cut(f'impactPlate_medium_00{k}', 0, .4, hi=4200), cut(f'{M}{k}', -4, .24, hi=2200)] + bar('Tin', n, .05, -4, .5, 3200) for k, n in ((0, 'A4'), (1, 'C5'), (2, 'E5'))], -20, room=(.12, .6), hp=90, key=KEY, pitch=0, gap=.15, voices=2)
add('dizzy', [[dict(glide(a, b, .22, -4, i * .22, 1500)) for i, (a, b) in enumerate((('E5', 'C5'), ('D5', 'A4'), ('C5', 'G4')))] + [cut('metalPot2', -5, .7, hi=2400), cut('dice-shake-2', -9, .7, rate=.6, hi=2600)] + bar('Tin', 'A4', 0, -3, .5, 3000)], -22, room=(.14, .8), hp=110, key=KEY, pitch=0, gap=.6, voices=1)
add('flip', [bar('Tin', 'C5', 0, -1, .2, 3000) + bar('Glass', 'E5', .09, -1, .2) + bar('Tin', 'C5', .18, -1, .2, 3000) + bar('Glass', 'A5', .27, 0, .6) + [cut('switch12', -3, .1, hi=4000), cut('switch24', -5, .1, hi=4000, at=.18)]], -21, room=(.10, .5), hp=140, key=KEY, pitch=0, gap=.4, voices=1)
add('strike', [[dict(cut(f'{S}2', 1, .5, hi=240), drive=1.4), cut(f'{M}1', 0, .5, hi=2800), cut('impactPlate_heavy_001', -3, .6, hi=2600), cut('impactGlass_heavy_001', -5, .6, rate=.8, hi=4200, at=.03), cut('impactBell_heavy_002', -7, 1.6, rate=.94, hi=1800, at=.02)] + bar('Tin', 'A4', .10, -4, .6, 3000) + bar('Glass', 'E5', .20, -3, .7) + bar('Glass', 'A5', .30, -2, 1.1)], -18, room=(.16, .9), hp=42, key=KEY, pitch=0, gap=.5, voices=1, limit=8)
add('bounce', [[cut('beltHandle1', 0, .5, rate=.6, hi=2200), dict(cut(f'{S}4', 0, .4, hi=280), drive=1), cut('impactGlass_heavy_000', -5, .5, rate=.6, hi=2600), glide('A3', 'E3', .3, -5, .04, 900), glide('E3', 'A2', .34, -5, .30, 700)]], -20, room=(.12, .7), hp=44, key=KEY, pitch=0, gap=.5, voices=1)
add('break', [[dict(cut(f'{S}0', 2, .8, rate=.6, hi=200), drive=1.6), cut(f'{M}0', 0, .9, rate=.6, hi=2200), cut(f'{M}2', -3, .7, rate=.7, hi=2600, at=.14), cut(f'{M}4', -5, .7, rate=.8, hi=2600, at=.34), cut('impactGlass_heavy_002', -2, 1.2, rate=.6, hi=4200, at=.05), cut('impactGlass_heavy_004', -6, 1.0, rate=.8, hi=4600, at=.40), dict(cut('creak1', -4, 1.8, rate=.2, hi=420, at=.1, env=(.1, .6, 1.0, 1.5)), drive=1), cut('impactBell_heavy_000', -8, 2.0, rate=.5, hi=900, at=.05), cut('dice-throw-1', -10, .6, rate=.7, hi=3000, at=.6)]], -18, room=(.22, 1.4), hp=36, pitch=0, gap=1, voices=1, limit=9)
add('clean', [[air(1, 0, 1.6, 0, .36, 160, 2400), air(3, -3, 1.4, .5, .42, 200, 2600)] + [x for i, n in enumerate(('A4', 'C5', 'E5', 'G5', 'A5')) for x in bar('Glass', n, round(.15 + i * .16, 2), -5 + i, .9)]], -23, room=(.24, 1.5), hp=120, key=KEY, pitch=0, gap=1, voices=1)
add('fanfare', [[x for i, (n, at) in enumerate((('E4', 0), ('A4', .18), ('C5', .36), ('E5', .55), ('D5', .91), ('E5', 1.10), ('G5', 1.28), ('A5', 1.46))) for x in bar('Tin' if i % 2 == 0 else 'Glass', n, at, -2 if i < 7 else 0, .6 if i < 7 else 1.9, 4200)] + chord(('A2', 'E3', 'C4'), 0, -9) + chord(('F2', 'C3', 'A3'), .55, -9) + chord(('G2', 'D3', 'G3'), .91, -9) + chord(('A2', 'A3', 'C4', 'E4'), 1.46, -6)], -18, room=(.18, 1.1), hp=55, key=KEY, pitch=0, gap=1, voices=1, expect=None)

SAYS = dict(surf='衝浪板滑過光纖（循環，跟著速度）', wind='迎面的風（循環，跟著速度）', steer='切換光纖', edge='已經在最旁邊', jump='起跳', land='落回光纖', fall='掉進斷軌被彈回', launch='加速板發射', touch='飛越後落地', phase_cyan='切成青色：玻璃', phase_orange='切成橘色：鐵片',
            pass_cyan='穿過青色閘門', pass_orange='穿過橘色閘門', wrong='顏色不對', smash='加速中撞飛封包', bump='撞到封包', crash='撞上防火牆', hurt='少一格護盾', hoop='穿過金環', slide='封包滑到另一條', title='標題', count='倒數', go='出發', zone='進入新的一區', door='機房大門打開',
            down='護盾用完', roar='核心咆哮', throw='核心丟出攻擊', slam='拳頭砸地', shock='震波升起', plate='打掉一片護甲', dizzy='核心頭昏', flip='屏障換色', strike='撞中核心', bounce='被核心彈開', clean='紫霧散去', fanfare='淨化完成', **{'break': '核心碎裂'}, **{f'bit{i}': f'光點，連吃第 {i} 級' for i in range(1, 9)})
if __name__ == '__main__': finish(__file__, 'Fiber', SAYS)
