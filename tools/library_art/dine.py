# Level 03: the cook, the students and what they eat (Dine.fbx), and the school cafeteria with its four counters (DineHall.fbx).
# blender -b -P dine.py -- cast|hall      writes the fbx into the current folder
# Blender x right, y forward, z up = level (x, z, y). A counter runs along x: the cook stands at the right end (x = 5.2), the guests come in at the left (x = -4.8).
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from dine_map import uv as reg
for n in ('DinePrint', 'DineTile'):
    if n not in MATS: MATS[n] = bpy.data.materials.new('Lib' + n); MI.append(n)
lin = lambda r, g, b: tuple((v / 255) ** 2.2 for v in (r, g, b))
S = (-1, 1); WHITE = (.96, .95, .91); INKC = (.045, .032, .06); REDC = lin(212, 60, 46); ORGC = lin(244, 136, 44); GOLDC = lin(250, 192, 70); GRN = lin(72, 156, 92); TEAL = lin(32, 136, 134); BLUE = lin(60, 126, 206); PINK = lin(250, 156, 158); STEELC = (.70, .72, .75); WOODL = lin(214, 160, 98); WOODM = lin(168, 104, 58); WOODD = lin(104, 60, 38); CREAMC = lin(255, 240, 210); BROTH = lin(196, 120, 56); NOOD = lin(252, 214, 122); NORI = (.022, .055, .042); VIOC = lin(132, 74, 200); VIOL = lin(172, 104, 232)
LANE = (3.9, 1.3, -1.3, -3.9); TOP = .86
cl = lambda c, k: tuple(min(1, v * k) for v in c)
def shade(lo, hi, z0, z1): return lambda v: tuple(a + (b - a) * min(1, max(0, (v[2] - z0) / (z1 - z0))) for a, b in zip(lo, hi))
SIDES = dict(front=((1, 0, 0), (0, 0, 1)), back=((-1, 0, 0), (0, 0, 1)), left=((0, -1, 0), (0, 0, 1)), right=((0, 1, 0), (0, 0, 1)), top=((1, 0, 0), (0, 1, 0)))
def decal(m, side, c, w, h, r, mat='DinePrint', turn=0, n=1, fn=None, col=(1, 1, 1), part=(0, 0, 1, 1)):
    u, v = (Vector(q) for q in SIDES[side]); u0, v0, du, dv = reg(r); u0 += du * part[0]; v0 += dv * part[1]; du *= part[2]; dv *= part[3]
    if turn: a = math.radians(turn); u, v = u * math.cos(a) + v * math.sin(a), v * math.cos(a) - u * math.sin(a)
    m.grid(Vector(c) - u * w / 2 - v * h / 2, u * w, v * h, n, n, mat, col, (du, dv), (u0, v0), fn)
def ring(m, c, r, t, mat, col, axis='z', n=28, k=8, a0=0, a1=2 * PI):
    f = dict(z=lambda a: (c[0] + r * math.cos(a), c[1] + r * math.sin(a), c[2]), y=lambda a: (c[0] + r * math.cos(a), c[1], c[2] + r * math.sin(a)), x=lambda a: (c[0], c[1] + r * math.cos(a), c[2] + r * math.sin(a)))[axis]
    m.tube([f(a0 + (a1 - a0) * i / n) for i in range(n + 1)], t, mat, col, k, a1 - a0 < 6.2)
def tilt(m, pos, R): m.xf.append(lambda p, pos=Vector(pos), R=R: pos + R @ Vector(p))
def soft(m, c, r, mat, col, e=.6, n=24, rot=None): g = lambda v: math.copysign(abs(v) ** e, v); m.ball(c, r, mat, col, n, rot=rot, fn=lambda p: (g(p[0]), g(p[1]), g(p[2])))

# ================================================================ dishes, all about .56 wide and standing on z = 0
def riceball(m, x, y, z, s, yaw=0., lean=0.):
    m.xf.append(place((x, y, z), yaw)); tilt(m, (0, 0, 0), Matrix.Rotation(lean, 3, 'X')); tri = [(s * (.92 * math.cos(t) * (1 - .24 * math.sin(t))), s * (.86 + .82 * math.sin(t) + .14 * abs(math.cos(t)))) for t in np.linspace(0, 2 * PI, 33)[:-1]]
    m.slab(tri, -.36 * s, .0, 'Plain', WHITE, bev=.20 * s); m.xf.append(lambda p: (-p[0], -p[1], p[2])); m.slab([(-a, b) for a, b in tri][::-1], -.36 * s, .0, 'Plain', WHITE, bev=.20 * s); m.xf.pop()
    m.box((0, 0, .30 * s), (.86 * s, .80 * s, .56 * s), 'Plain', NORI, .05 * s); m.xf.pop(); m.xf.pop()
def plate(m, r=.29): m.lathe((0, 0, 0), [(0, .012), (r * .45, .0), (r * .58, .012), (r * .96, .050), (r, .066), (r * .93, .066), (r * .55, .030), (0, .028)], 'Shiny', WHITE, 32); m.lathe((0, 0, .0605), [(r * .84, -.006), (r * .97, .0075)], 'Shiny', GRN, 32)
def bowl(m, r=.28, h=.20, z=0): m.lathe((0, 0, z), [(0, 0), (r * .46, 0), (r * .48, .03), (r * .72, h * .42), (r * .96, h * .84), (r, h), (r * .93, h), (r * .88, h * .84), (r * .62, h * .40), (0, h * .28)], 'Shiny', REDC, 32); m.lathe((0, 0, z), [(r * .985, h * .80), (r * 1.004, h * .93)], 'Shiny', GOLDC, 32)
def cup(m, r=.145, h=.40, fill=True):
    m.lathe((0, 0, 0), [(0, 0), (r * .78, 0), (r * .80, .01), (r, h)], 'Shiny', (lambda v: lin(110, 62, 40) if v[2] < h * .2 else lin(222, 176, 128)) if fill else lin(226, 232, 236), 24)
    m.lathe((0, 0, h), [(r * 1.08, -.012), (r * 1.10, .012), (r * 1.0, .026), (r * .72, .034), (r * .70, .05), (0, .052)], 'Shiny', WHITE, 24)
def dishes():
    m = Mesh('DishRice'); plate(m); riceball(m, -.105, .02, .045, .165, .18, -.12); riceball(m, .115, -.03, .045, .165, -.22, -.12); [m.lathe((.01 + k * .045, -.19 + .012 * k, .05), [(0, 0), (.032, 0), (.034, .014), (0, .02)], 'Shiny', GOLDC, 10) for k in range(3)]; m.ball((-.17, -.17, .07), (.035, .03, .03), 'Shiny', REDC, 10); m.build(False)
    m = Mesh('DishNoodle'); bowl(m); z = .150; m.lathe((0, 0, z), [(0, 0), (.248, 0)], 'Shiny', BROTH, 28); rnd = random.Random(4)
    for k in range(15): a = rnd.uniform(0, 6.28); r = rnd.uniform(.02, .13); c = (r * math.cos(a), r * math.sin(a)); q = rnd.uniform(.05, .10); p0 = rnd.uniform(0, 6.28); m.tube([(c[0] + q * math.cos(p0 + t), c[1] + q * .8 * math.sin(p0 + t), z + .012 + .018 * math.sin(t * 2 + k) + .020 * (k / 15)) for t in np.linspace(0, 4.6, 11)], .0135, 'Plain', cl(NOOD, .88 + .14 * (k % 3) / 2), 6)
    m.lathe((-.12, -.10, z + .035), [(0, 0), (.072, 0), (.076, .02), (.05, .034), (0, .034)], 'Shiny', WHITE, 18, (.15, -.35, 1)); m.ball((-.117, -.112, z + .072), (.036, .036, .018), 'Shiny', ORGC, 12)
    [m.box((.10 + .05 * k, -.115 + .045 * k, z + .045 + .008 * k), (.13, .085, .024), 'Plain', cl(lin(150, 72, 48), .9 + .2 * k), .010, (.12, -.1, .5)) for k in range(2)]; [m.ball((.02 + .055 * math.cos(a), .145 + .04 * math.sin(a), z + .04), (.05, .030, .022), 'Plain', cl(GRN, .8 + .12 * k), 10, rot=(0, .2, a)) for k, a in enumerate((0, 1.2, 2.5, 3.9, 5.1))]
    [m.tube([(.02 + q * .035, .02, z + .05), (.24 + q * .02, .20, z + .26)], [.010, .013], 'Wood', WOODD, 6) for q in S]; m.build(False)
    m = Mesh('DishTea'); m.lathe((0, 0, 0), [(0, .0), (.21, 0), (.225, .012), (.21, .024), (0, .024)], 'Wood', WOODL, 24); m.xf.append(lambda p: (p[0], p[1], p[2] + .022)); cup(m); m.tube([(.02, .0, .40), (.05, -.01, .60)], .024, 'Shiny', BLUE, 9); decal(m, 'front', (0, -.14, .235), .19, .17, 'tea', n=8, fn=lambda q, a, b: (q[0], -math.sqrt(max(0, (.142 - .03 * (1 - q[2] / .4)) ** 2 - q[0] ** 2)) - .004, q[2]))
    [m.ball((.108 * math.sin(a), -.108 * math.cos(a), .028 + .036 * (k % 2)), .021, 'Shiny', INKC, 8) for k, a in enumerate(np.linspace(-1.35, 1.35, 9))]; m.xf.pop(); m.build(False)
    m = Mesh('EmptyRice'); plate(m); [m.ball((.09 * math.cos(a), .09 * math.sin(a), .036), (.016, .011, .009), 'Plain', WHITE, 6) for a in (0, 1.3, 2.9, 4.4)]; m.box((.05, -.06, .035), (.07, .05, .006), 'Plain', NORI, .002, (0, 0, .5)); m.build(False)
    m = Mesh('EmptyNoodle'); bowl(m); m.lathe((0, 0, .075), [(0, 0), (.180, 0)], 'Shiny', cl(BROTH, .8), 24); [m.tube([(-.10 + q * .05, -.24, .205), (.18 + q * .03, .20, .215)], [.010, .013], 'Wood', WOODD, 6) for q in S]; m.build(False)
    m = Mesh('EmptyTea'); m.lathe((0, 0, 0), [(0, .0), (.21, 0), (.225, .012), (.21, .024), (0, .024)], 'Wood', WOODL, 24); m.xf.append(lambda p: (p[0], p[1], p[2] + .022)); cup(m, fill=False); m.tube([(.02, 0, .40), (.05, -.01, .52), (.12, -.02, .55)], .024, 'Shiny', BLUE, 9); [m.ball((.10 * math.sin(a), -.112 * math.cos(a), .028), .021, 'Shiny', INKC, 8) for a in (-.6, .1, .7)]; m.xf.pop(); m.build(False)
    # what lands on the cook's head when the dish was wrong
    m = Mesh('SplatRice'); [m.ball((.30 * math.cos(a) * q, .28 * math.sin(a) * q, .05 + .1 * (1 - q)), (.13, .12, .09), 'Plain', WHITE, 10) for a, q in ((0, 1), (1.1, .9), (2.2, 1), (3.3, .9), (4.2, 1), (5.3, .8), (.5, .2))]; m.box((.1, -.26, .08), (.22, .05, .16), 'Plain', NORI, .02, (.3, 0, .2)); m.build(False)
    m = Mesh('SplatNoodle'); m.xf.append(lambda p: (p[0], p[1] * 1.0, .52 - p[2] * 1.7)); m.lathe((0, 0, 0), [(0, 0), (.13, 0), (.14, .03), (.27, .17), (.30, .24), (.27, .24), (0, .10)], 'Shiny', REDC, 28); m.xf.pop(); rnd = random.Random(2)
    for k in range(18): a = k * PI / 9 + rnd.uniform(-.1, .1); L = rnd.uniform(.25, .62); m.tube([(.30 * math.cos(a), .30 * math.sin(a), .16), (.40 * math.cos(a), .38 * math.sin(a), .10), (.46 * math.cos(a + .1), .42 * math.sin(a + .1), -.08), (.45 * math.cos(a + .05), .42 * math.sin(a + .05), .05 - L)], .030, 'Plain', cl(NOOD, .85 + .2 * rnd.random()), 7)
    m.build(False)
    m = Mesh('SplatTea'); m.lathe((0, 0, .02), [(0, .12), (.30, .08), (.42, -.02), (.40, -.10)], 'Shiny', lin(222, 176, 128), 20); [m.tube([(.38 * math.cos(a), .38 * math.sin(a), 0), (.43 * math.cos(a), .43 * math.sin(a), -.25 - .2 * (k % 3) / 2)], [.07, .045], 'Shiny', lin(222, 176, 128), 8) for k, a in enumerate(np.linspace(0, 5.6, 9))]; [m.ball((.33 * math.cos(a), .33 * math.sin(a), .10), .055, 'Shiny', INKC, 8) for a in np.linspace(.3, 5.9, 8)]; m.xf.append(lambda p: Vector((.05, 0, .1)) + Matrix.Rotation(2.7, 3, 'X') @ Vector((p[0] * 1.7, p[1] * 1.7, p[2] * 1.5 - .55))); cup(m); m.xf.pop(); m.build(False)
    rnd = random.Random(6)
    for k in range(3): m = Mesh(f'Shard{k}'); n = 4 + k; o = [(.12 * rnd.uniform(.6, 1.1) * math.cos(2 * PI * i / n), .12 * rnd.uniform(.6, 1.1) * math.sin(2 * PI * i / n)) for i in range(n)]; m.slab(o, -.014, .014, 'Shiny', (WHITE, REDC, WHITE)[k], bev=.006); m.build(False)

# ================================================================ students. every part stands where it belongs; the game takes them apart at the pivots
EYE = (.128, -.318, 1.06)
def eye_open(m, q, w=.050, h=.070, look=(0, 0), dark=.62): x, y, z = EYE; m.ball((q * x, y, z), (w, .022, h), 'Shiny', WHITE, 16); m.ball((q * x + look[0], y - .014, z - .004 + look[1]), (w * dark, .016, h * dark * 1.1), 'Shiny', INKC, 14); m.ball((q * x + look[0] + .013, y - .030, z + .026 + look[1]), .012, 'Glow', (1, 1, 1), 6)
arc = lambda m, c, w, h, t0, t1, r, col=INKC, n=9: m.tube([(c[0] + w * math.cos(t), c[1], c[2] + h * math.sin(t)) for t in np.linspace(t0, t1, n)], r, 'Plain', col, 6)
def mouth(m, w, h, z=.925, y=-.374, tongue=True, flat=True):
    n = 14; o = [(w * math.cos(t), y, z + h * (math.sin(t) if t > PI or not flat else .12 * math.sin(t))) for t in np.linspace(0, 2 * PI, n, endpoint=False)]; m.add(o, [list(range(n))], [[(0, 0)] * n], 'Plain', (.30, .03, .05))
    if tongue: m.ball((0, y - .004, z - h * .55), (w * .55, .008, h * .36), 'Plain', PINK, 10)
def faces():
    x, y, z = EYE; blush = lambda m, s=1: [m.ball((q * .215, -.286, .975), (.044 * s, .014, .028 * s), 'Plain', PINK, 10, rot=(0, 0, q * .55)) for q in S]
    m = Mesh('FaceCalm', (0, 0, .78)); [eye_open(m, q) for q in S]; arc(m, (0, -.372, .935), .042, .028, PI + .2, 2 * PI - .2, .010); blush(m); m.build(False)
    m = Mesh('FaceHungry', (0, 0, .78)); [eye_open(m, q, .056, .076, (-.004, -.012), .55) for q in S]; [m.box((q * .128, -.335, 1.158), (.105, .02, .024), 'Plain', INKC, .008, (0, -q * .34, 0)) for q in S]; mouth(m, .068, .060, .945, tongue=True); m.ball((.052, -.384, .872), (.016, .010, .042), 'Shiny', lin(170, 220, 245), 8); m.build(False)
    m = Mesh('FaceHappy', (0, 0, .78)); [arc(m, (q * x, y - .010, z - .012), .046, .050, .25, PI - .25, .013) for q in S]; mouth(m, .070, .078, .950); blush(m, 1.25); m.build(False)
    m = Mesh('FaceChew', (0, 0, .78)); [arc(m, (q * x, y - .010, z + .012), .044, .030, PI + .25, 2 * PI - .25, .013) for q in S]; [m.ball((q * .185, -.262, .935), (.105, .085, .088), 'Plain', cl(PINK, 1.0), 14) for q in S]; m.ball((0, -.378, .915), (.030, .012, .018), 'Plain', (.30, .03, .05), 10); m.ball((.055, -.392, .925), (.016, .012, .012), 'Plain', WHITE, 6); m.build(False)
    m = Mesh('FaceShock', (0, 0, .78)); [eye_open(m, q, .066, .088, (0, 0), .36) for q in S]; m.lathe((0, -.368, .905), [(0, 0), (.040, 0), (.044, .012), (0, .012)], 'Plain', (.30, .03, .05), 16, (0, -1, 0)); [m.tube([(q * .20, -.27, 1.22), (q * .24, -.27, 1.30)], .012, 'Plain', INKC, 5) for q in S]; m.build(False)

HOOD = dict(Rabbit=lin(240, 140, 164), Penguin=lin(246, 204, 88), Panda=lin(120, 132, 156), Hamster=lin(76, 186, 182), Frog=lin(232, 112, 92), Dog=lin(124, 188, 124), Cat=lin(96, 152, 220))
FUR = dict(Rabbit=(.95, .93, .92), Penguin=(.085, .095, .16), Panda=(.95, .94, .92), Hamster=lin(238, 200, 140), Frog=lin(128, 198, 108), Dog=lin(234, 214, 178), Cat=lin(240, 160, 74))
def student(n):
    h, f = HOOD[n], FUR[n]; hd = cl(h, .70)
    m = Mesh(n + '_Body'); m.lathe((0, 0, .20), [(0, .0), (.22, .0), (.275, .035), (.285, .10), (.275, .24), (.235, .42), (.175, .545), (.12, .60), (0, .61)], 'Cloth', h, 24); m.lathe((0, 0, .20), [(.272, .012), (.292, .035), (.292, .075), (.280, .10)], 'Cloth', hd, 24)
    soft(m, (0, -.262, .40), (.135, .040, .070), 'Cloth', hd, .7, 14); [m.tube([(q * .055, -.205, .735), (q * .062, -.258, .64), (q * .058, -.285, .55)], .011, 'Cloth', WHITE, 6) for q in S]; m.tube([(.20 * math.cos(a), .02 + .185 * math.sin(a), .755 + .035 * math.sin(a)) for a in np.linspace(0, 2 * PI, 22)], .062, 'Cloth', hd, 10, False)
    if n in ('Dog', 'Cat', 'Hamster', 'Rabbit'): (m.ball((0, .29, .36), .085, 'Cloth', f if n != 'Hamster' else cl(f, 1.1), 12) if n in ('Rabbit', 'Hamster') else m.tube([(0, .24, .34), (.05, .38, .38), (.10, .44, .54), (.04, .46, .64)], [.045, .045, .038, .024], 'Cloth', f, 9))
    # a school bag on the back
    soft(m, (0, .245, .50), (.17, .085, .19), 'Cloth', cl(HOOD[n], .45), .6, 16); m.box((0, .335, .44), (.18, .03, .12), 'Cloth', cl(HOOD[n], .60), .012); m.build(False)
    m = Mesh(n + '_Head', (0, 0, .78)); R = (.355, .325, .315); C = (0, 0, 1.05); m.ball(C, R, 'Plain', f, 28); nose = lambda c=INKC, s=1.: m.ball((0, -.352, .985), (.028 * s, .018, .020 * s), 'Shiny', c, 10)
    if n == 'Rabbit': [(m.ball((q * .145, .02, 1.52), (.075, .05, .24), 'Plain', f, 16, rot=(0, q * .14, 0)), m.ball((q * .150, -.022, 1.53), (.042, .022, .175), 'Plain', PINK, 12, rot=(0, q * .14, 0))) for q in S]; nose(PINK)
    elif n == 'Penguin': [m.ball((q * .115, -.090, 1.03), (.195, .250, .225), 'Plain', WHITE, 18) for q in S]; m.ball((0, -.10, .92), (.20, .235, .14), 'Plain', WHITE, 16); m.lathe((0, -.325, .985), [(.055, 0), (.045, .03), (0, .085)], 'Shiny', ORGC, 10, (0, -1, -.12)); [m.tube([(0, .0, 1.34), (q * .03, .02, 1.42)], .016, 'Plain', f, 6) for q in (-1, 0, 1)]
    elif n == 'Panda': [m.ball((q * .235, .02, 1.315), (.105, .07, .10), 'Plain', INKC, 14) for q in S]; [m.ball((q * .135, -.262, 1.045), (.090, .068, .105), 'Plain', lin(104, 98, 124), 14, rot=(0, q * .4, 0)) for q in S]; m.ball((0, -.27, .945), (.125, .085, .080), 'Plain', cl(f, 1.05), 14); nose()
    elif n == 'Hamster': [(m.ball((q * .225, .02, 1.315), (.090, .05, .085), 'Plain', f, 14), m.ball((q * .222, -.026, 1.312), (.055, .022, .052), 'Plain', PINK, 10)) for q in S]; [m.ball((q * .105, -.215, .945), (.155, .135, .115), 'Plain', WHITE, 16) for q in S]; nose(PINK)
    elif n == 'Frog': [(m.ball((q * .185, -.06, 1.325), (.115, .105, .105), 'Plain', f, 16), m.ball((q * .185, -.105, 1.345), (.078, .070, .072), 'Plain', cl(f, 1.32), 12)) for q in S]; m.ball((0, -.16, .93), (.26, .185, .13), 'Plain', cl(f, 1.28), 16); [m.ball((q * .035, -.350, 1.005), .010, 'Plain', cl(f, .4), 6) for q in S]
    elif n == 'Dog': [m.ball((q * .345, .0, 1.02), (.085, .13, .235), 'Plain', lin(156, 104, 66), 16, rot=(0, -q * .20, 0)) for q in S]; m.ball((0, -.255, .955), (.135, .110, .090), 'Plain', WHITE, 16); m.ball((.15, -.235, 1.10), (.12, .085, .125), 'Plain', lin(186, 134, 88), 14); nose(s=1.25)
    else:
        for q in S: m.lathe((q * .215, .0, 1.24), [(0, 0), (.125, 0), (.075, .11), (0, .215)], 'Plain', f, 12, (q * .28, 0, 1)); m.lathe((q * .218, -.045, 1.26), [(0, 0), (.070, 0), (.040, .075), (0, .135)], 'Plain', PINK, 10, (q * .28, -.10, 1))
        [m.tube([(x, -.30 + abs(x) * .4 + .02, 1.285), (x * .7, -.325 + .02, 1.205)], .016, 'Plain', cl(f, .52), 6) for x in (-.07, 0, .07)]; m.ball((0, -.255, .955), (.12, .095, .075), 'Plain', WHITE, 14); nose(PINK); [m.tube([(q * .12, -.32, .96 + .02 * k), (q * .27, -.31, .965 + .05 * k)], .006, 'Plain', INKC, 4) for q in S for k in (-1, 1)]
    m.build(False)
    m = Mesh(n + '_Arm', (.22, -.01, .68)); m.tube([(.20, 0, .69), (.285, -.02, .60), (.315, -.05, .50)], [.075, .082, .075], 'Cloth', h, 12); m.lathe((.315, -.05, .505), [(.075, 0), (.084, .02), (.075, .05)], 'Cloth', hd, 12, (-.2, .2, 1)); m.ball((.325, -.062, .445), .070, 'Plain', f if n not in ('Panda',) else INKC, 12); m.build(False)
    m = Mesh(n + '_Leg', (.115, 0, .27)); m.tube([(.115, 0, .29), (.115, 0, .10)], [.090, .078], 'Cloth', lin(66, 82, 124), 10); soft(m, (.115, -.040, .062), (.092, .135, .062), 'Shiny', WHITE, .75, 14); m.box((.115, -.04, .018), (.17, .25, .036), 'Rubber', hd, .012); m.build(False)

def goat():
    """the professor who always walks past at the wrong moment"""
    br = lin(150, 108, 74); f = (.93, .92, .90); m = Mesh('Goat_Body'); m.lathe((0, 0, .12), [(0, 0), (.24, 0), (.30, .06), (.32, .30), (.29, .60), (.20, .82), (0, .88)], 'Cloth', br, 24); m.slab([(-.10, .95), (.10, .95), (.0, .62)], -.315, -.24, 'Plain', WHITE, bev=.01); m.slab([(-.03, .94), (.03, .94), (.045, .72), (0, .66), (-.045, .72)], -.335, -.30, 'Plain', REDC, bev=.006); [m.ball((.02, -.325 + .01 * k, .52 - .13 * k), .020, 'Brass', GOLDC, 8) for k in range(2)]
    [m.tube([(q * .27, 0, .84), (q * .40, -.10, .72), (q * .36, -.26, .66)], [.08, .08, .07], 'Cloth', br, 12) for q in S]; [m.ball((q * .35, -.30, .66), .07, 'Cloth', f, 12) for q in S]; m.build(False)
    m = Mesh('Goat_Head', (0, 0, .95)); m.ball((0, 0, 1.24), (.27, .26, .29), 'Plain', f, 24); m.ball((0, -.20, 1.13), (.16, .15, .13), 'Plain', cl(f, 1.03), 18); [m.tube([(q * .11, .0, 1.46), (q * .17, .03, 1.62), (q * .27, .10, 1.70), (q * .33, .13, 1.64)], [.045, .04, .03, .014], 'Plain', lin(200, 170, 120), 9) for q in S]; [m.ball((q * .32, .02, 1.30), (.13, .04, .055), 'Plain', f, 12, rot=(0, q * .3, 0)) for q in S]; m.lathe((0, -.20, 1.03), [(.075, 0), (.055, -.10), (0, -.20)], 'Plain', f, 12)
    [ring(m, (q * .105, -.262, 1.27), .080, .012, 'Plain', INKC, 'y', 18, 6) for q in S]; m.tube([(-.03, -.27, 1.28), (.03, -.27, 1.28)], .010, 'Plain', INKC, 5); [m.ball((q * .105, -.245, 1.27), (.058, .025, .062), 'Shiny', WHITE, 14) for q in S]; [m.ball((q * .098, -.266, 1.265), .024, 'Shiny', INKC, 10) for q in S]; [m.box((q * .105, -.28, 1.385), (.11, .02, .03), 'Plain', cl(f, .6), .008, (0, q * .35, 0)) for q in S]; m.lathe((0, -.345, 1.10), [(0, 0), (.030, 0), (.032, .01), (0, .012)], 'Plain', (.30, .03, .05), 12, (0, -1, 0)); m.build(False)

def ghost():
    """the hungry senior: wide, purple, headband on, bowl and chopsticks out. fed once he is still purple, fed twice he turns the colour of warm milk"""
    n, k = 40, 11; prof = [(.52, 0), (.60, .10), (.64, .35), (.66, .70), (.62, 1.05), (.55, 1.40), (.45, 1.70), (.32, 1.90), (.17, 2.0), (0, 2.03)]
    for nm, lo, hi in (('Ghost_Body', cl(VIOC, .55), VIOL), ('GhostFed', lin(246, 186, 120), lin(255, 244, 224))):
        m = Mesh(nm); P = [];
        for j, (r, z) in enumerate(prof):
            for i in range(n): a = 2 * PI * i / n; w = 1 + (.10 * math.sin(a * 7) if j == 0 else .04 * math.sin(a * 7) if j == 1 else 0); P.append((r * w * math.cos(a) * 1.08, r * w * math.sin(a) * .80, z + (.10 * max(0, math.sin(a * 7)) if j == 0 else 0)))
        F_ = [[j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i] for j in range(len(prof) - 2) for i in range(n)]; t = (len(prof) - 2) * n; F_ += [[t + i, t + (i + 1) % n, t + n] for i in range(n)]
        m.add(P[:t + n + 1], F_, [[(0, 0)] * len(q) for q in F_], 'Plain', shade(lo, hi, .1, 1.9)); m.ball((0, .02, 2.06), (.07, .07, .10), 'Plain', hi, 12); m.ball((.05, .03, 2.17), (.05, .05, .06), 'Plain', hi, 10)
        ring(m, (0, 0, 0), .1, .01, 'Plain', hi, 'z', 6, 4); band = [(.505 * math.cos(a) * 1.08, .505 * math.sin(a) * .80, 1.60) for a in np.linspace(0, 2 * PI, 32)]; m.tube(band, .055, 'Cloth', WHITE, 8, False); decal(m, 'front', (0, -.45, 1.60), .30, .23, 'hungry' if nm == 'Ghost_Body' else 'check'); [m.tube([(.42, .24, 1.60), (.58, .32, 1.55 + .1 * q), (.72, .36, 1.42 + .16 * q)], [.04, .045, .02], 'Cloth', WHITE, 7) for q in S]
        soft(m, (0, -.40, .62), (.30, .16, .24), 'Plain', cl(hi, 1.06), .85, 20); m.build(False)
    m = Mesh('Ghost_Arm', (.60, 0, 1.12)); m.tube([(.56, 0, 1.14), (.78, -.10, 1.02), (.84, -.30, 1.0)], [.13, .12, .10], 'Plain', cl(VIOL, .92), 12); m.ball((.85, -.36, 1.0), .125, 'Plain', VIOL, 14); m.build(False)
    m = Mesh('GhostArmFed', (.60, 0, 1.12)); m.tube([(.56, 0, 1.14), (.78, -.10, 1.02), (.84, -.30, 1.0)], [.13, .12, .10], 'Plain', lin(255, 238, 212), 12); m.ball((.85, -.36, 1.0), .125, 'Plain', lin(255, 244, 224), 14); m.build(False)
    m = Mesh('Ghost_Sticks', (.60, 0, 1.12)); [m.tube([(.86 + q * .025, -.38, .92), (.80 + q * .06, -.52, 1.42)], [.016, .020], 'Wood', WOODL, 7) for q in S]; m.build(False)
    e = lambda m, q, w, h, d: (m.ball((q * .19, -.440, 1.32), (w, .05, h), 'Shiny', WHITE, 18), m.ball((q * .175, -.482, 1.30), (w * d, .025, h * d), 'Shiny', INKC, 14), m.ball((q * .175 + .025, -.505, 1.345), .018, 'Glow', (1, 1, 1), 8))
    m = Mesh('GhostHungry'); [e(m, q, .105, .135, .48) for q in S]; [m.box((q * .19, -.47, 1.495), (.20, .03, .045), 'Plain', INKC, .014, (0, -q * .45, 0)) for q in S]; o = [(.20 * math.cos(t), -.520, 1.03 + .15 * math.sin(t)) for t in np.linspace(0, 2 * PI, 20, endpoint=False)]; m.add(o, [list(range(20))], [[(0, 0)] * 20], 'Plain', (.18, .015, .06)); m.ball((0, -.522, .945), (.115, .014, .055), 'Plain', PINK, 14); [m.box((q * .07, -.530, 1.145), (.055, .02, .06), 'Plain', WHITE, .012) for q in S]; m.ball((.15, -.535, .86), (.026, .018, .095), 'Shiny', lin(170, 220, 245), 10); m.build(False)
    m = Mesh('GhostChew'); [m.tube([(q * .19 + .085 * math.cos(t), -.475, 1.33 + .05 * math.sin(t)) for t in np.linspace(PI + .2, 2 * PI - .2, 9)], .020, 'Plain', INKC, 7) for q in S]; [m.ball((q * .30, -.36, 1.08), (.17, .14, .14), 'Plain', PINK, 16) for q in S]; m.ball((0, -.525, 1.05), (.055, .02, .032), 'Plain', (.18, .015, .06), 12); m.build(False)
    m = Mesh('GhostHappy'); [m.tube([(q * .19 + .085 * math.cos(t), -.475, 1.29 + .09 * math.sin(t)) for t in np.linspace(.2, PI - .2, 9)], .022, 'Plain', INKC, 7) for q in S]; o = [(.15 * math.cos(t), -.522, 1.10 + .15 * math.sin(t) * (1 if t > PI else .1)) for t in np.linspace(0, 2 * PI, 20, endpoint=False)]; m.add(o, [list(range(20))], [[(0, 0)] * 20], 'Plain', (.18, .015, .06)); m.ball((0, -.526, 1.005), (.08, .012, .035), 'Plain', PINK, 12); [m.ball((q * .33, -.41, 1.14), (.085, .04, .05), 'Plain', PINK, 12) for q in S]; m.build(False)

def cook():
    """the rice ball from the front door, taken apart so that it can throw plates. same numbers as gate.py allies()"""
    def tri(bite=False):
        o = [(1.02 * math.cos(t) * (1 - .24 * math.sin(t)), 1.12 + .92 * math.sin(t) + .16 * abs(math.cos(t))) for t in np.linspace(0, 2 * PI, 81)[:-1]]
        if bite:
            q = []
            for x, z in o:
                for cx, cz, r in ((-.86, 1.62, .27), (-.62, 1.92, .25), (-1.02, 1.30, .22)):
                    d = math.hypot(x - cx, z - cz)
                    if d < r: k = r / max(d, .01); x, z = cx + (x - cx) * k, cz + (z - cz) * k; (x, z) = (cx + abs(x - cx) * .9 + 0, z) if x < cx else (x, z)
                q.append((x, z))
            o = q
        return o
    for nm, bite in (('Cook_Body', False), ('CookBit', True)):
        m = Mesh(nm); m.slab(tri(bite), -.34, 0, 'Plain', (.98, .97, .93), bev=.14); m.xf.append(lambda p: (-p[0], -p[1], p[2])); m.slab([(-a, b) for a, b in tri(bite)][::-1], -.34, 0, 'Plain', (.98, .97, .93), bev=.14); m.xf.pop(); m.box((0, -.02, .46), (.92, .74, .56), 'Plain', (.07, .12, .10), .04); [m.ball((q * .52, -.33, 1.10), (.12, .04, .08), 'Plain', (.98, .55, .50), 10) for q in S]; m.build(False)
    m = Mesh('Cook_Hat', (0, 0, 1.98)); m.lathe((0, 0, 1.98), [(0, 0), (.40, 0), (.42, .30), (0, .32)], 'Plain', cl(WHITE, .94), 20); [m.ball((math.cos(a) * .26, math.sin(a) * .26, 2.46), .30, 'Plain', WHITE, 14) for a in np.linspace(0, 5.2, 5)]; m.build(False)
    m = Mesh('Cook_ArmR', (.86, 0, 1.0)); m.tube([(.80, 0, .98), (1.22, -.12, 1.30)], [.13, .15], 'Plain', (.98, .97, .93), 12); m.ball((1.24, -.13, 1.34), .16, 'Plain', (.98, .97, .93), 14); m.tube([(1.22, -.12, 1.2), (1.34, -.2, 2.1)], .035, 'Wood', WOODD, 6); m.ball((1.36, -.2, 2.18), (.14, .06, .20), 'Wood', WOODD, 10); m.build(False)
    m = Mesh('Cook_ArmL', (-.86, 0, 1.0)); m.tube([(-.80, 0, .98), (-1.22, -.12, 1.30)], [.13, .15], 'Plain', (.98, .97, .93), 12); m.ball((-1.24, -.13, 1.34), .16, 'Plain', (.98, .97, .93), 14); m.build(False)
    m = Mesh('Cook_Foot', (.34, 0, .24)); m.tube([(.34, 0, .30), (.34, 0, .10)], .10, 'Plain', INKC, 8); soft(m, (.34, -.08, .08), (.17, .24, .09), 'Shiny', REDC, .75, 14); m.build(False)
    E = lambda m, p, s=1., d=1.: (m.ball(p, (.13 * s, .05 * s, .18 * s), 'Shiny', INKC, 14), m.ball((p[0] + .04 * s, p[1] - .05 * s, p[2] + .06 * s), (.045 * s, .02 * s, .055 * s), 'Glow', (1, 1, 1), 8))
    smile = lambda m, z, w, c=INKC: m.tube([(w * t, -.38, z + w * .5 * t * t) for t in np.linspace(-1, 1, 9)], .035, 'Plain', c, 6)
    m = Mesh('CookCalm'); [E(m, (q * .28, -.36, 1.30)) for q in S]; smile(m, 1.02, .16); m.build(False)
    o = lambda m, w, h, z: m.add([(w * math.cos(t), -.375, z + h * (math.sin(t) if t > PI else .1 * math.sin(t))) for t in np.linspace(0, 2 * PI, 18, endpoint=False)], [list(range(18))], [[(0, 0)] * 18], 'Plain', (.30, .03, .05))
    m = Mesh('CookHappy'); [m.tube([(q * .28 + .11 * math.cos(t), -.37, 1.26 + .13 * math.sin(t)) for t in np.linspace(.2, PI - .2, 9)], .038, 'Plain', INKC, 7) for q in S]; o(m, .17, .19, 1.09); m.ball((0, -.385, .96), (.09, .012, .045), 'Plain', PINK, 12); m.build(False)
    m = Mesh('CookOops'); [(m.ball((q * .28, -.35, 1.32), (.17, .06, .21), 'Shiny', WHITE, 16), m.ball((q * .28, -.405, 1.32), (.055, .02, .07), 'Shiny', INKC, 12)) for q in S]; m.lathe((0, -.36, 1.0), [(0, 0), (.10, 0), (.11, .02), (0, .02)], 'Plain', (.30, .03, .05), 18, (0, -1, 0)); [m.ball((q * .56, -.36, 1.62), (.05, .02, .085), 'Shiny', lin(150, 210, 245), 10) for q in S]; m.build(False)
    m = Mesh('CookDizzy'); [m.tube([(q * .28 + (.03 + .014 * t) * math.cos(t * 1.0), -.385, 1.30 + (.03 + .014 * t) * math.sin(t)) for t in np.linspace(0, 9.5, 26)], .024, 'Plain', INKC, 6) for q in S]; m.tube([(x, -.38, .98 + .035 * math.sin(x * 32)) for x in np.linspace(-.18, .18, 16)], .032, 'Plain', INKC, 6); m.build(False)
    m = Mesh('CookGrit'); [E(m, (q * .28, -.36, 1.28), .92) for q in S]; [m.box((q * .28, -.40, 1.50), (.26, .04, .06), 'Plain', INKC, .02, (0, -q * .34, 0)) for q in S]; o(m, .13, .11, 1.05); m.box((0, -.385, 1.035), (.20, .012, .035), 'Plain', WHITE, .004); m.build(False)
    m = Mesh('Bell'); m.lathe((0, 0, 0), [(0, 0), (.30, 0), (.31, .03), (.26, .06), (0, .06)], 'Wood', WOODD, 28); m.lathe((0, 0, .06), [(.25, 0), (.255, .03), (.22, .14), (.13, .21), (0, .23)], 'Brass', GOLDC, 32); m.lathe((0, 0, .28), [(0, 0), (.03, 0), (.03, .05), (.05, .07), (.045, .09), (0, .10)], 'Brass', cl(GOLDC, 1.1), 14); m.build(False)

def cover():
    """a counter that is not open yet: red checked cloth and a board"""
    m = Mesh('Cover'); w, d = 9.6, 1.34; x0 = -4.65; u0, v0, du, dv = reg('check'); L = 24; pr = [(-d / 2 - .02, .34), (-d / 2 - .03, .60), (-d / 2, TOP + .02), (-d / 2 + .06, TOP + .055), (d / 2 - .06, TOP + .055), (d / 2, TOP + .02), (d / 2 + .03, .60), (d / 2 + .02, .34)]; run = [0, .26, .54, .60, 1.82, 1.88, 2.16, 2.42]
    for i in range(L):
        for j in range(len(pr) - 1):
            P = []; T = []
            for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)): f = (1 - min(1, abs(pr[b][1] - .34) / .5)) * .045 * math.sin(a * 2.4 + (0 if b < 4 else 2)); P.append((x0 + w * a / L, pr[b][0] + (f if b < 4 else -f), pr[b][1] + (.02 * math.sin(a * 1.7) if b in (0, 7) else 0))); T.append((u0 + du * .25 * ((a - i) + 2 * (i % 2)), v0 + dv * (.02 + .625 * run[b] / .4 * .4 / 1.0 * .62)))
            m.add(P, [[0, 1, 2, 3]], [T], 'DinePrint', (1, 1, 1))
    for x in (-1.6,): m.xf.append(place((x, -.30, TOP + .05), .0)); tilt(m, (0, 0, 0), Matrix.Rotation(-.55, 3, 'X')); m.box((0, 0, .36), (1.34, .05, .76), 'Wood', WOODM, .02); decal(m, 'front', (0, -.030, .36), 1.24, .69, 'closed'); m.xf.pop(); [m.box((q * .5, .26, .22), (.05, .05, .5), 'Wood', WOODD, .01, (.35, 0, 0)) for q in S]; m.xf.pop()
    m.build(False)['flat'] = 1

# ================================================================ the cafeteria
def still(m, flat=False): o = m.build(not flat); (o.__setitem__('flat', 1) if flat else None); return o
def arrow3(m, x, y, z, way, col):
    for k in range(3): X = x + way * k * .16; m.add([(X, y - .13, z), (X + way * .11, y, z), (X, y + .13, z), (X - way * .06, y + .13, z), (X + way * .05, y, z), (X - way * .06, y - .13, z)], [[0, 1, 4, 5], [1, 2, 3, 4]] if way > 0 else [[5, 4, 1, 0], [4, 3, 2, 1]], [[(0, 0)] * 4] * 2, 'Plain', cl(col, 1.0 - .12 * k))
def table(m, x, y, yaw=0., food=0):
    m.xf.append(place((x, y, 0), yaw)); m.top((0, 0, 0), 1.0, .58, .70, .07, (CREAMC, lin(250, 206, 130), lin(170, 214, 206))[food % 3], 'Plain'); m.tube([(-1.0, 0, .70), (1.0, 0, .70)], .02, 'Steel', STEELC, 6); [m.tube([(q * .62, 0, .70), (q * .62, 0, .06)], .045, 'Steel', STEELC, 8) for q in S]; [m.box((q * .62, 0, .04), (.09, .9, .06), 'Steel', STEELC, .02) for q in S]
    for q in S:
        for r in S: m.lathe((q * .55, r * .95, 0), [(0, .40), (.20, .40), (.215, .44), (.19, .47), (0, .47)], 'Shiny', (ORGC, REDC, GRN)[(food + (q > 0)) % 3], 16); [m.tube([(q * .55 + .13 * math.cos(a), r * .95 + .13 * math.sin(a), .42), (q * .55 + .18 * math.cos(a), r * .95 + .18 * math.sin(a), 0)], .016, 'Steel', STEELC, 5) for a in (.8, 2.4, 3.9, 5.5)]
    m.box((-.42, -.22, .785), (.46, .34, .03), 'Shiny', lin(226, 120, 80), .02); m.lathe((-.50, -.22, .80), [(0, 0), (.09, 0), (.13, .08), (.11, .08), (0, .03)], 'Shiny', WHITE, 14); m.lathe((-.30, -.26, .80), [(0, 0), (.06, 0), (.07, .13), (.06, .13), (0, .02)], 'Shiny', lin(222, 176, 128), 12)
    m.lathe((.10, .05, .77), [(0, 0), (.055, 0), (.055, .18), (.025, .22), (.025, .26), (0, .27)], 'Shiny', (REDC, lin(70, 40, 30))[food % 2], 12); m.box((.42, .20, .83), (.22, .16, .12), 'Paper', lin(130, 190, 220), .02); m.box((.42, .20, .90), (.10, .05, .05), 'Paper', WHITE, .01); m.xf.pop()
def window(m, x, y, z, w, h):
    m.box((x, y, z), (w + .3, .16, h + .3), 'Wood', CREAMC, .04); m.box((x, y - .07, z), (w, .06, h), 'Glow', lin(176, 226, 244), .01)
    m.box((x, y - .105, z - h * .30), (w, .02, h * .38), 'Plain', lin(150, 200, 130), .005); [m.ball((x + w * (k - 1.5) * .27, y - .11, z - h * (.10 - .04 * (k % 2))), (w * .17, .02, h * .15), 'Plain', cl(lin(96, 168, 98), .85 + .1 * k), 12) for k in range(4)]
    m.box((x, y - .13, z), (.07, .08, h), 'Wood', CREAMC, .02); m.box((x, y - .13, z + h * .1), (w, .08, .07), 'Wood', CREAMC, .02); m.box((x, y - .16, z - h / 2 - .14), (w + .5, .32, .09), 'Wood', WOODL, .02)
def hall():
    f = Mesh('Floor'); f.grid((-17, -12, 0), (30, 0, 0), (0, 22, 0), 30, 22, 'Terrazzo', (1.0, .95, .88), (30, 22)); f.grid((5.35, -7, .012), (2.0, 0, 0), (0, 15, 0), 2, 15, 'Rubber', lin(150, 74, 54), (1.2, 9))
    for k, y in enumerate(LANE): decal(f, 'top', (-5.15, y + .98, .014), .62, .62, 'queue'); f.grid((-5.0, y + .70, .010), (10.2, 0, 0), (0, .035, 0), 8, 1, 'Plain', GOLDC); [f.grid((-3.4 + 2.2 * j, y + .80, .010), (.36, 0, 0), (0, .36, 0), 1, 1, 'Plain', lin(232, 196, 140)) for j in range(4)]
    still(f)
    b = Mesh('Bars')                                                                                                                      # four counters: guests stand behind them, dishes go out on the far track, empties come home on the near one
    for k, y in enumerate(LANE):
        c = (ORGC, GRN, BLUE, VIOC)[k]; b.xf.append(place((0, y, 0), 0)); x0, x1 = -4.95, 5.25; w = x1 - x0; mid = (x0 + x1) / 2
        b.box((mid, .02, .40), (w - .12, 1.0, .72), 'Wood', WOODM, .03); b.box((mid, .0, .05), (w - .04, 1.06, .10), 'Plain', cl(c, .45), .02); [b.box((x0 + .1 + (w - .2) * j / 8, -.50, .42), (.09, .06, .62), 'Wood', WOODD, .02) for j in range(9)]
        for j in range(8): X = x0 + .1 + (w - .2) * (j + .5) / 8; b.box((X, -.49, .41), (1.10, .04, .56), 'Plain', cl(c, .92 if j % 2 else 1.0), .02); b.box((X, -.515, .41), (.90, .03, .38), 'Plain', cl(c, 1.18), .015)
        n = 17
        for j in range(n): X0 = x0 + w * j / n; b.box((X0 + w / n / 2, 0, TOP - .055), (w / n + .003, 1.22, .11), 'Wood', cl(WOODL, .94 + .09 * ((j * 7) % 5) / 4), .012)
        b.tube([(x0, -.60, TOP - .05), (x1, -.60, TOP - .05)], .045, 'Brass', GOLD, 10); b.tube([(x0, .60, TOP - .05), (x1, .60, TOP - .05)], .045, 'Brass', GOLD, 10); b.lathe((x1 - .02, 0, TOP - .11), [(0, 0), (.0, 0)] and [(.58, 0), (.61, .02), (.61, .10), (.59, .115), (.55, .105), (0, .105)], 'Steel', cl(STEELC, 1.15), 32)
        # inlaid tracks, a little sunk so the plates look like they run in them
        for s_, r, q, lay, mt in ((.285, 'out', ORGC, lin(236, 196, 138), 'Wood'), (-.285, 'back', TEAL, lin(84, 128, 132), 'Shiny')):
            b.box((mid + .1, s_, TOP + .001), (w - .1, .50, .010), 'Shiny', cl(q, .80), .003)
            for j in range(12): b.box((x0 + .15 + (w - .16) * (j + .5) / 12, s_, TOP + .004), ((w - .16) / 12 - .012, .43, .010), mt, cl(lay, .95 + .08 * ((j * 5) % 3) / 2), .003)
            [arrow3(b, x0 + 1.05 + j * 1.75, s_, TOP + .0125, -1 if r == 'out' else 1, q) for j in range(6)]
        for s_ in (.565, 0, -.565): b.tube([(x0 + .02, s_, TOP + .008), (x1 + .1, s_, TOP + .008)], .020, 'Brass', GOLD, 8)
        b.xf.append(place((-3.9, -.56, .43), 0)); b.box((0, 0, 0), (1.16, .05, .46), 'Wood', WOODD, .02); decal(b, 'front', (0, -.030, 0), 1.08, .41, f'num{k}'); b.xf.pop(); [decal(b, 'front', (x, -.534, .41), 1.72, .37, f'front{k}') for x in (-.95, 3.1)]
        b.xf.pop()
    still(b)
    g = Mesh('Gates')                                                                                                                     # the wall the guests come out of, one doorway for each counter
    X = -5.75
    for y0, y1 in ((-5.9, LANE[3] + .45), (LANE[3] + 1.55, LANE[2] + .45), (LANE[2] + 1.55, LANE[1] + .45), (LANE[1] + 1.55, LANE[0] + .45), (LANE[0] + 1.55, 6.9)):
        w = y1 - y0; m_ = (y0 + y1) / 2; g.box((X, m_, 1.15), (.22, w, 2.3), 'DineTile', (1, 1, 1), .03, den=.5); g.box((X, m_, .35), (.27, w + .01, .70), 'Paint', ORGC, .02); [g.box((X, q, 1.12), (.30, .12, 2.24), 'Wood', WOODD, .02) for q in (y0, y1) if -5.5 < q < 6.5]
    g.box((X, .5, 2.42), (.30, 12.9, .34), 'Wood', WOODM, .03); [g.box((X + .17, y + 1.0, 2.46), (.05, 1.2, .46), 'Wood', WOODD, .015) for y in LANE]
    for k, y in enumerate(LANE): decal(g, 'right', (X + .20, y + 1.0, 2.46), 1.12, .40, f'num{k}')
    still(g)
    for k, y in enumerate(LANE):
        m = Mesh(f'Noren{k}', (X + .05, y + 1.0, 2.24)); u0, v0, du, dv = reg(f'noren{k}')
        for j in range(3): m.grid((X + .06 + .012 * j, y + .47 + j * .353, 1.42), (0, .345, 0), (0, 0, .82), 4, 6, 'DinePrint', (1, 1, 1), (du / 3, dv), (u0 + du * j / 3, v0), lambda p, a, h: (p[0] + .035 * math.sin(a * 5) * (1 - h), p[1], p[2]))
        m.tube([(X + .06, y + .42, 2.24), (X + .06, y + 1.58, 2.24)], .025, 'Wood', WOODL, 6); m.build(False)['flat'] = 1
    # ---------------- the kitchen side on the right: everything the cook reaches for
    k_ = Mesh('Kitchen'); X = 8.05
    k_.box((X, .4, .44), (1.1, 11.6, .88), 'Steel', cl(STEELC, .92), .04); k_.box((X, .4, .91), (1.24, 11.8, .07), 'Steel', cl(STEELC, 1.12), .02); [k_.box((X - .56, -4.6 + 1.25 * j, .45), (.03, 1.12, .62), 'Steel', cl(STEELC, .80 + .08 * (j % 2)), .012) for j in range(9)]; [k_.tube([(X - .60, -4.9 + 1.25 * j, .66), (X - .60, -4.3 + 1.25 * j, .66)], .02, 'Steel', cl(STEELC, .5), 6) for j in range(9)]
    z = .945                                                                                                                              # rice: the green cooker every family has, and a tray of rice balls
    k_.lathe((X, 4.7, z), [(0, 0), (.50, 0), (.52, .04), (.54, .50), (.56, .52), (.56, .56), (.40, .66), (0, .70)], 'Shiny', lin(74, 150, 104), 30); k_.lathe((X, 4.7, z + .69), [(0, 0), (.06, 0), (.05, .06), (.08, .08), (.06, .12), (0, .12)], 'Shiny', INKC, 14); decal(k_, 'left', (X - .555, 4.7, z + .22), .50, .29, 'cooker'); [k_.box((X, 4.7 + q * .60, z + .42), (.18, .10, .06), 'Plain', INKC, .02) for q in S]
    k_.box((X, 3.35, z + .03), (.86, 1.2, .05), 'Steel', cl(STEELC, 1.2), .015); [riceball(k_, X - .26 + .26 * i, 2.95 + .27 * j, z + .055, .15, PI / 2 * -1 + .1 * ((i + j) % 3 - 1), -.1) for i in range(3) for j in range(4)]
    for j, y in enumerate((1.75, .35)):                                                                                                   # noodles: two big pots
        k_.box((X, y, z + .05), (.95, 1.15, .10), 'Plain', (.10, .10, .12), .02); k_.lathe((X, y, z + .10), [(0, 0), (.44, 0), (.46, .02), (.46, .50), (.49, .52), (.45, .54), (.43, .50), (.43, .40), (0, .40)], 'Steel', cl(STEELC, 1.15), 28); k_.lathe((X, y, z + .52), [(0, 0), (.435, 0)], 'Shiny', (BROTH, lin(238, 200, 140))[j], 24); [k_.tube([(X, y + q * .46, z + .40), (X, y + q * .58, z + .43), (X, y + q * .46, z + .48)], .025, 'Steel', INKC, 6) for q in S]
        rnd = random.Random(j)
        for q in range(12): a = rnd.uniform(0, 6.28); r = rnd.uniform(0, .28); k_.tube([(X + r * math.cos(a) + .08 * math.cos(t), y + r * math.sin(a) + .07 * math.sin(t), z + .53 + .01 * math.sin(3 * t)) for t in np.linspace(a, a + 4, 8)], .014, 'Plain', NOOD, 5)
        k_.tube([(X + .1, y + .15, z + .52), (X - .25, y + .55, z + 1.0)], .022, 'Steel', STEELC, 6)
    k_.box((X + .02, -1.25, z + .50), (.80, 1.0, 1.0), 'Shiny', lin(240, 236, 226), .08); decal(k_, 'left', (X - .392, -1.25, z + .62), .82, .55, 'machine'); k_.lathe((X, -1.25, z + 1.0), [(0, 0), (.32, 0), (.30, .42), (.33, .46), (0, .50)], 'Shiny', lin(214, 160, 110), 24); k_.box((X - .30, -1.25, z + .06), (.36, .5, .10), 'Steel', STEELC, .02)      # tea: the shaking machine and rows of cups
    for i in range(3):
        for j in range(5): k_.xf.append(lambda p, i=i, j=j: (X - .28 + .28 * i + p[0] * .72, -2.25 - .30 * j + p[1] * .72, z + p[2] * .72)); cup(k_); k_.tube([(.02, 0, .40), (.05, 0, .56)], .022, 'Shiny', (BLUE, PINK, GRN)[(i + j) % 3], 7); k_.xf.pop()
    k_.lathe((X, -4.3, z), [(0, 0), (.34, 0), (.38, .34), (.36, .36), (.32, .30), (0, .28)], 'Shiny', INKC, 24); [k_.ball((X + .25 * math.cos(a) * q, -4.3 + .25 * math.sin(a) * q, z + .31), .055, 'Shiny', (.05, .025, .02), 8) for q, a in ((r_, a_) for r_ in (.2, .6, 1) for a_ in np.linspace(0, 5.6, 7))]
    # the wall behind the kitchen with a hood, shelves of bowls and hanging ladles
    k_.box((9.05, .4, 1.9), (.25, 13.4, 3.8), 'DineTile', (1, 1, 1), .03, den=.5); k_.box((8.62, 1.05, 2.85), (.9, 3.0, .55), 'Steel', cl(STEELC, 1.05), .06); k_.box((8.62, 1.05, 3.3), (.6, 1.6, .6), 'Steel', cl(STEELC, .95), .05)
    for y in (4.4, -2.6):
        for h in (1.85, 2.45):
            k_.box((8.78, y, h), (.46, 2.6, .05), 'Wood', WOODL, .015); rnd = random.Random(int(y * 7 + h * 10))
            for j in range(8):
                yy = y - 1.12 + j * .32; t = rnd.randrange(3)
                if t == 0: [k_.xf.append(lambda p, q=q, yy=yy, h=h: (8.76 + p[0] * .52, yy + p[1] * .52, h + .03 + q * .045 + p[2] * .52)) or bowl(k_) or k_.xf.pop() for q in range(4)]
                elif t == 1: [k_.xf.append(lambda p, q=q, yy=yy, h=h: (8.76 + p[0] * .5, yy + p[1] * .5, h + .03 + q * .022 + p[2] * .5)) or plate(k_) or k_.xf.pop() for q in range(6)]
                else: k_.lathe((8.76, yy, h + .025), [(0, 0), (.11, 0), (.11, .26), (.06, .31), (.06, .36), (0, .37)], 'Shiny', (REDC, lin(70, 40, 30), GRN)[rnd.randrange(3)], 14); decal(k_, 'left', (8.645, yy, h + .15), .13, .13, ('sauce', 'chili')[rnd.randrange(2)])
    still(k_)
    # ---------------- the back wall
    w = Mesh('Back'); Y = 7.05
    w.box((-2, Y + .15, 2.3), (30, .3, 4.6), 'Plaster', lin(250, 226, 178), .02, den=.12); w.box((-2, Y - .02, .75), (30, .12, 1.5), 'DineTile', (1, 1, 1), .02, den=.5); w.box((-2, Y - .06, 1.54), (30, .16, .12), 'Wood', WOODM, .03)
    [window(w, x, Y - .02, 2.95, 2.0, 1.9) for x in (-14.2, -11.2, -8.2)]
    w.box((.2, Y - .14, 3.95), (7.6, .16, 1.24), 'Wood', WOODD, .05); decal(w, 'front', (.2, Y - .225, 3.95), 7.2, 1.10, 'sign')
    for k, x in enumerate((-3.1, .2, 3.5)): w.box((x, Y - .12, 2.48), (2.75, .14, 1.82), 'Wood', WOODD, .04); decal(w, 'front', (x, Y - .195, 2.48), 2.55, 1.66, f'menu{k}')
    for k, x in enumerate((-5.9, 6.0, 7.6)): w.box((x, Y - .10, 2.35), (1.16, .05, 1.52), 'Paper', WHITE, .01); decal(w, 'front', (x, Y - .130, 2.35), 1.08, 1.44, f'poster{k}')
    u0, v0, du, dv = reg('clock'); w.lathe((5.9, Y - .06, 4.0), [(0, 0), (.58, 0), (.60, .06), (.54, .12), (.50, .10)], 'Wood', WOODD, 32, (0, -1, 0)); n = 28; w.add([(5.9 + .51 * math.cos(2 * PI * i / n), Y - .165, 4.0 + .51 * math.sin(2 * PI * i / n)) for i in range(n)], [list(range(n))], [[(u0 + du * (.5 + .49 * math.cos(2 * PI * i / n)), v0 + dv * (.5 + .49 * math.sin(2 * PI * i / n))) for i in range(n)]], 'DinePrint', (1, 1, 1))
    [w.tube([(5.9, Y - .18, 4.0), (5.9 + math.sin(a) * r, Y - .18, 4.0 + math.cos(a) * r)], t, 'Plain', INKC, 6) for a, r, t in ((6.09, .27, .032), (1.047, .40, .024))]; w.ball((5.9, Y - .19, 4.0), .05, 'Plain', REDC, 10)      # ten past twelve
    for x in (-13.5, -10.5, -7.5, -4.7, 7.6):                                                                                                    # paper lanterns along the top
        w.tube([(x, Y - .6, 4.62), (x, Y - .6, 4.30)], .012, 'Plain', INKC, 4); w.lathe((x, Y - .6, 3.98), [(.09, -.24), (.21, -.17), (.27, 0), (.21, .17), (.09, .24)], 'Glow', lin(255, 150, 70), 18); [w.lathe((x, Y - .6, 3.98 + q * .25), [(0, -.03), (.10, -.03), (.10, .03), (0, .03)], 'Plain', INKC, 12) for q in S]
    # a side table with sauces and the free soup
    w.box((-2.2, 6.35, .42), (3.4, .7, .84), 'Wood', WOODL, .03); w.box((-2.2, 6.35, .87), (3.5, .8, .06), 'Steel', cl(STEELC, 1.1), .02); w.lathe((-3.2, 6.3, .90), [(0, 0), (.34, 0), (.36, .42), (.38, .44), (.30, .52), (0, .55)], 'Steel', cl(STEELC, 1.15), 24); w.tube([(-3.1, 6.2, 1.35), (-2.8, 6.0, 1.7)], .02, 'Steel', STEELC, 6)
    [(w.lathe((-2.4 + .24 * j, 6.3, .90), [(0, 0), (.075, 0), (.075, .22), (.035, .27), (.035, .32), (0, .33)], 'Shiny', (REDC, lin(70, 40, 30), GOLDC, GRN)[j % 4], 14)) for j in range(6)]; [w.xf.append(lambda p, q=q: (-.85 + p[0] * .7, 6.3 + p[1] * .7, .90 + q * .06 + p[2] * .7)) or bowl(w) or w.xf.pop() for q in range(6)]
    [table(w, x, 6.0, .02, k) for k, x in enumerate((1.6, 4.3))]
    still(w)
    # ---------------- the dining side on the left, seen past the gates
    d = Mesh('Dining'); q = 0
    for x in (-8.3, -11.4, -14.4):
        for y in (4.6, 1.9, -.8, -3.6): table(d, x + .25 * (q % 2), y, PI / 2 + .06 * (q % 3 - 1), q); q += 1
    d.box((-16.6, 0, 2.3), (.3, 16, 4.6), 'Plaster', lin(246, 214, 160), .02, den=.12); d.box((-16.42, 0, .75), (.12, 16, 1.5), 'DineTile', (1, 1, 1), .02, den=.5); still(d)
    # ---------------- foreground: the return station, trays, a mop bucket, plants
    p = Mesh('Front'); p.box((-4.45, -6.35, .45), (2.5, .8, .9), 'Wood', WOODM, .03); p.box((-4.45, -6.35, .93), (2.6, .9, .07), 'Steel', cl(STEELC, 1.1), .02); decal(p, 'top', (-4.30, -6.35, .97), 1.65, .55, 'recycle'); [p.lathe((-5.42, -6.35 + .01 * j, .97 + .05 * j), [(0, 0), (.22, 0), (.26, .10), (.23, .10), (0, .04)], 'Shiny', (GRN, BLUE, ORGC)[j], 20) for j in range(3)]
    [p.box((.2, -6.3, .10 + .05 * j), (.82, .60, .035), 'Shiny', (lin(226, 120, 80), lin(240, 160, 90))[j % 2], .02, (0, 0, .04 * (j % 3 - 1))) for j in range(14)]; p.lathe((3.6, -6.3, 0), [(0, 0), (.34, 0), (.42, .50), (.45, .54), (.40, .54), (.38, .30), (0, .30)], 'Shiny', lin(236, 190, 60), 24); p.tube([(3.6, -6.3, .3), (3.95, -6.1, 1.6)], .025, 'Wood', WOODL, 6); [p.tube([(3.6 + .1 * math.cos(a), -6.3 + .1 * math.sin(a), .42), (3.6 + .22 * math.cos(a), -6.3 + .22 * math.sin(a), .56), (3.6 + .30 * math.cos(a), -6.3 + .28 * math.sin(a), .40)], .035, 'Cloth', WHITE, 6) for a in np.linspace(0, 5.6, 8)]
    for x in (6.2, -6.6): p.lathe((x, -6.3, 0), [(0, 0), (.30, 0), (.40, .44), (.44, .48), (.38, .50), (0, .44)], 'Plain', lin(196, 104, 70), 20); rnd = random.Random(int(x * 3)); [p.ball((x + .30 * math.cos(a) * r, -6.3 + .30 * math.sin(a) * r, .72 + .28 * (1 - r) + .1 * rnd.random()), (.22, .20, .20), 'Cloth', cl(GRN, .75 + .4 * rnd.random()), 10) for r, a in ((0, 0), (.5, 1), (.6, 3), (.55, 5), (1, .3), (1, 1.6), (1, 2.9), (1, 4.2), (1, 5.4))]
    still(p)

def ship(name): finish(name)
if __name__ == '__main__':
    random.seed(3); what = sys.argv[sys.argv.index('--') + 1]
    if what == 'cast':
        dishes(); faces(); [student(n) for n in HOOD]; goat(); ghost(); cook(); cover()
        with bpy.data.libraries.load(os.path.abspath('Allies.blend')) as (a, b): b.objects = [n for n in a.objects if n == 'Ally05']                 # the basketball from the gym, always late
        for o in b.objects:
            sc.collection.objects.link(o); o.data = o.data.copy(); o.data.transform(Matrix.Translation(o.location)); o.location = (0, 0, 0); o.modifiers.clear(); o.name = 'Runner'; o['bake'] = False
            for i, q in enumerate(o.data.materials): o.data.materials[i] = MATS[q.name.split('.')[0][3:]]
        o = [q for q in sc.objects if q.name == 'Runner'][0]; me = o.data; idx = [MI.index(q.name[3:]) for q in me.materials]; mi = [idx[f.material_index] for f in me.polygons]; me.materials.clear(); [me.materials.append(q) for q in MATS.values()]; me.polygons.foreach_set('material_index', mi)
        finish('Dine')
    else: hall(); finish('DineHall')
