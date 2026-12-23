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
# Rasterize front fabric UVs to obtain the lion emblem from the supplied tabard.
mesh=obj.data
mesh.calc_loop_triangles()
coords=np.array([tuple(v.co) for v in mesh.vertices])
uv=np.array([tuple(p.uv) for p in mesh.uv_layers.active.data])
im=list(bpy.data.images)[0]
tex=np.empty(4096*4096*4,dtype=np.float32);im.pixels.foreach_get(tex);tex=tex.reshape(4096,4096,4)
size=512
buf=np.zeros((size,size,4),np.float32);depth=np.ones((size,size))
for tri in mesh.loop_triangles:
 p=coords[list(tri.vertices)]
 if p[:,2].max()<1.10 or p[:,2].min()>1.53 or p[:,1].min()>0:continue
 a,b,c=p[:,[0,2]]*[size/.43,size/.43]+[size*.5,-1.1*size/.43]
 bounds=np.array([a,b,c]);i,j=np.maximum(0,np.floor(bounds.min(0)).astype(int));k,l=np.minimum(size,np.ceil(bounds.max(0)).astype(int))
 if k<=i or l<=j:continue
 e=b-a;f=c-a;det=e[0]*f[1]-e[1]*f[0]
 if abs(det)<.001:continue
 y,x=np.mgrid[j:l,i:k];u=((x-a[0])*f[1]-(y-a[1])*f[0])/det;v=((y-a[1])*e[0]-(x-a[0])*e[1])/det
 weights=np.stack([1-u-v,u,v],-1);z=weights@p[:,1];inside=(weights.min(2)>=-.00001)&(z<depth[y,x])
 xy=(weights[inside]@uv[list(tri.loops)]*4096).astype(int)%4096
 depth[y[inside],x[inside]]=z[inside];buf[y[inside],x[inside]]=tex[xy[:,1],xy[:,0]]
def save(name,data):
 h,w=data.shape[:2]
 img=bpy.data.images.new(name,w,h,alpha=False)
 img.pixels.foreach_set(np.clip(data.astype('f'),0,1).ravel());img.filepath_raw=os.path.abspath(name+'.png');img.file_format='PNG';img.save()
# Painted linen over timber. Preserve the tabard's worn lion silhouette.
rng=np.random.default_rng(1738)
H,W=1536,1024
Y,X=np.mgrid[0:H,0:W];u=X/W;v=Y/H
def cloud(rows,cols):
 a=rng.normal(size=(rows,cols))
 b=np.array([np.interp(np.linspace(0,cols-1,W),np.arange(cols),row) for row in a])
 return np.array([np.interp(np.linspace(0,rows-1,H),np.arange(rows),col) for col in b.T]).T
X1=(250+(u-.5)*290).astype(int);Y1=(255+(v-.545)*415).astype(int)
r,g,b=buf[Y1,X1,:3].transpose(2,0,1)
lion=np.clip((r-g-.059)*15,0,1)*(X1>156)*(X1<340)*(Y1>113)*(Y1<390)
stain=cloud(10,8);grain=cloud(58,350);wear=cloud(126,110)
noise=rng.normal(0,1,u.shape)
grain=.046*stain+.022*grain+.025*wear+.026*noise+.011*np.sin(u*1850)+.009*np.cos(v*2490)
chip=(wear+.64*noise+.41*stain)>2.1
lion*=1-.82*chip
color=np.array([.776,.698,.568])+(np.array([.444,.103,.094])-np.array([.776,.698,.568]))*lion[:,:,None]
color+=grain[:,:,None]
for i in range(115):
 x,y=rng.integers(0,W),rng.integers(0,H);length=rng.integers(8,195);slope=rng.uniform(-1,1)
 k=np.arange(length);xi=(x+slope*k).astype(int);yi=y+k
 keep=(xi>=0)&(xi<W)&(yi<H)
 color[yi[keep],xi[keep]]-=rng.uniform(.02,.19)*(np.sin(k[keep]/length*np.pi)[:,None])
save(str(out/'LionHeraldry'),np.dstack([color,np.ones_like(u)]))

