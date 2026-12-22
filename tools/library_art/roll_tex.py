# Textures for level 02: LibRollTiles (24 tiling surfaces, imported as a texture array) and LibRollPrint (labels, books, paintings, signs, plus the prints of parts
# borrowed from other levels).   python roll_tex.py     writes into ./tex and the atlas map into roll/regs.json
import math, random, json, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from textures import noise
PI = math.pi; rnd = random.Random(2); F = lambda s, b=True: ImageFont.truetype('C:/Windows/Fonts/msjhbd.ttc' if b else 'C:/Windows/Fonts/msjh.ttc', int(s)); os.makedirs('roll', exist_ok=True)
INK = (44, 38, 66); CREAM = (255, 246, 222); WHITE = (252, 250, 244); RED = (222, 74, 62); PINK = (240, 104, 146); MAG = (206, 44, 128); TEAL = (30, 134, 134); GOLD = (248, 188, 62); BLUE = (58, 124, 208); VIO = (124, 74, 196); GREEN = (84, 166, 100); ORG = (242, 134, 52); BROWN = (150, 96, 56); SKY = (150, 212, 236); KRAFT = (206, 160, 108); GREY = (150, 150, 160); LIME = (176, 208, 80)

# ---------------- tiles
N = 512; A = Image.new('RGBA', (N * 4, N * 6))
def tile(k, im): A.paste(im.convert('RGBA').resize((N, N), Image.LANCZOS), (k % 4 * N, k // 4 * N))
def arr(rgb, a=None): return Image.fromarray((np.clip(np.dstack([rgb, np.ones(rgb.shape[:2]) if a is None else a]), 0, 1) * 255).astype('u1'), 'RGBA')
g = noise(N, N, 6, 6, 4); tile(0, arr(np.repeat((.955 + .06 * g)[..., None], 3, 2)))                           # painted plastic, never a dead flat colour
# the studio floor is calm terrazzo: the original speckle is too loud when it fills the screen
LOAD = dict(enumerate('- Wood Paper Kraft Cloth Plaster Marble Vinyl Paver Meadow0 Bark Fur Terrazzo Slab Corr Paint Floor Print Cup Sticker Desk Brick StopRoad -'.split()))
for k, n in LOAD.items():
    if n == 'Terrazzo': q = np.asarray(Image.open('tex/LibTerrazzo.png').convert('RGB')).astype('f') / 255; m = q.mean((0, 1)); tile(k, arr(m * 1.10 + (q - m) * .30))
    elif n != '-': tile(k, Image.open(f'tex/Lib{n}.png'))
y, x = np.mgrid[0:N, 0:N] / N; g = noise(N, N, 8, 8, 4); p = np.empty((N, N, 3)); p[...] = (.10, .43, .40); p *= (.93 + .12 * g)[..., None]                                  # cutting mat: 5 cm of green with its printed grid
def grid(n, w, k):
    global p
    e = np.minimum((x * n) % 1, 1 - (x * n) % 1) / n; f = np.minimum((y * n) % 1, 1 - (y * n) % 1) / n; t = np.clip((w - np.minimum(e, f)) / .0016 + .5, 0, 1)[..., None] * k; p = p * (1 - t) + np.array((.80, .95, .80)) * t
grid(5, .0022, .38); grid(1, .0048, .75); tile(23, arr(p)); A.save('tex/LibRollTiles.png')

# ---------------- the afternoon over the square: a clean gradient with a few painted clouds, tiles sideways
W_, H_ = 1024, 512; v = np.linspace(1, 0, H_)[:, None]; top, mid, low = (np.array(c) / 255 for c in ((94, 160, 222), (156, 206, 236), (246, 236, 214))); sky = np.where(v[..., None] > .34, mid + (top - mid) * np.clip((v - .34) / .66, 0, 1)[..., None] ** .8, low + (mid - low) * (v / .34)[..., None] ** .8) * np.ones((H_, W_, 1))
g = noise(H_, W_, 5, 5, 5); band = np.clip(1 - np.abs(v - .30) / .22, 0, 1); c = np.clip((g + .22 * band - .66) / .10, 0, 1); lit = np.clip((g - np.roll(g, -14, 0)) * 2.2 + .95, .84, 1.0); cloud = np.stack([lit, lit * .985 + .01, lit * .93 + .07], -1); sky = sky * (1 - .92 * c[..., None]) + cloud * .92 * c[..., None]; Image.fromarray((np.clip(sky, 0, 1) * 255).astype('u1')).save('tex/LibRollSky.png')

# ---------------- the print atlas: 4096 x 2048, the left half is new, the right half holds borrowed prints
SW, SH = 4096, 2048; T = Image.new('RGB', (SW, SH), (235, 226, 204)); K = 3; REG = {}; ALL = []
for n, x0, y0, s in (('Move', 2048, 0, 1024), ('Stop', 3072, 0, 1024)): T.paste(Image.open(f'tex/Lib{n}Print.png').convert('RGB').resize((s, s), Image.LANCZOS), (x0, y0)); REG[n] = (x0 / SW, 1 - (y0 + s) / SH, s / SW, s / SH)
def fit(d, box, t, c, size, b=True):
    x0, y0, x1, y1 = box
    while size > 8:
        l, u, r, q = d.textbbox((0, 0), t, font=F(size, b), anchor='lt')
        if r - l <= x1 - x0 and q - u <= y1 - y0: break
        size -= 2
    l, u, r, q = d.textbbox((0, 0), t, font=F(size, b), anchor='lt'); d.text(((x0 + x1 - r - l) / 2, (y0 + y1 - q - u) / 2), t, font=F(size, b), fill=c, anchor='lt')
class P:
    def __init__(s, n, w, h, bg, big=1):
        s.big = big
        s.n, s.w, s.h = n, w, h; s.im = Image.new('RGB', (w * K, h * K), bg); s.d = ImageDraw.Draw(s.im)
    def __enter__(s): return s
    def __exit__(s, *a):
        s.w, s.h = int(s.w * s.big), int(s.h * s.big); q = np.asarray(s.im.resize((s.w, s.h), Image.LANCZOS)).astype('f') / 255; m = np.asarray(Image.fromarray((noise(128, 128, 6, 6, 3) * 255).astype('u1')).resize((s.w, s.h), Image.BICUBIC)).astype('f') / 255
        ALL.append((s.n, Image.fromarray((np.clip(q * (.965 + .05 * m)[..., None], 0, 1) * 255).astype('u1'))))
    def rect(s, x0, y0, x1, y1, c, r=0, line=None, w=0): s.d.rounded_rectangle((x0 * K, y0 * K, x1 * K, y1 * K), r * K, fill=c, outline=line, width=int(w * K))
    def oval(s, x, y, a, b, c, line=None, w=0): s.d.ellipse(((x - a) * K, (y - b) * K, (x + a) * K, (y + b) * K), fill=c, outline=line, width=int(w * K))
    def line(s, p, c, w): s.d.line([(a * K, b * K) for a, b in p], fill=c, width=int(w * K), joint='curve')
    def poly(s, p, c): s.d.polygon([(a * K, b * K) for a, b in p], fill=c)
    def arc(s, x, y, a, b, t0, t1, c, w): s.d.arc(((x - a) * K, (y - b) * K, (x + a) * K, (y + b) * K), t0, t1, fill=c, width=int(w * K))
    def text(s, box, t, c, size, b=True): fit(s.d, tuple(v * K for v in box), t, c, size * K, b)
    def bear(s, x, y, r, c=BROWN, sad=False):
        [s.oval(x + q * r * .72, y - r * .72, r * .36, r * .36, c) for q in (-1, 1)]; s.oval(x, y, r, r * .92, c); s.oval(x, y + r * .30, r * .42, r * .32, CREAM); [s.oval(x + q * r * .36, y - r * .12, r * .09, r * .12, INK) for q in (-1, 1)]; s.oval(x, y + r * .18, r * .13, r * .09, INK); s.arc(x, y + r * (.60 if sad else .30), r * .16, r * .16, 200 if sad else 20, 340 if sad else 160, INK, r * .06)
    def fox(s, x, y, r):
        [s.poly([(x + q * r * .95, y - r * 1.05), (x + q * r * .98, y - r * .1), (x + q * r * .25, y - r * .7)], ORG) for q in (-1, 1)]; s.oval(x, y, r, r * .86, ORG); [s.oval(x + q * r * .46, y + r * .34, r * .46, r * .40, WHITE) for q in (-1, 1)]; [s.oval(x + q * r * .38, y - r * .04, r * .09, r * .13, INK) for q in (-1, 1)]; s.oval(x, y + r * .30, r * .12, r * .09, INK)

# ---- big sheets that lie on the desk
with P('sheet0', 420, 300, WHITE, 1.7) as p:                                                                       # thumbnails for a poster
    [p.rect(18 + i % 4 * 98, 20 + i // 4 * 92, 104 + i % 4 * 98, 98 + i // 4 * 92, (238, 236, 230), 3, GREY, 2) for i in range(12)]
    for i in range(12): cx, cy = 61 + i % 4 * 98, 59 + i // 4 * 92; (lambda: p.oval(cx, cy, 24, 24, GOLD, INK, 3), lambda: p.poly([(cx - 26, cy + 22), (cx, cy - 26), (cx + 26, cy + 22)], (PINK, TEAL, GOLD)[i // 3 % 3]), lambda: p.rect(cx - 24, cy - 20, cx + 24, cy + 20, None, 4, BLUE, 4))[i % 3]()
    p.oval(355, 152, 54, 46, None, RED, 6); p.text((300, 266, 410, 296), '就是這張', RED, 22)
with P('sheet1', 420, 300, (40, 88, 158), 1.7) as p:                                                              # blueprint of the design building
    [p.line([(i * 20, 0), (i * 20, 300)], (62, 110, 178), 1) for i in range(22)]; [p.line([(0, i * 20), (420, i * 20)], (62, 110, 178), 1) for i in range(16)]
    p.rect(60, 70, 360, 230, None, 0, WHITE, 4); [p.line([(60 + i * 75, 70), (60 + i * 75, 230)], WHITE, 2) for i in range(1, 4)]; p.line([(60, 150), (360, 150)], WHITE, 2); p.arc(210, 230, 40, 40, 180, 270, WHITE, 3); p.line([(60, 252), (360, 252)], WHITE, 2); p.text((130, 256, 290, 290), 'M 棟　平面圖', WHITE, 24); [p.oval(97 + i * 75, 110, 14, 14, None, WHITE, 2) for i in range(4)]
with P('sheet2', 420, 300, (250, 244, 226), 1.7) as p:                                                            # a drawing of the ball that grows
    [p.oval(46 + i * 62 + i * i * 9, 226 - i * 17, 13 + i * 15, 13 + i * 15, None, INK, 4) for i in range(5)]; [p.line([(66 + i * 62 + i * i * 9, 262), (92 + i * 66 + i * i * 10, 262)], RED, 5) for i in range(4)]; p.text((16, 14, 250, 64), '靈感 × 10', MAG, 44); [p.line([(300 + rnd.uniform(-40, 80), 60 + rnd.uniform(-20, 140)), (310 + rnd.uniform(-40, 90), 70 + rnd.uniform(-20, 140))], INK, 3) for _ in range(26)]
with P('sheet3', 420, 300, WHITE, 1.7) as p: p.bear(150, 160, 92); p.line([(280, 50), (400, 50)], GREY, 5); [p.line([(280, 84 + i * 26), (rnd.uniform(350, 404), 84 + i * 26)], (190, 188, 196), 4) for i in range(7)]; p.text((270, 262, 410, 292), '改到第 17 版', RED, 22)
with P('colors', 300, 200, WHITE) as p: [p.rect(12 + i % 6 * 47, 12 + i // 6 * 60, 54 + i % 6 * 47, 64 + i // 6 * 60, c, 4) for i, c in enumerate((RED, ORG, GOLD, LIME, GREEN, TEAL, SKY, BLUE, VIO, MAG, PINK, BROWN, INK, GREY, KRAFT, CREAM, (255, 210, 200), (200, 230, 210)))]
with P('stain', 128, 128, (250, 244, 226)) as p: p.oval(64, 64, 54, 54, None, (176, 128, 84), 7); p.oval(66, 63, 47, 47, None, (208, 172, 130), 3)
# ---- stationery
for i, (c, w) in enumerate(((GOLD, '截止'), (PINK, '重畫'), (LIME, '早餐'), (SKY, '睡覺'))):
    with P(f'note{i}', 96, 96, c) as p: p.rect(0, 0, 96, 16, tuple(int(v * .9) for v in c)); p.text((10, 24, 86, 84), w, INK, 36)
with P('ruler', 620, 64, (250, 214, 110)) as p: [p.line([(10 + i * 10, 0), (10 + i * 10, 34 if i % 10 == 0 else 24 if i % 5 == 0 else 14)], INK, 2) for i in range(61)]; [p.text((10 + i * 100 - 14, 36, 10 + i * 100 + 18, 60), str(i * 5), INK, 22) for i in range(1, 6)]
with P('calc', 128, 192, (70, 76, 96)) as p: p.rect(10, 10, 118, 52, (176, 200, 160), 4); p.text((40, 14, 114, 48), '1024', INK, 32); [p.rect(12 + c * 27, 62 + r * 32, 35 + c * 27, 88 + r * 32, ORG if c == 3 else WHITE if r else GREY, 5) for r in range(4) for c in range(4)]
with P('phone', 100, 200, (26, 26, 40)) as p: p.rect(6, 8, 94, 192, (120, 90, 190), 8); p.fox(50, 84, 30); p.text((12, 128, 88, 154), '08:59', WHITE, 24); p.text((12, 156, 88, 180), '快遲到', GOLD, 18)
with P('keys', 300, 110, (58, 62, 78)) as p: [p.rect(6 + c * 24.2, 5 + r * 21, 27 + c * 24.2, 23 + r * 21, WHITE if (r + c) % 9 else PINK, 4) for r in range(4) for c in range(12)]; p.rect(70, 89, 230, 106, WHITE, 4)
with P('screen', 300, 190, (36, 34, 58)) as p: p.rect(6, 6, 54, 184, (56, 54, 84), 3); [p.oval(30, 26 + i * 28, 9, 9, c) for i, c in enumerate((PINK, GOLD, TEAL, SKY, LIME, ORG))]; p.rect(62, 6, 294, 184, WHITE, 3); p.oval(178, 100, 62, 62, MAG); p.fox(178, 104, 36); p.text((66, 150, 290, 182), '未命名-最終版-真的最終版', INK, 16)
for i, (c, n) in enumerate(((RED, '朱紅'), (BLUE, '天藍'), (GOLD, '藤黃'), (GREEN, '草綠'))):
    with P(f'tube{i}', 96, 128, WHITE) as p: p.rect(0, 28, 96, 100, c); p.text((8, 40, 88, 88), n, WHITE, 34); p.line([(0, 108), (96, 108)], c, 5)
with P('ink', 128, 80, CREAM) as p: p.rect(4, 4, 124, 76, None, 5, INK, 3); p.text((12, 10, 116, 70), '墨水', INK, 44)
with P('eraser', 128, 64, BLUE) as p: p.rect(0, 0, 128, 18, WHITE); p.text((8, 20, 120, 60), '擦擦', WHITE, 32)
with P('glue', 128, 96, GOLD) as p: p.text((6, 10, 122, 60), '口紅膠', RED, 40); p.rect(0, 72, 128, 96, RED)
with P('dicey', 64, 64, WHITE) as p: [p.oval(a, b, 8, 8, RED if (a, b) == (32, 32) else INK) for a, b in ((16, 16), (48, 48), (32, 32), (48, 16), (16, 48))]
with P('washi', 256, 32, PINK) as p: [p.oval(16 + i * 32, 16, 8, 8, WHITE) for i in range(8)]
with P('cubes', 96, 96, INK) as p: [p.rect(4 + i % 3 * 30, 4 + i // 3 * 30, 31 + i % 3 * 30, 31 + i // 3 * 30, (RED, GOLD, GREEN, BLUE, WHITE, ORG, GREEN, RED, BLUE)[i], 5) for i in range(9)]
with P('mug', 160, 120, WHITE) as p: p.fox(80, 66, 38)
with P('coffee', 160, 96, KRAFT) as p: p.oval(80, 48, 38, 38, CREAM, BROWN, 4); p.text((50, 26, 110, 70), '美式', BROWN, 30)
with P('photo', 160, 120, SKY) as p: p.rect(0, 78, 160, 120, LIME); p.bear(52, 64, 26); p.fox(108, 66, 25)
BOOKS = (('色彩學', RED), ('字體的事', INK), ('構圖練習', TEAL), ('人體素描', BROWN), ('包裝結構', GOLD), ('網格系統', BLUE), ('留白', WHITE), ('攝影入門', GREEN))
for i, (n, c) in enumerate(BOOKS):
    a = INK if c in (WHITE, GOLD) else WHITE
    with P(f'cover{i}', 150, 210, c) as p: p.text((14, 20, 136, 70), n, a, 34); (lambda: p.oval(75, 138, 44, 44, a), lambda: p.poly([(30, 186), (75, 92), (120, 186)], a), lambda: p.rect(34, 96, 116, 182, None, 0, a, 8), lambda: p.arc(75, 140, 44, 48, 20, 300, a, 12))[i % 4](); p.rect(0, 0, 8, 210, tuple(int(v * .8) for v in c))
    with P(f'spine{i}', 210, 40, c) as p: p.text((24, 4, 170, 36), n, a, 26); p.rect(182, 4, 190, 36, GOLD if c != GOLD else INK)
# ---- signs
def card(n, w, h, big, small, c, a=WHITE):
    with P(n, w, h, c) as p: p.rect(6, 6, w - 6, h - 6, None, 10, a, 4); p.text((16, 12, w - 16, h * .62), big, a, h * .44); p.text((16, h * .64, w - 16, h - 12), small, a, h * .2)
card('gate1', 360, 130, '18 公分', '夠大了就撞開書牆，從斜坡下去', MAG); card('gate2', 360, 130, '1.1 公尺', '這麼大的作品，請從正門出場', MAG); card('touch', 200, 130, '請勿觸摸', '更請勿滾走', RED); card('banana', 200, 90, '香蕉與膠帶', '估價中', WHITE, INK); card('fog', 300, 130, '紫霧雕塑', '作者不詳　高 8 公尺', VIO)
card('open', 260, 130, '展覽開幕', '今天免費入場', TEAL); card('model', 240, 100, '校園模型 1:100', '施工中，小心巨人', BLUE); card('sale', 260, 160, '畢業製作展', 'M 棟前庭　一路滾到底', ORG)
with P('banner', 700, 120, MAG) as p: p.text((30, 12, 670, 108), 'M 設計大樓　畢業展', WHITE, 74)
with P('arch', 700, 100, GOLD) as p: p.text((30, 10, 670, 90), '靈感滾滾來　歡迎參觀', INK, 60)
# ---- paintings
with P('art0', 240, 300, (30, 52, 120)) as p:
    [p.arc(60 + i * 60, 74 + (i % 2) * 44, 30 - q * 7, 30 - q * 7, 0, 360, (GOLD, SKY, WHITE)[q % 3], 5) for i in range(4) for q in range(4)]; p.poly([(0, 300), (0, 214), (70, 190), (140, 222), (240, 180), (240, 300)], (40, 70, 80)); p.poly([(34, 300), (54, 96), (78, 300)], (20, 40, 46)); [p.rect(110 + i * 30, 238, 130 + i * 30, 262, GOLD) for i in range(4)]
with P('art1', 240, 300, INK) as p: p.fox(118, 140, 74); p.poly([(40, 96), (190, 80), (204, 110), (50, 128)], BLUE); p.poly([(178, 84), (230, 180), (196, 186)], GOLD); p.oval(196, 196, 12, 14, WHITE); p.poly([(40, 300), (80, 206), (160, 206), (206, 300)], BROWN)
with P('art2', 240, 300, WHITE) as p: [p.rect(*b, c) for b, c in (((0, 0, 90, 120), RED), ((160, 0, 240, 60), GOLD), ((0, 220, 60, 300), BLUE), ((160, 200, 240, 300), WHITE), ((96, 126, 156, 196), GOLD))]; [p.line(q, INK, 9) for q in ([(93, 0), (93, 300)], [(158, 0), (158, 300)], [(0, 123), (240, 123)], [(0, 199), (240, 199)], [(158, 62), (240, 62)], [(62, 199), (62, 300)])]
with P('art3', 240, 300, (240, 140, 80)) as p: [p.line([(0, 20 + i * 22 + 12 * math.sin(i)), (120, 10 + i * 24), (240, 30 + i * 20)], (RED, GOLD, (90, 60, 120))[i % 3], 9) for i in range(6)]; p.poly([(0, 300), (0, 190), (240, 250), (240, 300)], BROWN); p.bear(130, 190, 50, (230, 200, 160), True); [p.oval(130 + q * 52, 200, 14, 26, (230, 200, 160)) for q in (-1, 1)]
with P('art4', 240, 300, CREAM) as p: p.rect(50, 60, 190, 240, RED, 6); p.oval(120, 60, 70, 16, GREY); p.oval(120, 240, 70, 14, GREY); p.rect(50, 60, 190, 236, RED); p.rect(50, 130, 190, 196, WHITE); p.text((56, 136, 184, 190), '熊湯', RED, 52)
with P('art5', 240, 300, (252, 250, 244)) as p: p.oval(120, 130, 3, 3, INK); p.text((60, 262, 180, 290), '無題（很貴）', GREY, 18)
with P('art6', 300, 200, SKY) as p: p.poly([(20, 130), (150, 10), (150, 30), (280, 140), (260, 190), (150, 60), (40, 190)], (40, 90, 170)); [p.oval(40 + i * 44, 180 - (i % 2) * 14, 26, 14, WHITE) for i in range(6)]; p.poly([(190, 120), (230, 74), (262, 128)], WHITE)
with P('art7', 300, 200, LIME) as p: [p.oval(rnd.uniform(0, 300), rnd.uniform(0, 200), rnd.uniform(5, 22), rnd.uniform(5, 22), rnd.choice((PINK, GOLD, TEAL, WHITE, MAG, BLUE))) for _ in range(90)]
with P('art8', 240, 300, KRAFT) as p: [(p.oval(120, 70, 30, 34, None, INK, 4), p.line([(120, 104), (120, 200)], INK, 5), p.line([(120, 130), (60 + 0, 170)], INK, 5), p.line([(120, 130), (190, 110)], INK, 5), p.line([(120, 200), (80, 280)], INK, 5), p.line([(120, 200), (164, 276)], INK, 5))]; p.text((130, 230, 236, 292), '一分鐘速寫', RED, 20)
# ---- packaging and street things
with P('can', 128, 128, WHITE) as p: p.rect(0, 0, 128, 30, INK); p.oval(64, 78, 34, 34, MAG); p.text((36, 58, 92, 98), '噴', WHITE, 40)
with P('bucket', 200, 110, WHITE) as p: p.rect(0, 0, 200, 24, TEAL); p.text((20, 34, 180, 90), '水性漆', TEAL, 50); p.poly([(120, 0), (140, 0), (136, 46), (126, 50)], TEAL)
with P('facade', 128, 160, (240, 226, 206)) as p: [p.rect(10 + c * 29, 10 + r * 30, 31 + c * 29, 30 + r * 30, (120, 176, 206), 2, WHITE, 2) for r in range(5) for c in range(4)]
with P('gum', 128, 128, RED) as p: p.oval(64, 60, 30, 30, GREY, WHITE, 4); p.rect(58, 36, 70, 84, WHITE, 4); p.text((20, 96, 108, 124), '扭蛋', WHITE, 24)
with P('vend', 256, 384, WHITE) as p:
    p.rect(10, 10, 246, 270, (196, 226, 240), 8); [(p.rect(22 + c * 44, 24 + r * 60, 56 + c * 44, 72 + r * 60, (RED, GOLD, GREEN, BLUE, MAG, ORG, TEAL)[(r * 3 + c) % 7], 8), p.rect(26 + c * 44, 38 + r * 60, 52 + c * 44, 54 + r * 60, WHITE, 3)) for r in range(4) for c in range(5)]; p.rect(20, 290, 160, 366, (50, 54, 70), 8); p.text((26, 300, 154, 356), '沁涼一下', WHITE, 34); p.rect(180, 286, 236, 366, GREY, 6); p.rect(192, 300, 224, 306, INK)
with P('plate', 128, 48, WHITE) as p: p.rect(3, 3, 125, 45, None, 6, GREEN, 3); p.text((10, 6, 118, 42), 'MCU-02', GREEN, 30)
with P('recycle', 128, 128, GREEN) as p: [p.arc(64, 60, 36, 36, a, a + 80, WHITE, 11) for a in (0, 120, 240)]; p.text((10, 100, 118, 126), '回收', WHITE, 22)
with P('road', 256, 64, (96, 98, 110)) as p: p.rect(20, 26, 110, 38, WHITE); p.rect(148, 26, 238, 38, WHITE)
with P('bill', 480, 260, (30, 60, 130)) as p: [p.oval(rnd.uniform(0, 480), rnd.uniform(0, 260), 3, 3, WHITE) for _ in range(60)]; p.oval(130, 140, 84, 84, MAG); [p.rect(130 + 70 * math.cos(a) - 16, 140 + 70 * math.sin(a) - 16, 146 + 70 * math.cos(a), 156 + 70 * math.sin(a), c, 4) for a, c in zip(np.linspace(0, 6, 9), (GOLD, TEAL, WHITE, LIME, SKY, ORG, RED, PINK, GOLD))]; p.fox(300, 170, 50); p.text((230, 18, 466, 90), '越滾越大展', WHITE, 48)
with P('truck', 360, 160, ORG) as p: p.text((20, 16, 340, 84), '墨魚麵快餐車', WHITE, 50); p.text((20, 90, 340, 146), '顏料不加價', INK, 34)
with P('rug', 256, 256, (240, 220, 190)) as p: [p.rect(8 + i * 14, 8 + i * 14, 248 - i * 14, 248 - i * 14, (MAG, CREAM, TEAL, CREAM, GOLD, CREAM, PINK, WHITE)[i], 14) for i in range(8)]
with P('splat', 200, 200, WHITE) as p:
    p.oval(100, 100, 52, 48, MAG); [p.oval(100 + rnd.uniform(56, 88) * math.cos(a), 100 + rnd.uniform(56, 88) * math.sin(a), rnd.uniform(4, 12), rnd.uniform(4, 12), MAG) for a in np.linspace(0, 6.2, 16)]
with P('label', 200, 60, WHITE) as p: p.text((6, 6, 194, 54), '國立滾球美術館藏', INK, 24)
big = [q for q in ALL if q[0].startswith('sheet')]; ALL = [q for q in ALL if q not in big]
for i, (n, im) in enumerate(big): w, h = im.size; x0, y0 = 2048 + i % 2 * w, 1026 + i // 2 * h; T.paste(im, (x0, y0)); REG[n] = ((x0 + 2) / SW, 1 - (y0 + h - 2) / SH, (w - 4) / SW, (h - 4) / SH)      # the drawings on the desk are seen from very close
X = Y = H = 0                                                                                               # tallest first, row by row
for n, im in sorted(ALL, key=lambda q: (-q[1].size[1], -q[1].size[0])):
    w, h = im.size
    if X + w > 2048: X = 0; Y += H; H = 0
    assert Y + h <= 2048, n
    T.paste(im, (X, Y)); e = 1.5; REG[n] = ((X + e) / SW, 1 - (Y + h - e) / SH, (w - 2 * e) / SW, (h - 2 * e) / SH); X += w; H = max(H, h)
T.save('tex/LibRollPrint.png'); json.dump(REG, open('roll/regs.json', 'w')); print('roll textures', len(REG), 'prints, used height', Y + H)
