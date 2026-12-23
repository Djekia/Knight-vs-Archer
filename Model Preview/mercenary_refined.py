import bpy
import bmesh
import math
from mathutils import Vector

# ==============================================================================
# PROCEDURAL 15TH-CENTURY MERCENARY & POLLAXE GENERATOR (BLENDER 3.6 / 4.x / 5.x)
# Refined ankles and hands. The runtime report records the new mesh counts.
# Scale: 1 unit = 1 meter (~1.84m tall), facing -Y (exports cleanly to Unity +Z)
# ==============================================================================

CLEAR_SCENE = True             # Clear existing scene objects before generating
ADD_STUDIO_LIGHTING = True     # Add warm/cool 3-point preview lighting
ADD_HELMET_FEATHER = True      # Sweeping mercenary side feather in brass pipe
EXPORT_FBX_PATH = ""           # Optional e.g. r"C:\Game\Assets\Models\Mercenary.fbx"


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
               quilt_ribs=0, quilt_amp=0.0, v_drop_fwd=0.0, pitch=0.0):
    """Cross-section ring around Z axis. sin(th) > 0 is FRONT (-Y)."""
    pts = []
    cp, sp = math.cos(pitch), math.sin(pitch)
    for i in range(n):
        th = 2.0 * math.pi * i / n
        co, si = math.cos(th), math.sin(th)
        r_q = 1.0
        if quilt_ribs > 0 and quilt_amp > 0.0:
            r_q = 1.0 + quilt_amp * abs(math.sin(th * quilt_ribs * 0.5))
        x = rx * r_q * co
        f = ry * r_q * si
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
                  quilt_ribs=0, quilt_amp=0.0,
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
        r_q = 1.0 + (quilt_amp * abs(math.sin(th * quilt_ribs * 0.5)) if quilt_ribs > 0 else 0.0)
        x = rx * r_q * co
        f = ry * r_q * si
        if si > 0.0 and ridge_fwd > 0.0:
            f += ridge_fwd * (si ** 3)
        if co > 0.0 and ridge_out > 0.0:
            x += ridge_out * (co ** 3)
        if si < 0.0 and calf_back > 0.0:
            f -= calf_back * ((-si) ** 2)
        pts.append(c + u_out * x + u_fwd * f)
    return pts


# ------------------------------------------------------------------------------
# 2. WEATHERED MERCENARY PBR MATERIAL LIBRARY (Blender 3.6 / 4.x / 5.x Safe)
# ------------------------------------------------------------------------------

def build_materials():
    mats = {}

    def make_mat(name, base_color, metallic=0.0, roughness=0.5,
                 noise_scale=28.0, rough_var=0.08, bump_strength=0.06,
                 use_voronoi=False, voronoi_scale=200.0):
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
            bsdf.inputs["Specular IOR Level"].default_value = 0.52
        elif "Specular" in bsdf.inputs:
            bsdf.inputs["Specular"].default_value = 0.52

        if bump_strength > 0.0 or rough_var > 0.0:
            tex_coord = nodes.new("ShaderNodeTexCoord")
            bump = nodes.new("ShaderNodeBump")
            bump.inputs["Strength"].default_value = bump_strength
            bump.inputs["Distance"].default_value = 0.005

            if use_voronoi:
                vor = nodes.new("ShaderNodeTexVoronoi")
                vor.inputs["Scale"].default_value = voronoi_scale
                links.new(tex_coord.outputs["Object"], vor.inputs["Vector"])
                links.new(vor.outputs["Distance"], bump.inputs["Height"])
            else:
                noise = nodes.new("ShaderNodeTexNoise")
                noise.inputs["Scale"].default_value = noise_scale
                noise.inputs["Detail"].default_value = 7.0
                noise.inputs["Roughness"].default_value = 0.65
                links.new(tex_coord.outputs["Object"], noise.inputs["Vector"])
                links.new(noise.outputs["Fac"], bump.inputs["Height"])

                if rough_var > 0.0:
                    mr = nodes.new("ShaderNodeMapRange")
                    mr.inputs["From Min"].default_value = 0.25
                    mr.inputs["From Max"].default_value = 0.75
                    mr.inputs["To Min"].default_value = max(0.06, roughness - rough_var)
                    mr.inputs["To Max"].default_value = min(0.98, roughness + rough_var)
                    links.new(noise.outputs["Fac"], mr.inputs["Value"])
                    links.new(mr.outputs["Result"], bsdf.inputs["Roughness"])

            if bump_strength > 0.0:
                links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])

        mats[name] = mat

    make_mat("Mat_WornSteel",       (0.36, 0.38, 0.41), metallic=0.92, roughness=0.35, noise_scale=30.0, rough_var=0.11, bump_strength=0.06)
    make_mat("Mat_BrightEdgeSteel", (0.66, 0.69, 0.73), metallic=0.97, roughness=0.18, noise_scale=48.0, rough_var=0.05, bump_strength=0.02)
    make_mat("Mat_DarkIron",        (0.18, 0.19, 0.21), metallic=0.88, roughness=0.44, noise_scale=36.0, rough_var=0.10, bump_strength=0.08)
    make_mat("Mat_Chainmail",       (0.14, 0.15, 0.17), metallic=0.85, roughness=0.47, bump_strength=0.24, rough_var=0.0, use_voronoi=True, voronoi_scale=220.0)
    make_mat("Mat_BrassAged",       (0.66, 0.48, 0.18), metallic=0.91, roughness=0.34, noise_scale=32.0, rough_var=0.08, bump_strength=0.04)
    make_mat("Mat_BrigandineCloth", (0.11, 0.16, 0.11), metallic=0.00, roughness=0.82, noise_scale=75.0, rough_var=0.08, bump_strength=0.10)
    make_mat("Mat_Gambeson",        (0.34, 0.27, 0.19), metallic=0.00, roughness=0.86, noise_scale=85.0, rough_var=0.07, bump_strength=0.11)
    make_mat("Mat_Trousers",        (0.15, 0.12, 0.12), metallic=0.00, roughness=0.85, noise_scale=80.0, rough_var=0.06, bump_strength=0.09)
    make_mat("Mat_LeatherWorn",     (0.17, 0.085, 0.042), metallic=0.00, roughness=0.58, noise_scale=52.0, rough_var=0.11, bump_strength=0.11)
    make_mat("Mat_LeatherDark",     (0.08, 0.048, 0.032), metallic=0.00, roughness=0.64, noise_scale=58.0, rough_var=0.09, bump_strength=0.10)
    make_mat("Mat_FurPelt",         (0.14, 0.105, 0.082), metallic=0.00, roughness=0.93, noise_scale=110.0, rough_var=0.05, bump_strength=0.24)
    make_mat("Mat_AshWood",         (0.24, 0.15, 0.082), metallic=0.00, roughness=0.62, noise_scale=40.0, rough_var=0.10, bump_strength=0.12)
    make_mat("Mat_Feather",         (0.58, 0.15, 0.07), metallic=0.00, roughness=0.76, noise_scale=100.0, rough_var=0.06, bump_strength=0.08)
    make_mat("Mat_VoidDark",        (0.01, 0.01, 0.012), metallic=0.00, roughness=1.00, rough_var=0.0, bump_strength=0.0)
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

    def add_rivet(self, pos, normal, mat_name="Mat_BrassAged", radius=0.0044, height=0.0030, segs=6):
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

    def finalize(self, collection, auto_smooth_deg=35.0):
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
# 4. MERCENARY BODY, ARMOR, GEAR & POLLAXE BUILDERS
# ------------------------------------------------------------------------------


def finger_tube(b, centers, radial, width_ref, radii, armored, tip_trim=0.0):
    """A tapered glove finger with a continuous lining and overlapping dorsal scales."""
    skin = []
    axes = []
    for i, (c, r) in enumerate(zip(centers, radii)):
        direction = vnorm(centers[min(i+1,len(centers)-1)]-centers[max(0,i-1)])
        span = vnorm(width_ref-direction*width_ref.dot(direction))
        normal = radial[i]-direction*radial[i].dot(direction)-span*radial[i].dot(span)
        normal = vnorm(normal) if normal.length>.001 else vnorm(span.cross(direction))
        axes.append((normal,span,direction))
        skin.append(ring_in_frame(c,normal,span,r,r*.90,n=10))
    b.add_loft(skin,"Mat_LeatherDark",True,True,True)
    if not armored:
        return
    for i in range(len(centers)-2):
        c, d = centers[i],centers[i+1]
        n,s,a = axes[i]
        nn,ss,aa = axes[i+1]
        span = (d-c).length
        material = "Mat_WornSteel" if i<2 else "Mat_DarkIron"
        pad = .0024 + (tip_trim if i==0 else 0)
        rs, re = radii[i]+pad, radii[i+1]+pad
        shell=[]
        for p,rad,across,r in ((c-a*span*.09,n,s,rs*.98),
                                (c.lerp(d,.36),vnorm(n+nn),vnorm(s+ss),max(rs,re)*1.055),
                                (d+aa*span*.075,nn,ss,re*.98)):
            shell.append(ring_in_frame(p,rad,across,r,r*.86,n=7,
                         arc_start=math.radians(-78),arc_end=math.radians(78),closed=False))
        b.add_loft(shell, material, closed_u=False, thickness=.00165)
        if i==0:
            b.add_rivet(c.lerp(d,.38)+vnorm(n+nn)*(rs*1.04),vnorm(n+nn),
                        mat_name="Mat_DarkIron",radius=.0024,height=.0021,segs=7)


def sculpt_gauntlet(b, side, wr, ua, uo, uf):
    """Asymmetric articulated gloves in the original forearm frames."""
    cuff = [ring_in_frame(wr+ua*d,uo,uf,x,y,n=16,ridge_out=.004)
            for d,x,y in ((-.057,.044,.043),(-.034,.047,.044),(-.008,.040,.039),(.016,.036,.036))]
    b.add_loft(cuff,"Mat_LeatherDark",True,True,False)
    for z,wx,wy in ((-.033,.048,.045),(-.028,.048,.044)):
        # Rolled cuff piping where the gauntlet overlaps the vambrace.
        b.add_loft([ring_in_frame(wr+ua*(z-.003),uo,uf,wx,wy,n=16),
                    ring_in_frame(wr+ua*(z+.003),uo,uf,wx*.985,wy*.991,n=16)],
                    "Mat_DarkIron",True,False,False)
    if side<0:
        # Match the actual pollaxe handle line, including its lean.
        grip=wr+ua*.078-uo*.022
        shaft=vnorm(grip-Vector((-.380,-.140,.040)))
        out=vnorm(uo-shaft*uo.dot(shaft))
        around=vnorm(shaft.cross(out))
        if around.dot(uf)<0:
            around=-around
        bridge=[(wr-ua*.019,uo,uf,.034,.037),(wr+ua*.017,uo,uf,.030,.035),
                (wr+ua*.041-uo*.006,vnorm(uo+out),vnorm(uf+shaft),.028,.036),
                (grip+out*.031-around*.012,out,shaft,.022,.040),
                (grip+out*.032+around*.009,out,shaft,.022,.040),
                (grip+out*.032+around*.020,out,shaft,.019,.034)]
        b.add_loft([ring_in_frame(c,n,w,rx,ry,n=16) for c,n,w,rx,ry in bridge],
                   "Mat_LeatherDark",True,True,True)
        dorsal=[ring_in_frame(c+out*.001,n,w,rx+.0015,ry+.003,n=10,
                arc_start=math.radians(-73),arc_end=math.radians(73),closed=False)
                for c,n,w,rx,ry in bridge[1:5]]
        b.add_loft(dorsal,"Mat_WornSteel",closed_u=False,thickness=.0031)
        for index,(z,last) in enumerate(zip((.029,.009,-.011,-.029),(2.36,2.62,2.56,2.26))):
            angles=(.45,.83,1.34,1.89,last,last+.16)
            depths=(.031,.029,.028,.028,.027,.025)
            normals=[out*math.cos(a)+around*math.sin(a) for a in angles]
            p=[grip+shaft*(z-index*.0004)+(n*r) for n,r in zip(normals,depths)]
            radii=[.0100,.0102,.0096,.0088,.0076,.0043]
            if index==3:radii=[r*.89 for r in radii]
            finger_tube(b,p,normals,shaft,radii,True)
        a=(.16,-.36,-.86,-1.30,-1.62,-1.74)
        ns=[out*math.cos(x)+around*math.sin(x) for x in a]
        p=[grip+shaft*z+n*r for z,n,r in zip((.036,.047,.054,.052,.045,.039),ns,(.043,.038,.033,.030,.028,.026))]
        finger_tube(b,p,ns,shaft,(.0117,.0121,.0115,.0103,.0091,.0055),True)
        return

    palm=[(0,.033,.036),(.025,.030,.036),(.054,.032,.039),(.077,.027,.038),(.091,.020,.034)]
    b.add_loft([ring_in_frame(wr+ua*d-uo*.007,uo,uf,rx,ry,n=16,ridge_out=.004)
                for d,rx,ry in palm],"Mat_LeatherDark",True,False,True)
    for start,end in ((.003,.034),(.029,.064),(.059,.086)):
        b.add_loft([ring_in_frame(wr+ua*d-uo*.003,uo,uf,rx,ry,n=11,
                    arc_start=math.radians(-78),arc_end=math.radians(78),closed=False)
                    for d,rx,ry in ((start,.033,.038),((start+end)/2,.037,.041),(end,.030,.039))],
                   "Mat_WornSteel",closed_u=False,thickness=.0034)
    for i,(spread,length) in enumerate(zip((.028,.009,-.010,-.028),(.068,.075,.070,.056))):
        root = wr+ua*(.077-.002*i)-uo*.006+uf*spread
        step = length/5.0
        centers=[root]
        normals=[]
        for j,k in enumerate((.025,.11,.34,.61,.91,1.14)):
            angle=k+(.035*i if j>0 else 0)
            normals.append(vnorm(uo*math.cos(angle)+ua*math.sin(angle)))
            if j<5:
                centers.append(centers[-1]+ua*(step*math.cos(angle))-uo*(step*math.sin(angle))
                              +uf*(spread*.056))
        scale=1 if i<3 else .88
        finger_tube(b,centers,normals,uf,tuple(r*scale for r in
                    (.0103,.0106,.0098,.0091,.0078,.0043)),True, .0002)
    thumb=[wr+ua*a+uf*f-uo*x
           for a,f,x in ((.027,.024,.008),(.040,.043,.009),(.054,.050,.013),
                         (.067,.050,.022),(.078,.043,.026),(.083,.038,.029))]
    finger_tube(b,thumb,[uo]*len(thumb),uf,(.0126,.0128,.0117,.0101,.0088,.0052),True)


def sculpt_boot(b,side,knee,ankle,uo_s,uf_s,ua_s,slen):
    """One leather shell sweeps from the calf through the ankle into the toe."""
    toe_ang=side*math.radians(9)
    forward=Vector((math.sin(toe_ang),-math.cos(toe_ang),0))
    across=Vector((math.cos(toe_ang),math.sin(toe_ang),0))
    up=Vector((0,0,1))
    origin=Vector((ankle.x,ankle.y,0))
    rings=[]
    for t,rx,ry,calf in ((.08,.073,.073,.006),(.14,.068,.068,.012),(.34,.071,.071,.025),
                         (.62,.058,.059,.013),(.81,.049,.053,.007),(.90,.049,.052,.006)):
        ctr=knee+ua_s*t*slen
        rings.append(ring_in_frame(ctr,across,forward,rx,ry,n=20,calf_back=calf))
    for f,z,rx,ry,rotation in ((-.005,.126,.048,.053,10),(-.008,.096,.048,.054,25),
                               (.018,.069,.051,.049,50),(.051,.048,.056,.042,74),
                               (.089,.041,.057,.034,90),(.130,.034,.053,.027,90),
                               (.177,.027,.042,.020,90),(.207,.024,.025,.015,90),
                               (.217,.022,.009,.010,90)):
        angle=math.radians(rotation)
        rise=forward*math.cos(angle)+up*math.sin(angle)
        ctr=origin+forward*f+up*z
        ring=[]
        for i in range(20):
            a=i*math.tau/20
            p=ctr+across*(rx*math.cos(a))+rise*(ry*math.sin(a))
            p.z=max(.0175,p.z)
            ring.append(p)
        rings.append(ring)
    b.add_loft(rings,"Mat_LeatherWorn",True,True,True)

    # Half-greave ends above the ankle lames; the underlying boot is continuous.
    b.add_loft([
        ring_in_frame(knee+ua_s*t*slen,uo_s,uf_s,rx,ry,n=14,ridge_fwd=.014,
                      arc_start=math.radians(13),arc_end=math.radians(167),closed=False)
        for t,rx,ry in ((.14,.074,.075),(.39,.073,.074),(.72,.058,.059),(.88,.052,.055),(.937,.051,.056))
    ],"Mat_WornSteel",closed_u=False,thickness=.0042)
    for t,sr in ((.26,.075),(.78,.057)):
        cback=.020 if t<.5 else .005
        b.add_loft([ring_in_frame(knee+ua_s*s*slen,uo_s,uf_s,sr,sr*1.04,n=18,calf_back=cback)
                    for s in (t-.021,t+.021)],"Mat_LeatherDark",True,False,False)
        buckle=knee+ua_s*t*slen+uo_s*(sr+.004)+uf_s*.004
        b.add_box_bar(buckle-ua_s*.019,buckle+ua_s*.019,uo_s,.023,.005,"Mat_DarkIron")
        b.add_box_bar(buckle-uf_s*.010,buckle+uf_s*.010,uo_s,.004,.007,"Mat_BrassAged")
        for dt in (-.021,.021):
            b.add_rivet(buckle+ua_s*dt+uo_s*.003,uo_s,mat_name="Mat_BrassAged",radius=.0031,height=.0018)

    # Narrow flutes and brass-edged collars follow the existing greave surface.
    def greave(t,rx,ry,lo,hi,n):
        return ring_in_frame(knee+ua_s*t*slen,uo_s,uf_s,rx,ry,n=n,ridge_fwd=.014,
                             arc_start=math.radians(lo),arc_end=math.radians(hi),closed=False)
    for t,rx,ry in ((.155,.074,.075),(.845,.054,.056)):
        b.add_loft([greave(t+dt,rx+.002,ry+.002,14,166,20) for dt in (-.008,.008)],
                   "Mat_BrassAged",False,thickness=.002)
    for angle in (65,115):
        b.add_loft([greave(t,x+.002,y+.002,angle-2.5,angle+2.5,4)
                    for t,x,y in ((.18,.074,.075),(.39,.073,.074),(.72,.058,.059),(.83,.054,.057))],
                   "Mat_BrightEdgeSteel",False,thickness=.0018)

    # Shingled ankle and instep plates follow the curve of the leather boot.
    lames=[
        ((.012,.146,.053),(.038,.137,.055),(.063,.115,.055)),
        ((.044,.132,.055),(.065,.113,.057),(.088,.087,.057)),
        ((.075,.104,.057),(.092,.092,.059),(.116,.072,.056)),
        ((.103,.084,.057),(.122,.071,.057),(.146,.056,.053)),
        ((.134,.066,.054),(.155,.057,.052),(.173,.047,.047)),
    ]
    for i,rows in enumerate(lames):
        plates=[]
        for fp,top,w in rows:
            ring=[]
            for j in range(13):
                th=math.radians(-5)+math.radians(190)*j/12
                s=math.sin(th)
                edge=math.cos(th)
                # The ankle plate sides rise toward the joint, the sabaton sides
                # reach down around the welt at the toe.
                base=max(.021,top-(.038 if i==0 else .042))
                z=base+(top-base)*max(0,s)**.88
                ridge=.0045*max(0,s)**5*(1-i*.13)
                p=origin+forward*(fp-.009*edge*edge)+across*w*edge+up*(z+ridge)
                ring.append(p)
            plates.append(ring)
        b.add_loft(plates,"Mat_WornSteel",closed_u=False,thickness=.0035)
        # A narrow turned edge casts a visible seam between lames.
        rim=[plates[-1], [p+forward*.002-up*.002 for p in plates[-1]]]
        b.add_loft(rim,"Mat_DarkIron",closed_u=False,thickness=.0016)
        if i in (1,3):
            b.add_loft([[p+up*.002-forward*d for p in plates[-1][2:11]] for d in (.001,.005)],
                       "Mat_BrightEdgeSteel",False,thickness=.0016)
        if i<4:
            for j,sign in ((2,1),(10,-1)):
                span=vnorm(across*sign+up*.57)
                b.add_rivet(plates[1][j],span,mat_name="Mat_BrassAged",radius=.0033,height=.0019,segs=8)

    # Fit the toe over the swept boot profile and return its lip ahead of the
    # closed leather tip. This keeps the soft upper inside the metal shell.
    toe=[]
    for f,z,w,rise in ((.156,.031,.055,.030),(.178,.028,.047,.024),
                       (.205,.026,.033,.019),(.218,.025,.017,.013),
                       (.225,.023,.005,.009)):
        row=[]
        for i in range(17):
            angle=math.radians(-21)+math.radians(222)*i/16
            row.append(origin+forward*f+across*(w*math.cos(angle))
                       +up*max(.019,z+rise*math.sin(angle)))
        toe.append(row)
    b.add_loft(toe,"Mat_WornSteel",closed_u=False,thickness=.0035)

    b.add_loft([[p+up*.002+forward*d for p in toe[1][2:15]] for d in (0,.004)],
               "Mat_BrassAged",False,thickness=.0016)
    for j in (5,8,11):
        b.add_rivet(toe[2][j],up,mat_name="Mat_BrightEdgeSteel",radius=.0027,height=.002,segs=8)

    sole=[(-.071,.026),(-.061,.043),(-.025,.053),(.024,.053),(.077,.061),
          (.128,.059),(.172,.050),(.205,.034),(.221,.015)]
    outline=[(f,w) for f,w in sole]+[(f,-w) for f,w in reversed(sole)]
    def rim(z, scale):
        return [origin+forward*f+across*w*scale+up*z for f,w in outline]
    b.add_loft([rim(.000, .88),rim(.004,.98),rim(.015,1),rim(.020,.955)],
               "Mat_LeatherDark",True,True,True)
    b.add_loft([rim(.0135,1.005),rim(.0175,.991)],"Mat_LeatherWorn",True,False,False)
    for sign in (-1,1):
        for f in (-.039,-.013,.020,.049,.076,.103,.131,.154,.173):
            span=.052 if f<.03 else (.058 if f<.14 else .051)
            p=origin+forward*f+across*span*sign+up*.019
            normal=vnorm(across*sign+up*.3)
            b.add_box_bar(p-forward*.004,p+forward*.004,normal,.0016,.0015,"Mat_LeatherWorn")


def build_mercenary_body(mats, col):
    b = MeshBuilder("Mercenary_Body", mats)

    # --- 1. CHAINMAIL HAUBERGEON HEM, COIF NECK & UNDER-CORE ---
    mail_spec = [
        (0.735, 0.212, 0.146, 0.005),
        (0.810, 0.194, 0.132, 0.005),
        (0.900, 0.168, 0.114, 0.005),
        (1.020, 0.146, 0.104, 0.003),
        (1.220, 0.175, 0.118, -0.002),
        (1.420, 0.162, 0.100, 0.005),
        (1.485, 0.078, 0.078, 0.010),
        (1.565, 0.068, 0.072, 0.010),
        (1.630, 0.070, 0.075, 0.008),
    ]
    b.add_loft([torso_ring(z, rx, ry, yo, n=20) for (z, rx, ry, yo) in mail_spec],
               "Mat_Chainmail", True, True, True)

    # --- 2. QUILTED PADDED GAMBESON JACKET & FLARED SKIRT ---
    gamb_spec = [
        (0.775, 0.220, 0.150,  0.005, 0.020),
        (0.850, 0.205, 0.138,  0.004, 0.022),
        (0.940, 0.184, 0.125,  0.003, 0.020),
        (1.030, 0.156, 0.112,  0.001, 0.015),
        (1.135, 0.170, 0.122, -0.002, 0.008),
        (1.270, 0.202, 0.134, -0.005, 0.000),
        (1.390, 0.198, 0.122,  0.000, 0.000),
        (1.458, 0.152, 0.098,  0.006, 0.000),
        (1.505, 0.088, 0.088,  0.008, 0.000),
    ]
    b.add_loft([torso_ring(z, rx, ry, yo, n=28, quilt_ribs=16, quilt_amp=0.026, v_drop_fwd=vd)
                for (z, rx, ry, yo, vd) in gamb_spec],
               "Mat_Gambeson", True, False, False)

    # --- 3. RIVETED BRIGANDINE CUIRASS (15th-c. Mercenary Studded Armor) ---
    brig_spec = [
        (0.955, 0.180, 0.124,  0.003, 0.008, 0.028),
        (0.960, 0.187, 0.130,  0.003, 0.010, 0.030),
        (1.020, 0.165, 0.118,  0.001, 0.010, 0.024),
        (1.075, 0.159, 0.114,  0.000, 0.012, 0.018),
        (1.145, 0.175, 0.126, -0.004, 0.015, 0.012),
        (1.230, 0.198, 0.138, -0.009, 0.018, 0.006),
        (1.315, 0.214, 0.142, -0.010, 0.016, 0.000),
        (1.395, 0.205, 0.127, -0.003, 0.010, 0.000),
        (1.448, 0.168, 0.106,  0.005, 0.006, 0.000),
        (1.454, 0.156, 0.100,  0.006, 0.005, 0.000),
        (1.444, 0.148, 0.094,  0.007, 0.004, 0.000),
    ]
    b.add_loft([torso_ring(z, rx, ry, yo, n=28, ridge_fwd=rf, v_drop_fwd=vd)
                for (z, rx, ry, yo, rf, vd) in brig_spec],
               "Mat_BrigandineCloth", True, False, False)

    # Leather neck trim + front central clasp strip & brass buckles
    b.add_loft([
        torso_ring(1.442, 0.173, 0.109, 0.004, n=26, ridge_fwd=0.007),
        torso_ring(1.454, 0.158, 0.102, 0.006, n=26, ridge_fwd=0.006),
        torso_ring(1.456, 0.151, 0.096, 0.007, n=26, ridge_fwd=0.005),
    ], "Mat_LeatherWorn", True, False, False)

    b.add_box_bar((0.0, -0.152, 1.38), (0.0, -0.158, 1.24), (0, -1, 0), 0.024, 0.008, "Mat_LeatherWorn")
    b.add_box_bar((0.0, -0.158, 1.24), (0.0, -0.130, 1.04), (0, -1, 0), 0.022, 0.008, "Mat_LeatherWorn")
    for z_b, y_b in [(1.35, -0.157), (1.26, -0.163), (1.17, -0.152), (1.09, -0.139)]:
        b.add_box_bar((-0.024, y_b, z_b), (0.024, y_b, z_b), (0, -1, 0), 0.011, 0.007, "Mat_BrassAged")

    # Brigandine brass rivet rows holding internal overlapping plates
    rivet_rows = [
        (1.375, 0.206, 0.130, -0.005),
        (1.295, 0.214, 0.143, -0.010),
        (1.210, 0.196, 0.138, -0.008),
        (1.130, 0.174, 0.125, -0.003),
        (1.050, 0.162, 0.116,  0.001),
    ]
    for (rz, rrx, rry, ryo) in rivet_rows:
        for deg in (22, 46, 70, 110, 134, 158, 215, 250, 290, 325):
            th = math.radians(deg)
            co, si = math.cos(th), math.sin(th)
            x = rrx * co
            f = rry * si + (0.015 * (si ** 3) if si > 0 else 0.0)
            y = -f + ryo
            b.add_rivet((x, y, rz), (co, -si, 0.05), mat_name="Mat_BrassAged", radius=0.0038, height=0.0028)

    # Small eight-point sun badge on the open side of the brigandine.
    c=Vector((.087,-.149,1.319))
    normal=vnorm(Vector((.40,-1,.06)))
    u=vnorm(Vector((1,.40,0)))
    v=normal.cross(u)
    b.add_rivet(c,normal,mat_name="Mat_DarkIron",radius=.037,height=.005,segs=24)
    for i in range(8):
        a=i*math.pi/4
        axis=u*math.cos(a)+v*math.sin(a)
        p=c+normal*.007
        b.add_box_bar(p+axis*.009,p+axis*(.032 if i%2==0 else .025),normal,.005,.003,"Mat_BrassAged")
    b.add_rivet(c+normal*.006,normal,mat_name="Mat_BrassAged",radius=.013,height=.004,segs=16)
    b.add_rivet(c+normal*.01,normal,mat_name="Mat_BrightEdgeSteel",radius=.007,height=.003,segs=12)

    # Diagonal Leather Cross-Baldric Strap
    baldric_pts = [
        Vector((-0.145, -0.118, 1.415)),
        Vector((-0.075, -0.156, 1.320)),
        Vector(( 0.015, -0.156, 1.215)),
        Vector(( 0.095, -0.136, 1.105)),
        Vector(( 0.162, -0.092, 0.985)),
        Vector(( 0.180,  0.030, 0.945)),
        Vector(( 0.130,  0.122, 1.055)),
        Vector(( 0.045,  0.138, 1.200)),
        Vector((-0.055,  0.134, 1.335)),
        Vector((-0.135,  0.105, 1.425)),
        Vector((-0.148,  0.005, 1.472)),
        Vector((-0.145, -0.118, 1.415)),
    ]
    bal_rings = []
    route = baldric_pts[:-1]

    def strap_clearance(point):
        # Fit each width sample to the nearest cuirass cross section, then
        # keep a small allowance for its rolled edges and brass fastenings.
        sections = brig_spec[:9]
        z = min(sections[-1][0], max(sections[0][0], point.z))
        for start, end in zip(sections, sections[1:]):
            if z<=end[0]:
                mix=(z-start[0])/(end[0]-start[0])
                rx,ry,y0,ridge=[a+(b-a)*mix for a,b in zip(start[1:5],end[1:5])]
                break
        y=point.y-y0
        ry += ridge if y<0 else 0
        length=math.hypot(point.x/rx,y/ry)
        if length>.05:
            out=vnorm(Vector((point.x/(rx*rx),y/(ry*ry),0)))
            p=Vector((point.x,y,point.z))
            scale=max(1,1.028/length)
            p.x*=scale
            p.y=p.y*scale+y0
            return p+out*.005
        return point

    samples=[]
    for i in range(len(route)):
        prev,start,end,after=[route[(i+d)%len(route)] for d in (-1,0,1,2)]
        for j in range(5):
            t=j/5
            p=(start*2+(end-prev)*t+(prev*2-start*5+end*4-after)*t*t+
               (-prev+start*3-end*3+after)*t*t*t)*.5
            samples.append(p)
    for i,p in enumerate(samples):
        tang=vnorm(samples[(i+1)%len(samples)]-samples[i-1])
        out=vnorm(Vector((p.x,p.y,0)))
        shoulder=max(0,min(1,(p.z-1.414)/.055))
        out=vnorm(out.lerp(Vector((0,0,1)),shoulder*.91))
        edge=vnorm(tang.cross(out))
        side_l=strap_clearance(p-edge*.019)
        side_r=strap_clearance(p+edge*.019)
        bal_rings.append([side_l,side_r,side_r+out*.007,side_l+out*.007])
        if i%2==1 and .99<p.z<1.46:
            for sign in (-1,1):
                seam=strap_clearance(p+edge*(.014*sign))+out*.0082
                b.add_box_bar(seam-tang*.005,seam+tang*.005,out,.0018,.0008,"Mat_Gambeson")
    bal_rings.append(bal_rings[0])
    b.add_loft(bal_rings, "Mat_LeatherWorn", True, False, False)

    # --- 4. HEAVY MERCENARY UTILITY BELT, BUCKLE, COIN POUCH & RONDEL DAGGER ---
    b.add_loft([
        torso_ring(1.015, 0.164, 0.118, 0.001, n=26, ridge_fwd=0.010, v_drop_fwd=0.022),
        torso_ring(1.012, 0.175, 0.127, 0.001, n=26, ridge_fwd=0.011, v_drop_fwd=0.022),
        torso_ring(0.958, 0.181, 0.131, 0.002, n=26, ridge_fwd=0.011, v_drop_fwd=0.026),
        torso_ring(0.955, 0.170, 0.122, 0.002, n=26, ridge_fwd=0.010, v_drop_fwd=0.026),
    ], "Mat_LeatherWorn", True, False, False)

    b.add_loft([
        torso_ring(0.942, 0.184, 0.133, 0.003, n=24, ridge_fwd=0.010, v_drop_fwd=0.042, pitch=0.12),
        torso_ring(0.940, 0.193, 0.140, 0.003, n=24, ridge_fwd=0.011, v_drop_fwd=0.042, pitch=0.12),
        torso_ring(0.902, 0.195, 0.142, 0.003, n=24, ridge_fwd=0.011, v_drop_fwd=0.044, pitch=0.12),
        torso_ring(0.900, 0.186, 0.135, 0.003, n=24, ridge_fwd=0.010, v_drop_fwd=0.044, pitch=0.12),
    ], "Mat_LeatherDark", True, False, False)

    by, bz_t, bz_b, bw = -0.145, 0.992, 0.932, 0.032
    b.add_box_bar((-bw, by, bz_t), (bw, by, bz_t), (0, -1, 0), 0.010, 0.010, "Mat_BrassAged")
    b.add_box_bar((-bw, by, bz_b), (bw, by, bz_b), (0, -1, 0), 0.010, 0.010, "Mat_BrassAged")
    b.add_box_bar((-bw, by, bz_b), (-bw, by, bz_t), (0, -1, 0), 0.010, 0.010, "Mat_BrassAged")
    b.add_box_bar(( bw, by, bz_b), ( bw, by, bz_t), (0, -1, 0), 0.010, 0.010, "Mat_BrassAged")
    b.add_box_bar((-bw * 0.75, by - 0.003, (bz_t + bz_b) * 0.5),
                  ( bw * 0.45, by - 0.003, (bz_t + bz_b) * 0.5), (0, -1, 0), 0.006, 0.006, "Mat_BrassAged")

    tongue_pts = [
        Vector((0.055, -0.140, 0.960)),
        Vector((0.068, -0.155, 0.895)),
        Vector((0.072, -0.162, 0.805)),
        Vector((0.075, -0.164, 0.735)),
    ]
    t_rings = []
    for idx, tp in enumerate(tongue_pts):
        w_t = 0.022 if idx < 3 else 0.008
        t_rings.append([
            tp + Vector((-w_t, -0.004, 0)), tp + Vector((w_t, -0.004, 0)),
            tp + Vector((w_t,  0.004, 0)), tp + Vector((-w_t, 0.004, 0)),
        ])
    b.add_loft(t_rings, "Mat_LeatherWorn", True, True, True)

    # Leather Coin/Utility Pouch (Right Front Hip)
    pouch_c = Vector((-0.178, -0.088, 0.875))
    p_nrm = vnorm(Vector((-0.82, -0.57, 0.0)))
    p_lat = vnorm(Vector((0.0, 0.0, 1.0)).cross(p_nrm))
    p_up = Vector((0.0, 0.0, 1.0))
    b.add_loft([
        ring_in_frame(pouch_c + p_up * dz, p_lat, p_nrm, hw, hd, n=12)
        for (dz, hw, hd) in [(0.068, 0.044, 0.018), (0.042, 0.058, 0.030), (0.00, 0.068, 0.036),
                             (-0.046, 0.062, 0.032), (-0.072, 0.038, 0.016)]
    ], "Mat_LeatherWorn", True, True, True)
    flap_rings = [
        [pouch_c + p_up * dz - p_lat * hw + p_nrm * (od - 0.008),
         pouch_c + p_up * dz + p_nrm * od,
         pouch_c + p_up * dz + p_lat * hw + p_nrm * (od - 0.008)]
        for dz, hw, od in [(0.068, 0.046, 0.016), (0.045, 0.060, 0.038), (0.005, 0.052, 0.042), (-0.018, 0.026, 0.040)]
    ]
    b.add_loft(flap_rings, "Mat_LeatherDark", closed_u=False, thickness=0.005)
    b.add_rivet(pouch_c - p_up * 0.012 + p_nrm * 0.041, p_nrm, mat_name="Mat_BrassAged", radius=0.007, height=0.005)

    # Medieval Rondel Dagger in Scabbard (Left Hip)
    dag_origin = Vector((0.195, -0.025, 0.895))
    dag_ax = vnorm(Vector((0.18, 0.90, -0.40)))
    dag_u = vnorm(dag_ax.cross(Vector((0.0, 0.0, 1.0))))
    dag_v = vnorm(dag_u.cross(dag_ax))
    b.add_loft([
        ring_in_frame(dag_origin + dag_ax * d, dag_u, dag_v, rx, ry, n=8)
        for (d, rx, ry) in [(0.00, 0.017, 0.013), (0.10, 0.015, 0.011), (0.22, 0.011, 0.008), (0.31, 0.005, 0.004)]
    ], "Mat_LeatherDark", True, True, True)
    b.add_loft([
        ring_in_frame(dag_origin + dag_ax * 0.25, dag_u, dag_v, 0.011, 0.008, n=8),
        ring_in_frame(dag_origin + dag_ax * 0.33, dag_u, dag_v, 0.004, 0.003, n=8),
    ], "Mat_BrassAged", True, True, True)
    b.add_loft([
        ring_in_frame(dag_origin - dag_ax * 0.002, dag_u, dag_v, 0.032, 0.032, n=12),
        ring_in_frame(dag_origin - dag_ax * 0.012, dag_u, dag_v, 0.032, 0.032, n=12),
    ], "Mat_WornSteel", True, True, True)
    b.add_loft([
        ring_in_frame(dag_origin - dag_ax * 0.012, dag_u, dag_v, 0.012, 0.011, n=8),
        ring_in_frame(dag_origin - dag_ax * 0.062, dag_u, dag_v, 0.014, 0.013, n=8),
        ring_in_frame(dag_origin - dag_ax * 0.112, dag_u, dag_v, 0.012, 0.011, n=8),
    ], "Mat_LeatherWorn", True, True, True)
    b.add_loft([
        ring_in_frame(dag_origin - dag_ax * 0.112, dag_u, dag_v, 0.028, 0.028, n=12),
        ring_in_frame(dag_origin - dag_ax * 0.124, dag_u, dag_v, 0.028, 0.028, n=12),
    ], "Mat_BrassAged", True, True, True)

    # --- 5. GOTHIC LOBSTER-TAIL SALLET HELMET + BEVOR + SIDE FEATHER ---
    bevor_rings = []
    for (z, rx, ry, prow, yo) in [
        (1.432, 0.145, 0.125, 0.012,  0.000),
        (1.475, 0.112, 0.112, 0.014,  0.002),
        (1.535, 0.094, 0.110, 0.018,  0.000),
        (1.592, 0.104, 0.126, 0.026, -0.004),
        (1.648, 0.108, 0.130, 0.022, -0.005),
    ]:
        pts = []
        for i in range(15):
            th = math.radians(-16 + (i / 14.0) * 212)
            co, si = math.cos(th), math.sin(th)
            f = ry * max(0.0, si) + prow * (max(0.0, si) ** 2.5)
            pts.append(Vector((rx * co, -f + yo, z)))
        bevor_rings.append(pts)
    b.add_loft(bevor_rings, "Mat_WornSteel", closed_u=False, thickness=0.0045)
    b.add_rivet((0.0, -0.142, 1.500), (0, -1, 0.2), mat_name="Mat_BrassAged", radius=0.005)
    b.add_loft([
        torso_ring(1.532, 0.088, 0.095, 0.012, n=18),
        torso_ring(1.552, 0.088, 0.095, 0.012, n=18),
    ], "Mat_LeatherWorn", True, False, False)

    # Sallet Skull Dome with Sweeping Rear Tail Flare
    sallet_spec = [
        (1.565, 0.112, 0.105, 0.095,  0.025, 0.004),
        (1.608, 0.108, 0.112, 0.068,  0.016, 0.006),
        (1.652, 0.106, 0.116, 0.036,  0.006, 0.008),
        (1.695, 0.105, 0.118, 0.016,  0.000, 0.010),
        (1.745, 0.101, 0.116, 0.008,  0.002, 0.012),
        (1.788, 0.084, 0.098, 0.006,  0.005, 0.012),
        (1.818, 0.052, 0.064, 0.004,  0.007, 0.008),
        (1.834, 0.018, 0.024, 0.002,  0.007, 0.004),
    ]
    sallet_rings = []
    for (z, rx, ry, tb, yo, rf) in sallet_spec:
        pts = []
        for i in range(26):
            th = 2.0 * math.pi * i / 26
            co, si = math.cos(th), math.sin(th)
            x = rx * co
            f = ry * si + (rf * (si ** 3) if si > 0.0 else -tb * ((-si) ** 1.6))
            pts.append(Vector((x, -f + yo, z)))
        sallet_rings.append(pts)
    b.add_loft(sallet_rings, "Mat_WornSteel", True, True, True)

    # 2 Articulated Lobster-Tail Extension Lames at Rear Nape
    for z0, z1, y_ext, rx_t in [(1.595, 1.560, 0.215, 0.115), (1.566, 1.534, 0.248, 0.104)]:
        t_rings = []
        for frac in (0.0, 0.5, 1.0):
            z_l = z0 + (z1 - z0) * frac
            y_b = (y_ext - 0.038) + 0.038 * frac
            pts = []
            for i in range(11):
                a = math.radians(-78 + (i / 10.0) * 156)
                ca, sa = math.cos(a), math.sin(a)
                pts.append(Vector((rx_t * sa * (1.0 - 0.15 * frac),
                                   0.020 + y_b * (ca ** 0.85),
                                   z_l - 0.014 * (ca ** 2) * frac)))
            t_rings.append(pts)
        b.add_loft(t_rings, "Mat_WornSteel", closed_u=False, thickness=0.0042)

    # Central Forged Dorsal Ridge
    ridge_rings = []
    for i in range(11):
        t = i / 10.0
        ang = math.radians(-52 + t * 145)
        r_in = 0.112 + 0.045 * (t ** 3)
        h_r = 0.016 * (math.sin(t * math.pi) ** 0.7) + 0.004
        yc = 0.004 - r_in * math.sin(ang)
        zc = 1.702 + r_in * math.cos(ang)
        dy, dz = -math.sin(ang), math.cos(ang)
        ridge_rings.append([
            Vector((-0.008, yc, zc)),
            Vector((-0.002, yc + dy * h_r, zc + dz * h_r)),
            Vector(( 0.002, yc + dy * h_r, zc + dz * h_r)),
            Vector(( 0.008, yc, zc)),
        ])
    b.add_loft(ridge_rings, "Mat_DarkIron", True, True, True)

    # Dark Eye-Slit Interior Shadow Band + Pivoting Sallet Visor
    b.add_loft([
        torso_ring(1.672, 0.104, 0.128, -0.004, n=18, ridge_fwd=0.010),
        torso_ring(1.706, 0.105, 0.129, -0.004, n=18, ridge_fwd=0.010),
    ], "Mat_VoidDark", True, False, False)

    for v_spec in [
        [(1.648, 0.114, 0.144, 0.024, -0.006), (1.679, 0.114, 0.142, 0.022, -0.006)],
        [(1.693, 0.115, 0.148, 0.028, -0.006), (1.725, 0.110, 0.136, 0.018, -0.004), (1.756, 0.102, 0.124, 0.010, -0.002)],
    ]:
        v_rings = []
        for (z, rx, ry, prow, yo) in v_spec:
            pts = []
            for i in range(15):
                th = math.radians(-14 + (i / 14.0) * 208)
                co, si = math.cos(th), math.sin(th)
                f = ry * max(0.0, si) + prow * (max(0.0, si) ** 2.5)
                pts.append(Vector((rx * co, -f + yo, z)))
            v_rings.append(pts)
        b.add_loft(v_rings, "Mat_WornSteel", closed_u=False, thickness=0.0045)

    for side in (-1, 1):
        b.add_rivet((side * 0.114, -0.006, 1.682), (side * 1.0, 0.0, 0.0),
                    mat_name="Mat_BrassAged", radius=0.013, height=0.006, segs=8)
    for deg in (55, 75, 90, 105, 125):
        th = math.radians(deg)
        x = 0.110 * math.cos(th)
        y = -(0.137 * math.sin(th) + 0.018 * (math.sin(th) ** 2.5)) - 0.004
        b.add_rivet((x, y, 1.724), (math.cos(th), -math.sin(th), 0.15), radius=0.0034)

    # Sweeping Mercenary Side Feather in Brass Plume Holder (Left Temple)
    if ADD_HELMET_FEATHER:
        pipe_base = Vector((0.108, 0.022, 1.705))
        pipe_dir = vnorm(Vector((0.36, 0.30, 0.88)))
        p_u = vnorm(pipe_dir.cross(Vector((0.0, -1.0, 0.0))))
        p_v = vnorm(pipe_dir.cross(p_u))
        b.add_loft([
            ring_in_frame(pipe_base, p_u, p_v, 0.0085, 0.0085, n=8),
            ring_in_frame(pipe_base + pipe_dir * 0.055, p_u, p_v, 0.010, 0.010, n=8),
        ], "Mat_BrassAged", True, True, True)

        f_rings = []
        f_start = pipe_base + pipe_dir * 0.045
        for i in range(11):
            t = i / 10.0
            fp = f_start + Vector((
                0.085 * math.sin(t * math.pi * 0.85) + 0.04 * t,
                0.220 * (t ** 1.25),
                0.235 * math.sin(t * math.pi * 0.68) - 0.06 * (t ** 2.3),
            ))
            w_f = (0.006 + 0.036 * (math.sin(t * math.pi) ** 0.75)) * (1.0 - 0.25 * t)
            th_f = 0.005 + 0.004 * math.sin(t * math.pi)
            if i == 10:
                w_f, th_f = 0.003, 0.002
            ang_tw = 0.45 * t
            u1 = Vector((math.cos(ang_tw), 0.0, math.sin(ang_tw)))
            u2 = Vector((-math.sin(ang_tw), 0.2, math.cos(ang_tw))).normalized()
            f_rings.append(ring_in_frame(fp, u1, u2, w_f, th_f, n=6))
        b.add_loft(f_rings, "Mat_Feather", True, True, True)

    # --- 6. RIGHT SHOULDER WOLF-PELT FUR MANTLE ---
    fur_rings = []
    for j in range(7):
        v = j / 6.0
        ring = []
        for i in range(13):
            ang = math.radians(-115 + (i / 12.0) * 230)
            ca, sa = math.cos(ang), math.sin(ang)
            shaggy = 0.009 * math.sin(i * 2.7 + j * 1.9) * (0.4 + 0.6 * v)
            x = -0.145 - (0.045 + 0.145 * v) * (0.35 + 0.65 * max(-0.2, ca)) - shaggy
            y = 0.015 + (0.085 + 0.095 * v) * sa + 0.025 * (sa ** 2) * v
            z = 1.482 - 0.155 * (v ** 1.15) - 0.065 * abs(sa) * v + 0.014 * abs(math.sin(i * 1.8)) * v
            ring.append(Vector((x, y, z)))
        fur_rings.append(ring)
    b.add_loft(fur_rings, "Mat_FurPelt", closed_u=False, thickness=0.014)

    # --- 7. ASYMMETRIC ARMS (LEFT FULL PLATE HARNESS / RIGHT QUILTED SLEEVE + SPLINT BRACER) ---
    hand_frames = {}
    for side in (-1, 1):
        sh = Vector((side * 0.218,  0.010, 1.410))
        el = Vector((side * 0.345,  0.024, 1.135))
        wr = Vector((side * 0.440, -0.036, 0.895))

        uo_u, uf_u, ua_u = limb_frame_sym(sh, el, side)
        uo_l, uf_l, ua_l = limb_frame_sym(el, wr, side)
        ulen = (el - sh).length
        llen = (wr - el).length
        hand_frames[side] = (el, wr, uo_l, uf_l, ua_l)

        if side == +1:
            # LEFT ARM (+X): Heavy Gothic Plate Harness + Besagew Armpit Disc
            arm_under = []
            for j in range(6):
                t = -0.08 + j * (1.06 / 5.0)
                r = 0.063 - 0.012 * max(0.0, t)
                arm_under.append(ring_in_frame(sh + ua_u * (t * ulen), uo_u, uf_u, r, r * 0.95, n=12))
            for j in range(5):
                t = 0.08 + j * (0.88 / 4.0)
                r = 0.050 - 0.013 * t
                arm_under.append(ring_in_frame(el + ua_l * (t * llen), uo_l, uf_l, r, r * 0.90, n=12))
            b.add_loft(arm_under, "Mat_Chainmail", True, True, True)

            dome_rings = []
            for j in range(6):
                v = j / 5.0
                phi = math.radians(15 + v * 84)
                rad_x = 0.142 + 0.015 * math.sin(v * math.pi)
                rad_y = 0.130 + 0.014 * math.sin(v * math.pi)
                rad_z = 0.076
                haute = 0.028 * ((1.0 - v) ** 2.5)
                ring = []
                for i in range(11):
                    a = math.radians(-108 + (i / 10.0) * 216)
                    ca, sa = math.cos(a), math.sin(a)
                    cx = sh.x - 0.052
                    x = cx + (rad_x * math.sin(phi) * (0.20 + 0.80 * max(-0.30, ca)))
                    y = sh.y + rad_y * math.sin(phi) * sa * (0.76 + 0.24 * v)
                    z = sh.z + rad_z * math.cos(phi) + haute * (1.0 - 0.6 * abs(sa))
                    ring.append(Vector((x, y, z)))
                dome_rings.append(ring)
            b.add_loft(dome_rings, "Mat_WornSteel", closed_u=False, thickness=0.005)
            b.add_loft(dome_rings[-2:], "Mat_BrassAged", closed_u=False, thickness=0.0062)
            for ri in (1, 3, 5, 7, 9):
                pr = dome_rings[-1][ri]
                b.add_rivet(pr, pr - sh, radius=0.0040)

            for k in range(3):
                t0 = 0.12 + k * 0.14
                t1 = t0 + 0.19
                lame_rings = [
                    ring_in_frame(sh + ua_u * ((t0 + (t1 - t0) * (j / 2.0)) * ulen), uo_u, uf_u,
                                  0.098 - k * 0.008 + j * 0.003, 0.092 - k * 0.007 + j * 0.002,
                                  n=9, ridge_out=0.009, arc_start=math.radians(-105), arc_end=math.radians(105), closed=False)
                    for j in range(3)
                ]
                b.add_loft(lame_rings, "Mat_WornSteel", closed_u=False, thickness=0.0042)

            # Circular Steel Besagew (Armpit Disc Guard)
            bes_c = Vector((0.185, -0.118, 1.355))
            bes_n = vnorm(Vector((0.35, -0.92, -0.12)))
            b_t1 = vnorm(bes_n.cross(Vector((0, 0, 1))))
            b_t2 = vnorm(bes_n.cross(b_t1))
            b.add_loft([
                ring_in_frame(bes_c - bes_n * 0.003, b_t1, b_t2, 0.056, 0.056, n=12),
                ring_in_frame(bes_c + bes_n * 0.004, b_t1, b_t2, 0.052, 0.052, n=12),
                ring_in_frame(bes_c + bes_n * 0.015, b_t1, b_t2, 0.014, 0.014, n=12),
            ], "Mat_WornSteel", True, True, True)
            b.add_rivet(bes_c + bes_n * 0.015, bes_n, radius=0.009, height=0.006)

            b.add_loft([
                ring_in_frame(sh + ua_u * (t * ulen), uo_u, uf_u, r, r * 0.95, n=14, ridge_out=0.005)
                for (t, r) in [(0.45, 0.067), (0.58, 0.069), (0.74, 0.063), (0.86, 0.057)]
            ], "Mat_WornSteel", True, False, False)
            b.add_loft([
                ring_in_frame(el + ua_l * (t * llen), uo_l, uf_l, rx, ry, n=16, ridge_out=0.005)
                for (t, rx, ry) in [(0.14, 0.056, 0.053), (0.28, 0.062, 0.058), (0.55, 0.054, 0.050),
                                    (0.82, 0.045, 0.041), (0.95, 0.042, 0.038), (0.97, 0.046, 0.042), (0.95, 0.039, 0.035)]
            ], "Mat_WornSteel", True, False, False)
        else:
            # RIGHT ARM (-X): Quilted Gambeson Sleeve + Compact Spaulder + Leather/Iron Splint Bracer
            gamb_arm = []
            for j in range(7):
                t = -0.05 + j * (1.03 / 6.0)
                puff = 0.008 * math.sin(max(0.0, t) * math.pi)
                r = 0.072 - 0.014 * max(0.0, t) + puff
                gamb_arm.append(ring_in_frame(sh + ua_u * (t * ulen), uo_u, uf_u, r, r * 0.96, n=16, quilt_ribs=10, quilt_amp=0.04))
            for j in range(6):
                t = 0.08 + j * (0.88 / 5.0)
                r = 0.058 - 0.015 * t
                gamb_arm.append(ring_in_frame(el + ua_l * (t * llen), uo_l, uf_l, r, r * 0.92, n=16, quilt_ribs=8, quilt_amp=0.03))
            b.add_loft(gamb_arm, "Mat_Gambeson", True, True, True)

            for k in range(2):
                t0 = 0.16 + k * 0.16
                t1 = t0 + 0.19
                lame_rings = [
                    ring_in_frame(sh + ua_u * ((t0 + (t1 - t0) * (j / 2.0)) * ulen), uo_u, uf_u,
                                  0.092 - k * 0.006, 0.086 - k * 0.006, n=9, ridge_out=0.008,
                                  arc_start=math.radians(-95), arc_end=math.radians(95), closed=False)
                    for j in range(3)
                ]
                b.add_loft(lame_rings, "Mat_DarkIron", closed_u=False, thickness=0.0042)

            b.add_loft([
                ring_in_frame(el + ua_l * (t * llen), uo_l, uf_l, rx, ry, n=14)
                for (t, rx, ry) in [(0.20, 0.067, 0.063), (0.50, 0.061, 0.057), (0.85, 0.051, 0.047), (0.94, 0.047, 0.044)]
            ], "Mat_LeatherWorn", True, True, True)
            for ang_deg in (-55, 0, 55):
                th = math.radians(ang_deg)
                dir_s = vnorm(uo_l * math.cos(th) + uf_l * math.sin(th))
                p_top = el + ua_l * (0.24 * llen) + dir_s * 0.067
                p_bot = el + ua_l * (0.88 * llen) + dir_s * 0.052
                b.add_box_bar(p_top, p_bot, dir_s, 0.015, 0.006, "Mat_WornSteel")
                b.add_rivet(p_top + ua_l * 0.018 + dir_s * 0.003, dir_s, radius=0.0032)
                b.add_rivet(p_bot - ua_l * 0.018 + dir_s * 0.003, dir_s, radius=0.0032)
            for st_t, sr in [(0.34, 0.068), (0.68, 0.059)]:
                b.add_loft([
                    ring_in_frame(el + ua_l * ((st_t - 0.03) * llen), uo_l, uf_l, sr, sr * 0.95, n=14),
                    ring_in_frame(el + ua_l * ((st_t + 0.03) * llen), uo_l, uf_l, sr, sr * 0.95, n=14),
                ], "Mat_LeatherDark", True, False, False)

        # Both Arms: Steel Elbow Couter + Combat Gauntlets & Articulated Curled Fingers
        u_el_mid = vnorm(ua_u + ua_l)
        uo_e = vnorm(uo_u + uo_l)
        uf_e = vnorm(uf_u + uf_l)
        couter_rings = []
        for j in range(4):
            s_off = -0.046 + j * 0.031
            bulge = 1.0 - abs(j - 1.5) * 0.22
            r_e = 0.065 * bulge
            couter_rings.append(ring_in_frame(
                el + u_el_mid * s_off, uo_e, uf_e, r_e + 0.012, r_e + 0.016, n=9,
                ridge_out=0.017 * bulge, arc_start=math.radians(-165), arc_end=math.radians(45), closed=False
            ))
        b.add_loft(couter_rings, "Mat_WornSteel", closed_u=False, thickness=0.0042)
        if side == +1:
            ew_rings = []
            for w_off, w_rad in [(0.0, 0.025), (0.014, 0.036), (0.026, 0.030)]:
                cw = el - uo_e * (0.046 + w_off * 0.35) + uf_e * (0.015 + w_off * 0.25)
                ew_rings.append([
                    cw + u_el_mid * (w_rad * math.cos(math.radians(-105 + (i / 6.0) * 210)))
                       + uf_e * (w_rad * 0.85 * math.sin(math.radians(-105 + (i / 6.0) * 210)))
                       - uo_e * (0.007 * math.cos(math.radians(-52 + (i / 6.0) * 105)))
                    for i in range(7)
                ])
            b.add_loft(ew_rings, "Mat_WornSteel", closed_u=False, thickness=0.0038)

        sculpt_gauntlet(b, side, wr, ua_l, uo_l, uf_l)

    # --- 8. LEGS: WOOL BREECHES, ASYMMETRIC CUISSES, POLEYNS, HALF-GREAVES & BOOTS ---
    for side in (-1, 1):
        hip = Vector((side * 0.102,  0.005, 0.915))
        knee = Vector((side * 0.118, -0.014, 0.505))
        ankle = Vector((side * 0.132,  0.016, 0.105))

        uo_t, uf_t, ua_t = limb_frame_sym(hip, knee, side)
        uo_s, uf_s, ua_s = limb_frame_sym(knee, ankle, side)
        tlen = (knee - hip).length
        slen = (ankle - knee).length

        b.add_loft([
            ring_in_frame(hip + ua_t * (t * tlen), uo_t, uf_t, rx, ry, n=16, quilt_ribs=8, quilt_amp=0.025)
            for (t, rx, ry) in [(0.0, 0.104, 0.105), (0.30, 0.102, 0.104), (0.65, 0.088, 0.090),
                                (0.90, 0.075, 0.077), (1.04, 0.068, 0.070)]
        ], "Mat_Trousers", True, True, True)

        thigh_mat = "Mat_WornSteel" if side == +1 else "Mat_LeatherWorn"
        b.add_loft([
            ring_in_frame(hip + ua_t * (t * tlen), uo_t, uf_t, rx, ry, n=11, ridge_fwd=0.012,
                          arc_start=math.radians(-20), arc_end=math.radians(170), closed=False)
            for (t, rx, ry) in [(0.24, 0.105, 0.108), (0.50, 0.096, 0.099), (0.76, 0.084, 0.088), (0.93, 0.075, 0.078)]
        ], thigh_mat, closed_u=False, thickness=0.0048)
        for st_t, sr in [(0.42, 0.099), (0.74, 0.086)]:
            b.add_loft([
                ring_in_frame(hip + ua_t * ((st_t - 0.025) * tlen), uo_t, uf_t, sr, sr * 1.02, n=14),
                ring_in_frame(hip + ua_t * ((st_t + 0.025) * tlen), uo_t, uf_t, sr, sr * 1.02, n=14),
            ], "Mat_LeatherDark", True, False, False)

        # Articulated Steel Knee Poleyn + Outer Wing
        u_k = vnorm(ua_t + ua_s)
        uo_k = vnorm(uo_t + uo_s)
        uf_k = vnorm(uf_t + uf_s)
        b.add_loft([
            ring_in_frame(knee + u_k * dz, uo_k, uf_k, rx, ry, n=11, ridge_fwd=r_fwd,
                          arc_start=math.radians(-25), arc_end=math.radians(165), closed=False)
            for (dz, rx, ry, r_fwd) in [
                (-0.056, 0.078, 0.076, 0.012), (-0.018, 0.084, 0.088, 0.026),
                ( 0.018, 0.084, 0.088, 0.026), ( 0.056, 0.076, 0.074, 0.012),
            ]
        ], "Mat_WornSteel", closed_u=False, thickness=0.0046)

        for sign in (-1,1):
            edge=knee+u_k*(sign*.044)
            b.add_loft([ring_in_frame(edge+u_k*d,uo_k,uf_k,.082,.082,n=16,ridge_fwd=.018,
                        arc_start=.05,arc_end=3.08,closed=False) for d in (-.003,.003)],
                        "Mat_BrightEdgeSteel",False,thickness=.002)
        for d in (-.041,.041):
            b.add_rivet(knee+uf_k*.094+uo_k*d,uf_k+uo_k*d*12,mat_name="Mat_BrassAged",radius=.005,height=.004)
        wing_rings = []
        for w_off, w_rad in [(0.0, 0.032), (0.016, 0.044), (0.030, 0.038)]:
            cw = knee + uo_k * (0.076 + w_off * 0.45) - uf_k * (0.005 + w_off * 0.25)
            wing_rings.append([
                cw + u_k * (w_rad * math.cos(math.radians(-110 + (i / 6.0) * 220)))
                   - uf_k * (w_rad * 0.85 * math.sin(math.radians(-110 + (i / 6.0) * 220)))
                   + uo_k * (0.008 * math.cos(math.radians(-55 + (i / 6.0) * 110)))
                for i in range(7)
            ])
        b.add_loft(wing_rings, "Mat_WornSteel", closed_u=False, thickness=0.004)
        b.add_rivet(knee + uo_k * 0.097 - uf_k * 0.012, uo_k, radius=0.005)

        sculpt_boot(b, side, knee, ankle, uo_s, uf_s, ua_s, slen)

    body_obj = b.finalize(col, auto_smooth_deg=36.0)
    return body_obj, hand_frames


def build_pollaxe(mats, col, hand_frames, parent_obj):
    """Separate High-Detail 15th-Century Gothic Pollaxe (~1.96m total length).
    Pivot origin sits directly inside the right hand grip for Unity Bone attachment!
    """
    _, wr_r, uo_r, uf_r, ua_r = hand_frames[-1]
    grip_center = wr_r + ua_r * 0.078 - uo_r * 0.022
    butt_target = Vector((-0.380, -0.140, 0.040))
    ax_up = vnorm(grip_center - butt_target)
    d_butt = (grip_center - butt_target).length
    total_haft = 1.64
    head_pos = butt_target + ax_up * total_haft

    ref_blade = Vector((-0.25, -0.97, 0.0))
    ax_fwd = vnorm(ref_blade - ax_up * ref_blade.dot(ax_up))
    ax_side = vnorm(ax_up.cross(ax_fwd))

    b = MeshBuilder("Mercenary_Pollaxe", mats, origin=grip_center)

    # 1. Octagonal Ash-Wood Polearm Haft
    b.add_loft([
        ring_in_frame(butt_target + ax_up * d, ax_side, ax_fwd, 0.0165, 0.0185, n=8)
        for d in (0.14, 0.45, 0.85, 1.25, total_haft + 0.06)
    ], "Mat_AshWood", True, True, True)

    # 2. Twin Dark Leather Grip Wraps (Lower Palm Grip & Upper Combat Grip)
    for d0, d1 in [(d_butt - 0.14, d_butt + 0.14), (total_haft - 0.56, total_haft - 0.30)]:
        b.add_loft([
            ring_in_frame(butt_target + ax_up * d0, ax_side, ax_fwd, 0.0185, 0.0205, n=10),
            ring_in_frame(butt_target + ax_up * (d0 + 0.015), ax_side, ax_fwd, 0.0205, 0.0225, n=10),
            ring_in_frame(butt_target + ax_up * ((d0 + d1) * 0.5), ax_side, ax_fwd, 0.0195, 0.0215, n=10),
            ring_in_frame(butt_target + ax_up * (d1 - 0.015), ax_side, ax_fwd, 0.0205, 0.0225, n=10),
            ring_in_frame(butt_target + ax_up * d1, ax_side, ax_fwd, 0.0185, 0.0205, n=10),
        ], "Mat_LeatherDark", True, True, True)

    # 3. Circular Dished Steel Hand-Guard Rondel + Brass Rim Studs
    ron_c = head_pos - ax_up * 0.30
    b.add_loft([
        ring_in_frame(ron_c - ax_up * 0.016, ax_side, ax_fwd, 0.022, 0.024, n=16),
        ring_in_frame(ron_c - ax_up * 0.004, ax_side, ax_fwd, 0.068, 0.068, n=16),
        ring_in_frame(ron_c + ax_up * 0.006, ax_side, ax_fwd, 0.072, 0.072, n=16),
        ring_in_frame(ron_c + ax_up * 0.010, ax_side, ax_fwd, 0.065, 0.065, n=16),
        ring_in_frame(ron_c + ax_up * 0.016, ax_side, ax_fwd, 0.023, 0.025, n=16),
    ], "Mat_WornSteel", True, True, True)
    for ri in range(8):
        th = 2.0 * math.pi * ri / 8.0
        rp = ron_c + ax_up * 0.009 + (ax_side * math.cos(th) + ax_fwd * math.sin(th)) * 0.056
        b.add_rivet(rp, ax_up, mat_name="Mat_BrassAged", radius=0.0038, height=0.0028)

    # 4. Iron Butt-Cap Ferrule + 4-Sided Ground Queue Spike
    b.add_loft([
        ring_in_frame(butt_target + ax_up * 0.16, ax_side, ax_fwd, 0.0185, 0.0205, n=8),
        ring_in_frame(butt_target + ax_up * 0.065, ax_side, ax_fwd, 0.0155, 0.0165, n=8),
    ], "Mat_DarkIron", True, True, True)
    b.add_loft([
        ring_in_frame(butt_target + ax_up * 0.068, ax_side, ax_fwd, 0.013, 0.013, n=4),
        ring_in_frame(butt_target + ax_up * 0.000, ax_side, ax_fwd, 0.0015, 0.0015, n=4),
    ], "Mat_BrightEdgeSteel", True, True, True)

    # 5. Central Forged Steel Socket + 4 Riveted Iron Langets + Side Lugs
    b.add_loft([
        ring_in_frame(head_pos - ax_up * 0.095, ax_side, ax_fwd, 0.022, 0.024, n=8),
        ring_in_frame(head_pos - ax_up * 0.065, ax_side, ax_fwd, 0.025, 0.028, n=8),
        ring_in_frame(head_pos + ax_up * 0.065, ax_side, ax_fwd, 0.025, 0.028, n=8),
        ring_in_frame(head_pos + ax_up * 0.090, ax_side, ax_fwd, 0.021, 0.022, n=8),
    ], "Mat_WornSteel", True, True, True)

    for l_dir in (ax_fwd, -ax_fwd, ax_side, -ax_side):
        p0 = head_pos - ax_up * 0.065 + l_dir * 0.0195
        p1 = head_pos - ax_up * 0.440 + l_dir * 0.0185
        b.add_box_bar(p0, p1, l_dir, 0.012, 0.005, "Mat_DarkIron")
        for rd in (0.13, 0.23, 0.36):
            b.add_rivet(head_pos - ax_up * rd + l_dir * 0.0215, l_dir, mat_name="Mat_BrassAged", radius=0.0036, height=0.0026)

    for sgn in (-1, 1):
        d_lat = ax_side * sgn
        b.add_loft([
            ring_in_frame(head_pos + d_lat * 0.020, ax_fwd, ax_up, 0.016, 0.018, n=4),
            ring_in_frame(head_pos + d_lat * 0.036, ax_fwd, ax_up, 0.011, 0.012, n=4),
            ring_in_frame(head_pos + d_lat * 0.056, ax_fwd, ax_up, 0.002, 0.002, n=4),
        ], "Mat_DarkIron", True, True, True)

    # 6. Front Curved Gothic Crescent Axe Blade (Forged Body + Honed Bright Silver Edge)
    blade_profile_body = [
        (0.020, -0.044, 0.044, 0.0125),
        (0.056, -0.054, 0.052, 0.0085),
        (0.096, -0.088, 0.080, 0.0062),
        (0.128, -0.118, 0.106, 0.0046),
    ]
    blade_profile_edge = [
        (0.128, -0.118, 0.106, 0.0046),
        (0.152, -0.128, 0.116, 0.0022),
        (0.166, -0.132, 0.120, 0.0004),
    ]

    def make_blade_rings(profile):
        rings = []
        n_edge = 7
        for (fd, zb, zt, ht) in profile:
            pts_l, pts_r = [], []
            for i in range(n_edge):
                u = (i / (n_edge - 1)) * 2.0 - 1.0
                z_v = (zb + zt) * 0.5 + u * ((zt - zb) * 0.5)
                arc_pull = -0.026 * (u ** 2) * max(0.0, (fd - 0.05) / 0.11)
                c = head_pos + ax_fwd * (fd + arc_pull) + ax_up * z_v
                ht_loc = ht * (1.0 - 0.18 * (u ** 2))
                pts_l.append(c + ax_side * ht_loc)
                pts_r.append(c - ax_side * ht_loc)
            rings.append(pts_l + pts_r[::-1])
        return rings

    b.add_loft(make_blade_rings(blade_profile_body), "Mat_WornSteel", True, True, False)
    b.add_loft(make_blade_rings(blade_profile_edge), "Mat_BrightEdgeSteel", True, False, True)

    # 7. Rear Curved Armor-Piercing Bec-de-Corbin Fluke (Raven's Beak Spike)
    beak_rings = []
    for (bd, zd, hw, hh) in [(0.020, 0.000, 0.014, 0.020), (0.048, -0.004, 0.012, 0.016),
                             (0.082, -0.014, 0.009, 0.012), (0.118, -0.030, 0.0055, 0.007),
                             (0.152, -0.052, 0.0012, 0.0015)]:
        c = head_pos - ax_fwd * bd + ax_up * zd
        beak_rings.append([c + ax_up * hh, c + ax_side * hw, c - ax_up * hh, c - ax_side * hw])
    b.add_loft(beak_rings[:3], "Mat_WornSteel", True, True, False)
    b.add_loft(beak_rings[2:], "Mat_BrightEdgeSteel", True, False, True)

    # 8. Top Armor-Piercing Thrusting Spike (Dague) + Brass Collar
    b.add_loft([
        ring_in_frame(head_pos + ax_up * 0.082, ax_side, ax_fwd, 0.023, 0.024, n=8),
        ring_in_frame(head_pos + ax_up * 0.098, ax_side, ax_fwd, 0.026, 0.027, n=8),
        ring_in_frame(head_pos + ax_up * 0.112, ax_side, ax_fwd, 0.017, 0.019, n=8),
    ], "Mat_BrassAged", True, True, True)

    spike_rings = []
    for (dh, hw, hf) in [(0.110, 0.015, 0.017), (0.165, 0.012, 0.014), (0.235, 0.0075, 0.009),
                         (0.295, 0.0038, 0.0045), (0.345, 0.0008, 0.0008)]:
        c = head_pos + ax_up * dh
        spike_rings.append([c + ax_fwd * hf, c + ax_side * hw, c - ax_fwd * hf, c - ax_side * hw])
    b.add_loft(spike_rings, "Mat_BrightEdgeSteel", True, True, True)

    pollaxe_obj = b.finalize(col, auto_smooth_deg=25.0)
    pollaxe_obj.parent = parent_obj
    return pollaxe_obj


# ------------------------------------------------------------------------------
# 5. STUDIO LIGHTING & EXECUTION
# ------------------------------------------------------------------------------

def setup_studio_lighting(col):
    lights = [
        ("Key_Light",  "AREA", ( 2.2, -2.5, 2.8), (1.05, 0.0,  0.72), 240.0, (1.0, 0.94, 0.86), 2.0),
        ("Fill_Light", "AREA", (-2.4, -1.8, 1.8), (1.20, 0.0, -0.95),  95.0, (0.76, 0.86, 1.0), 2.5),
        ("Rim_Light",  "AREA", ( 0.0,  2.4, 2.5), (-1.15, 0.0, 0.0),  190.0, (0.95, 0.97, 1.0), 1.8),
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
            if c.name.startswith(("Mercenary_Collection", "Studio_Lights")):
                bpy.data.collections.remove(c)

    col = bpy.data.collections.new("Mercenary_Collection")
    bpy.context.scene.collection.children.link(col)

    mats = build_materials()
    body_obj, hand_frames = build_mercenary_body(mats, col)
    pollaxe_obj = build_pollaxe(mats, col, hand_frames, body_obj)

    if ADD_STUDIO_LIGHTING:
        light_col = bpy.data.collections.new("Studio_Lights")
        bpy.context.scene.collection.children.link(light_col)
        setup_studio_lighting(light_col)

    objs = [body_obj, pollaxe_obj]
    total_tris = 0
    total_polys = 0
    print("\n=============== MERCENARY GENERATION REPORT ===============")
    for o in objs:
        t = count_tris(o)
        p = len(o.data.polygons)
        total_tris += t
        total_polys += p
        print(f"  {o.name:18s} : {p:5,d} polygons | {t:6,d} triangles | {len(o.data.materials)} mats")
    print("-----------------------------------------------------------")
    print(f"  {'TOTAL':18s} : {total_polys:5,d} polygons | {total_tris:6,d} triangles")
    print("===========================================================\n")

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
