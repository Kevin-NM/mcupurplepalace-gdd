# Ground, roads, street furniture, the lawns between the buildings, the town in front of the gate and everything on the horizon.
# blender -b -P campus_land.py -- land|yard|far       writes CampusLand.fbx, CampusYard.fbx, CampusFar.fbx
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campus_zones import *
rnd = random.Random(12)
_X = np.arange(-60, 40.01, .25); _Z = np.arange(-20, 146.01, .25); _GX, _GZ = np.meshgrid(_X, _Z); ROADD, PATHD, HEIGHT = cm.d_road(_GX, _GZ), cm.d_path(_GX, _GZ), cm.height(_GX, _GZ)
def look(G, x, z): i, j = min(max((x + 60) * 4, 0), G.shape[1] - 1.001), min(max((z + 20) * 4, 0), G.shape[0] - 1.001); a, b = int(i), int(j); i -= a; j -= b; return float((G[b, a] * (1 - i) + G[b, a + 1] * i) * (1 - j) + (G[b + 1, a] * (1 - i) + G[b + 1, a + 1] * i) * j)
def H(x, z): return look(HEIGHT, x, z) if -60 < x < 40 and -20 < z < 146 else cm.H(x, z)
def clear(x, z, r=.6, road=.4, path=.3):
    """is this a free spot for a tree or a lamp?"""
    if look(ROADD, x, z) < r + road or look(PATHD, x, z) < r + path or abs(z + 21) < cm.SW + r: return False
    X, Zz = np.array([x]), np.array([z])
    if any(cm.rect(q, X, Zz)[0] < r + .8 for q in cm.Z.values() if q['id'] not in (15, 17)): return False
    return not any(a - r < x < c + r and b - r < z < d + r for a, b, c, d in cm.RECTS)
def along(P, step, off):
    """points beside a polyline: position, heading"""
    out = []; left = step * .5
    for a, b in zip(P, P[1:]):
        L = np.linalg.norm(b - a); t = left
        if L < 1e-6: continue
        while t < L: p = a + (b - a) * t / L; d = (b - a) / L; out.append((p[0] + d[1] * off, p[1] - d[0] * off, math.atan2(d[1], d[0]))); t += step
        left = t - L
    return out

def land():
    xs = np.arange(cm.NX) + cm.X0; zs = np.arange(cm.NZ) + cm.Z0; far = np.cumsum(1.35 ** np.arange(1, 16) * .8)
    X = np.concatenate([(xs[0] - far)[::-1], xs, xs[-1] + far]); Zz = np.concatenate([(zs[0] - far)[::-1], zs, zs[-1] + far]); GX, GZ = np.meshgrid(X, Zz); h = cm.height(GX, GZ); nx, nz = len(X), len(Zz)
    m = Mesh('Ground'); V = [(float(x), float(z), float(y)) for x, z, y in zip(GX.ravel(), GZ.ravel(), h.ravel())]; F = []
    for j in range(nz - 1):
        for i in range(nx - 1): a = j * nx + i; F += [[a, a + 1, a + nx + 1], [a, a + nx + 1, a + nx]]
    m.add(V, F, [[(0, 0)] * 3] * len(F), 'CampGround', (1, 1, 1)); o = m.build(); o.modifiers.clear()
    # what stands on it, for the contact shadows
    for i in range(1, 18):
        with bpy.data.libraries.load(os.path.abspath(f'CampusZ{i:02d}.blend')) as (a, b): b.objects = [n for n in a.objects if n in (f'Z{i:02d}', f'Z{i:02d}_Truck', f'Z{i:02d}_Shelter', f'Z{i:02d}_Wall', f'Z{i:02d}_Booth', f'Z{i:02d}_Book', f'Z{i:02d}_Tree', f'Z{i:02d}_Pavilion')]
        for o in b.objects: sc.collection.objects.link(o); o['ghost'] = 1
    # the mosaic of the round square
    p = Mesh('Plaza'); n = 64; R = 11.3; ring = [(math.cos(2 * PI * k / n), math.sin(2 * PI * k / n)) for k in range(n)]; uv = lambda x, y: (.5 + x / 28, .5 + y / 28)
    rs = [0, 2.5, 5, 7.5, 9.5, R]; V = [(x * r, 12 + y * r, .035) for r in rs[1:] for x, y in ring] + [(0, 12, .035)]; F = [[len(V) - 1, k, (k + 1) % n] for k in range(n)] + [[j * n + k, (j + 1) * n + k, (j + 1) * n + (k + 1) % n, j * n + (k + 1) % n] for j in range(len(rs) - 2) for k in range(n)]
    p.add(V, F, [[uv(V[q][0], V[q][1] - 12) for q in f] for f in F], 'GatePlaza', (1.35, 1.25, 1.2)); p.build()
    c = Mesh('Curbs')
    for s in S:
        for x, z, a in along(cm.ROAD, .98, s * (cm.RW + .12)):
            A, B_ = np.array([x]), np.array([z])
            if np.hypot(x, z - 12) < 11.3 or cm.d_path(A, B_)[0] < .05: continue
            c.box((x, z, H(x, z) + .035), (.95, .24, .16), 'Slab', cl((.80, .74, .66), rnd.uniform(.92, 1.05)), .03, rot=(0, -math.atan(H(x + math.cos(a) * .5, z + math.sin(a) * .5) - H(x - math.cos(a) * .5, z - math.sin(a) * .5)), a))
    for k in range(72):
        a = 2 * PI * k / 72; x, z = math.cos(a) * 11.45, 12 + math.sin(a) * 11.45
        if cm.d_path(np.array([x]), np.array([z]))[0] < .2 or cm.seg(cm.ROAD, np.array([x]), np.array([z]))[0] < cm.RW: continue
        c.box((x, z, .05), (.96, .28, .20), 'Slab', cl((.80, .74, .66), rnd.uniform(.92, 1.05)), .03, rot=(0, 0, a + PI / 2))
    for z in (-16.3, -25.7): [c.box((x, z, .03), (1.96, .30, .20), 'Slab', cl((.72, .70, .68), rnd.uniform(.92, 1.05)), .03) for x in np.arange(-66, 66, 2.) if not (abs(x) < 4.4 or abs(x + 37) < 3)]
    # paint on the asphalt
    def dab(x, z, w, d, a, col=WHITE):
        c.go((x, z, 0), a); k = [(-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (-w / 2, d / 2)]; q = [c.map((u, v, 0)) for u, v in k]; c.back(); c.add([(p.x, p.y, H(p.x, p.y) + .03) for p in q], [[0, 1, 2, 3]], [[(0, 0), (.2, 0), (.2, .2), (0, .2)]], 'Paint', col)
    for x, z, a in along(cm.ROAD, 3.0, 0):
        if np.hypot(x, z - 12) > 12.6 and not any(abs(z - q) < 3.4 for q in (56, 83)): dab(x, z, 1.35, .13, a, (.98, .80, .34))
    for x0, z0 in ((7.6, 56), (-34.9, 56), (7.6, 83), (-34.4, 83)): [dab(x0, z0 - 1.8 + .72 * k, 5.0, .38, 0) for k in range(6)]
    for x in np.arange(-64, 64, 4.): dab(x, -21, 2.0, .14, 0, (.98, .80, .34)) if abs(x) > 4 else None
    for k in range(9): dab(-3.4 + .85 * k, -21, .5, 7.6, 0)
    c.build(); ship('CampusLand', dist=3.2)

def bench(m, x, z, a, col=(.70, .30, .16)):
    """sits looking along -y of its frame"""
    m.go((x, z, H(x, z)), a); [m.box((0, -.18 + .17 * k, .46), (1.9, .14, .06), 'Wood', col, .02) for k in range(3)]; [m.box((0, .27 + .03 * k, .70 + .19 * k), (1.9, .05, .14), 'Wood', col, .02, rot=(-.16, 0, 0)) for k in range(2)]; [m.tube([(q * .8, -.22, 0), (q * .8, -.2, .44), (q * .8, .22, .44), (q * .8, .34, 1.0)], .035, 'Steel', INK, 6) or m.tube([(q * .8, .22, .44), (q * .8, .26, 0)], .035, 'Steel', INK, 6) for q in S]; m.hit((0, .05, 0), 1.9, .6, .95); m.back()
def lamp(m, x, z, a):
    """a street lamp whose lantern hangs over the road"""
    if any(math.hypot(x - u, z - v) < .6 for u, v in ((-41.25, 20.41), (-29.92, 100.52))): return        # the moving van and a bench stand here
    y = H(x, z); m.go((x, z, y), a); m.lathe((0, 0, -.2), [(0, 0), (.24, 0), (.24, .5), (.12, .64), (.075, .9), (.06, 3.9), (0, 3.9)], 'Steel', (.06, .16, .18), 10); m.tube([(0, 0, 3.6), (0, -.12, 4.0), (0, -.55, 4.15), (0, -.85, 3.98)], .045, 'Steel', (.06, .16, .18), 7); m.tube([(0, 0, 3.2), (0, -.32, 3.72), (0, -.5, 4.05)], .025, 'Steel', (.06, .16, .18), 5)
    m.lathe((0, -.85, 3.28), [(0, 0), (.13, 0), (.22, .10), (.24, .46), (0, .46)], 'CampLamp', (1, .78, .42), 10); m.lathe((0, -.85, 3.72), [(0, 0), (.34, 0), (.30, .08), (.08, .26), (0, .28)], 'Steel', (.06, .16, .18), 10); m.post((0, 0, 0), .22, 3.5); m.back()
def guide(m, name, x, z, a, w=2.5):
    m.go((x, z, H(x, z)), a); m.tube([(-w * .36, .06, -.2), (-w * .36, .06, 2.9)], .06, 'Wood', (.40, .24, .14), 8); m.tube([(w * .36, .06, -.2), (w * .36, .06, 2.9)], .06, 'Wood', (.40, .24, .14), 8); m.sign(name, (0, -.04, 2.25), w, back=(.40, .24, .14), t=.08); m.box((0, .06, 2.98), (w + .3, .3, .10), 'RoofTile', (.12, .34, .32), .03); m.hit((0, .06, 0), w * .8, .2, 3); m.back()
def fence(m, P, h=1.1, col=(.92, .90, .84), solid=3.0, posts=2.2, hedge=None, rails=2):
    for a, b in zip(P, P[1:]):
        a, b = Vector((*a, 0)), Vector((*b, 0)); L = (b - a).length; n = max(1, round(L / posts)); yaw = math.atan2(b.y - a.y, b.x - a.x)
        for k in range(n + 1): p = a + (b - a) * k / n; z = H(p.x, p.y); m.box((p.x, p.y, z + h / 2 - .1), (.18, .18, h + .2), 'Wood', col, .03, rot=(0, 0, yaw)); m.ball((p.x, p.y, z + h + .06), .11, 'Wood', col, 8)
        for k in range(n):
            p, q = a + (b - a) * k / n, a + (b - a) * (k + 1) / n; zp, zq = H(p.x, p.y), H(q.x, q.y); [m.tube([(p.x, p.y, zp + h * t), (q.x, q.y, zq + h * t)], .05, 'Wood', col, 6) for t in np.linspace(.88, .40, rails)]
        for k in range(max(1, int(L / 6))): t0, t1 = k / max(1, int(L / 6)), (k + 1) / max(1, int(L / 6)); p, q = a + (b - a) * t0, a + (b - a) * t1; c = (p + q) / 2; z = min(H(p.x, p.y), H(q.x, q.y), H(c.x, c.y)); m.hit((c.x, c.y, z - 1), (q - p).length + .1, .25, solid + 1 + abs(H(p.x, p.y) - H(q.x, q.y)), yaw)

def yard():
    m = Mesh('Yard'); g = Mesh('Lawns'); n_ = 0
    # lamps on alternate sides of the road, benches between them
    for k, (x, z, a) in enumerate(along(cm.ROAD, 11.5, 0)):
        s = S[k % 2]; o = cm.RW + .75; px, pz = x + math.sin(a) * s * o, z - math.cos(a) * s * o
        if clear(px, pz, .15, .2, .2): lamp(m, px, pz, a + (PI if s > 0 else 0)); n_ += 1
        o = cm.RW + 1.35; px, pz = x - math.sin(a) * s * o, z + math.cos(a) * s * o
        if clear(px, pz, .7, .1, .2) and k % 2: bench(m, px, pz, a + (0 if s > 0 else PI))
    for k in range(8):                                                                          # lights and seats round the square
        a = PI / 8 + k * PI / 4; x, z = math.cos(a) * 12.4, 12 + math.sin(a) * 12.4
        if clear(x, z, .2, .1, .3): lamp(m, x, z, a - PI / 2)
        a += PI / 8 * .9; x, z = math.cos(a) * 12.6, 12 + math.sin(a) * 12.6
        if clear(x, z, .7, .1, .3): bench(m, x, z, a - PI / 2)
    print('lamps', n_)
    for nme, x, z, a in (('g1', 5.8, 24.2, .1), ('g2', -10.8, 3.3, -.9), ('g3', 11.6, 51.2, .1), ('g4', 12.4, 74.4, .12), ('g5', 5.2, 112.6, .5), ('g6', -36.6, 113.0, PI + .3), ('g7', -31.0, 61.6, PI), ('g8', -33.2, 12.6, PI)): guide(m, nme, x, z, a)
    # walls of the school along the street, hedge on top of a brick base
    def wall(x0, x1, z):
        m.box(((x0 + x1) / 2, z, .55), (x1 - x0, .5, 1.3), 'Brick', BRK, .04); m.box(((x0 + x1) / 2, z, 1.25), (x1 - x0 + .1, .66, .14), 'Plain', (.80, .74, .62), .04); n = max(1, int((x1 - x0) / 2.4))
        for k in range(n + 1): x = x0 + (x1 - x0) * k / n; m.box((x, z, .95), (.6, .7, 1.9), 'Brick', cl(BRK, 1.12), .04); m.box((x, z, 1.96), (.76, .84, .14), 'Plain', (.80, .74, .62), .04)
        for k in range(n): x = x0 + (x1 - x0) * (k + .5) / n; [m.tube([(x + q * .32, z, 1.3), (x + q * .32, z, 2.15)], .03, 'Steel', (.10, .22, .24), 6) for q in range(-3, 4)]; m.tube([(x - 1.1, z, 2.1), (x + 1.1, z, 2.1)], .035, 'Steel', (.10, .22, .24), 6)
        m.hit(((x0 + x1) / 2, z, -1), x1 - x0, .6, 6)
    wall(-30.0, -14.2, -2.6); wall(11.8, 33.4, -2.6); wall(-56.2, -43.0, -4.8)
    m.hit((-33.0 + .8, -4.4, -1), 5.2, .6, 6)
    # edge of the walk: the kerb of the street, planted ends, a rail with a view in the east, a hedge against the wood
    for x in np.arange(-44, 33, 2.4):
        if abs(x) < 3 or abs(x + 37) < 2: continue
        m.lathe((x, -15.6, 0), [(0, 0), (.17, 0), (.17, .72), (.21, .75), (.21, .84), (.12, .95), (0, .98)], 'Plain', (.90, .86, .76), 12); m.lathe((x, -15.6, .55), [(.175, 0), (.18, .01), (.18, .12), (.175, .13)], 'Plain', REDP, 12)
        m.tube([(x + 2.4 * t, -15.6, .82 - .55 * t * (1 - t) * 1.6) for t in np.linspace(0, 1, 7)], .03, 'Brass', GOLD, 5) if abs(x + 2.4) > 3 and abs(x + 39.4) > 2 and x < 30 else None
    m.hit((-5.5, -15.9, -1), 82, .4, 6)
    for s, x in ((-1, -46.2), (1, 33.6)): m.box((x, -10, .4), (1.4, 11.6, .9), 'Brick', BRK, .05); m.box((x, -10, .9), (1.6, 11.8, .14), 'Plain', (.80, .74, .62), .04); m.hit((x, -9.4, -1), 1.5, 14.5, 6)
    fence(m, [(33.2, -2.4), (33.2, 141.0)], 1.15, (.94, .90, .82), 5, 2.6); fence(m, [(-55.6, -4.8), (-55.6, 141.0)], 1.2, (.46, .30, .20), 5, 3.0); fence(m, [(-55.6, 141.6), (33.2, 141.6)], 1.2, (.46, .30, .20), 5, 3.0)
    for x, z in ((32.0, 42.5), (32.0, 69.0), (32.0, 92.5), (31.4, 121.0)):                      # coin telescopes
        m.go((x, z, H(x, z)), PI / 2); m.lathe((0, 0, -.1), [(0, 0), (.30, 0), (.26, .10), (.08, .2), (.07, 1.15), (.14, 1.25), (0, 1.3)], 'Shiny', (.16, .44, .62), 12); m.tube([(0, .38, 1.30), (0, -.40, 1.48)], [.13, .19], 'Shiny', (.90, .92, .94), 14); m.tube([(0, -.40, 1.48), (0, -.50, 1.50)], .21, 'Brass', GOLD, 14); m.post((0, 0, 0), .3, 1.4); m.back()
    # boardwalk up the bank
    bw = cm.PATHS[4][0]
    for k, (x, z, a) in enumerate(along(bw, .31, 0)): sl = H(x + math.cos(a) * .4, z + math.sin(a) * .4) - H(x - math.cos(a) * .4, z - math.sin(a) * .4); m.box((x, z, H(x, z) + .05), (.27, 3.2, .09), 'Wood', cl((.70, .44, .24), rnd.uniform(.85, 1.12)), .015, rot=(0, -math.atan(sl / .8), a))
    for s in S:
        P = [(x, z) for x, z, a in along(bw, 2.0, s * 1.72)]
        for (x, z), nx in zip(P, P[1:] + [None]):
            y = H(x, z); m.tube([(x, z, y - .2), (x, z, y + .95)], .06, 'Wood', (.52, .32, .18), 7); m.ball((x, z, y + 1.02), .10, 'CampLamp', (1, .78, .44), 8); m.post((x, z, y), .1, 1)
            if nx: y1 = H(*nx); m.tube([(x + (nx[0] - x) * t, z + (nx[1] - z) * t, y + (y1 - y) * t + .82 - .5 * t * (1 - t)) for t in np.linspace(0, 1, 6)], .025, 'Cloth', (.94, .88, .72), 5)
    # half court: painted ground, two hoops, a bench of tyres
    x0, z0, x1, z1 = cm.RECTS[0]; cx, cz = (x0 + x1) / 2, (z0 + z1) / 2; e = .06; ys = lambda x, z: H(x, z) + e; n = 14; k_ = 11
    def sheet(ax, az, bx, bz, mat, col, up=0, nx=4, nz=4): g.grid((ax, az, 0), (bx - ax, 0, 0), (0, bz - az, 0), nx, nz, mat, col, ((bx - ax) / 4, (bz - az) / 4), fn=lambda p, a, b: (p[0], p[1], H(p[0], p[1]) + e + up))
    sheet(x0, z0, x1, z1, 'Paint', (.05, .22, .30), 0, n, k_); sheet(cx - 2.2, z0 + .4, cx + 2.2, z0 + 3.6, 'Paint', (.62, .17, .05), .02, 5, 6); sheet(cx - 2.2, z1 - 3.6, cx + 2.2, z1 - .4, 'Paint', (.62, .17, .05), .02, 5, 6)
    def line(ax, az, bx, bz, t=.05): sheet(min(ax, bx) - t, min(az, bz) - t, max(ax, bx) + t, max(az, bz) + t, 'Paint', WHITE, .035, max(1, int(abs(ax - bx))), max(1, int(abs(az - bz))))
    line(x0 + .4, z0 + .4, x1 - .4, z0 + .4); line(x0 + .4, z1 - .4, x1 - .4, z1 - .4); line(x0 + .4, z0 + .4, x0 + .4, z1 - .4); line(x1 - .4, z0 + .4, x1 - .4, z1 - .4); line(x0 + .4, cz, x1 - .4, cz)
    for s in S:
        z = cz + s * (z1 - z0) / 2 - s * .1; y = H(cx, z); m.go((cx, z, y), 0 if s > 0 else PI); m.lathe((0, .5, -.2), [(0, 0), (.2, 0), (.2, .5), (.11, .6), (.09, 3.6), (0, 3.6)], 'Steel', NAVY, 10); m.tube([(0, .5, 3.4), (0, -.3, 3.6)], .07, 'Steel', NAVY, 6); m.box((0, -.34, 3.7), (1.9, .08, 1.25), 'Plain', WHITE, .04); m.box((0, -.39, 3.5), (.66, .03, .5), 'Plain', REDP, .01); m.box((0, -.40, 3.5), (.54, .03, .38), 'Plain', WHITE, .01); m.tube([(.29 * math.cos(t), -.70 + .29 * math.sin(t), 3.22) for t in np.linspace(0, 2 * PI, 20)], .03, 'Shiny', (.94, .30, .10), 6, False); m.post((0, .5, 0), .25, 3); m.back()
    # A picnic on the lawn beside the boardwalk
    for x, z, a, c in ((-8.6, 33.5, .3, REDP), (-8.2, 39.6, -.4, (.16, .42, .70)), (1.0, 37.0, .7, YEL)):
        y = H(x, z); m.go((x, z, y + .05), a); m.grid((-1.2, -.9, 0), (2.4, 0, 0), (0, 1.8, 0), 4, 4, 'Sheet', cl(c, 1.5), (2, 1.5), fn=lambda p, u, v: (p[0], p[1], .04 * math.sin(u * 7) * math.sin(v * 6))); m.box((.5, .3, .22), (.62, .42, .36), 'Wood', (.70, .46, .24), .05); m.tube([(.5 + .28 * math.cos(t), .3, .40 + .28 * math.sin(t)) for t in np.linspace(0, PI, 10)], .03, 'Wood', (.60, .36, .18), 6); m.ball((-.4, -.2, .16), .15, 'Shiny', (.2, .62, .16), 12); m.lathe((-.1, .3, .03), [(0, 0), (.22, 0), (.26, .03), (0, .02)], 'Shiny', WHITE, 16); m.back()
    # B kitchen garden between the court house and the workshop
    q = random.Random(4)
    for k in range(6):
        x, z = 15.0 + 4.6 * (k % 3), 39.4 + 3.6 * (k // 3); y = H(x, z); [m.box((x, z + s * .8, y + .22), (3.3, .12, .5), 'Wood', (.56, .34, .18), .02) for s in S]; [m.box((x + s * 1.62, z, y + .22), (.12, 1.6, .5), 'Wood', (.56, .34, .18), .02) for s in S]; m.box((x, z, y + .30), (3.1, 1.5, .2), 'Plain', (.22, .12, .07), .03); m.hit((x, z, y), 3.4, 1.8, .9)
        for j in range(8):
            px, pz = x - 1.25 + .36 * j, z + q.uniform(-.4, .4); t = k % 3
            if t == 0: [m.ball((px, pz + r, y + .52), (.17, .17, .13), 'CampLeaf', (.26, .56, .16), 8) for r in (-.35, .3)]
            elif t == 1: m.tube([(px, pz, y + .4), (px, pz, y + 1.3)], .02, 'Wood', WOODY, 4); [m.ball((px + q.uniform(-.1, .1), pz + q.uniform(-.1, .1), y + q.uniform(.6, 1.2)), .08, 'Shiny', (.90, .10, .06), 8) for r in range(3)]; m.ball((px, pz, y + .95), (.16, .16, .30), 'CampLeaf', (.22, .50, .14), 8)
            else: m.ball((px, pz, y + .5), (.20, .20, .16), 'Shiny', (.94, .46, .06), 10); m.tube([(px, pz, y + .62), (px + .05, pz, y + .74)], .02, 'Plain', LEAFC, 4)
    m.go((29.0, 41.2, H(29, 41.2)), .1); [m.tube([(x, y, 0), (x, y, 1.7)], .05, 'Wood', WOODY, 6) for x in (-1.4, 1.4) for y in (-1, 1)]; [m.quad((-1.6, s * 1.2, 1.5), (1.6, s * 1.2, 1.5), (1.6, 0, 2.4), (-1.6, 0, 2.4), 'RoofTile', (.20, .46, .42), ((0, 0), (1, 0), (1, 1), (0, 1))) for s in S]; m.box((0, 0, .5), (2.2, 1.2, .9), 'Wood', (.66, .42, .24), .05); m.hit((0, 0, 0), 3.2, 2.4, 2.4); m.back()
    # C playground: two swings and a slide
    x, z = 20.0, 68.6; y = H(x, z); m.go((x, z, y))
    for q_ in (-2.6, 2.6): [m.tube([(q_ - .0, s * 1.0, 0), (q_, 0, 3.0)], .08, 'Shiny', YEL, 8) for s in S]; [m.post((q_, s * .9, 0), .14, 1.5) for s in S]
    m.tube([(-2.8, 0, 3.0), (2.8, 0, 3.0)], .09, 'Shiny', REDP, 8); m.back(); m.go((27.0, 68.4, H(27, 68.4)), .2); [m.tube([(s * .5, 1.4, 0), (s * .5, 1.4, 2.6)], .06, 'Shiny', SKYC, 7) for s in S]; [m.box((0, 1.55 + .16 * (4 - k), .35 * (k + 1)), (1.0, .2, .06), 'Shiny', YEL, .02) for k in range(5)]; m.box((0, 1.05, 1.95), (1.1, .9, .1), 'Shiny', YEL, .03); P = [(0, .6, 1.95), (0, -.4, 1.25), (0, -1.4, .55), (0, -2.2, .28), (0, -2.8, .24)]; [m.tube([(s * .46, a, b + .14) for _, a, b in P], .06, 'Shiny', REDP, 7) for s in S]; [m.quad((-.45, P[k + 1][1], P[k + 1][2]), (.45, P[k + 1][1], P[k + 1][2]), (.45, P[k][1], P[k][2]), (-.45, P[k][1], P[k][2]), 'Shiny', (.96, .46, .30)) for k in range(4)]; m.hit((0, .3, 0), 1.2, 4.6, 2.2); m.back()
    # D a chess board for giants
    cx, cz = 21.0, 92.6; [sheet(cx - 4 + a, cz - 4 + b, cx - 3 + a, cz - 3 + b, 'Marble' if False else 'Paint', (.92, .88, .78) if (a + b) % 2 else (.16, .20, .30), .02, 1, 1) for a in range(8) for b in range(8)]
    def piece(a, b, t, col):
        x, z = cx - 3.5 + a, cz - 3.5 + b; y = H(x, z) + .08; base = [(0, 0), (.34, 0), (.36, .08), (.26, .16), (.18, .30)]; top = {'p': [(.12, .62), (.22, .68), (.12, .74), (.20, .90), (.12, 1.04), (0, 1.08)], 'r': [(.15, .9), (.27, .96), (.27, 1.26), (0, 1.26)], 'b': [(.12, .95), (.22, 1.0), (.12, 1.06), (.21, 1.28), (.10, 1.52), (0, 1.62)], 'k': [(.14, 1.15), (.26, 1.22), (.14, 1.28), (.24, 1.62), (.12, 1.70), (.06, 1.95), (0, 1.97)]}[t]; m.lathe((x, z, y), base + top, 'Shiny', col, 16); m.post((x, z, y), .33, 1.6)
        if t == 'r': [m.box((x + math.cos(q) * .2, z + math.sin(q) * .2, y + 1.32), (.14, .14, .14), 'Shiny', col, .02, rot=(0, 0, q)) for q in np.arange(4) * PI / 2]
    for a, b, t in ((0, 0, 'r'), (2, 0, 'b'), (4, 0, 'k'), (1, 1, 'p'), (3, 2, 'p'), (4, 3, 'p'), (7, 0, 'r')): piece(a, b, t, (.92, .88, .80))
    for a, b, t in ((0, 7, 'r'), (5, 7, 'b'), (4, 7, 'k'), (2, 6, 'p'), (4, 4, 'p'), (6, 6, 'p')): piece(a, b, t, (.14, .16, .26))
    # E washing day between the two dormitories
    for k in range(3):
        x0_, z_ = -53.0, 42.0 + 1.9 * k; ya = H(x0_, z_); [m.tube([(x0_ + 6.2 * t, z_, ya), (x0_ + 6.2 * t, z_, ya + 2.3)], .05, 'Steel', STEELC, 6) or m.post((x0_ + 6.2 * t, z_, ya), .1, 2) for t in (0, 1, 2)]; m.tube([(x0_, z_, ya + 2.2), (x0_ + 12.4, z_, ya + 2.2)], .02, 'Plain', INK, 4); x = x0_ + .5; q = random.Random(k)
        while x < x0_ + 11.4: w_ = q.uniform(.9, 1.7); c = q.choice((WHITE, SKYC, PINKC, YEL, (.62, .78, .52), WHITE)); h_ = q.uniform(1.1, 1.6); m.grid((x, z_, ya + 2.2 - h_), (w_, 0, 0), (0, 0, h_), 5, 4, 'Sheet' if q.random() < .4 else 'Cloth', cl(c, 1.1), fn=lambda p, u, v, s=x: (p[0], p[1] + .16 * math.sin(u * 7 + s) * (1 - v), p[2])); x += w_ + .35
    # F crayons and a paper boat by the design school
    for x, z, h_, c in ((-40.6, 88.6, 2.2, REDP), (-41.8, 89.2, 1.7, SKYC), (-43.2, 88.4, 2.6, YEL), (-44.6, 89.4, 1.4, (.2, .6, .3)), (-39.8, 90.0, 1.3, PINKC)): pencil(m, x, z, H(x, z) - .1, h_, .30, c); m.post((x, z, H(x, z)), .4, 1.6)
    # G reading lawn: open-book benches
    for x, z, a in ((-27.6, 104.2, .4), (-30.0, 100.4, 1.2), (.2, 106.6, -.7)): m.go((x, z, H(x, z)), a); [m.box((s * .62, 0, .42), (1.26, .9, .12), 'Paper', (.96, .92, .80), .03, rot=(0, s * -.16, 0)) or m.box((s * .62, 0, .34), (1.34, .98, .08), 'Cloth', (.50, .13, .14), .02, rot=(0, s * -.16, 0)) or m.box((s * .7, 0, .14), (.3, .7, .36), 'Slab', STONE, .03) for s in S]; m.hit((0, 0, 0), 2.4, 1.0, .7); m.back()
    # H launching strip for paper planes on the lawn east of the square
    for k in range(5): x, z = 17.5 + 2.8 * k, 7.5; sheet(x - .1, z - 3.2, x + .1, z + 3.2, 'Paint', WHITE, .02, 1, 6)
    m.go((14.8, 4.2, 0), -.5); m.box((0, 0, .75), (1.9, .8, .08), 'Wood', (.72, .46, .26), .02); [m.tube([(a * .8, b * .3, 0), (a * .8, b * .3, .72)], .04, 'Wood', WOODY, 6) for a in S for b in S]; m.sign('p2', (0, .3, 1.7), .8, back=WOODY); m.tube([(0, .36, .7), (0, .36, 1.3)], .04, 'Wood', WOODY, 6); [m.add([(-.6 + .4 * k, -.25, .82), (-.72 + .4 * k, .15, .86), (-.48 + .4 * k, .15, .86)], [[0, 2, 1], [0, 1, 2]], [[(.1, .1)] * 3] * 2, 'Paper', (WHITE, YEL, PINKC, SKYC)[k]) for k in range(4)]; m.hit((0, 0, 0), 2.0, .9, 1.4); m.back()
    # posters, bins, drink machine
    for nme, x, z, a in (('p5', -13.3, 19.6, 1.2), ('p1', 12.6, 19.4, -1.1), ('p6', -36.6 + 10.6, 114.6, 2.4), ('p3', -40.9, 47.4, PI / 2)): m.go((x, z, H(x, z)), a); m.sign(nme, (0, -.05, 1.5), 1.0, back=WOODY); m.box((0, .06, .5), (.12, .1, 1.1), 'Wood', WOODY, .02); m.hit((0, 0, 0), 1.0, .3, 2.2); m.back()
    for x, z in ((12.1, 22.6), (-31.2, 58.2), (11.2, 86.6), (-37.8, 80.0), (3.4, 117.4)): [m.lathe((x + .55 * k, z, H(x, z)), [(0, 0), (.22, 0), (.26, .75), (.28, .78), (.18, .92), (0, .95)], 'Shiny', c, 14) for k, c in enumerate(((.16, .52, .30), (.18, .40, .72)))]; m.hit((x + .27, z, H(x, z)), 1.1, .55, 1.0)
    m.build(); o = g.build(); ship('CampusYard', dist=2.0)

def far():
    # ---- shops across the street: a front row worth looking at, then plainer blocks, then a skyline
    m = Mesh('Town'); q = random.Random(21); x = -76.; k = 0; pal = ((.96, .72, .46), (.56, .78, .80), (.94, .86, .66), (.90, .56, .52), (.70, .80, .58), (.80, .70, .90), (.98, .80, .52))
    while x < 72:
        w = q.uniform(6.4, 9.6); fl = q.choice((2, 3, 3, 4)); c = pal[k % 7]; h = fl * 3.2 + .8; m.go((x + w / 2, -29.6 - 4, 0), PI); m.wall(-w / 2, w / 2, -4, 4, -1, h, 'Plaster', c, .06)
        t = k % 9; U = lambda x0, y0, x1, y1: ((x0, 1 - y1), (x1, 1 - y1), (x1, 1 - y0), (x0, 1 - y0)); uv = U(.004, .245, .148, .40) if t % 3 == 0 else U(.154, .245, .315, .40) if t % 3 == 1 else U(.32, .245, .48, .40)
        m.quad((-w * .46, -4.06, .05), (w * .46, -4.06, .05), (w * .46, -4.06, 3.3), (-w * .46, -4.06, 3.3), 'FoldPrint', (1, 1, 1), uv); m.go((0, -4, 0)); m.awning(0, 3.7, w * .94, 1.3, .4, (REDP, TEALC, YEL, SKYC)[k % 4], WHITE)
        for f in range(1, fl): [m.window(-w / 2 + w * (j + .5) / 3, f * 3.2 + 1.9, w * .22, 1.6, WHITE, None, (1, 0)) for j in range(3)]
        m.back(); m.box((0, 0, h + .1), (w + .3, 8.3, .3), 'Plain', cl(c, .7), .05); m.tank(q.uniform(-2, 2), 1, h + .2, .8, 1.4) if k % 2 else m.box((1, 1, h + 1), (2.4, 2.4, 1.8), 'Plaster', cl(c, .9), .05); m.back(); x += w + .25; k += 1
    for r, (z, n, hh) in enumerate(((-48, 20, 15), (-66, 22, 22), (-90, 26, 30))):
        for j in range(n):
            x = -120 + 240 * (j + q.uniform(.1, .9)) / n; w, d, h = q.uniform(7, 12), q.uniform(7, 11), hh * q.uniform(.55, 1.15); c = mixc(pal[(j + r) % 7], (.62, .70, .82), .28 + .2 * r); y = float(cm.H(x, z)) - 4; m.wall(x - w / 2, x + w / 2, z - d / 2, z + d / 2, y, h, 'Plaster', c, .05); nf = int(h / 3.2)
            for f in range(1, nf): m.quad((x + w * .42, z + d / 2 + .04, f * 3.2 + .7), (x - w * .42, z + d / 2 + .04, f * 3.2 + .7), (x - w * .42, z + d / 2 + .04, f * 3.2 + 2.1), (x + w * .42, z + d / 2 + .04, f * 3.2 + 2.1), 'CampTown', (.20, .34, .46), ((0, 0), (5, 0), (5, 1), (0, 1)))
            m.box((x, z, h + .2), (w + .4, d + .4, .4), 'Plain', cl(c, .75), .05)
    m.build(False)
    # ---- ridges
    for i, (r, h, base, c, seed) in enumerate(((205, 30, -26, (.15, .33, .24), 1.0), (270, 52, -26, (.22, .40, .40), 2.3), (340, 84, -26, (.36, .52, .62), 4.1))):
        g = Mesh(f'Ridge{i}'); n = 150; F = []; V = []
        for k in range(n + 1):
            a = 2 * PI * k / n; dx, dz = math.sin(a), math.cos(a); south = max(0, -dz); west = max(0, -dx); f = .52 + .26 * math.sin(a * 5 + seed) + .16 * math.sin(a * 11 + seed * 2) + .07 * math.sin(a * 23 + seed); hh = h * max(.06, f) * (1 - .75 * south) * (.75 + .35 * west + .25 * max(0, dz)); V += [(-12 + dx * r, 56 + dz * r, base), (-12 + dx * r * 1.05, 56 + dz * r * 1.05, base + 14 + hh)]
        for k in range(n): F.append([2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2])
        g.add(V, F, [[(k * .5, 0), (k * .5, 1), (k * .5 + .5, 1), (k * .5 + .5, 0)] for k in range(n)], 'CampFar', lambda p, c=c: mixc(cl(c, 1.35), c, (p[2] + 20) / 50)); g.paper()
    # ---- a sea of cloud below the eastern rail, and cut-paper clouds that drift
    q = random.Random(3); s = Mesh('CloudSea')
    for k in range(130): a = q.uniform(-.62, 1.45); r = q.uniform(88, 235); x, z = 0 + r * math.cos(a), 50 + r * math.sin(a); R = q.uniform(7, 15) * (.7 + r / 260); s.ball((x, z, -27 + q.uniform(-2, 3)), (R * 1.5, R * 1.1, R * .52), 'CampCloud', lambda p: mixc((.62, .68, .92), (1, .97, .94), (p[2] + 30) / 11), 14)
    s.grid((70, -60, -27), (190, 0, 0), (0, 320, 0), 12, 16, 'CampCloud', (.80, .84, .96)); s.paper()
    for k in range(6):
        c = Mesh(f'Cloud{k}', (0, 0, 0)); q = random.Random(k + 40); n = 5 + k % 3
        for j in range(n): x = (j - (n - 1) / 2) * 5.2; r = 4.6 * (1 - .55 * abs(j - (n - 1) / 2) / n * 2) * q.uniform(.85, 1.2); c.lathe((x, q.uniform(-.8, .8), r * .22), [(0, 0), (r, 0), (r * 1.03, .3), (r, .9), (0, .9)], 'CampCloud', lambda p: mixc((.70, .76, .94), (1, 1, 1), (p[2] + 1.5) / 5.5), 22, (0, -1, 0))
        c.box((0, 0, -1.3), (n * 4.6, 1.4, 2.6), 'CampCloud', (.72, .78, .95), 1.2); c.paper()
    # ---- finale: a rainbow over the hill
    b = Mesh('Rainbow'); n = 60
    for i, c in enumerate(((.95, .20, .20), (.98, .55, .14), (.98, .86, .24), (.28, .78, .34), (.22, .52, .95), (.52, .30, .85))):
        r0, r1 = 128 - i * 3.4, 128 - (i + 1) * 3.4; P = lambda r, t: (-14 + r * math.cos(t), 205, -22 + r * math.sin(t)); [b.add([P(r1, PI * k / n), P(r0, PI * k / n), P(r0, PI * (k + 1) / n), P(r1, PI * (k + 1) / n)], [[0, 1, 2, 3], [3, 2, 1, 0]], [[(0, 0)] * 4] * 2, 'CampLamp', c) for k in range(n)]
    b.paper(); ship('CampusFar')
if __name__ == '__main__': random.seed(3); globals()[sys.argv[sys.argv.index('--') + 1]]()
