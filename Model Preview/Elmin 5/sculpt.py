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
bpy.ops.import_scene.gltf(filepath=os.path.abspath('../Elmin 2/elmin_unity_model/elmin_mehdiyev_tshirt.glb'))
for o in bpy.context.selected_objects:
 if o.type=='MESH':
    print(o.name,o.dimensions[:],o.matrix_world,[m.name for m in o.data.materials])
import bmesh,numpy as np
from math import *
bm=bmesh.new();bm.from_mesh(o.data)
bmesh.ops.delete(bm,geom=[f for f in bm.faces if f.material_index==1],context='FACES')
for v in bm.verts:
 x,y,z=v.co
 if z>1.608 and abs(x)<.21 and any(f.material_index==0 for f in v.link_faces):
  t=min(1,(z-1.608)/.065)
  v.co.z=1.608+.038*tanh((z-1.608)/.038)
  v.co.x*=1-(.30-.12*max(0,min(1,y/.05)))*t*t
  v.co.y*=1-(.32-.18*max(0,min(1,y/.05)))*t*t
for m in o.data.materials:
 if m.name=='mat_skin':
  nt=m.node_tree;p=nt.nodes.get('Principled BSDF')
  mul=nt.nodes.new('ShaderNodeMixRGB');mul.blend_type='MULTIPLY';mul.inputs[0].default_value=1;mul.inputs[2].default_value=(.85,.75,.7,1)
  src=p.inputs[0].links[0].from_node
  if src.type=='TEX_IMAGE':
   img=src.image
   print('Atlas',img.size[:])
   a=np.empty(len(img.pixels),np.float32);img.pixels.foreach_get(a)
   a.reshape(-1,4)[:,:3]*=[.93,.88,.86]
   img.pixels.foreach_set(a);img.filepath_raw=os.path.abspath('ElminBody.png');img.file_format='PNG';img.save();img.pack()
  nt.nodes.remove(mul)
bm.to_mesh(o.data)
body=o
def mat(name,c):
 m=bpy.data.materials.new(name);m.use_nodes=True
 p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=.51
 return m
skin=mat('Portrait',(.43,.23,.15))
atlas=np.zeros((1024,1024,4),dtype='f');atlas[:,:,3]=1
row=0;left=0;nextrow=0
def grid(name,n,m,fn,flip=False):
 global row,left,nextrow
 if left+n+6>1024:left=0;row=nextrow
 nextrow=max(nextrow,row+m+6)
 sx,sy=(3,4) if name.startswith('Cranium') else (1,1)
 nextrow=max(nextrow,row+m*sy+6)
 pts=[];faces=[];uv=[];colors=[]
 for j in range(m+1):
  for i in range(n+1):
   x,d,h,c=fn(i/n,j/m)
   h+=4*math.exp(-((h-1730)/90)**4) if name!="Auricle" else 4
   pts.append((x*.001,-d*.001,h*.001));colors.append(c)
   uv.append(((left+2.5+i*sx)/1024,(row+2.5+j*sy)/1024))
   k=len(pts)-1
   if i*j:
    f=(k-n-2,k-n-1,k,k-1);faces.append(f[::-1] if flip else f)
 colors=np.array(colors).reshape(m+1,n+1,3)/255
 if sx>1:
  # Supersample the pigment separately from the facial geometry.
  def expand(arr,axis,scale):
   coord=np.arange((arr.shape[axis]-1)*scale+1)/scale
   a=coord.astype(int)
   b=np.minimum(a+1,arr.shape[axis]-1)
   f=(coord-a).reshape((-1,1,1) if axis==0 else (1,-1,1))
   return np.take(arr,a,axis)*(1-f)+np.take(arr,b,axis)*f
  colors=expand(expand(colors,1,sx),0,sy)
  p=expand(expand(np.array(pts).reshape(m+1,n+1,3),1,sx),0,sy)*1000
  x,y,z=np.abs(p[:,:,0]),-p[:,:,1],p[:,:,2]
  rng=np.random.default_rng(137)
  beard=np.clip((1678+.45*x-z)/26,0,1)*np.clip((z-1596)/22,0,1)*np.clip((y-13)/48,0,1)
  beard*=1-.86*np.exp(-((z-1676)/12)**2-(x/35)**4)
  beard+=.9*np.exp(-((z-1688)/6)**2-(x/32)**4)*np.clip((y-90)/20,0,1)
  speck=rng.random(x.shape)
  colors+=(beard*(np.where(speck<.21,-.123,np.where(speck>.952,.112,-.012)))+rng.normal(0,.014,x.shape))[:,:,None]
  colors-=beard[:,:,None]*np.array([.03,.012,.003])
 atlas[row:row+m*sy+5,left:left+n*sx+5,:3]=np.pad(colors,((2,2),(2,2),(0,0)),'edge')
 left+=n*sx+5
 me=bpy.data.meshes.new(name);me.from_pydata(pts,[],faces);me.update();me.materials.append(skin)
 ob=bpy.data.objects.new(name,me);s.collection.objects.link(ob)
 layer=me.uv_layers.new()
 for l in me.loops:layer.data[l.index].uv=uv[l.vertex_index]
 for p in me.polygons:p.use_smooth=True
 return ob
profile=np.array([(1570,69,76,-70),(1596,56,101,-95),(1610,71,122,-112),(1627,88,135,-113),(1644,99,139,-112),(1660,106,133,-110),(1685,109,131,-110),(1710,107,126,-108),(1735,100,121,-107),(1765,99.5,119,-104),(1800,95.2,112,-99),(1826,86,99,-89),(1848,72,82,-73),(1867,51,58,-51),(1880,29,34,-28),(1885,0,4,4)],float)
from functools import lru_cache
@lru_cache(None)
def section(z):
 i=max(0,min(len(profile)-2,np.searchsorted(profile[:,0],z)-1))
 a,b,c,d=profile[max(i-1,0)],profile[i],profile[i+1],profile[min(i+2,len(profile)-1)]
 t=(z-b[0])/(c[0]-b[0])
 if z>=1800:
  r=sqrt(max(0,1-((z-1780)/105)**2))
  return 97*r,6+108*r,6-107*r
 return (b+(c-b)*t*t*(3-2*t)+t*(1-t)*(c[0]-b[0])*((1-t)*(c-a)/(c[0]-a[0])-t*(d-b)/(d[0]-b[0])))[1:]
def g(x,r):return exp(-(x/r)**2)
def smile(x):return 1664-.6*(x/34)**2+0.55*g(x-9,6)
def E(x):return 1733+1.6*(x-35)/20
def face(X,z,co=None):
 x=abs(X);w,f,b=section(z)
 if co is None:co=sqrt(max(0,1-(x/w)**2))
 y=(b+f)/2+co*(f-b)/2
 def G(a,h,r,t):return g(x-a,r)*g(z-h,t)
 orbit=G(37,1734,25,14);cheek=G(57,1707,31,23)
 fold=G(22+.63*(1694-z)-.006*(1694-z)**2,1676,4,28)
 lip=g(x,34)*g(z-smile(x),9)
 alar=G(19,1693,9,7);tip=G(0,1693,16,12)
 nose=G(0,1715,12.8,29)
 chin=G(0,1639,36,17);roll=G(0,1619+0.006*x*x,50,4.5)
 brow=G(32,1747+5*g(x-44,18),32,10)
 bag=G(38,1720+.009*(x-38)**2,20,2)
 furrow=sum(G(0,1767+i*9+.0015*x*x+1.45*sin(x*.14+i),43,1.7) for i in range(3))
 d=10*G(52,1710,38,66)+11*cheek+6*G(64,1667,32,29)-10.5*orbit+14*brow+6*G(0,1750,14,21)
 d+=24*nose+27*tip+17*alar-4*G(24,1696,3,7)-2.6*G(0,1685,17,4.8)
 d+=4*G(0,1677,26,11)-2*G(0,1679,3,7)-1.9*fold-1.9*G(35,1664,5,6)+7*chin-2.9*roll-1.1*bag+3.4*G(38,1724,20,6)-1.04*furrow-2*G(5,1759,2.6,14)
 d-=2.4*G(0,1655,22,4)
 fan=sum(G(59,1732+i*(x-48)*.24,12,1.2) for i in [-1,0,1])
 d+=3*G(0,1754,6,16)-1.3*G(8,1754+.7*x,3,10)-.8*fan
 d+=2*G(15,1676,12,7)+.85*sin(.1*X)*G(32,1682,32,31)
 shade=1-.08*fan-.43*orbit-.06*fold-.128*bag-.091*furrow-.08*G(5,1757,3,13)-.095*roll-.12*G(0,1677,32,8)-.23*G(35,1664,5,7)-.15*G(0,1686,22,4)
 red=cheek+.6*tip+.5*alar
 st=G(0,1645,75,30)+G(0,1678,31,8)
 a=min(1,max(0,co*2))
 return X,y+a*d,z,tuple((v+a*r*red-a*t*st)*(1+a*(shade-1)) for v,r,t in [(176,9,16),(120,-6,8),(92,-4,3)])
def skull(u,v):
 a=pi*(.48*(2*u-1)+.52*(2*u-1)**3);z=1570+315*sin(v*pi/2)
 return face(section(z)[0]*sin(a),z,cos(a))
grid('Cranium and facial planes',256,180,skull)
def patch(x,z,h,c):return x,face(x,z)[1]+h,z,c
for side in [-1,1]:
 def eye(u,v):
  x=17+37*u;q=sin(pi*u)**.72;z=E(x)+(6.15*v-2.6)*q
  r=hypot(x-35,z-1733)
  c=(127,105,96) if r>6.4 else (64,40,26) if 3<r<5.4 else (22,15,14)
  if hypot(side*(x-35)+2,z-1735)<.84:c=(247,243,232)
  return patch(side*x,z,.6+2*q*sin(pi*v),c)
 grid('Eyes',72,22,eye,side<0)
 for sign in [-1,1]:
  def lid(u,v):
   x=17+37*u;q=sin(pi*u)**.72
   z=E(x)+sign*((3.55 if sign>0 else 2.6)+5*v)*q
   return patch(side*x,z,q*(.85+1.25*sin(pi*v))-v**2*2.3,(72,43,33) if v<.13 and sign>0 else (143,90,70) if v<.23 else (122,76,57) if sign>0 else (142,92,70))
  grid('Lid',42,10,lid,side*sign<0)
 def eyebrow(u,v):
  x=9+54*u;z=1742+5.3*sin(pi*u)+3.3*u+side*.65+(v-.5)*11*sin(pi*u)**.47+.38*sin(99*u+v)
  t=58+73*abs(2*v-1)**2+12*sin(377*u+7*v)+5*sin(49*u)+24*u
  return patch(side*x,z,.4+0.4*sin(pi*v),(t,t*.71,t*.54))
 grid('Brow',90,10,eyebrow,side<0)
 def nostril(u,v):
  x=9+12*u;z=1687.5+2.5*u+(v-.5)*3*sin(pi*u)**.6
  return patch(side*x,z,.45,(55,29,22))
 grid('Naris',24,7,nostril,side<0)
 def ear(u,v):
  a=2*pi*u;r=v
  h=1722+34*r*sin(a);w=19*r*cos(a)*(1+.22*sin(a))
  bulge=6*g(r-.82,.12)+4*g(r-.46-.11*sin(3*a),.12)+6*g(r, .35)*g(a-pi,1)-4*g(r,.42)
  x=104+.86*w+.7*bulge-4*r**8
  d=34-.83*w+.72*bulge+.19*(1722-h)
  return side*x,d,h,tuple(t*(.81+.03*bulge) for t in (193,122,94))
 grid('Auricle',64,24,ear,side>0)
for sign in [-1,1]:
 def mouth(u,v):
  x=70*u-35;q=sin(pi*u)**.72;z=smile(abs(x))+sign*v*q*(4.8 if sign>0 else 6.4)
  c=(63,29,23) if v<.16 else (142,88,70) if sign>0 else (167,103,83)
  return patch(x,z,q*(1+1.4*sin(pi*v))-.6*v**6,c)
 grid('Lip',80,12,mouth,sign<0)
print('atlas',nextrow)
im=bpy.data.images.new('ElminFace',1024,1024,alpha=False)
atlas[:181,:261,:3]+=np.random.default_rng(2).normal(0,.009,(181,261,1))
im.pixels.foreach_set(atlas.ravel());im.filepath_raw=os.path.abspath('ElminFace.png');im.file_format='PNG';im.save();im.pack()
nt=skin.node_tree;tex=nt.nodes.new('ShaderNodeTexImage');tex.image=im;nt.links.new(tex.outputs[0],nt.nodes.get('Principled BSDF').inputs[0])
# Inner jersey lining behind neckline
lining=bmesh.new();lining.from_mesh(body.data)
bmesh.ops.delete(lining,geom=[f for f in lining.faces if f.material_index!=4 or f.calc_center_median().z<1.48],context='FACES')
for v in lining.verts:
 v.co.x*=.81;v.co.y*=.84;v.co.z-=.009
for f in lining.faces:f.material_index=0
inner=bpy.data.meshes.new('Collar lining');lining.to_mesh(inner);inner.materials.append(mat('Jersey lining',(.013,.015,.02)))
s.collection.objects.link(bpy.data.objects.new('Collar lining',inner))
# Conforming reflective strips and stitched cuff welts
for side in [-1,1]:
 for low,high,name,col in [(.128,.14,'Reflective piping',(.18,.19,.21)),(.155,.159,'Cuff seam',(.032,.034,.044))]:
  b=bmesh.new();b.from_mesh(body.data)
  bmesh.ops.delete(b,geom=[f for f in b.faces if f.material_index!=4],context='FACES')
  axis=Vector((side*.144,.008,-.260)).normalized()
  origin=Vector((side*.274,.014,1.466))
  for point,normal in [(origin+axis*low,axis),(origin+axis*high,-axis),(Vector((side*.309,0,0)),Vector((side,0,0)))]:
   bmesh.ops.bisect_plane(b,geom=list(b.verts)+list(b.edges)+list(b.faces),plane_co=point,plane_no=normal,clear_inner=True)
  b.normal_update()
  for v in b.verts:v.co+=v.normal*.0013
  for f in b.faces:f.material_index=0
  me=bpy.data.meshes.new(name);b.to_mesh(me);me.materials.append(mat(name,col));ob=bpy.data.objects.new(name,me);s.collection.objects.link(ob)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.object.select_all(action='SELECT')
bpy.context.view_layer.objects.active=body
bpy.ops.object.join()
body.name='Elmin_Tee'
bpy.ops.object.material_slot_remove_unused()
bpy.ops.file.pack_all()
bpy.ops.export_scene.gltf(filepath=os.path.abspath('Elmin_Tee.glb'),export_format='GLB',use_selection=True)
path=os.path.abspath('../../Unity/Assets/KnightVsArcher/Art/Elmin')
os.makedirs(path,exist_ok=True)
bpy.ops.export_scene.fbx(filepath=path+'/Elmin_Tee.fbx',use_selection=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='COPY',embed_textures=True,bake_anim=False)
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
cam.location=(-1.35,-7,2.16);aim(cam,(0,-.03,1.724));cam.data.ortho_scale=.48
s.render.resolution_x=1080;s.render.resolution_y=880;s.cycles.samples=12
s.render.filepath='//Portrait.png'
for screen in bpy.data.screens:
 for area in screen.areas:
  if area.type=='VIEW_3D':
   sp=area.spaces.active;sp.shading.color_type='TEXTURE';sp.region_3d.view_distance=2.8;sp.region_3d.view_location=(0,0,1);sp.region_3d.view_rotation=cam.rotation_euler.to_quaternion()
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath('Elmin_Tee.blend'))
bpy.ops.render.render(write_still=True)
cam.location=(-2,-7,1.55);aim(cam,(0,0,.94));cam.data.ortho_scale=2.07
s.render.resolution_x=800;s.render.resolution_y=1200;s.render.filepath='//Full.png'
bpy.ops.render.render(write_still=True)

