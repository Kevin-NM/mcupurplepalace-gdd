# Level 06, everything behind the doors of the hall. One map for the game, the proof program and the Blender models (wings.py).
# x right, z forward (Blender y), y up. The hall itself is x -6..6, z 0..15 and keeps its own LibraryLayout.json from hall.py.
#   python tools/library_art/library_map.py            writes LibraryWings.json into the project
import json, math, os
HALL, MAZE, STORM, GLASS, VAULT = range(5)
CARPET, WOOD, CREAK, TILE, STONE = range(5)
DEEP = -3.2                                     # floor of the vault
solids = []; rugs = []


def S(room, x0, z0, x1, z1, h=9., when=0, clear=0):
    """when: 0 always, 1 until the door of that name opens. clear: light passes (stained glass, railings)"""
    solids.append(dict(room=room, x0=min(x0, x1), z0=min(z0, z1), x1=max(x0, x1), z1=max(z0, z1), h=h, gate=when, clear=clear))


def rug(x0, z0, x1, z1): rugs.append(dict(x0=x0, z0=z0, x1=x1, z1=z1))


# ---------------------------------------------------------------- outer walls. the metre between two rooms is one solid
S(-1, -7, -1, -5.75, 3.6); S(-1, -7, 5.3, -5.75, 15); S(-1, -13, 14.85, -4.75, 16); S(-1, -3.05, 14.85, 2.7, 16); S(-1, 4.4, 14.85, 16, 16); S(-1, 5.7, -1, 7, 15)
S(-1, -7, -1, -1.1, .2); S(-1, 1.1, -1, 7, .2)
S(-1, -23, -2, -22, 13); S(-1, -23, -2, -7, -1); S(-1, -23, 12, -7, 13)
S(-1, -13, 16, -12, 34); S(-1, -13, 33, 16, 34); S(-1, 0, 16, 1, 34); S(-1, 15, 16, 16, 34); S(-1, 0, 31, 16, 34)
S(-1, -2.1, -7, -1.1, -1); S(-1, 1.1, -7, 2.1, -1); S(-1, -11, -7, -1.1, -6); S(-1, 1.1, -7, 11, -6); S(-1, -11, -28, -10, -6); S(-1, 10, -28, 11, -6); S(-1, -11, -28, 11, -27)
rug(-1.15, 1.0, 1.15, 11.2)

# ---------------------------------------------------------------- doors of the hall: which count of returned books opens them
doors = [dict(name='迴轉書庫', room=MAZE, need=1, x=-6.0, z=4.45, w=1.7, yaw=90), dict(name='老閱覽室', room=STORM, need=2, x=-3.9, z=15.0, w=1.7, yaw=0),
         dict(name='彩窗室', room=GLASS, need=3, x=3.55, z=15.0, w=1.7, yaw=0), dict(name='地下書庫', room=VAULT, need=5, x=0, z=0, w=2.2, yaw=180)]
S(-1, -6.4, 3.6, -5.75, 5.3, when=1); S(-1, -4.75, 14.85, -3.05, 15.5, when=2); S(-1, 2.7, 14.85, 4.4, 15.5, when=3); S(-1, -1.1, -.5, 1.1, .2, when=4)
# where a room sends you back to: just inside its door, looking in
enter = [dict(x=0, z=1.5, yaw=0), dict(x=-7.9, z=4.45, yaw=-90), dict(x=-3.9, z=16.9, yaw=0), dict(x=3.55, z=16.9, yaw=20), dict(x=0, z=-7.6, yaw=180)]

# ---------------------------------------------------------------- 1 the shelves that move: four rows, one gap each, the gap slides when the clock strikes
ROWS = [dict(x=-10.0, gaps=[3.8, 7.2, 3.8, 7.2]), dict(x=-13.0, gaps=[10.4, .6, 10.4, .6]), dict(x=-16.0, gaps=[3.8, 3.8, 10.4, 10.4]), dict(x=-19.0, gaps=[7.2, .6, .6, 7.2])]
CASE = 2.2; GAP = 1.9; THICK = .9
S(MAZE, -12.55, 5.05, -10.45, 5.95, 2.3); S(MAZE, -18.55, 5.05, -16.45, 5.95, 2.3)          # two reading desks cut the second and the fourth aisle in half
S(MAZE, -8.0, -1, -7.0, .1, 1.1)                                                               # card catalogue
# books that stick out of a moving shelf: row, side (1 = towards the hall), distance from the middle of the gap, sign on the cover
finds = [dict(row=3, side=-1, off=2.05, mark=0), dict(row=3, side=1, off=4.25, mark=1), dict(row=2, side=-1, off=-2.05, mark=2), dict(row=1, side=-1, off=-2.05, mark=0), dict(row=2, side=1, off=-2.05, mark=1), dict(row=3, side=-1, off=4.25, mark=2)]
answers = [0, 1, 2]
rug(-9.4, 3.2, -7, 5.7)

# ---------------------------------------------------------------- 2 the old reading room: every board creaks, rugs do not, thunder covers all
rug(-5.2, 16, -1.6, 18.6); rug(-10.9, 20.0, -8.1, 22.8); rug(-5.4, 23.6, -2.6, 26.2); rug(-11.4, 29.9, -8.4, 32.6); rug(-8.4, 30.1, -1.6, 31.5); rug(-1.6, 16, 0, 33)
S(STORM, -11.4, 17.3, -7.4, 18.5, .85); S(STORM, -6.4, 20.4, -2.6, 21.6, .85); S(STORM, -9.7, 27.2, -6.2, 28.4, .85)     # long tables
S(STORM, -1.9, 16, -1.6, 16.6); S(STORM, -1.9, 17.9, -1.6, 30.1); S(STORM, -1.9, 31.5, -1.6, 33); S(STORM, -2.45, 18.9, -1.9, 29.6, 2.6)
S(STORM, -1.9, 16.6, -1.6, 17.9, when=5); S(STORM, -1.9, 30.1, -1.6, 31.5, when=5)                                              # curtains of the carpeted passage, open once the book is out
S(STORM, -10.95, 31.35, -10.05, 32.2, 1.0); S(STORM, -4.75, 22.25, -3.95, 23.0, 1.0); S(STORM, -4.1, 28.7, -3.3, 29.4, 1.0)       # armchairs
storms = [dict(wait=6.0, big=0), dict(wait=7.0, big=1), dict(wait=6.0, big=0), dict(wait=8.0, big=1)]

# ---------------------------------------------------------------- 3 stained glass: panes colour the lantern beam, mirrors turn it, crystal flowers want one colour
RED, BLUE, GOLD = range(3)
panes = [dict(color=RED, x=4.3, z=24.0, yaw=90, w=1.7), dict(color=BLUE, x=10.4, z=19.6, yaw=90, w=1.7), dict(color=GOLD, x=8.0, z=25.4, yaw=0, w=1.7)]
mirrors = [dict(x=13.7, z=19.6, off=3), dict(x=8.0, z=29.5, off=-2), dict(x=2.3, z=29.5, off=3)]
flowers = [dict(color=RED, x=1.45, z=24.0, yaw=90), dict(color=BLUE, x=13.7, z=29.0, yaw=180), dict(color=GOLD, x=2.3, z=26.4, yaw=0)]
def face(a, m, b):
    d = [(q['x'] - m['x'], q['z'] - m['z']) for q in (a, b)]; n = [(x / math.hypot(x, z), z / math.hypot(x, z)) for x, z in d]
    return math.degrees(math.atan2(n[0][0] + n[1][0], n[0][1] + n[1][1]))
for m, a, b in zip(mirrors, (panes[1], panes[2], mirrors[1]), (flowers[1], mirrors[2], flowers[2])): m['yaw'] = round(face(a, m, b), 2)
for p in panes: q = p['w'] / 2 + .08; S(GLASS, p['x'] - (.10 if p['yaw'] else q), p['z'] - (q if p['yaw'] else .10), p['x'] + (.10 if p['yaw'] else q), p['z'] + (q if p['yaw'] else .10), 2.3, clear=1)
for m in mirrors: S(GLASS, m['x'] - .3, m['z'] - .3, m['x'] + .3, m['z'] + .3, 2.2, clear=1)
for f in flowers: S(GLASS, f['x'] - .4, f['z'] - .4, f['x'] + .4, f['z'] + .4, 1.0)
S(GLASS, 7.55, 27.35, 8.45, 28.25, .95); S(GLASS, 8.0, 16, 10.2, 16.6, 3); S(GLASS, 4.7, 30.0, 5.6, 31, 1.0); S(GLASS, 11.4, 23.2, 14.99, 23.8, 1.05); S(GLASS, 1, 20.7, 1.6, 22.4, 3)
rug(6.0, 18.2, 9.4, 23.6)
moth = dict(x=2.3, z=26.4); nightlamp = dict(x=1.7, z=19.6)

# ---------------------------------------------------------------- 4 the vault, 3.2 m down. what stands there is measured from its own floor
S(VAULT, -10, -12.4, -1.2, -12.0); S(VAULT, 1.2, -12.4, 10, -12.0); S(VAULT, -1.2, -12.4, 1.2, -12.0, when=6, clear=1)
for x in (-3.6, 3.6):
    for z in (-16.5, -22.5): S(VAULT, x - .45, z - .45, x + .45, z + .45)
S(VAULT, -10, -27, -9.3, -12.4); S(VAULT, 9.3, -27, 10, -12.4); S(VAULT, -10, -27, 10, -26.3); S(VAULT, -1.3, -20.4, 1.3, -18.6, 1.0); S(VAULT, -10, -9.0, -9.3, -7, 1.6); S(VAULT, 8.4, -8.2, 10, -7, .9)
lock = dict(x=6.6, y=1.5, z=-11.9)
dens = [dict(x=-9.35, z=-16, yaw=90), dict(x=-9.35, z=-24, yaw=90), dict(x=9.35, z=-16, yaw=-90), dict(x=9.35, z=-24, yaw=-90), dict(x=-5, z=-26.35, yaw=0), dict(x=5, z=-26.35, yaw=0)]
rug(-1.1, -18.4, 1.1, -13.2)

# ---------------------------------------------------------------- who listens. kind: guard asleep in a chair, worm on patrol, walker = guard walking in his sleep
listeners = [dict(kind='worm', room=MAZE, path=[[-14.3, 1.2], [-14.3, 10.4]]), dict(kind='worm', room=MAZE, path=[[-20.8, 10.6], [-20.8, .8]]),
             dict(kind='guard', room=STORM, path=[[-10.5, 31.55]], yaw=120), dict(kind='guard', room=STORM, path=[[-4.35, 22.45]], yaw=180), dict(kind='guard', room=STORM, path=[[-3.7, 28.95]], yaw=200),
             dict(kind='guard', room=GLASS, path=[[5.15, 30.35]], yaw=180),
             dict(kind='worm', room=VAULT, path=[[-6.5, -9.6], [-1.5, -10.6]]), dict(kind='worm', room=VAULT, path=[[7.5, -9.4], [3.0, -10.8]]),
             dict(kind='walker', room=VAULT, path=[[-6.4, -14.4], [6.4, -14.4], [6.4, -24.4], [-6.4, -24.4]])]
for l in listeners: l['path'] = [dict(x=a, z=b) for a, b in l['path']]; l.setdefault('yaw', 0)
papers = [(MAZE, -8.3, 1.4), (MAZE, -8.7, 9.6), (MAZE, -14.9, 5.6), (STORM, -2.6, 16.6), (STORM, -4.6, 25.6), (STORM, -10.4, 20.5), (GLASS, 2.0, 18.3), (GLASS, 9.0, 23.2), (VAULT, -3.2, -7.8), (VAULT, 3.6, -8.0), (VAULT, -7.0, -20.0), (VAULT, 7.0, -19.0)]
plates = [(HALL, 3.2, 1.35, 8.80, 0), (HALL, -5.80, 3.75, 13.1, 90), (MAZE, -21.93, 1.5, 11.0, 90), (MAZE, -14.5, 1.5, 11.93, 180), (STORM, -11.93, 1.45, 24.6, 90), (GLASS, 14.93, 1.5, 26.2, -90), (VAULT, -9.25, DEEP + 1.2, -8.0, 90), (VAULT, 0, DEEP + 1.15, -20.46, 180)]
MAP = dict(deep=DEEP, solids=solids, rugs=rugs, doors=doors, enter=enter, rows=ROWS, caseWidth=CASE, gapWidth=GAP, rowThick=THICK, finds=finds, answers=answers, storms=storms, panes=panes, mirrors=mirrors, flowers=flowers, moth=moth, nightlamp=nightlamp, lamp=lock,
           dens=dens, listeners=listeners, papers=[dict(room=r, x=x, z=z) for r, x, z in papers], plates=[dict(room=r, x=x, y=y, z=z, yaw=a) for r, x, y, z, a in plates])
if __name__ == '__main__':
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Starter/Assets/LibraryHall/Resources/LibraryWings.json')
    json.dump(MAP, open(out, 'w', encoding='utf-8', newline='\n'), ensure_ascii=False, separators=(',', ':')); print('solids', len(solids), 'mirrors', [m['yaw'] for m in mirrors])
