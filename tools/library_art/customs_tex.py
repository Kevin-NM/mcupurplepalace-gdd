# Papercraft textures for level 07. Run next to textures.py, writes into ./tex like the rest.
# python customs_tex.py
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from textures import noise, save, poster, mix

rnd = random.Random(7); PI = math.pi
F = lambda size, bold=True: ImageFont.truetype('C:/Windows/Fonts/msjhbd.ttc' if bold else 'C:/Windows/Fonts/msjh.ttc', size)


def arr(im, w, h): return np.asarray(im.resize((w, h), Image.LANCZOS)) / 255.


def fibres(n, count, seed, length=26):
    """short curved hairs, the thing that makes coloured paper read as paper"""
    r = random.Random(seed); im = Image.new('L', (n, n)); d = ImageDraw.Draw(im)
    for _ in range(count):
        x, y, a = r.random() * n, r.random() * n, r.random() * 2 * PI; b = r.uniform(-.08, .08); p = [(x, y)]
        for _ in range(int(r.uniform(.4, 1) * length / 3)): a += b; x += 3 * math.cos(a); y += 3 * math.sin(a); p.append((x, y))
        for dx in (-n, 0, n):
            for dy in (-n, 0, n): d.line([(q[0] + dx, q[1] + dy) for q in p], fill=r.randint(90, 255), width=1)
    return np.asarray(im.filter(ImageFilter.GaussianBlur(.6))) / 255.


# ---------- paper stocks ----------
N = 512; grain = noise(N, N, 40, 40, 3); cloud = noise(N, N, 4, 4, 4); hair = fibres(N, 900, 1); dark = fibres(N, 260, 2)
paper = .90 + .10 * poster(cloud, 5) + .05 * (grain - .5) + .06 * hair - .10 * dark
save('LibPaper', paper[..., None] * np.array((1, .995, .98)))
brush = noise(N, N, 70, 9, 3); save('LibFur', (.84 + .20 * poster(np.clip(brush * .6 + cloud * .5, 0, 1), 5) + .04 * hair)[..., None] * np.array((1, .99, .97)))
x = np.linspace(0, 1, N, endpoint=False)[None, :]; flute = .5 + .5 * np.sin(2 * PI * x * 26)
kraft = (.88 + .05 * flute + .10 * (cloud - .5) + .05 * hair - .14 * dark)[..., None] * np.array((1, .985, .96)); save('LibKraft', kraft)
W, H = 256, 64; yy, xx = np.mgrid[0:H, 0:W]; wave = H / 2 + 19 * np.sin(2 * PI * xx / 64); line = np.clip(1.8 - np.abs(yy - wave) / 4.2, 0, 1); liner = ((yy < 8) | (yy > H - 9)).astype(float)
t = np.clip(line + liner, 0, 1); save('LibCorr', mix((.30, .18, .12), (.93, .72, .48), t) * (.94 + .1 * noise(H, W, 8, 30, 2))[..., None])

# coats: alpha says where the tint goes, so stripes and dots stay white
weave = .90 + .10 * noise(N, N, 60, 60, 2) + .03 * hair
def coat(i, mask): save(f'LibCoat{i}', np.dstack([weave] * 3) * mix((.97, .95, .90), (1, 1, 1), mask), mask)
yy, xx = np.mgrid[0:N, 0:N] / N
coat(0, np.ones((N, N)))
coat(1, 1 - np.clip(6 - np.abs((yy * 4) % 1 - .5) * 34, 0, 1))
u, v = (xx * 6) % 1 - .5, (yy * 6 + .5 * (np.floor(xx * 6) % 2)) % 1 - .5; coat(2, 1 - np.clip((.20 - np.sqrt(u * u + v * v)) * 26, 0, 1))
a = np.abs((xx * 5) % 1 - .5) < .10; b = np.abs((yy * 5) % 1 - .5) < .10; coat(3, 1 - .62 * np.clip(a * .6 + b * .6, 0, 1))

# cutting mat
W, H = 1024, 640; im = Image.new('RGB', (W * 2, H * 2), (24, 96, 92)); d = ImageDraw.Draw(im)
for k in range(0, W * 2 + 1, 32): d.line((k, 0, k, H * 2), fill=(38, 122, 114) if k % 160 else (116, 196, 172), width=2 if k % 160 else 4)
for k in range(0, H * 2 + 1, 32): d.line((0, k, W * 2, k), fill=(38, 122, 114) if k % 160 else (116, 196, 172), width=2 if k % 160 else 4)
for a0 in (30, 60): d.line((160, H * 2 - 160, 160 + 1500 * math.cos(math.radians(a0)), H * 2 - 160 - 1500 * math.sin(math.radians(a0))), fill=(116, 196, 172), width=3)
for k in range(1, 12): d.text((160 * k + 8, 8), str(k), font=F(30), fill=(170, 226, 200))
d.rounded_rectangle((10, 10, W * 2 - 10, H * 2 - 10), 40, outline=(170, 226, 200), width=8)
save('LibMat', arr(im, W, H) * (.86 + .2 * noise(H, W, 6, 9, 4))[..., None])

# floor: big cut-paper tiles
N = 1024; im = Image.new('RGB', (N, N), (236, 226, 204)); d = ImageDraw.Draw(im); C = [(150, 205, 210), (172, 218, 218), (238, 226, 200), (228, 214, 188)]
for i in range(4):
    for j in range(4):
        q = 256; c = C[(i + j) % 2 * 2 + rnd.randrange(2)]; d.rectangle((i * q + 5, j * q + 7, i * q + q - 3, j * q + q - 1), fill=(150, 140, 136)); d.rectangle((i * q + 4, j * q + 4, i * q + q - 6, j * q + q - 6), fill=c)
        if (i + j) % 4 == 1: d.polygon([(i * q + 128, j * q + 44), (i * q + 212, j * q + 128), (i * q + 128, j * q + 212), (i * q + 44, j * q + 128)], fill=(248, 190, 96))
f = arr(im, N, N); g = np.tile(paper, (2, 2)); save('LibTile', f * (.2 + .84 * g)[..., None])

# ---------- globe: layered paper continents, column 0 = longitude 0, row 0 = north pole ----------
LAND = [
    [(-168,66),(-162,70),(-150,71),(-135,69),(-120,70),(-110,68),(-95,69),(-88,68),(-82,67),(-86,63),(-94,60),(-92,57),(-82,55),(-80,51),(-78,54),(-77,60),(-70,61),(-64,58),(-56,53),(-60,50),(-66,50),(-64,46),(-70,43),(-74,40),(-76,35),(-81,31),(-80,26),(-82,29),(-85,30),(-90,29),(-97,27),(-97,21),(-94,18),(-90,21),(-87,21),(-88,16),(-83,15),(-83,10),(-79,9),(-77,8),(-80,7),(-85,10),(-92,14),(-97,16),(-105,20),(-109,25),(-113,31),(-115,30),(-110,23),(-112,26),(-117,33),(-122,37),(-124,43),(-124,48),(-130,54),(-138,59),(-148,60),(-155,58),(-165,54),(-158,59),(-166,61),(-162,64)],
    [(-73,78),(-60,82),(-35,83),(-20,80),(-20,74),(-25,70),(-40,65),(-44,60),(-51,64),(-54,70),(-62,76)],
    [(-110,73),(-95,75),(-80,74),(-68,70),(-66,65),(-75,66),(-85,71),(-100,70)],
    [(-84,22),(-78,23),(-74,20),(-78,20)], [(-72,20),(-68,19),(-72,18)],
    [(-77,8),(-72,12),(-62,10),(-52,5),(-50,0),(-44,-2),(-35,-6),(-37,-12),(-40,-20),(-48,-26),(-53,-33),(-58,-35),(-58,-38),(-65,-42),(-66,-47),(-69,-52),(-72,-54),(-75,-48),(-73,-40),(-71,-30),(-70,-18),(-76,-14),(-81,-6),(-80,0),(-78,4)],
    [(-6,36),(10,37),(11,33),(20,31),(31,31),(34,28),(37,21),(43,12),(51,12),(47,4),(40,-3),(40,-14),(35,-20),(32,-28),(26,-34),(18,-34),(14,-24),(12,-16),(13,-8),(9,-1),(9,4),(4,6),(-5,5),(-9,5),(-14,10),(-17,15),(-16,21),(-13,28),(-9,32)],
    [(49,-12),(50,-16),(47,-25),(44,-24),(44,-17)],
    [(-9,43),(-9,37),(-5,36),(0,39),(3,42),(8,44),(12,42),(16,38),(18,40),(13,45),(19,42),(22,37),(24,38),(23,41),(28,41),(27,37),(36,36),(34,31),(35,28),(39,21),(43,13),(52,16),(59,22),(56,26),(50,30),(57,26),(66,25),(72,20),(77,8),(80,15),(87,21),(92,22),(95,16),(98,10),(103,1),(104,4),(100,13),(105,9),(109,12),(106,19),(110,21),(117,23),(121,29),(119,35),(122,37),(118,39),(125,40),(126,35),(129,36),(128,40),(133,43),(140,48),(141,53),(137,54),(143,59),(155,59),(157,51),(162,57),(170,60),(179,63),(179,69),(160,70),(140,73),(128,72),(113,74),(100,77),(85,74),(70,73),(67,69),(55,69),(44,67),(40,64),(34,67),(41,67),(30,70),(20,70),(12,65),(5,61),(7,58),(11,59),(13,56),(18,60),(17,63),(23,66),(22,61),(30,60),(22,58),(20,55),(11,54),(8,57),(8,54),(4,52),(-1,49),(-4,48),(-1,46),(-2,43)],
    [(-5,50),(1,51),(0,54),(-3,58),(-6,57),(-4,54)], [(-10,52),(-6,52),(-6,55),(-9,55)], [(-24,65),(-14,65),(-16,67),(-22,66)],
    [(130,31),(132,34),(136,34),(140,35),(142,40),(146,43),(142,46),(139,42),(138,38),(132,36),(128,33)],
    [(119,21),(123,24),(122,27),(118,24)], [(120,18),(123,16),(126,8),(122,10),(119,14)],
    [(109,1),(114,5),(119,6),(117,0),(115,-4),(110,-3)], [(95,5),(104,-1),(106,-6),(101,-3)], [(105,-6),(115,-8),(106,-9)], [(119,0),(125,1),(122,-5),(119,-4)],
    [(131,-1),(141,-3),(150,-10),(143,-9),(138,-8)],
    [(114,-22),(122,-18),(129,-15),(136,-12),(136,-16),(141,-17),(142,-11),(146,-19),(153,-26),(150,-37),(140,-38),(135,-33),(129,-32),(116,-35)],
    [(145,-41),(148,-41),(147,-44)], [(173,-35),(178,-38),(174,-41),(167,-46),(171,-43),(174,-39)], [(80,9),(82,7),(80,6)]]


def chaikin(p, k=2):
    for _ in range(k):
        o = []
        for a, b in zip(p, p[1:] + p[:1]): o += [(a[0] * .75 + b[0] * .25, a[1] * .75 + b[1] * .25), (a[0] * .25 + b[0] * .75, a[1] * .25 + b[1] * .75)]
        p = o
    return p


W, H = 2048, 1024; land = Image.new('L', (W * 2, H * 2)); d = ImageDraw.Draw(land)
for p in LAND:
    for o in (-360, 0, 360): d.polygon([((a + o) / 360 * W * 2, (90 - b) / 180 * H * 2) for a, b in chaikin(p)], fill=255)
d.polygon([(0, H * 2)] + [(i / 60 * W * 2, (90 + 71 + 4 * math.sin(i * .7) + 3 * math.sin(i * 1.9)) / 180 * H * 2) for i in range(61)] + [(W * 2, H * 2)], fill=255)
land = land.resize((W, H), Image.LANCZOS); m = np.asarray(land) / 255.
def grown(r): return np.clip(np.asarray(land.filter(ImageFilter.GaussianBlur(r))) / 255. * 3.4, 0, 1)
def moved(q, dx, dy): return np.roll(np.roll(q, dx, 1), dy, 0)
lat = np.abs(np.linspace(90, -90, H))[:, None] * np.ones((1, W)); g1 = noise(H, W, 9, 18, 4); g2 = noise(H, W, 30, 60, 3)
pale = grown(22); sea = mix((.10, .42, .66), (.16, .56, .76), poster(g1, 4)); sea = sea * (1 - .55 * pale[..., None]) + np.array((.42, .80, .86)) * .55 * pale[..., None]
for k in range(12): sea[:, int(k * W / 12) - 1:int(k * W / 12) + 2] *= 1.12
for k in range(1, 6): sea[int(k * H / 6) - 1:int(k * H / 6) + 2] *= 1.12
rim = grown(7); shade = moved(np.asarray(land.filter(ImageFilter.GaussianBlur(9))) / 255., 9, 12)
out = sea * (1 - .50 * np.clip(shade * 1.6, 0, 1))[..., None]; out = out * (1 - rim[..., None]) + np.array((.98, .95, .86)) * rim[..., None]
hot = np.clip(1 - np.abs(lat - 22) / 13 + (g2 - .5) * 1.2, 0, 1); ice = np.clip((lat - 62) / 8 + (g2 - .5), 0, 1)
soil = mix((.36, .66, .28), (.56, .78, .32), poster(g1, 5)); soil = soil * (1 - .75 * hot[..., None]) + np.array((.96, .74, .36)) * .75 * hot[..., None]
soil = soil * (1 - ice[..., None]) + np.array((.94, .97, .98)) * ice[..., None]
inner = np.clip(m * 4 - 3, 0, 1); out = out * (1 - inner[..., None]) + soil * inner[..., None]
save('LibGlobe', out * np.tile(paper, (2, 4))[..., None])

# ---------- eight destinations ----------
NATIONS = ['台灣', '日本', '印度', '埃及', '法國', '美國', '巴西', '澳洲']
W, H, S = 384, 256, 4


def star5(d, cx, cy, r, c, a0=-PI / 2, n=5, k=.382):
    d.polygon([(cx + (r if i % 2 == 0 else r * k) * math.cos(a0 + i * PI / n), cy + (r if i % 2 == 0 else r * k) * math.sin(a0 + i * PI / n)) for i in range(2 * n)], fill=c)


def flag(i):
    w, h = W * S, H * S; im = Image.new('RGB', (w, h), (250, 248, 240)); d = ImageDraw.Draw(im); R = d.rectangle
    if i == 0:
        R((0, 0, w, h), fill=(214, 24, 44)); R((0, 0, w / 2, h / 2), fill=(20, 40, 130)); cx, cy = w / 4, h / 4
        star5(d, cx, cy, h * .215, (255, 255, 255), n=12, k=.62); d.ellipse((cx - h * .125, cy - h * .125, cx + h * .125, cy + h * .125), fill=(20, 40, 130)); d.ellipse((cx - h * .108, cy - h * .108, cx + h * .108, cy + h * .108), fill=(255, 255, 255))
    if i == 1: d.ellipse((w / 2 - h * .3, h * .2, w / 2 + h * .3, h * .8), fill=(200, 12, 48))
    if i == 2:
        R((0, 0, w, h / 3), fill=(255, 150, 44)); R((0, h * 2 / 3, w, h), fill=(16, 130, 60)); r = h * .145; d.ellipse((w / 2 - r, h / 2 - r, w / 2 + r, h / 2 + r), outline=(16, 20, 130), width=int(h * .02))
        for k in range(12): a = k * PI / 12; d.line((w / 2 - r * math.cos(a), h / 2 - r * math.sin(a), w / 2 + r * math.cos(a), h / 2 + r * math.sin(a)), fill=(16, 20, 130), width=int(h * .008))
    if i == 3:
        R((0, 0, w, h / 3), fill=(206, 17, 38)); R((0, h * 2 / 3, w, h), fill=(20, 18, 24)); g = (196, 148, 40)
        d.polygon([(w / 2, h * .37), (w / 2 + h * .03, h * .40), (w / 2 + h * .13, h * .38), (w / 2 + h * .11, h * .56), (w / 2 + h * .04, h * .60), (w / 2 + h * .06, h * .64), (w / 2 - h * .06, h * .64), (w / 2 - h * .04, h * .60), (w / 2 - h * .11, h * .56), (w / 2 - h * .13, h * .38), (w / 2 - h * .03, h * .40)], fill=g)
    if i == 4: R((0, 0, w / 3, h), fill=(20, 50, 150)); R((w * 2 / 3, 0, w, h), fill=(226, 34, 54))
    if i == 5:
        for k in range(0, 13, 2): R((0, k * h / 13, w, (k + 1) * h / 13), fill=(190, 24, 50))
        R((0, 0, w * .42, h * 7 / 13), fill=(44, 46, 108))
        for r in range(5):
            for c in range(6): star5(d, w * .42 * (c + .5) / 6, h * 7 / 13 * (r + .5) / 5, h * .034, (255, 255, 255))
    if i == 6:
        R((0, 0, w, h), fill=(0, 152, 62)); d.polygon([(w * .08, h / 2), (w / 2, h * .09), (w * .92, h / 2), (w / 2, h * .91)], fill=(255, 218, 0)); r = h * .245; d.ellipse((w / 2 - r, h / 2 - r, w / 2 + r, h / 2 + r), fill=(0, 40, 118))
        d.arc((w / 2 - r * 1.75, h / 2 - r * .22, w / 2 + r * 1.35, h / 2 + r * 2.9), 232, 318, fill=(255, 255, 255), width=int(h * .035))
        for q, e in ((-.1, .1), (.06, .13), (-.12, .16), (.0, .18), (.12, .07)): star5(d, w / 2 + q * h, h / 2 + e * h, h * .014, (255, 255, 255))
    if i == 7:
        b = (0, 26, 130); R((0, 0, w, h), fill=b); cw, ch = w / 2, h / 2
        jack = Image.new('RGB', (int(cw), int(ch)), b); j = ImageDraw.Draw(jack)
        for c_, q in (((255, 255, 255), .20), ((206, 20, 44), .07)): j.line((0, 0, cw, ch), fill=c_, width=int(ch * q)); j.line((0, ch, cw, 0), fill=c_, width=int(ch * q))
        for c_, q in (((255, 255, 255), .33), ((206, 20, 44), .19)): j.rectangle((cw / 2 - ch * q / 2, 0, cw / 2 + ch * q / 2, ch), fill=c_); j.rectangle((0, ch / 2 - ch * q / 2, cw, ch / 2 + ch * q / 2), fill=c_)
        im.paste(jack, (0, 0)); star5(d, w * .25, h * .77, h * .12, (255, 255, 255), n=7, k=.45)
        for q, e, r in ((.75, .18, .06), (.63, .42, .06), (.87, .38, .06), (.75, .80, .06), (.80, .54, .035)): star5(d, w * q, h * e, h * r, (255, 255, 255), n=7, k=.45)
    return im


for i in range(8): save(f'LibNation{i}', arr(flag(i), W, H))
im = Image.new('RGB', (W * S, H * S), (92, 40, 150)); d = ImageDraw.Draw(im)  # the fog's home-made flag
for k in range(5): d.ellipse((W * S * (.18 + k * .13), H * S * (.30 + .08 * (k % 2)), W * S * (.36 + k * .13), H * S * .80), fill=(184, 120, 240))
for q in (-1, 1): d.polygon([(W * S * (.5 + q * .05), H * S * .50), (W * S * (.5 + q * .17), H * S * .42), (W * S * (.5 + q * .14), H * S * .58)], fill=(255, 226, 80))
d.arc((W * S * .40, H * S * .45, W * S * .60, H * S * .74), 20, 160, fill=(60, 16, 100), width=26); save('LibNation8', arr(im, W, H))


# ---------- rubber stamp marks ----------
def landmark(d, i, c, s):
    """centred silhouettes inside a circle of radius ~70 on a 256 canvas"""
    P = lambda p: d.polygon([(a * s, b * s) for a, b in p], fill=c); E = lambda x0, y0, x1, y1: d.ellipse((x0 * s, y0 * s, x1 * s, y1 * s), fill=c); R = lambda x0, y0, x1, y1: d.rectangle((x0 * s, y0 * s, x1 * s, y1 * s), fill=c)
    if i == 0:
        for k in range(6): y = 152 - k * 14; P([(112, y), (144, y), (149, y - 12), (107, y - 12)])
        P([(104, 170), (152, 170), (144, 154), (112, 154)]); P([(118, 68), (138, 68), (134, 58), (122, 58)]); R(126, 40, 130, 60)
    if i == 1: P([(62, 168), (194, 168), (150, 92), (142, 98), (134, 90), (128, 98), (120, 90), (113, 98), (106, 92)]); P([(109, 86), (116, 76), (140, 76), (147, 86), (141, 91), (134, 83), (128, 91), (120, 83), (114, 91)])
    if i == 2:
        R(84, 128, 172, 168); E(100, 76, 156, 136); P([(120, 84), (136, 84), (128, 56)])
        for x in (68, 182): R(x, 92, x + 7, 168); E(x - 3, 82, x + 10, 96)
    if i == 3: P([(58, 168), (170, 168), (114, 72)]); P([(150, 124), (200, 168), (176, 168), (144, 130)]); E(166, 64, 190, 88)
    if i == 4: P([(125, 44), (131, 44), (137, 100), (119, 100)]); P([(116, 104), (140, 104), (146, 132), (110, 132)]); P([(106, 136), (150, 136), (176, 172), (152, 172), (140, 152), (116, 152), (104, 172), (80, 172)])
    if i == 5:
        P([(108, 172), (150, 172), (143, 98), (115, 98)]); E(117, 74, 141, 100); P([(140, 106), (158, 70), (166, 74), (150, 114)]); E(155, 50, 173, 72)
        for k in range(5): a = math.radians(-150 + k * 30); P([(129 + 10 * math.cos(a - .5), 82 + 10 * math.sin(a - .5)), (129 + 26 * math.cos(a), 82 + 26 * math.sin(a)), (129 + 10 * math.cos(a + .5), 82 + 10 * math.sin(a + .5))])
    if i == 6: P([(120, 90), (136, 90), (142, 146), (114, 146)]); R(74, 92, 182, 104); E(118, 66, 138, 88); P([(62, 172), (194, 172), (150, 144), (106, 144)])
    if i == 7: P([(58, 168), (198, 168), (190, 154), (66, 154)]); P([(70, 150), (112, 150), (112, 92), (88, 112)]); P([(104, 150), (152, 150), (150, 70), (120, 100)]); P([(146, 150), (190, 150), (186, 100), (162, 118)])


def worn(im):
    """uneven ink"""
    a = np.asarray(im) / 255.; n = a.shape[0]; q = noise(n, n, 34, 34, 2) * .6 + noise(n, n, 5, 5, 2) * .4; return a * np.clip((q - .26) * 7, .30, 1)


for i in range(8):
    S = 4; im = Image.new('L', (256 * S, 256 * S)); d = ImageDraw.Draw(im); e = lambda r, w: d.ellipse(((128 - r) * S, (128 - r) * S, (128 + r) * S, (128 + r) * S), outline=255, width=w * S)
    e(122, 7); e(88, 3); landmark(d, i, 255, S)
    for k, ch in enumerate(f'{NATIONS[i]}・核准・{NATIONS[i]}・核准・'):
        n = 12; a = 2 * PI * k / n - PI / 2; t = Image.new('L', (40 * S, 40 * S)); ImageDraw.Draw(t).text((20 * S, 20 * S), ch, font=F(25 * S), fill=255, anchor='mm'); t = t.rotate(-math.degrees(a) - 90, resample=Image.BICUBIC)
        im.paste(255, (int((128 + 103 * math.cos(a) - 20) * S), int((128 + 103 * math.sin(a) - 20) * S)), t)
    a = worn(im.resize((256, 256), Image.LANCZOS)); save(f'LibMark{i}', np.dstack([a] * 3), a)
S = 4; im = Image.new('L', (256 * S, 256 * S)); d = ImageDraw.Draw(im); d.rounded_rectangle((12 * S, 62 * S, 244 * S, 194 * S), 22 * S, outline=255, width=11 * S); d.rounded_rectangle((28 * S, 78 * S, 228 * S, 178 * S), 12 * S, outline=255, width=3 * S)
d.text((128 * S, 126 * S), '退件', font=F(84 * S), fill=255, anchor='mm', stroke_width=2 * S, stroke_fill=255); im = im.rotate(9, resample=Image.BICUBIC); a = worn(im.resize((256, 256), Image.LANCZOS)); save('LibMark8', np.dstack([a] * 3), a)

# ---------- documents ----------
W, H, S = 1024, 704, 2; im = Image.new('RGB', (W * S, H * S), (250, 244, 228)); d = ImageDraw.Draw(im); half = W * S // 2
for p in range(2):  # guilloche
    for k in range(26):
        pts = [(p * half + x, H * S * .5 + (k - 13) * 56 + 46 * math.sin(x / 92 + k * .55) + 20 * math.sin(x / 37 + k)) for x in range(0, half + 1, 12)]; d.line(pts, fill=((222, 232, 224) if p == 0 else (214, 230, 238)), width=3)
d.rectangle((0, 0, half, 92 * S), fill=(40, 92, 140)); d.text((44 * S, 46 * S), '護照', font=F(50 * S), fill=(255, 240, 205), anchor='lm'); d.text((half - 40 * S, 48 * S), 'PASSPORT', font=F(30 * S), fill=(150, 200, 226), anchor='rm')
d.rectangle((34 * S, 122 * S, 274 * S, 442 * S), fill=(255, 255, 255), outline=(148, 140, 128), width=3 * S)
for y, t in ((128, '姓名'), (262, '來自')): d.text((300 * S, y * S), t, font=F(27 * S), fill=(120, 130, 140)); d.line((300 * S, (y + 106) * S, half - 28 * S, (y + 106) * S), fill=(190, 186, 172), width=2 * S)
d.rounded_rectangle((34 * S, 480 * S, half - 28 * S, 662 * S), 18 * S, fill=(255, 250, 236), outline=(190, 150, 90), width=4 * S); d.text((60 * S, 496 * S), '有效期限', font=F(34 * S), fill=(176, 118, 40))
d.text((half + 256 * S, 58 * S), '簽證 VISA', font=F(38 * S), fill=(120, 150, 170), anchor='mm')
cx, cy = half + 256 * S, 372 * S
for k in range(40): a = k * PI / 20; d.arc((cx - 196 * S, cy - 196 * S, cx + 196 * S, cy + 196 * S), math.degrees(a), math.degrees(a) + 5, fill=(150, 184, 198), width=6 * S)
d.text((cx, cy), '蓋章處', font=F(48 * S), fill=(196, 212, 218), anchor='mm')
g = np.linspace(0, 1, W)[None, :]; crease = 1 - .34 * np.exp(-((g - .5) / .018) ** 2) - .06 * np.exp(-((g - .5) / .08) ** 2)
save('LibPass', arr(im, W, H) * crease[..., None] * (.35 + .68 * np.tile(paper, (2, 2))[:H, :W])[..., None])
W, H, S = 896, 384, 2; im = Image.new('RGB', (W * S, H * S), (252, 246, 232)); d = ImageDraw.Draw(im)
d.rectangle((0, 0, W * S, 78 * S), fill=(240, 128, 62)); d.text((30 * S, 38 * S), '登機證', font=F(46 * S), fill=(255, 248, 226), anchor='lm'); d.text((606 * S, 40 * S), 'BOARDING PASS', font=F(27 * S), fill=(255, 214, 160), anchor='rm')
d.text((30 * S, 96 * S), '出發　桃園 TPE', font=F(30 * S), fill=(140, 130, 120)); d.text((30 * S, 152 * S), '目的地', font=F(34 * S), fill=(200, 92, 40))
for y in range(0, H * S, 26): d.rectangle((640 * S, y, 644 * S, y + 13), fill=(206, 190, 164))
x = 676 * S; r2 = random.Random(4)
while x < 866 * S: w = r2.choice((3, 5, 8, 11)) * S; d.rectangle((x, 108 * S, x + w, 350 * S), fill=(50, 44, 60)); x += w + r2.choice((4, 6, 9)) * S
save('LibTicket', arr(im, W, H) * (.35 + .68 * np.tile(paper, (2, 2))[:H, :W])[..., None])

# ---------- x-ray items ----------
S = 4; im = Image.new('L', (1024 * S // 2, 256 * S)); d = ImageDraw.Draw(im)
def cell(i): return (i % 4) * 128, (i // 4) * 128
def X(i, k, *a, **kw):
    ox, oy = cell(i); a = [[(p[0] + ox) * S, (p[1] + oy) * S] for p in zip(a[0][::2], a[0][1::2])]; pts = [tuple(p) for p in a]
    if k == 'poly': d.polygon(pts, **kw)
    elif k == 'line': d.line(pts, **kw)
    else: getattr(d, k)([c for p in pts for c in p], **kw)
X(0, 'rounded_rectangle', (18, 40, 110, 100), radius=10 * S, fill=170); X(0, 'rectangle', (42, 28, 74, 44), fill=170); X(0, 'ellipse', (42, 46, 88, 92), fill=255); X(0, 'ellipse', (54, 58, 76, 80), fill=90)
X(1, 'rounded_rectangle', (26, 22, 102, 108), radius=6 * S, fill=160); X(1, 'rectangle', (26, 22, 38, 108), fill=255); [X(1, 'rectangle', (50, 40 + k * 16, 92, 45 + k * 16), fill=255) for k in range(4)]
X(2, 'ellipse', (34, 50, 94, 112), fill=170); X(2, 'ellipse', (38, 18, 90, 66), fill=200); [X(2, 'ellipse', (x, 10, x + 22, 32), fill=200) for x in (32, 74)]; [X(2, 'ellipse', (x, 36, x + 7, 45), fill=40) for x in (50, 71)]
X(3, 'ellipse', (28, 38, 72, 108), fill=190); X(3, 'ellipse', (56, 38, 100, 108), fill=190); X(3, 'line', (64, 44, 72, 18), fill=255, width=6 * S); X(3, 'ellipse', (70, 16, 96, 32), fill=255)
X(4, 'poly', (14, 92, 14, 62, 40, 66, 62, 44, 80, 60, 114, 74, 114, 92), fill=180); X(4, 'rectangle', (12, 92, 116, 102), fill=255)
X(5, 'pieslice', (14, 22, 114, 118), start=180, end=360, fill=180); X(5, 'line', (64, 66, 64, 106), fill=255, width=6 * S); X(5, 'arc', (64, 92, 86, 116), start=0, end=180, fill=255, width=6 * S)
X(6, 'rounded_rectangle', (44, 42, 84, 112), radius=10 * S, fill=180); X(6, 'rectangle', (54, 20, 74, 44), fill=255); X(6, 'rectangle', (48, 66, 80, 92), fill=255)
for q in ((20, 46, 70, 104), (50, 36, 108, 106), (34, 18, 88, 74), (14, 70, 60, 112), (70, 62, 118, 112)): X(7, 'ellipse', q, fill=255)
X(7, 'poly', (36, 50, 60, 64, 38, 70), fill=0); X(7, 'poly', (92, 50, 68, 64, 90, 70), fill=0); X(7, 'line', (42, 84, 52, 92, 64, 84, 76, 92, 86, 84), fill=0, width=6 * S)
a = arr(im, 512, 256); save('LibXray', np.dstack([a] * 3), a)


# ---------- paper sky ----------
W, H = 2048, 768; y = np.linspace(0, 1, H)[:, None] * np.ones((1, W)); sky = mix((.20, .56, .92), (.74, .92, 1.0), y ** .8)
def scallop(base, amp, r0, r1, seed, floor=True):
    S = 2; r = random.Random(seed); im = Image.new('L', (W * S, H * S)); d = ImageDraw.Draw(im); x = 0
    while x < W:
        q = r.uniform(r0, r1); cy = base + amp * math.sin(x / W * 4 * PI + seed) + r.uniform(-12, 12)
        for o in (-W, 0, W): d.ellipse(((x + o - q) * S, (cy - q) * S, (x + o + q) * S, (cy + q) * S), fill=255); d.rectangle(((x + o - q) * S, cy * S, (x + o + q) * S, H * S), fill=255)
        x += q * 1.1
    return im.resize((W, H), Image.LANCZOS)
def puff(cx, cy, k, seed):
    S = 2; r = random.Random(seed); im = Image.new('L', (W * S, H * S)); d = ImageDraw.Draw(im)
    for q, e, t in ((-1.5, .1, .5), (-.75, -.25, .8), (.15, -.45, 1), (1.0, -.1, .75), (1.7, .15, .45)): d.ellipse(((cx + q * k - t * k) * S, (cy + e * k - t * k) * S, (cx + q * k + t * k) * S, (cy + e * k + t * k) * S), fill=255)
    d.rectangle((0, (cy + .42 * k) * S, W * S, H * S), fill=0); return im.resize((W, H), Image.LANCZOS)
def lay(sky, im, top, bot):
    a = np.asarray(im) / 255.; sh = moved(np.asarray(im.filter(ImageFilter.GaussianBlur(9))) / 255., 8, 12); sky = sky * (1 - .30 * sh)[..., None]; edge = np.clip(a - moved(a, 0, 5), 0, 1); c = mix(top, bot, y); c = c + edge[..., None] * .10; return sky * (1 - a[..., None]) + c * a[..., None]
sky = lay(sky, scallop(430, 46, 70, 130, 3), (.66, .86, .98), (.60, .84, .98))
for k, (cx, cy, r) in enumerate(((250, 180, 74), (760, 110, 52), (1180, 230, 88), (1700, 130, 66), (1960, 300, 50), (520, 320, 46))): sky = lay(sky, puff(cx, cy, r, k), (1, 1, 1), (.90, .96, 1))
sky = lay(sky, scallop(540, 34, 60, 120, 5), (.88, .96, 1), (.80, .93, 1)); sky = lay(sky, scallop(650, 24, 50, 90, 8), (1, 1, 1), (.94, .98, 1))
save('LibPaperSky', sky * np.tile(paper, (2, 4))[:H, :W][..., None])
print('CUSTOMS TEXTURES DONE')
