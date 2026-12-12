"""Rig the generated v3 Archer (Archer_v3.blend) for Knight vs Archer's BipedSkin pose solver.

Run from the repository root:
  Blender --background --python "Model Preview/rig_archer.py" -- <blend-path> <repo-root>

Outputs (relative to repo root):
  Unity/Assets/KnightVsArcher/Resources/Characters/Archer_Rigged.fbx      (armature + skinned body)
  Unity/Assets/KnightVsArcher/Resources/Characters/Archer_Equipment.fbx  (bow only; quiver stays procedural in-game)
  Model Preview/Archer Generated/Archer_Rigged.blend                      (editable rigged scene)
  Model Preview/Archer Generated/archer_rig_pose_test.png                 (posed skinning check)

Bone names/hierarchy mirror rig_knight.py so BipedSkin.Pose can drive this rig with the
same gait/hand targets: Pelvis, Spine, Chest, Neck, Head, Plume, Clavicle/UpperArm/
Forearm/Hand _L/_R, Thigh/Shin/Foot _L/_R. _L is the character's anatomical left
(bow arm, +X in Blender space for this -Y-facing mesh).

Weights are computed per-vertex: distance-to-limb-segment falloff for arms/legs/clavicles,
smooth z-bands for pelvis/spine/chest/neck/head, nearest-segment fallback elsewhere.
Garments that overlap the torso (belt, straps, capelet, coat tails) therefore follow the
nearest plausible bone, which is how rig_knight.py's cluster selector behaves too.
"""

import bpy
import math
import os
import sys
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
BLEND = argv[0] if argv else os.path.join("Model Preview", "Archer Generated", "Archer_v3.blend")
REPO = argv[1] if len(argv) > 1 else os.getcwd()

bpy.ops.wm.open_mainfile(filepath=os.path.abspath(BLEND))

body = bpy.data.objects["Archer_Body"]
bow = bpy.data.objects["Archer_Bow"]

# --- armature ---
armature = bpy.data.objects.new("Archer_Rig", bpy.data.armatures.new("Archer_Rig"))
bpy.context.scene.collection.objects.link(armature)
bpy.context.view_layer.objects.active = armature
bpy.ops.object.mode_set(mode="EDIT")


def bone(name, head, tail, parent=None, deform=True):
    b = armature.data.edit_bones.new(name)
    b.head = head
    b.tail = tail
    if parent:
        b.parent = armature.data.edit_bones[parent]
    b.use_deform = deform
    return b


def V(x, y, z):
    return Vector((x, y, z))


# limb joints (match archer_generator_v3 arm/leg stations; _L = bow arm at +X)
sh_L, el_L, wr_L, tip_L = V(0.200, 0.010, 1.400), V(0.322, -0.005, 1.135), V(0.405, -0.080, 0.915), V(0.438, -0.108, 0.790)
sh_R, el_R, wr_R, tip_R = V(-0.200, 0.010, 1.400), V(-0.322, -0.025, 1.135), V(-0.412, -0.100, 0.905), V(-0.448, -0.128, 0.780)
hip_L, knee_L, ank_L, toe_L = V(0.095, 0.005, 0.905), V(0.110, -0.014, 0.500), V(0.122, 0.015, 0.102), V(0.138, -0.150, 0.030)
hip_R, knee_R, ank_R, toe_R = V(-0.095, 0.005, 0.905), V(-0.110, -0.014, 0.500), V(-0.122, 0.015, 0.102), V(-0.138, -0.150, 0.030)

bone("Root", (0, 0, 0.02), (0, 0, 0.20), deform=False)
bone("Pelvis", (0, 0.005, 0.95), (0, 0, 1.10), "Root")
bone("Spine", (0, 0, 1.10), (0, 0, 1.28), "Pelvis")
bone("Chest", (0, 0, 1.28), (0, 0, 1.48), "Spine")
bone("Neck", (0, 0, 1.48), (0, 0, 1.56), "Chest")
bone("Head", (0, 0, 1.56), (0, -0.01, 1.80), "Neck")
bone("Plume", (0, 0.06, 1.78), (0, 0.10, 1.87), "Head")

for side, sh, el, wr, tip in (("L", sh_L, el_L, wr_L, tip_L), ("R", sh_R, el_R, wr_R, tip_R)):
    bone(f"Clavicle_{side}", (sh.x * 0.22, 0, 1.44), sh, "Chest")
    bone(f"UpperArm_{side}", sh, el, f"Clavicle_{side}")
    bone(f"Forearm_{side}", el, wr, f"UpperArm_{side}")
    bone(f"Hand_{side}", wr, tip, f"Forearm_{side}")

for side, hip, knee, ank, toe in (("L", hip_L, knee_L, ank_L, toe_L), ("R", hip_R, knee_R, ank_R, toe_R)):
    bone(f"Thigh_{side}", hip, knee, "Pelvis")
    bone(f"Shin_{side}", knee, ank, f"Thigh_{side}")
    bone(f"Foot_{side}", ank, toe, f"Shin_{side}")

bpy.ops.object.mode_set(mode="OBJECT")
for pb in armature.pose.bones:
    pb.rotation_mode = "XYZ"

# --- weights ---
SEGMENTS = [
    ("Clavicle_L", V(0.044, 0, 1.44), sh_L, 0.10), ("Clavicle_R", V(-0.044, 0, 1.44), sh_R, 0.10),
    ("UpperArm_L", sh_L, el_L, 0.115), ("Forearm_L", el_L, wr_L, 0.105), ("Hand_L", wr_L, tip_L, 0.105),
    ("UpperArm_R", sh_R, el_R, 0.115), ("Forearm_R", el_R, wr_R, 0.105), ("Hand_R", wr_R, tip_R, 0.105),
    ("Thigh_L", hip_L, knee_L, 0.125), ("Shin_L", knee_L, ank_L, 0.115), ("Foot_L", ank_L, toe_L, 0.095),
    ("Thigh_R", hip_R, knee_R, 0.125), ("Shin_R", knee_R, ank_R, 0.115), ("Foot_R", ank_R, toe_R, 0.095),
]
# fallback-only segments (torso/head are handled by z-bands in weights(), not distance falloff)
FALLBACK_SEGMENTS = SEGMENTS + [
    ("Spine", V(0, 0, 1.02), V(0, 0, 1.28), 0.30),
    ("Head", V(0, 0, 1.54), V(0, -0.01, 1.80), 0.22),
    ("Pelvis", V(0, 0, 0.90), V(0, 0, 1.10), 0.30),
]


def smooth(lo, hi, x):
    a = max(0.0, min(1.0, (x - lo) / (hi - lo)))
    return a * a * (3 - 2 * a)


def seg_dist(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / ab.dot(ab)))
    return (p - (a + ab * t)).length


def weights(p):
    x, y, z = p.x, p.y, p.z
    w = {}
    d_limb = 1e9
    for name, a, b, radius in SEGMENTS:
        d = seg_dist(p, a, b)
        d_limb = min(d_limb, d)
        f = max(0.0, 1.0 - d / radius)
        if f > 0:
            w[name] = w.get(name, 0.0) + 2.0 * f * f
    # Torso bands must yield to limbs: gate them by limb-vs-torso-axis proximity.
    # (Ungated, the pelvis band at z<1.16 swamps every leg vertex.)
    d_torso = seg_dist(p, V(0, 0, 0.95), V(0, 0, 1.52))
    gate = smooth(-0.015, 0.045, d_limb - d_torso)  # 0 near limbs: no torso-band leakage into hands/feet
    head_prox = 1.0 - smooth(0.14, 0.22, math.hypot(x, y))
    bands = {
        "Pelvis": (1.0 - smooth(1.00, 1.16, z)) * 1.2,
        "Spine": smooth(0.98, 1.12, z) * (1.0 - smooth(1.24, 1.38, z)) * 1.2,
        "Chest": smooth(1.22, 1.38, z) * (1.0 - smooth(1.46, 1.58, z)) * 1.2,
        "Neck": smooth(1.44, 1.54, z) * (1.0 - smooth(1.54, 1.62, z)) * 1.2 * head_prox,
        "Head": smooth(1.52, 1.64, z) * 1.3 * head_prox,
    }
    for name, value in bands.items():
        value *= gate
        if value > 0:
            w[name] = w.get(name, 0.0) + value
    total = sum(w.values())
    if total < 0.05:  # hood tail, capelet rim, etc.: nearest segment wins outright
        nearest = min(FALLBACK_SEGMENTS, key=lambda s: seg_dist(p, s[1], s[2]))
        return {nearest[0]: 1.0}
    ranked = sorted(w.items(), key=lambda kv: -kv[1])[:4]
    kept = sum(v for _, v in ranked)
    return {k: v / kept for k, v in ranked if v / kept > 0.0001}


groups = {}
body.parent = armature
for v in body.data.vertices:
    for name, value in weights(v.co).items():
        if name not in groups:
            groups[name] = body.vertex_groups.new(name=name)
        groups[name].add([v.index], value, "REPLACE")

# top-bone census from the assigned groups
census = {}
for v in body.data.vertices:
    best, best_w = None, -1.0
    for g in v.groups:
        if g.weight > best_w:
            best, best_w = g.group, g.weight
    name = body.vertex_groups[best].name
    census[name] = census.get(name, 0) + 1
print("ARCHER RIG weight census:", dict(sorted(census.items(), key=lambda kv: -kv[1])))

mod = body.modifiers.new("Archer skeleton", "ARMATURE")
mod.object = armature
mod.use_deform_preserve_volume = True
if any(not v.groups for v in body.data.vertices):
    raise RuntimeError("Unweighted vertices in Archer_Body")

# --- posed skinning test render ---
def set_pose(name, xyz_deg):
    pb = armature.pose.bones[name]
    pb.rotation_euler = tuple(math.radians(a) for a in xyz_deg)


set_pose("UpperArm_L", (-75, 0, 18))     # bow arm raised forward-ish
set_pose("Forearm_L", (-25, 0, 0))
set_pose("UpperArm_R", (30, 0, -35))     # draw arm back/out
set_pose("Forearm_R", (-45, 0, 0))
set_pose("Thigh_L", (38, 0, 0))          # stride: one leg forward, one back
set_pose("Shin_L", (-22, 0, 0))
set_pose("Thigh_R", (-32, 0, 0))
set_pose("Shin_R", (30, 0, 0))
set_pose("Foot_L", (10, 0, 0))
set_pose("Head", (0, 28, 0))
set_pose("Chest", (6, -14, 0))
set_pose("Spine", (4, -8, 0))
bpy.context.view_layer.update()

scene = bpy.context.scene
cam = bpy.data.objects.get("PreviewCam")
if cam:
    cam.location = (2.1, -3.1, 1.45)
    cam.rotation_euler = (Vector((0, 0, 0.95)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam
scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x = 800
scene.render.resolution_y = 1000
scene.render.resolution_percentage = 100
try:
    scene.eevee.taa_render_samples = 32
except Exception:
    pass
out_png = os.path.join(REPO, "Model Preview", "Archer Generated", "archer_rig_pose_test.png")
scene.render.filepath = os.path.abspath(out_png)
bpy.ops.render.render(write_still=True)
print("POSED_TEST", out_png)

for pb in armature.pose.bones:
    pb.location = (0, 0, 0)
    pb.rotation_euler = (0, 0, 0)
bpy.context.view_layer.update()

# --- save rigged blend ---
bpy.context.preferences.filepaths.save_version = 0
rigged_blend = os.path.join(REPO, "Model Preview", "Archer Generated", "Archer_Rigged.blend")
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(rigged_blend))
print("SAVED_RIGGED_BLEND", rigged_blend)

# --- exports (mirror rig_knight.py settings) ---
unity = os.path.join(REPO, "Unity", "Assets", "KnightVsArcher", "Resources", "Characters")
os.makedirs(unity, exist_ok=True)
bpy.ops.object.select_all(action="DESELECT")
for obj in (armature, body):
    obj.select_set(True)
bpy.context.view_layer.objects.active = armature
fbx_body = os.path.join(unity, "Archer_Rigged.fbx")
bpy.ops.export_scene.fbx(filepath=fbx_body, use_selection=True,
                         object_types={"ARMATURE", "MESH"}, axis_forward="-Z", axis_up="Y",
                         bake_anim=False, add_leaf_bones=False, mesh_smooth_type="FACE",
                         use_armature_deform_only=False, path_mode="AUTO")
print("EXPORTED_BODY_FBX", fbx_body)

bow.parent = None  # body was identity-parented, so world transform is preserved
bpy.ops.object.select_all(action="DESELECT")
bow.select_set(True)
bpy.context.view_layer.objects.active = bow
fbx_gear = os.path.join(unity, "Archer_Equipment.fbx")
bpy.ops.export_scene.fbx(filepath=fbx_gear, use_selection=True,
                         object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                         bake_anim=False, mesh_smooth_type="FACE")
print("EXPORTED_GEAR_FBX", fbx_gear)
print(f"KVA archer rig exported: {len(armature.data.bones)} bones, body verts={len(body.data.vertices)}")
