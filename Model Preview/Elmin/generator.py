"""
Procedural Full-Body 3D Character Generator: Azerbaijani Strongman Elmin Mehdiyev
Target: Unity 3D Game Character (< 60,000 triangles, Y-Up, real-world meters)

Exports (Unity-ready):
  - elmin_mehdiyev_<mode>.obj         (submesh groups, smooth vertex normals, clean UVs)
  - elmin_mehdiyev_<mode>.mtl         (materials referencing 2048x2048 albedo texture)
  - elmin_mehdiyev_<mode>_albedo.png  (2048x2048 procedural PBR albedo texture atlas)
  - elmin_mehdiyev_<mode>.glb         (single-file Binary glTF 2.0 with embedded PBR & PNG)

Dependencies: numpy, pillow  (pip install numpy pillow)
"""

import os
import json
import struct
import time
from collections import Counter
import numpy as np
from PIL import Image

# =============================================================================
# CONFIGURATION
# =============================================================================
OUTFIT_MODE = "both"     # "tshirt", "shirtless", or "both"
OUTPUT_DIR  = "elmin_unity_model"
TEXTURE_RES = 2048       # 2048x2048 PBR Albedo Atlas
EXPORT_OBJ  = True
EXPORT_GLB  = True


# =============================================================================
# 1. VECTORIZED SIGNED DISTANCE FIELD (SDF) PRIMITIVES
# =============================================================================
def smin(a, b, k):
    """Polynomial smooth minimum (organic union)."""
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0.0, 1.0)
    return b * (1.0 - h) + a * h - k * h * (1.0 - h)

def smax(a, b, k):
    """Polynomial smooth maximum (organic subtraction/intersection)."""
    return -smin(-a, -b, k)

def sd_ellipsoid(x, y, z, cx, cy, cz, rx, ry, rz):
    px, py, pz = x - cx, y - cy, z - cz
    k0 = np.sqrt((px / rx)**2 + (py / ry)**2 + (pz / rz)**2 + 1e-12)
    k1 = np.sqrt((px / (rx * rx))**2 + (py / (ry * ry))**2 + (pz / (rz * rz))**2 + 1e-12)
    return k0 * (k0 - 1.0) / k1

def sd_rot_ellipsoid(x, y, z, cx, cy, cz, rx, ry, rz, ax=0.0, ay=0.0, az=0.0):
    px, py, pz = x - cx, y - cy, z - cz
    if az != 0.0:
        c, s = np.cos(-az), np.sin(-az)
        px, py = c * px - s * py, s * px + c * py
    if ay != 0.0:
        c, s = np.cos(-ay), np.sin(-ay)
        px, pz = c * px + s * pz, -s * px + c * pz
    if ax != 0.0:
        c, s = np.cos(-ax), np.sin(-ax)
        py, pz = c * py - s * pz, s * py + c * pz
    k0 = np.sqrt((px / rx)**2 + (py / ry)**2 + (pz / rz)**2 + 1e-12)
    k1 = np.sqrt((px / (rx * rx))**2 + (py / (ry * ry))**2 + (pz / (rz * rz))**2 + 1e-12)
    return k0 * (k0 - 1.0) / k1

def sd_tapered_capsule(x, y, z, a, b, r1, r2):
    ax, ay, az = a
    bx, by, bz = b
    abx, aby, abz = bx - ax, by - ay, bz - az
    apx, apy, apz = x - ax, y - ay, z - az
    ab2 = abx * abx + aby * aby + abz * abz + 1e-12
    t = np.clip((apx * abx + apy * aby + apz * abz) / ab2, 0.0, 1.0)
    dx = apx - abx * t
    dy = apy - aby * t
    dz = apz - abz * t
    r = r1 + (r2 - r1) * t
    return np.sqrt(dx * dx + dy * dy + dz * dz + 1e-12) - r


# =============================================================================
# 2. ELMIN MEHDIYEV ANATOMICAL FULL-BODY & LIKENESS SDF
#    Real-world Unity scale: Y=0.00m (sole) -> Y=1.89m (crown of head)
#    Facing +Z, Natural Strongman A-Pose (ideal for Unity Humanoid / Mixamo rig)
# =============================================================================
def elmin_body_sdf(x, y, z):
    ax = np.abs(x)  # bilateral anatomical symmetry

    # --- A. HEAD & FACE LIKENESS (y: 1.565 -> 1.895) ---
    cranium_back = sd_ellipsoid(ax, y, z, 0.0, 1.766, -0.012, 0.102, 0.120, 0.118)
    crown_dome   = sd_ellipsoid(ax, y, z, 0.0, 1.812, -0.004, 0.084, 0.082, 0.100)
    forehead     = sd_ellipsoid(ax, y, z, 0.0, 1.778,  0.036, 0.088, 0.068, 0.078)
    head = smin(cranium_back, crown_dome, 0.042)
    head = smin(head, forehead, 0.038)

    mid_face  = sd_ellipsoid(ax, y, z, 0.0, 1.700, 0.025, 0.098, 0.080, 0.096)
    lower_jaw = sd_ellipsoid(ax, y, z, 0.0, 1.648, 0.024, 0.088, 0.058, 0.092)
    head = smin(head, mid_face, 0.038)
    head = smin(head, lower_jaw, 0.036)

    # Full rounded malar cheeks
    cheek = sd_rot_ellipsoid(ax, y, z, 0.047, 1.696, 0.072, 0.046, 0.036, 0.040, ay=-0.30)
    head = smin(head, cheek, 0.034)

    # Firm rounded chin & natural strongman submental contour
    chin      = sd_ellipsoid(ax, y, z, 0.0, 1.613, 0.084, 0.042, 0.026, 0.036)
    submental = sd_ellipsoid(ax, y, z, 0.0, 1.596, 0.040, 0.066, 0.026, 0.054)
    head = smin(head, chin, 0.026)
    head = smin(head, submental, 0.028)

    # Smooth masculine brow ridge
    brow = sd_rot_ellipsoid(ax, y, z, 0.034, 1.755, 0.094, 0.042, 0.015, 0.020, az=-0.06, ay=-0.28)
    head = smin(head, brow, 0.024)

    # Sculpted eye sockets & hooded lids (eyeballs sit at x=±0.035, y=1.735, z=0.098, r=0.0145)
    orbit     = sd_ellipsoid(ax, y, z, 0.035, 1.735, 0.108, 0.025, 0.0155, 0.022)
    head = smax(head, -orbit, 0.012)
    upper_lid = sd_rot_ellipsoid(ax, y, z, 0.035, 1.7455, 0.102, 0.023, 0.0082, 0.015, az=-0.07, ay=-0.25)
    lower_lid = sd_rot_ellipsoid(ax, y, z, 0.035, 1.7235, 0.100, 0.022, 0.0078, 0.014, az=0.05, ay=-0.25)
    head = smin(head, upper_lid, 0.009)
    head = smin(head, lower_lid, 0.009)
    eye_aperture = sd_ellipsoid(ax, y, z, 0.035, 1.735, 0.110, 0.019, 0.0102, 0.018)
    head = smax(head, -eye_aperture, 0.005)

    # Strong straight Caucasian nose with full rounded tip, alar wings & nostrils
    nose_root = sd_tapered_capsule(ax, y, z, (0.0, 1.746, 0.098), (0.0, 1.694, 0.128), 0.012, 0.0145)
    nose_tip  = sd_ellipsoid(ax, y, z, 0.0, 1.693, 0.127, 0.017, 0.0135, 0.016)
    nose_wing = sd_ellipsoid(ax, y, z, 0.017, 1.690, 0.114, 0.0115, 0.0095, 0.0125)
    nose = smin(nose_root, nose_tip, 0.010)
    nose = smin(nose, nose_wing, 0.009)
    head = smin(head, nose, 0.013)
    nostril = sd_ellipsoid(ax, y, z, 0.011, 1.682, 0.119, 0.0055, 0.0045, 0.008)
    head = smax(head, -nostril, 0.006)

    # Smooth sculpted lips & subtle confident strongman expression
    upper_lip = sd_rot_ellipsoid(ax, y, z, 0.015, 1.663, 0.106, 0.029, 0.0095, 0.014, az=-0.04, ay=-0.26)
    lower_lip = sd_rot_ellipsoid(ax, y, z, 0.013, 1.651, 0.104, 0.025, 0.0105, 0.014, az=0.04, ay=-0.26)
    head = smin(head, upper_lip, 0.013)
    head = smin(head, lower_lip, 0.013)
    mouth_groove = sd_tapered_capsule(ax, y, z, (0.0, 1.657, 0.121), (0.032, 1.659, 0.110), 0.0075, 0.0065)
    head = smax(head, -mouth_groove, 0.010)
    naso = sd_tapered_capsule(ax, y, z, (0.028, 1.688, 0.116), (0.043, 1.656, 0.106), 0.0055, 0.0045)
    head = smax(head, -naso, 0.010)

    # Close-set ears (pinna + earlobe + concha recess)
    ear_outer = sd_rot_ellipsoid(ax, y, z, 0.099, 1.716, -0.008, 0.014, 0.037, 0.023, ay=0.18, az=-0.05)
    ear_lobe  = sd_ellipsoid(ax, y, z, 0.097, 1.685, -0.004, 0.012, 0.014, 0.015)
    ear = smin(ear_outer, ear_lobe, 0.010)
    ear_bowl = sd_rot_ellipsoid(ax, y, z, 0.108, 1.714, -0.002, 0.010, 0.019, 0.012, ay=0.18)
    ear = smax(ear, -ear_bowl, 0.006)
    head = smin(head, ear, 0.011)

    # Massive thick strongman neck + steep sloping trapezius yoke
    neck  = sd_tapered_capsule(ax, y, z, (0.0, 1.615, -0.016), (0.0, 1.500, -0.018), 0.084, 0.106)
    traps = sd_tapered_capsule(ax, y, z, (0.040, 1.602, -0.038), (0.215, 1.515, -0.020), 0.068, 0.072)
    neck  = smin(neck, traps, 0.045)
    body  = smin(head, neck, 0.024)

    # --- B. TORSO: MASSIVE BARREL CHEST, PECS, STRONGMAN BELLY & BACK ---
    upper_torso = sd_ellipsoid(ax, y, z, 0.0, 1.400, -0.008, 0.248, 0.185, 0.165)
    lats        = sd_rot_ellipsoid(ax, y, z, 0.178, 1.355, -0.040, 0.095, 0.155, 0.098, az=0.18)
    torso       = smin(upper_torso, lats, 0.060)

    # Broad rounded strongman pectorals
    pec = sd_rot_ellipsoid(ax, y, z, 0.122, 1.408, 0.104, 0.126, 0.080, 0.070, ay=-0.20, az=-0.08)
    torso = smin(torso, pec, 0.048)
    sternum_groove = sd_tapered_capsule(ax, y, z, (0.0, 1.460, 0.168), (0.0, 1.358, 0.172), 0.014, 0.016)
    torso = smax(torso, -sternum_groove, 0.022)

    # Heavy sturdy strongman midsection & obliques
    belly_upper = sd_ellipsoid(ax, y, z, 0.0, 1.215, 0.048, 0.232, 0.178, 0.180)
    belly_lower = sd_ellipsoid(ax, y, z, 0.0, 1.080, 0.056, 0.226, 0.138, 0.172)
    oblique     = sd_ellipsoid(ax, y, z, 0.184, 1.140, 0.005, 0.072, 0.145, 0.120)
    torso = smin(torso, belly_upper, 0.072)
    torso = smin(torso, belly_lower, 0.065)
    torso = smin(torso, oblique, 0.058)

    # Navel indentation
    navel = sd_ellipsoid(ax, y, z, 0.0, 1.095, 0.224, 0.015, 0.013, 0.018)
    torso = smax(torso, -navel, 0.010)

    # Muscular upper back, spinal erectors & soft spine furrow
    upper_back = sd_ellipsoid(ax, y, z, 0.108, 1.430, -0.115, 0.115, 0.125, 0.070)
    erector    = sd_tapered_capsule(ax, y, z, (0.062, 1.380, -0.112), (0.055, 1.045, -0.095), 0.062, 0.058)
    torso = smin(torso, upper_back, 0.052)
    torso = smin(torso, erector, 0.052)
    spine_groove = sd_tapered_capsule(ax, y, z, (0.0, 1.490, -0.176), (0.0, 1.030, -0.162), 0.015, 0.014)
    torso = smax(torso, -spine_groove, 0.028)

    # Pelvis & glutes
    pelvis = sd_ellipsoid(ax, y, z, 0.0, 0.960, -0.004, 0.222, 0.128, 0.152)
    glute  = sd_ellipsoid(ax, y, z, 0.108, 0.935, -0.075, 0.118, 0.118, 0.095)
    torso  = smin(torso, pelvis, 0.058)
    torso  = smin(torso, glute, 0.052)
    glute_cleft = sd_tapered_capsule(ax, y, z, (0.0, 0.975, -0.168), (0.0, 0.840, -0.135), 0.015, 0.014)
    torso  = smax(torso, -glute_cleft, 0.020)

    body = smin(body, torso, 0.050)

    # --- C. ARMS & ARTICULATED 5-FINGER HANDS (Natural Strongman A-Pose) ---
    sh = (0.268, 1.468, -0.014)
    el = (0.412, 1.208, -0.024)
    wr = (0.510, 0.962,  0.028)

    deltoid   = sd_rot_ellipsoid(ax, y, z, 0.286, 1.458, -0.012, 0.090, 0.102, 0.088, az=-0.32)
    upper_arm = sd_tapered_capsule(ax, y, z, sh, el, 0.084, 0.072)
    bicep     = sd_rot_ellipsoid(ax, y, z, 0.342, 1.335,  0.008, 0.068, 0.105, 0.066, az=-0.49)
    tricep    = sd_rot_ellipsoid(ax, y, z, 0.340, 1.342, -0.044, 0.066, 0.105, 0.064, az=-0.49)
    arm = smin(deltoid, upper_arm, 0.048)
    arm = smin(arm, bicep, 0.042)
    arm = smin(arm, tricep, 0.042)

    forearm = sd_tapered_capsule(ax, y, z, el, wr, 0.071, 0.047)
    brachio = sd_rot_ellipsoid(ax, y, z, 0.445, 1.132, 0.004, 0.060, 0.088, 0.058, az=-0.38, ax=0.18)
    arm = smin(arm, forearm, 0.036)
    arm = smin(arm, brachio, 0.034)

    # Thick strongman palm, thumb & 4 articulated fingers
    palm      = sd_rot_ellipsoid(ax, y, z, 0.528, 0.896, 0.044, 0.027, 0.058, 0.050, az=-0.22, ax=0.16)
    thumb_pad = sd_ellipsoid(ax, y, z, 0.510, 0.900, 0.080, 0.022, 0.030, 0.022)
    hand = smin(palm, thumb_pad, 0.016)

    th1 = sd_tapered_capsule(ax, y, z, (0.508, 0.900, 0.084), (0.492, 0.858, 0.108), 0.0155, 0.0135)
    th2 = sd_tapered_capsule(ax, y, z, (0.492, 0.858, 0.108), (0.484, 0.828, 0.104), 0.0135, 0.0110)
    hand = smin(hand, smin(th1, th2, 0.006), 0.012)

    finger_specs = [
        ( 0.076, 0.050, 0.038, 0.0125),  # Index
        ( 0.048, 0.056, 0.042, 0.0128),  # Middle
        ( 0.020, 0.051, 0.038, 0.0120),  # Ring
        (-0.006, 0.041, 0.030, 0.0105),  # Pinky
    ]
    for fz, l1, l2, fr in finger_specs:
        k0 = (0.532, 0.848, fz)
        k1 = (0.522, 0.848 - l1, fz + 0.008)
        k2 = (0.502, 0.848 - l1 - l2 * 0.88, fz + 0.004)
        fseg1 = sd_tapered_capsule(ax, y, z, k0, k1, fr, fr * 0.88)
        fseg2 = sd_tapered_capsule(ax, y, z, k1, k2, fr * 0.88, fr * 0.74)
        hand = smin(hand, smin(fseg1, fseg2, 0.005), 0.009)

    arm  = smin(arm, hand, 0.018)
    body = smin(body, arm, 0.052)

    # --- D. LEGS & FEET ---
    hip   = (0.126, 0.885, -0.006)
    knee  = (0.146, 0.505,  0.012)
    ankle = (0.156, 0.115, -0.012)

    thigh     = sd_tapered_capsule(ax, y, z, hip, knee, 0.114, 0.076)
    quad      = sd_rot_ellipsoid(ax, y, z, 0.145, 0.695,  0.032, 0.088, 0.155, 0.084, az=-0.04)
    hamstring = sd_ellipsoid(ax, y, z, 0.132, 0.690, -0.032, 0.082, 0.150, 0.078)
    leg = smin(thigh, quad, 0.038)
    leg = smin(leg, hamstring, 0.038)

    patella = sd_ellipsoid(ax, y, z, 0.146, 0.508, 0.074, 0.036, 0.038, 0.024)
    leg = smin(leg, patella, 0.020)

    shin = sd_tapered_capsule(ax, y, z, knee, ankle, 0.072, 0.047)
    calf = sd_ellipsoid(ax, y, z, 0.156, 0.355, -0.034, 0.068, 0.110, 0.068)
    leg  = smin(leg, shin, 0.030)
    leg  = smin(leg, calf, 0.032)

    ankle_bump = sd_ellipsoid(ax, y, z, 0.156, 0.115, -0.010, 0.052, 0.026, 0.046)
    leg = smin(leg, ankle_bump, 0.016)

    heel     = sd_ellipsoid(ax, y, z, 0.158, 0.056, -0.028, 0.042, 0.034, 0.046)
    midfoot  = sd_tapered_capsule(ax, y, z, (0.158, 0.060, -0.020), (0.168, 0.045, 0.125), 0.044, 0.048)
    instep   = sd_rot_ellipsoid(ax, y, z, 0.162, 0.074, 0.042, 0.044, 0.032, 0.068, ax=0.28)
    forefoot = sd_ellipsoid(ax, y, z, 0.168, 0.044, 0.125, 0.052, 0.022, 0.052)
    foot = smin(heel, midfoot, 0.022)
    foot = smin(foot, instep, 0.020)
    foot = smin(foot, forefoot, 0.018)

    big_toe    = sd_ellipsoid(ax, y, z, 0.138, 0.040, 0.175, 0.015, 0.013, 0.022)
    other_toes = sd_rot_ellipsoid(ax, y, z, 0.176, 0.038, 0.165, 0.030, 0.012, 0.022, ay=-0.25)
    foot = smin(foot, big_toe, 0.008)
    foot = smin(foot, other_toes, 0.008)
    foot = smax(foot, 0.024 - y, 0.006)

    leg  = smin(leg, foot, 0.022)
    body = smin(body, leg, 0.048)
    return body


# =============================================================================
# 3. ADAPTIVE SURFACE NETS + TAUBIN SMOOTHING + SDF PROJECTION
# =============================================================================
def make_adaptive_axis(vmin, vmax, base_step, dense_regions):
    u = np.linspace(vmin, vmax, 2400)
    density = np.ones_like(u) / base_step
    for center, hw, boost in dense_regions:
        d = np.clip(np.abs(u - center) / hw, 0.0, 1.0)
        w = 0.5 * (1.0 + np.cos(np.pi * d))
        density += (boost - 1.0) * w / base_step
    cdf = np.cumsum(density)
    cdf = (cdf - cdf[0]) / (cdf[-1] - cdf[0])
    total_pts = int(round(np.trapezoid(density, u))) + 1
    return np.interp(np.linspace(0.0, 1.0, total_pts), cdf, u)

def surface_nets(xs, ys, zs, vals):
    """Vectorized Naive Surface Nets on a non-uniform 3D rectilinear grid."""
    Nx, Ny, Nz = vals.shape
    inside = vals < 0.0

    s = (inside[:-1, :-1, :-1].astype(np.uint8) + inside[1:, :-1, :-1] +
         inside[:-1, 1:, :-1] + inside[1:, 1:, :-1] +
         inside[:-1, :-1, 1:] + inside[1:, :-1, 1:] +
         inside[:-1, 1:, 1:]  + inside[1:, 1:, 1:])
    active = (s > 0) & (s < 8)
    ai, aj, ak = np.nonzero(active)
    num_v = len(ai)
    cell_to_v = np.full((Nx - 1, Ny - 1, Nz - 1), -1, dtype=np.int32)
    cell_to_v[ai, aj, ak] = np.arange(num_v, dtype=np.int32)

    corners = [(0,0,0),(1,0,0),(0,1,0),(1,1,0),(0,0,1),(1,0,1),(0,1,1),(1,1,1)]
    edges   = [(0,1),(2,3),(4,5),(6,7),(0,2),(1,3),(4,6),(5,7),(0,4),(1,5),(2,6),(3,7)]
    v_sum = np.zeros((num_v, 3), dtype=np.float64)
    v_cnt = np.zeros(num_v, dtype=np.float64)

    for e0, e1 in edges:
        dx0, dy0, dz0 = corners[e0]
        dx1, dy1, dz1 = corners[e1]
        v0 = vals[ai + dx0, aj + dy0, ak + dz0]
        v1 = vals[ai + dx1, aj + dy1, ak + dz1]
        cross = (v0 < 0.0) != (v1 < 0.0)
        if not np.any(cross):
            continue
        idx = np.nonzero(cross)[0]
        denom = v0[idx] - v1[idx]
        t = np.clip(v0[idx] / np.where(np.abs(denom) < 1e-12, 1e-12, denom), 0.0, 1.0)
        v_sum[idx, 0] += xs[ai[idx] + dx0] + t * (xs[ai[idx] + dx1] - xs[ai[idx] + dx0])
        v_sum[idx, 1] += ys[aj[idx] + dy0] + t * (ys[aj[idx] + dy1] - ys[aj[idx] + dy0])
        v_sum[idx, 2] += zs[ak[idx] + dz0] + t * (zs[ak[idx] + dz1] - zs[ak[idx] + dz0])
        v_cnt[idx] += 1.0

    verts = v_sum / np.maximum(v_cnt[:, None], 1.0)
    quads_list = []

    ex_i, ex_j, ex_k = np.nonzero(inside[:-1, 1:-1, 1:-1] != inside[1:, 1:-1, 1:-1])
    ex_j += 1; ex_k += 1
    if len(ex_i):
        q0, q1 = cell_to_v[ex_i, ex_j-1, ex_k-1], cell_to_v[ex_i, ex_j, ex_k-1]
        q2, q3 = cell_to_v[ex_i, ex_j, ex_k],     cell_to_v[ex_i, ex_j-1, ex_k]
        flip = inside[ex_i, ex_j, ex_k]
        quads_list.append(np.where(flip[:, None], np.stack([q0,q1,q2,q3],1), np.stack([q0,q3,q2,q1],1)))

    ey_i, ey_j, ey_k = np.nonzero(inside[1:-1, :-1, 1:-1] != inside[1:-1, 1:, 1:-1])
    ey_i += 1; ey_k += 1
    if len(ey_i):
        q0, q1 = cell_to_v[ey_i-1, ey_j, ey_k-1], cell_to_v[ey_i-1, ey_j, ey_k]
        q2, q3 = cell_to_v[ey_i, ey_j, ey_k],     cell_to_v[ey_i, ey_j, ey_k-1]
        flip = inside[ey_i, ey_j, ey_k]
        quads_list.append(np.where(flip[:, None], np.stack([q0,q1,q2,q3],1), np.stack([q0,q3,q2,q1],1)))

    ez_i, ez_j, ez_k = np.nonzero(inside[1:-1, 1:-1, :-1] != inside[1:-1, 1:-1, 1:])
    ez_i += 1; ez_j += 1
    if len(ez_i):
        q0, q1 = cell_to_v[ez_i-1, ez_j-1, ez_k], cell_to_v[ez_i, ez_j-1, ez_k]
        q2, q3 = cell_to_v[ez_i, ez_j, ez_k],     cell_to_v[ez_i-1, ez_j, ez_k]
        flip = inside[ez_i, ez_j, ez_k]
        quads_list.append(np.where(flip[:, None], np.stack([q0,q1,q2,q3],1), np.stack([q0,q3,q2,q1],1)))

    quads = np.concatenate(quads_list, axis=0)
    return verts, quads

def taubin_smooth(verts, quads, iterations=4, lam=0.45, mu=-0.47):
    v = verts.copy()
    n = len(v)
    edges = np.vstack([quads[:, [0,1]], quads[:, [1,2]], quads[:, [2,3]], quads[:, [3,0]]])
    u_idx, w_idx = edges[:, 0], edges[:, 1]
    deg = np.maximum(np.bincount(u_idx, minlength=n).astype(np.float64), 1.0)
    for _ in range(iterations):
        for factor in (lam, mu):
            nb_sum = np.zeros_like(v)
            np.add.at(nb_sum, u_idx, v[w_idx])
            v = v + factor * (nb_sum / deg[:, None] - v)
    return v

def project_to_sdf(verts, sdf_fn, steps=2, eps=1.5e-3):
    v = verts.copy()
    for _ in range(steps):
        x, y, z = v[:, 0], v[:, 1], v[:, 2]
        f = sdf_fn(x, y, z)
        gx = (sdf_fn(x + eps, y, z) - sdf_fn(x - eps, y, z)) / (2.0 * eps)
        gy = (sdf_fn(x, y + eps, z) - sdf_fn(x, y - eps, z)) / (2.0 * eps)
        gz = (sdf_fn(x, y, z + eps) - sdf_fn(x, y, z - eps)) / (2.0 * eps)
        g2 = gx * gx + gy * gy + gz * gz + 1e-12
        step = np.clip(f / g2, -0.015, 0.015)
        v[:, 0] -= step * gx
        v[:, 1] -= step * gy
        v[:, 2] -= step * gz
    return v

def compute_vertex_normals(verts, tris):
    v0, v1, v2 = verts[tris[:, 0]], verts[tris[:, 1]], verts[tris[:, 2]]
    fn = np.cross(v1 - v0, v2 - v0)
    vn = np.zeros_like(verts)
    np.add.at(vn, tris[:, 0], fn)
    np.add.at(vn, tris[:, 1], fn)
    np.add.at(vn, tris[:, 2], fn)
    return vn / (np.linalg.norm(vn, axis=1, keepdims=True) + 1e-12)


# =============================================================================
# 4. CLOTHING & ACCESSORY SUBMESH GENERATORS
# =============================================================================
def clip_mesh_by_scalar(verts, tris, field):
    """Exact marching-squares boundary clipping for razor-sharp cloth hems."""
    v_list = list(verts)
    edge_cache = {}
    def interp_edge(i0, i1):
        key = (min(i0, i1), max(i0, i1))
        if key in edge_cache:
            return edge_cache[key]
        f0, f1 = field[i0], field[i1]
        t = np.clip(f0 / (f0 - f1 + 1e-12), 0.0, 1.0)
        idx = len(v_list)
        v_list.append(verts[i0] * (1.0 - t) + verts[i1] * t)
        edge_cache[key] = idx
        return idx

    out_tris = []
    for a, b, c in tris:
        fa, fb, fc = field[a] >= 0.0, field[b] >= 0.0, field[c] >= 0.0
        cnt = int(fa) + int(fb) + int(fc)
        if cnt == 3:
            out_tris.append([a, b, c])
        elif cnt == 1:
            i0, i1, i2 = (a, b, c) if fa else ((b, c, a) if fb else (c, a, b))
            out_tris.append([i0, interp_edge(i0, i1), interp_edge(i0, i2)])
        elif cnt == 2:
            o0, i1, i2 = (a, b, c) if (not fa) else ((b, c, a) if (not fb) else (c, a, b))
            p01, p02 = interp_edge(o0, i1), interp_edge(o0, i2)
            out_tris.append([p01, i1, i2])
            out_tris.append([p01, i2, p02])

    out_tris = np.array(out_tris, dtype=np.int32)
    used, inv = np.unique(out_tris, return_inverse=True)
    return np.array(v_list, dtype=np.float64)[used], inv.reshape(-1, 3)

def thicken_boundary_shell(verts, tris, sdf_fn, offset=0.007, rim_inward=0.007):
    eps = 1.5e-3
    x, y, z = verts[:, 0], verts[:, 1], verts[:, 2]
    gx = (sdf_fn(x + eps, y, z) - sdf_fn(x - eps, y, z)) / (2.0 * eps)
    gy = (sdf_fn(x, y + eps, z) - sdf_fn(x, y - eps, z)) / (2.0 * eps)
    gz = (sdf_fn(x, y, z + eps) - sdf_fn(x, y, z - eps)) / (2.0 * eps)
    gn = np.stack([gx, gy, gz], axis=1)
    gn /= (np.linalg.norm(gn, axis=1, keepdims=True) + 1e-12)

    wrinkle = 0.0012 * np.sin(y * 65.0 + np.abs(x) * 18.0) * np.exp(-((y - 1.24) / 0.16)**2)
    outer_v = verts + gn * (offset + wrinkle[:, None])

    dir_edges = Counter()
    for a, b, c in tris:
        dir_edges[(a, b)] += 1; dir_edges[(b, c)] += 1; dir_edges[(c, a)] += 1
    bnd_edges = [(u, v) for (u, v) in dir_edges if dir_edges[(v, u)] == 0]
    if not bnd_edges:
        return outer_v, tris

    bnd_verts = sorted(set(u for u, v in bnd_edges) | set(v for u, v in bnd_edges))
    map_in, extra_v = {}, []
    base = len(outer_v)
    for bv in bnd_verts:
        map_in[bv] = base + len(extra_v)
        extra_v.append(outer_v[bv] - gn[bv] * rim_inward)

    rim_tris = []
    for u, v in bnd_edges:
        ui, vi = map_in[u], map_in[v]
        rim_tris.extend([[u, ui, v], [v, ui, vi]])

    return np.vstack([outer_v, np.array(extra_v)]), np.vstack([tris, np.array(rim_tris, dtype=np.int32)])

def build_eyes():
    def sphere_eye(cx, cy, cz, r, n_lon=16, n_lat=10):
        verts, uvs = [], []
        for j in range(n_lat + 1):
            v = j / n_lat
            phi = np.pi * v
            for i in range(n_lon + 1):
                u = i / n_lon
                theta = 2.0 * np.pi * u
                sx, sy, sz = np.sin(phi)*np.cos(theta), np.sin(phi)*np.sin(theta), np.cos(phi)
                verts.append([cx + r*sx, cy + r*sy, cz + r*sz])
                uvs.append([0.5 + 0.48 * sx, 0.5 + 0.48 * sy if sz > 0 else 0.5 + 0.48 * np.sign(sy + 1e-6)])
        tris = []
        stride = n_lon + 1
        for j in range(n_lat):
            for i in range(n_lon):
                a, b, c, d = j*stride+i, j*stride+i+1, (j+1)*stride+i, (j+1)*stride+i+1
                if j > 0: tris.append([a, b, c])
                if j < n_lat - 1: tris.append([b, d, c])
        return np.array(verts), np.array(tris, dtype=np.int32), np.array(uvs)

    vL, tL, uvL = sphere_eye( 0.035, 1.735, 0.0980, 0.0145)
    vR, tR, uvR = sphere_eye(-0.035, 1.735, 0.0980, 0.0145)
    return np.vstack([vL, vR]), np.vstack([tL, tR + len(vL)]), np.vstack([uvL, uvR])

def build_fitted_tshirt(body_verts, body_tris, sdf_fn):
    x, y, z = body_verts[:, 0], body_verts[:, 1], body_verts[:, 2]
    ax = np.abs(x)
    f_hem = y - (1.005 - 0.015 * np.clip(z / 0.20, 0.0, 1.0))

    neck_dist = np.sqrt((ax / 0.104)**2 + ((z + 0.014) / 0.108)**2)
    collar_y = 1.564 - 0.056 * np.clip(z / 0.11, 0.0, 1.0) + 0.16 * np.maximum(0.0, neck_dist - 0.90)
    f_collar = np.minimum(1.635 - y, collar_y - y)

    u_vec = np.array([0.412 - 0.268, 1.208 - 1.468, -0.024 - (-0.014)])
    u_vec /= np.linalg.norm(u_vec)
    s_arm = (ax - 0.268) * u_vec[0] + (y - 1.468) * u_vec[1] + (z + 0.014) * u_vec[2]
    f_sleeve = np.where(ax > 0.285, 0.174 - s_arm, 0.25)
    f_not_forearm = np.where((ax > 0.335) & (y < 1.24), -0.10, 0.25)

    field = np.minimum(np.minimum(f_hem, f_collar), np.minimum(f_sleeve, f_not_forearm))
    sv, st = clip_mesh_by_scalar(body_verts, body_tris, field)
    sv, st = thicken_boundary_shell(sv, st, sdf_fn, offset=0.0075, rim_inward=0.007)
    return sv, st

def build_athletic_shorts(sdf_fn):
    xs = np.linspace(-0.34, 0.34, 40)
    ys = np.linspace(0.495, 1.055, 32)
    zs = np.linspace(-0.24, 0.28, 30)
    X, Y, Z = np.meshgrid(xs, ys, zs, indexing='ij')

    def shorts_sdf(x, y, z):
        ax = np.abs(x)
        waist_pelvis = sd_tapered_capsule(ax, y, z, (0.0, 1.035, 0.022), (0.0, 0.875, 0.004), 0.222, 0.232)
        hip_oval     = sd_ellipsoid(ax, y, z, 0.0, 0.955, 0.012, 0.238, 0.125, 0.188)
        upper = smin(waist_pelvis, hip_oval, 0.032)

        lx_c = 0.132 + 0.022 * np.clip((0.90 - y) / 0.40, 0.0, 1.0)
        lz_c = 0.004 + 0.010 * np.clip((0.90 - y) / 0.40, 0.0, 1.0)
        ang  = np.arctan2(z - lz_c, ax - lx_c)
        fold = 0.0060 * np.sin(5.0 * ang + 1.2 * y) * np.clip((0.95 - y) / 0.35, 0.0, 1.0)
        leg_r = 0.120 + 0.010 * np.clip((0.88 - y) / 0.38, 0.0, 1.0) + fold
        leg_tube = smax(np.sqrt((ax - lx_c)**2 + (z - lz_c)**2 + 1e-12) - leg_r, y - 0.96, 0.04)

        d = smin(upper, leg_tube, 0.045)
        d = np.minimum(d, sdf_fn(x, y, z) - 0.010)
        return d - 0.0045 * np.exp(-((y - 1.022) / 0.015)**2)

    V = shorts_sdf(X, Y, Z)
    sv, sq = surface_nets(xs, ys, zs, V)
    sv = taubin_smooth(sv, sq, iterations=3)
    sv = project_to_sdf(sv, shorts_sdf, steps=2)
    st = np.vstack([sq[:, [0, 1, 2]], sq[:, [0, 2, 3]]])

    y, z = sv[:, 1], sv[:, 2]
    top_y = 1.036 - 0.036 * np.clip(z / 0.22, 0.0, 1.0)
    sv, st = clip_mesh_by_scalar(sv, st, np.minimum(top_y - y, y - 0.515))
    sv, st = thicken_boundary_shell(sv, st, shorts_sdf, offset=0.002, rim_inward=0.010)
    return sv, st

def build_striped_slides():
    all_v, all_t, all_uv = [], [], []
    v_off = 0
    for side in (-1.0, 1.0):
        n_ring = 28
        thetas = np.linspace(0, 2*np.pi, n_ring, endpoint=False)
        v_len  = 0.065 + 0.140 * np.sin(thetas)
        half_w = 0.049 + 0.011 * np.sin(thetas) + 0.004 * np.cos(2*thetas)
        u_lat  = half_w * np.cos(thetas)

        z_prof = [0.000, 0.010, 0.025, 0.022]
        s_prof = [0.96,  1.02,  1.00,  0.88]
        sole_v, sole_uv = [], []
        for ri, (yh, sc) in enumerate(zip(z_prof, s_prof)):
            for ti in range(n_ring):
                rocker = 0.008 * max(0.0, (v_len[ti] - 0.14) / 0.07)**2
                cx = side * (0.158 + 0.012 * ((v_len[ti] + 0.07) / 0.27))
                sole_v.append([cx + side * u_lat[ti] * sc, yh + rocker, v_len[ti]*sc + 0.065*(1.0 - sc)])
                sole_uv.append([0.05 + 0.40 * (ti / n_ring), 0.05 + 0.35 * (ri / 3.0)])

        cx_mid = side * 0.164
        idx_bot = len(sole_v); sole_v.append([cx_mid, 0.000, 0.065]); sole_uv.append([0.25, 0.05])
        idx_top = len(sole_v); sole_v.append([cx_mid, 0.022, 0.065]); sole_uv.append([0.25, 0.38])

        sole_t = []
        for ri in range(3):
            for ti in range(n_ring):
                tn = (ti + 1) % n_ring
                a, b, c, d = ri*n_ring+ti, ri*n_ring+tn, (ri+1)*n_ring+tn, (ri+1)*n_ring+ti
                sole_t.extend([[a,b,c],[a,c,d]] if side > 0 else [[a,c,b],[a,d,c]])
        for ti in range(n_ring):
            tn = (ti + 1) % n_ring
            if side > 0:
                sole_t.extend([[idx_bot, tn, ti], [idx_top, 3*n_ring+ti, 3*n_ring+tn]])
            else:
                sole_t.extend([[idx_bot, ti, tn], [idx_top, 3*n_ring+tn, 3*n_ring+ti]])
        all_v.append(np.array(sole_v)); all_uv.append(np.array(sole_uv)); all_t.append(np.array(sole_t) + v_off)
        v_off += len(sole_v)

        nu, nv = 18, 10
        strap_v, strap_uv = [], []
        for ah0, hw0, y0, is_out in [(0.076, 0.054, 0.021, True), (0.070, 0.049, 0.019, False)]:
            for j in range(nv + 1):
                vf = j / nv
                zf = 0.030 + 0.100 * vf
                arch_h = ah0 - 0.018 * vf
                half_w_s = hw0 + 0.006 * vf
                cx_s = side * (0.161 + 0.006 * vf)
                for i in range(nu + 1):
                    uf = i / nu
                    ang = (uf - 0.5) * np.pi
                    strap_v.append([cx_s + side * half_w_s * np.sin(ang), y0 + arch_h * (np.cos(ang)**0.82), zf])
                    strap_uv.append([uf, 0.52 + 0.44 * vf] if is_out else [0.25, 0.20])

        n_outer = (nv + 1) * (nu + 1)
        stride = nu + 1
        strap_t = []
        for j in range(nv):
            for i in range(nu):
                a, b, c, d = j*stride+i, j*stride+i+1, (j+1)*stride+i+1, (j+1)*stride+i
                if side > 0:
                    strap_t.extend([[a,c,b],[a,d,c],[n_outer+a,n_outer+b,n_outer+c],[n_outer+a,n_outer+c,n_outer+d]])
                else:
                    strap_t.extend([[a,b,c],[a,c,d],[n_outer+a,n_outer+c,n_outer+b],[n_outer+a,n_outer+d,n_outer+c]])
        for j_edge, flip_r in [(0, True), (nv, False)]:
            for i in range(nu):
                a, b = j_edge*stride+i, j_edge*stride+i+1
                ai, bi = n_outer+a, n_outer+b
                strap_t.extend([[a,b,bi],[a,bi,ai]] if ((side > 0) ^ flip_r) else [[a,bi,b],[a,ai,bi]])
        all_v.append(np.array(strap_v)); all_uv.append(np.array(strap_uv)); all_t.append(np.array(strap_t) + v_off)
        v_off += len(strap_v)
    return np.vstack(all_v), np.vstack(all_t), np.vstack(all_uv)

def build_silver_chain(sdf_fn, n_links=36):
    ts = np.linspace(0, 2*np.pi, n_links, endpoint=False)
    centers = []
    for t in ts:
        x = 0.122 * np.sin(t)
        z = -0.008 + 0.128 * np.cos(t)
        y = 1.558 - 0.040 * np.clip(np.cos(t), -0.3, 1.0) + 0.036 * np.clip(-np.cos(t), 0.0, 1.0)
        p = np.array([x, y, z], dtype=np.float64)
        eps = 2e-3
        for _ in range(4):
            f = sdf_fn(p[0], p[1], p[2]) - 0.0125
            g = np.array([
                sdf_fn(p[0]+eps, p[1], p[2]) - sdf_fn(p[0]-eps, p[1], p[2]),
                sdf_fn(p[0], p[1]+eps, p[2]) - sdf_fn(p[0], p[1]-eps, p[2]),
                sdf_fn(p[0], p[1], p[2]+eps) - sdf_fn(p[0], p[1], p[2]-eps),
            ]) / (2.0 * eps)
            p = p - np.clip(f / (np.dot(g, g) + 1e-12), -0.025, 0.025) * g
        centers.append(p)
    centers = np.array(centers)

    all_v, all_t, all_uv = [], [], []
    v_off = 0
    nu, nv = 8, 5
    R_maj, R_min = 0.0135, 0.0046
    for idx in range(n_links):
        p = centers[idx]
        tang = centers[(idx + 1) % n_links] - centers[(idx - 1) % n_links]
        tang /= (np.linalg.norm(tang) + 1e-12)
        n_out = np.array([p[0], 0.40, p[2] + 0.01])
        n_out -= np.dot(n_out, tang) * tang
        n_out /= (np.linalg.norm(n_out) + 1e-12)
        binorm = np.cross(tang, n_out)

        twist = 0.36 if (idx % 2 == 0) else -0.36
        ct, st_w = np.cos(twist), np.sin(twist)
        e1, e2, e3 = tang, ct*binorm + st_w*n_out, -st_w*binorm + ct*n_out

        lv, luv = [], []
        for i in range(nu):
            a = 2.0 * np.pi * i / nu
            ca, sa = np.cos(a), np.sin(a)
            r_dir = ca * e1 + sa * e2
            for j in range(nv):
                b = 2.0 * np.pi * j / nv
                lv.append(p + R_maj*1.15*ca*e1 + R_maj*0.72*sa*e2 + R_min*(np.cos(b)*r_dir + np.sin(b)*e3))
                luv.append([i / nu, j / nv])
        lt = []
        for i in range(nu):
            inext = (i + 1) % nu
            for j in range(nv):
                jnext = (j + 1) % nv
                a0, a1, a2, a3 = i*nv+j, inext*nv+j, inext*nv+jnext, i*nv+jnext
                lt.extend([[a0, a1, a2], [a0, a2, a3]])
        all_v.append(np.array(lv)); all_uv.append(np.array(luv)); all_t.append(np.array(lt) + v_off)
        v_off += len(lv)
    return np.vstack(all_v), np.vstack(all_t), np.vstack(all_uv)

def cull_covered_body_tris(verts, tris, mode="tshirt"):
    c = (verts[tris[:, 0]] + verts[tris[:, 1]] + verts[tris[:, 2]]) / 3.0
    ax, y, z = np.abs(c[:, 0]), c[:, 1], c[:, 2]
    top_shorts = 1.000 - 0.036 * np.clip(z / 0.22, 0.0, 1.0)
    in_shorts = (y > 0.555) & (y < top_shorts) & (ax < 0.28)
    if mode == "tshirt":
        neck_dist = np.sqrt((ax / 0.104)**2 + ((z + 0.014) / 0.108)**2)
        collar_y = 1.532 - 0.056 * np.clip(z / 0.11, 0.0, 1.0) + 0.16 * np.maximum(0.0, neck_dist - 0.90)
        u_vec = np.array([0.412 - 0.268, 1.208 - 1.468, -0.024 - (-0.014)])
        u_vec /= np.linalg.norm(u_vec)
        s_arm = (ax - 0.268) * u_vec[0] + (y - 1.468) * u_vec[1] + (z + 0.014) * u_vec[2]
        in_shirt = (
            (y > 1.038) &
            (y < np.minimum(1.605, collar_y)) &
            ((ax <= 0.285) | ((ax <= 0.335) & (s_arm < 0.145)) | ((y >= 1.24) & (s_arm < 0.145)))
        )
        hidden = in_shorts | in_shirt
    else:
        hidden = in_shorts
    kept = tris[~hidden]
    used, inv = np.unique(kept, return_inverse=True)
    return verts[used], inv.reshape(-1, 3)


# =============================================================================
# 5. SEAM-FREE UV UNWRAPPING & 2048x2048 PBR ALBEDO TEXTURE ATLAS BAKER
# =============================================================================
def split_uv_seams(verts, tris, u_local, v_local, u_range, v_range):
    u_min, u_max = u_range
    v_min, v_max = v_range
    new_v = list(verts)
    new_uv = list(np.stack([u_min + u_local * (u_max - u_min),
                            v_min + v_local * (v_max - v_min)], axis=1))
    new_t = tris.copy()
    seam_cache = {}

    for ti in range(len(new_t)):
        idx = new_t[ti]
        us = u_local[idx]
        if (us.max() - us.min()) > 0.5:
            for k in range(3):
                if us[k] < 0.5:
                    vi = int(idx[k])
                    if vi not in seam_cache:
                        seam_cache[vi] = len(new_v)
                        new_v.append(verts[vi])
                        new_uv.append([u_max, v_min + v_local[vi] * (v_max - v_min)])
                    new_t[ti, k] = seam_cache[vi]

    return np.array(new_v, dtype=np.float64), new_t, np.array(new_uv, dtype=np.float64)

def unwrap_body_mesh(verts, tris):
    tri_y = verts[tris, 1].mean(axis=1)
    head_mask = tri_y >= 1.565
    parts = []

    if np.any(head_mask):
        ht = tris[head_mask]
        used, inv = np.unique(ht, return_inverse=True)
        hv, ht_c = verts[used], inv.reshape(-1, 3)
        theta = np.arctan2(hv[:, 0], hv[:, 2] + 0.005)
        u_loc = np.clip(0.5 + theta / (2.0 * np.pi), 0.0, 1.0)
        v_loc = np.clip((hv[:, 1] - 1.555) / (1.905 - 1.555), 0.0, 1.0)
        parts.append(split_uv_seams(hv, ht_c, u_loc, v_loc, (0.02, 0.48), (0.52, 0.98)))

    if np.any(~head_mask):
        bt = tris[~head_mask]
        used, inv = np.unique(bt, return_inverse=True)
        bv, bt_c = verts[used], inv.reshape(-1, 3)
        theta = np.arctan2(bv[:, 0], bv[:, 2] + 0.005)
        u_loc = np.clip(0.5 + theta / (2.0 * np.pi), 0.0, 1.0)
        v_loc = np.clip(bv[:, 1] / 1.60, 0.0, 1.0)
        parts.append(split_uv_seams(bv, bt_c, u_loc, v_loc, (0.52, 0.98), (0.52, 0.98)))

    vs, ts, uvs = [], [], []
    off = 0
    for v, t, uv in parts:
        vs.append(v); ts.append(t + off); uvs.append(uv); off += len(v)
    return np.vstack(vs), np.vstack(ts), np.vstack(uvs)

def unwrap_shirt_mesh(verts, tris):
    x, y, z = verts[:, 0], verts[:, 1], verts[:, 2]
    ax = np.abs(x)
    u_vec = np.array([0.412 - 0.268, 1.208 - 1.468, -0.024 - (-0.014)])
    u_vec /= np.linalg.norm(u_vec)
    s_arm = (ax - 0.268) * u_vec[0] + (y - 1.468) * u_vec[1] + (z + 0.014) * u_vec[2]

    is_stripe = (ax > 0.285) & (np.abs(s_arm - 0.145) < 0.009) & (z > -0.03)
    theta = np.arctan2(x, z + 0.01)
    u_loc = np.clip(0.5 + theta / (2.0 * np.pi), 0.0, 1.0)
    v_loc = np.where(is_stripe, 0.93, np.clip((y - 0.98) / 0.66, 0.0, 0.84))
    return split_uv_seams(verts, tris, u_loc, v_loc, (0.02, 0.24), (0.02, 0.48))

def unwrap_shorts_mesh(verts, tris):
    x, y, z = verts[:, 0], verts[:, 1], verts[:, 2]
    theta = np.arctan2(x, z + 0.005)
    u_loc = np.clip(0.5 + theta / (2.0 * np.pi), 0.0, 1.0)
    v_loc = np.clip((y - 0.50) / 0.56, 0.0, 1.0)
    return split_uv_seams(verts, tris, u_loc, v_loc, (0.26, 0.48), (0.02, 0.48))

def bake_albedo_atlas(res=2048, shirtless=False):
    img = np.full((res, res, 3), [182, 134, 110], dtype=np.float32)

    def paint_rect(u0, u1, v0, v1, fn):
        ix0, ix1 = int(round(u0 * res)), int(round(u1 * res))
        iy0, iy1 = int(round((1.0 - v1) * res)), int(round((1.0 - v0) * res))
        bx0, bx1 = max(0, ix0 - 8), min(res, ix1 + 8)
        by0, by1 = max(0, iy0 - 8), min(res, iy1 + 8)
        xs = (np.arange(bx0, bx1) + 0.5 - ix0) / max(1, ix1 - ix0)
        ys = 1.0 - (np.arange(by0, by1) + 0.5 - iy0) / max(1, iy1 - iy0)
        U, V = np.meshgrid(np.clip(xs, 0.0, 1.0), np.clip(ys, 0.0, 1.0))
        img[by0:by1, bx0:bx1] = np.clip(fn(U, V), 0, 255)

    # 1. Q1: HEAD & FACE
    def face_tex(U, V):
        theta = (U - 0.5) * 2.0 * np.pi
        ath = np.abs(theta)
        y = 1.555 + V * (1.905 - 1.555)

        col = np.zeros(U.shape + (3,), dtype=np.float32)
        col[..., 0], col[..., 1], col[..., 2] = 188.0, 138.0, 114.0

        s_th, c_th = np.sin(theta), np.cos(theta)
        pores = (np.sin(s_th * 42.0 + y * 240.0) * np.cos(c_th * 42.0 - y * 190.0) * 3.0 +
                 np.sin(theta * 28.0 + y * 520.0) * 1.8)
        col += pores[..., None]

        cheek = np.exp(-((ath - 0.52) / 0.28)**2 - ((y - 1.696) / 0.032)**2)
        nose  = np.exp(-(ath / 0.16)**2 - ((y - 1.695) / 0.025)**2)
        ear   = np.exp(-((ath - 1.58) / 0.22)**2 - ((y - 1.712) / 0.035)**2)
        warm  = np.clip(cheek * 0.55 + nose * 0.65 + ear * 0.45, 0.0, 1.0)
        col[..., 0] += warm * 14.0; col[..., 1] -= warm * 4.5; col[..., 2] -= warm * 5.0

        # Thick dark arched eyebrows
        brow_y = 1.754 + 0.0055 * np.sin(np.clip((ath - 0.11) / 0.42, 0.0, 1.0) * np.pi)
        brow_hair = 0.72 + 0.28 * np.sin(theta * 180.0 + y * 480.0)
        brow = (np.exp(-((y - brow_y) / 0.0052)**2) *
                np.exp(-((ath - 0.34) / 0.20)**4) *
                (ath < 0.68).astype(np.float32) * brow_hair)
        col = col * (1.0 - 0.90 * brow[..., None]) + np.array([28.0, 20.0, 17.0]) * (0.90 * brow[..., None])

        # Orbital depth & lash line
        eye_sh = np.exp(-((ath - 0.34) / 0.19)**2 - ((y - 1.735) / 0.012)**2)
        lash   = np.exp(-((ath - 0.34) / 0.16)**4 - ((y - 1.742) / 0.0025)**2)
        col *= (1.0 - 0.22 * eye_sh[..., None] - 0.42 * lash[..., None])

        # Warm masculine lips & subtle confident grin crease
        lip = np.exp(-(ath / 0.27)**3) * np.exp(-((y - 1.657) / 0.0095)**2)
        col = col * (1.0 - 0.68 * lip[..., None]) + np.array([154.0, 95.0, 85.0]) * (0.68 * lip[..., None])
        mouth_c = np.exp(-(ath / 0.26)**4) * np.exp(-((y - 1.657 - 0.003*(ath/0.26)**2) / 0.0020)**2)
        col *= (1.0 - 0.58 * mouth_c[..., None])

        # Subtle 5-o'clock beard/mustache stubble shadow
        stubble_area = (np.exp(-(ath / 0.78)**2) * np.exp(-((y - 1.640) / 0.036)**2) *
                        (1.0 - lip) * np.clip((1.682 - y) / 0.010, 0.0, 1.0))
        stubble_dots = 0.5 + 0.5 * np.sin(theta * 290.0) * np.cos(y * 1450.0)
        stubble = np.clip(stubble_area * (0.55 + 0.45 * stubble_dots), 0.0, 1.0)
        col = col * (1.0 - 0.18 * stubble[..., None]) + np.array([68.0, 54.0, 48.0]) * (0.18 * stubble[..., None])

        nostril = np.exp(-((ath - 0.095) / 0.055)**2 - ((y - 1.682) / 0.0055)**2)
        col *= (1.0 - 0.55 * nostril[..., None])
        return col

    paint_rect(0.02, 0.48, 0.52, 0.98, face_tex)

    # 2. Q2: BODY SKIN (+ realistic strongman chest/belly hair in shirtless mode)
    def body_tex(U, V):
        theta = (U - 0.5) * 2.0 * np.pi
        ath = np.abs(theta)
        y = V * 1.60

        col = np.zeros(U.shape + (3,), dtype=np.float32)
        col[..., 0], col[..., 1], col[..., 2] = 186.0, 136.0, 112.0

        tex = np.sin(theta * 24.0 + y * 90.0) * np.cos(y * 120.0 - theta * 16.0) * 3.2
        col += tex[..., None]

        pec_under = np.exp(-((ath - 0.58) / 0.35)**2 - ((y - 1.345) / 0.022)**2)
        col *= (1.0 - 0.10 * pec_under[..., None])

        nip = np.exp(-((ath - 0.72) / 0.11)**2 - ((y - 1.384) / 0.017)**2)
        col = col * (1.0 - 0.78 * nip[..., None]) + np.array([124.0, 72.0, 62.0]) * (0.78 * nip[..., None])

        navel = np.exp(-(ath / 0.075)**2 - ((y - 1.095) / 0.016)**2)
        col *= (1.0 - 0.48 * navel[..., None])

        strand = (0.5 + 0.5 * np.sin(theta * 140.0 + np.sin(y * 95.0) * 4.0) *
                  np.cos(y * 320.0 + np.cos(theta * 60.0) * 2.5))
        strand2 = 0.5 + 0.5 * np.sin(theta * 260.0 - y * 480.0)
        hair_pat = np.clip(0.65 * strand + 0.35 * strand2, 0.0, 1.0)
        hair_col = np.array([38.0, 25.0, 20.0])

        shin_h = np.exp(-((y - 0.31) / 0.14)**4) * 0.20 * hair_pat
        arm_h  = np.exp(-((ath - 1.57) / 0.55)**4) * np.exp(-((y - 1.11) / 0.14)**4) * 0.16 * hair_pat
        h_mask = np.maximum(shin_h, arm_h)

        if shirtless:
            chest_h   = np.exp(-(ath / 0.92)**2) * np.exp(-((y - 1.415) / 0.095)**2)
            sternum_h = np.exp(-(ath / 0.28)**2) * np.exp(-((y - 1.395) / 0.115)**2)
            belly_h   = np.exp(-(ath / 0.62)**2) * np.exp(-((y - 1.210) / 0.165)**2)
            torso_h   = np.clip((chest_h * 0.56 + sternum_h * 0.38 + belly_h * 0.45) * (0.40 + 0.60 * hair_pat), 0.0, 0.78)
            h_mask    = np.maximum(h_mask, torso_h)

        col = col * (1.0 - h_mask[..., None]) + hair_col * h_mask[..., None]
        return col

    paint_rect(0.52, 0.98, 0.52, 0.98, body_tex)

    # 3. Q3L: BLACK ATHLETIC T-SHIRT + SLEEVE STRIPES
    def shirt_tex(U, V):
        col = np.zeros(U.shape + (3,), dtype=np.float32)
        weave = 3.2 * np.sin(U * 380.0) * np.sin(V * 380.0)
        col[..., 0] = 33.0 + weave
        col[..., 1] = 33.0 + weave
        col[..., 2] = 37.0 + weave
        col[V > 0.87] = np.array([164.0, 168.0, 176.0])
        return col

    paint_rect(0.02, 0.24, 0.02, 0.48, shirt_tex)

    # 4. Q3R: BLACK ATHLETIC SHORTS + DRAWSTRING
    def shorts_tex(U, V):
        col = np.zeros(U.shape + (3,), dtype=np.float32)
        mesh = 2.8 * np.sin(U * 320.0) * np.cos(V * 360.0)
        col[..., 0] = 21.0 + mesh
        col[..., 1] = 21.0 + mesh
        col[..., 2] = 25.0 + mesh
        wb = (V > 0.90).astype(np.float32)
        col += (wb * 4.0 * np.sin(U * 140.0))[..., None]
        cord = (np.exp(-((np.abs(U - 0.5) - 0.014) / 0.006)**2) *
                ((V > 0.78) & (V < 0.92)).astype(np.float32))
        col = col * (1.0 - 0.75 * cord[..., None]) + np.array([120.0, 124.0, 132.0]) * (0.75 * cord[..., None])
        return col

    paint_rect(0.26, 0.48, 0.02, 0.48, shorts_tex)

    # 5. Q4A: REALISTIC EYEBALLS
    def eye_tex(U, V):
        dx, dy = U - 0.5, V - 0.5
        r = np.sqrt(dx * dx + dy * dy)
        ang = np.arctan2(dy, dx)
        col = np.zeros(U.shape + (3,), dtype=np.float32)
        col[..., 0], col[..., 1], col[..., 2] = 236.0, 230.0, 226.0
        pink = np.clip((r - 0.30) / 0.22, 0.0, 1.0)
        col[..., 1] -= pink * 16.0; col[..., 2] -= pink * 18.0
        iris_m = r < 0.27
        fibers = 10.0 * np.sin(ang * 24.0) * np.sin(r * 45.0)
        col[iris_m, 0] = 66.0 + fibers[iris_m]
        col[iris_m, 1] = 42.0 + fibers[iris_m] * 0.7
        col[iris_m, 2] = 28.0 + fibers[iris_m] * 0.5
        col[(r >= 0.235) & (r < 0.275)] *= 0.55
        col[r < 0.115] = np.array([10.0, 8.0, 8.0])
        col[np.sqrt((dx - 0.055)**2 + (dy - 0.055)**2) < 0.032] = np.array([252.0, 252.0, 255.0])
        return col

    paint_rect(0.52, 0.74, 0.26, 0.48, eye_tex)

    # 6. Q4B: BRUSHED SILVER CHAIN
    def silver_tex(U, V):
        col = np.zeros(U.shape + (3,), dtype=np.float32)
        brush = 8.0 * np.sin(U * 180.0 + V * 24.0)
        col[..., 0] = 220.0 + brush
        col[..., 1] = 224.0 + brush
        col[..., 2] = 232.0 + brush
        return col

    paint_rect(0.76, 0.98, 0.26, 0.48, silver_tex)

    # 7. Q4C: 3-STRIPE ATHLETIC SLIDES
    def slides_tex(U, V):
        col = np.zeros(U.shape + (3,), dtype=np.float32)
        col[..., 0], col[..., 1], col[..., 2] = 26.0, 26.0, 30.0
        col[(V > 0.12) & (V < 0.24)] = np.array([224.0, 226.0, 232.0])
        sv = (V - 0.52) / 0.44
        stripes = (V >= 0.50) & (
            ((sv > 0.10) & (sv < 0.26)) |
            ((sv > 0.42) & (sv < 0.58)) |
            ((sv > 0.74) & (sv < 0.90))
        )
        col[stripes] = np.array([240.0, 242.0, 246.0])
        return col

    paint_rect(0.52, 0.98, 0.02, 0.24, slides_tex)
    return np.clip(img, 0, 255).astype(np.uint8)


# =============================================================================
# 6. UNITY-READY EXPORTERS: OBJ+MTL+PNG AND BINARY GLTF 2.0 (.GLB)
# =============================================================================
def export_obj_mtl(base_path, submeshes, tex_filename):
    obj_path = base_path + ".obj"
    mtl_path = base_path + ".mtl"
    mtl_name = os.path.basename(mtl_path)

    mat_specs = {
        "mat_skin":   ("0.18 0.14 0.12", "0.95 0.95 0.95", "0.14 0.12 0.11", 28.0),
        "mat_eyes":   ("0.15 0.15 0.15", "1.00 1.00 1.00", "0.85 0.85 0.85", 220.0),
        "mat_shirt":  ("0.10 0.10 0.10", "0.95 0.95 0.95", "0.08 0.08 0.08", 14.0),
        "mat_shorts": ("0.08 0.08 0.08", "0.95 0.95 0.95", "0.07 0.07 0.07", 12.0),
        "mat_slides": ("0.10 0.10 0.10", "0.95 0.95 0.95", "0.18 0.18 0.18", 35.0),
        "mat_silver": ("0.22 0.22 0.24", "0.95 0.96 1.00", "0.95 0.95 0.98", 320.0),
    }

    with open(mtl_path, "w") as f:
        f.write("# Unity-ready MTL for Elmin Mehdiyev 3D Character\n\n")
        for sm in submeshes:
            m = sm["material"]
            ka, kd, ks, ns = mat_specs[m]
            f.write(f"newmtl {m}\nKa {ka}\nKd {kd}\nKs {ks}\nNs {ns:.1f}\nillum 2\nmap_Kd {tex_filename}\n\n")

    with open(obj_path, "w") as f:
        f.write("# Elmin Mehdiyev Full-Body 3D Model (Unity 3D Game Ready, Y-Up, Meters)\n")
        f.write(f"mtllib {mtl_name}\n\n")
        v_offset = 1
        for sm in submeshes:
            verts, tris, uvs = sm["verts"], sm["tris"], sm["uvs"]
            norms = compute_vertex_normals(verts, tris)
            f.write(f"g {sm['name']}\nusemtl {sm['material']}\ns 1\n")
            for x, y, z in verts:
                f.write(f"v {x:.5f} {y:.5f} {z:.5f}\n")
            for u, v in uvs:
                f.write(f"vt {u:.5f} {v:.5f}\n")
            for nx, ny, nz in norms:
                f.write(f"vn {nx:.4f} {ny:.4f} {nz:.4f}\n")
            for a, b, c in tris:
                i0, i1, i2 = a + v_offset, b + v_offset, c + v_offset
                f.write(f"f {i0}/{i0}/{i0} {i1}/{i1}/{i1} {i2}/{i2}/{i2}\n")
            f.write("\n")
            v_offset += len(verts)
    return obj_path, mtl_path

def export_glb(glb_path, submeshes, png_path):
    """Exports a self-contained Binary glTF 2.0 (.glb) with embedded PNG & PBR materials."""
    with open(png_path, "rb") as f:
        png_bytes = f.read()

    bin_chunks = bytearray()
    buffer_views = []
    accessors = []

    def add_buf(data_bytes, target=None):
        while len(bin_chunks) % 4 != 0:
            bin_chunks.append(0)
        offset = len(bin_chunks)
        bin_chunks.extend(data_bytes)
        bv = {"buffer": 0, "byteOffset": offset, "byteLength": len(data_bytes)}
        if target is not None:
            bv["target"] = target
        bv_idx = len(buffer_views)
        buffer_views.append(bv)
        return bv_idx

    img_bv = add_buf(png_bytes)

    pbr_map = {
        "mat_skin":   (0.00, 0.62),
        "mat_eyes":   (0.00, 0.08),
        "mat_shirt":  (0.00, 0.86),
        "mat_shorts": (0.00, 0.88),
        "mat_slides": (0.00, 0.58),
        "mat_silver": (0.95, 0.20),
    }

    materials, mat_idx_map, primitives = [], {}, []

    for sm in submeshes:
        mname = sm["material"]
        if mname not in mat_idx_map:
            met, rough = pbr_map[mname]
            mat_idx_map[mname] = len(materials)
            materials.append({
                "name": mname,
                "pbrMetallicRoughness": {
                    "baseColorTexture": {"index": 0},
                    "metallicFactor": met,
                    "roughnessFactor": rough,
                },
                "doubleSided": False,
            })

        verts = sm["verts"].astype(np.float32)
        norms = compute_vertex_normals(sm["verts"], sm["tris"]).astype(np.float32)
        uvs = sm["uvs"].astype(np.float32).copy()
        uvs[:, 1] = 1.0 - uvs[:, 1]  # glTF v=0 top
        tris = sm["tris"].astype(np.uint32).ravel()

        bv_pos  = add_buf(verts.tobytes(), 34962)
        bv_norm = add_buf(norms.tobytes(), 34962)
        bv_uv   = add_buf(uvs.tobytes(), 34962)
        bv_idx  = add_buf(tris.tobytes(), 34963)

        acc_pos = len(accessors)
        accessors.append({
            "bufferView": bv_pos, "componentType": 5126, "count": len(verts), "type": "VEC3",
            "min": verts.min(axis=0).tolist(), "max": verts.max(axis=0).tolist()
        })
        acc_norm = len(accessors)
        accessors.append({"bufferView": bv_norm, "componentType": 5126, "count": len(norms), "type": "VEC3"})
        acc_uv = len(accessors)
        accessors.append({"bufferView": bv_uv, "componentType": 5126, "count": len(uvs), "type": "VEC2"})
        acc_idx = len(accessors)
        accessors.append({"bufferView": bv_idx, "componentType": 5125, "count": len(tris), "type": "SCALAR"})

        primitives.append({
            "attributes": {"POSITION": acc_pos, "NORMAL": acc_norm, "TEXCOORD_0": acc_uv},
            "indices": acc_idx,
            "material": mat_idx_map[mname],
        })

    while len(bin_chunks) % 4 != 0:
        bin_chunks.append(0)

    gltf = {
        "asset": {"version": "2.0", "generator": "Elmin Mehdiyev Procedural 3D Generator"},
        "scene": 0,
        "scenes": [{"nodes": [0]}],
        "nodes": [{"name": "Elmin_Mehdiyev", "mesh": 0}],
        "meshes": [{"name": "Elmin_Mehdiyev_Mesh", "primitives": primitives}],
        "materials": materials,
        "textures": [{"sampler": 0, "source": 0}],
        "samplers": [{"magFilter": 9729, "minFilter": 9987, "wrapS": 33071, "wrapT": 33071}],
        "images": [{"bufferView": img_bv, "mimeType": "image/png"}],
        "accessors": accessors,
        "bufferViews": buffer_views,
        "buffers": [{"byteLength": len(bin_chunks)}],
    }

    json_bytes = json.dumps(gltf, separators=(",", ":")).encode("utf-8")
    while len(json_bytes) % 4 != 0:
        json_bytes += b" "

    total_len = 12 + 8 + len(json_bytes) + 8 + len(bin_chunks)
    with open(glb_path, "wb") as f:
        f.write(struct.pack("<III", 0x46546C67, 2, total_len))
        f.write(struct.pack("<II", len(json_bytes), 0x4E4F534A))
        f.write(json_bytes)
        f.write(struct.pack("<II", len(bin_chunks), 0x004E4942))
        f.write(bin_chunks)
    return glb_path


# =============================================================================
# 7. MAIN GENERATOR PIPELINE
# =============================================================================
def generate_character(modes=("tshirt",), out_dir=OUTPUT_DIR):
    os.makedirs(out_dir, exist_ok=True)
    t0 = time.time()
    print("[1/4] Building high-detail adaptive 3D grid & evaluating Elmin Mehdiyev SDF...")
    # High-res adaptive grid (~3.8mm on face, ~6mm on hands, ~53k-54.4k total triangles)
    xs = make_adaptive_axis(-0.62, 0.62, base_step=0.0185, dense_regions=[
        ( 0.00, 0.125, 3.6),   # ultra-detailed face & head
        ( 0.51, 0.105, 2.2),   # crisp left hand/fingers
        (-0.51, 0.105, 2.2),   # crisp right hand/fingers
    ])
    ys = make_adaptive_axis(0.00, 1.93, base_step=0.0200, dense_regions=[
        (1.72, 0.165, 3.9),    # ultra-detailed face & head
        (0.86, 0.105, 1.8),    # hands
    ])
    zs = make_adaptive_axis(-0.24, 0.28, base_step=0.0185, dense_regions=[
        (0.09, 0.115, 3.2),    # front face relief
    ])

    X, Y, Z = np.meshgrid(xs, ys, zs, indexing='ij')
    V = elmin_body_sdf(X, Y, Z)
    raw_v, raw_q = surface_nets(xs, ys, zs, V)
    raw_v = taubin_smooth(raw_v, raw_q, iterations=4, lam=0.45, mu=-0.47)
    raw_v = project_to_sdf(raw_v, elmin_body_sdf, steps=2)
    raw_v = taubin_smooth(raw_v, raw_q, iterations=2, lam=0.30, mu=-0.31)
    raw_t = np.vstack([raw_q[:, [0, 1, 2]], raw_q[:, [0, 2, 3]]])

    print(f"[2/4] Building Eyes, Shorts, Slides, T-Shirt & Silver Curb Chain... ({time.time()-t0:.2f}s)")
    eye_v, eye_t, eye_uv_loc = build_eyes()
    eye_uv = np.column_stack([0.52 + eye_uv_loc[:, 0] * 0.22, 0.26 + eye_uv_loc[:, 1] * 0.22])

    shorts_v_raw, shorts_t_raw = build_athletic_shorts(elmin_body_sdf)
    shorts_v, shorts_t, shorts_uv = unwrap_shorts_mesh(shorts_v_raw, shorts_t_raw)

    slides_v, slides_t, slides_uv_loc = build_striped_slides()
    slides_uv = np.column_stack([0.52 + slides_uv_loc[:, 0] * 0.46, 0.02 + slides_uv_loc[:, 1] * 0.22])

    results = {}
    for mode in modes:
        shirtless = (mode == "shirtless")
        print(f"\n[3/4] Assembling '{mode}' outfit & baking {TEXTURE_RES}x{TEXTURE_RES} Albedo Atlas...")
        bv, bt = cull_covered_body_tris(raw_v, raw_t, mode=mode)
        body_v, body_t, body_uv = unwrap_body_mesh(bv, bt)

        submeshes = [
            {"name": "Body_Skin",       "material": "mat_skin",   "verts": body_v,   "tris": body_t,   "uvs": body_uv},
            {"name": "Eyes",            "material": "mat_eyes",   "verts": eye_v,    "tris": eye_t,    "uvs": eye_uv},
            {"name": "Athletic_Shorts", "material": "mat_shorts", "verts": shorts_v, "tris": shorts_t, "uvs": shorts_uv},
            {"name": "Striped_Slides",  "material": "mat_slides", "verts": slides_v, "tris": slides_t, "uvs": slides_uv},
        ]

        if not shirtless:
            sh_v_raw, sh_t_raw = build_fitted_tshirt(raw_v, raw_t, elmin_body_sdf)
            sh_v, sh_t, sh_uv = unwrap_shirt_mesh(sh_v_raw, sh_t_raw)
            submeshes.append({"name": "Athletic_TShirt", "material": "mat_shirt", "verts": sh_v, "tris": sh_t, "uvs": sh_uv})
        else:
            ch_v, ch_t, ch_uv_loc = build_silver_chain(elmin_body_sdf, n_links=36)
            ch_uv = np.column_stack([0.76 + ch_uv_loc[:, 0] * 0.22, 0.26 + ch_uv_loc[:, 1] * 0.22])
            submeshes.append({"name": "Silver_Chain", "material": "mat_silver", "verts": ch_v, "tris": ch_t, "uvs": ch_uv})

        total_verts = sum(len(s["verts"]) for s in submeshes)
        total_tris  = sum(len(s["tris"])  for s in submeshes)
        print(f"  -> {mode.upper()} Polycount: {total_tris:,} triangles ({total_verts:,} verts)")
        for s in submeshes:
            print(f"       - {s['name']:16s}: {len(s['tris']):6,} tris")

        base_name = f"elmin_mehdiyev_{mode}"
        base_path = os.path.join(out_dir, base_name)
        tex_name  = base_name + "_albedo.png"
        tex_path  = os.path.join(out_dir, tex_name)

        atlas = bake_albedo_atlas(res=TEXTURE_RES, shirtless=shirtless)
        Image.fromarray(atlas).save(tex_path)
        print(f"  -> Saved texture: {tex_path}")

        if EXPORT_OBJ:
            obj_p, mtl_p = export_obj_mtl(base_path, submeshes, tex_name)
            print(f"  -> Saved Unity OBJ/MTL: {obj_p}, {mtl_p}")
        if EXPORT_GLB:
            glb_p = export_glb(base_path + ".glb", submeshes, tex_path)
            print(f"  -> Saved Unity/Blender GLB: {glb_p} ({os.path.getsize(glb_p)/1024/1024:.2f} MB)")

        results[mode] = (submeshes, atlas)

    print(f"\n[4/4] Done in {time.time()-t0:.2f}s! Drag '{out_dir}/' directly into Unity Assets/.")
    return results

if __name__ == "__main__":
    modes_to_run = ("tshirt", "shirtless") if OUTFIT_MODE == "both" else (OUTFIT_MODE,)
    generate_character(modes=modes_to_run, out_dir=OUTPUT_DIR)