import bpy,os,math
from mathutils import Vector
from pathlib import Path
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.expanduser('~/Downloads/medieval_mercenary_hero.glb'))
s=bpy.context.scene
meshes=[o for o in s.objects if o.type=='MESH']
out=Path.cwd().parent/'Unity/Assets/KnightVsArcher/Resources/Characters'
tex=out/'Huscarl';tex.mkdir(exist_ok=True)
for im in bpy.data.images:
 if im.name.startswith(('wood_','seax_')):continue
 im.filepath_raw=str(tex/(im.name+'.png'));im.file_format='PNG';im.save()
def ramp(a,b,x):
 t=min(1,max(0,(x-a)/(b-a)));return t*t*(3-2*t)
arm=bpy.data.objects.new('HuscarlRig',bpy.data.armatures.new('HuscarlRig'));s.collection.objects.link(arm)
bpy.context.view_layer.objects.active=arm;bpy.ops.object.mode_set(mode='EDIT')
def chain(names,points,parent=None,side=1,suf=''):
 for n,a,c in zip(names.split(),points,points[1:]):
  b=arm.data.edit_bones.new(n+suf);b.head=(side*a[0],*a[1:]);b.tail=(side*c[0],*c[1:])
  if parent:b.parent=arm.data.edit_bones[parent]
  parent=b.name
chain('Root Pelvis Spine Chest Neck Head Plume',[(0,0,.02),(0,0,.95),(0,0,1.12),(0,0,1.28),(0,0,1.52),(0,0,1.594),(0,0,1.82),(0,0,1.88)])
for sign,suf in [(1,'_L'),(-1,'_R')]:
 # The left hand stays as authored: fingers hang straight along the forearm from the wrist.
 points=[(.04,0,1.43),(.22,0,1.425),(.28,.008,1.147),(.255,-.043,.917),(.2638,-.0474,.7469)] if sign>0 else [(.04,0,1.43),(.222,0,1.43),(.32,-.063,1.145),(.158,-.216,1.036),(.080,-.29,.99)]
 chain('Clavicle UpperArm Forearm Hand',points,'Chest',sign,suf)
 chain('Thigh Shin Foot Toe',[(.119,0,.946),(.12,-.015,.494),(.123,.01,.106),(.123,-.119,.045),(.123,-.19,.04)],'Pelvis',sign,suf)
bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.select_all(action='DESELECT')
# Soft folds draped over the shoulders, with the top edge following the neck.
verts=[];faces=[];N=48
rings=[(.082,1.45),(.177,1.449),(.186,1.462),(.168,1.474),(.157,1.477),(.166,1.494),(.138,1.507),(.144,1.518),(.121,1.54),(.128,1.555),(.111,1.569),(.085,1.555),(.082,1.45)]
for j,(r,h) in enumerate(rings):
 for i in range(N):
  t=i*math.tau/N;u=math.sin(t);v=math.cos(t)
  dr=.004*math.sin(t*5+j*.33)+.002*math.cos(11*t)
  drop=max(0,-v)**3
  verts.append(((r+dr)*u,(r+dr)*v-.014,h-.044*drop+.012*math.sin(t*2+j*.5)))
  if j:
   k=(j-1)*N+i;l=(j-1)*N+(i+1)%N
   faces.append((k,k+N,l+N,l))
data=bpy.data.meshes.new('Mantle');data.from_pydata(verts,[],faces);data.update()
uv=data.uv_layers.new(name='UVMap')
for p in data.polygons:
 p.use_smooth=True
 for idx in p.loop_indices:
  q=data.loops[idx].vertex_index
  uv.data[idx].uv=((p.index%N+int(q%N!=p.index%N))*3/N,(q//N)/12)
data.materials.append(bpy.data.materials['wool_olive'])
cowl=bpy.data.objects.new('Mantle',data);s.collection.objects.link(cowl);meshes.append(cowl)
# The supplied shoe was an open patchwork. Keep the shafts, rebuild below the ankle.
import bmesh
leg=bpy.data.objects['LegsAndBoots']
bm=bmesh.new();bm.from_mesh(leg.data)
seen=set();remove=[]
for v in bm.verts:
 if v in seen:continue
 q=[v];seen.add(v)
 for a in q:
  for e in a.link_edges:
   w=e.other_vert(a)
   if w not in seen:q.append(w);seen.add(w)
 if max(a.co.z for a in q)<.108:remove.extend(q)
bmesh.ops.delete(bm,geom=remove,context='VERTS')
bm.to_mesh(leg.data);bm.free()
def shoe_part(rows,m):
 n=len(rows[0]);end=(len(rows)-1)*n
 faces=[tuple(reversed(range(n))),tuple(range(end,end+n))]
 for k in range(0,end,n):
  for j in range(n):
   a=k+j;b=k+(j+1)%n
   faces.append((a,b,b+n,a+n))
 data=bpy.data.meshes.new('Welt');data.from_pydata(sum(rows,[]),[],faces);data.update()
 data.materials.append(bpy.data.materials[m])
 uv=data.uv_layers.new(name='UVMap')
 for p in data.polygons:
  p.use_smooth=p.index>=2
  for i in p.loop_indices:
   v=data.vertices[data.loops[i].vertex_index].co
   uv.data[i].uv=(5*(v.x+.44*v.z),4*(v.y-.65*v.z))
 bm=bmesh.new();bm.from_mesh(data)
 assert all(e.is_manifold for e in bm.edges)
 bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
 bm.to_mesh(data);bm.free()
 o=bpy.data.objects.new('Shoe',data);s.collection.objects.link(o);meshes.append(o)
for side in [-1,1]:
 rows=[];soles=[];welts=[]
 for d,r,h in [(-.077,.018,.078),(-.068,.045,.112),(-.048,.060,.137),(.005,.064,.148),(.039,.061,.134),(.075,.058,.091),(.106,.063,.073),(.149,.064,.061),(.183,.057,.055),(.201,.045,.049),(.211,.025,.039),(.214,.009,.031)]:
  def pt(u,z):return (side*(.137+.175*d)+r*u,-d*length,z)
  length=1
  rows.append([pt(math.cos(i*math.pi/16),.016+(h-.016)*math.sin(i*math.pi/16)) for i in range(17)])
  length=1.014
  soles.append([pt(x,z) for x,z in [(-.94,.002),(-1.055,.006),(-1.06,.019),(-.99,.024),(.99,.024),(1.06,.019),(1.055,.006),(.94,.002)]])
  length=1.021
  welts.append([pt(x,z) for x,z in [(-1,.019),(-1.073,.023),(-1,.027),(1,.027),(1.073,.023),(1,.019)]])
 shoe_part(rows,'leather_dark');shoe_part(soles,'boot_sole');shoe_part(welts,'leather_tan')
 for d,h,r in [(.075,.091,.058),(.106,.073,.063)]:
  shoe_part([[ (side*(.137+.175*(d+v))+(r+.004)*math.cos(i*math.pi/16),-d-v,.024+(h-.014-v*.68)*math.sin(i*math.pi/16)) for i in range(17)] for v in [-.006,.006]],'leather_knot')
for obj in meshes:
 n=obj.name
 if n in ('RightHand','SeaxSword'):
  bpy.data.objects.remove(obj,do_unlink=True);continue
 obj.select_set(True)
 groups={b.name:obj.vertex_groups.new(name=b.name) for b in arm.data.bones}
 for v in obj.data.vertices:
  X,y,z=obj.matrix_world@v.co;x=abs(X);suf='_L' if X>0 else '_R'
  if n=='Mantle':
   a=ramp(1.49,1.58,z)*.55;w={'Chest':1-a,'Head':a}
  elif n in ('Head','Helmet'):
   v.co.x*=1.085;v.co.y*=1.055;v.co.z-=.012
   w={'Head':1}
  elif n=='LeftHand':
   w={'Hand_L':1}
  elif n=='SeaxScabbard':
   v.co.x=-.208+(X+.168)*.37;v.co.z-=.51*(x-.168)
   w={'Pelvis':1}
  elif n.endswith('Bracer') or (n=='Tunic' and z>1 and x>.15):
   a=ramp(.152,.228,x) if n=='Tunic' else 1
   e=ramp(1.21,1.084,z) if X>0 else ramp(1.23,1.058,z+y*.48+.03)
   w={'Chest':1-a,'UpperArm'+suf:a*(1-e),'Forearm'+suf:a*e}
  elif n=='LegsAndBoots' or n.startswith('Shoe'):
   ankle=ramp(.078,.155,z);knee=ramp(.395,.586,z);hip=ramp(.752,.949,z);toe=1-ramp(-.155,-.093,y)
   w={'Pelvis':hip,'Thigh'+suf:knee-hip,'Shin'+suf:ankle-knee,'Foot'+suf:(1-ankle)*(1-toe),'Toe'+suf:(1-ankle)*toe}
  elif n in ('FurPouch','Belt'):w={'Pelvis':1}
  else:
   side=ramp(-.096,.096,X);hem=.84*(1-ramp(.60,.94,z))
   spine=ramp(1.09,1.22,z);chest=ramp(1.22,1.36,z)
   w={'Pelvis':1-spine-hem,'Thigh_L':hem*side,'Thigh_R':hem*(1-side),'Spine':spine-chest,'Chest':chest}
  assert abs(sum(w.values())-1)<.001 and min(w.values())>=0
  for key,weight in w.items():
   if weight>0:groups[key].add([v.index],weight,'REPLACE')
bpy.context.view_layer.objects.active=bpy.data.objects['Tunic']
bpy.ops.object.join()
obj=bpy.context.object;obj.name='Huscarl'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
obj.parent=arm;obj.modifiers.new('Skin','ARMATURE').object=arm
arm.show_in_front=True;arm.data.display_type='STICK'
arm.select_set(True);obj.select_set(True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath('Huscarl.blend'))
bpy.ops.export_scene.fbx(filepath=str(out/'Huscarl_Company.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,mesh_smooth_type='FACE')

