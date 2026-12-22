# Textures for level 15: the print atlas of the bus stop (signs, destination displays, body stripes, the crayon disguise), asphalt, the last light of dusk,
# the dorm blocks across the road, and the HUD icons.
# python stop_tex.py      writes into ./tex like the other texture scripts
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from textures import noise, save, poster, mix
from stop_map import REG, SIZE

rnd = random.Random(15); PI = math.pi; K = 2
F = lambda size, bold=True: ImageFont.truetype('C:/Windows/Fonts/msjhbd.ttc' if bold else 'C:/Windows/Fonts/msjh.ttc', size)
def arr(im): return np.asarray(im.convert('RGB')) / 255.
INK = (48, 32, 40); CREAM = (255, 244, 218); AMBER = (255, 186, 62); CORAL = (240, 98, 70); GREEN = (24, 128, 92); DGREEN = (12, 72, 60); MINT = (150, 226, 188); TEAL = (36, 140, 140); YEL = (255, 214, 84); PURP = (112, 70, 160)
atlas = Image.new('RGB', (SIZE, SIZE), (200, 180, 150))


class P:
    """one print: a small canvas with its own coordinates, pasted into the atlas"""
    def __init__(s, name, bg): s.x, s.y, s.w, s.h = REG[name]; s.im = Image.new('RGB', (s.w * K, s.h * K), bg); s.d = ImageDraw.Draw(s.im)
    def q(s, p): return [tuple(c * K for c in a) for a in p]
    def rect(s, x0, y0, x1, y1, c, r=0, line=None, w=0): s.d.rounded_rectangle((x0 * K, y0 * K, x1 * K, y1 * K), r * K, fill=c, outline=line, width=int(w * K))
    def oval(s, x, y, rx, ry, c, line=None, w=0): s.d.ellipse(((x - rx) * K, (y - ry) * K, (x + rx) * K, (y + ry) * K), fill=c, outline=line, width=int(w * K))
    def poly(s, p, c): s.d.polygon(s.q(p), fill=c)
    def line(s, p, c, w): s.d.line(s.q(p), fill=c, width=int(w * K), joint='curve')
    def arc(s, x, y, rx, ry, a, b, c, w): s.d.arc(((x - rx) * K, (y - ry) * K, (x + rx) * K, (y + ry) * K), a, b, fill=c, width=int(w * K))
    def text(s, x, y, t, size, c, wide=None, bold=True, anchor='mm', stroke=0, sc=None):
        """shrinks until it fits inside wide"""
        f = F(int(size * K), bold); wide = (wide or s.w - 12) * K
        while s.d.textlength(t, font=f) + 2 * stroke * K > wide and f.size > 8: f = F(f.size - 1, bold)
        s.d.text((x * K, y * K), t, font=f, fill=c, anchor=anchor, stroke_width=int(stroke * K), stroke_fill=sc)
    def done(s, blur=0): im = s.im.filter(ImageFilter.GaussianBlur(blur)) if blur else s.im; atlas.paste(im.resize((s.w, s.h), Image.LANCZOS), (s.x, s.y))


def busface(p, x, y, r, c, ink=INK):
    """a friendly bus seen head on"""
    p.rect(x - r, y - r * .95, x + r, y + r * .72, c, r * .34); p.rect(x - r * .82, y - r * .74, x + r * .82, y - r * .06, ink, r * .18); p.rect(x - r * .76, y - r * .68, x + r * .76, y - r * .12, (170, 226, 226), r * .14)
    for q in (-1, 1): p.oval(x + q * r * .56, y + r * .20, r * .20, r * .20, CREAM); p.oval(x + q * r * .54, y + r * .22, r * .09, r * .10, ink); p.rect(x + q * r * .62 - r * .17, y + r * .66, x + q * r * .62 + r * .17, y + r * .98, ink, r * .08)
    p.arc(x, y + r * .22, r * .24, r * .22, 15, 165, ink, r * .08)


# round stop sign
p = P('disc', CREAM); p.oval(192, 192, 190, 190, CREAM); p.oval(192, 192, 178, 178, GREEN); p.oval(192, 192, 158, 158, CREAM); busface(p, 192, 146, 74, CORAL); p.rect(44, 240, 340, 306, GREEN, 14); p.text(192, 272, '候 車 亭', 50, CREAM, 270); p.text(192, 324, 'BUS STOP', 24, GREEN, 150); p.done()
# route map in the light box: one line that winds round the campus
p = P('route', (255, 250, 232)); p.rect(0, 0, 384, 84, GREEN); p.text(192, 34, '末班車路線圖', 40, CREAM, 350); p.text(192, 66, '宿舍　往　桃園市區', 20, MINT, 340)
pts = [(66, 130), (66, 210), (150, 210), (150, 150), (250, 150), (250, 250), (110, 250), (110, 330), (290, 330), (290, 400)]
p.line(pts, CORAL, 14); names = ['宿舍', '校門', '夜市', '電影院', '圖書館', '河堤', '甜湯店', '車站']
for (x, y), n, dx, dy in zip([pts[0], pts[1], pts[2], pts[4], pts[5], pts[6], pts[7], pts[9]], names, (44, 0, 0, 44, 44, 0, 0, 0), (0, 26, 26, 0, 6, -24, 26, 28)): p.oval(x, y, 12, 12, CREAM, INK, 5); p.text(x + dx, y + dy, n, 21, INK, 92)
p.oval(66, 130, 16, 16, YEL, INK, 5); p.rect(24, 440, 360, 494, YEL, 14); p.text(192, 467, '喇叭唱完再招手', 30, INK, 320); p.rect(4, 4, 380, 508, None, 6, GREEN, 6); p.done()
# how to ride
p = P('howto', (255, 226, 150)); p.rect(10, 10, 246, 374, None, 14, CORAL, 6); p.text(128, 48, '搭車三步驟', 34, INK, 210)
for k, (t, u) in enumerate((('聽', '喇叭唱幾聲'), ('招', '唱完就招手'), ('嗶', '照門鈴嗶卡'))): y = 112 + k * 86; p.oval(54, y, 32, 32, (CORAL, GREEN, TEAL)[k]); p.text(54, y - 1, t, 34, CREAM, 50); p.text(164, y, u, 24, INK, 138)
p.text(128, 350, '看到幽靈請裝沒事', 19, PURP, 200); p.done()
# shelter board
p = P('board', DGREEN); p.rect(8, 8, 760, 184, GREEN, 18, CREAM, 5); busface(p, 88, 96, 48, AMBER); p.text(444, 78, '學生宿舍候車亭', 76, CREAM, 590); p.text(444, 146, 'STUDENT DORMITORY', 32, MINT, 560); p.done()
# destination displays: amber dots on black
for k, (t, c) in enumerate((('桃園市區', (255, 176, 40)), ('校園小巴', (140, 255, 150)), ('雙節加班車', (110, 236, 255)), ('不要上車', (200, 120, 255)), ('普通的車', (255, 176, 40)), ('末班車', (255, 224, 90)))):
    p = P(f'led{k}', (20, 12, 16)); p.text(256, 47, t, 74, c, 470); a = np.asarray(p.im).astype(float); h, w = a.shape[:2]; yy, xx = np.mgrid[0:h, 0:w]; dot = np.clip(1.45 - np.hypot((xx % 8) - 3.5, (yy % 8) - 3.5) / 3.1, .22, 1); p.im = Image.fromarray(np.clip(a * dot[..., None] + 6, 0, 255).astype('uint8')); p.done()
# body stripes
p = P('side0', (248, 232, 196)); p.poly([(0, 60), (768, 20), (768, 100), (0, 160)], CORAL); p.poly([(0, 40), (768, 4), (768, 16), (0, 54)], AMBER); p.text(300, 92, '銘傳校園公車', 58, CREAM, 420, stroke=3, sc=(170, 50, 30)); busface(p, 668, 62, 36, CREAM); p.done()
p = P('side1', (255, 214, 70)); p.rect(0, 112, 512, 160, (42, 120, 96)); p.text(210, 60, '小巴嗶嗶', 66, INK, 330); p.oval(440, 60, 44, 44, CREAM); p.text(440, 59, '迷你', 34, CORAL, 74); p.done()
p = P('side2', (40, 150, 148)); p.poly([(0, 104), (768, 104), (768, 132), (0, 132)], CREAM); p.text(384, 54, '一次兩節　請招兩次', 58, CREAM, 660, stroke=2, sc=DGREEN); p.text(384, 146, '長 長 的 車　長 長 的 夜', 18, CREAM, 500); p.done()
p = P('side3', (92, 58, 132)); r = random.Random(4)
for k in range(26): x = r.uniform(0, 768); p.line([(x, r.uniform(-20, 60)), (x + r.uniform(-14, 14), r.uniform(80, 180))], (r.choice(((74, 44, 112), (120, 84, 160), (62, 38, 96)))), r.uniform(2, 9))
p.text(384, 84, '絕 對 不 是 幽 靈', 58, (206, 246, 176), 640, stroke=3, sc=(44, 24, 72)); p.done()
p = P('side5', (252, 190, 60)); p.poly([(0, 100), (768, 70), (768, 110), (0, 144)], CREAM)
for k in range(9): x = 44 + k * 86; p.poly([(x + (15 if i % 2 == 0 else 7) * math.sin(i * PI / 5), 22 - (15 if i % 2 == 0 else 7) * math.cos(i * PI / 5)) for i in range(10)], CREAM)
p.text(384, 76, '黃金末班車', 76, CREAM, 560, stroke=5, sc=(176, 88, 20)); p.done()
# passengers in the lit windows
p = P('crowd', (255, 214, 128)); g = np.linspace(1.04, .80, 192 * K)[:, None, None]; p.im = Image.fromarray(np.clip(np.asarray(p.im) * g, 0, 255).astype('uint8')); p.d = ImageDraw.Draw(p.im); r = random.Random(9)
p.line([(0, 22), (1024, 22)], (196, 130, 60), 6)
for k in range(13):
    x = 40 + k * 80 + r.uniform(-12, 12); s = r.uniform(.85, 1.15); c = r.choice(((150, 78, 52), (128, 66, 58), (170, 96, 54), (108, 62, 66))); y = 128 - 14 * s
    p.line([(x + 26, 22), (x + 26, 52)], (196, 130, 60), 4); p.arc(x + 26, 62, 10, 11, 0, 360, (196, 130, 60), 4); p.oval(x, 200, 46 * s, 60 * s, c); p.oval(x, y, 29 * s, 27 * s, c); kind = r.randrange(4)
    if kind == 0: [p.oval(x + q * 22 * s, y - 22 * s, 10 * s, 11 * s, c) for q in (-1, 1)]
    elif kind == 1: [p.oval(x + q * 11 * s, y - 40 * s, 7 * s, 22 * s, c) for q in (-1, 1)]
    elif kind == 2: [p.poly([(x + q * 27 * s, y - 36 * s), (x + q * 4 * s, y - 20 * s), (x + q * 27 * s, y - 4 * s)], c) for q in (-1, 1)]
    else: [p.oval(x + q * 30 * s, y + 4 * s, 10 * s, 19 * s, c) for q in (-1, 1)]
p.done(1.2)
# the disguise: an "ordinary bus" drawn with crayons on cardboard
def crayon(p, box, c, w=7, gap=8, seed=1, ang=.35):
    q = random.Random(seed); x0, y0, x1, y1 = box; x = x0 - (y1 - y0) * ang
    while x < x1:
        a = (x + q.uniform(-3, 3), y1); b = (x + (y1 - y0) * ang + q.uniform(-3, 3), y0); pts = [(a[0] + (b[0] - a[0]) * t + q.uniform(-1.6, 1.6), a[1] + (b[1] - a[1]) * t) for t in np.linspace(0, 1, 6)]; pts = [u for u in pts if x0 - 5 <= u[0] <= x1 + 5]; x += gap * q.uniform(.6, 1.2)
        if len(pts) > 1: p.line(pts, tuple(int(np.clip(v + q.randint(-14, 14), 0, 255)) for v in c), w * q.uniform(.7, 1.2))
def wobble(p, pts, c, w, seed=1): q = random.Random(seed); p.line([(x + q.uniform(-3, 3), y + q.uniform(-3, 3)) for a, b in zip(pts, pts[1:]) for x, y in [(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t) for t in np.linspace(0, 1, 7)]], c, w)
KR = (222, 176, 118); p = P('mask', KR); crayon(p, (14, 210, 1010, 330), (240, 104, 60), 9, 8, 2); crayon(p, (14, 30, 1010, 206), (252, 224, 160), 9, 9, 3)
for k in range(6): x = 40 + k * 140; crayon(p, (x, 70, x + 108, 170), (120, 200, 216), 8, 8, 10 + k); wobble(p, [(x, 70), (x + 108, 70), (x + 108, 170), (x, 170), (x, 66)], INK, 6, k)
crayon(p, (886, 66, 984, 330), (250, 206, 90), 8, 8, 30); wobble(p, [(886, 66), (984, 66), (984, 332), (886, 332), (886, 62)], INK, 6, 31); wobble(p, [(935, 66), (935, 332)], INK, 5, 32); wobble(p, [(12, 24), (1012, 24), (1012, 336), (12, 336), (12, 20)], INK, 8, 33)
for x in (200, 760): p.oval(x, 352, 54, 54, KR); crayon(p, (x - 44, 310, x + 44, 396), (70, 60, 70), 9, 7, x); p.arc(x, 352, 50, 50, 0, 360, INK, 8)
p.text(430, 270, '我 是 普 通 公 車', 62, CREAM, 620, stroke=5, sc=INK); p.done()
p = P('maskface', KR); crayon(p, (30, 210, 386, 380), (240, 104, 60), 9, 8, 41); crayon(p, (40, 40, 376, 200), (120, 200, 216), 9, 9, 42); wobble(p, [(30, 24), (386, 24), (386, 384), (30, 384), (30, 20)], INK, 9, 43); wobble(p, [(40, 40), (376, 40), (376, 200), (40, 200), (40, 36)], INK, 6, 44)
for q, r_ in ((-1, 34), (1, 27)): p.oval(208 + q * 104, 272, 44, 44, CREAM, INK, 7); p.oval(208 + q * 104 + 6, 276, r_ * .5, r_ * .5, INK)
wobble(p, [(150, 330), (180, 352), (236, 352), (268, 326)], INK, 9, 45); p.done()
# vending machine
p = P('vending', (206, 52, 48)); p.rect(12, 12, 244, 436, (232, 74, 60), 14); p.rect(24, 60, 232, 286, (255, 248, 226), 8); p.text(128, 36, '深夜飲料', 30, CREAM, 200); r = random.Random(3)
for j in range(3):
    for i in range(5):
        x, y = 46 + i * 41, 100 + j * 72; c = r.choice(((60, 150, 110), (240, 150, 50), (70, 120, 190), (200, 70, 80), (240, 210, 90))); p.rect(x - 14, y - 28, x + 14, y + 22, c, 6); p.rect(x - 14, y - 12, x + 14, y + 4, CREAM); p.rect(x - 15, y + 27, x + 15, y + 34, (255, 90, 60) if r.random() < .3 else (90, 220, 140), 3)
p.rect(40, 330, 180, 400, INK, 8); p.rect(48, 338, 172, 392, (74, 54, 62), 6); p.rect(196, 306, 226, 360, (60, 44, 52), 6); p.oval(211, 384, 11, 11, YEL); p.done()
p = P('stall', (196, 44, 40)); p.rect(6, 6, 506, 122, None, 8, YEL, 5); p.text(256, 63, '鹹酥雞　現炸', 76, YEL, 460, stroke=3, sc=(110, 16, 20)); p.done()
p = P('tea', (36, 116, 92)); p.rect(6, 6, 506, 122, None, 8, CREAM, 5); p.text(256, 63, '珍奶　豆花', 74, CREAM, 460, stroke=3, sc=DGREEN); p.done()
p = P('menu', CREAM); p.rect(5, 5, 251, 155, None, 8, CORAL, 5)
for k, t in enumerate(('鹹酥雞　60', '甜不辣　30', '四季豆　30', '百頁　　25')): p.text(128, 30 + k * 33, t, 26, INK, 220)
p.done()
# card reader screens
p = P('scr_idle', (16, 44, 52)); p.rect(8, 8, 152, 152, (24, 74, 84), 18); p.rect(38, 50, 122, 104, CREAM, 8); p.rect(38, 62, 122, 74, TEAL); p.text(80, 130, '請嗶卡', 28, MINT, 130)
for k in range(2): p.arc(80, 44, 18 + k * 13, 14 + k * 10, 200, 340, MINT, 5)
p.done()
p = P('scr_ok', (20, 150, 84)); p.oval(80, 80, 62, 62, None, CREAM, 13); p.line([(48, 82), (72, 106), (114, 54)], CREAM, 14); p.done()
p = P('scr_no', (196, 40, 44)); p.line([(42, 42), (118, 118)], CREAM, 20); p.line([(118, 42), (42, 118)], CREAM, 20); p.done()
p = P('plate', CREAM); p.rect(4, 4, 156, 76, CREAM, 10, INK, 4); p.text(80, 40, 'MCU-015', 34, INK, 138); p.done()
p = P('card', (44, 156, 150)); p.poly([(0, 160), (120, 0), (256, 0), (256, 160)], (250, 176, 60)); p.oval(196, 66, 34, 34, CREAM); p.text(196, 65, '嗶', 40, CORAL, 60); p.text(70, 128, '學生卡', 32, CREAM, 120); p.done()
p = P('flyer', (252, 246, 230)); p.rect(8, 8, 248, 376, None, 8, PURP, 5); p.text(128, 50, '尋人啟事', 44, PURP, 210); p.oval(128, 170, 74, 78, (190, 150, 230)); p.poly([(54, 180), (54, 266), (78, 244), (103, 266), (128, 244), (153, 266), (178, 244), (202, 266), (202, 180)], (190, 150, 230))
for q in (-1, 1): p.oval(128 + q * 26, 162, 10, 15, INK)
p.oval(128, 198, 12, 15, INK); p.text(128, 300, '幽靈車司機', 32, INK, 210); p.text(128, 342, '看到請不要招手', 24, CORAL, 220); p.done()
a = arr(atlas); g = noise(SIZE, SIZE, 60, 60, 3); save('LibStopPrint', a * (.95 + .07 * g)[..., None])

# ---------------------------------------------------------------- asphalt: warm dark, fine stones, a few patched seams
N = 1024; b = .30 + .10 * poster(noise(N, N, 5, 5, 4), 5) + .13 * (noise(N, N, 180, 180, 2) - .5); c = np.dstack([b * 1.02, b * .97, b * 1.03]); s = noise(N, N, 256, 256, 1); c += (s > .86)[..., None] * .10
im = Image.new('L', (N, N), 0); d = ImageDraw.Draw(im); r = random.Random(2)
for k in range(5):
    x, y = r.uniform(0, N), r.uniform(0, N); pts = [(x, y)]
    for i in range(7): x += r.uniform(20, 70); y += r.uniform(-34, 34); pts.append((x, y))
    d.line(pts, fill=255, width=5, joint='curve')
m = np.asarray(im.filter(ImageFilter.GaussianBlur(1.2))) / 255.; save('LibStopRoad', c * (1 - .45 * m)[..., None])

# ---------------------------------------------------------------- dusk: persimmon at the hills, wine in the middle, bottle green above, first stars
W, H = 2048, 1024; t = np.linspace(1, 0, H)[:, None] * np.ones((1, W)); stops = [(0, (1.0, .56, .22)), (.20, (1.0, .52, .24)), (.30, (.96, .40, .26)), (.42, (.72, .27, .32)), (.56, (.36, .19, .34)), (.72, (.13, .17, .29)), (1, (.045, .105, .17))]
sky = np.dstack([np.interp(t + .035 * (noise(H, W, 3, 4, 4) - .5), [s[0] for s in stops], [s[1][k] for s in stops]) for k in range(3)])
cl = noise(H, W, 9, 5, 5); band = np.clip((cl - .53) * 5, 0, 1) * np.clip((t - .20) * 5, 0, 1) * np.clip((.82 - t) * 3.4, 0, 1); band = poster(band, 3); lit = np.clip(np.roll(cl, 10, 0) - cl, 0, .03) * 26
sky = sky * (1 - .30 * band[..., None]) + band[..., None] * np.array([.42, .20, .20]) * .42 + (band * lit)[..., None] * np.array([1.0, .50, .26]) * .55
r = np.random.default_rng(4); star = np.zeros((H, W))
for _ in range(210): y = int(r.uniform(0, H * .36)); x = int(r.uniform(2, W - 3)); v = r.uniform(.25, 1); star[y:y + 2, x:x + 2] = v
sky += (star * np.clip((t - .62) * 6, 0, 1))[..., None] * np.array([1, .93, .78]); im = Image.fromarray((np.clip(sky, 0, 1) * 255).astype('uint8')); d = ImageDraw.Draw(im)
for k, (c, h0, amp, f) in enumerate((((150, 62, 62), 812, 40, 3), ((88, 40, 58), 852, 34, 5), ((44, 30, 46), 900, 22, 9))):
    pts = [(x, h0 - amp * (math.sin(x / W * 2 * PI * f + k * 2) + .5 * math.sin(x / W * 2 * PI * (f * 2 + 1) + k))) for x in range(0, W + 1, 8)]; d.polygon(pts + [(W, H), (0, H)], fill=c)
r = random.Random(8)
for k in range(150): x, y = r.uniform(0, W), r.uniform(880, 1000); d.ellipse((x - 2, y - 2, x + 2, y + 2), fill=r.choice(((255, 200, 110), (255, 170, 80), (255, 236, 190))))
save('LibStopSky', arr(im))

# ---------------------------------------------------------------- dorm blocks across the road: plum walls, mostly warm windows (a = 0 keeps the paint, the tint only colours the wall)
N = 1024; im = Image.new('RGB', (N, N), (120, 84, 92)); d = ImageDraw.Draw(im); al = Image.new('L', (N, N), 255); ad = ImageDraw.Draw(al); r = random.Random(12); C = 128
for j in range(8):
    d.rectangle((0, j * C + 112, N, j * C + 120), fill=(92, 62, 74))
    for i in range(8):
        x, y = i * C + 26, j * C + 18; on = r.random() < .62; c = r.choice(((255, 196, 96), (255, 220, 142), (255, 172, 84), (244, 236, 190))) if on else (50, 44, 60); d.rectangle((x - 5, y - 5, x + 81, y + 85), fill=(74, 50, 62)); d.rectangle((x, y, x + 76, y + 80), fill=c); ad.rectangle((x - 5, y - 5, x + 81, y + 85), fill=0)
        if on:
            if r.random() < .5: w = r.choice((22, 34)); d.rectangle((x, y, x + w, y + 80), fill=tuple(int(v * .82) for v in c))
            if r.random() < .3: q = x + r.uniform(20, 56); d.ellipse((q - 11, y + 30, q + 11, y + 52), fill=(120, 66, 56)); d.ellipse((q - 19, y + 48, q + 19, y + 100), fill=(120, 66, 56)); d.rectangle((x - 5, y + 81, x + 81, y + 85), fill=(74, 50, 62)); d.rectangle((0 + x - 5, y + 86, x + 81, y + 92), fill=(120, 84, 92))
        d.rectangle((x + 36, y, x + 40, y + 80), fill=(74, 50, 62))
save('LibStopDorm', arr(im.filter(ImageFilter.GaussianBlur(.7))) * (.94 + .09 * noise(N, N, 6, 6, 4))[..., None], np.asarray(al) / 255.)


# ---------------------------------------------------------------- HUD: a mouse with the left or right button lit, the raised hand, the card, five bus heads
def icon(name, draw, s=256):
    im = Image.new('RGBA', (s * 2, s * 2), (255, 255, 255, 0)); draw(ImageDraw.Draw(im), s * 2 / 256); im = im.resize((s, s), Image.LANCZOS); im.save('tex/' + name + '.png')
def mouse(side):
    def draw(d, s):
        W_ = (255, 255, 255, 255); B = (62, 40, 46, 255); H_ = (255, 122, 66, 255) if side < 0 else (30, 158, 142, 255)
        d.rounded_rectangle((52 * s, 18 * s, 204 * s, 238 * s), 76 * s, fill=B); d.rounded_rectangle((64 * s, 30 * s, 192 * s, 226 * s), 64 * s, fill=W_)
        lay = Image.new('L', (int(256 * s), int(256 * s)), 0); q = ImageDraw.Draw(lay); q.rounded_rectangle((64 * s, 30 * s, 192 * s, 226 * s), 64 * s, fill=255); x0, x1 = (64, 128) if side < 0 else (128, 192)
        cut = Image.new('L', lay.size, 0); ImageDraw.Draw(cut).rectangle((x0 * s, 30 * s, x1 * s, 116 * s), fill=255); from PIL import ImageChops; d._image.paste(H_, (0, 0), ImageChops.multiply(lay, cut))
        d.line((128 * s, 30 * s, 128 * s, 116 * s), fill=B, width=int(9 * s)); d.line((64 * s, 116 * s, 192 * s, 116 * s), fill=B, width=int(9 * s)); d.rounded_rectangle((118 * s, 54 * s, 138 * s, 94 * s), 10 * s, fill=B)
    return draw
icon('LibMouseL', mouse(-1)); icon('LibMouseR', mouse(1))
def head(kind):
    c, eye = [((240, 98, 70), 0), ((255, 200, 60), 1), ((36, 140, 140), 0), ((122, 78, 176), 2), ((222, 176, 118), 3), ((255, 190, 50), 4)][kind]
    def draw(d, s):
        B = (52, 34, 44, 255); W_ = (255, 250, 236, 255); R_ = lambda x0, y0, x1, y1, f, r=0: d.rounded_rectangle((x0 * s, y0 * s, x1 * s, y1 * s), r * s, fill=f); O = lambda x, y, rx, ry, f: d.ellipse(((x - rx) * s, (y - ry) * s, (x + rx) * s, (y + ry) * s), fill=f)
        for x in (72, 184): R_(x - 20, 196, x + 20, 240, B, 10)
        R_(22, 18, 234, 218, B, 52); R_(34, 30, 222, 206, (*c, 255), 42); R_(50, 48, 206, 116, B, 22); R_(58, 56, 198, 108, (60, 40, 86, 255) if kind == 3 else (176, 232, 232, 255), 16)
        for q in (-1, 1):
            x = 128 + q * 56; O(x, 148, 24, 24, B); O(x, 148, 17, 17, (190, 255, 150, 255) if kind == 3 else W_); O(x + (4 if kind == 4 else -q * 2), 151, 8 if kind != 4 or q < 0 else 5, 9, B)
        if kind == 3: d.pieslice((92 * s, 150 * s, 164 * s, 202 * s), 0, 180, fill=B); O(128, 192, 14, 12, (255, 120, 160, 255))
        else: d.arc((104 * s, 146 * s, 152 * s, 186 * s), 15, 165, fill=B, width=int(9 * s))
        if kind == 5: d.polygon([((128 + (34 if i % 2 == 0 else 15) * math.sin(i * PI / 5)) * s, (32 - (34 if i % 2 == 0 else 15) * math.cos(i * PI / 5)) * s) for i in range(10)], fill=(255, 246, 190, 255), outline=B, width=int(5 * s))
        if kind == 2: R_(6, 96, 24, 150, B, 8); R_(232, 96, 250, 150, B, 8)
        if kind == 4: d.line((222 * s, 70 * s, 252 * s, 52 * s), fill=B, width=int(6 * s)); d.line((34 * s, 70 * s, 4 * s, 52 * s), fill=B, width=int(6 * s))
    return draw
def bell(d, s):
    B = (62, 40, 46, 255); G = (255, 190, 60, 255); d.ellipse((106 * s, 14 * s, 150 * s, 58 * s), fill=B); d.ellipse((100 * s, 186 * s, 156 * s, 242 * s), fill=B); d.ellipse((112 * s, 198 * s, 144 * s, 230 * s), fill=(255, 122, 66, 255))
    d.pieslice((44 * s, 34 * s, 212 * s, 202 * s), 180, 360, fill=B); d.polygon([(44 * s, 116 * s), (212 * s, 116 * s), (238 * s, 204 * s), (18 * s, 204 * s)], fill=B); d.pieslice((58 * s, 48 * s, 198 * s, 188 * s), 180, 360, fill=G); d.polygon([(58 * s, 116 * s), (198 * s, 116 * s), (218 * s, 190 * s), (38 * s, 190 * s)], fill=G); d.arc((76 * s, 66 * s, 180 * s, 170 * s), 185, 235, fill=(255, 244, 200, 255), width=int(13 * s))
icon('LibStopBell', bell)
for k in range(6): icon(f'LibBusHead{k}', head(k))
print('stop textures done')
