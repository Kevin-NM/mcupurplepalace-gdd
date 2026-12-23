# The print sheet of level 12: everything in the room that used to be a plain lump gets a face here. Shirts on the line, the laptop, noodles, snacks, the fridge door,
# notes on the wardrobe and the door, textbooks, the shoe boxes.
# python dorm_print.py      writes LibDormPrint.png into ./tex. 4 x 4 cells of 512, cell (0, 0) is top left
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from textures import save, noise

rnd = random.Random(312); PI = math.pi; Q = 512; C = Q / 2
F = lambda size, bold=True: ImageFont.truetype('C:/Windows/Fonts/msjhbd.ttc' if bold else 'C:/Windows/Fonts/msjh.ttc', size)
K = lambda size: ImageFont.truetype('C:/Windows/Fonts/kaiu.ttf', size)
sheet = Image.new('RGB', (4 * Q, 4 * Q), (240, 238, 230))
def cell(cx, cy, fill): im = Image.new('RGB', (Q, Q), fill); return im, ImageDraw.Draw(im), lambda: sheet.paste(im, (cx * Q, cy * Q))
def mid(d, x, y, t, f, fill, **k): d.text((x, y), t, font=f, fill=fill, anchor='mm', **k)
INK = (40, 38, 54); WHITE = (252, 250, 244); RED = (206, 58, 52)
def cat(d, x, y, r, col=(250, 160, 72), eyes=True):
    for q in (-1, 1): d.polygon([(x + q * r * .30, y - r * .75), (x + q * r * .95, y - r * 1.25), (x + q * r * .92, y - r * .20)], fill=col)
    d.ellipse((x - r, y - r * .85, x + r, y + r * .85), fill=col)
    for k in (-1, 0, 1): d.line((x + k * r * .22, y - r * .82, x + k * r * .18, y - r * .45), fill=tuple(int(v * .78) for v in col), width=max(2, int(r * .10)))
    for q in (-1, 1):
        if eyes: d.ellipse((x + q * r * .42 - r * .12, y - r * .18, x + q * r * .42 + r * .12, y + r * .12), fill=INK)
        else: d.arc((x + q * r * .42 - r * .16, y - r * .14, x + q * r * .42 + r * .16, y + r * .14), 0, 180, fill=INK, width=max(2, int(r * .07)))
    d.ellipse((x - r * .40, y + r * .12, x + r * .40, y + r * .66), fill=(255, 246, 232)); d.polygon([(x - r * .09, y + r * .18), (x + r * .09, y + r * .18), (x, y + r * .30)], fill=(230, 110, 120))

# ---------- row 0: what hangs on the balcony. the shapes are cut in Blender, only the cloth is drawn ----------
im, d, put = cell(0, 0, (238, 96, 60)); d.rectangle((0, 120, Q, 150), fill=(255, 226, 190)); mid(d, C, 240, 'MCU', F(120), WHITE, stroke_width=6, stroke_fill=(150, 40, 30)); mid(d, C, 330, '系壘 9 號　從沒上場', F(34), (255, 236, 200)); d.rectangle((0, 470, Q, 500), fill=(255, 226, 190)); put()
im, d, put = cell(1, 0, (86, 158, 214)); cat(d, C, 200, 84, eyes=False); mid(d, C, 330, '拒絕早八', F(76), WHITE); mid(d, C, 392, 'NO MORNING CLASS', F(30), (220, 240, 255)); put()
im, d, put = cell(2, 0, (250, 246, 236))
for k in range(8): d.rectangle((0, 30 + k * 64, Q, 58 + k * 64), fill=(70, 88, 140))
d.ellipse((C - 74, 170, C + 74, 318), fill=(250, 246, 236), outline=(70, 88, 140), width=8); mid(d, C, 244, '熊', K(108), (120, 80, 50)); put()
im, d, put = cell(3, 0, (246, 214, 222))
for y in (26, 60, 440, 474): d.rectangle((0, y, Q, y + 14), fill=(214, 96, 130))
mid(d, C, 180, '宿舍公用', F(70), (190, 66, 104)); mid(d, C, 270, '用完請歸還', F(56), (190, 66, 104)); mid(d, C, 350, '（已歸還給 312）', F(36), (214, 120, 150)); put()
# ---------- row 1: desk things ----------
im, d, put = cell(0, 1, (30, 44, 76)); d.rectangle((0, 0, Q, 54), fill=(214, 222, 236)); d.text((16, 8), '期末報告_最終版_真的最終_v7.docx', font=F(27), fill=INK); d.rectangle((56, 86, Q - 56, Q), fill=WHITE)
mid(d, C, 136, '期末報告', F(48), INK); d.text((86, 184), '一、前言', font=F(34), fill=INK); d.text((86, 236), '　　　隨著時代的進步，', font=F(29, False), fill=(60, 60, 80)); d.rectangle((410, 240, 416, 274), fill=RED)
d.rounded_rectangle((90, 340, 422, 450), 12, fill=(255, 238, 190), outline=(220, 160, 60), width=5); mid(d, C, 376, '截止時間：今天 08:00', F(30), RED); mid(d, C, 420, '字數：11 / 5000', F(28), INK); put()
im, d, put = cell(1, 1, (190, 194, 202))
for r in range(5):
    for q in range(12): d.rounded_rectangle((14 + q * 41, 22 + r * 62, 48 + q * 41, 74 + r * 62), 7, fill=(44, 46, 58))
d.rounded_rectangle((120, 336, 392, 380), 8, fill=(44, 46, 58)); d.rounded_rectangle((160, 400, 352, 500), 10, fill=(168, 172, 182), outline=(140, 144, 154), width=3)
for x, y, t, c in ((40, 410, '必過', (240, 90, 90)), (400, 420, '累', (90, 170, 220))): d.rounded_rectangle((x, y, x + 86, y + 56), 10, fill=c); mid(d, x + 43, y + 28, t, F(32), WHITE)
put()
im, d, put = cell(2, 1, (214, 52, 40)); d.rectangle((0, 0, Q, 60), fill=(250, 206, 84)); d.rectangle((0, 452, Q, Q), fill=(250, 206, 84))
for q in (0, 1): x = 128 + q * 256; mid(d, x, 150, '紫霧', F(74), (255, 236, 180)); mid(d, x, 236, '牛肉麵', F(62), WHITE); d.ellipse((x - 86, 290, x + 86, 430), fill=(250, 240, 220)); d.ellipse((x - 66, 306, x + 66, 414), fill=(196, 96, 40)); [d.arc((x - 56 + j * 14, 320, x - 10 + j * 14, 400), 20, 250, fill=(250, 214, 120), width=7) for j in range(5)]; mid(d, x, 482, '加蛋請三思', F(28), (150, 30, 20))
put()
im, d, put = cell(3, 1, (84, 186, 100)); d.rectangle((0, 0, Q, 46), fill=(214, 220, 214)); d.rectangle((0, Q - 46, Q, Q), fill=(214, 220, 214)); d.ellipse((60, 110, 452, 330), fill=(255, 240, 130)); mid(d, C, 190, '聽話餅', F(100), (200, 50, 50)); mid(d, C, 284, '放機台上會比較順', F(34), (60, 90, 50)); mid(d, C, 400, '五香口味', F(52), WHITE); put()
# ---------- row 2: fridge door, wardrobe papers, notes, duty table ----------
im, d, put = cell(0, 2, (240, 244, 246)); d.rounded_rectangle((60, 60, 330, 300), 6, fill=(255, 240, 140)); mid(d, 195, 110, '布丁是我的', F(46), INK); mid(d, 195, 172, '有做記號', F(40), INK); mid(d, 195, 230, '吃的人會', F(36), RED); mid(d, 195, 272, '變成紙片', F(36), RED)
d.rounded_rectangle((300, 260, 470, 420), 6, fill=(190, 226, 255)); mid(d, 385, 306, '已經', F(38), INK); mid(d, 385, 350, '吃了', F(38), INK); mid(d, 385, 394, '抱歉', F(30, False), INK)
for x, y, c in ((195, 60, (230, 70, 70)), (385, 260, (70, 150, 90)), (120, 400, (250, 170, 60))): d.ellipse((x - 20, y - 20, x + 20, y + 20), fill=c)
cat(d, 150, 420, 46); put()
im, d, put = cell(1, 2, (252, 248, 236)); d.rectangle((0, 0, Q, 96), fill=(120, 86, 160)); mid(d, C, 48, '衣櫃使用須知', F(52), WHITE)
for k, t in enumerate(('裡面的是外套，', '不是鬼。', '（已確認 3 次）', '第 4 次請自己確認')): mid(d, C, 160 + k * 76, t, F(48 if k < 2 else 38, k < 2), RED if k == 3 else INK)
d.rectangle((0, 0, Q - 1, Q - 1), outline=(120, 86, 160), width=8); put()
im, d, put = cell(2, 2, (176, 132, 92))
for k, (x, y, t, u, c) in enumerate(((20, 20, '鬧鐘', '07:00', (255, 238, 130)), (264, 34, '鬧鐘', '07:05', (190, 230, 160)), (30, 262, '鬧鐘', '07:10', (250, 190, 200)), (270, 268, '還是', '翹課', (180, 220, 250)))): d.polygon([(x, y), (x + 218, y + 6), (x + 212, y + 214), (x + 4, y + 208)], fill=c); mid(d, x + 108, y + 72, t, F(50), INK); mid(d, x + 108, y + 144, u, F(56), RED if k == 3 else (60, 70, 120))
put()
im, d, put = cell(3, 2, (250, 252, 252)); mid(d, C, 44, '312 室 值日表', F(48), (40, 80, 150))
for r, row in enumerate((('掃地', '小熊'), ('倒垃圾', '小熊'), ('刷馬桶', '小熊'), ('買宵夜', '小熊'), ('負責害怕', '大家'))): d.rectangle((40, 90 + r * 80, 270, 166 + r * 80), outline=(40, 80, 150), width=3); d.rectangle((270, 90 + r * 80, 472, 166 + r * 80), outline=(40, 80, 150), width=3); mid(d, 155, 128 + r * 80, row[0], F(40), INK); mid(d, 371, 128 + r * 80, row[1], K(46), RED if r == 4 else (60, 70, 120))
put()
# ---------- row 3: door papers, tissue box, textbook covers, a box from last winter ----------
im, d, put = cell(0, 3, (255, 214, 90)); d.ellipse((C - 70, 26, C + 70, 166), fill=(60, 44, 34)); mid(d, C, 240, '睡覺中', F(104), (60, 44, 34)); mid(d, C, 334, '敲門請用', F(48), (140, 80, 30)); mid(d, C, 396, '人類的節奏', F(48), RED); mid(d, C, 466, '叩、叩、叩 以外的', F(32), (140, 80, 30)); put()
im, d, put = cell(1, 3, (150, 200, 232))
for k in range(9): x, y = 40 + (k % 3) * 180, 50 + (k // 3) * 170; d.ellipse((x, y, x + 90, y + 90), fill=(214, 236, 248)); d.ellipse((x + 40, y + 30, x + 120, y + 100), fill=(236, 248, 252))
d.rounded_rectangle((90, 170, 422, 340), 20, fill=WHITE); mid(d, C, 222, '眼淚專用', F(66), (60, 110, 170)); mid(d, C, 294, '期末加量 200 抽', F(36), (90, 140, 190)); put()
im, d, put = cell(2, 3, INK)
for k, (t, u, c, w) in enumerate((('微積分', '第九版', (44, 90, 160), WHITE), ('普通物理', '不普通', (190, 70, 60), WHITE), ('電路學', '借 3 年了', (52, 130, 96), WHITE), ('如何早起', '全新未拆', (244, 190, 70), INK))): x, y = (k % 2) * 256, (k // 2) * 256; d.rectangle((x + 4, y + 4, x + 251, y + 251), fill=c); d.rectangle((x + 20, y + 20, x + 236, y + 236), outline=w, width=4); mid(d, x + 128, y + 100, t, F(52), w); mid(d, x + 128, y + 176, u, F(32, False), w)
put()
im, d, put = cell(3, 3, (200, 156, 104))
for k in range(26): y = rnd.uniform(0, Q); d.line((0, y, Q, y), fill=(192, 147, 96), width=2)
d.rectangle((210, 0, 300, Q), fill=(222, 188, 130)); mid(d, C, 190, '寒假要搬回家', F(66), INK); mid(d, C, 280, '（大一寫的）', F(50), (110, 70, 40)); mid(d, C, 380, '易碎：自尊心', F(46), RED); put()
c = np.asarray(sheet) / 255.; save('LibDormPrint', c * (.97 + .04 * noise(4 * Q, 4 * Q, 12, 12, 2))[..., None]); print('DORM PRINT DONE')
# ---------- the mirror on the wardrobe. what it shows is painted: your bed, you holding the torch under your chin, and one roommate too many ----------
MW, MH = 512, 1024; im = Image.new('RGB', (MW, MH), (52, 58, 100)); d = ImageDraw.Draw(im); B = (34, 60, 124); E_ = (64, 98, 176)
for y in range(MH): k = y / MH; d.line((0, y, MW, y), fill=(int(44 + 26 * k), int(50 + 24 * k), int(92 + 26 * k)))
d.rectangle((0, 0, MW, 120), fill=(30, 32, 62)); [d.rectangle((0, 18 + k * 34, MW, 36 + k * 34), fill=(66, 52, 60)) for k in range(3)]                                  # the slats of the upper bunk
d.rectangle((0, 120, MW, 156), fill=B); d.rectangle((0, 120, MW, 128), fill=E_)
for x in (30, 446): d.rectangle((x, 0, x + 34, MH), fill=B); d.rectangle((x, 0, x + 8, MH), fill=E_)
g = Image.new('L', (MW, MH), 0); q_ = ImageDraw.Draw(g); q_.ellipse((90, 380, 430, 860), fill=170); im.paste((196, 156, 84), (0, 0), g.filter(ImageFilter.GaussianBlur(60)).point(lambda v: v // 2)); d = ImageDraw.Draw(im)
# the extra one: paper white, night cap, two fingers up
d.polygon([(300, 330), (322, 236), (384, 214), (440, 246), (452, 330), (462, 620), (440, 596), (416, 630), (390, 600), (364, 632), (338, 600), (300, 630)], fill=(206, 200, 226), outline=INK); d.line([(300, 630), (300, 330), (322, 236), (384, 214), (440, 246), (452, 330), (462, 620), (440, 596), (416, 630), (390, 600), (364, 632), (338, 600), (300, 630)], fill=INK, width=7)
d.polygon([(318, 246), (446, 254), (426, 176), (478, 150)], fill=(92, 112, 196), outline=INK); d.ellipse((462, 134, 496, 168), fill=(236, 232, 240), outline=INK, width=4); d.rounded_rectangle((308, 236, 456, 266), 14, fill=(236, 232, 240), outline=INK, width=4)
for x in (350, 410): d.ellipse((x - 13, 296, x + 13, 332), fill=INK); d.ellipse((x - 5, 301, x + 3, 311), fill=WHITE)
d.arc((352, 318, 410, 362), 10, 170, fill=INK, width=6); [d.ellipse((x - 14, 338, x + 14, 354), fill=(232, 150, 176)) for x in (328, 432)]
for a in ((286, 400, 264, 340), (286, 400, 298, 332)): d.line(a, fill=INK, width=28); d.line(a, fill=(206, 200, 226), width=17)
d.ellipse((262, 380, 312, 430), fill=(206, 200, 226), outline=INK, width=5)
# you: a bear in a blanket, lit from below
F1 = (178, 122, 72); F2 = (226, 178, 116)
for x in (136, 262): d.ellipse((x - 36, 416, x + 36, 488), fill=F1, outline=INK, width=6); d.ellipse((x - 18, 434, x + 18, 470), fill=F2)
d.ellipse((96, 440, 302, 640), fill=F1, outline=INK, width=7); d.ellipse((146, 540, 252, 626), fill=(248, 214, 152)); d.ellipse((184, 548, 214, 570), fill=INK); d.arc((172, 566, 226, 606), 200, 340, fill=INK, width=5)
for x in (158, 240): d.ellipse((x - 20, 500, x + 20, 540), fill=WHITE, outline=INK, width=4); d.ellipse((x - 7, 513, x + 7, 529), fill=INK)
d.polygon([(20, MH), (56, 720), (128, 630), (270, 630), (350, 720), (400, MH)], fill=(92, 78, 156), outline=INK); d.line([(56, 720), (128, 630), (270, 630), (350, 720)], fill=INK, width=7)
for k, (x, y) in enumerate(((90, 780), (300, 760), (130, 900), (320, 900), (60, 960), (240, 980))): d.polygon([(x + 16 * math.cos(-PI / 2 + j * PI / 5) * (1 if j % 2 == 0 else .45), y + 16 * math.sin(-PI / 2 + j * PI / 5) * (1 if j % 2 == 0 else .45)) for j in range(10)], fill=(214, 184, 110))
d.polygon([(178, 700), (222, 700), (236, 650), (164, 650)], fill=(244, 194, 60), outline=INK); d.rectangle((184, 700, 216, 800), fill=(244, 194, 60), outline=INK, width=4); d.ellipse((166, 716, 236, 776), fill=F1, outline=INK, width=5)
# glass: two soft streaks, a taped crack, a warning on a yellow note
g = Image.new('L', (MW, MH), 0); q_ = ImageDraw.Draw(g); q_.polygon([(0, 420), (0, 300), (300, 0), (420, 0)], fill=38); q_.polygon([(0, 500), (0, 460), (460, 0), (500, 0)], fill=26); im.paste((220, 232, 255), (0, 0), g); d = ImageDraw.Draw(im)
d.line([(512, 640), (440, 690), (452, 740), (396, 800), (410, 860)], fill=(210, 220, 240), width=5); d.line([(452, 740), (512, 770)], fill=(210, 220, 240), width=4)
for x, y, a in ((430, 700, .5), (416, 812, -.4)): c_, s_ = math.cos(a), math.sin(a); d.polygon([(x + u * c_ - v * s_, y + u * s_ + v * c_) for u, v in ((-52, -15), (52, -15), (52, 15), (-52, 15))], fill=(206, 186, 130))
d.polygon([(18, 136), (248, 128), (254, 316), (24, 324)], fill=(232, 208, 104)); mid(d, 136, 176, '鏡子裡', F(44), INK); mid(d, 136, 226, '多一個人', F(44), RED); mid(d, 136, 278, '是正常的', F(40), INK)
c = np.asarray(im) / 255.; save('LibDormMirror', c * (.97 + .04 * noise(MH, MH, 12, 12, 5)[:, :MW])[..., None]); print('DORM MIRROR DONE')
