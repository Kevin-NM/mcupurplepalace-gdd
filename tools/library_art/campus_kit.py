# Architecture helpers for the campus. Everything is built in world coordinates (x east, y north, z up) through a stack of local frames whose front faces -y.
import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import campus_map as cm
S = (-1, 1); REG = json.load(open('campus/signs.json')); COL255 = {int(k): v for k, v in json.load(open('campus/colours.json')).items()}
lin = lambda c: tuple((v / 255) ** 2.2 for v in c)                                              # sRGB print colours to linear vertex colours
COL = {k: lin(v) for k, v in COL255.items()}
WHITE = (.90, .88, .82); CRM = (.86, .74, .55); STONE = (.62, .58, .52); NAVY = (.035, .06, .14); BRK = (1.0, .62, .50); REDP = (.70, .07, .07); YEL = (.96, .62, .10); TEALC = (.03, .28, .28); LEAFC = (.16, .42, .12); WOODY = (.62, .36, .18); STEELC = (.55, .58, .64); PINKC = (.92, .36, .46); SKYC = (.24, .58, .82); ORG = (.92, .34, .08)
def cl(c, k): return tuple(min(1.6, v * k) for v in c)
def mixc(a, b, t): t = min(1, max(0, t)); return tuple(p + (q - p) * t for p, q in zip(a, b))
def ramp(lo, hi, z0, z1): return lambda p: mixc(lo, hi, (p[2] - z0) / (z1 - z0))
HITS = []; FRAME = [0.0]


class Mesh(Mesh):
    ang = 0.
    def add(s, v, f, uv, mat, col):
        """the campus shader draws both sides, so a sheet listed twice would only flicker"""
        seen = set(); keep = [k for k, q in enumerate(f) if (t := frozenset(q)) not in seen and not seen.add(t)]
        super().add(v, [f[k] for k in keep], [uv[k] for k in keep], mat, col)
    def go(s, pos, yaw=0.):
        s.xf.append(place(pos, yaw)); s.angs = getattr(s, 'angs', []) + [yaw]; return s
    def back(s): s.xf.pop(); s.angs.pop()
    def hit(s, c, w, d, h, yaw=0., tilt=0., soft=0):
        """a box collider, c = middle of its base in the current frame"""
        p = s.map((c[0], c[1], c[2])); a = sum(getattr(s, 'angs', [])) + yaw
        HITS.append(dict(x=round(p[0], 3), y=round(p[2] + h / 2, 3), z=round(p[1], 3), w=round(w, 3), d=round(d, 3), h=round(h, 3), yaw=round(-math.degrees(a), 2), tilt=tilt, soft=soft, r=0))
    def post(s, c, r, h):
        p = s.map(c); HITS.append(dict(x=round(p[0], 3), y=round(p[2] + h / 2, 3), z=round(p[1], 3), w=0, d=0, h=round(h, 3), yaw=0, tilt=0, soft=0, r=round(r, 3)))
    # ---- shapes
    def wall(s, x0, x1, y0, y1, z0, z1, mat='Plaster', col=WHITE, bev=.04, den=.32): s.box(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), (abs(x1 - x0), abs(y1 - y0), abs(z1 - z0)), mat, col, bev, None, den)
    def quad(s, a, b, c, d, mat, col, uv=((0, 0), (1, 0), (1, 1), (0, 1))): s.add([a, b, c, d], [[0, 1, 2, 3]], [list(uv)], mat, col)
    def sign(s, name, c, w, h=None, col=(1, 1, 1), back=NAVY, t=.10, mat='CampSign'):
        """an atlas print facing -y, on a thin board"""
        u, v, du, dv = REG[name]; h = h or w * dv / du; x, y, z = c; e = .0004
        if t: s.box((x, y + t / 2 + .012, z), (w + .06, t, h + .06), 'Plain', back, .02)
        s.quad((x - w / 2, y, z - h / 2), (x + w / 2, y, z - h / 2), (x + w / 2, y, z + h / 2), (x - w / 2, y, z + h / 2), mat, col, ((u + e, v + e), (u + du - e, v + e), (u + du - e, v + dv - e), (u + e, v + dv - e)))
    def disc(s, name, c, r, col=(1, 1, 1), rim=None, n=32, t=.16):
        u, v, du, dv = REG[name]; x, y, z = c; P = [(x + r * math.cos(2 * PI * k / n), y, z + r * math.sin(2 * PI * k / n)) for k in range(n)]
        s.add([(x, y, z)] + P, [[0, 1 + k, 1 + (k + 1) % n] for k in range(n)], [[(u + du / 2, v + dv / 2)] + [(u + du * (.5 + .497 * math.cos(2 * PI * q / n)), v + dv * (.5 + .497 * math.sin(2 * PI * q / n))) for q in (k, k + 1)] for k in range(n)], 'CampSign', col)
        s.lathe((x, y + t + .01, z), [(0, 0), (r * 1.02, 0), (r * 1.10, .03), (r * 1.10, t), (r * 1.0, t + .03), (r * .99, t - .02)], 'Brass', rim or GOLD, n, (0, -1, 0))
    def cyl(s, c, r, h, mat='Plain', col=WHITE, n=16, top=None, b=.03): top = r if top is None else top; s.lathe(c, [(0, 0), (r - b, 0), (r, b), (top, h - b), (top - b, h), (0, h)], mat, col, n)
    def arch(s, x, y, z0, w, h, t=.18, dep=.24, mat='Plain', col=CRM, n=12, feet=True):
        """a round-headed frame that faces -y"""
        r = w / 2; k = h - r; pts = ([(x - r, z0)] if feet else []) + [(x - r * math.cos(PI * i / n), z0 + k + r * math.sin(PI * i / n)) for i in range(n + 1)] + ([(x + r, z0)] if feet else [])
        c = Vector((x, z0 + k * .5)); v = []; m = len(pts)
        for px, pz in pts:
            dx, dz = (px - x), max(0, pz - z0 - k); L = math.hypot(dx, dz) or 1; ox, oz = px + dx / L * t, pz + dz / L * t; v += [(px, y, pz), (ox, y, oz), (ox, y + dep, oz), (px, y + dep, pz)]
        f = []
        for i in range(m - 1):
            for a, b in ((0, 1), (1, 2), (3, 0)): f.append([4 * i + a, 4 * i + b, 4 * i + 4 + b, 4 * i + 4 + a])
        s.add(v, f, [[(v[q][0] * .3, v[q][2] * .3) for q in g] for g in f], mat, col)
    def archfill(s, x, y, z0, w, h, mat, col, n=12, uvs=None):
        r = w / 2; k = h - r; P = [(x - r, y, z0), (x + r, y, z0)] + [(x + r * math.cos(PI * i / n), y, z0 + k + r * math.sin(PI * i / n)) for i in range(n + 1)]; s.add(P, [list(range(len(P)))], [[((p[0] - x) / w + .5, (p[2] - z0) / h) for p in P]], mat, col)
    def window(s, u, z, w, h, fr=CRM, warm=None, mull=(1, 1), sill=True, arch=False, y=0., t=.10):
        """on a wall whose surface is y = 0; the glass knows its own evening colour"""
        q = random.random(); warm = warm or mixc((1, .62, .24), (1, .80, .46), q); y0 = y - .02
        if arch: s.archfill(u, y0, z - h / 2, w, h, 'CampWin', warm); s.arch(u, y - .14, z - h / 2, w, h, t, .18, 'Plain', fr)
        else:
            s.quad((u - w / 2, y0, z - h / 2), (u + w / 2, y0, z - h / 2), (u + w / 2, y0, z + h / 2), (u - w / 2, y0, z + h / 2), 'CampWin', warm)
            for q in S: s.box((u + q * (w / 2 + t / 2), y - .05, z), (t, .20, h + t * 2), 'Plain', fr, .02)
            s.box((u, y - .05, z + h / 2 + t / 2), (w + t * 2, .22, t), 'Plain', fr, .02)
        for k in range(1, mull[0] + 1): s.box((u - w / 2 + w * k / (mull[0] + 1), y - .045, z - (w * .10 if arch else 0)), (.055, .09, h * (.80 if arch else 1)), 'Plain', fr, .01)
        for k in range(1, mull[1] + 1): s.box((u, y - .045, z - h / 2 + h * k / (mull[1] + 1)), (w, .08, .055), 'Plain', fr, .01)
        if sill: s.box((u, y - .13, z - h / 2 - .07), (w + .34, .34, .11), 'Plain', cl(fr, .92), .03)
    def sides(s, w, d, y=0.):
        """walks round a box: yields (k, width) with the frame set to that wall. 0 front, 1 right, 2 back, 3 left"""
        for k, (p, a, L) in enumerate((((0, -d / 2, y), 0, w), ((w / 2, 0, y), PI / 2, d), ((0, d / 2, y), PI, w), ((-w / 2, 0, y), -PI / 2, d))): s.go(p, a); yield k, L; s.back()
    def ring4(s, w, d, z, h, out=.15, t=.3, mat='Plain', col=CRM, bev=.03):
        """a band round the building"""
        for q in S: s.box((0, q * (d / 2 + out - t / 2), z + h / 2), (w + 2 * out, t, h), mat, col, bev); s.box((q * (w / 2 + out - t / 2), 0, z + h / 2), (t, d + 2 * out - 2 * t, h), mat, col, bev)
    def awning(s, u, z, w, dep=1.5, drop=.55, a=REDP, b=WHITE, n=None, y=0.):
        n = n or max(4, int(w / .5)); k = w / n
        for i in range(n):
            x0 = u - w / 2 + k * i; c = a if i % 2 == 0 else b; P = [(x0, y, z), (x0 + k, y, z), (x0 + k, y - dep * .5, z - drop * .42), (x0, y - dep * .5, z - drop * .42), (x0 + k, y - dep, z - drop), (x0, y - dep, z - drop)]
            s.add(P, [[3, 2, 1, 0], [5, 4, 2, 3]], [[(.1, .1), (.3, .1), (.3, .3), (.1, .3)]] * 2, 'Cloth', c); r = k / 2; cx = x0 + r
            s.add([(cx + r * math.cos(PI + PI * q / 6), y - dep - .01, z - drop + r * 1.1 * math.sin(PI + PI * q / 6)) for q in range(7)], [list(range(7))], [[(.2, .2)] * 7], 'Cloth', cl(c, .92))
        s.box((u, y - dep, z - drop + .02), (w + .06, .07, .07), 'Plain', cl(a, .8), .02)
    def rail(s, p0, p1, h=1., col=WHITE, gap=.45, mat='Plain', t=.05, hitit=True):
        a, b = Vector(p0), Vector(p1); L = (b - a).length; n = max(1, int(L / gap)); yaw = math.atan2((b - a).y, (b - a).x)
        s.tube([a + Vector((0, 0, h)), b + Vector((0, 0, h))], t, mat, col, 8); s.tube([a + Vector((0, 0, h * .15)), b + Vector((0, 0, h * .15))], t * .7, mat, col, 6)
        for k in range(n + 1): p = a + (b - a) * k / n; s.box(p + Vector((0, 0, h / 2)), (t * .9, t * .9, h) if k % 4 else (t * 2.4, t * 2.4, h + .1), mat, col, .008, rot=(0, 0, yaw))
        if hitit: m = (a + b) / 2; s.hit((m.x, m.y, min(a.z, b.z)), L, .16, h + abs(a.z - b.z) + .2, yaw)
    def steps(s, u, y, w, n, rise=.15, run=.34, col=STONE):
        for k in range(n): s.box((u, y + run * (k + .5) , rise * (k + .5)), (w, run + .02, rise * (k + 1) if False else rise), 'Slab', cl(col, 1 - .04 * (k % 2)), .02)
    def tableset(s, x, y, a, top=ORG, shade=True, col=WHITE):
        s.go((x, y, 0), a); s.lathe((0, 0, 0), [(0, 0), (.34, 0), (.30, .06), (.06, .10), (.05, .70), (.55, .72), (.58, .75), (.55, .78), (0, .78)], 'Plain', col, 20); s.post((0, 0, 0), .55, 1.)
        for k in range(3): t = 2 * PI * k / 3 + .5; s.lathe((math.cos(t) * .98, math.sin(t) * .98, 0), [(0, 0), (.20, 0), (.16, .06), (.07, .22), (.22, .40), (.24, .46), (.20, .50), (0, .50)], 'Plain', cl(top, .9), 14); s.post((math.cos(t) * .98, math.sin(t) * .98, 0), .20, .5)
        if shade:
            s.tube([(0, 0, .7), (0, 0, 2.5)], .035, 'Wood', WOODY, 8); n = 12; v = [(0, 0, 2.75)]
            for r, z in ((.85, 2.48), (1.5, 2.14), (1.5, 1.98)): v += [(r * math.cos(2 * PI * k / n), r * math.sin(2 * PI * k / n), z) for k in range(n)]
            for k in range(n):
                j = (k + 1) % n; c = top if k % 2 == 0 else WHITE; s.add(v, [[0, 1 + k, 1 + j], [1 + k, 1 + n + k, 1 + n + j, 1 + j], [1 + n + k, 1 + 2 * n + k, 1 + 2 * n + j, 1 + n + j]], [[(.2, .2)] * 3, [(.2, .2)] * 4, [(.2, .2)] * 4], 'Cloth', c)
        s.back()
    def ac(s, x, y, z, a=0., col=(.80, .80, .78)):
        s.go((x, y, z), a); s.box((0, 0, .45), (1.1, .55, .8), 'Plain', col, .05); s.lathe((0, -.28, .47), [(0, 0), (.30, 0), (.31, .03), (.25, .04), (.24, .01), (0, .01)], 'Plain', (.25, .28, .32), 18, (0, -1, 0)); [s.box((0, -.32, .47), (.52, .02, .03), 'Plain', col, .004, rot=(0, q, 0)) for q in (0, PI / 2)]; s.back()
    def tank(s, x, y, z, r=.9, h=1.7, col=(.75, .80, .86)):
        for q in range(4): t = PI / 4 + q * PI / 2; s.tube([(x + math.cos(t) * r * .7, y + math.sin(t) * r * .7, z), (x + math.cos(t) * r * .7, y + math.sin(t) * r * .7, z + .7)], .05, 'Plain', STEELC, 6)
        s.lathe((x, y, z + .7), [(0, 0), (r, 0), (r, h * .3), (r * 1.03, h * .32), (r * 1.03, h * .36), (r, h * .38), (r, h * .7), (r * 1.03, h * .72), (r * 1.03, h * .76), (r, h * .78), (r * .8, h), (0, h * 1.12)], 'Shiny', col, 20)
    def part(s): o = s.build(False); return o
    def paper(s): o = s.build(False); o['flat'] = 1; return o


def at(i, m):
    """moves m into the frame of zone i: x along the front, -y out of the door side, z = 0 the pad"""
    q = cm.Z[i]; return m.go((q['x'], q['z'], q['y']), math.radians(180 - q['face']))
def zone(i, name=''): m = Mesh(f'Z{i:02d}{name}'); at(i, m); return m
def gadget(i, name, c):
    """a moving part: c is its pivot in the frame of the zone"""
    m = Mesh(f'Z{i:02d}_G_{name}'); at(i, m); m.p = tuple(m.map(c)); return m

def portal(m, i, w=2.5, h=3.2, y=None, x=None, frame=None, board=5.2, lift=0., canopy=True):
    """the door every zone shares: a round-headed double door in the zone colour, its emblem over it and the name on a board"""
    q = cm.Z[i]; y = -q['d'] / 2 if y is None else y; x = q['door'] if x is None else x; c = COL[i]; fr = frame or cl(c, .9)
    m.arch(x, y - .42, 0, w, h, .34, .55, 'Plain', fr); m.arch(x, y - .50, 0, w + .10, h + .05, .10, .12, 'Brass', GOLD)
    m.archfill(x, y - .05, 0, w, h, 'Plain', cl(c, .25))
    for s in S:
        m.archfill(x, y - .10, 0, w * .985, h * .985, 'Wood', cl(c, .55)) if s < 0 else None; m.box((x + s * w * .25, y - .13, .62), (w * .38, .06, .85), 'Wood', cl(c, .95), .03); m.box((x + s * w * .25, y - .17, .62), (w * .27, .04, .58), 'Wood', cl(c, .7), .02); u0, u1, z0, z1 = x + s * w * .25 - w * .15, x + s * w * .25 + w * .15, 1.22, 2.34; m.box(((u0 + u1) / 2, y - .125, (z0 + z1) / 2), (w * .36, .05, z1 - z0 + .16), 'Wood', cl(c, .95), .03); m.quad((u0, y - .16, z0), (u1, y - .16, z0), (u1, y - .16, z1), (u0, y - .16, z1), 'CampWin', (1, .70, .34))
        m.box(((u0 + u1) / 2, y - .17, (z0 + z1) / 2), (.045, .04, z1 - z0), 'Brass', GOLD, .008); m.box(((u0 + u1) / 2, y - .17, z0 + (z1 - z0) * .5), (u1 - u0, .04, .045), 'Brass', GOLD, .008); m.tube([(x + s * .13, y - .16, .95), (x + s * .13, y - .24, 1.0), (x + s * .13, y - .24, 1.45), (x + s * .13, y - .16, 1.5)], .035, 'Brass', GOLD, 8)
        m.lathe((x + s * (w / 2 + .62), y - .34, 0), [(0, 0), (.30, 0), (.32, .10), (.22, .18), (.15, .30), (.13, 2.0), (.20, 2.08), (.24, 2.2), (0, 2.2)], 'Plain', cl(fr, .9), 14); m.ball((x + s * (w / 2 + .62), y - .34, 2.46), .27, 'CampLamp', (1, .74, .36), 14); m.post((x + s * (w / 2 + .62), y - .34, 0), .3, 2.6)
    m.box((x, y - .12, h * .46), (.06, .10, h * .92), 'Plain', cl(c, .35), .01); m.box((x, y - .95, .035), (w + 1.7, 1.7, .11), 'Slab', STONE, .03); m.box((x, y - 1.0, .10), (w * .8, .95, .03), 'Rug', (1, 1, 1), .005, den=.4)
    m.disc(f'e{i}', (x, y - .72, h + .95 + lift), .78)
    if canopy: m.box((x, y - .46, h + .52 + lift), (w + 2.3, .80, .16), 'Plain', cl(fr, .8), .05); [m.tube([(x + s * (w / 2 + .9), y - .1, h + 1.6 + lift), (x + s * (w / 2 + .9), y - .8, h + .58 + lift)], .025, 'Brass', GOLD, 6) for s in S]
    if board: m.sign(f'n{i}', (x, y - .40, h + 2.25 + lift), board, back=cl(c, .3))
def veil(i, w=2.5, h=3.2, y=None, x=None):
    q = cm.Z[i]; y = -q['d'] / 2 if y is None else y; x = q['door'] if x is None else x; m = Mesh(f'Z{i:02d}_Veil'); at(i, m); m.p = tuple(m.map((x, y - .3, h / 2))); m.archfill(x, y - .30, .02, w, h, 'CampVeil', (1, 1, 1), 16); m.paper()

# ---------- what the fog leaves behind: crystals, creepers and little watching eyes ----------
def crystal(m, x, y, z, h, r, lean=(0, 0), seed=0):
    q = random.Random(seed); n = 6; a0 = q.uniform(0, 1); T = Vector((lean[0], lean[1], 1)).normalized() * h; c = Vector((x, y, z)); u = Vector((1, 0, 0)); w = T.normalized().cross(u).normalized(); u = w.cross(T.normalized())
    rg = lambda k, rr, t: c + T * t + (u * math.cos(a0 + 2 * PI * k / n) + w * math.sin(a0 + 2 * PI * k / n)) * rr
    for k in range(n):
        A = [rg(k, r * .72, -.06), rg(k + 1, r * .72, -.06), rg(k + 1, r, .55), rg(k, r, .55)]; tip = c + T * 1.0 + (u * q.uniform(-.3, .3) + w * q.uniform(-.3, .3)) * r; s = q.uniform(.75, 1.15); lo, hi = (.14, .03, .34), (.52, .20, .95)
        m.add(A, [[0, 1, 2, 3]], [[(0, 0), (1, 0), (1, .6), (0, .6)]], 'CampCrystal', [cl(lo, s), cl(lo, s), cl(hi, s), cl(hi, s)] if False else (lambda p, z0=z, s=s: cl(mixc(lo, hi, (p[2] - z0) / max(.1, h * .6)), s))); m.add([A[3], A[2], tip], [[0, 1, 2]], [[(0, .6), (1, .6), (.5, 1)]], 'CampCrystal', cl((.78, .46, 1.0), s))
def fog(i, spots, seed=1):
    """spots: (x, y, z, size). every cluster is its own object so it can shatter in its own time"""
    rnd = random.Random(seed * 31 + i)
    for k, (x, y, z, r) in enumerate(spots):
        m = Mesh(f'Z{i:02d}_Fog{k}'); at(i, m); m.p = tuple(m.map((x, y, z)))
        for j in range(5 + int(r * 2)):
            a = rnd.uniform(0, 2 * PI); d = rnd.uniform(0, .75) * r; h = r * rnd.uniform(.7, 1.5) * (1.25 - .7 * d / r); crystal(m, x + math.cos(a) * d, y + math.sin(a) * d, z, h, r * rnd.uniform(.16, .28), (math.cos(a) * .55 * d / r, math.sin(a) * .55 * d / r), rnd.random())
        for q in S: m.ball((x + q * r * .17, y - r * .82, z + r * .42), (r * .11, r * .05, r * .15), 'CampLamp', (1.0, .84, .45), 10); m.ball((x + q * r * .17, y - r * .87, z + r * .40), (r * .05, r * .03, r * .08), 'Plain', INK, 8)
        m.ball((x, y - r * .45, z + r * .34), (r * .46, r * .42, r * .40), 'CampCrystal', (.16, .05, .32), 14); m.part()
def creeper(i, k, paths, r=.10):
    """dark vines with thorns on a wall"""
    m = Mesh(f'Z{i:02d}_Fog{k}'); at(i, m); m.p = tuple(m.map(paths[0][0])); rnd = random.Random(i * 7 + k)
    for P in paths:
        P = [Vector(p) for p in P]; Q = []
        for a, b in zip(P, P[1:]): Q += [a + (b - a) * t + Vector((rnd.uniform(-.12, .12), 0, rnd.uniform(-.12, .12))) for t in (0, .34, .67)]
        Q.append(P[-1]); n = len(Q); m.tube(Q, [r * (1.1 - .85 * j / n) for j in range(n)], 'CampCrystal', (.17, .05, .34), 7)
        for j in range(1, n - 1): t = Q[j]; crystal(m, t.x, t.y, t.z, r * rnd.uniform(3, 5), r * .8, (rnd.uniform(-1, 1), -1.4, rnd.uniform(-.2, 1)), rnd.random())
    m.part()

# ---------- parts from the finished levels ----------
def bring(f, want, name, k=1., yaw=0., at_=(0, 0, 0), frame=None, sit=True, split=None, tint=None):
    """copies finished parts. frame: a Mesh whose current frame they are placed in. split: function(source name) -> own object suffix, else everything is joined.
    Returns {suffix: object}; pivots of split parts stay where the level had them."""
    with bpy.data.libraries.load(os.path.abspath(f + '.blend')) as (a, b): b.objects = [n for n in a.objects if want(n)]
    obs = [o for o in b.objects if o and o.type == 'MESH']; obs = list(dict.fromkeys(obs)); src = {o: o.name.split('.')[0] for o in obs}
    for o in obs:
        o.data = o.data.copy(); o.data.transform(Matrix.Translation(o.location)); o['pv'] = tuple(o.location); o.location = (0, 0, 0); o.modifiers.clear()
        for i, q in enumerate(o.data.materials): o.data.materials[i] = MATS[q.name.split('.')[0][3:]]
        for ul in list(o.data.uv_layers)[1:]: o.data.uv_layers.remove(ul)
    P = [v.co for o in obs for v in o.data.vertices]; lo = [min(p[i] for p in P) for i in range(3)]; hi = [max(p[i] for p in P) for i in range(3)]; c = Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2] if sit else (lo[2] + hi[2]) / 2))
    M = Matrix.Translation(at_) @ Matrix.Rotation(yaw, 4, 'Z') @ Matrix.Scale(k, 4) @ Matrix.Translation(-c)
    if frame: a = sum(getattr(frame, 'angs', [])); o0 = frame.map((0, 0, 0)); M = Matrix.Translation(o0) @ Matrix.Rotation(a, 4, 'Z') @ M
    out = {}
    for o in obs: out.setdefault(split(src[o]) if split else '', []).append(o)
    res = {}
    for suf, group_ in out.items():
        for o in group_:
            sc.collection.objects.link(o); pv = M @ Vector(o['pv']); o.data.transform(M)
            if tint:
                for d in o.data.color_attributes['Tint'].data: d.color = (*(a * b for a, b in zip(d.color[:3], tint)), d.color[3])
        for q in bpy.context.selected_objects: q.select_set(False)
        for o in group_: o.select_set(True)
        bpy.context.view_layer.objects.active = group_[0]; pv = M @ Vector(group_[0]['pv'])
        if len(group_) > 1: bpy.ops.object.join()
        o = group_[0]; o.name = name + suf; o.data.name = o.name; o.data.transform(Matrix.Translation(-pv)); o.location = pv; o['bake'] = False; o['done'] = 1; res[suf] = o; print('BRING', o.name, [round((h - l) * k, 2) for l, h in zip(lo, hi)])
    return res

def ship(name, ground=None, dist=2.6, extra=()):
    """bakes occlusion on what is new, then writes the fbx and the colliders. ground: helper objects that only cast occlusion"""
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.render.bake.target = 'VERTEX_COLORS'
    try:
        p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
        for d in p.devices: d.use = True
        sc.cycles.device = 'GPU'
    except Exception as e: print('CPU bake', e)
    w = bpy.data.worlds.new('w'); sc.world = w; w.light_settings.distance = dist; objs = [o for o in sc.objects if not o.get('ghost')]; ghosts = [o for o in sc.objects if o.get('ghost')]
    still = [o for o in objs if o.get('bake') and not o.get('flat')]; rest = [o for o in objs if o not in still]
    for o in rest: o.hide_render = not o.get('shade')                                         # moving parts do not leave marks on walls
    for o in still: bake(o)
    for o in still: o.hide_render = True
    for o in rest:
        if o.get('done') or o.get('flat'): continue
        for q in rest: q.hide_render = q is not o
        for g in ghosts: g.hide_render = True
        bake(o)
    for g in ghosts: bpy.data.objects.remove(g)
    for o in objs:
        o.hide_render = False; mi = [p.material_index for p in o.data.polygons]; used = sorted(set(mi)); ms = [o.data.materials[i] for i in used]; o.data.materials.clear()
        for q in ms: o.data.materials.append(q)
        o.data.polygons.foreach_set('material_index', [used.index(i) for i in mi])
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=name + '.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, use_mesh_modifiers=True, mesh_smooth_type='OFF', colors_type='LINEAR', bake_anim=False, path_mode='STRIP')
    bpy.ops.wm.save_as_mainfile(filepath=name + '.blend'); json.dump(HITS, open('campus/hits-' + name + '.json', 'w')); print('SHIP', name, len(objs), 'objects', sum(len(o.data.polygons) for o in objs), 'faces', len(HITS), 'hits')
def floor_ghost(m, size=60):
    """a piece of ground under the zone so walls darken where they meet it"""
    g = Mesh('ghost'); p = m.map((0, 0, 0)); g.quad((p[0] - size / 2, p[1] - size / 2, p[2]), (p[0] + size / 2, p[1] - size / 2, p[2]), (p[0] + size / 2, p[1] + size / 2, p[2]), (p[0] - size / 2, p[1] + size / 2, p[2]), 'Plain', WHITE); o = g.build(False); o['ghost'] = 1
