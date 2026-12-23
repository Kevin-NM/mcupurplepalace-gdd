"""全遊戲配樂的譜：封面、校園與 04 到 17 關（15 除外），全部原創。每一首都從同一句「校園動機」長出來：五、六、高八度的一、三，再繞回來。
大調的關照原樣唱，小調的關用同一組音放在小調和弦上，速度與樂器換掉，聽起來像同一個學校的不同角落。
python tools/campus_music/compose.py [名稱 ...]      -> local_test/BGM/draft/<名稱>.wav（一輪，無縫循環）與 <名稱>_src.wav（前後多接幾小節，給 cover.py 用）"""
import os, sys, subprocess, importlib.util, json
import numpy as np, soundfile as sf
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../..')
_s = importlib.util.spec_from_file_location('court_compose', ROOT + '/tools/court_music/compose.py'); K = importlib.util.module_from_spec(_s); _s.loader.exec_module(K)
from synth import *
from functools import lru_cache
Song, pizz, pluck, marimba, timp, tick, brush, whistle, horn, m = K.Song, K.pizz, K.pluck, K.marimba, K.timp, K.tick, K.brush, K.whistle, K.horn, K.m
NOTE = dict(C=0, Db=1, D=2, Eb=3, E=4, F=5, Gb=6, G=7, Ab=8, A=9, Bb=10, B=11); NOTE['F#'] = 6; NOTE['C#'] = 1; NOTE['G#'] = 8

# ---------------------------------------------------------------- 樂器補充
@lru_cache(None)
def celesta(n, d=1.6): t = T(d); f = hz(n); return fade((np.sin(2 * np.pi * f * t) * np.exp(-t * 3.2) + .22 * np.sin(2 * np.pi * f * 4.0 * t) * np.exp(-t * 9) + .06 * np.sin(2 * np.pi * f * 7.1 * t) * np.exp(-t * 22)) * np.minimum(1, t / .003) * .5, .05)
@lru_cache(None)
def lead(n, d): k = int((d + .05) * SR); t = np.arange(k) / SR; f = hz(n) * (1 + .005 * np.sin(2 * np.pi * 5.6 * t) * np.clip((t - .15) * 6, 0, 1)); return filt(rich(f, k, SQR[:18], 1.4), 'low', 4200) * gate(k, d, .006, .05) * .30
@lru_cache(None)
def pulse(n, d): k = int((d + .03) * SR); t = np.arange(k) / SR; return filt(rich(hz(n), k, SAW[:26], 9), 'low', 5200) * gate(k, d, .002, .03) * .42
@lru_cache(None)
def sub(n, d): k = int((d + .05) * SR); t = np.arange(k) / SR; return np.tanh((np.sin(phase(hz(n), k)) + .35 * rich(hz(n), k, SAW[:9], 5)) * 1.3) * gate(k, d, .004, .05) * .8
@lru_cache(None)
def anvil(k): t = T(.35); f = (1240, 930, 1560)[k]; return fade(sum(a * np.sin(2 * np.pi * f * r * t) * np.exp(-t * q) for a, r, q in ((1, 1, 14), (.6, 1.41, 20), (.4, 2.09, 28), (.25, 2.9, 40))) * .3, .02)

def chord(name):
    """和弦名稱變成低音與三個中音，中音留在 A3 到 F#4 附近，換和弦時手不會跳太遠"""
    base, _, low = name.partition('/'); r = base[:2] if len(base) > 1 and base[1] in 'b#' else base[:1]; q = base[len(r):]; root = NOTE[r]
    iv = {'': (0, 4, 7), 'm': (0, 3, 7), '7': (4, 7, 10), 'm7': (3, 7, 10), 'M7': (4, 7, 11), 'sus': (0, 5, 7), 'add9': (2, 4, 7), 'm9': (3, 7, 14), 'dim': (0, 3, 6), '6': (4, 7, 9)}[q]
    mid = sorted(57 + (root + i - 57) % 12 for i in iv); b = 40 + ((NOTE[low] if low else root) - 4) % 12; return b - 12 if b > 47 else b, mid
class Tune(Song):
    def __init__(s, bpm, form, key, seed, swing=0): s.key = NOTE[key]; super().__init__(bpm, form.split(), {}, seed, swing)
    def bars(s):
        for i, c in enumerate(s.form): low, mid = chord(c); yield i, i * 4, low, mid
    def deg(s, d, base=72):
        """音級：5 是低的五音，8 是高八度的一。base 決定一音落在哪個八度"""
        o, k = divmod(d - 1, 7); one = base - 12 + s.key if s.key > 5 else base + s.key - 0; return one - (12 if s.key <= 5 else 0) + (0, 2, 4, 5, 7, 9, 11)[k] + 12 * o
    def sing(s, bar, phrase, play, g, p=.1, r=.3, up=0, stem='lead', stretch=1):
        for b, d, n in phrase: s.put(stem, bar * 4 + b * stretch, play(s.deg(d) + up, n * stretch * s.b), g, p, r)
    def pad(s, at, mid, g=.2, d=3.8, up=0): s.put('pad', at, sum(strings(n + up, d * s.b) for n in mid) / 3, g, 0, .4)
# 校園動機：四小節。A 是問，B 是答
HOOK = [(0, 5, 1), (1, 6, .5), (1.5, 8, 1), (2.5, 10, 1.5), (4, 9, 1), (5, 8, 1), (6, 6, 2)]; REPLY = [(0, 5, 1), (1, 6, .5), (1.5, 8, 1), (2.5, 9, 1.5), (4, 10, .5), (4.5, 9, .5), (5, 8, 3)]
RISE = [(0, 10, 1.5), (1.5, 12, .5), (2, 13, 2), (4, 12, 1), (5, 10, 1), (6, 9, 2)]; FALL = [(0, 13, 1), (1, 12, 1), (2, 10, 1), (3, 9, 1), (4, 8, 1.5), (5.5, 9, .5), (6, 8, 2)]
vib = lambda n, d: filt(vibes(n, max(1.2, d + .6)), 'low', 3600); vio = lambda n, d: strings(n, d); hrn = lambda n, d: horn(n - 12, d * .94); rd = lambda n, d: reed(n, d * .92); cel = lambda n, d: celesta(n); mar = lambda n, d: marimba(n, .8); brs = lambda n, d: brass(n, d * .85, .8)

def CampusTitle():     # 封面：天剛亮，大家要去學校了
    s = Tune(92, 'G Em7 C Dsus G Em7 C D ' 'G D/F# Em7 C G/B C Dsus D ' 'C D Bm7 Em7 C D G G7 ' 'C D/C Bm7 Em7 Am7 Dsus G Dsus', 'G', 1)
    for i, at, low, mid in s.bars():
        for k, b in enumerate(np.arange(0, 4, .5)): s.put('harp', at + b, pluck(mid[(0, 1, 2, 1, 2, 1, 2, 1)[k]] + (12 if i >= 8 else 0), .9, 4600, .996), .15, -.35 + .1 * k, .4)
        s.put('bass', at, pizz(low + 12 if low < 38 else low, .9), .42, 0, .15)
        if i >= 8: s.pad(at, mid, .30 if i < 16 else .42); s.put('bass', at + 2, pizz(low + 7, .7), .28, 0, .15); s.put('perc', at + 1, brush(i), .07, .2, .15); s.put('perc', at + 3, brush(i + 40), .08, .2, .15)
        if i >= 16: s.put('perc', at, kick(), .16, 0, .05); s.put('horn', at, sum(horn(n - 12, 3.4 * s.b) for n in mid) / 3, .10, 0, .4)
        if i in (8, 16, 24): s.put('perc', at, crash(), .07, .2, .5)
    s.sing(0, HOOK, cel, .20, .2, .5); s.sing(4, REPLY, cel, .20, .2, .5); s.sing(8, HOOK, mar, .22, .1, .4); s.sing(12, REPLY, mar, .22, .1, .4); s.sing(8, HOOK, vio, .30, -.2, .4); s.sing(12, REPLY, vio, .30, -.2, .4)
    s.sing(16, RISE, vio, .50, 0, .4); s.sing(20, FALL, vio, .50, 0, .4); s.sing(24, RISE, hrn, .14, .1, .4); s.sing(24, RISE, vio, .40, -.1, .4); s.sing(28, REPLY, cel, .20, .2, .5)
    return s

def CampusWalk():      # 校園：下課走路的速度，留很多空
    s = Tune(100, 'G Cadd9 G Dsus Em7 C Am7 D ' 'G Cadd9 G/B C Em7 Am7 D G ' 'C D Bm7 Em7 C Am7 Dsus D ' 'G Cadd9 G Dsus Em7 C D G ' 'Em7 Bm7 C G Am7 Em7 C D', 'G', 2, .07)
    for i, at, low, mid in s.bars():
        part = i // 8; s.put('bass', at, pizz(low + (12 if low < 38 else 0), .6), .46, -.05, .07); s.put('bass', at + 2.5, pizz(low + 7, .5), .30, -.05, .07)
        for b in (1, 3): [s.put('uke', at + b + k * .02, pluck(n, .45, 2900, .986), .13, .3, .15) for k, n in enumerate(mid)]
        if part != 4:
            for b, k in ((0, 0), (.5, 1), (1.5, 2), (2.5, 1), (3.5, 2)): s.put('mar', at + b, marimba(mid[k] + 12, .4), .10, (-.3, 0, .2)[k], .25)
        for b in (1, 3): s.put('perc', at + b, brush(int(i * 3 + b)), .08, .15, .1)
        if i % 4 == 3: s.put('perc', at + 2, tick(0), .05, -.4, .25); s.put('perc', at + 2.5, tick(1), .05, -.4, .25)
        if part in (2, 4): s.pad(at, mid, .16)
    s.sing(0, HOOK, whistle, .10, .15, .4); s.sing(8, HOOK, mar, .20, .1, .35); s.sing(12, REPLY, whistle, .10, .15, .4); s.sing(16, RISE, vib, .16, -.1, .4); s.sing(24, HOOK, whistle, .09, .1, .4, -0); s.sing(28, REPLY, mar, .19, .15, .35); s.sing(32, [(0, 10, 2), (4, 9, 2), (8, 8, 2), (12, 5, 2)], cel, .15, .2, .5)
    return s

def SoccerCup():       # 04 足球場：下課搶到球場，熱鬧的小比賽
    s = Tune(136, 'D D G A D D G A ' 'Bm G D A Bm G A A ' 'D D G A D Bm G A ' 'G A F#m Bm G A D D', 'D', 3)
    for i, at, low, mid in s.bars():
        part = i // 8
        for b, n in ((0, low), (1.5, low), (2, low + 7), (3, low + 12), (3.5, low + 7)): s.put('bass', at + b, bass(n, .42 * s.b), .34, -.03, .03, .002)
        for b in (0, 2): s.put('perc', at + b, kick(), .36, 0, .03, .002)
        for b in (1, 3): s.put('perc', at + b, snare(), .20, .05, .12, .002); s.put('perc', at + b, clap(), .16, -.15, .2, .002)
        for b in np.arange(0, 4, .5): s.put('perc', at + b, shaker(b % 1 == 0), .13, .35, .05, .002)
        for b, k in ((.5, 'open'), (1.75, 'low'), (2.5, 'open'), (3.25, 'slap')): s.put('perc', at + b, conga(k), .12, -.35, .1, .003)
        for b in (.5, 1.5, 2.5, 3.5): [s.put('org', at + b, organ(n, .22 * s.b), .07, (-.3, 0, .3)[k], .12) for k, n in enumerate(mid)]
        if part in (1, 3): s.pad(at, mid, .18)
        if i % 8 == 0: s.put('perc', at, crash(), .12, .2, .3)
        if i % 8 == 7: [s.put('perc', at + 2 + k * .25, snare(), .06 + .015 * k, .05, .1, .002) for k in range(8)]
    s.sing(0, HOOK, brs, .15); s.sing(4, REPLY, brs, .15); s.sing(8, RISE, whistle, .13, .2); s.sing(12, FALL, whistle, .13, .2); s.sing(16, HOOK, brs, .15); s.sing(20, REPLY, brs, .15); s.sing(16, HOOK, whistle, .08, .3, .3, 12); s.sing(24, RISE, brs, .14); s.sing(24, RISE, vio, .3, -.2); s.sing(28, FALL, brs, .15)
    return s

def GymRelay():        # 05 體育館：一路跑一路跳
    s = Tune(146, 'C C F G C Am F G ' 'F G Em Am F G C C ' 'C C F G C Am F G ' 'Am F C G Am F G G ' 'F G Em Am Dm G C G', 'C', 4, .05)
    for i, at, low, mid in s.bars():
        part = i // 8; lw = low if low >= 38 else low + 12
        for b, n in enumerate((lw, lw + 7, lw + 12, lw + 7)): s.put('bass', at + b, pizz(n - 12 if n > 50 else n, .4), .60, -.04, .04, .002); s.put('bass', at + b, bass(n - 12 if n > 50 else n, .35 * s.b), .16, -.04, .03, .002)
        for b in (.5, 1.5, 2.5, 3.5): [s.put('keys', at + b, keys(n, .2 * s.b), .11, (-.3, 0, .3)[k], .12, .002) for k, n in enumerate(mid)]
        s.put('perc', at, kick(), .34, 0, .03, .002); s.put('perc', at + 2, kick(), .30, 0, .03, .002); s.put('perc', at + 1, snare(), .16, .05, .12, .002); s.put('perc', at + 3, snare(), .17, .05, .12, .002)
        for b in np.arange(0, 4, .5): s.put('perc', at + b, hat(False), .05, .3, .05, .002)
        if part in (1, 4): [s.put('mar', at + b, marimba(mid[int(b * 2) % 3] + 12, .3), .13, .3 - .2 * (b % 1), .2) for b in np.arange(0, 4, .5)]
        if part == 3: s.pad(at, mid, .24)
        if i % 8 == 0: s.put('perc', at, crash(), .10, .2, .3)
        if i % 4 == 3: s.put('perc', at + 3, tick(0), .09, -.4, .2); s.put('perc', at + 3.5, tick(1), .09, -.4, .2)
    s.sing(0, HOOK, mar, .26, .1, .25); s.sing(0, HOOK, rd, .16, -.1); s.sing(4, REPLY, mar, .26, .1, .25); s.sing(4, REPLY, rd, .16, -.1); s.sing(8, RISE, brs, .13); s.sing(12, FALL, brs, .13); s.sing(16, HOOK, whistle, .12, .2); s.sing(20, REPLY, whistle, .12, .2); s.sing(24, [(0, 6, 2), (2, 8, 2), (4, 10, 2), (6, 9, 2)], vio, .4); s.sing(28, [(0, 6, 2), (2, 8, 2), (4, 9, 4)], vio, .4); s.sing(32, RISE, brs, .14); s.sing(36, REPLY, brs, .14)
    return s

def LibraryNight():    # 06 圖書館：關燈以後，只剩檯燈和貓頭鷹
    s = Tune(66, 'Am9' .replace('Am9', 'Am7') + ' FM7 Cadd9 G Am7 FM7 Dm7 Em7 ' 'FM7 G Em7 Am7 Dm7 FM7 Esus Em7 ' 'Am7 FM7 Cadd9 G FM7 Em7 Dm7 Esus', 'C', 5)
    for i, at, low, mid in s.bars():
        s.put('bass', at, pizz(low if low >= 40 else low + 12, 1.2), .34, 0, .25)
        for b, k in ((0, 0), (1, 1), (2, 2), (3, 1)): s.put('keys', at + b, celesta(mid[k], 1.8), .13, (-.3, 0, .3)[k], .45, .008)
        s.pad(at, mid, .22 if i % 8 > 3 else .14); s.put('perc', at + 2, tick(1), .018, .4, .4)
    s.sing(0, [(0, 5, 2), (2, 6, 1), (3, 8, 2), (5, 10, 3)], vib, .17, .15, .5, 0); s.sing(4, [(0, 9, 2), (2, 8, 2), (4, 6, 3)], vib, .16, .15, .5); s.sing(9, [(0, 10, 2), (2, 9, 2), (4, 8, 2), (6, 6, 2)], vio, .28, -.1, .5); s.sing(16, HOOK, cel, .15, .2, .55, 0); s.sing(20, [(0, 8, 2), (2, 9, 2), (4, 8, 1), (5, 6, 3)], vib, .15, .15, .5)
    return s

def CustomsDesk():     # 07 海關：旅行的心情，蓋章的節奏
    s = Tune(112, 'D G D A Bm Em7 A D ' 'G A F#m Bm Em7 A D D7 ' 'G A F#m Bm G Em7 Asus A ' 'D G D A Bm G A D', 'D', 6, .05)
    for i, at, low, mid in s.bars():
        part = i // 8; s.put('bass', at, pizz(low, .6), .54, -.05, .06); s.put('bass', at + 2, pizz(low + 7 if low < 42 else low - 5, .5), .40, -.05, .06)
        for b in (1, 3): [s.put('acc', at + b, reed(n, .30 * s.b), .11, (-.3, 0, .3)[k], .15) for k, n in enumerate(mid)]
        for b in (1.5, 2.5, 3.5): s.put('uke', at + b, pluck(mid[int(b) % 3] + 12, .35, 3400, .985), .10, .35, .15)
        for b in np.arange(0, 4, .5): s.put('perc', at + b, shaker(b % 1 == 0), .09, .3, .06)
        s.put('perc', at + 1, conga('heel'), .16, -.2, .08); s.put('perc', at + 3, conga('heel'), .18, -.2, .08)
        if i % 4 == 3: s.put('perc', at + 3.5, tick(1), .10, -.35, .2)
        if part == 2: s.pad(at, mid, .20)
    s.sing(0, HOOK, rd, .24, .1); s.sing(4, REPLY, rd, .24, .1); s.sing(8, RISE, mar, .22, .15, .35); s.sing(12, FALL, mar, .22, .15, .35); s.sing(16, [(0, 10, 2), (2, 9, 2), (4, 8, 2), (6, 6, 2)], vio, .36, -.1); s.sing(20, [(0, 8, 2), (2, 6, 2), (4, 5, 4)], vio, .36, -.1); s.sing(24, HOOK, whistle, .12, .15); s.sing(28, REPLY, rd, .24, .1)
    return s

def MagnetLab():       # 08 電磁拔河：玩具機器人，拉過來、拉過去
    s = Tune(118, 'C C F G C C Am G ' 'F G C Am F G C C ' 'Am Am F F Dm Dm G G ' 'C C F G Am F G C', 'C', 7)
    for i, at, low, mid in s.bars():
        part = i // 8; lw = low if low >= 38 else low + 12
        for b, n in ((0, lw), (.75, lw), (1.5, lw + 7), (2, lw), (2.75, lw + 12), (3.5, lw + 7)): s.put('bass', at + b, sub(n - 12 if n > 47 else n, .38 * s.b), .34, 0, .03, .002)
        for k in range(8): s.put('arp', at + k * .5, lead(mid[(0, 2, 1, 2)[k % 4]] + 12, .16 * s.b), .11, -.4 + .8 * (k % 2), .15, .002)
        s.put('perc', at, kick(), .34, 0, .03, .002); s.put('perc', at + 2.5, kick(), .26, 0, .03, .002)
        for b in (1, 3): s.put('perc', at + b, clap(), .15, .05, .15, .002); s.put('perc', at + b, anvil(int(b) // 2), .10, -.25, .2, .002)
        for b in (.5, 1.5, 2.5, 3.5): s.put('perc', at + b, hat(False), .05, .3, .05, .002)
        if i % 4 == 3: s.put('perc', at + 3.5, anvil(2), .11, .35, .25, .002)
        if part == 2: s.pad(at, mid, .26)
        if part == 2 and i % 2 == 1: s.put('fx', at, theremin((mid[0] + 12, mid[2] + 12, mid[0] + 12), (1.2 * s.b, 1.4 * s.b, 1.2 * s.b)), .07, .2, .3)
    s.sing(0, HOOK, lead, .22, .1, .25); s.sing(4, REPLY, lead, .22, .1, .25); s.sing(8, RISE, mar, .25, .1, .3); s.sing(12, REPLY, mar, .25, .1, .3); s.sing(16, [(0, 6, 3), (4, 8, 3), (8, 6, 3), (12, 9, 3)], hrn, .15); s.sing(24, HOOK, lead, .22, .1, .25); s.sing(24, HOOK, mar, .16, -.2, .3); s.sing(28, REPLY, lead, .22, .1, .25)
    return s

def FiberRush():       # 09 光纖衝浪：全速前進
    s = Tune(164, 'Am Am F F C C G G ' 'Am Am F F C G Am Am ' 'F G Am C F G Em Am ' 'F G Am C Dm F G G ' 'Am Am F F C C G G ' 'F G Am C F G Am Am', 'C', 8)
    for i, at, low, mid in s.bars():
        part = i // 8; calm = part == 0 and i < 4
        for k in range(8): s.put('bass', at + k * .5, sub(low + (12 if k % 2 else 0), .40 * s.b), .30 if k % 2 == 0 else .22, 0, .02, .001)
        for k in range(16): s.put('arp', at + k * .25, pulse(mid[(0, 1, 2, 1, 2, 0, 2, 1)[k % 8]] + (12 if k % 16 > 7 else 0) + (12 if part in (2, 5) else 0), .18 * s.b), .13 if k % 4 else .18, -.45 + .9 * (k % 2), .16, .001)
        if not calm:
            for b in range(4): s.put('perc', at + b, kick(), .42, 0, .02, .001)
            for b in (1, 3): s.put('perc', at + b, snare(), .20, .05, .12, .001); s.put('perc', at + b, clap(), .14, -.1, .15, .001)
        for b in np.arange(0, 4, .5): s.put('perc', at + b, hat(b % 1 == .5), .05, .3, .05, .001)
        if part in (2, 3, 5): s.pad(at, mid, .34)
        if i % 8 == 0: s.put('perc', at, crash(), .15, .2, .3)
        if i % 8 == 7: [s.put('perc', at + 2 + k * .25, snare(), .07 + .02 * k, .05, .1, .001) for k in range(8)]
    S2 = 1; s.sing(8, HOOK, lead, .20, .1, .3); s.sing(12, REPLY, lead, .20, .1, .3); s.sing(16, RISE, lead, .22, .1, .3); s.sing(20, FALL, lead, .22, .1, .3); s.sing(24, RISE, vio, .5, -.1, .35); s.sing(28, [(0, 9, 2), (2, 10, 2), (4, 12, 4)], vio, .5, -.1, .35); s.sing(32, HOOK, lead, .20, .1, .3); s.sing(36, REPLY, lead, .20, .1, .3); s.sing(40, RISE, lead, .22, .1, .3, 0); s.sing(40, RISE, vio, .4, -.2, .35); s.sing(44, FALL, lead, .22, .1, .3)
    return s

def ExamLoop():        # 11 考場：午後三點，好像哪裡不對
    s = Tune(84, 'CM7 CM7 Bm7 Bm7 CM7 CM7 Am7 Bm7 ' 'Em7 Em7 CM7 CM7 Am7 Am7 Bsus Bm7 ' 'CM7 CM7 Bm7 Bm7 Am7 CM7 Bsus Bsus', 'G', 9)
    for i, at, low, mid in s.bars():
        s.put('bass', at, pizz(low if low >= 40 else low + 12, .9), .44, 0, .15); s.put('bass', at + 2.5, pizz((low if low >= 40 else low + 12) + 7, .5), .20, 0, .15)
        for b, k in ((0, 0), (.75, 1), (1.5, 2), (2.25, 1), (3, 2)): s.put('mar', at + b, marimba(mid[k], .6), .19, (-.35, 0, .35)[k], .3)      # 五個音排在四拍裡，永遠差一點
        for b in range(4): s.put('perc', at + b, tick(b % 2), .055, .4, .25, .001)
        if i % 8 >= 4: s.pad(at, mid, .16)
        if i % 8 == 7: s.put('fx', at + 1, theremin((mid[2] + 12, mid[2] + 11, mid[2] + 12), (1.2 * s.b, .9 * s.b, .9 * s.b), .012), .05, -.3, .5)
    s.sing(2, [(0, 5, 1), (1, 6, .5), (1.5, 8, 1.5)], rd, .14, .15, .4); s.sing(8, [(0, 5, 1), (1, 6, .5), (1.5, 8, 1), (2.5, 10, 1.5), (4, 9, 1), (5, 8, 1), (6, 7, 2)], vib, .17, .1, .45); s.sing(18, [(0, 10, 1.5), (2, 9, 1.5), (4, 7, 3)], rd, .13, .15, .4)
    return s

def DormNight():       # 12 守夜：幾乎沒有音樂，只有房間在呼吸
    s = Tune(54, 'Dm7 Dm7 Bb Bb Gm Gm Asus Am7 ' 'Dm7 Dm7 F Bb Gm Dm7 Asus Asus', 'F', 10)
    for i, at, low, mid in s.bars():
        s.put('pad', at, strings(low if low >= 36 else low + 12, 3.9 * s.b), .42, -.1, .5); s.put('pad', at, strings(mid[0], 3.9 * s.b), .16, .25, .5)
        if i % 2 == 0: s.put('keys', at + 1, celesta(mid[1] + 12, 2.4), .10, -.35, .6, .01)
        if i % 4 == 3: s.put('keys', at + 2.5, celesta(mid[2] + 12, 2.4), .08, .35, .6, .01)
        if i % 8 == 5: s.put('low', at + 2, timp(m('D2')), .10, 0, .6)
    s.sing(4, [(0, 5, 2), (2, 6, 1), (3, 8, 4)], vib, .11, .1, .6); s.sing(12, [(0, 10, 2), (2, 9, 2), (4, 6, 3)], vib, .10, -.1, .6)
    return s

def MovingDay():       # 13 搬家：太陽很好，箱子很多，不急
    s = Tune(88, 'G Cadd9 G Dsus C G Am7 D ' 'C D G/B C Am7 D G G ' 'Em7 C G D Em7 C Am7 Dsus ' 'G Cadd9 G Dsus C Dsus G G', 'G', 11, .10)
    for i, at, low, mid in s.bars():
        part = i // 8; s.put('bass', at, pizz(low + (12 if low < 38 else 0), .7), .50, -.05, .08); s.put('bass', at + 2, pizz(low + 7, .6), .34, -.05, .08)
        for b in (0, 1, 1.5, 2.5, 3): [s.put('uke', at + b + k * .018, pluck(n, .5, 3000, .988), .12 if b % 1 == 0 else .08, .25, .15) for k, n in enumerate(mid)]
        for b in (1, 3): s.put('perc', at + b, brush(int(i * 3 + b)), .11, .15, .1)
        if i % 2 == 1: s.put('perc', at + 3.5, tick(1), .06, -.4, .2)
        if part in (1, 2): s.pad(at, mid, .15)
    s.sing(0, HOOK, whistle, .13, .1, .35); s.sing(4, [(0, 8, 1), (1, 6, 1), (2, 5, 2), (4, 6, 1), (5, 8, 1), (6, 9, 2)], whistle, .13, .1, .35); s.sing(8, RISE, mar, .22, .1, .3); s.sing(12, REPLY, mar, .22, .1, .3); s.sing(16, [(0, 8, 2), (2, 6, 2), (4, 5, 2), (6, 9, 2)], rd, .20, -.1); s.sing(20, [(0, 8, 2), (2, 6, 2), (4, 6, 1), (5, 8, 1), (6, 9, 2)], rd, .20, -.1); s.sing(24, HOOK, whistle, .13, .1, .35); s.sing(28, REPLY, mar, .22, .1, .3)
    return s

def SeasonGarden():    # 14 明園：紙做的四季，一翻一頁
    s = Tune(72, 'Gm7 Eb Bb F Gm7 Cm7 Dsus Dm7 ' 'Eb F Gm7 Bb Cm7 Eb Dsus Dm7 ' 'Gm7 Eb Bb F Eb Dm7 Cm7 Dsus', 'Bb', 12)
    for i, at, low, mid in s.bars():
        s.put('bass', at, pizz(low if low >= 40 else low + 12, 1.0), .36, 0, .2)
        for b, k in ((0, 0), (.5, 1), (1, 2), (2, 1), (2.5, 2), (3.25, 0)): s.put('koto', at + b, pluck(mid[k] + (12 if k == 0 and b else 0), 1.1, 4300, .997), .16, (-.3, 0, .3)[k], .35, .008)
        if i % 8 >= 4 or i >= 8: s.pad(at, mid, .20)
        if i % 4 == 0: s.put('perc', at, celesta(mid[2] + 12, 2), .08, .4, .6)
    s.sing(0, HOOK, whistle, .11, .1, .5); s.sing(4, [(0, 9, 2), (2, 8, 2), (4, 6, 3)], whistle, .11, .1, .5); s.sing(8, RISE, vio, .34, -.1, .5); s.sing(12, FALL, vio, .34, -.1, .5); s.sing(16, HOOK, cel, .16, .2, .5); s.sing(20, [(0, 9, 1.5), (1.5, 8, .5), (2, 6, 2), (4, 5, 1), (5, 6, 3)], whistle, .10, .1, .5)
    return s

def FoldStreet():      # 16 側門：整條街像立體書，翻過來翻過去
    s = Tune(120, 'G E7 Am D7 G E7 Am D7 ' 'C D7 Bm Em C D7 G G ' 'Em Em Am Am D7 D7 G D7 ' 'G E7 Am D7 C D7 G G', 'G', 13, .12)
    for i, at, low, mid in s.bars():
        part = i // 8; lw = low if low >= 38 else low + 12
        s.put('bass', at, pizz(lw, .5), .58, -.05, .06); s.put('bass', at + 1, pizz(lw + 4, .3), .30, -.05, .06); s.put('bass', at + 2, pizz(lw + 7, .5), .48, -.05, .06); s.put('bass', at + 3, pizz(lw + 9 if i % 2 else lw + 4, .3), .32, -.05, .06)
        for b in (1, 3): [s.put('keys', at + b, pluck(n, .25, 4600, .98), .16, (-.3, 0, .3)[k], .12) for k, n in enumerate(mid)]
        for b in (1, 3): s.put('perc', at + b, brush(int(i * 5 + b)), .15, .1, .1)
        s.put('perc', at + 1.5, tick(0), .09, .35, .15); s.put('perc', at + 3.5, tick(1), .09, -.35, .15)
        if i % 4 == 3: s.put('perc', at + 2, guiro(.35), .05, .3, .1)
        if part == 2: s.pad(at, mid, .16)
    s.sing(0, HOOK, rd, .24, .1); s.sing(4, REPLY, rd, .24, .1); s.sing(8, RISE, mar, .24, .1, .3); s.sing(12, FALL, mar, .24, .1, .3); s.sing(16, [(0, 6, 1), (1, 8, 1), (2, 6, 2), (4, 8, 1), (5, 10, 1), (6, 8, 2)], hrn, .16); s.sing(20, [(0, 9, 1), (1, 10, 1), (2, 9, 2), (4, 8, 3)], hrn, .16); s.sing(24, HOOK, whistle, .12, .2); s.sing(24, HOOK, rd, .15, -.1); s.sing(28, REPLY, rd, .24, .1)
    return s

def exam(bpm, form, seed, heat):
    """17 正門：三個階段是同一首越演越烈。heat 0 對峙、1 反攻、2 全校一起上"""
    s = Tune(bpm, form, 'F', seed)
    for i, at, low, mid in s.bars():
        for k in range(8): s.put('bass', at + k * .5, bass(low + (12 if k in (3, 6) and low < 41 else 0), .40 * s.b), .32, -.03, .03, .002)
        step = .5 if heat == 0 else .25
        for k in range(int(4 / step)): n = mid[(0, 1, 2, 1)[k % 4]] + (12 if heat and k % 8 > 3 else 0); s.put('ost', at + k * step, filt(strings(n, step * .7 * s.b), 'low', 4000), .30 if k % 4 == 0 else .19, -.35 + .7 * (k % 2), .14, .002)
        for b in ((0, 2) if heat == 0 else (0, 1.5, 2, 3.5)): s.put('perc', at + b, kick(), .40, 0, .03, .002)
        for b in (1, 3): s.put('perc', at + b, snare(), .16 + .05 * heat, .05, .12, .002)
        if heat:
            for b in np.arange(0, 4, .5): s.put('perc', at + b, hat(False), .05, .3, .05, .002)
        if heat < 2 and i % 4 == 0: s.put('perc', at, timp(m('F2')), .26, 0, .25); s.put('perc', at + 1.5, timp(m('C2') + 12), .16, 0, .25)
        if heat == 2:
            for b in (1, 3): s.put('perc', at + b, clap(), .16, -.1, .2, .002)
            s.put('pad', at, sum(brass(n, 3.4 * s.b, .5) for n in mid) / 3, .15, 0, .3)
        else: s.pad(at, mid, .22)
        if i % 8 == 0: s.put('perc', at, crash(), .15, .2, .3)
        if i % 8 == 7: [s.put('perc', at + 2 + k * .25, snare(), .07 + .02 * k, .05, .1, .002) for k in range(8)]
    return s
def FinalExam():       # 第一階段：對峙，動機藏在小調裡
    s = exam(132, 'Dm Dm Bb C Dm Dm Gm Am ' 'Bb C Dm F Gm Bb C C ' 'Dm Dm Bb C Dm Bb C Dm', 14, 0); s.sing(0, HOOK, hrn, .20); s.sing(4, [(0, 6, 1.5), (1.5, 8, .5), (2, 9, 2), (4, 10, 1), (5, 9, 1), (6, 7, 2)], hrn, .20); s.sing(8, RISE, vio, .5, -.1); s.sing(12, [(0, 9, 2), (2, 10, 2), (4, 12, 4)], vio, .5, -.1); s.sing(16, HOOK, brs, .14); s.sing(20, [(0, 6, 1), (1, 8, 1), (2, 9, 2), (4, 6, 4)], brs, .14); return s
def FinalExam2():      # 第二階段：反攻
    s = exam(144, 'F C Dm Bb F C Bb C ' 'Dm Bb F C Dm Bb C C ' 'Bb C Am Dm Bb C F C', 15, 1); s.sing(0, HOOK, brs, .16); s.sing(4, REPLY, brs, .16); s.sing(8, [(0, 6, 2), (2, 8, 2), (4, 10, 2), (6, 9, 2)], vio, .5, -.1); s.sing(12, [(0, 8, 2), (2, 9, 2), (4, 10, 2), (6, 12, 2)], vio, .5, -.1); s.sing(16, RISE, brs, .16); s.sing(20, FALL, brs, .16); return s
def FinalExam3():      # 第三階段：全校一起上，封面那一句回來了
    s = exam(156, 'F C/E Dm Bb F/A Bb C C7 ' 'Bb C Am Dm Gm C F F7 ' 'Bb C F Dm Bb C F C ' 'F C/E Dm Bb F/A Bb C F', 16, 2); s.sing(0, HOOK, brs, .18); s.sing(4, REPLY, brs, .18); s.sing(0, HOOK, vio, .35, -.2, .3, 12); s.sing(4, REPLY, vio, .35, -.2, .3, 12); s.sing(8, RISE, brs, .18); s.sing(12, FALL, brs, .18); s.sing(16, RISE, vio, .55, -.1); s.sing(16, RISE, hrn, .15, .2); s.sing(20, FALL, vio, .55, -.1); s.sing(24, HOOK, brs, .18); s.sing(24, HOOK, whistle, .10, .3, .3, 0); s.sing(28, REPLY, brs, .18); s.sing(28, REPLY, vio, .4, -.2); return s

SONGS = {f.__name__: f for f in (CampusTitle, CampusWalk, SoccerCup, GymRelay, LibraryNight, CustomsDesk, MagnetLab, FiberRush, ExamLoop, DormNight, MovingDay, SeasonGarden, FoldStreet, FinalExam, FinalExam2, FinalExam3)}
OUT = ROOT + '/local_test/BGM/draft'; PRE = 2
def make(k):
    s = SONGS[k](); y = s.loop(); wrap = lambda f, v: f(np.concatenate([v, v], 1))[:, v.shape[1]:]
    y = wrap(lambda v: squash(filt(filt(v, 'high', 36), 'low', 10500, 1) / np.abs(y).max() * .8, .42, 2.0), y); w = f'{OUT}/{k}.wav'; sf.write(w, y.T, SR, 'PCM_24'); i, _, _ = K.lufs(w); y = wrap(lambda v: limit(v * 10 ** ((-18 - i) / 20), .84), y); sf.write(w, y.T, SR, 'PCM_24')
    bar = 4 * s.spb; POST = len(s.form) + 4 if k[:9] == 'FinalExam' or k == 'DormNight' else 6      # 演奏版開頭會淡入、結尾會收尾，短的曲子多給一輪，才能從中間剪
    sf.write(f'{OUT}/{k}_src.wav', np.concatenate([y[:, -PRE * bar:], y, np.concatenate([y, y], 1)[:, :POST * bar]], 1).T, SR, 'PCM_16'); i, r, p = K.lufs(w); json.dump(dict(bpm=s.spb and 60 * SR / s.spb, bar=bar, bars=len(s.form), pre=PRE, post=POST, key=k), open(f'{OUT}/{k}.json', 'w'))
    c = librosa_chroma(y) if '-v' in sys.argv else ''; print(f'{k:14s} {60 * SR / s.spb:5.1f} 拍　{len(s.form)} 小節　{y.shape[1] / SR:5.1f} 秒　{i:.1f} LUFS　起伏 {r:.1f}　峰值 {p:.1f} {c}', flush=True)
def librosa_chroma(y):
    import librosa; c = librosa.feature.chroma_cqt(y=librosa.resample(y.mean(0), orig_sr=SR, target_sr=22050), sr=22050).mean(1); n = 'C C# D Eb E F F# G G# A Bb B'.split(); return ' '.join(n[i] for i in np.argsort(-c)[:7])
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); todo = [a for a in sys.argv[1:] if a[0] != '-'] or list(SONGS)
    if len(todo) == 1: make(todo[0])
    else:
        jobs = todo[:]; run = []; bad = 0      # 同時最多八首
        while jobs or run:
            while jobs and len(run) < 8: run.append(subprocess.Popen([sys.executable, os.path.abspath(__file__), jobs.pop(0), '-v']))
            bad |= run.pop(0).wait()
        sys.exit(bad)
