import bpy,os,math
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
s.render.engine='CYCLES'
s.cycles.samples=9
s.cycles.use_denoising=True
s.render.resolution_x=1440
s.render.resolution_y=1120
s.render.resolution_percentage=100
s.world=bpy.data.worlds.new('Studio')
s.world.color=(.32,.36,.44)
s.view_settings.look='AgX - Medium High Contrast'
for outfit,x,deg in [('tshirt',-.634,14),('shirtless',.634,-20)]:
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.import_scene.gltf(filepath=os.path.abspath('elmin_unity_model/elmin_mehdiyev_'+outfit+'.glb'))
    objects=list(bpy.context.selected_objects)
    pts=[o.matrix_world@v.co for o in objects if o.type=='MESH' for v in o.data.vertices]
    print(outfit,[(min(v[i] for v in pts),max(v[i] for v in pts)) for i in range(3)])
    root=bpy.data.objects.new(outfit,None)
    s.collection.objects.link(root)
    for o in objects:
        if not o.parent:o.parent=root
    root.location=(x,0,-min(v.z for v in pts))
    root.rotation_euler.z=math.radians(deg)
bpy.ops.mesh.primitive_plane_add(size=200)
floor=bpy.data.materials.new('Slate')
floor.use_nodes=True
floor.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.055,.072,.095,1)
bpy.context.object.data.materials.append(floor)
def aim(o,p):
    o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
for pos,w,col,size in [((-3,-4,5),430,(1,.9,.78),3),((4,-2,3),280,(.72,.85,1),3),((0,2.2,4),520,(1,.88,.72),2)]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    o=bpy.context.object
    o.data.energy=w;o.data.color=col;o.data.shape='DISK';o.data.size=size
    aim(o,(0,0,1))
bpy.ops.object.camera_add(location=(0,-7,1.86))
cam=s.camera=bpy.context.object
aim(cam,(0,0,.946))
cam.data.type='ORTHO'
cam.data.ortho_scale=2.81
s.render.filepath='//Preview.png'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath('Elmin 2.blend'))
bpy.ops.render.render(write_still=True)
