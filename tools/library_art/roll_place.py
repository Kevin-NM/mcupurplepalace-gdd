# Level 02: the design building seen from inside and outside, in metres
from roll import *
from roll_dims import *


def slope(m, x0, x1, y0, y1, z0, z1, mat, col, den, side=None, lip=.0):
    """a ramp along y with closed sides"""
    m.add([(x0, y0, z0), (x1, y0, z0), (x1, y1, z1), (x0, y1, z1)], [[0, 1, 2, 3]], [[(x0 * den, y0 * den), (x1 * den, y0 * den), (x1 * den, y1 * den), (x0 * den, y1 * den)]], mat, col); lo = min(z0, z1) - .3
    for x in (x0, x1): m.add([(x, y0, lo), (x, y1, lo), (x, y1, z1), (x, y0, z0)], [[0, 1, 2, 3]], [[(0, 0), (1, 0), (1, .3), (0, .3)]], 'Slab', side or cl(WHITE, .8))
def slopex(m, x0, x1, y0, y1, z0, z1, mat, col, den, side=None):
    m.add([(x0, y0, z0), (x1, y0, z1), (x1, y1, z1), (x0, y1, z0)], [[0, 1, 2, 3]], [[(x0 * den, y0 * den), (x1 * den, y0 * den), (x1 * den, y1 * den), (x0 * den, y1 * den)]], mat, col); lo = min(z0, z1) - .3
    for y in (y0, y1): m.add([(x0, y, lo), (x1, y, lo), (x1, y, z1), (x0, y, z0)], [[0, 1, 2, 3]], [[(0, 0), (1, 0), (1, .3), (0, .3)]], 'Slab', side or cl(WHITE, .8))
def flat(m, x0, x1, y0, y1, z, mat, col, den, n=1):
    m.grid((x0, y0, z), (x1 - x0, 0, 0), (0, y1 - y0, 0), n, n, mat, col, ((x1 - x0) * den, (y1 - y0) * den), (x0 * den, y0 * den))


def windows(m, side, w0, w1, z0, z1, nx, nz, at, fr=WHITE):
    """rows of windows on an outside wall. side: +1 faces +y, -1 faces -y"""
    for i in range(nx):
        for j in range(nz):
            x = w0 + (w1 - w0) * (i + .5) / nx; z = z0 + (z1 - z0) * (j + .5) / nz; w = (w1 - w0) / nx * .62; h = (z1 - z0) / nz * .60
            m.bx((x, at + side * .02, z), (w + .24, .16, h + .24), 'Plain', fr, .03); m.bx((x, at + side * .07, z), (w, .10, h), 'Shiny', cl(SKY, .62 + .3 * ((i * 7 + j * 3) % 4) / 3), .01); m.bx((x, at + side * .13, z), (.07, .06, h), 'Plain', fr, .01); m.bx((x, at + side * .2, z - h / 2 - .16), (w + .4, .4, .1), 'Plain', cl(fr, .9), .02)


def build_place():
    M.den = .5; R = ROOM; x0, x1, y0, y1, H = R['x0'], R['x1'], R['y0'], R['y1'], R['h']; q = random.Random(7)
    # ---- floor: terrazzo in the studio, oak in the gallery
    f = M('Floor'); flat(f, x0, x1, y0, 1.6, 0, 'Terrazzo', (.94, .86, .78), 1.0); flat(f, x0, x1, 1.6, y1 + .4, 0, 'Floor', (1, .90, .80), .55); f.bx((0, 1.6, .004), (18, .10, .012), 'Brass', BRASS, .002)
    f.dec('top', (-2.6, .15, .006), 5.6, 4.0, 'sheet1'); f.dec('top', (0.6, 6.2, .008), 3.6, 3.6, 'rug'); [f.dec('top', (a, b, .007), s, s, 'splat', t) for a, b, s, t in ((4.4, -3.4, .8, 20), (7.0, -2.6, .5, 80), (2.6, -6.2, .6, 140), (5.6, -.4, .45, 10))]
    [f.bx((2.0 + .0, -5.6 + k * .5, .005), (.06, .3, .004), 'Paper', GOLDC, .001) for k in range(12)]
    S_ = STAGE; f.bx(((S_['x0'] + S_['x1']) / 2, (S_['y0'] + S_['y1']) / 2, S_['h'] / 2), (S_['x1'] - S_['x0'], S_['y1'] - S_['y0'], S_['h']), 'Floor', (.98, .82, .70), .02, den=.6); slope(f, S_['x0'], S_['x1'], S_['y0'] - S_['ramp'], S_['y0'], 0, S_['h'], 'Floor', (.98, .82, .70), .6, WOODD); f.bx(((S_['x0'] + S_['x1']) / 2, S_['y0'] + .02, S_['h'] + .003), (S_['x1'] - S_['x0'], .07, .008), 'Brass', BRASS, .001); f.build(False, True)
    # ---- walls
    w = M('Walls'); wt = (.94, .90, .84); t = .3
    for sx, xx in ((-1, x0), (1, x1)):
        w.bx((xx + sx * t / 2, (y0 + y1) / 2, H / 2), (t, y1 - y0 + .6, H), 'Plaster', wt, .02); w.bx((xx - sx * .02, (y0 + 1.6) / 2, .55), (.06, 1.6 - y0, 1.1), 'Paint', PINK if sx < 0 else TEAL, .01); w.bx((xx - sx * .03, (y0 + y1) / 2, .07), (.06, y1 - y0, .14), 'Wood', WOODD, .01)
    w.bx((0, y0 - t / 2, H / 2), (x1 - x0 + .6, t, H), 'Plaster', wt, .02); w.bx((0, y0 + .02, .55), (x1 - x0, .06, 1.1), 'Paint', GOLDC, .01); w.bx((0, y0 + .03, .07), (x1 - x0, .06, .14), 'Wood', WOODD, .01)
    pic = lambda side, c, W, Hh, r: (w.dec(side, c, W, Hh, r), w.bx((c[0] - (.045 if side == 'right' else -.045 if side == 'left' else 0), c[1] - (.045 if side == 'back' else 0), c[2]), ((.06, W + .16, Hh + .16) if side in ('left', 'right') else (W + .16, .06, Hh + .16)), 'Wood', q.choice((WOODD, INKC, BRASS)), .015))
    for k, (r, yy) in enumerate((('art0', 2.8), ('art1', 4.6), ('art2', 6.4), ('art3', 8.2))): pic('right', (x0 + .09, yy, 2.1), 1.1, 1.375, r); w.bx((x0 + .16, yy, 3.35), (.24, .5, .08), 'Steel', INKC, .02); pic('left', (x1 - .09, yy, 2.1), 1.1, 1.375, ('art4', 'art5', 'art8', 'art1')[k]); w.bx((x1 - .16, yy, 3.35), (.24, .5, .08), 'Steel', INKC, .02)
    pic('right', (x0 + .09, -1.2, 2.3), 2.4, 1.6, 'art6'); pic('left', (x1 - .09, -5.0, 2.3), 2.4, 1.6, 'art7'); pic('back', (-5.6, y0 + .09, 2.3), 2.1, 1.3, 'bill'); pic('back', (5.2, y0 + .09, 2.3), 2.1, 1.3, 'sheet3')
    w.dec('back', (0, y0 + .06, 3.2), 4.2, .72, 'banner'); w.lathe((1.9, y0 + .05, 2.1), [(0, 0), (.36, 0), (.38, .05), (.33, .08), (0, .06)], 'Shiny', WHITE, 24, (0, 1, 0)); w.tube([(1.9, y0 + .15, 2.1), (1.9, y0 + .15, 2.36)], .012, 'Plain', INKC, 5); w.tube([(1.9, y0 + .15, 2.1), (2.06, y0 + .15, 2.02)], .015, 'Plain', INKC, 5)
    for yy in (-6.2, -3.6): w.bx((x0 + .05, yy, 2.5), (.14, 2.0, 2.0), 'Wood', WHITE, .04); w.bx((x0 + .11, yy, 2.5), (.08, 1.8, 1.8), 'Glow', (.70, .88, .98), .01); [w.bx((x0 + .15, yy + a, 2.5), (.06, .06 if a or 1 else 0, 1.8), 'Wood', WHITE, .01) for a in (-.45, 0, .45)]; w.bx((x0 + .15, yy, 2.5), (.06, 1.8, .06), 'Wood', WHITE, .01)
    w.build(False, True)                                                                                      # four corners per wall: baked shade would turn a whole wall black
    # ---- sawtooth roof: only seen when the camera looks up, casts no shadow in the game
    r = M('Roof')
    for k in range(6): a = y0 + (y1 - y0) * k / 6; b = y0 + (y1 - y0) * (k + 1) / 6; r.add([(x0, a, H), (x1, a, H), (x1, a, H + 1.3), (x0, a, H + 1.3)], [[0, 1, 2, 3]], [[(0, 0), (1, 0), (1, 1), (0, 1)]], 'Glow', (.78, .90, .98)); r.add([(x0, a, H + 1.3), (x1, a, H + 1.3), (x1, b, H), (x0, b, H)], [[0, 1, 2, 3]], [[(0, 0), (6, 0), (6, 1), (0, 1)]], 'Paint', wt); [r.bx((x0 + (x1 - x0) * i / 9, a, H + .65), (.06, .08, 1.3), 'Plain', WHITE, .01) for i in range(10)]; r.bx((0, a, H - .1), (x1 - x0, .16, .22), 'Steel', TEAL, .03)
    for x in (-6, 0, 6):
        r.tube([(x, y0, H - .5), (x, y1, H - .5)], .035, 'Steel', INKC, 6); [(r.tube([(x, y, H - .5), (x, y, H - .8)], .012, 'Steel', INKC, 4), r.lathe((x, y, H - 1.05), [(.26, 0), (.10, .22), (0, .24)], 'Shiny', (PINK, GOLDC, TEAL)[(i + int(x)) % 3], 14), r.ball((x, y, H - 1.02), .08, 'Glow', (1, .9, .6), 8)) for i, y in enumerate((-6, -3.4, -.8, 3.2, 6, 8.6))]
    r.build(False, True)
    # ---- the glass front, its sliding doors, and the building that stands on top of it
    g = M('Front'); dw, dh = DOOR['w'], DOOR['h']; yy = y1 + .15
    for sx in (-1, 1):
        a, b = sx * dw / 2, sx * x1
        for k in range(5): x = a + (b - a) * k / 4; g.bx((x, yy, H / 2), (.12, .26, H), 'Steel', TEAL, .02)
        for z in (.08, 1.5, 3.0): g.bx(((a + b) / 2, yy, z), (abs(b - a), .20, .12 if z > .1 else .16), 'Steel', TEAL, .02)
        [g.dec('front' if 1 else 0, (a + (b - a) * (k + .5) / 4, yy - .02, 1.9), .42, .42, 'splat') for k in range(4)]
    g.bx((0, yy, dh + (H - dh) / 2), (dw, .30, H - dh), 'Paint', MAG, .03); g.dec('front', (0, yy - .16, dh + .35), 3.4, .58, 'banner'); g.dec('back', (0, yy + .16, dh + .35), 3.4, .58, 'banner'); g.bx((0, yy, H), (x1 * 2, .3, .16), 'Steel', TEAL, .03); g.build(False)
    for sx, n in ((-1, 'DoorL'), (1, 'DoorR')):
        d = M(n, (sx * dw / 4, y1 + .15, 0)); W = dw / 2; c = sx * dw / 4; [d.bx((c + e * (W / 2 - .08), y1 + .15, dh / 2), (.16, .10, dh), 'Steel', GOLDC, .02) for e in (-1, 1)]; [d.bx((c, y1 + .15, z), (W, .10, .16), 'Steel', GOLDC, .02) for z in (.08, 1.1, dh - .08)]; d.bx((c, y1 + .15, .60), (W - .3, .05, .86), 'Paint', MAG, .02); d.dec('front', (c, y1 + .12, 1.62), 1.7, .614, 'gate2'); d.dec('back', (c, y1 + .18, 1.62), 1.3, .65, 'open'); d.build(False)
    o = M('Facade'); by = y1 + .1; o.bx((0, by - 5, H + 4.6), (22, 10, 9.0), 'Brick', (1, .80, .70), .06, den=.55); o.bx((0, by - 5, H + 9.3), (23, 11, .5), 'Plain', WHITE, .08); [o.bx((sx * 13.5, by - 5.2, 5.2), (8.4, 10, 10.4), 'Plaster', WHITE, .06) for sx in (-1, 1)]; [o.bx((sx * 13.5, by - 5.2, 10.6), (9.0, 10.6, .4), 'Plain', MAG, .06) for sx in (-1, 1)]
    windows(o, 1, -10.4, 10.4, H + .9, H + 8.2, 8, 3, by); [windows(o, 1, sx * 13.5 - 3.6, sx * 13.5 + 3.6, 1.2, 9.8, 3, 3, by - .2) for sx in (-1, 1)]; o.dec('back', (0, by + .32, H + .25), 8.8, 1.5, 'banner'); o.bx((0, by + .2, H + .25), (9.2, .2, 1.8), 'Wood', INKC, .04)
    for k, c in enumerate(MIX[:5]): o.lathe((-8 + k * .9 + 12 * (k > 2), by + .2, H + 8.6), [(0, 0), (.3, 0), (.3, 3.6 + k % 2), (.1, 4.4 + k % 2), (0, 4.6 + k % 2)], 'Shiny', c, 8)                       # giant crayons on the roof, the sign of the house since the campus was rebuilt
    o.build(False, True)
    # ---- the forecourt
    y = M('Ground'); Y = YARD; X0, X1, Y0, Y1 = Y['x0'], Y['x1'], Y['y0'], Y['y1']; P = MOUND; T_ = TERRACE; rd = ROADS; GR = (.86, 1.0, .72)
    flat(y, -rd, rd, Y0 - .3, 57, 0, 'Paver', (1.0, .92, .84), .28); [flat(y, *((a, b)), 14.5, 57, .012, 'Meadow', GR, .16) for a, b in ((-13.5, -8.2), (8.2, 16.5))]; [flat(y, a, b, 14.5, 26, .012, 'Meadow', GR, .16) for a, b in ()]
    for sx in (-1, 1): flat(y, *sorted((sx * rd, sx * (rd + 3.4))), Y0 - .3, 61, .004, 'Road', (1, 1, 1), .3); flat(y, *sorted((sx * (rd + 3.4), sx * 40)), Y0 - 6, 80, 0, 'Meadow', GR, .16); [y.bx((sx * (rd + 1.7), Y0 + 1 + k * 2.4, .012), (.14, 1.1, .01), 'Plain', WHITE, .002) for k in range(20)]; y.bx((sx * rd, (Y0 + 57) / 2, .03), (.24, 57 - Y0, .10), 'Slab', WHITE, .02)
    flat(y, -rd, rd, 57, 61, .003, 'Road', (1, 1, 1), .3); flat(y, -40, 40, 61, 84, 0, 'Meadow', GR, .16); [y.bx((-17 + k * 2.4, 59, .012), (1.1, .14, .01), 'Plain', WHITE, .002) for k in range(15)]; [y.bx((-2.4 + k * .8, 59, .014), (.44, 3.4, .01), 'Plain', WHITE, .002) for k in range(7)]
    a, h, rp = P['a'], P['h'], P['ramp']; cx, cy = P['x'], P['y']; flat(y, cx - a, cx + a, cy - a, cy + a, h, 'Marble', (.98, .92, .96), .16); SC = (.92, .84, .88)
    slope(y, cx - a, cx + a, cy - a - rp, cy - a, 0, h, 'Slab', SC, .3); slope(y, cx - a, cx + a, cy + a, cy + a + rp, h, 0, 'Slab', SC, .3); slopex(y, cx - a - rp, cx - a, cy - a, cy + a, 0, h, 'Slab', SC, .3); slopex(y, cx + a, cx + a + rp, cy - a, cy + a, h, 0, 'Slab', SC, .3)
    for sx in (-1, 1):
        for sy in (-1, 1): A = (cx + sx * a, cy + sy * a, h); B_ = (cx + sx * (a + rp), cy + sy * a, 0); C_ = (cx + sx * a, cy + sy * (a + rp), 0); v = [A, B_, C_] if sx * sy > 0 else [A, C_, B_]; y.add(v, [[0, 1, 2]], [[(p[0] * .3, p[1] * .3) for p in v]], 'Slab', SC)
    a0, a1, b0, b1, h, rp = (T_[k] for k in ('x0', 'x1', 'y0', 'y1', 'h', 'ramp')); y.bx(((a0 + a1) / 2, (b0 + b1) / 2, h / 2), (a1 - a0, b1 - b0, h), 'Brick', (1, .82, .72), .03, den=.5); flat(y, a0 + .2, a1 - .2, b0 + .1, b1 - .1, h + .008, 'Meadow', GR, .16); slope(y, a0, a1, b0 - rp, b0, 0, h, 'Paver', (1.0, .90, .80), .28); slope(y, a0, a1, b1, b1 + rp, h, 0, 'Paver', (1.0, .90, .80), .28)
    for k in range(9): y.dec('top', (q.uniform(-12, 12), q.uniform(16, 32), .02 + k * .001), 1.6, 1.6, 'splat', q.uniform(0, 360))
    y.build(False, True)
    # ---- what stands around: fence, neighbours, tree line
    b = M('Around'); [b.bx((sx * 26.6, 37, .5), (.5, 54, 1.0), 'Brick', (1, .80, .70), .05, den=.6) for sx in (-1, 1)]; b.bx((0, 63.6, .5), (53.6, .5, 1.0), 'Brick', (1, .80, .70), .05, den=.6)
    for sx in (-1, 1): [b.ball((sx * (27.4 + .4 * (k % 2)), 11 + k * 1.75, 1.1 + .25 * (k % 3)), (1.0, 1.1, .8), 'Leaf', (LEAF, LEAFL, cl(LEAF, 1.3))[k % 3], 9) for k in range(31)]
    [b.ball((-26 + k * 1.75, 64.6 + .4 * (k % 2), 1.1 + .25 * (k % 3)), (1.1, 1.0, .8), 'Leaf', (LEAF, LEAFL, cl(LEAF, 1.3))[k % 3], 9) for k in range(31)]
    for x, yc, w_, d_, h_, c, c2 in ((-40, 24, 14, 22, 13, CRM, TEAL), (-41, 52, 16, 20, 17, PINK, WHITE), (40, 22, 14, 24, 15, SKY, WHITE), (41, 50, 16, 22, 12, GOLDC, MAG), (-16, 80, 22, 14, 15, WHITE, BLUE), (14, 82, 26, 14, 19, cl(ORG, 1.1), WHITE)):
        c = tuple((v + .9) / 2 for v in c); b.bx((x, yc, h_ / 2), (w_, d_, h_), 'Plaster', c, .1, den=.2); b.bx((x, yc, h_ + .2), (w_ + .8, d_ + .8, .5), 'Plain', c2, .08); n = int(h_ / 3.4)
        if yc > 70: windows(b, -1, x - w_ / 2 + .8, x + w_ / 2 - .8, 1, h_ - .5, int(w_ / 3), n, yc - d_ / 2)
        else: sx = 1 if x > 0 else -1; b.turn(Matrix.Rotation(PI / 2 * sx, 3, 'Z'), (x - sx * w_ / 2, yc, 0)); windows(b, 1, -d_ / 2 + .8, d_ / 2 - .8, 1, h_ - .5, int(d_ / 3), n, 0); b.back()
    for k in range(38):
        a = -.2 + 3.55 * k / 37; rr = 62 + 9 * (k % 3); X_, Y_ = math.cos(a) * rr * .92, 32 + math.sin(a) * rr; hh = 7 + 3 * (k * 7 % 5) / 4; b.tube([(X_, Y_, 0), (X_, Y_, hh * .5)], .35, 'Bark', BROWN, 7); [b.ball((X_ + dx, Y_, hh * z), hh * s, 'Leaf', cl((LEAF, LEAFL, cl(LEAF, 1.4), (.45, .60, .20))[k % 4], kk), 9) for dx, z, s, kk in ((0, .72, .30, 1), (1.5, .55, .22, .85), (-1.4, .58, .24, 1.1))]
    b.build(False)
    sk = M('SkyDome'); n = 40; k_ = 14; V_ = []; U_ = []
    for j in range(k_ + 1): e = -.12 + (PI / 2 + .12) * j / k_; V_ += [(math.cos(e) * math.cos(2 * PI * i / n) * 260, 30 + math.cos(e) * math.sin(2 * PI * i / n) * 260, math.sin(e) * 190) for i in range(n + 1)]
    F_ = [[j * (n + 1) + i + 1, j * (n + 1) + i, (j + 1) * (n + 1) + i, (j + 1) * (n + 1) + i + 1] for j in range(k_) for i in range(n)]; sk.add(V_, F_, [[((t % (n + 1)) / n * 2, min(.995, .01 + (t // (n + 1)) / k_)) for t in f_] for f_ in F_], 'Plain', (1, 1, 1)); sk.build(False, True)
