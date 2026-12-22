# Textures for level 01: the nine word tiles (alpha = the inked part, so the shader can light it), the squared manuscript paper, the print atlas of the
# editing room, the proof stamp, and the HUD icons.    python words_tex.py      writes into ./tex like the other texture scripts
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from textures import noise, save
from words_map import REG, SIZE, GLYPH
PI = math.pi; rnd = random.Random(1); F = lambda s, b=True: ImageFont.truetype('C:/Windows/Fonts/msjhbd.ttc' if b else 'C:/Windows/Fonts/msjh.ttc', int(s))
INK = (44, 38, 66); CREAM = (255, 246, 222); RED = (212, 60, 52); VIO = (118, 66, 190); TEAL = (28, 122, 122); GOLD = (246, 184, 60); BLUE = (52, 116, 200); PLUM = (150, 44, 104); BEAR = (214, 116, 46); BOX = (152, 100, 58); CYAN = (96, 236, 226); NAVY = (30, 44, 84); GREEN = (74, 156, 96)
COL = (BEAR, VIO, TEAL, BOX, INK, RED, PLUM, GOLD, BLUE)
def fit(d, box, t, c, size, b=True):
    x0, y0, x1, y1 = box
    while size > 8:
        l, u, r, q = d.textbbox((0, 0), t, font=F(size, b), anchor='lt')
        if r - l <= x1 - x0 and q - u <= y1 - y0: break
        size -= 2
    l, u, r, q = d.textbbox((0, 0), t, font=F(size, b), anchor='lt'); d.text(((x0 + x1 - r - l) / 2, (y0 + y1 - q - u) / 2), t, font=F(size, b), fill=c, anchor='lt')
def grain(a, k=.07): g = noise(256, 256, 7, 7, 3); g = np.asarray(Image.fromarray((g * 255).astype('u1')).resize((a.shape[1], a.shape[0]), Image.BICUBIC)).astype('f') / 255; a[..., :3] *= (1 - k * .7 + k * g)[..., None]; return a

# ---------------- word tiles, the same look as the tiles outside the building: a fat block, a cream frame, one character
S = 2048; C = S // 3; K = 2; out = np.zeros((S, S, 4), 'f')
def picture(d, k, x, y, r):
    """a small drawing of the thing a noun stands for"""
    e = lambda cx, cy, a, b, c=255: d.ellipse((x + (cx - a) * r, y + (cy - b) * r, x + (cx + a) * r, y + (cy + b) * r), fill=c)
    if k == 0: e(-.62, -.55, .34, .34); e(.62, -.55, .34, .34); e(0, .05, .86, .78); e(-.32, -.05, .11, .13, 0); e(.32, -.05, .11, .13, 0); e(0, .34, .16, .11, 0)
    elif k == 1: e(-.45, .15, .48, .46); e(.45, .15, .48, .46); e(0, -.15, .58, .58); d.rectangle((x - .5 * r, y + .2 * r, x + .5 * r, y + .61 * r), fill=255); e(-.22, -.05, .09, .14, 0); e(.22, -.05, .09, .14, 0)
    elif k == 2: d.pieslice((x - .66 * r, y - .9 * r, x + .66 * r, y + .42 * r), 180, 360, fill=255); d.rectangle((x - .66 * r, y - .24 * r, x + .66 * r, y + .8 * r), fill=255); d.line((x, y - .8 * r, x, y + .8 * r), fill=0, width=int(.10 * r)); e(-.18, .2, .08, .08, 0); e(.18, .2, .08, .08, 0)
    else: d.rounded_rectangle((x - .8 * r, y - .62 * r, x + .8 * r, y + .72 * r), .1 * r, fill=255); d.line((x, y - .62 * r, x, y + .72 * r), fill=0, width=int(.20 * r)); d.line((x, y - .62 * r, x, y + .72 * r), fill=255, width=int(.08 * r)); d.line((x - .8 * r, y - .2 * r, x + .8 * r, y - .2 * r), fill=0, width=int(.07 * r))
for k, ch in enumerate(GLYPH):
    n = C * K; m = Image.new('L', (n, n), 0); d = ImageDraw.Draw(m); a, w = .045 * n, .036 * n
    d.rounded_rectangle((a, a, n - a, n - a), .13 * n, outline=255, width=int(w))
    if k < 4: fit(d, (.20 * n, .11 * n, .80 * n, .71 * n), ch, 255, .70 * n); picture(d, k, .5 * n, .82 * n, .088 * n); [d.rounded_rectangle((q * n, .805 * n, (q + .16) * n, .835 * n), .015 * n, fill=255) for q in (.18, .66)]
    else: fit(d, (.15 * n, .15 * n, .85 * n, .85 * n), ch, 255, .80 * n)
    m = np.asarray(m.resize((C, C), Image.LANCZOS)).astype('f') / 255; bg = np.array(COL[k], 'f') / 255; ink = np.array(INK if k == 7 else CREAM, 'f') / 255
    q = np.empty((C, C, 4), 'f'); q[..., :3] = bg * (1 - m[..., None]) + ink * m[..., None]; q = grain(q, .05); q[..., 3] = m; r, c = k // 3, k % 3; out[r * C:(r + 1) * C, c * C:(c + 1) * C] = q
im = Image.fromarray((np.clip(out, 0, 1) * 255).astype('u1'), 'RGBA'); im.save('tex/LibWordTile.png'); im.convert('RGB').resize((768, 768), Image.LANCZOS).save('tex/LibWordChip.png')      # the chip is the same picture without the mask, for the list on the HUD

# ---------------- manuscript paper: one square, tiled by the board
n = 512; g = noise(n, n, 5, 5, 4); p = np.empty((n, n, 3), 'f'); p[...] = np.array((.98, .925, .775)); p *= (.965 + .05 * g)[..., None]
y, x = np.mgrid[0:n, 0:n] / n; e = np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y)); line = np.clip((.019 - e) / .004 + .5, 0, 1); inner = np.clip(1 - np.abs(e - .055) / .0055, 0, 1) * .34; dash = ((x * 12) % 1 < .5) & (np.abs(y - .5) < .0028) | ((y * 12) % 1 < .5) & (np.abs(x - .5) < .0028); t = np.clip(line * .92 + inner + dash * .13, 0, 1)[..., None]
save('LibWordCell', p * (1 - t) + np.array((.10, .56, .54)) * t)
g = noise(n, n, 4, 4, 4); save('LibWordSheet', np.array((.98, .925, .775)) * (.955 + .06 * g)[..., None])

# ---------------- the print atlas
K = 2; A = Image.new('RGB', (SIZE, SIZE), (235, 226, 204))
class P:
    def __init__(s, n, bg): s.x, s.y, s.w, s.h = REG[n]; s.im = Image.new('RGB', (s.w * K, s.h * K), bg); s.d = ImageDraw.Draw(s.im)
    def rect(s, x0, y0, x1, y1, c, r=0, line=None, w=0): s.d.rounded_rectangle((x0 * K, y0 * K, x1 * K, y1 * K), r * K, fill=c, outline=line, width=int(w * K))
    def oval(s, x, y, a, b, c, line=None, w=0): s.d.ellipse(((x - a) * K, (y - b) * K, (x + a) * K, (y + b) * K), fill=c, outline=line, width=int(w * K))
    def line(s, p, c, w): s.d.line([(a * K, b * K) for a, b in p], fill=c, width=int(w * K), joint='curve')
    def arc(s, x, y, a, b, t0, t1, c, w): s.d.arc(((x - a) * K, (y - b) * K, (x + a) * K, (y + b) * K), t0, t1, fill=c, width=int(w * K))
    def text(s, box, t, c, size, b=True): fit(s.d, tuple(v * K for v in box), t, c, size * K, b)
    def word(s, x, y, q, ch, c, on=True):
        s.rect(x, y, x + q, y + q, c, q * .14); s.rect(x + q * .06, y + q * .06, x + q * .94, y + q * .94, None, q * .11, CREAM if on else tuple(int(v * .75) for v in CREAM), q * .035); s.text((x + q * .18, y + q * .16, x + q * .82, y + q * .84), ch, INK if ch == '贏' else CREAM, q)
    def done(s): A.paste(Image.fromarray((np.clip(grain(np.asarray(s.im.resize((s.w, s.h), Image.LANCZOS)).astype('f') / 255, .05), 0, 1) * 255).astype('u1')), (s.x, s.y))
# the monitor: sick, asleep, awake, happy
for k, (bg, fg) in enumerate((((44, 22, 74), (196, 120, 246)), ((20, 38, 62), (104, 150, 176)), ((14, 60, 72), CYAN), ((14, 84, 88), (150, 255, 226)))):
    p = P(f'face{k}', bg); cx, cy = 320, 215
    for i in range(0, 470, 9): p.line([(0, i), (640, i)], tuple(int(v * 1.16 + 3) for v in bg), 2)
    if k == 0:
        for q in (-1, 1): p.line([(cx + q * 130 - 42, cy - 42), (cx + q * 130 + 42, cy + 42)], fg, 24); p.line([(cx + q * 130 + 42, cy - 42), (cx + q * 130 - 42, cy + 42)], fg, 24)
        p.line([(230 + i * 30, 372 + (16 if i % 2 else -16)) for i in range(7)], fg, 16)
        for i in range(16): a, b = rnd.uniform(20, 560), rnd.uniform(20, 440); p.rect(a, b, a + rnd.uniform(20, 90), b + 8, (110, 60, 170))
    elif k == 1: [p.arc(cx + q * 130, cy - 10, 52, 34, 15, 165, fg, 18) for q in (-1, 1)]; p.line([(290, 350), (350, 350)], fg, 16)
    elif k == 2: [p.rect(cx + q * 130 - 30, cy - 66, cx + q * 130 + 30, cy + 46, fg, 28) for q in (-1, 1)]; p.arc(cx, 326, 62, 42, 20, 160, fg, 17)
    else:
        for q in (-1, 1): p.arc(cx + q * 130, cy + 10, 56, 62, 200, 340, fg, 24)
        p.d.pieslice(((cx - 92) * K, 250 * K, (cx + 92) * K, 410 * K), 0, 180, fill=fg); [p.oval(cx + q * 220, 296, 34, 20, (250, 140, 150)) for q in (-1, 1)]
    p.done()
p = P('banner', NAVY); p.rect(12, 12, 1288, 188, None, 18, GOLD, 7); p.text((40, 30, 330, 170), '資訊大樓', CREAM, 72)
for k, (c, q) in enumerate(zip('語法改寫室', (TEAL, BLUE, RED, VIO, BEAR))): p.word(380 + k * 176, 22, 156, c, q)
p.done()
p = P('sheet', (250, 246, 230)); [p.line([(20, 34 + i * 30), (rnd.uniform(420, 620), 34 + i * 30)], (120, 160, 160), 5) for i in range(7)]; p.line([(300, 90), (470, 70)], RED, 8); p.line([(330, 130), (480, 160)], RED, 8); p.done()
p = P('memo', (255, 226, 120)); p.text((20, 24, 280, 110), '先讀一遍', INK, 60); p.text((20, 120, 280, 226), '再推一下', RED, 60); p.done()
p = P('poster0', (238, 230, 206)); p.rect(14, 14, 406, 546, None, 10, TEAL, 7); p.text((40, 36, 380, 110), '句子三個字', INK, 58); [p.word(60 + k * 104, 150, 92, c, q) for k, (c, q) in enumerate((('霧', VIO), ('是', INK), ('停', PLUM)))]; p.line([(206, 262), (206, 306)], INK, 9); p.line([(184, 286), (206, 310), (228, 286)], INK, 9); [p.oval(210 + q * 62, 420, 66, 60, (150, 100, 214)) for q in (-1, 1)]; p.oval(210, 382, 80, 78, (150, 100, 214)); [p.oval(210 + q * 28, 390, 9, 14, INK) for q in (-1, 1)]; p.line([(168, 366), (194, 376)], INK, 7); p.line([(252, 366), (226, 376)], INK, 7); p.text((40, 486, 380, 532), '就會成真', TEAL, 40); p.done()
p = P('poster1', (28, 104, 108)); p.rect(14, 14, 406, 546, None, 10, CREAM, 6); p.text((40, 40, 380, 130), '推一推', CREAM, 88); p.text((40, 140, 380, 200), '道理就不一樣了', CREAM, 46); p.word(120, 240, 180, '我', RED); [p.oval(210 + q * 34, 226, 26, 32, (255, 255, 255)) for q in (-1, 1)]; [p.oval(210 + q * 34, 232, 11, 16, INK) for q in (-1, 1)]; [p.oval(210 + q * 52, 440, 44, 22, GOLD) for q in (-1, 1)]; p.text((40, 480, 380, 530), '校對組徵人', GOLD, 40); p.done()
p = P('poster2', (246, 206, 90)); p.rect(14, 14, 406, 546, None, 10, INK, 6); p.text((40, 34, 380, 110), '本週錯字', INK, 60); [(p.text((50, 130 + i * 96, 200, 210 + i * 96), a, RED, 70), p.line([(56, 172 + i * 96), (196, 166 + i * 96)], INK, 7), p.text((230, 130 + i * 96, 372, 210 + i * 96), b, TEAL, 70)) for i, (a, b) in enumerate((('因該', '應該'), ('在見', '再見'), ('以經', '已經'), ('坐業', '作業')))]; p.done()
p = P('galley', (92, 66, 50)); T = '銘傳資訊大樓改寫文字推門開霧散光來春夏秋冬書筆紙墨山水風月日星雲雨花草木石人心手足口目耳大小多少上下左右中間前後快慢高低長短新舊明暗冷熱'
for r in range(8):
    for c in range(9): a, b = 14 + c * 66, 12 + r * 67; p.rect(a, b, a + 60, b + 60, rnd.choice(((206, 200, 188), (190, 186, 178), (218, 210, 194))), 6); p.text((a + 9, b + 9, a + 51, b + 51), T[(r * 9 + c) % len(T)], (60, 54, 60), 42)
p.done()
p = P('clock', (250, 244, 224)); p.oval(150, 150, 146, 146, (250, 246, 232), INK, 10); [p.line([(150 + 112 * math.sin(a), 150 - 112 * math.cos(a)), (150 + 130 * math.sin(a), 150 - 130 * math.cos(a))], INK, 10 if k % 3 == 0 else 5) for k in range(12) for a in (k * PI / 6,)]; p.done()
p = P('keys', (60, 66, 78)); [p.rect(10 + c * 61, 8 + r * 70, 64 + c * 61, 68 + r * 70, (236, 228, 208) if (r, c) not in ((0, 0), (2, 9)) else (232, 110, 70), 9) for r in range(3) for c in range(10)]; [p.text((20 + c * 61, 16 + r * 70, 54 + c * 61, 56 + r * 70), ('ㄅㄉㄓㄚㄞㄢㄆㄊㄍㄐ', 'ㄔㄗㄧㄛㄟㄣㄇㄋㄎㄑ', 'ㄕㄘㄨㄜㄠㄤㄈㄌㄏㄒ')[r][c], INK, 34) for r in range(3) for c in range(10)]; p.done()
p = P('label', (236, 226, 200)); p.rect(5, 5, 615, 85, None, 8, (150, 110, 60), 5); p.text((30, 14, 590, 76), '鉛字　部首排列', INK, 50); p.done()
p = P('printer', (222, 214, 194)); p.text((20, 20, 300, 80), '列印校稿機', INK, 46); [p.oval(350 + q * 38, 50, 12, 12, c) for q, c in enumerate(((90, 220, 130), GOLD, RED))]; [p.rect(24 + q * 38, 104, 50 + q * 38, 112, (150, 142, 126), 3) for q in range(11)]; p.done()
p = P('ruler', (246, 214, 120))
for k in range(96): x = 20 + k * 19.4; p.line([(x, 0), (x, 58 if k % 10 == 0 else 42 if k % 5 == 0 else 26)], INK, 3)
[p.text((20 + k * 194 - 24, 62, 20 + k * 194 + 30, 104), str(k), INK, 34) for k in range(1, 10)]; p.done()
p = P('mug', (250, 246, 236)); p.word(50, 50, 160, '是', INK); p.done(); p = P('book', (52, 82, 150)); p.text((16, 30, 204, 90), '字典', CREAM, 60); p.rect(20, 110, 200, 118, GOLD); p.text((20, 140, 200, 230), '第 17 版', CREAM, 32); p.done()
A.save('tex/LibWordPrint.png')

# ---------------- the proof stamp (red channel is the mask) and a soft arrow for hints
n = 512; m = Image.new('L', (n * 2, n * 2), 0); d = ImageDraw.Draw(m); d.ellipse((30, 30, 994, 994), outline=255, width=44); d.ellipse((110, 110, 914, 914), outline=255, width=14); fit(d, (190, 250, 834, 520), '校正', 255, 300); fit(d, (190, 520, 834, 780), '完成', 255, 300); m = np.asarray(m.resize((n, n), Image.LANCZOS)).astype('f') / 255; m *= np.clip(noise(n, n, 24, 24, 3) * 2.2 - .15, .25, 1); save('LibWordStamp', np.dstack([m] * 3), m)
n = 256; m = Image.new('L', (n * 4, n * 4), 0); d = ImageDraw.Draw(m); d.polygon([(512, 90), (930, 560), (660, 560), (660, 930), (364, 930), (364, 560), (94, 560)], fill=255); m = np.asarray(m.resize((n, n), Image.LANCZOS)).astype('f') / 255; save('LibWordArrow', np.dstack([m] * 3), m)
print('words textures done')
