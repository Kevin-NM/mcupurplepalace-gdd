# Level 14: everything outside the old garden wall, in one place. The rules (GardenSim), the proof and the Blender models (garden_wilds.py) all read these numbers.
#   python tools/library_art/garden_map.py      writes GardenWilds.json next to the other level data
# Level space: x right, y up, z forward. Flat ground is y = 0; anything higher is a block (kind 0 box, 1 round) or a slope (kind 3, rises from y0 to y1 along its own +z).
import json, math, os, random
PI = math.pi
blocks, anchors, leaves, ponds, trail = [], [], [], [], []


def block(name, x0, x1, z0, z1, y0=0, y1=3., steady=1): blocks.append(dict(name=name, kind=0, x=(x0 + x1) / 2, z=(z0 + z1) / 2, hx=(x1 - x0) / 2, hz=(z1 - z0) / 2, y0=y0, y1=y1, yaw=0, steady=steady))
def post(name, x, z, r, y1=3., y0=-1., steady=0): blocks.append(dict(name=name, kind=1, x=x, z=z, hx=r, hz=r, y0=y0, y1=y1, yaw=0, steady=steady))
def slope(name, x, z, hx, hz, lo, hi, yaw=0., steady=1): blocks.append(dict(name=name, kind=3, x=x, z=z, hx=hx, hz=hz, y0=lo, y1=hi, yaw=yaw, steady=steady))
def anchor(name, x, y, z, r=0., a=0.): anchors.append(dict(name=name, x=x, y=y, z=z, r=r, a=a))
def bush(sp, x, y, z, r, n, size, ry=0, rz=0, part=-1): leaves.append(dict(species=sp, x=x, y=y, z=z, rx=r, ry=ry or r * .8, rz=rz or r, count=n, size=size, part=part))
def pond(name, y, pts): ponds.append(dict(name=name, y=y, dots=[dict(x=round(a, 3), z=round(b, 3)) for a, b in pts]))


GATES = dict(west=(-21., -10.5, 1), east=(21., -6.8, 1), north=(7.3, 21., 0), back=(-13.5, 21., 0))   # the third number: 1 when you walk through along x
GATE_W = 1.35
VALLEY = (-60., -21., -26., 4.)
GROVE = (21., 62., -24., 10.)
PEAK = (-4., 24., 21., 62.)
TRAIL = (-22., -4., 21., 62.)

# ---------------------------------------------------------------- west: the valley of the water wheel
CREEK = [(-36.6, 5), (-36.3, 0), (-36.9, -6), (-36.4, -12), (-36.8, -18), (-36.3, -23), (-36.6, -27), (-31.2, -27), (-30.6, -22), (-31.4, -16), (-30.9, -10), (-31.6, -4), (-31.0, 1), (-31.4, 5)]
PLATEAU, LEDGE = 2.4, 4.6
MILL = (-43.6, -38.8, -9.4, -3.0)        # x0 x1 z0 z1
WHEEL = (-37.3, 1.55, -6.2, 2.15)        # x y z radius
MILLDOOR = (-40.4, -9.4, .95, 2.3)       # x z half width, height
HEAP = (-51.6, -11.0, 1.55, 2.5)         # x z half width, half length; rises towards -x


def valley():
    x0, x1, z0, z1 = VALLEY
    pond('creek', 0, CREEK)
    block('cliff', x0 - 1, x1, z1, z1 + 1.2, -2, 12); block('cliff', x0 - 1, x1, z0 - 1.2, z0, -2, 12); block('cliff', x0 - 1.2, x0, z0, z1, -2, 12)
    mx0, mx1, mz0, mz1 = MILL; px = -44.6
    # the plateau on the far bank, with a notch where the mill's ramp comes out
    block('plateau', x0, px, z0, z1, -1, PLATEAU); block('plateau', px, mx0, z0, z1, -1, PLATEAU)
    block('ledge', x0, -54.2, -15.5, -6.5, -1, LEDGE)
    dx, dz, hw, dh = MILLDOOR
    block('mill', mx0, dx - hw, mz0 - .16, mz0 + .16, -1, 4.6, 0); block('mill', dx + hw, mx1 + .2, mz0 - .16, mz0 + .16, -1, 4.6, 0); block('mill', dx - hw, dx + hw, mz0 - .16, mz0 + .16, dh, 4.6, 0)
    block('mill', mx1, mx1 + .3, mz0, mz1, -1, 4.6, 0); block('mill', mx0, mx1 + .3, mz1, mz1 + .3, -1, 4.6, 0)
    block('mill', mx0 - .3, mx0, mz0, -6.4, PLATEAU, 6.2, 0); block('mill', mx0 - .3, mx0, -4.4, mz1, PLATEAU, 6.2, 0)
    slope('ramp', -42.0, -5.4, 1.0, 1.7, 0, PLATEAU, -PI / 2)          # inside the mill, up to the plateau
    block('millstone', -43.4, -42.4, -8.9, -7.9, -1, 1.0, 0)
    anchor('milldoor', dx, 0, dz, hw, dh); anchor('wheel', WHEEL[0], WHEEL[1], WHEEL[2], WHEEL[3]); anchor('dam', -33.8, 0, 2.6, 2.4)
    anchor('heapV', HEAP[0], PLATEAU, HEAP[1], HEAP[2], HEAP[3]); anchor('stamen0', -57.0, LEDGE + 1.0, -11.0)
    post('maple', -51.2, -14.2, .4, 6, 2)
    for x, z in ((-24.4, -2.6), (-26.5, 1.4), (-23.6, -20.6), (-28.4, -23.6), (-41.5, -23.4), (-39.4, 1.4)): post('tree', x, z, .36)
    for x, z in ((-47.0, 1.0), (-58.0, 0.6), (-57.4, -22.4), (-47.4, -22.6)): post('tree', x, z, .36, 6, 2)
    for x, z in ((-23.8, -12.9), (-28.9, -7.2), (-38.0, -13.6)): post('lamp', x, z, .28, 1.4)
    post('lamp', -46.2, -8.0, .28, 3.8, 2)
    # the frog's flat stone and the tall rock with a pressed flower on top
    post('rock', -26.2, -19.6, 1.5, 2.55); anchor('frog0', -28.3, .55, -17.6, .85); anchor('press0', -26.2, 3.5, -19.6)
    anchor('press1', -47.4, 3.3, -19.4)
    anchor('perch1', -28.7, 0, -9.0); anchor('perch1b', -38.4, 0, -14.6); anchor('perch1c', -47.0, PLATEAU, -10.0)
    anchor('home1', -23.4, 0, -10.5)


# ---------------------------------------------------------------- east: bamboo in the mist, then a greenhouse where it is always spring
FENCE = 40.
HOUSE = (47.2, 58.2, -11.6, -2.4)
FLING = (36.4, 1.2, .95)
FLUNG = (44.4, .4)
BOLT = (FENCE, -14.4, 1.05)
PLOT = (54.8, -7.0, 1.0)


def stand(x, z, r):
    post('bamboo', x, z, r * .92, 7); anchor('bamboo', x, 0, z, r)


def grove():
    x0, x1, z0, z1 = GROVE
    block('cliff', x0, x1 + 1, z1, z1 + 1.2, -2, 12); block('cliff', x0, x1 + 1, z0 - 1.2, z0, -2, 12); block('cliff', x1, x1 + 1.2, z0, z1, -2, 12)
    bx, bz, hw = BOLT
    block('fence', bx - .16, bx + .16, z0, bz - hw, -1, 9, 0); block('fence', bx - .16, bx + .16, bz + hw, z1, -1, 9, 0); block('fence', bx - .16, bx + .16, bz - hw, bz + hw, 2.4, 9, 0)
    anchor('bolt', bx, 0, bz, hw, 2.3)
    # a path that bends twice through the bamboo: gate -> south -> north -> the bent stalk
    for x, z, r in ((25.4, -2.6, 1.5), (24.6, 1.6, 1.7), (28.4, -.6, 1.6), (28.6, 3.4, 1.7), (25.0, 6.4, 1.7), (31.2, 6.6, 1.8), (35.6, 6.4, 1.6), (31.4, 1.2, 1.4), (30.4, -4.2, 1.6),
                    (24.8, -11.6, 1.6), (24.6, -16.4, 1.8), (28.6, -15.2, 1.6), (29.0, -19.6, 1.8), (33.4, -18.2, 1.8), (25.4, -21.0, 1.6), (37.2, -20.2, 1.6), (34.6, -13.4, 1.4), (33.6, -7.6, 1.4), (37.6, -9.6, 1.1), (29.6, -10.6, 1.1)): stand(x, z, r)
    anchor('fling', FLING[0], .34, FLING[1], FLING[2]); anchor('flung', FLUNG[0], 0, FLUNG[1])
    hx0, hx1, hz0, hz1 = HOUSE; dz = -7.0
    block('glass', hx0 - .1, hx0 + .1, hz0, dz - 1.2, -1, 9, 0); block('glass', hx0 - .1, hx0 + .1, dz + 1.2, hz1, -1, 9, 0); block('glass', hx1 - .1, hx1 + .1, hz0, hz1, -1, 9, 0)
    block('glass', hx0, hx1, hz0 - .1, hz0 + .1, -1, 9, 0); block('glass', hx0, hx1, hz1 - .1, hz1 + .1, -1, 9, 0); block('glass', hx0 - .1, hx0 + .1, dz - 1.2, dz + 1.2, 2.5, 9, 0)
    block('table', 48.6, 52.8, -11.3, -10.3, -1, .92, 0); block('table', 48.6, 52.8, -3.7, -2.7, -1, .92, 0)
    anchor('house', (hx0 + hx1) / 2, 0, dz, 6.8); anchor('lantern', 51.4, 1.05, -7.0); post('stand', 51.4, -7.0, .34, .62)
    anchor('plot', PLOT[0], 0, PLOT[1], PLOT[2]); anchor('stamen1', PLOT[0], 1.75, PLOT[1])
    for x, z in ((43.6, 6.8), (59.4, 6.6), (60.2, -17.8), (48.4, -20.4), (43.6, -21.4)): post('tree', x, z, .36)
    for x, z in ((23.4, -8.9), (42.2, -11.4), (45.4, -9.2), (45.4, -4.8)): post('lamp', x, z, .28, 1.4)
    post('hive', 52.6, 4.6, .55, 1.5); anchor('hive', 52.6, 1.3, 4.6)
    anchor('press2', 26.6, 1.0, -13.4); anchor('press3', 56.0, 1.0, 5.4)
    anchor('perch2', 24.0, 0, -5.2); anchor('perch2b', 34.2, 0, 3.4); anchor('perch2c', 49.4, 0, -8.8); anchor('perch2d', 53.0, 0, -4.9)
    anchor('home2', 22.8, 0, -6.8)


# ---------------------------------------------------------------- north: the terraces under the observatory
T1, T2, DECK = 2.0, 5.2, 7.6
DOME = (3.0, 57.2, 3.7, 2.95)            # x z, balcony radius, dome radius
HEAP2 = (3.0, 51.5, 1.5, 2.1)            # rises towards +z
PLATE = (14.6, 38.4, 1.1)
STONE = (7.0, 44.3, 1.05, 2.35)          # the gate the plate opens
TANK = [(15.6 + 3.5 * math.cos(a * PI / 10) * (1 + .05 * math.sin(a * 1.7)), 55.6 + 3.1 * math.sin(a * PI / 10) * (1 + .05 * math.cos(a * 2.1))) for a in range(20)]


def peak():
    x0, x1, z0, z1 = PEAK
    block('cliff', x1, x1 + 1.2, z0, z1 + 1, -2, 16); block('cliff', TRAIL[0] - 1, x1 + 1, z1, z1 + 1.2, -2, 16)
    # foot of the hill: grass, then a slope up to the first terrace
    block('cliff', x0 - .3, x0 + .3, z0, 50.0, -2, 14)
    slope('ramp', 7.3, 27.4, 2.0, 3.6, 0, T1)
    block('terrace', x0, 5.3, 28.6, 48.2, -1, T1); block('terrace', 5.3, 9.3, 31.0, 48.2, -1, T1); block('terrace', 9.3, x1, 28.6, 48.2, -1, T1)
    sx, sz, hw, dh = STONE
    block('curtain', x0, sx - hw, sz - .3, sz + .3, 0, 7.2, 0); block('curtain', sx + hw, x1, sz - .3, sz + .3, 0, 7.2, 0); block('curtain', sx - hw, sx + hw, sz - .3, sz + .3, T1 + dh, 7.2, 0)
    anchor('stone', sx, T1, sz, hw, dh); anchor('plate', PLATE[0], T1, PLATE[1], PLATE[2]); anchor('snowman', 17.8, T1, 33.6)
    # second terrace, with a basin cut into it
    for a, b, c, d in ((x0, 11.6, 48.2, z1), (19.6, x1, 48.2, z1), (11.6, 19.6, 48.2, 52.0), (11.6, 19.6, 59.2, z1)): block('terrace', a, b, c, d, -1, T2)
    pond('tank', T2, TANK); anchor('tank', 15.6, T2, 55.6, 3.0)
    for i in range(7): anchor(f'stepC{i}', 7.7 - .92 * i, T1 + .42 * (i + 1), 47.72, .54)
    # the observatory: a round balcony, the dome wall as short stretches round it, two slits
    cx, cz, R, r = DOME
    post('drum', cx, cz, R, DECK, -1, 1); n = 14
    for k in range(n):
        a = 2 * PI * (k + .5) / n; d = (a + PI / 2 + PI) % (2 * PI) - PI; w = (a + PI + PI) % (2 * PI) - PI
        if abs(d) < .40 or abs(w) < .40: continue
        blocks.append(dict(name='dome', kind=0, x=cx + r * math.cos(a), z=cz + r * math.sin(a), hx=.14, hz=r * math.tan(PI / n) + .06, y0=DECK - .5, y1=DECK + 4, yaw=-a, steady=0))
    anchor('slit', cx, DECK, cz - r, .72, 2.3); anchor('backslit', cx - r, DECK, cz, 1.35, 2.3)
    anchor('heapP', HEAP2[0], T2, HEAP2[1], HEAP2[2], HEAP2[3]); anchor('stamen2', cx, DECK + 1.35, cz + .3); post('scope', cx + .2, cz + 1.5, .55, DECK + 2.4, DECK - 1)
    post('maple', 6.4, 51.6, .4, 9, 5); post('gear', 10.2, 57.6, .9, T2 + 1.5, 4)
    for x, z in ((-1.4, 25.4), (15.6, 24.4), (21.4, 26.0)): post('tree', x, z, .36)
    for x, z in ((-1.2, 33.4), (21.6, 40.6), (-1.6, 41.4)): post('tree', x, z, .32, 6, 1)
    for x, z in ((22.0, 50.4), (21.8, 60.0)): post('tree', x, z, .32, 9, 4)
    for x, z in ((4.7, 23.4), (9.9, 23.4)): post('lamp', x, z, .28, 1.4)
    for x, z in ((4.6, 42.7), (9.4, 42.7)): post('lamp', x, z, .28, T1 + 1.4, 1)
    anchor('press4', 20.6, T1 + 1.0, 46.6); anchor('press5', 21.0, T2 + 1.0, 55.0)
    anchor('perch3', 10.4, 0, 24.0); anchor('perch3b', 11.8, T1, 41.6); anchor('perch3c', 8.6, T2, 50.0); anchor('perch3d', 1.0, DECK, 57.0)
    anchor('home3', 7.3, 0, 22.6)


# ---------------------------------------------------------------- north-west: the back path, run with the fog behind you
RIDGE = 6.6


def back():
    x0, x1, z0, z1 = TRAIL; r = DOME[2]
    block('cliff', x0 - 1.2, x0, z0, z1 + 1, -2, 16)
    anchor('veil', -3.6, T2, 56.7, 1.2, 5.4)                            # the wall of fog that keeps this way shut until the end
    # down from the balcony, along the shelf to the west
    slope('ramp', -2.6, 57.2, 1.25, 2.2, T2, DECK, PI / 2)
    block('terrace', x0, x1, 51.4, z1, -1, T2)
    block('rock', -9.4, -7.4, 51.4, 54.6, 0, 9.5, 0); block('rock', -9.4, -7.4, 59.4, z1, 0, 9.5, 0); anchor('leafwall', -8.4, T2, 57.0, 2.5, .9)
    # the brook across the path
    bx0, bx1 = -18.6, -9.4
    block('cliff', x0, bx0, z0, 51.4, -1, 11.5, 0); block('cliff', bx1, x1, z0, 51.4, -1, 11.5, 0)
    pond('brook', T2, [(bx0 - .6, 45.0), (-14, 44.7), (bx1 + .6, 45.1), (bx1 + .6, 50.4), (-14, 50.7), (bx0 - .6, 50.3)])
    block('terrace', bx0, bx1, 50.2, 51.4, -1, T2); block('terrace', bx0, bx1, 41.4, 45.2, -1, T2)
    # the chasm, bridged by summer leaves
    anchor('void', -14.0, T2 - 1.5, 38.0, 4.7, 3.4)
    for i, (x, z) in enumerate(((-14.6, 40.1), (-13.4, 38.0), (-14.6, 35.9))): anchor(f'span{i}', x, T2 + .10, z, 1.25)
    block('terrace', bx0, bx1, 31.4, 34.6, -1, T2)
    # the last wall: spring steps up to the ridge, then the long slide home
    block('ridge', bx0, bx1, 29.6, 31.4, -1, RIDGE + .9)
    for i in range(5): anchor(f'stepD{i}', -16.2 + .92 * i, T2 + .43 * (i + 1), 31.86, .55)
    slope('ramp', -14.0, 25.4, 4.6, 4.2, 0, RIDGE + .9)
    block('cliff', bx0 - 3.4, bx0, z0, 31.4, -1, 11.5, 0)
    for p in ((3.0, DECK, 57.0), (-.6, DECK, 57.2), (-5.2, T2, 57.2), (-8.4, T2, 57.0), (-12.4, T2, 56.2), (-14.0, T2, 53.0), (-14.0, T2, 50.4), (-14.0, T2, 44.8), (-14.2, T2, 41.6), (-14.0, T2, 38.0), (-14.2, T2, 34.4), (-14.6, T2, 32.4), (-13.0, 7.5, 30.8), (-13.6, 4.6, 26.4), (-13.5, 0., 21.0), (-13.2, 0., 17.4), (-10.6, 0., 15.6)): trail.append(dict(x=p[0], y=p[1], z=p[2]))
    anchor('home4', -5.0, T2, 57.2)
    for i, (x, y, z) in enumerate(((-5.0, T2, 57.2), (-12.6, T2, 56.0), (-14.0, T2, 43.2), (-14.2, T2, 33.8))): anchor(f'safe{i}', x, y, z)
    anchor('press6', -20.4, T2 + 1.0, 60.4)


# ---------------------------------------------------------------- in the old garden: the pumpkin bed beside the cherry, one more frog and the last pressed flower
def home():
    anchor('bed', .7, 0, -5.4, .95); anchor('frog1', -14.6, .55, 11.5, .85); anchor('press7', -17.0, 3.6, 13.6); post('rock', -17.0, 13.6, 1.15, 2.55)
    anchor('home0', -2.2, 0, -10.4); anchor('burrow', -10.4, 0, -11.2)
    for n, (x, z, a) in GATES.items(): anchor('gate_' + n, x, 0, z, GATE_W, a)
    w = GATE_W
    block('cliff', -21.4, -20.8, -27.4, -17.5, -2, 12, 0); block('cliff', 20.8, 21.4, -25.4, -17.5, -2, 12, 0); block('cliff', 21.0, 25.4, 20.6, 21.2, -2, 14, 0); block('cliff', 21.0, 25.2, 9.8, 21.2, -2, 12, 0)
    block('wall', -21.2, -20.8, -17.7, -10.5 - w, -1, 9, 0); block('wall', -21.2, -20.8, -10.5 + w, 21.2, -1, 9, 0); block('wall', 20.8, 21.2, -17.7, -6.8 - w, -1, 9, 0); block('wall', 20.8, 21.2, -6.8 + w, 21.2, -1, 9, 0)
    block('wall', -21.2, -13.5 - w, 20.8, 21.2, -1, 9, 0); block('wall', -13.5 + w, 7.3 - w, 20.8, 21.2, -1, 9, 0); block('wall', 7.3 + w, 21.2, 20.8, 21.2, -1, 9, 0)


def build():
    if not blocks: valley(); grove(); peak(); back(); home()
    return dict(ponds=ponds, blocks=blocks, anchors=anchors, leaves=leaves, trail=trail)


def r3(v): return round(v, 3) if isinstance(v, float) else {k: r3(w) for k, w in v.items()} if isinstance(v, dict) else [r3(w) for w in v] if isinstance(v, list) else v


def write(extra=()):
    d = build(); d['leaves'] = list(extra) or d['leaves']
    here = os.path.dirname(os.path.abspath(__file__)); out = os.path.join(here, '../../Starter/Assets/LibraryHall/Resources/GardenWilds.json')
    if os.path.basename(here) == 'LibraryArt': out = 'GardenWilds.json'
    elif not extra and os.path.exists(out): d['leaves'] = json.load(open(out))['leaves']      # tree crowns come from the Blender script
    json.dump(r3(d), open(out, 'w', newline='\n'), indent=0); print('WILDS blocks', len(blocks), 'anchors', len(anchors), 'ponds', len(ponds), 'clusters', len(d['leaves']))


if __name__ == '__main__': write()
