import bpy
import bmesh
import math
from mathutils import Vector

# ==============================================================================
# PROCEDURAL MEDIEVAL RANGER / LONGBOW ARCHER GENERATOR (BLENDER 3.6 / 4.x / 5.x)
# v3 (from v1 5,764p / v2 5,862p): sRGB palette, layered eyes+brows+nose, rebuilt hands,
# chest welt seams+pocket, shoulder caps/bands, capelet hem rivets, fixed ready-arrow carry.
# Verified Count: 6,695 polygons / 14,174 triangles (well under 30,000)
# Scale: 1 unit = 1 meter (~1.84m tall), facing -Y (exports cleanly to Unity +Z)
# Objects: Archer_Body, Archer_Bow, Archer_Quiver, Archer_Arrow (Unity-ready!)
# ==============================================================================

CLEAR_SCENE = True             # Clear existing scene objects before generating
ADD_STUDIO_LIGHTING = True     # Add 3-point preview lighting
EXPORT_FBX_PATH = ""           # Optional e.g. r"C:\Game\Assets\Models\Archer.fbx"


# ------------------------------------------------------------------------------
# 1. MATH & VECTOR UTILITIES
# ------------------------------------------------------------------------------

def vnorm(v):
    v = Vector(v)
    return v.normalized() if v.length > 1e-9 else Vector((0.0, 0.0, 1.0))


def limb_frame_sym(p0, p1, side, ref_fwd=Vector((0.0, -1.0, 0.0))):
    """Symmetrical orthonormal limb frame:
    u_out points outward from torso, u_fwd points forward (-Y-ish), u_ax from p0->p1.
    """
    u_ax = vnorm(Vector(p1) - Vector(p0))
    raw_x = ref_fwd.cross(u_ax)
    if raw_x.length < 1e-6:
        raw_x = Vector((1.0, 0.0, 0.0))
    u_out = vnorm(raw_x) * side
    u_fwd = vnorm(u_ax.cross(u_out * side))
    if u_fwd.dot(ref_fwd) < 0.0:
        u_fwd = -u_fwd
    return u_out, u_fwd, u_ax


def torso_ring(z, rx, ry, y_off=0.0, n=24, ridge_fwd=0.0, ridge_back=0.0,
               fold_ribs=0, fold_amp=0.0, v_drop_fwd=0.0, pitch=0.0):
    """Cross-section ring around Z axis. sin(th) > 0 is FRONT (-Y)."""
    pts = []
    cp, sp = math.cos(pitch), math.sin(pitch)
    for i in range(n):
        th = 2.0 * math.pi * i / n
        co, si = math.cos(th), math.sin(th)
        r_f = 1.0 + (fold_amp * math.sin(th * fold_ribs) if fold_ribs > 0 else 0.0)
        x = rx * r_f * co
        f = ry * r_f * si
        if si > 0.0 and ridge_fwd > 0.0:
            f += ridge_fwd * (si ** 3)
        elif si < 0.0 and ridge_back != 0.0:
            f -= ridge_back * ((-si) ** 3)
        z_loc = z - v_drop_fwd * (max(0.0, si) ** 2)
        y_rot = -(f * cp) + y_off
        z_rot = z_loc + f * sp
        pts.append(Vector((x, y_rot, z_rot)))
    return pts


def ring_in_frame(center, u_out, u_fwd, rx, ry, n=16,
                  ridge_fwd=0.0, ridge_out=0.0, calf_back=0.0,
                  fold_ribs=0, fold_amp=0.0,
                  arc_start=0.0, arc_end=2.0 * math.pi, closed=True):
    """3D ring or open arc in local frame (u_out, u_fwd).
    theta=0 -> +u_out, theta=pi/2 -> +u_fwd, theta=3pi/2 -> -u_fwd.
    """
    pts = []
    denom = n if closed else (n - 1)
    c = Vector(center)
    for i in range(n):
        th = arc_start + (i / denom) * (arc_end - arc_start)
        co, si = math.cos(th), math.sin(th)
        r_f = 1.0 + (fold_amp * math.sin(th * fold_ribs) if fold_ribs > 0 else 0.0)
        x = rx * r_f * co
        f = ry * r_f * si
        if si > 0.0 and ridge_fwd > 0.0:
            f += ridge_fwd * (si ** 3)
        if co > 0.0 and ridge_out > 0.0:
            x += ridge_out * (co ** 3)
        if si < 0.0 and calf_back > 0.0:
            f -= calf_back * ((-si) ** 2)
        pts.append(c + u_out * x + u_fwd * f)
    return pts


# ------------------------------------------------------------------------------
# 2. WOODLAND ARCHER PBR MATERIAL LIBRARY (Blender 3.6 / 4.x / 5.x Safe)
# ------------------------------------------------------------------------------

def build_materials():
    mats = {}

    def _lin(c):
        # authored palette values are sRGB; Principled expects linear -> convert
        return tuple((v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4) for v in c)

    def make_mat(name, base_color, metallic=0.0, roughness=0.5,
                 noise_scale=30.0, rough_var=0.08, bump_strength=0.06):
        base_color = _lin(base_color)
        mat = bpy.data.materials.new(name=name)
        if bpy.app.version < (5, 0, 0):
            mat.use_nodes = True
        mat.diffuse_color = (*base_color, 1.0)

        nt = mat.node_tree
        nodes, links = nt.nodes, nt.links
        bsdf = next((n for n in nodes if n.type == "BSDF_PRINCIPLED"), None)
        if bsdf is None:
            bsdf = nodes.new("ShaderNodeBsdfPrincipled")

        bsdf.inputs["Base Color"].default_value = (*base_color, 1.0)
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = 0.50
        elif "Specular" in bsdf.inputs:
            bsdf.inputs["Specular"].default_value = 0.50

        if bump_strength > 0.0 or rough_var > 0.0:
            tex_coord = nodes.new("ShaderNodeTexCoord")
            noise = nodes.new("ShaderNodeTexNoise")
            noise.inputs["Scale"].default_value = noise_scale
            noise.inputs["Detail"].default_value = 6.0
            noise.inputs["Roughness"].default_value = 0.62
            links.new(tex_coord.outputs["Object"], noise.inputs["Vector"])

            if rough_var > 0.0:
                mr = nodes.new("ShaderNodeMapRange")
                mr.inputs["From Min"].default_value = 0.25
                mr.inputs["From Max"].default_value = 0.75
                mr.inputs["To Min"].default_value = max(0.06, roughness - rough_var)
                mr.inputs["To Max"].default_value = min(0.98, roughness + rough_var)
                links.new(noise.outputs["Fac"], mr.inputs["Value"])
                links.new(mr.outputs["Result"], bsdf.inputs["Roughness"])

            if bump_strength > 0.0:
                bump = nodes.new("ShaderNodeBump")
                bump.inputs["Strength"].default_value = bump_strength
                bump.inputs["Distance"].default_value = 0.004
                links.new(noise.outputs["Fac"], bump.inputs["Height"])
                links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])

        mats[name] = mat

    # v2 palette: values are DISPLAY (sRGB) colors, converted to linear in make_mat.
    # v1 fed these straight in as linear, which rendered ~2 stops too bright/washed out.
    make_mat("Mat_RangerGreen",   (0.120, 0.260, 0.145), metallic=0.00, roughness=0.88, noise_scale=85.0, rough_var=0.07, bump_strength=0.10)
    make_mat("Mat_TunicCloth",    (0.400, 0.340, 0.225), metallic=0.00, roughness=0.89, noise_scale=90.0, rough_var=0.06, bump_strength=0.09)
    make_mat("Mat_MaskCloth",     (0.150, 0.180, 0.160), metallic=0.00, roughness=0.90, noise_scale=95.0, rough_var=0.05, bump_strength=0.08)
    make_mat("Mat_Trousers",      (0.215, 0.190, 0.170), metallic=0.00, roughness=0.88, noise_scale=80.0, rough_var=0.06, bump_strength=0.09)
    make_mat("Mat_LeatherTan",    (0.465, 0.270, 0.125), metallic=0.00, roughness=0.58, noise_scale=52.0, rough_var=0.10, bump_strength=0.11)
    make_mat("Mat_LeatherDark",   (0.240, 0.140, 0.075), metallic=0.00, roughness=0.64, noise_scale=58.0, rough_var=0.09, bump_strength=0.10)
    make_mat("Mat_SkinShadow",    (0.610, 0.430, 0.310), metallic=0.00, roughness=0.72, noise_scale=65.0, rough_var=0.05, bump_strength=0.03)
    make_mat("Mat_EyeDark",       (0.090, 0.060, 0.045), metallic=0.00, roughness=0.35, noise_scale=40.0, rough_var=0.02, bump_strength=0.00)
    make_mat("Mat_EyeWhite",      (0.920, 0.900, 0.840), metallic=0.00, roughness=0.28, noise_scale=40.0, rough_var=0.02, bump_strength=0.00)
    make_mat("Mat_IrisBrown",     (0.260, 0.135, 0.055), metallic=0.00, roughness=0.30, noise_scale=40.0, rough_var=0.02, bump_strength=0.00)
    make_mat("Mat_HairDark",      (0.170, 0.115, 0.080), metallic=0.00, roughness=0.82, noise_scale=70.0, rough_var=0.06, bump_strength=0.05)
    make_mat("Mat_Steel",         (0.620, 0.650, 0.690), metallic=0.94, roughness=0.26, noise_scale=38.0, rough_var=0.08, bump_strength=0.04)
    make_mat("Mat_Brass",         (0.850, 0.620, 0.250), metallic=0.92, roughness=0.31, noise_scale=32.0, rough_var=0.07, bump_strength=0.03)
    make_mat("Mat_YewWood",       (0.550, 0.320, 0.150), metallic=0.00, roughness=0.48, noise_scale=36.0, rough_var=0.09, bump_strength=0.09)
    make_mat("Mat_ArrowWood",     (0.660, 0.500, 0.320), metallic=0.00, roughness=0.58, noise_scale=45.0, rough_var=0.08, bump_strength=0.06)
    make_mat("Mat_BoneHorn",      (0.880, 0.830, 0.720), metallic=0.00, roughness=0.38, noise_scale=50.0, rough_var=0.06, bump_strength=0.03)
    make_mat("Mat_Bowstring",     (0.800, 0.750, 0.650), metallic=0.00, roughness=0.78, noise_scale=120.0, rough_var=0.04, bump_strength=0.05)
    make_mat("Mat_Fletching",     (0.900, 0.860, 0.780), metallic=0.00, roughness=0.75, noise_scale=110.0, rough_var=0.05, bump_strength=0.08)
    make_mat("Mat_FletchingRed",  (0.680, 0.160, 0.120), metallic=0.00, roughness=0.75, noise_scale=110.0, rough_var=0.05, bump_strength=0.08)
    return mats


# ------------------------------------------------------------------------------
# 3. BMESH PARAMETRIC BUILDER (Parametric UVs, Watertight Shells & Crisp Normals)
# ------------------------------------------------------------------------------

class MeshBuilder:
    def __init__(self, name, material_lib, origin=Vector((0.0, 0.0, 0.0))):
        self.name = name
        self.mat_lib = material_lib
        self.origin = Vector(origin)
        self.bm = bmesh.new()
        self.uv_layer = self.bm.loops.layers.uv.new("UVMap")
        self.used_mats = []
        self.mat_map = {}

    def mat_idx(self, mat_name):
        if mat_name not in self.mat_map:
            self.mat_map[mat_name] = len(self.used_mats)
            self.used_mats.append(mat_name)
        return self.mat_map[mat_name]

    def _to_local(self, pt):
        return Vector(pt) - self.origin

    def _safe_face(self, verts, m_idx, uvs=None):
        if len(set(verts)) < 3:
            return None
        try:
            f = self.bm.faces.new(verts)
            f.material_index = m_idx
            f.smooth = True
            if uvs is not None:
                for loop, uv in zip(f.loops, uvs):
                    loop[self.uv_layer].uv = uv
            return f
        except ValueError:
            return None

    def add_loft(self, rings, mat_name, closed_u=True, cap_start=False, cap_end=False,
                 thickness=0.0):
        m_idx = self.mat_idx(mat_name)
        n_v = len(rings)
        n_u = len(rings[0])
        u_cnt = n_u if closed_u else (n_u - 1)
        new_faces = []
        pts = [[self._to_local(p) for p in r] for r in rings]

        if abs(thickness) > 1e-6:
            nrms = [[Vector((0.0, 0.0, 1.0)) for _ in range(n_u)] for _ in range(n_v)]
            for j in range(n_v):
                jp = max(0, j - 1)
                jn = min(n_v - 1, j + 1)
                for i in range(n_u):
                    ip = (i - 1) % n_u if closed_u else max(0, i - 1)
                    in_ = (i + 1) % n_u if closed_u else min(n_u - 1, i + 1)
                    du = pts[j][in_] - pts[j][ip]
                    dv = pts[jn][i] - pts[jp][i]
                    n = du.cross(dv)
                    nrms[j][i] = vnorm(n) if n.length > 1e-9 else Vector((0.0, 0.0, 1.0))

            half_t = thickness * 0.5
            outer_v = [[self.bm.verts.new(pts[j][i] + nrms[j][i] * half_t) for i in range(n_u)] for j in range(n_v)]
            inner_v = [[self.bm.verts.new(pts[j][i] - nrms[j][i] * half_t) for i in range(n_u)] for j in range(n_v)]

            for j in range(n_v - 1):
                v0, v1 = j / (n_v - 1), (j + 1) / (n_v - 1)
                for i in range(u_cnt):
                    ni = (i + 1) % n_u
                    u0, u1 = i / u_cnt, (i + 1) / u_cnt
                    f1 = self._safe_face(
                        [outer_v[j][i], outer_v[j][ni], outer_v[j + 1][ni], outer_v[j + 1][i]],
                        m_idx, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
                    )
                    f2 = self._safe_face(
                        [inner_v[j][i], inner_v[j + 1][i], inner_v[j + 1][ni], inner_v[j][ni]],
                        m_idx, [(u0, v0), (u0, v1), (u1, v1), (u1, v0)]
                    )
                    if f1: new_faces.append(f1)
                    if f2: new_faces.append(f2)

            if cap_start and closed_u:
                f_o = self._safe_face(outer_v[0][::-1], m_idx)
                f_i = self._safe_face(inner_v[0], m_idx)
                if f_o: new_faces.append(f_o)
                if f_i: new_faces.append(f_i)
            else:
                for i in range(u_cnt):
                    ni = (i + 1) % n_u
                    f = self._safe_face([outer_v[0][ni], outer_v[0][i], inner_v[0][i], inner_v[0][ni]],
                                        m_idx, [(0, 0), (1, 0), (1, 0.1), (0, 0.1)])
                    if f: new_faces.append(f)

            if cap_end and closed_u:
                f_o = self._safe_face(outer_v[-1], m_idx)
                f_i = self._safe_face(inner_v[-1][::-1], m_idx)
                if f_o: new_faces.append(f_o)
                if f_i: new_faces.append(f_i)
            else:
                for i in range(u_cnt):
                    ni = (i + 1) % n_u
                    f = self._safe_face([outer_v[-1][i], outer_v[-1][ni], inner_v[-1][ni], inner_v[-1][i]],
                                        m_idx, [(0, 0), (1, 0), (1, 0.1), (0, 0.1)])
                    if f: new_faces.append(f)

            if not closed_u:
                for j in range(n_v - 1):
                    f_l = self._safe_face([outer_v[j][0], outer_v[j + 1][0], inner_v[j + 1][0], inner_v[j][0]],
                                          m_idx, [(0, 0), (1, 0), (1, 0.1), (0, 0.1)])
                    f_r = self._safe_face([outer_v[j + 1][-1], outer_v[j][-1], inner_v[j][-1], inner_v[j + 1][-1]],
                                          m_idx, [(0, 0), (1, 0), (1, 0.1), (0, 0.1)])
                    if f_l: new_faces.append(f_l)
                    if f_r: new_faces.append(f_r)

            if new_faces:
                bmesh.ops.recalc_face_normals(self.bm, faces=new_faces)
            return new_faces

        grid = [[self.bm.verts.new(pts[j][i]) for i in range(n_u)] for j in range(n_v)]
        mid_j = (n_v - 1) // 2
        mid_faces = []
        for j in range(n_v - 1):
            v0, v1 = j / (n_v - 1), (j + 1) / (n_v - 1)
            for i in range(u_cnt):
                ni = (i + 1) % n_u
                u0, u1 = i / u_cnt, (i + 1) / u_cnt
                f = self._safe_face(
                    [grid[j][i], grid[j][ni], grid[j + 1][ni], grid[j + 1][i]],
                    m_idx, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
                )
                if f:
                    new_faces.append(f)
                    if j == mid_j:
                        mid_faces.append(f)

        if cap_start and closed_u:
            uvs = [(0.5 + 0.5 * math.cos(2 * math.pi * i / n_u),
                    0.5 + 0.5 * math.sin(2 * math.pi * i / n_u)) for i in range(n_u)]
            f = self._safe_face(grid[0][::-1], m_idx, uvs[::-1])
            if f: new_faces.append(f)
        if cap_end and closed_u:
            uvs = [(0.5 + 0.5 * math.cos(2 * math.pi * i / n_u),
                    0.5 + 0.5 * math.sin(2 * math.pi * i / n_u)) for i in range(n_u)]
            f = self._safe_face(grid[-1], m_idx, uvs)
            if f: new_faces.append(f)

        if new_faces:
            bmesh.ops.recalc_face_normals(self.bm, faces=new_faces)
            if closed_u and not (cap_start and cap_end) and mid_faces:
                c0 = sum(pts[mid_j], Vector((0.0, 0.0, 0.0))) / n_u
                c1 = sum(pts[mid_j + 1], Vector((0.0, 0.0, 0.0))) / n_u
                center_mid = (c0 + c1) * 0.5
                outward_score = sum((f.calc_center_median() - center_mid).dot(f.normal) for f in mid_faces)
                if outward_score < 0.0:
                    bmesh.ops.reverse_faces(self.bm, faces=new_faces)
        return new_faces

    def add_rivet(self, pos, normal, mat_name="Mat_Brass", radius=0.0040, height=0.0028, segs=6):
        n = vnorm(normal)
        ref = Vector((0.0, 0.0, 1.0)) if abs(n.z) < 0.9 else Vector((1.0, 0.0, 0.0))
        t1 = vnorm(n.cross(ref))
        t2 = vnorm(n.cross(t1))
        c = Vector(pos) - n * 0.0008
        r0 = [c + (t1 * math.cos(2 * math.pi * i / segs) + t2 * math.sin(2 * math.pi * i / segs)) * radius for i in range(segs)]
        r1 = [c + n * (height * 0.62) + (t1 * math.cos(2 * math.pi * i / segs) + t2 * math.sin(2 * math.pi * i / segs)) * (radius * 0.62) for i in range(segs)]
        r2 = [c + n * height + (t1 * math.cos(2 * math.pi * i / segs) + t2 * math.sin(2 * math.pi * i / segs)) * (radius * 0.14) for i in range(segs)]
        self.add_loft([r0, r1, r2], mat_name, closed_u=True, cap_start=False, cap_end=True)

    def add_box_bar(self, p0, p1, up_hint, width, thickness, mat_name):
        ax = vnorm(Vector(p1) - Vector(p0))
        side = vnorm(ax.cross(Vector(up_hint)))
        up = vnorm(side.cross(ax))
        hw, ht = width * 0.5, thickness * 0.5
        rings = []
        for p in (Vector(p0), Vector(p1)):
            rings.append([
                p - side * hw - up * ht,
                p + side * hw - up * ht,
                p + side * hw + up * ht,
                p - side * hw + up * ht,
            ])
        self.add_loft(rings, mat_name, closed_u=True, cap_start=True, cap_end=True)

    def add_arrow_geometry(self, nock_pos, tip_dir, length=0.78, include_head=True, fletch_len=0.115):
        """Detailed medieval arrow (birch shaft, horn nock, 3 feathered vanes, broadhead)."""
        ax = vnorm(tip_dir)
        ref = Vector((0.0, 0.0, 1.0)) if abs(ax.z) < 0.9 else Vector((1.0, 0.0, 0.0))
        u1 = vnorm(ax.cross(ref))
        u2 = vnorm(ax.cross(u1))
        p0 = Vector(nock_pos)

        shaft_end = length - (0.055 if include_head else 0.0)
        self.add_loft([
            ring_in_frame(p0, u1, u2, 0.0046, 0.0046, n=6),
            ring_in_frame(p0 + ax * 0.015, u1, u2, 0.0038, 0.0038, n=6),
            ring_in_frame(p0 + ax * (shaft_end * 0.5), u1, u2, 0.0043, 0.0043, n=6),
            ring_in_frame(p0 + ax * shaft_end, u1, u2, 0.0042, 0.0042, n=6),
        ], "Mat_ArrowWood", True, True, True)

        self.add_loft([
            ring_in_frame(p0 - ax * 0.008, u1, u2, 0.0048, 0.0048, n=6),
            ring_in_frame(p0 + ax * 0.012, u1, u2, 0.0046, 0.0046, n=6),
        ], "Mat_BoneHorn", True, True, True)

        for vi in range(3):
            ang = math.radians(vi * 120.0 + 15.0)
            v_rad = u1 * math.cos(ang) + u2 * math.sin(ang)
            v_lat = -u1 * math.sin(ang) + u2 * math.cos(ang)
            mat_v = "Mat_FletchingRed" if vi == 0 else "Mat_Fletching"
            v_rings = []
            for j in range(5):
                t = j / 4.0
                d_ax = 0.018 + t * fletch_len
                h_vane = 0.016 * (math.sin(t * math.pi * 0.88) ** 0.55) + 0.002 * (1.0 - t)
                if j == 4:
                    h_vane = 0.0015
                base_p = p0 + ax * d_ax + v_rad * 0.0036
                tip_p = p0 + ax * (d_ax - 0.008 * (1.0 - t)) + v_rad * (0.0036 + h_vane)
                v_rings.append([base_p - v_lat * 0.0007, tip_p, base_p + v_lat * 0.0007])
            self.add_loft(v_rings, mat_v, closed_u=False, thickness=0.0014)

        if include_head:
            hb = p0 + ax * shaft_end
            self.add_loft([
                ring_in_frame(hb - ax * 0.012, u1, u2, 0.0052, 0.0052, n=6),
                ring_in_frame(hb + ax * 0.014, u1, u2, 0.0046, 0.0046, n=6),
            ], "Mat_Steel", True, True, True)
            b_rings = []
            for (d, w_bl, th_bl) in [(0.006, 0.0155, 0.0018), (0.016, 0.0140, 0.0026),
                                    (0.036, 0.0085, 0.0020), (0.062, 0.0006, 0.0006)]:
                c = hb + ax * d
                b_rings.append([c + u1 * w_bl, c + u2 * th_bl, c - u1 * w_bl, c - u2 * th_bl])
            self.add_loft(b_rings, "Mat_Steel", True, True, True)

    def finalize(self, collection, auto_smooth_deg=38.0):
        angle_rad = math.radians(auto_smooth_deg)
        self.bm.edges.ensure_lookup_table()
        self.bm.faces.ensure_lookup_table()
        for f in self.bm.faces:
            f.smooth = True
        for e in self.bm.edges:
            if len(e.link_faces) == 2:
                e.smooth = (e.calc_face_angle(0.0) <= angle_rad)
            else:
                e.smooth = False

        mesh = bpy.data.meshes.new(self.name + "_Mesh")
        self.bm.to_mesh(mesh)
        self.bm.free()

        if hasattr(mesh, "use_auto_smooth"):
            mesh.use_auto_smooth = True
            mesh.auto_smooth_angle = angle_rad

        for mname in self.used_mats:
            mesh.materials.append(self.mat_lib[mname])

        mesh.update()
        obj = bpy.data.objects.new(self.name, mesh)
        obj.location = self.origin
        collection.objects.link(obj)
        return obj


# ------------------------------------------------------------------------------
# 4. ARCHER BODY, LONGBOW, QUIVER & ARROW BUILDERS
# ------------------------------------------------------------------------------

def build_archer_body(mats, col):
    b = MeshBuilder("Archer_Body", mats)
    for component in (underlayer, jerkin, tails, belt, masked_head, hood, mantle):
        component(b)
    hand_frames = limbs(b)
    return b.finalize(col, auto_smooth_deg=38.0), hand_frames


def underlayer(b):
    # --- 1. LEAN ATHLETIC UNDER-TUNIC & NECK ---
    b.add_loft([
        torso_ring(z, rx, ry, yo, n=20)
        for (z, rx, ry, yo) in [
            (0.84, 0.145, 0.098,  0.005), (0.95, 0.142, 0.096,  0.004),
            (1.06, 0.132, 0.091,  0.002), (1.19, 0.158, 0.108, -0.002),
            (1.32, 0.180, 0.114, -0.003), (1.42, 0.155, 0.094,  0.004),
            (1.47, 0.066, 0.068,  0.008), (1.56, 0.058, 0.062,  0.009),
        ]
    ], "Mat_TunicCloth", True, True, True)


def jerkin(b):
    # --- 2. TAILORED BOILED-LEATHER ARCHER JERKIN & CHEST GUARD ---
    b.add_loft([
        torso_ring(z, rx, ry, yo, n=26, ridge_fwd=rf, v_drop_fwd=vd)
        for (z, rx, ry, yo, rf, vd) in [
            (0.945, 0.158, 0.109,  0.003, 0.006, 0.032),
            (0.950, 0.165, 0.114,  0.003, 0.008, 0.034),
            (1.035, 0.143, 0.100,  0.001, 0.008, 0.022),
            (1.120, 0.154, 0.109, -0.002, 0.011, 0.012),
            (1.220, 0.178, 0.123, -0.007, 0.014, 0.006),
            (1.310, 0.193, 0.126, -0.008, 0.012, 0.000),
            (1.390, 0.185, 0.114, -0.002, 0.008, 0.000),
            (1.438, 0.152, 0.096,  0.005, 0.004, 0.000),
            (1.444, 0.144, 0.091,  0.006, 0.003, 0.000),
        ]
    ], "Mat_LeatherTan", True, False, False)

    # Bow-Side Leather Chest Guard Plastron (Prevents bowstring snagging)
    guard_rings = []
    for (z, rx, ry, yo) in [(1.14, 0.160, 0.114, -0.003), (1.23, 0.183, 0.129, -0.008),
                            (1.32, 0.197, 0.132, -0.009), (1.40, 0.188, 0.119, -0.003)]:
        pts = []
        for i in range(9):
            th = math.radians(28 + (i / 8.0) * 102)
            co, si = math.cos(th), math.sin(th)
            pts.append(Vector((rx * co, -(ry * si + 0.012 * (si ** 3)) + yo, z)))
        guard_rings.append(pts)
    b.add_loft(guard_rings, "Mat_LeatherDark", closed_u=False, thickness=0.0055)
    for r_j in (0, 3):
        for r_i in (1, 4, 7):
            p = guard_rings[r_j][r_i]
            b.add_rivet(p, (p.x, p.y - 0.1, 0.05), radius=0.0036)

    # Front Laced Seam + Diagonal Quiver Cross-Strap
    b.add_box_bar((0.0, -0.140, 1.36), (0.0, -0.144, 1.22), (0, -1, 0), 0.018, 0.006, "Mat_LeatherDark")
    b.add_box_bar((0.0, -0.144, 1.22), (0.0, -0.118, 1.03), (0, -1, 0), 0.016, 0.006, "Mat_LeatherDark")
    for z_l, y_l in [(1.33, -0.144), (1.26, -0.147), (1.19, -0.141), (1.12, -0.131), (1.06, -0.123)]:
        b.add_box_bar((-0.018, y_l, z_l), (0.018, y_l, z_l), (0, -1, 0), 0.005, 0.004, "Mat_Brass")

    # v3 chest detail: vertical welt seams down both sides of the jerkin front
    # (y values follow the jerkin/plastron surface at x=+-0.092), plus a small
    # flap chest pocket on the wearer's left chest, clear of the cross-strap.
    for sx in (-1, 1):
        seam = [(sx * 0.092, y, z) for (z, y) in [(1.34, -0.122), (1.24, -0.133), (1.13, -0.102), (1.02, -0.087)]]
        for i in range(len(seam) - 1):
            b.add_box_bar(seam[i], seam[i + 1], (0, -1, 0), 0.007, 0.005, "Mat_LeatherDark")

    # pocket centre moved DOWN to z=1.205: at v3's first placement (1.295) the capelet
    # hem swallowed it whole; at 1.205 it sits below the hem, clear of the cross-strap.
    pk_c = Vector((0.088, -0.121, 1.205))
    b.add_loft([
        ring_in_frame(pk_c + Vector((0.0, 0.0, dz)), Vector((1.0, 0.0, 0.0)), Vector((0.0, -1.0, 0.0)), hw, hd, n=10)
        for (dz, hw, hd) in [(0.042, 0.034, 0.010), (0.015, 0.040, 0.017), (-0.018, 0.039, 0.016), (-0.038, 0.032, 0.009)]
    ], "Mat_LeatherTan", True, True, True)
    b.add_box_bar((0.052, -0.139, 1.246), (0.124, -0.139, 1.246), (0, -1, 0), 0.006, 0.011, "Mat_LeatherDark")
    b.add_rivet((0.088, -0.142, 1.240), (0, -1, 0.15), radius=0.005, height=0.004)

    qstrap_pts = [
        Vector((-0.125, -0.105, 1.405)), Vector((-0.055, -0.142, 1.300)),
        Vector(( 0.025, -0.142, 1.190)), Vector(( 0.102, -0.120, 1.075)),
        Vector(( 0.158, -0.075, 0.960)), Vector(( 0.165,  0.040, 0.935)),
        Vector(( 0.112,  0.114, 1.050)), Vector(( 0.032,  0.128, 1.200)),
        Vector((-0.055,  0.124, 1.335)), Vector((-0.118,  0.095, 1.415)),
        Vector((-0.128,  0.000, 1.456)), Vector((-0.125, -0.105, 1.405)),
    ]
    qs_rings = []
    for i in range(len(qstrap_pts)):
        p = qstrap_pts[i]
        p_prev = qstrap_pts[(i - 1) % (len(qstrap_pts) - 1)]
        p_next = qstrap_pts[(i + 1) % (len(qstrap_pts) - 1)]
        tang = vnorm(p_next - p_prev)
        out_n = vnorm(Vector((p.x, p.y, 0.0)))
        if abs(p.z - 1.44) < 0.04:
            out_n = vnorm(Vector((p.x * 0.4, p.y * 0.4, 1.0)))
        lat = vnorm(tang.cross(out_n))
        qs_rings.append([
            p - lat * 0.019 - out_n * 0.003, p + lat * 0.019 - out_n * 0.003,
            p + lat * 0.019 + out_n * 0.005, p - lat * 0.019 + out_n * 0.005,
        ])
    b.add_loft(qs_rings, "Mat_LeatherDark", True, False, False)


def tails(b):
    # --- 3. SPLIT RANGER COAT-TAILS & LEATHER HIP FLAPS ---
    back_tail = []
    for j in range(10):
        v = j / 9.0
        z = 0.95 - v * 0.50
        hw = 0.155 + v * 0.075
        y_b = 0.114 + v * 0.058
        pts = []
        for i in range(11):
            u = (i / 10.0) * 2.0 - 1.0
            wrap = -0.055 * (1.0 - 0.55 * v) * (u ** 2)
            pleat = (0.004 + 0.015 * v) * math.cos(u * math.pi * 3.0)
            z_hem = z + 0.032 * (1.0 - abs(u)) * (v ** 2.5)
            pts.append(Vector((u * hw, y_b + wrap + pleat, z_hem)))
        back_tail.append(pts)
    b.add_loft(back_tail, "Mat_RangerGreen", closed_u=False, thickness=0.0042)

    for side in (-1, 1):
        a0, a1 = (math.radians(-10), math.radians(74)) if side == 1 else (math.radians(106), math.radians(190))
        flap_rings = []
        for j in range(7):
            v = j / 6.0
            z = 0.945 - v * 0.34
            fx, fy = 0.168 + v * 0.036, 0.116 + v * 0.028
            pts = []
            for i in range(7):
                u = i / 6.0
                th = a0 + u * (a1 - a0)
                co, si = math.cos(th), math.sin(th)
                wave = 0.007 * v * math.sin(u * math.pi * 2.0)
                z_cut = z - 0.055 * (abs(co) ** 1.3) * v
                pts.append(Vector(((fx + wave) * co, -(fy + wave) * si + 0.004, z_cut)))
            flap_rings.append(pts)
        b.add_loft(flap_rings, "Mat_LeatherTan", closed_u=False, thickness=0.0042)
        for ri in (1, 3, 5):
            pr = flap_rings[-1][ri]
            b.add_rivet(pr, (pr.x, pr.y, 0.0), radius=0.0036)


def belt(b):
    # --- 4. RANGER UTILITY BELT, BUCKLE, WAX POUCH & HUNTING KNIFE ---
    b.add_loft([
        torso_ring(1.012, 0.148, 0.105, 0.001, n=24, ridge_fwd=0.008, v_drop_fwd=0.020),
        torso_ring(1.009, 0.158, 0.113, 0.001, n=24, ridge_fwd=0.009, v_drop_fwd=0.020),
        torso_ring(0.958, 0.164, 0.118, 0.002, n=24, ridge_fwd=0.009, v_drop_fwd=0.024),
        torso_ring(0.955, 0.154, 0.110, 0.002, n=24, ridge_fwd=0.008, v_drop_fwd=0.024),
    ], "Mat_LeatherDark", True, False, False)

    by, bz_t, bz_b, bw = -0.128, 0.990, 0.936, 0.028
    b.add_box_bar((-bw, by, bz_t), (bw, by, bz_t), (0, -1, 0), 0.008, 0.008, "Mat_Brass")
    b.add_box_bar((-bw, by, bz_b), (bw, by, bz_b), (0, -1, 0), 0.008, 0.008, "Mat_Brass")
    b.add_box_bar((-bw, by, bz_b), (-bw, by, bz_t), (0, -1, 0), 0.008, 0.008, "Mat_Brass")
    b.add_box_bar(( bw, by, bz_b), ( bw, by, bz_t), (0, -1, 0), 0.008, 0.008, "Mat_Brass")
    b.add_box_bar((-bw * 0.75, by - 0.003, (bz_t + bz_b) * 0.5),
                  ( bw * 0.40, by - 0.003, (bz_t + bz_b) * 0.5), (0, -1, 0), 0.005, 0.005, "Mat_Brass")

    # Bowstring-Wax Belt Pouch (Right-Front Hip)
    pouch_c = Vector((-0.156, -0.082, 0.890))
    p_nrm = vnorm(Vector((-0.80, -0.60, 0.0)))
    p_lat = vnorm(Vector((0.0, 0.0, 1.0)).cross(p_nrm))
    p_up = Vector((0.0, 0.0, 1.0))
    b.add_loft([
        ring_in_frame(pouch_c + p_up * dz, p_lat, p_nrm, hw, hd, n=10)
        for (dz, hw, hd) in [(0.056, 0.036, 0.015), (0.030, 0.048, 0.026), (-0.010, 0.052, 0.028),
                             (-0.046, 0.045, 0.022), (-0.060, 0.028, 0.012)]
    ], "Mat_LeatherTan", True, True, True)
    b.add_loft([
        [pouch_c + p_up * dz - p_lat * hw + p_nrm * (od - 0.006),
         pouch_c + p_up * dz + p_nrm * od,
         pouch_c + p_up * dz + p_lat * hw + p_nrm * (od - 0.006)]
        for dz, hw, od in [(0.056, 0.038, 0.014), (0.034, 0.049, 0.032), (-0.006, 0.038, 0.034)]
    ], "Mat_LeatherDark", closed_u=False, thickness=0.0045)
    b.add_rivet(pouch_c - p_up * 0.002 + p_nrm * 0.034, p_nrm, radius=0.0055, height=0.004)

    # Ranger Hunting Knife in Sheath (Left Hip)
    kn_o = Vector((0.172, -0.020, 0.905))
    kn_ax = vnorm(Vector((0.16, 0.86, -0.48)))
    kn_u = vnorm(kn_ax.cross(Vector((0.0, 0.0, 1.0))))
    kn_v = vnorm(kn_u.cross(kn_ax))
    b.add_loft([
        ring_in_frame(kn_o + kn_ax * d, kn_u, kn_v, rx, ry, n=8)
        for (d, rx, ry) in [(0.00, 0.016, 0.010), (0.12, 0.014, 0.009), (0.24, 0.009, 0.006), (0.29, 0.004, 0.003)]
    ], "Mat_LeatherDark", True, True, True)
    b.add_loft([
        ring_in_frame(kn_o - kn_ax * 0.002, kn_u, kn_v, 0.024, 0.013, n=8),
        ring_in_frame(kn_o - kn_ax * 0.012, kn_u, kn_v, 0.024, 0.013, n=8),
    ], "Mat_Brass", True, True, True)
    b.add_loft([
        ring_in_frame(kn_o - kn_ax * 0.012, kn_u, kn_v, 0.011, 0.009, n=8),
        ring_in_frame(kn_o - kn_ax * 0.060, kn_u, kn_v, 0.013, 0.011, n=8),
        ring_in_frame(kn_o - kn_ax * 0.112, kn_u, kn_v, 0.012, 0.010, n=8),
    ], "Mat_YewWood", True, True, True)
    b.add_loft([
        ring_in_frame(kn_o - kn_ax * 0.112, kn_u, kn_v, 0.014, 0.012, n=8),
        ring_in_frame(kn_o - kn_ax * 0.128, kn_u, kn_v, 0.009, 0.008, n=8),
    ], "Mat_Brass", True, True, True)


def masked_head(b):
    # --- 5. SCULPTED HEAD + FACE-WRAP SCARF + POINTED RANGER HOOD & SHOULDER CAPELET ---
    b.add_loft([
        torso_ring(z, rx, ry, yo, n=22, ridge_fwd=rf)
        for (z, rx, ry, yo, rf) in [
            (1.555, 0.056, 0.064,  0.008, 0.004), (1.595, 0.068, 0.086,  0.000, 0.014),
            (1.640, 0.078, 0.095, -0.002, 0.016), (1.668, 0.077, 0.092, -0.002, 0.018),
            (1.695, 0.081, 0.098, -0.002, 0.010), (1.745, 0.084, 0.102,  0.002, 0.004),
            (1.785, 0.068, 0.082,  0.005, 0.002), (1.805, 0.026, 0.032,  0.006, 0.000),
        ]
    ], "Mat_SkinShadow", True, True, True)

    # v3 face: layered eyes (sclera / iris / pupil) as lenses that follow the head's
    # curvature, brows, and a nose bridge/tip. v2 eyes were single dark lofts mostly
    # buried in the skin, reading as two dots.
    def _head_front_y(x):
        # front (-Y) head surface near eye height, from the z=1.695 ring (rx .081, ry .098 + ridge .010)
        return -0.002 - 0.108 * math.sqrt(max(0.08, 1.0 - (x / 0.082) ** 2))

    def _eye_lens(sx, x0, x1, zc, h_max, y_off, mat, nseg=7):
        rings = []
        for i in range(nseg):
            t = i / (nseg - 1)
            x = sx * (x0 + (x1 - x0) * t)
            h = h_max * (math.sin(math.pi * t) ** 0.75) + 0.0008
            c = Vector((x, _head_front_y(x) + y_off, zc - 0.0025 * t))
            rings.append(ring_in_frame(c, Vector((0.0, -1.0, 0.0)), Vector((0.0, 0.0, 1.0)), h * 0.45, h, n=10))
        b.add_loft(rings, mat, True, True, True)

    for sx in (-1, 1):
        _eye_lens(sx, 0.016, 0.052, 1.697, 0.0082, -0.0005, "Mat_EyeWhite")
        _eye_lens(sx, 0.0245, 0.0435, 1.697, 0.0056, -0.0042, "Mat_IrisBrown", nseg=6)
        _eye_lens(sx, 0.0295, 0.0385, 1.697, 0.0031, -0.0062, "Mat_EyeDark", nseg=5)
        # brow: two short angled bars following the brow line, sitting ~2mm proud of the skin
        b.add_box_bar((sx * 0.013, -0.111, 1.715), (sx * 0.034, -0.104, 1.720), (0, -1, 0), 0.0075, 0.0045, "Mat_HairDark")
        b.add_box_bar((sx * 0.034, -0.104, 1.720), (sx * 0.053, -0.089, 1.714), (0, -1, 0), 0.0075, 0.0045, "Mat_HairDark")

    # nose: bridge -> tip -> base in X-Y rings down the face centre. The lower half
    # disappears under the mask top edge (z=1.662), as a wrapped face would.
    b.add_loft([
        ring_in_frame(Vector((0.0, yc, z)), Vector((1.0, 0.0, 0.0)), Vector((0.0, 1.0, 0.0)), hw, dr, n=12)
        for (z, yc, hw, dr) in [(1.702, -0.100, 0.0068, 0.0060), (1.688, -0.104, 0.0092, 0.0088),
                                (1.676, -0.104, 0.0112, 0.0102), (1.666, -0.101, 0.0122, 0.0088),
                                (1.658, -0.097, 0.0105, 0.0062)]
    ], "Mat_SkinShadow", True, True, True)

    b.add_loft([
        torso_ring(z, rx, ry, yo, n=22, ridge_fwd=rf, v_drop_fwd=vd, fold_ribs=5, fold_amp=0.02)
        for (z, rx, ry, yo, rf, vd) in [
            (1.480, 0.092, 0.096,  0.004, 0.010, 0.024),
            (1.535, 0.086, 0.094,  0.003, 0.012, 0.016),
            (1.588, 0.083, 0.101, -0.001, 0.016, 0.008),
            (1.635, 0.084, 0.105, -0.003, 0.022, 0.004),
            (1.662, 0.082, 0.103, -0.003, 0.022, 0.000),
        ]
    ], "Mat_MaskCloth", True, False, False)


def hood(b):
    # Pointed Medieval Ranger Hood (Overhanging Brow + Rear Liripipe Tail)
    hood_rings = []
    # v2: higher peak + tighter front opening + longer tapering liripipe tail,
    # so the hood reads pointed instead of flat-topped from the side.
    hood_slices = [
        (-0.110, 1.660, 0.090, 0.104, -0.036, 0.020, 0.006),
        (-0.065, 1.685, 0.103, 0.120, -0.020, 0.026, 0.008),
        (-0.005, 1.705, 0.110, 0.130, -0.006, 0.024, 0.009),
        ( 0.060, 1.712, 0.106, 0.124,  0.002, 0.020, 0.008),
        ( 0.125, 1.700, 0.090, 0.098,  0.008, 0.014, 0.007),
        ( 0.180, 1.680, 0.062, 0.066,  0.012, 0.010, 0.005),
        ( 0.232, 1.645, 0.030, 0.032,  0.010, 0.005, 0.003),
        ( 0.275, 1.600, 0.008, 0.009,  0.004, 0.002, 0.001),
    ]
    for j, (yc, zc, rx_h, rz_h, bpy_off, bpz_off, fw) in enumerate(hood_slices):
        pts = []
        n_u = 19
        for i in range(n_u):
            a = math.radians(-145 + (i / (n_u - 1)) * 290)
            sa, ca = math.sin(a), math.cos(a)
            topness = max(0.0, ca) ** 2.2
            fold = fw * math.sin(a * 4.0) * (1.0 - 0.5 * topness)
            x = (rx_h + fold) * sa
            z = zc + (rz_h + fold) * ca + bpz_off * topness
            y = yc + bpy_off * topness + (0.045 * (max(0.0, -ca) ** 1.5) if j < 3 else 0.0)
            pts.append(Vector((x, y, z)))
        hood_rings.append(pts)
    b.add_loft(hood_rings, "Mat_RangerGreen", closed_u=False, thickness=0.006)
    return hood_rings


def mantle(b):
    # Draped Hooded Shoulder Capelet + Brass Throat Clasp
    mantle_rings = []
    for j in range(6):
        v = j / 5.0
        z_base = 1.535 - v * 0.215
        # v2: mantle radii pushed out + gentler folds. In v1 the fold troughs dipped
        # inside the jerkin/chest-guard, showing as brown triangles poking through.
        rx_m, ry_m = 0.118 + v * 0.152, 0.119 + v * 0.098
        pts = []
        n_m = 28
        for i in range(n_m):
            th = 2.0 * math.pi * i / n_m
            co, si = math.cos(th), math.sin(th)
            fold = 0.0045 * v * math.sin(th * 6.0)
            z_drop = (0.045 * (max(0.0, si) ** 2) + 0.120 * (max(0.0, -si) ** 2)) * v
            pts.append(Vector(((rx_m + fold) * co, -((ry_m + fold) * si) + 0.010, z_base - z_drop)))
        mantle_rings.append(pts)
    b.add_loft(mantle_rings, "Mat_RangerGreen", closed_u=True, cap_start=False, cap_end=False, thickness=0.005)
    # v3: brass rivets marching along the capelet hem, front and sides
    for mi in range(3, 26, 3):
        p = mantle_rings[-2][mi]
        b.add_rivet(p, (p.x, p.y, -0.30), radius=0.0042, height=0.0035, segs=6)
    b.add_rivet((0.0, -0.118, 1.462), (0, -1, 0.25), mat_name="Mat_Brass", radius=0.014, height=0.006, segs=8)


def limbs(b, right_glove=None, build_legs=True):
    # --- 6. ASYMMETRIC ARMS (LEFT BOW ARM w/ LEATHER PAULDRON & BRACER / RIGHT DRAW ARM) ---
    hand_frames = {}
    for side in (-1, 1):
        sh = Vector((side * 0.200,  0.010, 1.400))
        # v2: slight natural elbow bend + wrists carried a touch forward, asymmetric
        # (bow arm straighter, draw arm a little more bent) instead of v1's dead-straight hang.
        el = Vector((side * 0.322, -0.005 if side > 0 else -0.025, 1.135))
        wr = Vector((0.405, -0.080, 0.915)) if side > 0 else Vector((-0.412, -0.100, 0.905))

        uo_u, uf_u, ua_u = limb_frame_sym(sh, el, side)
        uo_l, uf_l, ua_l = limb_frame_sym(el, wr, side)
        ulen = (el - sh).length
        llen = (wr - el).length
        hand_frames[side] = (el, wr, uo_l, uf_l, ua_l)

        sleeve_rings = []
        for j in range(6):
            t = -0.05 + j * (1.03 / 5.0)
            r = 0.059 - 0.011 * max(0.0, t)
            sleeve_rings.append(ring_in_frame(sh + ua_u * (t * ulen), uo_u, uf_u, r, r * 0.94, n=14, fold_ribs=5, fold_amp=0.03))
        for j in range(5):
            t = 0.08 + j * (0.88 / 4.0)
            r = 0.048 - 0.012 * t
            sleeve_rings.append(ring_in_frame(el + ua_l * (t * llen), uo_l, uf_l, r, r * 0.92, n=14, fold_ribs=4, fold_amp=0.025))
        b.add_loft(sleeve_rings, "Mat_TunicCloth", True, True, True)

        # v3: shoulder cap + seam band on BOTH arms (v2 had a pauldron only on the bow arm,
        # leaving the draw-arm shoulder a bare sleeve tube under the capelet).
        b.add_loft([
            ring_in_frame(sh + ua_u * (t * ulen), uo_u, uf_u, r, r * 0.94, n=14)
            for (t, r) in [(0.0, 0.068), (0.07, 0.074), (0.14, 0.070), (0.20, 0.062)]
        ], "Mat_LeatherDark" if side < 0 else "Mat_TunicCloth", True, True, True)
        b.add_loft([
            ring_in_frame(sh + ua_u * (t * ulen), uo_u, uf_u, r, r * 0.94, n=14)
            for (t, r) in [(0.24, 0.0605), (0.30, 0.0595)]
        ], "Mat_LeatherDark", True, False, False)
        band_c = sh + ua_u * (0.27 * ulen)
        b.add_rivet(band_c + uf_u * 0.058, uf_u, radius=0.0045)
        b.add_rivet(band_c + uo_u * 0.060, uo_u, radius=0.0045)

        if side == +1:
            # 3-Layer Boiled-Leather Pauldron + Riveted Archer's Forearm Bracer (Left Bow Arm)
            for k in range(3):
                t0 = -0.02 + k * 0.13
                t1 = t0 + 0.18
                lame_rings = [
                    ring_in_frame(sh + ua_u * ((t0 + (t1 - t0) * (j / 2.0)) * ulen), uo_u, uf_u,
                                  0.089 - k * 0.006 + j * 0.003, 0.085 - k * 0.005 + j * 0.002,
                                  n=11, ridge_out=0.007, arc_start=math.radians(-128), arc_end=math.radians(128), closed=False)
                    for j in range(3)
                ]
                b.add_loft(lame_rings, "Mat_LeatherDark" if k == 0 else "Mat_LeatherTan", closed_u=False, thickness=0.0048)
                for ri in (1, 4, 7):
                    pr = lame_rings[1][ri]
                    b.add_rivet(pr, pr - (sh + ua_u * ((t0 + t1) * 0.5 * ulen)), radius=0.0034)

            b.add_loft([
                ring_in_frame(el + ua_l * (t * llen), uo_l, uf_l, rx, ry, n=16, ridge_out=0.004)
                for (t, rx, ry) in [(0.24, 0.056, 0.053), (0.50, 0.052, 0.049), (0.82, 0.043, 0.040), (0.94, 0.040, 0.037)]
            ], "Mat_LeatherTan", True, True, True)
            for st_t, sr in [(0.34, 0.056), (0.58, 0.051), (0.82, 0.044)]:
                b.add_loft([
                    ring_in_frame(el + ua_l * ((st_t - 0.03) * llen), uo_l, uf_l, sr, sr * 0.96, n=14),
                    ring_in_frame(el + ua_l * ((st_t + 0.03) * llen), uo_l, uf_l, sr, sr * 0.96, n=14),
                ], "Mat_LeatherDark", True, False, False)
                b.add_rivet(el + ua_l * (st_t * llen) + uo_l * sr, uo_l, radius=0.0045)
        else:
            # Sleek Laced Leather Wrist Wrap (Right String-Drawing Arm)
            b.add_loft([
                ring_in_frame(el + ua_l * (t * llen), uo_l, uf_l, rx, ry, n=14)
                for (t, rx, ry) in [(0.56, 0.049, 0.046), (0.76, 0.044, 0.041), (0.94, 0.040, 0.037)]
            ], "Mat_LeatherDark", True, True, True)

        if side < 0 and right_glove:
            right_glove(b, wr, uo_l, uf_l, ua_l)
            continue

        # v3 gloves: flattened palm (front-back depth tapers toward the fingers),
        # tapered separated fingers with real fingertips. The bow hand (side +1)
        # curls around the grip; the draw hand stays relaxed. v2 fingers hooked
        # to 2.02 rad at the tips like claws, with no taper or fingertip rings.
        b.add_loft([
            ring_in_frame(wr + ua_l * d, uo_l, uf_l, rx, ry, n=12)
            for (d, rx, ry) in [(-0.040, 0.041, 0.038), (-0.012, 0.040, 0.034),
                                ( 0.022, 0.045, 0.028), ( 0.058, 0.046, 0.024), (0.082, 0.042, 0.020)]
        ], "Mat_LeatherDark", True, True, True)

        curl = (0.18, 0.72, 1.30, 1.78) if side > 0 else (0.10, 0.38, 0.66, 0.92)
        for fi, (foff, flen) in enumerate(zip((0.027, 0.009, -0.009, -0.027), (0.066, 0.074, 0.068, 0.056))):
            cur_p = wr + ua_l * 0.078 + uf_l * foff + uo_l * 0.004
            f_rings = []
            seg_l = flen / 3.0
            f_mat = "Mat_LeatherTan" if (side == -1 and fi < 3) else "Mat_LeatherDark"
            nrm_seg = uo_l
            for si_f, ang in enumerate(curl):
                dir_seg = vnorm(ua_l * math.cos(ang) - uo_l * math.sin(ang))
                nrm_seg = vnorm(ua_l * math.sin(ang) + uo_l * math.cos(ang))
                r_f = (0.0096, 0.0100, 0.0086, 0.0062)[si_f]
                f_rings.append(ring_in_frame(cur_p, nrm_seg, uf_l, r_f, r_f * 0.80, n=8))
                cur_p = cur_p + dir_seg * seg_l
            f_rings.append(ring_in_frame(cur_p, nrm_seg, uf_l, 0.0038, 0.0032, n=8))
            b.add_loft(f_rings, f_mat, True, True, True)

        # bow-hand thumb wraps close across the grip (short, low forward push);
        # in the first v3 render it stuck out like a flipper beside the bow.
        cur_p = wr + ua_l * (0.055 if side > 0 else 0.038) + uf_l * 0.036 - uo_l * 0.010
        th_rings = []
        th_angles = (0.20, 0.55, 0.90) if side > 0 else (0.25, 0.55, 0.85)
        th_fwd = 0.10 if side > 0 else 0.35
        th_seg = 0.018 if side > 0 else 0.022
        nrm_t = uf_l
        for si_t, ang in enumerate(th_angles):
            dir_t = vnorm(ua_l * math.cos(ang) + uf_l * th_fwd - uo_l * math.sin(ang))
            nrm_t = vnorm(dir_t.cross(uf_l))
            r_t = (0.0115, 0.0105, 0.0088)[si_t]
            th_rings.append(ring_in_frame(cur_p, nrm_t, uf_l, r_t, r_t * 0.85, n=8))
            cur_p = cur_p + dir_t * th_seg
        th_rings.append(ring_in_frame(cur_p, nrm_t, uf_l, 0.0055, 0.0048, n=8))
        b.add_loft(th_rings, "Mat_LeatherDark", True, True, True)

    if not build_legs:return hand_frames
    # --- 7. LEGS: FITTED ARCHER HOSE, LEATHER KNEE PADS & FOLD-OVER RANGER BOOTS ---
    for side in (-1, 1):
        hip = Vector((side * 0.095,  0.005, 0.905))
        knee = Vector((side * 0.110, -0.014, 0.500))
        ankle = Vector((side * 0.122,  0.015, 0.102))

        uo_t, uf_t, ua_t = limb_frame_sym(hip, knee, side)
        uo_s, uf_s, ua_s = limb_frame_sym(knee, ankle, side)
        tlen = (knee - hip).length
        slen = (ankle - knee).length

        b.add_loft([
            ring_in_frame(hip + ua_t * (t * tlen), uo_t, uf_t, rx, ry, n=16, fold_ribs=4, fold_amp=0.02)
            for (t, rx, ry) in [(0.0, 0.094, 0.096), (0.35, 0.088, 0.090), (0.72, 0.073, 0.075), (1.03, 0.061, 0.064)]
        ], "Mat_Trousers", True, True, True)

        u_k = vnorm(ua_t + ua_s)
        uo_k = vnorm(uo_t + uo_s)
        uf_k = vnorm(uf_t + uf_s)
        b.add_loft([
            ring_in_frame(knee + u_k * dz, uo_k, uf_k, rx, ry, n=11, ridge_fwd=r_fwd,
                          arc_start=math.radians(-10), arc_end=math.radians(170), closed=False)
            for (dz, rx, ry, r_fwd) in [(-0.048, 0.060, 0.060, 0.004), (-0.014, 0.064, 0.065, 0.009),
                                        ( 0.014, 0.064, 0.065, 0.009), ( 0.048, 0.058, 0.058, 0.004)]
        ], "Mat_LeatherTan", closed_u=False, thickness=0.005)
        b.add_loft([
            ring_in_frame(knee - u_k * 0.014, uo_k, uf_k, 0.068, 0.068, n=14),
            ring_in_frame(knee + u_k * 0.014, uo_k, uf_k, 0.068, 0.068, n=14),
        ], "Mat_LeatherDark", True, False, False)

        # Tall Snug Ranger Boots + Flared Fold-Over Suede Cuff + Ankle Straps
        b.add_loft([
            ring_in_frame(knee + ua_s * (t * slen), uo_s, uf_s, rx, ry, n=16, ridge_fwd=0.004, calf_back=cb)
            for (t, rx, ry, cb) in [
                (0.10, 0.063, 0.064, 0.006), (0.28, 0.067, 0.067, 0.022), (0.50, 0.062, 0.062, 0.020),
                (0.76, 0.049, 0.052, 0.008), (0.94, 0.045, 0.049, 0.004), (1.00, 0.049, 0.053, 0.003),
            ]
        ], "Mat_LeatherDark", True, False, False)

        b.add_loft([
            ring_in_frame(knee + ua_s * (0.09 * slen), uo_s, uf_s, 0.063, 0.064, n=16, calf_back=0.005),
            ring_in_frame(knee + ua_s * (0.10 * slen), uo_s, uf_s, 0.073, 0.075, n=16, calf_back=0.008),
            ring_in_frame(knee + ua_s * (0.24 * slen), uo_s, uf_s, 0.079, 0.080, n=16, calf_back=0.024),
            ring_in_frame(knee + ua_s * (0.31 * slen), uo_s, uf_s, 0.074, 0.075, n=16, calf_back=0.022),
            ring_in_frame(knee + ua_s * (0.30 * slen), uo_s, uf_s, 0.068, 0.069, n=16, calf_back=0.020),
        ], "Mat_LeatherTan", True, False, False)

        for st_t, sr in [(0.62, 0.059), (0.84, 0.049)]:
            b.add_loft([
                ring_in_frame(knee + ua_s * ((st_t - 0.025) * slen), uo_s, uf_s, sr, sr * 1.03, n=14),
                ring_in_frame(knee + ua_s * ((st_t + 0.025) * slen), uo_s, uf_s, sr, sr * 1.03, n=14),
            ], "Mat_LeatherTan", True, False, False)

        # Agile Soft-Leather Ranger Boot Foot on Z=0.000
        toe_ang = side * math.radians(9.0)
        f_dir = Vector((math.sin(toe_ang), -math.cos(toe_ang), 0.0))
        s_dir = Vector((math.cos(toe_ang),  math.sin(toe_ang), 0.0))
        z_dir = Vector((0.0, 0.0, 1.0))
        foot_base = Vector((ankle.x, ankle.y, 0.0))

        boot_rings = []
        # v2: narrower last + an extra toe ring, so the foot tapers instead of ending in a wedge block
        for (fp, hw, hh) in [(-0.060, 0.036, 0.068), (-0.018, 0.045, 0.096), (0.046, 0.045, 0.068),
                             ( 0.115, 0.047, 0.044), ( 0.165, 0.040, 0.032), ( 0.200, 0.028, 0.022), (0.222, 0.012, 0.010)]:
            cf = foot_base + f_dir * fp
            boot_rings.append([
                cf - s_dir * hw,
                cf - s_dir * (hw * 1.05) + z_dir * 0.015,
                cf - s_dir * (hw * 0.84) + z_dir * (hh * 0.72),
                cf + z_dir * hh,
                cf + s_dir * (hw * 0.84) + z_dir * (hh * 0.72),
                cf + s_dir * (hw * 1.05) + z_dir * 0.015,
                cf + s_dir * hw,
            ])
        b.add_loft(boot_rings, "Mat_LeatherDark", True, True, True)

    return hand_frames


def build_longbow(mats, col, hand_frames, parent_obj):
    """Separate Authentic Yew War Longbow / Subtle Recurve (~1.58m tip-to-tip).
    Pivot origin sits right inside the left hand grip for Unity LeftHand Bone attachment.
    """
    _, wr_l, uo_l, uf_l, ua_l = hand_frames[+1]
    grip_center = wr_l + ua_l * 0.076 - uo_l * 0.014 + uf_l * 0.012
    bow_up = vnorm(Vector((0.17, 0.09, 0.982)))  # v2: a touch more cant so the limb curve reads in 3/4 view
    ref_fwd = Vector((0.46, -0.888, 0.0))
    bow_fwd = vnorm(ref_fwd - bow_up * ref_fwd.dot(bow_up))
    bow_side = vnorm(bow_up.cross(bow_fwd))

    b = MeshBuilder("Archer_Bow", mats, origin=grip_center)

    # 1. Curved Tapered D-Section Yew Limbs
    n_seg = 29
    limb_rings = []
    nock_tips = []
    for j in range(n_seg):
        u = (j / (n_seg - 1)) * 2.0 - 1.0
        au = abs(u)
        s = u * 0.74 + 0.035
        bend_back = -0.245 * (au ** 2.15) + 0.032 * (max(0.0, au - 0.78) / 0.22) ** 2.0
        w_limb = 0.020 * (1.0 - 0.56 * (au ** 1.3))
        d_limb = 0.017 * (1.0 - 0.54 * (au ** 1.3))
        c = grip_center + bow_up * s + bow_fwd * bend_back
        if j in (0, n_seg - 1):
            nock_tips.append(c)
        limb_rings.append(ring_in_frame(c, bow_side, bow_fwd, w_limb, d_limb, n=12, ridge_fwd=-0.002))
    b.add_loft(limb_rings, "Mat_YewWood", True, True, True)

    # 2. Wrapped Dark Leather Grip + Brass Collars
    b.add_loft([
        ring_in_frame(grip_center + bow_up * s, bow_side, bow_fwd, rx, ry, n=12)
        for (s, rx, ry) in [(-0.088, 0.0215, 0.0195), (-0.050, 0.0225, 0.0205),
                            ( 0.000, 0.0235, 0.0215), ( 0.050, 0.0225, 0.0205), (0.088, 0.0215, 0.0195)]
    ], "Mat_LeatherDark", True, True, True)
    for sc in (-0.092, 0.092):
        b.add_loft([
            ring_in_frame(grip_center + bow_up * (sc - 0.007), bow_side, bow_fwd, 0.0225, 0.0205, n=12),
            ring_in_frame(grip_center + bow_up * (sc + 0.007), bow_side, bow_fwd, 0.0225, 0.0205, n=12),
        ], "Mat_Brass", True, True, True)

    # 3. Carved Cattle-Horn Bowstring Nocks
    for sgn, tip_c in zip((-1, 1), nock_tips):
        tip_dir = vnorm(bow_up * sgn - bow_fwd * 0.42)
        t_u = bow_side
        t_v = vnorm(tip_dir.cross(t_u))
        b.add_loft([
            ring_in_frame(tip_c - tip_dir * 0.018, t_u, t_v, 0.0105, 0.0095, n=8),
            ring_in_frame(tip_c + tip_dir * 0.005, t_u, t_v, 0.0095, 0.0088, n=8),
            ring_in_frame(tip_c + tip_dir * 0.015, t_u, t_v, 0.0072, 0.0068, n=8),
            ring_in_frame(tip_c + tip_dir * 0.036, t_u, t_v, 0.0080, 0.0075, n=8),
            ring_in_frame(tip_c + tip_dir * 0.056, t_u, t_v, 0.0020, 0.0020, n=8),
        ], "Mat_BoneHorn", True, True, True)

    # 4. Taut Braided Bowstring + Center Nocking Serving Wrap
    s_bot = nock_tips[0] - bow_fwd * 0.008
    s_top = nock_tips[1] - bow_fwd * 0.008
    str_ax = vnorm(s_top - s_bot)
    str_u = bow_side
    str_v = vnorm(str_ax.cross(str_u))
    b.add_loft([
        ring_in_frame(s_bot, str_u, str_v, 0.0020, 0.0020, n=6),
        ring_in_frame(s_bot.lerp(s_top, 0.45), str_u, str_v, 0.0020, 0.0020, n=6),
        ring_in_frame(s_bot.lerp(s_top, 0.55), str_u, str_v, 0.0020, 0.0020, n=6),
        ring_in_frame(s_top, str_u, str_v, 0.0020, 0.0020, n=6),
    ], "Mat_Bowstring", True, True, True)
    b.add_loft([
        ring_in_frame(s_bot.lerp(s_top, 0.44), str_u, str_v, 0.0032, 0.0032, n=6),
        ring_in_frame(s_bot.lerp(s_top, 0.56), str_u, str_v, 0.0032, 0.0032, n=6),
    ], "Mat_LeatherDark", True, True, True)

    bow_obj = b.finalize(col, auto_smooth_deg=35.0)
    bow_obj.parent = parent_obj
    return bow_obj


def build_quiver(mats, col, parent_obj):
    """Separate Back-Mounted Stitched Leather Quiver + 9 Varied Fletched Arrows."""
    q_bot = Vector(( 0.085, 0.172, 0.995))
    q_top = Vector((-0.118, 0.178, 1.465))
    q_ax = vnorm(q_top - q_bot)
    q_nrm = vnorm(Vector((0.0, 1.0, 0.0)) - q_ax * Vector((0.0, 1.0, 0.0)).dot(q_ax))
    q_lat = vnorm(q_ax.cross(q_nrm))
    q_mid = (q_bot + q_top) * 0.5
    q_len = (q_top - q_bot).length

    b = MeshBuilder("Archer_Quiver", mats, origin=q_mid)

    b.add_loft([
        ring_in_frame(q_bot + q_ax * (t * q_len), q_lat, q_nrm, rx, ry, n=16)
        for (t, rx, ry) in [
            (0.00, 0.040, 0.030), (0.08, 0.048, 0.036), (0.45, 0.056, 0.042),
            (0.85, 0.064, 0.048), (0.96, 0.068, 0.052), (1.00, 0.074, 0.056),
            (0.98, 0.062, 0.046), (0.84, 0.055, 0.040),
        ]
    ], "Mat_LeatherTan", True, True, False)

    b.add_loft([
        ring_in_frame(q_bot + q_ax * (0.86 * q_len), q_lat, q_nrm, 0.067, 0.051, n=16),
        ring_in_frame(q_bot + q_ax * (0.98 * q_len), q_lat, q_nrm, 0.072, 0.055, n=16),
    ], "Mat_LeatherDark", True, False, False)
    b.add_loft([
        ring_in_frame(q_bot - q_ax * 0.010, q_lat, q_nrm, 0.036, 0.026, n=16),
        ring_in_frame(q_bot + q_ax * 0.055, q_lat, q_nrm, 0.049, 0.037, n=16),
    ], "Mat_LeatherDark", True, True, False)
    for bt, rx, ry in [(0.30, 0.056, 0.042), (0.68, 0.063, 0.047)]:
        b.add_loft([
            ring_in_frame(q_bot + q_ax * ((bt - 0.025) * q_len), q_lat, q_nrm, rx, ry, n=16),
            ring_in_frame(q_bot + q_ax * ((bt + 0.025) * q_len), q_lat, q_nrm, rx, ry, n=16),
        ], "Mat_Brass", True, False, False)

    arrow_layout = [
        ( 0.000,  0.000, 0.255,  0.00,  0.00), ( 0.028,  0.010, 0.240,  0.06,  0.04),
        (-0.028,  0.012, 0.245, -0.06,  0.04), ( 0.036, -0.012, 0.228,  0.08, -0.03),
        (-0.036, -0.010, 0.232, -0.08, -0.03), ( 0.014,  0.022, 0.262,  0.03,  0.07),
        (-0.015,  0.020, 0.252, -0.03,  0.06), ( 0.015, -0.020, 0.222,  0.04, -0.05),
        (-0.014, -0.019, 0.236, -0.04, -0.05),
    ]
    for (ol, on, hout, tl, tn) in arrow_layout:
        a_dir_down = vnorm(-q_ax + q_lat * (-tl) + q_nrm * (-tn))
        nock_p = q_top + q_lat * ol + q_nrm * on + q_ax * hout
        b.add_arrow_geometry(nock_p, a_dir_down, length=0.45, include_head=False, fletch_len=0.105)

    quiver_obj = b.finalize(col, auto_smooth_deg=35.0)
    quiver_obj.parent = parent_obj
    return quiver_obj


def build_ready_arrow(mats, col, hand_frames, parent_obj):
    """Separate War Arrow gripped in Right Hand (also usable as your Unity Projectile Prefab)."""
    _, wr_r, uo_r, uf_r, ua_r = hand_frames[-1]
    grip_r = wr_r + ua_r * 0.074 - uo_r * 0.020
    # v2: carry the arrow pointing forward from the right hand. v1 mixed in too much
    # forearm axis (ua), spearing the shaft diagonally down-forward across the body.
    arr_dir = vnorm(uf_r * 1.0 + ua_r * 0.18)
    nock_pos = grip_r - arr_dir * 0.14

    b = MeshBuilder("Archer_Arrow", mats, origin=grip_r)
    b.add_arrow_geometry(nock_pos, arr_dir, length=0.78, include_head=True, fletch_len=0.115)

    arrow_obj = b.finalize(col, auto_smooth_deg=26.0)
    arrow_obj.parent = parent_obj
    return arrow_obj


# ------------------------------------------------------------------------------
# 5. STUDIO LIGHTING & EXECUTION
# ------------------------------------------------------------------------------

def setup_studio_lighting(col):
    lights = [
        ("Key_Light",  "AREA", ( 2.2, -2.5, 2.8), (1.05, 0.0,  0.72), 240.0, (1.0, 0.95, 0.88), 2.0),
        ("Fill_Light", "AREA", (-2.4, -1.8, 1.8), (1.20, 0.0, -0.95),  95.0, (0.76, 0.88, 1.0), 2.5),
        ("Rim_Light",  "AREA", ( 0.0,  2.4, 2.5), (-1.15, 0.0, 0.0),  190.0, (0.95, 0.98, 1.0), 1.8),
    ]
    for name, ltype, loc, rot, energy, color, size in lights:
        ldata = bpy.data.lights.new(name=name, type=ltype)
        ldata.energy = energy
        ldata.color = color
        if hasattr(ldata, "size"):
            ldata.size = size
        lobj = bpy.data.objects.new(name=name, object_data=ldata)
        lobj.location = loc
        lobj.rotation_euler = rot
        col.objects.link(lobj)


def count_tris(obj):
    return sum(max(1, len(p.vertices) - 2) for p in obj.data.polygons)


def main():
    if CLEAR_SCENE:
        for obj in list(bpy.data.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        for mesh in list(bpy.data.meshes):
            bpy.data.meshes.remove(mesh)
        for mat in list(bpy.data.materials):
            bpy.data.materials.remove(mat)
        for lgt in list(bpy.data.lights):
            bpy.data.lights.remove(lgt)
        for c in list(bpy.data.collections):
            if c.name.startswith(("Archer_Collection", "Studio_Lights")):
                bpy.data.collections.remove(c)

    col = bpy.data.collections.new("Archer_Collection")
    bpy.context.scene.collection.children.link(col)

    mats = build_materials()
    body_obj, hand_frames = build_archer_body(mats, col)
    bow_obj = build_longbow(mats, col, hand_frames, body_obj)
    quiver_obj = build_quiver(mats, col, body_obj)
    arrow_obj = build_ready_arrow(mats, col, hand_frames, body_obj)

    if ADD_STUDIO_LIGHTING:
        light_col = bpy.data.collections.new("Studio_Lights")
        bpy.context.scene.collection.children.link(light_col)
        setup_studio_lighting(light_col)

    objs = [body_obj, bow_obj, quiver_obj, arrow_obj]
    total_tris = 0
    total_polys = 0
    print("\n================ ARCHER GENERATION REPORT ================")
    for o in objs:
        t = count_tris(o)
        p = len(o.data.polygons)
        total_tris += t
        total_polys += p
        print(f"  {o.name:16s} : {p:5,d} polygons | {t:6,d} triangles | {len(o.data.materials)} mats")
    print("----------------------------------------------------------")
    print(f"  {'TOTAL':16s} : {total_polys:5,d} polygons | {total_tris:6,d} triangles")
    print("==========================================================\n")

    if EXPORT_FBX_PATH:
        bpy.ops.object.select_all(action='DESELECT')
        for o in objs:
            o.select_set(True)
        bpy.context.view_layer.objects.active = body_obj
        bpy.ops.export_scene.fbx(
            filepath=EXPORT_FBX_PATH,
            use_selection=True,
            apply_scale_options='FBX_SCALE_UNITS',
            axis_forward='-Z',
            axis_up='Y',
            mesh_smooth_type='FACE',
        )
        print(f"Exported Unity FBX -> {EXPORT_FBX_PATH}")


if __name__ == "__main__":
    main()