"""編曲：夜市電子琴恰恰。拍格來自 chart.py，所有起音都落在整數取樣點上。
python compose.py <輸出資料夾>  ->  伴奏 Stop.wav、練習循環 StopVamp.wav、純打擊循環 StopDrums.wav、提示音與音效 *.wav、完整示範 StopDemo.wav"""
import sys, os
import numpy as np, soundfile as sf
import chart as C
from synth import *
B = C.SPB; OUT = sys.argv[1] if len(sys.argv) > 1 else 'out'; os.makedirs(OUT, exist_ok=True)
E = B / SR          # 一拍幾秒
R = np.random.default_rng(7)


def deg(ch, k, low):
    """和弦音階上的第 k 度（1 起算，可超過 8），根音放在 low 以上。"""
    r, iv = C.chord(ch); scale = (0, 2, 4, 5, 7, 9, 11) if iv[1] == 4 else (0, 2, 3, 5, 7, 8, 10)
    while r >= low + 12: r -= 12
    while r < low: r += 12
    return r + scale[(k - 1) % 7] + 12 * ((k - 1) // 7)


def voicing(ch, low=55, high=72): r, iv = C.chord(ch); return [n for n in range(low, high) if (n - r) % 12 in [v % 12 for v in iv]][:4]


# ---------------------------------------------------------------- 節奏組，一格 = 4 拍
def cha(m, at, lv=1., bell_on=True, light=False):
    """恰恰基本型：刮葫蘆 1、2＆、3、4＆，康加低音落在 4、4＆，正好是「恰恰恰」。"""
    for b, d, g in ((0, .20, .34), (1, .06, .20), (1.5, .06, .20), (2, .20, .30), (3, .06, .20), (3.5, .06, .20)): m.put('perc', at + b, guiro(d), g * lv, .38, .06)
    for b, k, g in ((0, 'heel', .30), (.5, 'heel', .16), (1, 'slap', .40), (1.5, 'heel', .16), (2, 'heel', .26), (2.5, 'heel', .16), (3, 'open', .50), (3.5, 'open', .44)): m.put('perc', at + b, conga(k), g * lv, -.34, .14)
    if bell_on:
        for b in range(4): m.put('perc', at + b, bell(b % 2 == 0), (.17 if b % 2 == 0 else .11) * lv, .12, .08)
    if not light:
        for i in range(8): m.put('perc', at + i / 2, shaker(i % 2), .19 * lv, .55 if i % 2 else .45, .02)


def disco(m, at, lv=1., snap=True):
    for b in range(4):
        m.put('drums', at + b, kick(), .78 * lv, 0, .0); m.put('drums', at + b + .5, hat(True), .24 * lv, .18, .03)
        if b % 2: m.put('drums', at + b, clap(), .40 * lv, 0, .22); m.put('drums', at + b, snare(), .26 * lv, 0, .10)
    if snap:
        for i in range(8): m.put('drums', at + i / 2 + .25, hat(False), .13 * lv, -.2, 0)


def soft(m, at, lv=1.):
    for b in (0, 1.5, 2): m.put('drums', at + b, kick(), (.66 if b != 1.5 else .42) * lv, 0, 0)
    for b in (1, 3): m.put('drums', at + b, snare(), .20 * lv, 0, .12)


def fill(m, at, lv=1.):
    """鐵鼓過門，兩拍。"""
    for b, f, g in ((0, 300, .6), (.25, 300, .4), (.5, 300, .6), (1, 236, .7), (1.25, 236, .45), (1.5, 236, .7), (1.75, 190, .6)): m.put('perc', at + b, timbale(f), g * .5 * lv, -.1 + .2 * (f < 240), .18)


# ---------------------------------------------------------------- 有音高的伴奏
def tumbao(m, at, ch, nxt, lv=1.):
    r = deg(ch, 1, 33); f = deg(ch, 5, 33); f = f if f - r < 8 else f - 12; n = deg(nxt, 1, 33)
    for b, p, d, g in ((0, r, .62, 1), (1.5, f, .40, .85), (2.5, r + 12, .36, .7), (3, f, .34, .9), (3.5, n - 1 if abs(n - r) > 1 else f, .22, .7)): m.put('bass', at + b, bass(p, d * E * 1.6), .44 * lv * g, 0, .0)


def pump(m, at, ch, nxt, lv=1.):
    r = deg(ch, 1, 33); f = deg(ch, 5, 33); n = deg(nxt, 1, 33); seq = [r, r + 12, r, r + 12, f, f + 12 if f + 12 < 60 else f, r, n - 1 if abs(n - r) > 1 else r + 12]
    for i, p in enumerate(seq): m.put('bass', at + i / 2, bass(p, .36 * E), .40 * lv * (1 if i % 2 == 0 else .78), 0, 0)


def skank(m, at, ch, lv=1., inst=organ, where=(.5, 1.5, 2.5, 3.5), d=.26):
    for b in where:
        for i, n in enumerate(voicing(ch)): m.put('chord', at + b, inst(n, d * E), .105 * lv, -.45 + .25 * i, .16)


def montuno(m, at, ch, lv=1.):
    v = [deg(ch, k, 60) for k in (1, 3, 5, 8)]; seq = [(0, 3), (.5, 1), (1, 2), (1.5, 3), (2.5, 1), (3, 2), (3.5, 3)]
    for b, k in seq:
        m.put('chord', at + b, keys(v[k], .40 * E), .15 * lv, .42, .14)
        if k == 3: m.put('chord', at + b, keys(v[k] - 12, .40 * E), .13 * lv, .30, .14)


def stabs(m, at, ch, beats, lv=1., d=.22, bright=1.):
    for b in beats:
        for i, n in enumerate(voicing(ch, 58, 77)): m.put('brass', at + b, brass(n, d * E, bright), .13 * lv, -.3 + .2 * i, .2)


def pad(m, at, ch, lv=1., beats=4):
    for i, n in enumerate(voicing(ch, 60, 80)): m.put('pad', at, strings(n, beats * E * .98), .19 * lv, -.6 + .4 * i, .3)


# 主題：八分音符一格，數字是該小節和弦的音階度數，0 休止、-1 延長
TUNE = [[3, -1, -1, 5, 0, 6, 5, -1], [5, -1, 3, -1, 1, 0, 3, -1], [3, -1, -1, 5, 0, 8, 6, 5], [5, -1, -1, 2, 0, 0, 0, 0]]
TAIL = [[3, -1, -1, 5, 0, 6, 5, -1], [5, -1, 3, -1, 8, -1, 7, -1], [8, -1, 6, 5, 0, 5, 6, -1], [8, -1, -1, 0, 0, 0, 0, 0]]
RIFF = [[1, 0, 0, 1, 3, 0, 5, 0], [1, 0, 5, 0, 6, 5, 3, 0]]


def line(m, at, ch, row, low, inst, lv, pan=0., send=.2, stem='lead', stretch=1.):
    i = 0
    while i < 8:
        k = row[i]; j = i + 1
        while j < 8 and row[j] == -1: j += 1
        if k > 0: m.put(stem, at + i / 2, inst(deg(ch, k, low), (j - i) * .5 * E * .92 * stretch), lv, pan, send)
        i = j


def chacha(m, at, lv=1.):
    """段落收尾的「恰、恰、恰」：三下齊奏。"""
    for b in (0, .5, 1): m.put('drums', at + b, clap(), .42 * lv, 0, .2); m.put('perc', at + b, bell(True), .20 * lv, .1, .1)


def build_song():
    S = C.slots(); m = Mix(len(S) * 8 * E + 3.2); rows = []
    for s, (name, i, c1, c2, k) in enumerate(S):
        nxt = S[s + 1][2] if s + 1 < len(S) else c2; at = s * 8; rows += [(at, name, i, c1, c2, k), (at + 4, name, i, c2, nxt, k)]
    for x, (at, name, i, ch, nx, k) in enumerate(rows):
        half = x % 2; bar = i * 2 + half; row = TUNE[bar % 4]
        if name == 'intro':
            cha(m, at, .9 if bar else .75, bar > 0)
            if bar >= 1: tumbao(m, at, ch, nx)
            if bar >= 2: skank(m, at, ch); soft(m, at, .9)
            if bar < 3: line(m, at, ch, row, 60, reed, .44, -.05)
            else: line(m, at, ch, [5, -1, -1, 2, 0, 0, 0, 0], 60, reed, .44, -.05); fill(m, at + 2, .9)
            if bar == 0: m.put('perc', 0, crash(), .10, .2, .2)
        elif name == 'A':
            cha(m, at); soft(m, at); tumbao(m, at, ch, nx); skank(m, at, ch)
            line(m, at, ch, RIFF[half], 48, brass, .26, .25, .1, 'riff'); line(m, at, ch, row, 60, vibes, .20, -.35, .3)
            if bar == 7: chacha(m, at + 2.5, .7)
        elif name == 'B':
            spooky = k in ('G', 'K')
            cha(m, at, .8 if spooky else 1, not spooky); tumbao(m, at, ch, nx, .95)
            if spooky:
                pad(m, at, ch, .9)
                if half == 0: m.put('lead', at, theremin([deg(ch, 8, 57), deg(ch, 7, 57), deg(ch, 5, 57)], [4 * E, 2 * E, 2 * E]), .13, .3, .5)
                for b in (0, 2): m.put('drums', at + b, kick(), .55, 0, 0)
                for b, q in ((1, 5), (1.5, 3), (3, 5), (3.5, 8)): m.put('chord', at + b, keys(deg(ch, q, 60), .2 * E), .17, -.3, .3)
            else: soft(m, at); skank(m, at, ch); line(m, at, ch, RIFF[half], 48, brass, .26, .25, .1, 'riff'); line(m, at, ch, row, 60, vibes, .20, -.35, .3)
        elif name == 'break':
            cha(m, at, 1.05); disco(m, at, 1.15); stabs(m, at, ch, (0, 1.5, 2.5) if half == 0 else (0, .5, 1), 1.7); pad(m, at, ch, .9)
            if half == 0: fill(m, at + 2, 1); tumbao(m, at, ch, nx)
            else: chacha(m, at, 1); fill(m, at + 2, 1.1); m.put('perc', at + 2, swell(2 * E), .16, 0, .1)
        elif name == 'C':
            ghost = k == 'G'
            cha(m, at, .9); pump(m, at, ch, nx); skank(m, at, ch, 1.05)
            if ghost: pad(m, at, ch, 1); soft(m, at)
            else: disco(m, at, .92); pad(m, at, ch, .55); line(m, at, ch, RIFF[half], 48, brass, .22, .25, .1, 'riff'); stabs(m, at, ch, (3.5,) if half == 0 else (), .8)
            if bar == 0: m.put('perc', at, crash(), .20, .2, .2)
            line(m, at, ch, row, 60, vibes, .18, -.35, .3)
        elif name == 'quiet':   # 鼓全部停下來，只剩貝斯與遠遠的鐘琴，自己在心裡數拍
            m.put('bass', at, bass(deg(ch, 1, 33), 2.2 * E), .34, 0, .05); m.put('chord', at, keys(deg(ch, 3, 60), 1.8 * E), .10, .3, .5); m.put('chord', at, keys(deg(ch, 5, 60), 1.8 * E), .10, -.3, .5)
            if bar == 3: m.put('perc', at + 1, swell(3 * E), .22, 0, .1); fill(m, at + 2, 1.1)
        elif name == 'final':
            ghost = k == 'K'
            if bar == 0: m.put('perc', at, crash(), .24, .2, .2)
            cha(m, at, 1); pump(m, at, ch, nx, 1.05); skank(m, at, ch, 1.0)
            if ghost: soft(m, at); pad(m, at, ch, 1.1)
            else: disco(m, at, 1); montuno(m, at, ch, 1); pad(m, at, ch, .6); line(m, at, ch, RIFF[half], 48, brass, .24, .25, .1, 'riff')
            line(m, at, ch, row, 60, vibes, .20, -.35, .3)
            if bar == 11: fill(m, at + 2, 1)
        elif name == 'gold':
            pump(m, at, ch, nx, 1.05); cha(m, at, .9)
            if bar < 2: pad(m, at, ch, 1.3); soft(m, at, 1); m.put('perc', at, crash(), .16, -.2, .2)
            else:   # 倒數三下：鼓也跟著收，把最後一拍空出來給玩家
                pad(m, at, ch, 1.2)
                if bar == 2:
                    for b in (0, 1, 2): m.put('drums', at + b, kick(), .8, 0, 0); m.put('drums', at + b, snare(), .3, 0, .2)
                else: disco(m, at, 1); m.put('perc', at, crash(), .30, .1, .2); stabs(m, at, ch, (0, 1.5, 3), 1.2, .3); fill(m, at + 2, 1)
        elif name == 'outro':
            last = bar == 3
            if not last:
                cha(m, at); disco(m, at); pump(m, at, ch, nx, 1.05); skank(m, at, ch); montuno(m, at, ch); pad(m, at, ch, .8)
                line(m, at, ch, TAIL[bar], 60, reed, .44, -.05); line(m, at, ch, TAIL[bar], 72, vibes, .20, .3, .3); stabs(m, at, ch, (3.5,), .9)
                if bar == 0: m.put('perc', at, crash(), .24, .2, .2)
            else:
                stabs(m, at, ch, (0,), 1.1, 1.2); m.put('perc', at, crash(), .28, .1, .3); m.put('drums', at, kick(), .8); m.put('bass', at, bass(deg(ch, 1, 33), 1.2 * E), .5)
                for n in (deg(ch, 8, 60), deg(ch, 5, 60), deg(ch, 3, 60)): m.put('lead', at, reed(n, 1.3 * E), .22, 0, .3)
                chacha(m, at + 2, 1.1); stabs(m, at, ch, (2, 2.5), 1.0, .2); stabs(m, at, ch, (3,), 1.3, .8)
                for b in (2, 2.5, 3): m.put('bass', at + b, bass(deg(ch, 1, 33), (.2 if b < 3 else 1) * E), .5); m.put('drums', at + b, kick(), .7)
                m.put('perc', at + 3, crash(), .22, -.1, .4)
    return m


GAIN = dict(perc=.82, drums=.80, bass=.95, chord=.90, brass=.95, pad=.85, lead=1.0, riff=.95)


def master(m, cues=(), loop=0):
    """cues 是提示音的取樣點；有音高的伴奏在那裡讓開 4 dB，鼓與貝斯不動。"""
    duck = np.ones(m.n)
    for a in cues:
        t = (np.arange(m.n if m.n < 1 else min(m.n, a + int(.36 * SR))) - a) / SR; seg = np.interp(t, (-.03, 0, .20, .34), (1, .63, .63, 1), left=1, right=1); duck[:len(seg)] = np.minimum(duck[:len(seg)], seg)
    x = np.zeros((2, m.n))
    for k in m.stems: x += m.stem(k) * GAIN[k] * (duck if k not in ('perc', 'drums', 'bass') else 1)
    x = np.stack([filt(c, 'high', 32) for c in x])
    if loop:   # 循環曲：尾音疊回開頭，接縫聽不出來
        x[:, :m.n - loop] += x[:, loop:]; x = x[:, :loop]
    return x


def polish(x, target=-15.):
    """壓縮、推到目標響度、限制峰值。"""
    x = squash(x / np.abs(x).max() * .95)
    for _ in range(3): x = x * 10 ** ((target - loud(x)) / 20); x = limit(np.tanh(x * .9) / .9 if np.abs(x).max() > 1.2 else x)
    return x


def loud(x):
    """ITU-R BS.1770 的整合響度（K 加權、雙重門檻）。"""
    from scipy.signal import lfilter
    y = lfilter([1.53512485958697, -2.69169618940638, 1.19839281085285], [1, -1.69065929318241, .73248077421585], x); y = lfilter([1, -2, 1], [1, -1.99004745483398, .99007225036621], y)
    n = int(.4 * SR); h = n // 4; c = np.cumsum(np.pad(y ** 2, ((0, 0), (1, 0))), 1); st = np.arange(0, y.shape[1] - n, h); p = ((c[:, st + n] - c[:, st]) / n).sum(0); L = -.691 + 10 * np.log10(np.maximum(p, 1e-12))
    g = p[L > -70]; r = -.691 + 10 * np.log10(g.mean()) - 10; return -.691 + 10 * np.log10(p[(L > -70) & (L > r)].mean())


def vamp(bars=8, pitched=True):
    chords = ['C', 'Am', 'F', 'G'] * 2; n = bars * 4; m = Mix(n * E + 1.6)
    for b in range(bars):
        ch, nx = chords[b % 8], chords[(b + 1) % 8]; at = b * 4; cha(m, at, .95); soft(m, at, .9)
        if pitched: tumbao(m, at, ch, nx); skank(m, at, ch); line(m, at, ch, RIFF[b % 2], 48, brass, .20, .25, .1, 'riff')
    return master(m, loop=n * B)


# ---------------------------------------------------------------- 提示音、玩家的聲音、演出音效（單聲道）
def horn(n, d, voices=(0, 4), bright=16, atk=.004):
    """公車喇叭：兩支差三度的號，起音直接。"""
    N = int((d + .05) * SR); y = np.zeros(N)
    for v in voices: y += rich(hz(n + v), N, [1, .9, .8, .62, .5, .38, .3, .22, .17, .12, .1, .07, .05, .04, .03, .02][:bright], .6)
    return np.tanh(y * .5) * gate(N, d, atk, .045)


def hey(n, d=.22):
    """大家一起喊「嘿」：鋸齒波過母音共振峰。"""
    N = int((d + .08) * SR); t = np.arange(N) / SR; y = np.zeros(N)
    for i, c in enumerate((0, -12, .16, -11.8, 7)): y += rich(hz(n + c) * (1 + .05 * np.exp(-t * 28) - .10 * np.clip(t / d, 0, 1) ** 3), N, SAW[:34], ph0=i) * (.55 if c > 6 else 1)
    v = sum(filt(y, 'band', (f * .86, f * 1.14)) * g for f, g in ((560, 1.), (1850, .62), (2600, .38))); return (v * .85 + .10 * filt(noise(N / SR), 'band', (1500, 6000)) * np.exp(-t * 60)) * gate(N, d, .004, .07)


def cues():
    s = {}; t = T(.5)
    s['horn'] = horn(69, .27); s['gold'] = horn(69, .30, (-12, -5, 0, 4)) * .9 + np.pad(brass(69, .28)[:int(.3 * SR)], (0, int(.05 * SR))) * .3
    s['mini'] = horn(79, .10, (0, 3), 9, .002); s['twin'] = np.tanh(horn(57, .15, (0, 4, -12), 16, .003) * 1.4)
    N = int(.42 * SR); u = np.arange(N) / SR; f = hz(69) * (1 + .035 * np.sin(2 * np.pi * 7 * u)) * (1.045 - .10 * u / .42); p = phase(f, N)
    s['ghost'] = (np.sin(p) + .5 * np.sin(2.02 * p) + .28 * np.sin(3.05 * p) + .22 * np.sin(.5 * p)) * gate(N, .30, .006, .12) * (1 + .3 * np.sin(2 * np.pi * 23 * u)) * .6 + filt(noise(.42), 'band', (700, 2400)) * .12 * gate(N, .30, .02, .12)
    f = hz(69) * np.where(u < .09, 1, 1 - .30 * np.clip((u - .09) / .30, 0, 1) ** .8) * (1 + .05 * np.sin(2 * np.pi * 8 * u) * (u > .09)); s['mask'] = np.tanh(rich(f, N, [1, .9, .7, .5, .4, .3, .2, .14, .1], .3) * .55 + .6 * rich(f * 1.075, N, [1, .7, .4, .2]) * .5) * gate(N, .33, .004, .09)
    u = T(.7); q = hz(81); s['ding'] = fade((np.sin(2 * np.pi * q * u) + .5 * np.sin(2 * np.pi * q * 2.76 * u) * np.exp(-u * 9) + .25 * np.sin(2 * np.pi * q * 5.4 * u) * np.exp(-u * 24)) * np.exp(-u * 6.5) * np.minimum(1, u * 1500), .03)
    s['hey'] = hey(62); s['count'] = fade(filt(noise(.09), 'band', (1200, 4200)) * np.exp(-T(.09) * 70) * 1.2 + np.sin(2 * np.pi * 1180 * T(.09)) * np.exp(-T(.09) * 55) * .8)
    # 玩家：準的聲音乾脆、有音高；差一點就走音；空揮只有風聲
    d = .30; N = int(d * SR); u = T(d); fit = lambda y: np.pad(y, (0, max(0, N - len(y))))[:N]
    s['wave'] = fade(fit(hey(72, .16)) + fit(clap()) * .35 + vibes(84, d) * .35)
    s['waveoff'] = fade(rich(hz(72) * (1 - .16 * np.clip(u / d, 0, 1) + .03 * np.sin(2 * np.pi * 13 * u)), N, [1, .5, .5, .2, .2]) * gate(N, .20, .005, .09) * .5)
    u = T(.16); N = len(u); s['tap'] = np.tanh(rich(hz(93), N, [1, 0, .32, 0, .14, 0, .05]) * 1.1) * gate(N, .105, .0015, .03) * .8
    u = T(.24); N = len(u); s['tapoff'] = np.tanh(rich(hz(93) * (1 - .13 * (u > .05) + .02 * np.sin(2 * np.pi * 34 * u)), N, [1, .5, .32, .3, .14]) * .9) * gate(N, .17, .0015, .05) * .7
    u = T(.30); N = len(u); s['nope'] = fade(np.tanh(rich(118 - 50 * u, N, SQR[:14]) * 1.2) * gate(N, .2, .003, .08) * .6)
    u = T(.20); s['swish'] = fade(filt(noise(.20), 'band', (700, 3600)) * np.sin(np.pi * np.clip(u / .20, 0, 1)) ** 2)
    # 演出：都放在拍點上
    u = T(.42); s['brake'] = fade(filt(noise(.42), 'high', 3000) * np.exp(-u * 9) * np.minimum(1, u * 400) + .25 * np.sin(phase(2300 + 500 * np.exp(-u * 20), len(u))) * np.exp(-u * 26))
    u = T(.30); s['door'] = fade(filt(noise(.30), 'band', (500, 3000)) * np.exp(-((u - .07) / .05) ** 2) * .8 + np.sin(phase(150 + 60 * np.exp(-u * 40), len(u))) * np.exp(-u * 28) * .6)
    u = T(.9); s['zoom'] = fade(filt(noise(.9), 'band', (300, 2600)) * np.exp(-((u - .28) / .16) ** 2) * 1.2 + rich(170 - 80 * np.clip(u / .6, 0, 1), len(u), SAW[:12]) * np.exp(-((u - .28) / .20) ** 2) * .35)
    u = T(.62); c = sum(filt(noise(.62), 'band', (380, 1900)) * np.exp(-np.maximum(0, u - a) * 30) * (u >= a) * np.minimum(1, np.maximum(0, u - a) * 300) * g for a, g in ((0, 1), (.21, .8), (.38, .55))); s['cough'] = fade(c + sum(rich(230 - 60 * u, len(u), SAW[:10]) * np.exp(-np.maximum(0, u - a) * 34) * (u >= a) * g for a, g in ((0, .5), (.21, .4), (.38, .25))))
    u = T(.75); s['boo'] = fade(filt(noise(.75), 'band', (500, 1500)) * .2 * np.sin(np.pi * u / .75) + (np.sin(phase(hz(64) * (1 - .34 * u / .75) * (1 + .03 * np.sin(2 * np.pi * 5 * u)), len(u))) + .3 * np.sin(2 * phase(hz(64) * (1 - .34 * u / .75), len(u)))) * np.sin(np.pi * u / .75) * .55)
    u = T(.55); s['lick'] = fade(np.tanh(rich(160 + 420 * np.sin(np.pi * u / .55) * (1 + .2 * np.sin(2 * np.pi * 19 * u)), len(u), SAW[:14]) * .6) * gate(len(u), .42, .01, .12) * .6 + filt(noise(.55), 'band', (900, 3200)) * (.5 + .5 * np.sin(2 * np.pi * 27 * u)) * gate(len(u), .42, .02, .1) * .4)
    s['phew'] = fade(filt(noise(.5), 'band', (800, 2600)) * np.sin(np.pi * T(.5) / .5) ** 1.5 * .7 + .25 * np.sin(phase(hz(76) * (1 - .3 * T(.5) / .5), int(.5 * SR))) * np.sin(np.pi * T(.5) / .5) ** 2)
    n = int(.34 * SR); y = np.zeros(n)
    for a in R.integers(0, int(.010 * SR), 5): c = clap()[:n - a]; y[a:a + len(c)] += c
    s['clap'] = fade(y * .4); s['jump'] = fade(rich(300 + 900 * T(.16) / .16, int(.16 * SR), [1, .2]) * np.sin(np.pi * T(.16) / .16) * .5)
    for k, notes in (('win', ((0, 67), (.5, 72), (1, 76), (1.5, 79), (2.5, 76), (3, 84))), ('lose', ((0, 67), (1, 66), (2, 65), (3, 64)))):
        m = Mix(3.2)
        for b, p in notes:
            y = brass(p, (.36 if k == 'win' else .75) * E * (2.4 if (b, p) == notes[-1] else 1)); m.put('x', b, y, .5, 0, .2)
            if k == 'win': m.put('x', b, brass(p - 5 if p != 84 else 76, .36 * E * (2.4 if b == 3 else 1)), .35, 0, .2); m.put('x', b, kick(), .5, 0, 0)
        if k == 'win': m.put('x', 3, crash(), .3, 0, .3)
        s[k] = fade(m.stem('x').mean(0), .2)
    return {k: v / np.abs(v).max() * .9 for k, v in s.items()}


# 遊戲內與示範共用的音量（線性，乘在峰值 0.9 的提示音上）
LEVEL = dict(horn=.42, gold=.46, mini=.36, twin=.46, ghost=.46, mask=.46, ding=.36, hey=.46, wave=.50, tap=.30)
BASE = dict(horn=69, gold=69, mini=79, twin=57, ghost=69, mask=69, ding=81, hey=62, wave=72, tap=93)


def bend(y, semis):
    """跟 Unity 的 AudioSource.pitch 一樣，用播放速度改音高。"""
    r = 2 ** (semis / 12); return np.interp(np.arange(0, len(y) - 1, r), np.arange(len(y)), y)


def overlay(x, cu, who=('cue', 'player'), song=None, gain=1.):
    y = x.copy()
    for e in song or C.song():
        ev = [(h['b'], h['clip'], h['n']) for h in e['horns'] + e['chimes']] if 'cue' in who else []
        if 'player' in who: ev += [(w['b'], 'wave', w['n']) for w in ([] if e['hold'] else e['waves'])] + [(w['b'], 'tap', w['n']) for w in e['taps']]
        for b, k, n in ev: a = int(round((e['at'] + b) * B)); z = bend(cu[k], n - BASE[k]) * LEVEL[k] * gain; q = min(len(z), y.shape[1] - a); y[:, a:a + q] += z[:q]
    return y


def cue_points(song): return [int(round((e['at'] + h['b']) * B)) for e in song for h in e['horns'] + e['chimes']]


MUSIC = .40        # 遊戲裡伴奏的音量
if __name__ == '__main__':
    w = lambda n, x: sf.write(f'{OUT}/{n}.wav', x.T if x.ndim > 1 else x, SR, subtype='PCM_16')
    cu = cues()
    for k, y in cu.items(): w('Stop_' + k, y)
    m = build_song(); x = master(m, cue_points(C.song())); x *= np.interp(np.arange(x.shape[1]), (200 * B - 480, 200 * B), (1, .80)); x = polish(x); w('Stop', x); np.save(f'{OUT}/stop_dry.npy', x.astype('f4'))
    w('StopVamp', polish(vamp(), -15.5)); w('StopDrums', polish(vamp(2, False), -19))
    d = overlay(x * MUSIC, cu); w('StopDemo', d * min(1, .95 / np.abs(d).max()) if np.abs(d).max() > .95 else d * (.89 / np.abs(d).max()))
    print('song', x.shape[1] / SR, 's  loudness', round(loud(x), 1), 'peak', round(float(np.abs(x).max()), 3), '| demo loudness', round(loud(d), 1))
