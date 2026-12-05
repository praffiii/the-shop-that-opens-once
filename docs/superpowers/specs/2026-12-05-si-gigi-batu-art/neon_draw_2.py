"""
Pixel art for Si Gigi Batu (Megalodon) — Rise Beat ("neon-rise-2.png").
Drawn strictly from scratch in code at native 320x180 art resolution (integer pixels,
no gradients/blur/Bayer dithering, crisp 1px #2a1b22 ink outline, sculptural colour bands,
warm lantern rim-light from Arlo's jetty lamp), upscaled 6x nearest-neighbor and
alpha-composited over cloudy-night.png.
"""
import math
import os
from PIL import Image, ImageDraw

DIR = os.path.dirname(os.path.abspath(__file__))
W, H = 320, 180

# --- Palette: Bellwood storm-night harmonious, NO muddy/black horror palette ---
INK         = (42, 27, 34, 255)      # #2a1b22 (PX.PAL.ink)
PUPIL       = (27, 16, 22, 255)      # #1b1016 (PX.PAL.pupil)
EYE_RIM     = (56, 40, 74, 255)      # #38284a

# Dorsal stone-blue / slate-lilac ramp (5 crisp steps, top-left cool storm light)
SKIN_DEEP   = (66, 74, 118, 255)     # #424a76
SKIN_DARK   = (88, 98, 148, 255)     # #586294
SKIN_MID    = (118, 130, 182, 255)   # #7682b6
SKIN_LIGHT  = (156, 168, 214, 255)   # #9ca8d6
SKIN_HI     = (202, 212, 240, 255)   # #cad4f0

# Countershaded ventral belly ramp
BELLY_SHADE = (148, 156, 194, 255)   # #949cc2
BELLY_MID   = (190, 196, 224, 255)   # #bec4e0
BELLY_LIGHT = (226, 230, 244, 255)   # #e2e6f4

# Warm bounce light from Arlo's jetty lantern at (204, 101)
LAMP_WARM   = (232, 206, 160, 255)   # #e8cea0
LAMP_HI     = (255, 242, 192, 255)   # #fff2c0

# Gums & cavernous throat (true shark rose-coral -> deep plum, never black)
GUM_HI      = (242, 160, 180, 255)   # #f2a0b4
GUM_MID     = (208, 112, 140, 255)   # #d0708c
GUM_DARK    = (154, 68, 98, 255)     # #9a4462
THROAT_MID  = (104, 46, 80, 255)     # #682e50
THROAT_DEEP = (66, 30, 58, 255)      # #421e3a

# Stone teeth ("Si Gigi Batu": broad, ancient ivory/stone triangles)
TOOTH_HI    = (255, 250, 240, 255)   # #fffaf0
TOOTH_MID   = (234, 224, 202, 255)   # #eae0ca
TOOTH_SHADE = (182, 174, 166, 255)   # #b6aea6
TOOTH_DEEP  = (128, 120, 134, 255)   # #807886

# Nictitating membrane (opalescent pale white-lilac)
MEM_LIGHT   = (234, 238, 248, 255)   # #eaeef8
MEM_MID     = (186, 194, 224, 255)   # #bac2e0

# Father's brass hook & fishing line
BRASS_HI    = (255, 240, 179, 255)   # #fff0b3
BRASS_MID   = (247, 207, 106, 255)   # #f7cf6a
BRASS_DARK  = (168, 115, 47, 255)    # #a8732f
LINE_COL    = (246, 236, 208, 255)   # #f6ecd0

# Crashing wave collar & submerged sea
FOAM_HI     = (236, 242, 255, 255)   # #ecf2ff
FOAM_MID    = (176, 192, 232, 255)   # #b0c0e8
FOAM_SHADE  = (114, 130, 186, 255)   # #7282ba
SEA_MID     = (64, 74, 130, 255)     # #404a82
SEA_DARK    = (46, 55, 106, 255)     # #2e376a
SUB_DARK    = (36, 44, 88, 255)      # #242c58


def make_mask(poly):
    m = Image.new("1", (W, H), 0)
    ImageDraw.Draw(m).polygon([(round(x), round(y)) for x, y in poly], fill=1)
    return m


def catmull_rom(pts, steps=12):
    out = []
    n = len(pts)
    for i in range(n - 1):
        p0 = pts[max(0, i - 1)]
        p1 = pts[i]
        p2 = pts[i + 1]
        p3 = pts[min(n - 1, i + 2)]
        for s in range(steps):
            t = s / steps
            t2 = t * t
            t3 = t2 * t
            x = 0.5 * ((2 * p1[0]) + (-p0[0] + p2[0]) * t +
                       (2 * p0[0] - 5 * p1[0] + 4 * p2[0] - p3[0]) * t2 +
                       (-p0[0] + 3 * p1[0] - 3 * p2[0] + p3[0]) * t3)
            y = 0.5 * ((2 * p1[1]) + (-p0[1] + p2[1]) * t +
                       (2 * p0[1] - 5 * p1[1] + 4 * p2[1] - p3[1]) * t2 +
                       (-p0[1] + 3 * p1[1] - 3 * p2[1] + p3[1]) * t3)
            out.append((x, y))
    out.append(pts[-1])
    return out


def curve_lengths(curve):
    cum = [0.0]
    for i in range(1, len(curve)):
        cum.append(cum[-1] + math.hypot(curve[i][0] - curve[i - 1][0],
                                        curve[i][1] - curve[i - 1][1]))
    return cum


def sample_arclen(curve, cum, s_dist):
    """Sample point and unit tangent at arc-length distance s_dist along curve."""
    s = max(0.0, min(cum[-1], s_dist))
    lo, hi = 0, len(cum) - 1
    while lo + 1 < hi:
        mid = (lo + hi) // 2
        if cum[mid] <= s:
            lo = mid
        else:
            hi = mid
    seg = max(1e-6, cum[hi] - cum[lo])
    f = (s - cum[lo]) / seg
    x = curve[lo][0] * (1 - f) + curve[hi][0] * f
    y = curve[lo][1] * (1 - f) + curve[hi][1] * f
    a = curve[max(0, lo - 2)]
    b = curve[min(len(curve) - 1, hi + 2)]
    tx, ty = b[0] - a[0], b[1] - a[1]
    L = math.hypot(tx, ty) or 1.0
    return x, y, tx / L, ty / L


def curve_normal(curve, idx, toward_pt):
    a = curve[max(0, idx - 2)]
    b = curve[min(len(curve) - 1, idx + 2)]
    tx, ty = b[0] - a[0], b[1] - a[1]
    L = math.hypot(tx, ty) or 1.0
    nx, ny = -ty / L, tx / L
    if (toward_pt[0] - curve[idx][0]) * nx + (toward_pt[1] - curve[idx][1]) * ny < 0:
        nx, ny = -nx, -ny
    return nx, ny


def offset_toward(curve, dist_fn, toward_pt, sign=1.0):
    n = max(1, len(curve) - 1)
    out = []
    for i, (x, y) in enumerate(curve):
        nx, ny = curve_normal(curve, i, toward_pt)
        d = dist_fn(i / n) * sign
        out.append((x + nx * d, y + ny * d))
    return out


def put(px, x, y, c):
    xi, yi = int(round(x)), int(round(y))
    if 0 <= xi < W and 0 <= yi < H:
        px[xi, yi] = c


def draw_line(px, x0, y0, x1, y1, c):
    x0, y0, x1, y1 = int(round(x0)), int(round(y0)), int(round(x1)), int(round(y1))
    dx = abs(x1 - x0)
    dy = -abs(y1 - y0)
    sx = 1 if x0 < x1 else -1
    sy = 1 if y0 < y1 else -1
    err = dx + dy
    while True:
        put(px, x0, y0, c)
        if x0 == x1 and y0 == y1:
            break
        e2 = 2 * err
        if e2 >= dy:
            err += dy
            x0 += sx
        if e2 <= dx:
            err += dx
            y0 += sy


def draw_tooth(px, bx, by, dir_x, dir_y, length, half_w,
               col_hi, col_mid, col_shade, root_col=None,
               chipped=False, curve_amt=0.0, fp_mask=None,
               allowed_root_mask=None):
    """Draw a broad, sculpted megalodon triangular blade pointing along (dir_x, dir_y).
    Uses crisp 3-step stone bevel shading and an optional root-only gum socket crease
    (clamped to allowed_root_mask when provided so root shadow never bleeds onto outer lip skin)."""
    L = math.hypot(dir_x, dir_y) or 1.0
    ux, uy = dir_x / L, dir_y / L
    # Left-facing light normal (pointing roughly toward -x)
    nx, ny = -uy, ux
    if nx > 0:
        nx, ny = -nx, -ny

    tip_x = bx + ux * length - nx * curve_amt
    tip_y = by + uy * length - ny * curve_amt

    p_left = (bx + nx * half_w, by + ny * half_w)
    p_right = (bx - nx * half_w, by - ny * half_w)
    p_mid_l = (bx + ux * (length * 0.42) + nx * (half_w * 0.64 - curve_amt * 0.25),
               by + uy * (length * 0.42) + ny * (half_w * 0.64 - curve_amt * 0.25))
    p_mid_r = (bx + ux * (length * 0.42) - nx * (half_w * 0.56 + curve_amt * 0.25),
               by + uy * (length * 0.42) - ny * (half_w * 0.56 + curve_amt * 0.25))

    if chipped:
        poly = [
            p_left, p_mid_l,
            (tip_x + nx * 0.85, tip_y + ny * 0.85),
            (tip_x - ux * 2.3 - nx * 0.2, tip_y - uy * 2.3 - ny * 0.2),
            p_mid_r, p_right
        ]
    else:
        poly = [p_left, p_mid_l, (tip_x, tip_y), p_mid_r, p_right]

    m = make_mask(poly)
    mp = m.load()

    y0 = max(0, int(min(p[1] for p in poly)) - 2)
    y1 = min(H, int(max(p[1] for p in poly)) + 3)
    x0 = max(0, int(min(p[0] for p in poly)) - 2)
    x1 = min(W, int(max(p[0] for p in poly)) + 3)

    if root_col is not None:
        for y in range(y0, y1):
            for x in range(x0, x1):
                if not mp[x, y]:
                    vx, vy = x - bx, y - by
                    along = vx * ux + vy * uy
                    if along < 2.0 and px[x, y][3] > 0:
                        if allowed_root_mask is not None and not allowed_root_mask[x, y]:
                            continue
                        if any(0 <= x + dx < W and 0 <= y + dy < H and mp[x + dx, y + dy]
                               for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                            px[x, y] = root_col

    for y in range(y0, y1):
        for x in range(x0, x1):
            if not mp[x, y]:
                continue
            vx, vy = x - bx, y - by
            along = vx * ux + vy * uy
            across = vx * nx + vy * ny
            cur_hw = max(0.75, half_w * (1.0 - along / max(1.0, length)))
            if along < 1.0:
                px[x, y] = col_shade
            elif across > cur_hw * 0.22:
                px[x, y] = col_hi
            elif across < -cur_hw * 0.26:
                px[x, y] = col_shade
            else:
                px[x, y] = col_mid
            if fp_mask is not None:
                fp_mask[x, y] = 1


def render_rise():
    art = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    px = art.load()

    # =========================================================================
    # 1. SUBMERGED MASS UNDER THE SEA (strictly clear of bottom HUD bar!)
    # =========================================================================
    sub_poly = [
        (214, 146), (320, 144), (320, 178), (262, 178), (255, 162), (222, 161), (214, 152)
    ]
    sub_m = make_mask(sub_poly)
    sub_p = sub_m.load()
    for y in range(145, H):
        for x in range(212, W):
            if not sub_p[x, y]:
                continue
            if y >= 164 and x < 258:
                continue
            if y % 4 == 0 and ((x // 5 + y) % 3 == 0):
                px[x, y] = SEA_MID
            elif y % 2 == 0 and x < 248:
                px[x, y] = SEA_DARK
            else:
                px[x, y] = SUB_DARK

    # =========================================================================
    # 2. MAIN BREACHING SILHOUETTE — True 3/4-Side Megalodon Overhanging Jetty
    #    - Overhanging conical snout at (168, 16) tucks smoothly into upper jaw.
    #    - Convex upper jaw arch sweeps boldly from under snout to corner (256, 75).
    #    - Lower jaw swings wide open to (215, 105) with a solid, skinned blunt
    #      mandible chin below it at (212, 108), clearing Arlo's lantern (204, 101)
    #      and keeping the taut fishing line cleanly visible across the dark throat!
    # =========================================================================
    dorsal_curve = catmull_rom([
        (168, 16),   # pointed overhanging megalodon snout tip
        (182, 8),    # upper snout slope
        (206, 0),    # heavy brow/cranial crest
        (238, -8),   # colossal dorsal back breaks out past top border
        (330, -10),
    ], steps=14)

    snout_under = catmull_rom([
        (168, 16),
        (171, 22),   # thick nose underside
        (179, 27),   # snout overhang tuck
        (187, 32),   # snout skin wraps gently over protruding upper jaw root
    ], steps=10)

    # CONVEX upper lip skin arch (classic menacing great white / megalodon maxilla)
    upper_lip_arch = catmull_rom([
        (187, 32),   # front center tucked cleanly under snout overhang
        (206, 37),   # bold outward/upward convex arch
        (225, 48),
        (242, 61),
        (256, 75),   # deep near jaw corner (Father's brass hook sits here)
    ], steps=14)

    # Near lower jaw INNER lip line (corner sweeping wide open down to front lower lip)
    lower_lip_arch = catmull_rom([
        (256, 75),   # near jaw corner
        (245, 90),
        (230, 100),
        (213, 103),  # lower jaw front lip merges smoothly into rounded blunt chin!
    ], steps=14)

    # Solid, heavy skinned lower mandible chin & muscular throat sweeping into chest
    chin_throat_chest = catmull_rom([
        (213, 103),  # meets front lower lip seamlessly (no horizontal step!)
        (212, 108),  # heavy blunt lantern-lit chin front (5px clear of lantern x=202..207!)
        (214, 114),  # solid jawbone underside
        (217, 121),
        (221, 130),  # muscular throat
        (221, 140),
        (219, 150),
    ], steps=10)

    body_poly = (
        dorsal_curve
        + [(330, 152), (219, 150)]
        + list(reversed(chin_throat_chest))
        + list(reversed(lower_lip_arch))
        + list(reversed(upper_lip_arch))
        + list(reversed(snout_under))
    )
    body_m = make_mask(body_poly)
    bp = body_m.load()

    # Swept pectoral fin shoulder emerging from lower-right foam
    pec_poly = catmull_rom([
        (292, 114),
        (308, 125),
        (322, 138),
        (324, 152),
        (288, 150),
    ], steps=6)
    pec_m = make_mask(pec_poly)
    pec_p = pec_m.load()

    # =========================================================================
    # 2B. TRUE 3/4-PERSPECTIVE GAPE & RECESSED FAR JAW ARCHES
    #     Smoothly curved far upper & far lower arches meet at the deeply recessed
    #     far jaw corner (225, 70), creating a clean open-air bite wedge (>)!
    # =========================================================================
    far_upper_arch = catmull_rom([
        (187, 32),   # tucked cleanly beneath snout overhang (no protruding pink nose-bump!)
        (189, 38),   # smooth curved front of protruding upper jaw
        (200, 46),   # sweeps cleanly inward parallel to near upper jaw
        (213, 58),
        (225, 70),   # smoothly rounded, deeply recessed far jaw corner!
    ], steps=12)

    far_lower_arch = catmull_rom([
        (225, 70),   # deeply recessed far jaw corner
        (219, 82),   # far lower jaw sweeps forward-down toward chin
        (213, 94),   # rounded far-front turn of lower mandible U
        (213, 103),  # merges seamlessly into front lower lip & chin!
    ], steps=12)

    gape_poly = (
        upper_lip_arch
        + lower_lip_arch
        + list(reversed(far_lower_arch))
        + list(reversed(far_upper_arch))
    )
    gape_m = make_mask(gape_poly)
    gp = gape_m.load()

    # Small tight labial hinge fold ONLY right behind the curved far corner (225, 70)
    far_hinge_poly = catmull_rom([
        (218, 63), (225, 70), (221, 79), (224, 71), (220, 64)
    ], steps=4)
    far_hinge_m = make_mask(far_hinge_poly)
    fhp = far_hinge_m.load()

    full_m = Image.new("1", (W, H), 0)
    fp = full_m.load()
    for y in range(H):
        for x in range(W):
            if bp[x, y] or gp[x, y] or pec_p[x, y] or fhp[x, y]:
                fp[x, y] = 1

    # Precompute boundaries for organic sculptural shading
    left_edge = {}
    for y in range(H):
        for x in range(160, W):
            if bp[x, y]:
                left_edge[y] = x
                break
    dorsal_y = {}
    for x in range(165, W):
        for y in range(H):
            if bp[x, y]:
                dorsal_y[x] = y
                break

    # =========================================================================
    # 3. ORGANIC CURVED SCULPTURAL SHADING (Zero Straight Stripes, Zero Dither!)
    # =========================================================================
    for y in range(H):
        for x in range(W):
            if not bp[x, y]:
                continue

            # Organic curved countershading line sweeping behind jaw corner into chest
            belly_x = 247.0 + 7.5 * math.sin((y - 75.0) * 0.085)
            if y < 78:
                is_belly = False
            elif y < 106:
                t_j = (y - 78.0) / 28.0
                is_belly = x < (254.0 - 4.0 * (1.0 - t_j))
            else:
                belly_x += max(0.0, y - 106.0) * 1.15
                is_belly = x < belly_x

            if is_belly:
                dist_lamp = math.hypot((x - 204.0) * 1.05, (y - 103.0) * 0.92)
                rim = x - left_edge.get(y, x)
                if dist_lamp < 34 and y < 134 and rim < 4:
                    c = LAMP_HI if rim < 2 and dist_lamp < 26 else LAMP_WARM
                elif dist_lamp < 34 and y < 134 and rim < 9:
                    c = BELLY_LIGHT
                else:
                    dist_from_edge = belly_x - x
                    if dist_from_edge > 16:
                        c = BELLY_LIGHT
                    elif dist_from_edge > 6:
                        c = BELLY_MID
                    else:
                        c = BELLY_SHADE
            else:
                ridge_y = 14.0 + max(0.0, (x - 172.0)) * 0.34 + 0.0022 * max(0.0, x - 190.0) ** 2
                off = y - ridge_y
                back_wrap = max(0.0, (x - 244.0) * 0.65 - (y * 0.32))
                flank_drop = max(0.0, (x - 266.0) * 0.38 + max(0.0, y - 82.0) * 0.25)

                shade_val = abs(off) * 0.42 + back_wrap * 0.95 + flank_drop * 0.55
                lift_x = max(0.0, min(1.0, (262.0 - x) / 34.0))
                lift_y = max(0.0, min(1.0, (74.0 - y) / 28.0))
                shade_val -= 10.5 * lift_x * lift_y

                if shade_val < 5.5:
                    c = SKIN_LIGHT
                elif shade_val < 18.0:
                    c = SKIN_MID
                elif shade_val < 33.0:
                    c = SKIN_DARK
                else:
                    c = SKIN_DEEP

                dy_top = y - dorsal_y.get(x, 0)
                if dy_top <= 2 and x < 236:
                    c = SKIN_HI if (dy_top <= 1 and x < 218) else SKIN_LIGHT
                elif dy_top <= 5 and x < 216:
                    c = SKIN_LIGHT

                # Muscular cheek-jaw crease behind corner (256, 75)
                if 252 <= x <= 272 and 72 <= y <= 98:
                    crease = (y - 75.0) - (x - 255.0) * 0.85
                    if -2.5 <= crease <= 3.5:
                        c = SKIN_DEEP if crease < 0.8 else SKIN_DARK

            px[x, y] = c

    # Despeckle pass to smooth lone stair pixels on skin bands
    SKIN = {SKIN_DEEP, SKIN_DARK, SKIN_MID, SKIN_LIGHT, BELLY_SHADE, BELLY_MID, BELLY_LIGHT}
    for _ in range(2):
        snap = {}
        for y in range(1, H - 1):
            for x in range(1, W - 1):
                if not bp[x, y] or px[x, y] not in SKIN:
                    continue
                around = [px[x + dx, y + dy] for dx in (-1, 0, 1) for dy in (-1, 0, 1) if dx or dy]
                best = max(set(around), key=around.count)
                if best != px[x, y] and best in SKIN and around.count(best) >= 5:
                    snap[(x, y)] = best
        for (x, y), c in snap.items():
            px[x, y] = c

    # Pectoral fin curved shading
    for y in range(112, 152):
        for x in range(286, W):
            if pec_p[x, y]:
                edge = (y - 114) - (x - 292) * 0.88
                if edge < -3:
                    px[x, y] = SKIN_LIGHT
                elif edge < 7:
                    px[x, y] = SKIN_MID
                elif edge < 18:
                    px[x, y] = SKIN_DARK
                else:
                    px[x, y] = SKIN_DEEP

    # Warm golden rim-light on wet snout underside facing lantern
    for (lx, ly) in snout_under:
        xi, yi = int(round(lx)), int(round(ly))
        if 0 <= xi < W and 0 <= yi < H and bp[xi, yi]:
            put(px, xi, yi, LAMP_WARM)
            if yi - 1 >= 0 and bp[xi, yi - 1]:
                put(px, xi, yi - 1, SKIN_LIGHT)

    # =========================================================================
    # 4. CAVERNOUS 3D MOUTH INTERIOR: VAULTED PALATE, DEEP PLUM GULLET & TONGUE
    #    Clean flat colour bands (rose/plum, NEVER black, ZERO speckles!)
    # =========================================================================
    for y in range(60, 82):
        for x in range(214, 228):
            if fhp[x, y] and not bp[x, y]:
                px[x, y] = SKIN_DEEP

    for y in range(28, 108):
        for x in range(180, 260):
            if not gp[x, y]:
                continue
            # Deep cavernous gullet centered deep in back-right throat around (236, 70)
            dx_g = (x - 236.0) / 19.0
            dy_g = (y - 70.0) / 15.0
            u_g = dx_g * 0.86 + dy_g * 0.51
            v_g = -dx_g * 0.51 + dy_g * 0.86
            d_gullet = math.hypot(u_g, v_g * 1.08)

            if d_gullet < 0.96:
                px[x, y] = THROAT_DEEP
            elif d_gullet < 1.65:
                px[x, y] = THROAT_MID
            else:
                # Front vaulted palate behind front upper teeth catches subtle rose bounce
                px[x, y] = GUM_DARK if y < 52 else THROAT_MID

    # Sculpted muscular shark tongue (basihyal) nestled smoothly inside the lower jaw
    tongue_poly = catmull_rom([
        (216, 100),
        (224, 88),
        (236, 82),
        (247, 81),
        (242, 93),
        (229, 101),
        (218, 103),
    ], steps=8)
    tm = make_mask(tongue_poly)
    tp = tm.load()
    t_top = {}
    for x in range(214, 250):
        for y in range(78, 105):
            if tp[x, y] and gp[x, y]:
                t_top[x] = y
                break
    for y in range(78, 105):
        for x in range(214, 250):
            if tp[x, y] and gp[x, y]:
                dy = y - t_top.get(x, y)
                if dy <= 2 and x < 241:
                    px[x, y] = GUM_DARK
                else:
                    px[x, y] = THROAT_MID

    # =========================================================================
    # 5. FAR-SIDE JAW GUM RIMS & HANGING FAR TEETH (Clean staggered 3D depth!)
    # =========================================================================
    MOUTH_C = (233.0, 71.0)

    # Tight shadowed far upper gum rim along far_upper_arch
    far_u_in = offset_toward(far_upper_arch, lambda t: 2.6 - 0.9 * t, MOUTH_C, 1.0)
    far_u_m = make_mask(far_upper_arch + list(reversed(far_u_in)))
    fup = far_u_m.load()
    for y in range(30, 74):
        for x in range(182, 228):
            if fup[x, y] and gp[x, y]:
                px[x, y] = GUM_MID if y < 38 else GUM_DARK

    # Tight shadowed far lower gum rim along far_lower_arch
    far_l_in = offset_toward(far_lower_arch, lambda t: 2.0 + 0.6 * t, MOUTH_C, 1.0)
    far_l_m = make_mask(far_lower_arch + list(reversed(far_l_in)))
    flp = far_l_m.load()
    for y in range(68, 106):
        for x in range(210, 228):
            if flp[x, y] and gp[x, y]:
                px[x, y] = GUM_DARK

    # Far-side UPPER teeth: 3 bold staggered foreshortened stone blades placed in the
    # open windows between the front near teeth (zero "grey beard" under tooth #1!)
    far_u_cum = curve_lengths(far_upper_arch)
    far_u_len = far_u_cum[-1]
    far_upper_spec = [
        # (arc_frac, length, hw, dir_x, dir_y)
        (0.44, 7.8, 2.3, -0.06, 1.00),  # sits cleanly in the gap between near #2 & #3!
        (0.63, 6.8, 2.1,  0.00, 1.00),  # sits cleanly in the gap between near #3 & #4!
        (0.80, 5.4, 1.7,  0.08, 1.00),  # sits cleanly in the gap between near #4 & #5!
    ]
    for (frac, length, hw, dx, dy) in far_upper_spec:
        bx, by, _, _ = sample_arclen(far_upper_arch, far_u_cum, frac * far_u_len)
        bx += 1.4
        by += 0.6
        draw_tooth(px, bx, by, dx, dy, length, hw,
                   TOOTH_MID, TOOTH_SHADE, TOOTH_DEEP,
                   root_col=THROAT_DEEP, fp_mask=fp, allowed_root_mask=gp)

    # Far-side LOWER teeth: 3 sleek shadowed upward fangs nestled cleanly inside
    # the curved far lower rim, staggered cleanly behind the front near lower teeth!
    far_l_cum = curve_lengths(far_lower_arch)
    far_l_len = far_l_cum[-1]
    far_lower_spec = [
        (0.35, 4.6, 1.5,  0.08, -1.00),
        (0.57, 5.6, 1.7,  0.00, -1.00),
        (0.77, 6.0, 1.8, -0.05, -1.00),
    ]
    for (frac, length, hw, dx, dy) in far_lower_spec:
        bx, by, _, _ = sample_arclen(far_lower_arch, far_l_cum, frac * far_l_len)
        bx += 1.6
        by -= 0.4
        draw_tooth(px, bx, by, dx, dy, length, hw,
                   TOOTH_MID, TOOTH_SHADE, TOOTH_DEEP,
                   root_col=THROAT_DEEP, fp_mask=fp, allowed_root_mask=gp)

    # =========================================================================
    # 6. SCULPTED NEAR-SIDE UPPER & LOWER GUMS + SOLID SKINNED LOWER MANDIBLE
    #    - Upper gum: shaded darker under snout overhang, convex specular GUM_HI
    #      ridge in the middle, rounded GUM_MID/GUM_DARK toward tooth roots.
    #    - Lower jaw: crisp white/warm mandible skin clearly framing the OUTSIDE
    #      of lower_lip_arch, with a tight muted rose lower gum INSIDE the gape!
    # =========================================================================
    u_fold_out = offset_toward(upper_lip_arch, lambda t: 1.9 * (1.0 - 0.3 * t), MOUTH_C, -1.0)
    u_gum_in   = offset_toward(upper_lip_arch, lambda t: 4.8 * (1.0 - 0.48 * t), MOUTH_C,  1.0)
    u_gum_top  = offset_toward(upper_lip_arch, lambda t: 1.5 * (1.0 - 0.30 * t), MOUTH_C,  1.0)
    u_gum_mid  = offset_toward(upper_lip_arch, lambda t: 3.3 * (1.0 - 0.42 * t), MOUTH_C,  1.0)

    u_fold_m = make_mask(u_fold_out + list(reversed(upper_lip_arch)))
    u_gum_m  = make_mask(upper_lip_arch + list(reversed(u_gum_in)))
    u_top_m  = make_mask(upper_lip_arch + list(reversed(u_gum_top)))
    u_mid_m  = make_mask(upper_lip_arch + list(reversed(u_gum_mid)))
    ufp, ugp, utp, ump = u_fold_m.load(), u_gum_m.load(), u_top_m.load(), u_mid_m.load()

    for y in range(28, 82):
        for x in range(182, 262):
            if ufp[x, y] and bp[x, y]:
                px[x, y] = SKIN_DEEP
            if ugp[x, y] and (gp[x, y] or bp[x, y]):
                if utp[x, y]:
                    px[x, y] = GUM_DARK if x > 224 else GUM_MID
                elif ump[x, y] and 190 <= x < 236:
                    # Wet specular highlight strictly along the curved convex belly of the gum
                    px[x, y] = GUM_HI
                else:
                    px[x, y] = GUM_MID if x < 244 else GUM_DARK

    # Crisp 1px skin overhang shadow right along upper_lip_arch
    for i in range(len(upper_lip_arch) - 1):
        draw_line(px, upper_lip_arch[i][0], upper_lip_arch[i][1],
                  upper_lip_arch[i + 1][0], upper_lip_arch[i + 1][1], SKIN_DEEP)

    # Lower jaw: SOLID skinned mandible lip outside lower_lip_arch, tight recessed rose gum INSIDE!
    l_lip_roll = offset_toward(lower_lip_arch, lambda t: 1.8, MOUTH_C, -1.0)
    l_gum_in   = offset_toward(lower_lip_arch, lambda t: 2.8 + 0.8 * t, MOUTH_C, 1.0)

    l_roll_m = make_mask(l_lip_roll + list(reversed(lower_lip_arch)))
    l_gum_m  = make_mask(lower_lip_arch + list(reversed(l_gum_in)))
    lrp, lgp = l_roll_m.load(), l_gum_m.load()

    for y in range(72, 112):
        for x in range(208, 262):
            if lrp[x, y] and bp[x, y]:
                # Subtle sculptural lip-roll highlight/creasing on the white/warm mandible skin!
                if x < 222:
                    px[x, y] = LAMP_WARM
                elif x < 238:
                    px[x, y] = BELLY_LIGHT
                elif x < 248:
                    px[x, y] = BELLY_MID
                else:
                    px[x, y] = BELLY_SHADE
            if lgp[x, y] and gp[x, y]:
                # Tight muted rose lower gum strictly inside the mandible skin!
                px[x, y] = GUM_MID if x < 244 else GUM_DARK

    # Clean subtle crease where mandible skin meets inner lower gum
    for i in range(len(lower_lip_arch) - 1):
        x0, y0 = lower_lip_arch[i]
        x1, y1 = lower_lip_arch[i + 1]
        if x0 < 224:
            col = GUM_DARK
        elif x0 < 246:
            col = BELLY_SHADE
        else:
            col = SKIN_DARK
        draw_line(px, x0, y0, x1, y1, col)

    # Dark fleshy pocket deep inside the near jaw corner (commissure)
    for dy in range(-2, 3):
        for dx in range(-4, 1):
            if gp[254 + dx, 75 + dy]:
                px[254 + dx, 75 + dy] = THROAT_DEEP if dx > -2 else THROAT_MID

    # =========================================================================
    # 7. ICONIC MEGALODON STONE TEETH ("SI GIGI BATU") — Arc-Length Spaced!
    #    Broad interlocking triangular ivory/stone blades with uniform ~2px dark
    #    gaps between bases so EVERY tooth reads razor-sharp at 320x180!
    # =========================================================================
    u_cum = curve_lengths(upper_lip_arch)
    u_len = u_cum[-1]
    upper_teeth_spec = [
        # (s_px, length, half_w, dir_x,  dir_y, chipped, recurve)
        ( 7.2,   11.6,   3.7,   -0.22,   0.97,  False,   0.3),
        (16.6,   11.2,   3.5,   -0.28,   0.96,  True,    0.4),  # ancient chipped stone fang!
        (25.6,   10.2,   3.3,   -0.35,   0.94,  False,   0.4),
        (34.2,    9.2,   3.0,   -0.42,   0.91,  False,   0.4),
        (42.4,    8.0,   2.7,   -0.48,   0.88,  False,   0.3),
        (50.0,    6.8,   2.4,   -0.54,   0.84,  False,   0.2),
        (57.0,    5.6,   2.0,   -0.59,   0.81,  False,   0.1),
        (63.2,    4.5,   1.6,   -0.63,   0.78,  False,   0.0),
    ]
    for idx, (s_px, length, hw, dx, dy, chipped, recurve) in enumerate(upper_teeth_spec):
        bx, by, tx, ty = sample_arclen(upper_lip_arch, u_cum, s_px)
        nx, ny = -ty, tx
        if (MOUTH_C[0] - bx) * nx + (MOUTH_C[1] - by) * ny < 0:
            nx, ny = -nx, -ny
        t_frac = s_px / u_len
        inset = 3.0 * (1.0 - 0.52 * t_frac)
        bx += nx * inset
        by += ny * inset
        hi = LAMP_HI if idx == 0 else TOOTH_HI
        draw_tooth(px, bx, by, dx, dy, length, hw,
                   hi, TOOTH_MID, TOOTH_SHADE,
                   root_col=GUM_DARK, chipped=chipped, curve_amt=recurve,
                   fp_mask=fp, allowed_root_mask=gp)

    # Near LOWER row: 7 sharp holding fangs anchored cleanly INSIDE the lower gum
    # (root_col clamped strictly to gp so the white outer mandible rim stays spotless!)
    l_cum = curve_lengths(lower_lip_arch)
    l_len = l_cum[-1]
    lower_teeth_spec = [
        # (s_px from jaw corner -> front, length, half_w, dir_x, dir_y, recurve)
        ( 8.5,    4.0,   1.4,   -0.48,  -0.88,  0.0),
        (15.2,    5.2,   1.7,   -0.43,  -0.90,  0.1),
        (22.2,    6.4,   1.9,   -0.38,  -0.92,  0.2),
        (29.4,    7.4,   2.1,   -0.33,  -0.94,  0.2),
        (36.8,    8.2,   2.3,   -0.27,  -0.96,  0.2),
        (44.2,    8.4,   2.4,   -0.20,  -0.98,  0.1),
        (51.0,    7.4,   2.1,   -0.12,  -0.99,  0.0),
    ]
    for idx, (s_px, length, hw, dx, dy, recurve) in enumerate(lower_teeth_spec):
        bx, by, tx, ty = sample_arclen(lower_lip_arch, l_cum, s_px)
        nx, ny = -ty, tx
        if (MOUTH_C[0] - bx) * nx + (MOUTH_C[1] - by) * ny < 0:
            nx, ny = -nx, -ny
        bx += nx * 1.9
        by += ny * 1.9
        hi = LAMP_HI if idx >= 4 else TOOTH_HI
        mid = LAMP_WARM if idx >= 5 else TOOTH_MID
        draw_tooth(px, bx, by, dx, dy, length, hw,
                   hi, mid, TOOTH_SHADE,
                   root_col=GUM_DARK, curve_amt=recurve,
                   fp_mask=fp, allowed_root_mask=gp)

    # =========================================================================
    # 8. FIERCE, DEEP-SET PREDATOR EYE + HEAVY ANGLED BROW + SUBTLE MEMBRANE
    # =========================================================================
    ecx, ecy = 223, 30
    for dx in range(-8, 10):
        slope = int(round(-dx * 0.24 - 1.2 * math.cos(dx / 9.0 * math.pi * 0.5)))
        put(px, ecx + dx, ecy - 4 + slope, SKIN_HI if -3 <= dx <= 4 else SKIN_LIGHT)
        put(px, ecx + dx, ecy - 3 + slope, SKIN_LIGHT if dx < 4 else SKIN_MID)
        put(px, ecx + dx, ecy - 2 + slope, SKIN_DARK)
        put(px, ecx + dx, ecy - 1 + slope, SKIN_DEEP)

    for dy in range(-2, 4):
        for dx in range(-4, 5):
            u = (dx * 0.94 + dy * 0.34) / 4.2
            v = (-dx * 0.34 + dy * 0.94) / 2.7
            d2 = u * u + v * v
            if d2 <= 1.32:
                brow_clip = -1.6 - dx * 0.22
                if dy < brow_clip:
                    continue
                if d2 > 0.90:
                    put(px, ecx + dx, ecy + dy, INK)
                else:
                    mem_edge = 0.32 * dx + 1.45
                    if dy >= mem_edge:
                        put(px, ecx + dx, ecy + dy, MEM_MID if dy < mem_edge + 0.9 else MEM_LIGHT)
                    else:
                        put(px, ecx + dx, ecy + dy, EYE_RIM if d2 > 0.65 else PUPIL)
    put(px, ecx - 2, ecy, LAMP_HI)
    for dx in range(-4, 5):
        put(px, ecx + dx, ecy + 4 - int(round(dx * 0.15)), SKIN_DARK)

    # =========================================================================
    # 9. NOSTRIL, 5 DEEP CURVED GILL SLITS & ANCIENT HEALED SCARS
    # =========================================================================
    draw_line(px, 181, 20, 187, 22, INK)
    draw_line(px, 182, 19, 187, 21, SKIN_DEEP)
    draw_line(px, 182, 22, 186, 23, SKIN_LIGHT)

    for g in range(5):
        gx0 = 272 + g * 8
        gy0 = 81 + g * 5
        glen = 24 - abs(g - 2) * 2
        for k in range(glen):
            t = k / max(1, glen - 1)
            curve = -math.sin(t * math.pi) * 3.8
            x = gx0 + curve - t * 4.5
            y = gy0 + k * 0.95
            xi, yi = int(round(x)), int(round(y))
            if 0 <= xi < W and 0 <= yi < H and bp[xi, yi]:
                put(px, xi - 1, yi, SKIN_LIGHT if g < 3 else SKIN_MID)
                put(px, xi, yi, INK if 0.14 < t < 0.86 else SKIN_DEEP)
                if 0.1 < t < 0.9:
                    put(px, xi + 1, yi, SKIN_DEEP)

    scars = [
        [(246, 36), (258, 42), (271, 47), (282, 50)],
        [(252, 43), (262, 48), (272, 52)],
        [(234, 118), (243, 123), (253, 127)],
    ]
    for sc in scars:
        pts = catmull_rom(sc, steps=24)
        for sx, sy in pts:
            xi, yi = int(round(sx)), int(round(sy))
            if 0 <= xi < W and 0 <= yi < H and bp[xi, yi]:
                put(px, xi, yi, SKIN_LIGHT if yi < 60 else BELLY_LIGHT)
                put(px, xi, yi + 1, SKIN_DARK if yi < 60 else BELLY_SHADE)

    # =========================================================================
    # 10. CRISP 1PX INK OUTLINE AROUND OUTER SILHOUETTE (including hanging fangs!)
    # =========================================================================
    for y in range(0, 148):
        for x in range(0, W):
            if not fp[x, y]:
                if any(0 <= x + dx < W and 0 <= y + dy < H and fp[x + dx, y + dy]
                       for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    px[x, y] = INK

    # Clean interior pectoral shoulder crease
    for i in range(len(pec_poly) - 1):
        x0, y0 = pec_poly[i]
        x1, y1 = pec_poly[i + 1]
        if y0 < 145 and x0 < 318:
            draw_line(px, x0, y0, x1, y1, SKIN_DEEP)

    # =========================================================================
    # 11. FATHER'S BRASS HOOK & TAUT FISHING LINE
    #     Line stretches taut from Satria's rod tip (205, 102) up to jaw corner (255, 76).
    # =========================================================================
    for i in range(56):
        t = i / 55.0
        lx = 205 + (255 - 205) * t
        ly = 102 + (76 - 102) * t + math.sin(t * math.pi) * 2.0
        put(px, lx, ly, LINE_COL)
    hx, hy = 255, 76
    put(px, hx - 1, hy, BRASS_HI)
    put(px, hx, hy, BRASS_HI)
    put(px, hx + 1, hy, BRASS_MID)
    put(px, hx + 1, hy + 1, BRASS_MID)
    put(px, hx, hy + 2, BRASS_DARK)
    put(px, hx - 1, hy + 1, BRASS_MID)
    put(px, hx + 2, hy + 1, INK)
    put(px, hx, hy + 3, INK)

    # =========================================================================
    # 12. SCULPTED PIXEL-ART CRASHING WAVE COLLAR (low heap beside jetty)
    # =========================================================================
    wave_top = catmull_rom([
        (204, 150),
        (210, 143),
        (218, 137),
        (228, 136),
        (240, 137),
        (256, 133),
        (274, 141),
        (292, 135),
        (310, 142),
        (320, 138),
    ], steps=8)
    wave_bot = catmull_rom([
        (320, 156),
        (294, 158),
        (264, 156),
        (238, 158),
        (214, 154),
        (200, 151),
    ], steps=8)
    wm = make_mask(wave_top + wave_bot)
    wmp = wm.load()

    w_top_y = {}
    for x in range(198, W):
        for y in range(114, 162):
            if wmp[x, y]:
                w_top_y[x] = y
                break

    for y in range(114, 162):
        for x in range(198, W):
            if not wmp[x, y]:
                continue
            ty = w_top_y.get(x, y)
            d = y - ty
            near_lamp = (x < 226 and d < 4)
            billow = int(2.2 * math.sin(x * 0.22))
            if d < 2:
                px[x, y] = LAMP_HI if near_lamp else FOAM_HI
            elif d < 5 + max(0, billow):
                px[x, y] = LAMP_WARM if (near_lamp and d == 2) else FOAM_MID
            elif d < 10 + billow:
                px[x, y] = FOAM_SHADE
            else:
                if (y % 2 == 0) and ((x + y * 5) % 9 < 4):
                    px[x, y] = FOAM_SHADE
                elif (y % 3 == 0) and ((x + y * 3) % 11 < 3):
                    px[x, y] = FOAM_MID
                else:
                    px[x, y] = SEA_MID

    foam_pockets = [
        (217, 139, 4), (229, 138, 5), (255, 138, 6), (275, 146, 5), (293, 141, 6), (311, 147, 5)
    ]
    for (fx, fy, fw) in foam_pockets:
        for dx in range(-fw // 2, fw // 2 + 1):
            put(px, fx + dx, fy, FOAM_HI if abs(dx) < fw // 3 else FOAM_MID)
            if abs(dx) < fw // 2:
                put(px, fx + dx, fy + 1, FOAM_MID)

    # Deliberate arcing spray droplets
    spray_arcs = [
        (214, 122, -1.6, -2.5, 7, True),
        (219, 120, -0.8, -2.8, 6, True),
        (209, 134, -1.9, -1.5, 5, True),
        (170,  20, -0.6,  2.5, 6, False),
        (180,  27, -0.3,  2.7, 5, False),
        (212, 108, -0.3,  2.4, 5, True),
        (288, 134,  1.2, -2.4, 5, False),
    ]
    for (sx, sy, vx, vy, count, warm) in spray_arcs:
        for i in range(count):
            t = i * 0.9
            dx = sx + vx * t
            dy = sy + vy * t + 0.24 * t * t
            col = (LAMP_HI if i < 3 else LAMP_WARM) if warm else (FOAM_HI if i < 3 else FOAM_MID)
            put(px, dx, dy, col)
            if i < 2:
                put(px, dx + 1, dy, FOAM_MID if not warm else LAMP_WARM)

    # Subtle vertical water runnels streaming down wet cheeks & chest
    for (rx, ry, rlen) in [(242, 46, 5), (262, 62, 6), (274, 114, 7), (250, 114, 7)]:
        for k in range(rlen):
            if 0 <= ry + k < H and bp[rx, ry + k]:
                put(px, rx, ry + k, SKIN_HI if k < 2 else SKIN_LIGHT)

    # Crisp horizontal foreground foam dashes (safely above HUD bar y=164)
    for rx, ry, w_ring in [(208, 156, 14), (242, 160, 20), (286, 161, 18), (272, 167, 16), (304, 171, 14)]:
        if ry >= 164 and rx - w_ring // 2 < 258:
            continue
        for dx in range(-w_ring // 2, w_ring // 2 + 1):
            if abs(dx) > w_ring // 2 - 2 or dx % 3 != 0:
                put(px, rx + dx, ry, FOAM_MID if abs(dx) < w_ring // 3 else FOAM_SHADE)

    return art


def main():
    base_path = os.path.join(DIR, "cloudy-night.png")
    base = Image.open(base_path).convert("RGBA")
    art = render_rise()
    up = art.resize((W * 6, H * 6), Image.NEAREST)
    base.alpha_composite(up)

    out_path = os.path.join(DIR, "neon-rise-2.png")
    base.save(out_path)
    print("Saved:", out_path)

    # Save zoomed mouth crop (art box x=164..276, y=10..124 -> 112x114 art px, upscaled 6x = 672x684)
    crop_box = (164 * 6, 10 * 6, 276 * 6, 124 * 6)
    mouth_crop = base.crop(crop_box)
    mouth_path = os.path.join(DIR, "neon-mouth-2.png")
    mouth_crop.save(mouth_path)
    print("Saved:", mouth_path)


if __name__ == "__main__":
    main()
