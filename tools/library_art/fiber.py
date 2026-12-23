# Fibre network for level 09: lanes, server hall, phase tunnel, obstacles and the surfboard. The city is in fiber_city.py, the firewall core in fiber_foe.py.
# blender -b -P fiber.py      writes Fiber.fbx into the current folder
# Every part is a template built around its own origin; the level copies and places them while the player rides.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
S = (-1, 1)
NAVY = (.035, .05, .13); DEEP = (.07, .11, .26); CYAN = (.12, .80, 1.0); ORANGE = (1.0, .40, .07); WHITE = (.92, .93, .96); STEEL = (.55, .60, .70)
DARK = (.03, .035, .07); VIO = (.34, .10, .58); YEL = (1, .74, .14); RED = (.85, .10, .08); GOLD2 = (1, .66, .16); BLUE = (.10, .40, .85); MILK = (.78, .88, .96)


def quad(m, a, b, c, d, mat, col, uv=((0, 0), (1, 0), (1, 1), (0, 1))): m.add([a, b, c, d], [[0, 1, 2, 3]], [list(uv)], mat, col)


def cube(m, c, s, mat, col=(1, 1, 1)):
    """box whose six faces each show the whole texture upright"""
    x, y, z = c; h = s / 2
    quad(m, (x - h, y - h, z - h), (x + h, y - h, z - h), (x + h, y - h, z + h), (x - h, y - h, z + h), mat, col)
    quad(m, (x + h, y + h, z - h), (x - h, y + h, z - h), (x - h, y + h, z + h), (x + h, y + h, z + h), mat, col)
    quad(m, (x - h, y + h, z - h), (x - h, y - h, z - h), (x - h, y - h, z + h), (x - h, y + h, z + h), mat, col)
    quad(m, (x + h, y - h, z - h), (x + h, y + h, z - h), (x + h, y + h, z + h), (x + h, y - h, z + h), mat, col)
    quad(m, (x - h, y - h, z + h), (x + h, y - h, z + h), (x + h, y + h, z + h), (x - h, y + h, z + h), mat, col)
    quad(m, (x - h, y + h, z - h), (x + h, y + h, z - h), (x + h, y - h, z - h), (x - h, y - h, z - h), mat, col)


def ring(r, z=0, n=36, y=0, rz=None): return [(r * math.cos(t), y, z + (rz or r) * math.sin(t)) for t in np.linspace(0, 2 * PI, n + 1)]


def run(m, prof, mat, col, L=8.0, n=4, den=.5, y0=0.0):
    """a cross-section pulled along the lane in n steps, so the level can bend it round a curve. prof: closed loop of (x, z)"""
    k = len(prof); v = []; f = []; uv = []; per = [0]
    for i in range(k): per.append(per[-1] + math.dist(prof[i], prof[(i + 1) % k]))
    for i in range(k):  # own corners for every side keep the edges crisp
        a, b = prof[i], prof[(i + 1) % k]
        for j in range(n + 1): y = y0 + L * j / n; v += [(a[0], y, a[1]), (b[0], y, b[1])]
        o = i * 2 * (n + 1)
        for j in range(n): q = [o + 2 * j, o + 2 * j + 1, o + 2 * j + 3, o + 2 * j + 2]; f.append(q[::-1]); uv.append([(per[i + (t % 2)] * den, v[t][1] * den) for t in q[::-1]])
    m.add(v, f, uv, mat, col)


def bar(x0, x1, z0, z1): return [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]


# ---------------------------------------------------------------- the three fibre lanes, 8 m per piece, top of the glass at z = 0. every long part has four steps so it can bend
def rail():
    m = Mesh('Rail')
    m.grid((-1.0, 0, 0), (2.0, 0, 0), (0, 8, 0), 2, 4, 'FiberGlass', (1, 1, 1), (1, 2))
    run(m, [(-1.0, -.02), (-.72, -.40), (.72, -.40), (1.0, -.02)], 'Steel', DEEP)
    for q in S:
        run(m, [(q * 1.04 + .10 * math.cos(a), -.03 + .10 * math.sin(a)) for a in np.linspace(0, 2 * PI, 9)[:-1]], 'Rubber', NAVY)
        run(m, bar(q * 1.04 - .025, q * 1.04 + .025, .055, .085), 'Glow', (.55, .85, 1.0))
    m.build(False)
    g = Mesh('RailGlow'); g.grid((-.36, 0, .015), (.72, 0, 0), (0, 8, 0), 1, 4, 'Glow', WHITE); g.build(False)
    c = Mesh('GapCap')  # sits on the cut end of a rail, half of it over the hole
    c.box((0, 0, -.13), (2.24, .40, .40), 'Hazard', (1, 1, 1), .06)
    for q in S: c.ball((q * .78, 0, .1), (.10, .10, .08), 'Glow', RED, 10)
    c.box((0, 0, -.42), (.9, .4, .3), 'Steel', STEEL, .04); c.build(False)
    s = Mesh('Spine')  # the truss under all three lanes
    run(s, bar(-.5, .5, -1.75, -1.25), 'Tin', NAVY); run(s, bar(-.54, .54, -1.55, -1.45), 'Glow', (.30, .60, 1.0))
    for q in S: run(s, bar(q * 2.5 - .12, q * 2.5 + .12, -.72, -.44), 'Steel', (.36, .42, .56))
    for y in (1, 5):
        s.box((0, y, -.60), (6.3, .34, .30), 'Tin', DEEP, .06)
        for q in S: s.tube([(q * 2.7, y, -.72), (q * .45, y, -1.4)], .10, 'Steel', STEEL, 8); s.ball((q * 3.22, y, -.60), (.10, .16, .12), 'Glow', ORANGE if q > 0 else CYAN, 8)
    s.build(False)
    p = Mesh('Post')  # low lamps beside the lanes: they whip past and make the speed visible
    for q in S:
        p.box((q * 4.35, 0, -.55), (2.3, .22, .16), 'Steel', (.36, .42, .56), .04)
        p.lathe((q * 5.35, 0, -.6), [(.20, 0), (.16, .25), (.10, .5), (.10, 1.15), (.17, 1.25), (0, 1.3)], 'Tin', WHITE, 10)
        p.box((q * 5.35, 0, .36), (.24, .24, .52), 'Glow', WHITE, .05)
    p.build(False)
    b = Mesh('Rib')  # a slim arch over the lanes
    pts = [(6.6 * math.cos(a), 0, -.6 + 7.6 * math.sin(a)) for a in np.linspace(0, PI, 15)]
    for a, c_ in zip(pts, pts[1:]):
        mid = [(a[k] + c_[k]) / 2 for k in range(3)]; ln = math.dist(a, c_); ang = math.atan2(c_[2] - a[2], c_[0] - a[0]); b.box(tuple(mid), (ln + .12, .5, .34), 'Tin', DEEP, .06, rot=(0, -ang, 0))
        b.box((mid[0] * .965, 0, -.6 + (mid[2] + .6) * .965), (ln * .72, .2, .07), 'Glow', WHITE, .02, rot=(0, -ang, 0))
    for q in S: b.box((q * 5.2, 0, -.62), (3.4, .4, .28), 'Tin', DEEP, .06)
    b.build(False)
    k = Mesh('Column')  # legs down to the floor, 1 m high, the level stretches it
    k.lathe((0, 0, 0), [(.9, 0), (.9, 1)], 'NetRack', (.10, .13, .24), 12); k.build(False)
    h = Mesh('ColumnHead'); h.lathe((0, 0, 0), [(.92, -3), (1.25, -2.4), (1.25, -1.9), (2.0, -.3), (2.1, 0), (0, 0)], 'Tin', DEEP, 16); h.lathe((0, 0, -2.15), [(1.27, -.1), (1.3, 0), (1.27, .1)], 'Glow', ORANGE, 16); h.build(False)


# ---------------------------------------------------------------- the server hall where the ride starts, 16 m per module
def hall():
    m = Mesh('Hall'); F = -.55
    m.grid((-7.6, 0, F), (15.2, 0, 0), (0, 16, 0), 8, 8, 'DataFloor', (1, 1, 1), (7.6, 8))
    for q in S:
        for k in range(16):
            y = k + .5; m.box((q * 4.95, y, F + 1.45), (1.3, .96, 2.9), 'Tin', DARK, .05)
            o = (q * 4.29, y - .45, F + .05) if q < 0 else (q * 4.29, y + .45, F + .05)
            m.grid(o, (0, .9 if q < 0 else -.9, 0), (0, 0, 2.8), 1, 1, 'Server', (1, 1, 1))
        m.box((q * 4.6, 8, 2.62), (1.4, 16, .14), 'Steel', (.32, .36, .46), .03)
        for c, col in enumerate((ORANGE, BLUE, YEL, WHITE)): m.tube([(q * (4.2 + c * .22), y, 2.78 + .05 * math.sin(y * .8 + c)) for y in np.linspace(0, 16, 9)], .09, 'Cable', col, 8, False)
        m.grid((q * 7.6, 0, F), (0, 16, 0), (0, 0, 6.2), 4, 3, 'Panel', DEEP, (4, 1.5))
        m.box((q * 5.9, 8, F + 3.2), (.2, 16, .12), 'Glow', CYAN if q < 0 else ORANGE, .03)
    m.grid((-7.6, 0, 5.6), (15.2, 0, 0), (0, 16, 0), 4, 4, 'Panel', NAVY, (4, 4))
    for x in (-2.0, 2.0): m.box((x, 8, 5.52), (.34, 15.6, .07), 'Glow', (.80, .90, 1.0), .03)
    for y in (0, 8): m.box((0, y + .2, 5.35), (15.2, .35, .45), 'Tin', DEEP, .06)
    for y in (4, 12):
        m.box((0, y, 4.55), (9.4, .55, .12), 'Steel', (.32, .36, .46), .03)
        for c, col in enumerate((ORANGE, BLUE, WHITE)): m.tube([(-4.6, y - .1 + c * .1, 4.66), (0, y - .1 + c * .1, 4.40 - .08 * c), (4.6, y - .1 + c * .1, 4.66)], .07, 'Cable', col, 8, False)
    m.build(False)


def hall_end():
    m = Mesh('HallEnd'); F = -.55
    m.grid((-7.6, 0, F), (15.2, 0, 0), (0, 0, 6.2), 4, 3, 'Panel', DEEP, (4, 1.5))
    m.lathe((0, -.05, 3.2), [(0, 0), (1.9, 0), (2.1, .12), (2.1, .2), (0, .2)], 'Tin', NAVY, 40, axis=(0, 1, 0))
    m.tube([(2.2 * math.cos(t), .1, 3.2 + 2.2 * math.sin(t)) for t in np.linspace(0, 2 * PI, 49)], .12, 'Glow', CYAN, 8, False)
    for q in S: m.box((q * 2.5, .25, F + .2), (.9, .5, .4), 'Hazard', (1, 1, 1), .05)
    m.build(False)
    p = Mesh('Pad')
    p.lathe((0, 0, -.06), [(0, 0), (1.25, 0), (1.32, .04), (1.25, .08), (0, .08)], 'Hazard', (1, 1, 1), 32)
    p.tube([(1.20 * math.cos(t), 1.20 * math.sin(t), .03) for t in np.linspace(0, 2 * PI, 41)], .05, 'Glow', CYAN, 8, False)
    for q in S: p.box((q * .52, -.55, .05), (.18, .5, .14), 'Steel', STEEL, .04); p.box((q * .52, .55, .05), (.18, .5, .14), 'Steel', STEEL, .04)
    p.build(False)


def door():
    """the port at the end of the hall, its two halves slide apart"""
    m = Mesh('Door_Frame'); F = -.55; H = 4.9
    m.box((-6.05, 0, (F + 5.6) / 2), (3.1, .8, 6.15), 'Panel', DEEP, .08); m.box((6.05, 0, (F + 5.6) / 2), (3.1, .8, 6.15), 'Panel', DEEP, .08); m.box((0, 0, (H + 5.6) / 2), (15.2, .8, .7), 'Panel', DEEP, .08)
    for q in S: m.box((q * 4.65, -.1, (F + H) / 2), (.5, 1.0, H - F + .3), 'Tin', ORANGE, .1)
    m.box((0, -.1, H + .1), (9.8, 1.0, .5), 'Tin', ORANGE, .1)
    for k in range(5): m.ball((-2.4 + k * 1.2, -.62, H + .1), (.2, .08, .2), 'Glow', YEL, 10)
    m.build(False)
    for i, q in enumerate(S):
        d = Mesh('Door_' + 'LR'[i])
        d.box((q * 2.2, .1, (F + H) / 2), (4.4, .36, H - F), 'Tin', WHITE, .06)
        d.box((q * .22, -.1, (F + H) / 2), (.44, .1, H - F - .1), 'Hazard', (1, 1, 1), .02)
        d.lathe((q * 2.1, -.09, 2.6), [(0, 0), (.9, 0), (1.0, .05), (.9, .1)], 'Tin', DEEP, 24, axis=(0, -1, 0))
        d.lathe((q * 2.1, -.15, 2.6), [(0, 0), (.6, 0)], 'Glow', CYAN, 20, axis=(0, -1, 0))
        d.build(False)


# ---------------------------------------------------------------- the phase tunnel: a hexagonal glass tube
def hexpts(R, cz=1.8): return [(R * math.cos(i * PI / 3), cz + R * math.sin(i * PI / 3)) for i in range(7)]


def tunnel():
    m = Mesh('HexRing'); g = Mesh('HexGlow'); V = hexpts(6.6)
    for i in range(6):
        a, b = V[i], V[i + 1]; c = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2); ln = math.dist(a, b); ang = math.atan2(b[1] - a[1], b[0] - a[0])
        m.box((c[0], 0, c[1]), (ln + .5, .8, .6), 'Tin', WHITE if i % 2 else DEEP, .15, rot=(0, -ang, 0))
        n = (-(b[1] - a[1]) / ln, (b[0] - a[0]) / ln)  # points into the tube
        g.box((c[0] + n[0] * .34, 0, c[1] + n[1] * .34), (ln - .6, .26, .07), 'Glow', WHITE, .02, rot=(0, -ang, 0))
        m.ball((a[0], 0, a[1]), .5, 'Steel', STEEL, 12)
    m.build(False); g.build(False)
    s = Mesh('HexShell'); V = hexpts(7.0)
    for i in range(6):
        a, b = V[i], V[i + 1]
        s.grid((a[0], 0, a[1]), (b[0] - a[0], 0, b[1] - a[1]), (0, 12, 0), 2, 6, 'HexPanel', (1, 1, 1), (2, 3))
        s.tube([(a[0], y, a[1]) for y in np.linspace(0, 12, 7)], .16, 'Steel', STEEL, 6, False)
    s.build(False)
    w = Mesh('HexMouth'); I = hexpts(7.0); O = hexpts(7.9)
    for i in range(6):
        a, b = O[i], O[i + 1]; c = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2); ln = math.dist(a, b); ang = math.atan2(b[1] - a[1], b[0] - a[0])
        w.box((c[0], 0, c[1]), (ln + .9, 2.0, 1.4), 'Hazard', (1, 1, 1), .25, rot=(0, -ang, 0))
        A, B = I[i], I[i + 1]
        P = lambda t, R: (R * math.cos(t), 1.8 + R * math.sin(t))
        t0, t1 = i * PI / 3, (i + 1) * PI / 3
        Ao, Bo = P(t0, 60), P(t1, 60)
        pts = [(A[0], .6, A[1]), (B[0], .6, B[1]), (Bo[0], .6, Bo[1]), (Ao[0], .6, Ao[1])]; quad(w, *pts, 'HexPanel', DEEP, [(p[0] / 6, p[2] / 6) for p in pts])
        w.ball((a[0], -1.0, a[1]), (.45, .2, .45), 'Glow', YEL, 10)
    w.build(False)


def vortex():
    """giant segmented ring in the overclock zone, spun by the level"""
    m = Mesh('Vortex'); g = Mesh('VortexGlow'); R = 13
    for k in range(16):
        a = k * PI / 8; c, s_ = math.cos(a), math.sin(a)
        m.box((R * c, 0, R * s_), (1.4, 1.6, 4.4), 'Tin', DEEP if k % 2 else NAVY, .3, rot=(0, -a, 0))
        g.box(((R - .78) * c, 0, (R - .78) * s_), (.12, 1.0, 3.4), 'Glow', WHITE, .03, rot=(0, -a, 0))
        m.ball(((R + .9) * c, 0, (R + .9) * s_), .55, 'Steel', STEEL, 10)
    m.build(False); g.build(False)


# ---------------------------------------------------------------- things in the lanes
def obstacles():
    c = Mesh('Crate'); s = .70
    cube(c, (0, 0, s / 2), s, 'Crate')
    for a in range(3):
        for u in S:
            for v in S:
                p = [0, 0, s / 2]; o = [k for k in range(3) if k != a]; p[o[0]] += u * s / 2; p[o[1]] += v * s / 2; sz = [.07, .07, .07]; sz[a] = s + .04
                c.box(tuple(p), tuple(sz), 'Tin', (.20, .08, .34), .02)
    c.ball((.06, -.05, s), (.28, .24, .08), 'Goo', VIO, 14); c.build(False)
    f = Mesh('Firewall')
    f.box((0, 0, 1.25), (2.2, .8, 2.5), 'Brick', (1, 1, 1), .06, den=.8); f.box((0, 0, 2.58), (2.4, .95, .22), 'Tin', DEEP, .06)
    for q in S:
        f.ball((q * .46, -.40, 1.66), (.27, .07, .31), 'Shiny', (.97, .96, .90), 16); f.ball((q * .42, -.46, 1.60), (.12, .04, .15), 'Plain', DARK, 12); f.ball((q * .38, -.495, 1.66), (.04, .01, .04), 'Glow', WHITE, 6)
        f.box((q * .46, -.47, 2.03), (.58, .09, .13), 'Plain', DARK, .03, rot=(0, q * .38, 0))
    f.box((0, -.43, 1.02), (.86, .07, .22), 'Plain', DARK, .08)
    for k in range(4): f.box((-.27 + k * .18, -.47, 1.10), (.10, .03, .07), 'Plain', (.97, .96, .90), .01)
    for k, (x, h, col) in enumerate(((-.62, .55, YEL), (0, .85, ORANGE), (.62, .6, YEL))): f.lathe((x, 0, 2.66), [(0, 0), (.30, .14), (.22, h * .55), (0, h)], 'Glow', col, 12)
    for x, l in ((-.8, .7), (.3, 1.1), (.75, .5)): f.tube([(x, -.38, 2.5), (x, -.43, 2.5 - l * .5), (x, -.42, 2.5 - l)], [.11, .07, .1], 'Goo', VIO, 8)
    f.build(False)
    g = Mesh('Gate_Frame'); h = Mesh('Gate_Glow')
    for q in S:
        g.box((q * 4.55, 0, 2.3), (.7, .8, 4.6), 'Tin', WHITE, .12); g.box((q * 4.55, 0, .2), (1.1, 1.2, .4), 'Steel', STEEL, .06)
        h.box((q * 4.17, 0, 2.25), (.1, .3, 4.1), 'Glow', WHITE, .02); h.ball((q * 4.55, 0, 5.35), .24, 'Glow', WHITE, 12)
    g.box((0, 0, 4.85), (9.9, .9, .7), 'Tin', DEEP, .14)
    for i in range(7): g.lathe((-3.6 + i * 1.2, 0, 4.5), [(0, 0), (.16, 0), (.16, -.1), (.1, -.18), (0, -.18)], 'Steel', STEEL, 10); h.ball((-3.6 + i * 1.2, 0, 4.30), .07, 'Glow', WHITE, 8)
    h.box((0, 0, 4.49), (8.2, .3, .07), 'Glow', WHITE, .02)
    g.build(False); h.build(False)
    n = Mesh('Pane_Frame'); w = Mesh('Pane_Glow')  # one lane wide phase gate
    for q in S: n.box((q * 1.08, 0, 1.7), (.20, .5, 3.4), 'Tin', WHITE, .06); w.box((q * .95, 0, 1.7), (.07, .34, 3.1), 'Glow', WHITE, .02)
    n.box((0, 0, 3.5), (2.5, .6, .34), 'Tin', DEEP, .08); w.box((0, 0, 3.30), (1.9, .34, .07), 'Glow', WHITE, .02); w.ball((0, 0, 3.86), (.24, .24, .24), 'Glow', WHITE, 12); n.build(False); w.build(False)
    v = Mesh('Sled')  # what carries a packet across the lanes
    v.box((0, 0, .02), (2.3, .95, .14), 'Tin', (.92, .16, .50), .05); v.box((0, 0, -.06), (2.0, .7, .06), 'Glow', (1, .25, .75), .02)
    for q in S: v.lathe((q * 1.12, 0, .10), [(0, 0), (.26, 0), (.20, .16), (0, .34)], 'Tin', WHITE, 14, axis=(q, 0, 0)); v.ball((q * 1.0, -.40, .16), .08, 'Glow', YEL, 8)
    v.build(False)
    d = Mesh('Pad_Base')  # launch plate over one lane
    d.box((0, 1.6, .03), (2.1, 4.2, .10), 'Tin', NAVY, .03)
    for q in S: d.box((q * 1.06, 1.6, .16), (.16, 4.3, .34), 'Tin', WHITE, .05); d.box((q * 1.06, 1.6, .35), (.09, 4.0, .05), 'Glow', WHITE, .01)
    d.build(False)
    x = Mesh('Shock')  # one lane of the shock wave: a row of purple teeth
    for k in range(5): h = (.62, .74, .56, .70, .60)[k]; x.lathe((-1.0 + k * .5, 0, -.05), [(.30, 0), (.24, h * .45), (.10, h * .85), (0, h)], 'Glow', (.72, .16, 1.0), 8); x.lathe((-.75 + k * .4, .30, -.05), [(.24, 0), (.18, h * .4), (0, h * .75)], 'Tin', (.20, .06, .36), 8)
    x.box((0, .1, .02), (2.4, .8, .14), 'Tin', (.20, .06, .36), .05); x.build(False)
    r = Mesh('Hoop'); r.tube(ring(1.0, 0, 40), .13, 'Brass', GOLD2, 10, False)
    for k in range(8): a = k * PI / 4; r.ball((1.0 * math.cos(a), -.1, 1.0 * math.sin(a)), .1, 'Glow', YEL, 8)
    r.build(False)
    b = Mesh('Bit'); b.ball((0, 0, 0), (.18, .18, .26), 'Shiny', CYAN, 6); b.build(False)


# ---------------------------------------------------------------- the surfboard and goggles worn by the bear from 04/05
def board():
    def shape(p):
        x, y, z = p; w = 1 - .45 * max(0, y) ** 2 - .15 * max(0, -y) ** 3
        return (x * w, y, z * (.55 + .45 * (1 - abs(y))) + 1.9 * max(0, y) ** 4 + .5 * max(0, -y) ** 4)
    def edge(t):
        x, y, z = shape((math.cos(t), math.sin(t), 0)); return (x * .34, y * .90, .10 + z * .06)
    b = Mesh('Surf_Board')
    b.ball((0, 0, .10), (.34, .90, .06), 'Shiny', WHITE, 32, fn=shape)
    for q in S: b.box((q * .13, 0, .163), (.05, .8, .012), 'Plain', NAVY, .004)
    b.ball((0, .06, .158), (.26, .40, .012), 'Rubber', NAVY, 18)
    for x in (-.16, 0, .16): b.box((x, -.66, .02), (.025, .22, .15), 'Tin', DEEP, .01, rot=(.35, 0, 0))
    b.lathe((0, -.86, .10), [(0, 0), (.09, 0), (.11, .06), (.10, .14), (.075, .17)], 'Steel', STEEL, 14, axis=(0, -1, 0))
    b.build(False)
    g = Mesh('Surf_Glow')
    g.tube([edge(t) for t in np.linspace(0, 2 * PI, 49)], .024, 'Glow', WHITE, 6, False)
    g.lathe((0, -1.03, .10), [(0, 0), (.08, 0)], 'Glow', WHITE, 14, axis=(0, -1, 0)); g.box((0, 0, .04), (.16, 1.1, .012), 'Glow', WHITE, .004)
    g.build(False)
    k = Mesh('Surf_Goggles'); n = Mesh('Surf_Lens')
    for q in S:
        c = Vector((q * .17, .535, 1.875)); ax = Vector((q * .18, .9, .4)).normalized()
        k.lathe(tuple(c), [(.085, -.03), (.125, -.02), (.13, .03), (.10, .05), (.085, .02)], 'Steel', STEEL, 18, axis=tuple(ax))
        n.ball(tuple(c + ax * .02), (.092, .092, .092), 'Shiny', WHITE, 16, rot=None, fn=lambda p, ax=ax: tuple(Vector(p) - ax * Vector(p).dot(ax) * .62))
        k.box((q * .44, .30, 1.82), (.08, .16, .1), 'Steel', STEEL, .02)
    k.tube([(-.06, .58, 1.87), (0, .60, 1.885), (.06, .58, 1.87)], .028, 'Steel', STEEL, 6)
    k.build(False); n.build(False)


rail(); hall(); hall_end(); door(); tunnel(); vortex(); obstacles(); board()
finish('Fiber')
