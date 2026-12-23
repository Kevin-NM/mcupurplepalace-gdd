# Second texture set for level 11: the same view at four other hours (clouds, rain, dusk, night), the sea that should not be there, and one print sheet
# with every sign, poster and notice of the hall and the corridor.
# python exam_print.py      run after exam_tex.py, writes into ./tex and reads LibDaySky and LibClockFace from there
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from textures import noise, save, mix, OUT

rnd = random.Random(23); PI = math.pi
F = lambda size, bold=True: ImageFont.truetype('C:/Windows/Fonts/msjhbd.ttc' if bold else 'C:/Windows/Fonts/msjh.ttc', size)
K = lambda size: ImageFont.truetype('C:/Windows/Fonts/kaiu.ttf', size)
def arr(im): return np.asarray(im.convert('RGB')) / 255.


# ---------- the same campus at four other hours ----------
day = arr(Image.open(OUT + 'LibDaySky.png')); H, W = day.shape[:2]; yy = np.linspace(1, 0, H)[:, None] * np.ones((1, W)); hz = .40
bluish = np.clip((day[..., 2] - day[..., 1]) * 6, 0, 1) * (yy > hz); air = np.clip((yy - .52) * 5, 0, 1)                                # what is sky and not a building
isky = np.maximum(bluish, air) * (day.sum(-1) > 1.2)
def lum(c): return c @ np.array((.3, .55, .15))
def grade(c, tint, keep): g = lum(c)[..., None]; return (g + (c - g) * keep) * np.array(tint)
cl = noise(H, W, 2, 4, 5); fine = noise(H, W, 5, 9, 4)
def lay(ground, sky): t = np.clip(isky, 0, 1)[..., None]; return ground * (1 - t) + sky * t
def windows(im, on, colour, seed):
    """light some of the windows drawn on the far buildings: same grid as exam_tex.py"""
    R = random.Random(seed); d = ImageDraw.Draw(im); hy = int(H * .60)
    for x, w, h in ((80, 260, 210), (420, 180, 150), (700, 320, 250), (1120, 240, 180)):
        for r in range(int(h / 34)):
            for q in range(int(w / 38)):
                X, Y = x + 12 + q * 38, hy - h + 16 + r * 34
                if R.random() < on and day[min(H - 1, Y + 8), min(W - 1, X + 8), 2] > day[min(H - 1, Y + 8), min(W - 1, X + 8), 1] - .02: d.rectangle((X, Y, X + 22, Y + 18), fill=colour)
    return im
cloud = mix((.62, .68, .74), (.90, .92, .93), np.clip(cl * 1.5 - .25, 0, 1)); save('LibExamSky1', lay(grade(day, (.90, .94, .95), .72), cloud))
rain = mix((.36, .41, .48), (.62, .67, .72), np.clip(cl * 1.3 - .2 + fine * .15, 0, 1)); c = lay(grade(day, (.52, .60, .66), .50), rain)
c = c * (.93 + .10 * noise(H, W, 2, 90, 2))[..., None]; save('LibExamSky2', arr(windows(Image.fromarray((np.clip(c, 0, 1) * 255).astype('uint8')), .25, (240, 214, 150), 2)))
v = np.clip((yy - .38) / .6, 0, 1); dusk = mix((1.0, .66, .34), (.52, .36, .56), v ** .8); dusk = mix(dusk, (1.0, .52, .38), np.clip((cl - .5) * 3, 0, 1) * np.exp(-((yy - .62) / .16) ** 2) * .9)
sx, sy = W * .52, H * .47; xx = np.arange(W)[None, :] * np.ones((H, 1)); dd = np.hypot((xx - sx), (yy * -H + H - sy)); dusk = mix(dusk, (1, .93, .66), np.clip(np.exp(-(dd / 170) ** 2) * 1.1, 0, 1))
c = lay(grade(day, (.72, .46, .40), .55), dusk); save('LibExamSky3', arr(windows(Image.fromarray((np.clip(c, 0, 1) * 255).astype('uint8')), .35, (255, 220, 130), 3)))
night = mix((.13, .15, .33), (.035, .05, .16), np.clip((yy - .4) * 1.7, 0, 1)); night = night + (np.clip((cl - .52) * 2, 0, 1) * .07)[..., None] * np.array((.7, .7, 1))
im = Image.fromarray((np.clip(lay(grade(day, (.13, .16, .26), .35), night), 0, 1) * 255).astype('uint8')); d = ImageDraw.Draw(im)
for k in range(150):
    x, y = rnd.uniform(0, W), rnd.uniform(0, H * .42); r = rnd.choice((1, 1, 1, 1.6, 2.2)); isky[int(y), min(W - 1, int(x))] > .8 and d.ellipse((x - r, y - r, x + r, y + r), fill=(230, 232, 255))
d.ellipse((900, 90, 972, 162), fill=(252, 246, 214)); d.ellipse((880, 78, 948, 146), fill=(20, 26, 62))
im = windows(im, .45, (255, 214, 120), 4); g = Image.new('RGB', (W, H)); dg = ImageDraw.Draw(g)
for x in (120, 520, 930, 1330): dg.ellipse((x - 60, H - 210, x + 60, H - 90), fill=(150, 110, 50)); ImageDraw.Draw(im).ellipse((x - 9, H - 159, x + 9, H - 141), fill=(255, 236, 180))
save('LibExamSky4', arr(im) + arr(g.filter(ImageFilter.GaussianBlur(34))) * .9)

# ---------- the sea outside a third floor classroom ----------
c = mix((.03, .20, .34), (.20, .66, .74), np.clip(yy * 1.05, 0, 1)); caust = np.abs(np.sin(noise(H, W, 4, 8, 3) * 22)) ** 8 * np.clip(yy - .25, 0, 1) * .55; c = c + caust[..., None] * np.array((.7, 1, .95))
for k in range(7):
    x0 = rnd.uniform(0, W); w = rnd.uniform(40, 110); s = np.exp(-(((xx - x0) - (1 - yy) * 240) / w) ** 2) * yy ** 1.5 * .16; c = c + s[..., None]
im = Image.fromarray((np.clip(c, 0, 1) * 255).astype('uint8')); d = ImageDraw.Draw(im)
bed = [(0, H)] + [(x, H * .80 + 26 * math.sin(x / 130) + 12 * math.sin(x / 47)) for x in range(0, W + 20, 20)] + [(W, H)]; d.polygon(bed, fill=(150, 150, 112))
for k in range(16):
    x = rnd.uniform(0, W); y = H * .82 + rnd.uniform(-10, 60); col = rnd.choice(((214, 96, 110), (232, 150, 92), (170, 110, 190), (92, 170, 130)))
    for j in range(rnd.randint(4, 8)): a = rnd.uniform(-.7, .7); L = rnd.uniform(60, 170); d.line([(x, y), (x + math.sin(a) * L * .5, y - L * .55), (x + math.sin(a * 1.4) * L, y - L)], fill=col, width=rnd.randint(8, 16), joint='curve')
for k in range(60): x, y, r = rnd.uniform(0, W), rnd.uniform(0, H * .8), rnd.uniform(3, 12); d.ellipse((x - r, y - r, x + r, y + r), outline=(190, 236, 240), width=2)
save('LibExamSea', arr(im.filter(ImageFilter.GaussianBlur(1.2))))

# ---------- the print sheet: 4 x 4 cells of 512 ----------
Q = 512; sheet = Image.new('RGB', (4 * Q, 4 * Q), (240, 238, 230))
def cell(cx, cy, w=1, h=1, fill=(250, 249, 244)):
    im = Image.new('RGB', (w * Q, h * Q), fill); return im, ImageDraw.Draw(im), lambda: sheet.paste(im, (cx * Q, cy * Q))
def mid(d, x, y, t, f, fill, **k): d.text((x, y), t, font=f, fill=fill, anchor='mm', **k)
NAVY = (34, 44, 84); RED = (196, 48, 44); GREY = (96, 98, 110)
# rules of the exam, the fair contract with the player
im, d, put = cell(0, 0); d.rectangle((0, 0, Q, 92), fill=NAVY); mid(d, Q / 2, 46, '考 場 須 知', F(54), (255, 255, 255))
for k, (t, s) in enumerate((('一、教室正常：到講台交卷', 0), ('二、有怪東西：從後門離開', 1), ('三、規則不同時，黑板會寫', 1), ('四、這些每節都會變，不算怪', 0))): d.text((30, 106 + k * 48), t, font=F(32), fill=RED if s else NAVY)
for k, t in enumerate(('天色、天氣、雨傘', '教授站的位置', '打瞌睡、伸懶腰、窗台的貓', '講台上的考卷越疊越高')): d.ellipse((46, 312 + k * 46, 60, 326 + k * 46), fill=(90, 150, 120)); d.text((76, 300 + k * 46), t, font=F(27, False), fill=(50, 54, 66))
d.rectangle((6, 6, Q - 7, Q - 7), outline=NAVY, width=6); put()
# good luck poster gone wrong: same layout as in exam_tex.py
im, d, put = cell(1, 0, fill=(120, 196, 230)); mid(d, Q / 2, 120, '期末考', F(80), (255, 255, 255)); mid(d, Q / 2, 230, '放棄！', F(110), (255, 238, 110), stroke_width=4, stroke_fill=(40, 90, 150)); mid(d, Q / 2, 400, '不要作弊　不要翹課', F(32), (30, 60, 110)); d.rectangle((0, 0, Q - 1, Q - 1), outline=(255, 255, 255), width=10); put()
# the timetable where every lesson is an exam
im, d, put = cell(2, 0, fill=(250, 250, 246)); mid(d, Q / 2, 40, 'EE-008 課表', F(40), (40, 40, 60))
for r in range(7):
    for q in range(6):
        d.rectangle((24 + q * 78, 80 + r * 58, 100 + q * 78, 136 + r * 58), outline=(90, 110, 140), width=2, fill=(250, 196, 190) if r and q else None)
        if r and q: mid(d, 62 + q * 78, 108 + r * 58, '期末考', F(22), RED)
for q, t in enumerate(('', '一', '二', '三', '四', '五')): mid(d, 62 + q * 78, 108, t, F(26), (40, 40, 60))
put()
# a clock with thirteen hours
im, d, put = cell(3, 0, fill=(250, 249, 244)); C = Q / 2
for k in range(65):
    a = PI / 2 - 2 * PI * k / 65; r0 = C * (.80 if k % 5 else .74); d.line((C + r0 * math.cos(a), C - r0 * math.sin(a), C + C * .88 * math.cos(a), C - C * .88 * math.sin(a)), fill=(20, 20, 26), width=8 if k % 5 == 0 else 3)
for k in range(1, 14): a = PI / 2 - 2 * PI * k / 13; mid(d, C + C * .57 * math.cos(a), C - C * .57 * math.sin(a), str(k), F(60 if k == 13 else 44), (200, 30, 40) if k == 13 else (20, 20, 26))
put()
# exit sign: the running man has given up
im, d, put = cell(0, 1, fill=(40, 170, 90)); y0 = 164; w = (250, 255, 250); d.rectangle((6, y0 + 6, Q - 6, y0 + 178), outline=(240, 255, 240), width=6)
d.ellipse((34, y0 + 104, 74, y0 + 144), fill=w); d.line([(80, y0 + 132), (150, y0 + 134)], fill=w, width=22); d.line([(150, y0 + 134), (182, y0 + 106), (204, y0 + 140)], fill=w, width=16, joint='curve'); d.line([(96, y0 + 124), (118, y0 + 104)], fill=w, width=13)
for k, s in enumerate((26, 34, 44)): mid(d, 96 + k * 34, y0 + 78 - k * 20, 'Z', F(s), w)
d.text((350, y0 + 94), '安全門', font=F(88), fill=w, anchor='mm'); put()
# bubble tea label
im, d, put = cell(1, 1, fill=(238, 210, 172))
for k in range(5): d.line((0, 40 + k * 110, Q, 10 + k * 110), fill=(228, 192, 148), width=30)
d.ellipse((96, 90, 416, 410), fill=(255, 250, 240), outline=(120, 70, 40), width=12); mid(d, C, 190, '滅火', F(96), RED); mid(d, C, 300, '珍奶', F(96), (110, 62, 36)); mid(d, C, 372, '全糖 正常冰', F(28), (110, 62, 36))
for k in range(26): x, y = rnd.uniform(10, Q - 10), rnd.uniform(440, 505); d.ellipse((x - 15, y - 15, x + 15, y + 15), fill=(52, 30, 26))
put()
# vending machine, two cells high
im, d, put = cell(2, 1, 1, 2, (206, 44, 52)); d.rectangle((24, 24, Q - 24, 120), fill=(255, 255, 255)); mid(d, C, 72, '銘 傳 冷 飲', F(60), (206, 44, 52)); d.rectangle((24, 140, Q - 24, 700), fill=(26, 34, 52))
names = ('早八特濃', '紫霧汽水', '期末之淚', '全糖人生', '學分燒仙草', '點名冰茶', '重修麥茶', '教授同款', '熬夜拿鐵')
for k, t in enumerate(names):
    x, y = 40 + (k % 3) * 148, 160 + (k // 3) * 178; col = ((96, 60, 40), (150, 80, 200), (90, 170, 230), (250, 190, 70), (60, 60, 70), (120, 190, 120), (200, 160, 90), (240, 240, 240), (200, 150, 110))[k]
    d.rounded_rectangle((x + 26, y, x + 108, y + 116), 14, fill=col, outline=(240, 240, 250), width=4); d.rectangle((x + 32, y + 40, x + 102, y + 78), fill=(255, 255, 255)); mid(d, x + 67, y + 59, t[:2], F(28), (40, 40, 60)); d.rectangle((x, y + 126, x + 134, y + 160), fill=(240, 240, 232)); mid(d, x + 67, y + 143, t, F(24 if len(t) < 5 else 21), (40, 40, 60))
    sold = k in (0, 4, 8); d.rounded_rectangle((x + 100, y + 96, x + 134, y + 122), 6, fill=(230, 50, 40) if sold else (80, 200, 110)); sold and mid(d, x + 117, y + 109, '完', F(18), (255, 255, 255))
d.rectangle((340, 730, 470, 800), fill=(18, 40, 26)); mid(d, 405, 765, '請投幣', F(32), (110, 250, 150)); d.rectangle((40, 730, 300, 800), fill=(240, 240, 232)); mid(d, 170, 765, '找零請用心算', F(32), (40, 40, 60)); d.rectangle((60, 850, Q - 60, 980), fill=(20, 24, 34)); mid(d, C, 915, '取 物 口', F(34), (120, 126, 140)); put()
def notice(cx, cy, head, col, lines, foot, paper=(252, 250, 242)):
    im, d, put = cell(cx, cy, fill=paper); d.rectangle((0, 0, Q, 104), fill=col); mid(d, C, 52, head, F(58), (255, 255, 255))
    for k, t in enumerate(lines): mid(d, C, 156 + k * 60, t, F(36 if len(t) < 13 else 31, k == 0), NAVY if k == 0 else (60, 62, 74))
    mid(d, C, Q - 44, foot, F(26, False), GREY); d.rectangle((0, 0, Q - 1, Q - 1), outline=col, width=8); return d, put
d, put = notice(3, 1, '失物招領', (212, 120, 40), ('拾獲眼珠一顆', '紫色，直徑兩公尺', '會自己看人', '請失主帶身分證', '到 EE-008 領回'), '總務處　請盡快'); put()
d, put = notice(0, 2, '電梯維修中', (190, 52, 46), ('預計完工：下學期', '（這張是上上學期貼的）', '樓梯往前直走', '遲到一律算遲到'), '造成不便　敬請習慣'); put()
d, put = notice(1, 2, '貓社招生', (226, 130, 56), ('社長：阿橘（校貓）', '社課：每天曬太陽', '社費：小魚乾三條', '不收狗，兔子可議'), '活動中心屋頂　隨時'); put()
d, put = notice(3, 2, '期末考公告', NAVY, ('考場：EE-008', '今天每一扇門', '都說自己是 EE-008', '請先看入口的布告', '再決定開哪一扇'), '開錯門　會看到奇怪的東西'); put()
# fire hydrant box, brick wall with a message, stairs sign, papers
im, d, put = cell(0, 3, fill=(204, 40, 38)); d.rectangle((14, 14, Q - 14, Q - 14), outline=(250, 240, 236), width=8); mid(d, C, 150, '消 防 栓', F(92), (255, 250, 246)); d.rectangle((120, 230, 392, 440), fill=(236, 240, 244), outline=(250, 240, 236), width=8); d.arc((180, 250, 332, 402), 0, 360, fill=(204, 40, 38), width=22); d.arc((216, 286, 296, 366), 0, 360, fill=(204, 40, 38), width=18); put()
im, d, put = cell(1, 3, fill=(150, 142, 134))
for r in range(12):
    for q in range(-1, 6): x = q * 104 + (52 if r % 2 else 0); t = rnd.uniform(.86, 1.08); d.rectangle((x + 4, r * 43 + 4, x + 100, r * 43 + 39), fill=tuple(int(v * t) for v in (186, 92, 70)))
mid(d, C, 190, '走錯了', K(104), (250, 248, 240)); mid(d, C, 300, '這裡是牆', K(76), (250, 248, 240)); d.line([(150, 390), (200, 420), (256, 428), (312, 420), (362, 390)], fill=(250, 248, 240), width=12, joint='curve'); [d.ellipse((C + s * 70 - 10, 352, C + s * 70 + 10, 372), fill=(250, 248, 240)) for s in (-1, 1)]; put()
im, d, put = cell(2, 3, fill=(40, 120, 190)); mid(d, C, 130, '樓 梯', F(120), (255, 255, 255)); d.line([(100, 430), (100, 370), (180, 370), (180, 310), (260, 310), (260, 250), (340, 250), (340, 200), (420, 200)], fill=(255, 255, 255), width=20); mid(d, 330, 420, '考完才能下樓', F(40), (255, 240, 150)); put()
im, d, put = cell(3, 3, fill=(252, 250, 242)); d.rectangle((0, 0, Q, 96), fill=(90, 150, 120)); mid(d, C, 48, '掃地工具', F(56), (255, 255, 255)); mid(d, C, 190, '掃把午休中', F(60), NAVY); mid(d, C, 290, '有事請找拖把', F(48), (60, 62, 74)); mid(d, C, 420, '拖把也在午休', F(36, False), GREY); put()
save('LibExamPrint', arr(sheet)); print('EXAM PRINT DONE')
