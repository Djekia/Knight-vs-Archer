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

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ranger_skeleton import bind
armature = bind(body)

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
