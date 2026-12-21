# Midnight dorm room N-312 for level 12, its moving parts and the paper ghosts.
# blender -b -P dorm.py -- room|ghosts      writes Dorm.fbx or Ghosts.fbx into the current folder
# Blender x right, y forward, z up = level (x, z, y). The player sits on the lower bunk at (0, -0.35) with eyes at 1.2.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
S = (-1, 1)
W = 1.8; BK = -2.1; FR = 2.9; CEIL = 2.95
DY0, DY1, DH = -.95, 0.0, 2.05            # corridor door in the left wall, hinged at DY0
GX, GH = .95, 2.2                          # balcony door opening in the front wall
WX0, WY0, WY1, WH = 1.22, -1.3, .3, 2.1   # wardrobe against the right wall
BX, BY0, BY1 = .5, -2.0, 0.0              # bunk bed, head against the back wall
LOW = .48; UP = 1.62
WALL = (.80, .86, .83); WALL2 = (.62, .72, .70); CREAMW = (.93, .91, .84); FRAME = (.30, .47, .72); ALU = (.80, .82, .84); STEEL = (.70, .72, .75)
DOOR = (.62, .40, .24); WARD = (.86, .72, .52); DESKC = (.92, .84, .68); INK = (.05, .035, .07); KRAFT = (.76, .55, .35); WHITE = (.97, .96, .93)
CUT = (.97, .95, .89); BLUSH = (1.0, .52, .62); SHEETG = (.95, .93, 1.0); PURP = (.55, .30, .80)


# ---------- cut card helpers (as in exam.py) ----------
def ell(x, z, rx, rz, n=30, p=1.0): return [(x + rx * math.copysign(abs(math.cos(t)) ** p, math.cos(t)), z + rz * math.copysign(abs(math.sin(t)) ** p, math.sin(t))) for t in (2 * PI * k / n for k in range(n))]
def sym(half): return half + [(-x, z) for x, z in half[::-1] if abs(x) > 1e-6]


def spline(p, k=5, closed=True):
    o = []; n = len(p)
    for i in range(n if closed else n - 1):
        g = (lambda j: p[j % n]) if closed else (lambda j: p[max(0, min(n - 1, j))])
        a, b, c, d = (Vector(g(i + j)) for j in (-1, 0, 1, 2))
        for t in (j / k for j in range(k)): o.append(tuple(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    if not closed: o.append(tuple(p[-1]))
    return o


def soft(p, k=2):
    for _ in range(k): p = [q for a, b in zip(p, p[1:] + p[:1]) for q in ((a[0] * .8 + b[0] * .2, a[1] * .8 + b[1] * .2), (a[0] * .2 + b[0] * .8, a[1] * .2 + b[1] * .8))]
    return p


def rect(x, z, w, h, r=.04): return soft([(x - w / 2, z - h / 2), (x + w / 2, z - h / 2), (x + w / 2, z + h / 2), (x - w / 2, z + h / 2)], 2) if r else [(x - w / 2, z - h / 2), (x + w / 2, z - h / 2), (x + w / 2, z + h / 2), (x - w / 2, z + h / 2)]
def turn(p, a, x=0, z=0): return [(x + (q[0] - x) * math.cos(a) - (q[1] - z) * math.sin(a), z + (q[0] - x) * math.sin(a) + (q[1] - z) * math.cos(a)) for q in p]


def stroke(pts, r):
    pts = [Vector(p) for p in pts]; a, b = [], []; n = len(pts)
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized(); w = r[i] if hasattr(r, '__len__') else r; q = Vector((-d[1], d[0])) * w; a.append(tuple(p - q)); b.append(tuple(p + q))
    return a + b[::-1]


def grow(p, r):
    n = len(p); o = []
    for i in range(n):
        a, b, c = Vector(p[i - 1]), Vector(p[i]), Vector(p[(i + 1) % n]); u = (b - a).normalized(); w = (c - b).normalized(); m = Vector((u[1] + w[1], -u[0] - w[0]))
        m = m.normalized() if m.length > 1e-6 else Vector((u[1], -u[0])); o.append(tuple(b + m * min(2.2, 1 / max(.4, m.dot(Vector((u[1], -u[0]))))) * r))
    return o


def crosses(v):
    m = len(v)
    if m < 4: return False
    c = lambda p, q, r: (q[0] - p[0]) * (r[1] - p[1]) - (q[1] - p[1]) * (r[0] - p[0])
    return any(c(v[i], v[(i + 1) % m], v[j]) * c(v[i], v[(i + 1) % m], v[(j + 1) % m]) < -1e-14 and c(v[j], v[(j + 1) % m], v[i]) * c(v[j], v[(j + 1) % m], v[(i + 1) % m]) < -1e-14
               for i in range(m) for j in range(i + 2, m) if (j + 1) % m != i)


def card(m, p, y, col, mat='Paper', t=.028, rim=.018, grad=.17, den=.42, cut=CUT):
    if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(p, p[1:] + p[:1])) < 0: p = p[::-1]
    lo = min(q[1] for q in p); hi = max(q[1] for q in p); n = len(p); big = grow(p, rim) if rim else p
    while rim and crosses(big):
        rim = rim * .5 if rim > .003 else 0; big = grow(p, rim) if rim else p
    tone = lambda v: tuple(c * (1 - grad + grad * 1.35 * (v[2] - lo) / max(hi - lo, .01)) for c in col)
    if rim or t > .004:
        v = [(q[0], y, q[1]) for q in big] + [(q[0], y + t, q[1]) for q in big]
        fs = [list(range(n)), list(range(2 * n - 1, n - 1, -1))] + [[i, i + n, (i + 1) % n + n, (i + 1) % n] for i in range(n)]
        m.add(v, fs, [[(v[i][0] * den, v[i][2] * den) for i in q] for q in fs], 'Paper', cut if rim else col)
    m.add([(q[0], y - .007, q[1]) for q in p], [list(range(n))], [[(q[0] * den, q[1] * den) for q in p]], mat, tone)


def ink(m, p, y, col, t=.006, rim=.012, grad=.12, mat='Print'): card(m, p, y, col, mat, t, rim, grad, .9, INK)
def dot(m, p, y, col, grad=0): card(m, p, y, col, 'Print', .003, 0, grad, .9)
def glow(m, p, y, col): card(m, p, y, col, 'Glow', .003, 0, 0, .9)
def back(m, p, col, y=.040, grad=.10): card(m, p, y, col, 'Print', .003, 0, grad, .9)


def line(m, pts, w, y, col=INK):
    q = stroke(pts, w)
    if not crosses(q): dot(m, q, y, col); return
    for a, b in zip(pts, pts[1:]): dot(m, stroke([a, b], w), y, col)


def done(m, flat=True, still=False):
    o = m.build(still)
    if flat: o['flat'] = 1
    return o


def standee(m, outline, y=.016):
    for r in (.03, .018, .009, 0):
        g = grow(outline, r) if r else outline
        if not crosses(g): break
    card(m, g, y, KRAFT, 'Kraft', t=.016, rim=0, grad=.06)


def star(x, z, r, k=.45, n=5, a0=PI / 2): return [(x + (r if i % 2 == 0 else r * k) * math.cos(a0 + PI * i / n), z + (r if i % 2 == 0 else r * k) * math.sin(a0 + PI * i / n)) for i in range(2 * n)]


# ---------------------------------------------------------------- the room
def quad(m, o, u, v, nu, nv, col, mat='Paint', uvs=None):
    L_ = Vector(u).length; H_ = Vector(v).length
    m.grid(o, u, v, nu, nv, mat, col, uvs or (L_ / 2.0, H_ / 2.0))


def room():
    m = Mesh('Room')
    m.grid((-W, BK, 0), (2 * W, 0, 0), (0, FR - BK, 0), 6, 8, 'Vinyl', (1, 1, 1), (2 * W / .6, (FR - BK) / .6))
    m.grid((-W, BK, CEIL), (2 * W, 0, 0), (0, FR - BK, 0), 4, 5, 'Paint', CREAMW, (2, 2.5))
    def wall(o, u, h0, h1, nu=3):
        quad(m, Vector(o) + Vector((0, 0, h0)), u, (0, 0, h1 - h0), nu, 2, WALL)
    # skirting along every wall
    def skirt(a, b):
        a, b = Vector(a), Vector(b); c = (a + b) / 2; d = b - a; L_ = d.length
        m.box((c.x, c.y, .045), (max(abs(d.x), .02), max(abs(d.y), .02), .09), 'Wood', (.48, .32, .20), .006)
    # left wall with the door
    wall((-W, BK, 0), (0, DY0 - BK, 0), 0, CEIL); wall((-W, DY1, 0), (0, FR - DY1, 0), 0, CEIL, 4); wall((-W, DY0, 0), (0, DY1 - DY0, 0), DH, CEIL, 1)
    skirt((-W + .01, BK, 0), (-W + .01, DY0, 0)); skirt((-W + .01, DY1, 0), (-W + .01, FR, 0))
    # front wall with the balcony door
    wall((-W, FR, 0), (W - GX, 0, 0), 0, CEIL, 1); wall((GX, FR, 0), (W - GX, 0, 0), 0, CEIL, 1); wall((-GX, FR, 0), (2 * GX, 0, 0), GH, CEIL, 2)
    skirt((-W, FR - .01, 0), (-GX, FR - .01, 0)); skirt((GX, FR - .01, 0), (W, FR - .01, 0))
    # right and back walls
    wall((W, FR, 0), (0, BK - FR, 0), 0, CEIL, 5); wall((W, BK, 0), (-2 * W, 0, 0), 0, CEIL, 4)
    skirt((W - .01, BK, 0), (W - .01, FR, 0)); skirt((-W, BK + .01, 0), (W, BK + .01, 0))
    # a painted band at shoulder height, old dorm style
    for a, b in (((-W + .006, BK), (-W + .006, DY0)), ((-W + .006, DY1), (-W + .006, FR)), ((W - .006, BK), (W - .006, FR)), ((-W, BK + .006), (W, BK + .006)), ((-W, FR - .006), (-GX, FR - .006)), ((GX, FR - .006), (W, FR - .006))):
        a, b = Vector(a), Vector(b); c = (a + b) / 2; d = b - a
        m.box((c.x, c.y, 1.0), (max(abs(d.x), .012), max(abs(d.y), .012), .05), 'Paint', WALL2, .004)
    # door frame and switch, balcony frame and sill
    for y in (DY0 - .04, DY1 + .04): m.box((-W + .02, y, DH / 2), (.06, .08, DH), 'Wood', (.52, .34, .20), .01)
    m.box((-W + .02, (DY0 + DY1) / 2, DH + .04), (.06, DY1 - DY0 + .16, .08), 'Wood', (.52, .34, .20), .01)
    m.box((-W + .012, .32, 1.25), (.02, .08, .12), 'Plain', (.92, .90, .86), .008); m.box((-W + .025, .32, 1.27), (.01, .03, .04), 'Plain', (.80, .78, .74), .004)
    for x in (-GX - .03, GX + .03): m.box((x, FR, GH / 2), (.06, .14, GH), 'Steel', ALU, .01)
    m.box((0, FR, GH + .03), (2 * GX + .12, .14, .06), 'Steel', ALU, .01); m.box((0, FR, .02), (2 * GX + .12, .16, .04), 'Steel', ALU, .006)
    # ceiling: fluorescent lamp (off), smoke detector, cornice
    m.box((0, .6, CEIL - .04), (1.25, .22, .06), 'Plain', (.94, .94, .92), .02); m.tube([(-.55, .6, CEIL - .09), (.55, .6, CEIL - .09)], .016, 'Plain', (.90, .92, .95), 10)
    m.lathe((.9, -1.2, CEIL), [(0, 0), (.07, 0), (.07, -.025), (.05, -.04), (0, -.04)], 'Plain', WHITE, 14)
    for x in S: m.box((x * (W - .03), (FR + BK) / 2, CEIL - .03), (.06, FR - BK, .06), 'Paint', CREAMW, .01)
    for y in (BK + .03, FR - .03): m.box((0, y, CEIL - .03), (2 * W, .06, .06), 'Paint', CREAMW, .01)
    m.build()


def corridor():
    m = Mesh('Corridor'); X0 = -3.6
    m.grid((X0, -3.2, 0), (-W - X0, 0, 0), (0, 5.4, 0), 2, 4, 'Vinyl', (.85, .85, .85), (3, 9))
    quad(m, (X0, 2.2, 0), (0, -5.4, 0), (0, 0, CEIL), 3, 2, (.86, .80, .66))
    quad(m, (-W - .02, -3.2, 0), (0, 5.4, 0), (0, 0, CEIL), 3, 2, (.86, .80, .66))
    m.grid((X0, -3.2, CEIL), (-W - X0, 0, 0), (0, 5.4, 0), 1, 3, 'Paint', CREAMW)
    for y in (-3.2, 2.2): quad(m, (X0, y, 0), (-W - X0, 0, 0), (0, 0, CEIL), 1, 1, (.80, .74, .60))
    m.box((X0 + .02, -.5, 1.4), (.03, 1.2, .8), 'Cork', (1, 1, 1), .01)
    m.box((-2.7, -.45, CEIL - .05), (.5, .18, .06), 'Plain', (.98, .95, .86), .02)
    m.build()


def balcony():
    m = Mesh('Balcony'); Y1 = 4.05
    m.box((0, (FR + Y1) / 2, -.06), (2 * W, Y1 - FR, .08), 'Tile', (.80, .80, .78), .01, den=.9)
    m.box((0, Y1 - .08, .30), (2 * W, .16, .60), 'Paint', (.82, .80, .74), .015)
    m.box((0, Y1 - .08, 1.06), (2 * W, .14, .05), 'Steel', ALU, .01)
    for x in np.linspace(-W + .1, W - .1, 15): m.tube([(x, Y1 - .08, .6), (x, Y1 - .08, 1.04)], .012, 'Steel', ALU, 6)
    m.tube([(-W, Y1 - .08, .82), (W, Y1 - .08, .82)], .012, 'Steel', ALU, 6)
    for x in S: m.box((x * (W + .06), (FR + Y1) / 2, CEIL / 2), (.12, Y1 - FR, CEIL), 'Paint', (.78, .76, .70), .02)
    m.box((0, (FR + Y1) / 2, CEIL + .04), (2 * W + .2, Y1 - FR + .1, .08), 'Paint', (.74, .72, .66), .02)
    # outside face of the front wall
    quad(m, (-W, FR + .07, 0), (W - GX, 0, 0), (0, 0, CEIL), 1, 2, (.80, .78, .72)); quad(m, (GX, FR + .07, 0), (W - GX, 0, 0), (0, 0, CEIL), 1, 2, (.80, .78, .72))
    quad(m, (-GX, FR + .07, GH + .06), (2 * GX, 0, 0), (0, 0, CEIL - GH - .06), 2, 1, (.80, .78, .72))
    # laundry pole with shirts and socks drying
    m.tube([(-W + .1, 3.62, 2.2), (W - .1, 3.62, 2.2)], .016, 'Steel', ALU, 8)
    rnd = random.Random(12)
    for x, col, kind in ((-1.25, (.95, .62, .40), 'tee'), (-.55, (.50, .70, .90), 'tee'), (.35, (.98, .96, .92), 'towel'), (1.1, (.62, .82, .55), 'tee'), (1.5, (.95, .85, .40), 'sock')):
        m.tube([(x, 3.62, 2.22), (x, 3.62, 2.12)], .005, 'Steel', STEEL, 5)
        m.tube([(x - .2, 3.62, 2.0), (x, 3.62, 2.12), (x + .2, 3.62, 2.0), (x - .2, 3.62, 2.0)], .005, 'Steel', STEEL, 5, caps=False)
        if kind == 'tee':
            m.box((x, 3.62, 1.68), (.40, .03, .62), 'Cloth', col, .02, rot=(0, 0, rnd.uniform(-.06, .06)))
            for q in S: m.box((x + q * .27, 3.62, 1.9), (.18, .03, .18), 'Cloth', col, .02, rot=(0, q * .5, 0))
        elif kind == 'towel': m.box((x, 3.62, 1.62), (.42, .02, .74), 'Cloth', col, .01)
        else:
            for q in S: m.box((x + q * .07, 3.62, 1.86), (.07, .02, .26), 'Cloth', col, .01)
    m.lathe((-1.45, 3.7, -.02), [(0, 0), (.16, 0), (.20, .30), (.17, .31), (0, .28)], 'Plain', (.62, .36, .24), 14)
    for k in range(7):
        a = k * 2 * PI / 7; m.box((-1.45 + .1 * math.cos(a), 3.7 + .1 * math.sin(a), .48), (.05, .02, .36), 'Plain', (.30, .55, .28), .01, rot=(math.cos(a) * .4, math.sin(a) * .4, a))
    m.box((1.35, 3.6, .05), (.12, .28, .1), 'Plain', (.30, .32, .40), .03); m.box((1.5, 3.62, .05), (.12, .28, .1), 'Plain', (.30, .32, .40), .03)
    m.build()
    s = Mesh('Night_Sky'); s.grid((-16, 15, -7), (32, 0, 0), (0, 0, 20), 8, 4, 'NightSky', (1, 1, 1), (1, 1)); done(s)
    s = Mesh('Dawn_Sky'); s.grid((-16, 15, -7), (32, 0, 0), (0, 0, 20), 8, 4, 'DawnSky', (1, 1, 1), (1, 1)); done(s)


def balcony_door():
    m = Mesh('Frame')
    # fixed left panel
    for x in (-GX + .02, -.02): m.box((x, FR - .02, GH / 2), (.04, .05, GH - .02), 'Steel', ALU, .006)
    for z in (.05, GH - .03, 1.0): m.box((-GX / 2, FR - .02, z), (GX, .05, .05), 'Steel', ALU, .006)
    # curtain rail
    m.tube([(-1.35, FR - .14, 2.36), (1.35, FR - .14, 2.36)], .014, 'Steel', STEEL, 8)
    for x in (-1.35, 1.35): m.box((x, FR - .07, 2.36), (.03, .14, .03), 'Steel', STEEL, .004)
    m.build()
    s = Mesh('Slide', (GX / 2, FR + .03, 0))
    for x in (.02, GX - .02): s.box((x, FR + .03, GH / 2), (.04, .05, GH - .02), 'Steel', ALU, .006)
    for z in (.05, GH - .03, 1.0): s.box((GX / 2, FR + .03, z), (GX, .05, .05), 'Steel', ALU, .006)
    s.box((.07, FR - .005, 1.05), (.025, .02, .22), 'Steel', STEEL, .006)
    s.build(False)
    for name, x0, x1 in (('Curtain_L', -1.32, -.42), ('Curtain_R', .42, 1.32)):
        c = Mesh(name, ((x0 + x1) / 2, FR - .14, 2.36)); q = -1 if x0 < 0 else 1
        def wave(p, s_, t, x0=x0, x1=x1):
            return Vector((p.x, p.y + .055 * math.sin(s_ * 9 * PI) * (1 + .3 * t) - .04 * t * t, p.z))
        c.grid((x0, FR - .14, .08), (x1 - x0, 0, 0), (0, 0, 2.26), 26, 6, 'Curtain', (1, 1, 1), (2.2, 2.4), fn=wave)
        for k in range(9): c.tube([(x0 + (x1 - x0) * k / 8, FR - .14, 2.30), (x0 + (x1 - x0) * k / 8, FR - .14, 2.37)], .007, 'Steel', STEEL, 5)
        c.build(False)


def door():
    d = Mesh('Door_Leaf', (-W + .03, DY0, 0)); L_ = DY1 - DY0 - .02; cy = (DY0 + DY1) / 2
    d.box((-W + .03, cy, DH / 2 + .016), (.045, L_, DH - .03), 'Wood', DOOR, .01)
    for z0, z1 in ((.25, .95), (1.15, 1.85)):
        for x in (-W + .006, -W + .054): d.box((x, cy, (z0 + z1) / 2), (.006, L_ - .2, z1 - z0), 'Wood', tuple(c * .85 for c in DOOR), .004)
    # lever handle on both sides near the free edge, a hook with a towel, the dorm rules on the room side
    for x, q in ((-W + .075, 1), (-W - .015, -1)):
        d.box((x, DY1 - .09, 1.0), (.03, .03, .06), 'Steel', STEEL, .006); d.box((x + q * .02, DY1 - .16, 1.0), (.02, .14, .02), 'Steel', STEEL, .006)
    d.grid((-W + .058, cy - .25, 1.25), (0, .5, 0), (0, 0, .7), 1, 1, 'DormPoster', (1, 1, 1), (.5, .5), uvo=(0, .5))
    d.box((-W + .07, cy - .25, 1.75), (.03, .04, .04), 'Steel', STEEL, .006)
    d.box((-W + .09, cy - .25, 1.35), (.025, .3, .7), 'Cloth', (.95, .55, .45), .02)
    d.build(False)
    # light leaking under the door and the plate outside
    g = Mesh('Door_Gap'); g.grid((-W - .07, DY0, .002), (0, DY1 - DY0, 0), (0, 0, .03), 4, 1, 'Glow', (1, .74, .40), (1, 1)); done(g)


def wardrobe():
    m = Mesh('Wardrobe'); D = W - WX0; cy = (WY0 + WY1) / 2; L_ = WY1 - WY0
    m.box((W - .02, cy, WH / 2), (.04, L_, WH), 'Wood', WARD, .01)
    for y in (WY0 + .02, WY1 - .02): m.box((WX0 + D / 2, y, WH / 2), (D, .04, WH), 'Wood', WARD, .01)
    m.box((WX0 + D / 2, cy, WH - .02), (D, L_, .04), 'Wood', WARD, .01); m.box((WX0 + D / 2, cy, .05), (D, L_, .10), 'Wood', tuple(c * .8 for c in WARD), .01)
    m.box((WX0 + D / 2, cy, WH + .02), (D + .06, L_ + .06, .04), 'Wood', tuple(c * .85 for c in WARD), .01)
    m.box((W - .08, cy, 1.0), (.10, L_ - .08, 1.9), 'Wood', (.30, .22, .18), .01)  # dark inside back
    m.tube([(WX0 + D / 2 + .05, WY0 + .04, 1.85), (WX0 + D / 2 + .05, WY1 - .04, 1.85)], .014, 'Steel', STEEL, 8)
    rnd = random.Random(5)
    for k, y in enumerate(np.linspace(WY0 + .2, WY1 - .2, 6)):
        col = rnd.choice(((.30, .36, .55), (.80, .80, .78), (.55, .30, .30), (.25, .45, .42), (.86, .74, .46)))
        m.tube([(WX0 + .32, y, 1.85), (WX0 + .32, y, 1.80)], .005, 'Steel', STEEL, 5)
        m.tube([(WX0 + .32, y - .18, 1.70), (WX0 + .32, y, 1.80), (WX0 + .32, y + .18, 1.70)], .006, 'Steel', STEEL, 5, caps=False)
        m.box((WX0 + .32, y, 1.30 - .1 * (k % 2)), (.10, .38, .78 + .2 * (k % 2)), 'Cloth', col, .03)
    # suitcase and a box on top, small mirror strip on the side
    m.box((WX0 + .28, WY0 + .45, WH + .2), (.38, .62, .34), 'Plain', (.62, .30, .36), .05)
    m.box((WX0 + .30, WY1 - .35, WH + .14), (.40, .44, .22), 'Corr', (.86, .64, .42), .01)
    m.build()
    for name, h in (('Ward_L', WY0), ('Ward_R', WY1)):
        d = Mesh(name, (WX0, h, 0)); q = 1 if h == WY0 else -1; y0 = h + q * .01; y1 = cy - q * .005; c_ = (y0 + y1) / 2
        d.box((WX0 - .012, c_, WH / 2 + .05), (.025, abs(y1 - y0), WH - .12), 'Wood', WARD, .008)
        d.box((WX0 - .028, c_, WH / 2 + .05), (.006, abs(y1 - y0) - .14, WH - .4), 'Wood', tuple(c * .9 for c in WARD), .004)
        d.box((WX0 - .04, y1 - q * .06, 1.05), (.025, .025, .22), 'Steel', STEEL, .008)
        d.build(False)


def bunk():
    m = Mesh('Bunk')
    for x in S:
        for y in (BY0, BY1): m.box((x * BX, y, 1.06), (.05, .05, 2.12), 'Steel', FRAME, .012)
        for z in (.28, 1.58): m.box((x * BX, (BY0 + BY1) / 2, z), (.04, BY1 - BY0, .07), 'Steel', FRAME, .01)
        m.tube([(x * BX, BY0, 1.97), (x * BX, -.55, 1.97)], .016, 'Steel', FRAME, 8)
        m.tube([(x * BX, -.55, 1.62), (x * BX, -.55, 2.0)], .016, 'Steel', FRAME, 8)
    for y in (BY0, BY1):
        for z in (.28, 1.58): m.box((0, y, z), (2 * BX, .04, .07), 'Steel', FRAME, .01)
    m.box((0, BY0, .62), (2 * BX, .03, .52), 'Wood', (.78, .62, .44), .01); m.box((0, BY0, 1.84), (2 * BX, .03, .36), 'Wood', (.78, .62, .44), .01)
    m.tube([(-BX, BY1, 1.97), (-.1, BY1, 1.97)], .016, 'Steel', FRAME, 8)
    # lower deck: board, gingham mattress and pillow with a plush bear
    m.box((0, (BY0 + BY1) / 2, .31), (2 * BX - .04, BY1 - BY0 - .04, .03), 'Wood', (.80, .66, .48), .006)
    m.box((0, (BY0 + BY1) / 2, .40), (2 * BX - .06, BY1 - BY0 - .06, .16), 'Sheet', (1, 1, 1), .05, den=.9)
    m.box((0, -1.78, .54), (.62, .34, .12), 'Cloth', (.96, .94, .88), .055, den=1.2)
    m.ball((-.18, -1.72, .70), (.11, .09, .12), 'Plain', (.62, .42, .26), 16); m.ball((-.18, -1.74, .86), .085, 'Plain', (.66, .46, .28), 16)
    for q in S: m.ball((-.18 + q * .06, -1.74, .94), .03, 'Plain', (.58, .38, .22), 10)
    m.ball((-.18, -1.815, .84), (.035, .02, .03), 'Plain', (.90, .80, .66), 10); m.ball((-.18, -1.835, .85), .01, 'Plain', INK, 8)
    # upper deck: slats seen from below, glow stars stuck on them, a ladder at the foot
    for y in np.arange(BY0 + .08, BY1 - .04, .14): m.box((0, y, 1.62), (2 * BX - .04, .08, .022), 'Wood', (.82, .68, .48), .004)
    for y in (-1.92, -1.58): m.box((-BX - .03, y, 1.25), (.03, .03, 1.7), 'Steel', FRAME, .008)  # ladder by the head, out of the way
    for z in (.78, 1.08, 1.38, 1.80): m.box((-BX - .03, -1.75, z), (.025, .34, .025), 'Steel', FRAME, .006)
    # clip lamp on the upper rail and a phone charging from the wall socket
    m.lathe((-.42, -.6, 1.99), [(0, 0), (.04, 0), (.06, -.07), (0, -.06)], 'Plain', (.95, .80, .30), 12)
    m.tube([(-.6, -1.9, .35), (-.55, -1.7, .45), (-.47, -1.55, .49)], .004, 'Plain', WHITE, 5)
    m.box((-.40, -1.45, .495), (.07, .14, .01), 'Plain', (.12, .12, .16), .004)
    m.build()
    s = Mesh('Stars')
    for k, (x, y, r) in enumerate(((-.3, -.3, .05), (.25, -.55, .04), (-.05, -.85, .06), (.3, -1.1, .035), (-.32, -1.25, .045), (.12, -1.45, .05), (-.15, -1.7, .04), (.35, -.25, .03), (.05, -.15, .03))):
        pts = star(x, y, r, a0=k)
        s.add([(p[0], p[1], 1.605) for p in pts], [list(range(len(pts)))[::-1]], [[(0, 0)] * len(pts)], 'Glow', (.70, 1.0, .72))
    moon = [(-.3 + .075 * math.cos(t), -.7 + .075 * math.sin(t)) for t in np.linspace(.9, 2 * PI - .9, 16)] + [(-.27 + .058 * math.cos(t), -.7 + .058 * math.sin(t)) for t in np.linspace(2 * PI - 1.05, 1.05, 12)]
    s.add([(p[0], p[1], 1.605) for p in moon], [list(range(len(moon)))[::-1]], [[(0, 0)] * len(moon)], 'Glow', (.95, 1.0, .60))
    done(s)
    u = Mesh('Upper_Mattress', (0, -1.0, 1.66))
    u.box((0, (BY0 + BY1) / 2, 1.71), (2 * BX - .06, BY1 - BY0 - .06, .14), 'Sheet', (1.0, .86, .90), .05, den=.9)
    u.box((0, -1.78, 1.83), (.6, .32, .10), 'Cloth', (.94, .86, .92), .05, den=1.2)
    def lump(p, s_, t): return Vector((p.x, p.y, p.z + .10 * math.sin(s_ * PI) * math.sin(t * PI * 2) ** 2 + .04 * math.sin(s_ * 11)))
    u.grid((-BX + .02, -1.3, 1.79), (2 * BX - .04, 0, 0), (0, 1.0, 0), 10, 10, 'Quilt', (.90, .80, 1.0), (1.2, 1.2), fn=lump)
    u.grid((BX - .02, -1.3, 1.79), (0, 0, -.38), (0, 1.0, 0), 4, 10, 'Quilt', (.90, .80, 1.0), (.6, 1.2))
    u.build(False)
    # the quilt over the player's lap and the edge of the mattress
    q = Mesh('Quilt')
    def lap(p, s_, t):
        h = .07 + .10 * math.exp(-((s_ - .5) / .28) ** 2) * math.exp(-((t - .45) / .3) ** 2) + .025 * math.sin(s_ * 13 + t * 5) + .02 * math.sin(t * 17)
        return Vector((p.x, p.y, p.z + h))
    q.grid((-BX + .03, -1.05, LOW), (2 * BX - .06, 0, 0), (0, 1.05, 0), 14, 14, 'Quilt', (1, 1, 1), (1.4, 1.4), fn=lap)
    def drop(p, s_, t): return Vector((p.x, p.y + .03 * math.sin(s_ * 14), p.z))
    q.grid((-BX + .03, .02, LOW + .07), (2 * BX - .06, 0, 0), (0, 0, -.30), 14, 3, 'Quilt', (1, 1, 1), (1.4, .4), fn=drop)
    q.build()


def desks():
    m = Mesh('Desks')
    for side in S:
        x0 = side * W; xi = side * (W - .62); y0, y1 = (1.0, 2.86) if side < 0 else (.65, 2.86); cx = (x0 + xi) / 2; cy = (y0 + y1) / 2
        m.box((cx, cy, .755), (.62, y1 - y0, .035), 'Desk', DESKC, .01, den=.6)
        for y in (y0 + .04, y1 - .04): m.box((xi + side * .03, y, .37), (.04, .04, .74), 'Steel', STEEL, .008)
        m.box((cx, y1 - .28, .38), (.58, .44, .70), 'Wood', (.86, .80, .70), .012)
        for z in (.58, .30): m.box((xi + side * -.002, y1 - .28, z), (.012, .40, .2), 'Wood', (.80, .74, .64), .006); m.box((xi - side * .012, y1 - .28, z + .05), (.02, .12, .02), 'Steel', STEEL, .004)
        for z in (1.30, 1.68): m.box((x0 - side * .14, cy, z), (.28, y1 - y0, .025), 'Wood', (.82, .70, .54), .006)
        rnd = random.Random(7 + side)
        for z, run in ((1.315, .75), (1.695, .35)):
            y = y0 + .1 if side < 0 else y1 - .1 - run
            end = y + run
            while y < end:
                t = rnd.uniform(.03, .07); h = rnd.uniform(.20, .30)
                book(m, x0 - side * .26, y + t / 2, z + .0, t, h, .2, rnd.choice(PAL), rnd.randrange(7), rot=Matrix.Rotation(-side * PI / 2, 3, 'Z')); y += t + .004
                if rnd.random() < .08: y += .12
        # chair: round stool with a back
        sx = side * (W - .85); sy = cy - .1
        m.lathe((sx, sy, 0), [(0, 0), (.22, 0), (.22, .02), (.03, .05), (.025, .44), (0, .44)], 'Steel', STEEL, 12)
        m.lathe((sx, sy, .44), [(0, 0), (.21, 0), (.22, .05), (.2, .07), (0, .07)], 'Plain', (.30, .55, .70) if side < 0 else (.85, .40, .40), 18)
    # left desk: laptop, lamp, cup noodles, mug, alarm clock, cactus, tissues
    m.box((-1.45, 1.75, .785), (.30, .40, .025), 'Plain', (.70, .72, .76), .008); m.box((-1.45, 1.75, .80), (.12, .1, .002), 'Plain', (.95, .50, .60), .001)
    m.lathe((-1.62, 2.55, .775), [(0, 0), (.08, 0), (.08, .02), (.02, .03), (0, .03)], 'Plain', (.95, .82, .30), 14)
    m.tube([(-1.62, 2.55, .80), (-1.55, 2.45, 1.10), (-1.42, 2.40, 1.18)], .012, 'Plain', (.95, .82, .30), 8)
    m.lathe((-1.40, 2.40, 1.12), [(0, 0), (.08, .02), (.05, .08), (0, .08)], 'Plain', (.95, .82, .30), 14, axis=(.6, 0, -.8))
    m.lathe((-1.30, 2.2, .773), [(0, 0), (.05, 0), (.065, .10), (.068, .11), (0, .11)], 'Plain', (.96, .94, .90), 14); m.box((-1.30, 2.2, .885), (.14, .14, .004), 'Plain', (.86, .30, .22), .001)
    m.lathe((-1.62, 1.3, .773), [(0, 0), (.04, 0), (.042, .09), (0, .09)], 'Plain', (.40, .62, .80), 12)
    for k in range(3): m.tube([(-1.62 + .01 * k, 1.3, .80), (-1.62 + .015 * k, 1.29, .92)], .004, 'Plain', ((.9, .3, .3), (.3, .3, .9), (.2, .7, .3))[k], 5)
    m.box((-1.30, 1.25, .815), (.16, .07, .085), 'Plain', (.18, .20, .24), .015)  # alarm clock body, its digits are drawn in Unity
    m.lathe((-1.62, 2.05, .773), [(0, 0), (.05, 0), (.045, .06), (0, .06)], 'Plain', (.80, .50, .36), 10); m.ball((-1.62, 2.05, .88), (.035, .035, .06), 'Plain', (.36, .62, .36), 10)
    m.box((-1.62, 1.55, .815), (.12, .22, .09), 'Plain', (.80, .88, .95), .01)
    # right desk: little fan, kettle, snack bag, a frog figurine, the mirror
    m.lathe((1.5, 2.55, .773), [(0, 0), (.08, 0), (.08, .02), (.02, .03), (.015, .25), (0, .25)], 'Plain', (.92, .94, .95), 12)
    m.lathe((1.45, 2.53, 1.03), [(0, 0), (.13, 0), (.13, .03), (0, .03)], 'Plain', (.70, .86, .94), 20, axis=(-1, -.2, 0))
    m.lathe((1.55, 1.9, .773), [(0, 0), (.08, 0), (.085, .16), (.05, .2), (0, .2)], 'Shiny', (.85, .86, .88), 14)
    m.box((1.40, 1.35, .82), (.12, .22, .10), 'Plain', (.95, .45, .25), .03); m.ball((1.6, 1.05, .82), (.05, .04, .05), 'Plain', (.45, .78, .36), 12)
    m.box((W - .02, 1.75, 1.05), (.02, .30, .40), 'Shiny', (.80, .86, .90), .01)
    # back wall: shoe rack and laundry basket on the left, mini fridge and bin on the right
    m.box((-1.25, BK + .2, .30), (.8, .32, .03), 'Wood', (.70, .54, .36), .006); m.box((-1.25, BK + .2, .05), (.8, .32, .03), 'Wood', (.70, .54, .36), .006)
    for x in (-1.6, -.9): m.box((x, BK + .2, .18), (.03, .32, .3), 'Wood', (.70, .54, .36), .006)
    for x, c in ((-1.45, (.30, .32, .40)), (-1.1, (.95, .95, .95))): m.box((x, BK + .2, .38), (.14, .28, .1), 'Plain', c, .03)
    m.lathe((-1.3, BK + .3, 0), [(0, 0), (.20, 0), (.22, .38), (0, .38)], 'Plain', (.55, .75, .85), 14)
    m.box((1.25, BK + .28, .43), (.50, .50, .86), 'Plain', (.95, .96, .96), .04); m.box((1.0, BK + .45, .55), (.02, .03, .2), 'Steel', STEEL, .006)
    for k, c in enumerate(((.95, .40, .40), (.40, .70, .95), (.95, .85, .30))): m.box((.998, BK + .2 + k * .1, .7 - k * .07), (.006, .06, .06), 'Plain', c, .01)
    m.lathe((1.6, BK + .5, 0), [(0, 0), (.13, 0), (.15, .32), (0, .32)], 'Plain', (.55, .55, .58), 12)
    m.lathe((1.25, BK + .28, .86), [(0, 0), (.07, 0), (.06, .14), (0, .14)], 'Plain', (.62, .80, .72), 12)
    # floor: slippers by the bed, a backpack against the bunk
    for k, (x, y) in enumerate(((-.70, -.1), (-.72, .1))): m.box((x, y, .02), (.11, .26, .04), 'Plain', (.42, .62, .86), .03, rot=(0, 0, .2 - k * .3))
    m.box((.75, -1.7, .22), (.30, .20, .44), 'Cloth', (.35, .42, .30), .07)
    # posters: calendar over the left desk, the cat poster over the right desk, a band poster on the back wall
    m.grid((-W + .01, 1.95, 1.85), (0, .7, 0), (0, 0, .7), 1, 1, 'DormPoster', (1, 1, 1), (.5, .5), uvo=(0, 0))
    m.grid((W - .01, 1.65, 1.85), (0, -.7, 0), (0, 0, .7), 1, 1, 'DormPoster', (1, 1, 1), (.5, .5), uvo=(.5, 0))
    m.grid((1.5, BK + .01, 1.40), (-.75, 0, 0), (0, 0, .75), 1, 1, 'DormPoster', (1, 1, 1), (.5, .5), uvo=(.5, .5))
    m.build()


def torch():
    t = Mesh('Torch', (0, 0, 0))
    t.lathe((0, 0, 0), [(0, -.12), (.021, -.12), (.022, -.11), (.022, .02), (.030, .05), (.034, .075), (.034, .085), (.030, .085), (0, .08)], 'Shiny', (.98, .78, .18), 18, axis=(0, 1, 0))
    t.lathe((0, 0, 0), [(.0345, .06), (.037, .062), (.037, .085), (.0345, .087)], 'Rubber', (.12, .12, .14), 18, axis=(0, 1, 0))
    t.lathe((0, -.12, 0), [(0, 0), (.022, 0), (.020, -.012), (0, -.014)], 'Rubber', (.12, .12, .14), 14, axis=(0, 1, 0))
    t.box((0, -.03, .023), (.014, .03, .008), 'Rubber', (.16, .40, .70), .003)
    for k in range(3): t.box((0, -.085 + k * .016, .0215), (.010, .010, .004), 'Plain', (.20, .20, .22), .002)
    t.build(False)
    for k in range(3):
        l = Mesh(f'Torch_Led{k}', (0, -.085 + k * .016, .024)); l.box((0, -.085 + k * .016, .024), (.008, .008, .003), 'Glow', (.40, 1.0, .50), .001); done(l)
    g = Mesh('Torch_Lens', (0, .086, 0)); g.lathe((0, .084, 0), [(0, 0), (.030, 0), (0, .002)], 'Glow', (1.0, .96, .80), 18, axis=(0, 1, 0)); done(g)
    h = Mesh('Torch_Hand', (0, 0, 0)); SK = (.98, .82, .68); PJ = (.55, .70, .92)
    h.ball((.0, -.03, -.012), (.042, .060, .036), 'Plain', SK, 16)
    for k in range(4): h.tube([(.035, -.065 + k * .021, -.01), (.04, -.06 + k * .021, .022), (.018, -.058 + k * .021, .036)], .0115, 'Plain', SK, 8)
    h.tube([(-.035, -.02, .0), (-.038, .0, .025), (-.02, .01, .034)], .012, 'Plain', SK, 8)
    h.tube([(.0, -.07, -.02), (.0, -.30, -.07)], [.045, .055], 'Cloth', PJ, 14)
    for k in range(5): h.tube([(.0, -.10 - k * .045, -.026 - k * .009), (.0, -.12 - k * .045, -.03 - k * .009)], .0565, 'Cloth', (.95, .96, .98), 14)
    h.build(False)


# ---------------------------------------------------------------- the paper ghosts (front faces -y, feet at z 0)
def ghost_line(h, wb, wm, wt, scal=4, lift=.07):
    right = [(wb, .12), (wm, h * .42), (wt, h * .70), (wt * .80, h * .90), (wt * .36, h * .99)]
    ctrl = right + [(0, h)] + [(-x, z) for x, z in reversed(right)]
    side = spline(ctrl, 6, False)
    hem = [(-wb + 2 * wb * t, .02 + lift * abs(math.sin(t * scal * PI))) for t in np.linspace(0, 1, scal * 8 + 1)]
    return hem[:-1] + side[:-1]


def face(name, kind, cx, cz, s, eye=INK, glowy=None, piv=(0, 0, 0)):
    f = Mesh(name, piv); y = -.03
    if kind == 0:  # sly grin
        for q in S:
            o = ell(q * .10 * s, cz + .01 * s, .045 * s, .062 * s, 20)
            (glow if glowy else dot)(f, o, y, glowy or eye)
            dot(f, ell(q * .10 * s + .014 * s, cz + .03 * s, .014 * s, .016 * s, 10), y - .004, (1, 1, 1))
            line(f, [(q * .05 * s, cz + .10 * s), (q * .15 * s, cz + .085 * s)], .009 * s, y)
        m_ = [(-.11 * s + .22 * s * t, cz - .085 * s - .05 * s * math.sin(PI * t)) for t in np.linspace(0, 1, 12)]
        ink(f, m_ + [(x, z - .025 * s * math.sin(PI * (i / 11))) for i, (x, z) in reversed(list(enumerate(m_))) if 0 < i < 11], y, (.35, .10, .30), t=.003, rim=.006, grad=0)
        dot(f, soft([(.03 * s, cz - .11 * s), (.06 * s, cz - .11 * s), (.045 * s, cz - .16 * s)], 1), y - .004, WHITE)
    elif kind == 1:  # frozen in the light: tiny pupils, wobbly mouth, a sweat drop
        for q in S:
            ink(f, ell(q * .10 * s, cz + .01 * s, .06 * s, .07 * s, 22), y, WHITE, t=.003, rim=.008, grad=0)
            dot(f, ell(q * .10 * s, cz + .005 * s, .016 * s, .018 * s, 10), y - .004, INK)
        line(f, [(-.08 * s + .16 * s * t, cz - .11 * s + .015 * s * math.sin(t * 6 * PI)) for t in np.linspace(0, 1, 16)], .008 * s, y)
        ink(f, soft([(.19 * s, cz + .10 * s), (.23 * s, cz + .02 * s), (.19 * s, cz - .02 * s), (.15 * s, cz + .02 * s)], 1), y, (.62, .86, 1.0), t=.003, rim=.006, grad=0)
        for k in range(3): line(f, [(-.24 * s + k * .03 * s, cz + .16 * s), (-.21 * s + k * .03 * s, cz + .22 * s)], .007 * s, y, INK)
    elif kind == 2:  # running away crying
        for q in S:
            line(f, [(q * .06 * s, cz + .05 * s), (q * .13 * s, cz + .01 * s), (q * .06 * s, cz - .03 * s)], .011 * s, y)
            ink(f, ell(q * .12 * s, cz - .07 * s, .02 * s, .05 * s, 14), y, (.60, .84, 1.0), t=.003, rim=.006, grad=0)
        ink(f, ell(0, cz - .11 * s, .05 * s, .04 * s, 18), y, (.40, .10, .20), t=.003, rim=.007, grad=0)
    else:  # pounce: wide eyes, huge mouth, tongue out
        for q in S:
            ink(f, ell(q * .11 * s, cz + .04 * s, .065 * s, .075 * s, 22), y, WHITE, t=.003, rim=.008, grad=0)
            dot(f, ell(q * .10 * s, cz + .035 * s, .03 * s, .034 * s, 12), y - .004, glowy or INK)
        mo = ell(0, cz - .12 * s, .12 * s, .10 * s, 26)
        ink(f, mo, y, (.30, .06, .22), t=.003, rim=.008, grad=0)
        dot(f, ell(0, cz - .17 * s, .06 * s, .045 * s, 16), y - .004, (1, .45, .60))
        for q in S: dot(f, soft([(q * .06 * s, cz - .03 * s), (q * .02 * s, cz - .03 * s), (q * .04 * s, cz - .08 * s)], 1), y - .004, WHITE)
    if kind != 2:
        for q in S: dot(f, ell(q * .17 * s, cz - .06 * s, .035 * s, .02 * s, 14), y + .002, BLUSH)
    done(f)


def hand(name, fingers, size, col, piv=(0, 0, 0)):
    h = Mesh(name, piv); s = size
    palm = ell(0, .0, .07 * s, .075 * s, 20); shapes = [palm]
    for k in range(fingers):
        a = PI / 2 + (k - (fingers - 1) / 2) * .42
        shapes.append(stroke([(math.cos(a) * .05 * s, math.sin(a) * .05 * s), (math.cos(a) * .15 * s, math.sin(a) * .15 * s)], .022 * s))
    for p in shapes: standee(h, p, .010)
    for p in shapes: ink(h, p, -.006, col)
    done(h)


def warden():
    H = 1.45; body = ghost_line(H, .40, .40, .33); C = SHEETG
    b = Mesh('Warden_Body')
    arms = [turn(ell(q * .43, .86, .13, .065, 20), q * -.5, q * .43, .86) for q in S]
    for p in arms + [body]: standee(b, p)
    for p in arms: ink(b, p, 0, C)
    ink(b, body, -.002, C)
    for p in arms + [body]: back(b, p, C)
    # cap with a badge, whistle on a red cord, an armband, the clipboard
    cap = spline(sym([(0, H + .10), (.20, H + .08), (.25, H - .02), (.22, H - .06), (0, H - .05)]), 4)
    ink(b, cap, -.010, (.16, .22, .44)); ink(b, soft([(-.30, H - .08), (.30, H - .08), (.26, H - .02), (-.26, H - .02)], 1), -.012, (.10, .14, .30))
    ink(b, star(0, H + .02, .05), -.016, (.98, .82, .25), t=.003, rim=.006, grad=0)
    line(b, [(-.13, 1.0), (0, .82), (.13, 1.0)], .007, -.012, (.86, .20, .22)); ink(b, rect(0, .78, .07, .04, .01), -.016, (.95, .85, .30), t=.003, rim=.006)
    ink(b, rect(-.47, .80, .07, .12, .01), -.012, (.86, .20, .22)); dot(b, rect(-.47, .80, .03, .06, 0), -.018, (1, .95, .80))
    ink(b, turn(rect(.52, .74, .22, .30, .01), -.2, .52, .74), -.014, (.62, .44, .26)); dot(b, turn(rect(.52, .72, .17, .22, 0), -.2, .52, .72), -.020, WHITE)
    for k in range(3): line(b, [(.45 + .012 * k, .78 - k * .05), (.57 + .012 * k, .76 - k * .05)], .005, -.024, (.30, .30, .40))
    done(b)
    for k in range(4): face(f'Warden_Face{k}', k, 0, 1.13, 1.15)
    hand('Warden_Hand', 3, 1.0, C)


def tall():
    H = 1.95; body = ghost_line(H, .30, .25, .24, 3, .09); C = (.90, .86, 1.0)
    b = Mesh('Tall_Body')
    arms = [stroke([(q * .22, 1.50), (q * .36, 1.20), (q * .40, .85), (q * .36, .62)], [.06, .05, .045, .04]) for q in S]
    claws = [ell(q * .36, .56, .07, .08, 18) for q in S]
    for p in arms + claws + [body]: standee(b, p)
    for p in arms + claws: ink(b, p, 0, C)
    ink(b, body, -.002, C)
    for p in arms + claws + [body]: back(b, p, C)
    for z in (1.15, .85, .55): line(b, [(-.18, z), (-.10, z - .03), (0, z + .01), (.12, z - .02), (.18, z)], .006, -.010, (.70, .62, .90))
    done(b)
    for k in range(4): face(f'Tall_Face{k}', k, 0, 1.66, 1.10, glowy=(.80, .30, 1.0) if k in (0, 3) else None)
    hand('Tall_Hand', 4, 1.25, C)


def hanger():
    C = (.56, .38, .80); C2 = (.44, .28, .66)
    b = Mesh('Hanger_Body')
    body = spline(sym([(0, .05), (.20, .02), (.34, .18), (.36, .50), (.42, .72), (.30, .86), (.24, 1.02), (.14, 1.13), (0, 1.16)]), 5)
    hem = [(x, z + .05 * abs(math.sin(x * 14))) for x, z in body]
    sleeves = [stroke([(q * .36, .78), (q * .55, .58), (q * .60, .36)], [.08, .075, .065]) for q in S]
    cuffs = [ell(q * .60, .32, .07, .06, 16) for q in S]
    hook = stroke([(0, 1.12), (0, 1.24), (.06, 1.30), (.10, 1.26)], .012)
    for p in sleeves + cuffs + [hem]: standee(b, p)
    ink(b, hook, -.004, (.70, .72, .76), t=.004, rim=.008)
    for p in sleeves: ink(b, p, 0, C)
    for p in cuffs: ink(b, p, -.002, C2)
    ink(b, hem, -.002, C)
    for p in sleeves + [hem]: back(b, p, C)
    ink(b, spline(sym([(0, .70), (.16, .72), (.20, .86), (.14, 1.02), (0, 1.06)]), 4), -.008, (.96, .94, 1.0))  # the face inside the hood
    ink(b, rect(0, .32, .34, .16, .03), -.008, C2)
    for q in S: line(b, [(q * .06, .70), (q * .07, .52)], .006, -.012, (.95, .92, .98)); dot(b, ell(q * .07, .50, .015, .015, 8), -.016, (.95, .92, .98))
    done(b)
    for k in range(4): face(f'Hanger_Face{k}', k, 0, .88, .80)
    hand('Hanger_Hand', 3, .9, C2)


def roomie():
    H = 1.02; body = ghost_line(H, .36, .40, .34, 4, .06); C = (.99, .93, .96)
    b = Mesh('Roomie_Body')
    arms = [stroke([(q * .34, .62), (q * .50, .80), (q * .58, 1.05)], [.06, .055, .05]) for q in S]
    paws = [ell(q * .58, 1.10, .07, .06, 16) for q in S]
    for p in arms + paws + [body]: standee(b, p)
    for p in arms + paws: ink(b, p, 0, C)
    ink(b, body, -.002, C)
    for p in arms + paws + [body]: back(b, p, C)
    cap = soft([(-.30, H - .12), (.30, H - .12), (.10, H + .22), (-.06, H + .40)], 2)
    ink(b, cap, -.010, (.40, .55, .92))
    for k in range(3): dot(b, turn(rect(-.02 + k * .07, H + .02 + k * .10, .32 - k * .09, .03, 0), .35), -.016, WHITE)
    ink(b, ell(-.08, H + .44, .07, .07, 16), -.014, WHITE)
    ink(b, rect(0, H - .17, .40, .09, .03), -.014, (.62, .78, 1.0)); line(b, [(-.14, H - .17), (-.07, H - .19)], .006, -.02); line(b, [(.07, H - .19), (.14, H - .17)], .006, -.02)
    done(b)
    for k in range(4): face(f'Roomie_Face{k}', k, 0, .55, 1.05)
    hand('Roomie_Hand', 3, .85, C)


def cat():
    O = (.98, .62, .28); O2 = (.84, .42, .16)
    b = Mesh('Cat_Body')
    body = spline(sym([(0, 0), (.13, 0), (.16, .10), (.12, .22), (.10, .28), (0, .30)]), 4)
    head = ell(0, .34, .12, .10, 26); ears = [soft([(q * .04, .40), (q * .13, .38), (q * .12, .50)], 1) for q in S]
    tail = stroke([(.12, .03), (.24, .06), (.28, .16), (.24, .26)], [.03, .03, .028, .022])
    for p in [tail, body] + ears + [head]: standee(b, p, .012)
    ink(b, tail, 0, O); ink(b, body, -.002, O)
    for p in ears: ink(b, p, -.004, O)
    for q in S: dot(b, [(q * .065, .405), (q * .115, .395), (q * .108, .465)], -.008, (1, .7, .7))
    ink(b, head, -.006, O)
    for k in (-1, 0, 1): line(b, [(k * .04, .43), (k * .035, .38)], .007, -.012, O2)
    dot(b, ell(0, .08, .07, .07, 16), -.010, (1, .97, .92)); ink(b, rect(0, .26, .14, .025, .01), -.012, (.86, .22, .25), t=.003, rim=.005)
    ink(b, ell(0, .235, .022, .022, 12), -.016, (.98, .82, .25), t=.003, rim=.005)
    for p in [tail, body, head] + ears: back(b, p, O, .03)
    done(b)
    for k in range(2):
        f = Mesh(f'Cat_Face{k}'); y = -.022
        for q in S:
            if k == 0: dot(f, ell(q * .045, .345, .022, .028, 14), y, INK); dot(f, ell(q * .045 + .007, .355, .007, .008, 8), y - .004, WHITE)
            else: line(f, [(q * .045 - .02, .34), (q * .045, .36), (q * .045 + .02, .34)], .006, y)
            for d_ in (-1, 1): line(f, [(q * .07, .31 + d_ * .008), (q * .16, .32 + d_ * .02)], .0025, y, (.40, .30, .25))
        dot(f, soft([(-.012, .318), (.012, .318), (0, .305)], 1), y, (.90, .45, .50))
        line(f, [(-.02, .29), (0, .30), (.02, .29)], .004, y)
        done(f)


def scraps():
    s = Mesh('Scrap'); p = [(-.025, -.02), (.03, -.015), (.0, .03)]
    card(s, p, 0, (.62, .30, .86), 'Paper', .002, 0, 0, .9); done(s)


if sys.argv[-1] == 'ghosts':
    warden(); tall(); hanger(); roomie(); cat(); scraps(); finish('Ghosts')
else:
    room(); corridor(); balcony(); balcony_door(); door(); wardrobe(); bunk(); desks(); torch(); finish('Dorm')
print('DORM DONE', sys.argv[-1])
