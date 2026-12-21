# Fiber network for level 09: rails, scenery, obstacles, the firewall core and the surfboard.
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


# ---------------------------------------------------------------- the three fibre lanes, 8 m per piece, top of the glass at z = 0
def rail():
    m = Mesh('Rail')
    m.grid((-1.0, 0, 0), (2.0, 0, 0), (0, 8, 0), 4, 8, 'FiberGlass', (1, 1, 1), (1, 2))
    m.box((0, 4, -.16), (2.0, 8.0, .30), 'Steel', DEEP, .05)
    for q in S:
        m.tube([(q * 1.04, y, -.05) for y in np.linspace(0, 8, 9)], .10, 'Rubber', NAVY, 10)
        for k in range(4): m.ball((q * 1.135, 1 + 2 * k, -.05), (.03, .10, .05), 'Glow', CYAN if q < 0 else ORANGE, 8)
    m.box((0, 4, -.55), (.7, 8, .5), 'Steel', STEEL, .06)
    for k in range(4): m.box((0, 1 + 2 * k, -.36), (1.7, .16, .16), 'Steel', (.40, .45, .56), .03)
    m.build(False)
    g = Mesh('RailGlow'); g.grid((-.36, 0, .015), (.72, 0, 0), (0, 8, 0), 1, 8, 'Glow', WHITE); g.build(False)
    c = Mesh('GapCap')  # sits on the cut end of a rail, half of it over the hole
    c.box((0, 0, -.13), (2.24, .40, .40), 'Hazard', (1, 1, 1), .06)
    for q in S: c.ball((q * .78, 0, .1), (.10, .10, .08), 'Glow', RED, 10)
    c.box((0, 0, -.42), (.9, .4, .3), 'Steel', STEEL, .04); c.build(False)


def pylon():
    m = Mesh('Pylon')
    m.box((0, 0, -.95), (9.8, .9, .6), 'Tin', DEEP, .12); m.box((0, 0, -.62), (9.2, .7, .08), 'Steel', STEEL, .02)
    for x in (-2.5, 0, 2.5): m.box((x, 0, -.6), (1.1, .6, .22), 'Steel', (.40, .45, .55), .04)
    for q in S:
        m.lathe((q * 4.9, 0, -.95), [(0, -.34), (.36, -.32), (.38, 0), (.36, .32), (0, .34)], 'Tin', ORANGE, 14, axis=(q, 0, 0)); m.ball((q * 5.3, 0, -.95), .15, 'Glow', ORANGE, 10)
        m.tube([(q * .6, 0, -4.0), (q * 2.6, 0, -2.0), (q * 4.2, 0, -1.25)], .16, 'Tin', WHITE, 10)
    m.lathe((0, 0, -22), [(1.6, 0), (1.6, .5), (1.2, .8), (.75, 1.2), (.7, 19.6), (.95, 20.2), (1.1, 20.6), (.9, 21.1), (0, 21.1)], 'Tin', WHITE, 20)
    for z in (-16, -11, -6): m.lathe((0, 0, z), [(.74, -.18), (.86, -.12), (.86, .12), (.74, .18)], 'Hazard', (1, 1, 1), 20)
    m.build(False)


def cables():
    """32 m of the cable sea far below the lanes, repeats seamlessly"""
    m = Mesh('Cables'); rnd = random.Random(9)
    pal = [ORANGE, BLUE, YEL, WHITE, (.15, .60, .35), (.65, .25, .75), (.95, .30, .45), (.20, .75, .85), BLUE, ORANGE]
    for i in range(44):
        x0 = rnd.uniform(-38, 38); r = rnd.uniform(.4, 1.6); z0 = -15.5 + rnd.uniform(-1.0, 2.2) + r
        if abs(x0) < 6: z0 -= 1.5
        a1, a2 = rnd.uniform(.3, 1.6), rnd.uniform(.1, .7); p1, p2 = rnd.random() * 6, rnd.random() * 6; k = rnd.choice((1, 2))
        P = lambda y: (x0 + a1 * math.sin(2 * PI * y / 32 * k + p1), y, z0 + a2 * math.sin(2 * PI * y / 32 * k + p2))
        m.tube([P(y) for y in np.linspace(0, 32, 21)], r, 'Cable', rnd.choice(pal), 12, False)
        if r > .9:
            for y in (8, 24): m.lathe(P(y), [(r * 1.02, -.18), (r * 1.10, -.13), (r * 1.10, .13), (r * 1.02, .18)], 'Rubber', DARK, 14, axis=(0, 1, 0))
    for i in range(10):  # glass fibres that glow down in the dark
        x0 = rnd.uniform(-30, 30); z0 = -12.6 + rnd.uniform(-.6, .8); p1 = rnd.random() * 6
        m.tube([(x0 + .8 * math.sin(2 * PI * y / 32 + p1), y, z0 + .3 * math.sin(2 * PI * y / 16 + p1)) for y in np.linspace(0, 32, 17)], .09, 'Glow', CYAN if i % 2 else ORANGE, 6, False)
    m.build(False)


# ---------------------------------------------------------------- buildings beside the lanes, standing in the cable sea
def tower_a():
    m = Mesh('TowerA'); z = -16; w = 7.0
    for k in range(9):
        h = 3.6; m.box((0, 0, z + h / 2), (w, w, h - .25), 'Server', (1, 1, 1), .1, den=.26); m.box((0, 0, z + h - .1), (w + .5, w + .5, .3), 'Tin', DEEP, .1)
        for q in S:
            for j in S: m.box((q * (w / 2 + .02), j * (w / 2 + .02), z + h / 2), (.14, .14, h - .5), 'Glow', CYAN if k % 3 else ORANGE, .03)
        z += h
        if k in (3, 6): w -= 1.4
    m.box((0, 0, z + .8), (w - 1, w - 1, 1.6), 'Tin', WHITE, .3); m.tube([(0, 0, z + 1.6), (0, 0, z + 7)], .12, 'Steel', STEEL, 8); m.ball((0, 0, z + 7.2), .38, 'Glow', RED, 12)
    m.lathe((1.2, -1.2, z + 2.0), [(0, 0), (.9, .22), (1.0, .34), (.95, .38)], 'Tin', WHITE, 18, axis=(.3, -1, .6)); m.tube([(1.2, -1.2, z + 1.6), (1.4, -1.5, z + 2.3)], .06, 'Steel', STEEL, 6)
    m.build(False)


def tower_b():
    m = Mesh('TowerB')
    m.grid((0, 0, 0), (1, 0, 0), (0, 0, 1), 28, 7, 'Server', (1, 1, 1), (7, 7), fn=lambda p, u, v: (4.4 * math.cos(2 * PI * u), 4.4 * math.sin(2 * PI * u), -16 + 28 * v))
    m.lathe((0, 0, 12), [(4.4, 0), (4.0, 1), (3.0, 2.4), (1.2, 3), (0, 3.1)], 'Tin', WHITE, 28)
    for k in range(7): m.lathe((0, 0, -14 + k * 4), [(4.35, -.25), (4.75, -.2), (4.75, .2), (4.35, .25)], 'Tin', DEEP, 28)
    for z in (-6, 4, 10): m.tube([(4.52 * math.cos(t), 4.52 * math.sin(t), z) for t in np.linspace(0, 2 * PI, 41)], .1, 'Glow', ORANGE, 6, False)
    m.lathe((0, 0, 15.0), [(0, 0), (1.5, .02), (1.5, .5), (0, .55)], 'Glow', CYAN, 20)
    m.build(False)


def plug():
    """a network plug the size of a house"""
    m = Mesh('Plug'); C = (.10, .42, .85)
    m.tube([(0, 0, -16), (.3, 0, -8), (0, 0, 2.2)], 1.3, 'Cable', C, 16)
    m.lathe((0, 0, 1.6), [(1.32, 0), (1.95, .6), (1.95, 2.0), (1.6, 2.6), (0, 2.6)], 'Rubber', C, 20)
    for k in range(5): m.lathe((0, 0, 2.0 + k * .38), [(1.96, -.06), (2.04, -.04), (2.04, .04), (1.96, .06)], 'Rubber', tuple(q * .7 for q in C), 20)
    m.box((0, 0, 6.8), (5.8, 3.9, 6.2), 'Tin', MILK, .55)
    m.box((0, 0, 6.8), (5.0, 3.0, 5.9), 'Plain', (.30, .42, .55), .3)
    for i in range(8): m.box((-1.75 + i * .5, -1.0, 9.92), (.26, 1.3, .22), 'Brass', GOLD, .04); m.tube([(-1.75 + i * .5, -1.0, 9.8), (-1.75 + i * .5, -.4, 4.2)], .05, 'Cable', [ORANGE, WHITE, (.15, .6, .35), WHITE, BLUE, WHITE, (.55, .32, .12), WHITE][i], 6)
    m.box((0, 2.05, 7.4), (2.4, .55, 4.2), 'Tin', MILK, .25, rot=(-.22, 0, 0)); m.ball((0, -1.99, 6.4), (1.0, .05, 1.0), 'Glow', CYAN, 16)
    m.build(False)


def mast():
    m = Mesh('Mast')
    for q in S:
        for j in S: m.tube([(q * 1.7, j * 1.7, -16), (q * .35, j * .35, 19)], .15, 'Steel', STEEL, 8)
    for k, z in enumerate(np.arange(-14, 18, 3.2)):
        w = 1.7 + (.35 - 1.7) * (z + 16) / 35
        for a, b in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))): m.tube([(a[0] * w, a[1] * w, z), (b[0] * w, b[1] * w, z + 1.6)], .07, 'Steel', STEEL, 6)
        m.box((0, 0, z), (2 * w + .2, .14, .14), 'Tin', ORANGE if k % 2 else WHITE, .03)
    for i, r in enumerate((1.3, 2.4, 3.5)): m.tube([(r * math.cos(t), -.6, 20 + r * math.sin(t)) for t in np.linspace(PI * .22, PI * .78, 14)], .22, 'Glow', CYAN, 10)
    m.ball((0, -.6, 20.0), .36, 'Glow', CYAN, 12); m.ball((0, 0, 19.4), .5, 'Tin', WHITE, 14)
    m.build(False)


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
        s.tube([(a[0], 0, a[1]), (a[0], 12, a[1])], .16, 'Steel', STEEL, 8)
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


# ---------------------------------------------------------------- the purple firewall core waiting at the end
def core():
    s = Mesh('Core_Shell')
    lump = lambda p: tuple(q * (1 + .06 * math.sin(p[0] * 7 + p[2] * 5) * math.sin(p[1] * 6)) for q in p)
    s.ball((0, 0, 0), 3.2, 'Shiny', VIO, 36, fn=lump)
    for k in range(14):
        a = k * 2.4; e = math.asin(-.7 + 1.4 * ((k * .37) % 1)); d = Vector((math.cos(e) * math.cos(a), math.cos(e) * math.sin(a), math.sin(e)))
        if d.y < -.55: continue  # keep the face clear
        s.lathe(tuple(d * 2.9), [(0, 0), (.55, 0), (.42, .5), (0, 1.5)], 'Tin', (.22, .07, .36), 12, axis=tuple(d))
    for q in S: s.lathe((q * 1.15, -2.85, .95), [(0, 0), (.6, 0), (.7, .25), (.4, .38)], 'Tin', (.22, .07, .36), 16, axis=(q * .3, -1, .6))
    s.build(False)
    p = Mesh('Core_Plate'); hx = [(1.45 * math.cos(t + PI / 6), 1.45 * math.sin(t + PI / 6)) for t in np.linspace(0, 2 * PI, 7)][:-1]
    p.slab(hx, -.18, .18, 'Tin', DEEP, .55, .06); p.tube([(1.5 * math.cos(t + PI / 6), -.2, 1.5 * math.sin(t + PI / 6)) for t in np.linspace(0, 2 * PI, 7)], .07, 'Tin', ORANGE, 6, False)
    p.lathe((0, -.22, 0), [(0, 0), (.42, 0), (.46, .06), (.3, .1)], 'Steel', STEEL, 6, axis=(0, -1, 0)); p.build(False)
    r = Mesh('Core_Ring'); r.tube(ring(4.4, 0, 64), .22, 'Glow', WHITE, 10, False); r.build(False)
    w = Mesh('Core_Wall'); n = 32; R = 8.2; X, Z0, Z1 = 42.0, -18.0, 34.0; rnd = random.Random(4)
    edge = lambda t: (min(X, max(-X, 60 * math.cos(t))), min(Z1, max(Z0, 60 * math.sin(t))))
    for i in range(n):
        t0, t1 = 2 * PI * i / n, 2 * PI * (i + 1) / n; A, B = (R * math.cos(t0), R * math.sin(t0)), (R * math.cos(t1), R * math.sin(t1)); C, D = edge(t1), edge(t0)
        pts = [(A[0], 0, A[1]), (B[0], 0, B[1]), (C[0], 0, C[1]), (D[0], 0, D[1])]
        quad(w, *pts, 'Brick', (1, 1, 1), [(p[0] / 2.4, p[2] / 2.4) for p in pts])
    w.lathe((0, 0, 0), [(R + .7, -.9), (R + .9, -.4), (R + .9, .4), (R + .3, .8), (R - .05, .8), (R - .05, -.8)], 'Tin', (.22, .07, .36), 48, axis=(0, 1, 0))
    for x in np.arange(-X + 1.5, X, 3.0): w.box((x, 0, Z1 + .9), (1.8, 2.0, 1.8), 'Brick', (1, 1, 1), .08, den=.4)
    for k in range(18):
        a = rnd.uniform(0, 2 * PI); x, z = (R + .4) * math.cos(a), (R + .4) * math.sin(a); l = rnd.uniform(1.0, 3.5)
        w.tube([(x, -.6, z), (x * 1.02, -.9, z - l * .5), (x * 1.02, -.85, z - l)], [.5, .32, .45], 'Goo', VIO, 10)
    for x in (-30, -18, 18, 30):  # the fire on the firewall
        for k, (dx, h, c) in enumerate(((0, 6.5, ORANGE), (-1.6, 4.2, YEL), (1.5, 4.8, YEL))): w.lathe((x + dx, -.4, Z1 + 1.6), [(0, 0), (1.5 - .4 * k, .8), (1.1 - .3 * k, h * .55), (0, h)], 'Glow', c, 14)
    w.build(False)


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


rail(); pylon(); cables(); tower_a(); tower_b(); plug(); mast(); hall(); hall_end(); door(); tunnel(); vortex(); core(); obstacles(); board()
finish('Fiber')
