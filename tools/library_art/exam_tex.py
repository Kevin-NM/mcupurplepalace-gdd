# Textures for level 11: terrazzo, plaster, ceiling tiles, the chalkboard, desks, the afternoon outside, the purple eye sky,
# the clock face, exam papers, posters, cork, the exit sign and the shadow monster mask.
# python exam_tex.py      writes into ./tex like the other texture scripts
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from textures import noise, save, poster, mix

rnd = random.Random(11); PI = math.pi
F = lambda size, bold=True: ImageFont.truetype('C:/Windows/Fonts/msjhbd.ttc' if bold else 'C:/Windows/Fonts/msjh.ttc', size)
K = lambda size: ImageFont.truetype('C:/Windows/Fonts/kaiu.ttf', size)


def arr(im): return np.asarray(im.convert('RGB')) / 255.


# ---------- terrazzo: cream cement with chips, brass strips on a half grid ----------
N = 512; base = np.ones((N, N, 3)) * np.array((.90, .88, .82)); base *= (.95 + .08 * noise(N, N, 6, 6, 3))[..., None]
im = Image.fromarray((base * 255).astype('uint8')); d = ImageDraw.Draw(im)
chips = [(70, 70, 76), (150, 146, 140), (250, 248, 242), (176, 110, 86), (120, 140, 132), (40, 40, 44)]
for k in range(5200):
    x, y = rnd.uniform(0, N), rnd.uniform(0, N); r = rnd.choice((1, 1, 1.5, 2, 2.5, 3.5)); c = rnd.choice(chips)
    pts = [(x + r * math.cos(a) * rnd.uniform(.6, 1.3), y + r * math.sin(a) * rnd.uniform(.6, 1.3)) for a in np.linspace(0, 2 * PI, 6, endpoint=False)]
    for dx in (-N, 0, N):
        for dy in (-N, 0, N): d.polygon([(p[0] + dx, p[1] + dy) for p in pts], fill=c)
for k in (0, N // 2): d.line((k, 0, k, N), fill=(170, 140, 90), width=3); d.line((0, k, N, k), fill=(170, 140, 90), width=3)
save('LibTerrazzo', arr(im.filter(ImageFilter.GaussianBlur(.6))))

# ---------- plaster paint: roller marks, almost white so vertex colour gives the wall its tone ----------
N = 512; v = .93 + .05 * noise(N, N, 4, 4, 4) + .025 * noise(N, N, 1, 40, 2)
save('LibPaint', np.dstack([v, v, v * .99]))

# ---------- acoustic ceiling: 2 x 2 tiles with pinholes ----------
N = 512; im = Image.new('RGB', (N, N), (238, 238, 232)); d = ImageDraw.Draw(im)
for k in range(2600):
    x, y = rnd.uniform(0, N), rnd.uniform(0, N); r = rnd.choice((1, 1, 1.4)); d.ellipse((x - r, y - r, x + r, y + r), fill=(190, 190, 184))
for k in (0, N // 2): d.rectangle((k - 3, 0, k + 3, N), fill=(206, 208, 206)); d.rectangle((0, k - 3, N, k + 3), fill=(206, 208, 206))
save('LibCeiling', arr(im) * (.96 + .05 * noise(N, N, 3, 3, 2))[..., None])

# ---------- chalkboard: deep green, wiped arcs, ghosts of old lessons ----------
W, H = 1536, 512; g = np.ones((H, W, 3)) * np.array((.15, .29, .24))
g *= (.88 + .16 * noise(H, W, 4, 12, 4))[..., None]
im = Image.fromarray((np.clip(g, 0, 1) * 255).astype('uint8')); ov = Image.new('L', (W, H), 0); d = ImageDraw.Draw(ov)
for k in range(26):  # eraser sweeps
    cx, cy = rnd.uniform(0, W), rnd.uniform(0, H); r = rnd.uniform(90, 260)
    d.arc((cx - r, cy - r * .7, cx + r, cy + r * .7), rnd.uniform(0, 360), rnd.uniform(0, 360) + rnd.uniform(60, 160), fill=rnd.randint(10, 22), width=rnd.randint(30, 60))
ghost = Image.new('L', (W, H), 0); dg = ImageDraw.Draw(ghost)
for k in range(14):
    x, y = rnd.uniform(0, W - 200), rnd.uniform(20, H - 60)
    dg.text((x, y), rnd.choice(('V = IR', 'P = IV', 'f(x)', 'Σ', '電路學', 'Ω', 'dV/dt', '∫ i dt', 'RC', '第三章')), font=K(rnd.randint(30, 52)), fill=rnd.randint(16, 30))
ov = Image.fromarray(np.maximum(np.asarray(ov), np.asarray(ghost.filter(ImageFilter.GaussianBlur(2)))))
g = arr(im); a = np.asarray(ov.filter(ImageFilter.GaussianBlur(8))) / 255.
g = g + a[..., None] * np.array((.55, .62, .58)); edge = np.minimum(np.linspace(0, 1, W)[None, :] * 12, 1) * np.minimum(np.linspace(1, 0, W)[None, :] * 12, 1)
g *= (.86 + .14 * edge)[..., None]
save('LibChalkboard', g)

# ---------- desk laminate ----------
N = 512; warp = noise(N, N, 2, 3, 3) * .2; x = np.linspace(0, 1, N, endpoint=False)[None, :]
ring = .5 + .5 * np.sin(2 * PI * (x * 7 + warp * 8)); fib = noise(N, N, 3, 60, 2)
save('LibDesk', mix((.86, .80, .74), (1, .97, .92), poster(np.clip(ring * .4 + fib * .6, 0, 1), 6)))

# ---------- the afternoon outside: blue sky, cumulus, the campus and hills ----------
W, H = 1536, 864; yy = np.linspace(1, 0, H)[:, None] * np.ones((1, W))
sky = mix((.92, .95, .96), (.36, .62, .93), np.clip((yy - .34) * 1.6, 0, 1))
cl = noise(H, W, 2, 4, 5); band = np.exp(-((yy - .66) / .16) ** 2)
puff = np.clip((cl - .50) * 3.0, 0, 1) * band; sky = mix(sky, (1, .99, .97), puff * .95)
sky = sky - (np.clip((cl - .62) * 3, 0, 1) * band * .08)[..., None]
im = Image.fromarray((np.clip(sky, 0, 1) * 255).astype('uint8')); d = ImageDraw.Draw(im)
hz = int(H * (1 - .40))
for k in range(5):  # far hills
    x0 = k * W / 4 - 200; d.ellipse((x0, hz - 90 - 30 * (k % 2), x0 + 620, hz + 220), fill=(142, 170, 168))
for x, w, h, c in ((80, 260, 210, (236, 232, 222)), (420, 180, 150, (226, 214, 200)), (700, 320, 250, (240, 238, 232)), (1120, 240, 180, (230, 224, 214))):
    d.rectangle((x, hz - h, x + w, hz + 40), fill=c)
    for r in range(int(h / 34)):
        for q in range(int(w / 38)): d.rectangle((x + 12 + q * 38, hz - h + 16 + r * 34, x + 34 + q * 38, hz - h + 34 + r * 34), fill=(150, 176, 196))
    d.rectangle((x - 6, hz - h - 10, x + w + 6, hz - h), fill=tuple(int(v * .9) for v in c))
d.rectangle((0, hz + 30, W, H), fill=(112, 160, 92))
for k in range(26):  # tree canopy along the campus road
    x = rnd.uniform(-40, W + 40); r = rnd.uniform(70, 130); y = hz + rnd.uniform(-10, 50)
    for j in range(6):
        dx, dy, rr = rnd.uniform(-.7, .7) * r, rnd.uniform(-.6, .2) * r, r * rnd.uniform(.5, .8)
        d.ellipse((x + dx - rr, y + dy - rr, x + dx + rr, y + dy + rr), fill=rnd.choice(((86, 140, 70), (104, 156, 80), (74, 124, 64), (120, 170, 88))))
d.rectangle((0, H - 120, W, H), fill=(96, 140, 80))
im = im.filter(ImageFilter.GaussianBlur(1.4)); s = arr(im)
save('LibDaySky', s * (.96 + .06 * noise(H, W, 8, 14, 2))[..., None])

# ---------- the same window full of purple fog ----------
fog = noise(H, W, 2, 3, 5); sw = noise(H, W, 5, 8, 3)
c = mix((.20, .06, .30), (.62, .26, .78), np.clip(fog * 1.3 - .2 + .25 * np.sin(sw * 9), 0, 1))
c = mix(c, (.96, .62, 1.0), np.clip((fog - .62) * 3, 0, 1) * .5)
save('LibEyeSky', c)

# ---------- clock face ----------
N = 512; im = Image.new('RGB', (N, N), (250, 249, 244)); d = ImageDraw.Draw(im); C = N / 2
for k in range(60):
    a = PI / 2 - 2 * PI * k / 60; r0 = C * (.80 if k % 5 else .74); w = 8 if k % 5 == 0 else 3
    d.line((C + r0 * math.cos(a), C - r0 * math.sin(a), C + C * .88 * math.cos(a), C - C * .88 * math.sin(a)), fill=(20, 20, 26), width=w)
for k in range(1, 13):
    a = PI / 2 - 2 * PI * k / 12; d.text((C + C * .57 * math.cos(a), C - C * .57 * math.sin(a)), str(k), font=F(54), fill=(20, 20, 26), anchor='mm')
d.text((C, C + 110), 'MCU', font=F(26, False), fill=(120, 120, 130), anchor='mm')
save('LibClockFace', arr(im))

# ---------- exam papers: question sheet and a filled one, on the top half of the atlas ----------
N = 1024; im = Image.new('RGB', (N, N), (250, 249, 242)); d = ImageDraw.Draw(im)
for q, filled in ((0, False), (1, True)):
    x0 = q * N // 2; d.rectangle((x0 + 30, 30, x0 + 482, 130), outline=(60, 60, 70), width=4)
    d.text((x0 + 256, 62), '電路學 期末考', font=F(40), fill=(30, 30, 40), anchor='mm'); d.text((x0 + 256, 106), '班級　　姓名　　學號', font=F(24, False), fill=(60, 60, 70), anchor='mm')
    for k in range(8):
        y = 170 + k * 40; d.text((x0 + 40, y), f'{k + 1}.', font=F(22, False), fill=(40, 40, 50))
        d.line((x0 + 80, y + 26, x0 + 470 - rnd.randint(0, 120), y + 26), fill=(150, 150, 160), width=3)
        if filled:
            pts = [(x0 + 84 + i * 12, y + 18 + rnd.uniform(-7, 4)) for i in range(rnd.randint(14, 30))]; d.line(pts, fill=(40, 60, 140), width=3)
    if filled: d.text((x0 + 300, 90), '小熊', font=K(30), fill=(40, 60, 140))
# The lower half holds eight cells of 512 for the breaks and the last lesson: register, posters, door signs, the look of the real door, the mirror notice, floor plates.
im = im.resize((2048, 2048), Image.LANCZOS); Q = 512; INKB = (34, 44, 84); FOG = (118, 60, 170)
def cell(cx, cy, fill): c = Image.new('RGB', (Q, Q), fill); return c, ImageDraw.Draw(c), lambda: im.paste(c, (cx * Q, 1024 + cy * Q))
def mid(d, x, y, t, f, fill, **k): d.text((x, y), t, font=f, fill=fill, anchor='mm', **k)
NAMES = ('兔子', '阿橘', '小狗', '企鵝', '青蛙', '熊貓', '倉鼠')
for cx, full in ((0, False), (1, True)):
    c, d, put = cell(cx, 0, (250, 249, 242)); d.rectangle((0, 0, Q, 70), fill=INKB); mid(d, Q / 2, 35, 'EE-008 點名表', F(40), (255, 255, 255))
    for k in range(8):
        y = 80 + k * 53; d.rectangle((20, y, Q - 20, y + 53), outline=(110, 118, 140), width=3, fill=(238, 230, 246) if k == 7 else None); mid(d, 60, y + 26, str(k + 1), F(32), INKB)
        if k < 7: mid(d, 210, y + 26, NAMES[k], F(34), (50, 54, 66)); mid(d, 420, y + 26, '到', K(40), (196, 48, 44))
        elif full: mid(d, 210, y + 26, '小霧', K(42), FOG); mid(d, 420, y + 26, '到', K(40), (196, 48, 44))
    d.line((110, 80, 110, 504), fill=(110, 118, 140), width=3); d.line((340, 80, 340, 504), fill=(110, 118, 140), width=3); put()
c, d, put = cell(2, 0, (255, 206, 96)); d.ellipse((130, 120, 382, 372), fill=(250, 150, 50), outline=(255, 244, 210), width=14); mid(d, Q / 2, 60, '走廊慢慢走', F(60), (90, 44, 30)); mid(d, Q / 2, 440, '跑步扣三分', F(56), (90, 44, 30))
for s in (-1, 1): d.ellipse((Q / 2 + s * 50 - 16, 210, Q / 2 + s * 50 + 16, 250), fill=(60, 30, 30))
d.arc((200, 230, 312, 330), 20, 160, fill=(60, 30, 30), width=12); d.rectangle((0, 0, Q - 1, Q - 1), outline=(255, 255, 255), width=12); put()
c, d, put = cell(3, 0, (150, 96, 200)); d.ellipse((130, 120, 382, 372), fill=(70, 34, 110), outline=(214, 180, 240), width=14); mid(d, Q / 2, 60, '走廊不要走', F(60), (255, 240, 190)); mid(d, Q / 2, 440, '留下來考試', F(56), (255, 240, 190))
for s in (-1, 1): d.ellipse((Q / 2 + s * 50 - 24, 200, Q / 2 + s * 50 + 24, 256), fill=(255, 220, 90))
d.arc((190, 220, 322, 340), 10, 170, fill=(255, 220, 90), width=14); d.rectangle((0, 0, Q - 1, Q - 1), outline=(255, 255, 255), width=12); put()
c, d, put = cell(0, 1, (240, 238, 230))                                                              # three door signs, one above the other
for k, (t, bg) in enumerate((('考試中', (200, 48, 46)), ('午休中', (46, 116, 190)), ('自習中', (50, 146, 88)))): y = k * 170; d.rectangle((0, y, Q, y + 170), fill=bg); d.rectangle((10, y + 10, Q - 11, y + 159), outline=(255, 255, 255), width=8); mid(d, Q / 2, y + 84, t, F(120), (255, 255, 255))
put()
c, d, put = cell(1, 1, (252, 248, 236)); d.rectangle((0, 0, Q, 256), fill=INKB); mid(d, Q / 2, 76, '真的 EE-008', F(76), (255, 255, 255)); mid(d, Q / 2, 184, '長這樣', F(84), (255, 224, 112)); mid(d, Q / 2, 330, '地墊・窗簾・掛牌', F(52), INKB); mid(d, Q / 2, 430, '一樣不對就是假的', F(48), (196, 48, 44)); put()
c, d, put = cell(2, 1, (240, 250, 246)); d.rectangle((0, 0, Q, 110), fill=(60, 140, 126)); mid(d, Q / 2, 55, '儀 容 鏡', F(66), (255, 255, 255)); mid(d, Q / 2, 190, '鏡子裡外', F(66), INKB); mid(d, Q / 2, 280, '要一模一樣', F(66), INKB); mid(d, Q / 2, 390, '不一樣的請指出來', F(46), (196, 48, 44)); mid(d, Q / 2, 460, '學務處', F(30, False), (96, 98, 110)); put()
c, d, put = cell(3, 1, (250, 249, 244)); d.rectangle((256, 0, Q, Q), fill=(226, 206, 244))
for x, t, col in ((128, '3F', INKB), (384, '8F', FOG)): d.rectangle((x - 120, 8, x + 119, Q - 9), outline=col, width=10); mid(d, x, 200, t, F(150), col); mid(d, x, 360, '樓層', F(60), col)
put(); save('LibExam', arr(im))

# ---------- posters: timetable, good luck, save power, department club ----------
N = 1024; h = N // 2; im = Image.new('RGB', (N, N), (240, 236, 226)); d = ImageDraw.Draw(im)
# top left: timetable
d.rectangle((0, 0, h, h), fill=(250, 250, 246)); d.text((h / 2, 40), 'EE-008 課表', font=F(40), fill=(40, 40, 60), anchor='mm')
for r in range(7):
    for c in range(6):
        d.rectangle((24 + c * 78, 80 + r * 58, 24 + c * 78 + 76, 80 + r * 58 + 56), outline=(90, 110, 140), width=2, fill=(220, 232, 244) if (r * 3 + c) % 5 == 0 else None)
for c, t in enumerate(('', '一', '二', '三', '四', '五')): d.text((62 + c * 78, 108), t, font=F(26), fill=(40, 40, 60), anchor='mm')
# top right: department welcome party
d.rectangle((h, 0, N, h), fill=(255, 214, 92)); d.text((h + h / 2, 70), 'EE 系學會', font=F(56), fill=(40, 30, 80), anchor='mm'); d.text((h + h / 2, 140), '期末後烤肉大會', font=F(40), fill=(200, 60, 50), anchor='mm')
for k in range(8): a = k * PI / 4; d.line((h + 256, 330, h + 256 + 120 * math.cos(a), 330 + 120 * math.sin(a)), fill=(250, 140, 40), width=10)
d.ellipse((h + 196, 270, h + 316, 390), fill=(250, 120, 40)); d.text((h + h / 2, 470), '12/27 中午 操場', font=F(30), fill=(40, 30, 80), anchor='mm')
# bottom left: good luck
d.rectangle((0, h, h, N), fill=(120, 196, 230)); d.text((h / 2, h + 120), '期末考', font=F(80), fill=(255, 255, 255), anchor='mm'); d.text((h / 2, h + 230), '加油！', font=F(110), fill=(255, 238, 110), anchor='mm', stroke_width=4, stroke_fill=(40, 90, 150))
d.text((h / 2, h + 400), '不要作弊　不要翹課', font=F(32), fill=(30, 60, 110), anchor='mm')
# bottom right: save power
d.rectangle((h, h, N, N), fill=(150, 210, 140)); d.text((h + h / 2, h + 90), '節能減碳', font=F(70), fill=(255, 255, 255), anchor='mm')
d.ellipse((h + 176, h + 170, h + 336, h + 330), fill=(255, 250, 200), outline=(80, 120, 70), width=8); d.rectangle((h + 226, h + 320, h + 286, h + 370), fill=(150, 150, 150))
d.text((h + h / 2, h + 440), '離開教室請隨手關燈', font=F(30), fill=(40, 90, 50), anchor='mm')
for x0, y0 in ((0, 0), (h, 0), (0, h), (h, h)): d.rectangle((x0, y0, x0 + h - 1, y0 + h - 1), outline=(255, 255, 255), width=10)
save('LibPoster', arr(im))

# ---------- cork ----------
N = 512; v = noise(N, N, 30, 30, 3); c = mix((.58, .40, .24), (.82, .64, .42), v)
for k in range(9000): x, y = rnd.randrange(N), rnd.randrange(N); c[y, x] *= .7
save('LibCork', c)

# ---------- green exit sign ----------
W, H = 512, 184; im = Image.new('RGB', (W, H), (40, 170, 90)); d = ImageDraw.Draw(im)
d.rectangle((6, 6, W - 6, H - 6), outline=(240, 255, 240), width=6)
d.ellipse((70, 26, 108, 64), fill=(250, 255, 250))
d.line([(84, 70), (70, 118), (42, 150)], fill=(250, 255, 250), width=18); d.line([(70, 118), (102, 130), (110, 168)], fill=(250, 255, 250), width=18)
d.line([(84, 76), (118, 98), (140, 82)], fill=(250, 255, 250), width=14); d.line([(80, 80), (50, 92), (36, 118)], fill=(250, 255, 250), width=14)
d.rectangle((150, 30, 196, 154), outline=(250, 255, 250), width=8)
d.text((350, 94), '安全門', font=F(88), fill=(250, 255, 250), anchor='mm')
save('LibExitSign', arr(im))

# ---------- the professor's shadow turned into a fog monster ----------
N = 512; im = Image.new('L', (N, N), 0); d = ImageDraw.Draw(im)
d.ellipse((150, 150, 362, 380), fill=255)  # body
d.rectangle((176, 300, 336, 512), fill=255)
for q in (-1, 1):
    d.polygon([(256 + q * 60, 170), (256 + q * 110, 40), (256 + q * 140, 30), (256 + q * 90, 190)], fill=255)  # horns
    d.line([(256 + q * 90, 280), (256 + q * 180, 200), (256 + q * 200, 90)], fill=255, width=34)  # raised arms
    for k in range(3): d.line([(256 + q * 200, 96), (256 + q * (180 + k * 26), 40 - k * 6)], fill=255, width=12)  # claws
for k in range(7): d.ellipse((150 + k * 32, 470, 190 + k * 32, 512), fill=255)
for q in (-1, 1): d.ellipse((256 + q * 50 - 18, 222, 256 + q * 50 + 18, 248), fill=0)  # light shows through the eyes
d.polygon([(206, 300), (306, 300), (296, 320), (276, 306), (256, 322), (236, 306), (216, 320)], fill=0)
m = np.asarray(im.filter(ImageFilter.GaussianBlur(5))) / 255.
save('LibShade', np.dstack([m, m, m]))
print('EXAM TEX DONE')
