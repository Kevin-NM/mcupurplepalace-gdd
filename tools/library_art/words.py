# Level 01: the word tiles and everything they talk about (Words.fbx), and the editor's desk in the server room of the S building (WordRoom.fbx).
# blender -b -P words.py -- things|room      writes the fbx into the current folder
# Blender x right, y forward, z up = level (x, z, y). One square of the manuscript is one unit, so the desk is a giant's desk.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from words_map import uv as reg, tile as tuv
S = (-1, 1); WHITE = (.97, .96, .93); INKC = (.06, .045, .09); REDC = (.72, .12, .10); YEL = (.98, .70, .16); STEELC = (.72, .74, .77); KRAFT = (.80, .57, .35); CREAMC = (.98, .92, .78); FOG = (.36, .18, .62); FOGL = (.56, .36, .82)
TEALC = (.10, .36, .38); TEALD = (.05, .20, .24); GOLDC = (.95, .60, .20); BLUEC = (.10, .30, .66); PLUMC = (.40, .14, .32); WOODL = (.80, .56, .34); WOODD = (.42, .24, .15); BEIGE = (.86, .80, .66); PINK = (.98, .56, .60); CY = (.20, .95, .86)
COL = ((.66, .20, .035), (.18, .055, .50), (.012, .19, .19), (.31, .13, .045), (.028, .022, .055), (.64, .045, .035), (.30, .026, .14), (.90, .46, .045), (.035, .17, .56))     # the tile colours in linear space, same order as words_map.GLYPH
cl = lambda c, k: tuple(min(1, v * k) for v in c)
def shade(lo, hi, z0, z1): return lambda v: tuple(a + (b - a) * min(1, max(0, (v[2] - z0) / (z1 - z0))) for a, b in zip(lo, hi))
SIDES = dict(front=((1, 0, 0), (0, 0, 1)), back=((-1, 0, 0), (0, 0, 1)), left=((0, -1, 0), (0, 0, 1)), right=((0, 1, 0), (0, 0, 1)), top=((1, 0, 0), (0, 1, 0)))
def decal(m, side, c, w, h, r, mat='WordPrint', turn=0, n=1, fn=None, col=(1, 1, 1)):
    u, v = (Vector(q) for q in SIDES[side]); u0, v0, du, dv = reg(r) if isinstance(r, str) else r
    if turn: a = math.radians(turn); u, v = u * math.cos(a) + v * math.sin(a), v * math.cos(a) - u * math.sin(a)
    m.grid(Vector(c) - u * w / 2 - v * h / 2, u * w, v * h, n, n, mat, col, (du, dv), (u0, v0), fn)
def ring(m, c, r, t, mat, col, axis='z', n=28, k=8, sq=1):
    g = lambda v: math.copysign(abs(v) ** sq, v)
    f = dict(z=lambda a: (c[0] + r * g(math.cos(a)), c[1] + r * g(math.sin(a)), c[2]), y=lambda a: (c[0] + r * g(math.cos(a)), c[1], c[2] + r * g(math.sin(a))), x=lambda a: (c[0], c[1] + r * g(math.cos(a)), c[2] + r * g(math.sin(a))))[axis]
    m.tube([f(2 * PI * i / n) for i in range(n + 1)], t, mat, col, k, False)
def puff(m, c, r, mat, col, e=.55, n=24, rot=None): g = lambda v: math.copysign(abs(v) ** e, v); m.ball(c, r, mat, col, n, rot=rot, fn=lambda p: (g(p[0]), g(p[1]), g(p[2])))
TH = .58          # height of a tile

# ================================================================ things
def tiles():
    for k in range(9):
        m = Mesh(f'Tile_{k}'); c = COL[k]
        m.box((0, 0, .335), (.90, .90, .49), 'WordBody', c, .075); m.box((0, 0, .055), (.80, .80, .11), 'WordBody', cl(c, .45), .02)      # the foot is narrower, like cast type
        for z in (.23,): m.box((0, -.449, z), (.70, .02, .035), 'WordBody', cl(c, .45), .008)
        decal(m, 'top', (0, 0, TH + .003), .80, .80, tuv(k), 'WordTile'); m.build(False)
    m = Mesh('Tile_Eyes')                                                                                                                  # only the tile that says "me" has eyes: open while somebody is me
    for q in S: m.ball((q * .155, .40, TH + .13), (.125, .095, .155), 'Shiny', WHITE, 18); m.ball((q * .155, .325, TH + .145), (.058, .035, .082), 'Shiny', INKC, 12); m.ball((q * .155 + .025, .296, TH + .185), .02, 'Glow', (1, 1, 1), 8)
    m.build(False); m = Mesh('Tile_Shut')
    for q in S: m.ball((q * .155, .40, TH + .13), (.125, .095, .155), 'Plain', COL[5], 18); m.tube([(q * .155 + .085 * math.cos(t), .312 + .02 * abs(math.cos(t)), TH + .12 - .045 * math.sin(t)) for t in np.linspace(0, PI, 8)], .016, 'Plain', INKC, 6)
    m.build(False); m = Mesh('Tile_Shoes'); [m.ball((q * .23, -.43, .085), (.17, .17, .10), 'Shiny', YEL, 14, bot=-.7) for q in S]; m.build(False)
    m = Mesh('Pin')                                                                                                                        # brass tray and corner clamps: this word stays where it is
    for a in range(4):
        q = place((0, 0, 0), a * PI / 2); m.xf.append(q); m.box((0, -.475, .045), (1.0, .05, .09), 'Brass', GOLDC, .012); m.box((-.44, -.468, .30), (.12, .04, .60), 'Brass', GOLDC, .014); m.box((-.468, -.44, .30), (.04, .12, .60), 'Brass', GOLDC, .014); m.box((-.42, -.42, TH + .022), (.17, .17, .04), 'Brass', GOLDC, .014)
        m.lathe((-.42, -.42, TH + .040), [(.055, 0), (.055, .018), (.03, .032), (0, .034)], 'Brass', cl(GOLDC, .8), 12); m.box((-.42, -.42, TH + .074), (.075, .014, .006), 'Plain', INKC, .002, (0, 0, .6)); m.xf.pop()
    m.build(False)

def fogs():
    B = ((0, .02, .36, .37, .35), (-.27, -.08, .24, .23, .23), (.27, -.08, .24, .23, .23), (-.16, .24, .30, .24, .27), (.18, .23, .28, .24, .25), (0, -.24, .20, .24, .19), (-.33, .14, .17, .16, .16), (.34, .14, .17, .16, .16))
    m = Mesh('Fog_Thick'); [m.ball((x, y, z), (r, r, h), 'WordFog', shade(FOG, FOGL, .05, .75), 22) for x, y, z, r, h in B]; m.build(False)
    m = Mesh('Fog_Thin')                                                                                                                   # cut paper mist lying on the sheet: walk straight over it
    for k, (s, z, c, a) in enumerate(((.47, .012, FOG, .2), (.37, .034, cl(FOGL, .95), .9), (.24, .056, (.74, .60, .94), 1.7))):
        n = 48; o = [(math.cos(t) * s * (1 + .13 * math.cos(5 * t + a)), math.sin(t) * s * (1 + .13 * math.cos(5 * t + a)), z) for t in np.linspace(0, 2 * PI, n, endpoint=False)]; lo = [(x, y, z - .012) for x, y, z in o]
        m.add(o + lo + [(0, 0, z)], [[i, (i + 1) % n, 2 * n] for i in range(n)] + [[n + i, n + (i + 1) % n, (i + 1) % n, i] for i in range(n)], [[(0, 0)] * 3] * n + [[(0, 0)] * 4] * n, 'WordFog', c)
    m.build(False)

def faces():
    """faces look along -y; the game tips them back toward the camera"""
    def eye(m, q, w, h, look=(0, 0)): m.ball((q * .135, 0, .03), (w, .035, h), 'Shiny', WHITE, 16); m.ball((q * .135 + look[0], -.028, .03 + look[1]), (w * .48, .022, h * .56), 'Shiny', INKC, 12); m.ball((q * .135 + look[0] + .016, -.048, .055 + look[1]), .012, 'Glow', (1, 1, 1), 6)
    arc = lambda m, c, w, h, t0, t1, r, col=INKC: m.tube([(c[0] + w * math.cos(t), c[1], c[2] + h * math.sin(t)) for t in np.linspace(t0, t1, 9)], r, 'Plain', col, 6)
    m = Mesh('Face_Mad'); [eye(m, q, .072, .078, (-q * .012, -.01)) for q in S]; [m.box((q * .135, -.045, .098), (.18, .03, .038), 'Plain', INKC, .012, (0, -q * .42, 0)) for q in S]; arc(m, (0, -.02, -.135), .07, .045, .3, PI - .3, .015); m.build(False)
    m = Mesh('Face_Sleep'); [arc(m, (q * .135, -.02, .03), .062, .036, PI + .2, 2 * PI - .2, .014) for q in S]; m.ball((0, -.02, -.10), (.026, .012, .02), 'Plain', INKC, 10); m.build(False)
    m = Mesh('Face_Happy'); [arc(m, (q * .135, -.02, .01), .062, .062, .2, PI - .2, .017) for q in S]
    n = 12; o = [(.085 * math.cos(t), -.024, -.075 + .085 * math.sin(t)) for t in np.linspace(PI, 2 * PI, n)]; m.add(o, [list(range(n))], [[(0, 0)] * n], 'Plain', (.42, .05, .08)); m.ball((0, -.03, -.135), (.042, .010, .022), 'Plain', PINK, 10); [m.ball((q * .245, -.01, -.045), (.042, .014, .026), 'Plain', PINK, 10) for q in S]; m.build(False)
    m = Mesh('Face_Oops'); [eye(m, q, .085, .095, (0, 0)) for q in S]; m.lathe((0, -.02, -.12), [(0, 0), (.034, 0), (.034, .012), (0, .014)], 'Plain', (.42, .05, .08), 14, (0, -1, 0)); m.build(False)
    m = Mesh('Face_Awake'); [eye(m, q, .078, .095, (0, .008)) for q in S]; arc(m, (0, -.02, -.085), .062, .045, PI + .25, 2 * PI - .25, .015); [m.ball((q * .24, -.01, -.055), (.038, .014, .024), 'Plain', PINK, 10) for q in S]; m.build(False)

def door():
    A = .62; W = .44; H = .56                                                                                                              # a hatch: the arch leans back on a wedge, so it reads from above
    R = Matrix.Rotation(-A, 3, 'X'); P0 = Vector((0, -.40, .10)); lean = lambda p: P0 + R @ Vector(p)
    arch = lambda w, h, n=14: [(-w, 0), (w, 0)] + [(w * math.cos(t), h - w * .92 + w * .92 * math.sin(t) + .0) for t in np.linspace(0, PI, n)]
    m = Mesh('Door_Base'); m.box((0, .02, .05), (.96, .92, .10), 'Plain', cl(TEALC, .8), .03); m.box((0, .24, .22), (.80, .36, .28), 'Plain', cl(TEALC, .62), .03); m.xf.append(lean)
    o = [(x, z) for x, z in arch(W, .98)]; i_ = [(x, z) for x, z in arch(W - .09, .88)]; n = len(o); v = [(x, -.05, z) for x, z in o] + [(x, -.05, max(z, 0)) for x, z in i_] + [(x, .07, z) for x, z in o] + [(x, .07, z) for x, z in i_]
    f = [[j, (j + 1) % n, n + (j + 1) % n, n + j] for j in range(n)] + [[2 * n + j, 2 * n + (j + 1) % n, (j + 1) % n, j] for j in range(n)] + [[n + j, n + (j + 1) % n, 3 * n + (j + 1) % n, 3 * n + j] for j in range(n)]
    m.add(v, f, [[(0, 0)] * 4 for _ in f], 'Plain', TEALC); m.tube([(x * .985, -.055, z * .99 + .004) for x, z in arch(W, .98)[1:]] + [(-W * .985, -.055, .004)], .024, 'Brass', GOLDC, 8, False)
    m.add([(x, .035, z) for x, z in i_], [list(range(n))], [[(0, 0)] * n], 'Plain', (.02, .05, .07)); m.xf.pop(); m.ball((0, *(lean((0, -.06, .99))[1:])), (.07, .05, .07), 'Brass', GOLDC, 12); m.build(False)
    for q, nm in ((-1, 'Door_L'), (1, 'Door_R')):
        hinge = lean((q * (W - .095), -.03, 0)); d = Mesh(nm, hinge); d.xf.append(lean); w = W - .10; pts = [(0, .01)] + [(q * w, .01)] + [(q * w * math.cos(t), .88 - w * .92 + (w - .0) * .92 * math.sin(t)) for t in np.linspace(0, PI / 2, 9)]
        if q < 0: pts = pts[::-1]
        d.slab(pts, -.045, -.005, 'Plain', (.13, .46, .46), bev=.012); d.box((q * w * .48, -.052, .22), (w * .62, .016, .22), 'Plain', (.08, .32, .34), .008); d.box((q * w * .46, -.052, .52), (w * .56, .016, .20), 'Plain', (.96, .86, .56), .008); d.ball((q * .045, -.07, .36), .026, 'Brass', GOLDC, 10); d.xf.pop(); d.build(False)
    g = Mesh('Door_Light'); g.xf.append(lean); g.add([(x, .028, z) for x, z in i_], [list(range(n))], [[(0, 0)] * n], 'Glow', (1, .80, .36)); g.xf.pop(); g.build(False)

def box_():
    m = Mesh('Box_Body'); k = KRAFT; m.box((0, 0, .32), (.82, .82, .62), 'Kraft', shade(cl(k, .72), k, .0, .6), .035)
    for q in S: m.box((0, q * .205, .637), (.80, .40, .022), 'Kraft', cl(k, 1.10), .008)
    m.box((0, 0, .652), (.17, .83, .010), 'Paper', (.96, .82, .55), .003); [m.box((0, q * .414, .52), (.17, .010, .24), 'Paper', (.96, .82, .55), .003) for q in S]; m.build(False)
    m = Mesh('Box_Shoes'); [m.ball((q * .22, -.40, .075), (.16, .17, .09), 'Shiny', REDC, 14, bot=-.75) for q in S]; m.build(False)

def marks():
    m = Mesh('Mark_Stop'); st = (.30, .22, .36)                                                                                            # a heavy collar bolted to the paper
    for a in range(4): m.xf.append(place((0, 0, 0), a * PI / 2)); m.box((0, -.44, .07), (.98, .10, .14), 'Plain', st, .03); m.lathe((-.42, -.42, .10), [(.085, 0), (.085, .09), (.05, .12), (0, .125)], 'Steel', (.62, .56, .68), 6); m.xf.pop()
    m.build(False); m = Mesh('Mark_Push'); b = BLUEC; m.box((0, 0, .085), (.90, .90, .05), 'Shiny', b, .02)                                # a little trolley
    for x in S:
        for y in S: m.lathe((x * .36, y * .40, .06), [(0, -.045), (.06, -.045), (.06, .045), (0, .045)], 'Rubber', INKC, 14, (0, 1, 0)); m.lathe((x * .36, y * .448, .06), [(.034, 0), (0, .006)], 'Brass', GOLDC, 10, (0, y, 0))
        m.slab([(x * .455 - .05, .05), (x * .455 + .05, .05), (x * .455 + .05, .12), (x * .455 - .05, .12)], -.12, .12, 'Shiny', (.96, .92, .80), bev=.01)
    m.build(False); m = Mesh('Mark_Win')
    for k in range(12): a = k * PI / 6; r0, r1 = .40, .60 if k % 2 == 0 else .52; w = .085; m.add([(r0 * math.cos(a - w * 1.5), r0 * math.sin(a - w * 1.5), .022), (r1 * math.cos(a), r1 * math.sin(a), .022), (r0 * math.cos(a + w * 1.5), r0 * math.sin(a + w * 1.5), .022)], [[0, 1, 2]], [[(0, 0)] * 3], 'WordGlow', (1, .72, .18))
    ring(m, (0, 0, .03), .415, .03, 'WordGlow', (1, .78, .26), 'z', 36, 8); m.build(False)
    m = Mesh('Mark_Me'); ring(m, (0, 0, .022), .455, .024, 'WordGlow', (1, .22, .16), 'z', 40, 8, .55); [m.xf.append(place((0, 0, 0), a * PI / 2)) or m.add([(-.09, -.53, .02), (.09, -.53, .02), (0, -.62, .02)], [[1, 0, 2]], [[(0, 0)] * 3], 'WordGlow', (1, .22, .16)) or m.xf.pop() for a in range(4)]; m.build(False)

def racks():
    """server cabinets the size of one square: they are the walls of a page"""
    for k in range(3):
        m = Mesh(f'Rack_{k}'); c = (TEALC, (.16, .24, .40), (.62, .58, .48))[k]; m.box((0, 0, .37), (.95, .95, .70), 'Plain', c, .05); m.box((0, 0, .03), (.99, .99, .06), 'Plain', cl(c, .5), .02); m.box((0, 0, .735), (.80, .80, .04), 'Plain', cl(c, .62), .02)
        rnd = random.Random(k)
        for j in range(5): m.box((0, -.26 + j * .13, .762), (.58, .055, .012), 'Plain', cl(c, .32), .004)                                  # air slots
        for j in range(4): m.lathe((-.30 + j * .115, -.335, .752), [(0, 0), (.026, 0), (.026, .016), (0, .024)], 'Glow', (CY, YEL, CY, (1, .35, .30))[(j + k) % 4], 10)
        for z in (.18, .36, .54): m.box((0, -.478, z), (.80, .012, .13), 'Plain', cl(c, .42), .004); [m.box((-.32 + j * .09, -.487, z), (.05, .008, .03), 'Glow', rnd.choice((CY, CY, YEL)), .002) for j in range(rnd.randint(3, 6))]
        for q in S: m.tube([(q * .30, .40, .74), (q * .34, .44, .86), (q * .42, .47, .70), (q * .44, .485, .1)], .028, 'Rubber', INKC, 7)
        m.build(False)

def tools():
    m = Mesh('Stamp'); m.lathe((0, 0, 0), [(0, 0), (1.22, 0), (1.28, .05), (1.28, .22), (1.18, .30), (0, .30)], 'Rubber', REDC, 36); m.lathe((0, 0, .28), [(1.10, 0), (1.14, .08), (1.02, .26), (.55, .40), (.34, .62), (.30, 1.10), (.46, 1.42), (.56, 1.72), (.50, 2.0), (.28, 2.16), (0, 2.20)], 'Wood', (.66, .34, .18), 32); m.lathe((0, 0, .60), [(.62, 0), (.64, .06), (.54, .12)], 'Brass', GOLDC, 28); m.build(False)
    m = Mesh('Scrap'); m.box((0, 0, 0), (.30, .30, .012), 'Paper', WHITE, .003); m.build(False)

# ================================================================ the room
def still(m, flat=False): o = m.build(not flat); (o.__setitem__('flat', 1) if flat else None); return o
def pencil(m, a, b, r, col):
    a, b = Vector(a), Vector(b); d = (b - a).normalized(); L = (b - a).length; m.lathe(a, [(0, 0), (r * .9, .0), (r, .06), (r, .34)], 'Cloth', PINK, 6, tuple(d)); m.lathe(a + d * .34, [(r * 1.08, 0), (r * 1.08, .22)], 'Steel', STEELC, 12, tuple(d)); m.lathe(a + d * .56, [(r, 0), (r, L - 1.35)], 'Plain', col, 6, tuple(d)); m.lathe(a + d * (L - .80), [(r, 0), (r * .30, .60)], 'Wood', (.92, .70, .44), 6, tuple(d)); m.lathe(a + d * (L - .20), [(r * .30, 0), (0, .20)], 'Plain', col if col != YEL else INKC, 6, tuple(d))
def tallrack(m, x, y, w, h, tint, seed):
    d = 2.6; m.box((x, y + d / 2, h / 2), (w, d, h), 'Plain', tint, .10); m.box((x, y - .02, h / 2), (w - .34, .08, h - .5), 'Plain', cl(tint, .35), .03); rows = int((h - .8) / 2.4)
    for r in range(rows): m.grid((x - w / 2 + .26, y - .07, .42 + r * 2.4), (w - .52, 0, 0), (0, 0, 2.28), 1, 1, 'Server', (1, 1, 1), (1, .98), (0, .01 + .5 * ((r + seed) % 2)))
    for q in S: m.box((x + q * (w / 2 - .10), y - .05, h / 2), (.13, .10, h - .3), 'Steel', cl(tint, 1.6), .02)
    m.box((x, y + .3, h + .12), (w - .3, 1.4, .24), 'Plain', cl(tint, .6), .05)
def room():
    d = Mesh('Desk'); top = (.78, .50, .29)
    d.box((0, 1.0, -.36), (27, 14.6, .70), 'Wood', top, .16, den=.20); d.box((0, -6.33, -.40), (27.1, .16, .50), 'Wood', cl(top, .66), .06, den=.2)
    for q in S: d.box((q * 12.0, 1.0, -4.6), (2.2, 12.4, 7.8), 'Wood', cl(top, .62), .10, den=.2)
    d.box((0, 0, .022), (12.4, 8.5, .044), 'Rubber', (.055, .20, .22), .02); ring_ = [(-6.05, -4.1), (6.05, -4.1), (6.05, 4.1), (-6.05, 4.1), (-6.05, -4.1)]; [d.tube([(ax, ay, .046), (bx, by, .046)], .022, 'Plain', (.80, .70, .48), 5) for (ax, ay), (bx, by) in zip(ring_, ring_[1:])]
    still(d)
    p = Mesh('Props')
    # left: a galley of cast type, the drawer it came from, and a mug of pencils
    p.xf.append(place((-9.2, .9, 0), .10)); p.box((0, 0, .16), (4.6, 4.2, .32), 'Wood', WOODD, .05); decal(p, 'top', (0, 0, .345), 4.2, 3.8, 'galley'); [p.box((q * 2.24, 0, .34), (.16, 4.2, .36), 'Wood', WOODL, .04) for q in S]; [p.box((0, q * 2.04, .34), (4.6, .16, .36), 'Wood', WOODL, .04) for q in S]
    for k, (x, y, a) in enumerate(((-1.2, -.6, .2), (.55, .75, -.1), (1.25, -1.1, .3))): p.xf.append(place((x, y, .36), a)); p.box((0, 0, .26), (.44, .42, .50), 'Steel', (.62, .60, .60), .03); p.xf.pop()
    p.xf.pop()
    p.lathe((-10.4, 5.3, 0), [(0, 0), (.95, 0), (1.0, .08), (1.0, 2.1), (1.06, 2.16), (.98, 2.2), (.90, 2.1), (.90, .5), (0, .5)], 'Shiny', (.92, .34, .26), 30); decal(p, 'front', (-10.4, 4.27, 1.15), 1.1, 1.1, 'mug', n=8, fn=lambda q, a, b: (q[0], 5.3 - math.sqrt(max(.01, 1.015 ** 2 - (q[0] + 10.4) ** 2)), q[2]))
    for k, (x, y, c, h) in enumerate(((-.4, .1, YEL, 4.3), (.2, -.3, REDC, 4.0), (.45, .3, (.10, .52, .50), 4.5), (-.1, .5, BLUEC, 3.9))): pencil(p, (-10.4 + x * .5, 5.3 + y * .5, 3.2 + .0), (-10.4 - x * .3, 5.3 - y * .3, .5), .13, c) if False else pencil(p, (-10.4 - x * .5, 5.3 - y * .5, .6), (-10.4 + x * 1.5, 5.3 + y * 1.5, h), .14, c)
    # right: the proof printer with a page coming out, eraser, a red pencil that rolled there, a memo
    p.xf.append(place((9.6, 3.5, 0), -.18)); p.box((0, .3, .85), (4.7, 3.0, 1.7), 'Plaster', BEIGE, .22); p.box((0, .1, 1.72), (4.2, 1.9, .24), 'Plaster', cl(BEIGE, .84), .10); p.box((0, .12, 1.86), (3.7, .52, .06), 'Plain', INKC, .02); p.box((0, -1.22, .95), (3.9, .12, .36), 'Plain', cl(BEIGE, .30), .03); decal(p, 'front', (-.5, -1.215, 1.42), 2.6, .32, 'printer'); [p.lathe((q * 2.38, .15, 1.45), [(0, 0), (.30, 0), (.30, .14), (0, .16)], 'Rubber', INKC, 18, (q, 0, 0)) for q in S]
    p.grid((-1.6, .20, 1.84), (3.2, 0, 0), (0, .55, 1.9), 6, 8, 'WordPrint', (1, 1, 1), (reg('sheet')[2], reg('sheet')[3]), reg('sheet')[:2], lambda q, a, b: (q[0], q[1] + .9 * b * b, q[2] - .25 * b * b)); p.xf.pop()
    p.box((8.1, -1.2, .22), (1.5, .80, .42), 'Rubber', WHITE, .08, (0, 0, .4)); p.box((8.0, -1.24, .22), (.95, .84, .45), 'Paper', BLUEC, .04, (0, 0, .4)); pencil(p, (7.4, -3.3, .15), (11.6, -2.0, .15), .15, REDC)
    p.xf.append(place((10.6, .3, .02), .22)); decal(p, 'top', (0, 0, 0), 1.7, 1.42, 'memo'); p.xf.pop(); p.xf.append(place((-8.2, -3.5, .02), -.12)); decal(p, 'top', (0, 0, 0), 3.4, 1.33, 'sheet'); p.xf.pop()
    p.xf.append(place((0, -5.55, .05), .015)); p.box((0, 0, 0), (13.6, .92, .08), 'Wood', YEL, .02); decal(p, 'top', (0, 0, .045), 13.4, .78, 'ruler'); p.xf.pop()
    # dictionaries stacked at the back left, a plant, and the keyboard in front of the monitor
    z = 0
    for k, (w, dp, h, c, a) in enumerate(((3.1, 2.3, .62, (.10, .20, .46), .1), (2.9, 2.1, .54, (.50, .10, .12), -.06), (2.6, 2.0, .48, (.10, .38, .34), .16))):
        p.xf.append(place((-6.9, 6.2, z), a)); p.box((0, 0, h / 2), (w - .08, dp - .10, h - .10), 'Paper', WHITE, .02); [p.box((0, 0, q), (w, dp, .07), 'Cloth', c, .02) for q in (.035, h - .035)]; p.box((0, -dp / 2 + .03, h / 2), (w, .08, h), 'Cloth', c, .03); p.box((-w * .30, -dp / 2 - .015, h / 2), (.10, .01, h * .9), 'Brass', GOLDC, .002); p.xf.pop(); z += h
    p.xf.append(place((0, 4.62, 0), 0)); p.box((0, .12, .15), (6.6, 1.55, .30), 'Plaster', BEIGE, .10); uvk = reg('keys'); p.grid((-3.1, -.56, .315), (6.2, 0, 0), (0, 1.32, .0), 1, 1, 'WordPrint', (1, 1, 1), uvk[2:], uvk[:2]); p.xf.pop()
    p.lathe((11.6, 6.4, 0), [(0, 0), (.80, 0), (1.05, 1.3), (1.15, 1.36), (1.12, 1.6), (.98, 1.6), (.95, 1.3), (0, 1.3)], 'Plain', (.82, .40, .26), 24)
    rnd = random.Random(5)
    for k in range(13):
        a = k * 2.4; L = rnd.uniform(1.5, 2.8); q = place((11.6, 6.4, 1.3), a); p.xf.append(q); n = 7; v = []
        for i in range(n): t = i / (n - 1); w = .30 * math.sin(PI * min(1, t * .92 + .08)); r = .15 + L * .55 * t; h = L * math.sin(t * 1.9) * .85; v += [(r, -w, h), (r, w, h)]
        p.add(v, [[2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1] for i in range(n - 1)], [[(0, 0)] * 4] * (n - 1), 'Plain', rnd.choice(((.16, .48, .28), (.24, .58, .32), (.12, .40, .28)))); p.xf.pop()
    still(p)
    # the monitor of the building, on its own foot
    c = Mesh('Crt', (0, 8.0, 0)); b = BEIGE; X, Y = 0, 7.4
    c.box((0, Y + .8, .28), (4.6, 3.4, .56), 'Plaster', cl(b, .74), .16); c.box((0, Y + .8, .85), (2.6, 2.2, .8), 'Plaster', cl(b, .6), .16); T = Matrix.Rotation(-.16, 3, 'X'); c.xf.append(lambda q: Vector((0, Y, 1.05)) + T @ Vector(q))
    c.box((0, .55, 3.3), (8.6, 2.2, 6.3), 'Plaster', b, .50); c.box((0, 2.3, 3.2), (7.0, 2.6, 5.1), 'Plaster', cl(b, .9), .60); c.box((0, -.52, 3.55), (7.3, .16, 5.1), 'Plain', INKC, .26); [c.lathe((2.3 + k * .52, -.56, .62), [(0, 0), (.16, 0), (.16, .10), (.10, .14), (0, .14)], 'Shiny', q, 14, (0, -1, 0)) for k, q in enumerate((REDC, YEL, (.20, .78, .40)))]; c.box((-2.6, -.57, .62), (1.8, .06, .32), 'Brass', GOLDC, .02)
    [c.box((q * 2.6, .6, 6.55), (.5, .5, .2), 'Plaster', cl(b, .8), .05) for q in S]; [c.tube([(q * .5, .8, 6.4), (q * 1.9, .9, 8.1)], .07, 'Steel', STEELC, 8) for q in S]; [c.ball((q * 1.9, .9, 8.2), .22, 'Shiny', (1, .34, .26), 12) for q in S]
    c.xf.pop(); still(c)
    for k in range(4):
        f = Mesh(f'Crt_Face{k}'); u = reg(f'face{k}'); f.xf.append(lambda q: Vector((0, Y, 1.05)) + T @ Vector(q)); f.grid((-3.4, -.62, 1.22), (6.8, 0, 0), (0, 0, 4.66), 10, 8, 'WordGlow', (1, 1, 1), u[2:], u[:2], lambda q, a, h: (q[0], q[1] - .24 * (1 - (2 * a - 1) ** 2) * (1 - (2 * h - 1) ** 2), q[2])); f.xf.pop(); still(f, True)
    # the server room behind the desk
    r = Mesh('Room'); Y1 = 13.2; FL = -9.0
    r.box((0, 4, FL - .1), (60, 44, .2), 'Vinyl', (.86, .84, .78), .01, den=.22); r.box((0, Y1 + 3.0, FL + 12), (60, .4, 24), 'Plaster', (.93, .87, .72), .02, den=.1); r.box((0, Y1 + 2.72, FL + 4.6), (60, .3, 9.2), 'Paint', (.16, .46, .46), .04, den=.1); r.box((0, Y1 + 2.6, FL + 9.3), (60, .4, .36), 'Wood', WOODL, .06)
    for q in S: r.box((q * 24, 2, FL + 12), (.4, 30, 24), 'Plaster', (.90, .84, .70), .02, den=.1); r.box((q * 23.75, 2, FL + 4.6), (.3, 30, 9.2), 'Paint', (.14, .42, .43), .04, den=.1)
    for k, x in enumerate((-17.2, -12.9, -8.6, 8.6, 12.9, 17.2)): r.xf.append(lambda q: Vector(q) + Vector((0, 0, FL))); tallrack(r, x, Y1 - .4 + .3 * (k % 2), 4.0, (15.2, 17.4, 16.2, 16.2, 17.6, 15.0)[k], ((.10, .32, .36), (.16, .22, .40), (.10, .32, .36))[k % 3], k); r.xf.pop()
    for k, (a, b_, h) in enumerate((((-17, Y1 + .8, 6.6), (-8, Y1 + .8, 7.4), 1.6), ((8, Y1 + .8, 7.4), (17, Y1 + .8, 6.4), 1.8), ((-8.6, Y1 + .6, 7.2), (8.6, Y1 + .6, 7.2), 1.1))):
        a, b_ = Vector(a), Vector(b_)
        for j, c_ in enumerate((INKC, (.10, .66, .62), (.80, .30, .22))): r.tube([a.lerp(b_, t) + Vector((0, -.10 * j, .16 * j - (h + .22 * j) * 4 * t * (1 - t))) for t in np.linspace(0, 1, 22)], .10, 'Rubber', c_, 7)
    decal(r, 'front', (0, Y1 + 2.4, 11.2), 13.2, 2.05, 'banner'); r.box((0, Y1 + 2.62, 11.2), (13.7, .22, 2.5), 'Wood', WOODD, .06)
    decal(r, 'front', (-5.2, Y1 + 2.5, 8.4), 2.7, 3.6, 'poster0'); decal(r, 'front', (5.2, Y1 + 2.5, 8.4), 2.7, 3.6, 'poster1'); decal(r, 'left', (23.5, 5.6, 6.0), 3.6, 4.8, 'poster2')
    u = reg('clock'); q0 = (21.6, Y1 + 2.4, 10.5); r.lathe((-9.6, Y1 + 2.7, 10.4), [(0, .0), (1.35, 0), (1.45, .10), (1.35, .22), (1.22, .22)], 'Wood', WOODD, 32, (0, -1, 0)); m_ = 28; r.add([(-9.6 + 1.24 * math.cos(2 * PI * i / m_), Y1 + 2.45, 10.4 + 1.24 * math.sin(2 * PI * i / m_)) for i in range(m_)], [list(range(m_))], [[(u[0] + u[2] * (.5 + .49 * math.cos(2 * PI * i / m_)), u[1] + u[3] * (.5 + .49 * math.sin(2 * PI * i / m_))) for i in range(m_)]], 'WordPrint', (1, 1, 1))
    r.tube([(-9.6, Y1 + 2.40, 10.4), (-9.55, Y1 + 2.40, 11.3)], .05, 'Plain', INKC, 6); r.tube([(-9.6, Y1 + 2.38, 10.4), (-9.0, Y1 + 2.38, 10.7)], .06, 'Plain', INKC, 6)
    # a tall window on the left with the campus sky behind it
    for y in (-3.5, 3.0): r.box((-23.6, y + 2.6, 4.0), (.3, 5.6, 11.0), 'Wood', WHITE, .08); r.box((-23.42, y + 2.6, 4.0), (.10, 5.0, 10.4), 'Glow', (.62, .86, .96), .02); r.box((-23.34, y + 2.6, 4.0), (.14, .22, 10.4), 'Wood', WHITE, .03); [r.box((-23.34, y + 2.6, z), (.14, 5.0, .22), 'Wood', WHITE, .03) for z in (1.6, 6.2)]
    still(r)

if __name__ == '__main__':
    what = sys.argv[sys.argv.index('--') + 1]
    if what == 'things': [f() for f in (tiles, fogs, faces, door, box_, marks, racks, tools)]; finish('Words')
    else: room(); finish('WordRoom')
