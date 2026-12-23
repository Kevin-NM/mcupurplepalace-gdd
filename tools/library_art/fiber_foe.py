# The firewall core, last boss of level 09. Looks towards -y (at the player). Origin = middle of the head, about 9 m wide without the hands.
# blender -b -P fiber_foe.py      writes FiberFoe.fbx into the current folder
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
S = (-1, 1)
VIO = (.36, .11, .62); SKIN = (.24, .08, .44); DARK = (.07, .035, .13); PLUM = (.15, .06, .28); WHITE = (.95, .94, .90); STEEL = (.55, .56, .70); ORANGE = (1, .42, .08); YEL = (1, .80, .22); RED = (1, .16, .12); MAG = (1, .22, .75); BRICK = (.95, .72, .85)


def head():
    m = Mesh('Foe_Head')  # upper skull, open at the bottom where the jaw hangs
    def skull(p):
        x, y, z = p; r = 1 + .05 * math.sin(x * 7 + z * 5) * math.sin(y * 6); w = 1.06 if z > 0 else 1 - .10 * z * z
        if y < 0: y *= .82                                  # flatter face
        return (x * w * r, y * r, z * r)
    m.ball((0, 0, .3), (4.2, 3.7, 3.7), 'Shiny', SKIN, 34, bot=-.42, fn=skull)
    m.lathe((0, .1, -1.28), [(3.7, 0), (3.2, -.25), (0, -.1)], 'Plain', (.05, .01, .10), 34)            # roof of the mouth
    for i in range(7): x = -2.1 + i * .7; m.lathe((x, -2.62 + .10 * x * x, -1.25), [(.30, 0), (.26, -.35), (0, -1.0 if i % 2 == 0 else -.75)], 'Plain', WHITE, 8)
    for q in S:  # eye sockets, cheek plates, horns made of brick
        m.lathe((q * 1.62, -2.72, 1.05), [(0, .05), (1.12, .0), (1.28, .18), (1.15, .42)], 'Tin', DARK, 24, axis=(q * .30, -1, .10))
        m.box((q * 3.2, -1.9, -.35), (1.3, 1.6, 1.5), 'Brick', BRICK, .12, rot=(0, 0, q * .7), den=.5)
        for k in range(5):
            t = k / 4; m.box((q * (3.2 + 1.9 * math.sin(t * 1.5)), .2 - t * .9, 2.3 + 3.4 * t), (1.75 - 1.15 * t, 1.6 - 1.0 * t, 1.0), 'Brick', tuple(c * (1 - .1 * k) for c in BRICK), .1, rot=(0, q * .5 * (1 - t), 0), den=.5)
        m.lathe((q * 4.95, -.75, 6.0), [(.30, 0), (.18, .55), (0, 1.3)], 'Plain', WHITE, 8)
        m.box((q * 4.25, .3, .1), (.7, 1.8, 1.8), 'Steel', STEEL, .2); m.lathe((q * 4.6, .3, .1), [(.6, 0), (.6, .25), (.25, .3), (0, .3)], 'Glow', MAG, 12, axis=(q, 0, 0))
    m.box((0, -3.02, .10), (.55, .5, .7), 'Tin', PLUM, .16)
    for k in range(7):  # spine of teeth over the skull
        a = -.75 + k * .42; m.lathe((0, 3.6 * math.sin(a) + .1, .3 + 3.5 * math.cos(a)), [(.52, 0), (.36, .5), (0, 1.25)], 'Tin', PLUM, 8, axis=(0, math.sin(a), math.cos(a)))
    m.build(False)
    e = Mesh('Foe_Eye')  # one eyeball, looks to -y
    e.ball((0, 0, 0), .92, 'Shiny', (1.0, .95, .80), 24); e.build(False)
    e = Mesh('Foe_Iris'); e.ball((0, -.62, 0), (.52, .36, .58), 'Glow', WHITE, 20); e.build(False)
    e = Mesh('Foe_Pupil'); e.ball((0, -.90, 0), (.20, .14, .40), 'Plain', (.02, .0, .04), 14); e.ball((.20, -.98, .24), (.10, .05, .10), 'Glow', WHITE, 8); e.build(False)
    b = Mesh('Foe_Brow'); b.box((0, 0, 0), (2.5, .8, .62), 'Brick', BRICK, .14, den=.5); b.build(False)
    j = Mesh('Foe_Jaw')  # hinge at the origin, 1 m behind the chin line
    j.ball((0, -1.5, -.1), (3.4, 2.2, 1.7), 'Shiny', SKIN, 28, bot=-1, fn=lambda p: (p[0], p[1], min(p[2], .12)))
    for i in range(6): x = -1.95 + i * .78; j.lathe((x, -3.25 + .16 * x * x, .1), [(.32, 0), (.26, .4), (0, 1.0 if i % 2 else .75)], 'Plain', WHITE, 8)
    for q in S: j.box((q * 2.0, -2.6, -1.0), (1.5, 1.3, 1.1), 'Brick', BRICK, .12, rot=(0, 0, q * .55), den=.5)
    j.box((0, -3.3, -1.05), (1.3, .8, 1.0), 'Brick', BRICK, .12, den=.5); j.build(False)
    f = Mesh('Foe_Fire')  # a tongue of the crown, seven copies burn on the head
    for x, h, c, r in ((0, 3.4, ORANGE, .8), (-.45, 2.2, YEL, .5), (.45, 2.5, RED, .52)): f.lathe((x, 0, 0), [(0, 0), (r, .6), (r * .7, h * .5), (0, h)], 'Glow', c, 10)
    f.build(False)
    h = Mesh('Foe_Heart')  # crystal inside, shown in the last stage
    h.lathe((0, 0, 0), [(0, -1.6), (1.1, -.3), (1.1, .3), (0, 1.6)], 'Glow', WHITE, 6); h.build(False)


def armour():
    p = Mesh('Foe_Plate'); hx = [(1.55 * math.cos(t + PI / 6), 1.55 * math.sin(t + PI / 6)) for t in np.linspace(0, 2 * PI, 7)][:-1]
    p.slab(hx, -.22, .22, 'Tin', (.12, .16, .34), .55, .08); p.lathe((0, -.26, 0), [(0, 0), (.42, 0), (.46, .08), (.3, .12)], 'Steel', STEEL, 6, axis=(0, -1, 0)); p.build(False)
    g = Mesh('Foe_PlateGlow'); g.tube([(1.58 * math.cos(t + PI / 6), -.22, 1.58 * math.sin(t + PI / 6)) for t in np.linspace(0, 2 * PI, 7)], .10, 'Glow', WHITE, 6, False); g.build(False)
    b = Mesh('Foe_Bubble'); b.ball((0, 0, 0), 1, 'Glow', WHITE, 32, uvm=1); b.build(False)
    r = Mesh('Foe_Ring')
    for k in range(18): a = k * PI / 9; r.box((6.6 * math.cos(a), 0, 6.6 * math.sin(a)), (.5, .7, 1.7), 'Tin', PLUM, .1, rot=(0, -a, 0))
    r.build(False)
    g = Mesh('Foe_RingGlow'); g.tube([(6.25 * math.cos(t), 0, 6.25 * math.sin(t)) for t in np.linspace(0, 2 * PI, 65)], .14, 'Glow', WHITE, 6, False); g.build(False)


def hands():
    """a gauntlet of firewall bricks. origin = middle of the palm, knuckles down so it can be slammed onto a lane"""
    m = Mesh('Foe_Fist')
    m.box((0, 0, .5), (2.5, 2.2, 1.9), 'Brick', BRICK, .25, den=.5)
    for k in range(4): x = -.93 + k * .62; m.box((x, -.95, -.25), (.56, 1.0, 1.35), 'Brick', tuple(c * .92 for c in BRICK), .16, den=.6); m.box((x, -.25, -.78), (.52, 1.5, .5), 'Tin', PLUM, .14)
    m.box((1.35, -.5, .2), (.6, 1.5, .8), 'Brick', BRICK, .16, rot=(0, 0, .3), den=.6)
    m.lathe((0, .2, 1.4), [(1.15, 0), (1.35, .3), (1.35, .9), (1.0, 1.2), (.75, 2.2), (.35, 3.0), (0, 3.1)], 'Tin', PLUM, 16)
    m.lathe((0, .2, 2.0), [(1.37, -.12), (1.42, 0), (1.37, .12)], 'Glow', ORANGE, 16)
    for x in (-.8, 0, .8): m.lathe((x, -1.05, .95), [(.22, 0), (.12, .3), (0, .6)], 'Steel', STEEL, 8, axis=(0, -.6, .8))
    m.build(False)
    t = Mesh('Foe_Tail')  # links of the body trailing behind the head
    t.box((0, 0, 0), (1, 1, .8), 'Brick', BRICK, .14, den=.7); t.lathe((0, 0, 0), [(.80, -.06), (.86, 0), (.80, .06)], 'Glow', MAG, 12, axis=(0, 1, 0)); t.build(False)


head(); armour(); hands()
finish('FiberFoe')
