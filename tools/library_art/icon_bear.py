# 遊戲圖示的小熊：blender -b Bear.blend -P icon_bear.py -- <輸出.png>，再交給 icon.py 合成
import bpy,math,sys
from mathutils import Vector,Matrix
out=sys.argv[-1]; sc=bpy.context.scene
for m in bpy.data.materials:
    m.use_nodes=True; n=m.node_tree; n.nodes.clear(); o=n.nodes.new('ShaderNodeOutputMaterial'); p=n.nodes.new('ShaderNodeBsdfPrincipled'); n.links.new(p.outputs[0],o.inputs[0])
    p.inputs['Roughness'].default_value=.25 if m.name=='LibShiny' else .7
    a=n.nodes.new('ShaderNodeVertexColor'); a.layer_name=next((x.data.color_attributes[0].name for x in bpy.data.objects if x.type=='MESH' and len(x.data.color_attributes)),'')
    g=n.nodes.new('ShaderNodeGamma'); g.inputs[1].default_value=1.35; n.links.new(a.outputs[0],g.inputs[0]); n.links.new(g.outputs[0],p.inputs['Base Color'])
    if m.name=='LibGlow': n.links.new(a.outputs[0],p.inputs['Emission Color']); p.inputs['Emission Strength'].default_value=.6
for o in bpy.data.objects:
    if o.type=='MESH': print("COL",o.name,[(c.name,c.domain) for c in o.data.color_attributes])
def light(kind,loc,e,size,col):
    l=bpy.data.lights.new('l',kind); l.energy=e; l.size=size; l.color=col; ob=bpy.data.objects.new('l',l); sc.collection.objects.link(ob); ob.location=loc; ob.rotation_euler=(Vector((0,0,1.5))-Vector(loc)).to_track_quat('-Z','Y').to_euler()
light('AREA',(-2.2,3.2,3.6),230,2,(1,.95,.86)); light('AREA',(2.8,2.4,1.6),70,2.5,(.86,.80,1)); light('AREA',(1.6,-2.6,2.8),260,1.2,(.80,.60,1)); light('AREA',(-2,-2.4,2.4),200,1.2,(1,.75,.45))
w=sc.world or bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.75,.70,.9,1); w.node_tree.nodes['Background'].inputs[1].default_value=.45

for o in bpy.data.objects:
    if o.type=='MESH':
        m=o.modifiers.new('s','SUBSURF'); m.levels=m.render_levels=2 if 'Arm' not in o.name else 0
        for p in o.data.polygons: p.use_smooth=True
h=bpy.data.objects['Bear_Head']; h.rotation_euler=(math.radians(3),math.radians(-7),math.radians(-4))
c=bpy.data.cameras.new('c'); c.lens=118; co=bpy.data.objects.new('c',c); sc.collection.objects.link(co); sc.camera=co
co.location=(.95,5.2,1.62); t=Vector((.0,0,1.60)); co.rotation_euler=(t-co.location).to_track_quat('-Z','Y').to_euler()
sc.render.engine='CYCLES'; sc.cycles.samples=64; sc.cycles.use_denoising=True; sc.render.film_transparent=True; sc.render.resolution_x=sc.render.resolution_y=1400; sc.render.resolution_percentage=100; sc.view_settings.view_transform='Standard'
sc.render.image_settings.file_format='PNG'; sc.render.image_settings.color_mode='RGBA'; sc.render.filepath=out; bpy.ops.render.render(write_still=True)
