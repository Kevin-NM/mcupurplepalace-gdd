# Level 13, the places of the day besides the yard: the delivery road and the new flat.
# blender -b -P moving_sets.py -- road|home      one fbx each (MoveRoad, MoveHome)
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from moving import *

def road():
    random.seed(13)

    def flat(m):
        o = m.build(False)
        o['flat'] = 1
        return o

    def wheel(m, x, y, r=.32, w=.22):
        s = 1 if x >= 0 else -1
        m.lathe((x, y, r), [(.12, -w / 2), (r - .05, -w / 2 - .02), (r, -w / 2 + .03), (r, w / 2 - .03), (r - .05, w / 2 + .02), (.12, w / 2)], 'Rubber', INKC, 24, (1, 0, 0))
        m.lathe((x + s * (w / 2 - .01), y, r), [(.16, 0), (.14, .03), (.05, .05), (0, .05)], 'Steel', STEELC, 16, (s, 0, 0))
        m.tube([(x + s * (w / 2 - .01), y + (r + .07) * math.cos(a), r + (r + .07) * math.sin(a)) for a in np.linspace(.15, PI - .15, 10)], .045, 'Shiny', ORANGE, 6)

    def lamp_post(m, x, y, side=-1):
        m.lathe((x, y, 0), [(.16, 0), (.14, .12), (.07, .24), (.055, .36)], 'Paint', (.24, .34, .38), 12)
        m.tube([(x, y, .32), (x, y, 4.15), (x + side * .55, y, 4.45), (x + side * .95, y, 4.45)], .045, 'Paint', (.24, .34, .38), 8)
        m.box((x + side * 1.05, y, 4.42), (.34, .20, .09), 'Shiny', (.82, .84, .86), .02)
        m.box((x + side * 1.05, y, 4.37), (.26, .14, .03), 'Glow', (1, .95, .76), .01)

    def awning(m, x, y, w, d, z, col1, col2, face):
        n = max(4, int(w / .42))
        s = 1 if face == 'right' else -1
        for i in range(n):
            yy = y - w / 2 + (i + .5) * w / n
            c = col1 if i % 2 == 0 else col2
            m.box((x + s * d / 2, yy, z - .14), (d, w / n + .004, .05), 'Cloth', c, .008, (0, s * .30, 0))
            m.box((x + s * d, yy, z - .32), (.04, w / n + .004, .18), 'Cloth', c, .006)

    def flower_bed(m, x, y, w, d, seed):
        rnd = random.Random(seed)
        m.box((x, y, .14), (w, d, .28), 'Paint', (.84, .78, .68), .03)
        m.box((x, y, .26), (w - .14, d - .14, .08), 'Wood', (.38, .25, .16), .02)
        for i in range(max(3, int(d / .7))):
            yy = y - d / 2 + .35 + i * (d - .7) / max(1, int(d / .7) - 1) if d > .9 else y
            leafball(m, (x + rnd.uniform(-.1, .1), yy, .44), rnd.uniform(.22, .30), 6, seed + i * 7, (.34, .64, .30))
            for k in range(3):
                m.ball((x + rnd.uniform(-.18, .18), yy + rnd.uniform(-.18, .18), .60), .055, 'Plain', rnd.choice((CORAL, YEL, PINK, WHITE)), 8)

    def shop(m, x, y, w, d, h, col, acc, sgn, aw1, aw2, face, seed):
        s = 1 if face == 'right' else -1
        fx = x
        cx = x - s * d / 2
        m.box((cx, y, h / 2), (d, w, h), 'Facade', col, .05)
        m.box((cx, y, h + .12), (d + .20, w + .10, .24), 'Paint', acc, .04)
        m.box((fx + s * .06, y, .28), (.14, w + .04, .56), 'Paint', cl(acc, .85), .02)
        # ground floor storefront
        m.box((fx + s * .03, y, 1.35), (.08, w - .65, 2.25), 'Shiny', (.42, .62, .72), .02)
        for yy in (y - w * .16, y + w * .16):
            m.box((fx + s * .07, yy, 1.35), (.04, .04, 2.25), 'Paint', WHITE, .006)
        m.box((fx + s * .05, y - w * .34, 1.15), (.10, .82, 2.10), 'Wood', WOODL, .02)
        awning(m, fx + s * .05, y, w - .2, 1.05, 2.75, aw1, aw2, face)
        # upper windows
        if h > 5.0:
            for fl in (1,):
                z = fl * 3.1 + 1.45
                for k in (-1, 1):
                    wy = y + k * w * .24
                    m.box((fx + s * .04, wy, z), (.08, 1.35, 1.25), 'Paint', WHITE, .02)
                    m.box((fx + s * .07, wy, z), (.05, 1.18, 1.08), 'Shiny', (.36, .58, .70), .01)
                    m.box((fx + s * .09, wy, z), (.03, .03, 1.08), 'Paint', WHITE, .005)
                    m.box((fx + s * .14, wy, z - .68), (.22, 1.42, .10), 'Paint', cl(acc, .92), .02)
        # signboard
        m.box((fx + s * .18, y, 3.30), (.12, min(w * .78, 3.2), .72), 'Paint', acc, .02)
        decal(m, face, (fx + s * .25, y, 3.30), min(w * .72, 2.9), .62, sgn)
        if seed % 2 == 0:
            m.box((fx + s * .55, y + w * .36, 4.10), (.55, .14, 1.15), 'Paint', acc, .02)
            decal(m, 'front', (fx + s * .55, y + w * .28, 4.10), .44, .95, 'poster2')

    def apt(m, x, y, w, d, h, col, acc, face, seed):
        rnd = random.Random(seed)
        s = 1 if face == 'right' else -1
        fx = x
        cx = x - s * d / 2
        m.box((cx, y, h / 2), (d, w, h), 'Facade', col, .05)
        m.box((cx, y, h + .14), (d + .18, w + .10, .26), 'Paint', acc, .04)
        floors = max(2, int(h / 2.8))
        for fl in range(floors):
            z = fl * 2.8 + .15
            m.box((fx + s * .04, y, z + 2.65), (.12, w + .06, .16), 'Paint', acc, .02)
            for k in (-1, 1):
                wy = y + k * w * .25
                m.box((fx + s * .03, wy, z + 1.45), (.08, 1.45, 1.32), 'Paint', WHITE, .02)
                m.box((fx + s * .06, wy, z + 1.45), (.05, 1.28, 1.16), 'Shiny', (.36, .58, .70), .01)
                if fl >= 1:
                    m.box((fx + s * .42, wy, z + .10), (.84, 1.95, .12), 'Paint', cl(col, .96), .02)
                    for p in np.linspace(-.88, .88, 9):
                        m.box((fx + s * .80, wy + p, z + .50), (.035, .035, .74), 'Paint', acc, .006)
                    m.box((fx + s * .80, wy, z + .88), (.07, 1.92, .06), 'Paint', acc, .012)
                    # AC unit
                    m.box((fx + s * .25, wy + .72, z + .42), (.34, .52, .42), 'Paint', (.92, .92, .90), .02)
                    ring(m, (fx + s * .43, wy + .72, z + .42), .14, .012, 'Steel', (.58, .60, .62), 'x', 14, 5)
                    # laundry
                    if rnd.random() < .82:
                        m.tube([(fx + s * .56, wy - .82, z + 1.62), (fx + s * .56, wy + .82, z + 1.58)], .012, 'Steel', STEELC, 5)
                        yy = wy - .68
                        while yy < wy + .52:
                            dw = rnd.uniform(.22, .38)
                            dh = rnd.uniform(.36, .64)
                            m.grid((fx + s * .56, yy, z + 1.60 - dh), (0, dw, 0), (0, 0, dh), 3, 1, 'Cloth',
                                   rnd.choice((CORAL, SKYB, YEL, MINT, WHITE, PINK, (.60, .50, .82))), (.5, .5),
                                   fn=lambda p, a, c_, s=s: Vector((p[0] + s * .03 * math.sin(a * 8) * (1 - c_), p[1], p[2])))
                            yy += dw + rnd.uniform(.06, .14)

    def willow(m, x, y, h, r, seed):
        rnd = random.Random(seed)
        m.tube([(x, y, 0), (x + .08, y - .05, h * .45), (x - .05, y + .04, h * .85)], [.17, .12, .09], 'Wood', (.44, .30, .20), 10)
        leafball(m, (x, y, h), r, 11, seed, (.38, .70, .38))
        for i in range(10):
            a = 2 * PI * i / 10 + rnd.uniform(-.15, .15)
            rx = x + math.cos(a) * r * .72
            ry = y + math.sin(a) * r * .72
            drop = rnd.uniform(1.1, 1.9)
            m.tube([(rx, ry, h - .15), (rx + math.cos(a) * .18, ry + math.sin(a) * .18, h - drop * .55), (rx + math.cos(a) * .10, ry + math.sin(a) * .10, h - drop)], [.07, .055, .025], 'Plain', (.44, .74, .40), 6)

    def road_base(m):
        # seamless asphalt chunk: y -12..12, x -3.4..3.4
        m.grid((-3.4, -12, 0), (6.8, 0, 0), (0, 24, 0), 8, 24, 'Paint', (.36, .37, .40), (3, 10))
        # dashed centre line
        for y in np.linspace(-10.5, 10.5, 8):
            m.box((0, y, .008), (.14, 1.55, .012), 'Paint', (.97, .82, .24), .002)
        # edge lines & kerbs & sidewalks x 3.4..6 both sides
        for s in S:
            m.box((s * 3.12, 0, .008), (.10, 24.0, .012), 'Paint', (.96, .94, .88), .002)
            m.box((s * 3.42, 0, .07), (.24, 24.0, .14), 'Paint', (.86, .82, .74), .02)
            x0 = 3.54 if s > 0 else -6.0
            m.grid((x0, -12, .12), (2.46, 0, 0), (0, 24, 0), 4, 20, 'Paver', (.94, .92, .88), (1.5, 12))

    # ================================================================ Road_Van
    v = Mesh('Road_Van')
    # chassis frame under cargo bed (strictly <= .38 inside y < .90)
    v.box((0, .0, .28), (1.72, 1.72, .14), 'Steel', (.28, .30, .34), .02)
    v.box((0, 1.25, .30), (1.42, 2.50, .16), 'Steel', (.22, .23, .27), .02)
    # rear bumper, lights, licence plate (print 'plate')
    v.box((0, -.92, .24), (1.82, .12, .16), 'Shiny', (.28, .30, .34), .03)
    for s in S:
        v.box((s * .68, -.92, .28), (.30, .06, .11), 'Shiny', (.92, .14, .10), .02)
        v.box((s * .48, -.92, .28), (.12, .06, .10), 'Shiny', ORANGE, .02)
        v.box((s * .76, -.88, .12), (.26, .04, .16), 'Rubber', INKC, .01)  # mudflap
    decal(v, 'front', (0, -.986, .24), .42, .20, 'plate')
    # number stickers along side skirt
    for s in S:
        decal(v, 'left' if s < 0 else 'right', (s * .866, -.10, .28), .26, .18, 'lay1')
        decal(v, 'left' if s < 0 else 'right', (s * .866, .22, .28), .26, .18, 'logo')
    # wheels at y -.3 and 2.0
    for y in (-.3, 2.0):
        for s in S:
            wheel(v, s * (1.02 if y < 0 else .90), y, .32, .22)
    # yellow cab back at y .95..2.6, height up to 1.75
    puff(v, (0, 1.76, .76), (.88, .82, .44), 'Shiny', YEL, .36, 26)
    puff(v, (0, 1.66, 1.38), (.82, .70, .38), 'Shiny', cl(YEL, 1.03), .38, 26)
    # rear window facing -y
    v.box((0, .96, 1.36), (1.28, .05, .44), 'Rubber', INKC, .02)
    v.box((0, .95, 1.36), (1.18, .04, .36), 'Shiny', (.36, .60, .74), .02)
    # roof lamps
    for x in (-.55, -.18, .18, .55):
        v.box((x, 1.08, 1.75), (.12, .10, .06), 'Glow', (1, .76, .26), .02)
    # side mirrors
    for s in S:
        v.tube([(s * .82, 2.15, 1.38), (s * 1.02, 2.18, 1.44)], .020, 'Rubber', INKC, 6)
        v.box((s * 1.05, 2.18, 1.42), (.06, .12, .26), 'Rubber', INKC, .02)
    # cab rear decal
    decal(v, 'front', (0, .935, .82), .48, .24, 'care')
    v.build(False)

    # ================================================================ Road_Roof
    rf = Mesh('Road_Roof')
    rf.box((0, .80, 1.59), (1.90, 3.40, .08), 'Paint', CREAMC, .03)
    for s in S:
        rf.box((s * .94, .80, 1.59), (.08, 3.42, .10), 'Shiny', ORANGE, .02)
    for y in (-.89, 2.49):
        rf.box((0, y, 1.59), (1.94, .08, .10), 'Shiny', ORANGE, .02)
    # four slim corner posts
    for x in (-.90, .90):
        for y in (-.84, 2.44):
            rf.box((x, y, .98), (.06, .06, 1.18), 'Shiny', ORANGE, .015)
    flat(rf)

    # ================================================================ Road_A: Old Street
    a = Mesh('Road_A')
    road_base(a)
    # left side shops (face right)
    shop(a, -6.1, -8.0, 6.2, 4.2, 6.4, (.96, .88, .74), (.74, .28, .20), 'sign_t', RED, CREAMC, 'right', 1)
    shop(a, -6.1, -1.2, 6.4, 4.0, 5.8, (.92, .86, .76), (.22, .52, .58), 'banner', (.26, .60, .64), WHITE, 'right', 2)
    shop(a, -6.1, 6.4, 7.6, 4.4, 6.8, (.98, .90, .72), (.88, .48, .20), 'logo', ORANGE, WHITE, 'right', 3)
    # right side shops + convenience corner (face left)
    shop(a, 6.1, -7.8, 6.6, 4.2, 6.2, (.98, .92, .82), (.20, .54, .34), 'menu', GREEN, WHITE, 'left', 4)
    shop(a, 6.1, -0.6, 6.8, 4.4, 6.6, (.96, .94, .90), (.18, .50, .74), 'logo', ORANGE, GREEN, 'left', 5)  # convenience corner
    shop(a, 6.1, 7.2, 6.8, 4.0, 5.6, (.95, .86, .78), (.76, .34, .30), 'sign_o', CORAL, CREAMC, 'left', 6)
    # street props
    for y in (-9.5, -2.5, 4.5, 10.5):
        lamp_post(a, -3.85, y, 1)
        lamp_post(a, 3.85, y, -1)
    for y in (-6.2, 2.2, 8.8):
        tree(a, -4.35, y, 2.7, 1.25, 10 + int(y))
        tree(a, 4.35, y - 1.2, 2.8, 1.30, 30 + int(y))
    for x, y, ang, col in ((-4.8, -4.2, 1.4, CORAL), (-4.7, -3.3, 1.5, MINT), (4.8, 3.8, -1.4, SKYB), (4.9, 4.7, -1.3, YEL)):
        scooter(a, x, y, ang, col)
    flower_bed(a, -5.2, 2.2, 1.1, 2.0, 11)
    flower_bed(a, 5.2, -5.0, 1.1, 2.2, 12)
    # bus stop shelter on right sidewalk
    a.box((4.75, 8.6, 1.20), (.08, 2.4, 2.3), 'Shiny', (.42, .62, .72), .02)
    a.box((4.35, 8.6, 2.38), (1.05, 2.6, .12), 'Paint', (.24, .46, .58), .03)
    a.box((4.45, 8.6, .46), (.42, 1.8, .08), 'Wood', WOODL, .02)
    a.tube([(3.85, 7.2, 0), (3.85, 7.2, 2.25)], .04, 'Steel', STEELC, 8)
    decal(a, 'front', (3.85, 7.16, 2.05), .42, .52, 'menu')
    flat(a)

    # ================================================================ Road_B: Riverside Park
    b = Mesh('Road_B')
    road_base(b)
    # left side: low park shops & awning cafe
    shop(b, -6.1, -6.5, 6.4, 4.0, 5.4, (.97, .92, .80), (.28, .58, .44), 'menu', MINT, WHITE, 'right', 21)
    flower_bed(b, -5.2, 0.0, 1.4, 3.6, 22)
    shop(b, -6.1, 6.8, 6.8, 4.2, 5.8, (.96, .88, .76), (.84, .48, .24), 'logo', YEL, WHITE, 'right', 23)
    # right side: riverside railing, park lawn, willow-like trees, water
    b.grid((6.0, -12, .10), (4.6, 0, 0), (0, 24, 0), 4, 16, 'Paint', (.44, .70, .38), (2, 10))
    b.grid((10.6, -12, -.18), (7.0, 0, 0), (0, 24, 0), 6, 16, 'Shiny', (.24, .58, .76), (3, 8))
    b.box((10.5, 0, .06), (.32, 24.0, .48), 'Paint', (.84, .82, .76), .03)
    # railing along the embankment
    b.box((6.02, 0, .92), (.08, 24.0, .08), 'Paint', (.94, .92, .88), .02)
    b.box((6.02, 0, .54), (.06, 24.0, .06), 'Paint', (.94, .92, .88), .01)
    for y in np.linspace(-11.2, 11.2, 15):
        b.box((6.02, y, .52), (.10, .10, .88), 'Paint', (.88, .86, .80), .02)
    for y in (-8.5, -2.5, 3.5, 9.2):
        willow(b, 8.2, y, 3.2, 1.45, 40 + int(y))
        lamp_post(b, -3.85, y, 1)
        lamp_post(b, 3.85, y, -1)
    for y in (-9.2, 2.8, 9.8):
        tree(b, -4.4, y, 2.7, 1.25, 50 + int(y))
    flower_bed(b, 5.1, -5.0, 1.0, 2.8, 24)
    flower_bed(b, 5.1, 6.2, 1.0, 2.8, 25)
    scooter(b, -4.8, -1.5, 1.45, SKYB)
    flat(b)

    # ================================================================ Road_C: Quiet Lane
    c = Mesh('Road_C')
    road_base(c)
    # apartments with balconies & laundry on both sides
    apt(c, -6.1, -6.2, 8.6, 4.4, 8.4, (.96, .90, .82), (.42, .56, .62), 'right', 61)
    apt(c, -6.1, 5.8, 9.0, 4.4, 8.6, (.94, .88, .84), (.72, .44, .34), 'right', 62)
    apt(c, 6.1, -6.0, 8.8, 4.4, 8.6, (.96, .92, .86), (.38, .58, .52), 'left', 63)
    apt(c, 6.1, 6.0, 8.8, 4.4, 8.2, (.98, .88, .80), (.68, .48, .38), 'left', 64)
    for y in (-9.0, -1.0, 7.0):
        lamp_post(c, -3.85, y, 1)
        lamp_post(c, 3.85, y, -1)
    for y in (-2.6, 1.6):
        flower_bed(c, -5.1, y, 1.0, 2.0, 70 + int(y))
        flower_bed(c, 5.1, y, 1.0, 2.0, 75 + int(y))
    for y in (-9.8, 9.8):
        tree(c, -4.4, y, 2.8, 1.25, 80 + int(y))
        tree(c, 4.4, y, 2.8, 1.25, 85 + int(y))
    for x, y, ang, col in ((-4.8, -4.8, 1.5, MINT), (4.8, -4.6, -1.5, CORAL), (4.8, 4.8, -1.4, (.92, .72, .26))):
        scooter(c, x, y, ang, col)
    flat(c)

    # ================================================================ Road_Stop1: Pink Tailor Workshop
    s1 = Mesh('Road_Stop1')
    s1.box((5.95, 0, 1.55), (.90, 2.85, 3.10), 'Facade', (.98, .84, .86), .04)
    s1.box((5.46, 0, 1.15), (.10, 1.05, 2.25), 'Wood', (.96, .64, .70), .02)
    s1.box((5.40, 0, 1.50), (.06, .72, .85), 'Shiny', (.54, .74, .82), .01)
    s1.box((5.38, .36, 1.05), (.06, .06, .10), 'Brass', GOLD, .01)
    awning(s1, 5.45, 0, 2.65, 1.15, 2.55, PINK, WHITE, 'left')
    decal(s1, 'left', (5.38, 0, 2.85), 1.60, .42, 'sign_t')
    # dress form on kerbside
    s1.lathe((4.45, -.75, .12), [(0, 0), (.18, 0), (.16, .04), (.04, .08), (.035, .72), (.04, .74)], 'Wood', WOODD, 14)
    s1.lathe((4.45, -.75, .82), [(.14, 0), (.19, .18), (.13, .38), (.18, .58), (.12, .74), (0, .78)], 'Cloth', (.96, .88, .78), 18)
    s1.box((4.45, -.75, 1.62), (.09, .09, .08), 'Wood', WOODD, .02)
    flower_bed(s1, 4.55, .82, .75, .95, 91)
    s1.build(True)

    # ================================================================ Road_Stop2: Orange Rooftop-Rental Gate
    s2 = Mesh('Road_Stop2')
    s2.box((5.95, 0, 1.55), (.90, 2.85, 3.10), 'Facade', (.98, .74, .52), .04)
    # iron gate
    s2.box((5.46, -.20, 1.15), (.08, 1.25, 2.25), 'Paint', (.26, .34, .36), .02)
    for yy in np.linspace(-.72, .32, 7):
        s2.box((5.42, yy, 1.15), (.03, .03, 2.05), 'Paint', (.36, .46, .48), .005)
    # rooftop-rental stairs rising behind gate
    for k in range(5):
        s2.box((4.85 + k * .22, .78, .22 + k * .20), (.24, .92, .16), 'Paint', (.88, .80, .70), .02)
    # mailbox
    s2.box((4.45, -.95, .92), (.26, .34, .42), 'Shiny', RED, .03)
    s2.box((4.45, -.95, .45), (.06, .06, .70), 'Steel', STEELC, .01)
    decal(s2, 'left', (5.38, -.20, 2.68), 1.45, .40, 'sign_o')
    s2.build(True)


def home():
    random.seed(13)
    CREAM_W = (.95, .90, .80)
    SAGE = (.66, .74, .64)
    SAGE_D = (.46, .54, .46)
    TRIM = (.92, .88, .80)
    FLOOR = (.76, .56, .38)
    WOOD_M = (.68, .48, .30)
    WARM_GLOW = (1.0, .86, .58)

    # ---------------- shell: wood floor, back wall with window opening, cream & sage side walls
    sh = Mesh('Home_Shell')
    X0, X1 = -5.6, 5.6
    Y0, Y1 = -3.4, 4.6
    H = 4.4

    # wood floor (subdivided grid for real UV tiling)
    sh.grid((X0, Y0, 0), (X1 - X0, 0, 0), (0, Y1 - Y0, 0), 14, 10, 'Floor', (1, .90, .76), ((X1 - X0) * .36, (Y1 - Y0) * .36))
    # baseboards on back and side walls
    sh.box(((X0 + X1) / 2, Y1 - .03, .08), (X1 - X0, .06, .16), 'Paint', TRIM, .01)
    sh.box((X0 + .03, (Y0 + Y1) / 2, .08), (.06, Y1 - Y0, .16), 'Paint', TRIM, .01)
    sh.box((X1 - .03, (Y0 + Y1) / 2, .08), (.06, Y1 - Y0, .16), 'Paint', TRIM, .01)

    # back wall y = 4.6 with a big window opening: x in [0.95, 3.25], z in [1.45, 3.35]
    wx0, wx1, wz0, wz1 = .95, 3.25, 1.45, 3.35
    sh.grid((X0, Y1, 0), (wx0 - X0, 0, 0), (0, 0, H), 8, 6, 'Paint', CREAM_W, ((wx0 - X0) * .45, H * .45))
    sh.grid((wx1, Y1, 0), (X1 - wx1, 0, 0), (0, 0, H), 4, 6, 'Paint', CREAM_W, ((X1 - wx1) * .45, H * .45))
    sh.grid((wx0, Y1, 0), (wx1 - wx0, 0, 0), (0, 0, wz0), 4, 2, 'Paint', CREAM_W, ((wx1 - wx0) * .45, wz0 * .45))
    sh.grid((wx0, Y1, wz1), (wx1 - wx0, 0, 0), (0, 0, H - wz1), 4, 2, 'Paint', CREAM_W, ((wx1 - wx0) * .45, (H - wz1) * .45))
    # back wall crown rail
    sh.box(((X0 + X1) / 2, Y1 - .04, H - .06), (X1 - X0, .10, .12), 'Paint', TRIM, .015)

    # left side wall: warm cream
    sh.grid((X0, Y0, 0), (0, Y1 - Y0, 0), (0, 0, H), 8, 6, 'Paint', cl(CREAM_W, .96), ((Y1 - Y0) * .45, H * .45))
    sh.box((X0 + .04, (Y0 + Y1) / 2, H - .06), (.10, Y1 - Y0, .12), 'Paint', TRIM, .015)
    # right side wall: sage
    sh.grid((X1, Y1, 0), (0, -(Y1 - Y0), 0), (0, 0, H), 8, 6, 'Paint', SAGE, ((Y1 - Y0) * .45, H * .45))
    sh.box((X1 - .04, (Y0 + Y1) / 2, H - .06), (.10, Y1 - Y0, .12), 'Paint', TRIM, .015)

    # window casing, sill, and mullions
    sh.box(((wx0 + wx1) / 2, Y1 - .06, wz0 - .05), (wx1 - wx0 + .28, .22, .10), 'Wood', TRIM, .02)
    sh.box(((wx0 + wx1) / 2, Y1 - .03, wz1 + .05), (wx1 - wx0 + .22, .14, .10), 'Wood', TRIM, .015)
    for x in (wx0 - .05, wx1 + .05):
        sh.box((x, Y1 - .03, (wz0 + wz1) / 2), (.10, .14, wz1 - wz0 + .12), 'Wood', TRIM, .015)
    sh.box(((wx0 + wx1) / 2, Y1 + .02, (wz0 + wz1) / 2), (.045, .06, wz1 - wz0), 'Wood', TRIM, .008)
    sh.box(((wx0 + wx1) / 2, Y1 + .02, (wz0 + wz1) / 2), (wx1 - wx0, .06, .045), 'Wood', TRIM, .008)

    # folded curtains flanking the window
    for q, x in ((-1, wx0 - .18), (1, wx1 + .18)):
        sh.tube([(x - .18, Y1 - .14, wz1 + .18), (x + .18, Y1 - .14, wz1 + .18)], .022, 'Wood', WOODD, 8)
        for k in range(3):
            ox = x + (k - 1) * .085
            sh.grid((ox - .045, Y1 - .12, wz0 - .32), (.09, 0, 0), (0, 0, wz1 - wz0 + .46), 3, 6,
                    'Cloth', (.82, .86, .78) if q > 0 else (.90, .82, .72), (.5, 1),
                    fn=lambda p, a, b, k=k: Vector((p[0], p[1] - .035 * math.sin(a * PI) - .015 * math.sin(b * 9 + k), p[2])))
        sh.tube([(x - .14, Y1 - .18, wz0 + .55), (x, Y1 - .22, wz0 + .50), (x + .14, Y1 - .18, wz0 + .55)], .018, 'Cloth', CORAL, 6)

    # wall shelf board at y=4.35 between x -3.6..-.8 at z=1.25 with EMPTY top
    sh.box((-2.20, 4.35, 1.22), (2.80, .38, .06), 'Wood', WOOD_M, .012)
    for bx in (-3.25, -2.20, -1.15):
        sh.box((bx, 4.46, 1.06), (.05, .18, .26), 'Steel', (.36, .38, .40), .008)
        sh.tube([(bx, 4.38, 1.18), (bx, 4.55, .98)], .018, 'Steel', (.36, .38, .40), 6)

    # photo wall frame board (cork, empty) on back wall between x -.5..0.7, z 1.6..2.6
    sh.box((.10, Y1 - .04, 2.10), (1.20, .05, 1.00), 'Wood', WOODD, .015)
    sh.grid((-.44, Y1 - .068, 1.66), (1.08, 0, 0), (0, 0, .88), 4, 3, 'Cork', (.84, .66, .44), (1.8, 1.4))
    for px in (-.46, .66):
        sh.box((px, Y1 - .06, 2.10), (.06, .06, 1.00), 'Wood', WOODL, .01)
    for pz in (1.63, 2.57):
        sh.box((.10, Y1 - .06, pz), (1.20, .06, .06), 'Wood', WOODL, .01)

    # second lower sideboard at x .9..3.4, y=4.2, z=.8 with EMPTY top
    sh.box((2.15, 4.20, .77), (2.50, .56, .06), 'Wood', WOOD_M, .012)
    sh.box((2.15, 4.22, .40), (2.40, .50, .68), 'Paint', SAGE, .015)
    for dx in (1.55, 2.75):
        sh.box((dx, 3.96, .40), (1.12, .03, .58), 'Paint', cl(SAGE, 1.06), .01)
        sh.ball((dx + (.38 if dx < 2 else -.38), 3.93, .42), .03, 'Brass', GOLD, 10)
    for lx in (1.05, 3.25):
        for ly in (3.98, 4.42):
            sh.box((lx, ly, .04), (.07, .07, .08), 'Wood', WOODD, .01)

    o = sh.build(False)
    o['flat'] = 1

    # ---------------- separate glowing window pane
    win = Mesh('Home_Window')
    win.grid((wx0, Y1 + .04, wz0), (wx1 - wx0, 0, 0), (0, 0, wz1 - wz0), 4, 3, 'Glow', WARM_GLOW, (1, 1))
    ow = win.build(False)
    ow['flat'] = 1

    # ---------------- stairs with triangular under-stair nook at the right
    st = Mesh('Home_Stairs')
    sx0 = 4.05
    sy0, sy1 = 1.60, 4.55
    steps = 7
    dx_s = (X1 - sx0) / 1.0
    sw = 1.48
    dy = (sy1 - sy0) / steps
    dz = .34
    for i in range(steps):
        y_f = sy0 + i * dy
        z_t = (i + 1) * dz
        st.box((X1 - sw / 2, y_f + dy / 2, z_t - .03), (sw, dy + .02, .06), 'Wood', WOOD_M, .012)
        st.box((X1 - sw / 2, y_f + .02, z_t - dz / 2), (sw, .04, dz), 'Paint', TRIM, .008)
    # triangular side wall forming the under-stair nook
    st.slab([(sy0, 0), (sy1, 0), (sy1, steps * dz)], X1 - sw - .05, X1 - sw + .01, 'Paint', SAGE_D, bev=.01)
    # handrail & balusters
    st.tube([(X1 - sw + .04, sy0 + .08, .92), (X1 - sw + .04, sy1 - .06, steps * dz + .58)], .036, 'Wood', WOODD, 8)
    for i in range(0, steps, 2):
        y_p = sy0 + (i + .5) * dy
        z_b = (i + 1) * dz
        st.box((X1 - sw + .04, y_p, z_b + .34), (.045, .045, .68), 'Wood', TRIM, .008)
    st.build(True)

    # ---------------- furniture: sofa wrapped in plastic, kitchenette, round table & stools
    fu = Mesh('Home_Furniture')

    # low sofa wrapped in plastic at back-left-center (well clear of y -2.3..2.1)
    sox, soy = -2.15, 3.18
    puff(fu, (sox, soy, .26), (.98, .44, .18), 'Cloth', (.52, .64, .58), .45, 22)
    puff(fu, (sox, soy + .30, .58), (.98, .15, .30), 'Cloth', (.52, .64, .58), .45, 20)
    for q in S:
        puff(fu, (sox + q * .92, soy + .04, .42), (.13, .40, .24), 'Cloth', (.48, .60, .54), .45, 16)
        for ly in (-.28, .28):
            fu.box((sox + q * .82, soy + ly, .06), (.07, .07, .12), 'Wood', WOODD, .01)
    # translucent-looking crinkled plastic wrap sheet draped over the sofa
    fu.grid((sox - 1.04, soy - .46, .08), (2.08, 0, 0), (0, .92, .76), 12, 8, 'Sheet', (.92, .96, .98), (2.2, 1.8),
            fn=lambda p, a, b: Vector((p[0], p[1] + .035 * math.sin(a * 19 + b * 11),
                                       p[2] + (.38 if b < .5 else .08) * math.sin(b * PI) + .02 * math.sin(a * 23))))
    fu.tube([(sox - .86, soy - .40, .18), (sox, soy - .43, .16), (sox + .86, soy - .40, .18)], .016, 'Paper', (.92, .78, .48), 5)

    # kitchenette corner at left back (x -5.55..-3.95, y 2.8..4.55)
    fu.box((-4.75, 4.18, .42), (1.58, .72, .84), 'Paint', (.92, .90, .84), .015)
    fu.box((-4.75, 4.18, .86), (1.64, .76, .06), 'Wood', WOOD_M, .012)
    # small sink recess & faucet
    fu.box((-4.45, 4.16, .892), (.48, .42, .015), 'Steel', STEELC, .005)
    fu.tube([(-4.45, 4.38, .90), (-4.45, 4.38, 1.12), (-4.45, 4.24, 1.16), (-4.45, 4.22, 1.08)], .018, 'Steel', STEELC, 8)
    # kettle on counter
    fu.lathe((-5.08, 4.12, .89), [(0, 0), (.11, 0), (.13, .06), (.11, .16), (.07, .22), (0, .23)], 'Shiny', CORAL, 18)
    fu.tube([(-4.98, 4.12, 1.02), (-4.88, 4.12, 1.08)], .018, 'Shiny', CORAL, 6)
    fu.tube([(-5.18, 4.12, 1.06), (-5.24, 4.12, .98), (-5.16, 4.12, .94)], .014, 'Rubber', INKC, 6)
    # small fridge beside counter
    puff(fu, (-5.12, 3.30, .68), (.40, .38, .66), 'Shiny', (.82, .90, .88), .25, 22)
    fu.box((-4.74, 3.30, .92), (.04, .56, .03), 'Steel', STEELC, .008)
    fu.box((-4.74, 3.30, .42), (.04, .56, .03), 'Steel', STEELC, .008)
    decal(fu, 'right', (-4.715, 3.28, 1.05), .20, .20, 'fox')

    # small round table and stools on left mid-back (clear of x -3.9..3.9, y -2.3..2.1)
    tx, ty = -4.55, 2.35
    fu.lathe((tx, ty, .68), [(0, 0), (.46, 0), (.48, .02), (.48, .05), (0, .05)], 'Wood', WOODL, 26)
    fu.tube([(tx, ty, .04), (tx, ty, .68)], .05, 'Wood', WOODD, 10)
    fu.lathe((tx, ty, 0), [(0, 0), (.28, 0), (.24, .05), (0, .06)], 'Wood', WOODD, 18)
    for sx, sy in ((-4.85, 1.65), (-4.18, 2.88)):
        fu.lathe((sx, sy, .42), [(0, 0), (.18, 0), (.19, .03), (0, .04)], 'Wood', WOOD_M, 18)
        for k in range(3):
            a = k * 2 * PI / 3 + .3
            fu.tube([(sx + .11 * math.cos(a), sy + .11 * math.sin(a), .42),
                     (sx + .16 * math.cos(a), sy + .16 * math.sin(a), 0)], .02, 'Wood', WOODD, 6)

    fu.build(True)

    # ---------------- props: door mat, paint bucket, ladder, cartons
    pr = Mesh('Home_Props')

    # door mat near front-right entry outside keep-out
    pr.box((2.85, -2.75, .016), (1.05, .58, .032), 'Cloth', (.72, .54, .36), .01)
    pr.grid((2.38, -2.99, .034), (.94, 0, 0), (0, .48, 0), 4, 2, 'Paper', (.88, .74, .54), (2, 1))

    # paint bucket + brush + drop cloth near right sideboard
    px, py = 3.75, 3.65
    pr.lathe((px, py, 0), [(0, 0), (.16, 0), (.18, .28), (.19, .30), (.16, .30), (0, .28)], 'Shiny', (.94, .92, .88), 20)
    pr.lathe((px, py, .25), [(.175, 0), (.175, .04), (0, .04)], 'Plain', SAGE, 18)
    pr.tube([(px + .06, py - .04, .26), (px + .16, py - .08, .44)], .014, 'Wood', WOODL, 6)
    pr.box((px + .04, py - .02, .27), (.06, .025, .08), 'Plain', SAGE, .005)
    ring(pr, (px, py, .22), .185, .009, 'Steel', STEELC, 'z', 20, 5)

    # leaning step ladder against back wall near left shelf
    lx, ly = -3.92, 4.18
    for q in S:
        pr.tube([(lx + q * .22, ly - .32, 0), (lx + q * .22, ly + .28, 1.85)], .026, 'Wood', WOODL, 6)
        pr.tube([(lx + q * .22, ly + .34, 0), (lx + q * .22, ly + .28, 1.85)], .022, 'Wood', WOODD, 6)
    for k in range(5):
        t = (k + 1) / 6
        z = t * 1.80
        y = ly - .32 + t * .60
        pr.box((lx, y, z), (.48, .09, .028), 'Wood', WOOD_M, .006)

    # cartons grouped outside the keep-out area (y > 2.2 or |x| > 4.0)
    carton(pr, -4.45, -1.65, 0, .64, .52, .48, .22, 'logo')
    carton(pr, -4.48, -1.60, .48, .48, .42, .38, -.18, 'care')
    carton(pr, 4.55, -.85, 0, .68, .54, .50, -.30, 'logo')
    carton(pr, 4.62, -.10, 0, .54, .46, .42, .15)
    carton(pr, .15, 3.65, 0, .66, .52, .48, .08, 'care')
    carton(pr, -.52, 3.82, 0, .50, .44, .38, -.28)
    carton(pr, 4.75, 2.25, 0, .52, .44, .38, .35)

    pr.build(True)

    # ---------------- hanging bulb lamp cords from the top
    lp = Mesh('Home_Lamps')
    for hx, hy, hz in ((-1.9, 3.0, 2.75), (.3, 3.2, 2.95), (2.2, 2.9, 2.85)):
        lp.tube([(hx, hy, H + .3), (hx, hy, hz + .12)], .014, 'Rubber', INKC, 6)
        lp.lathe((hx, hy, hz), [(.04, .12), (.045, .04), (.02, 0)], 'Brass', GOLD, 12)
        lp.ball((hx, hy, hz - .06), .085, 'Glow', WARM_GLOW, 14)
    lp.build(False)


if __name__ == '__main__':
    what = sys.argv[sys.argv.index('--') + 1]; dict(road=road, home=home)[what](); finish('Move' + what.capitalize())
