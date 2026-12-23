"""
Procedural Full-Body 3D Character Generator: Azerbaijani Strongman Elmin Mehdiyev
Target: Unity 3D Game Character (< 65,000 triangles, Y-Up, real-world meters)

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

# NumPy 1.x / 2.x compatibility
_trapezoid = getattr(np, "trapezoid", None) or np.trapz

# =============================================================================
# CONFIGURATION
# =============================================================================
OUTFIT_MODE = "both"     # "tshirt", "shirtless", or "both"
OUTPUT_DIR  = "elmin_unity_model"
TEXTURE_RES = 2048       # 2048x2048 PBR Albedo Atlas
EXPORT_OBJ  = True
EXPORT_GLB  = True
MAX_TRIS    = 65000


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
#    Real-world Unity scale: Y=0.00m (slide sole) -> Y=1.885m (crown of head)
#    Facing +Z, Natural Strongman A-Pose (ideal for Unity Humanoid / Mixamo rig)
# =============================================================================
def elmin_body_sdf(x, y, z, for_shirt=False):
    ax = np.abs(x)  # bilateral anatomical symmetry

    # --- A. HEAD & FACE LIKENESS (broad bald strongman head, y: 1.585 -> 1.885) ---
    cranium_main = sd_ellipsoid(ax, y, z, 0.0, 1.762, -0.008, 0.114, 0.106, 0.122)
    crown_dome   = sd_ellipsoid(ax, y, z, 0.0, 1.808, -0.008, 0.095, 0.072, 0.108)
    forehead     = sd_ellipsoid(ax, y, z, 0.0, 1.780,  0.038, 0.098, 0.064, 0.082)
    head = smin(cranium_main, crown_dome, 0.044)
    head = smin(head, forehead, 0.040)

    # Broad midface, full strongman cheeks, heavy square-rounded jaw & jowls
    mid_face   = sd_ellipsoid(ax, y, z, 0.0, 1.706, 0.028, 0.112, 0.076, 0.104)
    lower_jaw  = sd_ellipsoid(ax, y, z, 0.0, 1.652, 0.022, 0.104, 0.056, 0.098)
    jaw_angle  = sd_ellipsoid(ax, y, z, 0.080, 1.658, 0.006, 0.036, 0.036, 0.044)
    cheek      = sd_rot_ellipsoid(ax, y, z, 0.056, 1.698, 0.078, 0.050, 0.038, 0.044, ay=-0.26)
    head = smin(head, mid_face, 0.040)
    head = smin(head, lower_jaw, 0.038)
    head = smin(head, jaw_angle, 0.030)
    head = smin(head, cheek, 0.034)

    # Broad chin & characteristic thick strongman submental fullness
    chin      = sd_ellipsoid(ax, y, z, 0.0, 1.622, 0.092, 0.048, 0.026, 0.038)
    submental = sd_ellipsoid(ax, y, z, 0.0, 1.598, 0.046, 0.078, 0.030, 0.064)
    head = smin(head, chin, 0.026)
    head = smin(head, submental, 0.030)

    # Strong masculine brow ridge + subtle glabellar furrow
    brow = sd_rot_ellipsoid(ax, y, z, 0.038, 1.756, 0.104, 0.046, 0.0155, 0.022, az=-0.05, ay=-0.24)
    head = smin(head, brow, 0.022)
    glabella_dip = sd_tapered_capsule(ax, y, z, (0.0, 1.768, 0.118), (0.0, 1.748, 0.118), 0.0055, 0.0045)
    head = smax(head, -glabella_dip, 0.008)

    # Deep-set hooded eyes (eyeballs sit at x=±0.039, y=1.734, z=0.099, r=0.0138)
    orbit     = sd_ellipsoid(ax, y, z, 0.039, 1.734, 0.115, 0.027, 0.0165, 0.024)
    head = smax(head, -orbit, 0.011)

    upper_hood = sd_rot_ellipsoid(ax, y, z, 0.042, 1.7485, 0.106, 0.027, 0.0090, 0.017, az=-0.10, ay=-0.24)
    upper_lid  = sd_rot_ellipsoid(ax, y, z, 0.039, 1.7430, 0.107, 0.024, 0.0078, 0.016, az=-0.06, ay=-0.22)
    lower_lid  = sd_rot_ellipsoid(ax, y, z, 0.039, 1.7242, 0.105, 0.022, 0.0072, 0.015, az=0.04, ay=-0.22)
    under_eye  = sd_rot_ellipsoid(ax, y, z, 0.041, 1.7165, 0.101, 0.025, 0.0095, 0.015, az=0.05, ay=-0.22)
    head = smin(head, upper_hood, 0.010)
    head = smin(head, upper_lid, 0.008)
    head = smin(head, lower_lid, 0.008)
    head = smin(head, under_eye, 0.011)

    # Almond-shaped eye aperture (prevents bulging cartoon eyes)
    eye_aperture = sd_rot_ellipsoid(ax, y, z, 0.039, 1.7335, 0.115, 0.0185, 0.0080, 0.017, az=-0.04, ay=-0.20)
    head = smax(head, -eye_aperture, 0.0038)

    # Strong, broad, fleshy Caucasian/Azerbaijani nose with distinct alar wings & nostrils
    nose_bridge = sd_tapered_capsule(ax, y, z, (0.0, 1.746, 0.106), (0.0, 1.694, 0.138), 0.0145, 0.0175)
    nose_tip    = sd_ellipsoid(ax, y, z, 0.0, 1.692, 0.138, 0.0205, 0.0145, 0.0175)
    nose_wing   = sd_ellipsoid(ax, y, z, 0.0205, 1.689, 0.122, 0.0135, 0.0105, 0.0135)
    nose = smin(nose_bridge, nose_tip, 0.011)
    nose = smin(nose, nose_wing, 0.009)
    head = smin(head, nose, 0.014)
    nostril = sd_ellipsoid(ax, y, z, 0.0125, 1.681, 0.128, 0.0060, 0.0046, 0.0085)
    head = smax(head, -nostril, 0.0055)

    # Broad natural masculine lips & soft nasolabial folds (no harsh pinching)
    upper_lip = sd_rot_ellipsoid(ax, y, z, 0.016, 1.664, 0.114, 0.034, 0.0095, 0.015, az=-0.04, ay=-0.24)
    lower_lip = sd_rot_ellipsoid(ax, y, z, 0.014, 1.652, 0.111, 0.030, 0.0110, 0.015, az=0.04, ay=-0.24)
    head = smin(head, upper_lip, 0.013)
    head = smin(head, lower_lip, 0.013)
    mouth_groove = sd_tapered_capsule(ax, y, z, (0.0, 1.658, 0.128), (0.035, 1.659, 0.114), 0.0050, 0.0040)
    head = smax(head, -mouth_groove, 0.0065)
    naso = sd_tapered_capsule(ax, y, z, (0.032, 1.688, 0.121), (0.048, 1.652, 0.107), 0.0042, 0.0034)
    head = smax(head, -naso, 0.012)

    # Clearly visible close-set ears (pinna + earlobe + concha recess)
    ear_outer = sd_rot_ellipsoid(ax, y, z, 0.114, 1.720, -0.004, 0.016, 0.038, 0.024, ay=0.22, az=-0.08)
    ear_lobe  = sd_ellipsoid(ax, y, z, 0.111, 1.686, 0.000, 0.013, 0.014, 0.015)
    ear = smin(ear_outer, ear_lobe, 0.010)
    ear_bowl = sd_rot_ellipsoid(ax, y, z, 0.124, 1.718, 0.002, 0.011, 0.020, 0.013, ay=0.22)
    ear = smax(ear, -ear_bowl, 0.006)
    head = smin(head, ear, 0.011)

    # Massive short thick strongman neck + steep sloping trapezius yoke
    neck  = sd_tapered_capsule(ax, y, z, (0.0, 1.618, -0.014), (0.0, 1.500, -0.016), 0.096, 0.118)
    traps = sd_tapered_capsule(ax, y, z, (0.044, 1.608, -0.036), (0.226, 1.512, -0.018), 0.074, 0.078)
    neck  = smin(neck, traps, 0.048)
    body  = smin(head, neck, 0.026)

    # --- B. TORSO: MASSIVE BARREL CHEST, BROAD PECS, STRONGMAN BELLY & BACK ---
    upper_torso = sd_ellipsoid(ax, y, z, 0.0, 1.402, -0.006, 0.254, 0.186, 0.168)
    lats        = sd_rot_ellipsoid(ax, y, z, 0.182, 1.356, -0.038, 0.098, 0.158, 0.100, az=0.18)
    torso       = smin(upper_torso, lats, 0.062)

    # Broad, thick, muscular strongman pectorals (not overhanging sacks)
    pec_rz = 0.058 if for_shirt else 0.062
    pec = sd_rot_ellipsoid(ax, y, z, 0.124, 1.404, 0.096, 0.132, 0.082, pec_rz, ay=-0.22, az=-0.06)
    torso = smin(torso, pec, 0.056)
    if not for_shirt:
        sternum_groove = sd_tapered_capsule(ax, y, z, (0.0, 1.458, 0.164), (0.0, 1.356, 0.168), 0.012, 0.014)
        torso = smax(torso, -sternum_groove, 0.024)

    # Heavy sturdy strongman midsection & obliques
    belly_upper = sd_ellipsoid(ax, y, z, 0.0, 1.218, 0.050, 0.236, 0.180, 0.184)
    belly_lower = sd_ellipsoid(ax, y, z, 0.0, 1.080, 0.056, 0.228, 0.138, 0.174)
    oblique     = sd_ellipsoid(ax, y, z, 0.188, 1.142, 0.006, 0.074, 0.148, 0.122)
    torso = smin(torso, belly_upper, 0.075)
    torso = smin(torso, belly_lower, 0.068)
    torso = smin(torso, oblique, 0.060)

    # Navel indentation ONLY on bare body (never through T-shirt!)
    if not for_shirt:
        navel = sd_ellipsoid(ax, y, z, 0.0, 1.095, 0.228, 0.014, 0.012, 0.017)
        torso = smax(torso, -navel, 0.010)

    # Muscular upper back, spinal erectors & soft spine furrow
    upper_back = sd_ellipsoid(ax, y, z, 0.110, 1.430, -0.115, 0.118, 0.125, 0.072)
    erector    = sd_tapered_capsule(ax, y, z, (0.064, 1.380, -0.112), (0.056, 1.045, -0.095), 0.064, 0.060)
    torso = smin(torso, upper_back, 0.054)
    torso = smin(torso, erector, 0.054)
    if not for_shirt:
        spine_groove = sd_tapered_capsule(ax, y, z, (0.0, 1.490, -0.178), (0.0, 1.030, -0.164), 0.014, 0.013)
        torso = smax(torso, -spine_groove, 0.028)

    # Pelvis & glutes
    pelvis = sd_ellipsoid(ax, y, z, 0.0, 0.960, -0.004, 0.224, 0.128, 0.154)
    glute  = sd_ellipsoid(ax, y, z, 0.108, 0.935, -0.075, 0.120, 0.118, 0.096)
    torso  = smin(torso, pelvis, 0.058)
    torso  = smin(torso, glute, 0.052)
    glute_cleft = sd_tapered_capsule(ax, y, z, (0.0, 0.975, -0.170), (0.0, 0.840, -0.136), 0.015, 0.014)
    torso  = smax(torso, -glute_cleft, 0.020)

    body = smin(body, torso, 0.052)

    # --- C. MASSIVE STRONGMAN ARMS, FOREARMS & ARTICULATED 5-FINGER HANDS ---
    sh = (0.274, 1.466, -0.014)
    el = (0.418, 1.206, -0.022)
    wr = (0.516, 0.960,  0.030)

    deltoid   = sd_rot_ellipsoid(ax, y, z, 0.292, 1.456, -0.012, 0.095, 0.106, 0.092, az=-0.32)
    upper_arm = sd_tapered_capsule(ax, y, z, sh, el, 0.089, 0.078)
    bicep     = sd_rot_ellipsoid(ax, y, z, 0.348, 1.334,  0.008, 0.074, 0.108, 0.072, az=-0.49)
    tricep    = sd_rot_ellipsoid(ax, y, z, 0.346, 1.342, -0.044, 0.072, 0.108, 0.068, az=-0.49)
    arm = smin(deltoid, upper_arm, 0.048)
    arm = smin(arm, bicep, 0.044)
    arm = smin(arm, tricep, 0.044)

    # Thick walnut-crusher forearms & wrists
    forearm = sd_tapered_capsule(ax, y, z, el, wr, 0.077, 0.052)
    brachio = sd_rot_ellipsoid(ax, y, z, 0.452, 1.130, 0.006, 0.066, 0.092, 0.064, az=-0.38, ax=0.18)
    arm = smin(arm, forearm, 0.038)
    arm = smin(arm, brachio, 0.036)

    # Thick strongman palm, thumb & 4 articulated fingers
    palm      = sd_rot_ellipsoid(ax, y, z, 0.534, 0.892, 0.046, 0.030, 0.060, 0.054, az=-0.22, ax=0.16)
    thumb_pad = sd_ellipsoid(ax, y, z, 0.514, 0.898, 0.084, 0.024, 0.032, 0.024)
    hand = smin(palm, thumb_pad, 0.016)

    th1 = sd_tapered_capsule(ax, y, z, (0.512, 0.898, 0.088), (0.496, 0.854, 0.112), 0.0170, 0.0148)
    th2 = sd_tapered_capsule(ax, y, z, (0.496, 0.854, 0.112), (0.488, 0.822, 0.108), 0.0148, 0.0122)
    hand = smin(hand, smin(th1, th2, 0.006), 0.012)

    finger_specs = [
        ( 0.080, 0.051, 0.039, 0.0136),  # Index
        ( 0.050, 0.057, 0.043, 0.0140),  # Middle
        ( 0.020, 0.052, 0.039, 0.0132),  # Ring
        (-0.008, 0.042, 0.031, 0.0115),  # Pinky
    ]
    for fz, l1, l2, fr in finger_specs:
        k0 = (0.538, 0.844, fz)
        k1 = (0.528, 0.844 - l1, fz + 0.008)
        k2 = (0.506, 0.844 - l1 - l2 * 0.88, fz + 0.004)
        fseg1 = sd_tapered_capsule(ax, y, z, k0, k1, fr, fr * 0.88)
        fseg2 = sd_tapered_capsule(ax, y, z, k1, k2, fr * 0.88, fr * 0.76)
        hand = smin(hand, smin(fseg1, fseg2, 0.005), 0.009)

    arm  = smin(arm, hand, 0.020)
    body = smin(body, arm, 0.054)

    # --- D. LEGS & FEET (cleanly contoured to sit inside athletic slides) ---
    hip   = (0.128, 0.885, -0.006)
    knee  = (0.148, 0.505,  0.012)
    ankle = (0.158, 0.118, -0.014)

    thigh     = sd_tapered_capsule(ax, y, z, hip, knee, 0.118, 0.078)
    quad      = sd_rot_ellipsoid(ax, y, z, 0.146, 0.695,  0.034, 0.090, 0.156, 0.086, az=-0.04)
    hamstring = sd_ellipsoid(ax, y, z, 0.134, 0.690, -0.032, 0.084, 0.150, 0.080)
    leg = smin(thigh, quad, 0.038)
    leg = smin(leg, hamstring, 0.038)

    patella = sd_ellipsoid(ax, y, z, 0.148, 0.508, 0.076, 0.038, 0.040, 0.025)
    leg = smin(leg, patella, 0.020)

    shin = sd_tapered_capsule(ax, y, z, knee, ankle, 0.074, 0.048)
    calf = sd_ellipsoid(ax, y, z, 0.158, 0.355, -0.036, 0.072, 0.114, 0.072)
    leg  = smin(leg, shin, 0.030)
    leg  = smin(leg, calf, 0.034)

    ankle_bump = sd_ellipsoid(ax, y, z, 0.158, 0.116, -0.012, 0.052, 0.026, 0.046)
    leg = smin(leg, ankle_bump, 0.016)

    # Anatomically proportioned foot resting cleanly at y = 0.028 (inside slide footbed)
    heel     = sd_ellipsoid(ax, y, z, 0.158, 0.055, -0.026, 0.039, 0.028, 0.042)
    midfoot  = sd_tapered_capsule(ax, y, z, (0.158, 0.054, -0.018), (0.165, 0.045, 0.122), 0.038, 0.036)
    instep   = sd_rot_ellipsoid(ax, y, z, 0.161, 0.066, 0.036, 0.038, 0.024, 0.058, ax=0.26)
    forefoot = sd_ellipsoid(ax, y, z, 0.166, 0.044, 0.126, 0.047, 0.018, 0.046)
    foot = smin(heel, midfoot, 0.020)
    foot = smin(foot, instep, 0.018)
    foot = smin(foot, forefoot, 0.016)

    # 5 distinct toes peeking cleanly out the front of the slide strap (z > 0.135)
    toe_specs = [
        (0.134, 0.172, 0.0140, 0.0120, 0.022),  # Big toe
        (0.155, 0.174, 0.0105, 0.0105, 0.021),  # 2nd toe
        (0.172, 0.169, 0.0098, 0.0100, 0.019),  # 3rd toe
        (0.187, 0.162, 0.0092, 0.0095, 0.017),  # 4th toe
        (0.200, 0.152, 0.0085, 0.0088, 0.015),  # Pinky toe
    ]
    for tx, tz, trx, try_, trz in toe_specs:
        toe = sd_ellipsoid(ax, y, z, tx, 0.039, tz, trx, try_, trz)
        foot = smin(foot, toe, 0.0055)

    # Flat sole plane resting cleanly on top of the slide footbed (y = 0.028)
    foot = smax(foot, 0.028 - y, 0.004)

    leg  = smin(leg, foot, 0.020)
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
    total_pts = int(round(_trapezoid(density, u))) + 1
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

def taubin_smooth_tris(verts, tris, iterations=3, lam=0.40, mu=-0.42, pin_mask=None):
    v = verts.copy()
    n = len(v)
    edges = np.vstack([tris[:, [0,1]], tris[:, [1,2]], tris[:, [2,0]],
                       tris[:, [1,0]], tris[:, [2,1]], tris[:, [0,2]]])
    u_idx, w_idx = edges[:, 0], edges[:, 1]
    deg = np.maximum(np.bincount(u_idx, minlength=n).astype(np.float64), 1.0)
    for _ in range(iterations):
        for factor in (lam, mu):
            nb_sum = np.zeros_like(v)
            np.add.at(nb_sum, u_idx, v[w_idx])
            dv = factor * (nb_sum / deg[:, None] - v)
            if pin_mask is not None:
                dv[pin_mask] = 0.0
            v = v + dv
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

def thicken_boundary_shell(verts, tris, sdf_fn, offset=0.007, rim_inward=0.007, add_wrinkles=False):
    eps = 1.5e-3
    x, y, z = verts[:, 0], verts[:, 1], verts[:, 2]
    gx = (sdf_fn(x + eps, y, z) - sdf_fn(x - eps, y, z)) / (2.0 * eps)
    gy = (sdf_fn(x, y + eps, z) - sdf_fn(x, y - eps, z)) / (2.0 * eps)
    gz = (sdf_fn(x, y, z + eps) - sdf_fn(x, y, z - eps)) / (2.0 * eps)
    gn = np.stack([gx, gy, gz], axis=1)
    gn /= (np.linalg.norm(gn, axis=1, keepdims=True) + 1e-12)

    if add_wrinkles:
        # Subtle horizontal athletic compression-shirt stretch creases across torso
        wrinkle = (0.0014 * np.sin(y * 72.0 + np.abs(x) * 14.0) *
                   np.exp(-((y - 1.23) / 0.14)**2) * np.clip(z / 0.15, 0.0, 1.0))
        outer_v = verts + gn * (offset + wrinkle[:, None])
    else:
        outer_v = verts + gn * offset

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
    """Realistic outward-facing spherical eyeballs positioned behind hooded lids."""
    def sphere_eye(cx, cy, cz, r, n_lon=18, n_lat=12):
        verts, uvs = [], []
        for j in range(n_lat + 1):
            v = j / n_lat
            phi = np.pi * v  # 0 = +Z front pole (cornea), pi = -Z back pole
            for i in range(n_lon + 1):
                u = i / n_lon
                theta = 2.0 * np.pi * u
                sx = np.sin(phi) * np.cos(theta)
                sy = np.sin(phi) * np.sin(theta)
                sz = np.cos(phi)
                verts.append([cx + r * sx, cy + r * sy, cz + r * sz])
                if sz >= 0.0:
                    uvs.append([0.5 + 0.45 * sx, 0.5 + 0.45 * sy])
                else:
                    # Map posterior sclera cleanly to outer white ring
                    uvs.append([0.08, 0.08])
        tris = []
        stride = n_lon + 1
        for j in range(n_lat):
            for i in range(n_lon):
                a = j * stride + i
                b = j * stride + i + 1
                c = (j + 1) * stride + i
                d = (j + 1) * stride + i + 1
                # Outward-facing CCW winding: (c-a) x (b-a) = (-Z) x (+Y) = +X outward
                if j > 0:
                    tris.append([a, c, b])
                if j < n_lat - 1:
                    tris.append([b, c, d])
        return np.array(verts), np.array(tris, dtype=np.int32), np.array(uvs)

    vL, tL, uvL = sphere_eye( 0.039, 1.734, 0.0990, 0.0138)
    vR, tR, uvR = sphere_eye(-0.039, 1.734, 0.0990, 0.0138)
    return np.vstack([vL, vR]), np.vstack([tL, tR + len(vL)]), np.vstack([uvL, uvR])

def build_fitted_tshirt(body_verts, body_tris):
    """Smooth fitted athletic crew-neck T-shirt (zero navel indentation, clean hems)."""
    shirt_sdf = lambda x, y, z: elmin_body_sdf(x, y, z, for_shirt=True)
    x, y, z = body_verts[:, 0], body_verts[:, 1], body_verts[:, 2]
    ax = np.abs(x)

    # Hem overlaps top of shorts cleanly
    f_hem = y - (0.992 - 0.018 * np.clip(z / 0.22, 0.0, 1.0))

    # Higher athletic crew-neck collar matching reference photos
    neck_dist = np.sqrt((ax / 0.114)**2 + ((z + 0.012) / 0.118)**2)
    collar_y = 1.584 - 0.044 * np.clip(z / 0.12, 0.0, 1.0) + 0.16 * np.maximum(0.0, neck_dist - 0.88)
    f_collar = np.minimum(1.640 - y, collar_y - y)

    # Clean mid-bicep short sleeves
    u_vec = np.array([0.418 - 0.274, 1.206 - 1.466, -0.022 - (-0.014)])
    u_vec /= np.linalg.norm(u_vec)
    s_arm = (ax - 0.274) * u_vec[0] + (y - 1.466) * u_vec[1] + (z + 0.014) * u_vec[2]
    f_sleeve = np.where(ax > 0.290, 0.172 - s_arm, 0.25)
    f_not_forearm = np.where((ax > 0.340) & (y < 1.24), -0.10, 0.25)

    field = np.minimum(np.minimum(f_hem, f_collar), np.minimum(f_sleeve, f_not_forearm))
    sv, st = clip_mesh_by_scalar(body_verts, body_tris, field)

    # Project onto smooth cloth-only SDF (eliminates navel/sternum print-through)
    sv = project_to_sdf(sv, shirt_sdf, steps=3)
    # Identify boundary vertices to keep hems crisp while smoothing fabric surface
    dir_edges = Counter()
    for a, b, c in st:
        dir_edges[(a, b)] += 1; dir_edges[(b, c)] += 1; dir_edges[(c, a)] += 1
    bnd_mask = np.zeros(len(sv), dtype=bool)
    for (u, v) in dir_edges:
        if dir_edges[(v, u)] == 0:
            bnd_mask[u] = True
            bnd_mask[v] = True
    sv = taubin_smooth_tris(sv, st, iterations=4, lam=0.42, mu=-0.44, pin_mask=bnd_mask)
    sv = project_to_sdf(sv, shirt_sdf, steps=2)

    sv, st = thicken_boundary_shell(sv, st, shirt_sdf, offset=0.0080, rim_inward=0.0075, add_wrinkles=True)
    return sv, st

def build_athletic_shorts(sdf_fn):
    xs = np.linspace(-0.34, 0.34, 40)
    ys = np.linspace(0.495, 1.055, 32)
    zs = np.linspace(-0.24, 0.28, 30)
    X, Y, Z = np.meshgrid(xs, ys, zs, indexing='ij')

    def shorts_sdf(x, y, z):
        ax = np.abs(x)
        waist_pelvis = sd_tapered_capsule(ax, y, z, (0.0, 1.035, 0.022), (0.0, 0.875, 0.004), 0.224, 0.234)
        hip_oval     = sd_ellipsoid(ax, y, z, 0.0, 0.955, 0.012, 0.240, 0.125, 0.190)
        upper = smin(waist_pelvis, hip_oval, 0.032)

        lx_c = 0.134 + 0.022 * np.clip((0.90 - y) / 0.40, 0.0, 1.0)
        lz_c = 0.004 + 0.010 * np.clip((0.90 - y) / 0.40, 0.0, 1.0)
        ang  = np.arctan2(z - lz_c, ax - lx_c)
        fold = 0.0058 * np.sin(5.0 * ang + 1.2 * y) * np.clip((0.95 - y) / 0.35, 0.0, 1.0)
        leg_r = 0.124 + 0.010 * np.clip((0.88 - y) / 0.38, 0.0, 1.0) + fold
        leg_tube = smax(np.sqrt((ax - lx_c)**2 + (z - lz_c)**2 + 1e-12) - leg_r, y - 0.96, 0.04)

        d = smin(upper, leg_tube, 0.045)
        d = np.minimum(d, sdf_fn(x, y, z) - 0.010)
        return d - 0.0040 * np.exp(-((y - 1.022) / 0.014)**2)

    V = shorts_sdf(X, Y, Z)
    sv, sq = surface_nets(xs, ys, zs, V)
    sv = taubin_smooth(sv, sq, iterations=3)
    sv = project_to_sdf(sv, shorts_sdf, steps=2)
    st = np.vstack([sq[:, [0, 1, 2]], sq[:, [0, 2, 3]]])

    y, z = sv[:, 1], sv[:, 2]
    top_y = 1.036 - 0.034 * np.clip(z / 0.22, 0.0, 1.0)
    sv, st = clip_mesh_by_scalar(sv, st, np.minimum(top_y - y, y - 0.518))
    sv, st = thicken_boundary_shell(sv, st, shorts_sdf, offset=0.002, rim_inward=0.010)
    return sv, st

def build_striped_slides():
    """
    Accurate 3-stripe athletic pool slides (flip-flops) with:
      - Contoured cupped footbed & thick sole (y: 0.000 -> 0.032, footbed floor y=0.025)
      - Padded over-foot band cleanly clearing the instep (ZERO foot clipping)
      - Verified 100% outward-facing CCW normals for Unity backface culling
    """
    all_v, all_t, all_uv = [], [], []
    v_off = 0

    for side in (-1.0, 1.0):
        # --- 1. Contoured Thick Sole & Cupped Footbed ---
        n_ring = 36
        thetas = np.linspace(0.0, 2.0 * np.pi, n_ring, endpoint=False)
        # Footbed outline from heel (z=-0.080) to toe tip (z=+0.208)
        z_mid = 0.064
        v_len = z_mid + 0.144 * np.sin(thetas)
        # Wider at forefoot, snugger at heel (anatomical left/right contour)
        half_w = 0.058 + 0.010 * np.sin(thetas) + 0.003 * np.cos(2.0 * thetas)
        u_lat  = half_w * np.cos(thetas)

        # Cross-section rings: outsole bottom -> midsole -> raised rim -> inner footbed cup
        y_prof = [0.000, 0.006, 0.017, 0.029, 0.031, 0.025]
        s_prof = [0.95,  1.01,  1.02,  1.00,  0.94,  0.84]
        uv_v_p = [0.02,  0.10,  0.20,  0.30,  0.35,  0.42]

        sole_v, sole_uv = [], []
        for ri, (yh, sc, uvv) in enumerate(zip(y_prof, s_prof, uv_v_p)):
            for ti in range(n_ring):
                # Subtle ergonomic toe rocker at front
                rocker = 0.0065 * max(0.0, (v_len[ti] - 0.140) / 0.068)**2
                # Slight lateral follow of foot axis
                cx = side * (0.158 + 0.010 * ((v_len[ti] + 0.080) / 0.288))
                px = cx + side * u_lat[ti] * sc
                py = yh + rocker
                pz = z_mid + (v_len[ti] - z_mid) * sc
                sole_v.append([px, py, pz])
                sole_uv.append([0.05 + 0.40 * (ti / n_ring), uvv])

        cx_center = side * 0.163
        idx_bot = len(sole_v)
        sole_v.append([cx_center, 0.000, z_mid]); sole_uv.append([0.25, 0.02])
        idx_top = len(sole_v)
        sole_v.append([cx_center, 0.025, z_mid]); sole_uv.append([0.25, 0.44])

        n_rings = len(y_prof)
        sole_t = []
        for ri in range(n_rings - 1):
            for ti in range(n_ring):
                tn = (ti + 1) % n_ring
                a = ri * n_ring + ti
                b = ri * n_ring + tn
                c = (ri + 1) * n_ring + tn
                d = (ri + 1) * n_ring + ti
                # Outward normal: (d - a) x (b - a) = (+Y) x (+Z) = +X for side > 0
                if side > 0:
                    sole_t.extend([[a, d, c], [a, c, b]])
                else:
                    sole_t.extend([[a, b, c], [a, c, d]])

        # Bottom cap (-Y normal) & Top footbed cap (+Y normal)
        top_ring_off = (n_rings - 1) * n_ring
        for ti in range(n_ring):
            tn = (ti + 1) % n_ring
            if side > 0:
                sole_t.append([idx_bot, ti, tn])
                sole_t.append([idx_top, top_ring_off + tn, top_ring_off + ti])
            else:
                sole_t.append([idx_bot, tn, ti])
                sole_t.append([idx_top, top_ring_off + ti, top_ring_off + tn])

        all_v.append(np.array(sole_v))
        all_uv.append(np.array(sole_uv))
        all_t.append(np.array(sole_t, dtype=np.int32) + v_off)
        v_off += len(sole_v)

        # --- 2. Padded Over-Foot 3-Stripe Strap Band (Zero Foot Clipping) ---
        nu, nv = 22, 12
        strap_v, strap_uv = [], []

        # Outer shell cleanly clears foot instep (foot max y: 0.092 at z=0.030 -> 0.064 at z=0.130)
        # Inner arch peak: 0.104 at z=0.024 -> 0.078 at z=0.132; Outer peak: 0.114 -> 0.088
        for is_outer in (True, False):
            for j in range(nv + 1):
                vf = j / nv
                zf = 0.024 + 0.108 * vf  # z: 0.024 (midfoot) -> 0.132 (behind toes)
                # Slight padded pillow rounding at front & rear edges of the strap
                edge_pad = np.sin(np.pi * vf)**0.30 if is_outer else 1.0
                thick_h = 0.0095 * edge_pad if is_outer else 0.0
                thick_w = 0.0065 * (0.65 + 0.35 * edge_pad) if is_outer else 0.0

                arch_h = (0.078 - 0.025 * vf) + thick_h
                half_w_s = (0.054 + 0.005 * vf) + thick_w
                y_base = 0.024 if is_outer else 0.025
                cx_s = side * (0.161 + 0.005 * vf)

                for i in range(nu + 1):
                    uf = i / nu
                    ang = (uf - 0.5) * np.pi  # -pi/2 (inner side) -> +pi/2 (outer side)
                    px = cx_s + side * half_w_s * np.sin(ang)
                    # Broad comfortable strongman arch profile (cos^0.68 stays high across instep)
                    py = y_base + arch_h * (max(0.0, np.cos(ang))**0.68)
                    strap_v.append([px, py, zf])
                    if is_outer:
                        strap_uv.append([uf, 0.52 + 0.44 * vf])
                    else:
                        strap_uv.append([0.25, 0.36])

        n_outer = (nv + 1) * (nu + 1)
        stride = nu + 1
        strap_t = []
        for j in range(nv):
            for i in range(nu):
                a = j * stride + i
                b = j * stride + i + 1
                c = (j + 1) * stride + i + 1
                d = (j + 1) * stride + i
                ai, bi, ci, di = n_outer + a, n_outer + b, n_outer + c, n_outer + d
                # Outer arch: (d-a) x (b-a) = (+Z) x (+X) = +Y outward for side > 0
                if side > 0:
                    strap_t.extend([[a, d, c], [a, c, b]])       # Outer (+Y)
                    strap_t.extend([[ai, bi, ci], [ai, ci, di]]) # Inner (-Y)
                else:
                    strap_t.extend([[a, b, c], [a, c, d]])       # Outer (+Y)
                    strap_t.extend([[ai, di, ci], [ai, ci, bi]]) # Inner (-Y)

        # Front (j=nv, +Z normal) and Back (j=0, -Z normal) closed bevel rims
        for j_edge, is_front in [(0, False), (nv, True)]:
            for i in range(nu):
                a = j_edge * stride + i
                b = j_edge * stride + i + 1
                ai, bi = n_outer + a, n_outer + b
                # For side > 0 & is_front (+Z): [a, ai, bi], [a, bi, b]
                if (side > 0) == is_front:
                    strap_t.extend([[a, ai, bi], [a, bi, b]])
                else:
                    strap_t.extend([[a, b, bi], [a, bi, ai]])

        # Bottom attachment rims (i=0 and i=nu) tucked cleanly into sole
        for i_edge, is_right_edge in [(0, False), (nu, True)]:
            for j in range(nv):
                a = j * stride + i_edge
                b = (j + 1) * stride + i_edge
                ai, bi = n_outer + a, n_outer + b
                if (side > 0) == is_right_edge:
                    strap_t.extend([[a, b, bi], [a, bi, ai]])
                else:
                    strap_t.extend([[a, ai, bi], [a, bi, b]])

        all_v.append(np.array(strap_v))
        all_uv.append(np.array(strap_uv))
        all_t.append(np.array(strap_t, dtype=np.int32) + v_off)
        v_off += len(strap_v)

    return np.vstack(all_v), np.vstack(all_t), np.vstack(all_uv)

def build_silver_chain(sdf_fn, n_links=38):
    """
    Smoothly draped silver curb chain resting cleanly OVER the trapezius,
    collarbones & upper chest (strictly outside skin with zero clipping).
    """
    ts = np.linspace(0.0, 2.0 * np.pi, n_links, endpoint=False)
    centers = np.zeros((n_links, 3), dtype=np.float64)
    eps = 2.0e-3

    def sdf_grad(p):
        g = np.array([
            sdf_fn(p[0] + eps, p[1], p[2]) - sdf_fn(p[0] - eps, p[1], p[2]),
            sdf_fn(p[0], p[1] + eps, p[2]) - sdf_fn(p[0], p[1] - eps, p[2]),
            sdf_fn(p[0], p[1], p[2] + eps) - sdf_fn(p[0], p[1], p[2] - eps),
        ], dtype=np.float64) / (2.0 * eps)
        return g

    # Initial natural gravity-draped ellipse sitting cleanly outside the traps & chest
    for i, t in enumerate(ts):
        ct, st = np.cos(t), np.sin(t)
        x = 0.138 * st
        z = -0.010 + 0.155 * ct
        # High at back of neck (t=pi), sweeping over traps, draping nicely onto upper sternum (t=0)
        y = 1.565 - 0.088 * np.clip(ct, 0.0, 1.0)**1.25 + 0.042 * np.clip(-ct, 0.0, 1.0)
        centers[i] = [x, y, z]

    target_clearance = 0.0088
    # Iteratively project onto skin + target_clearance, smooth curve, and clamp strictly outside
    for _ in range(3):
        for i in range(n_links):
            p = centers[i].copy()
            for _ in range(6):
                f = float(sdf_fn(p[0], p[1], p[2])) - target_clearance
                g = sdf_grad(p)
                p -= np.clip(f / (np.dot(g, g) + 1e-12), -0.020, 0.020) * g
            centers[i] = p
        # Gentle periodic curve smoothing so the chain flows naturally like heavy metal links
        smoothed = 0.25 * np.roll(centers, 1, axis=0) + 0.50 * centers + 0.25 * np.roll(centers, -1, axis=0)
        centers = smoothed

    # Final strict outward projection so NO link ever dips inside the skin
    normals = np.zeros_like(centers)
    for i in range(n_links):
        p = centers[i].copy()
        for _ in range(6):
            f = float(sdf_fn(p[0], p[1], p[2])) - target_clearance
            g = sdf_grad(p)
            p -= np.clip(f / (np.dot(g, g) + 1e-12), -0.015, 0.015) * g
        centers[i] = p
        g = sdf_grad(p)
        normals[i] = g / (np.linalg.norm(g) + 1e-12)

    all_v, all_t, all_uv = [], [], []
    v_off = 0
    nu, nv = 8, 6
    R_maj, R_min = 0.0130, 0.0045
    for idx in range(n_links):
        p = centers[idx]
        tang = centers[(idx + 1) % n_links] - centers[(idx - 1) % n_links]
        tang /= (np.linalg.norm(tang) + 1e-12)

        n_out = normals[idx].copy()
        n_out -= np.dot(n_out, tang) * tang
        n_out /= (np.linalg.norm(n_out) + 1e-12)
        # Strictly right-handed frame: e1 = tang, binorm = n_out x tang => e1 x binorm = n_out
        binorm = np.cross(n_out, tang)

        twist = 0.30 if (idx % 2 == 0) else -0.30
        ct, st_w = np.cos(twist), np.sin(twist)
        e1 = tang
        e2 = ct * binorm + st_w * n_out
        e3 = -st_w * binorm + ct * n_out  # e1 x e2 = e3

        lv, luv = [], []
        for i in range(nu):
            a = 2.0 * np.pi * i / nu
            ca, sa = np.cos(a), np.sin(a)
            r_dir = ca * e1 + sa * e2
            for j in range(nv):
                b = 2.0 * np.pi * j / nv
                lv.append(p + R_maj * 1.18 * ca * e1 + R_maj * 0.68 * sa * e2 +
                          R_min * (np.cos(b) * r_dir + np.sin(b) * e3))
                luv.append([i / nu, j / nv])
        lt = []
        for i in range(nu):
            inext = (i + 1) % nu
            for j in range(nv):
                jnext = (j + 1) % nv
                a0, a1, a2, a3 = i * nv + j, inext * nv + j, inext * nv + jnext, i * nv + jnext
                # Outward-facing CCW winding
                lt.extend([[a0, a1, a2], [a0, a2, a3]])
        all_v.append(np.array(lv))
        all_uv.append(np.array(luv))
        all_t.append(np.array(lt, dtype=np.int32) + v_off)
        v_off += len(lv)
    return np.vstack(all_v), np.vstack(all_t), np.vstack(all_uv)

def cull_covered_body_tris(verts, tris, mode="tshirt"):
    c = (verts[tris[:, 0]] + verts[tris[:, 1]] + verts[tris[:, 2]]) / 3.0
    ax, y, z = np.abs(c[:, 0]), c[:, 1], c[:, 2]
    top_shorts = 0.998 - 0.034 * np.clip(z / 0.22, 0.0, 1.0)
    in_shorts = (y > 0.558) & (y < top_shorts) & (ax < 0.28)
    if mode == "tshirt":
        neck_dist = np.sqrt((ax / 0.114)**2 + ((z + 0.012) / 0.118)**2)
        collar_y = 1.552 - 0.044 * np.clip(z / 0.12, 0.0, 1.0) + 0.16 * np.maximum(0.0, neck_dist - 0.88)
        u_vec = np.array([0.418 - 0.274, 1.206 - 1.466, -0.022 - (-0.014)])
        u_vec /= np.linalg.norm(u_vec)
        s_arm = (ax - 0.274) * u_vec[0] + (y - 1.466) * u_vec[1] + (z + 0.014) * u_vec[2]
        in_shirt = (
            (y > 1.028) &
            (y < np.minimum(1.610, collar_y)) &
            ((ax <= 0.290) | ((ax <= 0.340) & (s_arm < 0.142)) | ((y >= 1.24) & (s_arm < 0.142)))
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
    head_mask = tri_y >= 1.560
    parts = []

    if np.any(head_mask):
        ht = tris[head_mask]
        used, inv = np.unique(ht, return_inverse=True)
        hv, ht_c = verts[used], inv.reshape(-1, 3)
        theta = np.arctan2(hv[:, 0], hv[:, 2] + 0.005)
        u_loc = np.clip(0.5 + theta / (2.0 * np.pi), 0.0, 1.0)
        v_loc = np.clip((hv[:, 1] - 1.550) / (1.900 - 1.550), 0.0, 1.0)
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
    """Smooth seam-free cylindrical UV unwrap (no jagged vertex-mask artifacts)."""
    x, y, z = verts[:, 0], verts[:, 1], verts[:, 2]
    theta = np.arctan2(x, z + 0.01)
    u_loc = np.clip(0.5 + theta / (2.0 * np.pi), 0.0, 1.0)
    v_loc = np.clip((y - 0.96) / (1.64 - 0.96), 0.0, 1.0)
    return split_uv_seams(verts, tris, u_loc, v_loc, (0.02, 0.24), (0.02, 0.48))

def unwrap_shorts_mesh(verts, tris):
    x, y, z = verts[:, 0], verts[:, 1], verts[:, 2]
    theta = np.arctan2(x, z + 0.005)
    u_loc = np.clip(0.5 + theta / (2.0 * np.pi), 0.0, 1.0)
    v_loc = np.clip((y - 0.50) / 0.56, 0.0, 1.0)
    return split_uv_seams(verts, tris, u_loc, v_loc, (0.26, 0.48), (0.02, 0.48))

def bake_albedo_atlas(res=2048, shirtless=False):
    img = np.full((res, res, 3), [188, 138, 112], dtype=np.float32)

    def paint_rect(u0, u1, v0, v1, fn):
        ix0, ix1 = int(round(u0 * res)), int(round(u1 * res))
        iy0, iy1 = int(round((1.0 - v1) * res)), int(round((1.0 - v0) * res))
        bx0, bx1 = max(0, ix0 - 8), min(res, ix1 + 8)
        by0, by1 = max(0, iy0 - 8), min(res, iy1 + 8)
        xs = (np.arange(bx0, bx1) + 0.5 - ix0) / max(1, ix1 - ix0)
        ys = 1.0 - (np.arange(by0, by1) + 0.5 - iy0) / max(1, iy1 - iy0)
        U, V = np.meshgrid(np.clip(xs, 0.0, 1.0), np.clip(ys, 0.0, 1.0))
        img[by0:by1, bx0:bx1] = np.clip(fn(U, V), 0, 255)

    # 1. Q1: HEAD & FACE LIKENESS (aligned precisely to SDF landmarks)
    def face_tex(U, V):
        theta = (U - 0.5) * 2.0 * np.pi
        ath = np.abs(theta)
        y = 1.550 + V * (1.900 - 1.550)

        # Warm tanned Caucasian / Azerbaijani skin base
        col = np.zeros(U.shape + (3,), dtype=np.float32)
        col[..., 0], col[..., 1], col[..., 2] = 194.0, 142.0, 114.0

        # Subtle skin pores & natural tonal mottling
        s_th, c_th = np.sin(theta), np.cos(theta)
        pores = (np.sin(s_th * 46.0 + y * 260.0) * np.cos(c_th * 46.0 - y * 210.0) * 3.0 +
                 np.sin(theta * 32.0 + y * 540.0) * 1.6)
        col += pores[..., None]

        # Natural ruddy warmth on cheeks, nose, forehead, and ears
        cheek = np.exp(-((ath - 0.54) / 0.28)**2 - ((y - 1.698) / 0.034)**2)
        nose  = np.exp(-(ath / 0.18)**2 - ((y - 1.694) / 0.026)**2)
        ear   = np.exp(-((ath - 1.56) / 0.22)**2 - ((y - 1.716) / 0.036)**2)
        warm  = np.clip(cheek * 0.55 + nose * 0.65 + ear * 0.50, 0.0, 1.0)
        col[..., 0] += warm * 14.0
        col[..., 1] -= warm * 4.5
        col[..., 2] -= warm * 5.5

        # Subtle sun-tan / shine warmth across bald dome & forehead creases (matching refs 2 & 4)
        dome_warm = np.exp(-((y - 1.835) / 0.055)**2)
        col[..., 0] += dome_warm * 5.0
        col[..., 1] += dome_warm * 2.0

        wrinkle1 = np.exp(-((y - 1.787) / 0.0022)**2) * np.exp(-(ath / 0.36)**4)
        wrinkle2 = np.exp(-((y - 1.801) / 0.0022)**2) * np.exp(-(ath / 0.30)**4)
        glabella_l = np.exp(-((ath - 0.052) / 0.018)**2) * np.exp(-((y - 1.758) / 0.011)**2)
        col *= (1.0 - 0.14 * (wrinkle1 + wrinkle2 * 0.85 + glabella_l * 1.15)[..., None])

        # Thick, dark, slightly furrowed masculine eyebrows (ath: 0.10 -> 0.56, y: 1.756)
        brow_t = np.clip((ath - 0.10) / 0.45, 0.0, 1.0)
        brow_y = 1.7535 + 0.0060 * np.sin(brow_t * np.pi * 0.88)
        brow_hair = 0.68 + 0.32 * np.sin(theta * 210.0 + y * 520.0)
        brow = (np.exp(-((y - brow_y) / 0.0064)**2) *
                np.exp(-((ath - 0.33) / 0.215)**4) *
                (ath > 0.08).astype(np.float32) * (ath < 0.62).astype(np.float32) * brow_hair)
        col = col * (1.0 - 0.92 * brow[..., None]) + np.array([26.0, 19.0, 16.0]) * (0.92 * brow[..., None])

        # Deep-set orbital crease, dark upper lash line & natural under-eye shading
        eye_sh   = np.exp(-((ath - 0.325) / 0.18)**2 - ((y - 1.734) / 0.014)**2)
        hood_cr  = np.exp(-((ath - 0.335) / 0.16)**4 - ((y - 1.745) / 0.0024)**2)
        lash     = np.exp(-((ath - 0.325) / 0.155)**4 - ((y - 1.7395) / 0.0022)**2)
        under_cr = np.exp(-((ath - 0.325) / 0.17)**2 - ((y - 1.716) / 0.0038)**2)
        col *= (1.0 - 0.20 * eye_sh[..., None] - 0.22 * hood_cr[..., None]
                    - 0.46 * lash[..., None] - 0.12 * under_cr[..., None])

        # Ear concha shadow
        ear_sh = np.exp(-((ath - 1.56) / 0.10)**2 - ((y - 1.716) / 0.018)**2)
        col *= (1.0 - 0.22 * ear_sh[..., None])

        # Natural masculine lips (ath < 0.31, y ~ 1.658) + soft lip crease
        lip = np.exp(-(ath / 0.30)**3) * np.exp(-((y - 1.658) / 0.0102)**2)
        col = col * (1.0 - 0.62 * lip[..., None]) + np.array([156.0, 96.0, 86.0]) * (0.62 * lip[..., None])
        mouth_c = np.exp(-(ath / 0.285)**4) * np.exp(-((y - 1.658) / 0.0018)**2)
        col *= (1.0 - 0.45 * mouth_c[..., None])

        # Nostril shadows (ath ~ 0.094, y ~ 1.681)
        nostril = np.exp(-((ath - 0.094) / 0.048)**2 - ((y - 1.681) / 0.0048)**2)
        col *= (1.0 - 0.52 * nostril[..., None])

        # Realistic short salt-and-pepper strongman stubble beard (jaw, chin, cheeks, mustache)
        cheek_top_y = 1.684 - 0.014 * np.clip((ath - 0.32) / 0.55, 0.0, 1.0)
        jaw_beard = (np.clip((cheek_top_y - y) / 0.018, 0.0, 1.0) *
                     np.clip((y - 1.588) / 0.016, 0.0, 1.0) *
                     np.exp(-(ath / 1.02)**4))
        mustache  = (np.exp(-(ath / 0.36)**4) *
                     np.exp(-((y - 1.672) / 0.0085)**2))
        beard_mask = np.clip(np.maximum(jaw_beard, mustache * 0.92) * (1.0 - lip * 0.95), 0.0, 1.0)

        # High-frequency bristle dots + subtle salt-and-pepper gray flecks (matches ref 4!)
        bristle1 = 0.5 + 0.5 * np.sin(theta * 340.0 + np.sin(y * 620.0) * 1.5) * np.cos(y * 1680.0)
        bristle2 = 0.5 + 0.5 * np.sin(theta * 510.0 - y * 2150.0)
        gray_fleck = ((np.sin(theta * 270.0 + y * 980.0) * np.cos(theta * 190.0 - y * 1340.0)) > 0.55).astype(np.float32)

        stubble_density = beard_mask * (0.42 + 0.58 * (0.65 * bristle1 + 0.35 * bristle2))
        dark_stubble = np.array([58.0, 48.0, 43.0])
        gray_stubble = np.array([148.0, 142.0, 138.0])
        stubble_col = dark_stubble * (1.0 - 0.32 * gray_fleck[..., None]) + gray_stubble * (0.32 * gray_fleck[..., None])

        stubble_alpha = np.clip(stubble_density * 0.44, 0.0, 0.52)[..., None]
        col = col * (1.0 - stubble_alpha) + stubble_col * stubble_alpha
        return col

    paint_rect(0.02, 0.48, 0.52, 0.98, face_tex)

    # 2. Q2: BODY SKIN (+ realistic strongman chest/belly/arm/shin hair)
    def body_tex(U, V):
        theta = (U - 0.5) * 2.0 * np.pi
        ath = np.abs(theta)
        y = V * 1.60

        col = np.zeros(U.shape + (3,), dtype=np.float32)
        col[..., 0], col[..., 1], col[..., 2] = 190.0, 140.0, 114.0

        tex = np.sin(theta * 24.0 + y * 90.0) * np.cos(y * 120.0 - theta * 16.0) * 3.0
        col += tex[..., None]

        # Subtle natural pectoral shadow & nipples
        pec_under = np.exp(-((ath - 0.58) / 0.36)**2 - ((y - 1.345) / 0.024)**2)
        col *= (1.0 - 0.08 * pec_under[..., None])

        nip = np.exp(-((ath - 0.72) / 0.105)**2 - ((y - 1.384) / 0.016)**2)
        col = col * (1.0 - 0.75 * nip[..., None]) + np.array([128.0, 74.0, 64.0]) * (0.75 * nip[..., None])

        navel = np.exp(-(ath / 0.072)**2 - ((y - 1.095) / 0.015)**2)
        col *= (1.0 - 0.44 * navel[..., None])

        # Fine dark body hair texture
        strand = (0.5 + 0.5 * np.sin(theta * 145.0 + np.sin(y * 95.0) * 4.0) *
                  np.cos(y * 320.0 + np.cos(theta * 60.0) * 2.5))
        strand2 = 0.5 + 0.5 * np.sin(theta * 265.0 - y * 485.0)
        hair_pat = np.clip(0.65 * strand + 0.35 * strand2, 0.0, 1.0)
        hair_col = np.array([38.0, 26.0, 21.0])

        shin_h = np.exp(-((y - 0.31) / 0.14)**4) * 0.20 * hair_pat
        arm_h  = np.exp(-((ath - 1.57) / 0.55)**4) * np.exp(-((y - 1.11) / 0.14)**4) * 0.18 * hair_pat
        h_mask = np.maximum(shin_h, arm_h)

        if shirtless:
            chest_h   = np.exp(-(ath / 0.90)**2) * np.exp(-((y - 1.415) / 0.095)**2)
            sternum_h = np.exp(-(ath / 0.28)**2) * np.exp(-((y - 1.395) / 0.115)**2)
            belly_h   = np.exp(-(ath / 0.60)**2) * np.exp(-((y - 1.210) / 0.165)**2)
            torso_h   = np.clip((chest_h * 0.54 + sternum_h * 0.36 + belly_h * 0.42) * (0.40 + 0.60 * hair_pat), 0.0, 0.74)
            h_mask    = np.maximum(h_mask, torso_h)

        col = col * (1.0 - h_mask[..., None]) + hair_col * h_mask[..., None]
        return col

    paint_rect(0.52, 0.98, 0.52, 0.98, body_tex)

    # 3. Q3L: CLEAN CHARCOAL-BLACK ATHLETIC COMPRESSION T-SHIRT + CHEST 3-BAR EMBLEM
    def shirt_tex(U, V):
        col = np.zeros(U.shape + (3,), dtype=np.float32)
        weave = 2.6 * np.sin(U * 420.0) * np.sin(V * 420.0)
        # Subtle matte dark charcoal-black jersey (matching refs 2 & 4)
        col[..., 0] = 32.0 + weave
        col[..., 1] = 33.0 + weave
        col[..., 2] = 37.0 + weave

        # Subtle horizontal athletic stretch sheen across chest/stomach
        fold_sh = 3.5 * np.sin(V * 70.0) * np.exp(-((V - 0.40) / 0.22)**2)
        col += fold_sh[..., None]

        # Crisp white 3-bar athletic emblem centered on upper chest (U=0.50, V~0.72)
        du = (U - 0.500) * 1.0
        dv = (V - 0.725) * 1.6
        # Rotate slightly for sporty slanted bars
        ang = 0.46
        ru = du * np.cos(ang) - dv * np.sin(ang)
        rv = du * np.sin(ang) + dv * np.cos(ang)
        bar1 = (np.abs(ru + 0.018) < 0.0042) & (dv > -0.012) & (dv < 0.008)
        bar2 = (np.abs(ru - 0.000) < 0.0042) & (dv > -0.012) & (dv < 0.022)
        bar3 = (np.abs(ru - 0.018) < 0.0042) & (dv > -0.012) & (dv < 0.036)
        emblem = bar1 | bar2 | bar3
        col[emblem] = np.array([232.0, 235.0, 240.0])

        # Subtle dark ribbed collar stitching line near top
        collar_st = np.exp(-((V - 0.87) / 0.012)**2)
        col *= (1.0 - 0.14 * collar_st[..., None])
        return col

    paint_rect(0.02, 0.24, 0.02, 0.48, shirt_tex)

    # 4. Q3R: CLEAN BLACK ATHLETIC SHORTS (NO BUGGY GRAY PATCH!)
    def shorts_tex(U, V):
        col = np.zeros(U.shape + (3,), dtype=np.float32)
        mesh = 2.4 * np.sin(U * 340.0) * np.cos(V * 380.0)
        col[..., 0] = 22.0 + mesh
        col[..., 1] = 23.0 + mesh
        col[..., 2] = 27.0 + mesh

        # Clean ribbed elastic waistband
        wb = (V > 0.91).astype(np.float32)
        col += (wb * 3.0 * np.sin(U * 180.0))[..., None]
        # Subtle waistband horizontal stitch line
        wb_st = np.exp(-((V - 0.91) / 0.004)**2)
        col *= (1.0 - 0.22 * wb_st[..., None])

        # Clean subtle side seams (left & right outer hips at U=0.25 and U=0.75)
        seam = np.exp(-((np.abs(U - 0.25)) / 0.004)**2) + np.exp(-((np.abs(U - 0.75)) / 0.004)**2)
        col += (seam * 5.0)[..., None]

        # Subtle thin dark charcoal drawstrings (no giant blurry rectangle!)
        cord_l = np.exp(-((U - 0.493 - 0.004 * np.sin(V * 40.0)) / 0.0018)**2)
        cord_r = np.exp(-((U - 0.507 + 0.004 * np.sin(V * 40.0)) / 0.0018)**2)
        cords = np.clip(cord_l + cord_r, 0.0, 1.0) * ((V > 0.82) & (V < 0.93)).astype(np.float32)
        col = col * (1.0 - 0.65 * cords[..., None]) + np.array([56.0, 58.0, 64.0]) * (0.65 * cords[..., None])
        return col

    paint_rect(0.26, 0.48, 0.02, 0.48, shorts_tex)

    # 5. Q4A: REALISTIC DARK BROWN EYEBALLS (matching Elmin's eyes)
    def eye_tex(U, V):
        dx, dy = U - 0.5, V - 0.5
        r = np.sqrt(dx * dx + dy * dy)
        ang = np.arctan2(dy, dx)
        col = np.zeros(U.shape + (3,), dtype=np.float32)
        # Natural sclera with gentle edge warmth
        col[..., 0], col[..., 1], col[..., 2] = 236.0, 230.0, 224.0
        pink = np.clip((r - 0.29) / 0.22, 0.0, 1.0)
        col[..., 1] -= pink * 16.0; col[..., 2] -= pink * 18.0
        # Rich dark brown iris with radial fibers
        iris_m = r < 0.255
        fibers = 9.0 * np.sin(ang * 26.0) * np.sin(r * 48.0)
        col[iris_m, 0] = 56.0 + fibers[iris_m]
        col[iris_m, 1] = 35.0 + fibers[iris_m] * 0.65
        col[iris_m, 2] = 22.0 + fibers[iris_m] * 0.45
        # Dark limbal ring
        col[(r >= 0.220) & (r < 0.260)] *= 0.52
        # Crisp black pupil
        col[r < 0.110] = np.array([8.0, 7.0, 7.0])
        # Subtle wet corneal catchlight
        col[np.sqrt((dx - 0.052)**2 + (dy - 0.052)**2) < 0.030] = np.array([250.0, 250.0, 255.0])
        return col

    paint_rect(0.52, 0.74, 0.26, 0.48, eye_tex)

    # 6. Q4B: BRUSHED SILVER CURB CHAIN
    def silver_tex(U, V):
        col = np.zeros(U.shape + (3,), dtype=np.float32)
        brush = 8.0 * np.sin(U * 180.0 + V * 24.0)
        col[..., 0] = 222.0 + brush
        col[..., 1] = 226.0 + brush
        col[..., 2] = 234.0 + brush
        return col

    paint_rect(0.76, 0.98, 0.26, 0.48, silver_tex)

    # 7. Q4C: CRISP 3-STRIPE ATHLETIC POOL SLIDES (FLIP-FLOPS)
    def slides_tex(U, V):
        col = np.zeros(U.shape + (3,), dtype=np.float32)
        # Matte black rubber base with subtle synthetic grain
        grain = 2.0 * np.sin(U * 300.0) * np.cos(V * 240.0)
        col[..., 0] = 22.0 + grain
        col[..., 1] = 22.0 + grain
        col[..., 2] = 26.0 + grain

        # Crisp white midsole accent band around sole sidewall (V in [0.14, 0.25])
        col[(V > 0.14) & (V < 0.25)] = np.array([232.0, 235.0, 240.0])

        # Padded upper strap region (V >= 0.50): 3 crisp iconic white stripes across arch
        sv = (V - 0.52) / 0.44
        in_arch = (U > 0.05) & (U < 0.95)
        stripes = (V >= 0.50) & in_arch & (
            ((sv > 0.13) & (sv < 0.28)) |
            ((sv > 0.42) & (sv < 0.57)) |
            ((sv > 0.71) & (sv < 0.86))
        )
        col[stripes] = np.array([242.0, 244.0, 248.0])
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
        "mat_skin":   (0.00, 0.60),
        "mat_eyes":   (0.00, 0.06),
        "mat_shirt":  (0.00, 0.85),
        "mat_shorts": (0.00, 0.88),
        "mat_slides": (0.00, 0.52),
        "mat_silver": (0.95, 0.18),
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
        "asset": {"version": "2.0", "generator": "Elmin Mehdiyev Procedural 3D Generator v2"},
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
    # High-res adaptive grid (~3.3mm on face/ears, ~5.5mm on hands/toes, strictly < 65k tris)
    xs = make_adaptive_axis(-0.63, 0.63, base_step=0.0192, dense_regions=[
        ( 0.00, 0.140, 3.7),   # ultra-detailed broad face, eyelids, nose & ears
        ( 0.52, 0.105, 2.2),   # crisp left hand/fingers
        (-0.52, 0.105, 2.2),   # crisp right hand/fingers
    ])
    ys = make_adaptive_axis(0.00, 1.92, base_step=0.0208, dense_regions=[
        (1.72, 0.175, 4.0),    # ultra-detailed face & head
        (0.86, 0.105, 1.8),    # hands
        (0.06, 0.075, 1.5),    # crisp toes peeking from slides
    ])
    zs = make_adaptive_axis(-0.24, 0.28, base_step=0.0192, dense_regions=[
        (0.10, 0.125, 3.3),    # front face relief & toes
    ])

    X, Y, Z = np.meshgrid(xs, ys, zs, indexing='ij')
    V = elmin_body_sdf(X, Y, Z, for_shirt=False)
    raw_v, raw_q = surface_nets(xs, ys, zs, V)
    raw_v = taubin_smooth(raw_v, raw_q, iterations=4, lam=0.45, mu=-0.47)
    raw_v = project_to_sdf(raw_v, elmin_body_sdf, steps=2)
    raw_v = taubin_smooth(raw_v, raw_q, iterations=2, lam=0.28, mu=-0.29)
    raw_t = np.vstack([raw_q[:, [0, 1, 2]], raw_q[:, [0, 2, 3]]])

    print(f"[2/4] Building Eyes, Shorts, Fixed 3-Stripe Slides, T-Shirt & Silver Chain... ({time.time()-t0:.2f}s)")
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
            sh_v_raw, sh_t_raw = build_fitted_tshirt(raw_v, raw_t)
            sh_v, sh_t, sh_uv = unwrap_shirt_mesh(sh_v_raw, sh_t_raw)
            submeshes.append({"name": "Athletic_TShirt", "material": "mat_shirt", "verts": sh_v, "tris": sh_t, "uvs": sh_uv})
        else:
            ch_v, ch_t, ch_uv_loc = build_silver_chain(elmin_body_sdf, n_links=38)
            ch_uv = np.column_stack([0.76 + ch_uv_loc[:, 0] * 0.22, 0.26 + ch_uv_loc[:, 1] * 0.22])
            submeshes.append({"name": "Silver_Chain", "material": "mat_silver", "verts": ch_v, "tris": ch_t, "uvs": ch_uv})

        total_verts = sum(len(s["verts"]) for s in submeshes)
        total_tris  = sum(len(s["tris"])  for s in submeshes)
        budget_ok = "OK" if total_tris < MAX_TRIS else "WARNING: OVER BUDGET"
        print(f"  -> {mode.upper()} Polycount: {total_tris:,} triangles ({total_verts:,} verts) [{budget_ok} < {MAX_TRIS:,}]")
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