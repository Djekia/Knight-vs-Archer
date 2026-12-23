import bpy,os,math
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.expanduser('~/Downloads/20261122064854_474f233b.fbx'),use_image_search=False)
s=bpy.context.scene
meshes=[o for o in s.objects if o.type=='MESH']
pts=[o.matrix_world@Vector(v) for o in meshes for v in o.bound_box]
lo=Vector([min(v[i] for v in pts) for i in range(3)])
hi=Vector([max(v[i] for v in pts) for i in range(3)])
print(lo,hi,len(meshes),sum(len(o.data.polygons) for o in meshes),[(o.name,o.type) for o in list(s.objects)[:7]])
print([(i.name,i.size[:]) for i in list(bpy.data.images)[:12]])
print([m.name for m in list(bpy.data.materials)[:10]])
from pathlib import Path
import numpy as np
out=Path.cwd().parent/'Unity/Assets/KnightVsArcher/Resources/Characters'
obj=meshes[0];obj.name='Lion Knight'
bpy.context.view_layer.objects.active=obj
obj.scale*=1.88/(hi.z-lo.z)
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
# The runtime's articulated gauntlet replaces the open right hand at the cuff.
import bmesh
bm=bmesh.new();bm.from_mesh(obj.data)
bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),
 plane_co=(-.635,0,0),plane_no=(-1,0,0),clear_outer=True)
bm.to_mesh(obj.data);bm.free()
# Pack the supplied material maps for Unity Standard.
images=list(bpy.data.images)
for im in images:
 im.scale(2048,2048)
def pixels(im):
 arr=np.empty(2048*2048*4,dtype=np.float32);im.pixels.foreach_get(arr)
 return arr.reshape(-1,4)
metal=pixels(images[1]);metal[:,3]=np.clip(1-pixels(images[3])[:,0],.12,.82)
packed=bpy.data.images.new('LionSteel',2048,2048,alpha=True)
packed.colorspace_settings.name='Non-Color'
packed.alpha_mode='CHANNEL_PACKED'
packed.pixels.foreach_set(metal.ravel())
for im,n in [(images[0],'LionCloth'),(images[2],'LionRelief'),(packed,'LionSteel')]:
 im.filepath_raw=str(out/(n+'.png'));im.file_format='PNG';im.save()
def ramp(a,b,x):
 t=min(1,max(0,(x-a)/(b-a)));return t*t*(3-2*t)
arm=bpy.data.objects.new('LionRig',bpy.data.armatures.new('LionRig'));s.collection.objects.link(arm)
bpy.context.view_layer.objects.active=arm;bpy.ops.object.mode_set(mode='EDIT')
def chain(names,points,parent=None,side=1,suf=''):
 for n,a,c in zip(names.split(),points,points[1:]):
  b=arm.data.edit_bones.new(n+suf);b.head=(side*a[0],*a[1:]);b.tail=(side*c[0],*c[1:])
  if parent:b.parent=arm.data.edit_bones[parent]
  parent=b.name
chain('Root Pelvis Spine Chest Neck Head Plume',[(0,0,.02),(0,0,.95),(0,0,1.12),(0,0,1.28),(0,0,1.52),(0,0,1.594),(0,0,1.82),(0,0,1.88)])
for sign,suf in [(1,'_L'),(-1,'_R')]:
 chain('Clavicle UpperArm Forearm Hand',[(.04,0,1.47),(.211,.02,1.475),(.493,.013,1.41),(.752,-.083,1.347),(.858,-.118,1.317)],'Chest',sign,suf)
 chain('Thigh Shin Foot Toe',[(.115,0,.945),(.137,-.022,.51),(.15,.01,.103),(.15,-.105,.039),(.15,-.16,.035)],'Pelvis',sign,suf)
bpy.ops.object.mode_set(mode='OBJECT')
groups={b.name:obj.vertex_groups.new(name=b.name) for b in arm.data.bones}
for v in obj.data.vertices:
 X,y,z=v.co;x=abs(X);suf='_L' if X>0 else '_R';sign=1 if X>0 else -1
 if z>1.205 and x>.16:
  # Extend the upper arm and forearm for the game's two-bone reach.
  v.co.x+=sign*.303*max(0,min(x,.635)-.245)
  if x>.695:
   t=min(2.8,(x-.695)/.038)
   v.co.x=sign*(.813+.039*math.sin(t)+max(0,x-.802)*math.cos(t))
   v.co.z-=.036*(1-math.cos(t))
  shoulder=ramp(.162,.295,x);wrist=ramp(.593,.662,x);elbow=ramp(.399,.481,x)
  w={'Chest':1-shoulder,'UpperArm'+suf:shoulder-elbow,'Forearm'+suf:elbow-wrist,'Hand'+suf:wrist}
 elif z>=.987:
  spine=ramp(1.054,1.17,z);chest=ramp(1.19,1.34,z);neck=ramp(1.485,1.562,z)*(1-ramp(.105,.17,x));head=ramp(1.563,1.61,z)
  w={'Pelvis':1-spine,'Spine':spine-chest,'Chest':chest-max(neck,head),'Neck':max(neck-head,0),'Head':head}
 else:
  ankle=ramp(.081,.155,z);knee=ramp(.433,.612,z);hip=ramp(.735,.987,z)
  side=ramp(-.065,.065,X);toe=1-ramp(-.154,-.096,y)
  w={'Pelvis':hip,'Thigh_L':side*(knee-hip),'Thigh_R':(1-side)*(knee-hip),'Shin'+suf:ankle-knee,'Foot'+suf:(1-ankle)*(1-toe),'Toe'+suf:(1-ankle)*toe}
 for n,weight in w.items():
  if weight>0:groups[n].add([v.index],weight,'REPLACE')
obj.parent=arm;obj.modifiers.new('Skin','ARMATURE').object=arm
arm.show_in_front=True;arm.data.display_type='STICK'
arm.select_set(True);obj.select_set(True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath('Lion Knight.blend'))
bpy.ops.export_scene.fbx(filepath=str(out/'Lion_Company.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,mesh_smooth_type='FACE')

