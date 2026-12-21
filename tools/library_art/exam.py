# Bright afternoon lecture hall for level 11, its props, the anomaly parts and the paper class.
# blender -b -P exam.py -- hall|class      writes Exam.fbx or Class.fbx into the current folder
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
S = (-1, 1)
CREAM = (.96, .94, .87); MINT = (.55, .77, .69); MINT2 = (.40, .60, .54); DESK = (.93, .82, .62); CHAIR = (.33, .50, .66); STEEL = (.74, .76, .78)
ALU = (.86, .88, .89); WOODT = (.70, .48, .28); INK = (.05, .035, .07); KRAFT = (.76, .55, .35); WHITE = (.97, .96, .93); CUT = (.97, .95, .89)
YEL = (.99, .80, .16); RED = (.86, .16, .14); BLUSH = (1.0, .52, .52); TERRA = (1, 1, 1); TIER = (.86, .88, .86)
W = 6.2; FRONT = 14.6; CEIL = 5.8; PLAT = 2.1
WINS = (5.6, 8.1, 10.6, 13.1); WW = 1.0; SILL = 2.4; WTOP = 5.2
SEATS = (1.8, 3.3, 4.8)


def tier(r): return 2.4 + 2 * r, 2.1 - .45 * (r + 1)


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
    m.box((0, 1.2, PLAT / 2), (2 * W, 2.4, PLAT), 'Terrazzo', TERRA, .015, den=.30)
    for r in range(4):
        y0, h = tier(r)
        for q in S: m.box((q * (W + .75) / 2, y0 + 1, h / 2), (W - .75, 2, h), 'Terrazzo', TIER, .015, den=.30)
        for half in (0, 1):
            hh = h + .225 * (1 - half)
            m.box((0, y0 + .5 + half, hh / 2), (1.5, 1, hh), 'Terrazzo', TERRA, .012, den=.30)
            m.box((0, y0 + half + .96, hh + .003), (1.5, .07, .012), 'Steel', YEL, .004)
    m.box((0, 10.65, .075), (1.5, .5, .15), 'Terrazzo', TERRA, .01, den=.30); m.box((0, 10.86, .153), (1.5, .07, .012), 'Steel', YEL, .004)
    m.box((0, 12.5, -.05), (2 * W, 4.2, .1), 'Terrazzo', TERRA, .01, den=.30)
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
        w.grid(o, u, v, nu, nv, mat, col, uvs or (L / 2.5, H / 2.5))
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
    w.box((0, .01, PLAT + 1.12), (2 * W, .03, .05), 'Paint', MINT2, .01)
    quad((W, FRONT, 0), (-2 * W, 0, 0), (0, 0, 1.0), 6, 1, MINT); quad((W, FRONT, 1.0), (-2 * W, 0, 0), (0, 0, CEIL - 1.0), 6, 3, CREAM)
    w.box((0, FRONT - .01, 1.02), (2 * W, .03, .05), 'Paint', MINT2, .01)
    # ceiling of acoustic tiles with a cornice
    w.grid((-W, 0, CEIL), (2 * W, 0, 0), (0, FRONT, 0), 10, 12, 'Ceiling', (1, 1, 1), (2 * W / 1.2, FRONT / 1.2))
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
    m.grid((-5.6, FRONT - .02, 1.6), (1.2, 0, 0), (0, 0, 1.5), 1, 1, 'Poster', (1, 1, 1), (.5, .5), uvo=(0, .5))
    # right wall: bulletin board with posters, air conditioner, the front door, a broom and a bin
    m.xf.append(lambda p: (W - .03 + p[1], -p[0], p[2]))  # u runs to the viewer's right on the right wall
    m.grid((-9.6, 0, 2.15), (3.6, 0, 0), (0, 0, 1.45), 2, 1, 'Cork', (1, 1, 1), (2, 1))
    for k, (y0, z0, u, v) in enumerate(((6.15, 2.3, 0, 0), (7.15, 2.35, .5, 0), (8.2, 2.25, .5, .5))):
        m.grid((-(y0 + .85), -.012, z0), (.85, 0, 0), (0, 0, 1.15), 1, 1, 'Poster', (1, 1, 1), (.5, .5), uvo=(u, v))
    m.xf.pop()
    m.box((W - .012, 7.8, 2.15 + 1.45 / 2), (.02, 3.8, 1.6), 'Wood', WOODT, .006)
    m.box((W - .14, 8.0, 4.85), (.26, 1.05, .32), 'Plain', (.97, .97, .96), .05)
    for k in range(5): m.box((W - .27, 8.0, 4.72 + k * .012), (.01, .95, .006), 'Plain', (.80, .82, .84), .002)
    m.box((W - .04, 13.0, 1.12), (.08, 1.3, 2.26), 'Wood', (.62, .42, .26), .02); m.box((W - .05, 13.0, 1.72), (.06, .42, .5), 'Plain', (.18, .24, .30), .01)
    m.box((W - .10, 12.5, 1.05), (.06, .04, .22), 'Steel', STEEL, .01)
    m.lathe((5.6, 14.2, 0), [(0, 0), (.18, 0), (.21, .55), (.18, .56), (0, .52)], 'Plain', (.30, .55, .70), 16)
    m.tube([(5.95, 14.35, 0.05), (5.85, 14.3, 1.35)], .016, 'Wood', WOODT, 6); m.box((5.96, 14.36, .12), (.32, .06, .18), 'Plain', (.86, .70, .30), .02)
    # back wall: door frame, exit sign, fire extinguisher, the room plate
    for x in S: m.box((x * .66, .04, PLAT + 1.12), (.08, .10, 2.26), 'Steel', ALU, .01)
    m.box((0, .04, PLAT + 2.27), (1.4, .10, .08), 'Steel', ALU, .01)
    m.lathe((2.0, .25, PLAT), [(0, 0), (.10, 0), (.10, .46), (.07, .52), (.03, .56), (0, .56)], 'Shiny', RED, 16); m.tube([(2.0, .25, PLAT + .56), (2.0, .25, PLAT + .62), (2.08, .25, PLAT + .62)], .012, 'Steel', STEEL, 6)
    m.box((-1.7, .04, PLAT + 1.55), (.62, .04, .30), 'Plain', (.98, .97, .94), .01)
    m.build()
    e = Mesh('Exit'); e.box((0, .07, PLAT + 2.55), (.56, .10, .22), 'Plain', WHITE, .01); e.grid((.25, .015, PLAT + 2.46), (-.5, 0, 0), (0, 0, .18), 1, 1, 'ExitSign', (1, 1, 1), (1, 1)); done(e, False, False)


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
    # clock, every hand pivots on the centre
    C = (0, 0, 0)
    c = Mesh('Clock_Body'); c.lathe(C, [(0, -.02), (.47, -.02), (.48, .0), (.47, .05), (.44, .06), (.43, .02), (0, .02)], 'Plain', (.12, .12, .14), 40, axis=(0, -1, 0))
    n = 40; f = [(.43 * math.cos(2 * PI * i / n), -.025, .43 * math.sin(2 * PI * i / n)) for i in range(n)]
    c.add(f, [list(range(n))], [[(.5 + .5 * math.cos(2 * PI * i / n), .5 + .5 * math.sin(2 * PI * i / n)) for i in range(n)]], 'ClockFace', (1, 1, 1)); c.build(False)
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
    for e in horns + earsp + [beard]: standee(h, e, .012)
    standee(h, head, .012)
    for e in horns: ink(h, e, -.008, HORN); back(h, e, HORN, .034)
    for e in earsp: ink(h, e, -.008, FUR); back(h, e, FUR, .034)
    ink(h, beard, -.010, FUR); ink(h, head, -.014, FUR); back(h, head, FUR, .036); back(h, beard, FUR, .036)
    dot(h, ell(0, H - .15, .07, .05, 18), -.020, (1, .86, .84))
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


if sys.argv[-1] == 'class':
    for k in KIDS: kid(k)
    professor(); finish('Class')
else:
    floors(); walls(); windows(); board(); lamps(); desks(); lectern(); props(); finish('Exam')
print('EXAM DONE', sys.argv[-1])
