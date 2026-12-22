# The paper map is a drawing of the real campus: one straight look from the south over the finished models.
# blender -b -P campus_atlas.py -- render      colour, line and zone passes into ./campus/atlas-*.png      python campus_atlas.py      inks and paints them, cuts out the seventeen places
import sys, os, math, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import campus_map as cm
TILT = math.radians(42); SX = 13.5                                                         # pixels per metre
X0, X1, V0, V1 = -61.0, 38.0, -14.5, 113.0                                                    # metres on the sheet: x, and up the sheet
W, D = int((X1 - X0) * SX), int((V1 - V0) * SX)
up = lambda z, y: z * math.sin(TILT) + y * math.cos(TILT)

def render():
    import bpy, random
    from mathutils import Vector, Matrix
    import numpy as np
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; ids = {}
    def load(f, want): 
        with bpy.data.libraries.load(os.path.abspath(f + '.blend')) as (a, b): b.objects = [n for n in a.objects if want(n)]
        for o in b.objects: sc.collection.objects.link(o); o.hide_render = False
        return list(b.objects)
    for i in range(1, 18):
        skip = ('_Fog', '_Veil', '_G_Sick', '_G_Chain', '_G_Beast', '_G_Pupil', '_G_Lid', '_G_Head', '_G_Body')
        for o in load(f'CampusZ{i:02d}', lambda n: not any(k in n for k in (skip if i == 17 else skip[:4]))): ids[o.name] = i
    load('CampusYard', lambda n: True); plan = json.load(open('campus/trees.json')); kinds = {o.name: o for o in load('CampusTrees', lambda n: True)}
    for t in plan['trees']: o = kinds['Tree' + t['k']].copy(); sc.collection.objects.link(o); o.matrix_world = Matrix.Translation((t['x'], t['z'], t['y'])) @ Matrix.Rotation(-math.radians(t['a']), 4, 'Z') @ Matrix.Scale(t['s'], 4)
    for t in plan['woods']:
        if -90 < t['x'] < 55 and t['z'] < 190: o = kinds[t['k']].copy(); sc.collection.objects.link(o); o.matrix_world = Matrix.Translation((t['x'], t['z'], t['y'])) @ Matrix.Rotation(-math.radians(t['a']), 4, 'Z') @ Matrix.Scale(t['s'], 4)
    for o in kinds.values(): o.hide_render = True
    xs = np.linspace(-75, 50, 210); zs = np.linspace(-32, 175, 340); X, Zz = np.meshgrid(xs, zs); h = cm.height(X, Zz); r = cm.d_road(X, Zz); st = np.abs(Zz + 21) - cm.SW; p = cm.d_path(X, Zz)
    me = bpy.data.meshes.new('g'); nx = len(xs); me.from_pydata([(float(a), float(b), float(c)) for a, b, c in zip(X.ravel(), Zz.ravel(), h.ravel())], [], [(j * nx + i, j * nx + i + 1, (j + 1) * nx + i + 1, (j + 1) * nx + i) for j in range(len(zs) - 1) for i in range(nx - 1)]); g = bpy.data.objects.new('g', me); sc.collection.objects.link(g)
    ca = me.color_attributes.new('Tint', 'FLOAT_COLOR', 'POINT'); c = np.empty(X.shape + (4,)); c[...] = (.52, .66, .30, 1); c[(X > 35)] = (.62, .74, .82, 1); c[p < 0] = (.86, .66, .44, 1); c[np.minimum(r, st) < 0] = (.90, .84, .74, 1); ca.data.foreach_set('color', c.astype('f').ravel()); gm = bpy.data.materials.new('LibGroundMap'); me.materials.append(gm)
    sc.render.engine = 'BLENDER_EEVEE'; sc.render.resolution_x, sc.render.resolution_y = W, D; sc.view_settings.view_transform = 'Standard'; sc.render.film_transparent = False; sc.render.image_settings.file_format = 'PNG'
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(X1 - X0, V1 - V0); cam.data.clip_end = 900
    m = Matrix.Rotation(math.pi / 2 - TILT, 3, 'X'); cx, cv = (X0 + X1) / 2, (V0 + V1) / 2; u = Vector((0, math.sin(TILT), math.cos(TILT))); f = Vector((0, math.cos(TILT), -math.sin(TILT))); cam.location = Vector((cx, 0, 0)) + u * cv - f * 400; cam.rotation_euler = m.to_euler()
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    def nodes(kind):
        for mt in bpy.data.materials:
            n = mt.name.split('.')[0]; mt.use_nodes = True; t = mt.node_tree; t.nodes.clear(); o = t.nodes.new('ShaderNodeOutputMaterial'); e = t.nodes.new('ShaderNodeEmission'); t.links.new(e.outputs[0], o.inputs[0])
            if kind == 'colour':
                v = t.nodes.new('ShaderNodeVertexColor'); v.layer_name = 'Tint'; mix = t.nodes.new('ShaderNodeMixRGB'); mix.blend_type = 'MULTIPLY'; mix.inputs[0].default_value = 1; t.links.new(v.outputs[0], mix.inputs[1]); mix.inputs[2].default_value = (1, 1, 1, 1); path = 'tex/' + n + '.png'
                if n == 'LibCampWin': mix.inputs[1].default_value = (0, 0, 0, 1); t.links.remove(mix.inputs[1].links[0]); mix.inputs[1].default_value = (.10, .22, .32, 1)
                elif os.path.exists(path): q = t.nodes.new('ShaderNodeTexImage'); q.image = bpy.data.images.load(os.path.abspath(path), check_existing=True); t.links.new(q.outputs[0], mix.inputs[2])
                geo = t.nodes.new('ShaderNodeNewGeometry'); dot = t.nodes.new('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'; dot.inputs[1].default_value = (.45, -.45, .77); t.links.new(geo.outputs['Normal'], dot.inputs[0]); a = t.nodes.new('ShaderNodeMath'); a.operation = 'MULTIPLY_ADD'; a.inputs[1].default_value = .55; a.inputs[2].default_value = .62; t.links.new(dot.outputs['Value'], a.inputs[0]); s = t.nodes.new('ShaderNodeMixRGB'); s.blend_type = 'MULTIPLY'; s.inputs[0].default_value = 1; t.links.new(mix.outputs[0], s.inputs[1]); t.links.new(a.outputs[0], s.inputs[2]); t.links.new(s.outputs[0], e.inputs[0])
            elif kind == 'line' and n in ('LibCampLeaf', 'LibCampFibre', 'LibCampGrass', 'LibNet', 'LibCloth'): e.inputs[0].default_value = (.5, .30, .80, 1)
            elif kind == 'line': geo = t.nodes.new('ShaderNodeNewGeometry'); a = t.nodes.new('ShaderNodeVectorMath'); a.operation = 'MULTIPLY_ADD'; a.inputs[1].default_value = (.5, .5, .5); a.inputs[2].default_value = (.5, .5, .5); t.links.new(geo.outputs['Normal'], a.inputs[0]); t.links.new(a.outputs[0], e.inputs[0])
            else: oi = t.nodes.new('ShaderNodeObjectInfo'); t.links.new(oi.outputs['Color'], e.inputs[0])
    b = w.node_tree.nodes['Background'] if 'Background' in w.node_tree.nodes else w.node_tree.nodes.new('ShaderNodeBackground'); b.inputs[0].default_value = (.62, .74, .82, 1)
    for o in sc.objects:
        k = ids.get(o.name, 0); o.color = (k / 20, k / 20, k / 20, 1)
    for kind in ('colour', 'line', 'zone'):
        nodes(kind); sc.view_settings.view_transform = 'Raw' if kind != 'colour' else 'Standard'; sc.eevee.taa_render_samples = 1 if kind == 'zone' else 16; sc.render.filter_size = .01 if kind == 'zone' else 1.2; sc.render.filepath = '//campus/atlas-' + kind if False else os.path.abspath('campus/atlas-' + kind + '.png'); bpy.ops.render.render(write_still=True)

    cam.data.type = 'PERSP'; cam.data.angle = math.radians(34); sc.render.resolution_x = sc.render.resolution_y = 420; sc.render.film_transparent = True; allz = {o: ids.get(o.name, 0) for o in sc.objects if o.type == 'MESH'}
    for i in range(1, 18):
        q = cm.Z[i]; obs = [o for o, k in allz.items() if k == i]
        for o in allz: o.hide_render = o not in obs
        P = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box if not ('Rail' in o.name or i == 17 and not any(k in o.name for k in ('Wall', 'Prize')))]; lo = Vector([min(p[k] for p in P) for k in range(3)]); hi = Vector([max(p[k] for p in P) for k in range(3)]); c = (lo + hi) / 2; a = math.radians(q['face'] + (24 if i % 2 else -24)); d = Vector((math.sin(a), math.cos(a), .34)).normalized(); r = (hi - lo).length / 2; dist = r / math.sin(math.radians(17)) * (.80 if i not in (4, 17) else .74); cam.location = c + d * dist; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
        for kind in ('colour', 'line'): nodes(kind); sc.view_settings.view_transform = 'Raw' if kind != 'colour' else 'Standard'; sc.eevee.taa_render_samples = 16; sc.render.filter_size = 1.2; sc.render.filepath = os.path.abspath(f'campus/face-{kind}-{i}.png'); bpy.ops.render.render(write_still=True)

def paint():
    import numpy as np
    from PIL import Image, ImageDraw, ImageFilter
    from scipy.ndimage import map_coordinates, gaussian_filter, sobel, binary_dilation, binary_closing, median_filter
    from textures import noise
    L = lambda n: np.asarray(Image.open(f'campus/atlas-{n}.png').convert('RGB')).astype('f') / 255; col, nrm, zone = L('colour'), L('line'), np.rint(L('zone')[..., 0] * 20).astype(int); zone = median_filter(zone, 3)
    H_, W_ = zone.shape; Y, X = np.mgrid[0:H_, 0:W_].astype('f'); n1, n2 = (noise(H_, W_, 26, 20, 3) - .5, noise(H_, W_, 24, 22, 3) - .5); wob = lambda a, k=5.: np.stack([map_coordinates(a[..., c], (Y + n1 * k, X + n2 * k), order=1, mode='nearest') for c in range(a.shape[2])], -1)
    c = np.stack([median_filter(col[..., k], 5) for k in range(3)], -1); c = wob(c); l = c @ (.3, .59, .11); q = np.floor(l * 9 + n1 * .8) / 9 + .06; c = c * (q / np.maximum(l, .02))[..., None]; c = np.clip(c, 0, 1); lum = (c @ (.3, .59, .11))[..., None]; c = lum + (c - lum) * 1.12
    g = lambda a: np.hypot(sobel(a, 0), sobel(a, 1)); e = sum(g(gaussian_filter(nrm[..., k], .7)) for k in range(3)); e = np.clip(e * .62 - .26, 0, 1); z = g(zone.astype('f')) > 0; e = np.maximum(e, gaussian_filter(z.astype('f'), 1.0) * 1.9); e = np.clip(wob(e[..., None], 5.)[..., 0], 0, 1) * (.72 + .5 * noise(H_, W_, 60, 50, 2)); e = np.clip(gaussian_filter(e, .5) * 1.05, 0, 1)
    paper = np.array((250, 240, 214)) / 255; grain = noise(H_, W_, 180, 180, 2); wash = noise(H_, W_, 7, 6, 4); INK = np.array((70, 48, 84)) / 255
    def ink(a, k, lift): a = paper * (1 - k) + a * k; a = a * (1 - lift) + paper * lift; a = a * (.93 + .10 * wash)[..., None] * (.965 + .05 * grain)[..., None]; return a * (1 - e[..., None] * .82) + INK * e[..., None] * .82
    bright = ink(np.clip(c * 1.06, 0, 1) ** .86, .92, .06); grey = lum; vio = np.array((104, 70, 164)) / 255 * (1 - grey) + np.array((226, 206, 240)) / 255 * grey; dim = ink(vio, .90, .05); land = ink(np.clip(c, 0, 1) ** .80, .80, .16)
    # everything outside the fence fades into bare paper
    vig = np.minimum(np.minimum(X, W_ - X) / 90, np.minimum(Y, H_ - Y) / 90); fade = np.clip(vig + (wash - .5) * 1.3, 0, 1)[..., None]; img = land.copy(); m = (zone > 0)[..., None]; img = np.where(m, dim, img); img = img * fade + paper * (.94 + .08 * wash)[..., None] * (1 - fade)
    S = .75; out = lambda a: Image.fromarray((np.clip(a, 0, 1) * 255).astype('u1')); size = (int(W_ * S), int(H_ * S)); out(img).resize(size, Image.LANCZOS).save('tex/LibCampMap.png'); info = dict(x0=X0, x1=X1, v0=V0, v1=V1, sin=math.sin(TILT), cos=math.cos(TILT), w=size[0], h=size[1], cuts=[])
    sheet = Image.new('RGBA', (2048, 2048), (0, 0, 0, 0)); cur = [4, 4, 0]
    for i in range(1, 18):
        k = binary_closing(zone == i, iterations=2); k = wob(k.astype('f')[..., None], 5.)[..., 0]; k = np.clip(gaussian_filter(k, .8) * 1.6 - .2, 0, 1); ys, xs = np.where(k > .05); y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1; a = np.dstack([np.clip(bright[y0:y1, x0:x1], 0, 1), k[y0:y1, x0:x1]]); im = Image.fromarray((a * 255).astype('u1'), 'RGBA'); im = im.resize((max(1, int(im.width * S)), max(1, int(im.height * S))), Image.LANCZOS)
        if cur[0] + im.width + 4 > 2048: cur = [4, cur[1] + cur[2] + 4, 0]
        sheet.paste(im, (cur[0], cur[1])); info['cuts'].append(dict(id=i, u=cur[0], v=2048 - cur[1] - im.height, w=im.width, h=im.height, x=round((x0 + x1) / 2 / W_, 5), y=round(1 - (y0 + y1) / 2 / H_, 5))); cur[0] += im.width + 4; cur[2] = max(cur[2], im.height); assert cur[1] + im.height < 2048
    sheet.save('tex/LibCampMapCuts.png'); json.dump(info, open('campus/CampusMap.json', 'w')); print('map', size, 'cuts', cur)
    faces = Image.new('RGB', (2048, 2048), (255, 252, 240))
    for i in range(1, 18):
        A = np.asarray(Image.open(f'campus/face-colour-{i}.png').convert('RGBA')).astype('f') / 255; B = np.asarray(Image.open(f'campus/face-line-{i}.png').convert('RGBA')).astype('f') / 255; h, w = A.shape[:2]; al = A[..., 3:]; yy, xx = np.mgrid[0:h, 0:w].astype('f'); m1, m2 = noise(h, w, 9, 9, 3) - .5, noise(h, w, 8, 9, 3) - .5
        wb = lambda a, k=4.: np.stack([map_coordinates(a[..., c], (yy + m1 * k, xx + m2 * k), order=1, mode='nearest') for c in range(a.shape[2])], -1); a = wb(A[..., :3] * al + (1 - al)); al = wb(al); lu = (a @ (.3, .59, .11))[..., None]; a = np.clip(lu + (a - lu) * 1.12, 0, 1) ** .84; b = B[..., :3] * B[..., 3:]
        ed = sum(g(gaussian_filter(b[..., k], .6)) for k in range(3)); ed = np.clip(ed * .62 - .24, 0, 1) + gaussian_filter((g(B[..., 3]) > .5).astype('f'), .8) * 1.3; ed = np.clip(wb(ed[..., None])[..., 0], 0, 1) * (.75 + .4 * noise(h, w, 24, 24, 2)); wsh = noise(h, w, 5, 5, 3); base = np.array((255, 252, 240)) / 255 * (.96 + .05 * wsh)[..., None]; out_ = base * (1 - al) + a * (.93 + .1 * wsh)[..., None] * al; ed = np.clip(ed, 0, 1)[..., None] * .8; out_ = out_ * (1 - ed) + INK * ed; faces.paste(Image.fromarray((np.clip(out_, 0, 1) * 255).astype('u1')).resize((400, 400), Image.LANCZOS), ((i - 1) % 5 * 408 + 4, (i - 1) // 5 * 408 + 4))
    faces.save('tex/LibCampFaces.png')
    import campus_tex as ct
    def icon(name, n, f): im = Image.new('RGBA', (n * 4, n * 4), (0, 0, 0, 0)); f(ImageDraw.Draw(im), n * 4); im.resize((n, n), Image.LANCZOS).save(f'tex/{name}.png')
    def you(d, n): P = lambda k: [(n * (.5 + x * k), n * (.5 + y * k)) for x, y in ((0, -.46), (.34, .36), (0, .18), (-.34, .36))]; d.polygon(P(1.02), fill=(255, 252, 240, 255)); d.line(P(1.02) + P(1.02)[:2], fill=(255, 252, 240, 255), width=int(n * .09), joint='curve'); d.polygon(P(.84), fill=(224, 48, 44, 255))
    def swirl(d, n): d.ellipse((2, 2, n - 2, n - 2), fill=(255, 251, 238, 255)); d.ellipse((n * .08, n * .08, n * .92, n * .92), fill=(116, 58, 190, 255)); d.line([(n * (.5 + .036 * t * math.cos(t)), n * (.5 + .036 * t * math.sin(t))) for t in [k * .2 for k in range(4, 44)]], fill=(238, 206, 255, 255), width=int(n * .09), joint='curve')
    def check(d, n): d.ellipse((2, 2, n - 2, n - 2), fill=(255, 251, 238, 255)); d.ellipse((n * .08, n * .08, n * .92, n * .92), fill=(40, 158, 104, 255)); d.line([(n * .28, n * .52), (n * .44, n * .68), (n * .73, n * .34)], fill=(255, 253, 244, 255), width=int(n * .12), joint='curve')
    def lock(d, n): d.ellipse((2, 2, n - 2, n - 2), fill=(255, 251, 238, 255)); d.ellipse((n * .08, n * .08, n * .92, n * .92), fill=(108, 104, 128, 255)); d.arc((n * .34, n * .20, n * .66, n * .58), 180, 360, fill=(255, 251, 238, 255), width=int(n * .08)); d.rounded_rectangle((n * .28, n * .44, n * .72, n * .74), n * .05, fill=(255, 251, 238, 255))
    icon('LibCampYou', 96, you); icon('LibCampBadge0', 64, lock); icon('LibCampBadge1', 64, swirl); icon('LibCampBadge2', 64, check)
    for i in range(1, 18):
        r = 96; im = Image.new('RGBA', (2 * r, 2 * r), (0, 0, 0, 0)); d = ImageDraw.Draw(im); d.ellipse((1, 1, 2 * r - 2, 2 * r - 2), fill=(255, 251, 238, 255)); d.ellipse((9, 9, 2 * r - 10, 2 * r - 10), fill=ct.COL[i] + (255,)); ct.emblem(d, i, r, r, r * .80); im.resize((128, 128), Image.LANCZOS).save(f'tex/LibCampIcon{i}.png')
if __name__ == '__main__': render() if '--' in sys.argv else paint()
