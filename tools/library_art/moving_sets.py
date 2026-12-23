# Level 13, the places of the day besides the yard: dorm room 312, the stairwell with the slide, the road, the new flat.
# blender -b -P moving_sets.py -- room|stair|road|home      one fbx each (MoveRoom, MoveStair, MoveRoad, MoveHome)
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from moving import *

def _loft_bed(m, x, y, yaw, seed, quilt_col, sheet_col, stripped=False):
    """Student loft bed: frame + ladder + guardrail + half-stripped mattress + desk below."""
    rnd = random.Random(seed)
    m.xf.append(place((x, y, 0), yaw))
    W, D, H = 2.05, 1.02, 2.75
    BZ = 1.68  # bottom of mattress platform
    # four steel/wood corner posts
    for sx in S:
        for sy in S:
            px, py = sx * (W / 2 - .04), sy * (D / 2 - .04)
            m.box((px, py, H / 2), (.07, .07, H), 'Wood', WOODD, .012)
            m.box((px, py, .02), (.11, .11, .04), 'Rubber', INKC, .008)
    # cross rails and bed base
    for sy in S:
        m.box((0, sy * (D / 2 - .04), BZ), (W - .06, .06, .10), 'Wood', WOODL, .012)
        m.box((0, sy * (D / 2 - .04), .24), (W - .06, .05, .05), 'Wood', WOODD, .008)
    for sx in S:
        m.box((sx * (W / 2 - .04), 0, BZ), (.06, D - .06, .10), 'Wood', WOODL, .012)
        m.box((sx * (W / 2 - .04), 0, .24), (.05, D - .06, .05), 'Wood', WOODD, .008)
    m.box((0, 0, BZ + .04), (W - .10, D - .10, .06), 'Wood', cl(WOODL, .85), .01)
    # front guardrail with ladder gap on the left
    m.box((.28, -D / 2 + .04, BZ + .44), (1.36, .045, .055), 'Wood', WOODL, .01)
    m.box((.28, -D / 2 + .04, BZ + .24), (1.36, .04, .04), 'Wood', WOODL, .008)
    for rx in (-.36, .06, .48, .92):
        m.box((rx, -D / 2 + .04, BZ + .26), (.035, .035, .36), 'Wood', WOODD, .006)
    # ladder on the left front
    for lx in (-.88, -.46):
        m.tube([(lx, -D / 2 - .02, .02), (lx, -D / 2 - .02, BZ + .48)], .024, 'Wood', WOODD, 8)
    for rz in (.34, .66, .98, 1.30, 1.62):
        m.tube([(-.88, -D / 2 - .02, rz), (-.46, -D / 2 - .02, rz)], .020, 'Steel', STEELC, 8)
    # mattress (slightly rumpled / half-stripped)
    m.box((0, 0, BZ + .15), (W - .16, D - .16, .17), 'Sheet', (.96, .95, .92), .035)
    if stripped:
        # exposed striped ticking on one side, crumpled sheet & folded quilt on the other
        m.grid((-W / 2 + .10, -D / 2 + .10, BZ + .238), (W - .20, 0, 0), (0, D - .20, 0), 8, 4, 'Sheet', sheet_col, (3, 1.5),
               fn=lambda p, a, b: Vector((p[0], p[1], p[2] + .018 * math.sin(a * 11) * math.cos(b * 6))))
        puff(m, (.46, .02, BZ + .28), (.42, .38, .12), 'Quilt', quilt_col, .45, 20, rot=(0, .06, .22))
        puff(m, (-.58, .08, BZ + .26), (.26, .20, .08), 'Sheet', WHITE, .5, 16, rot=(0, 0, -.18))
    else:
        puff(m, (.12, 0, BZ + .26), (.72, .40, .10), 'Quilt', quilt_col, .42, 22, rot=(0, 0, rnd.uniform(-.06, .06)))
        puff(m, (-.64, 0, BZ + .27), (.24, .22, .085), 'Sheet', WHITE, .5, 16, rot=(0, 0, rnd.uniform(-.15, .15)))
    # desk tucked underneath
    DZ = .74
    m.box((0, .04, DZ), (W - .16, .66, .055), 'Desk', WOODL, .014)
    for sx in S:
        m.box((sx * (W / 2 - .16), .04, DZ / 2), (.05, .60, DZ), 'Wood', WOODD, .01)
    # drawer pedestal on right
    m.box((.62, .04, .39), (.48, .58, .64), 'Wood', cl(WOODL, .94), .015)
    for dz in (.22, .42, .60):
        m.box((.62, -.255, dz), (.42, .025, .15), 'Wood', WOODL, .008)
        m.box((.62, -.278, dz), (.12, .018, .022), 'Brass', GOLD, .004)
    # desk chair tucked slightly out
    cx, cy = -.18, -.32
    m.xf.append(place((cx, cy, 0), rnd.uniform(-.28, .22)))
    m.box((0, 0, .44), (.44, .42, .05), 'Wood', cl(WOODL, .92), .015)
    puff(m, (0, 0, .475), (.19, .18, .035), 'Cloth', quilt_col, .5, 12)
    m.box((0, .19, .70), (.42, .04, .32), 'Wood', cl(WOODL, .92), .014)
    for lx in (-.18, .18):
        for ly in (-.17, .17):
            m.tube([(lx, ly, .02), (lx * .95, ly * .95, .43)], .020, 'Wood', WOODD, 6)
    m.xf.pop()
    # desk lamp
    lx, ly = -.62, .12
    m.lathe((lx, ly, DZ + .028), [(0, 0), (.09, 0), (.08, .03), (.03, .05), (0, .055)], 'Shiny', YEL, 14)
    m.tube([(lx, ly, DZ + .07), (lx + .04, ly, DZ + .34), (lx + .16, ly - .04, DZ + .46)], .014, 'Steel', STEELC, 6)
    m.lathe((lx + .18, ly - .05, DZ + .46), [(.04, .06), (.11, -.04), (.09, -.05), (.02, .05)], 'Shiny', YEL, 14, (.25, -.1, -1))
    m.ball((lx + .19, ly - .05, DZ + .41), .045, 'Glow', (1, .92, .68), 10)
    # stack of books + mug on desk
    bx = .16
    for k, (bc, bw, bd, bt) in enumerate(((NAVY, .26, .20, .045), (CORAL, .24, .18, .04), (MINT, .22, .17, .038), (YEL, .20, .15, .032))):
        m.box((bx + rnd.uniform(-.02, .02), .08, DZ + .028 + k * .042 + bt / 2), (bw, bd, bt), 'Cloth', bc, .006, (0, 0, rnd.uniform(-.15, .15)))
    m.lathe((.56, -.08, DZ + .028), [(0, 0), (.045, 0), (.048, .10), (.042, .105), (0, .095)], 'Shiny', WHITE, 12)
    # corkboard above desk (under the bed platform)
    m.box((-.05, .44, 1.24), (1.16, .03, .54), 'Wood', WOODD, .01)
    m.box((-.05, .425, 1.24), (1.08, .02, .46), 'Cork', (.78, .58, .36), .004)
    for k in range(5):
        px = -.46 + k * .20 + rnd.uniform(-.03, .03)
        pz = 1.24 + rnd.uniform(-.10, .10)
        m.box((px, .412, pz), (.13, .008, .16), 'Paper', WHITE, .001, (0, rnd.uniform(-.16, .16), 0))
        m.box((px, .406, pz + .018), (.10, .004, .10), 'Plain', rnd.choice((SKYB, CORAL, MINT, YEL, PINK)), .001, (0, rnd.uniform(-.16, .16), 0))
    m.xf.pop()


def room():
    random.seed(13)

    # ---------------- Room_Shell: floor, back wall with window cutout, side walls, door, trim
    s = Mesh('Room_Shell')
    # warm wood/terrazzo floor: x -6.5..6.5, y -5..5
    s.grid((-6.5, -5.0, 0), (13.0, 0, 0), (0, 10.0, 0), 26, 20, 'Terrazzo', (.93, .84, .72), (14, 11))
    # subtle wood border plank strips along the walls
    s.box((0, 4.62, .08), (12.8, .10, .16), 'Wood', WOODD, .012)
    for sx in S:
        s.box((sx * 6.26, -.2, .08), (.10, 9.6, .16), 'Wood', WOODD, .012)
    # back wall at y=4.6, height 3.4, with window opening x -2.0..1.4, z 1.15..2.85
    WT = .18
    WY = 4.6
    # left of window
    s.grid((-6.3, WY, 0), (4.3, 0, 0), (0, 0, 3.4), 8, 6, 'Paint', (.97, .93, .85), (2.2, 1.7))
    # right of window
    s.grid((1.4, WY, 0), (4.9, 0, 0), (0, 0, 3.4), 10, 6, 'Paint', (.97, .93, .85), (2.5, 1.7))
    # below window
    s.grid((-2.0, WY, 0), (3.4, 0, 0), (0, 0, 1.15), 6, 3, 'Paint', (.97, .93, .85), (1.7, .6))
    # above window
    s.grid((-2.0, WY, 2.85), (3.4, 0, 0), (0, 0, .55), 6, 2, 'Paint', (.97, .93, .85), (1.7, .3))
    # dado / wainscot panel band along back wall
    s.grid((-6.3, WY - .012, .16), (4.3, 0, 0), (0, 0, .82), 6, 2, 'Wood', (.92, .80, .64), (2.2, .6))
    s.grid((1.4, WY - .012, .16), (4.9, 0, 0), (0, 0, .82), 6, 2, 'Wood', (.92, .80, .64), (2.4, .6))
    s.grid((-2.0, WY - .012, .16), (3.4, 0, 0), (0, 0, .82), 4, 2, 'Wood', (.92, .80, .64), (1.7, .6))
    # side walls at x=-6.3 and x=6.3 (no front wall, no ceiling)
    s.grid((-6.3, 4.6, 0), (0, -9.6, 0), (0, 0, 3.4), 16, 6, 'Paint', (.95, .90, .82), (4.8, 1.7))
    s.grid((-6.288, 4.6, .16), (0, -9.6, 0), (0, 0, .82), 12, 2, 'Wood', (.90, .78, .62), (4.8, .6))
    s.grid((6.3, -5.0, 0), (0, 9.6, 0), (0, 0, 3.4), 16, 6, 'Paint', (.95, .90, .82), (4.8, 1.7))
    s.grid((6.288, -5.0, .16), (0, 9.6, 0), (0, 0, .82), 12, 2, 'Wood', (.90, .78, .62), (4.8, .6))
    # door on the right side of the back wall with number plate 312
    DX = 4.65
    s.box((DX, WY - .04, 1.12), (1.16, .12, 2.24), 'Wood', WOODD, .016)
    s.box((DX, WY - .065, 1.09), (.98, .08, 2.12), 'Wood', (.78, .54, .34), .014)
    for pz in (.58, 1.54):
        s.box((DX, WY - .11, pz), (.68, .02, .68), 'Wood', (.68, .44, .26), .01)
    s.ball((DX - .36, WY - .13, 1.04), (.04, .055, .04), 'Brass', GOLD, 12)
    s.box((DX, WY - .12, 2.02), (.46, .02, .18), 'Brass', GOLD, .006)
    decal(s, 'front', (DX, WY - .134, 2.02), .42, .16, 'plate')
    o = s.build(False)
    o['flat'] = 1

    # ---------------- Room_Window: glowing pale blue-yellow pane, frame, sill, curtains
    w = Mesh('Room_Window')
    WCX, WCZ, WW, WH = -.3, 2.0, 3.4, 1.7
    # glowing pane recessed slightly behind the wall
    w.grid((WCX - WW / 2, WY + .06, WCZ - WH / 2), (WW, 0, 0), (0, 0, WH), 4, 2, 'Glow', (.90, .95, .86), (1, 1))
    # outer frame & mullions
    w.box((WCX, WY - .02, WCZ + WH / 2 + .04), (WW + .20, .20, .10), 'Paint', WHITE, .015)
    w.box((WCX, WY - .06, WCZ - WH / 2 - .04), (WW + .30, .28, .09), 'Wood', WOODL, .016)
    for sx in S:
        w.box((WCX + sx * (WW / 2 + .04), WY - .02, WCZ), (.10, .20, WH + .10), 'Paint', WHITE, .015)
    w.box((WCX, WY + .01, WCZ), (.06, .09, WH), 'Paint', WHITE, .01)
    w.box((WCX, WY + .01, WCZ + .18), (WW, .09, .055), 'Paint', WHITE, .008)
    # curtain rod and pleated curtains
    w.tube([(WCX - WW / 2 - .38, WY - .18, WCZ + WH / 2 + .22), (WCX + WW / 2 + .38, WY - .18, WCZ + WH / 2 + .22)], .025, 'Brass', GOLD, 10)
    for sx in S:
        w.ball((WCX + sx * (WW / 2 + .42), WY - .18, WCZ + WH / 2 + .22), .05, 'Brass', GOLD, 10)
        x0 = (WCX - WW / 2 - .28) if sx < 0 else (WCX + WW / 2 - .36)
        w.grid((x0, WY - .22, WCZ - WH / 2 - .24), (.64, 0, 0), (0, 0, WH + .46), 12, 4, 'Curtain', (.94, .82, .68) if sx < 0 else (.90, .86, .74), (1, 1.5),
               fn=lambda p, a, b: Vector((p[0], p[1] - .065 * math.sin(a * PI * 6) * (0.4 + 0.6 * (1 - b)), p[2])))
    o = w.build(False)
    o['flat'] = 1

    # ---------------- Room_Beds: four student loft beds (kept completely outside x -3.9..3.9, y -2.3..2.1)
    b = Mesh('Room_Beds')
    # Back left & back right (with half-stripped mattresses)
    _loft_bed(b, -4.95, 3.85, 0, 11, (.92, .48, .38), (.96, .92, .80), stripped=True)
    _loft_bed(b, 2.75, 3.85, 0, 22, (.42, .66, .82), (.88, .92, .96), stripped=True)
    # Side left & side right (facing inward toward the room center, outside play zone)
    _loft_bed(b, -5.55, .25, -PI / 2, 33, (.48, .76, .58), (.92, .96, .88), stripped=False)
    _loft_bed(b, 5.55, .25, PI / 2, 44, (.88, .68, .36), (.98, .93, .82), stripped=False)
    b.build(True)

    # ---------------- Room_Props: wardrobe, clothes rail, laundry basket, wall fan, posters, shoes, cartons
    p = Mesh('Room_Props')
    # Wardrobe with an open door on the left back corner
    WX, WY_W = -5.78, 2.55
    p.box((WX, WY_W, 1.05), (.70, 1.24, 2.10), 'Wood', WOODL, .02)
    p.box((WX + .06, WY_W, 1.05), (.60, 1.12, 1.94), 'Wood', (.38, .24, .16), .01)
    # closed left door
    p.box((WX + .36, WY_W - .30, 1.05), (.04, .56, 2.00), 'Wood', cl(WOODL, .94), .01)
    p.ball((WX + .395, WY_W - .08, 1.02), (.025, .025, .025), 'Brass', GOLD, 8)
    # open right door swung outward
    p.xf.append(place((WX + .36, WY_W + .58, 0), -.95))
    p.box((0, -.28, 1.05), (.04, .56, 2.00), 'Wood', cl(WOODL, .98), .01)
    p.ball((.035, -.48, 1.02), (.025, .025, .025), 'Brass', GOLD, 8)
    p.xf.pop()
    # clothes hanging inside wardrobe
    p.tube([(WX + .18, WY_W - .52, 1.72), (WX + .18, WY_W + .52, 1.72)], .018, 'Steel', STEELC, 8)
    for k, hc in enumerate((CORAL, SKYB, YEL, MINT)):
        p.box((WX + .18, WY_W - .34 + k * .22, 1.38), (.34, .09, .62), 'Cloth', hc, .02)

    # Clothes rail on right side near the door (outside keep-clear zone)
    RX, RY = 4.65, 2.75
    p.tube([(RX - .52, RY, .06), (RX - .52, RY, 1.62)], .022, 'Steel', STEELC, 8)
    p.tube([(RX + .52, RY, .06), (RX + .52, RY, 1.62)], .022, 'Steel', STEELC, 8)
    p.tube([(RX - .52, RY, 1.62), (RX + .52, RY, 1.62)], .022, 'Steel', STEELC, 8)
    p.tube([(RX - .52, RY, .12), (RX + .52, RY, .12)], .020, 'Steel', STEELC, 8)
    for sx in S:
        p.tube([(RX + sx * .52, RY - .24, .06), (RX + sx * .52, RY + .24, .06)], .022, 'Rubber', INKC, 8)
    for k, hc in enumerate((PINK, NAVY, CREAMC, ORANGE, (.52, .44, .78))):
        hx = RX - .36 + k * .18
        p.tube([(hx, RY, 1.62), (hx, RY, 1.48)], .008, 'Steel', STEELC, 5)
        p.box((hx, RY, 1.16), (.11, .38, .60), 'Cloth', hc, .025, (0, .06 * (k % 2 * 2 - 1), 0))

    # Laundry basket on left side (x=-4.65, y=-2.85)
    LX, LY = -4.65, -2.85
    p.lathe((LX, LY, 0), [(0, 0), (.26, 0), (.32, .52), (.34, .56), (.30, .57), (.28, .52), (.22, .05), (0, .05)], 'Cloth', (.86, .74, .58), 20)
    puff(p, (LX - .05, LY + .03, .54), (.19, .16, .11), 'Cloth', SKYB, .55, 12, rot=(.2, .1, .4))
    puff(p, (LX + .08, LY - .06, .58), (.15, .14, .09), 'Cloth', CORAL, .55, 12, rot=(-.2, .3, -.2))

    # Wall fan on the right side wall
    FX, FY, FZ = 6.24, 2.35, 2.35
    p.box((FX, FY, FZ - .18), (.08, .22, .22), 'Paint', WHITE, .015)
    p.tube([(FX - .04, FY, FZ - .18), (FX - .20, FY, FZ)], .025, 'Steel', STEELC, 8)
    for r_ in (.10, .20, .30):
        ring(p, (FX - .24, FY, FZ), r_, .010, 'Steel', WHITE, 'x', 20, 5)
    p.lathe((FX - .20, FY, FZ), [(.07, 0), (.07, .05), (0, .06)], 'Shiny', TEAL, 12, (-1, 0, 0))
    for k in range(4):
        a = k * PI / 2 + .3
        p.box((FX - .22, FY + .13 * math.cos(a), FZ + .13 * math.sin(a)), (.018, .22, .09), 'Shiny', MINT, .005, (a, 0, 0))

    # Posters on the back wall (menu & poster2 prints from REG)
    p.box((-2.85, WY - .025, 2.15), (.96, .025, 1.20), 'Wood', WOODD, .01)
    decal(p, 'front', (-2.85, WY - .042, 2.15), .88, 1.12, 'menu')
    p.box((2.15, WY - .025, 2.10), (.92, .025, 1.16), 'Wood', WOODD, .01)
    decal(p, 'front', (2.15, WY - .042, 2.10), .84, 1.08, 'poster2')

    # Shoes at the door
    for k, (sx, sy, sa, sc_) in enumerate(((4.25, 3.85, -.3, CORAL), (4.42, 3.88, -.2, CORAL),
                                            (4.85, 3.92, .25, NAVY), (5.02, 3.86, .32, NAVY),
                                            (4.55, 3.52, .12, WHITE), (4.72, 3.54, .05, WHITE))):
        p.xf.append(place((sx, sy, 0), sa))
        puff(p, (0, 0, .055), (.075, .14, .055), 'Cloth', sc_, .55, 12)
        p.box((0, -.01, .015), (.13, .26, .03), 'Rubber', WHITE, .006)
        p.xf.pop()

    # Cartons stacked at the sides (using carton() helper, all outside keep-clear zone)
    carton(p, -5.25, -2.55, 0, .78, .62, .56, .18, 'logo')
    carton(p, -5.20, -2.52, .56, .58, .50, .44, -.22, 'fragile')
    carton(p, -4.35, -3.55, 0, .64, .54, .48, -.35, 'care')
    carton(p, 5.15, -2.55, 0, .82, .66, .60, -.20, 'care')
    carton(p, 5.12, -2.58, .60, .60, .52, .46, .28, 'logo')
    carton(p, 4.35, -3.45, 0, .66, .52, .44, .32, 'upright')
    p.build(True)

    # ---------------- Room_Lights: fairy lights draped along the back wall
    fl = Mesh('Room_Lights')
    for x0, x1, z0, sag, nb in ((-6.1, -2.1, 3.12, .28, 9), (-2.1, 1.5, 3.16, .24, 8), (1.5, 6.1, 3.12, .28, 10)):
        pt = lambda t, x0=x0, x1=x1, z0=z0, sag=sag: Vector((x0 + (x1 - x0) * t, WY - .14, z0 - sag * 4 * t * (1 - t)))
        fl.tube([pt(t) for t in np.linspace(0, 1, 20)], .008, 'Rubber', (.26, .22, .20), 5)
        for i in range(nb):
            t = (i + .5) / nb
            bp = pt(t) - Vector((0, 0, .05))
            fl.ball(bp, .042, 'Glow', (1.0, .92, .66) if i % 2 == 0 else (1.0, .82, .58), 10)
    o = fl.build(False)
    o['flat'] = 1


def stair():
    random.seed(13)

    def flat(m):
        o = m.build(False)
        o['flat'] = 1
        return o

    def prop(m):
        return m.build(True)

    # ---------------- 1. Floor (terrazzo/paver landing with opening on back-right for stairs down)
    fl = Mesh('Stair_Floor')
    # Main landing floor covering wide extents; right-back opening at x 4.0..7.2, y 2.8..6.2
    fl.grid((-10.5, -4.5, 0), (21.0, 0, 0), (0, 7.3, 0), 28, 10, 'Terrazzo', (.84, .88, .84), (22, 7.7))
    fl.grid((-10.5, 2.8, 0), (14.5, 0, 0), (0, 3.7, 0), 20, 6, 'Terrazzo', (.84, .88, .84), (15.2, 3.9), (0, 7.7))
    fl.grid((7.2, 2.8, 0), (3.3, 0, 0), (0, 3.7, 0), 5, 6, 'Terrazzo', (.84, .88, .84), (3.46, 3.9), (18.6, 7.7))
    fl.grid((4.0, 6.2, 0), (3.2, 0, 0), (0, .3, 0), 4, 1, 'Terrazzo', (.84, .88, .84), (3.35, .31), (15.2, 11.2))
    # Subtle paver border band along back wall & front apron
    fl.grid((-10.5, -4.5, .003), (21.0, 0, 0), (0, 1.1, 0), 20, 2, 'Paver', (.90, .88, .82), (10.5, .55))
    # Thick concrete slab rim around the stairwell drop opening
    fl.box((5.6, 2.74, -.12), (3.32, .14, .26), 'Paint', (.82, .80, .74), .015)
    fl.box((3.94, 4.5, -.12), (.14, 3.52, .26), 'Paint', (.82, .80, .74), .015)
    fl.box((7.26, 4.5, -.12), (.14, 3.52, .26), 'Paint', (.82, .80, .74), .015)
    fl.box((5.6, 6.26, -.12), (3.32, .14, .26), 'Paint', (.82, .80, .74), .015)
    flat(fl)

    # ---------------- 2. Back wall, side wings, tall frosted window, elevator doors & T4 sign
    wl = Mesh('Stair_Wall')
    Y = 6.2
    H = 5.4
    cream_w = (.96, .91, .81)
    sage_dado = (.54, .70, .60)
    trim = (.98, .95, .89)
    ora = (.95, .50, .14)
    grn = (.22, .58, .40)

    # Back wall (split around the tall frosted window at x -0.45..1.15, z 1.15..4.65)
    wl.grid((-10.5, Y, 0), (10.05, 0, 0), (0, 0, H), 12, 8, 'Facade', cream_w, (5.0, 3.2))
    wl.grid((1.15, Y, 0), (9.35, 0, 0), (0, 0, H), 12, 8, 'Facade', cream_w, (4.7, 3.2))
    wl.grid((-.45, Y, 0), (1.60, 0, 0), (0, 0, 1.15), 2, 2, 'Facade', cream_w, (.8, .7))
    wl.grid((-.45, Y, 4.65), (1.60, 0, 0), (0, 0, H - 4.65), 2, 2, 'Facade', cream_w, (.8, .5))
    # Dado rail & painted lower band
    for x0, dx in ((-10.5, 10.05), (1.15, 9.35)):
        wl.grid((x0, Y - .015, 0), (dx, 0, 0), (0, 0, 1.05), 10, 2, 'Paint', sage_dado, (dx * .5, .6))
        wl.box((x0 + dx / 2, Y - .04, 1.06), (dx, .06, .08), 'Wood', WOODL, .012)
        wl.box((x0 + dx / 2, Y - .03, .08), (dx, .05, .16), 'Paint', (.36, .46, .42), .01)
    # Short dado strip under window
    wl.grid((-.45, Y - .015, 0), (1.60, 0, 0), (0, 0, 1.05), 2, 2, 'Paint', sage_dado, (.8, .6))
    wl.box((.35, Y - .04, 1.06), (1.60, .06, .08), 'Wood', WOODL, .012)
    wl.box((.35, Y - .03, .08), (1.60, .05, .16), 'Paint', (.36, .46, .42), .01)
    # Side wing walls (dollhouse, no front wall, no ceiling)
    for sx, sgn in ((-10.4, 1), (10.4, -1)):
        wl.grid((sx, -4.4 if sgn > 0 else Y, 0), (0, (Y + 4.4) * sgn, 0), (0, 0, H), 10, 6, 'Facade', cl(cream_w, .95), (5.2, 3.2))
        wl.grid((sx + sgn * .018, -4.4 if sgn > 0 else Y, 0), (0, (Y + 4.4) * sgn, 0), (0, 0, 1.05), 8, 2, 'Paint', sage_dado, (4.2, .6))
        wl.box((sx + sgn * .04, .9, 1.06), (.06, Y + 4.4, .08), 'Wood', WOODL, .012)

    # Tall frosted window (centre-left of the elevator, x .35)
    wx, wz0, wz1, ww = .35, 1.15, 4.65, 1.60
    wl.box((wx, Y - .06, wz0), (ww + .18, .22, .10), 'Paint', trim, .02)
    wl.box((wx, Y - .04, wz1), (ww + .18, .18, .10), 'Paint', trim, .02)
    for q in S:
        wl.box((wx + q * (ww / 2 + .04), Y - .04, (wz0 + wz1) / 2), (.10, .18, wz1 - wz0 + .08), 'Paint', trim, .015)
    # Frosted glass backing + soft diagonal light grid
    wl.grid((wx - ww / 2, Y + .04, wz0 + .05), (ww, 0, 0), (0, 0, wz1 - wz0 - .10), 4, 8, 'Sheet', (.86, .95, .98), (1.2, 2.6))
    for z in np.linspace(wz0 + .55, wz1 - .55, 4):
        wl.box((wx, Y - .01, z), (ww - .04, .04, .05), 'Paint', trim, .008)
    wl.box((wx, Y - .01, (wz0 + wz1) / 2), (.05, .04, wz1 - wz0 - .06), 'Paint', trim, .008)
    # Transom louvre bar at top
    for k in range(3):
        wl.box((wx, Y - .02, wz1 - .20 - k * .11), (ww - .08, .05, .03), 'Paint', (.80, .86, .84), .005)

    # Out-of-order elevator doors (back wall centre-right, x = 2.65)
    ex, ew, eh = 2.65, 1.56, 2.38
    wl.box((ex, Y - .08, eh / 2), (ew + .26, .18, eh + .14), 'Paint', (.32, .38, .40), .02)
    wl.box((ex, Y - .11, eh + .08), (ew + .32, .22, .12), 'Paint', (.24, .30, .32), .02)
    for q in S:
        wl.box((ex + q * .385, Y - .03, eh / 2), (.75, .05, eh - .04), 'Steel', (.66, .70, .72), .012)
        wl.box((ex + q * .03, Y - .058, eh / 2), (.028, .016, eh - .06), 'Rubber', INKC, .004)
        # Subtle scuff/panel bands on stainless doors
        for z in (.45, 1.25):
            wl.box((ex + q * .385, Y - .056, z), (.66, .006, .02), 'Steel', (.56, .60, .62), .002)
    # Call button box & indicator header
    wl.box((ex + ew / 2 + .24, Y - .05, 1.18), (.16, .05, .36), 'Steel', (.58, .62, .64), .01)
    for z, c in ((1.26, YEL), (1.10, (.5, .5, .52))):
        wl.ball((ex + ew / 2 + .24, Y - .082, z), (.032, .015, .032), 'Shiny', c, 10)
    wl.box((ex, Y - .12, eh + .28), (.76, .08, .22), 'Steel', (.18, .20, .22), .015)
    wl.box((ex - .16, Y - .165, eh + .28), (.20, .015, .12), 'Glow', (1, .42, .22), .005)
    wl.box((ex + .16, Y - .165, eh + .28), (.20, .015, .12), 'Plain', (.35, .18, .14), .005)
    # Out-of-order paper notice taped across the doors + yellow warning tape
    decal(wl, 'front', (ex, Y - .072, 1.38), .62, .86, 'notice', turn=-3)
    for q in S:
        wl.box((ex + q * .28, Y - .076, 1.79), (.14, .008, .05), 'Paper', (.96, .84, .48), .002, (0, .25 * q, 0))
    wl.box((ex, Y - .085, 1.05), (ew + .10, .012, .075), 'Paint', (.98, .78, .12), .004, (0, .14, 0))
    wl.box((ex, Y - .090, 1.56), (ew + .10, .012, .075), 'Paint', (.98, .78, .12), .004, (0, -.12, 0))

    # Floor number "T4" built from crisp 3D geometry (left of the tall window, high and readable)
    tx, ty, tz = -.92, Y - .05, 3.55
    wl.box((tx, ty + .01, tz), (1.06, .04, .76), 'Paint', (.98, .96, .92), .02)
    wl.box((tx, ty, tz), (1.00, .03, .70), 'Paint', (.16, .42, .44), .015)
    # Letter 'T'
    wl.box((tx - .22, ty - .032, tz + .17), (.32, .045, .075), 'Paint', ora, .008)
    wl.box((tx - .22, ty - .032, tz - .02), (.085, .045, .36), 'Paint', ora, .008)
    # Digit '4'
    wl.box((tx + .24, ty - .032, tz), (.082, .045, .42), 'Paint', YEL, .008)
    wl.box((tx + .14, ty - .032, tz - .04), (.28, .045, .075), 'Paint', YEL, .008)
    wl.box((tx + .10, ty - .032, tz + .08), (.078, .045, .24), 'Paint', YEL, .008, (0, .42, 0))
    flat(wl)

    # ---------------- 3. Wide staircase UP (back left) & staircase DOWN (back right) + orange-green handrails
    st = Mesh('Stair_Steps')
    # UP staircase: x -4.2..-1.2, y 2.6..6.0, rising to z 2.9
    n_up = 12
    x0_u, x1_u = -4.2, -1.2
    cx_u = (x0_u + x1_u) / 2
    w_u = x1_u - x0_u
    y0_u, y1_u = 2.6, 6.0
    dy_u = (y1_u - y0_u) / n_up
    dz_u = 2.9 / n_up
    for i in range(n_up):
        y_a = y0_u + i * dy_u
        z_t = (i + 1) * dz_u
        st.box((cx_u, y_a + dy_u / 2, z_t / 2), (w_u, dy_u + .01, z_t), 'Terrazzo', (.92, .89, .82), .012)
        st.box((cx_u, y_a + .018, z_t - .004), (w_u + .01, .05, .022), 'Paint', (.84, .58, .28), .004)
    # Upper landing shelf at z = 2.9
    st.box((cx_u - .5, 6.08, 2.86), (w_u + 1.1, .42, .08), 'Terrazzo', (.92, .89, .82), .01)
    # Stringer trims on both sides of UP staircase
    for sx in (x0_u - .06, x1_u + .06):
        ang = math.atan2(2.9, y1_u - y0_u)
        ln = math.hypot(y1_u - y0_u, 2.9)
        st.box((sx, (y0_u + y1_u) / 2, 1.45), (.12, ln, .22), 'Paint', (.28, .50, .42), .015, (ang, 0, 0))
    # Orange-green handrails on UP staircase
    for sx in (x0_u - .08, x1_u + .08):
        for t in (0, .33, .66, 1.0):
            yy = y0_u + t * (y1_u - y0_u)
            zz = t * 2.9
            st.tube([(sx, yy, zz), (sx, yy, zz + .90)], .032, 'Shiny', grn, 10)
            st.ball((sx, yy, zz + .91), .036, 'Shiny', ora, 10)
        st.tube([(sx, y0_u - .08, .88), (sx, y1_u + .06, 2.9 + .88)], .042, 'Shiny', ora, 12)
        st.tube([(sx, y0_u, .46), (sx, y1_u, 2.9 + .46)], .024, 'Shiny', grn, 8)

    # DOWN staircase at right back (opening x 4.0..7.2, y 2.8..6.2)
    n_dn = 10
    cx_d, w_d = 5.6, 3.16
    for i in range(n_dn):
        y_a = 2.95 + i * .31
        z_t = -(i + 1) * .26
        st.box((cx_d, y_a + .155, z_t - .12), (w_d, .32, .24), 'Terrazzo', (.76, .74, .68), .01)
        st.box((cx_d, y_a + .018, z_t + .004), (w_d, .048, .018), 'Paint', (.80, .54, .26), .003)
    # Dark side walls inside the stairwell shaft going down
    st.grid((3.98, 2.8, -2.7), (0, 3.4, 0), (0, 0, 2.7), 4, 4, 'Paint', (.44, .52, .48), (2, 1.5))
    st.grid((7.22, 6.2, -2.7), (0, -3.4, 0), (0, 0, 2.7), 4, 4, 'Paint', (.44, .52, .48), (2, 1.5))
    st.grid((4.0, 6.22, -2.7), (3.2, 0, 0), (0, 0, 2.7), 4, 4, 'Paint', (.38, .46, .42), (2, 1.5))
    # Protective railing around the DOWN opening (front edge y=2.76 and left edge x=3.94)
    for x in np.linspace(3.96, 7.20, 7):
        st.tube([(x, 2.76, 0), (x, 2.76, .92)], .028, 'Shiny', grn, 8)
    for y in np.linspace(2.76, 6.10, 6):
        st.tube([(3.94, y, 0), (3.94, y, .92)], .028, 'Shiny', grn, 8)
    st.tube([(3.94, 2.76, .94), (7.22, 2.76, .94)], .042, 'Shiny', ora, 12)
    st.tube([(3.94, 2.76, .94), (3.94, 6.16, .94)], .042, 'Shiny', ora, 12)
    st.tube([(3.94, 2.76, .48), (7.22, 2.76, .48)], .022, 'Shiny', grn, 8)
    st.tube([(3.94, 2.76, .48), (3.94, 6.16, .48)], .022, 'Shiny', grn, 8)
    prop(st)

    # ---------------- 4. Home-made slide on top of the UP staircase
    # Straight from (x -2.4, y 5.6, z 2.75) down to (x -2.4, y 1.95, z .30), width 1.0
    sl = Mesh('Stair_Slide')
    sx_c, sw = -2.4, 1.0
    p0 = Vector((sx_c, 5.6, 2.75))
    p1 = Vector((sx_c, 1.95, .30))
    d_sl = p1 - p0
    L_sl = d_sl.length
    mid_sl = (p0 + p1) * .5
    pitch_sl = math.atan2(p0.z - p1.z, p0.y - p1.y)  # positive slopes down toward -y

    # Under-layer mattresses tucked beneath the planks (quilted & soft)
    for k, t in enumerate((.20, .52, .82)):
        pm = p0.lerp(p1, t) - Vector((0, 0, .14))
        sl.box(pm, (sw + .08, L_sl * .28, .15), 'Quilt', (CORAL, SKYB, (.98, .86, .52))[k], .04, (pitch_sl, 0, 0))
    # Wooden plank spine
    sl.box(mid_sl - Vector((0, 0, .055)), (sw + .04, L_sl + .06, .065), 'Wood', WOODL, .012, (pitch_sl, 0, 0))
    # Smooth cardboard sliding surface on top (real uv tiling, crisp tape strips)
    sl.box(mid_sl + Vector((0, 0, .005)), (sw - .04, L_sl + .08, .042), 'Kraft', cl(KR, 1.08), .01, (pitch_sl, 0, 0))
    for t in (.15, .42, .70, .92):
        pt = p0.lerp(p1, t) + Vector((0, 0, .029))
        sl.box(pt, (sw - .02, .07, .008), 'Paper', (.95, .82, .52), .002, (pitch_sl, 0, 0))
    # Colourful padded side bumpers (segmented cushions + duct tape)
    bcols = (CORAL, YEL, MINT, SKYB, PINK)
    for q in S:
        bx = sx_c + q * (sw / 2 + .03)
        for k in range(5):
            t0, t1 = k / 5, (k + 1) / 5
            pa = p0.lerp(p1, (t0 + t1) * .5)
            sl.box((bx, pa.y, pa.z + .095), (.13, L_sl / 5 - .02, .16), 'Cloth', bcols[(k + (q > 0)) % len(bcols)], .045, (pitch_sl, 0, 0))
    # Landing cushion at bottom of the slide
    sl.box((sx_c, 1.88, .16), (1.18, .58, .14), 'Quilt', MINT, .045)
    # Rope tying the top of the slide to the stairwell handrail & side cleats
    sl.tube([(sx_c - .54, 5.52, 2.74), (sx_c - .96, 5.65, 3.02), (-4.28, 5.68, 3.16), (-4.28, 5.52, 3.10)], .022, 'Cloth', (.92, .80, .54), 7)
    sl.tube([(sx_c + .54, 5.52, 2.74), (sx_c + .98, 5.62, 2.98), (-1.12, 5.65, 3.12)], .022, 'Cloth', (.92, .80, .54), 7)
    prop(sl)

    # ---------------- 5. Props: fire extinguisher, notice board, plants, cartons, bamboo carrying pole
    pr = Mesh('Stair_Props')

    # Fire extinguisher (right of the elevator doors, x = 3.68, y = 5.75)
    fx, fy = 3.68, 5.78
    pr.box((fx, fy, .05), (.28, .28, .10), 'Paint', (.22, .22, .24), .015)
    pr.lathe((fx, fy, .10), [(0, 0), (.11, 0), (.12, .05), (.12, .52), (.10, .60), (.045, .65), (.045, .72), (0, .72)], 'Shiny', RED, 20)
    pr.box((fx, fy - .122, .38), (.16, .01, .22), 'Paper', WHITE, .002)
    pr.tube([(fx, fy, .70), (fx + .08, fy - .02, .77)], .014, 'Rubber', INKC, 6)
    pr.tube([(fx - .02, fy, .68), (fx - .14, fy - .06, .56), (fx - .15, fy - .08, .34)], .016, 'Rubber', INKC, 7)
    pr.lathe((fx - .15, fy - .08, .34), [(.018, 0), (.038, -.10)], 'Rubber', INKC, 10)

    # Notice board (left back wall, x = -6.0, y = 6.13, z = 1.95)
    nbx, nby, nbz = -6.0, Y - .07, 1.95
    pr.box((nbx, nby, nbz), (1.92, .06, 1.24), 'Wood', WOODD, .015)
    pr.grid((nbx - .88, nby - .034, nbz - .54), (1.76, 0, 0), (0, 0, 1.08), 4, 2, 'Cork', (.82, .60, .38), (2, 1.2))
    for px, pz, w, h, pnm, trn in (
        (nbx - .52, nbz + .16, .42, .52, 'menu', 4),
        (nbx + .02, nbz + .12, .44, .54, 'poster2', -5),
        (nbx + .54, nbz + .18, .48, .30, 'slip', 3),
        (nbx - .36, nbz - .28, .28, .28, 'st_mcu', -6),
        (nbx + .26, nbz - .26, .34, .34, 'notice', 5),
    ):
        decal(pr, 'front', (px, nby - .040, pz), w, h, pnm, turn=trn)
        pr.ball((px, nby - .048, pz + h * .40), (.020, .012, .020), 'Shiny', random.choice((RED, YEL, SKYB, MINT)), 8)

    # Potted plants (grouped outside the central free zone)
    for px, py, sc_, sd in ((-5.15, 5.55, 1.0, 21), (-7.4, 3.2, 1.15, 22), (8.2, 5.45, 1.1, 23), (8.6, 2.5, .95, 24), (3.65, 2.45, .82, 25)):
        pr.lathe((px, py, 0), [(0, 0), (.18 * sc_, 0), (.24 * sc_, .32 * sc_), (.27 * sc_, .34 * sc_), (.27 * sc_, .42 * sc_), (.22 * sc_, .42 * sc_), (0, .38 * sc_)], 'Plain', (.82, .42, .26), 16)
        pr.tube([(px, py, .36 * sc_), (px + .03 * sc_, py, .74 * sc_)], [.035 * sc_, .022 * sc_], 'Wood', (.44, .30, .20), 6)
        leafball(pr, (px, py, .86 * sc_), .36 * sc_, 8, sd, (.30, .60, .28))

    # Stacked moving cartons on the landing sides (outside x -3.9..3.9, y -2.3..2.1)
    carton(pr, -5.6, 3.4, 0, .86, .68, .58, .18, 'care')
    carton(pr, -5.52, 3.42, .58, .64, .52, .46, -.22, 'logo')
    carton(pr, -4.75, 4.1, 0, .60, .54, .44, -.35)
    carton(pr, 8.2, 3.8, 0, .92, .72, .64, -.16, 'logo')
    carton(pr, 8.15, 3.82, .64, .64, .52, .44, .28, 'care')
    carton(pr, 9.0, 4.45, 0, .58, .50, .42, .35)
    carton(pr, -6.9, 5.2, 0, .74, .60, .52, .08, 'fragile')

    # Bamboo carrying pole leaning against the back wall (between the window and elevator)
    bp_bot = Vector((1.48, 5.62, .04))
    bp_top = Vector((1.72, 6.08, 2.38))
    pr.tube([bp_bot, bp_top], .038, 'Wood', (.76, .66, .34), 10)
    for t in (.15, .32, .50, .68, .85):
        pm = bp_bot.lerp(bp_top, t)
        pr.ball(pm, (.044, .044, .018), 'Wood', (.58, .48, .22), 10)
    # Tied hemp rope loop on each end of the bamboo pole
    for t in (.08, .92):
        pm = bp_bot.lerp(bp_top, t)
        ring(pr, pm, .052, .012, 'Cloth', (.88, .76, .52), 'x', 14, 6)
    prop(pr)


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
            wheel(v, s * .84, y, .32, .22)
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
    what = sys.argv[sys.argv.index('--') + 1]; dict(room=room, stair=stair, road=road, home=home)[what](); finish('Move' + what.capitalize())
