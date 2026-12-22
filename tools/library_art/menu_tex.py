# Title lettering, notebook pages, tags and small icons for the menus.   python menu_tex.py   writes into ./tex
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops
from textures import noise
PI = math.pi; FD = 'C:/Windows/Fonts/'; INK = (58, 36, 92); CREAM = (255, 246, 222); TEAL = (26, 104, 108); RED = (212, 62, 58); GOLD = (250, 188, 66)
def heavy(size): f = ImageFont.truetype(FD + 'NotoSansTC-VF.ttf', size); f.set_variation_by_axes([900]); return f
F = lambda s, n='msjhbd.ttc': ImageFont.truetype(FD + n, int(s))
def grain(im, k=.06, f=9):
    a = np.asarray(im).astype('f'); h, w = a.shape[:2]; g = noise(256, 256, f, f, 4); g = np.asarray(Image.fromarray((g * 255).astype('u1')).resize((w, h), Image.BICUBIC)).astype('f') / 255; a[..., :3] = np.clip(a[..., :3] * (1 - k / 2 + k * g)[..., None], 0, 255); return Image.fromarray(a.astype('u1'), im.mode)
def ramp(size, top, bottom): w, h = size; t = np.linspace(0, 1, h)[:, None, None]; return Image.fromarray(np.broadcast_to(np.array(top) * (1 - t) + np.array(bottom) * t, (h, w, 3)).astype('u1').copy())
def grow(m, r): return m.filter(ImageFilter.GaussianBlur(r * .5)).point(lambda v: 255 if v > 12 else 0).filter(ImageFilter.GaussianBlur(1.2)) if r > 0 else m
def lay(base, mask, col, dx=0, dy=0): m = ImageChops.offset(mask, dx, dy) if dx or dy else mask; c = Image.new('RGBA', base.size, col + (255,)) if isinstance(col, tuple) else col.convert('RGBA'); c.putalpha(m); base.alpha_composite(c)

def logo():
    W, H = 1720, 1000; im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); glyphs = []; spec = (('紫', 320, 520, -7, 372), ('霧', 658, 472, 4, 372), ('宮', 1012, 492, -3, 398), ('殿', 1368, 454, 6, 398))
    # crystals and a tower stand behind the letters like a stage set
    back = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(back); rnd = random.Random(4)
    def crystal(x, y, h, w, lean): tip = (x + lean, y - h); a, b, c = (x - w, y), (x + w * .1, y + 10), (x + w, y); s1, s2 = (x - w * .9 + lean * .62, y - h * .64), (x + w * .95 + lean * .62, y - h * .60); mid = (x + w * .1 + lean * .7, y - h * .58); d.polygon([a, s1, tip, s2, c, b], fill=INK, outline=INK, width=16); d.polygon([a, s1, tip, mid, b], fill=(150, 92, 226)); d.polygon([b, mid, tip, s2, c], fill=(104, 54, 184)); d.polygon([s1, tip, mid], fill=(206, 164, 255)); d.polygon([tip, s2, mid], fill=(166, 112, 240))
    for x, y, h, w, l in ((230, 640, 420, 56, -46), (330, 640, 540, 70, -16), (450, 640, 440, 54, 22), (740, 600, 480, 50, 10), (1500, 600, 400, 50, 60)): crystal(x, y, h, w, l)
    x, y = 1150, 690; d.rectangle((x - 62, y - 470, x + 62, y), fill=INK); d.rectangle((x - 48, y - 458, x + 48, y), fill=(196, 88, 66)); [d.rectangle((x - 48, y - 458 + 38 * k, x + 48, y - 455 + 38 * k), fill=(166, 66, 54)) for k in range(12)]; d.polygon([(x - 84, y - 462), (x, y - 590), (x + 84, y - 462)], fill=INK); d.polygon([(x - 62, y - 470), (x, y - 566), (x + 62, y - 470)], fill=(44, 140, 124)); d.line([(x, y - 590), (x, y - 640)], fill=INK, width=9); d.polygon([(x + 2, y - 640), (x + 58, y - 622), (x + 2, y - 602)], fill=RED); d.ellipse((x - 40, y - 438, x + 40, y - 358), fill=INK); d.ellipse((x - 32, y - 430, x + 32, y - 366), fill=CREAM); d.line([(x, y - 398), (x, y - 422)], fill=INK, width=7); d.line([(x, y - 398), (x + 16, y - 390)], fill=INK, width=7)
    for ch, cx, cy, tilt, size in spec:
        g = Image.new('L', (W, H), 0); f = heavy(size); ImageDraw.Draw(g).text((cx, cy), ch, font=f, fill=255, anchor='mm'); glyphs.append(g.rotate(tilt, Image.BICUBIC, center=(cx, cy)))
    allg = Image.new('L', (W, H), 0)
    for g in glyphs: allg = ImageChops.lighter(allg, g)
    rim = grow(allg, 46); white = grow(allg, 74); bk = grow(back.split()[3], 14); shadow = ImageChops.lighter(white, bk).filter(ImageFilter.GaussianBlur(14)).point(lambda v: int(v * .42)); lay(im, shadow, (30, 14, 56), 8, 34); lay(im, bk, CREAM); im.alpha_composite(back)
    for k in range(26, 0, -2): lay(im, white, (206, 188, 172), 0, k)
    lay(im, white, CREAM); [lay(im, rim, (40, 22, 70), 0, k) for k in range(16, 0, -2)]; lay(im, rim, INK)
    for k, g in enumerate(glyphs):
        top, low, side = (((236, 206, 255), (150, 86, 232), (96, 46, 170)), ((255, 236, 150), (244, 142, 52), (186, 82, 34)))[k > 1]; [lay(im, g, side, 0, q) for q in range(12, 0, -2)]; lay(im, g, ramp((W, H), top, low)); hi = ImageChops.subtract(g, ImageChops.offset(g, 0, 9)); hi = hi.filter(ImageFilter.GaussianBlur(1)); lay(im, hi.point(lambda v: int(v * .75)), (255, 255, 255))
    # ribbon with the place
    d = ImageDraw.Draw(im); y = 790; q = [(360, y), (1360, y - 14), (1360, y + 88), (360, y + 102)]
    for s in (-1, 1): x = 860 + s * 500; o = -14 if s > 0 else 0; d.polygon([(x - s * 60, y + 34 + o), (x + s * 130, y + 22 + o), (x + s * 84, y + 78 + o), (x + s * 130, y + 132 + o), (x - s * 60, y + 134 + o)], fill=(150, 34, 44), outline=INK, width=9)
    d.polygon(q, fill=RED, outline=INK, width=10); d.line([(380, y + 14), (1342, y + 1)], fill=(244, 128, 108), width=5); t = Image.new('L', (W, H), 0); ImageDraw.Draw(t).text((860, y + 44), '銘傳大學　桃園校區', font=F(62), fill=255, anchor='mm'); t = t.rotate(.8, Image.BICUBIC, center=(860, y + 44)); lay(im, t, CREAM)
    # a paper plane with its trail
    d.line([(1420 + 9 * k, 250 - 34 * math.sin(k / 24 * PI) - 1.3 * k) for k in range(0, 14)], fill=CREAM, width=9); d.polygon([(1556, 202), (1670, 140), (1596, 256)], fill=INK, outline=INK, width=16); d.polygon([(1556, 202), (1670, 140), (1580, 220)], fill=(255, 255, 255)); d.polygon([(1580, 220), (1670, 140), (1596, 256)], fill=(204, 214, 236)); grain(im, .05).save('tex/LibMenuLogo.png'); print('logo', im.size)

def rr(d, box, r, **k): d.rounded_rectangle(box, r, **k)
def page(name, w, h, spread):
    """an open ring binder: teal cover, a few loose sheets, squared paper"""
    P = 34; im = Image.new('RGBA', (w + 2 * P, h + 2 * P), (0, 0, 0, 0)); sh = Image.new('L', im.size, 0); rr(ImageDraw.Draw(sh), (P, P + 10, P + w, P + h + 14), 34, fill=170); s = Image.new('RGBA', im.size, (26, 12, 48, 255)); s.putalpha(sh.filter(ImageFilter.GaussianBlur(13))); im.alpha_composite(s); d = ImageDraw.Draw(im); rr(d, (P, P, P + w, P + h), 34, fill=(18, 78, 84)); rr(d, (P + 6, P + 5, P + w - 6, P + h - 8), 30, fill=TEAL)
    for k in range(int(w / 26)): x = P + 26 + 26 * k; [d.line([(x, y), (x + 13, y)], fill=(120, 186, 178), width=3) for y in (P + 15, P + h - 18)] if x < P + w - 34 else None
    cx = P + w // 2; sheets = ((P + 26, cx - 4), (cx + 4, P + w - 26)) if spread else ((P + 30, P + w - 26),)
    for x0, x1 in sheets:
        for k, c in ((8, (214, 196, 160)), (5, (232, 216, 182)), (2, (244, 232, 202))): rr(d, (x0 - (k if x0 < cx and spread else 0), P + 30 + k // 2, x1 + (k if x1 > cx else 0), P + h - 30 + k), 14, fill=c)
        rr(d, (x0, P + 28, x1, P + h - 32), 14, fill=(255, 249, 232))
        for gx in range(x0 + 24, x1 - 10, 24): d.line([(gx, P + 36), (gx, P + h - 40)], fill=(236, 226, 214), width=1)
        for gy in range(P + 52, P + h - 40, 24): d.line([(x0 + 8, gy), (x1 - 8, gy)], fill=(236, 226, 214), width=1)
    if spread:
        a = np.asarray(im).astype('f').copy(); X = np.arange(im.width); k = 1 - .20 * np.exp(-np.abs(X - cx) / 26); a[P + 28:P + h - 32, :, :3] *= k[None, :, None]; im = Image.fromarray(a.clip(0, 255).astype('u1'), 'RGBA'); d = ImageDraw.Draw(im)
    rx = cx if spread else P + 32
    for k in range(6):
        y = P + 74 + (h - 170) * k / 5; [d.ellipse((rx + q * 24 - 9, y - 9, rx + q * 24 + 9, y + 9), fill=(60, 44, 74)) for q in ((-1, 1) if spread else (1,))]; b = (rx - 27, y - 15, rx + 27, y + 11); d.arc(b, 180, 360, fill=(96, 98, 118), width=11); d.arc((b[0] + 1, b[1] + 1, b[2] - 1, b[3]), 190, 320, fill=(226, 230, 240), width=5)
    grain(im, .05).save(f'tex/{name}.png'); print(name, im.size)

def small():
    rnd = random.Random(7); w, h = 760, 124; m = Image.new('L', (w, h), 0); d = ImageDraw.Draw(m); d.polygon([(4, 8), (w - 6, 3), (w - 44, h // 2), (w - 8, h - 4), (4, h - 9)], fill=255); a = Image.new('RGBA', (w, h), (255, 255, 255, 255)); a = grain(a, .07); a.putalpha(m.filter(ImageFilter.GaussianBlur(1.1))); a.save('tex/LibMenuTag.png')
    w, h = 220, 60; m = Image.new('L', (w, h), 0); d = ImageDraw.Draw(m); n = 9; d.polygon([(8 if k % 2 else 2, h * k / n) for k in range(n + 1)] + [(w - (8 if k % 2 else 2), h * k / n) for k in range(n, -1, -1)], fill=218); a = Image.new('RGBA', (w, h), (255, 255, 255, 255)); d = ImageDraw.Draw(a); [d.polygon([(x, 0), (x + 14, 0), (x - 26, h), (x - 40, h)], fill=(232, 226, 240)) for x in range(0, w + 60, 30)]; a.putalpha(m); a.save('tex/LibMenuTape.png')
    def icon(name, f): S = 384; im = Image.new('RGBA', (S, S), (255, 255, 255, 0)); f(ImageDraw.Draw(im), S); im.resize((96, 96), Image.LANCZOS).save(f'tex/LibMenu{name}.png')
    W_ = (255, 255, 255, 255); C = (0, 0, 0, 0)
    icon('Play', lambda d, s: d.polygon([(s * .28, s * .16), (s * .84, s * .5), (s * .28, s * .84)], fill=W_)); icon('New', lambda d, s: [rr(d, (s * .41, s * .14, s * .59, s * .86), 20, fill=W_), rr(d, (s * .14, s * .41, s * .86, s * .59), 20, fill=W_)])
    icon('Book', lambda d, s: [d.polygon([(s * .08, s * .22), (s * .47, s * .30), (s * .47, s * .84), (s * .08, s * .74)], fill=W_), d.polygon([(s * .92, s * .22), (s * .53, s * .30), (s * .53, s * .84), (s * .92, s * .74)], fill=W_)])
    def gear(d, s): c = s / 2; d.polygon([(c + s * (.45 if (k // 2) % 2 == 0 else .33) * math.cos(PI * k / 16), c + s * (.45 if (k // 2) % 2 == 0 else .33) * math.sin(PI * k / 16)) for k in range(32)], fill=W_); d.ellipse((c - s * .15, c - s * .15, c + s * .15, c + s * .15), fill=C)
    icon('Gear', gear); icon('Exit', lambda d, s: [rr(d, (s * .14, s * .10, s * .60, s * .90), 18, outline=W_, width=36), rr(d, (s * .36, s * .43, s * .74, s * .57), 8, fill=W_), d.polygon([(s * .68, s * .26), (s * .94, s * .5), (s * .68, s * .74)], fill=W_)])
    icon('Save', lambda d, s: [d.polygon([(s * .24, s * .08), (s * .76, s * .08), (s * .76, s * .92), (s * .5, s * .68), (s * .24, s * .92)], fill=W_)]); icon('Home', lambda d, s: [d.polygon([(s * .06, s * .52), (s * .5, s * .10), (s * .94, s * .52)], fill=W_), rr(d, (s * .20, s * .46, s * .80, s * .88), 10, fill=W_), rr(d, (s * .42, s * .60, s * .58, s * .90), 4, fill=C)])
    icon('Paw', lambda d, s: [d.ellipse((s * .26, s * .44, s * .74, s * .88), fill=W_)] + [d.ellipse((s * x - s * .105, s * y - s * .135, s * x + s * .105, s * y + s * .135), fill=W_) for x, y in ((.17, .42), (.37, .22), (.63, .22), (.83, .42))])
if __name__ == '__main__': logo(); page('LibMenuSpread', 1800, 1010, True); small()
