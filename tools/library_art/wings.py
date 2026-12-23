# The four rooms behind the hall of level 06, and the folk who listen there.
#   blender -b -P wings.py -- maze | storm | glass | vault | folk        one fbx each: LibraryMaze, LibraryStorm, LibraryGlass, LibraryVault, LibraryFolk
# Every number that the rules know comes from library_map.py. Blender (x, y, z) = level (x, z, y).
import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import library_map as M
for n in ('WingPrint', 'WingGlass', 'WingBrick'): MATS[n] = bpy.data.materials.new('Lib' + n); MI.append(n)
random.seed(606); S = (-1, 1); HP = PI / 2; UP = Vector((0, 0, 1)); PART = sys.argv[-1]
IRON = (.10, .09, .14); OLD = (.30, .20, .24); LEAD = (.07, .06, .11); STONE = (.40, .38, .50)
ATLAS = json.load(open('tex/LibWingPrint.json'))


def pic(m, name, o, u, v, col=(1, 1, 1), mat='WingPrint'):
    """one cell of the printed sheet on a rectangle. u runs right and v up as the reader sees it"""
    a, b, c, d = ATLAS[name]; o, u, v = map(Vector, (o, u, v)); m.add([o, o + u, o + u + v, o + v], [[0, 1, 2, 3]], [[(a, b), (c, b), (c, d), (a, d)]], mat, col)


def panel(m, o, u, length, n, H, holes=(), paper=(.62, .80, .98), wood=(.24, .10, .13), top=2.45, crown=True, mat='Wall', den=.62):
    """a papered wall with wooden dado and crown; holes are doorways up to `top`"""
    u, n, o = Vector(u), Vector(n), Vector(o); a = 0

    def sheet(x0, x1, z0, z1):
        st, ed = (o + u * x0, u * (x1 - x0)) if u.cross(UP).dot(n) > 0 else (o + u * x1, u * (x0 - x1))
        m.grid(st + UP * z0, ed, UP * (z1 - z0), max(1, int((x1 - x0) / .45)), max(2, int((z1 - z0) / .4)), mat, paper, ((x1 - x0) * den, (z1 - z0) * den), (x0 * den, z0 * den))
    for h0, h1 in list(holes) + [(length, length)]:
        if h0 > a + .01:
            sheet(a, h0, 1.0, H); m.xf.append(lambda p: o + u * p[0] + n * p[1] + UP * p[2]); c = max(1, round((h0 - a) / 1.1)); w = (h0 - a) / c
            for i in range(c):
                x = a + (i + .5) * w; m.box((x, .02, .53), (w, .06, 1.02), col=wood, bev=.004); m.box((x, .055, .56), (w - .22, .05, .60), col=tuple(k * 1.45 for k in wood), bev=.02); m.box((x, .06, .07), (w + .002, .14, .14), col=tuple(k * .6 for k in wood), bev=.04); m.box((x, .06, 1.05), (w + .002, .14, .07), col=tuple(k * 1.8 for k in wood), bev=.03)
            m.xf.pop()
        if h1 > h0: sheet(h0, h1, top, H)
        a = h1
    if not crown: return
    m.xf.append(lambda p: o + u * p[0] + n * p[1] + UP * p[2]); c = max(1, round(length / 1.6)); w = length / c
    for i in range(c):
        for q, (d, k) in enumerate(((.12, .9), (.22, 1.5), (.34, 1.05))): m.box(((i + .5) * w, d / 2, H - .34 + q * .13), (w + .002, d, .14), col=tuple(t * k for t in wood), bev=.04)
    m.xf.pop()


def ceiling(m, x0, y0, x1, y1, H, beams, col=(.17, .11, .20)):
    m.grid((x0, y1, H), (x1 - x0, 0, 0), (0, y0 - y1, 0), int((x1 - x0) / .5), int((y1 - y0) / .5), 'Wood', col, ((x1 - x0) / 5, (y1 - y0) / 2.4))
    for y in beams:
        for k in range(6): m.box((x0 + (x1 - x0) * (k + .5) / 6, y, H - .13), ((x1 - x0) / 6 + .01, .26, .30), col=(.22, .11, .14), bev=.05)


def vestibule(m, x0, y0, x1, y1, axis, H=2.45, wood=(.22, .10, .13)):
    """the metre of wall between two rooms, seen while walking through the door"""
    m.grid((x0, y0, .002), (x1 - x0, 0, 0), (0, y1 - y0, 0), 4, 4, 'Wood', (.30, .17, .18), (1, 1)); m.grid((x0, y1, H), (x1 - x0, 0, 0), (0, y0 - y1, 0), 4, 4, 'Wood', wood, (1, 1))
    if axis == 'y':
        for x, d in ((x0, 1), (x1, -1)): m.box((x + d * .02, (y0 + y1) / 2, H / 2), (.05, y1 - y0, H), col=wood, bev=.004)
    else:
        for y, d in ((y0, 1), (y1, -1)): m.box(((x0 + x1) / 2, y + d * .02, H / 2), (x1 - x0, .05, H), col=wood, bev=.004)


def rugs(m, area, col=(1, 1, 1)):
    for r in M.rugs:
        if not (area[0] - .1 <= r['x0'] and r['x1'] <= area[2] + .1 and area[1] - .1 <= r['z0'] and r['z1'] <= area[3] + .1): continue
        w, h = r['x1'] - r['x0'], r['z1'] - r['z0']; long = h >= w; base = M.DEEP if area[1] < -6 else 0
        nx, ny = max(6, int(w * 4)), max(6, int(h * 4)); ripple = lambda p, u, v: (p[0], p[1], p[2] + .006 + .012 * max(0, math.sin(v * 21 + u * 5 + p[0])) ** 6)
        if long: m.grid((r['x0'], r['z0'], base + .012), (w, 0, 0), (0, h, 0), nx, ny, 'Rug', col, (1, max(.12, h / 10.2 * (2.3 / w))), fn=ripple)
        else: m.grid((r['x1'], r['z0'], base + .012), (0, h, 0), (-w, 0, 0), ny, nx, 'Rug', col, (1, max(.12, w / 10.2 * (2.3 / h))), fn=lambda p, u, v: ripple(p, v, u))
        for q in range(int((w if long else h) / .09)):  # fringe on the short ends
            t = (q + .5) * .09
            for e in S:
                c = (r['x0'] + t, (r['z0'] if e < 0 else r['z1']) + e * .05) if long else ((r['x0'] if e < 0 else r['x1']) + e * .05, r['z0'] + t); m.box((*c, base + .012), (.03, .11, .012) if long else (.11, .03, .012), 'Cloth', (.92, .78, .50), .002)


def desk_lamp(m, x, y, z, col=(.10, .62, .34)):
    m.lathe((x, y, z), [(0, 0), (.12, 0), (.13, .025), (.05, .05), (.022, .08), (.02, .34), (0, .34)], 'Brass', GOLD, 14); m.ball((x, y, z + .31), (.25, .12, .12), 'Glow', col, 18, bot=0); L['points'].append(dict(x=x, y=z + .28, z=y))


def table(m, x0, y0, x1, y1, seed, h=.80, lamps=1):
    cx, cy, w, d = (x0 + x1) / 2, (y0 + y1) / 2, x1 - x0, y1 - y0; rnd = random.Random(seed); m.box((cx, cy, h - .04), (w, d, .09), col=(.42, .17, .12), bev=.03); m.box((cx, cy, h + .008), (w - .24, d - .24, .012), 'Cloth', (.07, .22, .17), .003); m.box((cx, cy, h - .15), (w - .22, d - .2, .13), col=(.28, .11, .10), bev=.02)
    for q in S:
        for r in S: m.lathe((cx + q * (w / 2 - .2), cy + r * (d / 2 - .18), 0), [(0, 0), (.05, 0), (.08, .05), (.045, .12), (.045, .2), (.09, .36), (.10, .44), (.05, .54), (.07, .6), (.07, h - .2), (0, h - .2)], col=(.36, .14, .11), n=12)
    for k in range(lamps): desk_lamp(m, x0 + w * (k + .5) / lamps, cy, h + .01)
    n = int(w / .8)
    for k in range(n):
        x = x0 + w * (k + .5) / n + rnd.uniform(-.1, .1); y = cy + rnd.choice(S) * d * rnd.uniform(.2, .28)
        if k % 2 == seed % 2: pile(m, x, y, h + .012, rnd.randint(1, 4), seed * 9 + k, .8)
        else:
            for q in (0, 1): m.grid((x - .22 + q * .22, y - .15, 0), (.22, 0, 0), (0, .30, 0), 7, 1, 'Plain', (.90, .80, .60), fn=lambda p, u, v, q=q: (p[0], p[1], h + .02 + .03 * math.sin((u if q else 1 - u) * PI * .9 + .25)))


def armchair(m, x, y, face, col=(.34, .07, .16)):
    """face: degrees in the level, 0 looks along +z"""
    m.xf.append(place((x, y, 0), PI - math.radians(face))); wd = (.30, .12, .11)
    for q in S:
        for r in (-.28, .30): m.lathe((q * .32, r, 0), [(0, 0), (.035, 0), (.05, .05), (.03, .12), (.05, .18), (0, .18)], col=wd, n=10)
        m.box((q * .37, .02, .46), (.15, .68, .34), 'Cloth', col, .06); m.tube([(q * .37, -.33, .64), (q * .37, .3, .66)], .085, 'Cloth', col, 12); m.ball((q * .37, -.35, .64), (.085, .03, .085), 'Brass', GOLD, 12)
    m.box((0, 0, .30), (.72, .70, .24), 'Cloth', tuple(c * .8 for c in col), .05); m.box((0, -.03, .47), (.60, .62, .15), 'Cloth', tuple(c * 1.25 for c in col), .06)
    m.slab([(-.36, .30), (.36, .30), (.40, 1.0)] + [(.38 * math.cos(t), 1.18 + .24 * math.sin(t)) for t in np.linspace(.2, PI - .2, 11)] + [(-.40, 1.0)], .24, .40, 'Cloth', col, bev=.04)
    for r in range(3):
        for k in range(3 - r % 2): m.ball(((k - (2 - r % 2) / 2) * .22, .235, .72 + r * .20), (.022, .012, .022), 'Brass', GOLD, 8)
    m.xf.pop()


def sconce(m, x, y, z, n, h=.2, flame=True):
    """candle on a bracket. n points into the room"""
    n = Vector((*n, 0)); p = Vector((x, y, z)); m.lathe(p, [(0, 0), (.11, 0), (.09, .04), (.03, .05), (0, .05)], 'Brass', GOLD, 14, axis=n); m.tube([p + n * .04, p + n * .16 - UP * .08, p + n * .26, p + n * .26 + UP * .08], .017); q = p + n * .26 + UP * .08
    m.lathe(q, [(0, 0), (.055, .01), (.065, .04), (0, .04)], 'Brass', GOLD, 12); candle(m, q[0], q[1], q[2] + .035, h, .03, flame)


def arch_window(m, X, d, c, sill, spring, ww, TH=.5, frame=(.40, .20, .18)):
    """opening in the wall plane x = X, room on the side of d. returns the wall pieces around it from sill to the top of the arch"""
    e = ww + .05; path = [(X + d * .02, c - e, sill + (spring - sill) * k / 4) for k in range(5)] + [(X + d * .02, c - math.cos(PI * k / 14) * e, spring + math.sin(PI * k / 14) * (ww * 1.12 + .05)) for k in range(1, 14)] + [(X + d * .02, c + e, spring - (spring - sill) * k / 4) for k in range(5)]
    m.tube(path, .085, 'Wood', frame); m.box((X, c, sill - .08), (.5, 2 * ww + .35, .14), col=(.44, .26, .28), bev=.04); xm = X - d * .28
    for y in (-ww / 3, ww / 3): m.box((xm, c + y, (sill + spring + ww) / 2), (.06, .05, spring + ww - sill), 'Plain', INK, .01)
    for k in range(5): m.box((xm, c, sill + (spring - sill) * (k + .5) / 4.5), (.06, 2 * ww, .05), 'Plain', INK, .01)
    for k in range(5): a = PI * (k + .5) / 5; m.tube([(xm, c, spring), (xm, c + math.cos(a) * ww, spring + math.sin(a) * ww * 1.1)], .025, 'Plain', INK, 6)
    ys = [math.cos(PI - PI * i / 16) * ww for i in range(17)]; zt = [spring + math.sqrt(max(0, ww * ww - y * y)) * 1.12 for y in ys]
    for a, b, za, zb in zip(ys, ys[1:], zt, zt[1:]): m.add([(X, c + a, za), (X, c + b, zb), (X - d * TH, c + b, zb), (X - d * TH, c + a, za)], [[0, 1, 2, 3]], [[(0, 0), (.1, 0), (.1, .3), (0, .3)]], 'Wood', (.34, .26, .38))
    for q in S: m.add([(X, c + q * ww, sill), (X - d * TH, c + q * ww, sill), (X - d * TH, c + q * ww, spring), (X, c + q * ww, spring)], [[0, 1, 2, 3]], [[(0, 0), (.3, 0), (.3, 1.5), (0, 1.5)]], 'Wood', (.34, .26, .38))
    return ys, zt


def window_wall(m, X, d, y0, y1, H, centres, sill, spring, ww, paper, mat='Wall', wood=(.24, .10, .13)):
    n = (d, 0, 0); a = y0
    for c in centres + [None]:
        b = y1 if c is None else c - ww
        if b > a: panel(m, (X, a, 0), (0, 1, 0), b - a, n, H, paper=paper, crown=False, mat=mat, wood=wood)
        if c is None: break
        ys, zt = arch_window(m, X, d, c, sill, spring, ww); a = c + ww; P = lambda y, z: (X, y, z)
        for s0, s1, za, zb in zip(ys, ys[1:], zt, zt[1:]): q = [P(c + s0, za), P(c + s1, zb), P(c + s1, H), P(c + s0, H)]; m.add(q, [[0, 1, 2, 3]], [[(t[1] * .62, t[2] * .62) for t in q]], mat, paper)
        m.box((X + d * .02, c, sill / 2), (.06, 2 * ww, sill), col=wood, bev=.004); m.box((X + d * .05, c, sill / 2), (.05, 2 * ww - .3, sill * .6), col=tuple(k * 1.45 for k in wood), bev=.02)
    panel(m, (X, y0, H - .02), (0, 1, 0), .001, n, .02, crown=False); m.xf.append(lambda p: Vector((X, y0, 0)) + Vector((0, 1, 0)) * p[0] + Vector(n) * p[1] + UP * p[2]); c = round((y1 - y0) / 1.6); w = (y1 - y0) / c
    for i in range(c):
        for q, (e, k) in enumerate(((.12, .9), (.22, 1.5), (.34, 1.05))): m.box(((i + .5) * w, e / 2, H - .34 + q * .13), (w + .002, e, .14), col=tuple(t * k for t in wood), bev=.04)
    m.xf.pop()


# ================================================================ 1 the shelves that move
def maze():
    x0, x1, y0, y1, H = -22, -7, -1, 12, 4.3; PAPER = (.40, .62, .60); WD = (.17, .13, .14); m = Mesh('MazeShell')
    m.grid((x0, y0, 0), (x1 - x0, 0, 0), (0, y1 - y0, 0), 40, 34, 'Floor', (.46, .46, .58), ((x1 - x0) * .42, (y1 - y0) * .42))
    panel(m, (x1, y0, 0), (0, 1, 0), y1 - y0, (-1, 0, 0), H, [(4.6, 6.3)], PAPER, WD); panel(m, (x0, y0, 0), (0, 1, 0), y1 - y0, (1, 0, 0), H, (), PAPER, WD); panel(m, (x0, y0, 0), (1, 0, 0), x1 - x0, (0, 1, 0), H, (), PAPER, WD); panel(m, (x0, y1, 0), (1, 0, 0), x1 - x0, (0, -1, 0), H, (), PAPER, WD)
    for x in (-8.3, -11.5, -14.5, -17.5, -20.6):  # small hanging lanterns, two for each aisle
        for y in (2.4, 8.6): m.tube([(x, y, H), (x, y, 3.42)], .012, 'Brass', (.5, .34, .16), 6); m.lathe((x, y, 3.05), [(0, 0), (.09, .01), (.10, .05), (.10, .30), (.05, .40), (0, .42)], 'Brass', (.6, .4, .18), 8); m.lathe((x, y, 3.09), [(.105, 0), (.105, .22)], 'Glow', (1, .66, .30), 8); L['points'].append(dict(x=x, y=2.75, z=y))
    ceiling(m, x0, y0, x1, y1, H, (1.2, 4.2, 7.2, 10.2)); vestibule(m, -7, 3.6, -6, 5.3, 'x'); rugs(m, (-9.6, 3, -7, 6)); m.build()
    m = Mesh('MazeRails')
    for r in M.ROWS:
        for q in S:
            for k in range(8): m.box((r['x'] + q * .26, y0 + 13 * (k + .5) / 8, .012), (.06, 13 / 8 + .002, .03), 'Brass', (.55, .40, .22), .01)
            for k in range(8): m.box((r['x'] + q * .26, y0 + 13 * (k + .5) / 8, H - .18), (.05, 13 / 8 + .002, .10), 'Plain', IRON, .01)
        for g in sorted(set(r['gaps'])):  # a brass star inlaid where a gap can come to rest
            for a in range(4): m.box((r['x'], g, .008), (.62, .05, .010), 'Brass', GOLD, .002, rot=(0, 0, a * PI / 4))
            m.lathe((r['x'], g, .008), [(0, 0), (.10, 0), (.10, .012), (0, .014)], 'Brass', GOLD, 20)
    m.build(False)
    m = Mesh('MazeDesks')
    for x in (-11.5, -17.5):  # tall carrels that close half of an aisle
        for q in S: bookcase(m, (x, 5.5 + q * .23, 0), 0 if q < 0 else PI, 1.98, 2.3, .44, 4, 700 + int(x * 2) + q, PLUM, slots=0, crown=False)
        desk_lamp(m, x - .5, 5.5, 2.36); pile(m, x + .3, 5.5, 2.36, 4, int(-x), .9); m.lathe((x + .72, 5.45, 2.36), [(0, 0), (.10, 0), (.12, .05), (.08, .20), (.04, .24), (.06, .30), (0, .30)], 'Shiny', (.12, .34, .38), 14)
    m.build()
    m = Mesh('MazeCabinet'); cx, cy = -7.5, -.52; m.box((cx, cy, .10), (.98, .96, .20), col=(.16, .08, .09), bev=.03); m.box((cx, cy, .62), (.94, .90, .90), col=(.40, .17, .12), bev=.02); m.box((cx, cy, 1.10), (1.02, .98, .07), col=(.50, .22, .14), bev=.03)
    for r in range(4):
        for k in range(4):
            x, z = cx - .345 + k * .23, .30 + r * .215; out = .30 if (r, k) == (2, 1) else 0; m.box((x, cy + .45 + out / 2, z), (.205, .05 + out, .185), col=(.52, .24, .15), bev=.012); m.box((x, cy + .48 + out, z + .035), (.11, .012, .06), 'Brass', GOLD, .006); m.box((x, cy + .489 + out, z + .035), (.09, .004, .042), 'Plain', CREAM, .001); m.ball((x, cy + .50 + out, z - .04), .02, 'Brass', GOLD, 10)
            if out:
                for c in range(9): m.box((x, cy + .50 + c * .028, z + .09 + .012 * (c % 3)), (.17, .008, .13), 'Plain', (.93, .86, .66), .001, rot=(.12, 0, 0))
    pic(m, 'catalogue', (cx + .40, cy - .30, 1.45), (-.80, 0, 0), (0, 0, .20)); m.box((cx, cy - .32, 1.55), (.88, .03, .28), col=(.30, .13, .11), bev=.012); m.tube([(cx - .3, cy - .33, 1.13), (cx - .3, cy - .33, 1.42)], .014); m.tube([(cx + .3, cy - .33, 1.13), (cx + .3, cy - .33, 1.42)], .014)
    candle(m, cx + .32, cy + .1, 1.14, .16, .04); m.build()
    m = Mesh('MazeWalls')  # shelves and ladders along the outer walls, and the clock that moves everything
    for i, (x, y, yaw, w) in enumerate(((-9.0, 11.72, 0, 2.0), (-21.72, 3.2, HP, 2.2), (-21.72, 7.4, HP, 2.2), (-7.28, 9.6, -HP, 2.2))): bookcase(m, (x, y, 0), yaw, w, 3.1, .48, 5, 740 + i, (TEAL, MAHO)[i % 2], slots=0)
    for x in (-11.5, -14.5, -17.5): sconce(m, x, y1 - .02, 1.9, (0, -1)); sconce(m, x, y0 + .02, 1.9, (0, 1))
    sconce(m, x0 + .02, 5.3, 1.9, (1, 0)); m.build()
    c = (-8.4, y0 + .10, 3.05); m = Mesh('MazeClock'); m.lathe(c, [(.62, -.05), (.62, .06), (.54, .10), (.50, .06), (0, .05)], 'Brass', GOLD, 36, axis=(0, 1, 0)); m.lathe((c[0], c[1] + .055, c[2]), [(.50, 0), (0, .002)], 'Plain', CREAM, 36, axis=(0, 1, 0))
    for a in range(12): t = a * PI / 6; m.box((c[0] + .41 * math.sin(t), c[1] + .066, c[2] + .41 * math.cos(t)), (.03, .012, .09), 'Plain', INK, .002, rot=(0, t, 0))
    m.build(False); m = Mesh('MazeHand', (c[0], c[1] + .085, c[2])); m.box((c[0], c[1] + .085, c[2] + .16), (.03, .012, .40), 'Plain', (.55, .10, .12), .004); m.ball((c[0], c[1] + .085, c[2]), (.045, .02, .045), 'Brass', GOLD, 12); m.build(False)
    for k in range(3):  # one length of double sided shelf, repeated along each row
        m = Mesh('MazeCase%d' % k)
        for q in S: bookcase(m, (q * .225, 0, 0), q * HP, M.CASE - .10, 2.32, .43, 4, 760 + k * 2 + (q > 0), (MAHO, PLUM, TEAL)[k], slots=0, crown=False)
        m.box((0, 0, 2.36), (.98, M.CASE, .08), col=(.46, .20, .15), bev=.03); m.box((0, 0, .03), (.70, M.CASE - .2, .10), 'Plain', IRON, .02); m.build()
    m = Mesh('MazeEnd')  # end panel beside a gap: gilt frame around the number of the row
    m.box((0, 0, 1.20), (.94, .07, 2.40), col=(.34, .13, .12), bev=.02); m.box((0, -.04, 1.05), (.66, .03, 1.30), col=(.46, .19, .15), bev=.03); m.slab([(-.40, 2.38), (.40, 2.38)] + [(.40 * math.cos(a), 2.42 + .22 * math.sin(a)) for a in np.linspace(0, PI, 12)], -.05, .03, col=(.42, .17, .14)); m.ball((0, -.06, 2.48), (.09, .04, .08), 'Brass', GOLD, 12)
    for q in S: m.lathe((q * .43, -.035, .1), [(0, 0), (.05, 0), (.04, .05), (.035, 2.1), (.05, 2.18), (0, 2.2)], 'Brass', GOLD, 10)
    m.build(False)
    for r in range(4): m = Mesh('MazeSign%d' % r); m.lathe((0, -.062, 1.62), [(.27, -.01), (.27, .02), (.23, .035), (.22, .02), (0, .02)], 'Brass', GOLD, 30, axis=(0, -1, 0)); pic(m, 'row%d' % r, (-.21, -.086, 1.41), (.42, 0, 0), (0, 0, .42)); m.build(False)
    finish('LibraryMaze')


# ================================================================ 2 the old reading room in the storm
def storm():
    x0, x1, y0, y1, H = -12, 0, 16, 33, 5.0; PAPER = (.56, .60, .92); WD = (.19, .11, .17); WINS = [18.9, 22.4, 25.9, 29.4]; m = Mesh('StormShell')
    window_wall(m, x0, 1, y0, y1, H, WINS, 1.1, 3.4, .8, PAPER, wood=WD); panel(m, (x1, y0, 0), (0, 1, 0), y1 - y0, (-1, 0, 0), H, (), PAPER, WD); panel(m, (x0, y0, 0), (1, 0, 0), 12, (0, 1, 0), H, [(7.25, 8.95)], PAPER, WD); panel(m, (x0, y1, 0), (1, 0, 0), 12, (0, -1, 0), H, (), PAPER, WD)
    ceiling(m, x0, y0, x1, y1, H, (18, 21.4, 24.8, 28.2, 31.6), (.15, .12, .22)); vestibule(m, -4.75, 15, -3.05, 16, 'y')
    for y, h in ((16.6, 0), (17.9, 0), (30.1, 0), (31.5, 0)): m.box((-1.75, y, 1.15), (.30, .12, 2.3), col=(.38, .16, .15), bev=.03)
    for a, b in ((16, 16.6), (17.9, 30.1), (31.5, 33)):  # partition of the carpeted passage
        n = max(1, round((b - a) / .9))
        for k in range(n): y = a + (b - a) * (k + .5) / n; m.box((-1.75, y, 1.3), (.24, (b - a) / n + .002, 2.6), col=(.24, .10, .13), bev=.01); m.box((-1.62, y, 1.3), (.04, (b - a) / n - .2, 2.0), col=(.34, .15, .16), bev=.012)
    for y in (17.25, 30.8): m.box((-1.75, y, 2.42), (.24, 1.35, .36), col=(.24, .10, .13), bev=.02)
    m.box((-1.75, 24.5, 2.66), (.36, 17, .09), col=(.46, .20, .16), bev=.03); m.build()
    m = Mesh('StormFloor'); rnd = random.Random(8); m.grid((x0, y0, -.05), (12, 0, 0), (0, 17, 0), 2, 2, 'Plain', INK)  # loose boards, a little uneven
    n = 34
    for i in range(n):
        x = x0 + 12 * (i + .5) / n; y = y0 - rnd.uniform(0, 1.5)
        while y < y1:
            l = rnd.uniform(1.6, 2.9); a, b = max(y, y0), min(y + l, y1); y += l
            if b - a < .1: continue
            c = rnd.uniform(.75, 1.2); m.box((x, (a + b) / 2, -.021 + rnd.uniform(0, .008)), (12 / n - .014, b - a - .014, .042), col=(.33 * c, .22 * c, .27 * c), bev=.006, rot=(0, rnd.uniform(-.012, .012), 0), den=.8)
            for q in (a + .08, b - .08): m.ball((x - .08, q, .003), (.012, .012, .004), 'Plain', (.12, .11, .16), 6); m.ball((x + .08, q, .003), (.012, .012, .004), 'Plain', (.12, .11, .16), 6)
    m.build(); m = Mesh('StormRugs'); rugs(m, (-12, 16, 0, 33), (.92, .80, 1)); m.build(False)
    m = Mesh('StormTables'); table(m, -11.4, 17.3, -7.4, 18.5, 1, lamps=2); table(m, -6.4, 20.4, -2.6, 21.6, 2, lamps=2); table(m, -9.7, 27.2, -6.2, 28.4, 3, lamps=2); armchair(m, -10.5, 31.75, 120); armchair(m, -4.35, 22.62, 180, (.10, .22, .26)); armchair(m, -3.7, 29.1, 200, (.26, .16, .08))
    pile(m, -11.6, 32.6, 0, 9, 21); pile(m, -8.0, 32.6, 0, 6, 22); pile(m, -2.9, 32.5, 0, 11, 23); pile(m, -6.7, 16.4, 0, 7, 24); m.build()
    m = Mesh('StormCases')
    for i in range(5): bookcase(m, (-2.18, 20.05 + i * 2.1, 0), -HP, 1.98, 2.5, .5, 4, 800 + i, (PLUM, MAHO, TEAL)[i % 3], slots=0, crown=False)
    for i, x in enumerate((-6.9, -4.6)): bookcase(m, (x, 32.7, 0), 0, 2.1, 3.7, .5, 6, 810 + i, (TEAL, PLUM)[i], slots=0)
    m.build()
    m = Mesh('StormCloth')
    for c in WINS:
        for q in S:
            def drape(p, u, v, q=q, c=c):
                if q > 0: u = 1 - u
                pin = .45 + (.55 * (v - .42) / .58 if v > .42 else .30 * (.42 - v) / .42); return (x0 + .20 + .06 * math.sin(u * PI * 7) * (.5 + .5 * pin), c + q * (1.26 - .62 * pin * u), .08 + 4.3 * v)
            m.grid((0, 0, 0), (1, 0, 0), (0, 0, 1), 34, 18, 'Cloth', (.12, .14, .34), (3, 2), fn=drape)
        m.tube([(x0 + .2, c - 1.3, 4.4), (x0 + .2, c + 1.3, 4.4)], .035)
    m.build()
    m = Mesh('StormLights')
    for y in (18.6, 22.6, 26.6, 30.8): sconce(m, -.02, y, 1.85, (-1, 0))
    for x in (-10.6, -1.0): sconce(m, x, y1 - .02, 2.0, (0, -1))
    m.build()
    for n, y in (('CurtainNear', 17.25), ('CurtainFar', 30.8)):  # hangs in a doorway, squeezes to one side when it opens. pivot on the hinge side
        m = Mesh(n, (-1.76, y - .62, 0)); m.grid((-1.76, y - .62, .03), (0, 1.24, 0), (0, 0, 2.2), 40, 12, 'Cloth', (.42, .07, .16), (2, 1.5), fn=lambda p, u, v: (p[0] + .055 * math.sin(u * PI * 9), p[1], p[2])); m.build(False)
    finish('LibraryStorm')


# ================================================================ 3 stained glass
TINT = [(.86, .015, .05), (.02, .11, .95), (1, .46, .012)]


def lead_glass(m, o, u, v, tint, seed, nx=4, ny=5, r=.018, clear=False):
    """a sheet of glass in crooked lead. u and v span the sheet"""
    rnd = random.Random(seed); o, u, v = map(Vector, (o, u, v)); P = [[(i / nx + (rnd.uniform(-.3, .3) / nx if 0 < i < nx else 0), j / ny + (rnd.uniform(-.3, .3) / ny if 0 < j < ny else 0)) for i in range(nx + 1)] for j in range(ny + 1)]; at = lambda q: o + u * q[0] + v * q[1]
    for j in range(ny):
        for i in range(nx):
            q = [P[j][i], P[j][i + 1], P[j + 1][i + 1], P[j + 1][i]]; k = rnd.uniform(.40, 1.05); w = rnd.uniform(0, .035); m.add([at(t) for t in q], [[0, 1, 2, 3]], [[(.5, .5) if clear else (t[0], t[1]) for t in q]], 'WingGlass', tuple(min(1, c * k + w) for c in tint))  # clear panes are drawn as added light, which reads uv (.5, .5) as full strength
    lead = []
    for j in range(ny + 1): lead += [(P[j][i], P[j][i + 1]) for i in range(nx)]
    for i in range(nx + 1): lead += [(P[j][i], P[j + 1][i]) for j in range(ny)]
    for a, b in lead: m.tube([at(a), at(b)], r, 'Plain', LEAD, 6)


def glass():
    x0, x1, y0, y1, H = 1, 15, 16, 31, 6.6; PAPER = (.52, .50, .78); WD = (.20, .16, .26); m = Mesh('GlassShell')
    for i in range(14):
        for j in range(15): k = (i + j) % 2; m.grid((x0 + i, y0 + j, 0), (1, 0, 0), (0, 1, 0), 3, 3, 'Marble', (.62, .58, .80) if k else (.22, .20, .36), (.5, .5), (i * .37, j * .21))
    panel(m, (x0, y0, 0), (0, 1, 0), 15, (1, 0, 0), H, (), PAPER, WD); panel(m, (x1, y0, 0), (0, 1, 0), 15, (-1, 0, 0), H, (), PAPER, WD); panel(m, (x0, y0, 0), (1, 0, 0), 14, (0, 1, 0), H, [(1.7, 3.4)], PAPER, WD); vestibule(m, 2.7, 15, 4.4, 16, 'y'); ceiling(m, x0, y0, x1, y1, H, (18.5, 22.25, 26, 29.5), (.13, .12, .25))
    m.box((10.9, 15.86, 3.3), (8.4, .06, 7), 'Plain', INK, .001)  # seen from outside, through the windows of the hall
    rc = (8, 4.05); R = 1.85; n = 40  # north wall around the rose window
    for a, b in ((x0, rc[0] - 2.1), (rc[0] + 2.1, x1)): panel(m, (a, y1, 0), (1, 0, 0), b - a, (0, -1, 0), H, (), PAPER, WD, crown=False)
    m.xf.append(lambda p: (p[0], y1, p[2])); a, b = rc[0] - 2.1, rc[0] + 2.1
    turn = sorted([2 * PI * k / n for k in range(n)] + [math.atan2(b, a) % (2 * PI) for a in (-2.1, 2.1) for b in (H - rc[1], -rc[1])]); turn.append(2 * PI)  # the corners of the square need a spoke of their own
    for t0, t1 in zip(turn, turn[1:]):
        def edge(t):
            c, s = math.cos(t), math.sin(t); f = min((2.1 / abs(c)) if abs(c) > 1e-6 else 99, ((H - rc[1]) if s > 0 else rc[1]) / abs(s) if abs(s) > 1e-6 else 99); return (rc[0] + c * f, 0, rc[1] + s * f)
        q = [(rc[0] + R * math.cos(t0), 0, rc[1] + R * math.sin(t0)), edge(t0), edge(t1), (rc[0] + R * math.cos(t1), 0, rc[1] + R * math.sin(t1))]; m.add(q, [[0, 1, 2, 3][::-1]], [[(p[0] * .62, p[2] * .62) for p in q][::-1]], 'Wall', PAPER)
    m.xf.pop()
    for r in range(3): m.tube([(rc[0] + (R + .02 + r * .10) * math.cos(t), y1 - .05 - r * .03, rc[1] + (R + .02 + r * .10) * math.sin(t)) for t in np.linspace(0, 2 * PI, 49)], (.07, .05, .035)[r], ('Wood', 'Brass', 'Wood')[r], ((.34, .16, .20), GOLD, (.44, .22, .24))[r], 10, False)
    m.box((8, y1 - .06, .53), (4.2, .12, 1.02), col=WD, bev=.01)
    for i in range(6): m.box((5.9 + 4.2 * (i + .5) / 6, y1 - .13, .56), (.56, .05, .60), col=tuple(k * 1.45 for k in WD), bev=.02)
    for x in (x0 + .12, x1 - .12):  # clustered columns with ribs
        for y in (17.6, 21.5, 25.3, 29.3):
            if x < 2 and 23 < y < 25: continue
            d = 1 if x < 8 else -1
            for q in (-.13, 0, .13): m.lathe((x + d * (.10 if q == 0 else .02), y + q, 0), [(0, 0), (.16, 0), (.16, .22), (.10, .30), (.085, .4), (.08, H - 1.2), (.13, H - 1.05), (.15, H - .9), (0, H - .9)], 'Marble', (.56, .54, .74), 12)
            m.tube([(x + d * .1, y, H - 1), (x + d * .7, y, H - .5), (x + d * 1.8, y, H - .14)], .07, 'Marble', (.50, .48, .68), 8)
    m.build()
    m = Mesh('GlassRug'); rugs(m, (5.5, 18, 10, 24), (.72, .78, 1)); m.build(False)
    m = Mesh('GlassThings'); bookcase(m, (9.1, 16.32, 0), PI, 2.1, 3.0, .5, 5, 850, PLUM, slots=0); armchair(m, 5.15, 30.5, 180, (.14, .12, .36))
    m.box((13.2, 23.5, .5), (3.5, .55, 1.0), col=(.28, .13, .17), bev=.03); m.box((13.2, 23.5, 1.02), (3.6, .64, .07), col=(.44, .21, .20), bev=.03)
    for k in range(5): lead_glass(m, (11.75 + k * .62, 23.60, 1.06), (.44, 0, 0), (0, .10, .50 + .1 * (k % 2)), random.Random(k).choice(TINT + [(.2, .8, .4), (.7, .2, .9)]), 60 + k, 2, 3, .010)
    m.box((1.3, 21.55, 1.5), (.55, 1.55, 3.0), col=(.24, .13, .19), bev=.03)
    for k in range(5): m.box((1.60, 21.55, .35 + k * .58), (.04, 1.35, .48), col=(.36, .19, .24), bev=.02); m.ball((1.64, 21.55, .35 + k * .58), .03, 'Brass', GOLD, 10)
    m.lathe((8, 27.8, 0), [(0, 0), (.42, 0), (.44, .08), (.30, .16), (.20, .28), (.17, .55), (.24, .72), (.38, .82), (.40, .92), (0, .94)], 'Marble', (.66, .62, .86), 28); m.lathe((8, 27.8, .60), [(.19, -.03), (.22, 0), (.19, .03)], 'Brass', GOLD, 24)
    for x, z in ((12.4, 30.7), (10.9, 30.7), (3.4, 30.7)): pile(m, x, z, 0, 6, int(x * 3))
    for y in (19.5, 27.2): sconce(m, x1 - .02, y, 2.2, (-1, 0))
    m.build()
    for i, p in enumerate(M.panes):  # coloured panes in standing frames
        m = Mesh('Pane%d' % i, (p['x'], p['z'], 0)); m.xf.append(place((p['x'], p['z'], 0), math.radians(p['yaw']))); w = p['w'] / 2
        for q in S: m.lathe((q * (w + .05), 0, 0), [(0, 0), (.16, 0), (.17, .05), (.06, .12), (.05, .3), (.045, 2.2), (.08, 2.28), (.05, 2.36), (0, 2.46)], 'Brass', GOLD, 14)
        m.box((0, 0, .50), (2 * w, .08, .10), 'Brass', (.7, .45, .2), .02); m.box((0, 0, 2.30), (2 * w, .08, .10), 'Brass', (.7, .45, .2), .02); m.box((0, 0, .27), (2 * w - .06, .05, .36), col=(.26, .12, .20), bev=.02); m.build()
        m = Mesh('PaneGlass%d' % i, (p['x'], p['z'], 0)); m.xf.append(place((p['x'], p['z'], 0), math.radians(p['yaw']))); lead_glass(m, (-w, 0, .55), (2 * w, 0, 0), (0, 0, 1.70), TINT[i], 30 + i, clear=True); m.build(False)['flat'] = True  # every corner sits inside the lead, baking would blacken it
    m = Mesh('MirrorBase'); m.lathe((0, 0, 0), [(0, 0), (.30, 0), (.32, .05), (.20, .12), (.07, .2), (.055, .5), (.09, .58), (.05, .64), (0, .66)], 'Brass', GOLD, 24); m.lathe((0, 0, .40), [(.20, -.02), (.21, 0), (.20, .02)], 'Brass', (.6, .4, .2), 24)
    for a in range(12): t = a * PI / 6; m.box((.255 * math.sin(t), .255 * math.cos(t), .075), (.02, .05, .02), 'Plain', INK, .002, rot=(0, 0, -t))
    m.build(False); m = Mesh('MirrorDisc', (0, 0, 0))
    for q in S: m.tube([(q * .05, 0, .60), (q * .45, 0, .72), (q * .70, 0, 1.10), (q * .72, 0, 1.5)], .03)
    m.tube([(.66 * math.cos(t), 0, 1.5 + .66 * math.sin(t)) for t in np.linspace(0, 2 * PI, 41)], .055, 'Brass', GOLD, 10, False)
    for q in S: m.lathe((0, q * .012, 1.5), [(.64, 0), (0, .004)], 'Shiny', (.66, .82, .98), 36, axis=(0, q, 0)); m.ball((q * .72, 0, 1.5), .06, 'Brass', GOLD, 12)
    for a in range(16): t = a * PI / 8; m.ball((.66 * math.cos(t), 0, 1.5 + .66 * math.sin(t)), .035, 'Brass', (1, .75, .35), 8)
    m.build(False)
    for i, f in enumerate(M.flowers):
        p = (f['x'], f['z']); m = Mesh('FlowerPot%d' % i, (*p, 0)); m.lathe((*p, 0), [(0, 0), (.36, 0), (.38, .06), (.24, .14), (.20, .5), (.30, .78), (.36, .86), (.32, .92), (0, .90)], 'Marble', (.56, .54, .76), 24); m.tube([(*p, .9), (p[0] + .02, p[1], 1.1), (*p, 1.32)], .03, 'Plain', (.12, .40, .26), 10)
        for q in S: m.ball((p[0] + q * .12, p[1], 1.08), (.13, .05, .03), 'Plain', (.14, .46, .28), 12, rot=(0, -q * .5, 0))
        m.build(); m = Mesh('Bloom%d' % i, (*p, 1.36))
        for ring, (cnt, tilt, size) in enumerate(((6, .95, .26), (6, .55, .22), (4, .22, .16))):
            for k in range(cnt): a = 2 * PI * (k + ring * .5) / cnt; d = Vector((math.cos(a) * math.sin(tilt), math.sin(a) * math.sin(tilt), math.cos(tilt))); c = Vector((*p, 1.36)) + d * size; m.ball(c, (.085, .035, size), 'WingGlass', tuple(min(1, q * (.7 + .3 * ring) + .03 * ring) for q in TINT[i]), 12, rot=UP.rotation_difference(d).to_euler())
        m.ball((*p, 1.42), .06, 'Brass', GOLD, 10); m.build(False)
    for g, name in enumerate(('RoseRed', 'RoseBlue', 'RoseGold')):  # twelve petals, four for each flower
        m = Mesh(name, (rc[0], y1 + .02, rc[1]))
        for k in range(g, 12, 3):
            a0, a1 = 2 * PI * (k - .5) / 12 + HP, 2 * PI * (k + .5) / 12 + HP; pt = lambda r, a: Vector((rc[0] + r * math.cos(a), y1 + .02, rc[1] + r * math.sin(a))); rnd = random.Random(k)
            for j in range(4):
                r0, r1 = .55 + j * .325, .55 + (j + 1) * .325
                for i in range(3): b0, b1 = a0 + (a1 - a0) * i / 3, a0 + (a1 - a0) * (i + 1) / 3; c = rnd.uniform(.45, 1.05); w = rnd.uniform(0, .03); m.add([pt(r0, b0), pt(r1, b0), pt(r1, b1), pt(r0, b1)], [[0, 1, 2, 3][::-1]], [[(.3, .3)] * 4], 'WingGlass', tuple(min(1, q * c + w) for q in TINT[g]))
        m.build(False)['flat'] = True
    m = Mesh('RoseLead'); pt = lambda r, a: (rc[0] + r * math.cos(a), y1 - .01, rc[1] + r * math.sin(a))
    for k in range(36): a = 2 * PI * (k - 1.5) / 36 + HP; m.tube([pt(.55, a), pt(1.85, a)], .030 if k % 3 == 0 else .012, 'Plain', LEAD, 6)
    for j, r in enumerate((.18, .55, .875, 1.2, 1.525, 1.85)): m.tube([pt(r, t) for t in np.linspace(0, 2 * PI, 49)], .032 if j in (1, 5) else .013, 'Plain', LEAD, 6, False)
    for k in range(8): a = k * PI / 4; m.tube([pt(.18, a), pt(.55, a)], .014, 'Plain', LEAD, 6)
    m.build(False); m = Mesh('RoseHeart', (rc[0], y1 + .02, rc[1]))
    for k in range(8): a0, a1 = k * PI / 4, (k + 1) * PI / 4; m.add([(rc[0], y1 + .02, rc[1]), (rc[0] + .55 * math.cos(a1), y1 + .02, rc[1] + .55 * math.sin(a1)), (rc[0] + .55 * math.cos(a0), y1 + .02, rc[1] + .55 * math.sin(a0))], [[0, 1, 2]], [[(.3, .3)] * 3], 'WingGlass', ((1, .95, .8), (.85, .7, 1))[k % 2])
    m.build(False)['flat'] = True
    m = Mesh('NightLamp'); x, y = M.nightlamp['x'], M.nightlamp['z']; m.lathe((x, y, 0), [(0, 0), (.20, 0), (.21, .05), (.06, .10), (.035, .3), (.03, 1.1), (.08, 1.16), (.05, 1.22), (0, 1.24)], 'Brass', GOLD, 16); m.ball((x, y, 1.42), (.17, .17, .22), 'Glow', (.45, 1, .75), 18)
    for k in range(6): a = k * PI / 3; m.tube([(x, y, 1.20), (x + .18 * math.cos(a), y + .18 * math.sin(a), 1.42), (x, y, 1.66)], .012, 'Brass', GOLD, 6)
    m.build(False); finish('LibraryGlass')


# ================================================================ 4 the vault
def vault():
    D = M.DEEP; WALLC = (.46, .44, .66); m = Mesh('VaultShell'); at = lambda z: z + D

    def brick(o, u, length, n, h0, h1, col=WALLC):
        o, u, n = map(Vector, (o, u, n)); st, ed = (o, u * length) if u.cross(UP).dot(n) > 0 else (o + u * length, -u * length); m.grid(st + UP * h0, ed, UP * (h1 - h0), max(1, int(length / .5)), max(1, int((h1 - h0) / .45)), 'WingBrick', col, (length * .42, (h1 - h0) * .42), (0, h0 * .42))
    bay = lambda x, y: at(3.05 + 1.15 * (1 - (abs(((x + 3.6) % 7.2) - 3.6) / 3.6) ** 2.2) * (1 - .55 * (abs(((y + 25.5) % 6) - 3) / 3) ** 2.2))
    m.grid((-10, -27, D), (20, 0, 0), (0, 20, 0), 60, 60, 'Slab', (.46, .44, .60), (8, 8)); m.grid((-10, -7, 0), (20, 0, 0), (0, -20, 0), 60, 60, 'WingBrick', (.34, .31, .50), (9, 9), fn=lambda p, u, v: (p[0], p[1], bay(p[0], p[1])))
    brick((-10, -27, 0), (0, 1, 0), 20, (1, 0, 0), D, D + 4.4); brick((10, -27, 0), (0, 1, 0), 20, (-1, 0, 0), D, D + 4.4); brick((-10, -27, 0), (1, 0, 0), 20, (0, 1, 0), D, D + 4.4)
    for a, b in ((-10, -1.1), (1.1, 10)): brick((a, -7, 0), (1, 0, 0), b - a, (0, -1, 0), D, D + 4.4)
    brick((-1.1, -7, 0), (1, 0, 0), 2.2, (0, -1, 0), D + 2.6, D + 4.4)
    for a, b in ((-10, -1.2), (1.2, 10)):
        for y, n in ((-12, 1), (-12.4, -1)): brick((a, y, 0), (1, 0, 0), b - a, (0, n, 0), D, D + 4.4, (.42, .40, .62))
    for y, n in ((-12, 1), (-12.4, -1)): brick((-1.2, y, 0), (1, 0, 0), 2.4, (0, n, 0), D + 2.5, D + 4.4, (.42, .40, .62))
    for q in S: m.box((q * 1.28, -12.2, at(1.25)), (.26, .56, 2.5), 'Slab', STONE, .03)
    m.box((0, -12.2, at(2.6)), (2.9, .60, .28), 'Slab', STONE, .04)
    n = 16  # stairs
    for k in range(n): h = D * (k + 1) / n; y = -.6 - 5.8 * (k + .5) / n; m.box((0, y, h - .28 + .2 / 2), (2.2, 5.8 / n + .04, .36), 'Slab', (.50, .47, .62), .02)
    m.box((0, -.30, -.09), (2.2, .62, .18), 'Slab', (.50, .47, .62), .02); m.grid((-1.1, -7.1, D + .003), (2.2, 0, 0), (0, .8, 0), 4, 2, 'Slab', (.5, .47, .62))
    for q in S: brick((q * 1.1, -7, 0), (0, 1, 0), 7, (-q, 0, 0), D, 2.6); m.tube([(q * .98, .0, .92), (q * .98, -.6, .92), (q * .98, -6.4, D + .92), (q * .98, -6.9, D + .92)], .035)
    m.grid((-1.1, 0, 2.5), (2.2, 0, 0), (0, -7, 0), 4, 14, 'WingBrick', (.33, .30, .48), (1, 3), fn=lambda p, u, v: (p[0], p[1], 2.5 - 2.45 * max(0, min(1, (-p[1] - .6) / 5.8)) + .001)); m.build()
    m = Mesh('VaultPillars')
    for x in (-3.6, 3.6):
        for y in (-16.5, -22.5): m.box((x, y, at(.16)), (1.0, 1.0, .32), 'Slab', STONE, .05); m.box((x, y, at(1.6)), (.74, .74, 2.7), 'WingBrick', (.50, .47, .68), .06, den=.42); m.box((x, y, at(2.98)), (1.0, 1.0, .24), 'Slab', STONE, .06); m.lathe((x, y, at(1.55)), [(.56, -.05), (.58, 0), (.56, .05)], 'Plain', IRON, 4)
    m.box((0, -19.5, at(.45)), (2.5, 1.7, .9), 'Slab', STONE, .05); m.box((0, -19.5, at(.94)), (2.7, 1.9, .12), 'Slab', (.52, .48, .64), .04); m.build()
    m = Mesh('VaultCases'); W = 2.05
    for i, (x, y, a) in enumerate([(-9.62, y, HP) for y in (-13.7, -18.4, -20.5, -21.8 + .2)][:3] + [(9.62, y, -HP) for y in (-13.7, -18.4, -20.5)] + [(x, -26.62, PI) for x in (-7.8, -2.1, 0, 2.1, 7.8)]):
        m.xf.append(lambda p: (p[0], p[1], p[2] + D)); bookcase(m, (x, y, 0), a, W, 2.7, .55, 4, 900 + i, ((.20, .13, .24), (.24, .12, .16))[i % 2], slots=0, crown=False); f = Vector((math.sin(a), -math.cos(a), 0)); r = Vector((math.cos(a), math.sin(a), 0)); c = Vector((x, y, 0)) + f * .36
        for s in S:  # chains across the shelves
            for k in range(13): t = k / 12; p = c + r * (s * (.95 - 1.9 * t)) + UP * (2.35 - 1.9 * t - .16 * math.sin(t * PI)); m.tube([p + r * (.075 * math.cos(q)) * (1 if k % 2 else .35) + f * (.035 * math.cos(q) * (0 if k % 2 else 1)) + UP * (.055 * math.sin(q)) for q in np.linspace(0, 2 * PI, 9)], .013, 'Brass', (.36, .33, .42), 5, False)
        m.box(c + UP * 1.32, (.20, .20, .24), 'Brass', GOLD, .03); m.xf.pop()
    m.build()
    m = Mesh('VaultDens')  # little arched niches where the last book hides
    for d in M.dens:
        a = math.radians(d['yaw']); m.xf.append(lambda p, d=d, a=a: (d['x'] + p[0] * math.cos(a) + p[1] * math.sin(a), d['z'] - p[0] * math.sin(a) + p[1] * math.cos(a), p[2] + D))
        for q in S: m.box((q * .50, -.18, 1.25), (.26, .60, 2.5), 'Slab', STONE, .03)
        m.box((0, -.18, .50), (.76, .60, 1.0), 'Slab', (.46, .43, .60), .03); m.box((0, -.10, 1.04), (.86, .68, .10), 'Slab', STONE, .03); m.box((0, -.46, 1.6), (.80, .04, 1.2), 'Plain', (.05, .035, .09), .004); m.box((0, -.18, 2.36), (1.3, .64, .28), 'Slab', STONE, .05)
        for k in range(7): t = PI * (k + .5) / 7; m.box((.36 * math.cos(t), .13, 1.86 + .34 * math.sin(t)), (.13, .10, .16), 'Slab', (.56, .52, .70), .015, rot=(0, HP - t, 0))
        m.xf.pop()
    m.build()
    m = Mesh('VaultThings')  # big chained book on the plinth, chests, barrels, candles
    m.box((0, -19.45, at(1.06)), (1.25, .90, .12), 'Cloth', (.20, .06, .12), .03, rot=(.0, 0, 0))
    for q in (0, 1): m.grid((-.56 + q * .56, -19.85, 0), (.56, 0, 0), (0, .78, 0), 9, 2, 'Plain', (.86, .76, .56), fn=lambda p, u, v, q=q: (p[0], p[1], at(1.14 + .07 * math.sin((u if q else 1 - u) * PI * .9 + .25))))
    for x, y, r in ((-9.6, -8.0, .0), (9.2, -7.6, .3)):
        for k in range(2 if x < 0 else 1): m.box((x + (0 if x < 0 else 0), y + (k - .5) * .1, at(.40 + k * .78)), (.66, 1.5 - k * .3, .76) if x < 0 else (1.4, .9, .78), col=(.34, .19, .16), bev=.03); m.box((x, y + (k - .5) * .1, at(.40 + k * .78)), (.70, .10, .80) if x < 0 else (.10, .94, .82), 'Brass', (.5, .36, .22), .02)
    for x, y in ((-8.9, -10.9), (8.9, -11.2), (-8.6, -25.6), (8.6, -25.6)): m.lathe((x, y, D), [(0, 0), (.30, 0), (.38, .25), (.40, .45), (.38, .65), (.30, .9), (0, .88)], col=(.36, .20, .17), n=18); m.lathe((x, y, at(.22)), [(.375, -.03), (.39, 0), (.38, .03)], 'Plain', IRON, 18); m.lathe((x, y, at(.68)), [(.38, -.03), (.385, 0), (.365, .03)], 'Plain', IRON, 18)
    pile(m, -4.8, -7.6, D, 8, 31); pile(m, 5.2, -7.5, D, 6, 32); pile(m, 2.1, -13.0, D, 9, 33); pile(m, -2.3, -13.0, D, 5, 34)
    for x in (-5, 4.2): sconce(m, x, -7.02, at(1.9), (0, -1))
    for x, y, d in ((-9.98, -10.6, 1), (9.98, -10.6, -1), (-9.98, -22.3, 1), (9.98, -22.3, -1)): sconce(m, x, y, at(2.1), (d, 0))
    for x, y in ((-3.6, -16.09), (3.6, -16.09), (-3.6, -22.09), (3.6, -22.09)): sconce(m, x, y, at(1.95), (0, 1))
    rugs(m, (-1.3, -18.6, 1.3, -13), (.70, .62, .86)); m.build()
    for s, n in zip(S, 'LR'):  # iron gate
        m = Mesh('Gate' + n, (s * 1.15, -12.2, D))
        for k in range(6): x = s * (1.12 - k * .20); m.tube([(x, -12.2, at(.05)), (x, -12.2, at(2.15 + .05 * k))], .024, 'Plain', (.22, .19, .30), 8); m.lathe((x, -12.2, at(2.14 + .05 * k)), [(0, 0), (.045, .02), (.03, .08), (0, .20)], 'Brass', GOLD, 8)
        for z in (.35, 1.15, 1.95): m.box((s * .62, -12.2, at(z)), (1.08, .05, .07), 'Plain', (.22, .19, .30), .01)
        m.lathe((s * .10, -12.2, at(1.15)), [(.18, -.03), (.20, 0), (.18, .03), (0, .03)], 'Brass', GOLD, 20, axis=(0, 1, 0)); m.build(False)
    l = M.lock; p = (l['x'], l['z'] + .02, at(l['y'])); m = Mesh('LockFrame'); m.lathe(p, [(.52, -.1), (.52, .04), (.42, .10), (.34, .04), (0, .03)], 'Brass', GOLD, 32, axis=(0, 1, 0))
    for k in range(12): a = k * PI / 6; m.lathe((p[0] + .50 * math.cos(a), p[1] + .03, p[2] + .50 * math.sin(a)), [(.06, 0), (0, .26 if k % 2 else .16)], 'Brass', GOLD, 8, axis=(math.cos(a), 0, math.sin(a)))
    pts = [(p[0] - .5, -11.97, p[2]), (4, -11.97, p[2]), (2.0, -11.97, at(2.1)), (1.5, -11.97, at(2.2))]; m.tube(pts, .03, 'Brass', (.6, .4, .2)); m.build(); m = Mesh('LockCrystal', p); m.ball((p[0], p[1] + .05, p[2]), (.30, .13, .30), 'WingGlass', (1, .80, .35), 10); m.build(False); finish('LibraryVault')


# ================================================================ the folk, the doors and the small things
def folk():
    PAPER = (.93, .86, .72); BLUE = (.16, .20, .46)
    # the paper guard: folded card, a cap too big, ears like two funnels
    m = Mesh('GuardBody'); m.xf.append(lambda p: p)
    m.slab([(-.30, .02), (.30, .02), (.24, .74), (-.24, .74)], -.17, .17, 'Plain', BLUE, bev=.015); m.slab([(-.31, .0), (.31, .0), (.31, .10), (-.31, .10)], -.185, .185, 'Plain', PAPER, bev=.01)
    for z in (.24, .40, .56): m.ball((0, -.182, z), (.026, .012, .026), 'Brass', GOLD, 10)
    m.slab([(-.075, .70), (0, .58), (.075, .70), (0, .76)], -.195, -.17, 'Plain', (.78, .14, .18), bev=.005); m.slab([(.07, .46), (.20, .46), (.20, .60), (.135, .64), (.07, .60)], -.19, -.17, 'Brass', GOLD, bev=.006); m.box((0, 0, .44), (.60, .36, .05), 'Plain', (.42, .24, .14), .01)
    for q in S: m.box((q * .23, 0, .755), (.16, .24, .035), 'Brass', GOLD, .012, rot=(0, q * .18, 0))
    m.build(False)
    m = Mesh('GuardLap')  # legs of a guard who sits
    for q in S: m.box((q * .15, -.20, .05), (.20, .44, .14), 'Plain', tuple(c * .8 for c in BLUE), .02); m.box((q * .15, -.40, -.17), (.18, .13, .36), 'Plain', tuple(c * .8 for c in BLUE), .02); m.box((q * .15, -.46, -.34), (.19, .27, .10), 'Plain', (.20, .10, .09), .025)
    m.build(False)
    m = Mesh('GuardLeg', (0, 0, .52)); m.box((0, 0, .28), (.17, .15, .46), 'Plain', tuple(c * .8 for c in BLUE), .02); m.box((0, -.06, .06), (.18, .28, .11), 'Plain', (.20, .10, .09), .025); m.build(False)
    m = Mesh('GuardHead'); m.box((0, 0, .24), (.44, .36, .42), 'Plain', PAPER, .035); m.ball((0, -.20, .20), (.05, .05, .045), 'Plain', (.94, .60, .46), 12)
    for q in S: m.lathe((q * .21, .0, .26), [(.03, 0), (.05, .06), (.13, .17), (.15, .18), (.12, .165), (0, .05)], 'Plain', (.97, .80, .66), 18, axis=(q, -.42, .10)); m.slab([(q * .02, .10), (q * .17, .06), (q * .19, .13), (q * .10, .155), (q * .02, .15)][::q], -.205, -.18, 'Plain', (.42, .26, .20), bev=.004)
    m.lathe((0, 0, .43), [(.25, 0), (.26, .05), (.25, .06), (.29, .16), (.27, .19), (0, .21)], 'Plain', BLUE, 8); m.lathe((0, 0, .435), [(.262, 0), (.27, .03), (.262, .06)], 'Brass', GOLD, 8); m.slab([(-.20, .42), (.20, .42), (.14, .455), (-.14, .455)], -.36, -.16, 'Shiny', (.05, .05, .10), bev=.01); m.ball((0, -.25, .53), (.04, .02, .045), 'Brass', GOLD, 10); m.build(False)
    m = Mesh('GuardShut')
    for q in S: m.tube([(q * .10 + .055 * math.cos(t), -.188, .285 - .035 * math.sin(t)) for t in np.linspace(0, PI, 9)], .010, 'Plain', INK, 6)
    m.build(False); m = Mesh('GuardEyes')
    for q in S: m.ball((q * .10, -.180, .285), (.052, .016, .062), 'Plain', (1, 1, .97), 14); m.ball((q * .10, -.194, .285), (.024, .010, .034), 'Plain', INK, 10)
    m.build(False)
    m = Mesh('GuardArm', (0, 0, 0)); m.box((0, 0, -.16), (.11, .13, .36), 'Plain', BLUE, .025); m.box((0, 0, -.33), (.125, .145, .07), 'Plain', PAPER, .012); m.ball((0, 0, -.40), .065, 'Plain', (.96, .94, .90), 12); m.build(False)
    m = Mesh('GuardBell'); m.lathe((0, 0, 0), [(.13, 0), (.12, .02), (.085, .10), (.06, .17), (0, .19)], 'Brass', GOLD, 18); m.lathe((0, 0, .18), [(0, 0), (.022, 0), (.026, .13), (0, .15)], col=(.34, .14, .11), n=10); m.build(False)
    m = Mesh('Nightcap'); m.lathe((0, 0, 0), [(.27, 0), (.29, .05), (.27, .10)], 'Cloth', PAPER, 18); m.tube([(0, 0, .06), (.02, 0, .22), (.14, .02, .36), (.30, .03, .32), (.38, .03, .18)], [.25, .20, .13, .07, .03], 'Cloth', (.36, .26, .62), 16); m.ball((.39, .03, .13), .065, 'Plain', PAPER, 12); m.build(False)
    # the bookworm: round spectacles, a bookmark for a tail
    G = (.52, .74, .36); m = Mesh('WormHead'); m.ball((0, 0, 0), (.235, .225, .225), 'Plain', G, 28); m.ball((0, -.14, -.07), (.15, .10, .09), 'Plain', (.86, .90, .62), 18)
    for q in S:
        m.ball((q * .095, -.175, .055), (.082, .05, .085), 'Plain', (1, 1, .95), 18); m.ball((q * .095, -.222, .05), (.034, .014, .042), 'Plain', INK, 12); m.ball((q * .095 + .012, -.236, .068), .010, 'Plain', (1, 1, 1), 8); m.tube([(q * .095 + .100 * math.cos(t), -.222, .055 + .100 * math.sin(t)) for t in np.linspace(0, 2 * PI, 25)], .012, 'Brass', GOLD, 8, False)
        m.tube([(q * .07, .02, .20), (q * .11, .0, .32), (q * .17, -.03, .40)], [.018, .015, .012], 'Plain', (.32, .50, .24), 8); m.lathe((q * .17, -.03, .39), [(.02, 0), (.05, .05), (.085, .10), (.07, .10), (0, .03)], 'Brass', GOLD, 14, axis=(q * .5, -.6, .6)); m.ball((q * .15, -.155, -.06), (.035, .015, .022), 'Plain', (.95, .55, .50), 10)
    m.tube([(-.03, -.225, .06), (.03, -.225, .06)], .010); m.tube([(.05 * math.cos(t), -.232, -.075 + .03 * math.sin(t)) for t in np.linspace(PI + .3, 2 * PI - .3, 9)], .008, 'Plain', INK, 6); m.build(False)
    m = Mesh('WormSeg'); m.ball((0, 0, 0), (.20, .16, .19), 'Plain', G, 22); m.ball((0, 0, .06), (.165, .165, .145), 'Plain', (.70, .86, .46), 18)
    for q in S: m.ball((q * .12, 0, -.17), (.045, .05, .04), 'Plain', (.32, .50, .24), 10)
    m.build(False)
    m = Mesh('WormTail'); m.ball((0, 0, 0), (.13, .15, .12), 'Plain', G, 18); m.slab([(-.05, .02), (.05, .02), (.05, .32), (0, .27), (-.05, .32)], .10, .118, 'Cloth', (.80, .12, .20), bev=.004); m.build(False)
    # the paper moth
    m = Mesh('MothBody'); m.ball((0, 0, 0), (.06, .17, .06), 'Plain', (.70, .56, .44), 14); m.ball((0, -.17, .02), .07, 'Plain', (.86, .74, .58), 14)
    for q in S: m.ball((q * .035, -.225, .035), .022, 'Plain', INK, 10); m.tube([(q * .02, -.22, .07), (q * .07, -.29, .14), (q * .13, -.31, .13)], [.008, .010, .004], 'Plain', (.90, .78, .56), 6)
    m.build(False)
    for q, n in zip(S, 'LR'):
        m = Mesh('MothWing' + n, (q * .04, 0, .02))
        for pts, c in (([(0, -.12), (.20, -.30), (.42, -.26), (.44, -.05), (.24, .06), (0, .04)], (.96, .88, .66)), ([(0, .02), (.22, .05), (.33, .20), (.20, .34), (.05, .18)], (.90, .74, .52))):
            v = [(q * (.04 + a), b, .02 + .03 * a) for a, b in pts]; m.add(v + [(a, b, z - .008) for a, b, z in v], [list(range(len(v)))[::q], [len(v) + i for i in range(len(v))][::-q]], [[(a * 2, b * 2) for a, b, _ in v][::q]] * 2, 'Plain', c); c2 = pts[2]; m.ball((q * (.04 + c2[0] * .66), c2[1] * .66, .042), (.055, .055, .006), 'Plain', (.42, .30, .62), 14)
        m.build(False)
    # doors of the hall
    for kind, w in (('Door', 1.7), ('Wide', 2.2)):
        m = Mesh(kind + 'Frame')  # stands in a wall: opening along x, hall on the -y side
        for q in S:
            x = q * (w / 2 + .10); m.box((x, -.05, 1.24), (.24, .20, 2.48), col=(.40, .17, .14), bev=.03); m.box((x, -.17, 1.30), (.12, .06, 2.0), col=(.54, .25, .18), bev=.02); m.box((x, -.08, .12), (.32, .30, .24), col=(.26, .11, .12), bev=.03); m.box((x, -.08, 2.44), (.34, .32, .14), col=(.54, .25, .18), bev=.03); m.lathe((x, -.20, 2.14), [(.06, 0), (.05, .03), (0, .04)], 'Brass', GOLD, 14, axis=(0, -1, 0))
        m.box((0, -.05, 2.62), (w + .50, .22, .26), col=(.40, .17, .14), bev=.03); m.box((0, -.09, 2.80), (w + .70, .34, .12), col=(.54, .25, .18), bev=.04); m.slab([(-w * .46, 2.86), (w * .46, 2.86)] + [(w * .46 * math.cos(a), 2.88 + .34 * math.sin(a)) for a in np.linspace(0, PI, 15)], -.16, .02, col=(.34, .14, .13), bev=.03); m.ball((0, -.19, 3.04), (.12, .05, .12), 'Brass', GOLD, 16); m.build()
        for q, n in zip(S, 'LR'):
            h = w / 2; m = Mesh(kind + 'Leaf' + n, (q * h, .02, 0)); c = q * h / 2; m.box((c, .02, 1.22), (h - .01, .07, 2.42), col=(.33, .13, .12), bev=.012)
            for z, k in ((.55, .72), (1.55, .95)): m.box((c, -.02, z), (h - .22, .05, k), col=(.46, .20, .15), bev=.03); m.box((c, -.045, z), (h - .38, .04, k - .2), col=(.30, .12, .12), bev=.02)
            for z in (.12, 2.32): m.box((c, -.02, z), (h - .06, .04, .07), 'Brass', GOLD, .012)
            m.ball((q * .10, -.07, 1.12), .045, 'Brass', GOLD, 14); m.lathe((q * .10, -.02, 1.12), [(.07, 0), (.05, .03), (0, .03)], 'Brass', GOLD, 14, axis=(0, -1, 0)); m.build(False)
    for i in range(4): m = Mesh('DoorSign%d' % i); m.box((0, -.19, 2.62), (1.24, .04, .25), 'Brass', GOLD, .02); pic(m, 'door%d' % i, (-.58, -.214, 2.515), (1.16, 0, 0), (0, 0, .21)); m.build(False)
    m = Mesh('Plate'); m.box((0, .008, 0), (.27, .012, .35), 'Plain', (.96, .90, .76), .003); pic(m, 'plate', (-.125, -.001, -.165), (.25, 0, 0), (0, 0, .33)); m.build(False)
    # the three new books, and the marked ones on the moving shelves. same pivot as BookMoon in hall.py
    for name, col, design in (('BookIndex', (.10, .36, .16), 5), ('BookStorm', (.24, .16, .42), 1), ('BookGlass', (.86, .72, .84), 3)) + tuple(('Find%d' % k, (.34, .22, .14), 2) for k in range(3)):
        b = Mesh(name); b.xf.append(lambda p: (p[0], p[1] - .16, p[2] - .23)); book(b, 0, 0, 0, .13, .46, .34, col, design)
        for q in S:
            for z in (.05, .41):
                for y in (.06, .30): b.box((q * .062, y, z), (.02, .065, .065), 'Brass', GOLD, .008)
            c = Vector((q * .066, .18, .23)); fw = Vector((0, 1, 0)); n_ = Vector((q, 0, 0)); on = lambda u, v, k=.008: c + fw * u + UP * v + n_ * k
            b.lathe(c, [(.112, -.004), (.116, .006), (.104, .010), (.098, .002)], 'Brass', GOLD, 28, axis=(q, 0, 0)); b.lathe(c, [(.10, .001), (0, .0015)], 'Plain', tuple(k * .35 for k in col), 28, axis=(q, 0, 0))
            if name == 'BookIndex':
                for k in (-1, 0, 1): b.tube([on(-.062, k * .036), on(.062, k * .036)], .006, 'Brass', GOLD, 6); b.ball(on(-.045 + (k + 1) * .045, k * .036), .015, 'Brass', GOLD, 8)
            elif name == 'BookStorm':
                b.tube([on(-.02, .07), on(-.045, .005), on(.02, .005), on(-.01, -.07)], [.004, .012, .012, .003], 'Brass', GOLD, 8); b.ball(on(.05, -.045), (.006, .018, .014), 'Brass', GOLD, 10); b.tube([on(.066, -.045), on(.066, .03), on(.04, .02)], .005, 'Brass', GOLD, 6)
            elif name == 'BookGlass':
                for k in range(6): a = k * PI / 3; b.ball(on(.045 * math.cos(a), .045 * math.sin(a)), (.010, .024, .024), 'WingGlass', (TINT + [(.2, .85, .4), (.7, .2, .9), (.2, .85, .9)])[k], 12)
            else:
                pic(b, 'mark' + name[-1], on(-.085 * q, -.085, .006), fw * (.17 * q), UP * .17)
        if name[0] == 'F': b.lathe(Vector((0, -.002, .23)), [(.05, 0), (.045, .008), (0, .010)], 'Brass', GOLD, 18, axis=(0, -1, 0)); pic(b, 'mark' + name[-1], (-.055, -.014, .175), (.11, 0, 0), (0, 0, .11))
        b.build(False)
    finish('LibraryFolk')


dict(maze=maze, storm=storm, glass=glass, vault=vault, folk=folk)[PART]()
print('WINGS', PART, 'verts', sum(len(o.data.vertices) for o in sc.objects), flush=True)
json.dump(dict(flames=L['flames'], points=L['points']), open('wings-%s.json' % PART, 'w'))
