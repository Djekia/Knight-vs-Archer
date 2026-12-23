
"""Rig the refined mercenary, author editable actions, and export Unity FBXs."""
import math
import runpy
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

project = Path(sys.argv[sys.argv.index("--") + 1])
folder = project / "Model Preview"
unity = project / "Unity" / "Assets" / "KnightVsArcher" / "Resources" / "Characters"
generator = runpy.run_path(str(folder / "mercenary_refined.py"))
frame_for = generator["limb_frame_sym"]
sculpt_gauntlet = generator["sculpt_gauntlet"]

bpy.ops.wm.open_mainfile(filepath=str(folder / "Mercenary Refined.blend"))
scene = bpy.context.scene
model = bpy.data.collections["Mercenary_Collection"]
body = bpy.data.objects["Mercenary_Body"]
weapon = bpy.data.objects["Mercenary_Pollaxe"]
if "--refresh-armour" in sys.argv:
    # Refresh only the body mesh and retain the original scene and equipment.
    materials={m.name:m for m in bpy.data.materials}
    replacement,_=generator["build_mercenary_body"](materials,model)
    old=body.data
    body.data=replacement.data
    bpy.data.objects.remove(replacement,do_unlink=True)
    if not old.users:bpy.data.meshes.remove(old)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/"Mercenary Refined.blend"))
for obj in (body, weapon):
    transform = obj.matrix_world.copy()
    obj.parent = None
    obj.matrix_world = transform

armature = bpy.data.armatures.new("Mercenary skeleton")
rig = bpy.data.objects.new("Mercenary_Rig", armature)
rig.show_in_front = True
model.objects.link(rig)
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")

def bone(name, head, tail, parent=None, deform=True):
    b = armature.edit_bones.new(name)
    b.head = head
    b.tail = tail
    if parent:
        b.parent = armature.edit_bones[parent]
    b.use_deform = deform
    return b

class NullBuilder:
    def __getattr__(self, name):
        return lambda *args, **kwargs: None

def finger_centers(sign, wrist, fore, outward, across):
    captured = []
    scope = sculpt_gauntlet.__globals__
    original = scope["finger_tube"]
    def record(builder, centers, *unused, **ignored):
        captured.append([v.copy() for v in centers])
    scope["finger_tube"] = record
    try:
        sculpt_gauntlet(NullBuilder(), sign, wrist, fore, outward, across)
    finally:
        scope["finger_tube"] = original
    if len(captured) != 5:
        raise RuntimeError("The gauntlet no longer has five distinct fingers.")
    return captured

bone("Root", (0,0,.01), (0,0,.30), deform=False)
bone("Pelvis", (0,.01,.910), (0,0,1.035), "Root")
bone("Spine", (0,0,1.035), (0,0,1.203), "Pelvis")
bone("Chest", (0,0,1.203), (0,0,1.421), "Spine")
bone("Neck", (0,0,1.421), (0,0,1.557), "Chest")
bone("Head", (0,0,1.557), (0,0,1.834), "Neck")
bone("Plume", (.106,0,1.724), (.140,.074,1.954), "Head")
hands = {}
fingers = {}
for sign, side in ((-1,"R"),(1,"L")):
    suffix = "_"+side
    shoulder = Vector((sign*.218,.010,1.410))
    elbow = Vector((sign*.345,.024,1.135))
    wrist = Vector((sign*.440,-.036,.895))
    outward, front, fore = frame_for(elbow,wrist,sign)
    hands[side] = wrist, outward, front, fore
    palm = wrist+fore*.093-outward*.017
    hip = Vector((sign*.102,.005,.915))
    knee = Vector((sign*.118,-.014,.505))
    ankle = Vector((sign*.132,.016,.105))
    toes = Vector((sign*.152,-.141,.041))
    bone("Clavicle"+suffix,(sign*.052,0,1.437),shoulder,"Chest")
    bone("UpperArm"+suffix,shoulder,elbow,"Clavicle"+suffix)
    bone("Forearm"+suffix,elbow,wrist,"UpperArm"+suffix)
    bone("Hand"+suffix,wrist,palm,"Forearm"+suffix)
    bone("Thigh"+suffix,hip,knee,"Pelvis")
    bone("Shin"+suffix,knee,ankle,"Thigh"+suffix)
    bone("Foot"+suffix,ankle,toes,"Shin"+suffix)
    bone("Toe"+suffix,toes,toes+Vector((sign*.009,-.070,-.005)),"Foot"+suffix)
    bone("Hand_IK"+suffix,wrist,wrist+Vector((0,0,.13)),"Root",False)
    bone("Elbow_Pole"+suffix,elbow+Vector((sign*.37,.13,0)),elbow+Vector((sign*.37,.13,.11)),"Root",False)
    bone("Foot_IK"+suffix,ankle,ankle+Vector((0,0,.13)),"Root",False)
    bone("Knee_Pole"+suffix,knee+Vector((0,-.41,0)),knee+Vector((0,-.41,.12)),"Root",False)
    for points,name in zip(finger_centers(sign,wrist,fore,outward,front),("Index","Middle","Ring","Little","Thumb")):
        names = []
        for i,(a,b) in enumerate(((0,2),(2,4),(4,5))):
            n=f"{name}{i+1:02}{suffix}"
            bone(n,points[a],points[b],names[-1] if names else "Hand"+suffix)
            names.append(n)
        fingers[(side,name)]=(points,names)

wrist,outward,front,fore=hands["R"]
grip=wrist+fore*.078-outward*.022
butt=Vector((-.380,-.140,.040))
shaft=(grip-butt).normalized()
blade=(Vector((-.25,-.97,0))-shaft*Vector((-.25,-.97,0)).dot(shaft)).normalized()
staff_up=shaft.cross(blade).normalized()
bone("Pollaxe_Pivot",grip,grip+shaft*.43,"Root",False)
bone("Lead_Grip",grip+shaft*.34,grip+shaft*.44,"Pollaxe_Pivot",False)
bone("Weapon_Head",butt+shaft*1.64,butt+shaft*1.985,"Pollaxe_Pivot",False)
bone("Weapon_Butt",butt,butt-shaft*.13,"Pollaxe_Pivot",False)
bpy.ops.object.mode_set(mode="OBJECT")

deform_col = armature.collections.new("Deform skeleton")
control_col = armature.collections.new("Optional IK controls")
weapon_col = armature.collections.new("Pollaxe and sockets")
for b in armature.bones:
    group = control_col if "_IK_" in b.name or "_Pole_" in b.name else deform_col if b.use_deform else weapon_col
    group.assign(b)
    b.color.palette = "THEME04" if group==control_col else "THEME03" if group==weapon_col else "THEME01"
control_col.is_visible=False
weapon_col.is_visible=False

for pb in rig.pose.bones:
    pb.rotation_mode="QUATERNION"
for side in ("L","R"):
    for label,limb,target,pole in (("Leg","Shin","Foot_IK","Knee_Pole"),("Arm","Forearm","Hand_IK","Elbow_Pole")):
        prop=f"{label} IK {side}"
        rig[prop]=0.0
        rig.id_properties_ui(prop).update(min=0,max=1,description="Blend from keyed FK bones to the matching IK targets")
        constraint=rig.pose.bones[f"{limb}_{side}"].constraints.new("IK")
        constraint.name=prop
        constraint.target=rig
        constraint.subtarget=f"{target}_{side}"
        constraint.pole_target=rig
        constraint.pole_subtarget=f"{pole}_{side}"
        constraint.chain_count=2
        constraint.pole_angle=-math.pi/2 if label=="Leg" or side=="L" else math.pi/2
        driver=constraint.driver_add("influence").driver
        var=driver.variables.new()
        var.name="ik"
        var.targets[0].id=rig
        var.targets[0].data_path=f'["{prop}"]'
        driver.expression="ik"

def smooth(lo,hi,v):
    n=max(0.0,min(1.0,(v-lo)/(hi-lo)))
    return n*n*(3-2*n)

def pair(a,b,t):
    return {a:1-t,b:t}

def components(mesh):
    parent=list(range(len(mesh.vertices)))
    def find(i):
        while parent[i]!=i:
            parent[i]=parent[parent[i]]
            i=parent[i]
        return i
    for e in mesh.edges:
        a,b=map(find,e.vertices)
        if a!=b:
            parent[b]=a
    groups={}
    for v in mesh.vertices:
        groups.setdefault(find(v.index),[]).append(v)
    return groups.values()

def project(p,a,b):
    axis=b-a
    t=max(0,min(1,(p-a).dot(axis)/axis.length_squared))
    return (a+axis*t-p).length_squared,t

def closest_finger(p, side):
    result=None
    best=.030**2
    for (s,name),(points,names) in fingers.items():
        if s!=side:
            continue
        for i,(a,b) in enumerate(zip(points,points[1:])):
            d,t=project(p,a,b)
            if d<best:
                result=(name,i+t)
                best=d
    return result

def body_weights(p, c, choice):
    x,y,z=p
    sx,sy,sz=c
    side="R" if (sx if abs(sx)>.20 else x)<0 else "L"
    s="_"+side
    if sz>=1.825 and abs(sx)>.092:
        return pair("Head","Plume",smooth(1.737,1.863,z))
    if z>1.543 or sz>1.55:
        return {"Head":1}
    if (abs(sx)>.251 and sz>.752) or (abs(x)>.289 and .772<z<1.52 and abs(sx)>.16):
        if choice is not None:
            selected,_=choice
            points,names=fingers[(side,selected)]
            best_t=min((project(p,a,b)+(i,) for i,(a,b) in enumerate(zip(points,points[1:]))),key=lambda item:item[0])
            t=best_t[1]+best_t[2]
            return pair("Hand"+s,names[0],smooth(0,.89,t)) if t<1 else (
                pair(names[0],names[1],smooth(1.5,2.6,t)) if t<3.25 else pair(names[1],names[2],smooth(3.25,4.68,t)))
        if sz<.909 and abs(sx)>.35:
            return {"Hand"+s:1}
        if z<.924:
            return pair("Hand"+s,"Forearm"+s,smooth(.86,.928,z))
        return pair("UpperArm"+s,"Forearm"+s,1-smooth(1.075,1.20,z))
    if z<.865 and sz<.883:
        if z<.18:
            if y<-.116:
                return pair("Foot"+s,"Toe"+s,1-smooth(-.196,-.121,y))
            return pair("Foot"+s,"Shin"+s,smooth(.095,.175,z))
        return pair("Shin"+s,"Thigh"+s,smooth(.431,.584,z))
    if z<1.095:
        return pair("Pelvis","Spine",smooth(.976,1.105,z))
    if z>1.422:
        return pair("Chest","Neck",smooth(1.429,1.548,z))
    return pair("Spine","Chest",smooth(1.103,1.252,z))

matrix=body.matrix_world.copy()
body.parent=rig
groups={}
unassigned=0
for chunk in components(body.data):
    center=sum((matrix@v.co for v in chunk),Vector())/len(chunk)
    hand="R" if center.x<0 else "L"
    possible_finger=abs(center.x)>.36 and center.z<.896 and len(chunk)<=160
    choice=closest_finger(center,hand) if possible_finger else None
    for v in chunk:
        weights=body_weights(matrix@v.co,center,choice)
        weights={name:value for name,value in weights.items() if value>.00001}
        total=sum(weights.values())
        if not total:
            unassigned+=1
            continue
        for name,value in weights.items():
            if name not in groups:
                groups[name]=body.vertex_groups.new(name=name)
            groups[name].add([v.index],value/total,"REPLACE")
if unassigned:
    raise RuntimeError(f"{unassigned} unweighted vertices.")
skin=body.modifiers.new("Mercenary skin","ARMATURE")
skin.object=rig
skin.use_deform_preserve_volume=True
matrix=weapon.matrix_world.copy()
weapon.parent=rig
weapon.parent_type="BONE"
weapon.parent_bone="Pollaxe_Pivot"
bpy.context.view_layer.update()
weapon.matrix_world=matrix

def euler_bone(name,deg):
    from mathutils import Euler
    rig.pose.bones[name].rotation_quaternion=Euler(tuple(math.radians(v) for v in deg),"XYZ").to_quaternion()

def aim_bone(name,end):
    p=rig.pose.bones[name]
    vec=end-p.head
    if vec.length<.0001:
        return
    rotation=(p.tail-p.head).normalized().rotation_difference(vec.normalized())
    p.matrix=Matrix.Translation(p.head)@rotation.to_matrix().to_4x4()@p.matrix.to_3x3().to_4x4()
    bpy.context.view_layer.update()

lengths={}
for side in ("L","R"):
    up=armature.bones["UpperArm_"+side].length
    low=armature.bones["Forearm_"+side].length
    lengths[side]=(up,low)

rest_weapon=armature.bones["Pollaxe_Pivot"].matrix_local.copy()
rest_hand=armature.bones["Hand_R"].matrix_local.copy()
rest_left=armature.bones["Hand_L"].matrix_local.copy()

def solve_arm(side,goal,pole):
    extension,forearm=lengths[side]
    start=rig.pose.bones["UpperArm_"+side].head.copy()
    towards=goal-start
    direction=towards.normalized()
    distance=max(abs(extension-forearm)+.006,min(extension+forearm-.005,towards.length))
    perp=pole-direction*pole.dot(direction)
    if perp.length<.01:
        perp=Vector((0,0,-1))-direction*direction.dot(Vector((0,0,-1)))
    offset=(extension*extension-forearm*forearm+distance*distance)/(2*distance)
    elbow=start+direction*offset+perp.normalized()*math.sqrt(max(.000001,extension*extension-offset*offset))
    aim_bone("UpperArm_"+side,elbow)
    aim_bone("Forearm_"+side,start+direction*distance)

def shaft_pose(where, direction, support):
    direction=Vector(direction).normalized()
    rotation=shaft.rotation_difference(direction)
    rot=rotation.to_matrix().to_4x4()
    where=Vector(where)
    p=rig.pose.bones["Pollaxe_Pivot"]
    p.matrix=Matrix.Translation(where)@rot@rest_weapon.to_3x3().to_4x4()
    bpy.context.view_layer.update()
    near=where+rotation@(rest_hand.translation-grip)
    solve_arm("R",near,Vector((-.68,.22,-.50)))
    right=rig.pose.bones["Hand_R"]
    right.matrix=Matrix.Translation(right.head)@rot@rest_hand.to_3x3().to_4x4()
    if support:
        far=where+direction*.325+Vector((.034,.037,-.035))
        solve_arm("L",far,Vector((.69,.35,-.41)))
        left=rig.pose.bones["Hand_L"]
        turn=Vector((0,-1,0)).rotation_difference(direction)
        left.matrix=Matrix.Translation(left.head)@turn.to_matrix().to_4x4()@rest_left.to_3x3().to_4x4()
    bpy.context.view_layer.update()

fps=30
scene.render.fps=fps
angles=["Chest","Spine","Head","Plume"]
sticks=["Root","Pelvis","Thigh_L","Thigh_R","Shin_L","Shin_R","Foot_L","Foot_R",
        "UpperArm_L","UpperArm_R","Forearm_L","Forearm_R","Hand_L","Hand_R","Pollaxe_Pivot"]

def make_action(name, seconds, keys, pose):
    rig.animation_data_create()
    rig.animation_data.action=None
    action=bpy.data.actions.new(name)
    action.use_fake_user=True
    rig.animation_data.action=action
    for frame in range(keys+1):
        for p in rig.pose.bones:
            p.location=(0,0,0)
            p.rotation_quaternion=(1,0,0,0)
        t=frame/keys
        f=1+round(t*seconds*fps)
        pose(t)
        for n in angles+sticks:
            p=rig.pose.bones[n]
            p.keyframe_insert("rotation_quaternion",frame=f,group=n)
            if n in ("Root","Pollaxe_Pivot"):
                p.keyframe_insert("location",frame=f,group=n)
    rig.animation_data.action=None
    return action

def locomotion(kind):
    def animated(t):
        c=math.cos(t*math.tau)
        s=math.sin(t*math.tau)
        ground=kind in ("walk","run")
        speed=1.0 if kind=="run" else .57 if kind=="walk" else 0
        rig.pose.bones["Root"].location.y=(.023 if ground else .005)*(-math.cos(t*math.tau*2))
        euler_bone("Spine",(5*speed,0,c*4*speed))
        euler_bone("Chest",(6*speed+s*1.4,0,-c*7*speed))
        euler_bone("Head",(-6*speed,0,c*1.8))
        euler_bone("Plume",(s*(1.4+5*speed),c*3,0))
        for d,suffix in ((-1,"R"),(1,"L")):
            euler_bone("Thigh_"+suffix,(d*s*36*speed,0,2*d))
            euler_bone("Shin_"+suffix,(-max(0,-d*c)*63*speed,0,0))
            euler_bone("Foot_"+suffix,((max(0,d*c)*18-max(0,-d*c)*15)*speed,0,0))
        bpy.context.view_layer.update()
        shaft_pose((-.285,-.24-abs(s)*.027*speed,1.08+s*.018),
                   (-.49-.12*speed,-.28-.31*speed,.83-.37*speed),True)
    return animated

def jump(t):
    h=max(0,math.sin(t*math.pi))
    rig.pose.bones["Root"].location.y=.43*h-.077*math.exp(-((t-.92)/.068)**2)
    euler_bone("Chest",(9*h,0,7*h))
    for s,angles in (("L",(28,-62,22)),("R",(-12,-42,17))):
        for bone_name,angle in zip(("Thigh","Shin","Foot"),angles):
            euler_bone(bone_name+"_"+s,(angle*h,0,0))
    bpy.context.view_layer.update()
    shaft_pose((-.275,-.24,1.085+.09*h),(-.71,-.28,.72),True)

def combat(style):
    def move(t):
        envelope=math.sin(math.pi*t)**.75
        cross=2*smooth(.24,.72,t)-1
        euler_bone("Spine",(4*envelope,0,14*cross*envelope))
        euler_bone("Chest",(8*envelope,0,22*cross*envelope))
        euler_bone("Thigh_L",(9*envelope,0,0))
        euler_bone("Shin_L",(-15*envelope,0,0))
        euler_bone("Plume",(envelope*4,cross*9*envelope,0))
        idle=Vector((-.287,-.24,1.085))
        direction=Vector((-.49,-.28,.83))
        if style=="sweep":
            p=Vector((.12*cross,-.39,1.10))
            a=Vector((cross*1.38,-.76,.045))
        elif style=="chop":
            p=Vector((-.17,-.32,1.37-.23*cross))
            a=Vector((-.05,-.68,.95-.95*cross))
        elif style=="thrust":
            p=Vector((-.19,-.37-.14*smooth(.45,.71,t),1.28))
            a=Vector((.10,-1.0,.015))
        elif style=="butt":
            p=Vector((-.20,-.37,1.20))
            a=Vector((.12,.85,.36))
        else:
            p=Vector((-.26,-.34,1.21))
            a=Vector((.95,-.17,.45))
        bpy.context.view_layer.update()
        shaft_pose(idle.lerp(p,envelope),direction.slerp(a,envelope*.97),True)
    return move

idle=make_action("01 · Pollaxe idle and guard",2.6,16,locomotion("idle"))
make_action("02 · Walk, two-handed carry",1.12,16,locomotion("walk"))
make_action("03 · Run, braced carry",.83,14,locomotion("run"))
make_action("04 · Jump and landing",1.05,18,jump)
for index,name,style,duration in ((5,"Polearm sweep","sweep",.96),(6,"Overhead chop","chop",1.15),
                                  (7,"Short spike thrust","thrust",.83),(8,"Cross-shaft parry","guard",.67),
                                  (9,"Butt strike","butt",.79)):
    make_action(f"{index:02} · {name}",duration,16,combat(style))

for p in rig.pose.bones:
    p.location=(0,0,0)
    p.rotation_quaternion=(1,0,0,0)
rig.animation_data.action=idle
if idle.slots:
    rig.animation_data.action_slot=idle.slots[0]
scene.frame_start=1
scene.frame_end=79
scene.frame_set(1)
bpy.context.view_layer.update()
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(folder/"Mercenary Rigged.blend"))

rig.animation_data.action=None
for p in rig.pose.bones:
    p.location=(0,0,0)
    p.rotation_quaternion=(1,0,0,0)
bpy.context.view_layer.update()
unity.mkdir(exist_ok=True,parents=True)
bpy.ops.object.select_all(action="DESELECT")
for obj in (body,rig):
    obj.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(unity/"Mercenary.fbx"),use_selection=True,
    object_types={"ARMATURE","MESH"},axis_forward="-Z",axis_up="Y",bake_anim=False,
    add_leaf_bones=False,use_armature_deform_only=False,mesh_smooth_type="FACE")
copy=bpy.data.objects.new("Mercenary_Pollaxe",weapon.data.copy())
model.objects.link(copy)
for v in copy.data.vertices:
    p=v.co.copy()
    v.co=(p.dot(blade),-p.dot(shaft),p.dot(staff_up))
bpy.ops.object.select_all(action="DESELECT")
copy.select_set(True)
bpy.context.view_layer.objects.active=copy
bpy.ops.export_scene.fbx(filepath=str(unity/"Mercenary_Pollaxe.fbx"),use_selection=True,
    object_types={"MESH"},axis_forward="-Z",axis_up="Y",bake_anim=False,mesh_smooth_type="FACE")
print(f"KVA mercenary: {len(armature.bones)} bones, {len(groups)} weighted joints, {len(bpy.data.actions)} clips, no unweighted vertices.")
print(f"Pollaxe extent from grip: butt {(grip-butt).length:.3f} m, tip {1.985-(grip-butt).length:.3f} m.")
