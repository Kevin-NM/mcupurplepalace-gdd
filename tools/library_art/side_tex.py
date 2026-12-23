# Textures for level 16: a clean screen-printed street in navy line, coral, mustard, teal and cream.
# atlas of shop fronts, book pages and stationery, the cut through the ground, paving, bricks, the raw cardboard back with pencil notes, HUD icons
# python side_tex.py      writes into ./tex like the other texture scripts
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops
from textures import noise, save, poster
from side_print import REG, SIZE

PI = math.pi; K = 2
F = lambda size, bold=True: ImageFont.truetype('C:/Windows/Fonts/msjhbd.ttc' if bold else 'C:/Windows/Fonts/msjh.ttc', size)
def arr(im): return np.asarray(im.convert('RGB')) / 255.
NAVY = (32, 44, 92); CREAM = (255, 246, 224); WHITE = (255, 253, 246); CORAL = (242, 104, 76); DCOR = (206, 72, 56); MUST = (250, 188, 56); TEAL = (24, 160, 150); DTEAL = (12, 112, 116); SKY = (110, 196, 232); PINK = (250, 164, 178); MINT = (172, 230, 206); PURP = (124, 70, 190); LILAC = (190, 150, 236); KRAFT = (214, 172, 120); INK = (24, 32, 66)
atlas = Image.new('RGB', (SIZE, SIZE), CREAM)


class P:
    """one print: a small canvas with its own coordinates"""
    def __init__(s, name, bg, size=None): s.box = REG[name] if name else (0, 0, *size); s.x, s.y, s.w, s.h = s.box; s.im = Image.new('RGB', (s.w * K, s.h * K), bg); s.d = ImageDraw.Draw(s.im)
    def q(s, p): return [(a[0] * K, a[1] * K) for a in p]
    def rect(s, x0, y0, x1, y1, c, r=0, line=None, w=0): s.d.rounded_rectangle((x0 * K, y0 * K, x1 * K, y1 * K), r * K, fill=c, outline=line, width=int(w * K))
    def oval(s, x, y, rx, ry, c, line=None, w=0): s.d.ellipse(((x - rx) * K, (y - ry) * K, (x + rx) * K, (y + ry) * K), fill=c, outline=line, width=int(w * K))
    def poly(s, p, c, line=None, w=0):
        s.d.polygon(s.q(p), fill=c)
        if line: s.d.line(s.q(list(p) + [p[0], p[1]]), fill=line, width=int(w * K), joint='curve')
    def line(s, p, c, w): s.d.line(s.q(p), fill=c, width=int(w * K), joint='curve')
    def arc(s, x, y, rx, ry, a, b, c, w): s.d.arc(((x - rx) * K, (y - ry) * K, (x + rx) * K, (y + ry) * K), a, b, fill=c, width=int(w * K))
    def text(s, x, y, t, size, c, wide=None, bold=True, anchor='mm', stroke=0, sc=None):
        f = F(int(size * K), bold); wide = (wide or s.w - 12) * K
        while s.d.textlength(t, font=f) + 2 * stroke * K > wide and f.size > 8: f = F(f.size - 1, bold)
        s.d.text((x * K, y * K), t, font=f, fill=c, anchor=anchor, stroke_width=int(stroke * K), stroke_fill=sc)
    def tall(s, x, y, t, size, c, step=1.14):
        for i, ch in enumerate(t): s.text(x, y + i * size * step, ch, size, c, 4 * size)
    def dots(s, x0, y0, x1, y1, c, gap=18, r=3):
        for j in range(int((y1 - y0) / gap) + 1):
            for i in range(int((x1 - x0) / gap) + 1):
                x, y = x0 + (i + .5 * (j % 2)) * gap, y0 + j * gap
                if x <= x1 - r and y <= y1 - r: s.oval(x, y, r, r, c)
    def star(s, x, y, r, c, n=5, k=.45, turn=0): s.poly([(x + (r if i % 2 == 0 else r * k) * math.sin(i * PI / n + turn), y - (r if i % 2 == 0 else r * k) * math.cos(i * PI / n + turn)) for i in range(2 * n)], c)
    def out(s): return s.im.resize((s.w, s.h), Image.LANCZOS)
    def done(s): atlas.paste(s.out(), (s.x, s.y))


def awning(p, x0, x1, y, h, a, b, n=8):
    w = (x1 - x0) / n
    for i in range(n): c = a if i % 2 == 0 else b; p.rect(x0 + i * w, y, x0 + (i + 1) * w, y + h, c); p.oval(x0 + (i + .5) * w, y + h, w / 2, w * .42, c)
    p.line([(x0, y), (x1, y)], NAVY, 5)
def window(p, x, y, w, h, c=SKY, cross=True):
    p.rect(x, y, x + w, y + h, NAVY, 4); p.rect(x + 5, y + 5, x + w - 5, y + h - 5, c, 2); p.poly([(x + w * .30, y + 5), (x + w * .52, y + 5), (x + 5 + w * .10, y + h - 5), (x + 5, y + h - 5), (x + 5, y + h * .62)], tuple(min(255, v + 34) for v in c))
    if cross: p.line([(x + w / 2, y), (x + w / 2, y + h)], NAVY, 4)
def grille(p, x, y, w, h):
    """the iron window cage of every Taiwanese street"""
    window(p, x + 6, y + 6, w - 12, h - 12)
    for i in range(6): p.line([(x + w * i / 5, y), (x + w * i / 5, y + h)], WHITE, 3)
    for j in range(3): p.line([(x, y + h * j / 2), (x + w, y + h * j / 2)], WHITE, 4)
def aircon(p, x, y): p.rect(x, y, x + 58, y + 38, WHITE, 5, NAVY, 4); p.oval(x + 20, y + 19, 12, 12, MINT, NAVY, 3); [p.line([(x + 38, y + 10 + k * 8), (x + 51, y + 10 + k * 8)], NAVY, 2.5) for k in range(3)]


# ---------------------------------------------------------------- shop fronts
p = P('shopA', MUST); W, H = 330, 720; p.dots(16, 20, 314, 420, (255, 208, 96), 26, 5); grille(p, 34, 44, 118, 100); grille(p, 180, 44, 118, 100); aircon(p, 136, 166)
p.rect(14, 226, 316, 330, NAVY, 10); p.rect(22, 234, 308, 322, CORAL, 6); p.text(165, 277, '文具行', 78, CREAM, 270); awning(p, 14, 316, 344, 42, WHITE, TEAL)
p.rect(22, 416, 308, 720, NAVY); p.rect(30, 420, 196, 716, (255, 226, 150)); p.rect(204, 420, 300, 720, DTEAL); window(p, 214, 436, 76, 150, (150, 220, 226), False); p.oval(218, 640, 7, 7, MUST)
for j in range(3):
    p.line([(30, 500 + j * 72), (196, 500 + j * 72)], NAVY, 5); r = random.Random(j)
    for i in range(7): x = 40 + i * 22; h = r.uniform(30, 56); c = r.choice((CORAL, TEAL, SKY, PINK, WHITE, PURP)); p.rect(x, 498 + j * 72 - h, x + 15, 498 + j * 72, c, 3); p.poly([(x, 498 + j * 72 - h), (x + 15, 498 + j * 72 - h), (x + 7.5, 484 + j * 72 - h)], CREAM)
p.done()
p = P('shopB', CORAL); W, H = 340, 820; [p.line([(0, 30 + k * 34), (340, 30 + k * 34)], DCOR, 3) for k in range(9)]; grille(p, 30, 40, 126, 108); grille(p, 186, 40, 126, 108); grille(p, 30, 186, 126, 108); aircon(p, 220, 220)
p.rect(12, 330, 328, 436, NAVY, 10); p.rect(20, 338, 320, 428, WHITE, 6); p.text(170, 381, '早安蛋餅', 66, DCOR, 284); awning(p, 12, 328, 452, 46, DCOR, WHITE); p.rect(20, 528, 320, 820, NAVY); p.rect(28, 532, 312, 690, (255, 232, 170)); p.rect(28, 698, 312, 816, TEAL)
for k, t in enumerate(('蛋餅 30', '飯糰 35', '豆漿 20')): p.rect(38 + k * 92, 544, 124 + k * 92, 580, WHITE, 4, NAVY, 3); p.text(81 + k * 92, 562, t, 19, NAVY, 78)
p.oval(96, 664, 48, 18, NAVY); p.oval(96, 658, 44, 16, (250, 206, 96)); p.oval(90, 656, 16, 7, WHITE); p.oval(90, 655, 7, 4, MUST); p.rect(196, 610, 236, 688, WHITE, 6, NAVY, 4); p.rect(246, 610, 286, 688, (250, 226, 180), 6, NAVY, 4)
for k in range(3): p.arc(80 + k * 16, 624, 7, 12, 90, 270, WHITE, 4)
p.star(170, 757, 38, MUST); p.done()
p = P('shopC', SKY); [p.poly([(i * 68 - 40, 0), (i * 68 - 6, 0), (i * 68 + 34, 320), (i * 68, 320)], (134, 208, 238)) for i in range(7)]; grille(p, 28, 40, 126, 108); window(p, 190, 46, 116, 96, (255, 224, 140)); aircon(p, 60, 214); grille(p, 186, 186, 126, 108)
p.rect(12, 330, 328, 436, NAVY, 10); p.rect(20, 338, 320, 428, MUST, 6); p.text(170, 381, '影印輸出', 66, NAVY, 284); awning(p, 12, 328, 452, 46, NAVY, WHITE); p.rect(20, 528, 320, 820, NAVY); p.rect(28, 532, 312, 816, WHITE)
p.rect(52, 640, 200, 800, MINT, 10, NAVY, 6); p.rect(46, 612, 206, 646, NAVY, 8); p.rect(70, 666, 150, 676, NAVY); p.rect(70, 690, 182, 730, WHITE, 4, NAVY, 4); p.rect(226, 580, 296, 660, CORAL, 4, NAVY, 5); p.text(261, 620, 'A4', 34, WHITE, 60); p.text(116, 572, '一張一元', 30, DCOR, 150); [p.rect(232, 690 + k * 26, 292, 706 + k * 26, (PINK, MUST, TEAL)[k], 3, NAVY, 3) for k in range(3)]; p.done()

# ---------------------------------------------------------------- pages of a picture book, read from the bottom up
def page(name, bg, draw): p = P(name, bg); draw(p, p.w, p.h); p.done()
def rays(p, x, y, c, n=14, r=700):
    for k in range(n): a = 2 * PI * k / n; b = a + PI / n; p.poly([(x, y), (x + r * math.cos(a), y + r * math.sin(a)), (x + r * math.cos(b), y + r * math.sin(b))], c)
def sun(p, W, H):
    rays(p, W / 2, 330, (255, 206, 92)); p.oval(W / 2, 330, 78, 78, CORAL, NAVY, 7); p.oval(W / 2 - 24, 320, 7, 10, NAVY); p.oval(W / 2 + 24, 320, 7, 10, NAVY); p.arc(W / 2, 336, 24, 22, 20, 160, NAVY, 7)
    for k in range(4): p.oval(20 + k * 58, 720, 58, 70, (TEAL, DTEAL)[k % 2]); p.rect(0, 730, W, H, DTEAL)
    p.text(W / 2, 140, '日', 110, NAVY, W); p.dots(16, 770, W - 10, 980, TEAL, 30, 6)
page('page1', MUST, sun)
def rain(p, W, H):
    for k in range(40): x = (k * 47) % W; y = 380 + (k * 83) % 580; p.line([(x, y), (x - 14, y + 44)], WHITE, 6)
    for x, y, r in ((70, 330, 58), (130, 300, 66), (180, 336, 46)): p.oval(x, y, r + 7, r + 7, NAVY)
    for x, y, r in ((70, 330, 58), (130, 300, 66), (180, 336, 46)): p.oval(x, y, r, r, WHITE)
    p.text(W / 2, 130, '雨', 120, WHITE, W); u = 700; p.poly([(W / 2 - 88, u), (W / 2 + 88, u), (W / 2 + 60, u - 74), (W / 2, u - 104), (W / 2 - 60, u - 74)], CORAL, NAVY, 7); p.line([(W / 2, u), (W / 2, u + 120), (W / 2 + 26, u + 132)], NAVY, 9)
page('page2', TEAL, rain)
def cat(p, W, H):
    p.dots(10, 240, W, 980, (255, 188, 198), 32, 7); p.text(W / 2, 130, '貓', 120, NAVY, W); y = 560
    p.poly([(36, y - 60), (46, y - 156), (98, y - 104), (128, y - 104), (180, y - 156), (190, y - 60), (200, 1000), (26, 1000)], NAVY); p.oval(W / 2, y - 20, 84, 90, NAVY)
    for q in (-1, 1): p.oval(W / 2 + q * 34, y - 34, 19, 22, MUST); p.oval(W / 2 + q * 34, y - 34, 6, 18, INK); [p.line([(W / 2 + q * 30, y + 6 + 8 * k), (W / 2 + q * 88, y + 14 * k - 2)], WHITE, 4) for k in range(2)]
    p.poly([(W / 2 - 10, y - 4), (W / 2 + 10, y - 4), (W / 2, y + 8)], CORAL); p.oval(W / 2, 830, 60, 110, WHITE)
page('page3', PINK, cat)
def moon(p, W, H):
    r = random.Random(3); [p.star(r.uniform(14, W - 14), r.uniform(230, 760), r.uniform(6, 14), MUST) for _ in range(20)]; p.oval(W / 2, 420, 84, 84, MUST); p.oval(W / 2 + 38, 396, 74, 74, NAVY); p.text(W / 2, 130, '月', 120, CREAM, W)
    for k in range(5): x = k * 48; h = (90, 160, 120, 200, 130)[k]; p.rect(x, 1000 - h, x + 44, 1000, (52, 70, 130)); [p.rect(x + 9 + 16 * (i % 2), 1000 - h + 16 + 26 * (i // 2), x + 19 + 16 * (i % 2), 1000 - h + 30 + 26 * (i // 2), MUST) for i in range(6)]
page('page4', NAVY, moon)
def end(p, W, H): [p.poly([(0, 260 + k * 120), (W, 180 + k * 120), (W, 240 + k * 120), (0, 320 + k * 120)], CORAL) for k in range(7)]; p.rect(0, 0, W, 220, CORAL); p.text(W / 2, 120, '摺', 104, CREAM, W)
page('page5', CREAM, end)

# ---------------------------------------------------------------- stationery bridges (front edge and top), 100 pixels per metre
p = P('ruler', MUST); [p.line([(8 + k * 12.4, 0), (8 + k * 12.4, 28 if k % 10 == 0 else 20 if k % 5 == 0 else 12)], NAVY, 2.6) for k in range(61)]; [p.text(8 + k * 124 + 14, 35, str(k), 17, NAVY, 40) for k in range(6)]; p.done()
p = P('rulertop', (255, 206, 92)); p.rect(0, 0, 760, 12, MUST); [p.line([(8 + k * 12.4, 0), (8 + k * 12.4, 46 if k % 10 == 0 else 34 if k % 5 == 0 else 20)], NAVY, 3) for k in range(61)]; [p.text(8 + k * 124 + 20, 66, str(k), 34, NAVY, 50) for k in range(6)]; p.oval(716, 100, 20, 20, CREAM, NAVY, 4); p.text(360, 120, '側門文具 15 cm', 26, DCOR, 400); p.done()
p = P('pencil', TEAL); p.rect(0, 15, 760, 32, (56, 190, 176)); p.rect(0, 0, 70, 48, PINK); p.rect(62, 0, 88, 48, (200, 206, 214)); p.poly([(650, 0), (760, 0), (760, 48), (650, 48), (666, 36), (650, 24), (666, 12)], (250, 214, 160)); p.poly([(736, 14), (760, 24), (760, 24), (736, 34)], NAVY); p.done()
p = P('penciltop', TEAL); p.rect(0, 50, 760, 104, (56, 190, 176)); p.rect(0, 0, 70, 154, PINK); p.rect(62, 0, 88, 154, (200, 206, 214)); p.poly([(650, 0), (760, 0), (760, 154), (650, 154), (672, 128), (650, 103), (672, 77), (650, 51), (672, 26)], (250, 214, 160)); p.poly([(728, 52), (760, 66), (760, 88), (728, 102)], NAVY); p.text(330, 77, 'MCU  2B', 42, CREAM, 300); p.done()
p = P('eraser', WHITE); p.rect(110, 0, 410, 48, SKY); p.rect(110, 0, 150, 48, NAVY); p.rect(370, 0, 410, 48, NAVY); p.text(260, 23, '橡皮擦', 32, NAVY, 200); p.done()
p = P('erasertop', WHITE); p.rect(110, 0, 410, 154, SKY); p.rect(110, 0, 150, 154, NAVY); p.rect(370, 0, 410, 154, NAVY); p.text(260, 77, '擦掉紫霧', 50, WHITE, 200); p.dots(20, 20, 100, 140, (226, 232, 238), 24, 5); p.done()

# ---------------------------------------------------------------- bits of the street
p = P('plate', NAVY); p.rect(10, 10, 990, 160, NAVY, 12, MUST, 7); p.oval(92, 85, 52, 52, CREAM); p.text(92, 84, '銘', 60, NAVY, 90); p.text(560, 84, '銘傳大學　側門', 108, CREAM, 800); p.done()
p = P('shutter', (196, 206, 216)); [p.rect(0, k * 30, 360, k * 30 + 5, (150, 162, 180)) for k in range(12)]; [p.rect(0, k * 30 + 5, 360, k * 30 + 11, (224, 232, 238)) for k in range(12)]; p.oval(180, 176, 92, 92, MUST, NAVY, 9); p.oval(180, 152, 25, 25, NAVY); p.poly([(170, 160), (190, 160), (206, 226), (154, 226)], NAVY); p.rect(90, 294, 270, 340, WHITE, 8, NAVY, 5); p.text(180, 316, '要用鑰匙', 34, DCOR, 160); p.done()
p = P('desk', (236, 170, 96)); p.rect(0, 0, 240, 22, (250, 200, 130)); [p.rect(16, 36 + k * 58, 224, 84 + k * 58, (246, 190, 116), 5, NAVY, 4) for k in range(3)]; [p.oval(120, 60 + k * 58, 9, 9, NAVY) for k in range(3)]; p.done()
p = P('cart', WHITE); awning(p, 0, 320, 0, 26, CORAL, CREAM, 10); p.rect(16, 52, 304, 124, (255, 226, 150), 4, NAVY, 5); p.text(160, 88, '現煎蛋餅', 50, DCOR, 250); p.rect(16, 134, 304, 164, TEAL, 3)
for x in (70, 250): p.oval(x, 172, 27, 27, NAVY); p.oval(x, 172, 13, 13, MUST)
p.done()
p = P('sign', DTEAL); p.rect(5, 5, 355, 69, DTEAL, 6, CREAM, 4); p.text(150, 36, '側門', 50, CREAM, 200); p.poly([(236, 26), (290, 26), (290, 12), (336, 37), (290, 62), (290, 48), (236, 48)], MUST); p.done()
p = P('awning', WHITE); [p.rect(k * 40, 0, k * 40 + 20, 74, CORAL) for k in range(9)]; p.done()
p = P('shelf', (236, 170, 96)); p.rect(0, 0, 480, 12, (252, 208, 140)); [p.line([(k * 60 + 10, 22 + 6 * (k % 2)), (k * 60 + 50, 24 + 6 * (k % 2))], (206, 136, 72), 4) for k in range(8)]; p.done()
p = P('swing', DCOR); p.rect(0, 0, 480, 26, CORAL); [p.poly([(k * 40, 26), (k * 40 + 20, 26), (k * 40 - 20, 100), (k * 40 - 40, 100)], MUST) for k in range(14)]; p.done()
p = P('pole', (206, 210, 214)); [p.rect(0, k * 47, 100, k * 47 + 8, (170, 176, 186)) for k in range(3)]; p.done()
p = P('post1', WHITE); p.rect(4, 4, 136, 186, WHITE, 0, CORAL, 6); p.text(70, 34, '租屋', 40, DCOR, 110); p.poly([(30, 96), (70, 60), (110, 96)], CORAL); p.rect(42, 96, 98, 136, MUST); [p.line([(20 + k * 14, 150), (20 + k * 14, 186)], NAVY, 2) for k in range(8)]; p.done()
p = P('post2', MINT); p.rect(4, 4, 136, 186, MINT, 0, DTEAL, 6); p.text(70, 32, '尋貓', 38, DTEAL, 110); p.oval(70, 104, 38, 34, NAVY); p.poly([(36, 92), (38, 54), (62, 74)], NAVY); p.poly([(104, 92), (102, 54), (78, 74)], NAVY); [p.oval(70 + q * 15, 100, 7, 9, MUST) for q in (-1, 1)]; p.text(70, 162, '名叫摺摺', 21, NAVY, 110); p.done()
p = P('booth', TEAL); p.rect(0, 0, 260, 60, NAVY); p.text(130, 29, '警衛室', 42, CREAM, 220); window(p, 24, 84, 212, 130, (190, 232, 236), False); p.oval(130, 190, 44, 52, NAVY); p.oval(130, 156, 30, 30, (246, 206, 160)); p.rect(98, 118, 162, 142, NAVY, 8); p.rect(90, 138, 170, 146, NAVY, 3); [p.oval(130 + q * 11, 158, 4, 5, NAVY) for q in (-1, 1)]; p.rect(24, 200, 236, 216, NAVY); p.rect(40, 240, 220, 360, DTEAL, 6, CREAM, 4); p.text(130, 300, '歡迎回來', 38, CREAM, 160); p.done()
p = P('route', CREAM); p.rect(8, 8, 372, 372, CREAM, 12, NAVY, 7); p.text(190, 46, '摺紙街區圖', 42, NAVY, 320); p.poly([(50, 90), (190, 90), (190, 340), (50, 340)], (255, 226, 150), NAVY, 5); p.poly([(190, 90), (330, 120), (330, 310), (190, 340)], MINT, NAVY, 5); p.text(120, 215, '平', 74, CORAL, 100); p.text(262, 215, '立', 74, DTEAL, 100); p.done()
p = P('house', CREAM); [p.poly([(0, k * 46), (60, k * 46 - 30), (60, k * 46 - 8), (0, k * 46 + 22)], CORAL) for k in range(12)]; p.done()
p = P('stripe', MUST); [p.rect(k * 60, 0, k * 60 + 30, 460, CREAM) for k in range(5)]; p.done()
p = P('roof', DCOR)
for j in range(4):
    for i in range(20): p.oval(i * 30 + 15 * (j % 2), j * 26, 16, 24, (CORAL, DCOR)[(i + j) % 2], NAVY, 2.5)
p.done()
p = P('notice', WHITE); p.rect(4, 4, 276, 186, WHITE, 8, NAVY, 6); p.text(140, 48, '小心薄牆', 50, DCOR, 240); p.text(140, 104, '正面很大', 34, NAVY, 230); p.text(140, 146, '側面很薄', 34, NAVY, 230); p.done()
p = P('fence', MINT); [p.rect(k * 40 + 6, 20, k * 40 + 18, 200, NAVY) for k in range(14)]; p.rect(0, 30, 560, 44, NAVY); p.rect(0, 160, 560, 174, NAVY); p.done()
p = P('arrow', KRAFT); p.poly([(30, 76), (230, 76), (230, 26), (370, 100), (230, 174), (230, 124), (30, 124)], (250, 232, 200), NAVY, 7); p.done()
p = P('kidA', SKY); p.done()
# the wheel: a paper cog of fog that grins
p = P('wheel', PURP); W = 225
p.im.paste((96, 48, 156), (0, 0, p.w * K, p.h * K)); [p.arc(W, W, 214 - k * 30, 214 - k * 30, k * 40, k * 40 + 300, (150, 92, 214), 9) for k in range(4)]; p.oval(W, W, 150, 150, PURP, INK, 7)
for q in (-1, 1): p.poly([(W + q * 22, W - 22), (W + q * 96, W - 72), (W + q * 90, W - 8), (W + q * 44, W + 4)], (255, 240, 130), INK, 6); p.oval(W + q * 58, W - 24, 11, 14, INK)
p.poly([(W - 92, W + 34), (W + 92, W + 34), (W + 58, W + 98), (W - 58, W + 98)], INK); [p.poly([(W - 88 + k * 30, W + 35), (W - 62 + k * 30, W + 35), (W - 75 + k * 30, W + 62)], CREAM) for k in range(6)]; [p.poly([(W - 56 + k * 28, W + 97), (W - 32 + k * 28, W + 97), (W - 44 + k * 28, W + 74)], CREAM) for k in range(4)]; p.done()
a = arr(atlas); save('LibFoldPrint', a * (.965 + .05 * noise(SIZE, SIZE, 90, 90, 3))[..., None])

# ---------------------------------------------------------------- the cut through the ground, 8 m wide and 7 m deep, repeats sideways
W, H = 1024, 896; p = P(None, (238, 150, 96), (W, H)); r = random.Random(5); wave = lambda y, a, f, ph: [(x, y + a * math.sin(2 * PI * f * x / W + ph)) for x in range(0, W + 1, 8)]
def layer(y, a, f, ph, c): e = wave(y, a, f, ph); p.poly(e + [(W, H), (0, H)], c); p.line(e, NAVY, 5)
p.rect(0, 0, W, 40, (226, 226, 220)); [p.line([(k * 64, 0), (k * 64, 40)], (170, 176, 186), 3) for k in range(17)]; p.rect(0, 40, W, 46, NAVY)
for k in range(46): x, y = r.uniform(20, W - 20), r.uniform(64, 176); s = r.uniform(5, 11); p.poly([(x - s, y), (x, y - s), (x + s, y), (x, y + s)], (252, 184, 128))
layer(210, 16, 2, .4, MUST); p.dots(10, 250, W - 6, 380, (255, 212, 110), 30, 5); layer(400, 20, 3, 2, TEAL)
for j in range(3):
    for i in range(16): p.arc(i * 64 + 32 * (j % 2), 460 + j * 34, 20, 13, 180, 360, (60, 186, 174), 5)
layer(566, 16, 2, 4, (58, 78, 146)); r = random.Random(9); [p.star(r.uniform(10, W - 10), r.uniform(610, 880), r.uniform(4, 8), (110, 134, 200), 4, .3) for _ in range(46)]
# things people lost in the ground
def pipe(x, y, w): p.rect(x, y - 17, x + w, y + 17, WHITE, 0, NAVY, 5); [p.rect(q - 9, y - 24, q + 9, y + 24, CORAL, 4, NAVY, 5) for q in (x, x + w)]
pipe(120, 112, 210); p.rect(596, 86, 700, 142, (206, 136, 72), 6, NAVY, 5); p.rect(638, 104, 658, 124, MUST, 3, NAVY, 4)
p.line([(420, 318), (500, 300)], NAVY, 24); p.line([(420, 318), (500, 300)], WHITE, 14); [p.oval(x, y, 13, 13, WHITE, NAVY, 5) for x, y in ((414, 310), (420, 330), (498, 290), (506, 308))]; p.line([(424, 317), (496, 301)], WHITE, 12)
p.oval(830, 312, 40, 40, CREAM, NAVY, 5); [p.arc(830, 312, 30 - k * 9, 30 - k * 9, 20 + k * 50, 330 + k * 50, CORAL, 6) for k in range(3)]
p.poly([(230, 488), (262, 462), (300, 474), (300, 502), (262, 514)], PINK, NAVY, 5); p.poly([(300, 488), (330, 468), (330, 508)], PINK, NAVY, 5); p.oval(256, 484, 5, 5, NAVY)
p.rect(700, 474, 790, 520, CREAM, 4, NAVY, 5); p.text(745, 496, '時光', 27, NAVY, 76); save('LibFoldEarth', arr(p.out()) * (.965 + .05 * noise(H, W, 60, 60, 3))[..., None])

# ---------------------------------------------------------------- paving 4 x 4 m: cream slabs in a woven pattern with small inlays
N = 512; p = P(None, (250, 238, 208), (N, N)); C = 128
for j in range(4):
    for i in range(4):
        x, y = i * C, j * C; c = ((252, 240, 212), (244, 228, 192))[(i + j) % 2]; p.rect(x, y, x + C, y + C, c); s = 30; m = (x + C / 2, y + C / 2)
        if (i + j) % 2: [p.line([(x + 14 + k * 20, y + 14), (x + 14 + k * 20, y + C - 14)], (232, 210, 166), 5) for k in range(6)]
        else: p.poly([(m[0], m[1] - s), (m[0] + s, m[1]), (m[0], m[1] + s), (m[0] - s, m[1])], (250, 196, 150) if i % 2 else (160, 218, 204))
        p.rect(x, y, x + C, y + 3, (214, 192, 156)); p.rect(x, y, x + 3, y + C, (214, 192, 156))
save('LibFoldTop', arr(p.out()) * (.97 + .05 * noise(N, N, 40, 40, 3))[..., None])

# ---------------------------------------------------------------- brick 4 x 4 m
p = P(None, (255, 226, 196), (N, N)); r = random.Random(2); bh = 32; bw = 64
for j in range(16):
    for i in range(-1, 9): x = i * bw + (bw / 2 if j % 2 else 0); c = random.Random((i % 8) * 31 + j * 7).choice(((240, 112, 84), (232, 98, 74), (246, 128, 96), (222, 88, 70))); p.rect(x + 2.5, j * bh + 2.5, x + bw - 2.5, j * bh + bh - 2.5, c, 3)
save('LibFoldBrick', arr(p.out()) * (.96 + .07 * noise(N, N, 50, 50, 3))[..., None])

# ---------------------------------------------------------------- the back of everything: raw cardboard with tape, pencil lines and notes to self, 8 x 8 m
N = 1024; g = noise(N, N, 200, 8, 2); base = np.array(KRAFT) / 255.; a = base * (.93 + .10 * noise(N, N, 9, 9, 4) + .05 * g)[..., None]; im = Image.fromarray((np.clip(a, 0, 1) * 255).astype('uint8')).resize((N * K, N * K), Image.LANCZOS); p = P(None, KRAFT, (N, N)); p.im = im; p.d = ImageDraw.Draw(im); PEN = (120, 92, 74); r = random.Random(6)
for k in range(9): p.line([(0, k * 128 + 6), (N, k * 128 + 6)], (196, 152, 102), 2.5); p.line([(k * 128 + 6, 0), (k * 128 + 6, N)], (196, 152, 102), 2.5)
def tape(x, y, w, h): p.rect(x, y, x + w, y + h, (240, 220, 170)); p.line([(x, y + h * .3), (x + w, y + h * .3)], (248, 234, 196), 4)
tape(60, 120, 190, 46); tape(660, 560, 46, 210); tape(380, 860, 220, 46)
for x, y, t, s in ((250, 330, '這面朝裡', 54), (700, 210, '繞過來了？', 50), (250, 700, '薄薄的', 54), (780, 880, '小心輕放', 48)): p.text(x, y, t, s, PEN, 320)
for x, y in ((560, 420), (140, 480), (860, 420)): p.line([(x - 40, y + 30), (x - 6, y - 24), (x + 40, y + 34), (x - 40, y + 30)], PEN, 5)
p.arc(500, 640, 62, 62, 0, 330, PEN, 5); p.line([(420, 200), (540, 200)], PEN, 5); p.line([(420, 188), (420, 212)], PEN, 5); p.line([(540, 188), (540, 212)], PEN, 5); save('LibFoldBack', arr(p.out()))

# ---------------------------------------------------------------- HUD: flat and standing, key, crane
def icon(name, draw, s=256): im = Image.new('RGBA', (s * 2, s * 2), (255, 255, 255, 0)); draw(ImageDraw.Draw(im), 2); im.resize((s, s), Image.LANCZOS).save('tex/' + name + '.png')
def poly(d, s, pts, c, w=0, line=(*NAVY, 255)):
    q = [(x * s, y * s) for x, y in pts]; d.polygon(q, fill=c)
    if w: d.line(q + q[:2], fill=line, width=int(w * s), joint='curve')
def flat(d, s): d.rounded_rectangle((30 * s, 50 * s, 226 * s, 206 * s), 16 * s, fill=(*NAVY, 255)); d.rounded_rectangle((42 * s, 62 * s, 214 * s, 194 * s), 8 * s, fill=(255, 224, 140, 255)); d.rectangle((42 * s, 150 * s, 214 * s, 186 * s), fill=(*CORAL, 255)); d.rectangle((96 * s, 112 * s, 150 * s, 150 * s), fill=(*TEAL, 255)); d.ellipse((164 * s, 76 * s, 196 * s, 108 * s), fill=(*CORAL, 255))
def deep(d, s): poly(d, s, [(128, 24), (222, 72), (128, 120), (34, 72)], (255, 224, 140, 255), 12); poly(d, s, [(34, 72), (128, 120), (128, 232), (34, 182)], (*TEAL, 255), 12); poly(d, s, [(222, 72), (128, 120), (128, 232), (222, 182)], (*CORAL, 255), 12)
def key(d, s):
    for g, c in ((9, (*NAVY, 255)), (0, (*MUST, 255))):
        d.ellipse(((24 - g) * s, (74 - g) * s, (128 + g) * s, (178 + g) * s), fill=c); d.rectangle(((116 - g) * s, (112 - g) * s, (232 + g) * s, (138 + g) * s), fill=c); d.rectangle(((186 - g) * s, (130 - g) * s, (204 + g) * s, (176 + g) * s), fill=c); d.rectangle(((214 - g) * s, (130 - g) * s, (232 + g) * s, (166 + g) * s), fill=c)
    d.ellipse((54 * s, 104 * s, 98 * s, 148 * s), fill=(*NAVY, 255))
def crane(d, s): poly(d, s, [(128, 150), (18, 60), (100, 176)], (250, 164, 178, 255), 9); poly(d, s, [(128, 150), (158, 26), (184, 150)], (255, 206, 212, 255), 9); poly(d, s, [(100, 176), (128, 120), (184, 150), (150, 206)], (242, 104, 130, 255), 9); poly(d, s, [(176, 158), (232, 96), (246, 116), (216, 118), (184, 176)], (250, 164, 178, 255), 9)
icon('LibFoldFlat', flat); icon('LibFoldDeep', deep); icon('LibFoldKey', key); icon('LibFoldCrane', crane)


# ================================================================ the second sheet: pages two to four
from side_print import REG2
atlas2 = Image.new('RGB', (SIZE, SIZE), CREAM)
class Q(P):
    def __init__(s, name, bg): REG[name] = REG2[name]; super().__init__(name, bg); del REG[name]
    def done(s): atlas2.paste(s.out(), (s.x, s.y))
DEEPN = (30, 32, 84); INDIGO = (52, 52, 124); NEON = (255, 122, 150)
def face(p, x, y, r, c=INK, look=(0, 0), smile=True):
    for q in (-1, 1): p.oval(x + q * r * .42, y, r * .22, r * .28, WHITE, c, 3); p.oval(x + q * r * .42 + look[0], y + 2 + look[1], r * .10, r * .15, c)
    p.arc(x, y + r * .34, r * .24, r * .20, 20 if smile else 200, 160 if smile else 340, c, 5)
p = Q('stall', INDIGO); [p.oval(24 + k * 44, 26 + 10 * math.sin(k * 1.1), 13, 17, (CORAL, MUST, NEON)[k % 3], INK, 3) for k in range(9)]; p.rect(16, 66, 384, 200, INK, 14); p.rect(26, 76, 374, 190, CORAL, 10); p.text(200, 132, '蚵仔煎', 104, CREAM, 330)
p.rect(40, 216, 180, 330, MUST, 8, INK, 6); p.text(110, 272, '夜市', 54, INK, 126); p.rect(200, 216, 360, 330, TEAL, 8, INK, 6); p.text(280, 254, '加蛋', 42, CREAM, 140); p.text(280, 302, '不加價', 34, MUST, 140); awning(p, 10, 390, 352, 50, NEON, CREAM, 8)
p.rect(24, 436, 376, 733, INK); p.rect(34, 440, 366, 580, (255, 224, 150)); [p.oval(90 + k * 74, 548, 30, 13, INK) for k in range(4)]; [p.oval(90 + k * 74, 543, 26, 11, (250, 206, 96)) for k in range(4)]; [p.arc(90 + k * 74 + j * 14, 500, 6, 14, 90, 270, WHITE, 4) for k in range(4) for j in (0, 1)]
p.rect(34, 590, 366, 729, CORAL); [p.rect(34 + k * 42, 590, 55 + k * 42, 729, DCOR) for k in range(8)]; p.rect(110, 624, 290, 696, CREAM, 10, INK, 5); p.text(200, 660, '現點現煎', 36, DCOR, 160); p.done()
p = Q('idol', SKY); rays(p, 165, 300, (150, 214, 240), 16); p.text(165, 60, '大明星', 76, CREAM, 300, stroke=5, sc=NAVY); p.poly([(60, 748), (76, 470), (110, 400), (220, 400), (254, 470), (270, 748)], CORAL, NAVY, 7); p.oval(165, 270, 104, 112, (196, 150, 240), NAVY, 7)
[p.oval(165 + q * 78, 176, 30, 34, (196, 150, 240), NAVY, 7) for q in (-1, 1)]; p.rect(72, 232, 158, 288, INK, 16); p.rect(172, 232, 258, 288, INK, 16); p.line([(150, 250), (180, 250)], INK, 9); [p.line([(x, 244), (x + 22, 276)], WHITE, 6) for x in (88, 188)]; p.arc(165, 312, 34, 30, 15, 165, INK, 7); p.star(165, 520, 52, MUST); p.text(165, 660, '其實很薄', 50, CREAM, 180)
for k in range(5): p.star(40 + k * 62, 122 + 14 * (k % 2), 12, MUST)
p.done()
def advert(name, bg, big, small, pic): p = Q(name, bg); W, H = p.w, p.h; p.rect(8, 8, W - 8, H - 8, bg, 8, CREAM, 6); pic(p, W, H); p.text(W / 2, 70, big, 62, CREAM, W - 30, stroke=3, sc=NAVY); p.text(W / 2, H - 44, small, 30, CREAM, W - 30); p.done()
advert('adA', DTEAL, '搭車', '請往背面走', lambda p, W, H: (p.rect(40, 150, W - 40, 350, MUST, 22, NAVY, 7), p.rect(58, 176, W - 58, 250, SKY, 8, NAVY, 5), [p.oval(x, 356, 20, 20, NAVY) for x in (74, W - 74)], p.rect(58, 276, 90, 300, CREAM, 4), p.rect(W - 90, 276, W - 58, 300, CREAM, 4)))
advert('adB', PURP, '月臺', '前面沒路了嗎', lambda p, W, H: (p.oval(W / 2, 230, 74, 74, MUST, NAVY, 7), p.oval(W / 2 + 32, 208, 62, 62, PURP), [p.star(40 + k * 34, 330 + 22 * (k % 2), 11, MUST) for k in range(5)]))
p = Q('adC', CORAL); p.rect(8, 8, 432, 272, CORAL, 10, CREAM, 6); p.text(220, 96, '紙上捷運', 92, CREAM, 390); p.rect(40, 164, 400, 232, NAVY, 30); [p.oval(76 + k * 72, 198, 17, 17, (MUST, CREAM)[k % 2]) for k in range(5)]; p.done()
p = Q('tank', (208, 218, 226)); [p.rect(k * 50, 0, k * 50 + 20, 760, (226, 234, 240)) for k in range(6)]; [p.rect(0, 60 + k * 110, 300, 70 + k * 110, (150, 162, 180)) for k in range(7)]; p.rect(40, 200, 260, 330, SKY, 12, NAVY, 7); p.text(150, 264, '水塔', 78, CREAM, 200); p.rect(110, 380, 190, 740, (170, 180, 196), 4, NAVY, 5); [p.line([(110, 410 + k * 40), (190, 410 + k * 40)], NAVY, 6) for k in range(9)]; p.done()
def wallp(name, bg, dk, cols, rows, seed):
    p = Q(name, bg); r = random.Random(seed); W, H = p.w, p.h; w, h = W / cols, H / rows; [p.rect(i * 40, 0, i * 40 + 2, H, dk) for i in range(W // 40 + 1)]; [p.rect(0, j * 32, W, j * 32 + 2, dk) for j in range(H // 32 + 1)]
    for j in range(rows):
        for i in range(cols):
            x, y = i * w + w * .16, j * h + h * .18; k = r.random()
            (grille if k < .45 else window)(p, x, y, w * .68, h * .5); 
            if k > .75: aircon(p, x + 8, y + h * .56)
            elif k > .4: p.rect(x, y + h * .56, x + w * .68, y + h * .62, (CORAL, TEAL, MUST)[(i + j) % 3], 3, NAVY, 3)
    p.done()
wallp('facade', (250, 214, 160), (240, 198, 140), 2, 4, 3); wallp('facadeB', (188, 214, 222), (172, 200, 210), 2, 3, 8)
# four rooms of the doll's house, cut open
def room(name, wall, stripe, draw): p = Q(name, wall); [p.rect(k * 40, 0, k * 40 + 14, 330, stripe) for k in range(10)]; p.rect(0, 330, 400, 380, (214, 150, 92)); p.rect(0, 322, 400, 336, WHITE); draw(p); p.done()
room('roomA', (250, 206, 170), (252, 216, 186), lambda p: (p.rect(40, 210, 230, 330, TEAL, 22, NAVY, 6), p.rect(26, 246, 60, 330, DTEAL, 12, NAVY, 5), p.rect(210, 246, 244, 330, DTEAL, 12, NAVY, 5), window(p, 70, 60, 130, 100), p.rect(286, 190, 376, 262, NAVY, 8), p.rect(294, 198, 368, 254, MINT, 4), p.rect(276, 270, 386, 330, KRAFT, 4, NAVY, 5), p.oval(330, 90, 34, 34, CREAM, NAVY, 5), p.line([(330, 90), (330, 68)], NAVY, 5), p.line([(330, 90), (346, 96)], NAVY, 5)))
room('roomB', (180, 226, 216), (196, 234, 226), lambda p: (p.rect(30, 220, 370, 330, CREAM, 4, NAVY, 6), [p.rect(40 + k * 82, 236, 114 + k * 82, 322, MUST, 4, NAVY, 4) for k in range(4)], p.rect(60, 206, 160, 222, NAVY), p.oval(110, 186, 38, 22, CORAL, NAVY, 5), [p.arc(94 + k * 18, 146, 6, 14, 90, 270, WHITE, 5) for k in range(3)], window(p, 220, 60, 120, 96, (255, 224, 140)), [p.line([(40 + k * 34, 40), (40 + k * 34, 76)], NAVY, 5) for k in range(4)], [p.oval(40 + k * 34, 92, 13, 17, (CORAL, SKY, MUST, PINK)[k], NAVY, 4) for k in range(4)]))
room('roomC', (196, 190, 236), (208, 202, 242), lambda p: (p.rect(30, 236, 270, 330, CORAL, 14, NAVY, 6), p.rect(30, 196, 60, 330, KRAFT, 6, NAVY, 5), p.rect(64, 214, 134, 250, WHITE, 14, NAVY, 5), p.rect(300, 180, 380, 330, KRAFT, 4, NAVY, 5), [p.rect(308 + k * 17, 190, 320 + k * 17, 246, (TEAL, MUST, CORAL, SKY)[k], 2) for k in range(4)], p.oval(120, 100, 46, 46, NAVY), p.oval(138, 88, 40, 40, (196, 190, 236)), [p.star(200 + k * 44, 70 + 24 * (k % 2), 11, MUST) for k in range(4)]))
room('roomD', (252, 226, 150), (253, 232, 172), lambda p: (p.rect(40, 180, 220, 200, (226, 160, 92), 3, NAVY, 5), p.rect(52, 200, 66, 330, NAVY), p.rect(194, 200, 208, 330, NAVY), p.rect(80, 120, 160, 180, NAVY, 6), p.rect(88, 128, 152, 170, SKY, 3), p.rect(250, 230, 370, 330, TEAL, 6, NAVY, 5), p.oval(310, 196, 30, 34, (120, 190, 120), NAVY, 5), p.poly([(280, 230), (340, 230), (330, 206), (290, 206)], CORAL, NAVY, 4), p.rect(60, 40, 180, 90, CREAM, 4, NAVY, 5), p.text(120, 64, '期中考', 34, DCOR, 110), window(p, 250, 50, 110, 90)))
p = Q('lock', DTEAL); p.rect(8, 8, 432, 412, TEAL, 12, NAVY, 8); [p.rect(30 + k * 98, 30, 114 + k * 98, 390, DTEAL, 8) for k in range(4)]; p.oval(220, 200, 118, 118, CREAM, NAVY, 9); p.oval(160, 200, 40, 40, CREAM, NAVY, 7); p.poly([(196, 190), (300, 190), (300, 236), (284, 236), (284, 212), (268, 212), (268, 230), (252, 230), (252, 212), (196, 212)], CREAM, NAVY, 6); p.rect(90, 334, 350, 392, WHITE, 8, NAVY, 5); p.text(220, 363, '把鑰匙疊出來', 36, DCOR, 240); p.done()
def warn(name, t, sub):
    p = Q(name, MUST); W, H = p.w, p.h
    for k in range(-2, int(W / 60) + 3): p.poly([(k * 80, 0), (k * 80 + 40, 0), (k * 80 + 40 - H * .4, H), (k * 80 - H * .4, H)], NAVY)
    p.rect(26, 40, W - 26, H - 40, CREAM, 14, NAVY, 8); p.text(W * .56, H * .40, t, 108, DCOR, W * .6); p.text(W * .56, H * .72, sub, 40, NAVY, W * .6); x = W * .15; p.poly([(x, 66), (x + 88, H - 66), (x - 88, H - 66)], MUST, NAVY, 8); face(p, x, H * .62, 46, INK, (0, 0), False); p.done()
warn('barrier', '軌道封閉', '紙做的，撞一下就倒'); warn('bouncer', '不准縫門', '紫霧立牌，背後什麼都沒有')
p = Q('washA', CREAM)
def shirt(p, x, w, h, c, t): p.poly([(x, 18), (x + w * .28, 6), (x + w * .72, 6), (x + w, 18), (x + w * .92, h * .42), (x + w * .78, h * .36), (x + w * .78, h), (x + w * .22, h), (x + w * .22, h * .36), (x + w * .08, h * .42)], c, NAVY, 5); p.text(x + w / 2, h * .58, t, 46, CREAM, w * .5)
p.rect(0, 0, 290, 170, (255, 244, 214)); p.rect(0, 0, 290, 9, NAVY); shirt(p, 8, 134, 160, CORAL, '銘'); shirt(p, 150, 134, 160, TEAL, '傳'); p.done()
p = Q('washB', (255, 244, 214)); p.rect(0, 0, 240, 9, NAVY); p.rect(14, 8, 112, 176, SKY, 4, NAVY, 5); [p.rect(17, 30 + k * 36, 109, 44 + k * 36, WHITE) for k in range(4)]; p.rect(128, 8, 226, 176, PINK, 4, NAVY, 5); [p.oval(150 + (k % 2) * 48, 44 + (k // 2) * 46, 13, 13, WHITE) for k in range(6)]; p.done()
p = Q('aircon', WHITE); p.rect(4, 4, 136, 96, WHITE, 8, NAVY, 5); p.oval(48, 50, 33, 33, MINT, NAVY, 5); [p.line([(48, 50), (48 + 30 * math.cos(k * 1.57), 50 + 30 * math.sin(k * 1.57))], NAVY, 5) for k in range(4)]; [p.line([(94, 26 + k * 13), (126, 26 + k * 13)], NAVY, 4) for k in range(5)]; p.done()
p = Q('crate', (226, 160, 92)); [p.rect(6, 8 + k * 41, 124, 40 + k * 41, (242, 184, 112), 3, NAVY, 4) for k in range(3)]; p.poly([(10, 108), (108, 10), (122, 22), (24, 120)], (214, 144, 78), NAVY, 4); p.done()
p = Q('nook', PINK); p.rect(6, 6, 234, 214, PINK, 6, NAVY, 7); p.dots(20, 20, 222, 200, (255, 190, 202), 24, 5); p.text(120, 84, '背面有人', 48, NAVY, 200); p.text(120, 146, '從旁邊看', 44, DCOR, 200); p.done()
p = Q('trackf', (150, 158, 176)); p.rect(0, 0, 800, 14, (206, 212, 222)); [p.rect(k * 80 + 10, 20, k * 80 + 70, 42, (120, 128, 150), 4) for k in range(10)]; p.done()
p = Q('trackt', (196, 200, 208)); [p.rect(k * 40 + 6, 22, k * 40 + 26, 128, (170, 118, 80), 2, NAVY, 2) for k in range(20)]; [p.rect(0, y, 800, y + 12, (96, 104, 130)) for y in (40, 98)]; [p.rect(0, y, 800, y + 3, WHITE) for y in (41, 99)]; p.rect(0, 0, 800, 8, MUST); p.rect(0, 142, 800, 150, MUST); p.done()
p = Q('deckf', (236, 170, 96)); p.rect(0, 0, 480, 12, (252, 214, 150)); [p.rect(k * 48 + 6, 18, k * 48 + 40, 36, (214, 144, 78), 3) for k in range(10)]; p.done()
# the paper guard, front and back; the lantern that only sees flat things; the roll of fog
p = Q('foe', LILAC); p.oval(95, 120, 76, 92, PURP, INK, 6); p.poly([(18, 316), (30, 196), (160, 196), (172, 316)], PURP, INK, 6); p.rect(34, 26, 156, 64, NAVY, 10, INK, 5); p.rect(22, 58, 168, 74, NAVY, 5, INK, 4); p.star(95, 46, 14, MUST); face(p, 95, 124, 70, INK, (4, 0), False); p.rect(40, 214, 150, 262, CREAM, 6, INK, 5); p.text(95, 238, '巡邏', 36, DCOR, 100); p.done()
p = Q('foeb', KRAFT); p.rect(8, 8, 182, 312, (226, 186, 134), 4, (160, 120, 80), 4); p.poly([(95, 90), (150, 300), (40, 300)], (196, 152, 102), (150, 110, 74), 4); p.text(95, 50, '背面', 44, (120, 92, 74), 150); p.done()
p = Q('eye', DCOR); [p.arc(150, 170, 40 + k * 34, 168, 90, 270, (242, 122, 92), 5) for k in range(4)]; [p.arc(150, 170, 40 + k * 34, 168, 270, 450, (242, 122, 92), 5) for k in range(4)]; p.rect(0, 0, 300, 30, MUST); p.rect(0, 310, 300, 340, MUST); p.oval(150, 170, 104, 84, CREAM, INK, 8); p.oval(150, 172, 52, 58, PURP, INK, 6); p.oval(150, 174, 22, 40, INK); p.oval(132, 148, 13, 13, WHITE); p.done()
p = Q('roll', PURP); [p.arc(170, 170, 164 - k * 22, 164 - k * 22, k * 60, k * 60 + 320, LILAC, 8) for k in range(3)]; p.oval(170, 170, 100, 100, (92, 46, 150), INK, 6); face(p, 170, 150, 92, INK, (6, 0), False); p.oval(170, 214, 30, 22, INK); p.done()
CATC = (92, 107, 189); p = Q('cat', CATC); p.oval(160, 150, 104, 88, CATC); p.poly([(70, 110), (74, 14), (140, 70)], CATC); p.poly([(250, 110), (246, 14), (180, 70)], CATC); p.poly([(84, 88), (86, 40), (120, 70)], PINK); p.poly([(236, 88), (234, 40), (200, 70)], PINK)
for q in (-1, 1): p.oval(160 + q * 44, 138, 25, 27, MUST); p.oval(160 + q * 44, 140, 8, 21, INK); p.oval(160 + q * 44 - 7, 128, 6, 6, WHITE); [p.line([(160 + q * 50, 178 + 11 * k), (160 + q * 116, 170 + 20 * k)], WHITE, 4) for k in range(2)]
p.poly([(149, 168), (171, 168), (160, 181)], NEON); p.arc(150, 184, 11, 10, 0, 180, WHITE, 4); p.arc(170, 184, 11, 10, 0, 180, WHITE, 4); p.done()
p = Q('stalls', INDIGO); awning(p, 0, 480, 0, 40, CORAL, CREAM, 12); p.rect(10, 84, 470, 236, INK, 8); [p.rect(18 + k * 151, 92, 162 + k * 151, 228, c, 6) for k, c in enumerate((MUST, TEAL, NEON))]; [p.text(90 + k * 151, 160, t, 58, INK if k == 0 else CREAM, 130) for k, t in enumerate(('珍奶', '雞排', '撈魚'))]; p.done()
p = Q('menu', CREAM); p.rect(6, 6, 234, 234, CREAM, 10, NAVY, 7); p.text(120, 50, '影子戲', 60, DCOR, 200); p.text(120, 120, '燈靠近，影子變大', 26, NAVY, 210); p.text(120, 160, '踩踏板，換位置', 26, NAVY, 210); p.star(120, 204, 20, MUST); p.done()
p = Q('spring', MUST); p.rect(8, 8, 242, 242, MUST, 14, NAVY, 8); [p.poly([(125, 34 + k * 62), (190, 86 + k * 62), (125, 66 + k * 62), (60, 86 + k * 62)], CORAL, NAVY, 5) for k in range(3)]; p.done()
p = Q('dark', DEEPN); p.done()
a = arr(atlas2); save('LibFoldPrint2', a * (.965 + .05 * noise(SIZE, SIZE, 90, 90, 3))[..., None])
print('side textures done')
