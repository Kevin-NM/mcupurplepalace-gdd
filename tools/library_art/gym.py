# Level 05: every platform of the course, the opponents, the pick-ups (GymKit.fbx, GymCast.fbx) and the hall that has turned into a sea of fog (GymHall.fbx).
# blender -b -P gym.py -- kit|cast|hall      writes the fbx into the current folder. The layout comes from gym_map.py, so a platform is always as big as the rules say.
# Blender x right, y forward, z up = level (x, z, y). A platform stands with the middle of its top at the origin; characters look towards -y, the camera.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from gym_atlas import uv as reg
from gym_map import DATA
for n in ('GymPrint', 'DineTile'):
    if n not in MATS: MATS[n] = bpy.data.materials.new('Lib' + n); MI.append(n)
lin = lambda r, g, b: tuple((v / 255) ** 2.2 for v in (r, g, b)); cl = lambda c, k: tuple(min(1, v * k) for v in c); S = (-1, 1)
WHITE = (.95, .94, .90); INKC = (.045, .032, .07); RED = lin(222, 66, 54); ORG = lin(246, 134, 40); GLD = lin(252, 198, 70); GRN = lin(52, 160, 104); TEALC = lin(24, 146, 150); BLUE = lin(48, 112, 214); SKYB = lin(120, 200, 240); VIO = lin(118, 70, 196); NAVY = lin(30, 46, 100); PINK = lin(246, 130, 150)
STEELC = (.62, .65, .70); WOODL = lin(224, 172, 108); WOODM = lin(176, 112, 62); EVIL = lin(150, 70, 214); EVILD = lin(92, 38, 150)
SIDES = dict(front=((1, 0, 0), (0, 0, 1)), back=((-1, 0, 0), (0, 0, 1)), left=((0, -1, 0), (0, 0, 1)), right=((0, 1, 0), (0, 0, 1)), top=((1, 0, 0), (0, 1, 0)))
def decal(m, side, c, w, h, r, turn=0, n=1, fn=None, col=(1, 1, 1), mat='GymPrint', part=(0, 0, 1, 1)):
    u, v = (Vector(q) for q in SIDES[side]); u0, v0, du, dv = reg(r); u0 += du * part[0]; v0 += dv * part[1]; du *= part[2]; dv *= part[3]
    if turn: a = math.radians(turn); u, v = u * math.cos(a) + v * math.sin(a), v * math.cos(a) - u * math.sin(a)
    m.grid(Vector(c) - u * w / 2 - v * h / 2, u * w, v * h, n, n, mat, col, (du, dv), (u0, v0), fn)
def ring(m, c, r, t, mat, col, axis='z', n=28, k=8, a0=0, a1=2 * PI):
    f = dict(z=lambda a: (c[0] + r * math.cos(a), c[1] + r * math.sin(a), c[2]), y=lambda a: (c[0] + r * math.cos(a), c[1], c[2] + r * math.sin(a)), x=lambda a: (c[0], c[1] + r * math.cos(a), c[2] + r * math.sin(a)))[axis]
    m.tube([f(a0 + (a1 - a0) * i / n) for i in range(n + 1)], t, mat, col, k, a1 - a0 < 6.2)
def soft(m, c, r, mat, col, e=.6, n=24, rot=None): g = lambda v: math.copysign(abs(v) ** e, v); m.ball(c, r, mat, col, n, rot=rot, fn=lambda p: (g(p[0]), g(p[1]), g(p[2])))
def tilt(m, pos, R): m.xf.append(lambda p, pos=Vector(pos), R=R: pos + R @ Vector(p))
def bball(m, c, r, n=24, rot=(0, 0, 0)): m.ball(c, r, 'Basket', (1, 1, 1), n, rot=rot, uvm=1)
def rim(m, w, d, z, t, h, col, mat='Plain'): [m.box((0, s * (d / 2 - t / 2), z - h / 2), (w, t, h), mat, col, .03) for s in S]; [m.box((s * (w / 2 - t / 2), 0, z - h / 2), (t, d - 2 * t, h), mat, col, .03) for s in S]
def line_(m, x, y, w, d, z=.012, col=WHITE): m.grid((x - w / 2, y - d / 2, z), (w, 0, 0), (0, d, 0), 1, 1, 'Plain', col)
def column(m, kind, x, y, z0, z1, rnd):
    """what holds a platform up over the fog. every room has its own"""
    if z0 - z1 < .3: return
    if kind == 'balls':
        z = z0; r = min(1.0, max(.62, (z0 - z1) / max(1, round((z0 - z1) / 1.7)) / 2))
        while z > z1 - .2: bball(m, (x + rnd.uniform(-.06, .06), y + rnd.uniform(-.06, .06), z - r), r, 18, (rnd.uniform(-.6, .6), rnd.uniform(-.5, .5), rnd.uniform(0, 3))); z -= 2 * r * .97
    elif kind == 'mats':
        z = z0; k = 0
        while z > z1: h = rnd.uniform(.34, .5); m.box((x + rnd.uniform(-.12, .12), y + rnd.uniform(-.1, .1), z - h / 2), (2.7, 2.1, h - .02), 'Cloth', cl((RED, BLUE, GLD, GRN, VIO)[(k + int(abs(x) * 3)) % 5], .85), .10, (0, 0, rnd.uniform(-.09, .09))); z -= h; k += 1
    elif kind == 'plates':
        m.lathe((x, y, z1), [(.16, 0), (.16, z0 - z1)], 'Steel', STEELC, 14); z = z0 - .05; k = 0
        while z > z1: r = (1.05, .92, 1.05, .78)[k % 4]; h = .26; m.lathe((x, y, z - h), [(0, 0), (r * .9, 0), (r, .05), (r, h - .06), (r * .9, h - .01), (r * .45, h - .01)], 'Shiny', cl((INKC, RED, NAVY, GLD)[k % 4], 1.4 if k % 4 == 0 else .9), 26); z -= h + .03; k += 1
    elif kind == 'tubes':
        m.lathe((x, y, z1), [(.52, 0), (.52, z0 - z1 - .35), (.58, z0 - z1 - .33), (.58, z0 - z1)], 'Plain', cl(GRN, .8), 22); [m.lathe((x, y, z), [(.535, 0), (.535, .5)], 'Plain', q, 22) for z, q in ((z0 - 1.4, WHITE), (z0 - 2.1, GLD), (z0 - 5.0, WHITE)) if z > z1]
    else: m.lathe((x, y, z1), [(.20, 0), (.20, z0 - z1 - .12), (.42, z0 - z1 - .10), (.42, z0 - z1)], 'Panel', cl(STEELC, 1.1), 16)
def legs(m, kind, w, d, z0, z1, rnd, inset=1.2):
    nx = max(1, round((w - 2 * inset) / 4.6)) + 1 if w > 4.5 else 1; ny = 2 if d > 5 else 1
    for i in range(nx):
        for j in range(ny): column(m, kind, 0 if nx == 1 else -w / 2 + inset + (w - 2 * inset) * i / (nx - 1), 0 if ny == 1 else (-1 if j == 0 else 1) * (d / 2 - inset), z0, z1, rnd)
def lockers(m, w, d, z0, z1, rnd, tint=BLUE, top=True):
    """a bank of steel lockers seen from outside. they are also the walls of the changing room platforms"""
    h = z0 - z1; m.box((0, 0, (z0 + z1) / 2 - .02), (w - .04, d - .04, h), 'Panel', cl(tint, .55), .05); n = max(1, round(w / 1.05)); q = w / n; rows = max(1, round(h / 2.5)); rh = (h - .24) / rows
    for r in range(rows):
        for i in range(n):
            c = cl((1, 1, 1), rnd.uniform(.82, 1.12)); c = rnd.choice(((1, 1, 1), (1, 1, 1), (1.0, .82, .62), (.72, 1.05, .82))) if rnd.random() < .35 else c; z = z0 - .20 - rh * (r + .5); o = rnd.random() < .07 and rh > 1.6; x = -w / 2 + q * (i + .5)
            m.box((x, -d / 2 - .015, z), (q - .06, .06, rh - .08), 'Panel', cl(BLUE, .9), .02); decal(m, 'front', (x, -d / 2 - .05, z), q - .14, rh - .18, 'vent', col=c); m.box((x + q * .30, -d / 2 - .09, z), (.05, .07, .22), 'Steel', STEELC, .015)
    for s in S:
        k = max(1, round(d / 1.6)); [m.box((s * (w / 2 + .01), -d / 2 + d * (j + .5) / k, (z0 + z1) / 2 - .05), (.05, d / k - .10, h - .3), 'Panel', cl(tint, .8), .02) for j in range(k)]
    if top: m.box((0, 0, z0 - .07), (w, d, .14), 'Panel', cl(STEELC, 1.2), .04)

# ================================================================ the platforms, one per entry of the map
def platform(i, b):
    m = Mesh(f'Blk{i:02d}'); rnd = random.Random(i * 7 + 3); w, d, h, sk, y = b['w'], b['d'], b['h'], b['skin'], b['y']; low = -y - .7; mode = b['mode']; flat = lambda c, mat='Plain', bev=.06: m.box((0, 0, -h / 2), (w, d, h), mat, c, bev)
    if sk in ('locker_floor', 'locker_floor2'):
        lockers(m, w, d, 0, low, rnd); m.grid((-w / 2 + .25, -d / 2 + .25, .006), (w - .5, 0, 0), (0, d - .5, 0), 1, 1, 'DineTile', (1, 1, 1), ((w - .5) * .42, (d - .5) * .42)); line_(m, 0, -d / 2 + .5, w - .7, .10, .010, GLD); line_(m, 0, d / 2 - .5, w - .7, .10, .010, GLD)
        if sk == 'locker_floor': decal(m, 'top', (3.2, -4.2, .014), 2.6, 1.6, 'towel', 8); decal(m, 'top', (6.6, 0, .012), 2.4, 1.5, 'arrow')
    elif sk == 'locker_row': lockers(m, w, d, 0, low, rnd); [m.box((x, .3, .0), (.9, .7, .02), 'Cloth', WHITE, .01) for x in (-3, 4)]
    elif sk == 'locker_box': lockers(m, w, d, 0, low, rnd, TEALC); decal(m, 'top', (0, 0, .012), 2.4, 1.5, 'arrow')
    elif sk == 'locker_lift':
        lockers(m, w, d, 0, -h, rnd, ORG); decal(m, 'top', (0, 0, .012), w - .5, d - 1.2, 'caution'); m.lathe((0, 0, -16), [(.34, 0), (.34, 16 - h)], 'Steel', cl(STEELC, 1.15), 18); m.lathe((0, 0, -16), [(.55, 0), (.55, 11.5 - h), (.62, 11.6 - h), (.62, 11.9 - h), (.34, 12 - h)], 'Panel', cl(ORG, .9), 20)
    elif sk == 'bench':
        [m.box((0, (j - 1) * d / 3, -.05), (w, d / 3 - .05, .10), 'Wood', WOODL, .03) for j in range(3)]; [m.box((s * (w / 2 - .4), 0, -h / 2 - .04), (.10, d * .8, h - .1), 'Steel', cl(STEELC, .8), .02) for s in S]
    elif sk == 'basket':
        m.box((0, 0, -h / 2), (w * .96, d * .96, h), 'Panel', SKYB, .08); [m.box((0, s * d * .485, -.12), (w, .06, .16), 'Plain', WHITE, .02) for s in S]; [m.box((s * w * .485, 0, -.12), (.06, d, .16), 'Plain', WHITE, .02) for s in S]
        [m.box(((k % 3 - 1) * .55, (k // 3 - .5) * .8, -.02 + .012 * k), (.62, .85, .12), 'Cloth', (WHITE, SKYB, PINK, GLD)[k % 4], .05, (0, 0, rnd.uniform(-.3, .3))) for k in range(6)]; decal(m, 'front', (0, -d / 2 - .0, -.62), 1.3, .76, 'towel')
    elif sk == 'drawer':
        m.box((0, 0, -h / 2), (w, d, h), 'Panel', cl(ORG, 1.0), .08); m.grid((-w / 2 + .2, -d / 2 + .2, .008), (w - .4, 0, 0), (0, d - .4, 0), 1, 1, 'Cloth', cl(GLD, 1.05), (2, 2)); m.box((0, -d / 2 - .10, -h / 2), (1.3, .12, .16), 'Steel', STEELC, .05); [m.box((s * .6, -d / 2 - .04, -h / 2), (.12, .16, .16), 'Steel', STEELC, .03) for s in S]
        decal(m, 'front', (s := 0, -d / 2 - .005, -h / 2 + .0), .1, .1, 'plate'); [m.box((s * (w / 2 - .15), d / 2 + 3.0, -h / 2), (.18, 6.2, .22), 'Steel', cl(STEELC, .9), .03) for s in S]; decal(m, 'top', (0, .2, .014), 1.9, 1.2, 'arrow', 90)
    elif sk == 'drawer_wall':
        lockers(m, w, d, 0, low, rnd, ORG); [m.box((x, -d / 2 - .08, z), (3.5, .12, .95), 'Plain', INKC, .03) for x, z in ((-2.6, -3.8), (2.6, -3.0))]
    elif sk == 'mat_box':
        k = max(3, round(h / .5)); [m.box((0, 0, -h * (j + .5) / k), (w - .1 * (j % 2), d - .1 * (j % 2), h / k - .015), 'Cloth', (BLUE, GLD, RED)[j % 3], .09) for j in range(k)]; m.box((0, 0, -.012), (w - .5, d - .5, .03), 'Cloth', cl(BLUE, 1.15), .01); [line_(m, x, 0, .05, d - .6, .007, cl(BLUE, .7)) for x in (-w / 6, w / 6)]; legs(m, 'mats', w, d, -h, low, rnd, 1.6)
    elif sk in ('court', 'court_alley'):
        m.box((0, 0, -.16), (w, d, .32), 'Plain', cl(ORG, .95), .06); m.grid((-w / 2 + .12, -d / 2 + .12, .006), (w - .24, 0, 0), (0, d - .24, 0), 1, 1, 'Court', (1, 1, 1), ((w - .24) * .16, (d - .24) * .16)); m.box((0, 0, -h / 2 - .12), (w - .5, d - .5, h - .3), 'Plain', NAVY, .05)
        for s in S: line_(m, 0, s * (d / 2 - .45), w - .8, .10); line_(m, s * (w / 2 - .45), 0, .10, d - .8)
        if sk == 'court':
            for s in S: decal(m, 'top', (s * (w / 2 - 1.95), 0, .013), 4.0, 2.9, 'key', -90 * s)
            line_(m, 0, 0, .10, d - .9); ring(m, (0, 0, .004), 1.5, .045, 'Plain', WHITE, n=36, k=6); decal(m, 'front', (0, -d / 2 + .24, -h / 2 - .12), w * .62, 1.0, 'arrow')
        else: [decal(m, 'top', (x, 0, .013), 2.2, 1.4, 'arrow') for x in (-4.6, 0, 4.6)]; decal(m, 'front', (0, -d / 2 + .24, -h / 2 - .12), 5, .95, 'caution')
        legs(m, 'balls', w - .6, d - .8, -h, low, rnd, 1.6)
    elif sk == 'court_round':
        R = w / 2; m.lathe((0, 0, -h), [(0, 0), (R * .9, 0), (R * .96, h * .5), (R, h - .3), (R, h - .06), (R - .08, h), (R * .86, h), (0, h)], 'Plain', cl(ORG, .95), 44); decal(m, 'top', (0, 0, .010), R * 1.93, R * 1.93, 'circle', n=16, fn=lambda q, a, b: (lambda x, y: Vector((x * math.sqrt(max(0, 1 - y * y / 2)) * R * .965, y * math.sqrt(max(0, 1 - x * x / 2)) * R * .965, .010)))(2 * a - 1, 2 * b - 1)); bball(m, (0, 0, -h - 2.2), 2.6, 32, (.3, .2, 0)); m.lathe((0, 0, low), [(1.6, 0), (1.2, -low - h - 3.6)], 'Panel', STEELC, 20)
    elif sk == 'pad':
        m.box((0, 0, -.18), (w, d, .36), 'Cloth', BLUE, .14); decal(m, 'top', (0, 0, .008), min(w, d) * .84, min(w, d) * .84, 'pad'); [m.box((0, s * (d / 2 - .02), -.18), (w * .9, .06, .16), 'Hazard', (1, 1, 1), .02, den=.8) for s in S]
        for x in S:
            for z in S: m.tube([(x * w * .3 + .24 * math.cos(t), z * d * .28 + .24 * math.sin(t), -.38 - .9 * t / 22) for t in np.linspace(0, 22, 56)], .055, 'Steel', cl(GLD, .9), 6)
        m.box((0, 0, -1.42), (w * .95, d * .92, .22), 'Panel', cl(STEELC, .9), .05); legs(m, 'pole', w, d, -1.5, low, rnd)
    elif sk in ('flip_red', 'flip_blue'):
        c = RED if sk == 'flip_red' else BLUE; m.box((0, 0, -h / 2), (w, d, h), 'Cloth', c, .12); decal(m, 'top', (0, 0, .008), w * .92, d * .92, 'red' if sk == 'flip_red' else 'blue'); m.box((0, 0, -h / 2), (w + .06, d + .06, .10), 'Plain', cl(c, .6), .04); decal(m, 'front', (0, -d / 2 - .035, -h / 2), .01, .01, 'red')
    elif sk in ('gym_floor', 'gym_floor2'):
        m.box((0, 0, -.25), (w, d, .5), 'Cloth', cl(RED, .95), .10); m.box((0, 0, -.004), (w - .3, d - .3, .02), 'Cloth', lin(250, 214, 150), .01); [line_(m, s * (w / 2 - .7), 0, .12, d - 1.2, .009, RED) or line_(m, 0, s * (d / 2 - .7), w - 1.3, .12, .009, RED) for s in S]
        m.box((0, 0, -h / 2 - .25), (w - .4, d - .4, h - .5), 'Cloth', NAVY, .08); [m.box((x, -d / 2 + .16, -h / 2 - .25), (.12, .08, h - .55), 'Plain', GLD, .02) for x in np.linspace(-w / 2 + 1, w / 2 - 1, 7)]; legs(m, 'mats', w, d, -h, low, rnd, 1.8)
    elif sk == 'horse':
        soft(m, (0, 0, -.28), (w / 2, d / 2, .28), 'Wood', WOODM, .45, 22); m.box((0, 0, -.60), (w * .8, d * .86, .22), 'Wood', WOODL, .05); [ring(m, (0, y0, -.02), .22, .045, 'Steel', WHITE, 'x', 14, 8, 0, PI) for y0 in (-.42, .42)]; [m.box((sx * w * .3, sy * d * .33, -.86), (.12, .12, .5), 'Steel', STEELC, .02) for sx in S for sy in S]
    elif sk == 'beam':
        m.box((0, 0, -.18), (w, d, .36), 'Cloth', lin(244, 206, 150), .10); m.box((0, 0, -.44), (w * .7, d - .1, .2), 'Panel', BLUE, .04); [line_(m, 0, s * (d / 2 - .8), w * .86, .14, .008, RED) for s in S]; [m.box((s * .0, y0, (low - .5) / 2), (.34, .34, -low - .5), 'Panel', cl(BLUE, .8), .05) for s in (0,) for y0 in (-d / 2 + .9, d / 2 - .9)]
    elif sk == 'ring':
        m.box((0, 0, -.2), (w, d, .4), 'Cloth', cl(WHITE, .92), .08); decal(m, 'top', (0, 0, .008), w * .97, d * .97, 'ring'); m.box((0, 0, -h / 2 - .1), (w - .3, d - .3, h - .3), 'Cloth', NAVY, .06); decal(m, 'front', (0, -d / 2 + .13, -h / 2 - .15), w - .6, 1.75, 'apron'); legs(m, 'plates', w, d, -h, low, rnd, 1.8)
    elif sk == 'post':
        c = RED if (b['x'] > 78) == (b['z'] > 57) else BLUE; m.lathe((0, 0, -h), [(.40, 0), (.40, .1), (.20, .16), (.20, h - .1), (.0, h)], 'Steel', STEELC, 16); [m.box((0, 0, -h + z), (.62, .62, .34), 'Cloth', c, .12) for z in (.7, 1.2, 1.7)]
    elif sk == 'rope':
        q = Vector((w / 2, 0, 0)) if w > d else Vector((0, d / 2, 0)); q = q + q.normalized() * .32
        for z, c in ((-1.25, RED), (-.7, WHITE), (-.15, BLUE)): m.tube([Vector((0, 0, z)) - q, Vector((0, 0, z - .05)), Vector((0, 0, z)) + q], .055, 'Cloth', c, 8)
    elif sk == 'bridge':
        [m.box((-w / 2 + w * (j + .5) / 9, 0, -h / 2), (w / 9 - .06, d - .3, h * .7), 'Wood', WOODL if j % 2 else WOODM, .05) for j in range(9)]; [m.tube([(-w / 2, s * d * .46, -.1), (w / 2, s * d * .46, -.1)], .09, 'Cloth', RED, 8) for s in S]; decal(m, 'top', (0, 0, .012), 2.8, 1.7, 'arrow', 180)
    elif sk == 'tiles':
        m.box((0, 0, -h / 2), (w, d, h), 'Tile', (1, 1, 1), .06, den=.30); m.grid((-w / 2 + .3, -d / 2 + .3, .006), (w - .6, 0, 0), (0, d - .6, 0), 1, 1, 'DineTile', (.86, 1.0, 1.06), ((w - .6) * .5, (d - .6) * .5)); m.box((0, 0, -.06), (w + .12, d + .12, .11), 'Plain', cl(TEALC, 1.1), .04); m.box((0, 0, (low - h) / 2), (w - .5, d - .5, -low - h), 'DineTile', cl(SKYB, 1.2), .05, den=.5)
    elif sk == 'float':
        [m.box((0, (j - 1) * d / 3, -h / 2), (w, d / 3 - .02, h), 'Cloth', (GLD, WHITE, GLD)[j], .16) for j in range(3)]; [m.box((s * w * .36, 0, -h / 2), (.16, d + .05, h * .9), 'Plain', ORG, .05) for s in S]; decal(m, 'top', (0, 0, .006), .8, .8, 'star')
    elif sk == 'lane':
        m.box((0, 0, -h / 2), (w, d, h), 'Cloth', RED, .20); m.box((0, 0, -.01), (w - .5, d - .5, .04), 'Cloth', WHITE, .015); decal(m, 'top', (0, 0, .013), 2.0, 1.25, 'arrow', 90); ring(m, (0, 0, -h * .75), w * .56, .20, 'Shiny', WHITE, n=36, k=10); [ring(m, (0, 0, -h * .75), w * .56, .212, 'Shiny', RED, 'z', 6, 10, a, a + .5) for a in (0, 1.57, 3.14, 4.71)]
    elif sk == 'board':
        m.box((0, 0, -.12), (w, d, .24), 'Plain', cl(TEALC, 1.2), .08); m.box((0, 0, 0), (w - .3, d - .3, .02), 'Rubber', cl(SKYB, .9), .005); decal(m, 'top', (0, .5, .014), 2.0, 2.0, 'pad'); decal(m, 'top', (0, -1.5, .014), 1.9, .55, 'dive'); [m.tube([(s * .9 + .2 * math.cos(t), -1.6 + .2 * math.sin(t), -.24 - .5 * t / 19) for t in np.linspace(0, 19, 44)], .05, 'Steel', GLD, 6) for s in S]
    elif sk == 'step': m.box((0, 0, -h / 2), (w, d, h), 'Tile', (1, 1, 1), .05, den=.4)
    elif sk == 'badminton':
        m.box((0, 0, -.2), (w, d, .4), 'Rubber', cl(GRN, .85), .06); m.box((0, 0, 0), (w - .3, d - .3, .012), 'Rubber', cl(GRN, 1.12), .003); [line_(m, 0, s * k, w - .9, .09, .012) for s in S for k in (d / 2 - .45, d / 2 - 1.1)]; [line_(m, x, 0, .09, d - .9, .012) for x in (-w / 2 + .45, w / 2 - .45, -w * .2, w * .2)]
        m.box((0, 0, -h / 2 - .2), (w - .5, d - .5, h - .4), 'Plain', cl(GRN, .45), .05); decal(m, 'front', (0, -d / 2 + .24, -h / 2 - .2), 4.2, 1.1, 'sign5'); legs(m, 'tubes', w, d, -h, low, rnd, 1.5)
    elif sk == 'net':
        D = d; m.grid((0, -D / 2, -h), (0, D, 0), (0, 0, h), 1, 1, 'GymPrint', (1, 1, 1), (reg('net')[2], reg('net')[3]), reg('net')[:2]); m.grid((0, D / 2, -h), (0, -D, 0), (0, 0, h), 1, 1, 'GymPrint', (1, 1, 1), (reg('net')[2], reg('net')[3]), reg('net')[:2]); m.box((0, 0, -.06), (.09, D, .14), 'Cloth', WHITE, .03)
        [m.lathe((0, s * D / 2, -h), [(.32, 0), (.32, .12), (.08, .16), (.08, h + .1), (0, h + .16)], 'Steel', cl(GLD, .9), 14) for s in S]
    elif sk == 'chair':
        m.box((0, 0, -h / 2), (w, d, h * .8), 'Cloth', RED, .14); m.box((0, d / 2 - .1, .55), (w, .18, 1.3), 'Cloth', RED, .08); [m.box((s * (w / 2 - .08), 0, .25), (.12, d * .8, .10), 'Wood', WOODL, .03) for s in S]
        [m.tube([(sx * w * .42, sy * d * .42, -.4), (sx * w * .8, sy * d * .9, low)], .11, 'Panel', cl(WHITE, .9), 10) for sx in S for sy in S]; [m.box((0, -d * (.43 + .47 * k / 12) - .06, -.6 - (-.6 - low) * k / 12), (w * (.86 + .7 * k / 12), .10, .12), 'Panel', cl(WHITE, .85), .03) for k in range(1, 12)]
    elif sk in ('corner', 'stand'):
        m.box((0, 0, -.14), (w, d, .28), 'Wood', WOODL, .06); n = round(d / .55); [m.box((0, -d / 2 + d * (j + .5) / n, .0), (w - .16, d / n - .07, .05), 'Court', cl((1, .93, .86), rnd.uniform(.84, 1.12)), .015, den=.22) for j in range(n)]; line_(m, 0, -d / 2 + .32, w - .3, .16, .024, GLD); line_(m, 0, d / 2 - .32, w - .3, .16, .024, GLD)
        for k in range(3): z = -.28 - .55 * k; m.box((0, -d / 2 - .0 + .15 - .42 * 0, z - .26), (w - .2 - .2 * k, .12, .46), 'Plain', (VIO, cl(VIO, .8), cl(VIO, .62))[k], .03); q = max(2, round(w / 1.1)); [m.box((-w / 2 + .3 + (w - .6) * (i2 + .5) / q, -d / 2 + .05, z - .2), ((w - .6) / q - .18, .22, .26), 'Shiny', (GLD, ORG, WHITE)[(i2 + k) % 3], .07) for i2 in range(q)]
        m.box((0, .1, -1.05), (w - .6, d - .5, 1.5), 'Plain', cl(VIO, .4), .04)
        for x in ((-w / 2 + .7, w / 2 - .7) if w < 10 else (-w / 2 + .7, 0, w / 2 - .7)): [m.box((x, s * (d / 2 - .9), (low - 1.8) / 2), (.26, .26, -low - 1.8), 'Steel', cl(STEELC, .8), .03) for s in S]; m.tube([(x, -d / 2 + .9, -2.2), (x, d / 2 - .9, low + 1)], .08, 'Steel', cl(STEELC, .8), 6)
    elif sk == 'trampoline':
        m.box((0, 0, -.06), (w - .7, d - .7, .08), 'Rubber', INKC, .02); rim(m, w, d, .06, .55, .36, BLUE, 'Cloth'); decal(m, 'top', (0, 0, .0), 4.2, 4.2, 'pad'); [m.tube([(sx * (w / 2 - .3), sy * (d / 2 - .3), -.2), (sx * (w / 2 + .2), sy * (d / 2 + .1), low)], .16, 'Steel', GLD, 10) for sx in S for sy in S]
    else: raise SystemExit('no model for ' + sk)
    m.build(False)

# ================================================================ opponents. purple and angry, so they are read at once
def angry(m, x, y, z, k=1.0, look=0.):
    for s in S:
        m.ball((x + s * .17 * k, y, z), (.13 * k, .06 * k, .16 * k), 'Shiny', WHITE, 14); m.ball((x + s * .15 * k + look, y - .045 * k, z - .02 * k), (.065 * k, .03 * k, .09 * k), 'Shiny', INKC, 10); m.box((x + s * .17 * k, y - .06 * k, z + .15 * k), (.28 * k, .06 * k, .075 * k), 'Plain', INKC, .02, (0, -s * .42, 0))
def foes():
    # the crab: a leather ball that grew legs. the shell is a cushion, so it looks like something you can jump on
    m = Mesh('Crab_Body'); soft(m, (0, 0, .56), (.72, .58, .34), 'Shiny', EVIL, .8, 28); soft(m, (0, .02, .74), (.56, .46, .22), 'Cloth', cl(EVIL, 1.25), .8, 24); [m.tube([(.52 * math.sin(a), .05 + .45 * math.cos(a) * .0 + (.44 * math.cos(a)), .80), (0, .03, .975)], .022, 'Plain', WHITE, 5) for a in np.linspace(0, 2 * PI, 7)[:-1]]
    [m.tube([(s * .20, -.42, .74), (s * .23, -.52, 1.0)], .05, 'Shiny', EVIL, 8) for s in S]; angry(m, 0, -.56, 1.08, 1.12); m.tube([(-.2, -.585, .56), (-.1, -.605, .50), (0, -.612, .53), (.1, -.605, .50), (.2, -.585, .56)], .025, 'Plain', INKC, 6); m.build(False)
    m = Mesh('Crab_Leg'); [m.tube([(.5, y0, .45), (.86, y0 * 1.3, .52), (1.0, y0 * 1.45, .06)], [.085, .075, .04], 'Shiny', EVILD, 8) for y0 in (-.22, .06, .34)]; m.build(False)
    m = Mesh('Crab_Claw', (.62, -.3, .62)); m.tube([(.62, -.30, .62), (.92, -.52, .72)], .08, 'Shiny', EVIL, 8); soft(m, (1.02, -.66, .84), (.26, .24, .28), 'Shiny', PINK, .85, 18); m.ball((.84, -.76, .92), (.11, .12, .15), 'Shiny', PINK, 12); m.build(False)
    m = Mesh('RollBall'); bball(m, (0, 0, 0), 1.0, 40); m.build(False)
    # the ball machine
    m = Mesh('Gun_Body'); m.box((0, 0, .48), (1.3, 1.0, .82), 'Panel', cl(TEALC, 1.1), .14); m.lathe((0, .06, .88), [(.34, 0), (.62, .34), (.66, .36), (.60, .38), (.34, .10), (0, .08)], 'Shiny', cl(ORG, 1.0), 26); [m.ball((.24 * math.cos(a), .06 + .24 * math.sin(a), 1.10), .17, 'Shiny', lin(214, 236, 70), 12) for a in (0, 1.3, 2.6, 3.9, 5.2)]; m.ball((0, .06, 1.22), .17, 'Shiny', lin(214, 236, 70), 12)
    [m.lathe((s * .66, y0, .2), [(0, -.07), (.2, -.07), (.22, 0), (.2, .07), (0, .07)], 'Rubber', INKC, 16, (1, 0, 0)) for s in S for y0 in (-.3, .3)]; angry(m, 0, -.50, .72, 1.0); m.build(False)
    m = Mesh('Gun_Barrel', (0, -.45, .42)); m.lathe((0, -.45, .42), [(.17, 0), (.20, .42), (.26, .46), (.26, .56), (.19, .56), (.17, .2), (0, .2)], 'Steel', cl(STEELC, .9), 22, (0, -1, 0)); m.build(False)
    m = Mesh('Shot'); m.ball((0, 0, 0), .30, 'Shiny', lin(214, 236, 70), 20); [ring(m, (0, s * .16, 0), .262, .022, 'Plain', WHITE, 'y', 22, 6) for s in S]; m.build(False)
    # the kettlebell bull
    m = Mesh('Bull_Body'); m.lathe((0, 0, .16), [(0, 0), (.42, 0), (.60, .10), (.72, .36), (.66, .66), (.44, .86), (.24, .92)], 'Shiny', cl(EVILD, .9), 32); m.lathe((0, 0, .30), [(.665, 0), (.735, .20), (.725, .28)], 'Shiny', GLD, 32); m.tube([(-.30, 0, .96), (-.40, 0, 1.22), (-.24, 0, 1.46), (.24, 0, 1.46), (.40, 0, 1.22), (.30, 0, .96)], .10, 'Steel', cl(STEELC, .7), 12)
    angry(m, 0, -.69, .74, 1.15); m.ball((0, -.72, .44), (.26, .12, .16), 'Shiny', PINK, 16); [m.ball((s * .09, -.83, .46), (.035, .02, .045), 'Plain', INKC, 8) for s in S]; ring(m, (0, -.84, .34), .09, .022, 'Brass', GOLD, 'y', 16, 6)
    [m.tube([(s * .48, -.1, .92), (s * .74, -.14, 1.02), (s * .84, -.18, 1.28)], [.11, .09, .015], 'Shiny', WHITE, 10) for s in S]; [m.ball((s * .34, y0, .12), (.17, .20, .13), 'Shiny', INKC, 10) for s in S for y0 in (-.24, .26)]; m.build(False)
    m = Mesh('BullDizzy'); [(m.slab([(.62 * math.cos(a) + (.13 if k % 2 == 0 else .055) * math.sin(k * PI / 5), 1.75 + (.13 if k % 2 == 0 else .055) * math.cos(k * PI / 5)) for k in range(10)][::-1], .62 * math.sin(a) - .03, .62 * math.sin(a) + .03, 'Glow', GLD, bev=.01)) for a in (0, 2.09, 4.19)]; m.build(False)
    # the face on the great wave, about nine units wide
    m = Mesh('WaveFace'); [(m.ball((s * 2.3, -.2, 1.6), (1.5, .55, 1.9), 'Shiny', WHITE, 26), m.ball((s * 1.9, -.62, 1.3), (.72, .30, 1.0), 'Shiny', INKC, 20), m.ball((s * 1.62, -.90, 1.85), (.22, .08, .3), 'Glow', (1, 1, 1), 10), m.box((s * 2.3, -.75, 3.5), (3.3, .5, .75), 'Plain', INKC, .25, (0, -s * .42, 0))) for s in S]
    m.ball((0, -.1, -2.5), (3.1, .5, 1.5), 'Plain', INKC, 28); [m.lathe((x, -.42, z), [(.42, 0), (0, -1.1 * q)], 'Shiny', WHITE, 12) for x, z, q in ((-2.0, -1.5, 1), (-.7, -1.2, 1), (.7, -1.2, 1), (2.0, -1.5, 1), (-1.3, -3.7, -1), (0, -3.95, -1), (1.3, -3.7, -1))]; m.ball((.2, -.42, -3.2), (1.5, .3, .7), 'Shiny', PINK, 18); m.build(False)
    # the boxing glove on its spring
    m = Mesh('Glove_Base'); m.box((0, .35, .8), (1.0, .8, 1.0), 'Panel', RED, .12); decal(m, 'top', (0, .35, 1.305), .8, .6, 'caution'); m.box((0, .35, .16), (1.2, 1.0, .32), 'Panel', INKC, .05); m.lathe((0, -.05, .86), [(.34, 0), (.38, .08), (.28, .10), (0, .10)], 'Steel', STEELC, 22, (0, -1, 0)); m.build(False)
    m = Mesh('Glove_Spring'); m.tube([(.20 * math.cos(t), -t / 50.3, .20 * math.sin(t)) for t in np.linspace(0, 50.26, 128)], .045, 'Steel', cl(STEELC, 1.2), 6); m.build(False)      # one unit long, stretched by the game
    m = Mesh('Glove_Fist'); m.lathe((0, 0, 0), [(0, 0), (.30, 0), (.34, .05), (.34, .30), (.28, .34)], 'Cloth', WHITE, 22, (0, -1, 0)); soft(m, (0, -.66, .02), (.50, .46, .44), 'Shiny', RED, .85, 26); soft(m, (.42, -.48, .02), (.16, .28, .18), 'Shiny', cl(RED, .9), .9, 14); decal(m, 'top', (0, -.66, .463), .4, .4, 'star'); m.build(False)

# ================================================================ things to pick up, swing on and jump through
def star5(r, k=.46): return [((r if i % 2 == 0 else r * k) * math.sin(i * PI / 5), (r if i % 2 == 0 else r * k) * math.cos(i * PI / 5)) for i in range(10)]
def things():
    m = Mesh('Medal'); m.lathe((0, .05, 0), [(0, 0), (.27, 0), (.30, -.02), (.33, .01), (.33, .08), (.30, .11), (.27, .09), (0, .09)], 'Shiny', lin(255, 196, 40), 26, (0, -1, 0)); [m.slab([(a, b) for a, b in star5(.19)][::-1], -.075, 0, 'Shiny', lin(255, 232, 140), bev=.02) or m.xf.append(lambda p: (-p[0], -p[1], p[2])) for _ in S]; m.xf.clear(); [m.box((s * .09, 0, .40), (.13, .035, .26), 'Cloth', q, .01, (0, s * .35, 0)) for s, q in ((-1, RED), (1, WHITE))]; m.build(False)
    m = Mesh('Star'); [m.slab([(a, b) for a, b in star5(.62, .52)][::-1], -.17, 0, 'Shiny', lin(64, 210, 110), bev=.14) or m.xf.append(lambda p: (-p[0], -p[1], p[2])) for _ in S]; m.xf.clear(); [m.ball((s * .13, q * .17, .04), (.045, .03, .10), 'Shiny', INKC, 10) for s in S for q in S]; m.build(False)
    for n, c in (('FlagOff', cl(EVIL, .8)), ('FlagOn', ORG)):
        m = Mesh(n, (0, 0, 2.55)); w = lambda q, a, b: q + Vector((0, .13 * math.sin(a * 6) * a, -.10 * a * a)); m.grid((.06, 0, 2.0), (1.35, 0, 0), (0, 0, .95), 10, 4, 'Cloth', c, fn=w); m.grid((.06, .012, 2.95), (1.35, 0, 0), (0, 0, -.95), 10, 4, 'Cloth', c, fn=lambda q, a, b: q + Vector((0, .13 * math.sin(a * 6) * a, -.10 * a * a))); decal(m, 'front', (.70, -.02, 2.46), .62, .62, 'star' if n == 'FlagOn' else 'face', n=5, fn=lambda q, a, b: q + Vector((0, .13 * math.sin((q[0] - .06) / 1.35 * 6) * (q[0] - .06) / 1.35, -.10 * ((q[0] - .06) / 1.35) ** 2))); m.build(False)['flat'] = True
    m = Mesh('Pole'); m.lathe((0, 0, 0), [(0, 0), (.42, 0), (.46, .06), (.42, .13), (.16, .16), (.05, .20), (.05, 3.05), (0, 3.05)], 'Steel', WHITE, 22); bball(m, (0, 0, 3.16), .16, 16); m.lathe((0, 0, .0), [(.47, .03), (.475, .09)], 'Shiny', RED, 22); m.build(False)
    m = Mesh('Bar'); m.tube([(-2.05, 0, 0), (2.05, 0, 0)], .07, 'Steel', cl(WHITE, .95), 14); m.tube([(-1.5, 0, 0), (1.5, 0, 0)], .085, 'Cloth', ORG, 14)
    for s in S: m.lathe((s * 2.05, 0, -13), [(.16, 0), (.16, 11.2), (.10, 11.3), (.10, 13.1), (0, 13.16)], 'Panel', cl(BLUE, 1.0), 14); m.tube([(s * 2.05, 0, -1.6), (s * 2.05, 2.2, -13)], .05, 'Steel', STEELC, 6)
    m.build(False)
    def hoop(name, r, bw, bh, big):
        m = Mesh(name); ring(m, (0, 0, 0), r, .085 * (1.5 if big else 1), 'Shiny', ORG, n=40, k=10); n = 14
        for i in range(n):
            a = 2 * PI * i / n
            for s in S: m.tube([(r * k * math.cos(a + s * t), r * k * math.sin(a + s * t), -z) for t, k, z in ((0, .98, .05), (.22, .84, .45 * r), (.44, .72, .85 * r), (.60, .68, 1.15 * r))], .022 * (1.6 if big else 1), 'Cloth', WHITE, 4, False)
        y = r + .35; m.box((0, y - .15, 0), (.5, .5, .12), 'Steel', ORG, .03); m.box((0, y + .10, bh * .36), (bw, .14, bh), 'Plain', WHITE, .05); m.grid((-bw / 2 + .1, y + .015, bh * .36 - bh / 2 + .1), (bw - .2, 0, 0), (0, 0, bh - .2), 10, 6, 'Plain', (1, 1, 1)); rim2 = [((0, y - .0, bh * .36 + s * (bh / 2 - .07)), (bw, .16, .14)) for s in S] + [((s * (bw / 2 - .07), y, bh * .36), (.14, .16, bh)) for s in S]; [m.box(c, q, 'Plain', RED, .03) for c, q in rim2]
        if big: decal(m, 'front', (0, y - .0, bh * .66), bw * .84, bw * .84 * 180 / 1280, 'big')
        k = bw * .22; [m.box((s * k, y + .01, k * .95), (.09, .06, k * 1.5), 'Plain', ORG, .01) for s in S]; [m.box((0, y + .01, k * .95 + s * k * .75), (2 * k, .06, .09), 'Plain', ORG, .01) for s in S]; return m, y
    m, y = hoop('Hoop', 1.15, 3.3, 2.2, False); m.tube([(0, y + .2, .6), (0, y + 1.3, .2), (0, y + 1.5, -1.2), (0, y + 1.5, -16)], .17, 'Panel', BLUE, 12); m.build(False)
    m, y = hoop('HoopHang', 1.15, 3.3, 2.2, False); [m.tube([(s * 1.3, y + .1, 1.8), (s * 1.3, y + .1, 26)], .06, 'Steel', STEELC, 6) for s in S]; m.build(False)      # hung from the roof, so no pole stands in the court below
    m, y = hoop('GrandHoop', 2.5, 12.0, 6.6, True); [m.tube([(s * 3, y + .2, 2.2), (s * 3, y + 12, 1.0)], .35, 'Panel', BLUE, 12) for s in S]; [m.tube([(s * 3, y + .3, 5), (s * 3, y + 9, 1.4)], .16, 'Steel', STEELC, 8) for s in S]; [bball(m, (s * 6.5, y, 5.9), .8, 24) for s in S]; m.build(False)
    m = Mesh('Fan_Case'); ring(m, (0, 0, 0), 1.75, .16, 'Panel', ORG, n=40, k=10); ring(m, (0, 0, -.7), 1.7, .13, 'Panel', ORG, n=40, k=8); m.lathe((0, 0, -.7), [(1.72, 0), (1.76, .35), (1.72, .7)], 'Panel', cl(TEALC, 1.1), 40); [ring(m, (0, 0, .02), r, .025, 'Steel', WHITE, n=36, k=5) for r in (.45, .85, 1.25)]; [m.tube([(0, 0, .03), (1.72 * math.cos(a), 1.72 * math.sin(a), .02)], .025, 'Steel', WHITE, 5) for a in np.linspace(0, 2 * PI, 13)[:-1]]; m.lathe((0, 0, -7), [(1.3, 0), (.5, 1.2), (.4, 6.0), (.9, 6.4)], 'Panel', STEELC, 18); m.build(False)
    m = Mesh('Fan_Blade', (0, 0, -.3)); m.lathe((0, 0, -.4), [(0, 0), (.26, 0), (.28, .2), (0, .26)], 'Shiny', GLD, 18)
    for k in range(4): a = k * PI / 2; m.xf.append(place((0, 0, -.3), a)); m.grid((.2, -.30, -.10), (1.35, -.12, 0), (0, .60, .22), 4, 3, 'Shiny', WHITE); m.grid((.2, .30, .115), (1.35, .12, .0), (0, -.60, -.22), 4, 3, 'Shiny', cl(WHITE, .8)); m.xf.pop()
    m.build(False)
    def shuttle(m, k, up, open_=1.0, a0=0, a1=2 * PI):
        n = 14
        for i in range(n):
            a = a0 + (a1 - a0) * i / n; f = lambda t, w, z: ((.20 + .58 * t * open_) * k * math.cos(a + w), (.20 + .58 * t * open_) * k * math.sin(a + w), up * z * k); m.add([f(0, -.10, .0), f(0, .10, .0), f(.55, .20, .62), f(1, .17, 1.05), f(1.03, 0, 1.12), f(1, -.17, 1.05), f(.55, -.20, .62)], [[0, 1, 2, 3, 4, 5, 6], [6, 5, 4, 3, 2, 1, 0]], [[(0, 0)] * 7] * 2, 'Cloth', cl(WHITE, 1.04)); m.tube([f(0, 0, 0), f(1.0, 0, 1.08)], .016 * k, 'Plain', cl(GLD, .9), 5)
        [ring(m, (0, 0, up * z * k), (.20 + .58 * t * open_) * k + .012, .018 * k, 'Cloth', GRN, n=30, k=6) for t, z in ((.34, .40), (.62, .70))]
    m = Mesh('Shuttle'); shuttle(m, 1.0, 1); m.ball((0, 0, -.02), (.25, .25, .28), 'Cloth', WHITE, 20); m.lathe((0, 0, -.02), [(.258, -.04), (.262, .06)], 'Cloth', GRN, 22); m.build(False)['flat'] = True
    m = Mesh('SkirtOut'); shuttle(m, .95, -1, 1.0); m.build(False)['flat'] = True                    # worn round the waist, feathers down; spreads open when it carries the bear
    m = Mesh('CorkHat'); m.ball((0, 0, 0), (.30, .30, .26), 'Cloth', WHITE, 22, bot=-.2); m.lathe((0, 0, -.02), [(.302, -.03), (.312, .05), (.305, .07)], 'Cloth', GRN, 24); m.build(False)
    for k, n in enumerate(('Rabbit', 'Penguin', 'Panda', 'Hamster', 'Frog', 'Dog', 'Cat')): fan(n, k)
    m = Mesh('Dinghy'); ring(m, (0, 0, .15), 1.25, .36, 'Shiny', ORG, n=36, k=12); [ring(m, (0, 0, .15), 1.25, .372, 'Shiny', WHITE, 'z', 5, 12, a, a + .42) for a in np.linspace(0, 2 * PI, 7)[:-1]]; m.lathe((0, 0, .06), [(0, 0), (1.2, 0)], 'Shiny', cl(ORG, .8), 30); m.build(False)
    m = Mesh('Bob0'); bball(m, (0, 0, 0), .42, 20); m.build(False); m = Mesh('Bob1'); ring(m, (0, 0, 0), .62, .22, 'Shiny', PINK, n=30, k=10); [ring(m, (0, 0, 0), .62, .23, 'Shiny', WHITE, 'z', 4, 10, a, a + .5) for a in (0, 2.1, 4.2)]; m.build(False)
    m = Mesh('Bob2'); m.lathe((0, 0, -.3), [(0, 0), (.24, .02), (.26, .7), (.14, .84), (.14, .96), (0, .98)], 'Shiny', SKYB, 16, (.5, .2, 1)); m.build(False); m = Mesh('Bob3'); m.box((0, 0, 0), (1.3, .8, .22), 'Cloth', GLD, .10, (.1, .2, .3)); m.build(False); m = Mesh('Bob4'); m.box((0, 0, -.05), (.7, .7, .06), 'Plain', ORG, .02, (.2, .1, 0)); m.lathe((0, 0, 0), [(.28, 0), (.17, .38), (.15, .42), (.05, .7), (0, .72)], 'Plain', ORG, 18, (.2, -.2, 1)); m.lathe((0, 0, 0), [(.235, .15), (.185, .32)], 'Plain', WHITE, 18, (.2, -.2, 1)); m.build(False)
FANS = {}
def fan(n, k):
    """a student of the dining hall as one cheering piece, arms up"""
    if not FANS:
        with bpy.data.libraries.load(os.path.abspath('Dine.blend')) as (a, b): b.objects = [q for q in a.objects if q.split('_')[0] in ('Rabbit', 'Penguin', 'Panda', 'Hamster', 'Frog', 'Dog', 'Cat') or q in ('FaceHappy', 'FaceShock')]
        for o in b.objects: FANS[o.name] = o
    m = Mesh(f'Cheer{k}'); head = FANS[n + '_Head'].location
    def put(src, at, R=Matrix.Identity(3), sx=1):
        o = FANS[src]; me = o.data; ul = me.uv_layers[0].data; tint = me.color_attributes['Tint'].data; names = [q.name.split('.')[0][3:] for q in me.materials]
        for f in me.polygons:
            v = [Vector((sx * p[0], p[1], p[2])) for p in (R @ me.vertices[i].co for i in f.vertices)]; uv = [tuple(ul[i].uv) for i in f.loop_indices]; col = [tuple(tint[i].color[:3]) for i in f.loop_indices]; b0 = len(m.v)
            m.v += [Vector(q) + Vector((sx * at[0], at[1], at[2])) for q in v]; idx = list(range(b0, b0 + len(v)))
            if sx < 0: idx, uv, col = idx[::-1], uv[::-1], col[::-1]
            m.f.append(idx); m.uv.append(uv); m.c.append(col); m.m.append(MI.index(names[f.material_index]))
    put(n + '_Body', FANS[n + '_Body'].location); put(n + '_Head', head); put('FaceHappy', head)
    for sx in S: put(n + '_Arm', FANS[n + '_Arm'].location, Matrix.Rotation(math.radians(158 if k % 2 else 140), 3, 'X') , sx); put(n + '_Leg', FANS[n + '_Leg'].location, sx=sx)
    o = m.build(False); bpy.context.view_layer.objects.active = o; me = o.data
    import bmesh; bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0004); bm.to_mesh(me); bm.free()

# ================================================================ the hall. three walls (nobody ever sees the fourth), daylight, a gallery for the audience and islands of gear in the fog
X0, X1, Z0, Z1, H = -96, 102, -62, 112, 40
def wall(m, a, b, yaw, rnd, kind):
    """a wall from a to b that looks inwards. lower part padded, then wood, then a band of tall windows"""
    L_ = (Vector(b) - Vector(a)).length; m.xf.append(place((*a, 0), yaw)); m.box((L_ / 2, .5, 13), (L_, .6, 30), 'Plaster', lin(250, 232, 198), .02, den=.08); m.box((L_ / 2, .5, 38), (L_, .6, 8), 'Plaster', lin(236, 210, 178), .02, den=.08); m.box((L_ / 2, .05, 12.3), (L_, .4, .5), 'Wood', WOODM, .08); m.box((L_ / 2, .05, 27.9), (L_, .7, .6), 'Wood', WOODM, .08); m.box((L_ / 2, .05, 1), (L_, .5, 3), 'Cloth', cl(BLUE, .7), .08)
    n = int(L_ // 4.4); q = L_ / n
    for i in range(n): c = (BLUE, cl(BLUE, 1.15), RED, BLUE, cl(BLUE, 1.15), GLD)[i % 6]; m.box((q * (i + .5), .02, 6.4), (q - .16, .5, 7.4), 'Cloth', cl(c, .9), .22)
    n = int(L_ // 13); q = L_ / n
    for i in range(n):
        x = q * (i + .5); w = q - 3.0; m.box((x, .22, 20.2), (w + .9, .5, 13.8), 'Wood', WOODL, .10); [m.grid((x - w / 2 + w * j / 3 + .1, -.06, 13.9), (w / 3 - .2, 0, 0), (0, 0, 12.6), 1, 1, 'DaySky', (1.25, 1.2, 1.1), (.32, .92), (((i * 3 + j) * .31) % 1, .06)) for j in range(3)]; [m.box((x, -.10, z), (w, .12, .18), 'Wood', WOODL, .03) for z in (17.9, 22.1)]
        if kind != 'plain' and i < n - 1: decal(m, 'front', (q * (i + 1), -.30, 19.4), 3.0, 5.6, f'banner{(i * 5 + (0 if kind == "north" else 3)) % 6}'); m.tube([(q * (i + 1) - 1.7, -.3, 22.3), (q * (i + 1) + 1.7, -.3, 22.3)], .08, 'Brass', GOLD, 8)
    m.xf.pop()
def hall():
    rnd = random.Random(5); w = Mesh('Walls'); wall(w, (X0, Z1), (X1, Z1), 0, rnd, 'north'); wall(w, (X0, Z0), (X0, Z1), PI / 2, rnd, 'west'); wall(w, (X1, Z1), (X1, Z0), -PI / 2, rnd, 'east'); w.build()
    for o in list(sc.objects):
        if o.name == 'Walls': o['flat'] = False
    # ---------------- the gallery behind the last run: three steps of seats, broken up by stairs, a band stand, banners and the score
    g = Mesh('Gallery'); y = 15.6; z = 98.6
    for a, b in ((-72, -46), (-41, -14), (-9, 18), (23, 49)):
        c = (a + b) / 2; L_ = b - a
        for k in range(3): g.box((c, z + 1.1 + 2.2 * k, y + .7 * k - .35), (L_, 2.2, .7), 'Wood', cl(WOODL, 1 - .08 * k), .05); n = int(L_ // 1.3); [g.box((a + L_ * (i + .5) / n, z + 1.75 + 2.2 * k, y + .7 * k + .30), (.95, .16, .6), 'Shiny', (VIO, ORG, GLD, TEALC)[(i // 5 + k) % 4], .10) for i in range(n)]
        g.box((c, z - .05, y + .2), (L_, .2, 1.0), 'Panel', cl(VIO, .9), .05); g.tube([(a, z - .05, y + 1.05), (b, z - .05, y + 1.05)], .10, 'Brass', GOLD, 8); [decal(g, 'front', (x, z - .17, y + .22), .72, .72, 'star') if i % 3 else decal(g, 'front', (x, z - .17, y + .22), 1.7, .76, 'arrow') for i, x in enumerate(np.arange(a + 1.8, b - 1, 3.2))]
        [g.box((x, z + 2, (y - 1.5) / 2 - .4), (.8, .8, y + .9), 'Plaster', lin(246, 220, 180), .06) for x in np.linspace(a + 2, b - 2, 4)]; g.box((c, z + 4.4, y - 1.2), (L_, 4.6, .5), 'Wood', WOODM, .05)
        [g.tube([(x, z, y - 1.0), (x, z - .0, y - 2.4), (x + 2.1, z + .1, y - 3.0), (x + 4.2, z, y - 2.4), (x + 4.2, z, y - 1.0)], .0001, 'Cloth', RED, 4) for x in ()]
    for x in np.arange(-70, 48, 5.2): n = 9; [g.slab([(x + 5.2 * i / n - .26, y - .55 - 1.1 * math.sin(PI * i / n)), (x + 5.2 * i / n + .26, y - .55 - 1.1 * math.sin(PI * i / n)), (x + 5.2 * i / n, y - 1.15 - 1.1 * math.sin(PI * i / n))][::-1], z - .22, z - .19, 'Cloth', (RED, GLD, SKYB, GRN)[i % 4], bev=.01) for i in range(1, n)]
    g.build()
    b = Mesh('Score'); b.box((-43.6, 101.6, 21.4), (4.0, .8, 7.6), 'Panel', INKC, .15); decal(b, 'front', (-43.6, 101.17, 21.4), 3.7, 6.9, 'banner1'); b.box((20.5, 103, 24.6), (15.6, 1.0, 4.8), 'Panel', INKC, .2); decal(b, 'front', (20.5, 102.46, 24.6), 14.8, 14.8 * 130 / 500, 'score'); [b.box((20.5 + s * 5, 103, 15), (.7, .7, 16), 'Panel', STEELC, .05) for s in S]; b.build()
    # ---------------- the pool: a tiled basin filled with fog. the game puts the surface in
    p = DATA['pools'][0]; x0, x1, y0, y1, t = min(p['x0'], p['x1']), max(p['x0'], p['x1']), p['z0'], p['z1'], 5.05; m = Mesh('Pool')
    for s in S: m.box(((x0 + x1) / 2, y0 if s < 0 else y1, t / 2 - .4), (x1 - x0 + 1.6, .9, t + .8), 'Tile', (1, 1, 1), .05, den=.18); m.box((x0 if s < 0 else x1, (y0 + y1) / 2, t / 2 - .4), (.9, y1 - y0 - .8, t + .8), 'Tile', (1, 1, 1), .05, den=.18); m.box(((x0 + x1) / 2, y0 if s < 0 else y1, t), (x1 - x0 + 2.0, 1.3, .22), 'Plain', WHITE, .08); m.box((x0 if s < 0 else x1, (y0 + y1) / 2, t), (1.3, y1 - y0 - 1.0, .22), 'Plain', WHITE, .08)
    decal(m, 'front', ((x0 + x1) / 2 + 12, y0 - .47, 2.9), 13, 13 * 130 / 500, 'sign4')
    for y in (-8, 9.4):          # lane ropes, away from the way through
        z = 57 + y; n = 78; [m.ball((x0 + 2 + (x1 - x0 - 4) * i / (n - 1), z, p['y'] + .10), (.34, .20, .20), 'Shiny', (RED, WHITE)[(i // 3) % 2], 8) for i in range(n)]
    for k in range(5): x = x0 + 8 + 11.5 * k; m.box((x, y1 + 1.6, 5.3), (1.7, 1.7, 1.4), 'Tile', (1, 1, 1), .06, den=.3); decal(m, 'front', (x, y1 + .74, 5.35), .9, .9, 'out' if k == 2 else 'star')
    m.build()
    # ---------------- signs at the start of each room, and small things on the platforms that nobody bumps into
    for k, (x, y, z, yaw) in enumerate(((-57.4, 2, -28.9, 0), (-1.8, 8, -31.8, 0), (73.9, 7.4, -31.4, 0), (72.2, 8, 63.7, 0), (62, 7.6, 61.7, 0), (9.6, 11, 79.6, 0), (-72.6, 12.6, 85.6, 0))):
        m = Mesh(f'Sign{k}'); m.xf.append(place((x, z, y), yaw)); w_ = 4.4 if k != 1 else 3.6; [m.tube([(s * w_ * .42, 0, -1.4), (s * w_ * .42, 0, 3.3)], .09, 'Steel', WHITE, 10) for s in S]; m.box((0, 0, 2.7), (w_, .22, w_ * .29), 'Plain', cl(WOODM, .8), .08); decal(m, 'front', (0, -.125, 2.7), w_ - .14, (w_ - .14) * 130 / 500, f'sign{k}'); [bball(m, (s * w_ * .42, 0, 3.45), .2, 14) for s in S] if k == 1 else None; m.xf.pop(); m.build()
    islands(rnd)

def islands(rnd):
    """big gear that sticks out of the fog where there is no way through. each one is a different sport, so the view keeps changing"""
    def isle(n, x, y, yaw=0., lean=0., side=0.): m = Mesh(n); m.xf.append(place((x, y, 0), yaw)); tilt(m, (0, 0, 0), Matrix.Rotation(lean, 3, 'X') @ Matrix.Rotation(side, 3, 'Y')); return m
    m = isle('IsleClimb', -62, -12, .25); m.slab([(-6, -1), (6, -1), (6.5, 9), (3, 13), (-2, 11), (-6.4, 12)], 0, 1.6, 'Plaster', lin(238, 206, 160), den=.2, bev=.3)
    for _ in range(64): x, z = rnd.uniform(-5.6, 5.8), rnd.uniform(0, 10.6); soft(m, (x, -.12, z), (rnd.uniform(.18, .42), .22, rnd.uniform(.16, .34)), 'Shiny', rnd.choice((RED, BLUE, GLD, GRN, PINK, VIO)), .8, 10)
    [m.box((x, .7, z), (3, 2.2, .24), 'Wood', WOODL, .05) for x, z in ((3.2, 12.9), (-4.2, 11.9))]; m.build()
    m = isle('IsleVault', -42, -16, -.2); w0 = 6.2
    for k in range(6): h = 1.25; ww = w0 - .42 * k; m.box((rnd.uniform(-.12, .12), 0, -.6 + h * (k + .5)), (ww, 3.4 - .24 * k, h - .07), 'Wood', cl(WOODL, rnd.uniform(.88, 1.08)), .07, (0, 0, rnd.uniform(-.06, .06))); decal(m, 'front', (0, -1.72 + .12 * k, -.6 + h * (k + .5)), 1.5, .95, f'box{k % 4 + 1}')
    m.box((0, 0, 7.15), (3.6, 2.4, .5), 'Cloth', RED, .2); m.build()
    m = isle('IsleCart', -24, -14, .35, .10); m.box((0, 0, 1.9), (6.4, 4.2, .2), 'Panel', STEELC, .04); [m.tube([(sx * 3.1, sy * 2.0, -1), (sx * 3.1, sy * 2.0, 4.6)], .12, 'Steel', GLD, 8) for sx in S for sy in S]; [m.tube([(-3.1, sy * 2.0, z), (3.1, sy * 2.0, z)], .06, 'Steel', GLD, 6) for sy in S for z in (2.6, 3.3, 4.0, 4.6)]; [m.tube([(sx * 3.1, -2.0, z), (sx * 3.1, 2.0, z)], .06, 'Steel', GLD, 6) for sx in S for z in (2.6, 3.3, 4.0, 4.6)]
    for _ in range(34): r = rnd.uniform(.5, .66); p_ = (rnd.uniform(-2.4, 2.4), rnd.uniform(-1.3, 1.3), rnd.uniform(2.6, 5.0)); bball(m, p_, r, 16, (rnd.uniform(0, 3), rnd.uniform(0, 3), 0)) if rnd.random() < .6 else m.ball(p_, r, 'Shiny', rnd.choice((WHITE, SKYB, GLD, PINK)), 14)
    m.build()
    m = isle('IsleTrophy', -3, -8, 0, .0, .08); m.box((0, 0, .6), (5.4, 5.4, 3.0), 'Wood', WOODM, .15); m.box((0, 0, 2.4), (4.4, 4.4, .8), 'Wood', cl(WOODM, .8), .1); m.lathe((0, 0, 2.8), [(0, 0), (1.5, 0), (1.5, .3), (.5, .7), (.35, 1.6), (.6, 2.1), (1.5, 2.9), (2.2, 4.4), (2.35, 6.2), (2.5, 6.3), (2.2, 6.3), (2.0, 4.4), (0, 3.2)], 'Brass', (1, .74, .26), 36); [m.tube([(s * 2.15, 0, 8.3), (s * 3.4, 0, 8.5), (s * 3.5, 0, 7.0), (s * 1.6, 0, 5.9)], .22, 'Brass', (1, .74, .26), 10) for s in S]; decal(m, 'front', (0, -2.72, .9), 3.2, 1.9, 'towel'); decal(m, 'front', (0, -2.21, 2.42), 2.0, .5, 'arrow'); m.build()
    m = isle('IsleTennis', 20, -13, -.3, -.10); m.box((0, 0, 3.2), (9.4, 5.4, .35), 'Rubber', cl(TEALC, .8), .06); rim(m, 9.44, 5.44, 3.42, .16, .10, WHITE); line_(m, 0, 0, 9.2, .10, 3.385); m.grid((0, -3.1, 3.4), (0, 6.2, 0), (0, 0, 1.0), 1, 1, 'GymPrint', (1, 1, 1), (reg('net')[2], reg('net')[3]), reg('net')[:2]); m.grid((0, 3.1, 3.4), (0, -6.2, 0), (0, 0, 1.0), 1, 1, 'GymPrint', (1, 1, 1), (reg('net')[2], reg('net')[3]), reg('net')[:2]); [m.box((sx * 3.6, sy * 2.0, 1), (.4, .4, 4.4), 'Panel', NAVY, .05) for sx in S for sy in S]
    for x, a, c in ((-2.6, .5, RED), (2.8, -.7, INKC)): tilt(m, (x, .3, 3.5), Matrix.Rotation(a, 3, 'Z')); m.lathe((0, 0, 0), [(0, 0), (1.05, 0), (1.05, .24), (0, .24)], 'Rubber', c, 28); m.box((0, -1.6, .12), (.42, 1.4, .3), 'Wood', WOODL, .1); m.xf.pop()
    m.ball((.9, -1.4, 3.75), .32, 'Shiny', WHITE, 14); m.build()
    m = isle('IsleRack', 40, -9, .15); [m.box((s * 4.4, 0, 3), (.5, 2.2, 8), 'Panel', RED, .06) for s in S]
    for z in (2.2, 4.4, 6.6):
        m.box((0, 0, z - .35), (8.6, 1.9, .24), 'Panel', INKC, .04)
        for i in range(4): x = -3.2 + 2.1 * i; c = (GLD, RED, BLUE, GRN)[(i + int(z)) % 4]; m.tube([(x, -.9, z + .3), (x, .9, z + .3)], .13, 'Steel', STEELC, 8); [m.lathe((x, s * .8, z + .3), [(0, -.28), (.62, -.28), (.68, 0), (.62, .28), (0, .28)], 'Rubber', c, 8, (0, 1, 0)) for s in S]
    m.build()
    m = isle('IsleHoop', 58, -15, -.5, .0, -.30); m.box((0, 2, .0), (4.4, 6, 2.0), 'Panel', BLUE, .3); m.tube([(0, 2.6, 1), (0, 1.6, 7), (0, -1.2, 9)], .4, 'Panel', BLUE, 12); m.box((0, -1.4, 9.6), (6, .3, 3.8), 'Shiny', WHITE, .06); [m.box((0, -1.42, 9.6 + s * 1.8), (6, .34, .24), 'Plain', RED, .03) for s in S]; ring(m, (0, -2.9, 8.4), 1.3, .12, 'Shiny', ORG, n=32); m.build()
    m = isle('IsleDojo', -52, 14, .1, .06); m.box((0, 0, 2.2), (12, 9, .9), 'Wood', WOODM, .08)
    for i in range(5):
        for j in range(4): m.box((-4.6 + 2.3 * i, -3.2 + 2.13 * j, 2.75), (2.24, 2.07, .22), 'Cloth', GRN if (i in (0, 4) or j in (0, 3)) else lin(238, 210, 130), .05)
    [m.box((sx * 4.8, sy * 3.4, .4), (.8, .8, 3.2), 'Wood', WOODM, .06) for sx in S for sy in S]; [m.tube([(x, 3.9, 2.6), (x, 3.9, 9.4)], .10, 'Wood', WOODL, 8) for x in (-4.6, 4.6)]; decal(m, 'front', (-3.2, 3.8, 6.9), 2.4, 4.5, 'banner0'); decal(m, 'front', (3.2, 3.8, 6.9), 2.4, 4.5, 'banner5'); m.build()
    m = isle('IsleHoops', -24, 12, 0); rn = random.Random(4)
    for k in range(9): ring(m, (0, 0, .4 + .7 * k), 3.0 - .16 * k, .24, 'Shiny', (RED, GLD, GRN, SKYB, VIO, ORG, PINK)[k % 7], n=36, k=8)
    [ring(m, (rn.uniform(-.4, .4), rn.uniform(-.4, .4), 6.6 + .4 * k), 1.6, .16, 'Shiny', (GLD, RED, SKYB)[k], n=30, k=8) for k in range(3)]; m.build()
    m = isle('IsleVolley', 6, 16, -.12, .0, .05); m.box((0, 0, 1.6), (16, 8, 1.2), 'Plain', cl(ORG, .8), .08); m.grid((-7.8, -3.8, 2.21), (15.6, 0, 0), (0, 7.6, 0), 1, 1, 'Court', (1, 1, 1), (2.4, 1.2)); [line_(m, x, 0, .12, 7.4, 2.22) for x in (-7.4, -2.6, 2.6, 7.4)]; [m.lathe((0, s * 4.2, 1), [(.24, 0), (.16, .4), (.16, 7), (0, 7.1)], 'Panel', RED, 14) for s in S]
    for s in S: m.grid((0, -s * 4.2, 5.2), (0, s * 8.4, 0), (0, 0, 2.4), 1, 1, 'GymPrint', (1, 1, 1), (reg('net')[2], reg('net')[3]), reg('net')[:2])
    legs(m, 'pole', 16, 8, 1.0, -1, rnd, 2); m.build()
    m = isle('IsleBags', 34, 14, .1); [m.tube([(s * 6, 0, -1), (s * 6, 0, 11)], .28, 'Steel', STEELC, 10) for s in S]; m.tube([(-6.3, 0, 11), (6.3, 0, 11)], .28, 'Steel', STEELC, 10)
    for x, c, L_ in ((-4, RED, 4.4), (-1.3, INKC, 5.2), (1.5, BLUE, 4.0), (4.2, RED, 5.0)): m.tube([(x, 0, 11), (x, 0, 9.4)], .06, 'Steel', STEELC, 6); m.lathe((x, 0, 9.4 - L_), [(0, 0), (.7, .1), (.8, .4), (.8, L_ - .3), (.6, L_), (0, L_)], 'Shiny', c, 20); m.lathe((x, 0, 9.4 - L_ * .5), [(.812, 0), (.812, .5)], 'Plain', GLD, 20)
    m.build()
    m = isle('IsleCones', 53, 12, .3); [(m.box((x, y, .4), (3.4, 3.4, .35), 'Plain', ORG, .1), m.lathe((x, y, .5), [(1.4, 0), (.3, h), (0, h + .05)], 'Plain', ORG, 26), [m.lathe((x, y, .5), [(1.4 - 1.1 * a + .015, h * a), (1.4 - 1.1 * b + .015, h * b)], 'Plain', WHITE, 26) for a, b in ((.28, .44), (.62, .74))]) for x, y, h in ((-2.4, 0, 5.4), (2.2, 1.0, 7.0), (.6, -3, 3.8))]; m.build()
    m = isle('IsleHorse', -70, 34, .5, .12); soft(m, (0, 0, 5.2), (4.6, 1.5, 1.4), 'Wood', WOODM, .5, 28); [ring(m, (x, 0, 6.5), .9, .17, 'Steel', WHITE, 'y', 20, 8, 0, PI) for x in (-1.4, 1.4)]; [m.tube([(sx * 3, sy * .8, 4.4), (sx * 3.8, sy * 1.8, -1)], .26, 'Panel', BLUE, 10) for sx in S for sy in S]; m.build()
    m = isle('IsleMats', -40, 36, -.15); k = 0
    for x, y, n in ((-3.4, 0, 9), (3.2, .5, 13), (0, -3.4, 5)):
        for i in range(n): m.box((x + rnd.uniform(-.2, .2), y + rnd.uniform(-.2, .2), -.4 + .62 * i), (5.6, 4, .58), 'Cloth', cl((RED, BLUE, GLD, GRN, VIO)[k % 5], .9), .16, (0, 0, rnd.uniform(-.1, .1))); k += 2
    m.build()
    m = isle('IsleRings', -12, 38, .0); [m.tube([(s * 5, 0, -1), (s * 5, 0, 12.6)], .30, 'Panel', RED, 12) for s in S]; m.tube([(-5.3, 0, 12.6), (5.3, 0, 12.6)], .26, 'Panel', RED, 10); [(m.tube([(x, 0, 12.6), (x, 0, 8.0)], .07, 'Cloth', WHITE, 6), ring(m, (x, 0, 7.2), .78, .14, 'Wood', WOODL, 'y', 28, 10)) for x in (-1.5, 1.5)]; m.box((0, 0, .7), (11, 5, 1.6), 'Cloth', BLUE, .3); m.box((0, 0, 1.55), (10, 4.2, .1), 'Cloth', cl(BLUE, 1.25), .04); m.build()
    m = isle('IsleBillboard', 40, 34, -.12, -.06, .05); [m.box((s * 5, .4, 4), (.6, .6, 11), 'Wood', WOODM, .06) for s in S]; m.box((0, 0, 7.2), (15.4, .5, 3.0), 'Wood', WOODM, .1); decal(m, 'front', (0, -.27, 7.2), 14.8, 14.8 * 180 / 1280, 'big'); [bball(m, (x, -.1, 9.4), .7, 18) for x in (-6, 6)]; m.build()
    m = isle('IsleSkate', 88, 20, -1.2); [m.box((s * 1.3, 0, 1.2), (.3, 1.2, 6), 'Steel', STEELC, .05) for s in S]; m.box((0, 0, 4.4), (5, 2.0, .4), 'Wood', WOODL, .1); m.build()

if __name__ == '__main__':
    random.seed(5); what = sys.argv[sys.argv.index('--') + 1]
    if what == 'kit':
        for i, b in enumerate(DATA['blocks']): platform(i, b)
        finish('GymKit')
    elif what == 'cast': foes(); things(); finish('GymCast')
    else: hall(); finish('GymHall')
