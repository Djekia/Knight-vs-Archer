import bpy, os, math
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
s.render.engine='CYCLES'
s.cycles.samples=12
s.cycles.use_denoising=True
s.render.resolution_x=1440
s.render.resolution_y=1024
s.render.resolution_percentage=100
s.world=bpy.data.worlds.new('Studio')
s.world.color=(.17,.19,.25)
s.view_settings.view_transform='AgX'
s.view_settings.look='AgX - Medium High Contrast'
for pose,x,angle in [('seated',-.73,14),('apose',.65,-19)]:
    bpy.ops.wm.obj_import(filepath=os.path.abspath('medieval_bard_'+pose+'.obj'))
    objs=list(bpy.context.selected_objects)
    pts=[o.matrix_world@v.co for o in objs for v in o.data.vertices]
    z=min(p.z for p in pts)
    print(pose,[(min(p[i] for p in pts),max(p[i] for p in pts)) for i in range(3)])
    root=bpy.data.objects.new(pose,None)
    s.collection.objects.link(root)
    for o in objs:o.parent=root
    root.location=(x,0,-z)
    root.rotation_euler.z=math.radians(angle)
for m in bpy.data.materials:
    if m.node_tree:
        bs=m.node_tree.nodes.get('Principled BSDF')
        if bs:
            c=bs.inputs['Base Color']
            c.default_value=[v**2.1 for v in c.default_value]
            bs.inputs['Roughness'].default_value=.55
bpy.ops.mesh.primitive_plane_add(size=200)
mat=bpy.data.materials.new('Slate')
mat.diffuse_color=(.033,.046,.071,1)
bpy.context.object.data.materials.append(mat)
def aim(o,target):
    o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
for pos,w,col,size in [((-3,-4,5),550,(1,.83,.66),3),((4,-2,3),300,(.68,.8,1),3),((0,2.2,4),750,(1,.75,.48),2)]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    o=bpy.context.object
    o.data.energy=w;o.data.color=col;o.data.shape='DISK';o.data.size=size
    aim(o,(0,0,.9))
bpy.ops.object.camera_add(location=(0,-7,2.55))
cam=s.camera=bpy.context.object
aim(cam,(0,0,.94))
cam.data.type='ORTHO'
cam.data.ortho_scale=3.38
s.render.filepath='//Bard.png'
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath('Bard.blend'))
bpy.ops.render.render(write_still=True)
