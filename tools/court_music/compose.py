"""第 10 關《紙片大法庭》的七首配樂，全部原創。同一個「天平」動機（往下五度、再往回晃半音）貫穿全部：開庭時端正、詰問時走得急、追擊時變快、真相與勝訴轉成大調。
python tools/court_music/compose.py [名稱 ...]      -> local_test/CourtAudio/*.wav、LocalMusic/Court*.ogg（不進 Git），並印出量測。沿用 tools/stop_music/synth.py 的樂器與混音"""
import os, sys, subprocess, shutil
import numpy as np, soundfile as sf
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../..'); sys.path.insert(0, ROOT + '/tools/stop_music')
from synth import *
N = {k: v for v, k in enumerate(('C', 'C#', 'D', 'Eb', 'E', 'F', 'F#', 'G', 'G#', 'A', 'Bb', 'B'))}
def m(s): return N[s[:-1]] + 12 * (int(s[-1]) + 1)

# ---------------------------------------------------------------- 樂器
@lru_cache(None)
def pizz(n, d=.45): t = T(d); y = rich(hz(n) * (1 + .008 * np.exp(-t * 40)), len(t), [1, .55, .28, .12, .05], 5.0); return fade(y * np.exp(-t * 6) * np.minimum(1, t / .004) * .8, .01)
@lru_cache(None)
def pluck(n, d=.7, bright=5200, hold=.994):
    """大鍵琴：撥弦模型，兩條弦差一點點"""
    k = int(d * SR); out = np.zeros(k)
    for c in (0, .05):
        p = max(2, int(round(SR / hz(n + c)))); buf = np.random.default_rng(n * 7 + int(c * 100)).uniform(-1, 1, p); buf = np.convolve(np.r_[buf, buf], np.ones(3) / 3, 'same')[:p]; y = np.empty(k)
        for i in range(0, k, p): L = min(p, k - i); y[i:i + L] = buf[:L]; buf = .5 * (buf + np.roll(buf, 1)) * hold
        out += y
    t = np.arange(k) / SR; return fade(filt(filt(out, 'high', 170), 'low', bright) * np.exp(-t * 3.2) * .42, .03)
@lru_cache(None)
def marimba(n, d=.5): t = T(d); f = hz(n); y = np.sin(2 * np.pi * f * t) * np.exp(-t * 7.5 * (f / 300) ** .35) + .24 * np.sin(2 * np.pi * f * 3.94 * t) * np.exp(-t * 26); return fade((y + filt(np.random.default_rng(n).normal(size=len(t)), 'band', (500, 2200)) * np.exp(-t * 130) * .08) * np.minimum(1, t / .0025) * .6, .01)
@lru_cache(None)
def timp(n): t = T(1.3); f = hz(n) * (1 + .05 * np.exp(-t * 26)); y = np.sin(phase(f, len(t))) * np.exp(-t * 3.4) + .45 * np.sin(phase(f * 1.504, len(t))) * np.exp(-t * 5) + .2 * np.sin(phase(f * 1.98, len(t))) * np.exp(-t * 8); return fade(y * .7 + filt(np.random.default_rng(n).normal(size=len(t)), 'band', (120, 900)) * np.exp(-t * 42) * .4, .1)
@lru_cache(None)
def tick(k): t = T(.07); f = (1450, 1080)[k]; return fade((np.sin(2 * np.pi * f * t) + .4 * np.sin(2 * np.pi * f * 2.6 * t)) * np.exp(-t * 95) * .5)
@lru_cache(None)
def brush(k): t = T(.13); return fade(filt(np.random.default_rng(k).normal(size=len(t)), 'band', (2400, 7000)) * np.exp(-t * 32) * np.minimum(1, t / .006) * .5)
@lru_cache(None)
def whistle(n, d): k = int((d + .08) * SR); t = np.arange(k) / SR; f = hz(n) * (1 + .006 * np.sin(2 * np.pi * 5.2 * t) * np.clip((t - .12) * 6, 0, 1)); return fade((np.sin(phase(f, k)) + .06 * np.sin(2 * phase(f, k)) + .03 * filt(np.random.default_rng(n).normal(size=k), 'band', (1500, 5000))) * gate(k, d, .03, .07) * .5, .01)
@lru_cache(None)
def horn(n, d): return filt(brass(n, d, .55), 'low', 2100)

class Song:
    def __init__(s, bpm, form, chords, seed, swing=0):
        s.spb = int(round(SR * 60 / bpm)); s.b = s.spb / SR; s.form = form; s.ch = chords; s.len = len(form) * 4 * s.spb; s.r = np.random.default_rng(seed); s.swing = swing; s.mix = Mix(s.len / SR + 4)
    def put(s, stem, at, y, g=1., p=0., r=.16, loose=.004): s.mix.put(stem, max(0, at + (s.swing if (at * 2) % 2 == 1 else 0) + s.r.normal(0, loose)), y, g * s.r.uniform(.92, 1.05), p, r, s.spb)
    def bars(s):
        for i, c in enumerate(s.form): root, mid = s.ch[c]; yield i, i * 4, m(root), [m(x) for x in mid.split()]
    def tune(s, bars, notes, play, g, p=.1, r=.3, up=0, stem='lead'):
        for at0 in bars:
            for b, n, d in notes: s.put(stem, at0 * 4 + b, play(m(n) + up, d * s.b), g, p, r)
    def loop(s):
        x = sum(s.mix.stem(k) for k in s.mix.stems); y = x[:, :s.len].copy(); y[:, :x.shape[1] - s.len] += x[:, s.len:]; return y

MINOR = dict(Dm=('D2', 'A3 D4 F4'), Gm=('G2', 'Bb3 D4 G4'), A=('A2', 'A3 C#4 E4'), A7=('A2', 'G3 C#4 E4'), Bb=('Bb1', 'Bb3 D4 F4'), F=('F2', 'A3 C4 F4'), C=('C2', 'G3 C4 E4'), Em=('E2', 'G3 Bb3 D4'), DA=('A1', 'A3 D4 F4'), Eb=('Eb2', 'G3 Bb3 Eb4'))
MAJOR = dict(D=('D2', 'A3 D4 F#4'), G=('G2', 'B3 D4 G4'), A=('A1', 'A3 C#4 E4'), A7=('A1', 'G3 C#4 E4'), Bm=('B1', 'B3 D4 F#4'), Em=('E2', 'B3 E4 G4'), F=('F#2', 'A3 D4 F#4'), E=('E2', 'B3 D4 G#4'), C=('C2', 'G3 C4 E4'), Am=('A2', 'A3 C4 E4'))
# 天平動機：第一句往下晃，第二句往上晃
M1 = [(0, 'D5', 1.5), (1.5, 'A4', .5), (2, 'Bb4', 1), (3, 'A4', 1)]; M2 = [(0, 'G4', 1.5), (1.5, 'A4', .5), (2, 'F4', 2)]; M3 = [(0, 'E4', 1), (1, 'F4', 1), (2, 'G4', 1), (3, 'Bb4', 1)]; M4 = [(0, 'A4', 3)]
J1 = [(0, 'D5', 1.5), (1.5, 'A4', .5), (2, 'B4', 1), (3, 'A4', 1)]; J2 = [(0, 'G4', 1), (1, 'B4', 1), (2, 'D5', 2)]; J3 = [(0, 'E5', 1.5), (1.5, 'D5', .5), (2, 'C#5', 1), (3, 'B4', 1)]; J4 = [(0, 'A4', 3)]

def trial():        # 開庭：端正，像大家依序入座
    s = Song(92, 'Dm Gm A7 Dm Dm Bb Em A7 F C Gm Dm Bb Gm Em A7 Dm Gm A7 Dm Bb Gm A7 Dm'.split(), MINOR, 1)
    for i, at, low, mid in s.bars():
        for b, n in ((0, low), (1, mid[0] - 12), (2, low + 7), (3, mid[0] - 12)): s.put('bass', at + b, pizz(n, .6), .56 if b % 2 == 0 else .30, -.05, .08)
        for b in (1, 1.5, 3, 3.5): [s.put('keys', at + b + k * .015, pluck(n, .5), .17 if b % 1 == 0 else .11, (-.3, 0, .3)[k], .22) for k, n in enumerate(mid)]
        if i >= 8: s.put('pad', at, sum(strings(n, 3.8 * s.b) for n in mid) / 3, .26, 0, .4)
        if i % 4 == 3: s.put('perc', at, timp(m('D2')), .22, 0, .3); s.put('perc', at + 3, timp(m('A2') - 12), .16, 0, .3); s.put('perc', at + 3.5, timp(m('A2') - 12), .16, 0, .3)
        s.put('perc', at + 1, brush(i), .09, .2, .1); s.put('perc', at + 3, brush(i + 50), .09, .2, .1)
    for a in (0, 16): [s.tune([a + k], q, horn, .13, -.15, .4) for k, q in enumerate((M1, M2, M3, M4))]
    P = [[(0, 'F5', 2), (2, 'E5', 1), (3, 'C5', 1)], [(0, 'E5', 3)], [(0, 'D5', 1.5), (1.5, 'Bb4', .5), (2, 'G4', 2)], [(0, 'A4', 3)], [(0, 'Bb4', 1), (1, 'D5', 1), (2, 'F5', 2)], [(0, 'G5', 1.5), (1.5, 'F5', .5), (2, 'D5', 2)], [(0, 'E5', 2), (2, 'D5', 2)], [(0, 'C#5', 3)]]
    [s.tune([8 + k], q, lambda n, d: strings(n, d), .34, .2, .4) for k, q in enumerate(P)]; [s.tune([4 + k], q, lambda n, d: marimba(n, .7), .20, .3, .3) for k, q in enumerate((M1, M2, M3, M4))]
    return s

def testimony():    # 證詞：很輕，留位置給說話聲，時鐘在走
    s = Song(84, 'Dm Dm Gm A7 Dm Bb Em A7 Dm DA Gm Dm Bb Gm A7 Dm'.split(), MINOR, 2)
    for i, at, low, mid in s.bars():
        for b, k in ((0, 0), (.5, 1), (1, 2), (1.5, 1), (2, 0), (2.5, 2), (3, 1), (3.5, 2)): s.put('mar', at + b, marimba(mid[k], .5), .20 if b in (0, 2) else .13, (-.3, 0, .3)[k], .28)
        s.put('bass', at, pizz(low, .9), .46, -.05, .12); s.put('bass', at + 2.5, pizz(low + 12 if low < 40 else low, .6), .22, -.05, .12)
        for b in range(4): s.put('perc', at + b, tick(b % 2), .045, .35, .2)
        if i >= 8: s.put('pad', at, strings(mid[1], 3.8 * s.b), .15, -.2, .5); s.put('pad', at, strings(mid[2], 3.8 * s.b), .12, .2, .5)
    for a, up in ((4, 0), (12, 0)): s.tune([a], [(1, 'D5', 1), (2, 'A4', 2)], lambda n, d: filt(vibes(n, 1.8), 'low', 3400), .16, .1, .5); s.tune([a + 1], [(1, 'Bb4', 1), (2, 'F4', 2)], lambda n, d: filt(vibes(n, 1.8), 'low', 3400), .16, .1, .5); s.tune([a + 2], [(1, 'G4', 1), (2, 'A4', 1), (3, 'C#5', 1)], lambda n, d: filt(vibes(n, 1.6), 'low', 3400), .14, .1, .5)
    return s

def cross():        # 詰問：一步一步逼近
    s = Song(108, ('Dm Dm Gm Gm A7 A7 Dm Dm Bb Bb F C Gm Em A7 A7 ' * 2).split(), MINOR, 3)
    for i, at, low, mid in s.bars():
        part = i // 8; on = part % 2 == 1 or part >= 2; walk = (low, low + 12, low + 7, low + 12, low, low + 12, low + 7, low + 10) if low < 41 else (low, low - 5, low, low + 3, low, low - 5, low, low + 5)
        for k, n in enumerate(walk): s.put('bass', at + k * .5, bass(n, .42 * s.b), .30 if k % 2 == 0 else .20, -.04, .04)
        for b in (0, .75, 1.5, 2.5, 3.25): [s.put('clav', at + b, pluck(n, .35, 4200), .15, (-.4, 0, .4)[k], .15) for k, n in enumerate(mid)]
        s.put('perc', at, kick(), .30, 0, .03); s.put('perc', at + 2.5, kick(), .22, 0, .03)
        for b in (1, 3): s.put('perc', at + b, brush(int(i * 4 + b)), .22, .1, .12)
        for b in np.arange(0, 4, .5): s.put('perc', at + b, tick(int(b * 2) % 2), .04, .4, .1)
        if on: s.put('pad', at, sum(strings(n + 12, 3.7 * s.b) for n in mid[:2]) / 2, .16, 0, .35)
        if part == 2: [s.put('mar', at + b, marimba(mid[int(b * 4) % 3] + 12, .3), .09, .3 - .2 * (b % 1), .2) for b in np.arange(0, 4, .25)]
    A = {0: M1, 1: [(0, 'F4', 2), (2.5, 'A4', .5), (3, 'D5', 1)], 2: [(0, 'Bb4', 1.5), (1.5, 'G4', .5), (2, 'A4', 1), (3, 'Bb4', 1)], 4: [(0, 'A4', 1), (1, 'C#5', 1), (2, 'E5', 1.5), (3.5, 'D5', .5)], 5: [(0, 'C#5', 3)], 6: [(0, 'D5', 1), (1, 'A4', 1), (2, 'F4', 2)]}
    B = {0: [(0, 'F5', 1.5), (1.5, 'D5', .5), (2, 'Bb4', 2)], 1: [(1, 'D5', .5), (1.5, 'E5', .5), (2, 'F5', 2)], 2: [(0, 'A5', 1.5), (1.5, 'G5', .5), (2, 'F5', 1), (3, 'C5', 1)], 3: [(0, 'E5', 3)], 4: [(0, 'D5', 1), (1, 'G5', 2), (3, 'F5', 1)], 5: [(0, 'E5', 1), (1, 'D5', 1), (2, 'Bb4', 2)], 6: [(0, 'A4', .5), (.5, 'C#5', .5), (1, 'E5', 1), (2, 'G5', 2)], 7: [(0, 'E5', 2)]}
    for a, q, g in ((0, A, .13), (16, A, .15)): [s.tune([a + k], v, lambda n, d: reed(n, d * .9), g * 1.6, .1, .28) for k, v in q.items()]
    for a in (8, 24): [s.tune([a + k], v, lambda n, d: horn(n - 12 if a == 8 else n, d * .92), .13, -.1, .3) for k, v in B.items()]
    return s

def chase():        # 追擊：同一個動機，加快一倍，鼓全部進來
    s = Song(150, ('Dm Dm Bb C Dm Dm Gm A7 ' * 2 + 'Bb C Am2 Dm Gm Em A7 A7 ' + 'Dm Dm Bb C Dm Dm Gm A7 ' + 'Bb C F Dm Gm Bb A7 A7').split(), {**MINOR, 'Am2': ('A1', 'A3 C4 E4')}, 4)
    for i, at, low, mid in s.bars():
        part = i // 8
        for k in range(8): s.put('bass', at + k * .5, bass(low + (12 if k in (3, 6) and low < 41 else 0), .40 * s.b), .34, -.03, .03, .002)
        for k in range(16): n = mid[(0, 1, 2, 1)[k % 4]] + (12 if k % 8 > 3 else 0); s.put('ost', at + k * .25, filt(strings(n, .16 * s.b), 'low', 4200), .30 if k % 4 == 0 else .19, -.35 + .7 * (k % 2), .12, .002)
        for b in (0, 1.5, 2) if i % 2 == 0 else (0, 1.5, 2.5, 3.5): s.put('perc', at + b, kick(), .42, 0, .02, .001)
        for b in (1, 3): s.put('perc', at + b, snare(), .27, .05, .12, .001); s.put('perc', at + b, clap(), .11, -.1, .15, .001)
        for b in np.arange(0, 4, .5): s.put('perc', at + b, hat(b % 1 == .5 and part % 2 == 1), .045, .3, .05, .001)
        if i % 8 == 0: s.put('perc', at, crash(), .16, .2, .3); s.put('perc', at, timp(m('D2')), .24, 0, .2)
        if i % 8 == 7: [s.put('perc', at + 2 + k * .25, snare(), .10 + .02 * k, .05, .1, .001) for k in range(8)]
        if part in (2, 4): s.put('pad', at, sum(brass(n, 3.4 * s.b, .5) for n in mid) / 3, .15, 0, .3)
    A = [[(0, 'D5', 1.5), (1.5, 'A4', .5), (2, 'Bb4', 1), (3, 'A4', 1)], [(0, 'D5', .5), (.5, 'E5', .5), (1, 'F5', 2), (3.5, 'E5', .5)], [(0, 'D5', 1.5), (1.5, 'F5', .5), (2, 'Bb4', 2)], [(0, 'C5', 1), (1, 'E5', 1), (2, 'G5', 2)], [(0, 'A5', 1.5), (1.5, 'F5', .5), (2, 'D5', 2)], [(1, 'D5', .5), (1.5, 'E5', .5), (2, 'F5', 1), (3, 'A5', 1)], [(0, 'Bb5', 1.5), (1.5, 'A5', .5), (2, 'G5', 1), (3, 'D5', 1)], [(0, 'E5', 1), (1, 'C#5', 1), (2, 'A4', 1.5)]]
    B = [[(0, 'F5', 3), (3, 'D5', 1)], [(0, 'E5', 2), (2, 'G5', 2)], [(0, 'C5', 2), (2, 'E5', 2)], [(0, 'F5', 1), (1, 'E5', 1), (2, 'D5', 2)], [(0, 'G5', 2), (2, 'Bb5', 2)], [(0, 'A5', 1), (1, 'G5', 1), (2, 'E5', 2)], [(0, 'C#5', 1), (1, 'E5', 1), (2, 'A5', 2)], [(0, 'G5', 1), (1, 'E5', 1), (2, 'C#5', 1)]]
    for a in (0, 8, 24): [s.tune([a + k], q, lambda n, d: brass(n - (12 if a == 0 else 0), d * .88, .8), .17, .05, .25) for k, q in enumerate(A)]
    for a in (16, 32): [s.tune([a + k], q, lambda n, d: strings(n, d), .50, -.15, .35) for k, q in enumerate(B)]; [s.tune([a + k], q, lambda n, d: horn(n - 12, d * .9), .12, .15, .3) for k, q in enumerate(B)]
    return s

def truth():        # 真相：烏雲散開，動機第一次用大調唱完
    s = Song(116, 'D A Bm G D F G A Bm G D A Em G A A D A Bm G Em A D D'.split(), MAJOR, 5)
    for i, at, low, mid in s.bars():
        for b, n in ((0, low), (1.5, low), (2, low + 7), (3.5, low + 7)): s.put('bass', at + b, bass(n, .8 * s.b if b in (0, 2) else .35 * s.b), .32, -.03, .05)
        for k in range(8): s.put('harp', at + k * .5, pluck(mid[(0, 1, 2, 1, 2, 1, 0, 1)[k]] + 12, .8, 6000, .996), .15, -.4 + .1 * k, .35)
        s.put('pad', at, sum(strings(n, 3.9 * s.b) for n in mid) / 3, .34 if i >= 8 else .22, 0, .45); s.put('perc', at, kick(), .30, 0, .03); s.put('perc', at + 2, kick(), .22, 0, .03); s.put('perc', at + 1, snare(), .10, .05, .2); s.put('perc', at + 3, snare(), .12, .05, .2)
        if i % 8 == 0: s.put('perc', at, crash(), .15, .2, .4); s.put('perc', at, timp(m('D2')), .26, 0, .3)
        if i >= 16: [s.put('perc', at + b, hat(False), .04, .3, .06) for b in np.arange(0, 4, .5)]
    P = [J1, [(0, 'E5', 2), (2, 'C#5', 2)], [(0, 'D5', 1.5), (1.5, 'F#5', .5), (2, 'D5', 1), (3, 'B4', 1)], [(0, 'G5', 2), (2, 'F#5', 1), (3, 'E5', 1)], [(0, 'F#5', 1.5), (1.5, 'D5', .5), (2, 'A4', 2)], [(0, 'A5', 2), (2, 'F#5', 2)], [(0, 'G5', 1), (1, 'F#5', 1), (2, 'E5', 1), (3, 'D5', 1)], [(0, 'E5', 3)]]
    [s.tune([k], q, lambda n, d: horn(n, d * .95), .15, 0, .4) for k, q in enumerate(P)]; [s.tune([16 + k], q, lambda n, d: brass(n, d * .92, .7), .15, .1, .35) for k, q in enumerate((P[0], P[1], P[2], P[3], [(0, 'E5', 1), (1, 'G5', 1), (2, 'B5', 2)], [(0, 'A5', 2), (2, 'C#5', 2)], [(0, 'D5', 4)], [(0, 'D5', 1), (1, 'A4', 1), (2, 'D5', 2)]))]
    Q = [[(0, 'B4', 2), (2, 'D5', 2)], [(0, 'G5', 3)], [(0, 'F#5', 2), (2, 'A5', 2)], [(0, 'E5', 3)], [(0, 'G5', 2), (2, 'E5', 2)], [(0, 'B5', 3)], [(0, 'A5', 2), (2, 'E5', 2)], [(0, 'C#5', 3)]]; [s.tune([8 + k], q, lambda n, d: strings(n, d), .5, -.1, .45) for k, q in enumerate(Q)]
    return s

def victory():      # 勝訴：大家一起走出去
    s = Song(126, 'D G A D Bm G E A D G A F G A D D G A D Bm Em A D D'.split(), MAJOR, 6, .06)
    for i, at, low, mid in s.bars():
        for b, n in ((0, low), (1, low + 12), (2, low + 7), (3, low + 12)): s.put('bass', at + b, pizz(n, .5), .56 if b % 2 == 0 else .34, -.05, .06)
        for b in (.5, 1.5, 2.5, 3.5): [s.put('keys', at + b, keys(n, .30 * s.b), .11, (-.3, 0, .3)[k], .16) for k, n in enumerate(mid)]
        s.put('perc', at, kick(), .30, 0, .03); s.put('perc', at + 2, kick(), .26, 0, .03); s.put('perc', at + 1, snare(), .14, .05, .14); s.put('perc', at + 3, snare(), .15, .05, .14); [s.put('perc', at + b, hat(False), .05, .3, .05) for b in np.arange(0, 4, .5)]
        if i % 8 == 0: s.put('perc', at, crash(), .14, .2, .3)
        if i >= 16: s.put('pad', at, sum(strings(n, 3.8 * s.b) for n in mid) / 3, .26, 0, .35)
    P = [[(0, 'D5', .5), (.5, 'D5', .5), (1, 'F#5', 1), (2, 'A5', 1.5), (3.5, 'F#5', .5)], [(0, 'G5', 1), (1, 'B5', 1), (2, 'D5', 2)], [(0, 'E5', .5), (.5, 'E5', .5), (1, 'C#5', 1), (2, 'A4', 1), (3, 'C#5', 1)], [(0, 'D5', 3)], [(0, 'F#5', 1), (1, 'D5', 1), (2, 'B4', 2)], [(0, 'G5', 1.5), (1.5, 'F#5', .5), (2, 'E5', 1), (3, 'D5', 1)], [(0, 'E5', 1), (1, 'G#4', 1), (2, 'B4', 2)], [(0, 'C#5', 1), (1, 'B4', 1), (2, 'A4', 1.5)]]
    [s.tune([k], q, lambda n, d: brass(n, d * .8, .8), .14, .05, .25) for k, q in enumerate(P)]; [s.tune([8 + k], q, whistle, .13, .2, .35) for k, q in enumerate((J1, J2, J3, J4))]
    [s.tune([12 + k], q, lambda n, d: reed(n, d * .9), .24, -.1, .3) for k, q in enumerate(([(0, 'G5', 1), (1, 'F#5', 1), (2, 'E5', 1), (3, 'D5', 1)], [(0, 'E5', 1.5), (1.5, 'F#5', .5), (2, 'G5', 2)], [(0, 'F#5', 3)], [(1, 'A4', 1), (2, 'D5', 1), (3, 'E5', 1)]))]
    [s.tune([16 + k], q, lambda n, d: brass(n, d * .8, .9), .14, .05, .25) for k, q in enumerate(([(0, 'G5', 1), (1, 'B5', 1), (2, 'G5', 1), (3, 'D5', 1)], [(0, 'E5', 1), (1, 'A5', 2), (3, 'G5', 1)], P[0], P[4], [(0, 'G5', 1), (1, 'E5', 1), (2, 'B4', 2)], [(0, 'C#5', 1), (1, 'E5', 1), (2, 'A5', 2)], [(0, 'D5', 1), (1, 'A4', .5), (1.5, 'B4', .5), (2, 'D5', 2)], [(0, 'D5', 1)]))]
    return s

def recess():       # 休庭：在法庭裡晃來晃去找東西
    s = Song(100, 'G Em C D G Em Am D C D Bm Em C Am D D G Em C D C D G G'.split(), {**MAJOR, 'D': ('D2', 'A3 C4 F#4'), 'Bm': ('B1', 'B3 D4 F#4'), 'C': ('C2', 'G3 C4 E4')}, 7, .10)
    for i, at, low, mid in s.bars():
        s.put('bass', at, pizz(low + (12 if low < 38 else 0), .6), .50, -.05, .08); s.put('bass', at + 2, pizz(low + 7, .5), .34, -.05, .08); s.put('bass', at + 3.5, pizz(low + 7, .3), .20, -.05, .08)
        for b in (1, 3): [s.put('uke', at + b + k * .02, pluck(n, .4, 3000, .985), .16, .3, .14) for k, n in enumerate(mid)]
        for b, k in ((0, 0), (.5, 2), (1.5, 1), (2.5, 2), (3, 0)): s.put('mar', at + b, marimba(mid[k] + (12 if i >= 8 else 0), .45), .14, (-.3, 0, .2)[k], .22)
        for b in (1, 3): s.put('perc', at + b, brush(int(i * 3 + b)), .10, .15, .1)
        if i % 4 == 3: [s.put('perc', at + b, tick(k), .06, -.4, .25) for k, b in enumerate((2, 2.5))]
    P = [[(0, 'D5', 1.5), (1.5, 'B4', .5), (2, 'G4', 1.5)], [(0, 'E5', 1), (1, 'D5', .5), (1.5, 'B4', 2)], [(0, 'C5', .5), (.5, 'E5', .5), (1, 'G5', 2)], [(0, 'F#5', 1), (1, 'E5', .5), (1.5, 'D5', 1.5)]]
    for a in (0, 16): [s.tune([a + k], q, whistle, .12, .15, .4) for k, q in enumerate(P)]
    [s.tune([8 + k], q, lambda n, d: filt(vibes(n, 1.4), 'low', 3600), .18, -.1, .4) for k, q in enumerate(([(0, 'E5', 1), (1, 'G5', 1), (2, 'E5', 1.5)], [(0, 'F#5', 1), (1, 'A5', 2)], [(0, 'D5', 2), (2, 'F#5', 1)], [(0, 'G5', 3)], [(0, 'E5', 1), (1, 'C5', 1), (2, 'G4', 1.5)], [(0, 'A4', 1), (1, 'C5', 1), (2, 'E5', 1.5)], [(0, 'D5', 3)]))]
    return s

SONGS = dict(Trial=trial, Testimony=testimony, Cross=cross, Chase=chase, Truth=truth, Victory=victory, Recess=recess); OUT = ROOT + '/local_test/CourtAudio'
def lufs(p): r = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-i', p, '-af', 'ebur128=peak=true', '-f', 'null', '-'], capture_output=True, text=True, encoding='utf8').stderr; g = lambda k: float(r.rsplit(k, 1)[1].split()[0]); return g('I:'), g('LRA:'), g('Peak:')
def make(k):
    y = SONGS[k]().loop(); wrap = lambda f, v: f(np.concatenate([v, v], 1))[:, v.shape[1]:]      # 處理也要繞一圈，接縫才不會跳
    y = wrap(lambda v: squash(filt(filt(v, 'high', 38), 'low', 9500, 1) / np.abs(y).max() * .8, .42, 2.0), y); w = f'{OUT}/Court{k}.wav'; o = f'{OUT}/Court{k}.ogg'
    sf.write(w, y.T, SR, 'PCM_24'); i, _, _ = lufs(w); y = wrap(lambda v: limit(v * 10 ** ((-18 - i) / 20), .84), y); sf.write(w, y.T, SR, 'PCM_24')
    subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', w, '-map_metadata', '-1', '-c:a', 'libvorbis', '-b:a', '160k', o], check=True); i, r, p = lufs(o); seam = np.abs(np.diff(np.concatenate([y[0, -500:], y[0, :500]])))[495:505].max(); body = np.percentile(np.abs(np.diff(y[0])), 99.9)
    F = np.abs(np.fft.rfft(y.mean(0))) ** 2; fr = np.fft.rfftfreq(y.shape[1], 1 / SR); b = lambda a, c: 10 * np.log10(F[(fr >= a) & (fr < c)].sum() / F.sum()); shutil.copy(o, f'{ROOT}/LocalMusic/Court{k}.ogg')
    print(f'Court{k}.ogg　{y.shape[1] / SR:.1f} 秒，{i:.1f} LUFS，起伏 {r:.1f} LU，真峰值 {p:.1f} dBTP；接縫 {seam:.4f}（全曲 99.9% {body:.4f}）；低 {b(40, 250):.1f} 中 {b(250, 2000):.1f} 2–5k {b(2000, 5000):.1f} 高 {b(5000, 20000):.1f} dB', flush=True)
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); os.makedirs(ROOT + '/LocalMusic', exist_ok=True); todo = sys.argv[1:] or list(SONGS)
    if len(todo) == 1: make(todo[0])
    else: ps = [subprocess.Popen([sys.executable, os.path.abspath(__file__), k]) for k in todo]; sys.exit(max(p.wait() for p in ps))
