# Level 13: every belonging, the three cartons, the dorm cat (Moving.fbx) and the sunny yard in front of the T/O dorms (Yard.fbx).
# blender -b -P moving.py -- things|yard      writes the fbx into the current folder
# Blender x right, y forward, z up = level (x, z, y). One packing cell is C units; belongings are modelled in cells with cell (0,0,0) centred on the origin.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from moving_map import uv as reg
S = (-1, 1); C = .4
WHITE = (.97, .96, .93); INKC = (.06, .045, .07); KR = (.80, .57, .35); RED = (.86, .16, .11); YEL = (.98, .70, .16); CORAL = (.95, .38, .28); MINT = (.42, .80, .66); TEAL = (.10, .46, .50)
SKYB = (.36, .66, .88); NAVY = (.09, .16, .36); STEELC = (.72, .74, .77); WOODL = (.88, .66, .42); WOODD = (.56, .34, .19); FOXO = (.93, .42, .14); CREAMC = (.98, .92, .78); GREEN = (.28, .60, .32); ORANGE = (.96, .52, .14); PINK = (.98, .56, .60)
SIDES = dict(front=((1, 0, 0), (0, 0, 1)), back=((-1, 0, 0), (0, 0, 1)), left=((0, -1, 0), (0, 0, 1)), right=((0, 1, 0), (0, 0, 1)), top=((1, 0, 0), (0, 1, 0)), under=((1, 0, 0), (0, -1, 0)))


def thing(name):
    """a belonging: modelled in cells, exported in level units"""
    m = Mesh(name); m.xf.append(lambda p: Vector(p) * C); return m


def decal(m, side, c, w, h, name, turn=0, col=(1, 1, 1), n=1, fn=None):
    """a print from the atlas, centred at c, facing outwards on that side"""
    u, v = (Vector(q) for q in SIDES[side]); u0, v0, du, dv = reg(name)
    if turn: a = math.radians(turn); u, v = u * math.cos(a) + v * math.sin(a), v * math.cos(a) - u * math.sin(a)
    m.grid(Vector(c) - u * w / 2 - v * h / 2, u * w, v * h, n, n, 'MovePrint', col, (du, dv), (u0, v0), fn)


def puff(m, c, r, mat='Cloth', col=WHITE, e=.55, n=24, rot=None):
    """a stuffed box: a ball pushed out toward the corners"""
    g = lambda v: math.copysign(abs(v) ** e, v); m.ball(c, r, mat, col, n, rot=rot, fn=lambda p: (g(p[0]), g(p[1]), g(p[2])))


def smile(m, c, w, col=INKC, r=.016, up=False):
    x, y, z = c; m.tube([(x + w * math.cos(t), y, z + (1 if up else -1) * w * .7 * math.sin(t)) for t in np.linspace(PI, 0, 9)], r, 'Plain', col, 6)


def ring(m, c, r, t, mat, col, axis='z', n=28, k=8):
    f = dict(z=lambda a: (c[0] + r * math.cos(a), c[1] + r * math.sin(a), c[2]), y=lambda a: (c[0] + r * math.cos(a), c[1], c[2] + r * math.sin(a)), x=lambda a: (c[0], c[1] + r * math.cos(a), c[2] + r * math.sin(a)))[axis]
    m.tube([f(2 * PI * i / n) for i in range(n + 1)], t, mat, col, k, False)


def shade(lo, hi, z0, z1): return lambda v: tuple(a + (b - a) * min(1, max(0, (v[2] - z0) / (z1 - z0))) for a, b in zip(lo, hi))


# ================================================================ box one: the goose senior
def noodle():
    m = thing('Noodle'); c = (.5, .5, 0); m.box(c, (1.90, 1.90, .92), 'Kraft', (.90, .20, .13), .05)
    m.box((.5, .5, .45), (1.92, .30, .035), 'Paper', (.96, .80, .50), .008); m.box((.5, -.44, .28), (.30, .03, .36), 'Paper', (.96, .80, .50), .008); m.box((.5, 1.44, .28), (.30, .03, .36), 'Paper', (.96, .80, .50), .008)
    decal(m, 'top', (.5, .5, .474), 1.42, 1.42, 'noodle_top')
    for s, p in (('front', (.5, -.462, -.02)), ('back', (.5, 1.462, -.02))): decal(m, s, p, 1.60, .74, 'noodle_side')
    for s, p in (('left', (-.462, .5, -.02)), ('right', (1.462, .5, -.02))): decal(m, s, p, 1.60, .74, 'noodle_side')
    m.build(False)


def cooker():
    m = thing('Cooker'); c = (.5, .5, 0); g = (.16, .52, .34); hi = (.24, .64, .42)
    m.lathe((.5, .5, -.47), [(0, 0), (.80, 0), (.86, .05), (.93, .12), (.95, .30), (.93, .52), (.90, .60)], 'Shiny', shade(g, hi, -.47 * C, .2 * C), 34)
    m.lathe((.5, .5, .12), [(.90, 0), (.95, .02), (.95, .07), (.88, .10)], 'Steel', STEELC, 34)
    m.lathe((.5, .5, .20), [(.90, 0), (.80, .10), (.55, .165), (.22, .19), (0, .195)], 'Shiny', (.88, .89, .90), 34)
    m.lathe((.5, .5, .385), [(.13, 0), (.10, .03), (.15, .06), (.13, .09), (0, .095)], 'Rubber', INKC, 16)
    for q in S: m.tube([(.5 + q * .93, .30, -.02), (.5 + q * .955, .36, .06), (.5 + q * .955, .64, .06), (.5 + q * .93, .70, -.02)], .045, 'Rubber', INKC, 8)
    m.box((.5, -.43, -.19), (.72, .08, .40), 'Shiny', WHITE, .03); decal(m, 'front', (.5, -.473, -.19), .66, .33, 'cooker')
    for i in range(4): a = PI / 4 + i * PI / 2; m.lathe((.5 + .86 * math.cos(a) * 1.05, .5 + .86 * math.sin(a) * 1.05, -.48), [(0, 0), (.13, 0), (.13, .08), (0, .10)], 'Rubber', INKC, 10)
    decal(m, 'back', (.5, 1.455, -.18), .5, .5, 'goose'); m.build(False)


def roll():
    m = thing('Roll'); a = (.46, .30, .66); b = (.70, .54, .86); p = []
    m.lathe((0, 0, -.47), [(.40, 0), (.455, .03), (.455, 2.91), (.40, 2.94)], 'Rubber', shade(a, b, -.47 * C, 2.4 * C), 30)
    for z in (-.465, 2.465):  # the rolled-up spiral shows at both ends
        m.lathe((0, 0, z), [(0, 0), (.43, 0)], 'Rubber', (.34, .20, .50), 28) if z > 0 else m.lathe((0, 0, z), [(.43, 0), (0, 0)], 'Rubber', (.34, .20, .50), 28)
        m.tube([((.03 + .39 * t) * math.cos(t * 20), (.03 + .39 * t) * math.sin(t * 20), z) for t in np.linspace(0, 1, 70)], .026, 'Rubber', b, 6)
    for z in (.35, 1.65): m.lathe((0, 0, z), [(.46, 0), (.472, .02), (.472, .18), (.46, .20)], 'Cloth', YEL, 28); m.box((0, -.465, z + .10), (.20, .04, .16), 'Shiny', INKC, .015)
    m.tube([(0, -.47, .5), (-.10, -.475, .9), (.0, -.475, 1.3), (0, -.47, 1.7)], .022, 'Cloth', YEL, 6); m.build(False)


def goose_toy():
    m = thing('GooseToy'); w = WHITE; m.ball((.50, 0, -.05), (.95, .45, .42), 'Fur', w, 26, fn=lambda p: (p[0], p[1], p[2] * (1 - .10 * p[0])))
    m.tube([(.06, 0, .05), (-.02, 0, .45), (.0, 0, .85), (.02, 0, 1.02)], [.36, .27, .25, .25], 'Fur', w, 18); m.ball((.03, 0, 1.07), (.39, .37, .38), 'Fur', w, 22)
    m.ball((-.34, 0, 1.02), (.15, .20, .09), 'Cloth', ORANGE, 14); m.ball((-.32, 0, .965), (.11, .16, .055), 'Cloth', (.88, .40, .08), 12)
    for q in S:
        m.ball((-.10, q * .335, 1.15), (.055, .035, .07), 'Shiny', INKC, 12); m.ball((-.17, q * .30, 1.02), (.06, .05, .04), 'Cloth', PINK, 10)
        m.ball((.72, q * .38, .02), (.52, .10, .27), 'Fur', (.90, .91, .95), 18, rot=(0, .25, 0)); m.box((.30, q * .24, -.445), (.34, .22, .06), 'Cloth', ORANGE, .03)
        for k in range(3): m.tube([(.62 + k * .17, q * .465, -.10 + .03 * k), (.74 + k * .17, q * .47, -.02 + .03 * k)], .014, 'Cloth', (.62, .64, .72), 6)
    m.ball((1.36, 0, .16), (.14, .2, .17), 'Fur', w, 14)
    m.lathe((0, 0, .50), [(.28, 0), (.35, .03), (.36, .10), (.30, .17)], 'Cloth', RED, 20); m.box((-.12, -.38, .40), (.15, .07, .34), 'Cloth', RED, .03, (.18, 0, .1)); m.build(False)


def books_():
    m = thing('TextBooks'); z = -.47
    for k, (c, w, d, dx) in enumerate(((NAVY, .90, 1.88, 0), ((.22, .54, .36), .84, 1.80, .02), ((.82, .22, .18), .88, 1.84, -.02), ((.12, .34, .66), .82, 1.86, .01))):
        t = .225; m.box((dx, .5, z + t / 2), (w - .05, d - .06, t - .06), 'Paper', (.97, .93, .82), .01)
        for zz in (z + .015, z + t - .015): m.box((dx, .5, zz), (w, d, .032), 'Cloth', c, .008)
        m.box((dx - w / 2 + .012, .5, z + t / 2), (.03, d, t), 'Cloth', c, .008); decal(m, 'left', (dx - w / 2 - .008, .5, z + t / 2), d * .9, t * .74, f'spine{(3, 2, 0, 1)[k]}'); z += t
    decal(m, 'top', (.01, .5, z + .004), .78, 1.70, 'cover')
    for k, c in enumerate((YEL, PINK, MINT)): m.box((.30 - k * .02, -.42 + k * .015, -.20 + k * .2), (.12, .10, .006), 'Paper', c, .001)
    for y in (.12, .88):
        for a, b in (((-.455, y, -.47), (-.455, y, .455)), ((-.455, y, .458), (.43, y, .458)), ((.45, y, -.47), (.45, y, .455))): m.tube([a, b], .020, 'Cloth', (.88, .78, .58), 6)
    m.build(False)


def pillow():
    m = thing('Pillow'); puff(m, (.5, 0, 0), (.95, .455, .43), 'Sheet', WHITE, .50, 32)
    ring_ = [(.5 + .955 * math.copysign(abs(math.cos(t)) ** .5, math.cos(t)), .0, 0 + .0) for t in (0,)]
    m.tube([(.5 + .955 * math.copysign(abs(math.cos(t)) ** .42, math.cos(t)), .462 * math.copysign(abs(math.sin(t)) ** .42, math.sin(t)), 0) for t in np.linspace(0, 2 * PI, 60)], .028, 'Cloth', SKYB, 6, False)
    decal(m, 'top', (.5, 0, .432), .62, .62, 'zzz'); m.build(False)


# ================================================================ box two: little red fox, guitarist
def guitar():
    m = thing('Guitar'); body = [(-.0, -.46), (.24, -.44), (.43, -.26), (.455, .02), (.36, .30), (.28, .48), (.35, .70), (.37, .92), (.26, 1.14), (.09, 1.20)]
    o = [(x, z) for x, z in body] + [(-x, z) for x, z in body[::-1] if x > 1e-6]; sp = []
    for i in range(len(o)):
        a, b, c, d = (Vector(o[(i + j) % len(o)]) for j in (-1, 0, 1, 2))
        for t in (0, .34, .67): sp.append(tuple(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    burst = lambda v: tuple(a + (b - a) * min(1, max(0, ((v[0] / C / .42) ** 2 + ((v[2] / C - .36) / .95) ** 2) ** 1.2 * .9)) for a, b in zip((1.0, .66, .24), (.74, .20, .10)))
    m.slab(sp, -.20, .30, 'Wood', (.62, .24, .12), bev=.03)
    n = len(sp); k = .93; cx, cz = 0, .36; rings = [(1, .0), (.8, 0), (.5, 0), (.2, 0)]; v = [((x - cx) * k * r + cx, -.206, (z - cz) * k * r + cz) for r, _ in rings for x, z in sp]
    m.add(v, [[j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i] for j in range(3) for i in range(n)] + [[3 * n + i for i in range(n)]], [[(v[i][2] * .5, v[i][0] * .5) for i in q] for q in [[j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i] for j in range(3) for i in range(n)] + [[3 * n + i for i in range(n)]]], 'Wood', burst)
    m.lathe((0, -.210, .60), [(0, 0), (.15, 0)], 'Plain', INKC, 22, (0, -1, 0)); ring(m, (0, -.215, .60), .165, .022, 'Wood', CREAMC, 'y')
    m.box((0, -.235, .02), (.42, .07, .09), 'Wood', WOODD, .02); m.box((0, -.23, 1.95), (.21, .08, 1.80), 'Wood', (.36, .20, .12), .015); m.box((0, -.13, 1.95), (.17, .14, 1.80), 'Wood', WOODL, .04)
    for i in range(8): m.box((0, -.273, 1.20 + i * .205), (.20, .014, .018), 'Brass', GOLD, .003)
    for z in (1.60, 2.02, 2.42): m.ball((0, -.272, z), (.03, .008, .03), 'Plain', CREAMC, 10)
    m.slab([(-.10, 2.78), (.10, 2.78), (.21, 3.02), (.20, 3.40), (.06, 3.45), (0, 3.40), (-.06, 3.45), (-.20, 3.40), (-.21, 3.02)], -.24, -.10, 'Wood', (.74, .24, .12), bev=.02)
    for q in S:
        for z in (3.06, 3.28): m.tube([(q * .20, -.17, z), (q * .32, -.17, z)], .026, 'Steel', STEELC, 6); m.ball((q * .37, -.17, z), (.065, .04, .06), 'Plain', CREAMC, 10)
    for x in (-.066, -.022, .022, .066): m.tube([(x, -.285, .02), (x, -.290, 2.85), (x * 1.5, -.27, 3.08)], .0075, 'Steel', WHITE, 5)
    decal(m, 'front', (.21, -.2125, .16), .25, .25, 'fox'); decal(m, 'back', (0, .306, .02), .5, .5, 'fox'); m.build(False)


def phones():
    m = thing('Phones'); p = [(0, 0, .2), (.0, 0, .62), (.10, 0, .98), (.42, 0, 1.24), (1, 0, 1.32), (1.58, 0, 1.24), (1.90, 0, .98), (2, 0, .62), (2, 0, .2)]
    q = [Vector(a) for a in p]; sm = [q[0]]
    for a, b, c in zip(q, q[1:], q[2:]): sm += [(a + 6 * b + c) / 8]
    sm += [q[-1]]
    for y in (-.20, 0, .20): m.tube([(a[0], y, a[2] + (0 if y else .02)) for a in sm], .125, 'Cloth', (.95, .93, .90), 10)
    m.tube([(a[0] * .90 + .10, 0, a[2] - .13) for a in sm[2:-2]], [.12] * (len(sm) - 4), 'Cloth', PINK, 10)
    for s_ in S:
        x = 1 + s_ * 1.0; ax = (s_, 0, 0)
        m.lathe((x - s_ * .42, 0, -.02), [(0, 0), (.36, 0), (.45, .06), (.455, .22), (.40, .30)], 'Cloth', INKC, 24, ax)
        m.lathe((x - s_ * .14, 0, -.02), [(.38, 0), (.46, .03), (.46, .34), (.38, .50), (.30, .56), (0, .58)], 'Shiny', CORAL, 26, ax)
        m.lathe((x + s_ * .435, 0, -.02), [(.24, 0), (.24, .02), (0, .025)], 'Plain', CREAMC, 20, ax); m.ball((x + s_ * .452, 0, -.02), (.02, .09, .09), 'Plain', FOXO, 12)
        m.ball((x, 0, .42), (.10, .24, .16), 'Steel', STEELC, 12)
        e = [(1 + s_ * .52, 1.22), (1 + s_ * .86, 1.12), (1 + s_ * .80, 1.47)]; e = e if s_ > 0 else e[::-1]; m.slab(e, -.10, .10, 'Cloth', FOXO, bev=.02)
    m.build(False)


def fragile(m, side, c, s=.34): decal(m, side, c, s, s, 'fragile')


def mug():
    m = thing('Mug'); m.lathe((-.06, 0, -.46), [(0, 0), (.32, 0), (.36, .04), (.37, .12), (.37, .82), (.385, .86), (.36, .88), (.33, .85), (.33, .70), (0, .70)], 'Shiny', lambda v: (.98, .95, .88) if v[2] < .30 * C else FOXO, 30)
    m.lathe((-.06, 0, .235), [(0, 0), (.33, 0)][::-1], 'Shiny', (.30, .15, .09), 24); m.lathe((-.06, 0, .245), [(.33, 0), (0, 0)], 'Shiny', (.34, .17, .10), 24)
    m.tube([(.29, 0, .22), (.42, 0, .20), (.465, 0, .02), (.42, 0, -.18), (.29, 0, -.22)], .055, 'Shiny', FOXO, 10)
    for k, (x, y) in enumerate(((-.18, .06), (.04, -.06), (-.02, .14))): m.box((x, y, .27), (.13, .13, .09), 'Plain', WHITE if k else PINK, .035, (0, .2, k))
    u0, v0, du, dv = reg('mug'); wrap = lambda p, a, b: Vector((-.06 + .374 * math.sin((a - .5) * 1.75), -.374 * math.cos((a - .5) * 1.75), p[2])); m.grid((0, 0, -.40), (1, 0, 0), (0, 0, .62), 12, 1, 'MovePrint', (1, 1, 1), (du, dv), (u0, v0), wrap)
    u0, v0, du, dv = reg('fragile'); wrap2 = lambda p, a, b: Vector((-.06 - .374 * math.sin((a - .5) * .95), .374 * math.cos((a - .5) * .95), p[2])); m.grid((0, 0, -.32), (1, 0, 0), (0, 0, .36), 8, 1, 'MovePrint', (1, 1, 1), (du, dv), (u0, v0), wrap2)
    m.build(False)


def desk_lamp():
    m = thing('DeskLamp'); y = (.97, .72, .14)
    m.lathe((0, 0, -.47), [(0, 0), (.42, 0), (.45, .04), (.43, .12), (.30, .20), (.14, .25), (0, .26)], 'Shiny', y, 28); m.lathe((.18, -.24, -.33), [(0, 0), (.06, 0), (.05, .05), (0, .06)], 'Shiny', RED, 12)
    m.tube([(0, 0, -.25), (0, 0, .55), (-.02, 0, 1.30), (.02, 0, 1.92)], .06, 'Steel', STEELC, 10)
    for q in S: m.tube([(q * .0 + .0, q * .12, .20), (0, q * .12, 1.0), (.02, q * .12, 1.75)], .022, 'Steel', STEELC, 6)
    for i in range(16): z = .55 + i * .035; ring(m, (0, 0, z), .085, .014, 'Steel', (.5, .5, .55), 'z', 10, 5)
    for z in (.18, 1.92): m.ball((0, 0, z), (.15, .20, .15), 'Shiny', y, 14); m.lathe((0, -.19, z), [(.07, 0), (.07, .05), (0, .06)], 'Steel', STEELC, 12, (0, -1, 0))
    m.tube([(.02, 0, 1.95), (.35, 0, 2.18), (.72, 0, 2.22)], .055, 'Steel', STEELC, 10); d = Vector((.42, 0, -.90)).normalized()
    top = Vector((.84, 0, 2.30)); m.lathe(top, [(0, -.04), (.13, -.02), (.16, .10), (.24, .22), (.42, .52), (.455, .66), (.42, .66), (.24, .30), (0, .26)], 'Shiny', y, 28, tuple(d)); m.ball(top + d * .50, .17, 'Glow', (1, .92, .66), 14)
    m.build(False)


def fox_toy():
    m = thing('FoxToy'); o = FOXO; m.ball((1, 0, -.04), (.47, .44, .43), 'Fur', o, 24); m.ball((1, -.16, -.06), (.31, .31, .33), 'Fur', CREAMC, 18)
    for q in S:
        m.ball((1 + q * .62, -.01, .05), (.40, .27, .26), 'Fur', o, 20, rot=(0, q * .10, 0)); m.ball((1 + q * 1.00, -.01, .0), (.34, .29, .28), 'Fur', o, 20); m.ball((1 + q * 1.24, -.01, -.02), (.245, .30, .30), 'Fur', INKC, 18)
        m.ball((1 + q * .24, -.30, -.34), (.17, .16, .13), 'Fur', INKC, 14)
        m.lathe((1 + q * .27, .05, 1.16), [(.17, 0), (.12, .15), (.05, .26), (0, .30)], 'Fur', o, 14, (q * .30, 0, 1)); m.lathe((1 + q * .27, -.03, 1.17), [(.10, 0), (.06, .12), (0, .20)], 'Fur', CREAMC, 10, (q * .30, 0, 1))
        m.ball((1 + q * .19, -.25, .82), (.21, .16, .15), 'Fur', CREAMC, 14); m.tube([(1 + q * .17 + .07 * math.cos(t), -.385 - .0 * t, .985 + .055 * math.sin(t)) for t in np.linspace(0, PI, 7)], .020, 'Plain', INKC, 6)
    m.ball((1, 0, .94), (.45, .39, .36), 'Fur', o, 24); m.ball((1, -.37, .86), (.13, .10, .09), 'Fur', CREAMC, 12); m.ball((1, -.455, .895), (.045, .025, .033), 'Shiny', INKC, 10)
    for q in S: m.ball((1 + q * .13, -.36, .52), (.12, .07, .085), 'Cloth', TEAL, 12)
    m.ball((1, -.40, .52), (.045, .04, .045), 'Cloth', (.05, .32, .36), 10); m.ball((1.28, .36, -.20), (.24, .12, .2), 'Fur', CREAMC, 12); m.build(False)


def box_fan():
    m = thing('BoxFan'); c = (.30, .70, .58); f = (.62, .88, .78); X, Z = .5, .5
    for q in S:
        m.box((X, 0, Z + q * .87), (1.90, .88, .15), 'Shiny', f, .05); m.box((X + q * .87, 0, Z), (.15, .88, 1.62), 'Shiny', f, .05)
        for r in (.20, .36, .52, .68, .80): ring(m, (X, q * .40, Z), r, .016, 'Steel', WHITE, 'y', 36, 6)
        for k in range(8): a = k * PI / 4; m.tube([(X + .10 * math.cos(a), q * .41, Z + .10 * math.sin(a)), (X + .82 * math.cos(a), q * .40, Z + .82 * math.sin(a))], .016, 'Steel', WHITE, 6)
        m.lathe((X, q * .39, Z), [(.17, 0), (.17, .03), (.12, .055), (0, .06)], 'Shiny', CORAL, 20, (0, q, 0))
        for x in (X - .62, X + .62): m.box((x, q * .28, -.455), (.24, .16, .05), 'Rubber', INKC, .02)
    m.lathe((X, -.25, Z), [(.79, 0), (.82, .02), (.82, .50), (.79, .52)], 'Shiny', c, 32, (0, 1, 0)); m.lathe((X, .10, Z), [(0, 0), (.80, 0)], 'Plain', (.16, .36, .32), 28, (0, -1, 0))
    for k in range(5):
        a = k * 2 * PI / 5; v = []
        for i in range(7):
            t = i / 6; r = .12 + .62 * t
            for w in (-1, 1): b = a + w * (.20 + .34 * math.sin(PI * (.25 + .6 * t))) * .62; v.append((X + r * math.cos(b), -.06 - w * .12, Z + r * math.sin(b)))
        m.add(v, [[2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1] for i in range(6)], [[(0, 0)] * 4] * 6, 'Shiny', WHITE)
    m.lathe((X, -.18, Z), [(.15, 0), (.15, .22), (0, .22)], 'Shiny', c, 18, (0, 1, 0)); decal(m, 'front', (X, -.445, Z + .872), .60, .12, 'fan')
    m.lathe((X + .62, -.10, Z + .935), [(.10, 0), (.09, .02), (0, .02)], 'Shiny', CORAL, 14); m.build(False)


def amp():
    m = thing('Amp'); m.box((0, 0, 0), (.92, .88, .92), 'Cloth', (.70, .20, .20), .06); m.box((0, -.42, -.10), (.78, .06, .56), 'Cloth', (.20, .16, .18), .02)
    for k in range(9): m.box((0, -.455, -.33 + k * .058), (.72, .008, .012), 'Cloth', (.58, .48, .36), .002)
    decal(m, 'front', (0, -.462, .30), .74, .185, 'amp'); decal(m, 'front', (.15, -.466, -.30), .36, .135, 'amplogo'); ring(m, (-.14, -.455, -.06), .19, .018, 'Brass', GOLD, 'y')
    for x in S:
        for y in S:
            for z in S: m.ball((x * .42, y * .40, z * .42), .072, 'Brass', GOLD, 10)
    m.box((0, 0, .455), (.42, .12, .03), 'Rubber', INKC, .012); m.build(False)


# ================================================================ box three: the bear's own room, with the dorm cat asleep in the corner
def suitcase():
    m = thing('Suitcase'); c = (.16, .52, .60); X, Z = .5, 1.0; m.box((X, 0, Z + .02), (1.86, .84, 2.72), 'Shiny', c, .16)
    for q in S:
        for k in range(6): m.box((X - .65 + k * .26, q * .43, Z + .02), (.10, .05, 2.34), 'Shiny', (.24, .64, .70), .024)
        for z in (Z - 1.22, Z + 1.27): m.box((X + q * .83, 0, z), (.24, .90, .24), 'Rubber', (.10, .24, .30), .07)
        for y in S: m.lathe((X + q * .70, y * .26, -.40), [(0, -.05), (.09, -.05), (.09, .05), (0, .05)], 'Rubber', INKC, 14, (1, 0, 0))
    m.box((X, 0, Z + .02), (1.90, .06, 2.76), 'Rubber', (.10, .24, .30), .025); m.tube([(X - .30, 0, 2.36), (X - .30, 0, 2.455), (X + .30, 0, 2.455), (X + .30, 0, 2.36)], .035, 'Rubber', INKC, 8)
    for n, x, z, s, a in (('st_plane', .10, 1.75, .62, 8), ('st_tower', .92, 1.30, .58, -9), ('st_mcu', .16, .70, .60, -5), ('st_bear', .88, .28, .56, 7)): decal(m, 'front', (x, -.462, z), s, s, n, a)
    decal(m, 'back', (.5, .462, 1.2), .8, .8, 'st_bear', 6); m.build(False)


def quilt():
    m = thing('QuiltBag')
    for k, z in enumerate((-.26, .02, .27)): puff(m, (.5, .5, z), (.90 - .02 * k, .90 - .02 * k, .20), 'Quilt', WHITE, .42, 32)
    for q in S:
        m.tube([(.5 + q * .55, -.42, -.40), (.5 + q * .55, -.445, .20), (.5 + q * .55, -.30, .455), (.5 + q * .55, 1.30, .455), (.5 + q * .55, 1.445, .20), (.5 + q * .55, 1.42, -.40)], .05, 'Cloth', SKYB, 8)
    for z in (-.42, .44): m.tube([(.5 + .93 * math.copysign(abs(math.cos(t)) ** .40, math.cos(t)), .5 + .93 * math.copysign(abs(math.sin(t)) ** .40, math.sin(t)), z) for t in np.linspace(0, 2 * PI, 56)], .032, 'Cloth', SKYB, 6, False)
    m.box((.5, -.44, .10), (.66, .03, .36), 'Paper', WHITE, .01); decal(m, 'front', (.5, -.459, .10), .62, .31, 'quilt'); decal(m, 'top', (.5, .5, .472), .7, .35, 'quilt'); m.build(False)


def dino():
    m = thing('DinoToy'); g = (.40, .74, .42); d = (.26, .58, .34); m.ball((.52, 0, -.04), (.80, .44, .40), 'Fur', g, 26); m.ball((.50, -.12, -.12), (.60, .345, .30), 'Fur', (.94, .92, .62), 20)
    m.tube([(.05, .02, 0), (-.06, .34, -.04), (-.02, .72, -.12), (.05, 1.08, -.20), (.12, 1.36, -.24)], [.38, .35, .27, .18, .07], 'Fur', g, 18)
    m.tube([(.95, 0, .05), (1.06, 0, .45), (1.02, 0, .82), (1.0, 0, 1.02)], [.36, .27, .24, .24], 'Fur', g, 18); m.ball((1.0, -.05, 1.12), (.39, .40, .34), 'Fur', g, 22); m.ball((1.0, -.24, 1.04), (.30, .23, .21), 'Fur', (.56, .84, .52), 16)
    for q in S:
        m.ball((1.0 + q * .22, -.33, 1.23), (.055, .04, .075), 'Shiny', INKC, 12); m.ball((1.0 + q * .235, -.36, 1.25), (.018, .012, .022), 'Plain', (1, 1, 1), 8); m.ball((1.0 + q * .29, -.31, 1.08), (.07, .04, .045), 'Cloth', PINK, 10); m.ball((1.0 + q * .09, -.455, 1.10), (.018, .012, .018), 'Plain', d, 8)
        for x in (.18, .84): m.ball((x, q * .27, -.33), (.17, .17, .14), 'Fur', d, 14)
    smile(m, (1.0, -.462, 1.02), .10)
    for x, y, z, r in ((1.24, .16, 1.32, .13), (1.33, .10, 1.02, .13), (1.30, .08, .66, .14), (.72, 0, .36, .15), (.36, 0, .36, .15), (.04, .10, .33, .14), (-.08, .46, .25, .12), (-.02, .80, .13, .10)):
        a = (.8, .3, .5) if x > 1 else (0, 0, 1); m.lathe((x, y, z), [(r, 0), (r * .6, r * .8), (0, r * 1.25)], 'Cloth', ORANGE, 10, a)
    m.build(False)


def longboard():
    m = thing('Longboard'); n = 40; o = []
    for i in range(n): t = 2 * PI * i / n; o.append((.42 * math.copysign(abs(math.cos(t)) ** .72, math.cos(t)), 1.5 + 1.95 * math.copysign(abs(math.sin(t)) ** .55, math.sin(t))))
    m.slab(o, .12, .26, 'Wood', WOODL, bev=.03); u0, v0, du, dv = reg('board'); k = .955; v = [(x * k, .112, 1.5 + (z - 1.5) * .985) for x, z in o]
    m.add(v, [list(range(n))], [[(u0 + du * (x / .84 + .5), v0 + dv * ((z + .45) / 3.9)) for x, y, z in v]], 'MovePrint', (1, 1, 1))
    m.box((0, .275, 1.5), (.70, .02, 3.3), 'Rubber', (.18, .17, .20), .008)
    for z in (.22, 2.78):
        m.box((0, .06, z), (.26, .10, .40), 'Steel', STEELC, .02); m.lathe((0, -.10, z), [(.07, -.10), (.09, 0), (.06, .14)], 'Steel', STEELC, 12, (0, 1, 0)); m.tube([(-.36, -.20, z), (.36, -.20, z)], .05, 'Steel', STEELC, 8)
        for q in S: m.lathe((q * .34, -.215, z), [(0, -.12), (.17, -.12), (.225, -.08), (.225, .08), (.17, .12), (0, .12)], 'Shiny', MINT, 20, (1, 0, 0)); m.lathe((q * .465, -.215, z), [(.09, 0), (0, .002)], 'Steel', INKC, 12, (q, 0, 0))
    m.build(False)


def stool():
    m = thing('Stool'); m.box((1, 0, .84), (2.86, .90, .30), 'Wood', WOODL, .05); m.box((1, 0, .66), (2.50, .70, .10), 'Wood', WOODD, .02)
    puff(m, (1, 0, 1.20), (1.38, .44, .24), 'Cloth', CORAL, .42, 32); m.tube([(1 + 1.40 * math.copysign(abs(math.cos(t)) ** .36, math.cos(t)), .452 * math.copysign(abs(math.sin(t)) ** .36, math.sin(t)), 1.18) for t in np.linspace(0, 2 * PI, 56)], .026, 'Cloth', CREAMC, 6, False)
    for x in (.45, 1, 1.55): m.ball((x, 0, 1.44), (.05, .05, .02), 'Cloth', CREAMC, 10)
    for q in S:
        x = 1 + q
        for y in S: m.box((x, y * .33, .10), (.70, .18, 1.14), 'Wood', WOODL, .05)
        m.box((x, 0, -.10), (.50, .52, .14), 'Wood', WOODD, .03); m.box((x, 0, .52), (.62, .60, .10), 'Wood', WOODD, .02)
        for y in S: m.box((x, y * .33, -.455), (.72, .20, .04), 'Rubber', INKC, .015)
    decal(m, 'front', (1, -.458, .84), .34, .17, 'bike'); m.build(False)


def snake():
    m = thing('SnakeToy'); p = [(-.30, 0, -.08), (.10, 0, -.10), (.60, 0, -.10), (.98, 0, .02), (1.02, 0, .50), (1.02, 0, .92), (1.35, 0, 1.06), (1.72, 0, 1.06), (1.95, 0, 1.05)]
    q = [Vector(a) for a in p]
    for _ in range(3): q = [q[0]] + [r for a, b in zip(q, q[1:]) for r in (a * .75 + b * .25, a * .25 + b * .75)] + [q[-1]]
    n = len(q); rad = [.10 + .28 * min(1, i / n * 5) ** .7 + .04 * (i / n) for i in range(n)]; stripe = lambda i: (.62, .50, .86) if (i // 6) % 2 else (.96, .82, .40)
    for i in range(0, n - 1, 3): a = q[i:min(n, i + 6)]; b = rad[i:min(n, i + 6)]; m.tube(a, b, 'Fur', stripe(i), 20, False) if len(a) > 1 else None
    m.ball(q[0], (.13, .11, .11), 'Fur', stripe(0), 12); m.ball((2.02, 0, 1.08), (.45, .43, .37), 'Fur', (.62, .50, .86), 24); m.ball((2.06, -.20, .98), (.34, .25, .22), 'Fur', (.96, .86, .58), 16)
    for s_ in S: m.ball((2.04 + s_ * .20, -.36, 1.20), (.058, .035, .078), 'Shiny', INKC, 12); m.ball((2.04 + s_ * .215, -.39, 1.225), (.02, .012, .025), 'Plain', (1, 1, 1), 8); m.ball((2.04 + s_ * .30, -.32, 1.04), (.065, .04, .04), 'Cloth', PINK, 10)
    smile(m, (2.05, -.452, 1.03), .09); m.box((2.05, -.455, .90), (.06, .02, .14), 'Cloth', RED, .01); m.box((1.02, 0, .50), (.86, .84, .16), 'Cloth', RED, .06); m.build(False)


def fishbowl():
    m = thing('FishBowl'); m.lathe((0, 0, -.47), [(0, 0), (.28, 0), (.30, .03), (.24, .05)], 'Shiny', (.30, .56, .72), 24); rnd = random.Random(4)
    m.lathe((0, 0, -.44), [(.22, 0), (.34, .06), (.37, .13), (.30, .16), (0, .17)], 'Plain', (.95, .84, .62), 22)
    for k in range(16): a, r = rnd.uniform(0, 6.28), rnd.uniform(0, .28); m.ball((r * math.cos(a), r * math.sin(a), -.27), rnd.uniform(.03, .055), 'Shiny', rnd.choice((CORAL, MINT, WHITE, SKYB, YEL)), 8)
    for k in range(3): m.tube([(.18 - k * .05, .10 + k * .05, -.28), (.22 - k * .05, .12, -.12), (.17 - k * .05, .13, .02), (.21 - k * .05, .12, .14 - k * .04)], [.03, .035, .025, .008], 'Plain', GREEN, 6)
    m.build(False); f = thing('FishBowl_Fish'); f.ball((0, 0, 0), (.135, .07, .095), 'Shiny', ORANGE, 16); f.ball((-.05, 0, -.03), (.09, .055, .05), 'Shiny', (1, .86, .60), 12)
    f.slab([(.10, 0), (.24, .11), (.20, 0), (.24, -.11)][::-1], -.012, .012, 'Plain', CORAL, bev=.002); f.slab([(-.02, .08), (.06, .08), (.03, .15)][::-1], -.01, .01, 'Plain', CORAL, bev=.002)
    for q in S: f.ball((-.085, q * .058, .02), (.022, .012, .024), 'Shiny', INKC, 8)
    f.build(False); g = thing('FishBowl_Glass'); g.lathe((0, 0, -.45), [(.24, 0), (.38, .10), (.455, .30), (.46, .48), (.40, .68), (.33, .78), (.36, .85), (.375, .87)], 'Shiny', (.80, .94, 1), 30); g.lathe((0, 0, .17), [(.415, 0), (0, 0)], 'Shiny', (.60, .86, .98), 30); g.build(False)
    r = thing('FishBowl_Rim'); ring(r, (0, 0, .42), .375, .026, 'Shiny', (.80, .94, .98), 'z', 30, 8); r.build(False)


def cactus():
    m = thing('Cactus'); m.lathe((0, 0, -.47), [(0, 0), (.27, 0), (.30, .03), (.36, .34), (.40, .35), (.40, .46), (.35, .47), (.33, .41), (0, .41)], 'Plain', (.86, .42, .26), 26)
    g = (.24, .56, .32); m.ball((0, 0, .14), (.31, .31, .29), 'Plain', g, 30, fn=lambda p: tuple(c * (1 + .07 * math.cos(9 * math.atan2(p[1], p[0]))) if i < 2 else c for i, c in enumerate(p)))
    for q in S: m.ball((q * .31, 0, .20), (.11, .11, .15), 'Plain', (.32, .66, .38), 14)
    rnd = random.Random(2)
    for k in range(34):
        a, e = rnd.uniform(0, 6.28), rnd.uniform(-.2, 1.2); d = Vector((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e))); p = Vector((0, 0, .14)) + d * .29; m.tube([p, p + d * .07], [.008, .002], 'Plain', CREAMC, 4)
    for k in range(6): a = k * PI / 3; m.ball((.075 * math.cos(a), .075 * math.sin(a), .425), (.062, .062, .025), 'Plain', PINK, 10)
    m.ball((0, 0, .435), (.04, .04, .025), 'Plain', YEL, 10)
    for q in S: m.ball((q * .10, -.302, .16), (.028, .02, .038), 'Shiny', INKC, 8); m.ball((q * .17, -.275, .09), (.04, .02, .025), 'Plain', PINK, 8)
    smile(m, (0, -.315, .11), .04, r=.010)
    u0, v0, du, dv = reg('upright'); wrap = lambda p, a, b: Vector(((.34 + .028 * b) * math.sin((a - .5) * .9), -(.34 + .028 * b) * math.cos((a - .5) * .9), p[2])); m.grid((0, 0, -.42), (1, 0, 0), (0, 0, .27), 8, 1, 'MovePrint', (1, 1, 1), (du, dv), (u0, v0), wrap); m.build(False)


def ball_(): m = thing('HoopBall'); m.ball((0, 0, 0), .455, 'Basket', (1, 1, 1), 32, uvm=1); m.build(False)


def kitty():
    o = (.95, .58, .22); d = (.80, .38, .10); c = CREAMC
    u = thing('Kitty_Cushion'); puff(u, (.5, 0, -.40), (.96, .46, .10), 'Cloth', (.52, .42, .76), .40, 28); u.build(False)
    b = thing('Kitty_Body'); b.ball((.42, .02, -.10), (.78, .40, .31), 'Fur', o, 26); b.ball((.40, -.10, -.18), (.62, .30, .20), 'Fur', c, 18)
    for x in (.02, .26, .50): b.tube([(x + .05 * math.sin(t * 2), .02 + .395 * math.cos(t) * (1 - .4 * (x - .4) ** 2), -.10 + .312 * math.sin(t) * (1 - .45 * (x - .42) ** 2)) for t in np.linspace(.5, PI - .5, 11)], [.012, .03, .036, .04, .04, .04, .04, .04, .036, .03, .012], 'Fur', d, 8)
    for y in (-.24, -.06): b.ball((1.05, y - .06, -.33), (.17, .085, .07), 'Fur', c, 12)
    b.build(False)
    h = Mesh('Kitty_Head', (1.02 * C, -.02 * C, .02 * C)); h.xf.append(lambda p: Vector(p) * C); X, Z = 1.05, .06
    h.ball((X, -.03, Z), (.37, .34, .30), 'Fur', o, 24)
    for q in S:
        h.lathe((X + q * .20, .02, Z + .21), [(.12, 0), (.08, .11), (0, .20)], 'Fur', o, 12, (q * .35, 0, 1)); h.lathe((X + q * .20, -.03, Z + .22), [(.07, 0), (0, .13)], 'Fur', PINK, 10, (q * .35, 0, 1))
        h.ball((X + q * .10, -.30, Z - .09), (.115, .08, .085), 'Fur', c, 12)
        for k in S: h.tube([(X + q * .16, -.36, Z - .08), (X + q * .36, -.33, Z - .07 + k * .035)], .007, 'Plain', c, 4)
    h.ball((X, -.375, Z - .045), (.032, .02, .022), 'Plain', PINK, 8)
    for x in (-.09, 0, .09): h.tube([(X + x, -.27, Z + .215), (X + x * .9, -.20, Z + .265), (X + x * .8, -.08, Z + .29)], [.012, .024, .012], 'Fur', d, 6)
    h.build(False)
    for n in ('Shut', 'Open'):
        e = Mesh('Kitty_' + n, (1.02 * C, -.02 * C, .02 * C)); e.xf.append(lambda p: Vector(p) * C)
        for q in S:
            if n == 'Shut': e.tube([(X + q * .155 + .065 * math.cos(t), -.342 + .02 * abs(math.cos(t)), Z + .035 - .035 * math.sin(t)) for t in np.linspace(0, PI, 7)], .015, 'Plain', INKC, 6)
            else: e.ball((X + q * .155, -.315, Z + .045), (.062, .04, .072), 'Shiny', INKC, 12); e.ball((X + q * .155 + .02, -.35, Z + .07), (.02, .012, .024), 'Plain', (1, 1, 1), 8)
        e.build(False)
    t = Mesh('Kitty_Tail', (-.30 * C, .10 * C, -.24 * C)); t.xf.append(lambda p: Vector(p) * C)
    t.tube([(-.28, .10, -.24), (-.40, -.08, -.28), (-.30, -.32, -.30), (.0, -.41, -.31), (.30, -.42, -.31), (.48, -.42, -.30)], [.09, .10, .10, .10, .10, .08], 'Fur', o, 12); t.ball((.50, -.42, -.30), (.10, .085, .085), 'Fur', c, 12); t.build(False)


# ================================================================ the cartons
def cartons():
    T = .035
    for frame, W, H, D in (('Kraft', 3, 2, 3), ('Kraft', 4, 2, 3), ('Kraft', 4, 2, 2), ('Kraft', 4, 3, 3), ('Cooler', 3, 2, 3), ('Van', 4, 2, 4), ('Shelf', 3, 2, 2), ('Nook', 3, 3, 3)):
        mat, skin, lid, inner, prints = dict(Kraft=('Kraft', KR, KR, (1, 1, 1), ('logo', 'care')), Cooler=('Cloth', (.30, .58, .90), (.96, .97, .98), (.86, .94, 1), ('goose', 'fox')), Van=('Paint', (.98, .95, .86), ORANGE, (.92, .96, 1), ('logo', 'goose')),
                                             Shelf=('Wood', (.94, .80, .60), (.98, .88, .72), (1, .94, .84), (None, None)), Nook=('Wood', (.78, .86, .78), (.94, .80, .58), (1, .95, .86), (None, None)))[frame]
        rim = 'Corr' if frame == 'Kraft' else mat; rimc = (.86, .70, .50) if frame == 'Kraft' else cl(lid, .94)
        n = f'{frame}{W}{H}{D}_'; hx, hy, h = W * C / 2 + .008, D * C / 2 + .008, H * C + .012; dark = lambda v: tuple(c * (.80 + .20 * min(1, max(0, v[2] / h))) for c in inner)
        def flat(m): o = m.build(False); o['flat'] = 1
        f = Mesh(n + 'Floor'); f.box((0, 0, -T / 2), (2 * hx + 2 * T, 2 * hy + 2 * T, T), mat, skin, .006); f.grid((-hx, -hy, .003), (2 * hx, 0, 0), (0, 2 * hy, 0), W, D, 'BoxGrid', tuple(c * .85 for c in inner), (W, D))
        if frame == 'Nook':  # the stairs go up through the cupboard: two treads of solid step
            for x0, x1, z in ((-hx, -hx + C + .008, 2 * C), (-hx + C + .008, -hx + 2 * C + .008, C)):
                f.box(((x0 + x1) / 2, 0, z / 2), (x1 - x0, 2 * hy, z - .004), 'Wood', cl(skin, .92), .01); f.box(((x0 + x1) / 2 + .006, 0, z - .012), (x1 - x0 + .012, 2 * hy, .024), 'Wood', WOODL, .008)
                for y in range(3): decal(f, 'right', (x1 + .003, (y - 1) * C, z - C * .5), .16, .16, 'star')
        flat(f)
        for s_, nm in ((1, 'N'), (-1, 'S')):
            m = Mesh(n + nm, (0, s_ * (hy + T / 2), 0)); hh = h if frame != 'Van' or s_ > 0 else .10; m.box((0, s_ * (hy + T / 2), hh / 2 - T / 2), (2 * hx + 2 * T, T, hh + T), mat, skin, .006)
            o, u = ((-hx, hy - .003, 0), (2 * hx, 0, 0)) if s_ > 0 else ((hx, -hy + .003, 0), (-2 * hx, 0, 0)); m.grid(o, u, (0, 0, hh), W, H, 'BoxGrid', dark, (W, H * hh / h))
            m.grid((-hx - T, s_ * (hy + T / 2) - T / 2, hh + .001), (2 * hx + 2 * T, 0, 0), (0, T, 0), 1, 1, rim, rimc, (W * 1.5, .22))
            if hh == h:
                for y in range(H): m2 = 'front' if s_ > 0 else 'back'; decal(m, m2, ((-s_) * (hx - .11), s_ * (hy - .006), (y + .5) * C + .06), .17, .17, f'lay{y + 1}')
            if prints[0] and hh == h: decal(m, 'back' if s_ > 0 else 'front', (0, s_ * (hy + T + .004), h * .50), min(1.15, W * C * .82), min(1.15, W * C * .82) / 2, prints[0])
            flat(m)
        for s_, nm in ((1, 'E'), (-1, 'W')):
            m = Mesh(n + nm, (s_ * (hx + T / 2), 0, 0)); m.box((s_ * (hx + T / 2), 0, h / 2 - T / 2), (T, 2 * hy, h + T), mat, tuple(c * .96 for c in skin), .006)
            o, u = ((hx - .003, hy, 0), (0, -2 * hy, 0)) if s_ > 0 else ((-hx + .003, -hy, 0), (0, 2 * hy, 0)); m.grid(o, u, (0, 0, h), D, H, 'BoxGrid', dark, (D, H))
            m.grid((s_ * (hx + T / 2) - T / 2, -hy, h + .001), (T, 0, 0), (0, 2 * hy, 0), 1, 1, rim, rimc, (.22, D * 1.5))
            for y in range(H): decal(m, 'left' if s_ > 0 else 'right', (s_ * (hx - .006), s_ * (hy - .11), (y + .5) * C + .06), .17, .17, f'lay{y + 1}')
            if prints[1]: w_ = .5 if prints[1] == 'care' else .52; decal(m, 'right' if s_ > 0 else 'left', (s_ * (hx + T + .004), 0, h * .50), min(1.0, D * C * .8) if prints[1] == 'care' else w_, min(.5, D * C * .4) if prints[1] == 'care' else w_, prints[1])
            flat(m)
        if frame == 'Van': continue
        for s_, nm in ((1, 'N'), (-1, 'S')):  # long flaps meet in the middle
            m = Mesh(n + 'Flap' + nm, (0, s_ * (hy + T), h)); L_ = hy + T; m.box((0, s_ * (hy + T - L_ / 2), h + T * 1.6), (2 * hx + 2 * T, L_ - .004, T * .8), mat, tuple(min(1, c * 1.04) for c in lid), .006)
            m.grid((-hx - T, s_ * .004 - .0, h + T * 1.2), (2 * hx + 2 * T, 0, 0), (0, 0, T * .8), 1, 1, rim, rimc, (W * 1.5, .22)); flat(m)
        for s_, nm in ((1, 'E'), (-1, 'W')):
            m = Mesh(n + 'Flap' + nm, (s_ * (hx + T), 0, h)); L_ = hy * .92; m.box((s_ * (hx + T - L_ / 2), 0, h + T * .5), (L_, 2 * hy + 2 * T - .01, T * .8), mat, lid, .006); flat(m)
    m = Mesh('Crumple'); rnd = random.Random(7); m.ball((0, 0, 0), .17, 'MovePrint', (1, 1, 1), 16, fn=lambda p: Vector(p) * rnd.uniform(.80, 1.08)); u0, v0, du, dv = reg('news')
    m.uv = [[(u0 + du * (a % 1), v0 + dv * (b % 1)) for a, b in q] for q in m.uv]; m.build(False)
    m = Mesh('TapeGun'); m.lathe((0, .06, .16), [(.07, 0), (.15, 0), (.15, .12), (.07, .12), (.07, 0)], 'Shiny', (.92, .72, .42), 24, (0, -1, 0)); m.box((.02, 0, .12), (.30, .16, .06), 'Shiny', RED, .02); m.box((.16, 0, .06), (.05, .17, .14), 'Steel', STEELC, .01)
    m.tube([(-.08, 0, .10), (-.20, 0, .20), (-.26, 0, .34)], [.035, .045, .04], 'Rubber', INKC, 10); m.build(False)
    m = Mesh('Stamper'); m.box((0, 0, .04), (.42, .42, .08), 'Wood', (.70, .34, .20), .02); m.lathe((0, 0, .08), [(.12, 0), (.07, .05), (.055, .14), (.09, .20), (.11, .28), (.08, .35), (0, .37)], 'Wood', (.86, .52, .30), 20); m.box((0, 0, -.008), (.38, .38, .016), 'Rubber', (.80, .12, .10), .004); m.build(False)
    m = Mesh('MoveStar'); p = [((.12 if i % 2 == 0 else .055) * math.cos(PI / 2 + PI * i / 5), (.12 if i % 2 == 0 else .055) * math.sin(PI / 2 + PI * i / 5)) for i in range(10)]; m.slab(p, -.02, .02, 'Brass', GOLD, bev=.01); m.build(False)


def extras():
    # a small purple fog: round, soft, with a wisp on top and a tail; eyes are separate so it can blink
    v0, v1 = (.40, .24, .66), (.74, .56, .95); m = thing('Foggy_Body'); tone = shade(v0, v1, -.40 * C, .34 * C)
    m.ball((0, 0, -.08), (.40, .38, .34), 'Fur', tone, 26)
    for x, y, z, r in ((-.27, .02, -.26, .19), (.27, .03, -.27, .18), (0, .20, -.24, .22), (-.12, -.16, -.30, .16), (.15, -.15, -.31, .15), (-.20, .05, .16, .17), (.17, .04, .19, .16)): m.ball((x, y, z), (r, r, r * .9), 'Fur', tone, 16)
    m.tube([(0, .02, .22), (.05, .02, .34), (.13, .01, .41), (.20, .0, .37)], [.13, .095, .055, .02], 'Fur', v1, 12)
    for q in S: m.ball((q * .25, -.335, -.13), (.062, .03, .038), 'Cloth', PINK, 10)
    m.build(False)
    e = thing('Foggy_Open')
    for q in S: e.ball((q * .135, -.375, -.01), (.062, .036, .085), 'Shiny', INKC, 14); e.ball((q * .135 + .02, -.408, .025), (.020, .012, .026), 'Plain', (1, 1, 1), 8)
    e.ball((0, -.395, -.12), (.032, .02, .026), 'Plain', (.30, .12, .34), 10); e.build(False)
    e = thing('Foggy_Shut')
    for q in S:
        for k in S: e.tube([(q * .195, -.372, -.01 + k * .050), (q * .085, -.395, -.01)], .017, 'Plain', INKC, 6)
    smile(e, (0, -.40, -.14), .05, up=True, r=.013); e.build(False)
    # the basket for whatever is given away
    b = Mesh('GiveBasket'); W_ = lambda z: .40 + .07 * z / .34
    for k in range(6):
        z = .03 + k * .062; b.tube([(W_(z) * 1.12 * math.copysign(abs(math.cos(t)) ** .6, math.cos(t)), W_(z) * .92 * math.copysign(abs(math.sin(t)) ** .6, math.sin(t)), z + .012 * math.sin(t * 12 + k * PI)) for t in np.linspace(0, 2 * PI, 60)], .034, 'Wood', cl(WOODL, .90 + .06 * (k % 2)), 8, False)
    b.lathe((0, 0, .01), [(0, 0), (.40, 0), (.40, .03), (0, .03)], 'Wood', WOODD, 24); puff(b, (0, 0, .10), (.40, .32, .07), 'Cloth', (.98, .86, .88), .6, 20)
    b.tube([(.50 * math.cos(t), 0, .34 + .34 * math.sin(t)) for t in np.linspace(0, PI, 20)], .030, 'Wood', WOODD, 8)
    b.box((0, -.455, .20), (.46, .02, .24), 'Paper', WHITE, .01)
    for q in S: b.ball((q * .042, -.468, .225), (.062, .012, .058), 'Cloth', RED, 12)
    b.slab([(-.096, .212), (0, .10), (.096, .212)], -.478, -.460, 'Cloth', RED, bev=.004); b.ball((.0, 0, .70), (.10, .05, .055), 'Cloth', CORAL, 12)
    for q in S: b.ball((q * .13, 0, .70), (.10, .045, .07), 'Cloth', CORAL, 12, rot=(0, q * .3, 0))
    b.build(False)
    # an open carton for the cat to hide in
    h = Mesh('HideBox'); X, Y, Z = .50, .42, .56; T = .03
    for q in S:
        h.box((q * X, 0, Z / 2), (T, 2 * Y, Z), 'Kraft', KR, .006); h.box((0, q * Y, Z / 2), (2 * X, T, Z), 'Kraft', cl(KR, .97), .006); h.box((q * (X + .13), 0, Z + .03), (.30, 2 * Y - .04, T * .8), 'Kraft', cl(KR, 1.05), .006, (0, q * .35, 0)); h.box((0, q * (Y + .13), Z + .03), (2 * X - .04, .30, T * .8), 'Kraft', cl(KR, 1.05), .006, (-q * .35, 0, 0))
    h.box((0, 0, .015), (2 * X, 2 * Y, .03), 'Kraft', cl(KR, .6), .006); decal(h, 'front', (0, -Y - T / 2 - .004, Z * .5), .80, .40, 'logo'); decal(h, 'right', (X + T / 2 + .004, 0, Z * .5), .60, .30, 'care'); h.box((0, -Y - T / 2 - .006, Z - .05), (.09, .006, .10), 'Paper', (.94, .78, .50), .002); h.build(False)
    t = Mesh('TailTip'); t.tube([(0, 0, 0), (.02, 0, .14), (-.03, 0, .27), (.03, 0, .38)], [.045, .048, .046, .038], 'Fur', (.95, .58, .22), 12); t.ball((.035, 0, .40), (.046, .044, .055), 'Fur', CREAMC, 12); t.build(False)
    # old photographs, one per place
    for k, n in enumerate(('st_bear', 'dino', 'fox', 'goose', 'st_tower')):
        p = Mesh(f'Photo{k}'); p.box((0, 0, 0), (.30, .012, .36), 'Paper', WHITE, .004); decal(p, 'front', (0, -.009, .03), .25, .25, n); p.box((0, -.010, .175), (.10, .004, .05), 'Paper', (.98, .84, .50), .001, (0, .12, 0)); p.build(False)
    # clasps and the little cloud the fog turns into
    c = Mesh('Clasp'); c.box((0, 0, 0), (.16, .05, .20), 'Brass', GOLD, .02); c.box((0, -.03, .02), (.10, .03, .10), 'Steel', STEELC, .012); c.build(False)
    c = thing('Cloudlet')
    for x, y, z, r in ((0, 0, 0, .34), (-.32, .02, -.06, .24), (.33, .0, -.05, .25), (-.14, .02, .18, .22), (.16, .02, .16, .20)): c.ball((x, y, z), (r, r * .8, r * .82), 'Fur', shade((.84, .88, .97), (1, 1, 1), -.2 * C, .2 * C), 20)
    for q in S: c.ball((q * .11, -.275, .02), (.028, .018, .040), 'Shiny', INKC, 10); c.ball((q * .20, -.25, -.06), (.045, .02, .026), 'Cloth', PINK, 10)
    smile(c, (0, -.282, -.03), .045, r=.011); c.build(False)


# ================================================================ the yard in front of the dorms
def cl(col, k): return tuple(min(1, c * k) for c in col)


def leafball(m, c, r, n, seed, col=(.36, .66, .30)):
    rnd = random.Random(seed)
    for i in range(n):
        a = rnd.uniform(0, 6.28); e = rnd.uniform(-.4, 1.3); d = Vector((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e) * .85)); p = Vector(c) + d * r * .62; q = r * rnd.uniform(.46, .66)
        lo, hi = cl(col, .62), cl(col, 1.28); m.ball(p, (q, q, q * .86), 'Plain', lambda v, z=p[2], q=q: tuple(a_ + (b_ - a_) * min(1, max(0, (v[2] - z + q) / (2 * q))) for a_, b_ in zip(lo, hi)), 14)


def tree(m, x, y, h, r, seed):
    m.tube([(x, y, 0), (x + .06, y, h * .4), (x - .04, y, h * .8)], [.16, .12, .10], 'Wood', (.46, .30, .20), 10); leafball(m, (x, y, h), r, 13, seed)
    m.lathe((x, y, 0), [(.62, 0), (.66, .16), (.56, .18), (.54, .10), (0, .12)], 'Paint', (.90, .84, .74), 20)


def scooter(m, x, y, a, col):
    m.xf.append(place((x, y, 0), a))  # faces +x
    for q in (-.42, .44): m.lathe((q, .06, .19), [(.09, 0), (.18, 0), (.20, .03), (.20, .09), (.18, .12), (.09, .12), (.09, 0)], 'Rubber', INKC, 20, (0, -1, 0)); m.lathe((q, .05, .19), [(.09, 0), (.09, .10), (0, .10)], 'Steel', STEELC, 14, (0, -1, 0))
    puff(m, (-.36, 0, .42), (.34, .14, .17), 'Shiny', col, .7, 18); m.box((.06, 0, .23), (.42, .24, .07), 'Shiny', cl(col, .8), .03); puff(m, (.36, 0, .50), (.11, .17, .30), 'Shiny', col, .7, 16, (0, -.28, 0)); m.ball((.45, 0, .27), (.17, .10, .12), 'Shiny', col, 14)
    puff(m, (-.33, 0, .62), (.34, .13, .055), 'Rubber', (.18, .13, .14), .6, 16); m.tube([(.30, 0, .72), (.25, 0, .90)], .035, 'Steel', STEELC, 8); m.tube([(.22, -.24, .92), (.27, 0, .92), (.22, .24, .92)], .024, 'Rubber', INKC, 8); m.ball((.36, 0, .86), (.09, .11, .09), 'Shiny', col, 12); m.ball((.43, 0, .86), (.03, .07, .06), 'Plain', CREAMC, 10)
    for q in S: m.tube([(.26, q * .20, .93), (.28, q * .25, 1.06)], .010, 'Steel', STEELC, 5); m.ball((.28, q * .27, 1.10), (.02, .06, .045), 'Steel', STEELC, 8)
    m.xf.pop()


def carton(m, x, y, z, w, d, h, a, prt=None):
    m.xf.append(place((x, y, z), a)); m.box((0, 0, h / 2), (w, d, h), 'Kraft', cl(KR, random.uniform(.92, 1.06)), .012); m.box((0, 0, h + .002), (w + .004, .09, .008), 'Paper', (.94, .78, .50), .002); m.box((0, -d / 2 - .002, h - .06), (.09, .008, .12), 'Paper', (.94, .78, .50), .002)
    if prt: decal(m, 'front', (0, -d / 2 - .006, h * .45), min(w * .8, h * 1.3), min(w * .8, h * 1.3) / 2, prt)
    m.xf.pop()


def yard():
    random.seed(5)
    def still(m, flat=False): o = m.build(True); return o
    g = Mesh('Ground'); g.grid((-17, -7, 0), (34, 0, 0), (0, 10.6, 0), 34, 11, 'Paver', (1, 1, 1), (17, 5.3)); g.grid((-17, 7.0, 0), (34, 0, 0), (0, 2.1, 0), 34, 3, 'Paver', (1, 1, 1), (17, 1.05), (0, .3))
    g.grid((-17, 3.6, -.015), (34, 0, 0), (0, 3.4, 0), 30, 4, 'Paint', (.60, .60, .66), (14, 1.4))
    for y in (3.62, 6.98): g.box((0, y, .0), (34, .12, .05), 'Paint', (.94, .90, .82), .015)
    for k in range(12): g.box((-15.6 + k * 2.8, 6.55, -.010), (1.3, .10, .012), 'Paint', (1, .98, .90), .002)
    g.box((0, 9.2, .06), (34, .22, .14), 'Paint', (.90, .86, .78), .03); g.grid((-17, 9.3, .11), (34, 0, 0), (0, 2.2, 0), 20, 3, 'Paver', (.92, .90, .96), (17, 1.1)); still(g)
    t = Mesh('Tarps')
    for q in S:
        x0 = 1.18 if q > 0 else -3.62; w = lambda p, a, b, x0=x0: Vector((p[0], p[1], .014 + .010 * math.sin(p[0] * 5 + p[1] * 3) * math.sin(p[1] * 4) + (.03 * max(0, abs(a - .5) * 2 - .92) / .08 + .03 * max(0, abs(b - .5) * 2 - .92) / .08) * random.random()))
        t.grid((x0, -1.62, 0), (2.44, 0, 0), (0, 3.36, 0), 18, 22, 'Tarp', (1, 1, 1), (1, 1), (0, 0), w)
    still(t)
    b = Mesh('Stand')  # a pallet with a lazy susan on it
    for y in np.linspace(-.92, .92, 7): b.box((0, y, .265), (2.16, .24, .06), 'Wood', cl(WOODL, random.uniform(.86, 1.06)), .012)
    for x in (-.92, 0, .92): b.box((x, 0, .17), (.18, 2.06, .13), 'Wood', WOODD, .012); b.box((x, 0, .07), (.20, 2.10, .06), 'Wood', WOODL, .01)
    b.lathe((0, 0, .29), [(0, 0), (.46, 0), (.46, .045), (0, .045)], 'Steel', STEELC, 30); still(b)
    d = Mesh('Turn'); d.lathe((0, 0, .335), [(0, 0), (1.10, 0), (1.13, .015), (1.13, .05), (1.10, .062)], 'Wood', (.94, .74, .50), 48)
    for i in range(9):  # planks across the top
        x0, x1 = -1.12 + i * 2.24 / 9, -1.12 + (i + 1) * 2.24 / 9; R_ = 1.105; xs = np.linspace(max(x0 + .006, -R_), min(x1 - .006, R_), 7); hw = [math.sqrt(max(0, R_ * R_ - x * x)) for x in xs]; o_ = i * .23
        d.add([(x, -h_, .4) for x, h_ in zip(xs, hw)] + [(x, h_, .4) for x, h_ in zip(xs, hw)], [[k, k + 1, k + 8, k + 7] for k in range(6)], [[((xs[k % 7]) * .55 + o_, (-1 if k < 7 else 1) * hw[k % 7] * .55) for k in (j, j + 1, j + 8, j + 7)] for j in range(6)], 'Wood', cl((.94, .74, .50), 1 + .07 * math.sin(i * 2.3))); d.lathe((0, 0, .345), [(1.125, 0), (1.15, .01), (1.15, .035), (1.125, .045)], 'Brass', GOLD, 48)
    for k in range(4):
        a = k * PI / 2; c, s_ = math.cos(a), math.sin(a); d.add([(1.02 * c - .05 * -s_, 1.02 * s_ - .05 * c, .402), (1.02 * c + .05 * -s_, 1.02 * s_ + .05 * c, .402), (1.09 * c, 1.09 * s_, .402)], [[0, 1, 2]], [[(0, 0)] * 3], 'Plain', CORAL)
    d.build(False)
    # roller conveyor climbing to the truck
    r = Mesh('Conveyor'); y0, y1, z0, z1 = 1.24, 3.72, .38, .80; f = lambda y: z0 + (z1 - z0) * (y - y0) / (y1 - y0); ang = math.atan2(z1 - z0, y1 - y0)
    for q in S:
        r.box((q * .90, (y0 + y1) / 2, (z0 + z1) / 2 + .0), (.08, y1 - y0, .13), 'Shiny', ORANGE, .02, (ang, 0, 0))
        for y in (1.5, 2.5, 3.45): r.box((q * .90, y, f(y) / 2 - .03), (.07, .07, f(y) - .05), 'Steel', STEELC, .012); r.box((q * .90, y, .02), (.16, .16, .04), 'Rubber', INKC, .01)
    for k in range(17): y = y0 + .08 + k * (y1 - y0 - .16) / 16; r.tube([(-.86, y, f(y) + .012), (.86, y, f(y) + .012)], .045, 'Steel', (.80, .82, .85), 10)
    for y in (1.5, 2.5, 3.45): r.tube([(-.88, y, f(y) * .45), (.88, y, f(y) * .45)], .03, 'Steel', STEELC, 8)
    still(r)
    # ---------------- the dorms: T on the left, O on the right, an arcade in between
    b = Mesh('Dorm'); Y = 11.2; ST = 2.55
    for q, x0, x1, col, acc in ((0, -13.2, -2.3, (.98, .90, .76), (.30, .62, .74)), (1, 2.3, 13.2, (.99, .86, .72), (.92, .50, .32))):
        L_ = x1 - x0; b.grid((x0, Y, 0), (L_, 0, 0), (0, 0, 4 * ST + .4), 12, 10, 'Facade', col, (L_ / 1.6, (4 * ST + .4) / 1.6)); sx = x1 if q == 0 else x0; b.grid((sx, Y, 0) if q == 0 else (sx, Y + 4, 0), (0, 4, 0) if q == 0 else (0, -4, 0), (0, 0, 4 * ST + .4), 3, 8, 'Facade', cl(col, .9), (2.5, 6.6))
        b.box(((x0 + x1) / 2, Y + 1.9, 4 * ST + .5), (L_ + .4, 4.4, .24), 'Paint', acc, .04); b.box(((x0 + x1) / 2, Y - .06, .3), (L_ + .1, .16, .6), 'Paint', cl(acc, .8), .03); bays = 4; bw = L_ / bays; rnd = random.Random(q + 3)
        for fl in range(4):
            z = fl * ST + .14 * (fl > 0); b.box(((x0 + x1) / 2, Y - .05, fl * ST + ST), (L_ + .06, .14, .16), 'Paint', acc, .02)
            for i in range(bays):
                cx = x0 + bw * (i + .5); b.box((cx, Y - .02, z + 1.42), (1.62, .10, 1.42), 'Paint', WHITE, .03); b.box((cx, Y - .05, z + 1.42), (1.46, .08, 1.26), 'Shiny', (.34, .56, .68), .01)
                for p in S: b.box((cx + p * .36, Y - .10, z + 1.42), (.03, .04, 1.26), 'Paint', WHITE, .006)
                b.grid((cx - .71, Y - .094, z + .81), (.5, 0, 0), (0, 0, 1.22), 5, 1, 'Cloth', rnd.choice(((.98, .86, .60), (.80, .90, .80), (.98, .78, .74), (.76, .86, .95))), (1, 1), fn=lambda p, a, c_: Vector((p[0], p[1] - .02 * math.sin(a * 18), p[2])))
                if fl == 0: leafball(b, (cx, Y - .5, .42), .5, 8, i + q * 9, (.40, .68, .34)); continue
                b.box((cx, Y - .52, z + .06), (2.15, .98, .12), 'Paint', cl(col, .98), .02)  # balcony
                for p in np.linspace(-1.0, 1.0, 11): b.box((cx + p, Y - .97, z + .46), (.035, .035, .72), 'Paint', acc, .006)
                b.box((cx, Y - .97, z + .84), (2.12, .07, .06), 'Paint', acc, .015); b.box((cx + (.72 if i % 2 else -.72), Y - .28, z + .42), (.54, .34, .44), 'Paint', (.94, .94, .92), .03); ring(b, (cx + (.72 if i % 2 else -.72), Y - .46, z + .42), .15, .012, 'Steel', (.6, .6, .62), 'y', 16, 5)
                if rnd.random() < .8:  # laundry
                    b.tube([(cx - .95, Y - .70, z + 1.62), (cx + .95, Y - .70, z + 1.58)], .012, 'Steel', STEELC, 5); x = cx - .78
                    while x < cx + .62:
                        w_ = rnd.uniform(.22, .40); h_ = rnd.uniform(.34, .66); b.grid((x, Y - .70, z + 1.60 - h_), (w_, 0, 0), (0, 0, h_), 4, 1, 'Cloth', rnd.choice((CORAL, SKYB, YEL, MINT, WHITE, PINK, (.60, .50, .82))), (.5, .5), fn=lambda p, a, c_: Vector((p[0], p[1] + .03 * math.sin(a * 9) * (1 - c_), p[2]))); x += w_ + rnd.uniform(.05, .14)
                if rnd.random() < .5: b.lathe((cx - .3, Y - .80, z + .12), [(0, 0), (.09, 0), (.12, .16), (0, .16)], 'Plain', (.84, .44, .28), 12); leafball(b, (cx - .3, Y - .80, z + .40), .20, 5, i * 7 + fl)
    # the arcade with the glass doors and both signs
    b.box((0, Y + .5, 3.05), (4.7, 2.6, .30), 'Paint', (.98, .93, .82), .05); b.box((0, Y - .86, 3.05), (4.74, .12, .34), 'Paint', CORAL, .03); b.grid((-2.3, Y + 1.4, 0), (4.6, 0, 0), (0, 0, 3), 3, 3, 'Facade', (.98, .90, .76), (3, 2)); b.box((0, Y + .5, 3.9), (3.4, 2.0, 1.4), 'Facade', (.99, .92, .80), .04, None, .6)
    for x in (-2.12, 2.12): b.lathe((x, Y - .62, .1), [(.20, 0), (.20, .12), (.15, .18), (.14, 2.6), (.19, 2.72), (.19, 2.85)], 'Paint', WHITE, 18)
    for x in (-.62, .62): b.box((x, Y + 1.36, 1.22), (1.16, .10, 2.36), 'Paint', (.30, .50, .56), .02); b.box((x, Y + 1.30, 1.28), (.96, .06, 2.02), 'Shiny', (.52, .76, .84), .01); b.box((x * .28, Y + 1.24, 1.15), (.05, .05, .46), 'Brass', GOLD, .012)
    for k in range(3): b.box((0, Y - 1.05 - k * .26 + .2, .16 - k * .05), (3.9 + k * .3, .5, .12 + .0), 'Paint', (.92, .88, .82), .02)
    decal(b, 'front', (-1.15, Y - .935, 3.62 - .57), .84, .28, 'sign_t'); decal(b, 'front', (1.15, Y - .935, 3.05), .84, .28, 'sign_o')
    still(b)
    s_ = Mesh('Banner'); w = lambda p, a, c_: Vector((p[0], p[1] + .05 * math.sin(a * 21), p[2] - .16 * (1 - (2 * a - 1) ** 2))); u0, v0, du, dv = reg('banner'); s_.grid((-3.0, Y - 1.4, 4.05), (6.0, 0, 0), (0, 0, .67), 30, 2, 'MovePrint', (1, 1, 1), (du, dv), (u0, v0), w)
    o = s_.build(False); o['flat'] = 1
    # ---------------- props round the edge
    p = Mesh('Props'); tree(p, -6.9, 8.0, 3.0, 1.5, 3); tree(p, 7.4, 8.0, 3.3, 1.6, 5); tree(p, -11.4, 8.1, 3.4, 1.7, 7); tree(p, 12.0, 8.0, 3.2, 1.6, 9)
    carton(p, -4.25, 2.35, 0, .82, .66, .60, .2); carton(p, -4.20, 2.40, .60, .62, .52, .46, -.25); carton(p, -3.42, 2.75, 0, .58, .50, .42, -.4); carton(p, 4.55, 2.9, 0, .90, .70, .66, -.25, 'care'); carton(p, 5.45, 3.2, 0, .60, .55, .50, .3); carton(p, 4.6, 2.95, .66, .60, .50, .40, .3, 'logo')
    scooter(p, -5.2, 7.9, -1.25, CORAL); scooter(p, -4.3, 8.0, -1.35, (.30, .62, .66)); scooter(p, -3.4, 7.95, -1.2, (.96, .78, .30)); scooter(p, 9.3, 7.9, -1.8, (.86, .88, .90))
    # hand truck leaning by the cartons
    for q in S: p.tube([(-5.35 + q * .20, 3.05, .10), (-5.35 + q * .20, 3.30, 1.20), (-5.35 + q * .12, 3.36, 1.36)], .025, 'Shiny', RED, 8); p.lathe((-5.35 + q * .28, 3.10, .13), [(0, -.04), (.13, -.04), (.13, .04), (0, .04)], 'Rubber', INKC, 16, (1, 0, 0))
    for z in (.35, .68, 1.0): p.tube([(-5.55, 3.05 + z * .22, z), (-5.15, 3.05 + z * .22, z)], .018, 'Shiny', RED, 6)
    p.box((-5.35, 2.92, .04), (.46, .30, .025), 'Steel', STEELC, .006)
    # chalk notice
    p.xf.append(place((-2.27, 3.10, 0), .16)); p.box((0, .02, .62), (.86, .04, 1.18), 'Wood', WOODD, .012, (-.18, 0, 0)); p.box((0, .36, .60), (.80, .035, 1.16), 'Wood', WOODD, .012, (.22, 0, 0)); u0, v0, du, dv = reg('notice'); p.grid((-.38, -.105, .09), (.76, 0, 0), (0, .195, 1.06), 1, 1, 'MovePrint', (1, 1, 1), (du, dv), (u0, v0)); p.xf.pop()
    # lamp posts carry the bunting
    for x in (-5.0, 5.0): p.tube([(x, 7.35, 0), (x, 7.35, 4.4)], .06, 'Paint', (.24, .42, .44), 10); p.lathe((x, 7.35, 0), [(.20, 0), (.18, .10), (.09, .22), (.07, .3)], 'Paint', (.24, .42, .44), 14); p.ball((x, 7.35, 4.56), .20, 'Plain', (1, .97, .88), 16)
    p.lathe((-4.05, 1.55, 0), [(0, 0), (.08, 0), (.105, .24), (.115, .26), (0, .27)], 'Shiny', (.86, .62, .40), 16); p.tube([(-4.05, 1.55, .25), (-4.02, 1.55, .42)], .012, 'Plain', CORAL, 6)  # somebody's milk tea
    for x, y, a in ((4.12, 1.72, .5), (4.28, 1.60, .9)): p.xf.append(place((x, y, 0), a)); puff(p, (0, 0, .03), (.075, .17, .03), 'Rubber', (.28, .56, .82), .6, 12); p.tube([(-.055, .05, .05), (0, .02, .11), (.055, .05, .05)], .02, 'Rubber', WHITE, 6); p.xf.pop()
    still(p)
    f = Mesh('Bunting')
    for a, b_, sag, n in (((-5.0, 7.35, 4.4), (-10.6, 8.0, 4.7), .5, 11), ((5.0, 7.35, 4.4), (10.8, 8.0, 4.7), .5, 11), ((-5.0, 7.35, 4.4), (-2.2, 10.2, 5.4), .5, 11), ((5.0, 7.35, 4.4), (2.2, 10.2, 5.4), .5, 11)):
        a, b_ = Vector(a), Vector(b_); pt = lambda t: a.lerp(b_, t) - Vector((0, 0, sag * 4 * t * (1 - t))); f.tube([pt(t) for t in np.linspace(0, 1, 24)], .010, 'Cloth', WHITE, 5)
        for i in range(n):
            t = (i + .5) / n; q = pt(t); d_ = (b_ - a).normalized() * .15; f.add([q - d_, q + d_, q - Vector((0, 0, .34))], [[0, 2, 1]], [[(0, 1), (.5, 0), (1, 1)]], 'Cloth', (CORAL, YEL, MINT, SKYB, WHITE)[i % 5])
    o = f.build(False); o['flat'] = 1
    k = Mesh('Sky'); R_ = 46; n = 24; v = []
    k.grid((0, 0, -10), (1, 0, 0), (0, 0, 44), n, 6, 'MoveSky', (1, 1, 1), (1, 1), (0, 0), lambda q, a, b_: Vector((R_ * math.sin((a - .5) * 3.6), 4 + R_ * .8 * math.cos((a - .5) * 3.6), q[2]))); o = k.build(False); o['flat'] = 1
    # ---------------- the truck, its open back toward the yard at y = 0
    def move(m, flat=False): o = m.build(False); return o
    # a wing van standing across the yard: the cargo side faces the camera, the wing (with the big logo) folds down at the end. Origin = middle of the cargo sill.
    B = (.98, .95, .86); t = Mesh('Truck_Body'); X2, D2, Z0, Z1 = 2.48, 1.95, .78, 2.75
    t.box((0, D2 / 2, Z0 - .05), (2 * X2 + .06, D2, .10), 'Steel', (.52, .53, .56), .02); t.grid((-X2, .02, Z0 + .003), (2 * X2, 0, 0), (0, D2 - .04, 0), 6, 3, 'Desk', (.98, .90, .76), (3, 1.2))
    t.box((0, D2 - .03, (Z0 + Z1) / 2), (2 * X2, .06, Z1 - Z0), 'Paint', (.96, .93, .86), .01); t.box((0, D2 * .70, Z1 + .03), (2 * X2 + .10, D2 * .62, .10), 'Paint', B, .04)
    for x in np.linspace(-2.1, 2.1, 9): t.box((x, D2 - .08, (Z0 + Z1) / 2), (.10, .04, Z1 - Z0 - .2), 'Paint', (.86, .84, .78), .01)
    for q in S:
        t.box((q * X2, D2 / 2, (Z0 + Z1) / 2), (.08, D2, Z1 - Z0 + .06), 'Paint', B, .02); t.box((q * X2, .01, (Z0 + Z1) / 2), (.13, .08, Z1 - Z0 + .06), 'Shiny', ORANGE, .02)
    t.box((0, -.02, .64), (2 * X2 + .10, .08, .20), 'Shiny', ORANGE, .02)
    for x in (-1.55, 3.35):
        for y in (.10, D2 - .10):
            q = -1 if y < 1 else 1; t.lathe((x, y, .33), [(.13, -.10), (.28, -.12), (.33, -.08), (.33, .08), (.28, .12), (.13, .10)], 'Rubber', INKC, 26, (0, q, 0)); t.lathe((x, y + q * .08, .33), [(.17, 0), (.15, .04), (.05, .06), (0, .06)], 'Steel', STEELC, 18, (0, q, 0))
            t.tube([(x + .43 * math.cos(a), y + q * .08, .34 + .43 * math.sin(a)) for a in np.linspace(.1, PI - .1, 12)], .05, 'Shiny', ORANGE, 6)
    t.box((.9, D2 / 2, .44), (5.6, 1.5, .16), 'Rubber', (.18, .18, .20), .02); t.box((-X2 - .06, D2 / 2, .46), (.12, 1.9, .14), 'Shiny', (.30, .31, .35), .03)
    for y in (.25, D2 - .25): t.box((-X2 - .05, y, .64), (.08, .30, .12), 'Shiny', (.90, .14, .10), .02)
    # the cab, looking to the right
    puff(t, (3.42, D2 / 2, 1.02), (.80, .98, .58), 'Shiny', YEL, .34, 30); puff(t, (3.26, D2 / 2, 1.74), (.64, .92, .58), 'Shiny', cl(YEL, 1.02), .36, 30); t.box((3.90, D2 / 2, 1.80), (.06, 1.56, .62), 'Shiny', (.40, .64, .76), .04, (0, -.16, 0))
    for q in S: t.box((3.30, D2 / 2 + q * .925, 1.80), (.78, .05, .54), 'Shiny', (.40, .64, .76), .04); t.ball((4.18, D2 / 2 + q * .64, .92), (.08, .16, .16), 'Plain', CREAMC, 16); t.box((3.30, D2 / 2 + q * .965, 1.18), (.80, .03, .74), 'Shiny', cl(YEL, .94), .012); t.box((3.02, D2 / 2 + q * .99, 1.36), (.18, .03, .05), 'Steel', STEELC, .01)
    t.tube([(3.80, -.02, 1.52), (3.86, -.20, 1.62)], .02, 'Rubber', INKC, 6); t.box((3.86, -.26, 1.66), (.05, .14, .28), 'Rubber', INKC, .02); t.box((4.20, D2 / 2, .62), (.10, 1.7, .16), 'Shiny', (.30, .31, .35), .04); decal(t, 'right', (4.258, D2 / 2, .64), .42, .21, 'plate'); decal(t, 'front', (3.30, -.012, 1.12), .52, .52, 'goose')
    move(t)
    w = Mesh('Truck_Wing', (0, D2 * .40, Z1 + .05))  # hinged on the roof; modelled closed
    w.box((0, D2 * .20 - .01, Z1 + .05), (2 * X2 + .08, D2 * .42, .07), 'Paint', B, .02); w.box((0, -.035, (Z0 + Z1) / 2 + .03), (2 * X2 - .10, .06, Z1 - Z0 + .02), 'Paint', B, .02); decal(w, 'front', (0, -.069, (Z0 + Z1) / 2 + .03), 4.76, 1.785, 'truck')
    for q in S: w.box((q * 1.6, -.075, Z0 + .10), (.24, .03, .05), 'Steel', STEELC, .01)
    move(w)


if __name__ == '__main__':
    what = sys.argv[sys.argv.index('--') + 1]
    if what == 'things':
        for f in (noodle, cooker, roll, goose_toy, books_, pillow, guitar, phones, mug, desk_lamp, fox_toy, box_fan, amp, suitcase, quilt, dino, longboard, stool, snake, fishbowl, cactus, ball_, kitty, cartons, extras): f()
        finish('Moving')
    else: yard(); finish('Yard')
