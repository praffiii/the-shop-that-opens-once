"""
Si Mata Malam risen, by Gemini Neon (approved for the project-3 mock): five arms up out of the black sea round the
jetty, one coiled round a post, one arched high over the lantern toward Satria, and the eye open in the sea before the
jetty with Father's brass hook caught at an arm's root. Native 320x180, crisp flat colour bands, 1px #2a1b22 ink outline
on air silhouettes, painted over a capture of the new-moon night (bg/newmoon-night-clean.png). paint() returns the
painted frame and where the hook sits; bake.py keeps only what it painted. The game draws the line to the hook itself,
so none is painted here.
"""
import math
import os
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

W, H = 320, 180
HERE = os.path.dirname(os.path.abspath(__file__))
BG_PATH = os.path.join(HERE, "bg", "newmoon-night-clean.png")

# =============================================================================
# PALETTE — Pastel Bellwood starry-night harmonious (NEVER muddy black)
# =============================================================================
INK          = (42, 27, 34)       # #2a1b22 game ink rule
PUPIL        = (24, 14, 26)       # #180e1a deep abyssal plum-violet pupil
PUPIL_MID    = (40, 26, 54)       # #281a36 curved corneal depth
PUPIL_GLOSS  = (78, 70, 118)      # #4e4676 curved night-sky cornea sheen

# Foreground squid skin: rich red-violet, wine-maroon, pastel rose (6 crisp bands)
SKIN_DEEP    = (58, 24, 52)       # #3a1834 deep maroon-plum core shadow & folds
SKIN_DARK    = (88, 36, 68)       # #582444 rich wine-violet shadow
SKIN_MID     = (128, 52, 88)      # #803458 deep squid crimson-plum
SKIN_ROSE    = (168, 76, 108)     # #a84c6c pastel squid rose-mauve
SKIN_LIGHT   = (208, 114, 138)    # #d0728a soft coral-rose lit flank
SKIN_HI      = (238, 162, 176)    # #eea2b0 pale pastel blush highlight
SKIN_RAMP    = [SKIN_DEEP, SKIN_DARK, SKIN_MID, SKIN_ROSE, SKIN_LIGHT, SKIN_HI]

# Atmospheric distant arms (shifted cooler/indigo for aerial depth)
FAR_DEEP     = (48, 28, 66)       # #301c42
FAR_DARK     = (70, 42, 86)       # #462a56
FAR_MID      = (100, 58, 106)     # #643a6a
FAR_LIGHT    = (138, 86, 130)     # #8a5682
FAR_HI       = (176, 126, 162)    # #b07ea2
FAR_RAMP     = [FAR_DEEP, FAR_DARK, FAR_MID, FAR_LIGHT, FAR_HI]
FAR_SUCK_CUP = (188, 156, 178)
FAR_SUCK_SH  = (76, 44, 80)
FAR_SUCK_HOL = (44, 22, 50)

# Wet iridescent night-sky sheen & restrained warm lantern rim-bounce from (204, 100)
IRID_MID     = (146, 140, 204)    # #928ccc cool lavender-lilac wet skylight sheen
IRID_HI      = (206, 204, 242)    # #ceccf2 pearly wet specular ridge
LAMP_SKIN    = (234, 166, 146)    # #eaa692 warm peach-rose lantern bounce on skin
LAMP_WARM    = (244, 206, 144)    # #f4ce90 warm golden rim highlight
LAMP_HI      = (255, 242, 194)    # #fff2c2 crisp 1-2px wet lantern catchlight

# Ventral sucker groove & 3D cupped toothed suckers
VENT_DARK    = (108, 56, 80)      # #6c3850
VENT_MID     = (156, 92, 114)     # #9c5c72
VENT_LIGHT   = (204, 142, 154)    # #cc8e9a
SUCK_SHADOW  = (84, 38, 62)       # #54263e fleshy stalk underside
SUCK_CUP     = (224, 182, 180)    # #e0b6b4 pale rose-cream cup wall
SUCK_HI      = (248, 226, 218)    # #f8e2da bright rim & chitinous tooth glint
SUCK_WARM    = (255, 236, 192)    # #ffecc0 lantern-lit sucker rim & teeth
SUCK_CAVITY  = (68, 30, 54)       # #441e36 recessed cup interior (deep wine)
SUCK_CORE    = (44, 18, 36)       # #2c1224 deepest center pixel of big foreground cups

# Enormous eye: deeply shaded sclera corners + colossal luminous metallic gold iris
SCLERA_HI    = (224, 214, 220)    # #e0d6dc subtle wet ivory-lavender
SCLERA_MID   = (172, 160, 188)    # #aca0bc shaded wet orbital corner
SCLERA_SHADE = (112, 96, 136)     # #706088 deep shadow tucked under heavy lid
IRIS_DEEP    = (100, 52, 26)      # #64341a deep bronze outer limbus
IRIS_DARK    = (150, 84, 34)      # #965422 warm copper-amber
IRIS_MID     = (208, 136, 46)     # #d0882e rich honey-gold
IRIS_LIGHT   = (246, 198, 82)     # #f6c652 luminous bright gold
IRIS_HI      = (255, 242, 166)    # #fff2a6 molten pale gold inner ring

# Ink-stained sea, colossal submerged body & crisp surf foam
INK_DEEP     = (27, 21, 52)       # #1b1534 deep indigo-violet ink cloud
INK_MID      = (36, 30, 72)       # #241e48
INK_EDGE     = (47, 42, 94)       # #2f2a5e
SUB_DEEP     = (44, 22, 54)       # #2c1636 submerged mantle/arm deep plum
SUB_MID      = (64, 34, 72)       # #402248 shallower submerged squid body
SUB_HI       = (84, 46, 90)       # #542e5a near-surface submerged ridge
SEA_RIPPLE   = (58, 66, 124)      # #3a427c calm surface ripple passing over submerged body
SEA_SHEEN    = (86, 98, 162)      # #5662a2

FOAM_HI      = (236, 242, 255)    # #ecf2ff
FOAM_MID     = (172, 188, 230)    # #acbce6
FOAM_SHADE   = (106, 122, 180)    # #6a7ab4
DRIP_HI      = (204, 216, 246)    # #ccd8f6
DRIP_MID     = (134, 148, 202)    # #8694ca

# Father's brass hook & fishing line
BRASS_HI     = (255, 242, 184)    # #fff2b8
BRASS_MID    = (245, 204, 102)    # #f5cc66
BRASS_DARK   = (166, 112, 46)     # #a6702e
LINE_COL     = (246, 236, 208)    # #f6ecd0


# =============================================================================
# GEOMETRY & PIXEL HELPERS
# =============================================================================
def catmull_rom(pts, steps=16):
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
    return x, y, tx / L, ty / L, s / max(1e-6, cum[-1])


def make_poly_mask(pts):
    im = Image.new("L", (W, H), 0)
    ImageDraw.Draw(im).polygon([(int(round(x)), int(round(y))) for x, y in pts], fill=1)
    return np.array(im, dtype=bool)


def curve_normal_toward(curve, idx, toward_pt):
    a = curve[max(0, idx - 2)]
    b = curve[min(len(curve) - 1, idx + 2)]
    tx, ty = b[0] - a[0], b[1] - a[1]
    L = math.hypot(tx, ty) or 1.0
    nx, ny = -ty / L, tx / L
    if (toward_pt[0] - curve[idx][0]) * nx + (toward_pt[1] - curve[idx][1]) * ny < 0:
        nx, ny = -nx, -ny
    return nx, ny


def offset_curve_toward(curve, dist_fn, toward_pt, sign=1.0):
    n = max(1, len(curve) - 1)
    out = []
    for i, (x, y) in enumerate(curve):
        nx, ny = curve_normal_toward(curve, i, toward_pt)
        d = dist_fn(i / n) * sign
        out.append((x + nx * d, y + ny * d))
    return out


def put(canvas, x, y, col, protect=None):
    xi, yi = int(round(x)), int(round(y))
    if 0 <= xi < W and 0 <= yi < H:
        if protect is None or not protect[yi, xi]:
            canvas[yi, xi] = col


def draw_curve(canvas, pts, col, clip_mask=None, protect=None):
    for i in range(len(pts) - 1):
        x0, y0 = int(round(pts[i][0])), int(round(pts[i][1]))
        x1, y1 = int(round(pts[i + 1][0])), int(round(pts[i + 1][1]))
        dx = abs(x1 - x0)
        dy = -abs(y1 - y0)
        sx = 1 if x0 < x1 else -1
        sy = 1 if y0 < y1 else -1
        err = dx + dy
        while True:
            if 0 <= x0 < W and 0 <= y0 < H:
                if (clip_mask is None or clip_mask[y0, x0]) and (protect is None or not protect[y0, x0]):
                    canvas[y0, x0] = col
            if x0 == x1 and y0 == y1:
                break
            e2 = 2 * err
            if e2 >= dy:
                err += dy
                x0 += sx
            if e2 <= dx:
                err += dx
                y0 += sy


def draw_ribbon_fold(canvas, pts, toward_pt, w_top, w_mid, w_bot,
                     col_top, col_mid, col_bot, clip_mask=None, protect=None, taper_ends=True):
    """Smooth sculpted pixel-art skin fold using filled polygon ribbons (zero dotted lines)."""
    curve = catmull_rom(pts, steps=16)

    def taper(t):
        return (math.sin(t * math.pi) ** 0.65) if taper_ends else 1.0

    for w, sign, col in [
        (w_top, -1.0, col_top),
        (w_mid + w_bot, 1.0, col_bot),
        (w_mid, 1.0, col_mid),
    ]:
        if w <= 0 or col is None:
            continue
        off = offset_curve_toward(curve, lambda t, ww=w: ww * taper(t), toward_pt, sign)
        m = make_poly_mask(off + list(reversed(curve)) if sign < 0 else curve + list(reversed(off)))
        if clip_mask is not None:
            m &= clip_mask
        if protect is not None:
            m &= ~protect
        canvas[m] = col


# =============================================================================
# FOREGROUND PROTECTION MASK — Keep Jetty, Boat, Arlo, Satria, Crate, Lantern 100% crisp
# =============================================================================
def build_foreground_masks(bg):
    fg_no_piling = np.zeros((H, W), dtype=bool)
    fg_pilings = np.zeros((H, W), dtype=bool)

    def is_sea_like(r, g, b):
        return (b > r + 18 and b > g + 14) or (abs(r - g) < 16 and b > r + 12 and r < 145)

    for y in range(H):
        for x in range(W):
            r, g, b = int(bg[y, x, 0]), int(bg[y, x, 1]), int(bg[y, x, 2])

            # Solid jetty deck (x=0..197, y=120..124)
            if x <= 197 and 120 <= y <= 124:
                fg_no_piling[y, x] = True
                continue
            # Wooden lantern end post (x=191..197, y=88..124)
            if 191 <= x <= 197 and 88 <= y <= 124:
                fg_no_piling[y, x] = True
                continue
            # Lantern & bracket (x=197..207, y=91..106)
            if 197 <= x <= 207 and 91 <= y <= 106:
                if not is_sea_like(r, g, b) or (r > 155 and g > 145):
                    fg_no_piling[y, x] = True
                    continue

            # Jetty pilings below deck (y=124..134)
            if 124 <= y <= 134:
                for (px0, px1) in [(16, 20), (38, 41), (47, 49), (60, 63),
                                   (80, 86), (104, 108), (126, 130),
                                   (148, 152), (170, 174), (192, 196)]:
                    if px0 <= x <= px1:
                        fg_pilings[y, x] = True
                        break
                if fg_pilings[y, x]:
                    continue

            # Moored boat + mast + sail + ropes + left jetty posts
            if x <= 92 and 95 <= y <= 157:
                if 6 <= x <= 89 and 138 <= y <= 155:
                    fg_no_piling[y, x] = True
                    continue
                if not is_sea_like(r, g, b):
                    if not (125 <= y <= 137 and abs(r - g) < 16 and b > r and r < 115):
                        fg_no_piling[y, x] = True
                        continue

            # Arlo + rod + Arlo's line + crate + Satria + Satria's rod
            if 98 <= x <= 192 and 85 <= y <= 121:
                if not is_sea_like(r, g, b):
                    fg_no_piling[y, x] = True
                    continue
                if 116 <= x <= 125 and 100 <= y <= 108 and r > 220 and g > 220 and b > 210:
                    fg_no_piling[y, x] = True
                    continue
                if 133 <= x <= 136 and 96 <= y <= 121 and r > 195 and g > 195:
                    fg_no_piling[y, x] = True
                    continue
                if 137 <= x <= 154 and 107 <= y <= 113 and r > 170 and g > 170:
                    fg_no_piling[y, x] = True
                    continue
                if 173 <= x <= 186 and 99 <= y <= 108 and r > 210 and g > 210 and b > 190:
                    fg_no_piling[y, x] = True
                    continue

    return fg_no_piling, fg_pilings, (fg_no_piling | fg_pilings)


# =============================================================================
# 3D TWISTING TAPERED CEPHALOPOD ARM + REAL STAGGERED CUPPED TOOTHED SUCKERS
#   Note on twist_fn(t) coordinate frame:
#     Normal N = (-ty, tx). When moving UPWARD (tx=0, ty=-1), +N points RIGHT (+x),
#     and -N points LEFT (-x). So:
#       twist < 0  => ventral sucker face is on LEFT / INNER side of a left-curving arch!
#       twist == 0 => ventral sucker face faces directly toward viewer
#       twist > 0  => ventral sucker face is on RIGHT / INNER side of a right-curving arch!
# =============================================================================
def draw_squid_arm(
    canvas,
    pts,
    r_fn,
    twist_fn,
    waterline_y_fn=None,
    far=False,
    lamp_strength=1.0,
    sucker_density=0.72,
    protect=None,
    seed=1,
    ink_outline=True,
    no_ink_mask=None,
    suckers_from=0.04,
    suckers_to=0.95,
):
    curve = catmull_rom(pts, steps=18)
    cum = curve_lengths(curve)
    total_len = cum[-1]
    n_pts = len(curve)

    cx_arr = np.array([p[0] for p in curve], dtype=np.float32)
    cy_arr = np.array([p[1] for p in curve], dtype=np.float32)
    t_arr = np.array([c / max(1e-6, total_len) for c in cum], dtype=np.float32)
    r_arr = np.array([r_fn(float(t)) for t in t_arr], dtype=np.float32)

    tx_arr = np.gradient(cx_arr)
    ty_arr = np.gradient(cy_arr)
    tl = np.hypot(tx_arr, ty_arr) + 1e-6
    tx_arr /= tl
    ty_arr /= tl
    nx_arr = -ty_arr
    ny_arr = tx_arr

    pad = float(np.max(r_arr)) + 8
    x0 = max(0, int(math.floor(np.min(cx_arr) - pad)))
    x1 = min(W, int(math.ceil(np.max(cx_arr) + pad)))
    y0 = max(0, int(math.floor(np.min(cy_arr) - pad)))
    y1 = min(H, int(math.ceil(np.max(cy_arr) + pad)))

    arm_mask = np.zeros((H, W), dtype=bool)
    full_mask = np.zeros((H, W), dtype=bool)
    ramp = FAR_RAMP if far else SKIN_RAMP
    n_ramp = len(ramp)

    LX, LY, LZ = 204.0, 100.0, 18.0
    SX, SY, SZ = -0.45, -0.82, 0.36
    sl = math.sqrt(SX * SX + SY * SY + SZ * SZ)
    SX, SY, SZ = SX / sl, SY / sl, SZ / sl

    yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32)
    best_d2 = np.full(xx.shape, 1e9, dtype=np.float32)
    best_idx = np.zeros(xx.shape, dtype=np.int32)

    for i in range(n_pts):
        dx = xx - cx_arr[i]
        dy = yy - cy_arr[i]
        norm_d2 = (dx * dx + dy * dy) / (r_arr[i] * r_arr[i] + 1e-4)
        better = norm_d2 < best_d2
        best_d2[better] = norm_d2[better]
        best_idx[better] = i

    inside = best_d2 <= 1.0
    iy_list, ix_list = np.nonzero(inside)

    for iy, ix in zip(iy_list, ix_list):
        px_x = x0 + int(ix)
        px_y = y0 + int(iy)
        if protect is not None and protect[px_y, px_x]:
            continue
        if waterline_y_fn is not None and px_y >= waterline_y_fn(px_x):
            continue

        idx = int(best_idx[iy, ix])
        t = float(t_arr[idx])
        r = max(0.8, float(r_arr[idx]))
        dx = px_x - float(cx_arr[idx])
        dy = px_y - float(cy_arr[idx])
        nx = float(nx_arr[idx])
        ny = float(ny_arr[idx])

        u = max(-0.995, min(0.995, (dx * nx + dy * ny) / r))
        theta = math.asin(u)
        nz = math.sqrt(max(0.0, 1.0 - u * u))
        snx = nx * u
        sny = ny * u
        snz = nz

        tw = twist_fn(t)
        phi = (theta - tw + math.pi) % (2.0 * math.pi) - math.pi
        vent_cos = math.cos(phi)

        # Dual lighting: cool starry skylight + crisp edge-focused warm lantern rim!
        sky_ndotl = snx * SX + sny * SY + snz * SZ
        ldx, ldy, ldz = LX - px_x, LY - px_y, LZ - (nz * r)
        ldist = math.sqrt(ldx * ldx + ldy * ldy + ldz * ldz) + 1e-4
        lamp_ndotl = max(0.0, (snx * ldx + sny * ldy + snz * ldz) / ldist)
        lamp_atten = lamp_strength * max(0.0, 1.0 - ldist / 108.0) ** 1.55
        lamp_val = lamp_ndotl * lamp_atten
        rim_factor = max(0.0, 1.0 - nz) * lamp_val

        val = 0.42 + 0.36 * sky_ndotl + 0.34 * lamp_val + 0.05 * math.sin(t * math.pi)

        if vent_cos > 0.56 and not far:
            # Slightly recessed pale-rose ventral sucker-bed groove
            if rim_factor > 0.24:
                col = LAMP_SKIN
            elif val > 0.58:
                col = VENT_LIGHT
            elif val > 0.34:
                col = VENT_MID
            else:
                col = VENT_DARK
        else:
            # Raised fleshy lateral flange framing the sucker groove
            if 0.40 < vent_cos <= 0.56:
                val += 0.13

            # Organic curved chromatophore mottle clusters along dorsal mantle muscle
            mottle = math.sin(t * 24.0 + seed * 2.3 + math.sin(phi * 2.2) * 1.2) * math.cos(phi * 3.4 + t * 8.0)
            if mottle > 0.68 and r > 3.2 and not far:
                val -= 0.16
            elif mottle < -0.76 and r > 3.8 and not far:
                val += 0.10

            band = int(max(0, min(n_ramp - 1, math.floor(val * n_ramp))))
            col = ramp[band]

            # Restrained warm lantern rim-light ONLY on wet flank facing lantern!
            if not far:
                if rim_factor > 0.34 and lamp_val > 0.42:
                    col = LAMP_HI
                elif rim_factor > 0.22 and lamp_val > 0.30:
                    col = LAMP_WARM
                elif lamp_val > 0.44 and band >= n_ramp - 2:
                    col = LAMP_SKIN
                # Cool wet pearly lilac iridescence on upper-outer convex muscle ridge
                elif sky_ndotl > 0.78 and lamp_val < 0.22 and r > 3.6:
                    col = IRID_HI if sky_ndotl > 0.90 else IRID_MID

        canvas[px_y, px_x] = col
        arm_mask[px_y, px_x] = True
        full_mask[px_y, px_x] = True

    # Second pass: REAL STAGGERED TWIN-ROW CUPPED TOOTHED SUCKERS!
    s_cur = total_len * suckers_from
    s_end = total_len * suckers_to
    step_idx = 0
    while s_cur < s_end:
        sx, sy, stx, sty, t = sample_arclen(curve, cum, s_cur)
        r = r_fn(t)
        if r < 1.3:
            break
        row_sign = -1.0 if (step_idx % 2 == 0) else 1.0
        tw = twist_fn(t)
        alpha = (tw + row_sign * 0.34 + math.pi) % (2.0 * math.pi) - math.pi

        cos_a = math.cos(alpha)
        sin_a = math.sin(alpha)
        if cos_a > -0.45:
            snx, sny = -sty, stx
            cup_r = max(1.15, min(3.4, r * 0.34))
            protrude = max(0.0, (abs(sin_a) - 0.32) * cup_r * 0.88)
            lat = sin_a * (r * 0.84 + protrude)
            cx_s = sx + snx * lat
            cy_s = sy + sny * lat

            if waterline_y_fn is None or cy_s < waterline_y_fn(cx_s) - 0.5:
                ldist = math.hypot(LX - cx_s, LY - cy_s)
                is_warm = (not far) and (lamp_strength > 0.4) and (ldist < 78.0)

                stalk_x = cx_s - snx * (sin_a * cup_r * 0.52)
                stalk_y = cy_s - sny * (sin_a * cup_r * 0.52)

                rx_tang = cup_r
                ry_norm = max(0.85, cup_r * (0.42 + 0.58 * max(0.0, cos_a)))

                bx0 = max(0, int(math.floor(min(cx_s, stalk_x) - cup_r - 2)))
                bx1 = min(W, int(math.ceil(max(cx_s, stalk_x) + cup_r + 2)))
                by0 = max(0, int(math.floor(min(cy_s, stalk_y) - cup_r - 2)))
                by1 = min(H, int(math.ceil(max(cy_s, stalk_y) + cup_r + 2)))

                cup_hi = (FAR_SUCK_CUP if far else (SUCK_WARM if is_warm else SUCK_HI))
                cup_mid = (FAR_SUCK_CUP if far else SUCK_CUP)
                cup_sh = (FAR_SUCK_SH if far else SUCK_SHADOW)
                cup_cav = (FAR_SUCK_HOL if far else SUCK_CAVITY)

                # 1. Stalk/cup base shaded darker underneath
                for py in range(by0, by1):
                    for px_i in range(bx0, bx1):
                        if protect is not None and protect[py, px_i]:
                            continue
                        if waterline_y_fn is not None and py >= waterline_y_fn(px_i):
                            continue
                        dx = px_i - stalk_x
                        dy = py - stalk_y
                        if dx * dx + dy * dy <= (cup_r * 0.85) ** 2:
                            canvas[py, px_i] = cup_sh
                            full_mask[py, px_i] = True

                # 2. Foreshortened pale cup rim + recessed wine-plum cavity
                for py in range(by0, by1):
                    for px_i in range(bx0, bx1):
                        if protect is not None and protect[py, px_i]:
                            continue
                        if waterline_y_fn is not None and py >= waterline_y_fn(px_i):
                            continue
                        dx = px_i - cx_s
                        dy = py - cy_s
                        du = (dx * stx + dy * sty) / max(0.65, rx_tang)
                        dv = (dx * snx + dy * sny) / max(0.65, ry_norm)
                        d2 = du * du + dv * dv
                        if d2 <= 1.0:
                            if d2 < 0.28 and cup_r >= 1.65:
                                canvas[py, px_i] = SUCK_CORE if (not far and d2 < 0.08 and cup_r >= 2.5) else cup_cav
                            else:
                                lit_score = (-dx * 0.25 - dy * 0.85) if not is_warm else (
                                    (LX - cx_s) * dx + (LY - cy_s) * dy) / (ldist + 1.0)
                                canvas[py, px_i] = cup_hi if (lit_score > 0.28 or dy < -0.3) else cup_mid
                            full_mask[py, px_i] = True

                # 3. Crisp 1px chitinous toothed-rim serrations on largest foreground cups!
                if not far and cup_r >= 2.10 and cos_a > -0.10:
                    for ang in (-0.85, 0.35, 1.55):
                        tx_p = cx_s + (stx * math.cos(ang) * rx_tang * 0.62 + snx * math.sin(ang) * ry_norm * 0.62)
                        ty_p = cy_s + (sty * math.cos(ang) * rx_tang * 0.62 + sny * math.sin(ang) * ry_norm * 0.62)
                        if waterline_y_fn is None or ty_p < waterline_y_fn(tx_p):
                            put(canvas, tx_p, ty_p, SUCK_WARM if is_warm else SUCK_HI, protect)

                # 4. Subtle dark crease separating adjacent cups on the arm flesh
                if not far and cup_r >= 1.8:
                    sh_x = cx_s + stx * (rx_tang * 0.92)
                    sh_y = cy_s + sty * (rx_tang * 0.92)
                    xi, yi = int(round(sh_x)), int(round(sh_y))
                    if 0 <= xi < W and 0 <= yi < H and arm_mask[yi, xi]:
                        if protect is None or not protect[yi, xi]:
                            canvas[yi, xi] = SKIN_DEEP

        s_cur += max(2.3, r * sucker_density)
        step_idx += 1

    # Third pass: crisp 1px #2a1b22 INK outline ONLY on outer air silhouette
    if ink_outline:
        dil = ndimage.binary_dilation(full_mask)
        edge = dil & ~full_mask
        ey, ex = np.nonzero(edge)
        for y, x in zip(ey, ex):
            if protect is not None and protect[y, x]:
                continue
            if no_ink_mask is not None and no_ink_mask[y, x]:
                continue
            if waterline_y_fn is not None and y >= waterline_y_fn(x):
                continue
            canvas[y, x] = INK

    return full_mask


# =============================================================================
# LOW ORGANIC BREAKING-WAVE SURF COLLARS & RIPPLES
# =============================================================================
def draw_surf_collar(canvas, cx, cy, half_w, crest_h=3.0, protect=None, warm_range=None, seed=1):
    x0 = max(0, int(cx - half_w - 4))
    x1 = min(W - 1, int(cx + half_w + 4))
    for x in range(x0, x1 + 1):
        u = (x - cx) / max(1.0, half_w)
        if abs(u) > 1.08:
            continue
        env = max(0.0, 1.0 - u * u) ** 0.75
        chop = (0.55 * math.sin(x * 0.42 + seed * 1.7)
                + 0.35 * math.cos(x * 0.78 - seed * 0.9))
        top_y = cy - env * (crest_h + 1.2 * chop)
        bot_y = cy + env * (2.4 + 0.7 * math.sin(x * 0.33 + seed))
        is_w = warm_range is not None and (warm_range[0] <= x <= warm_range[1])

        yi0 = max(0, int(round(top_y)))
        yi1 = min(H - 1, int(round(bot_y)))
        for y in range(yi0, yi1 + 1):
            if protect is not None and protect[y, x]:
                continue
            d = y - top_y
            if d < 1.35:
                canvas[y, x] = LAMP_HI if is_w else FOAM_HI
            elif d < 2.8:
                canvas[y, x] = LAMP_WARM if (is_w and d < 2.1) else FOAM_MID
            elif d < 4.4:
                canvas[y, x] = FOAM_SHADE
            else:
                if (x + y * 3) % 4 < 2:
                    canvas[y, x] = FOAM_SHADE


def draw_ripple_arc(canvas, cx, cy, rx, ry, col_bright, col_dim, protect=None):
    steps = max(56, int(rx * 8))
    for i in range(steps):
        a = 2.0 * math.pi * i / steps
        if math.sin(a) < -0.08:
            continue
        x = int(round(cx + math.cos(a) * rx))
        y = int(round(cy + math.sin(a) * ry))
        if 0 <= x < W and 0 <= y < H:
            if protect is not None and protect[y, x]:
                continue
            if abs(math.cos(a)) > 0.84 and (i % 3 == 0):
                continue
            canvas[y, x] = col_bright if math.sin(a) > 0.45 else col_dim


def draw_water_runnel(canvas, x, y_start, length, clip_mask=None, warm=False, protect=None):
    c_hi = LAMP_WARM if warm else DRIP_HI
    c_mid = DRIP_HI if warm else DRIP_MID
    for k in range(length):
        yi = y_start + k
        if 0 <= x < W and 0 <= yi < H:
            if protect is not None and protect[yi, x]:
                continue
            if clip_mask is not None and not clip_mask[yi, x]:
                continue
            if k == length - 2 and length >= 5:
                continue
            canvas[yi, x] = c_hi if (k == 0 or k == length - 1) else c_mid


def draw_brass_hook(canvas, hx, hy, protect=None):
    """Father's gleaming brass J-hook (matches approved neon_beats.py iconography)."""
    pts_dark = [(hx + 1, hy + 1), (hx + 1, hy + 2), (hx + 1, hy + 3), (hx, hy + 5), (hx - 1, hy + 5)]
    pts_mid  = [(hx, hy + 2), (hx, hy + 3), (hx, hy + 4), (hx - 1, hy + 4),
                (hx - 2, hy + 4), (hx - 3, hy + 3), (hx - 2, hy + 2)]
    pts_hi   = [(hx, hy), (hx, hy + 1), (hx - 1, hy + 4), (hx - 2, hy + 3), (hx - 3, hy + 2)]
    hook_set = set()
    for x, y in pts_dark:
        put(canvas, x, y, BRASS_DARK, protect); hook_set.add((x, y))
    for x, y in pts_mid:
        put(canvas, x, y, BRASS_MID, protect); hook_set.add((x, y))
    for x, y in pts_hi:
        put(canvas, x, y, BRASS_HI, protect); hook_set.add((x, y))
    for x, y in list(hook_set):
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nb = (x + dx, y + dy)
            if nb not in hook_set and nb not in ((hx, hy - 1), (hx - 1, hy - 1),
                                                  (hx - 1, hy + 1), (hx - 1, hy + 2), (hx - 1, hy + 3)):
                put(canvas, nb[0], nb[1], INK, protect)


# =============================================================================
# MAIN COMPOSITION: SI MATA MALAM — RISE & GAZE
# =============================================================================
def paint():
    bg = np.array(Image.open(BG_PATH).convert("RGB"), dtype=np.uint8)
    canvas = bg.copy()
    fg_no_piling, fg_pilings, fg_all = build_foreground_masks(bg)

    y_grid, x_grid = np.mgrid[0:H, 0:W].astype(np.float32)

    # =========================================================================
    # 1. ORGANIC SWIRLING INK CLOUD & COLOSSAL SUBMERGED SQUID BODY UNDER SEA
    # =========================================================================
    ink_plume = (
        0.10 * np.sin(x_grid * 0.048 + y_grid * 0.06)
        + 0.07 * np.cos(x_grid * 0.095 - y_grid * 0.04)
        + 0.05 * np.sin(y_grid * 0.14)
    )
    d_ink = np.hypot((x_grid - 188.0) / 142.0, (y_grid - 168.0) / 56.0) + ink_plume
    d_ink_r = np.hypot((x_grid - 290.0) / 54.0, (y_grid - 144.0) / 34.0) + ink_plume * 0.6
    d_ink_l = np.hypot((x_grid - 92.0) / 50.0, (y_grid - 158.0) / 28.0) + ink_plume * 0.6
    d_min = np.minimum(d_ink, np.minimum(d_ink_r, d_ink_l))

    for y in range(102, H):
        for x in range(W):
            if fg_all[y, x]:
                continue
            d = float(d_min[y, x])
            if d < 0.70:
                canvas[y, x] = INK_DEEP
            elif d < 0.88:
                canvas[y, x] = INK_MID
            elif d < 1.02:
                if (y % 2 == 0) or d < 0.95:
                    canvas[y, x] = INK_EDGE

    # COLOSSAL SUBMERGED MANTLE CROWN & UNDERWATER LIMB ROOTS connecting everything!
    sub_mantle = make_poly_mask(catmull_rom([
        (36, 179), (58, 156), (92, 138), (138, 127), (192, 125),
        (246, 130), (294, 140), (325, 154), (325, 182), (34, 182),
    ], steps=12))
    sub_arm_jetty = make_poly_mask(catmull_rom([
        (124, 148), (134, 134), (144, 124), (158, 124), (160, 137), (148, 150),
    ], steps=8))
    sub_arm_right = make_poly_mask(catmull_rom([
        (232, 150), (262, 136), (290, 129), (314, 136), (316, 162), (264, 174),
    ], steps=8))
    sub_arm_left = make_poly_mask(catmull_rom([
        (98, 142), (86, 127), (76, 114), (70, 102), (82, 102), (93, 115), (110, 134),
    ], steps=8))
    sub_arm_mid_r = make_poly_mask(catmull_rom([
        (228, 136), (248, 120), (262, 107), (275, 107), (269, 124), (250, 140),
    ], steps=8))

    sub_all = (sub_mantle | sub_arm_jetty | sub_arm_right | sub_arm_left | sub_arm_mid_r) & (~fg_all) & (y_grid >= 100)
    sy_l, sx_l = np.nonzero(sub_all)
    for y, x in zip(sy_l, sx_l):
        d_core = math.hypot((x - 180.0) / 118.0, (y - 154.0) / 34.0)
        if d_core < 0.68 and y > 130:
            col = SUB_HI if (128 <= x <= 252 and 128 <= y <= 148) else SUB_MID
        elif d_core < 1.02:
            col = SUB_MID if y > 128 else SUB_DEEP
        else:
            col = SUB_DEEP
        if (y % 6 == 0) and ((x + y * 5) % 23 < 7):
            col = SEA_SHEEN if y < 126 else SEA_RIPPLE
        elif (y % 3 == 0) and ((x + y * 7) % 29 < 5):
            col = SEA_RIPPLE
        canvas[y, x] = col

    # Subtle broken amber lantern shimmer on dark water directly below lantern
    for ry, rx0, rx1, col in [
        (134, 202, 206, LAMP_WARM),
        (137, 201, 206, (176, 132, 92)),
        (140, 202, 205, (124, 92, 82)),
    ]:
        for x in range(rx0, rx1 + 1):
            if not fg_all[ry, x]:
                canvas[ry, x] = col

    # =========================================================================
    # 2. DISTANT BACKGROUND ARMS (Varied sinuous gestures — NOT identical hooks!)
    # =========================================================================
    # 2A. Far-left bay arm: sleek rising S-wave whip sweeping gracefully above the bay!
    def far_l_wl(x):
        return 103.5 + 1.0 * math.sin(x * 0.28)

    draw_squid_arm(
        canvas,
        pts=[(78, 107), (76, 97), (71, 86), (72, 76), (78, 68), (82, 62)],
        r_fn=lambda t: 4.3 * ((1.0 - t) ** 1.02) + 0.65,
        twist_fn=lambda t: 1.05 - 0.7 * t,   # suckers along inner right curve toward jetty
        waterline_y_fn=far_l_wl,
        far=True,
        lamp_strength=0.05,
        sucker_density=0.95,
        protect=fg_all,
        seed=7,
    )
    draw_surf_collar(canvas, 77, 103.5, 9.0, crest_h=2.0, protect=fg_all, seed=7)
    draw_ripple_arc(canvas, 77, 105, 13.5, 2.6, FOAM_MID, FOAM_SHADE, protect=fg_all)

    # 2B. Mid-right background arm: tall sinuous reaching spear leaning gently over the sea!
    def far_r_wl(x):
        return 107.0 + 1.1 * math.sin(x * 0.22)

    draw_squid_arm(
        canvas,
        pts=[(267, 111), (269, 98), (275, 86), (278, 74), (274, 65), (268, 62)],
        r_fn=lambda t: 5.0 * ((1.0 - t) ** 1.0) + 0.75,
        twist_fn=lambda t: -1.15 + 0.65 * t,  # suckers along inner left face toward lantern
        waterline_y_fn=far_r_wl,
        far=True,
        lamp_strength=0.22,
        sucker_density=0.92,
        protect=fg_all,
        seed=11,
    )
    draw_surf_collar(canvas, 267, 107.0, 11.0, crest_h=2.3, protect=fg_all, seed=11)
    draw_ripple_arc(canvas, 267, 109, 16.5, 3.0, FOAM_MID, FOAM_SHADE, protect=fg_all)

    # =========================================================================
    # 3. JETTY-POST COILING ARM
    #    Coils tightly around jetty piling x=149..151 (strictly below deck y=124),
    #    ducks behind deck & crate, rises between Arlo & Satria (x=143..160)
    #    with cupped suckers lining its inner concave curve!
    # =========================================================================
    # 3A. Upper rising portion behind deck & crate
    draw_squid_arm(
        canvas,
        pts=[(149, 131), (154, 118), (158, 105), (158, 92), (153, 82), (145, 80), (142, 86), (146, 89)],
        r_fn=lambda t: 5.8 * ((1.0 - t) ** 0.85) + 0.9,
        twist_fn=lambda t: -1.18 + 0.45 * t,  # inner left/concave suckers facing curl & Arlo/Satria!
        waterline_y_fn=lambda x: 135.5,
        far=False,
        lamp_strength=0.68,
        sucker_density=0.80,
        protect=fg_all,
        seed=3,
    )
    # 3B. Tight foreground coil wrapping snugly IN FRONT of piling x=149..151 (y=127..134)
    #     Leaves top 2px of piling wood (y=125..126) visibly peeking above the grip!
    coil_protect = fg_no_piling | (y_grid < 127)
    draw_squid_arm(
        canvas,
        pts=[(139, 136), (144, 133), (150, 130), (155, 128)],
        r_fn=lambda t: 4.1 - 0.5 * t,
        twist_fn=lambda t: -0.55 + 0.4 * t,
        waterline_y_fn=lambda x: 136.5 + 1.0 * math.sin((x - 138) * 0.25),
        far=False,
        lamp_strength=0.45,
        sucker_density=0.86,
        protect=coil_protect,
        seed=5,
    )
    # Crisp cast shadow of the coiling arm directly on the wooden piling beneath the wrap
    for sx_p in (148, 149, 150, 151):
        if fg_pilings[133, sx_p]:
            canvas[133, sx_p] = (72, 62, 66)
    draw_surf_collar(canvas, 144, 136.0, 12.0, crest_h=2.3, protect=fg_no_piling, seed=5)

    # =========================================================================
    # 4. OUTER-RIGHT S-CURVING TENTACULAR ARM — TRUE 3D HELICAL TWIST!
    #    Suckers twist smoothly from inner-left base across the front into the
    #    swollen upper tentacular club & curling tip!
    # =========================================================================
    def right_arm_wl(x):
        return 134.5 + 1.5 * math.sin((x - 280) * 0.18)

    draw_squid_arm(
        canvas,
        pts=[
            (294, 140), (298, 126), (303, 110), (301, 93),
            (294, 79), (295, 65), (303, 57), (311, 61), (310, 68),
        ],
        r_fn=lambda t: (
            8.4 * ((1.0 - t) ** 0.92)
            + 1.0
            + 1.65 * math.exp(-((t - 0.72) / 0.12) ** 2)   # authentic tentacular club flare!
        ),
        # True helical twist: inner-left at base (-1.25) -> across front (0.0) -> inner-right curl (+1.15)!
        twist_fn=lambda t: -1.25 + 2.40 * t,
        waterline_y_fn=right_arm_wl,
        far=False,
        lamp_strength=0.30,
        sucker_density=0.72,
        protect=fg_all,
        seed=17,
    )
    draw_surf_collar(canvas, 295, 135.0, 17.0, crest_h=3.0, protect=fg_all, seed=17)
    draw_ripple_arc(canvas, 296, 138, 25, 4.3, FOAM_MID, FOAM_SHADE, protect=fg_all)

    # =========================================================================
    # 5. COLOSSAL GIANT SQUID HEAD, FLESHY MANTLE BROW & ENORMOUS GOLD EYE
    # =========================================================================
    ecx, ecy = 156.0, 166.0

    dome_top = catmull_rom([
        (58, 181),
        (67, 165),
        (83, 152),
        (106, 142),
        (132, 136),   # heavy left-center mantle shoulder
        (158, 134),   # monumental fleshy brow crest directly beneath jetty pilings
        (186, 136),   # warm lantern-kissed upper-right brow
        (212, 142),
        (232, 149),   # merges seamlessly into the massive foreground hero arm shoulder!
        (254, 163),
        (264, 182),
    ], steps=14)
    dome_poly = dome_top + [(266, H + 4), (56, H + 4)]  # down past the canvas foot
    dome_mask = make_poly_mask(dome_poly) & (~fg_all)

    # 5A. Broad sculptural 3D mantle-dome shading
    dy_list, dx_list = np.nonzero(dome_mask)
    for y, x in zip(dy_list, dx_list):
        u = (x - 160.0) / 100.0
        v = (y - 172.0) / 40.0

        brow_y = 136.5 + 16.5 * (u * u) - 2.2 * u
        dist_brow = y - brow_y

        nx = u * 0.84
        ny = (v - 0.16) * 0.90
        nz = math.sqrt(max(0.06, 1.0 - min(0.94, nx * nx + ny * ny)))
        nl = math.sqrt(nx * nx + ny * ny + nz * nz)
        nx, ny, nz = nx / nl, ny / nl, nz / nl

        sky_l = -0.38 * nx - 0.84 * ny + 0.38 * nz
        ldx, ldy, ldz = 204.0 - x, 100.0 - y, 22.0
        ldist = math.sqrt(ldx * ldx + ldy * ldy + ldz * ldz)
        lamp_l = max(0.0, (nx * ldx + ny * ldy + nz * ldz) / ldist) * max(0.0, 1.0 - ldist / 108.0) ** 1.4

        eu = (x - ecx) / 50.0
        ev = (y - ecy) / 24.0
        er = math.hypot(eu, ev)
        socket_pit = max(0.0, 1.25 - er) * 0.45

        brow_boost = math.exp(-((dist_brow - 3.2) / 4.8) ** 2) * 0.22
        val = 0.39 + 0.36 * sky_l + 0.44 * lamp_l + brow_boost - socket_pit

        if er > 1.08 and y < 177:
            ch = math.sin(x * 0.22 + y * 0.14) * math.cos(x * 0.15 - y * 0.25)
            if ch > 0.72:
                val -= 0.16
            elif ch < -0.78:
                val += 0.10

        band = int(max(0, min(len(SKIN_RAMP) - 1, math.floor(val * len(SKIN_RAMP)))))
        col = SKIN_RAMP[band]

        if lamp_l > 0.46 and dist_brow < 5.5 and 166 <= x <= 218:
            col = LAMP_WARM if (lamp_l > 0.56 and dist_brow < 2.8) else LAMP_SKIN
        elif lamp_l > 0.34 and dist_brow < 9.0 and 156 <= x <= 226 and band >= 4:
            col = LAMP_SKIN
        elif sky_l > 0.79 and dist_brow < 5.5 and 86 <= x <= 148 and band >= 4:
            col = IRID_HI if dist_brow < 2.2 else IRID_MID

        canvas[y, x] = col

    # 5B. SCULPTURAL FLESHY MANTLE & ORBITAL SKIN FOLDS
    draw_ribbon_fold(
        canvas,
        [(90, 152), (120, 142), (156, 138), (192, 141), (222, 150)],
        toward_pt=(156, 180),
        w_top=2.4, w_mid=2.3, w_bot=2.2,
        col_top=SKIN_LIGHT, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
        clip_mask=dome_mask, protect=fg_all,
    )
    brow_warm_c = catmull_rom([(162, 137), (184, 138), (206, 143)], steps=12)
    draw_curve(canvas, brow_warm_c, LAMP_WARM, clip_mask=dome_mask, protect=fg_all)
    brow_hi_c = catmull_rom([(174, 137), (192, 139), (202, 141)], steps=10)
    draw_curve(canvas, brow_hi_c, LAMP_HI, clip_mask=dome_mask, protect=fg_all)

    brow_irid = catmull_rom([(100, 147), (122, 140), (144, 137)], steps=12)
    draw_curve(canvas, brow_irid, IRID_HI, clip_mask=dome_mask, protect=fg_all)

    draw_ribbon_fold(
        canvas,
        [(68, 174), (82, 161), (102, 152), (118, 148)],
        toward_pt=(156, 178),
        w_top=1.8, w_mid=2.0, w_bot=1.8,
        col_top=SKIN_ROSE, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
        clip_mask=dome_mask, protect=fg_all,
    )
    draw_ribbon_fold(
        canvas,
        [(76, 178), (94, 170), (112, 166)],
        toward_pt=(156, 188),
        w_top=1.5, w_mid=1.7, w_bot=1.5,
        col_top=SKIN_ROSE, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
        clip_mask=dome_mask, protect=fg_all,
    )
    draw_ribbon_fold(
        canvas,
        [(198, 153), (216, 158), (234, 167)],
        toward_pt=(156, 186),
        w_top=1.8, w_mid=1.9, w_bot=1.7,
        col_top=SKIN_LIGHT, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
        clip_mask=dome_mask, protect=fg_all,
    )
    draw_ribbon_fold(
        canvas,
        [(198, 166), (216, 172), (232, 179)],
        toward_pt=(156, 194),
        w_top=1.5, w_mid=1.7, w_bot=1.5,
        col_top=SKIN_ROSE, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
        clip_mask=dome_mask, protect=fg_all,
    )

    # 5C. THE ENORMOUS CEPHALOPOD EYE APERTURE
    eye_pts = catmull_rom([
        (113, 167),   # anterior optic sinus corner
        (119, 154),
        (136, 146),
        (157, 144),   # hooded under heavy fleshy upper eyelid
        (178, 147),
        (193, 156),
        (198, 167),   # rear orbital corner
        (192, 178),
        (174, 183),
        (137, 183),
        (119, 177),
        (113, 167),
    ], steps=14)
    eye_mask = make_poly_mask(eye_pts) & dome_mask

    eye_dil_1 = ndimage.binary_dilation(eye_mask, iterations=1) & ~eye_mask & dome_mask
    eye_dil_3 = ndimage.binary_dilation(eye_mask, iterations=3) & ~eye_dil_1 & ~eye_mask & dome_mask
    canvas[eye_dil_1] = INK
    ey3, ex3 = np.nonzero(eye_dil_3)
    for y, x in zip(ey3, ex3):
        if y < 153:
            if x > 160:
                canvas[y, x] = LAMP_WARM if (y < 149 and x < 188) else LAMP_SKIN
            elif x > 128:
                canvas[y, x] = SKIN_HI
            else:
                canvas[y, x] = SKIN_LIGHT
        else:
            canvas[y, x] = SKIN_DEEP if y < 165 else SKIN_DARK

    lid_glint = catmull_rom([(124, 149), (142, 144), (160, 143), (179, 146), (192, 153)], steps=14)
    draw_curve(canvas, lid_glint, SKIN_HI, clip_mask=dome_mask, protect=fg_all)
    lid_warm = catmull_rom([(162, 143), (178, 146), (189, 151)], steps=10)
    draw_curve(canvas, lid_warm, LAMP_HI, clip_mask=dome_mask, protect=fg_all)

    # 5D. COLOSSAL GOLD IRIS, NARROW SHADED SCLERA CORNERS & ENORMOUS ROUND PUPIL
    ey_l, ex_l = np.nonzero(eye_mask)
    iris_rx, iris_ry = 34.0, 22.2
    pupil_rx, pupil_ry = 16.5, 14.0

    eye_top_y = {}
    for x in range(110, 202):
        ys_col = np.nonzero(eye_mask[:, x])[0]
        if len(ys_col) > 0:
            eye_top_y[x] = int(ys_col[0])

    for y, x in zip(ey_l, ex_l):
        dx = x - ecx
        dy = y - ecy
        lid_d = y - eye_top_y.get(x, y)

        r_iris = math.hypot(dx / iris_rx, dy / iris_ry)
        r_pupil = math.hypot(dx / pupil_rx, dy / pupil_ry)

        if r_pupil <= 1.0:
            col = PUPIL_MID if r_pupil > 0.87 else PUPIL
            sky_d = math.hypot((dx + 4.2) / 12.5, (dy + 7.0) / 5.8)
            if sky_d < 0.80 and dy < -1.8 and r_pupil < 0.90:
                col = PUPIL_GLOSS if (sky_d < 0.44 and dy < -4.5) else PUPIL_MID
            canvas[y, x] = col

        elif r_iris <= 1.0:
            ang = math.atan2(dy, dx)
            rib = 0.50 * math.sin(ang * 20.0) + 0.35 * math.cos(ang * 13.0 + 0.7)
            g_val = 0.96 - 0.68 * r_iris + 0.14 * rib + 0.12 * (dx / iris_rx) - 0.12 * (dy / iris_ry)
            # Heavy overhanging upper-lid cast shadow (5px deep!) for brooding sculptural depth
            if lid_d < 5:
                g_val -= 0.56 * (5 - lid_d) / 5.0

            if r_iris > 0.93:
                col = INK if lid_d < 6 else IRIS_DEEP
            elif g_val > 0.76:
                col = IRIS_HI
            elif g_val > 0.56:
                col = IRIS_LIGHT
            elif g_val > 0.36:
                col = IRIS_MID
            elif g_val > 0.18:
                col = IRIS_DARK
            else:
                col = IRIS_DEEP
            canvas[y, x] = col

        else:
            if lid_d < 5 or abs(dx) > 39:
                col = SCLERA_SHADE
            elif lid_d < 8 or abs(dx) > 35:
                col = SCLERA_MID
            else:
                col = SCLERA_HI
            canvas[y, x] = col

    # Gleaming inner molten-gold iris collar around the huge round pupil
    for i in range(96):
        a = 2.0 * math.pi * i / 96.0
        px_i = int(round(ecx + math.cos(a) * (pupil_rx + 0.6)))
        py_i = int(round(ecy + math.sin(a) * (pupil_ry + 0.6)))
        if 0 <= px_i < W and 0 <= py_i < H and eye_mask[py_i, px_i]:
            if py_i - eye_top_y.get(px_i, py_i) >= 6:
                canvas[py_i, px_i] = IRIS_HI if (math.cos(a) > -0.25 and math.sin(a) < 0.45) else IRIS_LIGHT

    # 5E. HAUNTING PIXEL-ART REFLECTION INSIDE THE ENORMOUS PUPIL
    pupil_mask = np.zeros((H, W), dtype=bool)
    for y, x in zip(ey_l, ex_l):
        if math.hypot((x - ecx) / (pupil_rx - 0.6), (y - ecy) / (pupil_ry - 0.6)) <= 1.0:
            pupil_mask[y, x] = True

    def put_pupil(x, y, col):
        xi, yi = int(round(x)), int(round(y))
        if 0 <= xi < W and 0 <= yi < H and pupil_mask[yi, xi]:
            canvas[yi, xi] = col

    # Faint reflected indigo sea beneath reflected jetty
    for ry in range(168, 177):
        for rx in range(142, 170):
            if pupil_mask[ry, rx] and math.hypot((rx - 156.0) / 14.0, (ry - 170.0) / 6.0) < 0.92:
                canvas[ry, rx] = (32, 30, 58)

    # Reflected curved wooden jetty deck
    for rx in range(142, 166):
        cy_j = 168 + int(round(((rx - 154.0) / 12.0) ** 2 * 1.1))
        put_pupil(rx, cy_j,     (162, 158, 178))
        put_pupil(rx, cy_j + 1, (104, 100, 128))
    # Tiny reflected pilings
    for p_x in (145, 151, 158, 164):
        cy_j = 170 + int(round(((p_x - 154.0) / 12.0) ** 2 * 1.1))
        put_pupil(p_x, cy_j,     (86, 84, 114))
        put_pupil(p_x, cy_j + 1, (58, 56, 86))

    # Tiny reflected lantern post & bracket
    for ly in range(162, 169):
        put_pupil(164, ly, (144, 138, 158))
    put_pupil(165, 162, (118, 114, 136))

    # GLOWING REFLECTED LANTERN BEACON at (166, 164) with crisp stepped amber halo!
    for dy_g in range(-2, 3):
        for dx_g in range(-2, 3):
            d2 = dx_g * dx_g + dy_g * dy_g
            if 2 <= d2 <= 5:
                put_pupil(166 + dx_g, 164 + dy_g, (114, 88, 76) if d2 > 3 else (188, 150, 96))
    for dy_g in (-1, 0, 1):
        for dx_g in (-1, 0, 1):
            if abs(dx_g) + abs(dy_g) <= 1:
                put_pupil(166 + dx_g, 164 + dy_g, LAMP_WARM)
    put_pupil(166, 163, LAMP_HI)
    put_pupil(166, 164, LAMP_HI)
    put_pupil(166, 171, LAMP_WARM)
    put_pupil(166, 173, (150, 118, 82))

    # TWO TINY READABLE ANTS ON THE REFLECTED JETTY:
    # Arlo (left: yellow hat, orange head, blue shirt)
    put_pupil(149, 164, (234, 194, 108))
    put_pupil(150, 164, (234, 194, 108))
    put_pupil(149, 165, (220, 106, 76))
    put_pupil(150, 165, (220, 106, 76))
    put_pupil(149, 166, (82, 136, 188))
    put_pupil(148, 167, (200, 96, 72))
    put_pupil(149, 167, (94, 134, 88))

    # Satria (right: green cap, orange head, green pack)
    put_pupil(158, 164, (112, 202, 114))
    put_pupil(159, 164, (112, 202, 114))
    put_pupil(158, 165, (224, 110, 78))
    put_pupil(159, 165, (224, 110, 78))
    put_pupil(157, 166, (102, 190, 104))
    put_pupil(158, 166, (192, 92, 70))
    put_pupil(158, 167, (132, 78, 70))

    # Distant lighthouse beam spark up-left in pupil sky
    put_pupil(147, 159, (220, 198, 168))
    put_pupil(148, 159, (106, 100, 146))
    put_pupil(149, 159, (82, 78, 120))

    # Crisp 1px INK outline along the upper air crest of the head dome (above the surf!)
    dome_dil = ndimage.binary_dilation(dome_mask) & ~dome_mask
    dy_e, dx_e = np.nonzero(dome_dil)
    for y, x in zip(dy_e, dx_e):
        if fg_all[y, x]:
            continue
        if y < 170 and 68 <= x <= 250:
            canvas[y, x] = INK

    # Low organic breaking surf hugging strictly the outer-left waterline of the breaching head!
    draw_surf_collar(canvas, 63, 176.5, 11.5, crest_h=2.5, protect=fg_all | dome_mask, seed=21)
    draw_ripple_arc(canvas, 63, 178.5, 17, 2.8, FOAM_MID, FOAM_SHADE, protect=fg_all | dome_mask)

    # =========================================================================
    # 6. THE HERO OVERARCHING ARM (Surges seamlessly out of the right mantle,
    #    towers high over the lantern & curls menacingly toward Satria!)
    #    - Sleek, taut red-violet/maroon muscular dorsal arch on outer right/top!
    #    - Smooth muscular shoulder root fusing organically into the head mantle
    #    - Real staggered cupped toothed suckers starting cleanly above the root
    #      and lining the INNER (left/underside) concave face toward Satria!
    # =========================================================================
    flesh_join_mask = dome_mask & (y_grid >= 150) & (x_grid >= 216)

    hero_mask = draw_squid_arm(
        canvas,
        pts=[
            (236, 188),   # colossal root emerging seamlessly from right mantle shoulder!
            (244, 166),
            (248, 142),
            (247, 114),   # surges powerfully past the warm lantern!
            (241, 88),
            (229, 62),    # arches high into the starry night sky!
            (211, 45),    # dramatic crest over the jetty & lantern
            (193, 45),
            (183, 54),    # curling inward toward Satria (well clear of Satria y=86!)
            (187, 63),
            (196, 65),    # sleek whip-thin curling tip!
        ],
        r_fn=lambda t: (
            12.8 * ((1.0 - t) ** 1.12)
            + 1.5 * (1.0 - 0.35 * t)
            + 1.0 * math.sin(t * math.pi * 2.0) * (1.0 - t)
        ),
        # NEGATIVE twist_fn => suckers sit on the INNER (left & underside) concave face
        # directly facing the warm lantern and Satria, while the outer back is sleek maroon muscle!
        twist_fn=lambda t: -1.16 + 0.28 * t - 0.22 * math.sin(t * math.pi),
        waterline_y_fn=lambda x: 185.0,
        far=False,
        lamp_strength=1.12,
        sucker_density=0.68,
        protect=fg_all,
        no_ink_mask=flesh_join_mask,
        seed=2,
        suckers_from=0.14,
        suckers_to=0.96,
    )

    # Sculpted organic muscular fold crease blending hero arm shoulder into mantle cheek
    draw_ribbon_fold(
        canvas,
        [(225, 160), (230, 169), (233, 179)],
        toward_pt=(190, 172),
        w_top=1.5, w_mid=1.7, w_bot=1.4,
        col_top=SKIN_LIGHT, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
        clip_mask=dome_mask, protect=fg_all,
    )

    # Low organic breaking surf collar hugging strictly the outer-right waterline of the surging base
    draw_surf_collar(canvas, 257, 173.5, 14.5, crest_h=2.8, protect=fg_all | hero_mask, seed=2)
    draw_ripple_arc(canvas, 257, 176.5, 21, 3.5, FOAM_MID, FOAM_SHADE, protect=fg_all | hero_mask)

    # =========================================================================
    # 7. DELICATE STREAMING WATER RUNNELS & FALLING DROPLETS
    # =========================================================================
    for rx, ry, rlen, warm in [
        (96, 154, 7, False),
        (112, 145, 5, False),
        (124, 141, 5, False),
        (136, 139, 4, False),
        (170, 139, 4, True),
        (194, 143, 6, True),
        (214, 150, 7, False),
        (246, 94, 8, False),
        (250, 138, 9, False),
    ]:
        draw_water_runnel(canvas, rx, ry, rlen, clip_mask=dome_mask | hero_mask, warm=warm, protect=fg_all)

    for rx, ry, rlen, warm in [
        (194, 68, 6, False),
        (185, 65, 8, False),
        (206, 56, 7, False),
        (224, 67, 7, True),
        (237, 114, 8, True),
        (253, 134, 7, False),
        (294, 96, 7, False),
        (308, 71, 6, False),
        (144, 91, 6, False),
    ]:
        draw_water_runnel(canvas, rx, ry, rlen, clip_mask=None, warm=warm, protect=fg_all)

    spray_arcs = [
        (262, 166,  1.4, -2.2, 4, False),
        (283, 129, -1.3, -1.9, 4, False),
        (308, 128,  1.2, -2.0, 4, False),
        (134, 132, -1.1, -1.7, 3, False),
        (56,  171, -1.2, -1.6, 3, False),
    ]
    for sx, sy, vx, vy, count, warm in spray_arcs:
        for i in range(count):
            t = i * 0.85
            dx = sx + vx * t
            dy = sy + vy * t + 0.28 * t * t
            col = (LAMP_WARM if i < 2 else DRIP_HI) if warm else (FOAM_HI if i < 2 else FOAM_MID)
            put(canvas, dx, dy, col, fg_all)

    # =========================================================================
    # 8. SATRIA'S FISHING LINE & FATHER'S BRASS HOOK
    #    Line runs taut from rod tip (206, 101) down beside the eye to Father's
    #    gleaming brass hook lodged at the corner of the hero arm's base (225, 150)!
    # =========================================================================
    hook_x, hook_y = 224, 151

    # Tiny dark skin-pinch crease & wet glint where Father's brass hook bites in
    put(canvas, hook_x - 2, hook_y + 3, SKIN_DEEP, fg_all)
    put(canvas, hook_x - 3, hook_y + 4, SKIN_DEEP, fg_all)
    put(canvas, hook_x - 4, hook_y + 3, LAMP_HI, fg_all)
    draw_brass_hook(canvas, hook_x, hook_y, protect=fg_all)

    return canvas, (hook_x, hook_y)
