# Models for level 04 (stadium), level 05 (gym) and the bear they share.
# blender -b -P sports.py -- bear|stadium|gym      writes <Name>.fbx into the current folder
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
S = (-1, 1); WHITE = (.92, .92, .88); NAVY = (.06, .08, .20); ORANGE = (.95, .30, .08); AQUA = (.10, .72, .66)
HONEY = (.82, .40, .13); FUR = (.50, .20, .08); RED = (.80, .07, .08); BLUE = (.05, .26, .50)


def eye(m, p, rx, rz, d=.03, look=0):
    """white, pupil and sparkle on a face that points to +y"""
    m.ball(p, (rx, d, rz), 'Shiny', (.97, .96, .90), 16); m.ball((p[0] + look, p[1] + d * .75, p[2] - rz * .06), (rx * .58, d * .6, rz * .66), 'Plain', (.03, .015, .05), 14)
    m.ball((p[0] + look + rx * .18, p[1] + d * 1.28, p[2] + rz * .22), (rx * .2, d * .3, rz * .22), 'Glow', (1, 1, 1), 8)


# ---------- the bear ----------
def bear():
    b = Mesh('Bear_Body', (0, 0, .55))
    b.ball((0, 0, .80), (.42, .36, .46), 'Cloth', BLUE, 28, fn=lambda p: (p[0] * (1 - .20 * p[2]), p[1] * (1 - .20 * p[2]), p[2])); b.ball((0, .10, .74), (.30, .29, .32), 'Cloth', WHITE, 22)
    b.ball((0, 0, .58), (.43, .37, .24), 'Cloth', RED, 26); b.tube([(.415 * math.cos(t), .355 * math.sin(t), .70) for t in np.linspace(0, 2 * PI, 30)], .028, 'Cloth', WHITE, 8, False)
    for q in S: b.box((q * .13, -.335, .93), (.07, .03, .24), 'Cloth', WHITE, .012, rot=(-.22, 0, 0)) if q > 0 else b.box((q * .10, -.345, .93), (.07, .03, .24), 'Cloth', WHITE, .012, rot=(-.22, 0, 0))
    b.ball((0, -.38, .60), .12, 'Plain', CREAM, 14); b.build(False)
    h = Mesh('Bear_Head', (0, 0, 1.18)); z = 1.60
    h.ball((0, 0, z), (.60, .52, .50), 'Plain', HONEY, 34, fn=lambda p: (p[0] * (1 - .10 * p[2]), p[1], p[2])); h.ball((0, .40, z - .13), (.27, .22, .19), 'Plain', CREAM, 22); h.ball((0, .60, z - .05), (.095, .06, .065), 'Shiny', (.10, .03, .06), 14)
    h.tube([(-.10, .575, z - .20), (0, .60, z - .235), (.10, .575, z - .20)], .014, 'Plain', (.20, .05, .05), 6)
    for q in S:
        eye(h, (q * .235, .462, z + .04), .078, .115, .045, -q * .012); h.tube([(q * .14, .50, z + .21), (q * .24, .485, z + .245), (q * .33, .43, z + .215)], [.016, .024, .012], 'Plain', FUR, 8)
        h.ball((q * .40, .37, z - .10), (.075, .05, .05), 'Plain', (.95, .36, .26), 12); h.ball((q * .43, -.02, z + .40), (.21, .12, .21), 'Plain', FUR, 20); h.ball((q * .43, .06, z + .40), (.13, .08, .13), 'Plain', CREAM, 16)
    h.tube([(.592 * math.cos(t), .512 * math.sin(t), z + .21 + .02 * math.sin(t)) for t in np.linspace(0, 2 * PI, 40)], .058, 'Cloth', RED, 10, False); h.box((0, .535, z + .235), (.24, .04, .085), 'Cloth', WHITE, .015)
    h.ball((0, -.54, z + .21), (.07, .05, .07), 'Cloth', RED, 12)
    for q in S: h.tube([(0, -.55, z + .20), (q * .07, -.66, z + .10), (q * .10, -.70, z - .04)], [.03, .045, .03], 'Cloth', RED, 8)
    h.build(False)
    for q in S:
        n = 'LR'[q > 0]; a = Mesh('Bear_Arm' + n, (q * .34, 0, 1.06)); a.tube([(q * .30, 0, 1.07), (q * .40, .01, .97), (q * .47, .03, .82), (q * .48, .06, .70)], [.12, .125, .11, .10], 'Plain', HONEY, 14)
        a.tube([(q * .31, 0, 1.07), (q * .40, .01, .97), (q * .435, .018, .90)], [.135, .145, .14], 'Cloth', BLUE, 14); a.tube([(q * .477, .05, .74), (q * .48, .058, .70)], [.118, .118], 'Cloth', WHITE, 14); a.ball((q * .48, .075, .62), (.125, .135, .125), 'Plain', (.96, .94, .90), 18); a.ball((q * .39, .14, .65), (.05, .06, .05), 'Plain', (.96, .94, .90), 10); a.build(False)
        g = Mesh('Bear_Leg' + n, (q * .19, 0, .50)); g.tube([(q * .19, 0, .52), (q * .20, 0, .34), (q * .20, 0, .16)], [.15, .125, .115], 'Plain', HONEY, 14); g.tube([(q * .20, 0, .27), (q * .20, 0, .15)], [.135, .13], 'Cloth', WHITE, 14); g.tube([(q * .20, 0, .22), (q * .20, 0, .20)], .14, 'Cloth', RED, 14)
        g.ball((q * .21, .07, .115), (.15, .24, .115), 'Shiny', ORANGE, 20, fn=lambda p: (p[0], p[1], max(p[2], -.75))); g.box((q * .21, .07, .022), (.27, .42, .045), 'Plain', WHITE, .02); g.build(False)
    c = Mesh('Bear_Scarf', (0, -.28, 1.16))
    k = Mesh('Bear_Collar', (0, 0, 1.16)); k.tube([(.33 * math.cos(t), .30 * math.sin(t), 1.17 + .02 * math.sin(3 * t)) for t in np.linspace(0, 2 * PI, 30)], .085, 'Cloth', RED, 12, False); k.build(False)
    for x, l in ((-.07, .72), (.09, .58)): c.grid((x - .09, -.30, 1.18), (.18, 0, 0), (0, -l, -.10), 3, 10, 'Cloth', RED, fn=lambda p, u, v: (p[0] + .02 * math.sin(v * 5), p[1], p[2] + .05 * math.sin(v * 7)))
    for x, l in ((-.07, .72), (.09, .58)): c.grid((x - .09, -.30 - l * .86, 1.095), (.18, 0, 0), (0, -l * .07, -.008), 3, 1, 'Cloth', WHITE, fn=lambda p, u, v: (p[0], p[1], p[2] + .05 * math.sin(6.2) + .012))
    c.build(False); finish('Bear')


# ---------- shared crowd ----------
SHIRT = [(.85, .22, .18), (.10, .50, .62), (.95, .66, .18), (.40, .22, .62), (.88, .84, .74), (.16, .46, .24), (.92, .45, .55)]
SKIN = [(.90, .62, .42), (.72, .42, .25), (.95, .74, .56)]; HAIR = [(.10, .05, .07), (.26, .11, .06), (.50, .26, .08), (.16, .14, .28)]


def fan(m, p, yaw, rnd, s=1.0):
    m.xf.append(place(p, yaw)); k = s * rnd.uniform(.9, 1.1); c = rnd.choice(SHIRT); sk = rnd.choice(SKIN); up = rnd.random() < .45
    m.ball((0, 0, .34 * k), (.30 * k, .22 * k, .40 * k), 'Cloth', c, 10); m.ball((0, .03, .92 * k), (.27 * k, .25 * k, .27 * k), 'Plain', sk, 10)
    if rnd.random() < .22: m.lathe((0, .02, .98 * k), [(.29 * k, 0), (.25 * k, .16 * k), (0, .24 * k)], 'Cloth', rnd.choice(SHIRT), 10); m.ball((0, .25 * k, 1.0 * k), (.18 * k, .14 * k, .03 * k), 'Cloth', c, 8)
    else: m.ball((0, -.03, 1.00 * k), (.295 * k, .27 * k, .25 * k), 'Plain', rnd.choice(HAIR), 10)
    for q in S:
        m.ball((q * .09 * k, .265 * k, .93 * k), (.03 * k, .02 * k, .05 * k), 'Plain', INK, 6)
        m.tube([(q * .25 * k, 0, .52 * k), (q * .42 * k, .06, (.86 if up else .34) * k)], [.085 * k, .07 * k], 'Plain', sk, 6)
    m.xf.pop()


def star(r, r2=.45, n=5): return [((r if i % 2 == 0 else r * r2) * math.sin(-PI * i / n), (r if i % 2 == 0 else r * r2) * math.cos(PI * i / n)) for i in range(2 * n)]


# ---------- level 04 ----------
def stadium():
    rnd = random.Random(4); C = (0, 6.0)
    arc = lambda r, a, z: (C[0] + r * math.sin(a), C[1] + r * math.cos(a), z)
    m = Mesh('Pitch'); m.grid((-24, -9, 0), (48, 0, 0), (0, 38, 0), 48, 38, 'Pitch', (1, 1, 1), (8, 6.33)); m.build()
    m = Mesh('Lines'); w = .085
    for a, b in (((-6, 6), (6, 6)), ((-6, 6), (-6, 16)), ((6, 6), (6, 16)), ((-15, 16), (15, 16))): d = Vector((b[0] - a[0], b[1] - a[1])); m.box(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, .012), (d.x + w if d.x else w, d.y + w if d.y else w, .014), 'Plain', WHITE, .003)
    pts = [(3.4 * math.cos(t), 6 - 2.5 * math.sin(t), .016) for t in np.linspace(0, PI, 30)]
    for a, b in zip(pts, pts[1:]): d = Vector(b) - Vector(a); m.box((Vector(a) + Vector(b)) / 2, (d.length + .02, w, .014), 'Plain', WHITE, .003, rot=(0, 0, math.atan2(d.y, d.x)))
    m.lathe((0, 1.2, .006), [(.17, 0), (.16, .012), (0, .012)], 'Plain', WHITE, 20); m.build()
    # goal
    m = Mesh('Goal'); g = 16.0
    for q in S: m.tube([(q * 3.82, g, 0), (q * 3.82, g, 3.27)], .10, 'Shiny', WHITE, 16); m.lathe((q * 3.82, g, 0), [(0, 0), (.22, 0), (.24, .05), (.14, .12), (.12, .3), (0, .3)], 'Brass', GOLD, 16); m.ball((q * 3.82, g, 3.27), .17, 'Brass', GOLD, 16); m.tube([(q * 3.82, g, 3.2), (q * 3.7, g + 1.7, 2.3), (q * 3.7, g + 2.0, 0)], .04, 'Shiny', (.3, .33, .5), 8)
    m.tube([(-3.82, g, 3.27), (3.82, g, 3.27)], .10, 'Shiny', WHITE, 16); m.slab([(x * 1.0, 3.62 + y) for x, y in star(.30)], g - .10, g + .05, 'Brass', GOLD, bev=.03); m.build()
    m = Mesh('Net', (0, 17.6, 1.6)); N = (.80, .86, .95)
    back = lambda x, t: (x, g + .05 + 1.75 * min(1, t * 2.2) + .25 * max(0, t - .45), 3.2 - max(0, t - .30) * 4.57 if t > .3 else 3.22 - t * .4)
    for i in range(27): x = -3.75 + 7.5 * i / 26; m.tube([back(x, t) for t in (0, .15, .30, .45, .62, .8, 1)], .011, 'Plain', N, 4, False)
    for t in np.linspace(.05, 1, 15): m.tube([back(-3.75, t), back(0, t + .0), back(3.75, t)], .011, 'Plain', N, 4, False)
    for q in S:
        for k in range(7): m.tube([(q * 3.76, g + .05, .2 + k * .45), (q * 3.74, g + 1.6, .1 + k * .36)], .011, 'Plain', N, 4, False)
        for k in range(1, 6): m.tube([(q * 3.76, g + k * .3, 0), (q * 3.76, g + k * .3, 3.1 - k * .16)], .011, 'Plain', N, 4, False)
    m.build(False)
    # stands
    m = Mesh('Stands'); A0, A1 = math.radians(-112), math.radians(112); T = 10
    for i in range(T):
        r = 17.6 + 1.2 * i; z = 1.7 + .78 * i; n = 64; c = ((.20, .13, .34), (.14, .12, .30))[i % 2]
        m.grid((0, 0, 0), (1, 0, 0), (0, 0, 1), n, 1, 'Plain', tuple(k * .72 for k in c), fn=lambda p, u, v: arc(r, A0 + (A1 - A0) * u, (z - .78 if i else 0) + ((.78 if i else z) * v))); m.grid((0, 0, 0), (1, 0, 0), (0, 1, 0), n, 1, 'Plain', c, fn=lambda p, u, v: arc(r + 1.2 * v, A0 + (A1 - A0) * u, z))
        m.tube([arc(r + .02, A0 + (A1 - A0) * k / 48, z + .01) for k in range(49)], .035, 'Brass', (.85, .42, .12), 6, False)
    r = 17.6 + 1.2 * T; m.grid((0, 0, 0), (1, 0, 0), (0, 0, 1), 64, 4, 'Plain', (.12, .09, .25), fn=lambda p, u, v: arc(r, A0 + (A1 - A0) * u, 1.7 + .78 * (T - 1) + 5.2 * v))
    # roof ring with ribs
    for rr, z in ((29.4, 14.2), (24.6, 15.6)): m.tube([arc(rr, A0 + (A1 - A0) * k / 48, z) for k in range(49)], .20, 'Shiny', (.30, .28, .50), 8)
    for k in range(17): a = A0 + (A1 - A0) * k / 16; m.tube([arc(30.4, a, 8.5), arc(29.6, a, 14.2), arc(24.6, a, 15.6)], [.26, .22, .12], 'Shiny', (.24, .22, .44), 8)
    m.grid((0, 0, 0), (1, 0, 0), (0, 1, 0), 64, 3, 'Plain', (.17, .12, .33), fn=lambda p, u, v: arc(30 - 5.4 * v, A0 + (A1 - A0) * u, 14.4 + 1.4 * v)); m.build()
    for part in range(3):
        m = Mesh(f'Crowd{part}')
        for i in range(T):
            if i % 3 != part: continue
            r = 17.6 + 1.2 * i + .55; n = int((A1 - A0) * r / 1.08)
            for k in range(n):
                a = A0 + (A1 - A0) * (k + .5 + rnd.uniform(-.15, .15)) / n
                if rnd.random() < .88 and abs(math.degrees(a)) % 37 > 1.6: fan(m, arc(r, a, 1.7 + .78 * i), PI - a, rnd, 1.05)
        m.build()
    # LED boards and charged fence
    m = Mesh('Boards'); f = Mesh('Fence'); R = 15.4; K = 44
    for k in range(K):
        a = A0 + (A1 - A0) * (k + .5) / K; w = (A1 - A0) * R / K; p = arc(R, a, .58); c = ((.10, .55, .75), (.72, .10, .52), (.85, .55, .10))[k // 2 % 3]
        m.box(p, (w - .03, .16, 1.10), 'Plain', (.05, .045, .12), .03, rot=(0, 0, -a)); m.box((p[0], p[1], 1.16), (w + .01, .24, .07), 'Shiny', (.32, .30, .5), .02, rot=(0, 0, -a))
        m.xf.append(place(arc(R, a, 0), -a))
        for j in range(3): x = (j - 1) * .40; m.slab([(x - .16, .30), (x - .02, .30), (x + .16, .58), (x - .02, .86), (x - .16, .86), (x + .02, .58)], -.105, -.07, 'Glow', tuple(q * .75 for q in c), bev=.005)
        m.xf.pop()
        if k % 2 == 0: f.lathe(arc(R, a, 1.18), [(0, 0), (.09, 0), (.07, .10), (.05, .3), (.045, 1.7), (.09, 1.75), (.10, 1.85), (0, 1.95)], 'Shiny', (.26, .25, .45), 10); f.ball(arc(R, a, 3.16), .10, 'Glow', (.25, .85, 1), 10)
    for z in (1.7, 2.2, 2.7): f.tube([arc(R, A0 + (A1 - A0) * k / 88, z + .05 * math.sin(k * 2.1)) for k in range(89)], .016, 'Glow', (.15, .65, 1), 5, False)
    m.build(); f.build()
    # floodlights
    m = Mesh('Floods')
    for a in (-100, -58, 58, 100):
        a = math.radians(a); p = arc(32, a, 0); m.tube([p, (p[0], p[1], 19)], [.5, .28], 'Shiny', (.22, .20, .40), 10); m.xf.append(place((p[0], p[1], 20.5), -a)); m.box((0, 0, 0), (6.2, .5, 3.8), 'Plain', (.10, .09, .2), .1)
        for i in range(5):
            for j in range(3): m.lathe(((i - 2) * 1.14, -.26, (j - 1) * 1.12), [(.48, 0), (.50, .06), (.42, .07)], 'Shiny', (.35, .34, .5), 14, axis=(0, -1, 0)); m.lathe(((i - 2) * 1.14, -.27, (j - 1) * 1.12), [(.42, 0), (0, .05)], 'Glow', (1, .95, .80), 14, axis=(0, -1, 0))
        m.xf.pop()
    m.build()
    m = Mesh('Jumbo'); m.xf.append(lambda p: (p[0] * .8, p[1], 10.0 + (p[2] - 12.4) * .8)); c = (0, 30.6, 12.4); m.box(c, (12.4, 1.0, 5.4), 'Plain', (.07, .06, .15), .16); m.box((0, 30.05, 12.4), (11.7, .1, 4.7), 'Plain', (.02, .02, .05), .04)
    for q in S: m.box((0, 30.02, 12.4 + q * 2.5), (12.5, .28, .22), 'Brass', GOLD, .06); m.box((q * 6.1, 30.02, 12.4), (.22, .28, 5.2), 'Brass', GOLD, .06); m.tube([(q * 4, 30.8, 8.5), (q * 4, 30.8, 10)], .3, 'Shiny', (.26, .24, .42), 10); m.slab([(q * 6.1 + x, 15.5 + y) for x, y in star(.75)], 29.9, 30.2, 'Brass', GOLD, bev=.06)
    m.build()
    # ---- actors (face -y, towards the kicker) ----
    b = Mesh('Football'); b.ball((0, 0, 0), .23, 'Football', (1, 1, 1), 32, uvm=1); b.build(False)
    t = Mesh('Target'); oct_ = lambda r: [(r * math.cos(PI / 8 + k * PI / 4), r * math.sin(PI / 8 + k * PI / 4)) for k in range(8)]
    t.slab(oct_(.80), -.07, .09, 'Brass', GOLD, bev=.06); t.slab(oct_(.66), -.10, .0, 'Plain', (.20, .06, .36), bev=.03); t.slab(oct_(.50), -.13, -.05, 'Glow', (.50, .12, .85), bev=.05); t.slab(star(.36), -.19, -.10, 'Shiny', WHITE, bev=.05); t.build(False)
    p = Mesh('Penguin'); DK = (.07, .08, .17)
    p.ball((0, 0, .82), (.46, .40, .78), 'Plain', DK, 28, fn=lambda q: (q[0] * (1 - .22 * q[2]), q[1] * (1 - .22 * q[2]), q[2])); p.ball((0, -.135, .72), (.35, .335, .58), 'Plain', (.92, .90, .84), 24, fn=lambda q: (q[0] * (1 - .18 * q[2]), q[1], q[2]))
    p.ball((0, 0, 1.52), (.40, .37, .36), 'Plain', DK, 26)
    for q in S:
        p.ball((q * .135, -.20, 1.50), (.155, .19, .19), 'Plain', (.92, .90, .84), 16)
        for e in (1,): p.ball((q * .14, -.375, 1.53), (.062, .03, .085), 'Shiny', (.97, .96, .9), 12); p.ball((q * .13, -.40, 1.52), (.036, .016, .052), 'Plain', INK, 10); p.tube([(q * .05, -.395, 1.60), (q * .23, -.35, 1.68)], [.028, .02], 'Plain', INK, 8)
        p.ball((q * .20, -.15, .07), (.17, .25, .07), 'Shiny', (.95, .50, .08), 14); p.ball((q * .47, -.02, .88), (.09, .20, .42), 'Plain', DK, 16, rot=(0, q * -.28, 0)); p.ball((q * .43, 0, 1.18), (.20, .23, .15), 'Shiny', (.78, .10, .18), 18); p.lathe((q * .50, 0, 1.30), [(.05, 0), (.04, .05), (0, .15)], 'Brass', GOLD, 8, axis=(q * .6, 0, 1))
    p.lathe((0, -.36, 1.45), [(.085, 0), (.06, .08), (0, .20)], 'Shiny', (.98, .55, .08), 14, axis=(0, -1, -.15)); p.tube([(.395 * math.cos(t), .365 * math.sin(t), 1.70) for t in np.linspace(0, 2 * PI, 26)], .04, 'Shiny', (.78, .10, .18), 8, False)
    for k in range(5): p.lathe((0, -.20 + k * .10, 1.83 - .05 * abs(k - 1.8)), [(.065, -.03), (.045, .10), (0, .24 - .02 * k)], 'Plain', (.98, .72, .10), 8, axis=(0, .25 * (k - 1), 1))
    p.box((0, -.45, .82), (.07, .03, .30), 'Plain', (.78, .10, .18), .01, rot=(-.08, 0, 0)); p.build(False)
    # octopus keeper
    V_ = (.36, .10, .50); L_ = (.58, .26, .66); o = Mesh('Octo_Body', (0, 15.2, .3)); y = 15.2

    def head(q): k = 1 - .30 * max(0, -q[2]) ** 1.5 + .05 * q[2]; return (q[0] * k, q[1] * k, q[2])
    o.ball((0, y, 1.95), (1.22, 1.02, 1.42), 'Plain', V_, 40, fn=head); o.ball((0, y, .55), (.95, .82, .5), 'Plain', V_, 28)
    for a, e, r in ((.9, .6, .20), (2.2, .8, .16), (1.5, 1.05, .13), (.5, .2, .12), (2.75, .25, .14), (1.2, .28, .09)): d = Vector((math.cos(a) * math.cos(e) * 1.22, -math.sin(a) * math.cos(e) * 1.02, math.sin(e) * 1.42)); o.ball(Vector((0, y, 1.95)) + d * .985, (r, r * .5, r), 'Plain', L_, 12, rot=(0, 0, a - PI / 2))
    for q in S: o.ball((q * .46, y - .84, 1.72), (.42, .26, .46), 'Plain', L_, 24, rot=(0, 0, q * .35))
    o.tube([(-.34, y - .95, 1.02), (-.15, y - 1.0, .93), (.15, y - 1.0, .93), (.34, y - .95, 1.02)], .05, 'Plain', INK, 8)
    for q in S: o.lathe((q * .20, y - 1.0, .95), [(.05, 0), (0, .13)], 'Shiny', WHITE, 8, axis=(0, 0, -1) if q > 0 else (0, 0, -1))
    o.lathe((0, y, 2.55), [(1.20, -.02), (1.22, .10), (1.08, .42), (.75, .74), (.35, .90), (0, .94)], 'Cloth', (.85, .50, .06), 32); o.tube([(1.21 * math.cos(t), y + 1.03 * math.sin(t), 2.60) for t in np.linspace(0, 2 * PI, 40)], .085, 'Cloth', (.12, .08, .22), 10, False)
    o.ball((0, y - 1.05, 2.55), (.92, .50, .07), 'Cloth', (.12, .08, .22), 24); o.slab([(x, 2.98 + z * 1.0) for x, z in star(.30)], y - .98, y - .78, 'Brass', GOLD, bev=.04); o.ball((0, y, 3.50), .13, 'Brass', GOLD, 12); o.build(False)
    for q in S:
        n = 'LR'[q > 0]; p_ = (q * .46, y - 1.02, 1.74); e = Mesh('Octo_Eye' + n, p_); e.ball(p_, (.30, .15, .34), 'Glow', (1, .80, .20), 24, rot=(0, 0, q * .25)); e.build(False)
        e = Mesh('Octo_Pupil' + n, p_); e.box((p_[0], p_[1] - .15, p_[2]), (.27, .05, .19), 'Plain', INK, .09); e.ball((p_[0] + .05, p_[1] - .185, p_[2] + .03), (.03, .012, .03), 'Glow', (1, 1, 1), 8); e.build(False)
        e = Mesh('Octo_Brow' + n, p_); e.tube([(p_[0] - q * .30, p_[1] - .10, p_[2] + .24), (p_[0], p_[1] - .16, p_[2] + .36), (p_[0] + q * .32, p_[1] + .02, p_[2] + .46)], [.05, .10, .05], 'Plain', (.20, .05, .30), 10); e.build(False)
        e = Mesh('Octo_Dizzy' + n, p_)
        e.tube([(p_[0] + (.02 + .23 * t) * math.cos(t * 13), p_[1] - .17, p_[2] + (.02 + .25 * t) * math.sin(t * 13)) for t in np.linspace(0, 1, 30)], .028, 'Plain', INK, 8); e.build(False)
    g = Mesh('Octo_Glove'); g.ball((0, 0, 0), (.36, .20, .38), 'Cloth', (.95, .80, .16), 22); g.ball((0, -.13, -.02), (.24, .11, .24), 'Cloth', (.14, .09, .24), 16)
    for k in range(4): a = (k - 1.5) * .33; g.ball((math.sin(a) * .40, -.02, math.cos(a) * .42), (.105, .12, .19), 'Cloth', (.95, .80, .16), 12, rot=(0, a, 0))
    g.ball((-.37, -.04, .02), (.19, .12, .11), 'Cloth', (.95, .80, .16), 12, rot=(0, .5, 0)); g.lathe((0, 0, -.42), [(.20, -.04), (.23, 0), (.23, .10), (.20, .14)], 'Cloth', (.80, .10, .22), 16); g.build(False)
    s = Mesh('Shard'); s.slab([(-.12, -.08), (.13, -.10), (.04, .14)], -.02, .02, 'Glow', (.60, .16, .95), bev=.01); s.build(False); finish('Stadium')


# ---------- level 05 ----------
def gym():
    rnd = random.Random(5); END = 160; BAY = 8
    m = Mesh('Court'); m.grid((-13, -10, -.42), (26, 0, 0), (0, END + 10, 0), 26, 85, 'Court', (1, 1, 1), (26 * .25, (END + 10) * .25))
    for q in S: m.box((q * 5.6, END / 2, -.41), (.16, END, .012), 'Plain', WHITE, .002)
    for k in range(5): y = 12 + k * 34; m.tube([(3.2 * math.cos(t), y + 3.2 * math.sin(t), -.415) for t in np.linspace(0, 2 * PI, 40)], .05, 'Plain', WHITE, 4, False)
    m.build()
    h = Mesh('Hall'); CW = (.86, .72, .52); WOOD = (.66, .34, .15)
    for q in S:
        h.grid((q * 13, -10 if q < 0 else END, -.4), (0, (END + 10) * -q, 0), (0, 0, 6.6), 60, 4, 'Plain', CW)
        h.grid((q * 13, -10 if q < 0 else END, 16.5), (0, (END + 10) * -q, 0), (0, 0, 5), 60, 3, 'Plain', CW); h.box((q * 12.9, END / 2 - 5, 6.2), (.5, END + 10, .35), 'Wood', WOOD, .08); h.box((q * 12.9, END / 2 - 5, 16.5), (.5, END + 10, .35), 'Wood', WOOD, .08)
        h.grid((q * 13.1, 0, 22.0), (-q * 13.1, 0, 5), (0, END + 10, 0), 8, 60, 'Plain', (.60, .40, .30), fn=lambda p, u, v: (p[0], p[1] - 10, p[2] - .9 * math.sin(u * PI) * 0))
    for i in range(22):
        y = -8 + i * BAY
        for q in S:
            pts = [(q * 12.75, y, -.4), (q * 12.7, y, 9), (q * 12.3, y, 15.5), (q * 10.2, y, 20), (q * 5.5, y, 23.6), (0, y, 25.2)]; h.tube(pts, [.42, .40, .38, .34, .30, .28], 'Wood', WOOD, 8)
            h.tube([(q * 11.6, y, 17.6), (q * 5.5, y, 18.6), (0, y, 19.0)], .07, 'Shiny', (.80, .82, .86), 6); h.tube([(q * 5.5, y, 18.6), (q * 5.5, y, 23.5)], .05, 'Shiny', (.80, .82, .86), 6)
            if i == 21: continue
            for k in range(4): h.box((q * 12.9, y + BAY * (k + 1) / 4, 11.3), (.14, .12, 10.2), 'Plain', WHITE, .03)
            for z in (9.6, 13.0): h.box((q * 12.9, y + BAY / 2, z), (.12, BAY, .12), 'Plain', WHITE, .03)
            for k in range(3): h.box((q * 12.78, y + BAY * (k + .5) / 3, 4.3), (.22, BAY / 3 - .08, 2.9), 'Cloth', ((.07, .28, .52), (.86, .26, .10), (.07, .28, .52))[k], .09)
        h.tube([(0, y, 25.2), (0, y + BAY, 25.2)], .16, 'Wood', WOOD, 8)
    for y, n in ((END, -1), (-10, 1)):
        h.grid((-13 if n < 0 else 13, y, -.4), (26 * (1 if n < 0 else -1), 0, 0), (0, 0, 26), 14, 14, 'Plain', (.10, .20, .42))
        for k in range(7): a = k * PI / 6; h.box((0, y + n * .1, 11), (.5, .1, 30), 'Plain', (.14, .27, .52), .02, rot=(0, a, 0))
    h.build()
    b = Mesh('Bleachers')
    for q in S:
        for j in range(5):
            x = 8.0 + j * .95; z = .5 + j * .72; c = ((.10, .30, .52), (.13, .38, .60))[j % 2]
            b.box((q * x, END / 2 - 4, z / 2 - .2), (.95, END + 4, z + .4), 'Plain', tuple(k * .7 for k in c), .03); b.box((q * x, END / 2 - 4, z + .03), (.80, END + 4, .10), 'Plain', (.92, .55, .22) if j % 2 == 0 else (.95, .76, .46), .04)
        b.tube([(q * 7.45, -6, 1.5), (q * 7.45, END - 2, 1.5)], .05, 'Shiny', WHITE, 8)
        for k in range(40): b.tube([(q * 7.45, -6 + k * 4.1, .5), (q * 7.45, -6 + k * 4.1, 1.5)], .04, 'Shiny', WHITE, 6)
    b.build()
    for part in range(3):
        m = Mesh(f'Crowd{part}')
        for q in S:
            for j in range(5):
                if j % 3 != part: continue
                for k in range(int(END / 1.25)):
                    if rnd.random() < .60: fan(m, (q * (8.0 + j * .95), -5 + k * 1.25 + rnd.uniform(-.2, .2), .58 + j * .72), q * PI / 2, rnd, .95)
        m.build()
    m = Mesh('Banners')
    for i in range(20):
        for q in S:
            y = i * BAY; c = ((.90, .26, .08), (.06, .50, .48), (.95, .66, .16))[(i + (q > 0)) % 3]; x = q * 11.9
            m.tube([(x, y - 1.25, 13.2), (x, y + 1.25, 13.2)], .06)
            m.grid((x, y - 1.1 if q > 0 else y + 1.1, 9.0), (0, 2.2 * q, 0), (0, 0, 4.1), 10, 12, 'Cloth', c, fn=lambda p, u, v: (p[0] - q * .10 * math.sin(u * 6.3 + v * 3) * (1 - v), p[1], p[2] + (.55 * abs(u - .5) * 2 * (1 - v) if v < .2 else 0)))
            for dx, dz, r in ((0, -.18, .42), (-.46, .36, .17), (-.16, .56, .18), (.16, .56, .18), (.46, .36, .17)): m.ball((x - q * .16, y + dx, 11.0 + dz), (.07, r, r * .9), 'Cloth', CREAM, 14)
    m.build()

    def deck(name, w, l, col, mat='Plain', arrow=True, trim=CREAM, pivot=(0, 0, 0)):
        d = Mesh(name, pivot); d.box((0, 0, -.44), (w - .35, l - .35, .34), 'Plain', (.07, .12, .28), .12); d.box((0, 0, -.25), (w + .06, l + .06, .22), 'Plain', trim, .08)
        if mat == 'Court': d.grid((-w / 2 + .12, -l / 2 + .12, .001), (w - .24, 0, 0), (0, l - .24, 0), 8, 8, 'Court', (1, 1, 1), (w * .25, l * .25)); d.box((0, 0, -.11), (w, l, .22), 'Plain', col, .06)
        else: d.box((0, 0, -.10), (w, l, .20), mat, col, .06); d.box((0, 0, -.01), (w - .55, l - .55, .035), mat, tuple(min(1, k * 1.25) for k in col), .015)
        for q in S:
            for r in S: d.ball((q * (w / 2 - .20), r * (l / 2 - .20), .0), (.10, .10, .06), 'Brass', GOLD, 12)
            for k in range(max(2, int(l / 1.1))): d.box((q * (w / 2 + .03), -l / 2 + (k + .5) * l / max(2, int(l / 1.1)), -.25), (.03, .42, .10), 'Plain', col, .01)
        if arrow:
            for k in range(2 if l > 3 else 1):
                for q in S: d.box((q * .30, -.35 + k * .7, .016), (.78, .20, .022), 'Plain', WHITE, .008, rot=(0, 0, -q * .62))
        return d
    for i, l in enumerate((5, 7, 5, 6, 6)): deck(f'DeckFlag{i}', 5, l, AQUA, 'Court', False).build(False)
    deck('DeckRun', 4.4, 5.45, (.16, .30, .60)).build(False); deck('DeckLift', 5, 6, (.95, .62, .10)).build(False); deck('DeckCrumble', 3.8, 3.35, (.48, .20, .70), arrow=False).build(False); deck('DeckMove', 4.1, 3.8, (.10, .46, .80)).build(False)
    deck('FlipRed', 2.8, 3.0, (.90, .12, .16), arrow=False).build(False); deck('FlipBlue', 2.8, 3.0, (.10, .28, .88), arrow=False).build(False); deck('DeckAlley', 6.4, 18, AQUA, 'Court', False).build(False); deck('Podium', 4, 3, (.95, .62, .10), 'Court', False).build(False)
    for name, c in (('Pad', ORANGE), ('PadGold', (.98, .66, .08))):
        d = Mesh(name); d.box((0, 0, -.40), (4.4, 3.6, .34), 'Plain', (.07, .12, .28), .12)
        for q in S: d.box((q * 2.08, 0, -.10), (.26, 3.6, .30), 'Cloth', c, .10); d.box((0, q * 1.68, -.10), (3.9, .26, .30), 'Cloth', c, .10)
        for k in range(9):
            for q in S: d.tube([(-1.75 + k * .44, q * 1.56, -.08), (-1.75 + k * .44, q * 1.36, -.06)], .03, 'Shiny', WHITE, 6)
        d.build(False); t = Mesh(name + 'Cap'); t.box((0, 0, -.06), (3.75, 2.85, .07), 'Cloth', (.10, .10, .24), .03)
        for k in range(3):
            for q in S: t.box((q * .42, -.80 + k * .72, -.015), (1.10, .24, .025), 'Plain', c, .01, rot=(0, 0, -q * .62))
        t.build(False)
    r = Mesh('Hoop'); r.tube([(2.25 * math.cos(t), 0, 2.25 * math.sin(t)) for t in np.linspace(0, 2 * PI, 72)], .15, 'Shiny', (1, .52, .05), 14, False); r.tube([(2.25 * math.cos(t), -.10, 2.25 * math.sin(t)) for t in np.linspace(0, 2 * PI, 72)], .075, 'Glow', (1, .62, .12), 8, False)
    for k in range(8):
        a = k * PI / 4 + PI / 8; d = Vector((math.cos(a), 0, math.sin(a))); r.box(d * 2.25, (.36, .42, .42), 'Plain', WHITE, .08, rot=(0, -a, 0)); r.xf.append(lambda p, d=d, a=a: (d.x * 2.62 + p[0], p[1], d.z * 2.62 + p[2])); r.slab(star(.19), -.05, .05, 'Brass', GOLD, bev=.02); r.xf.pop()
    r.build(False)
    f = Mesh('FlagPole'); f.lathe((0, 0, 0), [(0, 0), (.30, 0), (.32, .06), (.16, .16), (.06, .22), (.045, 2.8), (0, 2.8)], 'Shiny', WHITE, 16); f.ball((0, 0, 2.9), .15, 'Brass', GOLD, 16); f.build(False)
    f = Mesh('FlagCloth', (0, 0, 2.2)); f.grid((.05, 0, 1.85), (1.35, 0, 0), (0, 0, .85), 14, 6, 'Cloth', (.9, .9, .9), fn=lambda p, u, v: (p[0], .09 * math.sin(u * 7) * u, p[2] + (.5 - v) * .28 * u)); f.build(False)
    s = Mesh('Finish'); s.box((0, 0, 0), (9.4, .5, 6.3), 'Plain', (.08, .10, .24), .16); s.box((0, -.25, 0), (8.8, .12, 5.7), 'Brass', GOLD, .05); s.box((0, -.32, 0), (8.2, .12, 5.1), 'Plain', ORANGE, .05); s.lathe((0, -.38, 0), [(2.25, 0), (2.2, .12), (1.95, .16), (1.9, .10), (0, .10)], 'Brass', GOLD, 40, axis=(0, -1, 0)); s.lathe((0, -.46, 0), [(1.85, 0), (1.75, .24), (1.3, .38), (0, .44)], 'Shiny', (.90, .08, .10), 40, axis=(0, -1, 0))
    for dx, dz, r_ in ((0, -.30, .66), (-.78, .42, .28), (-.28, .80, .30), (.28, .80, .30), (.78, .42, .28)): s.ball((dx, -.86, dz), (r_, .10, r_ * .9), 'Plain', WHITE, 18)
    for k in range(26):
        t = k / 26 * 4; e = int(t); u = t - e; x, z = ((-4.25 + 8.5 * u, 2.7), (4.25, 2.7 - 5.4 * u), (4.25 - 8.5 * u, -2.7), (-4.25, -2.7 + 5.4 * u))[e]; s.ball((x, -.34, z), .13, 'Glow', (1, .85, .45), 10)
    for q in S:
        for k in range(3): s.tube([(q * (2.75 + k * .42), -.40, -1.5 - .2 * k), (q * (3.0 + k * .42), -.40, 0), (q * (2.75 + k * .42), -.40, 1.5 + .2 * k)], .075, 'Plain', WHITE, 6)
    s.build(False)
    c = Mesh('Coin'); c.lathe((0, -.06, 0), [(0, 0), (.24, 0), (.26, .0), (.33, -.02), (.36, .02), (.36, .10), (.33, .14), (.26, .12), (0, .12)], 'Brass', (1, .66, .14), 24, axis=(0, 1, 0))
    for y in (-.065, .065): c.tube([(0, y, -.24), (0, y, .24)], .018, 'Brass', (.75, .34, .06), 6); c.tube([(-.24, y, 0), (.24, y, 0)], .018, 'Brass', (.75, .34, .06), 6); [c.tube([(q * .20, y, -.16), (q * .10, y, 0), (q * .20, y, .16)], .018, 'Brass', (.75, .34, .06), 6) for q in S]
    c.build(False); e = Mesh('Star'); e.slab(star(.62, .52), -.16, .16, 'Glow', (.22, .85, .45), bev=.14)
    for q in S: e.ball((q * .13, -.17, .05), (.045, .03, .10), 'Plain', INK, 10)
    e.build(False); g = Mesh('GiantBall'); g.ball((0, 0, 0), 1.15, 'Basket', (1, 1, 1), 40, uvm=1); g.build(False); finish('Gym')


{'bear': bear, 'stadium': stadium, 'gym': gym}[sys.argv[-1]]()
print('SPORTS DONE', sys.argv[-1])
