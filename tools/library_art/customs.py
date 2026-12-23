# Papercraft airport for level 07: terminal, customs desk, globe, documents and the paper travellers.
# blender -b -P customs.py -- customs|travelers      writes <Name>.fbx into the current folder
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
S = (-1, 1); CUT = (.97, .95, .89); WHITE = (.96, .95, .91); KRAFT = (.80, .55, .33); NAVY = (.07, .12, .28); AQUA = (.22, .62, .66); CORAL = (.93, .36, .26)
SUN = (.98, .70, .20); LEAF = (.22, .55, .30); ROSE = (.95, .48, .50); DARK = (.07, .045, .09); SKY = (.42, .72, .88); SAND = (.92, .80, .60); BLUE = (.05, .26, .50)


# ---------- cut paper ----------
def ell(x, z, rx, rz, n=30, p=1.0): return [(x + rx * math.copysign(abs(math.cos(t)) ** p, math.cos(t)), z + rz * math.copysign(abs(math.sin(t)) ** p, math.sin(t))) for t in (2 * PI * k / n for k in range(n))]
def sym(half): return half + [(-x, z) for x, z in half[::-1] if abs(x) > 1e-6]


def spline(p, k=5):
    o = []; n = len(p)
    for i in range(n):
        a, b, c, d = (Vector(p[(i + j) % n]) for j in (-1, 0, 1, 2))
        for t in (j / k for j in range(k)): o.append(tuple(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    return o


def soft(p, k=2):
    """round the corners, keep the edges"""
    for _ in range(k): p = [q for a, b in zip(p, p[1:] + p[:1]) for q in ((a[0] * .8 + b[0] * .2, a[1] * .8 + b[1] * .2), (a[0] * .2 + b[0] * .8, a[1] * .2 + b[1] * .8))]
    return p


def rect(x, z, w, h, r=.04): return soft([(x - w / 2, z - h / 2), (x + w / 2, z - h / 2), (x + w / 2, z + h / 2), (x - w / 2, z + h / 2)], 2) if r else [(x - w / 2, z - h / 2), (x + w / 2, z - h / 2), (x + w / 2, z + h / 2), (x - w / 2, z + h / 2)]
def puffy(x, z, rx, rz, n, depth=.16, k=8): return [(x + rx * (1 - depth + depth * abs(math.sin(n * t / 2))) * math.cos(t), z + rz * (1 - depth + depth * abs(math.sin(n * t / 2))) * math.sin(t)) for t in (2 * PI * i / (n * k) for i in range(n * k))]
def turn(p, a, x=0, z=0): return [(x + (q[0] - x) * math.cos(a) - (q[1] - z) * math.sin(a), z + (q[0] - x) * math.sin(a) + (q[1] - z) * math.cos(a)) for q in p]
def stroke(pts, r):
    """flat ribbon along a path, round ends"""
    pts = [Vector(p) for p in pts]; a, b = [], []; n = len(pts)
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized(); w = r[i] if hasattr(r, '__len__') else r; q = Vector((-d[1], d[0])) * w; a.append(tuple(p - q)); b.append(tuple(p + q))
    return a + b[::-1]


def grow(p, r):
    n = len(p); o = []
    for i in range(n):
        a, b, c = Vector(p[i - 1]), Vector(p[i]), Vector(p[(i + 1) % n]); u = (b - a).normalized(); w = (c - b).normalized(); m = Vector((u[1] + w[1], -u[0] - w[0]))
        m = m.normalized() if m.length > 1e-6 else Vector((u[1], -u[0])); o.append(tuple(b + m * min(2.2, 1 / max(.4, m.dot(Vector((u[1], -u[0])))) ) * r))
    return o


def card(m, p, y, col, mat='Paper', t=.028, rim=.018, grad=.17, den=.42, cut=CUT):
    """one sheet of coloured paper facing -y, with a white cut edge and a soft painted gradient"""
    if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(p, p[1:] + p[:1])) < 0: p = p[::-1]
    lo = min(q[1] for q in p); hi = max(q[1] for q in p); n = len(p); big = grow(p, rim) if rim else p
    tone = lambda v: tuple(c * (1 - grad + grad * 1.35 * (v[2] - lo) / max(hi - lo, .01)) for c in col)
    if rim or t > .004:
        v = [(q[0], y, q[1]) for q in big] + [(q[0], y + t, q[1]) for q in big]
        m.add(v, [list(range(n)), list(range(2 * n - 1, n - 1, -1))] + [[i, i + n, (i + 1) % n + n, (i + 1) % n] for i in range(n)], [[(v[i][0] * den, v[i][2] * den) for i in q] for q in [list(range(n)), list(range(2 * n - 1, n - 1, -1))] + [[i, i + n, (i + 1) % n + n, (i + 1) % n] for i in range(n)]], 'Paper', cut if rim else col)
    m.add([(q[0], y - .007, q[1]) for q in p], [list(range(n))], [[(q[0] * den, q[1] * den) for q in p]], mat, tone)


def done(m, flat=True, still=False):
    o = m.build(still)
    if flat: o['flat'] = 1
    return o


# ---------- travellers ----------
FUR = (1, 1, 1); SHADE = (.66, .62, .62); INNER = (.98, .62, .60)


def eyes(name, x, rx=.082, rz=.125, white=0):
    m = Mesh(name)
    for q in S:
        if white: card(m, ell(q * x, 0, white, white * 1.04), -.262, WHITE, rim=.010, t=.02, grad=.05)
        card(m, ell(q * x - q * .012, -.005, rx, rz, 22), -.285, DARK, rim=0, t=.006, grad=0); card(m, ell(q * x - q * .012 + rx * .32, rz * .42, rx * .36, rz * .32, 12), -.298, (1, 1, 1), rim=0, t=.003, grad=0); card(m, ell(q * x - q * .012 - rx * .3, -rz * .45, rx * .2, rz * .17, 10), -.298, (1, 1, 1), rim=0, t=.003, grad=0)
    done(m)


def mouth(m, z, w=.10, col=DARK, y=-.275): card(m, stroke([(w * math.cos(t) * 1.0, z - w * .55 * math.sin(t)) for t in np.linspace(PI, 0, 12)], .014), y, col, rim=0, t=.004, grad=0)
def blush(m, x, z, r=.09): [card(m, ell(q * x, z, r * 1.2, r * .75, 18), -.235, (.99, .46, .40), rim=0, t=.004, grad=.05) for q in S]


def heads():
    tri = lambda q, a: soft([(q * x, z) for x, z in a], 2)
    # cat
    h = Mesh('CatHead')
    for q in S: card(h, tri(q, [(.14, .34), (.64, .12), (.62, .84)]), -.05, FUR, 'Fur'); card(h, tri(q, [(.28, .38), (.56, .26), (.55, .66)]), -.085, INNER, rim=0)
    card(h, spline(sym([(0, -.48), (.38, -.45), (.66, -.22), (.68, .08), (.50, .38), (.2, .45), (0, .45)])), -.16, FUR, 'Fur')
    for x, l in ((0, .24), (-.15, .17), (.15, .17)): card(h, soft([(x - .035, .43 - abs(x) * .18), (x + .035, .43 - abs(x) * .18), (x + .012, .43 - l), (x - .012, .43 - l)], 1), -.178, SHADE, 'Fur', rim=0, t=.004)
    for q in S:
        card(h, ell(q * .115, -.22, .155, .125), -.215, WHITE, rim=.008, t=.02, grad=.08)
        for a in (-.12, .10): card(h, stroke([(q * .36, -.18 + a * .3), (q * .74, -.16 + a)], [.012, .005]), -.2, DARK, rim=0, t=.003, grad=0)
    card(h, soft([(-.07, -.12), (.07, -.12), (0, -.20)], 1), -.25, ROSE, rim=0, t=.012); mouth(h, -.25, .09); blush(h, .45, -.14); done(h); eyes('CatEyes', .27)
    # rabbit
    h = Mesh('RabbitHead')
    for q in S: card(h, turn(ell(q * .24, .80, .155, .52, 30, .9), -q * .13, q * .2, .3), -.05, FUR, 'Fur'); card(h, turn(ell(q * .24, .80, .078, .38, 24, .9), -q * .13, q * .2, .3), -.085, INNER, rim=0)
    card(h, spline(sym([(0, -.47), (.36, -.45), (.60, -.22), (.58, .10), (.40, .38), (0, .46)])), -.16, FUR, 'Fur')
    card(h, rect(-.045, -.335, .085, .13), -.215, (1, 1, 1), rim=.006, t=.01); card(h, rect(.045, -.335, .085, .13), -.215, (1, 1, 1), rim=.006, t=.01)
    for q in S: card(h, ell(q * .10, -.20, .135, .105), -.23, WHITE, rim=.008, t=.014, grad=.08)
    card(h, ell(0, -.125, .06, .042, 16), -.255, ROSE, rim=0, t=.012); blush(h, .42, -.14); done(h); eyes('RabbitEyes', .25, .075, .13)
    # frog
    h = Mesh('FrogHead')
    for q in S: card(h, ell(q * .36, .34, .25, .25), -.12, FUR, 'Fur')
    card(h, spline(sym([(0, -.42), (.46, -.39), (.76, -.14), (.66, .14), (.34, .27), (0, .27)])), -.16, FUR, 'Fur'); card(h, spline(sym([(0, -.39), (.42, -.36), (.62, -.2), (.3, -.17), (0, -.16)])), -.2, (1, 1, .86), rim=.006, t=.02)
    card(h, stroke([(.52 * math.cos(t), -.06 - .13 * math.sin(t)) for t in np.linspace(PI, 0, 20)], .015), -.24, DARK, rim=0, t=.004, grad=0)
    for q in S: card(h, ell(q * .07, .06, .018, .028, 8), -.2, DARK, rim=0, t=.003, grad=0)
    blush(h, .56, -.08, .08); done(h); eyes('FrogEyes', .36, .085, .105, .165)
    # duck
    h = Mesh('DuckHead')
    for a, l in ((-.5, .24), (0, .34), (.45, .26)): card(h, turn(ell(0, .48 + l / 2, .07, l * .62, 18), a, 0, .40), -.08, FUR, 'Fur')
    card(h, ell(0, 0, .56, .50, 34, .94), -.16, FUR, 'Fur'); card(h, spline(sym([(0, -.34), (.16, -.31), (.22, -.20), (.0, -.19)])), -.21, (.86, .34, .10), rim=.006, t=.02)
    card(h, spline(sym([(0, -.22), (.20, -.23), (.34, -.14), (.20, -.02), (0, .03)])), -.25, (.98, .56, .12), rim=.010, t=.03)
    for q in S: card(h, ell(q * .06, -.06, .016, .012, 8), -.262, (.5, .2, .05), rim=0, t=.003, grad=0)
    blush(h, .42, -.10); done(h); eyes('DuckEyes', .26, .07, .11)
    # pig
    h = Mesh('PigHead')
    card(h, ell(0, -.02, .64, .48, 34, .92), -.16, FUR, 'Fur')
    for q in S: card(h, tri(q, [(.18, .40), (.60, .22), (.58, .60), (.40, .62)]), -.19, SHADE, 'Fur')
    card(h, ell(0, -.15, .215, .15, 26, .9), -.24, (.82, .74, .74), 'Fur', rim=.010, t=.05)
    for q in S: card(h, ell(q * .085, -.145, .034, .058, 14), -.262, (.45, .16, .18), rim=0, t=.003, grad=0)
    mouth(h, -.35, .09, y=-.2); blush(h, .47, -.14); done(h); eyes('PigEyes', .29, .068, .10)
    # shiba
    h = Mesh('DogHead')
    for q in S: card(h, tri(q, [(.16, .32), (.60, .14), (.54, .74)]), -.05, FUR, 'Fur'); card(h, tri(q, [(.28, .36), (.52, .26), (.48, .60)]), -.085, INNER, rim=0)
    card(h, spline(sym([(0, -.50), (.30, -.48), (.62, -.28), (.70, -.06), (.54, .34), (.2, .44), (0, .43)])), -.16, FUR, 'Fur'); card(h, spline(sym([(0, -.48), (.28, -.455), (.56, -.27), (.60, -.10), (.34, -.12), (.14, .0), (0, .03)])), -.2, WHITE, rim=.004, t=.02, grad=.08)
    for q in S: card(h, ell(q * .25, .235, .062, .045, 14), -.2, WHITE, rim=0, t=.004)
    card(h, ell(0, -.12, .085, .062, 18), -.25, DARK, rim=.005, t=.02, grad=0); card(h, spline(sym([(0, -.39), (.065, -.36), (.07, -.26), (0, -.25)])), -.235, ROSE, rim=0, t=.005); mouth(h, -.21, .13, y=-.262); blush(h, .46, -.15); done(h); eyes('DogEyes', .26, .072, .10)
    # elephant
    h = Mesh('ElephantHead')
    for q in S: card(h, spline([(q * .30, .30), (q * .62, .52), (q * 1.0, .34), (q * 1.02, -.12), (q * .72, -.44), (q * .36, -.26)]), -.05, FUR, 'Fur'); card(h, spline([(q * .48, .22), (q * .66, .36), (q * .88, .22), (q * .88, -.08), (q * .70, -.28), (q * .5, -.14)]), -.085, INNER, rim=0)
    card(h, spline(sym([(0, -.36), (.30, -.32), (.46, -.06), (.44, .26), (.22, .46), (0, .47)])), -.16, FUR, 'Fur')
    for q in S: card(h, soft([(q * .15, -.20), (q * .25, -.18), (q * .30, -.46), (q * .24, -.46)], 2), -.2, WHITE, rim=.005, t=.02)
    card(h, stroke([(0, .04), (0, -.14), (.015, -.32), (.06, -.50), (.17, -.60), (.28, -.55)], [.12, .115, .10, .085, .07, .05]), -.25, (.92, .9, .9), 'Fur', t=.04)
    for z in (-.10, -.20, -.30): card(h, stroke([(-.075, z), (.075, z - .004)], .006), -.262, SHADE, 'Fur', rim=0, t=.002)
    blush(h, .34, -.10, .07); done(h); eyes('ElephantEyes', .245, .06, .095)
    # koala
    h = Mesh('KoalaHead')
    for q in S: card(h, puffy(q * .56, .30, .32, .31, 9, .12), -.05, FUR, 'Fur'); card(h, ell(q * .56, .28, .18, .18), -.085, (.98, .86, .84), rim=0)
    card(h, spline(sym([(0, -.47), (.34, -.44), (.60, -.18), (.57, .18), (.34, .42), (0, .46)])), -.16, FUR, 'Fur'); card(h, spline(sym([(0, -.46), (.22, -.43), (.30, -.28), (0, -.22)])), -.19, WHITE, rim=0, t=.005)
    card(h, ell(0, -.04, .125, .20, 24, .9), -.25, (.10, .08, .13), rim=.008, t=.04, grad=.3); card(h, ell(-.035, .06, .03, .045, 10), -.262, (.55, .55, .62), rim=0, t=.003); mouth(h, -.29, .08, y=-.21); blush(h, .42, -.14); done(h); eyes('KoalaEyes', .27, .062, .085)


def shoes(m, col):
    for q in S: card(m, rect(q * .25, .24, .24, .42), .03, (.16, .17, .30)); card(m, soft([(q * .25 - .17, .0), (q * .25 + .17, .0), (q * .25 + .15, .15), (q * .25 - .15, .15)], 2), 0, col)


def bodies():
    b = Mesh('BodyA'); shoes(b, (.40, .20, .12)); card(b, spline(sym([(0, .36), (.42, .34), (.72, .42), (.64, .95), (.54, 1.42), (.28, 1.64), (0, 1.66)])), -.05, FUR, 'Coat')
    card(b, soft([(-.23, 1.66), (0, .92), (.23, 1.66)], 1), -.068, WHITE, rim=0, t=.004); card(b, soft([(-.055, 1.50), (.055, 1.50), (.085, 1.12), (0, 1.02), (-.085, 1.12)], 1), -.085, CORAL, rim=.006, t=.012); card(b, rect(0, 1.53, .13, .09), -.10, (.80, .24, .18), rim=0, t=.008)
    for q in S: card(b, soft([(q * .16, 1.69), (q * .36, 1.56), (q * .32, 1.24), (q * .02, .92)], 1), -.092, (.78, .78, .80), 'Coat', rim=.008, t=.015); card(b, rect(q * .40, .74, .26, .05), -.072, (.70, .70, .72), 'Coat', rim=0, t=.012)
    for z in (.80, .60): card(b, ell(0, z, .045, .045, 14), -.09, SUN, rim=0, t=.016)
    done(b)
    b = Mesh('BodyB'); shoes(b, (.75, .20, .24)); hem = [(-.84 + 1.68 * k / 28, .40 - .055 * abs(math.sin(k * PI / 4))) for k in range(29)]
    card(b, hem + [(.60, .92), (.50, 1.40), (.26, 1.64), (-.26, 1.64), (-.50, 1.40), (-.60, .92)], -.05, FUR, 'Coat'); card(b, stroke([(-.63, .94), (0, .90), (.63, .94)], .055), -.075, (.55, .28, .16), rim=.006, t=.015); card(b, rect(0, .90, .16, .15), -.095, SUN, rim=0, t=.015)
    for q in S: card(b, spline([(0, 1.62), (q * .20, 1.70), (q * .38, 1.54), (q * .26, 1.36), (q * .05, 1.44)]), -.085, WHITE, rim=.006, t=.015)
    for z in (1.22, 1.08): card(b, ell(0, z, .036, .036, 12), -.075, WHITE, rim=0, t=.012)
    done(b)
    b = Mesh('BodyC'); card(b, spline(sym([(0, 1.36), (.34, 1.42), (.50, 1.64), (.40, 1.84), (0, 1.90)])), .02, (.80, .80, .82), 'Coat'); shoes(b, (.92, .90, .86)); card(b, spline(sym([(0, .38), (.46, .36), (.68, .46), (.66, .95), (.56, 1.40), (.30, 1.62), (0, 1.62)])), -.05, FUR, 'Coat')
    card(b, stroke([(-.66, .45), (0, .40), (.66, .45)], .05), -.07, (.74, .74, .76), 'Coat', rim=0, t=.012); card(b, soft([(-.36, .56), (.36, .56), (.26, .88), (-.26, .88)], 1), -.075, (.84, .84, .86), 'Coat', rim=.008, t=.015)
    card(b, [((.19 if i % 2 == 0 else .085) * math.sin(PI * i / 5), 1.15 + (.19 if i % 2 == 0 else .085) * math.cos(PI * i / 5)) for i in range(10)], -.075, WHITE, rim=0, t=.012)
    for q in S: card(b, stroke([(q * .12, 1.58), (q * .13, 1.42), (q * .11, 1.30)], .015), -.085, WHITE, rim=0, t=.01); card(b, ell(q * .11, 1.28, .025, .035, 10), -.09, SUN, rim=0, t=.01)
    done(b)
    a = Mesh('PaperArm'); card(a, spline([(-.11, .04), (.11, .04), (.135, -.30), (.13, -.58), (-.13, -.58), (-.135, -.30)]), 0, FUR, 'Coat'); card(a, ell(0, -.69, .13, .14, 22), .012, FUR, 'Fur'); card(a, rect(0, -.56, .27, .08), -.018, (.78, .78, .80), 'Coat', rim=0, t=.010); done(a)


def extras():
    g = Mesh('Glasses')
    for q in S: g.tube([(q * .25 + .175 * math.cos(t), -.33, .17 * math.sin(t)) for t in np.linspace(0, 2 * PI, 26)], .024, 'Shiny', (.12, .16, .34), 8, False)
    g.tube([(-.08, -.33, .02), (0, -.34, .05), (.08, -.33, .02)], .02, 'Shiny', (.12, .16, .34), 8); [g.tube([(q * .42, -.33, .03), (q * .60, -.20, .05)], .018, 'Shiny', (.12, .16, .34), 8) for q in S]; done(g)
    h = Mesh('Beret'); card(h, spline([(-.46, -.10), (.46, -.12), (.62, .10), (.34, .30), (-.10, .28), (-.50, .12)]), -.22, (.82, .16, .20)); card(h, stroke([(.10, .28), (.14, .40)], .03), -.2, (.82, .16, .20)); card(h, stroke([(-.45, -.10), (0, -.06), (.45, -.11)], .04), -.25, (.50, .08, .12), rim=0, t=.01); done(h)
    h = Mesh('Straw'); card(h, spline(sym([(0, -.02), (.34, -.02), (.40, .10), (.32, .36), (0, .42)])), -.20, (.95, .80, .46)); card(h, ell(0, -.06, .80, .13, 34), -.235, (.97, .83, .50)); card(h, stroke([(-.38, .06), (0, .02), (.38, .06)], .05), -.222, (.16, .42, .72), rim=0, t=.008); done(h)
    h = Mesh('Cap'); card(h, spline(sym([(0, -.10), (.44, -.12), (.50, .06), (.30, .30), (0, .35)])), -.21, (.18, .52, .34)); card(h, spline([(-.46, -.16), (.50, -.17), (.86, -.12), (.60, -.02), (-.40, -.04)]), -.25, (.13, .40, .26)); card(h, ell(0, .10, .11, .11, 20), -.25, WHITE, rim=0, t=.008); done(h)
    h = Mesh('Bow')
    for q in S: card(h, spline([(q * .03, .0), (q * .24, .17), (q * .34, .04), (q * .26, -.15)]), -.25, (.95, .34, .52))
    card(h, ell(0, 0, .075, .085, 16), -.275, (.80, .20, .40), rim=.006, t=.015); done(h)
    h = Mesh('Phones'); card(h, stroke([(.66 * math.cos(t), .58 * math.sin(t)) for t in np.linspace(.06, PI - .06, 26)], .045), -.21, (.20, .22, .36))
    for q in S: card(h, ell(q * .67, -.02, .13, .19, 22, .85), -.25, (.98, .62, .16)); card(h, ell(q * .67, -.02, .06, .10, 16, .85), -.27, (.20, .22, .36), rim=0, t=.008)
    done(h)
    h = Mesh('Scarf'); card(h, spline([(-.40, .05), (0, -.03), (.40, .05), (.42, -.10), (0, -.22), (-.42, -.10)]), -.13, (.95, .52, .16)); card(h, soft([(.08, -.10), (.30, -.10), (.34, -.56), (.12, -.60)], 1), -.16, (.95, .52, .16))
    for z in (-.30, -.44): card(h, stroke([(.11, z), (.32, z + .01)], .025), -.174, WHITE, rim=0, t=.004)
    done(h)
    h = Mesh('HappyEyes')
    for q in S: card(h, stroke([(q * .26 + .10 * math.cos(t), -.05 + .115 * math.sin(t)) for t in np.linspace(.1, PI - .1, 14)], .024), -.29, DARK, rim=0, t=.005, grad=0)
    done(h)
    h = Mesh('Sweat'); card(h, spline([(0, .17), (.075, .0), (0, -.09), (-.075, .0)]), -.3, (.45, .78, .98), rim=.010, t=.012); done(h)
    # suitcase, pulled by everybody once the scanner opens
    c = Mesh('Case'); c.box((0, 0, .46), (1.05, .42, .74), 'Coat', (1, 1, 1), .08); [c.box((q * .30, 0, .46), (.10, .45, .77), 'Kraft', (.50, .26, .14), .03) for q in S]; [c.box((q * .30, -.235, .52), (.15, .03, .11), 'Brass', GOLD, .012) for q in S]
    c.tube([(-.20, 0, .84), (-.18, 0, .97), (.18, 0, .97), (.20, 0, .84)], .036, 'Kraft', (.50, .26, .14), 10); [c.ball((x, y, .06), .07, 'Plain', DARK, 12) for x in (-.4, .4) for y in (-.12, .12)]
    card(c, turn(ell(0, .34, .13, .13, 20), .2), -.22, SUN, t=.01, rim=.012); card(c, turn(rect(.0, .62, .24, .15), -.25, 0, .62), -.22, AQUA, t=.01, rim=.012); done(c, False)


def fog():
    P1, P2, P3 = (.28, .10, .46), (.44, .18, .68), (.62, .32, .86)
    b = Mesh('FogBody'); card(b, puffy(0, 1.10, 1.24, 1.24, 11, .13), .04, P1); card(b, puffy(0, 1.08, 1.08, 1.06, 10, .13), -.03, P2); card(b, puffy(.0, 1.20, .84, .76, 9, .12), -.10, P3, rim=.010); done(b)
    e = Mesh('FogEyes')
    for q in S: card(e, soft([(q * .10, 1.28), (q * .46, 1.50), (q * .50, 1.22), (q * .30, 1.14)], 2), -.17, (1, .86, .24), 'Glow', rim=0, t=.01, grad=0); card(e, ell(q * .30, 1.28, .05, .085, 14), -.19, DARK, rim=0, t=.005, grad=0)
    done(e)
    e = Mesh('FogGrin'); card(e, spline([(-.40, .98), (0, .90), (.40, .98), (.28, .72), (0, .62), (-.28, .72)]), -.17, DARK, rim=0, t=.008, grad=0)
    for k in range(5): x = -.27 + k * .135; card(e, [(x - .05, .925), (x + .05, .925), (x, .81)], -.185, WHITE, rim=0, t=.004, grad=0)
    done(e)
    e = Mesh('FogDizzy')
    for q in S: card(e, stroke([(q * .29 + (.02 + .022 * t) * math.cos(t), 1.28 + (.02 + .022 * t) * math.sin(t)) for t in np.linspace(0, 4.4 * PI / 2, 26)], .022), -.17, (1, .86, .24), 'Glow', rim=0, t=.008, grad=0)
    card(e, stroke([(-.22 + .44 * k / 16, .84 + .05 * math.sin(k * 1.6)) for k in range(17)], .022), -.17, DARK, rim=0, t=.006, grad=0); done(e)
    e = Mesh('FogHand'); card(e, puffy(0, 0, .25, .23, 7, .16), 0, P2); card(e, ell(0, -.01, .12, .10, 14), -.03, P3, rim=0, t=.005); done(e)
    e = Mesh('FogTail'); bez = lambda t: tuple(3 * t * (1 - t) ** 2 * p + 3 * t * t * (1 - t) * q + t ** 3 * r for p, q, r in ((.80, .40, .62), (.0, .62, 1.02))); c_ = [bez(k / 30) for k in range(31)]; n = len(c_); card(e, stroke(c_, [.155 - .115 * k / n for k in range(n)]), .08, P2); card(e, stroke(c_[:24], [.06 - .045 * k / n for k in range(24)]), .06, P3, rim=0, t=.005); done(e)
    c = Mesh('BossCoat'); TAN = (.82, .62, .38); card(c, spline(sym([(0, .10), (.62, .08), (1.02, .16), (.92, .9), (.84, 1.50), (.56, 1.86), (0, 1.84)])), -.22, TAN, 'Kraft')
    for q in S: card(c, soft([(q * .06, 1.36), (q * .30, 1.94), (q * .74, 1.80), (q * .58, 1.30)], 1), -.26, (.70, .50, .28), 'Kraft'); card(c, rect(q * .56, .62, .36, .08), -.25, (.62, .42, .22), 'Kraft', rim=.006)
    card(c, stroke([(-.90, 1.0), (0, .95), (.90, 1.0)], .08), -.26, (.48, .28, .16), 'Kraft'); card(c, rect(0, .95, .26, .24), -.29, SUN); card(c, stroke([(0, 1.34), (0, .12)], .012), -.24, (.5, .32, .18), rim=0, t=.005)
    for q in S: [card(c, ell(q * .16, z, .05, .05, 14), -.26, DARK, rim=0, t=.015) for z in (1.22, .70, .48)]
    done(c)
    c = Mesh('BossHat'); card(c, spline(sym([(0, .02), (.48, .0), (.56, .14), (.48, .50), (.22, .60), (0, .52)])), -.24, (.46, .30, .20)); card(c, ell(0, .0, .98, .15, 34), -.28, (.52, .34, .22)); card(c, stroke([(-.50, .14), (0, .09), (.50, .14)], .06), -.262, DARK, rim=0, t=.008); done(c)
    c = Mesh('BossStache'); [card(c, spline([(0, .02), (q * .22, .10), (q * .46, .02), (q * .62, .16), (q * .52, -.12), (q * .24, -.14), (0, -.06)]), -.25, (.18, .10, .08)) for q in S]
    for q in S: c.tube([(q * .30 + .23 * math.cos(t), -.27, .40 + .22 * math.sin(t)) for t in np.linspace(0, 2 * PI, 28)], .032, 'Shiny', DARK, 8, False)
    c.tube([(-.07, -.27, .42), (.07, -.27, .42)], .026, 'Shiny', DARK, 8); done(c)


def plane(name, col):
    m = Mesh(name); nose = (0, 1.0, 0); T = lambda a, b, c, k: m.add([a, b, c], [[0, 1, 2]], [[(p[0] * .5, p[1] * .5) for p in (a, b, c)]], 'Coat', tuple(k * q for q in col))
    for q in S: T(nose, (q * .72, -.72, .16), (q * .07, -.66, .02), 1); T(nose, (q * .07, -.66, .02), (0, -.62, -.30), .72); T(nose, (q * .46, -.70, .125), (q * .30, -.69, .10), .80)
    return done(m)


def props():
    plane('PaperPlane', (1, 1, 1))


# ---------- customs desk ----------
def stand(m, x, y, z, w, h, col, lean=.2, d=.05):
    """tilted board that faces the player"""
    m.box((x, y, z + h / 2), (w, d, h), 'Kraft', col, .02, rot=(-lean, 0, 0))


def corr(m, a, b, z, h=.11):
    """corrugated edge strip from a to b"""
    a, b = Vector(a), Vector(b); d = b - a; L_ = d.length; n = max(1, int(L_ / .5))
    m.grid((a[0], a[1], z), (d[0], d[1], 0), (0, 0, h), n, 1, 'Corr', (1, 1, 1), (L_ / (h * 4), 1))


def desk():
    T = 1.20; m = Mesh('Desk')
    m.grid((-3.7, -1.5, T), (7.4, 0, 0), (0, 2.92, 0), 30, 14, 'Kraft', (.90, .66, .42), (4, 1.6)); m.box((0, 1.42, .60), (7.4, .06, 1.2), 'Kraft', (.70, .46, .28), .01); corr(m, (-3.7, -1.5), (3.7, -1.5), T - .11)
    for x in (-3.6, 3.6): m.box((x, 0, .55), (.2, 2.9, 1.1), 'Kraft', (.70, .46, .28), .02)
    # public side: raised ledge with washi tape
    m.box((0, 1.56, T + .03), (7.6, .34, .30), 'Kraft', (.86, .60, .38), .02); m.box((0, 1.56, T + .20), (7.8, .46, .07), 'Paper', AQUA, .02); corr(m, (-3.9, 1.325), (3.9, 1.325), T + .06, .10)
    for k in range(26): m.box((-3.75 + k * .30, 1.329, T + .20), (.15, .012, .05), 'Paper', CUT if k % 2 else CORAL, .002)
    # cutting mat on a sloped board
    c, n = math.cos(.21), math.sin(.21); P = (-.70, .28, T + .16); m.xf.append(lambda p: (P[0] + p[0], P[1] + p[1] * c - p[2] * n, P[2] + p[1] * n + p[2] * c))
    m.box((0, 0, -.045), (3.06, 1.62, .07), 'Kraft', (.84, .58, .36), .015); m.box((0, 0, -.006), (2.94, 1.50, .022), 'Paper', (.75, .92, .84), .01); m.grid((-1.43, -.715, .009), (2.86, 0, 0), (0, 1.43, 0), 18, 10, 'Mat', (1, 1, 1)); m.xf.pop()
    for q in S: m.box((P[0] + q * 1.40, .90, T + .13), (.10, .12, .26), 'Kraft', (.66, .42, .26), .02)
    # two ink pads and their felt
    for x, col in ((1.02, (.10, .58, .30)), (1.02, (.86, .12, .14))):
        y = .42 if col[1] > .5 else -.26; m.box((x, y, T + .05), (.60, .56, .10), 'Plain', (.14, .14, .24), .03); m.box((x, y, T + .10), (.50, .46, .04), 'Cloth', col, .02)
    # pencil cup, tape, spare cards
    m.lathe((.30, 1.14, T), [(0, 0), (.17, 0), (.18, .03), (.17, .36), (.155, .36), (.15, .05), (0, .05)], 'Paper', ROSE, 20); m.lathe((.30, 1.14, T + .14), [(.181, 0), (.184, .02), (.184, .08), (.181, .10)], 'Paper', CUT, 20)
    for a, l, col in ((.1, .62, SUN), (1.4, .70, AQUA), (2.6, .58, CORAL), (3.9, .66, LEAF), (5.2, .74, (.55, .40, .75))):
        o = Vector((.30 + .08 * math.cos(a), 1.14 + .08 * math.sin(a), T + .06)); e = Vector((.30 + .17 * math.cos(a), 1.14 + .17 * math.sin(a), T + l)); m.tube([o, e], .026, 'Paper', col, 6); d = (e - o).normalized(); m.tube([e, e + d * .07], [.026, .004], 'Paper', SAND, 6)
    m.lathe((2.82, .20, T), [(.10, 0), (.21, 0), (.215, .015), (.215, .115), (.21, .13), (.10, .13), (.10, 0)], 'Shiny', (.98, .62, .22), 24); m.lathe((2.66, -.28, T), [(.08, 0), (.17, 0), (.175, .01), (.175, .09), (.17, .10), (.08, .10), (.08, 0)], 'Shiny', (.30, .70, .72), 24)
    r = random.Random(3)
    for k in range(6): a = r.uniform(-.25, .25); m.box((-2.72 + r.uniform(-.03, .03), -.05 + r.uniform(-.04, .04), T + .012 + k * .022), (.62, .86, .018), 'Paper', [CUT, SKY, SUN, CUT, ROSE, CUT][k], .003, rot=(0, 0, a))
    m.box((-.96, 1.18, T + .08), (.76, .32, .16), 'Paper', SUN, .02); m.box((0, -2.1, .20), (1.3, 1.0, .40), 'Kraft', (.78, .54, .34), .03)  # calendar box, step for the bear
    m.build()
    s = Mesh('Monitor'); X, Y = -2.22, 1.30; s.box((X, Y, T + .62), (1.50, .66, 1.10), 'Kraft', (.88, .62, .38), .05); s.box((X, Y - .34, T + .66), (1.36, .05, .94), 'Paper', (.90, .88, .80), .04); s.box((X - .09, Y - .37, T + .68), (1.10, .04, .82), 'Plain', (.10, .13, .16), .05)
    for k, col in enumerate((CORAL, SUN, LEAF)): s.lathe((X + .56, Y - .375, T + .92 - k * .22), [(.07, 0), (.065, .05), (0, .055)], 'Shiny', col, 16, axis=(0, -1, 0))
    for q in S: s.tube([(X + q * .05, Y, T + 1.16), (X + q * .30, Y + .05, T + 1.46)], .014, 'Brass', GOLD, 6); s.ball((X + q * .30, Y + .05, T + 1.48), .045, 'Shiny', CORAL, 12); s.box((X + q * .5, Y, T + .04), (.2, .5, .08), 'Kraft', (.6, .38, .22), .02)
    corr(s, (X - .75, Y - .335), (X + .75, Y - .335), T + .07, .10); s.build()
    s = Mesh('Scanner'); s.box((-3.05, 2.36, 1.16), (1.9, 1.15, 2.32), 'Paper', (.90, .88, .80), .08); s.box((-3.05, 2.36, 2.02), (1.94, 1.19, .16), 'Paper', CORAL, .03); s.box((-2.09, 2.36, 1.30), (.06, .92, 1.05), 'Plain', DARK, .02); s.box((-1.28, 2.36, .80), (1.6, .86, .12), 'Plain', (.13, .14, .20), .03); s.box((-1.28, 2.36, .40), (1.5, .7, .74), 'Kraft', (.72, .50, .32), .03)
    for k in range(7): s.tube([(-1.95 + k * .23, 1.95, .86), (-1.95 + k * .23, 2.77, .86)], .035, 'Shiny', (.50, .52, .58), 8)
    for k in range(6): s.box((-2.05, 1.98 + k * .155, 1.30 - (k % 2) * .03), (.02, .14, .92), 'Cloth', (.20, .30, .46), .004, rot=(0, .05 * (k % 3 - 1), 0))
    s.build()
    c = Mesh('Calendar'); c.box((.0, 0, .03), (.64, .34, .06), 'Kraft', (.62, .38, .22), .02); c.box((0, .05, .38), (.62, .04, .66), 'Kraft', (.86, .60, .38), .02, rot=(-.22, 0, 0)); c.box((0, .015, .37), (.56, .03, .58), 'Paper', WHITE, .01, rot=(-.22, 0, 0)); c.box((0, .048, .60), (.56, .035, .15), 'Paper', (.88, .20, .18), .01, rot=(-.22, 0, 0)); [c.tube([(x, .02, .68), (x, .09, .73), (x, .13, .66)], .014, 'Brass', GOLD, 6) for x in (-.16, .16)]; c.build(False)
    c = Mesh('Sign'); c.box((0, 0, .03), (1.06, .26, .06), 'Wood', (.50, .24, .14), .02); c.box((0, .03, .25), (1.10, .05, .42), 'Wood', (.60, .30, .17), .03, rot=(-.30, 0, 0)); c.box((0, -.002, .25), (1.0, .02, .33), 'Paper', WHITE, .008, rot=(-.30, 0, 0)); c.build(False)
    # documents
    for q, name in ((-1, 'PassL'), (1, 'PassR')):
        p = Mesh(name); w, h = .80, 1.10; bend = lambda v, a, b: (v[0], v[1], v[2] + .035 * math.sin(PI * min(1, abs(v[0]) / w) ** .55))
        p.grid((-w if q < 0 else 0, -h / 2, .022), (w, 0, 0), (0, h, 0), 12, 1, 'Pass', (1, 1, 1), (.5, 1), (0 if q < 0 else .5, 0), bend); p.box((q * (w / 2 + .01), 0, .008), (w + .04, h + .05, .016), 'Paper', (.10, .26, .44), .005); done(p)
    p = Mesh('Ticket'); p.grid((-.60, -.257, .012), (1.2, 0, 0), (0, .514, 0), 1, 1, 'Ticket', (1, 1, 1)); p.box((0, 0, .004), (1.2, .514, .010), 'Paper', CUT, .002); done(p)
    # stamps, wooden handle over coloured rubber
    for name, col in (('StampGreen', (.08, .60, .30)), ('StampRed', (.88, .10, .13))):
        s = Mesh(name); s.lathe((0, 0, 0), [(0, 0), (.215, 0), (.225, .015), (.225, .05), (0, .05)], 'Plain', tuple(c * .55 for c in col), 28); s.lathe((0, 0, .05), [(0, 0), (.25, 0), (.265, .02), (.265, .10), (.24, .13), (0, .13)], 'Plain', (.60, .31, .15), 28); s.lathe((0, 0, .18), [(.235, 0), (.225, .05), (.12, .09), (.085, .16), (.08, .25), (.0, .25)], 'Shiny', col, 28)
        s.lathe((0, 0, .42), [(.08, 0), (.16, .05), (.185, .13), (.15, .22), (.07, .26), (0, .27)], 'Shiny', (.52, .24, .11), 24); s.tube([(.245 * math.cos(t), .245 * math.sin(t), .185) for t in np.linspace(0, 2 * PI, 30)], .014, 'Brass', GOLD, 8, False); s.build(False)
    g = Mesh('Paw'); G = (.96, .94, .90); g.ball((.02, -.07, .62), (.205, .20, .17), 'Plain', G, 22)
    for k in range(4): a = .5 + k * .62; g.tube([(.16 * math.cos(a) + .02, .16 * math.sin(a) - .06, .68), (.205 * math.cos(a), .205 * math.sin(a), .60), (.17 * math.cos(a), .17 * math.sin(a), .51)], [.058, .07, .058], 'Plain', G, 10)
    g.tube([(-.10, -.16, .66), (-.205, -.06, .60), (-.18, .03, .52)], [.07, .074, .056], 'Plain', G, 10); g.tube([(.04, -.16, .65), (.08, -.36, .70), (.10, -.46, .72)], [.13, .135, .135], 'Plain', G, 16); g.tube([(.09, -.42, .71), (.115, -.54, .73)], [.15, .15], 'Cloth', (.95, .95, .92), 18); g.tube([(.105, -.52, .725), (.20, -.85, .74), (.42, -1.3, .72), (.80, -2.0, .62), (1.5, -3.4, .40)], [.135, .125, .125, .13, .14], 'Cloth', BLUE, 18); g.build(False)


def globe():
    g = Mesh('Globe'); g.ball((0, 0, 0), .56, 'Globe', (1, 1, 1), 64, uvm=1); g.build(False)
    c = Mesh('Cradle'); ring = lambda r, z, w, mat, col, n=48: c.tube([(r * math.cos(t), r * math.sin(t), z) for t in np.linspace(0, 2 * PI, n)], w, mat, col, 10, False)
    c.lathe((0, 0, -.78), [(0, 0), (.50, 0), (.52, .03), (.50, .07), (.40, .10), (.36, .14), (.14, .16), (0, .16)], 'Wood', (.56, .27, .15), 36); ring(.47, -.70, .02, 'Brass', GOLD); ring(.40, -.44, .036, 'Brass', GOLD)
    for k in range(4): a = PI / 4 + k * PI / 2; c.tube([(.30 * math.cos(a), .30 * math.sin(a), -.66), (.46 * math.cos(a), .46 * math.sin(a), -.58), (.40 * math.cos(a), .40 * math.sin(a), -.44)], .03, 'Brass', GOLD, 8); c.ball((.40 * math.cos(a), .40 * math.sin(a), -.43), .05, 'Brass', GOLD, 12)
    c.build()
    cols = [(.16, .62, .52), (.92, .32, .36), (.98, .62, .22), (.90, .70, .28), (.24, .42, .86), (.36, .40, .72), (.20, .68, .32), (.98, .50, .30)]
    def base(i):  # the pin stays on the surface, the landmark on it turns to the player
        m = Mesh(f'Pin{i}'); m.lathe((0, 0, -.02), [(0, 0), (.112, 0), (.118, .015), (.118, .032), (.104, .042), (0, .042)], 'Paper', CUT, 28); m.lathe((0, 0, .018), [(0, 0), (.098, 0), (.098, .010), (0, .010)], 'Paper', cols[i], 28); m.build(False); return Mesh(f'Spot{i}')
    z = .028; sq = lambda m, c_, pr, mat, col: m.lathe(c_, [(r * 1.414, h) for r, h in pr], mat, col, 4)
    m = base(0)  # bamboo tower
    m.xf.append(lambda p: (p[0] * .7071 - p[1] * .7071, p[0] * .7071 + p[1] * .7071, p[2])); sq(m, (0, 0, z), [(.0, 0), (.055, 0), (.040, .06), (0, .06)], 'Paper', (.12, .46, .42))
    for k in range(6): sq(m, (0, 0, z + .06 + k * .038), [(0, 0), (.030, 0), (.042, .036), (0, .036)], 'Paper', (.20, .66, .58))
    sq(m, (0, 0, z + .288), [(0, 0), (.026, 0), (.018, .03), (0, .03)], 'Paper', (.12, .46, .42)); m.xf.pop(); m.tube([(0, 0, z + .31), (0, 0, z + .40)], .006, 'Brass', GOLD, 6); m.build(False)
    m = base(1); m.lathe((0, .015, z), [(.092, 0), (.062, .07), (.036, .135)], 'Paper', (.22, .40, .70), 20); m.lathe((0, .015, z), [(.0375, .132), (.022, .168), (.012, .165), (0, .162)], 'Paper', (1, 1, 1), 20); [m.ball((.036 * math.cos(a), .015 + .036 * math.sin(a), z + .130), .012, 'Paper', (1, 1, 1), 8) for a in np.linspace(0, 2 * PI, 8)[:-1]]
    for q in S: m.tube([(q * .034, -.078, z), (q * .030, -.078, z + .075)], .008, 'Shiny', (.88, .14, .12), 8)
    m.tube([(-.056, -.078, z + .084), (0, -.078, z + .076), (.056, -.078, z + .084)], .010, 'Shiny', (.88, .14, .12), 8); m.tube([(-.036, -.078, z + .055), (.036, -.078, z + .055)], .006, 'Shiny', (.88, .14, .12), 8); m.build(False)
    m = base(2); M = (.98, .95, .90); m.box((0, 0, z + .012), (.17, .13, .024), 'Paper', (.90, .84, .76), .004); m.box((0, 0, z + .062), (.10, .085, .08), 'Paper', M, .008); m.box((0, -.044, z + .055), (.032, .006, .058), 'Paper', (.45, .55, .70), .003); m.lathe((0, 0, z + .10), [(.034, 0), (.036, .015), (.046, .035), (.042, .06), (.020, .085), (.006, .10), (0, .125)], 'Paper', M, 20)
    for x in S:
        for y in S: m.lathe((x * .076, y * .052, z + .02), [(.010, 0), (.008, .12), (.013, .122), (.012, .135), (0, .15)], 'Paper', M, 10)
        m.lathe((x * .036, 0, z + .10), [(.012, 0), (.016, .018), (0, .038)], 'Paper', M, 10)
    m.build(False)
    m = base(3); sq(m, (-.012, .01, z), [(.078, 0), (0, .145)], 'Paper', (.96, .74, .32)); sq(m, (.062, -.038, z), [(.036, 0), (0, .066)], 'Paper', (.90, .62, .24))
    for k in range(1, 5): r = .078 * (1 - k / 5) + .0015; sq(m, (-.012, .01, z + .145 * k / 5), [(r, -.0025), (r, .0025)], 'Paper', (.76, .50, .18))
    for x, y in ((-.08, -.05), (-.066, -.066)): m.tube([(x, y, z), (x + .006, y, z + .07)], .005, 'Paper', (.5, .3, .16), 6); [m.tube([(x + .006, y, z + .07), (x + .006 + .026 * math.cos(a), y + .026 * math.sin(a), z + .076), (x + .006 + .04 * math.cos(a), y + .04 * math.sin(a), z + .058)], [.006, .007, .002], 'Paper', LEAF, 5) for a in np.linspace(0, 2 * PI, 6)[:-1]]
    m.build(False)
    m = base(4); I = (.58, .32, .22)
    for x in S:
        for y in S: m.tube([(x * .062, y * .062, z), (x * .034, y * .034, z + .075), (x * .017, y * .017, z + .16), (0, 0, z + .30)], [.013, .011, .009, .006], 'Paper', I, 6)
    for h, w in ((.072, .086), (.155, .046)): m.box((0, 0, z + h), (w, w, .014), 'Paper', (.74, .44, .28), .003)
    for a in range(4): b = a * PI / 2; m.tube([(.05 * math.cos(t) * math.cos(b) - .05 * math.sin(b), .05 * math.cos(t) * math.sin(b) + .05 * math.cos(b), z + .018 + .048 * math.sin(t)) for t in np.linspace(0, PI, 9)], .005, 'Paper', I, 5)
    m.tube([(0, 0, z + .29), (0, 0, z + .35)], .005, 'Paper', I, 5); m.build(False)
    m = base(5); V = (.42, .78, .68); m.box((0, 0, z + .03), (.10, .10, .06), 'Paper', SAND, .008); m.box((0, 0, z + .07), (.075, .075, .03), 'Paper', (.84, .70, .50), .006); m.lathe((0, 0, z + .085), [(.036, 0), (.032, .06), (.026, .12), (.014, .145), (0, .145)], 'Paper', V, 14); m.ball((0, -.002, z + .25), .024, 'Paper', V, 12)
    for k in range(7): a = PI * (k / 6); m.tube([(.018 * math.cos(a), -.002, z + .262 + .012 * math.sin(a)), (.046 * math.cos(a), -.002, z + .268 + .038 * math.sin(a))], [.005, .001], 'Paper', V, 5)
    m.tube([(.022, 0, z + .215), (.048, 0, z + .262), (.052, 0, z + .315)], [.011, .009, .008], 'Paper', V, 8); m.ball((.052, 0, z + .335), (.014, .014, .022), 'Glow', (1, .72, .16), 10); m.box((-.030, -.026, z + .185), (.026, .01, .04), 'Paper', V, .003); m.build(False)
    m = base(6); m.ball((0, 0, z), (.088, .080, .105), 'Paper', (.26, .60, .28), 18, bot=0); m.ball((.05, .03, z), (.046, .05, .05), 'Paper', (.20, .50, .24), 12, bot=0); m.box((0, 0, z + .115), (.034, .034, .03), 'Paper', SAND, .004); m.lathe((0, 0, z + .13), [(.017, 0), (.013, .075), (.012, .11), (0, .112)], 'Paper', M, 10); m.ball((0, -.002, z + .255), .015, 'Paper', M, 10)
    m.tube([(-.085, 0, z + .212), (-.03, 0, z + .222), (.03, 0, z + .222), (.085, 0, z + .212)], [.008, .012, .012, .008], 'Paper', M, 8); m.build(False)
    m = base(7); m.box((0, 0, z + .012), (.18, .11, .024), 'Paper', (.80, .56, .42), .006)
    for x, r, h, l in ((-.058, .034, .075, -.5), (-.018, .044, .125, -.3), (.026, .040, .100, -.2), (.066, .030, .062, -.1)):
        v = []; n = 9
        for j in range(7):
            e = PI / 2 * j / 6
            for i in range(n): a = -PI / 2 + PI * i / (n - 1); v.append((x + math.sin(e) * h * l * .5 + r * math.cos(e) ** .7 * math.sin(a) * .9 + .012, .045 - .09 * math.cos(e) ** .6 * math.cos(a) * .9, z + .022 + h * math.sin(e)))
        m.add(v, [[j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i] for j in range(6) for i in range(n - 1)], [[(0, 0)] * 4] * 48, 'Paper', (1, .98, .94))
    m.build(False)


# ---------- terminal ----------
def terminal():
    m = Mesh('Floor'); m.grid((-13, -7, 0), (26, 0, 0), (0, 20, 0), 40, 30, 'Tile', (1, 1, 1), (3.25, 2.5)); m.build()
    m = Mesh('Shell'); wall = (.56, .80, .82); Y = 12.6
    card(m, rect(0, .42, 26, .84, 0), Y, (.95, .58, .36), t=.3, grad=.1); card(m, rect(0, .90, 26, .10, 0), Y - .08, WHITE, t=.3, rim=0)
    for x in (-10.6, -3.6, 3.6, 10.6): card(m, rect(x, 3.6, .92, 7.2, 0), Y - .30, wall, t=.2); card(m, rect(x, 3.5, .36, 5.2), Y - .34, (.72, .90, .90), t=.03); card(m, rect(x, 1.1, 1.1, .5), Y - .40, CORAL, t=.1)
    for x, w in ((-7.1, 3.1), (0, 3.1), (7.1, 3.1)):  # three arched windows
        arc = [(x + w * math.cos(t), 3.1 + 2.5 * math.sin(t)) for t in np.linspace(0, PI, 40)]
        card(m, [(x + w + .5, 3.1)] + [(x + w + .5, 7.6), (x - w - .5, 7.6), (x - w - .5, 3.1)] + arc[::-1], Y, wall, t=.25, rim=.05, grad=.05)
        card(m, stroke([(x + w, .9)] + arc + [(x - w, .9)], .16), Y - .10, WHITE, t=.12, rim=.02)
        for k in (-1, 0, 1): card(m, rect(x + k * 1.55, 2.0 + (1.65 if k == 0 else 1.45), .09, 5.1 if k == 0 else 4.5, 0), Y + .04, WHITE, t=.08, rim=0)
        card(m, rect(x, 3.1, 2 * w, .09, 0), Y + .03, WHITE, t=.08, rim=0)
        for k in range(1, 6): a = PI * k / 6; card(m, stroke([(x + .8 * math.cos(a), 3.1 + .7 * math.sin(a)), (x + w * math.cos(a), 3.1 + 2.5 * math.sin(a))], .04), Y + .035, WHITE, t=.06, rim=0)
        card(m, stroke([(x + .8 * math.cos(t), 3.1 + .7 * math.sin(t)) for t in np.linspace(0, PI, 16)], .05), Y + .02, WHITE, t=.06, rim=0)
    for q in S:  # side walls, built like pop-up pages
        m.xf.append(lambda p, q=q: (q * (10.9 + p[1]), 5.0 - q * p[0], p[2]))
        card(m, rect(0, 3.7, 16, 7.6, 0), 0, (.60, .82, .82), t=.1, rim=.04, grad=.12); card(m, rect(0, .42, 16, .84, 0), -.06, (.95, .58, .36), t=.05)
        for x, col, icon in ((-4.6, CORAL, 0), (-1.0, SUN, 1), (2.6, (.40, .60, .90), 2)):
            card(m, rect(x, 2.5, 2.5, 2.2), -.10, WHITE, t=.05); card(m, rect(x, 2.5, 2.2, 1.9), -.16, col)
            if icon == 0: card(m, ell(x, 2.75, .45, .45), -.2, SUN); card(m, spline([(x - 1.0, 1.65), (x + 1.0, 1.65), (x + 1.0, 2.2), (x + .3, 2.5), (x - .3, 2.2), (x - 1.0, 2.4)]), -.24, (.20, .52, .70))
            if icon == 1: card(m, soft([(x - .75, 1.8), (x + .75, 1.8), (x, 3.1)], 1), -.2, (.40, .62, .82)); card(m, soft([(x - .26, 2.65), (x + .26, 2.65), (x, 3.1)], 1), -.23, WHITE)
            if icon == 2: card(m, puffy(x, 2.5, .85, .45, 7), -.2, WHITE); card(m, [(x - .6, 2.2), (x + .75, 2.75), (x - .05, 2.35)], -.25, CORAL)
        m.xf.pop()
    done(m, still=True)
    m = Mesh('Roof')  # hanging beams, mobiles and bunting
    for y in (2.6, 6.2, 9.8): m.box((0, y, 6.9), (24, .5, .5), 'Kraft', (.84, .60, .38), .04); corr(m, (-12, y - .252), (12, y - .252), 6.66, .48)
    m.grid((12, -3, 7.3), (-24, 0, 0), (0, 16, 0), 12, 8, 'Paper', (.40, .62, .70), (6, 4))
    r = random.Random(12)
    for x, y, z, k in ((-5.4, 8.8, 4.9, 1.0), (-1.9, 10.8, 5.1, .8), (1.6, 9.2, 5.35, .7), (7.6, 10.4, 5.2, 1.1), (-8.6, 7.4, 4.6, .9)):
        for q in S: m.tube([(x + q * .5 * k, y, z + .2), (x + q * .5 * k, y, 6.9)], .010, 'Plain', CUT, 5)
        card(m, spline([(x - 1.1 * k, z - .3 * k), (x - 1.2 * k, z), (x - .75 * k, z + .22 * k), (x - .35 * k, z + .52 * k), (x + .25 * k, z + .50 * k), (x + .6 * k, z + .22 * k), (x + 1.1 * k, z + .12 * k), (x + 1.2 * k, z - .18 * k), (x + .9 * k, z - .34 * k), (x, z - .30 * k)]), y, (1, 1, 1), t=.07, rim=.03)
    n = 34; P = lambda u: (-10.4 + 20.8 * u, 7.4, 6.25 - .55 * math.sin(PI * ((u * 3) % 1))); m.tube([P(k / 60) for k in range(60)] + [(10.4, 7.4, 6.25)], .014, 'Plain', CUT, 5)
    for k in range(n): a, b = P((k + .12) / n), P((k + .88) / n); card(m, [(a[0], a[2]), ((a[0] + b[0]) / 2, (a[2] + b[2]) / 2 - .48), (b[0], b[2])], 7.39, [CORAL, SUN, AQUA, ROSE, LEAF, WHITE][k % 6], t=.012, rim=.012)
    done(m, still=True)
    m = Mesh('Furniture')
    posts = [(1.6, 3.2), (3.0, 4.0), (4.4, 4.8), (5.8, 5.6), (7.2, 6.4), (3.4, 2.5), (4.8, 3.3), (6.2, 4.1), (7.6, 4.9), (-3.6, 4.2), (-5.4, 4.8), (-7.2, 5.4)]
    for x, y in posts: m.lathe((x, y, 0), [(0, 0), (.28, 0), (.29, .05), (.10, .12), (.045, .16), (.045, 1.22), (.09, 1.24), (.09, 1.32), (0, 1.40)], 'Brass', GOLD, 16)
    for row in ((0, 5), (5, 9), (9, 12)):
        for a, b in zip(posts[row[0]:row[1]], posts[row[0] + 1:row[1]]): m.tube([(a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u, 1.18 - .30 * math.sin(PI * u)) for u in np.linspace(0, 1, 14)], .045, 'Cloth', (.80, .16, .22), 8)
    for x, y, s in ((-9.4, 9.8, 1.2), (9.3, 10.6, 1.25), (-4.5, 11.5, .9), (4.6, 11.5, .9)):  # pots with folded leaves
        m.lathe((x, y, 0), [(0, 0), (.42 * s, 0), (.55 * s, .70 * s), (.60 * s, .72 * s), (.58 * s, .82 * s), (.48 * s, .80 * s), (0, .74 * s)], 'Paper', CORAL, 20)
        for k in range(11):
            a = k * 2.4; l = (1.1 + .5 * ((k * 7) % 5) / 5) * s; up = (.7 + .5 * ((k * 3) % 4) / 4) * s; w = .20 * s; d = Vector((math.cos(a), math.sin(a), 0)); e = Vector((-math.sin(a), math.cos(a), 0)); o = Vector((x, y, .78 * s)); pts = [(0, .02), (.3, .8), (.6, 1), (.85, .6), (1, .02)]; v = []
            for u, k2 in pts: c = o + d * l * u * .75 + Vector((0, 0, up * (1.9 * u - 1.1 * u * u))); v += [c - e * w * k2 + Vector((0, 0, .05)), c, c + e * w * k2 + Vector((0, 0, .05))]
            m.add(v, [[j * 3 + i, j * 3 + i + 1, j * 3 + i + 4, j * 3 + i + 3] for j in range(4) for i in range(2)], [[(0, 0), (.1, 0), (.1, .1), (0, .1)]] * 8, 'Paper', [LEAF, (.16, .46, .30), (.40, .66, .30)][k % 3])
    for x, y in ((-7.4, 8.6), (-6.2, 8.6), (-5.0, 8.6)): m.box((x, y, .52), (1.1, .9, .12), 'Cloth', AQUA, .05); m.box((x, y + .42, 1.0), (1.1, .12, .9), 'Cloth', AQUA, .05, rot=(-.12, 0, 0)); m.box((x, y, .24), (.12, .6, .48), 'Plain', (.4, .42, .5), .02)
    m.build()
    b = Mesh('Departures'); X, Yb, Z = 4.40, 8.0, 3.38
    b.box((X, Yb + .16, Z), (5.5, .26, 2.06), 'Kraft', (.84, .58, .36), .05); b.box((X, Yb, Z), (5.3, .10, 1.88), 'Plain', (.085, .10, .16), .03); b.box((X, Yb - .05, Z + .76), (5.2, .06, .32), 'Paper', SUN, .02)
    for k in range(4): b.box((X, Yb - .055, Z + .36 - k * .37), (5.1, .03, .32), 'Plain', (.13, .15, .24), .012)
    corr(b, (X - 2.75, Yb + .03), (X + 2.75, Yb + .03), Z - 1.03, .12); b.build()
    b = Mesh('BoardRods'); [b.tube([(X + q * 2.2, Yb + .1, Z + 1.0), (X + q * 2.2, Yb + .1, 9.6)], .05, 'Brass', GOLD, 8) for q in S]; b.build()
    g = Mesh('Banner'); card(g, rect(0, -.36, 1.02, .70, 0), 0, WHITE, rim=.02, grad=.04); [g.tube([(q * .4, 0, 0), (q * .4, 0, 1.6)], .008, 'Plain', CUT, 5) for q in S]; done(g)
    g = Mesh('Bubble'); o = ell(0, 0, 1.48, .60, 60, .62); B = [q for k, q in enumerate(o) if not 52 < k < 58]; B.insert(53, (2.0, -.46)); card(g, B, 0, (1, .985, .94), t=.05, rim=.05, grad=.03, cut=(.20, .42, .58)); done(g)
    # the world outside the windows
    o = Mesh('Outside'); card(o, [(-34, -.6), (34, -.6), (34, 1.3), (-34, 1.3)], 30, (.60, .80, .46), rim=.0); ridge = lambda a, b, h, s, n=40: [(40 * (2 * k / n - 1), a + h * math.sin(k * .55 + s) + b * math.sin(k * .23 + s * 2)) for k in range(n + 1)]
    for y, col, a, h, s in ((36, (.36, .62, .60), 5.2, .55, 1), (33, (.34, .66, .48), 3.7, .5, 4), (30.6, (.46, .74, .42), 2.4, .35, 2)): card(o, [(40, -1), *ridge(a, .9, h, s)[::-1], (-40, -1)], y, col, t=.2, rim=.07)
    o.grid((-34, 13, -.5), (68, 0, 0), (0, 18, 0), 6, 4, 'Paper', (.62, .66, .74), (20, 6))
    for k in range(9): o.box((-16 + k * 4, 19, -.47), (2.2, .34, .03), 'Paper', WHITE, .002)
    T = 8.8; card(o, soft([(T - .55, -.5), (T + .55, -.5), (T + .38, 4.0), (T - .38, 4.0)], 1), 24, WHITE, t=.2, rim=.05); card(o, soft([(T - .7, 4.0), (T + .7, 4.0), (T + 1.15, 5.3), (T - 1.15, 5.3)], 1), 23.8, AQUA, t=.2, rim=.05); card(o, rect(T, 5.5, 2.5, .34), 23.7, CORAL, t=.2, rim=.05); card(o, stroke([(T, 5.6), (T, 6.9)], .05), 23.8, WHITE, t=.1)
    for k in range(4): card(o, rect(T, .6 + k * .95, .34, .40), 23.95, (.34, .56, .72), rim=.02)
    J = -2.2; body = spline([(J - 5.0, 1.15), (J - 4.2, .62), (J + 3.0, .60), (J + 4.6, 1.02), (J + 4.9, 1.45), (J + 3.6, 2.02), (J - 3.2, 2.05), (J - 4.6, 1.9)])  # airliner with a bear tail
    card(o, soft([(J - 4.7, 1.8), (J - 3.2, 1.9), (J - 4.3, 4.0), (J - 5.3, 4.0)], 1), 20.1, CORAL, t=.12, rim=.05); card(o, body, 20, WHITE, t=.2, rim=.05); card(o, stroke([(J - 4.5, 1.02), (J + 4.4, 1.02)], .12), 19.95, CORAL, t=.02, rim=0)
    for k in range(13): card(o, rect(J - 3.0 + k * .46, 1.48, .24, .30), 19.94, (.28, .52, .70), t=.02, rim=.015)
    card(o, soft([(J + 3.5, 1.66), (J + 4.4, 1.55), (J + 3.9, 1.95), (J + 3.5, 1.97)], 1), 19.94, (.28, .52, .70), t=.02, rim=.015); card(o, soft([(J - .4, 1.0), (J + 1.0, 1.0), (J - 1.5, -.1), (J - 2.2, -.1)], 1), 19.8, (.80, .84, .88), t=.08, rim=.04)
    for x in (J + 3.0, J - 1.8, J - 1.2): card(o, ell(x, .1, .26, .26), 19.85, DARK, rim=.02)
    card(o, ell(J - 4.68, 3.15, .34, .30), 20.05, SUN, t=.02, rim=.02); [card(o, ell(J - 4.68 + q * .24, 3.42, .13, .13), 20.06, SUN, t=.02, rim=.02) for q in S]
    done(o, still=True)
    # officer cap for the bear, sits on the head pivot
    c = Mesh('OfficerCap'); c.lathe((0, 0, 0), [(.40, 0), (.42, .02), (.42, .14), (.56, .26), (.56, .31), (.30, .36), (0, .37)], 'Cloth', NAVY, 30); c.lathe((0, 0, .02), [(.425, 0), (.43, .02), (.43, .08), (.425, .10)], 'Brass', GOLD, 30); c.ball((0, .30, .02), (.36, .30, .04), 'Shiny', DARK, 20); c.ball((0, .47, .20), (.10, .05, .10), 'Brass', GOLD, 14); c.build(False)


if __name__ == '__main__':
    if sys.argv[-1] == 'travelers': heads(); bodies(); extras(); fog(); props(); finish('Travelers')
    else: desk(); globe(); terminal(); finish('Customs')
    print('CUSTOMS DONE', sys.argv[-1])
