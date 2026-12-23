# Level 04: the campus cup. SoccerCast.fbx has everything that moves (balls, targets, penguins, the octopus king), SoccerField.fbx the ground seen from every side:
# the wild student end in the north, a picnic hill with food stalls in the east, the old covered stand in the west, the players' tunnel in the south.
# blender -b -P soccer.py -- cast|field      also writes SoccerSeats.json, where the audience sits.
# Blender x right, y forward, z up = level (x, z, y). Characters look towards -y, away from the goal they guard.
import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from gym import lin, cl, S, WHITE, INKC, RED, ORG, GLD, GRN, TEALC, BLUE, SKYB, VIO, NAVY, PINK, STEELC, WOODL, WOODM, EVIL, EVILD, SIDES, ring, soft, tilt, star5
from soccer_atlas import uv as reg
for n in ('CupPrint', 'DineTile', 'Pitch'):
    if n not in MATS: MATS[n] = bpy.data.materials.new('Lib' + n); MI.append(n)
SEATS = []
def decal(m, side, c, w, h, r, turn=0, n=1, fn=None, col=(1, 1, 1), part=(0, 0, 1, 1)):
    u, v = (Vector(q) for q in SIDES[side]); u0, v0, du, dv = reg(r); u0 += du * part[0]; v0 += dv * part[1]; du *= part[2]; dv *= part[3]
    if turn: a = math.radians(turn); u, v = u * math.cos(a) + v * math.sin(a), v * math.cos(a) - u * math.sin(a)
    m.grid(Vector(c) - u * w / 2 - v * h / 2, u * w, v * h, n, n, 'CupPrint', col, (du, dv), (u0, v0), fn)
def flat_(m, x, y, w, d, z=.014, col=WHITE): m.grid((x - w / 2, y - d / 2, z), (w, 0, 0), (0, d, 0), max(1, int(w / 3)), max(1, int(d / 3)), 'Plain', col)
def arc_(m, x, y, r, a0, a1, w=.10, z=.016, n=36): m.add([(x + (r + q * w / 2) * math.cos(a0 + (a1 - a0) * i / n), y + (r + q * w / 2) * math.sin(a0 + (a1 - a0) * i / n), z) for i in range(n + 1) for q in (-1, 1)], [[2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2] for i in range(n)], [[(0, 0)] * 4] * n, 'Plain', WHITE)

# ================================================================ things that move
def eye(m, x, y, z, k=1., look=0.): m.ball((x, y, z), (.075 * k, .035 * k, .10 * k), 'Shiny', WHITE, 14); m.ball((x + look, y - .026 * k, z - .01 * k), (.042 * k, .02 * k, .06 * k), 'Shiny', INKC, 12); m.ball((x + look + .012 * k, y - .044 * k, z + .02 * k), .012 * k, 'Glow', (1, 1, 1), 6)
def cast():
    m = Mesh('Football'); m.ball((0, 0, 0), .23, 'Football', (1, 1, 1), 34, uvm=1); m.build(False)
    m = Mesh('PurpleBall'); m.ball((0, 0, 0), .34, 'Shiny', EVIL, 24); [m.lathe(Vector((0, 0, 0)) + Vector(d).normalized() * .30, [(.09, 0), (0, .20)], 'Shiny', EVILD, 8, axis=d) for d in ((1, 0, 0), (-1, 0, 0), (0, 0, 1), (0, 0, -1), (0, 1, 0), (.7, .7, .7), (-.7, .7, .7), (.7, .7, -.7), (-.7, .7, -.7))]; [m.ball((s * .12, -.31, .05), (.06, .03, .08), 'Glow', (1, .9, .4), 10) for s in S]; m.build(False)
    oct_ = lambda r: [(r * math.cos(PI / 8 + k * PI / 4), r * math.sin(PI / 8 + k * PI / 4)) for k in range(8)]; star_ = lambda r: [(a, b) for a, b in star5(r)][::-1]
    for n, rim, mid, st in (('Shield', GLD, VIO, WHITE), ('Armor', STEELC, INKC, ORG)):
        m = Mesh(n); m.slab(oct_(.84), -.10, .10, 'Shiny', rim, bev=.07); m.slab(oct_(.68), -.15, .0, 'Shiny', mid, bev=.04); m.slab(oct_(.52), -.18, -.05, 'Plain', cl(mid, 1.5), bev=.04); m.slab(star_(.38), -.24, -.12, 'Shiny', st, bev=.05); m.slab([(-a, b) for a, b in oct_(.80)][::-1], .08, .14, 'Plain', cl(mid, .6), bev=.02)
        if n == 'Armor': [m.lathe((.72 * math.cos(a), -.10, .72 * math.sin(a)), [(.07, 0), (.06, .05), (0, .07)], 'Steel', WHITE, 10, axis=(0, -1, 0)) for a in np.arange(PI / 8, 6.3, PI / 4)]
        m.build(False)
    m = Mesh('StarRing'); ring(m, (0, 0, 0), 1.12, .15, 'Shiny', GLD, 'y', 40, 12); [ring(m, (0, 0, 0), 1.12, .158, 'Shiny', RED, 'y', 5, 12, a, a + .42) for a in np.arange(0, 6.2, .785)]; [m.slab([(a + 1.12 * math.cos(q), b + 1.12 * math.sin(q)) for a, b in star_(.22)], -.24, .0, 'Shiny', WHITE, bev=.03) for q in (PI / 2,)]; m.build(False)
    # the cone tower: training cones stacked by somebody who had a free hour
    m = Mesh('Tower'); z = 0
    m.lathe((0, 0, 0), [(0, 0), (.62, 0), (.64, .08), (.62, .34), (.34, .40), (0, .40)], 'Rubber', INKC, 28); z = .34
    for k in range(5): r = .56 - .035 * k; q = (.04 * math.sin(k * 2.2), .03 * math.cos(k * 1.7)); m.box((q[0], q[1], z + .05), (2 * r * .92, 2 * r * .92, .09), 'Plain', ORG, .03, (0, 0, k * .4)); m.lathe((q[0], q[1], z + .08), [(r * .80, 0), (r * .24, .98), (r * .20, 1.02), (0, 1.02)], 'Plain', ORG, 26); m.lathe((q[0], q[1], z + .08), [(r * .80 - r * .56 * .30 + .012, .30), (r * .80 - r * .56 * .52 + .012, .52)], 'Plain', WHITE, 26); z += .74
    [eye(m, s * .16, -.40, 1.02, 1.5) for s in S]; m.tube([(-.10, -.45, .80), (0, -.46, .75), (.10, -.45, .80)], .018, 'Plain', INKC, 6); m.build(False)
    m = Mesh('Goal'); [m.tube([(s * 3.82, 0, 3.27 * t / 10) for t in range(11)], .10, 'Plain', (1, 1, 1), 16) for s in S]; m.tube([(-3.82 + 7.64 * t / 16, 0, 3.27) for t in range(17)], .10, 'Plain', (1, 1, 1), 16); [m.ball((s * 3.82, 0, 3.27), .13, 'Shiny', WHITE, 14) for s in S]; [m.tube([(s * 3.82, 0, 3.2), (s * 3.75, 1.5, 2.6), (s * 3.75, 1.9, 0)], .045, 'Steel', STEELC, 8) for s in S]; m.tube([(-3.75, 1.9, .04), (3.75, 1.9, .04)], .045, 'Steel', STEELC, 8); [m.lathe((s * 3.82, 0, 0), [(0, 0), (.26, 0), (.28, .10), (.12, .14)], 'Cloth', RED, 16) for s in S]; [m.lathe((s * 3.82, 0, z0), [(.108, 0), (.108, .3)], 'Plain', RED, 14) for s in S for z0 in (.7, 1.9)]; m.build(False)
    m = Mesh('Net', (0, 1.6, 1.6)); N_ = (.92, .94, .98); back = lambda x, t: (x, .05 + 1.7 * min(1, t * 2.4) + .15 * max(0, t - .45), 3.2 - max(0, t - .30) * 4.57 if t > .3 else 3.22 - t * .4)
    for i in range(27): x = -3.75 + 7.5 * i / 26; m.tube([back(x, t) for t in (0, .15, .30, .45, .62, .8, 1)], .012, 'Plain', N_, 4, False)
    for t in np.linspace(.05, 1, 15): m.tube([back(-3.75, t), back(0, t), back(3.75, t)], .012, 'Plain', N_, 4, False)
    for q in S: [m.tube([(q * 3.76, .05, .2 + k * .45), (q * 3.74, 1.6, .1 + k * .36)], .012, 'Plain', N_, 4, False) for k in range(7)]; [m.tube([(q * 3.76, k * .3, 0), (q * 3.76, k * .3, 3.1 - k * .16)], .012, 'Plain', N_, 4, False) for k in range(1, 6)]
    m.build(False)['flat'] = True
    # the plywood with four holes that a class made for the storm round
    m = Mesh('Board'); holes = ((-2.45, 2.2), (2.45, 2.2), (-1.25, 1.05), (1.25, 1.05)); R_ = .98; W_, H_ = 7.44, 3.22; u0, v0, du, dv = reg('wood'); nx, nz = 124, 54; hit = lambda x, z: any((x - a) ** 2 + (z - b) ** 2 < R_ ** 2 for a, b in holes)
    for y, sx in ((-.05, 1), (.05, -1)):
        V_, F_, T_ = [], [], []
        for j in range(nz):
            for i in range(nx):
                x0, x1, z0, z1 = (-W_ / 2 + W_ * i / nx, -W_ / 2 + W_ * (i + 1) / nx, H_ * j / nz, H_ * (j + 1) / nz)
                if hit((x0 + x1) / 2, (z0 + z1) / 2): continue
                b0 = len(V_); q = [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]; q = q if sx > 0 else q[::-1]; V_ += [(a, y, b) for a, b in q]; F_.append([b0, b0 + 1, b0 + 2, b0 + 3]); T_.append([(u0 + du * (a / W_ + .5), v0 + dv * b / H_) for a, b in q])
        m.add(V_, F_, T_, 'CupPrint', (1, 1, 1))
    for (a, b), c in zip(holes, (RED, BLUE, GLD, GRN)): ring(m, (a, 0, b), R_ + .01, .085, 'Shiny', c, 'y', 40, 10)
    [m.box((x, .10, 1.6), (.16, .12, 3.2), 'Wood', WOODM, .03) for x in (-3.6, 0, 3.6)]; m.build(False)
    m = Mesh('Lid'); m.lathe((0, .06, 0), [(0, 0), (.95, 0), (.95, .10), (0, .10)], 'Plain', VIO, 36, (0, -1, 0)); m.slab(star_(.62), -.14, .0, 'Shiny', GLD, bev=.05); m.build(False)
    penguin(); king(); teammates_props()

def penguin():
    DK = lin(36, 40, 78); BEL = lin(252, 246, 232); m = Mesh('Penguin_Body'); soft(m, (0, 0, .84), (.44, .38, .74), 'Plain', DK, .92, 30); m.ball((0, -.13, .74), (.345, .30, .56), 'Plain', BEL, 26); m.ball((0, 0, 1.46), (.40, .36, .37), 'Plain', DK, 28); [m.ball((s * .135, -.20, 1.45), (.165, .18, .20), 'Plain', BEL, 18) for s in S]
    [eye(m, s * .14, -.375, 1.50, 1., -s * .012) for s in S]; [m.tube([(s * .05, -.395, 1.60), (s * .24, -.35, 1.69)], [.032, .022], 'Plain', INKC, 8) for s in S]; m.lathe((0, -.34, 1.40), [(.10, 0), (.075, .08), (0, .21)], 'Shiny', ORG, 16, axis=(0, -1, -.18)); [m.ball((s * .30, -.27, 1.36), (.055, .03, .035), 'Plain', PINK, 10) for s in S]
    m.xf.append(lambda p: (p[0], p[1] * .98, p[2])); m.lathe((0, 0, .90), [(.470, -.30), (.482, -.26), (.478, -.05), (.452, .14), (.41, .26), (.38, .29)], 'Cloth', VIO, 34); m.lathe((0, 0, .60), [(.474, -.02), (.490, .02), (.482, .06)], 'Cloth', GLD, 34); m.xf.pop(); decal(m, 'front', (0, 0, .86), .30, .30, 'star', n=8, fn=lambda q, a, b: Vector((q[0], -.98 * math.sqrt(.489 ** 2 - q[0] ** 2) - .012, q[2])))
    [m.lathe((0, -.16 + k * .09, 1.78 - .04 * abs(k - 1.5)), [(.06, -.03), (.045, .10), (0, .22 - .02 * k)], 'Plain', GLD, 8, axis=(0, .25 * (k - 1), 1)) for k in range(4)]; m.ball((0, .36, .30), (.13, .16, .10), 'Plain', DK, 12); m.build(False)
    m = Mesh('Penguin_Flip', (.40, 0, 1.12)); m.ball((.52, -.01, .88), (.085, .19, .36), 'Plain', DK, 18, rot=(0, -.30, 0)); m.ball((.485, -.02, .90), (.055, .15, .30), 'Plain', BEL, 14, rot=(0, -.30, 0)); m.build(False)
    m = Mesh('Penguin_Foot', (.19, 0, .14)); m.ball((.20, -.13, .07), (.17, .25, .075), 'Shiny', ORG, 18); [m.ball((.20 + k * .10, -.33, .06), (.055, .08, .05), 'Shiny', ORG, 10) for k in (-1, 0, 1)]; m.build(False)
    m = Mesh('Penguin_Mitt'); m.ball((0, 0, 0), (.22, .15, .25), 'Cloth', GLD, 20); [m.ball((.17 * math.sin(a), -.02, .22 * math.cos(a) + .06), (.065, .08, .11), 'Cloth', GLD, 10, rot=(0, a, 0)) for a in (-.7, -.2, .3, .8)]; m.lathe((0, 0, -.26), [(.13, 0), (.15, .10)], 'Cloth', RED, 14); m.build(False)
    m = Mesh('Penguin_Cap'); m.ball((0, .02, .0), (.41, .38, .22), 'Cloth', GLD, 24, bot=0.); m.ball((0, -.34, .03), (.26, .20, .035), 'Cloth', RED, 18); m.ball((0, .02, .21), .05, 'Cloth', RED, 10); m.build(False)
    m = Mesh('Penguin_Brolly'); m.tube([(0, 0, 0), (0, 0, 1.5)], .03, 'Wood', WOODM, 8); m.tube([(0, 0, 0), (.0, -.10, -.08), (.0, -.16, .02)], .03, 'Wood', WOODM, 8)
    n = 16; V_, F_, C_ = [], [], []
    for i in range(n):
        a, b = 2 * PI * i / n, 2 * PI * (i + 1) / n
        for q in range(4): r0, r1 = .95 * q / 4, .95 * (q + 1) / 4; h = lambda r: 1.5 - .42 * (r / .95) ** 2; k = len(V_); V_ += [(r0 * math.cos(a), r0 * math.sin(a), h(r0)), (r1 * math.cos(a), r1 * math.sin(a), h(r1)), (r1 * math.cos(b), r1 * math.sin(b), h(r1)), (r0 * math.cos(b), r0 * math.sin(b), h(r0))]; F_.append([k, k + 1, k + 2, k + 3] if q else [k, k + 1, k + 2]); C_.append(cl(VIO, 1.25) if i // 2 % 2 else WHITE)
    for f, c in zip(F_, C_): m.add([V_[i] for i in f], [list(range(len(f)))], [[(0, 0)] * len(f)], 'Cloth', c)
    m.ball((0, 0, 1.53), .05, 'Shiny', GLD, 8); m.build(False)['flat'] = True

def king():
    V_ = lin(148, 84, 196); L_ = lin(206, 140, 214); DK = lin(84, 40, 128); m = Mesh('King_Body')
    def head(q): k = 1 - .30 * max(0, -q[2]) ** 1.5 + .05 * q[2]; return (q[0] * k, q[1] * k, q[2])
    m.ball((0, 0, 1.95), (1.22, 1.02, 1.42), 'Shiny', V_, 44, fn=head); m.ball((0, 0, .55), (.98, .84, .5), 'Shiny', V_, 30)
    for a, e, r in ((.9, .6, .20), (2.2, .8, .16), (1.5, 1.05, .13), (.5, .2, .12), (2.75, .25, .14), (1.2, .28, .09), (.2, .7, .10), (2.6, .75, .08)): d = Vector((math.cos(a) * math.cos(e) * 1.22, -math.sin(a) * math.cos(e) * 1.02, math.sin(e) * 1.42)); m.ball(Vector((0, 0, 1.95)) + d * .985, (r, r * .5, r), 'Shiny', L_, 14, rot=(0, 0, a - PI / 2))
    [m.ball((q * .46, -.84, 1.72), (.43, .26, .47), 'Shiny', L_, 26, rot=(0, 0, q * .35)) for q in S]; [m.ball((q * .74, -.80, 1.25), (.14, .07, .09), 'Plain', PINK, 14, rot=(0, 0, q * .5)) for q in S]
    [m.ball((s * .20, -.86, .50), (.20, .09, .14), 'Cloth', RED, 16, rot=(0, s * .35, 0)) for s in S]; m.ball((0, -.92, .50), (.08, .07, .09), 'Cloth', GLD, 12); m.build(False)
    m = Mesh('King_Crown', (0, 0, 2.95)); m.lathe((0, 0, 2.95), [(.80, 0), (.84, .06), (.86, .34)], 'Brass', (1, .74, .26), 36); m.lathe((0, 0, 2.95), [(.86, -.06), (.92, 0), (.86, .08)], 'Cloth', RED, 36)
    for k in range(7): a = 2 * PI * k / 7 - PI / 2; c = (.84 * math.cos(a), .84 * math.sin(a)); m.lathe((*c, 3.22), [(.20, 0), (.05, .34), (0, .36)], 'Brass', (1, .74, .26), 10); m.ball((*c, 3.62), .085, 'Shiny', (RED, BLUE, GRN)[k % 3], 12)
    m.ball((0, 0, 3.02), (.76, .76, .34), 'Cloth', RED, 24, bot=0.); m.build(False)
    for q in S:
        n = 'LR'[q > 0]; p = (q * .46, -1.02, 1.74); m = Mesh('King_Eye' + n, p); m.ball(p, (.31, .15, .35), 'Shiny', (1, .93, .62), 26, rot=(0, 0, q * .25)); m.build(False)
        m = Mesh('King_Pupil' + n, p); m.box((p[0], p[1] - .15, p[2]), (.29, .05, .17), 'Plain', INKC, .08); m.ball((p[0] + .06, p[1] - .185, p[2] + .04), (.035, .012, .035), 'Glow', (1, 1, 1), 8); m.build(False)
        m = Mesh('King_Brow' + n, p); m.tube([(p[0] - q * .30, p[1] - .12, p[2] + .26), (p[0], p[1] - .18, p[2] + .37), (p[0] + q * .34, p[1] + .0, p[2] + .48)], [.055, .11, .05], 'Plain', DK, 12); m.build(False)
        m = Mesh('King_Dizzy' + n, p); m.tube([(p[0] + (.02 + .23 * t) * math.cos(t * 13), p[1] - .17, p[2] + (.02 + .25 * t) * math.sin(t * 13)) for t in np.linspace(0, 1, 34)], .030, 'Plain', INKC, 8); m.build(False)
    m = Mesh('King_Smirk'); m.tube([(-.34, -.98, 1.06), (-.12, -1.05, .96), (.14, -1.05, .97), (.40, -.95, 1.14)], .05, 'Plain', INKC, 8); [m.lathe((q, -1.05, .98), [(.055, 0), (0, .15)], 'Shiny', WHITE, 8, axis=(0, 0, -1)) for q in (-.14, .16)]; m.build(False)
    m = Mesh('King_Roar'); m.ball((0, -.98, .98), (.40, .16, .26), 'Plain', INKC, 26); m.ball((0, -1.08, .86), (.22, .06, .10), 'Shiny', PINK, 14); [m.lathe((q, -1.08, 1.18), [(.07, 0), (0, .17)], 'Shiny', WHITE, 8, axis=(0, 0, -1)) for q in (-.22, 0, .22)]; m.build(False)
    m = Mesh('King_Glove'); m.ball((0, 0, 0), (.36, .20, .38), 'Cloth', GLD, 24); m.ball((0, -.13, -.02), (.24, .11, .24), 'Cloth', NAVY, 18); [m.ball((math.sin(a) * .40, -.02, math.cos(a) * .42), (.105, .12, .19), 'Cloth', GLD, 14, rot=(0, a, 0)) for a in ((k - 1.5) * .33 for k in range(4))]; m.ball((-.37, -.04, .02), (.19, .12, .11), 'Cloth', GLD, 14, rot=(0, .5, 0)); m.lathe((0, 0, -.42), [(.20, -.04), (.23, 0), (.23, .10), (.20, .14)], 'Cloth', RED, 18); m.build(False)
    # a tentacle that comes out of the grass, and a long one to slam with (it lies along -y from its root)
    def suckers(m, pts, rad, side, k0=2):
        for k in range(k0, len(pts) - 1): m.lathe(Vector(pts[k]) + Vector(side) * rad[k] * .88, [(rad[k] * .42, -.03), (rad[k] * .46, .03), (rad[k] * .22, .05), (0, .02)], 'Shiny', PINK, 12, axis=side)
    pts = [(.16 * math.sin(t * 4.2) * t, .10 * math.cos(t * 5) * t, -.3 + 3.5 * t) for t in np.linspace(0, 1, 16)]; rad = [.46 - .30 * t ** 1.4 for t in np.linspace(0, 1, 16)]; m = Mesh('Arm'); m.tube(pts, rad, 'Shiny', V_, 18); m.ball(pts[-1], rad[-1], 'Shiny', V_, 12); suckers(m, pts, rad, (0, -1, 0)); m.lathe((0, 0, 0), [(.95, 0), (.80, .10), (.55, .16), (.45, .04)], 'Plain', lin(120, 84, 60), 18); m.build(False)
    pts = [(.12 * math.sin(t * 9), -17 * t, .1 + .35 * math.sin(t * 5) * t * (1 - t) * 2) for t in np.linspace(0, 1, 34)]; rad = [.62 - .34 * t for t in np.linspace(0, 1, 34)]; m = Mesh('Slammer'); m.tube(pts, rad, 'Shiny', V_, 18); m.ball(pts[-1], rad[-1], 'Shiny', V_, 12); suckers(m, pts, rad, (0, 0, -1)); suckers(m, pts, rad, (.8, 0, -.6)); m.build(False)

def teammates_props():
    m = Mesh('CornerFlag'); m.tube([(0, 0, 0), (0, 0, 1.6)], .035, 'Shiny', GLD, 8); m.ball((0, 0, 1.62), .06, 'Shiny', RED, 10); m.build(False)
    m = Mesh('CornerCloth', (0, 0, 1.4)); [m.grid((.03, y, 1.16), (.62, 0, 0), (0, 0, .42), 6, 3, 'Cloth', RED, fn=lambda q, a, b: q + Vector((0, .05 * math.sin(a * 6) * a, (0.5 - b) * .3 * a))) for y in (0,)]; m.build(False)['flat'] = True
    for n, c, p in (('FlagA', RED, 'star'), ('FlagB', BLUE, 'tifo')): m = Mesh(n); m.tube([(0, 0, -.6), (0, 0, 2.6)], .04, 'Wood', WOODL, 8); m.grid((.04, 0, 1.3), (1.9, 0, 0), (0, 0, 1.25), 12, 6, 'Cloth', c, fn=lambda q, a, b: q + Vector((0, .16 * math.sin(a * 6.5) * a, -.10 * a * a))); decal(m, 'front', (1.0, -.03, 1.93), .9, .9, p, n=6, fn=lambda q, a, b: q + Vector((0, .16 * math.sin((q[0] - .04) / 1.9 * 6.5) * (q[0] - .04) / 1.9, -.10 * ((q[0] - .04) / 1.9) ** 2))); m.build(False)['flat'] = True
    m = Mesh('Drum'); m.lathe((0, 0, 0), [(0, 0), (.62, 0), (.62, .85), (0, .85)], 'Shiny', RED, 30); m.lathe((0, 0, .80), [(.65, -.02), (.66, .06), (.60, .09), (0, .09)], 'Plain', WHITE, 30); m.lathe((0, 0, 0), [(.65, -.02), (.65, .07)], 'Brass', GOLD, 30); [m.tube([(.64 * math.cos(a), .64 * math.sin(a), .04), (.64 * math.cos(a + .26), .64 * math.sin(a + .26), .82)], .02, 'Cloth', WHITE, 5) for a in np.arange(0, 6.28, .52)]; m.build(False)
    m = Mesh('Sock'); m.tube([(0, 0, 0), (0, 0, 5.2)], .06, 'Shiny', WHITE, 10); m.build(False); m = Mesh('SockCloth', (0, 0, 5.1)); [m.lathe((.05 + .42 * k, 0, 5.1), [(.30 - .035 * k, 0), (.30 - .035 * (k + 1), .42)], 'Cloth', RED if k % 2 == 0 else WHITE, 18, axis=(1, 0, 0)) for k in range(5)]; m.build(False)['flat'] = True
    m = Mesh('Leaf'); m.grid((-.12, -.07, 0), (.24, 0, .03), (0, .14, .02), 2, 1, 'Plain', lin(190, 200, 90)); m.build(False)['flat'] = True

# ================================================================ the ground
def tree(m, x, y, z, k, rnd, c=GRN): m.tube([(x, y, z - .3), (x + .1 * k, y, z + 1.6 * k)], [.20 * k, .14 * k], 'Wood', WOODM, 8); [m.ball((x + rnd.uniform(-.8, .8) * k, y + rnd.uniform(-.7, .7) * k, z + (2.1 + rnd.uniform(-.3, .9)) * k), rnd.uniform(.75, 1.15) * k, 'Cloth', cl(c, rnd.uniform(.62, 1.05)), 12) for _ in range(6)]
def building(m, x, y, z, w, d, h, yaw, col, kind=0):
    """a school block: painted bands, a stair tower with a clock or a tiled roof, and rows of windows with space between them"""
    m.xf.append(place((x, y, z), yaw)); m.box((0, 0, h / 2), (w, d, h), 'Plaster', col, .05, den=.12); r = max(2, round(h / 4.6)); n = max(2, round(w / 9)); q = w / n
    for j in range(r): m.box((0, -d / 2 - .12, h * j / r + .35), (w + .3, .3, .7), 'Plaster', cl(col, .72 if kind != 1 else 1.12), .05); [decal(m, 'front', (-w / 2 + q * (i + .5), -d / 2 - .04, h * (j + .5) / r + .3), q * .72, h / r * .52, 'window', part=(0, .34, 1, .32)) for i in range(n)]
    if kind == 0: m.slab([(-w / 2 - 1.2, h), (w / 2 + 1.2, h), (w / 2 - 2, h + 4.2), (-w / 2 + 2, h + 4.2)], -d / 2 - 1, d / 2 + 1, 'RoofTile', lin(206, 110, 84), .3, .1)
    elif kind == 1: m.box((-w * .18, -d / 2 - 1.2, h / 2 + 2.5), (5.4, 3.4, h + 5), 'Brick', (1.25, 1.1, 1.0), .05, den=.1); m.lathe((-w * .18, -d / 2 - 2.92, h + 1.6), [(1.7, 0), (1.8, .12), (1.5, .16), (0, .16)], 'Shiny', WHITE, 30, axis=(0, -1, 0)); [m.box((-w * .18 + a, -d / 2 - 3.12, h + 1.6 + b), (e, .06, f), 'Plain', INKC, .02) for a, b, e, f in ((0, .45, .16, 1.0), (.35, 0, .8, .16))]; m.slab([(-w * .18 - 3.2, h + 5), (-w * .18 + 3.2, h + 5), (-w * .18, h + 8.4)], -d / 2 - 3.2, -d / 2 + .8, 'RoofTile', lin(206, 110, 84), .3, .1)
    else: m.box((0, 0, h + .4), (w + 1, d + 1, .8), 'Plaster', cl(col, .7), .05); [m.lathe((-w / 2 + 3 + 5 * i, -1, h + .8), [(1.0, 0), (1.0, 2.2), (0, 2.4)], 'Shiny', STEELC, 14) for i in range(3)]
    m.xf.pop()
def bleacher(m, x0, x1, y0, rows, z0, up, deep, c0, rnd, seats, fill=.82, gap=1.12, face=PI):
    """straight wooden steps going up towards +y. every seat is remembered for the audience"""
    for r in range(rows):
        z, y = z0 + up * r, y0 + deep * r; m.box(((x0 + x1) / 2, y + deep / 2, z - .07), (x1 - x0, deep, .14), 'Wood', cl(WOODL, .9 + .08 * (r % 2)), .03); m.box(((x0 + x1) / 2, y + .02, z - up / 2 - .05), (x1 - x0, .06, up - .12), 'Plain', cl(c0, .9 - .05 * (r % 3)), .01); m.box(((x0 + x1) / 2, y + deep * .72, z + .30), (x1 - x0 - .3, .34, .08), 'Shiny', c0, .03)
        n = int((x1 - x0 - .4) / gap)
        for i in range(n):
            if rnd.random() < fill: seats.append((x0 + .4 + gap * (i + .5) + rnd.uniform(-.12, .12), z, y + deep * .55))
    for x in np.arange(x0 + .4, x1, 3.2): m.tube([(x, y0 + deep * rows - .2, 0), (x, y0 + deep * rows - .2, z0 + up * (rows - 1))], .07, 'Steel', STEELC, 6); m.tube([(x, y0 + .3, 0), (x, y0 + deep * rows - .3, z0 + up * (rows - 1) - .2)], .05, 'Steel', STEELC, 6)
def seat(p, yaw, zone): SEATS.append(dict(x=round(p[0], 2), y=round(p[1], 2), z=round(p[2], 2), yaw=round(yaw), zone=zone))

def field():
    rnd = random.Random(9); m = Mesh('Pitch'); m.grid((-19, -37, 0), (38, 0, 0), (0, 57, 0), 38, 57, 'Pitch', (1, 1, 1), (6.33, 9.5)); m.build(False)['flat'] = True
    m = Mesh('Lines')
    for gz, q in ((16, -1), (-34, 1)): flat_(m, 0, gz, 34, .11); flat_(m, 0, gz + q * 10, 15, .11); [flat_(m, s * 7.5, gz + q * 5, .11, 10) for s in S]; flat_(m, 0, gz + q * 4, 10.4, .11); [flat_(m, s * 5.2, gz + q * 2, .11, 4) for s in S]; a = -PI / 2 if q < 0 else PI / 2; arc_(m, 0, gz + q * 10, 3.0, a - PI / 2, a + PI / 2); [arc_(m, s * 17, gz, 1.1, (PI if s > 0 else -PI / 2) if q < 0 else (PI / 2 if s > 0 else 0), (1.5 * PI if s > 0 else 0) if q < 0 else (PI if s > 0 else PI / 2)) for s in S]; m.lathe((0, gz + q * 14.8, .012), [(.20, 0), (0, .004)], 'Plain', WHITE, 18)
    [flat_(m, s * 17, -9, .11, 50) for s in S]; flat_(m, 0, -9, 34, .11); arc_(m, 0, -9, 4.6, 0, 2 * PI, n=64); m.lathe((0, -9, .012), [(.20, 0), (0, .004)], 'Plain', WHITE, 18); m.build(False)['flat'] = True
    m = Mesh('Around'); g = lin(112, 164, 82); m.grid((-110, -130, -.06), (220, 0, 0), (0, 250, 0), 44, 50, 'Plaster', lambda v: cl(lin(104, 158, 78), .92 + .10 * math.sin(v[0] * .21 + 1) * math.sin(v[1] * .17)), (22, 25)); [m.box((s * 18.9, -9, .03), (1.2, 58, .06), 'Paver', (1, 1, 1), .01, den=.4) for s in S]; [m.box((0, y, .03), (39, 1.2, .06), 'Paver', (1, 1, 1), .01, den=.4) for y in (20.6, -37.6)]; m.build(False)['flat'] = True
    # ---------------- boards along the lines, all different
    m = Mesh('Boards'); k = 0
    for x in np.arange(-15.6, 16, 5.2):
        if abs(x) > 4: m.box((x, 19.4, .62), (5.0, .16, 1.15), 'Plain', cl(NAVY, .8), .03); decal(m, 'front', (x, 19.31, .62), 4.86, 1.06, f'ad{k % 8}'); k += 1
        m.box((x, -36.6, .62), (5.0, .16, 1.15), 'Plain', cl(NAVY, .8), .03); decal(m, 'back', (x, -36.51, .62), 4.86, 1.06, f'ad{(k + 3) % 8}')
    for i, y in enumerate(np.arange(-31, 16, 5.4)): m.box((18.2, y, .62), (.16, 5.1, 1.15), 'Plain', cl(NAVY, .8), .03); decal(m, 'left', (18.11, y, .62), 4.9, 1.06, f'ad{(i * 3 + 1) % 8}'); m.box((-18.2, y, .62), (.16, 5.1, 1.15), 'Plain', cl(NAVY, .8), .03); decal(m, 'right', (-18.11, y, .62), 4.9, 1.06, f'ad{(i * 5 + 2) % 8}')
    m.build(False)
    # ---------------- north: three wooden stands of the wild end, the big cloth bear, the score board
    m = Mesh('North'); s_ = []
    bleacher(m, -21, -8.4, 22.2, 5, .9, .62, 1.25, RED, rnd, s_); bleacher(m, -6.6, 6.6, 22.6, 7, 1.1, .74, 1.2, GLD, rnd, s_, .92); bleacher(m, 8.4, 21, 22.2, 5, .9, .62, 1.25, BLUE, rnd, s_); [seat((x, z, y), 180, 0) for x, z, y in s_]
    for x, r, w in ((-14.7, 'win', 5.6), (14.7, 'turn', 5.6)): m.box((x, 22.0, 1.5), (12.4, .08, .10), 'Steel', STEELC, .02); decal(m, 'front', (x, 21.93, .86), 5.6 * .9, 5.6 * .9 * .28, r, part=(0, .42, 1, .5)); m.box((x, 21.97, .84), (5.3, .05, 1.6), 'Cloth', WHITE, .01)
    [m.tube([(s * 5.4, 32.4, 0), (s * 5.4, 32.4, 15.4)], .14, 'Steel', STEELC, 8) for s in S]; m.tube([(-5.6, 32.4, 15.3), (5.6, 32.4, 15.3)], .10, 'Steel', STEELC, 8); decal(m, 'front', (0, 32.2, 10.4), 9.6, 9.6, 'tifo', n=10, fn=lambda q, a, b: q + Vector((0, .22 * math.sin(a * 9) * (1 - b) + .1 * math.sin(b * 7), 0)))
    m.xf.append(place((26.5, 24, 0), -.62)); [m.box((s * 3.4, .3, 4.4), (.5, .5, 9), 'Wood', WOODM, .06) for s in S]; m.box((0, 0, 7.4), (9.6, .5, 5.0), 'Wood', WOODM, .12); decal(m, 'front', (0, -.27, 7.4), 9.0, 4.5, 'score'); m.box((0, 0, 10.6), (9.6, .5, 1.5), 'Wood', cl(GRN, .6), .08); decal(m, 'front', (0, -.27, 10.6), 7.6, 1.47, 'title'); [m.lathe((x, -.6, 11.5), [(.24, 0), (.14, .22), (0, .24)], 'Steel', INKC, 12, axis=(0, .5, 1)) for x in (-3, 0, 3)]; m.xf.pop(); m.build(False)
    # ---------------- west: the old covered stand with the commentators on top
    m = Mesh('West'); s_ = []; m.xf.append(lambda p: (-20.4 - p[1], p[0], p[2])); bleacher(m, -28, 13, 0, 7, 1.0, .66, 1.2, TEALC, rnd, s_, .55, 1.3); L_ = 41; cx = -7.5
    m.box((cx, 9.2, 4.6), (L_, .5, 9.2), 'CupPrint', (1, 1, 1), .02); m.box((cx, 8.9, 4.6), (L_, .1, 9.2), 'Brick', (1.25, 1.15, 1.05), .02, den=.10)
    for x in np.arange(-28, 13.5, 8.2): m.tube([(x, 8.8, 0), (x, 8.8, 9.4), (x, -1.2, 8.4)], [.24, .22, .12], 'Steel', cl(TEALC, .8), 10); m.tube([(x, 8.8, 6.2), (x, 3.2, 8.7)], .09, 'Steel', cl(TEALC, .8), 6)
    m.grid((-28.6, -1.8, 8.5), (42.2, 0, 0), (0, 11.4, 1.1), 42, 4, 'Panel', cl(TEALC, 1.15), (10, 3), fn=lambda q, a, b: q + Vector((0, 0, .10 * math.sin(a * 132)))); m.box((cx, 6.4, 7.0), (8.4, 3.2, 2.4), 'Plain', WHITE, .06); m.box((cx, 4.75, 7.3), (7.6, .12, 1.3), 'Glow', (.42, .62, .70), .02); decal(m, 'front', (cx, 4.70, 6.15), 5.6, 1.28 * .8, 'booth'); m.xf.pop(); [seat((-20.4 - y, z, x), 90, 1) for x, z, y in s_]
    for y0, c in ((-1.5, RED), (-14.5, VIO)): m.box((-19.9, y0, .55), (.9, 6, .10), 'Wood', WOODL, .02); m.xf.append(lambda p, y0=y0: (-20.4 - p[1], y0 + p[0], p[2])); m.grid((-3.2, -1.0, 2.3), (6.4, 0, 0), (0, 1.4, -2.2), 8, 8, 'Glow', cl(c, .28), fn=lambda q, a, b: Vector((q[0], -1.0 + 1.5 * math.sin(b * 1.57), 2.35 * math.cos(b * 1.5)))); m.xf.pop()
    m.build(False)
    # ---------------- east: a hill to sit on, food stalls, the campus behind it
    hill = lambda x, y: max(0, x - 21) * .36 * (1 - .18 * math.sin(y * .11)) - max(0, x - 46) * .30; m = Mesh('East'); m.grid((20, -48, 0), (52, 0, 0), (0, 82, 0), 40, 50, 'Plaster', lambda v: cl(lin(118, 172, 84), .90 + .12 * math.sin(v[0] * .5) * math.sin(v[1] * .33)), (6, 9), fn=lambda q, a, b: (q[0], q[1], hill(q[0], q[1]) - .02))
    for k in range(26): x, y = rnd.uniform(24, 41), rnd.uniform(-34, 17); z = hill(x, y); m.xf.append(place((x, y, z), rnd.uniform(-.5, .5))); tilt(m, (0, 0, .03), Matrix.Rotation(-.34, 3, 'Y')); decal(m, 'top', (0, 0, .02), 2.6, 2.0, f'mat{k % 2}'); m.box((.8, .5, .18), (.5, .4, .32), 'Wood', WOODL, .04); m.xf.pop(); m.xf.pop(); [seat((x + rnd.uniform(-.5, .4), hill(x, y) + .02, y + d), 270, 2) for d in ((-.6, .5) if k % 3 else (0,))]
    for k, y in enumerate((-22, -15.5, 8.5)): m.xf.append(lambda p, y=y: (21.6 + p[1], y - p[0], p[2])); m.box((0, 0, .55), (4.2, 1.6, 1.1), 'Wood', WOODL, .05); m.box((0, -.05, 1.14), (4.5, 1.9, .10), 'Wood', WOODM, .03); [m.tube([(sx * 2.1, sy * .8, 0), (sx * 2.1, sy * .8, 2.9)], .06, 'Steel', WHITE, 8) for sx in S for sy in S]; decal(m, 'front', (0, -1.02, 2.9), 4.5, 4.5 * .34, f'stall{k}'); m.grid((-2.4, -1.0, 2.75), (4.8, 0, 0), (0, 2.2, 1.0), 12, 1, 'Cloth', (RED, TEALC, BLUE)[k]); [m.ball((-1.5 + .6 * i, -.3, 1.34), (.12, .22, .12), 'Shiny', (RED, WOODM, SKYB)[k], 10) for i in range(6)]; m.xf.pop()
    for k in range(20): x, y = rnd.uniform(43, 50), -44 + 3.6 * k; tree(m, x, y, hill(x, y), rnd.uniform(1.3, 2.0), rnd, (GRN, lin(120, 170, 70), lin(90, 150, 90))[k % 3])
    [tree(m, x, y, hill(x, y), 1.4, rnd, lin(240, 170, 190)) for x, y in ((25, 15), (27, -30), (38, -6), (33, 12))]; m.build(False)
    m = Mesh('Campus'); [building(m, x, y, z, w, d, h, a, c, k) for x, y, z, w, d, h, a, c, k in ((60, -36, 5, 24, 12, 11, -1.25, lin(238, 214, 178), 0), (64, -4, 6, 34, 12, 9, -1.57, lin(196, 222, 226), 1), (60, 28, 5, 22, 12, 13, -1.95, lin(240, 196, 166), 2), (-54, 36, 0, 26, 12, 13, .9, lin(232, 224, 204), 1), (-60, -6, 0, 34, 12, 10, 1.57, lin(246, 210, 182), 0), (34, 66, 0, 30, 12, 12, -.35, lin(214, 210, 236), 2), (-24, 70, 0, 30, 12, 10, .2, lin(244, 226, 190), 0), (-34, -80, 0, 30, 12, 10, 2.9, lin(230, 212, 192), 0), (30, -86, 0, 32, 12, 12, 3.35, lin(212, 224, 218), 1))]
    for k in range(30): a = 2 * PI * k / 30; r = rnd.uniform(118, 140); m.ball((r * math.cos(a), r * math.sin(a) - 9, -8), (rnd.uniform(22, 34), rnd.uniform(22, 34), rnd.uniform(18, 34)), 'Cloth', cl(lin(96, 146, 120), rnd.uniform(.7, 1.0)), 16, bot=0.)
    for k in range(44): a = 2 * PI * k / 44 + .05; r = rnd.uniform(46, 56); x, y = r * math.cos(a), r * math.sin(a) - 9; (x < 20 or y < -46) and tree(m, x, y, 0, rnd.uniform(1.5, 2.6), rnd, (GRN, lin(110, 160, 80))[k % 2])
    m.build(False)
    # ---------------- south: the tunnel the fog came out of, the penguins' bus
    m = Mesh('South'); m.box((0, -42.6, 2.4), (12, 4, 4.8), 'Brick', (1.2, 1.1, 1.05), .1, den=.12); decal(m, 'back', (0, -40.57, 1.9), 4.6, 3.6, 'tunnel'); m.box((0, -40.4, 4.4), (10.6, .4, 1.9), 'Wood', NAVY, .08); decal(m, 'back', (0, -40.18, 4.4), 10.0, 1.8, 'gate'); [m.box((s * 2.6, -40.4, 1.8), (.5, .5, 3.6), 'Plain', WHITE, .06) for s in S]
    m.xf.append(place((13.5, -43, 0), PI + .12)); m.box((0, 0, 1.75), (9.6, 2.8, 2.5), 'Shiny', SKYB, .35); m.box((0, 0, .75), (9.8, 2.9, .5), 'Plain', NAVY, .1); [m.box((-3.4 + 1.7 * i, -1.42, 2.25), (1.3, .06, .9), 'Glow', (.30, .44, .52), .02) for i in range(5)]; decal(m, 'front', (0, -1.44, 1.35), 5.6, 1.28, 'bus'); [m.lathe((x, s * 1.35, .55), [(0, -.16), (.5, -.16), (.55, 0), (.5, .16), (0, .16)], 'Rubber', INKC, 20, (0, 1, 0)) for x in (-3, 3) for s in S]; m.xf.pop(); s_ = []
    m.xf.append(lambda p: (-p[0], -38.6 - p[1], p[2])); bleacher(m, 7.5, 20, .8, 4, .9, .6, 1.2, PINK, rnd, s_, .7); m.xf.pop(); [seat((-x, z, -38.6 - y), 0, 3) for x, z, y in s_]; m.build(False)
    # ---------------- lights: the lamps are their own piece so the game can turn them on
    m, l = Mesh('Floods'), Mesh('Lamps')
    for x, y in ((-27, 25), (24.5, 32), (-27, -42), (25, -43)):
        a = math.atan2(-x, (y + 9)); m.tube([(x, y, 0), (x, y, 17)], [.42, .24], 'Steel', STEELC, 10); f = place((x, y, 18.2), math.atan2(x, -(y + 9)) if True else a); [q.xf.append(f) for q in (m, l)]; m.box((0, .2, 0), (5.4, .4, 3.0), 'Panel', cl(STEELC, .8), .08)
        for i in range(4):
            for j in range(2): c = ((i - 1.5) * 1.25, -.05, (j - .5) * 1.3); m.lathe(c, [(.52, 0), (.56, .10), (.48, .12)], 'Steel', INKC, 16, axis=(0, -1, 0)); l.lathe(c, [(.48, .03), (0, .12)], 'Glow', (1, .96, .84), 16, axis=(0, -1, 0))
        [q.xf.pop() for q in (m, l)]
    m.build(False); l.build(False)
    m = Mesh('Pennants')
    for (ax, ay, az), (bx, by, bz) in (((-27, 25, 13), (-5.4, 32.4, 14)), ((5.4, 32.4, 14), (24.5, 32, 13)), ((-27, 25, 11), (-20, -30, 9.3)), ((24.5, 32, 12), (25, -43, 12))):
        n = 34; P_ = lambda t: Vector((ax + (bx - ax) * t, ay + (by - ay) * t, az + (bz - az) * t - 9 * t * (1 - t))); m.tube([P_(i / n) for i in range(n + 1)], .03, 'Plain', WHITE, 4, False); d = (Vector((bx, by, 0)) - Vector((ax, ay, 0))).normalized() * .42
        for i in range(1, n): p = P_(i / n); m.add([p - d, p + d, p - Vector((0, 0, .9))], [[0, 1, 2], [2, 1, 0]], [[(0, 0)] * 3] * 2, 'Cloth', (RED, GLD, BLUE, GRN, WHITE)[i % 5])
    m.build(False)['flat'] = True
    json.dump(dict(seats=SEATS), open('SoccerSeats.json', 'w'), separators=(',', ':')); print('seats', len(SEATS))

if __name__ == '__main__':
    random.seed(4); what = sys.argv[sys.argv.index('--') + 1]
    if what == 'cast': cast(); finish('SoccerCast')
    else: field(); finish('SoccerField')
