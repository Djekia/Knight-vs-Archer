import bpy,bmesh,math
from pathlib import Path
from mathutils import Vector as V
bpy.ops.wm.read_factory_settings(use_empty=True)
here=Path.cwd()
bpy.ops.import_scene.gltf(filepath=str(here/'Elmin_Tee.glb'))
body=bpy.context.selected_objects[0]
out=here.parents[1]/'Unity/Assets/KnightVsArcher/Resources/Characters'
body.name='Elmin'
b=bmesh.new();b.from_mesh(body.data)
bmesh.ops.delete(b,geom=[v for v in b.verts if abs(v.co.x)>.39 and v.co.z<.926],context='VERTS')
# Remove the jagged upper boundary of the source arms inside the sleeve.
bmesh.ops.delete(b,geom=[v for v in b.verts if abs(v.co.x)>.24 and .89<v.co.z<1.49 and any(f.material_index==0 for f in v.link_faces)],context='VERTS')
b.to_mesh(body.data)
bpy.context.view_layer.objects.active=body
mod=body.modifiers.new('Game resolution','DECIMATE');mod.ratio=.44
bpy.ops.object.modifier_apply(modifier=mod.name)
arm=bpy.data.objects.new('Elmin_Rig',bpy.data.armatures.new('Elmin'))
bpy.context.scene.collection.objects.link(arm)
bpy.context.view_layer.objects.active=arm
bpy.ops.object.mode_set(mode='EDIT')
def bone(n,a,b,p=None):
 e=arm.data.edit_bones.new(n);e.head=a;e.tail=b
 if p:e.parent=arm.data.edit_bones[p]
for n,a,h,p in [('Root',0,.2,None),('Pelvis',.96,1.09,'Root'),('Spine',1.09,1.28,'Pelvis'),('Chest',1.28,1.49,'Spine'),('Neck',1.49,1.59,'Chest'),('Head',1.59,1.82,'Neck'),('Plume',1.82,1.88,'Head')]:
 bone(n,(0,0,a),(0,0,h),p)
digits=[]
for s,suf in [(1,'_L'),(-1,'_R')]:
 def pt(x,y,z):return V((x*s,y,z))
 for labels,parent,points in [
 ('Clavicle UpperArm Forearm Hand','Chest',[(.05,0,1.46),(.277,.014,1.46),(.419,.022,1.201),(.509,-.038,.939),(.54,-.06,.846)]),
 ('Thigh Shin Foot Toe','Pelvis',[(.142,0,.96),(.15,-.025,.54),(.153,.013,.107),(.153,-.116,.045),(.153,-.19,.036)])]:
  for n,a,c in zip(labels.split(),points,points[1:]):
   bone(n+suf,pt(*a),pt(*c),parent);parent=n+suf
 for j,name in enumerate(['Index','Middle','Ring','Little','Thumb']):
  y=-.105+j*.029;z=.851+[.001,0,.005,.013,0][j]
  path=[(.548,y+.002,z+.044),(.564-.002*j,y+.001,z-.009),(.536,y+.003,z-.022),(.511,y+.004,z+.012)] if j<4 else [(.514,-.083,.900),(.49,-.104,.877),(.485,-.085,.852),(.492,-.053,.848)]
  parent='Hand'+suf
  for k,(a,c) in enumerate(zip(path,path[1:])):
   n=name+str(k+1).zfill(2)+suf;bone(n,pt(*a),pt(*c),parent);parent=n
   digits.append((n,pt(*a),pt(*c),.020 if j==4 else [.0168,.0167,.016,.0146][j]))
bpy.ops.object.mode_set(mode='OBJECT')
groups={n.name:body.vertex_groups.new(name=n.name) for n in arm.data.bones}
def smooth(a,b,x):
 t=min(1,max(0,(x-a)/(b-a)));return t*t*(3-2*t)
skinverts={i for f in body.data.polygons if f.material_index==0 for i in f.vertices}
def weights(v):
 x,y,z=v.co;s='_L' if x>0 else '_R';x=abs(x)
 if z>1.62:return {'Head':1}
 if z<.99 and x<.35:
  t=smooth(.07,.16,z);k=smooth(.46,.61,z);p=smooth(.8,.99,z);toe=smooth(.10,.17,-y)
  l=smooth(-.06,.06,v.co.x)
  return {'Pelvis':p,'Thigh_L':(k-p)*l,'Thigh_R':(k-p)*(1-l),'Shin'+s:t-k,'Foot'+s:(1-t)*(1-toe),'Toe'+s:(1-t)*toe}
 shoulder=smooth(.19+.092*smooth(1.52,1.22,z),.329+.009*smooth(1.45,1.15,z),x)
 if x>.365 or (v.index in skinverts and x>.25 and z<1.49):shoulder=1
 if v.index in skinverts and z>1.52 and x>.11:
  v.co.z-=.04*smooth(.11,.16,x)
  v.co.x*=1-.1*smooth(.11,.16,x)
 if v.index not in skinverts and z<1.405 and x<.285:shoulder=0
 if shoulder>.999:
  t=smooth(1.12,1.28,z);w=smooth(.915,.99,z)
  return {'UpperArm'+s:t,'Forearm'+s:w-t,'Hand'+s:1-w}
 h=smooth(1.52,1.62,z)*(1-smooth(.095,.172,x))
 p=smooth(.99,1.15,z);c=smooth(1.17,1.36,z)
 cl=.45*smooth(1.32,1.49,z)*smooth(.12,.24,x)
 return {'Pelvis':1-p,'Spine':p-c,'Chest':(c-h)*(1-shoulder)*(1-cl),'Clavicle'+s:cl*(1-shoulder),'Head':h,'UpperArm'+s:shoulder}
for v in body.data.vertices:
 for n,w in weights(v).items():
  if w>0:groups[n].add([v.index],w,'REPLACE')
bpy.ops.object.select_all(action='DESELECT')
flesh=bpy.data.materials.new('Knuckles')
flesh.diffuse_color=(.53,.26,.157,1)
jersey=bpy.data.materials.new('Stretch knit')
def rounded(n,p,scale,axis=None,material=flesh):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=10,location=p)
 o=bpy.context.object;o.scale=scale
 if axis:o.rotation_euler=axis.to_track_quat('Z','Y').to_euler()
 for f in o.data.polygons:f.use_smooth=True
 o.data.materials.append(material)
 o.vertex_groups.new(name=n).add(list(range(len(o.data.vertices))),1,'REPLACE')
for s,suf in [(1,'_L'),(-1,'_R')]:
 # Continuous sleeve cap, underarm gusset and biceps bridge.
 rounded('Chest',(.165*s,.009,1.338),(.132,.153,.248),None,jersey)
 rounded('UpperArm'+suf,(.316*s,.016,1.411),(.108,.105,.162),V((.48*s,0,-.88)),jersey)
 # Continuous ring loft. The two narrow transition bands flex around elbow and wrist.
 rings=[(.532,-.059,.837,.011,.039),(.535,-.06,.85,.028,.054),(.533,-.061,.868,.042,.061),(.528,-.06,.887,.049,.063),(.52,-.054,.909,.044,.056),(.516,-.046,.925,.047,.053),(.51,-.038,.94,.052,.056),(.501,-.029,.976,.057,.059),(.487,-.019,1.018,.067,.067),(.472,-.009,1.06,.077,.076),(.458,.001,1.10,.084,.082),(.444,.009,1.14,.085,.082),(.431,.016,1.17,.083,.082),(.419,.022,1.201,.083,.085),(.405,.022,1.23,.091,.091),(.389,.021,1.26,.097,.097),(.37,.02,1.30,.103,.103),(.348,.018,1.34,.105,.103),(.328,.017,1.38,.094,.093),(.312,.015,1.41,.071,.069)]
 verts=[];faces=[];count=32
 for j,(x,y,z,r,t) in enumerate(rings):
  for i in range(count):
   a=2*math.pi*i/count
   def contour(v):return math.copysign(abs(v)**(.66+.34*smooth(.885,.941,z)),v)
   ridge=.0023*math.cos((y+t*contour(math.sin(a))+.105)*216)*math.exp(-((z-.883)/.031)**2)*max(0,math.cos(a))
   verts.append((s*(x+r*contour(math.cos(a))*.926+ridge),y+t*contour(math.sin(a)),z+.378*r*math.cos(a)))
   if j:
    k=count*j+i;l=count*j+(i+1)%count
    face=(k-count,l-count,l,k)
    faces.append(face if s>0 else face[::-1])
 faces.append(tuple(reversed(range(count))) if s>0 else tuple(range(count)))
 mesh=bpy.data.meshes.new('Arm');mesh.from_pydata(verts,[],faces);mesh.materials.append(flesh)
 sleeve=bpy.data.objects.new('Arm',mesh);bpy.context.scene.collection.objects.link(sleeve)
 for f in mesh.polygons:f.use_smooth=True
 for name in ['UpperArm','Forearm','Hand']:
  group=sleeve.vertex_groups.new(name=name+suf)
  for i,(_,_,z,_,_) in enumerate(rings):
   upper=smooth(1.11,1.292,z);hand=1-smooth(.895,.986,z)
   value={'UpperArm':upper,'Forearm':1-upper-hand,'Hand':hand}[name]
   if value>0:group.add(list(range(i*count,i*count+count)),value,'REPLACE')
 # The same cross sections that build the forearm continue through the metacarpals.
nail=bpy.data.materials.new('Nail bed')
for start in range(0,len(digits),3):
 pieces=digits[start:start+3]
 path=[pieces[0][1]]+[p[2] for p in pieces]
 thumb=pieces[0][0].startswith('Thumb')
 side=1 if path[0].x>0 else -1
 radius=pieces[0][3]
 def curve(u):
  i=min(2,int(u));t=u-i
  a,b,c,d=path[max(0,i-1)],path[i],path[i+1],path[min(3,i+2)]
  m=(c-a)*.34;n=(d-b)*.34
  return b+(c-b)*(t*t*(3-2*t))+t*(1-t)*(m*(1-t)-n*t)
 vtx=[];quads=[];weights=[];count=18
 for step in range(37):
  u=step/12
  center=curve(u)
  tangent=(curve(min(3,u+.01))-curve(max(0,u-.01))).normalized()
  lateral=V((side,0,0)) if thumb else V((0,1,0))
  normal=tangent.cross(lateral).normalized()
  lateral=normal.cross(tangent).normalized()
  r=radius*(1.02-.062*u+.095*math.exp(-((u-1)/.23)**2)+.064*math.exp(-((u-2)/.19)**2))
  if step>30:r*=math.sqrt(max(.0001,1-((step-30)/6)**2))
  if step<6:r*=.25+.75*math.sin(step*math.pi/12)
  a=smooth(.68,1.32,u);b=smooth(1.73,2.27,u)
  weights.append((1-a,a-b,b))
  for i in range(count):
   ang=2*math.pi*i/count
   def power(x):return math.copysign(abs(x)**.83,x)
   vtx.append(center+r*(lateral*power(math.cos(ang))+normal*power(math.sin(ang))))
   k=step*count+i;l=step*count+(i+1)%count
   if step:quads.append((k-count,l-count,l,k))
 quads.append(tuple(reversed(range(count))))
 quads.append(tuple(range(36*count,37*count)))
 mesh=bpy.data.meshes.new(pieces[0][0]);mesh.from_pydata(vtx,[],quads);mesh.materials.append(flesh)
 digit=bpy.data.objects.new('Finger',mesh);bpy.context.scene.collection.objects.link(digit)
 for f in mesh.polygons:f.use_smooth=True
 for k,piece in enumerate(pieces):
  group=digit.vertex_groups.new(name=piece[0])
  for j,row in enumerate(weights):
   if row[k]>0:group.add(list(range(j*count,j*count+count)),row[k],'REPLACE')
 if thumb:
  rounded(pieces[2][0],curve(2.47)+V((-side*.015,0,0)),(.0027,.010,.008),None,nail)
for o in bpy.context.scene.objects:
 if o.type=='MESH':o.select_set(True)
bpy.context.view_layer.objects.active=body
bpy.ops.object.join()
body.parent=arm;body.modifiers.new('Deform','ARMATURE').object=arm
arm.select_set(True);arm.show_in_front=True;arm.data.display_type='STICK'
print(len(arm.data.bones),len(body.data.vertices),[m.name for m in body.data.materials])
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(here/'Elmin_Rigged.blend'))
bpy.ops.export_scene.fbx(filepath=str(out/'Elmin_Company.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,mesh_smooth_type='FACE')

