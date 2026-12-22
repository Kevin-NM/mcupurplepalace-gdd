"""第 15 關《末班車節拍》的譜面。音樂、提示音與遊戲判定都讀同一份資料，所以不會各走各的。
一格 = 8 拍。喇叭唱完那一拍招手；門鈴怎麼唱，兩拍後就怎麼嗶。"""
import json, sys

BPM, RATE = 120, 48000
SPB = RATE * 60 // BPM            # 每拍 24000 個取樣點，整數
BUS, MINI, TWIN, GHOST, MASK, GOLD = range(6)
MAJ, MIN = (0, 4, 7, 12), (0, 3, 7, 12)
ROOT = dict(C=60, D=62, E=64, F=65, G=67, A=69, B=71)


def chord(name):
    """'Am' -> (根音 MIDI, 音程)；升記號寫成 F#m。"""
    m = name.endswith('m'); r = ROOT[name[0]] + ('#' in name)
    return r, (MIN if m else MAJ)


def tone(name, k, low):
    """和弦的第 k 個音（0 根 1 三 2 五 3 八度），移到 low 以上的第一個八度。"""
    r, iv = chord(name); n = r + iv[k]
    while n >= low + 12: n -= 12
    while n < low: n += 12
    return n


def up(n, above):
    while n <= above: n += 12
    return n


def note(b, n, clip=''): return dict(b=float(b), n=float(n), clip=clip)


def bus(at, kind, c1, c2, chime='2'):
    """一班車。c1 是喇叭那一小節的和弦，c2 是門鈴那一小節的和弦。"""
    e = dict(at=float(at), kind=kind, hold=kind in (GHOST, MASK), length=8.0, horns=[], waves=[], chimes=[], taps=[])
    if kind in (BUS, GOLD):
        a, b, c = tone(c1, 1, 62), tone(c1, 1, 62), up(tone(c1, 2, 62), tone(c1, 1, 62))
        clip = 'gold' if kind == GOLD else 'horn'
        e['horns'] = [note(0, a, clip), note(1, b, clip), note(2, c, clip)]
        e['waves'] = [note(3, up(tone(c1, 0, 60), c))]
    elif kind == TWIN:
        lo, hi = tone(c1, 0, 53), tone(c1, 1, 53)
        e['horns'] = [note(0, lo, 'twin'), note(.5, lo, 'twin'), note(1, hi, 'twin'), note(1.5, hi, 'twin')]
        w = tone(c1, 2, 64); e['waves'] = [note(2, w), note(3, up(tone(c1, 0, 60), w))]
    elif kind == MINI:
        e['length'] = 4.0; p = tone(c1, 2, 72)
        e['horns'] = [note(0, p, 'mini'), note(.5, p, 'mini')]
        e['waves'] = [note(1, tone(c1, 0, 72))]
        e['chimes'] = [note(2, tone(c2, 1, 81), 'ding')]
        e['taps'] = [note(3, tone(c2, 0, 88))]
        return e
    elif kind == GHOST:
        t = tone(c1, 2, 60); e['horns'] = [note(0, t, 'ghost'), note(1, t - 1, 'ghost'), note(2, t - 2, 'ghost')]
        e['waves'] = [note(3, t)]
        return e
    elif kind == MASK:
        a = tone(c1, 1, 62); e['horns'] = [note(0, a, 'horn'), note(1, a, 'horn'), note(2, up(tone(c1, 2, 62), a), 'mask')]
        e['waves'] = [note(3, a)]
        return e
    beats = {'2': (4, 5), '3': (4, 4.5, 5), 's': (4.5, 5), '4': (4, 4.5, 5, 5.5)}[chime]
    five, three = tone(c2, 2, 79), tone(c2, 1, 79); t5 = tone(c2, 2, 86); t8 = up(tone(c2, 0, 86), t5 - 1)
    for i, b in enumerate(beats):
        last = i == len(beats) - 1
        e['chimes'].append(note(b, three if last else five, 'ding')); e['taps'].append(note(b + 2, t8 if last else t5))
    if kind == GOLD:   # 上車之後大家倒數三下，最後一拍一起揮手出發
        e['length'] = 16.0; r = tone(c2, 0, 60)
        e['horns'] += [note(8, r, 'hey'), note(9, r + 2, 'hey'), note(10, r + 4, 'hey')]; e['waves'].append(note(11, r + 7))
    return e


# 正式曲：段落名、每格的兩個和弦、每格的車
FORM = [
    ('intro', ['C|Am', 'F|G'], [None, None]),
    ('A', ['C|Am', 'F|G', 'C|Am', 'F|G'], ['B2', 'B2', 'B3', 'MM']),
    ('B', ['Am|Dm', 'F|G', 'Am|E', 'F|G'], ['G', 'B2', 'K', 'MM']),
    ('break', ['F|G'], [None]),
    ('C', ['F|C', 'G|Am', 'F|C', 'Dm|G'], ['T2', 'B3', 'T2', 'G']),
    ('quiet', ['C|Am', 'F|A'], ['B2', 'K']),
    ('final', ['D|Bm', 'G|A', 'D|Bm', 'Em|A', 'G|D', 'Em|A'], ['B3', 'T2', 'MM', 'K', 'Bs', 'T3']),
    ('gold', ['D|Bm', 'G|A'], ['GOLD', None]),
    ('outro', ['D|Bm', 'G|D'], [None, None]),
]
CODE = {'B': BUS, 'T': TWIN}


def slots():
    out = []
    for name, chords, cars in FORM:
        for i, (c, k) in enumerate(zip(chords, cars)): out.append((name, i, *c.split('|'), k))
    return out


def song():
    out = []
    for s, (name, i, c1, c2, k) in enumerate(slots()):
        at = s * 8
        if k is None: continue
        if k == 'G': out.append(bus(at, GHOST, c1, c2))
        elif k == 'K': out.append(bus(at, MASK, c1, c2))
        elif k == 'MM': out += [bus(at, MINI, c1, c1), bus(at + 4, MINI, c2, c2)]
        elif k == 'GOLD': out.append(bus(at, GOLD, c1, c2, '4'))
        else: out.append(bus(at, CODE[k[0]], c1, c2, k[1]))
    return out


LESSONS = [
    dict(title='普通車', need=2, buses=[bus(0, BUS, 'C', 'Am'), bus(0, BUS, 'F', 'G')]),
    dict(title='三人刷卡', need=1, buses=[bus(0, BUS, 'C', 'Am', '3'), bus(0, BUS, 'F', 'G', '3')]),
    dict(title='小巴', need=1, buses=[bus(0, MINI, 'C', 'C'), bus(0, MINI, 'Am', 'Am')]),
    dict(title='雙節車', need=1, buses=[bus(0, TWIN, 'C', 'Am'), bus(0, TWIN, 'F', 'G')]),
    dict(title='幽靈車', need=1, buses=[bus(0, GHOST, 'C', 'Am'), bus(0, GHOST, 'F', 'G')]),
    dict(title='戴面具的幽靈車', need=1, buses=[bus(0, MASK, 'C', 'Am'), bus(0, MASK, 'F', 'G')]),
]


def export(path):
    n = len(slots()) * 8
    d = dict(bpm=BPM, beats=float(n), sections=[], song=song(), lessons=LESSONS)
    at = 0
    for name, c, _ in FORM: d['sections'].append(dict(name=name, at=float(at))); at += 8 * len(c)
    json.dump(d, open(path, 'w', encoding='utf-8', newline='\n'), ensure_ascii=False, separators=(',', ':'))
    acts = sum(len(b['taps']) + (0 if b['hold'] else len(b['waves'])) for b in d['song'])
    print('chart', n, 'beats', n * 60 / BPM, 's', len(d['song']), 'buses', acts, 'presses', sum(b['hold'] for b in d['song']), 'holds')


if __name__ == '__main__': export(sys.argv[1] if len(sys.argv) > 1 else 'StopChart.json')
