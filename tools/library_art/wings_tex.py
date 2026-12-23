# Printed things of the library wings (signs, row numbers, bookplate, marks), painted glass, the stormy sky and the faces on the noise meter.
#   python wings_tex.py        writes tex/LibWing*.png and tex/LibWingPrint.json (cells for wings.py)
import json, math, random, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
os.makedirs('tex', exist_ok=True); R = np.random.default_rng(66); rnd = random.Random(66); PI = math.pi
F = lambda s, n='msjhbd.ttc': ImageFont.truetype('C:/Windows/Fonts/' + n, int(s)); K = 'kaiu.ttf'
INK, CREAM, GOLD, WINE, GREEN = (44, 28, 52), (246, 232, 198), (232, 176, 84), (122, 30, 48), (24, 70, 62)


def noise(h, w, fy, fx, octv=4):
    out = np.zeros((h, w)); amp = 1; tot = 0
    for o in range(octv):
        a, b = max(1, int(fy * 2 ** o)), max(1, int(fx * 2 ** o)); g = R.random((a, b)); g = np.pad(g, ((0, 1), (0, 1)), mode='wrap'); y = np.linspace(0, a, h, endpoint=False); x = np.linspace(0, b, w, endpoint=False); iy, ix = y.astype(int), x.astype(int); ty, tx = y - iy, x - ix; ty = (ty * ty * (3 - 2 * ty))[:, None]; tx = tx * tx * (3 - 2 * tx)
        out += ((g[iy][:, ix] * (1 - tx) + g[iy][:, ix + 1] * tx) * (1 - ty) + (g[iy + 1][:, ix] * (1 - tx) + g[iy + 1][:, ix + 1] * tx) * ty) * amp; tot += amp; amp *= .5
    return out / tot


W = 1024; sheet = Image.new('RGB', (W, W), INK); cells = {}


def cell(name, x, y, w, h, bg):
    s = 2; im = Image.new('RGB', (w * s, h * s), bg); cells[name] = ((x + 1) / W, 1 - (y + h - 1) / W, (x + w - 1) / W, 1 - (y + 1) / W); return im, ImageDraw.Draw(im), w * s, h * s, (x, y, w, h)


def put(im, at):
    x, y, w, h = at; im = im.resize((w, h), Image.LANCZOS); a = np.asarray(im) / 255. * (.90 + .16 * noise(h, w, max(2, h // 24), max(2, w // 24), 3))[..., None]; sheet.paste(Image.fromarray((np.clip(a, 0, 1) * 255).astype('uint8')), (x, y))


def fit(d, box, t, c, size, f='msjhbd.ttc'):
    x0, y0, x1, y1 = box
    while size > 8:
        b = d.textbbox((0, 0), t, font=F(size, f))
        if b[2] - b[0] <= x1 - x0 and b[3] - b[1] <= y1 - y0: break
        size -= 2
    b = d.textbbox((0, 0), t, font=F(size, f)); d.text(((x0 + x1 - b[0] - b[2]) / 2, (y0 + y1 - b[1] - b[3]) / 2), t, fill=c, font=F(size, f))


for i, (t, c) in enumerate((('迴轉書庫', GREEN), ('老閱覽室', (42, 38, 92)), ('彩窗室', (88, 34, 92)), ('地下書庫', (50, 36, 40)))):  # door signs 1.16 x .21
    im, d, w, h, at = cell('door%d' % i, 8, 8 + i * 104, 530, 96, c); d.rounded_rectangle((8, 8, w - 9, h - 9), 26, outline=GOLD, width=6); fit(d, (90, 26, w - 90, h - 26), '  '.join(t), CREAM, 124, K if os.path.exists('C:/Windows/Fonts/' + K) else 'msjhbd.ttc')
    for q in (48, w - 48): d.regular_polygon((q, h / 2, 20), 4, 0, fill=GOLD)
    put(im, at)
for i, t in enumerate('一二三四'):
    im, d, w, h, at = cell('row%d' % i, 548 + (i % 2) * 160, 8 + (i // 2) * 160, 152, 152, CREAM); d.ellipse((10, 10, w - 10, h - 10), fill=(252, 240, 208), outline=WINE, width=9); fit(d, (56, 50, w - 56, h - 50), t, WINE, 190); put(im, at)
im, d, w, h, at = cell('catalogue', 8, 430, 530, 132, (250, 236, 200)); d.rectangle((12, 12, w - 13, h - 13), outline=INK, width=5); fit(d, (40, 30, w - 40, 160), '目 錄 櫃', INK, 130); fit(d, (40, 170, w - 40, h - 30), '不知道書在哪一排，先抽一張卡片', (110, 60, 70), 50); put(im, at)


def star(d, x, y, r, c, n=5, k=.45): d.polygon([(x + (r if i % 2 == 0 else r * k) * math.sin(i * PI / n), y - (r if i % 2 == 0 else r * k) * math.cos(i * PI / n)) for i in range(2 * n)], fill=c)
def leaf(d, x, y, r, c, v):
    p = [(x + r * .62 * math.sin(PI * t) * (1 - .25 * t), y + r - 2 * r * t) for t in np.linspace(0, 1, 24)]; d.polygon(p + [(2 * x - a, b) for a, b in p[::-1]], fill=c); d.line((x, y + r * 1.25, x, y - r * .7), fill=v, width=int(r * .09))
    for k in range(4): t = -.35 + k * .32; [d.line((x, y + r * (.55 - k * .32), x + q * r * .36, y + r * (.28 - k * .32)), fill=v, width=int(r * .06)) for q in (-1, 1)]
def moon(d, x, y, r, c, b): d.ellipse((x - r, y - r, x + r, y + r), fill=c); d.ellipse((x - r * .45, y - r * 1.05, x + r * 1.35, y + r * .75), fill=b)


MARK = ((38, 44, 92), (26, 72, 52), (96, 34, 60))
for i in range(3):
    im, d, w, h, at = cell('mark%d' % i, 548 + i * 156, 334, 148, 148, MARK[i]); d.ellipse((12, 12, w - 12, h - 12), outline=GOLD, width=9); c = (255, 214, 120)
    (lambda: star(d, w / 2, h / 2 + 4, 98, c), lambda: leaf(d, w / 2, h / 2 - 8, 92, c, MARK[1]), lambda: moon(d, w / 2, h / 2, 88, c, MARK[2]))[i](); put(im, at)
im, d, w, h, at = cell('plate', 8, 574, 250, 330, (250, 240, 212)); d.rectangle((14, 14, w - 15, h - 15), outline=WINE, width=6); d.rectangle((26, 26, w - 27, h - 27), outline=GOLD, width=4)  # the bookplate: owl, book, moon
moon(d, 380, 120, 44, GOLD, (250, 240, 212)); cx = w / 2; d.ellipse((cx - 108, 150, cx + 108, 400), fill=(92, 58, 96)); d.ellipse((cx - 74, 236, cx + 74, 396), fill=(222, 176, 128)); d.polygon([(cx - 100, 200), (cx - 112, 116), (cx - 40, 164)], fill=(92, 58, 96)); d.polygon([(cx + 100, 200), (cx + 112, 116), (cx + 40, 164)], fill=(92, 58, 96))
for q in (-1, 1): d.ellipse((cx + q * 46 - 44, 180, cx + q * 46 + 44, 268), fill=(252, 236, 196), outline=GOLD, width=7); d.arc((cx + q * 46 - 24, 204, cx + q * 46 + 24, 246), 20, 160, fill=INK, width=8)
d.polygon([(cx - 14, 252), (cx + 14, 252), (cx, 284)], fill=(236, 140, 50)); d.polygon([(cx - 170, 392), (cx, 420), (cx + 170, 392), (cx + 170, 440), (cx, 470), (cx - 170, 440)], fill=(120, 34, 52)); fit(d, (50, 486, w - 50, 560), '藏書票', INK, 70); fit(d, (50, 566, w - 50, 626), '應兆紀念圖書館', WINE, 46); put(im, at)
sheet.save('tex/LibWingPrint.png'); json.dump(cells, open('tex/LibWingPrint.json', 'w'))

# old glass: pale, streaky, with bubbles. alpha stays 1 so the vertex colour dyes it
n = 512; a = .74 + .30 * noise(n, n, 3, 16, 4) + .10 * noise(n, n, 24, 24, 2); im = Image.new('L', (n, n)); d = ImageDraw.Draw(im)
for _ in range(120): x, y, r = rnd.randrange(n), rnd.randrange(n), rnd.uniform(1, 5); d.ellipse((x - r, y - r * 1.6, x + r, y + r * 1.6), outline=255)
a += np.asarray(im.filter(ImageFilter.GaussianBlur(.8))) / 255. * .25; a = np.clip(a, 0, 1); Image.fromarray((np.dstack([a, a, a, np.ones_like(a)]) * 255).astype('uint8'), 'RGBA').save('tex/LibWingGlass.png')

# the vault is built from the same bricks as the campus walls, washed blue by the night. alpha 1 so the vertex colour works on them
b = np.asarray(Image.open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'LibBrick.png' if os.path.exists(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'LibBrick.png')) else '../../Starter/Assets/LibraryHall/Resources/LibBrick.png')).convert('RGB')) / 255.; l = b.max(2); l = (l - l.min()) / (l.max() - l.min()); w = (b[..., 0] - b[..., 2]); w = np.clip((w - w.min()) / (w.max() - w.min()), 0, 1)
rgb = np.dstack([.24 + .62 * l + .10 * w, .25 + .62 * l + .02 * w, .34 + .62 * l]); Image.fromarray((np.clip(np.dstack([rgb, np.ones_like(l)]), 0, 1) * 255).astype('uint8'), 'RGBA').save('tex/LibWingBrick.png')

# stormy sky behind the reading room windows, with the hill and the school far below
H, Wd = 512, 1024; y = np.linspace(0, 1, H)[:, None]; c1 = noise(H, Wd, 4, 5, 5); c2 = noise(H, Wd, 9, 8, 4); v = np.clip(.18 + .55 * c1 + .35 * c2 - .25 * y, 0, 1); v = np.floor(v * 7) / 7 * .6 + v * .4
rgb = np.dstack([v * .34 + .02, v * .38 + .03, v * .66 + .08]); im = Image.fromarray((np.clip(rgb, 0, 1) * 255).astype('uint8')); d = ImageDraw.Draw(im); pts = [(0, H)] + [(x, H * .80 - 46 * math.sin(x * .006 + 1) - 14 * math.sin(x * .021)) for x in range(0, Wd + 8, 8)] + [(Wd, H)]; d.polygon(pts, fill=(9, 12, 30))
for x in range(0, Wd, 26): b = H * .80 - 46 * math.sin(x * .006 + 1) - 14 * math.sin(x * .021); h = rnd.uniform(26, 62); d.polygon([(x - 13, b + 12), (x, b - h), (x + 13, b + 12)], fill=(9, 12, 30))
for x, w, h in ((620, 90, 70), (720, 60, 100), (300, 110, 56)):
    d.rectangle((x, 400 - h, x + w, 450), fill=(13, 15, 38))
    for i in range(int(w / 16)):
        for j in range(int(h / 18)):
            if rnd.random() < .28: d.rectangle((x + 6 + i * 16, 408 - h + j * 18, x + 12 + i * 16, 416 - h + j * 18), fill=(150, 120, 60))
im.filter(ImageFilter.GaussianBlur(.9)).save('tex/LibWingStorm.png')


# round faces for the noise meter, same frame as the owl: 0 asleep, 1 listening, 2 wide awake
def hud(name, fn, n=256):
    s = 4; im = Image.new('RGBA', (n * s, n * s), (0, 0, 0, 0)); fn(ImageDraw.Draw(im), n * s); im.resize((n, n), Image.LANCZOS).save('tex/' + name + '.png')
E_ = lambda d, x, y, rx, ry, c, **k: d.ellipse((x - rx, y - ry, x + rx, y + ry), fill=c, **k)
def guard(st):
    def f(d, n):
        c = n / 2; u = n / 256
        for q in (-1, 1): E_(d, c + q * 92 * u, 132 * u, 34 * u, (30 + 8 * st) * u, (236, 176, 140), outline=INK, width=int(5 * u)); E_(d, c + q * 94 * u, 132 * u, 17 * u, 17 * u, (190, 112, 96))
        d.rounded_rectangle((c - 78 * u, 62 * u, c + 78 * u, 214 * u), 26 * u, fill=(246, 230, 198), outline=INK, width=int(6 * u)); d.polygon([(c - 88 * u, 74 * u), (c - 96 * u, 26 * u), (c + 96 * u, 26 * u), (c + 88 * u, 74 * u)], fill=(44, 56, 118), outline=INK); d.rectangle((c - 88 * u, 66 * u, c + 88 * u, 82 * u), fill=GOLD); d.rounded_rectangle((c - 70 * u, 80 * u, c + 70 * u, 94 * u), 7 * u, fill=(22, 20, 40)); star(d, c, 48 * u, 17 * u, GOLD)
        for q in (-1, 1):
            if st == 0: d.arc((c + q * 36 * u - 20 * u, 106 * u, c + q * 36 * u + 20 * u, 138 * u), 10, 170, fill=INK, width=int(7 * u))
            else: r = 16 + 6 * st; E_(d, c + q * 36 * u, 126 * u, r * u, (r if st == 2 or q > 0 else 7) * u, (255, 255, 250), outline=INK, width=int(4 * u)); E_(d, c + q * 36 * u, 126 * u, 8 * u, (9 if st == 2 or q > 0 else 5) * u, INK)
        E_(d, c, 154 * u, 14 * u, 12 * u, (236, 150, 116)); d.polygon([(c, 160 * u), (c - 56 * u, 188 * u), (c - 30 * u, 166 * u)], fill=(104, 66, 54)); d.polygon([(c, 160 * u), (c + 56 * u, 188 * u), (c + 30 * u, 166 * u)], fill=(104, 66, 54)); E_(d, c, 196 * u, (6 + 7 * st) * u, (3 + 8 * st) * u, (120, 40, 50))
    return f
def worm(st):
    def f(d, n):
        c = n / 2; u = n / 256; g = (134, 190, 92)
        for q in (-1, 1): d.line((c + q * 30 * u, 64 * u, c + q * 60 * u, 26 * u), fill=INK, width=int(9 * u)); E_(d, c + q * 64 * u, 26 * u, (15 + 4 * st) * u, (13 + 4 * st) * u, GOLD, outline=INK, width=int(4 * u))
        E_(d, c, 140 * u, 98 * u, 92 * u, g, outline=INK, width=int(6 * u)); E_(d, c, 188 * u, 62 * u, 38 * u, (220, 232, 164))
        for q in (-1, 1):
            E_(d, c + q * 42 * u, 124 * u, 42 * u, 42 * u, (250, 250, 240), outline=GOLD, width=int(8 * u))
            if st == 0: d.arc((c + q * 42 * u - 20 * u, 110 * u, c + q * 42 * u + 20 * u, 140 * u), 10, 170, fill=INK, width=int(7 * u))
            else: r = 11 + 6 * st; E_(d, c + q * 42 * u, 124 * u, r * u, r * u, INK); E_(d, c + q * 42 * u + 6 * u, 117 * u, 5 * u, 5 * u, (255, 255, 255))
        E_(d, c - 72 * u, 170 * u, 13 * u, 8 * u, (240, 150, 130)); E_(d, c + 72 * u, 170 * u, 13 * u, 8 * u, (240, 150, 130))
        if st < 2: d.arc((c - 18 * u, 170 * u, c + 18 * u, 196 * u), 10, 170, fill=INK, width=int(6 * u))
        else: E_(d, c, 190 * u, 15 * u, 17 * u, (120, 40, 60))
    return f
for i in range(3): hud('LibWingGuard%d' % i, guard(i)); hud('LibWingWorm%d' % i, worm(i))
def ear(d, n): u = n / 128; W_ = (255, 255, 255); d.arc((30 * u, 14 * u, 98 * u, 84 * u), 150, 30, fill=W_, width=int(12 * u)); d.line((92 * u, 62 * u, 66 * u, 108 * u), fill=W_, width=int(12 * u)); d.arc((36 * u, 86 * u, 70 * u, 116 * u), 20, 180, fill=W_, width=int(12 * u)); d.arc((48 * u, 32 * u, 80 * u, 66 * u), 170, 40, fill=W_, width=int(9 * u)); d.line((76 * u, 58 * u, 60 * u, 80 * u), fill=W_, width=int(9 * u))
def paper(d, n): u = n / 128; d.polygon([(x * u, y * u) for x, y in ((24, 56), (40, 26), (72, 18), (104, 38), (110, 74), (90, 106), (52, 112), (22, 90))], fill=(250, 240, 214), outline=(120, 96, 90)); [d.line([(a * u, b * u) for a, b in l], fill=(176, 154, 136), width=int(5 * u)) for l in (((40, 26), (62, 58), (24, 56)), ((62, 58), (104, 38)), ((62, 58), (74, 88), (110, 74)), ((74, 88), (52, 112)))]
def stamp(d, n):
    u = n / 128; d.rectangle((28 * u, 14 * u, 100 * u, 114 * u), fill=(250, 240, 212), outline=WINE, width=int(6 * u)); star(d, 64 * u, 54 * u, 26 * u, GOLD); d.line((44 * u, 94 * u, 84 * u, 94 * u), fill=WINE, width=int(7 * u))
hud('LibWingEar', ear, 128); hud('LibWingPaper', paper, 128); hud('LibWingPlate', stamp, 128)
def ring(d, n): d.ellipse((6, 6, n - 6, n - 6), fill=(255, 255, 255)); d.ellipse((n * .16, n * .16, n * .84, n * .84), fill=(0, 0, 0, 0))
hud('LibWingRing', ring, 128)
