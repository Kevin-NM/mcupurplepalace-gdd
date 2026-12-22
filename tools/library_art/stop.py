# Level 15: the dorm bus stop at dusk (Stop.fbx) and the five buses with their faces, doors and drivers (Buses.fbx).
# blender -b -P stop.py -- stop|buses      writes the fbx into the current folder
# Blender x right, y away from the camera, z up = level (x, z, y). Buses drive toward +x, so the door side faces the camera; every bus is modelled with its door at x = 0.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from stop_map import uv as reg
S = (-1, 1)
WHITE = (.97, .95, .90); CREAMC = (1.0, .92, .74); INKC = (.07, .045, .07); CORAL = (.95, .36, .23); AMB = (1.0, .68, .20); YEL = (1.0, .80, .24); GREEN = (.08, .47, .34); DGREEN = (.04, .25, .22); TEAL = (.10, .52, .52)
STEELC = (.60, .58, .60); PURP = (.40, .22, .58); LIME = (.66, 1.0, .46); PINK = (.98, .48, .62); WOODL = (.86, .60, .36); WOODD = (.48, .28, .17); WARM = (1.0, .78, .42)
SIDES = dict(front=((1, 0, 0), (0, 0, 1)), right=((0, 1, 0), (0, 0, 1)), left=((0, -1, 0), (0, 0, 1)), top=((1, 0, 0), (0, 1, 0)))


def cl(c, k): return tuple(min(1, v * k) for v in c)
def decal(m, side, c, w, h, name, turn=0, col=(1, 1, 1), mat='StopPrint', crop=(0, 0, 1, 1), fn=None, n=1):
    u, v = (Vector(q) for q in SIDES[side]); u0, v0, du, dv = reg(name); a = math.radians(turn); u, v = u * math.cos(a) + v * math.sin(a), v * math.cos(a) - u * math.sin(a)
    m.grid(Vector(c) - u * w / 2 - v * h / 2, u * w, v * h, n, 1, mat, col, (du * (crop[2] - crop[0]), dv * (crop[3] - crop[1])), (u0 + du * crop[0], v0 + dv * crop[1]), fn)
def ring(m, c, r, t, mat, col, axis='z', n=28, k=8, a0=0, a1=2 * PI):
    f = dict(z=lambda a: (c[0] + r * math.cos(a), c[1] + r * math.sin(a), c[2]), y=lambda a: (c[0] + r * math.cos(a), c[1], c[2] + r * math.sin(a)), x=lambda a: (c[0], c[1] + r * math.cos(a), c[2] + r * math.sin(a)))[axis]
    m.tube([f(a0 + (a1 - a0) * i / n) for i in range(n + 1)], t, mat, col, k, False)
def shade(lo, hi, z0, z1): return lambda v: tuple(a + (b - a) * min(1, max(0, (v[2] - z0) / (z1 - z0))) for a, b in zip(lo, hi))
def still(m): return m.build(True)
def part(m): return m.build(False)
def paper(m): o = m.build(False); o['flat'] = 1; return o


def rr(hy, hz, r, k=5):
    """rounded rectangle in (y, z), counter-clockwise seen from +x"""
    r = min(r, hy * .98, hz * .98); return [(q * (hy - r) + r * math.cos(a), w * (hz - r) + r * math.sin(a)) for q, w, a0 in ((1, 1, 0), (-1, 1, PI / 2), (-1, -1, PI), (1, -1, 3 * PI / 2)) for a in np.linspace(a0, a0 + PI / 2, k)]


def shell(m, x0, x1, W, z0, z1, r, col, mat='Shiny', nose=.42, tail=.26, k=6):
    """a loaf: flat sides, soft corners, round ends"""
    st = [(x0 + tail * (1 - math.cos(t)), tail * (1 - math.sin(t))) for t in np.linspace(0, PI / 2, k)] + [(x, 0) for x in np.linspace(x0 + tail, x1 - nose, 8)[1:-1]] + [(x1 - nose + nose * math.sin(t), nose * (1 - math.cos(t))) for t in np.linspace(0, PI / 2, k)]
    zc = (z0 + z1) / 2; v = []; n = len(rr(1, 1, .1)); f = []
    for x, d in st: v += [(x, y, zc + z) for y, z in rr(W / 2 - d, (z1 - z0) / 2 - d, r)]
    for i in range(len(st) - 1):
        for j in range(n): f.append([i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j])
    f += [list(range(n))[::-1], [(len(st) - 1) * n + j for j in range(n)]]; f = [q[::-1] for q in f]
    # outward normals: test one side face
    a, b, c = (Vector(v[i]) for i in f[n // 8][:3]); ctr = (a + b + c) / 3
    if (b - a).cross(c - a).dot(ctr - Vector((ctr.x, 0, zc))) < 0: f = [q[::-1] for q in f]
    m.add(v, f, [[(v[i][0] * .4, v[i][2] * .4) for i in q] for q in f], mat, col)


def disc(m, c, r, col, mat='Plain', n=20, rz=None, y=0): m.add([(c[0] + r * math.cos(2 * PI * i / n), c[1], c[2] + (rz or r) * math.sin(2 * PI * i / n)) for i in range(n)], [list(range(n))], [[(0, 0)] * n], mat, col)
def leaf(m, c, r, n, seed, col, mat='Plain'):
    q = random.Random(seed)
    for i in range(n):
        a = q.uniform(0, 6.28); e = q.uniform(-.4, 1); d = r * .62; p = (c[0] + d * math.cos(a) * math.cos(e), c[1] + d * math.sin(a) * math.cos(e), c[2] + d * math.sin(e)); k = r * q.uniform(.42, .62)
        m.ball(p, (k, k, k * .86), mat, shade(cl(col, .55), cl(col, 1.18), p[2] - k, p[2] + k), 12)


# ================================================================ buses
EYES = (Vector((.74, -.67, 0)).normalized(), Vector((.80, .60, 0)).normalized())


def driver(k, x, y, z, s):
    """a paper driver in the front side window; the pivot is the chin so it can nod"""
    m = Mesh(f'Bus{k}_Driver', (x, y, z)); o = lambda dx, dz, rx, rz, c, d=0: disc(m, (x + dx * s, y - .004 * d, z + dz * s), rx * s, c, 'Plain', 22, rz * s)
    def eyes(dz, w, r=.055, d=3, up=0):
        for q in S: o(q * w, dz, r * 1.7, r * 1.9, WHITE, d); o(q * w + .02, dz + up, r, r * 1.15, INKC, d + 1); o(q * w + .035, dz + up + .02, r * .35, r * .35, WHITE, d + 2)
    if k == 0:      # seal with a cap and moustache
        o(0, .02, .34, .30, (.42, .52, .62), 1); eyes(.10, .13); o(-.10, -.09, .13, .10, (.86, .88, .90), 4); o(.10, -.09, .13, .10, (.86, .88, .90), 4); o(0, -.02, .06, .045, INKC, 5)
        for q in S: m.tube([(x + q * .12 * s, y - .03, z - .10 * s), (x + q * .38 * s, y - .03, z - .04 * s)], .010, 'Plain', INKC, 5)
        o(0, .30, .36, .10, (.12, .22, .42), 6); o(.02, .40, .26, .13, (.16, .28, .52), 7); o(.02, .33, .07, .07, AMB, 8)
    elif k == 1:    # chick, far too small for the wheel
        o(0, -.02, .30, .29, (1.0, .84, .26), 1); eyes(.05, .13, .05); m.add([(x - .07 * s, y - .03, z - .04 * s), (x + .07 * s, y - .03, z - .04 * s), (x, y - .03, z - .16 * s)][::-1], [[0, 1, 2]], [[(0, 0)] * 3], 'Plain', (.98, .48, .12)); o(-.02, .30, .05, .10, (1.0, .84, .26), 2); o(.06, .29, .04, .08, (1.0, .84, .26), 2)
    elif k == 2:    # dachshund
        for q in S: o(q * .33, -.04, .13, .28, (.38, .20, .12), 1)
        o(0, .05, .28, .29, (.62, .34, .18), 2); o(0, -.12, .20, .15, (.86, .60, .38), 3); eyes(.12, .12, d=4); o(0, -.05, .07, .05, INKC, 6); o(0, .33, .28, .07, (.10, .34, .36), 6); o(0, .39, .20, .10, (.12, .42, .44), 7)
    elif k == 3:    # the ghost, very sorry nobody wants a ride
        o(0, .04, .33, .34, (.86, .96, .84), 1)
        for q in (-.24, 0, .24): o(q, -.24, .10, .13, (.86, .96, .84), 1)
        for q in S: o(q * .12, .08, .055, .10, INKC, 3)
        o(0, -.12, .07, .10, INKC, 3); o(0, .38, .25, .07, (.28, .16, .42), 3); o(0, .44, .17, .10, (.34, .20, .50), 4)
    else:           # lion in a gold cap
        for i in range(10): a = i * PI / 5; o(.30 * math.cos(a), .02 + .28 * math.sin(a), .13, .13, (.80, .38, .12), 1)
        o(0, 0, .29, .27, (1.0, .76, .36), 2); eyes(.07, .12, d=3); o(0, -.10, .13, .09, (1.0, .92, .74), 4); o(0, -.05, .06, .045, INKC, 5); o(0, .29, .30, .08, (.62, .10, .14), 6); o(0, .36, .22, .11, (.76, .14, .18), 7); o(0, .32, .06, .06, YEL, 8)
    paper(m)


def wheel(k, i, x, y, r):
    m = Mesh(f'Bus{k}_Wheel{i}', (x, y, r)); m.lathe((x, y, r), [(0, -.02), (r * .60, -.03), (r * .92, -.02), (r, .05), (r, .26), (r * .9, .30), (0, .30)], 'Rubber', (.12, .10, .13), 26, (0, 1, 0)); m.lathe((x, y - .035, r), [(0, -.05), (r * .2, -.045), (r * .5, -.01), (r * .56, .02)], 'Steel', (.92, .88, .82), 20, (0, 1, 0))
    for q in range(6): a = q * PI / 3; m.ball((x + r * .36 * math.cos(a), y - .055, r + r * .36 * math.sin(a)), r * .06, 'Steel', (.55, .52, .52), 8)
    part(m)


def crowd(m, x, y, z, w, h, i, mat='StopLit'):
    a = (i * .213) % (1 - .19); decal(m, 'front', (x, y, z), w, h, 'crowd', 0, (1, 1, 1), mat, (a, 0, a + .19, 1))


def bus(k, L, W, H, col, low, side, trim, zf=.30, wr=.42, panes=4, led=0):
    x0, x1 = -(L - 1.55), 1.55; ys = -W / 2; m = Mesh(f'Bus{k}_Body'); zt = zf + H; dark = cl(col, .72); gh = k == 3
    shell(m, x0, x1, W, zf, zt, .34, lambda v: low if v[2] < zf + H * .40 else (cl(col, 1.12) if v[2] > zt - .2 else col), 'Shiny')
    m.box(((x0 + x1) / 2, 0, zf + .02), (L - .5, W * .92, .16), 'Rubber', INKC, .04)                                         # skirt
    wx = [-1.28, x0 + (.95 if L > 5 else .72)]
    for q in S:                                                                                                             # both long sides
        y = q * W / 2
        for x in wx: m.lathe((x, y - q * .03, wr), [(0, .035), (wr * 1.22, .035), (wr * 1.26, .0)], 'Rubber', (.10, .07, .10), 26, (0, q, 0))
    zw, hw = zf + H * .655, H * .315; w0, w1 = x0 + .34, -.74; pw = (w1 - w0) / panes                                        # window band
    m.box(((w0 + w1) / 2, ys - .005, zw), (w1 - w0 + .10, .05, hw + .14), 'Rubber', (.13, .09, .13), .02); m.box(((w0 + .9) / 2, -ys + .005, zw), (.9 - w0, .05, hw + .14), 'Rubber', (.13, .09, .13), .02)
    for i in range(panes):
        x = w0 + pw * (i + .5)
        if gh:
            m.box((x, ys - .028, zw), (pw - .10, .02, hw), 'Shiny', (.16, .08, .26), .008)
            for q in S: disc(m, (x + q * .13 + (.08 if i % 2 else -.06), ys - .042, zw + (.05 if i % 2 else -.04)), .055, LIME, 'Glow', 14, .085)
        else: crowd(m, x, ys - .034, zw, pw - .10, hw, i + k * 2)
        m.box((x, ys - .045, zw + hw * .22), (pw - .10, .012, .025), 'Steel', trim, .004)
    # stripe with the name, side display, door frame, lit doorway with two steps and a pole
    sw = min(w1 - w0 + .2, 3.6 if L > 5 else 2.0); decal(m, 'front', ((w0 + w1) / 2 + (.0 if L > 5 else .12), ys - .012, zf + H * .30), sw, sw * 160 / (512 if k == 1 else 768), f'side{k}')
    if L > 5: m.box((w1 - .95, ys - .03, zt - .24), (1.62, .07, .32), 'Rubber', INKC, .03); decal(m, 'front', (w1 - .95, ys - .068, zt - .24), 1.50, .28, f'led{led}', 0, (1, 1, 1), 'StopLit')
    dz0, dz1 = zf + .06, zf + H * .84; m.box((0, ys - .005, (dz0 + dz1) / 2), (1.26, .06, dz1 - dz0 + .12), 'Shiny', trim, .025)
    m.grid((-.55, ys - .038, dz0), (1.10, 0, 0), (0, 0, dz1 - dz0), 2, 5, 'Glow', (lambda v: tuple(a + (b - a) * min(1, max(0, (v[2] - dz0) / (dz1 - dz0))) for a, b in zip((.42, .16, .05), (.95, .60, .26)))) if not gh else (lambda v: (.05, .015, .09)))
    for i in range(2): m.box((0, ys - .05, dz0 + .10 + i * .24), (1.08 - i * .16, .05, .06), 'Rubber', (.32, .16, .10) if not gh else (.10, .04, .16), .012)
    m.tube([(.36, ys - .055, dz0 + .5), (.36, ys - .055, dz1)], .026, 'Brass', GOLD, 8)
    # driver's window
    dx, dw = 1.0, .56; m.box((dx, ys - .005, zw), (dw + .12, .05, hw + .14), 'Rubber', (.13, .09, .13), .02); m.box((dx, ys - .026, zw), (dw, .02, hw), 'Glow' if not gh else 'Shiny', (.62, .36, .16) if not gh else (.18, .10, .30), .006)
    # front: windscreen, display, mouth, plate, mirrors
    xf = x1 + .005; m.box((xf - .03, 0, zw), (.08, W * .80, hw + .10), 'Rubber', (.13, .09, .13), .03); m.box((xf + .002, 0, zw), (.05, W * .74, hw), 'Shiny' if gh else 'Glow', (.26, .14, .40) if gh else (.50, .42, .32), .02)
    m.box((xf - .02, 0, zt - .20), (.10, W * .66, .28), 'Rubber', INKC, .03); u0, v0, du, dv = reg(f'led{led}'); m.grid((xf + .034, -W * .30, zt - .32), (0, W * .60, 0), (0, 0, .24), 1, 1, 'StopLit', (1, 1, 1), (du, dv), (u0, v0))
    u0, v0, du, dv = reg('plate'); m.box((xf, 0, zf + .13), (.05, .62, .30), 'Rubber', INKC, .02); m.grid((xf + .03, -.26, zf + .01), (0, .52, 0), (0, 0, .26), 1, 1, 'StopPrint', (1, 1, 1), (du, dv), (u0, v0))
    zm = zf + H * .24; mouth = [(1.30, ys - .02, zm + .10), (1.46, ys + .10, zm + .03), (1.56, ys + .30, zm - .03), (1.585, 0, zm - .06), (1.56, -ys - .30, zm - .03)]
    if gh: mouth = [(x, y, 2 * zm - z + .02) for x, y, z in mouth]
    m.tube(mouth, .035, 'Rubber', INKC, 8)
    for q in S: m.tube([(1.38, q * W * .47, zt - .30), (1.72, q * (W / 2 + .10), zt - .18), (1.78, q * (W / 2 + .14), zt - .42)], .03, 'Rubber', INKC, 7); m.box((1.78, q * (W / 2 + .14), zt - .62), (.10, .22, .42), 'Shiny', trim, .05)
    # roof
    if L > 5: m.box((x0 + 1.7, 0, zt + .08), (1.7, W * .6, .22), 'Shiny', cl(col, 1.05), .07); [m.box((x0 + 1.1 + i * .24, -W * .3 - .006, zt + .09), (.13, .02, .10), 'Rubber', dark, .01) for i in range(6)]
    if gh:   # torn, dripping hem
        r = random.Random(5)
        for i in range(26):
            x = x0 + .3 + i * (L - .7) / 25; h = r.uniform(.10, .34)
            if min(abs(x - w) for w in wx) > .5: m.lathe((x, ys - .01, zf + .10), [(.10, .06), (.085, -h * .4), (.05, -h * .8), (0, -h)], 'Goo', (.46, .28, .66), 8)
    if k == 1: m.box((-.9, 0, zt + .12), (1.2, W * .7, .06), 'Steel', trim, .02); [m.box((-1.2 + i * .42, -.1 + .2 * (i % 2), zt + .30), (.38, .5, .30), 'Kraft', c, .04) for i, c in enumerate(((.80, .56, .34), CORAL, TEAL))]
    if k == 5:
        for x in np.linspace(x0 + .5, x1 - .4, 14): m.ball((x, ys + .16, zt - .055), .035, 'Brass', GOLD, 8)
        c = Vector((x1 - .30, 0, zt + .42)); m.lathe((c.x, 0, zt - .04), [(.18, 0), (.10, .08), (.06, .2)], 'Brass', GOLD, 14)
        pts = [(c.x + (.40 if i % 2 == 0 else .18) * math.sin(i * PI / 5), c.z + (.40 if i % 2 == 0 else .18) * math.cos(i * PI / 5)) for i in range(10)]; m.slab(pts, -.09, .09, 'Brass', (1.0, .74, .22), .5, .05)
    o = still(m) if False else part(m)
    # moving parts
    ez = zf + H * .30; er = .26 if k != 1 else .23
    for i, (q, g) in enumerate(zip((-1, 1), EYES)):
        c = Vector((x1 - .16, q * (W / 2 - .13), ez)); e = Mesh(f'Bus{k}_Eye{i}', tuple(c)); e.ball(c, er, 'Glow', (1.0, .86, .56) if not gh else (.62, 1.0, .42), 22); e.ball(c + g * er * .80 + Vector((0, 0, .01)), (er * .40, er * .40, er * .46), 'Shiny', INKC, 16); e.ball(c + g * er * 1.12 + Vector((.02, -.02, er * .20)), er * .11, 'Glow', (1, 1, 1), 8); part(e)
        t = Mesh(f'Bus{k}_Lid{i}', tuple(c)); t.ball(c, er * 1.09, 'Shiny', cl(col if k != 0 else low, 1.0), 22, bot=0); t.lathe(c, [(er * 1.06, -.012), (er * 1.13, 0), (er * 1.06, .012)], 'Shiny', dark, 22); part(t)
    for i, x in enumerate(wx): wheel(k, i, x, ys + .04, wr)
    for i, q in enumerate(S):   # door leaves, folded back to each side by the game
        x = q * .275; d = Mesh(f'Bus{k}_Door{i}', (q * .55, ys - .075, dz0)); d.box((x, ys - .075, (dz0 + dz1) / 2), (.54, .05, dz1 - dz0), 'Shiny', trim if not gh else (.30, .17, .44), .02); d.box((x, ys - .105, (dz0 + dz1) / 2 + .10), (.40, .015, (dz1 - dz0) * .70), 'Glow' if not gh else 'Shiny', (.60, .34, .15) if not gh else (.14, .07, .22), .01); d.box((x - q * .20, ys - .115, (dz0 + dz1) / 2 - .1), (.03, .03, .44), 'Brass', GOLD, .008); part(d)
    driver(k, dx, ys - .045, zw - hw * .5 + .24, .78 if k != 1 else .66)
    if k == 5:
        for j in (0, 1):
            b = Mesh(f'Bus5_Bulbs{j}')
            for i in range(24):
                if i % 2 == j: b.ball((x0 + .42 + i * (L - .9) / 23, ys + .03, zt - .12), .062, 'Glow', (1.0, .90, .60), 10)
            part(b)
    return x0, ys, zf, zt


def buses():
    bus(0, 7.0, 2.3, 2.55, CREAMC, CORAL, 'side0', (.98, .66, .24), led=0)
    bus(1, 4.1, 1.9, 2.05, YEL, (.98, .92, .72), 'side1', GREEN, .26, .36, 2, 1)
    x0, ys, zf, zt = bus(2, 5.4, 2.3, 2.45, TEAL, (.94, .92, .80), 'side2', (.98, .62, .26), led=2, panes=3)
    # second car: hinged at the bellows, with the tail it is so proud of
    j = x0 - .30; W = 2.3; f = Mesh('Bus2_Fold', (x0 + .12, 0, 0))
    for i in range(6): d = .10 if i % 2 else .0; shell(f, x0 + .10 - i * .13 - .13, x0 + .10 - i * .13, W - .12 - d, zf + .06, zt - .08 - d / 2, .28, (.16, .13, .17) if i % 2 else (.30, .24, .28), 'Rubber', .03, .03, 3)
    part(f); a, b = j - 4.5, j - .30; t = Mesh('Bus2_Tail', (j, 0, 0)); shell(t, a, b, W, zf, zt, .34, lambda v: (.94, .92, .80) if v[2] < zf + .98 else TEAL, 'Shiny', .20, .40); t.box(((a + b) / 2, 0, zf + .02), (3.8, W * .92, .16), 'Rubber', INKC, .04)
    t.lathe((a + 1.5, ys + .03, .42), [(0, .035), (.512, .035), (.53, 0)], 'Rubber', (.10, .07, .10), 26, (0, -1, 0)); zw, hw = zf + 2.45 * .655, 2.45 * .315; t.box(((a + b) / 2, ys - .005, zw), (3.7, .05, hw + .14), 'Rubber', (.13, .09, .13), .02)
    for i in range(4): crowd(t, a + .66 + i * .90 , ys - .034, zw, .80, hw, i + 7)
    decal(t, 'front', ((a + b) / 2, ys - .012, zf + .74), 3.4, .708, 'side2'); part(t)
    m = Mesh('Bus2_Wheel2', (a + 1.5, ys + .04, .42)); r = .42; x = a + 1.5; y = ys + .04; m.lathe((x, y, r), [(0, -.02), (r * .60, -.03), (r * .92, -.02), (r, .05), (r, .26), (r * .9, .30), (0, .30)], 'Rubber', (.12, .10, .13), 26, (0, 1, 0)); m.lathe((x, y - .035, r), [(0, -.05), (r * .2, -.045), (r * .5, -.01), (r * .56, .02)], 'Steel', (.92, .88, .82), 20, (0, 1, 0)); part(m)
    w = Mesh('Bus2_Wag', (a + .05, 0, zf + 1.1)); w.tube([(a + .1, 0, zf + 1.1), (a - .25, 0, zf + 1.25), (a - .55, 0, zf + 1.6), (a - .60, 0, zf + 2.05)], [.13, .12, .09, .03], 'Shiny', (.62, .34, .18), 12); part(w)
    bus(3, 7.0, 2.3, 2.55, (.50, .31, .72), (.36, .20, .54), 'side3', (.26, .14, .38), led=3)
    # the ghost bus: a very long tongue out of the door, and the cardboard disguise
    ys = -1.15; t = Mesh('Bus3_Tongue', (0, ys - .06, .72)); pts = [(0, ys - .02, .72), (-.10, ys - .35, .80), (-.40, ys - .80, .92), (-.80, ys - 1.10, 1.06), (-1.10, ys - 1.22, 1.24)]; t.tube(pts, [.20, .24, .25, .24, .17], 'Goo', PINK, 16); t.ball(pts[-1], (.17, .16, .15), 'Goo', PINK, 14); t.tube([(x, y - .16, z + .13) for x, y, z in pts[:-1]], .02, 'Goo', (.80, .24, .42), 6); part(t)
    s = Mesh('Mask_Side', (-1.95, ys - .42, .10)); y = ys - .42; w, h = 7.0, 7.0 * 416 / 1024; decal(s, 'front', (-1.95, y, .10 + h / 2), w, h, 'mask'); s.box((-1.95, y + .03, .10 + h / 2), (w, .045, h), 'Kraft', (.80, .56, .34), .01)
    for x in (-4.4, -1.9, .6): s.box((x, y + .10, 1.2), (.12, .08, 2.3), 'Wood', WOODL, .02)
    paper(s); f = Mesh('Mask_Face', (1.98, 0, .30)); u0, v0, du, dv = reg('maskface'); f.grid((1.98, -1.22, .22), (0, 2.44, 0), (0, 0, 2.44), 1, 1, 'StopPrint', (1, 1, 1), (du, dv), (u0, v0)); f.box((1.95, 0, 1.44), (.045, 2.44, 2.44), 'Kraft', (.80, .56, .34), .01); paper(f)
    bus(5, 7.4, 2.3, 2.6, (1.0, .72, .20), (1.0, .90, .62), 'side5', (.78, .16, .16), led=5)


# ================================================================ the stop
def stop():
    random.seed(15); g = Mesh('Ground')
    g.grid((-22, -9, 0), (66, 0, 0), (0, 10.0, 0), 66, 10, 'Paver', (.86, .72, .68), (30, 4.6)); g.box((11, 1.12, -.05), (66, .26, .22), 'Paint', (.92, .84, .72), .04)
    for k in range(-9, 20): g.box((k * 2.2, 1.12, .068), (1.1, .262, .012), 'Paint', (.98, .70, .16), .004)
    g.grid((-44, 1.24, -.14), (88, 0, 0), (0, 7.4, 0), 44, 6, 'StopRoad', (1, 1, 1), (17, 1.45))
    for k in range(-14, 15): g.box((k * 3.0, 5.1, -.135), (1.5, .11, .012), 'Paint', (.90, .84, .74), .002)
    for x in (-5.6, 4.4): g.box((x, 2.9, -.134), (.12, 2.6, .012), 'Paint', (.98, .72, .20), .002)
    g.box((-.6, 4.2, -.134), (10.1, .12, .012), 'Paint', (.98, .72, .20), .002)
    g.box((0, 8.72, -.02), (88, .22, .18), 'Paint', (.74, .66, .62), .03); g.grid((-44, 8.8, .05), (88, 0, 0), (0, 4.6, 0), 44, 4, 'Paver', (.66, .54, .56), (40, 2.1)); still(g)
    # far side: hedges, dorm blocks, trees and poles against the last light
    b = Mesh('Town')
    for x, y, w, h, c in ((-24, 20, 15, 12.5, (.92, .72, .72)), (-7.5, 23, 13, 9.4, (1.0, .82, .74)), (8.5, 22, 12, 13.2, (.86, .68, .76)), (24, 19, 14, 10.2, (1.0, .78, .70)), (-42, 26, 16, 16, (.74, .58, .66)), (42, 26, 18, 15, (.74, .58, .66))):
        b.grid((x - w / 2, y, 0), (w, 0, 0), (0, 0, h), int(w), int(h), 'StopDorm', c, (w / 8.4, h / 8.4), (round(x * .37 % 1 * 8) / 8, 0)); b.box((x, y + 2.4, h + .10), (w + .5, 5.2, .30), 'Plain', (.24, .13, .17), .06)
        b.box((x + w * .22, y + 1.6, h + .9), (1.8, 1.6, 1.5), 'Plain', (.30, .17, .20), .05); b.lathe((x - w * .25, y + 1.6, h + .2), [(0, 0), (.75, 0), (.75, 1.3), (0, 1.6)], 'Plain', (.34, .19, .22), 14)
    for i in range(30): leaf(b, (-31 + i * 2.15 + random.uniform(-.4, .4), 13.4 + random.uniform(-.3, .3), .45), .95, 6, i, (.17, .22, .17))
    for i, (x, y, h) in enumerate(((-15.5, 14.4, 4.6), (-10.2, 14.8, 3.9), (-1.6, 14.6, 4.3), (3.4, 15.0, 3.6), (15.4, 14.2, 4.8), (20.4, 14.8, 4.0), (-20, 14.9, 4.2))): b.tube([(x, y, 0), (x + .1, y, h * .5), (x - .05, y, h * .8)], [.20, .15, .10], 'Wood', (.24, .15, .15), 8); leaf(b, (x, y, h), 1.7, 11, i + 60, (.16, .23, .18))
    still(b)
    # two night-market stalls on the far pavement
    for i, (x, cloth, name) in enumerate(((7.4, (.84, .18, .15), 'stall'), (-8.8, (.12, .46, .36), 'tea'), (21.5, (.92, .56, .16), 'stall'))):
        m = Mesh(f'Stall{i}'); m.box((x, 10.3, .55), (2.7, 1.1, .95), 'Steel', (.80, .74, .70), .04); m.box((x, 9.72, .55), (2.6, .05, .80), 'Paint', cl(cloth, .9), .02); m.box((x, 10.3, 1.06), (2.9, 1.3, .07), 'Steel', (.92, .88, .82), .02)
        for q in S: m.box((x + q * 1.32, 10.3, 1.6), (.07, .07, 1.2), 'Steel', STEELC, .01)
        for j in range(9): xx = x - 1.6 + j * .40; m.grid((xx - .2, 9.35, 2.16), (.40, 0, 0), (0, 1.7, .42), 2, 3, 'Cloth', cloth if j % 2 == 0 else CREAMC, (.3, 1), fn=lambda p, a, t: Vector((p[0], p[1], p[2] + .05 * math.sin(a * PI) * (1 - t)))); m.ball((xx, 9.34, 2.13), (.20, .03, .12), 'Cloth', cloth if j % 2 == 0 else CREAMC, 10)
        decal(m, 'front', (x, 9.68, .56), 2.45, .61, name, mat='StopLit')
        for j in range(4): m.ball((x - .9 + j * .6, 10.1, 1.22), (.22, .22, .16), 'Glow', (1.0, .60 + .08 * j, .24), 12)
        decal(m, 'front', (x + 1.75, 9.9, 1.0), .72, .45, 'menu'); m.box((x + 1.75, 9.94, .62), (.05, .05, 1.2), 'Wood', WOODD, .01); still(m)
        for j, q in enumerate(S): l = Mesh(f'Lantern{i}{j}', (x + q * 1.15, 9.42, 2.05)); l.lathe((x + q * 1.15, 9.42, 1.62), [(0, 0), (.10, .0), (.10, .03), (.20, .10), (.23, .20), (.20, .30), (.10, .37), (.10, .40), (0, .40)], 'Glow', (1.0, .28, .12), 16); part(l)
    # ---------------- shelter
    m = Mesh('Shelter'); X0, X1 = -5.75, -1.55; xc = (X0 + X1) / 2; frame = (.96, .88, .72)
    for x in (X0 + .2, X1 - .2): m.lathe((x, .66, 0), [(.13, 0), (.13, .06), (.075, .12), (.065, 2.9), (.10, 3.0)], 'Shiny', frame, 16)
    m.grid((X0 - .25, -.75, 2.98), (X1 - X0 + .5, 0, 0), (0, 1.9, 0), 24, 8, 'Shiny', (.12, .52, .38), (1, 1), fn=lambda p, a, t: Vector((p[0], p[1], p[2] + .30 * math.sin(PI * (.12 + .80 * t))))); m.grid((X0 - .25, -.75, 2.90), (X1 - X0 + .5, 0, 0), (0, 1.9, 0), 24, 8, 'Paint', (.98, .90, .74), (1, 1), fn=lambda p, a, t: Vector((p[0], p[1], p[2] + .30 * math.sin(PI * (.12 + .80 * t)))))
    m.box((xc, -.78, 3.00), (X1 - X0 + .6, .12, .16), 'Shiny', DGREEN, .04); m.box((xc, -.84, 3.40), (3.16, .13, .84), 'Shiny', frame, .05); decal(m, 'front', (xc, -.912, 3.40), 3.0, .75, 'board', mat='StopLit')
    for x in (xc - 1.2, xc + 1.2): m.box((x, -.72, 3.14), (.08, .10, .34), 'Steel', STEELC, .01)
    m.box((xc, -.05, 2.98), (2.6, .16, .07), 'Glow', (1.0, .88, .62), .02)
    m.box((xc - .1, .60, .50), (2.7, .46, .08), 'Wood', WOODL, .03); m.box((xc - .1, .82, .92), (2.7, .06, .28), 'Wood', WOODL, .02)
    for x in (xc - 1.2, xc + 1.0): m.box((x, .62, .24), (.08, .40, .46), 'Shiny', DGREEN, .02)
    m.box((-7.0, .52, 1.52), (1.16, .16, 1.52), 'Shiny', DGREEN, .05); decal(m, 'front', (-7.0, .432, 1.52), 1.02, 1.36, 'route', mat='StopLit'); m.box((-7.0, .54, .38), (.90, .10, .80), 'Shiny', DGREEN, .02); still(m)
    # sign on a springy pole: it swings with the beat
    s = Mesh('Sign', (-.98, .72, 0)); x, y = -.98, .72; s.lathe((x, y, 0), [(0, 0), (.26, 0), (.26, .05), (.12, .12), (.045, .18), (.045, 2.35), (0, 2.36)], 'Shiny', CREAMC, 16); s.lathe((x, y - .02, 2.70), [(0, -.05), (.46, -.05), (.49, -.02), (.49, .02), (.46, .05), (0, .05)], 'Shiny', DGREEN, 36, (0, 1, 0)); decal(s, 'front', (x, y - .078, 2.70), .66, .66, 'disc'); part(s)
    # the disc print is square, so a lathe ring hides the corners
    s2 = Mesh('Sign_Face', (x, y, 0)); u0, v0, du, dv = reg('disc'); N = 36; s2.add([(x + .455 * math.cos(2 * PI * i / N), y - .082, 2.70 + .455 * math.sin(2 * PI * i / N)) for i in range(N)], [list(range(N))], [[(u0 + du * (.5 + .495 * math.cos(2 * PI * i / N)), v0 + dv * (.5 + .495 * math.sin(2 * PI * i / N))) for i in range(N)]], 'StopLit', (1, 1, 1)); paper(s2)
    f = Mesh('Notices'); f.box((X0 + .2, .50, 1.62), (.62, .05, .92), 'Shiny', frame, .02); decal(f, 'front', (X0 + .2, .47, 1.62), .56, .84, 'howto'); still(f)
    # card reader on its own post, three faces of the screen
    r = Mesh('Reader', (1.02, .40, 0)); x, y = 1.02, .40; r.lathe((x, y, 0), [(0, 0), (.22, 0), (.22, .05), (.09, .10), (.075, .95), (0, .95)], 'Shiny', (.98, .72, .20), 16); r.box((x, y - .02, 1.20), (.54, .22, .56), 'Shiny', (.98, .72, .20), .07); r.box((x, y - .135, 1.22), (.44, .03, .44), 'Rubber', INKC, .02); part(r)
    for n in ('Idle', 'Ok', 'No'): q = Mesh('Reader_' + n, (x, y, 0)); decal(q, 'front', (x, y - .158, 1.22), .38, .38, 'scr_' + n.lower(), mat='StopLit'); paper(q)
    c = Mesh('Card', (0, 0, 0)); u0, v0, du, dv = reg('card')
    for q in S: c.grid((-.17 * q, -.012 * q, -.106), (.34 * q, 0, 0), (0, 0, .212), 1, 1, 'StopPrint', (1, 1, 1), (du, dv), (u0, v0))
    c.box((0, 0, 0), (.33, .018, .205), 'Paper', WHITE, .004); paper(c)
    # vending machine with the shop cat on top; its tail keeps time
    v = Mesh('Vending'); x, y = 4.95, .62; v.box((x, y, 1.03), (1.18, .80, 2.0), 'Shiny', (.80, .19, .16), .07); decal(v, 'front', (x, y - .408, 1.05), 1.06, 1.85, 'vending', mat='StopLit'); v.box((x, y, .04), (1.0, .7, .1), 'Rubber', INKC, .02)
    v.lathe((6.05, .5, 0), [(0, 0), (.25, 0), (.29, .75), (.31, .78), (.27, .80), (.25, .74), (0, .74)], 'Paint', (.20, .46, .40), 18); decal(v, 'front', (6.95, .45, 1.55), .56, .84, 'flyer'); v.box((6.95, .49, 1.55), (.64, .05, .92), 'Wood', WOODD, .01); v.box((6.95, .52, .8), (.07, .07, 1.6), 'Wood', WOODD, .01); still(v)
    k = Mesh('Cat', (x, y - .05, 2.03)); o = (.96, .60, .26); z = 2.03; k.ball((x + .06, y - .05, z + .20), (.34, .24, .22), 'Fur', o, 20); k.ball((x - .20, y - .12, z + .40), (.20, .18, .17), 'Fur', o, 18)
    for q in S: k.lathe((x - .20 + q * .11, y - .11, z + .52), [(.07, 0), (.04, .07), (0, .13)], 'Fur', o, 10); k.tube([(x - .20 + q * .075 - .035 + .07 * t, y - .285 + .01 * abs(q), z + .42 - .03 * math.sin(PI * t)) for t in np.linspace(0, 1, 6)], .010, 'Plain', INKC, 5); k.ball((x - .06 + q * .14, y - .22, z + .05), (.08, .10, .055), 'Fur', CREAMC, 10)
    k.ball((x - .20, y - .27, z + .355), (.075, .04, .05), 'Fur', CREAMC, 10); k.ball((x - .20, y - .305, z + .375), (.018, .012, .014), 'Plain', PINK, 8); part(k)
    t = Mesh('Cat_Tail', (x + .36, y - .1, z + .10)); t.tube([(x + .34, y - .1, z + .10), (x + .54, y - .16, z + .02), (x + .60, y - .26, z - .22), (x + .56, y - .32, z - .46), (x + .64, y - .34, z - .60)], [.06, .058, .055, .05, .035], 'Fur', o, 10); part(t)
    # street lamps and strings of bulbs
    l = Mesh('Lamps')
    for x, y, q in ((-13.5, 9.2, 1), (1.6, 9.2, 1), (15.5, 9.2, 1), (29, 9.2, 1)): l.lathe((x, y, 0), [(.16, 0), (.16, .3), (.08, .4), (.06, 5.2)], 'Shiny', (.20, .16, .18), 12); l.tube([(x, y, 5.1), (x, y - .1, 5.6), (x, y - .7, 5.85), (x, y - 1.3, 5.75)], .05, 'Shiny', (.20, .16, .18), 8); l.lathe((x, y - 1.35, 5.52), [(0, .22), (.12, .20), (.34, .02), (.30, 0)], 'Shiny', (.20, .16, .18), 16); l.ball((x, y - 1.35, 5.52), (.24, .24, .13), 'Glow', (1.0, .84, .50), 14)
    still(l); w = Mesh('Wires'); bulbs = [Mesh('Bulbs0'), Mesh('Bulbs1')]; n = 0
    for a, b_, sag in (((-7.4, 1.0, 5.2), (0, 1.0, 4.7), .55), ((0, 1.0, 4.7), (7.6, 1.0, 5.3), .60), ((7.6, 1.0, 5.3), (15.5, 1.0, 4.8), .60), ((15.5, 1.0, 4.8), (24, 1.0, 5.3), .60)):
        P = [Vector(a).lerp(Vector(b_), t) - Vector((0, 0, sag * 4 * t * (1 - t))) for t in np.linspace(0, 1, 23)]; w.tube(P, .012, 'Rubber', INKC, 5, False)
        for p in P[1:-1:2]: q = bulbs[n % 2]; q.lathe((p.x, p.y, p.z - .16), [(0, -.09), (.06, -.07), (.085, 0), (.05, .08), (.03, .10)], 'Glow', ((1.0, .86, .52), (1.0, .62, .30))[n % 2], 10); w.lathe((p.x, p.y, p.z - .06), [(.03, -.03), (.03, .06), (0, .07)], 'Rubber', INKC, 8); n += 1
    part(w); [part(q) for q in bulbs]
    k = Mesh('Sky'); k.grid((-95, 62, -14), (190, 0, 0), (0, 0, 78), 24, 6, 'StopSky', (1, 1, 1), (1, 1), fn=lambda p, a, t: Vector((p[0], p[1] - 34 * (2 * a - 1) ** 2, p[2]))); o = k.build(False); o['flat'] = 1


what = sys.argv[sys.argv.index('--') + 1]
dict(stop=stop, buses=buses)[what](); finish('Stop' if what == 'stop' else 'Buses')
