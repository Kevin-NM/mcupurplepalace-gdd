# Level 01 sound effects. Real contact sounds are cut and layered from Kenney's CC0 recordings (tools/sound/info/kenney), interface and rule sounds are
# designed in G major pentatonic so they sit on the level's own music. Every variant is its own patch, so each one is a different real hit.
#   python tools/sound/info/make.py [name ...]      writes patches/*.json, renders them with the game-sfx skill into Starter/Assets/Sound/Resources/Sound/Info
import json, os, shutil, subprocess, sys, glob
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../../..'); OUT = ROOT + '/Starter/Assets/Sound/Resources/Sound/Info'
SFX = os.environ.get('GAME_SFX', os.path.expanduser('~/.agents/library/skills/game-sfx/scripts/sfx.py')); RAW = ROOT + '/local_test/AudioSource/Kenney/src'
P = {}; NAMES = {}; used = set()
PACK = {'card': 'casino-audio', 'book': 'rpg-audio', 'clot': 'rpg-audio', 'meta': 'rpg-audio', 'foot': 'impact-sounds', 'impa': 'impact-sounds', 'swit': 'ui-audio', 'crea': 'rpg-audio'}
pack = lambda f: 'rpg-audio' if f.startswith('footstep0') else PACK[f[:4]]
def smp(f, gain=0, start=0., length=None, rate=1., lo=None, hi=None, env=None, at=None):
    """one cut of a recording. lo / hi are the filters, start skips the silence in front"""
    used.add(f); d = dict(wave='sample', file=f'../kenney/{f}.ogg', gain_db=gain)
    if start: d['start'] = start
    if length: d['length'] = length
    if rate != 1: d['freq'] = rate
    fl = ([dict(type='highpass', cutoff=lo)] if lo else []) + ([dict(type='lowpass', cutoff=hi)] if hi else [])
    if fl: d['filters'] = fl
    if env: d['env'] = dict(zip(('attack', 'hold', 'release', 'curve'), env))
    if at: d['at'] = at
    return d
def mallet(note, at=0., gain=0, ring=.5, soft=2600, lead=False):
    """a felt mallet on a wooden bar: the voice of every rule sound"""
    d = [dict(wave='sine', freq=note, at=[at], gain_db=gain, partials=[[1, 0, 1], [3.93, -17, .30], [9.2, -30, .12]], env=dict(attack=.003, hold=.012, release=ring, curve=2.6), filters=[dict(type='lowpass', cutoff=soft)]),
         dict(wave='triangle', freq=note, at=[at], gain_db=gain - 13, env=dict(attack=.006, hold=.02, release=ring * .7, curve=2.2), filters=[dict(type='lowpass', cutoff=soft * .6)])]
    if lead: d[0]['lead'] = True
    return d
def tap(k, at=0., gain=-15): return smp(f'impactWood_light_00{k}', gain, hi=3200, at=[at])      # the real wood under a mallet note
# Struck tin and glass from the recordings ring on one clear note (measured, in MIDI numbers), so they can be played like the bars of a toy piano.
BARS = {'impactTin_medium_000': 75.33, 'impactTin_medium_001': 71.99, 'impactTin_medium_002': 73.51, 'impactTin_medium_003': 77.50, 'impactTin_medium_004': 76.36, 'impactGlass_medium_000': 81.42, 'impactGlass_medium_004': 81.34, 'impactGlass_medium_002': 83.01}
STEP = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11); midi = lambda n: STEP[n[0]] + 12 * (int(n[-1]) + 1)
turn = [0]
def chime(note, at=0., gain=0, body=-12, ring=.5, soft=2400, lead=False, hi=5200):
    """a recorded tin or glass bar, retuned a few semitones to the wanted note, over a quiet felt body"""
    near = sorted(BARS, key=lambda f: abs(BARS[f] - midi(note))); turn[0] += 1; f = near[turn[0] % 2]
    d = smp(f, gain, rate=round(2 ** ((midi(note) - BARS[f]) / 12), 5), lo=180, hi=hi, at=[at]); return [d] + mallet(note, at, gain + body, ring, soft, lead)
def add(name, takes, lufs, room=None, hp=60, bus='Effects', volume=1, pitch=.03, gain=1., gap=.03, voices=3, key=None, limit=6, expect=None):
    for i, layers in enumerate(takes, 1):
        m = dict(lufs=lufs, peak_db=-1.5, highpass=hp, limit_db=limit)
        if room: m['reverb'] = dict(mix=room[0], decay=room[1])
        q = dict(name=f'{name}_{i:02d}', layers=layers, master=m)
        if key: q['key'] = key
        if expect: q['expect'] = expect
        P[q['name']] = q
    NAMES[name] = dict(name=name, clips=[f'{name}_{i:02d}' for i in range(1, len(takes) + 1)], bus=bus, volume=volume, pitch=pitch, gain=gain, gap=gap, voices=voices)
STEPS = ((0, .027, 0), (1, .034, 1), (2, .015, 3), (6, .004, 0), (7, .026, 3), (8, .008, 1)); G = 'G major pentatonic'; W = 'impactWood_'; S = 'impactSoft_'

# ---------------------------------------------------------------- recorded: feet, type blocks, paper, the stamp
add('step', [[smp(f'footstep0{f}', 0, start=st, length=.13, lo=160, hi=3400, env=(.002, .05, .08, 1.8)), smp(f'footstep_carpet_00{c}', -6, hi=1200)] for f, st, c in STEPS], -29, hp=100, pitch=.05, gain=1.5, gap=.08)
add('push', [[smp(c, 0, start=s, length=l, lo=220, hi=6200, env=(.006, l - .10, .09, 1.6)), smp(f'{W}light_00{w}', -7, hi=1300), smp(f'{S}medium_00{w}', -12, hi=300)]
             for c, s, l, w in (('card-shove-1', .112, .24, 0), ('card-shove-2', .200, .22, 1), ('card-shove-3', .116, .23, 2), ('card-slide-4', .022, .20, 3), ('card-slide-7', .176, .23, 4), ('card-shove-4', .196, .24, 2))], -24, room=(.04, .25), hp=70, gain=1.2, gap=.08)
add('settle', [[smp(f'{W}light_00{k}', 0, hi=2400), smp(f'impactGeneric_light_00{4 - k}', -10, hi=1600)] for k in range(5)], -28, room=(.05, .25), hp=90, pitch=.04, gain=1.5, gap=.06)
add('push_thing', [[smp(c, 0, start=s, length=.24, lo=140, hi=3600, env=(.008, .12, .11, 1.5)), smp(f'{S}medium_00{k}', -5, hi=500)] for k, (c, s) in enumerate((('cloth1', .070), ('cloth2', .060), ('cloth4', .015), ('card-slide-8', .222)))], -25, room=(.04, .25), hp=60, gap=.08)
add('tile_land', [[smp(f'{W}medium_00{k}', 0, hi=3400), smp(f'impactPlank_medium_00{k}', -9, hi=2600), smp(f'bookPlace{k % 3 + 1}', -11, start=(.026, .034, .013)[k % 3], length=.12, lo=500, hi=6000)] for k in range(5)], -23, room=(.06, .3), hp=70, pitch=.05, gain=1.5, gap=.02, voices=5)
add('thing_land', [[smp(f'{S}medium_00{k}', 0, hi=900), smp(f'bookPlace{k % 3 + 1}', -4, start=(.026, .034, .013)[k % 3], length=.14, hi=2600)] for k in range(4)], -23, room=(.05, .3), hp=55, pitch=.04, gap=.03)
add('bump', [[smp(f'impactPunch_medium_00{k}', 0, hi=1300, length=.20, env=(.002, .06, .13, 2)), smp(f'{W}light_00{j}', -9, hi=1500)] for k, j in ((0, 1), (1, 3), (3, 0), (4, 4))], -26, room=(.04, .25), hp=70, pitch=.05, gain=1.2, gap=.12)
add('fold', [[smp('bookClose', 0, start=.066, length=.16, hi=3600), smp('card-place-1', -6, start=.12, length=.12, hi=5000)], [smp('card-shove-4', 0, start=.198, length=.22, hi=4200, env=(.002, .06, .15, 1.6)), smp('bookPlace2', -8, start=.034, length=.14, hi=2400)], [smp('bookFlip2', 0, start=.032, length=.26, lo=300, hi=5200), smp('bookPlace3', -3, start=.013, length=.14, hi=2200, at=[.09])]], -24, room=(.06, .3), hp=80, gap=.05)
add('unfold', [[smp('card-fan-1', 0, start=.500, length=.20, lo=160, hi=6000, env=(.004, .10, .09, 1.5)), smp(f'{S}medium_000', -7, hi=400, at=[.08])], [smp('cards-pack-open-1', 0, start=.356, length=.22, lo=260, hi=5600, env=(.004, .12, .11, 1.5)), smp(f'{S}medium_002', -5, hi=400, at=[.08])], [smp('bookFlip1', 0, start=.572, length=.105, lo=260, hi=5400, env=(.003, .05, .05, 1.5)), smp(f'{S}medium_003', -5, hi=400, at=[.05])]], -24, room=(.06, .3), hp=70, gap=.05)
add('page', [[smp('bookFlip1', 0, start=.365, length=.32, lo=180, hi=6500), smp('card-slide-3', -5, start=.066, length=.45, lo=300, hi=5000, env=(.004, .2, .24, 1.4))], [smp('cards-pack-take-out-2', 0, start=.040, length=.50, lo=260, hi=6000), smp('cloth1', -4, start=.070, length=.40, hi=2600)], [smp('bookFlip2', 0, start=.030, length=.34, lo=180, hi=6500), smp('card-shove-3', -3, start=.116, length=.50, lo=300, hi=5000, env=(.004, .2, .28, 1.4))]], -25, room=(.07, .35), hp=80, gap=.1)
add('page_land', [[smp(f'bookPlace{k + 1}', 0, start=(.026, .034, .013)[k], length=.18, hi=3400), smp(f'{S}heavy_00{k}', -7, length=.22, hi=260, env=(.002, .08, .13, 2))] for k in range(3)], -22, room=(.06, .3), hp=50, gap=.1)
add('stamp', [[smp(f'{W}heavy_00{a}', 0, hi=3000), smp(f'impactPlank_medium_00{b}', -5, hi=3800), smp(f'{S}heavy_00{a}', -4, length=.30, hi=300, env=(.002, .10, .19, 2)), smp(f'bookPlace{c}', -5, start=s, length=.16, hi=5200), smp('card-place-1', -12, start=.12, length=.12, lo=500, hi=5000, at=[.24])] for a, b, c, s in ((0, 0, 1, .026), (1, 2, 2, .034), (3, 4, 3, .013))], -20, room=(.10, .45), hp=42, pitch=.02, gain=.5, gap=.2)
add('screen', [[smp('metalClick', 0, start=.084, length=.24, hi=6500), smp(f'{W}light_001', -8, hi=1800)], [smp('metalLatch', 0, start=.039, length=.11, hi=6000), smp(f'{W}light_003', -8, hi=1800)]], -25, room=(.08, .35), hp=120, gap=.2)
add('sweep', [[smp('cloth1', 0, start=.060, length=.46, rate=.62, hi=2200, env=(.10, .25, .38, 1.4)), smp('cloth4', -9, start=.015, length=.34, rate=.55, lo=300, hi=3000, env=(.12, .2, .28, 1.4))], [smp('cloth3', 0, start=.020, length=.40, rate=.60, hi=2400, env=(.10, .22, .34, 1.4)), smp('cloth2', -4, start=.060, length=.28, rate=.55, lo=200, hi=2600, env=(.10, .2, .20, 1.4))]], -25, room=(.12, .6), hp=70, gap=.3)
add('undo', [[smp(c, 0, start=st, length=.095, rate=1.15, lo=380, hi=6000, env=(.002, .035, .055, 1.6)), smp(f'{W}light_00{k}', -12, lo=250, hi=1900)] for k, (c, st) in enumerate((('card-slide-4', .022), ('card-place-4', .325), ('card-place-2', .190), ('card-slide-8', .262), ('card-slide-6', .160)))], -30, hp=200, pitch=.04, gain=1.2, gap=.05)
add('restart', [[smp('card-shuffle', 0, start=.142, length=.55, lo=260, hi=6000, env=(.004, .32, .22, 1.4)), smp(f'{W}medium_001', -4, hi=2200, at=[.24])], [smp('card-shuffle', 0, start=1.382, length=.50, lo=260, hi=6000, env=(.004, .28, .21, 1.4)), smp(f'{W}medium_003', -4, hi=2200, at=[.24])]], -24, room=(.06, .3), hp=90, gap=.2)
add('deny', [[smp(f'bookPlace{a}', 0, start=(.026, .034, .013)[a - 1] + .028, length=.10, hi=1900, env=(.002, .04, .055, 2)), smp(f'bookPlace{b}', -3, start=(.026, .034, .013)[b - 1] + .012, length=.12, hi=1600, at=[.11], env=(.002, .05, .065, 2))] for a, b in ((1, 2), (2, 3), (3, 1))], -30, hp=110, bus='Interface', gap=.12)

# ---------------------------------------------------------------- designed: what the rules say, in the key of the music
add('rule_made', [chime(a, 0, -3) + chime(b, .075, -2) + chime(c, .150, 0, ring=.75, lead=True) + [tap(i, 0), tap(i + 1, .075), tap(i + 2, .150)] for i, (a, b, c) in enumerate((('D5', 'G5', 'B5'), ('B4', 'E5', 'G5'), ('D5', 'E5', 'A5')))], -23, room=(.12, .6), hp=160, key=G, pitch=0, gain=.6, gap=.1)
add('rule_broken', [chime(a, 0, 0, -5, .26, 1500, True, 2200) + chime(b, .11, -2, -5, .40, 1200, True, 1900) + [tap(i, 0, -8), smp('card-place-1', -8, start=.12, length=.12, hi=4000)] for i, (a, b) in enumerate((('B4', 'E4'), ('A4', 'D4'), ('G4', 'D4')))], -26, room=(.09, .45), hp=130, key=G, pitch=0, gain=.6, gap=.1)
add('hint', [chime(a, 0, -2, hi=3600) + chime(b, .13, 0, ring=.6, lead=True, hi=3600) for a, b in (('A4', 'D5'), ('B4', 'E5'))], -27, room=(.14, .6), hp=160, key=G, bus='Interface', pitch=0, gain=.5, gap=.2)
add('nobody', [chime('E4', 0, 0, -3, .5, 1300, True, 1800) + chime('D4', .24, -1, -3, .5, 1200, True, 1700) + chime('B3', .50, -1, -3, .9, 1000, True, 1500)], -26, room=(.16, .8), hp=100, key=G, bus='Interface', pitch=0, gain=0, gap=.5)
def phrase(ns, step, ring=.8): return [x for i, n in enumerate(ns) if n for x in chime(n, i * step, -1.5 if i < len(ns) - 1 else 0, -7, ring if i < len(ns) - 1 else ring * 1.7, 2800, True)]
def chord(ns, at, gain=-7): return [x for n in ns for x in mallet(n, at, gain, 1.3, 1800)]
add('solved', [phrase(('G4', 'B4', 'D5', 'E5', 'G5'), .105) + chord(('G3', 'D4', 'B4'), .42) + [tap(0, .42, -10)], phrase(('D5', 'B4', 'E5', 'D5', 'G5'), .105) + chord(('E3', 'B3', 'G4'), .42) + [tap(1, .42, -10)], phrase(('B4', 'D5', 'G5', 'E5', 'A5'), .105) + chord(('D3', 'A3', 'E4'), .42) + [tap(2, .42, -10)]], -20, room=(.16, .9), hp=80, key=G, pitch=0, gain=0, gap=.5)
add('fanfare', [phrase(('G4', 'B4', 'D5', 'G5', 'E5', 'D5', 'E5', 'G5', 'B5'), .17, 1.0) + chord(('G3', 'D4', 'B4'), 0, -8) + chord(('E3', 'B3', 'G4'), .68, -8) + chord(('D3', 'A3', 'E4'), 1.02, -9) + chord(('G2', 'G3', 'D4', 'B4', 'D5'), 1.36, -5) + [tap(0, 0, -12), tap(1, .68, -12), tap(2, 1.36, -9)]], -18, room=(.18, 1.1), hp=60, key=G, pitch=0, gain=0, gap=1)

SAYS = dict(step='小熊走一格', push='推字塊：木頭滑過稿紙', settle='字塊停好', push_thing='推紙箱或霧', tile_land='開場時字塊落到紙上', thing_land='開場時霧、門、箱子落下', bump='撞到推不動的東西', fold='沒有規則了，東西摺平', unfold='有了規則，東西站起來', page='稿紙滑進來或收走',
            page_land='稿紙放好', stamp='蓋「校正完成」', screen='螢幕換表情', sweep='紫霧散開', undo='按 Z 退一步', restart='按 R 整頁重來', deny='不能動時的輕敲', rule_made='句子成立', rule_broken='句子散掉', hint='按 H 問提示', nobody='場上沒有「我」', solved='解開一頁', fanfare='整關淨化完成')
for n, q in P.items(): q['description'] = SAYS[n.rsplit('_', 1)[0]]

if __name__ == '__main__':
    only = sys.argv[1:]; os.makedirs(HERE + '/patches', exist_ok=True); os.makedirs(OUT, exist_ok=True)
    for old in glob.glob(HERE + '/kenney/*.ogg'): os.path.basename(old)[:-4] in used or os.remove(old)
    for f in used:
        d = f'{HERE}/kenney/{f}.ogg'
        if not os.path.exists(d): shutil.copy(f'{RAW}/{pack(f)}/Audio/{f}.ogg', d)
    for old in glob.glob(HERE + '/patches/*.json'): os.path.basename(old)[:-5] in P or os.remove(old)
    for n, q in P.items(): json.dump(q, open(f'{HERE}/patches/{n}.json', 'w', encoding='utf8'), indent=1)
    todo = [n for n in P if not only or n.rsplit('_', 1)[0] in only]; jobs = [todo[i::8] for i in range(8)]
    ps = [subprocess.Popen([sys.executable, SFX, *[f'{HERE}/patches/{n}.json' for n in j], '-o', OUT], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding='utf8') for j in jobs if j]; log = ''.join(p.communicate()[0] for p in ps)
    open(ROOT + '/local_test/sound-info.log', 'w', encoding='utf8').write(log)
    for f in glob.glob(OUT + '/*.wav'): os.path.basename(f)[:-4] in P or os.remove(f)
    json.dump(dict(sounds=list(NAMES.values())), open(OUT + '/sounds.json', 'w', encoding='utf8'), indent=1); print(len(NAMES), 'sounds', len(P), 'files', sorted(used)[:0]); print('\n'.join(l for l in log.splitlines() if 'FAIL' in l or 'WARN' in l or 'rror' in l))
