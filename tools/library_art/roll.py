# Level 02: everything a ball can pick up in the design building, and the three places it rolls through.
# blender -b -P roll.py -- desk|studio|yard|place|fox      desk is modelled in centimetres, studio in decimetres, yard and place in metres
# One material for everything: the second UV set carries the surface number, so a thousand things stay one draw state. Blender x right, y forward, z up.
import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit
from kit import *
S = (-1, 1); REG = json.load(open('roll/regs.json'))
KIND = {n: i for i, n in enumerate('Print Plain Shiny Steel Brass Rubber Glow Wood Paper Kraft Cloth Plaster Marble Vinyl Paver Meadow Bark Fur Terrazzo Slab Corr Paint Floor FoxPrint Cup Sticker Desk Brick Road Mat Fog Leaf'.split())}
for n in KIND:
    if n not in MATS: MATS[n] = bpy.data.materials.new('Lib' + n); MI.append(n)
ROLL = bpy.data.materials.get('LibRoll') or bpy.data.materials.new('LibRoll')
lin = lambda r, g, b: tuple((v / 255) ** 2.2 for v in (r, g, b))
INKC = (.045, .035, .075); WHITE = (.92, .90, .85); CRM = (.90, .78, .56); RED = lin(222, 74, 62); PINK = lin(240, 104, 146); MAG = lin(206, 44, 128); TEAL = lin(30, 134, 134); GOLDC = lin(248, 188, 62); BLUE = lin(58, 124, 208); VIO = lin(124, 74, 196); GREEN = lin(84, 166, 100); ORG = lin(242, 134, 52); BROWN = lin(150, 96, 56); SKY = lin(150, 212, 236); LIME = lin(176, 208, 80); STEELC = (.62, .65, .70); WOODL = (.80, .56, .32); WOODD = (.40, .22, .13); LEAF = (.12, .38, .14); LEAFL = (.28, .58, .18); BRASS = (.95, .60, .20); FOG = (.20, .06, .42); FOGL = (.52, .24, .90)
MIX = (RED, GOLDC, TEAL, BLUE, PINK, VIO, ORG, GREEN)
cl = lambda c, k: tuple(min(1.4, v * k) for v in c)
def shade(lo, hi, z0, z1): return lambda v: tuple(a + (b - a) * min(1, max(0, (v[2] - z0) / (z1 - z0))) for a, b in zip(lo, hi))
SIDES = dict(front=((1, 0, 0), (0, 0, 1)), back=((-1, 0, 0), (0, 0, 1)), left=((0, -1, 0), (0, 0, 1)), right=((0, 1, 0), (0, 0, 1)), top=((1, 0, 0), (0, 1, 0)))
NAMES = []


class M(Mesh):
    den = .12                                  # texture repeats per unit
    def __init__(s, name, pivot=(0, 0, 0)): super().__init__(name, pivot); NAMES.append(name)
    def go(s, pos, yaw=0.): s.xf.append(place(pos, yaw)); return s
    def turn(s, R, pos=(0, 0, 0)): s.xf.append(lambda p: Vector(pos) + R @ Vector(p)); return s
    def back(s): s.xf.pop(); return s
    def bx(s, c, size, mat='Plain', col=WHITE, bev=None, rot=None, den=None): s.box(c, size, mat, col, min(size) * .22 if bev is None else bev, rot, s.den if den is None else den); return s
    def cyl(s, c, r, h, mat='Plain', col=WHITE, n=16, top=None, b=None, axis=None): top = r if top is None else top; b = min(r, h) * .14 if b is None else b; s.lathe(c, [(0, 0), (r - b, 0), (r, b), (top, h - b), (top - b, h), (0, h)], mat, col, n, axis); return s
    def dec(s, side, c, w, h, r, turn=0, n=1, fn=None, col=(1, 1, 1)):
        u, v = (Vector(q) for q in SIDES[side]); u0, v0, du, dv = REG[r]
        if turn: a = math.radians(turn); u, v = u * math.cos(a) + v * math.sin(a), v * math.cos(a) - u * math.sin(a)
        s.grid(Vector(c) - u * w / 2 - v * h / 2, u * w, v * h, n, n, 'Print', col, (du, dv), (u0, v0), fn); return s
    def wrap(s, c, r, z0, z1, reg, a0=-1.2, a1=1.2, n=12, axis_y=-1, r1=None):
        """a label round an upright cylinder, facing -y"""
        u0, v0, du, dv = REG[reg]; r1 = r1 or r; P = []; x, y = c
        for j, (z, q) in enumerate(((z0, r), (z1, r1))): P += [(x + q * math.sin(a0 + (a1 - a0) * i / n), y - q * math.cos(a0 + (a1 - a0) * i / n), z) for i in range(n + 1)]
        s.add(P, [[i, i + 1, n + 2 + i, n + 1 + i] for i in range(n)], [[(u0 + du * i / n, v0), (u0 + du * (i + 1) / n, v0), (u0 + du * (i + 1) / n, v0 + dv), (u0 + du * i / n, v0 + dv)] for i in range(n)], 'Print', (1, 1, 1)); return s
    def ring(s, c, r, t, mat, col, axis='z', n=24, k=7):
        f = dict(z=lambda a: (c[0] + r * math.cos(a), c[1] + r * math.sin(a), c[2]), y=lambda a: (c[0] + r * math.cos(a), c[1], c[2] + r * math.sin(a)), x=lambda a: (c[0], c[1] + r * math.cos(a), c[2] + r * math.sin(a)))[axis]; s.tube([f(2 * PI * i / n) for i in range(n + 1)], t, mat, col, k, False); return s
    def eyes(s, c, gap, r, y=-1): [(s.ball((c[0] + q * gap, c[1], c[2]), (r, r * .5, r * 1.25), 'Shiny', INKC, 10), s.ball((c[0] + q * gap + r * .3, c[1] - r * .45, c[2] + r * .5), r * .3, 'Glow', (1, 1, 1), 6)) for q in S]; return s
    def build(s, bake=True, flat=False):
        me = bpy.data.meshes.new(s.name); me.from_pydata([tuple(p) for p in s.v], [], s.f); me.materials.append(ROLL)
        ul = me.uv_layers.new(name='UV'); kl = me.uv_layers.new(name='Kind'); tint = me.color_attributes.new('Tint', 'FLOAT_COLOR', 'CORNER')
        ul.data.foreach_set('uv', np.array([t for f in s.uv for t in f], 'f').ravel()); kl.data.foreach_set('uv', np.array([((KIND[MI[k]] + .5) / 64, .5) for f, k in zip(s.f, s.m) for _ in f], 'f').ravel())
        tint.data.foreach_set('color', np.array([(*(s.c[i][k] if isinstance(s.c[i], list) else s.c[i]), 1) for i, f in enumerate(s.f) for k in range(len(f))], 'f').ravel())
        me.polygons.foreach_set('use_smooth', [True] * len(s.f)); me.update(); o = bpy.data.objects.new(s.name, me); o.location = s.p; sc.collection.objects.link(o); o['bake'] = bake
        if flat: o['flat'] = 1
        w = o.modifiers.new('w', 'WEIGHTED_NORMAL'); w.weight = 80; return o


def borrow(f, parts, name, height=None, yaw=0., k=None, drop=0):
    """a finished model from another level, resized and moved onto the single material. drop: throw away every nth small island is not needed, so only size matters"""
    with bpy.data.libraries.load(os.path.abspath(f + '.blend')) as (a, b): b.objects = [n for n in a.objects if n in parts]
    obs = list(dict.fromkeys(o for o in b.objects if o and o.type == 'MESH')); names = {}
    for o in obs:
        o.data = o.data.copy(); o.data.transform(Matrix.Translation(o.location)); o.location = (0, 0, 0); o.modifiers.clear(); me = o.data
        mats = [q.name.split('.')[0][3:] for q in me.materials]; uv = me.uv_layers[0]; uv.name = 'UV'; kl = me.uv_layers.new(name='Kind')
        for p in me.polygons:
            n = mats[p.material_index]; kind = {'MovePrint': 'Print', 'StopPrint': 'Print', 'StopLit': 'Print', 'Print': 'FoxPrint', 'CampLeaf': 'Leaf', 'Goo': 'Fog'}.get(n, n); reg = {'MovePrint': 'Move', 'StopPrint': 'Stop', 'StopLit': 'Stop'}.get(n)
            for l in p.loop_indices:
                kl.data[l].uv = ((KIND[kind] + .5) / 64, .5)
                if reg: u, v = uv.data[l].uv; q = REG[reg]; uv.data[l].uv = (q[0] + q[2] * (u % 1 if u != 1 else 1), q[1] + q[3] * (v % 1 if v != 1 else 1))
            p.material_index = 0
        me.materials.clear(); me.materials.append(ROLL)
    P = [v.co for o in obs for v in o.data.vertices]; lo = Vector([min(p[i] for p in P) for i in range(3)]); hi = Vector([max(p[i] for p in P) for i in range(3)]); k = k or height / (hi.z - lo.z); T = Matrix.Rotation(yaw, 4, 'Z') @ Matrix.Scale(k, 4) @ Matrix.Translation(-Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z)))
    for o in obs: sc.collection.objects.link(o); o.data.transform(T); o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    o = obs[0]; o.name = o.data.name = name; o['bake'] = False; o['done'] = 1; o.select_set(False); NAMES.append(name); return o


def ship(name, dist):
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.render.bake.target = 'VERTEX_COLORS'
    try:
        p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
        for d in p.devices: d.use = True
        sc.cycles.device = 'GPU'
    except Exception as e: print('CPU bake', e)
    w = bpy.data.worlds.new('w'); sc.world = w; w.light_settings.distance = dist; objs = [o for o in sc.objects if o.type == 'MESH']
    still = [o for o in objs if o['bake'] and not o.get('flat')]; each = [o for o in objs if o not in still]
    for o in each: o.hide_render = True
    for o in still: bake(o)
    for o in still: o.hide_render = True
    for o in each:
        if o.get('done') or o.get('flat'): continue
        o.hide_render = False; bake(o); o.hide_render = True
    for o in objs: o.hide_render = False
    dims = {}
    for o in objs:                                                                                              # a print has one quad, and its corners sit under the frame: never let those darken the picture
        n = len(o.data.loops); kd = np.empty(n * 2, 'f'); o.data.uv_layers['Kind'].data.foreach_get('uv', kd); c = np.empty(n * 4, 'f'); t = o.data.color_attributes['Tint'].data; t.foreach_get('color', c); hit = np.isin((kd[::2] * 64).astype(int), (KIND['Print'], KIND['Mat'])); c[3::4][hit] = np.maximum(c[3::4][hit], .92); t.foreach_set('color', c)
        V_ = np.empty(len(o.data.vertices) * 3, 'f'); o.data.vertices.foreach_get('co', V_); V_ = V_.reshape(-1, 3); a, b = V_.min(0), V_.max(0); dims[o.name] = dict(lo=[round(float(v), 4) for v in (a[0], a[2], a[1])], hi=[round(float(v), 4) for v in (b[0], b[2], b[1])], faces=len(o.data.polygons))
    json.dump(dims, open(f'roll/dims-{name}.json', 'w'), indent=0); bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=name + '.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, use_mesh_modifiers=True, mesh_smooth_type='OFF', colors_type='LINEAR', bake_anim=False, path_mode='STRIP')
    bpy.ops.wm.save_as_mainfile(filepath=name + '.blend'); print('SHIP', name, len(objs), 'objects', sum(len(o.data.polygons) for o in objs), 'faces')


# ================================================================ the desk, in centimetres. every function builds one thing standing on z = 0
def desk():
    def T(n): return M(n)
    m = T('tack'); m.lathe((0, 0, .2), [(0, 0), (.42, 0), (.45, .08), (.24, .22), (.20, .55), (.34, .66), (.34, .74), (0, .8)], 'Shiny', RED, 12, (0, .5, 1)); m.tube([(0, .1, .25), (0, -.55, 0)], .035, 'Steel', STEELC, 5); m.build(False)
    m = T('clip'); P = [(-.35, -1.2), (-.35, .9), (-.2, 1.15), (.15, 1.15), (.32, .9), (.32, -.9), (.2, -1.05), (-.05, -1.05), (-.17, -.9), (-.17, .6)]; m.tube([(x * 1.2, y * 1.2, .09) for x, y in P], .075, 'Steel', cl(TEAL, 1.6), 6); m.build(False)
    m = T('shaving'); n = 14; V_ = [((.35 + .55 * k) * math.cos(a), (.35 + .55 * k) * math.sin(a), .12 + .16 * a * .4 + .42 * k) for a in np.linspace(0, 6.6, n) for k in (0, 1)]; m.add(V_, [[2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2] for i in range(n - 1)], [[(0, 0), (0, .4), (.2, .4), (.2, 0)]] * (n - 1), 'Wood', WOODL); m.tube([V_[2 * i + 1] for i in range(n)], .05, 'Plain', GOLDC, 4); m.build(False)
    m = T('button'); m.lathe((0, 0, 0), [(0, .08), (.5, .08), (.62, 0), (.9, .04), (.95, .2), (.85, .32), (.66, .28), (.55, .2), (0, .2)], 'Shiny', PINK, 18); [m.cyl((x * .2, y * .2, .19), .09, .03, 'Plain', INKC, 6) for x in S for y in S]; m.build(False)
    m = T('dice'); m.bx((0, 0, .75), (1.5, 1.5, 1.5), 'Shiny', WHITE, .2); [m.dec(s, c, 1.1, 1.1, 'dicey') for s, c in (('top', (0, 0, 1.51)), ('front', (0, -.76, .75)), ('right', (.76, 0, .75)), ('left', (-.76, 0, .75)), ('back', (0, .76, .75)))]; m.build(False)
    m = T('bead'); m.lathe((0, 0, .0), [(.2, .05), (.5, 0), (.75, .3), (.75, .7), (.5, 1.0), (.2, .95), (.2, .05)], 'Shiny', BLUE, 14); m.build(False)
    m = T('candy'); m.ball((0, 0, .7), (.95, .7, .7), 'Shiny', PINK, 14); [m.lathe((q * .8, 0, .7), [(.12, 0), (.62, .7), (.5, .72), (.1, .1)], 'Paper', cl(PINK, 1.3), 9, (q, 0, .1)) for q in S]; m.ring((0, 0, .7), .72, .07, 'Plain', WHITE, 'x', 16, 5); m.build(False)
    m = T('eraser'); m.bx((0, 0, .65), (4.2, 2, 1.3), 'Plain', WHITE, .28); m.bx((.6, 0, .65), (2.9, 2.08, 1.38), 'Paper', BLUE, .1); m.dec('top', (.6, 0, 1.35), 2.8, 1.5, 'eraser'); m.dec('front', (.6, -1.05, .66), 2.4, 1.15, 'eraser'); m.build(False)
    m = T('binder'); m.slab([(-.95, 0), (.95, 0), (.18, 1.5), (-.18, 1.5)], -1.3, 1.3, 'Shiny', INKC, bev=.06); [m.tube([(0, -1.0 + 0, 1.45), (q * .3, -1.0, 1.7), (q * 1.1, -.55, 3.1), (q * 1.15, .55, 3.1), (q * .3, 1.0, 1.7), (0, 1.0, 1.45)], .08, 'Steel', STEELC, 6) for q in S]; m.build(False)
    m = T('sharpener'); m.bx((0, 0, .7), (2.6, 1.5, 1.4), 'Shiny', GOLDC, .2); m.bx((.1, .1, 1.44), (1.9, 1.0, .1), 'Steel', STEELC, .03, (0, 0, .3)); m.cyl((.1, .1, 1.45), .2, .14, 'Steel', INKC, 8); m.lathe((-1.31, 0, .7), [(0, 0), (.42, 0), (.42, .05), (0, .05)], 'Plain', INKC, 14, (-1, 0, 0)); m.build(False)
    m = T('block'); m.bx((0, 0, 1.0), (3.2, 1.6, 1.9), 'Shiny', RED, .1); [m.cyl((-1.05 + i * .7 + .0, y * .4, 1.95), .27, .32, 'Shiny', cl(RED, 1.1), 10) for i in range(4) for y in S]; m.build(False)
    m = T('usb'); m.bx((-.4, 0, .5), (3.6, 1.5, .9), 'Shiny', TEAL, .25); m.bx((2, 0, .5), (1.3, 1.1, .45), 'Steel', STEELC, .05); m.eyes((-1.0, -.0, .98), .32, .16); m.build(False)
    m = T('thread'); m.lathe((0, 0, 0), [(0, 0), (1.5, 0), (1.5, .3), (.9, .5), (1.35, .55)] + [(1.35 + .07 * (i % 2), .55 + i * .13) for i in range(16)] + [(.9, 2.6), (1.5, 2.8), (1.5, 3.1), (0, 3.1)], 'Cloth', lambda v: MAG if .5 < v[2] < 2.6 and math.hypot(v[0], v[1]) > .95 else WOODL, 18); m.tube([(1.38, 0, 1.6), (2.0, -.6, .7), (2.6, -.4, .08), (3.2, -1.0, .08), (2.6, -1.7, .08)], .05, 'Cloth', MAG, 5); m.build(False)
    for i in range(4): m = T(f'note{i}'); c = (GOLDC, PINK, LIME, SKY)[i]; [m.bx((.04 * k, .03 * k, .22 + .2 * k), (5, 5, .2), 'Paper', cl(c, .9 + .1 * (k % 2)), .02, (0, 0, .02 * k)) for k in range(4)]; m.grid((-2.4, -2.4, .98), (5, 0, 0), (0, 5, 0), 5, 5, 'Print', (1, 1, 1), REG[f'note{i}'][2:], REG[f'note{i}'][:2], lambda q, a, b: (q[0], q[1], q[2] + 1.0 * max(0, .55 - b) ** 2 * 3)); m.build(False)
    m = T('seal'); m.cyl((0, 0, 0), 1.3, .5, 'Rubber', RED, 16); m.lathe((0, 0, .5), [(1.3, 0), (1.35, .3), (.8, .8), (.6, 1.6), (.95, 2.3), (.9, 2.9), (0, 3.2)], 'Wood', WOODL, 16); m.build(False)
    for i, c in enumerate((RED, BLUE, GOLDC, GREEN)):
        m = T(f'tube{i}'); n = 14; V_ = []                                                                       # a squeezed paint tube lying on its side
        for t in np.linspace(0, 1, 8): w = 1.45; h = .16 + 1.0 * min(1, t * 1.25) ** .8; r = 1.0 if t < .95 else .9; V_ += [(-4.2 + 6.6 * t, w * (1 - .22 * t) * math.cos(a) * r, 1.1 * h * 1.0 + h * math.sin(a) * r) for a in np.linspace(0, 2 * PI, n, endpoint=False)]
        m.add(V_, [[j * n + k, j * n + (k + 1) % n, (j + 1) * n + (k + 1) % n, (j + 1) * n + k] for j in range(7) for k in range(n)] + [list(range(n))[::-1]], [[(.1, .1), (.2, .1), (.2, .2), (.1, .2)]] * (7 * n) + [[(0, 0)] * n], 'Steel', lambda v, c=c: WHITE if -1.9 > v[0] or v[0] > 1.6 else c)
        m.grid((1.4, -.95, 2.06), (0, 1.9, 0), (-2.9, 0, -.34), 1, 1, 'Print', (1, 1, 1), REG[f'tube{i}'][2:], REG[f'tube{i}'][:2]); m.cyl((2.35, 0, 1.12), .95, .4, 'Steel', STEELC, 14, .6, axis=(1, 0, 0)); m.cyl((2.75, 0, 1.12), .62, 1.1, 'Shiny', c, 10, .52, axis=(1, 0, 0)); m.build(False)
    for i, c in enumerate((RED, BLUE, GREEN)): m = T(f'crayon{i}'); m.lathe((-3.6, 0, .52), [(0, 0), (.5, .02), (.5, 5.6), (.42, 5.7), (.18, 6.8), (0, 6.9)], 'Plain', c, 10, (1, 0, 0)); m.lathe((-2.9, 0, .52), [(.53, 0), (.53, 4.4)], 'Paper', cl(c, 1.35), 10, (1, 0, 0)); [m.lathe((x, 0, .52), [(.55, 0), (.55, .18)], 'Plain', INKC, 10, (1, 0, 0)) for x in (-2.6, 1.0)]; m.build(False)
    for i, c in enumerate((GOLDC, RED, TEAL)):
        m = T(f'pencil{i}'); r = .5; m.lathe((-8.8, 0, r), [(0, 0), (r * .8, .05), (r * .9, 1.0)], 'Cloth', PINK, 8, (1, 0, 0)); m.lathe((-7.8, 0, r), [(r * 1.08, 0), (r * 1.0, .3), (r * 1.08, .6), (r * 1.0, .9), (r * 1.08, 1.2)], 'Steel', STEELC, 10, (1, 0, 0)); m.lathe((-6.6, 0, r), [(r, 0), (r, 12.4)], 'Shiny', lambda v, c=c: c, 6, (1, 0, 0)); m.lathe((5.8, 0, r), [(r, 0), (r * .3, 1.8)], 'Wood', WOODL, 6, (1, 0, 0)); m.lathe((7.6, 0, r), [(r * .3, 0), (0, .8)], 'Plain', INKC if i == 0 else c, 6, (1, 0, 0)); m.build(False)
    for i, c in enumerate((MAG, BLUE)): m = T(f'marker{i}'); m.lathe((-6.2, 0, .8), [(0, 0), (.7, 0), (.8, .1), (.8, 8.2)], 'Plain', WHITE, 12, (1, 0, 0)); m.lathe((2, 0, .8), [(.84, 0), (.84, 3.8), (.6, 4.1), (0, 4.1)], 'Shiny', c, 12, (1, 0, 0)); m.lathe((-6.5, 0, .8), [(0, 0), (.72, 0), (.84, .3), (.84, 1.2)], 'Shiny', c, 12, (1, 0, 0)); m.bx((3.6, 0, 1.75), (3, .3, .2), 'Shiny', c, .05); m.build(False)
    m = T('brush'); m.lathe((-9.5, 0, .55), [(0, 0), (.3, .1), (.5, 4), (.36, 10), (.42, 12)], 'Wood', cl(RED, .8), 10, (1, 0, 0)); m.lathe((2.5, 0, .55), [(.44, 0), (.52, .6), (.5, 2.6)], 'Steel', BRASS, 12, (1, 0, 0)); m.lathe((5.1, 0, .55), [(.5, 0), (.72, .9), (.5, 2.2), (0, 3.6)], 'Fur', lambda v: MAG if v[0] > 6.4 else BROWN, 12, (1, 0, 0)); m.build(False)
    m = T('glue'); m.cyl((0, 0, 0), 1.25, 4.8, 'Plain', GOLDC, 16); m.wrap((0, 0), 1.28, .8, 4.0, 'glue', -1.5, 1.5); m.cyl((0, 0, 4.8), 1.32, 2.1, 'Shiny', RED, 16); m.build(False)
    m = T('ink'); m.lathe((0, 0, 0), [(0, 0), (1.9, 0), (2.1, .2), (2.1, 2.3), (1.7, 3.0), (1.0, 3.2), (1.0, 3.5)], 'Shiny', INKC, 8); m.wrap((0, 0), 2.13, .5, 2.1, 'ink', -.8, .8, 6); m.cyl((0, 0, 3.4), 1.2, 1.1, 'Shiny', TEAL, 14); m.build(False)
    for i, c in enumerate((PINK, SKY)): m = T(f'tape{i}'); m.lathe((0, 0, 0), [(1.6, 0), (2.6, 0), (2.6, 1.5), (1.6, 1.5), (1.6, 0)], 'Paper', c, 24); m.lathe((0, 0, .02), [(1.45, 0), (1.62, 0), (1.62, 1.46), (1.45, 1.46), (1.45, 0)], 'Kraft', cl(BROWN, 1.6), 20); i or m.wrap((0, 0), 2.63, .1, 1.4, 'washi', -3.1, 3.1, 24); m.build(False)
    m = T('duck'); y = (.98, .72, .10); m.ball((0, .2, 1.7), (1.9, 2.3, 1.6), 'Shiny', y, 18, bot=-.85); m.ball((0, -1.0, 3.9), 1.35, 'Shiny', y, 18); m.ball((0, -2.3, 3.6), (.6, .6, .25), 'Shiny', ORG, 10); m.eyes((0, -2.05, 4.2), .55, .2); [m.ball((q * 1.75, .5, 1.9), (.4, 1.2, .8), 'Shiny', cl(y, .92), 12) for q in S]; m.ball((0, 2.4, 2.4), (.6, .7, .5), 'Shiny', y, 10); m.build(False)
    m = T('cookie'); m.lathe((0, 0, 0), [(0, 0), (2.5, 0), (2.9, .3), (2.8, .7), (2.0, .95), (0, 1.0)], 'Kraft', (.78, .50, .24), 18); q = random.Random(3); [m.ball((r * math.cos(a), r * math.sin(a), .92 if r < 1.9 else .75), (.3, .3, .2), 'Shiny', (.12, .06, .04), 7) for a, r in ((k * 2.4, .5 + .28 * k) for k in range(8))]; m.build(False)
    m = T('scissors'); [(m.ring((q * 1.3, -3.6, .3), 1.05, .3, 'Shiny', RED, 'z', 18, 7), m.slab([(q * .9, -2.9 * 0 + .1), (q * .9 + .5, .1), (q * .9 + .5, .5), (q * .9, .5)], -2.6, -.4, 'Shiny', RED), m.add([(q * -.1, -.6, .34 + .1 * q), (q * 1.0, -.6, .34 + .1 * q), (-q * .75, 5.6, .34 + .1 * q)], [[0, 1, 2]], [[(0, 0)] * 3], 'Steel', STEELC)) for q in S]; m.cyl((0.2, -.1, .1), .35, .6, 'Steel', BRASS, 10); m.build(False)
    m = T('onigiri'); m.slab([(math.cos(a) * 2.9 * (1 + .10 * math.cos(3 * (a - PI / 2))), 2.6 + 2.6 * math.sin(a) * (1 + .10 * math.cos(3 * (a - PI / 2)))) for a in np.linspace(0, 2 * PI, 24, endpoint=False)], -1.2, 1.2, 'Paper', WHITE, bev=.5); m.bx((0, 0, 1.0), (2.4, 2.5, 2.2), 'Plain', (.03, .07, .05), .1); m.eyes((0, -1.22, 3.2), .6, .2); m.build(False)
    m = T('crane'); c = cl(PINK, 1.1); V_ = [(0, 0, .5), (0, -1.5, 2.0), (0, 1.5, 2.0), (.95, 0, 1.5), (-.95, 0, 1.5), (0, -3.9, 5.2), (0, -5.3, 4.1), (0, 4.4, 5.0), (.5, -.9, 1.4), (-.5, -.9, 1.4), (.5, .9, 1.4), (-.5, .9, 1.4)]; m.add(V_, [[0, 3, 1], [0, 1, 4], [0, 2, 3], [0, 4, 2], [8, 5, 9], [5, 8, 1], [5, 1, 9], [10, 11, 7], [10, 7, 2], [11, 2, 7]], [[(0, 0), (.4, 0), (.4, .4)]] * 10, 'Paper', c); m.add([(0, -3.9, 5.2), (.22, -4.0, 4.7), (-.22, -4.0, 4.7), (0, -5.6, 4.2)], [[0, 1, 3], [0, 3, 2]], [[(0, 0), (.4, 0), (.4, .4)]] * 2, 'Paper', cl(c, .8)); [m.add([(0, -1.5, 2.1), (0, 1.5, 2.1), (q * 2.6, .2, 3.9), (q * 5.4, .9, 3.3)], [[0, 1, 2], [0, 2, 3], [1, 3, 2]], [[(0, 0), (.6, 0), (.3, .6)]] * 3, 'Paper', cl(c, 1.12 if q > 0 else .95)) for q in S]; m.build(False)
    m = T('cube'); m.bx((0, 0, 2.8), (5.6, 5.6, 5.6), 'Shiny', INKC, .3); [m.dec(s, c, 5.3, 5.3, 'cubes', t) for s, c, t in (('top', (0, 0, 5.61), 0), ('front', (0, -2.81, 2.8), 90), ('back', (0, 2.81, 2.8), 180), ('left', (-2.81, 0, 2.8), 90), ('right', (2.81, 0, 2.8), 270))]; m.build(False)
    m = T('setsquare'); o = [(-6, -3.4), (6, -3.4), (-6, 4.4)]; i_ = [(-4.4, -2.2), (2.2, -2.2), (-4.4, 2.1)]; m.add([(x, y, z) for z in (0, .3) for x, y in o + i_], [[a, (a + 1) % 3, 3 + (a + 1) % 3, 3 + a] for a in range(3)] + [[6 + (a + 1) % 3, 6 + a, 9 + a, 9 + (a + 1) % 3] for a in range(3)] + [[a, 6 + a, 6 + (a + 1) % 3, (a + 1) % 3] for a in range(3)], [[(0, 0)] * 4] * 9, 'Shiny', (.30, .80, .74)); [m.bx((-5.4 + k, -3.1, .32), (.06, .5 if k % 5 else .8, .03), 'Plain', INKC, .005) for k in range(11)]; m.build(False)
    m = T('ruler'); m.bx((0, 0, .18), (31, 3.2, .36), 'Wood', GOLDC, .06); m.dec('top', (0, 0, .37), 30.6, 3.0, 'ruler'); m.build(False)
    m = T('stapler'); m.bx((0, 0, .4), (12, 3, .8), 'Shiny', cl(TEAL, .7), .2); m.turn(Matrix.Rotation(-.16, 3, 'Y'), (-.2, 0, 2.6)); m.bx((0, 0, 0), (11.6, 2.8, 1.7), 'Shiny', TEAL, .6); m.bx((.5, 0, -1.0), (10.6, 1.6, .6), 'Steel', STEELC, .05); m.back(); m.cyl((-4.6, -1.5, 1.8), .8, 3, 'Steel', STEELC, 14, axis=(0, 1, 0)); m.eyes((3.6, -1.42, 3.4), .5, .24); m.build(False)
    m = T('calc'); m.bx((0, 0, .7), (7.6, 11.6, 1.2), 'Shiny', (.10, .11, .17), .3); m.dec('top', (0, 0, 1.32), 7, 10.8, 'calc'); m.build(False)
    m = T('palette'); n = 26; o = [(7.5 * math.cos(a) * (1 + .1 * math.cos(2 * a)), 5.6 * math.sin(a) - (1.8 if 4.2 < a < 5.2 else 0)) for a in np.linspace(0, 2 * PI, n, endpoint=False)]; m.add([(x, y, z) for z in (0, .5) for x, y in o] + [(0, 0, .5), (0, 0, 0)], [[a, (a + 1) % n, n + (a + 1) % n, n + a] for a in range(n)] + [[n + a, n + (a + 1) % n, 2 * n] for a in range(n)] + [[(a + 1) % n, a, 2 * n + 1] for a in range(n)], [[(.1, .1)] * 4] * n + [[(.0, .0), (.1, 0), (.1, .3)]] * (2 * n), 'Wood', WOODL); [m.ball((4.9 * math.cos(a), 3.4 * math.sin(a), .5), (.95, .85, .45), 'Shiny', c, 10, bot=-.1) for a, c in zip(np.linspace(-.2, 3.5, 6), MIX)]; m.build(False)
    m = T('phone'); m.bx((0, 0, .45), (7.4, 15, .9), 'Shiny', INKC, .3); m.dec('top', (0, 0, .92), 7.0, 14.4, 'phone'); m.build(False)
    m = T('mouse'); m.ball((0, 0, 0), (3.1, 5.4, 3.4), 'Shiny', WHITE, 18, bot=0); m.bx((0, -2.6, 3.0), (.5, 1.6, .7), 'Rubber', TEAL, .2, (.3, 0, 0)); m.tube([(0, -5.2, .8), (0, -8, .3), (2, -11, .2), (5, -12, .2)], .18, 'Rubber', INKC, 6); m.build(False)
    m = T('mug'); m.lathe((0, 0, 0), [(0, 0), (3.6, 0), (4, .4), (4, 9), (3.7, 9.3), (3.4, 9), (3.4, 6.6), (0, 6.6)], 'Shiny', lambda v: (.30, .15, .07) if v[2] > 6.4 and math.hypot(v[0], v[1]) < 3.3 else WHITE, 24); m.wrap((0, 0), 4.03, 1.6, 8, 'mug', -1.1, 1.1); m.tube([(3.9, 0, 7.6), (6, 0, 7.8), (7, 0, 5.4), (6, 0, 2.6), (3.9, 0, 2.2)], .55, 'Shiny', ORG, 9); m.build(False)
    m = T('coffee'); m.lathe((0, 0, 0), [(0, 0), (3.0, 0), (4.2, 11), (4.4, 11.2), (4.4, 12), (3.8, 12.3), (3.6, 13), (0, 13)], 'Paper', lambda v: WHITE if v[2] > 11 else CRM, 20); m.wrap((0, 0), 3.35, 2.6, 8.6, 'coffee', -1.6, 1.6, 14, r1=4.0); m.ball((1.8, 0, 13), (.6, .3, .1), 'Plain', INKC, 8); m.build(False)
    m = T('robot'); c = TEAL; m.bx((0, 0, 4.0), (4.4, 3.2, 3.8), 'Shiny', c, .5); m.bx((0, 0, 7.6), (3.8, 3.0, 2.8), 'Shiny', GOLDC, .5); m.eyes((0, -1.52, 7.8), .85, .42); m.tube([(0, 0, 9), (0, 0, 10.4)], .12, 'Steel', STEELC, 6); m.ball((0, 0, 10.6), .4, 'Glow', RED, 8); [(m.bx((q * 1.2, -.4, 1.0), (1.5, 3.2, 2.0), 'Shiny', RED, .3), m.tube([(q * 2.2, 0, 5), (q * 3.2, -.6, 4.2), (q * 3.2, -1.6, 4.2)], .4, 'Steel', STEELC, 8)) for q in S]; m.ring((0, 2.4, 4.3), .8, .22, 'Brass', BRASS, 'x', 14, 6); m.tube([(0, 1.5, 4.3), (0, 2, 4.3)], .2, 'Brass', BRASS, 6); m.dec('front', (0, -1.62, 4.1), 2.2, 2.2, 'dicey'); m.build(False)
    m = T('ladybug'); m.ball((0, .1, .1), (.8, 1.0, .85), 'Shiny', RED, 14, bot=0); m.ball((0, -.95, .35), (.45, .4, .4), 'Shiny', INKC, 10); [m.ball((q * .42, y, .72 - abs(y) * .15), (.18, .18, .12), 'Shiny', INKC, 7) for q in S for y in (-.3, .45)]; m.bx((0, .15, .93), (.05, 1.6, .08), 'Plain', INKC, .01); m.build(False)
    m = T('windcar'); m.bx((0, 0, 1.6), (3.6, 7.4, 1.6), 'Shiny', RED, .5); m.bx((0, .5, 2.9), (3.0, 3.6, 1.5), 'Shiny', SKY, .5); m.bx((0, .5, 3.7), (2.8, 3.0, .4), 'Shiny', RED, .15); [(m.cyl((q * 1.6, y, .95), .95, q * .7, 'Rubber', INKC, 14, axis=(1, 0, 0)), m.cyl((q * 2.3, y, .95), .45, q * .1, 'Steel', STEELC, 10, axis=(1, 0, 0))) for q in S for y in (-2.2, 2.2)]; m.eyes((0, -3.72, 1.9), 1.0, .42); m.ring((0, 4.6, 1.9), .7, .2, 'Brass', BRASS, 'x', 12, 6); m.build(False)
    m = T('dispenser'); m.slab([(-7, 0), (7, 0), (7, 3), (5.4, 3.4), (3.4, 2.4), (1.6, 5.4), (-1, 6.4), (-5.5, 5), (-7, 2)], -2.4, 2.4, 'Shiny', TEAL, bev=.4); m.cyl((-2, -1.4, 5.6), 3.3, 2.8, 'Plain', CRM, 24, axis=(0, 1, 0)); m.cyl((-2, -1.7, 5.6), 1.5, 3.4, 'Plain', WHITE, 16, axis=(0, 1, 0)); m.bx((6.4, 0, 3.3), (.3, 3, .8), 'Steel', STEELC, .05); m.eyes((4.2, -2.42, 1.5), .7, .3); m.build(False)
    m = T('frame'); m.turn(Matrix.Rotation(-.22, 3, 'X'), (0, 0, 0)); m.bx((0, 0, 6), (15, .9, 12), 'Wood', WOODD, .3); m.dec('front', (0, -.47, 6), 12.6, 9.6, 'photo'); m.back(); m.bx((0, 3.0, 4.4), (2, .4, 9), 'Wood', WOODL, .1, (.5, 0, 0)); m.build(False)
    for i in range(8):
        n = i; m = T(f'book{i}'); c = (RED, INKC, TEAL, BROWN, GOLDC, BLUE, WHITE, GREEN)[i]; w, d, h = ((14, 20, 2.4), (17, 24, 3.0), (13, 19, 2.0), (18, 25, 3.4), (15, 21, 2.6), (19, 26, 3.8), (12, 18, 2.0), (16, 22, 3.0))[i]; m.bx((.2, 0, h / 2), (w - .6, d - .8, h - .5), 'Paper', WHITE, .1); [m.bx((0, 0, z), (w, d, .32), 'Cloth', c, .1) for z in (.16, h - .16)]; m.bx((-w / 2 + .15, 0, h / 2), (.4, d, h), 'Cloth', c, .15); m.dec('top', (0, 0, h + .012), w - .4, d - .4, f'cover{i}'); m.dec('left', (-w / 2 - .07, 0, h / 2), d * .9, h * .8, f'spine{i}'); m.build(False)
    for i in range(4): c = (RED, TEAL, GOLDC, BLUE)[i]; t, d, h = ((3.4, 16, 23), (3.0, 15, 21), (3.6, 17, 25), (3.2, 15.5, 22))[i]; m = T(f'upbook{i}'); m.bx((0, .2, h / 2), (t - .5, d - .6, h - .7), 'Paper', WHITE, .1); [m.bx((x, 0, h / 2), (.34, d, h), 'Cloth', c, .1) for x in (-t / 2 + .17, t / 2 - .17)]; m.bx((0, -d / 2 + .2, h / 2), (t, .4, h), 'Cloth', c, .16); m.dec('front', (0, -d / 2 - .012, h / 2), h * .86, t * .8, f'spine{(0, 2, 4, 5)[i]}', 90); [m.bx((0, -d / 2 - .01, z), (t * 1.01, .06, .4), 'Brass', BRASS, .02) for z in (1.2, h - 1.2)]; m.build(False)
    m = T('headphones'); m.tube([(8 * math.cos(a), 0, 2.2 + 8.6 * math.sin(a)) for a in np.linspace(0, PI, 18)], .75, 'Shiny', INKC, 9); m.tube([(7.3 * math.cos(a), 0, 2.2 + 7.9 * math.sin(a)) for a in np.linspace(.6, PI - .6, 12)], .7, 'Cloth', PINK, 8); [(m.lathe((q * 6.2, 0, 3.4), [(0, 0), (2.6, 0), (3.2, .5), (3.2, 1.8), (2.4, 2.6), (0, 2.6)], 'Shiny', PINK, 18, (q, 0, 0)), m.lathe((q * 6.3, 0, 3.4), [(0, .0), (2.9, 0), (2.9, 1.2), (0, 1.2)], 'Cloth', INKC, 16, (-q, 0, 0))) for q in S]; m.build(False)
    m = T('penholder'); m.lathe((0, 0, 0), [(0, 0), (4.2, 0), (4.2, 10), (3.8, 10), (3.8, 1), (0, 1)], 'Kraft', MAG, 20); m.wrap((0, 0), 4.24, 2, 8.4, 'colors', -1.3, 1.3)
    for k, (x, y, c) in enumerate(((-1.6, .4, GOLDC), (1.4, -.6, TEAL), (.2, 1.5, RED), (-.6, -1.6, BLUE), (1.8, 1.0, WHITE))): m.lathe((x, y, 1.2), [(.45, 0), (.45, 13.5 + k % 3), (.12, 15.2 + k % 3), (0, 15.6 + k % 3)], 'Shiny', c, 7, (x * .06, y * .06, 1))
    m.build(False)
    m = T('elephant'); c = (.62, .50, .72); m.ball((0, 1, 5), (4, 5.2, 4), 'Plaster', c, 20); m.ball((0, -4.6, 7.4), 3.1, 'Plaster', c, 18); [(m.cyl((q * 2.1, y, 0), 1.35, 3.4, 'Plaster', cl(c, .94), 12), m.ball((q * 3.6, -3.8, 7.9), (.8, 2.0, 2.4), 'Plaster', cl(c, 1.08), 12)) for q in S for y in (-1.8, 3.6)]; m.tube([(0, -7, 7), (0, -8.8, 5.4), (0, -9.2, 3.4), (0, -10.4, 2.6)], [1.3, 1.05, .85, .7], 'Plaster', c, 10); m.eyes((0, -7.2, 8.4), 1.2, .34); m.build(False)
    m = T('figure'); w = WOODL; m.cyl((0, 0, 0), 4.2, 1.2, 'Wood', WOODD, 20); m.tube([(0, 1.0, 1), (0, 1.0, 13)], .22, 'Steel', STEELC, 6); m.ball((0, 0, 14.4), (2.0, 1.4, 1.7), 'Wood', w, 14); m.ball((0, 0, 18.6), (2.6, 1.7, 2.7), 'Wood', w, 16); m.ball((0, -.1, 24.6), (1.6, 1.8, 2.3), 'Wood', w, 16); m.ball((0, 0, 21.7), .7, 'Wood', WOODD, 8)
    for a, b, c_ in (((-1.1, 0, 13), (-1.5, -.4, 8), (-1.6, .6, 2)), ((1.1, 0, 13), (3.6, -2.4, 9.8), (3.4, .4, 5.6)), ((-2.6, 0, 20), (-6.2, -.6, 21.6), (-7.0, -1.4, 26.2)), ((2.6, 0, 20), (5.2, -1.6, 17.4), (3.2, -3.8, 15.4))): m.tube([a, b], [.95, .7], 'Wood', w, 9); m.tube([b, c_], [.8, .55], 'Wood', w, 9); m.ball(b, .8, 'Wood', WOODD, 8); m.ball(c_, .9, 'Wood', w, 9)
    m.build(False)
    m = T('laptop'); m.bx((0, 0, .7), (34, 24, 1.4), 'Shiny', STEELC, .5); m.dec('top', (0, 2.2, 1.42), 30, 13, 'keys'); m.bx((0, -8.2, 1.42), (10, 5.6, .1), 'Plain', cl(STEELC, .8), .03); m.turn(Matrix.Rotation(-.28, 3, 'X'), (0, 11.6, 1.2)); m.bx((0, .4, 11), (34, .9, 22), 'Shiny', STEELC, .4); m.dec('front', (0, -.08, 11.2), 31.6, 19.6, 'screen'); m.back(); m.build(False)
    m = T('gatecard1'); m.bx((0, 1.4, 1), (16, 4.2, 2), 'Wood', WOODD, .3); m.turn(Matrix.Rotation(-.15, 3, 'X'), (0, 0, 1.5)); m.bx((0, .5, 6), (29, .8, 11.4), 'Plain', MAG, .3); m.dec('front', (0, .08, 6), 28, 10.2, 'gate1'); m.back(); m.build(False)
    borrow('Moving', ['DeskLamp'], 'desklamp', 46); borrow('Moving', ['Cactus'], 'cactus', 15); borrow('Moving', ['TextBooks'], 'textbooks', k=42, yaw=PI / 2); borrow('Moving', ['Kitty_Body', 'Kitty_Head', 'Kitty_Shut', 'Kitty_Tail'], 'sleepcat', 19); borrow('Moving', ['FoxToy'], 'foxtoy', 12); borrow('Moving', ['GooseToy'], 'goosetoy', 11)
    # the balls themselves: crumpled paper, then a crust of small things under what the player really picked up. radius 1
    q = random.Random(9); m = T('Core0'); from mathutils import noise as mn; m.ball((0, 0, 0), 1, 'Paper', lambda v: cl(WHITE, .72 + .35 * (mn.noise(Vector(v) * 3.1) + .5)), 30, fn=lambda p: Vector(p) * (1 - .13 * abs(mn.noise(Vector(p) * 2.6 + Vector((3, 1, 2)))) * 2 - .05 * abs(mn.noise(Vector(p) * 7)))); [m.tube([Vector((math.cos(a + t) * .97, math.sin(a + t) * .97 * math.cos(b), math.sin(a + t) * .97 * math.sin(b))) for t in np.linspace(0, .8, 7)], .018, 'Plain', c, 4) for a, b, c in ((q.uniform(0, 6), q.uniform(0, 6), q.choice((INKC, RED, BLUE))) for _ in range(9))]; m.build(False)
    def crust(name, count, base, make, mat='Kraft'):
        m = T(name); m.ball((0, 0, 0), .93, mat, base, 28)
        for k in range(count): z = 1 - 2 * (k + .5) / count; a = k * 2.39996; r = math.sqrt(1 - z * z); n_ = Vector((r * math.cos(a), r * math.sin(a), z)); m.turn(n_.to_track_quat('Z', 'Y').to_matrix() @ Matrix.Rotation(q.uniform(0, 6.28), 3, 'Z'), n_ * .93); make(m, k); m.back()
        m.build(False)
    def d1(m, k):
        c = q.choice(MIX); t = k % 7
        if t == 0: m.lathe((-.24, 0, .03), [(0, 0), (.035, 0), (.035, .40), (0, .49)], 'Shiny', c, 6, (1, 0, .1))
        elif t == 1: m.lathe((0, 0, -.02), [(.07, 0), (.14, 0), (.14, .08), (.07, .08), (.07, 0)], 'Paper', c, 12)
        elif t == 2: m.bx((0, 0, .02), (.28, .24, .06), 'Paper', c, .01, (q.uniform(-.3, .3), 0, 0))
        elif t == 3: m.cyl((0, 0, -.02), .07, .15, 'Shiny', c, 9)
        elif t == 4: m.bx((0, 0, .02), (.36, .07, .03), 'Wood', GOLDC, .005)
        elif t == 5: m.bx((0, 0, .02), (.15, .15, .15), 'Shiny', c, .02, (.3, .2, 0))
        else: m.lathe((0, 0, 0), [(0, 0), (.10, 0), (.11, .03), (0, .04)], 'Shiny', c, 10)
    crust('Core1', 150, cl(CRM, .8), d1)
    def d2(m, k):
        c = q.choice(MIX); t = k % 6
        if t == 0: m.bx((0, 0, .02), (.34, .26, .06), 'Cloth', c, .01, (0, q.uniform(-.2, .2), 0)); m.dec('top', (0, 0, .055), .30, .22, f'art{q.choice((6, 7))}')
        elif t == 1: m.cyl((0, 0, -.04), .10, .17, 'Paint', WHITE, 12); m.lathe((0, 0, .13), [(0, 0), (.09, 0)], 'Shiny', c, 12)
        elif t == 2: m.lathe((-.24, 0, .03), [(.04, 0), (.04, .48)], 'Paper', c, 8, (1, 0, .1))
        elif t == 3: m.bx((0, 0, .05), (.20, .20, .18), 'Kraft', CRM, .015, (.2, .1, 0))
        elif t == 4: m.ball((0, 0, .02), (.11, .11, .09), 'Plaster', WHITE, 10)
        else: m.bx((0, 0, .01), (.40, .06, .05), 'Wood', WOODL, .01)
    crust('Core2', 150, cl(WOODL, .8), d2, 'Wood')
    def d3(m, k):
        c = q.choice(MIX); t = k % 6
        if t == 0: [m.ball((q.uniform(-.1, .1), q.uniform(-.1, .1), .02), q.uniform(.08, .12), 'Leaf', q.choice((LEAF, LEAFL)), 7) for _ in range(3)]
        elif t == 1: m.bx((0, 0, .03), (.36, .12, .06), 'Wood', WOODL, .01); [m.bx((x, 0, .0), (.03, .11, .08), 'Steel', INKC, .005) for x in (-.13, .13)]
        elif t == 2: m.bx((0, 0, .06), (.22, .15, .15), 'Shiny', c, .02, (.2, 0, .3)); m.bx((0, 0, .145), (.14, .11, .05), 'Shiny', SKY, .01, (.2, 0, .3))
        elif t == 3: m.lathe((0, 0, -.02), [(.08, 0), (.02, .20), (0, .2)], 'Plain', ORG, 9); m.bx((0, 0, 0), (.17, .17, .02), 'Plain', ORG, .003)
        elif t == 4: m.bx((0, 0, .02), (.24, .20, .05), 'Brick', (1, .7, .6), .01, None, 3)
        else: m.ring((0, 0, .04), .09, .022, 'Rubber', INKC, 'z', 12, 5); m.ring((.2, 0, .04), .09, .022, 'Rubber', INKC, 'z', 12, 5); m.tube([(0, 0, .05), (.1, 0, .12), (.2, 0, .05)], .014, 'Shiny', c, 5)
    crust('Core3', 150, cl(LEAF, 1.3), d3, 'Leaf'); ship('RollDesk', 1.5)


if __name__ == '__main__':
    random.seed(2); what = sys.argv[sys.argv.index('--') + 1]
    if what != 'desk': import roll_big; roll_big.go(what)
    else: desk()
