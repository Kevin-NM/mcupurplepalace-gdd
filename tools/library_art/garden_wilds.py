# Level 14, outside the old wall: the valley of the water wheel, the bamboo grove with its greenhouse, the terraces under the observatory and the back path,
# plus everything that moves there (GardenFolk). Shapes sit exactly on the blocks of garden_map.py, which also drives the rules.
# blender -b -P garden_wilds.py -- valley|grove|peak|folk
import sys; sys.path.insert(0, ".")
import garden_map as gm
from garden import *
import garden as g0
WHAT = sys.argv[sys.argv.index('--') + 1]
MAP = gm.build(); A = {a['name']: a for a in MAP['anchors']}
SAND = [(.92, .82, .70), (.84, .72, .64), (.96, .88, .76), (.80, .68, .62)]; SLATE = [(.62, .66, .76), (.72, .75, .82), (.56, .60, .70), (.78, .80, .84)]; LEAFY = [(.66, .74, .56), (.78, .80, .66), (.58, .68, .54), (.82, .82, .72)]
def rnd_(k): return random.Random(k)
def flat(m): o = m.build(False); o['flat'] = 1; return o


def lawn(m, x0, x1, y0, y1, z=0, holes=(), mat='Meadow', col=WHITE, step=1.5, skip=None, den=.16):
    """grass (or paving) over a rectangle, with any holes cut out"""
    rect = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]; r = rnd_(int(x0 * 7 + y0)); pts = []
    x = x0 + step
    while x < x1 - .3:
        y = y0 + step
        while y < y1 - .3:
            p = (x + r.uniform(-.3, .3), y + r.uniform(-.3, .3))
            if all(not in_pond(*p, h) and edge_dist(*p, h) > .4 for h in holes): pts.append(p)
            y += step
        x += step
    inside = lambda px, py: x0 - .01 < px < x1 + .01 and y0 - .01 < py < y1 + .01 and not any(in_pond(px, py, h) for h in holes) and not (skip and skip(px, py))
    field(m, [rect] + [list(h) for h in holes], pts, inside, mat, col, lambda a, b: z, den)


def clip_poly(P, x0, x1, y0, y1):
    for ax, lim, keep in ((0, x0, 1), (0, x1, -1), (1, y0, 1), (1, y1, -1)):
        o = []
        for i in range(len(P)):
            a, b = P[i - 1], P[i]; ia, ib = (a[ax] - lim) * keep >= 0, (b[ax] - lim) * keep >= 0
            if ia != ib: t = (lim - a[ax]) / (b[ax] - a[ax]); o.append(tuple(a[k] + (b[k] - a[k]) * t for k in (0, 1)))
            if ib: o.append(b)
        P = o
    return P


def strata(m, path, side, z0, z1, n, seed, cols, back=.35, wob=.16, depth=1.6, seg=.7, lead=0.):
    """a cliff made of paper sheets along a line. side +1: the open side is to the right of the direction of travel. every sheet steps back a little"""
    r = rnd_(seed); P = [Vector(path[0])]
    for a, b in zip(path, path[1:]):
        a, b = Vector(a), Vector(b); k = max(1, int((b - a).length / seg)); P += [a.lerp(b, (i + 1) / k) for i in range(k)]
    N_ = len(P); nr = []
    for i in range(N_): d = P[min(i + 1, N_ - 1)] - P[max(i - 1, 0)]; d.normalize(); nr.append(Vector((d.y, -d.x)) * side)
    run = [0]
    for i in range(N_ - 1): run.append(run[-1] + (P[i + 1] - P[i]).length)
    for k in range(n):
        a, b = z0 + (z1 - z0) * k / n, z0 + (z1 - z0) * (k + 1) / n; ph = r.uniform(0, 6); col = cl(cols[k % len(cols)], r.uniform(.94, 1.05)); low = cl(col, .74); pale = lerp(col, WHITE, .62); e = min(.05, (b - a) * .3)
        off = [lead - back * k - wob * (.5 + .5 * math.sin(run[i] * .9 + ph) * .7 + .3 * math.sin(run[i] * 2.3 + ph * 2)) for i in range(N_)]
        F = [P[i] + nr[i] * off[i] for i in range(N_)]; B = [P[i] + nr[i] * (off[i] - depth) for i in range(N_)]
        v = [(*p, a) for p in F] + [(*p, b - e) for p in F] + [(*(p - q * e), b) for p, q in zip(F, nr)] + [(*p, b) for p in B]; f = []; uv = []; c = []
        for i in range(N_ - 1):
            for j, cc in ((0, [low, low, col, col]), (1, [pale] * 4), (2, [cl(col, 1.05)] * 4)):
                q = [j * N_ + i, j * N_ + i + 1, (j + 1) * N_ + i + 1, (j + 1) * N_ + i]; u0, u1 = run[i] * .35, run[i + 1] * .35; w0, w1 = ((a * .35, b * .35), (.5, .5), (0, .5))[j]; t = [(u0, w0), (u1, w0), (u1, w1), (u0, w1)]
                if side < 0: q, t, cc = q[::-1], t[::-1], cc[::-1]
                f.append(q); uv.append(t); c.append(cc)
        for i in (0, N_ - 1):                                            # close both ends, a cut stack must not show its gaps
            q = [i, N_ * 2 + i, N_ * 3 + i]; o = len(v); v += [(*B[i], a)]; q = [i, o, N_ * 3 + i, N_ * 2 + i, N_ + i]; q = q if (i == 0) == (side > 0) else q[::-1]
            f.append(q); uv.append([(v[k][0] * .35 + v[k][1] * .35, v[k][2] * .35) for k in q]); c.append([cl(col, .92)] * 5)
        base = len(m.f); m.add(v, f, uv, 'Strata', WHITE)
        for i, q in enumerate(c): m.c[base + i] = q


def bank(m, P, z=0., deep=1.0, bed=True):
    """paper contours round a pool, and its bed"""
    n = len(P); cols = [(.93, .88, .78), (.80, .76, .72), (.66, .66, .70)]
    for k, (o0, z0, z1, c) in enumerate(((.26, -.14, .06, cols[0]), (.02, -.42, -.10, cols[1]), (-.30, -.85, -.36, cols[2]))):
        out, inn = grow(P, o0), grow(P, o0 - .55)
        for i in range(n):
            j = (i + 1) % n; a, d, e, f_ = inn[i], inn[j], out[j], out[i]; u0, u1 = i * .3, i * .3 + .3
            m.add([(*a, z + z1), (*d, z + z1), (*e, z + z1), (*f_, z + z1)], [[0, 1, 2, 3]], [[(u0, 0), (u1, 0), (u1, .3), (u0, .3)]], 'Strata', cl(c, 1.05)); m.add([(*a, z + z1), (*d, z + z1), (*d, z + z0), (*a, z + z0)], [[0, 3, 2, 1]], [[(u0, .4), (u0, .3), (u1, .3), (u1, .4)]], 'Strata', cl(c, .85))
            if k == 0: m.add([(*e, z + z1), (*f_, z + z1), (*f_, z - .05), (*e, z - .05)], [[0, 3, 2, 1]], [[(u0, .4), (u0, .3), (u1, .3), (u1, .4)]], 'Strata', cl(c, .9))
    if bed:
        D = grow(P, -.72); xs = [p[0] for p in D]; ys = [p[1] for p in D]; pts = [(x, y) for x in np.arange(min(xs), max(xs), 1.0) for y in np.arange(min(ys), max(ys), 1.0) if in_pond(x, y, D) and edge_dist(x, y, D) > .3]
        field(m, [D], pts, lambda x, y: in_pond(x, y, D), 'PondBed', WHITE, lambda x, y: z - .8 - .4 * deep * min(1, edge_dist(x, y, D) / 1.6), .22)


def water(name, P, z):
    w = Mesh(name); Q = grow(P, .10); xs = [p[0] for p in Q]; ys = [p[1] for p in Q]; pts = [(x, y) for x in np.arange(min(xs), max(xs), 1.0) for y in np.arange(min(ys), max(ys), 1.0) if in_pond(x, y, Q) and edge_dist(x, y, Q) > .4]; field(w, [Q], pts, lambda x, y: in_pond(x, y, Q), 'Water', WHITE, lambda x, y: z - .30, .1); flat(w)


def fall(name, x, y, w_, z0, z1, d=(0, -1)):
    """a sheet of falling water, uv like the one in the old garden"""
    fa = Mesh(name); d = Vector(d); s_ = Vector((-d.y, d.x)); prof = [(-.9, z1), (-.35, z1 - .03), (-.1, z1 - .4), (0, (z0 + z1) / 2), (.08, z0 + .6), (.22, z0)]; V_ = []; U_ = []; run = 0; full = sum(math.dist(p, q) for p, q in zip(prof, prof[1:]))
    for i, (o, z) in enumerate(prof):
        run += math.dist(prof[i - 1], prof[i]) if i else 0
        for j in range(9): q = Vector((x, y)) + d * o + s_ * ((j / 8 - .5) * w_ * (1 + .08 * i)); V_.append((q.x, q.y, z)); U_.append((j / 8, run / full * .97))
    F_ = [[i * 9 + j, i * 9 + j + 1, (i + 1) * 9 + j + 1, (i + 1) * 9 + j] for i in range(5) for j in range(8)]; fa.add(V_, F_, [[U_[k] for k in q] for q in F_], 'Water', WHITE); flat(fa)


def ribbon(m, pts, w_, z=.03, mat='Slab', seed=1):
    """stepping stones along a line"""
    r = rnd_(seed)
    for a, b in zip(pts, pts[1:]):
        a, b = Vector(a), Vector(b); k = max(1, int((b - a).length / 1.0))
        for i in range(k):
            q = a.lerp(b, (i + .5) / k); s_ = r.uniform(.44, .60) * w_; h = z if len(a) < 3 else 0
            sheet(m, ring_poly(q.x, q.y, s_ * 1.2, s_, 10, r.randrange(99), .10, 2.8, r.uniform(0, 3)), (q.z if len(q) > 2 else 0) - .03 + (h - .03), (q.z if len(q) > 2 else 0) + h + r.uniform(0, .02), cl(WARM, r.uniform(.86, 1.05)), mat, bev=.025, den=.8)
            anchor('slab', q.x, 0, q.y, .75)


def ramp(m, sl, mat='Slab', col=WARM, rail=None, thick=.5):
    """the visible top of a slope block"""
    x, y, hx, hz, lo, hi, yaw = sl['x'], sl['z'], sl['hx'], sl['hz'], sl['y0'], sl['y1'], sl['yaw']; v = Vector((math.sin(yaw), math.cos(yaw))); u = Vector((math.cos(yaw), -math.sin(yaw))); c = Vector((x, y)); n = max(6, int(hz * 3)); P = []; F_ = []; U = []
    for i in range(n + 1):
        t = i / n; q = c + v * hz * (2 * t - 1); z = lo + (hi - lo) * t
        for s_ in S: p = q + u * hx * s_; P += [(p.x, p.y, z + .01), (p.x, p.y, max(lo - thick, -.3) if thick < 5 else 0)]
        if i:
            a, b = (i - 1) * 4, i * 4; F_ += [[a, a + 2, b + 2, b], [a + 1, a, b, b + 1], [a + 2, a + 3, b + 3, b + 2]]; w0, w1 = (i - 1) / n * hz * .8, i / n * hz * .8; U += [[(0, w0), (hx, w0), (hx, w1), (0, w1)], [(w0, 0), (w0, .3), (w1, .3), (w1, 0)], [(w0, .3), (w0, 0), (w1, 0), (w1, .3)]]
    b = len(m.f); m.add(P, F_, U, mat, WHITE)
    for i in range(len(F_)): m.c[b + i] = cl(col, (1.0 if (i // 3) % 2 else .92) if i % 3 == 0 else .74)
    if rail:
        for s_ in S: m.tube([(*(c + v * hz * (2 * t - 1) + u * (hx - .06) * s_), lo + (hi - lo) * t + .5) for t in np.linspace(0, 1, 9)], .05, 'Paint', rail, 7); [m.box((*(c + v * hz * (2 * t - 1) + u * (hx - .06) * s_), lo + (hi - lo) * t + .22), (.09, .09, .6), 'Paint', rail, .015) for t in np.linspace(.04, .96, max(3, int(hz)))]
def SL(k): return [b for b in MAP['blocks'] if b['kind'] == 3][k]


def posts(m, box, seeds, high=0, skip=()):
    """every tree, lamp and bamboo of the map inside a box, drawn by the old garden's own tree builders"""
    r = rnd_(seeds); x0, x1, y0, y1 = box; k = 0
    for b in MAP['blocks']:
        if not (x0 <= b['x'] <= x1 and y0 <= b['z'] <= y1) or b['name'] not in ('tree', 'lamp', 'maple'): continue
        z = 0 if b['y0'] < 0 else gm.PLATEAU if b['x'] < -44 else gm.T1 if b['z'] < 48 and b['x'] > -5 else gm.T2 if b['z'] > 48 else 0
        nl = len(leaves); t = Mesh('tmp'); before = len(m.v)
        if b['name'] == 'lamp': lantern(m, b['x'], b['z']); m.xf.clear()
        elif b['name'] == 'maple': branchy(m, b['x'], b['z'], 5.6, seeds * 10 + k, 1, 1.9, 7, .24, .26, 1.25, 230, col=(.44, .32, .30))
        else:
            kind = (seeds + k * 5) % 7
            if kind < 2: branchy(m, b['x'], b['z'], r.uniform(4.6, 5.6), seeds * 10 + k, 1, 1.5, 6, .2, .25, 1.0, 170, col=(.44, .32, .30))
            elif kind < 4: branchy(m, b['x'], b['z'], r.uniform(4.4, 5.0), seeds * 10 + k, 2, 1.4, 6, .18, .24, 1.0, 170, col=(.56, .42, .34))
            elif kind < 6: pine(m, b['x'], b['z'], r.uniform(5.4, 6.4), seeds * 10 + k)
            else: willow(m, b['x'], b['z'], 4.8, seeds * 10 + k)
        k += 1
        if z:
            for i in range(before, len(m.v)): m.v[i] = Vector((m.v[i][0], m.v[i][1], m.v[i][2] + z))
            for l in leaves[nl:]: l['y'] += z


def rocks(m, spots, seed, cols=ROCK):
    r = rnd_(seed)
    for x, y, z in spots: s_ = r.uniform(.3, .75); stack(m, x, y, s_ * 1.2, s_, z - .1, z + s_ * r.uniform(.7, 1.3), 4, seed + int(x * 9), cols, .4, .14, pts=14)


# ================================================================ the valley
def valley():
    x0, x1, z0, z1 = gm.VALLEY; C_ = clip_poly(gm.CREEK, x0, x1, z0, z1); creek = spline(gm.CREEK, 3); hole = clip_poly(creek, x0, x1, z0 + .01, z1 - .01); PL, LG = gm.PLATEAU, gm.LEDGE; px = -44.6
    m = Mesh('ValleyGround'); lawn(m, px, x1, z0, z1, 0, [hole]); lawn(m, x0, px, z0, z1, PL); lawn(m, px, gm.MILL[0], -6.4, -4.4, PL, step=.8); m.build(False)
    b = Mesh('ValleyBank'); bank(b, creek); flat(b); water('CreekWater', creek, 0); fall('CreekFalls', -33.8, z1 - .1, 3.4, -.3, 6.4)
    c = Mesh('ValleyCliff'); strata(c, [(px, z0), (px, -9.6)], 1, -.1, PL, 5, 3, SAND, .0, .05, 1.2); strata(c, [(px, -2.8), (px, z1)], 1, -.1, PL, 5, 4, SAND, .0, .05, 1.2)
    stack(c, (x0 - 54.2) / 2, -11, (-54.2 - x0) / 2, 4.5, PL - .1, LG, 5, 21, SAND, .0, .010, 9.0, 60, jitter=.02)
    strata(c, [(x1 - .2, z1 + .1), (-32.0, z1 + .1)], -1, -.2, 8.4, 8, 5, SAND, .42, .5, 2.4); strata(c, [(-35.8, z1 + .1), (px - .5, z1 + .1)], -1, -.2, 8.8, 8, 6, SAND, .42, .5, 2.4); strata(c, [(px - .4, z1 + .1), (x0, z1 + .1)], -1, PL - .2, 10.4, 8, 7, SAND, .4, .5, 2.4); strata(c, [(-32.0, z1 + .9), (-35.8, z1 + .9)], -1, -.6, 6.4, 6, 8, SAND, .1, .1, 2.8)
    strata(c, [(x0 - .1, z1 + .4), (x0 - .1, z0 - .4)], -1, PL - .2, 11, 8, 9, SAND, .4, .6, 2.6); strata(c, [(x0, z0 - .1), (px + .4, z0 - .1)], -1, PL - .2, 9.6, 7, 10, SAND, .4, .5, 2.4); strata(c, [(px - .3, z0 - .1), (x1 - .2, z0 - .1)], -1, -.6, 8.0, 8, 11, SAND, .42, .5, 2.4)
    strata(c, [(x1 - .05, z0 - .2), (x1 - .05, -17.4)], -1, -.1, 7, 6, 12, SAND, .3, .4, 1.6); c.build(False)
    p = Mesh('ValleyProps'); ribbon(p, [(-21.4, -10.5), (-25, -10.6), (-29.4, -11.4)], 1, seed=2); ribbon(p, [(-38.2, -12.6), (-40.2, -11.4), (-40.4, -10.0)], 1, seed=3); posts(p, gm.VALLEY, 31)
    stack(p, A['press0']['x'], A['press0']['z'], 1.62, 1.62, -.1, 2.55, 7, 71, SAND, .08, .06, 2.4, 26, jitter=.03)      # tall rock by the frog's drum
    stack(p, A['frog0']['x'], A['frog0']['z'], 1.0, .9, -.1, .20, 1, 72, ROCK, .1, .06, 2.2, 22)
    rocks(p, [(-59, -3, PL), (-59.2, -20, PL), (-46, 3.2, PL), (-24, 2.8, 0), (-22.4, -24.8, 0), (-30, -25, 0), (-37.6, -21, 0), (-38.8, 2.8, 0), (-43.6, -24.6, 0), (-54.6, -5.4, PL), (-53.8, -16.6, PL), (-28.6, 2.6, 0)], 40, SAND)
    # the shrine that holds the first stamen
    sx, sy = A['stamen0']['x'], A['stamen0']['z']; sheet(p, ring_poly(sx, sy, .8, .8, 8, 1, 0, turn=.39), LG, LG + .10, WARM, 'Slab', den=.6)
    for qx in S:
        for qy in S: p.box((sx + qx * 1.1 - .2, sy + qy * 1.2, LG + 1.2), (.16, .16, 2.4), 'Paint', REDW, .02)
    roof(p, sx - .2, sy, 2.0, LG + 2.4, .2, LG + 3.5, .3, 4); p.lathe((sx - .2, sy, LG + 3.45), [(.18, 0), (.2, .08), (.08, .2), (.12, .3), (0, .45)], 'Brass', GOLD, 14)
    p.build(True)
    # ---- the mill
    h = Mesh('Mill'); mx0, mx1, my0, my1 = gm.MILL; dx, dy, hw, dh = gm.MILLDOOR; W_ = 'Plaster'; H = 4.6; cream = lambda v: (.66, .62, .60) if v[2] < .5 else (1, .97, .90)
    def wall(ax, ay, bx, by, a, b): h.box(((ax + bx) / 2, (ay + by) / 2, (a + b) / 2), (abs(bx - ax) + .30, abs(by - ay) + .30, b - a), W_, cream, .03, None, .3)
    wall(mx0, my0, dx - hw - .15, my0, 0, H); wall(dx + hw + .15, my0, mx1 + .1, my0, 0, H); wall(dx - hw, my0, dx + hw, my0, dh, H); wall(mx1 + .15, my0, mx1 + .15, my1, 0, H); wall(mx0, my1 + .15, mx1, my1 + .15, 0, H); wall(mx0 - .15, my0, mx0 - .15, -6.55, PL, H); wall(mx0 - .15, -4.25, mx0 - .15, my1, PL, H); wall(mx0 - .15, my0, mx0 - .15, my1, 0, PL - .02); wall(mx0 - .15, -6.4, mx0 - .15, -4.4, 4.3, H)
    for x in (mx0 - .1, mx1 + .2):
        for y in (my0 - .05, my1 + .2): h.box((x, y, H / 2), (.34, .34, H), 'Wood', WOODD, .03)
    for y in (my0 - .16, my1 + .31): h.box(((mx0 + mx1) / 2, y, H - .1), (mx1 - mx0 + .5, .16, .24), 'Wood', WOODD, .03); h.box(((mx0 + mx1) / 2, y, 2.75), (mx1 - mx0 + .4, .12, .16), 'Wood', WOODL, .02)
    for q in S: h.box((dx + q * (hw + .10), my0 - .18, dh / 2), (.20, .14, dh + .1), 'Wood', WOODD, .02)
    h.box((dx, my0 - .18, dh + .10), (2 * hw + .5, .16, .22), 'Wood', WOODD, .02)
    cx = (mx0 + mx1) / 2; ry0, ry1 = my0 - .7, my1 + .9; hx = (mx1 - mx0) / 2 + .8; n = 9
    for q in S:                                                       # gable roof
        v = [(cx + q * (hx * (1 - t) ), y, H - .15 + 2.2 * (1 - (1 - t) ** 1.25)) for t in np.linspace(0, 1, n) for y in (ry0, ry1)]; f = [[2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2] for i in range(n - 1)]; f = f if q < 0 else [k[::-1] for k in f]
        h.add(v, f, [[((v[k][1] - ry0) * 1.2, (k // 2) / n * 3.2) for k in z] for z in f], 'RoofTile', (.36, .42, .50)); h.tube([v[0], v[1]], .06, 'Paint', GOLDC, 6)
        for y in (ry0, ry1): h.tube([v[i * 2 + (y == ry1)] for i in range(n)], .08, 'Paint', (.28, .34, .42), 7)
    h.tube([(cx, ry0, H + 2.1), (cx, ry1, H + 2.1)], .12, 'Paint', (.26, .32, .40), 8)
    for y in (my0 - .15, my1 + .3): h.add([(mx0 - .3, y, H), (mx1 + .3, y, H), (cx, y, H + 1.95)], [[0, 1, 2] if y < 0 and y < my0 else [2, 1, 0]], [[(0, 0), (1.4, 0), (.7, .6)]], W_, (1, .97, .90))
    h.lathe((cx, my0 - .16, H + .75), [(.42, 0), (.46, .02), (.46, .08), (.40, .09), (.38, .05), (0, .05)], 'Wood', WOODD, 24, (0, -1, 0))
    ramp(h, SL(0), 'Wood', WOODL, REDW); st = [b_ for b_ in MAP['blocks'] if b_['name'] == 'millstone'][0]; h.lathe((st['x'], st['z'], 0), [(.62, 0), (.62, .5), (.56, .52), (.56, .62), (.50, .96), (.12, 1.0), (.12, 1.5), (0, 1.5)], 'Strata', STONE, 24)
    for i in range(5): h.ball((mx1 - .5 - (i % 2) * .5, my1 - .5 - (i // 2) * .5, .28), (.30, .26, .30), 'Cloth', (.90, .80, .58), 12)
    h.box((-38.0, gm.WHEEL[2] - .8, .7), (.3, .3, 1.9), 'Wood', WOODD, .03); h.box((-38.0, gm.WHEEL[2] + .8, .7), (.3, .3, 1.9), 'Wood', WOODD, .03); h.box((-38.0, gm.WHEEL[2], 1.55), (.36, 2.0, .2), 'Wood', WOODD, .03)
    h.build(True)


# ================================================================ bamboo and the greenhouse
def grove():
    x0, x1, z0, z1 = gm.GROVE; m = Mesh('GroveGround'); lawn(m, x0, x1, z0, z1, 0); m.build(False); r = rnd_(5)
    c = Mesh('GroveCliff')
    for path, sd in (([(x0, z1 + .1), (x1, z1 + .1)], -1), ([(x1 + .1, z1 + .4), (x1 + .1, z0 - .4)], 1), ([(x0, z0 - .1), (x1, z0 - .1)], 1)): strata(c, path, -sd if path[0][1] > z1 and sd == -1 else sd * -1, -.2, 8.4, 8, 50 + int(path[0][0]), LEAFY, .4, .5, 2.4)
    strata(c, [(x0 + .05, z0 - .2), (x0 + .05, -17.4)], 1, -.1, 7, 6, 57, LEAFY, .3, .4, 1.6); c.build(False)
    b = Mesh('GroveStalks'); k = 0
    for a in MAP['anchors']:
        if a['name'] == 'bamboo': bamboo(b, a['x'], a['z'], int(7 + a['r'] * 2.6), 60 + k, a['r'] * .86); k += 1
    b.build(True)
    p = Mesh('GroveProps'); bx, by, hw = gm.BOLT; posts(p, gm.GROVE, 61); ribbon(p, [(21.4, -6.8), (26, -7.2), (31.4, -9.6), (35.6, -6.0), (34.4, -2.4), (35.6, .4)], .9, seed=6); ribbon(p, [(44.0, .4), (44.6, -4), (46.0, -7.0)], .9, seed=7); ribbon(p, [(41.4, -14.4), (44.0, -11.0), (45.8, -8.0)], .9, seed=8)
    y = z0 + .15                                                       # the fence: split bamboo, tied with rope
    while y < z1:
        if abs(y - by) > hw + .12: h = 3.3 + r.uniform(-.16, .16); p.tube([(gm.FENCE, y, 0), (gm.FENCE + r.uniform(-.03, .03), y, h)], .075, 'Paint', cl((.72, .74, .40), r.uniform(.84, 1.1)), 6)
        y += .17
    for z in (.7, 1.9, 3.0):
        for a, c_ in ((z0, by - hw - .1), (by + hw + .1, z1)): p.tube([(gm.FENCE - .10, a, z), (gm.FENCE - .10, c_, z)], .06, 'Paint', (.62, .56, .30), 6); p.tube([(gm.FENCE + .10, a, z), (gm.FENCE + .10, c_, z)], .06, 'Paint', (.62, .56, .30), 6)
    for q in S: p.box((gm.FENCE, by + q * (hw + .14), 1.7), (.26, .24, 3.5), 'Wood', WOODD, .03)
    p.box((gm.FENCE, by, 3.0), (.30, 2 * hw + .8, .26), 'Wood', WOODD, .03); tilecap(p, [(gm.FENCE, by - hw - .5, 3.2), (gm.FENCE, by + hw + .5, 3.2)], .42, .26)
    h_ = A['hive']; p.box((h_['x'], h_['z'], .35), (.12, .12, .7), 'Wood', WOODD, .02); p.lathe((h_['x'], h_['z'], .66), [(0, 0), (.42, 0), (.52, .12), (.56, .28), (.52, .46), (.40, .64), (.22, .78), (.06, .84), (0, .85)], 'Kraft', (1, .82, .42), 22)
    for i in range(6): p.lathe((h_['x'], h_['z'], .74 + i * .115), [((.53, .575, .56, .50, .40, .27)[i], 0), ((.55, .595, .58, .52, .42, .29)[i], .03), ((.53, .57, .55, .48, .37, .24)[i], .06)], 'Kraft', (.94, .70, .30), 22)
    p.lathe((h_['x'], h_['z'] - .54, .86), [(.11, 0), (.11, .02), (0, .02)], 'Paint', INKC, 14, (0, -1, 0)); rocks(p, [(41.8, 8.6, 0), (60.6, 8.4, 0), (60.8, -22, 0), (42.0, -22.6, 0), (22.8, 8.4, 0), (23, -22.6, 0), (57, -21.6, 0), (39, 8.8, 0)], 70, LEAFY); p.build(True)
    # ---- the greenhouse: white iron, a curved roof, benches of pots
    g = Mesh('Glasshouse'); hx0, hx1, hy0, hy1 = gm.HOUSE; WI = (.94, .97, .95); GR = (.36, .62, .52); H = 2.7; cy = (hy0 + hy1) / 2; hw = (hy1 - hy0) / 2; dy = -7.0
    arch = lambda t: (cy - hw * math.cos(PI * t), H + 2.3 * math.sin(PI * t) ** .85)
    for i in range(12):
        x = hx0 + (hx1 - hx0) * i / 11; g.tube([(x, *arch(t)) for t in np.linspace(0, 1, 15)], .045 if i % 11 else .08, 'Paint', WI, 7)
        for y in (hy0, hy1): g.box((x, y, H / 2), (.08, .10, H), 'Paint', WI, .012)
    for t in np.linspace(0, 1, 9): y, z = arch(t); g.tube([(hx0, y, z), (hx1, y, z)], .035, 'Paint', WI, 6)
    for x in (hx0, hx1):
        for i in range(11):
            y = hy0 + (hy1 - hy0) * i / 10; t = math.acos(max(-1, min(1, -(y - cy) / hw))) / PI
            if x == hx0 and abs(y - dy) < 1.15: g.box((x, y, (2.5 + arch(t)[1]) / 2), (.06, .06, arch(t)[1] - 2.5), 'Paint', WI, .01); continue
            g.box((x, y, arch(t)[1] / 2), (.06, .06, arch(t)[1]), 'Paint', WI, .01)
        g.box((x, cy, H), (.10, hy1 - hy0, .10), 'Paint', WI, .015)
    for q in S: g.box((hx0, dy + q * 1.24, 1.25), (.16, .14, 2.6), 'Paint', GR, .02)
    g.box((hx0, dy, 2.56), (.16, 2.64, .16), 'Paint', GR, .02)
    for y in (hy0, hy1): g.box(((hx0 + hx1) / 2, y, .22), (hx1 - hx0, .22, .50), 'Strata', (.86, .84, .80), .03); g.box(((hx0 + hx1) / 2, y, H), (hx1 - hx0 + .1, .10, .10), 'Paint', WI, .015); g.box(((hx0 + hx1) / 2, y, 1.6), (hx1 - hx0, .06, .06), 'Paint', WI, .01)
    for a, b_ in ((hy0, dy - 1.2), (dy + 1.2, hy1)): g.box((hx0, (a + b_) / 2, .22), (.22, b_ - a, .5), 'Strata', (.86, .84, .80), .03)
    g.box((hx1, cy, .22), (.22, hy1 - hy0, .5), 'Strata', (.86, .84, .80), .03)
    lawn(g, hx0, hx1, hy0, hy1, .035, mat='Slab', col=(.92, .88, .80), step=1.2, den=.5); r = rnd_(8)
    for y in (-10.8, -3.2):
        g.box((50.7, y, .84), (4.2, 1.0, .08), 'Wood', WOODL, .02)
        for x in (48.8, 50.7, 52.6): g.box((x, y, .42), (.10, .8, .84), 'Wood', WOODD, .015)
        for i in range(8):
            x = 48.9 + i * .52; yy = y + r.uniform(-.22, .22); s_ = r.uniform(.8, 1.2); g.lathe((x, yy, .88), [(0, 0), (.10 * s_, 0), (.14 * s_, .20 * s_), (.16 * s_, .20 * s_), (.16 * s_, .24 * s_), (0, .22 * s_)], 'Strata', cl((.86, .50, .34), r.uniform(.85, 1.1)), 12); bush(11 if i % 3 else 8, x, .88 + .42 * s_, yy, .20 * s_, 26, .13)
    px, py, pr = gm.PLOT; g.lathe((px, py, 0), [(pr + .22, -.02), (pr + .22, .20), (pr + .16, .24), (pr + .04, .24), (pr, .18), (pr, .02)], 'Slab', (.88, .84, .78), 30); g.lathe((px, py, 0), [(pr + .02, .13), (pr * .6, .18), (0, .20)], 'Strata', (.46, .33, .26), 24)
    l_ = A['lantern']; g.lathe((l_['x'], l_['z'], 0), [(.34, 0), (.34, .06), (.12, .12), (.09, .46), (.30, .54), (.32, .60), (0, .62)], 'Brass', GOLD, 20); g.build(False)
    gl = Mesh('Panes')                                                 # glass: a thin sheen over the frame
    for i in range(11):
        xa, xb = hx0 + (hx1 - hx0) * i / 11, hx0 + (hx1 - hx0) * (i + 1) / 11
        for a, b_ in zip(np.linspace(0, 1, 9), np.linspace(0, 1, 9)[1:]): p0, p1 = arch(a), arch(b_); gl.add([(xa, *p0), (xb, *p0), (xb, *p1), (xa, *p1)], [[0, 1, 2, 3]], [[(.5, .5)] * 4], 'FiberGlass', cl((.62, .84, .82), .7 + .5 * ((i * 7 + int(a * 8) * 3) % 5) / 5))
        for y in (hy0, hy1): gl.add([(xa, y, .45), (xb, y, .45), (xb, y, H), (xa, y, H)], [[0, 1, 2, 3]], [[(.5, .5)] * 4], 'FiberGlass', cl((.62, .84, .82), .7 + .5 * (i * 3 % 5) / 5))
    flat(gl)


# ================================================================ the terraces, the observatory and the back path
def moon(m, z0, z1, x0, x1, y, hw, dh, base, H, col=(1, .985, .95)):
    """a plaster curtain wall with a doorway"""
    for a, b in ((x0, hw[0]), (hw[1], x1)):
        n = max(1, int((b - a) / 1.6))
        for i in range(n): u0, u1 = a + (b - a) * i / n, a + (b - a) * (i + 1) / n; m.box(((u0 + u1) / 2, y, (base + H) / 2), (u1 - u0 + .02, .5, H - base), 'Plaster', lambda v: (.60, .62, .70) if v[2] < base + .55 else col, .02, None, .3)
    m.box(((hw[0] + hw[1]) / 2, y, (base + dh + H) / 2), (hw[1] - hw[0], .5, H - base - dh), 'Plaster', col, .02, None, .3)


def peak():
    T1, T2, DK = gm.T1, gm.T2, gm.DECK; x0, x1, z0, z1 = gm.PEAK; tx0 = gm.TRAIL[0]; tank = [tuple(p) for p in gm.TANK]; bx0, bx1 = -18.6, -9.4
    m = Mesh('PeakGround'); lawn(m, x0, x1, z0, 31, 0, [[(5.4, 24.4), (9.2, 24.4), (9.2, 30.9), (5.4, 30.9)]]); lawn(m, x0, x1, 31, 48.4, T1); lawn(m, x0, 5.3, 28.6, 31, T1, step=1.1); lawn(m, 9.3, x1, 28.6, 31, T1, step=1.1); lawn(m, bx0, bx1, 20.9, 21.6, 0, step=.5); lawn(m, x0, x1, 48.2, z1, T2, [tank]); lawn(m, tx0, x0, 51.4, z1, T2); lawn(m, bx0, bx1, 50.2, 51.5, T2, step=.8); lawn(m, bx0, bx1, 41.4, 45.1, T2, step=.9); lawn(m, bx0, bx1, 31.4, 34.6, T2, step=.9); lawn(m, bx0, bx1, 29.6, 31.4, gm.RIDGE + .9, step=.8); lawn(m, bx0, bx1, 34.4, 41.6, 0, step=1.4, mat='Strata', col=(.48, .46, .54), den=.3); m.build(False)
    c = Mesh('PeakCliff')
    strata(c, [(x0, 28.6), (5.3, 28.6)], 1, -.1, T1, 4, 80, SLATE, .0, .05, 1.2); strata(c, [(9.3, 28.6), (x1, 28.6)], 1, -.1, T1, 4, 81, SLATE, .0, .05, 1.2); strata(c, [(x0, 48.2), (x1, 48.2)], 1, T1 - .1, T2, 6, 82, SLATE, .0, .05, 1.2)
    strata(c, [(x1 + .1, z0 - .4), (x1 + .1, 48)], -1, -.2, 9.4, 8, 83, SLATE, .4, .5, 2.4); strata(c, [(x1 + .1, 47), (x1 + .1, z1 + .6)], -1, T2 - 1, 12.4, 8, 84, SLATE, .4, .5, 2.4); strata(c, [(tx0, z1 + .1), (x1, z1 + .1)], 1, T2 - .4, 12, 8, 85, SLATE, .4, .6, 2.4)
    strata(c, [(x0 + .25, z0 + .2), (x0 + .25, 50)], 1, -.2, 9.6, 8, 86, SLATE, .22, .3, 1.8)
    strata(c, [(tx0 + .1, 51), (tx0 + .1, z1 + .4)], 1, T2 - .4, 12, 7, 87, SLATE, .4, .4, 2.4); strata(c, [(tx0, 51.4), (bx0, 51.4)], -1, T2 - .4, 11.4, 6, 88, SLATE, .12, .2, 2.4); strata(c, [(bx1, 51.4), (x0 + .4, 51.4)], -1, T2 - .4, 11.4, 6, 89, SLATE, .12, .2, 2.4)
    strata(c, [(bx0, 51.4), (bx0, 21.2)], -1, -.2, 11.4, 9, 90, SLATE, .10, .18, 2.4); strata(c, [(bx1, 21.2), (bx1, 51.4)], -1, -.2, 11.4, 9, 91, SLATE, .10, .18, 2.4)
    strata(c, [(bx0, 41.4), (bx1, 41.4)], 1, -.2, T2, 7, 92, SLATE, .0, .05, .8); strata(c, [(bx0, 34.6), (bx1, 34.6)], -1, -.2, T2, 7, 93, SLATE, .0, .05, .8); strata(c, [(bx0, 31.4), (bx1, 31.4)], -1, T2 - .1, gm.RIDGE + .9, 5, 94, SLATE, .0, .05, .8)
    for y0, y1 in ((51.4, 54.6), (59.4, z1)): stack(c, -8.4, (y0 + y1) / 2, 1.0, (y1 - y0) / 2, T2 - .1, 9.5, 7, 95 + int(y0), SLATE, .12, .05, 5, 34)
    c.build(False)
    b = Mesh('PeakBank'); bank(b, tank, T2, .3); BR = [p for p in ((-19.0, 45.0), (-16.4, 44.8), (-14, 44.7), (-11.6, 44.9), (-9.0, 45.1), (-9.0, 47.7), (-9.0, 50.4), (-11.6, 50.6), (-14, 50.7), (-16.4, 50.5), (-19.0, 50.3), (-19.0, 47.7))]; bank(b, BR, T2, .3); flat(b); water('TankWater', tank, T2); water('BrookWater', BR, T2); fall('BrookFalls', bx1 + .1, 47.7, 2.0, T2 - .3, 10.2, (-1, 0)); fall('TankFalls', x1 + .1, 55.4, 1.6, T2, 10.6, (-1, 0))
    p = Mesh('PeakProps'); ramp(p, SL(1), 'Slab', WARM, REDW); posts(p, (x0, x1, z0, z1), 101); ribbon(p, [(7.3, 21.6), (7.3, 24.2)], 1, seed=11)
    for a, d in (((7.3, 31.4), (7.2, 43.4)), ((8.0, 36.0), (13.0, 38.0))):
        a, d = Vector(a), Vector(d); k = int((d - a).length / 1.0)
        for i in range(k): q = a.lerp(d, (i + .5) / k); sheet(p, ring_poly(q.x, q.y, .62, .5, 10, i, .1, 2.8, i), T1 - .02, T1 + .045, cl(WARM, .9 + .04 * (i % 4)), 'Slab', bev=.025, den=.8); anchor('slab', q.x, T1, q.y, .75)
    sx, sz, hw, dh = gm.STONE; moon(p, 0, 0, x0, x1, sz, (sx - hw, sx + hw), dh, T1, 6.4); tilecap(p, [(x, sz, 6.4 + .10 * math.sin(x * .8)) for x in np.linspace(x0, x1, 30)], .55, .34)
    for q in S: p.box((sx + q * (hw + .14), sz, T1 + dh / 2), (.28, .70, dh + .1), 'Strata', (.72, .74, .82), .04)
    p.box((sx, sz, T1 + dh + .16), (2 * hw + .9, .72, .32), 'Strata', (.72, .74, .82), .04)
    for wx in (-1.6, 2.4, 12.4, 17, 21.4): p.lathe((wx, sz - .26, T1 + 2.6), [(.62, 0), (.68, .03), (.68, .08), (.60, .09), (.58, .02), (0, .02)], 'Paint', NAVY, 28, (0, -1, 0)); lattice(p, (wx - .42, sz - .28), (wx + .42, sz - .28), T1 + 2.18, T1 + 3.02, GOLDC, 3, .018)
    px, py, pr = gm.PLATE; p.lathe((px, py, T1), [(pr + .30, -.02), (pr + .30, .05), (pr + .22, .08), (pr + .04, .08), (pr + .02, .02)], 'Slab', (.86, .82, .76), 36)
    p.tube([(px - 1.2, py + .6, T1 + .06), (px - 3.4, sz - .8, T1 + .06), (sx + hw + .6, sz - .5, T1 + .06), (sx + hw + .5, sz - .38, T1 + dh)], .05, 'Brass', GOLD, 7)
    rocks(p, [(-2.6, 22.6, 0), (22.6, 23, 0), (22.8, 28, 0), (-2.8, 30.2, T1), (22.8, 31, T1), (22.4, 47, T1), (-2.6, 47.0, T1), (22.6, 49.6, T2), (12.8, 60.8, T2), (21, 58, T2), (-20.8, 52.8, T2), (-20.6, 61, T2), (-5.4, 60.8, T2), (-17.4, 43, T2), (-10.4, 42.6, T2), (-10.2, 32.4, T2)], 110, SLATE)
    # pipe and trough from the basin to the dome
    p.tube([(12.4, 55.8, T2 + .16), (11.0, 56.6, T2 + .5), (10.2, 57.6, T2 + .8)], .16, 'Brass', (.80, .54, .30), 10); p.tube([(9.4, 57.6, T2 + .8), (7.6, 57.4, T2 + 1.4), (6.4, 57.3, T2 + 1.9)], .12, 'Brass', (.80, .54, .30), 10); p.box((10.2, 57.6, T2 + .5), (.5, .8, 1.2), 'Wood', WOODD, .04)
    # ---- the observatory
    cx, cz, R, r_ = gm.DOME; sheet(p, ring_poly(cx, cz, R + .12, R + .12, 48, 1, 0), T2 - .1, T2 + .28, (.80, .78, .82), 'Slab', den=.5)
    for i in range(24):
        a0, a1 = 2 * PI * i / 24, 2 * PI * (i + 1) / 24; v = [(cx + R * math.cos(a), cz + R * math.sin(a), z) for z in (T2, T2 + .8, DK - .16) for a in (a0, a1)]; p.add(v, [[0, 1, 3, 2], [2, 3, 5, 4]], [[(i * .3, 0), (i * .3 + .3, 0), (i * .3 + .3, .24), (i * .3, .24)], [(i * .3, .24), (i * .3 + .3, .24), (i * .3 + .3, .7), (i * .3, .7)]], 'Plaster', lambda q: (.60, .62, .72) if q[2] < T2 + .82 else (1, .98, .93))
    sheet(p, ring_poly(cx, cz, R + .10, R + .10, 48, 1, 0), DK - .18, DK, (.86, .82, .76), 'Slab', den=.5)
    for i in range(9):
        a = -PI / 2 + (i - 4) * .7 + .35
        if abs((a + PI / 2 + PI) % (2 * PI) - PI) > .5 and abs((a + 2 * PI) % (2 * PI) - PI) > .6: p.box((cx + (R + .01) * math.cos(a), cz + (R + .01) * math.sin(a), T2 + 1.45), (.10, .74, .96), 'Paint', NAVY, .02, (0, 0, a)); p.box((cx + (R + .05) * math.cos(a), cz + (R + .05) * math.sin(a), T2 + 1.45), (.06, .54, .76), 'Glow', (1, .82, .46), .02, (0, 0, a))
    D = Mesh('Dome'); n = 56; WH = 1.35; hem = lambda e: (r_ * math.cos(e), DK + WH + (r_ + .15) * math.sin(e)); inside = lambda a: abs((a + PI / 2 + PI) % (2 * PI) - PI) < .235 or abs((a + 2 * PI) % (2 * PI) - PI) < .45
    prof = [(r_, DK), (r_, DK + WH)] + [hem(e) for e in np.linspace(.12, PI / 2, 11)]
    for i in range(n):
        a0, a1 = 2 * PI * i / n, 2 * PI * (i + 1) / n; mid = (a0 + a1) / 2; front = abs((mid + PI / 2 + PI) % (2 * PI) - PI) < .235
        for j in range(len(prof) - 1):
            (q0, h0), (q1, h1) = prof[j], prof[j + 1]
            if inside(mid) and h1 <= DK + 2.3 + .2 or front and j < len(prof) - 3: continue
            v = [(cx + q0 * math.cos(a0), cz + q0 * math.sin(a0), h0), (cx + q0 * math.cos(a1), cz + q0 * math.sin(a1), h0), (cx + q1 * math.cos(a1), cz + q1 * math.sin(a1), h1), (cx + q1 * math.cos(a0), cz + q1 * math.sin(a0), h1)]; f = [0, 1, 2, 3] if q1 > .01 else [0, 1, 2]
            D.add(v, [f], [[(i * .25 + (k in (1, 2)) * .25, j * .22 + (k > 1) * .22) for k in f]], 'Plaster' if j == 0 else 'RoofTile', (1, .98, .93) if j == 0 else ((.38, .62, .66) if i % 8 < 4 else (.44, .68, .70)))
    for i in range(8): a = 2 * PI * i / 8 + .39; D.tube([(cx + (q + .02) * math.cos(a), cz + (q + .02) * math.sin(a), h) for q, h in prof[1:]], .05, 'Brass', GOLD, 7)
    D.lathe((cx, cz, 0), [(r_ + .02, DK + WH - .06), (r_ + .12, DK + WH - .04), (r_ + .12, DK + WH + .06), (r_ + .02, DK + WH + .10)], 'Brass', GOLD, 48)
    for a, w_ in ((-PI / 2, .25), (PI, .47)):
        for q in S: b_ = a + q * w_; D.tube([(cx + (u + .03) * math.cos(b_), cz + (u + .03) * math.sin(b_), h) for u, h in (prof if a < 0 else prof[:4])], .07, 'Paint', NAVY, 7)
    D.lathe((cx, cz, prof[-1][1] - .04), [(.22, 0), (.26, .06), (.10, .14), (.16, .26), (.10, .40), (.03, .60), (0, .62)], 'Brass', GOLD, 16)
    for i in range(10): a = 2 * PI * i / 10 + .2; D.tube([(cx + (R - .08) * math.cos(a), cz + (R - .08) * math.sin(a), DK), (cx + (R - .08) * math.cos(a), cz + (R - .08) * math.sin(a), DK + .16)], .03, 'Brass', GOLD, 5)
    D.build(False); ramp(p, SL(2), 'Slab', WARM, REDW)
    s_ = Mesh('Scope'); q = [b_ for b_ in MAP['blocks'] if b_['name'] == 'scope'][0]; sx, sy = q['x'], q['z']; d_ = Vector((0, -.62, .78)).normalized(); c0 = Vector((sx, sy, DK + 1.35)); s_.lathe((sx, sy, DK), [(.52, 0), (.52, .10), (.20, .16), (.14, .9), (.22, 1.1), (0, 1.12)], 'Brass', (.72, .48, .28), 18); s_.tube([c0 - d_ * .7, c0 + d_ * .5], .19, 'Paint', NAVY, 16); s_.tube([c0 + d_ * .4, c0 + d_ * 1.5], .25, 'Paint', cl(NAVY, 1.2), 18)
    for t in (-.72, .42, 1.46): s_.tube([c0 + d_ * t, c0 + d_ * (t + .10)], .28 if t > 0 else .22, 'Brass', GOLD, 18)
    s_.build(False)
    # the long slide home: red lacquer edges, pale boards
    sl = SL(3); ramp(p, sl, 'Wood', (.94, .72, .50), None, 9)
    for q in S: p.tube([(sl['x'] + q * (sl['hx'] - .12), sl['z'] - sl['hz'] + 2 * sl['hz'] * t, sl['y0'] + (sl['y1'] - sl['y0']) * t + .16) for t in np.linspace(0, 1, 20)], .16, 'Paint', REDW, 8)
    p.build(True)
    json.dump(leaves, open('GardenWildLeaves-peak.json', 'w'))


# ================================================================ whoever and whatever moves out there
def folk():
    def loose(name, pivot=(0, 0, 0)):
        m = Mesh(name, pivot)
        def done(): flat(m)
        return m, done
    BLK = (.13, .11, .17)
    def eye(m, x, y, z, r, turn=0, lid=None): m.ball((x, y, z), (r, r * .5, r * 1.12), 'Plain', WHITE, 14); m.ball((x, y - r * .30, z), (r * .52, r * .32, r * .62), 'Shiny', BLK, 12); m.ball((x + r * .18, y - r * .56, z + r * .26), r * .16, 'Plain', WHITE, 6)
    # the bed by the cherry tree, the same as the one in the greenhouse
    m, d = loose('SoilBed'); pr = .95; m.lathe((0, 0, 0), [(pr + .22, -.02), (pr + .22, .20), (pr + .16, .24), (pr + .04, .24), (pr, .18), (pr, .02)], 'Slab', (.88, .84, .78), 30); m.lathe((0, 0, 0), [(pr + .02, .13), (pr * .6, .18), (0, .20)], 'Strata', (.46, .33, .26), 24)
    for k in range(5): m.lathe((pr * .55 * math.cos(k * 1.257), pr * .55 * math.sin(k * 1.257), .15), [(.17, 0), (.12, .07), (0, .10)], 'Strata', (.38, .26, .20), 12)
    d()
    # side gates of the old garden: a moon gate in miniature, and the paper screen that closes it
    m, d = loose('SideGate'); w_ = gm.GATE_W; H = 3.2
    for q in S: m.box((q * (w_ + .36), 0, H / 2), (.66, .56, H), 'Plaster', lambda v: (.62, .64, .70) if v[2] < .42 else (1, .985, .95), .04); m.box((q * (w_ + .02), 0, H / 2), (.14, .66, H), 'Paint', NAVY, .03)
    m.box((0, 0, 2.78), (2 * w_ + 1.0, .60, .40), 'Plaster', (1, .985, .95), .04); m.box((0, 0, 2.62), (2 * w_ + .1, .66, .12), 'Paint', NAVY, .03); tilecap(m, [(-w_ - .9, 0, H), (0, 0, H + .10), (w_ + .9, 0, H)], .56, .36); d()
    m, d = loose('GateLeaf'); m.box((0, 0, 1.28), (2 * w_, .07, 2.56), 'Paper', (.98, .94, .86), .02)
    for q in S: m.box((q * (w_ - .05), 0, 1.28), (.12, .12, 2.56), 'Paint', REDW, .02)
    for z in (.06, 1.28, 2.50): m.box((0, 0, z), (2 * w_, .12, .12), 'Paint', REDW, .02)
    for q in S:
        lattice(m, (-w_ + .12, q * .05), (w_ - .12, q * .05), .14, 1.22, REDW, 4, .02)
        for i in range(5): a = i * 2 * PI / 5 + PI / 2; m.ball((.24 * math.cos(a), q * .055, 1.88 + .24 * math.sin(a)), (.17, .012, .17), 'Plain', (.80, .62, .92), 12)
        m.ball((0, q * .07, 1.88), (.09, .02, .09), 'Plain', (.98, .84, .40), 10)
    d()
    dx, dy, hw, dh = gm.MILLDOOR; m, d = loose('MillDoor')
    for i in range(6): m.box((-hw + (i + .5) * 2 * hw / 6, 0, dh / 2), (2 * hw / 6 - .015, .12, dh), 'Wood', cl(WOODL, .86 + .05 * (i % 3)), .015)
    for z in (.4, 1.8): m.box((0, -.08, z), (2 * hw - .1, .06, .18), 'Wood', WOODD, .015)
    m.lathe((0, -.08, 1.12), [(.34, 0), (.36, .03), (.30, .05), (.26, .02), (0, .02)], 'Brass', GOLD, 20, (0, -1, 0)); d()
    x, z, y, r = gm.WHEEL; m, d = loose('Wheel')                         # axis along x
    for q in S:
        m.tube([(q * .42, r * .90 * math.cos(a), r * .90 * math.sin(a)) for a in np.linspace(0, 2 * PI, 33)], .07, 'Wood', WOODD, 7); m.tube([(q * .42, r * .55 * math.cos(a), r * .55 * math.sin(a)) for a in np.linspace(0, 2 * PI, 25)], .05, 'Wood', WOODD, 6)
        for i in range(8): a = i * PI / 4; m.box((q * .42, r * .46 * math.cos(a), r * .46 * math.sin(a)), (.07, r * .92, .10), 'Wood', WOODL, .012, (a, 0, 0))
    for i in range(16): a = i * PI / 8; m.box((0, r * .94 * math.cos(a), r * .94 * math.sin(a)), (.96, .34, .05), 'Wood', cl((.92, .66, .42), .9 + .1 * (i % 2)), .012, (a + .5, 0, 0))
    m.lathe((-.75, 0, 0), [(.11, 0), (.11, 1.5), (0, 1.5)], 'Wood', WOODD, 12, (1, 0, 0)); d()
    m, d = loose('IceHeap'); r = rnd_(3)
    for i in range(16): a = i * 2.4; q = .35 + 1.2 * (i / 16); m.box((q * math.cos(a), q * .7 * math.sin(a), .10 + r.uniform(0, .5) * (1.6 - q)), (r.uniform(.4, .9), r.uniform(.4, .8), r.uniform(.3, .7)), 'Shiny', cl((.72, .88, 1), r.uniform(.9, 1.1)), .05, (r.uniform(-.4, .4), r.uniform(-.4, .4), a))
    d()
    m, d = loose('BoltDoor'); hw = gm.BOLT[2]
    for i in range(12): m.tube([(-hw + (i + .5) * 2 * hw / 12, 0, 0), (-hw + (i + .5) * 2 * hw / 12, 0, 2.36)], .082, 'Paint', cl((.66, .72, .40), .88 + .06 * (i % 4)), 7)
    for z in (.4, 1.2, 2.0): m.box((0, 0, z), (2 * hw, .22, .10), 'Wood', WOODD, .015)
    m.box((0, -.16, 1.2), (1.3, .10, .16), 'Brass', GOLD, .02); d()
    m, d = loose('FlingBasket')
    for i in range(11): a = 2 * PI * i / 11; m.add([(0, 0, .02), (.55 * math.cos(a - .32), .55 * math.sin(a - .32), .02), (.95 * math.cos(a), .95 * math.sin(a), .16), (.55 * math.cos(a + .32), .55 * math.sin(a + .32), .02)], [[0, 1, 2, 3]], [[(0, 0)] * 4], 'Plain', cl((.56, .76, .38), .84 + .08 * (i % 4)))
    m.tube([(.86 * math.cos(a), .86 * math.sin(a), .10) for a in np.linspace(0, 2 * PI, 25)], .055, 'Paint', (.80, .70, .36), 7); m.ball((0, 0, .02), (.62, .62, .07), 'Cloth', (.98, .92, .80), 18); d()
    sx, sz, hw, dh = gm.STONE; m, d = loose('StoneDoor')
    for i in range(5): m.box((0, 0, dh * (i + .5) / 5), (2 * hw, .24, dh / 5 - .015), 'Strata', ((.66, .70, .80), (.74, .77, .85))[i % 2], .03)
    m.lathe((0, -.12, 1.3), [(.52, 0), (.52, .05), (.44, .06), (.42, .03), (0, .03)], 'Slab', (.92, .88, .80), 30, (0, -1, 0))
    for i in range(6): a = i * PI / 3 + .3; m.box((.21 * math.cos(a), -.175, 1.3 + .21 * math.sin(a)), (.30, .03, .055), 'Paint', (.52, .74, .92), .01, (0, -a, 0))
    d()
    for nm, hw in (('SlitDoor', .72), ('BackDoor', 1.35)):
        m, d = loose(nm)
        for i in range(5): m.box((0, 0, 2.3 * (i + .5) / 5), (2 * hw, .10, 2.3 / 5 - .02), 'Paint', cl((.44, .66, .70), .9 + .1 * (i % 2)), .02)
        m.tube([(-hw + .1, -.07, 1.15), (hw - .1, -.07, 1.15)], .04, 'Brass', GOLD, 7); d()
    m, d = loose('Plate'); pr = gm.PLATE[2]; m.lathe((0, 0, 0), [(pr, -.10), (pr, .06), (pr - .06, .10), (.55, .10), (.52, .07), (0, .07)], 'Slab', (.94, .90, .82), 34)
    for i in range(6): a = i * PI / 3; m.box((.28 * math.cos(a), .28 * math.sin(a), .085), (.42, .05, .03), 'Paint', (.52, .74, .92), .01, (0, 0, a))
    d()
    m, d = loose('Gear'); m.lathe((0, -.10, 0), [(0, 0), (.62, 0), (.62, .2), (0, .2)], 'Brass', GOLD, 24, (0, 1, 0))
    for i in range(12): a = i * PI / 6; m.box((.68 * math.cos(a), 0, .68 * math.sin(a)), (.20, .18, .16), 'Brass', GOLD, .02, (0, -a, 0))
    d()
    # snow over a heap of leaves: a wedge with a soft top, unit size, rises along +y
    m, d = loose('SnowRamp'); N_ = 10; f_ = lambda u, v: (u * 1.0, v * 1.0, (v + 1) / 2 * 1.0 + .05 * math.sin(u * 5 + v * 3) * (1 - abs(v)) - .10 * abs(u) ** 6)
    P = [f_(-1 + 2 * i / N_, -1 + 2 * j / N_) for j in range(N_ + 1) for i in range(N_ + 1)]; q = [[j * (N_ + 1) + i, j * (N_ + 1) + i + 1, (j + 1) * (N_ + 1) + i + 1, (j + 1) * (N_ + 1) + i] for j in range(N_) for i in range(N_)]; m.add(P, q, [[(P[k][0], P[k][1]) for k in t] for t in q], 'Snow', WHITE)
    for u in S: P2 = [f_(u, -1 + 2 * j / N_) for j in range(N_ + 1)]; v = P2 + [(a, b, -.02) for a, b, c in P2]; m.add(v, [[j, j + 1, N_ + 2 + j, N_ + 1 + j] if u < 0 else [j + 1, j, N_ + 1 + j, N_ + 2 + j] for j in range(N_)], [[(0, 0), (.3, 0), (.3, .3), (0, .3)]] * N_, 'Snow', (.90, .94, 1))
    d()
    # ---- the season lantern: a small house of light, one paper window per season
    m, d = loose('Lantern'); TN = [(1, .56, .72), (.40, .80, .44), (1, .60, .22), (.52, .78, 1)]
    m.lathe((0, 0, 0), [(.26, 0), (.28, .03), (.20, .08), (.16, .10)], 'Brass', GOLD, 4); m.box((0, 0, .34), (.30, .30, .44), 'Glow', (1, .86, .56), .03)
    for k in range(4): a = k * PI / 2; m.xf.append(place((0, 0, 0), a)); m.box((0, -.165, .34), (.24, .02, .36), 'Glow', TN[k], .01); m.xf.pop()
    for qx in S:
        for qy in S: m.box((qx * .17, qy * .17, .34), (.045, .045, .50), 'Paint', NAVY, .01)
    m.lathe((0, 0, .56), [(.36, 0), (.38, .03), (.22, .14), (.10, .22), (.06, .24)], 'Paint', NAVY, 4); m.lathe((0, 0, .78), [(.06, 0), (.08, .03), (.04, .08), (0, .09)], 'Brass', GOLD, 12); m.tube([(.10 * math.cos(a), 0, .90 + .10 * math.sin(a)) for a in np.linspace(-.6, PI + .6, 14)], .018, 'Brass', GOLD, 6); d()
    # ---- the plant
    m, d = loose('Seedling')
    for q in S: m.add([(0, 0, .16), (q * .10, -.06, .24), (q * .30, 0, .30), (q * .10, .06, .24)], [[0, 1, 2, 3] if q > 0 else [3, 2, 1, 0]], [[(0, 0)] * 4], 'Plain', (.62, .86, .38))
    m.tube([(0, 0, 0), (.02, 0, .10), (0, 0, .18)], .022, 'Plain', (.70, .88, .46), 7); d()
    m, d = loose('PumpkinVine')
    for i in range(6):
        a = i * PI / 3 + .3; P = [(0, 0, .06), (.35 * math.cos(a), .35 * math.sin(a), .20), (.75 * math.cos(a + .3), .75 * math.sin(a + .3), .08), (.98 * math.cos(a + .5), .98 * math.sin(a + .5), .04)]; m.tube(P, [.05, .045, .03, .012], 'Vine', WHITE, 7)
        for t, s_ in ((1, .30), (2, .24)): c = Vector(P[t]) + Vector((0, 0, .06)); b = a + t * .4; K_ = 9; v = [tuple(c)] + [(c.x + s_ * math.cos(b + k * 2 * PI / K_) * (1.1 if k % 2 else .8), c.y + s_ * math.sin(b + k * 2 * PI / K_) * (1.1 if k % 2 else .8), c.z + (.05 if k % 2 else .10)) for k in range(K_)]; m.add(v, [[0, 1 + k, 1 + (k + 1) % K_] for k in range(K_)], [[(0, 0)] * 3] * K_, 'Plain', cl((.38, .72, .30), .85 + .1 * (i % 3)))
        if i % 2: c = Vector(P[2]); [m.add([(c.x, c.y, .12), (c.x + .12 * math.cos(k - .3), c.y + .12 * math.sin(k - .3), .24), (c.x + .2 * math.cos(k), c.y + .2 * math.sin(k), .26), (c.x + .12 * math.cos(k + .3), c.y + .12 * math.sin(k + .3), .24)], [[0, 1, 2, 3]], [[(0, 0)] * 4], 'Plain', (1, .78, .24)) for k in (0, 1.26, 2.5, 3.8, 5.0)]
    d()
    m, d = loose('Pumpkin'); m.ball((0, 0, .60), (.80, .80, .64), 'Plain', lambda v: cl((.98, .54, .16), .80 + .26 * abs(math.cos(math.atan2(v[1], v[0]) * 5))), 40, -1, None, lambda p: tuple(k * (1 - .10 * (1 - abs(math.cos(math.atan2(p[1], p[0]) * 5)))) if i < 2 else k for i, k in enumerate(p))); m.tube([(0, 0, 1.14), (.04, .02, 1.32), (.14, .02, 1.42)], [.10, .07, .06], 'Bark', (.48, .56, .28), 8); d()
    # ---- a stamen of the cherry
    m, d = loose('Stamen')
    for i in range(7): a = i * 2 * PI / 7; q = .16 if i else 0; m.tube([(0, 0, -.30), (q * .5 * math.cos(a), q * .5 * math.sin(a), 0), (q * 1.4 * math.cos(a), q * 1.4 * math.sin(a), .24 + .05 * (i % 2))], [.02, .014, .012], 'Plain', (1, .74, .84), 6); m.ball((q * 1.4 * math.cos(a), q * 1.4 * math.sin(a), .27 + .05 * (i % 2)), (.05, .05, .065), 'Brass', GOLD, 10)
    for i in range(5): a = i * 2 * PI / 5; m.add([(0, 0, -.30), (.12 * math.cos(a - .5), .12 * math.sin(a - .5), -.22), (.22 * math.cos(a), .22 * math.sin(a), -.12), (.12 * math.cos(a + .5), .12 * math.sin(a + .5), -.22)], [[0, 1, 2, 3]], [[(0, 0)] * 4], 'Plain', (.80, .30, .46))
    d()
    # ---- pressed flowers in round frames, one per season
    for k in range(4):
        m, d = loose(f'Press{k}'); m.lathe((0, 0, 0), [(.30, -.03), (.34, -.03), (.34, .03), (.30, .03)], 'Wood', WOODL, 26, (0, 1, 0)); m.lathe((0, -.012, 0), [(0, 0), (.31, 0), (.31, .024), (0, .024)], 'Paper', (1, .97, .88), 26, (0, 1, 0)); n = (5, 8, 5, 6)[k]; W2 = (.42, .24, .30, .16)[k]
        for i in range(n):
            a = 2 * PI * i / n + PI / 2
            for y in (-.03, .03): c, s_ = math.cos(a), math.sin(a); pt = lambda u, w2: (.24 * (u * c - w2 * s_), y, .24 * (u * s_ + w2 * c)); m.add([pt(.05, 0), pt(.5, -W2), pt(1, 0), pt(.5, W2)], [[0, 1, 2, 3] if y < 0 else [3, 2, 1, 0]], [[(0, 0)] * 4], 'Plain', TN[k])
        m.ball((0, 0, 0), (.05, .04, .05), 'Plain', (1, .86, .40), 10); d()
    # ---- bee
    m, d = loose('Bee_Body'); m.ball((0, 0, 0), (.13, .19, .13), 'Fur', lambda v: BLK if math.sin(v[1] * 34) > .35 else (1, .80, .24), 20); m.ball((0, -.18, .01), (.10, .09, .10), 'Fur', (1, .86, .40), 14); m.ball((0, .19, 0), (.03, .05, .03), 'Shiny', BLK, 8)
    for q in S: eye(m, q * .055, -.255, .03, .036); m.tube([(q * .03, -.23, .09), (q * .06, -.29, .17)], .008, 'Shiny', BLK, 5); m.ball((q * .06, -.29, .17), .018, 'Shiny', BLK, 7)
    d()
    for q, nm in ((-1, 'L'), (1, 'R')): m, d = loose('Bee_' + nm); m.add([(0, -.04, 0), (q * .14, -.12, 0), (q * .24, -.04, 0), (q * .16, .06, 0), (0, .05, 0)], [[0, 1, 2, 3, 4]], [[(0, 0)] * 5], 'Plain', (.92, .97, 1)); d()
    # ---- frog, sitting; its belly is a drum
    m, d = loose('Frog'); GN = (.42, .74, .34); BE = (.96, .94, .70); m.ball((0, 0, .34), (.72, .66, .36), 'Shiny', lambda v: lerp(BE, GN, min(1, max(0, (v[2] - .24) / .10))), 30); m.ball((0, -.30, .50), (.50, .36, .26), 'Shiny', lambda v: lerp(BE, GN, min(1, max(0, (v[2] - .44) / .07))), 26)
    for q in S: m.ball((q * .28, -.40, .74), (.15, .13, .15), 'Shiny', GN, 16); eye(m, q * .29, -.505, .76, .105); m.ball((q * .60, .12, .18), (.24, .38, .20), 'Shiny', cl(GN, .9), 16); m.ball((q * .50, -.48, .07), (.17, .22, .06), 'Shiny', cl(GN, .95), 12); m.ball((q * .34, -.60, .52), (.05, .02, .03), 'Plain', (1, .62, .60), 8)
    m.tube([(.30 * math.sin(a), -.635 + .10 * (1 - math.cos(a)), .47 - .06 * math.cos(a)) for a in np.linspace(-1, 1, 11)], .013, 'Plain', (.20, .36, .20), 5); d()
    # ---- squirrel
    m, d = loose('Squirrel'); RD = (.82, .42, .20); m.ball((0, .02, .30), (.17, .16, .24), 'Fur', lambda v: (1, .93, .80) if v[1] < -.06 and abs(v[0]) < .11 else RD, 20); m.ball((0, -.06, .62), (.16, .16, .15), 'Fur', lambda v: (1, .93, .80) if v[1] < -.14 and v[2] < .60 else RD, 20)
    for q in S: m.ball((q * .10, -.02, .79), (.045, .03, .08), 'Fur', RD, 10); eye(m, q * .075, -.185, .65, .042); m.ball((q * .12, -.06, .06), (.07, .13, .05), 'Fur', RD, 10); m.tube([(q * .13, -.02, .42), (q * .11, -.14, .36), (q * .04, -.21, .38)], .032, 'Fur', RD, 7)
    m.ball((0, -.22, .60), .022, 'Shiny', BLK, 8); m.ball((0, -.235, .40), (.055, .05, .07), 'Bark', (.70, .44, .22), 10); m.ball((0, -.235, .455), (.065, .06, .03), 'Bark', (.46, .30, .18), 10); d()
    m, d = loose('Squirrel_Tail', (0, .14, .12)); m.tube([(0, .14, .12), (0, .34, .18), (0, .42, .44), (0, .32, .70), (0, .16, .80), (0, .10, .70)], [.06, .12, .16, .17, .12, .03], 'Fur', lambda v: lerp((.92, .56, .30), (1, .86, .64), min(1, max(0, (v[2] - .5) / .35))), 12); d()
    # ---- snowman, with a proper face
    m, d = loose('Snowman'); m.ball((0, 0, .42), (.50, .50, .46), 'Snow', WHITE, 26); m.ball((0, 0, 1.04), (.36, .36, .34), 'Snow', WHITE, 24); d()
    m, d = loose('Snowman_Kit'); m.lathe((0, -.33, 1.05), [(.055, 0), (.04, .12), (0, .30)], 'Plain', (1, .54, .16), 10, (.10, -1, -.05))
    for q in S: m.ball((q * .13, -.315, 1.14), (.040, .025, .052), 'Shiny', BLK, 12); m.ball((q * .20, -.285, 1.02), (.05, .02, .03), 'Plain', (1, .70, .74), 8); m.tube([(q * .46, 0, .62), (q * .74, -.10, .84), (q * .84, -.12, 1.02)], [.028, .022, .012], 'Bark', (.42, .30, .24), 6); m.tube([(q * .74, -.10, .84), (q * .90, -.12, .86)], [.018, .008], 'Bark', (.42, .30, .24), 5)
    m.tube([(.10 * math.sin(a), -.335, .985 - .035 * math.cos(a)) for a in np.linspace(-1.2, 1.2, 9)], .011, 'Shiny', BLK, 5)
    for z in (.38, .58): m.ball((0, -.49, z), (.035, .025, .035), 'Shiny', BLK, 8)
    m.lathe((0, 0, .72), [(.36, 0), (.40, .03), (.40, .10), (.33, .13)], 'Cloth', (.86, .30, .30), 24); m.box((.20, -.40, .60), (.13, .05, .34), 'Cloth', (.86, .30, .30), .015, (.1, 0, 0)); m.lathe((0, .02, 1.32), [(.40, 0), (.40, .03), (.26, .04), (.24, .34), (0, .35)], 'Cloth', (.24, .30, .52), 24, (.10, 0, 1)); m.lathe((0, .02, 1.36), [(.268, 0), (.262, .07)], 'Cloth', (.96, .80, .34), 24, (.10, 0, 1)); d()
    m, d = loose('Fog_Body')
    for x, y, z, r in ((0, 0, .02, .74), (-.52, .10, -.22, .50), (.54, .06, -.20, .52), (-.24, .14, .48, .46), (.30, .10, .44, .42), (0, .36, -.16, .62), (-.86, .16, -.36, .30), (.88, .14, -.34, .32), (0, -.18, -.40, .46)): m.ball((x, y, z), r, 'Goo', WHITE, 22)
    d()
    # ---- the fog's face, a mask of paper that floats on the goo
    m, d = loose('Fog_Eyes')
    for q in S: m.ball((q * .34, 0, 0), (.20, .06, .25), 'Plain', (1, .98, .90), 20); m.ball((q * .31, -.045, -.02), (.10, .035, .14), 'Shiny', (.30, .12, .44), 16); m.ball((q * .34, -.075, .05), .035, 'Plain', WHITE, 8)
    d()
    m, d = loose('Fog_Mouth'); m.ball((0, 0, 0), (.16, .04, .10), 'Plain', (.36, .10, .44), 18); m.ball((0, -.025, -.045), (.10, .025, .05), 'Plain', (1, .56, .66), 12); d()
    m, d = loose('Fog_Lid')
    for q in S: m.ball((q * .34, .0, .0), (.215, .075, .262), 'Plain', (.52, .28, .70), 18)
    d()
    for k in range(4):                                                  # what the fog wears to copy you: a flower crown, a straw hat, a scarf of leaves, ear muffs
        m, d = loose(f'Fog_Wear{k}')
        if k == 0:
            for i in range(12): a = i * PI / 6; [m.ball((.62 * math.cos(a) + .09 * math.cos(b), .62 * math.sin(a) + .09 * math.sin(b), 0), (.07, .07, .04), 'Plain', TN[0] if i % 2 else (1, .90, .94), 8) for b in np.linspace(0, 5, 5)]; m.ball((.62 * math.cos(a), .62 * math.sin(a), .03), .045, 'Plain', (1, .84, .36), 8)
        elif k == 1: m.lathe((0, 0, 0), [(0, .42), (.34, .40), (.44, .20), (.46, 0), (.92, -.08), (.94, -.03), (.46, .06)], 'Kraft', (1, .86, .52), 30); m.lathe((0, 0, .02), [(.47, 0), (.465, .12)], 'Cloth', (.90, .30, .26), 26)
        elif k == 2:
            for i in range(14): a = i * 2 * PI / 14; c = Vector((.60 * math.cos(a), .60 * math.sin(a), .06 * (i % 2))); t = a + i; m.add([tuple(c + Vector((.24 * math.cos(t + j * 1.257) * (1 if j % 1 == 0 else .5), .24 * math.sin(t + j * 1.257), .06 * (j % 2)))) for j in range(5)], [[0, 1, 2, 3, 4]], [[(0, 0)] * 5], 'Plain', ((.94, .36, .16), (1, .66, .24), (.88, .48, .18))[i % 3])
        else:
            m.tube([(.86 * math.cos(a), 0, .74 * math.sin(a) - .55) for a in np.linspace(.2, PI - .2, 15)], .05, 'Shiny', (.90, .30, .34), 8)
            for q in S: m.ball((q * .86, 0, -.45), (.16, .24, .24), 'Cloth', (.62, .82, 1), 16)
        d()


if __name__ == '__main__':
    g0.leaves.clear(); g0.anchors.clear()
    dict(valley=valley, grove=grove, peak=peak, folk=folk)[WHAT]()
    if WHAT != 'folk': json.dump(dict(leaves=g0.leaves, slabs=[a for a in g0.anchors if a['name'] == 'slab']), open(f'GardenWildLeaves-{WHAT}.json', 'w')); print('LEAVES', WHAT, len(g0.leaves), sum(l['count'] for l in g0.leaves))
    finish({'valley': 'GardenValley', 'grove': 'GardenGrove', 'peak': 'GardenPeak', 'folk': 'GardenFolk'}[WHAT])
