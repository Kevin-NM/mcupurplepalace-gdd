# Mesh kit for the library hall. Level space (x right, y up, z forward) = Blender (x, z, y).
import bpy, math, random
import numpy as np
from mathutils import Vector, Matrix, Euler
PI = math.pi
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
MATS = {n: bpy.data.materials.new('Lib' + n) for n in
        ('Wood', 'Floor', 'Wall', 'Rug', 'Books', 'Cloth', 'Portrait', 'Plain', 'Brass', 'Glow', 'Shiny', 'Pitch', 'Court', 'Football', 'Basket',
         'Paper', 'Kraft', 'Corr', 'Fur', 'Coat', 'Mat', 'Tile', 'Globe', 'Pass', 'Ticket', 'Tin', 'Panel', 'Hazard', 'Rack', 'LabFloor', 'Steel', 'Rubber', 'Goo',
         'FiberGlass', 'Cable', 'Brick', 'Crate', 'Server', 'HexPanel', 'DataFloor',
         'Marble', 'Carpet', 'Damask', 'Sky', 'Banner', 'Print', 'Cup', 'Sticker', 'Access', 'Notice',
         'Terrazzo', 'Paint', 'Ceiling', 'Chalkboard', 'Desk', 'DaySky', 'EyeSky', 'ClockFace', 'Exam', 'ExamPrint', 'Poster', 'Cork', 'ExitSign',
         'Vinyl', 'Sheet', 'Quilt', 'Curtain', 'NightSky', 'DawnSky', 'DormPoster', 'DormPrint', 'DormMirror',
         'MovePrint', 'BoxGrid', 'Paver', 'Tarp', 'Facade', 'MoveSky',
         'Meadow', 'Strata', 'RoofTile', 'Plaster', 'Slab', 'Bark', 'PondBed', 'Water', 'Lotus', 'Vine', 'SeasonSky', 'Hill', 'DialFace', 'Screen', 'Plaque', 'Snow', 'Louver',
         'StopPrint', 'StopLit', 'StopRoad', 'StopSky', 'StopDorm',
         'FoldPrint', 'FoldEarth', 'FoldTop', 'FoldBrick', 'FoldBack', 'FoldCorr', 'FoldLine', 'FoldPaint', 'FoldDecor', 'FoldFar', 'FoldFront', 'FoldHint', 'FoldCard', 'FoldSea', 'FoldWall',
         'BeastPaper', 'BeastFace', 'BeastSkin', 'GatePlaza', 'GateName',
         'WordTile', 'WordBody', 'WordPrint', 'WordGlow', 'WordFog',
         'CampWin', 'CampLamp', 'CampLeaf', 'CampPetal', 'CampGrass', 'CampGround', 'CampFar', 'CampCrystal', 'CampFibre', 'CampWater', 'CampCloud', 'CampSign', 'CampVeil', 'CampTown',
         'NetWall', 'NetRack', 'NetCloud',
         'Magnet', 'StoreFloor', 'TrackFloor')}
MI = list(MATS)
GOLD = (.95, .60, .20); MAHO = (.36, .135, .115); PLUM = (.27, .13, .25); INK = (.075, .05, .12); CREAM = (.88, .76, .56)
TEAL = (.13, .19, .21)
L = dict(solids=[], slots=[], papers=[], tracks=[], steps=[], flames=[], shafts=[], points=[])


def solid(x0, z0, x1, z1):
    L['solids'].append(dict(x0=min(x0, x1), z0=min(z0, z1), x1=max(x0, x1), z1=max(z0, z1)))


def lv(p): return dict(x=p[0], y=p[2], z=p[1])


def place(pos, yaw):
    c, n = math.cos(yaw), math.sin(yaw)
    return lambda p: (pos[0] + p[0] * c - p[1] * n, pos[1] + p[0] * n + p[1] * c, pos[2] + p[2])


class Mesh:
    def __init__(s, name, pivot=(0, 0, 0)):
        s.name = name; s.v = []; s.f = []; s.uv = []; s.c = []; s.m = []; s.xf = []; s.p = pivot

    def map(s, p):
        p = Vector(p)
        for x in reversed(s.xf): p = Vector(x(p))
        return p

    def add(s, v, f, uv, mat, col):
        b = len(s.v); flip = False
        if s.xf:  # mirrored transforms must reverse the winding
            o = Vector(v[0]); e = 1e-3; a = s.map(o)
            d = [(s.map(o + Vector(k)) - a) for k in ((e, 0, 0), (0, e, 0), (0, 0, e))]
            flip = d[0].cross(d[1]).dot(d[2]) < 0
        s.v += [s.map(p) - Vector(s.p) for p in v]
        for q, t in zip(f, uv):
            if flip: q, t = q[::-1], t[::-1]
            s.f.append([b + k for k in q]); s.uv.append(t); s.m.append(MI.index(mat))
            s.c.append([col(v[k]) for k in q] if callable(col) else col)  # a callable paints each corner

    def box(s, c, size, mat='Wood', col=MAHO, bev=.02, rot=None, den=.55):
        h = Vector(size) / 2; b = min(bev, min(h) * .8); c = Vector(c); R = Euler(rot).to_matrix() if rot else None
        v = []; idx = {}; S = (-1, 1)
        for x in S:
            for y in S:
                for z in S:
                    for a in range(3):
                        p = [x * (h[0] - b), y * (h[1] - b), z * (h[2] - b)]; p[a] = (x, y, z)[a] * h[a]
                        idx[x, y, z, a] = len(v); v.append(Vector(p))
        f = []
        for a in range(3):
            o = [k for k in range(3) if k != a]
            for q in S:
                r = []
                for u, w in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    t = [0, 0, 0]; t[a] = q; t[o[0]] = u; t[o[1]] = w; r.append(idx[(*t, a)])
                f.append(r)
            for u in S:
                for w in S:
                    r = []
                    for e, k in ((-1, o[0]), (1, o[0]), (1, o[1]), (-1, o[1])):
                        t = [0, 0, 0]; t[a] = e; t[o[0]] = u; t[o[1]] = w; r.append(idx[(*t, k)])
                    f.append(r)
        f += [[idx[x, y, z, a] for a in range(3)] for x in S for y in S for z in S]
        long = max(range(3), key=lambda k: size[k]); ox, oy = random.random(), random.random(); uv = []; g = []
        for r in f:
            ctr = sum((v[i] for i in r), Vector()) / len(r); n = (v[r[1]] - v[r[0]]).cross(v[r[2]] - v[r[0]])
            if n.dot(ctr) < 0: r = r[::-1]
            n = [abs(q) for q in n]; a = n.index(max(n)); o = [k for k in range(3) if k != a]
            if o[0] == long: o = o[::-1]
            uv.append([(v[i][o[0]] * den + ox, v[i][o[1]] * den + oy) for i in r]); g.append(r)
        s.add([(R @ p if R else p) + c for p in v], g, uv, mat, col)

    def lathe(s, c, prof, mat='Wood', col=MAHO, n=20, axis=None):
        R = Vector((0, 0, 1)).rotation_difference(Vector(axis)).to_matrix() if axis else Matrix.Identity(3)
        m = n + 1; v = []; f = []; uv = []; c = Vector(c)
        for r, z in prof:
            for i in range(m):
                a = 2 * PI * i / n; v.append(R @ Vector((r * math.cos(a), r * math.sin(a), z)) + c)
        for j in range(len(prof) - 1):
            for i in range(n):
                a, b, d, e = j * m + i, j * m + i + 1, (j + 1) * m + i + 1, (j + 1) * m + i
                q = [a, d, e] if prof[j][0] < 1e-5 else [a, b, e] if prof[j + 1][0] < 1e-5 else [a, b, d, e]
                f.append(q); uv.append([((t % m) / n * 1.2, prof[t // m][1] * .55) for t in q])
        s.add(v, f, uv, mat, col)

    def ball(s, c, r, mat='Plain', col=CREAM, n=20, bot=-1, rot=None, fn=None, uvm=0):
        r = r if hasattr(r, '__len__') else (r,) * 3; k = n // 2; v = []; f = []; uv = []; c = Vector(c)
        R = Euler(rot).to_matrix() if rot else Matrix.Identity(3); a0 = math.asin(bot)
        for j in range(k + 1):
            e = a0 + (PI / 2 - a0) * j / k
            for i in range(n):
                a = 2 * PI * i / n; p = Vector((math.cos(e) * math.cos(a), math.cos(e) * math.sin(a), math.sin(e)))
                if fn: p = Vector(fn(p))
                v.append(R @ Vector((p[0] * r[0], p[1] * r[1], p[2] * r[2])) + c)
        for j in range(k):
            for i in range(n):
                q = [j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i]
                if j == 0 and bot == -1: q = [q[0], q[2], q[3]]
                elif j == k - 1: q = [q[0], q[1], q[2]]
                f.append(q)
                if uvm: uv.append([((i + (t % n != i)) / n, (t // n) / k) for t in q])  # one clean wrap for printed balls
                else: uv.append([((t % n) / n * 2, (t // n) / k) for t in q])
        s.add(v, f, uv, mat, col)

    def tube(s, pts, rad, mat='Brass', col=GOLD, n=10, caps=True):
        pts = [Vector(p) for p in pts]; rad = rad if hasattr(rad, '__len__') else [rad] * len(pts); v = []; f = []; uv = []
        u = (pts[1] - pts[0]).normalized().orthogonal().normalized(); e = len(pts) - 1
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, e)] - pts[max(i - 1, 0)]).normalized(); u = (u - d * u.dot(d)).normalized(); w = d.cross(u)
            v += [p + (u * math.cos(2 * PI * k / n) + w * math.sin(2 * PI * k / n)) * rad[i] for k in range(n)]
        for i in range(e):
            for k in range(n):
                q = [i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k]
                f.append(q); uv.append([((t % n) / n, (t // n) * .2) for t in q])
        if caps:
            f += [list(range(n))[::-1], [e * n + k for k in range(n)]]; uv += [[(0, 0)] * n] * 2
        s.add(v, f, uv, mat, col)

    def grid(s, o, u, v, nu, nv, mat, col, uvs=(1, 1), uvo=(0, 0), fn=None):
        o, u, v = map(Vector, (o, u, v)); P = []; F = []; T = []; w = nu + 1
        for j in range(nv + 1):
            for i in range(w):
                p = o + u * (i / nu) + v * (j / nv); P.append(fn(p, i / nu, j / nv) if fn else p)
        for j in range(nv):
            for i in range(nu):
                a = j * w + i; q = [a, a + 1, a + w + 1, a + w]
                F.append(q); T.append([(uvo[0] + uvs[0] * (k % w) / nu, uvo[1] + uvs[1] * (k // w) / nv) for k in q])
        s.add(P, F, T, mat, col)

    def slab(s, poly, y0, y1, mat='Wood', col=MAHO, den=.55, bev=.02):
        """xz polygon, counter-clockwise seen from -y, extruded along y with a bevelled front."""
        n = len(poly); c = Vector((sum(p[0] for p in poly) / n, sum(p[1] for p in poly) / n)); ins = []
        for p in poly:
            d = Vector(p) - c; ins.append(c + d * (1 - bev / max(d.length, .01)))
        v = [(p[0], y0, p[1]) for p in ins] + [(p[0], y0 + bev, p[1]) for p in poly] + [(p[0], y1, p[1]) for p in poly] + [(c[0], y0, c[1])]
        f = [[3 * n, i, (i + 1) % n] for i in range(n)]
        for r in (0, 1): f += [[r * n + i, (r + 1) * n + i, (r + 1) * n + (i + 1) % n, r * n + (i + 1) % n] for i in range(n)]
        s.add(v, f, [[(v[i][2] * den, v[i][0] * den) for i in q] for q in f], mat, col)

    def top(s, c, a, b, z, t, col, mat='Wood'):
        """rounded table top"""
        o = []
        for q in np.linspace(0, 2 * PI, 28, endpoint=False):
            x, y = math.cos(q), math.sin(q); o.append((math.copysign(a * abs(x) ** .667, x), math.copysign(b * abs(y) ** .667, y)))
        n = 28; v = [(c[0] + x * k, c[1] + y * k, zz) for k, zz in ((.965, z), (1, z + t * .35), (1, z + t * .7), (.965, z + t)) for x, y in o]
        v += [(c[0], c[1], z + t), (c[0], c[1], z)]
        f = [[j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i] for j in range(3) for i in range(n)]
        f += [[3 * n + i, 3 * n + (i + 1) % n, 4 * n] for i in range(n)] + [[(i + 1) % n, i, 4 * n + 1] for i in range(n)]
        s.add(v, f, [[(v[i][1] * .5, v[i][0] * .5) for i in q] for q in f], mat, col)

    def build(s, bake=True):
        me = bpy.data.meshes.new(s.name); me.from_pydata([tuple(p) for p in s.v], [], s.f)
        for m in MATS.values(): me.materials.append(m)
        ul = me.uv_layers.new(name='UV'); cl = me.color_attributes.new('Tint', 'FLOAT_COLOR', 'CORNER')
        ul.data.foreach_set('uv', np.array([t for f in s.uv for t in f], 'f').ravel())
        cl.data.foreach_set('color', np.array([(*(s.c[i][k] if isinstance(s.c[i], list) else s.c[i]), 1) for i, f in enumerate(s.f) for k in range(len(f))], 'f').ravel())
        me.polygons.foreach_set('material_index', s.m); me.polygons.foreach_set('use_smooth', [True] * len(s.f)); me.update()
        o = bpy.data.objects.new(s.name, me); o.location = s.p; sc.collection.objects.link(o); o['bake'] = bake
        w = o.modifiers.new('w', 'WEIGHTED_NORMAL'); w.weight = 80
        return o


# ---------- books and bookcases ----------
PAL = [(.50, .09, .11), (.09, .27, .25), (.12, .17, .42), (.62, .36, .10), (.30, .12, .34), (.15, .31, .13), (.68, .54, .34), (.42, .17, .07), (.08, .11, .22), (.55, .20, .28)]


def book(m, x, y, z, t, h, d, col, design, lean=0, rot=None):
    """spine faces -y at y, stands on z"""
    def put(p):
        if rot: return Vector((x, y, z)) + rot @ Vector(p)
        c, n = math.cos(lean), math.sin(lean); return (x + p[0] * c + p[2] * n, y + p[1], z - p[0] * n + p[2] * c)
    m.xf.append(put); r = t / 2; b = min(.022, t * .35)
    cs = [(-r * math.cos(PI * i / 5), b - b * math.sin(PI * i / 5)) for i in range(6)] + [(r, d), (-r, d)]
    n = len(cs); v = []; zs = (0, .02, .98, 1); u0 = design / 8 + .004; uw = 1 / 8 - .008; f = []; uv = []
    for zz in (0, .012, h - .012, h):
        k = .94 if zz in (0, h) else 1; v += [(p[0] * k, p[1] + (.004 if k < 1 else 0), zz) for p in cs]
    for j in range(3):
        for i in range(n):
            k = (i + 1) % n; f.append([j * n + i, j * n + k, (j + 1) * n + k, (j + 1) * n + i])
            uv.append([(u0 + uw * i / 5, zs[j]), (u0 + uw * (i + 1) / 5, zs[j]), (u0 + uw * (i + 1) / 5, zs[j + 1]), (u0 + uw * i / 5, zs[j + 1])] if i < 5
                      else [(.90, .2), (.97, .2), (.97, .8), (.90, .8)])
    tp = len(v); ic = [(p[0] * .80, b * .9 if i < 6 else p[1] - .012, h - .016) for i, p in enumerate(cs)]; v += ic
    for i in range(n): k = (i + 1) % n; f.append([3 * n + i, 3 * n + k, tp + k, tp + i]); uv.append([(.92, .5)] * 4)
    f.append(list(range(n))[::-1]); uv.append([(.92, .5)] * n)
    m.add(v, f, uv, 'Books', col); m.add(ic, [list(range(n))], [[(.92, .5)] * n], 'Plain', (.80, .68, .46)); m.xf.pop()


def pile(m, x, y, z, n, seed, sz=1.0):
    rnd = random.Random(seed); a = rnd.random() * 6
    for i in range(n):
        t = rnd.uniform(.05, .12) * sz; w = rnd.uniform(.26, .36) * sz; h = rnd.uniform(.34, .46) * sz
        a += rnd.uniform(-.5, .5); x += rnd.uniform(-.025, .025); y += rnd.uniform(-.025, .025)
        R = Matrix.Rotation(a, 3, 'Z') @ Matrix.Rotation(PI / 2, 3, 'Y'); c = Vector((x, y, z + t / 2)) - R @ Vector((0, w / 2, h / 2))
        book(m, *c, t, h, w, rnd.choice(PAL), rnd.randrange(7), rot=R); z += t + .002
    return z


def candle(m, x, y, z, h, r=.045, flame=True):
    m.lathe((x, y, z), [(0, 0), (r * 1.25, 0), (r * 1.1, .02), (r, .05), (r * .94, h - .03), (r * 1.1, h), (r * .5, h - .012), (0, h - .012)], 'Plain', (.93, .82, .62), 12)
    m.tube([(x, y, z + h - .02), (x + .004, y, z + h + .03)], .005, 'Plain', INK, 6)
    if flame: L['flames'].append(dict(x=x, y=z + h + .055, z=y))


def trinket(m, x, y, z, k):
    if k == 0: m.lathe((x, y, z), [(0, 0), (.09, 0), (.10, .05), (.07, .16), (.035, .2), (.05, .24), (0, .24)], 'Shiny', (.10, .35, .38), 14)
    elif k == 1: m.ball((x, y, z + .15), .10, 'Shiny', (.45, .24, .5), 16); m.lathe((x, y, z), [(0, 0), (.08, 0), (.05, .06), (0, .06)], 'Brass', GOLD, 12)
    elif k == 2:
        m.lathe((x, y, z), [(0, 0), (.075, 0), (.085, .03), (.03, .05), (.026, .13), (0, .13)], 'Brass', GOLD, 12)
        m.lathe((x, y, z + .13), [(0, 0), (.03, 0), (.027, .11), (0, .115)], 'Plain', CREAM, 10)
    else: m.box((x, y, z + .1), (.18, .14, .2), col=(.2, .3, .3)); m.ball((x, y - .075, z + .11), (.06, .012, .06), 'Plain', CREAM, 14)


def bookcase(m, pos, yaw, W, H, D, rows, seed, tint=MAHO, slots=2, crown=True):
    rnd = random.Random(seed); ph = rnd.random() * 6

    def warp(p):  # crooked, top-heavy silhouette
        x, y, z = p; t = z / H
        x *= .965 + .26 * (t - .42) ** 2; x += .055 * math.sin(t * 3.4 + ph) * H / 4 * max(t, 0) ** .5
        return (x, y - .07 * max(0, t - .35) ** 2 * H / 4, z + .05 * math.cos(x / W * PI) * t)
    m.xf += [place(pos, yaw), warp]; hi = tuple(min(1, c * 1.35) for c in tint); dk = tuple(c * .55 for c in tint); f = -D / 2
    m.box((0, 0, .10), (W + .16, D + .12, .20), col=dk, bev=.03); m.box((0, 0, .235), (W + .08, D + .05, .07), col=hi, bev=.025)
    for k in range(8):
        dz = (H - .27) / 8; c = .27 + dz * (k + .5)
        for q in (-1, 1): m.box((q * (W / 2 - .05), 0, c), (.10, D, dz + .01), col=tint, bev=.008)
        m.box((0, D / 2 - .03, c), (W - .12, .04, dz + .01), col=dk, bev=.002)
    for q in (-1, 1):
        cx = q * (W / 2 - .05)
        pr = [(0, .28), (.085, .28), (.09, .34), (.06, .38), (.075, .46)] + [(.056 + .008 * math.sin(i * 1.1), .5 + (H - .98) * i / 9) for i in range(10)]
        m.lathe((cx, f - .015, 0), pr + [(.075, H - .40), (.06, H - .34), (.09, H - .28), (.095, H - .2), (0, H - .2)], col=hi, n=12)
        m.lathe((cx, f - .015, H * .5), [(.07, -.05), (.088, -.03), (.088, .03), (.07, .05)], 'Brass', GOLD, 12)
    rh = (H - .62) / rows; can = [r for r in range(rows) if .55 < .30 + r * rh < 2.5 and rh > .5]; keep = rnd.sample(can, min(slots, len(can)))
    for r in range(rows + 1):
        z = .30 + r * rh
        for k in range(4): m.box((-W / 2 + .1 + (W - .2) * (k + .5) / 4, 0, z - .028), ((W - .2) / 4 + .004, D - .03, .055), col=hi, bev=.012)
        if r == rows: break
        x = -W / 2 + .12; end = W / 2 - .12; room = rh - .10; hold = rnd.uniform(x + .3, end - .5) if r in keep else None; run = 0; y0 = f + .055
        while x < end - .04:
            if hold is not None and x > hold:  # gap kept free for a hiding book
                L['slots'].append(dict(p=lv(m.map((x + .105, y0, z))), yaw=-math.degrees(yaw), shelf=seed)); x += .22; hold = None; run = 0; continue
            if run <= 0:
                run = rnd.randint(2, 7); ser = rnd.random() < .55; col = rnd.choice(PAL); des = rnd.randrange(7); bt = rnd.uniform(.05, .105); bh = rnd.uniform(.62, .94) * room
                d = rnd.random()
                if d < .10 and x < end - .5:
                    zz = z
                    for q in range(rnd.randint(2, 4)):
                        t = rnd.uniform(.055, .085)
                        if zz + t > z + room: break
                        book(m, x + .02 + rnd.uniform(0, .03), y0 + .02, zz + t / 2, t, rnd.uniform(.32, .40), D * .6, rnd.choice(PAL), rnd.randrange(7), rot=Matrix.Rotation(PI / 2, 3, 'Y')); zz += t + .002
                    x += .46; run = 0; continue
                if d < .16 and x < end - .4 and room > .38: trinket(m, x + .14, y0 + .12, z, rnd.randrange(4)); x += .30; run = 0; continue
                if d < .22: x += rnd.uniform(.05, .12); run = 1
            t = bt if ser else rnd.uniform(.045, .11); h = bh if ser else min(room, bh * rnd.uniform(.86, 1.08))
            if x + t > end: break
            lean = 0; k = rnd.uniform(.85, 1.12)
            if run == 1 and rnd.random() < .5 and x + t + .11 < end and (hold is None or x < hold - .25): lean = -rnd.uniform(.08, .2); x += abs(math.sin(lean)) * h
            book(m, x + t / 2, y0 + rnd.uniform(-.018, .03), z + abs(math.sin(lean)) * t / 2, t, h, D * rnd.uniform(.55, .68), tuple(q * k for q in (col if ser else rnd.choice(PAL))), des if ser else rnd.randrange(7), lean)
            x += t + .003 + (.02 if lean else 0); run -= 1
    if crown:
        m.box((0, -.02, H - .16), (W + .10, D + .08, .12), col=tint, bev=.03); m.box((0, -.04, H - .06), (W + .22, D + .16, .09), col=hi, bev=.035); m.box((0, -.05, H + .02), (W + .32, D + .22, .07), col=dk, bev=.03)
        p = [(-W * .46, H + .05), (W * .46, H + .05)] + [(W * .46 * math.cos(a), H + .13 + .36 * max(0, math.sin(a)) ** 1.6) for a in np.linspace(0, PI, 17)]
        m.slab(p, f - .06, f + .06, col=tint, bev=.03); m.ball((0, f - .07, H + .24), (.15, .05, .12), 'Brass', GOLD, 14)
        for q in (-1, 1): m.lathe((q * W * .47, f + .02, H + .05), [(0, 0), (.08, 0), (.05, .05), (.10, .14), (.06, .25), (.02, .33), (0, .35)], 'Brass', GOLD, 12)
    del m.xf[-2:]


# ---------- ambient occlusion into tint alpha, then export ----------
def bake(o):
    me = o.data; ao = me.color_attributes.new('AO', 'FLOAT_COLOR', 'CORNER'); me.color_attributes.active_color = ao
    for q in sc.objects: q.select_set(False)
    o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.bake(type='AO', target='VERTEX_COLORS')
    n = len(me.loops); k = len(me.vertices); a = np.empty(n * 4, 'f'); c = np.empty(n * 4, 'f'); vi = np.empty(n, 'i')
    me.color_attributes['AO'].data.foreach_get('color', a); me.color_attributes['Tint'].data.foreach_get('color', c); me.loops.foreach_get('vertex_index', vi)
    mean = np.bincount(vi, a[::4], k) / np.maximum(1, np.bincount(vi, minlength=k)); c[3::4] = np.clip(mean[vi], 0, 1)
    me.color_attributes['Tint'].data.foreach_set('color', c); me.color_attributes.remove(me.color_attributes['AO']); me.color_attributes.active_color = me.color_attributes['Tint']


def group(o): return 'Owl' if o.name[:3] == 'Owl' else o.name.split('_')[0] if '_' in o.name and 'Glove' not in o.name else o.name


def finish(name):
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.render.bake.target = 'VERTEX_COLORS'
    try:
        p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
        for d in p.devices: d.use = True
        sc.cycles.device = 'GPU'
    except Exception as e: print('CPU bake', e)
    w = bpy.data.worlds.new('w'); sc.world = w; w.light_settings.distance = 1.5
    objs = list(sc.objects); flat = [o for o in objs if o.get('flat')]  # cut paper keeps clean faces
    still = [o for o in objs if o['bake'] and o not in flat]; dyn = [o for o in objs if not o['bake'] and o not in flat]
    for o in flat: o.hide_render = True
    for o in dyn: o.hide_render = True
    for o in still: bake(o)
    for o in still: o.hide_render = True
    for o in dyn:
        for q in dyn: q.hide_render = not (q is o or ('Lid' not in q.name and 'Dizzy' not in q.name and group(q) == group(o)))
        bake(o)
    for o in objs:
        o.hide_render = False; mi = [p.material_index for p in o.data.polygons]; used = sorted(set(mi)); ms = [o.data.materials[i] for i in used]
        o.data.materials.clear()
        for q in ms: o.data.materials.append(q)
        o.data.polygons.foreach_set('material_index', [used.index(i) for i in mi])
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=name + '.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                             use_mesh_modifiers=True, mesh_smooth_type='OFF', colors_type='LINEAR', bake_anim=False, path_mode='STRIP')
    bpy.ops.wm.save_as_mainfile(filepath=name + '.blend')
