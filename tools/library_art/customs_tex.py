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
S = 4; im = Image.new('L', (1024 * S // 2, 512 * S)); d = ImageDraw.Draw(im)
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
for q in ((40, 26, 88, 60), (28, 40, 100, 112)): X(8, 'ellipse', q, fill=175)     # taro: rings and a tuft, no eyes
[X(8, 'arc', (30, 42 + k * 17, 98, 74 + k * 17), start=20, end=160, fill=255, width=4 * S) for k in range(3)]; [X(8, 'line', (64, 30, x, 10), fill=255, width=5 * S) for x in (50, 64, 78)]
X(9, 'ellipse', (14, 14, 114, 114), fill=175); [X(9, 'pieslice', (14, 14, 114, 114), start=a0, end=a0 + 30, fill=255) for a0 in range(0, 360, 60)]; X(9, 'ellipse', (42, 42, 86, 86), fill=0)
X(10, 'poly', (40, 18, 88, 18, 116, 44, 108, 80, 94, 76, 98, 116, 30, 116, 34, 76, 20, 80, 12, 44), fill=175); X(10, 'poly', (48, 18, 80, 18, 64, 46), fill=255); X(10, 'line', (64, 46, 64, 116), fill=255, width=5 * S); [X(10, 'ellipse', (72, 58 + k * 18, 80, 66 + k * 18), fill=255) for k in range(3)]
X(11, 'rounded_rectangle', (34, 20, 88, 92), radius=24 * S, fill=175); X(11, 'ellipse', (76, 46, 112, 78), fill=175); X(11, 'rounded_rectangle', (32, 86, 90, 110), radius=6 * S, fill=255)
X(12, 'ellipse', (8, 62, 120, 100), fill=175); X(12, 'ellipse', (34, 24, 94, 88), fill=190); X(12, 'line', (35, 66, 93, 66), fill=255, width=9 * S)
X(13, 'rounded_rectangle', (40, 38, 88, 114), radius=12 * S, fill=175); X(13, 'rectangle', (52, 24, 76, 40), fill=255); X(13, 'rounded_rectangle', (46, 14, 82, 26), radius=5 * S, fill=200); X(13, 'line', (48, 62, 80, 62), fill=255, width=5 * S)
X(14, 'arc', (26, 14, 102, 74), start=10, end=170, fill=180, width=20 * S); X(14, 'poly', (70, 58, 92, 52, 100, 108, 78, 112), fill=180); [X(14, 'line', (74 + k * 2, 74 + k * 14, 96 + k * 2, 70 + k * 14), fill=255, width=5 * S) for k in range(3)]
X(15, 'ellipse', (26, 34, 102, 110), fill=175); X(15, 'ellipse', (38, 46, 90, 98), fill=255); X(15, 'line', (64, 72, 64, 54), fill=60, width=5 * S); X(15, 'line', (64, 72, 78, 78), fill=60, width=5 * S); [X(15, 'ellipse', q, fill=200) for q in ((22, 18, 50, 44), (78, 18, 106, 44))]
a = arr(im, 512, 512); save('LibXray', np.dstack([a] * 3), a)

# ---------- the smaller papers: luggage tag, declaration, night card, pet card ----------
def sheet(name, w, h, base, draw, rough=(2, 2)):
    S = 2; im = Image.new('RGB', (w * S, h * S), base); draw(ImageDraw.Draw(im), S, w, h); save(name, arr(im, w, h) * (.35 + .68 * np.tile(paper, rough)[:h, :w])[..., None])
def tag(d, S, w, h):
    d.rectangle((0, 0, 96 * S, h * S), fill=(66, 150, 196)); d.ellipse((26 * S, h * S // 2 - 22 * S, 70 * S, h * S // 2 + 22 * S), fill=(245, 236, 214), outline=(34, 96, 140), width=5 * S)
    d.text((122 * S, 44 * S), '行李條', font=F(52 * S), fill=(34, 96, 140), anchor='lm'); d.line((116 * S, 82 * S, (w - 20) * S, 82 * S), fill=(150, 190, 210), width=4 * S)
    x = 122 * S; r = random.Random(3)
    while x < (w - 26) * S: q = r.choice((3, 5, 8, 11)) * S; d.rectangle((x, (h - 74) * S, x + q, (h - 20) * S), fill=(50, 60, 80)); x += q + r.choice((4, 6, 9)) * S
sheet('LibTag', 512, 460, (252, 246, 232), tag)
def form(d, S, w, h):
    d.rectangle((0, 0, w * S, 92 * S), fill=(112, 88, 160)); d.text((26 * S, 46 * S), '申報單', font=F(54 * S), fill=(255, 246, 226), anchor='lm'); d.text((w * S - 24 * S, 48 * S), '帶了什麼', font=F(32 * S), fill=(214, 200, 240), anchor='rm')
    for k in range(3): x = (20 + k * 162) * S; d.rounded_rectangle((x, 120 * S, x + 150 * S, 372 * S), 18 * S, fill=(255, 252, 242), outline=(180, 164, 206), width=4 * S)
    d.line((26 * S, 418 * S, (w - 26) * S, 418 * S), fill=(200, 190, 214), width=4 * S)
sheet('LibForm', 512, 460, (246, 240, 232), form)
def night(sun):
    def draw(d, S, w, h):
        top = (250, 178, 64) if sun else (44, 52, 112); d.rectangle((0, 0, w * S, 92 * S), fill=(34, 40, 92)); d.text((26 * S, 46 * S), '夜航卡', font=F(54 * S), fill=(255, 226, 150), anchor='lm'); d.text((w * S - 24 * S, 48 * S), '那邊現在', font=F(32 * S), fill=(170, 184, 236), anchor='rm')
        d.rounded_rectangle((22 * S, 112 * S, (w - 22) * S, (h - 20) * S), 26 * S, fill=(150, 212, 240) if sun else (36, 42, 96)); cx, cy = 158 * S, 280 * S
        if sun:
            for k in range(12): a = k * PI / 6; d.polygon([(cx + 122 * S * math.cos(a), cy + 122 * S * math.sin(a)), (cx + 84 * S * math.cos(a + .2), cy + 84 * S * math.sin(a + .2)), (cx + 84 * S * math.cos(a - .2), cy + 84 * S * math.sin(a - .2))], fill=(255, 214, 90))
            d.ellipse((cx - 80 * S, cy - 80 * S, cx + 80 * S, cy + 80 * S), fill=(255, 190, 60), outline=(255, 246, 220), width=7 * S)
        else:
            d.ellipse((cx - 92 * S, cy - 92 * S, cx + 92 * S, cy + 92 * S), fill=(255, 232, 160)); d.ellipse((cx - 44 * S, cy - 104 * S, cx + 124 * S, cy + 64 * S), fill=(36, 42, 96))
            for x, y, q in ((250, 176, 16), (228, 372, 11), (470, 160, 12), (462, 392, 14)): star5(d, x * S, y * S, q * S, (255, 240, 190))
        d.text((372 * S, 282 * S), '白天' if sun else '晚上', font=F(86 * S), fill=(190, 92, 20) if sun else (255, 236, 176), anchor='mm')
    return draw
sheet('LibHour1', 512, 460, (252, 246, 232), night(True)); sheet('LibHour2', 512, 460, (252, 246, 232), night(False))
def cert(d, S, w, h):
    d.rectangle((0, 0, w * S, 92 * S), fill=(66, 146, 104)); d.text((26 * S, 46 * S), '寵物證', font=F(54 * S), fill=(255, 246, 226), anchor='lm')
    for x, y, q in ((426, 52, 20), (400, 30, 9), (418, 20, 9), (438, 20, 9), (456, 32, 9)): d.ellipse(((x - q) * S, (y - q * .85) * S, (x + q) * S, (y + q * .85) * S), fill=(200, 240, 214))
    d.rounded_rectangle((24 * S, 114 * S, 304 * S, (h - 24) * S), 20 * S, fill=(214, 236, 246), outline=(120, 170, 140), width=5 * S)
    d.text((326 * S, 134 * S), '同行寵物', font=F(36 * S), fill=(120, 140, 126)); d.line((326 * S, 270 * S, (w - 24) * S, 270 * S), fill=(180, 196, 184), width=4 * S)
sheet('LibCert', 512, 460, (250, 246, 230), cert)
def ident(d, S, w, h):
    d.rectangle((0, 0, w * S, 74 * S), fill=(214, 92, 62)); d.text((24 * S, 37 * S), '嘉年華專機　團體照', font=F(44 * S), fill=(255, 246, 226), anchor='lm'); d.rounded_rectangle((14 * S, 86 * S, (w - 14) * S, (h - 14) * S), 14 * S, fill=(255, 255, 255), outline=(200, 180, 150), width=3 * S)
sheet('LibGroupCard', 1024, 460, (252, 246, 232), ident)

# ---------- night half of the globe, same layout as LibGlobe. multiplied over the daylight ----------
W, H = 1024, 512; lon = (np.arange(W) / W * 360)[None, :] * np.ones((H, 1)); c = np.cos(np.radians(lon + 38)); k = np.clip(c * 5 + .5, 0, 1); k = k * k * (3 - 2 * k); night_ = mix((.17, .19, .50), (1, 1, 1), k); edge = np.exp(-((c - .02) / .07) ** 2)[..., None]; night_ = night_ * (1 - edge * np.array((.0, .16, .34))); r = np.random.RandomState(4)
save('LibGlobeNight', np.clip(night_, 0, 1))

# ---------- twelve postage stamps for the album ----------
POST = ['', '', '', '', '', '', '', '', '大風吹', '行李高手', '專機領隊', '捉霧達人']; PC = [(38, 140, 120), (214, 74, 84), (236, 146, 60), (206, 160, 60), (70, 104, 206), (90, 100, 170), (56, 156, 84), (236, 120, 74), (110, 170, 210), (236, 176, 60), (214, 92, 140), (120, 70, 180)]
for i in range(12):
    S = 4; w, h = 192, 224; im = Image.new('RGBA', (w * S, h * S)); d = ImageDraw.Draw(im); d.rectangle((8 * S, 8 * S, (w - 8) * S, (h - 8) * S), fill=(255, 251, 240, 255))
    for k in range(12): [d.ellipse(((16 + k * 14.6 - 5) * S, (y - 5) * S, (16 + k * 14.6 + 5) * S, (y + 5) * S), fill=(0, 0, 0, 0)) for y in (8, h - 8)]
    for k in range(14): [d.ellipse(((x - 5) * S, (17 + k * 14.6 - 5) * S, (x + 5) * S, (17 + k * 14.6 + 5) * S), fill=(0, 0, 0, 0)) for x in (8, w - 8)]
    d.rectangle((22 * S, 22 * S, (w - 22) * S, (h - 22) * S), fill=PC[i] + (255,)); d.rectangle((22 * S, 150 * S, (w - 22) * S, (h - 22) * S), fill=tuple(int(c * .72) for c in PC[i]) + (255,))
    art = Image.new('L', (256 * S, 256 * S)); a = ImageDraw.Draw(art)
    if i < 8: landmark(a, i, 255, S)
    elif i == 8: [a.arc(((40 + k * 8) * S, (78 + k * 34) * S, (200 - k * 10) * S, (130 + k * 34) * S), 180, 380, fill=255, width=11 * S) for k in range(3)]
    elif i == 9: a.rounded_rectangle((70 * S, 100 * S, 186 * S, 186 * S), 14 * S, fill=255); a.arc((102 * S, 72 * S, 154 * S, 126 * S), 180, 360, fill=255, width=10 * S); [a.rectangle((x * S, 100 * S, (x + 9) * S, 186 * S), fill=90) for x in (92, 154)]
    elif i == 10: a.polygon([(44 * S, 140 * S), (212 * S, 84 * S), (150 * S, 186 * S), (124 * S, 150 * S)], fill=255); a.polygon([(212 * S, 84 * S), (124 * S, 150 * S), (112 * S, 184 * S)], fill=140)
    else:
        [a.ellipse([q * S for q in e_], fill=255) for e_ in ((66, 92, 130, 190), (112, 66, 190, 180), (84, 60, 150, 130), (60, 130, 200, 192))]; [a.polygon([(q * S, w_ * S) for q, w_ in z], fill=0) for z in (((92, 104), (120, 122), (94, 128)), ((166, 104), (138, 122), (164, 128)))]; a.line([(q * S, w_ * S) for q, w_ in ((100, 154), (114, 164), (130, 154), (146, 164), (160, 154))], fill=0, width=8 * S)
    art = art.crop((40 * S, 50 * S, 216 * S, 206 * S)).resize((132 * S, 117 * S), Image.LANCZOS); im.paste((255, 250, 232, 255), (30 * S, 28 * S), art)
    d.text((w * S // 2, 176 * S), POST[i] or NATIONS[i], font=F((30 if len(POST[i]) < 4 else 26) * S), fill=(255, 250, 232), anchor='mm'); out = np.asarray(im.resize((w, h), Image.LANCZOS)) / 255.; save(f'LibPost{i}', out[..., :3], out[..., 3])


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
def other(name, top, low, far, mid, near, pale, puffs):     # rain, night and dawn from the same scissors
    sky = mix(top, low, y ** .8); sky = lay(sky, scallop(430, 46, 70, 130, 3), *far)
    for k, (cx, cy, r) in enumerate(puffs): sky = lay(sky, puff(cx, cy, r, k), *pale)
    sky = lay(sky, scallop(540, 34, 60, 120, 5), *mid); sky = lay(sky, scallop(650, 24, 50, 90, 8), *near); return sky
P_ = ((250, 180, 94), (760, 110, 82), (1180, 230, 98), (1700, 130, 86), (1960, 300, 70), (520, 320, 66)); t_ = np.tile(paper, (2, 4))[:H, :W][..., None]
save('LibPaperRain', other('', (.36, .44, .56), (.62, .70, .78), ((.52, .60, .70), (.50, .58, .68)), ((.62, .70, .78), (.58, .66, .74)), ((.72, .78, .84), (.68, .75, .82)), ((.78, .82, .88), (.60, .66, .76)), P_ + ((1460, 330, 74), (90, 330, 60))) * t_)
nite = other('', (.05, .06, .20), (.16, .17, .42), ((.15, .16, .40), (.17, .18, .44)), ((.20, .21, .48), (.22, .23, .50)), ((.25, .26, .54), (.28, .28, .56)), ((.26, .28, .56), (.20, .22, .48)), ((520, 330, 56), (1500, 300, 66)))
S = 2; im = Image.new('L', (W * S, H * S)); d = ImageDraw.Draw(im); r = random.Random(3); [star5(d, r.uniform(0, W) * S, r.uniform(8, 400) * S, r.choice((3, 4, 5, 9, 12)) * S, r.randint(150, 255)) for _ in range(150)]; st = arr(im, W, H)[..., None]
save('LibPaperNight', (nite * (1 - st) + np.array((1, .92, .66)) * st) * t_)
dawn = other('', (.40, .44, .74), (1.0, .72, .56), ((.90, .62, .62), (.98, .72, .58)), ((1.0, .76, .60), (1.0, .82, .62)), ((1.0, .86, .68), (1.0, .90, .72)), ((1.0, .86, .80), (.96, .68, .66)), P_[:4])
rad = np.hypot((np.arange(W)[None, :] - 1330), (np.arange(H)[:, None] - 470.)); ray = np.clip(1 - rad / 900, 0, 1)[..., None] ** 2; disc = np.clip((128 - rad) / 3, 0, 1)[..., None]; dawn = dawn + ray * np.array((.28, .20, .06)); dawn = dawn * (1 - disc) + np.array((1.0, .93, .66)) * disc; save('LibPaperDawn', np.clip(dawn, 0, 1) * t_)
# floors: starry carpet for the lounge, painted asphalt for the apron
W = H = 1024; y, x = np.mgrid[0:H, 0:W]; S = 2; im = Image.new('RGB', (W * S, H * S), (58, 56, 118)); d = ImageDraw.Draw(im); r = random.Random(6)
for i in range(4):
    for j in range(4): cx, cy = (i * 256 + 128) * S, (j * 256 + 128) * S; d.regular_polygon((cx, cy, 168 * S), 4, rotation=45 if (i + j) % 2 else 0, fill=(66, 66, 132) if (i + j) % 2 else (52, 50, 108)); star5(d, cx, cy, 30 * S, (232, 190, 110)); [star5(d, cx + a_ * 92 * S, cy + b_ * 92 * S, 9 * S, (150, 150, 214)) for a_ in (-1, 1) for b_ in (-1, 1)]
save('LibLounge', arr(im, W, H) * np.tile(paper, (2, 2))[..., None])
im = Image.new('RGB', (W * S, H * S), (176, 170, 186)); d = ImageDraw.Draw(im); [d.rectangle((0, k * 256 * S, W * S, k * 256 * S + 3 * S), fill=(156, 150, 170)) for k in range(4)]; [d.rectangle((k * 256 * S, 0, k * 256 * S + 3 * S, H * S), fill=(156, 150, 170)) for k in range(4)]
for a0, a1, c_ in (((90, 0), (90, 1024), (250, 214, 110)), ((760, 0), (760, 1024), (246, 244, 238))): d.line([q * S for q in (*a0, *a1)], fill=c_, width=14 * S)
[d.rectangle((400 * S, (k * 128 + 20) * S, 430 * S, (k * 128 + 84) * S), fill=(246, 244, 238)) for k in range(8)]; save('LibApron', arr(im, W, H) * (.90 + .16 * noise(H, W, 7, 7, 4))[..., None] * np.tile(paper, (2, 2))[..., None])
print('CUSTOMS TEXTURES DONE')
