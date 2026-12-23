import math
from pathlib import Path
base=Path(__file__).resolve().parent
verts=[None]; groups={}
for line in (base/'medieval_bard_seated.obj').read_text().splitlines():
 a=line.split()
 if not a:continue
 if a[0]=='v': verts.append(tuple(map(float,a[1:])))
 if a[0]=='o':obj=a[1]
 if a[0]=='usemtl':mat=a[1][4:]
 if a[0]=='f':groups.setdefault((obj,mat),[]).append(tuple(int(i.split('/')[0]) for i in a[1:]))
def parts(fs):
 lookup={}
 for f in fs:
  new=set(f)
  for i in f:
   if i in lookup:new.update(lookup[i])
  for i in new:lookup[i]=new
 return list({id(v):v for v in lookup.values()}.values())
def bounds(ids):
 return [(round(min(t)*1000),round(max(t)*1000)) for t in zip(*(verts[i] for i in ids))]

import bpy,bmesh
from mathutils import Vector as V
from math import cos,sin,pi
bpy.ops.wm.read_factory_settings(use_empty=True)
colors={}
for ln in (base/'medieval_bard.mtl').read_text().splitlines():
 if ln.startswith('newmtl'):name=ln.split()[1][4:]
 if ln.startswith('Kd '):colors[name]=tuple(float(x) for x in ln.split()[1:])
colors.update(Skin=(.86,.61,.45),Hair=(.225,.107,.066),Lip=(.55,.21,.17),Iris=(.19,.43,.38),Ink=(.085,.04,.04),Lock=(.35,.17,.09),PurpleCloth=(.56,.105,.31),PurpleDark=(.31,.055,.17))
# Work in the generator's Y-up coordinates until the final conversion.
bones={}
def bone(name,parent,p):
 bones[name]=(parent,V(p))
bone('Seat',None,(0,0,0))
bone('Sway','Seat',(0,.63,0))
bone('Gaze','Sway',(-.02,1.102,.086))
bone('Plume','Gaze',(-.14,1.27,.14))
bone('Tap','Seat',(-.26,.51,.25))
bone('Strum','Sway',(-.323,.78,.29))
bone('Pick','Strum',(-.108,.778,.331))
bone('Shift','Sway',(.268,.78,.095))
bone('Fret','Shift',(.309,.913,.037))
points=[];faces=[];mats=[];weights=[]
def point(v,w):
 points.append(V(v));weights.append({w:1} if isinstance(w,str) else w)
 return len(points)-1
def face(f,m):
 faces.append(f);mats.append(list(colors).index(m))
def blend(a,b,t):
 t=max(0,min(1,t));return {a:1-t,b:t}
for (o,m),fs in groups.items():
 if o=='Bard_Head':continue
 remap={}
 for j,ids in enumerate(parts(fs)):
  finger=None
  if 'Hand' in o and j:
   finger=('Note' if o.endswith('L') else 'Pluck')+str(j)
   bone(finger,'Fret' if o.endswith('L') else 'Pick',sum((V(verts[i]) for i in sorted(ids)[:5]),V())/5-(V((0,0,0)) if o.endswith('L') else V((0,0,.041))))
  for i in ids:
   v=V(verts[i]);x,y,z=v
   w='Sway'
   if 'Hat' in o or 'Hair' in o:w='Plume' if 'Feather' in m else 'Gaze'
   if 'Arm_R' in o or 'Hand_R' in o:
    t=1 if 'Hand' in o else max(0,min(1,(x+.30)*3.0+(z-.18)*2.0)) if j or m in ['WhiteShirt','GoldTrim'] else 0
    # Roll the picking elbow out and arc the sleeve over the lute's upper bout.
    bend=max(0,min(1,(.98-y)/.17))
    if 'Hand' in o:
     v.z-=.041+.075*max(0,min(1,(z-.36)/.056))
    else:
     reach=max(0,min(1,(x+.28)/.18))
     v.z+=bend*(.159*(1-reach**2)-.02*reach)
     v.x-=bend*.042*(1-reach)
    w=finger or ('Pick' if 'Hand' in o else blend('Strum','Pick',t) if t else blend('Sway','Strum',(.91-y)*7))
   if 'Arm_L' in o or 'Hand_L' in o:
    if 'Arm' in o:v.z-=.052*max(0,min(1,(x-.11)/.1))
    w=finger or ('Fret' if 'Hand' in o else blend('Shift','Fret',(y-.81)*9) if j or m=='WhiteShirt' else blend('Sway','Shift',(.94-y)*6))
   if 'Tunic' in o or 'Torso' in o or 'Body' in o:w=blend('Seat','Sway',(y-.55)*6)
   if 'Leg' in o or 'Crate' in o or 'Boot' in o:w='Tap' if 'Boot_R' in o else 'Seat'
   if o=='Bard_Body' and j==1:v.z-=.031
   if o=='Bard_Torso' and m=='WhiteShirt' and j>0:v.z-=.032
   remap[i]=point(v,w)
 for f in fs:face(tuple(remap[i] for i in f),m)
# Face space in millimetres, angled down towards the strings.
R=V((.981,.049,.188)).normalized();F=V((-.19,-.235,.953)).normalized()
U=F.cross(R).normalized();F=R.cross(U)
def local(x,y,z):return V((-.024,1.205,.116))+.001*(R*x+U*y+F*z)
def loft(rows,m,w='Gaze'):
 prev=None
 for row in rows:
  a=[point(local(*p),w) for p in row]
  if prev:
   for i in range(len(a)):face((prev[i-1],prev[i],a[i],a[i-1]),m)
  else:face(tuple(reversed(a)),m)
  prev=a
 face(tuple(a),m)
def egg(x,y,z,a,b,c,m,w='Gaze',tilt=0,n=12):
 rows=[]
 for k in range(9):
  h=(k-4)*1.54/4
  rows.append([(x+a*cos(h)*sin(t),y+b*sin(h)+tilt*cos(h)*sin(t),z+c*cos(h)*cos(t)) for t in [2*pi*i/n for i in range(n)]])
 loft(rows,m,w)
def stroke(path,m,w='Gaze'):
 rows=[]
 for i,(x,y,z,r) in enumerate(path):
  d=V(path[min(i+1,len(path)-1)][:3])-V(path[max(i-1,0)][:3])
  h=d.cross(V((0,0,1))).normalized();q=h.cross(d).normalized()
  rows.append([V((x,y,z))+r*(h*cos(j*pi/4)+q*sin(j*pi/4)) for j in range(8)])
 loft(rows,m,w)
loft([[(a*sin(t),y,z+b*cos(t)) for t in [i*pi/14 for i in range(28)]] for y,a,b,z in
 [(-114,20,24,36),(-106,38,43,26),(-87,57,60,15),(-57,73,78,6),(-30,84,89,1),(-8,85,88,0),(14,85,93,0),(62,88,99,-3),(101,70,80,-6),(122,36,44,-6)]],'Skin')
egg(0,-32,89,11,27,12,'Skin')
egg(0,-50,98,12,9,10,'Skin')
egg(0,-72,84,28,4,5,'Lip')
egg(0,-100,64,22,20,13,'Hair')
for s in [-1,1]:
 egg(s*83,-19,0,13,26,16,'Skin')
 egg(s*90,-20,9,6,15,6,'Lip')
 egg(s*83,-41,5,4,6,4,'GoldTrim')
 x=s*31
 bone('Blink'+str(s),'Gaze',local(x,-14,84))
 w='Blink'+str(s)
 egg(x,-14,81,16,7.5,8,'WhiteShirt',w)
 egg(x-1,-15,88,6,6.6,2.5,'Iris',w)
 egg(x-1,-15,90,3.8,4.7,1.5,'Ink',w)
 egg(x-3,-12,92,1.8,1.8,1.2,'WhiteShirt',w,n=6)
 stroke([(s*15,-13,85,1),(s*26,-7,90,2),(s*39,-7,86,2.1),(s*50,-12,75,1)],'Hair',w)
 stroke([(s*13,2,91,2),(s*24,5,90,5),(s*40,9,83,4),(s*57,5,72,1)],'Hair')
 stroke([(0,-69,88,2),(s*17,-68,86,2),(s*31,-63,79,.6)],'Ink')
 stroke([(0,-59,97,2),(s*12,-60,96,6),(s*26,-60,88,4),(s*36,-56,81,1)],'Hair')
 stroke([(s*53,58,63,15),(s*71,17,53,13),(s*76,-25,40,10),(s*69,-54,45,2)],'Hair')
 stroke([(s*61,44,71,3),(s*72,13,64,5),(s*78,-24,50,1)],'Lock')
 stroke([(s*46,48,82,12),(s*43,29,87,9),(s*28,21,93,1)],'Hair')
# Gilt brooch and the folded collar.
egg(0,-141,45,17,19,8,'GoldTrim','Sway')
egg(0,-141,52,11,13,5,'Iris','Sway')
for s in [-1,1]:
 stroke([(s*6,-142,44,7),(s*41,-123,33,13),(s*81,-122,0,7)],'WhiteShirt','Sway')
def convert(v):return (v.x,-v.z,v.y)
mesh=bpy.data.meshes.new('Court musician')
mesh.from_pydata([convert(v) for v in points],[],faces)
actor=bpy.data.objects.new('Bard',mesh)
bpy.context.collection.objects.link(actor)
for name,rgb in colors.items():
 m=bpy.data.materials.new(name);m.diffuse_color=(*[v**2.2 for v in rgb],1)
 mesh.materials.append(m)
for p,mat in zip(mesh.polygons,mats):
 p.material_index=mat;p.use_smooth=list(colors)[mat] not in ('CrateWood','LuteDark','LuteTop','Strings')
bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
arm=bpy.data.armatures.new('Lutenist')
rig=bpy.data.objects.new('BardRig',arm)
bpy.context.collection.objects.link(rig);bpy.context.view_layer.objects.active=rig
bpy.ops.object.mode_set(mode='EDIT')
for name,(parent,pos) in bones.items():
 bone=arm.edit_bones.new(name);bone.head=convert(pos);bone.tail=bone.head+V((0,0,.035))
 if parent:bone.parent=arm.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT')
for name in bones:
 g=actor.vertex_groups.new(name=name)
 for i,w in enumerate(weights):
  if w.get(name,0)>0:g.add([i],w[name],'REPLACE')
actor.modifiers.new('Performance','ARMATURE').object=rig
actor.parent=rig
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(base/'Court Bard.blend'))
bpy.ops.export_scene.fbx(filepath=str(base.parents[1]/'Unity/Assets/KnightVsArcher/Resources/Characters/CourtBard.fbx'),bake_anim=False,add_leaf_bones=False,axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE')
