# The lecture hall for level 11 from afternoon to night, its props, the anomaly parts, the paper class and the corridor outside.
# blender -b -P exam.py -- hall|class|walk|stair      writes Exam.fbx, Class.fbx, ExamWalk.fbx or ExamStair.fbx into the current folder
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import kit
S = (-1, 1)
CREAM = (.96, .94, .87); MINT = (.55, .77, .69); MINT2 = (.40, .60, .54); DESK = (.93, .82, .62); CHAIR = (.33, .50, .66); STEEL = (.74, .76, .78)
ALU = (.86, .88, .89); WOODT = (.70, .48, .28); INK = (.05, .035, .07); KRAFT = (.76, .55, .35); WHITE = (.97, .96, .93); CUT = (.97, .95, .89)
YEL = (.99, .80, .16); RED = (.86, .16, .14); BLUSH = (1.0, .52, .52); TERRA = (.92, .90, .87); TIER = (.80, .82, .80)
W = 6.2; FRONT = 14.6; CEIL = 5.8; PLAT = 2.1
WINS = (5.6, 8.1, 10.6, 13.1); WW = 1.0; SILL = 2.4; WTOP = 5.2
SEATS = (1.8, 3.3, 4.8)


def tier(r): return 2.4 + 2 * r, 2.1 - .45 * (r + 1)


# Occlusion is stored per corner. A wall with four corners turns into one black smear as soon as a corner sits inside another box, so the big surfaces are cut into
# small squares (fine() below) and the darkest value is lifted: corners of the room stay soft instead of dirty.
_bake = kit.bake
LIFT = dict(Stair=.62, Stair_Front=.62, Walls=.66, Floor=.62, Walk=.62, Windows=.45, Board=.40)
def bake(o):
    _bake(o); a = o.data.color_attributes['Tint'].data; c = np.empty(len(a) * 4, 'f'); a.foreach_get('color', c); k = LIFT.get(o.name, .30); c[3::4] = k + (1 - k) * c[3::4]; a.foreach_set('color', c)
kit.bake = bake
def fine(m, o, u, v, mat, col, uvs, cell=.32, **k): m.grid(o, u, v, max(1, round(Vector(u).length / cell)), max(1, round(Vector(v).length / cell)), mat, col, uvs, **k)
def printed(m, o, u, v, cx, cy, w=1, h=1, y0=0., y1=1.):
    """one picture of the 4 x 4 print sheet. y0, y1: part of the cell, from the bottom"""
    m.grid(o, u, v, 1, 1, 'ExamPrint', (1, 1, 1), (w / 4, h / 4 * (y1 - y0)), uvo=(cx / 4, 1 - (cy + h) / 4 + h / 4 * y0))


def note(m, o, u, v, cx, cy, x0=0., x1=1., y0=0., y1=1.):
    """part of one of the eight cells in the lower half of the exam sheet. x0..x1, y0..y1: which part, from the lower left"""
    m.grid(o, u, v, 1, 1, 'Exam', (1, 1, 1), ((x1 - x0) / 4, (y1 - y0) / 4), uvo=((cx + x0) / 4, (1 - cy) / 4 + y0 / 4))


# ---------- cut card helpers (as in court.py) ----------
def ell(x, z, rx, rz, n=30, p=1.0): return [(x + rx * math.copysign(abs(math.cos(t)) ** p, math.cos(t)), z + rz * math.copysign(abs(math.sin(t)) ** p, math.sin(t))) for t in (2 * PI * k / n for k in range(n))]
def sym(half): return half + [(-x, z) for x, z in half[::-1] if abs(x) > 1e-6]


def spline(p, k=5):
    o = []; n = len(p)
    for i in range(n):
        a, b, c, d = (Vector(p[(i + j) % n]) for j in (-1, 0, 1, 2))
        for t in (j / k for j in range(k)): o.append(tuple(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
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
def back(m, p, col, y=.040, grad=.10): card(m, p, y, col, 'Print', .003, 0, grad, .9)  # art on the back, seen from behind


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


def eyes2(m, x, z, rx, rz, y, look=(0, 0), white=WHITE, pr=.45):
    for q in S:
        ink(m, ell(q * x, z, rx, rz, 22), y, white, t=.003, rim=.008, grad=0)
        px, pz = q * x + look[0] * rx * .45, z + look[1] * rz * .4
        dot(m, ell(px, pz, rx * pr, rz * pr * 1.1, 16), y - .004, INK)
        dot(m, ell(px + rx * pr * .35, pz + rz * pr * .4, rx * pr * .35, rz * pr * .35, 10), y - .006, (1, 1, 1))


def happy(m, x, z, w, y, up=True):
    for q in S: line(m, [(q * x + w * math.cos(a), z + (1 if up else -1) * w * .7 * math.sin(a)) for a in np.linspace(.15, PI - .15, 10)], .010, y)


def blush(m, x, z, r, y): [dot(m, ell(q * x, z, r * 1.25, r * .7, 16), y, BLUSH) for q in S]


def onx(x0):
    """cards drawn in the xz plane stand on the left wall at x0 and face into the room (+x)"""
    return lambda p: (x0 - p[1], p[0], p[2])


# ---------------------------------------------------------------- the hall (Blender x right, y forward, z up)
def floors():
    m = Mesh('Floor')
    def top(x0, y0, x1, y1, z, col): fine(m, (x0, y0, z), (x1 - x0, 0, 0), (0, y1 - y0, 0), 'Terrazzo', col, ((x1 - x0) * .5, (y1 - y0) * .5), uvo=(x0 * .5, y0 * .5))
    m.box((0, 1.2, PLAT / 2), (2 * W, 2.4, PLAT), 'Terrazzo', TERRA, .015, den=.50); top(-W, 0, W, 2.38, PLAT + .004, TERRA)
    for r in range(4):
        y0, h = tier(r)
        for q in S: m.box((q * (W + .75) / 2, y0 + 1, h / 2), (W - .75, 2, h), 'Terrazzo', TIER, .015, den=.50); top(min(q * .77, q * W), y0 + .02, max(q * .77, q * W), y0 + 1.98, h + .004, TIER)
        for half in (0, 1):
            hh = h + .225 * (1 - half)
            m.box((0, y0 + .5 + half, hh / 2), (1.5, 1, hh), 'Terrazzo', TERRA, .012, den=.50); top(-.74, y0 + half + .02, .74, y0 + half + .93, hh + .004, TERRA)
    m.box((0, 10.65, .075), (1.5, .5, .15), 'Terrazzo', TERRA, .01, den=.50)
    top(-W, 10.4, W, FRONT, 0, TERRA)
    # the yellow edges of the steps, and the same edges gone wrong
    for name, col in (('Strips', YEL), ('Strips_Odd', (.66, .20, .92))):
        e = Mesh(name)
        for r in range(4):
            y0, h = tier(r)
            for half in (0, 1): e.box((0, y0 + half + .96, h + .225 * (1 - half) + .006), (1.5, .07, .014), 'Steel', col, .004)
        e.box((0, 10.86, .156), (1.5, .07, .014), 'Steel', col, .004); done(e)
    # parapet at the platform edge, a handrail along the aisle
    for q in S:
        m.box((q * (W + .8) / 2, 2.36, PLAT + .34), (W - .8, .10, .68), 'Paint', MINT2, .02)
        m.tube([(q * .8, 2.36, PLAT + .72), (q * 6.1, 2.36, PLAT + .72)], .025, 'Steel', ALU, 8)
        m.tube([(q * .82, 2.36, PLAT + .72), (q * .82, 2.36, PLAT)], .022, 'Steel', ALU, 8)
    m.build()


def walls():
    w = Mesh('Walls')
    def quad(o, u, v, nu, nv, col, mat='Paint', uvs=None):
        L = Vector(u).length; H = Vector(v).length
        w.grid(o, u, v, max(nu, round(L / .32)), max(nv, round(H / .32)), mat, col, uvs or (L / 2.5, H / 2.5))
    secs = [(0, 2.4, PLAT)] + [(tier(r)[0], tier(r)[0] + 2, tier(r)[1]) for r in range(4)] + [(10.4, FRONT, 0)]
    # right wall: wainscot, trim, cream above
    for y0, y1, f in secs:
        quad((W, y1, f), (0, y0 - y1, 0), (0, 0, 1.1), 2, 1, MINT)
        w.box((W - .01, (y0 + y1) / 2, f + 1.12), (.03, y1 - y0, .05), 'Paint', MINT2, .01)
        quad((W, y1, f + 1.1), (0, y0 - y1, 0), (0, 0, CEIL - f - 1.1), 2, 3, CREAM)
    # left wall with four tall windows
    for y0, y1, f in secs:
        quad((-W, y0, f), (0, y1 - y0, 0), (0, 0, 1.1), 2, 1, MINT)
        w.box((-W + .01, (y0 + y1) / 2, f + 1.12), (.03, y1 - y0, .05), 'Paint', MINT2, .01)
        if f + 1.1 < SILL: quad((-W, y0, f + 1.1), (0, y1 - y0, 0), (0, 0, SILL - f - 1.1), 2, 1, CREAM)
        else: quad((-W, y0, f + 1.1), (0, y1 - y0, 0), (0, 0, CEIL - f - 1.1), 2, 3, CREAM)
    edges = [4.4] + [v for c in WINS for v in (c - WW, c + WW)] + [FRONT]
    for a, b in zip(edges[::2], edges[1::2]):
        if b - a > .01: quad((-W, a, SILL), (0, b - a, 0), (0, 0, WTOP - SILL), 1, 2, CREAM)
    quad((-W, 4.4, WTOP), (0, FRONT - 4.4, 0), (0, 0, CEIL - WTOP), 8, 1, CREAM)
    # back wall with the door, front wall behind the board
    for x0, x1 in ((-W, -.62), (.62, W)):
        quad((x0, 0, PLAT), (x1 - x0, 0, 0), (0, 0, 1.1), 3, 1, MINT); quad((x0, 0, PLAT + 1.1), (x1 - x0, 0, 0), (0, 0, CEIL - PLAT - 1.1), 3, 2, CREAM)
    quad((-.62, 0, PLAT + 2.25), (1.24, 0, 0), (0, 0, CEIL - PLAT - 2.25), 1, 1, CREAM)
    for x in S: w.box((x * (W + .62) / 2, .01, PLAT + 1.12), (W - .62, .03, .05), 'Paint', MINT2, .01)   # the rail stops at the door frame
    quad((W, FRONT, 0), (-2 * W, 0, 0), (0, 0, 1.0), 6, 1, MINT); quad((W, FRONT, 1.0), (-2 * W, 0, 0), (0, 0, CEIL - 1.0), 6, 3, CREAM)
    w.box((0, FRONT - .01, 1.02), (2 * W, .03, .05), 'Paint', MINT2, .01)
    # ceiling of acoustic tiles with a cornice
    w.grid((-W, 0, CEIL), (2 * W, 0, 0), (0, FRONT, 0), 36, 42, 'Ceiling', (1, 1, 1), (2 * W / 1.2, FRONT / 1.2))
    for x in S: w.box((x * (W - .05), FRONT / 2, CEIL - .05), (.10, FRONT, .10), 'Paint', CREAM, .02)
    w.box((0, .05, CEIL - .05), (2 * W, .10, .10), 'Paint', CREAM, .02); w.box((0, FRONT - .05, CEIL - .05), (2 * W, .10, .10), 'Paint', CREAM, .02)
    w.build()


def windows():
    m = Mesh('Windows')
    for c in WINS:
        a, b = c - WW, c + WW
        m.box((-W + .02, c, SILL - .03), (.30, 2 * WW + .1, .06), 'Plain', WHITE, .015)  # sill
        for z in (SILL + .02, WTOP - .02, 4.35): m.box((-W, c, z), (.10, 2 * WW, .05), 'Steel', ALU, .01)
        for y in (a + .02, b - .02, c): m.box((-W, y, (SILL + WTOP) / 2), (.10, .05, WTOP - SILL), 'Steel', ALU, .01)
        for k in (.5, 1.5): m.box((-W - .01, a + k * WW, 4.35 + (WTOP - 4.35) / 2), (.05, .03, WTOP - 4.35), 'Steel', ALU, .008)
        m.tube([(-W + .2, a - .3, WTOP + .25), (-W + .2, b + .3, WTOP + .25)], .015, 'Steel', ALU, 6)
        for q, y in ((-1, a), (1, b)):  # curtains gathered at both sides
            def wave(p, s, t, y=y, q=q): return Vector((p.x + .06 * math.sin(s * 14) * (1 - .3 * t), p.y, p.z))
            m.grid((-W + .16, y - q * .02 - .22 * (q < 0), SILL - .25), (0, .22, 0), (0, 0, WTOP + .25 - SILL + .25), 14, 4, 'Cloth', (.62, .80, .74), (2, 3), fn=wave)
    m.build()
    # the painted afternoon behind the glass
    s = Mesh('Sky'); s.grid((-9.8, -7, -3), (0, 30, 0), (0, 0, 14), 8, 4, 'DaySky', (1, 1, 1), (1, 1)); done(s, False, False)


def board():
    m = Mesh('Board')
    m.grid((-3.6, FRONT - .03, 1.0), (7.2, 0, 0), (0, 0, 2.4), 6, 2, 'Chalkboard', (1, 1, 1), (1, 1))
    for z in (1.0, 3.4): m.box((0, FRONT - .04, z), (7.32, .06, .07), 'Steel', ALU, .012)
    for x in S: m.box((x * 3.63, FRONT - .04, 2.2), (.07, .06, 2.47), 'Steel', ALU, .012)
    m.box((0, FRONT - .10, .99), (7.2, .14, .03), 'Steel', ALU, .008)
    for k, (x, c) in enumerate(((-2.2, WHITE), (-2.08, YEL), (-1.98, (.98, .60, .70)), (1.6, WHITE), (2.6, (.60, .80, 1)))):
        m.tube([(x, FRONT - .11, 1.02), (x + .08, FRONT - .12, 1.02)], .007, 'Plain', c, 6)
    m.box((-.9, FRONT - .11, 1.03), (.16, .06, .045), 'Plain', (.20, .24, .40), .01); m.box((-.9, FRONT - .11, 1.06), (.16, .06, .02), 'Cloth', (.92, .92, .88), .004)
    # sign above the board, the rolled projector screen, wall TV, speakers, the timetable
    m.box((0, FRONT - .04, 4.25), (3.3, .05, .72), 'Wood', (.95, .90, .80), .02); m.box((0, FRONT - .02, 4.25), (3.44, .04, .84), 'Wood', (.62, .16, .14), .02)
    m.box((0, FRONT - .12, 5.45), (7.6, .16, .16), 'Plain', (.90, .90, .88), .04)
    m.box((-5.0, FRONT - .06, 3.6), (1.3, .08, .76), 'Plain', (.08, .09, .10), .02); m.box((-5.0, FRONT - .015, 3.6), (.16, .03, .3), 'Steel', STEEL, .01)
    for x in S: m.box((x * 5.9, FRONT - .18, 5.25), (.32, .28, .44), 'Plain', (.20, .21, .23), .04)
    # right wall: bulletin board with posters, air conditioner, the front door, a broom and a bin
    m.xf.append(lambda p: (W - .03 + p[1], -p[0], p[2]))  # u runs to the viewer's right on the right wall
    m.grid((-9.6, 0, 2.15), (3.6, 0, 0), (0, 0, 1.45), 2, 1, 'Cork', (1, 1, 1), (2, 1))
    for k, (y0, z0, u, v) in enumerate(((7.15, 2.35, .5, 0), (8.2, 2.25, .5, .5))):
        m.grid((-(y0 + .85), -.012, z0), (.85, 0, 0), (0, 0, 1.15), 1, 1, 'Poster', (1, 1, 1), (.5, .5), uvo=(u, v))
    m.xf.pop()
    m.box((W - .012, 7.8, 2.15 + 1.45 / 2), (.02, 3.8, 1.6), 'Wood', WOODT, .006)
    m.box((W - .04, 13.0, 1.12), (.08, 1.3, 2.26), 'Wood', (.62, .42, .26), .02); m.box((W - .05, 13.0, 1.72), (.06, .42, .5), 'Plain', (.18, .24, .30), .01)
    m.box((W - .10, 12.5, 1.05), (.06, .04, .22), 'Steel', STEEL, .01)
    m.lathe((5.6, 14.2, 0), [(0, 0), (.18, 0), (.21, .55), (.18, .56), (0, .52)], 'Plain', (.30, .55, .70), 16)
    m.tube([(5.95, 14.35, 0.05), (5.85, 14.3, 1.35)], .016, 'Wood', WOODT, 6); m.box((5.96, 14.36, .12), (.32, .06, .18), 'Plain', (.86, .70, .30), .02)
    # back wall: door frame, exit sign, fire extinguisher, the room plate
    for x in S: m.box((x * .66, .04, PLAT + 1.12), (.08, .10, 2.26), 'Steel', ALU, .01)
    m.box((0, .04, PLAT + 2.27), (1.4, .10, .08), 'Steel', ALU, .01)
    m.box((-1.7, .04, PLAT + 1.55), (.62, .04, .30), 'Plain', (.98, .97, .94), .01)
    # umbrella stand by the back door, the rules on the back wall and on the parapet in front of you
    m.lathe((-1.18, .30, PLAT), [(0, 0), (.15, 0), (.16, .40), (.145, .41), (.13, .02), (0, .02)], 'Plain', (.36, .42, .50), 18)
    m.box((-3.0, .02, PLAT + 1.62), (.98, .03, .98), 'Wood', WOODT, .008); printed(m, (-2.54, .045, PLAT + 1.16), (-.92, 0, 0), (0, 0, .92), 0, 0)
    m.box((1.55, 2.295, PLAT + .36), (.60, .02, .60), 'Wood', WOODT, .006); printed(m, (1.83, 2.28, PLAT + .08), (-.56, 0, 0), (0, 0, .56), 0, 0)
    m.build()
    # things that have a second, wrong version: exit sign, timetable, good luck poster, fire extinguisher
    for name, n in (('Exit', 0), ('Exit_Nap', 1)):
        e = Mesh(name); e.box((0, .07, PLAT + 2.56), (.86, .06, .33), 'Plain', WHITE, .01)
        if n: printed(e, (.41, .105, PLAT + 2.412), (-.82, 0, 0), (0, 0, .295), 0, 1, y0=.32, y1=.68)
        else: e.grid((.41, .105, PLAT + 2.412), (-.82, 0, 0), (0, 0, .295), 1, 1, 'ExitSign', (1, 1, 1), (1, 1))
        done(e, False, False)
    t = Mesh('Table'); t.grid((-5.6, FRONT - .02, 1.6), (1.2, 0, 0), (0, 0, 1.5), 1, 1, 'Poster', (1, 1, 1), (.5, .5), uvo=(0, .5)); done(t)
    t = Mesh('Table_Odd'); printed(t, (-5.6, FRONT - .02, 1.6), (1.2, 0, 0), (0, 0, 1.5), 2, 0); done(t)
    for name in ('Luck', 'Luck_Odd'):
        t = Mesh(name); t.xf.append(lambda p: (W - .042 + p[1], -p[0], p[2])); o, u, v = (-7.0, 0, 2.3), (.85, 0, 0), (0, 0, 1.15)
        t.grid(o, u, v, 1, 1, 'Poster', (1, 1, 1), (.5, .5), uvo=(0, 0)) if name == 'Luck' else printed(t, o, u, v, 1, 0); done(t)
    x = Mesh('Extinguisher', (2.0, .30, PLAT)); x.lathe((2.0, .30, PLAT), [(0, 0), (.10, 0), (.10, .46), (.07, .52), (.03, .56), (0, .56)], 'Shiny', RED, 16); x.tube([(2.0, .30, PLAT + .56), (2.0, .30, PLAT + .62), (2.08, .30, PLAT + .62)], .012, 'Steel', STEEL, 6)
    x.box((2.0, .395, PLAT + .28), (.12, .012, .14), 'Plain', WHITE, .003); x.tube([(2.03, .30, PLAT + .58), (2.12, .30, PLAT + .48), (2.12, .34, PLAT + .20)], .014, 'Rubber', INK, 8); done(x)
    b = Mesh('Boba', (2.0, .30, PLAT)); H_ = .66; n = 28; pr = [(.13, 0), (.17, H_)]
    for (r0, z0), (r1, z1) in zip(pr, pr[1:]):                                     # the label wraps the cup twice, one picture faces the room
        vs = [(2.0 + r * math.cos(2 * PI * i / n), .30 + r * math.sin(2 * PI * i / n), PLAT + z) for r, z in ((r0, z0), (r1, z1)) for i in range(n + 1)]
        for i in range(n):
            a = (i / n * 2 + .5) % 1; b_ = a + 2 / n; q = [i, i + 1, i + n + 2, i + n + 1]; b.add([vs[k] for k in q], [[0, 1, 2, 3]], [[(.25 + .25 * a, .50), (.25 + .25 * min(1, b_), .50), (.25 + .25 * min(1, b_), .75), (.25 + .25 * a, .75)]], 'ExamPrint', (1, 1, 1))
    b.lathe((2.0, .30, PLAT + H_), [(.172, -.01), (.182, 0), (.182, .02), (0, .03)], 'Shiny', (.95, .95, .97), 24); b.tube([(2.03, .30, PLAT + .4), (2.08, .30, PLAT + H_ + .34)], .022, 'Plain', (.92, .34, .50), 10); done(b)
    a = Mesh('Air', (W, 8.0, 4.85)); a.box((W - .14, 8.0, 4.89), (.26, 1.30, .30), 'Plain', (.80, .85, .88), .05); a.box((W - .16, 8.0, 4.70), (.24, 1.26, .08), 'Plain', (.42, .48, .54), .02)
    for k in range(4): a.box((W - .275, 8.0, 4.76 + k * .022), (.012, 1.16, .008), 'Plain', (.50, .56, .62), .002)
    a.box((W - .272, 8.42, 4.95), (.010, .14, .06), 'Plain', (.16, .34, .28), .002); a.box((W - .278, 8.44, 4.95), (.008, .03, .03), 'Glow', (.4, 1, .6), .002); a.tube([(W - .06, 7.42, 4.86), (W - .05, 7.30, 4.86), (W - .05, 7.30, 5.78)], .03, 'Plain', (.80, .85, .88), 8); a.build(False)
    f = Mesh('Air_Face', (W - .28, 8.0, 4.70)); f.xf.append(lambda p: (W - .285 + p[1], 8.0 - p[0], 4.85 + p[2]))
    for q in S: ink(f, ell(q * .27, .06, .085, .095, 24), 0, WHITE, t=.004, rim=.01, grad=0); dot(f, ell(q * .27 + .02, .05, .035, .045, 16), -.012, INK)
    ink(f, soft([(-.22, -.11), (.22, -.11), (.19, -.62), (.10, -.72), (-.10, -.72), (-.19, -.62)], 2), -.004, (.98, .42, .50), rim=.012); line(f, [(0, -.16), (0, -.52)], .008, -.018, (.74, .20, .32)); f.xf.pop(); done(f)
    u = Mesh('Umbrellas')
    for k, (dx, dy, c) in enumerate(((-.06, .03, (.86, .30, .34)), (.05, -.03, (.28, .46, .80)), (.0, .07, (.96, .78, .26)))):
        x, y = -1.18 + dx, .30 + dy; u.lathe((x, y, PLAT + .06), [(0, 0), (.012, .02), (.045, .42), (.030, .60), (0, .62)], 'Cloth', c, 10); u.tube([(x, y, PLAT + .66), (x, y, PLAT + .80), (x + .03, y, PLAT + .84), (x + .06, y, PLAT + .80)], .010, 'Wood', WOODT, 8)
    for x, y, r in ((-1.0, .55, .16), (-1.32, .62, .10)): u.add([(x + r * math.cos(a) * (1 + .2 * math.sin(a * 3)), y + r * .7 * math.sin(a), PLAT + .010) for a in np.linspace(0, 2 * PI, 18, endpoint=False)], [list(range(18))], [[(0, 0)] * 18], 'Shiny', (.62, .70, .76))
    done(u)


def lamps():
    m = Mesh('Lamps')
    for y in (3.6, 6.8, 10.0, 13.0):
        for x in (-3.6, 0, 3.6):
            m.box((x, y, CEIL - .03), (1.3, .34, .05), 'Steel', ALU, .01)
            for k in S: m.tube([(x - .58, y + k * .07, CEIL - .07), (x + .58, y + k * .07, CEIL - .07)], .022, 'Glow', (1, 1, 1), 10)
    done(m, False, False)


def desks():
    m = Mesh('Desks')
    for r in range(4):
        y0, h = tier(r)
        for q in S:
            m.box((q * 3.55, y0 + 1.62, h + .74), (5.0, .50, .04), 'Desk', DESK, .012, den=.6)
            m.box((q * 3.55, y0 + 1.86, h + .14), (5.0, .03, 1.18), 'Paint', MINT2, .01)
            for x in (1.15, 3.55, 5.95): m.box((q * x, y0 + 1.6, h + .36), (.04, .4, .72), 'Steel', STEEL, .006)
            for sx in SEATS:
                X = q * sx
                m.box((X, y0 + .98, h + .44), (.46, .42, .05), 'Plain', CHAIR, .02)
                m.box((X, y0 + .72, h + .80), (.46, .04, .42), 'Plain', CHAIR, .02, rot=(-.12, 0, 0))
                m.tube([(X, y0 + .98, h + .42), (X, y0 + .95, h)], .025, 'Steel', STEEL, 8)
                m.box((X, y0 + .95, h + .02), (.30, .30, .04), 'Steel', STEEL, .01)
                m.grid((X - .105, y0 + 1.46, h + .763), (.21, 0, 0), (0, .29, 0), 1, 1, 'Exam', (1, 1, 1), (.5, .5), uvo=(.5 if sx != 3.3 else 0, .5))
    # little things that never change: bottles, a pencil case, a bag on a seat
    for x, r in ((-4.25, 1), (2.6, 2), (4.1, 0)):
        y0, h = tier(r); m.lathe((x, y0 + 1.75, h + .76), [(0, 0), (.035, 0), (.035, .18), (.015, .22), (.015, .25), (0, .25)], 'Shiny', (.55, .80, .95), 12)
    y0, h = tier(3); m.box((-1.4, y0 + 1.72, h + .80), (.22, .08, .06), 'Cloth', (.86, .36, .40), .025)
    y0, h = tier(1); m.box((4.8, y0 + .96, h + .64), (.36, .22, .38), 'Cloth', (.25, .30, .42), .06)
    m.build()


def lectern():
    m = Mesh('Lectern')
    m.box((0, 12.05, .50), (1.8, .70, 1.0), 'Wood', WOODT, .02); m.box((0, 12.02, 1.03), (1.94, .82, .05), 'Desk', DESK, .012, den=.6)
    m.box((0, 11.69, .62), (1.2, .02, .38), 'Plain', (.96, .94, .88), .01)
    m.lathe((.62, 12.15, 1.055), [(0, 0), (.045, 0), (.05, .10), (0, .10)], 'Shiny', WHITE, 12); m.tube([(.665, 12.15, 1.13), (.71, 12.15, 1.11), (.71, 12.15, 1.08), (.67, 12.15, 1.07)], .008, 'Shiny', WHITE, 6)
    m.box((.2, 12.1, 1.062), (.24, .32, .012), 'Plain', (.55, .40, .25), .004); m.box((.2, 12.1, 1.07), (.21, .28, .006), 'Exam', WHITE, .002)
    m.box((-1.6, 13.4, .45), (.5, .5, .06), 'Plain', CHAIR, .02); m.box((-1.6, 13.64, .78), (.5, .05, .55), 'Plain', CHAIR, .02)
    m.tube([(-1.6, 13.4, .42), (-1.6, 13.4, .05)], .03, 'Steel', STEEL, 8)
    m.build()


def props():
    # the register on the front wall: number 8 has no name until the very end
    for name, k in (('Roster', 0), ('Roster_Full', 1)): t = Mesh(name); t.box((5.05, FRONT - .012, 2.35), (1.08, .016, 1.08), 'Wood', WOODT, .004); note(t, (4.55, FRONT - .023, 1.85), (1.0, 0, 0), (0, 0, 1.0), k, 0); done(t)
    # clock, every hand pivots on the centre
    C = (0, 0, 0)
    c = Mesh('Clock_Body'); c.lathe(C, [(0, -.02), (.47, -.02), (.48, .0), (.47, .05), (.44, .06), (.43, .02), (0, .02)], 'Plain', (.12, .12, .14), 40, axis=(0, -1, 0))
    n = 40; f = [(.43 * math.cos(2 * PI * i / n), -.025, .43 * math.sin(2 * PI * i / n)) for i in range(n)]
    c.add(f, [list(range(n))], [[(.5 + .5 * math.cos(2 * PI * i / n), .5 + .5 * math.sin(2 * PI * i / n)) for i in range(n)]], 'ClockFace', (1, 1, 1)); c.build(False)
    c = Mesh('Clock_13', C); c.add([(x, -.031, z) for x, _, z in f], [list(range(n))], [[(.75 + .25 * (.5 + .5 * math.cos(2 * PI * i / n)), .75 + .25 * (.5 + .5 * math.sin(2 * PI * i / n))) for i in range(n)]], 'ExamPrint', (1, 1, 1)); done(c)
    for name, L, wd, col, y in (('Clock_Hour', .23, .050, INK, -.04), ('Clock_Minute', .35, .034, INK, -.05), ('Clock_Second', .38, .010, RED, -.06)):
        h = Mesh(name, C); h.box((0, y, L / 2 - .05), (wd, .008, L + .1), 'Plain', col, .003)
        if name == 'Clock_Second': h.ball((0, y, 0), .025, 'Plain', RED, 10)
        h.build(False)
    # the box the papers go in; its pivot sits on the lectern
    b = Mesh('Box'); b.box((0, 0, .15), (.46, .34, .30), 'Corr', (.86, .64, .42), .01); b.box((0, 0, .302), (.30, .05, .006), 'Plain', INK, .002)
    b.box((0, -.172, .17), (.34, .004, .16), 'Plain', WHITE, .003); b.build(False)
    # ceiling fan: body stays, blades spin
    f = Mesh('Fan_Body', (0, 0, CEIL)); f.tube([(0, 0, CEIL), (0, 0, CEIL - .5)], .02, 'Steel', WHITE, 8)
    f.lathe((0, 0, CEIL - .66), [(0, 0), (.10, 0), (.14, .06), (.12, .14), (.03, .16), (0, .16)], 'Plain', WHITE, 16); f.build(False)
    f = Mesh('Fan_Blades', (0, 0, CEIL - .62))
    for k in range(3):
        a = 2 * PI * k / 3; d = Vector((math.cos(a), math.sin(a), 0)); s = Vector((-d.y, d.x, 0))
        f.box(tuple(Vector((0, 0, CEIL - .62)) + d * .42), (.66, .13, .012), 'Plain', (.95, .95, .93), .004, rot=(0, .06, a))
    f.box((0, 0, CEIL - .62), (.12, .12, .03), 'Steel', STEEL, .01); f.build(False)
    # pencil and banana stand on their tips
    p = Mesh('Pencil'); p.tube([(0, 0, .02), (0, 0, .15)], .0075, 'Plain', YEL, 6); p.lathe((0, 0, 0), [(0, 0), (.0072, .02), (0, .02)], 'Wood', (.94, .80, .60), 6)
    p.lathe((0, 0, -.001), [(0, 0), (.003, .008), (0, .008)], 'Plain', INK, 6); p.tube([(0, 0, .15), (0, 0, .175)], .0076, 'Plain', (.98, .60, .66), 8); p.build(False)
    b = Mesh('Banana'); pts = [(0, 0, .02 + .5 * t) for t in np.linspace(0, 1, 12)]; pts = [(.10 * math.sin(PI * t) - .02, 0, z) for (x, y, z), t in zip(pts, np.linspace(0, 1, 12))]
    rad = [.012 + .042 * math.sin(PI * min(1, t * 1.05)) ** .7 for t in np.linspace(0, 1, 12)]
    b.tube(pts, rad, 'Plain', (.99, .86, .20), 12); b.tube([(-.02, 0, 0), (-.018, 0, .03)], .012, 'Plain', (.32, .22, .10), 6); b.tube([pts[-1], (pts[-1][0] - .02, 0, pts[-1][2] + .06)], .014, 'Plain', (.45, .55, .20), 6)
    b.build(False)
    # an extra desk for floating
    d = Mesh('Float_Desk', (0, 0, .4)); d.box((0, .1, .74), (.62, .46, .04), 'Desk', DESK, .012, den=.6); d.box((0, .1, .55), (.56, .40, .3), 'Plain', (.30, .45, .58), .02)
    for x in S:
        for y in (-.1, .3): d.tube([(x * .27, y, .72), (x * .27, y, 0)], .015, 'Steel', STEEL, 6)
    d.box((0, -.42, .44), (.42, .40, .04), 'Plain', CHAIR, .02); d.box((0, -.62, .70), (.42, .04, .40), 'Plain', CHAIR, .02)
    for x in S:
        for y in (-.6, -.25): d.tube([(x * .18, y, .42), (x * .18, y, 0)], .013, 'Steel', STEEL, 6)
    d.grid((-.105, -.03, .763), (.21, 0, 0), (0, .29, 0), 1, 1, 'Exam', (1, 1, 1), (.5, .5), uvo=(0, .5)); d.build(False)
    # cardboard box that a whole student turns into, looking back at you
    k = Mesh('Kid_Box'); k.box((0, 0, .30), (.56, .46, .60), 'Kraft', (.98, .80, .56), .01)
    for q in S: k.box((q * .36, 0, .63), (.24, .44, .01), 'Kraft', (.92, .72, .48), .004, rot=(0, q * -.55, 0))
    k.box((0, -.231, .52), (.56, .004, .05), 'Plain', (.80, .62, .40), .002)
    for q in S: k.ball((q * .11, -.232, .42), (.05, .004, .035), 'Plain', INK, 12)
    k.build(False)
    # the giant eye outside, its sky and the purple glow sitting behind the back door
    s = Mesh('Eye_Sky'); s.grid((-9.6, -7, -3), (0, 30, 0), (0, 0, 14), 8, 4, 'EyeSky', (1, 1, 1), (1, 1)); done(s, False)
    e = Mesh('Eye_White', (-9.2, 10.4, 3.7)); e.xf.append(onx(-9.2))
    card(e, spline([(8.5, 3.7), (10.4, 2.45), (12.3, 3.7), (10.4, 4.95)], 6), 0, (.98, .94, 1.0), 'Plain', .02, 0, .2); e.xf.pop(); done(e)
    i = Mesh('Eye_Iris', (-9.15, 10.4, 3.7)); i.xf.append(onx(-9.15))
    dot(i, ell(10.4, 3.7, .78, .78, 40), 0, (.62, .20, .86)); dot(i, ell(10.4, 3.7, .52, .52, 30), -.004, (.88, .40, 1.0)); dot(i, ell(10.4, 3.7, .30, .30, 24), -.008, (.06, .02, .10))
    dot(i, ell(10.58, 3.9, .11, .11, 14), -.012, (1, 1, 1)); i.xf.pop(); done(i)
    # purple goo creeping round the back door
    g = Mesh('Goo_Door'); rnd = random.Random(11)
    for x, y, rx, ry in ((-.9, .25, .5, .22), (.95, .3, .45, .2), (0, .55, .4, .14), (-1.6, .2, .3, .14)):
        pts = [(x + rx * math.cos(a) * (1 + .25 * math.sin(a * 3 + x)), y + ry * math.sin(a) * (1 + .25 * math.sin(a * 5 + y))) for a in np.linspace(0, 2 * PI, 24, endpoint=False)]
        g.add([(p[0], p[1], PLAT + .006) for p in pts], [list(range(24))], [[(0, 0)] * 24], 'Goo', (1, 1, 1))
    for x in S:
        pts = [(x * .66 + .10 * math.cos(a) * (1 + .3 * math.sin(a * 4)), PLAT + .5 + .55 * math.sin(a)) for a in np.linspace(0, 2 * PI, 20, endpoint=False)]
        g.add([(p[0], .10, p[1]) for p in pts], [list(range(20))], [[(0, 0)] * 20], 'Goo', (1, 1, 1))
    done(g)
    # back door leaf, hinged on the left jamb
    d = Mesh('Door_Leaf', (-.6, .06, PLAT)); d.box((0, .06, PLAT + 1.1), (1.2, .05, 2.2), 'Wood', (.66, .46, .30), .015)
    d.box((0, .03, PLAT + 1.55), (.36, .01, .5), 'Plain', (.20, .26, .32), .005); d.box((.42, .02, PLAT + 1.0), (.04, .05, .18), 'Steel', STEEL, .01)
    d.box((0, .03, PLAT + .9), (.9, .02, .05), 'Steel', STEEL, .01); d.build(False)
    # school bell over the right of the board
    b = Mesh('Bell', (5.0, FRONT - .08, 4.75)); b.box((5.0, FRONT - .04, 4.75), (.22, .06, .22), 'Steel', (.30, .30, .32), .02)
    b.lathe((5.0, FRONT - .07, 4.75), [(0, 0), (.16, 0), (.16, .03), (.10, .10), (0, .12)], 'Shiny', RED, 20, axis=(0, -1, 0)); b.ball((5.0, FRONT - .20, 4.75), .025, 'Steel', STEEL, 10); b.build(False)
    # the cat of the campus asleep on the window sill, a chalk, a stack of handed in papers
    c = Mesh('Cat_Nap', (0, 0, 0)); O = (.98, .62, .28); O2 = (.86, .44, .18)
    c.ball((0, 0, .10), (.15, .25, .11), 'Plain', O, 20); c.ball((.02, .22, .11), (.10, .095, .085), 'Plain', O, 18)
    for q in S: c.lathe((.02 + q * .055, .23, .17), [(.034, 0), (.02, .035), (0, .065)], 'Plain', O2, 8); c.tube([(.115, .22 + q * .035 - .012, .125), (.12, .22 + q * .035, .119), (.115, .22 + q * .035 + .012, .125)], .005, 'Plain', INK, 5)
    for k in range(4): c.tube([(-.13 + .02 * abs(k - 1.5), -.16 + k * .08, .165), (0, -.16 + k * .08, .213), (.13 - .02 * abs(k - 1.5), -.16 + k * .08, .165)], .011, 'Plain', O2, 6)
    c.tube([(-.02, -.23, .06), (.13, -.18, .05), (.17, .0, .045), (.15, .12, .045)], [.035, .034, .03, .024], 'Plain', O2, 10); c.ball((.115, .22, .098), (.012, .014, .010), 'Plain', (.90, .46, .50), 8); c.build(False)
    c = Mesh('Chalk'); c.tube([(0, 0, 0), (.02, -.01, .11)], .014, 'Plain', WHITE, 8); c.build(False)
    c = Mesh('Paper_Pile'); rnd = random.Random(4)
    for k in range(6): c.box((rnd.uniform(-.012, .012), rnd.uniform(-.012, .012), .006 + k * .011), (.23, .31, .009), 'Plain', WHITE if k % 2 else (.93, .92, .87), .002, rot=(0, 0, rnd.uniform(-.09, .09)))
    c.grid((-.10, -.14, .0685), (.20, 0, 0), (0, .28, 0), 1, 1, 'Exam', (1, 1, 1), (.5, .5), uvo=(.5, .5)); c.build(False)
    # what may swim or walk by outside: paper cut fish, a whale and the cat at the size of a building. drawn facing the viewer, turned to the windows in Unity
    f = Mesh('Whale'); body = spline([(-1.5, .05), (-1.0, .55), (0, .72), (.9, .55), (1.45, .12), (1.9, .05), (2.25, .42), (2.42, .36), (2.2, -.02), (2.4, -.34), (2.2, -.40), (1.8, -.12), (1.1, -.38), (0, -.52), (-1.0, -.42)], 4)
    standee(f, body); ink(f, body, 0, (.30, .46, .72)); dot(f, spline([(-1.42, .0), (-.6, -.12), (.4, -.16), (1.0, -.24), (.2, -.42), (-.9, -.34)], 4), -.010, (.88, .92, .96)); ink(f, ell(-1.0, .14, .07, .08, 16), -.012, WHITE, t=.004, rim=.01, grad=0); dot(f, ell(-1.02, .14, .035, .042, 12), -.022, INK)
    line(f, [(-1.44, -.02), (-1.15, -.10), (-.85, -.06)], .016, -.014); ink(f, soft([(-.3, -.22), (.1, -.24), (-.05, -.72), (-.35, -.66)], 2), -.016, (.24, .38, .62)); done(f)
    for k, (c1, c2) in enumerate((((.98, .62, .22), (1, .92, .80)), ((.94, .36, .46), (1, .80, .60)), ((.98, .86, .30), (.30, .50, .86)))):
        f = Mesh(f'Fish{k}'); b_ = spline([(-.42, 0), (-.18, .20), (.14, .16), (.32, .04), (.50, .18), (.46, 0), (.50, -.18), (.32, -.04), (.14, -.16), (-.18, -.20)], 4); standee(f, b_); ink(f, b_, 0, c1); dot(f, soft([(-.10, .15), (.02, .15), (.02, -.15), (-.10, -.15)], 1), -.010, c2); ink(f, ell(-.27, .05, .035, .04, 12), -.012, WHITE, t=.003, rim=.007, grad=0); dot(f, ell(-.28, .05, .016, .02, 10), -.020, INK); done(f)
    g = Mesh('Big_Cat'); body = spline([(-1.9, 1.35), (-1.2, 1.85), (.2, 1.95), (1.5, 1.80), (1.95, 1.3), (1.8, .75), (.2, .62), (-1.6, .72)], 5); standee(g, body); ink(g, body, 0, O)
    for k in range(5): line(g, [(-.7 + k * .52, 1.90), (-.62 + k * .52, 1.45)], .055, -.012, O2)
    g_ = spline([(1.75, 1.45), (2.5, 1.7), (2.75, 2.5), (2.5, 3.1), (2.75, 3.2), (3.05, 2.5), (2.85, 1.5), (1.9, 1.05)], 4); standee(g, g_, .03); ink(g, g_, .012, O2); done(g)
    g = Mesh('Big_Cat_Head', (-1.9, 0, 1.75)); hd = spline(sym([(0, 1.12), (.42, 1.16), (.78, 1.42), (.86, 1.82), (.70, 2.24), (.36, 2.42), (0, 2.44)]), 5); hd = [(x - 1.9, z) for x, z in hd]
    for q in S:
        e = soft([(q * .30 - 1.9, 2.30), (q * .80 - 1.9, 2.00), (q * .82 - 1.9, 2.86)], 2); standee(g, e, .02); ink(g, e, .006, O); dot(g, soft([(q * .42 - 1.9, 2.32), (q * .72 - 1.9, 2.12), (q * .74 - 1.9, 2.62)], 2), -.004, (1, .72, .70))
    standee(g, hd); ink(g, hd, -.008, O)
    for k in (-1, 0, 1): line(g, [(k * .20 - 1.9, 2.40), (k * .16 - 1.9, 2.12)], .045, -.020, O2)
    for q in S: ink(g, ell(q * .34 - 1.9, 1.80, .19, .21, 26), -.020, (.98, .95, .60), t=.006, rim=.02, grad=0); dot(g, ell(q * .34 - 1.87, 1.80, .07, .16, 18), -.034, INK); dot(g, ell(q * .34 - 1.84, 1.88, .03, .04, 12), -.038, WHITE)
    dot(g, soft([(-2.0, 1.58), (-1.8, 1.58), (-1.9, 1.48)], 1), -.030, (.92, .46, .52)); line(g, [(-2.06, 1.40), (-1.98, 1.34), (-1.9, 1.44), (-1.82, 1.34), (-1.74, 1.40)], .018, -.030)
    for q in S: [line(g, [(q * .52 - 1.9, 1.52 + d_ * .08), (q * 1.05 - 1.9, 1.54 + d_ * .22)], .010, -.030, (.40, .28, .20)) for d_ in (-1, 0, 1)]
    done(g)
    for k, x in enumerate((-1.35, -.75, 1.0, 1.55)): g = Mesh(f'Big_Cat_Leg{k}', (x, 0, .95)); l = soft([(x - .22, 1.0), (x + .22, 1.0), (x + .20, -.60), (x - .28, -.60)], 2); standee(g, l, .02 + .01 * (k % 2)); ink(g, l, .004 + .012 * (k % 2), O if k % 2 == 0 else O2); done(g)
    # paper plane for the ending
    p = Mesh('Plane'); v = [(0, .22, 0), (-.13, -.10, .02), (0, -.10, -.04), (.13, -.10, .02)]
    p.add(v, [[0, 1, 2], [0, 2, 3]], [[(.5, 1), (0, 0), (.5, 0)], [(.5, 1), (.5, 0), (1, 0)]], 'Paper', WHITE); p.build(False)


# ---------------------------------------------------------------- the paper class
KIDS = {  # name: fur, second fur, hoodie, ears
    'Rabbit': ((.98, .97, .96), (1, .70, .74), (.96, .56, .64), 'long'),
    'Cat': ((.98, .64, .30), (.84, .42, .16), (.30, .52, .82), 'cat'),
    'Dog': ((.92, .80, .60), (.55, .36, .22), (.40, .70, .42), 'flop'),
    'Penguin': ((.14, .16, .22), (.98, .97, .95), (.99, .80, .26), 'none'),
    'Frog': ((.46, .78, .36), (.30, .55, .24), (.88, .36, .30), 'bump'),
    'Panda': ((.98, .97, .96), (.12, .12, .14), (.36, .42, .50), 'round'),
    'Hamster': ((.96, .74, .44), (1, .92, .80), (.20, .64, .62), 'small'),
}
HZ = .86  # head centre above the seat


def ears(kind):
    if kind == 'long': return [turn(ell(q * .09, HZ + .30, .055, .20, 22), -q * .12, q * .09, HZ + .14) for q in S]
    if kind == 'cat': return [soft([(q * .05, HZ + .12), (q * .20, HZ + .08), (q * .18, HZ + .30)], 1) for q in S]
    if kind == 'flop': return [turn(ell(q * .22, HZ - .02, .07, .15, 20), q * .35, q * .22, HZ + .1) for q in S]
    if kind == 'bump': return [ell(q * .10, HZ + .17, .085, .075, 20) for q in S]
    if kind == 'round': return [ell(q * .16, HZ + .15, .075, .07, 18) for q in S]
    if kind == 'small': return [ell(q * .15, HZ + .15, .055, .05, 16) for q in S]
    return []


def kid(name):
    fur, fur2, hood, kind = KIDS[name]
    b = Mesh(name + '_Body')
    body = spline(sym([(0, 0), (.27, 0), (.30, .26), (.28, .50), (.18, .62), (0, .66)]))
    hoodp = spline(sym([(0, .48), (.20, .50), (.24, .62), (.16, .72), (0, .74)]))
    standee(b, body); ink(b, body, 0, hood)
    for q in S: line(b, [(q * .05, .62), (q * .06, .42)], .006, -.008, WHITE)
    ink(b, rect(0, .18, .30, .12, .03), -.006, tuple(c * .85 for c in hood))
    back(b, body, hood); back(b, hoodp, tuple(c * .82 for c in hood), .044)
    line(b, [(-.22, .06), (-.24, .40)], .005, .047, tuple(c * .7 for c in hood)); line(b, [(.22, .06), (.24, .40)], .005, .047, tuple(c * .7 for c in hood))
    done(b)
    h = Mesh(name + '_Head', (0, 0, .62)); head = ell(0, HZ, .21, .18, 34); es = ears(kind)
    for e in es: standee(h, e, .012)
    standee(h, head, .012)
    inner = fur2 if kind in ('long', 'cat') else fur
    for e in es:
        ink(h, e, -.008, fur2 if kind in ('flop', 'round') else fur)
        if kind in ('long', 'cat'): dot(h, grow(e, -.025) if not crosses(grow(e, -.025)) else e, -.012, inner)
        back(h, e, fur2 if kind in ('flop', 'round') else fur, .034)
    ink(h, head, -.014, fur); back(h, head, fur, .036)
    if kind == 'none': dot(h, spline(sym([(0, HZ - .14), (.15, HZ - .10), (.17, HZ + .04), (.07, HZ + .08), (0, HZ + .02)])), -.020, fur2)
    if name == 'Cat':
        for k in (-1, 0, 1): line(h, [(k * .06, HZ + .17), (k * .05, HZ + .07)], .012, -.020, fur2); line(h, [(k * .06, HZ + .17), (k * .055, HZ + .02)], .014, .046, fur2)
    if name == 'Hamster': dot(h, ell(0, HZ - .06, .14, .09, 24), -.020, fur2); line(h, [(0, HZ + .17), (0, HZ - .05)], .025, .046, (.80, .56, .30))
    if name == 'Panda': [dot(h, turn(ell(q * .085, HZ + .01, .055, .07, 18), q * .5, q * .085, HZ + .01), -.020, fur2) for q in S]
    if name == 'Frog': [dot(h, ell(q * .10, HZ + .17, .05, .05, 16), -.012, WHITE) for q in S]
    if name == 'Dog': dot(h, ell(0, HZ - .07, .10, .07, 20), -.020, (1, .94, .84))
    done(h)
    ey = HZ + (.17 if name == 'Frog' else .02)
    def mouth(m, open_=0, y=-.030):
        if open_: ink(m, ell(0, HZ - .085, .045, .02 + open_, 18), y, (.45, .10, .14), t=.003, rim=.006, grad=0)
        else: line(m, [(-.03, HZ - .08), (0, HZ - .095), (.03, HZ - .08)], .006, y)
        if name in ('Dog', 'Panda', 'Cat', 'Rabbit', 'Hamster'): dot(m, ell(0, HZ - .045, .02, .014, 12), y - .002, (.30, .16, .16) if name != 'Rabbit' else (.96, .50, .56))
        if name == 'Penguin': ink(m, soft([(-.04, HZ - .05), (.04, HZ - .05), (0, HZ - .10)], 1), y - .002, (.99, .66, .16), t=.003, rim=.005, grad=0)
    f = Mesh(name + '_Face0', (0, 0, .62)); eyes2(f, .075, ey, .028, .034, -.026, (0, -1)); mouth(f); done(f)  # writing
    f = Mesh(name + '_Face1', (0, 0, .62)); eyes2(f, .082, ey, .056, .060, -.026, (0, 0), pr=.16)  # the stare
    ink(f, spline(sym([(0, HZ - .06), (.12, HZ - .05), (.10, HZ - .12), (0, HZ - .15)])), -.030, (.98, .96, .94), t=.003, rim=.007, grad=0)
    for k in range(-3, 4): line(f, [(k * .03, HZ - .055), (k * .028, HZ - .14)], .003, -.034)
    done(f)
    f = Mesh(name + '_Face2', (0, 0, .62)); happy(f, .075, ey, .03, -.026); mouth(f, .03); blush(f, .13, HZ - .05, .03, -.024); done(f)  # cheering


def professor():
    COAT = (.56, .42, .30); SHIRT = (.97, .96, .92); TIE = (.80, .16, .18); PANTS = (.36, .36, .40); FUR = (.97, .96, .93); HORN = (.84, .74, .55)
    b = Mesh('Prof_Body')
    body = spline(sym([(0, .0), (.16, 0), (.18, .52), (.30, .58), (.34, 1.0), (.30, 1.30), (.14, 1.42), (0, 1.43)]))
    standee(b, body); ink(b, body, 0, COAT)
    ink(b, rect(0, .28, .30, .56, .02), -.006, PANTS)
    for q in S: ink(b, ell(q * .08, .04, .10, .04), -.010, (.18, .12, .10))
    ink(b, soft([(-.12, 1.40), (.12, 1.40), (.05, .95), (-.05, .95)], 1), -.008, SHIRT)
    ink(b, soft([(-.03, 1.34), (.03, 1.34), (.045, 1.02), (0, .97), (-.045, 1.02)], 1), -.012, TIE)
    for q in S: ink(b, soft([(q * .12, 1.40), (q * .20, 1.30), (q * .06, 1.00), (q * .04, 1.20)], 1), -.010, tuple(c * .85 for c in COAT))
    for z in (.72, .86): dot(b, ell(-.10, z, .015, .015, 10), -.012, (.30, .20, .12))
    ink(b, rect(.20, 1.12, .07, .10, .01), -.012, (.98, .98, .98)); line(b, [(.19, 1.17), (.19, 1.06)], .008, -.016, (.20, .30, .80)); line(b, [(.22, 1.17), (.22, 1.08)], .008, -.016, RED)
    back(b, body, COAT); back(b, rect(0, .28, .30, .56, .02), PANTS, .044)
    b.box((0, .03 + .139 * 1.9, .31 * 1.9), (.10, .012, .68 * 1.9), 'Kraft', KRAFT, .004, rot=(.42, 0, 0)); b.box((0, .02, .02), (.42, .10, .04), 'Kraft', (.62, .44, .28), .01)
    done(b)
    H = 1.62; h = Mesh('Prof_Head', (0, 0, 1.40))
    head = spline(sym([(0, H - .26), (.10, H - .24), (.17, H - .10), (.19, H + .06), (.12, H + .18), (0, H + .20)]))
    horns = [stroke([(q * .08, H + .16), (q * .16, H + .30), (q * .26, H + .32), (q * .30, H + .24)], [.04, .035, .025, .012]) for q in S]
    earsp = [turn(ell(q * .26, H + .04, .10, .04, 18), q * -.3, q * .26, H + .04) for q in S]
    beard = spline(sym([(0, H - .44), (.05, H - .36), (.08, H - .24), (0, H - .22)]))
    for e in earsp + [beard]: standee(h, e, .012)
    standee(h, head, .012)
    for e in earsp: ink(h, e, -.008, FUR); back(h, e, FUR, .034)
    ink(h, beard, -.010, FUR); ink(h, head, -.014, FUR); back(h, head, FUR, .036); back(h, beard, FUR, .036)
    dot(h, ell(0, H - .15, .07, .05, 18), -.020, (1, .86, .84))
    done(h)
    h = Mesh('Prof_Horns', (0, 0, 1.40))
    for e in horns: standee(h, e, .012); ink(h, e, -.008, HORN); back(h, e, HORN, .034)
    done(h)
    def glasses(m):
        for q in S: line(m, [(q * .075 + .052 * math.cos(a), H + .01 + .045 * math.sin(a)) for a in np.linspace(0, 2 * PI, 22)], .007, -.036, (.15, .12, .10))
        line(m, [(-.024, H + .02), (.024, H + .02)], .006, -.036, (.15, .12, .10))
    f = Mesh('Prof_Face0', (0, 0, 1.40)); eyes2(f, .075, H + .01, .028, .03, -.028, (0, 0), pr=.5)
    for q in S: line(f, [(q * .04, H + .085), (q * .12, H + .07)], .011, -.032)
    line(f, [(-.04, H - .19), (.04, H - .19)], .006, -.032); glasses(f); done(f)
    f = Mesh('Prof_Face1', (0, 0, 1.40)); happy(f, .075, H + .01, .028, -.028)
    for q in S: line(f, [(q * .04, H + .09), (q * .12, H + .10)], .010, -.032)
    ink(f, ell(0, H - .19, .04, .03, 16), -.032, (.45, .10, .14), t=.003, rim=.006, grad=0); glasses(f); blush(f, .14, H - .08, .03, -.026); done(f)
    a = Mesh('Prof_Arm', (.30, 0, 1.28)); arm = stroke([(.30, 1.28), (.40, 1.06), (.32, .92)], .055)
    standee(a, arm, .010); ink(a, arm, -.012, COAT); ink(a, ell(.31, .88, .05, .05), -.016, FUR)
    line(a, [(.31, .88), (.40, 1.04)], .010, -.020, RED); back(a, arm, COAT, .030); done(a)


def guest():
    """the student nobody enrolled: a paper kid of fog. He sits, stands and grades with the same three parts as everyone else"""
    FOG = (.36, .20, .52); DARK = (.13, .07, .22); EYE = (1.0, .84, .36)
    b = Mesh('Guest_Body'); body = spline(sym([(0, 0), (.27, 0), (.30, .26), (.28, .50), (.18, .62), (0, .66)])); standee(b, body); ink(b, body, 0, FOG); ink(b, rect(0, .18, .30, .12, .03), -.006, tuple(c * .8 for c in FOG))
    for q in S: line(b, [(q * .05, .62), (q * .06, .42)], .006, -.008, (.80, .70, .95))
    ink(b, rect(-.12, .40, .13, .09, .01), -.012, WHITE); line(b, [(-.16, .42), (-.08, .42)], .005, -.022, (.40, .40, .50)); line(b, [(-.16, .39), (-.10, .39)], .005, -.022, (.40, .40, .50)); back(b, body, FOG); done(b)
    h = Mesh('Guest_Head', (0, 0, .62)); hood = spline(sym([(0, .58), (.18, .62), (.25, .80), (.21, 1.00), (.09, 1.12), (.03, 1.24)]), 5); curl = [(.05, 1.20), (.13, 1.30), (.24, 1.28)]
    c = stroke(curl, [.045, .032, .014]); standee(h, c, .012); ink(h, c, -.004, FOG); back(h, c, FOG, .034); standee(h, hood, .012); ink(h, hood, -.008, FOG); back(h, hood, FOG, .036); ink(h, ell(0, .84, .165, .155, 28), -.016, DARK, t=.004, rim=.010); done(h)
    ey = lambda m, k: [dot(m, ell(q * .068, .86, .034, .042 if k else .034, 18), -.036, EYE) for q in S]
    f = Mesh('Guest_Face0', (0, 0, .62)); ey(f, 0); line(f, [(-.03, .775), (.03, .775)], .007, -.036, EYE); done(f)
    f = Mesh('Guest_Face1', (0, 0, .62)); ey(f, 1); line(f, [(-.075, .79), (-.04, .755), (0, .745), (.04, .755), (.075, .79)], .010, -.036, EYE); done(f)
    f = Mesh('Guest_Face2', (0, 0, .62)); happy(f, .068, .855, .034, -.036)
    for q in S: line(f, [(q * .068 + .034 * math.cos(a), .855 + .024 * math.sin(a)) for a in np.linspace(.15, PI - .15, 10)], .011, -.040, EYE)
    dot(f, ell(0, .765, .036, .026, 16), -.036, EYE); blush(f, .115, .80, .022, -.036); done(f)
    a = Mesh('Guest_Arm', (.22, 0, .46)); arm = stroke([(.22, .46), (.36, .62), (.38, .84)], [.055, .05, .045]); standee(a, arm, .010); ink(a, arm, -.012, FOG); ink(a, ell(.385, .88, .055, .055), -.016, DARK); back(a, arm, FOG, .030); done(a)


def fakes():
    """what gives the fog away when it dresses up: smoke, a tail and yellow eyes for a classmate; smoke, a tail, a tie and eyes for a professor. Same pivots as the heads and bodies they are pinned on"""
    P1 = (.66, .30, .90); P2 = (.40, .16, .62); EYE = (1.0, .84, .30)
    def curl(name, pivot, z, k): m = Mesh(name, pivot); c = stroke([(a * k, z + b * k) for a, b in ((0, 0), (.02, .14), (.12, .24), (.25, .22), (.28, .11), (.20, .06))], [r * k for r in (.050, .050, .046, .040, .030, .014)]); standee(m, c, .010); ink(m, c, -.012, P1); back(m, c, P1, .032); done(m)
    def tail(name, x, z, k): m = Mesh(name); c = stroke([(x + a * k, z + b * k) for a, b in ((0, 0), (.16, -.06), (.32, .04), (.36, .22), (.48, .32))], [r * k for r in (.060, .064, .058, .048, .018)]); standee(m, c, .010); ink(m, c, -.004, P1); back(m, c, P1, .046); done(m)
    def eyes(name, pivot, z, k):
        m = Mesh(name, pivot); ink(m, ell(0, z, .185 * k, .085 * k, 26), -.040, P2, t=.004, rim=.008, grad=0)
        for q in S: m.add([(q * .080 * k + .040 * k * math.cos(a), -.052, z + .046 * k * math.sin(a)) for a in np.linspace(0, 2 * PI, 18, endpoint=False)], [list(range(18))], [[(0, 0)] * 18], 'Glow', EYE)
        done(m, False)
    curl('Fake_Curl', (0, 0, .62), 1.00, 1.3); tail('Fake_Tail', .22, .20, 1); eyes('Fake_Eyes', (0, 0, .62), HZ + .02, 1)
    curl('Fake_PCurl', (0, 0, 1.40), 1.78, 1.1); tail('Fake_PTail', .14, .40, 1.15); eyes('Fake_PEyes', (0, 0, 1.40), 1.63, .95)
    t = Mesh('Fake_PTie'); ink(t, soft([(-.036, 1.35), (.036, 1.35), (.056, 1.02), (0, .955), (-.056, 1.02)], 1), -.018, P1); done(t)


# ---------------------------------------------------------------- the corridor between the third and the fourth lesson: x -1.7 windows .. 1.7 doors, y 0 .. 18
DOORS = (3.6, 7.2, 10.8, 14.4)


def walkway():
    A = 1.7; L_ = 18.0; HC = 3.2; m = Mesh('Walk'); uv = lambda a, b: (a / 2.5, b / 2.5)
    fine(m, (-A, 0, 0), (2 * A, 0, 0), (0, L_, 0), 'Terrazzo', TERRA, (2 * A * .5, L_ * .5)); fine(m, (-A, 0, HC), (2 * A, 0, 0), (0, L_, 0), 'Ceiling', (1, 1, 1), (2 * A / 1.2, L_ / 1.2), .6)
    def wall(o, u, z0, z1, col, cell=.32): fine(m, (o[0], o[1], z0), u, (0, 0, z1 - z0), 'Paint', col, uv(Vector(u).length, z1 - z0), cell)
    # window side: wainscot, a long band of windows with posts
    wall((-A, 0), (0, L_, 0), 0, 1.0, MINT); wall((-A, 0), (0, L_, 0), 2.75, HC, CREAM); m.box((-A + .02, L_ / 2, 1.02), (.22, L_, .05), 'Plain', WHITE, .012)
    for k in range(10): y = k * 2.0; m.box((-A, min(L_ - .05, max(.05, y)), 1.88), (.14, .16 if k % 3 else .5, 1.74), 'Paint', CREAM, .01)
    for z in (1.08, 2.72, 2.30): m.box((-A, L_ / 2, z), (.08, L_, .05), 'Steel', ALU, .01)
    for k in range(9): m.box((-A, 1.0 + k * 2, 1.7), (.07, .04, 1.2), 'Steel', ALU, .008)
    # door side
    edges = [0] + [v for d in DOORS for v in (d - .55, d + .55)] + [L_]
    for a, b in zip(edges[::2], edges[1::2]): wall((A, b), (0, a - b, 0), 0, 1.0, MINT); wall((A, b), (0, a - b, 0), 1.0, HC, CREAM); m.box((A - .01, (a + b) / 2, 1.02), (.03, b - a, .05), 'Paint', MINT2, .008)
    for d in DOORS:
        wall((A, d + .55), (0, -1.1, 0), 2.15, HC, CREAM)
        for q in S: m.box((A, d + q * .58, 1.09), (.14, .08, 2.18), 'Steel', ALU, .01)
        m.box((A, d, 2.19), (.14, 1.24, .07), 'Steel', ALU, .01); m.box((A - .02, d, 2.42), (.03, .92, .28), 'Plain', (.98, .97, .94), .008)
        # what is behind the door: a shallow room, decorated below
        for o, u, z in (((A + 1.5, d + .8), (0, -1.6, 0), HC),): wall(o, u, 0, 2.6, (.90, .86, .76))
        for q in S: wall((A + (1.5 if q < 0 else .07), d + q * .8), ((-1.43 if q < 0 else 1.43), 0, 0), 0, 2.6, (.84, .80, .70)); wall((A + .07, d + (.8 if q > 0 else -.55)), (0, -.25, 0), 0, 2.6, (.84, .80, .70))
        fine(m, (A - .02, d - .8, .002), (1.54, 0, 0), (0, 1.6, 0), 'Terrazzo', (.9, .9, .9), (.75, .8)); fine(m, (A, d - .8, 2.6), (1.5, 0, 0), (0, 1.6, 0), 'Paint', CREAM, (.6, .6))
    # both ends
    for y, s_ in ((0, 1), (L_, -1)): wall((-A * s_, y), (2 * A * s_, 0, 0), 0, 1.0, MINT); wall((-A * s_, y), (2 * A * s_, 0, 0), 1.0, HC, CREAM)
    # right wall between the doors: notices, hydrant, a bench; left: umbrellas and a bin
    def onwall(y, z, s_, cx, cy, h=None):
        h = h or s_; m.box((A - .012, y, z + h / 2), (.02, s_ + .05, h + .05), 'Wood', WOODT, .005); printed(m, (A - .028, y + s_ / 2, z), (0, -s_, 0), (0, 0, h), cx, cy)
    onwall(5.05, 1.32, .86, 3, 2); onwall(5.95, 1.32, .70, 2, 3); onwall(8.65, 1.32, .80, 3, 1); onwall(9.45, 1.32, .66, 1, 2); onwall(12.2, 1.32, .80, 0, 2); m.box((A - .06, 13.1, .72), (.14, .66, .86), 'Plain', RED, .02); printed(m, (A - .135, 13.40, .32), (0, -.60, 0), (0, 0, .80), 0, 3)
    # vending machine at the far end, stairs behind a gate
    m.box((-.95, L_ - .36, .98), (.98, .68, 1.96), 'Plain', (.80, .17, .20), .03); printed(m, (-1.42, L_ - .705, .06), (.94, 0, 0), (0, 0, 1.86), 2, 1, 1, 2)
    m.box((.75, L_ - .04, 1.25), (1.5, .06, 2.4), 'Plain', (.16, .18, .24), .01)
    for k in range(13): m.box((.06 + k * .115, L_ - .12, 1.22), (.018, .03, 2.3), 'Steel', STEEL, .004)
    for z in (.12, 1.2, 2.34): m.box((.75, L_ - .12, z), (1.5, .04, .05), 'Steel', STEEL, .006)
    printed(m, (.40, L_ - .16, 1.25), (.70, 0, 0), (0, 0, .70), 2, 3)
    m.box((-1.35, 5.6, .44), (.42, 1.6, .05), 'Wood', WOODT, .012); [m.box((-1.35, 5.6 + q * .65, .21), (.36, .05, .42), 'Steel', STEEL, .008) for q in S]
    m.lathe((-1.40, 9.0, 0), [(0, 0), (.17, 0), (.20, .55), (.17, .56), (0, .50)], 'Plain', (.30, .55, .70), 16); m.lathe((-1.40, 9.5, 0), [(0, 0), (.17, 0), (.20, .55), (.17, .56), (0, .50)], 'Plain', (.42, .68, .36), 16)
    m.build()
    l = Mesh('Walk_Lamps')
    for y in (1.8, 5.4, 9.0, 12.6, 16.2): l.box((0, y, HC - .03), (.30, 1.3, .05), 'Steel', ALU, .01); [l.tube([(q * .07, y - .58, HC - .07), (q * .07, y + .58, HC - .07)], .022, 'Glow', (1, 1, 1), 10) for q in S]
    done(l, False)
    s_ = Mesh('Walk_Sky'); s_.grid((-6.5, -14, -3), (0, 46, 0), (0, 0, 13.5), 8, 4, 'DaySky', (1, 1, 1), (1.4, 1)); done(s_)
    for k, d in enumerate(DOORS):                                                  # hinged on the far side, opening into the room
        e = Mesh(f'Walk_Door{k}', (A + .02, d + .53, 0)); e.box((A + .02, d, 1.08), (.05, 1.06, 2.14), 'Wood', (.66, .46, .30), .012); e.box((A - .010, d - .14, 1.55), (.02, .46, .62), 'Steel', ALU, .006); e.box((A - .022, d - .14, 1.55), (.008, .36, .52), 'Shiny', (.20, .30, .38), .004); e.box((A - .010, d, .16), (.02, .98, .22), 'Steel', STEEL, .006); e.box((A - .012, d, .80), (.012, .80, .50), 'Wood', (.56, .38, .24), .006); e.box((A - .03, d - .42, 1.02), (.05, .04, .20), 'Steel', STEEL, .008); e.build(False)
    # three wrong rooms, modelled at the origin of a door (x = into the room, y = along the wall)
    b = Mesh('Room_Wall'); b.box((.30, 0, 1.1), (.10, 1.5, 2.2), 'Plain', (.55, .52, .48), .01); printed(b, (.24, .55, 0), (0, -1.1, 0), (0, 0, 1.1), 1, 3); printed(b, (.24, .55, 1.1), (0, -1.1, 0), (0, 0, 1.1), 1, 3, y0=0, y1=.999); done(b)
    b = Mesh('Room_Broom')
    for k in range(5):
        y = -.46 + k * .23; c = ((.86, .70, .30), (.40, .66, .86), (.90, .46, .42), (.56, .78, .44), (.80, .62, .86))[k]; b.tube([(.62, y, .34), (.72 + .02 * k, y, 1.42)], .017, 'Wood', WOODT, 8); b.box((.62, y, .24), (.12, .20, .30), 'Plain', c, .03)
        for q in S: b.tube([(.555, y + q * .04 - .016, .27), (.552, y + q * .04, .26), (.555, y + q * .04 + .016, .27)], .006, 'Plain', INK, 5)   # asleep
    b.lathe((.36, .42, 0), [(0, 0), (.14, 0), (.18, .30), (.16, .30), (.13, .03), (0, .03)], 'Plain', (.30, .56, .82), 18); printed(b, (1.44, .40, 1.35), (0, -.80, 0), (0, 0, .80), 3, 3); done(b)
    b = Mesh('Room_Papers'); b.box((.80, 0, .74), (.70, 1.36, .05), 'Desk', DESK, .012, den=.6); [b.box((.80, q * .62, .36), (.6, .05, .72), 'Steel', STEEL, .008) for q in S]; rnd = random.Random(8)
    for k, (x, y, n) in enumerate(((.70, -.42, 62), (.78, -.06, 84), (.68, .30, 50), (.95, .52, 90), (1.02, -.30, 100), (.30, -.50, 34), (.32, .48, 26))):
        z = .77 if k < 5 else 0
        for j in range(n // 2): b.box((x + rnd.uniform(-.018, .018), y + rnd.uniform(-.018, .018), z + .008 + j * .016), (.23, .31, .014), 'Plain', WHITE if j % 3 else (.90, .88, .82), .003, rot=(0, 0, rnd.uniform(-.12, .12)))
    done(b)


# what tells one EE-008 from another: three door mats, three curtains, three hanging signs, and the easel at the entrance that shows the real door
MATC = ((.24, .42, .78), (.84, .30, .30), (.30, .62, .40)); CURT = ((1.0, .84, .30), (.30, .62, .92), (.86, .24, .26))
def doorlooks():
    for k, c in enumerate(MATC):                                                    # x = out of the wall, y = along it
        m = Mesh(f'Hall_Mat{k}'); m.box((0, 0, .012), (.62, .98, .022), 'Cloth', tuple(v * .72 for v in c), .008); m.box((0, 0, .020), (.50, .86, .014), 'Cloth', c, .006)
        for q in S: m.box((0, q * .34, .028), (.44, .05, .003), 'Cloth', WHITE, .001)
        for a, b, r in ((-.05, 0, .085), (.075, -.10, .038), (.10, -.035, .042), (.10, .035, .042), (.075, .10, .038)): m.add([(a + r * math.cos(t), b + r * math.sin(t), .0300) for t in np.linspace(0, 2 * PI, 16, endpoint=False)], [list(range(16))], [[(0, 0)] * 16], 'Cloth', WHITE)
        m.build(False)
        m = Mesh(f'Hall_Curtain{k}'); wave = lambda p, s, t: Vector((p.x - .012 * math.sin(s * 38), p.y, p.z)); m.grid((-.020, .19, -.27), (0, -.38, 0), (0, 0, .54), 34, 3, 'Cloth', CURT[k], (1, 1.4), fn=wave)
        for z in (-.13, .0, .13): m.box((-.036, 0, z), (.004, .37, .028), 'Cloth', tuple(min(1, v * 1.1 + .12) for v in CURT[k]), .001)
        m.tube([(-.030, .22, .28), (-.030, -.22, .28)], .010, 'Steel', ALU, 8); m.build(False)
        m = Mesh(f'Hall_Sign{k}'); m.box((-.014, 0, 0), (.014, .58, .21), 'Wood', WOODT, .004); y1 = 1 - k * 170 / 512; note(m, (-.0225, .275, -.092), (0, -.55, 0), (0, 0, .184), 0, 1, y0=y1 - 170 / 512, y1=y1)
        for q in S: m.tube([(-.014, q * .20, .10), (-.010, 0, .22)], .004, 'Rubber', INK, 5)
        m.build(False)
    e = Mesh('Hall_Easel')                                                          # stands on the floor, faces the player coming from y = 0
    e.box((0, .02, 1.12), (1.06, .04, 1.94), 'Wood', WOODT, .012); e.box((0, -.004, 1.12), (.98, .012, 1.86), 'Cork', (1, .97, .90), .004); note(e, (-.42, -.014, 1.60), (.84, 0, 0), (0, 0, .42), 1, 1, y0=.5); e.box((0, -.010, .88), (.76, .008, 1.40), 'Paper', (.93, .96, .92), .003)
    for q in S: e.tube([(q * .46, .03, 2.05), (q * .50, .06, 0)], .020, 'Wood', WOODT, 8); e.tube([(q * .40, .05, 1.7), (q * .44, .50, 0)], .018, 'Wood', WOODT, 8)
    done(e)


# ---------------------------------------------------------------- the landing with the big mirror: x -2.2 .. 2.2, y 0 (door you came through) .. 4.6 (the mirror). Everything but the front wall is stood up twice in Unity, the second one mirrored
def landing():
    A, D, HC = 2.2, 4.6, 3.0; m = Mesh('Stair'); uv = lambda a, b: (a / 2.5, b / 2.5)
    fine(m, (-A, 0, 0), (2 * A, 0, 0), (0, D, 0), 'Terrazzo', TERRA, (2 * A * .5, D * .5)); fine(m, (-A, 0, HC), (2 * A, 0, 0), (0, D, 0), 'Ceiling', (1, 1, 1), (2 * A / 1.2, D / 1.2), .6)
    def wall(q, o, u, z0, z1, col): fine(q, (o[0], o[1], z0), u, (0, 0, z1 - z0), 'Paint', col, uv(Vector(u).length, z1 - z0))
    def dado(q, o, u): wall(q, o, u, 0, 1.0, MINT); wall(q, o, u, 1.0, HC, CREAM)
    # left wall: a window over the sill; right wall: the way out; back wall: the door you came through and the gate to the stairs
    wall(m, (-A, 0), (0, D, 0), 0, 1.0, MINT); wall(m, (-A, 0), (0, 1.2, 0), 1.0, HC, CREAM); wall(m, (-A, 3.2), (0, D - 3.2, 0), 1.0, HC, CREAM); wall(m, (-A, 1.2), (0, 2.0, 0), 2.5, HC, CREAM); m.box((-A + .04, 2.2, 1.0), (.26, 2.1, .06), 'Plain', WHITE, .015)
    for z in (1.05, 2.48, 1.95): m.box((-A, 2.2, z), (.09, 2.0, .05), 'Steel', ALU, .01)
    for y in (1.22, 2.2, 3.18): m.box((-A, y, 1.76), (.09, .05, 1.46), 'Steel', ALU, .01)
    dado(m, (A, D), (0, -(D - 3.45), 0)); dado(m, (A, 2.35), (0, -2.35, 0)); wall(m, (A, 3.45), (0, -1.1, 0), 2.15, HC, CREAM)
    for q in S: m.box((A, 2.9 + q * .58, 1.09), (.14, .08, 2.18), 'Steel', ALU, .01)
    m.box((A, 2.9, 2.19), (.14, 1.24, .07), 'Steel', ALU, .01); m.box((A - .02, 2.9, 2.42), (.03, .92, .28), 'Plain', (.98, .97, .94), .008)
    dado(m, (-A, 0), (2 * A, 0, 0)); m.box((0, .03, 1.08), (1.06, .05, 2.14), 'Wood', (.66, .46, .30), .012); m.box((0, .062, 1.55), (.40, .012, .56), 'Shiny', (.20, .30, .38), .004); m.box((.40, .075, 1.02), (.04, .05, .20), 'Steel', STEEL, .008)
    for q in S: m.box((q * .58, .04, 1.09), (.08, .10, 2.18), 'Steel', ALU, .01)
    m.box((0, .04, 2.19), (1.24, .10, .07), 'Steel', ALU, .01)
    m.box((-1.45, .035, 1.20), (1.24, .04, 2.3), 'Plain', (.16, .18, .24), .01); [m.box((-2.0 + k * .11, .10, 1.18), (.018, .03, 2.2), 'Steel', STEEL, .004) for k in range(11)]; [m.box((-1.45, .10, z), (1.24, .04, .05), 'Steel', STEEL, .006) for z in (.12, 1.2, 2.26)]
    m.box((-1.45, .125, 1.62), (.60, .012, .60), 'Plain', WHITE, .003); printed(m, (-1.17, .134, 1.34), (-.56, 0, 0), (0, 0, .56), 2, 3)
    m.box((0, D / 2 - .3, HC - .03), (1.3, .34, .05), 'Steel', ALU, .01); m.box((0, D - .012, 1), (2 * A, .01, .01), 'Paint', MINT2, 0)
    m.build()
    l = Mesh('Stair_Lamp'); [l.tube([(-.58, D / 2 - .3 + q * .07, HC - .07), (.58, D / 2 - .3 + q * .07, HC - .07)], .022, 'Glow', (1, 1, 1), 10) for q in S]; done(l, False)
    s_ = Mesh('Stair_Sky'); s_.grid((-6.0, -6, -3), (0, 18, 0), (0, 0, 9), 6, 4, 'DaySky', (1, 1, 1), (.6, .7), uvo=(.2, .15)); done(s_)
    # only on the real side: the wall round the glass, the frame, the notice
    f = Mesh('Stair_Front'); B, Z0, Z1 = 1.55, .25, 2.55
    for x0, x1 in ((-A, -B), (B, A)): wall(f, (x1, D), (x0 - x1, 0, 0), 0, 1.0, MINT); wall(f, (x1, D), (x0 - x1, 0, 0), 1.0, HC, CREAM)
    wall(f, (B, D), (-2 * B, 0, 0), 0, Z0, MINT); wall(f, (B, D), (-2 * B, 0, 0), Z1, HC, CREAM)
    for q in S: f.box((q * (B + .02), D - .03, (Z0 + Z1) / 2), (.12, .08, Z1 - Z0 + .2), 'Wood', (.74, .50, .28), .02)
    for z in (Z0 - .02, Z1 + .02): f.box((0, D - .03, z), (2 * B + .16, .08, .12), 'Wood', (.74, .50, .28), .02)
    f.box((1.88, D - .02, 1.62), (.50, .02, .50), 'Wood', WOODT, .004); note(f, (1.65, D - .032, 1.39), (.46, 0, 0), (0, 0, .46), 2, 1); f.build()
    d = Mesh('Stair_Door', (A + .02, 3.43, 0)); d.box((A + .02, 2.9, 1.08), (.05, 1.06, 2.14), 'Wood', (.66, .46, .30), .012); d.box((A - .010, 2.76, 1.55), (.02, .46, .62), 'Steel', ALU, .006); d.box((A - .022, 2.76, 1.55), (.008, .36, .52), 'Shiny', (.20, .30, .38), .004); d.box((A - .010, 2.9, .16), (.02, .98, .22), 'Steel', STEEL, .006); d.box((A - .03, 2.48, 1.02), (.05, .04, .20), 'Steel', STEEL, .008); d.build(False)
    # seven things, each in the usual shape (a) and the way the fog remembers it (b). pivots on the floor or the wall under them
    LEAF = (.30, .60, .32); POT = (.80, .46, .32)
    def pot(q, x, y): q.lathe((x, y, 0), [(0, 0), (.16, 0), (.22, .34), (.25, .36), (.24, .42), (.20, .42), (.18, .36), (0, .36)], 'Tile', POT, 22)
    x, y = -1.80, 3.72; a = Mesh('Thing0a', (x, y, 0)); pot(a, x, y); rnd = random.Random(5)
    for k in range(11):
        t = k * 2.4; r = .20 + .10 * (k % 3); z = .95 + .16 * (k % 4); a.tube([(x, y, .36), (x + r * .4 * math.cos(t), y + r * .4 * math.sin(t), .7), (x + r * math.cos(t), y + r * math.sin(t), z)], .010, 'Wood', (.34, .44, .20), 5)
        a.ball((x + r * math.cos(t), y + r * math.sin(t), z), (.12, .10, .06), 'Cloth', tuple(v * rnd.uniform(.85, 1.2) for v in LEAF), 10, rot=(rnd.uniform(-.6, .6), rnd.uniform(-.6, .6), t))
    a.build(False)
    a = Mesh('Thing0b', (x, y, 0)); pot(a, x, y); a.lathe((x, y, .36), [(.13, 0), (.17, .12), (.17, .58), (.12, .74), (0, .80)], 'Cloth', (.36, .66, .40), 18); [a.tube([(x + q * .14, y, .72), (x + q * .30, y, .74), (x + q * .32, y, .98)], [.07, .065, .055], 'Cloth', (.36, .66, .40), 10) for q in S]
    for k in range(9): t = k * 2 * PI / 9; a.tube([(x + .172 * math.cos(t), y + .172 * math.sin(t), .46), (x + .172 * math.cos(t), y + .172 * math.sin(t), .95)], .006, 'Plain', (.80, .92, .66), 4)
    a.ball((x, y, 1.18), (.09, .09, .06), 'Cloth', (.96, .42, .62), 12); a.build(False)
    for n, k in (('a', 2), ('b', 3)): a = Mesh('Thing1' + n, (A, 1.45, 1.55)); a.box((A - .012, 1.45, 1.60), (.02, .92, .92), 'Wood', WOODT, .005); note(a, (A - .028, 1.88, 1.17), (0, -.86, 0), (0, 0, .86), k, 0); done(a)
    x, y = 1.92, 3.95; a = Mesh('Thing2a', (x, y, 0)); a.lathe((x, y, .02), [(0, 0), (.12, 0), (.12, .52), (.085, .60), (.035, .64), (0, .64)], 'Shiny', RED, 20); a.tube([(x, y, .66), (x, y, .74), (x - .10, y, .74)], .014, 'Steel', STEEL, 6); a.box((x - .115, y, .34), (.014, .14, .16), 'Plain', WHITE, .003); a.tube([(x - .03, y, .70), (x - .14, y, .56), (x - .15, y + .04, .24)], .016, 'Rubber', INK, 8); a.build(False)
    x, y = -1.72, 2.55
    for n, up in (('a', 1), ('b', -1)):
        a = Mesh('Thing3' + n, (x, y, 0)); zz = lambda z: z if up > 0 else .92 - z
        a.box((x, y, zz(.45)), (.46, .44, .05), 'Plain', CHAIR, .02); a.box((x - .20, y, zz(.72)), (.05, .44, .40), 'Plain', CHAIR, .02)
        for p in S:
            for q in S: a.tube([(x + p * .18, y + q * .17, zz(.43)), (x + p * .20, y + q * .19, zz(0.0))], .016, 'Steel', STEEL, 8)
        a.build(False)
    x, y = 1.72, .62
    for n, c in (('a', (.28, .52, .84)), ('b', (.94, .40, .30))): a = Mesh('Thing4' + n, (x, y, 0)); a.lathe((x, y, 0), [(0, 0), (.17, 0), (.21, .36), (.225, .37), (.20, .38), (.16, .04), (0, .04)], 'Plain', c, 22); a.tube([(x - .05, y - .02, .06), (x + .16, y - .34, 1.45)], .016, 'Wood', WOODT, 8); a.tube([(x + .21 * math.cos(t), y + .02, .37 + .17 * math.sin(t)) for t in np.linspace(0, PI, 12)], .008, 'Steel', STEEL, 6); a.ball((x - .05, y - .02, .10), (.12, .12, .08), 'Cloth', (.92, .90, .84), 12); a.build(False)
    for n, k in (('a', 0), ('b', 1)): a = Mesh('Thing5' + n, (1.15, 0, 1.75)); a.box((1.15, .012, 1.78), (.44, .02, .84), 'Plain', WHITE, .005); note(a, (1.35, .025, 1.38), (-.40, 0, 0), (0, 0, .80), 3, 1, x0=k * .5, x1=k * .5 + .5); done(a)
    for n in 'ab':
        a = Mesh('Thing6' + n, (0, 0, 2.58)); c = (0, .03, 2.58); a.lathe(c, [(0, -.02), (.28, -.02), (.29, .02), (.27, .04), (0, .03)], 'Plain', (.12, .12, .14), 32, axis=(0, 1, 0)); N = 32; f = [(-.26 * math.cos(2 * PI * i / N), .075, 2.58 + .26 * math.sin(2 * PI * i / N)) for i in range(N)]
        if n == 'a': a.add(f, [list(range(N))], [[(.5 + .5 * math.cos(2 * PI * i / N), .5 + .5 * math.sin(2 * PI * i / N)) for i in range(N)]], 'ClockFace', (1, 1, 1)); a.box((-.045, .085, 2.60), (.13, .008, .028), 'Plain', INK, .002); a.box((0, .090, 2.665), (.020, .008, .19), 'Plain', INK, .002)
        else:
            a.add(f, [list(range(N))], [[(.5, .5)] * N], 'Plain', (.42, .20, .60))
            for q in S: a.add([(q * .09 + .045 * math.cos(t), .082, 2.61 + .055 * math.sin(t)) for t in np.linspace(0, 2 * PI, 16, endpoint=False)], [list(range(16))], [[(0, 0)] * 16], 'Glow', (1, .84, .30))
            a.tube([(.11 * math.cos(t), .084, 2.55 + .07 * math.sin(t)) for t in np.linspace(PI, 2 * PI, 12)], .012, 'Plain', (1, .84, .30), 6)
        a.build(False)


if sys.argv[-1] == 'class':
    for k in KIDS: kid(k)
    professor(); guest(); fakes(); finish('Class')
elif sys.argv[-1] == 'walk':
    walkway(); doorlooks(); finish('ExamWalk')
elif sys.argv[-1] == 'stair':
    landing(); finish('ExamStair')
else:
    floors(); walls(); windows(); board(); lamps(); desks(); lectern(); props(); finish('Exam')
print('EXAM DONE', sys.argv[-1])
