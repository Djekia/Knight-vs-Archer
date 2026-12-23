import bpy, math
from mathutils import Vector

def bind(body, override=lambda v: None):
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
        for name, value in (override(v) or weights(v.co)).items():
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
    return armature
