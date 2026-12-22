import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campus_zones import *

# ================================================================ 7  P: a departure hall for paper planes, the globe on its roof
def suitcase(m, x, y, z, w, h, t, c, a=0., lean=0.):
    m.go((x, y, z), a); m.box((0, 0, h / 2), (w, t, h), 'Shiny', c, .10, rot=(0, lean, 0)); [m.box((q * w * .28, 0, h / 2), (.10, t + .03, h + .02), 'Cloth', cl(c, .5), .02, rot=(0, lean, 0)) for q in S]; m.tube([(-.22 * w, 0, h), (-.2 * w, 0, h + .16), (.2 * w, 0, h + .16), (.22 * w, 0, h)], .04, 'Rubber', INK, 6); m.back()
def z07():
    i = 7; m = zone(i); w, d = 21, 11; C = (.90, .86, .76); H = body(m, w, d, 2, 3.9, 'Plaster', C, SKYC, basecol=(.20, .38, .58)); Hh = H
    for k, L in m.sides(w, d):
        n = 7 if L > 12 else 3
        for f in range(2):
            for j in range(n):
                u = L * ((j + .5) / n - .5)
                if k == 0 and abs(u) < 3.2: continue
                m.window(u, f * 3.9 + 2.15, L / n * .78, 2.5, WHITE, (.56, .84, 1) if (j + k) % 3 == 0 else None, (1, 1))
    portal(m, i, board=6.0, lift=.1)
    # swept canopy of the terminal
    n = 16
    for q in S:
        for k in range(n // 2): t0, t1 = 2 * k / n, 2 * (k + 1) / n; f = lambda t: (q * (3.0 + t * 8.6), H * .62 + 1.7 * t * t); (x0, z0), (x1, z1) = f(t0), f(t1); A = [(x0, -d / 2 - 2.3 + .8 * t0, z0), (x1, -d / 2 - 2.3 + .8 * t1, z1), (x1, -d / 2, z1 + .25), (x0, -d / 2, z0 + .25)]; m.add(A, [[0, 1, 2, 3][::q], [3, 2, 1, 0][::q]], [[(0, 0), (.4, 0), (.4, 1), (0, 1)]] * 2, 'Plain', SKYC if k % 2 else WHITE)
        m.tube([(q * 4.4, -d / 2 - 1.6, 0), (q * 4.4, -d / 2 - 1.8, H * .62)], .13, 'Plain', WHITE, 10); m.tube([(q * 9.6, -d / 2 - 1.2, 0), (q * 9.6, -d / 2 - 1.5, H * .62 + 1)], .13, 'Plain', WHITE, 10); m.post((q * 4.4, -d / 2 - 1.7, 0), .25, 3); m.post((q * 9.6, -d / 2 - 1.3, 0), .25, 3)
    m.sign('board', (-7.0, -d / 2 - 1.9, 3.2), 3.6); [m.tube([(-7.0 + q * 1.5, -d / 2 - 1.8, 0), (-7.0 + q * 1.5, -d / 2 - 1.8, 2.4)], .07, 'Steel', STEELC, 8) for q in S]; m.hit((-7, -d / 2 - 1.8, 0), 3.4, .3, 3)
    # cradle, control tower, luggage
    m.lathe((0, 0, H), [(0, 0), (3.4, 0), (3.5, .2), (3.0, .5), (1.5, .8), (1.1, 1.4), (1.5, 2.0), (0, 2.0)], 'Plain', WHITE, 32); c = Vector((0, 0, H + 5.6)); m.tube([c + Vector((4.35 * math.cos(t), 0, 4.35 * math.sin(t))) for t in np.linspace(-PI * .72, PI * .28, 30)], .20, 'Brass', GOLD, 10); m.ball(c + Vector((4.35 * math.cos(PI * .28), 0, 4.35 * math.sin(PI * .28))), .34, 'Brass', GOLD, 12)
    X = 8.2; m.lathe((X, 1.6, H), [(0, 0), (1.3, 0), (1.05, .4), (.95, 4.2), (1.9, 5.2), (0, 5.2)], 'Plain', C, 16); m.lathe((X, 1.6, H + 5.2), [(1.9, 0), (2.2, 1.5)], 'CampWin', (1, .82, .46), 16); [m.tube([(X + 1.92 * math.cos(a), 1.6 + 1.92 * math.sin(a), H + 5.2), (X + 2.22 * math.cos(a), 1.6 + 2.22 * math.sin(a), H + 6.7)], .06, 'Plain', WHITE, 6) for a in np.arange(8) * PI / 4]; m.lathe((X, 1.6, H + 6.7), [(0, 0), (2.5, 0), (2.5, .22), (1.2, .7), (.2, .8), (0, .8)], 'Plain', REDP, 20); m.tube([(X, 1.6, H + 7.4), (X, 1.6, H + 9.4)], .06, 'Steel', STEELC, 6); m.ball((X, 1.6, H + 9.4), .18, 'CampLamp', (1, .3, .24), 10)
    for x, y, z, W, h, c2, a in ((7.3, -8.4, 0, 1.9, 1.5, REDP, .1), (7.2, -8.4, 1.5, 1.6, 1.1, YEL, -.15), (7.45, -8.4, 2.6, 1.3, 1.0, TEALC, .2), (7.2, -8.4, 3.6, .9, .7, WHITE, -.2), (9.3, -8.8, 0, 1.4, 1.9, (.36, .28, .60), .5), (5.6, -9.0, 0, 1.0, .9, PINKC, -.4)): suitcase(m, x, y, z, W, h, .75, c2, a)
    m.hit((7.3, -8.4, 0), 2.0, 1.0, 4.5); m.hit((9.3, -8.8, 0), 1.4, 1.0, 2); m.hit((5.6, -9, 0), 1.0, .9, 1)
    m.build(); floor_ghost(m); veil(i); F = Mesh('f'); at(i, F); bring('Customs', lambda n: n == 'Globe', 'Z07_G_Globe', 7.4 / 1.1, 0, tuple(c), F, sit=False)
    g = gadget(i, 'Ring', c)
    for k in range(3):
        a = 2 * PI * k / 3; p = c + Vector((math.cos(a) * 5.6, math.sin(a) * 5.6, .8 * math.sin(a * 2 + 1))); y = Vector((-math.sin(a), math.cos(a), .18)).normalized(); x = y.cross(Vector((0, 0, 1))).normalized(); z = x.cross(y); T = lambda u, v, w_: p + x * u + y * v + z * w_; col = (WHITE, YEL, PINKC)[k]
        for q in S: g.add([T(0, 1.5, 0), T(q * 1.05, -1.1, .25), T(q * .08, -1.1, .10)], [[0, 1, 2]], [[(.8, .1), (.95, .2), (.8, .2)]], 'Paper', col); g.add([T(0, 1.5, 0), T(q * .08, -1.1, .10), T(0, -1.1, -.42)], [[0, 1, 2]], [[(.8, .1), (.95, .2), (.8, .2)]], 'Paper', cl(col, .8))
    g.paper(); fog(i, [(-3.6, -6.4, 0, 1.2), (3.6, -6.3, 0, 1.1), (-10.6, -6.4, 0, 1.6), (10.9, -5.6, 0, 1.4), (-3.4, -3.0, H, 1.4), (4.2, -3.0, H, 1.1)]); creeper(i, 6, [[(-10, -5.6, 0), (-9.4, -5.65, 3.6), (-8, -5.65, 6), (-9, -5.65, 7.8)], [(10, -5.6, 0), (9, -5.65, 4), (7, -5.65, 6.2), (6, -5.65, 7.8)]])

# ================================================================ 8  AA: a workshop and the crane with the magnet
def z08():
    i = 8; m = zone(i); w, d = 16, 12; C = (.86, .88, .90); H = 6.4; m.wall(-w / 2, w / 2, -d / 2, d / 2, -3, H, 'Panel', C, .08, .42); m.hit((0, 0, -2), w + .3, d + .3, H + 5); m.ring4(w, d, -.6, 1.4, .14, .3, 'Slab', (.34, .38, .46)); m.ring4(w, d, 1.0, .5, .10, .24, 'Hazard', (1, 1, 1)); m.ring4(w, d, H - .2, .5, .2, .4, 'Plain', (.16, .28, .52)); m.ring4(w, d, 4.35, .30, .08, .2, 'Plain', REDP)
    k = w / 4
    for j in range(4):                                                                          # saw-tooth roof, glass to the front of each tooth
        x0 = -w / 2 + k * j; A = [(x0, H + .2), (x0 + .5, H + 2.9), (x0 + k, H + .2)]
        for y, f in ((-d / 2, 1), (d / 2, -1)): m.add([(x, y, z) for x, z in A], [[0, 2, 1][::f]], [[(0, 0), (1, 0), (.1, .7)]], 'Panel', C)
        m.add([(A[1][0], -d / 2 - .25, A[1][1]), (A[2][0], -d / 2 - .25, A[2][1]), (A[2][0], d / 2 + .25, A[2][1]), (A[1][0], d / 2 + .25, A[1][1])], [[0, 1, 2, 3]], [[(0, 0), (1.5, 0), (1.5, 4), (0, 4)]], 'RoofTile', (.18, .34, .62)); m.quad((A[0][0], d / 2, A[0][1]), (A[0][0], -d / 2, A[0][1]), (A[1][0], -d / 2, A[1][1]), (A[1][0], d / 2, A[1][1]), 'CampWin', (.60, .90, 1)); [m.tube([(A[0][0] - .02, y, A[0][1]), (A[1][0] - .02, y, A[1][1])], .06, 'Plain', WHITE, 6) for y in np.linspace(-d / 2, d / 2, 6)]; m.tube([(A[1][0], -d / 2 - .3, A[1][1]), (A[1][0], d / 2 + .3, A[1][1])], .12, 'Plain', (.16, .28, .52), 8)
    for s_, L in m.sides(w, d):
        n = 5 if L > 13 else 4
        for j in range(n):
            u = L * ((j + .5) / n - .5)
            if s_ == 0 and abs(u) < 4.6: continue
            m.window(u, 3.0, L / n * .62, 1.7, (.16, .28, .52), (.62, .92, 1) if j % 2 else None, (2, 0)); m.window(u, 5.35, L / n * .62, .85, (.16, .28, .52), None, (2, 0), sill=False)
        if s_ == 3: m.box((2.4, -.1, 1.9), (3.4, .24, 3.6), 'Steel', STEELC, .05); [m.box((2.4, -.24, .5 + .42 * q), (3.1, .06, .30), 'Steel', cl(STEELC, .85), .02) for q in range(8)]
        if s_ == 2: [m.tube([(u, -.35, 0), (u, -.35, 5.4), (u + .8, -.35, 5.8), (u + 2.0, -.35, 5.8)], .16, 'Shiny', c, 10) for u, c in ((-3, REDP), (-2.5, YEL), (1.6, (.2, .5, .8)))]
    portal(m, i, 3.0, 3.2, frame=(.30, .34, .40), board=5.0, lift=.05)
    for q in S: m.box((q * 3.3, -6.1, 2.2), (.6, .3, 4.4), 'Hazard', (1, 1, 1), .04); m.ball((q * 3.3, -6.3, 4.75), (.24, .24, .28), 'CampLamp', (1, .42, .10), 12); m.lathe((q * 3.3, -6.3, 4.42), [(0, 0), (.30, 0), (.30, .12), (0, .12)], 'Steel', INK, 14)
    # crane: a lattice mast at the back corner, the jib over the forecourt
    X, Y, Zt = 5.4, 1.0, 20.0; YL = (.98, .66, .10); r = .85
    for a in S:
        for b in S: m.tube([(X + a * r, Y + b * r, 0), (X + a * r, Y + b * r, Zt)], .11, 'Shiny', YL, 6)
    for k in range(13):
        z = 6.4 + k * 1.05
        for a, b, c, e in ((-1, -1, 1, -1), (1, -1, 1, 1), (1, 1, -1, 1), (-1, 1, -1, -1)): f = k % 2; m.tube([(X + (a, c)[f] * r, Y + (b, e)[f] * r, z), (X + (c, a)[f] * r, Y + (e, b)[f] * r, z + 1.05)], .055, 'Shiny', YL, 5)
    m.box((X, Y, Zt + .1), (2.5, 2.5, .3), 'Steel', INK, .05); m.box((X - .2, Y - 1.5, Zt + 1.2), (1.5, 1.5, 1.7), 'Shiny', REDP, .14); m.box((X - .2, Y - 2.28, Zt + 1.35), (1.2, .06, 1.0), 'CampWin', (1, .84, .5), .02); m.tube([(X, Y, Zt), (X, Y, Zt + 4.2)], .16, 'Shiny', YL, 8)
    J = lambda t, dz=0, s=0: Vector((X + s - 7.0 * t, Y - 13.0 * t, Zt + 2.2 + dz)); n = 14                      # towards the road
    for a, b in ((-.5, 0), (.5, 0), (0, 1.1)): m.tube([J(-.38, b, a), J(1, b * .5, a * .6)], .09, 'Shiny', YL, 6)
    for k in range(-5, n): t0, t1 = k / n, (k + 1) / n; [m.tube([J(t0, 0, s), J((t0 + t1) / 2, 1.0, 0), J(t1, 0, s)], .045, 'Shiny', YL, 5) for s in (-.45, .45)]
    m.tube([Vector((X, Y, Zt + 4.2)), J(.72, 1.0)], .04, 'Steel', INK, 5); m.tube([Vector((X, Y, Zt + 4.2)), J(-.34, 1.0)], .04, 'Steel', INK, 5); p = J(-.34); m.box((p.x, p.y, p.z - .5), (1.6, 1.6, 1.6), 'Slab', STONE, .08)
    # yard: drums, a gear, scrap
    for x, y, c in ((-6.6, -8.0, (.2, .5, .8)), (-5.8, -8.6, REDP), (-6.5, -8.2, YEL)): z = 1.05 if c == YEL else 0; m.lathe((x, y, z), [(0, 0), (.42, 0), (.45, .04), (.45, .33), (.48, .36), (.45, .39), (.45, .66), (.48, .69), (.45, .72), (.45, 1.0), (.42, 1.04), (0, 1.0)], 'Shiny', c, 18)
    m.hit((-6.2, -8.3, 0), 1.6, 1.4, 2); m.go((6.4, -8.2, 0), -.5); T = 14; pts = [((1.35 if k % 4 < 2 else 1.08) * math.cos(PI * k / T), 1.35 + (1.35 if k % 4 < 2 else 1.08) * math.sin(PI * k / T)) for k in range(2 * T)]; m.slab(pts, -.18, .18, 'Steel', (.60, .64, .70), bev=.05); m.lathe((0, -.20, 1.35), [(0, 0), (.34, 0), (.34, .06), (0, .06)], 'Plain', INK, 18, (0, -1, 0)); m.hit((0, 0, 0), 2.4, .5, 2.6); m.back()
    m.build(); floor_ghost(m); veil(i, 3.0); p = J(.92); g = gadget(i, 'Magnet', p); g.box((p.x, p.y, p.z - .1), (.9, .9, .5), 'Steel', INK, .06); L = 7.4; g.tube([p, p - Vector((0, 0, L))], .06, 'Steel', INK, 6); c = p - Vector((0, 0, L)); R0 = 1.55
    g.xf = [lambda v, c=c: c + Matrix.Rotation(math.radians(cm.Z[i]['face'] - 180) * 0 + math.atan2(13, 7) - PI / 2 + .5, 3, 'Z') @ Vector(v)] if False else g.xf
    g.tube([c + Vector((R0 * math.cos(t), 0, -R0 + R0 * math.sin(t))) for t in np.linspace(0, PI, 22)], .62, 'Shiny', (.88, .06, .06), 18); g.lathe(c, [(0, -.75), (.5, -.75), (.55, .05), (.2, .25), (0, .25)], 'Steel', INK, 14)
    for q in S:
        x = c.x + q * R0; g.tube([(x, c.y, c.z - R0 + .02), (x, c.y, c.z - R0 - .9)], .62, 'Shiny', (.88, .06, .06), 18); g.tube([(x, c.y, c.z - R0 - .9), (x, c.y, c.z - R0 - 1.7)], .635, 'Steel', (.86, .88, .92), 18)
    qd = random.Random(3)
    for k in range(20):                                                                         # whatever it has caught
        s = S[k % 2]; a = qd.uniform(0, 6.28); r = qd.uniform(.1, .6); z = c.z - R0 - 1.75 - qd.uniform(0, .5); x, y = c.x + s * R0 + math.cos(a) * r, c.y + math.sin(a) * r; t = k % 4
        if t == 0: g.tube([(x, y, z + .2), (x + qd.uniform(-.2, .2), y, z - .5)], .07, 'Steel', (.7, .72, .76), 6); g.lathe((x, y, z + .15), [(0, 0), (.15, 0), (.15, .12), (0, .12)], 'Steel', (.7, .72, .76), 6)
        elif t == 1: g.lathe((x, y, z - .1), [(.10, 0), (.24, 0), (.24, .10), (.10, .10), (.10, 0)], 'Brass', GOLD, 10, (qd.uniform(-1, 1), qd.uniform(-1, 1), .4))
        elif t == 2: g.box((x, y, z - .1), (.5, .12, .16), 'Steel', (.5, .56, .66), .03, rot=(qd.uniform(-1, 1), qd.uniform(-1, 1), a))
        else: g.ball((x, y, z), .16, 'Shiny', (.3, .7, .9), 10)
    g.part(); fog(i, [(-3.9, -6.9, 0, 1.2), (4.4, -6.9, 0, 1.2), (8.6, -5.0, 0, 1.4), (-2, -5.6, H + .4, 1.3), (-8.5, -5.2, 0, 1.3)]); creeper(i, 5, [[(-7.6, -6.1, 0), (-6.6, -6.15, 3), (-7.4, -6.15, 5), (-5, -6.15, 7)], [(7.6, -6.1, 0), (6.6, -6.15, 2.6), (7.3, -6.15, 4.6), (5, -6.15, 6.6)]])

# ================================================================ 9  CC: the router and its light rail
def z09():
    i = 9; m = zone(i); w, d = 15, 11; C = (.07, .11, .24); H = body(m, w, d, 3, 3.1, 'HexPanel', (.30, .42, .80), (.10, .16, .34), basecol=(.12, .16, .28), den=.22)
    for k, L in m.sides(w, d):
        n = 4 if L > 12 else 3
        for f in range(3):
            for j in range(n):
                u = L * ((j + .5) / n - .5)
                if k == 0 and abs(u) < 2.4 and f < 2: continue
                r = L / n * .40; z = f * 3.1 + 1.95; hx = [(u + r * math.cos(PI / 3 * q), z + 1.05 * math.sin(PI / 3 * q) * 1.05) for q in range(6)]; m.add([(x, -.03, y) for x, y in hx], [[0, 1, 2, 3, 4, 5]], [[(.5 + .5 * math.cos(PI / 3 * q), .5 + .5 * math.sin(PI / 3 * q)) for q in range(6)]], 'CampWin', ((.36, .90, 1), (1, .52, .80), (.55, .62, 1))[(j + f + k) % 3])
                for q in range(6): (a, b), (c, e) = hx[q], hx[(q + 1) % 6]; m.tube([(a, -.06, b), (c, -.06, e)], .09, 'Plain', (.80, .86, .94), 6)
    portal(m, i, frame=(.80, .86, .94), board=5.6, lift=.1)
    m.box((0, 0, H + 1.6), (10.4, 6.4, 1.9), 'Shiny', (.90, .93, .97), .35); m.box((0, -3.24, H + 1.6), (9.4, .1, 1.1), 'Shiny', (.05, .10, .18), .05); m.box((0, 0, H + .55), (8.6, 5.0, .4), 'Rubber', INK, .05)
    for k in range(8): m.box((-3.9 + 1.1 * k, -3.32, H + 1.62), (.46, .06, .26), 'CampLamp', ((.2, 1, .5), (.25, .9, 1), (1, .7, .2))[k % 3], .02)
    m.go((0, 0, 0), PI); [m.box((-3.4 + 1.7 * k, -3.26, H + 1.5), (1.2, .12, .9), 'Plain', (.10, .14, .20), .03) or m.box((-3.4 + 1.7 * k, -3.33, H + 1.66), (.9, .06, .16), 'Brass', GOLD, .01) for k in range(5)]; m.back()
    for x, y, a, h in ((-4.6, 2.4, -.28, 6.2), (4.6, 2.4, .28, 6.2), (-2.6, 2.6, -.10, 7.4), (2.6, 2.6, .10, 7.4)): T = Vector((math.sin(a), .10, math.cos(a))); b = Vector((x, y, H + 2.3)); m.lathe(b, [(0, 0), (.42, 0), (.42, .5), (.30, .62), (.24, .9)], 'Rubber', INK, 14, T); m.tube([b + T * .8, b + T * h], [.26, .17], 'Shiny', (.90, .93, .97), 12); m.ball(b + T * h, .30, 'CampLamp', (.30, .95, 1), 14)
    for q in S: m.lathe((q * 6.4, -3.6, H + .4), [(0, 0), (.5, 0), (.5, .2), (.12, .3), (.12, .8), (0, .8)], 'Plain', WHITE, 14); m.ball((q * 6.4, -3.9, H + 1.6), (1.0, .35, 1.0), 'Shiny', WHITE, 20, rot=(.5, 0, 0)); m.tube([(q * 6.4, -4.1, H + 1.7), (q * 6.4, -4.9, H + 2.2)], .05, 'Steel', STEELC, 6)
    m.build(); floor_ghost(m); veil(i); g = Mesh('Z09_Rail'); at(i, g)                          # three fibres leave the roof, loop over the forecourt and dive behind the building
    for k, (c, o) in enumerate((((.20, .90, 1), 0), ((1, .34, .72), .55), ((1, .74, .20), 1.1))):
        P = [(-5.0 - o * .3, -3.4, H + 1.3), (-7.8, -5.4, H + 1.6), (-10.4 - o, -8.0 - o * .5, H * .62), (-9.4 - o, -11.4 - o, 5.2 + o), (-4.0, -13.0 - o, 6.6 + o), (3.0, -12.6 - o, 7.0 + o), (8.4 + o * .6, -11.0 - o, 6.0 + o), (10.8 + o, -6.0, 7.2 + o), (10.0 + o, 0, 9.4 + o * .6), (8.6 + o * .4, 6.5 + o, 8.0), (3.0, 8.6 + o, 4.8 + o * .5), (-4.0, 8.0 + o, 2.4 + o * .5), (-6.5, 6.4, .6 + o * .4), (-6.6 + o, 5.4, .4)]
        Q = cm.smooth([p for p in P], .45); g.tube([tuple(p) for p in Q], .19, 'CampFibre', c, 10)
    for x, y, z in ((-9.8, -11.0, 5.2), (9.0, -10.6, 6.0)): g.lathe((x, y, -.3), [(0, 0), (.5, 0), (.5, .5), (.18, .7), (.13, z), (0, z)], 'Steel', (.60, .68, .80), 12); g.tube([(x + math.cos(t) * 1.3, y - .5 + math.sin(t) * .2, z + 1.0 + math.sin(t) * 1.2) for t in np.linspace(0, 2 * PI, 24)], .12, 'Shiny', (.90, .93, .97), 8); g.post((x, y, -.3), .4, 4)
    g.build(False)['flat'] = 1; fog(i, [(-3.4, -6.4, 0, 1.2), (3.4, -6.4, 0, 1.0), (7.8, -5.0, 0, 1.5), (0, -3.9, H, 1.2), (-8.0, -4.6, 0, 1.4)]); creeper(i, 5, [[(-7, -5.6, 0), (-6.4, -5.65, 3), (-7, -5.65, 6), (-5, -5.65, 9)], [(7, -5.6, 0), (6.2, -5.65, 4), (4, -5.65, 7), (5, -5.65, 9.2)]])

# ================================================================ 10  BB: a court with the scales on its roof
def z10():
    i = 10; m = zone(i); w, d = 17, 11; C = (.94, .84, .66); BU = (.42, .09, .12); H = body(m, w, d, 2, 4.0, 'Strata', C, (.96, .90, .76), 1.0, (.70, .62, .50), .2)
    for k, L in m.sides(w, d):
        n = 5 if L > 12 else 3
        for f in range(2):
            for j in range(n):
                u = L * ((j + .5) / n - .5)
                if k == 0 and abs(u) < 2.2: continue
                m.window(u, f * 4 + 2.3, 1.45, 2.5, (.96, .90, .76), None, (1, 2), arch=f == 0)
                if f == 1: m.add([(u - 1.05, -.05, 7.68), (u + 1.05, -.05, 7.68), (u, -.05, 8.0)], [[0, 1, 2]], [[(0, 0), (1, 0), (.5, .4)]], 'Plain', cl(C, .9)) if False else None
    m.box((0, -6.6, -.2), (15.6, 2.8, .56), 'Slab', STONE, .04); m.hit((0, -6.6, -.4), 15.6, 2.8, .48, soft=1)
    for x in (-7.0, -4.8, -2.7, 2.7, 4.8, 7.0):                                                 # columns with rolled capitals
        m.lathe((x, -7.2, .08), [(0, 0), (.78, 0), (.78, .22), (.62, .30), (.64, .42), (.52, .5), (.50, 3.0), (.43, 6.9), (.54, 7.0), (.56, 7.1), (0, 7.1)], 'Strata', cl(C, 1.05), 18); m.box((x, -7.2, 7.3), (1.35, 1.2, .24), 'Plain', cl(C, .96), .05); m.post((x, -7.2, 0), .72, 7); [m.lathe((x + q * .5, -7.75, 7.12), [(0, 0), (.24, 0), (.26, .05), (.26, 1.0), (0, 1.1)], 'Plain', cl(C, .92), 12, (0, 1, 0)) for q in S]
        for k in range(8): a = 2 * PI * k / 8; m.box((x + math.cos(a) * .475, -7.2 + math.sin(a) * .475, 3.8), (.05, .13, 6.0), 'Plain', cl(C, .72), .01, rot=(0, 0, a))
    m.box((0, -6.4, 7.75), (16.4, 3.0, .7), 'Strata', C, .06, None, .2); m.box((0, -6.45, 8.2), (17.0, 3.4, .24), 'Plain', (.96, .90, .76), .05); P = [(-8.4, 8.3), (8.4, 8.3), (0, 12.0)]
    for y, f in ((-7.7, 1), (-4.6, -1)): m.add([(x, y, z) for x, z in P], [[0, 1, 2][::f]], [[(0, 0), (3, 0), (1.5, .8)]], 'Strata', cl(C, .92))
    for s in S: a = math.atan2(3.7, 8.4) * s; m.box((s * 4.3, -6.25, 10.35), (9.6, 3.9, .34), 'RoofTile', BU, .05, rot=(0, a, 0)); m.box((s * 4.3, -8.0, 10.18), (9.3, .30, .42), 'Plain', (.96, .90, .76), .05, rot=(0, a, 0))
    m.disc('e10', (0, -7.86, 9.65), .98); portal(m, i, board=5.6, lift=-.05, canopy=False); m.hit((0, -5.9, 8), 16, 4, 4)
    for q in S: u, v = q * 3.7, -7.95; m.quad((u - .7, -5.72, 3.2), (u + .7, -5.72, 3.2), (u + .7, -5.72, 6.6), (u - .7, -5.72, 6.6), 'Banner', (1, 1, 1))
    m.box((0, 1.0, H + .8), (5.0, 5.0, .9), 'Strata', C, .06); m.box((0, 1.0, H + 1.5), (4.0, 4.0, .6), 'Strata', cl(C, .92), .06); K = 6.4; z0 = H + 1.8
    m.lathe((0, 1, z0), [(0, 0), (1.5, 0), (1.55, .2), (.9, .5), (.38, .9), (.30, 1.5), (.55, 1.9), (.30, 2.3), (.24, 6.0), (.5, 6.3), (.2, 6.6), (0, 6.9)], 'Brass', GOLD, 24); m.ball((0, 1, z0 + 7.0), .42, 'Brass', GOLD, 16)
    # gavel on its block and the word every student knows
    m.go((-6.4, -11.4, 0), .5); m.lathe((0, 0, 0), [(0, 0), (1.25, 0), (1.3, .1), (1.2, .45), (1.0, .5), (0, .5)], 'Wood', (.46, .22, .12), 28); m.lathe((-.9, 0, 1.25), [(0, 0), (.62, 0), (.68, .08), (.68, .30), (.56, .36), (.56, 1.44), (.68, 1.5), (.68, 1.72), (.62, 1.8), (0, 1.8)], 'Wood', (.62, .32, .16), 24, (1, 0, .12)); m.tube([(0, .3, 1.4), (.1, 2.4, 1.0), (.1, 3.0, .85)], [.17, .15, .20], 'Wood', (.62, .32, .16), 12); [m.lathe((x, 0, 1.25 + (x + .9) * .12), [(.57, 0), (.60, .02), (.60, .10), (.57, .12)], 'Brass', GOLD, 24, (1, 0, .12)) for x in (-.35, .25)]; m.hit((0, 0, 0), 2.5, 2.4, 2.2); m.hit((.1, 2.0, 0), .6, 2.0, 1.4); m.back()
    m.go((6.6, -10.6, 0), -.45); u, v, du, dv = REG['burst']; n = 28; pts = [((340 if k % 2 else 236) * math.cos(k * PI / 14) / 160, 2.6 - (220 if k % 2 else 150) * math.sin(k * PI / 14) / 160) for k in range(n)]; m.add([(0, -.10, 2.6)] + [(x, -.10, z) for x, z in pts], [[0, 1 + (k + 1) % n, 1 + k] for k in range(n)], [[(u + du * .5, v + dv * .5)] + [(u + du * (.5 + pts[q % n][0] * 160 / 720), v + dv * (.5 + (pts[q % n][1] - 2.6) * 160 / 460)) for q in (k + 1, k)] for k in range(n)], 'CampSign', (1, 1, 1)); m.slab([(x * 1.06, 2.6 + (z - 2.6) * 1.08) for x, z in pts][::-1], -.06, .10, 'Plain', WHITE, bev=.02); m.box((0, .1, .8), (.2, .16, 1.8), 'Wood', WOODY, .03); m.hit((0, 0, 0), 3.0, .4, 3); m.back()
    m.build(); floor_ghost(m); veil(i); c = Vector((0, .55, z0 + 6.2)); g = gadget(i, 'Beam', c); g.tube([c + Vector((x, 0, .35 * (1 - (x / 4.4) ** 2) * 1.4 - .25)) for x in np.linspace(-4.4, 4.4, 17)], [.14 + .10 * (1 - abs(k - 8) / 8) for k in range(17)], 'Brass', GOLD, 10); [g.ball(c + Vector((s * 4.4, 0, -.22)), .26, 'Brass', GOLD, 12) for s in S]; g.part()
    for s, n in ((-1, 'PanL'), (1, 'PanR')):
        p = c + Vector((s * 4.4, 0, -.3)); g = gadget(i, n, p); [g.tube([p, p + Vector((math.cos(a) * 1.7, math.sin(a) * 1.7, -3.2))], .035, 'Brass', GOLD, 5) for a in (.5, 2.6, 4.7)]; g.lathe(p + Vector((0, 0, -3.75)), [(0, 0), (.8, .05), (1.5, .3), (1.85, .6), (1.8, .64), (1.4, .42), (0, .2)], 'Brass', GOLD, 28)
        if s < 0: g.box(p + Vector((0, 0, -3.05)), (1.5, 1.1, .5), 'Cloth', (.16, .26, .5), .05, rot=(0, 0, .4)); g.box(p + Vector((0, 0, -2.6)), (1.3, .95, .4), 'Cloth', BU, .05, rot=(0, 0, -.2))
        else: g.ball(p + Vector((0, 0, -2.75)), (.75, .55, .60), 'Shiny', (.96, .78, .44), 18); g.ball(p + Vector((.2, -.1, -2.1)), .30, 'Shiny', PINKC, 12)
        g.part()
    fog(i, [(-3.2, -9.2, 0, 1.0), (3.3, -9.2, 0, 1.2), (8.8, -6.2, 0, 1.6), (-8.8, -6.0, 0, 1.3), (-4.6, -4.4, H + .5, 1.2)]); creeper(i, 5, [[(-7.0, -7.8, 0), (-6.6, -7.8, 3), (-7.3, -7.75, 5), (-6.0, -7.9, 8)], [(4.8, -7.8, 0), (5.2, -7.8, 2.6), (4.5, -7.75, 5), (6.0, -7.9, 8.2), (3.0, -8.2, 10)]])

# ================================================================ 11  EE: the clock tower that never gets past midnight
def z11():
    i = 11; m = zone(i); w, d = 16, 11; BR = (.95, .60, .48); G = (.14, .32, .28); H = body(m, w, d, 3, 3.3, 'Brick', BR, CRM)
    for k, L in m.sides(w, d):
        n = 6 if L > 12 else 4
        for f in range(3):
            for j in range(n):
                u = L * ((j + .5) / n - .5)
                if k == 0 and abs(u) < 3.0: continue
                m.window(u, f * 3.3 + 1.95, L / n * .60, 1.75, CRM if f else G, None, (1, 1)); m.box((u, -.06, f * 3.3 + .72), (L / n * .60, .12, .5), 'Plaster', G, .02)
    m.wall(-2.6, 2.6, -6.3, -1.5, -2, 17.4, 'Brick', cl(BR, .95), .06); m.hit((0, -5.6, -1), 5.4, 1.7, 16); m.go((0, -3.9, 0))
    for z in (6.6, 9.9, 13.2): m.ring4(5.2, 4.8, z - .1, .28, .14, .3)
    for x in S:
        for y in S: m.box((x * 2.6, y * 2.4, 8.7), (.7, .7, 17.4), 'Brick', cl(BR, 1.12), .05)
    m.ring4(5.2, 4.8, 17.2, .6, .5, .8); m.lathe((0, 0, 17.8), [(0, 0), (4.1, 0), (4.0, .2), (2.6, 1.8), (1.2, 4.2), (.25, 5.8), (0, 5.8)], 'RoofTile', G, 4); m.ball((0, 0, 23.7), .30, 'Brass', GOLD, 12); m.tube([(0, 0, 23.6), (0, 0, 25.2)], .06, 'Brass', GOLD, 6)
    for k, L in m.sides(5.2, 4.8): m.lathe((0, .04, 15.2), [(0, 0), (1.86, 0), (1.92, .1), (1.86, .22), (1.66, .24), (1.66, .12), (0, .12)], 'Brass', GOLD, 36, (0, -1, 0)); n = 36; m.add([(0, -.10, 15.2)] + [(1.66 * math.cos(2 * PI * q / n), -.10, 15.2 + 1.66 * math.sin(2 * PI * q / n)) for q in range(n)], [[0, 1 + q, 1 + (q + 1) % n] for q in range(n)], [[(.5, .5)] + [(.5 + .5 * math.cos(2 * PI * r / n), .5 + .5 * math.sin(2 * PI * r / n)) for r in (q, q + 1)] for q in range(n)], 'ClockFace', (1, .97, .88)); (m.window(0, 11.4, 1.5, 2.0, CRM, None, (1, 1), arch=True), m.window(0, 8.2, 1.5, 1.8, CRM, None, (1, 1)) if k else None)
    m.back(); portal(m, i, y=-6.3, board=5.4, lift=0)
    for q in S: m.go((0, 0, 0)); m.sign('exit', (q * 5.4, -5.75, 3.55), 1.9); m.back()
    # loop of the corridor: the same door, smaller each time
    for k in range(5): s = .86 ** k; m.arch(-6.6 + 0 * k, -5.8 - .10 * (5 - k), 0, 0.01, 0.01) if False else None
    # exam-day still life: a ruler for a rail, an eraser bench, the wrong banana
    m.box((5.6, -8.6, .30), (2.4, .95, .52), 'Plain', (.92, .92, .94), .12); m.box((6.35, -8.6, .30), (1.0, .99, .56), 'Plain', (.20, .36, .74), .04); m.hit((5.6, -8.6, 0), 2.4, .95, .6); pencil(m, -6.4, -8.4, -.1, 5.4, .36, YEL); m.post((-6.4, -8.4, 0), .5, 5); m.go((-7.7, -7.2, 0), .4); m.sign('p4', (0, -.1, 1.6), 1.3, back=WOODY); m.box((0, .05, .5), (.14, .12, 1.0), 'Wood', WOODY, .02); m.hit((0, 0, 0), 1.4, .3, 2.4); m.back()
    B = [(5.2 + .9 * math.cos(t), 0, H + 1.3 + .9 * math.sin(t)) for t in np.linspace(PI * 1.12, PI * 1.92, 12)]; m.tube([(x, -5.0, z + .2) for x, y, z in B], [.08, .16, .22, .26, .28, .28, .28, .26, .22, .16, .10, .07], 'Plain', (.98, .78, .10), 8)
    for x in (-6, -4.4, 6.4): m.ac(x, 3.0, H)
    m.tank(4.6, 2.6, H + .1)
    m.build(); floor_ghost(m); veil(i, y=-6.3); c = (0, -6.52, 15.2)
    for n, L, W_ in (('Hour', .85, .17), ('Minute', 1.35, .11)): g = gadget(i, n, c); g.box((c[0], c[1] - (.04 if n == 'Hour' else .09), c[2] + L / 2 - .12), (W_, .05, L), 'Plain', INK, .02); g.paper()
    fog(i, [(-3.6, -7.0, 0, 1.1), (3.4, -7.0, 0, 1.0), (8.2, -5.4, 0, 1.4), (-8.2, -5.0, 0, 1.4), (-4.6, -4.2, H, 1.3)]); creeper(i, 5, [[(2.4, -6.4, 3.4), (1.6, -6.45, 7), (2.5, -6.45, 10), (-1.0, -6.45, 13), (-2.4, -6.45, 17)], [(-7.4, -5.6, 0), (-6.6, -5.65, 3), (-7.4, -5.65, 6), (-5, -5.65, 9.6)]])

# ================================================================ 12  N: the dormitory with the torch
def balconies(m, L, fl, fh, n, z0, skip, wallc, railc, seed):
    q = random.Random(seed)
    for f in range(fl):
        for j in range(n):
            u = L * ((j + .5) / n - .5); z = z0 + f * fh
            if skip(u, f): continue
            W = L / n * .86; m.box((u, -.62, z + .10), (W, 1.25, .20), 'Plain', WHITE, .03); [m.box((u - W / 2 + W * k / 10, -1.18, z + .62), (.05, .05, .86), 'Plain', railc, .01) for k in range(11)]; m.box((u, -1.18, z + 1.08), (W, .10, .08), 'Plain', railc, .02); [m.box((u + s * W / 2, -.62, z + .62), (.05, 1.15, .86), 'Plain', cl(railc, .9), .01) for s in S]
            m.window(u - W * .20, z + 1.42, W * .40, 2.0, WHITE, None, (1, 0), sill=False); m.window(u + W * .27, z + 1.62, W * .26, 1.2, WHITE, None, (0, 0), sill=False); t = q.random()
            if t < .42:                                                                         # washing
                m.tube([(u - W * .45, -1.0, z + 2.25), (u + W * .45, -1.0, z + 2.25)], .02, 'Plain', INK, 4); x = u - W * .36
                while x < u + W * .34: a = q.uniform(.30, .55); c = q.choice((REDP, YEL, SKYC, PINKC, WHITE, (.2, .5, .3), (.36, .30, .6))); hh = q.uniform(.5, .95); m.grid((x, -1.0, z + 2.24 - hh), (a, 0, 0), (0, 0, hh), 2, 2, 'Cloth', c, fn=lambda p, a_, b_: (p[0], p[1] - .06 * math.sin(a_ * 3.1), p[2])); x += a + .10
            elif t < .62: m.lathe((u + W * .34, -.85, z + .2), [(0, 0), (.16, 0), (.22, .30), (0, .30)], 'Plain', (.74, .34, .20), 12); [m.ball((u + W * .34 + q.uniform(-.14, .14), -.85, z + .62 + q.uniform(-.1, .16)), .17, 'CampLeaf', cl(LEAFC, q.uniform(.8, 1.3)), 8) for k in range(4)]
            elif t < .74: m.ac(u + W * .28, -.75, z + .2)
def z12():
    i = 12; m = zone(i); w, d = 19, 9; C = (.62, .62, .96); H = body(m, w, d, 4, 3.0, 'Facade', C, (.90, .88, .86), basecol=(.30, .30, .52), den=.42)
    m.go((0, -d / 2, 0)); balconies(m, w, 4, 3.0, 6, 0, lambda u, f: abs(u) < 3.0 and f < 2, C, (.24, .24, .50), 3); m.back(); m.go((0, d / 2, 0), PI); balconies(m, w, 4, 3.0, 6, 0, lambda u, f: f == 0, C, (.24, .24, .50), 8); [m.window(u, 1.9, 1.7, 1.4) for u in (-7.8, -4.6, -1.5, 1.6, 4.8, 7.8)]; m.back()
    for k, L in m.sides(w, d):
        if k in (1, 3): [m.window(u, f * 3 + 1.8, 1.4, 1.5, WHITE) for u in (-2.6, 0, 2.6) for f in range(4)]
    portal(m, i, board=5.4)
    m.box((-6.6, .6, H + 1.6), (4.4, 4.4, 3.2), 'Facade', C, .06, None, .42); m.box((-6.6, .6, H + 3.3), (5.0, 5.0, .3), 'Plain', WHITE, .05); m.go((-6.6, -1.6, H)); m.window(0, 1.5, 2.6, 1.6, (.24, .24, .50), (1, .80, .40), (2, 0)); m.back(); m.tank(7.6, 2.0, H + .1); m.tank(5.4, 2.4, H + .1, .8, 1.5)
    # moon and stars on stilts, tripod for the torch
    n = 24; P = [(math.cos(t) * 2.0, math.sin(t) * 2.0) for t in np.linspace(PI * .30, PI * 1.70, n)] + [(math.cos(t) * 1.55 + .85, math.sin(t) * 1.55) for t in np.linspace(PI * 1.62, PI * .38, n)]
    for k in range(n - 1): a, b, c, e = P[k], P[k + 1], P[2 * n - 2 - k], P[2 * n - 1 - k]; Q = [(-6.6 + x, .6, H + 6.6 + z) for x, z in (a, b, c, e)]; m.add([(x, y - .2, z) for x, y, z in Q] + [(x, y + .2, z) for x, y, z in Q], [[0, 1, 2, 3], [7, 6, 5, 4], [0, 4, 5, 1], [3, 2, 6, 7]], [[(0, 0)] * 4] * 4, 'CampLamp', (1, .82, .42))
    m.tube([(-7.6, .6, H + 3.4), (-7.9, .6, H + 5.2)], .08, 'Steel', STEELC, 6); m.tube([(-5.8, .6, H + 3.4), (-6.0, .6, H + 4.8)], .08, 'Steel', STEELC, 6)
    X, Y = 1.2, -1.6; [m.tube([(X, Y, H + 2.6), (X + math.cos(a) * 1.7, Y + math.sin(a) * 1.7, H)], .13, 'Steel', INK, 8) for a in (.5, 2.6, 4.7)]; m.lathe((X, Y, H + 2.4), [(0, 0), (.5, 0), (.5, .4), (0, .4)], 'Steel', INK, 16)
    for x, c in ((-8.2, REDP), (-7.4, SKYC), (-6.6, YEL), (6.8, PINKC), (7.6, (.2, .6, .4))):                                          # bicycles
        m.go((x, -6.4, 0), .12); [m.tube([(0, y + math.cos(t) * .34, .36 + math.sin(t) * .34) for t in np.linspace(0, 2 * PI, 18)], .035, 'Rubber', INK, 5, False) for y in (-.52, .52)]; m.tube([(0, -.52, .36), (0, -.36, .86), (0, .10, .36), (0, .52, .36), (0, .22, .84), (0, -.34, .80)], .035, 'Shiny', c, 6); m.tube([(0, .10, .36), (0, .24, .92)], .03, 'Shiny', c, 6); m.box((0, .25, .95), (.14, .28, .06), 'Rubber', INK, .02); m.tube([(-.24, -.42, .98), (0, -.37, .92), (.24, -.42, .98)], .025, 'Steel', STEELC, 6); m.back()
    m.hit((-7.4, -6.4, 0), 2.4, 1.6, 1.1); m.hit((7.2, -6.4, 0), 1.6, 1.6, 1.1)
    m.build(); floor_ghost(m); veil(i); c = Vector((X, Y, H + 3.2)); g = gadget(i, 'Torch', c); R = 1; A = (0, -1, 0); g.lathe(c + Vector((0, 2.6, 0)), [(0, 0), (.62, 0), (.68, .1), (.68, 3.0), (.72, 3.05), (.95, 3.6), (1.30, 4.2), (1.34, 4.3), (1.34, 4.75), (1.22, 4.8), (1.10, 4.55)], 'Shiny', lambda p, c=c: (.96, .62, .12) if p[1] > c.y - .5 or True else INK, 28, A); g.lathe(c + Vector((0, 2.0, 0)), [(.69, 0), (.74, .04), (.74, 1.5), (.69, 1.54)], 'Rubber', INK, 28, A); g.lathe(c + Vector((0, -1.95, 0)), [(0, 0), (1.14, 0)], 'CampLamp', (1, .94, .70), 28, A); g.lathe(c + Vector((0, -1.5, 0)), [(1.35, 0), (1.42, .05), (1.42, .3), (1.35, .35)], 'Shiny', REDP, 28, A); g.box(c + Vector((0, .3, .72)), (.3, .7, .16), 'Shiny', REDP, .05); g.part()
    fog(i, [(-3.6, -5.8, 0, 1.2), (3.6, -5.8, 0, 1.1), (9.4, -5.4, 0, 1.4), (4.6, -3.0, H, 1.2), (-9.6, -4.4, 0, 1.4)]); creeper(i, 5, [[(-9.2, -4.6, 0), (-9.0, -4.7, 5), (-9.4, -4.7, 8), (-8.2, -4.7, 12)], [(2.8, -4.7, 3.2), (3.0, -4.75, 6), (1.2, -4.7, 7.4), (0, -4.7, 10), (1, -4.7, 12)]])

# ================================================================ 13  T/O: moving day
KR = (.86, .62, .38)
def carton(m, x, y, z, w, d, h, a, c=KR):
    m.go((x, y, z), a); m.box((0, 0, h / 2), (w, d, h), 'Kraft', c, .03); m.box((0, 0, h + .003), (w + .01, w * .12, .012), 'Paper', (.94, .80, .54), .003); [m.box((0, q * (d / 2 + .003), h * .86), (w * .12, .012, h * .28), 'Paper', (.94, .80, .54), .003) for q in S]; m.disc('e13', (w * .22, -d / 2 - .012, h * .42), h * .20, t=.004); m.back()
def z13():
    i = 13; m = zone(i); w, d = 21, 9; C1, C2 = (.98, .80, .58), (.94, .62, .44)
    for s, n, C, W in ((-1, 'T', C1, 9.4), (1, 'O', C2, 9.4)):
        X = s * 5.8; m.go((X, 0, 0)); H = 12.4; m.wall(-W / 2, W / 2, -d / 2, d / 2, -3, H, 'Facade', C, .06, .42); m.ring4(W, d, -.6, 1.5, .14, .3, 'Slab', STONE); m.hit((0, 0, -2), W + .2, d + .2, H + 3)
        for k in range(1, 4): m.ring4(W, d, k * 3.1 - .1, .22, .10, .3, 'Plain', WHITE)
        m.go((0, -d / 2, 0)); balconies(m, W, 4, 3.1, 3, 0, lambda u, f: (abs(u - s * -4.2) < 2.2 and f < 2) or (f == 3 if n == 'O' else False) or (f == 2 and n == 'O'), C, (.52, .30, .22), 5 + s); m.back(); m.go((0, d / 2, 0), PI); balconies(m, W, 4, 3.1, 3, 0, lambda u, f: f == 0, C, (.52, .30, .22), 15 + s); m.back()
        [[m.window(u, f * 3.1 + 1.8, 1.4, 1.5, WHITE) for u in (-2.6, 0, 2.6) for f in range(4)] for k, L in m.sides(W, d) if k in (1, 3)]
        if n == 'T':                                                                            # the roof line spells the letters
            m.wall(-W / 2 - .9, W / 2 + .9, -d / 2 - .7, d / 2 + .7, H, H + 1.9, 'Plaster', (.30, .52, .50), .08); m.ring4(W + 1.8, d + 1.4, H + 1.8, .3, .1, .3, 'Plain', WHITE); m.ac(-2, 0, H + 1.9); m.tank(2.4, 1, H + 1.9)
        else:
            m.ring4(W, d, H - .1, .5, .25, .4, 'Plain', WHITE); c = (0, -d / 2 - .25, 9.3); m.lathe(c, [(0, 0), (2.5, 0)], 'CampWin', (1, .74, .36), 36, (0, -1, 0)); m.lathe((0, -d / 2 + .1, 9.3), [(2.45, 0), (2.45, .6), (2.6, .75), (3.0, .75), (3.12, .6), (3.12, 0)], 'Plaster', (.30, .52, .50), 40, (0, -1, 0)); [m.box((math.cos(a) * 0, -d / 2 - .36, 9.3), (4.9, .10, .14), 'Plain', WHITE, .02, rot=(0, a, 0)) for a in (0, PI / 2)]; m.ac(2, 1, H)
        m.back()
    m.wall(-1.3, 1.3, -d / 2 + 1.0, d / 2 - 1.0, -2, 7.0, 'CampWin', (1, .84, .56), .02); m.wall(-1.3, 1.3, -d / 2 + .6, -d / 2 + 1.0, -2, 5.4, 'Plaster', C1); m.box((0, 0, 7.1), (3.0, d - 1, .25), 'Plain', WHITE, .04); m.hit((0, 0, 0), 3, d - 1.4, 7); portal(m, i, 2.2, 3.1, y=-d / 2 + .6, board=0, lift=.05); m.sign('n13', (0, -d / 2 - .42, 5.45), 4.6, back=cl(COL[13], .3)); [m.box((q * 1.9, -d / 2 - .2, 5.45), (.12, .5, .3), 'Steel', INK, .02) for q in S]
    F = Mesh('f'); at(i, F); bring('Yard', lambda n: n in ('Truck_Body',), 'Z13_Truck', 1.05, 0, (-6.4, -8.6, 0), F); m.hit((-6.4, -8.6, 0), 7.2, 2.6, 3)
    q = random.Random(6)
    for x, y, z, W, D_, h, a in ((4.2, -6.4, 0, 1.6, 1.3, 1.2, .1), (4.3, -6.4, 1.2, 1.3, 1.1, 1.0, -.2), (5.9, -6.3, 0, 1.2, 1.2, 1.1, .3), (3.2, -7.9, 0, 1.0, .9, .8, .6), (-2.0, -6.6, 0, 1.1, 1.0, .9, -.2), (6.0, -6.2, 1.1, .9, .9, .7, .7)): carton(m, x, y, z, W, D_, h, a)
    m.hit((4.6, -6.4, 0), 3.2, 1.6, 2.2); m.hit((3.2, -7.9, 0), 1.1, 1.1, .8); m.hit((-2.0, -6.6, 0), 1.2, 1.1, .9)
    m.build(); floor_ghost(m); veil(i, 2.2, 3.1, y=-d / 2 + .6); c = (0, 0, 7.2); g = gadget(i, 'Stack', c); z = 7.2; x = 0
    for k, (W, h) in enumerate(((3.2, 2.2), (2.8, 1.9), (2.9, 2.0), (2.3, 1.7), (2.0, 1.5), (1.5, 1.2))): x += (.0, .32, -.42, .30, .22, -.3)[k]; carton(g, x, -.1, z, W, W * .86, h, (.05, -.22, .18, -.3, .25, -.1)[k], cl(KR, q.uniform(.9, 1.1))); z += h
    g.part(); bring('Moving', lambda n: n == 'GooseToy', 'Z13_G_Goose', 3.6, 0, (x, -.1, z), F)
    fog(i, [(-2.9, -5.0, 0, 1.0), (2.5, -4.9, 0, .8), (10.0, -5.6, 0, 1.5), (-10.2, -5.4, 0, 1.4), (7.0, -2.4, 12.4, 1.3)]); creeper(i, 5, [[(-10.2, -4.6, 0), (-9.8, -4.7, 4), (-10.3, -4.7, 8), (-9, -4.7, 12)], [(10.2, -4.6, 0), (9.8, -4.7, 4), (10.3, -4.7, 7), (9.0, -4.7, 11)]])

# ================================================================ 14  the garden with four seasons in one tree
def z14():
    i = 14; q0 = cm.Z[i]; m = zone(i); w, d = 27, 15; PL = (.95, .93, .86); RT = (.16, .20, .24); q = random.Random(8)
    def wall(x0, y0, x1, y1, h=2.5, hit=True):
        a, b = Vector((x0, y0)), Vector((x1, y1)); L = (b - a).length; yaw = math.atan2(y1 - y0, x1 - x0); m.go(((x0 + x1) / 2, (y0 + y1) / 2, 0), yaw); m.box((0, 0, h / 2 - .5), (L, .42, h + 1), 'Plaster', PL, .03); m.box((0, 0, .18), (L + .04, .56, .5), 'Slab', STONE, .04); [m.box((0, s * .28, h + .16), (L + .1, .66, .10), 'RoofTile', RT, .03, rot=(-s * .55, 0, 0)) for s in S]; m.tube([(-L / 2 - .05, 0, h + .36), (L / 2 + .05, 0, h + .36)], .11, 'Plain', cl(RT, 1.3), 8)
        for k in range(int(L / 3.2)): u = -L / 2 + 1.6 + 3.2 * k; [m.box((u, s * .22, h * .56), (1.1, .05, 1.0), 'Louver', (1, 1, 1), .02) for s in S]
        if hit: m.hit((0, 0, -1), L, .5, h + 1.2)
        m.back()
    y0 = -d / 2; wall(-w / 2, y0, -2.6, y0); wall(2.6, y0, w / 2, y0); wall(-w / 2, y0, -w / 2, 1.0); wall(w / 2, y0, w / 2, 1.0)
    # moon gate
    n = 32; R = 1.75; zc = 1.72; W, Hh = 5.4, 4.4; ring = [(R * math.cos(2 * PI * k / n), zc + R * math.sin(2 * PI * k / n)) for k in range(n)]
    def edge(a): c, s = math.cos(a), math.sin(a); t = min((W / 2) / max(1e-6, abs(c)), ((Hh - zc) if s > 0 else zc + .5) / max(1e-6, abs(s))); return (c * t, zc + s * t)
    for y, f in ((y0 - .32, 1), (y0 + .32, -1)):
        for k in range(n): a, b = 2 * PI * k / n, 2 * PI * (k + 1) / n; A = [ring[k], ring[(k + 1) % n], edge(b), edge(a)]; m.add([(x, y, z) for x, z in A], [[3, 2, 1, 0][::-f]], [[(x * .3, z * .3) for x, z in A]], 'Plaster', PL)
    for k in range(n): a, b = ring[k], ring[(k + 1) % n]; m.add([(a[0], y0 - .32, a[1]), (b[0], y0 - .32, b[1]), (b[0], y0 + .32, b[1]), (a[0], y0 + .32, a[1])], [[0, 1, 2, 3]], [[(0, 0), (.3, 0), (.3, .3), (0, .3)]], 'Slab', STONE)
    m.tube([(1.02 * R * math.cos(t), y0 - .34, zc + 1.02 * R * math.sin(t)) for t in np.linspace(-.62 * PI + PI * .0, 1.62 * PI, 40)], .13, 'Slab', cl(STONE, 1.1), 8); [m.box((s * W / 2, y0, Hh / 2 - .3), (.5, .8, Hh + .8), 'Plaster', PL, .04) or m.hit((s * 2.35, y0, -1), 1.0, .8, 6) for s in S]
    for s in S: m.box((0, y0 + s * .62, Hh + .36), (W + 1.7, 1.5, .13), 'RoofTile', RT, .03, rot=(-s * .50, 0, 0))
    m.box((0, y0, Hh + .74), (W + 1.5, .34, .32), 'Plain', cl(RT, 1.4), .06); [m.tube([(s * (W / 2 + .75), y0, Hh + .74), (s * (W / 2 + 1.15), y0, Hh + 1.02), (s * (W / 2 + 1.35), y0, Hh + 1.45)], [.17, .14, .05], 'Plain', cl(RT, 1.4), 8) for s in S]; m.sign('n14', (0, y0 - .52, Hh - .42), 2.5); m.disc('e14', (0, y0 - 1.2, Hh + 1.35), .62)
    for s in S: m.lathe((s * 3.4, y0 - .9, 0), [(0, 0), (.34, 0), (.34, .15), (.16, .3), (.14, 1.0), (.36, 1.12), (.36, 1.2), (0, 1.2)], 'Slab', STONE, 10); m.box((s * 3.4, y0 - .9, 1.42), (.44, .44, .42), 'CampLamp', (1, .76, .38), .04); m.lathe((s * 3.4, y0 - .9, 1.62), [(0, .0), (.52, 0), (.46, .10), (.10, .40), (0, .42)], 'Slab', cl(STONE, .8), 6); m.post((s * 3.4, y0 - .9, 0), .35, 2)
    # pond with a bank of stones, an arched bridge over it
    def shore(a): r = 1 + .10 * math.sin(3 * a + 1) + .07 * math.sin(5 * a); return (math.cos(a) * 8.6 * r - .8, 1.0 + math.sin(a) * 3.7 * r)
    N = 56; P = [shore(2 * PI * k / N) for k in range(N)]; inside = lambda x: abs(x) < 1.35
    for k in range(N):
        x, y = P[k]; r = q.uniform(.42, .66)
        if not inside(x): m.ball((x, y, .02), (r, r * .85, r * .62), 'Strata', cl(STONE, q.uniform(.8, 1.15)), 10, rot=(0, 0, q.random() * 3))
        x1, y1 = P[(k + 1) % N]; mx, my = (x + x1) / 2, (y + y1) / 2
        if not inside(mx): m.hit((mx, my, -.5), math.hypot(x1 - x, y1 - y) + .1, .8, 1.4, math.atan2(y1 - y, x1 - x))
    B = 6.6; zb = lambda t: .95 * math.sin(PI * t) + .08; n = 16; yb = lambda t: 1.0 - B + 2 * B * t * 1.0
    K = lambda t: (1.0 - 5.0 + 10.0 * t, .85 * math.sin(PI * t) + .05)
    for k in range(n * 2): y, z = K((k + .5) / (2 * n)); m.box((0, y, z), (2.3, .29, .10), 'Wood', (.66, .24, .14) if k % 2 else (.74, .28, .16), .02, rot=(math.atan(.85 * PI * math.cos(PI * (k + .5) / (2 * n)) / 10.0), 0, 0))
    for k in range(n): (ya, za), (yb_, zb_) = K(k / n), K((k + 1) / n); m.hit((0, (ya + yb_) / 2, min(za, zb_) - 1), 2.4, yb_ - ya + .02, abs(za + zb_) / 2 - min(za, zb_) + 1.05, soft=1)
    for s in S:
        m.tube([(s * 1.2, K(t)[0], K(t)[1] + .95) for t in np.linspace(0, 1, 18)], .07, 'Wood', (.80, .20, .12), 8); [m.tube([(s * 1.2, K(t)[0], K(t)[1]), (s * 1.2, K(t)[0], K(t)[1] + (1.15 if k % 4 == 0 else .95))], .07 if k % 4 == 0 else .04, 'Wood', (.80, .20, .12), 8) for k, t in enumerate(np.linspace(0, 1, 17))]; m.hit((s * 1.25, 1.0, 0), .16, 9.6, 2.2)
    # rocks and a heron's perch, benches
    for x, y, r in ((-9.8, 5.4, 1.3), (-11.2, 4.2, .9), (9.6, 5.6, 1.1), (5.6, 5.9, .7)): [m.ball((x + q.uniform(-.5, .5) * r, y + q.uniform(-.4, .4) * r, r * .45 * k), (r * q.uniform(.7, 1), r * q.uniform(.6, .9), r * q.uniform(.5, .8)), 'Strata', cl(STONE, q.uniform(.75, 1.1)), 9, rot=(q.random(), q.random(), 0)) for k in range(3)]; m.post((x, y, 0), r * 1.05, 2)
    m.build(); floor_ghost(m); g = Mesh('Z14_Water'); at(i, g); g.add([(-.8, 1, .02)] + [(x, y, .02) for x, y in P], [[0, 1 + k, 1 + (k + 1) % N] for k in range(N)], [[(0, 0)] + [(1, 0)] * 2] * N, 'CampWater', (1, 1, 1)); g.paper()
    v = Mesh('Z14_Veil'); at(i, v); v.p = tuple(v.map((0, y0, zc))); v.add([(0, y0 - .05, zc)] + [(x * .985, y0 - .05, zc + (z - zc) * .985) for x, z in ring], [[0, 1 + k, 1 + (k + 1) % 32] for k in range(32)], [[(.5, .5)] + [(.5 + .5 * math.cos(2 * PI * r / 32), .5 + .5 * math.sin(2 * PI * r / 32)) for r in (k, k + 1)] for k in range(32)], 'CampVeil', (1, 1, 1)); v.paper()
    F = Mesh('f'); at(i, F); bring('Garden', lambda n: n == 'Pavilion', 'Z14_Pavilion', .80, 0, (-9.0, 1.2, -.12), F); m.hit((-9.0, 1.2, 0), 5.0, 5.0, 6)
    # the tree: one quarter per season
    T = Mesh('Z14_Tree'); at(i, T); tx, ty = 7.4, 1.4; T.tube([(tx, ty, -.3), (tx + .15, ty, 1.4), (tx - .1, ty, 3.2), (tx, ty, 5.0)], [.85, .55, .46, .30], 'Bark', (.42, .26, .20), 12); [T.tube([(tx, ty, z), (tx + math.cos(a) * 1.7, ty + math.sin(a) * 1.7, z + 1.4), (tx + math.cos(a) * 2.9, ty + math.sin(a) * 2.9, z + 2.0)], [.30, .18, .08], 'Bark', (.42, .26, .20), 8) for a, z in ((.8, 3.0), (2.35, 3.4), (3.9, 2.9), (5.5, 3.3))]; m.post((tx, ty, 0), .9, 4)
    leaves(T, [((tx + math.cos(a) * 2.2, ty + math.sin(a) * 2.2, 5.6), 2.3, c) for a, c in ((PI * 1.25, (.96, .46, .62)), (PI * 1.75, (.30, .60, .16)), (PI * .25, (.94, .36, .08)), (PI * .75, (.86, .92, .98)))] + [((tx, ty, 7.0), 1.9, (.96, .56, .68))], 9, 1.15); T.build(False)
    fog(i, [(-3.6, y0 - .9, 0, 1.0), (4.6, y0 - .9, 0, 1.1), (-12.6, y0 - .8, 0, 1.4), (12.8, y0 - .6, 0, 1.4), (5.2, 3.6, 0, 1.1)])

def leaves(m, balls, seed, size=1., n=34, core=True, mat='CampLeaf'):
    """canopies of folded paper leaves over a darker core"""
    q = random.Random(seed)
    for c, r, col in balls:
        c = Vector(c)
        if core: m.ball(c, (r * .78, r * .78, r * .66), mat, lambda p, c=c, r=r, col=col: cl(col, .34 + .30 * min(1, max(0, (p[2] - c.z + r) / (2 * r)))), 12)
        k_ = int(n * r * r / size ** 2)
        for k in range(k_):
            z = 1 - 1.86 * (k + .5) / k_; a = k * 2.39996 + q.uniform(-.3, .3); s = math.sqrt(max(0, 1 - z * z)); nrm = Vector((s * math.cos(a), s * math.sin(a), z)); p = c + Vector((nrm.x * r, nrm.y * r, nrm.z * r * .86)) * q.uniform(.80, 1.04); t = (nrm.cross(Vector((q.uniform(-1, 1), q.uniform(-1, 1), q.uniform(-.4, 1)))).normalized() + nrm * .45).normalized(); b = nrm.cross(t); L = size * q.uniform(.46, .74); w = L * .30; up = nrm * L * .30 - Vector((0, 0, L * .16)); shade = (.62 + .52 * (nrm.z * .5 + .5)) * q.uniform(.86, 1.12)
            m.add([p - t * L * .5, p + b * w + up * .6, p + t * L * .5 + up * .2, p - b * w + up * .6], [[0, 2, 1], [0, 3, 2]], [[(0, 0), (1, 1), (0, 1)], [(0, 0), (1, 0), (1, 1)]], mat, cl(col, shade))

# ================================================================ 15  the bus stop
def z15():
    i = 15; q0 = cm.Z[i]; m = zone(i); G = (.10, .42, .34); m.box((0, -.4, .04), (10.4, 4.6, .18), 'Slab', STONE, .03); m.hit((0, -.4, -.3), 10.4, 4.6, .43, soft=1)
    F = Mesh('f'); at(i, F); bring('Stop', lambda n: n == 'Shelter', 'Z15_Shelter', 1.0, 0, (1.2, .6, .13), F); m.hit((1.2, 1.4, 0), 6.0, .4, 3); m.hit((1.2, .7, 0), 3.4, .7, .6)
    X = -4.4; m.lathe((X, .8, 0), [(0, 0), (.42, 0), (.42, .3), (.16, .42), (.13, 7.4), (0, 7.4)], 'Steel', (.86, .88, .90), 14); m.post((X, .8, 0), .4, 4)
    for a in (0, PI): m.go((X, .8, 0), a); m.disc('stopsign', (0, -.22, 7.6), 1.55, rim=GOLD, n=40, t=.14); m.back()
    m.go((X, .8, 0)); m.sign('n15', (0, -.2, 5.3), 2.6); m.back(); door = q0['door']
    m.go((door, 0, 0)); c = COL[i]; m.arch(0, -1.5, .1, 2.0, 2.9, .24, .4, 'Shiny', cl(c, .9)); m.arch(0, -1.55, .1, 2.08, 2.94, .08, .12, 'Brass', GOLD); m.disc('e15', (0, -1.62, 3.65), .55); [m.hit((s * 1.15, -1.3, 0), .3, .45, 3) for s in S]; m.back(); m.build(); floor_ghost(m)
    v = Mesh('Z15_Veil'); at(i, v); v.p = tuple(v.map((door, -1.3, 1.5))); v.archfill(door, -1.3, .12, 2.0, 2.88, 'CampVeil', (1, 1, 1), 16); v.paper()
    bring('Buses', lambda n: n[:5] == 'Bus5_' and 'Lid' not in n and 'Pupil' not in n, 'Z15_G_Bus', .98, PI, (6.6, -4.2, .02), F); m.hit((6.6, -4.2, 0), 7.6, 2.8, 3.6)
    bring('Stop', lambda n: n == 'Vending', 'Z15_Vending', 1.0, 0, (6.0, 1.0, .13), F); m.hit((6.0, 1.0, 0), 3.0, .9, 2.2)
    fog(i, [(door - 1.7, -1.5, .1, .8), (4.2, -1.2, .1, .8), (-5.6, -.4, 0, 1.2), (9.6, .6, 0, 1.2)])

# ================================================================ 16  the side gate and the street that folds
def z16():
    i = 16; m = zone(i); c = COL[i]
    for s in S:
        for k in range(9): m.box((s * 5.0, 0, .25 + .5 * k), (1.35 - .01 * k, 1.35 - .01 * k, .47), 'Brick', BRK if k % 3 else cl(BRK, 1.25), .05)
        m.box((s * 5.0, 0, 4.75), (1.7, 1.7, .3), 'Plain', STONE, .05); m.ball((s * 5.0, 0, 5.25), .42, 'CampLamp', (1, .78, .42), 16); m.hit((s * 5.0, 0, 0), 1.4, 1.4, 5); m.rail((s * 1.7, .1, 0), (s * 4.3, .1, 0), 1.4, (.12, .22, .42), .32)
    m.box((0, 0, 4.7), (8.8, .5, 1.5), 'Plain', NAVY, .06)
    for a in (0, PI): m.go((0, 0, 0), a); m.sign('gateway', (0, -.30, 4.72), 8.2, t=.06); m.back()
    m.arch(0, -.42, 0, 3.0, 3.5, .26, .8, 'Plain', cl(c, .9)); m.arch(0, -.48, 0, 3.08, 3.54, .08, .10, 'Brass', GOLD); m.disc('e16', (0, -.52, 6.1), .72); [m.hit((s * 1.66, 0, 0), .3, .7, 3.6) for s in S]
    m.go((7.4, .4, 0)); m.box((0, 0, 1.4), (2.2, 2.0, 2.8), 'Plaster', (.16, .46, .50), .06); [m.box((0, 0, 1.75), a, 'CampWin', (1, .82, .46), .02) for a in ((1.7, 2.04, 1.2), (2.24, 1.5, 1.2))]; m.box((0, 0, 2.95), (2.7, 2.5, .22), 'Plain', NAVY, .05); m.sign('hut', (0, -1.05, 2.6), 1.9, t=.04); m.hit((0, 0, 0), 2.3, 2.1, 3); m.back(); m.build(); floor_ghost(m)
    v = Mesh('Z16_Veil'); at(i, v); v.p = tuple(v.map((0, -.1, 1.7))); v.archfill(0, -.1, .02, 3.0, 3.48, 'CampVeil', (1, 1, 1), 16); v.paper()
    # the pop-up book behind the gate: two covers on the pavement, three rows of cut-out houses that fold
    b = Mesh('Z16_Book'); at(i, b); [b.box((s * 6.3, 7.0, .16), (12.2, 7.6, .22), 'Cloth', NAVY, .05, rot=(0, s * -.02, 0)) or b.box((s * 6.2, 7.0, .33), (11.8, 7.2, .16), 'Paper', WHITE, .03) for s in S]; b.hit((0, 7.0, 0), 25, 7.8, 1.2); b.build()
    U = lambda x0, y0, x1, y1: ((x0, 1 - y1), (x1, 1 - y1), (x1, 1 - y0), (x0, 1 - y0)); g = Mesh('f'); at(i, g)
    for r, (y, cells) in enumerate(((9.4, 5), (7.3, 5), (5.2, 4))):
        g = gadget(i, f'Fold{r}', (0, y, .42)); w = 4.2; x = -w * cells / 2 + (.8 if r == 1 else 0); q = random.Random(r + 2)
        for k in range(cells):
            t = (k * 2 + r) % 9; h = (6.4, 5.0, 3.6)[r] * q.uniform(.85, 1.12); X = x + w * k + q.uniform(-.1, .1); z = .42; col = ((.95, .62, .40), (.46, .72, .78), (.96, .80, .48), (.80, .52, .60), (.52, .68, .50))[(k + r) % 5]
            uv = U(.005 + .165 * (t % 3), .012, .160 + .165 * (t % 3), .235) if t < 3 else U(.004, .245, .148, .40) if t < 5 else U(.154, .245, .315, .40) if t < 7 else U(.32, .245, .48, .40)
            g.quad((X + .1, y - .06, z), (X + w - .1, y - .06, z), (X + w - .1, y - .06, z + h), (X + .1, y - .06, z + h), 'FoldPrint', (1, 1, 1), uv); g.quad((X + w - .1, y + .06, z), (X + .1, y + .06, z), (X + .1, y + .06, z + h), (X + w - .1, y + .06, z + h), 'Kraft', (.88, .74, .54)); g.box((X + w / 2, y, z + h / 2), (w - .16, .10, h + .10), 'Paper', WHITE, .01)
            g.add([(X, y - .07, z + h), (X + w, y - .07, z + h), (X + w * .5, y - .07, z + h + (1.5 if k % 2 else .7))], [[0, 1, 2], [2, 1, 0]], [[(.1, .1), (.4, .1), (.2, .3)]] * 2, 'Paper', col)
        g.paper()
    # the crane on the roof of the gate; wings on their own hinges
    Z = 6.9; R_, R2 = (.86, .14, .12), (.62, .07, .10); K = 1.55; tri = lambda M, a, b, c_, col: M.add([a, b, c_], [[0, 1, 2]], [[(.1, .1), (.4, .1), (.25, .4)]], 'Paper', col); V_ = lambda x, y, z: (x * K, y * K, Z + z * K); c0 = (0, 0, Z + .4 * K); g = gadget(i, 'Crane', c0)
    for s in S: tri(g, V_(0, -.9, .5), V_(0, .9, .5), V_(s * .4, 0, 0), R2); tri(g, V_(0, -.9, .5), V_(s * .4, 0, 0), V_(0, -.1, -.3), R2); tri(g, V_(0, .9, .5), V_(0, .1, -.3), V_(s * .4, 0, 0), cl(R2, .85)); tri(g, V_(0, .85, .45), V_(s * .12, .5, .2), V_(0, 2.0, 1.5), R_); tri(g, V_(0, -.85, .45), V_(s * .12, -.5, .2), V_(0, -1.5, 1.7), R_); tri(g, V_(0, -1.5, 1.7), V_(s * .10, -1.35, 1.5), V_(0, -2.1, 1.35), WHITE)
    g.paper()
    for s in S: g = gadget(i, 'Wing' + 'LR'[s > 0], c0); tri(g, V_(0, -.55, .5), V_(0, .55, .5), V_(s * 2.3, -.05, .9), R_); tri(g, V_(0, -.55, .5), V_(s * 2.3, -.05, .9), V_(s * .8, -.7, .6), (.96, .68, .24)); g.paper()
    fog(i, [(-2.6, -.8, 0, 1.0), (2.8, -.9, 0, .9), (-6.6, -.6, 0, 1.3), (5.9, -1.6, 0, .9)])

# ================================================================ 17  the main gate: name wall, watch house, a red pen in the stone and something asleep behind the wall
def z17():
    i = 17; m = Mesh('Z17'); K = .80; W = Mesh('f'); W.go((0, 0, 0)); ox, oy = -8.7, -2.6
    bring('Gate', lambda n: n == 'Wall', 'Z17_Wall', K, 0, (ox, oy, 0), W); m.hit((ox, oy, 0), 10.4, 1.9, 4.4); u = m; bx, by = 9.0, -2.2
    bring('Gate', lambda n: n in ('Booth',), 'Z17_Booth', .74, 0, (bx, by, 0), W); m.hit((bx, by, 0), 5.0, 3.6, 7); bring('Gate', lambda n: n == 'Hedge', 'Z17_Hedge', K, 0, (ox, oy - 1.65, 0), W); m.hit((ox, oy - 1.6, 0), 9.0, 1.0, .9)
    m.quad((ox - 4.05, oy - .87, 1.05), (ox + 4.05, oy - .87, 1.05), (ox + 4.05, oy - .87, 3.62), (ox - 4.05, oy - .87, 3.62), 'GateName', (1.5, .92, .30), ((0, .0), (1, .0), (1, 1), (0, 1))); m.quad((ox + 4.0, oy + .64, .9), (ox - 4.0, oy + .64, .9), (ox - 4.0, oy + .64, 3.4), (ox + 4.0, oy + .64, 3.4), 'CampSign', (1, 1, 1), (lambda r: ((r[0], r[1]), (r[0] + r[2], r[1]), (r[0] + r[2], r[1] + r[3]), (r[0], r[1] + r[3])))(REG['mural']))
    for k, x in enumerate((13.6, 15.0, 16.4)): m.lathe((x, -4.4, 0), [(0, 0), (.24, 0), (.24, .2), (.08, .26), (.06, 8.6), (0, 8.7)], 'Steel', (.80, .82, .86), 10); m.ball((x, -4.4, 8.7), .13, 'Brass', GOLD, 10); m.post((x, -4.4, 0), .2, 3)
    # the stone and the pen
    x, y = 0, 12; m.lathe((x, y, -.05), [(0, 0), (1.55, 0), (1.6, .10), (1.45, .24), (1.15, .27), (1.10, .55), (.80, .72), (0, .74)], 'Strata', cl(STONE, .55), 9); m.post((x, y, 0), 1.35, 1.2); q = random.Random(1); [m.ball((x + math.cos(a) * 1.2, y + math.sin(a) * 1.2, .12), (.34, .28, .22), 'Strata', cl(STONE, q.uniform(.45, .65)), 8) for a in np.arange(7) * .9]; m.build(); 
    g = Mesh('Z17_G_Pen', (0, 12, .6)); g.xf = [lambda p: Vector((0, 12, .30)) + Euler((.16, -.12, 0)).to_matrix() @ Vector(p)]; r = .36; g.lathe((0, 0, 0), [(0, 0), (.10, .25), (.16, .40), (r * .9, 1.1), (r, 1.15), (r, 4.4), (r * .92, 4.7), (r * .92, 4.9), (0, 4.95)], 'Shiny', lambda p: (.95, .90, .82) if p[2] < 1.4 and False else (.86, .05, .06), 22); g.lathe((0, 0, .3), [(.12, 0), (.35, .82), (.37, .84)], 'Plain', WHITE, 22); g.lathe((0, 0, 1.75), [(r + .01, 0), (r + .05, .03), (r + .05, .16), (r + .01, .2)], 'Brass', GOLD, 22); g.box((0, -r - .06, 3.7), (.14, .10, 1.3), 'Brass', GOLD, .03); g.box((0, r - .02, 2.9), (.3, .06, 1.6), 'Plain', WHITE, .01); g.part()
    c = Mesh('Z17_G_Chain', (0, 12, 1.5))
    for k in range(3):                                                                          # exam papers taped round it while it is sealed
        for a in np.linspace(0, 2 * PI, 9)[:-1]: a += k * .3; z = 1.4 + .75 * k; R = 1.25 - .2 * k; p, b = [Vector((math.cos(t) * R, 12 + math.sin(t) * R, z + .18 * math.sin(t * 2 + k))) for t in (a, a + PI / 4 * .96)]; cu, cv = (k * 3 + int(a * 2)) % 4 / 4, .25 * ((k + int(a)) % 4); c.add([p, b, b + Vector((0, 0, .55)), p + Vector((0, 0, .55))], [[0, 1, 2, 3]], [[(cu + .01, cv + .01), (cu + .24, cv + .01), (cu + .24, cv + .24), (cu + .01, cv + .24)]], 'BeastPaper', (.70, .52, .92))
    c.paper(); v = Mesh('Z17_Veil', (0, 12, 1.6)); v.lathe((0, 12, .1), [(1.75, 0), (1.9, 1.4), (1.6, 3.4), (.9, 5.2)], 'CampVeil', (1, 1, 1), 28); v.paper()
    # the beast dozes behind the wall and leans its chin on it
    B = .60; T = Mesh('f'); T.go((-10.2, 2.7, -.2)); keep = lambda n: n[:6] == 'Beast_' and not any(k in n for k in ('Hurt', 'Heart', 'Flap', 'Tongue', 'Maw'))
    bring('Beast', keep, 'Z17_G_Beast', B, 0, (0, 0, 0), T, split=lambda n: {'Beast_PupilL': 'PupilL', 'Beast_PupilR': 'PupilR', 'Beast_Body': 'Body', 'Beast_LidL': 'LidL', 'Beast_LidR': 'LidR'}.get(n, 'Head')); m.hit((-10.2, 2.7, 0), 6.2, 5.4, 8)
    F = Mesh('Z17_Prize'); F.build() if False else None; bring('BeastProps', lambda n: n == 'BigPlane', 'Z17_G_Prize', .92, 0, (0, 0, 5.6), T, sit=False); g = Mesh('Z17_G_PrizeBase', (-10.2, 2.7, 0)); g.go((-10.2, 2.7, 0)); g.lathe((0, 0, 0), [(0, 0), (2.6, 0), (2.7, .15), (2.5, .4), (1.6, .5), (1.4, .9), (.42, 1.2), (.30, 4.4), (.6, 4.9), (0, 5.0)], 'Plain', WHITE, 28); g.lathe((0, 0, .5), [(1.62, 0), (1.68, .05), (1.62, .1)], 'Brass', GOLD, 28); g.part()
    m2 = Mesh('f'); HITS_ = [(-2.6, 1.0, 0, .8), (3.6, 13.2, 0, .7), (-2.4, 10.4, 0, .8), (1.9, 14.0, 0, .7), (12.4, .4, 0, 1.0), (-17.0, -.4, 0, 1.4)]
    rn = random.Random(17)
    for k, (x, y, z, r) in enumerate(HITS_): f = Mesh(f'Z17_Fog{k}', (x, y, z)); [crystal(f, x + math.cos(a) * r * .5 * rn.random(), y + math.sin(a) * r * .5 * rn.random(), z, r * rn.uniform(.8, 1.7), r * rn.uniform(.16, .28), (math.cos(a) * .4, math.sin(a) * .4), rn.random()) for a in np.arange(6) * 1.05]; [f.ball((x + s * r * .17, y - r * .72, z + r * .42), (r * .11, r * .05, r * .15), 'CampLamp', (1, .84, .45), 10) or f.ball((x + s * r * .17, y - r * .77, z + r * .40), (r * .05, r * .03, r * .08), 'Plain', INK, 8) for s in S]; f.ball((x, y - r * .38, z + r * .34), (r * .46, r * .40, r * .40), 'CampCrystal', (.16, .05, .32), 14); f.part()

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; n = int(a[0]); random.seed(n); globals()[f'z{n:02d}'](); ship(f'CampusZ{n:02d}')
