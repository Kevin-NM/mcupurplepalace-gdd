# Textures for level 05: the print atlas of the gym.    python gym_tex.py      writes ./tex/LibGymPrint.png
import math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from textures import noise
from gym_atlas import REG, SIZE
PI = math.pi; F = lambda s, b=True: ImageFont.truetype('C:/Windows/Fonts/msjhbd.ttc' if b else 'C:/Windows/Fonts/msjh.ttc', int(s)); K = 2
INK = (40, 36, 66); CREAM = (255, 246, 224); RED = (222, 66, 54); ORG = (246, 134, 40); GOLD = (252, 198, 70); GREEN = (52, 160, 104); TEAL = (24, 146, 150); BLUE = (48, 112, 214); SKY = (120, 200, 240); VIO = (118, 70, 196); NAVY = (30, 46, 100); WHITE = (254, 253, 248); PINK = (246, 130, 150)
def fit(d, box, t, c, size, b=True):
    x0, y0, x1, y1 = box
    while size > 8:
        l, u, r, q = d.textbbox((0, 0), t, font=F(size, b), anchor='lt')
        if r - l <= x1 - x0 and q - u <= y1 - y0: break
        size -= 2
    l, u, r, q = d.textbbox((0, 0), t, font=F(size, b), anchor='lt'); d.text(((x0 + x1 - r - l) / 2, (y0 + y1 - q - u) / 2), t, font=F(size, b), fill=c, anchor='lt')
A = Image.new('RGB', (SIZE, SIZE), (226, 220, 206))
class P:
    def __init__(s, n, bg): s.x, s.y, s.w, s.h = REG[n]; s.im = Image.new('RGB', (s.w * K, s.h * K), bg); s.d = ImageDraw.Draw(s.im)
    def rect(s, x0, y0, x1, y1, c, r=0, line=None, w=0): s.d.rounded_rectangle((x0 * K, y0 * K, x1 * K, y1 * K), r * K, fill=c, outline=line, width=int(w * K))
    def oval(s, x, y, a, b, c, line=None, w=0): s.d.ellipse(((x - a) * K, (y - b) * K, (x + a) * K, (y + b) * K), fill=c, outline=line, width=int(w * K))
    def line(s, p, c, w): s.d.line([(a * K, b * K) for a, b in p], fill=c, width=int(w * K), joint='curve')
    def poly(s, p, c): s.d.polygon([(a * K, b * K) for a, b in p], fill=c)
    def arc(s, x, y, a, b, t0, t1, c, w): s.d.arc(((x - a) * K, (y - b) * K, (x + a) * K, (y + b) * K), t0, t1, fill=c, width=int(w * K))
    def text(s, box, t, c, size, b=True): fit(s.d, tuple(v * K for v in box), t, c, size * K, b)
    def star(s, x, y, r, c): s.poly([(x + (r if k % 2 == 0 else r * .46) * math.sin(k * PI / 5), y - (r if k % 2 == 0 else r * .46) * math.cos(k * PI / 5)) for k in range(10)], c)
    def ball(s, x, y, r): s.oval(x, y, r, r, ORG, INK, r * .08); s.line([(x - r, y), (x + r, y)], INK, r * .07); s.line([(x, y - r), (x, y + r)], INK, r * .07); s.arc(x - r * 1.1, y, r * .8, r, -62, 62, INK, r * .07); s.arc(x + r * 1.1, y, r * .8, r, 118, 242, INK, r * .07)
    def done(s):
        a = np.asarray(s.im.resize((s.w, s.h), Image.LANCZOS)).astype('f') / 255; g = np.asarray(Image.fromarray((noise(256, 256, 7, 7, 3) * 255).astype('u1')).resize((s.w, s.h), Image.BICUBIC)).astype('f') / 255; A.paste(Image.fromarray((np.clip(a * (.965 + .05 * g)[..., None], 0, 1) * 255).astype('u1')), (s.x, s.y))
def sheet():
    for k, (t, c) in enumerate((('更衣室', BLUE), ('籃球場', ORG), ('體操館', RED), ('擂 台', INK), ('泳 池', TEAL), ('羽球場', GREEN), ('看 台', VIO))):
        p = P(f'sign{k}', c); p.rect(8, 8, 492, 122, None, 20, CREAM, 7); p.oval(66, 65, 40, 40, CREAM); p.text((40, 36, 92, 94), str(k + 1), c, 60); p.text((124, 16, 476, 114), t, CREAM, 82); p.done()
    p = P('score', (24, 26, 40)); p.rect(6, 6, 494, 124, None, 12, (90, 96, 120), 5); p.text((20, 14, 240, 58), '小熊', GOLD, 36); p.text((260, 14, 480, 58), '紫霧', (190, 130, 255), 36); p.text((40, 52, 220, 120), '05', (255, 110, 70), 66); p.text((280, 52, 460, 120), '99', (190, 130, 255), 66); p.done()
    T = (('地板是', '紫霧', '請勿行走', VIO), ('先暖身', '再起飛', '抽筋自行負責', ORG), ('校隊招募', '會飛優先', '不會飛也行', BLUE), ('器材借用', '請歸還', '被霧吃掉除外', GREEN), ('體育課', '改上數學', '（沒有這回事）', RED), ('喝水', '休息一下', '霧裡那杯別喝', TEAL))
    for k, (a, b, c, q) in enumerate(T):
        p = P(f'banner{k}', q); p.rect(12, 12, 318, 608, None, 10, CREAM, 6); p.text((26, 36, 304, 150), a, CREAM, 92); p.text((22, 160, 308, 270), b, GOLD, 92)
        if k in (0,): p.oval(165, 420, 90, 84, (170, 110, 230)); [p.oval(165 + s * 34, 400, 16, 22, WHITE) for s in (-1, 1)]; [p.oval(165 + s * 32, 404, 8, 12, INK) for s in (-1, 1)]; p.oval(165, 452, 34, 18, INK)
        elif k in (1, 2, 4): p.ball(165, 420, 86)
        elif k == 3: p.oval(165, 470, 34, 30, WHITE); p.poly([(131, 462), (199, 462), (236, 330), (94, 330)], WHITE); [p.line([(165 + s * 18, 462), (165 + s * 46, 336)], (190, 190, 200), 5) for s in (-1, 0, 1)]
        else: p.rect(120, 340, 210, 500, SKY, 16, WHITE, 6); p.rect(140, 316, 190, 344, WHITE, 6)
        p.text((26, 536, 304, 590), c, CREAM, 40); p.done()
    for n, c, l in (('red', (226, 62, 52), (255, 206, 190)), ('blue', (44, 104, 220), (196, 224, 255))):
        p = P(n, c); p.rect(10, 10, 410, 370, None, 20, l, 9); [p.line([(x, 20), (x, 360)], tuple(int(v * .82) for v in c), 5) for x in (143, 277)]
        if n == 'red': p.poly([(210, 86), (316, 280), (104, 280)], l)
        else: p.oval(210, 190, 104, 104, l); p.oval(210, 190, 62, 62, c)
        p.done()
    p = P('circle', (222, 158, 92)); [p.line([(0, i * 31), (500, i * 31)], (206, 142, 80), 2) for i in range(17)]; p.oval(250, 250, 236, 236, ORG, WHITE, 10); p.oval(250, 250, 150, 150, NAVY, WHITE, 8); p.ball(250, 250, 92); p.done()
    p = P('key', (226, 96, 44)); p.rect(8, 8, 322, 372, None, 0, WHITE, 9); p.arc(165, 372, 110, 110, 180, 360, WHITE, 9); p.done()
    p = P('arrow', NAVY); [p.poly([(x, 30), (x + 60, 100), (x, 170), (x + 34, 170), (x + 94, 100), (x + 34, 30)], GOLD) for x in (20, 112, 204)]; p.done()
    p = P('pad', (34, 96, 204)); p.oval(160, 160, 146, 146, None, WHITE, 10); p.oval(160, 160, 94, 94, ORG, WHITE, 8); p.poly([(160, 96), (214, 166), (182, 166), (182, 214), (138, 214), (138, 166), (106, 166)], WHITE); p.done()
    p = P('ring', (232, 236, 240)); p.rect(20, 20, 480, 480, None, 0, BLUE, 12); p.oval(250, 250, 130, 130, RED); p.star(250, 262, 104, CREAM); p.text((150, 398, 350, 440), '小心壺鈴', BLUE, 40); p.done()
    p = P('plate', (236, 238, 240)); p.rect(5, 5, 155, 115, None, 10, NAVY, 5); p.text((20, 20, 140, 100), '315', NAVY, 64); p.done()
    p = P('caution', GOLD); [p.poly([(x, 0), (x + 24, 0), (x - 40, 120), (x - 64, 120)], INK) for x in range(30, 260, 48)]; p.done()
    p = P('towel', WHITE); [p.rect(0, y, 340, y + 22, (120, 190, 230)) for y in (16, 162)]; p.text((40, 56, 300, 146), '洗過了', TEAL, 66); p.done()
    p = P('apron', INK); p.rect(0, 0, 840, 12, GOLD); p.rect(0, 118, 840, 130, GOLD); p.text((24, 20, 816, 112), '壺鈴盃　摔角請下台　霧勿入', GOLD, 62); p.done()
    p = P('lane', (26, 150, 190)); [p.rect(x, 0, x + 38, 160, WHITE) for x in range(0, 420, 84)]; p.done()
    for k in range(4): p = P(f'box{k + 1}', (214, 160, 98)); [p.line([(0, y), (200, y)], (196, 140, 80), 3) for y in (30, 66, 104)]; p.oval(100, 65, 46, 46, CREAM); p.text((72, 34, 128, 96), str(k + 1), (150, 70, 30), 66); p.done()
    p = P('dive', TEAL); p.text((16, 14, 404, 106), '跳下去　真的會彈', CREAM, 60); p.done()
    p = P('net', (30, 60, 48)); [p.line([(i * 20, 0), (i * 20, 320)], (214, 224, 216), 4) for i in range(17)]; [p.line([(0, i * 20), (320, i * 20)], (214, 224, 216), 4) for i in range(17)]; p.rect(0, 0, 320, 22, WHITE); p.done()
    p = P('star', GREEN); p.star(100, 106, 84, GOLD); p.done(); p = P('out', RED); p.text((8, 8, 122, 122), '禁', CREAM, 100); p.done()
    p = P('big', (120, 34, 40)); p.rect(10, 10, 1270, 170, None, 24, GOLD, 8); p.ball(110, 90, 56); p.ball(1170, 90, 56); p.text((200, 14, 1080, 118), 'R 體育館　霧上運動會', CREAM, 92); p.text((260, 122, 1020, 162), '本日唯一規則：不要踩到地板', GOLD, 34); p.done()
    p = P('face', (150, 84, 214)); [p.oval(128 + s * 50, 108, 30, 40, WHITE) for s in (-1, 1)]; [p.oval(128 + s * 44, 114, 14, 20, INK) for s in (-1, 1)]; p.line([(56, 62), (108, 84)], INK, 14); p.line([(200, 62), (148, 84)], INK, 14); p.oval(128, 192, 52, 28, INK); [p.poly([(128 + s * 30 - 10, 166), (128 + s * 30 + 10, 166), (128 + s * 30, 190)], WHITE) for s in (-1, 1)]; p.done()
    p = P('vent', (58, 104, 178)); [p.rect(40, 34 + 26 * i, 370, 44 + 26 * i, (36, 70, 132), 4) for i in range(5)]; p.rect(150, 164, 260, 190, CREAM, 4); p.done()
    A.save('tex/LibGymPrint.png')
if __name__ == '__main__': os.makedirs('gym', exist_ok=True); sheet()
