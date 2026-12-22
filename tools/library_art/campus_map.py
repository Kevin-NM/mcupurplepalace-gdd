# The one plan of the campus: heights, roads, buildings, doors. Models, colliders, ground paint and the paper map all read it.
# x = east, z = north, metres. face = the way a front looks, in degrees (0 north, 90 east, 180 south, 270 west).
# python campus_map.py        writes ../CampusLayout parts into ./campus (heights, ground mask) once the models have written their hits
import json, math, os, sys
import numpy as np
PI = math.pi

# ---------- zones: building centre, size (width, depth), the way it looks, door offset along the front ----------
Z = {}
def zone(i, key, name, title, x, z, w, d, face, door=0., step=.0, reach=8):
    Z[i] = dict(id=i, key=key, name=name, title=title, x=x, z=z, w=w, d=d, face=face, door=door, step=step, reach=reach)
zone(1, 'Info', 'S 資訊大樓', '語法改寫室', 24.5, 81, 16, 11, 252, 0)
zone(2, 'Design', 'M 設計大樓', '靈感滾雪球', -48.5, 99, 17, 10, 90, 0)
zone(3, 'Dining', 'U 第二餐廳', '滑盤特快車', 21.5, 105, 16, 11, 270, 0)
zone(4, 'Soccer', '中央足球場', '曲球破防', -21, 30, 34, 18, 90, -6, 0, 5)
zone(5, 'Gym', 'R 體育館', '地板是紫霧', -16, 68, 24, 13, 180, 0)
zone(6, 'Library', 'Q 應兆紀念圖書館', '靜音金燈・無聲尋書', -15, 108.5, 20, 9, 180, 0)
zone(7, 'Tourism', 'P 觀光語文大樓', '紙雕海關・地球蓋章台', -8, 135, 21, 11, 180, 0)
zone(8, 'Technology', 'AA 科技大樓', '電磁鐵拔河大作戰', 24, 56, 16, 12, 270, 0)
zone(9, 'Network', 'CC 資訊網路大樓', '第一人稱光纖衝浪', -33, 133, 15, 11, 155, 0)
zone(10, 'Society', 'BB 社會科學大樓', '紙雕逆轉法庭', 23, 29, 17, 11, 270, 0)
zone(11, 'Teaching', 'EE 綜合教學大樓', '輪迴考場', 14.5, 133, 16, 11, 200, 0)
zone(12, 'Dorm', 'N 第一宿舍', '半夜奪命敲門聲', -48.5, 55, 19, 9, 90, 0)
zone(13, 'Housing', 'T/O 學生宿舍', '爆倉大搬家', -49.5, 29, 21, 9, 90, 0)
zone(14, 'Garden', '明園', '四季轉盤', -15, 92, 27, 15, 180, 0)
zone(15, 'Stop', '宿舍候車亭', '末班車節拍', -45.6, 8.5, 9, 3, 90, -2.2)
zone(16, 'Side', '側門', '紙片摺疊', -37, -5.5, 12, 2, 0, 0)
zone(17, 'Gate', '正門', '期中期末巨獸', 0, 12, 1.6, 1.6, 180, 0, 0, 7)
def dirv(face): a = math.radians(face); return math.sin(a), math.cos(a)
def local(q, u, v):
    """u to the right when you look at the front from outside, v out of the front, both from the building centre"""
    dx, dz = dirv(q['face']); rx, rz = -dz, dx; return q['x'] + rx * u + dx * v, q['z'] + rz * u + dz * v

# ---------- roads and paths ----------
def smooth(pts, step=1.0):
    P = [np.array(p, float) for p in pts]; P = [2 * P[0] - P[1]] + P + [2 * P[-1] - P[-2]]; out = []
    for a, b, c, d in zip(P, P[1:], P[2:], P[3:]):
        n = max(2, int(np.linalg.norm(c - b) / step))
        for i in range(n): t = i / n; out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out + [P[-2]])
ROAD = smooth([(1.2, 21), (3.5, 29), (6.4, 40), (7.6, 52), (7.6, 65), (8.4, 78), (6.6, 90), (4.4, 101), (.5, 112), (-8, 120), (-18, 121.5), (-27, 118), (-32.5, 109), (-34, 97), (-34.4, 82), (-34.6, 66), (-35.4, 50), (-37, 36), (-37.4, 20), (-37, 8), (-37, -4)])
STREET = np.array([(-140., -21.), (140., -21.)]); RW, SW = 3.1, 4.6          # half widths
RING = (0., 12., 11.2)
def path(*p, w=1.5, s=True): return (smooth(p) if s and len(p) > 2 else np.array(p, float), w)
PATHS = [path((0, -14), (0, 2), w=4.0), path((-10, 11), (-17, 8.6), (-28, 6.6), (-35, 7), w=1.7), path((8, 56), (-35, 56), w=2.2), path((6, 83), (-34, 83), w=1.8),
         path((0, 22), (-2.5, 27), (-4.2, 34), (-4.4, 42), (-3.4, 49), (-1.6, 55.5), w=1.6),                 # boardwalk up the bank
         path((7, 29), (14, 29), w=3.4), path((8, 56), (16, 56), w=3.6), path((8, 78.6), (17, 78.8), w=3.2), path((4, 104.6), (14.5, 105), w=5.0),
         path((-16, 56), (-16, 61), w=5.0), path((-15, 83), (-15, 104), w=1.7), path((-10, 120), (-8.5, 129), w=5.0), path((-1, 114), (6, 120), (11, 126), w=2.4), path((-26, 119), (-29.6, 126.5), w=3.0),
         path((-34, 99), (-43, 99), w=3.2), path((-35, 55), (-43.5, 55), w=3.4), path((-37, 29), (-44.5, 29), w=5.5), path((-37, 8.5), (-44.5, 8.5), w=6.0), path((-10, 24), (-3, 25.5), w=2.0),
         path((-39.5, 70.5), (-34, 70.5), w=2.0), path((-42, -9.5), (42, -9.5), w=5.6)]
RECTS = [(-52.5, 65.8, -39, 75.6), (-30.5, 12.5, -11.5, 47.5)]                    # street court and football pitch, paved on their own

def seg(P, X, Zz, far=12.):
    """distance to a polyline, exact up to far"""
    d = np.full(X.shape, 99.); mesh = X.ndim == 2 and min(X.shape) > 1 and X[0, 0] == X[-1, 0]
    for a, b in zip(P, P[1:]):
        ab = b - a; L = ab @ ab
        if L < 1e-9: continue
        w = ...
        if mesh:
            i0, i1 = np.searchsorted(X[0], (min(a[0], b[0]) - far, max(a[0], b[0]) + far)); j0, j1 = np.searchsorted(Zz[:, 0], (min(a[1], b[1]) - far, max(a[1], b[1]) + far)); w = (slice(j0, j1), slice(i0, i1))
        x, z = X[w], Zz[w]; t = np.clip(((x - a[0]) * ab[0] + (z - a[1]) * ab[1]) / L, 0, 1); d[w] = np.minimum(d[w], np.hypot(x - a[0] - ab[0] * t, z - a[1] - ab[1] * t))
    return d
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def d_road(X, Zz): return np.minimum(seg(ROAD, X, Zz) - RW, np.hypot(X - RING[0], Zz - RING[1]) - RING[2])
def d_path(X, Zz):
    d = np.full(X.shape, 1e9)
    for p, w in PATHS: d = np.minimum(d, seg(p, X, Zz) - w)
    return d

# ---------- heights ----------
def terrace(Zz, k=2.4): return 2.2 * ss(50.5 - k, 50.5 + k, Zz) + 2.4 * ss(78.5 - k, 78.5 + k, Zz) + 2.8 * ss(116 - k, 116 + k, Zz)
def noise(X, Zz): return np.sin(X * .061 + 1.3) * np.cos(Zz * .053 + .4) + .5 * np.sin(X * .13 + Zz * .09) + .3 * np.sin(X * .21 - Zz * .17 + 2)
def pad(q): return float(terrace(np.array(q['z'] if q['id'] not in (6,) else 104.)))
def rect(q, X, Zz, m=0.):
    dx, dz = dirv(q['face']); u = (X - q['x']) * -dz + (Zz - q['z']) * dx; v = (X - q['x']) * dx + (Zz - q['z']) * dz
    a = np.abs(u) - q['w'] / 2 - m; b = np.abs(v) - q['d'] / 2 - m; return np.hypot(np.maximum(a, 0), np.maximum(b, 0)) + np.minimum(np.maximum(a, b), 0)
for q in Z.values(): q['y'] = round(pad(q), 3)
Z[1]['y'] = 3.4
def height(X, Zz):
    X = np.asarray(X, float); Zz = np.asarray(Zz, float); h = terrace(Zz); road = sum(terrace(Zz + k, 3.4) for k in (-7.5, -4.5, -1.5, 1.5, 4.5, 7.5)) / 6
    # beyond the last buildings the land rolls away: a wooded hill west and north, a drop to the clouds in the east, the town in the south
    n = noise(X, Zz); west = np.maximum(0, -57.5 - X); north = np.maximum(0, Zz - 143.5); east = np.maximum(0, X - 34.5); south = np.maximum(0, -28 - Zz)
    h = h + (1 - np.exp(-west / 34)) * (15 + 4 * n) * ss(-46, 4, Zz) + (1 - np.exp(-north / 40)) * (17 + 5 * n) - (1 - np.exp(-east / 26)) * (30 + 3 * n) * ss(-40, 8, Zz) * (1 - .5 * ss(150, 200, Zz))
    h = h + .10 * noise(X * 5, Zz * 5) * ss(3, 9, d_road(X, Zz)) * ss(2, 6, d_path(X, Zz))
    for q in Z.values():
        if q['id'] in (15, 16, 17): continue
        w = 1 - ss(.8, 4.2, rect(q, X, Zz, 0)); h = h * (1 - w) + q['y'] * w
    w = 1 - ss(.3, 4.8, seg(ROAD, X, Zz) - RW); h = h * (1 - w) + road * w
    w = 1 - ss(0, 3, np.hypot(X, Zz - 12) - 11.2); h = h * (1 - w)
    return h
def H(x, z): return float(height(np.array([x]), np.array([z]))[0])
X0, Z0, NX, NZ = -64, -30, 109, 185                                                 # one metre grid the player walks on
def grid(): xs = np.arange(NX) + X0; zs = np.arange(NZ) + Z0; X, Zz = np.meshgrid(xs, zs); return X, Zz, height(X, Zz)

# ---------- doors ----------
def door(i):
    """ground point under the door, the way the door looks and where a visitor stands"""
    q = Z[i]; out = q['d'] / 2
    out += {14: .2, 11: .8, 13: -.6}.get(i, 0)      # doors that stand proud of the wall or behind it
    x, z = local(q, q['door'], out); dx, dz = dirv(q['face']); s = 3.3
    return dict(x=x, z=z, y=H(x + dx * .6, z + dz * .6) if i in (15, 16, 17, 4) else q['y'], face=q['face'], sx=x + dx * s, sz=z + dz * s)

def write(out):
    os.makedirs(out, exist_ok=True); X, Zz, h = grid(); h.astype('<f4').tofile(out + '/CampusHeights.bytes')
    # ground mask, 1024 x 2048 over the walkable land: road distance, path distance, wear, special ground
    W, D = 1024, 2048; xs = X0 + (np.arange(W) + .5) / W * (NX - 1); zs = Z0 + (np.arange(D) + .5) / D * (NZ - 1); X, Zz = np.meshgrid(xs, zs)
    enc = lambda d: np.clip(d / 6 * .5 + .5, 0, 1); r = d_road(X, Zz); st = np.abs(Zz + 21) - SW; p = d_path(X, Zz); b = np.full(X.shape, 9.)
    for q in Z.values():
        if q['id'] not in (4, 14, 15, 16, 17): b = np.minimum(b, rect(q, X, Zz))
    g = np.full(X.shape, 9.)
    for x0, z0, x1, z1 in RECTS: g = np.minimum(g, np.maximum(np.maximum(x0 - X, X - x1), np.maximum(z0 - Zz, Zz - z1)))
    m = np.stack([enc(np.minimum(r, st)), enc(p), enc(b), enc(g)], -1); (m * 255 + .5).astype('u1').tofile(out + '/CampusGround.bytes')
    print('heights', h.min().round(2), h.max().round(2), 'road length', round(float(np.hypot(*np.diff(ROAD, axis=0).T).sum())))

def layout(out, hits):
    d = dict(x0=X0, z0=Z0, nx=NX, nz=NZ, hits=hits, doors=[], road=[dict(x=round(float(a), 2), y=round(float(b), 2)) for a, b in ROAD])
    for i in sorted(Z): q = Z[i]; e = door(i); e = {k: round(float(v), 3) for k, v in e.items()}; e.update(id=i, bx=q['x'], bz=q['z'], bw=q['w'], bd=q['d'], reach=q['reach'], title=q['title']); d['doors'].append(e)
    json.dump(d, open(out + '/CampusLayout.json', 'w', encoding='utf8'), ensure_ascii=False, separators=(',', ':'))

# ---------- can a visitor walk to every door? ----------
def reach(hits, r=.42, step=.25):
    from scipy.ndimage import label
    xs = np.arange(X0 + 2, X0 + NX - 3, step); zs = np.arange(Z0 + 2, Z0 + NZ - 3, step); X, Zz = np.meshgrid(xs, zs); h = height(X, Zz); free = np.ones(X.shape, bool)
    for q in hits:
        c, s = math.cos(math.radians(q['yaw'])), math.sin(math.radians(q['yaw'])); u = (X - q['x']) * c - (Zz - q['z']) * s; v = (X - q['x']) * s + (Zz - q['z']) * c
        if 'r' in q and q['r'] > 0: near = np.hypot(X - q['x'], Zz - q['z']) < q['r'] + r
        else: near = np.hypot(np.maximum(np.abs(u) - q['w'] / 2, 0), np.maximum(np.abs(v) - q['d'] / 2, 0)) < r
        top = q['y'] + q['h'] / 2; bottom = q['y'] - q['h'] / 2; free &= ~(near & (top > h + .30) & (bottom < h + 1.75))
    gz, gx = np.gradient(h, step); free &= np.hypot(gx, gz) < .85
    a = (int((-11 - zs[0]) / step), int((0 - xs[0]) / step)); lab, n = label(free); seen = lab == lab[a]
    bad = []
    for i in Z:
        e = door(i); y, x = int(round((e['sz'] - zs[0]) / step)), int(round((e['sx'] - xs[0]) / step))
        if not seen[y, x]: bad.append(Z[i]['name'])
    edge = seen[0].any() or seen[-1].any() or seen[:, 0].any() or seen[:, -1].any()
    return bad, bool(edge), (X, Zz, h, free, seen)

if __name__ == '__main__':
    out = 'campus'; write(out); hits = []
    for f in sorted(os.listdir(out)):
        if f.startswith('hits-'): hits += json.load(open(out + '/' + f))
    layout(out, hits); bad, edge, (X, Zz, h, free, seen) = reach(hits); print('hits', len(hits), 'doors out of reach', bad, 'walks off the edge', edge)
    from PIL import Image
    im = np.zeros(X.shape + (3,), 'u1'); im[...] = (70, 120, 70); im[d_path(X, Zz) < 0] = (200, 170, 130); im[d_road(X, Zz) < 0] = (120, 116, 130); im[~free] = (60, 40, 60); im[free & ~seen] = im[free & ~seen] // 2
    s = (h - h.min()) / 14; im = np.clip(im * (.75 + .5 * s[..., None]), 0, 255).astype('u1')
    for i in Z: e = door(i); y, x = int((e['sz'] - Z0 - 2) * 4), int((e['sx'] - X0 - 2) * 4); im[y - 3:y + 4, x - 3:x + 4] = (255, 60, 60)
    Image.fromarray(im[::-1]).save(out + '/plan.png')
