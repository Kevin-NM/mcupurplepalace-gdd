# Toy robot lab textures for level 08. Run next to textures.py, writes into ./tex like the rest.
# python lab_tex.py
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from textures import noise, save, poster, mix

rnd = random.Random(8); PI = math.pi
F = lambda size, bold=True: ImageFont.truetype('C:/Windows/Fonts/msjhbd.ttc' if bold else 'C:/Windows/Fonts/msjh.ttc', size)
A = lambda size: ImageFont.truetype('C:/Windows/Fonts/ariblk.ttf', size)
CREAM = (240, 226, 196); ORANGE = (236, 112, 48); TEAL = (40, 128, 130); DEEP = (20, 62, 78); INK = (22, 24, 44); GOLD = (250, 190, 70); VIO = (150, 80, 220)


def arr(im, w, h): return np.asarray(im.convert('RGB').resize((w, h), Image.LANCZOS)) / 255.


def mid(d, xy, text, font, fill): d.text(xy, text, font=font, fill=fill, anchor='mm')


# ---------- painted metals, the vertex tint brings the colour ----------
N = 512; cloud = noise(N, N, 4, 4, 4); fine = noise(N, N, 40, 40, 2)
im = Image.new('L', (N, N)); d = ImageDraw.Draw(im)
for _ in range(90):
    x, y, a, l = rnd.random() * N, rnd.random() * N, rnd.uniform(-.5, .5), rnd.uniform(6, 46); d.line((x, y, x + l * math.cos(a), y + l * math.sin(a)), fill=rnd.randint(60, 200), width=1)
scratch = np.asarray(im.filter(ImageFilter.GaussianBlur(.7))) / 255.
im = Image.new('L', (N, N)); d = ImageDraw.Draw(im)
for _ in range(26):
    x, y, r = rnd.random() * N, rnd.random() * N, rnd.uniform(2, 6); d.polygon([(x + r * rnd.uniform(.5, 1.3) * math.cos(k), y + r * rnd.uniform(.5, 1.3) * math.sin(k)) for k in range(6)], fill=255)
chip = np.asarray(im.filter(ImageFilter.GaussianBlur(.6))) / 255.
tin = .86 + .13 * poster(cloud, 5) + .03 * (fine - .5) + .10 * scratch
save('LibTin', mix(np.dstack([tin, tin * .995, tin * .98]), (.52, .46, .44), chip * .45), 1 - chip * .4)

# wall panels: one tile is two panels across, seams, screws and faint streaks under the screws
im = Image.new('L', (N, N), 226); d = ImageDraw.Draw(im)
for i in range(2):
    x0, x1 = i * 256 + 5, i * 256 + 250
    for y0, y1 in ((5, 330), (340, 506)):
        d.rounded_rectangle((x0, y0, x1, y1), 22, fill=244, outline=150, width=4); d.arc((x0 + 5, y0 + 5, x0 + 50, y0 + 50), 180, 270, fill=255, width=4); d.line((x0 + 26, y0 + 7, x1 - 26, y0 + 7), fill=255, width=3)
        for x, y in ((x0 + 22, y0 + 22), (x1 - 22, y0 + 22), (x0 + 22, y1 - 22), (x1 - 22, y1 - 22)): d.ellipse((x - 7, y - 7, x + 7, y + 7), fill=176, outline=120); d.line((x - 4, y + 3, x + 4, y - 3), fill=110, width=2)
p = np.asarray(im.filter(ImageFilter.GaussianBlur(.8))) / 255.
streak = noise(N, N, 2, 46, 3); p = p * (.88 + .12 * poster(cloud, 5)) * (.94 + .08 * streak); save('LibPanel', np.dstack([p, p * .992, p * .97]))

im = Image.new('RGB', (N, N), (246, 186, 52)); d = ImageDraw.Draw(im)
for k in range(-4, 9): d.polygon([(k * 128, 0), (k * 128 + 64, 0), (k * 128 + 64 - 256, N), (k * 128 - 256, N)], fill=(38, 34, 52)); d.polygon([(k * 128 - 512 + 256, 0), (k * 128 - 448 + 256, 0), (k * 128 - 448, N), (k * 128 - 512, N)], fill=(38, 34, 52))
save('LibHazard', arr(im, N, N) * (tin * 1.02)[..., None] * (1 - .25 * chip[..., None]))

# machine rack: slots, switches and sleeping lamps
im = Image.new('RGB', (N, N), (46, 62, 88)); d = ImageDraw.Draw(im)
for r in range(8):
    y = r * 64; d.rounded_rectangle((6, y + 5, N - 6, y + 59), 8, fill=(62, 82, 110) if r % 3 else (222, 206, 176), outline=(22, 30, 52), width=3); d.line((14, y + 9, N - 14, y + 9), fill=(104, 130, 160) if r % 3 else (250, 240, 216), width=2)
    for q in (16, N - 16): d.ellipse((q - 4, y + 28, q + 4, y + 36), fill=(26, 32, 50))
    k = r % 4
    if k == 0:
        for i in range(17): d.rounded_rectangle((40 + i * 14, y + 18, 48 + i * 14, y + 46), 3, fill=(30, 38, 60))
        for i in range(10): d.ellipse((300 + i * 19, y + 26, 312 + i * 19, y + 38), fill=rnd.choice([(236, 112, 48), (70, 190, 170), (250, 200, 90), (120, 60, 60)]))
    elif k == 1:
        for i in range(24):
            for j in range(2): d.rectangle((40 + i * 18, y + 18 + j * 16, 50 + i * 18, y + 27 + j * 16), fill=rnd.choice([(70, 200, 180), (34, 46, 70), (34, 46, 70), (250, 176, 80)]))
    elif k == 2:
        for i in range(5): d.ellipse((50 + i * 44, y + 14, 86 + i * 44, y + 50), fill=(30, 38, 60), outline=(150, 170, 190), width=3); d.line((68 + i * 44, y + 32, 68 + i * 44 + 11 * math.cos(i * 2.), y + 32 + 11 * math.sin(i * 2.)), fill=(250, 220, 160), width=4)
        d.rounded_rectangle((290, y + 16, 480, y + 48), 6, fill=(18, 30, 44)); d.line([(296 + i * 6, y + 32 + 10 * math.sin(i * .7) * math.exp(-((i - 15) / 8) ** 2)) for i in range(31)], fill=(90, 240, 200), width=3)
    else:
        for i in range(9): d.rounded_rectangle((40 + i * 48, y + 16, 76 + i * 48, y + 48), 5, fill=(236, 112, 48) if i % 4 == 1 else (240, 226, 196), outline=(30, 38, 60), width=3)
save('LibRack', arr(im, N, N) * (.86 + .14 * poster(cloud, 5))[..., None])

# ---------- the floor of the test arena, one painting for the whole room (18 m x 20 m, x -9..9, z -1..19) ----------
W, H = 2048, 2276; Q = 2048 / 18.; X = lambda x: (x + 9) * Q; Z = lambda z: H - (z + 1) * Q
im = Image.new('RGB', (W, H), (74, 150, 146)); d = ImageDraw.Draw(im)
for i in range(18):
    for j in range(20):
        c = [(72, 150, 147), (78, 157, 152), (68, 143, 142), (82, 160, 152)][rnd.randrange(4)]; d.rectangle((i * Q + 1, j * Q + 1, (i + 1) * Q - 2, (j + 1) * Q - 2), fill=c); d.line((i * Q + 2, j * Q + 2, (i + 1) * Q - 4, j * Q + 2), fill=tuple(k + 16 for k in c), width=2)
def ring(x, z, r, w, c): d.ellipse((X(x - r), Z(z + r), X(x + r), Z(z - r)), outline=c, width=int(w * Q))
def disc(x, z, r, c): d.ellipse((X(x - r), Z(z + r), X(x + r), Z(z - r)), fill=c)
disc(0, 8.6, 5.9, (236, 214, 174)); disc(0, 8.6, 5.55, (222, 126, 70)); disc(0, 8.6, 5.15, (60, 134, 138))
for i in range(-6, 7):
    for j in range(-6, 7):
        if i * i + j * j < 24: d.rectangle((X(i * 1.) + 2, Z(8.6 + j) + 2, X(i + 1.) - 3, Z(8.6 + j - 1) - 3), fill=[(62, 140, 143), (66, 146, 147), (57, 131, 136)][(i * 7 + j * 3) % 3]) if (abs(i) + 1) ** 2 + (abs(j) + 1) ** 2 < 27 else None
ring(0, 8.6, 3.1, .07, (236, 214, 174)); ring(0, 8.6, 1.35, .10, (236, 214, 174)); disc(0, 8.6, .9, (222, 126, 70))
for k in range(24):
    a = k * PI / 12; r0, r1 = (4.35, 4.95) if k % 6 == 0 else (4.7, 4.95); d.line((X(r0 * math.sin(a)), Z(8.6 + r0 * math.cos(a)), X(r1 * math.sin(a)), Z(8.6 + r1 * math.cos(a))), fill=(236, 214, 174), width=10 if k % 6 == 0 else 6)
mid(d, (X(0), Z(8.6)), '08', A(150), (250, 236, 206)); mid(d, (X(0), Z(6.15)), '測 試 場', F(74), (236, 214, 174)); mid(d, (X(0), Z(11.0)), 'MAGNET  TEST', A(58), (236, 214, 174))
for x0, x1 in ((-9, -7.1), (7.1, 9)):  # walkways along the walls
    d.rectangle((X(x0), 0, X(x1), H), fill=(54, 96, 112)); d.rectangle((X(x1 if x0 < 0 else x0) - 7, 0, X(x1 if x0 < 0 else x0) + 7, H), fill=(250, 196, 84))
for z in (5.5, 11.6):  # dock aprons
    for k in range(9): d.polygon([(X(-7.1) + 6 + k * 24, Z(z - 1.25)), (X(-7.1) + 20 + k * 24, Z(z - 1.25)), (X(-7.1) + 20 + k * 24 - 14, Z(z - 1.45)), (X(-7.1) + 6 + k * 24 - 14, Z(z - 1.45))], fill=(250, 196, 84))
    for k in range(3): c = X(-6.6 + k * .46); d.polygon([(c, Z(z - .42)), (c + 26, Z(z)), (c, Z(z + .42)), (c + 22, Z(z + .42)), (c + 48, Z(z)), (c + 22, Z(z - .42))], fill=(250, 226, 180))
for k in range(4): c = Z(1.4 + k * .42); d.polygon([(X(-.42), c), (X(0), c - 34), (X(.42), c), (X(.42), c - 22), (X(0), c - 56), (X(-.42), c - 22)], fill=(250, 226, 180))
d.rounded_rectangle((X(-3.4), Z(15.1), X(3.4), Z(14.55)), 10, fill=(250, 196, 84))
for k in range(22): d.polygon([(X(-3.4) + k * 36, Z(15.1)), (X(-3.4) + k * 36 + 18, Z(15.1)), (X(-3.4) + k * 36, Z(14.55)), (X(-3.4) + k * 36 - 18, Z(14.55))], fill=(44, 40, 58)) if 0 < k else None
img = arr(im, W, H); worn = noise(H, W, 9, 8, 5); sc = Image.new('L', (W, H)); e = ImageDraw.Draw(sc)
for _ in range(130):  # tyre scuffs
    x, y, a = rnd.random() * W, rnd.random() * H, rnd.random() * 2 * PI; b = rnd.uniform(-.05, .05); pts = [(x, y)]
    for _ in range(rnd.randint(8, 34)): a += b; x += 8 * math.cos(a); y += 8 * math.sin(a); pts.append((x, y))
    e.line(pts, fill=rnd.randint(20, 70), width=rnd.randint(5, 13)); e.line([(q[0] + 30, q[1]) for q in pts], fill=rnd.randint(20, 50), width=6)
scuff = np.asarray(sc.filter(ImageFilter.GaussianBlur(2))) / 255.
save('LibLabFloor', img * (.84 + .22 * poster(worn, 7))[..., None] * (1 - .5 * scuff[..., None]))

# ---------- gauge on the back of the magnet gun ----------
im = Image.new('RGB', (1024, 1024), (40, 34, 52)); d = ImageDraw.Draw(im); C = 512
d.ellipse((20, 20, 1004, 1004), fill=(250, 240, 214))
def wedge(a, b, c): d.pieslice((70, 70, 954, 954), a, b, fill=c)
G0, G1 = 150, 390; at = lambda v: G0 + (G1 - G0) * v
wedge(at(0), at(.34), (150, 160, 176)); wedge(at(.34), at(.74), (62, 190, 150)); wedge(at(.74), at(1), (232, 66, 52)); d.ellipse((216, 216, 808, 808), fill=(250, 240, 214))
for k in range(21):
    a = math.radians(at(k / 20)); r = 330 if k % 5 == 0 else 380; d.line((C + r * math.cos(a), C + r * math.sin(a), C + 436 * math.cos(a), C + 436 * math.sin(a)), fill=(40, 34, 52), width=14 if k % 5 == 0 else 7)
mid(d, (C, 700), '張 力', F(120), (40, 34, 52)); save('LibDial', arr(im, 256, 256))

# ---------- screen faces: white strokes on black, coloured by the glow material ----------
def face(i, draw):
    im = Image.new('L', (1024, 768)); draw(ImageDraw.Draw(im)); g = np.asarray(im.resize((256, 192), Image.LANCZOS)) / 255.
    halo = np.asarray(im.resize((256, 192)).filter(ImageFilter.GaussianBlur(7))) / 255.; line = .86 + .14 * (np.arange(192) % 4 < 2)[:, None]; v = np.clip(g + halo * .35, 0, 1) * line; save(f'LibFace{i}', np.dstack([v] * 3))
def E(d, x, y, rx, ry, f=255): d.ellipse((x - rx, y - ry, x + rx, y + ry), fill=f)
def arc(d, x, y, rx, ry, a, b, w=44): d.arc((x - rx, y - ry, x + rx, y + ry), a, b, fill=255, width=w); [E(d, x + (rx - w / 2) * math.cos(math.radians(q)), y + (ry - w / 2) * math.sin(math.radians(q)), w / 2, w / 2) for q in (a, b)]
def seg(d, pts, w=46): d.line(pts, fill=255, width=w, joint='curve'); [E(d, *p, w / 2, w / 2) for p in pts]
L, Rr = 290, 734
def f0(d):  # drowsy scowl
    for q, x in ((1, L), (-1, Rr)): E(d, x, 330, 105, 120); d.polygon([(x - 160, 330 - 190), (x + 160, 330 - 190), (x + 160, 330 - 70 + q * 46), (x - 160, 330 - 70 - q * 46)], fill=0); E(d, x + 14, 350, 40, 52, 0)
    seg(d, [(420, 590), (512, 566), (604, 590)], 36)
def f1(d): [seg(d, [(x - 90, 340), (x + 90, 340)]) for x in (L, Rr)]; seg(d, [(440, 590), (584, 590)], 36)
def f2(d):
    for q, x in ((1, L), (-1, Rr)): d.polygon([(x - q * 130, 180), (x + q * 130, 300), (x + q * 120, 400), (x - q * 60, 450), (x - q * 140, 380)], fill=255); E(d, x + q * 24, 350, 34, 40, 0)
    seg(d, [(350, 610), (430, 560), (512, 610), (594, 560), (674, 610)], 34)
def f3(d):
    seg(d, [(L - 100, 230), (L + 90, 330), (L - 100, 430)]); seg(d, [(Rr + 100, 230), (Rr - 90, 330), (Rr + 100, 430)]); seg(d, [(360 + k * 50, 590 + (28 if k % 2 else -28)) for k in range(7)], 34)
def f4(d):
    for q, x in ((1, L), (-1, Rr)): d.polygon([(x - q * 160, 110), (x + q * 160, 270), (x + q * 130, 400), (x - q * 120, 380)], fill=255)
    d.rounded_rectangle((300, 480, 724, 690), 60, fill=255); [d.polygon([(330 + k * 92, 480), (422 + k * 92, 480), (376 + k * 92, 590)], fill=0) for k in range(4)]; d.rectangle((330, 640, 694, 690), fill=0); [d.polygon([(376 + k * 92, 640), (468 + k * 92, 640), (422 + k * 92, 570)], fill=0) for k in range(3)]
def f5(d):
    for x in (L, Rr): arc(d, x, 290, 110, 80, 20, 160)
    E(d, 512, 590, 70, 84); E(d, 512, 600, 36, 48, 0); E(d, 905, 250, 34, 44); d.polygon([(875, 236), (935, 236), (905, 160)], fill=255)
def f6(d):
    for x in (L, Rr): seg(d, [(x - 70, 260), (x + 70, 400)], 34); seg(d, [(x + 70, 260), (x - 70, 400)], 34)
    seg(d, [(420, 590), (604, 590)], 26)
def f7(d):
    for x in (L, Rr): seg(d, [(x + (14 + t * 5.2) * math.cos(t * .62), 330 + (14 + t * 5.2) * math.sin(t * .62)) for t in range(22)], 26)
    arc(d, 512, 600, 90, 50, 180, 360, 30)
def f8(d):
    for x in (L, Rr): arc(d, x, 380, 115, 130, 200, 340)
    d.pieslice((382, 440, 642, 690), 0, 180, fill=255); E(d, 160, 500, 46, 30, 120); E(d, 864, 500, 46, 30, 120)
def f9(d):
    for x in (L, Rr): E(d, x - 56, 290, 66, 66); E(d, x + 56, 290, 66, 66); d.polygon([(x - 116, 316), (x + 116, 316), (x, 460)], fill=255)
    d.pieslice((402, 460, 622, 670), 0, 180, fill=255)
for i, f in enumerate((f0, f1, f2, f3, f4, f5, f6, f7, f8, f9)): face(i, f)

# ---------- sunset over the hills, seen through the portholes ----------
W, H = 1024, 512; y = np.linspace(0, 1, H)[:, None, None]; sky = np.where(y < .55, np.array((.36, .26, .58)) * (1 - y / .55) + np.array((.98, .50, .38)) * (y / .55), np.array((.98, .50, .38)) * (1 - (y - .55) / .45) + np.array((1., .84, .48)) * ((y - .55) / .45)) * np.ones((H, W, 3))
c = poster(np.clip(noise(H, W, 9, 4, 5) * 1.6 - .5, 0, 1), 5) * (1 - y[..., 0] * .6); sky = mix(sky, (1, .70, .58), c * .75); im = Image.fromarray((np.clip(sky, 0, 1) * 255).astype('uint8')); d = ImageDraw.Draw(im)
d.ellipse((600, 270, 720, 390), fill=(255, 244, 196))
for b, h, col, s in ((390, 46, (196, 96, 116), 1), (430, 36, (134, 66, 112), 4), (470, 22, (74, 42, 88), 2)): d.polygon([(0, H)] + [(x, b - h * (.5 * math.sin(x * .012 + s) + .3 * math.sin(x * .031 + s * 2) + .4)) for x in range(0, W + 8, 8)] + [(W, H)], fill=col)
for k in range(26):
    x = rnd.randrange(W); w, h = rnd.randint(16, 40), rnd.randint(20, 74); d.rectangle((x, 470 - h, x + w, H), fill=(60, 36, 82)); [d.rectangle((x + 5 + i * 9, 478 - h + j * 11, x + 9 + i * 9, 483 - h + j * 11), fill=(255, 214, 120)) for i in range(w // 9 - 1) for j in range(h // 11) if rnd.random() < .5]
save('LibLabSky', np.asarray(im) / 255.)

# ---------- things pinned to the walls ----------
def sheet(name, w, h, bg, draw, k=2):
    im = Image.new('RGB', (w * k, h * k), bg); draw(ImageDraw.Draw(im), k); a = arr(im, w, h); save(name, a * (.93 + .08 * noise(h, w, 5, 5, 3))[..., None])
def blue(d, k):
    for i in range(0, 768 * k, 32 * k): d.line((i, 0, i, 512 * k), fill=(58, 106, 158), width=1); d.line((0, i, 768 * k, i), fill=(58, 106, 158), width=1)
    w = (222, 238, 250); P = lambda *v: tuple(q * k for q in v)
    d.rounded_rectangle(P(20, 20, 748, 492), 14, outline=w, width=3 * k); mid(d, P(384, 54), '機器人構造圖', F(34 * k), w)
    d.rounded_rectangle(P(96, 130, 236, 236), 20 * k, outline=w, width=3 * k); d.rounded_rectangle(P(114, 148, 218, 218), 10 * k, outline=w, width=2 * k); d.ellipse(P(86, 246, 246, 406), outline=w, width=3 * k); d.rounded_rectangle(P(70, 400, 262, 446), 20 * k, outline=w, width=3 * k)
    d.arc(P(320, 260, 520, 420), 180, 360, fill=w, width=3 * k); d.line(P(310, 342, 530, 342), fill=w, width=3 * k); d.ellipse(P(386, 176, 454, 244), outline=w, width=3 * k); d.line(P(420, 244, 420, 262), fill=w, width=3 * k); [d.line(P(322 + i * 18, 344, 314 + i * 18, 376), fill=w, width=2 * k) for i in range(12)]
    d.rounded_rectangle(P(580, 230, 710, 350), 18 * k, outline=w, width=3 * k); d.polygon(P(580, 230, 556, 180, 604, 212), outline=w); d.polygon(P(710, 230, 734, 180, 686, 212), outline=w); d.ellipse(P(574, 330, 640, 396), outline=w, width=3 * k); d.ellipse(P(654, 330, 720, 396), outline=w, width=3 * k)
    for x, t in ((166, '阿推'), (420, '轉轉'), (645, '衝衝')): mid(d, P(x, 464), t, F(24 * k), (255, 214, 120))
sheet('LibBlue', 768, 512, (36, 76, 130), blue)
def rec(d, k):
    P = lambda *v: tuple(q * k for q in v); d.rounded_rectangle(P(14, 14, 370, 498), 20 * k, fill=(250, 238, 208)); d.rounded_rectangle(P(26, 26, 358, 140), 14 * k, fill=(52, 146, 96)); mid(d, P(192, 84), '舊電池換新', F(52 * k), (255, 250, 230))
    for q, c in ((0, VIO), (1, GOLD)): x = 92 + q * 200; d.rounded_rectangle(P(x - 34, 190, x + 34, 320), 12 * k, fill=c, outline=INK, width=5 * k); d.rounded_rectangle(P(x - 16, 174, x + 16, 192), 4 * k, fill=INK)
    d.polygon(P(160, 240, 196, 240, 196, 220, 228, 256, 196, 292, 196, 272, 160, 272), fill=(236, 112, 48)); mid(d, P(192, 384), '紫電池餵給吞吞', F(34 * k), INK); mid(d, P(192, 436), '牠會吐好電池', F(34 * k), INK)
sheet('LibRecycle', 384, 512, (80, 60, 60), rec)
def safe(d, k):
    P = lambda *v: tuple(q * k for q in v); d.rounded_rectangle(P(10, 10, 374, 374), 24 * k, fill=(250, 196, 70)); d.polygon(P(192, 44, 316, 250, 68, 250), fill=INK); d.polygon(P(204, 92, 160, 178, 190, 178, 176, 232, 228, 152, 198, 152), fill=(250, 196, 70)); mid(d, P(192, 312), '小心磁力', F(58 * k), INK)
sheet('LibSafety', 384, 384, (80, 60, 60), safe)

# ---------- interface marks, white on alpha ----------
def icon(name, draw, n=128):
    im = Image.new('RGBA', (n * 4, n * 4), (255, 255, 255, 0)); draw(ImageDraw.Draw(im)); im.resize((n, n), Image.LANCZOS).save('tex/' + name + '.png')
WT = (255, 255, 255, 255); CL = (255, 255, 255, 0)
icon('LibPull', lambda d: (d.polygon([(60, 250), (256, 60), (452, 250), (452, 350), (256, 170), (60, 350)], fill=WT), d.polygon([(110, 390), (256, 250), (402, 390), (402, 460), (256, 330), (110, 460)], fill=(255, 255, 255, 150))))
icon('LibCell', lambda d: (d.rounded_rectangle((140, 90, 372, 460), 46, fill=WT), d.rounded_rectangle((200, 44, 312, 100), 18, fill=WT), d.polygon([(280, 150), (190, 300), (246, 300), (226, 404), (326, 244), (266, 244)], fill=CL)))
def b0(d): d.line((256, 110, 256, 50), fill=WT, width=18); d.ellipse((226, 24, 286, 84), fill=WT); d.rounded_rectangle((96, 110, 416, 360), 60, fill=WT); d.rounded_rectangle((136, 150, 376, 316), 34, fill=CL); d.ellipse((176, 196, 226, 266), fill=WT); d.ellipse((286, 196, 336, 266), fill=WT); d.rounded_rectangle((136, 380, 376, 470), 40, fill=WT)
def b1(d): d.pieslice((60, 200, 452, 560), 180, 360, fill=WT); d.ellipse((176, 60, 336, 220), fill=WT); d.ellipse((210, 110, 246, 160), fill=CL); d.ellipse((266, 110, 302, 160), fill=CL); d.rounded_rectangle((50, 392, 462, 430), 18, fill=WT); [d.line((80 + i * 50, 434, 60 + i * 50, 476), fill=WT, width=18) for i in range(8)]
def b2(d): d.polygon([(96, 170), (30, 40), (190, 130)], fill=WT); d.polygon([(416, 170), (482, 40), (322, 130)], fill=WT); d.rounded_rectangle((80, 130, 432, 380), 60, fill=WT); d.polygon([(130, 200), (240, 246), (220, 290), (136, 270)], fill=CL); d.polygon([(382, 200), (272, 246), (292, 290), (376, 270)], fill=CL); d.rounded_rectangle((50, 340, 462, 450), 30, fill=WT); [d.polygon([(90 + i * 90, 350), (130 + i * 90, 350), (100 + i * 90, 440), (60 + i * 90, 440)], fill=CL) for i in range(4)]
for i, b in enumerate((b0, b1, b2)): icon(f'LibBot{i}', b)

# ---------- red N and blue S enamel, left and right half of one sheet ----------
im = Image.new('RGB', (1024, 512)); d = ImageDraw.Draw(im)
for i, (c, k, s) in enumerate((((214, 44, 34), (255, 120, 96), 'N'), ((30, 74, 206), (120, 168, 255), 'S'))):
    x = i * 512; d.rectangle((x, 0, x + 512, 512), fill=c); d.rounded_rectangle((x + 26, 26, x + 486, 486), 60, outline=(250, 242, 224), width=14); mid(d, (x + 256, 246), s, A(330), (250, 242, 224))
    for a, b in ((26, 26), (486, 26), (26, 486), (486, 486)): d.ellipse((x + a - 0 - 13 + (18 if a < 99 else -18), b - 13 + (18 if b < 99 else -18), x + a + 13 + (18 if a < 99 else -18), b + 13 + (18 if b < 99 else -18)), fill=k)
save('LibMagnet', arr(im, 512, 256) * (.90 + .12 * np.resize(tin, (256, 512)))[..., None])


def paint(name, W, H, w, h, draw, scuffs=110, seed=3):
    """a floor painting: draw gets the canvas and px per metre"""
    im = Image.new('RGB', (W, H)); d = ImageDraw.Draw(im); draw(d); img = arr(im, W, H); r = random.Random(seed); sc = Image.new('L', (W, H)); e = ImageDraw.Draw(sc)
    for _ in range(scuffs):
        x, y, a = r.random() * W, r.random() * H, r.random() * 2 * PI; b = r.uniform(-.05, .05); pts = [(x, y)]
        for _ in range(r.randint(8, 34)): a += b; x += 7 * math.cos(a); y += 7 * math.sin(a); pts.append((x, y))
        e.line(pts, fill=r.randint(20, 70), width=r.randint(4, 11))
    s = np.asarray(sc.filter(ImageFilter.GaussianBlur(2))) / 255.; worn = noise(H, W, 9, 9, 5); save(name, img * (.84 + .22 * poster(worn, 7))[..., None] * (1 - .5 * s[..., None]))


def zebra(d, box, step, a, b):
    x0, y0, x1, y1 = box; d.rectangle(box, fill=a); w = y1 - y0; x = x0 - w
    while x < x1: d.polygon([(max(x0, min(x1, q)), z) for q, z in ((x + w, y0), (x + w + step / 2, y0), (x + step / 2, y1), (x, y1))], fill=b); x += step


# warehouse floor: x -34..-17.4, z -8.1..8.1. The lane under the crane is what the player has to notice
SW, SH = 2048, 1998; K = 2048 / 16.6; SX = lambda x: (x + 34) * K; SZ = lambda z: SH - (z + 8.1) * K
def store(d):
    for i in range(17):
        for j in range(17): c = [(150, 128, 98), (158, 136, 104), (143, 122, 94)][(i * 7 + j * 5 + i * j) % 3]; d.rectangle((i * K, j * K, (i + 1) * K - 3, (j + 1) * K - 3), fill=c); d.line((i * K, j * K, (i + 1) * K - 3, j * K), fill=tuple(k + 14 for k in c), width=2)
    zebra(d, (SX(-33.6), SZ(2.15), SX(-18), SZ(1.95)), 44, (250, 196, 84), (44, 40, 58)); zebra(d, (SX(-33.6), SZ(.05), SX(-18), SZ(-.15)), 44, (250, 196, 84), (44, 40, 58)); d.rectangle((SX(-33.6), SZ(1.95), SX(-18), SZ(.05)), fill=(176, 112, 62))
    for x in (-31, -27.6, -24.2, -20.8):  # a claw above a crate, no words needed
        q = lambda a, b: (SX(x + a), SZ(1 + b)); d.rounded_rectangle((*q(-.42, -.18), *q(.42, -.68)), 8, outline=(250, 236, 206), width=8); d.line([q(0, .75), q(0, .42)], fill=(250, 236, 206), width=8); [d.line([q(0, .42), q(s * .34, .2), q(s * .20, -.06)], fill=(250, 236, 206), width=8, joint='curve') for s in (-1, 1)]
    for z in (-1.9, -6.1): d.rectangle((SX(-34), SZ(z) - 5, SX(-31.2), SZ(z) + 5), fill=(250, 196, 84))
    for k in range(4): c = SX(-31.4 + k * .9); d.polygon([(c + 52, SZ(-3.5)), (c, SZ(-4)), (c + 52, SZ(-4.5)), (c + 88, SZ(-4.5)), (c + 36, SZ(-4)), (c + 88, SZ(-3.5))], fill=(250, 226, 180))
    d.rectangle((0, SZ(-5.95) - 6, SX(-18), SZ(-5.95) + 6), fill=(250, 196, 84)); mid(d, (SX(-25.8), SZ(4.6)), '貨 倉', F(170), (250, 226, 180)); mid(d, (SX(-25.8), SZ(3.3)), 'IRON  CRATES', A(70), (250, 226, 180))
    for x0, x1 in ((-32.6, -26.4), (-24.8, -21.2)): d.rectangle((SX(x0), SZ(6.75) - 5, SX(x1), SZ(6.75) + 5), fill=(250, 196, 84))
paint('LibStoreFloor', SW, SH, 16.6, 16.2, store)

# sheet for hall (lower left), decks (lower middle), turntable (lower right) and the test track (upper band)
TW, TH = 2048, 1024
def trackf(d):
    U = lambda u, v: (u * TW, TH - v * TH); R = lambda u0, v0, u1, v1, c: d.rectangle((u0 * TW, TH - v1 * TH, u1 * TW, TH - v0 * TH), fill=c); R(0, 0, 1, 1, (90, 104, 124))
    for i in range(9):
        for j in range(4): R(i * .0357, j * .0976, (i + 1) * .0357 - .0015, (j + 1) * .0976 - .003, [(78, 152, 148), (70, 144, 142)][(i + j) % 2])
    for k in range(5): x = .262 - k * .06; d.polygon([U(x, .235), U(x - .022, .188), U(x, .141), U(x - .012, .141), U(x - .034, .188), U(x - .012, .235)], fill=(250, 226, 180))
    for i in range(9):
        for j in range(8): R(.34 + i * .0357, j * .0465, .34 + (i + 1) * .0357 - .002, (j + 1) * .0465 - .004, [(120, 134, 150), (110, 124, 142), (128, 142, 158)][(i * 2 + j) % 3]); [d.ellipse((U(.34 + (i + a) * .0357, 0)[0] - 3, U(0, (j + b) * .0465)[1] - 3, U(.34 + (i + a) * .0357, 0)[0] + 3, U(0, (j + b) * .0465)[1] + 3), fill=(80, 92, 112)) for a in (.2, .7) for b in (.25, .7)]
    cx, cy = U(.838, .185); r = .148 * TW
    for q, c in ((1, (222, 126, 70)), (.93, (60, 134, 138)), (.62, (236, 214, 174)), (.59, (66, 146, 147)), (.22, (222, 126, 70))): d.ellipse((cx - r * q, cy - r * q * 1.176 * .5 * 1.0 * 1.0, cx + r * q, cy + r * q * 1.176 * .5), fill=c)
    for k in range(3): a = k * 2 * PI / 3; d.arc((cx - r * .78, cy - r * .78 * .588, cx + r * .78, cy + r * .78 * .588), math.degrees(a), math.degrees(a) + 80, fill=(250, 236, 206), width=16)
    d.rectangle((0, TH - .80 * TH, TW, TH - .39 * TH), fill=(196, 204, 212)); X = lambda x: (x + 38.2) / 28 * TW; Z = lambda z: TH - (.39 + (z - 8.8) / 5.6 * .41) * TH
    for i in range(29):
        for j in range(3): c = [(188, 198, 208), (200, 208, 216), (180, 190, 202)][(i + j * 2) % 3]; d.rectangle((i * TW / 28, Z(8.8 + (j + 1) * 1.867), (i + 1) * TW / 28 - 2, Z(8.8 + j * 1.867) - 2), fill=c)
    for z, c in ((9.9, (232, 150, 52)), (11.6, (232, 150, 52)), (13.3, (232, 150, 52))):  # three lanes, chevrons point the way the carts come. Not red or blue: that would promise a pole
        d.rectangle((X(-37.6), Z(z + .62), X(-25.2), Z(z - .62)), fill=tuple(int(k * .45 + 110) for k in c)); [d.rectangle((X(-37.6), Z(z + s * .62) - 3, X(-25.2), Z(z + s * .62) + 3), fill=c) for s in (-1, 1)]
        for k in range(6): x = -36.6 + k * 1.9; d.polygon([(X(x), Z(z)), (X(x + .45), Z(z + .42)), (X(x + .75), Z(z + .42)), (X(x + .3), Z(z)), (X(x + .75), Z(z - .42)), (X(x + .45), Z(z - .42))], fill=c)
    ex, ey = X(-17), Z(11.6); [d.ellipse((ex - q * 73, ey - q * 75, ex + q * 73, ey + q * 75), fill=c) for q, c in ((2.5, (206, 70, 58)), (2.3, (232, 236, 240)))]; d.pieslice((ex - 2.0 * 73, ey - 2.0 * 75, ex + 2.0 * 73, ey + 2.0 * 75), 90, 270, fill=(206, 70, 58)); d.pieslice((ex - 2.0 * 73, ey - 2.0 * 75, ex + 2.0 * 73, ey + 2.0 * 75), 270, 450, fill=(54, 96, 206)); mid(d, (ex - 66, ey), 'N', A(96), (250, 242, 224)); mid(d, (ex + 66, ey), 'S', A(96), (250, 242, 224))
paint('LibTrackFloor', TW, TH, 28, 14, trackf, 90, 9)


# what the gun does, drawn as pictures: different colours pull, same colours push
def poles(d, k):
    P = lambda *v: tuple(q * k for q in v); d.rounded_rectangle(P(12, 12, 756, 500), 22 * k, fill=(250, 238, 208)); red, blu, ink = (214, 44, 34), (30, 74, 206), (40, 36, 54)
    def mag(x, y, c, s): d.rounded_rectangle(P(x - 62, y - 48, x + 62, y + 48), 14 * k, fill=c, outline=ink, width=5 * k); mid(d, P(x, y), s, A(66 * k), (250, 242, 224))
    def arrow(x, y, s, c): d.polygon(P(x - 34 * s, y - 13, x + 6 * s, y - 13, x + 6 * s, y - 34, x + 44 * s, y, x + 6 * s, y + 34, x + 6 * s, y + 13, x - 34 * s, y + 13), fill=c)
    mag(170, 130, red, 'N'); mag(598, 130, blu, 'S'); arrow(300, 130, 1, (52, 146, 96)); arrow(468, 130, -1, (52, 146, 96)); mid(d, P(384, 222), '不同色　吸過來', F(40 * k), ink); d.line(P(60, 262, 708, 262), fill=(210, 190, 150), width=4 * k)
    mag(290, 356, blu, 'S'); mag(478, 356, blu, 'S'); arrow(180, 356, -1, (226, 104, 40)); arrow(588, 356, 1, (226, 104, 40)); mid(d, P(384, 452), '同色　推出去', F(40 * k), ink)
sheet('LibPoles', 768, 512, (80, 60, 60), poles)
def b3(d): d.line((256, 0, 256, 70), fill=WT, width=26); d.rounded_rectangle((120, 66, 392, 300), 60, fill=WT); d.ellipse((176, 140, 236, 220), fill=CL); d.ellipse((276, 140, 336, 220), fill=CL); [d.line([(256, 300), (256 + s * 120, 340), (256 + s * 130, 420), (256 + s * 50, 484)], fill=WT, width=34, joint='curve') for s in (-1, 1)]
def b4(d): d.arc((96, 60, 416, 400), 0, 180, fill=WT, width=84); [d.rectangle((x, 40, x + 84, 232), fill=WT) for x in (96, 332)]; [d.rectangle((x - 4, 92, x + 88, 108), fill=CL) for x in (96, 332)]; d.rounded_rectangle((150, 380, 362, 480), 30, fill=WT); d.ellipse((190, 404, 226, 452), fill=CL); d.ellipse((286, 404, 322, 452), fill=CL)
for i, b in ((3, b3), (4, b4)): icon(f'LibBot{i}', b)
print('LAB TEX DONE')
