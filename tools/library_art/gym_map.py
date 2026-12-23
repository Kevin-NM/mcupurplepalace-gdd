# Level 05: the whole course in one place. The game, the proof runner and the Blender models all read what this file writes (GymLayout.json).
# Units are metres. x right, y up, z forward (north). The purple fog is the floor at y = 0; the camera always looks roughly north, so only three walls are ever seen.
# python gym_map.py [folder]
import json, sys
B, CO, ST, FL, EN, BA, HO, FA, SU, PO, RO, PA = [], [], [], [], [], [], [], [], [], [], [], []
OX, OZ, WEST = [0.], [0.], [False]      # where the section being written starts, and whether it runs west (then x is counted backwards)
def at(x, z, west=False): OX[0], OZ[0], WEST[0] = x, z, west
X = lambda x: OX[0] - x if WEST[0] else OX[0] + x
Z = lambda z: OZ[0] + z
YAW = lambda a: (360 - a) % 360 if WEST[0] else a
MODE = dict(still=0, slide=1, drawer=2, crumble=3, red=4, blue=5, sink=6, spring=7, bridge=8, doomed=9, board=10)
def block(skin, x, y, z, w, d, h=1.0, mode='still', sec=0, move=(0, 0, 0), period=0., phase=0., power=0., round_=False, hard=True):
    """x, z = middle, y = top. w along x, d along z, h downwards"""
    B.append(dict(skin=skin, x=X(x), y=y, z=Z(z), w=w, d=d, h=h, mode=MODE[mode], sec=sec, mx=-move[0] if WEST[0] else move[0], my=move[1], mz=move[2], period=period, phase=phase, power=power, round=round_, hard=hard)); return len(B) - 1
def coin(x, y, z): CO.append(dict(x=X(x), y=y + .75, z=Z(z)))
def line(a, b, n): [coin(*(a[i] + (b[i] - a[i]) * (k / max(1, n - 1)) for i in range(3))) for k in range(n)]
def arc(a, b, rise, n):
    for k in range(n): t = (k + 1) / (n + 1); coin(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t + 4 * rise * t * (1 - t), a[2] + (b[2] - a[2]) * t)
def star(x, y, z, how): ST.append(dict(x=X(x), y=y + 1.0, z=Z(z), how=how))
def flag(x, y, z, yaw, name): FL.append(dict(x=X(x), y=y, z=Z(z), yaw=YAW(yaw), name=name))
def foe(kind, x, y, z, bx=None, bz=None, yaw=0, **k): d = dict(kind=kind, x=X(x), y=y, z=Z(z), bx=X(x if bx is None else bx), bz=Z(z if bz is None else bz), yaw=YAW(yaw), period=0., phase=0., speed=0., reach=0., r=.55); d.update(k); EN.append(d)
def bar(x, y, z, yaw): BA.append(dict(x=X(x), y=y, z=Z(z), yaw=YAW(yaw), r=0.))
def hoop(x, y, z, yaw, r=1.5): HO.append(dict(x=X(x), y=y, z=Z(z), yaw=YAW(yaw), r=r))
def fan(x, z, y0, y1, r=2.2, v=7.5): FA.append(dict(x=X(x), z=Z(z), y0=y0, y1=y1, r=r, v=v))
def suit(x, y, z): SU.append(dict(x=X(x), y=y + .9, z=Z(z)))
def cam(x, z, yaw, pitch, dist): RO.append(dict(x=X(x), z=Z(z), yaw=yaw, pitch=pitch, dist=dist))
def go(act, x, y, z, r=1.2, wait=0): PA.append(dict(act=act, x=X(x), y=y, z=Z(z), r=r, wait=wait))

# ================================================================ 1 locker room, going east: walk, jump, the first crab; drawers that slide out; then lockers that ride up and down
at(-60, -35); block('locker_floor', 9, 2, 0, 18, 14, 2.4, sec=0); flag(2.4, 2, 0, 90, '更衣室')
block('bench', 6.4, 2.5, -3.8, 3.4, 1.0, .5, sec=0); block('bench', 12.0, 2.5, 3.6, 3.4, 1.0, .5, sec=0); block('basket', 15.8, 3.1, -5.0, 2.0, 2.0, 1.1, sec=0)
block('locker_row', 10, 5.4, 8.2, 20, 2.0, 4.4, sec=0)                                       # its roof is the first secret: a crab or a high jump gets you up there
foe('crab', 11.0, 2, -5.6, bz=-2.7, speed=1.2); line((4.6, 2, 0), (9, 2, 0), 4); line((4, 5.4, 8.2), (18, 5.4, 8.2), 6); star(1.6, 5.4, 8.2, '置物櫃頂上')
block('locker_box', 21.5, 3.2, 0, 4.0, 6.0, 1.6, sec=0); arc((17.6, 2, 0), (21, 3.2, 0), .9, 3)
block('drawer', 27, 4.2, .5, 3.4, 3.6, .8, 'drawer', 0, (0, 0, 4.6), 4.6, 0.); block('drawer', 32.2, 5.0, .5, 3.4, 3.6, .8, 'drawer', 0, (0, 0, 4.6), 4.6, .45); block('drawer_wall', 29.6, 7.6, 6.6, 9.6, 1.8, 5.4, sec=0)
block('locker_floor2', 39.6, 5, 0, 8.4, 9.0, 1.8, sec=0); foe('crab', 38.0, 5, -3.2, bz=3.2, speed=2.0); foe('crab', 41.4, 5, 3.2, bz=-3.2, speed=2.0); coin(39.7, 5, -2.6); coin(39.7, 5, 2.6); block('bench', 39.6, 5.5, 4.0, 3.4, 1.0, .5, sec=0)
block('locker_lift', 46.4, 5.0, 0, 4.0, 5.2, 1.8, 'slide', 0, (0, 2.0, 0), 5.6, 0.); block('locker_lift', 51.8, 6.0, 0, 4.0, 5.2, 1.8, 'slide', 0, (0, 2.4, 0), 5.6, .5); arc((46.4, 7, 0), (51.6, 8.4, 0), 1.0, 2)

# ================================================================ 2 basketball: balls that cross, spring pads and dunks, a ball machine, balls that come straight at you, springs in a row
block('mat_box', 58.2, 8, 0, 6.0, 7.0, 1.6, sec=1); flag(58.0, 8, 0, 90, '籃球場')
block('court', 69.6, 4, 0, 12.0, 14.0, 1.6, sec=1); foe('ball', 67.4, 4, -5.5, bz=5.5, period=4.4, r=1.15); foe('ball', 72.0, 4, -5.5, bz=5.5, period=4.4, phase=.5, r=1.15); line((65.2, 4, 4), (74, 4, 4), 4); line((65.2, 4, -4), (74, 4, -4), 4)
block('pad', 77.4, 3.9, 0, 3.0, 3.6, .8, 'spring', 1, power=16.2); hoop(80.2, 9.6, 0, 90); arc((77.4, 5.5, 0), (83.2, 7.4, 0), 2.0, 3)
block('court_round', 85.8, 7.2, 0, 9.0, 9.0, 1.4, sec=1, round_=True); foe('crab', 85.8, 7.2, -2.4, bz=2.4, speed=1.6); block('pad', 85.8, 7.7, -6.6, 2.6, 2.6, .9, 'spring', 1, power=15.0); hoop(85.8, 16.4, -6.6, 90, 1.6)      # the high hoop: pound the pad for a super bounce
block('court', 98.8, 5, 0, 12.0, 13.0, 1.6, sec=1); foe('gun', 103.8, 5, 0, yaw=270, period=2.2, speed=7.5, reach=11.); arc((90.2, 7.2, 0), (93.8, 5, 0), .8, 3); line((95, 5, 4.5), (102, 5, 4.5), 4); line((95, 5, -4.5), (102, 5, -4.5), 4)
block('court_alley', 113.6, 5, 0, 14.0, 7.6, 1.6, sec=1); foe('ball', 119.4, 5, -1.9, bx=108.0, period=5.0, r=1.05); foe('ball', 119.4, 5, 1.9, bx=108.0, period=5.0, phase=.5, r=1.05); line((108.5, 5, 0), (118.5, 5, 0), 5)
block('pad', 123.4, 4.8, 0, 3.0, 3.4, .8, 'spring', 1, power=15.4); block('pad', 130.0, 6.4, 0, 3.0, 3.4, .8, 'spring', 1, power=15.4); hoop(126.7, 10.0, 0, 90); arc((130, 8.4, 0), (136, 8.6, 0), 2.0, 3)

# ================================================================ 3 gymnastics, going north: mats that turn over whenever you jump, swinging from bar to bar, then both together
at(78, -35); block('mat_box', 0, 7.4, 0, 9.0, 8.0, 1.6, sec=2); flag(0, 7.4, -1.0, 0, '體操館')
def pair(z, y, sec=2, gap=2.4): block('flip_red', -gap, y, z, 4.0, 3.6, .5, 'red', sec); block('flip_blue', gap, y, z, 4.0, 3.6, .5, 'blue', sec)
for k in range(4): pair(6.3 + 4.7 * k, 7.4); coin(-2.4 if k % 2 else 2.4, 7.4, 6.3 + 4.7 * k)
block('gym_floor', 0, 8, 27.9, 13.0, 8.0, 1.6, sec=2); block('horse', -4.2, 9.1, 26.9, 1.2, 2.6, 1.1, sec=2); foe('crab', -2.0, 8, 28.9, bx=4.0, speed=1.7)
for z in (36.1, 41.9, 47.7): bar(0, 10.9, z, 0); coin(0, 10.6, z - 2.7)
block('beam', 8.2, 9.4, 37.7, 1.5, 13.0, .7, sec=2); block('beam', 8.2, 9.4, 49.1, 1.5, 6.0, .7, sec=2); line((8.2, 9.4, 33.5), (8.2, 9.4, 50.5), 6)          # the other way round: a beam for those who do not trust the bars
block('flip_blue', -6.0, 8.4, 34.1, 3.2, 3.2, .5, 'blue', 2); block('flip_red', -8.4, 8.6, 38.7, 3.2, 3.2, .5, 'red', 2); star(-8.4, 8.6, 38.7, '翻面墊的反面')
block('gym_floor2', 0, 8, 56.6, 11.0, 7.0, 1.6, sec=2); foe('crab', 3.4, 8, 56.0, bx=-3.4, speed=2.2)
pair(63.4, 8.4); pair(68.2, 9.0); coin(2.4, 8.4, 63.4); coin(-2.4, 9.0, 68.2); bar(0, 12.0, 74.4, 0); coin(0, 11.8, 74.4); pair(81.0, 9.0); coin(2.4, 9.0, 81.0); coin(-2.4, 9.0, 81.0)

# ================================================================ 4 boxing ring: three kettlebell bulls. a bridge comes down when they are gone
at(78, 57); block('ring', 0, 8, 0, 15.0, 14.0, 2.4, sec=3); flag(0, 8, -4.6, 0, '擂台'); [block('post', a * 6.9, 10.2, b * 6.4, .8, .8, 2.2, sec=3) for a in (-1, 1) for b in (-1, 1)]
for x, z, w, d in ((0, 6.4, 13.0, .16), (6.9, 0, .16, 12.0), (-6.9, -4.5, .16, 3.0), (-6.9, 4.5, .16, 3.0), (-4.65, -6.4, 3.7, .16), (4.65, -6.4, 3.7, .16)): block('rope', x, 10.0, z, w, d, 2.0, sec=3)      # the ropes hold you in; open towards the mats and the bridge
for x, z in ((-3.8, .8), (3.8, .8), (0, 4.2)): foe('bull', x, 8, z, yaw=180, speed=9.0, reach=6.6)
foe('glove', 6.6, 8, -2.6, yaw=270, period=3.4, phase=0., reach=3.6); foe('glove', 6.6, 8, 3.0, yaw=270, period=3.4, phase=.5, reach=3.6)
at(78, 57, True); block('bridge', 10.4, 8, 0, 5.6, 4.4, .5, 'bridge', 3)

# ================================================================ 5 pool, going west: floats that sink, lane floats that slide, both with the ball machine watching, a diving board
block('tiles', 16, 7.6, 0, 5.6, 10.0, 1.6, sec=4); flag(16, 7.6, 0, 90, '泳池'); PO.append(dict(x0=X(75), z0=Z(-13), x1=X(13), z1=Z(12.4), y=4.6))
for x, z in ((21.4, 0), (25.6, 2.4), (29.8, -1.2)): block('float', x, 6.4, z, 3.4, 2.6, .4, 'sink', 4); coin(x, 6.4, z)
block('lane', 34.2, 6.6, -2, 3.2, 3.2, .7, 'slide', 4, (0, 0, 4.0), 5.2, 0.); block('lane', 38.6, 6.6, 2, 3.2, 3.2, .7, 'slide', 4, (0, 0, -4.0), 5.2, .25)
block('tiles', 45.2, 7.0, 0, 6.4, 8.0, 1.6, sec=4); foe('crab', 44.0, 7.0, -2.8, bz=2.8, speed=2.0); foe('gun', 53.2, 6.0, 8.8, yaw=180, period=2.6, speed=7.0, reach=17.)
for x, z in ((51.0, .6), (55.2, -1.8)): block('float', x, 6.2, z, 3.4, 2.6, .4, 'sink', 4); coin(x, 6.2, z)
block('lane', 59.8, 6.4, -2.4, 3.2, 3.2, .7, 'slide', 4, (0, 0, 4.4), 4.6, 0.); block('lane', 64.4, 6.4, 2.4, 3.2, 3.2, .7, 'slide', 4, (0, 0, -4.4), 4.6, .5)
block('tiles', 70.6, 7.0, 0, 6.0, 8.0, 1.6, sec=4); foe('crab', 71.6, 7.0, -3.0, bz=.8, speed=1.5); block('board', 70.6, 7.7, 6.2, 2.4, 5.6, .4, 'board', 4, power=17.4); block('step', 70.6, 7.35, 3.0, 2.4, 1.2, .8, sec=4); arc((70.6, 9.2, 8.2), (70.6, 11, 14.4), 3.0, 4)

# ================================================================ 6 badminton, still west: put the shuttlecock on, hold jump to drift, ride the air from the floor fans, hop the nets under fire
at(78 - 70.6, 57 + 18.4, True); block('badminton', 0, 11, 0, 11.0, 9.0, 1.6, sec=5); flag(-1.0, 11, -1.0, 90, '羽球場'); suit(3.6, 11, 0); line((6.6, 10.6, 0), (13.6, 9.4, 0), 4)
block('badminton', 21, 8.4, 0, 12.0, 9.0, 1.6, sec=5); block('net', 19.6, 10.0, 0, .3, 7.6, 1.6, sec=5); foe('gun', 26.0, 8.4, 2.4, yaw=270, period=2.4, speed=8.0, reach=10.); suit(22.4, 8.4, -2.8)
fan(31.4, 0, 2, 14.2); fan(38.6, 0, 2, 16.4); [coin(31.4, 8.4 + 1.6 * k, 0) for k in range(4)]; [coin(38.6, 10.8 + 1.6 * k, 0) for k in range(4)]; block('chair', 38.6, 15.6, 7.0, 2.6, 2.2, .6, sec=5); star(38.6, 15.6, 7.0, '裁判椅')
block('badminton', 49.0, 13.4, 0, 10.0, 9.0, 1.6, sec=5); block('net', 49.6, 15.0, 0, .3, 7.6, 1.6, sec=5); suit(46.0, 13.4, 3.0); foe('crab', 52.0, 13.4, -2.8, bz=2.8, speed=1.8)
fan(59.6, -2.2, 3, 13.6, 2.0); fan(65.4, 2.2, 3, 15.4, 2.0); [coin(59.6, 9.4 + 1.6 * k, -2.2) for k in range(3)]; [coin(65.4, 11 + 1.6 * k, 2.2) for k in range(3)]

# ================================================================ 7 the stands, back east: the fog gets up and comes after you. run, and dunk it
at(-70, 57 + 18.4)
def st(x, y, w, d=7.0, z=0): return block('stand', x, y, z, w, d, 1.8, 'doomed', 6)
block('corner', 0, 12.6, 3.0, 10.0, 15.0, 1.8, sec=6); at(-70, 57 + 18.4 + 14); st(3.4, 12.6, 8.0, 8.0); flag(1.0, 12.6, -6.0, 60, '大逃跑')
st(13.6, 12.6, 9.0); line((10.6, 12.6, 0), (16.6, 12.6, 0), 4); foe('crab', 14.6, 12.6, -2.2, bz=2.2, speed=1.8)
st(25.8, 13.6, 9.0, 6.0); foe('ball', 25.8, 13.6, -2.2, bz=2.2, period=3.0, r=1.0); arc((18.4, 12.6, 0), (21.0, 13.6, 0), 1.0, 2)
block('pad', 33.6, 12.6, 0, 3.4, 4.4, .8, 'spring', 6, power=15.0); arc((33.6, 14.6, 0), (39.4, 15.6, 0), 2.2, 4); st(42.2, 15.4, 8.0); st(53.2, 14.2, 8.6, 6.0); line((50.2, 14.2, 0), (56.2, 14.2, 0), 4)
block('flip_blue', 61.0, 14.2, 0, 3.8, 5.0, .5, 'blue', 6); block('flip_red', 66.2, 14.2, 0, 3.8, 5.0, .5, 'red', 6); block('flip_blue', 71.4, 14.8, 0, 3.8, 5.0, .5, 'blue', 6); [coin(x, y, 0) for x, y in ((61, 14.2), (66.2, 14.2), (71.4, 14.8))]
st(80.0, 14.4, 9.0, 8.0); foe('crab', 81.6, 14.4, -2.6, bz=2.6, speed=2.4); st(91.6, 13.2, 9.0, 6.0); foe('ball', 92.6, 13.2, -2.0, bz=2.0, period=2.8, r=1.0); block('pad', 99.4, 12.4, 0, 3.4, 4.4, .8, 'spring', 6, power=15.6); arc((99.4, 14.6, 0), (105.6, 15.6, 0), 2.4, 4)
st(109.0, 15.4, 9.0); line((105.6, 15.4, 0), (112.4, 15.4, 0), 5); st(121.4, 14.4, 10.0, 8.0); line((117.4, 14.4, 0), (125.4, 14.4, 0), 6); block('trampoline', 131.2, 13.8, 0, 5.4, 6.4, .9, 'spring', 6, power=21.5)
FINAL = dict(x=X(141.6), y=23.4, z=Z(0), r=3.2, from_x=X(4.0), to_x=X(128.0))

# ================================================================ camera keys along the way: looking (yaw, 0 = north), how steep, how far
at(0, 0)
for k in ((-60, -35, 18, 34, 14.5), (-46, -35, 18, 34, 15), (-33, -34.5, 16, 33, 15.5), (-20, -35, 16, 35, 15.5), (-10, -35, 14, 33, 16.5), (0, -35, 14, 36, 16.5), (10, -35, 14, 37, 17.5), (18, -35, 14, 32, 18), (26, -35, 12, 34, 18), (39, -35, 14, 37, 17), (54, -35, 16, 36, 16.5), (66, -34, 10, 33, 18), (77, -34, 0, 37, 16),
          (78, -20, 0, 39, 16), (78, -7, 0, 37, 16.5), (78, 6, 0, 30, 17.5), (78, 21, 0, 36, 16.5), (78, 36, 0, 33, 17), (78, 47, -4, 34, 17), (78, 57, -10, 42, 18), (68, 57, -16, 38, 17), (62, 57, -16, 36, 16.5), (48, 57, -16, 37, 17.5), (33, 57, -14, 36, 17), (20, 57, -14, 37, 17.5), (8, 57, -4, 36, 17), (7.4, 63, 4, 32, 18), (7.4, 75, -18, 34, 17.5),
          (-4, 75.4, -18, 33, 19), (-14, 75.4, -18, 35, 17.5), (-25, 75.4, -18, 27, 20), (-34, 75.4, -18, 28, 19.5), (-42, 75.4, -18, 34, 17), (-55, 75.4, -14, 28, 19), (-66, 76, 0, 33, 18), (-68, 86, 26, 34, 17), (-58, 89.4, 34, 33, 17), (-30, 89.4, 36, 32, 17.5), (0, 89.4, 36, 32, 17.5), (30, 89.4, 36, 32, 17.5), (50, 89.4, 38, 31, 17.5), (62, 89.4, 46, 26, 18)): cam(*k)

# ================================================================ the plain way through, for the automatic runners of the proof. r = how far from the spot still counts
at(-60, -35); go('run', 15, 2, 0, 1.0); go('jump', 21, 3.2, 0, 1.8); go('jump', 27, 4.2, .5, 1.6, 5); go('jump', 32.2, 5, .5, 1.6, 5); go('jump', 37.4, 5, 0, 2.0); go('run', 42.6, 5, 0, .8, 3); go('jump', 46.4, 6, 0, 1.6, 5); go('jump', 51.6, 7, 0, 1.6, 5); go('jump', 57.4, 8, 0, 2.2)
go('run', 60.4, 8, 0, .8); go('jump', 65.0, 4, 0, 1.2, 4); go('run', 74.6, 4, 0, 1.0, 5); go('spring', 85.8, 7.2, 0, 3.6); go('run', 89.0, 7.2, 0, .9); go('jump', 95.6, 5, -2.8, 2.0); go('run', 103.0, 5, -3.0, 1.0); go('jump', 109.0, 5, 0, 2.0, 3); go('run', 119.4, 5, 0, .9, 5); go('spring2', 137.6, 7.4, 0, 3.6)
at(78, -35); go('run', 0, 7.4, 2.9, .9); go('flip', 0, 7.4, 6.3, 3.2); go('flip', 0, 7.4, 11.0, 3.2); go('flip', 0, 7.4, 15.7, 3.2); go('flip', 0, 7.4, 20.4, 3.2); go('jump', 0, 8, 26.1, 2.2); go('run', 0, 8, 31.0, .7, 5); go('bar', 0, 9.6, 36.1, .5); go('bar', 0, 9.6, 41.9, .5); go('bar', 0, 9.6, 47.7, .5); go('jump', 0, 8, 55.6, 2.4); go('run', 0, 8, 59.2, .7, 4)
go('flip', 0, 8.4, 63.4, 3.2); go('flip', 0, 9.0, 68.2, 3.2); go('bar', 0, 10.6, 74.4, .5); go('flip', 0, 9.0, 81.0, 3.2); go('jump', 0, 8, 87.4, 2.4)
at(78, 57, True); go('fight', 0, 8, 0, 7.0); go('run', 6.4, 8, 0, .9); go('run', 16, 7.6, 0, 2.0); go('run', 18.0, 7.6, 0, .7); go('jump', 21.4, 6.4, 0, 1.3, 3); go('jump', 25.6, 6.4, 2.4, 1.3, 3); go('jump', 29.8, 6.4, -1.2, 1.3, 3); go('jump', 34.2, 6.6, 0, 1.6, 6); go('jump', 38.6, 6.6, 0, 1.6, 6); go('jump', 43.8, 7, 0, 2.2, 6); go('run', 47.6, 7, .4, .7, 3)
go('jump', 51.0, 6.2, .6, 1.3, 4); go('jump', 55.2, 6.2, -1.8, 1.3, 4); go('jump', 59.8, 6.4, 0, 1.6, 6); go('jump', 64.4, 6.4, 0, 1.6, 6); go('jump', 69.6, 7, 0, 2.2, 6); go('run', 70.6, 7.7, 4.6, .7); go('spring', 70.6, 11, 16.4, 3.4)
at(78 - 70.6, 57 + 18.4, True); go('run', 3.6, 11, 0, .8); go('run', 4.6, 11, 0, .6); go('float', 17.4, 8.4, -1, 2.4); go('jump', 22.0, 8.4, -1, 2.2); go('run', 25.8, 8.4, -1, .8, 3); go('float', 31.4, 12, 0, 1.5); go('float', 38.6, 14, 0, 1.5); go('float', 46.6, 13.4, 0, 2.6); go('jump', 52.0, 13.4, 0, 1.9, 2); go('run', 53.2, 13.4, -1, .7); go('float', 59.6, 11.6, -2.2, 1.4); go('float', 65.4, 13, 2.2, 1.4); go('float', 75.6, 12.6, 1, 3.6)
at(-70, 57 + 18.4 + 14); go('run', 0, 12.6, -5, 1.4); go('run', 6.6, 12.6, 0, .8); go('jump', 11.8, 12.6, 0, 2.0); go('run', 17.4, 12.6, 0, .8, 3); go('jump', 23.4, 13.6, 0, 2.0); go('run', 29.4, 13.6, 0, .8, 3); go('spring', 41.2, 15.4, 0, 3.4); go('run', 45.4, 15.4, 0, .8); go('jump', 50.8, 14.2, 0, 2.2); go('run', 56.8, 14.2, 0, .7)
go('flip', 61, 14.2, 0, 1.6); go('flip', 66.2, 14.2, 0, 1.6); go('flip', 71.4, 14.8, 0, 1.6); go('jump', 77.8, 14.4, 0, 2.4); go('run', 83.7, 14.4, 0, .8, 3); go('jump', 89.4, 13.2, 0, 2.2, 3); go('run', 95.3, 13.2, 0, .8, 3); go('spring', 108, 15.4, 0, 3.6); go('run', 112.8, 15.4, 0, .8); go('jump', 119, 14.4, 0, 2.4); go('run', 125.8, 14.4, 0, .8); go('dunk', 141.6, 23, 0, 4.0)

DATA = dict(blocks=B, coins=CO, stars=ST, flags=FL, foes=EN, bars=BA, hoops=HO, fans=FA, suits=SU, pools=PO, cams=RO, path=PA, final=FINAL)
if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else '.'; json.dump(DATA, open(out + '/GymLayout.json', 'w'), separators=(',', ':')); print('blocks', len(B), 'coins', len(CO), 'foes', len(EN), 'path', len(PA))
