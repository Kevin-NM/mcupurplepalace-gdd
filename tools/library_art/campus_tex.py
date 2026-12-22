# Prints for the campus: one atlas with every name plate, road sign, poster and zone emblem.   python campus_tex.py   writes into ./tex
import json, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from textures import noise
import campus_map as cm
PI = math.pi; FD = 'C:/Windows/Fonts/'; F = lambda s, n='msjhbd.ttc': ImageFont.truetype(FD + n, int(s)); rnd = random.Random(3)
CREAM = (255, 246, 222); INK = (44, 38, 66); GOLD = (250, 190, 72); RED = (214, 66, 58); TEAL = (28, 122, 122); NAVY = (34, 48, 92); VIO = (118, 66, 190); PINK = (244, 138, 150); GREEN = (74, 156, 96); SKY = (110, 190, 226); ORANGE = (242, 136, 58); WHITE = (255, 253, 246); BROWN = (128, 78, 52)
# every zone has one colour and one emblem, used by its door, the road signs and the map
COL = {1: (38, 150, 158), 2: (236, 96, 120), 3: (240, 134, 54), 4: (62, 160, 84), 5: (226, 112, 46), 6: (150, 60, 58), 7: (64, 142, 210), 8: (226, 62, 62), 9: (52, 80, 176), 10: (152, 108, 66), 11: (74, 124, 110), 12: (92, 88, 178), 13: (206, 144, 84), 14: (222, 118, 158), 15: (228, 74, 60), 16: (48, 92, 168), 17: (196, 46, 52)}
S = 4096; atlas = Image.new('RGBA', (S, S), (255, 255, 255, 255)); D = ImageDraw.Draw(atlas); REG = {}
cur = [8, 8, 0]
def cell(name, w, h):
    if cur[0] + w + 8 > S: cur[0] = 8; cur[1] += cur[2] + 12; cur[2] = 0
    x, y = cur[0], cur[1]; cur[0] += w + 12; cur[2] = max(cur[2], h); assert y + h < S, name; REG[name] = (x / S, 1 - (y + h) / S, w / S, h / S); im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); return im, ImageDraw.Draw(im), (x, y)
def put(im, at, bg=None):
    if bg is not None: b = Image.new('RGBA', im.size, bg + (255,)); b.alpha_composite(im); im = b
    a = np.asarray(im).astype('f'); g = noise(256, 256, 7, 7, 3); g = np.asarray(Image.fromarray((g * 255).astype('u1')).resize(im.size, Image.BICUBIC)).astype('f') / 255; a[..., :3] *= (.95 + .07 * g)[..., None]; a[..., 3] = 255
    atlas.paste(Image.fromarray(np.clip(a, 0, 255).astype('u1'), 'RGBA'), at)
def fit(d, box, t, c, size, f='msjhbd.ttc', a='mm', sp=0):
    x0, y0, x1, y1 = box
    while size > 8:
        l, u, r, b = d.textbbox((0, 0), t, font=F(size, f), anchor='lt', spacing=sp)
        if r - l <= x1 - x0 and b - u <= y1 - y0: break
        size -= 2
    d.text(((x0 + x1) / 2, (y0 + y1) / 2) if a == 'mm' else (x0, (y0 + y1) / 2), t, font=F(size, f), fill=c, anchor=a)

def emblem(d, i, cx, cy, r, c=WHITE, k=INK):
    """a small drawing of what waits inside, inside a circle of radius r"""
    P = lambda x, y: (cx + x * r, cy + y * r); L = lambda p, w=.10, col=c: d.line([P(*q) for q in p], fill=col, width=max(1, int(w * r)), joint='curve'); E = lambda x0, y0, x1, y1, col=c, **kw: d.ellipse((*P(x0, y0), *P(x1, y1)), fill=col, **kw); R = lambda x0, y0, x1, y1, col=c, q=.08: d.rounded_rectangle((*P(x0, y0), *P(x1, y1)), q * r, fill=col); G = lambda p, col=c: d.polygon([P(*q) for q in p], fill=col)
    if i == 1: R(-.62, -.55, .62, .28); R(-.52, -.45, .52, .18, k); [E(q - .09, -.30, q + .09, -.04) for q in (-.2, .2)]; R(-.12, .28, .12, .46); R(-.36, .44, .36, .56)
    elif i == 2: E(-.55, -.5, .45, .5); [E(x - .1, y - .1, x + .1, y + .1, q) for x, y, q in ((-.28, -.22, RED), (.06, -.28, GOLD), (-.34, .12, TEAL))]; E(.02, .1, .26, .32, k); G([(.18, .28), (.6, -.6), (.74, -.52), (.34, .36)], GOLD); G([(.18, .28), (.34, .36), (.14, .5)], k)
    elif i == 3: G([(-.42, -.3), (.42, -.3), (.30, .62), (-.30, .62)]); G([(-.37, .02), (.37, .02), (.31, .56), (-.31, .56)], (200, 140, 90)); [E(x - .07, y - .07, x + .07, y + .07, k) for x, y in ((-.18, .42), (.02, .46), (.2, .40), (-.08, .28), (.14, .24))]; R(-.5, -.40, .5, -.26); L([(.08, -.38), (.26, -.78)], .13, GOLD)
    elif i == 4:
        E(-.58, -.58, .58, .58); d.regular_polygon((*P(0, 0), .24 * r), 5, fill=k)
        for q in range(5): a = -PI / 2 + q * 2 * PI / 5; L([(.22 * math.cos(a), .22 * math.sin(a)), (.56 * math.cos(a), .56 * math.sin(a))], .07, k); d.regular_polygon((*P(.52 * math.cos(a + PI / 5), .52 * math.sin(a + PI / 5)), .13 * r), 5, fill=k)
    elif i == 5: E(-.58, -.58, .58, .58, (255, 170, 84)); L([(-.58, 0), (.58, 0)], .07, k); L([(0, -.58), (0, .58)], .07, k); d.arc((*P(-1.1, -.55), *P(-.22, .55)), -62, 62, fill=k, width=int(.07 * r)); d.arc((*P(.22, -.55), *P(1.1, .55)), 118, 242, fill=k, width=int(.07 * r))
    elif i == 6: G([(0, -.2), (-.66, -.36), (-.66, .38), (0, .52)]); G([(0, -.2), (.66, -.36), (.66, .38), (0, .52)], (240, 226, 196)); L([(0, -.2), (0, .52)], .05, k); [L([(q * .14, y), (q * .52, y - .08)], .05, k) for q in (-1, 1) for y in (0, .16, .32)]; E(-.16, -.74, .16, -.42, GOLD)
    elif i == 7: E(-.54, -.54, .54, .54, SKY); G([(-.3, -.34), (.02, -.44), (.1, -.1), (-.2, .06), (-.38, -.08)], GREEN); G([(.12, .06), (.42, 0), (.3, .4), (.1, .3)], GREEN); d.arc((*P(-.78, -.34), *P(.78, .34)), 0, 360, fill=c, width=int(.07 * r)); G([(.46, -.5), (.86, -.62), (.68, -.24), (.62, -.42)])
    elif i == 8: d.arc((*P(-.5, -.62), *P(.5, .38)), 180, 360, fill=c, width=int(.30 * r)); R(-.5, -.14, -.2, .22, q=0); R(.2, -.14, .5, .22, q=0); R(-.5, .22, -.2, .46, k, 0); R(.2, .22, .5, .46, k, 0); L([(-.36, .58), (-.30, .74)], .07, GOLD); L([(.36, .58), (.30, .74)], .07, GOLD); L([(0, .5), (0, .72)], .07, GOLD)
    elif i == 9: [d.arc((*P(-q, -q + .25), *P(q, q + .25)), 222, 318, fill=c, width=int(.13 * r)) for q in (.78, .5)]; E(-.13, .02, .13, .28, GOLD); L([(-.62, .58), (-.3, .44), (.1, .60), (.62, .44)], .12, (90, 240, 250))
    elif i == 10: L([(0, -.6), (0, .5)], .09); L([(-.56, -.36), (.56, -.36)], .08); [d.pieslice((*P(q - .28, -.18), *P(q + .28, .30)), 0, 180, fill=c) for q in (-.5, .5)]; [L([(q, -.36), (q - .24, .06)], .035) or L([(q, -.36), (q + .24, .06)], .035) for q in (-.5, .5)]; R(-.34, .48, .34, .60)
    elif i == 11: E(-.6, -.6, .6, .6); L([(0, 0), (0, -.42)], .10, k); L([(0, 0), (.28, .16)], .10, k); [E(.5 * math.cos(q) - .04, .5 * math.sin(q) - .04, .5 * math.cos(q) + .04, .5 * math.sin(q) + .04, k) for q in np.arange(12) * PI / 6]
    elif i == 12: G([(-.62, -.02), (.1, -.36), (.3, .06), (-.42, .4)]); G([(.1, -.46), (.34, -.56), (.6, .02), (.34, .14)], GOLD); [L([(.56 + .02 * q, -.3 + .22 * q), (.84, -.42 + .30 * q)], .06, GOLD) for q in (0, 1, 2)]
    elif i == 13: G([(0, -.56), (.6, -.3), (0, -.04), (-.6, -.3)], (246, 206, 150)); G([(-.6, -.3), (0, -.04), (0, .62), (-.6, .36)]); G([(.6, -.3), (0, -.04), (0, .62), (.6, .36)], (214, 160, 104)); G([(-.36, -.19), (-.22, -.13), (.36, -.4), (.22, -.46)], RED)
    elif i == 14:
        for q, col in enumerate((PINK, GREEN, ORANGE, (190, 226, 250))): a = PI / 4 + q * PI / 2; x, y = .32 * math.cos(a), .32 * math.sin(a); E(x - .32, y - .32, x + .32, y + .32, col)
        E(-.16, -.16, .16, .16, GOLD)
    elif i == 15: R(-.52, -.58, .52, .44, q=.16); R(-.42, -.42, .42, -.04, k); [E(q - .1, .10, q + .1, .30, GOLD) for q in (-.32, .32)]; [R(q - .12, .42, q + .12, .62, k) for q in (-.32, .32)]; [E(q - .07, -.32, q + .07, -.14) for q in (-.2, .2)]
    elif i == 16: G([(-.1, .1), (-.76, -.5), (.02, -.16)]); G([(-.1, .1), (.02, -.16), (.62, -.62), (.2, .2)], (236, 220, 220)); G([(-.1, .1), (.2, .2), (.02, .5)], (220, 200, 204)); G([(-.1, .1), (-.46, .5), (-.3, .02)]); G([(.02, .5), (.5, .44), (.2, .2)])
    elif i == 17: G([(-.52, .40), (.30, -.62), (.54, -.44), (-.26, .58)], (226, 58, 56)); G([(-.52, .40), (-.26, .58), (-.62, .70)]); G([(.30, -.62), (.54, -.44), (.62, -.56), (.38, -.74)], GOLD)
def disc(i, r=150):
    im, d, at = cell(f'e{i}', r * 2, r * 2); d.ellipse((0, 0, 2 * r, 2 * r), fill=WHITE); d.ellipse((10, 10, 2 * r - 10, 2 * r - 10), fill=COL[i]); d.ellipse((22, 22, 2 * r - 22, 2 * r - 22), outline=tuple(min(255, int(v * 1.25 + 20)) for v in COL[i]), width=5); emblem(d, i, r, r, r * .80); put(im, at, COL[i])

def signs():
    for i in cm.Z:                                                                              # name plates: the letter of the building first, big
        q = cm.Z[i]; n = q['name']; w, h = 1000, 180; im, d, at = cell(f'n{i}', w, h); c = COL[i]; dark = tuple(int(v * .42 + 6) for v in c); d.rectangle((0, 0, w, h), fill=dark); d.rectangle((8, 8, w - 8, h - 8), outline=GOLD, width=5)
        if ' ' in n: a, b = n.split(' ', 1); d.rounded_rectangle((24, 24, 24 + 58 + 62 * len(a), h - 24), 20, fill=c); fit(d, (30, 26, 18 + 58 + 62 * len(a), h - 30), a, WHITE, 104, 'arialbd.ttf'); fit(d, (110 + 62 * len(a), 24, w - 36, h - 30), b, CREAM, 100)
        else: fit(d, (40, 22, w - 40, h - 28), '　'.join(n) if len(n) < 4 else n, CREAM, 104)
        put(im, at, dark)
    for i in cm.Z: disc(i)
    def guide(name, rows, c=TEAL):
        im, d, at = cell(name, 620, 96 * len(rows) + 28); W, H_ = im.size; d.rectangle((0, 0, W, H_), fill=c); d.rounded_rectangle((8, 8, W - 8, H_ - 8), 16, outline=CREAM, width=5)
        for k, (arrow, ids, t) in enumerate(rows):
            y = 14 + 96 * k; m = y + 48; a = {'l': PI, 'r': 0, 'u': -PI / 2, 'ul': -PI * .75, 'ur': -PI / 4}[arrow]; ox = 62 if 'l' in arrow or arrow == 'u' else W - 62; e = lambda x, z: (ox + x * math.cos(a) - z * math.sin(a), m + x * math.sin(a) + z * math.cos(a))
            d.line([e(-24, 0), e(12, 0)], fill=GOLD, width=13); d.polygon([e(30, 0), e(4, -22), e(4, 22)], fill=GOLD); x = 112 if ox < 100 else 30
            for z in ids: d.ellipse((x, m - 34, x + 68, m + 34), fill=WHITE); d.ellipse((x + 4, m - 30, x + 64, m + 30), fill=COL[z]); emblem(d, z, x + 34, m, 24); x += 76
            fit(d, (x + 6, y + 14, (W - 20 if ox < 100 else W - 112), y + 80), t, CREAM, 52, a='lm')
        put(im, at, c)
    guide('g1', [('u', (10, 8), '教學區'), ('ul', (4, 5), '運動區')]); guide('g2', [('l', (16, 15), '側門・公車'), ('u', (4,), '足球場')]); guide('g3', [('r', (8,), '科技大樓'), ('l', (5, 12), '體育館・N 宿')])
    guide('g4', [('u', (3, 7), '二餐・P 樓'), ('l', (14, 6), '明園・圖書館')]); guide('g5', [('ur', (11,), '綜合教學'), ('l', (7, 9), 'P 樓・CC 樓')]); guide('g6', [('l', (2,), '設計大樓'), ('u', (12, 13), '宿舍區')])
    guide('g7', [('u', (15, 16), '公車・側門'), ('l', (5, 4), '體育館・球場')]); guide('g8', [('r', (17,), '正門'), ('u', (13, 12), '宿舍區')])
    def poster(name, w, h, c, big, small, ic=None, tc=INK, f='msjhbd.ttc'):
        im, d, at = cell(name, w, h); d.rectangle((0, 0, w, h), fill=c); d.rectangle((10, 10, w - 10, h - 10), outline=tuple(int(v * .8) for v in c), width=6); k = .52 if ic else 0
        if ic: emblem(d, ic, w / 2, h * .32, min(w, h) * .30)
        fit(d, (24, h * (.08 + k), w - 24, h * (.36 + k * .72)), big, tc, h * .20, f)
        for q, t in enumerate(small): fit(d, (24, h * (.70 if not ic else .80) + q * h * .10, w - 24, h * (.80 if not ic else .90) + q * h * .10), t, tc, h * .075)
        put(im, at, c)
    poster('p1', 300, 420, (250, 208, 90), '攝影社', ('招新中',), 2); poster('p2', 300, 420, (120, 200, 210), '衝浪社', ('光纖也能衝',), 9, WHITE); poster('p3', 300, 420, (246, 150, 150), '尋貓', ('阿橘 看到請餵',), 12, WHITE)
    poster('p4', 300, 420, (238, 240, 226), '期末考', ('倒數 0 天',), 17); poster('p5', 300, 420, (150, 210, 140), '足球友誼賽', ('章魚守門',), 4); poster('p6', 300, 420, (180, 150, 220), '夜貓讀書會', ('請安靜',), 6, WHITE)
    im, d, at = cell('face0', 640, 480); d.rectangle((0, 0, 640, 480), fill=(18, 74, 84)); [d.line([(0, y), (640, y)], fill=(24, 92, 100), width=3) for y in range(0, 480, 12)]
    for q in (180, 400): d.rectangle((q, 150, q + 60, 260), fill=(140, 255, 214))
    for x, y in ((210, 320), (240, 344), (270, 356), (300, 356), (330, 356), (360, 344), (390, 320)): d.rectangle((x, y, x + 30, y + 22), fill=(140, 255, 214))
    put(im, at)
    im, d, at = cell('face1', 640, 480); d.rectangle((0, 0, 640, 480), fill=(42, 18, 70)); [d.line([(0, y), (640, y)], fill=(56, 26, 90), width=3) for y in range(0, 480, 12)]
    for q in (170, 400): d.line([(q, 160), (q + 70, 240)], fill=(220, 130, 255), width=20); d.line([(q + 70, 160), (q, 240)], fill=(220, 130, 255), width=20)
    d.line([(200 + 12 * k, 340 + (22 if k % 2 else -8)) for k in range(21)], fill=(220, 130, 255), width=14); put(im, at)
    for k, (t, c) in enumerate((('紫', VIO), ('霧', VIO), ('是', INK), ('路', TEAL), ('空', SKY), ('我', RED), ('贏', GOLD))): im, d, at = cell(f'w{k}', 220, 220); d.rectangle((0, 0, 220, 220), fill=c); d.rounded_rectangle((12, 12, 208, 208), 26, outline=CREAM, width=9); fit(d, (28, 20, 192, 188), t, CREAM, 150); put(im, at, c)
    for k, t in enumerate(('W', 'A', 'S', 'D', 'Enter', 'Esc', 'M')): im, d, at = cell(f'k{k}', 200 if len(t) < 2 else 320, 200); w = im.size[0]; d.rounded_rectangle((0, 0, w, 200), 26, fill=(246, 240, 226)); fit(d, (20, 14, w - 20, 180), t, INK, 120 if len(t) < 2 else 90, 'arialbd.ttf'); put(im, at, (206, 196, 180))
    im, d, at = cell('burst', 720, 460); pts = [(360 + (340 if k % 2 else 236) * math.cos(k * PI / 14), 230 + (220 if k % 2 else 150) * math.sin(k * PI / 14)) for k in range(28)]; d.polygon(pts, fill=RED); fit(d, (150, 120, 570, 330), '異議！', WHITE, 170); put(im, at, (255, 240, 200))
    for k, (t, c) in enumerate((('今日特餐　紫米飯糰', ORANGE), ('珍珠奶茶　大杯', BROWN), ('滑盤自助區', RED))): im, d, at = cell(f'm{k}', 640, 120); d.rectangle((0, 0, 640, 120), fill=c); fit(d, (24, 12, 616, 104), t, CREAM, 70); put(im, at, c)
    im, d, at = cell('exit', 420, 150); d.rectangle((0, 0, 420, 150), fill=(20, 140, 90)); fit(d, (20, 14, 400, 134), '出口 8 →', WHITE, 90); put(im, at, (20, 140, 90))
    im, d, at = cell('board', 900, 420); d.rectangle((0, 0, 900, 420), fill=(22, 30, 50))
    for k, (a, b, c) in enumerate((('07:20', '紙飛機　東京', '準時'), ('08:10', '紙飛機　台北', '準時'), ('09:00', '紙飛機　巴黎', '找行李'), ('10:30', '紙飛機　月球', '登機中'))):
        y = 28 + 94 * k; d.text((34, y), a, font=F(62), fill=GOLD); d.text((250, y), b, font=F(62), fill=CREAM); d.text((866, y), c, font=F(62), fill=(120, 230, 160) if k != 2 else (255, 130, 110), anchor='ra')
    put(im, at)
    im, d, at = cell('score', 720, 260); d.rectangle((0, 0, 720, 260), fill=(20, 44, 38)); fit(d, (20, 14, 330, 90), '銘傳', CREAM, 70); fit(d, (390, 14, 700, 90), '章魚', CREAM, 70); fit(d, (40, 90, 310, 246), '3', GOLD, 150, 'arialbd.ttf'); fit(d, (410, 90, 680, 246), '0', GOLD, 150, 'arialbd.ttf'); fit(d, (320, 110, 400, 230), ':', CREAM, 110, 'arialbd.ttf'); put(im, at)
    im, d, at = cell('mural', 900, 560); im2 = Image.new('RGB', (900, 560), (252, 226, 170)); d = ImageDraw.Draw(im2)
    for c, p in (((96, 178, 210), [(0, 0), (900, 0), (900, 250), (0, 330)]), ((250, 196, 80), [(600, 60), (770, 60), (770, 230), (600, 230)]), ((226, 92, 90), [(0, 560), (0, 300), (260, 170), (470, 560)]), ((60, 134, 128), [(260, 560), (520, 230), (900, 560)]), ((255, 250, 236), [(446, 325), (520, 230), (604, 303), (560, 330), (520, 296), (486, 342)]), ((130, 84, 170), [(640, 560), (900, 360), (900, 560)])): d.polygon(p, fill=c)
    d.ellipse((612, 72, 758, 218), fill=(255, 238, 190)); im = im2.convert('RGBA'); put(im, at)
    poster('p7', 300, 420, (244, 120, 140), '文具雪球', ('越滾越大展',), 2, WHITE)
    im, d, at = cell('mural2', 900, 560); im2 = Image.new('RGB', (900, 560), (112, 190, 204)); d = ImageDraw.Draw(im2); d.polygon([(0, 560), (0, 430), (900, 300), (900, 560)], fill=(250, 206, 104)); [d.line([(60 + 170 * k, 560), (240 + 170 * k, 400 - 26 * k)], fill=(240, 180, 74), width=10) for k in range(5)]; d.ellipse((330, 60, 710, 440), fill=(196, 150, 100)); rr = random.Random(12)
    for k in range(70):
        a, r = rr.uniform(0, 6.28), 185 * math.sqrt(rr.random()); x, y = 520 + r * math.cos(a), 250 + r * math.sin(a); c = rr.choice(((226, 78, 74), (250, 196, 70), (60, 150, 146), (90, 122, 206), (164, 96, 186), (255, 250, 236))); q = rr.uniform(0, 3.1); L = rr.uniform(24, 52); u, v = math.cos(q) * L, math.sin(q) * L
        if k % 3: d.line([(x - u, y - v), (x + u, y + v)], fill=c, width=rr.choice((12, 16, 22)))
        else: d.ellipse((x - 22, y - 22, x + 22, y + 22), fill=c); d.ellipse((x - 9, y - 9, x + 9, y + 9), fill=(196, 150, 100))
    d.ellipse((196, 330, 290, 424), fill=(236, 130, 60)); d.polygon([(200, 350), (196, 296), (232, 332)], fill=(236, 130, 60)); d.polygon([(286, 350), (290, 296), (254, 332)], fill=(236, 130, 60)); d.rounded_rectangle((206, 404, 282, 490), 26, fill=(236, 130, 60)); d.line([(270, 430), (350, 380)], fill=(236, 130, 60), width=20); im = im2.convert('RGBA'); put(im, at)
    im, d, at = cell('gateway', 900, 150); d.rectangle((0, 0, 900, 150), fill=NAVY); d.rounded_rectangle((10, 10, 890, 140), 18, outline=GOLD, width=6); fit(d, (30, 16, 870, 128), '銘傳大學　側門', CREAM, 96); put(im, at, NAVY)
    im, d, at = cell('hut', 620, 110); d.rectangle((0, 0, 620, 110), fill=RED); fit(d, (20, 8, 600, 96), '桃園校區　警衛室', CREAM, 64); put(im, at, RED)
    im, d, at = cell('stopsign', 420, 420); d.rectangle((0, 0, 420, 420), fill=COL[15]); d.ellipse((6, 6, 414, 414), fill=WHITE); d.ellipse((24, 24, 396, 396), fill=COL[15]); emblem(d, 15, 210, 168, 150); fit(d, (90, 270, 330, 350), '候車亭', WHITE, 74); put(im, at, COL[15])
    for k, (t, c) in enumerate((('歡迎回來', TEAL), ('全校淨化', RED), ('期末加油', NAVY))): im, d, at = cell(f'f{k}', 120, 384); d.rectangle((0, 0, 120, 384), fill=c); d.rectangle((8, 8, 112, 376), outline=GOLD, width=3); [fit(d, (20, 24 + 85 * q, 100, 102 + 85 * q), ch, CREAM, 67) for q, ch in enumerate(t)]; put(im, at, c)
signs(); atlas.convert('RGB').save('tex/LibCampSign.png'); json.dump(REG, open('campus/signs.json', 'w')); print('atlas used', cur)
if __name__ == '__main__': json.dump({str(k): v for k, v in COL.items()}, open('campus/colours.json', 'w'))
