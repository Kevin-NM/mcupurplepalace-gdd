# Extra hands for the recipes of 06, 07, 08 and later levels, next to kit.py (which stays as it is): cuts that find their own start, and sounds woven from
# dozens of short pieces of real recordings (friction, ropes, motors, breath) as loops or as one-shots with a shape. No noise generator is used anywhere.
#   from weave import *      then cut(...) and add(...) as in kit.py, and WOVEN['name'] = weave(...) / shot(...) handed to render(..., loops=WOVEN)
from kit import *
import kit, functools
import numpy as np, soundfile as sf
kit.PACK.update({'knif': 'rpg-audio'})
kit.midi = lambda n: STEP[n[0]] + ('#' in n) - ('b' in n) + 12 * (int(n[-1]) + 1)          # chime() in the keys that have sharps or flats
SR = 44100; WOVEN = {}
sys.path.insert(0, os.path.dirname(SFX))

@functools.lru_cache(None)
def raw(f):
    d, r = sf.read(f'{RAW}/{pack(f)}/Audio/{f}.ogg'); d = d.mean(1) if d.ndim > 1 else d
    if r != SR:
        from scipy.signal import resample_poly
        d = resample_poly(d, SR, r)
    return d
@functools.lru_cache(None)
def on(f, k=.12):
    """where the recording really starts, in seconds"""
    d = np.abs(raw(f)); return round(max(0, int(np.flatnonzero(d > d.max() * k)[0]) / SR - .003), 4)
def cut(f, gain=0, length=None, skip=0., at=0., **k):
    """smp() that starts where the sound starts. at is one time in seconds"""
    return smp(f, gain, start=round(on(f) + skip, 4), length=length, at=[at] if at else None, **k)
def snap(f, gain=0, length=None, at=0., **k):
    """cut() from just before the loudest moment, so several recordings land as one hit instead of a stutter"""
    d = np.abs(raw(f)); return smp(f, gain, start=round(max(0, int(d.argmax()) / SR - .002), 4), length=length, at=[at] if at else None, **k)
def tail(length, hold=.35, attack=.002, curve=1.8): return (attack, round(length * hold, 4), round(length * (1 - hold) - attack, 4), curve)

def curve(points, n, seconds):
    """[(t, v), ...] -> one value per sample; a number stays the same all the way"""
    if not isinstance(points, (list, tuple)): return np.full(n, float(points))
    t, v = zip(*points); return np.interp(np.arange(n) / n * seconds, t, v)
def strew(grains, seconds, rate, seed, size, pitch, loop, even, level, warp, early=1):
    """lay pieces of the recordings one after another. rate: pieces a second (number or curve). even: 0 random, 1 like clockwork"""
    n = int(seconds * SR); y = np.zeros(n + SR); R = np.random.default_rng(seed); cuts = []; rt = curve(rate, 400, seconds); lv = curve(level, 400, seconds); wp = curve(warp, 400, seconds)
    for f, g in grains:
        kit.used.add(f); d = raw(f); k = np.flatnonzero(np.abs(d) > np.abs(d).max() * .08); d = d[max(0, k[0] - 40):k[-1]]; cuts.append((d / np.sqrt((d ** 2).mean() + 1e-9), g))
    t = 0.
    while t < seconds:
        j = min(399, int(t / seconds * 400)); d, g = cuts[R.integers(len(cuts))]; L = int(R.uniform(*size) * SR); a = 0 if even > .5 else R.integers(0, max(1, int((len(d) - L) * early))); c = d[a:a + L]; q = R.uniform(*pitch) * wp[j]
        c = np.interp(np.arange(0, max(2, len(c) - 1), q), np.arange(len(c)), c); u = np.linspace(0, 1, len(c)); e = np.minimum(1, u * len(c) / 60) * (1 - u) ** 1.6 if even > .5 else np.sin(np.pi * u ** .6) ** 1.5
        i = np.arange(len(c)) + int(t * SR); i = i % n if loop else np.minimum(i, len(y) - 1); np.add.at(y, i, c * e * 10 ** (g / 20) * R.uniform(.55 if even > .5 else .35, 1) * lv[j]); t += ((1 - even) * R.exponential(1) + even * R.uniform(.92, 1.08)) / rt[j]
    return y[:n]
def band(y, lo, hi, loop):
    from scipy.signal import butter, sosfiltfilt
    s = butter(2, (lo, hi), 'band', fs=SR, output='sos'); n = len(y); return sosfiltfilt(s, np.tile(y, 3))[n:2 * n] if loop else sosfiltfilt(s, y)
def soften(z, much=.16): return np.tanh(z / (np.sqrt((z ** 2).mean()) + 1e-9) * much)
def weave(grains, seconds, rate, lo, hi, lufs, seed=1, size=(.08, .19), pitch=(.72, 1.10), even=0, level=1, extra=None, early=1, flat=0):
    """a seamless loop. extra(y) can add something with the same length"""
    def make(path):
        z = soften(band(strew(grains, seconds, rate, seed, size, pitch, True, even, level, 1, early), lo, hi, True))
        if extra: z = extra(z)
        if flat:                                                                          # ride the level so a steady sound has no holes: flat is the window in seconds
            from scipy.signal import fftconvolve
            k = int(flat * SR); w = np.hanning(k) / np.hanning(k).sum(); e = np.sqrt(np.maximum(0, fftconvolve(np.tile(z ** 2, 3), w, 'same')[len(z):2 * len(z)])); z = z / np.maximum(e, e.max() * .12)
        sf.write(path, z * .5, SR, 'PCM_16'); r = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-stream_loop', '4', '-i', path, '-af', 'ebur128', '-f', 'null', '-'], capture_output=True, text=True, encoding='utf8').stderr
        now = float(r.rsplit('I:', 1)[1].split()[0]); z = z * .5 * 10 ** ((lufs - now) / 20); sf.write(path, np.clip(z, -.9, .9), SR, 'PCM_16'); print(f'{os.path.basename(path)}: {seconds} s loop, {lufs} LUFS, peak {np.abs(z).max():.2f}, seam {abs(z[0] - z[-1]):.4f}, usual step {np.abs(np.diff(z)).mean():.4f}')
    return make
def shot(grains, seconds, rate, lo, hi, lufs, level, seed=1, size=(.05, .12), pitch=(.8, 1.15), even=0, warp=1, room=None, also=(), trim=False):
    """a one-shot with a shape: level and warp (playback speed) are curves over its length. also: [(recording, start in s, gain dB, speed, lowpass)] laid on top as they are"""
    def make(path):
        import doctor, sfx
        y = strew(grains, seconds, rate, seed, size, pitch, False, even, level, warp); y = soften(band(y, lo, hi, False), .22); y /= np.abs(y).max() + 1e-9
        for f, at, g, q, top in also:
            from scipy.signal import butter, sosfiltfilt
            kit.used.add(f); d = raw(f)[int(on(f) * SR):]; d = np.interp(np.arange(0, len(d) - 1, q), np.arange(len(d)), d); d = sosfiltfilt(butter(2, top, fs=SR, output='sos'), d); d = d / np.abs(d).max() * 10 ** (g / 20); i = int(at * SR)
            if len(y) < i + len(d): y = np.pad(y, (0, i + len(d) - len(y)))
            y[i:i + len(d)] += d
        if trim: y = y[:int(seconds * SR)]                                              # nothing on top may ring past the end
        k = int(.05 * SR); y[-k:] *= np.linspace(1, 0, k) ** 1.5; y[:40] *= np.linspace(0, 1, 40)
        if room: y = np.asarray(sfx.reverb(list(y), *room)); a = np.flatnonzero(np.abs(y) > np.abs(y).max() * .002)[-1] + 1; y = y[:a]; k = min(len(y), 1200); y[-k:] *= np.linspace(1, 0, k)
        y = y * 10 ** ((lufs - doctor.loudness(list(y), SR)) / 20); top = 10 ** (-4 / 20)
        if np.abs(y).max() > top: y = np.asarray(sfx.limit(list(y), top))
        sf.write(path, y, SR, 'PCM_16'); print(f'{os.path.basename(path)}: {len(y) / SR:.2f} s, {doctor.loudness(list(y), SR):.1f} LUFS, peak {np.abs(y).max():.2f}')
    return make
def woven(name, make, bus='Effects', gap=0, voices=1, pitch=0, gain=0, loop=True):
    """register one or several woven files under a name. a list makes several takes"""
    makes = make if isinstance(make, list) else [make]
    for i, m in enumerate(makes, 1): WOVEN[f'{name}_{i:02d}'] = m
    NAMES[name] = dict(name=name, clips=[f'{name}_{i:02d}' for i in range(1, len(makes) + 1)], bus=bus, volume=1, pitch=pitch, gain=gain, gap=gap, voices=voices)

def finish(recipe, folder, says):
    """kit.render knows one file per woven name; here every take has its own, so weave first, then render the patches around them"""
    only = [a for a in sys.argv[1:] if a != 'json']; out = f'{ROOT}/Starter/Assets/Sound/Resources/Sound/{folder}'; os.makedirs(out, exist_ok=True); names = list(WOVEN)
    if not only or any(n.rsplit('_', 1)[0] in only for n in names):
        for n in names:
            if not only or n.rsplit('_', 1)[0] in only: WOVEN[n](f'{out}/{n}.wav')
    else:                                                                                  # still note which recordings the woven ones use, or render() would drop them
        pass
    for n in names: kit.used.update(getattr(WOVEN[n], 'grains', ()))
    render(recipe, folder, says, {n.rsplit('_', 1)[0]: (lambda p: None) for n in names})
_weave, _shot = weave, shot
def weave(grains, *a, **k): m = _weave(grains, *a, **k); m.grains = [f for f, _ in grains]; return m
def shot(grains, *a, **k): m = _shot(grains, *a, **k); m.grains = [f for f, _ in grains] + [x[0] for x in k.get('also', ())]; return m
THROAT = [('doorOpen_2', 0), ('doorOpen_1', 0), ('doorClose_2', -1), ('impactPunch_medium_000', -1), ('drawKnife3', -2), ('creak3', -4), ('footstep_wood_003', -2)]
def snarl(seconds, level, lufs, seed=1, rate=27, warp=1, hi=1500, lo=75, **k):
    """a creature without a creature recording: dull doors and knocks fired some 27 times a second, the way a rolled r works. rate and warp falling = angry, rising = afraid"""
    return shot(THROAT, seconds, rate, lo, hi, lufs, level, seed=seed, size=(.045, .075), pitch=(.62, .80), even=.82, warp=warp, **k)
