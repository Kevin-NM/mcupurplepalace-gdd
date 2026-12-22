# Sunlit wooden courtroom for level 10: the hall, the chandelier that hides the scale, the winch behind the curtain, eight pieces of evidence and the paper cast.
# blender -b -P court.py -- court|cast      writes Court.fbx or Cast.fbx into the current folder
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
for _n in ('AccessBit', 'WinchPlate', 'CourtPhoto', 'CourtPostcard', 'CourtMemo', 'CourtPlaque'):
    MATS[_n] = bpy.data.materials.new('Lib' + _n); MI.append(_n)
S = (-1, 1)
OAK = (.80, .53, .27); OAK2 = (.62, .38, .18); DOAK = (.36, .20, .10); NAVY = (.15, .22, .42); NAVY2 = (.07, .10, .22); GILT = (.98, .72, .30)
CRM = (.95, .91, .82); GREEN = (.10, .38, .30); INK = (.05, .035, .07); KRAFT = (.76, .55, .35); WHITE = (.97, .96, .93); CUT = (.97, .95, .89)
ORANGE = (.97, .52, .14); MAGENTA = (.93, .10, .55); TEAL = (.12, .52, .56); SWEAT = (.55, .82, 1.0); BLUSH = (1.0, .50, .50)


# ---------- cut card helpers (same as the 07 papercraft, ink outlines instead of white edges) ----------
def ell(x, z, rx, rz, n=30, p=1.0): return [(x + rx * math.copysign(abs(math.cos(t)) ** p, math.cos(t)), z + rz * math.copysign(abs(math.sin(t)) ** p, math.sin(t))) for t in (2 * PI * k / n for k in range(n))]
def sym(half): return half + [(-x, z) for x, z in half[::-1] if abs(x) > 1e-6]


def spline(p, k=5):
    o = []; n = len(p)
    for i in range(n):
        a, b, c, d = (Vector(p[(i + j) % n]) for j in (-1, 0, 1, 2))
        for t in (j / k for j in range(k)): o.append(tuple(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    return o


def soft(p, k=2):
    for _ in range(k): p = [q for a, b in zip(p, p[1:] + p[:1]) for q in ((a[0] * .8 + b[0] * .2, a[1] * .8 + b[1] * .2), (a[0] * .2 + b[0] * .8, a[1] * .2 + b[1] * .8))]
    return p


def rect(x, z, w, h, r=.04): return soft([(x - w / 2, z - h / 2), (x + w / 2, z - h / 2), (x + w / 2, z + h / 2), (x - w / 2, z + h / 2)], 2) if r else [(x - w / 2, z - h / 2), (x + w / 2, z - h / 2), (x + w / 2, z + h / 2), (x - w / 2, z + h / 2)]
def puffy(x, z, rx, rz, n, depth=.16, k=8): return [(x + rx * (1 - depth + depth * abs(math.sin(n * t / 2))) * math.cos(t), z + rz * (1 - depth + depth * abs(math.sin(n * t / 2))) * math.sin(t)) for t in (2 * PI * i / (n * k) for i in range(n * k))]
def turn(p, a, x=0, z=0): return [(x + (q[0] - x) * math.cos(a) - (q[1] - z) * math.sin(a), z + (q[0] - x) * math.sin(a) + (q[1] - z) * math.cos(a)) for q in p]
def mirror(p): return [(-x, z) for x, z in p[::-1]]


def stroke(pts, r):
    pts = [Vector(p) for p in pts]; a, b = [], []; n = len(pts)
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized(); w = r[i] if hasattr(r, '__len__') else r; q = Vector((-d[1], d[0])) * w; a.append(tuple(p - q)); b.append(tuple(p + q))
    return a + b[::-1]


def grow(p, r):
    n = len(p); o = []
    for i in range(n):
        a, b, c = Vector(p[i - 1]), Vector(p[i]), Vector(p[(i + 1) % n]); u = (b - a).normalized(); w = (c - b).normalized(); m = Vector((u[1] + w[1], -u[0] - w[0]))
        m = m.normalized() if m.length > 1e-6 else Vector((u[1], -u[0])); o.append(tuple(b + m * min(2.2, 1 / max(.4, m.dot(Vector((u[1], -u[0]))))) * r))
    return o


def crosses(v):
    """True when a flat outline cuts through itself; Unity throws such faces away"""
    m = len(v)
    if m < 4: return False
    c = lambda p, q, r: (q[0] - p[0]) * (r[1] - p[1]) - (q[1] - p[1]) * (r[0] - p[0])
    return any(c(v[i], v[(i + 1) % m], v[j]) * c(v[i], v[(i + 1) % m], v[(j + 1) % m]) < -1e-14 and c(v[j], v[(j + 1) % m], v[i]) * c(v[j], v[(j + 1) % m], v[(i + 1) % m]) < -1e-14
               for i in range(m) for j in range(i + 2, m) if (j + 1) % m != i)


def card(m, p, y, col, mat='Paper', t=.028, rim=.018, grad=.17, den=.42, cut=CUT):
    if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(p, p[1:] + p[:1])) < 0: p = p[::-1]
    lo = min(q[1] for q in p); hi = max(q[1] for q in p); n = len(p); big = grow(p, rim) if rim else p
    while rim and crosses(big):
        rim = rim * .5 if rim > .003 else 0; big = grow(p, rim) if rim else p
    tone = lambda v: tuple(c * (1 - grad + grad * 1.35 * (v[2] - lo) / max(hi - lo, .01)) for c in col)
    if rim or t > .004:
        v = [(q[0], y, q[1]) for q in big] + [(q[0], y + t, q[1]) for q in big]
        fs = [list(range(n)), list(range(2 * n - 1, n - 1, -1))] + [[i, i + n, (i + 1) % n + n, (i + 1) % n] for i in range(n)]
        m.add(v, fs, [[(v[i][0] * den, v[i][2] * den) for i in q] for q in fs], 'Paper', cut if rim else col)
    m.add([(q[0], y - .007, q[1]) for q in p], [list(range(n))], [[(q[0] * den, q[1] * den) for q in p]], mat, tone)


def ink(m, p, y, col, t=.006, rim=.012, grad=.12, mat='Print'): card(m, p, y, col, mat, t, rim, grad, .9, INK)
def dot(m, p, y, col, grad=0): card(m, p, y, col, 'Print', .003, 0, grad, .9)
def line(m, pts, w, y, col=INK):
    q = stroke(pts, w)
    if not crosses(q): dot(m, q, y, col); return
    for a, b in zip(pts, pts[1:]): dot(m, stroke([a, b], w), y, col)


def done(m, flat=True, still=False):
    o = m.build(still)
    if flat: o['flat'] = 1
    return o


def arc(cx, cz, r, a0, a1, n=12): return [(cx + r * math.cos(a), cz + r * math.sin(a)) for a in np.linspace(a0, a1, n)]


# ---------------------------------------------------------------- the courtroom (Blender x right, y forward, z up)
WIN = (-7.0, -1.5, 4.0); WW = 1.2; SILL = 2.2; SPRING = 6.0; TOP = 8.4; CEIL = 9.4; BACK = 10.6; FRONT = -12.0


def arch_top(s, y0, w, spring, r): return spring + r * math.sqrt(max(0, 1 - (2 * s - 1) ** 2))


def room():
    m = Mesh('Floor'); m.grid((-10, FRONT, 0), (20, 0, 0), (0, BACK - FRONT, 0), 20, 22, 'Marble', (1, 1, 1), (5, 5.65)); m.build()
    c = Mesh('Carpet')
    c.grid((-1.25, -3.5, .012), (2.5, 0, 0), (0, 4.85, 0), 2, 10, 'Carpet', (1, 1, 1), (1, 2.4))
    c.grid((-.95, FRONT, .012), (1.9, 0, 0), (0, 8.4, 0), 2, 16, 'Carpet', (1, 1, 1), (1, 4.2))
    c.build()
    w = Mesh('Walls')

    def flat(o, u, v, nu, nv, mat, col, uvs, fn=None): w.grid(o, u, v, nu, nv, mat, col, uvs, fn=fn)

    def paper(o, u, z0, z1):  # wallpaper strip from o along u
        L = math.hypot(u[0], u[1]); flat((o[0], o[1], z0), (u[0], u[1], 0), (0, 0, z1 - z0), max(1, int(L)), max(1, int(z1 - z0)), 'Damask', NAVY, (L / 2.2, (z1 - z0) / 2.2))

    def over_arch(o, u, yc, r, spring, x=None):  # wallpaper above a round arch, bottom edge follows it
        L = 2 * r
        def fn(p, s, t):
            z = arch_top(s, 0, 0, spring, r); q = Vector(p); q.z = z + (TOP - z) * t; return q
        w.grid((o[0], o[1], 0), (u[0], u[1], 0), (0, 0, 1), 16, 3, 'Damask', NAVY, (L / 2.2, (TOP - spring) / 2.2), fn=fn)
    # left wall with three arched windows
    piers = [(FRONT, WIN[0] - WW)] + [(WIN[i] + WW, WIN[i + 1] - WW) for i in range(2)] + [(WIN[2] + WW, BACK)]
    for a, b in piers: paper((-10, a), (0, b - a), 1.5, TOP)
    for yc in WIN:
        paper((-10, yc - WW), (0, 2 * WW), 1.5, SILL); over_arch((-10, yc - WW), (0, 2 * WW), yc, WW, SPRING)
    # right wall, back wall with the niche, front wall with the doors
    paper((10, BACK), (0, FRONT - BACK), 1.5, TOP)
    paper((-10, BACK), (8.2, 0), 1.5, TOP); paper((1.8, BACK), (8.2, 0), 1.5, TOP); paper((-1.8, BACK), (3.6, 0), 1.5, 3.2); over_arch((-1.8, BACK), (3.6, 0), 0, 1.8, 6.2)
    paper((10, FRONT), (-8.6, 0), 1.5, TOP); paper((-1.4, FRONT), (-8.6, 0), 1.5, TOP); paper((1.4, FRONT), (-2.8, 0), 3.8, TOP)
    # niche: darker paper, a vault and a little marble floor for the pedestal
    # the niche is baked on its own, inside the room its ambient occlusion would turn it black
    nm = Mesh('Niche')
    nm.grid((-1.8, BACK + .9, 3.2), (3.6, 0, 0), (0, 0, 3.0), 4, 3, 'Damask', NAVY, (1.6, 1.4))
    def vault(p, s, t):
        a = PI * (1 - s); return Vector((1.8 * math.cos(a), BACK + .9 * t, 6.2 + 1.8 * math.sin(a)))
    nm.grid((0, 0, 0), (1, 0, 0), (0, 1, 0), 18, 2, 'Damask', NAVY, (2.4, .5), fn=vault)
    nm.grid((0, 0, 0), (1, 0, 0), (0, 0, 1), 18, 5, 'Damask', NAVY, (1.6, .84), fn=lambda p, s, t: Vector((-1.8 + 3.6 * s, BACK + .9, 6.2 + 1.8 * math.sqrt(max(0, 1 - (2 * s - 1) ** 2)) * t)))   # the round top of its back wall
    for q in S: nm.grid((q * 1.8, BACK, 3.2), (0, .9, 0), (0, 0, 3.0), 1, 3, 'Damask', NAVY, (.4, 1.4))
    done(nm)
    w.box((0, BACK + .45, 3.12), (3.7, .95, .16), 'Marble', (1, 1, 1), .02)
    # ceiling and coffers
    flat((-10, FRONT, CEIL), (20, 0, 0), (0, BACK - FRONT, 0), 10, 11, 'Plain', CRM, (4, 4))
    for x in np.arange(-7.5, 8, 2.5): w.box((x, (BACK + FRONT) / 2, CEIL - .14), (.22, BACK - FRONT, .28), 'Wood', OAK2, .03)
    for y in np.arange(FRONT + 1.6, BACK, 2.5): w.box((0, y, CEIL - .14), (20, .22, .28), 'Wood', OAK2, .03)
    for x in np.arange(-6.25, 7, 2.5):
        for y in np.arange(FRONT + 2.85, BACK - 1, 2.5): w.ball((x, y, CEIL - .06), (.16, .16, .08), 'Brass', GILT, 10, bot=0)
    w.build()

    # oak wainscot, rails, pilasters and the cornice on every wall
    o = Mesh('Panels')
    def run(a, b, z0, z1, d, mat, col, bev=.02):
        a, b = Vector((*a, 0)), Vector((*b, 0)); L = (b - a).length; c = (a + b) / 2; n = Vector(((b - a).y, -(b - a).x, 0)).normalized()
        o.box((c.x + n.x * d / 2, c.y + n.y * d / 2, (z0 + z1) / 2), (L, d, z1 - z0), mat, col, bev, rot=(0, 0, math.atan2((b - a).y, (b - a).x)))
    walls = [((-10, FRONT), (-10, BACK)), ((-10, BACK), (10, BACK)), ((10, BACK), (10, FRONT)), ((10, FRONT), (1.4, FRONT)), ((-1.4, FRONT), (-10, FRONT))]
    for a, b in walls:
        run(a, b, 0, .18, .09, 'Wood', DOAK); run(a, b, .18, 1.42, .05, 'Wood', OAK2, .01); run(a, b, 1.40, 1.50, .11, 'Wood', OAK, .03); run(a, b, 1.37, 1.40, .08, 'Brass', GILT, .01)
        run(a, b, TOP, TOP + .30, .16, 'Wood', OAK, .04); run(a, b, TOP + .30, TOP + .36, .26, 'Brass', GILT, .02); run(a, b, TOP + .36, CEIL, .34, 'Wood', OAK2, .05)
        A, B = Vector((*a, 0)), Vector((*b, 0)); L = (B - A).length; d = (B - A).normalized(); n = Vector((d.y, -d.x, 0))
        for k in range(int(L / 1.25)):  # raised panels
            c = A + d * (.62 + k * 1.25) + n * .07; o.box((c.x, c.y, .80), (abs(d.x) * .95 + abs(n.x) * .04, abs(d.y) * .95 + abs(n.y) * .04, .92), 'Wood', OAK, .03)
    def pilaster(x, y, nx, ny, z1=TOP):
        sx, sy = (.16, .62) if nx else (.62, .16)
        o.box((x + nx * .08, y + ny * .08, z1 / 2), (sx, sy, z1), 'Wood', OAK, .03); o.box((x + nx * .12, y + ny * .12, z1 - .18), (sx + .06, sy + .06, .36), 'Brass', GILT, .04)
        o.box((x + nx * .12, y + ny * .12, .22), (sx + .08, sy + .08, .44), 'Wood', DOAK, .03)
        for k in range(3): o.box((x + nx * .17, y + ny * .17, 2.0 + k * 1.9), (sx * .35 if nx else .08, .08 if nx else sy * .35, 1.4), 'Wood', OAK2, .02)
    for a, b in piers[1:-1]: pilaster(-10, (a + b) / 2, 1, 0)
    for y in (-9.6, -5.0, -.4, 4.2, 8.4): pilaster(10, y, -1, 0)
    for x in (-6.0, -3.0, 3.0, 6.0): pilaster(x, BACK, 0, -1)
    # window reveals, frames and the doors
    for yc in WIN:
        for q in S: o.box((-10.2, yc + q * (WW + .06), (SILL + SPRING) / 2), (.42, .12, SPRING - SILL), 'Plain', CRM, .02)
        o.box((-10.05, yc, SILL - .05), (.55, 2 * WW + .3, .12), 'Wood', OAK, .03)
        def rev(p, s, t, yc=yc):
            a = PI * s; return Vector((-10 - .42 * t, yc - WW * math.cos(a), SPRING + WW * math.sin(a)))
        o.grid((0, 0, 0), (1, 0, 0), (0, 1, 0), 16, 1, 'Plain', CRM, (1, 1), fn=rev)
        frame = [(-10.36, yc + WW, SILL)] + [(-10.36, yc + WW * math.cos(a), SPRING + WW * math.sin(a)) for a in np.linspace(0, PI, 20)] + [(-10.36, yc - WW, SILL)]
        o.tube(frame, .06, 'Plain', WHITE, 8, False)
        o.box((-10.36, yc, (SILL + SPRING + WW) / 2), (.07, .07, SPRING + WW - SILL), 'Plain', WHITE, .01)
        for z in (3.4, 4.7, SPRING): o.box((-10.36, yc, z), (.07, 2 * WW, .07), 'Plain', WHITE, .01)
        for k in range(1, 4): a = PI * k / 4; o.tube([(-10.36, yc, SPRING), (-10.36, yc + WW * math.cos(a), SPRING + WW * math.sin(a))], .03, 'Plain', WHITE, 6, False)
        for q in S:  # tied back curtains
            def drape(p, s, t, q=q, yc=yc):
                z = .3 + t * (TOP - .4); w = .35 + .55 * (z - 3) / (TOP - 3) if z > 3 else .35 + .35 * (3 - z) / 2.7
                y = yc + q * (WW + .95 - w * (1 - s)); x = -9.88 + .06 * math.sin(s * 8 * PI) * w / .9
                return Vector((x, y, z))
            if yc == WIN[2] and q == 1:  # origin on the far edge: scaling it along the wall draws it open
                dr = Mesh('Drape', (-9.88, 6.30, 0)); dr.grid((0, 0, 0), (1, 0, 0), (0, 1, 0), 18, 12, 'Cloth', GREEN, (1.5, 4), fn=lambda p, s, t: Vector((-9.86 + .78 * math.sin(PI * min(1, .04 + s * 1.6) / 2) ** .8 * (1 - .6 * t ** 6) + .05 * math.sin(s * 12 * PI), 4.72 + 1.58 * s, .06 + t * (TOP - .16)))); dr.build(False); continue
            o.grid((0, 0, 0), (1, 0, 0), (0, 1, 0), 18, 12, 'Cloth', GREEN, (1.5, 4), fn=drape)
            o.tube([(-9.84, yc + q * (WW + .55), 3.0), (-9.80, yc + q * (WW + .98), 3.05)], .04, 'Brass', GILT, 8)
    o.box((0, FRONT + .08, 1.9), (2.8, .16, 3.8), 'Wood', DOAK, .03)
    for q in S:
        o.box((q * .7, FRONT + .13, 1.85), (1.3, .08, 3.6), 'Wood', OAK2, .03); o.box((q * .7, FRONT + .18, 2.6), (.9, .06, 1.2), 'Wood', OAK, .03); o.box((q * .7, FRONT + .18, 1.0), (.9, .06, .9), 'Wood', OAK, .03)
        o.ball((q * .16, FRONT + .24, 1.9), .05, 'Brass', GILT, 10)
    o.build()

    # the judge's dais and bench
    j = Mesh('Bench')
    j.box((0, 8.4, .70), (11, 4.4, 1.40), 'Wood', OAK2, .05)
    for k in range(9): j.box((-4.4 + k * 1.1, 6.18, .72), (.86, .06, .96), 'Wood', OAK, .03)
    j.box((0, 6.16, 1.40), (11.1, .14, .10), 'Brass', GILT, .02)
    R = 10; Y0 = 6.30 + R
    seg = 18
    for k in range(seg):
        a0 = -PI / 2 - .44 + .88 * k / seg; a1 = -PI / 2 - .44 + .88 * (k + 1) / seg; am = (a0 + a1) / 2
        p = Vector((R * math.cos(am), Y0 + R * math.sin(am), 0)); L = R * (a1 - a0) + .02
        j.box((p.x, p.y + .15, 1.95), (L, .30, 1.10), 'Wood', OAK, .02, rot=(0, 0, am + PI / 2))
        j.box((p.x, p.y + .05, 2.55), (L, .70, .10), 'Wood', DOAK, .02, rot=(0, 0, am + PI / 2))
        j.box((p.x, p.y - .03, 2.47), (L, .06, .06), 'Brass', GILT, .01, rot=(0, 0, am + PI / 2))
        j.box((p.x, p.y - .02, 1.47), (L, .06, .10), 'Wood', DOAK, .01, rot=(0, 0, am + PI / 2))
    j.lathe((0, 6.30, 1.95), [(0, 0), (.50, 0), (.56, .03), (.56, .07), (.48, .09), (0, .09)], 'Brass', GILT, 32, axis=(0, -1, 0))
    j.lathe((0, 6.215, 1.95), [(0, 0), (.42, 0), (.42, .02), (0, .02)], 'Wood', NAVY2, 32, axis=(0, -1, 0))
    em = Vector((0, 6.185, 1.95))  # little scale on the emblem
    j.box(em + Vector((0, 0, .02)), (.04, .02, .52), 'Brass', GILT, .01); j.box(em + Vector((0, 0, .24)), (.56, .02, .04), 'Brass', GILT, .01); j.box(em + Vector((0, 0, -.24)), (.26, .02, .05), 'Brass', GILT, .01)
    for q in S: j.lathe(em + Vector((q * .26, 0, .02)), [(0, 0), (.11, 0), (.12, .03), (0, .03)], 'Brass', GILT, 12, axis=(0, -1, 0)); j.tube([em + Vector((q * .26, 0, .22)), em + Vector((q * .26 - .1, 0, .04))], .008, 'Brass', GILT, 5); j.tube([em + Vector((q * .26, 0, .22)), em + Vector((q * .26 + .1, 0, .04))], .008, 'Brass', GILT, 5)
    j.box((0, 6.10, 2.68), (.86, .10, .16), 'Brass', GILT, .02, rot=(-.35, 0, 0))   # name plate
    j.box((1.9, 6.14, 2.68), (.86, .10, .16), 'Wood', DOAK, .02, rot=(-.35, 0, 0))  # date plate
    j.lathe((1.0, 6.80, 2.60), [(0, 0), (.15, 0), (.16, .03), (.14, .06), (0, .06)], 'Wood', DOAK, 20)  # sound block
    # judge's chair: tall green back seen behind his head
    j.box((0, 8.70, 2.55), (1.5, .16, 2.3), 'Wood', DOAK, .05); j.box((0, 8.61, 2.55), (1.2, .06, 2.0), 'Cloth', GREEN, .06)
    j.ball((0, 8.62, 3.80), (.78, .12, .32), 'Wood', DOAK, 20, bot=0); j.ball((0, 8.55, 3.95), (.16, .06, .16), 'Brass', GILT, 12)
    for q in S: j.box((q * .72, 8.5, 1.9), (.12, .5, .9), 'Wood', DOAK, .03); j.ball((q * .72, 8.3, 2.36), (.08, .2, .07), 'Wood', DOAK, 10)
    # pedestal in the niche
    j.lathe((0, BACK + .45, 3.2), [(0, 0), (.62, 0), (.64, .06), (.54, .12), (.46, .16), (.40, .30), (.38, .95), (.46, 1.02), (.58, 1.10), (.60, 1.18), (0, 1.18)], 'Marble', (1, 1, 1), 28)
    j.lathe((0, BACK + .45, 3.36), [(.47, 0), (.49, .02), (.49, .05), (.47, .07)], 'Brass', GILT, 28); j.lathe((0, BACK + .45, 4.20), [(.47, 0), (.50, .02), (.50, .05), (.47, .07)], 'Brass', GILT, 28)
    j.tube([(1.8 * math.cos(a), BACK - .06, 6.2 + 1.8 * math.sin(a)) for a in np.linspace(0, PI, 24)], .10, 'Brass', GILT, 10, False)
    for q in S: j.box((q * 1.86, BACK - .02, 4.7), (.24, .16, 3.0), 'Brass', GILT, .04)
    j.ball((0, BACK - .02, 8.08), (.30, .10, .24), 'Brass', GILT, 14)
    j.build()

    # witness stand, the two counsel desks, the bar and the gallery
    f = Mesh('Furniture')
    f.lathe((0, 2.2, 0), [(0, 0), (1.02, 0), (1.04, .05), (.98, .12), (0, .12)], 'Wood', OAK2, 36)
    n = 20
    for k in range(n):
        a0 = PI * .75 + PI * 1.5 * k / n; a1 = PI * .75 + PI * 1.5 * (k + 1) / n; am = (a0 + a1) / 2; r = .80
        f.box((r * math.cos(am), 2.2 + r * math.sin(am), .58), (r * (a1 - a0) + .02, .09, .92), 'Wood', OAK, .02, rot=(0, 0, am + PI / 2))
        f.box((r * math.cos(am), 2.2 + r * math.sin(am), .16), (r * (a1 - a0) + .02, .12, .08), 'Brass', GILT, .01, rot=(0, 0, am + PI / 2))
    f.tube([(.82 * math.cos(a), 2.2 + .82 * math.sin(a), 1.05) for a in np.linspace(PI * .75, PI * 2.25, 30)], .055, 'Wood', DOAK, 10)
    for k in range(6): a = PI * .75 + PI * 1.5 * (k + .5) / 6; f.box((.86 * math.cos(a), 2.2 + .86 * math.sin(a), .62), (.05, .05, .8), 'Wood', DOAK, .01, rot=(0, 0, a))
    f.box((0, 1.28, 1.05), (.80, .38, .05), 'Wood', DOAK, .02, rot=(.30, 0, 0))
    f.tube([(.42, 1.42, 1.08), (.42, 1.40, 1.22), (.36, 1.36, 1.32)], .012, 'Steel', (.3, .3, .34), 6); f.ball((.35, 1.35, 1.34), (.035, .035, .05), 'Steel', (.18, .18, .2), 10)

    def desk(sx):
        X = sx * 5.0; sx = -sx  # sx now points to the middle of the room
        f.box((X, .8, .80), (1.0, 3.6, .08), 'Wood', DOAK, .03); f.box((X, .8, .845), (.80, 3.36, .02), 'Cloth', GREEN, .01)
        f.box((X + sx * .46, .8, .40), (.08, 3.5, .78), 'Wood', OAK, .02)
        for k in range(3): f.box((X + sx * .51, -.35 + k * 1.15, .42), (.04, .95, .58), 'Wood', OAK2, .02)
        f.box((X + sx * .52, .8, .74), (.05, 3.5, .05), 'Brass', GILT, .01)
        for q in S: f.box((X, .8 + q * 1.75, .40), (.9, .08, .78), 'Wood', OAK2, .02)
        f.box((X + sx * .53, .8, .56), (.04, .62, .16), 'Brass', GILT, .02)  # plaque
        f.box((X - sx * 1.25, .8, .12), (1.5, 3.8, .24), 'Wood', OAK2, .04)   # standing step
    desk(-1); desk(1)
    # the bar
    for q in S:
        x0, x1 = q * 1.0, q * 10
        f.box(((x0 + x1) / 2, -3.6, 1.0), (9, .14, .08), 'Wood', DOAK, .03); f.box(((x0 + x1) / 2, -3.6, .10), (9, .16, .2), 'Wood', DOAK, .03)
        for k in range(28): x = x0 + (x1 - x0) * (k + .5) / 28; f.lathe((x, -3.6, .2), [(0, 0), (.05, 0), (.05, .06), (.03, .12), (.045, .3), (.06, .45), (.04, .62), (.03, .72), (.05, .76), (0, .76)], 'Wood', OAK, 10)
        f.box((q * 1.0, -3.6, .55), (.16, .16, 1.1), 'Wood', DOAK, .03); f.ball((q * 1.0, -3.6, 1.16), .08, 'Brass', GILT, 10)
        f.box((q * .5, -3.6, .62), (.92, .06, .7), 'Wood', OAK2, .02); f.box((q * .5, -3.64, .62), (.6, .04, .4), 'Wood', OAK, .02)
    # gallery benches
    for y in (-5.3, -6.8, -8.3, -9.8):
        for q in S:
            x0, x1 = q * 1.3, q * 9.0; c = (x0 + x1) / 2; L = abs(x1 - x0)
            f.box((c, y, .46), (L, .52, .07), 'Wood', OAK, .02); f.box((c, y + .30, .80), (L, .07, .55), 'Wood', OAK2, .02, rot=(-.12, 0, 0))
            for x in (x0, x1, c): f.box((x, y + .05, .45), (.08, .62, .9), 'Wood', DOAK, .02)
    # chandeliers and wall lamps. the one over the bench is its own part: it can be lowered on the rope of the winch
    for y in (-7.0, -.5): chandelier(f, y)
    for y in (-7.0, -1.5, 4.0):
        f.box((9.92, y, 3.3), (.06, .24, .4), 'Brass', GILT, .02); f.tube([(9.9, y, 3.2), (9.6, y, 3.25), (9.55, y, 3.45)], .02, 'Brass', GILT, 6)
        f.lathe((9.55, y, 3.45), [(0, 0), (.07, 0), (.09, .06), (0, .06)], 'Brass', GILT, 10); f.ball((9.55, y, 3.62), (.07, .07, .11), 'Glow', (1, .85, .6), 10)
    # clock frozen at the time the scale went missing, and the motto board
    f.lathe((9.9, -1.5, 6.6), [(0, 0), (.62, 0), (.66, .04), (.62, .08), (0, .08)], 'Wood', DOAK, 32, axis=(-1, 0, 0))
    f.lathe((9.82, -1.5, 6.6), [(0, 0), (.55, 0), (.55, .01), (0, .01)], 'Plain', CRM, 32, axis=(-1, 0, 0))
    for k in range(12): a = k * PI / 6; f.box((9.80, -1.5 + .47 * math.cos(a), 6.6 + .47 * math.sin(a)), (.01, .05 if k % 3 else .07, .05 if k % 3 else .09), 'Plain', INK, .005, rot=(-a, 0, 0))
    f.box((9.79, -1.5, 6.6 - .17), (.012, .035, .34), 'Plain', INK, .005); f.box((9.785, -1.5 + .085, 6.6 + .085), (.012, .03, .24), 'Plain', INK, .005, rot=(-.785, 0, 0))
    f.box((9.88, 4.0, 6.7), (.08, 4.0, .9), 'Wood', DOAK, .04); f.box((9.84, 4.0, 6.7), (.04, 3.8, .74), 'Wood', NAVY2, .02)
    f.build()
    # window glass and banners
    g = Mesh('Panes')
    for yc in WIN:
        def pane(p, s, t, yc=yc):
            z = arch_top(s, 0, 0, SPRING, WW); return Vector((-10.40, yc - WW + 2 * WW * s, SILL + (z - SILL) * t))
        g.grid((0, 0, 0), (1, 0, 0), (0, 1, 0), 12, 4, 'Sky', (1, 1, 1), (1, 1), fn=pane)
    done(g, False)
    b = Mesh('Banners')
    for q in S:
        x = q * 3.6
        def flag(p, s, t, x=x):
            zb = 2.6 - .35 * (1 - abs(2 * s - 1)); z = zb + (7.9 - zb) * t; return Vector((x - .7 + 1.4 * s, BACK - .12 - .04 * math.sin(s * 6 + t * 3), z))
        b.grid((0, 0, 0), (1, 0, 0), (0, 1, 0), 8, 10, 'Banner', (1, 1, 1), (1, 1), fn=flag)
        b.tube([(x - .8, BACK - .14, 7.95), (x + .8, BACK - .14, 7.95)], .04, 'Brass', GILT, 8); [b.ball((x + k * .82, BACK - .14, 7.95), .06, 'Brass', GILT, 8) for k in S]
    b.build()


def chandelier(f, y, top=CEIL):
    f.tube([(0, y, top), (0, y, 7.6)], .025, 'Brass', GILT, 6); f.lathe((0, y, 7.0), [(0, 0), (.16, .05), (.22, .3), (.12, .55), (.05, .62), (.03, .9), (0, .9)], 'Brass', GILT, 16)
    f.tube([(.95 * math.cos(a), y + .95 * math.sin(a), 7.15) for a in np.linspace(0, 2 * PI, 33)], .03, 'Brass', GILT, 8, False)
    for k in range(8):
        a = k * PI / 4; p = Vector((.95 * math.cos(a), y + .95 * math.sin(a), 7.15))
        f.tube([(0, y, 7.2), (p.x * .5, y + (p.y - y) * .5, 7.05), p], .02, 'Brass', GILT, 6); f.lathe(p, [(0, 0), (.06, .02), (.07, .07), (0, .07)], 'Brass', GILT, 10)
        f.ball(p + Vector((0, 0, .16)), (.06, .06, .09), 'Glow', (1, .85, .6), 10)


# ---------------------------------------------------------------- props that move
LAMP = 6.0; WY = 5.68; WZ = 1.55     # the chandelier over the bench, and the winch behind the curtain
def hanging():
    """the third chandelier, what dresses the scale up as a part of it, and the winch that lifts both"""
    l = Mesh('Lamp', (0, LAMP, 7.0)); chandelier(l, LAMP, 7.95); l.ball((0, LAMP, 7.97), .06, 'Steel', (.6, .62, .66), 10); l.build(False)
    r = Mesh('Lamp_Rope', (0, LAMP, CEIL)); r.tube([(0, LAMP, CEIL), (0, LAMP, CEIL - 1)], .02, 'Steel', (.55, .57, .62), 8); r.build(False)
    # fake candles, bead strings and goo, in the scale's own coordinates
    for q, n in ((-1, 'L'), (1, 'R')):
        X = q * .52; k = Mesh('Fake_' + n, (X, 0, .98))
        for i in range(4 if q < 0 else 2):
            a = i * 2 * PI / (4 if q < 0 else 2) + .4; c = Vector((X + .19 * math.cos(a), .19 * math.sin(a), .56)); k.lathe(c, [(0, 0), (.035, 0), (.03, .09), (0, .09)], 'Plain', WHITE, 10); k.ball(c + Vector((0, 0, .14)), (.035, .035, .055), 'Glow', (1, .85, .6), 8)
        for i in range(7): a = i * 2 * PI / 7; [k.ball((X + .24 * math.cos(a), .24 * math.sin(a), .52 - j * .055), .018 - j * .003, 'Glow', (.9, .75, 1), 6) for j in range(3)]
        k.build(False)
    g = Mesh('Fake_Goo')
    for x, y, z, s in ((0, 0, .06, .30), (.16, -.10, .10, .16), (-.18, .06, .10, .15), (.02, .04, .62, .09), (0, 0, 1.08, .12)): g.ball((x, y, z), (s, s * .95, s * .55), 'Goo', (1, 1, 1), 16, fn=lambda p: (p[0] * (1 + .12 * math.sin(p[2] * 6 + p[1] * 5)), p[1], p[2]))
    for x, y, L in ((.10, -.16, .20), (-.12, .10, .28), (.20, .06, .14), (-.02, -.22, .24)): g.tube([(x, y, .04), (x, y, .04 - L * .7), (x * 1.02, y, .04 - L)], .022, 'Goo', (1, 1, 1), 8); g.ball((x * 1.02, y, .04 - L), (.034, .034, .045), 'Goo', (1, 1, 1), 8)
    g.build(False)
    # the winch: an iron plate on the wall, a rope drum between two cheeks, two gears and a crank
    IRON = (.30, .34, .40); w = Mesh('Winch'); X = -9.88
    w.box((X, WY, WZ), (.06, .78, 1.0), 'Steel', IRON, .02)
    for a in S:
        for b in S: w.ball((X + .04, WY + a * .33, WZ + b * .43), (.03, .035, .035), 'Brass', GILT, 8)
    for q in S: w.box((X + .20, WY + q * .20, WZ + .12), (.36, .05, .52), 'Steel', (.38, .42, .48), .03)
    w.lathe((X + .22, WY - .18, WZ + .16), [(0, 0), (.17, 0), (.17, .03), (.10, .04), (.10, .32), (.17, .33), (.17, .36), (0, .36)], 'Wood', OAK2, 24, axis=(0, 1, 0))
    for k in range(11): w.tube([(X + .22 + .115 * math.cos(a), WY - .135 + k * .027 + .013 * a / PI, WZ + .16 + .115 * math.sin(a)) for a in np.linspace(0, 2 * PI, 17)], .015, 'Steel', (.62, .64, .68), 6)
    w.tube([(X + .22 - .115, WY, WZ + .18), (X + .10, WY, WZ + .9), (X + .08, WY, 5.0), (X + .08, WY, CEIL - .25)], .018, 'Steel', (.62, .64, .68), 8)
    w.lathe((X + .10, WY - .04, CEIL - .22), [(0, 0), (.13, 0), (.10, .04), (.13, .08), (0, .08)], 'Brass', GILT, 18, axis=(0, 1, 0)); w.tube([(X + .10, WY, CEIL - .10), (-5.0, LAMP - .05, CEIL - .12), (0, LAMP, CEIL - .10)], .016, 'Steel', (.62, .64, .68), 6)
    def gear(m, c, r, n, col, y0=0):
        m.lathe(c, [(0, 0), (r, 0), (r, .05), (r * .55, .05), (r * .5, .07), (0, .07)], 'Brass', col, 28, axis=(0, -1, 0))
        for k in range(n): a = 2 * PI * k / n + y0; m.box((c[0] + (r + .015) * math.cos(a), c[1] - .025, c[2] + (r + .015) * math.sin(a)), (.045, .05, .035), 'Brass', col, .004, rot=(0, -a, 0))
    gear(w, (X + .22, WY - .235, WZ + .16), .17, 18, GILT); w.box((X + .05, WY + .02, WZ - .34), (.03, .50, .22), 'Wood', DOAK, .01)
    w.ball((X + .28, WY + .27, WZ - .02), (.07, .05, .06), 'Goo', (1, 1, 1), 12); w.build(False)
    c = Mesh('Winch_Crank', (X + .22, WY - .25, WZ - .10)); gear(c, (X + .22, WY - .235, WZ - .10), .075, 9, (.86, .60, .26), .2)
    c.tube([(X + .22, WY - .26, WZ - .10), (X + .22, WY - .42, WZ - .10), (X + .50, WY - .42, WZ - .10), (X + .50, WY - .60, WZ - .10)], .022, 'Steel', (.55, .57, .62), 10); c.lathe((X + .50, WY - .46, WZ - .10), [(0, 0), (.035, 0), (.045, .06), (.04, .14), (0, .15)], 'Wood', (.70, .22, .20), 14, axis=(0, -1, 0))
    c.ball((X + .50, WY - .50, WZ - .06), (.05, .06, .035), 'Goo', (1, 1, 1), 12); c.build(False)
    p = Mesh('Winch_Plate'); y0, z0 = WY - .21, WZ - .44; p.add([(X + .068, y0, z0), (X + .068, y0 + .46, z0), (X + .068, y0 + .46, z0 + .20), (X + .068, y0, z0 + .20)], [[0, 1, 2, 3]], [[(0, 0), (1, 0), (1, 1), (0, 1)]], 'WinchPlate', (1, 1, 1)); done(p)


def props():
    s = Mesh('Scale_Base'); s.lathe((0, 0, 0), [(0, 0), (.34, 0), (.35, .04), (.28, .08), (.25, .12), (.13, .17), (.07, .24), (.05, .40), (.07, .44), (.05, .48), (.045, .92), (.07, .95), (.06, 1.0), (0, 1.0)], 'Brass', GILT, 24)
    s.ball((0, 0, 1.12), .055, 'Brass', GILT, 14); s.lathe((0, 0, .96), [(0, 0), (.03, 0), (.025, .12), (0, .12)], 'Brass', GILT, 10); s.build(False)
    s = Mesh('Scale_Beam', (0, 0, 1.0)); s.tube([(-.52, 0, 1.0), (-.2, 0, 1.03), (0, 0, 1.04), (.2, 0, 1.03), (.52, 0, 1.0)], .022, 'Brass', GILT, 8)
    s.ball((0, 0, 1.03), .06, 'Brass', GILT, 14)
    for q in S: s.ball((q * .53, 0, 1.0), .035, 'Brass', GILT, 10); s.tube([(q * .06, 0, 1.0), (q * .2, 0, .93), (q * .36, 0, .96), (q * .42, 0, 1.0)], .01, 'Brass', GILT, 6)
    s.build(False)
    for q, n in ((-1, 'L'), (1, 'R')):
        s = Mesh('Scale_Pan' + n, (q * .52, 0, .98)); X = q * .52
        for k in range(3): a = k * 2 * PI / 3 + .5; s.tube([(X, 0, .98), (X + .2 * math.cos(a), .2 * math.sin(a), .56)], .005, 'Brass', GILT, 4)
        s.lathe((X, 0, .48), [(0, 0), (.12, .005), (.20, .04), (.245, .08), (.25, .09)], 'Brass', GILT, 24); s.build(False)
    g = Mesh('Gavel'); g.tube([(0, 0, 0), (.44, 0, 0)], .022, 'Wood', DOAK, 10); g.ball((-.01, 0, 0), .03, 'Wood', DOAK, 10)
    g.lathe((.46, -.15, 0), [(0, 0), (.06, 0), (.075, .02), (.075, .08), (.07, .10), (.07, .20), (.075, .22), (.075, .28), (.06, .30), (0, .30)], 'Wood', OAK2, 20, axis=(0, 1, 0))
    for y in (-.06, .06): g.lathe((.46, y - .015, 0), [(.077, 0), (.08, .01), (.08, .02), (.077, .03)], 'Brass', GILT, 20, axis=(0, 1, 0))
    g.build(False)
    b = Mesh('Badge'); b.lathe((0, 0, 0), [(0, 0), (.06, 0), (.065, .006), (.06, .012), (0, .012)], 'Brass', GILT, 20, axis=(0, -1, 0))
    b.box((0, -.014, .0), (.008, .004, .07), 'Brass', (.7, .45, .15), .002); b.box((0, -.014, .026), (.07, .004, .008), 'Brass', (.7, .45, .15), .002)
    for q in S: b.lathe((q * .032, -.013, -.012), [(0, 0), (.016, 0), (.016, .003), (0, .003)], 'Brass', (.7, .45, .15), 8, axis=(0, -1, 0))
    b.build(False)
    evidence(); thief(); hanging()


def evidence():
    # bubble tea: printed sleeve, the seal on top, the receipt sticker under the cup
    t = Mesh('Tea'); n = 40; H = .15; rb, rt = .040, .049; v = []; f = []; uv = []
    for j in range(2):
        for i in range(n + 1):
            a = 2 * PI * i / n; r = rb if j == 0 else rt; v.append((r * math.cos(a), r * math.sin(a), -H / 2 + H * j))
    for i in range(n): f.append([i, i + 1, n + 2 + i, n + 1 + i]); uv.append([(i / n, .0), ((i + 1) / n, .0), ((i + 1) / n, .70), (i / n, .70)])
    t.add(v, f, uv, 'Cup', (1, 1, 1))
    top = [(rt * math.cos(2 * PI * i / n), rt * math.sin(2 * PI * i / n), H / 2 + .002) for i in range(n)]
    t.add(top, [list(range(n))], [[(.16 + .15 * math.cos(2 * PI * i / n), .86 + .135 * math.sin(2 * PI * i / n)) for i in range(n)]], 'Cup', (1, 1, 1))
    bot = [(rb * .98 * math.cos(-2 * PI * i / n), rb * .98 * math.sin(-2 * PI * i / n), -H / 2 - .0015) for i in range(n)]
    t.add(bot, [list(range(n))], [[(.5 + .5 * math.cos(-2 * PI * i / n), .5 + .5 * math.sin(-2 * PI * i / n)) for i in range(n)]], 'Sticker', (1, 1, 1))
    t.tube([(rt * math.cos(a), rt * math.sin(a), H / 2) for a in np.linspace(0, 2 * PI, 41)], .0035, 'Shiny', (.92, .92, .95), 6, False)
    t.tube([(-.010, .006, H / 2 - .06), (-.012, .007, H / 2 + .07), (-.016, .010, H / 2 + .12)], .0062, 'Shiny', (.15, .60, .82), 10)
    t.build(False)
    # access card with a bitten corner; front and back share one atlas
    W, Hc, T = .172, .108, .0035; r = .010
    def rr(x0, z0, x1, z1):
        o = []
        for cx, cz, a0 in ((x1 - r, z0 + r, -PI / 2), (x1 - r, z1 - r, 0), (x0 + r, z1 - r, PI / 2), (x0 + r, z0 + r, PI)):
            o += [(cx + r * math.cos(a0 + PI / 2 * k / 5), cz + r * math.sin(a0 + PI / 2 * k / 5)) for k in range(6)]
        return o
    o = rr(-W / 2, -Hc / 2, W / 2, Hc / 2)
    bite = [(W / 2 - .056, Hc / 2), (W / 2 - .049, Hc / 2 - .010), (W / 2 - .052, Hc / 2 - .017), (W / 2 - .040, Hc / 2 - .023), (W / 2 - .034, Hc / 2 - .035), (W / 2 - .022, Hc / 2 - .034), (W / 2 - .016, Hc / 2 - .043), (W / 2, Hc / 2 - .045)]; cut = bite
    whole = o; o = [p for p in o if not (p[0] > W / 2 - .057 and p[1] > Hc / 2 - .046)]
    # put the jagged corner between the right edge and the top edge
    idx = max(i for i, p in enumerate(o) if p[0] > W / 2 - .001)
    o = o[:idx + 1] + cut[::-1] + o[idx + 1:]
    if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(o, o[1:] + o[:1])) < 0: o = o[::-1]
    c = Mesh('Card'); m = len(o)
    front = [(p[0], -T / 2, p[1]) for p in o]; back = [(p[0], T / 2, p[1]) for p in o]
    c.add(front, [list(range(m))], [[((o[i][0] / W + .5) * .5, o[i][1] / Hc + .5) for i in range(m)]], 'Access', (1, 1, 1))
    c.add(back, [list(range(m))[::-1]], [[(.5 + (.5 - o[i][0] / W) * .5, o[i][1] / Hc + .5) for i in range(m)][::-1]], 'Access', (1, 1, 1))
    side = front + back; c.add(side, [[i, m + i, m + (i + 1) % m, (i + 1) % m] for i in range(m)], [[(.99, .5)] * 4] * m, 'Plain', (.92, .92, .95))
    c.build(False)
    k = [p for p in whole if p[0] > W / 2 - .057 and p[1] > Hc / 2 - .046]; k = bite + k   # from the top edge down the break, then up around the rounded corner
    if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(k, k[1:] + k[:1])) < 0: k = k[::-1]
    CX, CZ = W / 2 - .026, Hc / 2 - .020; m = len(k); c = Mesh('Corner', (CX, 0, CZ))
    front = [(p[0], -T / 2, p[1]) for p in k]; back = [(p[0], T / 2, p[1]) for p in k]
    c.add(front, [list(range(m))], [[((k[i][0] / W + .5) * .5, k[i][1] / Hc + .5) for i in range(m)]], 'AccessBit', (1, 1, 1)); c.add(back, [list(range(m))[::-1]], [[(.5 + (.5 - k[i][0] / W) * .5, k[i][1] / Hc + .5) for i in range(m)][::-1]], 'AccessBit', (1, 1, 1))
    c.add(front + back, [[i, m + i, m + (i + 1) % m, (i + 1) % m] for i in range(m)], [[(.99, .5)] * 4] * m, 'Plain', (.92, .92, .95)); c.build(False)
    # flat prints share one sheet: the photo, the postcard and the signed record. each has a front and a back
    for i, (nm, pw, ph) in enumerate((('Photo', .20, .145), ('Postcard', .215, .145), ('Memo', .165, .22))):
        g = Mesh(nm); T2 = .0014; v = [(-pw / 2, -ph / 2), (pw / 2, -ph / 2), (pw / 2, ph / 2), (-pw / 2, ph / 2)]
        g.add([(x, -T2 / 2, z) for x, z in v], [[0, 1, 2, 3]], [[(0, 0), (.5, 0), (.5, 1), (0, 1)]], 'Court' + nm, (1, 1, 1)); g.add([(x, T2 / 2, z) for x, z in v], [[3, 2, 1, 0]], [[(1, 1), (.5, 1), (.5, 0), (1, 0)]], 'Court' + nm, (1, 1, 1))
        g.add([(x, -T2 / 2, z) for x, z in v] + [(x, T2 / 2, z) for x, z in v], [[j, 4 + j, 4 + (j + 1) % 4, (j + 1) % 4] for j in range(4)], [[(0, 0)] * 4] * 4, 'Plain', (.96, .95, .92)); g.build(False)
    # the brass plaque that stood in front of the scale, on its little wooden foot
    b = Mesh('Plaque'); b.box((0, 0, .012), (.20, .115, .012), 'Brass', GILT, .004, rot=(PI / 2, 0, 0)); b.box((0, .008, -.056), (.15, .05, .02), 'Wood', DOAK, .006)
    for y, u0, d in ((-.0068, 0, 1), (.0068, .5, -1)):
        v = [(-.092 * d, y, -.040), (.092 * d, y, -.040), (.092 * d, y, .064), (-.092 * d, y, .064)]; b.add(v, [[0, 1, 2, 3]], [[(u0, 0), (u0 + .5, 0), (u0 + .5, 1), (u0, 1)]], 'CourtPlaque', (1, 1, 1))
    for q in S: b.ball((q * .088, -.006, .062), (.004, .003, .004), 'Brass', (1, .86, .5), 6)
    b.build(False)
    # torn note: printed flyer on the front, handwriting on the back
    rnd = random.Random(10); Wn, Hn = .21, .15; o = []
    for k in range(12): o.append((-Wn / 2 + Wn * k / 12, -Hn / 2 + rnd.uniform(-.002, .002)))
    for k in range(10): o.append((Wn / 2 + rnd.uniform(-.006, .006), -Hn / 2 + Hn * k / 10))
    for k in range(16): o.append((Wn / 2 - Wn * k / 16, Hn / 2 + rnd.uniform(-.010, .004) + (.006 if k % 2 else 0)))
    for k in range(10): o.append((-Wn / 2 + rnd.uniform(-.002, .002), Hn / 2 - Hn * k / 10))
    if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(o, o[1:] + o[:1])) < 0: o = o[::-1]
    p = Mesh('Note'); m = len(o); T = .0012
    front = [(q[0], -T / 2, q[1]) for q in o]; back = [(q[0], T / 2, q[1]) for q in o]
    p.add(front, [list(range(m))], [[((o[i][0] / Wn + .5) * .5, o[i][1] / Hn + .5) for i in range(m)]], 'Notice', (1, 1, 1))
    p.add(back, [list(range(m))[::-1]], [[(.5 + (.5 - o[i][0] / Wn) * .5, o[i][1] / Hn + .5) for i in range(m)][::-1]], 'Notice', (1, 1, 1))
    p.add(front + back, [[i, m + i, m + (i + 1) % m, (i + 1) % m] for i in range(m)], [[(.25, .02)] * 4] * m, 'Plain', (.96, .94, .88))
    p.build(False)


def thief():
    """the purple fog that took the scale: a grinning blob with little horns"""
    t = Mesh('Fog_Body', (0, 0, 0))
    wob = lambda p: (p[0] * (1 + .10 * math.sin(p[2] * 7 + p[0] * 3)), p[1] * (1 + .10 * math.sin(p[2] * 5 + 1)), p[2] * (1 + .06 * math.sin(p[0] * 9)))
    t.ball((0, 0, .45), (.46, .40, .44), 'Goo', (1, 1, 1), 28, fn=wob)
    for q in S:
        t.lathe((q * .22, -.02, .82), [(0, 0), (.07, 0), (.04, .12), (0, .20)], 'Goo', (1, 1, 1), 10, axis=(q * .4, 0, 1))
        t.ball((q * .44, -.06, .40), (.13, .10, .11), 'Goo', (1, 1, 1), 12)
        t.ball((q * .15, -.36, .55), (.10, .04, .12), 'Plain', (1, 1, .92), 14); t.ball((q * .13, -.385, .53), (.045, .02, .06), 'Plain', INK, 12)
    t.ball((0, -.37, .33), (.20, .04, .07), 'Plain', INK, 18, bot=-.2)
    for k in range(5): t.box((-.12 + k * .06, -.395, .37), (.035, .012, .035), 'Plain', WHITE, .006)
    t.build(False)


# ---------------------------------------------------------------- the paper cast
def standee(m, outline, y=.016):
    """kraft cardboard backing and the fold-out strut behind it"""
    for r in (.03, .018, .009, 0):
        g = grow(outline, r) if r else outline
        if not crosses(g): break
    card(m, g, y, KRAFT, 'Kraft', t=.016, rim=0, grad=.06)


def strut(m, h):
    m.box((0, .03 + .139 * h, .31 * h), (.10, .012, .68 * h), 'Kraft', KRAFT, .004, rot=(.42, 0, 0)); m.box((0, .02, .02), (.38, .10, .04), 'Kraft', (.62, .44, .28), .01)


def eyes2(m, x, z, rx, rz, y, look=(0, 0), white=WHITE, pr=.45, lid=0):
    for q in S:
        ink(m, ell(q * x, z, rx, rz, 22), y, white, t=.003, rim=.008, grad=0)
        px, pz = q * x + look[0] * rx * .45, z + look[1] * rz * .4
        dot(m, ell(px, pz, rx * pr, rz * pr * 1.1, 16), y - .004, INK)
        dot(m, ell(px + rx * pr * .35, pz + rz * pr * .4, rx * pr * .35, rz * pr * .35, 10), y - .006, (1, 1, 1))
        if lid: dot(m, [(q * x - rx * 1.1, z + rz * (1 - 2 * lid)), (q * x + rx * 1.1, z + rz * (1 - 2 * lid)), (q * x + rx * 1.1, z + rz * 1.25), (q * x - rx * 1.1, z + rz * 1.25)], y - .007, lidcol[0])
lidcol = [WHITE]


def happy(m, x, z, w, y, up=True):
    for q in S: line(m, [(q * x + w * math.cos(a), z + (1 if up else -1) * w * .7 * math.sin(a)) for a in np.linspace(.15, PI - .15, 10)], .011, y)


def brows(m, x, z, w, ang, y, thick=.012):
    for q in S: line(m, [(q * x - w * math.cos(ang) * q, z - w * math.sin(ang)), (q * x + w * math.cos(ang) * q, z + w * math.sin(ang))], thick, y)


def drop(m, x, z, s, y):
    pts = [(x, z + s * 1.6)] + [(x + s * math.cos(a), z + s * math.sin(a)) for a in np.linspace(.35, -PI - .35, 12)]
    ink(m, pts, y, SWEAT, t=.003, rim=.006, grad=0)


def blush(m, x, z, r, y): [dot(m, ell(q * x, z, r * 1.25, r * .7, 16), y, BLUSH) for q in S]


def goose():
    WH = (.98, .97, .94); BILL = (.98, .58, .12); KNOB = (.88, .40, .10)
    b = Mesh('Goose_Body')
    body = spline(sym([(0, .0), (.28, .02), (.42, .24), (.42, .55), (.31, .82), (.13, .93), (0, .95)]))
    neck = stroke([(0, .80), (.02, 1.0), (0, 1.16)], [.12, .10, .11])
    standee(b, body); standee(b, neck)
    ink(b, body, 0, WH); ink(b, neck, -.004, WH)
    for q in S: ink(b, ell(q * .13, .03, .11, .045), -.006, ORANGE)
    ink(b, stroke([(-.30, .74), (.0, .50), (.36, .26)], .065), -.010, (.86, .16, .18))
    ink(b, [(.07 + .045 * math.cos(a + PI / 2) * (1 if k % 2 == 0 else .45), .44 + .045 * math.sin(a + PI / 2) * (1 if k % 2 == 0 else .45)) for k, a in enumerate(np.linspace(0, 2 * PI, 10, endpoint=False))], -.016, (1, .85, .25), rim=.007)
    for z in (.22, .35, .48): line(b, [(-.34, z), (-.26, z - .05)], .006, -.008, (.75, .72, .70))
    strut(b, 1.4); done(b)
    h = Mesh('Goose_Head', (0, 0, 1.12))
    head = ell(0, 1.33, .23, .19, 34)
    standee(h, head, .012); ink(h, head, -.014, WH)
    for k, (x, z, a) in enumerate(((-.07, 1.50, .5), (0, 1.53, 0), (.07, 1.50, -.5))): ink(h, turn(soft([(x - .035, z - .04), (x + .035, z - .04), (x, z + .07)], 1), a, x, z), -.010, WH)
    ink(h, ell(0, 1.43, .065, .055), -.020, KNOB)
    done(h)
    def bill(m, open_=0, y=-.030):
        ink(m, spline(sym([(0, 1.30), (.10, 1.29), (.15, 1.24), (.10, 1.20), (0, 1.19)])), y, BILL, rim=.009)
        if open_:
            dot(m, ell(0, 1.17 - open_ * .3, .085, .03 + open_, 20), y + .002, (.40, .08, .10)); ink(m, spline(sym([(0, 1.13 - open_ * .55), (.09, 1.14 - open_ * .5), (.12, 1.17 - open_ * .45), (0, 1.16 - open_ * .5)])), y + .001, BILL, rim=.008)
        dot(m, ell(-.04, 1.27, .012, .008), y - .004, (.55, .25, .05)); dot(m, ell(.04, 1.27, .012, .008), y - .004, (.55, .25, .05))
    f = Mesh('Goose_Face0', (0, 0, 1.12)); happy(f, .085, 1.355, .045, -.026); brows(f, .085, 1.44, .04, -.12, -.026); bill(f, .07); blush(f, .14, 1.28, .035, -.024); done(f)
    f = Mesh('Goose_Face1', (0, 0, 1.12)); eyes2(f, .085, 1.36, .045, .055, -.026, (1, .2)); brows(f, .085, 1.43, .04, -.30, -.028); bill(f)
    line(f, [(-.06 + k * .02, 1.165 + .012 * (-1) ** k) for k in range(7)], .006, -.034); drop(f, .24, 1.42, .025, -.030); drop(f, -.23, 1.32, .02, -.030); done(f)
    f = Mesh('Goose_Face2', (0, 0, 1.12)); eyes2(f, .088, 1.37, .060, .068, -.026, (0, 0), pr=.22); brows(f, .09, 1.47, .045, -.18, -.028); bill(f, .13)
    drop(f, .25, 1.44, .028, -.030); drop(f, -.25, 1.40, .024, -.030); drop(f, .20, 1.30, .02, -.030); done(f)
    f = Mesh('Goose_Face3', (0, 0, 1.12)); eyes2(f, .085, 1.35, .045, .05, -.026, (0, -1), lid=.45); brows(f, .085, 1.42, .04, -.35, -.028); bill(f); blush(f, .13, 1.29, .04, -.024); drop(f, .23, 1.40, .022, -.030); done(f)
    f = Mesh('Goose_Face4', (0, 0, 1.12)); happy(f, .085, 1.36, .048, -.026); brows(f, .085, 1.455, .045, -.35, -.028, .014); bill(f, .10); blush(f, .14, 1.28, .04, -.024)
    for a in range(4): line(f, [(.26 + .012 * math.cos(a * PI / 2), 1.46 + .012 * math.sin(a * PI / 2)), (.26 + .045 * math.cos(a * PI / 2), 1.46 + .045 * math.sin(a * PI / 2))], .008, -.034, (1, .80, .25))
    done(f)
    f = Mesh('Goose_Face5', (0, 0, 1.12)); eyes2(f, .085, 1.36, .045, .055, -.026, (.5, 1.1)); line(f, [(-.13, 1.44), (-.05, 1.43)], .012, -.028); line(f, [(.05, 1.45), (.13, 1.48)], .012, -.028); bill(f)
    done(f)
    a = Mesh('Goose_Arm', (.30, 0, .76)); wing = spline([(.28, .80), (.44, .74), (.56, .56), (.58, .40), (.50, .36), (.42, .46), (.30, .62)])
    standee(a, wing, .010); ink(a, wing, -.012, WH)
    for k in range(3): line(a, [(.42 + k * .04, .50 - k * .02), (.50 + k * .025, .40 + k * .01)], .005, -.020, (.75, .72, .70))
    done(a)


def fox():
    FUR = (.97, .52, .18); CREAM2 = (1, .93, .80); SHIRT = TEAL; BER = (.86, .14, .32)
    b = Mesh('Fox_Body')
    body = spline(sym([(0, 0), (.25, 0), (.30, .30), (.32, .62), (.24, .86), (.10, .94), (0, .95)]))
    tail = spline([(-.22, .20), (-.46, .24), (-.62, .44), (-.60, .66), (-.50, .72), (-.48, .56), (-.38, .40), (-.22, .38)])
    tube = rect(-.10, .98, .12, .86, .02); tube = turn(tube, -.62, -.10, .98)
    standee(b, body); standee(b, tail); standee(b, tube)
    ink(b, tube, .004, (.74, .55, .34)); ink(b, turn(rect(-.10, 1.42, .14, .08, .02), -.62, -.10, .98), .002, BER)
    ink(b, tail, .002, FUR); ink(b, spline([(-.60, .62), (-.62, .70), (-.52, .73), (-.50, .64)]), -.002, WHITE)
    ink(b, body, 0, SHIRT)
    apron = spline(sym([(0, .02), (.22, .03), (.24, .52), (.17, .68), (0, .69)]))
    ink(b, apron, -.006, CREAM2)
    for q in S: line(b, [(q * .16, .66), (q * .13, .90)], .016, -.008, CREAM2)
    for x, z, r in ((-.10, .45, .05), (.12, .30, .035), (-.02, .18, .03), (.15, .55, .025), (-.15, .22, .022)): ink(b, puffy(x, z, r, r * .9, 6, .3), -.012, MAGENTA, rim=.006)
    ink(b, ell(-.30, .40, .065, .060), -.010, MAGENTA)  # paint on the hanging paw
    line(b, [(-.32, .78), (-.34, .50)], .05, -.004, SHIRT)
    ink(b, rect(0, .70, .10, .06, .015), -.010, (.95, .82, .55))
    strut(b, 1.4); done(b)
    h = Mesh('Fox_Head', (0, 0, .94))
    head = spline(sym([(0, .96), (.16, .98), (.31, 1.06), (.34, 1.17), (.27, 1.30), (.13, 1.37), (0, 1.38)]))
    ears = [soft([(q * .09, 1.30), (q * .30, 1.24), (q * .29, 1.58)], 1) for q in S]
    for e in ears: standee(h, e, .012)
    standee(h, head, .012)
    for q, e in zip(S, ears): ink(h, e, -.010, FUR); ink(h, soft([(q * .14, 1.31), (q * .26, 1.28), (q * .26, 1.48)], 1), -.014, CREAM2, rim=0)
    ink(h, head, -.016, FUR)
    ink(h, spline(sym([(0, .97), (.15, .99), (.30, 1.07), (.20, 1.12), (.08, 1.11), (0, 1.13)])), -.020, WHITE, rim=0)
    ink(h, turn(ell(-.05, 1.40, .22, .075, 30), .22, -.05, 1.40), -.022, BER); ink(h, ell(.10, 1.47, .025, .03), -.024, BER)
    done(h)
    def nose(m, y=-.036): dot(m, ell(0, 1.10, .032, .022), y, INK); line(m, [(0, 1.085), (0, 1.06)], .005, y)
    f = Mesh('Fox_Face0', (0, 0, .94)); happy(f, .10, 1.18, .045, -.030); nose(f)
    line(f, [(-.05, 1.05), (-.025, 1.035), (0, 1.05), (.025, 1.035), (.05, 1.05)], .006, -.036); blush(f, .19, 1.10, .035, -.028); done(f)
    lidcol[0] = FUR
    f = Mesh('Fox_Face1', (0, 0, .94)); eyes2(f, .10, 1.18, .05, .055, -.030, (-.6, 0), lid=.48); brows(f, .10, 1.26, .045, .28, -.034); nose(f); line(f, [(-.045, 1.045), (.045, 1.035)], .006, -.036); done(f); lidcol[0] = WHITE
    f = Mesh('Fox_Face2', (0, 0, .94)); eyes2(f, .10, 1.19, .062, .07, -.030, (0, 0), pr=.20); brows(f, .10, 1.29, .05, -.15, -.034); nose(f)
    ink(f, ell(0, 1.02, .04, .05, 18), -.036, (.40, .06, .12), t=.003, rim=.006, grad=0); drop(f, .30, 1.30, .028, -.034); drop(f, -.28, 1.22, .022, -.034); done(f)
    f = Mesh('Fox_Face3', (0, 0, .94))
    for q in S: line(f, [(q * .10 + .045 * (k / 22) * math.cos(k * .62), 1.19 + .045 * (k / 22) * math.sin(k * .62)) for k in range(23)], .006, -.032)
    brows(f, .10, 1.28, .055, .55, -.034, .015); nose(f)
    mouth = [(-.11, 1.06), (.11, 1.06), (.08, .98), (0, .95), (-.08, .98)]
    ink(f, mouth, -.036, (.40, .06, .12), t=.003, rim=.006, grad=0)
    dot(f, [(-.10, 1.055), (-.07, 1.025), (-.045, 1.055), (-.02, 1.025), (.005, 1.055), (.03, 1.025), (.055, 1.055), (.08, 1.025), (.10, 1.055)], -.040, WHITE)
    drop(f, .31, 1.32, .03, -.034); drop(f, -.31, 1.30, .03, -.034); drop(f, .26, 1.16, .022, -.034); done(f)
    f = Mesh('Fox_Face4', (0, 0, .94)); eyes2(f, .10, 1.18, .05, .062, -.030, (0, -.3), pr=.5); brows(f, .10, 1.27, .04, -.12, -.034); nose(f)
    ink(f, ell(0, 1.035, .018, .02, 12), -.036, (.40, .06, .12), t=.003, rim=.005, grad=0); blush(f, .19, 1.10, .04, -.028); done(f)
    f = Mesh('Fox_Face5', (0, 0, .94)); eyes2(f, .10, 1.18, .052, .058, -.030, (0, .2), pr=.62); brows(f, .10, 1.275, .045, -.42, -.034); nose(f); line(f, [(-.04 + k * .016, 1.035 + .008 * (-1) ** k) for k in range(6)], .006, -.036)
    for q in S: ink(f, ell(q * .145, 1.115, .018, .026, 12), -.038, SWEAT, t=.003, rim=.005, grad=0)
    blush(f, .20, 1.09, .035, -.028); done(f)
    lidcol[0] = FUR
    f = Mesh('Fox_Face6', (0, 0, .94)); eyes2(f, .10, 1.18, .05, .052, -.030, (0, -.1), lid=.36, pr=.5); brows(f, .10, 1.255, .045, .02, -.034); nose(f); line(f, [(-.035, 1.04), (.035, 1.04)], .006, -.036); done(f); lidcol[0] = WHITE
    f = Mesh('Fox_Face7', (0, 0, .94)); eyes2(f, .10, 1.185, .05, .06, -.030, (0, .1), pr=.55); brows(f, .10, 1.28, .042, -.10, -.034); nose(f)
    ink(f, spline(sym([(0, 1.055), (.075, 1.062), (.06, 1.01), (0, .985)])), -.036, (.40, .06, .12), t=.003, rim=.006, grad=0); blush(f, .19, 1.10, .04, -.028); done(f)
    a = Mesh('Fox_Arm', (.27, 0, .80)); arm = stroke([(.27, .80), (.44, .66), (.53, .80)], .052)
    standee(a, arm, .010); ink(a, arm, -.012, SHIRT)
    ink(a, ell(.54, .84, .055, .055), -.016, MAGENTA); line(a, [(.53, .80), (.63, 1.10)], .012, -.014, (.60, .40, .20)); ink(a, soft([(.615, 1.08), (.655, 1.09), (.66, 1.18), (.64, 1.20)], 1), -.016, MAGENTA, rim=.006)
    done(a)
    # the fog disguise clinging to her, and three stages of cracks
    v = Mesh('Fox_Veil')
    for x, z, rx, rz, nn in ((-.30, .80, .18, .14, 7), (.30, .84, .16, .13, 7), (0, .16, .36, .14, 9), (-.30, .46, .12, .16, 6), (.32, .50, .12, .16, 6), (.24, 1.34, .10, .10, 6), (-.26, 1.36, .10, .09, 6)):
        card(v, puffy(x, z, rx, rz, nn, .22), -.050, (1, 1, 1), 'Goo', t=.004, rim=0, grad=0)
    done(v)
    for k in range(3):
        c = Mesh(f'Fox_Crack{k}')
        paths = [[(-.40, .86), (-.31, .80), (-.27, .86), (-.20, .78)], [(.18, .82), (.27, .88), (.30, .80), (.40, .86)], [(-.24, .18), (-.10, .10), (0, .18), (.12, .10), (.26, .17)],
                 [(-.34, .50), (-.28, .44), (-.32, .38)], [(.30, .56), (.36, .48), (.31, .42)], [(.20, 1.32), (.27, 1.38), (.30, 1.30)]][:2 * k + 2]
        for p in paths: line(c, p, .007, -.058, (1, .85, 1.0))
        done(c)


def eagle():
    SUIT = (.30, .12, .28); BROWN = (.40, .24, .14); WH = (.98, .97, .95); BEAK = (.98, .74, .16)
    b = Mesh('Eagle_Body')
    body = spline(sym([(0, 0), (.30, 0), (.34, .40), (.37, .82), (.28, 1.02), (.10, 1.08), (0, 1.08)]))
    standee(b, body); ink(b, body, 0, SUIT)
    ink(b, sym([(0, .62), (.16, .98), (.06, 1.06), (0, 1.03)]), -.006, WH)
    for q in S: ink(b, [(q * .03, .62), (q * .17, .99), (q * .26, .96), (q * .12, .55)], -.008, (.22, .08, .20))
    ink(b, puffy(0, .92, .09, .08, 6, .25), -.012, GILT, rim=.007); ink(b, soft([(-.04, .86), (.04, .86), (.06, .72), (0, .68), (-.06, .72)], 1), -.012, GILT, rim=.007)
    for q in S: ink(b, spline([(q * .24, 1.00), (q * .40, .96), (q * .44, .82), (q * .34, .86)]), -.004, BROWN)
    strut(b, 1.6); done(b)
    h = Mesh('Eagle_Head', (0, 0, 1.06))
    head = spline(sym([(0, 1.03), (.17, 1.05), (.25, 1.17), (.23, 1.33), (.12, 1.43), (0, 1.45)]))
    crest = spline([(-.18, 1.36), (.05, 1.47), (.30, 1.50), (.48, 1.44), (.34, 1.40), (.42, 1.34), (.26, 1.34), (.30, 1.27), (.18, 1.30)])
    standee(h, crest, .014); standee(h, head, .012)
    ink(h, crest, -.008, WH); ink(h, head, -.014, WH)
    for k in range(3): line(h, [(.18 + k * .07, 1.40 - k * .01), (.27 + k * .07, 1.42 - k * .02)], .005, -.016, (.80, .78, .80))
    done(h)
    def beak(m, open_=0, y=-.030):
        ink(m, spline(sym([(0, 1.24), (.075, 1.23), (.07, 1.15), (.03, 1.10), (0, 1.07)])), y, BEAK, rim=.009)
        dot(m, spline([(-.02, 1.09), (.02, 1.09), (0, 1.06)], 3), y - .003, (.35, .22, .10))
        if open_: dot(m, ell(0, 1.10 - open_, .05, .03, 16), y + .002, (.40, .06, .10)); ink(m, spline(sym([(0, 1.06 - open_ * 1.6), (.05, 1.07 - open_ * 1.5), (.045, 1.10 - open_ * 1.2), (0, 1.09 - open_ * 1.4)])), y + .001, BEAK, rim=.008)
    def irises(m, look, pr, lid, y=-.026):
        lidcol[0] = WH; eyes2(m, .09, 1.30, .048, .045, y, look, (1, .86, .30), pr, lid); lidcol[0] = WHITE
    f = Mesh('Eagle_Face0', (0, 0, 1.06)); irises(f, (-.5, 0), .5, .45); line(f, [(-.15, 1.355), (-.04, 1.33)], .013, -.034); line(f, [(.04, 1.34), (.15, 1.39)], .013, -.034); beak(f)
    line(f, [(.075, 1.13), (.12, 1.15)], .006, -.034); done(f)
    f = Mesh('Eagle_Face1', (0, 0, 1.06)); irises(f, (0, 0), .25, 0); brows(f, .09, 1.39, .05, -.18, -.034, .013); beak(f, .05); drop(f, .26, 1.36, .03, -.034); drop(f, -.25, 1.30, .025, -.034); drop(f, .22, 1.22, .02, -.034); done(f)
    f = Mesh('Eagle_Face2', (0, 0, 1.06)); irises(f, (0, 0), .4, .25); brows(f, .09, 1.34, .06, .55, -.034, .016); beak(f)
    for a in range(4): line(f, [(.15, 1.42), (.15 + .03 * math.cos(a * PI / 2 + .78), 1.42 + .03 * math.sin(a * PI / 2 + .78))], .007, -.034, (.86, .10, .16))
    done(f)
    f = Mesh('Eagle_Face3', (0, 0, 1.06)); happy(f, .09, 1.30, .045, -.030); line(f, [(-.15, 1.39), (-.05, 1.365)], .013, -.034); line(f, [(.05, 1.365), (.15, 1.39)], .013, -.034); beak(f, .035); done(f)
    f = Mesh('Eagle_Face4', (0, 0, 1.06)); irises(f, (1.1, .1), .38, 0); brows(f, .09, 1.385, .045, -.30, -.034, .012); beak(f); line(f, [(-.05 + k * .02, 1.045 + .009 * (-1) ** k) for k in range(6)], .006, -.036)
    drop(f, .25, 1.38, .028, -.034); drop(f, -.24, 1.34, .022, -.034); done(f)
    f = Mesh('Eagle_Face5', (0, 0, 1.06))     # the fog looks out of him: glowing violet eyes in a shadow
    dot(f, spline(sym([(0, 1.235), (.16, 1.23), (.215, 1.31), (.16, 1.39), (0, 1.38)])), -.024, (.24, .10, .34))
    for q in S: ink(f, [(q * .035, 1.285), (q * .155, 1.335), (q * .15, 1.27), (q * .08, 1.258)], -.030, (.86, .50, 1.0), t=.003, rim=.006, grad=0); dot(f, ell(q * .10, 1.29, .012, .016), -.036, (1, .95, 1))
    beak(f, .05)
    for q in S: line(f, [(q * .06, 1.13), (q * .11, 1.16), (q * .13, 1.20)], .007, -.034, (.55, .28, .75))
    done(f)
    f = Mesh('Eagle_Face6', (0, 0, 1.06)); irises(f, (0, -.6), .58, .30); brows(f, .09, 1.375, .045, -.32, -.034, .010); beak(f); blush(f, .15, 1.21, .03, -.028); done(f)
    f = Mesh('Eagle_Face7', (0, 0, 1.06))
    for q in S: ink(f, ell(q * .09, 1.305, .065, .072, 22), -.026, (1, .97, .90), t=.003, rim=.008, grad=0); line(f, [(q * .09 + .05 * (k / 22) * math.cos(k * .62), 1.305 + .055 * (k / 22) * math.sin(k * .62)) for k in range(23)], .007, -.032)
    brows(f, .09, 1.42, .055, -.42, -.034, .015); beak(f, .085)
    for x, z, s in ((.27, 1.40, .032), (-.27, 1.38, .03), (.24, 1.24, .024), (-.23, 1.22, .024)): drop(f, x, z, s, -.034)
    done(f)
    # spread wings for the great flying excuse
    for q, n in ((-1, 'L'), (1, 'R')):
        g = Mesh('Eagle_Wing' + n, (q * .28, 0, .90)); P = [(.24, .98), (.44, 1.14), (.72, 1.26), (1.02, 1.28), (.96, 1.16), (1.04, 1.08), (.92, 1.00), (.94, .88), (.78, .86), (.74, .74), (.60, .78), (.48, .70), (.34, .76), (.24, .80)]
        wing = [(q * x, z) for x, z in P]; standee(g, wing, .012); ink(g, wing, -.006, BROWN)
        ink(g, [(q * x, z) for x, z in ((.28, .96), (.46, 1.08), (.70, 1.17), (.66, 1.02), (.44, .92))], -.012, (.56, .36, .22), rim=.007)
        for a, b in (((.62, .84), (.66, .98)), ((.80, .92), (.80, 1.06)), ((.94, 1.06), (.90, 1.14)), ((.48, .78), (.52, .92))): line(g, [(q * a[0], a[1]), (q * b[0], b[1])], .007, -.016, (.24, .13, .08))
        done(g)
    # fog that crawls out of his collar, and the cracks in his composure
    v = Mesh('Eagle_Veil')
    for x, z, rx, rz, nn in ((-.20, 1.02, .15, .10, 7), (.20, 1.03, .15, .10, 7), (0, .98, .12, .08, 6), (-.34, .74, .10, .16, 6), (.35, .66, .10, .16, 6), (.02, .12, .34, .12, 9)): card(v, puffy(x, z, rx, rz, nn, .22), -.050, (1, 1, 1), 'Goo', t=.004, rim=0, grad=0)
    done(v)
    a = Mesh('Eagle_Arm', (.30, 0, .92)); arm = stroke([(.30, .92), (.50, .84), (.64, .86)], .055)
    standee(a, arm, .010); ink(a, arm, -.012, SUIT); ink(a, soft([(.62, .82), (.80, .86), (.83, .89), (.66, .92)], 1), -.016, BROWN); ink(a, soft([(.63, .88), (.76, .93), (.74, .95), (.62, .92)], 1), -.018, BROWN)
    ink(a, rect(.62, .87, .06, .10, .01), -.014, WH, rim=.006); done(a)


def judge():
    ROBE = (.10, .09, .13); SKIN = (.50, .70, .36); SHELL = (.52, .40, .20); WIG = (.99, .97, .93)
    b = Mesh('Judge_Body')
    body = spline(sym([(0, 0), (.36, 0), (.40, .50), (.38, .84), (.24, 1.00), (0, 1.02)]))
    shell = ell(0, .88, .46, .32, 36)
    standee(b, shell); standee(b, body)
    ink(b, shell, .004, SHELL)
    for x, z in ((-.24, .96), (0, 1.06), (.24, .96), (-.32, .78), (.32, .78)): line(b, [(x + .08 * math.cos(a), z + .08 * math.sin(a)) for a in np.linspace(0, 2 * PI, 7)], .006, -.002, (.30, .22, .10))
    ink(b, body, 0, ROBE)
    for q in S: ink(b, soft([(0, .98), (q * .10, .96), (q * .07, .76), (q * .02, .80)], 1), -.008, WHITE)
    for k in range(4): line(b, [(-.30 + k * .04, .10), (-.28 + k * .035, .70)], .006, -.004, (.18, .16, .22))
    strut(b, 1.5); done(b)
    h = Mesh('Judge_Head', (0, 0, .98))
    head = ell(0, 1.20, .21, .20, 34)
    curls = [ell(x, z, r, r, 18) for x, z, r in ((-.23, 1.16, .075), (.23, 1.16, .075), (-.22, 1.30, .08), (.22, 1.30, .08), (-.13, 1.40, .08), (.13, 1.40, .08), (0, 1.44, .085), (-.24, 1.03, .065), (.24, 1.03, .065))]
    for c in curls: standee(h, c, .014)
    standee(h, head, .012)
    for c in curls[:2] + curls[7:]: ink(h, c, -.008, WIG)
    ink(h, head, -.014, SKIN)
    for c in curls[2:7]: ink(h, c, -.018, WIG)
    for q in S: line(h, [(q * .095 + .062 * math.cos(a), 1.22 + .058 * math.sin(a)) for a in np.linspace(0, 2 * PI, 20)], .008, -.040, (.75, .55, .20))
    line(h, [(-.035, 1.225), (.035, 1.225)], .006, -.040, (.75, .55, .20))
    done(h)
    lidcol[0] = SKIN
    f = Mesh('Judge_Face0', (0, 0, .98)); eyes2(f, .095, 1.22, .035, .038, -.030, (0, -.3), lid=.55); line(f, [(-.06, 1.10), (0, 1.09), (.06, 1.10)], .007, -.034); done(f)
    f = Mesh('Judge_Face1', (0, 0, .98)); eyes2(f, .095, 1.225, .05, .055, -.030, (0, 0), pr=.28); brows(f, .095, 1.31, .04, -.15, -.034); ink(f, ell(0, 1.09, .03, .04, 16), -.034, (.36, .10, .12), t=.003, rim=.005, grad=0); done(f)
    f = Mesh('Judge_Face2', (0, 0, .98)); eyes2(f, .095, 1.215, .035, .036, -.030, (0, 0), lid=.25); brows(f, .095, 1.28, .05, .45, -.034, .014); line(f, [(-.06, 1.09), (0, 1.105), (.06, 1.09)], .007, -.034); done(f)
    f = Mesh('Judge_Face3', (0, 0, .98)); happy(f, .095, 1.215, .036, -.030); line(f, [(.07 * math.cos(a), 1.125 + .045 * math.sin(a)) for a in np.linspace(PI + .3, 2 * PI - .3, 10)], .008, -.034); blush(f, .14, 1.13, .028, -.028); done(f)
    f = Mesh('Judge_Face4', (0, 0, .98)); eyes2(f, .095, 1.22, .035, .038, -.030, (.4, 1.2), lid=.2); line(f, [(-.14, 1.29), (-.06, 1.30)], .010, -.034); line(f, [(.05, 1.31), (.13, 1.335)], .010, -.034); line(f, [(-.03, 1.095), (.04, 1.105)], .008, -.034); done(f)
    lidcol[0] = WHITE
    a = Mesh('Judge_Arm', (.30, 0, .82)); arm = stroke([(.30, .82), (.46, .70), (.56, .78)], .06)
    gav = [rect(.60, .92, .035, .32, .01), turn(rect(.60, 1.10, .22, .09, .02), 0, .60, 1.10)]
    for g in gav: standee(a, g, .010)
    standee(a, arm, .010); ink(a, arm, -.012, ROBE); ink(a, ell(.57, .80, .055, .05), -.016, SKIN)
    ink(a, gav[0], -.010, (.42, .24, .12)); ink(a, gav[1], -.018, (.60, .38, .18)); line(a, [(.54, 1.10), (.66, 1.10)], .008, -.024, GILT)
    done(a)


def ali():
    GREY = (.62, .62, .66); DARKG = (.20, .19, .24); HOOD = (.98, .76, .24); WH = (.97, .96, .95)
    b = Mesh('Ali_Body')
    body = spline(sym([(0, 0), (.26, 0), (.30, .30), (.30, .58), (.22, .74), (0, .78)]))
    tail = stroke([(.24, .16), (.46, .22), (.58, .40), (.58, .60)], [.07, .09, .09, .07])
    standee(b, tail); standee(b, body)
    ink(b, tail, .002, GREY)
    for k in range(3): t = (k + .6) / 4; p = Vector((.24, .16)).lerp(Vector((.58, .55)), t); dot(b, ell(p.x + .02, p.y, .07, .03), -.002, DARKG)
    ink(b, body, 0, HOOD); ink(b, rect(0, .26, .30, .14, .03), -.006, (.92, .64, .16))
    for q in S: line(b, [(q * .05, .74), (q * .06, .58)], .006, -.008, WH)
    strut(b, 1.1); done(b)
    h = Mesh('Ali_Head', (0, 0, .76))
    head = spline(sym([(0, .76), (.20, .78), (.32, .88), (.30, 1.02), (.18, 1.10), (0, 1.12)]))
    ears = [ell(q * .22, 1.10, .08, .08, 18) for q in S]
    for e in ears: standee(h, e, .012)
    standee(h, head, .012)
    for q, e in zip(S, ears): ink(h, e, -.010, GREY); dot(h, ell(q * .22, 1.10, .045, .045, 14), -.014, DARKG)
    ink(h, head, -.016, GREY)
    ink(h, spline(sym([(0, .90), (.12, .90), (.26, .95), (.30, 1.0), (.20, 1.02), (.08, .98), (0, .99)])), -.020, DARKG, rim=0)
    ink(h, spline(sym([(0, .78), (.12, .80), (.15, .87), (0, .90)])), -.022, WH, rim=0)
    dot(h, ell(0, .895, .035, .025), -.026, INK)
    done(h)
    lidcol[0] = DARKG
    f = Mesh('Ali_Face0', (0, 0, .76)); happy(f, .12, .97, .04, -.030, False); line(f, [(-.03, .83), (.03, .83)], .005, -.032)
    ink(f, ell(.06, .815, .022, .022, 12), -.034, SWEAT, t=.003, rim=.005, grad=0); done(f)
    f = Mesh('Ali_Face1', (0, 0, .76)); eyes2(f, .12, .97, .042, .048, -.030, (0, -.2)); brows(f, .12, 1.04, .035, -.4, -.032)
    line(f, [(-.04 + k * .016, .825 + .008 * (-1) ** k) for k in range(6)], .005, -.032); drop(f, .28, 1.0, .022, -.034); done(f)
    f = Mesh('Ali_Face2', (0, 0, .76)); happy(f, .12, .96, .045, -.030)
    ink(f, spline(sym([(0, .85), (.06, .845), (.05, .81), (0, .80)])), -.032, (.45, .08, .12), t=.003, rim=.005, grad=0); blush(f, .20, .90, .035, -.028); done(f)
    f = Mesh('Ali_Face3', (0, 0, .76)); happy(f, .12, .975, .04, -.030, False)
    for q in S: line(f, [(q * .12, .955), (q * .13, .86), (q * .12, .80)], .014, -.034, SWEAT)
    ink(f, ell(0, .82, .05, .03, 16), -.034, (.45, .08, .12), t=.003, rim=.005, grad=0); done(f)
    f = Mesh('Ali_Face4', (0, 0, .76)); eyes2(f, .12, .97, .042, .048, -.030, (.3, 1.2)); line(f, [(-.16, 1.045), (-.08, 1.04)], .010, -.032); line(f, [(.08, 1.055), (.16, 1.075)], .010, -.032); line(f, [(-.02, .825), (.035, .835)], .006, -.032); done(f)
    f = Mesh('Ali_Face5', (0, 0, .76)); eyes2(f, .12, .975, .052, .06, -.030, (0, 0), pr=.26); brows(f, .12, 1.065, .036, -.2, -.032); ink(f, ell(0, .82, .035, .042, 16), -.034, (.45, .08, .12), t=.003, rim=.005, grad=0); done(f)
    lidcol[0] = WHITE


def crowd():
    kinds = ('cat', 'rabbit', 'bear', 'dog', 'owl', 'sheep')
    for i, k in enumerate(kinds):
        m = Mesh(f'Crowd{i}')
        sh = ell(0, .16, .30, .22, 30); hd = ell(0, .52, .20, .18, 30)
        ears = {'cat': [soft([(q * .06, .64), (q * .19, .60), (q * .17, .80)], 1) for q in S], 'rabbit': [ell(q * .08, .82, .045, .17, 18) for q in S], 'bear': [ell(q * .15, .66, .065, .065, 16) for q in S],
                'dog': [turn(ell(q * .19, .55, .05, .12, 16), q * .4, q * .19, .62) for q in S], 'owl': [soft([(q * .08, .64), (q * .18, .62), (q * .18, .76)], 1) for q in S], 'sheep': [puffy(0, .60, .23, .14, 9, .25)]}[k]
        for e in ears: standee(m, e, .012)
        standee(m, sh); standee(m, hd)
        for e in ears: ink(m, e, -.004, (1, 1, 1), mat='Fur')
        ink(m, sh, 0, (1, 1, 1), mat='Coat'); ink(m, hd, -.008, (1, 1, 1), mat='Fur')
        if k == 'sheep': dot(m, ell(0, .50, .13, .12), -.014, (.30, .26, .26))
        y = -.016
        if k == 'owl':
            for q in S: ink(m, ell(q * .075, .54, .06, .06), y, WHITE, t=.003, rim=.006, grad=0); dot(m, ell(q * .075, .54, .028, .03), y - .004, INK)
            ink(m, soft([(-.025, .49), (.025, .49), (0, .44)], 1), y, ORANGE, t=.003, rim=.005, grad=0)
        else:
            for q in S: dot(m, ell(q * .07, .54, .022, .03), y, INK)
            line(m, [(-.03, .46), (0, .445), (.03, .46)], .005, y)
        for q in S: dot(m, ell(q * .13, .47, .03, .018), y + .002, BLUSH)
        done(m)


if sys.argv[-1] == 'cast': goose(); fox(); eagle(); judge(); ali(); crowd(); finish('Cast')
else: room(); props(); finish('Court')
print('COURT DONE', sys.argv[-1])
