# Level 02 sound effects: small things sticking to a ball, and the ball itself. Everything you can touch is cut from Kenney's CC0 recordings; the few notes
# (chain, growth, stage, ending) are struck tin and glass tuned to F major pentatonic, the key of the level's music.
#   python tools/sound/design/make.py [name ...]
import os, sys
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from kit import *
import numpy as np
F_ = 'F major pentatonic'; W = 'impactWood_'; S = 'impactSoft_'
def stick(k, gain=-9): return smp(f'{S}medium_00{k % 5}', gain, length=.09, hi=420, env=(.001, .03, .055, 2))                # the soft press of something being taken up, the same under every material
def picks(name, takes, lufs=-27, lo=140, **k): add(name, [t + [stick(i)] for i, t in enumerate(takes)], lufs, hp=lo, pitch=.05, gain=1.4, gap=.045, voices=3, **k)
E = (.001, .04, .07, 1.8)
def on(f, skip=0.):
    """where the recording really starts, so nothing answers late"""
    import soundfile as sf
    d, r = sf.read(f'{RAW}/{pack(f)}/Audio/{f}.ogg'); d = np.abs(d.mean(1) if d.ndim > 1 else d); return round(max(0, int(np.flatnonzero(d > d.max() * .12)[0]) / r - .003) + skip, 4)
# ---------------------------------------------------------------- picking up, one voice per material. short and small: it is heard four hundred times
picks('pick_paper', [[smp(c, 0, start=s, length=.12, lo=300, hi=5200, env=E)] for c, s in (('card-place-1', .12), ('card-place-2', .19), ('card-place-4', .325), ('card-slide-4', .022), ('card-slide-6', .160), ('bookPlace2', .034), ('bookPlace3', .013))])
picks('pick_wood', [[smp(f'impactPlank_medium_00{k}', 0, start=on(f'impactPlank_medium_00{k}'), length=.18, lo=130, hi=5600, env=(.001, .07, .10, 1.6)), smp(f'die-throw-{k % 4 + 1}', -5, start=on(f'die-throw-{k % 4 + 1}'), length=.14, lo=150, hi=4200, env=(.001, .05, .09, 1.6))] for k in range(5)] + [[smp('chop', 0, start=on('chop'), length=.18, lo=120, hi=6000, env=(.001, .06, .11, 1.6))], [smp('die-throw-4', 0, start=on('die-throw-4'), length=.16, lo=120, hi=4200, env=(.001, .06, .10, 1.6)), smp(f'{W}light_002', -6, length=.16, hi=4200, env=(.001, .05, .10, 1.8))]])
picks('pick_metal', [[smp(f, 0, start=on(f), length=.20, lo=160, hi=h, env=(.001, .08, .12, 1.7))] for f, h in (('metalClick', 5200), ('metalLatch', 5200), ('metalPot1', 3600), ('metalPot2', 3600), ('metalPot3', 3600))] + [[smp('handleCoins', 0, start=on('handleCoins'), length=.18, lo=200, hi=3800, env=(.001, .08, .10, 1.7))]])
picks('pick_cloth', [[smp(c, 0, start=s, length=.15, lo=180, hi=2800, env=(.004, .06, .08, 1.6))] for c, s in (('cloth1', .07), ('cloth2', .06), ('cloth3', .02), ('cloth4', .015))] + [[smp('dropLeather', 0, length=.15, hi=2400, env=(.002, .06, .08, 1.6))]])
picks('pick_plastic', [[smp(f'chip-lay-{k}', 0, start=on(f'chip-lay-{k}'), length=.11, lo=300, hi=4400, env=E)] for k in (1, 2, 3)] + [[smp(f'die-throw-{k}', 0, start=on(f'die-throw-{k}'), length=.11, lo=300, hi=4200, env=E)] for k in (1, 2, 3)])
picks('pick_glass', [[smp(f'impactGlass_light_00{k}', 0, length=.24, lo=200, hi=6500, env=(.001, .05, .18, 2.0)), smp(f'impactPlate_light_00{k}', -3, length=.18, hi=4600, env=(.001, .05, .12, 1.8)), smp(f'impactGeneric_light_00{k}', -8, length=.12, hi=4000, env=E)] for k in range(5)])
picks('pick_rubber', [[smp(f'impactPunch_medium_00{k}', 0, length=.12, lo=90, hi=1500, env=E)] for k in range(5)], lo=80)
picks('pick_leaf', [[smp(f'footstep_grass_00{k}', 0, start=on(f'footstep_grass_00{k}'), length=.26, lo=140, hi=9000, env=(.002, .12, .13, 1.5)), smp(c, -5, start=s, length=.16, lo=200, hi=6000, env=(.003, .06, .09, 1.6))] for k, (c, s) in enumerate((('cloth1', .07), ('card-slide-4', .022), ('cloth2', .06), ('card-slide-6', .16), ('cloth4', .015)))])
add('pick_big', [[smp(f'{W}medium_00{k}', -2, length=.20, hi=1900), smp(f'{S}heavy_00{k}', 0, length=.24, hi=360, env=(.002, .08, .15, 2)), smp(f'impactPlank_medium_00{k}', -7, length=.18, hi=2200)] for k in range(5)], -24, room=(.05, .3), hp=50, pitch=.04, gap=.14, voices=2)
# ---------------------------------------------------------------- the ball against the world
add('bump', [[smp(f'impactPunch_medium_00{k}', 0, hi=1200, length=.18, env=(.002, .05, .12, 2)), smp(f'{W}light_00{k}', -10, hi=1500)] for k in range(5)], -27, room=(.04, .25), hp=60, pitch=.05, gain=1.2, gap=.18)
add('boing', [[smp(f'impactPunch_heavy_00{a}', 0, hi=1100, length=.24, env=(.002, .07, .16, 2)), smp(f'impactTin_medium_00{b}', -5, rate=r, lo=140, hi=1900, length=.42, env=(.002, .06, .34, 2.4)), smp(f'{S}heavy_00{a}', -4, length=.22, hi=280)] for a, b, r in ((0, 1, .42), (1, 2, .384), (2, 0, .35), (4, 3, .37))], -23, room=(.08, .35), hp=60, pitch=.03, gap=.25)          # a hollow, slightly silly "bonk"
add('lose', [[smp(a, 0, start=on(a), length=.42, lo=260, hi=4200, env=(.002, .20, .20, 1.5)), smp(b, -4, start=s, length=.14, hi=4600, at=[.10]), smp(f'{W}light_00{k}', -6, hi=2600, at=[.20]), smp(f'{W}light_00{k + 1}', -9, hi=2400, at=[.31])] for a, b, s, k in (('dice-throw-1', 'card-place-1', .12, 0), ('dice-throw-2', 'card-place-2', .19, 1), ('dice-throw-3', 'card-place-4', .325, 2))], -25, room=(.05, .3), hp=110, gap=.3)
add('land', [[smp(f'{S}heavy_00{k}', 0, length=.26, hi=420, env=(.002, .09, .16, 2)), smp(f'impactPlank_medium_00{k}', -8, length=.18, hi=1700), smp(f'bookPlace{k % 3 + 1}', -10, start=(.026, .034, .013)[k % 3], length=.13, hi=3000)] for k in range(4)], -25, room=(.06, .3), hp=45, pitch=.04, gap=.2)
add('dash', [[smp(a, 0, start=on(a), length=.34, rate=.86, lo=200, hi=3000, env=(.006, .13, .18, 1.5)), smp(b, -8, start=on(b), length=.26, lo=400, hi=3600, env=(.006, .10, .13, 1.5))] for a, b in (('cloth3', 'card-slide-3'), ('cloth1', 'card-slide-7'), ('cloth4', 'card-slide-8'))], -26, room=(.05, .3), hp=130, gap=.3)
add('rescue', [[smp('card-fan-1', 0, start=.50, length=.22, lo=200, hi=5000, env=(.004, .10, .11, 1.5)), smp('cloth1', -3, start=.06, length=.34, rate=.8, hi=2600, env=(.02, .14, .18, 1.5)), smp(f'{S}heavy_001', -4, length=.24, hi=360, at=[.55])], [smp('card-fan-2', 0, start=on('card-fan-2'), length=.24, lo=200, hi=5000, env=(.004, .10, .13, 1.5)), smp('cloth3', -3, start=.02, length=.34, rate=.8, hi=2600, env=(.02, .14, .18, 1.5)), smp(f'{S}heavy_002', -4, length=.24, hi=360, at=[.55])]], -26, room=(.06, .35), hp=60, gap=.5)
add('gate', [[smp('doorOpen_1', 0, hi=3600), smp('metalLatch', -4, start=.039, length=.12, hi=5000), smp('creak2', -11, start=.05, length=.60, hi=2600, env=(.05, .30, .25, 1.5), at=[.16])]], -23, room=(.14, .7), hp=70, gap=1)
add('uproot', [[smp('creak1', 0, start=on('creak1'), rate=.52, hi=2200, length=.80, env=(.006, .45, .30, 1.4)), smp('impactMining_001', -4, hi=2600, at=[.42]), smp('impactMining_003', -3, hi=2600, at=[.66]), smp('impactPlank_medium_002', -2, rate=.6, hi=1800, at=[.95]), smp(f'{S}heavy_002', 0, rate=.7, hi=300, at=[.95]), smp('dice-throw-2', -13, start=.02, length=.40, hi=3200, at=[1.0])]], -20, room=(.14, .8), hp=40, gap=1)
# ---------------------------------------------------------------- notes, all in the key of the music
SCALE = ('F4', 'G4', 'A4', 'C5', 'D5', 'F5', 'G5', 'A5')
for i, n in enumerate(SCALE): add(f'note_{i}', [chime(n, 0, -2, -9, .30, 2200, True, 3800)], -31, room=(.10, .45), hp=180, key=F_, bus='Interface', pitch=0, gain=.4, gap=.05, voices=2)          # the quiet ladder under a run of pick-ups
def run(ns, step, ring=.45): return [x for i, n in enumerate(ns) for x in chime(n, i * step, -2 if i < len(ns) - 1 else 0, -7, ring if i < len(ns) - 1 else ring * 1.8, 2600, True, 4600)]
add('start', [run(('C5', 'F5'), .11) + [tap(1, 0), tap(2, .11)]], -26, room=(.10, .45), hp=150, key=F_, bus='Interface', pitch=0, gain=0, gap=.5)
add('grow', [run(a, .085) + [tap(i, 0, -12)] for i, a in enumerate((('A4', 'C5', 'F5'), ('C5', 'D5', 'G5')))], -25, room=(.12, .55), hp=150, key=F_, pitch=0, gain=.3, gap=.4)
add('open', [run(('F4', 'A4', 'C5', 'F5'), .10) + [smp('metalLatch', -9, start=.039, length=.11, hi=5000)]], -24, room=(.14, .6), hp=130, key=F_, pitch=0, gain=0, gap=1)
add('stage', [phrase(('F4', 'A4', 'C5', 'D5', 'F5'), .11) + chord(('F3', 'C4', 'A4'), .44) + [tap(0, .44, -10)]], -21, room=(.16, .9), hp=80, key=F_, pitch=0, gain=0, gap=1)
add('late', [chime('C5', 0, 0, -4, .5, 1500, True, 2100) + chime('A4', .22, -1, -4, .5, 1400, True, 1900) + chime('F4', .46, -1, -3, .9, 1200, True, 1700) + [smp(f'{S}heavy_000', -6, hi=300, at=[.46])]], -24, room=(.16, .8), hp=90, key=F_, pitch=0, gain=0, gap=1)
add('purify', [[smp('cloth1', 0, start=on('cloth1'), length=.46, rate=.5, hi=2400, env=(.02, .40, .40, 1.4)), smp('card-shuffle', -8, start=.142, length=.60, lo=500, hi=5200, env=(.05, .30, .25, 1.4), at=[.10])] + [x for i, n in enumerate(('F4', 'C5', 'D5', 'F5', 'A5')) for x in chime(n, .10 + i * .07, -6, -8, 1.0, 2600, False, 4400)] + chord(('F3', 'C4', 'A4'), .10, -9)], -20, room=(.22, 1.2), hp=70, key=F_, pitch=0, gain=0, gap=1)
add('fanfare', [phrase(('C5', 'C5', 'D5', 'F5', 'D5', 'F5', 'G5', 'F5', 'A5'), .155, .9) + chord(('F3', 'C4', 'A4'), 0, -8) + chord(('D3', 'A3', 'F4'), .62, -8) + chord(('C3', 'G3', 'D4'), .93, -9) + chord(('F2', 'F3', 'C4', 'A4', 'C5'), 1.24, -5) + [tap(0, 0, -12), tap(1, .62, -12), tap(2, 1.24, -9)]], -18, room=(.18, 1.1), hp=60, key=F_, pitch=0, gain=0, gap=1)

# ---------------------------------------------------------------- rolling: hundreds of small real contacts woven into a loop, no hiss
def weave(grains, seconds, rate, lo, hi, lufs, seed, swing):
    import soundfile as sf
    from scipy.signal import butter, sosfiltfilt, resample_poly
    def make(path):
        SR = 44100; n = int(seconds * SR); y = np.zeros(n); R = np.random.default_rng(seed); cuts = []
        for f, g in grains:
            used.add(f); d, r = sf.read(f'{RAW}/{pack(f)}/Audio/{f}.ogg'); d = d.mean(1) if d.ndim > 1 else d; d = resample_poly(d, SR, r) if r != SR else d; k = np.flatnonzero(np.abs(d) > np.abs(d).max() * .08); d = d[max(0, k[0] - 60):k[-1]]; cuts.append((d / np.sqrt((d ** 2).mean() + 1e-9), g))
        t = 0.
        while t < seconds:                                                                                   # each contact is a different piece of a recording at a slightly different speed
            d, g = cuts[R.integers(len(cuts))]; L = int(R.uniform(.08, .19) * SR); a = R.integers(0, max(1, len(d) - L)); c = d[a:a + L]; q = R.uniform(.72, 1.10); c = np.interp(np.arange(0, len(c), q), np.arange(len(c)), c); e = np.sin(np.pi * np.linspace(0, 1, len(c)) ** .6) ** 1.5; beat = 1 + swing * np.sin(2 * np.pi * t / seconds * round(seconds * 2.2)); i = (np.arange(len(c)) + int(t * SR)) % n; np.add.at(y, i, c * e * 10 ** (g / 20) * R.uniform(.35, 1) * beat); t += R.exponential(1 / rate)
        s = butter(2, (lo, hi), 'band', fs=SR, output='sos'); z = sosfiltfilt(s, np.tile(y, 3))[n:2 * n]; z = np.tanh(z / np.sqrt((z ** 2).mean()) * .16) * .5; sf.write(path, z, SR, 'PCM_16')
        r = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-stream_loop', '3', '-i', path, '-af', 'ebur128', '-f', 'null', '-'], capture_output=True, text=True, encoding='utf8').stderr; now = float(r.rsplit('I:', 1)[1].split()[0]); z = z * 10 ** ((lufs - now) / 20); sf.write(path, np.clip(z, -.9, .9), SR, 'PCM_16'); print(f'{os.path.basename(path)}: {seconds} s loop, {now:.1f} -> {lufs} LUFS, seam {abs(z[0] - z[-1]):.4f}, usual step {np.abs(np.diff(z)).mean():.4f}')
    return make
LOOPS = dict(roll_small=weave([('card-slide-1', -4), ('card-slide-2', -4), ('card-slide-5', -4), ('card-shove-1', -5), (f'{W}light_000', -10), (f'{W}light_003', -10), ('bookPlace1', -6)], 4.0, 40, 140, 4200, -30, 3, .22),
             roll_big=weave([('footstep_concrete_000', -4), ('footstep_concrete_002', -4), ('footstep_concrete_004', -4), ('footstep_carpet_001', -3), ('footstep_carpet_003', -3), (f'{S}heavy_001', -5), (f'{S}heavy_003', -5), ('footstep_wood_002', -8)], 5.0, 30, 55, 2600, -27, 4, .30))
for n in LOOPS: NAMES[n] = dict(name=n, clips=[f'{n}_01'], bus='Effects', volume=1, pitch=0, gain=0, gap=0, voices=1)
for f in ('card-slide-1', 'card-slide-2', 'card-slide-5', 'card-shove-1', f'{W}light_000', f'{W}light_003', 'bookPlace1', 'footstep_concrete_000', 'footstep_concrete_002', 'footstep_concrete_004', 'footstep_carpet_001', 'footstep_carpet_003', f'{S}heavy_001', f'{S}heavy_003', 'footstep_wood_002'): used.add(f)

SAYS = dict(pick_paper='黏上紙類', pick_wood='黏上木頭', pick_metal='黏上金屬', pick_cloth='黏上布料、人和動物', pick_plastic='黏上塑膠', pick_glass='黏上玻璃、陶、石膏', pick_rubber='黏上橡膠', pick_leaf='黏上植物', pick_big='黏上和球差不多大的東西', bump='撞到牆', boing='撞到還太大的東西', lose='掉了幾件', land='落地', dash='衝刺', rescue='被卡住時跳出來', gate='大門打開', uproot='紫霧雕塑被拔起來',
            start='開始滾', grow='大了一截', open='夠大了，可以去下一段', stage='進到下一段', late='時間到', purify='紫霧散掉', fanfare='整關淨化完成', note='連續黏到時的音階')
if __name__ == '__main__': render(__file__, 'Design', SAYS, LOOPS)
