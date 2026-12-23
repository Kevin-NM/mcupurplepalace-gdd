# Textures for level 04: the prints of the campus cup and the four skies of one afternoon.    python soccer_tex.py      writes ./tex/LibCupPrint.png and LibCupSky0..3.png
import math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import gym_tex as G
from gym_tex import P, F, fit, K, PI, INK, CREAM, RED, ORG, GOLD, GREEN, TEAL, BLUE, SKY, VIO, NAVY, WHITE, PINK
from textures import noise
from soccer_atlas import REG, SIZE
G.REG = REG; G.A = A = Image.new('RGB', (SIZE, SIZE), (226, 220, 206)); HONEY = (232, 160, 84); FUR = (186, 110, 60)
def foot(p, x, y, r):
    p.oval(x, y, r, r, WHITE, INK, r * .09); p.poly([(x + r * .36 * math.sin(k * 2 * PI / 5), y - r * .36 * math.cos(k * 2 * PI / 5)) for k in range(5)], INK)
    for k in range(5): a = k * 2 * PI / 5; p.line([(x + r * .36 * math.sin(a), y - r * .36 * math.cos(a)), (x + r * .74 * math.sin(a), y - r * .74 * math.cos(a))], INK, r * .08); p.poly([(x + r * (.96 if j else .72) * math.sin(a + (j - 1) * .26 if j else a), y - r * (.96 if j else .72) * math.cos(a + (j - 1) * .26 if j else a)) for j in range(3)] + [(x + r * .96 * math.sin(a - .26), y - r * .96 * math.cos(a - .26))], INK)
def bear(p, x, y, r):
    for s in (-1, 1): p.oval(x + s * r * .72, y - r * .68, r * .34, r * .34, FUR); p.oval(x + s * r * .72, y - r * .66, r * .19, r * .19, CREAM)
    p.oval(x, y, r, r * .9, HONEY); p.oval(x, y + r * .30, r * .42, r * .30, CREAM); p.oval(x, y + r * .16, r * .14, r * .10, INK); [p.oval(x + s * r * .38, y - r * .04, r * .10, r * .15, INK) for s in (-1, 1)]; [p.oval(x + s * r * .36, y - r * .09, r * .035, r * .05, WHITE) for s in (-1, 1)]; p.line([(x - r * .15, y + r * .38), (x, y + r * .46), (x + r * .15, y + r * .38)], INK, r * .05); p.rect(x - r * .92, y - r * .52, x + r * .92, y - r * .32, RED, r * .08)
def penguin(p, x, y, r):
    p.oval(x, y, r, r * .95, (34, 38, 72)); [p.oval(x + s * r * .36, y - r * .05, r * .42, r * .50, CREAM) for s in (-1, 1)]; [p.oval(x + s * r * .30, y - r * .08, r * .10, r * .14, INK) for s in (-1, 1)]; p.poly([(x - r * .20, y + r * .10), (x + r * .20, y + r * .10), (x, y + r * .42)], ORG); [p.line([(x + s * r * .12, y - r * .34), (x + s * r * .52, y - r * .50)], INK, r * .10) for s in (-1, 1)]
def sheet():
    p = P('title', (28, 92, 66)); p.rect(10, 10, 1230, 230, None, 26, GOLD, 9); foot(p, 130, 120, 82); foot(p, 1110, 120, 82); p.text((230, 24, 1010, 158), '曲　球　盃', CREAM, 128); p.text((250, 160, 990, 216), '全校都來看　紫霧也來踢', GOLD, 42); p.done()
    p = P('score', (22, 30, 28)); p.rect(8, 8, 790, 392, None, 16, (150, 116, 70), 12); p.text((40, 26, 760, 96), '中央足球場', GOLD, 58); bear(p, 170, 220, 92); penguin(p, 628, 220, 92); p.text((310, 150, 490, 280), 'VS', (255, 120, 80), 120); p.text((60, 318, 280, 378), '小熊隊', CREAM, 46); p.text((518, 318, 738, 378), '紫霧隊', (200, 160, 255), 46); p.done()
    p = P('tifo', (46, 116, 200)); [p.poly([(350, 350), (350 + 720 * math.sin(a), 350 - 720 * math.cos(a)), (350 + 720 * math.sin(a + .26), 350 - 720 * math.cos(a + .26))], (74, 146, 226)) for a in np.arange(0, 6.28, .524)]; bear(p, 350, 290, 200); foot(p, 520, 560, 96); p.rect(20, 20, 680, 680, None, 10, CREAM, 10); p.text((40, 570, 420, 670), '彎給你看', CREAM, 92); p.done()
    p = P('win', RED); p.rect(12, 12, 518, 318, None, 8, CREAM, 8); p.text((30, 30, 500, 180), '熊熊必勝', CREAM, 120); p.text((40, 196, 490, 296), '輸了也請喝珍奶', GOLD, 60); p.done(); p = P('turn', VIO); p.rect(12, 12, 518, 318, None, 8, CREAM, 8); p.text((30, 30, 500, 180), '直的不算', GOLD, 120); p.text((40, 196, 490, 296), '請轉彎再射門', CREAM, 60); p.done()
    for k, (t, c, f) in enumerate((('霧不可踢', VIO, CREAM), ('一球一根香腸', RED, CREAM), ('草皮正在努力長大', GREEN, CREAM), ('企鵝隊：滑就對了', NAVY, (190, 230, 255)), ('珍奶少冰　好球不冰', ORG, CREAM), ('上課鐘響照踢', TEAL, CREAM), ('越位請找老師', GOLD, INK), ('本球會轉彎', BLUE, CREAM))): p = P(f'ad{k}', c); p.rect(5, 5, 495, 115, None, 8, f, 4); p.text((22, 14, 478, 106), t, f, 66); p.done()
    p = P('wood', (222, 176, 112)); [p.rect(0, y, 720, y + 3, (190, 140, 82)) for y in range(0, 320, 40)]; [p.line([(x, 0), (x, 320)], (196, 146, 86), 2) for x in (180, 360, 540)]; p.line([(8, 8), (712, 8), (712, 312), (8, 312), (8, 8)], (150, 90, 44), 12); p.done()
    for k, (t, c) in enumerate((('烤香腸', RED), ('珍珠奶茶', TEAL), ('冰棒', BLUE))): p = P(f'stall{k}', c); [p.rect(x, 0, x + 30, 150, tuple(min(255, v + 34) for v in c)) for x in range(0, 420, 60)]; p.rect(40, 24, 380, 126, CREAM, 18); p.text((56, 32, 364, 118), t, c, 78); p.done()
    p = P('bus', (150, 210, 236)); p.text((20, 20, 680, 140), '企鵝隊專車　會滑', NAVY, 96); p.done()
    p = P('umbrella', (120, 80, 196)); [p.poly([(80, 80), (80 + 120 * math.sin(a), 80 - 120 * math.cos(a)), (80 + 120 * math.sin(a + .785), 80 - 120 * math.cos(a + .785))], (238, 226, 250)) for a in np.arange(0, 6.28, 1.571)]; p.done(); p = P('check', WHITE); [p.rect(x * 40, y * 40, x * 40 + 40, y * 40 + 40, INK) for x in range(4) for y in range(4) if (x + y) % 2]; p.done()
    p = P('pen', (34, 38, 72)); penguin(p, 80, 84, 66); p.done()
    for n, t, c in (('n10', '10', RED), ('n1', '1', GOLD), ('n7', '7', BLUE)): p = P(n, c); p.text((16, 16, 164, 164), t, CREAM if n != 'n1' else INK, 140); p.done()
    p = P('star', VIO); p.star(100, 106, 84, GOLD); p.done()
    p = P('brick', (196, 98, 70)); [p.rect(x + (30 if (y // 32) % 2 else 0), y, x + (30 if (y // 32) % 2 else 0) + 56, y + 28, (210 - (x * 7 + y * 3) % 26, 108, 78), 3) for y in range(0, 320, 32) for x in range(-60, 380, 60)]; p.done()
    p = P('window', (246, 226, 190)); [(p.rect(x, y, x + 70, y + 74, (92, 150, 190), 4, WHITE, 5), p.line([(x + 35, y), (x + 35, y + 74)], WHITE, 4)) for x in (18, 116, 214, 312) for y in (18, 122, 226)]; p.done()
    for k, (a, b) in enumerate((((226, 70, 62), CREAM), ((60, 140, 200), CREAM))): p = P(f'mat{k}', b); [p.rect(x, 0, x + 30, 300, a) for x in range(0, 300, 60)]; [p.rect(0, y, 300, y + 30, tuple(int(v * .8 + 40) for v in a)) for y in range(0, 300, 60)]; p.done()
    p = P('booth', (240, 236, 226)); p.text((20, 14, 680, 146), '轉播席　請勿餵食', RED, 100); p.done(); p = P('gate', (52, 40, 92)); p.rect(8, 8, 992, 172, None, 20, GOLD, 7); p.text((40, 16, 960, 164), '球員通道　霧先不要進來', CREAM, 96); p.done()
    p = P('tunnel', (26, 20, 46)); p.oval(150, 170, 140, 150, (70, 40, 120)); p.oval(150, 180, 100, 110, (120, 70, 180)); p.done(); p = P('arrow', (30, 60, 120)); [p.poly([(x, 30), (x + 50, 80), (x, 130), (x + 30, 130), (x + 80, 80), (x + 30, 30)], GOLD) for x in (30, 150, 270)]; p.done(); A.save('tex/LibCupPrint.png')
# the sky wraps once around; v 0 = horizon line at 40 % of the picture, the lower part is haze
SKIES = (((70, 150, 226), (150, 206, 240), (236, 240, 226), (255, 255, 252), .52), ((70, 96, 186), (246, 150, 110), (255, 214, 140), (255, 190, 160), .50), ((44, 54, 78), (86, 98, 122), (128, 134, 146), (120, 128, 146), .30), ((12, 14, 44), (34, 28, 84), (98, 60, 130), (90, 70, 140), .60))
def tile(a, b, seed):
    """smooth value noise, a rows by b columns, wrapping sideways"""
    g = np.random.default_rng(seed).random((a + 1, b)); g = np.concatenate([g, g[:, :1]], 1); y = np.linspace(0, a - 1e-3, 512); x = np.linspace(0, b - 1e-3, 1024); i, j = y.astype(int), x.astype(int); e = lambda t: t * t * (3 - 2 * t); u, v = e(y - i)[:, None], e(x - j)[None]; return (g[i][:, j] * (1 - v) + g[i][:, j + 1] * v) * (1 - u) + (g[i + 1][:, j] * (1 - v) + g[i + 1][:, j + 1] * v) * u
def sky(k):
    W, H = 2048, 1024; top, mid, low, cloud, cover = SKIES[k]; y = np.linspace(1, 0, H)[:, None]; h = np.clip((y - .30) / .70, 0, 1); f = lambda c: np.array(c, 'f')[None, None] / 255
    a = np.where(h[..., None] > .28, f(mid) + (f(top) - f(mid)) * np.clip((h[..., None] - .28) / .72, 0, 1) ** .8, f(low) + (f(mid) - f(low)) * (h[..., None] / .28)); a = np.repeat(a, W, 1)
    n = sum(tile(q, r_, s) * w for q, r_, s, w in ((5, 6, 11 + k, .5), (10, 12, 12 + k, .28), (22, 26, 13 + k, .22))); n = np.asarray(Image.fromarray((np.clip(n, 0, 1) * 255).astype('u1')).resize((W, H), Image.BICUBIC)).astype('f') / 255; m = np.clip((n - cover) / .10, 0, 1) * np.clip(h * 5, 0, 1) * np.clip(1.15 - h * .6, 0, 1); shade = np.clip((n - cover) / .34, 0, 1)
    c = f(cloud) * (1 - .22 * shade[..., None]) + f(mid) * .10; a = a + (c - a) * (m * (.95 if k != 3 else .45))[..., None]; im = Image.fromarray((np.clip(a, 0, 1) * 255).astype('u1')); d = ImageDraw.Draw(im); r = random.Random(4)
    if k == 3: [d.ellipse((x - q, yy - q, x + q, yy + q), fill=(255, 250, 226)) for x, yy, q in ((r.randrange(W), r.randrange(int(H * .55)), r.choice((1, 1, 1, 2))) for _ in range(420))]; d.ellipse((1480, 120, 1580, 220), fill=(255, 246, 214)); d.ellipse((1514, 108, 1602, 196), fill=tuple(int(v) for v in (18, 18, 54)))
    if k in (0, 1): g = Image.new('L', (W, H)); e = ImageDraw.Draw(g); x, yy, q = ((1500, 260, 46), (1420, 560, 70))[k]; e.ellipse((x - q, yy - q, x + q, yy + q), fill=255); g = Image.fromarray(np.maximum(np.asarray(g), (np.asarray(g.filter(ImageFilter.GaussianBlur(90))).astype('f') * 2.4).clip(0, 190).astype('u1'))); im = Image.composite(Image.new('RGB', (W, H), (255, 246, 206) if k == 0 else (255, 226, 160)), im, g)
    im.save(f'tex/LibCupSky{k}.png')
if __name__ == '__main__': os.makedirs('soccer', exist_ok=True); sheet(); [sky(k) for k in range(4)]
