# Toy robot lab for level 08: the room with its talking mainframe. The cast lives in lab_bots.py.
# blender -b -P lab.py      writes Lab.fbx into the current folder
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
S = (-1, 1); SHELL = (.93, .86, .72); WHITE = (.95, .94, .90); ORANGE = (.90, .30, .07); TEAL2 = (.06, .38, .40); AQUA = (.16, .62, .62); DEEP = (.045, .12, .19); RED = (.82, .07, .06)
YEL = (.98, .62, .10); STEEL = (.62, .68, .76); DARK = (.045, .05, .10); COPPER = (.92, .42, .20); VIO = (.34, .10, .58); HOT = (.80, .30, 1.0); GREEN = (.10, .46, .27); RUB = (.10, .10, .15)


def sq(e, ez=None):
    """superellipsoid: e<1 squares the ball into a soft toy box"""
    ez = ez or e; return lambda p: (math.copysign(abs(p[0]) ** e, p[0]), math.copysign(abs(p[1]) ** e, p[1]), math.copysign(abs(p[2]) ** ez, p[2]))


def fade(c, z0, z1, k=.62):
    """painted gradient, darker towards z0"""
    return lambda v: tuple(q * (k + (1 - k) * min(1, max(0, (v[2] - z0) / (z1 - z0)))) for q in c)


def loop(r, z, n=28, ry=None, x=0, y=0): return [(x + r * math.cos(t), y + (ry or r) * math.sin(t), z) for t in np.linspace(0, 2 * PI, n)]
def bolt(m, p, axis=(0, 0, 1), r=.03, col=STEEL): m.lathe(p, [(0, 0), (r, 0), (r, r * .5), (r * .6, r * .9), (0, r * .9)], 'Steel', col, 8, axis=axis)


# ---------------------------------------------------------------- the room: x -9..9, y -1..19
DOCKS = ((4.55, 6.45), (10.65, 12.55))  # the two docks on the left wall are real doorways now: y range, 2.3 m high


def wall_path():
    """rounded rectangle, counter-clockwise, returns (x, y, nx, ny, distance)"""
    r = 3.2; x1, y0, y1 = 9.0, -1.0, 19.0; o = []
    for cx, cy, a0 in ((x1 - r, y0 + r, -PI / 2), (x1 - r, y1 - r, 0), (-x1 + r, y1 - r, PI / 2), (-x1 + r, y0 + r, PI)):
        for k in range(13): a = a0 + PI / 2 * k / 12; o.append((cx + r * math.cos(a), cy + r * math.sin(a), math.cos(a), math.sin(a)))
    out = []; d = 0; o.append(o[0])
    for a, b in zip(o, o[1:]):
        l = math.dist(a[:2], b[:2]); n = max(1, int(l))
        ts = {k / n for k in range(n)} | {(q - a[1]) / (b[1] - a[1]) for d2 in DOCKS for q in d2 if a[0] < -8.99 and b[0] < -8.99 and abs(b[1] - a[1]) > 5}
        for t in sorted(ts): out.append((*(a[i] + (b[i] - a[i]) * t for i in range(4)), d + l * t))
        d += l
    out.append((*out[0][:4], d)); return out


def band(m, path, z0, z1, i0, i1, mat, col, nv=1, v0=0, v1=1, den=.36):
    """a strip that follows the wall; i0/i1 push it into the room at bottom and top"""
    for a, b in zip(path, path[1:]):
        if z1 <= 2.31 and a[0] < -8.99 and b[0] < -8.99 and any(lo - .01 <= min(a[1], b[1]) and max(a[1], b[1]) <= hi + .01 for lo, hi in DOCKS): continue
        P = lambda q, v: (q[0] - q[2] * (i0 + (i1 - i0) * v), q[1] - q[3] * (i0 + (i1 - i0) * v), z0 + (z1 - z0) * v)
        for k in range(nv):
            s, t = k / nv, (k + 1) / nv; vs, vt = v0 + (v1 - v0) * s, v0 + (v1 - v0) * t
            m.add([P(b, s), P(a, s), P(a, t), P(b, t)], [[0, 1, 2, 3]], [[(b[4] * den, vs), (a[4] * den, vs), (a[4] * den, vt), (b[4] * den, vt)]], mat, col)


def room():
    rnd = random.Random(8); W = wall_path()
    m = Mesh('Floor'); m.grid((-9, -1, 0), (18, 0, 0), (0, 20, 0), 36, 40, 'LabFloor', (1, 1, 1)); m.build()
    m = Mesh('Shell')
    band(m, W, 0, .34, .10, .10, 'Rubber', DEEP); band(m, W, .34, .40, .10, .02, 'Steel', STEEL); band(m, W, .40, 2.30, .02, .02, 'Panel', TEAL2, 4, 0, 1, .28)
    band(m, W, 2.30, 2.34, .02, .10, 'Tin', ORANGE); band(m, W, 2.34, 2.66, .10, .10, 'Tin', ORANGE); band(m, W, 2.66, 2.70, .10, .02, 'Tin', ORANGE)
    band(m, W, 2.70, 5.30, .02, .02, 'Panel', SHELL, 5, 0, 1.4, .28)
    for k in range(6):  # coved ceiling
        a, b = k / 6 * PI / 2, (k + 1) / 6 * PI / 2
        band(m, W, 5.3 + 1.3 * math.sin(a), 5.3 + 1.3 * math.sin(b), .02 + 1.6 * (1 - math.cos(a)), .02 + 1.6 * (1 - math.cos(b)), 'Panel', tuple(c * .92 for c in SHELL), 1, k / 6, (k + 1) / 6, .28)
    m.grid((9, -1, 6.6), (-18, 0, 0), (0, 20, 0), 18, 20, 'Panel', tuple(c * .70 for c in SHELL), (4.5, 5))
    for y in (2.4, 5.6, 8.8, 12, 15.2):  # ribs
        if y not in (5.6, 12): m.tube([(-8.9, y, .3), (-8.9, y, 5.2), (-8.5, y, 6.0), (-7.4, y, 6.45), (0, y, 6.5), (7.4, y, 6.45), (8.5, y, 6.0), (8.9, y, 5.2), (8.9, y, .3)], .13, 'Tin', WHITE, 10)
        for q in S:
            if y in (5.6, 12): continue
            m.lathe((q * 8.88, y, .34), [(0, 0), (.26, 0), (.26, .10), (.18, .22), (.18, .34), (0, .34)], 'Tin', ORANGE, 12); m.lathe((q * 8.88, y, 2.5), [(.16, -.22), (.21, -.18), (.21, .18), (.16, .22)], 'Steel', STEEL, 12)
    m.build()
    # ceiling: cable trays, gantry and the track the three light rings sit in
    m = Mesh('Roof')
    for x in (-5.2, 5.2): m.box((x, 9, 6.1), (.30, 18, .34), 'Tin', (.36, .40, .50), .05); [m.box((x, y, 6.1), (.40, .10, .44), 'Steel', STEEL, .02) for y in range(1, 19, 2)]
    for k in range(4): m.tube([(-7.0 + k * .14, -.6, 6.1), (-7.0 + k * .14, 8, 6.02 - .1 * k), (-6.8 + k * .10, 17, 6.1)], .05, 'Rubber', [ORANGE, AQUA, RUB, YEL][k], 8)
    for r in (3.55, 4.45): m.tube(loop(r, 5.82, 64, y=8.6), .07, 'Steel', STEEL, 8, False)
    m.lathe((0, 8.6, 5.66), [(3.6, .22), (3.6, .0), (3.66, -.05), (4.34, -.05), (4.4, 0), (4.4, .22)], 'Tin', WHITE, 64)
    for k in range(8): a = k * PI / 4; m.tube([(4 * math.cos(a), 8.6 + 4 * math.sin(a), 5.8), (4 * math.cos(a), 8.6 + 4 * math.sin(a), 6.6)], .05, 'Steel', STEEL, 8)
    m.lathe((0, 8.6, 5.3), [(0, 0), (.32, .02), (.44, .16), (.44, .5), (.2, .7), (.12, 1.3), (0, 1.3)], 'Tin', ORANGE, 24); m.lathe((0, 8.6, 5.28), [(0, 0), (.24, 0), (.24, .03)], 'Glow', (.9, .6, .3), 20); m.build()
    for i in range(3):  # one third of the ring light per repaired robot
        m = Mesh(f'Lamp{i}', (0, 8.6, 5.6)); a0 = i * 2 * PI / 3 + .05; a1 = (i + 1) * 2 * PI / 3 - .05
        m.grid((0, 0, 0), (1, 0, 0), (0, 1, 0), 22, 1, 'Glow', (1, 1, 1), fn=lambda p, u, v: ((3.72 + .56 * v) * math.cos(a0 + (a1 - a0) * u), 8.6 + (3.72 + .56 * v) * math.sin(a0 + (a1 - a0) * u), 5.585)); m.build(False)
    # portholes on the right wall, the light mask behind them is only seen by the sun
    m = Mesh('Portholes')
    for y in (3.9, 8.4, 12.9):
        m.lathe((8.98, y, 3.95), [(1.12, 0), (1.36, .02), (1.40, .10), (1.36, .22), (1.22, .28), (1.10, .26), (1.06, .14), (1.06, 0)], 'Tin', ORANGE, 40, axis=(-1, 0, 0))
        for k in range(8): a = k * PI / 4 + PI / 8; bolt(m, (8.74, y + 1.28 * math.cos(a), 3.95 + 1.28 * math.sin(a)), (-1, 0, 0), .055)
        m.box((8.86, y, 3.95), (.07, .08, 2.14), 'Steel', STEEL, .02); m.box((8.86, y, 3.95), (.07, 2.14, .08), 'Steel', STEEL, .02)
    m.build()
    m = Mesh('SunMask'); Y = [(-4, 2.4), (2.4, 5.4), (5.4, 6.9), (6.9, 9.9), (9.9, 11.4), (11.4, 14.4), (14.4, 22)]; q = lambda a, b, c, d: m.add([a, b, c, d], [[0, 1, 2, 3]], [[(0, 0)] * 4], 'Plain', INK)
    for k, (a, b) in enumerate(Y):
        if k % 2 == 0: q((9.4, a, 0), (9.4, b, 0), (9.4, b, 10), (9.4, a, 10)); continue
        c = (a + b) / 2; q((9.4, a, 0), (9.4, b, 0), (9.4, b, 2.45), (9.4, a, 2.45)); q((9.4, a, 5.45), (9.4, b, 5.45), (9.4, b, 10), (9.4, a, 10)); n = 32
        R = lambda t: (9.4, c + 1.5 * max(-1, min(1, 1.42 * math.cos(t))), 3.95 + 1.5 * max(-1, min(1, 1.42 * math.sin(t)))); C = lambda t: (9.4, c + 1.02 * math.cos(t), 3.95 + 1.02 * math.sin(t))
        for i in range(n): t, u = 2 * PI * i / n, 2 * PI * (i + 1) / n; q(C(t), C(u), R(u), R(t))
        m.box((9.4, c, 3.95), (.05, .10, 2.1), 'Plain', INK, .01); m.box((9.4, c, 3.95), (.05, 2.1, .10), 'Plain', INK, .01)
    m.build(False)
    # the four coil columns
    m = Mesh('Columns')
    for x, y in ((-3.7, 5.4), (3.7, 5.4), (-3.7, 11.8), (3.7, 11.8)):
        m.lathe((x, y, 0), [(0, 0), (.74, 0), (.76, .06), (.70, .16), (.62, .20), (.62, .28)], 'Steel', STEEL, 24); m.lathe((x, y, .20), [(.56, 0), (.66, .08), (.68, .30), (.66, .62), (.56, .72)], 'Hazard', (1, 1, 1), 24)
        for z in (.36, .74): m.tube(loop(.69, z, 26, x=x, y=y), .055, 'Rubber', RUB, 8, False)
        m.lathe((x, y, .9), [(.56, 0), (.50, .08), (.40, .12), (.36, .3), (.36, 4.4), (.46, 4.5), (.62, 4.62), (.66, 5.0), (.60, 5.7)], 'Tin', SHELL, 24)
        for k in range(11): m.tube(loop(.43, 1.42 + k * .155, 24, x=x, y=y), .072, 'Brass', COPPER, 8, False)
        for z in (1.27, 3.12): m.lathe((x, y, z), [(.42, -.07), (.54, -.05), (.54, .05), (.42, .07)], 'Steel', STEEL, 24)
        m.box((x, y - .52, 2.2), (.10, .06, 1.7), 'Tin', ORANGE, .02)
    m.build()
    m = Mesh('CoilRing', (0, 0, 0)); [m.tube(loop(.53, z, 28), .035, 'Glow', (1, 1, 1), 6, False) for z in (1.27, 3.12)]; m.build(False)
    # docks on the left wall
    m = Mesh('Docks')
    for i, y in enumerate((5.5, 11.6)):
        for q in S: m.box((-8.72, y + q * 1.18, 1.16), (.5, .28, 2.32), 'Hazard', (1, 1, 1), .05)
        m.box((-8.68, y, 2.36), (.62, 2.76, .50), 'Tin', [YEL, RED][i], .10)
        for q in S: m.lathe((-8.50, y + q * 1.05, 2.74), [(0, 0), (.13, 0), (.13, .06), (.11, .16), (.06, .22), (0, .23)], 'Glow', (.9, .25, .08), 14)
        m.box((-8.1, y, .035), (1.3, 2.1, .07), 'Steel', (.50, .55, .62), .02)
    m.build()
    for i, y in enumerate((5.5, 11.6)):
        m = Mesh(f'Shutter{i}', (-8.74, y, 0))
        for k in range(8): m.box((-8.74, y, .14 + k * .27), (.10, 2.08, .255), 'Tin', (.56, .62, .70) if k % 2 else (.62, .68, .76), .05)
        m.box((-8.68, y, .10), (.12, 1.5, .10), 'Rubber', RUB, .03); m.build(False)
    mainframe(); furniture(rnd); finish('Lab')


def mainframe():
    """a computer with a face: the screen is its eyes, the round hatch its mouth"""
    m = Mesh('Main'); Y = 16.6
    m.box((0, Y + 1.2, .22), (8.4, 2.9, .44), 'Steel', (.42, .46, .56), .10); m.box((0, Y - .30, .12), (7.4, .5, .24), 'Hazard', (1, 1, 1), .04)
    m.box((0, Y + 1.2, 3.46), (5.2, 2.42, .20), 'Tin', ORANGE, .08); m.ball((0, Y + 1.15, 4.38), (2.45, 1.12, .98), 'Tin', SHELL, 48, fn=sq(.36)); m.ball((0, Y + .13, 4.42), (1.98, .16, .74), 'Plain', DARK, 40, fn=sq(.40))
    # lower shell is an open frame so the hatch is a real hole: four soft slabs around the mouth
    R = 1.24; zc = 1.92; n = 40; out = lambda t: (2.75 * math.copysign(abs(math.cos(t)) ** .34, math.cos(t)), zc + .12 + (1.60 if math.sin(t) < 0 else 1.46) * math.copysign(abs(math.sin(t)) ** .34, math.sin(t)))
    for i in range(n):
        t, u = 2 * PI * i / n, 2 * PI * (i + 1) / n; A, B, C, D = (R * math.cos(t), zc + R * math.sin(t)), (R * math.cos(u), zc + R * math.sin(u)), out(u), out(t)
        L2 = lambda a, b, k: (a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k)
        for k in range(5): a, b, c, d = L2(A, D, k / 5), L2(B, C, k / 5), L2(B, C, (k + 1) / 5), L2(A, D, (k + 1) / 5); yy = lambda k: Y + .02 + .10 * (k / 5) ** 4; m.add([(a[0], yy(k), a[1]), (d[0], yy(k + 1), d[1]), (c[0], yy(k + 1), c[1]), (b[0], yy(k), b[1])], [[0, 1, 2, 3]], [[(p[0] * .4, p[1] * .4) for p in (a, d, c, b)]], 'Tin', fade(SHELL, .3, 3.2))
        m.add([(D[0], Y + .12, D[1]), (D[0], Y + 2.4, D[1]), (C[0], Y + 2.4, C[1]), (C[0], Y + .12, C[1])], [[0, 1, 2, 3]], [[(0, D[1] * .4), (.9, D[1] * .4), (.9, C[1] * .4), (0, C[1] * .4)]], 'Tin', fade(SHELL, .3, 3.2))
        m.add([(A[0], Y, A[1]), (B[0], Y, B[1]), (B[0], Y + 2.3, B[1]), (A[0], Y + 2.3, A[1])], [[0, 1, 2, 3]], [[(i / 10, 0), (i / 10 + .1, 0), (i / 10 + .1, 1), (i / 10, 1)]], 'Rubber', (.12, .05, .18))
    m.lathe((0, Y + 2.3, zc), [(R, 0), (0, .01)], 'Plain', (.04, .015, .08), 40, axis=(0, 1, 0))
    m.tube([(1.93 * math.copysign(abs(math.cos(t)) ** .5, math.cos(t)), Y + .06, 4.42 + .70 * math.copysign(abs(math.sin(t)) ** .5, math.sin(t))) for t in np.linspace(0, 2 * PI, 72)], .085, 'Steel', STEEL, 10, False)
    m.lathe((0, Y + .05, zc), [(1.22, .5), (1.22, -.02), (1.30, -.14), (1.52, -.16), (1.64, -.06), (1.66, .12)], 'Tin', ORANGE, 48, axis=(0, 1, 0))
    for k in range(12): a = k * PI / 6 + PI / 12; bolt(m, (1.46 * math.cos(a), Y - .10, zc + 1.46 * math.sin(a)), (0, -1, 0), .065)
    for q in S:
        m.lathe((q * 2.40, Y + 1.2, 4.4), [(0, 0), (.62, 0), (.66, .10), (.60, .26), (.36, .30), (0, .34)], 'Tin', ORANGE, 28, axis=(q, 0, 0))  # ears
        m.tube([(q * 1.5, Y + 1.2, 5.3), (q * 1.62, Y + 1.2, 5.6), (q * 1.9, Y + 1.2, 5.85)], .06, 'Steel', STEEL, 8); m.ball((q * 1.9, Y + 1.2, 5.92), .15, 'Glow', (.9, .25, .08), 14)
        for k in range(4): m.lathe((q * 2.12, Y - .0, 1.05 + k * .22), [(0, -.05), (.07, -.05), (.07, .05)], 'Glow', [(.1, .7, .6), (1, .6, .15), (.9, .2, .1), (.1, .7, .6)][k], 10, axis=(0, 1, 0))
        m.box((q * 2.28, Y + .02, 2.8), (.50, .14, .62), 'Plain', DARK, .03); [m.box((q * 2.28, Y - .06, 2.58 + k * .11), (.40, .04, .05), 'Steel', STEEL, .01) for k in range(5)]
        x = q * 4.5; m.ball((x, Y + 1.35, 2.35), (1.22, 1.05, 2.35), 'Tin', fade(TEAL2, 0, 4.4, .7), 44, fn=sq(.30)); m.box((x, Y + .26, 1.18), (1.9, .10, 1.50), 'Rack', (1, 1, 1), .03, den=.52); m.box((x, Y + .27, 3.42), (2.0, .08, 1.72), 'Plain', DARK, .05); m.box((x, Y + 1.3, 4.74), (2.1, 1.8, .18), 'Tin', ORANGE, .07)
        x = q * 6.6; m.ball((x, Y + .80, 1.55), (.94, .95, 1.55), 'Tin', fade(SHELL, 0, 3, .7), 40, fn=sq(.30)); m.box((x, Y - .18, 1.6), (1.46, .10, 2.3), 'Rack', (1, 1, 1), .03, den=.62); m.box((x, Y + .8, 3.14), (1.5, 1.5, .14), 'Tin', ORANGE, .05)
        for k in range(3): m.tube([(q * (5.4 + k * .30), Y + .1, .3), (q * (5.1 + k * .22), Y - 1.0 - .2 * k, .08), (q * (6.4 + k * .30), Y - 2.6 + .3 * k, .08), (q * 8.6, Y - 3.4 + k * .30, .12)], .085, 'Rubber', [RUB, ORANGE, AQUA][k], 8)
    m.build()
    for q in S:
        for j in S:
            x = q * 4.5 + j * .48; r = Mesh(f'Reel{"LR"[q > 0]}{"LR"[j > 0]}', (x, Y + .20, 3.42)); r.lathe((x, Y + .22, 3.42), [(0, -.05), (.10, -.05), (.10, -.02), (.42, -.02), (.42, .02)], 'Steel', WHITE, 26, axis=(0, 1, 0)); r.lathe((x, Y + .17, 3.42), [(.16, 0), (.30, 0)], 'Plain', (.20, .08, .06), 24, axis=(0, 1, 0))
            for a in (0, 2 * PI / 3, 4 * PI / 3): r.lathe((x + .235 * math.cos(a), Y + .16, 3.42 + .235 * math.sin(a)), [(0, 0), (.07, 0)], 'Plain', (.95, .62, .20), 12, axis=(0, 1, 0))
            r.build(False)
    for i, q in enumerate(S):  # hatch halves
        g = Mesh(f'Hatch{i}', (0, Y, zc)); pts = [(1.26 * math.sin(q * PI * k / 24), zc + 1.26 * math.cos(q * PI * k / 24)) for k in range(25)]; pts = pts if q < 0 else pts[::-1]
        g.slab(pts, Y - .02, Y + .16, 'Hazard', (1, 1, 1), bev=.04); g.box((q * .16, Y - .07, zc), (.20, .12, 1.7), 'Steel', STEEL, .04); g.build(False)
    for i, (x, z, a) in enumerate(((-1.62, zc, 0), (1.62, zc, PI), (0, 3.54, -PI / 2))):  # latch: pivot sits on the hinge outside the ring
        g = Mesh(f'Latch{i}', (x, Y - .22, z)); g.xf.append(lambda p, a=a, x=x, z=z: (x + p[0] * math.cos(a) - p[2] * math.sin(a), Y - .22 + p[1], z + p[0] * math.sin(a) + p[2] * math.cos(a)))
        g.box((.48, 0, 0), (1.0, .18, .34), 'Tin', RED, .06); g.box((.92, 0, 0), (.22, .26, .48), 'Steel', STEEL, .05); g.lathe((0, .06, 0), [(0, -.22), (.17, -.22), (.21, -.12), (.21, .10), (0, .10)], 'Steel', STEEL, 18, axis=(0, 1, 0))
        g.tube([(.42, -.10, 0), (.42, -.30, .10), (.42, -.34, 0), (.42, -.30, -.10), (.42, -.10, 0)], .035, 'Brass', GOLD, 8, False); g.build(False)
    goo = Mesh('MainGoo'); rnd = random.Random(3)
    for k in range(15):  # fog slime that drips from the mouth and the brow
        a = rnd.uniform(-1.2, 1.2) + (PI / 2 if k % 3 == 0 else -PI / 2); x, z = 1.5 * math.cos(a), zc + 1.5 * math.sin(a); l = min(rnd.uniform(.4, 1.3), z - .1); goo.tube([(x, Y - .02, z + .1), (x * 1.02, Y - .20, z - l * .3), (x * 1.02, Y - .22, z - l * .7), (x * 1.02, Y - .18, z - l)], [.16, .12, .08, .12], 'Goo', VIO, 10)
    for k in range(9): x = -2.2 + k * .55; l = rnd.uniform(.2, .55); goo.tube([(x, Y + .2, 5.30), (x, Y - .02, 5.14), (x, Y - .04, 5.1 - l)], [.20, .16, .07], 'Goo', VIO, 10)
    goo.ball((-1.2, Y + .6, 5.32), (1.3, .7, .16), 'Goo', VIO, 18); goo.ball((1.6, Y + .7, 5.30), (.9, .6, .14), 'Goo', VIO, 16); goo.build(False)


def furniture(rnd):
    m = Mesh('Furniture')
    def bench(x, y, yaw, w):  # front faces -y before turning
        m.xf.append(place((x, y, 0), yaw)); m.box((0, 0, .92), (w, .90, .10), 'Wood', (.80, .50, .28), .03)
        for q in S:
            m.box((q * (w / 2 - .12), 0, .44), (.12, .74, .88), 'Tin', ORANGE, .03); m.box((q * (w / 2 - .62), .05, .62), (.76, .70, .46), 'Tin', SHELL, .04)
            for k in range(2): m.box((q * (w / 2 - .62), -.31, .51 + k * .20), (.66, .03, .16), 'Tin', TEAL2, .02); m.box((q * (w / 2 - .62), -.34, .53 + k * .20), (.20, .04, .03), 'Steel', STEEL, .01)
        m.xf.pop()
    bench(-8.2, 8.6, PI / 2, 2.4); bench(-5.6, .1, PI, 2.6); bench(5.6, .1, PI, 2.8)
    def scope(x, y, z, yaw, c):
        m.xf.append(place((x, y, z), yaw)); m.ball((0, 0, .26), (.36, .26, .26), 'Tin', c, 26, fn=sq(.32)); m.ball((-.10, -.245, .28), (.19, .035, .16), 'Plain', DARK, 20, fn=sq(.5)); m.lathe((-.10, -.282, .28), [(0, 0), (.12, 0)], 'Glow', (.08, .55, .42), 18, axis=(0, -1, 0))
        for k in range(3): m.lathe((.22, -.25, .16 + k * .12), [(0, 0), (.035, 0), (.03, .04), (0, .04)], 'Steel', STEEL, 10, axis=(0, -1, 0))
        m.xf.pop()
    scope(-8.3, 9.3, .97, PI / 2, AQUA); scope(6.3, .05, .97, PI, ORANGE); scope(-6.3, .05, .97, PI, SHELL)
    def head(x, y, z, yaw, c, s=1.0):
        m.xf.append(place((x, y, z), yaw)); m.ball((0, 0, .23 * s), (.30 * s, .24 * s, .22 * s), 'Tin', c, 24, fn=sq(.40)); m.ball((0, -.215 * s, .24 * s), (.22 * s, .04 * s, .14 * s), 'Plain', DARK, 18, fn=sq(.45))
        for q in S: m.lathe((q * .10 * s, -.262 * s, .25 * s), [(0, 0), (.038 * s, 0)], 'Plain', (.30, .34, .42), 10, axis=(0, -1, 0)); m.lathe((q * .30 * s, 0, .24 * s), [(0, 0), (.08 * s, 0), (.06 * s, .06 * s), (0, .06 * s)], 'Steel', STEEL, 12, axis=(q, 0, 0))
        m.tube([(0, 0, .44 * s), (.02, 0, .62 * s)], .014, 'Steel', STEEL, 6); m.ball((.02, 0, .64 * s), .04 * s, 'Shiny', RED, 10); m.xf.pop()
    head(-8.25, 7.9, .97, PI / 2 + .3, AQUA); head(4.7, .0, .97, PI - .3, YEL); head(5.4, .05, .97, PI + .2, (.80, .40, .50), .85)
    for k, (x, y) in enumerate(((-8.2, 8.45), (-8.0, 8.65), (-5.3, .2), (-5.05, .05), (4.35, .2))): m.lathe((x, y, .97), [(0, 0), (.09, 0), (.10, .03), (.10, .16), (.07, .20), (.07, .24), (0, .24)], 'Shiny', [(.10, .42, .46), (.75, .30, .10), (.24, .50, .24)][k % 3], 14)
    for x0 in (-2.75, 2.75):  # shelves of sleeping toy robots either side of the door
        for z in (1.15, 2.95): m.box((x0, -.72, z), (2.1, .46, .07), 'Wood', (.80, .50, .28), .02); [m.box((x0 + q * .9, -.70, z - .12), (.07, .40, .18), 'Steel', STEEL, .01) for q in S]
        for k in range(4): head(x0 - .75 + k * .5, -.70, 1.19, PI + rnd.uniform(-.3, .3), [RED, AQUA, YEL, SHELL][(k + (x0 > 0)) % 4], .72); head(x0 - .75 + k * .5, -.70, 2.99, PI + rnd.uniform(-.3, .3), [SHELL, (.45, .25, .6), ORANGE, GREEN][(k + (x0 > 0)) % 4], .66)
    # entrance door behind the player
    m.box((0, -.88, 1.32), (2.5, .20, 2.64), 'Tin', ORANGE, .10); m.box((0, -.80, 1.24), (1.96, .16, 2.40), 'Steel', (.52, .58, .68), .06); m.box((0, -.70, 1.24), (.05, .04, 2.36), 'Plain', DARK, .01)
    for q in S: m.ball((q * .50, -.71, 1.72), (.30, .03, .36), 'Shiny', (.10, .34, .42), 20, fn=sq(.5)); m.box((q * .14, -.68, 1.1), (.06, .08, .5), 'Brass', GOLD, .02)
    for x, y, z, s, yaw, c in ((-7.6, 2.6, 0, .9, .2, (.82, .56, .34)), (-7.5, 2.5, .9, .62, -.3, (.90, .66, .42)), (7.7, 1.7, 0, .86, .1, (.82, .56, .34)), (7.9, 2.7, 0, .60, .5, (.90, .66, .42)), (-7.9, 14.3, 0, .8, .1, (.82, .56, .34))):
        m.box((x, y, z + s / 2), (s, s, s), 'Kraft', c, .02, rot=(0, 0, yaw)); m.box((x, y, z + s / 2), (s * .18, s * 1.012, s * 1.012), 'Plain', (.96, .80, .52), .004, rot=(0, 0, yaw))
    for x, y, c in ((7.8, 14.6, TEAL2), (7.0, 14.9, ORANGE), (-6.9, 14.9, YEL)):
        m.lathe((x, y, 0), [(0, 0), (.36, 0), (.38, .04), (.36, .08), (.36, .40), (.39, .43), (.36, .46), (.36, .82), (.39, .86), (.36, .92), (0, .90)], 'Tin', c, 22)
    for x, y, s in ((8.1, 3.9, 1.0), (-8.2, 13.4, .9)):  # potted cactus with a bolt for a flower
        wav = lambda p: (p[0] * (1 + .10 * math.cos(8 * math.atan2(p[1], p[0]))), p[1] * (1 + .10 * math.cos(8 * math.atan2(p[1], p[0]))), p[2])
        m.lathe((x, y, 0), [(0, 0), (.26 * s, 0), (.36 * s, .44 * s), (.40 * s, .46 * s), (.40 * s, .54 * s), (0, .50 * s)], 'Tin', ORANGE, 18); m.ball((x, y, .95 * s), (.24 * s, .24 * s, .56 * s), 'Cloth', GREEN, 48, fn=wav)
        m.tube([(x, y - .2 * s, .95 * s), (x, y - .42 * s, 1.0 * s), (x, y - .44 * s, 1.25 * s)], [.10 * s, .11 * s, .09 * s], 'Cloth', GREEN, 10); bolt(m, (x, y, 1.48 * s), r=.11 * s, col=YEL)
    for k, (z, c) in enumerate(((1.0, ORANGE), (1.22, STEEL), (1.44, AQUA))): m.tube([(8.72, 11.2, z), (8.72, 14.4, z), (8.72, 14.55, z + .15), (8.72, 14.55, 2.2)], .07, 'Tin' if c != STEEL else 'Steel', c, 10)
    m.lathe((8.70, 12.6, 1.22), [(0, 0), (.34, 0), (.36, .04), (.34, .10), (.30, .11), (0, .08)], 'Tin', WHITE, 24, axis=(-1, 0, 0)); m.box((8.58, 12.6, 1.30), (.02, .03, .20), 'Plain', RED, .004, rot=(.6, 0, 0)); m.build()
    # big industrial arm that naps in the corner
    b = Mesh('Crane_Base', (-6.4, 13.4, 0)); b.lathe((-6.4, 13.4, 0), [(0, 0), (.62, 0), (.64, .08), (.52, .16), (.46, .5), (.40, .62), (0, .64)], 'Tin', ORANGE, 24); b.ball((-6.4, 13.4, .86), (.40, .36, .40), 'Tin', ORANGE, 22); [b.lathe((-6.4 + q * .34, 13.4, .88), [(0, 0), (.24, 0), (.22, .08), (0, .09)], 'Steel', STEEL, 18, axis=(q, 0, 0)) for q in S]; b.build(False)
    u = Mesh('Crane_Upper', (-6.4, 13.4, .88)); u.tube([(-6.4, 13.4, .88), (-6.4, 13.2, 1.9), (-6.4, 13.1, 2.9)], [.26, .22, .18], 'Tin', YEL, 14); u.ball((-6.4, 13.1, 2.95), (.28, .25, .25), 'Tin', ORANGE, 18); u.tube([(-6.12, 13.35, 1.0), (-6.1, 13.0, 1.9), (-6.14, 13.05, 2.8)], .04, 'Rubber', RUB, 8); u.build(False)
    f = Mesh('Crane_Fore', (-6.4, 13.1, 2.95)); f.tube([(-6.4, 13.1, 2.95), (-6.4, 12.2, 2.75), (-6.4, 11.6, 2.4)], [.19, .15, .12], 'Tin', YEL, 14); f.lathe((-6.4, 11.6, 2.4), [(0, -.02), (.18, 0), (.20, .12), (.12, .18), (0, .18)], 'Steel', STEEL, 16, axis=(0, -.5, -1))
    for q in S: f.tube([(-6.4 + q * .10, 11.56, 2.26), (-6.4 + q * .26, 11.46, 2.10), (-6.4 + q * .20, 11.38, 1.86)], [.05, .06, .03], 'Steel', STEEL, 8)
    f.build(False)
    # pedestal the recycler spits fresh batteries onto
    p = Mesh('Pad', (6.9, 10.2, 0)); p.lathe((6.9, 10.2, 0), [(0, 0), (.64, 0), (.66, .06), (.50, .14), (.42, .20), (.40, .62), (.50, .74), (.54, .80), (.54, .88), (.46, .90), (0, .84)], 'Tin', SHELL, 28); p.tube(loop(.43, .42, 24, x=6.9, y=10.2), .05, 'Tin', ORANGE, 8, False); p.lathe((6.9, 10.2, .86), [(0, 0), (.22, .01), (.26, .05), (.24, .07)], 'Brass', COPPER, 18)
    p.tube([(7.3, 10.2, .35), (7.9, 10.0, .35), (8.0, 9.0, .35), (7.9, 8.0, .35)], .13, 'Rubber', AQUA, 10); p.build()
    r = Mesh('PadRing', (6.9, 10.2, .9)); r.tube(loop(.48, .905, 30, x=6.9, y=10.2), .030, 'Glow', (1, 1, 1), 6, False); r.build(False)


if __name__ == '__main__': room(); print('LAB DONE')
