# The cast of level 08: three robots, batteries, the recycler, the fog core and the magnet gun.
# blender -b -P lab_bots.py      writes LabBots.fbx into the current folder
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lab import *
BLU = (.05, .17, .72); GL = (.96, .58, .10); SLEEVE = (.05, .26, .50)


# every actor faces +y and stands on its own origin
def socket(m, p, axis, r=.21):
    """copper ring the battery plugs into"""
    m.lathe(p, [(0, -.05), (r * 1.25, -.05), (r * 1.30, 0), (r * 1.20, .05), (r, .06), (r * .92, .02), (0, .015)], 'Brass', COPPER, 22, axis=axis); m.lathe(p, [(0, .02), (r * .5, .022)], 'Plain', DARK, 16, axis=axis)


def screen(m, c, rx, rz, bezel, d=.05):
    """dark glass with a soft frame, facing +y"""
    m.tube([(c[0] + rx * math.copysign(abs(math.cos(t)) ** .55, math.cos(t)), c[1] - .01, c[2] + rz * math.copysign(abs(math.sin(t)) ** .55, math.sin(t))) for t in np.linspace(0, 2 * PI, 48)], .032, 'Tin', bezel, 8, False)
    m.ball((c[0], c[1] - .03, c[2]), (rx, d, rz), 'Shiny', (.035, .04, .075), 26, fn=sq(.45, .45))


def push():
    b = Mesh('Push_Body', (0, 0, .42))
    b.ball((0, 0, .74), (.40, .34, .36), 'Tin', fade(AQUA, .4, 1.0), 36, fn=sq(.62)); b.tube(loop(.395, .60, 34, .335), .035, 'Tin', WHITE, 8, False); b.lathe((0, 0, 1.06), [(.20, 0), (.15, .04), (.15, .12), (.18, .15), (0, .15)], 'Rubber', RUB, 16)
    b.ball((0, .255, .80), (.23, .12, .18), 'Tin', SHELL, 22, fn=sq(.5)); b.lathe((-.09, .37, .84), [(.065, -.02), (.065, .02), (.05, .025)], 'Steel', STEEL, 16, axis=(0, 1, 0)); b.lathe((-.09, .37, .84), [(0, .015), (.055, .015)], 'Plain', WHITE, 14, axis=(0, 1, 0)); b.box((-.085, .388, .855), (.012, .006, .05), 'Plain', RED, .001, rot=(0, .5, 0))
    for k in range(3): b.ball((.04 + k * .055, .37, .85), .022, 'Glow', [(.1, .8, .6), (1, .6, .15), (.9, .2, .1)][k], 8)
    for k in range(2): b.box((.09, .375, .75 + k * .03), (.15, .012, .012), 'Plain', DARK, .002)
    socket(b, (0, -.335, .78), (0, -1, .28)); b.build(False)
    t = Mesh('Push_Tracks', (0, 0, 0)); t.box((0, 0, .34), (.56, .50, .18), 'Tin', (.30, .34, .44), .06)
    for q in S:
        x = q * .35; o = [(x, .28 * math.cos(a) + .12 * max(-1, min(1, 5 * math.cos(a))), .17 + .155 * math.sin(a)) for a in np.linspace(0, 2 * PI, 37)]; n = len(o)
        v = [(p[0] + s, p[1], p[2]) for s in (-.10, .10) for p in o]; t.add(v, [[i, i + 1, n + i + 1, n + i] for i in range(n - 1)] + [list(range(n - 1)), list(range(2 * n - 2, n - 1, -1))], [[(i * .1, 0), (i * .1 + .1, 0), (i * .1 + .1, .3), (i * .1, .3)] for i in range(n - 1)] + [[(0, 0)] * (n - 1)] * 2, 'Rubber', RUB)
        for k in range(0, n - 1, 2): p = o[k]; d = Vector((0, o[k + 1][1] - o[k - 1 if k else n - 2][1], o[k + 1][2] - o[k - 1 if k else n - 2][2])); t.box(p, (.215, .05, .035), 'Rubber', (.17, .17, .24), .01, rot=(math.atan2(d[2], d[1]), 0, 0))
        for yy in (-.25, 0, .25): t.lathe((x + q * .10, yy, .17), [(0, .02), (.05, .02), (.10, .01), (.105, 0)], 'Tin', ORANGE, 14, axis=(q, 0, 0))
        t.box((x, .02, .36), (.24, .84, .05), 'Tin', SHELL, .03)
    t.build(False)
    h = Mesh('Push_Head', (0, 0, 1.20)); z = 1.47
    h.ball((0, 0, z), (.40, .31, .31), 'Tin', SHELL, 36, fn=sq(.38)); h.ball((0, -.30, z), (.25, .10, .20), 'Tin', tuple(c * .85 for c in SHELL), 20, fn=sq(.5)); screen(h, (0, .30, z), .30, .215, ORANGE)
    for q in S: h.lathe((q * .39, 0, z), [(0, 0), (.13, 0), (.14, .04), (.11, .09), (0, .10)], 'Tin', ORANGE, 18, axis=(q, 0, 0)); h.tube([(q * .10, -.05, z + .29), (q * .16, -.05, z + .46), (q * .26, -.07, z + .60)], .014, 'Steel', STEEL, 6); h.ball((q * .26, -.07, z + .62), .045, 'Shiny', RED, 12)
    h.build(False)
    for q in S:
        a = Mesh('Push_Arm' + 'LR'[q > 0], (q * .40, 0, .86)); a.ball((q * .42, 0, .86), .10, 'Tin', ORANGE, 14); a.tube([(q * .43, .02, .84), (q * .52, .14, .74), (q * .44, .34, .72)], .055, 'Rubber', RUB, 10); a.lathe((q * .44, .34, .72), [(0, -.02), (.07, 0), (.08, .06), (.05, .09), (0, .09)], 'Steel', STEEL, 12, axis=(-q * .4, 1, 0))
        for e in S: a.tube([(q * .41, .42, .72 + e * .03), (q * .40, .48, .72 + e * .09), (q * .36, .56, .72 + e * .05)], [.03, .032, .018], 'Tin', RED, 8)
        a.build(False)
    r = Mesh('Push_Tray', (0, .40, .62)); r.box((0, .62, .62), (.66, .40, .05), 'Tin', ORANGE, .02); [r.box((q * .32, .62, .67), (.03, .40, .10), 'Tin', ORANGE, .01) for q in S]; r.box((0, .81, .67), (.66, .03, .10), 'Tin', ORANGE, .01)
    r.box((-.12, .62, .76), (.32, .26, .22), 'Kraft', (.90, .64, .40), .01, rot=(0, 0, .15)); r.box((-.12, .62, .76), (.05, .27, .228), 'Plain', (.96, .80, .52), .002, rot=(0, 0, .15)); r.box((.17, .66, .73), (.20, .22, .16), 'Kraft', (.80, .52, .32), .01, rot=(0, 0, -.2)); r.box((-.09, .62, .93), (.22, .20, .12), 'Kraft', (.96, .72, .46), .01, rot=(0, 0, -.3)); r.build(False)


def spin():
    b = Mesh('Spin_Body', (0, 0, .14))
    b.lathe((0, 0, 0), [(0, .13), (.60, .13), (.67, .17), (.67, .27), (.62, .31), (.56, .36), (.47, .47), (.34, .56), (.18, .61), (0, .62)], 'Tin', fade(YEL, .1, .6, .7), 40); b.tube(loop(.675, .22, 48), .05, 'Rubber', WHITE, 10, False)
    for k in range(6): a = k * PI / 3 + PI / 6; b.tube([((r * math.cos(a)), r * math.sin(a), z) for r, z in ((.585, .35), (.49, .465), (.36, .563), (.20, .615))], .018, 'Tin', ORANGE, 6)
    for k in range(10): a = k * PI / 5; b.ball((.64 * math.cos(a), .64 * math.sin(a), .315), .022, 'Glow', [(1, .55, .12), (.1, .75, .6)][k % 2], 8)
    b.lathe((0, .04, .58), [(.16, 0), (.18, .05), (.13, .09), (0, .09)], 'Steel', STEEL, 18); socket(b, (0, -.36, .545), (0, -.62, .80), .20); b.build(False)
    h = Mesh('Spin_Head', (0, .04, .66)); [h.tube(loop(.085, .67 + k * .032, 18, y=.04), .016, 'Steel', STEEL, 6, False) for k in range(5)]
    h.ball((0, .04, 1.02), (.27, .25, .235), 'Tin', SHELL, 32, fn=sq(.72)); h.lathe((0, .04, 1.12), [(.262, 0), (.272, .02), (.25, .07), (.17, .13), (0, .155)], 'Tin', ORANGE, 28); screen(h, (0, .275, 1.00), .20, .125, ORANGE, .045)
    for q in S: h.ball((q * .27, .04, 1.02), (.05, .08, .08), 'Tin', ORANGE, 14)
    h.tube([(0, .04, 1.25), (0, .02, 1.52)], .012, 'Steel', STEEL, 6); h.slab([(0, 1.40), (0, 1.53), (-.17, 1.47)], .012, .028, 'Cloth', RED, bev=.004); h.build(False)
    s = Mesh('Spin_Brush', (0, 0, 0))
    for k in range(44):
        a = 2 * PI * k / 44; e = .09; s.tube([(.60 * math.cos(a), .60 * math.sin(a), .15), (.68 * math.cos(a + e * .5), .68 * math.sin(a + e * .5), .08), (.76 * math.cos(a + e), .76 * math.sin(a + e), .012)], [.030, .034, .016], 'Cloth', [RED, AQUA, WHITE, (.16, .30, .62)][k % 4], 6)
    s.build(False)


def ram():
    b = Mesh('Ram_Body', (0, 0, .46))
    b.ball((0, -.04, .74), (.50, .62, .34), 'Tin', fade(RED, .4, 1.05), 44, fn=sq(.42)); b.ball((0, .24, 1.0), (.36, .30, .13), 'Tin', tuple(c * .82 for c in RED), 26, fn=sq(.5)); b.box((0, -.02, .50), (.94, 1.16, .14), 'Tin', (.26, .28, .38), .05)
    for q in S:
        b.box((q * .505, -.02, .80), (.03, .84, .09), 'Tin', WHITE, .01); [b.box((q * .515, -.30 + k * .12, .66), (.03, .05, .13), 'Plain', DARK, .01) for k in range(4)]
        b.tube([(q * .30, -.42, 1.0), (q * .34, -.50, 1.16), (q * .36, -.60, 1.46)], [.07, .065, .085], 'Steel', STEEL, 12); b.lathe((q * .36, -.603, 1.47), [(0, 0), (.07, .004)], 'Plain', DARK, 12, axis=(0, -.3, 1)); b.ball((q * .46, .34, .98), (.12, .14, .11), 'Tin', WHITE, 14)
        b.tube([(q * .28, .50, .58), (q * .28, .78, .52)], .06, 'Steel', STEEL, 10); b.tube([(q * .28 + .085 * math.cos(t), .56 + t * .0105, .57 + .085 * math.sin(t) - t * .002) for t in np.linspace(0, 6 * PI, 48)], .016, 'Steel', YEL, 6)
    socket(b, (0, -.645, .80), (0, -1, .22)); b.build(False)
    h = Mesh('Ram_Head', (0, .22, 1.06)); z = 1.30; h.lathe((0, .22, 1.06), [(.20, 0), (.17, .05), (.17, .12)], 'Rubber', RUB, 16)
    h.ball((0, .24, z), (.40, .33, .245), 'Tin', fade(RED, 1.1, 1.5, .75), 36, fn=sq(.46)); h.ball((0, .24, z + .17), (.30, .30, .10), 'Tin', WHITE, 22, fn=sq(.6)); screen(h, (0, .55, z - .01), .315, .165, (.96, .80, .52)); h.box((0, .50, z + .21), (.62, .16, .07), 'Tin', tuple(c * .6 for c in RED), .03, rot=(-.25, 0, 0))
    for q in S: h.lathe((q * .37, .22, z + .06), [(0, 0), (.115, 0), (.12, .05), (.095, .08), (0, .08)], 'Steel', STEEL, 14, axis=(q, 0, .35)); h.tube([(q * .42, .22, z + .09), (q * .58, .24, z + .16), (q * .65, .34, z + .32), (q * .60, .46, z + .44)], [.095, .085, .060, .012], 'Plain', (.96, .88, .70), 12)
    h.build(False)
    p = Mesh('Ram_Plow', (0, .80, .42)); p.ball((0, .86, .40), (.66, .10, .26), 'Hazard', (1, 1, 1), 36, fn=sq(.40)); p.tube([(-.62, .95, .60), (0, 1.00, .61), (.62, .95, .60)], .052, 'Rubber', RUB, 10); p.tube([(-.62, .95, .22), (0, 1.00, .21), (.62, .95, .22)], .052, 'Rubber', RUB, 10)
    for q in S: p.ball((q * .52, .965, .41), .07, 'Glow', (1, .75, .35), 14); p.lathe((q * .52, .93, .41), [(.10, -.05), (.10, .03), (.075, .04)], 'Steel', STEEL, 16, axis=(0, 1, 0))
    p.build(False)
    for n, y, r in (('F', .40, .27), ('B', -.42, .34)):
        a = Mesh('Ram_Axle' + n, (0, y, r)); a.tube([(-.5, y, r), (.5, y, r)], .05, 'Steel', STEEL, 8)
        for q in S:
            x = q * .60; a.lathe((x - q * .11, y, r), [(0, 0), (r * .86, 0), (r, .05), (r, .17), (r * .86, .22), (r * .58, .21), (r * .54, .17)], 'Rubber', RUB, 26, axis=(q, 0, 0)); a.lathe((x + q * .04, y, r), [(r * .56, 0), (r * .50, .05), (r * .2, .06), (r * .16, .10), (0, .10)], 'Tin', YEL, 18, axis=(q, 0, 0))
            for k in range(12): t = k * PI / 6; a.box((x, y + r * math.cos(t), r + r * math.sin(t)), (.20, .07, .05), 'Rubber', (.17, .17, .24), .012, rot=(t + PI / 2, 0, 0))
            for k in range(5): t = k * 2 * PI / 5; a.ball((x + q * .10, y + r * .36 * math.cos(t), r + r * .36 * math.sin(t)), .022, 'Steel', STEEL, 8)
        a.build(False)


def crane():
    """hangs from the roof rail. The battery stands on its head, hidden in the trolley until it comes down to steal a crate"""
    t = Mesh('Crane_Trolley', (0, 0, 0)); t.box((0, 0, 0), (1.25, .62, .34), 'Tin', ORANGE, .07)  # its centre rides just under the rail
    for q in S: t.box((q * .40, 0, -.24), (.16, .70, .50), 'Tin', (.30, .34, .44), .04); [t.lathe((q * .40, p * .30, .22), [(0, 0), (.12, 0), (.12, .08), (0, .08)], 'Steel', STEEL, 14, axis=(0, p, 0)) for p in S]
    t.lathe((0, 0, -.10), [(.34, -.52), (.42, -.50), (.42, .04), (.34, .06)], 'Tin', YEL, 26); t.lathe((0, 0, -.10), [(.34, -.52), (.34, .06)], 'Plain', DARK, 26); t.build(False)
    r = Mesh('Crane_Rope', (0, 0, 0)); [r.tube([(q * .30, 0, 0), (q * .30, 0, 1)], .022, 'Steel', STEEL, 6) for q in S]; r.build(False)
    b = Mesh('Crane_Body', (0, 0, 0)); b.ball((0, 0, .22), (.46, .36, .32), 'Tin', fade(YEL, -.1, .5, .72), 34, fn=sq(.46)); b.box((0, 0, -.12), (.62, .50, .14), 'Tin', (.30, .34, .44), .04); screen(b, (0, .345, .24), .32, .20, ORANGE)
    for q in S: b.lathe((q * .44, 0, .24), [(0, 0), (.15, 0), (.16, .05), (.12, .10), (0, .11)], 'Tin', ORANGE, 18, axis=(q, 0, 0)); b.tube([(q * .30, 0, .44), (q * .30, 0, .66)], .035, 'Steel', STEEL, 8); b.lathe((q * .30, 0, .62), [(0, 0), (.055, .01), (.055, .07), (0, .08)], 'Steel', STEEL, 12); b.box((q * .33, .30, -.02), (.10, .10, .06), 'Glow', (1, .72, .25), .01)
    socket(b, (0, 0, .555), (0, 0, 1)); b.lathe((0, 0, -.18), [(.12, 0), (.16, -.04), (.16, -.20), (.10, -.24), (0, -.24)], 'Steel', STEEL, 18); b.build(False)
    for k in range(3):  # claw fingers hang from the hub; the game opens and closes them around their hinge
        a = PI / 2 + k * 2 * PI / 3; d = (math.cos(a), math.sin(a)); f = Mesh(f'Crane_Claw{k}', (d[0] * .14, d[1] * .14, -.36)); f.tube([(d[0] * .14, d[1] * .14, -.36), (d[0] * .42, d[1] * .42, -.44), (d[0] * .56, d[1] * .56, -.66), (d[0] * .44, d[1] * .44, -.90), (d[0] * .26, d[1] * .26, -.98)], [.06, .065, .06, .05, .02], 'Tin', RED, 10); f.lathe((d[0] * .14, d[1] * .14, -.36), [(0, -.07), (.07, -.05), (.07, .05), (0, .07)], 'Steel', STEEL, 12, axis=(-d[1], d[0], 0)); f.build(False)


def flip():
    """a drum that is red on one face and blue on the other, the battery stands between two horns of a big horseshoe"""
    b = Mesh('Flip_Base', (0, 0, 0)); b.lathe((0, 0, 0), [(0, .06), (.40, .06), (.50, .12), (.50, .22), (.40, .30), (.26, .34), (.20, .40), (0, .40)], 'Tin', (.30, .34, .44), 34); b.tube(loop(.50, .17, 40), .06, 'Rubber', RUB, 10, False); [b.ball((.36 * math.cos(a), .36 * math.sin(a), .07), .075, 'Steel', STEEL, 12) for a in (PI / 6, 5 * PI / 6, 3 * PI / 2)]; b.build(False)
    d = Mesh('Flip_Drum', (0, 0, 0)); n = 20
    for p, sgn in ((0, 1), (1, -1)):  # front half red with an N, back half blue with an S
        pr = [(0, .40), (.40, .40), (.47, .46), (.47, 1.00), (.40, 1.06), (0, 1.06)]; v = [(r * math.cos(PI * k / n) * sgn, r * math.sin(PI * k / n) * sgn, z) for r, z in pr for k in range(n + 1)]; w = n + 1
        d.add(v, [[j * w + k, j * w + k + 1, (j + 1) * w + k + 1, (j + 1) * w + k] for j in range(5) for k in range(n)], [[(.1 * k, .1 * j), (.1 * k + .1, .1 * j), (.1 * k + .1, .1 * j + .1), (.1 * k, .1 * j + .1)] for j in range(5) for k in range(n)], 'Shiny', [RED, BLU][p])
        c = Vector((0, .475 * sgn, .52)); f = .5 * p; W, H = .21, .0; q = []
        for k in range(9): a = PI / 2 + (k / 8 - .5) * 1.0; q.append((.482 * math.cos(a) * -sgn, .482 * math.sin(a) * sgn))
        for k in range(8): (x0, y0), (x1, y1) = q[k], q[k + 1]; d.add([(x0, y0, .47), (x0, y0, .93), (x1, y1, .93), (x1, y1, .47)], [[0, 3, 2, 1]], [[(f + .02 + .46 * k / 8, .02), (f + .02 + .46 * (k + 1) / 8, .02), (f + .02 + .46 * (k + 1) / 8, .98), (f + .02 + .46 * k / 8, .98)]], 'Magnet', (1, 1, 1))
    for q, c in ((1, RED), (-1, BLU)): d.tube([(q * .10, 0, 1.06), (q * .34, 0, 1.10), (q * .42, 0, 1.28), (q * .40, 0, 1.62)], [.10, .105, .10, .095], 'Shiny', c, 14); d.tube([(q * .40, 0, 1.60), (q * .39, 0, 1.76)], .098, 'Steel', (.90, .92, .96), 14)
    d.tube(loop(.475, 1.0, 40), .028, 'Steel', STEEL, 8, False); d.tube(loop(.475, .46, 40), .028, 'Steel', STEEL, 8, False); socket(d, (0, 0, 1.0), (0, 0, 1)); d.build(False)
    h = Mesh('Flip_Head', (0, 0, 0)); h.tube([(-.52, .06, .86), (-.56, .30, 1.0), (-.36, .52, 1.12), (0, .58, 1.14), (.36, .52, 1.12), (.56, .30, 1.0), (.52, .06, .86)], .05, 'Tin', SHELL, 10); h.ball((0, .62, 1.20), (.34, .14, .22), 'Tin', SHELL, 28, fn=sq(.42)); screen(h, (0, .74, 1.20), .25, .145, ORANGE, .04)
    for q in S: h.lathe((q * .53, .02, .86), [(0, -.04), (.11, -.04), (.12, .02), (.08, .07), (0, .08)], 'Tin', ORANGE, 16, axis=(q, 0, 0)); h.tube([(q * .16, .60, 1.40), (q * .24, .60, 1.56)], .014, 'Steel', STEEL, 6); h.ball((q * .24, .60, 1.58), .045, 'Shiny', [BLU, RED][q > 0], 12)
    h.build(False)


def cells():
    """batteries stand on their contact, which is the pivot. their face looks along -y"""
    for n, glass, cap, glow in (('CellBad', (.30, .07, .52), (.20, .18, .28), HOT), ('CellGood', (.98, .62, .12), (.86, .88, .92), (1, .80, .35))):
        bad = n == 'CellBad'; m = Mesh(n, (0, 0, 0)); m.lathe((0, 0, 0), [(0, 0), (.08, 0), (.08, .03), (.15, .04), (.165, .07), (.165, .13), (.15, .15)], 'Steel', cap, 22); m.lathe((0, 0, .15), [(.148, 0), (.155, .02), (.155, .28), (.148, .30)], 'Shiny' if bad else 'Brass', glass, 24)
        m.lathe((0, 0, .45), [(.15, 0), (.165, .02), (.165, .08), (.14, .11), (.07, .115), (.07, .16), (0, .165)], 'Steel', cap, 22); [m.tube(loop(.160, z, 24), .014, 'Glow', glow, 6, False) for z in (.185, .415)]
        if bad:
            for q in S: m.ball((q * .062, -.135, .325), (.046, .030, .058), 'Glow', (1, .92, .55), 12); m.ball((q * .054, -.160, .318), (.018, .012, .028), 'Plain', INK, 8); m.tube([(q * .015, -.168, .375), (q * .11, -.135, .405)], [.016, .012], 'Goo', VIO, 6)
            m.tube([(-.05, -.155, .235), (-.02, -.165, .22), (.02, -.165, .235), (.05, -.155, .22)], .010, 'Glow', (1, .92, .55), 6); m.ball((0, 0, .60), (.13, .13, .07), 'Goo', VIO, 14)
            for a, l in ((.4, .12), (2.0, .2), (3.6, .1), (5.2, .16)): m.tube([(.14 * math.cos(a), .14 * math.sin(a), .58), (.175 * math.cos(a), .175 * math.sin(a), .52), (.175 * math.cos(a), .175 * math.sin(a), .52 - l)], [.04, .035, .02], 'Goo', VIO, 8)
        else:
            m.ball((0, -.135, .29), (.115, .03, .15), 'Tin', ORANGE, 20); m.slab([(.012, .315), (.075, .315), (-.04, .18), (-.012, .27), (-.075, .27), (.035, .40)][::-1], -.180, -.14, 'Plain', WHITE, bev=.004)
        m.build(False)
    s = Mesh('GooString', (0, 0, 0)); s.lathe((0, 0, 0), [(.19, 0), (.11, .12), (.055, .34), (.045, .5), (.055, .66), (.10, .88), (.15, 1)], 'Goo', VIO, 14)
    for a in (.3, 1.9, 3.2, 4.8): s.tube([(.16 * math.cos(a), .16 * math.sin(a), 0), (.07 * math.cos(a + .3), .07 * math.sin(a + .3), .5), (.13 * math.cos(a), .13 * math.sin(a), 1)], [.035, .012, .03], 'Goo', VIO, 6)
    s.build(False)


def gulp():
    """the battery recycler: a bin with an appetite"""
    TRIM = (.96, .80, .52)
    b = Mesh('Gulp_Body', (0, 0, 0)); b.lathe((0, 0, 0), [(0, .10), (.80, .10), (.92, .22), (.98, .6), (.96, 1.05), (.90, 1.18), (.82, 1.20), (.78, 1.10), (.74, .7), (0, .62)], 'Tin', fade(GREEN, .1, 1.1, .7), 40); b.tube(loop(.90, 1.19, 44), .065, 'Tin', TRIM, 10, False); b.tube(loop(.975, .42, 44), .04, 'Tin', TRIM, 8, False)
    for k in range(11): a = PI * (k + .5) / 11; b.lathe((.86 * math.cos(a), .86 * math.sin(a), 1.20), [(.085, 0), (.06, .10), (0, .17)], 'Plain', WHITE, 8)
    for k in range(3):  # recycling arrows on the belly
        a = k * 2 * PI / 3 + .25; P = lambda t, r=.24: (r * math.cos(t), math.sqrt(.99 ** 2 - (r * math.cos(t)) ** 2), .76 + r * math.sin(t)); b.tube([P(a + t) for t in np.linspace(0, 1.35, 8)], .035, 'Plain', WHITE, 6); b.lathe(P(a + 1.62), [(0, -.06), (.085, -.06), (0, .09)], 'Plain', WHITE, 8, axis=(-math.sin(a + 1.5), 0, math.cos(a + 1.5)))
    for q in S: b.ball((q * .52, .50, .10), (.24, .34, .13), 'Tin', TRIM, 18)
    b.ball((0, -.1, .80), (.72, .70, .10), 'Plain', (.62, .10, .14), 24); b.ball((0, .34, .92), (.36, .50, .09), 'Plain', (.90, .28, .30), 20); b.build(False)
    h = Mesh('Gulp_Jaw', (0, -.80, 1.22)); h.lathe((0, 0, 1.24), [(.74, .02), (.80, -.02), (.97, 0), (.99, .10), (.94, .30), (.74, .55), (.40, .70), (0, .74)], 'Tin', GREEN, 40); h.lathe((0, 0, 1.24), [(.80, 0), (.62, .30), (0, .42)], 'Plain', (.50, .07, .12), 28)
    for k in range(10): a = PI * (k + .5) / 10; h.lathe((.86 * math.cos(a), .86 * math.sin(a), 1.25), [(.085, 0), (.06, -.10), (0, -.17)], 'Plain', WHITE, 8)
    h.tube(loop(.975, 1.30, 44), .05, 'Tin', TRIM, 8, False); h.build(False)
    for q in S: e = Mesh('Gulp_Eye' + 'LR'[q > 0], (q * .36, .34, 1.98)); e.ball((q * .36, .34, 2.0), (.26, .25, .28), 'Shiny', (.97, .96, .90), 24); e.ball((q * .34, .56, 2.0), (.11, .06, .14), 'Plain', (.04, .03, .07), 16); e.ball((q * .30, .615, 2.06), (.035, .015, .04), 'Glow', (1, 1, 1), 8); e.ball((q * .36, .31, 2.06), (.275, .255, .265), 'Tin', GREEN, 22, bot=.18, rot=(.25, 0, 0)); e.build(False)


def core():
    """the giant battery, its face looks along +y"""
    b = Mesh('Core_Body', (0, 0, 0)); ax = (0, 1, 0)
    b.lathe((0, 0, 0), [(0, -1.45), (.42, -1.45), (.42, -1.30), (.86, -1.26), (.98, -1.16), (.98, -.92), (.90, -.86)], 'Steel', (.30, .28, .40), 44, axis=ax); b.lathe((0, 0, 0), [(.90, -.86), (.93, -.8), (.93, .55), (.90, .62)], 'Shiny', (.30, .07, .52), 44, axis=ax); b.lathe((0, 0, 0), [(.90, .62), (1.0, .66), (1.02, .86), (.96, 1.0), (.84, 1.05)], 'Steel', (.34, .32, .46), 44, axis=ax)
    b.lathe((0, 0, 0), [(.86, 1.0), (.80, 1.10), (.55, 1.22), (0, 1.28)], 'Shiny', (.26, .05, .46), 40, axis=ax)
    for y in (-.72, -.1, .46): b.tube([(.945 * math.cos(t), y, .945 * math.sin(t)) for t in np.linspace(0, 2 * PI, 44)], .045, 'Glow', HOT, 8, False)
    for k in range(10): a = k * PI / 5; bolt(b, (.93 * math.cos(a), 1.02, .93 * math.sin(a)), ax, .06)
    b.build(False)
    for q in S:
        e = Mesh('Core_Eye' + 'LR'[q > 0], (q * .34, 1.16, .20)); e.ball((q * .34, 1.16, .20), (.25, .12, .27), 'Glow', (1, .88, .42), 24, rot=(0, q * -.35, 0)); e.ball((q * .29, 1.26, .17), (.08, .05, .14), 'Plain', INK, 14); e.tube([(q * .03, 1.30, .26), (q * .30, 1.28, .42), (q * .62, 1.12, .60)], [.09, .10, .05], 'Goo', VIO, 10); e.build(False)
    j = Mesh('Core_Mouth', (0, 1.2, -.34)); n = 9; up = [(-.56 + 1.12 * k / (n - 1), -.22 - .10 * math.sin(PI * k / (n - 1)) - (.12 if k % 2 else 0)) for k in range(n)]; lo = [(x * .86, -.50 - .14 * math.cos(x * 2.2) + (.10 if k % 2 else 0)) for k, (x, z) in enumerate(up)]
    Yf = lambda x, z: 1.33 - .42 * (x * x + z * z)
    for k in range(n - 1): j.add([(p[0], Yf(*p), p[1]) for p in (up[k], up[k + 1], lo[k + 1], lo[k])], [[0, 1, 2, 3]], [[(0, 0)] * 4], 'Glow', (1, .72, .25))
    j.build(False)
    g = Mesh('Core_Goo', (0, 0, 0)); rnd = random.Random(5)
    for k in range(18): a = 2 * PI * k / 18 + rnd.uniform(-.1, .1); l = rnd.uniform(.3, .9); g.tube([(1.0 * math.cos(a), .8, 1.0 * math.sin(a)), (1.06 * math.cos(a), .8 - l * .5, 1.06 * math.sin(a)), (1.02 * math.cos(a), .8 - l, 1.02 * math.sin(a))], [.15, .12, .05], 'Goo', VIO, 8)
    g.tube([(1.02 * math.cos(t), .84, 1.02 * math.sin(t)) for t in np.linspace(0, 2 * PI, 40)], .12, 'Goo', VIO, 10, False); g.build(False)


def gun():
    b = Mesh('Gun_Body', (0, 0, 0))
    b.ball((0, -.02, 0), (.16, .34, .15), 'Tin', SHELL, 32, fn=sq(.55)); b.lathe((0, .22, 0), [(.15, 0), (.17, .02), (.17, .09), (.13, .12), (.10, .20), (0, .20)], 'Tin', ORANGE, 24, axis=(0, 1, 0)); b.box((0, .04, .145), (.07, .34, .03), 'Tin', ORANGE, .012)
    for q in S: b.box((q * .155, .02, -.01), (.02, .34, .07), 'Tin', TEAL2, .008); [bolt(b, (q * .158, -.22 + k * .42, .05), (q, 0, 0), .020) for k in range(2)]
    b.lathe((0, -.26, .13), [(.04, -.14), (.06, -.10), (.125, -.06), (.135, 0), (.135, .05), (.118, .06), (.115, .035)], 'Brass', GOLD, 28, axis=(0, -1, .62))
    b.tube([(0, -.10, -.12), (0, -.17, -.28), (0, -.20, -.36)], [.065, .062, .070], 'Rubber', RUB, 14); b.box((0, .02, -.19), (.03, .10, .03), 'Tin', RED, .01); b.tube([(0, -.04, -.12), (0, .06, -.20), (0, -.09, -.26)], .016, 'Steel', STEEL, 6)
    b.tube([(.10, -.20, -.06), (.22, -.28, -.12), (.28, -.42, -.28), (.26, -.60, -.50)], .045, 'Rubber', AQUA, 10)
    b.lathe((-.02, .16, .13), [(0, 0), (.055, 0), (.055, .02), (.045, .03)], 'Steel', STEEL, 16); b.lathe((-.02, .16, .26), [(.045, -.01), (.055, 0), (.055, .02), (0, .03)], 'Steel', STEEL, 16); b.build(False)
    t = Mesh('Gun_Tank', (0, 0, 0)); t.lathe((-.02, .16, .155), [(.044, 0), (.048, .02), (.048, .08), (.044, .10)], 'Glow', (1, 1, 1), 16); t.build(False)
    c = Mesh('Gun_Coil', (0, .36, 0)); [c.tube([(r * math.cos(u), y, r * math.sin(u)) for u in np.linspace(0, 2 * PI, 22)], .019, 'Brass', COPPER, 8, False) for r, y in ((.115, .32), (.118, .355), (.118, .39), (.115, .425))]; c.ball((0, .37, 0), (.10, .10, .10), 'Tin', (.30, .32, .42), 14); c.build(False)
    for name, tint in (('Gun_Magnet', RED), ('Gun_MagnetS', BLU)):  # red and blue, the game shows one at a time
     g = Mesh(name, (0, .44, 0)); pts = [(.175, .78, 0)] + [(.175 * math.cos(u), .62 - .17 * math.sin(u), 0) for u in np.linspace(0, PI, 15)] + [(-.175, .78, 0)]; g.tube(pts, .062, 'Shiny', tint, 14)
     for q in S: g.tube([(q * .175, .78, 0), (q * .175, .885, 0)], .066, 'Steel', (.88, .90, .95), 14); g.tube([(q * .175, .745, 0), (q * .175, .775, 0)], .068, 'Shiny', WHITE, 14)
     g.build(False)
    n = Mesh('Gun_Needle', (0, 0, 0)); n.slab([(-.010, -.02), (.010, -.02), (.004, .088), (-.004, .088)], -.006, .004, 'Plain', INK, bev=.002); n.lathe((0, -.004, 0), [(0, -.012), (.018, -.008), (.018, .004)], 'Brass', GOLD, 12, axis=(0, 1, 0)); n.build(False)
    # yellow insulating gloves, blue sleeves like the bear's shirt
    h = Mesh('Gun_HandR', (0, 0, 0)); h.ball((.015, -.215, -.235), (.085, .075, .105), 'Cloth', GL, 20); h.tube([(.02, -.27, -.26), (.05, -.36, -.36), (.08, -.46, -.50)], [.075, .080, .092], 'Cloth', GL, 16); h.tube([(.078, -.45, -.485), (.085, -.475, -.52)], [.108, .108], 'Cloth', WHITE, 16); h.tube([(.085, -.47, -.515), (.13, -.60, -.74), (.18, -.75, -1.0)], [.100, .115, .13], 'Cloth', SLEEVE, 16)
    for k in range(3): z = -.195 - k * .058; h.tube([(.07, -.20 - k * .012, z), (.085, -.115 - k * .012, z), (.015, -.082 - k * .012, z - .004), (-.055, -.12 - k * .012, z)], [.032, .034, .033, .027], 'Cloth', GL, 10)
    h.tube([(-.03, -.22, -.17), (-.075, -.17, -.135), (-.072, -.10, -.125)], [.036, .034, .028], 'Cloth', GL, 10); h.build(False)
    l = Mesh('Gun_HandL', (0, 0, 0)); l.ball((-.08, .10, -.165), (.10, .085, .055), 'Cloth', GL, 18, rot=(0, .35, 0)); l.tube([(-.14, .06, -.20), (-.24, -.05, -.30), (-.32, -.16, -.42)], [.066, .074, .085], 'Cloth', GL, 14); l.tube([(-.31, -.15, -.405), (-.335, -.18, -.44)], [.10, .10], 'Cloth', WHITE, 14); l.tube([(-.33, -.175, -.435), (-.42, -.32, -.64), (-.52, -.48, -.9)], [.095, .11, .13], 'Cloth', SLEEVE, 14)
    for k in range(4): y = .035 + k * .052; l.tube([(-.03, y, -.185), (.08, y, -.175), (.155, y, -.11), (.168, y, -.05)], [.028, .029, .028, .022], 'Cloth', GL, 10)
    l.tube([(-.13, .12, -.15), (-.175, .15, -.08), (-.168, .17, -.01)], [.034, .032, .026], 'Cloth', GL, 10); l.build(False)


for f in (push, spin, ram, crane, flip, cells, gulp, core, gun): f()
finish('LabBots'); print('BOTS DONE')
