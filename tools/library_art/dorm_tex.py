# Textures for level 12: vinyl floor tiles, the gingham sheet, the quilt, the starry curtain, the night and dawn skies outside the balcony,
# the dorm posters and the small direction icons of the HUD.
# python dorm_tex.py      writes into ./tex like the other texture scripts
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from textures import noise, save, poster, mix

rnd = random.Random(12); PI = math.pi
F = lambda size, bold=True: ImageFont.truetype('C:/Windows/Fonts/msjhbd.ttc' if bold else 'C:/Windows/Fonts/msjh.ttc', size)


def arr(im): return np.asarray(im.convert('RGB')) / 255.


def star_pts(x, y, r, k=.45, n=5, a0=-PI / 2): return [(x + (r if i % 2 == 0 else r * k) * math.cos(a0 + PI * i / n), y + (r if i % 2 == 0 else r * k) * math.sin(a0 + PI * i / n)) for i in range(2 * n)]


def moon_pts(x, y, r, a=0):  # crescent opening to the right
    o = [(x + r * math.cos(t), y + r * math.sin(t)) for t in np.linspace(PI * .25, PI * 1.75, 22)]
    i = [(x + r * .35 + r * .78 * math.cos(t), y + r * .78 * math.sin(t)) for t in np.linspace(PI * 1.62, PI * .38, 18)]
    return [(x + (px - x) * math.cos(a) - (py - y) * math.sin(a), y + (px - x) * math.sin(a) + (py - y) * math.cos(a)) for px, py in o + i]


# ---------- vinyl floor: 2 x 2 worn speckled tiles, two tones ----------
N = 512; im = Image.new('RGB', (N, N)); d = ImageDraw.Draw(im); h = N // 2
for i in range(2):
    for j in range(2):
        c = (206, 200, 186) if (i + j) % 2 == 0 else (176, 178, 172); d.rectangle((i * h, j * h, i * h + h, j * h + h), fill=c)
for k in range(6000):
    x, y = rnd.uniform(0, N), rnd.uniform(0, N); r = rnd.choice((1, 1, 1.5, 2)); g = rnd.choice(((120, 118, 110), (236, 232, 222), (150, 140, 128)))
    d.ellipse((x - r, y - r, x + r, y + r), fill=g)
for k in (0, h, N): d.line((k, 0, k, N), fill=(120, 116, 108), width=3); d.line((0, k, N, k), fill=(120, 116, 108), width=3)
v = arr(im.filter(ImageFilter.GaussianBlur(.7))) * (.92 + .10 * noise(N, N, 4, 4, 3))[..., None]
save('LibVinyl', v)

# ---------- gingham sheet ----------
N = 512; x = (np.arange(N) // 32) % 2; a = x[None, :] * 1.0; b = x[:, None] * 1.0
g = (a + b) / 2; c = mix((.97, .97, .95), (.48, .64, .86), g * .9)
c *= (.94 + .07 * noise(N, N, 2, 60, 2))[..., None]
save('LibSheet', c)

# ---------- quilt: cream cotton with stars and little moons, quilted diamonds ----------
N = 512; im = Image.new('RGB', (N, N), (246, 236, 214)); d = ImageDraw.Draw(im)
for k in range(60):
    x, y = rnd.uniform(0, N), rnd.uniform(0, N); r = rnd.uniform(10, 18); col = rnd.choice(((240, 150, 70), (90, 170, 170), (240, 140, 160), (250, 205, 80)))
    for dx in (-N, 0, N):
        for dy in (-N, 0, N):
            if rnd.random() < .7: d.polygon([(p[0] + dx, p[1] + dy) for p in star_pts(x, y, r)], fill=col)
            else: d.polygon([(p[0] + dx, p[1] + dy) for p in moon_pts(x, y, r * .9, rnd.uniform(0, 6))], fill=col)
for k in range(-N, 2 * N, 64): d.line((k, 0, k + N, N), fill=(222, 206, 180), width=3); d.line((k + N, 0, k, N), fill=(222, 206, 180), width=3)
save('LibQuilt', arr(im.filter(ImageFilter.GaussianBlur(.6))) * (.93 + .08 * noise(N, N, 6, 6, 3))[..., None])

# ---------- curtain: navy cotton with gold stars, vertical folds ----------
N = 512; im = Image.new('RGB', (N, N), (36, 52, 104)); d = ImageDraw.Draw(im)
for k in range(46):
    x, y = rnd.uniform(0, N), rnd.uniform(0, N); r = rnd.uniform(6, 13)
    for dx in (-N, 0, N):
        for dy in (-N, 0, N):
            if k % 6 == 0: d.polygon([(p[0] + dx, p[1] + dy) for p in moon_pts(x, y, r * 1.3, .4)], fill=(250, 226, 140))
            else: d.polygon([(p[0] + dx, p[1] + dy) for p in star_pts(x, y, r)], fill=(250, 214, 110))
c = arr(im.filter(ImageFilter.GaussianBlur(.5)))
fold = .80 + .22 * (.5 + .5 * np.sin(np.linspace(0, 2 * PI * 4, N)))[None, :] * np.ones((N, 1))
save('LibCurtain', c * fold[..., None] * (.95 + .06 * noise(N, N, 2, 40, 2))[..., None])


# ---------- the night outside: moon, stars, the campus on its hill, a purple haze over the town ----------
def skyline(d, hz, W, lit, dawn=False):
    rng = random.Random(3)
    for k in range(6):  # Guishan hills
        x0 = k * W / 5 - 260; d.ellipse((x0, hz - 150 - 50 * (k % 2), x0 + 760, hz + 300), fill=(58, 60, 96) if not dawn else (150, 120, 140))
    for x, w, hh in ((120, 220, 260), (380, 160, 190), (600, 300, 320), (960, 200, 230), (1200, 260, 290), (1420, 120, 170)):
        base = (34, 36, 62) if not dawn else (186, 160, 160)
        d.rectangle((x, hz - hh, x + w, hz + 60), fill=base); d.rectangle((x - 6, hz - hh - 10, x + w + 6, hz - hh), fill=tuple(int(v * .85) for v in base))
        for r in range(int(hh / 32)):
            for q in range(int(w / 34)):
                on = rng.random() < lit
                c = ((255, 214, 130) if rng.random() < .8 else (150, 210, 255)) if on else ((50, 54, 86) if not dawn else (210, 196, 200))
                d.rectangle((x + 10 + q * 34, hz - hh + 14 + r * 32, x + 28 + q * 34, hz - hh + 30 + r * 32), fill=c)
    d.rectangle((0, hz + 40, W, 2000), fill=(26, 30, 52) if not dawn else (120, 130, 110))
    for k in range(30):  # tree tops along the road
        x = rng.uniform(-40, W + 40); r = rng.uniform(60, 110); y = hz + rng.uniform(10, 70)
        for j in range(5):
            dx, dy, rr = rng.uniform(-.7, .7) * r, rng.uniform(-.6, .2) * r, r * rng.uniform(.5, .8)
            col = rng.choice(((24, 40, 48), (30, 48, 54), (20, 34, 42))) if not dawn else rng.choice(((90, 120, 80), (104, 136, 86), (80, 110, 76)))
            d.ellipse((x + dx - rr, y + dy - rr, x + dx + rr, y + dy + rr), fill=col)


W, H = 1536, 960; hz = int(H * .66); yy = np.linspace(1, 0, H)[:, None] * np.ones((1, W))
sky = mix((.30, .22, .44), (.05, .07, .20), np.clip((yy - .30) * 1.7, 0, 1))
im = Image.fromarray((np.clip(sky, 0, 1) * 255).astype('uint8')); d = ImageDraw.Draw(im)
for k in range(520):
    x, y = rnd.uniform(0, W), rnd.uniform(0, hz - 60); r = rnd.choice((.8, 1, 1, 1.4, 2)); a = int(140 + rnd.random() * 115)
    d.ellipse((x - r, y - r, x + r, y + r), fill=(a, a, min(255, a + 20)))
for k in range(9): x, y = rnd.uniform(0, W), rnd.uniform(20, hz - 200); d.polygon(star_pts(x, y, 7, .35, 4, 0), fill=(255, 250, 220))
mx, my, mr = 470, 210, 74
halo = Image.new('L', (W, H), 0); ImageDraw.Draw(halo).ellipse((mx - mr * 3, my - mr * 3, mx + mr * 3, my + mr * 3), fill=90); halo = halo.filter(ImageFilter.GaussianBlur(60))
im = Image.composite(Image.new('RGB', (W, H), (150, 170, 230)), im, halo); d = ImageDraw.Draw(im)
d.ellipse((mx - mr, my - mr, mx + mr, my + mr), fill=(250, 248, 226))
for k in range(9): x, y, r = mx + rnd.uniform(-45, 45), my + rnd.uniform(-45, 45), rnd.uniform(6, 16); d.ellipse((x - r, y - r, x + r, y + r), fill=(226, 224, 204))
skyline(d, hz, W, .30)
c = arr(im.filter(ImageFilter.GaussianBlur(1.1)))
haze = noise(H, W, 2, 5, 4); band = np.exp(-((yy - .30) / .10) ** 2)
c = mix(c, (.55, .30, .70), np.clip(haze * 1.3 - .3, 0, 1) * band * .55)
save('LibNightSky', c)

# ---------- the same view at six in the morning ----------
sky = mix((1.0, .80, .58), (.50, .66, .92), np.clip((yy - .30) * 1.5, 0, 1))
cl = noise(H, W, 2, 4, 5); puff = np.clip((cl - .52) * 3, 0, 1) * np.exp(-((yy - .62) / .14) ** 2)
sky = mix(sky, (1.0, .84, .84), puff * .8)
im = Image.fromarray((np.clip(sky, 0, 1) * 255).astype('uint8')); d = ImageDraw.Draw(im)
sx, sy = 1060, hz - 40
glo = Image.new('L', (W, H), 0); ImageDraw.Draw(glo).ellipse((sx - 260, sy - 260, sx + 260, sy + 260), fill=170); glo = glo.filter(ImageFilter.GaussianBlur(70))
im = Image.composite(Image.new('RGB', (W, H), (255, 236, 170)), im, glo); d = ImageDraw.Draw(im)
d.ellipse((sx - 70, sy - 70, sx + 70, sy + 70), fill=(255, 250, 220))
skyline(d, hz, W, .05, True)
save('LibDawnSky', arr(im.filter(ImageFilter.GaussianBlur(1.1))))

# ---------- posters: dorm rules (door), concert (back wall), calendar (left), the campus cat (right) ----------
N = 1024; h = N // 2; im = Image.new('RGB', (N, N), (240, 236, 226)); d = ImageDraw.Draw(im)
# top left: dorm rules
d.rectangle((0, 0, h, h), fill=(250, 248, 240)); d.rectangle((14, 14, h - 14, 104), fill=(46, 80, 140))
d.text((h / 2, 60), 'N 宿舍公約', font=F(46), fill=(255, 255, 255), anchor='mm')
for k, t in enumerate(('一、00:00 熄燈，請保持安靜', '二、晚歸請先登記', '三、勿在寢室煮火鍋', '四、垃圾請分類', '五、夜間聽到敲門聲', '　　請勿開門')):
    d.text((40, 140 + k * 56), t, font=F(30, k != 4), fill=(40, 40, 60) if k < 4 else (170, 40, 60))
d.text((h - 40, h - 40), '宿舍輔導組', font=F(24, False), fill=(90, 90, 110), anchor='rm')
# top right: concert poster
d.rectangle((h, 0, N, h), fill=(40, 30, 70))
for k in range(9): d.ellipse((h + 40 + k * 50, 40 + (k % 3) * 30, h + 70 + k * 50, 70 + (k % 3) * 30), fill=(250, 200, 90))
d.text((h + h / 2, 180), '紫霧樂團', font=F(70), fill=(255, 150, 220), anchor='mm')
d.text((h + h / 2, 260), '午夜巡演', font=F(44), fill=(255, 240, 200), anchor='mm')
d.polygon([(h + 150, 460), (h + 256, 300), (h + 362, 460)], fill=(120, 80, 200)); d.ellipse((h + 226, 330, h + 286, 390), fill=(255, 240, 200))
d.text((h + h / 2, 486), '12.31  銘傳大禮堂', font=F(26), fill=(255, 240, 200), anchor='mm')
# bottom left: December calendar
d.rectangle((0, h, h, N), fill=(255, 255, 252)); d.rectangle((0, h, h, h + 96), fill=(220, 70, 70))
d.text((h / 2, h + 48), '2026　十二月', font=F(44), fill=(255, 255, 255), anchor='mm')
for c_, t in enumerate('日一二三四五六'): d.text((40 + c_ * 72, h + 130), t, font=F(26), fill=(200, 60, 60) if c_ in (0, 6) else (60, 60, 70), anchor='mm')
day = 1
for r in range(5):
    for c_ in range(7):
        if r == 0 and c_ < 2: continue
        if day > 31: break
        x, y = 40 + c_ * 72, h + 180 + r * 62; d.text((x, y), str(day), font=F(28, False), fill=(60, 60, 70), anchor='mm')
        if day == 21: d.ellipse((x - 26, y - 26, x + 26, y + 26), outline=(220, 70, 70), width=4)
        if day == 25: d.text((x, y + 24), '期末', font=F(14), fill=(220, 70, 70), anchor='mm')
        day += 1
# bottom right: the campus cat
d.rectangle((h, h, N, N), fill=(255, 226, 150)); d.text((h + h / 2, h + 64), '校貓　阿橘', font=F(56), fill=(120, 60, 20), anchor='mm')
cx, cy = h + h / 2, h + 270
d.ellipse((cx - 120, cy - 100, cx + 120, cy + 110), fill=(248, 160, 70))
for q in (-1, 1): d.polygon([(cx + q * 40, cy - 80), (cx + q * 120, cy - 150), (cx + q * 110, cy - 30)], fill=(248, 160, 70))
for q in (-1, 1): d.ellipse((cx + q * 50 - 16, cy - 20, cx + q * 50 + 16, cy + 16), fill=(40, 30, 30))
d.ellipse((cx - 50, cy + 20, cx + 50, cy + 90), fill=(255, 245, 230)); d.polygon([(cx - 12, cy + 30), (cx + 12, cy + 30), (cx, cy + 44)], fill=(230, 110, 120))
for k in range(3): d.rectangle((cx - 30 + k * 24, cy - 96, cx - 22 + k * 24, cy - 60), fill=(210, 110, 40))
d.text((h + h / 2, N - 78), '晚上常在陽台散步', font=F(30), fill=(120, 60, 20), anchor='mm')
d.text((h + h / 2, N - 36), '請勿餵食', font=F(26, False), fill=(160, 80, 30), anchor='mm')
for x0, y0 in ((0, 0), (h, 0), (0, h), (h, h)): d.rectangle((x0, y0, x0 + h - 1, y0 + h - 1), outline=(255, 255, 255), width=10)
save('LibDormPoster', arr(im))


# ---------- direction icons for the HUD: white glyphs, tinted in Unity ----------
def icon(name, draw):
    S = 192; m = Image.new('L', (S, S), 0); d = ImageDraw.Draw(m); draw(d, S)
    a = np.asarray(m.filter(ImageFilter.GaussianBlur(1.2))) / 255.; save(name, np.ones((S, S, 3)), a)


def door_icon(d, S):
    d.rounded_rectangle((52, 20, 140, 176), 8, outline=255, width=14); d.ellipse((108, 92, 126, 110), fill=255); d.rectangle((40, 168, 152, 180), fill=255)
def window_icon(d, S):
    d.rounded_rectangle((26, 30, 166, 166), 10, outline=255, width=12); d.line((96, 30, 96, 166), fill=255, width=10); d.line((26, 98, 166, 98), fill=255, width=10)
    d.polygon(moon_pts(62, 62, 18), fill=255)
def closet_icon(d, S):
    d.rounded_rectangle((34, 18, 158, 178), 8, outline=255, width=12); d.line((96, 18, 96, 178), fill=255, width=10)
    for x in (80, 112): d.ellipse((x - 7, 92, x + 7, 106), fill=255)
def bunk_icon(d, S):
    for y in (50, 120): d.rounded_rectangle((28, y, 164, y + 24), 6, fill=255)
    for x in (30, 150): d.rectangle((x, 24, x + 12, 176), fill=255)
    d.polygon([(96, 4), (78, 30), (114, 30)], fill=255)


icon('LibIconDoor', door_icon); icon('LibIconWindow', window_icon); icon('LibIconCloset', closet_icon); icon('LibIconBunk', bunk_icon)
print('DORM TEX DONE')
