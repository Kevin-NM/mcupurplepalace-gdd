# Textures for level 10: marble, carpet, damask, the window view, the evidence prints and the courtroom UI.
# python court_tex.py      writes into ./tex like the other texture scripts
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from textures import noise, save, poster, mix

rnd = random.Random(10); PI = math.pi
F = lambda size, bold=True: ImageFont.truetype('C:/Windows/Fonts/msjhbd.ttc' if bold else 'C:/Windows/Fonts/msjh.ttc', size)
K = lambda size: ImageFont.truetype('C:/Windows/Fonts/kaiu.ttf', size)


def arr(im, w=None, h=None):
    if w: im = im.resize((w, h), Image.LANCZOS)
    return np.asarray(im.convert('RGB')) / 255.


def alpha(im, w=None, h=None):
    if w: im = im.resize((w, h), Image.LANCZOS)
    return np.asarray(im.convert('L')) / 255.


def flip(a): return a[::-1]  # PIL draws top down, our UVs start at the bottom


def centred(d, xy, text, font, fill, stroke=0, sfill=None):
    d.text(xy, text, font=font, fill=fill, anchor='mm', stroke_width=stroke, stroke_fill=sfill)


# ---------- marble floor: 4 x 4 tiles, cream and sea green, soft veins ----------
N = 1024; q = N // 4; img = np.zeros((N, N, 3))
yy, xx = np.mgrid[0:N, 0:N] / N
vein = noise(N, N, 3, 3, 5); fine = noise(N, N, 12, 12, 3)
v = np.abs(np.sin((xx * 3 + yy * 2 + vein * 4) * PI)) ** 18 * .5 + np.abs(np.sin((xx * -2 + yy * 5 + vein * 6) * PI)) ** 30 * .35
for i in range(4):
    for j in range(4):
        dark = (i + j) % 2
        base = np.array((.30, .46, .40)) if dark else np.array((.95, .92, .86))
        sl = (slice(j * q, j * q + q), slice(i * q, i * q + q))
        t = (.92 + .10 * fine[sl] - (.25 if dark else .30) * v[sl])[..., None]
        img[sl] = base * t
grout = ((xx * 4) % 1 < .006) | ((xx * 4) % 1 > .994) | ((yy * 4) % 1 < .006) | ((yy * 4) % 1 > .994)
img[grout] = (.55, .52, .46)
save('LibMarble', img)

# ---------- navy carpet runner with a gold border ----------
W, H = 256, 512; im = Image.new('RGB', (W, H), (40, 52, 104)); d = ImageDraw.Draw(im)
for x0, x1, c in ((0, 22, (186, 140, 62)), (22, 30, (120, 30, 40)), (30, 36, (186, 140, 62)), (W - 22, W, (186, 140, 62)), (W - 30, W - 22, (120, 30, 40)), (W - 36, W - 30, (186, 140, 62))): d.rectangle((x0, 0, x1, H), fill=c)
for k in range(2):
    cy = H // 4 + k * H // 2
    d.polygon([(W // 2, cy - 90), (W // 2 + 70, cy), (W // 2, cy + 90), (W // 2 - 70, cy)], outline=(186, 140, 62), fill=(52, 66, 124), width=6)
    d.ellipse((W // 2 - 22, cy - 22, W // 2 + 22, cy + 22), fill=(186, 140, 62))
    for s in (-1, 1): d.ellipse((W // 2 - 8 + s * 46, cy - 8, W // 2 + 8 + s * 46, cy + 8), fill=(150, 40, 50))
c = arr(im) * (.85 + .25 * noise(H, W, 30, 15, 2))[..., None]
save('LibCarpet', c)

# ---------- damask wallpaper: an ogee lattice with small flowers, the motif stays muted gold ----------
N = 512; yy, xx = np.mgrid[0:N, 0:N] / N
L = .5; A = .11
def curve(sign):
    y = (yy - sign * A * np.sin(2 * PI * xx / L)) % (L / 1) / L
    return np.clip(1 - np.abs(y - .5) * L * N / 3.2, 0, 1)
m = np.maximum(curve(1), curve(-1))
im = Image.new('L', (N, N), 0); d = ImageDraw.Draw(im)
for cx, cy in ((0, 0), (N / 2, 0), (N, 0), (0, N), (N / 2, N), (N, N), (N / 4, N / 4), (3 * N / 4, N / 4), (N / 4, 3 * N / 4), (3 * N / 4, 3 * N / 4), (0, N / 2), (N / 2, N / 2), (N, N / 2)):
    big = (cx in (N / 4, 3 * N / 4)) and (cy in (N / 4, 3 * N / 4))
    r = 30 if big else 14
    for k in range(4): a0 = k * PI / 2; d.ellipse((cx + r * .9 * math.cos(a0) - r * .55, cy + r * .9 * math.sin(a0) - r * .55, cx + r * .9 * math.cos(a0) + r * .55, cy + r * .9 * math.sin(a0) + r * .55), fill=255)
    d.ellipse((cx - r * .35, cy - r * .35, cx + r * .35, cy + r * .35), fill=0 if big else 255)
m = np.maximum(m, alpha(im.filter(ImageFilter.GaussianBlur(1.0))))
cloth = .92 + .08 * noise(N, N, 50, 50, 2)
save('LibDamask', mix((1, 1, 1), (.60, .52, .34), m) * cloth[..., None], 1 - m * .9)

# ---------- the morning outside the tall windows ----------
W, H = 256, 512; y = np.linspace(1, 0, H)[:, None] * np.ones((1, W))
sky = mix((1.0, .93, .78), (.62, .80, .98), np.clip(y * 1.3 - .1, 0, 1))
cl = noise(H, W, 3, 2, 4); sky = sky + .25 * np.clip(cl - .55, 0, 1)[..., None]
im = Image.fromarray((np.clip(sky, 0, 1) * 255).astype('uint8')); d = ImageDraw.Draw(im)
for x, w, h in ((10, 70, 170), (90, 60, 120), (160, 90, 200)): d.rectangle((x, H - h, x + w, H), fill=(196, 198, 210))
for x, w, h in ((30, 40, 140), (120, 50, 160), (190, 40, 110)):
    for k in range(4): d.rectangle((x + 6, H - h + 14 + k * 30, x + w - 6, H - h + 26 + k * 30), fill=(226, 230, 240))
for k in range(9): r = rnd.randint(26, 46); x = rnd.randint(-10, W); d.ellipse((x - r, H - 60 - r, x + r, H - 60 + r), fill=(120, 170, 110))
d.rectangle((0, H - 62, W, H), fill=(120, 170, 110))
save('LibSky', arr(im.filter(ImageFilter.GaussianBlur(1.5))))

# ---------- banners behind the judge ----------
W, H = 256, 512; im = Image.new('RGB', (W, H), (30, 44, 92)); d = ImageDraw.Draw(im)
d.rectangle((10, 10, W - 10, H - 10), outline=(214, 164, 74), width=8); d.rectangle((24, 24, W - 24, H - 24), outline=(150, 112, 50), width=3)
cx, cy = W // 2, 190
d.rectangle((cx - 5, cy - 80, cx + 5, cy + 70), fill=(232, 182, 84)); d.rectangle((cx - 80, cy - 70, cx + 80, cy - 60), fill=(232, 182, 84)); d.rectangle((cx - 40, cy + 66, cx + 40, cy + 80), fill=(232, 182, 84))
for s in (-1, 1):
    x = cx + s * 75; d.line((x, cy - 64, x - 30, cy + 10), fill=(232, 182, 84), width=3); d.line((x, cy - 64, x + 30, cy + 10), fill=(232, 182, 84), width=3); d.chord((x - 38, cy - 10, x + 38, cy + 30), 0, 180, fill=(232, 182, 84))
d.ellipse((cx - 12, cy - 98, cx + 12, cy - 74), fill=(232, 182, 84))
centred(d, (cx, 345), '公正', F(78), (232, 182, 84))
for k in range(12): d.line((24 + k * 18, H - 24, 24 + k * 18, H - 6), fill=(214, 164, 74), width=5)
c = arr(im) * (.86 + .2 * noise(H, W, 6, 40, 3))[..., None]
save('LibBanner', c)

# ---------- printed card stock for the standees ----------
N = 512; dots = (np.sin(np.mgrid[0:N, 0:N][0] * .9) * np.sin(np.mgrid[0:N, 0:N][1] * .9) > .55) * .035
save('LibPrint', (.95 + .05 * noise(N, N, 40, 40, 2) - dots)[..., None] * np.array((1, .99, .97)))

# ---------- bubble tea cup ----------
S = 1024; im = Image.new('RGB', (S, S), (235, 238, 240)); d = ImageDraw.Draw(im)
side = int(S * .70)  # rows from the bottom: 0..side
def row(v): return S - 1 - int(v * S)  # v in uv space
d.rectangle((0, row(.70), S, row(0)), fill=(226, 230, 232))
d.rectangle((0, row(.36), S, row(0)), fill=(196, 150, 104))           # half a cup of milk tea
for k in range(60): x = rnd.randint(0, S); yv = rnd.uniform(.005, .10); r = rnd.randint(14, 22); d.ellipse((x - r, row(yv) - r, x + r, row(yv) + r), fill=(52, 30, 24))
for k in range(8): x = rnd.randint(0, S); d.line((x, row(.69), x + rnd.randint(-20, 20), row(.40)), fill=(246, 248, 250), width=rnd.randint(4, 9))
d.line((0, row(.36), S, row(.36)), fill=(220, 180, 136), width=6)
# printed logo, faces the player when the cup stands
for cxu in (.25, .75):
    cx = int(cxu * S); cy = row(.52)
    d.rounded_rectangle((cx - 150, cy - 70, cx + 150, cy + 70), 26, fill=(240, 130, 60), outline=(255, 255, 255), width=6)
    centred(d, (cx, cy - 22), 'U 二餐', F(52), (255, 255, 255)); centred(d, (cx, cy + 34), '飲料站', F(36), (255, 236, 200))
# sealing film on top
c0, c1, r = int(.16 * S), row(.86), int(.15 * S)
d.ellipse((c0 - r, c1 - r, c0 + r, c1 + r), fill=(250, 246, 236))
for k in range(10): a = k * PI / 5; d.line((c0, c1, c0 + r * math.cos(a), c1 + r * math.sin(a)), fill=(240, 200, 170), width=3)
d.ellipse((c0 - 70, c1 - 70, c0 + 70, c1 + 70), fill=(240, 130, 60)); centred(d, (c0, c1), '珍奶', F(44), (255, 255, 255))
save('LibCup', arr(im))

# ---------- receipt sticker under the cup (the clue) ----------
S = 512; im = Image.new('RGB', (S, S), (250, 248, 240)); d = ImageDraw.Draw(im)
d.ellipse((6, 6, S - 6, S - 6), outline=(240, 130, 60), width=14)
centred(d, (S // 2, 110), 'U 二餐飲料站', F(40), (60, 60, 70))
centred(d, (S // 2, 196), '10:15 取餐', F(66), (210, 40, 40))
centred(d, (S // 2, 276), '珍奶 微糖去冰', F(38), (60, 60, 70))
centred(d, (S // 2, 352), '取餐名：狐小紅', F(46), (30, 30, 40))
for k in range(26): w = rnd.choice((3, 5, 7)); x = 150 + k * 8; d.rectangle((x, 400, x + w // 2, 440), fill=(30, 30, 40))
save('LibSticker', arr(im))

# ---------- access card: front on the left half, back on the right ----------
W, H = 1024, 640; front = Image.new('RGB', (W, H), (248, 248, 246)); d = ImageDraw.Draw(front)
d.rectangle((0, 0, W, 150), fill=(28, 48, 104)); d.text((40, 44), '銘傳大學', font=F(50), fill=(255, 255, 255))
d.text((292, 60), '檢察官', font=F(44), fill=(232, 182, 84)); d.text((520, 12), '鷹', font=F(118), fill=(255, 255, 255)); d.text((742, 12), '川', font=F(118), fill=(255, 255, 255))   # the break runs between the two letters
d.text((44, 176), 'BB 社會科學大樓', font=F(50), fill=(28, 48, 104)); d.text((44, 246), '門禁卡　ACCESS', font=F(40), fill=(90, 100, 130))
d.rounded_rectangle((44, 330, 324, 590), 18, fill=(214, 220, 232)); d.text((370, 350), '本卡可開啟：', font=F(40), fill=(60, 60, 70)); d.text((370, 430), '四樓　模擬法庭', font=F(44), fill=(28, 48, 104))
d.text((370, 530), 'No. 1021-0415', font=F(32, False), fill=(110, 110, 120))
d.ellipse((130, 370, 238, 478), fill=(150, 160, 186)); d.chord((90, 480, 278, 650), 180, 360, fill=(150, 160, 186))
d.rounded_rectangle((830, 470, 970, 570), 14, fill=(214, 176, 90)); [d.line((830, 500 + k * 24, 970, 500 + k * 24), fill=(170, 130, 60), width=3) for k in range(3)]
clean = front.copy()
fog = Image.new('L', (W, H), 0); g = ImageDraw.Draw(fog)
def smoke(im, spots, r0, r1, seed, blur=12, power=.92):
    q = random.Random(seed); fog = Image.new('L', im.size, 0); g = ImageDraw.Draw(fog)
    for x0, y0, x1, y1, n in spots:
        for _ in range(n): x = q.uniform(x0, x1); y = q.uniform(y0, y1); rr = q.uniform(r0, r1); g.ellipse((x - rr, y - rr, x + rr, y + rr), fill=255)
    fm = alpha(fog.filter(ImageFilter.GaussianBlur(blur)))[..., None] * power * (.88 + .12 * noise(im.size[1], im.size[0], 8, 8, 3)[..., None])
    return arr(im) * (1 - fm) + np.array((.42, .20, .58)) * fm
veil = front.copy(); ImageDraw.Draw(veil).rectangle((285, 10, 735, 140), fill=(120, 80, 160))     # nothing of the name may show through
fa = smoke(veil, ((290, 40, 720, 110, 60), (290, 60, 720, 90, 60), (70, 360, 300, 560, 16)), 34, 62, 5)
back = Image.new('RGB', (W, H), (246, 246, 244)); d = ImageDraw.Draw(back)
d.rectangle((0, 300, W, 370), fill=(40, 40, 46)); d.text((60, 560), '拾獲請送 BB 大樓管理室', font=F(34, False), fill=(110, 110, 120))
d.text((60, 480), '本卡僅限本人使用', font=F(34, False), fill=(130, 130, 140))
paw = Image.new('L', (W, H), 0); g = ImageDraw.Draw(paw); px, py = 600, 450
g.ellipse((px - 80, py - 40, px + 80, py + 90), fill=255)
for a, r in ((-62, 120), (-22, 136), (22, 136), (62, 120)): t = math.radians(a - 90); g.ellipse((px + r * math.cos(t) - 34, py + r * math.sin(t) - 44, px + r * math.cos(t) + 34, py + r * math.sin(t) + 44), fill=255)
for k in range(14): x = rnd.randint(0, 260); y = rnd.randint(0, 220); r = rnd.randint(6, 26); g.ellipse((x - r, y - r, x + r, y + r), fill=255)  # smear by the bitten corner
pm = alpha(paw.filter(ImageFilter.GaussianBlur(2.5))) * (.82 + .18 * noise(H, W, 30, 30, 2))
ba = arr(back) * (1 - pm[..., None]) + np.array((.90, .10, .52)) * pm[..., None]
save('LibAccess', np.concatenate([fa, ba], axis=1)); save('LibAccessClean', np.concatenate([arr(clean), ba], axis=1))
# the broken corner: the same print, but the name is under violet slime and only three upright strokes show through
bit = smoke(clean, ((690, 0, 1024, 270, 60),), 30, 60, 9, 10, .80); save('LibAccessBit', np.concatenate([bit, ba], axis=1))

# ---------- torn note: study-group flyer on the front, handwriting on the back ----------
W, H = 1024, 732; front = Image.new('RGB', (W, H), (252, 248, 236)); d = ImageDraw.Draw(front)
d.rectangle((0, 0, W, 210), fill=(70, 150, 140)); d.text((50, 30), '社科系讀書會', font=F(86), fill=(255, 255, 255)); d.text((60, 150), '一起準備期中考！', font=F(40), fill=(220, 250, 240))
d.text((60, 260), '每週三　晚上 7 點', font=F(52), fill=(40, 60, 70)); d.text((60, 350), '地點：4F 模擬法庭', font=F(52), fill=(40, 60, 70))
d.text((60, 460), '報名找熱心鵝學長', font=F(44, False), fill=(90, 100, 110)); d.ellipse((760, 420, 960, 620), fill=(250, 210, 90)); centred(d, (860, 520), '免費！', F(52), (180, 60, 40))
back = Image.new('RGB', (W, H), (250, 250, 244)); d = ImageDraw.Draw(back)
for k in range(9): d.line((0, 90 + k * 76, W, 90 + k * 76), fill=(196, 214, 236), width=3)
pen = (34, 60, 160)
d.text((70, 110), '電梯維修中！', font=K(118), fill=pen)
d.text((90, 300), '今天 9:00 ～ 12:00', font=K(78), fill=(200, 40, 40))
d.text((90, 420), '請改走樓梯', font=K(84), fill=pen)
d.text((520, 580), '—— 總務處', font=K(60), fill=pen)
d.line((80, 260, 700, 262), fill=pen, width=6)
note = np.concatenate([arr(front), arr(back)], axis=1) * (.95 + .05 * noise(H, 2 * W, 20, 40, 2))[..., None]
save('LibNotice', note)

# ---------- interface pieces ----------
def bubble(name, text, fill, deep, w=1100, h=560, spikes=18, font=200, tilt=-4, edge=(150, 10, 20)):
    """spiky white burst, slanted lettering with a solid extruded side and a spray of ink flecks"""
    r = random.Random(len(name)); im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im); cx, cy = w / 2, h / 2; pts = []
    for k in range(spikes * 2):
        a = k * PI / spikes + r.uniform(-.06, .06); rr = (1 if k % 2 == 0 else r.uniform(.62, .76)) * r.uniform(.88, 1.02)
        pts.append((cx + rr * (w / 2 - 16) * math.cos(a), cy + rr * (h / 2 - 16) * math.sin(a)))
    d.polygon(pts, fill=(20, 16, 24, 255)); d.polygon([(cx + (x - cx) * .94, cy + (y - cy) * .92) for x, y in pts], fill=(255, 255, 255, 255))
    t = Image.new('RGBA', (w, h), (0, 0, 0, 0)); g = ImageDraw.Draw(t); depth = int(font * .10)
    for k in range(depth, 0, -1): g.text((cx + k * .7, cy + 6 + k), text, font=F(font), fill=deep, anchor='mm', stroke_width=7, stroke_fill=deep)
    g.text((cx, cy + 6), text, font=F(font), fill=fill, anchor='mm', stroke_width=5, stroke_fill=edge)
    t = t.transform(t.size, Image.AFFINE, (1, .24, -.24 * cy, 0, 1, 0), resample=Image.BICUBIC)
    for _ in range(70):  # ink flecks thrown off the letters
        x = r.uniform(.12, .88) * w; y = r.uniform(.15, .85) * h; q = r.uniform(2, 7); g2 = ImageDraw.Draw(t); g2.ellipse((x - q, y - q, x + q, y + q), fill=fill)
    im.alpha_composite(t.rotate(tilt, resample=Image.BICUBIC, center=(cx, cy)))
    im.save('tex/' + name + '.png')
bubble('LibObjection', '異議！', (236, 26, 34, 255), (120, 8, 16, 255), font=262)
bubble('LibHoldIt', '等一下！', (40, 110, 236, 255), (14, 40, 110, 255), 900, 440, 16, 150, 3, (10, 40, 120))
bubble('LibGotcha', '就是這個！', (250, 170, 30, 255), (140, 70, 8, 255), 1000, 480, 18, 150, -3, (150, 80, 10))
def stamp(name, text, col):
    im = Image.new('RGBA', (640, 360), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rounded_rectangle((10, 10, 630, 350), 46, outline=(255, 252, 240, 255), width=46); d.text((320, 186), text, font=K(220), fill=(255, 252, 240, 255), anchor='mm', stroke_width=16, stroke_fill=(255, 252, 240, 255))
    d.rounded_rectangle((20, 20, 620, 340), 40, outline=col, width=26)
    d.text((320, 186), text, font=K(220), fill=col, anchor='mm', stroke_width=4, stroke_fill=col)
    a = np.asarray(im).astype(float); n = noise(360, 640, 30, 50, 3); a[..., 3] *= np.clip(n * 2.4 + .1, .55, 1)
    Image.fromarray(a.astype('uint8')).rotate(-6, resample=Image.BICUBIC).save('tex/' + name + '.png')
stamp('LibGuilty', '有罪', (210, 30, 40, 255)); stamp('LibInnocent', '無罪', (30, 120, 210, 255))
# trust gavel icon
im = Image.new('RGBA', (128, 128), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.rounded_rectangle((20, 26, 92, 60), 12, fill=(255, 255, 255, 255)); d.rectangle((18, 34, 24, 52), fill=(255, 255, 255, 255)); d.rectangle((88, 34, 94, 52), fill=(255, 255, 255, 255))
d.line((56, 58, 98, 112), fill=(255, 255, 255, 255), width=14); d.rounded_rectangle((70, 104, 120, 118), 6, fill=(255, 255, 255, 255))
im.rotate(-18, resample=Image.BICUBIC).save('tex/LibGavelIcon.png')
# focus lines for the objection shot: radial streaks, clear in the middle
W, H = 1280, 720; im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
for k in range(150):
    a = rnd.uniform(0, 2 * PI); r0 = rnd.uniform(330, 460); w = rnd.uniform(.004, .014)
    p = [(W / 2 + r0 * math.cos(a) * 1.5, H / 2 + r0 * math.sin(a)), (W / 2 + 1400 * math.cos(a - w), H / 2 + 1400 * math.sin(a - w)), (W / 2 + 1400 * math.cos(a + w), H / 2 + 1400 * math.sin(a + w))]
    d.polygon(p, fill=(255, 255, 255, rnd.randint(140, 230)))
im.save('tex/LibFocus.png')
# little evidence icons for the court record
def icon(name, draw):
    im = Image.new('RGBA', (256, 256), (0, 0, 0, 0)); draw(ImageDraw.Draw(im)); im.save('tex/' + name + '.png')
def tea(d):
    d.polygon([(70, 60), (186, 60), (172, 232), (84, 232)], fill=(230, 234, 238, 255), outline=(40, 40, 50, 255)); d.polygon([(76, 136), (180, 136), (172, 232), (84, 232)], fill=(196, 150, 104, 255))
    for x, y in ((100, 210), (128, 216), (154, 208), (114, 196), (142, 196)): d.ellipse((x - 9, y - 9, x + 9, y + 9), fill=(52, 30, 24, 255))
    d.rounded_rectangle((84, 96, 172, 128), 8, fill=(240, 130, 60, 255)); d.line((128, 60, 150, 10), fill=(40, 150, 210, 255), width=12); d.rectangle((64, 52, 192, 64), fill=(250, 246, 236, 255), outline=(40, 40, 50, 255))
def acc(d):
    d.rounded_rectangle((26, 62, 230, 194), 14, fill=(248, 248, 246, 255), outline=(40, 40, 50, 255), width=4); d.rectangle((28, 64, 228, 100), fill=(28, 48, 104, 255))
    d.polygon([(186, 62), (230, 62), (230, 104), (214, 96), (206, 80)], fill=(0, 0, 0, 0)); d.rounded_rectangle((44, 116, 104, 180), 6, fill=(150, 120, 190, 255)); [d.rectangle((118, 124 + k * 20, 200, 132 + k * 20), fill=(160, 160, 170, 255)) for k in range(3)]
def note(d):
    p = [(40, 70), (80, 64), (110, 76), (150, 60), (190, 72), (220, 66), (214, 196), (36, 200)]; d.polygon(p, fill=(250, 250, 244, 255), outline=(40, 40, 50, 255))
    for k in range(4): d.line((56, 100 + k * 24, 200, 100 + k * 24), fill=(34, 60, 160, 255), width=8)
icon('LibIconTea', tea); icon('LibIconCard', acc); icon('LibIconNote', note)
# ---------- the later evidence: plaque, winch plate, photo, postcard, signed record ----------
def sheet(name, a, b): save(name, np.concatenate([arr(a), arr(b)], axis=1))
W, H = 880, 500
def brass(seed):
    g = noise(H, W, 3, 60, 3); return Image.fromarray((np.clip(mix((.86, .62, .28), (1.0, .82, .46), g), 0, 1) * 255).astype('uint8'))
a = brass(1); d = ImageDraw.Draw(a); ink = (74, 44, 14); d.rounded_rectangle((16, 16, W - 16, H - 16), 18, outline=ink, width=6); d.rounded_rectangle((30, 30, W - 30, H - 30), 12, outline=ink, width=2)
centred(d, (W // 2, 118), '公 正 天 平', F(98), ink); centred(d, (W // 2, 208), '創校時打造　請勿觸摸', F(38), ink); d.line((90, 252, W - 90, 252), fill=ink, width=4)
centred(d, (W // 2, 322), '全寬　120 公分', F(66), ink); centred(d, (W // 2, 416), '淨重　24 公斤', F(66), ink)
b = brass(2); d = ImageDraw.Draw(b); centred(d, (W // 2, 200), '社會科學院', F(64), ink); centred(d, (W // 2, 300), '法庭值日生每日擦拭', F(44), ink); d.ellipse((W // 2 - 14, 60, W // 2 + 14, 88), fill=ink); sheet('LibCourtPlaque', a, b)
W, H = 512, 224; g = noise(H, W, 4, 40, 3); im = Image.fromarray((np.clip(mix((.80, .70, .44), (.96, .88, .62), g), 0, 1) * 255).astype('uint8')); d = ImageDraw.Draw(im); d.rectangle((8, 8, W - 8, H - 8), outline=(60, 44, 20), width=5)
centred(d, (W // 2, 62), '燈具升降用', F(66), (54, 38, 16)); centred(d, (W // 2, 130), '載重 40 公斤', F(46), (54, 38, 16)); centred(d, (W // 2, 184), '使用後請上鎖', F(32), (150, 40, 30)); save('LibWinchPlate', arr(im))
import os
def raw(n, w, h):
    for p in (f'court_raw/{n}.png', f'court_raw/{n}.jpg'):
        if os.path.exists(p):
            im = Image.open(p).convert('RGB'); k = max(w / im.width, h / im.height); im = im.resize((round(im.width * k) + 1, round(im.height * k) + 1), Image.LANCZOS); x = (im.width - w) // 2; y = (im.height - h) // 2; return im.crop((x, y, x + w, y + h))
    return Image.new('RGB', (w, h), (90, 90, 120))
W, H = 1000, 724; a = Image.new('RGB', (W, H), (250, 249, 245)); a.paste(raw('photo', 936, 590), (32, 32)); d = ImageDraw.Draw(a)
d.text((44, 640), '今天 10:30　驚！天平不見了！', font=K(50), fill=(40, 50, 120)); thumb = Image.new('L', (W, H), 0); g = ImageDraw.Draw(thumb); g.ellipse((500, -190, 900, 262), fill=255)
hot = alpha(thumb.filter(ImageFilter.GaussianBlur(34)))[..., None] * .97; z = arr(a) * (1 - hot) + np.array((1.0, .86, .56)) * hot; z[626:] = arr(a)[626:]; z[:, :32] = arr(a)[:, :32]; z[:32] = arr(a)[:32]; z[:, W - 32:] = arr(a)[:, W - 32:]; a = Image.fromarray((z * 255).astype('uint8'))
b = Image.new('RGB', (W, H), (246, 244, 238)); d = ImageDraw.Draw(b); d.text((60, 90), '拍的人：熱心鵝學長', font=K(64), fill=(40, 50, 120)); d.text((60, 210), '窗戶都有鎖喔！', font=K(64), fill=(40, 50, 120)); d.text((60, 330), '上面亮亮的是我的手指', font=K(64), fill=(40, 50, 120)); sheet('LibCourtPhoto', a, b)
W, H = 1075, 725; a = Image.new('RGB', (W, H), (252, 250, 244)); a.paste(raw('postcard', W - 56, H - 56), (28, 28)); d = ImageDraw.Draw(a); d.rounded_rectangle((60, H - 150, 560, H - 62), 14, fill=(28, 44, 92)); d.text((84, H - 142), 'BB 大樓　模擬法庭', font=F(48), fill=(248, 214, 130))
b = Image.new('RGB', (W, H), (250, 246, 234)); d = ImageDraw.Draw(b); d.line((W // 2, 60, W // 2, H - 60), fill=(150, 140, 120), width=4); d.rectangle((W - 220, 60, W - 60, 250), outline=(180, 60, 60), width=6); centred(d, (W - 140, 155), '郵票', F(44), (180, 60, 60))
for k in range(4): d.line((W // 2 + 50, 360 + k * 80, W - 70, 360 + k * 80), fill=(150, 140, 120), width=3)
d.text((50, 80), '攝影：審判長', font=K(60), fill=(50, 60, 90)); d.text((50, 180), '上禮拜二　晴', font=K(60), fill=(50, 60, 90)); d.text((50, 300), '構圖完全對稱。', font=K(60), fill=(50, 60, 90)); d.text((50, 560), '一張 10 元', font=F(56), fill=(190, 60, 40)); sheet('LibCourtPostcard', a, b)
W, H = 750, 1000; a = Image.new('RGB', (W, H), (252, 250, 242)); d = ImageDraw.Draw(a); d.rectangle((0, 0, W, 104), fill=(52, 66, 112)); centred(d, (W // 2, 52), '證 詞 記 錄', F(58), (255, 244, 214))
for k in range(10): d.line((50, 200 + k * 66, W - 50, 200 + k * 66), fill=(204, 212, 226), width=3)
for k, (tx, cl) in enumerate((('10:10～10:30', (190, 40, 40)), ('坐在三樓樓梯間', (40, 44, 60)), ('上樓：只有狐小紅', (40, 44, 60)), ('下樓：沒有人', (190, 40, 40)), ('10:13　上面「喀」一聲', (40, 44, 60)), ('10:30　在四樓大叫', (40, 44, 60)), ('不到十秒，檢察官', (190, 40, 40)), ('就站在我背後', (190, 40, 40)))): d.text((60, 142 + k * 66), tx, font=K(52), fill=cl)
d.text((210, 760), '鵝學長', font=K(170), fill=(30, 60, 170)); d.line((190, 950, 720, 930), fill=(30, 60, 170), width=9)
b = Image.new('RGB', (W, H), (250, 248, 240)); d = ImageDraw.Draw(b); centred(d, (W // 2, H // 2), '（背面是空白的）', F(44, False), (170, 170, 180)); sheet('LibCourtMemo', a, b)
def plaque(d):
    d.rounded_rectangle((30, 62, 226, 180), 10, fill=(226, 172, 84, 255), outline=(60, 38, 14, 255), width=6); d.rectangle((70, 180, 186, 204), fill=(110, 66, 34, 255), outline=(60, 38, 14, 255), width=4); d.rectangle((62, 86, 194, 104), fill=(74, 44, 14, 255)); [d.rectangle((78, 124 + k * 24, 178, 134 + k * 24), fill=(74, 44, 14, 255)) for k in range(2)]
def photo(d):
    d.rectangle((34, 50, 222, 208), fill=(250, 249, 245, 255), outline=(40, 40, 50, 255), width=4); d.rectangle((48, 64, 208, 176), fill=(70, 84, 140, 255)); d.rectangle((60, 76, 92, 128), fill=(190, 226, 250, 255)); d.rectangle((108, 92, 148, 176), fill=(240, 236, 224, 255)); d.rectangle((48, 150, 208, 176), fill=(150, 100, 56, 255)); d.ellipse((160, 52, 220, 92), fill=(255, 220, 150, 255))
def post(d):
    d.rectangle((24, 58, 232, 200), fill=(252, 250, 244, 255), outline=(40, 40, 50, 255), width=4); d.rectangle((36, 70, 220, 188), fill=(60, 76, 134, 255)); d.rectangle((120, 96, 136, 160), fill=(250, 200, 90, 255)); d.rectangle((84, 100, 172, 108), fill=(250, 200, 90, 255)); d.chord((66, 116, 106, 146), 0, 180, fill=(250, 200, 90, 255)); d.chord((150, 116, 190, 146), 0, 180, fill=(250, 200, 90, 255)); d.rectangle((100, 160, 156, 172), fill=(250, 200, 90, 255))
def memo(d):
    d.rectangle((58, 24, 200, 232), fill=(252, 250, 242, 255), outline=(40, 40, 50, 255), width=4); d.rectangle((60, 26, 198, 56), fill=(52, 66, 112, 255)); [d.rectangle((74, 72 + k * 22, 184 - (k % 2) * 26, 80 + k * 22), fill=(150, 156, 176, 255)) for k in range(4)]; d.line([(80, 196), (104, 172), (116, 206), (140, 176), (150, 206), (184, 186)], fill=(30, 60, 170, 255), width=9, joint='curve')
def corner(d):
    d.polygon([(70, 66), (150, 60), (196, 84), (200, 186), (176, 178), (164, 152), (136, 150), (122, 118), (92, 110), (88, 86)], fill=(120, 70, 160, 255), outline=(40, 40, 50, 255)); [d.line((132 + k * 20, 84, 128 + k * 20, 134), fill=(236, 224, 250, 255), width=8) for k in range(3)]
for n, f in (('Plaque', plaque), ('Photo', photo), ('Postcard', post), ('Memo', memo), ('Corner', corner)): icon('LibIcon' + n, f)
N = 128; im = Image.new('L', (N * 4, N * 4), 0); d = ImageDraw.Draw(im); edge = [(256 + 86 * abs(math.sin(PI * k / 20)) ** .8 * (1 if k <= 20 else -1) * (1 - .25 * (k % 3 == 0)), 40 + 380 * (k if k <= 20 else 40 - k) / 20) for k in range(41)]; d.polygon(edge, fill=255); d.line((256, 60, 262, 490), fill=255, width=12)
for k in range(5): d.line((256 + 90 * (-1) ** k, 150 + k * 52, 256, 190 + k * 52), fill=0, width=7)
im = im.resize((N, N), Image.LANCZOS); a = np.asarray(im) / 255.; save('LibFeather', np.repeat(a[..., None], 3, 2), a)
print('COURT TEX DONE')
