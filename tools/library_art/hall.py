import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
random.seed(42)
X = 6.0; Z = 15.0; H = 6.2; D = .52; S = (-1, 1)
WALL = (.62, .80, .98); WIN = (3.2, 7.5, 11.8); ww = .95; sill = 1.25; spring = 3.75; TH = .55

# ---------- shell ----------
m = Mesh('Shell'); m.grid((-X, 0, 0), (2 * X, 0, 0), (0, Z, 0), 40, 50, 'Floor', (.62, .50, .60), (2 * X * .42, Z * .42))


def panelwall(o, u, length, n, holes=(), doors=()):
    u, n, o = Vector(u), Vector(n), Vector(o); up = Vector((0, 0, 1)); a = 0
    for h0, h1 in list(holes) + [(length, length)]:
        if h0 > a:
            st, ed = (o + u * a, u * (h0 - a)) if u.cross(up).dot(n) > 0 else (o + u * h0, u * (a - h0))
            m.grid(st + up * 1.05, ed, up * (H - 1.05), max(1, int((h0 - a) / .35)), 15, 'Wall', WALL, ((h0 - a) * .62, (H - 1.05) * .62), (a * .62, 0))
        a = h1
    m.xf.append(lambda p: o + u * p[0] + n * p[1] + up * p[2]); c = max(1, round(length)); w = length / c
    spans = []; a = 0  # the dado stops at doors and runs on under windows
    for h0, h1 in list(doors) + [(length, length)]:
        if h0 > a: k = max(1, round(h0 - a)); spans += [(a + (h0 - a) * (j + .5) / k, (h0 - a) / k) for j in range(k)]
        a = h1
    for x, w in spans if doors else [((i + .5) * w, w) for i in range(c)]:
        m.box((x, .02, .55), (w, .06, 1.06), col=(.22, .095, .12), bev=.004); m.box((x, .055, .58), (w - .2, .05, .62), col=(.34, .15, .15), bev=.02); m.box((x, .085, .58), (w - .42, .04, .40), col=(.25, .10, .13), bev=.016)
        m.box((x, .06, .07), (w + .002, .14, .14), col=(.14, .07, .10), bev=.04); m.box((x, .06, 1.09), (w + .002, .14, .07), col=(.46, .21, .16), bev=.03)
    for i in range(c):
        x = (i + .5) * length / c; w = length / c; m.box((x, .05, H - .95), (w + .002, .08, .05), 'Brass', GOLD, bev=.02)
        for q, (d, t) in enumerate(((.14, (.22, .10, .13)), (.26, (.36, .16, .15)), (.40, (.25, .11, .14)))): m.box((x, d / 2, H - .36 + q * .14), (w + .002, d, .15), col=t, bev=.04)
    m.xf.pop()


DOOR = 2.45  # the doors to the other rooms: height of the opening. their frames, leaves and signs are in wings.py


def lintel(o, u, n, h0, h1):
    u, n, o = Vector(u), Vector(n), Vector(o); up = Vector((0, 0, 1)); st, ed = (o + u * h0, u * (h1 - h0)) if u.cross(up).dot(n) > 0 else (o + u * h1, u * (h0 - h1))
    m.grid(st + up * DOOR, ed, up * (H - DOOR), 6, 12, 'Wall', WALL, ((h1 - h0) * .62, (H - DOOR) * .62), (h0 * .62, DOOR * .62)); m.xf.append(lambda p: o + u * p[0] + n * p[1] + up * p[2]); x, w = (h0 + h1) / 2, h1 - h0
    m.box((x, .05, H - .95), (w, .08, .05), 'Brass', GOLD, bev=.02)
    for q, (d, t) in enumerate(((.14, (.22, .10, .13)), (.26, (.36, .16, .15)), (.40, (.25, .11, .14)))): m.box((x, d / 2, H - .36 + q * .14), (w, d, .15), col=t, bev=.04)
    m.xf.pop()


for o, u, l, n, holes in (((-X, 0, 0), (0, 1, 0), Z, (1, 0, 0), [(3.6, 5.3)]), ((-X, 0, 0), (1, 0, 0), 2 * X, (0, 1, 0), [(4.9, 7.1)]), ((-X, Z, 0), (1, 0, 0), 2 * X, (0, -1, 0), [(1.25, 2.95), (8.7, 10.4)])):
    panelwall(o, u, l, n, holes, holes)
    for h in holes: lintel(o, u, n, *h)
panelwall((X, 0, 0), (0, 1, 0), Z, (-1, 0, 0), [(c - ww, c + ww) for c in WIN])
JAMB = (.40, .30, .42); FR = (.42, .19, .16)
for c in WIN:
    ys = [math.cos(PI - PI * i / 16) * ww for i in range(17)]; zt = [spring + math.sqrt(max(0, ww * ww - y * y)) * 1.12 for y in ys]
    for a, b, za, zb in zip(ys, ys[1:], zt, zt[1:]):
        m.add([(X, c + b, zb), (X, c + a, za), (X, c + a, H), (X, c + b, H)], [[0, 1, 2, 3]], [[(-(c + b) * .62, zb * .62), (-(c + a) * .62, za * .62), (-(c + a) * .62, H * .62), (-(c + b) * .62, H * .62)]], 'Wall', WALL)
        m.add([(X, c + a, za), (X, c + b, zb), (X + TH, c + b, zb), (X + TH, c + a, za)], [[0, 1, 2, 3]], [[(0, 0), (.1, 0), (.1, .3), (0, .3)]], 'Wood', JAMB)
    for q in S: m.add([(X, c + q * ww, 1.05), (X + TH, c + q * ww, 1.05), (X + TH, c + q * ww, spring), (X, c + q * ww, spring)], [[0, 1, 2, 3][::q]], [[(0, 0), (.3, 0), (.3, 1.5), (0, 1.5)]], 'Wood', JAMB)
    m.box((X + .18, c, sill - .10), (.8, 2 * ww + .35, .14), col=(.44, .28, .32), bev=.04); e = ww + .05
    path = [(X - .02, c - e, sill + (spring - sill) * k / 4) for k in range(5)] + [(X - .02, c - math.cos(PI * k / 14) * e, spring + math.sin(PI * k / 14) * (ww * 1.12 + .05)) for k in range(1, 14)] + [(X - .02, c + e, spring - (spring - sill) * k / 4) for k in range(5)]
    m.tube(path, .085, 'Wood', FR); m.ball((X - .08, c, spring + ww * 1.12 + .08), (.1, .16, .2), 'Brass', GOLD, 14); xm = X + .34
    for y in (-.32, .32): m.box((xm, c + y, (sill + spring + .85) / 2), (.06, .05, spring + .85 - sill), 'Plain', INK, .01)
    for z in (1.85, 2.5, 3.15, 3.75): m.box((xm, c, z), (.06, 2 * ww, .05), 'Plain', INK, .01)
    for k in range(5): a = PI * (k + .5) / 5; m.tube([(xm, c, spring), (xm, c + math.cos(a) * ww, spring + math.sin(a) * ww * 1.1)], .025, 'Plain', INK, 6)
    m.tube([(X - .2, c - 1.55, 4.95), (X - .2, c + 1.55, 4.95)], .04); L['shafts'].append(dict(x=X, y=sill, z=c))
    for q in S: m.ball((X - .2, c + q * 1.58, 4.95), .09, 'Brass', GOLD, 12)
    for z, h in ((.5, 1.35), (5.9, 1.9)): m.box((X + TH / 2 + .05, c, z), (TH - .08, 2 * ww, h), 'Plain', INK, .001)
for a, b in ((-3, WIN[0] - ww), (WIN[0] + ww, WIN[1] - ww), (WIN[1] + ww, WIN[2] - ww), (WIN[2] + ww, Z + 3)): m.box((X + TH / 2 + .05, (a + b) / 2, H / 2), (TH - .08, b - a, H + 1), 'Plain', INK, .001)
m.box((0, Z / 2, H + .3), (2 * X + 3, Z + 4, .2), 'Plain', INK, .001)
m.grid((-X, Z, H), (2 * X, 0, 0), (0, -Z, 0), 30, 36, 'Wood', (.17, .11, .20), (2.5, 6))
for y in (1.4, 4.4, 7.5, 10.6, 13.6):
    for k in range(8): m.box((-X + 2 * X * (k + .5) / 8, y, H - .16), (2 * X / 8 + .01, .30, .34), col=(.24, .11, .14), bev=.05)
for x in (-3, 0, 3):
    for k in range(10): m.box((x, Z * (k + .5) / 10, H - .10), (.20, Z / 10 + .01, .2), col=(.19, .09, .13), bev=.04)
m.build()

# ---------- cases ----------
m = Mesh('CasesLeft'); LX = -X + D / 2 + .10
for i, (z, w, h, r, t) in ((0, (1.75, 2.5, 4.5, 7, MAHO)), (2, (9.35, 2.3, 4.6, 7, TEAL)), (3, (11.75, 2.2, 2.4, 3, MAHO))):
    bookcase(m, (LX, z, 0), PI / 2, w, h, D, r, 10 + i, t, slots=3 if i < 3 else 1, crown=i < 3); solid(-X, z - w / 2 - .05, LX + D / 2 + .05, z + w / 2 + .05)
m.build()
m = Mesh('CasesRight')
for i, z in enumerate((5.35, 9.65)): bookcase(m, (X - D / 2 - .10, z, 0), -PI / 2, 1.75, 4.35, D, 6, 20 + i, (MAHO, PLUM)[i]); solid(X - D - .15, z - .95, X, z + .95)
m.build()
m = Mesh('CasesBack')
for i, x in enumerate((-3.4, 3.4)): bookcase(m, (x, D / 2 + .1, 0), PI, 2.3, 4.6, D, 7, 30 + i, (PLUM, MAHO)[i], slots=1); solid(x - 1.2, 0, x + 1.2, D + .15)
bookcase(m, (3.15, 8.35, 0), -.10, 2.1, 2.75, .5, 4, 40, (.30, .12, .14)); solid(2.05, 7.95, 4.25, 8.8); m.build()

# ---------- furniture ----------
m = Mesh('Furniture')
m.grid((-1.15, 1.0, .012), (2.3, 0, 0), (0, 10.2, 0), 10, 60, 'Rug', (1, 1, 1), (1, 1), fn=lambda p, u, v: (p[0] + .03 * math.sin(v * 23), p[1], p[2] + .006 + .014 * max(0, math.sin(v * 31 + u * 2)) ** 6))
tx, ty = 2.35, 5.25
m.top((tx, ty), 1.25, .72, .80, .09, (.44, .18, .12)); m.top((tx, ty), 1.02, .52, .885, .012, (.07, .22, .17), 'Cloth'); m.top((tx, ty), 1.1, .58, .68, .12, (.30, .12, .10))
for q in S:
    for w in S: m.lathe((tx + q * .88, ty + w * .42, 0), [(0, 0), (.05, 0), (.085, .05), (.05, .12), (.045, .2), (.10, .38), (.11, .46), (.055, .56), (.08, .6), (.08, .7), (0, .7)], col=(.36, .14, .11), n=14)
solid(tx - 1.25, ty - .75, tx + 1.25, ty + .75)
m.lathe((tx + .15, ty + .12, .895), [(0, 0), (.13, 0), (.14, .025), (.05, .05), (.022, .08), (.02, .36), (0, .36)], 'Brass', GOLD, 16)
m.ball((tx + .15, ty + .12, 1.22), (.27, .13, .13), 'Glow', (.10, .62, .34), 20, bot=0); L['points'].append(dict(x=tx + .15, y=1.2, z=ty + .12))
pile(m, tx - .72, ty + .12, .895, 6, 3, 1.05); pile(m, tx + .85, ty - .05, .895, 3, 9)
for q in (0, 1): m.grid((tx - .46 + q * .24, ty - .48, 0), (.24, 0, 0), (0, .34, 0), 8, 1, 'Plain', (.92, .82, .62), fn=lambda p, u, v, q=q: (p[0], p[1], .905 + .035 * math.sin((u if q else 1 - u) * PI * .9 + .25)))


def chair(x, y, a, tint=(.34, .14, .12)):
    m.xf.append(place((x, y, 0), a)); red = (.42, .06, .14)
    for q in S:
        m.lathe((q * .21, -.2, 0), [(0, 0), (.03, 0), (.04, .06), (.03, .2), (.045, .36), (.035, .46), (0, .46)], col=tint, n=10)
        m.tube([(q * .22, .24, 0), (q * .21, .2, .25), (q * .21, .2, .5), (q * .24, .26, .9), (q * .27, .33, 1.28)], [.028, .03, .034, .03, .024], 'Wood', tint); m.ball((q * .272, .335, 1.32), .05, 'Brass', GOLD, 10)
    m.top((0, 0), .29, .27, .46, .05, tint); m.top((0, -.01), .25, .23, .50, .07, red, 'Cloth')
    p = [(-.2, .72), (.2, .72)] + [(.23 * math.cos(t), 1.05 + .28 * math.sin(t)) for t in np.linspace(0, PI, 11)]
    m.xf.append(lambda q: (q[0], q[1] + .24 + (q[2] - .72) * .16, q[2])); m.slab(p, -.03, .03, col=tint); m.slab([(x * .72, .8 + (z - .72) * .78) for x, z in p], -.055, -.02, 'Cloth', red, bev=.03); del m.xf[-2:]
    solid(x - .28, y - .28, x + .28, y + .28)


chair(tx - .45, ty - 1.02, PI + .25); chair(tx + .6, ty + 1.05, -.2); chair(-3.2, 8.75, 2.3)
for i, (x, y, n, k) in enumerate(((-4.35, 3.15, 11, 1.15), (-1.95, 9.15, 7, 1.15), (4.6, 3.3, 9, 1.2), (1.75, 2.2, 5, 1.1), (4.75, 11.5, 13, 1.15), (-4.6, 10.3, 5, 1.2), (1.9, 12.6, 8, 1.1))): pile(m, x, y, 0, n, 50 + i, k); solid(x - .24, y - .24, x + .24, y + .24)
# globe
gx, gy = 4.35, 6.95; G = Vector((gx, gy, 1.02))
m.lathe((gx, gy, 0), [(0, 0), (.30, 0), (.32, .05), (.12, .12), (.05, .2), (.07, .42), (.04, .5), (.05, .6), (0, .6)], n=18); m.ball(G, .36, 'Shiny', (.16, .34, .42), 28); solid(gx - .36, gy - .36, gx + .36, gy + .36)
m.tube([G + Vector((.42 * math.sin(t), 0, -.42 * math.cos(t))) for t in np.linspace(-.15, PI + .15, 18)], .022); m.tube([G + Vector((.40 * math.cos(t), .40 * math.sin(t), 0)) for t in np.linspace(0, 2 * PI, 28)], .02, 'Wood', MAHO, 8)
for a, b, r in ((.4, .3, .2), (1.9, -.2, .16), (-1.2, .5, .15), (2.9, .35, .2), (-2.2, -.45, .12)):
    d = Vector((math.cos(a) * math.cos(b), math.sin(a) * math.cos(b), math.sin(b))); m.ball(G + d * .325, (r, r * .7, .045), 'Shiny', (.62, .48, .22), 12, rot=Vector((0, 0, 1)).rotation_difference(d).to_euler())
# grandfather clock
cx, cy = 5.35, Z - .35; RED = (.28, .10, .10)
m.box((cx, cy, .16), (.72, .46, .32), bev=.04); m.box((cx, cy, 1.25), (.50, .36, 1.9), col=RED, bev=.03); m.box((cx, cy - .17, 1.3), (.34, .06, 1.45), 'Plain', INK, .03); m.box((cx, cy, 2.5), (.66, .42, .66), bev=.05)
m.slab([(cx + .36 * math.cos(t), 2.80 + .30 * math.sin(t)) for t in np.linspace(0, PI, 14)], cy - .22, cy + .2, col=RED); m.ball((cx, cy, 3.16), .07, 'Brass', GOLD, 12)
m.lathe((cx, cy - .20, 2.5), [(.26, 0), (.27, .03), (.22, .045), (0, .04)], 'Brass', GOLD, 24, axis=(0, -1, 0)); m.lathe((cx, cy - .245, 2.5), [(.215, 0), (0, .004)], 'Plain', CREAM, 24, axis=(0, -1, 0))
for a in range(12): m.box((cx + .175 * math.sin(a * PI / 6), cy - .252, 2.5 + .175 * math.cos(a * PI / 6)), (.014, .008, .04), 'Plain', INK, .001, rot=(0, a * PI / 6, 0))
m.box((cx - .03, cy - .258, 2.555), (.022, .008, .14), 'Plain', INK, .001, rot=(0, -.5, 0)); m.box((cx + .05, cy - .262, 2.53), (.016, .008, .17), 'Plain', INK, .001, rot=(0, 1.0, 0)); solid(cx - .4, cy - .3, X, Z)
# librarian's high desk with return slots
oy = 12.95
m.box((0, oy + .15, .09), (2.5, 1.5, .18), col=(.15, .07, .10), bev=.05); m.box((0, oy + .15, .22), (2.3, 1.3, .10), col=(.42, .18, .14), bev=.04)
for k in range(5): m.box((0, oy + .15, .36 + k * .24), (2.04 - .05 * math.sin(k / 4 * PI), 1.02, .245), col=(.30, .115, .115), bev=.006)
for x in (-.66, 0, .66): m.box((x, oy - .375, .80), (.56, .05, .78), col=(.42, .17, .14), bev=.02); m.box((x, oy - .41, .80), (.40, .04, .60), col=(.22, .085, .10), bev=.016)
for x in (-1.0, -.33, .33, 1.0): m.lathe((x, oy - .40, .27), [(0, 0), (.075, 0), (.08, .05), (.05, .1), (.058, .3), (.045, .8), (.07, .9), (.08, .98), (0, 1.0)], col=(.48, .20, .15), n=12)
m.top((0, oy + .12), 1.18, .64, 1.30, .07, (.26, .10, .11)); m.top((0, oy + .12), 1.28, .72, 1.36, .10, (.50, .21, .15)); m.top((0, oy + .35), .62, .42, 1.46, .14, (.42, .06, .14), 'Cloth')
m.box((0, oy - .36, 1.475), (1.15, .30, .05), col=(.18, .07, .10), bev=.015)
for q in range(4): m.box((-.5 + q * .333, oy - .36, 1.53), (.04, .30, .12), 'Brass', GOLD, .012)
for q in S:
    bx, by = q * .98, oy + .2; m.lathe((bx, by, 1.46), [(0, 0), (.12, 0), (.13, .03), (.04, .07), (.03, .2), (.05, .24), (.025, .3), (.025, .5), (0, .5)], 'Brass', GOLD, 14)
    for d in (-1, 0, 1):
        z = 1.86 if d else 1.96
        if d: m.tube([(bx, by, 1.76), (bx + d * .08, by, 1.72), (bx + d * .17, by, 1.76), (bx + d * .18, by, 1.86)], .016)
        m.lathe((bx + d * .18, by, z), [(0, 0), (.055, .01), (.06, .03), (0, .03)], 'Brass', GOLD, 12); candle(m, bx + d * .18, by, z + .03, .20 + .04 * (d == 0), .028)
pile(m, -1.02, oy - .22, 1.46, 3, 77, .75); solid(-1.32, oy - .65, 1.32, Z)
# rolling ladder
PINE = (.60, .33, .16)
for q in S: m.tube([(-4.55, 9.35 + q * .24, .06), (-5.28, 9.35 + q * .20, 4.1)], .034, 'Wood', PINE); m.lathe((-4.55, 9.35 + q * .24, .07), [(0, -.03), (.07, -.03), (.07, .03), (0, .03)], 'Brass', GOLD, 14, axis=(0, 1, 0))
for k in range(11): t = (k + .7) / 11.4; m.tube([(-4.55 - .73 * t, 9.35 - .24 + .04 * t, .06 + 4.04 * t), (-4.55 - .73 * t, 9.35 + .24 - .04 * t, .06 + 4.04 * t)], .022, 'Wood', PINE, 8)
m.tube([(-5.2, 8.2, 4.1), (-5.2, 10.5, 4.1)], .022); solid(-5.4, 9.05, -4.4, 10.54)  # up to the pile beside it, no pocket to slip into
for x in (-1.75, 1.75):
    z = 14.9; m.lathe((x, z, 2.6), [(0, 0), (.12, 0), (.10, .04), (.03, .06), (0, .06)], 'Brass', GOLD, 14, axis=(0, -1, 0)); m.tube([(x, z - .05, 2.6), (x, z - .2, 2.52), (x, z - .28, 2.6), (x, z - .28, 2.7)], .018)
    m.lathe((x, z - .28, 2.7), [(0, 0), (.06, .01), (.07, .04), (0, .04)], 'Brass', GOLD, 12); candle(m, x, z - .28, 2.74, .2, .032)
m.build()

# ---------- balcony ----------
m = Mesh('Balcony'); bz = 2.6
for k in range(6): m.box((-X + .30 + k * .62, 13.55, bz - .07), (.615, 2.9, .12), col=(.40, .18, .14), bev=.015)
m.box((-4.1, 12.10, bz - .17), (3.8, .16, .26), bev=.05); m.box((-2.25, 13.5, bz - .17), (.16, 2.9, .26), bev=.05)
for x in (-2.35, -4.2):
    y = 12.2; m.lathe((x, y, 0), [(0, 0), (.17, 0), (.18, .1), (.12, .16), (.14, .3)] + [(.105 + .012 * math.sin(k * 1.2), .4 + k * .2) for k in range(9)] + [(.14, 2.16), (.11, 2.22), (.17, 2.34), (.18, 2.42), (0, 2.42)], col=(.42, .18, .14), n=18); solid(x - .18, y - .18, x + .18, y + .18)


def rail(a, b):
    a, b = Vector(a), Vector(b); n = max(2, int((b - a).length / .24)); up = Vector((0, 0, bz + .72))
    for k in range(n + 1): p = a.lerp(b, k / n); m.lathe((p[0], p[1], bz), [(0, 0), (.035, 0), (.04, .04), (.02, .1), (.05, .3), (.045, .38), (.02, .55), (.03, .68), (0, .68)], col=(.50, .22, .15), n=8)
    m.tube([a + up, a.lerp(b, .5) + up, b + up], .05, 'Wood', (.55, .25, .16))


rail((-5.9, 12.15, 0), (-4.15, 12.15, 0)); rail((-2.28, 12.15, 0), (-2.28, 14.9, 0))
for x in (-4.1, -2.28): m.box((x, 12.15, bz + .42), (.13, .13, .86), bev=.03); m.ball((x, 12.15, bz + .92), .09, 'Brass', GOLD, 12)
bookcase(m, (-4.75, Z - D / 2 - .1, bz), 0, 2.1, 2.9, D, 4, 60, PLUM, slots=0); pile(m, -5.55, 12.6, bz, 4, 61)
m.box((-3.0, 14.35, bz + .45), (.42, .36, .9), col=(.42, .17, .14), bev=.04); m.box((-3.0, 14.25, bz + .95), (.5, .42, .05), col=(.55, .24, .16), rot=(.35, 0, 0)); m.build()

# ---------- curtains, chandelier ----------
m = Mesh('Curtains')
for c in WIN:
    for q in S:
        def drape(p, u, v, q=q, c=c):
            if q < 0: u = 1 - u
            pin = .42 + (.58 * (v - .42) / .58 if v > .42 else .30 * (.42 - v) / .42)
            return (X - .23 - .07 * math.sin(u * PI * 7) * (.5 + .5 * pin), c + q * (1.52 - .78 * pin * u), .10 + 4.85 * v)
        m.grid((0, 0, 0), (1, 0, 0), (0, 0, 1), 42, 22, 'Cloth', (.30, .05, .16), (3, 2), fn=drape)
        m.tube([(X - .10, c + q * 1.56, 2.14), (X - .33, c + q * 1.40, 2.10), (X - .34, c + q * 1.22, 2.12), (X - .12, c + q * 1.14, 2.2)], .028)
m.build()
m = Mesh('Chandelier', (0, 6.6, H - .2)); z = 4.15; o = Vector((0, 6.6, z)); m.tube([(0, 6.6, H - .2), (0, 6.6, z + .45)], .018, 'Brass', (.5, .34, .16), 8)
m.lathe(o, [(0, -.28), (.04, -.22), (.02, -.16), (.10, -.06), (.13, .04), (.05, .16), (.03, .3), (.07, .42), (0, .5)], 'Brass', GOLD, 16)
for k in range(8):
    d = Vector((math.cos(k * PI / 4), math.sin(k * PI / 4), 0)); p = o + d * .78 + Vector((0, 0, .08)); m.tube([o + d * .08, o + d * .3 + Vector((0, 0, -.14)), o + d * .6 + Vector((0, 0, -.10)), p], .018)
    m.lathe(p, [(0, 0), (.06, .01), (.07, .04), (0, .04)], 'Brass', GOLD, 12); candle(m, p[0], p[1], p[2] + .04, .17, .027, False); L['points'].append(dict(x=p[0], y=p[2] + .27, z=p[1]))
m.build()

# ---------- secret portrait ----------
PZ = 6.95; w, h = .62, .80; m = Mesh('Portrait', (-X + .10, PZ - .72, 2.15))
m.add([(-X + .17, PZ - w, 2.15 - h), (-X + .17, PZ + w, 2.15 - h), (-X + .17, PZ + w, 2.15 + h), (-X + .17, PZ - w, 2.15 + h)], [[0, 1, 2, 3]], [[(0, 0), (1, 0), (1, 1), (0, 1)]], 'Portrait', (1, 1, 1))
m.box((-X + .12, PZ, 2.15), (.07, 2 * w, 2 * h), col=(.2, .1, .1), bev=.01); FRM = (.80, .46, .15)
for q in S:
    m.box((-X + .17, PZ + q * (w + .06), 2.15), (.14, .18, 2 * h + .28), 'Brass', FRM, .055); m.box((-X + .17, PZ, 2.15 + q * (h + .06)), (.14, 2 * w + .28, .18), 'Brass', FRM, .055)
    for r in S: m.ball((-X + .24, PZ + q * (w + .06), 2.15 + r * (h + .06)), (.07, .14, .14), 'Brass', GOLD, 14)
m.ball((-X + .25, PZ, 2.15 + h + .14), (.06, .22, .12), 'Brass', GOLD, 14); m.build()
m = Mesh('Alcove'); m.box((-X + .02, PZ, 2.15), (.03, 1.2, 1.55), 'Plain', (.02, .015, .04), .001); m.box((-X + .05, PZ, 1.5), (.06, .8, .06), col=(.45, .2, .15)); m.build()
for q in S:
    p = (-X + .185, PZ + q * .136, 2.30); e = Mesh('PortraitEye' + 'LR'[q > 0], p); e.ball(p, (.012, .052, .052), 'Glow', (1, .72, .2), 14); e.ball((p[0] + .010, p[1], p[2]), (.012, .024, .03), 'Plain', (.01, .01, .02), 12); e.build(False)

# ---------- movable things ----------
for name, col, design in (('BookMoon', (.10, .20, .52), 5), ('BookTide', (.05, .42, .42), 1), ('BookDawn', (.66, .16, .10), 3)):
    b = Mesh(name); b.xf.append(lambda p: (p[0], p[1] - .16, p[2] - .23)); book(b, 0, 0, 0, .13, .46, .34, col, design)
    for q in S:  # raised medallion and metal corners on both covers
        for z in (.05, .41):
            for y in (.06, .30): b.box((q * .062, y, z), (.02, .065, .065), 'Brass', GOLD, .008, rot=(PI / 4 * 0, 0, 0))
        c = Vector((q * .066, .18, .23)); up = Vector((0, 0, 1)); fw = Vector((0, 1, 0)); n_ = Vector((q, 0, 0))
        b.lathe(c, [(.112, -.004), (.116, .006), (.104, .010), (.098, .002)], 'Brass', GOLD, 28, axis=(q, 0, 0)); b.lathe(c, [(.10, .001), (0, .0015)], 'Plain', tuple(k * .35 for k in col), 28, axis=(q, 0, 0))
        on = lambda u, v, k=.008: c + fw * u + up * v + n_ * k
        if name == 'BookMoon': b.tube([on(.052 * math.cos(t) - .012, .062 * math.sin(t)) for t in np.linspace(.75, 2 * PI - .75, 18)], [.003 + .017 * math.sin(PI * i / 17) for i in range(18)], 'Brass', GOLD, 8); b.ball(on(.038, .012), .010, 'Brass', GOLD, 8)
        elif name == 'BookTide':
            for k in (-1, 0, 1): b.tube([on(u, k * .034 + .013 * math.sin(u * 62 + k)) for u in np.linspace(-.068, .068, 18)], .0065, 'Brass', GOLD, 8)
        else:
            b.ball(on(0, 0, .002), (.012, .034, .034), 'Brass', GOLD, 16)
            for k in range(8): a = k * PI / 4; b.tube([on(.046 * math.cos(a), .046 * math.sin(a)), on(.078 * math.cos(a), .078 * math.sin(a))], [.008, .002], 'Brass', GOLD, 8)
    b.build(False)
b = Mesh('Peeker'); book(b, 0, 0, 0, .195, .44, .30, (.8, .8, .8), 6); b.build(False)
e = Mesh('PeekEye'); e.ball((0, 0, 0), (.052, .02, .06), 'Shiny', (.97, .95, .86), 16); e.build(False)
e = Mesh('PeekPupil'); e.ball((0, 0, 0), (.022, .010, .030), 'Plain', (.02, .015, .04), 12); e.ball((.007, -.009, .011), (.007, .004, .008), 'Glow', (1, 1, 1), 8); e.build(False)
b = Mesh('PaperStep')
for k in range(5):
    a = k * .07; b.grid((-.62, -.52, -.03 + k * .012), (1.24, 0, 0), (0, 1.04, 0), 8, 6, 'Plain', (.86, .80, .68), fn=lambda p, u, v, a=a: (p[0] * math.cos(a) - p[1] * math.sin(a), p[0] * math.sin(a) + p[1] * math.cos(a), p[2] + .05 * (abs(u - .5) * 2) ** 4 + .04 * (abs(v - .5) * 2) ** 4))
b.build(False)
b = Mesh('PaperWad'); rn = random.Random(5); b.ball((0, 0, .09), (.13, .12, .10), 'Plain', (.80, .76, .66), 12, fn=lambda p: p * (.8 + .36 * rn.random())); o = b.build(False)
for p in o.data.polygons: p.use_smooth = False
b = Mesh('Pendulum', (cx, cy - .215, 2.05)); b.tube([b.p, (cx, cy - .215, 1.12)], .008); b.lathe((cx, cy - .22, 1.05), [(0, -.02), (.10, -.015), (.11, 0), (.10, .02), (0, .025)], 'Brass', GOLD, 20, axis=(0, -1, 0)); b.build(False)

# ---------- the librarian ----------
OW = (.36, .20, .31); OB = (.80, .62, .46); oz = 1.58; yy = oy + .35


def egg(p): k = 1 - .16 * p[2] - .10 * max(0, p[2]) ** 2; return (p[0] * k, p[1] * k, p[2])


o = Mesh('OwlBody', (0, yy, oz)); o.ball((0, yy, oz + .58), (.56, .48, .62), 'Plain', OW, 36, fn=egg); o.ball((0, yy - .10, oz + .54), (.45, .42, .53), 'Plain', OB, 32, fn=egg)
for r in range(5):  # chest feathers sit on the belly surface
    n = 5 + r % 2; t = (-.26 + r * .14) / .53; k_ = math.sqrt(1 - t * t) * egg((1, 0, t))[0]
    for k in range(n): a = (k - (n - 1) / 2) * .25; o.ball((math.sin(a) * .45 * k_, yy - .10 - math.cos(a) * .42 * k_, oz + .54 + t * .53), (.066, .024, .078), 'Plain', (.62, .40, .32) if (r + k) % 2 else (.70, .47, .36), 12, rot=(-t * .7, 0, a))
for q in S:
    for k in (-1, 0, 1): o.ball((q * .2 + k * .07, yy - .50, oz + .03), (.04, .10, .045), 'Plain', (.90, .52, .16), 12)
    o.ball((q * .12, yy - .50, oz + 1.02), (.12, .05, .08), 'Cloth', (.55, .07, .18), 14, rot=(0, q * .12, 0))
o.ball((0, yy - .53, oz + 1.02), .045, 'Brass', GOLD, 12); o.build(False)
hz = oz + 1.12; o = Mesh('OwlHead', (0, yy, hz)); o.ball((0, yy, hz + .30), (.60, .50, .45), 'Plain', OW, 36)
for q in S:
    o.ball((q * .245, yy - .36, hz + .30), (.29, .135, .29), 'Plain', (.88, .70, .50), 28, rot=(0, 0, q * .30)); o.ball((q * .245, yy - .415, hz + .30), (.225, .10, .225), 'Plain', (.95, .83, .62), 28, rot=(0, 0, q * .30))
    o.tube([(q * .245 + .235 * math.cos(t), yy - .53 + .05 * max(0, q * math.cos(t)), hz + .30 + .235 * math.sin(t)) for t in np.linspace(0, 2 * PI, 30)], .020, 'Brass', GOLD, 8, False)
    o.lathe((q * .40, yy - .02, hz + .58), [(.15, -.05), (.13, .08), (.08, .22), (.035, .34), (0, .40)], 'Plain', OW, 14, axis=(q * .55, -.08, 1)); o.lathe((q * .405, yy - .075, hz + .60), [(.10, -.02), (.085, .08), (.05, .2), (0, .31)], 'Plain', (.66, .40, .46), 12, axis=(q * .55, -.06, 1))
    o.tube([(q * .04, yy - .50, hz + .50), (q * .17, yy - .50, hz + .575), (q * .36, yy - .44, hz + .61), (q * .52, yy - .34, hz + .71)], [.03, .05, .045, .012], 'Plain', (.95, .88, .74))
o.lathe((0, yy - .46, hz + .20), [(.085, -.02), (.075, .06), (.04, .14), (0, .19)], 'Shiny', (.95, .50, .12), 16, axis=(0, -.8, -.75)); CAP = (.17, .10, .28)
o.lathe((0, yy + .02, hz + .60), [(.36, -.06), (.35, .08), (.32, .13), (0, .14)], 'Cloth', (.13, .08, .22), 24); o.box((0, yy + .02, hz + .765), (.92, .92, .045), 'Cloth', CAP, .018, rot=(.06, .07, .6)); o.ball((0, yy + .02, hz + .80), .035, 'Brass', GOLD, 10)
o.tube([(0, yy + .02, hz + .80), (.22, yy - .12, hz + .80), (.43, yy - .28, hz + .78), (.47, yy - .31, hz + .62)], .012); o.lathe((.47, yy - .31, hz + .48), [(0, 0), (.035, 0), (.025, .14), (0, .15)], 'Brass', GOLD, 10); o.build(False)
for q in S:
    n = 'LR'[q > 0]; p = (q * .235, yy - .435, hz + .30); e = Mesh('OwlEye' + n, p); e.ball(p, (.165, .10, .165), 'Glow', (1, .62, .10), 24); e.build(False)
    e = Mesh('OwlPupil' + n, p); e.ball((p[0], p[1] - .085, p[2]), (.075, .025, .085), 'Plain', (.015, .01, .03), 18); e.ball((p[0] + .03, p[1] - .108, p[2] + .035), (.02, .008, .024), 'Glow', (1, 1, .95), 10); e.build(False)
    e = Mesh('OwlLid' + n, p); e.ball(p, (.180, .118, .180), 'Plain', (.55, .31, .40), 24, bot=-.02); e.tube([(p[0] + .180 * math.cos(t), p[1] + .118 * math.sin(t), p[2]) for t in np.linspace(PI, 2 * PI, 16)], .011, 'Plain', (.22, .10, .2), 6); e.tube([(p[0] + .186 * math.cos(.75) * math.cos(t), p[1] + .123 * math.cos(.75) * math.sin(t), p[2] + .186 * math.sin(.75)) for t in np.linspace(PI + .35, 2 * PI - .35, 16)], .013, 'Plain', (.10, .035, .09), 8); e.build(False)
    e = Mesh('OwlWing' + n, (q * .47, yy - .02, oz + .92)); e.ball((q * .545, yy - .04, oz + .56), (.11, .30, .44), 'Plain', tuple(c * .82 for c in OW), 20, rot=(.12, q * -.12, 0))
    for k in range(4): e.ball((q * (.63 - .01 * k), yy - .14 + k * .10, oz + .34 - .02 * k), (.035, .085, .21), 'Plain', tuple(c * (.95 + .13 * (k % 2)) for c in OW), 12, rot=(.28 - .05 * k, q * -.08, 0))
    e.build(False)

# ---------- golden lantern in a gloved hand, forward = +y ----------
g = Mesh('Lantern'); F = (0, 1, 0)
g.lathe((0, 0, 0), [(0, -.05), (.035, -.05), (.055, -.035), (.058, -.01), (.05, 0), (.052, .10), (.066, .115), (.068, .135), (.056, .15), (.062, .17), (.094, .235), (.102, .25), (.098, .258), (.088, .25), (.05, .17), (0, .165)], 'Brass', GOLD, 28, axis=F)
for k in range(8): a = k * PI / 4 + .2; g.box((.053 * math.cos(a), .05, .053 * math.sin(a)), (.014, .078, .022), 'Glow', (1, .70, .26), .005)
g.lathe((0, .205, 0), [(.068, 0), (0, .028)], 'Glow', (1, .86, .5), 24, axis=F); g.lathe((0, .05, .055), [(0, 0), (.022, 0), (.018, .02), (.026, .03), (.012, .05), (0, .052)], 'Brass', GOLD, 14)
g.tube([(0, -.03, -.04), (0, -.045, -.09), (0, -.05, -.17), (0, -.055, -.235)], [.026, .026, .03, .033], 'Wood', (.40, .15, .12), 14); g.ball((0, -.056, -.245), .04, 'Brass', GOLD, 14)
g.tube([(0, 0, .056), (0, 0, .115), (0, .03, .14), (0, .09, .14), (0, .11, .115), (0, .11, .062)], .0085); g.build(False)
mb = bpy.data.metaballs.new('GloveMB'); mb.resolution = .0075; mb.render_resolution = .0075; mb.threshold = .35; mo = bpy.data.objects.new('GloveMB', mb); sc.collection.objects.link(mo)


def blob(p, r): e = mb.elements.new(); e.co = p; e.radius = r * 1.62


for t in np.linspace(0, 1, 5): blob((.045 + .005 * t, -.075 - .02 * t, -.10 - .085 * t), .040); blob((.030 - .052 * t, -.090 - .004 * t, -.070 + .02 * t), .0185)
for k in range(4):
    for t in np.linspace(0, 1, 7): a = -1.25 + t * 3.4; blob((.047 * math.cos(a), -.048 + .047 * math.sin(a), -.095 - k * .030), .0185 - .002 * t)
bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(mo.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(mo)
vs = [v.co.copy() for v in me.vertices]; fs = [list(p.vertices) for p in me.polygons]; print('GLOVE', len(vs)); g = Mesh('Glove')
g.add(vs, fs, [[(vs[i][0] * 4, vs[i][2] * 4) for i in q] for q in fs], 'Plain', (.93, .90, .86))
g.lathe((.052, -.105, -.195), [(.044, -.02), (.056, 0), (.058, .018), (.046, .032)], 'Plain', (.97, .95, .92), 20, axis=(.25, -.45, -.85)); g.tube([(.056, -.118, -.215), (.085, -.19, -.33), (.12, -.28, -.46)], [.046, .062, .075], 'Cloth', (.20, .10, .34), 18); g.build(False)

# ---------- gameplay anchors ----------
L['papers'] = [dict(x=x, y=0, z=y) for x, y in ((-.3, 3.4), (-1.7, 4.6), (.6, 8.9), (-2.5, 10.2), (-3.0, 7.3), (1.0, 11.3), (3.3, 10.6), (-.6, 10.6), (3.9, 2.0))]
tr = [(.1, 2.6), (-.15, 3.3), (-.45, 3.95), (-.9, 4.55), (-1.5, 5.05), (-2.15, 5.5), (-2.8, 5.95), (-3.5, 6.35), (-4.2, 6.65), (-4.85, 6.9)]
for (x, y), (a, b) in zip(tr, tr[1:] + [(-6, 6.95)]): L['tracks'].append(dict(p=dict(x=x, y=.035, z=y), yaw=math.degrees(math.atan2(a - x, b - y))))
L['steps'] = [lv(p) for p in ((-.75, 9.55, .50), (-1.55, 10.35, 1.02), (-2.35, 11.05, 1.54), (-3.15, 11.45, 2.08))]
json.dump(L, open('LibraryLayout.json', 'w'))
print('SLOTS', len(L['slots']), 'VERTS', sum(len(o.data.vertices) for o in sc.objects), flush=True)
finish('LibraryHall')
print('HALL DONE')
