# Models for level 17: the exam beast, the props of the fight, the school gate and the friends who come to help.
# blender -b -P gate.py -- beast|props|stage|allies      writes <Name>.fbx into the current folder
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
S = (-1, 1); WHITE = (.93, .92, .87); PAPERC = (.98, .95, .88); VIO = (.30, .13, .66); DUSK = (.20, .09, .30); REDP = (.78, .09, .10); YEL = (.96, .70, .16); NAVY = (.07, .09, .20)
WOODY = (.86, .62, .36)
rnd = random.Random(17)
def mixc(a, b, t): return tuple(p + (q - p) * t for p, q in zip(a, b))
def shade(c, k): return tuple(min(1, v * k) for v in c)


class Paper(Mesh):
    """a mesh with loose sheets: the second uv set tells the shader how freely each corner flaps, and its rhythm"""
    def __init__(s, *a): super().__init__(*a); s.flap = {}

    def sheet(s, c, out, up, w, h, cell, col=WHITE, curl=.18, wave=.06, flap=1, nu=3, nv=4, mat='BeastPaper'):
        """c is the middle of the edge that is glued down, up points to the loose end"""
        c = Vector(c); out = Vector(out).normalized(); up = Vector(up); up = (up - out * up.dot(out)).normalized(); rt = up.cross(out); seed = rnd.random(); v = []; f = []; uv = []; fl = []
        turn = cell >= 100; cell %= 100; cu, cv = cell % 4 / 4, 1 - (cell // 4 + 1) / 4; tw = rnd.uniform(-.10, .10)
        for j in range(nv + 1):
            for i in range(nu + 1):
                a, b = i / nu, j / nv; x = (a - .5) * w * (1 + tw * b); v.append(c + rt * x + up * (b * h) + out * (curl * h * b * b + wave * math.sin(a * 5 + seed * 9) * b))
        for j in range(nv):
            for i in range(nu):
                q = [j * (nu + 1) + i, j * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i]; f.append(q)
                P = [((k % (nu + 1)) / nu, (k // (nu + 1)) / nv) for k in q]; fl.append([(b * flap, seed) for a, b in P])
                uv.append([(cu + (.006 + .238 * ((1 - a) if turn else a)), cv + (.006 + .238 * ((1 - b) if turn else b))) for a, b in P])
        n = len(s.f); s.add(v, f, uv, mat, col)
        for k, q in enumerate(fl): s.flap[n + k] = q

    def build(s, bake=False):
        o = super().build(bake); me = o.data; ul = me.uv_layers.new(name='Flap'); d = []
        for i, f in enumerate(s.f): d += s.flap.get(i) or [(0, 0)] * len(f)
        ul.data.foreach_set('uv', np.array(d, 'f').ravel()); me.uv_layers.active_index = 0; me.uv_layers[0].active_render = True
        return o


CELLS = [0] * 5 + [1] * 4 + [2] * 5 + [3] * 3 + [4] * 2 + [5] * 3 + [6] * 5 + [7] * 2 + [8] * 3 + [9] + [10] * 3 + [11] * 3 + [12] * 3 + [13] * 2 + [14] * 3 + [15] * 4


def beast():
    # ---------- body: a heap of coursework ----------
    prof = [(4.5, 0), (4.6, .9), (4.35, 2), (3.9, 3.2), (3.35, 4.4), (2.8, 5.5), (2.2, 6.5), (1.7, 7.3)]
    def R(z):
        for (a, u), (b, v) in zip(prof, prof[1:]):
            if z <= v: return a + (b - a) * (z - u) / (v - u)
        return 1.7
    b = Paper('Beast_Body', (0, 0, 0)); b.xf.append(lambda p: (p[0], p[1] * .84, p[2]))
    b.lathe((0, 0, 0), [(0, .02)] + [(r * .93, z) for r, z in prof] + [(0, 7.6)], 'BeastSkin', DUSK, 40)
    z = 7.5; row = 0
    while z > .35:
        r = R(max(0, z - .5)); w = rnd.uniform(1.15, 1.3); n = int(2 * PI * r / (w * .74)); h = 1.55
        for k in range(n):
            a = 2 * PI * (k + .5 * (row % 2) + rnd.uniform(-.12, .12)) / n; o = Vector((math.cos(a), math.sin(a), .22)); p = (math.cos(a) * r * .97, math.sin(a) * r * .97, z + rnd.uniform(-.09, .09))
            if o.y < 0 and abs(p[0]) < 1.72 and 2.5 < z < 6.35: continue                     # the hole for the heart
            t = z / 7.5; col = shade(mixc(mixc(DUSK, VIO, .72), WHITE, min(1, max(0, -.05 + t * 1.15))), rnd.uniform(.88, 1.06)); hh = min(h, z - .02)
            b.sheet(p, o, (math.cos(a) * .24 + rnd.uniform(-.10, .10), math.sin(a) * .24, -1), w * rnd.uniform(.9, 1.1), hh, rnd.choice(CELLS) + 100, col, rnd.uniform(.10, .22), .05)
        z -= .56; row += 1
    b.xf.clear(); y = -3.36 * .84
    for k in range(26):                                                                        # torn frame around the heart
        a = 2 * PI * k / 26; o = Vector((math.cos(a) * .25, -1, .12)); b.sheet((math.cos(a) * 1.18, y - .24 + .24 * math.sin(a), 4.45 + math.sin(a) * 1.40), o, (math.cos(a), 0, math.sin(a)), .62, rnd.uniform(.62, .95), rnd.choice(CELLS), shade(WHITE, rnd.uniform(.8, .95)), .30, .03, .6, 2, 2)
    b.ball((0, y + .42, 4.45), (1.42, .62, 1.66), 'BeastSkin', (.05, .01, .09), 24); b.build(False)
    # paper doors over the heart: one exam torn down the middle
    for q in S:
        n = 'LR'[q > 0]; f = Paper('Beast_Flap' + n, (q * 1.62, y - .42, 4.45)); v = []; F = []; U = []
        for j in range(9):
            for i in range(5):
                t = i / 4; x = q * 1.62 * (1 - t) + (.11 * math.sin(j * 2.3) if i == 4 else 0); zz = 2.72 + 3.46 * j / 8; v.append((x, y - .46 - .20 * math.sin(t * 1.5) - .03 * math.sin(j * 1.4 + i), zz)); U.append((.006 + .238 * (.5 + x / 3.3), .756 + .238 * j / 8))
        for j in range(8):
            for i in range(4): c = [j * 5 + i, j * 5 + i + 1, (j + 1) * 5 + i + 1, (j + 1) * 5 + i]; F.append(c if q < 0 else c[::-1])
        base = len(f.f); f.add(v, F, [[U[k] for k in c] for c in F], 'BeastPaper', (1, .97, .92))
        for k, c in enumerate(F): f.flap[base + k] = [((i % 5) / 4 * .5, .3) for i in c]
        f.build(False)
    # the heart is an alarm clock stuck at 23:59
    hp = [(16 * math.sin(t) ** 3 / 17, (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 17 + .12) for t in np.linspace(0, 2 * PI, 49)[:-1]]; hp = [(-x * 1.18, zz * 1.22) for x, zz in hp]
    h = Mesh('Beast_Heart', (0, y - .10, 4.45)); h.xf.append(place((0, y - .10, 4.45), 0)); h.slab(hp, -.34, .34, 'Shiny', (.86, .07, .12), bev=.16)
    h.lathe((0, -.33, .10), [(0, 0), (.80, 0), (.84, .05), (.80, .12), (.70, .13), (0, .13)], 'Brass', GOLD, 32, (0, -1, 0)); h.lathe((0, -.45, .10), [(0, 0), (.69, 0), (.69, .03), (0, .035)], 'Glow', (1, .93, .78), 32, (0, -1, 0))
    for k in range(12): a = PI / 6 * k; h.box((math.sin(a) * .57, -.50, .10 + math.cos(a) * .57), (.05, .03, .13 if k % 3 == 0 else .07), 'Plain', INK, .004, rot=(0, a, 0))
    h.box((-.012, -.515, .30), (.055, .03, .46), 'Plain', INK, .005, rot=(0, -.05, 0)); h.box((-.035, -.53, .24), (.08, .03, .32), 'Plain', REDP, .005, rot=(0, -.12, 0)); h.ball((0, -.53, .10), (.07, .04, .07), 'Brass', GOLD, 10)
    for q in S: h.lathe((q * .62, 0, 1.02), [(.30, 0), (.30, .05), (.24, .20), (0, .28)], 'Brass', GOLD, 18, (q * .5, 0, 1))
    h.xf.clear(); h.build(False)['flat'] = 1

    # ---------- head ----------
    H = (0, -.9, 9.35); rx, ry, rz = 3.05, 2.15, 2.30; piv = (0, -.3, 7.25)
    def face(x, z, lift=0):
        """point on the front of the face for a place on the page"""
        X = x / (rx * (1.10 - .10 * (z - H[2]) / rz)); Z = (z - H[2]) / rz; d = max(0, 1 - X * X - Z * Z) ** .40; return (x, H[1] - ry * d - lift, z)
    m = Paper('Beast_Head', piv); n1, n2 = 30, 24; v = []; F = []; U = []
    for j in range(n2 + 1):
        for i in range(n1 + 1):
            a, c = i / n1 * 2 - 1, j / n2 * 2 - 1; X = a * math.sqrt(1 - c * c / 2); Z = c * math.sqrt(1 - a * a / 2); d = max(0, 1 - X * X - Z * Z) ** .40; k = 1.10 - .10 * Z
            v.append((X * rx * k, H[1] - ry * d, H[2] + Z * rz)); U.append((.5 + X * .5, .5 + Z * .5))
    for j in range(n2):
        for i in range(n1): F.append([j * (n1 + 1) + i, j * (n1 + 1) + i + 1, (j + 1) * (n1 + 1) + i + 1, (j + 1) * (n1 + 1) + i])
    m.add(v, F, [[U[k] for k in q] for q in F], 'BeastFace', lambda p: mixc((.78, .66, .88), (1, .98, .94), min(1, max(0, (p[2] - 7.0) / 1.9)))); m.ball((0, H[1] + .5, H[2] + .1), (rx * .99, ry * 1.0, rz * 1.02), 'BeastSkin', DUSK, 28)
    for layer, (cnt, rad, yy, ln, wd, lean) in enumerate(((30, .955, -1.02, 1.75, 1.12, .20), (26, 1.02, -.40, 2.15, 1.25, .34), (24, 1.02, .35, 2.45, 1.35, .55), (20, .92, 1.0, 2.5, 1.4, .95))):
        for k in range(cnt):
            a = 2 * PI * (k + .5 * (layer % 2)) / cnt + rnd.uniform(-.05, .05); c, s = math.cos(a), math.sin(a); low = max(0, -s); L = ln * rnd.uniform(.82, 1.12) * (1 - .18 * low)
            col = shade(mixc(WHITE, mixc(VIO, WHITE, .22), min(1, .14 + .27 * layer + low * .50)), rnd.uniform(.90, 1.05))
            m.sheet((c * rx * rad * 1.02, yy + H[1] + .9, H[2] + s * rz * rad), (c * .30, -1, s * .30), (c, lean * .9, s), wd * rnd.uniform(.9, 1.1), L, rnd.choice(CELLS) + (100 if s < 0 else 0), col, -rnd.uniform(.02, .16), .07, .8)
    for q in S:                                                                                # blush, scribbled with the marking pen
        cx, cz = q * 2.28, 8.70; m.tube([face(cx + math.cos(t * 2.4) * (.10 + t * .045), cz + math.sin(t * 2.4) * (.08 + t * .034), .05) for t in np.linspace(0, 6.6, 40)], .035, 'Plain', (.93, .34, .36), 6)
    m.tube([face(x, 8.32 + .10 * abs(x) ** 1.5 - .06, .03) for x in np.linspace(-1.75, 1.75, 25)], [.03 + .05 * math.sin(PI * i / 24) for i in range(25)], 'Plain', INK, 8)
    # top teeth are sharpened pencils
    for x, L in ((-1.32, .80), (-.80, .40), (-.27, .34), (.27, .36), (.80, .40), (1.32, .80)):
        p = Vector(face(x, 8.36 + .10 * abs(x) ** 1.5, .02)); w = .20 if L > .5 else .235; hexa = [(math.cos(PI / 3 * k) * w, math.sin(PI / 3 * k) * w) for k in range(6)]
        m.lathe(p, [(0, 0), (w, 0), (w, L * .30), (w * .30, L * .86)], 'Plain', lambda q, z0=p[2], L=L: YEL if q[2] > z0 - L * .32 else WOODY, 6, (0, 0, -1)); m.lathe(p + Vector((0, 0, -L * .86)), [(w * .31, 0), (0, L * .20)], 'Plain', INK, 6, (0, 0, -1))
    m.build(False)
    # eyes, lids, marking-pen brows
    for q in S:
        n = 'LR'[q > 0]; c = Vector(face(q * 1.16, 9.78, -.42)); e = Mesh('Beast_Eye' + n, c); e.ball(c, (.84, .84, .90), 'Shiny', (.99, .97, .90), 28); e.tube([c + Vector((math.cos(t) * .86, -.40, math.sin(t) * .92)) for t in np.linspace(0, 2 * PI, 36)], .055, 'Plain', INK, 8, False); e.build(False)
        p = Mesh('Beast_Pupil' + n, c); p.ball(c + Vector((0, -.60, 0)), (.44, .30, .48), 'Glow', (.62, .10, .58), 22); p.ball(c + Vector((0, -.76, 0)), (.26, .18, .32), 'Plain', (.03, .01, .05), 18); p.ball(c + Vector((.13, -.92, .15)), (.10, .05, .12), 'Glow', (1, 1, 1), 10); p.build(False)
        l = Mesh('Beast_Lid' + n, c); l.ball(c, (.92, .91, .98), 'BeastFace', (.80, .66, .86), 26, bot=0); l.tube([c + Vector((math.cos(t) * .92, math.sin(t) * .91, 0)) for t in np.linspace(PI, 2 * PI, 24)], .06, 'Plain', INK, 8); l.build(False)
        p = Vector(face(q * 1.18, 10.98, .30)); w = Mesh('Beast_Brow' + n, p); X = Vector((1, 0, 0)); w.tube([p + X * t for t in (-.98, -.94, .44)], [.17, .20, .20], 'Shiny', REDP, 12); w.tube([p + X * t for t in (.44, .47, .90, .96)], [.20, .24, .24, .18], 'Shiny', (.93, .90, .84), 12); w.box(p + Vector((.68, -.23, .10)), (.46, .05, .07), 'Brass', GOLD, .012); w.build(False)
    p = Vector(face(0, 9.02, .16)); n = Mesh('Beast_Nose', p); n.ball(p, (.42, .36, .36), 'Shiny', (.90, .10, .12), 22); n.build(False)
    # mouth: dark sheet that stretches, a jaw with pencil stubs, an eraser tongue and a shredded beard
    lip = (0, face(0, 8.36)[1], 8.40); w = Mesh('Beast_Maw', lip); P = [(x, 8.36 + .10 * abs(x) ** 1.5) for x in np.linspace(-1.66, 1.66, 21)] + [(1.72 * math.cos(t), 8.42 - 1.0 * math.sin(t)) for t in np.linspace(.12, PI - .12, 21)]
    ctr = Vector(face(0, 7.95, .015)); V = [ctr] + [Vector(face(x, z, .015)) for x, z in P]; k = len(P); w.add(V, [[0, 1 + i, 1 + (i + 1) % k] for i in range(k)], [[(0, 0)] * 3] * k, 'Plain', lambda p: mixc((.10, .02, .15), (.32, .03, .22), min(1, max(0, (p[2] - 7.4) / 1.1)))); w.build(False)
    jp = (0, H[1] - .35, 8.05); j = Paper('Beast_Jaw', jp); fy = face(0, 7.9)[1]
    j.ball((0, H[1] - .72, 7.62), (1.94, 1.62, .56), 'BeastFace', lambda p: mixc((.72, .58, .84), (.98, .95, .92), min(1, max(0, (p[2] - 7.1) / .9))), 30, fn=lambda p: (p[0], p[1], min(p[2], .55)))
    for x in (-1.06, -.54, 0, .54, 1.06):
        yy = H[1] - .72 - 1.52 * math.sqrt(max(0, 1 - (x / 1.9) ** 2)) + .06; j.lathe((x, yy, 7.80), [(.19, 0), (.19, .14), (.07, .36)], 'Plain', lambda q: YEL if q[2] < 7.96 else WOODY, 6); j.lathe((x, yy, 8.16), [(.07, 0), (0, .10)], 'Plain', INK, 6)
    for k in range(34):
        x = -1.7 + 3.4 * (k + rnd.random() * .6) / 34; yy = H[1] - .72 - 1.45 * math.sqrt(max(0, 1 - (x / 1.95) ** 2)) + rnd.uniform(0, .5); j.sheet((x, yy, 7.34 + .10 * abs(x)), (x * .3, -1, .1), (x * .12, -.08, -1), .17, rnd.uniform(1.0, 1.9) * (1.1 - .22 * abs(x)), rnd.choice((2, 6, 11, 14, 15)), shade(mixc(WHITE, VIO, .18), rnd.uniform(.88, 1.02)), rnd.uniform(-.05, .12), .08, 1.2, 1, 6)
    j.build(False)
    t = Mesh('Beast_Tongue', (0, H[1] - 1.2, 7.95)); t.tube([(0, H[1] - 1.0, 7.98), (0, fy - .10, 8.02), (0, fy - .40, 7.84), (0, fy - .48, 7.46)], [.44, .50, .47, .34], 'Shiny', (.95, .45, .52), 16); t.build(False)
    # alarm-clock bells for ears, a hammer between them, and a graduation cap several sizes too small
    for q in S:
        n = 'LR'[q > 0]; p = Vector((q * 2.05, -.75, 11.25)); a = Vector((q * .62, -.06, 1)).normalized(); b = Mesh('Beast_Bell' + n, p); b.tube([p, p + a * .75], .10, 'Steel', (.6, .62, .68), 10)
        b.lathe(p + a * .55, [(.98, 0), (1.06, .02), (1.06, .12), (.98, .15), (.93, .42), (.72, .72), (.36, .90), (0, .95)], 'Brass', GOLD, 30, a); b.lathe(p + a * .55, [(0, .06), (.95, .04)], 'Plain', (.20, .07, .16), 30, a); b.lathe(p + a * .60, [(1.075, 0), (1.10, .03), (1.075, .07)], 'Shiny', REDP, 30, a); b.ball(p + a * 1.54, .16, 'Brass', GOLD, 14); b.build(False)
    p = Vector((0, -.55, 11.55)); b = Mesh('Beast_Hammer', p); b.tube([p, p + Vector((0, 0, 1.15))], .075, 'Steel', (.62, .64, .70), 8); b.tube([p + Vector((-.42, 0, 1.2)), p + Vector((.42, 0, 1.2))], [.24, .24], 'Brass', GOLD, 14); b.build(False)
    p = Vector((-.55, -1.75, 11.42)); b = Mesh('Beast_Cap', p); b.lathe(p, [(0, -.05), (.66, -.05), (.70, .12), (.64, .42), (0, .42)], 'Cloth', (.10, .08, .20), 24)
    b.box(p + Vector((0, 0, .50)), (1.95, 1.95, .10), 'Cloth', (.13, .10, .26), .03, rot=(0, 0, .5)); b.ball(p + Vector((0, 0, .58)), .10, 'Brass', GOLD, 10); b.tube([p + Vector((0, 0, .58)), p + Vector((-.62, -.60, .60)), p + Vector((-.86, -.84, .40)), p + Vector((-.88, -.86, -.20))], .035, 'Cloth', YEL, 6); b.lathe(p + Vector((-.88, -.86, -.62)), [(.13, 0), (.10, .30), (.04, .45), (0, .46)], 'Cloth', YEL, 10); b.build(False)
    # damage worn on the head: first bandages, then rips that leak fog
    d = Mesh('Beast_Hurt1', piv)
    def patch(x, z, a, L=.62, w=.24, cross=True):
        for t in ((a, a + PI / 2) if cross else (a,)):
            pts = [face(x + math.cos(t) * u, z + math.sin(t) * u, .05) for u in np.linspace(-L, L, 7)]; nrm = Vector((-math.sin(t), 0, math.cos(t))); V = [Vector(p) + nrm * s for p in pts for s in (-w, w)]
            d.add(V, [[2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1] for i in range(6)], [[(0, 0)] * 4] * 6, 'Plain', (.98, .72, .52) if cross else (.90, .86, .66)); mid = face(x, z, .075); d.box(mid, (.26, .02, .26), 'Plain', (.99, .86, .70), .01, rot=(0, -t, 0))
    patch(-1.98, 10.55, .5); patch(1.55, 8.66, -.4, .50, .20); patch(2.15, 10.55, 1.0, .62, .17, False); o = d.build(False); o['flat'] = 1
    d = Mesh('Beast_Hurt2', piv)
    for x, z, r, k in ((.62, 10.72, .60, 1), (-2.30, 9.30, .52, 2), (1.98, 9.05, .42, 3), (-.55, 7.75, .30, 4)):
        for rr, col, mt, lf in ((1.28, (.99, .97, .92), 'Plain', .035), (1.0, (.10, .02, .16), 'Plain', .05), (.66, (.85, .24, 1), 'Glow', .062)):
            pts = [(x + math.cos(t) * r * rr * (1 + .30 * math.sin(i * 2.4 + k)), z + math.sin(t) * r * rr * .8 * (1 + .30 * math.sin(i * 2.4 + k))) for i, t in enumerate(np.linspace(0, 2 * PI, 17)[:-1])]; V = [Vector(face(x, z, lf))] + [Vector(face(a, c, lf)) for a, c in pts]; d.add(V, [[0, 1 + i, 1 + (i + 1) % 16] for i in range(16)], [[(0, 0)] * 3] * 16, mt, col)
    o = d.build(False); o['flat'] = 1

    # ---------- hands: right hand, palm towards the player, fingers up ----------
    skin = lambda p: mixc((.74, .60, .86), (.99, .96, .92), min(1, max(0, (p[2] + .9) / 1.5)))
    g = Paper('Hand_Palm', (0, 0, 0)); g.ball((0, 0, 0), (1.10, .56, 1.02), 'BeastFace', skin, 26, fn=lambda p: (p[0] * (1 + .14 * p[2]), p[1], p[2])); g.ball((0, -.36, -.12), (.66, .28, .58), 'BeastFace', (.98, .74, .74), 18)
    for k in range(13): a = 2 * PI * k / 13; g.sheet((math.cos(a) * .52, math.sin(a) * .36, -.72), (math.cos(a), math.sin(a), .5), (math.cos(a) * .75, math.sin(a) * .75, -.6), .72, rnd.uniform(.85, 1.1), rnd.choice(CELLS), shade(WHITE, rnd.uniform(.85, 1)), .1, .04, .7)
    g.build(False)
    g = Mesh('Hand_Fa', (0, 0, 0)); g.tube([(0, 0, -.12), (0, 0, .20), (0, 0, .66), (0, 0, .88)], [.30, .37, .34, .30], 'BeastFace', (.97, .93, .92), 14); g.tube([(0, 0, .60), (0, 0, .66)], .365, 'BeastFace', (.78, .64, .86), 14); g.build(False)
    g = Mesh('Hand_Fb', (0, 0, 0)); g.ball((0, 0, 0), .33, 'BeastFace', (.94, .88, .92), 14); g.tube([(0, 0, 0), (0, 0, .46)], [.32, .30], 'Shiny', REDP, 6); g.lathe((0, 0, .46), [(.30, 0), (.10, .46)], 'Plain', WOODY, 6); g.lathe((0, 0, .92), [(.10, 0), (0, .18)], 'Plain', REDP, 6); g.build(False)
    for o in sc.objects:
        if 'Flap' not in o.data.uv_layers: o.data.uv_layers.new(name='Flap'); o.data.uv_layers['Flap'].data.foreach_set('uv', np.zeros(len(o.data.loops) * 2, 'f')); o.data.uv_layers.active_index = 0
    for n in ('Hand_Palm', 'Hand_Fa', 'Hand_Fb'): bpy.data.objects[n]['flat'] = 1               # they are posed later, so nothing may be shaded in
    finish('Beast')


# ---------- things that fly, roll and stand around ----------
def facets(m, c, r, amp, mat, col, seed, n=14):
    """a ball of crushed paper, every crease a flat face"""
    q = random.Random(seed); k = n // 2; P = []
    for j in range(k + 1):
        e = -PI / 2 + PI * j / k
        for i in range(n):
            a = 2 * PI * i / n; g = r * (1 + q.uniform(-amp, amp)); P.append(Vector((math.cos(e) * math.cos(a) * g, math.cos(e) * math.sin(a) * g, math.sin(e) * g)) + Vector(c))
    for j in (0, k):
        for i in range(n): P[j * n + i] = P[j * n]
    for j in range(k):
        for i in range(n):
            a, b, d, e = P[j * n + i], P[j * n + (i + 1) % n], P[(j + 1) * n + (i + 1) % n], P[(j + 1) * n + i]
            for t in ((a, b, d), (a, d, e)):
                if (t[1] - t[0]).cross(t[2] - t[0]).length < 1e-6: continue
                u = q.uniform(.05, .8); w = q.uniform(.05, .8); m.add(list(t), [[0, 1, 2]], [[(u, w), (u + .12, w), (u + .12, w + .12)]], mat, shade(col, q.uniform(.80, 1.12)))


def dart(m, L, W, col, col2, fold=.16, xf=None):
    """a paper plane that points to +y"""
    nose = (0, L * .55, 0); tail = -L * .45
    for q in S:
        m.add([nose, (q * W, tail, .10 * L), (q * .05 * L, tail, .04 * L)], [[0, 1, 2]], [[(.8, .1), (.95, .2), (.8, .2)]], 'Paper', col); m.add([nose, (q * .05 * L, tail, .04 * L), (0, tail, -fold * L)], [[0, 1, 2]], [[(.8, .1), (.95, .2), (.8, .2)]], 'Paper', col2)
        m.add([(q * W * .70, tail + L * .30, .078 * L), (q * W, tail, .104 * L), (q * W * .78, tail, .088 * L)], [[0, 1, 2]], [[(.8, .1), (.95, .2), (.8, .2)]], 'Paper', col2)


def props():
    m = Mesh('RedPen'); m.lathe((0, 0, -.62), [(0, 0), (.10, 0), (.135, .05), (.135, 1.42), (.12, 1.50)], 'Shiny', REDP, 18); m.lathe((0, 0, -.62), [(.137, .42), (.150, .44), (.150, .50), (.137, .52)], 'Brass', GOLD, 18); m.lathe((0, 0, .86), [(.12, 0), (.125, .02), (.06, .30), (.055, .32)], 'Plain', (.95, .90, .82), 18); m.lathe((0, 0, 1.18), [(.055, 0), (.04, .10), (0, .16)], 'Plain', REDP, 12)
    m.box((0, -.15, -.32), (.06, .04, .50), 'Brass', GOLD, .012); m.box((0, .136, .22), (.10, .01, .62), 'Plain', WHITE, .003); m.build(False)
    m = Mesh('GoldBall'); facets(m, (0, 0, 0), .62, .10, 'Shiny', (1, .66, .14), 3); m.build(False)['flat'] = 1
    m = Mesh('PaperBall'); facets(m, (0, 0, 0), .62, .13, 'Plain', (.62, .30, .86), 5); m.build(False)['flat'] = 1
    m = Mesh('Stamp'); m.lathe((0, 0, 0), [(0, .0), (1.90, .0), (1.98, .08), (1.98, .30), (1.84, .42), (.9, .55), (.46, .95), (.40, 1.5), (.62, 1.95), (.60, 2.25), (0, 2.42)], 'Shiny', lambda p: REDP if p[2] < .42 else WOODY, 36); m.lathe((0, 0, .30), [(1.985, 0), (2.02, .04), (1.985, .08)], 'Brass', GOLD, 36); m.build(False)
    m = Mesh('Pencil'); X = (1, 0, 0); r = .52; m.lathe((-3.0, 0, 0), [(0, 0), (r * .95, 0), (r, .04), (r, 5.0)], 'Plain', YEL, 6, X); m.lathe((-3.62, 0, 0), [(0, 0), (.42, .02), (.50, .14), (.50, .62)], 'Plain', (.93, .45, .50), 14, X); m.lathe((-3.12, 0, 0), [(.52, 0), (.55, .02), (.55, .30), (.52, .34)], 'Steel', (.7, .72, .78), 14, X); m.lathe((2.0, 0, 0), [(r, 0), (.17, 1.10)], 'Plain', WOODY, 6, X); m.lathe((3.1, 0, 0), [(.17, 0), (0, .36)], 'Plain', INK, 6, X)
    for k in range(6): a = PI / 3 * (k + .5); m.box((-.4, math.cos(a) * r * .87, math.sin(a) * r * .87), (4.4, .05, .05), 'Plain', (.98, .84, .40), .01, rot=(a, 0, 0))
    m.build(False)
    m = Mesh('Plane'); dart(m, 1.5, .62, (.97, .97, .95), (.80, .83, .92)); m.build(False)['flat'] = 1
    m = Paper('BigPlane'); dart(m, 7.0, 3.5, (1, .80, .30), (.96, .60, .16), .13)
    for q in S:
        for k in range(5): t = k / 5; m.sheet((q * (.42 + .56 * k), -2.95, .60 + .045 * k), (0, 0, 1), (q * -.10, 1, .02), .62, 2.6 - .42 * k, (0, 5, 13, 4, 7)[k], (1, .95, .80), .0, .01, .2)
        m.tube([(0, 3.85, 0), (q * 3.5, -3.15, .72)], .06, 'Brass', GOLD, 8)
    m.tube([(0, 3.9, .02), (0, -3.15, .30)], .07, 'Brass', GOLD, 8); m.build(False)['flat'] = 1
    m = Mesh('Decoy'); pts = [(1.45 * math.cos(t) * (1 + .08 * math.sin(t * 7)), .95 * math.sin(t) * (1 + .08 * math.sin(t * 7))) for t in np.linspace(0, 2 * PI, 41)[:-1]]
    m.slab(pts, 0, .10, 'Plain', (.36, .24, .46), bev=.02)
    for q in S: m.lathe((q * .62, -.03, .10), [(0, 0), (.46, 0), (.46, .03), (0, .03)], 'Glow', (.98, .90, .84), 24, (0, -1, 0)); m.lathe((q * .62, -.06, .10), [(0, 0), (.25, 0), (.25, .03), (0, .03)], 'Glow', (.62, .10, .58), 20, (0, -1, 0)); m.lathe((q * .62, -.09, .10), [(0, 0), (.13, 0), (.13, .03), (0, .03)], 'Plain', INK, 16, (0, -1, 0))
    m.tube([(-.42, -.05, -.45), (-.2, -.05, -.60), (0, -.05, -.52), (.2, -.05, -.60), (.42, -.05, -.45)], .045, 'Plain', INK, 8); m.box((0, .10, -2.2), (.14, .08, 3.2), 'Wood', WOODY, .02); m.build(False)
    # the searchlight: a drum as tall as the bear on a turning yoke
    BLK = (.12, .13, .16); STE = (.42, .45, .50); m = Mesh('Lamp_Base'); m.lathe((0, 0, 0), [(0, 0), (1.95, 0), (2.0, .06), (1.95, .30), (1.72, .36), (1.70, .72), (1.62, .80), (0, .80)], 'Steel', STE, 40); m.lathe((0, 0, .30), [(1.96, 0), (2.03, .03), (2.03, .10), (1.96, .13)], 'Hazard', (1, 1, 1), 40); m.lathe((0, 0, .80), [(1.0, 0), (1.0, .10), (.80, .16), (0, .16)], 'Steel', BLK, 30)
    for k in range(8): a = PI / 4 * k + PI / 8; m.ball((math.cos(a) * 1.82, math.sin(a) * 1.82, .37), .06, 'Steel', (.75, .76, .8), 8)
    for k in range(3): m.box((0, -1.95 - .22 * k, .62 - .22 * k), (1.1, .34, .08), 'Steel', STE, .02)
    m.build(False)
    m = Mesh('Lamp_Yoke', (0, 0, .96)); m.box((0, 0, 1.05), (2.9, .62, .22), 'Steel', BLK, .05)
    for q in S: m.box((q * 1.42, 0, 1.92), (.16, .56, 1.9), 'Steel', BLK, .05); m.lathe((q * 1.36, 0, 2.62), [(0, 0), (.34, 0), (.34, .22), (.24, .28), (0, .28)], 'Hazard', (1, .9, .7), 20, (q, 0, 0))
    m.build(False)
    m = Mesh('Lamp_Head', (0, 0, 2.62)); c = Vector((0, 0, 2.62)); Y = (0, 1, 0); m.lathe(c + Vector((0, -.95, 0)), [(0, 0), (.62, .02), (.92, .26), (1.08, .55), (1.12, .60), (1.12, 1.62), (1.24, 1.70), (1.24, 1.92), (1.12, 1.95), (1.05, 1.80), (1.05, 1.66)], 'Shiny', (.86, .30, .10), 40, Y)
    for k in range(5): m.lathe(c + Vector((0, -.52 + .16 * k, 0)), [(1.05, 0), (1.21, .02), (1.21, .06), (1.05, .08)], 'Steel', STE, 40, Y)
    m.lathe(c + Vector((0, .72, 0)), [(1.245, 0), (1.275, .04), (1.245, .10)], 'Brass', GOLD, 40, Y)
    for q in S: m.tube([c + Vector((q * .62, -.80, .10)), c + Vector((q * .72, -1.35, -.05)), c + Vector((q * .72, -1.40, -.42))], .06, 'Steel', BLK, 8); m.tube([c + Vector((q * .72, -1.40, -.28)), c + Vector((q * .72, -1.40, -.62))], .085, 'Rubber', REDP, 10)
    m.build(False)
    m = Mesh('Lamp_Lens', (0, 0, 2.62)); m.lathe(c + Vector((0, .80, 0)), [(0, .14), (.55, .10), (1.05, 0)], 'Glow', (1, .96, .82), 36, Y); m.build(False)['flat'] = 1
    for k, cell in enumerate((0, 2, 5, 13)): m = Paper(f'Scrap{k}'); m.sheet((0, 0, -.45), (0, -1, 0), (0, 0, 1), .70, .90, cell, WHITE, .22, .10); m.build(False)['flat'] = 1
    finish('BeastProps')


# ---------- the plaza and the gate ----------
BRK = (1.0, .50, .38); BRK2 = (1.2, .62, .44); STONE = (.72, .70, .66); CRM = (.93, .87, .74); LEAF = (.26, .52, .24)
def tree(m, x, y, h, r, col, seed):
    q = random.Random(seed); m.tube([(x, y, 0), (x + q.uniform(-.1, .1), y, h * .4), (x + q.uniform(-.2, .2), y, h * .72)], [.24 * r / 1.6, .17 * r / 1.6, .10], 'Wood', (.46, .28, .20), 8)
    for k in range(5): a = q.uniform(0, 6.28); d = 0 if k == 0 else r * .52; m.ball((x + math.cos(a) * d, y + math.sin(a) * d, h * .74 + q.uniform(-.1, .28) * r), (r * q.uniform(.62, .80),) * 2 + (r * q.uniform(.52, .68),), 'Plain', lambda p, c=shade(col, q.uniform(.9, 1.1)): shade(c, .62 + .5 * min(1, max(0, (p[2] - h * .45) / (h * .5)))), 12)
def block(m, x, y, yaw, w, d, fl, col, lit, seed, name=None):
    """a campus building: brick piers, cream floors, rows of windows"""
    q = random.Random(seed); H = 3.2; m.xf.append(place((x, y, 0), yaw)); col = shade(col, 1.55); m.box((0, 0, fl * H / 2), (w, d, fl * H), 'Brick', col, .05)
    n = max(3, int(w / 3.0))
    for f in range(fl + 1): m.box((0, 0, f * H + .10), (w + .35, d + .35, .30), 'Plain', CRM, .04)
    for f in range(fl):
        for i in range(n):
            wx = -w / 2 + w * (i + .5) / n; on = q.random() < lit; m.box((wx, -d / 2 - .03, f * H + 1.80), (w / n * .66, .12, 1.75), 'Glow' if on else 'Shiny', (.92, .66, .32) if on else (.14, .22, .30), .03); m.box((wx, -d / 2 - .10, f * H + 1.80), (.09, .08, 1.75), 'Plain', CRM, .01)
        for i in range(n + 1): m.box((-w / 2 + w * i / n, -d / 2 - .12, f * H + 1.7), (.34, .34, H), 'Brick', shade(col, 1.15), .03)
    m.box((0, 0, fl * H + .55), (w + .6, d + .6, .5), 'Plain', shade(col, .8), .06); m.xf.pop()


def stage():
    m = Mesh('Plaza'); m.grid((-14, -14, 0), (28, 0, 0), (0, 28, 0), 70, 70, 'GatePlaza', (1, 1, 1)); m.build()
    m = Mesh('Yard')
    for (x0, y0, w, d) in ((-60, -60, 120, 46), (-60, 14, 120, 46), (-60, -14, 46, 28), (14, -14, 46, 28)): m.grid((x0, y0, -.02), (w, 0, 0), (0, d, 0), max(2, int(w / 2)), max(2, int(d / 2)), 'Paver', (.62, .64, .66), (w / 3.2, d / 3.2))
    m.grid((-60, -44, 0), (120, 0, 0), (0, 10, 0), 40, 4, 'StopRoad', (.55, .55, .62), (12, 1)); m.build()
    m = Mesh('Posts')                                                                          # low stone bollards mark the edge of the ring
    for k in range(32):
        a = 2 * PI * k / 32 + PI / 32; x, y = math.sin(a) * 12.05, math.cos(a) * 12.05
        if abs(x) > 8 and -5 < y < 1.5: continue
        m.lathe((x, y, 0), [(0, 0), (.30, 0), (.32, .05), (.22, .12), (.20, .46), (.28, .52), (.28, .60), (.16, .68), (0, .70)], 'Plain', STONE, 14); m.lathe((x, y, .52), [(.285, 0), (.30, .03), (.285, .06)], 'Brass', GOLD, 14)
    m.build()
    K = 2.35; W = -11.1; Y = 14.2; m = Mesh('Wall')
    m.box((W, Y, 2.35), (4.52 * K, 1.5, 4.7), 'Brick', BRK, .05); m.box((W, Y - .82, 2.95), (4.40 * K, .24, 3.35), 'Shiny', (.055, .06, .085), .05); m.box((W, Y - .96, 2.95), (4.40 * K + .14, .06, 3.49), 'Brass', GOLD, .02); m.box((W, Y - .975, 2.95), (4.40 * K - .10, .08, 3.25), 'Shiny', (.05, .055, .08), .03)
    m.box((W, Y, 4.92), (4.7 * K, 2.1, .28), 'Plain', STONE, .06); m.box((W, Y, 5.12), (4.5 * K, 1.8, .16), 'Plain', shade(STONE, 1.1), .05); m.box((W, Y - .1, .30), (4.7 * K, 2.1, .60), 'Plain', shade(STONE, .8), .06)
    for q in S:
        x = W + q * 2.42 * K
        for k in range(12): m.box((x, Y, .24 + k * .46), (1.10 - .02 * k, 2.3 - .03 * k, .42), 'Brick', BRK2 if k % 3 == 0 else BRK, .05)
        m.box((x, Y, 5.72), (1.36, 2.6, .24), 'Plain', STONE, .06); m.ball((x, Y, 6.20), (.42, .42, .42), 'Glow', (1, .88, .60), 18); m.lathe((x, Y, 5.80), [(.34, 0), (.40, .05), (.30, .14)], 'Brass', GOLD, 16)
    m.build()
    m = Mesh('Hedge'); q = random.Random(2)
    for k in range(30): m.ball((W - 5.0 + k * .35, Y - 1.85 + q.uniform(-.1, .1), .52 + q.uniform(-.06, .06)), (.46, .46, .50), 'Plain', lambda p, c=shade(LEAF, q.uniform(.85, 1.15)): shade(c, .55 + .55 * min(1, max(0, p[2]))), 10)
    for k in range(24): x = W - 4.8 + k * .43; m.ball((x, Y - 2.2 + q.uniform(-.12, .12), .88 + q.uniform(-.1, .06)), .12, 'Plain', ((.86, .30, .62), (.98, .74, .24), (.94, .92, .90))[k % 3], 8)
    m.build()
    B = 9.6; m = Mesh('Booth'); m.box((B, Y, 1.32), (2.42 * K, 4.0, 2.64), 'Brick', BRK, .06); m.box((B, Y, 4.35), (2.36 * K, 3.8, 3.44), 'Plain', NAVY, .06)
    for i in (-1, 0, 1): m.box((B + i * 1.80, Y - 1.95, 4.35), (1.62, .12, 3.0), 'Glow', (.80, .60, .30), .04); m.box((B - 2.80, Y + i * 1.2, 4.35), (.12, 1.1, 3.0), 'Glow', (.80, .60, .30), .04); m.box((B + i * 1.80, Y - 2.02, 4.35), (.10, .08, 3.0), 'Plain', CRM, .02)
    for z, w, h, c in ((2.66, 2.58, .22, CRM), (6.10, 2.94, .28, CRM), (6.50, 3.05, .54, REDP), (6.84, 3.08, .16, NAVY)): m.box((B, Y, z), (w * K, 4.0 + (w - 2.4) * 2.0, h), 'Plain', c, .05)
    m.box((B, Y, 7.30), (1.9, 1.5, .85), 'Brick', BRK2, .05); c = Vector((B, Y - .70, 8.95)); F = (0, -1, 0)
    m.lathe(c + Vector((0, .5, 0)), [(0, 0), (1.80, 0), (1.90, .10), (1.90, .62), (1.80, .74), (1.70, .76), (1.70, .66), (0, .66)], 'Shiny', NAVY, 48, F); m.lathe(c + Vector((0, -.17, 0)), [(1.70, 0), (1.76, .05), (1.62, .10), (1.58, .02)], 'Brass', GOLD, 48, F); m.lathe(c + Vector((0, -.17, 0)), [(0, .03), (1.60, .02)], 'Glow', (.98, .92, .78), 48, F)
    for k in range(12): a = PI / 6 * k; m.box((c.x + math.sin(a) * 1.32, c.y - .23, c.z + math.cos(a) * 1.32), (.11, .05, .32 if k % 3 == 0 else .16), 'Plain', NAVY, .01, rot=(0, a, 0))
    m.build()
    m = Mesh('Clock_Hour', (c.x, c.y - .27, c.z)); m.box((c.x, c.y - .27, c.z + .36), (.17, .05, .86), 'Plain', NAVY, .03); m.build(False)['flat'] = 1
    m = Mesh('Clock_Minute', (c.x, c.y - .33, c.z)); m.box((c.x, c.y - .33, c.z + .54), (.11, .05, 1.24), 'Plain', NAVY, .03); m.ball((c.x, c.y - .35, c.z), (.13, .06, .13), 'Brass', GOLD, 14); m.build(False)['flat'] = 1
    m = Mesh('Barrier'); m.box((5.3, Y - .3, .65), (.62, .62, 1.3), 'Plain', YEL, .06); p, r = Vector((5.3, Y - .75, 1.12)), .10
    for k in range(5): m.box((4.9 - .62 * k, Y - .72, 1.20 + .34 * k), (.72, .12, .26), 'Plain', REDP if k % 2 == 0 else WHITE, .02, rot=(0, .50, 0))
    m.build()
    m = Mesh('Lights')
    for x, y in ((-14.6, 9.0), (14.6, 9.0), (-14.6, -9.5), (14.6, -9.5)): m.lathe((x, y, 0), [(0, 0), (.34, 0), (.34, .30), (.13, .44), (.10, 5.4), (.16, 5.5), (.10, 5.6)], 'Steel', (.13, .16, .20), 12); m.lathe((x, y, 5.6), [(.24, 0), (.44, .16), (.48, .80), (.18, 1.0), (0, 1.1)], 'Steel', (.13, .16, .20), 12); m.ball((x, y, 6.0), (.46, .46, .36), 'Glow', (1, .82, .50), 14)
    m.build()
    m = Mesh('Flags'); q = random.Random(8)
    for k, x in enumerate((17.2, 19.2, 21.2)):
        m.lathe((x, 13.5, 0), [(0, 0), (.30, 0), (.30, .2), (.09, .26), (.07, 10.5), (0, 10.6)], 'Steel', (.80, .82, .86), 10); m.ball((x, 13.5, 10.6), .14, 'Brass', GOLD, 10); m.grid((x + .08, 13.5, 8.6), (2.3, 0, 0), (0, 0, 1.6), 10, 4, 'Cloth', ((.80, .12, .14), (.12, .30, .62), (.93, .90, .84))[k], fn=lambda p, u, v, k=k: (p[0], p[1] + .22 * math.sin(u * 6 + k) * u, p[2] - .20 * u))
    m.build()
    m = Mesh('Campus')
    block(m, -27, 34, .30, 20, 9, 4, (.62, .30, .24), .30, 1); block(m, 27, 33, -.34, 18, 9, 4, (.58, .30, .26), .34, 2); block(m, -9, 52, .05, 22, 9, 6, (.66, .36, .27), .26, 3); block(m, 15, 54, -.06, 20, 9, 5, (.52, .34, .34), .30, 4); block(m, -48, 22, .9, 18, 8, 5, (.60, .33, .27), .3, 5); block(m, 48, 20, -.9, 18, 8, 5, (.56, .30, .25), .3, 6)
    block(m, -30, -50, PI - .2, 18, 8, 4, (.66, .52, .40), .4, 7); block(m, -6, -54, PI, 20, 8, 5, (.52, .56, .60), .4, 8); block(m, 20, -52, PI + .15, 20, 8, 4, (.70, .46, .36), .4, 9); block(m, 47, -34, PI + .9, 16, 8, 5, (.58, .54, .50), .4, 10); block(m, -52, -26, PI - 1.0, 16, 8, 5, (.60, .44, .38), .4, 11); m.build()
    m = Mesh('Trees'); q = random.Random(4)
    for k in range(34):
        a = 2 * PI * k / 34 + q.uniform(-.06, .06); r = q.uniform(20, 27); x, y = math.sin(a) * r, math.cos(a) * r
        if y > 10 and abs(x) < 17: continue
        tree(m, x, y, q.uniform(5, 7.4), q.uniform(1.9, 2.7), ((.30, .50, .26), (.42, .56, .26), (.24, .44, .30), (.60, .40, .24))[k % 4], k)
    m.build()
    m = Mesh('Hills')
    for ring_, (r, h, c) in enumerate(((84, 13, (.30, .36, .34)), (110, 24, (.36, .40, .44)))):
        n = 90; P = [(math.sin(2 * PI * k / n) * r, math.cos(2 * PI * k / n) * r, z) for k in range(n + 1) for z in (-4, h * (.45 + .32 * math.sin(k * 2 * PI / n * 5 + ring_ * 2) + .20 * math.sin(k * 2 * PI / n * 11 + 1) + .12 * math.sin(k * 2 * PI / n * 23)))]
        m.add(P, [[2 * k, 2 * k + 2, 2 * k + 3, 2 * k + 1] for k in range(n)], [[(k * .3, 0), (k * .3 + .3, 0), (k * .3 + .3, 1), (k * .3, 1)] for k in range(n)], 'Plain', c)
    m.build(False)['flat'] = 1
    m = Mesh('Dome'); m.ball((0, 0, 0), 150, 'DawnSky', (1, 1, 1), 48); m.build(False)['flat'] = 1
    finish('Gate')


# ---------- friends from the zones that are already clean ----------
def allies():
    keep = {}
    def bring(f, want, name, k=1, yaw=0, at=(0, 0, 0), more=None):
        """copies finished parts out of an earlier level, joins them and stands them on the ground"""
        with bpy.data.libraries.load(os.path.abspath(f + '.blend')) as (a, b): b.objects = [n for n in a.objects if want(n)]
        obs = [o for o in b.objects if o and o.type == 'MESH']; M = Matrix.Rotation(yaw, 4, 'Z') @ Matrix.Scale(k, 4)
        for o in obs:
            sc.collection.objects.link(o); o.data = o.data.copy(); o.data.transform(Matrix.Translation(o.location)); o.location = (0, 0, 0); o.modifiers.clear()
            for i, q in enumerate(o.data.materials): o.data.materials[i] = MATS[q.name.split('.')[0][3:]]
        P = [v.co for o in obs for v in o.data.vertices]; lo = [min(p[i] for p in P) for i in range(3)]; hi = [max(p[i] for p in P) for i in range(3)]; T = Matrix.Translation(at) @ M @ Matrix.Translation((-(lo[0] + hi[0]) / 2, -(lo[1] + hi[1]) / 2, -lo[2]))
        for o in obs: o.data.transform(T)
        print('ALLY', name, f, [round((hi[i] - lo[i]) * k, 2) for i in range(3)], [o.name for o in obs]); keep.setdefault(name, []).extend(obs)
    def new(m, name): o = m.build(False); keep.setdefault(name, []).append(o)
    E = lambda m, p, s=1.: (m.ball(p, (.13 * s, .05 * s, .18 * s), 'Shiny', INK, 14), m.ball((p[0] + .04 * s, p[1] - .05 * s, p[2] + .06 * s), (.045 * s, .02 * s, .055 * s), 'Glow', (1, 1, 1), 8))
    smile = lambda m, x, y, z, w, c=INK: m.tube([(x + w * t, y - .02, z + w * .5 * t * t) for t in np.linspace(-1, 1, 9)], .035, 'Plain', c, 6)
    # 01 the packet car
    m = Mesh('A01'); C = (.10, .42, .86); m.box((0, 0, .72), (1.7, 2.3, .62), 'Shiny', C, .18); m.box((0, -.35, 1.32), (1.35, 1.2, .72), 'Shiny', shade(C, 1.35), .20); m.box((0, -.965, 1.34), (1.08, .04, .46), 'Glow', (.60, .92, 1), .02); [E(m, (q * .28, -.99, 1.36), .9) for q in S]; smile(m, 0, -.99, 1.18, .16)
    [m.lathe((q * .92, y, .42), [(0, 0), (.30, 0), (.42, .05), (.42, .22), (.30, .27), (0, .27)], 'Rubber', INK, 18, (q, 0, 0)) for q in S for y in (-.72, .72)]; [m.ball((q * .55, -1.16, .78), (.17, .08, .17), 'Glow', (1, .92, .62), 12) for q in S]
    m.box((0, .66, 1.55), (1.3, .16, .95), 'Paper', WHITE, .03); m.tube([(-.62, .57, 1.98), (0, .56, 1.52), (.62, .57, 1.98)], .03, 'Plain', REDP, 6); m.tube([(.55, .2, 1.6), (.62, .2, 2.4)], .03, 'Steel', STONE, 6); m.ball((.62, .2, 2.45), .10, 'Glow', (.4, 1, .8), 10); new(m, 'Ally01')
    # 02 the designer fox with her camera
    bring('Cast', lambda n: n in ('Fox_Body', 'Fox_Head', 'Fox_Face1', 'Fox_Arm'), 'Ally02', 1.35)
    m = Mesh('A02'); x = 1.35; m.box((x, -.15, 1.15), (1.15, .55, .85), 'Shiny', (.93, .88, .80), .12); m.box((x, -.16, 1.42), (1.16, .56, .12), 'Plain', (.88, .24, .46), .02); m.lathe((x, -.42, 1.10), [(.34, 0), (.36, .04), (.34, .26), (.26, .28), (.22, .18), (0, .16)], 'Shiny', (.10, .10, .14), 24, (0, -1, 0)); m.ball((x, -.60, 1.10), (.20, .08, .20), 'Glow', (.45, .70, 1), 14); m.box((x + .30, -.30, 1.70), (.36, .28, .24), 'Glow', (1, .97, .86), .03)
    for a in (0, 2.1, 4.2): m.tube([(x, -.1, .75), (x + math.cos(a) * .5, -.1 + math.sin(a) * .5, 0)], .05, 'Wood', WOODY, 6)
    new(m, 'Ally02')
    # 03 the rice-ball cook with a cup of bubble tea
    m = Mesh('A03'); tri = [(1.02 * math.cos(t) * (1 - .24 * math.sin(t)), 1.12 + .92 * math.sin(t) + .16 * abs(math.cos(t))) for t in np.linspace(0, 2 * PI, 41)[:-1]]; m.slab(tri, -.34, .34, 'Plain', (.98, .97, .93), bev=.14); m.box((0, -.02, .46), (.92, .74, .56), 'Plain', (.07, .12, .10), .04)
    [E(m, (q * .28, -.36, 1.30), 1) for q in S]; smile(m, 0, -.36, 1.02, .16); [m.ball((q * .52, -.33, 1.10), (.12, .04, .08), 'Plain', (.98, .55, .50), 10) for q in S]; m.lathe((0, 0, 1.98), [(0, 0), (.40, 0), (.42, .30), (0, .32)], 'Cloth', WHITE, 20); [m.ball((math.cos(a) * .26, math.sin(a) * .26, 2.46), .30, 'Cloth', WHITE, 12) for a in np.linspace(0, 5.2, 5)]
    [m.tube([(q * .88, 0, 1.0), (q * 1.22, -.12, 1.38)], [.12, .15], 'Plain', (.98, .97, .93), 10) for q in S]; m.tube([(1.22, -.12, 1.2), (1.34, -.2, 2.1)], .035, 'Wood', WOODY, 6); m.ball((1.36, -.2, 2.18), (.14, .06, .20), 'Wood', WOODY, 10); new(m, 'Ally03')
    bring('Court', lambda n: n == 'Tea', 'Ally03', 5.4, 0, (-1.55, -.2, 0))
    # 04 the octopus keeper and two penguins
    bring('Stadium', lambda n: n in ('Octo_Body', 'Octo_EyeL', 'Octo_EyeR', 'Octo_PupilL', 'Octo_PupilR', 'Octo_BrowL', 'Octo_BrowR'), 'Ally04', .92, 0, (0, .5, 0)); [bring('Stadium', lambda n: n == 'Octo_Glove', 'Ally04', .85, 0, (x, -.1, 1.7)) for x in (-1.75, 1.75)]; [bring('Stadium', lambda n: n == 'Penguin', 'Ally04', .74, 0, (x, -1.5, 0)) for x in (-1.0, 1.0)]
    # 05 the giant basketball, gone for a run
    bring('Gym', lambda n: n == 'GiantBall', 'Ally05', .86, .6, (0, 0, .42)); m = Mesh('A05'); z = 1.52; m.tube([(1.03 * math.cos(t), 1.03 * math.sin(t), z + .34) if False else (.97 * math.cos(t), .97 * math.sin(t), z + .30) for t in np.linspace(0, 2 * PI, 40)], .10, 'Cloth', (.10, .30, .80), 10, False); [m.ball((q * .30, -.93, z + .02), (.20, .10, .24), 'Shiny', WHITE, 16) for q in S]; [E(m, (q * .29, -1.03, z), .9) for q in S]; smile(m, 0, -.99, z - .42, .24)
    for q in S: m.tube([(q * .36, 0, .55), (q * .40, 0, .16)], .10, 'Plain', INK, 8); m.ball((q * .42, -.12, .11), (.20, .32, .12), 'Shiny', (.90, .16, .14), 14); m.tube([(q * .92, 0, 1.3), (q * 1.32, -.1, 1.75)], .09, 'Plain', INK, 8); m.ball((q * 1.36, -.1, 1.84), .19, 'Cloth', WHITE, 12)
    new(m, 'Ally05')
    bring('LibraryHall', lambda n: n[:3] == 'Owl', 'Ally06', 1.15)
    # 07 a traveller in the officer's cap, holding the globe
    bring('Travelers', lambda n: n == 'BodyB', 'Ally07', 1.0); bring('Travelers', lambda n: n == 'CatHead', 'Ally07', 1.0, 0, (0, -.05, 1.50)); bring('Customs', lambda n: n == 'OfficerCap', 'Ally07', .82, 0, (0, -.05, 2.52)); bring('Customs', lambda n: n in ('Globe', 'Cradle'), 'Ally07', .95, 0, (1.35, -.2, 0))
    bring('LabBots', lambda n: n[:5] == 'Push_', 'Ally08', 1.35, PI)
    # 09 a router who surfs
    bring('Fiber', lambda n: n == 'Surf_Board', 'Ally09', 1.25, PI / 2, (0, 0, .18)); m = Mesh('A09'); m.box((0, 0, 1.25), (1.6, .62, .92), 'Shiny', (.90, .94, .98), .16); m.box((0, -.32, 1.28), (1.28, .04, .60), 'Shiny', (.05, .10, .18), .02); [m.ball((q * .30, -.36, 1.34), (.12, .04, .17), 'Glow', (.25, .95, 1), 12) for q in S]; smile(m, 0, -.36, 1.12, .14, (.3, .95, 1)); [m.ball((-.5 + .25 * k, -.36, .90), .05, 'Glow', ((.3, 1, .5), (1, .7, .2))[k % 2], 8) for k in range(5)]
    for x in (-.6, 0, .6): m.tube([(x, .1, 1.68), (x * 1.25, .12, 2.55)], [.06, .045], 'Rubber', INK, 8); m.ball((x * 1.25, .12, 2.58), .085, 'Glow', (.25, .95, 1), 10)
    for q in S: m.tube([(q * .42, 0, .85), (q * .50, 0, .42)], .09, 'Rubber', INK, 8); m.tube([(q * .82, 0, 1.25), (q * 1.25, -.05, 1.55)], .08, 'Rubber', INK, 8); m.ball((q * 1.30, -.05, 1.60), .14, 'Shiny', (1, .56, .16), 10)
    new(m, 'Ally09')
    bring('Cast', lambda n: n in ('Judge_Body', 'Judge_Head', 'Judge_Face0', 'Judge_Arm'), 'Ally10', 1.45); bring('Court', lambda n: n == 'Gavel', 'Ally10', 1.9, .5, (1.25, -.3, .02))
    bring('Class', lambda n: n in ('Prof_Body', 'Prof_Head', 'Prof_Face0', 'Prof_Arm'), 'Ally11', 1.35)
    bring('Ghosts', lambda n: n in ('Roomie_Body', 'Roomie_Face1', 'Roomie_Hand'), 'Ally12', 1.45); bring('Ghosts', lambda n: n in ('Cat_Body', 'Cat_Face0'), 'Ally12', 2.0, 0, (1.45, -.25, 0))
    bring('Cast', lambda n: n in ('Goose_Body', 'Goose_Head', 'Goose_Face0', 'Goose_Arm'), 'Ally13', 1.4); m = Mesh('A13'); m.box((1.35, 0, .42), (1.15, .95, .84), 'Kraft', (.80, .56, .34), .03); m.box((1.35, -.485, .42), (.16, .02, .84), 'Plain', (.93, .82, .62), .004); new(m, 'Ally13'); bring('Moving', lambda n: n[:6] == 'Kitty_' and n not in ('Kitty_Open',), 'Ally13', 1.35, 0, (1.35, 0, .84))
    bring('GardenBits', lambda n: n in ('Heron_Body', 'Heron_Head', 'Heron_Wear0'), 'Ally14', 1.7)
    bring('Buses', lambda n: n[:5] == 'Bus5_' and 'Lid' not in n, 'Ally15', .92, -PI / 2)
    # 16 the big crane out of the folded street
    m = Mesh('A16'); R_ = (.90, .26, .24); R2 = (.70, .15, .20); Z = 1.35
    def tri3(a, b, c, col): m.add([a, b, c], [[0, 1, 2]], [[(.1, .1), (.4, .1), (.25, .4)]], 'Paper', col)
    for q in S:
        tri3((0, -.75, Z), (0, .75, Z), (q * .34, 0, Z - .42), R2); tri3((0, -.75, Z), (q * .34, 0, Z - .42), (0, -.1, Z - .62), R2); tri3((0, .75, Z), (0, .1, Z - .62), (q * .34, 0, Z - .42), shade(R2, .85))
        tri3((0, -.42, Z), (0, .42, Z), (q * 1.85, -.05, Z + 1.05), R_); tri3((0, -.42, Z), (q * 1.85, -.05, Z + 1.05), (q * .62, -.55, Z + .18), (.98, .80, .36)); tri3((0, .72, Z - .05), (q * .10, .45, Z - .25), (0, 1.75, Z + .85), R_); tri3((0, -.72, Z - .05), (q * .10, -.45, Z - .25), (0, -1.30, Z + 1.05), R_); tri3((0, -1.30, Z + 1.05), (q * .09, -1.16, Z + .88), (0, -1.78, Z + .78), R2)
    new(m, 'Ally16')
    for k, p in enumerate(('Rabbit', 'Dog', 'Penguin', 'Frog', 'Panda')): bring('Class', lambda n, p=p: n in (p + '_Body', p + '_Head', p + '_Face0'), f'Kid{k}', 2.05)
    rest = [o for v in keep.values() for o in v]
    for o in list(sc.objects):
        if o not in rest: bpy.data.objects.remove(o)
    raw = {o.name for v in keep.values() for o in v if o.name[0] == 'A' and o.name[1:3].isdigit()}
    for o in sc.objects: o['bake'] = False; o['flat'] = 0 if o.name in raw else 1
    global finish_done; w = bpy.data.worlds.new('w'); sc.world = w; w.light_settings.distance = 1.2; sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.render.bake.target = 'VERTEX_COLORS'
    for o in list(sc.objects): o.hide_render = True
    for n in raw: o = bpy.data.objects[n]; o.hide_render = False; bake(o); o.hide_render = True
    for name, obs in keep.items():
        bpy.ops.object.select_all(action='DESELECT')
        for o in obs: o.hide_render = False; o.hide_set(False); o.select_set(True); o.modifiers.clear()
        bpy.context.view_layer.objects.active = obs[0]
        if len(obs) > 1: bpy.ops.object.join()
        o = bpy.context.view_layer.objects.active; o.name = name; o.data.name = name; o['bake'] = False; o['flat'] = 1; o.location = (0, 0, 0)
        for a in list(o.data.color_attributes):
            if a.name != 'Tint': o.data.color_attributes.remove(a)
    finish('Allies')


if __name__ == '__main__':
    what = sys.argv[sys.argv.index('--') + 1]; dict(beast=beast, props=props, stage=stage, allies=allies)[what]()
