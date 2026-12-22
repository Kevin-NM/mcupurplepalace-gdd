# The seventeen places of the campus. blender -b -P campus_zones.py -- 1 2 3      writes CampusZ01.fbx ... into the current folder
from campus_kit import *
rnd = random.Random(5)
def body(m, w, d, fl, fh, mat, col, trim=CRM, base=.9, basecol=STONE, den=.3, corner=True, z0=0.):
    """the plain volume of a building with its plinth, floor bands and parapet"""
    H = z0 + fl * fh; m.wall(-w / 2, w / 2, -d / 2, d / 2, z0 - 3.0 if z0 == 0 else z0, H, mat, col, .06, den)
    if base: m.ring4(w, d, z0 - .6, base + .6, .14, .3, 'Slab', basecol)
    for k in range(1, fl): m.ring4(w, d, z0 + k * fh - .12, .24, .12, .3, 'Plain', trim)
    if corner:
        for x in S:
            for y in S: m.box((x * w / 2, y * d / 2, z0 + (H - z0) / 2), (.55, .55, H - z0), mat, cl(col, 1.1), .05, None, den)
    m.ring4(w, d, H - .1, .55, .28, .42, 'Plain', trim, .06); m.ring4(w, d, H + .40, .16, .40, .60, 'Plain', cl(trim, .8), .05)
    m.hit((0, 0, -2), w + .3, d + .3, H + 4); return H

# ================================================================ 1  S: a computer the size of a house
def z01():
    i = 1; m = zone(i); w, d = 16, 11; T = (.16, .52, .54); H = body(m, w, d, 3, 3.3, 'Plaster', T, (.90, .86, .74), basecol=(.10, .20, .24))
    for k, L in m.sides(w, d):
        n = 5 if L > 12 else 3
        for f in range(3):
            for j in range(n):
                u = L * ((j + .5) / n - .5)
                if k == 0 and abs(u) < 2.6 and f < 2: continue
                m.window(u, f * 3.3 + 1.9, L / n * .66, 1.55, (.92, .90, .82), (.42, 1, .86) if (j + f) % 3 else None, (2, 0))
        # printed circuits climb between the windows
        for j in range(n + 1):
            u = L * (j / n - .5) * .985
            if k == 0 and abs(u) < 2.2: continue
            q = random.Random(j + k * 9)
            for off, top in ((-.16, q.uniform(4.2, 6.2)), (0, q.uniform(6.6, 9.0)), (.16, q.uniform(2.6, 4.0))):      # three traces side by side, square corners, a solder pad on each end
                turn = q.choice((-.3, .3)) if off else 0; pts = [(u + off, 1.0), (u + off, top - .6), (u + off + turn, top - .6 + abs(turn)), (u + off + turn, top)]
                for (a, za), (b, zb) in zip(pts, pts[1:]): L_ = math.hypot(b - a, zb - za); L_ > .01 and m.box(((a + b) / 2, -.045, (za + zb) / 2), (.05, .05, L_ + .05), 'CampLamp', (.12, .72, .62), .008, rot=(0, math.atan2(b - a, zb - za), 0))
                m.lathe((pts[-1][0], -.02, top), [(0, 0), (.11, 0), (.11, .07), (.05, .09), (0, .06)], 'Brass', GOLD, 14, (0, -1, 0))
    portal(m, i, board=5.4)
    # the monitor
    B = (.86, .80, .66); m.box((0, .6, H + .75), (4.6, 4.2, .9), 'Plaster', cl(B, .82), .2); m.box((0, .6, H + 1.4), (2.0, 2.0, 1.0), 'Plaster', cl(B, .6), .2); m.box((0, -.6, H + 5.0), (9.0, 3.2, 6.8), 'Plaster', B, .55); m.box((0, 1.9, H + 4.9), (7.4, 3.2, 5.6), 'Plaster', cl(B, .9), .7); m.box((0, 3.6, H + 4.7), (5.0, 1.6, 3.8), 'Plaster', cl(B, .75), .5)
    m.box((0, -2.16, H + 5.25), (7.5, .16, 5.3), 'Plain', (.05, .08, .10), .3); [m.box((x, 4.42, H + 4.0 + .55 * q), (3.2, .06, .22), 'Plain', cl(B, .4), .02) for q in range(4) for x in (0,)]
    for x, c in ((2.6, REDP), (3.1, YEL), (3.6, (.2, .8, .4))): m.lathe((x, -2.18, H + 2.15), [(0, 0), (.17, 0), (.17, .10), (.10, .14), (0, .14)], 'Shiny', c, 14, (0, -1, 0))
    m.box((-2.9, -2.22, H + 2.15), (1.8, .06, .34), 'Brass', GOLD, .02)
    for x, z in ((-2.0, 11.0), (2.4, 11.6)): m.tube([(x * .3, .2, H + 8.3), (x, .2, H + z - 1.0)], .07, 'Steel', STEELC, 8); m.ball((x, .2, H + z - .9), .24, 'CampLamp', (1, .34, .26), 12)
    for q in S: m.ac(q * 6.6, 3.2, H, 0); m.ac(q * 6.6, 1.6, H, PI)
    m.tube([(3.6, 3.2, H + 3), (5.4, 3.6, H + 1.2), (7.4, 4.2, H + .6), (8.3, 5.2, H - 1.2), (8.5, 5.75, 2), (8.5, 5.8, .1)], .18, 'Rubber', INK, 10)
    # keyboard stones to hop over, a mouse asleep on the grass and a pile of words
    for q, (k, x, y) in enumerate(((0, -5.6, -9.0), (1, -6.8, -7.7), (2, -5.6, -7.7), (3, -4.4, -7.7))): m.box((x, y, .02), (1.1, 1.1, .46), 'Plaster', (.80, .76, .66), .12); u, v, du, dv = REG[f'k{k}']; m.quad((x - .42, y - .42, .256), (x + .42, y - .42, .256), (x + .42, y + .42, .256), (x - .42, y + .42, .256), 'CampSign', (1, 1, 1), ((u, v), (u + du, v), (u + du, v + dv), (u, v + dv))); m.hit((x, y, -.2), 1.05, 1.05, .45, soft=1)
    m.ball((6.2, -8.0, .30), (.75, 1.15, .62), 'Plaster', (.88, .84, .74), 22, bot=-.4); m.tube([(6.2, -8.9, .60), (6.2, -8.35, .84)], .10, 'Rubber', INK, 8); m.tube([(6.2, -6.9, .3), (6.6, -6.2, .1), (7.6, -6.4, .08), (7.9, -5.6, .3)], .06, 'Rubber', INK, 7); m.hit((6.2, -8, 0), 1.4, 2.2, 1.0)
    X = [(5.4, -6.6, 0), (3.9, -10.4, 0)]
    for k, x, y, z, a in ((0, -8.9, -7.4, 0, .1), (1, -8.9, -6.0, 0, -.1), (2, -8.95, -6.7, 1.3, .2), (3, -9.6, -8.9, 0, .5)):
        m.go((x, y, z), a - .3); m.box((0, 0, .65), (1.3, 1.3, 1.3), 'Plaster', cl(CRM, 1.0), .08)
        for s_, L in m.sides(1.32, 1.32): u, v, du, dv = REG[f'w{k}']; m.quad((-.60, -.004, .05), (.60, -.004, .05), (.60, -.004, 1.25), (-.60, -.004, 1.25), 'CampSign', (1, 1, 1), ((u, v), (u + du, v), (u + du, v + dv), (u, v + dv)))
        m.hit((0, 0, 0), 1.3, 1.3, 1.3); m.back()
    m.build(); floor_ghost(m); veil(i)
    for n, nm in (('Clean', 'face0'), ('Sick', 'face1')): g = gadget(i, n, (0, -2.25, H + 5.25)); u, v, du, dv = REG[nm]; g.grid((-3.55, -2.27, H + 2.75), (7.1, 0, 0), (0, 0, 5.0), 10, 8, 'CampLamp' if False else 'CampSign', (1.3, 1.3, 1.3), (du, dv), (u, v), fn=lambda p, a, b: (p[0], p[1] - .22 * (1 - (2 * a - 1) ** 2) * (1 - (2 * b - 1) ** 2), p[2])); g.paper()
    fog(i, [(-3.4, -6.4, 0, 1.3), (3.6, -6.3, 0, 1.0), (7.4, -5.9, 0, 1.6), (-3.2, -2.6, H, 1.5), (4.4, -2.4, H + .1, 1.2)]); creeper(i, 5, [[(-8, -5.6, 0), (-7.0, -5.65, 3), (-7.6, -5.65, 6), (-5.4, -5.65, 9.4)], [(8, -5.6, 0), (7.4, -5.65, 4), (5.0, -5.65, 7.2), (4.2, -5.65, 10)]])

# ================================================================ 2  M: folded roof, pencils for columns, a snowball of art supplies
def pencil(m, x, y, z, h, r, col, down=False):
    ln = [(0, 0), (r, 0), (r, h * .80), (r * .30, h * .955)] if not down else None; m.lathe((x, y, z), ln, 'Plain', lambda p, z0=z: col if p[2] < z0 + h * .802 else WOODY, 6); m.lathe((x, y, z + h * .955), [(r * .31, 0), (0, h * .045)], 'Plain', cl(col, .5), 6)
    for k in range(6): a = PI / 3 * (k + .5); m.box((x + math.cos(a) * r * .875, y + math.sin(a) * r * .875, z + h * .40), (.03, r * .5, h * .78), 'Plain', cl(col, 1.25), .01, rot=(0, 0, a))
    m.lathe((x, y, z), [(r * 1.02, 0), (r * 1.12, .05), (r * 1.12, .55), (r * 1.02, .6)], 'Brass', GOLD, 18)
def z02():
    i = 2; m = zone(i); w, d = 17, 10; H = body(m, w, d, 3, 3.1, 'Plaster', (.90, .87, .80), (.24, .30, .48), basecol=(.30, .34, .48), corner=False); P = (PINKC, YEL, (.12, .52, .50), (.24, .44, .78), (.56, .30, .70), ORG)
    for k, L in m.sides(w, d):
        n = 5 if L > 12 else 3
        for f in range(3):
            for j in range(n):
                u = L * ((j + .5) / n - .5); c = P[(j * 2 + f + k) % 6]
                if k == 0 and (f == 0 or abs(u) < 3.0 and f < 2): continue
                m.box((u, -.02, f * 3.1 + 1.75), (L / n * .92, .10, 2.4), 'Plaster', c, .04); m.window(u, f * 3.1 + 1.85, L / n * .56, 1.5, WHITE, None, (1, 1), y=-.07)
    portal(m, i, board=5.4)
    for q in S: u, v, du, dv = REG['mural' if q < 0 else 'mural2']; x = q * 5.55; m.box((x, -5.10, 2.35), (4.1, .22, 2.7), 'Wood', (.52, .30, .16), .06); m.quad((x - 1.85, -5.235, 1.2), (x + 1.85, -5.235, 1.2), (x + 1.85, -5.235, 3.5), (x - 1.85, -5.235, 3.5), 'CampSign', (1, 1, 1), ((u, v), (u + du, v), (u + du, v + dv), (u, v + dv)))
    # the M: four sheets of card folded into a zigzag
    n = 4; W = w + 1.4; k = W / n; hi = 3.2
    for j in range(n):
        x0 = -W / 2 + k * j; z0, z1 = (H + .4, H + .4 + hi) if j % 2 == 0 else (H + .4 + hi, H + .4); c = (PINKC, (.98, .66, .30), TEALC, SKYC)[j]
        for a, y0, y1, dz in ((c, -d / 2 - 1.1, d / 2 + .8, 0), (WHITE, -d / 2 - 1.25, d / 2 + .95, -.16)): m.add([(x0, y0, z0 + dz), (x0 + k, y0, z1 + dz), (x0 + k, y1, z1 + dz), (x0, y1, z0 + dz)], [[0, 1, 2, 3], [3, 2, 1, 0]], [[(0, 0), (1.4, 0), (1.4, 3.6), (0, 3.6)]] * 2, 'Paper', a)
        for y in (-d / 2 - .02, d / 2 + .02): zt = max(z0, z1); xa, xb = (x0, x0 + k); A = [(xa, y, H + .3), (xb, y, H + .3), (xb, y, z1), (xa, y, z0)]; m.add(A, [[0, 1, 2, 3], [3, 2, 1, 0]], [[(0, 0), (1, 0), (1, 1), (0, 1)]] * 2, 'Plaster', (.94, .92, .86))
    for x, y, c in ((-w / 2, -d / 2, REDP), (w / 2, -d / 2, (.14, .36, .80)), (-w / 2, d / 2, (.12, .56, .34)), (w / 2, d / 2, YEL)): pencil(m, x * 1.04, y * 1.06, -.5, 14.4 + (y > 0) * 1.4, .72, c); m.post((x * 1.04, y * 1.06, -1), .85, 9)
    # paint tubes and an easel on the lawn
    for x, y, c, a in ((-6.8, -8.4, (.14, .36, .80), .5), (6.9, -8.0, PINKC, -.6)):
        m.go((x, y, 0), a); m.lathe((0, -.9, .42), [(0, 0), (.16, 0), (.16, .30), (.44, .46), (.44, 1.6), (.40, 2.0)], 'Shiny', (.86, .86, .84), 18, (0, 1, 0)); m.box((0, 1.15, .42), (.98, .16, .10), 'Steel', STEELC, .02); m.lathe((0, -.2, .42), [(.45, 0), (.46, .02), (.46, .70), (.45, .72)], 'Plain', c, 18, (0, 1, 0)); m.ball((0, -1.5, .05), (.75, .62, .14), 'Shiny', c, 18, bot=0); m.ball((0, -1.05, .30), (.17, .34, .20), 'Shiny', c, 12); m.hit((0, .1, 0), 1.0, 2.3, .9); m.back()
    for q in (-.5, .5): m.tube([(3.3 + q, -7.3, 0), (3.3 + q * .3, -6.7, 2.3)], .05, 'Wood', WOODY, 7)
    m.tube([(3.3, -6.0, 0), (3.3, -6.7, 2.2)], .05, 'Wood', WOODY, 7); m.sign('p7', (3.3, -7.12, 1.35), .95, back=WOODY); m.hit((3.3, -6.9, 0), 1.2, .8, 2)
    # a rail for the ball to roll on
    for y in (-1.5, 1.5): m.tube([(-7.6, y * .5 - .4, H + 1.2), (-3.0, y * .5 - .4, H + 3.7), (0, y * .5 - .4, H + 3.2), (3.0, y * .5 - .4, H + 3.7), (7.6, y * .5 - .4, H + 1.2)], .13, 'Wood', (.70, .42, .22), 8)
    for x in (-5.2, 5.2): m.box((x, -.4, H + 1.6), (.2, 2.2, 2.0), 'Wood', (.55, .32, .18), .04)
    m.build(); floor_ghost(m); veil(i); c = Vector((0, -.4, H + 6.1)); g = gadget(i, 'Ball', c); g.ball(c, 2.6, 'Kraft', (.86, .66, .44), 26); q = random.Random(9); base = list(g.xf)
    for k in range(150):
        z = 1 - 2 * (k + .5) / 150; a = k * 2.39996; r = math.sqrt(1 - z * z); nrm = Vector((r * math.cos(a), r * math.sin(a), z)); p = c + nrm * 2.55; R = nrm.to_track_quat('Z', 'Y').to_matrix() @ Matrix.Rotation(q.uniform(0, 6.28), 3, 'Z'); g.xf = base + [lambda v, p=p, R=R: p + R @ Vector(v)]; col = q.choice(P + (WHITE, CRM)); t = k % 7
        if t == 0: g.lathe((-.7, 0, .18), [(0, 0), (.13, 0), (.13, 1.1), (.04, 1.4)], 'Plain', lambda v, col=col: col, 6, (1, 0, .25))
        elif t == 1: g.lathe((0, 0, .02), [(.22, 0), (.46, 0), (.46, .24), (.22, .24), (.22, 0)], 'Shiny', col, 18)
        elif t == 2: g.box((0, 0, .16), (.95, .70, .22), 'Paper', col, .03, rot=(q.uniform(-.3, .3), q.uniform(-.3, .3), 0))
        elif t == 3: g.lathe((0, 0, 0), [(0, 0), (.24, 0), (.24, .42), (.14, .56), (.14, .66), (0, .66)], 'Shiny', col, 14)
        elif t == 4: g.box((0, 0, .10), (1.25, .24, .07), 'Wood', (.94, .74, .34), .01)
        elif t == 5: g.ball((0, 0, .1), .30, 'Cloth', col, 12)
        else: g.quad((-.5, -.4, .12), (.5, -.35, .30), (.45, .4, .10), (-.5, .4, .26), 'Paper', col)
    g.part(); fog(i, [(-3.3, -5.9, 0, 1.2), (3.7, -5.8, 0, .9), (8.6, -4.0, 0, 1.5), (-4.6, -3.6, H + 2.0, 1.4), (4.8, -3.0, H + 2.2, 1.2)]); creeper(i, 5, [[(-2.2, -5.3, 0), (-2.6, -5.3, 4), (-1.4, -5.2, 6.4), (-3.4, -5.15, 9)], [(8, -5.2, 0), (7.6, -5.3, 4.8), (6.2, -5.2, 7.4), (6.8, -5.2, 9)]])

# ================================================================ 3  U: a canteen you can smell from the road
def z03():
    i = 3; m = zone(i); w, d = 16, 11; W1 = (.98, .78, .50); H = body(m, w, d, 2, 3.8, 'Plaster', W1, (.72, .22, .10), basecol=(.66, .30, .18))
    for k, L in m.sides(w, d):
        n = 4 if L > 12 else 3
        for j in range(n):
            u = L * ((j + .5) / n - .5); m.window(u, 5.6, L / n * .62, 1.9, WHITE, None, (2, 1))
            if k == 0:
                if abs(u) > 3: x = u * 1.02; m.window(x, 2.05, 3.3, 1.9, (.72, .22, .10), (1, .76, .38), (2, 0), y=-.02); m.awning(x, 3.75, 3.9, 1.7, .60, (.92, .30, .10), WHITE); m.box((x, -.45, 1.02), (3.5, .75, .12), 'Wood', (.80, .52, .28), .03); [m.lathe((x - 1.1 + .75 * q, -.52, 1.08), [(0, 0), (.16, 0), (.26, .14), (.24, .15), (0, .10)], 'Shiny', (WHITE, (.92, .30, .10), TEALC, YEL)[q], 14) for q in range(4)]
            elif k == 2: m.box((u, -.08, 1.6), (1.5, .2, 2.6), 'Steel', STEELC, .04) if j % 2 else m.window(u, 2.0, 1.8, 1.6)
            else: m.window(u, 2.0, L / n * .60, 1.8, WHITE, None, (1, 1)); m.awning(u, 3.4, L / n * .8, .9, .35, TEALC, WHITE)
    portal(m, i, board=5.2, lift=.0)
    for q in S: m.sign('m0' if q < 0 else 'm1', (q * 5.75, -5.72, 4.15), 3.9)
    # roof: the big cup, the big bowl, a chimney
    c = (-3.7, -.6, H + .5); m.cyl((c[0], c[1], H + .1), 2.5, .4, 'Wood', (.62, .36, .18), 32); tea = lambda p: mixc((.40, .16, .06), (.92, .66, .42), (p[2] - H - .5) / 4.6)
    m.lathe(c, [(0, 0), (1.55, 0), (1.62, .1), (2.05, 5.2)], 'Shiny', tea, 36); q = random.Random(4)
    for k in range(64): a = q.uniform(0, 6.28); z = .25 + 1.5 * q.random() ** 1.4; r = 1.57 + z * .085; m.ball((c[0] + math.cos(a) * r, c[1] + math.sin(a) * r, c[2] + z), (.24, .24, .24), 'Shiny', (.07, .03, .03), 10)
    m.lathe((c[0], c[1], c[2] + 5.15), [(2.06, 0), (2.22, .05), (2.22, .28), (2.05, .34), (1.7, .95), (.9, 1.35), (.35, 1.42), (.35, 1.3)], 'Shiny', (.94, .95, .96), 36); m.lathe((c[0], c[1], c[2] + 2.5), [(1.86, 0), (1.94, .02), (2.02, 1.75), (1.96, 1.78)], 'Plain', (.98, .94, .84), 36); m.disc('e3', (c[0], c[1] - 1.99, c[2] + 3.4), .72, t=.03)
    m.tube([(c[0], c[1], c[2] + 5.4), (c[0] + .75, c[1] - .2, c[2] + 9.0)], .34, 'Plain', (.96, .30, .22), 16); [m.tube([(c[0] + .75 * t, c[1] - .2 * t, c[2] + 5.4 + 3.6 * t), (c[0] + .75 * (t + .06), c[1] - .2 * (t + .06), c[2] + 5.4 + 3.6 * (t + .06))], .355, 'Plain', WHITE, 16) for t in (.42, .62, .82)]
    b = (4.0, -.4, H + .3); m.lathe(b, [(0, 0), (1.2, 0), (1.25, .35), (2.2, 1.0), (2.95, 2.1), (3.02, 2.2), (2.9, 2.22), (2.55, 1.75)], 'Shiny', lambda p: (.86, .14, .10) if p[2] < H + 2.15 else WHITE, 40); m.lathe((b[0], b[1], b[2] + 1.8), [(0, .12), (2.62, 0)], 'Shiny', (.80, .40, .12), 40)
    for k in range(26): a = k * 2.4; r = .3 + 1.9 * (k / 26) ** .6; P = [(b[0] + math.cos(a + t * 1.1) * r * (1 - .1 * t), b[1] + math.sin(a + t * 1.1) * r * (1 - .1 * t), b[2] + 1.9 + .32 * math.sin(PI * t) + .1 * (k % 3)) for t in np.linspace(0, 1, 7)]; m.tube(P, .11, 'Plain', (.98, .82, .46), 7)
    m.ball((b[0] + 1.0, b[1] - 1.0, b[2] + 2.05), (.75, .55, .30), 'Shiny', WHITE, 18); m.ball((b[0] + 1.0, b[1] - 1.05, b[2] + 2.26), (.36, .30, .20), 'Shiny', (1, .56, .08), 14); [m.lathe((b[0] - 1.1 + .5 * k, b[1] - 1.3 + .1 * k, b[2] + 1.95), [(0, 0), (.42, 0), (.42, .12), (0, .14)], 'Plain', (.98, .66, .62), 16) for k in range(2)]
    m.box((7.0, 3.8, H + 1.6), (1.2, 1.2, 3.4), 'Brick', BRK, .05); m.box((7.0, 3.8, H + 3.4), (1.5, 1.5, .25), 'Plain', STONE, .05); m.ac(-6.4, 3.8, H); m.ac(-4.6, 3.9, H); m.ac(1.0, 4.2, H)
    for x, y, a, c2 in ((-6.0, -9.2, .3, ORG), (5.6, -9.4, .9, TEALC), (7.6, -12.0, .1, REDP), (-7.4, -12.4, .6, YEL)): m.tableset(x, y, a, c2)
    # sushi-belt island
    x, y = -2.9, -8.6; m.lathe((x, y, 0), [(0, 0), (1.0, 0), (1.05, .06), (.95, .15), (.92, .78), (1.28, .84), (1.30, .92), (1.24, .96), (0, .96)], 'Wood', (.70, .40, .20), 28); m.lathe((x, y, .96), [(0, .0), (.42, 0), (.42, .55), (0, .6)], 'Plain', (.86, .16, .12), 20); m.disc('e3', (x, y - .44, 1.75), .36, t=.05); m.tube([(x, y, 1.5), (x, y - .38, 1.72)], .05, 'Brass', GOLD, 6); m.post((x, y, 0), 1.3, 1.6)
    m.build(); floor_ghost(m); veil(i); g = gadget(i, 'Belt', (x, y, .97))
    for k in range(7):
        a = 2 * PI * k / 7; px, py = x + math.cos(a) * .86, y + math.sin(a) * .86; c2 = ((.86, .14, .10), YEL, TEALC, WHITE, (.3, .46, .8), PINKC, WHITE)[k]; g.lathe((px, py, .97), [(0, 0), (.12, 0), (.27, .07), (.26, .09), (0, .05)], 'Shiny', c2, 16)
        if k % 3 == 0: g.ball((px, py, 1.12), (.15, .10, .09), 'Plain', WHITE, 10); g.ball((px, py, 1.19), (.17, .11, .05), 'Shiny', (.98, .42, .22), 10)
        elif k % 3 == 1: g.lathe((px, py, 1.02), [(0, 0), (.12, 0), (.12, .16), (0, .17)], 'Plain', (.06, .12, .08), 12); g.lathe((px, py, 1.18), [(0, 0), (.10, 0), (0, .03)], 'Plain', WHITE, 12)
        else: g.ball((px, py, 1.10), (.12, .12, .13), 'Shiny', (.96, .74, .20), 10)
    g.part(); g = gadget(i, 'Sticks', (b[0] - .6, b[1] + .4, b[2] + 1.9))
    for q in S: g.tube([(b[0] - .5 + q * .16, b[1] + .2, b[2] + 1.7), (b[0] + 2.2 + q * .30, b[1] + 2.0, b[2] + 6.4)], [.09, .17], 'Wood', (.86, .30, .14), 8)
    g.part(); fog(i, [(-2.7, -6.4, 0, .9), (3.0, -6.2, 0, 1.1), (8.3, -5.0, 0, 1.6), (0, -3.2, H, 1.4), (-8.3, -3, 0, 1.3)]); creeper(i, 5, [[(-8, -5.6, 0), (-7.7, -5.65, 3.4), (-6.6, -5.65, 5.4), (-7.4, -5.65, 7.6)], [(1.9, -5.65, 4.6), (3.6, -5.65, 6.2), (6.0, -5.65, 6.9), (7.8, -5.65, 7.4)]])

# ================================================================ 4  the pitch and its keeper
def z04():
    i = 4; q0 = cm.Z[i]; m = Mesh('Z04'); m.go((q0['x'], q0['z'], 0)); hx, hy = 8.2, 15.6  # this one keeps north up: x east, y north
    m.grid((-hx - .8, -hy - .9, .035), (2 * hx + 1.6, 0, 0), (0, 2 * hy + 1.8, 0), 16, 30, 'Pitch', (.95, 1.25, .75), (1.2, 2.4)); L = lambda x0, x1, y0, y1: m.quad((x0, y0, .05), (x1, y0, .05), (x1, y1, .05), (x0, y1, .05), 'Paint', WHITE); t = .06
    for a in S: L(-hx, hx, a * hy - t, a * hy + t); L(a * hx - t, a * hx + t, -hy, hy); L(-4.4, 4.4, a * (hy - 4.2) - t, a * (hy - 4.2) + t); [L(b * 4.4 - t, b * 4.4 + t, min(a * hy, a * (hy - 4.2)), max(a * hy, a * (hy - 4.2))) for b in S]
    L(-hx, hx, -t, t); n = 48
    for k in range(n): a, b = 2 * PI * k / n, 2 * PI * (k + 1) / n; m.add([(math.cos(a) * 2.6, math.sin(a) * 2.6, .05), (math.cos(b) * 2.6, math.sin(b) * 2.6, .05), (math.cos(b) * 2.72, math.sin(b) * 2.72, .05), (math.cos(a) * 2.72, math.sin(a) * 2.72, .05)], [[3, 2, 1, 0]], [[(0, 0)] * 4], 'Paint', WHITE)
    # low fence on the far sides, posts and rope where the visitors come in
    for (ax, ay, bx, by) in ((-9, -17, -9, 17), (-9, -17, 9, -17), (-9, 17, -5.6, 17), (5.6, 17, 9, 17), (9, 6, 9, 17), (9, -17, 9, -13)):
        m.rail((ax, ay, 0), (bx, by, 0), 1.05, (.92, .92, .86), .6)
    for k in range(9):                                                                          # printed boards along the far touchline
        y = -13.6 + 3.4 * k; c = ((.10, .46, .80), YEL, REDP, (.12, .52, .34))[k % 4]; m.go((-8.86, y, .56), PI / 2); m.box((0, 0, 0), (3.1, .08, .84), 'Plain', c, .02); m.disc(f'e{(4, 5, 10, 8, 9, 7, 3, 12, 15)[k]}', (0, -.05, 0), .34, t=.01); m.back()
    # benches: three steps for sitting, on the dormitory side
    for k in range(3): m.wall(-11.0 - k * .75, -11.8 - k * .75, -9, 9, -.3, .36 + .38 * k, 'Slab', STONE); [m.box((-11.4 - k * .75, y, .42 + .38 * k), (.52, 2.2, .10), 'Wood', ((.20, .46, .78), YEL, REDP, WHITE)[(k + j) % 4], .03) for j, y in enumerate(np.linspace(-7.6, 7.6, 7))]
    m.hit((-12.2, 0, 0), 2.4, 18, 1.2)
    for x, y in ((-10.4, -15.2), (-10.4, 15.6), (10.4, 15.8)):                                   # flood lights
        m.lathe((x, y, 0), [(0, 0), (.42, 0), (.42, .5), (.20, .62), (.14, 11), (0, 11)], 'Steel', (.70, .74, .78), 12); m.post((x, y, 0), .4, 5); a = math.atan2(-y, -x); m.go((x, y, 11), a + PI / 2); m.box((0, 0, .9), (3.2, .24, 2.0), 'Plain', NAVY, .05); [m.lathe((-1.05 + .7 * u, -.12, .45 + .9 * v), [(0, 0), (.27, 0), (.31, .16), (.26, .16), (0, .04)], 'CampLamp', (1, .92, .72), 14, (0, -1, -.35)) for u in range(4) for v in range(2)]; m.back()
    # the arch of the ticket gate looks east
    m.back(); at(i, m); x = q0['door']; m.go((x, -9.0, 0)); c = COL[i]
    for s in S: m.box((s * 2.15, 0, 1.9), (1.0, 1.1, 3.8), 'Brick', BRK, .05); m.box((s * 2.15, 0, 3.9), (1.25, 1.35, .22), 'Plain', STONE, .04); m.box((s * 2.15, 0, .2), (1.2, 1.3, .4), 'Slab', STONE, .04); m.hit((s * 2.15, 0, 0), 1.1, 1.2, 4); m.ball((s * 2.15, 0, 4.28), .32, 'CampLamp', (1, .76, .38), 14)
    m.arch(0, -.40, 0, 3.0, 3.6, .30, .8, 'Plain', cl(c, .8)); m.sign('n4', (0, -.62, 4.75), 5.4, back=cl(c, .3)); m.sign('n4', (0, -.62, 4.75), 5.4) if False else None; m.disc('e4', (0, -.66, 5.75), .62)
    m.go((0, 0, 0), PI); m.sign('score', (0, -.62, 5.0), 4.2); m.back(); m.box((0, -1.1, .03), (3.0, 1.2, .08), 'Slab', STONE, .02); m.back()
    m.build(); floor_ghost(m); m = Mesh('Z04_Veil'); at(i, m); m.p = tuple(m.map((x, -9.0, 1.8))); m.archfill(x, -9.02, .02, 3.0, 3.6, 'CampVeil', (1, 1, 1), 16); m.paper()
    # goals and the giant keeper sitting behind the far one
    F = Mesh('f'); F.go((q0['x'], q0['z'], 0)); bring('Stadium', lambda n: n in ('Goal', 'Net'), 'Z04_GoalN', .80, 0, (0, hy + .75, 0), F); bring('Stadium', lambda n: n in ('Goal', 'Net'), 'Z04_GoalS', .80, PI, (0, -hy - .75, 0), F)
    for a in S: m.xf.clear(); m.angs = []; m.go((q0['x'], q0['z'], 0)); m.hit((0, a * (hy + 1.6), 0), 6.2, .3, 2.8); [m.hit((b * 3.1, a * (hy + .75), 0), .25, 1.8, 2.8) for b in S]
    bring('Stadium', lambda n: n[:5] == 'Octo_' and 'Dizzy' not in n and 'Glove' not in n, 'Z04_G_', 1.9, 0, (0, hy + 4.7, .1), F, split=lambda n: 'Octo' if 'Pupil' not in n else n[5:]); m.hit((0, hy + 4.7, 0), 4.6, 4.2, 7)
    for s in S: bring('Stadium', lambda n: n == 'Octo_Glove', 'Z04_G_Glove' + 'LR'[s > 0], 2.0, 0, (s * 4.3, hy + 2.6, 3.3), F, sit=False)
    m = zone(i); m.xf = []; m.angs = []; fogs = [(x + 2.9, -9.4, 0, 1.0), (x - 3.0, -9.2, 0, 1.3), (-1.0, -9.6, 0, .8), (12.6, -8.0, 0, 1.2), (3.0, 4.0, 0, 1.0)]; fog(i, fogs)

# ================================================================ 5  R: a barrel roof with the world's largest dunk
def z05():
    i = 5; m = zone(i); w, d, h = 24, 13, 4.6; O = (.93, .46, .16); GR = (.12, .36, .38); m.wall(-w / 2, w / 2, -d / 2, d / 2, -3, h, 'Plaster', (.94, .84, .66), .06); m.ring4(w, d, -.6, 1.7, .16, .3, 'Brick', BRK); m.hit((0, 0, -2), w + .4, d + .4, 14)
    rise = 5.0; n = 22; R = (w * w / 4 + rise * rise) / (2 * rise); zc = h + rise - R; a0 = math.asin(w / 2 / R); A = [(-a0 + 2 * a0 * k / n) for k in range(n + 1)]; arcp = lambda r: [(r * math.sin(a), zc + r * math.cos(a)) for a in A]
    for k in range(n):
        for r, mt, c in ((R + .55, 'RoofTile', GR if (k // 2) % 2 else cl(GR, 1.35)),): (x0, z0), (x1, z1) = arcp(r)[k], arcp(r)[k + 1]; m.add([(x0, -d / 2 - 1.3, z0), (x1, -d / 2 - 1.3, z1), (x1, d / 2 + 1.0, z1), (x0, d / 2 + 1.0, z0)], [[0, 1, 2, 3]], [[(k * .28, 0), (k * .28 + .28, 0), (k * .28 + .28, 3), (k * .28, 3)]], mt, c)
        for y, f in ((-d / 2 - 1.3, 1), (d / 2 + 1.0, -1)): I, E = arcp(R + .02), arcp(R + .60); q = [(I[k][0], y, I[k][1]), (I[k + 1][0], y, I[k + 1][1]), (E[k + 1][0], y, E[k + 1][1]), (E[k][0], y, E[k][1])]; m.add(q, [[0, 1, 2, 3][::f]], [[(0, 0), (.5, 0), (.5, .3), (0, .3)]], 'Plain', O if k % 2 else WHITE)
        I = arcp(R + .02); m.add([(I[k][0], -d / 2 - 1.3, I[k][1]), (I[k + 1][0], -d / 2 - 1.3, I[k + 1][1]), (I[k + 1][0], -d / 2, I[k + 1][1]), (I[k][0], -d / 2, I[k][1])], [[3, 2, 1, 0]], [[(0, 0), (.4, 0), (.4, .6), (0, .6)]], 'Wood', (.60, .36, .20))
        for y, f in ((-d / 2, 1), (d / 2, -1)): m.add([(I[k][0], y, h - .1), (I[k + 1][0], y, h - .1), (I[k + 1][0], y, I[k + 1][1]), (I[k][0], y, I[k][1])], [[0, 1, 2, 3][::f]], [[(0, 0), (.4, 0), (.4, I[k + 1][1] * .3), (0, I[k][1] * .3)]], 'Plaster', (.98, .90, .74))
    for s_, L in m.sides(w, d):
        if s_ in (0, 2):
            for k in range(-4, 5):                                                              # fan of windows in the gable
                x = k * 2.3; top = zc + math.sqrt(max(0, R * R - x * x)) - 1.0
                if top - h > 1.0: m.window(x, (h + .55 + top) / 2, 1.75, top - h - .55, O if k % 2 else GR, None, (0, 2), sill=False)
            for k in range(-4, 5):
                if s_ == 0 and abs(k) < 2: continue
                m.window(k * 2.45, 2.75, 1.8, 2.3, GR, None, (1, 1))
        else:
            for k in range(-2, 3): m.window(k * 2.4, 2.8, 1.6, 2.2, GR, None, (1, 1)); m.box((k * 2.4 + 1.2, -.35, 2.3), (.45, .9, 5.0), 'Wood', (.70, .42, .22), .06) if k < 2 else None
    portal(m, i, 3.0, 3.2, board=5.4)
    b = (0, -d / 2 - .2, h + rise + .5); m.box((0, -d / 2 + .6, b[2] + 2.6), (6.4, .35, 4.4), 'Plain', WHITE, .12); m.box((0, -d / 2 + .40, b[2] + 2.6), (6.0, .06, 4.0), 'Plain', REDP, .10); m.box((0, -d / 2 + .37, b[2] + 2.6), (5.6, .06, 3.6), 'Plain', WHITE, .10); m.box((0, -d / 2 + .34, b[2] + 1.9), (2.4, .06, 1.7), 'Plain', REDP, .04); m.box((0, -d / 2 + .31, b[2] + 1.9), (2.1, .06, 1.4), 'Plain', WHITE, .04)
    for q in S: m.box((q * 2.2, -d / 2 + 1.2, b[2] + .9), (.3, .3, 3.0), 'Steel', STEELC, .04)
    m.tube([(1.75 * math.cos(t), -d / 2 - 1.75 + 1.75 * math.sin(t), b[2] + 1.0) for t in np.linspace(0, 2 * PI, 40)], .16, 'Shiny', (.94, .26, .08), 10, False); m.box((0, -d / 2 + .05, b[2] + 1.0), (.8, .5, .3), 'Steel', STEELC, .04)
    for k in range(14):
        for s in S: a, a2 = 2 * PI * k / 14, 2 * PI * (k + s * .5) / 14; m.tube([(1.72 * math.cos(a), -d / 2 - 1.75 + 1.72 * math.sin(a), b[2] + .95), (1.35 * math.cos(a2), -d / 2 - 1.75 + 1.35 * math.sin(a2), b[2] + .1), (1.05 * math.cos(a), -d / 2 - 1.75 + 1.05 * math.sin(a), b[2] - .8)], .035, 'Cloth', WHITE, 5)
    # trampolines and a climbing wall
    for x, y, c in ((-6.2, -8.6, SKYC), (6.2, -8.6, YEL), (8.6, -9.6, PINKC)): m.lathe((x, y, 0), [(0, .30), (.9, .30), (.92, .42), (1.15, .44), (1.2, .36), (1.15, .24), (.95, .22)], 'Cloth', c, 24); m.lathe((x, y, .31), [(0, 0), (.9, 0)], 'Rubber', INK, 24); [m.tube([(x + math.cos(a) * 1.05, y + math.sin(a) * 1.05, .3), (x + math.cos(a) * 1.1, y + math.sin(a) * 1.1, 0)], .05, 'Steel', STEELC, 6) for a in np.arange(6) * PI / 3]
    m.go((-w / 2, 0, 0), -PI / 2); m.box((-3.4, -.95, 2.4), (4.6, .3, 5.0), 'Plaster', (.30, .44, .52), .1, rot=(-.10, 0, 0)); q = random.Random(2); [m.ball((-3.4 + q.uniform(-2, 2), -1.12 + (z - 2.4) * .10, z), q.uniform(.12, .20), 'Shiny', q.choice((REDP, YEL, SKYC, PINKC, (.2, .7, .3))), 8) for z in np.linspace(.6, 4.6, 26)]; m.hit((-3.4, -.9, 0), 4.6, 1.0, 5); m.back()
    m.build(); floor_ghost(m); veil(i, 3.0); c = Vector((0, -d / 2 - 1.75, b[2] + 4.2)); g = gadget(i, 'Ball', c)
    F = Mesh('f'); at(i, F); bring('Gym', lambda n: n == 'GiantBall', 'Z05_G_Ball', 1.32, .5, tuple(c), F, sit=False); bpy.data.objects['Z05_G_Ball'].name
    fog(i, [(-3.4, -7.4, 0, 1.2), (3.5, -7.3, 0, 1.0), (-11.2, -7.6, 0, 1.6), (10.6, -7.4, 0, 1.4), (-5.4, -7.2, h + 3.4, 1.4), (6.0, -7.2, h + 3.0, 1.3)]); creeper(i, 6, [[(-10, -6.7, 0), (-9, -6.7, 3), (-10, -6.7, 5), (-7, -6.7, 7)], [(10, -6.7, 0), (8.6, -6.7, 3.6), (9.4, -6.7, 5.5), (6, -6.7, 7.4)]])

# ================================================================ 6  Q: an open book for a roof and a lantern to steer by
def z06():
    i = 6; m = zone(i); w, d = 14, 9; X = -3.0; BR = (.92, .52, .42); m.go((X, 0, 0)); H = body(m, w, d, 2, 4.0, 'Brick', BR, CRM, 1.0, STONE)
    for k, L in m.sides(w, d):
        n = 5 if L > 12 else 3
        for f in range(2):
            for j in range(n):
                u = L * ((j + .5) / n - .5)
                if k == 0 and abs(u - 3.0) < 2.4: continue
                if k == 1: continue
                m.window(u, f * 4 + 2.35, 1.5, 2.7, CRM, None, (1, 2), arch=True)
    # the book: two swelling halves over the walls, brown cover, pages, gilt edge
    B = (.50, .13, .14); hw = w / 2 + 1.2; dy = d / 2 + 1.1; N = 14
    def prof(t, lift): return -.0 + t * hw, H + .55 + lift + 2.3 * math.sin(min(1, t * 1.15) * PI * .62) * (1 - .30 * t) + (.35 if t < .06 else .55) - .9 * t
    for s in S:
        for lift, col, mt, ex in ((0, B, 'Cloth', .25), (.42, (.93, .84, .64), 'Paper', 0), (.86, (.97, .91, .76), 'Paper', -.12)):
            P = [prof(k / N, lift) for k in range(N + 1)]; y0, y1 = -dy - ex, dy + ex; px = 1 + ex * .05
            for k in range(N):
                (a, za), (b, zb) = P[k], P[k + 1]; a, b = s * a * px, s * b * px; m.add([(a, y0, za), (b, y0, zb), (b, y1, zb), (a, y1, za)], [[0, 1, 2, 3] if s > 0 else [3, 2, 1, 0]], [[(k * .3, 0), (k * .3 + .3, 0), (k * .3 + .3, 3), (k * .3, 3)]], mt, col)
                for y, f in ((y0, 1), (y1, -1)): m.add([(a, y, za - .42), (b, y, zb - .42), (b, y, zb), (a, y, za)], [[0, 1, 2, 3][::f * s]], [[(0, 0), (.3, 0), (.3, .2), (0, .2)]], mt, lambda p, c=col: cl(c, .86))
            a, za = P[-1]; a = s * a * px; m.add([(a, y0, za - .42), (a, y1, za - .42), (a, y1, za), (a, y0, za)], [[0, 1, 2, 3][::s]], [[(0, 0), (3, 0), (3, .2), (0, .2)]], mt, cl(col, .8))
            (a, za), (b, zb) = P[0], P[-1]; Q = [(s * x_ * px, z_ - .42) for x_, z_ in P]; [m.add([(Q[k][0], y0, Q[k][1]), (Q[k + 1][0], y0, Q[k + 1][1]), (Q[k + 1][0], y1, Q[k + 1][1]), (Q[k][0], y1, Q[k][1])], [[3, 2, 1, 0] if s > 0 else [0, 1, 2, 3]], [[(0, 0), (1, 0), (1, 3), (0, 3)]], mt, cl(col, .7)) for k in range(N)] if lift == 0 else None
        for k in range(7):                                                                      # lines of print
            for r in range(2): t0 = .20 + .10 * k; a, za = prof(t0, .875); m.box((s * a, -3.0 + 5.6 * r + (.5 if k == 6 else 0), za + .02), (.16, 4.2 - (1.4 if k == 6 else 0), .04), 'Plain', (.42, .32, .36), .01, rot=(0, -s * .28 * (t0 - .5) * -2, 0))
        # gable wall under the pages
        for y, f in ((-d / 2, 1), (d / 2, -1)): P = [prof(k / N, 0) for k in range(N + 1)]; [m.add([(s * P[k][0], y, H), (s * P[k + 1][0], y, H), (s * P[k + 1][0], y, P[k + 1][1] - .4), (s * P[k][0], y, P[k][1] - .4)], [[0, 1, 2, 3][::f * s]], [[(P[k][0] * .3, 0), (P[k + 1][0] * .3, 0), (P[k + 1][0] * .3, .8), (P[k][0] * .3, .8)]], 'Brick', BR) for k in range(N - 1)]
    m.box((0, -dy - .3, H + 1.2), (.5, .5, 2.2), 'Cloth', cl(B, .8), .1); m.tube([(0, -dy - .4, H + 1.4), (.1, -dy - .55, H - .4), (-.05, -dy - .5, H - 1.7)], .20, 'Cloth', YEL, 6)
    m.lathe((0, -d / 2 - .16, H + 1.45), [(0, 0), (1.0, 0), (1.05, .06), (1.0, .14), (.86, .16), (.86, .08), (0, .08)], 'Plain', CRM, 28, (0, -1, 0)) ; m.back()
    portal(m, i, board=6.4, lift=.2)
    # the lantern tower
    T = 6.8; t = 4.6; Y = .4; h = 15.5; m.wall(T - t / 2, T + t / 2, Y - t / 2, Y + t / 2, -3, h, 'Brick', cl(BR, .94), .06); m.hit((T, Y, -2), t + .3, t + .3, 18)
    m.go((T, Y, 0)); m.ring4(t, t, -.6, 1.6, .16, .3, 'Slab', STONE)
    for z in (4.0, 8.0, 12.0): m.ring4(t, t, z - .12, .26, .12, .3)
    for k, L in m.sides(t, t):
        for z in (6.0, 10.0, 13.8): m.window(0, z, 1.3, 2.2, CRM, None, (0, 2), arch=True)
        for q in S: m.box((q * (L / 2 - .2), -.12, h / 2), (.5, .3, h), 'Brick', cl(BR, 1.1), .04)
        if k == 0: m.window(0, 2.2, 1.3, 2.0, CRM, None, (0, 2), arch=True)
    G = (.16, .46, .38); m.ring4(t, t, h - .1, .5, .55, .8); m.lathe((0, 0, h + .3), [(0, 0), (2.9, 0), (3.0, .16), (2.8, .3), (2.2, .35), (0, .35)], 'Plain', CRM, 8)
    for k in range(8): a = PI / 4 * k; m.tube([(math.cos(a) * 1.9, math.sin(a) * 1.9, h + .6), (math.cos(a) * 1.9, math.sin(a) * 1.9, h + 4.0)], .13, 'Brass', GOLD, 8); b = a + PI / 4; m.tube([(math.cos(a) * 1.9, math.sin(a) * 1.9, h + 3.4), (math.cos(a + PI / 8) * 1.80, math.sin(a + PI / 8) * 1.80, h + 3.9), (math.cos(b) * 1.9, math.sin(b) * 1.9, h + 3.4)], .07, 'Brass', GOLD, 6); m.tube([(math.cos(a) * 2.7, math.sin(a) * 2.7, h + 1.35), (math.cos(b) * 2.7, math.sin(b) * 2.7, h + 1.35)], .06, 'Brass', GOLD, 6); m.tube([(math.cos(a) * 2.7, math.sin(a) * 2.7, h + .6), (math.cos(a) * 2.7, math.sin(a) * 2.7, h + 1.4)], .05, 'Brass', GOLD, 6)
    m.lathe((0, 0, h + 4.0), [(0, 0), (2.5, 0), (2.7, .12), (2.5, .4), (1.7, 1.2), (.9, 2.7), (.35, 3.9), (.2, 4.1), (0, 4.1)], 'RoofTile', G, 8); m.ball((0, 0, h + 8.3), .32, 'Brass', GOLD, 14); m.tube([(0, 0, h + 8.4), (0, 0, h + 9.8)], .05, 'Brass', GOLD, 6); m.box((.45, 0, h + 9.2), (.9, .05, .45), 'Brass', GOLD, .01); m.back()
    # back side: bay with a clock of the moon, reading garden by the wall
    m.go((X, d / 2, 0), PI); m.wall(-1.8, 1.8, -.9, .2, -2, 6.6, 'Brick', BR); m.window(0, 3.4, 2.4, 4.2, CRM, (.70, .80, 1), (2, 3), arch=True, y=-.9); m.box((0, -.4, 6.75), (4.2, 1.5, .3), 'Plain', CRM, .05); m.hit((0, -.4, 0), 3.8, 1.2, 6); m.back()
    m.build(); floor_ghost(m); veil(i); F = Mesh('f'); at(i, F); g = gadget(i, 'Flame', (T, Y, h + 2.3)); g.ball((T, Y, h + 2.3), (.95, .95, 1.15), 'CampLamp', (1, .72, .26), 20); g.paper()
    bring('LibraryHall', lambda n: n[:3] == 'Owl' and 'Lid' not in n, 'Z06_G_', 2.3, 0, (X + 0, -5.2, H + 3.6), F, split=lambda n: 'OwlHead' if n[:7] in ('OwlHead', 'OwlEyeL', 'OwlEyeR', 'OwlPupi') else 'OwlBody')
    fog(i, [(-3.6, -5.4, 0, 1.3), (3.4, -5.4, 0, 1.0), (-9.2, -5.2, 0, 1.5), (9.2, -2.6, 0, 1.4), (-6.6, -4.4, H + 2.2, 1.2)]); creeper(i, 5, [[(9.0, -2.0, 0), (8.4, -2.05, 5), (5.4, -2.05, 9), (8.6, -2.05, 13), (6.4, -2.05, 16)], [(-9.6, -4.6, 0), (-8, -4.65, 3.6), (-9, -4.65, 6), (-6.6, -4.65, 8)]])
