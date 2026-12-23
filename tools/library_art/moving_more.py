# Level 13, second half of the belongings: what the other roommates pack, lunch, the numbered cargo and the presents for the new flat (MoreThings.fbx).
# blender -b -P moving_more.py      Same rules as moving.py: modelled in cells, cell (0,0,0) centred on the origin.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from moving import *

def puffy(flat=False):
    """the fluffy quilt, standing two cells high; and pressed down to one"""
    m = thing('Puffy_Flat' if flat else 'Puffy'); pk = (.99, .70, .78); pk2 = (.98, .86, .88); top = .44 if flat else 1.44; n = 2 if flat else 4; h = (top + .46) / n
    for k in range(n): puff(m, (.5, .5, -.46 + h * (k + .5)), (.95 - .03 * (k % 2), .95 - .03 * (k % 2), h * .58), 'Cloth', pk if k % 2 == 0 else pk2, .44, 30)
    lift = (top + .46) / 2; mid = -.46 + lift; e = .34; pw = lambda v: math.copysign(abs(v) ** e, v)
    for ax in (0, 1):  # one ribbon each way round
        p = [(.955 * pw(math.cos(t)), mid + (lift - .02) * pw(math.sin(t))) for t in np.linspace(0, 2 * PI, 44)]; m.tube([(.5 + a, .5, z) if ax == 0 else (.5, .5 + a, z) for a, z in p], .040, 'Cloth', MINT, 8, False)
    for q in S: m.ball((.5 + q * .21, .5, top - .03), (.20, .13, .060), 'Cloth', MINT, 14, rot=(0, 0, q * .3)); m.box((.5 + q * .13, .27, top - .035), (.10, .30, .030), 'Cloth', cl(MINT, .92), .01, (0, 0, -q * .4))
    m.ball((.5, .5, top - .02), (.075, .075, .055), 'Cloth', cl(MINT, .85), 12); m.build(False)


def buttons():
    m = thing('Buttons'); y = (.97, .76, .20); y2 = (.88, .64, .12)
    m.lathe((0, 0, -.46), [(0, 0), (.41, 0), (.445, .04), (.455, .10), (.455, .58), (.435, .62)], 'Shiny', shade(y2, y, -.46 * C, .2 * C), 32)
    m.lathe((0, 0, .14), [(.435, 0), (.468, .02), (.468, .18), (.445, .21), (0, .215)], 'Shiny', y, 32)
    ring(m, (0, 0, .145), .468, .018, 'Brass', GOLD, 'z', 32, 6); ring(m, (0, 0, -.42), .448, .018, 'Brass', GOLD, 'z', 32, 6)
    m.lathe((0, 0, .358), [(0, 0), (.38, 0)], 'Plain', CREAMC, 28); decal(m, 'top', (0, 0, .362), .52, .52, 'swirl')
    for x, yy, r, col in ((-.20, -.12, .072, CORAL), (.16, -.16, .062, SKYB), (.04, .12, .080, MINT), (-.18, .16, .055, PINK), (.22, .08, .068, RED), (.02, -.02, .052, (.62, .50, .86))):
        m.lathe((x, yy, .365), [(0, 0), (r, 0), (r, .035), (r * .82, .045), (0, .045)], 'Shiny', col, 16); ring(m, (x, yy, .405), r * .72, .009, 'Plain', col, 'z', 16, 5)
        for q in S: m.ball((x + q * r * .25, yy, .412), (.012, .012, .006), 'Plain', INKC, 6)
    u0, v0, du, dv = reg('logo'); wrap = lambda p, a, b: Vector((.459 * math.sin((a - .5) * 1.4), -.459 * math.cos((a - .5) * 1.4), p[2])); m.grid((0, 0, -.30), (1, 0, 0), (0, 0, .30), 10, 1, 'MovePrint', (1, 1, 1), (du, dv), (u0, v0), wrap); m.build(False)


def rolling_pin():
    m = thing('RollingPin')
    m.lathe((0, 0, .20), [(.14, 0), (.28, .03), (.38, .10), (.42, .20), (.425, 1.40), (.38, 1.50), (.28, 1.57), (.14, 1.60)], 'Wood', shade(WOODD, WOODL, .20 * C, 1.80 * C), 28)
    for z in (.28, 1.72): ring(m, (0, 0, z), .418, .018, 'Wood', WOODD, 'z', 28, 6)
    for s_ in S:
        z0 = 1.80 if s_ > 0 else .20; d = 1 if s_ > 0 else -1
        m.lathe((0, 0, z0), [(.14, 0), (.14, d * .10), (.11, d * .12)], 'Steel', STEELC, 18)
        m.lathe((0, 0, z0 + d * .10), [(.11, 0), (.155, d * .12), (.175, d * .32), (.165, d * .48), (.11, d * .55), (0, d * .56)], 'Shiny', RED, 20)
        m.ball((0, 0, z0 + d * .54), (.11, .11, .05), 'Shiny', (.72, .12, .10), 12)
    decal(m, 'front', (0, -.428, 1.00), .30, .30, 'star'); m.build(False)


def clay_pot():
    m = thing('ClayPot'); br = (.54, .28, .17); dk = (.38, .18, .11)
    m.lathe((0, 0, -.46), [(0, 0), (.26, 0), (.36, .08), (.41, .24), (.41, .44), (.36, .54), (.38, .58), (.34, .60), (.32, .52), (0, .52)], 'Plain', shade(dk, br, -.46 * C, .14 * C), 28)
    m.lathe((0, 0, .06), [(0, 0), (.32, 0), (.32, .05), (0, .05)], 'Shiny', (.82, .54, .26), 24)
    m.lathe((0, 0, .12), [(.34, 0), (.375, .04), (.36, .10), (.26, .19), (.14, .24), (0, .26)], 'Plain', br, 28)
    ring(m, (0, 0, .14), .368, .016, 'Plain', dk, 'z', 28, 6); m.lathe((0, 0, .375), [(.075, 0), (.055, .03), (.09, .065), (.08, .09), (0, .095)], 'Plain', dk, 16)
    for q in S:
        m.tube([(q * .38, -.12, -.02), (q * .455, -.08, .03), (q * .455, .08, .03), (q * .38, .12, -.02)], .042, 'Plain', dk, 8)
        m.ball((q * .35, -.01, -.04), (.05, .14, .06), 'Plain', br, 10)
    decal(m, 'front', (0, -.416, -.16), .28, .28, 'fox'); m.build(False)


def water_jug():
    m = thing('WaterJug'); bl = (.34, .70, .94); bl2 = (.18, .52, .82)
    prof = [(0, 0), (.34, 0), (.41, .06), (.43, .14)]
    for k in range(5): z = .24 + k * .20; prof += [(.43, z), (.395, z + .05), (.43, z + .10)]
    prof += [(.41, 1.32), (.32, 1.46), (.22, 1.54), (.19, 1.62), (.19, 1.72), (0, 1.72)]
    m.lathe((-.02, 0, -.46), prof, 'Shiny', shade(bl2, bl, -.46 * C, 1.26 * C), 28)
    m.lathe((-.02, 0, 1.26), [(.205, 0), (.215, .02), (.215, .18), (.195, .20), (0, .205)], 'Shiny', WHITE, 24)
    for k in range(10): a = k * PI / 5; m.box((-.02 + .212 * math.cos(a), .212 * math.sin(a), 1.36), (.018, .018, .14), 'Plain', (.86, .88, .92), .004)
    m.tube([(.35, 0, .98), (.455, 0, .94), (.46, 0, .56), (.42, 0, .38), (.36, 0, .34)], .055, 'Shiny', WHITE, 10)
    m.box((-.02, 0, -.42), (.68, .68, .06), 'Plain', (.70, .90, 1.0), .02)
    u0, v0, du, dv = reg('upright'); wrap = lambda p, a, b: Vector((-.02 + .434 * math.sin((a - .5) * 1.1), -.434 * math.cos((a - .5) * 1.1), p[2])); m.grid((0, 0, -.04), (1, 0, 0), (0, 0, .42), 10, 1, 'MovePrint', (1, 1, 1), (du, dv), (u0, v0), wrap); m.build(False)


def kettle():
    m = thing('Kettle'); og = ORANGE; og2 = (.82, .36, .08)
    m.lathe((-.04, 0, -.46), [(0, 0), (.34, 0), (.41, .08), (.435, .28), (.42, .56), (.34, .82), (.26, .92), (.28, .96), (.24, .98), (0, .98)], 'Shiny', shade(og2, og, -.46 * C, .52 * C), 30)
    m.lathe((-.04, 0, .50), [(.245, 0), (.26, .05), (.18, .16), (.08, .20), (0, .21)], 'Shiny', (.96, .58, .18), 24); m.lathe((-.04, 0, .70), [(.055, 0), (.045, .04), (.075, .08), (.06, .11), (0, .115)], 'Rubber', INKC, 14)
    m.tube([(-.04, -.32, .48), (-.04, -.32, 1.08), (-.04, -.20, 1.32), (-.04, 0, 1.40), (-.04, .20, 1.32), (-.04, .32, 1.08), (-.04, .32, .48)], .042, 'Steel', STEELC, 10)
    m.tube([(-.04, -.16, 1.36), (-.04, 0, 1.40), (-.04, .16, 1.36)], .062, 'Rubber', INKC, 10)
    m.tube([(.34, 0, .06), (.42, 0, .24), (.455, 0, .48), (.46, 0, .68)], [.095, .078, .062, .050], 'Shiny', og2, 12); m.ball((.46, 0, .69), (.058, .058, .04), 'Rubber', INKC, 10)
    for k in range(8): a = k * PI / 4; m.ball((-.04 + .432 * math.cos(a), .432 * math.sin(a), .06), (.045, .045, .045), 'Plain', WHITE, 10)
    for k in range(8): a = k * PI / 4 + PI / 8; m.ball((-.04 + .418 * math.cos(a), .418 * math.sin(a), -.18), (.038, .038, .038), 'Plain', WHITE, 10)
    m.build(False)


def picnic_mat():
    m = thing('PicnicMat'); rd = RED; wh = WHITE; lt = (.46, .26, .14)
    m.lathe((-.46, 0, 0), [(.36, 0), (.415, .03), (.415, 1.88), (.36, 1.91)], 'Cloth', rd, 28, (1, 0, 0))
    for k in range(8):
        x = -.32 + k * .22; m.lathe((x, 0, 0), [(.418, 0), (.420, .08)], 'Cloth', wh if k % 2 else (.94, .42, .38), 28, (1, 0, 0))
    for x in (-.45, 1.44):
        m.lathe((x, 0, 0), [(0, 0), (.38, 0)], 'Cloth', (.64, .14, .12), 24, (1 if x > 0 else -1, 0, 0))
        m.tube([(x, (.03 + .34 * t) * math.cos(t * 18), (.03 + .34 * t) * math.sin(t * 18)) for t in np.linspace(0, 1, 56)], .022, 'Cloth', wh, 6)
    for x in (-.06, 1.06):
        m.lathe((x, 0, 0), [(.422, 0), (.442, .02), (.442, .12), (.422, .14)], 'Plain', lt, 28, (1, 0, 0))
        m.box((x + .07, -.44, .0), (.11, .04, .11), 'Brass', GOLD, .012); m.box((x + .07, -.455, .0), (.05, .02, .05), 'Plain', lt, .006)
    m.tube([(.01, 0, .43), (.25, 0, .46), (.75, 0, .46), (.99, 0, .43)], .036, 'Plain', lt, 8); m.build(False)


def guitar_case():
    m = thing('GuitarCase'); og = (.94, .46, .12); og2 = (.76, .30, .08)
    body = [(0, -.46), (.28, -.44), (.43, -.24), (.445, .04), (.36, .30), (.30, .52), (.36, .74), (.36, .96), (.24, 1.14), (.17, 1.24), (.17, 2.02), (.22, 2.16), (.21, 2.40), (.12, 2.46), (0, 2.46)]
    o = [(x, z) for x, z in body] + [(-x, z) for x, z in body[::-1] if x > 1e-6]
    m.slab(o, -.26, .28, 'Shiny', og, bev=.04); m.slab([(x * .94, z * .99) for x, z in o], -.28, -.24, 'Shiny', og2, bev=.02)
    m.slab([(x * .94, z * .99) for x, z in o], .26, .30, 'Shiny', og2, bev=.02)
    for z in (-.42, .42, 1.38, 2.26):
        x = .38 if z < .9 else .20
        m.box((x, -.295, z), (.09, .05, .14), 'Brass', GOLD, .012); m.box((x, -.308, z + .03), (.05, .03, .05), 'Brass', (.72, .50, .14), .006)
    m.tube([(.34, 0, .64), (.455, 0, .70), (.455, 0, 1.14), (.34, 0, 1.20)], .040, 'Rubber', INKC, 8)
    for q in S: m.box((q * .22, 0, -.468), (.10, .18, .025), 'Rubber', INKC, .008)
    decal(m, 'front', (0, -.288, .12), .40, .40, 'lay2'); decal(m, 'front', (0, -.288, .72), .28, .28, 'st_mcu'); decal(m, 'back', (0, .308, .18), .36, .36, 'st_bear'); m.build(False)


def slippers():
    """two pairs, big and round enough to fill their cells"""
    m = thing('Slippers')
    for x, c, d in ((-.23, (.42, .60, .92), CREAMC), (.23, (.42, .60, .92), CREAMC), (.77, (.98, .84, .62), CORAL), (1.23, (.98, .84, .62), CORAL)):
        puff(m, (x, 0, -.38), (.205, .46, .09), 'Rubber', (.96, .94, .90), .7, 18); puff(m, (x, 0, -.27), (.195, .44, .06), 'Cloth', d, .7, 18)
        m.ball((x, -.16, -.20), (.205, .30, .26), 'Fur', c, 18, bot=-.12); m.ball((x, -.36, -.02), (.085, .075, .075), 'Fur', d, 12)
        for q in S: m.ball((x + q * .075, -.415, -.12), (.020, .014, .024), 'Shiny', INKC, 8)
    m.build(False)


def puffy_flat(): puffy(True)


def yarn():
    m = thing('Yarn'); c = (.5, .5 - .5, 0)
    m.box((.5, 0, -.26), (1.76, .84, .38), 'Wood', WOODL, .09)
    m.box((.5, 0, -.06), (1.84, .90, .09), 'Wood', WOODD, .03)
    for z in (-.38, -.28, -.18): m.tube([(.5 + .90 * math.copysign(abs(math.cos(t)) ** .32, math.cos(t)), .43 * math.copysign(abs(math.sin(t)) ** .32, math.sin(t)), z) for t in np.linspace(0, 2 * PI, 48)], .022, 'Wood', WOODD, 6, False)
    for q in S: m.tube([(.5 + q * .90, -.22, -.06), (.5 + q * .94, -.16, .14), (.5 + q * .94, .16, .14), (.5 + q * .90, .22, -.06)], .036, 'Wood', WOODD, 8)
    for x, y, z, r, col in ((.02, -.02, .10, .31, RED), (.54, .06, .14, .30, MINT), (1.02, -.04, .09, .29, YEL)):
        m.ball((x, y, z), r, 'Cloth', col, 22)
        for k in range(3):
            a = k * 1.05 + x; ring(m, (x, y, z), r + .006, .020, 'Cloth', tuple(min(1, q * 1.12) for q in col), 'x' if k == 0 else 'y' if k == 1 else 'z', 20, 6)
    for p0, p1, col in (((.18, -.18, .02), (.86, .20, .44), STEELC), ((.32, .16, -.02), (1.24, -.18, .42), STEELC)):
        m.tube([p0, p1], .024, 'Steel', col, 8); m.ball(p1, .052, 'Shiny', WOODD, 10)
    m.build(False)


def chili():
    m = thing('Chili')
    m.lathe((0, 0, -.46), [(0, 0), (.34, 0), (.38, .05), (.39, .54), (.34, .64), (.27, .69), (.27, .79), (.30, .82), (.24, .82)], 'Shiny', (.82, .94, .96), 28)
    m.lathe((0, 0, -.42), [(0, 0), (.33, 0), (.35, .04), (.35, .48), (.30, .55), (0, .55)], 'Shiny', RED, 24)
    for a in (0, 2.1, 4.2): m.ball((.22 * math.cos(a), .22 * math.sin(a), -.08 + .08 * math.sin(a)), .07, 'Shiny', (.96, .58, .18), 10)
    m.lathe((0, 0, .33), [(.34, -.10), (.36, -.04), (.31, .02), (.30, .09), (.18, .13), (0, .14)], 'Cloth', CREAMC, 26)
    ring(m, (0, 0, .31), .305, .022, 'Cloth', YEL, 'z', 24, 6)
    for q in S: m.tube([(q * .02, -.31, .31), (q * .12, -.38, .26), (q * .10, -.37, .18)], .018, 'Cloth', YEL, 6)
    m.box((0, -.365, -.14), (.44, .04, .30), 'Paper', WHITE, .01); decal(m, 'front', (0, -.388, -.14), .40, .25, 'care')
    m.build(False)


def dumbbell():
    m = thing('Dumbbell'); dk = (.20, .21, .24)
    m.tube([(-.05, 0, 0), (1.05, 0, 0)], .11, 'Steel', STEELC, 16)
    for x in (.12, .88): m.lathe((x, 0, 0), [(.11, -.04), (.17, -.02), (.17, .02), (.11, .04)], 'Rubber', INKC, 14, (1, 0, 0))
    for q in S:
        x = .5 + q * .64
        m.lathe((x - q * .26, 0, 0), [(0, 0), (.38, 0), (.43, .05), (.43, .40), (.38, .45), (0, .45)], 'Rubber', dk, 6, (q, 0, 0))
        m.ball((x, -.375, .0), (.05, .015, .05), 'Plain', WHITE, 10)
        m.box((x, -.37, .12), (.18, .02, .05), 'Plain', WHITE, .005)
        m.box((x, -.37, -.12), (.12, .02, .05), 'Plain', WHITE, .005)
    m.build(False)


def trophy():
    m = thing('Trophy')
    m.box((0, 0, -.34), (.74, .74, .24), 'Wood', WOODD, .03); m.box((0, 0, -.18), (.62, .62, .10), 'Wood', WOODL, .02)
    m.box((0, -.375, -.34), (.46, .02, .14), 'Brass', GOLD, .005); decal(m, 'front', (0, -.388, -.34), .42, .12, 'star')
    m.lathe((0, 0, -.13), [(0, 0), (.24, 0), (.20, .06), (.11, .16), (.09, .42), (.15, .52), (.12, .56), (0, .56)], 'Brass', GOLD, 24)
    m.lathe((0, 0, .42), [(0, 0), (.18, .04), (.34, .22), (.41, .50), (.44, .88), (.46, .95), (.42, .96), (.38, .88), (.30, .48), (0, .38)], 'Brass', GOLD, 28)
    for q in S: m.tube([(q * .39, 0, 1.24), (q * .47, 0, 1.18), (q * .47, 0, .86), (q * .36, 0, .70)], .042, 'Brass', GOLD, 8)
    decal(m, 'front', (0, -.428, 1.02), .28, .28, 'star')
    m.build(False)


def melon():
    m = thing('Melon'); mg = (.10, .32, .15)
    m.ball((.5, 0, 0), (.92, .45, .44), 'Shiny', GREEN, 28)
    for k in range(6):
        a = k * PI / 3; m.tube([(.5 + .92 * math.cos(t), .455 * math.sin(t) * math.cos(a), .445 * math.sin(t) * math.sin(a)) for t in np.linspace(.18, PI - .18, 18)], .030, 'Shiny', mg, 6)
    for k in range(5):
        x = -.16 + k * .33; r = math.sqrt(max(.04, 1 - ((x - .5) / .94) ** 2))
        m.tube([(x, .465 * r * math.cos(t), .455 * r * math.sin(t)) for t in np.linspace(0, 2 * PI, 28)], .015, 'Cloth', CREAMC, 5, False)
    for a in (0, PI / 2, PI, 3 * PI / 2): m.tube([(.5 + .93 * math.cos(t), .462 * math.sin(t) * math.cos(a), .452 * math.sin(t) * math.sin(a)) for t in np.linspace(.12, PI - .12, 18)], .014, 'Cloth', CREAMC, 5)
    m.tube([(-.40, 0, .02), (-.44, .02, .18), (-.41, .06, .30)], .030, 'Wood', (.30, .48, .22), 8)
    m.build(False)


def backpack():
    m = thing('Backpack')
    m.box((.5, .04, .46), (1.76, .74, 1.76), 'Cloth', NAVY, .22)
    m.box((.5, -.34, .18), (1.36, .20, .86), 'Cloth', (.12, .22, .48), .10)
    m.box((.5, -.36, .58), (1.30, .06, .06), 'Plain', YEL, .015)
    m.box((.5, -.28, .92), (1.42, .18, .06), 'Plain', YEL, .015)
    m.tube([(.22, .06, 1.34), (.22, .06, 1.44), (.78, .06, 1.44), (.78, .06, 1.34)], .042, 'Cloth', NAVY, 8)
    for q in S:
        x = .5 + q * .46; m.tube([(x, .40, 1.18), (x, .45, .64), (x, .44, -.12), (x, .36, -.36)], .085, 'Cloth', (.07, .12, .28), 8)
        m.box((.5 + q * .90, .06, -.02), (.08, .44, .54), 'Cloth', (.12, .22, .48), .03)
    m.tube([(.88, -.44, .54), (.94, -.46, .36)], .014, 'Steel', STEELC, 5); m.ball((.94, -.46, .30), (.09, .05, .09), 'Shiny', YEL, 12)
    decal(m, 'front', (.5, -.446, .16), .46, .46, 'st_mcu')
    m.build(False)


def fan_box():
    m = thing('FanBox')
    m.box((0, 0, .50), (.92, .88, 1.88), 'Kraft', YEL, .05)
    m.box((0, 0, 1.43), (.94, .22, .03), 'Paper', (.96, .80, .50), .008)
    m.box((0, -.44, 1.24), (.22, .03, .34), 'Paper', (.96, .80, .50), .008)
    ring(m, (0, -.452, .68), .30, .022, 'Plain', INKC, 'y', 28, 6)
    ring(m, (0, -.452, .68), .10, .018, 'Plain', INKC, 'y', 18, 6)
    for k in range(5):
        a = k * 2 * PI / 5; m.tube([(.08 * math.cos(a), -.452, .68 + .08 * math.sin(a)), (.28 * math.cos(a), -.452, .68 + .28 * math.sin(a))], .024, 'Plain', TEAL, 6)
    decal(m, 'front', (.26, -.446, 1.18), .28, .28, 'lay2')
    decal(m, 'front', (-.24, -.446, -.16), .30, .30, 'upright')
    decal(m, 'back', (0, .446, .52), .52, .52, 'care')
    m.build(False)


def shoe_box():
    m = thing('ShoeBox')
    m.box((.5, .5, -.24), (1.84, 1.76, .42), 'Paper', CORAL, .04)
    m.box((.5, .5, -.05), (1.90, 1.82, .12), 'Paper', WHITE, .03)
    m.box((.5, .5, .20), (1.80, 1.72, .38), 'Paper', WHITE, .04)
    m.box((.5, .5, .38), (1.86, 1.78, .12), 'Paper', CORAL, .03)
    for k in range(4):
        z = -.32 + k * .06; m.tube([(.22, -.39, z), (.78, -.39, z + .02)], .016, 'Cloth', WHITE, 6)
        m.tube([(.78, -.39, z), (.22, -.39, z + .02)], .016, 'Cloth', WHITE, 6)
    for q in S: m.ball((.5 + q * .30, -.395, -.22), .032, 'Steel', STEELC, 8)
    m.lathe((.5, -.395, .22), [(0, 0), (.07, 0)], 'Plain', INKC, 14, (0, -1, 0))
    decal(m, 'front', (.5, -.415, .22), .56, .28, 'bike')
    decal(m, 'top', (.5, .5, .446), .96, .48, 'logo')
    m.build(False)


def sewing():
    m = thing('Sewing')
    m.box((1.0, 0, -.37), (2.92, .88, .20), 'Wood', WOODD, .04)
    m.box((1.0, 0, -.255), (2.82, .78, .03), 'Brass', GOLD, .008)
    m.box((1.0, 0, -.215), (2.68, .66, .06), 'Shiny', NAVY, .02)
    m.box((2.0, 0, .52), (.76, .58, 1.38), 'Shiny', NAVY, .06)
    m.box((1.06, 0, .14), (1.96, .34, .34), 'Shiny', NAVY, .06)
    m.box((.14, 0, .06), (.34, .40, .52), 'Shiny', NAVY, .05)
    m.box((.14, 0, -.185), (.56, .48, .02), 'Steel', STEELC, .006)
    m.tube([(.14, 0, -.10), (.14, 0, -.21)], .014, 'Steel', STEELC, 8)
    m.lathe((2.40, 0, .62), [(0, 0), (.24, 0), (.27, .04), (.27, .08), (.20, .09), (.08, .09), (0, .10)], 'Steel', STEELC, 22, (1, 0, 0))
    m.lathe((2.0, 0, 1.21), [(0, 0), (.14, 0), (.14, .03), (.08, .04), (.08, .22), (.14, .23), (.14, .25), (0, .25)], 'Cloth', RED, 18)
    m.lathe((2.0, -.30, .42), [(0, 0), (.10, 0), (.10, .05), (0, .06)], 'Brass', GOLD, 16, (0, -1, 0))
    m.box((1.10, -.185, .14), (1.50, .02, .05), 'Brass', GOLD, .006)
    m.box((2.0, -.30, .92), (.48, .02, .05), 'Brass', GOLD, .006)
    m.ball((.14, -.21, .12), (.07, .03, .07), 'Brass', GOLD, 12)
    decal(m, 'front', (2.0, -.298, .66), .30, .30, 'star')
    m.build(False)


def boots():
    m = thing('Boots')
    for q in S:
        x = q * .23
        m.box((x, -.12, -.425), (.38, .64, .09), 'Rubber', RED, .035)
        m.box((x, -.12, -.375), (.39, .65, .02), 'Rubber', WHITE, .008)
        m.ball((x, -.24, -.26), (.19, .22, .16), 'Rubber', YEL, 18)
        m.lathe((x, .04, -.37), [(.19, 0), (.205, .18), (.21, .80), (.215, 1.56), (.225, 1.72), (.20, 1.78), (.165, 1.78), (.155, 1.48), (0, 1.48)], 'Rubber', YEL, 22)
        m.lathe((x, .04, 1.12), [(.152, 0), (.152, .30), (0, .30)], 'Plain', INKC, 18)
        ring(m, (x, .04, 1.38), .212, .026, 'Rubber', (.98, .82, .24), 'z', 22, 8)
        m.tube([(x, .24, 1.32), (x, .27, 1.42), (x, .22, 1.44)], .022, 'Cloth', RED, 6)
        decal(m, 'front', (x, -.175, .72), .18, .18, 'star')
    m.build(False)


def bamboo():
    m = thing('Bamboo')
    g1, g2, g3 = (.30, .64, .30), (.46, .78, .38), (.68, .88, .50)
    m.ball((.02, 0, -.36), (.40, .40, .11), 'Cloth', (.48, .32, .20), 20)
    m.lathe((0, 0, -.40), [(0, 0), (.40, 0), (.43, .24), (.41, .68), (.34, 1.12), (.22, 1.52), (.08, 1.76), (0, 1.84)], 'Cloth', shade(g3, g1, -.40 * C, 1.44 * C), 24)
    for z, r, tilt in ((-.16, .45, .14), (.28, .43, -.12), (.72, .36, .16)):
        for q in S:
            m.ball((q * .26, .02, z), (r * .44, r * .60, .28), 'Cloth', g2 if z < .5 else g1, 16, rot=(0, q * (.45 + tilt), 0))
    m.ball((.68, 0, -.12), (.42, .34, .30), 'Cloth', g2, 18, rot=(0, -.18, 0))
    m.ball((1.12, 0, -.04), (.32, .24, .22), 'Cloth', g1, 16, rot=(0, -.35, 0))
    m.lathe((1.30, 0, .06), [(.14, 0), (.06, .12), (0, .18)], 'Cloth', g3, 12, (.9, 0, .4))
    for q in S:
        m.ball((q * .13, -.39, .38), (.045, .025, .055), 'Shiny', INKC, 10)
        m.ball((q * .14, -.41, .40), (.015, .01, .018), 'Plain', WHITE, 8)
        m.ball((q * .21, -.36, .27), (.055, .025, .035), 'Cloth', PINK, 10)
    smile(m, (0, -.415, .28), .075, INKC, .014)
    m.build(False)


def kettlebell():
    m = thing('Kettlebell')
    m.lathe((0, 0, -.46), [(0, 0), (.28, 0), (.30, .03), (.28, .06)], 'Rubber', INKC, 24)
    m.ball((0, 0, -.08), (.43, .43, .36), 'Shiny', ORANGE, 28)
    m.tube([(-.28, 0, .14), (-.32, 0, .30), (-.18, 0, .42), (0, 0, .44), (.18, 0, .42), (.32, 0, .30), (.28, 0, .14)], .062, 'Rubber', (.20, .20, .22), 12)
    ring(m, (0, 0, .16), .28, .022, 'Shiny', (.82, .38, .08), 'z', 24, 6)
    m.lathe((0, -.41, -.08), [(0, 0), (.18, 0), (.18, .03), (0, .035)], 'Plain', WHITE, 18, (0, -1, 0))
    decal(m, 'front', (0, -.446, -.08), .22, .22, 'star')
    m.build(False)


def esky():
    m = thing('Esky')
    m.box((.5, 0, .30), (1.88, .88, 1.52), 'Shiny', SKYB, .08)
    m.box((.5, 0, 1.16), (1.92, .92, .26), 'Shiny', WHITE, .06)
    m.box((.5, 0, 1.02), (1.90, .90, .04), 'Rubber', NAVY, .01)
    for x in (.02, .98):
        m.box((x, -.46, .98), (.18, .05, .22), 'Rubber', WHITE, .015)
        m.box((x, -.47, .90), (.12, .03, .08), 'Rubber', NAVY, .008)
    for q in S:
        m.box((.5 + q * .95, 0, .62), (.04, .34, .18), 'Shiny', WHITE, .015)
    m.tube([(-.05, 0, 1.28), (-.05, 0, 1.43), (1.05, 0, 1.43), (1.05, 0, 1.28)], .042, 'Rubber', WHITE, 10)
    m.lathe((1.44, -.26, -.26), [(0, 0), (.07, 0), (.07, .04), (0, .04)], 'Rubber', WHITE, 12, (1, 0, 0))
    decal(m, 'front', (.5, -.446, .34), .76, .38, 'logo')
    decal(m, 'top', (.5, 0, 1.294), .48, .24, 'care')
    m.build(False)


def icepops():
    m = thing('IcePops')
    ice = (.72, .90, .98)
    m.box((0, .50, -.08), (.92, 1.88, .76), 'Shiny', ice, .06)
    m.box((0, .50, .26), (.94, 1.90, .10), 'Shiny', WHITE, .025)
    for y in (-.10, .50, 1.10):
        for q in S:
            m.ball((q * .462, y, -.08), (.012, .06, .06), 'Plain', WHITE, 8)
    for x, y, col in ((-.20, .06, PINK), (.18, .50, MINT), (-.14, .98, ORANGE)):
        m.box((x, y, .38), (.24, .36, .14), 'Shiny', col, .05)
        m.box((x, y - .24, .36), (.06, .14, .03), 'Wood', WOODL, .008)
    decal(m, 'front', (0, -.446, -.08), .38, .38, 'swirl')
    decal(m, 'left', (-.466, .50, -.08), .34, .34, 'star')
    decal(m, 'right', (.466, .50, -.08), .34, .34, 'star')
    m.build(False)


def crate_a():
    m = thing('CrateA')
    pk = (.95, .64, .70)
    m.box((.5, .5, 0), (1.90, 1.90, .92), 'Kraft', pk, .05)
    m.box((.5, .5, .455), (1.92, .26, .025), 'Paper', (.98, .82, .86), .006)
    m.box((.5, -.452, .22), (.26, .02, .44), 'Paper', (.98, .82, .86), .006)
    m.box((.5, 1.452, .22), (.26, .02, .44), 'Paper', (.98, .82, .86), .006)
    # white number 1 badge on top
    m.box((.5, .5, .47), (.68, .76, .02), 'Paper', WHITE, .01)
    m.box((.52, .50, .484), (.12, .52, .014), 'Plain', RED, .004)
    m.box((.42, .68, .484), (.18, .10, .014), 'Plain', RED, .004, (0, 0, .45))
    m.box((.52, .24, .484), (.30, .10, .014), 'Plain', RED, .004)
    # white number 1 badge on front
    m.box((.5, -.462, -.02), (.56, .02, .60), 'Paper', WHITE, .01)
    m.box((.52, -.474, -.02), (.10, .014, .40), 'Plain', RED, .004)
    m.box((.44, -.474, .12), (.14, .014, .08), 'Plain', RED, .004, (0, -.45, 0))
    m.box((.52, -.474, -.20), (.24, .014, .08), 'Plain', RED, .004)
    decal(m, 'top', (1.10, .02, .468), .36, .36, 'star')
    decal(m, 'front', (1.12, -.458, .16), .30, .30, 'st_mcu')
    decal(m, 'left', (-.458, .5, 0), .44, .44, 'fragile')
    m.build(False)


def crate_c():
    m = thing('CrateC')
    gn = (.34, .64, .38)
    m.box((.5, .5, .5), (1.90, 1.90, 1.90), 'Kraft', gn, .06)
    for x in (.02, .98):
        m.box((x, .5, 1.455), (.14, 1.93, .03), 'Cloth', YEL, .008)
        m.box((x, -.458, .5), (.14, .03, 1.92), 'Cloth', YEL, .008)
        m.box((x, 1.458, .5), (.14, .03, 1.92), 'Cloth', YEL, .008)
    for s_, p in (('front', (.5, -.464, .84)), ('top', (.5, .5, 1.464))): decal(m, s_, p, .74, .74, 'lay3')
    decal(m, 'front', (.5, -.460, .14), .52, .52, 'st_bear')
    decal(m, 'right', (1.460, .5, .52), .88, .44, 'care')
    decal(m, 'left', (-.460, .5, .52), .88, .44, 'care')
    m.build(False)


def umbrella():
    m = thing('Umbrella')
    # main red folded umbrella
    m.lathe((-.08, 0, -.46), [(0, 0), (.02, 0), (.04, .18), (.05, .24)], 'Steel', STEELC, 12)
    m.lathe((-.08, 0, -.24), [(.05, 0), (.18, .36), (.22, 1.15), (.16, 1.66), (.08, 1.84)], 'Cloth', RED, 18)
    m.lathe((-.08, 0, .62), [(.22, 0), (.23, .02), (.23, .10), (.22, .12)], 'Cloth', CREAMC, 18)
    m.ball((-.08, -.235, .68), (.035, .02, .035), 'Brass', GOLD, 10)
    m.tube([(-.08, 0, 1.60), (-.08, 0, 2.26), (-.02, 0, 2.40), (.12, 0, 2.42), (.22, 0, 2.30), (.20, 0, 2.16)], .042, 'Wood', WOODD, 10)
    # second smaller navy umbrella tied alongside
    m.lathe((.20, .06, -.32), [(0, 0), (.018, 0), (.035, .14)], 'Steel', STEELC, 10)
    m.lathe((.20, .06, -.18), [(.035, 0), (.13, .28), (.15, .92), (.11, 1.32), (.05, 1.48)], 'Cloth', NAVY, 16)
    m.tube([(.20, .06, 1.28), (.20, .06, 1.72), (.28, .06, 1.80), (.34, .06, 1.70)], .032, 'Wood', WOODL, 8)
    # binding strap holding both umbrellas together
    ring(m, (.04, .02, .42), .28, .026, 'Cloth', YEL, 'z', 24, 6)
    m.build(False)


def bunny():
    m = thing('Bunny'); cr = CREAMC; p1 = (.95, .74, .68); p2 = (.76, .84, .92)
    puff(m, (.52, 0, -.04), (.94, .42, .41), 'Cloth', cr, .52, 28)
    puff(m, (.0, 0, .62), (.42, .38, .44), 'Cloth', cr, .54, 24)
    puff(m, (.98, -.16, .08), (.30, .28, .26), 'Cloth', p1, .50, 16)
    puff(m, (.28, -.14, -.16), (.26, .28, .24), 'Cloth', p2, .50, 16)
    m.ball((1.35, 0, -.08), (.12, .16, .16), 'Fur', WHITE, 14)
    for q in S: m.ball((1.05 + q * .12, q * .26, -.36), (.16, .15, .10), 'Cloth', cr, 12)
    # one long ear, one short ear
    m.ball((-.14, .0, 1.24), (.12, .08, .22), 'Cloth', cr, 14, rot=(0, -.12, 0))
    m.ball((-.14, -.04, 1.22), (.07, .05, .16), 'Cloth', PINK, 10, rot=(0, -.12, 0))
    m.ball((.16, .0, 1.12), (.11, .08, .14), 'Cloth', cr, 14, rot=(0, .18, 0))
    m.ball((.16, -.04, 1.11), (.06, .05, .09), 'Cloth', PINK, 10, rot=(0, .18, 0))
    for q in S:
        m.ball((q * .14, -.35, .72), (.042, .03, .052), 'Shiny', INKC, 10)
        m.ball((q * .22, -.32, .60), (.055, .03, .04), 'Cloth', PINK, 10)
    m.ball((0, -.38, .64), (.04, .028, .03), 'Cloth', PINK, 10); smile(m, (0, -.385, .58), .07, r=.014)
    for x in (.68, 1.28): m.tube([(x, -.42, -.32), (x, -.42, .22)], .012, 'Cloth', INKC, 5)
    m.tube([(-.38, -.40, .28), (.42, -.40, .28)], .012, 'Cloth', INKC, 5)
    decal(m, 'front', (.56, -.425, -.04), .26, .26, 'star')
    m.build(False)


def socks():
    m = thing('Socks'); bl = SKYB; wh = WHITE
    for i in range(6):
        z = -.30 + i * .12; col = bl if i % 2 == 0 else wh
        m.ball((0, 0, z), (.43 - abs(z) * .28, .42 - abs(z) * .28, .13), 'Cloth', col, 22)
    m.tube([(.02, -.44, -.04), (.18, -.42, .12), (.12, -.30, .28), (-.10, -.16, .34)], [.07, .07, .065, .055], 'Cloth', bl, 10)
    m.tube([(-.10, -.16, .34), (-.24, -.06, .30)], [.055, .045], 'Cloth', wh, 10)
    ring(m, (0, 0, 0), .44, .03, 'Cloth', NAVY, 'x', 24, 6)
    m.box((0, -.435, .14), (.18, .03, .12), 'Paper', CREAMC, .008)
    decal(m, 'front', (0, -.454, .14), .15, .09, 'care')
    m.build(False)


def panda_pillow():
    m = thing('PandaPillow')
    puff(m, (.5, 0, 0), (.95, .44, .42), 'Cloth', WHITE, .50, 32)
    m.tube([(.5 + .955 * math.copysign(abs(math.cos(t)) ** .44, math.cos(t)), .448 * math.copysign(abs(math.sin(t)) ** .44, math.sin(t)), 0) for t in np.linspace(0, 2 * PI, 56)], .026, 'Cloth', INKC, 6, False)
    for q in S:
        m.ball((.5 + q * .68, -.02, .35), (.20, .14, .12), 'Cloth', INKC, 16)
        m.ball((.5 + q * .34, -.415, .06), (.22, .06, .18), 'Cloth', INKC, 16, rot=(0, q * .25, 0))
        m.ball((.5 + q * .34, -.458, .08), (.065, .025, .075), 'Shiny', WHITE, 12)
        m.ball((.5 + q * .34, -.470, .085), (.035, .016, .042), 'Shiny', INKC, 10)
        m.ball((.5 + q * .56, -.41, -.10), (.09, .03, .06), 'Cloth', PINK, 10)
    m.ball((.5, -.45, -.05), (.085, .045, .06), 'Shiny', INKC, 14)
    smile(m, (.5, -.455, -.14), .10, INKC, .018)
    decal(m, 'back', (.5, .445, 0), .42, .42, 'star')
    m.build(False)


def swim_ring():
    m = thing('SwimRing'); X, Y = .5, .5; R = .66; r = .29; seg = 32
    for i in range(seg):
        a0, a1 = 2 * PI * i / seg, 2 * PI * (i + 1) / seg
        pts = [(X + R * math.cos(a), Y + R * math.sin(a), 0) for a in np.linspace(a0, a1, 3)]
        m.tube(pts, r, 'Shiny', PINK if i % 2 == 0 else WHITE, 18, False)
    ring(m, (X, Y, 0), R + r - .01, .022, 'Shiny', (.92, .42, .48), 'z', 36, 6)
    ring(m, (X, Y, 0), R - r + .01, .018, 'Shiny', (.92, .42, .48), 'z', 36, 6)
    m.lathe((X + R * .72, Y + R * .72, r - .02), [(0, 0), (.065, 0), (.065, .04), (.045, .08), (0, .08)], 'Rubber', WHITE, 12)
    decal(m, 'top', (X, Y - R, r + .006), .30, .30, 'star')
    decal(m, 'top', (X, Y + R, r + .006), .26, .26, 'star', 18)
    m.build(False)


def paddle():
    m = thing('Paddle')
    # orange painted dragon boat blade at bottom
    blade = [(-.06, .76), (.06, .76), (.34, .46), (.40, -.12), (.32, -.42), (0, -.46), (-.32, -.42), (-.40, -.12), (-.34, .46)]
    m.slab(blade, -.05, .05, 'Wood', ORANGE, bev=.02)
    m.box((0, -.052, .12), (.08, .02, .96), 'Wood', WOODL, .008)
    m.box((0, .052, .12), (.08, .02, .96), 'Wood', WOODL, .008)
    for z in (-.22, .38): m.box((0, 0, z), (.76, .12, .05), 'Plain', YEL, .01)
    decal(m, 'front', (0, -.062, .08), .34, .34, 'star')
    decal(m, 'back', (0, .062, .08), .34, .34, 'swirl')
    # wooden shaft
    m.tube([(0, 0, .62), (0, 0, 1.90), (0, 0, 3.22)], .068, 'Wood', WOODL, 14)
    for z in (.82, 2.98): ring(m, (0, 0, z), .074, .018, 'Wood', WOODD, 'z', 16, 6)
    # T-grip at top
    m.tube([(-.26, 0, 3.34), (.26, 0, 3.34)], .072, 'Wood', WOODD, 14)
    m.ball((0, 0, 3.26), (.09, .09, .08), 'Wood', WOODD, 12)
    m.build(False)


def bento():
    m = thing('Bento'); cols = (RED, INKC, RED)
    for i, c in enumerate(cols):
        z = -.25 + i * .42
        m.box((0, 0, z), (.78, .72, .38), 'Shiny', c, .035)
        m.box((0, 0, z + .17), (.80, .74, .04), 'Brass', GOLD, .008)
    # furoshiki cloth bands
    m.box((0, 0, .20), (.84, .16, 1.32), 'Cloth', (.96, .88, .76), .02)
    m.box((0, 0, .20), (.16, .78, 1.32), 'Cloth', (.96, .88, .76), .02)
    m.box((0, 0, .86), (.84, .78, .05), 'Cloth', (.96, .88, .76), .015)
    # knot on top
    m.ball((0, 0, .95), (.12, .12, .10), 'Cloth', (.96, .88, .76), 14)
    for q in S: m.ball((q * .20, 0, 1.04), (.17, .09, .11), 'Cloth', (.96, .88, .76), 14, rot=(0, q * -.45, 0))
    decal(m, 'front', (0, -.402, -.25), .32, .22, 'logo')
    decal(m, 'front', (0, -.402, .59), .28, .22, 'star')
    m.build(False)


def swatches():
    m = thing('Swatches')
    tubes = ((0, 0, .20, 2.92, PINK), (-.24, -.16, .13, 2.66, (.98, .72, .76)), (.24, -.12, .14, 2.74, (.94, .48, .58)), (-.14, .22, .14, 2.82, (.98, .66, .70)), (.20, .20, .13, 2.60, PINK))
    for x, y, r, h, c in tubes:
        m.lathe((x, y, -.47), [(0, 0), (r, 0), (r, h), (0, h)], 'Paper', c, 20)
        m.lathe((x, y, -.47 + h - .02), [(r + .01, 0), (r + .01, .06), (0, .06)], 'Paper', CREAMC, 18)
    # floral dots
    rnd = random.Random(11)
    for k in range(14):
        a = rnd.uniform(0, 6.28); z = rnd.uniform(-.1, 2.1)
        m.ball((.21 * math.cos(a), .21 * math.sin(a), z), (.038, .038, .038), 'Plain', rnd.choice((WHITE, YEL, MINT)), 8)
    for z in (.22, 1.56):
        ring(m, (0, 0, z), .41, .035, 'Cloth', YEL, 'z', 24, 6)
    m.box((0, -.42, .90), (.36, .04, .36), 'Paper', WHITE, .01)
    decal(m, 'front', (0, -.446, .90), .30, .30, 'lay1')
    m.build(False)


def rug():
    m = thing('Rug'); g = GREEN; cr = CREAMC
    m.lathe((0, 0, -.47), [(.40, 0), (.455, .04), (.455, 3.88), (.40, 3.92)], 'Cloth', shade((.20, .48, .24), (.34, .68, .38), -.47 * C, 3.4 * C), 30)
    for z in (-.465, 3.445):
        m.lathe((0, 0, z), [(0, 0), (.43, 0)] if z > 0 else [(.43, 0), (0, 0)], 'Cloth', (.20, .42, .22), 28)
        m.tube([((.03 + .38 * t) * math.cos(t * 20), (.03 + .38 * t) * math.sin(t * 20), z) for t in np.linspace(0, 1, 68)], .025, 'Cloth', cr, 6)
    for z in (.42, 2.38):
        m.lathe((0, 0, z), [(.46, 0), (.474, .02), (.474, .16), (.46, .18)], 'Cloth', cr, 28)
        m.box((0, -.466, z + .09), (.18, .035, .14), 'Shiny', WOODD, .012)
    m.box((0, -.466, 1.48), (.36, .035, .36), 'Paper', WHITE, .01)
    decal(m, 'front', (0, -.488, 1.48), .30, .30, 'lay3')
    m.build(False)


def clock():
    m = thing('Clock'); c = RED
    m.lathe((0, -.04, -.04), [(0, 0), (.36, 0), (.38, .04), (.38, .24), (.34, .28), (0, .28)], 'Shiny', c, 28, (0, 1, 0))
    ring(m, (0, -.20, -.04), .34, .028, 'Brass', GOLD, 'y', 28, 8)
    m.lathe((0, -.21, -.04), [(0, 0), (.32, 0)], 'Plain', CREAMC, 26, (0, -1, 0))
    # hands and ticks
    for k in range(12):
        a = k * PI / 6; m.box((.25 * math.sin(a), -.218, -.04 + .25 * math.cos(a)), (.018, .01, .045), 'Plain', INKC, .002, (0, a, 0))
    m.box((-.06, -.226, .02), (.028, .014, .16), 'Plain', INKC, .004, (0, .85, 0))
    m.box((.08, -.228, .06), (.022, .014, .22), 'Plain', INKC, .004, (0, -.65, 0))
    m.ball((0, -.232, -.04), (.032, .02, .032), 'Brass', GOLD, 10)
    # twin bells, hammer, handle, feet
    for q in S:
        m.ball((q * .26, .0, .31), (.14, .11, .11), 'Brass', GOLD, 16, rot=(0, q * .4, 0))
        m.tube([(q * .18, .0, -.32), (q * .24, .0, -.44)], .028, 'Brass', GOLD, 8)
        m.ball((q * .24, .0, -.44), (.045, .045, .035), 'Rubber', INKC, 10)
    m.tube([(-.14, .0, .38), (-.10, .0, .44), (.10, .0, .44), (.14, .0, .38)], .022, 'Steel', STEELC, 8)
    m.lathe((0, 0, .28), [(0, 0), (.03, 0), (.03, .10), (0, .10)], 'Brass', GOLD, 10)
    m.build(False)


def fabric():
    m = thing('Fabric'); b = (.16, .42, .72); hi = (.30, .58, .86)
    m.lathe((0, 0, -.47), [(.15, 0), (.18, 0), (.18, 2.94), (.15, 2.94), (.15, 0)], 'Kraft', KR, 24)
    m.lathe((0, 0, -.43), [(.18, 0), (.42, 0), (.435, .06), (.435, 2.80), (.42, 2.86), (.18, 2.86)], 'Cloth', shade(b, hi, -.43 * C, 2.4 * C), 30)
    for k in range(3): ring(m, (0, 0, .05 + k * 1.05), .436, .016, 'Cloth', NAVY, 'z', 28, 6)
    for k in range(28):
        a = k * 2.4; z = -.25 + (k % 14) * .20
        m.ball((.438 * math.cos(a), .438 * math.sin(a), z), (.038, .038, .038), 'Cloth', WHITE, 8)
    m.grid((-.40, -.44, -.35), (.80, 0, 0), (0, 0, 2.60), 10, 4, 'Cloth', hi, (1, 1), fn=lambda p, u, v: Vector((p[0], -.445 - .025 * math.sin(v * PI), p[2])))
    m.build(False)


def steamer():
    m = thing('Steamer'); cx, cy = .5, .5; l = WOODL; d = WOODD
    m.lathe((cx, cy, -.47), [(0, 0), (.88, 0), (.92, .04), (.92, .34), (.89, .36), (.89, .06), (0, .06)], 'Wood', l, 36)
    m.lathe((cx, cy, -.12), [(.89, 0), (.93, .02), (.93, .36), (.88, .38), (.88, .04), (0, .04)], 'Wood', shade(l, (.94, .74, .50), -.12 * C, .26 * C), 36)
    for z in (-.40, -.20, -.04, .16): ring(m, (cx, cy, z), .925, .024, 'Wood', d, 'z', 36, 8)
    m.lathe((cx, cy, .25), [(0, .14), (.50, .12), (.82, .06), (.93, .02), (.93, -.02), (.88, -.02)], 'Wood', (.92, .72, .48), 36)
    for r in (.22, .42, .62, .80): ring(m, (cx, cy, .39 - r * .14), r, .016, 'Wood', d, 'z', 32, 6)
    m.tube([(cx - .16, cy, .39), (cx - .12, cy, .46), (cx + .12, cy, .46), (cx + .16, cy, .39)], .036, 'Wood', d, 8)
    m.build(False)


def tea_tray():
    m = thing('TeaTray'); cx = .5
    m.box((cx, 0, -.38), (1.90, .90, .14), 'Wood', WOODD, .035)
    for q in S: m.box((cx, q * .41, -.29), (1.90, .08, .10), 'Wood', (.42, .24, .13), .02); m.box((cx + q * .91, 0, -.29), (.08, .90, .10), 'Wood', (.42, .24, .13), .02)
    m.box((cx, 0, -.305), (1.72, .72, .016), 'Wood', (.68, .44, .24), .006)
    m.lathe((-.02, 0, -.30), [(0, 0), (.26, 0), (.34, .10), (.36, .26), (.30, .44), (.22, .48), (0, .48)], 'Shiny', TEAL, 26)
    m.lathe((-.02, 0, .18), [(.22, 0), (.20, .05), (.10, .09), (0, .10)], 'Shiny', TEAL, 22); m.ball((-.02, 0, .31), (.06, .06, .06), 'Brass', GOLD, 12)
    m.tube([(.28, 0, .02), (.42, 0, .06), (.48, 0, .20), (.40, 0, .24)], [.06, .048, .036, .03], 'Shiny', TEAL, 10)
    m.tube([(-.32, 0, .12), (-.44, 0, .10), (-.44, 0, -.08), (-.30, 0, -.12)], .04, 'Shiny', TEAL, 8)
    for x, y in ((.72, -.16), (1.06, .14), (1.18, -.18)):
        m.lathe((x, y, -.30), [(0, 0), (.11, 0), (.14, .10), (.13, .22), (.11, .22), (.09, .05), (0, .05)], 'Shiny', CREAMC, 18)
        m.lathe((x, y, -.11), [(0, 0), (.115, 0)], 'Shiny', (.48, .32, .16), 16)
    m.build(False)


def fins():
    m = thing('Fins')
    for q in S:
        y = q * .20
        m.slab([(-.30, -.45), (.30, -.45), (.38, .65), (.44, 1.95), (.36, 2.40), (0, 2.46), (-.36, 2.40), (-.44, 1.95), (-.38, .65)], y - .04, y + .04, 'Rubber', TEAL, bev=.02)
        m.ball((0, y - .02, .05), (.28, .20, .52), 'Rubber', MINT, 20, fn=lambda p: (p[0], p[1] * .85, p[2]))
        m.lathe((0, y - .02, -.45), [(0, 0), (.24, 0), (.22, .14), (0, .14)], 'Rubber', INKC, 16)
        for rx in (-.26, 0, .26): m.tube([(rx, y - .05, .45), (rx * 1.15, y - .05, 2.28)], [.035, .02], 'Rubber', MINT, 6)
        m.tube([(-.26, y + .16, -.10), (0, y + .21, -.12), (.26, y + .16, -.10)], .036, 'Rubber', INKC, 8)
    m.build(False)


def oden():
    m = thing('Oden'); cx, cy = .5, .5
    m.lathe((cx, cy, -.47), [(0, 0), (.78, 0), (.84, .06), (.86, .52), (.90, .56), (.84, .60), (.80, .54), (.80, .08), (0, .08)], 'Shiny', shade((.72, .12, .09), RED, -.47 * C, .12 * C), 36)
    for q in S: m.tube([(cx + q * .85, cy - .16, -.02), (cx + q * .94, cy - .10, .08), (cx + q * .94, cy + .10, .08), (cx + q * .85, cy + .16, -.02)], .042, 'Rubber', INKC, 8)
    m.lathe((cx, cy, .04), [(0, 0), (.80, 0)], 'Shiny', (.82, .64, .36), 32)
    m.lathe((cx - .22, cy - .18, .01), [(0, 0), (.18, 0), (.18, .12), (0, .12)], 'Plain', CREAMC, 18)
    m.ball((cx + .22, cy - .12, .05), (.16, .12, .10), 'Plain', WHITE, 16); m.ball((cx + .22, cy - .12, .11), (.08, .07, .05), 'Plain', YEL, 12)
    m.box((cx - .05, cy + .24, .06), (.34, .20, .10), 'Plain', PINK, .03); m.box((cx - .05, cy + .24, .11), (.30, .16, .02), 'Plain', WHITE, .01)
    for k, (x, y, a) in enumerate(((-.32, -.28, .2), (.30, -.26, -.3), (.08, .30, .1))):
        m.tube([(cx + x, cy + y, .0), (cx + x + .10 * math.sin(a), cy + y, .38)], .014, 'Wood', WOODL, 6)
        m.ball((cx + x + .04 * math.sin(a), cy + y, .18), (.07, .07, .06), 'Plain', (CORAL, YEL, KR)[k], 10)
    m.lathe((cx + .52, cy + .46, .16), [(0, 0), (.42, 0), (.45, .04), (.42, .08), (0, .10)], 'Shiny', RED, 28, (.55, .35, .75))
    m.build(False)


def baguette():
    m = thing('Baguette')
    m.box((0, 0, .28), (.82, .58, 1.48), 'Paper', KR, .04)
    m.box((0, -.295, .30), (.78, .02, 1.42), 'Paper', (.86, .64, .40), .008)
    for q in S: m.box((q * .38, 0, .98), (.06, .56, .12), 'Paper', (.86, .64, .40), .02, (0, q * .25, 0))
    for q, dx, lean in ((-1, -.18, -.06), (1, .16, .07)):
        m.tube([(dx, q * .04, -.10), (dx + lean, q * .05, 1.10), (dx + lean * 2, q * .04, 2.34)], [.17, .19, .14], 'Plain', (.84, .58, .28), 16)
        for k in range(5):
            z = .95 + k * .26; m.box((dx + lean * 1.3, q * .04 - .16, z), (.16, .04, .06), 'Plain', CREAMC, .015, (0, .35, 0))
    decal(m, 'front', (0, -.308, .20), .48, .24, 'logo')
    m.build(False)


def crate_b():
    m = thing('CrateB'); cx, cz = .5, .5
    m.box((cx, 0, cz), (1.90, .90, 1.90), 'Kraft', shade(ORANGE, YEL, -.45 * C, 1.45 * C), .05)
    m.box((cx, 0, 1.455), (1.92, .26, .03), 'Paper', CREAMC, .008)
    for q in S: m.box((cx + q * .95, 0, 1.24), (.03, .26, .42), 'Paper', CREAMC, .008)
    m.box((cx - .56, -.458, 1.06), (.44, .03, .44), 'Paper', WHITE, .02); decal(m, 'front', (cx - .56, -.476, 1.06), .38, .38, 'lay2')
    decal(m, 'front', (cx + .24, -.460, .42), .86, .86, 'goose')
    decal(m, 'back', (cx, .460, .50), .92, .92, 'goose')
    m.build(False)


def lamp_box():
    m = thing('LampBox'); cy = .5
    m.box((0, cy, 0), (.90, 1.90, .90), 'Kraft', shade((.20, .48, .24), GREEN, -.45 * C, .45 * C), .045)
    m.box((0, cy, .455), (.26, 1.92, .03), 'Paper', CREAMC, .008)
    m.box((0, -.455, .28), (.26, .03, .34), 'Paper', CREAMC, .008)
    m.box((.22, -.458, .22), (.32, .03, .32), 'Paper', WHITE, .015); decal(m, 'front', (.22, -.476, .22), .26, .26, 'lay3')
    m.box((-.16, -.458, -.10), (.24, .03, .06), 'Plain', YEL, .01)
    m.box((-.16, -.458, .02), (.05, .03, .22), 'Steel', STEELC, .01)
    m.lathe((-.16, -.458, .12), [(.18, 0), (.09, .18), (0, .18)], 'Shiny', YEL, 16, (0, 0, 1))
    decal(m, 'left', (-.460, cy, 0), .52, .52, 'fragile'); decal(m, 'right', (.460, cy, 0), .52, .52, 'fragile')
    m.build(False)


def toolbox():
    m = thing('Toolbox'); cx = .5
    m.box((cx, 0, -.12), (1.88, .88, .68), 'Shiny', RED, .05)
    m.box((cx, 0, .26), (1.92, .92, .16), 'Shiny', (.92, .22, .16), .04)
    for q in S:
        m.box((cx + q * .56, -.45, .18), (.18, .06, .16), 'Steel', STEELC, .015)
        m.box((cx + q * .56, -.46, .24), (.12, .04, .06), 'Brass', GOLD, .01)
        m.box((cx + q * .95, 0, -.12), (.03, .36, .12), 'Steel', STEELC, .01)
    m.tube([(cx - .38, 0, .33), (cx - .38, 0, .45), (cx + .38, 0, .45), (cx + .38, 0, .33)], .042, 'Rubber', INKC, 8)
    m.tube([(cx + .18, -.22, .36), (cx + .72, -.22, .36)], .036, 'Steel', STEELC, 8)
    for x in (cx + .16, cx + .74): m.lathe((x, -.22, .34), [(0, 0), (.11, 0), (.11, .04), (0, .04)], 'Steel', STEELC, 12)
    decal(m, 'front', (cx, -.452, -.16), .56, .28, 'logo')
    m.build(False)


ALL = [puffy, buttons, rolling_pin, clay_pot, water_jug, kettle, picnic_mat, guitar_case, slippers, puffy_flat, yarn, chili, dumbbell, trophy, melon, backpack, fan_box, shoe_box, sewing, boots, bamboo, kettlebell, esky, icepops, crate_a, crate_c, umbrella, bunny, socks, panda_pillow, swim_ring, paddle, bento, swatches, rug, clock, fabric, steamer, tea_tray, fins, oden, baguette, crate_b, lamp_box, toolbox]

if __name__ == '__main__':
    for f in ALL: f()
    finish('MoreThings')
