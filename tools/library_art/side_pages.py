# Level 16, pages two to four and their moving pieces. Solid blocks come from side_map.py like the street's; everything else is scenery without a navy frame.
# blender -b -P side_pages.py -- night|house|roof|bits2
import sys, math, random
sys.path.insert(0, '.')
from side import *
from side_map import NIGHT, HOUSE, ROOF, LN, LF, PINS

U = [(0, 0)] * 4; GREEN = ((.42, .76, .56), (.62, .82, .46), (.30, .68, .62)); DUSK = [(.42, .40, .72), (.52, .44, .78), (.36, .46, .72), (.60, .46, .70), (.34, .38, .66)]
def flat(m): m.build()['flat'] = True
def solids(blocks, step=40):
    parts = {}
    for b in blocks:
        if b['look'] in MOVES: continue
        m = parts.setdefault(int(b['x0'] // step), Mesh(f"Solid{int(b['x0'] // step)}")); block(m, b)
        if b['look'] in ('track', 'deck', 'ground') and b['y0'] > -2 or b['name'] in ('Billboard',): threads(m, b['x0'] + .3, b['x1'] - .3, b['y1'], (b['z0'] + b['z1']) / 2)
    [flat(m) for m in parts.values()]
def water(x0, x1, z0=-24., z1=26., level=-3.2):
    """rows of scalloped purple card, as in the street"""
    m = Mesh('Sea'); z = z0; row = 0
    while z < z1:
        c = ((.60, .43, .85), (.65, .49, .89), (.55, .39, .80))[row % 3]; rim = tuple(min(1, v * 1.42 + .06) for v in c); s = 1.7; o = (row * .71) % s; xs = [x0 + i * .425 for i in range(int((x1 - x0) / .425) + 1)]; v, f, cs = [], [], []
        for x in xs: y = level + .34 * abs(math.sin(PI * (x + o) / s)) - .10 * (row % 2); v += [(x, z, y - 7), (x, z, y - .15), (x, z, y)]
        for i in range(len(xs) - 1): a = i * 3; f += [[a, a + 3, a + 4, a + 1], [a + 1, a + 4, a + 5, a + 2]]; cs += [c, rim]
        n = len(m.f); m.add(v, f, [U] * len(f), 'FoldSea', ONE)
        for i, q in enumerate(cs): m.c[n + i] = q
        z += 2.1; row += 1
    quad(m, [(x0, z0 - 1, level - .55), (x1, z0 - 1, level - .55), (x1, z1 + 1, level - .55), (x0, z1 + 1, level - .55)], U, 'FoldSea', (.50, .34, .74)); flat(m)
def skyline(x0, x1, seed, cols, lit, base=-8, tall=(9, 20)):
    r = random.Random(seed); ms = {}; x = x0
    while x < x1:
        w = r.uniform(5, 11); h = r.uniform(*tall); z = r.choice((38, 41, 44)); m = ms.setdefault(int(x // 70), Mesh(f'Sky{int(x // 70)}')); c = r.choice(cols); front(m, x, x + w, base, h, z, U, 'FoldFar', c); left(m, z, z + 4, base, h, x, U, 'FoldFar', tuple(v * .95 for v in c))
        [front(m, x + .8 + i * 1.5, x + 1.5 + i * 1.5, j, j + 1, z - .1, U, 'FoldGlow' if lit and r.random() < .45 else 'FoldFar', lit if lit and r.random() < .5 else tuple(min(1, v * 1.15) for v in c)) for i in range(int((w - 1) / 1.5)) for j in range(2, int(h) - 1, 3)]; x += w + r.uniform(-1, 3)
    [flat(m) for m in ms.values()]
def lantern(m, x, y, z, r, c, mat='FoldGlow'):
    m.lathe((x, z, y), [(0, -r * .9), (r * .5, -r * .86), (r * .95, -r * .4), (r, 0), (r * .95, r * .4), (r * .5, r * .86), (0, r * .9)], mat, c, 12); m.lathe((x, z, y), [(r * .42, -r * 1.02), (r * .42, -r * .82)], 'FoldDecor', NAVY, 10); m.lathe((x, z, y), [(r * .42, r * .82), (r * .42, r * 1.02)], 'FoldDecor', NAVY, 10)
def cable(m, a, b, sag, n, cols, size, mat='FoldDecor'):
    """a string of paper lanterns across the picture"""
    P_ = [tuple(a[k] + (b[k] - a[k]) * i / n for k in range(3)) for i in range(n + 1)]; P_ = [(x, z, y - sag * 4 * (i / n) * (1 - i / n)) for i, (x, y, z) in enumerate(P_)]; m.tube(P_, .025, mat, NAVY, 4, False)
    for i in range(1, n): lantern(m, P_[i][0], P_[i][2] - size * 1.2, P_[i][1], size, cols[i % len(cols)])
def screen(m, x0, x1, y0, y1, z, col=CREAM_):
    """the white cloth the shadows fall on"""
    front(m, x0, x1, y0, y1, z + .35, U, 'FoldCloth', col); back(m, x0, x1, y0, y1, z + .40, U, 'FoldDecor', tuple(c * .8 for c in col)); [plain(m, x - .12, x + .12, y0 - 7, y1 + .7, z + .36, z + .6, (.46, .30, .30), 'FoldDecor') for x in (x0, x1)]; plain(m, x0 - .5, x1 + .5, y1, y1 + .22, z + .2, z + .6, CORAL, 'FoldDecor')
    n = int((x1 - x0) / 1.2)
    for i in range(n): a = x0 + (x1 - x0) * i / n; c = (x1 - x0) / n; m.add([(a, z + .3, y1), (a + c, z + .3, y1), (a + c / 2, z + .3, y1 - .55)], [[0, 2, 1]], [[(0, 0)] * 3], 'FoldDecor', (CORAL, MUST)[i % 2])
def stall(m, x, z, w, k, y0=0):
    """a stall across the way, too far to touch"""
    c = (CORAL, TEAL_, MUST, PINK)[k % 4]; plain(m, x, x + w, y0, y0 + 1.3, z, z + 1.6, c, 'FoldDecor'); [plain(m, q - .07, q + .07, y0 + 1.3, y0 + 3.6, z, z + .14, NAVY, 'FoldDecor') for q in (x + .1, x + w - .1)]; front(m, x + .1, x + w - .1, y0 + 1.35, y0 + 2.7, z + 1.5, U, 'FoldGlow', (1, .84, .50))
    front(m, x, x + w, y0 + 2.75, y0 + 2.75 + w * .42, z - .12, cut('2stalls', 0, 1, 0, .82), 'FoldLamp'); n = 7
    for i in range(n): a = x - .2 + (w + .4) * i / n; q = (w + .4) / n; quad(m, [(a, z - .9, y0 + 2.4), (a + q, z - .9, y0 + 2.4), (a + q, z + .3, y0 + 3.0), (a, z + .3, y0 + 3.0)], U, 'FoldDecor', (WHITE, c)[i % 2])
    for i in range(3): m.ball((x + w * (i + 1) / 4, z + .6, y0 + 1.5), .22, 'FoldDecor', (MUST, CORAL, WHITE)[i], 8)


def night():
    solids(NIGHT); water(-40, 150); skyline(-60, 190, 5, [(.20, .20, .46), (.25, .22, .52), (.17, .22, .46)], (1, .80, .42))
    row = [Mesh(f'Row{k}') for k in range(4)]; r = random.Random(7); x = -24; k = 0; at = lambda x: row[min(3, max(0, int((x + 26) / 45)))]
    while x < 138:   # behind the screens stands a dark row of houses with warm windows
        w = r.choice((5.2, 6.4, 7.2)); h = r.uniform(5.5, 10); carton(at(x), x, 20 + r.uniform(0, 2), w, 5, h, DUSK[k % 5], 'FoldDecor', k + 11); x += w + r.uniform(.4, 1.4); k += 1
    for i, x in enumerate((-9, -2.6, 3.8, 10.2, 107, 113.4, 119.8)): stall(at(x), x, 14.5, 5.4, i, -.2); plain(at(x), x - .4, x + 5.8, -7, -.2, 13, 18, DUSK[i % 5], 'FoldDecor')
    m = Mesh('Screens'); screen(m, 14.6, 26, -1.4, 4.6, 12); screen(m, 29, 53.4, -.1, 6.4, 13.2, (1, .95, .82)); screen(m, 58.2, 63.6, -1.4, 3.6, 12); screen(m, 67.6, 73, -1.4, 4.2, 12); screen(m, 76.7, 82.4, -1.4, 3.8, 12)
    # what throws the shadows: umbrellas and steamers on sticks between the lamp and the cloth
    def umbrella(x, y, z, w, c):
        n = 7
        for i in range(n): a0, a1 = PI * i / n, PI * (i + 1) / n; m.add([(x - w * math.cos(a0), z, y + w * .34 * math.sin(a0)), (x - w * math.cos(a1), z, y + w * .34 * math.sin(a1)), (x, z, y)], [[0, 1, 2]], [[(0, 0)] * 3], 'FoldDecor', (c, WHITE)[i % 2])
        m.tube([(x, z, y + w * .3), (x, z, y - 5)], .05, 'FoldDecor', NAVY, 6)
    for x, y, w, c in ((17.8, .6, 1.7, CORAL), (22.9, 1.2, 1.7, TEAL_), (61, .6, 1.7, MUST), (70.2, 1.5, 1.7, CORAL), (79.4, .8, 1.7, PINK)): umbrella(x, y, 8, w, c)
    for x, w, h in ((37, 1.2, .8), (41.4, 1.4, 1.6)):
        for j in range(int(h / .38)): m.lathe((x, 9, .1 + j * .38), [(0, 0), (w * .5, 0), (w * .5, .30), (w * .44, .36), (0, .36)], 'FoldDecor', (KRAFT, (.93, .76, .55))[j % 2], 14)
    plain(m, 35.6, 43.2, -.35, .05, 8.4, 9.6, (.62, .42, .32), 'FoldDecor'); plain(m, 32, 34, -.4, -.1, 4.9, 8.2, NAVY, 'FoldDecor'); [plain(m, q, q + .1, -.1, 0, 4.9, 8.2, MUST, 'FoldDecor') for q in (32.4, 33.5)]
    front(m, 28.4, 30.8, 1.4, 3.8, 6.3, cut('2menu'), 'FoldHint2'); back(m, 28.4, 30.8, 1.4, 3.8, 6.35, U, 'FoldCard'); plain(m, 29.5, 29.7, -4, 1.4, 6.35, 6.5, NAVY, 'FoldDecor'); front(m, 1.2, 4.2, 1.5, 4.5, 6.6, cut('route'), 'FoldHint'); back(m, 1.2, 4.2, 1.5, 4.5, 6.65, U, 'FoldCard'); [plain(m, q, q + .16, -4, 1.5, 6.65, 6.8, NAVY, 'FoldDecor') for q in (1.4, 3.84)]
    flat(m); m = Mesh('Lanterns')
    for i, x in enumerate(range(-8, 122, 13)): cable(m, (x, 7.2, -5.6), (x + 13, 7.2, 6.4), 1.1, 8, (CORAL, MUST, NEON_, WHITE), .30); [plain(m, x + a - .09, x + a + .09, -5, 7.4, z - .09, z + .09, NAVY, 'FoldDecor') for a, z in ((0, -5.6), (0, 6.4))]
    flat(m)
    # the posts the long cat stretches between, and the arch at the end of the page
    m = Mesh('Arch'); plain(m, 93.6, 95.4, -7, -.35, 5.4, 6.8, (.62, .42, .32), 'FoldDecor'); arch(m, 111.6, (1, .80, .42)); flat(m)
    m = Mesh('Near'); r = random.Random(3); x = -22; k = 0
    while x < 126: w = r.choice((5, 6.2)); carton(m, x, -18.5 - r.uniform(0, 2), w, 4, r.uniform(2.6, 4.8), DUSK[(k * 2 + 1) % 5], 'FoldFront', k + 31, -7, 1); x += w + r.uniform(1.4, 4); k += 1
    flat(m)
NEON_ = (1, .50, .60)
def arch(m, x, c, y=0, z0=-4.6, z1=4.6):
    """the corner of the next page, standing across the road"""
    for a, b in ((z0, z0 + .7), (z1 - .7, z1)): plain(m, x, x + .5, y, y + 5, a, b, CORAL, 'FoldDecor')
    plain(m, x, x + .5, y + 4.4, y + 5.6, z0, z1, NAVY, 'FoldDecor'); n = 9; s = (z1 - z0 - .8) / n
    for i in range(n): left(m, z0 + .4 + i * s + .12, z0 + .4 + (i + 1) * s - .12, y + 4.62, y + 5.38, x - .02, U, 'FoldGlow', (c, WHITE)[i % 2])


def rooms(m, put, x0, y0, nx, ny, seed):
    """a wall of rooms cut open, scenery"""
    r = random.Random(seed); names = ['2roomA', '2roomB', '2roomC', '2roomD']
    for j in range(ny):
        for i in range(nx): put(x0 + i * 5.2, x0 + i * 5.2 + 5, y0 + j * 5, y0 + j * 5 + 4.75, cut(names[(i + j * 3 + seed) % 4]))
def house():
    solids(HOUSE); water(-40, 90, -40, 40); skyline(-50, 110, 8, [(.95, .80, .72), (.92, .86, .80), (.86, .78, .84)], None)
    m = Mesh('Rooms'); rooms(m, lambda a, b, c, d, q: front(m, a, b, c, d, 15, q, 'FoldRoom'), -12.4, -3.2, 5, 4, 0); plain(m, -12.8, 13.8, -7, 17.2, 15.05, 15.6, CREAM_, 'FoldDecor')
    rooms(m, lambda a, b, c, d, q: left(m, a, b, c, d, 76, q, 'FoldRoom', ONE), -15.6, -3.2, 6, 4, 2); plain(m, 76.05, 76.6, -7, 17.2, -16, 16, CREAM_, 'FoldDecor')
    # the neighbour's house carries the attic, pale and without a frame
    carton(m, 14.6, -5.4, 16.8, 5.8, 7.6, (.98, .86, .66), 'FoldDecor', 3, bare=True); carton(m, 38.4, -5.4, 10, 5.8, 7.6, (.72, .86, .86), 'FoldDecor', 5, bare=True); carton(m, 56.8, -5.4, 9.8, 5.8, 7.6, (.97, .76, .72), 'FoldDecor', 9, bare=True); flat(m)
    m = Mesh('Home'); lamps = ((-6.6, 5.2, 5.6, CORAL), (6.5, 4.6, 6.5, MUST), (24, 13.6, -2.5, CORAL), (43.4, 13.6, -2.5, TEAL_))
    for x, y, z, c in lamps: m.tube([(x, z, y + .5), (x, z, y + 9)], .02, 'FoldDecor', NAVY, 4, False); m.lathe((x, z, y), [(.62, 0), (.24, .5), (.10, .56)], 'FoldDecor', c, 14); m.ball((x, z, y + .06), .2, 'FoldGlow', (1, .88, .55), 10)
    for x, z in ((-6.6, 7.4), (15.6, 7.2), (-6.4, -7.6), (15.8, -7.4)): m.lathe((x, z, 0), [(.34, 0), (.46, .6), (.40, .6)], 'FoldDecor', CORAL, 12); tree(m, x, z, .4, .5, .62, GREEN[int(abs(x)) % 3], 'FoldDecor')
    # easels: which picture the pedals make, one for the front view and one for the side view
    arch(m, 61.4, (1, .80, .42), 8.3, -6, 1); flat(m)


def roofs():
    solids(ROOF); water(-40, 220); skyline(-60, 250, 11, [(.98, .74, .60), (.94, .66, .60), (.80, .60, .70)], None, -8, (10, 24)); r = random.Random(9); x = -24; k = 0; row = [Mesh(f'Row{k}') for k in range(5)]; at = lambda x: row[min(4, max(0, int((x + 26) / 46)))]
    while x < 205:
        w = r.choice((6.4, 7.2, 8.4)); h = r.uniform(3, 7) if x > 78 else r.uniform(-1.5, 2.5)
        if not 50 < x + w or not x < 70: carton(at(x), x, 19 + r.uniform(0, 3), w, 6, h, PASTEL[k % 7], 'FoldDecor', k + 60)
        x += w + r.uniform(.4, 1.6); k += 1
    m = Mesh('Line')      # the elevated line behind the platforms, with a train that waits
    plain(m, 74, 200, 5.6, 6.2, 15.4, 18.4, (.74, .78, .84), 'FoldDecor'); [plain(m, q, q + 1.1, -7, 5.6, 16.3, 17.5, (.66, .70, .78), 'FoldDecor') for q in range(78, 200, 11)]
    for i in range(4):
        a = 100 + i * 14.6; plain(m, a, a + 14, 6.5, 9.5, 15.7, 18.1, (CREAM_, MINT)[i % 2], 'FoldDecor'); front(m, a, a + 14, 7.0, 7.4, 15.66, U, 'FoldDecor', CORAL); [front(m, a + .8 + j * 2.2, a + 2.4 + j * 2.2, 7.8, 9.0, 15.66, U, 'FoldDecor', (.60, .86, .93)) for j in range(6)]
    for q in range(80, 112, 8): plain(m, q, q + .7, -7, 4.1, -.4, .3, (.70, .74, .80), 'FoldDecor')
    for q in range(118, 184, 9): plain(m, q, q + .8, -7, 8.9, -.4, .4, (.70, .74, .80), 'FoldDecor')
    front(m, 79.5, 84.5, 8, 11.2, 6.2, cut('2adC'), 'FoldHint2'); back(m, 79.5, 84.5, 8, 11.2, 6.25, U, 'FoldCard'); [plain(m, q, q + .2, 0, 8, 6.3, 6.5, NAVY, 'FoldDecor') for q in (80.2, 83.6)]
    m.tube([(53.6, 9.05, 6.9), (57.3, 9.05, 5.66), (59.4, 9.05, 6.2), (61.2, 9.05, 6.76), (64, 9.05, 8.6)], .03, 'FoldDecor', NAVY, 4, False); plain(m, 53.5, 53.7, -2, 7.0, 9, 9.2, (.62, .42, .32), 'FoldDecor')
    for q in (131, 135.4, 140): plain(m, q, q + .16, -7, 12.6, 12.5, 12.7, NAVY, 'FoldDecor')
    screen(m, 130.4, 140.2, 7.6, 13, 12); arch(m, 180, (1, .80, .42), 9.4); flat(m)
    m = Mesh('Tops')      # roof garden things nobody can bump into: behind the walkway
    for x, y, z in ((0, 0, 7), (22, 4.6, 7.2), (46, 4.6, 7.4)):
        for a in (-1, 1): plain(m, x + a * .6 - .06, x + a * .6 + .06, y - 3, y + .8, z - .5, z + .5, NAVY, 'FoldDecor')
        m.lathe((x, z, y + .8), [(0, 0), (1.0, 0), (1.0, 1.8), (.76, 2.1), (.2, 2.2), (0, 2.2)], 'FoldDecor', (.86, .91, .94), 16); m.lathe((x, z, y + 1.5), [(1.02, 0), (1.02, .16)], 'FoldDecor', SKY, 16)
    for i in range(16): cloud(m, -30 + i * 15, 9 + (i * 37 % 9), 28 + (i % 3) * 5, 1.4 + (i % 4) * .35, i + 50)
    flat(m); [flat(q) for q in row]
    m = Mesh('Near'); r = random.Random(13); x = -22; k = 0
    while x < 196: w = r.choice((5, 6.2, 7.4)); carton(m, x, -18.5 - r.uniform(0, 2), w, 4.5, r.uniform(-1.5, 1.5), PASTEL[(k * 3 + 1) % 7], 'FoldFront', k + 81, -7, 1); x += w + r.uniform(1, 3); k += 1
    flat(m)


# ---------------------------------------------------------------- pieces that move
def print_card(m, pts, name, w, h, t=.045, bk=None, ox=0, oy=0):
    """a shape cut out of a print (w by h metres, origin bottom centre) with a navy rim; bk is the print on its back"""
    n = len(pts); g = grown(pts, .06); m.add([(a, -t * .7, b) for a, b in g], [list(range(n))], [[(0, 0)] * n], 'FoldLine', NAVY); m.add([(a, t * .7, b) for a, b in g[::-1]], [list(range(n))], [[(0, 0)] * n], 'FoldLine', NAVY); m.add([(a, -t * .7, b) for a, b in g] + [(a, t * .7, b) for a, b in g], [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)], [U] * n, 'FoldLine', NAVY)
    for s, nm in ((-1, name), (1, bk or name)): u, v, du, dv = uv('2' + nm); q = pts if s < 0 else pts[::-1]; m.add([(a, s * t, b) for a, b in q], [list(range(n))], [[(u + du * (.5 + (a - ox) / w * (1 if s < 0 else -1)), v + dv * (b - oy) / h) for a, b in q]], 'FoldPrint2', ONE)
def oval(cx, cy, rx, ry, n=24, a0=0, a1=2 * PI): return [(cx + rx * math.cos(a0 + (a1 - a0) * i / n), cy + ry * math.sin(a0 + (a1 - a0) * i / n)) for i in range(n)]
def bits2():
    # cards that fall forward: pivot on the ground at their near face, x is up when they lie
    for n, z0, z1, h, pr in (('Idol', -1.5, 1.5, 6.8, 'idol'), ('Barrier', -4.6, 4.6, 2.8, 'barrier'), ('Bouncer', -6, 11, 5.2, 'bouncer')):
        m = Mesh(n); lines(m, 0, .14, 0, h, z0, z1); left(m, z0, z1, 0, h, 0, cut('2' + pr)); right(m, z0, z1, 0, h, .14, tile(z0, z1, 0, h, 8), 'FoldBack', ONE); front(m, 0, .14, 0, h, z0, U, 'FoldCorr', KRAFT); back(m, 0, .14, 0, h, z1, U, 'FoldCorr', KRAFT); top(m, 0, .14, z0, z1, h, U, 'FoldCorr', KRAFT); flat(m)
    m = Mesh('SpringBase'); lines(m, -1, 1, 0, .15, -1, 1); plain(m, -1, 1, 0, .15, -1, 1, CORAL, 'FoldPaint'); flat(m)
    m = Mesh('SpringTop'); lines(m, -.9, .9, .06, .15, -.9, .9, .05); plain(m, -.9, .9, .06, .15, -.9, .9, MUST, 'FoldPaint', 't'); top(m, -.9, .9, -.9, .9, .156, cut('2spring')); flat(m)
    m = Mesh('SpringFold')   # one metre of bellows, scaled up when it pops
    for i in range(6):
        a, b = (.8, .5) if i % 2 == 0 else (.5, .8); y, h = i / 6, (i + 1) / 6; c = (WHITE, CORAL)[i % 2]; k = [(-a, -a, y), (a, -a, y), (a, a, y), (-a, a, y), (-b, -b, h), (b, -b, h), (b, b, h), (-b, b, h)]; m.add(k, [[j, (j + 1) % 4, 4 + (j + 1) % 4, 4 + j] for j in range(4)], [U] * 4, 'FoldPaint', c)
    flat(m)
    m = Mesh('Foe'); w = .62; print_card(m, [(-w * .82, .02), (-w * .70, .82), (-w * .42, .84), (-w * .74, 1.12), (-w * .80, 1.5), (-w * .74, 1.62), (-w * .78, 1.74), (-w * .62, 1.76), (-w * .62, 1.94), (w * .62, 1.94), (w * .62, 1.76), (w * .78, 1.74), (w * .74, 1.62), (w * .80, 1.5), (w * .74, 1.12), (w * .42, .84), (w * .70, .82), (w * .82, .02)], 'foe', 1.24, 2.1, .04, 'foeb'); flat(m)
    m = Mesh('Eye'); print_card(m, [(-.5, .1), (.5, .1), (1.05, .7), (1.25, 1.35), (1.05, 2.0), (.5, 2.6), (-.5, 2.6), (-1.05, 2.0), (-1.25, 1.35), (-1.05, .7)], 'eye', 2.7, 2.7, .5); m.tube([(0, 0, 2.7), (0, 0, 14)], .04, 'FoldLine', NAVY, 6, False); flat(m)
    m = Mesh('Roll'); n = 26; R = 2.7     # a scroll as wide as the road, face to the reader
    for i in range(n): a, b = 2 * PI * i / n, 2 * PI * (i + 1) / n; quad(m, [(R * math.cos(a), -4.6, R * math.sin(a)), (R * math.cos(a), 4.6, R * math.sin(a)), (R * math.cos(b), 4.6, R * math.sin(b)), (R * math.cos(b), -4.6, R * math.sin(b))], U, 'FoldPaint', ((.52, .30, .78), (.60, .38, .86))[i % 2])
    for z, s in ((-4.62, 1), (4.62, -1)): u, v, du, dv = uv('2roll'); ring = [(R * math.cos(2 * PI * i / 40), R * math.sin(2 * PI * i / 40)) for i in range(40)][::s]; m.add([(a, z, b) for a, b in ring], [list(range(40))], [[(u + du * (.5 + s * a / R * .5), v + dv * (.5 + b / R * .5)) for a, b in ring]], 'FoldPrint2', ONE); g = [(R * 1.04 * math.cos(2 * PI * i / 40), R * 1.04 * math.sin(2 * PI * i / 40)) for i in range(40)][::s]; m.add([(a, z + s * .02, b) for a, b in g], [list(range(40))], [[(0, 0)] * 40], 'FoldLine', NAVY)
    flat(m)
    # the long cat: head, one metre of body, tail and front paws; curled up she is one more card
    HD = [(-.62, .30), (-.60, .92), (-.54, 1.18), (-.20, .98), (.20, .98), (.54, 1.18), (.60, .92), (.62, .30), (.30, .04), (-.30, .04)]; m = Mesh('CatHead'); print_card(m, HD, 'cat', 1.6, 1.25, .05); flat(m)
    m = Mesh('CatBody'); plain(m, 0, 1, -.35, 0, -.06, .06, (.36, .42, .74), 'FoldPaint'); [front(m, a, a + .10, -.35, -.10, -.065, U, 'FoldPaint', (.52, .58, .90)) for a in (.2, .7)]; flat(m)
    m = Mesh('CatTail'); m.tube([(0, 0, -.2), (-.4, 0, -.1), (-.62, 0, .35), (-.45, 0, .8), (-.7, 0, 1.05)], .10, 'FoldPaint', (.36, .42, .74), 8); flat(m)
    m = Mesh('CatPaw'); [cutout(m, oval(x, -.42, .17, .2, 14), .07, (.36, .42, .74), .04) for x in (0, .42)]; [cutout(m, oval(x, -.56, .15, .07, 12), .085, WHITE, .01) for x in (0, .42)]; flat(m)
    m = Mesh('CatCurl'); cutout(m, oval(0, .5, .95, .52), .05, (.36, .42, .74), .06); [front(m, -.5 + k * .34, -.38 + k * .34, .55, .98, -.06, U, 'FoldPaint', (.52, .58, .90)) for k in range(3)]; o = len(m.v); print_card(m, [(a * .8 + .62, b * .8 + .06) for a, b in HD], 'cat', 1.28, 1.0, .09, None, .62, .06); flat(m)
    # pictures that make one picture when the page is flat
    ring = oval(-1.35, 0, .85, .85, 28); m = Mesh('PaneA'); cutout(m, ring, .04, MUST, .07); cutout(m, oval(-1.35, 0, .36, .36, 20), .06, WHITE, .05); flat(m)
    m = Mesh('PaneB'); cutout(m, [(-.55, -.2), (2.0, -.2), (2.0, .2), (-.55, .2)], .04, MUST, .07); flat(m)
    m = Mesh('PaneC'); [cutout(m, [(a, -.85), (a + .34, -.85), (a + .34, -.16), (a, -.16)], .04, MUST, .07) for a in (.95, 1.6)]; flat(m)
    m = Mesh('PaneRoof'); cutout(m, [(-1.9, 0), (1.9, 0), (0, 1.5)], .04, CORAL, .07); cutout(m, [(-1.5, -1.9), (1.5, -1.9), (1.5, 0), (-1.5, 0)], .05, CREAM_, .07); cutout(m, [(-.4, -1.9), (.4, -1.9), (.4, -.6), (-.4, -.6)], .07, TEAL_, .05); flat(m)
    m = Mesh('PaneSun'); cutout(m, star5(.86, .72), .04, MUST, .06); cutout(m, oval(0, 0, .5, .5, 20), .06, CORAL, .05); flat(m)
    for nm, polys in (('GhostKey', [oval(-1.35, 0, .85, .85, 28), [(-.5, -.2), (2.0, -.2), (2.0, .2), (-.5, .2)], [(.95, -.85), (1.29, -.85), (1.29, -.2), (.95, -.2)], [(1.6, -.85), (1.94, -.85), (1.94, -.2), (1.6, -.2)]]), ('GhostHome', [[(-1.9, 0), (1.9, 0), (0, 1.5)], [(-1.5, -1.9), (1.5, -1.9), (1.5, 0), (-1.5, 0)], [(2.35 + a, 1.5 + b) for a, b in oval(0, 0, .8, .8, 20)]])):
        m = Mesh(nm)
        for p in polys:   # a dashed outline
            for i in range(len(p)):
                a, b = p[i], p[(i + 1) % len(p)]; l = math.hypot(b[0] - a[0], b[1] - a[1]); k = max(1, int(l / .3))
                for j in range(k): q = lambda t: (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t); s, e = q((j + .1) / k), q((j + .72) / k); nx, ny = -(b[1] - a[1]) / l * .045, (b[0] - a[0]) / l * .045; m.add([(s[0] - nx, 0, s[1] - ny), (e[0] - nx, 0, e[1] - ny), (e[0] + nx, 0, e[1] + ny), (s[0] + nx, 0, s[1] + ny)], [[0, 1, 2, 3]], [U], 'FoldLine', NAVY)
        flat(m)
    m = Mesh('LockDoor'); lines(m, 0, .6, 0, 6.7, -6, 1); left(m, -6, 1, 0, 6.7, 0, cut('2lock')); right(m, -6, 1, 0, 6.7, .6, cut('2lock')); front(m, 0, .6, 0, 6.7, -6, U, 'FoldPaint', DTEAL); back(m, 0, .6, 0, 6.7, 1, U, 'FoldPaint', DTEAL); top(m, 0, .6, -6, 1, 6.7, U, 'FoldPaint', TEAL_); flat(m)
    m = Mesh('Plank'); block(m, dict(name='Stair', look='deck', x0=0, x1=6.8, y0=-.3, y1=0, z0=-1.5, z1=1.5)); flat(m)
    m = Mesh('Pedal'); m.lathe((0, 0, 0), [(.86, 0), (.86, .05), (.78, .07), (0, .07)], 'FoldLine', NAVY, 24); m.lathe((0, 0, .06), [(.70, 0), (.66, .10), (0, .12)], 'FoldPaint', WHITE, 24); m.add([(a, b, .185) for a, b in star5(.4)], [list(range(10))], [[(0, 0)] * 10], 'FoldPaint', MUST); flat(m)
    m = Mesh('Pin'); m.tube([(0, 0, -.9), (0, 0, 0)], .06, 'FoldLine', NAVY, 6); m.ball((0, 0, .3), .42, 'FoldPaint', (.52, .30, .78), 16); [m.ball((q * .17, -.36, .36), .12, 'FoldPaint', WHITE, 8) for q in (-1, 1)]; [m.ball((q * .17, -.46, .35), .055, 'FoldLine', NAVY, 6) for q in (-1, 1)]; m.lathe((0, 0, .66), [(.20, 0), (.24, .12), (0, .16)], 'FoldPaint', MUST, 12); flat(m)
    m = Mesh('LampCart'); m.box((0, 0, .35), (1.2, 1.0, .3), 'FoldPaint', CORAL, .04); [m.lathe((x, z, .2), [(0, -.06), (.2, -.06), (.2, .06), (0, .06)], 'FoldLine', NAVY, 12, 'z' if False else None) for x in (-.45, .45) for z in (-.5, .5)]; m.tube([(0, 0, .5), (0, 0, 1.4)], .06, 'FoldLine', NAVY, 6); m.lathe((0, 0, 1.4), [(0, 0), (.42, .05), (.42, .75), (.30, .95), (0, .95)], 'FoldPaint', MUST, 14); m.ball((0, .30, 1.8), .30, 'FoldGlow', (1, .93, .66), 12); flat(m)


if __name__ == '__main__':
    what = sys.argv[sys.argv.index('--') + 1]; dict(night=night, house=house, roof=roofs, bits2=bits2)[what](); close(dict(night='SideNight', house='SideHouse', roof='SideRoof', bits2='SideBits2')[what])
