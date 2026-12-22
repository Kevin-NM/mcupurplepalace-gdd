# Textures for level 17: the exam papers the beast is made of, its face, the plaza in front of the gate, the carved school name,
# red-pen marks, wax seals and fog. python gate_tex.py      writes into ./tex like the other texture scripts
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from textures import noise

rnd = random.Random(17); PI = math.pi
FD = 'C:/Windows/Fonts/'
F = lambda size, name='msjhbd.ttc': ImageFont.truetype(FD + name, size)
KAI = 'kaiu.ttf'
RED = (206, 34, 40); INK = (44, 40, 62); BLUE = (62, 98, 172); GREY = (150, 146, 156)
def fog(N, f, seed=0): return noise(N, N, f, f, 4)
def put(im, name): im.save('tex/' + name + '.png'); print(name, im.size)


# ---------- 4 x 4 sheets of coursework ----------
C = 512; atlas = Image.new('RGB', (C * 4, C * 4))
def sheet(i, bg=(250, 244, 226)):
    im = Image.new('RGB', (C, C), bg); return im, ImageDraw.Draw(im)
def done(i, im):
    a = np.asarray(im).astype('f') / 255; n = fog(C, 5)[..., None]
    y, x = np.mgrid[0:C, 0:C] / C; edge = np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y))
    a = a * (.93 + .09 * n) * (1 - .10 * np.exp(-edge * 40))[..., None]                      # soft fibre and a worn rim
    atlas.paste(Image.fromarray((np.clip(a, 0, 1) * 255).astype('u1')), (i % 4 * C, i // 4 * C))
def text(d, p, t, s, c=INK, f='msjhbd.ttc', a='lt'): d.text(p, t, font=F(s, f), fill=c, anchor=a)
def scrawl(d, x, y, w, c=INK, k=3):
    p = [(x + t, y + rnd.uniform(-7, 7)) for t in range(0, int(w), 9)]; d.line(p, fill=c, width=k, joint='curve')
def tick(d, x, y, s, c=RED, w=9): d.line([(x, y), (x + s * .35, y + s * .4), (x + s, y - s * .5)], fill=c, width=w, joint='curve')
def cross(d, x, y, s, c=RED, w=9): d.line([(x, y), (x + s, y + s)], fill=c, width=w); d.line([(x + s, y), (x, y + s)], fill=c, width=w)
def rows(d, y0, y1, step, c=GREY, w=2, x0=40, x1=472):
    for y in range(y0, y1, step): d.line([(x0, y), (x1, y)], fill=c, width=w)

im, d = sheet(0); text(d, (256, 26), '期 末 考 試 卷', 44, a='mt'); d.line([(34, 88), (478, 88)], fill=INK, width=4); text(d, (40, 100), '姓名＿＿＿＿　學號＿＿＿＿', 24)
for k in range(4): text(d, (40, 160 + 82 * k), f'{k + 1}.', 30); scrawl(d, 84, 178 + 82 * k, 330 - 40 * (k % 3)); scrawl(d, 84, 206 + 82 * k, 250 + 30 * (k % 2)); cross(d, 26, 160 + 82 * k, 40)
d.ellipse((330, 330, 486, 486), outline=RED, width=13); d.ellipse((374, 356, 442, 460), outline=RED, width=16); done(0, im)
im, d = sheet(1, (246, 246, 236)); text(d, (36, 26), '一、選擇題（每題 0.1 分）', 32)
for r in range(8):
    text(d, (30, 86 + 51 * r), f'{r + 1:02d}', 28, GREY)
    for k in range(4): d.ellipse((96 + 96 * k, 84 + 51 * r, 134 + 96 * k, 122 + 51 * r), outline=INK, width=3, fill=INK if rnd.random() < .26 else None); text(d, (142 + 96 * k, 84 + 51 * r), 'ABCD'[k], 28)
cross(d, 300, 300, 150, w=16); done(1, im)
im, d = sheet(2); rows(d, 60, 500, 38, (150, 178, 214)); d.line([(76, 0), (76, 512)], fill=(222, 120, 130), width=3)
for k in range(11): scrawl(d, 92, 48 + 38 * k, rnd.uniform(200, 380), BLUE, 3)
tick(d, 380, 250, 90, w=13); done(2, im)
im, d = sheet(3, (252, 250, 240)); d.line([(60, 440), (470, 440)], fill=INK, width=5); d.line([(90, 60), (90, 470)], fill=INK, width=5)
d.line([(90 + t, 440 - 300 * math.exp(-((t - 190) / 74) ** 2)) for t in range(0, 370, 6)], fill=BLUE, width=8); text(d, (250, 40), 'y = f(x) ???', 40); text(d, (250, 100), '∫ sin x dx', 40); done(3, im)
im, d = sheet(4, (92, 74, 150)); d.rectangle((40, 60, 472, 300), fill=(246, 238, 216)); text(d, (256, 100), '期末報告', 84, a='mt'); text(d, (256, 214), '第 12 組　組員：只有我', 32, a='mt'); d.rectangle((40, 400, 472, 414), fill=(236, 190, 90)); text(d, (256, 436), '繳交期限　今晚', 32, (246, 238, 216), a='mt'); done(4, im)
im, d = sheet(5, (246, 246, 240)); text(d, (40, 28), '圖 3-1　熬夜與成績', 34)
for k, h in enumerate((90, 160, 240, 300, 120)): d.rectangle((60 + 84 * k, 470 - h, 122 + 84 * k, 470), fill=((222, 104, 92), (238, 184, 78), (92, 160, 140), (104, 126, 190), (160, 108, 170))[k])
d.line([(40, 472), (484, 472)], fill=INK, width=5); d.line([(70, 200), (180, 260), (270, 180), (350, 320), (450, 130)], fill=RED, width=9); done(5, im)
im, d = sheet(6, (255, 252, 240)); rows(d, 40, 512, 34, (196, 206, 222), 2, 0, 512)
for k in range(12): scrawl(d, 26, 30 + 38 * k, rnd.uniform(260, 460), INK, 3)
d.line([(24, 150), (400, 150)], fill=(255, 220, 70), width=26); text(d, (30, 134), '這裡會考！這裡會考！', 34, RED); done(6, im)
im, d = sheet(7, (250, 246, 236)); d.rectangle((0, 0, 512, 96), fill=(200, 48, 50)); text(d, (256, 14), '六 月', 60, (255, 248, 230), a='mt')
for r in range(5):
    for k in range(7): text(d, (44 + 66 * k, 124 + 76 * r), str(r * 7 + k + 1) if r * 7 + k < 30 else '', 34, RED if k > 4 else INK)
d.ellipse((222, 262, 318, 350), outline=RED, width=10); text(d, (256, 474), '死線', 30, RED, a='mt'); done(7, im)
im, d = sheet(8, (240, 246, 242)); text(d, (256, 20), '課程大綱', 48, a='mt')
for r in range(9): d.rectangle((36, 88 + 45 * r, 476, 133 + 45 * r), outline=INK, width=3); text(d, (50, 94 + 45 * r), f'第{r * 2 + 1}週', 26); scrawl(d, 164, 112 + 45 * r, rnd.uniform(140, 290))
done(8, im)
im, d = sheet(9, (255, 224, 104)); text(d, (256, 120), '要考', 150, INK, a='mt'); text(d, (256, 310), '！！！', 120, RED, a='mt'); done(9, im)
im, d = sheet(10, (252, 226, 222)); text(d, (256, 16), '答 案 卡', 40, (200, 74, 90), a='mt')
for r in range(11):
    for k in range(10): d.rounded_rectangle((36 + 45 * k, 76 + 39 * r, 68 + 45 * k, 96 + 39 * r), 8, outline=(214, 90, 104), width=3, fill=INK if rnd.random() < .16 else None)
done(10, im)
im, d = sheet(11, (244, 240, 230)); text(d, (36, 26), 'Essay: My Future', 40)
for k in range(12): d.rectangle((36, 92 + 33 * k, 36 + rnd.randint(260, 430), 104 + 33 * k), fill=(140, 134, 148))
text(d, (300, 420), 'F', 100, RED, 'timesbd.ttf'); done(11, im)
im, d = sheet(12, (250, 250, 240))
for k in range(0, 512, 32): d.line([(k, 0), (k, 512)], fill=(176, 206, 208), width=2); d.line([(0, k), (512, k)], fill=(176, 206, 208), width=2)
d.line([(40, 420), (140, 300), (230, 340), (330, 160), (470, 90)], fill=RED, width=8); done(12, im)
im, d = sheet(13, (255, 240, 236)); text(d, (256, 36), '補考通知', 78, RED, a='mt'); rows(d, 170, 400, 42, GREY, 3); d.ellipse((290, 330, 470, 500), outline=RED, width=10); text(d, (380, 372), '教務', 58, RED, a='mt'); done(13, im)
im, d = sheet(14, (246, 244, 234)); text(d, (256, 20), '點 名 單', 44, a='mt')
for r in range(8): text(d, (44, 92 + 50 * r), '○●△'[rnd.randrange(3)], 32, RED); d.rectangle((96, 104 + 50 * r, 96 + rnd.randint(120, 200), 118 + 50 * r), fill=GREY); (tick if rnd.random() < .5 else cross)(d, 400, 106 + 50 * r, 34, w=7)
done(14, im)
im, d = sheet(15, (250, 244, 228)); done(15, im); put(atlas, 'LibBeastPaper')

# ---------- the face: one big sheet of drawing paper with folds ----------
n = fog(1024, 6); y, x = np.mgrid[0:1024, 0:1024] / 1024
a = np.ones((1024, 1024, 3)) * np.array([.985, .955, .885]); a *= (.94 + .08 * n)[..., None]
im = Image.fromarray((np.clip(a, 0, 1) * 255).astype('u1')); d = ImageDraw.Draw(im, 'RGBA')
for k in range(0, 1024, 64): d.line([(k, 0), (k, 1024)], fill=(150, 176, 196, 46), width=3); d.line([(0, k), (1024, k)], fill=(150, 176, 196, 46), width=3)
for k in range(9):
    p = (rnd.randint(0, 1024), rnd.randint(0, 1024)); t = rnd.uniform(0, PI); q = (math.cos(t) * 900, math.sin(t) * 900)
    d.line([(p[0] - q[0], p[1] - q[1]), (p[0] + q[0], p[1] + q[1])], fill=(120, 96, 110, 40), width=5); d.line([(p[0] - q[0] + 5, p[1] - q[1] + 5), (p[0] + q[0] + 5, p[1] + q[1] + 5)], fill=(255, 255, 255, 80), width=4)
put(im, 'LibBeastFace')

# ---------- the plaza: 28 m across, checkerboard outside, campus medallion in the middle ----------
N = 2048; M = 28.; K = 2; im = Image.new('RGB', (N * K, N * K), (92, 98, 106)); d = ImageDraw.Draw(im); px = N * K / M; mid = N * K / 2
def disc(r, c): d.ellipse((mid - r * px, mid - r * px, mid + r * px, mid + r * px), fill=c)
for i in range(31):
    for j in range(31):
        c = [(104, 110, 118), (124, 128, 132)][(i + j) % 2]; k = rnd.uniform(.93, 1.06); x0 = i * .91 * px; y0 = j * .91 * px
        d.rectangle((x0 + 3, y0 + 3, x0 + .91 * px - 3, y0 + .91 * px - 3), fill=tuple(int(v * k) for v in c))
def ring(r0, r1, cols, n, gap=.035):
    for k in range(n):
        a0 = 2 * PI * k / n; a1 = 2 * PI * (k + 1) / n - gap / r1; f = rnd.uniform(.90, 1.07); c = tuple(min(255, int(v * f)) for v in cols[k % len(cols)])
        p = [(mid + math.cos(t) * r * px, mid + math.sin(t) * r * px) for r, ts in ((r1 - gap, np.linspace(a0, a1, 6)), (r0, np.linspace(a1, a0, 6))) for t in ts]; d.polygon(p, fill=c)
disc(11.5, (66, 60, 66)); ring(10.75, 11.5, [(150, 74, 60), (166, 86, 68)], 96); ring(10.1, 10.75, [(196, 180, 150)], 60)
for r in range(6): ring(6.0 + r * .68, 6.68 + r * .68, [(116, 122, 130), (106, 112, 122), (122, 126, 132)], 56 + 6 * r)
disc(6.0, (66, 60, 66)); ring(5.4, 6.0, [(150, 74, 60), (166, 86, 68)], 60); ring(5.1, 5.4, [(214, 172, 86)], 44)
for r in range(3): ring(3.0 + r * .7, 3.7 + r * .7, [(126, 134, 136), (116, 124, 128)], 34 + 8 * r)
disc(3.0, (66, 60, 66)); ring(2.6, 3.0, [(214, 172, 86)], 30); disc(2.58, (70, 104, 94))
for k in range(8):
    t = PI / 4 * k; c, s = math.cos(t), math.sin(t); P = [(math.cos(u) * .44, 1.42 + math.sin(u) * 1.02) for u in np.linspace(0, 2 * PI, 40)]
    d.polygon([(mid + (x * c - y * s) * px, mid + (x * s + y * c) * px) for x, y in P], fill=(216, 204, 176))
disc(.52, (214, 172, 86)); disc(.38, (150, 74, 60))
im = im.resize((N, N), Image.LANCZOS); a = np.asarray(im).astype('f') / 255; n = fog(N, 6); n2 = fog(N, 40)
put(Image.fromarray((np.clip(a * (.86 + .20 * n + .08 * n2)[..., None], 0, 1) * 255).astype('u1')), 'LibGatePlaza')

# ---------- the carved name: r = letters, one quarter each, second row the english line ----------
im = Image.new('L', (2048, 1024), 0); d = ImageDraw.Draw(im)
for k, c in enumerate('銘傳大學'): d.text((256 + 512 * k, 262), c, font=F(430, KAI), fill=255, anchor='mm', stroke_width=7, stroke_fill=255)
d.text((1024, 700), 'MING CHUAN UNIVERSITY', font=F(140, 'timesbd.ttf'), fill=255, anchor='mm'); d.text((1024, 900), '桃 園 校 區', font=F(130, KAI), fill=255, anchor='mm', stroke_width=2, stroke_fill=255)
put(im.convert('RGB'), 'LibGateName')

# ---------- red pen marks, 4 x 4, alpha is the ink ----------
im = Image.new('L', (2048, 2048), 0)
def mark(i, fn):
    t = Image.new('L', (512, 512), 0); fn(ImageDraw.Draw(t)); im.paste(t, (i % 4 * 512, i // 4 * 512))
def big(t, s, f='msjhbd.ttc', under=True, tilt=8):
    def go(d):
        u = Image.new('L', (512, 512), 0); e = ImageDraw.Draw(u); e.text((256, 226), t, font=F(s, f), fill=255, anchor='mm', stroke_width=5, stroke_fill=255)
        if under: w = min(230, 60 * len(t) + 40); [e.line([(256 - w, 392 + 26 * k), (256 + w, 372 + 26 * k)], fill=255, width=13) for k in (0, 1)]
        d._image.paste(u.rotate(tilt, resample=Image.BICUBIC))
    return go
def stamp(t, s):
    def go(d): d.ellipse((26, 26, 486, 486), outline=255, width=26); d.ellipse((66, 66, 446, 446), outline=255, width=8); d.text((256, 252), t, font=F(s), fill=255, anchor='mm', stroke_width=4, stroke_fill=255)
    return go
mark(0, lambda d: d.line([(70, 270), (200, 410), (450, 90)], fill=255, width=60, joint='curve')); mark(1, lambda d: [d.line(p, fill=255, width=54) for p in ([(100, 100), (412, 412)], [(412, 100), (100, 412)])])
mark(2, big('100', 230, 'ariblk.ttf')); mark(3, big('80', 260, 'ariblk.ttf')); mark(4, big('60', 260, 'ariblk.ttf')); mark(5, stamp('當', 300)); mark(6, big('甲上', 200, KAI)); mark(7, lambda d: d.ellipse((60, 90, 452, 422), outline=255, width=34))
mark(8, stamp('遲交', 170)); mark(9, big('重寫', 200, KAI)); mark(10, big('?', 380, 'ariblk.ttf', False)); mark(11, lambda d: [d.arc((60 + 60 * k, 60 + 60 * k, 452 - 60 * k, 452 - 60 * k), 20 + 90 * k, 330 + 90 * k, fill=255, width=24) for k in range(3)])
mark(12, big('加油', 200, KAI)); mark(13, lambda d: [d.polygon([(256 + math.cos(PI / 2 + PI * k / 5) * (220 if k % 2 == 0 else 96), 262 - math.sin(PI / 2 + PI * k / 5) * (220 if k % 2 == 0 else 96)) for k in range(10)], fill=255)]); mark(14, big('OK', 230, 'ariblk.ttf')); mark(15, lambda d: d.line([(30 + t, 256 + 60 * math.sin(t / 26)) for t in range(0, 450, 6)], fill=255, width=30, joint='curve'))
a = np.asarray(im).astype('f') / 255; n = fog(2048, 60); a = a * np.clip(.72 + .5 * n, 0, 1); W = np.ones((2048, 2048)) * 255
put(Image.fromarray(np.dstack([W, W, W, a * 255]).astype('u1'), 'RGBA'), 'LibRedPen')

# ---------- wax seal, lock ring, fog, planes for the interface ----------
S = 512; im = Image.new('RGBA', (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
P = [(256 + math.cos(t) * (222 + 14 * math.sin(t * 5 + 1) + 9 * math.sin(t * 9)), 256 + math.sin(t) * (222 + 14 * math.sin(t * 5 + 1) + 9 * math.sin(t * 9))) for t in np.linspace(0, 2 * PI, 120, endpoint=False)]
d.polygon(P, fill=(150, 34, 150, 255)); d.ellipse((70, 70, 442, 442), fill=(196, 62, 196, 255)); d.ellipse((92, 92, 420, 420), fill=(170, 42, 172, 255)); d.arc((58, 58, 454, 454), 190, 280, fill=(255, 190, 255, 255), width=14)
d.text((256, 250), '封', font=F(230, KAI), fill=(255, 226, 255, 255), anchor='mm', stroke_width=6, stroke_fill=(255, 226, 255, 255)); put(im, 'LibSealWax')
im = Image.new('RGBA', (S, S), (255, 255, 255, 0)); d = ImageDraw.Draw(im); d.ellipse((60, 60, 452, 452), outline=(255, 255, 255, 255), width=22)
for k in range(4): t = PI / 2 * k; c, s = math.cos(t), math.sin(t); d.polygon([(256 + x * c - y * s, 256 + x * s + y * c) for x, y in ((150, 0), (250, -44), (250, 44))], fill=(255, 255, 255, 255))
put(im, 'LibLockOn')
n = fog(S, 5); n2 = fog(S, 14); y, x = np.mgrid[0:S, 0:S] / S * 2 - 1; r = np.hypot(x, y * 1.15)
v = np.clip(1 - r, 0, 1) ** .8 * np.clip(.25 + 1.1 * n + .35 * n2 - .35, 0, 1); v = np.clip(v * 1.5, 0, 1); put(Image.fromarray((v * 255).astype('u1')).convert('RGB'), 'LibBossFog')
im = Image.new('RGBA', (256, 256), (255, 255, 255, 0)); d = ImageDraw.Draw(im); d.polygon([(16, 130), (240, 22), (176, 232), (118, 168)], fill=(255, 255, 255, 255)); d.polygon([(240, 22), (118, 168), (104, 236), (92, 150)], fill=(190, 200, 224, 255)); put(im, 'LibPlaneIcon')
im = Image.new('RGBA', (256, 256), (255, 255, 255, 0)); d = ImageDraw.Draw(im); q = lambda *p: [(128 + (x - y) * .707, 128 - (x + y) * .707) for x, y in p]
d.polygon(q((-150, -24), (70, -24), (70, 24), (-150, 24)), fill=(226, 52, 52, 255)); d.polygon(q((70, -24), (128, -8), (128, 8), (70, 24)), fill=(255, 236, 206, 255)); d.polygon(q((128, -8), (152, 0), (128, 8)), fill=(200, 30, 40, 255)); d.polygon(q((-110, 24), (-20, 24), (-20, 38), (-110, 38)), fill=(246, 200, 92, 255)); put(im, 'LibPenIcon')
im = Image.new('RGBA', (256, 256), (255, 255, 255, 0)); d = ImageDraw.Draw(im); d.ellipse((40, 40, 216, 216), outline=(20, 12, 30, 255), width=30); d.ellipse((46, 46, 210, 210), outline=(255, 255, 255, 255), width=17); d.ellipse((112, 112, 144, 144), fill=(20, 12, 30, 255)); d.ellipse((117, 117, 139, 139), fill=(255, 255, 255, 255))
for k in range(4): t = PI / 2 * k; c, s = math.cos(t), math.sin(t); d.polygon([(128 + x * c - y * s, 128 + x * s + y * c) for x, y in ((66, -12), (124, -12), (124, 12), (66, 12))], fill=(20, 12, 30, 255)); d.polygon([(128 + x * c - y * s, 128 + x * s + y * c) for x, y in ((72, -6), (118, -6), (118, 6), (72, 6))], fill=(255, 255, 255, 255))
put(im, 'LibFocusDot')
im = Image.new('RGBA', (256, 256), (255, 255, 255, 0)); d = ImageDraw.Draw(im); d.polygon([(30, 118), (110, 82), (110, 174), (30, 138)], fill=(255, 214, 120, 255)); d.rounded_rectangle((104, 62, 226, 194), 40, fill=(222, 84, 40, 255)); d.rectangle((206, 58, 236, 198), fill=(120, 124, 136, 255)); d.polygon([(20, 40), (32, 30), (100, 78), (92, 90)], fill=(255, 236, 170, 255)); d.polygon([(20, 216), (32, 226), (100, 178), (92, 166)], fill=(255, 236, 170, 255)); put(im, 'LibLampIcon')
