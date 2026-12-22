# Friends for the doors of 01 and 02, made for the games those doors will lead to. blender -b -P campus_cast.py -- friends     writes CampusCast.fbx
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campus_zones2 import *

def tile(m, c, s, k, col):
    """a word tile: a fat block with the sign on all four sides"""
    x, y, z = c; m.go((x, y, z), 0); m.box((0, 0, s / 2), (s, s, s), 'Plaster', col, s * .10); u, v, du, dv = REG[f'w{k}']; e = s * .42
    for _, L in m.sides(s + .012, s + .012): m.quad((-e, 0, s * .5 - e), (e, 0, s * .5 - e), (e, 0, s * .5 + e), (-e, 0, s * .5 + e), 'CampSign', (1, 1, 1), ((u, v), (u + du, v), (u + du, v + dv), (u, v + dv)))
    m.back()

def friends():
    # 01 the word "me" on two legs, and the word it is pushing about
    R_ = (.72, .12, .10); m = Mesh('Friend01'); m.go((0, 0, 0)); s = 1.15; tile(m, (0, 0, .52), s, 5, R_)
    for q in S:
        m.tube([(q * .27, 0, .56), (q * .29, 0, .20)], .10, 'Plain', INK, 10); m.ball((q * .30, -.10, .13), (.18, .28, .14), 'Shiny', YEL, 14); m.tube([(q * .57, 0, 1.02), (q * .84, -.18, .92), (q * .74, -.52, 1.0)], .085, 'Plain', INK, 9); m.ball((q * .72, -.60, 1.02), .15, 'Cloth', WHITE, 12)
        m.ball((q * .24, -.18, s + .66), (.23, .20, .27), 'Shiny', WHITE, 18); m.ball((q * .24, -.35, s + .67), (.10, .06, .14), 'Shiny', INK, 12); m.ball((q * .24 + .04, -.40, s + .73), .035, 'Glow', (1, 1, 1), 8)
    m.tube([(0, 0, s + .5), (.05, 0, s + 1.08)], .035, 'Steel', INK, 6); m.ball((.05, 0, s + 1.14), .11, 'CampLamp', (.2, 1, .82), 12); m.build(False)
    m = Mesh('Friend01_Tile'); m.go((0, 0, 0)); tile(m, (0, 0, 0), 1.0, 3, (.06, .30, .30)); m.build(False)
    # 02 the fox with a ball of everything it found on its desk
    bring('Cast', lambda n: n in ('Fox_Body', 'Fox_Head', 'Fox_Face1', 'Fox_Arm'), 'Friend02', 1.35)
    g = Mesh('Friend02_Ball'); g.go((0, 0, 0)); R0 = .78; g.ball((0, 0, 0), R0, 'Kraft', (.86, .66, .44), 20); q = random.Random(4); base = list(g.xf); P = (PINKC, YEL, (.12, .52, .50), (.24, .44, .78), (.56, .30, .70), ORG, WHITE)
    for k in range(64):
        z = 1 - 2 * (k + .5) / 64; a = k * 2.39996; r = math.sqrt(1 - z * z); nrm = Vector((r * math.cos(a), r * math.sin(a), z)); p = nrm * R0 * .98; R = nrm.to_track_quat('Z', 'Y').to_matrix() @ Matrix.Rotation(q.uniform(0, 6.28), 3, 'Z'); g.xf = base + [lambda v, p=p, R=R: p + R @ Vector(v)]; col = q.choice(P); t = k % 6
        if t == 0: g.lathe((-.24, 0, .06), [(0, 0), (.045, 0), (.045, .40), (.012, .50)], 'Plain', col, 6, (1, 0, .3))
        elif t == 1: g.lathe((0, 0, 0), [(.07, 0), (.16, 0), (.16, .08), (.07, .08), (.07, 0)], 'Shiny', col, 14)
        elif t == 2: g.box((0, 0, .06), (.34, .25, .08), 'Paper', col, .015, rot=(q.uniform(-.3, .3), 0, 0))
        elif t == 3: g.lathe((0, 0, 0), [(0, 0), (.085, 0), (.085, .15), (.05, .20), (.05, .24), (0, .24)], 'Shiny', col, 10)
        elif t == 4: g.box((0, 0, .04), (.44, .08, .03), 'Wood', (.94, .74, .34), .005)
        else: g.ball((0, 0, .03), .11, 'Cloth', col, 9)
    g.xf = base; g.build(False)
    # 03 the plate the cook sends down the counter
    m = Mesh('Friend03_Plate'); m.go((0, 0, 0)); m.lathe((0, 0, 0), [(0, 0), (.18, 0), (.40, .10), (.42, .13), (.38, .13), (.16, .05), (0, .05)], 'Shiny', WHITE, 24); m.lathe((0, 0, .118), [(.36, 0), (.41, .012)], 'Shiny', ORG, 24); m.ball((0, 0, .16), (.24, .18, .14), 'Plain', WHITE, 14); m.box((0, -.02, .13), (.16, .34, .11), 'Plain', (.05, .10, .08), .02); m.build(False)
    ship('CampusCast', dist=1.2)
if __name__ == '__main__': random.seed(2); globals()[sys.argv[sys.argv.index('--') + 1]]()
