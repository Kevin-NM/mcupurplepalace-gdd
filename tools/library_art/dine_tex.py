# Textures for level 03: the print atlas of the cafeteria, the wall tiles and the inlaid counter top.    python dine_tex.py      writes into ./tex
# The order bubbles are made afterwards from renders of the real dishes:    python dine_tex.py bubbles
import math, random, sys, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from textures import noise, save
from dine_map import REG, SIZE
PI = math.pi; F = lambda s, b=True: ImageFont.truetype('C:/Windows/Fonts/msjhbd.ttc' if b else 'C:/Windows/Fonts/msjh.ttc', int(s))
INK = (58, 34, 34); CREAM = (255, 245, 220); RED = (208, 58, 44); ORG = (240, 132, 40); GOLD = (250, 190, 64); GREEN = (58, 142, 84); TEAL = (28, 128, 128); BLUE = (52, 116, 200); VIO = (118, 66, 190); BROWN = (132, 82, 48); PINK = (244, 150, 150); WHITE = (255, 253, 246)
DISH = (GREEN, RED, BLUE)
def fit(d, box, t, c, size, b=True):
    x0, y0, x1, y1 = box
    while size > 8:
        l, u, r, q = d.textbbox((0, 0), t, font=F(size, b), anchor='lt')
        if r - l <= x1 - x0 and q - u <= y1 - y0: break
        size -= 2
    l, u, r, q = d.textbbox((0, 0), t, font=F(size, b), anchor='lt'); d.text(((x0 + x1 - r - l) / 2, (y0 + y1 - q - u) / 2), t, font=F(size, b), fill=c, anchor='lt')
def grain(a, k=.07): g = noise(256, 256, 7, 7, 3); g = np.asarray(Image.fromarray((g * 255).astype('u1')).resize((a.shape[1], a.shape[0]), Image.BICUBIC)).astype('f') / 255; a[..., :3] *= (1 - k * .7 + k * g)[..., None]; return a
K = 2
class P:
    def __init__(s, n, bg): s.x, s.y, s.w, s.h = REG[n]; s.im = Image.new('RGB', (s.w * K, s.h * K), bg); s.d = ImageDraw.Draw(s.im)
    def rect(s, x0, y0, x1, y1, c, r=0, line=None, w=0): s.d.rounded_rectangle((x0 * K, y0 * K, x1 * K, y1 * K), r * K, fill=c, outline=line, width=int(w * K))
    def oval(s, x, y, a, b, c, line=None, w=0): s.d.ellipse(((x - a) * K, (y - b) * K, (x + a) * K, (y + b) * K), fill=c, outline=line, width=int(w * K))
    def line(s, p, c, w): s.d.line([(a * K, b * K) for a, b in p], fill=c, width=int(w * K), joint='curve')
    def poly(s, p, c): s.d.polygon([(a * K, b * K) for a, b in p], fill=c)
    def arc(s, x, y, a, b, t0, t1, c, w): s.d.arc(((x - a) * K, (y - b) * K, (x + a) * K, (y + b) * K), t0, t1, fill=c, width=int(w * K))
    def text(s, box, t, c, size, b=True): fit(s.d, tuple(v * K for v in box), t, c, size * K, b)
    def onigiri(s, x, y, r):
        q = [(x, y - r * .52), (x + r * .60, y + r * .48), (x - r * .60, y + r * .48)]; s.poly(q, WHITE); [s.line([q[k], q[(k + 1) % 3]], WHITE, r * .72) for k in range(3)]; [s.oval(a, b, r * .36, r * .36, WHITE) for a, b in q]; s.rect(x - r * .34, y + r * .22, x + r * .34, y + r * .84, (38, 58, 48), r * .08)
    def bowl(s, x, y, r): s.oval(x, y - r * .05, r, r * .36, (250, 206, 110)); [s.arc(x + q * r * .3, y - r * .06, r * .34, r * .18, 0, 320, (222, 160, 66), r * .07) for q in (-1, 0, 1)]; s.d.pieslice(((x - r) * K, (y - r * .95) * K, (x + r) * K, (y + r * .9) * K), 0, 180, fill=RED); s.rect(x - r * .4, y + r * .78, x + r * .4, y + r * .95, RED, r * .05); s.line([(x + r * .1, y - r * .2), (x + r * .8, y - r * 1.1)], BROWN, r * .09); s.line([(x + r * .3, y - r * .2), (x + r * 1.0, y - r * 1.0)], BROWN, r * .09)
    def cup(s, x, y, r): s.poly([(x - r * .55, y - r * .6), (x + r * .55, y - r * .6), (x + r * .40, y + r * .95), (x - r * .40, y + r * .95)], (214, 160, 110)); [s.oval(x + q * r * .2, y + r * (.72 - .16 * (k % 2)), r * .10, r * .10, (54, 30, 26)) for k, q in enumerate((-1.4, -.6, .2, 1.0, 1.5))]; s.rect(x - r * .64, y - r * .76, x + r * .64, y - r * .56, WHITE, r * .06); s.line([(x + r * .05, y - r * .7), (x + r * .26, y - r * 1.25)], BLUE, r * .13)
    def done(s, A): A.paste(Image.fromarray((np.clip(grain(np.asarray(s.im.resize((s.w, s.h), Image.LANCZOS)).astype('f') / 255, .05), 0, 1) * 255).astype('u1')), (s.x, s.y))

def atlas():
    A = Image.new('RGB', (SIZE, SIZE), (235, 226, 204)); todo = []
    def N(n, bg): p = P(n, bg); todo.append(p); return p
    p = N('sign', (150, 44, 30)); p.rect(10, 10, 1290, 200, None, 26, GOLD, 8); p.onigiri(120, 104, 62); p.cup(1180, 100, 62); p.text((220, 24, 1080, 142), 'U 第二餐廳', CREAM, 110); p.text((240, 146, 1060, 190), '滑盤特快車　現點現滑　接不到自己擦', GOLD, 34)
    p = N('clock', CREAM); p.oval(170, 170, 166, 166, WHITE, BROWN, 14); [p.line([(170 + 132 * math.sin(a), 170 - 132 * math.cos(a)), (170 + (112 if k % 3 else 100) * math.sin(a), 170 - (112 if k % 3 else 100) * math.cos(a))], INK, 7 if k % 3 else 12) for k in range(12) for a in [k * PI / 6]]; p.text((110, 196, 230, 236), '吃飯時間', RED, 28)
    p = N('closed', WHITE); p.rect(8, 8, 352, 192, None, 20, RED, 9); p.text((40, 26, 320, 120), '準備中', RED, 90); p.text((40, 130, 320, 176), '（阿姨在滑手機）', INK, 32)
    p = N('recycle', GREEN); p.text((14, 10, 346, 66), '餐具回收', CREAM, 52); p.text((14, 72, 346, 108), '廚餘　紙類　夢想', CREAM, 28)
    p = N('menu0', (52, 74, 62)); p.rect(10, 10, 630, 410, None, 14, (190, 140, 84), 10); p.text((40, 26, 600, 86), '今日菜單', GOLD, 56)
    for k, (n, c, q) in enumerate((('手捏飯糰', '35', p.onigiri), ('招牌湯麵', '60', p.bowl), ('珍珠奶茶', '45', p.cup))): y = 140 + k * 92; q(82, y, 32); p.text((140, y - 32, 420, y + 32), n, CREAM, 50); p.line([(430, y + 12), (500, y + 12)], (150, 170, 150), 4); p.text((510, y - 32, 610, y + 32), c, GOLD, 52)
    p = N('menu1', (180, 52, 40)); p.rect(10, 10, 630, 410, None, 14, GOLD, 10); p.text((40, 30, 600, 104), '今日特餐', GOLD, 70); p.text((40, 130, 600, 240), '昨天的特餐', CREAM, 96); p.text((40, 268, 600, 318), '加熱過了，放心', CREAM, 44); p.rect(150, 336, 490, 394, GOLD, 14); p.text((160, 342, 480, 388), '第二份 加價', RED, 40)
    p = N('menu2', (236, 178, 74)); p.rect(10, 10, 630, 410, None, 14, (150, 70, 30), 10); p.bowl(130, 200, 90); p.text((250, 40, 600, 140), '湯免費', RED, 92); p.text((250, 160, 600, 250), '料看緣分', INK, 76); p.text((250, 280, 600, 330), '撈到蛋花算你贏', INK, 42); p.text((40, 340, 600, 392), '一人限用一支湯杓　請勿整鍋端走', (150, 50, 30), 32)
    p = N('poster0', (92, 54, 140)); p.rect(10, 10, 410, 550, None, 16, GOLD, 8); p.text((30, 26, 390, 96), '請勿餵食', GOLD, 66); p.oval(210, 250, 120, 130, (170, 110, 226)); p.poly([(92, 270), (328, 270), (336, 392), (292, 362), (252, 394), (210, 362), (168, 394), (128, 362), (84, 392)], (170, 110, 226)); [p.oval(210 + q * 48, 220, 24, 32, WHITE) for q in (-1, 1)]; [p.oval(210 + q * 44, 226, 12, 18, INK) for q in (-1, 1)]; p.oval(210, 300, 62, 40, (90, 20, 60)); p.oval(210, 322, 34, 16, PINK); p.text((30, 408, 390, 476), '餓鬼學長', CREAM, 66); p.text((30, 488, 390, 532), '餵一份是不夠的', GOLD, 38)
    p = N('poster1', (250, 226, 170)); p.rect(10, 10, 410, 550, None, 16, RED, 8); p.text((30, 30, 390, 110), '三秒規則', RED, 76); p.bowl(210, 250, 92); [p.line([(210 + 120 * math.cos(a), 270 + 100 * math.sin(a)), (210 + 156 * math.cos(a), 270 + 130 * math.sin(a))], RED, 7) for a in (.3, .9, 2.2, 2.8, 3.6, 5.8)]; p.text((30, 392, 390, 456), '碗掉到地上', INK, 54); p.text((30, 466, 390, 526), '三秒內撿起來　還是髒的', INK, 34)
    p = N('poster2', (150, 206, 220)); p.rect(10, 10, 410, 550, None, 16, WHITE, 8); p.text((30, 28, 390, 96), '阿姨今天心情', INK, 54); p.oval(210, 230, 96, 92, (250, 206, 170)); p.d.pieslice(((112) * K, 120 * K, 308 * K, 290 * K), 180, 360, fill=(250, 250, 250)); [p.arc(210 + q * 38, 236, 18, 16, 200, 340, INK, 7) for q in (-1, 1)]; p.arc(210, 256, 40, 30, 20, 160, RED, 8); p.text((30, 344, 390, 440), '很好', RED, 96); p.text((30, 452, 390, 500), '飯多給一匙', INK, 44); p.text((30, 504, 390, 536), '（明天不一定）', INK, 26)
    for k, (c, t) in enumerate(((ORG, '1 號台'), (GREEN, '2 號台'), (BLUE, '3 號台'), (VIO, '4 號台'))):
        p = N(f'num{k}', c); p.rect(8, 8, 332, 122, None, 18, CREAM, 6); p.text((26, 16, 314, 114), t, CREAM, 82)
        p = N(f'front{k}', c); p.rect(0, 0, 420, 12, GOLD); p.rect(0, 78, 420, 90, GOLD); p.text((10, 18, 410, 74), ('滑過去　接好', '不要插隊　謝謝', '小心燙　真的燙', '吃完碗要還')[k], CREAM, 46)
        p = N(f'noren{k}', c); p.rect(0, 0, 420, 26, tuple(int(v * .7) for v in c)); [p.line([(x, 60), (x, 300)], tuple(int(v * .6) for v in c), 6) for x in (140, 280)]; p.oval(210, 160, 96, 96, CREAM); p.text((140, 90, 280, 230), '飯麵奶餐'[k], c, 130); [p.oval(70 + q * 280, 160, 20, 20, GOLD) for q in (0, 1)]
    p = N('out', (232, 120, 34)); [p.poly([(x + 70, 30), (x + 10, 75), (x + 70, 120), (x + 96, 120), (x + 36, 75), (x + 96, 30)], CREAM) for x in (20, 120, 220)]
    p = N('back', (34, 132, 132)); [p.poly([(x + 26, 30), (x + 86, 75), (x + 26, 120), (x, 120), (x + 60, 75), (x, 30)], CREAM) for x in (30, 130, 230)]
    p = N('queue', (226, 206, 168)); p.oval(170, 170, 158, 158, GOLD); p.oval(170, 170, 144, 144, CREAM); [(p.oval(170 + q * 40, 130, 26, 44, RED), p.oval(170 + q * 38, 196, 20, 20, RED)) for q in (-1, 1)]; p.text((70, 226, 270, 280), '請排隊', RED, 54)
    p = N('machine', (240, 236, 226)); p.rect(20, 20, 320, 110, (40, 60, 70), 10); p.text((30, 26, 310, 104), '搖搖中…', (120, 250, 190), 60); [p.oval(60 + k * 72, 164, 26, 26, c) for k, c in enumerate((RED, GOLD, GREEN, BLUE))]; p.text((30, 196, 310, 226), '半糖少冰　去煩惱', INK, 24)
    p = N('check', CREAM); n = 8; q = 256 / n; [p.rect(i * q, j * q, (i + 1) * q, (j + 1) * q, RED if (i + j) % 2 else (238, 150, 130) if i % 2 else CREAM) for i in range(n) for j in range(n)]
    p = N('cooker', (222, 222, 214)); p.text((20, 20, 320, 90), '大同小異', (150, 30, 30), 62); p.rect(130, 110, 210, 180, (60, 60, 64), 10); p.text((214, 120, 330, 170), '煮飯', INK, 40); p.text((16, 120, 126, 170), '保溫', INK, 40)
    p = N('sauce', (70, 40, 30)); p.rect(10, 40, 190, 160, CREAM, 10); p.text((20, 46, 180, 154), '醬油', INK, 74)
    p = N('chili', RED); p.rect(10, 40, 190, 160, CREAM, 10); p.text((20, 46, 180, 154), '超辣', RED, 74)
    p = N('tea', (196, 146, 98)); p.oval(100, 90, 74, 74, CREAM); p.text((44, 40, 156, 140), '奶', BROWN, 100)
    p = N('hungry', WHITE); p.rect(0, 0, 260, 200, WHITE); p.text((60, 10, 200, 190), '餓', RED, 170)
    for q in todo: q.done(A)
    A.save('tex/LibDinePrint.png')

def tiles():
    n = 512; y, x = np.mgrid[0:n, 0:n] / n; g = noise(n, n, 6, 6, 4); r = np.random.RandomState(3); k = 4; tone = r.uniform(.92, 1.03, (k, k)); a = np.empty((n, n, 3), 'f'); i, j = (y * k).astype(int), (x * k).astype(int)
    a[...] = np.array((.965, .90, .78)); a *= tone[i, j][..., None] * (.97 + .05 * g)[..., None]; u, v = (x * k) % 1, (y * k) % 1; e = np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v)); m = np.clip((.035 - e) / .012, 0, 1)[..., None]; a = a * (1 - m) + np.array((.74, .62, .50)) * m; a *= (1 + .06 * np.clip((.10 - np.minimum(u, v)) / .06, 0, 1) - .06 * np.clip((.10 - np.minimum(1 - u, 1 - v)) / .06, 0, 1))[..., None]; save('LibDineTile', np.clip(a, 0, 1))

def bubbles():
    """order bubbles: colour and outline both say which dish it is. leaf-green rounded triangle = rice ball, red round = noodles, blue upright = bubble tea"""
    S = 512; k = 2; n = S * k; sheet = Image.new('RGBA', (S * 4, S), (0, 0, 0, 0))
    for i in range(3):
        im = Image.new('RGBA', (n, n), (0, 0, 0, 0)); c = DISH[i]; dk = tuple(int(v * .55) for v in c)
        def shape(grow, col):
            m = Image.new('L', (n, n), 0); d = ImageDraw.Draw(m); cx, cy = n / 2, n * .45
            if i == 0: pts = [(cx + n * .365 * math.cos(a), cy + n * .070 + n * .365 * math.sin(a)) for a in (-PI / 2, PI / 6, 5 * PI / 6)]; d.polygon(pts, fill=255); m = m.filter(ImageFilter.GaussianBlur(n * .002)); R = n * .105 + grow; d = ImageDraw.Draw(m); [d.line([pts[q], pts[(q + 1) % 3]], fill=255, width=int(2 * R)) for q in range(3)]; [d.ellipse((x - R, y - R, x + R, y + R), fill=255) for x, y in pts]
            elif i == 1: R = n * .405 + grow; d.ellipse((cx - R, cy - R, cx + R, cy + R), fill=255)
            else: d.rounded_rectangle((cx - n * .305 - grow, cy - n * .405 - grow, cx + n * .305 + grow, cy + n * .405 + grow), n * .10 + grow, fill=255)
            y0 = cy + n * (.30 if i == 0 else .36); t = n * .075 + grow; d.polygon([(cx - t, y0), (cx + t, y0), (cx, n * .955 + grow * .9)], fill=255); lay = Image.new('RGBA', (n, n), (*col, 255)); im.paste(lay, (0, 0), m)
        shape(n * .030, dk); shape(n * .018, c); shape(-n * .040, tuple(int(255 - (255 - v) * .16) for v in c))
        ic = Image.open(f'dine/icon{i}.png').convert('RGBA'); b = ic.getbbox(); ic = ic.crop(b); w = n * (.66, .74, .56)[i]; h = n * (.52, .62, .74)[i]; q = min(w / ic.width, h / ic.height); ic = ic.resize((int(ic.width * q), int(ic.height * q)), Image.LANCZOS)
        a = ic.split()[3].filter(ImageFilter.MaxFilter(9)); edge = Image.new('RGBA', ic.size, (*INK, 255)); pos = (int(n / 2 - ic.width / 2), int(n * (.50, .455, .45)[i] - ic.height / 2)); im.paste(edge, pos, a); im.alpha_composite(ic, pos); im = im.resize((S, S), Image.LANCZOS); sheet.paste(im, (i * S, 0))
        card = Image.new('RGBA', (n, n), (0, 0, 0, 0)); q2 = min(n * .92 / ic.width, n * .92 / ic.height); ic2 = ic.resize((int(ic.width * q2), int(ic.height * q2)), Image.LANCZOS); p2 = (int(n / 2 - ic2.width / 2), int(n / 2 - ic2.height / 2)); a2 = ic2.split()[3].filter(ImageFilter.MaxFilter(11)); card.paste(Image.new('RGBA', ic2.size, (*INK, 255)), p2, a2); card.alpha_composite(ic2, p2); card.resize((256, 256), Image.LANCZOS).save(f'tex/LibDineDish{i}.png')
    b = Image.open('dine/icon3.png').convert('RGBA'); b = b.crop(b.getbbox()); q = n * .92 / max(b.size); b = b.resize((int(b.width * q), int(b.height * q)), Image.LANCZOS); card = Image.new('RGBA', (n, n), (0, 0, 0, 0)); p2 = (int(n / 2 - b.width / 2), int(n / 2 - b.height / 2)); card.paste(Image.new('RGBA', b.size, (*INK, 255)), p2, b.split()[3].filter(ImageFilter.MaxFilter(11))); card.alpha_composite(b, p2); card.resize((256, 256), Image.LANCZOS).save('tex/LibDineBell.png')
    # the fourth cell: a tick for "already on its way"
    im = Image.new('RGBA', (n, n), (0, 0, 0, 0)); d = ImageDraw.Draw(im); d.ellipse((n * .1, n * .1, n * .9, n * .9), fill=(*tuple(int(v * .55) for v in ORG), 255)); d.ellipse((n * .13, n * .13, n * .87, n * .87), fill=(*ORG, 255)); d.line([(n * .30, n * .52), (n * .45, n * .67), (n * .72, n * .36)], fill=(*WHITE, 255), width=int(n * .10), joint='curve'); [d.ellipse((x * n - n * .05, y * n - n * .05, x * n + n * .05, y * n + n * .05), fill=(*WHITE, 255)) for x, y in ((.30, .52), (.72, .36), (.45, .67))]; sheet.paste(im.resize((S, S), Image.LANCZOS), (3 * S, 0))
    a = np.asarray(sheet).copy(); rgb = Image.fromarray(a[..., :3]); m = a[..., 3] > 0                      # bleed the colour under the transparent part, so mips do not get a dark fringe
    blur = np.asarray(sheet.filter(ImageFilter.GaussianBlur(6))).astype('f'); al = blur[..., 3:4] / 255; col = np.where(al > .01, blur[..., :3] / np.maximum(al, .01) * 1.0, 255); a[~m, :3] = np.clip(col, 0, 255)[~m].astype('u1'); Image.fromarray(a, 'RGBA').save('tex/LibDineOrder.png')

if __name__ == '__main__':
    os.makedirs('dine', exist_ok=True)
    if 'bubbles' in sys.argv: bubbles()
    else: atlas(); tiles()
