# Level 16: every solid block, checkpoint and pickup of the side gate. side.py models exactly these blocks and the game collides with exactly these blocks,
# so what the picture shows and what the feet feel have one source. python side_map.py writes SideLayout.json into the current folder.
# x runs along the street, y is up, z is depth. The flat view looks along +z, so a smaller z is in front.
import json, math

T = .07            # half thickness of a paper card
LN, LF = (-4.6, -3.2), (3.2, 4.6)   # the near and the far lane
DEEP = -7


def b(name, look, x0, x1, y0, y1, z0, z1, swing=0, period=0, phase=0): return dict(name=name, look=look, x0=x0, x1=x1, y0=y0, y1=y1, z0=z0, z1=z1, swing=swing, period=period, phase=phase)
def ground(name, x0, x1, z=(-4.6, 4.6), top=0, y0=DEEP): return b(name, 'ground', x0, x1, y0, top, *z)
def card(name, x0, x1, z=0, y0=DEEP, y1=9): return b(name, 'card', x0, x1, y0, y1, round(z - T, 3), round(z + T, 3))
def strut(name, x, z=0, y=0, h=1.9): return b(name, 'strut', x - .06, x + .06, y, y + h, round(z + T, 3), round(z + T + .8, 3))
def lane(name, x0, x1, z, top=0, look='ruler'): return b(name, look, x0, x1, round(top - .4, 3), top, *z)


BLOCKS = [
    # 1 a street in two pieces
    b('WallStart', 'wall', -7.4, -6.6, DEEP, 5, -9, 9), ground('G0', -6.6, 14), b('Planter', 'planter', 3.4, 4.8, 0, .9, -4.6, 4.6),
    card('ShopA', 8.2, 11.4, 0, 0, 7), strut('ShopA_s', 9.8), lane('RulerA', 14, 20.8, LF), lane('RulerB', 20.0, 27, LN),
    # 2 round the shops, then the far street becomes a staircase over the campus wall
    ground('G1', 27, 47), card('ShopB', 32, 35.4, 1.5, 0, 8.2), strut('ShopB_s', 33.7, 1.5), card('ShopC', 35.0, 38.4, -1.5, 0, 8.2), strut('ShopC_s', 36.7, -1.5),
    ground('Across', 29, 46, (12, 15.6)), b('Cart', 'cart', 40.6, 43, 0, 1.5, 12.4, 14), b('Awning', 'awning', 43.8, 46.2, 2.7, 3.1, 13, 15.9), b('WallCampus', 'wall', 47, 49.4, DEEP, 4.3, -9, 9),
    # 3 a house that only has walls when it is flat
    ground('G2', 49.4, 70.4), b('HouseL', 'house', 55.6, 56.1, 0, 6.6, -3.4, -1.4), b('HouseR', 'house', 65.9, 66.4, 0, 6.6, 1.4, 3.4), b('Roof', 'roof', 55, 67, 6.6, 7.0, -.8, .8),
    b('Desk', 'desk', 58.6, 60.4, 0, 1.6, -2.4, -1.0), b('Shelf', 'shelf', 61.3, 65.9, 2.8, 3.2, 8, 9.4),
    b('GateN', 'wall', 70.4, 71, DEEP, 9, -9, -1.7), b('GateF', 'wall', 70.4, 71, DEEP, 9, 1.7, 9), b('GateTop', 'wall', 70.4, 71, 3.4, 9, -1.7, 1.7), b('GateSill', 'ground', 70.4, 71, DEEP, 0, -1.7, 1.7), b('Shutter', 'shutter', 70.55, 70.85, 0, 3.4, -1.7, 1.7),
    # 4 boards that only swing in depth, and a wheel of fog as thin as paper
    ground('G3', 71, 75), ground('Pier', 75, 78, (-4.6, -2.6)),
    b('Swing1', 'swing', 80, 82.8, -.4, 0, 11, 13, 2.5, 2.6, 0), b('Swing2', 'swing', 85, 87.8, .3, .7, -13, -11, 2.5, 2.6, .35), b('Swing3', 'swing', 90, 92.8, 1.0, 1.4, 11, 13, 2.5, 2.6, .7),
    lane('RulerC', 95, 102, LF), lane('RulerD', 101.2, 109, LN),
    # 5 fold, unfold, fold
    ground('G4', 109, 114), lane('A1', 114, 120.6, LF, 0, 'pencil'), card('Page1', 116.2, 118.2), lane('B1', 122, 129.2, LN, 0, 'pencil'), card('Page2', 124.8, 127),
    lane('A2', 129.8, 137, LF, 1.2, 'pencil'), card('Page3', 132.2, 134.4), lane('B2', 138.2, 145, LN, .4, 'pencil'), card('Page4', 140.6, 142.8), b('Islet', 'pencil', 132, 134.6, .8, 1.2, 8.4, 10.4),
    # 6 fold in mid air
    ground('G5', 145, 150), lane('P1', 150, 155, LN, 0, 'eraser'), b('Pole', 'pole', 155.8, 156.4, DEEP, 11, -.3, .3), lane('P2', 158.4, 165.6, LF, 0, 'eraser'), card('Page5', 160.6, 162.0),
    b('Sign', 'signboard', 166.6, 168.6, 1.1, 1.5, -10, -8.6), lane('High', 169.6, 173.4, LN, 3, 'eraser'), b('Lid', 'eraser', 173.4, 183, 2.6, 3, 20, 21.4), b('End', 'house', 183, 183.6, -10, 11, 19.7, 21.7),
    b('Low', 'eraser', 175.4, 185, -3.8, -3.4, 9, 11), ground('Plaza', 184.2, 212, (-6, 11), -3.4, -10),
]
FLAGS = [dict(x=-3, y=0, z=0, name='街角'), dict(x=28.6, y=0, z=-3.9, name='早餐街'), dict(x=51, y=0, z=0, name='剖面屋'), dict(x=72.6, y=0, z=-1, name='吊橋'), dict(x=110.6, y=0, z=0, name='連頁街'), dict(x=146.8, y=0, z=0, name='電線桿'), dict(x=164.4, y=0, z=3.9, name='高台')]
GOAL = 187.4                                       # the torn gate starts to be sewn here
KEY = dict(x=64.2, y=4.2, z=-8)
WHEEL = dict(x0=98.2, x1=106, y=1.7, r=1.7, z=0, period=5.2)
def arc(x0, x1, y, h, z, n): return [(round(x0 + (x1 - x0) * i / (n - 1), 2), round(y + h * 4 * (i / (n - 1)) * (1 - i / (n - 1)), 2), z) for i in range(n)]
STARS = [dict(x=x, y=y, z=z) for x, y, z in
         [(4.1, 2.2, 0)] + arc(15.5, 19.5, .9, 0, 3.9, 3) + arc(21.8, 25.4, .9, 0, -3.9, 3)
         + [(30.2, .9, 0), (39.6, .9, 0), (41.8, 2.6, 13.2), (45.0, 4.2, 14.2), (48.2, 5.4, 0)]
         + [(59.5, 2.7, -1.7), (62.4, 4.2, 8.7), (73.8, .9, -3.6)] + [(79.0, 1.7, 5), (81.4, 1.0, 12), (83.9, 2.1, 0), (86.4, 1.7, -12), (88.9, 2.8, 0), (91.4, 2.4, 12)] + [(99.0, .9, 3.9), (104.6, .9, -3.9)]
         + [(117.2, .9, 3.9), (121.3, 2.1, 0), (125.9, .9, -3.9), (133.3, 2.1, 3.9), (141.7, 1.3, -3.9)] + [(156.1, 2.4, -3.9), (161.3, .9, 3.9), (167.6, 2.4, -9.3), (171.5, 3.9, -3.9), (177, -2.5, 10), (180, -2.5, 10)]]
CRANES = [dict(x=9.8, y=1.0, z=2.9), dict(x=36.4, y=1.0, z=13.9), dict(x=133.3, y=2.2, z=9.4)]   # each hides behind a card, so the flat picture never shows it


def fog(x):
    """height of the purple sea: it falls like a step before the last plaza"""
    t = min(1, max(0, (x - 158) / 14)); return -3.2 - 3.6 * t * t * (3 - 2 * t)


def layout(): return dict(blocks=BLOCKS, flags=FLAGS, stars=STARS, cranes=CRANES, key=KEY, wheel=WHEEL, goal=GOAL)
if __name__ == '__main__': json.dump(layout(), open('SideLayout.json', 'w', encoding='utf8'), ensure_ascii=False); print('blocks', len(BLOCKS), 'stars', len(STARS))
