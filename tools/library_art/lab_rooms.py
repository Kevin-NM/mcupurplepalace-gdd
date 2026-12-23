# The rooms level 08 walks through before it comes back to the lab: polarity hall and warehouse (LabStore), coil well (LabWell), test track (LabTrack),
# and the props the game moves around (LabKit). Every size here repeats TugMap.cs; change both or neither.
#   blender -b -P lab_rooms.py -- store | well | track | kit
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lab import *
BLUE = (.05, .17, .72); NAVY = (.05, .10, .22); SAND = (.90, .74, .50); PALE = (.90, .91, .90)
PCOL = (RED, BLUE)


def rail(a, b, step=1.0): n = max(1, int(round(abs(b - a) / step))); return [a + (b - a) * k / n for k in range(n + 1)]


def wall(m, a, b, layers, doors=(), z0=0.):
    """a wall from a to b (xy), its front is on the left of the walking direction. layers: (z0, z1, inset0, inset1, material, colour, rows, uv den). doors: (from, to, bottom, top) in metres along the wall"""
    L = math.dist(a, b); d = ((b[0] - a[0]) / L, (b[1] - a[1]) / L); n = (-d[1], d[0]); cuts = sorted({round(q, 3) for q in rail(0, L)} | {q for o in doors for q in o[:2]})
    for s, t in zip(cuts, cuts[1:]):
        if t - s < .01: continue
        for lo, hi, i0, i1, mat, col, rows, den in layers:
            hs = [lo + (hi - lo) * k / rows for k in range(rows + 1)]
            for o in doors:
                if o[0] - .005 <= s and t <= o[1] + .005: hs = sorted(set(hs) | {q for q in o[2:] if lo < q < hi})
            for h, g in zip(hs, hs[1:]):
                if any(o[0] - .005 <= s and t <= o[1] + .005 and h >= o[2] - .005 and g <= o[3] + .005 for o in doors): continue
                P = lambda q, z: (a[0] + d[0] * q + n[0] * (i0 + (i1 - i0) * (z - lo) / (hi - lo)), a[1] + d[1] * q + n[1] * (i0 + (i1 - i0) * (z - lo) / (hi - lo)), z0 + z)
                m.add([P(s, h), P(t, h), P(t, g), P(s, g)], [[0, 1, 2, 3]], [[(s * den, h * den), (t * den, h * den), (t * den, g * den), (s * den, g * den)]], mat, col)


def dress(low, high, H, stripe=ORANGE):
    return [(0, .32, .09, .09, 'Rubber', DEEP, 1, .3), (.32, .38, .09, .02, 'Steel', STEEL, 1, .3), (.38, 2.2, .02, .02, 'Panel', low, 3, .28), (2.2, 2.24, .02, .09, 'Tin', stripe, 1, .4), (2.24, 2.5, .09, .09, 'Tin', stripe, 1, .4), (2.5, 2.54, .09, .02, 'Tin', stripe, 1, .4), (2.54, H, .02, .02, 'Panel', high, 4, .28)]


def frame(m, x, y, z0, w, h, col=YEL, deep=.5, lamp=(.9, .25, .08)):
    """hazard door frame across a passage that runs along x"""
    for q in S: m.box((x, y + q * (w / 2 + .14), z0 + h / 2), (deep, .28, h), 'Hazard', (1, 1, 1), .05); m.lathe((x, y + q * w * .46, z0 + h + .46), [(0, 0), (.11, 0), (.11, .05), (.09, .14), (.05, .19), (0, .20)], 'Glow', lamp, 12)
    m.box((x, y, z0 + h + .24), (deep + .12, w + .64, .48), 'Tin', col, .09); m.box((x, y, z0 + .01), (deep + .3, w, .05), 'Steel', (.50, .55, .62), .015)


def lampshade(m, x, y, z, r=.42, col=ORANGE):
    m.tube([(x, y, z + .32), (x, y, z + 1.4)], .025, 'Rubber', RUB, 6); m.lathe((x, y, z), [(r, 0), (r * .95, .05), (r * .45, .26), (.09, .34), (0, .36)], 'Tin', col, 24); m.lathe((x, y, z + .02), [(0, 0), (r * .80, .0), (r * .80, .03)], 'Glow', (1, .82, .52), 20)


def magnet(m, c, w, h, pole, out, up=(0, 0, 1), bev=.05, thick=.10):
    """enamel plate with a printed letter, facing 'out'"""
    o, u = Vector(out).normalized(), Vector(up).normalized(); r = u.cross(o).normalized(); c = Vector(c); hw, hh = w / 2, h / 2; f = .5 * pole
    q = [c + r * a * hw + u * b * hh + o * thick / 2 for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; ins = [c + r * a * (hw - bev) + u * b * (hh - bev) + o * thick for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; bk = [c + r * a * hw + u * b * hh - o * thick / 2 for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    m.add(ins, [[0, 1, 2, 3]], [[(f + .01, .01), (f + .49, .01), (f + .49, .99), (f + .01, .99)]], 'Magnet', (1, 1, 1))
    for i in range(4): j = (i + 1) % 4; m.add([q[i], q[j], ins[j], ins[i]], [[0, 1, 2, 3]], [[(0, 0), (1, 0), (1, .1), (0, .1)]], 'Tin', PCOL[pole]); m.add([bk[i], bk[j], q[j], q[i]], [[0, 1, 2, 3]], [[(0, 0), (1, 0), (1, .1), (0, .1)]], 'Steel', STEEL)


def fence(m, pts, z, h=.95, col=ORANGE):
    for q in (h, h * .55): m.tube([(p[0], p[1], z + q) for p in pts], .035 if q < h else .045, 'Tin', col, 8)
    for p in pts: m.tube([(p[0], p[1], z), (p[0], p[1], z + h)], .045, 'Tin', col, 8); m.lathe((p[0], p[1], z), [(0, 0), (.10, 0), (.10, .03), (.05, .06)], 'Steel', STEEL, 10)


def kraft(m, rnd, x, y, z, s, yaw=0): c = rnd.uniform(.75, 1); m.box((x, y, z + s / 2), (s, s, s), 'Kraft', (.90 * c, .62 * c, .38 * c), .02, rot=(0, 0, yaw)); m.box((x, y, z + s / 2), (s * .18, s * 1.012, s * 1.012), 'Plain', (.96, .80, .52), .004, rot=(0, 0, yaw))
def drum(m, x, y, z, c): m.lathe((x, y, z), [(0, 0), (.30, 0), (.32, .03), (.30, .07), (.30, .34), (.33, .37), (.30, .40), (.30, .70), (.32, .73), (.30, .78), (0, .76)], 'Tin', c, 20)


def toyhead(m, x, y, z, yaw, c, s=.8):
    m.xf.append(place((x, y, z), yaw)); m.ball((0, 0, .23 * s), (.30 * s, .24 * s, .22 * s), 'Tin', c, 20, fn=sq(.40)); m.ball((0, -.215 * s, .24 * s), (.22 * s, .04 * s, .14 * s), 'Plain', DARK, 16, fn=sq(.45))
    for q in S: m.lathe((q * .10 * s, -.262 * s, .25 * s), [(0, 0), (.038 * s, 0)], 'Plain', (.30, .34, .42), 10, axis=(0, -1, 0)); m.lathe((q * .30 * s, 0, .24 * s), [(0, 0), (.08 * s, 0), (.06 * s, .06 * s), (0, .06 * s)], 'Steel', STEEL, 12, axis=(q, 0, 0))
    m.tube([(0, 0, .44 * s), (.02, 0, .62 * s)], .014, 'Steel', STEEL, 6); m.ball((.02, 0, .64 * s), .04 * s, 'Shiny', RED, 10); m.xf.pop()


def floor(m, x0, y0, x1, y1, z, mat, uv0, uv1, step=.75):
    m.grid((x0, y0, z), (x1 - x0, 0, 0), (0, y1 - y0, 0), max(1, int((x1 - x0) / step)), max(1, int((y1 - y0) / step)), mat, (1, 1, 1), (uv1[0] - uv0[0], uv1[1] - uv0[1]), uv0)


# ---------------------------------------------------------------- polarity hall x -17..-10, y 3.6..7.4 and the warehouse x -38..-17.4, y -8.1..8.1
def store():
    rnd = random.Random(21)
    f = Mesh('StoreFloor'); floor(f, -34, -8.1, -17.4, 8.1, 0, 'StoreFloor', (0, 0), (1, 1)); floor(f, -17.4, 3.6, -9.0, 7.4, 0, 'TrackFloor', (0, 0), (.30, .371)); f.build()
    m = Mesh('Hall'); lay = dress(TEAL2, SHELL, 3.5)
    wall(m, (-9.0, 7.4), (-17.4, 7.4), lay); wall(m, (-17.4, 3.6), (-9.0, 3.6), lay); door = [(.95, 2.85, 0, 2.35)]
    wall(m, (-9.6, 3.6), (-9.6, 7.4), lay, door); wall(m, (-17.0, 7.4), (-17.0, 3.6), lay, [(.7, 3.1, 0, 2.45)])
    m.grid((-9.0, 3.6, 3.5), (-8.4, 0, 0), (0, 3.8, 0), 9, 4, 'Panel', tuple(c * .8 for c in SHELL), (2.4, 1))
    for x in (-12.3, -15.2):  # the two teaching gates stand in a thin wall with a doorway
        for q in S: m.box((x, 5.5 + q * 1.45, 1.75), (.24, .90, 3.5), 'Panel', PALE, .03, den=.28)
        m.box((x, 5.5, 3.0), (.24, 2.1, 1.0), 'Panel', PALE, .03, den=.28); frame(m, x, 5.5, 0, 2.0, 2.3, [YEL, YEL][0], .36, (.95, .75, .25))
    for x, y, d in ((-11.75, 4.45, 1.0), (-13.35, 6.55, -1.0)):  # rails the sliding blocks run on, with a socket at the end they belong to
        q = -1 if y < 5.5 else 1; e = x + d * 1.18
        for dz in (-.30, .30): m.tube([(x - d * .55, y + q * .50, 1.15 + dz), (e + d * .55, y + q * .50, 1.15 + dz)], .05, 'Steel', STEEL, 10)
        for xx in (x - d * .5, e + d * .5): m.box((xx, y + q * .62, 1.15), (.12, .34, .95), 'Tin', ORANGE, .03)
        m.box((e + d * .60, y + q * .10, 1.15), (.10, .95, .95), 'Hazard', (1, 1, 1), .02)
    frame(m, -9.4, 5.5, 0, 2.0, 2.2, YEL, .9)
    for x in (-10.9, -13.7, -16.2): lampshade(m, x, 5.5, 2.72, .32)
    for k in range(3): m.tube([(-9.4, 3.72, 3.05 + k * .13), (-17.0, 3.72, 3.05 + k * .13)], .045, 'Rubber', [ORANGE, AQUA, RUB][k], 8)
    m.build()

    m = Mesh('Store'); H = 6.4; lay = dress((.42, .30, .12), SAND, H, YEL); x0, x1, y0, y1 = -38.0, -17.4, -8.1, 8.1
    wall(m, (x1, y1), (x0, y1), lay); wall(m, (x0, y0), (x1, y0), lay); wall(m, (x1, y0), (x1, y1), lay, [(12.4, 14.8, 0, 2.45)]); wall(m, (x0, y1), (x0, y0), lay, [(10.9, 13.3, 1.1, 3.6)])
    m.grid((x1, y0, H), (x0 - x1, 0, 0), (0, y1 - y0, 0), 16, 13, 'Panel', tuple(c * .55 for c in SAND), (5.5, 4.4))
    for x in rail(x0 + 2.0, x1 - 2.0, 4.2):  # roof trusses
        for z in (H - .15, H - .75): m.tube([(x, y0, z), (x, y1, z)], .06, 'Tin', TEAL2, 8)
        ys = rail(y0, y1, .95); m.tube([(x, y, H - (.15 if k % 2 else .75)) for k, y in enumerate(ys)], .035, 'Tin', TEAL2, 6)
    for x in rail(x0, x1, 5.15)[1:-1]:
        for y in (y0 + .10, y1 - .10): m.box((x, y, H / 2), (.34, .22, H), 'Tin', TEAL2, .04); m.box((x, y, .35), (.48, .34, .7), 'Hazard', (1, 1, 1), .03)
    # crane rail
    m.box((-26.2, 1.0, 5.62), (16.6, .10, .34), 'Tin', YEL, .02); [m.box((-26.2, 1.0, z), (16.6, .40, .07), 'Tin', YEL, .02) for z in (5.45, 5.79)]
    for x in rail(-33, -19, 3.5): m.box((x, 1.0, 6.1), (.14, .14, .6), 'Steel', STEEL, .02)
    for x in (-34.6, -17.9): m.box((x, 1.0, 5.6), (.14, .62, .62), 'Hazard', (1, 1, 1), .03)
    for x in (-21.2, -26.2, -31.2):
        for y in (-3.6, 4.6): lampshade(m, x, y, 4.35, .55, TEAL2)
    # ledge: a loading dock 1.1 m up along the west wall
    m.box((-36.0, 0, .53), (3.94, 16.2, 1.06), 'Panel', (.52, .56, .62), .02, den=.28); floor(m, -38, -8.1, -34.0, 8.1, 1.10, 'TrackFloor', (.34, .02), (.62, .36)); m.box((-34.02, 0, 1.0), (.10, 16.2, .24), 'Hazard', (1, 1, 1), .02); m.box((-34.03, 0, .5), (.06, 16.2, .10), 'Rubber', RUB, .02)
    fence(m, [(-33.95, y) for y in rail(-1.9, 8.0, 1.4)], 1.1); fence(m, [(-33.95, y) for y in rail(-8.0, -6.1, 1.0)], 1.1)
    for q in (-6.0, -2.0): m.box((-33.95, q, 1.55), (.26, .22, 3.1), 'Tin', RED, .04); m.lathe((-33.95, q, 3.1), [(0, 0), (.12, 0), (.12, .06), (.06, .2), (0, .22)], 'Glow', (.9, .25, .08), 12)
    m.box((-33.95, -4.0, 3.12), (.22, 4.2, .30), 'Tin', RED, .05)
    m.box((-33.33, -4.0, .012), (1.55, 1.75, .02), 'Hazard', (1, 1, 1), .004)
    frame(m, -38.15, -4.0, 1.1, 2.4, 2.35, AQUA, .7)
    for k, (z, c) in enumerate(((3.9, ORANGE), (4.15, STEEL), (4.4, AQUA))): m.tube([(-37.85, 7.9, z), (-37.85, -1.0, z), (-37.85, -1.2, z + .2), (-37.85, -1.2, 6.3)], .08, 'Tin' if c != STEEL else 'Steel', c, 10)
    # conveyor: legs, frame, rollers; the slats are a part of their own and slide
    m.box((-25.8, -7.1, .46), (15.6, 1.30, .26), 'Tin', TEAL2, .04)
    for q in S: m.box((-25.8, -7.1 + q * .72, .66), (15.6, .12, .26), 'Tin', ORANGE, .03)
    for x in rail(-33.2, -18.4, 1.85):
        for q in S: m.box((x, -7.1 + q * .55, .18), (.14, .14, .36), 'Steel', STEEL, .02); m.lathe((x, -7.1 + q * .79, .66), [(0, 0), (.07, 0), (.05, .04), (0, .04)], 'Steel', STEEL, 10, axis=(0, q, 0))
    for x, c in ((-33.75, AQUA), (-17.95, RED)):  # hatches at both ends
        m.box((x, -7.1, 1.62), (.9, 1.9, .46), 'Tin', c, .08); [m.box((x, -7.1 + q * .88, .95), (.9, .16, 1.0), 'Hazard', (1, 1, 1), .03) for q in S]; m.box((x + (.30 if x < -30 else -.30), -7.1, 1.05), (.04, 1.6, .7), 'Plain', (.02, .02, .05), .005)
        for k in range(6): m.box((x + (.44 if x < -30 else -.44), -7.78 + k * .27, 1.08), (.03, .24, .68), 'Rubber', RUB, .01, rot=(0, rnd.uniform(-.12, .12), 0))
    # shelves along the north wall
    for a, b in ((-32.4, -26.6), (-24.6, -21.4)):
        n = max(1, round((b - a) / 1.9)); w = (b - a) / n
        for x in rail(a, b, w):
            for y in (7.08, 8.0): m.box((x, y, 1.75), (.10, .10, 3.5), 'Tin', TEAL2, .015)
        for z in (.18, 1.28, 2.38, 3.42): m.box(((a + b) / 2, 7.55, z), (b - a, 1.05, .08), 'Wood', (.80, .50, .28), .02); m.box(((a + b) / 2, 7.04, z), (b - a, .05, .13), 'Tin', ORANGE, .01)
        for z in (.22, 1.32, 2.42):
            x = a + .4
            while x < b - .35:
                k = rnd.random()
                if k < .45: s = rnd.uniform(.5, .8); kraft(m, rnd, x + s / 2 - .2, 7.5, z, s, rnd.uniform(-.15, .15)); x += s + .12
                elif k < .7: toyhead(m, x + .1, 7.4, z, rnd.uniform(-.3, .3), rnd.choice([AQUA, YEL, SHELL, RED, ORANGE]), .95); x += .72
                elif k < .88: drum(m, x + .12, 7.5, z, rnd.choice([TEAL2, ORANGE, YEL])); x += .8
                else: x += .35
    for x, y, s in ((-18.4, 7.3, .9), (-18.6, 2.6, .8), (-20.3, 7.4, .8), (-37.2, 6.6, .9), (-36.9, 4.9, .7), (-37.3, -7.2, .8)): kraft(m, rnd, x, y, 1.1 if x < -34 else 0, s, rnd.uniform(-.3, .3))
    for x, y, c in ((-37.4, 3.4, YEL), (-36.6, 3.2, TEAL2), (-37.2, -.6, ORANGE)): drum(m, x, y, 1.1, c)
    m.build()
    s = Mesh('BeltSlats', (0, 0, 0)); [s.box((x, -7.1, .70), (.44, 1.28, .07), 'Rubber', (.15, .15, .22) if k % 4 else (.55, .32, .08), .02) for k, x in enumerate(rail(-33.5, -18.5, .5))]; s.build(False)
    g = Mesh('LedgeGate', (-33.95, -4.0, 0)); g.box((-33.95, -4, 1.45), (.16, 3.76, 2.9), 'Hazard', (1, 1, 1), .04, den=.42); [g.box((-34.04 + .18, -4, z), (.10, 3.6, .16), 'Steel', STEEL, .03) for z in (.5, 1.45, 2.4)]; g.build(False)
    finish('LabStore')


# ---------------------------------------------------------------- the coil well x -57..-38.4, y -8..14.4, floor lost in fog at -6
def well():
    rnd = random.Random(5); m = Mesh('Well'); x0, x1, y0, y1, B, H = -57.0, -38.4, -8.0, 14.4, -9.0, 9.4; low, high = (.05, .24, .30), (.10, .36, .40)
    lay = [(0, 5, .02, .02, 'Panel', tuple(c * .5 for c in low), 4, .28), (5, 9.6, .02, .02, 'Panel', low, 4, .28), (9.6, 9.9, .10, .10, 'Tin', ORANGE, 1, .4), (9.9, 18.4, .02, .02, 'Panel', high, 7, .28)]
    wall(m, (x1, y1), (x0, y1), lay, (), B); wall(m, (x0, y1), (x0, y0), lay, (), B); wall(m, (x0, y0), (x1, y0), lay, (), B); wall(m, (x1, y0), (x1, y1), lay, [(2.8, 5.2, 10.1, 12.6), (18.4, 20.8, 9, 11.5)], B)
    m.grid((x1, y0, H), (x0 - x1, 0, 0), (0, y1 - y0, 0), 14, 16, 'Panel', tuple(c * .6 for c in high), (5, 6))
    # copper windings hug the walls, each turn a rounded rectangle
    def turn(z, r, inset, mat, col, n=8):
        R = 2.6; o = []; X0, X1, Y0, Y1 = x0 + inset, x1 - inset, y0 + inset, y1 - inset
        for cx, cy, a0 in ((X1 - R, Y0 + R, -PI / 2), (X1 - R, Y1 - R, 0), (X0 + R, Y1 - R, PI / 2), (X0 + R, Y0 + R, PI)): o += [(cx + R * math.cos(a0 + PI / 2 * k / 8), cy + R * math.sin(a0 + PI / 2 * k / 8), z) for k in range(9)]
        m.tube(o + [o[0]], r, mat, col, n, False)
    for z in (-7.6, -7.1, -6.6, -6.1, -5.2, -4.7, -4.2, -2.9, -2.4, -1.9, 5.2, 5.7, 6.2, 7.2, 7.7, 8.2): turn(z, .19, .34, 'Brass', COPPER)
    for z in (-5.65, -3.55, 6.7): turn(z, .07, .52, 'Glow', (.25, .85, 1.0), 6)
    for x in (x0 + 4.6, x0 + 9.3, x0 + 14): [m.box((x, y, .5), (.5, .8, 17.6), 'Tin', TEAL2, .05) for y in (y0 + .3, y1 - .3)]
    for y in (-2.5, 3.2, 8.9): m.box((x0 + .3, y, .5), (.8, .5, 17.6), 'Tin', TEAL2, .05)
    def deck(x0, y0, x1, y1, z, pillar=None):
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2; m.box((cx, cy, z - .24), (x1 - x0, y1 - y0, .44), 'Tin', ORANGE, .06); floor(m, x0 + .05, y0 + .05, x1 - .05, y1 - .05, z + .002, 'TrackFloor', (.34, .02), (.34 + .07 * (x1 - x0), .02 + .085 * (y1 - y0)), .8)
        for a, b, c, d in ((x0, y0, x1, y0), (x0, y1, x1, y1), (x0, y0, x0, y1), (x1, y0, x1, y1)): m.box(((a + c) / 2, (b + d) / 2, z - .10), (abs(c - a) + .10, abs(d - b) + .10, .18), 'Hazard', (1, 1, 1), .02)
        for px, py, r in pillar or ((cx, cy, .8),):
            m.lathe((px, py, B), [(r * .8, 0), (r * .8, z - .5 - B), (r * 1.25, z - .45 - B)], 'Tin', SHELL, 24)
            for k in range(int((z - B - 1.2) / .32)): m.tube(loop(r * .84, B + .5 + k * .32, 24, x=px, y=py), .11, 'Brass', COPPER, 8, False) if k % 9 < 6 else None
    deck(-42.2, -6.8, -38.35, -1.6, 1.1, ((-40.3, -4.2, .9),)); deck(-52.0, -6.8, -46.6, -1.6, 1.1, ((-50.4, -4.2, .8), (-48.0, -4.2, .8))); deck(-54.9, 2.9, -52.3, 5.5, 2.1, ((-53.6, 4.2, .75),)); deck(-54.9, 9.9, -52.3, 12.7, 3.0, ((-53.6, 11.3, .75),)); deck(-42.6, 9.9, -38.35, 14.38, 0, ((-40.5, 12.1, .9),))
    # the round turntable where the spinning robot lives
    c = (-46.5, 6.0); m.lathe((*c, 0), [(0, 2.3), (3.2, 2.3), (3.75, 2.45), (3.95, 2.62), (3.95, 2.92), (3.86, 3.0)], 'Tin', ORANGE, 64); m.lathe((*c, 0), [(3.96, 2.62), (4.0, 2.66), (4.0, 2.88), (3.96, 2.92)], 'Hazard', (1, 1, 1), 64)
    n = 48; P = [(c[0] + 3.88 * math.cos(2 * PI * k / n), c[1] + 3.88 * math.sin(2 * PI * k / n), 3.0) for k in range(n)]
    for r0, r1 in ((0, 1.3), (1.3, 2.6), (2.6, 3.88)):
        for k in range(n):
            a, b = 2 * PI * k / n, 2 * PI * (k + 1) / n; q = [(r0 * math.cos(a), r0 * math.sin(a)), (r1 * math.cos(a), r1 * math.sin(a)), (r1 * math.cos(b), r1 * math.sin(b)), (r0 * math.cos(b), r0 * math.sin(b))]; q = q[1:] if r0 == 0 else q; q = q if r0 else [q[-1], q[0], q[1]]
            m.add([(c[0] + u, c[1] + v, 3.0) for u, v in q], [list(range(len(q)))], [[(.838 + u / 3.88 * .148, .185 + v / 3.88 * .170) for u, v in q]], 'TrackFloor', (1, 1, 1))
    m.lathe((*c, B), [(1.7, 0), (1.7, 9.6), (2.6, 11.2)], 'Tin', SHELL, 36); [m.tube(loop(1.80, B + .6 + k * .36, 36, x=c[0], y=c[1]), .15, 'Brass', COPPER, 8, False) for k in range(26) if k % 8 < 6]; [m.tube(loop(1.86, z, 36, x=c[0], y=c[1]), .06, 'Glow', (.25, .85, 1.0), 6, False) for z in (-6.0, -3.0, -.2)]
    ang = [PI / 2 + .33 + (2 * PI - .66) * k / 22 for k in range(23)]; fence(m, [(c[0] + 3.72 * math.cos(a), c[1] + 3.72 * math.sin(a)) for a in ang], 3.0, .85, AQUA)
    # masts for the two rings and the wall magnet
    for x, y, z, zz in ((-54.3, 5.42, 2.1, 3.75), (-54.3, 12.66, 3.0, 4.65)): m.tube([(x, y + .12, z - .2), (x, y + .12, zz - .55)], [.16, .12], 'Tin', SHELL, 12); m.lathe((x, y + .12, z), [(.28, 0), (.26, .10), (.16, .16)], 'Steel', STEEL, 16)
    m.box((-56.75, 11.3, 4.3), (.5, 1.5, 1.7), 'Tin', SHELL, .06)
    # hinge of the drawbridge, rails of the magnet sled
    m.lathe((-46.6, -5.25, 1.0), [(0, 0), (.16, 0), (.16, 2.1), (0, 2.1)], 'Steel', STEEL, 14, axis=(0, 1, 0)); [m.box((-46.75, -4.2 + q * 1.16, 1.3), (.4, .24, .7), 'Tin', RED, .05) for q in S]; m.box((-42.1, -4.2, .86), (.34, 2.1, .2), 'Steel', STEEL, .03)
    for q in S: m.tube([(-52.4, 11.3 + q * .95, 2.42), (-44.9, 11.3 + q * .95, 2.42)], .10, 'Steel', STEEL, 12)
    for x in rail(-51.8, -45.2, 1.1): m.box((x, 11.3, 2.33), (.16, 2.1, .12), 'Tin', TEAL2, .02)
    for x in (-50.2, -47.2): m.tube([(x, 11.3, 2.3), (x, 14.2, 1.2)], .10, 'Tin', TEAL2, 10)
    # monorail of the crane robot, a loop under the roof
    pts = [(-41.6, 5.4), (-43.9, 8.3), (-46.0, 12.9), (-51.0, 9.2), (-51.4, 4.2), (-47.6, -.7), (-41.6, .9), (-39.6, 6.6), (-40.9, 12.2)]
    def spline(t): i = min(int(t), len(pts) - 2); s = t - i; a, b, d, e = pts[max(0, i - 1)], pts[i], pts[i + 1], pts[min(len(pts) - 1, i + 2)]; return tuple(.5 * (2 * b[j] + (d[j] - a[j]) * s + (2 * a[j] - 5 * b[j] + 4 * d[j] - e[j]) * s * s + (3 * b[j] - a[j] - 3 * d[j] + e[j]) * s ** 3) for j in (0, 1))
    cur = [spline(k / 8) for k in range(8 * (len(pts) - 1) + 1)]; m.tube([(*p, 8.7) for p in cur], .13, 'Tin', YEL, 10); [m.tube([(*cur[k], 8.75), (*cur[k], 9.4)], .06, 'Steel', STEEL, 8) for k in range(0, len(cur), 6)]
    frame(m, -38.5, -4.0, 1.1, 2.4, 2.35, AQUA, .4); frame(m, -38.5, 11.6, 0, 2.4, 2.35, WHITE, .4)
    for x, y in ((-42.6, 1.6), (-52.2, 8.4), (-47.5, -4.2), (-41, 12.2)): lampshade(m, x, y, 7.3, .6)
    m.build()
    f = Mesh('WellFog'); f.grid((x0, y0, -6.0), (x1 - x0, 0, 0), (0, y1 - y0, 0), 12, 14, 'Goo', VIO); f.build(False)
    b = Mesh('Bridge', (-46.6, -4.2, 1.0)); L = 4.4  # modelled lying down; standing up its underside looks at the player
    b.box((-46.6 + L / 2, -4.2, .98), (L, 2.0, .16), 'Tin', YEL, .03); [b.box((-46.6 + L / 2, -4.2 + q * .94, 1.10), (L, .10, .14), 'Hazard', (1, 1, 1), .02) for q in S]
    for k in range(10): b.box((-46.35 + k * .44, -4.2, 1.07), (.30, 1.74, .03), 'Steel', (.60, .66, .74), .008)
    for q in S: b.box((-46.6 + L / 2, -4.2 + q * .6, .84), (L - .3, .14, .16), 'Steel', STEEL, .03)
    magnet(b, (-46.6 + 3.55, -4.2, .84), 1.35, 1.35, 1, (0, 0, -1), (1, 0, 0)); b.build(False)
    s = Mesh('Sled', (-51.15, 11.3, 3.0)); X, Y = -51.15, 11.3; s.box((X, Y, 2.86), (2.24, 2.8, .26), 'Tin', AQUA, .07); s.box((X, Y, 2.98), (2.0, 2.56, .03), 'Steel', (.62, .68, .76), .01); [s.box((X + q * 1.1, Y, 2.9), (.08, 2.8, .20), 'Hazard', (1, 1, 1), .02) for q in S]
    for k in range(3): o = X - .45 + k * .42; s.add([(o, Y - .5, 3.0), (o + .22, Y - .5, 3.0), (o + .55, Y, 3.0), (o + .22, Y + .5, 3.0), (o, Y + .5, 3.0), (o + .33, Y, 3.0)], [[0, 1, 2, 5], [5, 2, 3, 4]], [[(.1, .1)] * 4] * 2, 'Glow', (1, .72, .25))
    for q in S: s.box((X, Y + q * .95, 2.62), (1.9, .30, .26), 'Shiny', RED, .05); s.tube([(X - 1.0, Y + 1.32 * q, 3.0), (X - 1.0, Y + 1.32 * q, 3.8), (X + 1.0, Y + 1.32 * q, 3.8), (X + 1.0, Y + 1.32 * q, 3.0)], .045, 'Tin', ORANGE, 8) if q > 0 else None
    s.build(False)
    finish('LabWell')


# ---------------------------------------------------------------- the test track x -38.2..-10.2, y 8.8..14.4
def track():
    m = Mesh('Track'); x0, x1, y0, y1, H = -38.4, -10.0, 8.8, 14.4, 4.3
    floor(m, -38.2, 8.8, -10.2, 14.4, 0, 'TrackFloor', (0, .39), (1, .80)); floor(m, -10.2, 10.5, -8.6, 12.7, 0, 'TrackFloor', (.34, .02), (.45, .20))
    lay = [(0, .30, .09, .09, 'Rubber', DEEP, 1, .3), (.30, .36, .09, .02, 'Steel', STEEL, 1, .3), (.36, 1.3, .02, .02, 'Panel', PALE, 2, .28), (1.3, 1.56, .07, .07, 'Tin', RED, 1, .4), (1.56, 1.82, .07, .07, 'Tin', BLUE, 1, .4), (1.82, 3.6, .02, .02, 'Panel', PALE, 3, .28), (3.6, H, .02, .55, 'Panel', PALE, 2, .28)]
    wall(m, (x1, y1), (x0, y1), lay); wall(m, (x0, y0), (x1, y0), lay); wall(m, (x1, y0), (x1, y1), lay, [(1.8, 3.8, 0, 2.35)]); wall(m, (x0, y1), (x0, y0), lay, [(1.6, 4.0, 0, 2.5)]); m.grid((x1, y0 + .5, H), (x0 - x1, 0, 0), (0, y1 - y0 - 1, 0), 24, 4, 'Panel', tuple(c * .8 for c in PALE), (8, 1.4))
    for i, x in enumerate((-36.2, -31.6, -27.4, -21.2, -17.4, -13.6)):  # coil arches
        P = [(x, y0 + .16, .1), (x, y0 + .16, 3.2), (x, y0 + .5, 3.9), (x, y0 + 1.1, 4.12), (x, y1 - 1.1, 4.12), (x, y1 - .5, 3.9), (x, y1 - .16, 3.2), (x, y1 - .16, .1)]; m.tube(P, .20, 'Tin', WHITE, 12)
        for q in S: m.tube([(x + q * .16, *p[1:]) for p in P], .045, 'Glow', [(1, .22, .16), (.20, .45, 1)][i % 2], 6)
        for y in (y0 + .16, y1 - .16): [m.tube(loop(.27, .9 + k * .16, 16, x=x, y=y), .07, 'Brass', COPPER, 8, False) for k in range(9)]; m.box((x, y, .16), (.62, .5, .32), 'Hazard', (1, 1, 1), .03)
    for k in range(11): m.box((-36.9 + k * 2.6, 11.6, 4.22), (1.5, .34, .08), 'Glow', (.85, .92, 1), .02)
    # wall with the inner gate
    for y in (9.5, 13.7): m.box((-24.6, y, H / 2), (.26, 1.4, H), 'Panel', PALE, .03, den=.28)
    m.box((-24.6, 11.6, 3.55), (.26, 2.9, 1.5), 'Panel', PALE, .03, den=.28); frame(m, -24.6, 11.6, 0, 2.8, 2.5, YEL, .5)
    for y in (9.9, 11.6, 13.3):  # docks: a pair of buffers in the floor, low enough to step over
        for q in S: m.box((-25.15, y + q * .52, .10), (.7, .16, .2), 'Hazard', (1, 1, 1), .03)
    frame(m, -9.6, 11.6, 0, 2.0, 2.2, RED, 1.1); frame(m, -38.4, 11.6, 0, 2.4, 2.35, WHITE, .5)
    m.build(); finish('LabTrack')


# ---------------------------------------------------------------- props, all standing on the origin and facing +y
def props():
    for p in (0, 1):
        t = 'NS'[p]; c = PCOL[p]
        m = Mesh('Crate' + t); m.box((0, 0, .29), (1.18, 1.18, .50), 'Tin', (.40, .44, .54), .03)
        for a in S:
            for b in S: m.box((a * .60, b * .60, .29), (.13, .13, .58), 'Steel', STEEL, .03)
        for z in (.05, .53): [m.box((0, q * .60, z), (1.1, .10, .10), 'Tin', c, .02) for q in S]; [m.box((q * .60, 0, z), (.10, 1.1, .10), 'Tin', c, .02) for q in S]
        for o in ((0, 1, 0), (0, -1, 0), (1, 0, 0), (-1, 0, 0)): magnet(m, (o[0] * .59, o[1] * .59, .29), .80, .36, p, o, thick=.06, bev=.03)
        magnet(m, (0, 0, .53), 1.0, 1.0, p, (0, 0, 1), (0, 1, 0), thick=.07); m.build(False)
        m = Mesh('Anchor' + t); ax = (0, 1, 0); m.lathe((0, 0, 0), [(.52, -.12), (.80, -.14), (.90, -.05), (.90, .08), (.80, .17), (.52, .15), (.52, -.12)], 'Shiny', c, 36, axis=ax)
        for k in range(12): a = k * PI / 6; m.tube([(r * math.cos(a), y, r * math.sin(a)) for r, y in ((.47, -.16), (.47, .20), (.95, .22), (.97, -.18), (.47, -.16))], .045, 'Brass', COPPER, 7, False)
        m.lathe((0, 0, 0), [(0, .02), (.50, .02), (.52, -.08)], 'Tin', (.22, .26, .36), 28, axis=ax); magnet(m, (0, .04, 0), .62, .62, p, (0, 1, 0), thick=.08); m.tube([(.70 * math.cos(u), .19, .70 * math.sin(u)) for u in np.linspace(0, 2 * PI, 40)], .035, 'Glow', [(1, .25, .18), (.22, .5, 1)][p], 6, False); m.build(False)
        m = Mesh('CartPlate' + t, (0, .62, .95)); magnet(m, (0, .62, .95), 1.45, 1.15, p, (0, 1, 0)); m.build(False)
        m = Mesh('Plate' + t); pts = [(-.62, -1.15), (.62, -1.15), (.62, .9), (.35, 1.2), (-.35, 1.2), (-.62, .9)]; m.xf.append(lambda q: (-q[0], -q[1], q[2])); m.slab(pts, -.16, .02, 'Steel', STEEL, bev=.05); m.slab([(x * .9, z * .92) for x, z in pts], -.22, -.14, 'Shiny', c, bev=.04); m.xf.pop(); magnet(m, (0, .24, 0), .92, .92, p, (0, 1, 0), thick=.08)
        for a in S:
            for z in (-.95, .85): bolt(m, (a * .48, .20, z), (0, 1, 0), .06)
        m.build(False)
    m = Mesh('Cart'); m.box((0, 0, .42), (1.30, 1.10, .34), 'Tin', SHELL, .08); m.box((0, -.10, .78), (1.05, .74, .40), 'Tin', TEAL2, .10); m.box((0, .46, .95), (1.2, .16, 1.0), 'Tin', (.30, .34, .44), .05); m.box((0, 0, .24), (1.36, 1.2, .10), 'Rubber', RUB, .03)
    for q in S: m.tube([(q * .30, -.45, .95), (q * .30, -.62, 1.25)], .06, 'Steel', STEEL, 10); m.ball((q * .30, -.64, 1.3), .10, 'Glow', (1, .6, .2), 12); [m.lathe((q * .60, y, .16), [(0, 0), (.16, 0), (.16, .10), (0, .10)], 'Rubber', RUB, 18, axis=(q, 0, 0)) for y in (-.38, .38)]
    [m.tube(loop(.24, .99 + k * .06, 18, y=-.10), .035, 'Brass', COPPER, 7, False) for k in range(4)]; m.build(False)
    m = Mesh('Slider'); m.box((0, 0, 0), (.80, .74, .84), 'Tin', SHELL, .08); [m.box((0, 0, z), (.86, .80, .12), 'Tin', TEAL2, .03) for z in (-.36, .36)]; magnet(m, (.40, 0, 0), .62, .62, 1, (1, 0, 0)); m.build(False)
    m = Mesh('Arrow')
    for k in range(2): o = -.34 + k * .34; m.add([(o, 0, -.22), (o + .16, 0, -.22), (o + .36, 0, 0), (o + .16, 0, .22), (o, 0, .22), (o + .20, 0, 0)], [[0, 1, 2, 5], [5, 2, 3, 4]], [[(.1, .1)] * 4] * 2, 'Glow', (1, .72, .22))
    m.build(False)
    m = Mesh('Shut')  # a shutter 1 m wide and 1 m tall would be stretched, so it is made at 2.4 x 2.4 and scaled a little
    for k in range(9): m.box((0, 0, .14 + k * .27), (.10, 2.40, .255), 'Tin', (.56, .62, .70) if k % 2 else (.66, .72, .80), .05)
    m.box((.04, 0, .10), (.14, 1.6, .10), 'Rubber', RUB, .03); m.build(False)
    m = Mesh('FogBall'); m.ball((0, 0, 0), .44, 'Goo', VIO, 20); [m.ball((q * .15, .36, .08), (.09, .06, .11), 'Glow', (1, .9, .5), 10) for q in S]; [m.tube([(.36 * math.cos(a), -.10, .36 * math.sin(a)), (.30 * math.cos(a), -.50, .30 * math.sin(a)), (.12 * math.cos(a), -.85, .12 * math.sin(a))], [.13, .09, .02], 'Goo', VIO, 8) for a in (0, 1.3, 2.5, 3.8, 5.0)]; m.build(False)
    m = Mesh('Sling')  # what holds the recycler over the well
    m.tube(loop(1.02, .62, 36), .07, 'Tin', YEL, 8, False); [m.tube([(1.02 * math.cos(a), 1.02 * math.sin(a), .62), (.5 * math.cos(a), .5 * math.sin(a), 3.2), (0, 0, 3.9)], .035, 'Steel', STEEL, 6) for a in (.8, 2.4, 3.9, 5.5)]; m.tube([(0, 0, 3.9), (0, 0, 9)], .05, 'Steel', STEEL, 8); m.lathe((0, 0, 3.8), [(0, 0), (.12, .02), (.12, .2), (0, .24)], 'Tin', RED, 14); m.build(False)
    finish('LabKit')


{'store': store, 'well': well, 'track': track, 'kit': props}[sys.argv[-1]](); print('ROOM DONE', sys.argv[-1])
