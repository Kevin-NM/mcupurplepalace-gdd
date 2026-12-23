# Level 14: the paper garden of four seasons (Garden.fbx), its moving pieces (GardenBits.fbx) and GardenLayout.json,
# which carries the pond outline, every walkable block and the places where leaves grow, so art and collision share one source.
# blender -b -P garden.py -- garden|bits
# Blender x right, y forward, z up = level (x, z, y). Rocks, banks and hills are stacks of cut paper sheets with a pale cut edge.
import sys, json, math, random
sys.path.insert(0, '.')
from kit import *
from mathutils import geometry, noise as mnoise

S = (-1, 1)
NAVY = (.20, .30, .50); GOLDC = (.98, .74, .30); CREAMC = (.98, .94, .84); REDW = (.66, .24, .18); WOODL = (.80, .52, .32); WOODD = (.50, .30, .20); INKC = (.13, .10, .16)
STONE = (.80, .80, .82); WARM = (.90, .84, .74); WHITE = (1, 1, 1)
blocks, anchors, leaves = [], [], []


def cl(c, k): return tuple(min(1, max(0, v * k)) for v in c)
def lerp(a, b, t): return tuple(x + (y - x) * t for x, y in zip(a, b))
def block(name, x, z, hx, hz=0, y0=0, y1=3, yaw=0, kind=0, steady=1): blocks.append(dict(name=name, kind=kind, x=x, z=z, hx=hx, hz=hz or hx, y0=y0, y1=y1, yaw=yaw, steady=steady))
def anchor(name, x, y, z, r=0, a=0): anchors.append(dict(name=name, x=x, y=y, z=z, r=r, a=a))
def bush(sp, x, y, z, r, n, size, ry=0, part=-1, rz=0): leaves.append(dict(species=sp, x=x, y=y, z=z, rx=r, ry=ry or r * .8, rz=rz or r, count=n, size=size, part=part))


# ---------------------------------------------------------------- cut paper
def ring_poly(cx, cy, rx, ry, n, seed, wob=.10, power=2.0, turn=0):
    rnd = random.Random(seed); ph = [rnd.uniform(0, 6.28) for _ in range(4)]; o = []
    for i in range(n):
        a = 2 * PI * i / n; c, s = math.cos(a), math.sin(a); k = (abs(c) ** power + abs(s) ** power) ** (-1 / power)
        k *= 1 + wob * (.5 * math.sin(3 * a + ph[0]) + .3 * math.sin(5 * a + ph[1]) + .25 * math.sin(8 * a + ph[2]) + .15 * math.sin(13 * a + ph[3]))
        x, y = c * k * rx, s * k * ry; o.append((cx + x * math.cos(turn) - y * math.sin(turn), cy + x * math.sin(turn) + y * math.cos(turn)))
    return o


def sheet(m, poly, z0, z1, col, mat='Strata', edge=None, bev=.05, den=.35):
    """one thick sheet of paper: darker foot, pale cut edge, flat top"""
    n = len(poly); cx, cy = sum(p[0] for p in poly) / n, sum(p[1] for p in poly) / n; edge = edge or lerp(col, (1, 1, 1), .62)
    ins = []
    for i, p in enumerate(poly):
        d = Vector((p[0] - cx, p[1] - cy)); l = max(d.length, .01); ins.append((p[0] - d[0] / l * bev, p[1] - d[1] / l * bev))
    v = [(*p, z0) for p in poly] + [(*p, z1 - bev) for p in poly] + [(*p, z1) for p in ins] + [(cx, cy, z1)]
    per = [0]
    for i in range(n): per.append(per[-1] + math.dist(poly[i], poly[(i + 1) % n]))
    f, uv, c = [], [], []; low = cl(col, .72)
    for i in range(n):
        k = (i + 1) % n; u0, u1 = per[i] * den, per[i + 1] * den
        f.append([i, k, n + k, n + i]); uv.append([(u0, z0 * den), (u1, z0 * den), (u1, z1 * den), (u0, z1 * den)]); c.append([low, low, col, col])
        f.append([n + i, n + k, 2 * n + k, 2 * n + i]); uv.append([(u0, .5)] * 4); c.append([edge] * 4)
        f.append([2 * n + i, 2 * n + k, 3 * n]); uv.append([(v[q][0] * den, v[q][1] * den) for q in f[-1]]); c.append([cl(col, 1.06)] * 3)
    b = len(m.f)
    m.add(v, f, uv, mat, (1, 1, 1))
    for i, q in enumerate(c): m.c[b + i] = q if len(m.f[b + i]) == len(q) else q[:len(m.f[b + i])]


def stack(m, cx, cy, rx, ry, z0, z1, n, seed, cols, taper=.3, wob=.10, power=2.0, pts=26, mat='Strata', jitter=.05, turn=0, lean=(0, 0)):
    """a rock as a pile of paper contours"""
    rnd = random.Random(seed)
    for i in range(n):
        t = i / max(1, n - 1); k = 1 - taper * t ** 1.4; a, b = z0 + (z1 - z0) * i / n, z0 + (z1 - z0) * (i + 1) / n
        ox, oy = rnd.uniform(-jitter, jitter) + lean[0] * t, rnd.uniform(-jitter, jitter) + lean[1] * t
        sheet(m, ring_poly(cx + ox, cy + oy, rx * k, ry * k, pts, seed * 7 + i // 2, wob, power, turn + rnd.uniform(-.05, .05)), a - .02, b, cl(cols[i % len(cols)], rnd.uniform(.94, 1.05)), mat, bev=min(.05, (b - a) * .35))


ROCK = [(.62, .64, .70), (.70, .71, .75), (.56, .58, .66), (.74, .73, .74)]
MOSS = [(.62, .64, .70), (.70, .71, .75), (.56, .60, .64), (.72, .73, .72)]


# ---------------------------------------------------------------- pond outline
CTRL = [(-9.2, .4), (-5.6, -1.5), (-1.2, -1.1), (3.4, -1.7), (8.2, -.7), (11.0, 2.4), (11.9, 7), (11.3, 11.6), (8, 15), (2.5, 16.1), (-4, 15.5), (-9, 13.6), (-11.5, 9.6), (-11.3, 4.6)]
def spline(P, k):
    o = []; n = len(P)
    for i in range(n):
        a, b, c, d = (Vector(P[(i + j) % n]) for j in (-1, 0, 1, 2))
        for s in range(k):
            t = s / k; o.append(tuple(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    return o
POND = spline(CTRL, 7)
def in_pond(x, y, P=POND):
    c = False; j = len(P) - 1
    for i in range(len(P)):
        a, b = P[i], P[j]
        if (a[1] > y) != (b[1] > y) and x < (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]) + a[0]: c = not c
        j = i
    return c
def edge_dist(x, y, P=POND):
    best = 99; p = Vector((x, y))
    for i in range(len(P)):
        a, b = Vector(P[i]), Vector(P[(i + 1) % len(P)]); d = b - a; t = min(1, max(0, (p - a).dot(d) / d.length_squared)); best = min(best, (p - a - d * t).length)
    return best
def grow(P, k):
    """offset the outline outward by k (negative = inward)"""
    n = len(P); o = []; area = sum(P[i][0] * P[(i + 1) % n][1] - P[(i + 1) % n][0] * P[i][1] for i in range(n)); q = 1 if area > 0 else -1
    for i in range(n):
        d = Vector(P[(i + 1) % n]) - Vector(P[i - 1]); d.normalize(); o.append((P[i][0] + d[1] * k * q, P[i][1] - d[0] * k * q))
    return o


def field(m, loops, pts, keep, mat, col, height, den):
    """dense triangulated area bounded by outlines"""
    v = []; e = []
    for L_ in loops: b = len(v); v += [Vector(p) for p in L_]; e += [(b + i, b + (i + 1) % len(L_)) for i in range(len(L_))]
    v += [Vector(p) for p in pts]; r = geometry.delaunay_2d_cdt(v, e, [], 0, 1e-5); V_, F_ = r[0], r[2]; f = []
    for t in F_:
        c = sum((V_[i] for i in t), Vector((0, 0))) / len(t)
        if keep(c[0], c[1]):
            q = list(t); a = (V_[q[1]] - V_[q[0]]).cross(V_[q[2]] - V_[q[0]])
            f.append(q if a > 0 else q[::-1])
    m.add([(p[0], p[1], height(p[0], p[1])) for p in V_], f, [[(V_[i][0] * den, V_[i][1] * den) for i in q] for q in f], mat, col)


X0, X1, Z0, Z1 = -21, 21, -17.6, 21
TREE = (-5.2, -7.0); CLIFF = (14.6, -4.0, 3.0, 2.0, 3.0); ISLE = (-5.3, 4.4, 1.65); ROCKP = (-6.55, 4.4, .85, 2.0); LEAF1 = (-8.62, 4.4, 1.15, 2.06); LEAF2 = (-.92, 9.2, 1.62, 3.62)
PAV = (4.2, 9.2); COURT = (-19.5, -13.5, 3.0, 8.5); DOORX = -16.5; BOWL = (-11.9, -1.7)


# ---------------------------------------------------------------- architecture
def tilecap(m, path, w=.42, h=.26, closed=False, col=NAVY):
    """little tiled roof running along a wall top; path in level space points (x, y, z)"""
    P = [Vector(p) for p in path]; n = len(P); prof = [(-w, 0), (-w, .05), (-w * .5, h * .62), (0, h), (w * .5, h * .62), (w, .05), (w, 0)]; v = []; f = []; uv = []; run = 0; k = len(prof)
    for i, p in enumerate(P):
        d = P[min(i + 1, n - 1)] - P[max(i - 1, 0)]; d.z = 0; d.normalize(); s_ = Vector((d.y, -d.x, 0))
        if i: run += (P[i] - P[i - 1]).length
        v += [p + s_ * a + Vector((0, 0, b)) for a, b in prof]
        if i:
            for j in range(k - 1):
                f.append([(i - 1) * k + j, i * k + j, i * k + j + 1, (i - 1) * k + j + 1]); r0 = run - (P[i] - P[i - 1]).length; q0, q1 = abs(j - 3) / 3, abs(j - 2) / 3
                uv.append([(r0 * 1.6, 1 - q0), (run * 1.6, 1 - q0), (run * 1.6, 1 - q1), (r0 * 1.6, 1 - q1)])
    m.add(v, f, uv, 'RoofTile', col); m.tube([p + Vector((0, 0, h + .02)) for p in P], .055, 'Paint', cl(col, .85), 8)


def lattice(m, a, b, z0, z1, col=REDW, bars=3, r=.022):
    """window lattice in the plane from a to b"""
    a, b = Vector((*a, 0)), Vector((*b, 0)); d = b - a; L_ = d.length; d.normalize(); ang = math.atan2(d.y, d.x)
    def bar(u0, w0, u1, w1, t=r):
        c = a + d * ((u0 + u1) / 2); l = math.hypot(u1 - u0, w1 - w0); m.box((c.x, c.y, (w0 + w1) / 2), (l + t, t * 1.6, t * 2), 'Paint', col, .006, (0, -math.atan2(w1 - w0, u1 - u0), ang))
    for w_ in (z0, z1): bar(0, w_, L_, w_, .04)
    for u in (0, L_): bar(u, z0, u, z1, .04)
    H = z1 - z0; n = bars
    for i in range(1, n): bar(L_ * i / n, z0, L_ * i / n, z0 + H * .28); bar(L_ * i / n, z1 - H * .28, L_ * i / n, z1)
    bar(0, z0 + H * .28, L_, z0 + H * .28); bar(0, z1 - H * .28, L_, z1 - H * .28)
    cx, cz = L_ / 2, z0 + H / 2; w_, h_ = L_ * .30, H * .22
    for p, q in (((-w_, 0), (0, h_)), ((0, h_), (w_, 0)), ((w_, 0), (0, -h_)), ((0, -h_), (-w_, 0))): bar(cx + p[0], cz + p[1], cx + q[0], cz + q[1])
    bar(0, cz, cx - w_, cz); bar(cx + w_, cz, L_, cz)


def roof(m, cx, cy, r0, z0, r1, z1, lift=.28, n=8, col=NAVY, under=.10, curve=1.3, nu=8, nv=7):
    T = math.tan(PI / n)
    def at(k, s_, t, dz=0):
        rad = r0 + (r1 - r0) * t; a = 2 * PI * k / n; hw = rad * T * s_; z = z0 + (z1 - z0) * t ** curve + lift * abs(s_) ** 3 * (1 - t) ** 2 + dz; rr = rad + .12 * abs(s_) ** 4 * (1 - t) ** 2
        return Vector((cx + rr * math.cos(a) - hw * math.sin(a), cy + rr * math.sin(a) + hw * math.cos(a), z))
    for k in range(n):
        for dz, mat, c in ((0, 'RoofTile', col), (-under, 'Paint', cl(REDW, .8))):
            P = [at(k, -1 + 2 * i / nu, j / nv, dz) for j in range(nv + 1) for i in range(nu + 1)]; F_ = []; U = []
            for j in range(nv):
                for i in range(nu):
                    q = [j * (nu + 1) + i, j * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i]; q = q if dz == 0 else q[::-1]; F_.append(q)
                    U.append([((P[x] - P[(x // (nu + 1)) * (nu + 1) + nu // 2]).length * (1 if x % (nu + 1) >= nu / 2 else -1) * 1.6, (x // (nu + 1)) / nv * (r0 - r1) * .9) for x in q])
            m.add(P, F_, U, mat, c)
        E_ = [at(k, -1 + 2 * i / nu, 0) for i in range(nu + 1)]; m.tube(E_, .045, 'Paint', GOLDC, 6)
        for i in range(9): p = at(k, -1 + 2 * (i + .5) / 9, 0, -.05); a = 2 * PI * k / n; m.lathe(p, [(0, .05), (.055, .05), (.065, .02), (.065, 0)], 'Paint', cl(col, 1.35), 8, (math.cos(a), math.sin(a), 0))
        R = [at(k, 1, t, .05) for t in np.linspace(0, 1, 9)]; m.tube(R, [.085, .08, .075, .07, .07, .065, .06, .055, .05], 'Paint', cl(col, .8), 8)
        tip = at(k, 1, 0, .05); out = Vector((tip.x - cx, tip.y - cy, 0)).normalized(); m.tube([tip, tip + out * .14 + Vector((0, 0, .10)), tip + out * .20 + Vector((0, 0, .24))], [.075, .06, .02], 'Paint', GOLDC, 8)


def lantern(m, x, y, h=1.25, s=1.0):
    C = STONE; m.xf.append(lambda p: (x + p[0] * s, y + p[1] * s, p[2] * s))
    sheet(m, ring_poly(0, 0, .30, .30, 6, 1, 0), 0, .12, C, 'Strata', bev=.02); m.lathe((0, 0, .10), [(.13, 0), (.10, .10), (.09, .5), (.13, .58)], 'Strata', cl(C, .95), 12)
    sheet(m, ring_poly(0, 0, .27, .27, 6, 1, 0), .66, .76, C, 'Strata', bev=.02)
    for k in range(6): a = k * PI / 3; m.box((.19 * math.cos(a), .19 * math.sin(a), .92), (.05, .05, .34), 'Strata', cl(C, .9), .01, (0, 0, a))
    m.box((0, 0, .92), (.20, .20, .28), 'Glow', (1, .80, .42), .02)
    m.lathe((0, 0, 1.06), [(.36, 0), (.38, .05), (.20, .17), (.07, .24), (.09, .31), (.04, .40), (0, .41)], 'Strata', cl(C, .92), 6); m.xf.pop()


def frame_mesh(name, bake_=True, flat=False):
    m = Mesh(name)
    def done():
        o = m.build(bake_)
        if flat: o['flat'] = 1
        return o
    return m, done


# ---------------------------------------------------------------- trees: trunks here, leaves grow in Unity from the clusters
def branchy(m, x, y, h, seed, species, spread=1.6, n=6, r=.20, size=.24, cl_r=1.05, count=170, part=False, col=(.52, .38, .32), solid_r=.34):
    rnd = random.Random(seed); lean = Vector((rnd.uniform(-.25, .25), rnd.uniform(-.25, .25), 0)) * h * .3
    T = [Vector((x, y, -.1)), Vector((x, y, 0)) + lean * .15 + Vector((.05, 0, h * .22)), Vector((x, y, 0)) + lean * .55 + Vector((-.06, .04, h * .42)), Vector((x, y, 0)) + lean + Vector((0, 0, h * .62))]
    m.tube(T, [r * 1.55, r * 1.05, r * .86, r * .62], 'Bark', col, 11)
    for k in range(5): a = k * 1.257 + rnd.random(); m.tube([(x + math.cos(a) * r * .9, y + math.sin(a) * r * .9, .28), (x + math.cos(a) * r * 1.9, y + math.sin(a) * r * 1.9, .05), (x + math.cos(a) * r * 2.6, y + math.sin(a) * r * 2.6, -.05)], [r * .5, r * .36, r * .12], 'Bark', cl(col, .9), 7)
    tips = []
    for i in range(n):
        a = 2 * PI * (i + rnd.uniform(-.2, .2)) / n; f = rnd.uniform(.42, .60); s_ = T[2].lerp(T[3], (f - .42) / .2 if f < .62 else 1); e = Vector((x + math.cos(a) * spread * rnd.uniform(.8, 1.1), y + math.sin(a) * spread * rnd.uniform(.8, 1.1), h * rnd.uniform(.66, .86))) + lean
        mid = s_.lerp(e, .5) + Vector((0, 0, h * .05)); m.tube([s_, mid, e], [r * .48, r * .32, r * .12], 'Bark', col, 8); tips.append((e, a))
        q = mid.lerp(e, .3) + Vector((math.cos(a + .9) * spread * .4, math.sin(a + .9) * spread * .4, h * .10)); m.tube([mid, q], [r * .24, r * .08], 'Bark', col, 6)
    tips.append((T[3] + Vector((0, 0, h * .30)), 0)); m.tube([T[3], T[3] + Vector((0, 0, h * .28))], [r * .55, r * .12], 'Bark', col, 8)
    for i, (e, a) in enumerate(tips): bush(species, e.x, e.z, e.y, cl_r * rnd.uniform(.88, 1.12), count, size, cl_r * .74, (i % 4) if part else -1)
    block('tree', x, y, solid_r, 0, -1, 3, 0, 1); return tips


def willow(m, x, y, h, seed):
    rnd = random.Random(seed); col = (.50, .42, .34); m.tube([(x, y, -.1), (x + .10, y, h * .3), (x - .05, y + .05, h * .62)], [.34, .24, .16], 'Bark', col, 11); top = Vector((x - .05, y + .05, h * .62))
    for i in range(9):
        a = i * 2 * PI / 9 + rnd.random() * .4; R = rnd.uniform(1.1, 2.0); e = Vector((x + math.cos(a) * R, y + math.sin(a) * R, h * rnd.uniform(.88, 1.04))); mid = top.lerp(e, .5) + Vector((0, 0, h * .12)); m.tube([top, mid, e], [.10, .06, .02], 'Bark', col, 7)
        for k in range(5):
            b = a + rnd.uniform(-.5, .5); q = mid.lerp(e, rnd.random()) if k < 3 else e; leaves.append(dict(species=3, x=q.x + math.cos(b) * .3, y=q.z, z=q.y + math.sin(b) * .3, rx=.10, ry=h * rnd.uniform(.50, .82), rz=.10, count=26, size=.20, part=-2))
    bush(3, x, h * .98, y, 1.3, 120, .20, .5); block('tree', x, y, .36, 0, -1, 3, 0, 1)


def pine(m, x, y, h, seed):
    rnd = random.Random(seed); col = (.46, .30, .26); P = [Vector((x, y, -.1)), Vector((x + .25, y, h * .3)), Vector((x - .15, y + .1, h * .6)), Vector((x + .15, y, h * .9))]; m.tube(P, [.26, .20, .15, .08], 'Bark', col, 10)
    for k, (z, r) in enumerate(((.42, 1.35), (.60, 1.25), (.76, 1.0), (.93, .75))):
        a = k * 2.3 + rnd.random(); c = P[1].lerp(P[3], (z - .3) / .6); e = c + Vector((math.cos(a) * r * .75, math.sin(a) * r * .75, .12)); m.tube([c, c.lerp(e, .6) + Vector((0, 0, .1)), e], [.09, .07, .04], 'Bark', col, 7)
        bush(4, e.x, e.z + .12, e.y, r, 150, .22, r * .26); bush(4, c.x - math.cos(a) * r * .5, c.z + .3, c.y - math.sin(a) * r * .5, r * .66, 80, .20, r * .22)
    block('tree', x, y, .30, 0, -1, 3, 0, 1)


def bamboo(m, x, y, n, seed, r=.8):
    rnd = random.Random(seed)
    for i in range(n):
        a = rnd.uniform(0, 6.28); d = r * rnd.random() ** .5; px, py = x + d * math.cos(a), y + d * math.sin(a); h = rnd.uniform(3.6, 5.4); lx, ly = rnd.uniform(-.5, .5), rnd.uniform(-.5, .5); g = rnd.uniform(.85, 1.1)
        for k in range(6): t0, t1 = k / 6, (k + 1) / 6; f = lambda t: (px + lx * t * t, py + ly * t * t, h * t); m.tube([f(t0), f(t1 - .012)], [.045, .042], 'Paint', cl((.56, .72, .38), g), 7); m.lathe(f(t1 - .012), [(.05, -.01), (.052, .01), (.04, .02)], 'Paint', cl((.80, .86, .58), g), 7)
        for t in (.62, .78, .95): p = f(t); bush(5, p[0], p[2], p[1], .42, 26, .30, .34)
    block('bamboo', x, y, r * .9, 0, -1, 3, 0, 1)


# ================================================================ the garden itself
def garden():
    random.seed(14); rnd = random.Random(14)
    rect = [(X0, Z0 - 12), (X1, Z0 - 12), (X1, Z1), (X0, Z1)]; lip = POND
    pts = [(x * .9 + rnd.uniform(-.15, .15), y * .9 + rnd.uniform(-.15, .15)) for x in range(-38, 39) for y in range(-32, 37)]
    pts = [p for p in pts if not in_pond(*p) and edge_dist(*p) > .45 and rect[0][0] < p[0] < rect[2][0] and rect[0][1] < p[1] < rect[2][1]]
    hole = [(BOWL[0] + 1.0 * math.cos(2 * PI * i / 28), BOWL[1] + 1.0 * math.sin(2 * PI * i / 28)) for i in range(28)]; pts = [p for p in pts if math.dist(p, BOWL) > 1.25]
    g = Mesh('Ground'); field(g, [rect, lip, hole], pts, lambda x, y: not in_pond(x, y) and math.dist((x, y), BOWL) > .985, 'Meadow', WHITE, lambda x, y: 0, .16); g.build(True)
    # pond bed and the paper contours of the bank
    b = Mesh('Bank'); cols = [(.93, .88, .78), (.80, .76, .72), (.66, .66, .70)]
    n = len(POND)
    for k, (o0, z0, z1, c) in enumerate(((.30, -.14, .07, cols[0]), (.02, -.42, -.10, cols[1]), (-.34, -.85, -.36, cols[2]))):
        out, inn = grow(POND, o0), grow(POND, o0 - .62); edge = lerp(c, WHITE, .6); rn = random.Random(k)
        w1 = [rn.uniform(-.07, .07) + .07 * math.sin(i * .9 + k) for i in range(n)]; inn = [(p[0] + (q[0] - p[0]) * w * 1.2, p[1] + (q[1] - p[1]) * w * 1.2) for p, q, w in zip(inn, out, w1)]
        run = [0]
        for i in range(n): run.append(run[-1] + math.dist(inn[i], inn[(i + 1) % n]))
        for i in range(n):
            j = (i + 1) % n; a, d, e, f_ = inn[i], inn[j], out[j], out[i]; u0, u1 = run[i] * .35, run[i + 1] * .35
            m2 = lambda p, q: (p[0] + (q[0] - p[0]) * .1, p[1] + (q[1] - p[1]) * .1)
            b.add([(*a, z1), (*d, z1), (*e, z1), (*f_, z1)], [[0, 1, 2, 3]], [[(u0, 0), (u1, 0), (u1, .3), (u0, .3)]], 'Strata', cl(c, 1.05)); b.add([(*a, z1), (*d, z1), (*d, z0), (*a, z0)], [[0, 3, 2, 1]], [[(u0, .4), (u0, .3), (u1, .3), (u1, .4)]], 'Strata', cl(c, .85))
            b.add([(*a, z1 + .004), (*d, z1 + .004), (*m2(d, e), z1 + .004), (*m2(a, f_), z1 + .004)], [[0, 1, 2, 3]], [[(u0, 0), (u1, 0), (u1, .05), (u0, .05)]], 'Plain', edge)
            if k == 0: b.add([(*e, z1), (*f_, z1), (*f_, -.05), (*e, -.05)], [[0, 3, 2, 1]], [[(u0, .4), (u0, .3), (u1, .3), (u1, .4)]], 'Strata', cl(c, .9))
    deep = grow(POND, -.80); pts = [(x * .8, y * .8) for x in range(-16, 17) for y in range(-4, 22)]; pts = [p for p in pts if in_pond(*p, deep) and edge_dist(*p, deep) > .3]
    field(b, [deep], pts, lambda x, y: in_pond(x, y, deep), 'PondBed', WHITE, lambda x, y: -.80 - .75 * min(1, edge_dist(x, y, deep) / 2.2) + .06 * math.sin(x * 2.1) * math.sin(y * 1.7), .22)
    for i in range(46):  # boulders sitting on the bank
        k = rnd.randrange(n); p = grow(POND, rnd.uniform(-.25, .35))[k]; r = rnd.uniform(.16, .42)
        if min(math.hypot(p[0] - 12, p[1] - 9.2), math.hypot(p[0] + 3.5, p[1] + 1.4)) < 1.7: continue
        stack(b, p[0], p[1], r * 1.15, r, -.25, r * rnd.uniform(.45, .85), 3, i + 50, ROCK, .42, .16, pts=14)
    b.build(True)
    w = Mesh('Water'); pts = [(x * .9, y * .9) for x in range(-14, 15) for y in range(-3, 20)]; pts = [p for p in pts if in_pond(*p) and edge_dist(*p) > .4]; field(w, [grow(POND, .10)], pts, lambda x, y: in_pond(x, y, grow(POND, .10)), 'Water', WHITE, lambda x, y: -.30, .1); o = w.build(False); o['flat'] = 1

    # ---------------- stone path: gate -> cherry -> each puzzle
    p = Mesh('Path'); route = [[(0, -17.2), (0, -14.5), (-.4, -11.4), (-1.2, -8.8), (-2.0, -7.6)], [(-1.2, -8.8), (3, -8.4), (8, -8.6), (11.4, -8.0), (14, -7.9)], [(-2.0, -5.8), (-2.6, -3.6), (-3.6, -2.4)], [(-8.4, -7.2), (-10.6, -5.6), (-12.2, -3.8), (-14.2, -1.4), (-16.0, .6), (-16.5, 2.4)], [(14, -7.9), (18.2, -6.6), (18.6, -1.2), (16.6, 3.8), (14.4, 7.6), (12.8, 9.2)]]
    done = []
    for R in route:
        pt = [Vector(q) for q in R]
        for a, c in zip(pt, pt[1:]):
            L_ = (c - a).length; k = max(1, int(L_ / .92))
            for i in range(k):
                q = a.lerp(c, (i + .5) / k) + Vector((rnd.uniform(-.12, .12), rnd.uniform(-.12, .12)))
                if any((q - d).length < .72 for d in done): continue
                done.append(q); s_ = rnd.uniform(.44, .60); sheet(p, ring_poly(q.x, q.y, s_ * 1.15, s_, 10, len(done), .10, 2.8, rnd.uniform(0, 3)), -.02, rnd.uniform(.035, .06), cl(WARM, rnd.uniform(.86, 1.05)), 'Slab', bev=.025, den=.8)
    anchors.extend(dict(name='slab', x=q.x, y=0, z=q.y, r=.75, a=0) for q in done)
    # the cherry's pedestal with a slot in each quarter
    sheet(p, ring_poly(*TREE, 2.35, 2.35, 40, 3, .015), -.02, .14, WARM, 'Slab', den=.5); sheet(p, ring_poly(*TREE, 1.80, 1.80, 40, 3, .0), .10, .34, cl(WARM, .93), 'Slab', den=.5); sheet(p, ring_poly(*TREE, 1.40, 1.40, 40, 4, .03), .30, .40, (.52, .40, .32), 'Strata')
    for k in range(4):
        a = -PI * .75 + k * PI / 2; c, s_ = math.cos(a), math.sin(a); x, y = TREE[0] + 1.98 * c, TREE[1] + 1.98 * s_; p.lathe((x, y, .12), [(0, 0), (.27, 0), (.29, .03), (.20, .10), (.17, .34), (.27, .44), (.29, .50), (.22, .50), (.19, .45), (0, .45)], 'Strata', cl(STONE, 1.05), 22); p.lathe((x, y, .605), [(.225, 0), (.245, .015), (.225, .03)], 'Brass', GOLD, 22); anchor(f'slot{k}', x, .62, y)
    block('pedestal', *TREE, 2.32, 0, -1, .14, 0, 1); block('pedestal', *TREE, 1.80, 0, -1, .36, 0, 1); block('trunk', *TREE, .62, 0, -1, 4, 0, 1)
    p.build(True)

    # ---------------- walls: a dragon wall with tiled cap, louvre windows and the moon gate
    w = Mesh('Walls'); top = lambda t: 2.55 + .30 * math.sin(t * .62)
    def wall(a, c, skip=None):
        a, c = Vector(a), Vector(c); L_ = (c - a).length; d = (c - a) / L_; nrm = Vector((d.y, -d.x)); n_ = int(L_ / .5); cap = []
        for q in S:
            v = []; f = []; uv = []
            for i in range(n_ + 1):
                t = L_ * i / n_; h = top(t); pt = a + d * t + nrm * .17 * q; cap.append((*(a + d * t), h)) if q > 0 else None
                v += [(*pt, -.1), (*pt, .42), (*pt, h + .02)]
                if i:
                    for j in range(2): r = [(i - 1) * 3 + j, i * 3 + j, i * 3 + j + 1, (i - 1) * 3 + j + 1]; f.append(r if q < 0 else r[::-1]); uv.append([(v[z][0] * abs(d.x) * .3 + v[z][1] * abs(d.y) * .3, v[z][2] * .3) for z in f[-1]])
            w.add(v, f, uv, 'Plaster', lambda q_: (.62, .64, .70) if q_[2] < .40 else (1, .985, .95))
        tilecap(w, cap); k = int(L_ / 5.2)
        for i in range(k):
            t = L_ * (i + .5) / k
            if skip and skip(t): continue
            ce = a + d * t; ang = math.atan2(d.y, d.x)
            for q in S:
                o_ = ce + nrm * q * .172; u = d * .62; e = Vector((o_.x, o_.y, 1.50)); h = .46; r = [e - Vector((*u, h)), e + Vector((*u, -h)), e + Vector((*u, h)), e + Vector((*-u, h))]; w.add(r, [[0, 1, 2, 3] if q > 0 else [3, 2, 1, 0]], [[(0, 0), (1, 0), (1, 1), (0, 1)] if q > 0 else [(0, 1), (1, 1), (1, 0), (0, 0)]], 'Louver', WHITE)
                for sx, sz, l, vert in ((0, h, .66, 0), (0, -h, .66, 0), (.62, 0, .50, 1), (-.62, 0, .50, 1)): cc = e + Vector((*(d * sx), sz)); w.box(cc, (.09, .10, l * 2) if vert else (l * 2, .10, .09), 'Paint', NAVY, .015, (0, 0, ang))
    wall((X0, Z0), (-3.2, Z0)); wall((3.2, Z0), (X1, Z0))
    G = 2.05   # half of each side gate with its frame
    for a, c in (((X1, Z0), (X1, -6.8 - G)), ((X1, -6.8 + G), (X1, Z1)), ((X1, Z1), (7.3 + G, Z1)), ((7.3 - G, Z1), (-13.5 + G, Z1)), ((-13.5 - G, Z1), (X0, Z1)), ((X0, Z1), (X0, -10.5 + G)), ((X0, -10.5 - G), (X0, Z0))): wall(a, c)
    # moon gate: square outline to round hole
    R_ = 1.45; cz = 1.62; N_ = 48
    def rim(a): c, s_ = math.cos(a), math.sin(a); return (R_ * c, cz + R_ * s_)
    def box_(a): c, s_ = math.cos(a), math.sin(a); k = min(3.2 / max(abs(c), 1e-6), (1.98 if s_ > 0 else cz + .1) / max(abs(s_), 1e-6)); return (k * c, cz + k * s_)
    A = [2 * PI * i / N_ + .0001 for i in range(N_)]; A = sorted(A + [math.atan2(1.98, 3.2), PI - math.atan2(1.98, 3.2), PI + math.atan2(cz + .1, 3.2), 2 * PI - math.atan2(cz + .1, 3.2)]); N_ = len(A)
    for q in S:
        y = Z0 + q * .24; v = [(rim(a)[0], y, rim(a)[1]) for a in A] + [(box_(a)[0], y, box_(a)[1]) for a in A]; f = [[i, (i + 1) % N_, N_ + (i + 1) % N_, N_ + i] for i in range(N_)]; f = [x if q > 0 else x[::-1] for x in f]; w.add(v, f, [[(v[z][0] * .3, v[z][2] * .3) for z in x] for x in f], 'Plaster', (1, .985, .95))
    v = [(rim(a)[0], Z0 + q * .24, rim(a)[1]) for q in S for a in A]; w.add(v, [[i, N_ + i, N_ + (i + 1) % N_, (i + 1) % N_] for i in range(N_)], [[(i * .1, 0), (i * .1, .2), (i * .1 + .1, .2), (i * .1 + .1, 0)] for i in range(N_)], 'Slab', (.80, .80, .84))
    for q in S:
        P_ = [Vector((rim(a)[0] * 1.03, Z0 + q * .27, cz + (rim(a)[1] - cz) * 1.03)) for a in A]; w.tube(P_ + [P_[0], P_[1]], .075, 'Slab', (.72, .74, .80), 8)
    tilecap(w, [(-3.45, Z0, 3.58), (-1.8, Z0, 3.66), (0, Z0, 3.72), (1.8, Z0, 3.66), (3.45, Z0, 3.58)], .60, .42)
    for q in S: w.box((q * 3.2, Z0, 1.8), (.34, .62, 3.7), 'Plaster', (1, .985, .95), .04)
    for q in S:
        w.box((0, Z0 + q * .29, 3.33), (1.62, .10, .56), 'Paint', GOLDC, .03); r = [(-.72 * -q, Z0 + q * .345, 3.12), (.72 * -q, Z0 + q * .345, 3.12), (.72 * -q, Z0 + q * .345, 3.54), (-.72 * -q, Z0 + q * .345, 3.54)]; w.add(r, [[0, 1, 2, 3]], [[(0, 0), (1, 0), (1, 1), (0, 1)]], 'Plaque', WHITE)
    w.build(True)
    for nm, x, y, hx, hy in (('wall', (X0 - 3.2) / 2, Z0, (-3.2 - X0) / 2 + .1, .2), ('wall', (X1 + 3.2) / 2, Z0, (X1 - 3.2) / 2 + .1, .2), ('gate', -2.35, Z0, .95, .3), ('gate', 2.35, Z0, .95, .3)): block(nm, x, y, hx, hy, -1, 9)
    block('gate', 0, Z0, 1.5, .1, -1, 9)

    # ---------------- 1: the vine cliff on the right
    c = Mesh('Cliff'); cx, cy, hx, hy, H = CLIFF
    pal = [(.92, .82, .70), (.84, .72, .64), (.96, .88, .76), (.80, .68, .62)]
    stack(c, cx, cy, hx, hy, -.1, H, 7, 21, pal, .0, .012, 9.0, 60, jitter=.03)
    stack(c, cx + 1.0, cy + 3.5, 2.9, 1.9, -.1, 4.9, 9, 5, pal, .45, .10, 2.6, 30); stack(c, cx + 3.9, cy + 1.2, 1.5, 2.2, -.1, 3.9, 7, 9, pal, .35, .10, 2.6, 26); stack(c, cx - 2.0, cy + 2.7, 1.5, 1.0, -.1, 2.1, 5, 12, pal, .35, .12, 2.4, 22)
    stack(c, cx - 3.35, cy - 1.3, .62, .55, -.1, .9, 3, 31, pal, .35, .12, 2.2, 16)
    block('cliff', cx, cy, hx, hy, -1, H); block('rock', cx + 1.0, cy + 3.5, 2.35, 1.7, -1, 4.9); block('rock', cx + 3.9, cy + 1.2, 1.2, 1.9, -1, 3.9); block('rock', cx - 2.0, cy + 2.7, 1.15, 0, -1, 2.1, 0, 1); block('rock', cx - 3.35, cy - 1.3, .5, 0, -1, .9, 0, 1)
    lantern(c, cx + 2.2, cy + 1.3, s=.8); c.xf.clear()
    c.v = [(v_[0], v_[1], v_[2]) for v_ in c.v]
    c.build(True); anchor('petal0', cx + .6, H + 1.05, cy - .1); anchor('cliff', cx, H, cy)
    # where the vine steps unfold: along the front of the cliff, then round the upper pavilion wall
    for i in range(6): anchor(f'stepA{i}', cx - 2.45 + i * .86, .43 * (i + 1), cy - hy - .46, .52, 0)
    fy = cy - hy
    def vine(name, P_, r0, leafy):
        m = Mesh(name); pts_ = [Vector(q) for q in P_]; L_ = [0]
        for a, d in zip(pts_, pts_[1:]): L_.append(L_[-1] + (d - a).length)
        k = len(m.f); m.tube(pts_, [r0 * (1 - .55 * l / L_[-1]) for l in L_], 'Vine', WHITE, 9); m.uv = [[(u, math.floor(v_ / .2 + .5) / (len(pts_) - 1)) for u, v_ in q] for q in m.uv]; o = m.build(False); o['flat'] = 1; return pts_
    def snake(a, d, n_, amp, seed, fn):
        r_ = random.Random(seed); return [fn(i / n_, amp * math.sin(i * .9 + seed) + r_.uniform(-.03, .03)) for i in range(n_ + 1)]
    va = lambda t, w_: (cx - 2.95 + 5.6 * t, fy - .10 - .05 * math.sin(t * 17), max(.02, .10 + 2.92 * t + w_)); vine('VineA0', snake(0, 0, 40, .16, 1, va), .10, 1)
    vb = lambda t, w_: (cx - 2.6 + 5.2 * t, fy - .08, max(.02, .02 + 2.7 * t ** 1.2 - w_ * 1.3)); vine('VineA1', snake(0, 0, 36, .20, 3, vb), .07, 1)
    vc = lambda t, w_: (cx - 1.4 + w_ * 1.6 + 2.2 * t, fy - .09, 3.0 * t); vine('VineA2', snake(0, 0, 30, .20, 5, vc), .06, 1)
    d = Mesh('DryA')
    for s_, f_, r_ in ((1, va, .035), (3, vb, .026), (5, vc, .022)): d.tube([Vector(q) + Vector((0, .02, 0)) for q in snake(0, 0, 30, .18, s_, f_)], r_, 'Bark', (.60, .46, .36), 6)
    for i in range(6): x, z = cx - 2.45 + i * .86, .43 * (i + 1); d.ball((x, fy - .10, z), (.075, .075, .11), 'Plain', lambda v_, z=z: lerp((.52, .60, .34), (.98, .55, .66), min(1, max(0, (v_[2] - z) / .10 + .3))), 10); d.tube([(x, fy, z - .16), (x, fy - .08, z - .06)], .02, 'Bark', (.60, .46, .36), 5)
    d.build(True)

    # ---------------- 2: the little island and the tall rock beside a lotus
    i_ = Mesh('Isle'); stack(i_, ISLE[0], ISLE[1], ISLE[2] + .35, ISLE[2] + .35, -1.5, -.12, 4, 41, ROCK, .08, .05, 2, 34); sheet(i_, ring_poly(ISLE[0], ISLE[1], ISLE[2], ISLE[2], 34, 44, .03), -.14, .14, (.62, .74, .46), 'Strata')
    stack(i_, ROCKP[0], ROCKP[1], ROCKP[2] + .16, ROCKP[2] + .10, -1.4, ROCKP[3], 9, 47, ROCK, .16, .05, 2.2, 26, jitter=.03); stack(i_, ISLE[0] + .9, ISLE[1] + .95, .42, .36, .1, .62, 3, 49, ROCK, .3, .1, pts=14); lantern(i_, ISLE[0] + 1.0, ISLE[1] - .5, s=.72); i_.xf.clear(); i_.build(True)
    block('isle', ISLE[0], ISLE[1], ISLE[2], 0, -2, .14, 0, 1); block('pillar', ROCKP[0], ROCKP[1], ROCKP[2], 0, -2, ROCKP[3], 0, 1); block('rock', ISLE[0] + .9, ISLE[1] + .95, .36, 0, -1, .62, 0, 1); block('lamp', ISLE[0] + 1.0, ISLE[1] - .5, .24, 0, -1, 1.2, 0, 1)
    anchor('petal3', ROCKP[0], ROCKP[3] + 1.0, ROCKP[1]); anchor('leaf0', LEAF1[0], LEAF1[3], LEAF1[1], LEAF1[2]); anchor('leaf1', LEAF2[0], LEAF2[3], LEAF2[1], LEAF2[2])

    # ---------------- 3: the walled court whose door hangs on a rope
    k = Mesh('Court'); x0, x1, y0, y1 = COURT; Hc = 3.0; hw, dh = .95, 2.25
    def slabwall(ax, ay, bx, by, z0, z1): k.box(((ax + bx) / 2, (ay + by) / 2, (z0 + z1) / 2), (abs(bx - ax) + .34, abs(by - ay) + .34, z1 - z0), 'Plaster', lambda v_: (.62, .64, .70) if v_[2] < .3 else (1, .985, .95), .03, None, .3)
    slabwall(x0 + .17, y0, DOORX - hw - .17, y0, 0, Hc); slabwall(DOORX + hw + .17, y0, x1 - .17, y0, 0, Hc); slabwall(DOORX - hw, y0, DOORX + hw, y0, dh, Hc); slabwall(x0, y1, x1, y1, 0, Hc); slabwall(x0, y0, x0, y1, 0, Hc); slabwall(x1, y0, x1, y1, 0, Hc)
    tilecap(k, [(x0 - .3, y0, Hc), (DOORX, y0, Hc), (x1 + .3, y0, Hc)]); tilecap(k, [(x0 - .3, y1, Hc), (x1 + .3, y1, Hc)]); tilecap(k, [(x0, y0, Hc), (x0, y1, Hc)]); tilecap(k, [(x1, y0, Hc), (x1, y1, Hc)])
    for q in S: k.box((DOORX + q * (hw + .08), y0 - .20, dh / 2 + .05), (.18, .18, dh + .1), 'Strata', (.72, .74, .80), .03)
    k.box((DOORX, y0 - .20, dh + .12), (2 * hw + .52, .20, .22), 'Strata', (.72, .74, .80), .03)
    # the door hangs from a gallows beam; its rope runs over two pulleys to the bowl
    for q in S: k.box((DOORX + q * 1.35, y0 - .10, 2.5), (.17, .17, 5.0), 'Wood', WOODD, .03)
    k.box((DOORX, y0 - .10, 4.98), (3.3, .22, .20), 'Wood', WOODL, .03); bx, by = BOWL
    for q in S: k.box((bx + q * 1.25, by, 1.75), (.17, .17, 3.7), 'Wood', WOODD, .03); k.tube([(bx + q * 1.25, by, 2.5), (bx + q * .7, by, 3.45)], .05, 'Wood', WOODD, 6)
    k.box((bx, by, 3.58), (3.0, .22, .20), 'Wood', WOODL, .03)
    for q in S:
        block('post', bx + q * 1.25, by, .12, 0, -1, 4);
    k.lathe((bx, by, 0), [(1.36, -.02), (1.36, .05), (1.33, .07), (1.02, .07), (1.0, .05), (1.0, -.1)], 'Slab', WARM, 34)
    k.lathe((bx, by, -.55), [(1.0, .56), (.98, .50), (.96, 0), (0, 0)], 'Strata', (.34, .32, .38), 30)
    k.build(True)
    rope = Mesh('Rope'); P1, P2 = Vector((bx, by, 3.42)), Vector((DOORX, y0 - .10, 4.82)); sag = [P1.lerp(P2, t) - Vector((0, 0, .20 * math.sin(PI * t))) for t in np.linspace(0, 1, 16)]; rope.tube(sag, .035, 'Cloth', (.94, .78, .50), 7)
    for P_ in (P1, P2): d_ = (P2 - P1).normalized(); ax_ = (d_.y, -d_.x, 0); rope.lathe(P_ - Vector(ax_) * .05, [(0, 0), (.17, 0), (.13, .05), (.17, .10), (0, .10)], 'Brass', GOLD, 18, ax_)
    rope.build(True)
    for nm, x, y, hx_, hy_ in (('court', (x0 + DOORX - hw) / 2, y0, (DOORX - hw - x0) / 2 + .17, .2), ('court', (x1 + DOORX + hw) / 2, y0, (x1 - DOORX - hw) / 2 + .17, .2), ('court', (x0 + x1) / 2, y1, 3.17, .2), ('court', x0, (y0 + y1) / 2, .2, 2.9), ('court', x1, (y0 + y1) / 2, .2, 2.9)): block(nm, x, y, hx_, hy_, -1, 9)
    block('lintel', DOORX, y0, hw, .2, dh, 9)
    for q in S: block('post', DOORX + q * 1.35, y0 - .10, .12, 0, -1, 5)
    anchor('door', DOORX, 0, y0, hw, dh); anchor('bowl', bx, 0, by, .95); anchor('petal2', DOORX, 1.45, 6.3); anchor('pulleyBowl', bx, 3.42, by); anchor('pulleyDoor', DOORX, 4.82, y0 - .10)
    s_ = Mesh('Altar'); sheet(s_, ring_poly(DOORX, 6.3, .75, .75, 8, 1, 0, turn=.39), 0, .16, WARM, 'Slab', den=.6); s_.lathe((DOORX, 6.3, .14), [(.34, 0), (.24, .08), (.20, .36), (.32, .46), (.34, .52), (0, .52)], 'Strata', STONE, 20); s_.build(True); block('altar', DOORX, 6.3, .40, 0, -1, .66, 0, 1)

    # ---------------- 4: the pavilion on the water and its bridge
    px, py = PAV; v = Mesh('Pavilion'); T8 = math.cos(PI / 8); oct_ = lambda r, z0=0: ring_poly(px, py, r / T8, r / T8, 8, 0, 0, turn=PI / 8)
    stack(v, px, py, 3.35, 3.35, -1.5, -.05, 4, 61, ROCK, .04, .05, 2, 36); sheet(v, oct_(2.95), -.10, .22, STONE, 'Slab', den=.5); sheet(v, oct_(2.75), .18, .45, WARM, 'Slab', den=.5)
    for i in range(8):
        a = PI / 8 + i * PI / 4; r = 2.52; cx_, cy_ = px + r * math.cos(a), py + r * math.sin(a); v.lathe((cx_, cy_, .44), [(.20, 0), (.21, .08), (.15, .14), (.125, .20), (.12, 2.62), (.15, 2.70), (.15, 2.86)], 'Paint', REDW, 16); v.lathe((cx_, cy_, .60), [(.128, 0), (.132, .02), (.128, .05)], 'Paint', GOLDC, 14)
        v.box((cx_, cy_, 3.30), (.34, .34, .12), 'Paint', NAVY, .02, (0, 0, a)); v.box((cx_, cy_, 3.42), (.46, .46, .10), 'Paint', GOLDC, .02, (0, 0, a))
    for i in range(8):
        a = i * PI / 4; r = 2.52 * T8; hw_ = 2.52 * math.sin(PI / 8); q = Vector((px + r * math.cos(a), py + r * math.sin(a))); t = Vector((-math.sin(a), math.cos(a))); A_, B_ = q - t * (hw_ - .10), q + t * (hw_ - .10)
        v.box((q.x, q.y, 3.10), (.12, 2 * hw_, .30), 'Paint', cl(NAVY, 1.1), .02, (0, 0, a)); v.box((q.x + .065 * math.cos(a), q.y + .065 * math.sin(a), 3.10), (.02, 2 * hw_ - .3, .16), 'Paint', GOLDC, .005, (0, 0, a))
        lattice(v, A_, B_, 2.52, 2.92, cl(REDW, 1.1), 4, .018)
        if i: lattice(v, A_, B_, .50, 2.46, REDW, 3, .026)
    roof(v, px, py, 3.5, 3.55, 1.45, 4.78); up = 1.45
    for i in range(8):
        a = i * PI / 4; hw_ = up * math.tan(PI / 8); q = Vector((px + up * math.cos(a), py + up * math.sin(a))); t = Vector((-math.sin(a), math.cos(a))); A_, B_ = q - t * hw_, q + t * hw_; v.add([(*A_, 4.6), (*B_, 4.6), (*B_, 6.5), (*A_, 6.5)], [[0, 1, 2, 3]], [[(0, 0), (.36, 0), (.36, .6), (0, .6)]], 'Plaster', (.98, .90, .76))
        o_ = Vector((math.cos(a), math.sin(a))) * .03; lattice(v, A_ + t * .16 + o_, B_ - t * .16 + o_, 5.05, 6.05, REDW, 3, .02); v.box((A_.x, A_.y, 5.5), (.13, .13, 1.9), 'Paint', REDW, .02, (0, 0, a))
    roof(v, px, py, 2.25, 6.35, .22, 8.0, .26, nu=6); v.lathe((px, py, 7.92), [(.26, 0), (.28, .08), (.14, .14), (.20, .26), (.22, .36), (.12, .48), (.05, .56), (.03, .74), (0, .76)], 'Brass', GOLD, 20)
    # inside: a stone table and the folding screen that shows how the garden's seasons carry you to the roof
    v.build(True)
    sc_ = Mesh('Screen'); base = px - 1.05
    for j in range(3):
        yy = py - .92 + j * .92; zig = .16 if j % 2 else -.16; a_, b_ = (base + (zig if j != 1 else -zig) * .5, yy - .45), (base - (zig if j != 1 else -zig) * .5, yy + .45); d_ = Vector(b_) - Vector(a_); ang = math.atan2(d_.y, d_.x)
        sc_.box(((a_[0] + b_[0]) / 2, yy, 1.42), (.94, .06, 1.86), 'Paint', WOODD, .015, (0, 0, ang)); n_ = Vector((d_.y, -d_.x)).normalized() * .036
        for q in S:
            A2, B2 = Vector(a_) + d_ * .06 + n_ * q, Vector(b_) - d_ * .06 + n_ * q; o_ = [(*A2, .62), (*B2, .62), (*B2, 2.26), (*A2, 2.26)]; u0, u1 = j / 3, (j + 1) / 3; sc_.add(o_, [[0, 1, 2, 3] if q > 0 else [1, 0, 3, 2]], [[(u0, 0), (u1, 0), (u1, 1), (u0, 1)] if q > 0 else [(u0, 0), (u1, 0), (u1, 1), (u0, 1)]], 'Screen', WHITE)
    o = sc_.build(False); o['flat'] = 1
    block('screen', px - 1.05, py, .14, 1.4, -1, 2.4); block('base', px, py, 2.75, 0, -2, .45, 0, 2)
    for i in range(1, 8): a = i * PI / 4; r = 2.52 * T8; block('lattice', px + r * math.cos(a), py + r * math.sin(a), .09, 1.0, .3, 3.5, -a)
    for i in (0, 7): a = PI / 8 + i * PI / 4; block('column', px + 2.52 * math.cos(a), py + 2.52 * math.sin(a), .15, 0, -1, 3.5, 0, 1)
    anchor('roof0', px, 3.55, py, 3.5, 4.78); anchor('roof0in', px, 0, py, 1.45); anchor('roof1', px, 6.35, py, 2.25, 8.0); anchor('petal1', px, 8.95, py); block('tower', px, py, 1.42, 0, 4.3, 6.5, 0, 2)
    for i in range(5): a = math.radians(196 + i * 17); anchor(f'stepB{i}', px + 2.92 * math.cos(a), 4.42 + .42 * i, py + 2.92 * math.sin(a), .50, math.degrees(a))
    def wrap(t, w_, r=1.56): a = math.radians(178 + 100 * t); z = 4.55 + 1.75 * t + w_; r = r + max(0, .0) + .05 * math.sin(t * 20); return (px + r * math.cos(a), py + r * math.sin(a), z)
    # the vine hugs the upper wall, then hooks over the upper eave
    pts_ = [wrap(t, .10 * math.sin(t * 24)) for t in np.linspace(0, 1, 36)]; vine('VineB0', pts_, .085, 1); vine('VineB1', [wrap(t, .16 * math.sin(t * 17 + 2) + .12) for t in np.linspace(.05, .95, 32)], .06, 1)
    for i in range(5):
        a = math.radians(196 + i * 17); z = 4.42 + .42 * i; vine(f'VineB{2 + i}', [(px + r * math.cos(a), py + r * math.sin(a), z - .10 + .10 * math.sin((r - 1.5) * 2.4)) for r in np.linspace(1.5, 2.95, 12)], .055, 1)
    d = Mesh('DryB'); d.tube([Vector(wrap(t, .10 * math.sin(t * 24), 1.54)) for t in np.linspace(0, 1, 36)], .030, 'Bark', (.60, .46, .36), 6)
    for i in range(5): a = math.radians(196 + i * 17); z = 4.42 + .42 * i; d.ball((px + 1.60 * math.cos(a), py + 1.60 * math.sin(a), z), (.075, .075, .11), 'Plain', lambda v_, z=z: lerp((.52, .60, .34), (.98, .55, .66), min(1, max(0, (v_[2] - z) / .10 + .3))), 10)
    d.build(True)
    ic = Mesh('Icicles')
    for R0, z0, nn in ((3.5, 3.50, 46), (2.25, 6.30, 30)):
        for i in range(nn):
            a = 2 * PI * i / nn + rnd.uniform(-.04, .04); r = R0 / max(math.cos((a + PI / 8) % (PI / 4) - PI / 8), .5) * .99; l = rnd.uniform(.12, .42); ic.lathe((px + r * math.cos(a), py + r * math.sin(a), z0 + .02), [(0, 0), (.035, 0), (.026, -l * .5), (0, -l)], 'Shiny', (.80, .92, 1), 6)
    o = ic.build(False); o['flat'] = 1
    # bridge, arched, with the gold post caps of the campus pond
    br = Mesh('Bridge'); xa, xb = 7.05, 12.75; f = lambda x: .42 + .46 * (1 - ((x - (xa + xb) / 2) / ((xb - xa) / 2)) ** 2) - .32 * max(0, (x - xb + 1.2) / 1.2) ** 2; n_ = 24
    for i in range(n_): x = xa + (xb - xa) * (i + .5) / n_; e = .02; an = math.atan2(f(x + e) - f(x - e), 2 * e); br.box((x, py, f(x) - .04), ((xb - xa) / n_ - .02, 1.86, .08), 'Wood', cl(WOODL if i % 2 else (.86, .60, .38), rnd.uniform(.94, 1.05)), .012, (0, -an, 0))
    for q in S:
        br.tube([(x, py + q * .80, f(x) - .16) for x in np.linspace(xa, xb, 14)], .10, 'Wood', WOODD, 8); br.tube([(x, py + q * .90, f(x) + .72) for x in np.linspace(xa, xb, 16)], .055, 'Paint', REDW, 8); br.tube([(x, py + q * .90, f(x) + .36) for x in np.linspace(xa, xb, 16)], .03, 'Paint', REDW, 6)
        for x in np.linspace(xa + .05, xb - .05, 7): br.box((x, py + q * .90, f(x) + .38), (.10, .10, .86), 'Paint', REDW, .015); br.ball((x, py + q * .90, f(x) + .88), .085, 'Brass', GOLD, 12)
        for x in (8.6, 10.4): br.lathe((x, py + q * .7, -1.6), [(.13, 0), (.11, f(x) + 1.35)], 'Wood', WOODD, 10)
        block('rail', (xa + xb) / 2, py + q * .92, (xb - xa) / 2, .07, -1, 1.9)
    br.build(True); anchor('bridge', (xa + xb) / 2, .42, py, (xb - xa) / 2, .93)

    # ---------------- the waterfall rockery at the back
    r_ = Mesh('Rockery'); stack(r_, -3.0, 18.3, 2.9, 1.5, -.1, 3.6, 8, 81, ROCK, .28, .10, 2.6, 34); stack(r_, -5.8, 18.6, 1.7, 1.2, -.1, 2.6, 6, 83, ROCK, .35, .12, 2.4, 26); stack(r_, .1, 18.7, 1.7, 1.1, -.1, 2.2, 5, 85, ROCK, .35, .12, 2.4, 26)
    stack(r_, -3.9, 16.6, .7, .8, -.4, 1.0, 4, 87, ROCK, .3, .12, pts=18); stack(r_, -1.9, 16.7, .8, .8, -.4, 1.2, 4, 89, ROCK, .3, .12, pts=18); r_.build(True)
    for x, y, rr, h in ((-3.0, 18.2, 2.0, 4), (-5.8, 18.6, 1.4, 3), (.1, 18.7, 1.4, 3), (-3.9, 16.6, .65, 1), (-1.9, 16.7, .7, 1.2)): block('rock', x, y, rr, 0, -1, h, 0, 1)
    fa = Mesh('Falls'); prof = [(17.4, 3.62), (16.95, 3.58), (16.72, 3.2), (16.66, 2.0), (16.60, .8), (16.45, -.28)]; run = 0; V_ = []; U_ = []
    for i, (y, z) in enumerate(prof):
        run += math.dist(prof[i - 1], prof[i]) if i else 0
        for j in range(9): x = -3.0 + (j / 8 - .5) * (1.0 + .12 * i); V_.append((x, y - .05 * math.cos((j / 8 - .5) * PI), z)); U_.append((j / 8, run / 4.6))
    F_ = [[i * 9 + j, i * 9 + j + 1, (i + 1) * 9 + j + 1, (i + 1) * 9 + j] for i in range(5) for j in range(8)]; F_ = [q[::-1] for q in F_]; fa.add(V_, F_, [[U_[k_] for k_ in q] for q in F_], 'Water', WHITE); o = fa.build(False); o['flat'] = 1

    # ---------------- trees, benches, lanterns
    t = Mesh('Trunks'); branchy(t, *TREE, 7.4, 3, 0, 2.7, 8, .42, .25, 1.55, 330, True, (.46, .32, .32), .5)
    for x, y, h, s_ in ((17.6, 5.0, 5.0, 4), (17.8, 15.8, 5.6, 6), (-17.4, -6.8, 5.2, 8), (-9.6, 18.0, 5.4, 10), (6.6, -13.6, 5.0, 14)): branchy(t, x, y, h, s_, 1, 1.55, 6, .20, .25, 1.05, 190, col=(.44, .32, .30))
    for x, y, h, s_ in ((17.6, -13.4, 4.6, 21), (-11.4, -13.6, 4.8, 23), (-11.6, 13.2, 4.6, 25), (10.0, 18.6, 4.6, 27)): branchy(t, x, y, h, s_, 2, 1.4, 6, .18, .24, 1.0, 180, col=(.56, .42, .34))
    willow(t, 13.8, 13.0, 4.8, 31); willow(t, -18.6, 9.9, 4.8, 33); willow(t, 8.0, -3.4, 4.6, 35)
    pine(t, -18.6, -14.4, 6.2, 41); pine(t, 4.4, 18.8, 5.8, 43); pine(t, 19.0, 10.6, 6.0, 45); pine(t, -17.6, 17.6, 6.2, 47)
    bamboo(t, 19.2, -9.6, 11, 51); bamboo(t, 14.6, 19.0, 11, 53); bamboo(t, -19.3, -1.8, 10, 55); bamboo(t, -7.0, -16.0, 9, 57, .7); bamboo(t, 11.6, -15.8, 9, 59, .7)
    t.build(True)
    pr = Mesh('Props')
    for x, y in ((-2.2, -13.2), (2.4, -12.4), (13.6, 10.8), (-9.9, -7.9), (-15.0, -3.2), (-8.6, 15.2), (15.4, -9.6)): lantern(pr, x, y); block('lamp', x, y, .28, 0, -1, 1.4, 0, 1)
    pr.xf.clear()
    for x, y, a in ((4.6, -5.0, 0), (-13.0, -8.6, .9), (17.4, .6, PI / 2 + .1)):
        pr.xf.append(place((x, y, 0), a)); pr.box((0, 0, .46), (1.7, .46, .09), 'Slab', WARM, .03)
        for q in S: stack(pr, q * .55, 0, .22, .20, 0, .42, 2, 9, ROCK, .1, .06, pts=12)
        pr.xf.pop(); block('bench', x, y, .85, .25, -1, .5, -a)
    for i in range(26):  # stones along the walls
        side = rnd.randrange(3); x, y = ((rnd.uniform(-19, 19), 20.0), (20.0, rnd.uniform(-15, 19)), (-20.1, rnd.uniform(-15, 19)))[side]; r = rnd.uniform(.3, .7); stack(pr, x, y, r * 1.2, r, -.1, r * rnd.uniform(.8, 1.4), 4, 200 + i, ROCK, .4, .14, pts=16)
    stack(pr, -17.0, 13.6, 1.26, 1.26, -.1, 2.55, 7, 77, ROCK, .08, .06, 2.4, 26, jitter=.03)      # the rock behind the second frog
    pr.build(True)

    # ---------------- cut paper hills outside, then the sky
    h_ = Mesh('Hills')
    for k, (R, base, amp, col) in enumerate(((92, 11, 11, (.80, .86, .84)), (118, 18, 17, (.88, .92, .93)), (150, 26, 26, (.95, .97, 1.0)))):
        n_ = 220; hs = []
        for i in range(n_):
            a = 2 * PI * i / n_; q = Vector((math.cos(a) * (2.2 + k), math.sin(a) * (2.2 + k), k * 9.1)); z = base + amp * (.5 + .9 * mnoise.noise(q)) + 1.5 * (3 - k) * .4 * abs(math.sin(a * (46 - 9 * k))); hs.append(max(4, z))
        for i in range(n_):
            j = (i + 1) % n_; a, b2 = 2 * PI * i / n_, 2 * PI * j / n_; P_ = lambda a_, z, r=R: (r * math.cos(a_), 16 + r * math.sin(a_), z); q = [P_(b2, -1), P_(a, -1), P_(a, hs[i]), P_(b2, hs[j])]; lo = cl(col, .80)
            h_.add(q, [[0, 1, 2, 3]], [[(j * .12, 0), (i * .12, 0), (i * .12, hs[i] * .06), (j * .12, hs[j] * .06)]], 'Hill', (1, 1, 1)); h_.c[-1] = [lo, lo, col, col]
            q = [P_(b2, hs[j] - .02, R - .03), P_(a, hs[i] - .02, R - .03), P_(a, hs[i] + .55, R - .03), P_(b2, hs[j] + .55, R - .03)]; h_.add(q, [[0, 1, 2, 3]], [[(0, 0)] * 4], 'Hill', (1.0, 1.0, 1.0)); h_.c[-1] = [(1, 1, 1)] * 4
    o = h_.build(False); o['flat'] = 1
    k_ = Mesh('Sky'); k_.ball((0, 0, 0), 1, 'SeasonSky', WHITE, 32, bot=-.35); o = k_.build(False); o['flat'] = 1
    json.dump(dict(pond=[dict(x=round(a, 3), z=round(b_, 3)) for a, b_ in POND], blocks=blocks, anchors=anchors, leaves=leaves), open('GardenLayout.json', 'w'), indent=0)
    print('LAYOUT blocks', len(blocks), 'anchors', len(anchors), 'clusters', len(leaves), 'leaves', sum(l['count'] for l in leaves))


# ================================================================ pieces that move
def bits():
    def loose(name, flat=False, pivot=(0, 0, 0)):
        m = Mesh(name, pivot)
        def done(): o = m.build(False); o['flat'] = 1 if flat else 0; return o
        return m, done
    # the lotus: one unit wide, a shallow bowl with a wavy raised rim and a notch, plus stalk, flower, bud and seed pod
    m, d = loose('LotusLeaf', True); N_ = 40
    def leafp(r, a, dz=0): w_ = .055 * math.sin(a * 7) + .03 * math.sin(a * 11 + 1); z = -.030 + .10 * max(0, r - .80) / .20 * (1 + 4 * w_) + .02 * r; return (r * math.cos(a) * (1 + w_ * .35 * r ** 6), r * math.sin(a) * (1 + w_ * .35 * r ** 6), z + dz)
    rs = [0, .25, .5, .72, .86, .95, 1.0]
    for dz, col in ((0, WHITE), (-.045, (.72, .80, .62))):
        v = [leafp(0, 0, dz)] + [leafp(r, 2 * PI * i / N_, dz) for r in rs[1:] for i in range(N_)]; f = [[0, 1 + i, 1 + (i + 1) % N_] for i in range(N_)] + [[1 + j * N_ + i, 1 + (j + 1) * N_ + i, 1 + (j + 1) * N_ + (i + 1) % N_, 1 + j * N_ + (i + 1) % N_] for j in range(len(rs) - 2) for i in range(N_)]
        f = f if dz == 0 else [q[::-1] for q in f]; m.add(v, f, [[(.5 + v[k][0] * .485, .5 + v[k][1] * .485) for k in q] for q in f], 'Lotus', col)
    v = [leafp(1, 2 * PI * i / N_, dz) for dz in (0, -.045) for i in range(N_)]; m.add(v, [[i, N_ + i, N_ + (i + 1) % N_, (i + 1) % N_] for i in range(N_)], [[(.5, .5)] * 4] * N_, 'Plain', (.95, 1, .84)); d()
    m, d = loose('LotusStalk', True); m.tube([(0, 0, -1), (.02, 0, -.6), (-.02, .01, -.25), (0, 0, 0)], [.075, .07, .065, .09], 'Paint', (.52, .72, .34), 10); d()
    m, d = loose('LotusFlower', True)
    for ring_, (k, tilt, L_, col) in enumerate(((8, .35, .30, (1, .62, .74)), (8, .72, .28, (1, .74, .82)), (6, 1.10, .24, (1, .86, .90)))):
        for i in range(k):
            a = 2 * PI * (i + ring_ * .5) / k; c, s_ = math.cos(a), math.sin(a); pt = lambda u, w_: (c * (math.cos(tilt) * u) - s_ * w_, s_ * (math.cos(tilt) * u) + c * w_, math.sin(tilt) * u + .18 * u * u / L_)
            v = [pt(.02, 0), pt(L_ * .45, -.085), pt(L_, 0), pt(L_ * .45, .085), pt(L_ * .5, 0)]; v[4] = (v[4][0], v[4][1], v[4][2] - .02); m.add(v, [[0, 1, 4], [1, 2, 4], [2, 3, 4], [3, 0, 4]], [[(0, 0)] * 3] * 4, 'Plain', lambda q, col=col: lerp((1, .95, .92), col, min(1, math.hypot(q[0], q[1]) / .22)))
    m.lathe((0, 0, .02), [(.03, 0), (.075, .10), (0, .11)], 'Plain', (.98, .84, .36), 10); d()
    m, d = loose('LotusPod', True); m.lathe((0, 0, 0), [(.012, -.6), (.014, -.02), (.10, .08), (.11, .11), (0, .10)], 'Bark', (.72, .54, .36), 10); d()
    # the leaf steps of the vines
    m, d = loose('VineStep', True)
    def lf(u, w_): h = .44 * math.sin(PI * min(1, u) ** .72) ** .8 * (1 - .12 * u); return (w_ * h * 1.15, u * 1.0, .03 * (1 - w_ * w_) + .05 * abs(w_) - .05 * u * u)
    nu, nw = 10, 6
    for dz, col in ((0, WHITE), (-.07, (.62, .74, .50))):
        v = [lf(.02 + .97 * i / nu, -1 + 2 * j / nw) for i in range(nu + 1) for j in range(nw + 1)]; v = [(a, b, c + dz) for a, b, c in v]; f = [[i * (nw + 1) + j, i * (nw + 1) + j + 1, (i + 1) * (nw + 1) + j + 1, (i + 1) * (nw + 1) + j] for i in range(nu) for j in range(nw)]; f = f if dz == 0 else [q[::-1] for q in f]
        m.add(v, f, [[(.5 + v[k][0] * .5, v[k][1]) for k in q] for q in f], 'Plain', lambda q, w_=col, top=dz == 0: tuple(a * b for a, b in zip(w_, (.86, .97, .56) if abs(q[0]) < .022 else lerp((.22, .56, .20), (.46, .78, .28), min(1, abs(q[0]) * 2.2)))))
    e = [lf(.02 + .97 * i / nu, q) for q in (1, -1) for i in (range(nu + 1) if q > 0 else range(nu, -1, -1))]; k = len(e); m.add([(a, b, c) for a, b, c in e] + [(a, b, c - .07) for a, b, c in e], [[i, k + i, k + (i + 1) % k, (i + 1) % k] for i in range(k)], [[(0, 0)] * 4] * k, 'Plain', (.44, .66, .30))
    for x, y, s_, c in ((-.30, .20, 1, (1, .60, .74)), (.32, .30, .8, (1, .80, .86)), (.26, .10, .7, (1, .60, .74))):
        for i in range(5): a = i * 1.257; q = (x + .06 * s_ * math.cos(a), y + .06 * s_ * math.sin(a), .10); m.ball(q, (.05 * s_, .05 * s_, .018), 'Plain', c, 8)
        m.ball((x, y, .115), .025 * s_, 'Plain', (1, .86, .36), 8)
    d()
    # the lifting stone door and the bowl
    m, d = loose('Door'); hw, dh = .93, 2.25; pal = [(.66, .70, .80), (.74, .77, .85)]
    for i in range(5): z0, z1 = dh * i / 5, dh * (i + 1) / 5; m.box((0, 0, (z0 + z1) / 2), (2 * hw, .20, dh / 5 - .015), 'Strata', pal[i % 2], .03)
    m.lathe((0, -.10, 1.25), [(.52, 0), (.52, .05), (.44, .06), (.42, .03), (0, .03)], 'Slab', (.92, .88, .80), 32, (0, -1, 0))
    for i in range(6): a = i * PI / 3 + .3; m.box((.21 * math.cos(a), -.155, 1.25 + .21 * math.sin(a)), (.30, .03, .055), 'Paint', (.52, .74, .92), .01, (0, -a, 0))
    m.tube([(0, 0, dh - .05), (0, 0, dh + .12)], .05, 'Brass', GOLD, 8); d()
    m, d = loose('Bowl'); m.lathe((0, 0, 0), [(0, -.20), (.55, -.20), (.86, -.08), (.95, .06), (.95, .12), (.88, .12), (.78, 0), (.45, -.07), (0, -.08)], 'Strata', (.80, .82, .88), 36)
    for q in S: m.tube([(q * .90, 0, .10), (q * .52, 0, 1.1), (0, 0, 2.0)], .03, 'Cloth', (.94, .78, .50), 7)
    m.tube([(0, .90, .10), (0, .52, 1.1), (0, 0, 2.0)], .03, 'Cloth', (.94, .78, .50), 7); m.lathe((0, 0, 1.96), [(.05, 0), (.08, .04), (.05, .10), (0, .10)], 'Brass', GOLD, 12)
    m.lathe((0, 0, .121), [(.80, 0), (.84, .006), (.87, 0)], 'Brass', GOLD, 36); d()
    m, d = loose('SnowHeap'); m.ball((0, 0, 0), (.92, .92, .42), 'Snow', WHITE, 26, 0, None, lambda p: (p[0], p[1], p[2] * (1 + .10 * math.sin(p[0] * 7) * math.sin(p[1] * 6)))); d()
    # petals: one blossom-shaped charm per season
    def charm(name, k, col, tipc, fn):
        m, d = loose(name, True)
        for i in range(k):
            a = 2 * PI * i / k + PI / 2; c, s_ = math.cos(a), math.sin(a); o_ = fn(); v = [(c * u - s_ * w_, -h, s_ * u + c * w_) for u, w_, h in o_] + [(c * u - s_ * w_, h, s_ * u + c * w_) for u, w_, h in o_]; n = len(o_); mid = n - 1
            f = [[j, (j + 1) % mid, mid] for j in range(mid)]; f = f + [[n + (j + 1) % mid, n + j, n + mid] for j in range(mid)] + [[(j + 1) % mid, j, n + j, n + (j + 1) % mid] for j in range(mid)]; m.add(v, f, [[(0, 0)] * len(q) for q in f], 'Plain', lambda q: lerp(col, tipc, min(1, math.hypot(q[0], q[2]) / .30)))
        m.lathe((0, -.05, 0), [(0, 0), (.055, 0), (.06, .05), (.055, .10), (0, .10)], 'Brass', GOLD, 14, (0, 1, 0)); d()
    charm('Charm0', 5, (1, .50, .66), (1, .84, .90), lambda: [(.03, -.03, .02), (.16, -.12, .02), (.29, -.09, .02), (.27, 0, .02), (.29, .09, .02), (.16, .12, .02), (.03, .03, .02), (.16, 0, .055)])
    charm('Charm1', 8, (.96, .98, .80), (.36, .80, .44), lambda: [(.03, -.025, .02), (.14, -.075, .02), (.31, 0, .02), (.14, .075, .02), (.03, .025, .02), (.15, 0, .05)])
    charm('Charm2', 5, (1, .76, .26), (.96, .34, .14), lambda: [(.02, -.03, .02), (.12, -.05, .02), (.14, -.11, .02), (.20, -.07, .02), (.33, 0, .02), (.20, .07, .02), (.14, .11, .02), (.12, .05, .02), (.02, .03, .02), (.14, 0, .05)])
    charm('Charm3', 6, (1, 1, 1), (.46, .74, 1), lambda: [(.03, -.02, .02), (.15, -.022, .02), (.20, -.085, .02), (.235, -.07, .02), (.215, -.02, .02), (.33, 0, .02), (.215, .02, .02), (.235, .07, .02), (.20, .085, .02), (.15, .022, .02), (.03, .02, .02), (.16, 0, .04)])
    # the season dial held in a bear's glove
    m, d = loose('Dial_Disc', True); m.lathe((0, 0, 0), [(0, 0), (.5, 0), (.5, -.03), (0, -.03)], 'Kraft', (.94, .82, .62), 48, (0, -1, 0)); N_ = 48; v = [(0, -.004, 0)] + [(.49 * math.cos(2 * PI * i / N_), -.004, .49 * math.sin(2 * PI * i / N_)) for i in range(N_)]; m.add(v, [[0, 1 + i, 1 + (i + 1) % N_] for i in range(N_)], [[(.5 + v[k][0], .5 + v[k][2]) for k in (0, 1 + i, 1 + (i + 1) % N_)] for i in range(N_)], 'DialFace', WHITE); d()
    m, d = loose('Dial_Frame'); m.lathe((0, .03, 0), [(.50, 0), (.56, 0), (.58, .03), (.56, .065), (.515, .065), (.505, .04)], 'Brass', GOLD, 48, (0, -1, 0)); m.lathe((0, -.01, 0), [(.06, 0), (.07, .03), (.04, .05), (0, .05)], 'Brass', GOLD, 18, (0, -1, 0)); m.slab([(-.075, .67), (0, .50), (.075, .67), (0, .72)], -.05, .0, 'Shiny', (.90, .22, .20), bev=.012)
    m.lathe((0, .02, -.54), [(.05, 0), (.065, -.04), (.055, -.12), (.07, -.30), (.05, -.40)], 'Wood', (.62, .32, .22), 14); d()
    m, d = loose('Dial_Paw'); W = (.97, .96, .94); m.ball((.02, .05, -.78), (.17, .15, .15), 'Cloth', W, 18)
    for i in range(3): m.ball((-.10 + i * .085, -.07, -.72 - .02 * abs(i - 1)), (.055, .075, .065), 'Cloth', W, 12)
    m.ball((.15, -.03, -.68), (.055, .06, .10), 'Cloth', W, 12, rot=(0, -.5, 0)); m.lathe((.03, .08, -.86), [(.14, 0), (.17, -.03), (.17, -.09), (.15, -.10)], 'Cloth', (.96, .80, .28), 18, None); m.tube([(.03, .08, -.94), (.08, .16, -1.25), (.16, .30, -1.7)], [.16, .20, .24], 'Cloth', (.20, .38, .66), 16); d()
    # the gardener: a Malayan night heron, famous on every Taiwanese campus for standing perfectly still
    BR, BR2, DK, CR = (.70, .42, .26), (.56, .32, .22), (.16, .15, .22), (.96, .86, .66)
    m, d = loose('Heron_Body')
    m.ball((0, .06, .62), (.23, .36, .25), 'Fur', lambda v_: lerp(CR, BR, min(1, max(0, (v_[2] - .46) / .12 + .25 * math.sin(v_[1] * 30)))), 26, rot=(.42, 0, 0)); m.ball((0, .40, .50), (.12, .20, .07), 'Fur', BR2, 14, rot=(-.35, 0, 0))
    for q in S: m.ball((q * .20, .10, .64), (.06, .30, .17), 'Fur', lambda v_: lerp(BR2, DK, .5 + .5 * math.sin(v_[1] * 42 + v_[2] * 20)), 16, rot=(.45, 0, q * -.1))
    m.ball((0, -.16, .62), (.19, .20, .23), 'Cloth', (.30, .56, .46), 20, rot=(.42, 0, 0)); m.box((0, -.335, .56), (.16, .02, .12), 'Cloth', (.24, .46, .38), .01, (.30, 0, 0))
    for q in S: m.tube([(q * .10, -.24, .80), (q * .15, -.05, .92), (q * .10, .10, .92)], .02, 'Cloth', (.30, .56, .46), 6)
    for q in S:
        m.tube([(q * .09, .05, .42), (q * .10, .02, .22), (q * .10, .05, .03)], [.04, .026, .024], 'Plain', (.56, .62, .42), 8)
        for a in (-.5, 0, .5): m.tube([(q * .10, .05, .03), (q * .10 + .13 * math.sin(a), .05 - .15 * math.cos(a), .012)], [.022, .010], 'Plain', (.56, .62, .42), 6)
        m.tube([(q * .10, .05, .03), (q * .10, .15, .012)], [.02, .01], 'Plain', (.56, .62, .42), 6)
    d()
    P_ = (0, -.10, .82); m, d = loose('Heron_Head', False, P_)
    m.tube([(0, -.08, .72), (0, -.16, .86), (0, -.13, 1.0), (0, -.12, 1.08)], [.15, .13, .115, .10], 'Fur', lambda v_: lerp(CR, BR, min(1, max(0, (v_[1] + .20) / .08))) if v_[1] > -.27 else CR, 16); m.ball((0, -.13, 1.13), (.135, .17, .13), 'Fur', BR, 22); m.ball((0, -.09, 1.185), (.125, .18, .095), 'Fur', DK, 20, rot=(-.12, 0, 0))
    m.tube([(0, .04, 1.20), (0, .17, 1.19), (0, .27, 1.14)], [.07, .045, .008], 'Fur', DK, 8); m.lathe((0, -.26, 1.10), [(.055, 0), (.045, .08), (.022, .19), (0, .25)], 'Shiny', lambda v_: lerp((.78, .74, .52), (.24, .24, .30), min(1, max(0, (-v_[1] - .30) / .16))), 12, (0, -1, -.10))
    for q in S:
        o_ = lambda k, up=0: (q * (.100 + .77 * k), -.205 - .64 * k, 1.140 + up); z_ = (0, 0, -q * .70)
        m.ball(o_(0), (.022, .066, .050), 'Plain', (.50, .72, .78), 16, rot=z_); m.ball(o_(.012), (.020, .044, .042), 'Shiny', (1, .82, .18), 18, rot=z_); m.ball(o_(.024), (.012, .021, .025), 'Shiny', INKC, 14, rot=z_); m.ball(o_(.034, .010), .0065, 'Plain', WHITE, 8)
    d()
    m, d = loose('Heron_Lid', False, P_)
    for q in S: m.ball((q * .112, -.215, 1.142), (.026, .049, .046), 'Fur', BR2, 14, rot=(0, 0, -q * .70))
    d()
    m, d = loose('Heron_Wear0', False, P_)  # spring: a ring of blossoms
    for i in range(9):
        a = 2 * PI * i / 9; x, y = .118 * math.cos(a), -.085 + .150 * math.sin(a)
        for j in range(5): b = j * 1.257 + i; m.ball((x + .026 * math.cos(b), y + .026 * math.sin(b), 1.235), (.022, .022, .012), 'Plain', (1, .62, .74) if i % 2 else (1, .84, .88), 6)
        m.ball((x, y, 1.246), .012, 'Plain', (1, .84, .36), 6)
    d()
    m, d = loose('Heron_Wear1', False, P_)  # summer: straw hat and sunglasses
    m.lathe((0, -.08, 1.245), [(0, .13), (.10, .125), (.125, .06), (.13, 0), (.26, -.02), (.265, -.005), (.13, .02)], 'Kraft', (1, .86, .52), 28); m.lathe((0, -.08, 1.255), [(.133, 0), (.133, .035)], 'Cloth', (.90, .30, .26), 24)
    for q in S: m.box((q * .105, -.285, 1.145), (.11, .025, .075), 'Shiny', (.10, .10, .16), .012, (0, 0, q * .5)); m.tube([(q * .15, -.26, 1.16), (q * .155, -.08, 1.17)], .008, 'Shiny', INKC, 5)
    m.tube([(-.05, -.31, 1.16), (.05, -.31, 1.16)], .009, 'Shiny', INKC, 5); d()
    m, d = loose('Heron_Wear2', False, P_)  # autumn: a red scarf and a maple leaf on the head
    m.lathe((0, -.13, .90), [(.13, -.05), (.165, -.03), (.17, .02), (.13, .05)], 'Cloth', (.86, .28, .18), 22); m.box((.09, -.27, .78), (.10, .03, .26), 'Cloth', (.86, .28, .18), .012, (.25, .12, 0)); m.box((.10, -.29, .70), (.102, .032, .04), 'Cloth', CREAMC, .006, (.25, .12, 0))
    pts = []
    for a, L_ in ((-1.95, .62), (-1.0, .92), (0, 1.0), (1.0, .92), (1.95, .62)):
        for u, w_ in ((.30, -.13), (.55, -.24), (.62, -.15), (1, 0), (.62, .15), (.55, .24), (.30, .13)): c, s_ = math.cos(a + PI / 2), math.sin(a + PI / 2); pts.append((.14 * L_ * (u * c - w_ * s_), .14 * L_ * (u * s_ + w_ * c)))
    n_ = len(pts); m.xf.append(lambda p: (p[0], -.09 + p[2] * .3 + p[1] * 0 - .02, 1.29 + p[2] * .3 + p[1])); m.add([(0, .01, 0)] + [(a, 0, b) for a, b in pts], [[0, 1 + i, 1 + (i + 1) % n_] for i in range(n_)], [[(0, 0)] * 3] * n_, 'Plain', (.96, .46, .14)); m.xf.pop(); d()
    m, d = loose('Heron_Wear3', False, P_)  # winter: ear muffs, a blue scarf and a cap of snow
    m.tube([(-.15, -.10, 1.15), (-.13, -.09, 1.25), (0, -.09, 1.30), (.13, -.09, 1.25), (.15, -.10, 1.15)], .016, 'Shiny', (.90, .30, .34), 8)
    for q in S: m.ball((q * .155, -.10, 1.13), (.04, .065, .065), 'Cloth', (.98, .62, .66), 14)
    m.ball((0, -.07, 1.275), (.10, .13, .06), 'Snow', WHITE, 16); m.lathe((0, -.13, .90), [(.13, -.05), (.168, -.03), (.172, .03), (.13, .06)], 'Cloth', (.30, .52, .84), 22); m.box((-.09, -.27, .78), (.10, .03, .26), 'Cloth', (.30, .52, .84), .012, (.25, -.12, 0)); d()
    # things that pop up in one season only
    m, d = loose('Pop0')  # spring: an open paper parasol and a picnic
    m.tube([(0, 0, .02), (.32, 0, 1.45)], .022, 'Wood', WOODD, 8); K = 12; ap = Vector((.33, 0, 1.50)); ax = Vector((.32, 0, 1.43)).normalized(); u = ax.orthogonal().normalized(); w_ = ax.cross(u); rim_ = [ap - ax * .34 + (u * math.cos(2 * PI * i / K) + w_ * math.sin(2 * PI * i / K)) * .85 for i in range(K)]
    for i in range(K): m.add([ap, rim_[i], rim_[(i + 1) % K]], [[0, 1, 2]], [[(0, 0)] * 3], 'Paper', (.98, .52, .56) if i % 2 else (1, .90, .86)); m.tube([ap, rim_[i]], .010, 'Wood', WOODD, 4)
    m.box((-.5, .1, .02), (1.3, .95, .03), 'Cloth', (.98, .80, .84), .01); m.box((-.55, .1, .13), (.42, .30, .20), 'Wood', (.86, .64, .36), .03)
    for i in range(3): m.ball((-.14 + i * .02, -.16 + i * .12, .075), .055, 'Plain', ((1, .70, .78), (1, 1, .94), (.66, .84, .54))[i], 12)
    d()
    m, d = loose('Pop1')  # summer: a cut watermelon on a stool and a paper fan
    m.lathe((0, 0, 0), [(.30, 0), (.32, .04), (.26, .06), (.24, .34), (.34, .38), (.34, .42), (0, .42)], 'Wood', WOODL, 20)
    m.ball((-.02, 0, .60), .21, 'Plain', lambda v_: (.20, .52, .26) if math.sin(math.atan2(v_[1], v_[0] + .02) * 9) > 0 else (.48, .76, .36), 26)
    for a, y in ((.2, -.30), (-.3, -.34)): m.xf.append(place((.12 + a * .4, y + .02, .50), a)); m.add([(-.16, 0, 0), (.16, 0, 0), (0, 0, -.0), (0, 0, .19)] , [[0, 1, 3]], [[(0, 0)] * 3], 'Plain', (.96, .30, .30)); m.box((0, 0, -.015), (.34, .05, .035), 'Plain', (.30, .64, .32), .008); m.xf.pop()
    m.tube([(.62, 0, 0), (.62, 0, .62)], .018, 'Wood', WOODD, 6); m.lathe((.62, .0, .84), [(0, 0), (.24, 0), (.24, .015), (0, .015)], 'Paper', (.62, .88, .92), 26, (0, -1, 0)); d()
    m, d = loose('Pop2')  # autumn: pumpkins, a rake
    for x, y, r, c in ((0, 0, .30, (.96, .52, .16)), (.52, -.10, .20, (.98, .64, .24)), (.28, -.36, .15, (.90, .42, .14))):
        m.ball((x, y, r * .78), (r, r, r * .80), 'Plain', lambda v_, x=x, y=y, c=c: cl(c, .82 + .24 * abs(math.cos(math.atan2(v_[1] - y, v_[0] - x) * 4))), 32, -1, None, lambda p: tuple(k * (1 - .09 * (1 - abs(math.cos(math.atan2(p[1], p[0]) * 4)))) if i < 2 else k for i, k in enumerate(p))); m.tube([(x, y, r * 1.45), (x + .03, y, r * 1.8)], [.035, .02], 'Bark', (.50, .56, .30), 6)
    m.tube([(-.45, .1, 0), (-.72, .3, 1.5)], .022, 'Wood', WOODL, 7)
    for i in range(7): m.tube([(-.45, .1, .12), (-.45 + (i - 3) * .07, .02, 0)], .009, 'Wood', WOODD, 4)
    d()
    m, d = loose('Pop3')  # winter: a snowman wearing the gate's colours
    m.ball((0, 0, .36), (.42, .42, .38), 'Snow', WHITE, 24); m.ball((0, 0, .92), (.29, .29, .28), 'Snow', WHITE, 22); m.lathe((0, 0, .70), [(.24, -.05), (.29, -.03), (.29, .04), (.23, .07)], 'Cloth', (.88, .28, .26), 22); m.box((.12, -.27, .56), (.11, .05, .28), 'Cloth', (.88, .28, .26), .015, (.12, 0, 0)); m.lathe((0, -.27, .92), [(.04, 0), (.02, .12), (0, .18)], 'Plain', (1, .56, .18), 10, (0, -1, 0))
    for q in S: m.ball((q * .10, -.25, 1.01), (.032, .02, .036), 'Shiny', INKC, 10); m.tube([(q * .36, 0, .52), (q * .62, -.05, .78), (q * .72, -.06, .92)], [.024, .018, .012], 'Bark', (.44, .32, .26), 6)
    for i in range(5): a = -.6 + i * .3; m.ball((.14 * math.sin(a), -.262, .85 - .05 * math.cos(a) + .02), .014, 'Shiny', INKC, 6)
    m.lathe((0, 0, 1.13), [(0, .20), (.15, .19), (.17, .02), (.27, 0), (.27, -.02), (0, -.02)], 'Paint', NAVY, 22); m.lathe((0, 0, 1.16), [(.172, 0), (.170, .045)], 'Paint', GOLDC, 20); d()
    m, d = loose('Shard', True)
    a = [(.0, .20), (.17, .04), (.10, -.18), (-.12, -.15), (-.19, .05)]; m.add([(x, y, .04) for x, y in a] + [(x * .9, y * .9, -.04) for x, y in a], [[0, 4, 3, 2, 1], [5, 6, 7, 8, 9]] + [[i, (i + 1) % 5, 5 + (i + 1) % 5, 5 + i] for i in range(5)], [[(0, 0)] * 5] * 2 + [[(0, 0)] * 4] * 5, 'Shiny', (.82, .93, 1)); d()
    m, d = loose('Koi')
    m.ball((0, 0, 0), (.085, .26, .075), 'Shiny', lambda v_: (.98, .42, .16) if math.sin(v_[1] * 17 + 1) + .6 * math.sin(v_[0] * 30) > .1 else (1, .97, .90), 18); m.add([(0, .22, 0), (-.10, .44, 0), (0, .36, 0), (.10, .44, 0)], [[0, 1, 2], [0, 2, 3]], [[(0, 0)] * 3] * 2, 'Plain', (1, .80, .66)); m.add([(-.07, -.04, 0), (-.20, .06, 0), (-.07, .06, 0), (.07, -.04, 0), (.20, .06, 0), (.07, .06, 0)], [[0, 1, 2], [3, 5, 4]], [[(0, 0)] * 3] * 2, 'Plain', (1, .80, .66)); d()
    for nm, c0, c1, body in (('Flyer0', (1, .70, .80), (1, .92, .60), 0), ('Flyer1', (.60, .90, .96), (.86, .98, 1), 1)):  # butterfly, dragonfly: two wings each on its own hinge
        m, d = loose(nm + '_Body', True); m.ball((0, 0, 0), (.016, .07 if not body else .13, .016), 'Shiny', INKC if not body else (.20, .52, .74), 8); d()
        for q, s_ in (('L', -1), ('R', 1)):
            m, d = loose(nm + '_' + q, True); w1 = [(0, -.05, 0), (s_ * .13, -.11, 0), (s_ * .15, -.02, 0), (s_ * .04, .01, 0)] if not body else [(0, -.07, 0), (s_ * .20, -.10, 0), (s_ * .21, -.06, 0), (0, -.035, 0)]; w2 = [(0, .0, 0), (s_ * .10, .02, 0), (s_ * .08, .10, 0), (s_ * .02, .05, 0)] if not body else [(0, -.02, 0), (s_ * .18, .0, 0), (s_ * .18, .04, 0), (0, .02, 0)]
            for w_, c in ((w1, c0), (w2, c1)): m.add(w_, [[0, 1, 2, 3]], [[(0, 0)] * 4], 'Plain', c)
            d()


if __name__ == '__main__':
    what = sys.argv[sys.argv.index('--') + 1]
    if what == 'garden': garden(); finish('Garden')
    else: bits(); finish('GardenBits')
