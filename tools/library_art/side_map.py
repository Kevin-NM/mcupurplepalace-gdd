# Level 16: every solid block, checkpoint and pickup of the side gate. side.py models exactly these blocks and the game collides with exactly these blocks,
# so what the picture shows and what the feet feel have one source. python side_map.py writes SideLayout.json into the current folder.
# x runs along the street, y is up, z is depth. The flat view looks along +z, so a smaller z is in front.
import json, math

T = .07            # half thickness of a paper card
LN, LF = (-4.6, -3.2), (3.2, 4.6)   # the near and the far lane
DEEP = -7


# only: 0 solid in both views, 2 solid only on the flat page (shadows, washing, the long cat). gear and at: there only while that gear stands on one of the steps in the bit mask at.
def b(name, look, x0, x1, y0, y1, z0, z1, swing=0, period=0, phase=0, only=0, gear='', at=0): return dict(name=name, look=look, x0=x0, x1=x1, y0=y0, y1=y1, z0=z0, z1=z1, swing=swing, period=period, phase=phase, only=only, gear=gear, at=at)
def shade(name, x0, x1, top, z=12, y0=None, gear='', at=0, look='shadow'): return b(name, look, round(x0, 3), round(x1, 3), round(top - .35 if y0 is None else y0, 3), round(top, 3), z, z + .1, only=2, gear=gear, at=at)
def spring(name, x, z, top): return b(name, 'spring', x - 1, x + 1, top, round(top + .15, 3), z - 1, z + 1)
def push(name, x, z0, z1, y, h, gear):
    """a cardboard figure as thin as paper along the street: run into it in 3D and it falls forward and lies there as a floor"""
    return [b(name, 'push', x, round(x + 2 * T, 3), y, y + h, z0, z1, gear=gear, at=1), b(name + 'Down', 'plank', x, round(x + h, 3), y - .2, round(y + .1, 3), z0, z1, gear=gear, at=2)]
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
    b('Low', 'eraser', 175.4, 185, -3.8, -3.4, 9, 11), ground('Plaza', 184.2, 214, (-6, 11), -3.4, -10),
    # 7 the arena in front of the gate: three pins of fog, one for each trick of the book
    shade('PinStepA', 186.6, 188.4, -1.9, 14), shade('PinStepB', 189.4, 191.4, -.4, 14), spring('PinSpring', 201, -3, -3.4), *push('Bouncer', 206, -6, 11, -3.4, 5.2, 'bouncer'),
]
FLAGS = [dict(x=-3, y=0, z=0, name='街角'), dict(x=28.6, y=0, z=-3.9, name='早餐街'), dict(x=51, y=0, z=0, name='剖面屋'), dict(x=72.6, y=0, z=-1, name='吊橋'), dict(x=110.6, y=0, z=0, name='連頁街'), dict(x=146.8, y=0, z=0, name='電線桿'), dict(x=164.4, y=0, z=3.9, name='高台')]
GOAL = 187.4                                       # the torn gate starts to be sewn here
KEY = dict(x=64.2, y=4.2, z=-8)
WHEEL = dict(x0=98.2, x1=106, y=1.7, r=1.7, z=0, period=7)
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



def spots(rows): return [dict(x=x, y=y, z=z) for x, y, z in rows]
def gear(name, n=2, start=0, pedal=None): return dict(name=name, n=n, start=start)
def pedal(x, y, z, *gears): return dict(x=x, y=y, z=z, gears=list(gears))
STREET = dict(model='Side', blocks=BLOCKS, key=KEY, wheel=WHEEL, drop=1, gears=[gear('bouncer')])
PINS = spots([(192.8, 2.9, 14), (201, 3.3, -3), (212.7, -2.4, 2)])

# ---------------------------------------------------------------- page 2, the night market: a shadow is a floor once the page is flat
def lamp(x0, x1, h, s, c=33.0): return c + (x0 - c) * s, c + (x1 - c) * s, h * s
SCALE = (.6, 1, 1.5)                                # how big the shadow play is for the three places of the lamp
def towers():
    o = []
    for k, s in enumerate(SCALE):
        for n, t in (('TowerA', (38, 40.4, 1.5)), ('TowerB', (42.4, 45.2, 3.0))): x0, x1, h = lamp(*t, s); o.append(shade(n, x0, min(x1, 51), h, 13, 0, 'lamp', 1 << k))
    return o
NIGHT = [
    b('WallStart', 'wall', -7.4, -6.6, DEEP, 5, -9, 9), ground('N0', -6.6, 15), card('StallA', 7.4, 11.0, .4, 0, 6.6), strut('StallA_s', 9.2, .4),
    shade('ShadeA', 15.9, 19.8, 0), shade('ShadeB', 21.0, 24.8, .6),
    ground('N1', 26, 46.6), b('Across', 'ground', 28.5, 39.4, DEEP, 0, 14, 17.4), b('Crate', 'crate', 34.6, 36.0, 0, 1.0, 14.3, 15.7), shade('ShadeTree', 29.6, 32.4, 3.6, 13, 0), *towers(), b('WallNight', 'wall', 46.6, 49, DEEP, 4.3, -9, 9),
    ground('N2', 49, 58), shade('ShadeC', 59, 62.9, 0), ground('IsleA', 64.2, 67.2, (-4.6, -1.8), .4), shade('ShadeD', 68.3, 72.2, .9), ground('IsleB', 73.4, 76.4, (1.8, 4.6), .4), shade('ShadeE', 77.5, 81.4, .2),
    ground('N3', 82.6, 96), shade('CatA', 95.6, 104.8, 0, 6, look='cat'), ground('N4', 104.4, 120),
]
night = dict(model='SideNight', blocks=NIGHT, goal=111, flags=[dict(x=-3, y=0, z=0, name='夜市口'), dict(x=27.6, y=0, z=0, name='皮影戲台'), dict(x=51, y=0, z=0, name='探照燈籠'), dict(x=74.7, y=.4, z=3.2, name='燈下小島'), dict(x=84.4, y=0, z=-2, name='長長的貓')],
    gears=[gear('lamp', 3, 2), gear('guard')], pedals=[pedal(34.4, 0, -2.6, 'lamp')], eyes=[dict(x0=55, x1=85, y=4.5, z=5, w=2.4, period=13, phase=0)], foes=[dict(x0=88.6, x1=94.2, y=0, z=0, w=.62, h=2.1, period=6, gear='guard')],
    stars=spots([(9.2, 1, 2.6)] + [(x, 1, 12) for x in (16.6, 18.6)] + [(x, 1.6, 12) for x in (22, 24)] + [(35.3, 2.1, 15), (39.2, 2.6, 13), (43.8, 4.1, 13), (47.8, 5.4, 0)] + [(61, 1, 12), (65.7, 1.4, -3.2), (70.3, 2, 12), (74.9, 1.4, 3.2), (79.5, 1.3, 12)] + [(97.5, 1.1, 6), (100, 1.4, 6), (102.5, 1.1, 6)]),
    cranes=spots([(31, 1, 15.6)]))

# ---------------------------------------------------------------- page 3, the flat: a doll's house that can be pressed from the front and from the side
def deck(name, x0, x1, z0, z1, top, look='deck'): return b(name, look, x0, x1, round(top - .4, 3), top, z0, z1)
UP = 8.3
HOUSE = [
    ground('Yard', -8, 17.4, (-9, 9)), deck('Balcony1', 5, 8, 5, 8, 1.6), deck('Balcony2', 9.4, 12.6, -8, -5, 3.2), deck('Balcony3', -6, -3, -3.6, -.4, 4.9), deck('Balcony4', -1.6, 1.4, 4.6, 7.6, 6.6),
    deck('Landing', 14, 18, 1, 3.2, UP), deck('Attic', 14, 31.6, -6, 1, UP), b('Lock', 'lock', 31, 31.6, UP, 15, -6, 1, gear='lock', at=1), b('Sill', 'plank', 31.4, 37.6, UP - .3, UP, -4, -1, gear='lock', at=2), deck('Porch', 37.4, 49.4, -6, 1, UP), b('Stair', 'plank', 49.2, 56, UP - .3, UP, -4, -1, gear='stair', at=2), deck('Exit', 55.8, 67.4, -6, 1, UP),   # nothing but air behind the shut door, or a jump round its edge would skip the riddle
    deck('Nook', 9, 13.4, 9, 13.4, 8.2), card('NookCard', 9.4, 12.3, 11.4, 8.2, 10.8),
]
house = dict(model='SideHouse', side=1, blocks=HOUSE, goal=59.4, flags=[dict(x=0, y=0, z=2.2, name='天井'), dict(x=-4.5, y=4.9, z=-2, near=1.7, name='三樓陽台'), dict(x=16.4, y=UP, z=1.6, near=2.2, name='閣樓'), dict(x=39.8, y=UP, z=-2.5, near=2.3, name='露台')],
    gears=[gear('ring', 3, 1), gear('stem', 3, 2), gear('teeth', 3, 0), gear('lock'), gear('roofline', 3, 2), gear('sun', 3, 2), gear('stair')], pedals=[pedal(20.5, UP, -4, 'ring', 'stem'), pedal(23.5, UP, -4, 'stem', 'teeth'), pedal(26.5, UP, -4, 'teeth'), pedal(41.9, UP, -4.2, 'roofline', 'sun'), pedal(44.9, UP, -4.2, 'roofline', 'sun', 'sun')],
    seals=[dict(gears=['ring', 'stem', 'teeth'], want=[0, 0, 0], opens='lock', x=24, y=11.6, z=7), dict(gears=['roofline', 'sun'], want=[0, 0], opens='stair', x=61.4, y=11.6, z=-2.5, side=1)],
    stars=spots([(6.5, 2.7, 6.5), (8.7, 3.9, 0), (11, 4.3, -6.5), (-4.5, 6.8, -2), (0, 7.7, 6), (-2.2, 6.9, 0), (16, 9.4, 2.4), (22, 9.4, -1), (25, 9.4, -1), (28.6, 9.4, -1), (34.5, 9.4, -2.5), (47, 9.4, -2.5), (52.6, 9.6, -2.5)]), cranes=spots([(10.8, 9.2, 12.6)]))

# ---------------------------------------------------------------- page 4, the roofs and the elevated line: springs that pop when the book opens, and a roll of fog that winds the page up behind you
def roof(name, x0, x1, top, z=(-4.6, 4.6)): return b(name, 'rooftop', x0, x1, DEEP, top, *z)
def track(name, x0, x1, z, top): return b(name, 'track', x0, x1, round(top - .5, 3), top, *z)
W4 = (-4.6, 4.6); B1 = 4.6; B2 = 9.4
ROOF = [
    roof('R0', -6.6, 14.6, 0), b('Aircon', 'aircon', 4, 5.4, 0, 1, -4.6, 4.6), spring('Pop1', 13.3, 2.4, 0),
    roof('R1', 17, 33, B1), *push('Idol', 32.4, -1.5, 1.5, B1, 6.8, 'idol'), roof('R2', 39, 53, B1),
    shade('WashA', 55.9, 58.8, 5.6, 9, 3.9, look='wash'), shade('WashB', 60, 62.4, 6.7, 9, 4.8, look='wash'), roof('FarRoof', 54, 61.6, 3.0, (12, 16)), roof('Tank', 63.6, 66.6, 7.6, (12, 15)), spring('Pop2', 65.3, 13.5, 7.6), track('Billboard', 68.6, 74, LN, 12.2),
    roof('R3', 77, 94, B1), track('T1', 94, 104, LF, B1), card('Ad1', 97.4, 99.6, 0, B1, B1 + 4.6), track('T2', 105.3, 114, LN, B1), spring('Pop3', 112.9, -3.6, B1),
    track('U1', 115, 130, W4, B2), *push('Barrier', 122, -4.6, 4.6, B2, 2.8, 'barrier'), shade('RailA', 131.1, 134.8, B2, 12), shade('RailB', 136, 139.6, B2 + .6, 12),
    track('U2', 140.8, 150, LF, B2), card('Ad2', 144.2, 146.4, 0, B2, B2 + 4.6), track('U3', 151.2, 158.4, LN, B2), shade('CatB', 158, 167.6, B2, 6, look='cat'), track('End', 167.2, 186, W4, B2),
]
roofs = dict(model='SideRoof', blocks=ROOF, goal=179, flags=[dict(x=-3, y=0, z=0, name='頂樓'), dict(x=18.8, y=B1, z=0, name='大明星立牌'), dict(x=40.8, y=B1, z=0, name='曬衣場'), dict(x=78.8, y=B1, z=0, name='高架月台'), dict(x=117.6, y=B2, z=-3.4, name='上層軌道'), dict(x=169.2, y=B2, z=0, name='終點站')],
    gears=[gear('idol'), gear('barrier')], rolls=[dict(x0=85, x1=164, lead=11.5, speed=4.5)],
    stars=spots([(4.7, 2.3, 0), (13.3, 3.4, 2.4), (15.4, 5.6, 2.4), (25, 5.7, 0), (35.5, 5.8, 0), (57.3, 6.7, 9), (61.2, 7.8, 9), (65.3, 11.2, 13.5), (71.3, 13.3, -3.9)] + [(x, B1 + 1, 3.9) for x in (96, 101)] + [(108, B1 + 1, -3.9), (112.9, B1 + 4, -3.6), (127, B2 + 1, 0), (133, B2 + 1, 12), (138, B2 + 1.6, 12), (145.3, B2 + 1, 3.9), (154.5, B2 + 1, -3.9), (163, B2 + 1.2, 6)]),
    cranes=spots([(58, 4, 14)]))

NEAR = [s for s in STARS if s['x'] < 111]; LATE = [s for s in STARS if s['x'] >= 111]
CHAPTERS = [dict(STREET, title='紙板街', goal=111.4, flags=FLAGS[:4] + [dict(x=96.4, y=0, z=3.9, name='紙輪')], stars=NEAR, cranes=CRANES[:2]), dict(night, title='夜市'), dict(house, title='公寓剖面'), dict(roofs, title='屋頂與高架'),
            dict(STREET, title='回到側門', goal=999, flags=FLAGS[4:] + [dict(x=185.5, y=-3.4, z=-2, name='側門')], stars=LATE + spots([(187.5, -.9, 14), (190.4, .7, 14), (201, 0, -3)]), cranes=CRANES[2:], pins=PINS)]
def layout(): return dict(chapters=CHAPTERS)
if __name__ == '__main__':
    json.dump(layout(), open('SideLayout.json', 'w', encoding='utf8'), ensure_ascii=False); print('chapters', [(c['title'], len(c['blocks']), 'stars', len(c['stars'])) for c in CHAPTERS])
