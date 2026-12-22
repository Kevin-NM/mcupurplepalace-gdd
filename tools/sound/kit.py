# What every level's sound recipe shares: cutting Kenney's recordings, playing struck tin and glass in tune, and rendering with the game-sfx skill.
# A recipe (tools/sound/<level>/make.py) does "from kit import *", calls add(...) for each sound and ends with render(__file__, '<folder>', SAYS).
import json, os, shutil, subprocess, sys, glob
ROOT = os.path.abspath(os.path.dirname(os.path.abspath(__file__)) + '/../..')
SFX = os.environ.get('GAME_SFX', os.path.expanduser('~/.agents/library/skills/game-sfx/scripts/sfx.py')); RAW = ROOT + '/local_test/AudioSource/Kenney/src'
P = {}; NAMES = {}; used = set()
PACK = {'card': 'casino-audio', 'book': 'rpg-audio', 'clot': 'rpg-audio', 'meta': 'rpg-audio', 'foot': 'impact-sounds', 'impa': 'impact-sounds', 'swit': 'ui-audio', 'crea': 'rpg-audio', 'chip': 'casino-audio', 'dice': 'casino-audio', 'die-': 'casino-audio', 'door': 'rpg-audio', 'drop': 'rpg-audio', 'draw': 'rpg-audio', 'belt': 'rpg-audio', 'chop': 'rpg-audio', 'hand': 'rpg-audio'}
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
def phrase(ns, step, ring=.8): return [x for i, n in enumerate(ns) if n for x in chime(n, i * step, -1.5 if i < len(ns) - 1 else 0, -7, ring if i < len(ns) - 1 else ring * 1.7, 2800, True)]
def chord(ns, at, gain=-7): return [x for n in ns for x in mallet(n, at, gain, 1.3, 1800)]

def render(recipe, folder, says, loops=None):
    """loops: {name: function(path)} for sounds that are woven instead of patched"""
    HERE = os.path.dirname(os.path.abspath(recipe)); OUT = f'{ROOT}/Starter/Assets/Sound/Resources/Sound/{folder}'; loops = loops or {}
    for n, q in P.items(): q['description'] = says.get(n.rsplit('_', 1)[0]) or says[n.split('_')[0]]
    only = sys.argv[1:]; os.makedirs(HERE + '/patches', exist_ok=True); os.makedirs(OUT, exist_ok=True); os.makedirs(HERE + '/kenney', exist_ok=True)
    for old in glob.glob(HERE + '/kenney/*.ogg'): os.path.basename(old)[:-4] in used or os.remove(old)
    for f in used:
        d = f'{HERE}/kenney/{f}.ogg'
        if not os.path.exists(d): shutil.copy(f'{RAW}/{pack(f)}/Audio/{f}.ogg', d)
    for old in glob.glob(HERE + '/patches/*.json'): os.path.basename(old)[:-5] in P or os.remove(old)
    for n, q in P.items(): json.dump(q, open(f'{HERE}/patches/{n}.json', 'w', encoding='utf8'), indent=1)
    if only == ['json']: return
    todo = [n for n in P if not only or n.rsplit('_', 1)[0] in only]; jobs = [todo[i::8] for i in range(8)]
    ps = [subprocess.Popen([sys.executable, SFX, *[f'{HERE}/patches/{n}.json' for n in j], '-o', OUT], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding='utf8') for j in jobs if j]; log = ''.join(p.communicate()[0] for p in ps)
    open(f'{ROOT}/local_test/sound-{folder.lower()}.log', 'w', encoding='utf8').write(log)
    for n, f in loops.items(): (not only or n in only) and f(f'{OUT}/{n}_01.wav')
    for f in glob.glob(OUT + '/*.wav'): os.path.basename(f)[:-4] in P or os.path.basename(f)[:-7] in loops or os.remove(f)
    json.dump(dict(sounds=list(NAMES.values())), open(OUT + '/sounds.json', 'w', encoding='utf8'), indent=1); print(len(NAMES), 'sounds', len(P) + len(loops), 'files'); print('\n'.join(l for l in log.splitlines() if 'FAIL' in l or 'WARN' in l or 'rror' in l))
