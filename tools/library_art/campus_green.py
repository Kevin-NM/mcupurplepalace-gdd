# Trees, bushes, flower beds and grass. blender -b -P campus_green.py -- trees|beds       trees: one of each kind (Unity plants them from CampusLayout), beds: everything that covers the ground, in blocks
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campus_zones2 import *
from campus_land import clear, along, look, H, ROADD, PATHD
KINDS = dict(Camphor=dict(h=5.4, balls=[(0, 0, 0, 1.75), (1.35, .3, -.35, 1.25), (-1.3, -.3, -.2, 1.3), (.2, 1.2, .1, 1.15), (0, -1.2, .2, 1.1), (.2, 0, 1.1, 1.2)], col=(.20, .47, .11), col2=(.32, .58, .13)),
             Banyan=dict(h=4.6, balls=[(0, 0, .2, 1.9), (1.9, .2, -.2, 1.4), (-1.9, .1, -.1, 1.45), (.3, 1.6, 0, 1.3), (-.2, -1.6, 0, 1.3)], col=(.10, .36, .15), col2=(.16, .44, .16)),
             Flame=dict(h=4.8, balls=[(0, 0, .2, 1.6), (1.4, .1, -.1, 1.15), (-1.35, .2, .1, 1.2), (.1, -1.25, .15, 1.05), (0, 1.2, .1, 1.05)], col=(.92, .30, .07), col2=(.96, .48, .10)),
             Cherry=dict(h=4.5, balls=[(0, 0, .3, 1.5), (1.45, .2, 0, 1.15), (-1.4, .1, .1, 1.2), (.2, 1.3, .05, 1.05), (-.1, -1.3, 0, 1.05)], col=(.94, .46, .58), col2=(.98, .64, .72)),
             Lime=dict(h=4.0, balls=[(0, 0, .5, 1.25), (0, 0, 1.7, .95), (0, 0, -.6, 1.15)], col=(.46, .66, .13), col2=(.60, .74, .18)), Pine=dict(h=0, balls=[], col=(.06, .28, .19), col2=(.10, .36, .22)))
def tree(name, k):
    m = Mesh('Tree' + name); d = KINDS[name]; q = random.Random(len(name)); h = d['h']; bark = (.44, .28, .20)
    if name == 'Pine':
        m.tube([(0, 0, -.3), (0, 0, 7.4)], [.24, .06], 'Bark', bark, 8)
        for j in range(8):
            z = 1.5 + j * .80; r = 2.0 * (1 - j / 9.0); n = 11
            for i in range(n): a = 2 * PI * i / n + j * .5; c, s = math.cos(a), math.sin(a); t, u = math.cos(a + .30), math.sin(a + .30); v, w = math.cos(a - .30), math.sin(a - .30); e = q.uniform(.9, 1.1); col = cl(mixc(d['col'], d['col2'], q.random()), .72 + .06 * j); m.add([(0, 0, z + 1.1), (t * r * .8 * e, u * r * .8 * e, z + .06), (c * r * e, s * r * e, z - .24), (v * r * .8 * e, w * r * .8 * e, z + .06)], [[0, 3, 2], [0, 2, 1]], [[(0, 0), (1, 0), (1, 1)]] * 2, 'CampLeaf', lambda p, col=col, z=z, r=r: cl(col, .75 + .45 * min(1, math.hypot(p[0], p[1]) / r)))
    else:
        lean = q.uniform(-.2, .2); m.tube([(0, 0, -.35), (.02, 0, h * .12), (lean * .5, .04, h * .45), (lean, 0, h * .92)], [.34, .24, .18, .10], 'Bark', bark, 10)
        for b in d['balls'][1:]: p = Vector((b[0], b[1], h + b[2])); m.tube([(lean * .5, .03, h * .52), tuple(p * .55 + Vector((0, 0, h * .32))), tuple(p)], [.12, .08, .04], 'Bark', bark, 6)
        leaves(m, [((b[0] + lean, b[1], h + b[2]), b[3], mixc(d['col'], d['col2'], q.random())) for b in d['balls']], k, .80, 46)
        if name == 'Lime': m.lathe((0, 0, -.1), [(0, 0), (.62, 0), (.68, .5), (.74, .52), (.74, .62), (.6, .62), (.56, .5), (0, .5)], 'Plain', (.86, .80, .70), 18)
    m.build(False)
def far_tree(name, col, pine):
    m = Mesh(name); q = random.Random(3)
    if pine: m.tube([(0, 0, -1), (0, 0, 2)], .3, 'Bark', (.36, .24, .18), 5); [m.lathe((0, 0, 1.2 + 1.7 * j), [(2.4 - .6 * j, 0), (.2, 2.7)], 'CampLeaf', cl(col, .8 + .16 * j), 7) for j in range(3)]
    else: m.tube([(0, 0, -1), (0, 0, 3.4)], .32, 'Bark', (.40, .27, .20), 5); [m.ball((x, y, z), (r, r, r * .84), 'CampLeaf', lambda p, z=z, r=r: cl(col, .62 + .50 * (p[2] - z + r) / (2 * r)), 8) for x, y, z, r in ((0, 0, 4.8, 2.3), (1.5, .3, 4.0, 1.6), (-1.4, -.4, 4.2, 1.7))]
    m.build(False)
def trees():
    for k, n in enumerate(KINDS): tree(n, k + 3)
    far_tree('FarRound', (.20, .44, .12), False); far_tree('FarOlive', (.38, .50, .13), False); far_tree('FarPine', (.07, .28, .17), True); far_tree('FarRust', (.72, .30, .08), False)
    # where they stand
    q = random.Random(77); T = []; far = []
    def put(kind, x, z, s=1., force=False):
        if (force or clear(x, z, .5)) and all(math.hypot(x - t['x'], z - t['z']) > 2.6 for t in T): T.append(dict(k=kind, x=round(x, 2), y=round(H(x, z), 2), z=round(z, 2), s=round(s * q.uniform(.88, 1.14), 3), a=round(q.uniform(0, 360)))); HITS.append(dict(x=round(x, 2), y=round(H(x, z) + 1.2, 2), z=round(z, 2), w=0, d=0, h=3, yaw=0, tilt=0, soft=0, r=.34 * s))
    for x, z in ((-14.5, 9.5), (14.0, 9.0), (-13.8, 15.8), (13.8, 15.6)): put('Cherry', x, z, 1.0)
    for z in np.arange(13, 48, 5.6): put('Camphor' if int(z) % 2 else 'Lime', -32.4, z, .86)
    for k, (x, z, a) in enumerate(along(cm.ROAD, 8.2, 0)):
        for s in S:
            o = cm.RW + 2.5; put(('Camphor', 'Flame', 'Banyan', 'Camphor')[(k + (s > 0)) % 4], x + math.sin(a) * s * o, z - math.cos(a) * s * o, .80)
    for kind, x, z, s in (('Flame', -7.0, 43.6, .8), ('Camphor', -7.6, 27.8, .8), ('Lime', 1.6, 42.4, .8), ('Camphor', 13.2, 20.0, .9), ('Camphor', 27.5, 16.5, 1.1), ('Flame', 30.2, 10.0, 1.0), ('Banyan', 21.0, 16.0, 1.0), ('Cherry', 30.0, 2.0, 1.), ('Camphor', 22.0, 1.4, .9), ('Lime', -20.0, .6, .8), ('Lime', -24.6, .8, .8), ('Lime', -29, .8, .8), ('Pine', 31.0, 48.0, .8), ('Camphor', 13.4, 45.8, .8), ('Pine', 31.0, 66.0, .8), ('Banyan', 14.0, 66.6, .8), ('Flame', 14.0, 71.4, .8), ('Camphor', 30.6, 73.0, .9), ('Cherry', 14.4, 88.6, .9), ('Cherry', 28.6, 88.4, .9), ('Cherry', 28.6, 97.0, .9), ('Banyan', 30.8, 113.5, 1.), ('Pine', 25.4, 116.0, .9), ('Camphor', 17.4, 117.4, .9), ('Pine', 29.0, 126.0, 1.), ('Pine', 27.0, 138.4, 1.), ('Flame', 4.2, 129.8, .8), ('Pine', 4.4, 139.4, .9), ('Pine', -21.6, 139.0, .9), ('Camphor', -20.6, 128.2, .8), ('Flame', -43.6, 126.8, .9), ('Pine', -44.6, 137.0, 1.), ('Pine', -51.6, 134.0, 1.), ('Camphor', -51.0, 124.0, 1.), ('Banyan', -43.4, 114.6, 1.), ('Camphor', -51.8, 114.0, 1.1), ('Flame', -41.2, 109.0, .8), ('Cherry', -28.4, 107.6, .8), ('Cherry', -1.6, 98.8, .8), ('Banyan', -52.6, 88.0, .9), ('Camphor', -36.8 - 1.4, 87.0, .8), ('Camphor', -53.4, 66.4, .8), ('Flame', -41.0, 66.0, .8), ('Lime', -29.6, 64.0, .8), ('Lime', -2.4, 63.4, .8), ('Banyan', -30.2, 74.8, .9), ('Camphor', -24.0, 77.4, .8), ('Lime', -17.6, 78.6, .8), ('Camphor', -9.6, 77.2, .8), ('Banyan', -1.6, 74.0, .9), ('Lime', -28.8, 51.6, .8), ('Lime', -19.6, 51.2, .7), ('Flame', -9.6, 50.8, .7), ('Banyan', -41.4, 41.6, .8), ('Camphor', -53.6, 17.0, 1.), ('Banyan', -53.0, 3.0, 1.), ('Camphor', -48.4, .6, .9), ('Lime', -26.0, 9.8, .8), ('Lime', -21.2, 9.8, .8)): put(kind, x, z, s)
    print('TREES', len(T))
    # woods on the slopes outside
    for k in range(5200):
        x, z = q.uniform(-190, 70), q.uniform(-20, 250); west, north, east = -58.5 - x, z - 144.5, x - 36
        if max(west, north, east) < 0 or (east > 0 and (z < 8 or east > 16)) or (z < 4 and x > -62): continue
        d = max(west, north); keep = 1.0 if d < 26 else .42 if d < 70 else .16
        if q.random() < keep: n = q.random(); far.append(dict(k='FarPine' if n < .30 else 'FarOlive' if n < .46 else 'FarRust' if n < .54 else 'FarRound', x=round(x, 1), y=round(H(x, z) - .4, 1), z=round(z, 1), s=round(q.uniform(.8, 1.35) * (1 if d < 60 else 1.5), 2), a=round(q.uniform(0, 360))))
    print('FAR', len(far)); json.dump(dict(trees=T, woods=far), open('campus/trees.json', 'w')); ship('CampusTrees', dist=1.6)

def beds():
    q = random.Random(19); B = {}
    def cell(x, z, kind): key = (int((x + 70) // 32), int((z + 40) // 36), kind); return B.setdefault(key, Mesh(f'{kind}_{key[0]}_{key[1]}'))
    def blade(x, z, y, h, a, col):
        m = cell(x, z, 'Grass'); c, s = math.cos(a), math.sin(a); w = .045 + h * .05; l = h * q.uniform(.15, .5); m.add([(x - c * w, z - s * w, y), (x + c * w, z + s * w, y), (x - s * l * .4 + c * w * .55, z + c * l * .4 + s * w * .55, y + h * .62), (x - s * l, z + c * l, y + h)], [[0, 1, 2], [0, 2, 3]], [[(0, 0), (0, 0), (.62, h)], [(0, 0), (.62, h), (1, h)]], 'CampGrass', lambda p, y=y, h=h, col=col: cl(col, .55 + .65 * (p[2] - y) / h))
    def tuft(x, z, n, h, col):
        y = H(x, z) - .02
        for k in range(n): a = q.uniform(0, 6.28); r = q.uniform(0, .26); blade(x + math.cos(a) * r, z + math.sin(a) * r, y, h * q.uniform(.6, 1.2), q.uniform(0, 6.28), cl(col, q.uniform(.85, 1.15)))
    def flower(x, z, col, h):
        m = cell(x, z, 'Bloom'); y = H(x, z); dx, dz = q.uniform(-.06, .06), q.uniform(-.06, .06); c = Vector((x + dx, z + dz, y + h)); m.tube([(x, z, y), (x + dx * .4, z + dz * .4, y + h * .55), c], .012, 'CampGrass', (.16, .42, .12), 4, False); tilt = Vector((q.uniform(-.5, .5), -.5 + q.uniform(-.4, .4), 1)).normalized(); u = tilt.orthogonal().normalized(); v = tilt.cross(u); r = h * q.uniform(.20, .28)
        for k in range(5): a = 2 * PI * k / 5; d = u * math.cos(a) + v * math.sin(a); t = u * -math.sin(a) + v * math.cos(a); m.add([c, c + d * r * .62 + t * r * .40 + tilt * r * .16, c + d * r + tilt * r * .06, c + d * r * .62 - t * r * .40 + tilt * r * .16], [[0, 3, 2], [0, 2, 1]], [[(1, h)] * 3] * 2, 'CampPetal', lambda p, c=c, r=r, col=col: cl(col, .72 + .36 * min(1, (p - c).length / r) if hasattr(p, 'length') else 1.0))
        m.ball(c + tilt * r * .10, r * .26, 'CampPetal', (.98, .74, .16), 6)
    def bush(x, z, r, col):
        y = H(x, z); m = cell(x, z, 'Bush'); m.ball((x, z, y + r * .35), (r * .92, r * .92, r * .72), 'CampLeaf', lambda p, y=y, r=r: cl(col, .40 + .34 * min(1, max(0, (p[2] - y) / r))), 10); leaves(m, [((x, z, y + r * .40), r, col)], q.randint(0, 999), .50, 20, core=False)
    def hedge(x0, z0, x1, z1, r=.55, col=(.14, .40, .13), solid=True):
        L = math.hypot(x1 - x0, z1 - z0); n = max(1, int(L / (r * 1.15)))
        for k in range(n + 1): t = k / n; bush(x0 + (x1 - x0) * t + q.uniform(-.05, .05), z0 + (z1 - z0) * t + q.uniform(-.05, .05), r * q.uniform(.92, 1.1), cl(col, q.uniform(.9, 1.15)))
        if solid: y = min(H(x0, z0), H(x1, z1)); HITS.append(dict(x=(x0 + x1) / 2, y=y + .4, z=(z0 + z1) / 2, w=L + r, d=r * 1.5, h=1.6 + abs(H(x0, z0) - H(x1, z1)), yaw=-math.degrees(math.atan2(z1 - z0, x1 - x0)), tilt=0, soft=0, r=0))
    P = ((.94, .30, .40), (.98, .74, .14), (.96, .94, .90), (.62, .34, .86), (.98, .46, .16), (.92, .44, .70))
    def bed(x0, z0, x1, z1, w=1.0, kind=0, dense=9.):
        L = math.hypot(x1 - x0, z1 - z0); nx, nz = -(z1 - z0) / L, (x1 - x0) / L
        for k in range(int(L * w * dense)):
            t, s = q.random(), q.uniform(-.5, .5) * w; x, z = x0 + (x1 - x0) * t + nx * s, z0 + (z1 - z0) * t + nz * s; c = P[(int(t * L / 1.6) + kind) % 6]; flower(x, z, cl(c, q.uniform(.9, 1.1)), q.uniform(.26, .46))
        for k in range(int(L * w * 5)): t, s = q.random(), q.uniform(-.55, .55) * w; tuft(x0 + (x1 - x0) * t + nx * s, z0 + (z1 - z0) * t + nz * s, 5, .30, (.22, .50, .12))
    # grass by the paths and thinner over the lawns
    c = 0
    for k in range(26000):
        x, z = q.uniform(-55, 33), q.uniform(-2, 141)
        if c >= 5200: break
        if not clear(x, z, .05, .22, .16): continue
        near = min(look(ROADD, x, z), look(PATHD, x, z))
        if q.random() > (1. if near < 1.6 else .42 if near < 4 else .22): continue
        col = mixc((.16, .40, .08), (.30, .50, .11), .5 + .5 * math.sin(x * .31) * math.cos(z * .27)); tuft(x, z, 7, q.uniform(.16, .30) if near > 1 else q.uniform(.12, .22), col); c += 1
        if q.random() < .10: flower(x, z, P[int(q.random() * 6)], q.uniform(.20, .32))
    print('TUFTS', c)
    # beds: round the square, along fronts, at the corners of the road
    for a0, a1 in ((.62, 1.02), (2.35, 2.62), (3.55, 3.95), (5.35, 5.75), (-.28, .22), (2.78, 3.0)):
        n = 5; [bed(math.cos(a0 + (a1 - a0) * k / n) * 13.0, 12 + math.sin(a0 + (a1 - a0) * k / n) * 13.0, math.cos(a0 + (a1 - a0) * (k + 1) / n) * 13.0, 12 + math.sin(a0 + (a1 - a0) * (k + 1) / n) * 13.0, 1.1, k) for k in range(n)]
    for i in (1, 2, 3, 5, 6, 7, 8, 9, 10, 11, 12, 13):
        z_ = cm.Z[i]
        for s in S:
            u0, u1 = s * (z_['w'] / 2 - .6), s * (3.6 if i != 13 else 5.8); v = z_['d'] / 2 + .9 + (2.2 if i == 10 else 0)
            if i in (3,): continue
            if abs(u0 - u1) > 1.5: a, b = cm.local(z_, u0, v); c_, d = cm.local(z_, u1, v); bed(a, b, c_, d, .8, i, 7); hedge(*cm.local(z_, u0, v + .75 - 1.4), *cm.local(z_, u1, v + .75 - 1.4), .34, (.16, .44, .14), False) if i not in (10, 13, 12) else None
        for s in S:                                                                            # shrubs by the flanks and the back
            for v in (-.3, .1, .4): x, z = cm.local(z_, s * (z_['w'] / 2 + 1.1), z_['d'] * v); bush(x, z, q.uniform(.5, .8), (.15, .42, .13)) if clear(x, z, .1, .1, .1) or True else None
        for u in np.linspace(-.4, .4, 4): x, z = cm.local(z_, u * z_['w'], -z_['d'] / 2 - 1.1); bush(x, z, q.uniform(.5, .85), (.13, .38, .13))
    for x0, z0, x1, z1 in ((-31.4, 11.4, -31.4, 47.6), (-54.4, 6, -54.4, 24), (-54.6, 88, -54.6, 92), (-9.6, 47.8, -8.4, 48.6)): hedge(x0, z0, x1, z1, .6)
    for x0, z0, x1, z1, k in ((9.6, 31.5, 11.6, 38, 1), (11.4, 61, 12, 70, 2), (12.4, 84, 11.6, 92, 3), (-9.0, 116.6, -18, 118, 4), (-30.8, 88, -30.8, 98, 5), (-31.6, 66, -31.4, 76, 0), (-41.0, 34, -40.0, 45, 2), (-2.0, 85.6, -1.4, 95, 3)): bed(x0, z0, x1, z1, 1.0, k, 6)
    for m in B.values(): o = m.build(m.name.startswith('Bush') and False); o['flat'] = 1
    ship('CampusBeds')
if __name__ == '__main__': random.seed(9); globals()[sys.argv[sys.argv.index('--') + 1]]()
