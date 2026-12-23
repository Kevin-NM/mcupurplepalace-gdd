# The other three stages of level 07, cut from the same paper as customs.py: baggage hall in the rain, transit lounge at night, apron at dawn. Pets and the globe's snow and blossom too.
# blender -b -P customs_sets.py -- sets      writes CustomsSets.fbx into the current folder. Every layer stands on z = 0 at its own hinge, so the game can fold it like a pop-up book.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from customs import *
INDIGO = (.16, .19, .42); DUSK = (.27, .27, .56); LAMP = (1, .74, .36); STEEL = (.55, .62, .70); MOSS = (.34, .56, .36); PEACH = (.98, .72, .56); LILAC = (.68, .58, .84)


def ropes(m, posts, runs, col):
    for x, y in posts: m.lathe((x, y, 0), [(0, 0), (.28, 0), (.29, .05), (.10, .12), (.045, .16), (.045, 1.22), (.09, 1.24), (.09, 1.32), (0, 1.40)], 'Brass', GOLD, 14)
    for a, b in runs:
        for p, q in zip(posts[a:b], posts[a + 1:b]): m.tube([(p[0] + (q[0] - p[0]) * u, p[1] + (q[1] - p[1]) * u, 1.18 - .30 * math.sin(PI * u)) for u in np.linspace(0, 1, 12)], .045, 'Cloth', col, 8)
QUEUE = [(1.6, 3.2), (3.0, 4.0), (4.4, 4.8), (5.8, 5.6), (7.2, 6.4), (3.4, 2.5), (4.8, 3.3), (6.2, 4.1), (7.6, 4.9)]


def star(x, z, r, k=.45, n=5, a0=PI / 2): return [((r if i % 2 == 0 else r * k) * math.cos(a0 + PI * i / n) + x, (r if i % 2 == 0 else r * k) * math.sin(a0 + PI * i / n) + z) for i in range(2 * n)]
def cloud(x, z, k): return spline([(x - 1.1 * k, z - .3 * k), (x - 1.2 * k, z), (x - .75 * k, z + .22 * k), (x - .35 * k, z + .52 * k), (x + .25 * k, z + .50 * k), (x + .6 * k, z + .22 * k), (x + 1.1 * k, z + .12 * k), (x + 1.2 * k, z - .18 * k), (x + .9 * k, z - .34 * k), (x, z - .30 * k)])


# ---------- 2: baggage hall ----------
def baggage():
    m = Mesh('BagWall'); W = (.46, .62, .70); Y = 0
    # one long wall with a strip of rainy windows, a mustard band below and three rubber-curtained hatches
    card(m, rect(0, .95, 26, 1.9, 0), Y, (.90, .66, .28), t=.3, grad=.08); card(m, rect(0, 1.98, 26, .16, 0), Y - .08, WHITE, t=.3, rim=0)
    for x in (-12, -7.2, -2.4, 2.4, 7.2, 12): card(m, rect(x, 4.0, .8, 4.0, 0), Y - .10, W, t=.2); card(m, rect(x, 3.9, .30, 3.2), Y - .14, (.62, .76, .80), t=.03)
    card(m, rect(0, 6.75, 26, 1.9, 0), Y, W, t=.25, grad=.10); card(m, rect(0, 2.32, 26, .60, 0), Y, W, t=.25, grad=.04)
    for x in (-9.6, -4.8, 0, 4.8, 9.6):
        for k in (-1, 0, 1): card(m, rect(x + k * 1.05, 4.2, .08, 3.4, 0), Y + .05, WHITE, t=.06, rim=0)
        card(m, rect(x, 4.55, 4.0, .08, 0), Y + .04, WHITE, t=.06, rim=0); card(m, stroke([(x - 2.0, 2.66), (x + 2.0, 2.66)], .09), Y - .12, WHITE, t=.16, rim=.01)
    for x in (-8.4, -1.4): card(m, rect(x, 1.05, 2.3, 1.7), Y - .10, (.24, .28, .36), t=.06); [m.box((x - .95 + k * .27, Y - .15, 1.02), (.24, .03, 1.5), 'Cloth', (.16, .20, .30) if k % 2 else (.22, .27, .40), .01, rot=(0, 0, .06 * (k % 3 - 1))) for k in range(8)]; card(m, rect(x, 2.02, 2.7, .30), Y - .20, CORAL, t=.1)
    for x in range(-12, 13): card(m, soft([(x + .02, 1.62), (x + .42, 1.62), (x + .72, 1.86), (x + .32, 1.86)], 0), Y - .11 if abs(x + 8.2) > 1.6 and abs(x + 1.2) > 1.6 else Y + .3, NAVY, t=.01, rim=0)
    done(m, still=True)
    m = Mesh('BagSide')  # side walls with big luggage pictures
    for q in S:
        m.xf.append(lambda p, q=q: (q * (10.9 + p[1]), -7.6 - q * p[0], p[2]))
        card(m, rect(0, 3.7, 16, 7.6, 0), 0, W, t=.1, rim=.04, grad=.12); card(m, rect(0, .95, 16, 1.9, 0), -.06, (.90, .66, .28), t=.05)
        for x, col in ((-4.4, CORAL), (-.6, AQUA), (3.2, LILAC)):
            card(m, rect(x, 3.6, 2.4, 2.2), -.10, WHITE, t=.05); card(m, rect(x, 3.5, 1.5, 1.1), -.16, col, t=.05); card(m, stroke([(x - .3, 4.1), (x - .26, 4.38), (x + .26, 4.38), (x + .3, 4.1)], .06), -.15, col, t=.04, rim=.01); [card(m, rect(x + k * .45, 3.5, .14, 1.08), -.20, WHITE, t=.02, rim=0) for k in S]
        m.xf.pop()
    done(m, still=True)
    m = Mesh('BagBelt')  # the carousel: a stadium of plates on a corrugated drum
    A, B = 4.4, 1.35; path = [(A * math.copysign(abs(math.cos(t)) ** .55, math.cos(t)), B * math.copysign(abs(math.sin(t)) ** .8, math.sin(t))) for t in np.linspace(0, 2 * PI, 73)[:-1]]
    pts = [Vector(p) for p in path]; n = len(pts)
    for i in range(n):
        a, b = pts[i], pts[(i + 1) % n]; o = lambda p, r: p + p.normalized() * r if r else p; ca, cb, ia, ib = o(a, .48), o(b, .48), o(a, -.48), o(b, -.48); L_ = (cb - ca).length
        m.add([(ca[0], ca[1], .74), (cb[0], cb[1], .74), (ib[0], ib[1], .80), (ia[0], ia[1], .80)], [[0, 1, 2, 3]], [[(0, 0), (.1, 0), (.1, .2), (0, .2)]], 'Cloth', (.15, .17, .23) if i % 2 else (.21, .24, .32))
        m.add([(ca[0], ca[1], .02), (cb[0], cb[1], .02), (cb[0], cb[1], .72), (ca[0], ca[1], .72)], [[0, 1, 2, 3]], [[(i * .5, 0), (i * .5 + .5, 0), (i * .5 + .5, 1), (i * .5, 1)]], 'Corr', (1, 1, 1)); m.add([(ia[0], ia[1], .79), (ib[0], ib[1], .79), (ib[0] * .96, ib[1] * .94, 1.12), (ia[0] * .96, ia[1] * .94, 1.12)], [[0, 1, 2, 3]], [[(0, 0), (.2, 0), (.2, .2), (0, .2)]], 'Paper', SUN if (i // 3) % 2 else NAVY)
    m.tube([(p[0] * 1.115, p[1] * 1.37, .74) for p in path] + [(path[0][0] * 1.115, path[0][1] * 1.37, .74)], .055, 'Brass', GOLD, 8, False)
    inner = [(p[0] * .87, p[1] * .62) for p in path]; m.add([(x, y, 1.12) for x, y in inner], [list(range(len(inner)))], [[(x * .4, y * .4) for x, y in inner]], 'Paper', AQUA)
    for x, h in ((-2.4, .9), (-.2, 1.15), (2.2, .85)):  # potted fronds in the middle of the ring
        m.lathe((x, 0, 1.1), [(0, 0), (.24, 0), (.32, .36), (.28, .38), (0, .34)], 'Paper', CORAL, 16)
        for k in range(9): a = k * 2.4; m.tube([(x, 0, 1.42), (x + .22 * h * math.cos(a), .22 * h * math.sin(a), 1.42 + .75 * h), (x + .55 * h * math.cos(a), .5 * h * math.sin(a), 1.42 + .55 * h)], [.05, .075, .006], 'Paper', [LEAF, MOSS, (.18, .46, .32)][k % 3], 5)
    m.build()
    m = Mesh('BagSign'); m.box((0, 0, 5.15), (3.7, .16, .92), 'Plain', (.10, .14, .22), .05); m.box((0, -.09, 5.15), (3.5, .03, .76), 'Paper', SUN, .02); [m.tube([(q * 1.5, 0, 5.6), (q * 1.5, 0, 6.9)], .04, 'Brass', GOLD, 8) for q in S]; card(m, rect(-1.28, 5.12, .62, .42), -.12, NAVY, t=.02, rim=0); card(m, stroke([(-1.42, 5.33), (-1.40, 5.42), (-1.16, 5.42), (-1.14, 5.33)], .035), -.12, NAVY, t=.02, rim=0); m.build()
    m = Mesh('BagFront'); ropes(m, QUEUE, ((0, 5), (5, 9)), (.95, .66, .16))
    for x, y, c in ((-7.6, 5.4, CORAL), (8.9, 8.6, AQUA)):  # trolleys
        for q in S: m.tube([(x + q * .5, y + .5, .18), (x + q * .5, y + .55, 1.25), (x + q * .5, y + .75, 1.35)], .045, 'Brass', (.75, .78, .84), 8); m.tube([(x + q * .5, y - .7, .16), (x + q * .5, y + .55, .18)], .045, 'Brass', (.75, .78, .84), 8); m.ball((x + q * .5, y - .6, .09), .09, 'Plain', DARK, 12); m.ball((x + q * .5, y + .45, .09), .09, 'Plain', DARK, 12)
        m.tube([(x - .5, y + .75, 1.35), (x + .5, y + .75, 1.35)], .06, 'Cloth', c, 8); m.box((x, y - .1, .2), (1.02, 1.25, .06), 'Plain', (.75, .78, .84), .01); m.box((x, y - .05, .58), (.92, .7, .68), 'Kraft', (.86, .60, .38), .05); m.box((x - .1, y, 1.08), (.7, .55, .32), 'Paper', c, .05)
    for x, y in ((-5.2, 4.6), (6.4, 9.4)):  # buckets under the leaks
        m.lathe((x, y, 0), [(0, 0), (.26, 0), (.36, .52), (.38, .54), (.34, .52), (.25, .10), (0, .10)], 'Shiny', (.30, .56, .80), 20); m.lathe((x, y, .36), [(0, 0), (.30, 0)], 'Shiny', (.62, .84, .96), 20)
    x, y = -4.0, 5.6; [card(m, soft([(x - .42, .02), (x + .42, .02), (x + .24, 1.15), (x - .24, 1.15)], 1), y + q * .22, SUN, t=.03) for q in S]; card(m, spline([(x, .92), (x + .16, .62), (x + .10, .42), (x - .10, .42), (x - .16, .62)]), y - .26, (.20, .52, .80), t=.02, rim=0)
    m.lathe((9.6, 5.2, 0), [(0, 0), (.34, 0), (.36, .9), (.33, .9), (.31, .06), (0, .06)], 'Kraft', (.62, .40, .26), 20)
    for k, c in enumerate((CORAL, SUN, AQUA, LILAC)): a = k * 1.6; m.tube([(9.6 + .12 * math.cos(a), 5.2 + .12 * math.sin(a), .1), (9.6 + .26 * math.cos(a), 5.2 + .26 * math.sin(a), 1.25)], [.03, .09], 'Cloth', c, 8); m.tube([(9.6 + .26 * math.cos(a), 5.2 + .26 * math.sin(a), 1.25), (9.6 + .28 * math.cos(a), 5.2 + .28 * math.sin(a), 1.45), (9.6 + .36 * math.cos(a), 5.2 + .36 * math.sin(a), 1.46)], .022, 'Plain', DARK, 6)
    m.build()


# ---------- 3: transit lounge ----------
def lounge():
    m = Mesh('NightWall'); Y = 0; R = 2.75; cx, cz = -1.0, 3.75
    arc = [(cx + R * math.cos(t), cz + R * math.sin(t)) for t in np.linspace(PI / 2, -PI / 2, 40)]; crc = [(cx - R * math.cos(t), cz + R * math.sin(t)) for t in np.linspace(-PI / 2, PI / 2, 40)]
    card(m, [*arc, (cx, 0), (13, 0), (13, 7.6), (cx, 7.6)], Y, INDIGO, t=.25, rim=.0, grad=.25); card(m, [(cx, 7.6), (-13, 7.6), (-13, 0), (cx, 0), *crc], Y, INDIGO, t=.25, rim=.0, grad=.25)
    [card(m, stroke([(cx + (R + .02) * math.cos(t), cz + (R + .02) * math.sin(t)) for t in np.linspace(a0, a0 + PI, 34)], .17), Y - .14, (.90, .78, .56), t=.16, rim=.0) for a0 in (0, PI)]
    for a in range(3): t = a * PI / 3 + PI / 2; card(m, stroke([(cx - R * math.cos(t), cz - R * math.sin(t)), (cx + R * math.cos(t), cz + R * math.sin(t))], .045), Y + .03, (.80, .68, .50), t=.05, rim=0)
    card(m, rect(0, .55, 26, 1.1, 0), Y - .06, DUSK, t=.2, grad=.1); card(m, rect(0, 1.12, 26, .10, 0), Y - .12, (.90, .78, .56), t=.2, rim=0)
    r = random.Random(5)
    for k in range(34):
        x, z = r.uniform(-11.5, 11.5), r.uniform(1.6, 7.0)
        if (x - cx) ** 2 + (z - cz) ** 2 < 10.5 or 1.3 < x < 7.4 and 2.0 < z < 5.0: continue
        card(m, star(x, z, r.uniform(.07, .17), .42), Y - .05, (1, .88, .56) if k % 3 else (.72, .78, 1), t=.02, rim=.008)
    for x, w in ((-8.6, 3.0), (9.3, 2.4)):  # shelves of books, cups and plants
        for z in (2.2, 3.5): m.box((x, Y - .34, z), (w, .5, .08), 'Wood', (.52, .28, .18), .01)
        for k in range(int(w / .19)): h = .42 + .22 * r.random(); m.box((x - w / 2 + .12 + k * .19, Y - .34, 2.25 + h / 2), (.15, .34, h), 'Paper', [CORAL, SUN, AQUA, ROSE, LILAC, CUT][r.randrange(6)], .01, rot=(0, r.uniform(-.06, .06), 0))
        for k in range(3): m.lathe((x - w / 2 + .5 + k * (w - 1) / 2, Y - .34, 3.54), [(0, 0), (.16, 0), (.20, .30), (.17, .30), (0, .26)], 'Shiny', [AQUA, CORAL, SUN][k], 16)
    done(m, still=True)
    m = Mesh('NightSide')
    for q in S:
        m.xf.append(lambda p, q=q: (q * (10.9 + p[1]), -7.6 - q * p[0], p[2])); card(m, rect(0, 3.7, 16, 7.6, 0), 0, INDIGO, t=.1, rim=.04, grad=.25); card(m, rect(0, .55, 16, 1.1, 0), -.06, DUSK, t=.05)
        for x, c in ((-4, .9), (0, 1.2), (4, .8)): card(m, cloud(x, 4.2 + .4 * c, c), -.12, (.42, .42, .72), t=.04); card(m, star(x + .9 * c, 5.4 + .3 * c, .24, .42), -.14, (1, .88, .56), t=.03)
        m.xf.pop()
    done(m, still=True)
    m = Mesh('NightMid')  # sofas with folded blankets, a tea stand
    for x, col in ((-7.6, (.46, .34, .62)), (-3.9, (.30, .42, .66)), (7.4, (.46, .34, .62))):
        m.box((x, 0, .34), (2.7, 1.15, .42), 'Cloth', col, .12); m.box((x, .52, .86), (2.7, .28, .95), 'Cloth', col, .12, rot=(-.10, 0, 0)); [m.box((x + q * 1.36, 0, .60), (.28, 1.15, .72), 'Cloth', col, .10) for q in S]; m.box((x - .5, -.12, .60), (.62, .5, .20), 'Cloth', (.95, .86, .70), .08, rot=(.2, 0, .3)); m.box((x + .62, -.18, .60), (.8, .78, .10), 'Cloth', CORAL if x > -5 else SUN, .03)
    x = 1.2; m.box((x, .4, .55), (2.6, .8, 1.1), 'Kraft', (.66, .42, .30), .04); m.box((x, .4, 1.13), (2.8, .95, .08), 'Wood', (.60, .32, .20), .02); corr(m, (x - 1.3, -.01), (x + 1.3, -.01), .12, .12)
    m.lathe((x - .7, .4, 1.17), [(0, 0), (.26, 0), (.33, .16), (.28, .38), (.12, .44), (0, .46)], 'Shiny', CORAL, 20); m.tube([(x - .42, .4, 1.36), (x - .22, .4, 1.42), (x - .14, .4, 1.60)], [.06, .05, .04], 'Shiny', CORAL, 8); [m.lathe((x + .1 + k * .36, .3, 1.17), [(0, 0), (.10, 0), (.13, .20), (.11, .20), (0, .17)], 'Shiny', CUT, 14) for k in range(3)]
    m.build()
    m = Mesh('NightLamps')  # hanging paper lanterns, a moon and stars on strings
    for x, y, z, k in ((-5.8, 0, 5.3, 1), (-2.9, 1.0, 5.75, .8), (2.0, 0, 5.75, .85), (7.9, .6, 5.35, 1)):
        m.tube([(x, y, z + .5 * k), (x, y, 7)], .012, 'Plain', CUT, 5); m.ball((x, y, z), (.52 * k, .52 * k, .44 * k), 'Glow', LAMP, 20); [m.tube([(x + math.sqrt(max(.01, 1 - (h / .46) ** 2)) * .525 * k * math.cos(t), y + math.sqrt(max(.01, 1 - (h / .46) ** 2)) * .525 * k * math.sin(t), z + h * k) for t in np.linspace(0, 2 * PI, 22)], .010, 'Paper', (.80, .42, .16), 4, False) for h in (-.32, -.16, 0, .16, .32)]; m.lathe((x, y, z + .40 * k), [(0, 0), (.18 * k, 0), (.16 * k, .09), (0, .1)], 'Paper', CORAL, 14)
    for x, y, z, s in ((-7.7, 0, 4.7, .3), (-4.4, .8, 4.6, .24), (.4, .5, 5.2, .22), (5.6, 1, 5.5, .28), (9.3, 0, 4.5, .3)): m.tube([(x, y, z + s), (x, y, 7)], .008, 'Plain', CUT, 4); card(m, star(x, z, s, .45), y, (1, .86, .42), t=.05, rim=.02)
    m.build()
    m = Mesh('NightFront'); ropes(m, QUEUE, ((0, 5), (5, 9)), (.36, .40, .78)); m.build()
    m = Mesh('Screen')  # folding screen that catches shadows in the blackout
    for k in range(4): m.xf.append(lambda p, k=k: (-2.4 + k * 1.6 + .8 + p[0] * .985, .16 * (1 if k % 2 else -1) * p[0] / .8 + p[1], p[2])); m.box((0, 0, 1.95), (1.58, .05, 3.5), 'Paper', (.98, .95, .88), .01); [m.box((q * .77, -.01, 1.95), (.07, .09, 3.6), 'Wood', (.50, .27, .17), .01) for q in S]; [m.box((0, -.01, z), (1.56, .09, .08), 'Wood', (.50, .27, .17), .01) for z in (.2, 3.72)]; m.xf.pop()
    m.build(False)
    m = Mesh('NightMoon'); card(m, ell(0, 0, 1.25, 1.25, 48), 0, (1, .93, .70), 'Glow', t=.1, rim=.05, grad=.05); [card(m, ell(x, z, r_, r_ * .9, 20), -.02, (.93, .82, .56), 'Glow', t=.01, rim=0, grad=.05) for x, z, r_ in ((-.45, .35, .26), (.35, .55, .16), (.40, -.35, .32), (-.35, -.55, .17))]; done(m)
    m = Mesh('NightTown'); [card(m, [(-20, -1), (20, -1)] + [(20 - k * 1.0, h + 1.2 * math.sin(k * .37 + s) + .6 * math.sin(k * .9)) for k in range(41)], y, c, t=.1, rim=.04) for y, c, h, s in ((2.2, (.20, .22, .46), 2.0, 1), (.8, (.13, .15, .34), .9, 4))]
    r = random.Random(9); [card(m, rect(r.uniform(-10, 9), r.uniform(-.2, 1.2), .10, .13, 0), .74, LAMP, 'Glow', t=.01, rim=0, grad=0) for _ in range(46)]; done(m)


# ---------- 4: apron ----------
def apron():
    m = Mesh('Jet'); X = 0  # a big paper airliner seen from the side, bear ears on the tail, nose to the right
    body = spline([(-7.6, 3.1), (-6.6, 1.75), (-3.0, 1.35), (4.6, 1.35), (7.2, 2.0), (8.2, 2.75), (7.6, 3.55), (5.6, 4.3), (-4.4, 4.35), (-7.0, 3.95)])
    card(m, soft([(-7.4, 3.8), (-4.6, 4.1), (-6.4, 7.4), (-7.9, 7.4)], 1), .35, CORAL, t=.16, rim=.06); card(m, ell(-7.05, 6.3, .55, .50), .33, SUN, t=.02, rim=.03); [card(m, ell(-7.05 + q * .40, 6.76, .20, .20), .34, SUN, t=.02, rim=.03) for q in S]; [card(m, ell(-7.05 + q * .19, 6.36, .06, .08, 12), .30, DARK, t=.01, rim=0) for q in S]; card(m, ell(-7.05, 6.20, .09, .06, 12), .30, DARK, t=.01, rim=0)
    card(m, body, 0, WHITE, t=.4, rim=.07, grad=.12); card(m, stroke([(-7.1, 2.55), (-3, 2.25), (4.5, 2.25), (7.9, 2.6)], .22), -.05, CORAL, t=.03, rim=0); card(m, stroke([(-7.0, 2.22), (-3, 1.92), (4.5, 1.92), (7.7, 2.3)], .07), -.05, SUN, t=.03, rim=0)
    for k in range(14):
        x = -5.0 + k * .74
        if 2.3 < x < 3.9: continue
        card(m, rect(x, 3.35, .40, .52), -.06, (.24, .44, .64), t=.03, rim=.03)
    card(m, soft([(5.7, 3.35), (7.3, 3.2), (6.75, 3.9), (5.8, 4.0)], 1), -.06, (.24, .44, .64), t=.03, rim=.03); card(m, rect(3.1, 2.78, 1.05, 1.9), -.08, (.30, .24, .34), t=.03, rim=.05); card(m, rect(3.85, 2.78, .5, 1.86), -.14, WHITE, t=.05, rim=.03)
    card(m, soft([(-1.8, 2.1), (1.6, 2.1), (-1.6, -.1 + .5), (-4.4, .4)], 1), -1.0, (.82, .86, .92), t=.12, rim=.05); m.lathe((-.6, -.9, 1.15), [(0, 0), (.50, 0), (.62, .3), (.60, 1.5), (.42, 1.7), (0, 1.7)], 'Paper', AQUA, 26, axis=(-1, 0, 0)); m.lathe((-.58, -.9, 1.15), [(0, .0), (.44, .0)], 'Plain', DARK, 26, axis=(1, 0, 0))
    for x in (-2.0, 5.2): m.tube([(x, 0, 1.4), (x, -.1, .4)], .09, 'Brass', (.7, .72, .78), 8); [m.lathe((x + q * .22, -.32, .36), [(0, 0), (.30, 0), (.36, .05), (.36, .2), (.30, .25), (0, .25)], 'Plain', DARK, 20, axis=(0, 1, 0)) for q in S]
    done(m, still=True)
    m = Mesh('Stairs')  # rolled up to the door
    for k in range(8): m.box((0, -.35 - k * .34, 1.62 - k * .215), (1.15, .36, .10), 'Paper', CORAL if k % 2 else CUT, .02); m.box((0, -.35 - k * .34, (1.62 - k * .215) / 2 - .06), (1.02, .30, max(.05, 1.52 - k * .215)), 'Kraft', (.80, .56, .36), .01)
    for q in S: m.tube([(q * .60, -.2, 1.65), (q * .60, -.2, 2.5), (q * .60, -2.8, .95), (q * .60, -2.8, .1)], .045, 'Brass', GOLD, 8)
    m.build()
    m = Mesh('ApronBack')  # hills, control tower, windsock, hangar
    for y, col, a, h, s in ((9, (.52, .48, .70), 3.6, .7, 1), (6, (.62, .60, .72), 2.6, .5, 4), (3.4, (.52, .66, .52), 1.6, .35, 2)): card(m, [(30, -1)] + [(30 * (1 - 2 * k / 40), a + h * math.sin(k * .55 + s) + .8 * math.sin(k * .23 + s * 2)) for k in range(41)] + [(-30, -1)], y, col, t=.2, rim=.06)
    T = 11.0; card(m, soft([(T - .55, 0), (T + .55, 0), (T + .38, 4.6), (T - .38, 4.6)], 1), 2.4, WHITE, t=.2, rim=.05); card(m, soft([(T - .8, 4.6), (T + .8, 4.6), (T + 1.25, 6.0), (T - 1.25, 6.0)], 1), 2.2, AQUA, t=.2, rim=.05); card(m, rect(T, 6.2, 2.8, .36), 2.1, CORAL, t=.2, rim=.05); card(m, stroke([(T, 6.3), (T, 7.6)], .05), 2.2, WHITE, t=.1); [card(m, rect(T - .75 + k * .5, 5.3, .36, .7), 2.1, (.98, .86, .56), 'Glow', t=.02, rim=.02) for k in range(4)]
    hang = [(-13.6, 0), (-8.6, 0), (-8.6, 2.6)] + [(-11.1 + 2.5 * math.cos(t), 2.6 + 1.3 * math.sin(t)) for t in np.linspace(0, PI, 20)][1:-1] + [(-13.6, 2.6)]; card(m, hang, 2.6, LILAC, t=.2, rim=.06); card(m, rect(-11.1, 1.3, 3.8, 2.5), 2.5, (.42, .36, .58), t=.05); [card(m, rect(-12.6 + k * .75, 1.3, .06, 2.4, 0), 2.44, (.62, .54, .78), t=.02, rim=0) for k in range(5)]
    done(m, still=True)
    m = Mesh('Sock'); m.tube([(0, 0, 0), (0, 0, 4.2)], .06, 'Brass', (.75, .78, .84), 8); [m.tube([(.05 + k * .42, 0, 4.0 - k * .05), (.47 + k * .42, 0, 3.95 - k * .05)], [.34 - k * .05, .29 - k * .05], 'Cloth', CORAL if k % 2 == 0 else WHITE, 14, False) for k in range(5)]; m.build()
    m = Mesh('ApronFront')  # cones, carpet, carnival poles with bunting
    m.grid((-1.0, .6, .02), (2.2, 0, 0), (0, 11, 0), 4, 12, 'Cloth', (.80, .16, .24)); [m.box((x, 6.1, .03), (.08, 11, .02), 'Paper', SUN, .002) for x in (-.96, 1.16)]
    m.build(); m = Mesh('ApronCones')
    for x, y in QUEUE[:5] + QUEUE[5:] + [(-3.6, 4.2), (-5.6, 5.0), (-7.8, 6.0)]:
        m.box((x, y, .04), (.56, .56, .07), 'Paper', CORAL, .02); m.lathe((x, y, .07), [(.21, 0), (.155, .30)], 'Paper', CORAL, 18); m.lathe((x, y, .37), [(.155, 0), (.115, .20)], 'Paper', WHITE, 18); m.lathe((x, y, .57), [(.115, 0), (.05, .32), (0, .33)], 'Paper', CORAL, 18)
    m.build(); m = Mesh('ApronPoles')
    poles = [(-9.6, 7.0), (-4.9, 9.4), (4.9, 9.4), (9.8, 7.0)]
    for k, (x, y) in enumerate(poles): m.tube([(x, y, 0), (x, y, 6.6)], .08, 'Paper', [CORAL, AQUA, SUN, LILAC][k], 10); m.ball((x, y, 6.7), .18, 'Shiny', GOLD, 14)
    for (a, b), n in (((poles[0], poles[1]), 11), ((poles[1], poles[2]), 20), ((poles[2], poles[3]), 11)):
        P = lambda u: (a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u, 6.45 - .9 * math.sin(PI * u)); m.tube([P(k / 24) for k in range(25)], .014, 'Plain', CUT, 5)
        for k in range(n):
            p, q = Vector(P((k + .12) / n)), Vector(P((k + .88) / n)); d = Vector((0, 0, -.56)); c = [CORAL, SUN, AQUA, ROSE, LEAF, LILAC][k % 6]; m.add([p, q, (p + q) / 2 + d], [[0, 1, 2], [2, 1, 0]], [[(0, 0), (.3, 0), (.15, .4)]] * 2, 'Paper', c)
    m.build()
    m = Mesh('BoardLegs'); [m.tube([(4.40 + q * 2.3, 8.16, 0), (4.40 + q * 2.3, 8.16, 2.5)], .09, 'Brass', GOLD, 10) for q in S]; [m.box((4.40 + q * 2.3, 8.16, .06), (.9, .9, .12), 'Kraft', (.7, .46, .3), .03) for q in S]
    for x, z, c in ((1.95, 5.1, CORAL), (2.45, 5.5, SUN), (6.5, 5.5, AQUA), (6.95, 5.05, ROSE)): m.ball((x, 8.1, z), (.36, .36, .44), 'Shiny', c, 18); m.tube([(x, 8.1, z - .44), (x * .8 + .88, 8.1, 4.4)], .010, 'Plain', CUT, 4)
    m.build()


# ---------- pets, in the same layers as the travellers ----------
def pets():
    def face(m, x, z, r=.045, y=-.13): [card(m, ell(q * x, z, r, r * 1.35, 14), y, DARK, rim=0, t=.004, grad=0) for q in S]; [card(m, ell(q * x + r * .3, z + r * .5, r * .36, r * .36, 8), y - .008, (1, 1, 1), rim=0, t=.002, grad=0) for q in S]; [card(m, ell(q * x * 1.9, z - .07, .05, .03, 12), y + .004, (.99, .46, .40), rim=0, t=.003, grad=0) for q in S]
    p = Mesh('Pet0'); card(p, ell(0, .30, .30, .28, 30), 0, (1, .84, .30)); [card(p, spline([(q * .20, .36), (q * .42, .30), (q * .36, .14), (q * .20, .20)]), -.04, (.98, .74, .20)) for q in S]; card(p, soft([(-.06, .32), (.06, .32), (0, .24)], 1), -.10, (.95, .48, .14), t=.02, rim=.006); [card(p, stroke([(q * .10, .04), (q * .10, 0), (q * .16, -.0)], .018), -.05, (.95, .48, .14), rim=0, t=.01) for q in S]; [card(p, ell(x, .60, .03, .08, 12), .01, (1, .84, .30), rim=.006, t=.015) for x in (-.05, .04)]; face(p, .11, .38); done(p)
    p = Mesh('Pet1'); card(p, spline([(-.48, .10), (-.42, .34), (-.16, .54), (.16, .54), (.42, .34), (.48, .10)]), 0, (.30, .58, .34)); [card(p, star(x, z, r_, .8, 3, .5), -.04, (.52, .74, .40), rim=.006, t=.012) for x, z, r_ in ((-.20, .30, .10), (.02, .38, .11), (.24, .28, .10))]; card(p, ell(0, .13, .22, .19, 26), -.08, (.70, .84, .46)); [card(p, ell(q * .36, .04, .12, .07, 16), -.04, (.70, .84, .46), rim=.010, t=.02) for q in S]; face(p, .09, .17, .035, -.17); mouth(p, .09, .05, y=-.165); done(p)
    p = Mesh('Pet2'); [card(p, ell(q * .19, .54, .09, .09, 18), .01, (.86, .60, .36)) for q in S]; card(p, spline(sym([(0, 0), (.26, .02), (.36, .22), (.28, .46), (0, .56)])), 0, (.93, .72, .46)); card(p, spline(sym([(0, .03), (.17, .05), (.22, .20), (.12, .30), (0, .30)])), -.05, WHITE, rim=.004, t=.01); card(p, ell(0, .30, .03, .022, 10), -.10, ROSE, rim=0, t=.01); [card(p, ell(q * .12, .16, .055, .04, 12), -.08, (.93, .72, .46), rim=.006, t=.02) for q in S]; face(p, .12, .37); done(p)
    p = Mesh('Pet3'); card(p, ell(0, .30, .37, .32, 34), .02, (.66, .86, .96), rim=.022); card(p, [(.33 * math.cos(t), .30 + .27 * math.sin(t)) for t in np.linspace(PI, 2 * PI, 22)] + [(.33 * math.cos(t), .34 + .03 * math.sin(3 * t)) for t in np.linspace(0, PI, 12)], -.03, (.36, .68, .90), rim=0, t=.01); card(p, spline([(-.20, .26), (-.04, .37), (.13, .29), (.13, .19), (-.04, .14)]), -.07, (.98, .48, .20), rim=.010, t=.02); card(p, soft([(.11, .24), (.26, .36), (.24, .24), (.26, .12)], 1), -.06, (.98, .62, .24), rim=.008, t=.015); card(p, ell(-.09, .28, .028, .036, 12), -.11, DARK, rim=0, t=.003); card(p, stroke([(-.24, .60), (.24, .60)], .035), -.05, WHITE, rim=.008, t=.02); done(p)


def globe_bits():
    # winter half: paper snowflakes and white hills. summer half: blossoms and little suns. both cling to a ball of radius .56
    def stick(m, lat, lon, k, kind):
        a, b = math.radians(lat), math.radians(lon); n = Vector((math.cos(a) * math.cos(b), math.cos(a) * math.sin(b), math.sin(a))); u = n.cross(Vector((0, 0, 1))).normalized(); w = u.cross(n)
        put = lambda pts, h: [tuple(n * (.566 + h) + (u * p[0] + w * -p[1]) * k) for p in pts]
        def leaf(pts, h, col): v = put(pts, h); c = tuple(n * (.572 + h)); m.add(v + [c], [[(i + 1) % len(v), i, len(v)] for i in range(len(v))], [[(0, 0), (.05, 0), (.02, .05)]] * len(v), 'Paper', col)
        if kind == 0: leaf([((.062 if i % 2 == 0 else .022) * math.cos(PI * i / 6), (.062 if i % 2 == 0 else .022) * math.sin(PI * i / 6)) for i in range(12)], .010, (1, 1, 1))
        elif kind == 1: leaf(puffy(0, 0, .075, .055, 6, .2, 5), .006, (.90, .96, 1))
        elif kind == 2: leaf(puffy(0, 0, .055, .055, 5, .45, 6), .010, (.98, .52, .62)); leaf(ell(0, 0, .017, .017, 10), .018, SUN)
        else: leaf([((.058 if i % 2 == 0 else .036) * math.cos(PI * i / 9), (.058 if i % 2 == 0 else .036) * math.sin(PI * i / 9)) for i in range(18)], .010, SUN)
    pins = [(19, 117), (42, 147), (23, 75), (25, 28), (49, 0), (41, -86), (-13, -52), (-25, 134)]
    for name, kinds in (('GlobeSnow', (0, 1)), ('GlobeBloom', (2, 3))):
        m = Mesh(name); r = random.Random(8); n = 0; put = []
        while n < 46:
            lat, lon = r.uniform(7, 78), r.uniform(-180, 180); d = lambda a, o: math.hypot(a[0] - o[0], ((a[1] - o[1] + 180) % 360 - 180) * math.cos(math.radians(a[0])))
            if any(d((lat, lon), (abs(p[0]), p[1])) < 15 for p in pins) or any(d((lat, lon), p) < 14 for p in put): n += .02; continue
            put.append((lat, lon)); stick(m, lat, lon, r.uniform(1.1, 1.5), kinds[r.random() < .4]); n += 1
        done(m)
    m = Mesh('GlobeRing'); m.tube([(.572 * math.cos(t), .572 * math.sin(t), 0) for t in np.linspace(0, 2 * PI, 90)], .009, 'Shiny', (.90, .14, .16), 6, False); m.build(False)


if __name__ == '__main__': baggage(); lounge(); apron(); pets(); globe_bits(); finish('CustomsSets'); print('CUSTOMS DONE sets')
