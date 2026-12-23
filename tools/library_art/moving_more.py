# Level 13, second half of the belongings: the fluffy quilt, the numbered cargo and the presents for the new flat (MoreThings.fbx).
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

def puffy_flat(): puffy(True)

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

def crate_b():
    m = thing('CrateB'); cx, cz = .5, .5
    m.box((cx, 0, cz), (1.90, .90, 1.90), 'Kraft', shade(ORANGE, YEL, -.45 * C, 1.45 * C), .05)
    m.box((cx, 0, 1.455), (1.92, .26, .03), 'Paper', CREAMC, .008)
    for q in S: m.box((cx + q * .95, 0, 1.24), (.03, .26, .42), 'Paper', CREAMC, .008)
    m.box((cx - .56, -.458, 1.06), (.44, .03, .44), 'Paper', WHITE, .02); decal(m, 'front', (cx - .56, -.476, 1.06), .38, .38, 'lay2')
    decal(m, 'front', (cx + .24, -.460, .42), .86, .86, 'goose')
    decal(m, 'back', (cx, .460, .50), .92, .92, 'goose')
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


ALL = [puffy, guitar_case, puffy_flat, melon, bamboo, crate_a, crate_c, swatches, tea_tray, crate_b, toolbox]

if __name__ == '__main__':
    for f in ALL: f()
    finish('MoreThings')
