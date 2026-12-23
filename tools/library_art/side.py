# Level 16: the street outside the side gate, built from exactly the blocks of side_map.py (Side.fbx) and its moving pieces (SideBits.fbx).
# blender -b -P side.py -- street|bits
# Blender x right, y forward, z up = level (x, z, y). Every solid thing is a box whose front (small z) is printed, whose back is raw cardboard and whose edges carry
# a navy line, so its silhouette in the flat view is its collision box. Everything without a navy frame is scenery.
import sys, math, random
sys.path.insert(0, '.')
from kit import *
from side_print import uv
from side_map import BLOCKS, fog, WHEEL

NAVY = (.125, .172, .36); WHITE = (1, .99, .96); CREAM_ = (1, .96, .87); CORAL = (.95, .41, .30); DCOR = (.78, .27, .20); MUST = (.98, .74, .22); TEAL_ = (.09, .63, .59); DTEAL = (.05, .44, .45); SKY = (.43, .77, .91); PINK = (.98, .64, .70); MINT = (.67, .90, .81); KRAFT = (.84, .67, .47); ONE = (1, 1, 1)
rnd = random.Random(16)
for n_ in ('FoldPrint2', 'FoldHint2', 'FoldRoom', 'FoldGlow', 'FoldLamp', 'FoldCloth'): MATS[n_] = bpy.data.materials.new('Lib' + n_); MI.append(n_)   # materials only level 16 needs


def quad(m, pts, uvs, mat, col):
    if getattr(uvs, 'two', False) and mat == 'FoldPrint': mat = 'FoldPrint2'
    m.add([Vector(p) for p in pts], [[0, 1, 2, 3]], [uvs], mat, col)
class Cut(list): pass                              # a rectangle of the printed atlas
def cut(name, a=0, b=1, c=0, d=1): u, v, du, dv = uv(name); q = Cut([(u + du * a, v + dv * c), (u + du * b, v + dv * c), (u + du * b, v + dv * d), (u + du * a, v + dv * d)]); q.two = name[0] == '2'; return q
def front(m, x0, x1, y0, y1, z, uvs, mat='FoldPrint', col=ONE): quad(m, [(x0, z, y0), (x1, z, y0), (x1, z, y1), (x0, z, y1)], uvs, mat, col)
def back(m, x0, x1, y0, y1, z, uvs, mat='FoldBack', col=ONE): quad(m, [(x1, z, y0), (x0, z, y0), (x0, z, y1), (x1, z, y1)], uvs, mat, col)
def top(m, x0, x1, z0, z1, y, uvs, mat='FoldPrint', col=ONE): quad(m, [(x0, z0, y), (x1, z0, y), (x1, z1, y), (x0, z1, y)], uvs, mat, col)
def under(m, x0, x1, z0, z1, y, uvs, mat='FoldBack', col=ONE): quad(m, [(x0, z1, y), (x1, z1, y), (x1, z0, y), (x0, z0, y)], uvs, mat, col)
def left(m, z0, z1, y0, y1, x, uvs, mat=None, col=None): p = isinstance(uvs, Cut); quad(m, [(x, z1, y0), (x, z0, y0), (x, z0, y1), (x, z1, y1)], uvs, mat or ('FoldPrint' if p else 'FoldCorr'), col or (ONE if p else KRAFT))
def right(m, z0, z1, y0, y1, x, uvs, mat=None, col=None): p = isinstance(uvs, Cut); quad(m, [(x, z0, y0), (x, z1, y0), (x, z1, y1), (x, z0, y1)], uvs, mat or ('FoldPrint' if p else 'FoldCorr'), col or (ONE if p else KRAFT))
def tile(a0, a1, b0, b1, s): return [(a0 / s, b0 / s), (a1 / s, b0 / s), (a1 / s, b1 / s), (a0 / s, b1 / s)]


def lines(m, x0, x1, y0, y1, z0, z1, w=.065, col=NAVY, mat='FoldLine'):
    """a navy line along all twelve edges, drawn on every face"""
    e = .006
    def strips(a0, a1, b0, b1, put):
        k = min(w, (a1 - a0) * .24); h = min(w, (b1 - b0) * .24)
        for p in ((a0, a1, b0, b0 + h), (a0, a1, b1 - h, b1), (a0, a0 + k, b0 + h, b1 - h), (a1 - k, a1, b0 + h, b1 - h)): put(*p)
    U = [(0, 0)] * 4
    strips(x0, x1, y0, y1, lambda a, b, c, d: front(m, a, b, c, d, z0 - e, U, mat, col)); strips(x0, x1, y0, y1, lambda a, b, c, d: back(m, a, b, c, d, z1 + e, U, mat, col))
    strips(x0, x1, z0, z1, lambda a, b, c, d: top(m, a, b, c, d, y1 + e, U, mat, col))
    strips(z0, z1, y0, y1, lambda a, b, c, d: left(m, a, b, c, d, x0 - e, U, mat, col)); strips(z0, z1, y0, y1, lambda a, b, c, d: right(m, a, b, c, d, x1 + e, U, mat, col))


def plain(m, x0, x1, y0, y1, z0, z1, col, mat='FoldPaint', skip=''):
    """a box in one colour"""
    U = [(0, 0)] * 4
    if 'f' not in skip: front(m, x0, x1, y0, y1, z0, U, mat, col)
    if 'b' not in skip: back(m, x0, x1, y0, y1, z1, U, mat, col)
    if 't' not in skip: top(m, x0, x1, z0, z1, y1, U, mat, tuple(min(1, c * 1.06) for c in col))
    if 'u' not in skip: under(m, x0, x1, z0, z1, y0, U, mat, tuple(c * .8 for c in col))
    if 'l' not in skip: left(m, z0, z1, y0, y1, x0, U, mat, tuple(c * .96 for c in col))
    if 'r' not in skip: right(m, z0, z1, y0, y1, x1, U, mat, tuple(c * .9 for c in col))


MOVES = ('swing', 'shutter', 'shadow', 'cat', 'spring', 'push', 'plank', 'lock')   # these are pieces of their own, see bits() and side_pages.py
PAGE = dict(Page1=((.05, .44, .45), 'page1'), Page2=((.09, .63, .59), 'page2'), Page3=(NAVY, 'page3'), Page4=((.20, .275, .51), 'page4'), Page5=(CORAL, 'page5'))
def block(m, b, dx=0, dy=0, dz=0):
    x0, x1, y0, y1, z0, z1 = b['x0'] - dx, b['x1'] - dx, b['y0'] - dy, b['y1'] - dy, b['z0'] - dz, b['z1'] - dz; L_ = b['look']; W, H, D = x1 - x0, y1 - y0, z1 - z0; E = tile
    if L_ == 'strut':  # the little easel that keeps a card standing
        m.add([(x0, z0, y0), (x0, z1, y0), (x0, z0, y1), (x1, z0, y0), (x1, z1, y0), (x1, z0, y1)], [[0, 2, 1], [3, 4, 5], [1, 2, 5, 4]], [[(0, 0)] * 3, [(0, 0)] * 3, [(0, 0)] * 4], 'FoldCorr', KRAFT); return
    if L_ == 'wall':  # walls across the street wear their own ink: once you are past them they step out of the camera's way
        lines(m, x0, x1, y0, y1, z0, z1, mat='FoldWall'); front(m, x0, x1, y0, y1, z0, E(x0, x1, y0, y1, 4), 'FoldBrick'); left(m, z0, z1, y0, y1, x0, E(-z1, -z0, y0, y1, 4), 'FoldBrick', ONE); right(m, z0, z1, y0, y1, x1, E(z0, z1, y0, y1, 4), 'FoldBrick', ONE); back(m, x0, x1, y0, y1, z1, E(x0, x1, y0, y1, 4), 'FoldBrick'); under(m, x0, x1, z0, z1, y0, E(x0, x1, z0, z1, 4), 'FoldBrick'); top(m, x0, x1, z0, z1, y1, [(0, 0)] * 4, 'FoldWall', CREAM_)
        if W > 2: U = [(0, 0)] * 4; lines(m, x0, x1, y1 - .42, y1, z0 - .002, z1 + .002, mat='FoldWall'); front(m, x0, x1, y1 - .42, y1, z0 - .004, U, 'FoldWall', CREAM_); left(m, z0, z1, y1 - .42, y1, x0 - .004, U, 'FoldWall', CREAM_)
        return
    lines(m, x0, x1, y0, y1, z0, z1)
    left(m, z0, z1, y0, y1, x0, E(z0, z1, y0, y1, 1.2)); right(m, z0, z1, y0, y1, x1, E(z0, z1, y0, y1, 1.2)); back(m, x0, x1, y0, y1, z1, E(-x1, -x0, y0, y1, 8)); under(m, x0, x1, z0, z1, y0, E(x0, x1, z0, z1, 8))
    if L_ == 'ground':
        q = min(7, H); front(m, x0, x1, y1 - q, y1, z0, [(x0 / 8, 1 - q / 7), (x1 / 8, 1 - q / 7), (x1 / 8, 1), (x0 / 8, 1)], 'FoldEarth'); top(m, x0, x1, z0, z1, y1, E(x0, x1, z0, z1, 4), 'FoldTop')
        if b['name'] == 'Yard': left(m, z0, z1, y1 - q, y1, x0 - .003, Cut([(z0 / 8, 1 - q / 7), (z1 / 8, 1 - q / 7), (z1 / 8, 1), (z0 / 8, 1)]), 'FoldEarth')   # this page is also read from the side
        for z in (z0 + .16, z1 - .16):
            if D > 3: top(m, x0, x1, z - .10, z + .10, y1 + .004, [(0, 0)] * 4, 'FoldPaint', CORAL)  # the red kerb line of a no-parking street
    elif L_ in ('ruler', 'pencil', 'eraser'):
        k = {'ruler': 7.6, 'pencil': 7.6, 'eraser': 5.2}[L_]; front(m, x0, x1, y0, y1, z0, cut(L_)); top(m, x0, x1, z0, z1, y1, cut(L_ + 'top'))
        left(m, z0, z1, y0, y1, x0 - .003, [(0, 0)] * 4, 'FoldPaint', dict(ruler=MUST, pencil=PINK, eraser=WHITE)[L_]); lines(m, x0 - .003, x0, y0, y1, z0, z1)
    elif L_ == 'card':
        n = b['name']
        if n in PAGE: c, p = PAGE[n]; front(m, x0, x1, -1 - dy, y1, z0, cut(p)); front(m, x0, x1, y0, -1 - dy, z0, [(0, 0)] * 4, 'FoldPaint', c)
        else: front(m, x0, x1, y0, y1, z0, cut({'StallA': '2stall', 'Ad1': '2adA', 'Ad2': '2adB', 'NookCard': '2nook'}.get(n) or 'shop' + n[-1]))
        top(m, x0, x1, z0, z1, y1, E(x0, x1, z0, z1, 1.2), 'FoldCorr', KRAFT)
    elif L_ == 'house':
        front(m, x0, x1, y0, y1, z0, cut('house', 0, 1, 0, 1)); top(m, x0, x1, z0, z1, y1, [(0, 0)] * 4, 'FoldPaint', CREAM_); left(m, z0, z1, y0, y1, x0 - .003, cut('stripe')); right(m, z0, z1, y0, y1, x1 + .003, cut('stripe'))
    elif L_ == 'roof': front(m, x0, x1, y0, y1, z0, cut('roof', 0, 1, .45, 1)); top(m, x0, x1, z0, z1, y1, cut('roof'))
    elif L_ == 'desk': front(m, x0, x1, y0, y1, z0, cut('desk')); left(m, z0, z1, y0, y1, x0 - .003, cut('desk', .1, .9)); right(m, z0, z1, y0, y1, x1 + .003, cut('desk', .1, .9)); top(m, x0, x1, z0, z1, y1, [(0, 0)] * 4, 'FoldPaint', (.98, .78, .51))
    elif L_ == 'shelf': front(m, x0, x1, y0, y1, z0, cut('shelf')); top(m, x0, x1, z0, z1, y1, [(0, 0)] * 4, 'FoldPaint', (.98, .78, .51))
    elif L_ == 'cart': front(m, x0, x1, y0, y1, z0, cut('cart', 0, 1, 0, 1)); left(m, z0, z1, y0, y1, x0 - .003, cut('cart', 0, .5)); top(m, x0, x1, z0, z1, y1, cut('awning'))
    elif L_ == 'awning': front(m, x0, x1, y0, y1, z0, cut('awning')); top(m, x0, x1, z0, z1, y1, cut('awning')); left(m, z0, z1, y0, y1, x0 - .003, cut('awning'))
    elif L_ == 'planter':
        front(m, x0, x1, y0, y1, z0, [(0, 0)] * 4, 'FoldPaint', DTEAL); left(m, z0, z1, y0, y1, x0 - .003, [(0, 0)] * 4, 'FoldPaint', TEAL_); right(m, z0, z1, y0, y1, x1 + .003, [(0, 0)] * 4, 'FoldPaint', DTEAL); top(m, x0, x1, z0, z1, y1, [(0, 0)] * 4, 'FoldPaint', (.36, .74, .52))
        for k in range(9):
            z = z0 + .55 + k * (D - 1.1) / 8; c = (CORAL, MUST, PINK, WHITE)[k % 4]
            for a in (0, 1): left(m, z - .16, z + .16, y0 + .28, y0 + .60, x0 - .008 - .003 * a, [(0, 0)] * 4, 'FoldPaint', (c, MUST)[0]) if a == 0 else left(m, z - .06, z + .06, y0 + .38, y0 + .50, x0 - .016, [(0, 0)] * 4, 'FoldPaint', NAVY)
        front(m, x0 + .45, x1 - .45, y0 + .24, y0 + .66, z0 - .008, [(0, 0)] * 4, 'FoldPaint', CORAL)
    elif L_ == 'pole':
        for k in range(12): y = y0 + k * 1.5; front(m, x0, x1, y, y + 1.5, z0, cut('pole')); left(m, z0, z1, y, y + 1.5, x0 - .003, cut('pole')); right(m, z0, z1, y, y + 1.5, x1 + .003, cut('pole'))
        front(m, x0 + .05, x1 - .05, .9, 1.63, z0 - .012, cut('post1')); front(m, x0 + .05, x1 - .05, 1.85, 2.55, z0 - .012, cut('post2')); left(m, z0 + .05, z1 - .05, 1.2, 1.95, x0 - .012, cut('post2'), 'FoldPrint', ONE)
        for k in range(6): front(m, x0, x1, -.2 + k * .16, -.12 + k * .16, z0 - .01, [(0, 0)] * 4, 'FoldPaint', (NAVY, MUST)[k % 2]); left(m, z0, z1, -.2 + k * .16, -.12 + k * .16, x0 - .01, [(0, 0)] * 4, 'FoldPaint', (NAVY, MUST)[k % 2])
    elif L_ == 'signboard': front(m, x0, x1, y0, y1, z0, cut('sign')); top(m, x0, x1, z0, z1, y1, [(0, 0)] * 4, 'FoldPaint', MUST)
    elif L_ == 'crate': front(m, x0, x1, y0, y1, z0, cut('2crate')); left(m, z0, z1, y0, y1, x0 - .003, cut('2crate')); right(m, z0, z1, y0, y1, x1 + .003, cut('2crate')); top(m, x0, x1, z0, z1, y1, cut('2crate'))
    elif L_ == 'aircon':
        n = max(1, round(D / 1.85)); front(m, x0, x1, y0, y1, z0, cut('2aircon')); top(m, x0, x1, z0, z1, y1, [(0, 0)] * 4, 'FoldPaint', WHITE)
        for k in range(n): a, c = z0 + D * k / n, z0 + D * (k + 1) / n; left(m, a, c, y0, y1, x0 - .003, cut('2aircon')); right(m, a, c, y0, y1, x1 + .003, cut('2aircon')); lines(m, x0 - .004, x1 + .004, y0, y1, a, c)
    elif L_ == 'deck': n = max(1, round(W / 4.8)); [front(m, x0 + W * k / n, x0 + W * (k + 1) / n, y0, y1, z0, cut('2deckf')) for k in range(n)]; top(m, x0, x1, z0, z1, y1, E(x0, x1, z0, z1, 4), 'FoldTop'); q = max(1, round(D / 4.8)); [left(m, z0 + D * k / q, z0 + D * (k + 1) / q, y0, y1, x0 - .003, cut('2deckf')) for k in range(q)]
    elif L_ == 'track':
        n = max(1, round(W / 7.7)); [front(m, x0 + W * k / n, x0 + W * (k + 1) / n, y0, y1, z0, cut('2trackf')) for k in range(n)]; left(m, z0, z1, y0, y1, x0 - .003, cut('2trackf', 0, .3)); wide = D > 3
        if wide: top(m, x0, x1, z0, z1, y1, E(x0, x1, z0, z1, 4), 'FoldTop')
        for a in ((z0 + .15, z1 - .15),) if not wide else ((-4.45, -3.15), (3.15, 4.45)): [top(m, x0 + W * k / n, x0 + W * (k + 1) / n, a[0], a[1], y1 + .003 * wide, cut('2trackt')) for k in range(n)]
    elif L_ == 'rooftop':
        name = b['name']; big = W > 9; pr = '2tank' if name == 'Tank' else '2facadeB' if big and int(x0) % 2 else '2facade'; w = 3 if name == 'Tank' else 5; h = 7.6 if name == 'Tank' else 8 if pr == '2facade' else 8; n = max(1, round(W / w)); d = max(1, round(D / w))
        rows = [(max(y0, y1 - h * (j + 1)), y1 - h * j) for j in range(int(H / h) + 1) if y1 - h * j > y0 + .01]
        for a, c in rows:
            f = 1 - (c - a) / h
            for k in range(n): front(m, x0 + W * k / n, x0 + W * (k + 1) / n, a, c, z0, cut(pr, 0, 1, f, 1)); back(m, x0 + W * k / n, x0 + W * (k + 1) / n, a, c, z1 + .003, cut(pr, 0, 1, f, 1), 'FoldPrint2')
            for k in range(d): left(m, z0 + D * k / d, z0 + D * (k + 1) / d, a, c, x0 - .003, cut(pr, 0, 1, f, 1)); right(m, z0 + D * k / d, z0 + D * (k + 1) / d, a, c, x1 + .003, cut(pr, 0, 1, f, 1))
        top(m, x0, x1, z0, z1, y1, E(x0, x1, z0, z1, 4), 'FoldTop')
        for a, c, e, g in ((x0, x1, z0, z0 + .22), (x0, x1, z1 - .22, z1)): top(m, a, c, e, g, y1 + .004, [(0, 0)] * 4, 'FoldPaint', CORAL)
    elif L_ == 'wash': n = max(1, round(W / (2.9 if b['name'] == 'WashA' else 2.4))); front(m, x0, x1, y0, y1, z0 - .002, cut('2' + 'wash' + b['name'][-1])); back(m, x0, x1, y0, y1, z1 + .002, cut('2' + 'wash' + b['name'][-1]), 'FoldPrint2')
    elif L_ == 'swing': front(m, x0, x1, y0, y1, z0, cut('swing', 0, 1, 0, 1)); top(m, x0, x1, z0, z1, y1, cut('swing', 0, 1, 0, .7)); left(m, z0, z1, y0, y1, x0 - .003, cut('swing', 0, .5))
    elif L_ == 'shutter': left(m, z0, z1, y0, y1, x0 - .003, cut('shutter')); front(m, x0, x1, y0, y1, z0, [(0, 0)] * 4, 'FoldPaint', (.77, .81, .85)); right(m, z0, z1, y0, y1, x1 + .003, cut('shutter'))


def threads(m, x0, x1, y, z, h=16, mat='FoldDecor'):
    for x in (x0, x1): m.tube([(x, z, y), (x, z, y + h)], .018, mat, (.42, .48, .62), 4, False)


# ---------------------------------------------------------------- scenery: folded carton houses, water tanks, trees, lamps, clouds
PASTEL = [(.98, .80, .55), (.96, .66, .58), (.66, .86, .84), (.98, .90, .72), (.74, .84, .95), (.97, .76, .78), (.80, .90, .72)]
def win(m, face, a, b, s, h, mat, lit):
    U = [(0, 0)] * 4; face(a - .10, a + s + .10, b - .10, b + h + .10, .02, NAVY); face(a, a + s, b, b + h, .035, lit); face(a, a + s, b + h * .46, b + h * .52, .045, WHITE); face(a + s * .46, a + s * .54, b, b + h, .045, WHITE)
def carton(m, x, z, w, d, h, col, mat, seed, y0=-7, face=-1, bare=False):
    """a house folded from one sheet; face -1 looks at the flat view, +1 looks the other way"""
    r = random.Random(seed); U = [(0, 0)] * 4; x1, z1 = x + w, z + d; dark = tuple(c * .86 for c in col); plain(m, x, x1, y0, h, z, z1, col, mat, 'u')
    f = (lambda a, b, c, e, o, k: front(m, a, b, c, e, z - o, U, mat, k)) if face < 0 else (lambda a, b, c, e, o, k: back(m, a, b, c, e, z1 + o, U, mat, k)); s = lambda a, b, c, e, o, k: left(m, a, b, c, e, x - o, U, mat, k)
    glass = lambda: r.choice(((.60, .86, .93), (.55, .80, .90), (1, .88, .56), (.68, .90, .88)))
    for fl in range(int((h - 1.2) // 2.6)):
        y = 1.3 + fl * 2.6; n = max(1, int((w - .6) // 1.9)); st = w / n
        for i in range(n):
            if y + 1.4 < h and r.random() < .9: win(m, f, x + st * (i + .5) - .5, y, 1.0, 1.25, mat, glass())
        k = max(1, int((d - .6) // 2.0)); sd = d / k
        for i in range(k):
            if y + 1.4 < h: win(m, s, z + sd * (i + .5) - .5, y, 1.0, 1.25, mat, glass())
        f(x, x1, y - .62, y - .50, .03, dark); s(z, z1, y - .62, y - .50, .03, dark)
    if bare: return                              # something stands on this roof
    kind = r.randrange(3)
    if kind == 0:  # stainless water tank on legs, the crown of every Taiwanese roof
        cx, cz = x + w * r.uniform(.3, .7), z + d * .5
        for a in (-1, 1): plain(m, cx + a * .5 - .06, cx + a * .5 + .06, h, h + .8, cz - .5, cz + .5, NAVY, mat)
        m.lathe((cx, cz, h + .8), [(0, 0), (.78, 0), (.78, 1.3), (.60, 1.55), (.18, 1.62), (0, 1.62)], mat, (.86, .91, .94), 14); m.lathe((cx, cz, h + 1.3), [(.80, 0), (.80, .12)], mat, SKY, 14)
    elif kind == 1:  # tin roof room
        c = r.choice((DCOR, TEAL_, (.30, .50, .74))); a, b = x + w * .15, x1 - w * .1; m.add([(a, z + .3, h), (b, z + .3, h), (b, z1 - .3, h), (a, z1 - .3, h), (a, z + d / 2, h + 1.7), (b, z + d / 2, h + 1.7)], [[0, 1, 5, 4], [2, 3, 4, 5], [1, 2, 5], [3, 0, 4]], [[(0, 0)] * 4, [(0, 0)] * 4, [(0, 0)] * 3, [(0, 0)] * 3], mat, c)
    else:
        f(x, x1, h - .45, h, .05, WHITE); s(z, z1, h - .45, h, .05, WHITE)
        for i in range(int(w / .5) + 1): plain(m, x + i * .5 - .03, x + i * .5 + .03, h, h + .7, z + .1, z + .16, NAVY, mat)
        plain(m, x, x1, h + .64, h + .72, z + .08, z + .18, NAVY, mat)
    if r.random() < .75 and h > 5:  # a sign that sticks out over the street
        c = r.choice((CORAL, MUST, TEAL_, PINK, WHITE)); sx = x + r.choice((.2, w - .55)); a, b = (z - 1.0, z) if face < 0 else (z1, z1 + 1.0); y = r.uniform(2.4, max(2.5, h - 3.4)); plain(m, sx, sx + .3, y, y + 2.7, a, b, c, mat); [left(m, a + .2, b - .2, y + .3 + k * .8, y + .8 + k * .8, sx - .02, U, mat, NAVY if c != NAVY else WHITE) for k in range(3)]


def tree(m, x, z, y, h, r, col, mat):
    plain(m, x - .12, x + .12, y, y + h, z - .12, z + .12, (.62, .42, .32), mat); lite = tuple(min(1, c * 1.18) for c in col); dk = tuple(c * .82 for c in col); c0 = y + h + r * .55
    for q in (0, 1):
        for k, (s_, c) in enumerate(((1, col), (.72, lite), (.40, col))):
            n = 20; e = .015 * k; ring = [(math.cos(2 * PI * i / n) * r * s_, c0 + math.sin(2 * PI * i / n) * r * s_ * 1.12) for i in range(n)]
            for side in (-1, 1): m.add([(x + a, z + side * e, b) if q == 0 else (x + side * e, z + a, b) for a, b in ring], [list(range(n))], [[(0, 0)] * n], mat, c if q == 0 else tuple(v * .94 for v in c))
def lamp(m, x, z, y, mat, way): m.tube([(x, z, y), (x, z, y + 5.2), (x, z + way * .5, y + 5.7), (x, z + way * 1.5, y + 5.8)], .07, mat, NAVY, 6); m.box((x, z + way * 1.6, y + 5.72), (.34, .8, .16), mat, MUST, .04)
def hedge(m, x0, x1, z, y, mat, col):
    n = max(2, int((x1 - x0) / .8)); s = (x1 - x0) / n
    for i in range(n): c = col if i % 2 else tuple(v * .9 for v in col); k = 9; cx = x0 + (i + .5) * s; r = s * .62; m.add([(cx - r, z, y - 1)] + [(cx - r * math.cos(PI * j / k), z, y + .5 + r * math.sin(PI * j / k)) for j in range(k + 1)] + [(cx + r, z, y - 1)], [list(range(k + 3))], [[(0, 0)] * (k + 3)], mat, c)
def cloud(m, x, y, z, s, seed, mat='FoldFar'):
    r = random.Random(seed); n = r.randint(3, 5); pts = [(x - s * n * .55, y)]
    cs = [(x + (i - (n - 1) / 2) * s, s * (.62 + .34 * math.sin(PI * (i + .5) / n) + r.uniform(-.06, .06))) for i in range(n)]
    for i, (cx, rr) in enumerate(cs):
        for j in range(9):
            a = PI - PI * j / 8; px, py = cx + rr * math.cos(a), y + rr * 1.15 * math.sin(a)
            if px > pts[-1][0] + .02: pts.append((px, py))
    pts.append((cs[-1][0] + cs[-1][1] + .1, y)); k = len(pts)
    for dz, dy, c in ((0, 0, WHITE), (.6, -.35, (.80, .93, .95))): m.add([(a, z + dz, b + dy) for a, b in pts], [list(range(k))], [[(0, 0)] * k], mat, c)
    for q in (-.5, .5): m.tube([(x + q * s, z, y + s * .5), (x + q * s, z, y + 40)], .02, mat, (.62, .74, .80), 3, False)


def street():
    parts = {}
    def sec(x): return next((i for i, e in enumerate((27, 48, 71, 109, 145, 164)) if x < e), 6)
    for b in BLOCKS:
        if b['look'] in MOVES: continue
        k = sec((b['x0'] + b['x1']) / 2); m = parts.setdefault(k, Mesh(f'Street{k}')); block(m, b)
        if b['look'] in ('shelf', 'roof', 'signboard') or b['name'] in ('High', 'Lid', 'Low', 'Islet'): threads(m, b['x0'] + .3, b['x1'] - .3, b['y1'], (b['z0'] + b['z1']) / 2)
    for m in parts.values(): m.build()['flat'] = True
    # a broken arrow: five strips at five depths that only read as an arrow in the flat view
    m = Mesh('Hints')
    for x, y, w in ((73.6, 4.6, 4.6), (151.2, 4.7, 4.4)):
        for i, z in enumerate((8, 12.5, 6.5, 11, 5)): a, b = i / 5, (i + 1) / 5; front(m, x + w * a, x + w * b, y, y + w / 2, z, cut('arrow', a, b), 'FoldHint'); back(m, x + w * a, x + w * b, y, y + w / 2, z + .04, [(0, 0)] * 4, 'FoldCard'); m.tube([(x + w * (a + b) / 2, z + .02, y + w / 2), (x + w * (a + b) / 2, z + .02, y + 18)], .015, 'FoldDecor', (.42, .48, .62), 3, False)
    front(m, 5.6, 7.6, 1.2, 2.55, 6.4, cut('notice'), 'FoldHint'); back(m, 5.6, 7.6, 1.2, 2.55, 6.45, [(0, 0)] * 4, 'FoldCard'); plain(m, 6.5, 6.7, -4, 1.2, 6.45, 6.6, NAVY, 'FoldDecor'); front(m, -1.4, 1.6, 1.5, 4.5, 6.6, cut('route'), 'FoldHint'); back(m, -1.4, 1.6, 1.5, 4.5, 6.65, [(0, 0)] * 4, 'FoldCard'); [plain(m, q, q + .16, -4, 1.5, 6.65, 6.8, NAVY, 'FoldDecor') for q in (-1.2, 1.24)]; m.build()['flat'] = True
    # the row across the street
    far = [Mesh(f'Far{k}') for k in range(4)]; r = random.Random(4); x = -26; k = 0
    while x < 214:
        w = r.choice((5.2, 6.4, 7.2, 8.4)); h = r.uniform(5.5, 11.5); z = 17.5 + r.uniform(0, 2.5); m = far[min(3, int((x + 26) / 60))]
        if 166 < x + w and x < 187: x += w + .3; k += 1; continue   # an empty lot: the last lid hangs here and has to be seen from both views
        if r.random() < .82 or 40 < x < 48: carton(m, x, z, w, r.uniform(5, 7), h, PASTEL[k % 7], 'FoldDecor', k + 40)
        else: [tree(m, x + 1.2 + i * 2.1, z + 1.5 * (i % 2), -3, 4.6 + i % 2, 1.7, ((.42, .76, .56), (.62, .82, .46), (.30, .68, .62))[i % 3], 'FoldDecor') for i in range(int(w / 2.1))]
        x += w + r.uniform(.3, 1.3); k += 1
    for x in range(-18, 200, 13):
        m = far[min(3, int((x + 26) / 60))]
        if not 28 < x < 47 and not 170 < x < 184: lamp(m, x, 15.2, -2.6 if x < 158 else -5, 'FoldDecor', -1); tree(m, x + 5, 14.2 + (x % 3), -3.6 if x < 158 else -7, 3.4 + (x % 4) * .5, 1.35, ((.42, .76, .56), (.62, .82, .46), (.98, .74, .42))[x % 3], 'FoldDecor')
    # skyline, hills and clouds
    r = random.Random(12); x = -60
    while x < 260: w = r.uniform(5, 11); h = r.uniform(9, 20); m = far[min(3, max(0, int((x + 26) / 60)))]; z = r.choice((38, 41, 44)); c = r.choice(((.74, .87, .90), (.82, .91, .88), (.70, .83, .90))); front(m, x, x + w, -8, h, z, [(0, 0)] * 4, 'FoldFar', c); left(m, z, z + 4, -8, h, x, [(0, 0)] * 4, 'FoldFar', tuple(v * .95 for v in c)); [front(m, x + .8 + i * 1.5, x + 1.5 + i * 1.5, j, j + 1, z - .1, [(0, 0)] * 4, 'FoldFar', (.92, .97, .95)) for i in range(int((w - 1) / 1.5)) for j in range(2, int(h) - 1, 3)]; x += w + r.uniform(-1, 3)
    for i in range(9): x = -50 + i * 36; h = r.uniform(15, 25); m = far[min(3, max(0, int((x + 26) / 60)))]; m.add([(x - 26, 58, -8), (x + 26, 58, -8), (x, 58, h)], [[0, 1, 2]], [[(0, 0)] * 3], 'FoldFar', (.62, .85, .78)); t = .30; m.add([(x - 26 * t, 57.8, h - (h + 8) * t), (x - 4, 57.8, h - (h + 8) * t + 1.6), (x + 1, 57.8, h - (h + 8) * t - .6), (x + 26 * t, 57.8, h - (h + 8) * t), (x, 57.8, h)], [[0, 1, 2, 3, 4]], [[(0, 0)] * 5], 'FoldFar', (.90, .97, .92))
    for i in range(26): x = -40 + i * 11 + r.uniform(-3, 3); cloud(far[min(3, max(0, int((x + 26) / 60)))], x, r.uniform(8.5, 17), r.choice((24, 30, 34, 48)), r.uniform(1.3, 2.6), i)
    # the campus behind the gate closes the street at its far end
    m = far[3]
    for i, (z, w, h) in enumerate(((-30, 12, 9), (-17, 10, 13), (-6, 16, 17), (11, 12, 12), (24, 14, 15), (39, 12, 9))): carton(m, 219 + (i % 2) * 4, z, 10, w, h, ((.96, .66, .52), (.98, .88, .70), (.95, .60, .48))[i % 3], 'FoldDecor', 90 + i)
    for i in range(12): tree(m, 214.5 + (i % 3), -28 + i * 6.3, -7, 5, 1.9, ((.42, .76, .56), (.62, .82, .46))[i % 2], 'FoldDecor')
    for m in far: m.build()['flat'] = True
    # the row on the near side: it folds down into the fog when the page turns flat
    m = Mesh('Front'); r = random.Random(21); x = -24; k = 0
    while x < 178:
        w = r.choice((5, 6.2, 7.4)); h = r.uniform(3.2, 6.4); d = r.uniform(4, 6)
        if r.random() < .66: carton(m, x, -17.5 - d - r.uniform(0, 2), w, d, h, PASTEL[(k * 3 + 2) % 7], 'FoldFront', k + 7, -7, 1)
        else: [tree(m, x + 1 + i * 2.2, -17.5 - (i % 2) * 1.6, -5, 4.2, 1.5, ((.42, .76, .56), (.98, .74, .42), (.62, .82, .46))[(i + k) % 3], 'FoldFront') for i in range(int(w / 2.2))]
        x += w + r.uniform(.5, 2.4); k += 1
    for x in range(-14, 178, 13): lamp(m, x + 4, -14.6, -3.4, 'FoldFront', 1)
    for x in range(-20, 170, 9): hedge(m, x, x + 5.6, -14.9 - (x % 2) * .4, -2.6, 'FoldFront', ((.42, .76, .56), (.30, .68, .62))[x % 2])
    m.build()['flat'] = True
    # purple sea: rows of scalloped card, like the waves of an old theatre
    m = Mesh('Sea'); z = -24.0; row = 0
    while z < 26:
        c = ((.60, .43, .85), (.65, .49, .89), (.55, .39, .80))[row % 3]; rim = tuple(min(1, v * 1.42 + .06) for v in c); s = 1.7; o = (row * .71) % s; xs = [-40 + i * .2125 * 2 for i in range(int(280 / .425) + 1)]; v, f, cs = [], [], []
        for x in xs: y = fog(x) + .34 * abs(math.sin(PI * (x + o) / s)) - .10 * (row % 2); v += [(x, z, y - 7), (x, z, y - .15), (x, z, y)]
        for i in range(len(xs) - 1): a = i * 3; f += [[a, a + 3, a + 4, a + 1], [a + 1, a + 4, a + 5, a + 2]]; cs += [c, rim]
        b = len(m.f); m.add(v, f, [[(0, 0)] * 4] * len(f), 'FoldSea', ONE)
        for i, q in enumerate(cs): m.c[b + i] = q
        z += 2.1; row += 1
    for i in range(56): a, b = -40 + i * 5, -35 + i * 5; quad(m, [(a, -25, fog(a) - .55), (b, -25, fog(b) - .55), (b, 27, fog(b) - .55), (a, 27, fog(a) - .55)], [(0, 0)] * 4, 'FoldSea', (.50, .34, .74))   # the water between the rows
    m.build()['flat'] = True


def cutout(m, pts, t, col, line=.07, mat='FoldPaint', z=0):
    """a paper shape with a navy rim: a bigger dark sheet between two coloured ones"""
    n = len(pts); cx, cy = sum(p[0] for p in pts) / n, sum(p[1] for p in pts) / n; g = grown(pts, line)
    for q, k in ((g, t * .7), (pts, t)):
        c = NAVY if q is g else col; mt = 'FoldLine' if q is g else mat
        m.add([(a, z - k, b) for a, b in q], [list(range(n))], [[(0, 0)] * n], mt, c); m.add([(a, z + k, b) for a, b in q[::-1]], [list(range(n))], [[(0, 0)] * n], mt, c)
        if q is g: m.add([(a, z - k, b) for a, b in q] + [(a, z + k, b) for a, b in q], [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)], [[(0, 0)] * 4] * n, 'FoldLine', NAVY)
def grown(P_, k):
    n = len(P_); area = sum(P_[i][0] * P_[(i + 1) % n][1] - P_[(i + 1) % n][0] * P_[i][1] for i in range(n)); s = 1 if area > 0 else -1; o = []
    for i in range(n):
        a, b, c = Vector(P_[i - 1]), Vector(P_[i]), Vector(P_[(i + 1) % n]); d0, d1 = (b - a).normalized(), (c - b).normalized(); n0, n1 = Vector((d0.y, -d0.x)) * s, Vector((d1.y, -d1.x)) * s; h = (n0 + n1); h = h / max(.55, h.dot(n0)) if h.length > 1e-4 else n0; o.append((b.x + h.x * k, b.y + h.y * k))
    return o
def star5(r, k=.48): return [((r if i % 2 == 0 else r * k) * math.sin(i * PI / 5), (r if i % 2 == 0 else r * k) * math.cos(i * PI / 5)) for i in range(10)]


def bits():
    def piece(name): return Mesh(name)
    def done(m): m.build()['flat'] = True
    for b in BLOCKS:
        if b['look'] in ('swing', 'shutter'):
            m = piece(b['name']); c = ((b['x0'] + b['x1']) / 2, b['y1'] if b['look'] == 'swing' else b['y1'], (b['z0'] + b['z1']) / 2); block(m, b, c[0], c[1], c[2])
            if b['look'] == 'swing': w = (b['x1'] - b['x0']) / 2 - .15; [threads(m, -w, w, 0, z, 18) for z in (-.8, .8)]
            done(m)
    m = piece('Wheel'); R = WHEEL['r']; n = 14; pts = []
    for i in range(n):
        for a, k in ((-.30, .88), (-.16, 1), (.16, 1), (.30, .88)): t = 2 * PI * (i + a) / n; pts.append((R * k * math.sin(t), R * k * math.cos(t)))
    cutout(m, pts, .03, (.38, .19, .61), .05); u, v, du, dv = uv('wheel'); k = 40; q = R * .86
    for s in (-1, 1): ring = [(q * math.sin(2 * PI * i / k), q * math.cos(2 * PI * i / k)) for i in range(k)][::-s]; m.add([(a, s * .036, b) for a, b in ring], [list(range(k))], [[(u + du * (.5 + a / q * .5 * -s), v + dv * (.5 + b / q * .5)) for a, b in ring]], 'FoldPrint', ONE)
    done(m)
    m = piece('Star'); cutout(m, star5(.30, .52), .05, MUST, .06); done(m)
    m = piece('Key'); ring = [(-.30 + .24 * math.cos(2 * PI * i / 20), .24 * math.sin(2 * PI * i / 20)) for i in range(20)]
    cutout(m, ring, .05, MUST, .06); cutout(m, [(-.10, -.06), (.17, -.06), (.17, -.24), (.27, -.24), (.27, -.06), (.44, -.06), (.44, -.20), (.54, -.20), (.54, .07), (-.10, .07)], .05, MUST, .06); hole = [(-.30 + .10 * math.cos(2 * PI * i / 16), .10 * math.sin(2 * PI * i / 16)) for i in range(16)]
    for s in (-1, 1): m.add([(a, s * .06, b) for a, b in hole[::-s]], [list(range(16))], [[(0, 0)] * 16], 'FoldLine', NAVY)
    done(m)
    m = piece('Crane'); [cutout(m, p, .03 + .006 * i, c, .035) for i, (p, c) in enumerate((([(0, 0), (-.46, .36), (-.12, -.10)], PINK), ([(0, 0), (.13, .50), (.24, .0)], (1, .83, .86)), ([(-.12, -.10), (0, .12), (.24, .0), (.10, -.24)], (.95, .42, .52)), ([(.20, -.04), (.42, .22), (.50, .13), (.38, .11), (.24, -.12)], PINK)))]; done(m)
    m = piece('Flag'); m.tube([(0, 0, 0), (0, 0, 2.5)], .05, 'FoldLine', NAVY, 8); m.lathe((0, 0, 0), [(0, 0), (.30, 0), (.30, .08), (.1, .12), (0, .12)], 'FoldPaint', WHITE, 16); m.ball((0, 0, 2.55), .10, 'FoldPaint', MUST, 10); done(m)
    m = piece('Pennant'); cutout(m, [(0, -.42), (1.05, 0), (0, .42)], .025, CORAL, .05); [m.add([(.30 + a, s * .034, b) for a, b in star5(.17)[::-s]], [list(range(10))], [[(0, 0)] * 10], 'FoldPaint', WHITE) for s in (-1, 1)]; done(m)
    # the side gate itself, in six pieces; pivots sit on the ground line of the finished gate
    def plate(m, x0, x1, y0, y1, uvs, mat='FoldPrint', t=.11, bk='FoldBack'): lines(m, x0, x1, y0, y1, -t, t); front(m, x0, x1, y0, y1, -t, uvs, mat); back(m, x0, x1, y0, y1, t, tile(x0, x1, y0, y1, 8), bk); left(m, -t, t, y0, y1, x0, tile(0, .2, y0, y1, 1.2)); right(m, -t, t, y0, y1, x1, tile(0, .2, y0, y1, 1.2)); top(m, x0, x1, -t, t, y1, tile(x0, x1, 0, .2, 1.2), 'FoldCorr', KRAFT)
    for i, x in enumerate((-5.4, 3.9)): m = piece(f'Gate{i}'); plate(m, x, x + 1.5, 0, 5, tile(x, x + 1.5, 0, 5, 4), 'FoldBrick', .3, 'FoldBrick'); lines(m, x - .16, x + 1.66, 5, 5.34, -.4, .4); plain(m, x - .16, x + 1.66, 5, 5.34, -.4, .4, CREAM_); done(m)
    m = piece('Gate2'); plate(m, -5.5, 5.5, 5.34, 7.21, cut('plate')); done(m)
    m = piece('Gate3'); plate(m, 5.7, 8.3, 0, 3.8, cut('booth')); done(m)
    for i, x in enumerate((-3.9, 0)): m = piece(f'Gate{4 + i}'); plate(m, x, x + 3.9, 0, 1.5, cut('fence')); done(m)
    m = piece('Confetti'); front(m, -.09, .09, -.06, .06, 0, [(0, 0)] * 4, 'FoldPaint', ONE); done(m)


def linear():
    """the colours above are written the way a painter sees them; Unity wants them linear"""
    import numpy as np
    for o in sc.objects: at = o.data.color_attributes['Tint']; c = np.empty(len(at.data) * 4, 'f'); at.data.foreach_get('color', c); c = c.reshape(-1, 4); c[:, :3] **= 2.2; at.data.foreach_set('color', c.ravel())
def close(name): linear(); finish(name); print('objects', len(sc.objects), 'faces', sum(len(o.data.polygons) for o in sc.objects))
if __name__ == '__main__':
    what = sys.argv[sys.argv.index('--') + 1]; (street if what == 'street' else bits)(); close('Side' if what == 'street' else 'SideBits')
