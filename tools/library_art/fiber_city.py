# Scenery of level 09, zone by zone: the neon data city, the fibre canyon, the servers above the clouds and the fortress of the firewall core.
# blender -b -P fiber_city.py      writes FiberCity.fbx into the current folder
# Towers and cliffs stand on z = 0, the floor of the zone; windows are drawn by LibraryNet.shader from uv in metres.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
S = (-1, 1)
NAVY = (.055, .075, .17); DEEP = (.09, .13, .30); INDIGO = (.13, .11, .33); TEAL = (.05, .20, .25); SLATE = (.14, .18, .30); WHITE = (.90, .92, .96); STEEL = (.50, .56, .68)
CYAN = (.12, .80, 1.0); MAG = (1.0, .22, .62); ORANGE = (1.0, .45, .10); YEL = (1, .78, .25); MINT = (.20, 1.0, .62); RED = (1, .16, .14); VIO = (.34, .10, .58); DARK = (.05, .035, .085); PINK = (1.0, .62, .72)


def wall(m, pts, z0, z1, mat='NetWall', col=NAVY, close=True, top=True, foot=.75):
    """straight sides on a ground plan (counter-clockwise), uv in metres so the shader can draw windows"""
    n = len(pts); far = 0
    for i in range(n if close else n - 1):
        a, b = pts[i], pts[(i + 1) % n]; l = math.dist(a, b); c0 = tuple(q * foot for q in col)
        m.add([(a[0], a[1], z0), (b[0], b[1], z0), (b[0], b[1], z1), (a[0], a[1], z1)], [[0, 1, 2, 3]], [[(far, z0), (far + l, z0), (far + l, z1), (far, z1)]], mat, lambda v, c0=c0: col if v[2] > z0 + .1 else c0); far += l + 3
    if top: m.add([(p[0], p[1], z1) for p in pts], [list(range(n))], [[(0, 0)] * n], 'Tin', tuple(q * .8 for q in col))


def rect(w, d, x=0, y=0): return [(x - w / 2, y - d / 2), (x + w / 2, y - d / 2), (x + w / 2, y + d / 2), (x - w / 2, y + d / 2)]
def poly(r, n, turn=0, x=0, y=0): return [(x + r * math.cos(turn + 2 * PI * i / n), y + r * math.sin(turn + 2 * PI * i / n)) for i in range(n)]
def rim(m, pts, z, col, r=.16, h=.32):
    for a, b in zip(pts, pts[1:] + pts[:1]):
        l = math.dist(a, b); m.box(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, z), (l + r, r * 1.6, h), 'Glow', col, .03, rot=(0, 0, math.atan2(b[1] - a[1], b[0] - a[0])))
def edges(m, pts, z0, z1, col, r=.18):
    for p in pts: m.box((p[0], p[1], (z0 + z1) / 2), (r * 2, r * 2, z1 - z0), 'Glow', col, .04)
def mast(m, x, y, z, h, col=RED): m.tube([(x, y, z), (x, y, z + h)], [.22, .07], 'Steel', STEEL, 6); m.ball((x, y, z + h), .42, 'Glow', col, 8)
def fans(m, x, y, z):
    m.box((x, y, z + .7), (3.6, 2.2, 1.4), 'Tin', SLATE, .15)
    for q in S: m.lathe((x + q * .9, y, z + 1.4), [(.75, 0), (.75, .12), (.6, .14), (0, .10)], 'Steel', STEEL, 12)


# ---------------------------------------------------------------- 1 the neon data city
def towers():
    m = Mesh('CityA')  # stepped slab with a crown
    z = 0
    for k, (w, d, h) in enumerate(((17, 15, 34), (14, 12.5, 30), (10.5, 9.5, 24), (6.5, 6, 10))):
        p = rect(w, d); wall(m, p, z, z + h, col=(NAVY, INDIGO, NAVY, DEEP)[k]); rim(m, p, z + h, CYAN if k % 2 == 0 else MAG); z += h
        if k == 1: fans(m, w * .33, 0, z); fans(m, -w * .33, 1, z)
    mast(m, 0, 0, z, 16); mast(m, 2, 1.4, z, 8, CYAN); m.build(False)

    m = Mesh('CityB')  # round tower with light rings and a dish on top
    wall(m, poly(7.4, 16), 0, 52, col=INDIGO, top=False); wall(m, poly(6.2, 16), 52, 84, col=NAVY, top=False)
    for z0, r in ((26, 7.8), (52, 7.9), (68, 6.6)): m.lathe((0, 0, z0), [(r - .5, -.6), (r + .3, -.5), (r + .3, .5), (r - .5, .6)], 'Tin', DEEP, 24); m.lathe((0, 0, z0), [(r + .32, -.18), (r + .36, 0), (r + .32, .18)], 'Glow', CYAN, 24)
    m.lathe((0, 0, 84), [(6.2, 0), (7.6, 1.5), (7.8, 3.2), (6.0, 4.6), (2.5, 6), (0, 6.2)], 'Tin', SLATE, 20); m.lathe((0, 0, 86.3), [(7.72, -.3), (7.86, 0), (7.72, .3)], 'Glow', MAG, 20); mast(m, 0, 0, 90, 12)
    m.build(False)

    m = Mesh('CityC')  # twin towers with sky bridges
    for q in S:
        p = rect(8.5, 11, q * 7.5); h = 74 if q > 0 else 62; wall(m, p, 0, h, col=NAVY if q > 0 else TEAL); rim(m, p, h, ORANGE if q > 0 else CYAN); edges(m, [(q * 11.75, -5.5), (q * 3.25, -5.5)], 4, h, CYAN if q > 0 else MAG, .14); fans(m, q * 7.5, 1, h)
    for z0 in (24, 44): m.box((0, 0, z0), (7, 5, 3.4), 'Tin', DEEP, .3); m.box((0, -2.56, z0), (6.4, .1, 1.4), 'Glow', YEL, .02); m.box((0, 2.56, z0), (6.4, .1, 1.4), 'Glow', YEL, .02)
    mast(m, 7.5, -3, 74, 12); m.build(False)

    m = Mesh('CityD')  # twisting tower, every floor plate turned a little further
    n = 13
    for k in range(n):
        z0 = k * 7; r = 8.8 - k * .28; a = k * .13; wall(m, poly(r, 4, a), z0, z0 + 6.3, col=INDIGO if k % 2 else NAVY, top=False); m.slab([(x, y) for x, y in ()] or [(r * 1.06 * math.cos(a + i * PI / 2), r * 1.06 * math.sin(a + i * PI / 2)) for i in range(4)], 0, .1, 'Tin', DEEP) if False else None
        p = poly(r * 1.05, 4, a + .06); wall(m, p, z0 + 6.3, z0 + 7, 'Tin', DEEP, top=True); m.add([(x, y, z0 + 6.3) for x, y in p[::-1]], [[0, 1, 2, 3]], [[(0, 0)] * 4], 'Tin', DEEP)
        if k % 3 == 2: rim(m, p, z0 + 6.65, MAG, .12, .3)
    m.lathe((0, 0, n * 7), [(4, 0), (2.4, 5), (.5, 13), (0, 14)], 'Tin', SLATE, 4); mast(m, 0, 0, n * 7 + 12, 7, MAG); m.build(False)

    m = Mesh('CityE')  # low block: roofs seen from above
    for x, y, w, d, h, c in ((-6, -4, 11, 10, 20, TEAL), (6.5, -5, 10, 9, 28, NAVY), (-5, 7.5, 12, 8.5, 34, INDIGO), (7.5, 7, 9, 10, 15, SLATE)):
        p = rect(w, d, x, y); wall(m, p, 0, h, col=c); rim(m, p, h + .3, CYAN if h > 18 else ORANGE, .12, .22); fans(m, x, y, h)
    m.build(False)

    m = Mesh('CityF')  # server tower: racks inside a frame, a chimney of cables behind
    p = rect(12, 12); wall(m, p, 0, 70, 'NetRack', NAVY); edges(m, p, 0, 71, CYAN, .3)
    for z0 in range(10, 71, 12): m.box((0, 0, z0), (13.2, 13.2, .8), 'Tin', DEEP, .1); rim(m, rect(13.3, 13.3), z0, ORANGE, .08, .2)
    for i, c in enumerate(((.9, .35, .1), (.1, .4, .85), (.95, .75, .15), (.8, .2, .5))): m.tube([(-3.6 + i * 2.4, 7.2, 0), (-3.6 + i * 2.4, 7.4, 40), (-3 + i * 2, 5.5, 72), (-2 + i * 1.4, 0, 74)], .8, 'Cable', c, 8, False)
    m.box((0, 0, 73), (8, 8, 5), 'Tin', SLATE, .5); mast(m, 0, 0, 75, 14, CYAN); m.build(False)

    m = Mesh('RingTower')  # the landmark: a tower with a round hole the lanes fly through. origin = centre of the hole
    R = 15.5; n = 32; X = 25; Z0 = -70; Z1 = 34; T = 13
    edge = lambda t: (min(X, max(-X, 200 * math.cos(t))), min(Z1, max(Z0, 200 * math.sin(t))))
    for i in range(n):
        t0, t1 = 2 * PI * i / n, 2 * PI * (i + 1) / n; A, B = (R * math.cos(t0), R * math.sin(t0)), (R * math.cos(t1), R * math.sin(t1))
        for y, fl in ((-T / 2, 1), (T / 2, 0)):
            # rows between the hole and the outline keep the window grid upright
            o0 = (max(-X, min(X, A[0] * 9)), max(Z0, min(Z1, A[1] * 9))) if False else None
        m.add([(A[0], -T / 2, A[1]), (A[0], T / 2, A[1]), (B[0], T / 2, B[1]), (B[0], -T / 2, B[1])], [[0, 1, 2, 3]], [[(0, 0)] * 4], 'Tin', DEEP)
    def side(y, back):
        cells = 26; dx = 2 * X / cells; rows = 54; dz = (Z1 - Z0) / rows; V = []; F = []; U = []
        for a in range(cells):
            for b in range(rows):
                x0, z0 = -X + a * dx, Z0 + b * dz; c = [(x0, z0), (x0 + dx, z0), (x0 + dx, z0 + dz), (x0, z0 + dz)]; far = [math.hypot(*q) for q in c]
                if max(far) < R: continue
                c = [(q if f >= R else (q[0] * R / max(f, .01), q[1] * R / max(f, .01))) for q, f in zip(c, far)]; o = len(V); V += [(q[0], y, q[1]) for q in c]; q_ = [o, o + 1, o + 2, o + 3]; F.append(q_[::-1] if back else q_); U.append([(V[k][0] + 60, V[k][2] + 100) for k in F[-1]])
        m.add(V, F, U, 'NetWall', INDIGO)
    side(-T / 2, False); side(T / 2, True)
    for q in S: m.add([(q * X, -T / 2, Z0), (q * X, T / 2, Z0), (q * X, T / 2, Z1), (q * X, -T / 2, Z1)], [[0, 1, 2, 3] if q > 0 else [3, 2, 1, 0]], [[(0, 0), (T, 0), (T, 104), (0, 104)] if q > 0 else [(0, 104), (T, 104), (T, 0), (0, 0)]], 'NetWall', NAVY)
    m.box((0, 0, Z1 + 1), (2 * X + 1.5, T + 1.5, 2), 'Tin', DEEP, .3); rim(m, rect(2 * X + 1.6, T + 1.6), Z1 + 1, CYAN, .2, .5)
    for y in (-T / 2 - .5, T / 2 + .5):
        m.tube([(R * math.cos(t), y, R * math.sin(t)) for t in np.linspace(0, 2 * PI, 49)], .85, 'Tin', WHITE, 8, False); m.tube([((R - .9) * math.cos(t), y, (R - .9) * math.sin(t)) for t in np.linspace(0, 2 * PI, 49)], .28, 'Glow', CYAN, 6, False)
    for q in S: edges(m, [(q * X, -T / 2), (q * X, T / 2)], Z0, Z1, MAG, .3); mast(m, q * 18, 0, Z1 + 2, 18)
    m.build(False)

    m = Mesh('Board')  # frame of a floating sign, 12 x 6, the picture is a card added by the level
    for q in S: m.box((q * 6.2, 0, 0), (.4, .5, 6.8), 'Tin', DEEP, .1); m.box((0, 0, q * 3.2), (12.8, .5, .4), 'Tin', DEEP, .1); m.box((0, -.28, q * 3.2), (12.4, .08, .14), 'Glow', MAG, .02); m.box((q * 6.2, -.28, 0), (.14, .08, 6.4), 'Glow', CYAN, .02)
    m.box((0, .5, 0), (12, .5, 6), 'Tin', NAVY, .1); m.lathe((0, .8, -3.4), [(.3, 0), (1.2, -1), (.4, -1.8), (0, -2)], 'Tin', SLATE, 12); m.lathe((0, .8, -5.2), [(.5, 0), (.2, -.8), (0, -1.6)], 'Glow', CYAN, 10); m.build(False)
    m = Mesh('Drone')  # traffic of the air
    m.box((0, 0, 0), (1.6, 3.6, .8), 'Tin', WHITE, .3); m.box((0, .4, .45), (1.1, 1.6, .5), 'Shiny', (.1, .3, .5), .2); m.box((0, -1.82, 0), (1.2, .1, .3), 'Glow', RED, .03); m.box((0, 1.82, 0), (1.2, .1, .3), 'Glow', WHITE, .03); m.box((0, 0, -.42), (1.0, 2.6, .06), 'Glow', CYAN, .02); m.build(False)


# ---------------------------------------------------------------- 2 the fibre canyon. walls look towards -y, the face stands near y = 0
def canyon():
    for v, name in enumerate(('CliffA', 'CliffB', 'CliffC')):
        rnd = random.Random(40 + v); m = Mesh(name); W = 26; z = 0; k = 0
        while z < 92:
            h = rnd.uniform(5, 11); x = -W / 2
            while x < W / 2 - .5:
                w = min(rnd.uniform(5, 11), W / 2 - x); w = W / 2 - x if W / 2 - x - w < 3 else w; y = rnd.uniform(0, 4.6) + (2.2 if z > 60 else 0) + (z / 92) ** 2 * 5; col = rnd.choice((TEAL, NAVY, (.07, .15, .24), (.10, .22, .22), SLATE))
                p = [(x, y), (x + w, y), (x + w, y + 14), (x, y + 14)]; wall(m, p, z, z + h, 'NetRack', col, foot=.6)
                if rnd.random() < .45: m.box((x + w / 2, y - .1, z + h - .15), (w - .4, .25, .22), 'Glow', rnd.choice((MINT, CYAN, ORANGE, MINT)), .03)
                if rnd.random() < .30: m.box((x + w / 2, y - .9, z + .2), (w * .8, 2.0, .4), 'Tin', SLATE, .1); m.ball((x + w * .5, y - 1.8, z + .55), .22, 'Glow', YEL, 8)
                x += w
            z += h; k += 1
        for i in range(5):  # cables hanging over the ledges
            x = rnd.uniform(-W / 2 + 1, W / 2 - 1); z1 = rnd.uniform(40, 88); c = rnd.choice(((.9, .35, .1), (.1, .45, .8), (.9, .7, .15), (.15, .6, .4))); y = -.6 - rnd.random()
            m.tube([(x, 6, z1 + 2), (x + .3, y, z1), (x + rnd.uniform(-1, 1), y - .3, z1 * .6), (x + rnd.uniform(-2, 2), y, z1 * .25)], rnd.uniform(.35, .8), 'Cable', c, 7, False)
        m.build(False)
    m = Mesh('Arch')  # natural bridge of server blocks over the lanes, origin on the lane centre
    rnd = random.Random(7); n = 17
    for i in range(n):
        t = PI * i / (n - 1); r = 21 + rnd.uniform(-1, 1); x, z = r * math.cos(t), r * .95 * math.sin(t) - 5; s = rnd.uniform(6.5, 9)
        m.box((x, rnd.uniform(-1, 1), z), (s, rnd.uniform(7, 10), rnd.uniform(5, 7)), 'Tin', rnd.choice((TEAL, SLATE, (.08, .17, .24))), .3, rot=(0, -t + PI / 2, 0)); m.box((x * .84, 0, (z + 5) * .84 - 5), (s * .7, .5, .3), 'Glow', MINT if i % 2 else CYAN, .05, rot=(0, -t + PI / 2, 0))
    for q in S: m.box((q * 22, 0, -45), (10, 10, 80), 'Tin', TEAL, .5); m.box((q * 16.9, 0, -40), (.2, 5, 60), 'Glow', MINT, .03)
    m.build(False)


# ---------------------------------------------------------------- 4 servers above the clouds
def clouds():
    for v, name in enumerate(('CloudA', 'CloudB')):
        rnd = random.Random(80 + v); m = Mesh(name)
        for i in range(9):
            a = i * 2.4; r = 4 + 9 * math.sqrt(i / 9); q = rnd.uniform(5, 8.5) * (1.15 - i * .06); m.ball((r * math.cos(a) * 1.35, r * math.sin(a) * .8, q * .32), (q * 1.25, q, q * .78), 'NetCloud', (1, 1, 1), 16)
        m.build(False)
    m = Mesh('Islet')  # floating rock of circuit boards with a small server farm
    m.lathe((0, 0, 0), [(0, -15), (2, -13), (4.2, -9), (6.0, -6.5), (8.6, -3), (10.5, -.8), (10.8, 0), (0, 0)], 'NetRack', (.20, .14, .34), 9); m.lathe((0, 0, .1), [(10.9, -.5), (11.2, 0), (10.9, .5), (0, .5)], 'Tin', (.80, .78, .88), 9); rim(m, poly(11.1, 9), .2, PINK, .1, .24)
    for x, y, w, h in ((-4, 2, 4.4, 15), (1.5, 4, 4, 22), (4.5, -1.5, 4.6, 12), (-1.5, -3.5, 4, 8)): p = rect(w, w, x, y); wall(m, p, .5, h, 'NetRack', (.22, .20, .42)); rim(m, p, h, CYAN, .1, .24)
    m.lathe((5, 5.2, 4.8), [(0, 0), (2.2, .6), (3.0, 1.5), (2.8, 1.6), (0, .4)], 'Tin', WHITE, 18, axis=(-.3, -.8, .7)); m.tube([(5, 5.2, .5), (5, 5.2, 4.8)], .3, 'Steel', STEEL, 8)
    for i in range(6): a = i * 1.05; m.tube([(6 * math.cos(a), 6 * math.sin(a), -6), (5 * math.cos(a), 5 * math.sin(a), -14), (4.4 * math.cos(a + .2), 4.4 * math.sin(a + .2), -24 - 5 * (i % 3))], [.35, .28, .1], 'Cable', [(.95, .45, .2), (.3, .5, .95), (.95, .8, .3)][i % 3], 6, False)
    m.build(False)
    m = Mesh('Globe')  # the world wide web itself, radius 1, the level makes it 46 m
    for k in range(12): a = k * PI / 12; m.tube([(math.cos(a) * math.sin(t), math.sin(a) * math.sin(t), math.cos(t)) for t in np.linspace(0, 2 * PI, 49)], .008, 'Glow', CYAN, 4, False)
    for k in range(1, 8): e = PI * k / 8; m.tube([(math.sin(e) * math.cos(t), math.sin(e) * math.sin(t), math.cos(e)) for t in np.linspace(0, 2 * PI, 49)], .008, 'Glow', CYAN, 4, False)
    rnd = random.Random(3)
    for k in range(60): u, a = rnd.uniform(-.9, .9), rnd.uniform(0, 2 * PI); r = math.sqrt(1 - u * u); m.ball((r * math.cos(a), r * math.sin(a), u), rnd.uniform(.015, .035), 'Glow', rnd.choice((YEL, ORANGE, WHITE, MAG)), 6)
    m.build(False)
    m = Mesh('GlobeRing')
    for r, c in ((1.25, ORANGE), (1.42, YEL)): m.tube([(r * math.cos(t), r * math.sin(t), 0) for t in np.linspace(0, 2 * PI, 73)], .013, 'Glow', c, 5, False)
    for k in range(5): a = k * 1.256; m.box((1.42 * math.cos(a), 1.42 * math.sin(a), 0), (.09, .06, .05), 'Tin', WHITE, .01)
    m.build(False)
    m = Mesh('GlobeCore'); m.ball((0, 0, 0), .93, 'NetRack', (.05, .09, .22), 28); m.build(False)


def masonry(m, prof, n=20, col=(.75, .5, .7), den=.22, z=0):
    """a round tower whose bricks keep their size: one repeat every 1/den metres round and up"""
    r = max(q[0] for q in prof); rep = max(3, round(2 * PI * r * den)); up = [0]
    for a, b in zip(prof, prof[1:]): up.append(up[-1] + math.dist(a, b) * den)
    v = [(q[0] * math.cos(2 * PI * i / n), q[0] * math.sin(2 * PI * i / n), z + q[1]) for q in prof for i in range(n + 1)]; f = []; uv = []; w = n + 1
    for j in range(len(prof) - 1):
        for i in range(n):
            q = [j * w + i, j * w + i + 1, (j + 1) * w + i + 1, (j + 1) * w + i]; f.append(q); uv.append([((k % w) / n * rep, up[k // w]) for k in q])
    m.add(v, f, uv, 'Brick', col)


# ---------------------------------------------------------------- 5 the fortress
BRICK = (.30, .10, .16)
def fort():
    def flame(m, x, y, z, s):
        for dx, h, c in ((0, 2.6, ORANGE), (-.55, 1.7, YEL), (.5, 1.9, RED)): m.lathe((x + dx * s, y, z), [(0, 0), (.62 * s, .4 * s), (.42 * s, h * .5 * s), (0, h * s)], 'Glow', c, 8)
    def crown(m, r, z, n=10):
        for i in range(n): a = 2 * PI * i / n; m.box((r * math.cos(a), r * math.sin(a), z), (1.6, 1.4, 2.4), 'Brick', (.8, .6, .8), .1, rot=(0, 0, a), den=.3)
    m = Mesh('Keep')  # round firewall tower
    masonry(m, [(8.4, 0), (7.4, 8), (6.8, 40), (8.4, 45), (8.6, 48), (.1, 48)], 18); crown(m, 8, 49.2, 12)
    for z0 in (14, 28): m.lathe((0, 0, z0), [(7.3, -.5), (7.7, 0), (7.3, .5)], 'Tin', DARK, 18)
    for i in range(6): a = i * PI / 3; m.box((6.95 * math.cos(a), 6.95 * math.sin(a), 21), (.3, 1.6, 5), 'Glow', (1, .35, .12), .1, rot=(0, 0, a)); m.box((6.9 * math.cos(a + .5), 6.9 * math.sin(a + .5), 35), (.3, 1.1, 3), 'Glow', MAG, .1, rot=(0, 0, a + .5))
    flame(m, 0, 0, 48, 2.6); m.build(False)
    m = Mesh('Rampart')  # wall with teeth and a purple leak, faces -y
    m.box((0, 0, 17), (30, 5, 34), 'Brick', (.72, .48, .68), .2, den=.3)
    for i in range(8): m.box((-13 + i * 3.7, 0, 35.2), (2.2, 5.4, 2.6), 'Brick', (.82, .6, .8), .12, den=.3)
    for i in range(4): x = -10.5 + i * 7; m.box((x, -2.55, 20), (2.0, .2, 6), 'Glow', (1, .32, .12), .1); m.box((x, -2.7, 20), (.24, .3, 6.4), 'Tin', DARK, .04); m.box((x, -2.7, 20), (2.4, .3, .24), 'Tin', DARK, .04)
    for x in (-7, 0, 7): m.tube([(x, -2.7, 34), (x + .3, -2.9, 27), (x, -2.8, 24 - abs(x) * .4)], [.8, .5, .7], 'Shiny', VIO, 8)
    flame(m, -13, 0, 36.5, 1.6); flame(m, 13, 0, 36.5, 1.6); m.build(False)
    m = Mesh('Spike')  # crystal of fog
    for i, (x, y, r, h) in enumerate(((0, 0, 3.2, 24), (3.4, 1.4, 1.9, 15), (-2.9, 2, 1.7, 12), (.8, -3, 1.5, 9))): m.lathe((x, y, 0), [(r, 0), (r * .8, h * .5), (0, h)], 'Shiny', (.42, .12, .70) if i % 2 == 0 else (.25, .08, .5), 5, axis=(x * .05, y * .05, 1))
    m.box((0, 0, .4), (9, 8, 1), 'Tin', DARK, .3); m.build(False)
    m = Mesh('Citadel')  # what the last ride circles round, 190 m high
    col = (.46, .30, .52); z = 0
    for k, (r0, r1, h) in enumerate(((58, 50, 34), (44, 38, 38), (32, 27, 36), (21, 17, 30))):
        masonry(m, [(r0, 0), (r1, h * .86), (r1 + 2.4, h * .94), (r1 + 2.4, h), (.1, h)], 28, col, .12, z); n = 26 - k * 4
        for i in range(n): a = 2 * PI * i / n; m.box(((r1 + 1.6) * math.cos(a), (r1 + 1.6) * math.sin(a), z + h + 1.2), (2.4, 2.6, 2.6), 'Brick', (.8, .6, .8), .1, rot=(0, 0, a), den=.3)
        for i in range(n // 2): a = 2 * PI * i / (n // 2) + k; r = r0 + (r1 - r0) * .5 + .15; m.box((r * math.cos(a), r * math.sin(a), z + h * .45), (.6, 3.0, h * .34), 'Glow', (1, .34, .12) if (i + k) % 3 else (1, .2, .65), .2, rot=(0, 0, a))
        for i in range(5): a = 2 * PI * i / 5 + k * .6; flame(m, (r1 - 1) * math.cos(a), (r1 - 1) * math.sin(a), z + h, 3.4 - k * .5)
        m.lathe((0, 0, z + h * .8), [(r1 + (r0 - r1) * .2 + .3, -1.2), (r1 + (r0 - r1) * .2 + 1.2, 0), (r1 + (r0 - r1) * .2 + .3, 1.2)], 'Tin', DARK, 24); z += h
    for i in range(6): a = i * PI / 3; m.tube([(17 * math.cos(a), 17 * math.sin(a), z), (22 * math.cos(a), 22 * math.sin(a), z + 20), (9 * math.cos(a), 9 * math.sin(a), z + 46)], [2.4, 1.8, .3], 'Tin', DARK, 8)
    m.ball((0, 0, z + 22), (10, 10, 13), 'Shiny', (.55, .16, .95), 18, fn=lambda p: tuple(q * (1 + .09 * math.sin(p[0] * 9) * math.sin(p[2] * 8)) for q in p)); m.build(False)
    m = Mesh('CitadelRing')
    for i in range(20): a = i * PI / 10; m.box((math.cos(a), math.sin(a), 0), (.05, .20, .035), 'Tin', DARK, .006, rot=(0, 0, a)); m.box((math.cos(a) * 1.02, math.sin(a) * 1.02, 0), (.03, .14, .012), 'Glow', (1, .3, .7), .002, rot=(0, 0, a))
    m.build(False)


towers(); canyon(); clouds(); fort()
finish('FiberCity')
