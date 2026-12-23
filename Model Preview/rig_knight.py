
"""Build the editable Gothic Knight rig and the Unity skin from the generated .blend."""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector


project = Path(sys.argv[sys.argv.index("--")+1])
source = project / "Model Preview" / "Gothic Knight.blend"
destination = project / "Model Preview" / "Gothic Knight Rigged.blend"
unity = project / "Unity" / "Assets" / "KnightVsArcher" / "Resources" / "Characters"

bpy.ops.wm.open_mainfile(filepath=str(source))
scene = bpy.context.scene
model = bpy.data.collections["Knight_Collection"]
body, cape, sword, shield = (bpy.data.objects[n] for n in (
    "Knight_Body", "Knight_Cape", "Knight_Sword", "Knight_Shield"))
for obj in (body, cape, sword, shield):
    transform = obj.matrix_world.copy()
    obj.parent = None
    obj.matrix_world = transform

armature = bpy.data.armatures.new("Gothic Knight Armature")
rig = bpy.data.objects.new("Gothic_Knight_Rig", armature)
model.objects.link(rig)
rig.show_in_front = True
armature.display_type = "OCTAHEDRAL"
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
segments = {}

def bone(name, head, tail, parent=None, deform=True):
    b = armature.edit_bones.new(name)
    b.head = head
    b.tail = tail
    if parent:
        b.parent = armature.edit_bones[parent]
    b.use_deform = deform
    if deform:
        segments[name] = (Vector(head), Vector(tail))
    return b

bone("Root", (0,0,.015), (0,0,.23), deform=False)
bone("Pelvis", (0,.014,.90), (0,0,1.045), "Root")
bone("Spine", (0,0,1.045), (0,0,1.205), "Pelvis")
bone("Chest", (0,0,1.205), (0,0,1.425), "Spine")
bone("Neck", (0,0,1.425), (0,0,1.555), "Chest")
bone("Head", (0,0,1.555), (0,0,1.831), "Neck")
bone("Plume", (0,.030,1.808), (0,.041,1.95), "Head")
for i in range(4):
    z = 1.40 - .233*i
    bone(f"Cape_{i+1:02}", (0,.105+.037*i,z), (0,.142+.037*i,z-.233),
         f"Cape_{i:02}" if i else "Chest")

frames = {}
for sign,side in ((-1,"L"), (1,"R")):
    def n(label):
        return f"{label}_{side}"
    sh = Vector((sign*.215,.010,1.410))
    el = Vector((sign*.340,.024,1.135))
    wr = Vector((sign*.435,-.036,.895))
    tangent = (wr-el).normalized()
    outward = Vector((0,-1,0)).cross(tangent).normalized()*sign
    fwd = tangent.cross(outward*sign).normalized()
    if fwd.y > 0:
        fwd = -fwd
    frames[sign] = wr, outward, fwd, tangent
    palm = wr + tangent*.093 - outward*.009
    hip = Vector((sign*.098,.005,.915))
    knee = Vector((sign*.112,-.014,.505))
    ankle = Vector((sign*.125,.016,.105))
    toes = Vector((sign*.147,-.146,.056))
    bone(n("Clavicle"), (sign*.053,0,1.437), sh, "Chest")
    bone(n("UpperArm"), sh, el, n("Clavicle"))
    bone(n("Forearm"), el, wr, n("UpperArm"))
    bone(n("Hand"), wr, palm, n("Forearm"))
    bone(n("UpperArmTwist"), sh.lerp(el,.52), sh.lerp(el,.87), n("UpperArm"))
    bone(n("ForearmTwist"), el.lerp(wr,.55), el.lerp(wr,.91), n("Forearm"))
    for j, finger in enumerate(("Thumb","Index","Middle","Ring","Little")):
        start = palm + fwd*((j-2)*.016) + (.016*outward if j==0 else Vector((0,0,0)))
        end = start + tangent*(.033 if j==0 else .045) - outward*.012
        bone(n(finger+"01"), start, start.lerp(end,.60), n("Hand"))
        bone(n(finger+"02"), start.lerp(end,.60), end, n(finger+"01"))
    bone(n("Thigh"), hip, knee, "Pelvis")
    bone(n("Shin"), knee, ankle, n("Thigh"))
    bone(n("Foot"), ankle, toes, n("Shin"))
    bone(n("Toe"), toes, toes+Vector((sign*.009,-.070,-.002)), n("Foot"))
    bone(n("Hand_IK"), wr, wr+Vector((0,0,.13)), "Root",False)
    bone(n("Elbow_Pole"), el+Vector((sign*.37,.13,0)), el+Vector((sign*.37,.13,.12)), "Root",False)
    bone(n("Foot_IK"), ankle, ankle+Vector((0,0,.13)), "Root",False)
    bone(n("Knee_Pole"), knee+Vector((0,-.45,0)), knee+Vector((0,-.45,.10)), "Root",False)
bone("Sword_Socket", sword.location, sword.location+Vector((0,0,.12)), "Hand_L",False)
bone("Shield_Socket", shield.location, shield.location+Vector((0,0,.12)), "Hand_R",False)
bpy.ops.object.mode_set(mode="OBJECT")

fk = armature.collections.new("Skeleton • FK and skin")
ikc = armature.collections.new("Controls • optional IK")
extras = armature.collections.new("Cloth and equipment")
for b in armature.bones:
    group = ikc if ("_IK_" in b.name or "_Pole_" in b.name) else extras if ("Socket" in b.name or "Cape" in b.name or b.name=="Plume") else fk
    group.assign(b)
    b.color.palette = "THEME04" if group==ikc else "THEME03" if group==extras else "THEME01"
for pb in rig.pose.bones:
    pb.rotation_mode="XYZ"
for side in ("L","R"):
    for kind, limb, target, pole in (
        ("Leg","Shin","Foot_IK","Knee_Pole"),("Arm","Forearm","Hand_IK","Elbow_Pole")):
        key = f"{kind} IK {side}"
        rig[key] = 0.0
        rig.id_properties_ui(key).update(min=0,max=1,description="Blend this limb from FK to its IK controls")
        con=rig.pose.bones[f"{limb}_{side}"].constraints.new("IK")
        con.name=key;con.target=rig;con.subtarget=f"{target}_{side}"
        con.pole_target=rig;con.pole_subtarget=f"{pole}_{side}";con.chain_count=2
        con.pole_angle=(math.pi/2 if side=="L" else -math.pi/2) if kind=="Arm" else -math.pi/2
        curve=con.driver_add("influence")
        var=curve.driver.variables.new()
        var.name="ik"
        var.targets[0].id=rig;var.targets[0].data_path=f'["{key}"]'
        curve.driver.expression="ik"
ikc.is_visible=False

def smooth(lo,hi,value):
    a=max(0.0,min(1.0,(value-lo)/(hi-lo)))
    return a*a*(3-2*a)

def pair(a,b,t):
    return {a:1-t,b:t}

def clusters(obj):
    parent=list(range(len(obj.data.vertices)))
    def find(a):
        while parent[a]!=a:
            parent[a]=parent[parent[a]]
            a=parent[a]
        return a
    for e in obj.data.edges:
        a,b=map(find,e.vertices)
        if a!=b:
            parent[b]=a
    output={}
    for v in obj.data.vertices:
        output.setdefault(find(v.index),[]).append(v)
    return list(output.values())

def skinned(obj, selector):
    obj.parent=rig
    names={}
    transform=obj.matrix_world.copy()
    for chunk in clusters(obj):
        center=sum((transform @ v.co for v in chunk),Vector())/len(chunk)
        for v in chunk:
            weights=selector(transform @ v.co,center)
            for name,value in weights.items():
                if value<.0001:
                    continue
                if name not in names:
                    names[name]=obj.vertex_groups.new(name=name)
                names[name].add([v.index],value,"REPLACE")
    mod=obj.modifiers.new("Gothic skeleton","ARMATURE")
    mod.object=rig;mod.use_deform_preserve_volume=True
    if any(not v.groups for v in obj.data.vertices):
        raise RuntimeError(f"Unweighted vertices in {obj.name}")

def body_weights(p,c):
    x,y,z=p
    side = "L" if x < 0 else "R"
    cx,cy,cz=c
    if z>1.545 or cz>1.535:
        return {"Head":1} if cz<1.855 else pair("Head","Plume",smooth(1.81,1.93,z))
    if abs(cx)>.247 or (abs(x)>.288 and .78<z<1.51):
        if cz < .875 and abs(cx)>.350:
            wr,_,fwd,axis=frames[-1 if x<0 else 1]
            hand=(p-wr).dot(axis)
            if hand>.105 and abs(cz-.828)>.009:
                u=(p-wr-axis*hand).dot(fwd)
                finger=("Index","Middle","Ring","Little")[max(0,min(3,round(u/.016+1.5)))]
                return pair("Hand_"+side,finger+"02_"+side,smooth(.104,.153,hand)*.62)
            return {"Hand_"+side:1}
        if z<.907:
            return pair("Forearm_"+side,"Hand_"+side,1-smooth(.856,.907,z))
        return pair("UpperArm_"+side,"Forearm_"+side,1-smooth(1.076,1.205,z))
    if z<.875 and cz<.894:
        if z<.15:
            return pair("Foot_"+side,"Toe_"+side,1-smooth(-.154,-.101,y))
        if z<.40:
            return {"Shin_"+side:1}
        return pair("Shin_"+side,"Thigh_"+side,smooth(.442,.570,z))
    if z<1.11:
        return pair("Pelvis","Spine",smooth(.984,1.115,z))
    if z>1.41:
        return pair("Chest","Neck",smooth(1.432,1.557,z))
    return pair("Spine","Chest",smooth(1.12,1.252,z))

def cape_weights(p,c):
    stage=max(0.0,min(2.999,(1.40-p.z)/.233))
    idx=int(stage)
    return pair(f"Cape_{idx+1:02}",f"Cape_{idx+2:02}",stage-idx)

def chest_badge(obj):
    """Emboss a small version of the shield arms onto the curved breastplate."""
    import bmesh
    mesh = bmesh.new()
    mesh.from_mesh(obj.data)
    gold, red, edge = (obj.data.materials.find("Mat_"+name)
                       for name in ("BrassGold","FabricCrimson","LeatherDark"))
    if min(gold,red,edge)<0:
        raise RuntimeError("Missing Gothic heraldry material")

    # Coordinates in mm relative to the sternum. Use the unmodified plate
    # for every layer so each relief height is measured from the same surface.
    def point(x,z,height):
        hit, surface, _, _ = obj.ray_cast((x*.001,-.45,1.321+z*.001),(0,1,0))
        if not hit:
            raise RuntimeError("Badge extends past the breastplate")
        surface.y -= height*.001
        return mesh.verts.new(surface)

    def face(vertices,material):
        f = mesh.faces.new(vertices)
        f.material_index = material

    def join(a,b,material):
        for i in range(len(a)):
            face((a[i-1],a[i],b[i],b[i-1]),material)

    # A pointed heater shield with a shallow arched crown and a rolled rim.
    side = [(0,60),(-14,58),(-29,53),(-48,49),(-47,31),(-46,13),
            (-44,-4),(-40,-18),(-32,-32),(-22,-44),(-11,-54),(0,-62)]
    outline = side+[(-x,z) for x,z in side[-2:0:-1]]
    previous = None
    for scale,height,material in [(1,-1,edge),(1,2,edge),(.97,3.4,gold),(.935,4.1,gold),
                                  (.905,4,gold),(.88,2.6,gold),(.85,2.45,edge),
                                  (.68,2.6,red),(.50,2.7,red),(.33,2.8,red),(.16,2.85,red)]:
        ring = [point(x*scale,z*scale,height) for x,z in outline]
        if previous:
            join(previous,ring,material)
        previous = ring
    centre = point(0,0,2.9)
    for i in range(len(ring)):
        face((ring[i-1],ring[i],centre),red)

    # Four flared arms with a central ridge to catch light as the torso turns.
    for dx,dz,length in [(0,1,33),(-1,0,32),(0,-1,42),(1,0,32)]:
        previous = None
        for distance,width,rise in [(3,6,6.6),(12,6.4,6.6),(.68*length,8,6.5),
                                     (length-2,11,6.2),(length,11.5,4.3)]:
            row = [point(dx*distance-dz*w,9+dz*distance+dx*w,h)
                   for w,h in [(-width,1.7),(-width,min(4.2,rise)),(0,rise),
                               (width,min(4.2,rise)),(width,1.7)]]
            if previous:
                for i in range(4):
                    face((previous[i],row[i],row[i+1],previous[i+1]),gold)
            previous = row
        face(tuple(reversed(row)),gold)

    # A boss at the crossing and a pair of small studs in the upper corners.
    for x,z,radius,base in [(0,9,8,5.3),(-33,36,2.4,2.2),(33,36,2.4,2.2)]:
        previous = None
        for scale,height in [(1,0),(.91,.28),(.64,.48),(.32,.60)]:
            ring = [point(x+radius*scale*math.cos(i*math.pi/6),
                          z+radius*scale*math.sin(i*math.pi/6),base+radius*height)
                    for i in range(12)]
            if previous:
                join(previous,ring,gold)
            previous = ring
        face(ring,gold)
    mesh.to_mesh(obj.data)
    mesh.free()
    obj.data.update()

def regalia(obj,cloth):
    import bmesh
    from mathutils import Matrix
    mesh=bmesh.new();mesh.from_mesh(obj.data)
    gold=obj.data.materials.find("Mat_BrassGold")
    steel=obj.data.materials.find("Mat_PlateSteel")
    def surface(x,z,sign,offset):
        ok,p,_,_=obj.ray_cast((x,sign*.52,z),(0,-sign,0))
        if not ok:raise ValueError((obj.name,x,z))
        p.y+=sign*offset
        return p
    def strip(rows,sign,m):
        prev=None
        for row in rows:
            verts=[mesh.verts.new(surface(x,z,sign,h)) for x,z,h in row]
            if prev:
                for i in range(len(verts)-1):
                    f=mesh.faces.new((prev[i],prev[i+1],verts[i+1],verts[i]))
                    f.normal_update()
                    if f.normal.y*sign<0:f.normal_flip()
                    f.material_index=m
            prev=verts
    def stud(x,z,sign,r):
        p=surface(x,z,sign,.001)
        geo=bmesh.ops.create_uvsphere(mesh,u_segments=10,v_segments=6,radius=r,matrix=Matrix.Translation(p))
        for v in geo['verts']:
            for f in v.link_faces:f.material_index=gold
    if cloth:
        # Braid follows the actual folds and shares their four cape joints.
        for s in (-1,1):
            for inset,width in [(.017,.009),(.034,.003)]:
                strip([[(s*(.166+.164*(1.44-z)-inset+dx),z,.004) for dx in (-width/2,width/2)]
                       for z in [.38+i*.01 for i in range(96)]],1,gold)
        for dx,dz,length in [(0,1,.136),(1,0,.126),(-1,0,.126),(0,-1,.215)]:
            rows=[]
            for j in range(30):
                t=j/29;w=.018+.029*t**3
                rows.append([(dx*t*length-dz*w*i/8,1.078+dz*t*length+dx*w*i/8,.005) for i in range(-8,9)])
            strip(rows,1,gold)
        for sx in (-1,1):
            for sz in (-1,1):
                strip([[(sx*(.062+d*.016),1.078+sz*(.062+k*.021),.004) for d in (-1+abs(k),1-abs(k))]
                       for k in (-.99,-.5,0,.5,.99)],1,gold)
    else:
        for s in (-1,1):
            # Fan flutes rise from the waist on either side of the existing badge.
            for j in range(3):
                rows=[]
                for i in range(34):
                    t=i/33;z=1.174+t*(.19+.018*j)
                    x=.024+.018*j+(.052+.012*j)*t*t
                    rows.append([(s*(x+d*.006),z,.001+.004*(1-abs(d))*math.sin(math.pi*t)) for d in (-1,0,1)])
                strip(rows,-1,steel if j<2 else gold)
                stud(s*x,z,-1,.005)
            for z in (1.584,1.596):
                strip([[(s*.080*i/26,z+.014*(i/26)**2+k,.0025) for k in (0,.004)] for i in range(27)],1,gold)
            for i in range(3):
                stud(s*(.017+.026*i),1.612+.003*i,1,.005)
            strip([[(s*(.024+.057*i/23+d),1.782-.067*i/23,.0025) for d in (-.002,.002)] for i in range(24)],1,gold)
        # Riveted plates and gilded bands (1.9.8): band above the belt, gorget ring,
        # stud columns on the breastplate flank, pauldron and tassets, and tasset edging.
        for s in (-1,1):
            strip([[(s*i*.148/24,1.146+k,.0025) for k in (0,.007,.014)] for i in range(25)],-1,gold)
            strip([[(s*i*.062/14,1.516+.020*(i/14)**1.6+k,.0025) for k in (0,.005)] for i in range(15)],-1,gold)
            for z in (1.43,1.37,1.31,1.25,1.19): stud(s*.132,z,-1,.0055)
            for z in (1.42,1.36,1.30): stud(s*.262,z,-1,.006)
            for z in (1.01,.95,.89): stud(s*.126,z,-1,.005)
            stud(s*.118,.50,-1,.006)
            strip([[(s*(.138+.004*math.sin(math.pi*i/18)),.882+.128*i/18+k,.002) for k in (0,.005)] for i in range(19)],-1,gold)
    mesh.to_mesh(obj.data);mesh.free();obj.data.update()

regalia(body,False)
regalia(cape,True)
chest_badge(body)
skinned(body,body_weights)
skinned(cape,cape_weights)

for obj, attachment in ((sword,"Sword_Socket"),(shield,"Shield_Socket")):
    transform=obj.matrix_world.copy()
    obj.parent=rig
    obj.parent_type="BONE"
    obj.parent_bone=attachment
    bpy.context.view_layer.update()
    obj.matrix_world=transform

# Author editable FK motion studies. Combat transitions in Unity are evaluated
# from live ground contact and target positions, so the game can react mid-step.
fps=30
scene.render.fps=fps
def pose(name, xyz, frame):
    p=rig.pose.bones.get(name)
    p.rotation_euler=[math.radians(x) for x in xyz]
    p.keyframe_insert("rotation_euler",frame=frame,group=name)

def root_up(height,frame):
    p=rig.pose.bones["Root"]
    p.location=Vector((0,height,0))
    p.keyframe_insert("location",frame=frame,group="Root")

def action(name,length,samples,make):
    rig.animation_data_create()
    rig.animation_data.action=None
    for pb in rig.pose.bones:
        pb.rotation_euler=(0,0,0);pb.location=(0,0,0)
    a=bpy.data.actions.new(name)
    a.use_fake_user=True
    rig.animation_data.action=a
    for i in range(samples+1):
        t=i/samples
        make(t,1+round(t*length),pose,root_up)
    rig.animation_data.action=None

def locomotion(run=False):
    def make(t,f,k,h):
        phase=t*math.tau
        a=math.sin(phase)
        b=math.cos(phase)
        h((.036 if run else .012)*(-math.cos(2*phase)),f)
        k("Spine",(5 if run else 1,0,b*(5 if run else 2.5)),f)
        k("Chest",(7 if run else 2,0,-b*(7 if run else 4)),f)
        for s,slot in ((-1,"L"),(1,"R")):
            k("Thigh_"+slot,(s*a*(35 if run else 20),0,s*2),f)
            k("Shin_"+slot,(-max(0,-s*b)*(62 if run else 36),0,0),f)
            k("Foot_"+slot,(max(0,s*b)*19-max(0,-s*b)*13,0,0),f)
            k("UpperArm_"+slot,(-s*a*(26 if run else 12),0,-s*10),f)
            k("Forearm_"+slot,(-38 if run else -16,-s*7,0),f)
        for j in range(4):
            k(f"Cape_{j+1:02}",((9 if run else 2) + math.sin(phase*2-j*.62)*4,0,b*3),f)
    return make

def idle(t,f,k,h):
    s=math.sin(t*math.tau)
    h(.006*s,f);k("Chest",(1.5*s,0,1.3*s),f);k("Head",(-1.2*s,0,-2*s),f)
    for j in range(4):
        k(f"Cape_{j+1:02}",(math.sin(t*math.tau-j*.40)*2.2,0,s*1.4),f)

def jump(t,f,k,h):
    lift=max(0,math.sin(math.pi*t))
    h(.40*lift-.080*math.exp(-((t-.94)/.091)**2),f)
    k("Chest",(11*lift,0,-6*lift),f)
    k("Thigh_L",(30*lift,0,-4),f);k("Shin_L",(-65*lift,0,0),f)
    k("Thigh_R",(-15*lift,0,4),f);k("Shin_R",(-39*lift,0,0),f)
    k("UpperArm_L",(-18*lift,0,-9),f);k("UpperArm_R",(23*lift,0,6),f)

def strike(t,f,k,h):
    wind=math.sin(math.pi*t)
    turn=(2*smooth(.10,.72,t)-1)*wind
    k("Chest",(5*wind,0,27*turn),f);k("Spine",(0,0,17*turn),f)
    k("UpperArm_L",(15*wind,39*turn,-69*wind),f)
    k("Forearm_L",(-55*wind,-31*turn,9*turn),f)
    k("Hand_L",(-14*wind,0,26*turn),f);h(-.047*wind,f)

def guard(t,f,k,h):
    a=math.sin(math.pi*t)**.65
    h(-.060*a,f);k("Chest",(9*a,0,15*a),f)
    k("UpperArm_R",(39*a,-15*a,33*a),f);k("Forearm_R",(-68*a,11*a,0),f)
    k("Thigh_L",(8*a,0,-4*a),f);k("Shin_L",(-15*a,0,0),f)

action("01 · Idle, guarded breathing",78,13,idle)
action("02 · Walk, alternating steps",34,17,locomotion())
action("03 · Run, full stride",25,13,locomotion(True))
action("04 · Jump and absorb landing",30,15,jump)
action("05 · Longsword, diagonal cut",30,15,strike)
action("06 · Shield, raise and return",30,15,guard)
for pb in rig.pose.bones:
    pb.location=(0,0,0);pb.rotation_euler=(0,0,0)
rig.animation_data.action=None
scene.frame_set(1)
scene.frame_end=79
armature.show_names=False
idle_clip=bpy.data.actions["01 · Idle, guarded breathing"]
rig.animation_data.action=idle_clip
if idle_clip.slots:
    rig.animation_data.action_slot=idle_clip.slots[0]
bpy.context.view_layer.update()
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(destination))
rig.animation_data.action=None
for pb in rig.pose.bones:
    pb.location=(0,0,0)
    pb.rotation_euler=(0,0,0)
bpy.context.view_layer.update()

unity.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action="DESELECT")
for obj in (rig,body,cape):
    obj.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(unity/"Gothic_Knight.fbx"),use_selection=True,
    object_types={"ARMATURE","MESH"},axis_forward="-Z",axis_up="Y",
    bake_anim=False,add_leaf_bones=False,mesh_smooth_type="FACE",
    use_armature_deform_only=False,path_mode="AUTO")

if "--body-only" in sys.argv:sys.exit(0)

# Standalone equipment with runtime-friendly local axes and game-sized face.
def weapon_copy(obj,name):
    result=bpy.data.objects.new(name,obj.data.copy())
    model.objects.link(result)
    return result

wr,outer,front,axis=frames[-1]
sw_axis=(front*.85+axis*.52).normalized()
sw_up=sw_axis.cross(outer).normalized()
sw_right=sw_up.cross(sw_axis).normalized()
sword_runtime=weapon_copy(sword,"Gothic_LongSword")
# Use exact grip-to-tip direction. The mesh's local -Y maps to Unity's +Z.
for original,v in zip(sword.data.vertices,sword_runtime.data.vertices):
    v.co=(original.co.dot(sw_right),-original.co.dot(sw_axis)/.945,original.co.dot(sw_up))
wr,outer,front,axis=frames[1]
normal=(outer*.90+front*.43).normalized()
up=(Vector((0,0,1))-normal*normal.z).normalized()
right=up.cross(normal).normalized()
shield_runtime=weapon_copy(shield,"Gothic_HeaterShield")
for original,v in zip(shield.data.vertices,shield_runtime.data.vertices):
    v.co=(original.co.dot(right)*1.60,-original.co.dot(normal)*1.17,original.co.dot(up)*1.61+.045)
bpy.ops.object.select_all(action="DESELECT")
for obj in (sword_runtime,shield_runtime):
    obj.select_set(True)
bpy.context.view_layer.objects.active=sword_runtime
bpy.ops.export_scene.fbx(filepath=str(unity/"Gothic_Equipment.fbx"),use_selection=True,
    object_types={"MESH"},axis_forward="-Z",axis_up="Y",bake_anim=False,mesh_smooth_type="FACE")
print(f"KVA exported {len(armature.bones)} bones, {len(bpy.data.actions)} named clips, and two skinned meshes.")
