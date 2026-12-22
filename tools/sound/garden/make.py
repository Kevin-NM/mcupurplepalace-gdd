# Level 14 sound effects: a garden you play slowly, so it is the quietest level after the library. Each season has its own ground under your feet and its own turn: buds rustling up, bubbles
# rising, a gust through dry leaves, ice ticking over. There is no water among the recordings: bubbles are the small rising tones real bubbles make, over cloth and snow for the splash.
# The notes are G minor pentatonic, the key of the level's music.
#   python tools/sound/garden/make.py [name ...]
import os, sys
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from weave import *
G = 'G minor pentatonic'; W = 'impactWood_'; S = 'impactSoft_'; GR = 'footstep_grass_00'; SN = 'footstep_snow_00'
def bub(t, f, g=0, long=.05): return dict(wave='sine', freq=[[0, f], [long, f * 1.9]], at=[round(t, 3)], gain_db=g, env=dict(attack=.006, hold=long * .4, release=long * .7, curve=1.8), filters=[dict(type='lowpass', cutoff=1900)])
def bubs(times, fs, g=-3): return [bub(t, f, g - (i % 3) * 1.5, .04 + .012 * (i % 3)) for i, (t, f) in enumerate(zip(times, fs))]
def notes(ns, t0, step, g=-5, ring=.7): return [x for i, n in enumerate(ns) for x in chime(n, round(t0 + i * step, 2), g, -7, ring if i < len(ns) - 1 else ring * 1.8, 2200, i == len(ns) - 1, 3800)]

# ---------------------------------------------------------------- turning the season
LEAF = [(f'{GR}0', 0), (f'{GR}2', 0), (f'{GR}3', 0), ('card-slide-4', -4), ('bookFlip3', -5)]
woven('turn_0', [shot(LEAF, 1.3, [(0, 30), (.5, 70), (1.3, 20)], 260, 5600, -25, [(0, .1), (.4, 1), (1.3, 0)], seed=q, size=(.03, .10), pitch=(1.0, 1.5), room=(.12, .7), also=[(f, round(.10 + i * .09, 2), -7, round(.95 + .09 * i, 2), 4600) for i, f in enumerate(('card-place-1', 'card-place-4', 'card-place-2', 'bookFlip3', 'card-place-1', 'card-place-2'))]) for q in (3, 8)], gap=.4)
add('turn_1', [bubs([.03 + i * .085 for i in range(11)], [250, 420, 310, 520, 280, 460, 600, 350, 540, 430, 640]) + [cut('cloth1', -6, .6, rate=.7, hi=1500, env=(.10, .24, .26, 1.5)), cut(f'{SN}1', -10, .34, rate=.8, hi=1600)] + notes(('G4', 'Bb4', 'D5'), .28, .12, -9), bubs([.02 + i * .08 for i in range(11)], [300, 260, 480, 360, 560, 330, 440, 620, 390, 500, 580]) + [cut('cloth3', -6, .5, rate=.7, hi=1500, env=(.10, .20, .20, 1.5)), cut(f'{SN}3', -10, .34, rate=.8, hi=1600)] + notes(('C4', 'G4', 'C5'), .28, .12, -9)], -25, room=(.16, .9), hp=110, pitch=0, gap=.4, voices=1)
woven('turn_2', [shot([(f'{GR}1', 0), (f'{GR}4', 0), ('card-shuffle', -2), ('card-fan-2', -3), ('cloth4', -1)], 1.6, [(0, 60), (.6, 130), (1.6, 40)], 180, 4600, -24, [(0, 0), (.45, 1), (.8, .6), (1.05, .85), (1.6, 0)], seed=q, size=(.05, .15), pitch=(.75, 1.2), warp=[(0, .8), (.5, 1.2), (1.6, .8)], room=(.12, .7)) for q in (5, 9)], gap=.4)
ICE = [('impactGlass_light_000', 0), ('impactGlass_light_001', 0), ('impactGlass_light_003', 0), ('switch12', -5), ('chip-lay-3', -2)]
woven('turn_3', [shot(ICE, 1.25, [(0, 34), (.35, 26), (1.25, 5)], 420, 5600, -27, [(0, 1), (.5, .6), (1.25, .15)], seed=q, size=(.02, .06), pitch=(.8, 1.35), room=(.18, 1.1), also=[(f'{SN}2', 0, -4, .8, 2600)]) for q in (4, 7)], gap=.4)
add('tick', [[cut(f'{W}light_00{k}', 0, .08, hi=3200), cut('chip-lay-3', -5, .07, hi=3200)] for k in (0, 2, 4)], -34, hp=200, pitch=.03, gap=.05, voices=1)

# ---------------------------------------------------------------- eight kinds of ground
E = dict(pitch=.05, gain=1.3, gap=.1, voices=2)
add('grass', [[cut(f'{GR}{k}', 0, .34, skip=s, lo=170, hi=11000, env=(.006, .14, .19, 1.5)), cut(('cloth1', 'cloth2', 'cloth4')[k % 3], -6, .20, lo=200, hi=6500, env=(.004, .07, .12, 1.6))] for k, s in ((0, 0), (1, 0), (2, 0), (3, 0), (4, 0), (1, .1))], -36, hp=80, **E)
add('snow', [[cut(f'{SN}{k}', 0, .36, lo=130, hi=11000, env=(.003, .15, .20, 1.6)), cut(('cloth4', 'cloth2', 'cloth1', 'cloth4', 'cloth2')[k], -5, .24, rate=.85, lo=300, hi=7000, env=(.008, .09, .14, 1.6)), cut(f'footstep0{(0, 2, 7, 8, 1)[k]}', -9, .12, hi=2600)] for k in range(5)], -35, hp=60, **E)
add('crisp', [[cut(f'{GR}{k}', 0, .22, rate=1.15, lo=250, hi=7000), cut('cards-pack-open-2', -5, .10, skip=s, lo=500, hi=6500), cut('bookFlip3', -9, .08, lo=500, hi=6000, at=.05)] for k, s in ((0, 0), (1, .1), (2, .2), (3, .3), (4, .4))], -35, hp=160, **E)                                  # dry leaves
add('stone', [[cut(f'footstep0{f}', 0, .15, lo=120, hi=4200), cut(f'footstep_concrete_00{k}', -3, .10, hi=2600)] for k, f in ((0, 7), (1, 0), (2, 2), (3, 8), (4, 1))], -35, hp=90, **E)
add('ice', [[cut(f'footstep0{f}', -2, .13, lo=200, hi=4600), cut(f'impactGlass_light_00{g}', -13, .16, lo=300, hi=3800), cut(f'{SN}{k}', -7, .16, hi=3600)] for k, f, g in ((0, 7, 0), (1, 3, 1), (2, 2, 3), (3, 8, 4))], -35, room=(.08, .5), hp=120, **E)
add('wood', [[cut(f'{W}medium_00{k}', 0, .18, hi=2200), cut(f'footstep0{f}', -3, .14, lo=150, hi=3600)] for k, f in ((0, 0), (1, 7), (2, 2), (3, 8), (4, 1))], -34, room=(.05, .3), hp=80, **E)
add('tile', [[cut(f'impactPlate_light_00{k}', -4, .16, hi=2600), cut(f'footstep0{f}', 0, .14, lo=160, hi=4200)] for k, f in ((0, 0), (1, 7), (2, 2), (3, 8))], -34, room=(.06, .35), hp=120, **E)
add('leaf', [[cut(f'cloth{c}', 0, .16, rate=.9, hi=2200), cut('dropLeather', -5, .12, hi=1200), bub(.05, f, -9)] for c, f in ((1, 260), (2, 320), (4, 290))], -34, hp=80, **E)                 # a lotus leaf giving way
add('jump', [[cut(c, 0, .20, rate=1.1, lo=180, hi=3200, env=(.008, .08, .11, 1.6))] for c in ('cloth2', 'cloth4', 'cloth3')], -33, hp=120, pitch=.05, gap=.1, voices=1)
add('land', [[cut(f'footstep0{f}', 0, .16, hi=2600), cut(f'{S}medium_00{k}', -2, .12, hi=300)] for k, f in ((0, 0), (1, 7), (3, 2))], -32, hp=60, pitch=.05, gap=.1, voices=1)

# ---------------------------------------------------------------- water and mechanisms
def splash(a, b, fs): return [cut(f'{SN}{a}', 0, .37, rate=.75, hi=3600, env=(.002, .10, .30, 1.8)), cut(f'cloth{b}', 0, .5, rate=.7, hi=1900, env=(.004, .14, .34, 1.7)), cut(f'{GR}{a}', -6, .5, rate=.8, lo=300, hi=4600, env=(.01, .12, .4, 1.8)), dict(cut(f'{S}heavy_00{a}', -4, .3, hi=240), drive=.8)] + bubs((.20, .29, .37, .46, .54, .66, .75), fs, -5)
add('splash', [splash(1, 1, (240, 330, 280, 420, 360, 500, 440)), splash(3, 3, (280, 230, 380, 320, 460, 390, 540))], -23, room=(.12, .7), hp=60, pitch=.02, gap=.5, voices=1)
add('back', [bubs((0, .10, .20, .28), (330, 450, 600, 720), -2) + [cut('cloth2', -4, .3, hi=2200)]], -28, room=(.14, .7), hp=110, pitch=.02, gap=.3, voices=1)
for i, n in enumerate(('G4', 'Bb4', 'C5', 'D5', 'F5', 'G5')): add(f'sprout_{i}', [[snap(('card-place-1', 'card-place-2', 'card-place-4')[i % 3], 0, .08, lo=300, hi=5200), cut(f'{GR}{i % 5}', -8, .14, rate=1.3, lo=400, hi=5200)] + chime(n, .01, -9, -9, .22, 2200, False, 3800)], -31, room=(.10, .5), hp=180, pitch=0, gap=.045, voices=3)       # shoots popping out of a wall, higher up is higher
add('lift', [bubs([.05 + i * .13 for i in range(9)], (220, 260, 300, 280, 360, 330, 420, 390, 480), -7) + [cut('cloth1', 0, .9, rate=.55, hi=1300, env=(.20, .4, .5, 1.4)), cut('creak1', -12, .8, rate=.5, hi=1200, at=.2, env=(.1, .3, .4, 1.5))] + notes(('G4', 'Bb4', 'D5'), .25, .25, -9)], -27, room=(.16, .9), hp=80, pitch=0, gap=.4, voices=2)
woven('whoosh', shot([('cloth1', 0), ('cloth3', 0), (f'{GR}1', -2), ('card-shuffle', -5)], 1.4, 110, 120, 3000, -25, [(0, 0), (.5, 1), (.9, .7), (1.4, 0)], seed=6, size=(.08, .2), pitch=(.6, 1.0), warp=[(0, .8), (.6, 1.25), (1.4, .8)], room=(.10, .6)), gap=.4)
woven('rumble', shot([('impactMining_000', 0), ('impactMining_002', 0), (f'{W}heavy_002', -3), ('footstep_concrete_001', -4)], 1.0, 17, 45, 1100, -25, [(0, .4), (.2, 1), (.8, .8), (1.0, 0)], seed=5, size=(.09, .16), pitch=(.6, .85), even=.6, room=(.10, .6)), gap=.4)
add('thud', [[cut(f'impactMining_00{k}', 0, .5, rate=.8, hi=1500), dict(cut(f'{S}heavy_00{k}', 0, .45, rate=.7, hi=220), drive=1), cut(f'impactPlank_medium_00{k}', -6, .3, rate=.7, hi=1500)] for k in (1, 3)], -22, room=(.14, .8), hp=38, pitch=.03, gap=.3, voices=1)
add('petal', [[cut('cloth2', -8, .25, rate=1.3, lo=300, hi=3200)] + notes(('G4', 'Bb4', 'D5', 'F5', 'G5'), .02, .09, -4, .6)], -24, room=(.20, 1.2), hp=140, pitch=0, gap=.2, voices=2)
add('petal_back', [[cut('cloth4', -5, .25, rate=1.2, lo=300, hi=3200)] + notes(('D5', 'G5'), .02, .09, -5, .5)], -27, room=(.18, 1.0), hp=160, pitch=0, gap=.1, voices=2)
add('slot', [[cut('impactMining_003', -4, .3, hi=1800), cut(f'{W}medium_002', -3, .2, hi=2200), cut('impactGlass_light_004', -10, .2, hi=4200, at=.02)] + mallet('G3', .03, -4, 1.2, 1500) + mallet('D4', .03, -5, 1.2, 1700) + notes(('Bb4', 'D5', 'G5'), .12, .12, -5, .7)], -22, room=(.20, 1.3), hp=70, pitch=0, gap=.3, voices=1)
add('croak', [[x for t, r in ((0, 1.0), (.24, .92)) for x in (dict(cut(f'creak{k}', 0, .17, rate=round(.62 * r, 3), hi=650, at=t, env=(.02, .07, .08, 1.6)), drive=1), dict(wave='triangle', freq=[[0, 210 * r], [.17, 165 * r]], at=[t], gain_db=-7, env=dict(attack=.02, hold=.08, release=.07, curve=1.6), vibrato=dict(rate=24, depth=.7), filters=[dict(type='lowpass', cutoff=800)]))] for k in (3, 2)], -27, room=(.14, .8), hp=90, pitch=.04, gap=.3, voices=1)      # the heron
add('bloom', [[cut('cloth1', -5, 1.2, rate=.5, hi=2200, env=(.3, .5, .4, 1.4)), cut(f'{GR}2', -9, .6, rate=.8, lo=300, hi=4600, at=.2)] + [x for t, n in ((0, 'G4'), (.30, 'Bb4'), (.60, 'D5'), (.90, 'G5'), (1.35, 'F5'), (1.65, 'G5'), (1.95, 'Bb5'), (2.4, 'G5')) for x in chime(n, t, -4, -7, 1.1 if t < 2.4 else 2.2, 2400, t == 2.4, 4000)] + chord(('G2', 'D3', 'Bb3'), 0, -8) + chord(('Bb2', 'F3', 'D4'), .90, -8) + chord(('C3', 'G3', 'Eb4'), 1.35, -10) + chord(('G2', 'G3', 'D4', 'Bb4'), 2.4, -5)], -20, room=(.24, 1.6), hp=55, pitch=0, gap=1, voices=1)

# ---------------------------------------------------------------- the air of each season, barely there
def drops(z):
    R = np.random.default_rng(5); n = len(z); y = z * .55
    for _ in range(16): f = R.uniform(260, 620); L = int(R.uniform(.03, .06) * SR); t = np.arange(L) / SR; c = np.sin(2 * np.pi * (f * t + f * .9 / 2 * t * t / t[-1])) * np.clip(np.sin(np.pi * t / t[-1]), 0, 1) ** 1.5 * np.abs(z).mean() * R.uniform(1.0, 2.6); i = (np.arange(L) + R.integers(n)) % n; np.add.at(y, i, c)
    return y
woven('air_0', weave([(f'{GR}0', 0), (f'{GR}2', 0), (f'{GR}3', 0)], 8.0, 7, 350, 4200, -40, 3, size=(.15, .4), pitch=(.8, 1.2)), bus='Ambience')
woven('air_1', weave([('cloth1', 0), ('cloth2', 0)], 8.0, 24, 150, 900, -38, 4, size=(.2, .5), pitch=(.5, .8), extra=drops), bus='Ambience')
woven('air_2', weave([(f'{GR}1', 0), (f'{GR}4', 0), ('cloth4', 0)], 8.0, 30, 160, 2600, -37, 5, size=(.12, .4), pitch=(.6, 1.0), level=[(0, .4), (2, 1), (4, .35), (6, .8), (8, .4)]), bus='Ambience')
woven('air_3', weave([('cloth1', 0), ('cloth3', 0)], 8.0, 36, 100, 700, -38, 6, size=(.25, .5), pitch=(.4, .65), level=[(0, .7), (3, 1), (5, .5), (8, .7)]), bus='Ambience')
SAYS = dict(turn='換季', tick='已經是這一季', grass='走在草地', snow='走在雪地', crisp='走在落葉', stone='走在石頭', ice='走在冰上', wood='走在木板', tile='走在瓦片', leaf='走在荷葉', jump='跳', land='落地', splash='掉進池塘', back='被撈回岸邊', sprout='藤蔓冒出葉子（越高音越高）', lift='荷葉升起', whoosh='大風吹過', rumble='石磨轉動', thud='石頭落定', petal='拿到花瓣', petal_back='花瓣飄回石座', slot='花瓣放進石座', croak='阿鷺說話', bloom='櫻花盛開', air='四季的空氣（循環，很小聲）')
if __name__ == '__main__': finish(__file__, 'Garden', SAYS)
