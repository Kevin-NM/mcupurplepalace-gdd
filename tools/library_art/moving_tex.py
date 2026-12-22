# Textures for level 13: the print atlas for every belonging and sign, gridded carton board, plaza paving, the striped tarp,
# dorm wall tiles, the summer sky, and the key icons of the HUD.
# python moving_tex.py      writes into ./tex like the other texture scripts
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from textures import noise, save, poster, mix
from moving_map import REG, SIZE

rnd = random.Random(13); PI = math.pi
F = lambda size, bold=True: ImageFont.truetype('C:/Windows/Fonts/msjhbd.ttc' if bold else 'C:/Windows/Fonts/msjh.ttc', size)
def arr(im): return np.asarray(im.convert('RGB')) / 255.
def star_pts(x, y, r, k=.45, n=5, a0=-PI / 2): return [(x + (r if i % 2 == 0 else r * k) * math.cos(a0 + PI * i / n), y + (r if i % 2 == 0 else r * k) * math.sin(a0 + PI * i / n)) for i in range(2 * n)]


# ---------------------------------------------------------------- the print atlas, painted at 2x for clean edges
K = 2; atlas = Image.new('RGB', (SIZE, SIZE), (200, 180, 150))


class P:
    """one print: a small canvas with its own coordinates, pasted into the atlas"""
    def __init__(s, name, bg):
        s.x, s.y, s.w, s.h = REG[name]; s.im = Image.new('RGB', (s.w * K, s.h * K), bg); s.d = ImageDraw.Draw(s.im)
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
    def done(s, blur=0):
        im = s.im.filter(ImageFilter.GaussianBlur(blur)) if blur else s.im
        atlas.paste(im.resize((s.w, s.h), Image.LANCZOS), (s.x, s.y))


INK = (52, 34, 44); CREAM = (252, 244, 222); RED = (222, 58, 46); YEL = (252, 200, 62); KR = (206, 160, 108); DKR = (120, 78, 46); MINT = (120, 206, 178); NAVY = (38, 58, 110); CORAL = (244, 116, 92); SKY = (120, 190, 230)


def goose(p, x, y, r, body=(255, 255, 255)):
    p.oval(x, y + r * .35, r * .78, r * .52, body, INK, r * .06); p.rect(x - r * .62, y - r * .75, x - r * .22, y + r * .35, body, r * .18); p.line([(x - r * .62, y - r * .6), (x - r * .62, y + r * .2)], INK, r * .06); p.line([(x - r * .22, y - r * .5), (x - r * .22, y - r * .1)], INK, r * .06)
    p.oval(x - r * .42, y - r * .72, r * .32, r * .28, body, INK, r * .06); p.poly([(x - r * .70, y - r * .80), (x - r * 1.12, y - r * .62), (x - r * .70, y - r * .55)], (246, 150, 40)); p.oval(x - r * .46, y - r * .76, r * .05, r * .06, INK)
    p.arc(x + r * .15, y + r * .3, r * .4, r * .28, 0, 150, INK, r * .06)


def foxface(p, x, y, r, c=(238, 116, 50)):
    p.poly([(x - r * .9, y - r * .95), (x - r * .15, y - r * .5), (x - r * .75, y + r * .05)], c); p.poly([(x + r * .9, y - r * .95), (x + r * .15, y - r * .5), (x + r * .75, y + r * .05)], c)
    p.oval(x, y, r * .85, r * .68, c); p.oval(x - r * .4, y + r * .28, r * .42, r * .34, CREAM); p.oval(x + r * .4, y + r * .28, r * .42, r * .34, CREAM); p.oval(x, y + r * .38, r * .11, r * .08, INK)
    for q in (-1, 1): p.arc(x + q * r * .36, y + r * .02, r * .15, r * .13, 180, 360, INK, r * .07)


def glass(p, x, y, r, c):
    p.poly([(x - r * .55, y - r), (x + r * .55, y - r), (x + r * .40, y - r * .05), (x + r * .1, y + r * .2), (x - r * .1, y + r * .2), (x - r * .40, y - r * .05)], c); p.rect(x - r * .08, y, x + r * .08, y + r * .8, c); p.rect(x - r * .5, y + r * .78, x + r * .5, y + r, c, r * .05)
    p.line([(x + r * .1, y - r), (x - r * .12, y - r * .62), (x + r * .12, y - r * .42)], CREAM, r * .10)


def uparrow(p, x, y, r, c): p.poly([(x, y - r), (x + r * .62, y - r * .2), (x + r * .24, y - r * .2), (x + r * .24, y + r), (x - r * .24, y + r), (x - r * .24, y - r * .2), (x - r * .62, y - r * .2)], c)
def umbrella(p, x, y, r, c):
    p.d.pieslice(((x - r) * K, (y - r) * K, (x + r) * K, (y + r) * K), 180, 360, fill=c); p.line([(x, y - r * .1), (x, y + r * .75)], c, r * .13); p.arc(x + r * .2, y + r * .72, r * .2, r * .22, 0, 180, c, r * .13)


# instant noodles
p = P('noodle_top', RED); p.rect(16, 16, 496, 496, None, 20, YEL, 7)
for k in range(24): a = 2 * PI * k / 24; p.poly([(256, 210), (256 + 400 * math.cos(a), 210 + 400 * math.sin(a)), (256 + 400 * math.cos(a + .13), 210 + 400 * math.sin(a + .13))], (236, 84, 52))
p.rect(16, 16, 496, 496, None, 20, YEL, 7); p.oval(256, 220, 150, 128, CREAM, INK, 5); p.oval(256, 226, 124, 100, (244, 168, 66))
for k in range(7): p.arc(196 + k * 20, 226, 34, 60, 0, 360, (255, 226, 130), 6)
goose(p, 262, 200, 84); p.text(256, 392, '一鵝麵', 96, YEL, 430, stroke=5, sc=INK); p.text(256, 468, '紅燒風味　24 碗入', 30, CREAM, 420); p.done()
p = P('noodle_side', RED); p.rect(10, 10, 502, 246, None, 14, YEL, 6); p.oval(112, 128, 84, 84, CREAM, INK, 5); goose(p, 122, 128, 58); p.text(340, 104, '一鵝麵', 88, YEL, 270, stroke=4, sc=INK); p.text(340, 186, '宵夜的好朋友', 32, CREAM, 270); p.done()
# rice cooker panel
p = P('cooker', (238, 238, 232)); p.rect(6, 6, 250, 122, (250, 250, 246), 16, (150, 150, 150), 3); p.rect(24, 30, 92, 98, (60, 60, 66), 10); p.rect(34, 60, 82, 92, RED, 6); p.oval(128, 50, 12, 12, (255, 90, 50)); p.text(180, 50, '炊飯', 24, INK, 60); p.oval(128, 88, 12, 12, (250, 190, 60)); p.text(180, 88, '保溫', 24, INK, 60); p.done()
# pillow embroidery
p = P('zzz', (246, 246, 250)); p.text(80, 170, 'Z', 110, (90, 140, 210), 120); p.text(150, 104, 'Z', 80, (120, 170, 225), 120); p.text(204, 56, 'z', 60, (150, 195, 235), 120); p.done()
# textbooks
p = P('cover', (40, 92, 168)); p.rect(12, 12, 244, 500, None, 8, (230, 236, 246), 4); p.text(128, 90, '普通', 72, CREAM, 200); p.text(128, 166, '物理學', 58, CREAM, 200)
for k in range(3): p.d.ellipse(((128 - 92) * K, (320 - 34) * K, (128 + 92) * K, (320 + 34) * K), outline=(250, 206, 90), width=4 * K) if k == 0 else p.line([(128 + 92 * math.cos(t) * math.cos(k * PI / 3) - 34 * math.sin(t) * math.sin(k * PI / 3), 320 + 92 * math.cos(t) * math.sin(k * PI / 3) + 34 * math.sin(t) * math.cos(k * PI / 3)) for t in np.linspace(0, 2 * PI, 40)], (250, 206, 90), 4)
p.oval(128, 320, 13, 13, CORAL); p.text(128, 452, '第 13 版', 28, (200, 216, 240), 200); p.done()
for k, (t, c) in enumerate((('微積分（二手）', (206, 70, 60)), ('普通物理學', (40, 92, 168)), ('線性代數', (60, 142, 98)), ('英文聽講', (238, 172, 52)))):
    p = P(f'spine{k}', c); p.text(120, 15, t, 24, CREAM, 200); p.rect(238, 4, 246, 28, CREAM); p.rect(6, 4, 12, 28, CREAM); p.done()
# stickers
p = P('fragile', KR); p.rect(4, 4, 188, 188, (226, 50, 44), 22, CREAM, 6); glass(p, 96, 70, 50, CREAM); p.text(96, 154, '易碎', 50, CREAM, 150); p.done()
p = P('upright', KR); p.rect(4, 4, 188, 188, (38, 110, 190), 22, CREAM, 6); uparrow(p, 62, 74, 44, CREAM); uparrow(p, 130, 74, 44, CREAM); p.text(96, 154, '此面朝上', 38, CREAM, 160); p.done()
p = P('fox', (250, 236, 206)); p.oval(96, 96, 88, 88, (255, 250, 236), CORAL, 7); foxface(p, 96, 104, 62); p.done()
p = P('star', (244, 150, 110)); p.poly(star_pts(64, 66, 54), YEL); p.done()
p = P('mug', (250, 246, 236)); foxface(p, 128, 122, 88); p.text(128, 228, '早安咖啡', 30, (170, 90, 60), 200); p.done()
p = P('fan', (236, 250, 244)); p.text(128, 32, '涼到畢業 牌', 34, (30, 120, 104), 230); p.done()
p = P('amp', (54, 48, 58)); [(p.oval(36 + k * 46, 32, 15, 15, (226, 222, 214), (20, 18, 24), 3), p.line([(36 + k * 46, 32), (36 + k * 46 + 10 * math.cos(k), 32 - 11)], (200, 60, 50), 3)) for k in range(5)]; p.done()
p = P('amplogo', (70, 62, 70)); p.text(128, 48, '小紅 10W', 44, YEL, 230); p.done()
p = P('swirl', (252, 236, 200)); p.line([(64 + (6 + 48 * t) * math.cos(t * 19), 64 + (6 + 48 * t) * math.sin(t * 19)) for t in np.linspace(0, 1, 90)], (196, 96, 110), 8); p.done()
p = P('quilt', (250, 248, 240)); p.rect(4, 4, 252, 124, (255, 254, 248), 12, (110, 150, 200), 5); p.text(128, 44, '冬天的棉被', 34, NAVY, 220); p.text(128, 90, '小熊　312 室', 28, (110, 120, 140), 220); p.done()
p = P('st_plane', (36, 120, 170)); p.oval(96, 96, 90, 90, (90, 190, 220), CREAM, 7); p.poly([(28, 104), (166, 50), (112, 150), (92, 116)], CREAM); p.poly([(92, 116), (166, 50), (84, 138)], (200, 214, 226)); p.done()
p = P('st_tower', (240, 190, 170)); p.rect(5, 5, 187, 187, (250, 214, 190), 20, CREAM, 6); p.poly([(96, 22), (106, 80), (146, 164), (120, 164), (96, 122), (72, 164), (46, 164), (86, 80)], (150, 86, 70)); p.rect(70, 98, 122, 108, (150, 86, 70)); p.text(96, 176, 'PARIS', 20, (150, 86, 70), 120); p.done()
p = P('st_bear', (160, 206, 120)); p.oval(96, 96, 90, 90, (190, 224, 140), CREAM, 7)
for q in (-1, 1): p.oval(96 + q * 44, 56, 22, 22, (150, 96, 60))
p.oval(96, 104, 60, 54, (170, 112, 70)); p.oval(96, 122, 28, 20, CREAM); p.oval(96, 112, 9, 7, INK); [p.oval(96 + q * 24, 92, 6, 8, INK) for q in (-1, 1)]; p.done()
p = P('st_mcu', NAVY); p.rect(5, 5, 187, 187, (52, 84, 156), 20, CREAM, 6); p.text(96, 72, '銘傳', 62, CREAM, 150); p.text(96, 136, 'MCU', 48, YEL, 150); p.done()
# longboard graphic
p = P('board', (250, 146, 86))
for k in range(16):
    t = k / 15; p.rect(0, k * 64, 192, k * 64 + 65, tuple(int(a + (b - a) * t) for a, b in zip((255, 206, 96), (230, 84, 96))))
p.oval(96, 390, 78, 78, (255, 244, 206))
for k in range(5): p.rect(0, 400 + k * 16, 192, 404 + k * 16 + k, (246, 158, 92))
for k in range(4): p.line([(x, 600 + k * 60 + 14 * math.sin(x * .05 + k)) for x in range(-4, 200, 6)], (70, 120, 170) if k % 2 else (110, 180, 200), 24)
for q in (-1, 1): p.line([(96 + q * 50, 280), (96 + q * 50 + q * 8, 180)], (90, 60, 60), 7); p.poly(star_pts(96 + q * 58, 170, 34, .3, 5, q), (60, 130, 96))
p.text(96, 900, '下坡', 72, CREAM, 170, stroke=4, sc=INK); p.text(96, 972, '看路', 60, CREAM, 170, stroke=4, sc=INK); p.done()
# truck, banner, signs
p = P('truck', (255, 250, 236)); p.rect(0, 300, 1024, 384, (250, 176, 48)); p.rect(0, 284, 1024, 302, (240, 104, 70)); p.oval(170, 146, 112, 112, YEL, INK, 6); goose(p, 182, 140, 80); p.poly([(60, 250), (300, 250), (270, 276), (90, 276)], (206, 150, 96))
p.text(652, 120, '淨化宅急便', 132, (226, 84, 44), 690, stroke=5, sc=(255, 250, 236)); p.text(652, 222, '連紫霧都能打包帶走', 46, INK, 640); p.done()
p = P('rear', (250, 176, 48)); p.text(512, 60, '淨化宅急便　退宿專車', 78, CREAM, 940, stroke=5, sc=(170, 70, 30)); p.done()
p = P('banner', (226, 74, 58)); p.rect(12, 12, 1780, 188, None, 18, YEL, 7); p.text(896, 96, '★ 期末退宿日　大家辛苦了，一路順風！★', 104, CREAM, 1700, stroke=4, sc=(130, 34, 34)); p.done()
for n, t, c in (('sign_t', 'T 宿舍', (46, 112, 150)), ('sign_o', 'O 宿舍', (214, 104, 60))): p = P(n, c); p.rect(8, 8, 376, 120, None, 14, CREAM, 5); p.text(192, 62, t, 84, CREAM, 340); p.done()
# carton prints
KRB = (214, 181, 141)  # the outside of a carton in the level's light, so prints have no visible patch
p = P('care', KRB); glass(p, 100, 104, 70, DKR); umbrella(p, 256, 104, 74, DKR); uparrow(p, 384, 104, 70, DKR); uparrow(p, 450, 104, 70, DKR); p.line([(330, 186), (500, 186)], DKR, 7); p.text(256, 226, '小心輕放・保持乾燥・此面朝上', 32, DKR, 480); p.done()
p = P('logo', KRB); goose(p, 104, 112, 66, KRB); p.text(330, 96, '淨化宅急便', 78, DKR, 320); p.text(330, 170, 'MCU 桃園校區 退宿專用箱', 28, DKR, 320); p.done()
p = P('notice', (60, 74, 66)); p.rect(10, 10, 310, 438, (44, 62, 56), 10, (206, 160, 100), 9); p.text(160, 58, '今日退宿', 50, YEL, 260)
for k, t in enumerate(('① 東西放到墊子上', '② 裝進紙箱', '③ 封箱貼膠帶', '④ 送上貨車', '⑤ 跟宿舍說再見')): p.text(30, 130 + k * 54, t, 30, CREAM, 262, anchor='lm')
p.text(160, 408, '紫霧請勿帶走', 28, (220, 160, 250), 260); p.done()
p = P('news', (226, 222, 208)); p.text(256, 46, '校園小報', 62, INK, 400); p.line([(16, 86), (496, 86)], INK, 4)
for c in range(3):
    for k in range(26):
        if not (c == 1 and k < 12): p.line([(22 + c * 162, 106 + k * 15), (22 + c * 162 + rnd.uniform(110, 144), 106 + k * 15)], (120, 116, 112), 5)
p.rect(184, 102, 328, 276, (170, 168, 160)); goose(p, 262, 190, 56); p.done()
p = P('tape', (236, 190, 110)); [p.text(128 + k * 256, 31, '淨化宅急便 ★', 34, (196, 74, 48), 236) for k in range(4)]; p.done()
p = P('stamp', KR); p.oval(160, 160, 150, 150, KR, (210, 40, 36), 12); p.oval(160, 160, 126, 126, KR, (210, 40, 36), 4); p.text(160, 128, '已淨化', 80, (210, 40, 36), 236); p.text(160, 206, '一路順風', 46, (210, 40, 36), 210); p.done()
p = P('slip', (252, 250, 242)); p.rect(6, 6, 570, 354, (252, 250, 242), 10, (60, 120, 180), 5); p.rect(6, 6, 570, 74, (60, 120, 180), 10); p.text(288, 40, '託　運　單', 48, CREAM, 500)
for k in range(3): p.line([(30, 148 + k * 66), (546, 148 + k * 66)], (170, 186, 206), 3)
p.done()
for k in range(3): p = P(f'lay{k + 1}', KR); p.oval(64, 64, 56, 56, (222, 178, 124), (140, 88, 48), 8); p.text(64, 60, str(k + 1), 92, (140, 88, 48), 100); p.done()
p = P('plate', (250, 250, 246)); p.rect(6, 6, 250, 122, (250, 250, 246), 10, (40, 110, 70), 6); p.text(128, 64, 'MCU-1313', 48, (40, 110, 70), 224); p.done()
p = P('bike', (240, 240, 236)); p.text(96, 64, '312', 80, (60, 60, 80), 170); p.done()
p = P('menu', (255, 250, 230)); p.rect(6, 6, 250, 314, (255, 252, 238), 8, CORAL, 5); p.text(128, 44, '失物招領', 44, RED, 220); [p.text(128, 100 + k * 44, t, 30, INK, 220) for k, t in enumerate(('左腳拖鞋 × 7', '鑰匙一串', '沒寫名字的愛', '泡麵（已吃掉）'))]; p.done()
p = P('poster2', SKY); p.oval(200, 60, 40, 40, YEL); p.text(128, 130, '暑假', 86, CREAM, 220, stroke=3, sc=NAVY); p.text(128, 214, '快樂', 86, CREAM, 220, stroke=3, sc=NAVY); p.text(128, 286, '九月見！', 40, NAVY, 220); p.done()
p = P('radio', (240, 232, 214)); p.rect(12, 18, 200, 142, (70, 62, 66), 10); [p.line([(24, 34 + k * 13), (188, 34 + k * 13)], (120, 110, 112), 4) for k in range(9)]; p.oval(262, 60, 30, 30, CORAL, INK, 4); p.oval(262, 124, 16, 16, MINT, INK, 3); p.done()
p = P('goose', (150, 210, 230)); goose(p, 104, 96, 70); p.done()
p = P('dino', (250, 220, 120)); p.text(96, 96, 'RAWR', 56, (60, 140, 90), 170); p.done()
g = noise(SIZE, SIZE, 40, 40, 3)
save('LibMovePrint', arr(atlas) * (.95 + .07 * g)[..., None])

# ---------------------------------------------------------------- carton board, one printed cell per tile
N = 512; b = np.array((.86, .665, .44)) * (.90 + .16 * noise(N, N, 3, 40, 3))[..., None] * (.95 + .08 * noise(N, N, 60, 60, 2))[..., None]
im = Image.fromarray((np.clip(b, 0, 1) * 255).astype('uint8')); d = ImageDraw.Draw(im); ln = (150, 98, 56)
for a in range(0, N, 32):
    for q in (0, N - 5): d.rectangle((a + 4, q, a + 20, q + 4), fill=ln); d.rectangle((q, a + 4, q + 4, a + 20), fill=ln)
for x in (0, N):
    for y in (0, N): d.line((x - 34, y, x + 34, y), fill=(120, 74, 40), width=13); d.line((x, y - 34, x, y + 34), fill=(120, 74, 40), width=13)
save('LibBoxGrid', arr(im))

# ---------------------------------------------------------------- plaza: warm interlocking pavers
N = 1024; im = Image.new('RGB', (N, N), (168, 128, 104)); d = ImageDraw.Draw(im); tones = [(232, 196, 160), (222, 180, 146), (240, 208, 176), (214, 168, 138), (236, 190, 150)]; w = 128
for j in range(8):
    for i in range(-1, 5):
        x = i * 256 + (128 if j % 2 else 0); y = j * w; c = tones[((i % 4) * 7 + j * 5) % 5]
        for tx in (0, N, -N): d.rounded_rectangle((x + tx + 4, y + 4, x + tx + 251, y + w - 5), 14, fill=c); d.line((x + tx + 18, y + 9, x + tx + 238, y + 9), fill=tuple(min(255, v + 14) for v in c), width=4)
c = arr(im.filter(ImageFilter.GaussianBlur(.8))) * (.88 + .20 * poster(noise(N, N, 6, 6, 4), 5))[..., None] * (.96 + .07 * noise(N, N, 90, 90, 2))[..., None]
save('LibPaver', c)

# ---------------------------------------------------------------- tarp: cream canvas, market-bag stripes round the edge (one texture = one tarp)
N = 1024; im = Image.new('RGB', (N, N), (250, 242, 222)); d = ImageDraw.Draw(im)
def frame(a, b, c): d.rectangle((a, a, N - a, N - a), outline=c, width=b - a)
frame(0, 26, (206, 52, 48)); frame(26, 40, (250, 242, 222)); frame(40, 78, (38, 96, 170)); frame(78, 92, (250, 242, 222)); frame(92, 118, (44, 146, 96)); frame(130, 136, (206, 52, 48))
c = arr(im); xx, yy = np.meshgrid(np.arange(N), np.arange(N)); wv = .93 + .07 * (((xx // 6) + (yy // 6)) % 2) * (.6 + .4 * noise(N, N, 30, 30, 2))
save('LibTarp', c * wv[..., None] * (.93 + .10 * noise(N, N, 4, 4, 4))[..., None])

# ---------------------------------------------------------------- dorm facade: small glazed tiles, light so the tint decides the colour
N = 512; im = Image.new('RGB', (N, N), (176, 168, 158)); d = ImageDraw.Draw(im)
for j in range(16):
    for i in range(-1, 9):
        x = i * 64 + (32 if j % 2 else 0); v = rnd.randint(226, 252); c = (v, v - rnd.randint(2, 8), v - rnd.randint(8, 18)); d.rectangle((x + 2, j * 32 + 2, x + 61, j * 32 + 29), fill=c); d.line((x + 5, j * 32 + 5, x + 57, j * 32 + 5), fill=(255, 255, 255), width=2)
for j in range(16):  # wrap the shifted rows
    if j % 2: d.rectangle((N - 30, j * 32 + 2, N, j * 32 + 29), fill=im.getpixel((10, j * 32 + 14)))
save('LibFacade', arr(im.filter(ImageFilter.GaussianBlur(.6))) * (.92 + .10 * noise(N, N, 3, 3, 4))[..., None])

# ---------------------------------------------------------------- summer sky with big painted clouds and hills
W, H = 2048, 1024; yy = np.linspace(1, 0, H)[:, None] * np.ones((1, W)); sky = mix((.80, .93, .98), (.22, .56, .90), np.clip((yy - .22) * 1.5, 0, 1))
im = Image.fromarray((np.clip(sky, 0, 1) * 255).astype('uint8')); hz = int(H * .74)
def cloud(cx, cy, s, seed):
    q = random.Random(seed); lay = Image.new('L', (W, H), 0); ld = ImageDraw.Draw(lay); lo = Image.new('L', (W, H), 0); od = ImageDraw.Draw(lo)
    for k in range(15):
        t = q.uniform(-1, 1); r = s * (.62 - .40 * abs(t)) * q.uniform(.8, 1.15); x = cx + t * s * 1.9; y = cy - r * .55 - (1 - abs(t)) * s * q.uniform(0, .75)
        for dx in (-W, 0, W): ld.ellipse((x + dx - r, y - r, x + dx + r, y + r), fill=255); od.ellipse((x + dx - r * .95, y - r * 1.08, x + dx + r * .80, y + r * .70), fill=255)
    for dx in (-W, 0, W): ld.rectangle((cx + dx - s * 2, cy, cx + dx + s * 2, cy + s), fill=0)
    return lay.filter(ImageFilter.GaussianBlur(2)), lo.filter(ImageFilter.GaussianBlur(9))
for k, (x, y, s) in enumerate(((330, 560, 170), (900, 430, 120), (1420, 600, 200), (1880, 400, 105), (640, 690, 130), (1150, 700, 110))):
    a, b = cloud(x, y, s, k + 4); im.paste((190, 214, 236), (0, 0), a); im.paste((255, 253, 246), (0, 0), Image.fromarray((np.minimum(np.asarray(a), np.asarray(b))).astype('uint8')))
d = ImageDraw.Draw(im)
for k in range(9): x0 = k * W / 8 - 200; d.ellipse((x0, hz - 60 - 46 * (k % 3), x0 + 620, hz + 420), fill=(120, 176, 150) if k % 2 else (136, 190, 158))
d.rectangle((0, hz + 80, W, H), fill=(120, 176, 140))
save('LibMoveSky', arr(im.filter(ImageFilter.GaussianBlur(.8))))


# ---------------------------------------------------------------- HUD: six turning keys, check, cross, hint
def icon(name, draw, s=256):
    im = Image.new('RGBA', (s * 2, s * 2), (255, 255, 255, 0)); draw(ImageDraw.Draw(im), s * 2); im = im.resize((s, s), Image.LANCZOS); a = np.asarray(im) / 255.
    Image.fromarray((np.dstack([np.ones((s, s, 3)), a[..., 3]]) * 255).astype('uint8'), 'RGBA').save('tex/' + name + '.png')
WH = (255, 255, 255, 255)
def head(d, x, y, a, r): d.polygon([(x + r * math.cos(a), y + r * math.sin(a)), (x + r * .85 * math.cos(a + 2.4), y + r * .85 * math.sin(a + 2.4)), (x + r * .85 * math.cos(a - 2.4), y + r * .85 * math.sin(a - 2.4))], fill=WH)
def curve(d, f, n=40, w=34): d.line([f(t) for t in np.linspace(0, 1, n)], fill=WH, width=w, joint='curve')
def spin(q):  # a flat ring seen from above: turn about the vertical axis
    def go(d, s):
        f = lambda t: (s * .5 + q * s * .36 * math.cos(PI * (1.15 - 1.5 * t)), s * .52 + s * .20 * math.sin(PI * (1.15 - 1.5 * t))); f2 = lambda t: f(1 - t); curve(d, f, w=38); a = f(1.0); b = f(.93); head(d, *a, math.atan2(a[1] - b[1], a[0] - b[0]), s * .15)
        d.line((s * .5, s * .14, s * .5, s * .36), fill=WH, width=20); d.line((s * .5, s * .84, s * .5, s * .92), fill=WH, width=20)
    return go
def tip(ang):  # an arc falling over in a direction
    def go(d, s):
        c, n = math.cos(ang), math.sin(ang); R = lambda x, y: (s * .5 + x * c - y * n, s * .5 + x * n + y * c)
        f = lambda t: R(-s * .26 + s * .52 * math.sin(PI * .5 * t), s * .02 - s * .30 + s * .50 * (1 - math.cos(PI * .5 * t))); curve(d, f, w=38); a, b = f(1), f(.92); head(d, *a, math.atan2(a[1] - b[1], a[0] - b[0]), s * .15)
    return go
icon('LibTurnQ', spin(-1)); icon('LibTurnE', spin(1))
def roll(q):
    def go(d, s):
        f = lambda t: (s * .5 - q * s * .26 + q * s * .56 * math.sin(PI * .5 * t), s * .22 + s * .50 * (1 - math.cos(PI * .5 * t))); curve(d, f, w=38); a, b = f(1), f(.9); head(d, *a, PI / 2, s * .16); d.line((s * .5 - q * s * .26, s * .20, s * .5 - q * s * .26, s * .82), fill=(255, 255, 255, 120), width=22)
    return go
icon('LibTurnA', roll(-1)); icon('LibTurnD', roll(1))
def pitch(away):
    def go(d, s):  # an arrow going up and away, or coming down toward you
        if away: d.polygon([(s * .5, s * .12), (s * .74, s * .42), (s * .59, s * .42), (s * .66, s * .84), (s * .34, s * .84), (s * .41, s * .42), (s * .26, s * .42)], fill=WH)
        else: d.polygon([(s * .5, s * .90), (s * .82, s * .56), (s * .63, s * .56), (s * .58, s * .14), (s * .42, s * .14), (s * .37, s * .56), (s * .18, s * .56)], fill=WH)
    return go
icon('LibTurnW', pitch(True)); icon('LibTurnS', pitch(False))
icon('LibCheck', lambda d, s: d.line([(s * .18, s * .54), (s * .42, s * .76), (s * .84, s * .26)], fill=WH, width=int(s * .17), joint='curve'), 128)
icon('LibCross', lambda d, s: (d.line([(s * .24, s * .24), (s * .76, s * .76)], fill=WH, width=int(s * .17)), d.line([(s * .76, s * .24), (s * .24, s * .76)], fill=WH, width=int(s * .17))), 128)
# the rubber stamp as a mask, worn a little, printed on the lid by the level
sx, sy, sw, sh = REG['stamp']; a = np.asarray(atlas.crop((sx, sy, sx + sw, sy + sh)).convert('RGB')).astype(float)
red = np.clip((a[..., 0] - a[..., 1] - 60) / 90, 0, 1); rs = np.random.RandomState(3); wear = np.asarray(Image.fromarray((rs.rand(80, 80) * 255).astype('uint8')).resize((sw, sh), Image.BICUBIC)) / 255.
Image.fromarray((red * np.clip(.62 + wear * .9, 0, 1) * 255).astype('uint8')).convert('RGB').resize((512, 512), Image.LANCZOS).save('tex/LibMoveStamp.png')
print('moving textures done')
