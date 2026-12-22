# Head shots of the cast for the court record. Needs Cast.blend and Bear.blend beside it. blender -b -P court_portrait.py      writes tex/LibCourtFace*.png
import bpy, math, os
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; got = {}
for f in ('Cast.blend', 'Bear.blend'):
    with bpy.data.libraries.load(os.path.abspath(f)) as (src, dst): dst.objects = list(src.objects)
    for o in dst.objects:
        if o: got[o.name] = o
for m in bpy.data.materials:
    m.use_nodes = True; n = m.node_tree; n.nodes.clear(); o = n.nodes.new('ShaderNodeOutputMaterial'); v = n.nodes.new('ShaderNodeVertexColor'); v.layer_name = 'Tint'; mul = n.nodes.new('ShaderNodeMixRGB'); mul.blend_type = 'MULTIPLY'; mul.inputs[0].default_value = 1
    n.links.new(v.outputs[0], mul.inputs[1]); mul.inputs[2].default_value = (1, 1, 1, 1); p = 'tex/' + m.name + '.png'
    if os.path.exists(p): t = n.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.abspath(p)); n.links.new(t.outputs[0], mul.inputs[2])
    e = n.nodes.new('ShaderNodeBsdfPrincipled'); n.links.new(mul.outputs[0], e.inputs['Base Color']); e.inputs['Roughness'].default_value = .7; n.links.new(e.outputs[0], o.inputs[0])
s.render.engine = 'BLENDER_EEVEE'; s.render.resolution_x = s.render.resolution_y = 256; s.render.film_transparent = True; s.view_settings.view_transform = 'Standard'; s.render.image_settings.color_mode = 'RGBA'
w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .75
L = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); L.data.energy = 1.6; L.rotation_euler = (math.radians(50), 0, math.radians(-25)); s.collection.objects.link(L)
c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); c.data.type = 'ORTHO'; s.collection.objects.link(c); s.camera = c; c.rotation_euler = (math.pi / 2, 0, 0)
for name, face, z, size in (('Judge', 0, 1.18, .86), ('Eagle', 0, 1.24, .92), ('Ali', 0, .93, .80), ('Goose', 0, 1.33, .72), ('Fox', 6, 1.22, .92), ('Bear', None, None, None)):
    use = [o for n, o in got.items() if n.startswith(name + '_') and '_Arm' not in n and '_Leg' not in n and 'Veil' not in n and 'Crack' not in n and 'Wing' not in n and ('_Face' not in n or n.endswith(str(face)))]
    for o in use: s.collection.objects.link(o)
    if z is None:
        bpy.context.view_layer.update(); h = got['Bear_Head']; pts = [h.matrix_world @ Vector(b) for b in h.bound_box]; z = (min(p.z for p in pts) + max(p.z for p in pts)) / 2 - .03; size = (max(p.z for p in pts) - min(p.z for p in pts)) * 1.12
    flip = name == 'Bear'; c.rotation_euler = (math.pi / 2, 0, math.pi if flip else 0); L.rotation_euler = (math.radians(50), 0, math.radians(155 if flip else -25)); c.location = (0 if name != 'Eagle' else .10, 6 if flip else -6, z); c.data.ortho_scale = size; s.render.filepath = os.path.abspath(f'tex/LibCourtFace{name}.png'); bpy.ops.render.render(write_still=True)
    for o in use: s.collection.objects.unlink(o)
print('PORTRAITS DONE')
