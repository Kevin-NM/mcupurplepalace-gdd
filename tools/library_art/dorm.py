# Midnight dorm room N-312 for level 12, its moving parts and the paper ghosts.
# blender -b -P dorm.py -- room|ghosts      writes Dorm.fbx or Ghosts.fbx into the current folder
# Blender x right, y forward, z up = level (x, z, y). The player sits on the lower bunk at (0, -0.35) with eyes at 1.2.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import kit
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


# big flat walls need many small squares and a lifted darkest value, or their corners smear black (see exam.py)
_bake = kit.bake
def bake(o):
    _bake(o); a = o.data.color_attributes['Tint'].data; c = np.empty(len(a) * 4, 'f'); a.foreach_get('color', c); k = .42 if o.name in ('Room', 'Corridor', 'Balcony') else .22; c[3::4] = k + (1 - k) * c[3::4]; a.foreach_set('color', c)
kit.bake = bake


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


def printed(m, o, u, v, cx, cy, x0=0., x1=1., y0=0., y1=1.):
    """part of one picture of the 4 x 4 print sheet (dorm_print.py) on a rectangle. fractions run left to right, bottom to top"""
    m.grid(o, u, v, 1, 1, 'DormPrint', (1, 1, 1), ((x1 - x0) / 4, (y1 - y0) / 4), uvo=((cx + x0) / 4, 1 - (cy + 1 - y0) / 4))


def wrapped(m, c, r0, r1, h, cx, cy, turn=.25, n=28):
    """a label round a cup; the picture holds two repeats"""
    for i in range(n):
        a, b = (2 * PI * k / n for k in (i, i + 1)); ua = ((i / n + turn) % 1.0) * .996; ub = ua + 1 / n
        m.add([(c[0] + r0 * math.cos(a), c[1] + r0 * math.sin(a), c[2]), (c[0] + r0 * math.cos(b), c[1] + r0 * math.sin(b), c[2]), (c[0] + r1 * math.cos(b), c[1] + r1 * math.sin(b), c[2] + h), (c[0] + r1 * math.cos(a), c[1] + r1 * math.sin(a), c[2] + h)], [[0, 1, 2, 3]],
              [[((cx + ua) / 4, 1 - (cy + 1) / 4), ((cx + min(1, ub)) / 4, 1 - (cy + 1) / 4), ((cx + min(1, ub)) / 4, 1 - cy / 4), ((cx + ua) / 4, 1 - cy / 4)]], 'DormPrint', (1, 1, 1))


TEE = soft([(-.21, .02), (.21, .02), (.215, .42), (.33, .36), (.40, .50), (.20, .66), (.09, .67), (.0, .635), (-.09, .67), (-.20, .66), (-.40, .50), (-.33, .36), (-.215, .42)], 1)


def cloth(name, x, z, outline, cx, cy, y=3.62, hem=True):
    """one piece of washing, cut like paper: dark outline, the print in front, plain behind. its pivot is on the pole"""
    m = Mesh(name, (x, y, 2.2)); lo, hi = min(p[0] for p in outline), max(p[0] for p in outline); zl, zh = min(p[1] for p in outline), max(p[1] for p in outline); big = grow(outline, .012); n = len(outline)
    m.add([(x + a, y, z + b) for a, b in big], [list(range(len(big)))], [[(0, 0)] * len(big)], 'Plain', INK)
    m.add([(x + a, y - .012, z + b) for a, b in outline], [list(range(n))], [[((cx + .02 + .96 * (a - lo) / (hi - lo)) / 4, 1 - (cy + 1 - (.02 + .96 * (b - zl) / (zh - zl))) / 4) for a, b in outline]], 'DormPrint', (1, 1, 1))
    m.tube([(x, y, 2.23), (x, y, z + zh)], .006, 'Steel', STEEL, 5)
    for q in S: m.box((x + q * min(.12, hi * .6), y, z + zh - .01), (.018, .04, .07), 'Plain', (.98, .72, .24) if q < 0 else (.40, .70, .92), .004)
    done(m); return m


# ---------------------------------------------------------------- the room
def quad(m, o, u, v, nu, nv, col, mat='Paint', uvs=None):
    L_ = Vector(u).length; H_ = Vector(v).length
    m.grid(o, u, v, max(nu, round(L_ / .3)), max(nv, round(H_ / .3)), mat, col, uvs or (L_ / 2.0, H_ / 2.0))


def room():
    m = Mesh('Room')
    m.grid((-W, BK, 0), (2 * W, 0, 0), (0, FR - BK, 0), 14, 18, 'Vinyl', (1, 1, 1), (2 * W / .6, (FR - BK) / .6))
    m.grid((-W, BK, CEIL), (2 * W, 0, 0), (0, FR - BK, 0), 12, 16, 'Paint', CREAMW, (2, 2.5))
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
    m.lathe((-1.45, 3.7, -.02), [(0, 0), (.16, 0), (.20, .30), (.17, .31), (0, .28)], 'Plain', (.62, .36, .24), 14)
    for k in range(7):
        a = k * 2 * PI / 7; m.box((-1.45 + .1 * math.cos(a), 3.7 + .1 * math.sin(a), .48), (.05, .02, .36), 'Plain', (.30, .55, .28), .01, rot=(math.cos(a) * .4, math.sin(a) * .4, a))
    m.box((1.35, 3.6, .05), (.12, .28, .1), 'Plain', (.30, .32, .40), .03); m.box((1.5, 3.62, .05), (.12, .28, .1), 'Plain', (.30, .32, .40), .03)
    m.build()
    cloth('Wash0', -1.22, 1.46, TEE, 0, 0); cloth('Wash1', -.46, 1.50, TEE, 1, 0); cloth('Wash2', .43, 1.30, rect(0, .42, .46, .84, .02), 3, 0); cloth('Wash3', 1.22, 1.46, TEE, 2, 0)
    # a pair of socks that never matched, and the boxers with hearts
    m = Mesh('Wash4', (.86, 3.62, 2.2)); sock = soft([(-.05, .0), (.05, .02), (.055, .30), (-.055, .30), (-.055, .12), (-.15, .06), (-.13, -.02)], 1)
    for dx, c, c2 in ((-.09, (.95, .80, .30), (.90, .40, .30)), (.09, (.40, .66, .86), (.98, .96, .92))):
        p = [(.86 + dx + a, 1.86 + b) for a, b in sock]; card(m, grow(p, .01), 3.62, INK, 'Plain', .004, 0, 0); dot(m, p, 3.612, c); dot(m, rect(.86 + dx, 2.09, .11, .04, 0), 3.605, c2); dot(m, rect(.86 + dx, 1.98, .108, .03, 0), 3.605, c2); m.box((.86 + dx, 3.62, 2.18), (.018, .04, .07), 'Plain', (.98, .72, .24), .004)
    done(m)
    m = Mesh('Wash5', (0.0, 3.62, 2.2)); bx = soft([(-.17, .0), (-.03, -.02), (0, .10), (.03, -.02), (.17, .0), (.155, .30), (-.155, .30)], 1); p = [(.0 + a, 1.88 + b) for a, b in bx]; card(m, [(x * 1.07, 2.03 + (z - 2.03) * 1.06) for x, z in p], 3.60, INK, 'Plain', .004, 0, 0); dot(m, p, 3.592, (.98, .96, .92)); dot(m, rect(0, 2.165, .30, .035, 0), 3.586, (.90, .36, .40))
    for hx, hz in ((-.09, 1.95), (.09, 1.95), (-.05, 2.06), (.07, 2.08), (-.11, 2.11)): dot(m, [(hx + .026 * a_, hz + .026 * b_) for a_, b_ in ((0, -1), (.55, -.45), (1, .15), (.95, .6), (.5, .8), (0, .42), (-.5, .8), (-.95, .6), (-1, .15), (-.55, -.45))], 3.585, (.92, .30, .38))
    for q in S: m.box((q * .10, 3.60, 2.19), (.018, .04, .07), 'Plain', (.40, .70, .92), .004)
    done(m)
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
    # the towel hangs low by the hinge, clear of the dorm rules
    d.box((-W + .07, cy - .36, 1.13), (.03, .04, .04), 'Steel', STEEL, .006)
    d.box((-W + .09, cy - .36, .80), (.025, .19, .62), 'Cloth', (.965, .84, .87), .010, den=1.4); [d.box((-W + .09, cy - .36, z), (.029, .192, .022), 'Cloth', (.84, .38, .51), .004) for z in (.53, .565, 1.035, 1.07)]; printed(d, (-W + .1035, cy - .447, .70), (0, .174, 0), (0, 0, .206), 3, 0, .06, .94, .16, .86)
    # a bolt, a peephole, the closer arm, a raincoat on the hook rail and the sign that hangs on the handle
    d.box((-W + .065, DY1 - .10, 1.24), (.02, .11, .05), 'Steel', STEEL, .006); d.box((-W + .08, DY1 - .07, 1.24), (.02, .09, .018), 'Steel', (.86, .74, .40), .004); d.lathe((-W + .056, cy, 1.60 - .52), [(0, 0), (.018, 0), (.016, .012), (0, .012)], 'Brass', GOLD, 12, axis=(1, 0, 0))
    d.box((-W + .085, DY0 + .22, DH - .10), (.05, .26, .06), 'Steel', (.52, .56, .62), .01); d.box((-W + .10, DY0 + .40, DH - .07), (.02, .30, .02), 'Steel', STEEL, .004)
    d.tube([(-W + .10, DY1 - .16, 1.0), (-W + .10, DY1 - .19, .95), (-W + .10, DY1 - .20, .90)], .004, 'Plain', (.60, .20, .20), 5)
    printed(d, (-W + .102, DY1 - .29, .62), (0, .19, 0), (0, 0, .28), 0, 3); d.box((-W + .094, DY1 - .195, .76), (.008, .20, .29), 'Plain', INK, .002)
    for z in (.18, .20): d.box((-W + .060, cy, z), (.006, L_ - .10, .014), 'Steel', STEEL, .002)
    d.box((-W + .060, cy, .11), (.008, L_ - .06, .14), 'Steel', (.60, .62, .66), .003)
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
    for k in range(3): m.box((WX0 + .085, WY0 + .25 + k * .2, WH + .2), (.012, .02, .30), 'Plain', (.50, .22, .28), .003)
    m.tube([(WX0 + .08, WY0 + .37, WH + .18), (WX0 + .05, WY0 + .40, WH + .22), (WX0 + .05, WY0 + .50, WH + .22), (WX0 + .08, WY0 + .53, WH + .18)], .010, 'Rubber', INK, 6)
    m.box((WX0 + .30, WY1 - .35, WH + .17), (.40, .52, .30), 'Corr', (.86, .64, .42), .01); printed(m, (WX0 + .097, WY1 - .10, WH + .03), (0, -.50, 0), (0, 0, .28), 3, 3)
    m.build()
    for name, h in (('Ward_L', WY0), ('Ward_R', WY1)):
        d = Mesh(name, (WX0, h, 0)); q = 1 if h == WY0 else -1; y0 = h + q * .01; y1 = cy - q * .005; c_ = (y0 + y1) / 2
        d.box((WX0 - .012, c_, WH / 2 + .05), (.025, abs(y1 - y0), WH - .12), 'Wood', WARD, .008)
        wd = abs(y1 - y0); lo = tuple(c * .80 for c in WARD); dk = tuple(c * .52 for c in WARD)
        for zz, hh in ((WH - .02, .05), (.13, .06), (1.44, .05), (.62, .05)): d.box((WX0 - .030, c_, zz), (.014, wd - .03, hh), 'Wood', lo, .005)
        for yy in (y0 + q * .03, y1 - q * .03): d.box((WX0 - .030, yy, WH / 2 + .05), (.014, .05, WH - .16), 'Wood', lo, .005)
        for k in range(9): d.box((WX0 - .030, c_, 1.52 + k * .056), (.020, wd - .13, .034), 'Wood', WARD if k % 2 else lo, .004, rot=(0, .5, 0))      # air slats at the top
        d.box((WX0 - .026, c_, .37), (.008, wd - .16, .40), 'Wood', dk, .004)
        for zz in (.35, 1.05, 1.80): d.tube([(WX0 - .030, y0 + q * .004, zz - .04), (WX0 - .030, y0 + q * .004, zz + .04)], .010, 'Steel', STEEL, 8)
        if name == 'Ward_L':   # the mirror, painted in dorm_print.py
            d.box((WX0 - .034, c_, 1.03), (.010, wd - .22, .70), 'Plain', (.30, .24, .30), .004); d.grid((WX0 - .0405, c_ + (wd - .27) / 2, .705), (0, -(wd - .27), 0), (0, 0, .65), 1, 1, 'DormMirror', (1, 1, 1))
        else:                  # the notice about what is inside
            printed(d, (WX0 - .0405, c_ + .20, .80), (0, -.40, 0), (0, 0, .42), 1, 2); d.box((WX0 - .035, c_, 1.01), (.008, .42, .44), 'Plain', INK, .002)
            for yy, zz, c in ((c_ - .17, 1.31, (.98, .72, .24)), (c_ + .02, 1.34, (.55, .84, .70)), (c_ + .18, 1.30, (.96, .52, .62))): d.lathe((WX0 - .036, yy, zz), [(0, 0), (.045, 0), (.045, .006), (0, .006)], 'Plain', c, 14, axis=(-1, 0, 0)); [d.lathe((WX0 - .042, yy + e * .015, zz + .010), [(0, 0), (.006, 0), (0, .002)], 'Plain', INK, 8, axis=(-1, 0, 0)) for e in S]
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
    m.ball((-.18, -1.665, .84), (.035, .02, .03), 'Plain', (.90, .80, .66), 10); m.ball((-.18, -1.646, .85), .010, 'Plain', INK, 8); [m.ball((-.18 + q * .032, -1.662, .880), .009, 'Plain', INK, 8) for q in S]; m.ball((-.18, -1.640, .70), (.07, .03, .08), 'Plain', (.90, .80, .66), 12)
    [m.ball((-.18 + q * .10, -1.66, .72), (.035, .05, .035), 'Plain', (.58, .38, .22), 10) for q in S]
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
    # left desk: a laptop that is still on, lamp, noodle cups, mug, alarm clock, cactus, tissues, textbooks nobody opened
    m.box((-1.42, 1.78, .782), (.25, .36, .018), 'Plain', (.70, .72, .76), .006); printed(m, (-1.30, 1.61, .7925), (0, .34, 0), (-.23, 0, 0), 1, 1)
    hinge = (-1.545, 1.78, .79); m.box((-1.575, 1.78, .905), (.012, .36, .24), 'Plain', (.70, .72, .76), .006, rot=(0, -.22, 0))
    m.lathe((-1.62, 2.55, .775), [(0, 0), (.08, 0), (.08, .02), (.02, .03), (0, .03)], 'Plain', (.95, .82, .30), 14)
    m.tube([(-1.62, 2.55, .80), (-1.55, 2.45, 1.10), (-1.42, 2.40, 1.18)], .012, 'Plain', (.95, .82, .30), 8)
    m.lathe((-1.40, 2.40, 1.12), [(0, 0), (.08, .02), (.05, .08), (0, .08)], 'Plain', (.95, .82, .30), 14, axis=(.6, 0, -.8))
    def noodles(x, y, z, open_):
        wrapped(m, (x, y, z), .056, .078, .125, 2, 1, .40); m.lathe((x, y, z + .125), [(.076, 0), (.084, .004), (.082, .010), (.074, .006), (.070, -.02), (0, -.02)], 'Plain', (.98, .96, .90) if not open_ else (.80, .42, .16), 20)
        if open_:   # lid folded back, chopsticks across, an egg looking up
            m.box((x + .075, y, z + .165), (.012, .14, .10), 'Plain', (.97, .93, .80), .004, rot=(0, .5, 0)); m.ball((x - .01, y + .01, z + .112), (.034, .034, .010), 'Plain', WHITE, 12); m.ball((x - .01, y + .01, z + .120), (.015, .015, .009), 'Plain', (.99, .72, .16), 10)
            for q in (-.012, .012): m.tube([(x - .10, y - .06 + q, z + .142), (x + .13, y + .04 + q, z + .146)], .0045, 'Wood', (.86, .62, .36), 6)
        else: m.lathe((x, y, z + .132), [(0, 0), (.080, 0), (.080, .004), (0, .005)], 'Plain', (.96, .80, .34), 20)
    noodles(-1.30, 2.18, .773, True); [noodles(-1.63, 2.26, .773 + k * .137, False) for k in range(3)]                               # the tower of finals week
    m.lathe((-1.62, 1.36, .773), [(0, 0), (.045, 0), (.047, .10), (.041, .10), (.040, .01), (0, .01)], 'Shiny', (.40, .62, .80), 14); m.tube([(-1.575, 1.36, .85), (-1.545, 1.36, .84), (-1.545, 1.36, .80), (-1.577, 1.36, .79)], .006, 'Shiny', (.40, .62, .80), 6)
    for k in range(4): c = ((.9, .3, .3), (.3, .3, .9), (.2, .7, .3), (.95, .8, .2))[k]; m.tube([(-1.62 + .012 * k - .02, 1.36, .80), (-1.62 + .03 * k - .05, 1.345 + .01 * k, .93)], .0045, 'Plain', c, 6)
    m.box((-1.30, 1.25, .815), (.16, .07, .085), 'Plain', (.18, .20, .24), .015)  # alarm clock body, its digits are drawn in Unity
    for q in S: m.ball((-1.30 + q * .045, 1.25, .868), (.028, .022, .020), 'Shiny', (.86, .26, .26), 12)
    m.lathe((-1.62, 2.02, .773), [(0, 0), (.045, 0), (.055, .06), (.048, .06), (0, .05)], 'Plain', (.80, .50, .36), 12); m.ball((-1.62, 2.02, .885), (.038, .038, .062), 'Plain', (.36, .62, .36), 14)
    for a in np.linspace(0, 2 * PI, 9, endpoint=False): m.tube([(-1.62 + .036 * math.cos(a), 2.02 + .036 * math.sin(a), .88), (-1.62 + .050 * math.cos(a), 2.02 + .050 * math.sin(a), .89)], .002, 'Plain', WHITE, 4)
    for q in S: m.ball((-1.584, 2.02 + q * .013, .895), .005, 'Plain', INK, 8)
    m.tube([(-1.584, 2.012, .873), (-1.581, 2.02, .868), (-1.584, 2.028, .873)], .0025, 'Plain', INK, 5); m.ball((-1.62, 2.02, .952), (.018, .018, .012), 'Plain', (.96, .52, .64), 10)
    m.box((-1.62, 1.56, .815), (.12, .22, .09), 'Plain', (.80, .88, .95), .008); printed(m, (-1.559, 1.455, .772), (0, .21, 0), (0, 0, .086), 1, 3, y0=.30, y1=.72); m.ball((-1.62, 1.56, .872), (.030, .050, .035), 'Cloth', WHITE, 10)
    for k, (dy, a) in enumerate(((0, .06), (.01, -.10), (-.008, .04))): m.box((-1.40 + dy, 1.05 + dy, .790 + k * .034), (.19, .15, .030), 'Plain', ((.17, .35, .63), (.75, .27, .24), (.20, .51, .38))[k], .003, rot=(0, 0, a)); m.box((-1.40 + dy + .003, 1.05 + dy, .790 + k * .034), (.19, .146, .022), 'Plain', (.95, .92, .84), .001, rot=(0, 0, a))
    printed(m, (-1.49, .98, .8745), (.18, .012, 0), (-.009, .14, 0), 2, 3, .5, 1, 0, .5)
    m.box((-W + .012, 2.28, 1.06), (.012, .56, .42), 'Wood', (.52, .36, .22), .004); printed(m, (-W + .020, 2.02, .87), (0, .52, 0), (0, 0, .38), 2, 2)      # the alarms, on paper
    # right desk: fan, kettle, crackers, bubble tea, frog, mirror, the duty table
    m.lathe((1.5, 2.55, .773), [(0, 0), (.08, 0), (.08, .02), (.02, .03), (.015, .25), (0, .25)], 'Plain', (.92, .94, .95), 12); ax = Vector((-1, -.35, 0)).normalized(); fc = Vector((1.46, 2.53, 1.07)); side = Vector((-ax.y, ax.x, 0)); up_ = Vector((0, 0, 1))
    ring = lambda r_, o_: [tuple(fc + ax * o_ + (side * math.cos(t) + up_ * math.sin(t)) * r_) for t in np.linspace(0, 2 * PI, 25)]
    for r_, o_ in ((.135, .02), (.135, .06), (.09, .075), (.045, .08)): m.tube(ring(r_, o_), .0045, 'Plain', (.86, .90, .94), 5, caps=False)
    for t in np.linspace(0, 2 * PI, 12, endpoint=False): e = side * math.cos(t) + up_ * math.sin(t); m.tube([tuple(fc + ax * .08 + e * .02), tuple(fc + ax * .06 + e * .135), tuple(fc + ax * .02 + e * .135)], .003, 'Plain', (.86, .90, .94), 4)
    for k in range(3): t = 2 * PI * k / 3; e = side * math.cos(t) + up_ * math.sin(t); e2 = side * math.cos(t + .8) + up_ * math.sin(t + .8); m.add([tuple(fc + ax * .035 + e * .02), tuple(fc + ax * .030 + e * .115), tuple(fc + ax * .045 + e2 * .115), tuple(fc + ax * .045 + e2 * .03)], [[0, 1, 2, 3]], [[(0, 0)] * 4], 'Plain', (.42, .72, .92))
    m.ball(tuple(fc + ax * .06), .022, 'Plain', (.95, .55, .40), 10)
    m.lathe((1.55, 1.98, .773), [(0, 0), (.075, 0), (.088, .03), (.080, .15), (.055, .185), (0, .19)], 'Shiny', (.86, .30, .28), 18); m.ball((1.55, 1.98, .972), .014, 'Plain', INK, 8); m.tube([(1.55, 2.055, .94), (1.55, 2.11, .96), (1.55, 2.13, .89), (1.55, 2.07, .80)], .011, 'Plain', INK, 8); m.tube([(1.55, 1.905, .90), (1.55, 1.855, .945)], [.020, .012], 'Shiny', (.86, .30, .28), 8)
    # crackers: a pillow bag standing up, facing the bed
    bag = Vector((1.44, 1.36, .775)); f_ = Vector((-.80, -.60, 0)).normalized(); s_ = Vector((-f_.y, f_.x, 0)); H_ = .25; W_ = .19
    for sg in (1, -1):
        def puff(p, u, t, sg=sg): return p + f_ * sg * .042 * (math.sin(PI * u) * math.sin(PI * min(1, max(0, (t - .06) / .88)))) ** .6
        o = bag - s_ * W_ / 2 * sg; m.grid(o, s_ * W_ * sg, (0, 0, H_), 10, 10, 'DormPrint', (1, 1, 1), (.25, .25), uvo=(.75, .5), fn=puff)
    m.lathe((1.36, 1.66, .773), [(0, 0), (.030, 0), (.040, .13)], 'Shiny', (.80, .58, .38), 18); [m.ball((1.36 + (.029 + .0045 * (k % 3)) * math.cos(k * 1.05), 1.66 + (.029 + .0045 * (k % 3)) * math.sin(k * 1.05), .783 + .0135 * (k % 3)), .0085, 'Shiny', (.16, .09, .08), 8) for k in range(18)]; m.lathe((1.36, 1.66, .773), [(.0372, .072), (.0398, .072), (.0418, .108), (.0388, .108)], 'Plain', (.98, .84, .42), 18); m.ball((1.321, 1.645, .863), (.005, .011, .011), 'Plain', INK, 8); m.lathe((1.36, 1.66, .903), [(.040, -.004), (.045, 0), (.043, .006), (.02, .022), (0, .024)], 'Shiny', (.92, .95, .98), 16); m.tube([(1.362, 1.66, .86), (1.372, 1.655, 1.0)], .006, 'Plain', (.96, .50, .62), 8)
    fr = Vector((1.52, 1.10, .775)); G_ = (.45, .78, .36); m.ball(tuple(fr + Vector((0, 0, .040))), (.055, .050, .040), 'Plain', G_, 14); m.ball(tuple(fr + Vector((-.015, -.012, .085))), (.045, .042, .030), 'Plain', G_, 14)
    for q in S: e = fr + Vector((-.015, -.012, .112)) + s_ * q * .024; m.ball(tuple(e), .015, 'Plain', WHITE, 10); m.ball(tuple(e + f_ * .012), .008, 'Plain', INK, 8); m.ball(tuple(fr + s_ * q * .05 + Vector((0, 0, .014))), (.026, .026, .014), 'Plain', G_, 8)
    m.tube([tuple(fr + f_ * .042 + s_ * q * .022 + Vector((-.012, -.010, .080 - .006 * (1 - abs(q))))) for q in (-1, -.5, 0, .5, 1)], .003, 'Plain', INK, 5)
    m.box((W - .02, 1.98, 1.06), (.02, .36, .44), 'Plain', (.95, .60, .50), .012); m.grid((W - .032, 2.13, .87), (0, -.30, 0), (0, 0, .38), 1, 1, 'DormMirror', (1, 1, 1), (.90, .57), uvo=(.05, .43))
    m.box((W - .014, 1.26, 1.05), (.012, .44, .44), 'Plain', (.30, .36, .50), .003); printed(m, (W - .022, 1.47, .84), (0, -.42, 0), (0, 0, .42), 3, 2)
    # back wall: shoe rack and laundry basket on the left, mini fridge and bin on the right
    m.box((-1.25, BK + .2, .30), (.8, .32, .03), 'Wood', (.70, .54, .36), .006); m.box((-1.25, BK + .2, .05), (.8, .32, .03), 'Wood', (.70, .54, .36), .006)
    for x in (-1.6, -.9): m.box((x, BK + .2, .18), (.03, .32, .3), 'Wood', (.70, .54, .36), .006)
    def shoe(x, y, z, c, yaw=0):                                                    # toe towards +y before turning
        m.xf.append(lambda p: (x + p[0] * math.cos(yaw) - p[1] * math.sin(yaw), y + p[0] * math.sin(yaw) + p[1] * math.cos(yaw), z + p[2]))
        m.box((0, 0, .015), (.095, .27, .03), 'Plain', WHITE, .012); m.ball((0, .075, .035), (.046, .058, .036), 'Plain', c, 14); m.lathe((0, -.055, .03), [(.047, 0), (.045, .05), (.036, .075), (.030, .06), (0, .02)], 'Plain', c, 14)
        m.box((0, .005, .055), (.07, .10, .035), 'Plain', c, .014); m.ball((0, .115, .030), (.034, .024, .022), 'Plain', WHITE, 10); [m.box((0, .035 - k * .025, .078), (.055, .008, .006), 'Plain', WHITE, .002) for k in range(3)]; m.xf.pop()
    for x, z, c in ((-1.52, .32, (.86, .30, .30)), (-1.40, .32, (.86, .30, .30)), (-1.14, .32, (.30, .50, .82)), (-1.02, .32, (.30, .50, .82)), (-1.46, .07, (.26, .28, .34)), (-1.34, .07, (.26, .28, .34))): shoe(x, BK + .2, z, c, .08 if x < -1.3 else -.1)
    m.lathe((-.62, BK + .24, 0), [(0, 0), (.15, 0), (.19, .40), (.175, .40), (.14, .02), (0, .02)], 'Plain', (.55, .75, .85), 18)
    for k, (dx, dy, c) in enumerate(((-.06, .02, (.94, .62, .40)), (.07, -.03, (.94, .92, .88)), (.0, .08, (.52, .60, .84)), (.02, -.08, (.86, .44, .50)))): m.ball((-.62 + dx, BK + .24 + dy, .40 + .03 * (k % 2)), (.085, .080, .055), 'Cloth', c, 10)
    m.box((1.25, BK + .28, .43), (.50, .50, .86), 'Plain', (.90, .93, .94), .04); m.box((.985, BK + .06, .50), (.02, .03, .24), 'Steel', STEEL, .006); m.box((.996, BK + .28, .665), (.008, .48, .012), 'Plain', (.50, .54, .58), .002)
    printed(m, (.994, BK + .50, .20), (0, -.42, 0), (0, 0, .44), 0, 2); m.box((.997, BK + .29, .75), (.006, .20, .07), 'Plain', (.60, .30, .70), .01)
    m.lathe((1.6, BK + .5, 0), [(0, 0), (.13, 0), (.15, .32), (0, .32)], 'Plain', (.55, .55, .58), 12)
    m.lathe((1.25, BK + .28, .86), [(0, 0), (.13, 0), (.145, .04), (.145, .15), (.12, .19), (0, .20)], 'Plain', (.95, .94, .90), 20); m.lathe((1.25, BK + .28, .935), [(.146, 0), (.150, .01), (.146, .02)], 'Plain', (.86, .30, .30), 20); m.box((1.105, BK + .28, .905), (.02, .07, .05), 'Plain', (.24, .26, .30), .006); m.ball((1.25, BK + .28, 1.07), (.03, .03, .018), 'Plain', INK, 10)   # the rice cooker rule three is about
    # floor: slippers by the bed, a backpack against the bunk
    for k, (x, y) in enumerate(((-.72, -.12), (-.76, .20))):                          # bunny slippers, one of them kicked over
        a = .3 - k * .9; m.xf.append(lambda p, x=x, y=y, a=a: (x + p[0] * math.cos(a) - p[1] * math.sin(a), y + p[0] * math.sin(a) + p[1] * math.cos(a), p[2])); m.box((0, 0, .012), (.11, .25, .024), 'Plain', (.95, .92, .90), .010); m.ball((0, .055, .030), (.060, .075, .045), 'Cloth', (.98, .72, .80), 14)
        for q in S: m.ball((q * .026, .02, .095), (.014, .012, .045), 'Cloth', (.98, .72, .80), 10, rot=(-.5, q * .25, 0)); m.ball((q * .020, .115, .052), .006, 'Plain', INK, 6)
        m.ball((0, .128, .040), .007, 'Plain', (.90, .40, .50), 6); m.xf.pop()
    PK = (.93, .56, .22); PD = (.62, .33, .14)                                  # a school bag: flap, pocket, buckles, straps, and a report half eaten by the zip
    m.box((.75, -1.7, .21), (.32, .20, .42), 'Cloth', PK, .07); m.box((.75, -1.60, .14), (.25, .07, .20), 'Cloth', PD, .03); m.box((.75, -1.602, .33), (.33, .035, .15), 'Cloth', PD, .016); m.tube([(.70, -1.70, .42), (.71, -1.70, .47), (.79, -1.70, .47), (.80, -1.70, .42)], .010, 'Rubber', INK, 6)
    for q in S: m.box((.75 + q * .085, -1.578, .275), (.026, .014, .12), 'Cloth', (.96, .88, .70), .004); m.box((.75 + q * .085, -1.568, .235), (.036, .010, .030), 'Steel', STEEL, .003); m.tube([(.75 + q * .165, -1.72, .38), (.75 + q * .205, -1.70, .24), (.75 + q * .165, -1.72, .06)], .012, 'Cloth', PD, 6)
    printed(m, (.655, -1.5635, .055), (.19, 0, 0), (0, 0, .13), 0, 1, .10, .90, .02, .42); [m.box((.75 + dx, -1.66, .43), (.10, .004, .12), 'Plain', WHITE, .001, rot=(0, a, 0)) for dx, a in ((-.05, .18), (.04, -.22))]
    # posters: calendar over the left desk, the cat poster over the right desk, a band poster on the back wall
    m.grid((-W + .01, 1.95, 1.85), (0, .7, 0), (0, 0, .7), 1, 1, 'DormPoster', (1, 1, 1), (.5, .5), uvo=(0, 0))
    m.grid((W - .01, 1.65, 1.85), (0, -.7, 0), (0, 0, .7), 1, 1, 'DormPoster', (1, 1, 1), (.5, .5), uvo=(.5, 0))
    m.grid((1.5, BK + .01, 1.40), (-.75, 0, 0), (0, 0, .75), 1, 1, 'DormPoster', (1, 1, 1), (.5, .5), uvo=(.5, .5))
    m.build()
    l = Mesh('Laptop_Screen', (-1.565, 1.78, .905)); c_ = Vector((-1.5675, 1.78, .905)); t_ = Vector((math.sin(-.22), 0, math.cos(-.22))); o_ = c_ - t_ * .108 + Vector((.0005, -.165, 0)); printed(l, o_, (0, .33, 0), t_ * .216, 0, 1); done(l)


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


def limb(name, piv, p, col, tip=None, tipcol=None, y=0):
    """an arm of its own, turning round the shoulder"""
    a = Mesh(name, (piv[0], 0, piv[1])); shapes = [p] + ([tip] if tip else [])
    for q in shapes: standee(a, q, .012)
    ink(a, p, -.004 + y, col); tip and ink(a, tip, -.008 + y, tipcol or col)
    for q in shapes: back(a, q, col, .036)
    done(a)


def warden():
    """the housemaster: square cap, walrus moustache, whistle, a clipboard that has your name on it"""
    H = 1.45; body = ghost_line(H, .43, .42, .34); C = (.90, .96, .90); NAVY = (.13, .19, .42)
    b = Mesh('Warden_Body'); standee(b, body); ink(b, body, -.002, C); back(b, body, C)
    cape = soft([(-.42, .30), (-.40, .66), (-.33, .90), (-.12, .96), (0, .84), (.12, .96), (.33, .90), (.40, .66), (.42, .30), (.30, .34), (.10, .28), (-.10, .28), (-.30, .34)], 1); ink(b, cape, -.006, NAVY)      # the uniform he refused to hand back
    for q in S: ink(b, soft([(q * .10, .97), (q * .30, .92), (q * .24, .80), (q * .06, .84)], 1), -.012, (.22, .32, .62)); ink(b, rect(q * .30, .955, .16, .045, .01), -.014, (.96, .80, .28), t=.003, rim=.006)
    for z in (.70, .56, .42): ink(b, ell(0, z, .022, .022, 12), -.014, (.96, .80, .28), t=.003, rim=.006, grad=0)
    cap = spline(sym([(0, H + .17), (.24, H + .15), (.33, H + .05), (.25, H - .05), (0, H - .04)]), 4)
    ink(b, cap, -.010, NAVY); ink(b, soft([(-.33, H - .10), (.33, H - .10), (.28, H - .02), (-.28, H - .02)], 1), -.014, (.07, .09, .20))
    ink(b, star(0, H + .06, .065), -.018, (.98, .82, .25), t=.003, rim=.006, grad=0)
    line(b, [(-.15, .98), (0, .80), (.15, .98)], .008, -.018, (.90, .24, .26)); ink(b, rect(.015, .765, .085, .05, .01), -.022, (.98, .88, .34), t=.003, rim=.006)
    done(b)
    st = spline(sym([(0, 1.005), (.05, 1.035), (.13, 1.03), (.23, .95), (.17, .955), (.10, .93), (0, .965)]), 4); m = Mesh('Warden_Extra', (0, 0, 1.0)); ink(m, st, -.044, (.62, .62, .66), t=.004, rim=.010); [line(m, [(q * .13, 1.29), (q * .05, 1.265)], .018, -.044, (.62, .62, .66)) for q in S]; done(m)
    limb('Warden_ArmL', (-.36, .84), stroke([(-.36, .84), (-.52, .74), (-.60, .92)], [.075, .065, .055]), NAVY, ell(-.61, .97, .075, .075, 18), C)
    a = Mesh('Warden_ArmR', (.36, 0, .84)); p = stroke([(.36, .84), (.50, .66), (.40, .56)], [.075, .065, .055]); standee(a, p, .012); board = turn(rect(.55, .66, .26, .34, .01), -.16, .55, .66); standee(a, board, .010); ink(a, p, -.004, NAVY); ink(a, board, -.012, (.62, .44, .26)); dot(a, turn(rect(.55, .64, .20, .26, 0), -.16, .55, .66), -.020, WHITE)
    ink(a, turn(rect(.55, .82, .09, .035, .01), -.16, .55, .66), -.022, (.72, .74, .78), t=.003, rim=.005)
    for k in range(3): line(a, [(.485 + .010 * k, .735 - k * .06), (.625 + .010 * k, .712 - k * .06)], .006, -.024, (.30, .30, .40))
    line(a, [(.50, .55), (.53, .52), (.60, .58)], .010, -.026, (.88, .20, .22)); ink(a, ell(.42, .55, .06, .06, 16), -.028, C); back(a, p, NAVY, .036); done(a)
    for k in range(4): face(f'Warden_Face{k}', k, 0, 1.13, 1.15)
    hand('Warden_Hand', 3, 1.0, C)


def tall():
    """from the balcony: long black hair, long arms, a clothes peg she never found again"""
    H = 1.95; body = ghost_line(H, .34, .27, .25, 4, .10); C = (.80, .95, 1.0); HAIR = (.10, .08, .20)
    b = Mesh('Tall_Body'); standee(b, body); ink(b, body, -.002, C); back(b, body, C)
    hair = spline(sym([(0, H + .10), (.19, H + .06), (.31, H - .16), (.33, 1.35), (.36, .98), (.25, .90), (.24, 1.20), (.215, 1.60), (.17, 1.80), (.06, 1.835), (0, 1.80)]), 5); standee(b, hair, .020); ink(b, hair, -.008, HAIR); back(b, hair, HAIR, .046)
    for q in S: [line(b, [(q * (.27 + d_), H - .22), (q * (.285 + d_), 1.30), (q * (.29 + d_), 1.02)], .005, -.016, (.34, .28, .56)) for d_ in (-.025, .02)]
    ink(b, spline(sym([(0, 1.93), (.10, 1.92), (.17, 1.82), (.15, 1.765), (.08, 1.80), (0, 1.765)]), 4), -.012, HAIR, t=.003, rim=.004)                                # fringe
    ink(b, turn(rect(.19, 1.86, .045, .13, .01), -.5, .19, 1.86), -.022, (.98, .70, .22), t=.004, rim=.008); line(b, [(.165, 1.835), (.215, 1.80)], .005, -.030, INK)
    for z in (1.12, .84, .56): line(b, [(-.20, z), (-.10, z - .03), (0, z + .01), (.12, z - .02), (.20, z)], .007, -.010, (.46, .70, .88))
    done(b)
    for q, n in ((-1, 'L'), (1, 'R')): limb('Tall_Arm' + n, (q * .22, 1.42), stroke([(q * .22, 1.42), (q * .42, 1.18), (q * .46, .84), (q * .40, .60)], [.065, .055, .048, .042]), C, spline([(q * .40, .64), (q * .48, .56), (q * .46, .42), (q * .41, .52), (q * .38, .40), (q * .35, .52), (q * .30, .45), (q * .33, .58)], 3), C)
    for k in range(4): face(f'Tall_Face{k}', k, 0, 1.62, 1.10, glowy=(.80, .30, 1.0) if k in (0, 3) else None)
    hand('Tall_Hand', 4, 1.35, C)


def hanger():
    """the coat nobody bought: still on its hanger, price tag and all"""
    C = (.62, .40, .88); C2 = (.42, .26, .66)
    b = Mesh('Hanger_Body')
    body = spline(sym([(0, .05), (.22, .02), (.36, .18), (.37, .50), (.42, .72), (.31, .86), (.25, 1.02), (.14, 1.13), (0, 1.16)]), 5); hem = [(x, z + .05 * abs(math.sin(x * 14))) for x, z in body]
    hook = stroke([(0, 1.12), (0, 1.26), (.07, 1.34), (.13, 1.29), (.115, 1.23)], .017); bar = stroke([(-.44, .80), (0, 1.18), (.44, .80)], .020)
    standee(b, bar, .020); standee(b, hook, .020); standee(b, hem); ink(b, bar, .006, (.86, .66, .36)); ink(b, hook, -.004, (.78, .80, .86), t=.004, rim=.010)
    ink(b, hem, -.002, C); back(b, hem, C)
    line(b, [(0, .70), (0, .12)], .010, -.008, C2); [ink(b, ell(.045, z, .020, .020, 12), -.010, (.98, .86, .40), t=.003, rim=.006, grad=0) for z in (.60, .44, .28)]
    ink(b, spline(sym([(0, .68), (.18, .70), (.23, .86), (.16, 1.04), (0, 1.09)]), 4), -.008, (.97, .94, 1.0))
    for q in S: ink(b, turn(rect(q * .20, .24, .17, .13, .02), q * .1, q * .20, .24), -.008, C2); line(b, [(q * .07, .68), (q * .08, .50)], .007, -.014, (.95, .92, .98)); dot(b, ell(q * .08, .48, .018, .018, 8), -.018, (.95, .92, .98))
    done(b)
    t = Mesh('Hanger_Extra', (-.30, 0, .84)); line(t, [(-.30, .84), (-.36, .70)], .004, -.020, WHITE); tag = [(-.45, .68), (-.27, .68), (-.27, .44), (-.45, .44)]; standee(t, tag, -.004); ink(t, tag, -.022, (.98, .90, .52), t=.003, rim=.008); [line(t, [(-.41 + dx * .055, .63), (-.41 + dx * .055, .56)], .008, -.030, (.80, .22, .26)) for dx in (0, 1, 2)]; line(t, [(-.42, .50), (-.30, .50)], .008, -.030, INK); done(t)
    for q, n in ((-1, 'L'), (1, 'R')): limb('Hanger_Arm' + n, (q * .36, .76), stroke([(q * .34, .78), (q * .56, .60), (q * .62, .36)], [.095, .09, .085]), C, rect(q * .62, .30, .19, .10, .03), C2)
    for k in range(4): face(f'Hanger_Face{k}', k, 0, .88, .84)
    hand('Hanger_Hand', 3, .9, C2)


def roomie():
    """the roommate who sleeps upstairs: nightcap, eye mask, one bunny slipper, always upside down"""
    H = 1.02; body = ghost_line(H, .38, .42, .35, 4, .06); C = (1.0, .84, .90)
    b = Mesh('Roomie_Body'); standee(b, body); ink(b, body, -.002, C); back(b, body, C)
    for x, z in ((-.24, .20), (.02, .16), (.25, .24), (-.12, .34), (.16, .36), (-.30, .42)): dot(b, star(x, z, .035), -.012, (.96, .58, .70))
    band_ = soft([(-.33, H - .16), (.33, H - .16), (.30, H - .05), (-.30, H - .05)], 2); ink(b, band_, -.012, WHITE)
    ink(b, rect(0, H - .21, .46, .11, .04), -.014, (.44, .66, .98)); line(b, [(-.16, H - .20), (-.11, H - .225), (-.06, H - .20)], .007, -.022); line(b, [(.06, H - .20), (.11, H - .225), (.16, H - .20)], .007, -.022); done(b)
    c = Mesh('Roomie_Extra', (0, 0, H - .08)); cap = soft([(-.29, H - .10), (.29, H - .10), (.14, H + .16), (.16, H + .40), (.04, H + .20)], 2); standee(c, cap, .020); ink(c, cap, -.004, (.34, .50, .95)); back(c, cap, (.34, .50, .95), .040)
    for x_, z_, w_, a_ in ((.03, H + .035, .30, .10), (.095, H + .165, .13, .16)): dot(c, turn(rect(x_, z_, w_, .034, 0), a_, x_, z_), -.012, WHITE)
    ink(c, ell(.165, H + .44, .075, .075, 18), -.010, WHITE); back(c, ell(.165, H + .44, .075, .075, 18), WHITE, .042); done(c)
    for q, n in ((-1, 'L'), (1, 'R')): limb('Roomie_Arm' + n, (q * .33, .60), stroke([(q * .33, .60), (q * .52, .78), (q * .58, 1.02)], [.07, .062, .055]), C, ell(q * .585, 1.09, .08, .07, 18), C if q < 0 else (.98, .98, .96))
    for k in range(4): face(f'Roomie_Face{k}', k, 0, .55, 1.08)
    hand('Roomie_Hand', 3, .95, C)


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
