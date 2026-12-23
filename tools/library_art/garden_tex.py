# Textures for level 14: four paper-cut meadows, layered stone, roof tiles, lotus veins, the season dial, the folding screen that hints at the last
# petal, cut paper clouds, water marks, falling petals and the HUD icons.
# python garden_tex.py      writes into ./tex like the other texture scripts
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from textures import noise, save, poster, mix

rnd = random.Random(14); PI = math.pi
F = lambda size, bold=True: ImageFont.truetype('C:/Windows/Fonts/msjhbd.ttc' if bold else 'C:/Windows/Fonts/msjh.ttc', size)
KAI = lambda size: ImageFont.truetype('C:/Windows/Fonts/kaiu.ttf', size)
def arr(im): return np.asarray(im.convert('RGB')) / 255.


def blur(a, r):
    """gaussian blur that wraps round the tile"""
    h, w = a.shape; p = int(r * 3) + 1; b = np.pad(a, p, mode='wrap'); im = Image.fromarray((np.clip(b, 0, 1) * 255).astype('uint8')).filter(ImageFilter.GaussianBlur(r)); return (np.asarray(im) / 255.)[p:p + h, p:p + w]


def cut(base, mask, col, shadow=.30, off=(5, 7), soft=6, edge=.10):
    """lays one sheet of cut paper over the picture: soft drop shadow, bright cut edge"""
    m = np.clip(mask, 0, 1); s = np.roll(blur(m, soft), off, (0, 1)) * (1 - m); out = base * (1 - shadow * s[..., None]); out = out * (1 - m[..., None]) + np.asarray(col) * m[..., None]
    lip = np.clip(m - np.roll(m, (3, 2), (0, 1)), 0, 1); return out + edge * lip[..., None]
def step(v, at, w=.010): return np.clip((v - at) / w + .5, 0, 1)
def fibre(h, w, k=.05): return (1 - k + 2 * k * noise(h, w, 90, 90, 2))[..., None] * (1 - k * .6 + 1.2 * k * noise(h, w, 8, 60, 3))[..., None]


def stamps(n, shapes, count, size, seed, S=2):
    """scattered little shapes, wrapping round the tile. returns one mask per shape list entry"""
    r = random.Random(seed); ims = [Image.new('L', (n * S, n * S)) for _ in shapes]; ds = [ImageDraw.Draw(i) for i in ims]
    for _ in range(count):
        x, y, a, z, k = r.random() * n, r.random() * n, r.random() * 2 * PI, r.uniform(*size), r.randrange(100)
        for tx in (-n, 0, n):
            for ty in (-n, 0, n):
                if not (-80 < x + tx < n + 80 and -80 < y + ty < n + 80): continue
                for d, f in zip(ds, shapes):
                    for p in f(k): d.polygon([((x + tx + z * (u * math.cos(a) - v * math.sin(a))) * S, (y + ty + z * (u * math.sin(a) + v * math.cos(a))) * S) for u, v in p], fill=255)
    return [np.asarray(i.resize((n, n), Image.LANCZOS)) / 255. for i in ims]


def circ(x, y, r, n=14, sx=1, sy=1): return [(x + r * sx * math.cos(2 * PI * i / n), y + r * sy * math.sin(2 * PI * i / n)) for i in range(n)]
def petal(a, L, w, n=8):
    p = [(L * i / n, w * math.sin(PI * (i / n) ** .8)) for i in range(n + 1)] + [(L * i / n, -w * math.sin(PI * (i / n) ** .8)) for i in range(n, -1, -1)]; return [(x * math.cos(a) - y * math.sin(a), x * math.sin(a) + y * math.cos(a)) for x, y in p]
FLOWER = [petal(i * 2 * PI / 5, 1, .42) for i in range(5)]
def maple(s=1):
    o = []
    for a, L in ((-1.95, .62), (-1.0, .92), (0, 1.0), (1.0, .92), (1.95, .62)):
        for u, w in ((.30, -.13), (.55, -.24), (.62, -.15), (1, 0), (.62, .15), (.55, .24), (.30, .13)): x, y = u * L, w * L; o.append((s * (x * math.cos(a) - y * math.sin(a)), s * (x * math.sin(a) + y * math.cos(a))))
    return o
CLOVER = [circ(.55 * math.cos(a), .55 * math.sin(a), .46) for a in (.5, 2.6, 4.7)]

# ---------------------------------------------------------------- four meadows, 6.25 m a tile
N = 1024
def meadow(name, base, tones, seed, grain=.05):
    np.random.seed(seed); c = np.ones((N, N, 3)) * np.asarray(base); v = noise(N, N, 5, 5, 4); w = noise(N, N, 9, 9, 3)
    for k, t in enumerate(tones): c = cut(c, step((v if k % 2 == 0 else w), .47 + .07 * (k // 2)), t, .17, (4, 5), 6, .035)
    return c * fibre(N, N, grain)
c = meadow('0', (.50, .74, .38), [(.56, .79, .42), (.61, .83, .46), (.65, .86, .49)], 1)
blades, = stamps(N, [lambda k: [petal(q, 1, .10) for q in (-.5, 0, .45)]], 170, (12, 22), 3); c = cut(c, blades, (.42, .68, .33), .12, (2, 3), 3, .02)
fl, ce = stamps(N, [lambda k: FLOWER, lambda k: [circ(0, 0, .30)]], 46, (9, 15), 4); pick = noise(N, N, 14, 14, 1)[..., None]; c = cut(c, fl, np.where(pick > .5, np.array((1, .72, .80)), np.array((1, .97, .90))), .25, (2, 3), 3, 0); c = cut(c, ce, (1, .80, .30), 0, (1, 1), 1, 0); save('LibMeadow0', c)
c = meadow('1', (.24, .56, .30), [(.28, .61, .32), (.33, .66, .34), (.38, .71, .35)], 2)
blades, = stamps(N, [lambda k: [petal(q, 1, .11) for q in (-.7, -.25, .2, .7)]], 300, (15, 28), 5); c = cut(c, blades, (.20, .50, .27), .14, (2, 3), 3, .03); cl_, = stamps(N, [lambda k: CLOVER], 60, (10, 16), 6); c = cut(c, cl_, (.52, .80, .38), .2, (2, 3), 3, .03); save('LibMeadow1', c)
c = meadow('2', (.78, .60, .30), [(.84, .66, .33), (.88, .71, .37), (.80, .60, .32)], 3)
blades, = stamps(N, [lambda k: [petal(q, 1, .09) for q in (-.5, 0, .5)]], 200, (13, 24), 7); c = cut(c, blades, (.68, .50, .24), .12, (2, 3), 3, .02)
for q, col in enumerate(((.93, .44, .16), (.84, .27, .14), (.98, .72, .22))): lf, = stamps(N, [lambda k: [maple()]], 26, (17, 27), 8 + q); c = cut(c, lf, col, .30, (3, 4), 4, .05)
save('LibMeadow2', c)
c = meadow('3', (.80, .87, .97), [(.86, .92, .99), (.91, .95, 1.0), (.95, .98, 1.0)], 4, .02); sp = stamps(N, [lambda k: [petal(q * PI / 3, 1, .10) for q in range(6)]], 60, (4, 8), 12)[0]; c = cut(c, sp, (1, 1, 1), .06, (1, 1), 2, 0); save('LibMeadow3', c)

# ---------------------------------------------------------------- papers that take the vertex tint
np.random.seed(20); N = 512
g = noise(N, N, 6, 3, 4); line = .5 + .5 * np.sin(np.linspace(0, 2 * PI * 9, N, endpoint=False)[:, None] + 3 * noise(N, N, 3, 3, 2)); save('LibStrata', (np.ones((N, N, 3)) * (.90 + .10 * poster(g, 4))[..., None] * (.965 + .035 * poster(line, 3))[..., None]) * fibre(N, N, .05))
save('LibPlaster', np.ones((N, N, 3)) * (.93 + .07 * poster(noise(N, N, 5, 5, 4), 5))[..., None] * fibre(N, N, .03))
im = np.ones((N, N, 3)) * (.86 + .14 * poster(noise(N, N, 9, 9, 4), 5))[..., None]; sp = noise(N, N, 120, 120, 1); im *= np.where(sp > .82, .90, 1)[..., None]; save('LibSlab', im * fibre(N, N, .04))
u = np.linspace(0, 1, N, endpoint=False)[None, :]; v = np.linspace(0, 1, N, endpoint=False)[:, None]
s_ = (u * 4) % 1; rd = np.sqrt(np.clip(1 - ((s_ - .5) / .36) ** 2, 0, 1)); body = np.where(np.abs(s_ - .5) < .36, .62 + .48 * rd, .46); lap = (v * 4) % 1; body = body * (.80 + .22 * lap); body = np.where((lap < .07), body * .62, body); hi = np.clip(1 - np.abs(s_ - .40) / .06, 0, 1) * (np.abs(s_ - .5) < .36) * .16
save('LibRoofTile', np.dstack([np.clip(body + hi, 0, 1.0)] * 3) * (.92 + .10 * noise(N, N, 8, 8, 3))[..., None])
g = noise(N, N, 3, 26, 4); save('LibBark', np.ones((N, N, 3)) * (.70 + .34 * poster(g, 5))[..., None] * fibre(N, N, .05))
im = Image.new('RGB', (N * 2, N * 2), (54, 96, 104)); d = ImageDraw.Draw(im); r = random.Random(3)
for i in range(520):
    x, y, a = r.random() * N * 2, r.random() * N * 2, r.uniform(16, 44); c = r.choice(((92, 132, 128), (120, 150, 138), (76, 116, 122), (150, 164, 142)))
    for tx in (-N * 2, 0, N * 2):
        for ty in (-N * 2, 0, N * 2): d.ellipse((x + tx - a, y + ty - a * .8 + 5, x + tx + a, y + ty + a * .8 + 5), fill=(40, 74, 84)); d.ellipse((x + tx - a, y + ty - a * .8, x + tx + a, y + ty + a * .8), fill=c)
save('LibPondBed', arr(im.resize((N, N), Image.LANCZOS)) * fibre(N, N, .04))
save('LibSnow', mix((.86, .91, .99), (1, 1, 1), poster(noise(N, N, 6, 6, 4), 5)))
t = (v * 24 + u * 1) % 1; save('LibVine', mix((.30, .58, .28), (.48, .76, .36), poster(np.clip(np.abs(t - .5) * 2 * np.ones((N, N)), 0, 1), 3)) * fibre(N, N, .05))
c = np.ones((N, N, 3)) * (.90 + .10 * poster(noise(N, N, 5, 8, 4), 4))[..., None]; save('LibHill', c * fibre(N, N, .03))

# ---------------------------------------------------------------- lotus leaf, seen from above; pale so the season colours it
N = 1024; yy, xx = np.mgrid[-1:1:N * 1j, -1:1:N * 1j]; rr = np.sqrt(xx ** 2 + yy ** 2); an = np.arctan2(yy, xx)
c = np.ones((N, N, 3)) * (.74 + .16 * np.clip(rr, 0, 1))[..., None]; ribs = 18; q = np.abs(((an / (2 * PI) * ribs) % 1) - .5) * 2; w = (.055 * (1 - rr * .62) + .012) / np.clip(rr, .05, 1)
c = cut(c, step(q, .5, .02) * (rr > .1), (.86, .86, .86), .16, (3, 3), 5, .02) * .5 + c * .5
rib = np.clip((w - (1 - q)) / .02 + .5, 0, 1) * (rr < .97); c = c * (1 - rib[..., None]) + np.array((1.0, 1.0, .94)) * rib[..., None]
for k in range(1, 6): ring = np.clip(1 - np.abs(rr - (k / 6 + .035 * np.cos(an * ribs))) / .008, 0, 1) * .5; c = c * (1 - ring[..., None]) + np.array((.96, .98, .88)) * ring[..., None]
hub = np.clip((.085 - rr) / .01, 0, 1); c = c * (1 - hub[..., None]) + np.array((1, 1, .92)) * hub[..., None]; c = np.where((rr > .955)[..., None], np.array((1, 1, .95)), c); save('LibLotus', c * fibre(N, N, .03))

# ---------------------------------------------------------------- picture tools for signs and icons
K = 2
def canvas(w, h, bg=None): im = Image.new('RGBA', (w * K, h * K), bg or (0, 0, 0, 0)); return im, ImageDraw.Draw(im)
def P(d, p, c, x=0, y=0, s=1, a=0): d.polygon([((x + s * (u * math.cos(a) - v * math.sin(a))) * K, (y + s * (u * math.sin(a) + v * math.cos(a))) * K) for u, v in p], fill=c)
def sakura(d, x, y, s, c, core=(255, 214, 90), notch=None, dark=(224, 110, 140)):
    for i in range(5):
        a = i * 2 * PI / 5 - PI / 2; p = [(.08, 0), (.30, -.24), (.66, -.34), (.95, -.18), (.84, 0), (.95, .18), (.66, .34), (.30, .24)]; P(d, p, c, x, y, s, a)
        if core: P(d, [(.20, -.03), (.52, 0), (.20, .03)], dark, x, y, s, a)
    if core: P(d, circ(0, 0, .16), core, x, y, s)
def lotus(d, x, y, s, c, c2, core=None):
    for a, L in ((-1.05, .92), (1.05, .92), (-.62, 1.0), (.62, 1.0)): P(d, petal(a - PI / 2, L, .26), c2, x, y + s * .42, s)
    for a, L in ((-.30, 1.05), (.30, 1.05), (0, 1.12)): P(d, petal(a - PI / 2, L, .27), c, x, y + s * .42, s)
def leaf(d, x, y, s, c, vein=None, a=-PI / 2):
    P(d, maple(), c, x, y + s * .15, s * .95, a); P(d, [(0, -.045), (-.62, -.02), (-.62, .02), (0, .045)], c, x, y + s * .15, s * .95, a)
    if vein:
        for b, L in ((-1.95, .45), (-1.0, .70), (0, .78), (1.0, .70), (1.95, .45)): P(d, [(0, -.025), (L, 0), (0, .025)], vein, x, y + s * .15, s * .95, a + b)
def flake(d, x, y, s, c):
    for i in range(6):
        a = i * PI / 3 + PI / 6; P(d, [(-.05, -.065), (.95, -.065), (.95, .065), (-.05, .065)], c, x, y, s, a)
        for u, L in ((.42, .30), (.68, .24)):
            for q in (-1, 1): ca, sa = math.cos(q * .95), math.sin(q * .95); P(d, [(u - .05 * sa * q, 0), (u + L * ca, L * sa), (u + L * ca + .10, L * sa - .02 * q), (u + .12, 0)], c, x, y, s, a)
    P(d, circ(0, 0, .17, 6), c, x, y, s)
def out(im, name, w, h): im.resize((w, h), Image.LANCZOS).save('tex/' + name + '.png')

SC = [((255, 186, 204), (255, 148, 176), (190, 60, 98)), ((160, 222, 150), (96, 188, 120), (24, 104, 70)), ((255, 200, 104), (244, 146, 60), (152, 62, 18)), ((206, 232, 255), (146, 196, 246), (34, 84, 150))]
ART = [lambda d, x, y, s: sakura(d, x, y, s, (255, 250, 250)), lambda d, x, y, s: lotus(d, x, y, s, (255, 250, 250), (255, 214, 226)), lambda d, x, y, s: leaf(d, x, y, s, (206, 62, 32), (250, 170, 90)), lambda d, x, y, s: flake(d, x, y, s, (255, 255, 255))]
# the dial: spring on top, then clockwise. every picture and letter keeps its foot toward the hub, so whatever is under the pointer reads upright
W = 1024; im, d = canvas(W, W, (250, 236, 208, 255)); C0 = W / 2
for k in range(4):
    a0 = -PI / 2 + k * PI / 2; wedge = lambda r0, r1, m=.018: [(r1 * math.cos(a0 + t), r1 * math.sin(a0 + t)) for t in np.linspace(-PI / 4 + m, PI / 4 - m, 40)] + [(r0 * math.cos(a0 + t), r0 * math.sin(a0 + t)) for t in np.linspace(PI / 4 - m * 2.5, -PI / 4 + m * 2.5, 30)]
    P(d, wedge(88, 492), SC[k][1], C0, C0); P(d, wedge(98, 482, .028), SC[k][0], C0, C0)
    q, e = canvas(480, 480); ART[k](e, 240, 128, 92); f = KAI(178 * K); e.text((240 * K, 330 * K), '春夏秋冬'[k], font=f, fill=SC[k][2] + (255,), anchor='mm', stroke_width=5, stroke_fill=SC[k][2] + (255,)); q = q.rotate(-90 * k, resample=Image.BICUBIC); x, y = C0 + 262 * math.cos(a0) - 240, C0 + 262 * math.sin(a0) - 240; im.paste(q, (int(x * K), int(y * K)), q)
P(d, circ(0, 0, 84, 60), (196, 132, 62), C0, C0); P(d, circ(0, 0, 70, 60), (255, 216, 130), C0, C0)
for k in range(60): a = k * PI / 30; d.line(((C0 + 494 * math.cos(a)) * K, (C0 + 494 * math.sin(a)) * K, (C0 + (506 if k % 5 else 510) * math.cos(a)) * K, (C0 + (506 if k % 5 else 510) * math.sin(a)) * K), fill=(150, 104, 62), width=(3 if k % 5 else 7) * K)
c = arr(im.resize((W, W), Image.LANCZOS)) * fibre(W, W, .025); save('LibDialFace', c)

# stamen, lantern and pressed flower for the HUD
w_ = (255, 255, 255, 255)
im, d = canvas(256, 256)
for q, h in ((-.62, .60), (-.32, .86), (0, 1.0), (.32, .86), (.62, .60)): d.line((128 * K, 226 * K, (128 + 100 * q) * K, (212 - 150 * h) * K), fill=w_, width=11 * K); P(d, circ(0, 0, 21, 24, 1, 1.25), w_, 128 + 100 * q, 208 - 150 * h)
P(d, [(-34, 0), (0, -30), (34, 0), (0, 26)], w_, 128, 214); out(im, 'LibStamen', 128, 128)
im, d = canvas(256, 256); d.arc((94 * K, 16 * K, 162 * K, 84 * K), 180, 360, fill=w_, width=11 * K); P(d, [(-20, -92), (20, -92), (88, -40), (-88, -40)], w_, 128, 134)
P(d, [(-58, -30), (58, -30), (50, 62), (-50, 62)], w_, 128, 134); P(d, [(-40, -18), (40, -18), (35, 50), (-35, 50)], (255, 255, 255, 70), 128, 134); P(d, [(-70, 70), (70, 70), (60, 90), (-60, 90)], w_, 128, 134)
q_, e_ = canvas(256, 256); sakura(e_, 128, 150, 30, w_, None); im.alpha_composite(q_); out(im, 'LibLantern', 128, 128)
im, d = canvas(256, 256); d.ellipse((14 * K, 14 * K, 242 * K, 242 * K), outline=w_, width=16 * K); sakura(d, 128, 132, 78, w_, None); out(im, 'LibPressed', 128, 128)

# HUD icons, white so the canvas can tint them
for k in range(4):
    im, d = canvas(256, 256); w = (255, 255, 255, 255)
    if k == 0: sakura(d, 128, 132, 116, w, None)
    if k == 1: lotus(d, 128, 142, 104, w, (214, 214, 214, 255))
    if k == 2: leaf(d, 128, 128, 116, w)
    if k == 3: flake(d, 128, 128, 116, w)
    out(im, f'LibSeason{k}', 256, 256)
im, d = canvas(256, 256); [P(d, circ(128 + x, 146 + y, 34, 24), (255, 255, 255, 255)) for x, y in ((-62, -4), (62, -4), (-26, -58), (26, -58))]; P(d, circ(128, 168, 52, 30, 1.1, .92), (255, 255, 255, 255)); out(im, 'LibPawIcon', 256, 256)

# ---------------------------------------------------------------- the folding screen: winter, summer, spring
W, H = 1536, 1024; im, d = canvas(W, H, (246, 232, 200, 255)); pw = 512
def walker(x, y, s=1.0): P(d, circ(0, 0, 21, 20), (150, 92, 56), x, y - 62 * s, s); P(d, circ(-16, -14, 9, 12), (150, 92, 56), x, y - 62 * s, s); P(d, circ(16, -14, 9, 12), (150, 92, 56), x, y - 62 * s, s); P(d, [(-20, -44), (20, -44), (26, 0), (-26, 0)], (58, 104, 178), x, y, s)
def tower(x, y, snow=False):
    P(d, [(-96, 0), (96, 0), (82, -26), (-82, -26)], (196, 190, 182), x, y)
    for q in (-72, -26, 26, 72): P(d, [(q - 7, -24), (q + 7, -24), (q + 7, -232), (q - 7, -232)], (168, 62, 46), x, y)
    for y0, w, h in ((-228, 172, 74), (-392, 118, 82)):
        P(d, [(-w, y0 - 14), (-w * .86, y0), (w * .86, y0), (w, y0 - 14), (w * .42, y0 - h), (-w * .42, y0 - h)], (50, 78, 134), x, y); P(d, [(-w, y0 - 14), (-w * .86, y0), (w * .86, y0), (w, y0 - 14), (w * .84, y0 - 12), (-w * .84, y0 - 12)], (246, 190, 82), x, y)
        if snow: P(d, [(-w * .9, y0 - 22), (w * .9, y0 - 22), (w * .42, y0 - h - 8), (-w * .42, y0 - h - 8)], (250, 252, 255), x, y)
    P(d, [(-66, -300), (66, -300), (66, -392), (-66, -392)], (240, 220, 186), x, y); P(d, circ(0, -494, 15), (246, 190, 82), x, y)
BGS = [((206, 226, 244), (238, 246, 255), (166, 206, 238)), ((178, 224, 208), (232, 248, 226), (70, 160, 168)), ((252, 214, 222), (255, 240, 236), (120, 196, 204))]
for k in range(3):
    x0 = k * pw; sky, hill, wat = BGS[k]; d.rectangle(((x0 + 22) * K, 22 * K, (x0 + pw - 22) * K, (H - 22) * K), fill=sky); P(d, [(22, 690), (120, 600), (230, 650), (350, 570), (490, 640), (490, 800), (22, 800)], hill, x0, 0); d.rectangle(((x0 + 22) * K, 790 * K, (x0 + pw - 22) * K, (H - 22) * K), fill=wat)
    tower(x0 + 338, 800, k == 0); ly = 806 if k == 0 else 566; lx = x0 + 128
    if k: P(d, [(-8, 0), (8, 0), (12, 806 - ly), (-12, 806 - ly)], (82, 148, 78), lx, ly)
    P(d, circ(0, 0, 78, 30, 1, .20), (70, 156, 84) if k else (112, 168, 140), lx, ly); P(d, circ(0, -5, 70, 30, 1, .17), (112, 196, 104) if k else (170, 212, 186), lx, ly - 2)
    if k == 0:
        walker(lx, ly - 4)
        for i in range(8): x, y = x0 + 60 + (i * 97) % 400, 110 + (i * 61) % 330; flake(d, x, y, 15, (255, 255, 255))
        for a in ((40, 880, 160, 846), (220, 940, 420, 890), (90, 970, 210, 920)): d.line([((x0 + a[0]) * K, a[1] * K), ((x0 + a[2]) * K, a[3] * K)], fill=(236, 248, 255), width=7 * K)
    if k == 1:
        walker(lx, ly - 4); [P(d, [(-26, 18), (0, -16), (26, 18), (12, 18), (0, 3), (-12, 18)], (255, 255, 255), lx - 58 * 0, 640 + q * 48) for q in range(3)]; P(d, circ(0, 0, 46, 40), (255, 214, 96), x0 + 92, 118)
        for i in range(3): d.arc(((x0 + 60 + i * 140) * K, (870 + i * 20) * K, (x0 + 160 + i * 140) * K, (900 + i * 20) * K), 200, 340, fill=(206, 240, 236), width=6 * K)
    if k == 2:
        pts = [(x0 + 236, 536), (x0 + 256, 500), (x0 + 236, 466), (x0 + 270, 432), (x0 + 252, 404), (x0 + 292, 376)]; d.line([(a * K, b * K) for a, b in pts], fill=(70, 146, 72), width=13 * K, joint='curve')
        for a, b in pts[1:]: P(d, petal(PI + .2, 40, 13), (116, 192, 94), a, b); sakura(d, a + 6, b - 5, 15, (255, 140, 172), (255, 220, 110))
        walker(x0 + 312, 350, .92); sakura(d, x0 + 338, 232, 44, (120, 206, 130), (255, 230, 120), dark=(60, 150, 90)); [sakura(d, x0 + 60 + (i * 83) % 380, 90 + (i * 47) % 130, 13, (255, 168, 190), None) for i in range(6)]
    f = KAI(92 * K); d.text(((x0 + pw / 2) * K, 924 * K), '冬夏春'[k], font=f, fill=(74, 48, 44, 255), anchor='mm', stroke_width=4, stroke_fill=(74, 48, 44, 255))
c = arr(im.resize((W, H), Image.LANCZOS)) * fibre(H, W, .03); save('LibScreen', c)

# plaque, louvre
W, H = 768, 224; im, d = canvas(W, H, (28, 92, 74, 255)); d.rounded_rectangle((12 * K, 12 * K, (W - 12) * K, (H - 12) * K), 14 * K, outline=(246, 196, 92, 255), width=7 * K); f = KAI(168 * K); [d.text((x * K, 112 * K), t_, font=f, fill=(255, 224, 140, 255), anchor='mm', stroke_width=3, stroke_fill=(255, 224, 140, 255)) for x, t_ in ((236, '明'), (532, '園'))]; save('LibPlaque', arr(im.resize((W, H), Image.LANCZOS)))
W, H = 512, 380; im, d = canvas(W, H, (52, 84, 82, 255)); d.rectangle((0, 0, W * K, H * .5 * K), fill=(64, 104, 96, 255)); L_ = (250, 246, 234, 255)
for i in range(-1, 6):
    for j in range(-1, 5):
        x, y = i * 102 + (51 if j % 2 else 0), j * 95; d.ellipse(((x - 50) * K, (y - 50) * K, (x + 50) * K, (y + 50) * K), outline=L_, width=9 * K); P(d, [(-20, 0), (0, -20), (20, 0), (0, 20)], L_, x, y)
save('LibLouver', arr(im.resize((W, H), Image.LANCZOS)))

# ---------------------------------------------------------------- masks: R crescent ripples, G light net, B frost feathers
N = 1024; S = 2; im = Image.new('L', (N * S, N * S)); d = ImageDraw.Draw(im); r = random.Random(8)
for i in range(74):
    x, y, L = r.random() * N, r.random() * N, r.uniform(34, 92); h = L * .16; n = 18; up = [(-L + 2 * L * t / n, -h * math.sin(PI * t / n)) for t in range(n + 1)]; lo = [(a, b + 9 * math.sin(PI * t / n) * r.uniform(.8, 1)) for t, (a, b) in enumerate(up)]
    for tx in (-N, 0, N):
        for ty in (-N, 0, N): d.polygon([((x + a + tx) * S, (y + b + ty) * S) for a, b in up + lo[::-1]], fill=255)
rip = np.asarray(im.resize((N, N), Image.LANCZOS)) / 255.
def cells(n, k, seed, warp=0):
    r = np.random.default_rng(seed); p = r.random((k, 2)) * n; yy, xx = np.mgrid[0:n, 0:n].astype('f'); d1 = np.full((n, n), 1e9, 'f'); d2 = d1.copy()
    if warp: xx = xx + warp * (noise(n, n, 5, 5, 3) - .5); yy = yy + warp * (noise(n, n, 5, 5, 3) - .5)
    for a, b in p:
        dx = np.abs(xx - a) % n; dy = np.abs(yy - b) % n; q = np.minimum(dx, n - dx) ** 2 + np.minimum(dy, n - dy) ** 2; m = q < d1; d2 = np.where(m, d1, np.minimum(d2, q)); d1 = np.where(m, q, d1)
    return np.sqrt(d1), np.sqrt(d2)
a, b = cells(512, 60, 5, 60); net = np.clip(1 - (b - a) / 13, 0, 1) ** 1.5; net = np.asarray(Image.fromarray((net * 255).astype('uint8')).resize((N, N), Image.BICUBIC)) / 255.
fr = poster(noise(N, N, 5, 40, 4), 5) * .5 + poster(noise(N, N, 40, 5, 4), 5) * .5; save('LibPondMarks', np.dstack([rip, net, np.clip((fr - .3) * 2, 0, 1)]))

# three sheets of cut paper clouds, each with a scalloped top and a soft flat foot; tiles sideways
W, H = 2048, 512; ch = []
for q in range(3):
    im = Image.new('L', (W * 2, H * 2)); d = ImageDraw.Draw(im); r = random.Random(30 + q)
    for i in range((9, 7, 6)[q]):
        cx, base, w = r.random() * W, r.uniform(.30, .80) * H, r.uniform(130, 300) * (1, 1.2, 1.4)[q]; n = int(w / 26); t = Image.new('L', im.size); e = ImageDraw.Draw(t)
        for j in range(n):
            u = (j + .5) / n; R = (26 + 62 * math.sin(PI * u) ** 1.2) * r.uniform(.8, 1.15) * w / 230; x = cx - w + 2 * w * u; y = base - R * .35
            for tx in (-W, 0, W): e.ellipse(((x + tx - R) * 2, (y - R) * 2, (x + tx + R) * 2, (y + R) * 2), fill=255)
        for tx in (-W, 0, W): e.rounded_rectangle(((cx + tx - w * 1.12) * 2, (base - 16) * 2, (cx + tx + w * 1.12) * 2, (base + 15) * 2), 30, fill=255)
        e.rectangle((0, (base + 15) * 2, W * 2, H * 2), fill=0); im = Image.fromarray(np.maximum(np.asarray(im), np.asarray(t))); d = ImageDraw.Draw(im)
    ch.append(np.asarray(im.resize((W, H), Image.LANCZOS)) / 255.)
save('LibCloudCut', np.dstack(ch))

# falling bits: petal, maple leaf, flake, soft streak of wind
def bit(name, f, n=128): im, d = canvas(n, n, (0, 0, 0, 255)); f(d); a = np.asarray(im.resize((n, n), Image.LANCZOS).convert('L')) / 255.; save(name, np.dstack([a] * 3), a)
bit('LibBitPetal', lambda d: P(d, [(.0, .9), (-.42, .45), (-.55, -.10), (-.34, -.70), (0, -.42), (.34, -.70), (.55, -.10), (.42, .45)], (255, 255, 255, 255), 64, 64, 58)); bit('LibBitLeaf', lambda d: leaf(d, 64, 64, 58, (255, 255, 255, 255))); bit('LibBitFlake', lambda d: flake(d, 64, 64, 58, (255, 255, 255, 255)))
N = 256; y = np.linspace(-1, 1, 64)[:, None]; x = np.linspace(0, 1, N)[None, :]; a = np.clip(1 - np.abs(y) * (1.2 + 2 * (1 - np.sin(PI * x))), 0, 1) ** 2 * np.sin(PI * x) ** .8; save('LibBitWind', np.dstack([a] * 3), a)
print('garden textures done')
