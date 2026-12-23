# Fibre network textures for level 09. Run next to textures.py, writes into ./tex like the rest.
# python fiber_tex.py
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from textures import noise, save, poster, mix

rnd = random.Random(9); PI = math.pi
F = lambda size, bold=True: ImageFont.truetype('C:/Windows/Fonts/msjhbd.ttc' if bold else 'C:/Windows/Fonts/msjh.ttc', size)
A = lambda size: ImageFont.truetype('C:/Windows/Fonts/ariblk.ttf', size)
INK = (14, 18, 40); CY = (60, 230, 255); OR = (255, 140, 50); WH = (240, 246, 255); VIO = (150, 70, 220)


def arr(im, w, h): return np.asarray(im.convert('RGB').resize((w, h), Image.LANCZOS)) / 255.
def mid(d, xy, text, font, fill): d.text(xy, text, font=font, fill=fill, anchor='mm')


def wrap(draw_fn, n, k=2):
    """draw at nine offsets so the picture tiles"""
    im = Image.new('RGB', (n * k, n * k)); d = ImageDraw.Draw(im)
    for ox in (-n * k, 0, n * k):
        for oy in (-n * k, 0, n * k): draw_fn(d, ox, oy, k)
    return im


# ---------- glass top of a lane: u across, v along the ride ----------
N = 512; u = np.linspace(0, 1, N)[None, :]; base = np.ones((N, N))
glass = np.zeros((N, N, 3)) + np.array((.05, .10, .22))
glass += np.array((.10, .22, .40)) * ((np.abs(u - .5) * 2) ** 3)[..., None]
for i in range(70):
    x = rnd.randrange(N); w = rnd.choice((1, 1, 2)); c = np.array(rnd.choice(((.20, .50, .85), (.12, .30, .60), (.30, .80, 1.0), (.10, .20, .45))))
    glass[:, x:x + w] = glass[:, x:x + w] * .4 + c * .6
streak = noise(N, N, 3, 1, 3)
glass *= (.85 + .3 * streak)[..., None]
dots = Image.new('L', (N, N)); d = ImageDraw.Draw(dots)
for _ in range(60):
    x, y = rnd.randrange(N), rnd.randrange(N); d.ellipse((x - 2, y - 6, x + 2, y + 6), fill=rnd.randint(120, 255))
dots = np.asarray(dots.filter(ImageFilter.GaussianBlur(1.2))) / 255.
glass += np.array((.6, .9, 1.0)) * dots[..., None] * .6
edge = np.repeat((np.abs(u - .5) > .47) * 1.0, N, 0); glass = glass * (1 - edge[..., None] * .5) + np.array((.6, .8, 1)) * edge[..., None] * .3
save('LibFiberGlass', glass)

# ---------- server fronts: blades, vents and blinking lamps ----------
def blades(d, ox, oy, k):
    P = lambda *v: tuple(q * k for q in v)
    rows = 8; h = 512 / rows
    for r in range(rows):
        y = r * h; d.rounded_rectangle(P(ox / k + 6, oy / k + y + 4, ox / k + 506, oy / k + y + h - 4), 6 * k, fill=(28, 36, 62) if r % 3 else (44, 54, 88), outline=(8, 10, 24), width=3 * k)
        d.line(P(ox / k + 12, oy / k + y + 8, ox / k + 500, oy / k + y + 8), fill=(70, 86, 130), width=2 * k)
        kind = (r * 5) % 4; rr = random.Random(r)
        if kind == 0:
            for i in range(22): d.rounded_rectangle(P(ox / k + 24 + i * 12, oy / k + y + 16, ox / k + 30 + i * 12, oy / k + y + h - 16), 2 * k, fill=(10, 14, 30))
            for i in range(8): d.ellipse(P(ox / k + 320 + i * 22, oy / k + y + h / 2 - 6, ox / k + 332 + i * 22, oy / k + y + h / 2 + 6), fill=rr.choice((CY, OR, (90, 255, 160), WH, (40, 60, 90))))
        elif kind == 1:
            for i in range(30):
                for j in range(2): d.rectangle(P(ox / k + 24 + i * 15, oy / k + y + 18 + j * 16, ox / k + 33 + i * 15, oy / k + y + 27 + j * 16), fill=rr.choice((CY, (30, 44, 70), (30, 44, 70), OR, (30, 44, 70))))
        elif kind == 2:
            d.rounded_rectangle(P(ox / k + 24, oy / k + y + 14, ox / k + 250, oy / k + y + h - 14), 4 * k, fill=(6, 30, 46))
            d.line([P(ox / k + 30 + i * 7, oy / k + y + h / 2 + 12 * math.sin(i * .5 + r)) for i in range(32)], fill=CY, width=3 * k)
            for i in range(10): d.rounded_rectangle(P(ox / k + 280 + i * 22, oy / k + y + 18, ox / k + 296 + i * 22, oy / k + y + h - 18), 3 * k, fill=(10, 14, 30))
        else:
            for i in range(12): d.rounded_rectangle(P(ox / k + 24 + i * 40, oy / k + y + 16, ox / k + 56 + i * 40, oy / k + y + h - 16), 4 * k, fill=(60, 74, 110), outline=(10, 14, 30), width=2 * k); d.ellipse(P(ox / k + 34 + i * 40, oy / k + y + h / 2 - 4, ox / k + 42 + i * 40, oy / k + y + h / 2 + 4), fill=rr.choice((CY, OR, (90, 255, 160))))
srv = arr(wrap(blades, 512), 512, 512); save('LibServer', srv * (.9 + .1 * noise(512, 512, 4, 4, 3))[..., None])

# ---------- cable jacket, the vertex tint gives the colour ----------
im = Image.new('L', (256, 512), 230); d = ImageDraw.Draw(im)
for x in range(0, 256, 16): d.line((x, 0, x, 512), fill=210, width=3)
d.rectangle((118, 0, 138, 512), fill=150)
txt = Image.new('L', (512, 40), 0); e = ImageDraw.Draw(txt); e.text((4, 2), 'MCU  CAT6  1 Gbps  ▸  MCU  CAT6', font=A(26), fill=255); txt = txt.rotate(90, expand=True)
im.paste(Image.new('L', txt.size, 120), (110, 0), txt)
cab = np.asarray(im.filter(ImageFilter.GaussianBlur(.8))) / 255.; cab = cab * (.9 + .1 * noise(512, 256, 6, 3, 3))
save('LibCable', np.dstack([cab, cab, cab]))

# ---------- bricks of the firewall (coloured, the tint is not used) ----------
def bricks(d, ox, oy, k):
    rows = 8; h = 512 / rows; w = 128; rr = random.Random(3)
    for r in range(rows):
        sh = (r % 2) * w / 2
        for i in range(-1, 5):
            x0 = i * w + sh; c = rr.choice(((206, 74, 44), (186, 60, 40), (222, 98, 52), (170, 52, 46), (196, 84, 60)))
            d.rounded_rectangle(((ox / k + x0 + 4) * k, (oy / k + r * h + 4) * k, (ox / k + x0 + w - 4) * k, (oy / k + r * h + h - 4) * k), 8 * k, fill=c)
            d.line(((ox / k + x0 + 10) * k, (oy / k + r * h + 9) * k, (ox / k + x0 + w - 12) * k, (oy / k + r * h + 9) * k), fill=tuple(min(255, q + 40) for q in c), width=3 * k)
im = wrap(bricks, 512); im2 = Image.new('RGB', im.size, (120, 100, 110)); im2.paste(im, (0, 0), Image.fromarray((np.asarray(im.convert('L')) > 20).astype('uint8') * 255))
b = arr(im2, 512, 512); soot = poster(noise(512, 512, 5, 5, 4), 5)
save('LibBrick', b * (.8 + .3 * soot)[..., None], np.full((512, 512), .25))

# ---------- packet crate: a purple parcel full of spam ----------
im = Image.new('RGB', (1024, 1024), (70, 30, 112)); d = ImageDraw.Draw(im)
d.rounded_rectangle((40, 40, 984, 984), 60, fill=(110, 52, 168), outline=(230, 210, 255), width=18)
for q in (0, 1): d.line((90, 90 + q * 844, 934, 90 + q * 844), fill=(150, 90, 210), width=10)
d.rounded_rectangle((210, 250, 814, 650), 30, fill=(246, 240, 255)); d.line((220, 262, 512, 470, 804, 262), fill=(110, 52, 168), width=26, joint='curve')
d.line((220, 640, 420, 450), fill=(200, 180, 230), width=14); d.line((804, 640, 604, 450), fill=(200, 180, 230), width=14)
mid(d, (512, 790), 'SPAM', A(150), (255, 214, 90))
for x, y in ((130, 140), (894, 140), (130, 884), (894, 884)): d.ellipse((x - 26, y - 26, x + 26, y + 26), fill=(230, 210, 255))
crate = arr(im, 512, 512); stain = poster(np.clip(noise(512, 512, 4, 4, 4) * 1.8 - .7, 0, 1), 4)
save('LibCrate', mix(crate, (.30, .10, .45), stain * .5), np.zeros((512, 512)))

# ---------- tunnel wall: hexagon cells with circuit traces ----------
def hexes(d, ox, oy, k):
    cols, rows = 8, 14; dx = 512 / cols; dy = 512 / rows; r = dx / 1.5 * .5 * 1.0; rr = random.Random(7)
    for j in range(rows + 1):
        for i in range(cols * 2 + 1):
            cx = i * dx / 2; cy = j * dy + (dy / 2 if i % 2 else 0); lit = rr.random()
            pts = [((ox / k + cx + r * .96 * math.cos(t)) * k, (oy / k + cy + r * .96 * 1.0 * math.sin(t) * (dy / (math.sqrt(3) * r))) * k) for t in np.linspace(0, 2 * PI, 7)[:-1]]
            d.polygon(pts, fill=(26, 60, 120) if lit < .12 else (14, 22, 52) if lit < .7 else (10, 16, 40), outline=(50, 110, 190), width=2 * k)
            if lit > .93: d.ellipse(((ox / k + cx - 5) * k, (oy / k + cy - 5) * k, (ox / k + cx + 5) * k, (oy / k + cy + 5) * k), fill=(120, 240, 255))
im = wrap(hexes, 512); d = ImageDraw.Draw(im)
for _ in range(14):
    x, y = rnd.randrange(1024), rnd.randrange(1024); pts = [(x, y)]
    for _ in range(6): x += rnd.choice((-1, 1)) * rnd.randint(30, 120); pts.append((x, y)); y += rnd.choice((-1, 1)) * rnd.randint(30, 120); pts.append((x, y))
    d.line(pts, fill=(60, 200, 255), width=3); d.ellipse((x - 7, y - 7, x + 7, y + 7), fill=(255, 170, 80))
save('LibHexPanel', arr(im, 512, 512))

# ---------- raised floor of the server hall, four tiles per 2 m ----------
im = Image.new('RGB', (1024, 1024), (24, 28, 44)); d = ImageDraw.Draw(im); t = 256
for i in range(4):
    for j in range(4):
        c = [(76, 88, 118), (84, 96, 126), (70, 82, 110)][(i * 3 + j) % 3]; d.rounded_rectangle((i * t + 6, j * t + 6, i * t + t - 6, j * t + t - 6), 10, fill=c)
        d.line((i * t + 14, j * t + 12, i * t + t - 14, j * t + 12), fill=tuple(q + 24 for q in c), width=3)
        if (i + j) % 2 == 0:
            for a in range(8):
                for b in range(8): d.ellipse((i * t + 32 + a * 26 - 5, j * t + 32 + b * 26 - 5, i * t + 32 + a * 26 + 5, j * t + 32 + b * 26 + 5), fill=(34, 40, 60))
save('LibDataFloor', arr(im, 512, 512) * (.9 + .15 * noise(512, 512, 5, 5, 3))[..., None], np.zeros((512, 512)))


# ---------- glowing signs, white on black ----------
def sign(name, big, small, col):
    im = Image.new('RGB', (1024, 256), (0, 0, 0)); d = ImageDraw.Draw(im)
    d.rounded_rectangle((14, 14, 1010, 242), 40, outline=col, width=10)
    mid(d, (512, 112), big, F(104), col); mid(d, (512, 200), small, A(40), tuple(int(q * .75) for q in col))
    a = np.asarray(im.filter(ImageFilter.GaussianBlur(1.2))) / 255.; h = np.asarray(im.filter(ImageFilter.GaussianBlur(14))) / 255.
    glow = Image.fromarray((np.clip(a + h * .5, 0, 1) * 255).astype('uint8')).resize((512, 128), Image.LANCZOS); save(name, np.asarray(glow) / 255.)
sign('LibSign0', '光纖出口', 'CC  FIBER  GATE', CY); sign('LibSign1', '相位隧道', 'PHASE  TUNNEL', (255, 200, 120)); sign('LibSign2', '超頻區', 'OVERCLOCK', (255, 120, 200))


# ---------- interface marks, white on alpha ----------
def icon(name, draw, n=128):
    im = Image.new('RGBA', (n * 4, n * 4), (255, 255, 255, 0)); draw(ImageDraw.Draw(im)); im.resize((n, n), Image.LANCZOS).save('tex/' + name + '.png')
WT = (255, 255, 255, 255); CL = (255, 255, 255, 0)
hexa = lambda r, c=256: [(c + r * math.cos(t + PI / 2), c + r * math.sin(t + PI / 2)) for t in np.linspace(0, 2 * PI, 7)[:-1]]
icon('LibHexOn', lambda d: (d.polygon(hexa(236), fill=WT), d.polygon(hexa(150), fill=(255, 255, 255, 120)), d.polygon([(286, 150), (196, 290), (250, 290), (226, 380), (320, 236), (266, 236)], fill=WT)))
icon('LibHexOff', lambda d: (d.polygon(hexa(236), fill=WT), d.polygon(hexa(190), fill=CL)))
icon('LibPhase', lambda d: (d.ellipse((24, 24, 488, 488), fill=WT), d.ellipse((70, 70, 442, 442), fill=CL), d.pieslice((110, 110, 402, 402), 90, 270, fill=WT)))
print('FIBER TEX DONE')


# ---------- floating signs of the data city, 1024 x 512 each, bright on dark so they can be shown as light ----------
def sign(i, big, small, a, b, deco):
    W_, H_ = 2048, 1024; im = Image.new('RGB', (W_, H_), (6, 8, 26)); d = ImageDraw.Draw(im)
    for y in range(0, H_, 8): d.line((0, y, W_, y), fill=(12, 16, 44), width=2)
    deco(d, W_, H_, a, b)
    lay = Image.new('RGB', (W_, H_)); q = ImageDraw.Draw(lay); s = 330
    while q.textlength(big, font=F(s)) > W_ * .86: s -= 10
    q.text((W_ / 2, H_ * .43), big, font=F(s), fill=a, anchor='mm'); q.text((W_ / 2, H_ * .78), small, font=F(118), fill=b, anchor='mm')
    glow = lay.filter(ImageFilter.GaussianBlur(26)); out = np.asarray(im, float) + np.asarray(glow, float) * .75; m = np.asarray(lay.convert('L'), float)[..., None] / 255; m = np.minimum(1, m * 2.2); out = out * (1 - m) + np.asarray(lay, float) * m
    Image.fromarray(np.clip(out, 0, 255).astype('uint8')).resize((1024, 512), Image.LANCZOS).save(f'tex/LibNetSign{i}.png')


def rays(d, w, h, a, b):
    for k in range(24): t = k * PI / 12; d.polygon([(w / 2, h * .45), (w / 2 + 2400 * math.cos(t), h * .45 + 2400 * math.sin(t)), (w / 2 + 2400 * math.cos(t + .13), h * .45 + 2400 * math.sin(t + .13))], fill=tuple(int(c * .16) for c in a))
def bars_(d, w, h, a, b):
    for k in range(32): v = .25 + .65 * abs(math.sin(k * .7) * math.cos(k * .31)); d.rectangle((k * 64 + 8, h - h * v * .55, k * 64 + 52, h), fill=tuple(int(c * .20) for c in (a if k % 2 else b)))
def loadbar(d, w, h, a, b): d.rounded_rectangle((180, h * .88, w - 180, h * .95), 30, outline=a, width=8); d.rounded_rectangle((196, h * .895, w - 330, h * .935), 20, fill=a)
def dots(d, w, h, a, b):
    for x in range(40):
        for y in range(20): r = 4 + 12 * abs(math.sin(x * .4 + y * .6)); d.ellipse((x * 52 + 20 - r, y * 52 + 20 - r, x * 52 + 20 + r, y * 52 + 20 + r), fill=tuple(int(c * .15) for c in (a if (x + y) % 3 else b)))
def waves(d, w, h, a, b):
    for k in range(7): d.arc((w / 2 - 160 * k - 60, h * .1 - 40 * k, w / 2 + 160 * k + 60, h * 1.2 + 120 * k), 200, 340, fill=tuple(int(c * .28) for c in (a if k % 2 else b)), width=26)
PK = (255, 90, 170); YL = (255, 214, 90); MT = (90, 255, 170)
for i, z in enumerate((('光纖 10G', '全校最快　不用排隊', CY, WH, rays), ('載入中 99%', '再等一下下就好', YL, WH, loadbar), ('PING 3 ms', '比你舉手還快', MT, WH, bars_), ('404 早餐', '找不到您要的蛋餅', PK, YL, dots), ('免費 Wi-Fi', '密碼請問隔壁同學', CY, PK, waves), ('備份了沒？', '期末前記得存檔', OR, WH, bars_))): sign(i, *z)
