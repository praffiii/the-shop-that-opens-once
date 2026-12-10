"""
Lentera Laut leaving, by Gemini Neon: three frames of its fluke over the full-moon night (bg/fullmoon-night-clean.png),
native 320x180, crisp flat colour bands, 1px #2a1b22 ink outline on air silhouettes:
  0. the fluke half out, pulling up through the churning foam ring;
  1. fully raised on its arching tail stock, the full moon cradled in its notch;
  2. sliding down, mostly under, its tips in a splash crown.
frames() returns the three painted frames; bake.py keeps only what each painted (fish/<id>_leave).
"""
import math
import os
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

W, H = 320, 180
HERE = os.path.dirname(os.path.abspath(__file__))
BG_PATH = os.path.join(HERE, "bg", "fullmoon-night-clean.png")

# =============================================================================
# PALETTE — Identical to neon_whale.py (full-moon night indigo, cyan, gold, silver)
# =============================================================================
INK           = (42, 27, 34)       # #2a1b22 game ink rule

# Whale skin (deep velvety indigo -> royal blue -> moonlit silver-blue)
WHALE_ABYSS   = (24, 28, 66)       # #181c42 deep shadowed silhouette core
WHALE_DEEP    = (32, 38, 86)       # #202656 rich deep pelagic indigo
WHALE_DARK    = (44, 54, 114)      # #2c3672 noble midnight whale blue
WHALE_MID     = (60, 76, 146)      # #3c4c92 sculpted mid-fluke indigo-blue
WHALE_LIGHT   = (88, 108, 180)     # #586cb4 moonlit pastel slate-blue
WHALE_HI      = (132, 156, 214)    # #849cd6 pale periwinkle moonlit edge
WHALE_RIM     = (204, 222, 248)    # #ccdef8 moon-silver wet rim
WHALE_SPEC    = (244, 248, 255)    # #f4f8ff crisp wet full-moon catchlight

# Ancient chalky barnacles
BARN_CORE     = (48, 48, 82)
BARN_SHADE    = (104, 112, 152)
BARN_MID      = (166, 178, 212)
BARN_HI       = (230, 238, 252)

# Bioluminescent lantern-lights, halos, plankton road & underwater glow
GLOW_ABYSS    = (24, 62, 104)
GLOW_DEEP     = (32, 100, 134)
GLOW_DARK     = (48, 146, 168)
GLOW_MID      = (88, 206, 210)
GLOW_HI       = (162, 246, 234)

LAMP_AMBER    = (232, 178, 92)
LAMP_GOLD     = (250, 216, 122)
LAMP_CORE     = (255, 250, 216)

# Moonlit water spray, sheets, foam & ripples
SPOUT_SHADOW  = (122, 142, 200)
SPOUT_MID     = (168, 190, 234)
SPOUT_LIGHT   = (216, 230, 252)
SPOUT_HI      = (246, 250, 255)
SPOUT_WARM    = (254, 252, 236)

FOAM_SHADE    = (106, 132, 190)
FOAM_MID      = (176, 200, 238)
FOAM_HI       = (238, 246, 255)
FOAM_CYAN     = (132, 232, 224)

DRIP_MID      = (124, 152, 210)
DRIP_HI       = (210, 228, 252)
DRIP_CYAN     = (152, 240, 230)

# Submerged whale body & fluke underwater
SUB_INDIGO    = (30, 40, 88)
SUB_TEAL      = (38, 86, 132)
SUB_FIN_MID   = (56, 118, 162)


# =============================================================================
# GEOMETRY & PIXEL HELPERS
# =============================================================================
def catmull_rom(pts, steps=14):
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


def poly_mask(pts):
    im = Image.new("L", (W, H), 0)
    ImageDraw.Draw(im).polygon([(int(round(x)), int(round(y))) for x, y in pts], fill=1)
    return np.array(im, dtype=bool)


def ell_mask(cx, cy, rx, ry, rot=0.0):
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    c, s = math.cos(rot), math.sin(rot)
    u = (xx - cx) * c + (yy - cy) * s
    v = -(xx - cx) * s + (yy - cy) * c
    return (u / rx) ** 2 + (v / ry) ** 2 <= 1.0


def outer_edge(mask):
    return ndimage.binary_dilation(mask) & ~mask


def put(canvas, x, y, col, protect=None):
    xi, yi = int(round(x)), int(round(y))
    if 0 <= xi < W and 0 <= yi < H:
        if protect is None or not protect[yi, xi]:
            canvas[yi, xi] = col


def draw_bresenham(canvas, x0, y0, x1, y1, col, clip_mask=None, protect=None):
    x0, y0, x1, y1 = int(round(x0)), int(round(y0)), int(round(x1)), int(round(y1))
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


def draw_polyline(canvas, pts, col, clip_mask=None, protect=None):
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        draw_bresenham(canvas, x0, y0, x1, y1, col, clip_mask=clip_mask, protect=protect)


def blend_flat(canvas, mask, col, alpha, protect=None):
    m = mask & (~protect) if protect is not None else mask
    if not m.any():
        return
    c = np.array(col, dtype=np.float32)
    canvas[m] = np.clip(canvas[m].astype(np.float32) * (1.0 - alpha) + c * alpha, 0, 255).astype(np.uint8)


# =============================================================================
# FOREGROUND PROTECTION MASK — Identical to neon_whale.py
# =============================================================================
def build_foreground_mask(bg):
    fg = np.zeros((H, W), dtype=bool)

    def is_sea_like(r, g, b):
        return (b > r + 18 and b > g + 14) or (abs(r - g) < 16 and b > r + 12 and r < 145)

    for y in range(H):
        for x in range(W):
            r, g, b = int(bg[y, x, 0]), int(bg[y, x, 1]), int(bg[y, x, 2])
            if x <= 197 and 120 <= y <= 124:
                fg[y, x] = True
                continue
            if 191 <= x <= 197 and 88 <= y <= 124:
                fg[y, x] = True
                continue
            if 197 <= x <= 207 and 91 <= y <= 106:
                if not is_sea_like(r, g, b) or (r > 155 and g > 145):
                    fg[y, x] = True
                    continue
            if 124 <= y <= 135:
                for (px0, px1) in [(16, 20), (38, 41), (47, 49), (60, 63),
                                   (80, 86), (104, 108), (126, 130),
                                   (148, 152), (170, 174), (192, 196)]:
                    if px0 <= x <= px1:
                        fg[y, x] = True
                        break
                if fg[y, x]:
                    continue
            if x <= 92 and 95 <= y <= 157:
                if 6 <= x <= 89 and 138 <= y <= 155:
                    fg[y, x] = True
                    continue
                if not is_sea_like(r, g, b):
                    if not (125 <= y <= 137 and abs(r - g) < 16 and b > r and r < 115):
                        fg[y, x] = True
                        continue
            if 98 <= x <= 192 and 85 <= y <= 121:
                if not is_sea_like(r, g, b):
                    fg[y, x] = True
                    continue
                if 116 <= x <= 125 and 100 <= y <= 108 and r > 220 and g > 220 and b > 210:
                    fg[y, x] = True
                    continue
                if 137 <= x <= 154 and 107 <= y <= 113 and r > 170 and g > 170:
                    fg[y, x] = True
                    continue
                if 173 <= x <= 186 and 99 <= y <= 108 and r > 210 and g > 210 and b > 190:
                    fg[y, x] = True
                    continue
    return fg


# =============================================================================
# SHARED DETAIL HELPERS
# =============================================================================
def draw_barnacle(canvas, cx, cy, clip_mask=None, protect=None):
    pts = [
        (0, -1, BARN_HI), (1, -1, BARN_HI),
        (-1, 0, BARN_MID), (0, 0, BARN_CORE), (1, 0, BARN_HI),
        (-1, 1, BARN_SHADE), (0, 1, BARN_MID),
    ]
    for dx, dy, col in pts:
        x, y = int(round(cx + dx)), int(round(cy + dy))
        if 0 <= x < W and 0 <= y < H:
            if (clip_mask is None or clip_mask[y, x]) and (protect is None or not protect[y, x]):
                canvas[y, x] = col


def draw_lantern_photophore(canvas, cx, cy, rx, ry, rot, body_mask, protect=None, warm=True):
    """Luminous jewel-like boat-lantern photophore on Lentera Laut's fluke underside."""
    clip = body_mask & (~protect) if protect is not None else body_mask
    h_outer = ell_mask(cx, cy, rx * 2.50, ry * 2.30, rot) & clip
    h_mid   = ell_mask(cx, cy, rx * 1.72, ry * 1.58, rot) & clip
    h_inner = ell_mask(cx, cy, rx * 1.15, ry * 1.08, rot) & clip

    blend_flat(canvas, h_outer, GLOW_DARK, 0.34, protect=protect)
    blend_flat(canvas, h_mid,   GLOW_MID,  0.56, protect=protect)
    blend_flat(canvas, h_inner, GLOW_HI,   0.80, protect=protect)

    if warm:
        gold_m = ell_mask(cx, cy, max(0.80, rx * 0.76), max(0.70, ry * 0.72), rot) & clip
        core_m = ell_mask(cx, cy, max(0.48, rx * 0.44), max(0.42, ry * 0.40), rot) & clip
        canvas[gold_m] = LAMP_GOLD
        canvas[core_m] = LAMP_CORE
        if rx >= 1.8:
            yi = int(round(cy + ry * 0.85))
            xi = int(round(cx))
            if 0 <= xi < W and 0 <= yi < H and clip[yi, xi]:
                canvas[yi, xi] = LAMP_AMBER
    else:
        core_m = ell_mask(cx, cy, max(0.50, rx * 0.50), max(0.46, ry * 0.46), rot) & clip
        canvas[core_m] = LAMP_CORE

    xi, yi = int(round(cx)), int(round(cy))
    if 0 <= xi < W and 0 <= yi < H and clip[yi, xi]:
        canvas[yi, xi] = LAMP_CORE


def draw_plankton_road(canvas, bg, fg_protect):
    """Exact same meandering bioluminescent plankton road toward the jetty as neon_whale.py."""
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    sea_only = (yy >= 73) & (~fg_protect)

    road_cx = (
        298.0
        - (yy - 73.0) * 1.15
        + 16.0 * np.sin((yy - 73.0) * 0.048)
        + 5.0 * np.cos((yy - 73.0) * 0.11)
    )
    road_half_w = 4.5 + (yy - 73.0) * 0.44
    edge_wobble = 0.24 * np.sin(yy * 0.37 + xx * 0.06) + 0.18 * np.cos(yy * 0.71 - xx * 0.09)
    road_dist = np.abs(xx - road_cx) / np.maximum(1.0, road_half_w) + edge_wobble

    moon_glint_bg = (bg[:, :, 0] > 215) & (bg[:, :, 1] > 215) & (bg[:, :, 2] > 200) & (yy < 144)

    road_outer = sea_only & (road_dist < 1.12) & (~moon_glint_bg) & ((road_dist < 0.88) | ((yy.astype(int) % 2) == 0))
    road_inner = sea_only & (road_dist < 0.60) & (~moon_glint_bg)
    blend_flat(canvas, road_outer, GLOW_DEEP, 0.30, protect=fg_protect)
    blend_flat(canvas, road_inner, GLOW_DARK, 0.38, protect=fg_protect)

    rng = np.random.default_rng(77)
    for y_row in range(74, H - 1, 2):
        cx_r = float(298.0 - (y_row - 73.0) * 1.15 + 16.0 * math.sin((y_row - 73.0) * 0.048))
        hw_r = 4.5 + (y_row - 73.0) * 0.44
        persp = (y_row - 73.0) / 107.0
        n_dashes = int(3 + persp * 11)
        for _ in range(n_dashes):
            u = float(rng.normal(0.0, 0.52))
            if abs(u) > 1.25:
                continue
            dx0 = int(round(cx_r + u * hw_r))
            dlen = int(round(1 + persp * 4.5 + rng.uniform(0, 2.0)))
            is_core = abs(u) < 0.42
            is_gold = (rng.random() < 0.12) and (y_row > 96)
            col = LAMP_GOLD if is_gold else (GLOW_HI if (is_core and rng.random() < 0.52) else GLOW_MID)
            for k in range(dlen):
                gx = dx0 + k
                if 0 <= gx < W and not fg_protect[y_row, gx] and not moon_glint_bg[y_row, gx]:
                    canvas[y_row, gx] = col
                    if is_gold and k == 0 and y_row > 128:
                        canvas[y_row, gx] = LAMP_CORE

    eddy_wobble = 0.16 * np.sin(yy * 0.55) + 0.12 * np.cos(xx * 0.14)
    jetty_eddy = sea_only & (np.hypot((xx - 186.0) / 48.0, (yy - 147.0) / 18.0) + eddy_wobble < 1.0) & (yy >= 133)
    blend_flat(canvas, jetty_eddy, GLOW_DARK, 0.28, protect=fg_protect)
    for y_row in range(135, 175, 3):
        for _ in range(4):
            gx0 = int(rng.integers(140, 212))
            glen = int(rng.integers(2, 6))
            col = GLOW_HI if rng.random() < 0.38 else GLOW_MID
            for k in range(glen):
                gx = gx0 + k
                if 0 <= gx < W and not fg_protect[y_row, gx]:
                    if math.hypot((gx - 186) / 48.0, (y_row - 147) / 18.0) < 1.0:
                        canvas[y_row, gx] = col


# =============================================================================
# DIVING FOAM RING & UNDERWATER GLOW POOL
# =============================================================================
def draw_underwater_dive_glow(canvas, frame_idx, water_y, fg_protect):
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    below = (yy >= water_y[None, :] - 8.0) & (~fg_protect)

    cx = 258.0
    cy = 148.0 + frame_idx * 2.5
    rx = 66.0 + frame_idx * 4.5
    ry = 22.0 + frame_idx * 2.0
    wob = 0.08 * np.sin(yy * 0.45 + xx * 0.07)
    d = np.hypot((xx - cx) / rx, (yy - cy) / ry) + wob

    alpha_scale = [1.0, 0.88, 0.78][frame_idx]
    blend_flat(canvas, below & (d < 1.05), GLOW_ABYSS, 0.48 * alpha_scale, protect=fg_protect)
    blend_flat(canvas, below & (d < 0.78), GLOW_DEEP,  0.46 * alpha_scale, protect=fg_protect)
    blend_flat(canvas, below & (d < 0.52), GLOW_DARK,  0.40 * alpha_scale, protect=fg_protect)

    # Submerged descending whale shadow beneath the foam ring
    if frame_idx == 0:
        sub_m = ell_mask(258, 152, 46, 15, rot=0.04) & (yy >= water_y[None, :] - 2) & (~fg_protect)
        blend_flat(canvas, sub_m, SUB_INDIGO, 0.62, protect=fg_protect)
        blend_flat(canvas, sub_m & (yy < water_y[None, :] + 7), SUB_TEAL, 0.34, protect=fg_protect)
    elif frame_idx == 1:
        sub_m = ell_mask(260, 157, 34, 14, rot=0.02) & (yy >= water_y[None, :]) & (~fg_protect)
        blend_flat(canvas, sub_m, SUB_INDIGO, 0.50, protect=fg_protect)
    else:
        sub_fluke = poly_mask([
            (220, 138), (288, 136), (276, 160), (260, 171), (245, 171), (229, 158)
        ]) & (yy >= water_y[None, :]) & (~fg_protect)
        blend_flat(canvas, sub_fluke, SUB_INDIGO, 0.56, protect=fg_protect)
        blend_flat(canvas, sub_fluke & (yy < water_y[None, :] + 10), SUB_FIN_MID, 0.30, protect=fg_protect)

    for y_row in range(148, 173, 2):
        for x_col in range(202, 314):
            if fg_protect[y_row, x_col]:
                continue
            if math.hypot((x_col - cx) / (rx * 0.82), (y_row - cy) / (ry * 0.85)) > 1.0:
                continue
            w = math.sin(x_col * 0.21 + y_row * 0.72 + frame_idx * 1.1) + 0.5 * math.cos(x_col * 0.09 - y_row * 0.4)
            if w > 1.18:
                canvas[y_row, x_col] = GLOW_HI if y_row < 159 else GLOW_MID


def draw_foam_ring(canvas, frame_idx, fg_protect, front=True):
    """
    Organic, frothy wave-broken elliptical foam ring marking where Lentera Laut's back went under.
    Built from broken horizontal foam tufts & cyan surf patches (matching whale-3-back.png),
    never a hard single-stroke vector oval.
    """
    cx = 257.0
    cy = 144.5 + frame_idx * 1.0
    rx = [48.0, 53.0, 58.0][frame_idx]
    ry = [9.5,  11.0, 12.5][frame_idx]

    # Sample horizontal frothy wave-tuft arcs around the ring perimeter
    tuft_specs = [
        # (rx_scale, ry_scale, n_tufts, bright)
        (1.00, 1.00, 26, True),
        (0.76, 0.74, 18, False),
    ]
    for scx, scy, n_t, is_main in tuft_specs:
        r_x = rx * scx
        r_y = ry * scy
        for idx in range(n_t):
            a = 2.0 * math.pi * (idx + 0.25 * math.sin(idx * 2.1 + frame_idx)) / n_t
            sa = math.sin(a)
            if front and sa < -0.02:
                continue
            if (not front) and sa >= -0.02:
                continue
            # Skip occasional tufts for organic dark-water wave gaps
            if (not is_main) and (idx % 3 == 1):
                continue
            if is_main and (not front) and (idx % 4 == 2):
                continue

            px0 = cx + math.cos(a) * r_x
            py0 = cy + sa * r_y + 0.6 * math.sin(a * 7.0 + frame_idx)
            # Horizontal wave-tuft half-length (foreshortened on left/right sides of ellipse!)
            half_len = int(round((2.4 + 3.2 * abs(sa)) * (1.05 if is_main else 0.80)))
            thick = 2 if (front and is_main and sa > 0.25) else 1

            for dx in range(-half_len, half_len + 1):
                gx = int(round(px0 + dx))
                if not (194 <= gx < W):
                    continue
                # Slight natural curve of the tuft along the ring tangent
                u = dx / max(1.0, float(half_len))
                gy = int(round(py0 - (1.0 - u * u) * (0.7 if front else 0.3)))
                if not (126 <= gy < H - 1) or fg_protect[gy, gx]:
                    continue

                is_end = abs(dx) == half_len
                if front:
                    if is_end:
                        canvas[gy, gx] = FOAM_MID if is_main else FOAM_SHADE
                    else:
                        canvas[gy, gx] = FOAM_HI if (is_main and (abs(dx) < half_len - 1)) else FOAM_MID
                    if thick >= 2 and gy + 1 < H and not fg_protect[gy + 1, gx]:
                        canvas[gy + 1, gx] = FOAM_CYAN if ((gx + gy) % 3 != 0) else FOAM_SHADE
                    if is_main and sa > 0.55 and abs(dx) < half_len and gy + 2 < H and not fg_protect[gy + 2, gx]:
                        if (gx + frame_idx) % 2 == 0:
                            canvas[gy + 2, gx] = GLOW_MID if (gx % 4 == 0) else FOAM_SHADE
                else:
                    canvas[gy, gx] = FOAM_MID if (is_main and not is_end) else FOAM_SHADE
                    if is_main and not is_end and gy + 1 < H and not fg_protect[gy + 1, gx] and (gx % 2 == 0):
                        canvas[gy + 1, gx] = FOAM_CYAN if (gx % 4 == 0) else GLOW_DARK


# =============================================================================
# MONUMENTAL SCALLOPED WHALE TAIL FLUKE BUILDER
# =============================================================================
def build_fluke_geometry(frame_idx):
    """
    Smooth, organic, gracefully curving humpback/baleen whale tail silhouette.
      - Frame 0: Fluke HALF OUT (lower blades & wrist still emerging through churning surf!)
      - Frame 1: Fluke FULLY RAISED on a sweeping, tapering curved tail stock, FRAMING THE MOON!
      - Frame 2: Fluke SLIDING DOWN, MOSTLY UNDER, peeking clearly out of the big splash!
    """
    if frame_idx == 0:
        # Frame 0: HALF OUT — lower half of blades still submerged in the rolling dive ring!
        # Clean breathing room from the jetty lantern on the left!
        upper_left = [
            (213, 95),   # left wingtip breaking clear
            (220, 100),
            (227, 102),  # scallop 1
            (234, 106),
            (242, 108),  # scallop 2
            (249, 111),
            (253, 113),
            (256, 116),  # deep median V-notch
        ]
        upper_right = [
            (256, 116),  # median V-notch
            (260, 111),
            (267, 108),  # scallop 1
            (276, 104),
            (284, 99),   # scallop 2
            (292, 94),
            (300, 88),   # right wingtip breaking clear
        ]
        lower_right = [
            (300, 88),
            (296, 104),
            (288, 120),
            (279, 134),
            (274, 146),
        ]
        lower_left = [
            (239, 146),
            (234, 134),
            (225, 121),
            (217, 109),
            (213, 95),
        ]
        keel_curve = [(257, 145), (257, 130), (256, 118)]
        rib_curves = [
            [(252, 136), (238, 123), (225, 110), (217, 100)],
            [(261, 136), (275, 121), (288, 107), (296, 95)],
        ]
        photophores = [
            (228, 113, 1.4, 1.0,  0.42, True),
            (239, 122, 1.7, 1.2,  0.32, True),
            (248, 129, 1.4, 1.0,  0.20, True),
            (267, 127, 1.5, 1.1, -0.22, True),
            (278, 118, 1.7, 1.2, -0.34, True),
            (289, 107, 1.4, 1.0, -0.44, True),
            (234, 128, 0.9, 0.7,  0.35, False),
            (281, 126, 0.9, 0.7, -0.35, False),
        ]
        barnacles = [(217, 102), (295, 94)]
        wl_y_base = 143.5

    elif frame_idx == 1:
        # Frame 1: HERO PEAK — Fully raised on a GRACEFULLY ARCHING, TAPERING tail stock,
        # its huge crescent fluke FRAMING THE FULL MOON at (250, 22)!
        # Tail stock curves organically from broad muscular base (247..275 at y=144)
        # sweeping gently left-upward to slender wrist (246..258 at y=74)!
        upper_left = [
            (199, 25),   # sweeping left wingtip framing left of moon!
            (208, 32),
            (216, 34),   # humpback scallop 1
            (225, 39),
            (233, 41),   # humpback scallop 2
            (241, 45),
            (246, 46),
            (251, 51),   # deep median V-notch directly cradling moon (250, 22)!
        ]
        upper_right = [
            (251, 51),
            (256, 45),
            (263, 42),
            (271, 38),   # humpback scallop 1
            (280, 35),
            (288, 30),   # humpback scallop 2
            (295, 26),
            (303, 19),   # sweeping right wingtip framing right of moon!
        ]
        lower_right = [
            (303, 19),
            (298, 37),
            (287, 54),
            (274, 67),
            (260, 76),   # slender sculpted right wrist
            (261, 93),   # graceful S-curve sweep of muscular tail stock!
            (266, 114),
            (274, 134),
            (279, 146),  # broad powerful lower back plunging into dive ring!
        ]
        lower_left = [
            (246, 146),  # curved left edge of plunging tail stock
            (248, 128),
            (248, 108),
            (247, 89),
            (246, 76),   # slender sculpted left wrist
            (232, 68),
            (218, 55),
            (207, 41),
            (199, 25),
        ]
        keel_curve = [(261, 144), (257, 120), (254, 96), (253, 74), (251, 52)]
        rib_curves = [
            [(250, 72), (234, 60), (218, 46), (205, 32)],
            [(247, 64), (235, 53), (224, 43)],
            [(256, 72), (271, 58), (286, 44), (298, 28)],
            [(259, 64), (271, 51), (282, 40)],
        ]
        # Restrained, magical constellation of lantern photophores on the shadowed underside!
        photophores = [
            # Left lobe underside
            (220, 46, 1.5, 1.1,  0.45, True),
            (233, 56, 1.8, 1.3,  0.36, True),
            (244, 63, 1.5, 1.1,  0.22, True),
            (226, 58, 0.9, 0.7,  0.40, False),
            # Right lobe underside
            (262, 62, 1.6, 1.2, -0.22, True),
            (274, 53, 1.9, 1.4, -0.36, True),
            (287, 41, 1.5, 1.1, -0.45, True),
            (279, 59, 0.9, 0.7, -0.35, False),
            # Just 2 subtle photophores along the curved upper peduncle (no stiff vertical column!)
            (254, 86,  1.5, 1.1,  0.08, True),
            (259, 114, 1.3, 1.0,  0.16, False),
        ]
        barnacles = [(205, 32), (298, 26), (253, 74)]
        wl_y_base = 143.5

    else:
        # Frame 2: SLIDING DOWN, MOSTLY UNDER — only the upper scalloped crescent
        # and sweeping moonlit tips remain above the dramatic splash!
        # Tips clearly readable at (216, 102) and (290, 97), notch dipping at (253, 121).
        upper_left = [
            (216, 102),
            (223, 108),
            (229, 109),
            (236, 114),
            (243, 115),
            (248, 118),
            (253, 122),
        ]
        upper_right = [
            (253, 122),
            (258, 117),
            (264, 114),
            (271, 111),
            (278, 107),
            (284, 103),
            (290, 97),
        ]
        lower_right = [
            (290, 97),
            (287, 114),
            (281, 129),
            (275, 143),
        ]
        lower_left = [
            (232, 143),
            (225, 129),
            (219, 116),
            (216, 102),
        ]
        keel_curve = [(253, 140), (253, 130), (253, 123)]
        rib_curves = [
            [(244, 135), (233, 123), (221, 109)],
            [(262, 135), (273, 122), (285, 105)],
        ]
        photophores = [
            (231, 120, 1.4, 1.0,  0.42, True),
            (241, 128, 1.5, 1.1,  0.30, True),
            (265, 127, 1.5, 1.1, -0.30, True),
            (276, 117, 1.4, 1.0, -0.42, True),
        ]
        barnacles = [(220, 108), (286, 103)]
        wl_y_base = 140.5

    ul = catmull_rom(upper_left, steps=10)
    ur = catmull_rom(upper_right, steps=10)
    lr = catmull_rom(lower_right, steps=10)
    ll = catmull_rom(lower_left, steps=10)
    poly = ul + ur[1:] + lr[1:] + ll[1:]

    return {
        "poly": poly,
        "upper": ul + ur[1:],
        "lower_l": ll,
        "lower_r": lr,
        "keel": catmull_rom(keel_curve, steps=10),
        "ribs": [catmull_rom(r, steps=8) for r in rib_curves],
        "photophores": photophores,
        "barnacles": barnacles,
        "wl_y_base": wl_y_base,
    }


def move_geometry(geom, xform):
    """The fluke geometry with every point mapped by xform((x, y)) -> (x, y), to pose it between the baked frames."""
    pts = lambda ps: [xform(p) for p in ps]
    out = dict(geom)
    for k in ("poly", "upper", "lower_l", "lower_r", "keel"):
        out[k] = pts(geom[k])
    out["ribs"] = [pts(r) for r in geom["ribs"]]
    out["photophores"] = [(*xform((c[0], c[1])), *c[2:]) for c in geom["photophores"]]
    out["barnacles"] = [tuple(int(round(v)) for v in xform(b)) for b in geom["barnacles"]]
    return out


def draw_fluke(canvas, frame_idx, water_y, fg_protect, xform=None):
    """Draw the silhouetted whale fluke with crisp silver moon rim, sculptural indigo & photophores.
    xform, if given, maps each geometry point to pose the fluke (it is repainted, not warped)."""
    geom = build_fluke_geometry(frame_idx)
    if xform is not None:
        geom = move_geometry(geom, xform)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)

    raw_mask = poly_mask(geom["poly"])
    fluke_mask = raw_mask & (yy < water_y[None, :] + 1.0) & (~fg_protect)
    if not fluke_mask.any():
        return fluke_mask, geom

    upper_arr = np.array(geom["upper"], dtype=np.float32)
    keel_arr  = np.array(geom["keel"], dtype=np.float32)
    MX, MY = 250.0, 22.0

    top_rim_1  = fluke_mask & (~np.roll(fluke_mask, 1, axis=0))
    top_rim_2  = fluke_mask & (~np.roll(fluke_mask, 2, axis=0))
    left_edge  = fluke_mask & (~np.roll(fluke_mask, 1, axis=1))
    right_edge = fluke_mask & (~np.roll(fluke_mask, -1, axis=1))

    fy, fx = np.nonzero(fluke_mask)
    for y_i, x_i in zip(fy, fx):
        du2 = (upper_arr[:, 0] - x_i) ** 2 + (upper_arr[:, 1] - y_i) ** 2
        d_up = math.sqrt(float(du2.min()))

        dk2 = (keel_arr[:, 0] - x_i) ** 2 + (keel_arr[:, 1] - y_i) ** 2
        d_keel = math.sqrt(float(dk2.min()))

        # Silhouetted deep velvety pelagic indigo underside with subtle sculpted muscular relief
        if d_keel < 3.5 and y_i > upper_arr[len(upper_arr) // 2, 1] + 6:
            col = WHALE_MID if (x_i > keel_arr[0, 0] - 4 and d_keel < 2.2) else WHALE_DARK
        elif d_keel < 8.0 and y_i > upper_arr[len(upper_arr) // 2, 1] + 12:
            col = WHALE_DARK
        elif d_up < 5.5:
            col = WHALE_DARK
        elif d_up < 13.0:
            col = WHALE_DEEP
        else:
            col = WHALE_ABYSS

        # Subtle organic ventral mottling on the lower-mid fluke lobes
        if 5.5 < d_up < 18.0 and d_keel > 6.5 and y_i < water_y[x_i] - 5:
            marble = math.sin(x_i * 0.14 + y_i * 0.10) * math.cos(x_i * 0.08 - y_i * 0.16)
            if marble > 0.56 and col == WHALE_DEEP:
                col = WHALE_DARK
            elif marble < -0.58 and col == WHALE_DEEP:
                col = WHALE_ABYSS

        # Blazing backlit silver moon rim along upper scalloped crest, notch & outer wing curves
        is_rim_1 = bool(top_rim_1[y_i, x_i]) or (d_up < 1.30)
        is_rim_2 = bool(top_rim_2[y_i, x_i]) or (d_up < 2.45)
        side_rim = (bool(left_edge[y_i, x_i]) and x_i < 248) or (bool(right_edge[y_i, x_i]) and x_i > 255)

        if is_rim_1 and d_up < 3.0:
            dm = math.hypot(x_i - MX, y_i - MY)
            col = WHALE_SPEC if (dm < 66.0 or frame_idx == 1) else WHALE_RIM
        elif is_rim_2 and d_up < 3.6:
            col = WHALE_RIM if d_up < 2.1 else WHALE_HI
        elif d_up < 4.7:
            col = WHALE_LIGHT
        elif side_rim and y_i < water_y[x_i] - 3:
            # Crisp thin moon-silver backlight grazing the curved outer edges & peduncle silhouette
            if d_up < 20.0:
                col = WHALE_RIM
            elif x_i > 255:
                col = WHALE_HI
            else:
                col = WHALE_LIGHT

        canvas[y_i, x_i] = col

    # Subtle sculpted ventral ribs & curved keel ridge
    for rc in geom["ribs"]:
        draw_polyline(canvas, [(x, y + 1) for x, y in rc], WHALE_ABYSS, clip_mask=fluke_mask, protect=fg_protect)
        draw_polyline(canvas, rc, WHALE_DARK, clip_mask=fluke_mask, protect=fg_protect)

    draw_polyline(canvas, [(x - 1, y) for x, y in geom["keel"]], WHALE_ABYSS, clip_mask=fluke_mask, protect=fg_protect)
    draw_polyline(canvas, geom["keel"], WHALE_MID, clip_mask=fluke_mask, protect=fg_protect)

    for bx, by in geom["barnacles"]:
        draw_barnacle(canvas, bx, by, clip_mask=fluke_mask, protect=fg_protect)

    # Few luminous lantern photophores glowing on its shadowed underside
    for cx_l, cy_l, rx_l, ry_l, rot_l, is_w in geom["photophores"]:
        draw_lantern_photophore(canvas, cx_l, cy_l, rx_l, ry_l, rot_l, fluke_mask,
                                protect=fg_protect, warm=is_w)

    # Crisp 1px #2a1b22 INK outline ONLY on air silhouette (ZERO ink along waterline!)
    fluke_ink = outer_edge(fluke_mask) & (yy < water_y[None, :] - 0.5) & (~fg_protect)
    canvas[fluke_ink] = INK

    return fluke_mask, geom


# =============================================================================
# ORGANIC TAPERED WATER SHEETS POURING OFF THE FLUKE'S TRAILING EDGES
# =============================================================================
def draw_pouring_water_sheets(canvas, frame_idx, fluke_mask, water_y, fg_protect):
    """
    Organic, glistening tapered sheets & curtains of water pouring off the fluke's
    trailing edges and wingtips — curving naturally with momentum and breaking into
    delicate moonlit silver & cyan droplets (NOT rigid vertical jail-bar lines!).
    """
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)

    def draw_tapered_sheet(pts, w_top, w_bot, cyan_tint=False):
        """Draw a tapered organic curved sheet of pouring water with ragged broken lower edge."""
        curve = catmull_rom(pts, steps=8)
        n = len(curve)
        for i, (px, py) in enumerate(curve):
            t = i / max(1, n - 1)
            xi, yi = int(round(px)), int(round(py))
            if not (0 <= xi < W and 0 <= yi < H) or yi >= water_y[xi]:
                continue
            w = w_top * (1.0 - t) + w_bot * t
            hw = max(0, int(round(w * 0.5)))
            # Break naturally into falling droplets in the lower 35% of the sheet
            if t > 0.62:
                if (i + int(pts[0][0])) % 3 == 0:
                    continue
                if t > 0.82 and (i + int(pts[0][0])) % 2 == 0:
                    continue
            for dx in range(-hw, hw + 1):
                gx = xi + dx
                if not (0 <= gx < W) or fg_protect[yi, gx]:
                    continue
                edge_dist = abs(dx) / max(1.0, float(hw) + 0.2)
                if t < 0.20:
                    col = SPOUT_WARM if (dx >= 0 and not cyan_tint) else FOAM_HI
                elif t < 0.50:
                    if cyan_tint and edge_dist > 0.4:
                        col = DRIP_CYAN
                    else:
                        col = DRIP_HI if edge_dist < 0.55 else DRIP_MID
                else:
                    col = DRIP_CYAN if (cyan_tint and (i % 2 == 0)) else (DRIP_HI if dx == 0 else SPOUT_SHADOW)
                canvas[yi, gx] = col

    if frame_idx == 0:
        # Frame 0: Heavy curving sheets dragging upward & streaming off the emerging fluke edges
        sheets = [
            ([(214, 102), (212, 115), (211, 128), (211, 140)], 2.8, 0.8, False),
            ([(219, 112), (218, 124), (218, 138)],             2.2, 0.8, True),
            ([(227, 122), (226, 132), (226, 141)],             2.0, 1.0, False),
            ([(235, 132), (235, 139), (235, 143)],             1.8, 0.8, True),
            ([(279, 131), (280, 138), (280, 143)],             1.8, 0.8, True),
            ([(287, 119), (288, 130), (289, 141)],             2.4, 0.9, False),
            ([(295, 105), (297, 120), (298, 138)],             2.6, 0.8, True),
            ([(300, 92),  (302, 108), (303, 125), (303, 139)], 2.4, 0.6, False),
        ]
        for pts, wt, wb, cy in sheets:
            draw_tapered_sheet(pts, wt, wb, cyan_tint=cy)

        for sx, sy, col in [
            (210, 98, SPOUT_HI), (209, 106, DRIP_MID), (210, 118, DRIP_CYAN),
            (303, 86, SPOUT_WARM), (305, 94, SPOUT_HI), (305, 105, DRIP_MID),
        ]:
            put(canvas, sx, sy, col, fg_protect)

    elif frame_idx == 1:
        # Frame 1: GRACEFUL, ORGANIC CASCADING WATER SHEETS pouring off the raised fluke edges!
        # Crisp flat tapered ribbons of varying lengths dissolving into falling silver & cyan drops
        # (NO artificial mesh checkerboard!).
        sheets = [
            # Left wingtip & trailing margin — staggered organic waterfalls!
            ([(200, 28), (198, 46), (198, 66), (199, 88)],             2.6, 0.5, False),
            ([(204, 35), (203, 52), (203, 72)],                        2.0, 0.4, True),
            ([(208, 41), (207, 60), (208, 84), (209, 106)],            3.0, 0.6, False),
            ([(213, 49), (213, 66), (214, 86)],                        2.2, 0.5, True),
            ([(217, 54), (217, 74), (218, 98), (219, 122)],            2.8, 0.5, False),
            ([(223, 60), (223, 78), (224, 98)],                        2.0, 0.5, True),
            ([(229, 65), (229, 85), (230, 108)],                       2.6, 0.5, False),
            ([(235, 70), (236, 86), (236, 104)],                       2.0, 0.4, True),
            ([(241, 73), (242, 92), (242, 114)],                       2.2, 0.4, False),
            # Right wingtip & trailing margin — staggered organic waterfalls!
            ([(263, 73), (263, 91), (263, 112)],                       2.2, 0.4, False),
            ([(269, 69), (270, 86), (270, 104)],                       2.0, 0.4, True),
            ([(274, 65), (275, 85), (276, 109)],                       2.6, 0.5, False),
            ([(280, 59), (281, 77), (282, 97)],                        2.0, 0.5, True),
            ([(286, 52), (287, 73), (288, 98), (288, 122)],            2.8, 0.5, False),
            ([(291, 45), (292, 64), (293, 86)],                        2.2, 0.5, True),
            ([(296, 37), (297, 57), (298, 82), (299, 106)],            3.0, 0.6, False),
            ([(300, 30), (301, 49), (302, 70)],                        2.0, 0.4, True),
            ([(303, 22), (305, 42), (306, 65), (306, 88)],             2.4, 0.5, False),
        ]
        for pts, wt, wb, cy in sheets:
            draw_tapered_sheet(pts, wt, wb, cyan_tint=cy)

        # Delicate falling droplets continuing down into the foam ring below the tapered sheets
        droplets = [
            (199, 96, DRIP_HI), (200, 108, DRIP_MID), (204, 82, DRIP_CYAN), (209, 114, DRIP_HI),
            (209, 125, DRIP_CYAN), (214, 96, DRIP_MID), (219, 129, FOAM_HI), (224, 108, DRIP_CYAN),
            (230, 116, DRIP_HI), (231, 128, DRIP_MID), (237, 115, DRIP_CYAN), (242, 122, FOAM_MID),
            (263, 120, DRIP_CYAN), (270, 114, DRIP_MID), (276, 118, DRIP_HI), (277, 129, DRIP_CYAN),
            (283, 108, DRIP_MID), (288, 129, FOAM_HI), (293, 96, DRIP_CYAN), (299, 115, DRIP_HI),
            (299, 126, FOAM_MID), (303, 81, DRIP_MID), (306, 97, SPOUT_WARM), (307, 109, DRIP_MID),
        ]
        for dx, dy, col in droplets:
            put(canvas, dx, dy, col, fg_protect)
            if dy < 126 and (dx + dy) % 2 == 0:
                put(canvas, dx, dy + 1, SPOUT_SHADOW, fg_protect)

    else:
        # Frame 2: Short thick water ribbons pouring off the plunging tips straight into the splash
        sheets = [
            ([(216, 107), (215, 118), (214, 130)], 2.2, 0.8, False),
            ([(222, 116), (221, 126), (221, 135)], 1.8, 0.8, True),
            ([(285, 114), (286, 124), (287, 134)], 1.8, 0.8, True),
            ([(290, 102), (292, 114), (293, 128)], 2.2, 0.8, False),
        ]
        for pts, wt, wb, cy in sheets:
            draw_tapered_sheet(pts, wt, wb, cyan_tint=cy)


# =============================================================================
# COLLAR SURF & FRAME 2 ORGANIC BILLOWING BIG SPLASH!
# =============================================================================
def draw_collar_surf(canvas, frame_idx, water_y, fg_protect):
    """Rolling moonlit & cyan-lit collar foam hugging the tail entry."""
    if frame_idx == 0:
        x_lo, x_hi = 212, 294
        peak_xs = [(224, 2.2), (242, 3.0), (255, 2.8), (268, 3.0), (284, 2.2)]
    elif frame_idx == 1:
        x_lo, x_hi = 236, 286
        peak_xs = [(248, 2.4), (262, 2.8), (276, 2.4)]
    else:
        x_lo, x_hi = 208, 304
        peak_xs = [(218, 3.4), (235, 4.4), (253, 5.2), (272, 4.4), (288, 3.4)]

    for x_i in range(x_lo, x_hi + 1):
        wl = float(water_y[x_i])
        u = (x_i - 0.5 * (x_lo + x_hi)) / (0.5 * (x_hi - x_lo))
        env = max(0.0, 1.0 - u * u) ** 0.55
        boost = sum(amp * math.exp(-((x_i - px) / 8.5) ** 2) for px, amp in peak_xs)
        chop = 0.85 * math.sin(x_i * 0.42 + frame_idx) + 0.55 * math.cos(x_i * 0.81)
        crest_h = (1.3 + boost + 0.7 * chop) * env
        bot_h   = (2.1 + 0.45 * boost + 0.5 * math.sin(x_i * 0.31)) * env

        y0 = max(0, int(round(wl - crest_h)))
        y1 = min(H - 1, int(round(wl + bot_h)))
        for y_i in range(y0, y1 + 1):
            if fg_protect[y_i, x_i]:
                continue
            d = y_i - (wl - crest_h)
            if d < 1.3:
                canvas[y_i, x_i] = FOAM_HI
            elif d < 2.5:
                canvas[y_i, x_i] = FOAM_MID
            elif d < 3.8:
                canvas[y_i, x_i] = FOAM_CYAN if ((x_i + y_i) % 3 != 0) else FOAM_SHADE
            else:
                if (x_i + y_i * 3) % 4 < 2:
                    canvas[y_i, x_i] = GLOW_MID if ((x_i // 2) % 2 == 0) else FOAM_SHADE

    if frame_idx == 0:
        dots = [
            (215, 136, FOAM_HI), (225, 135, FOAM_CYAN), (236, 134, FOAM_HI),
            (246, 133, SPOUT_WARM), (266, 134, FOAM_HI), (277, 135, FOAM_CYAN),
            (287, 136, FOAM_MID),
        ]
        for sx, sy, col in dots:
            put(canvas, sx, sy, col, fg_protect)
    elif frame_idx == 1:
        dots = [
            (240, 138, FOAM_HI), (249, 136, FOAM_CYAN), (274, 136, FOAM_HI),
            (282, 138, FOAM_MID),
        ]
        for sx, sy, col in dots:
            put(canvas, sx, sy, col, fg_protect)


def draw_big_splash(canvas, water_y, fg_protect, front=True):
    """
    Frame 2 organic billowing pixel-art splash!
    Split into:
      - back plumes (front=False): towering aerated spray clouds erupting BEHIND the sinking fluke
        so the dark moonlit fluke tips & scallops read cleanly against the bright splash!
      - front plumes (front=True): churning white-and-cyan surf crest & arcing spray curtains
        breaking IN FRONT of the fluke's submerged lower half!
    """
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)

    if not front:
        # Back splash plumes: billowing frothy spray columns rising behind the sinking fluke
        # (kept strictly >= x=214 so it leaves crisp breathing room from the jetty lantern!)
        back_blobs = [
            # Left arcing plume sweeping out-left from x=228 up to (215, 93)
            (228, 132, 8.5, 10), (224, 121, 7.5, 9), (220, 111, 5.5, 8), (217, 102, 4.2, 6), (215, 95, 2.8, 4.5),
            # Left-center boiling column
            (241, 132, 9.5, 11), (238, 120, 8, 9), (235, 109, 6, 7), (233, 101, 4.0, 5),
            # Center high spray burst behind the sinking notch!
            (254, 132, 11, 12), (254, 119, 9, 10), (254, 107, 7, 8), (255, 98, 4.8, 6), (255, 91, 3.0, 4),
            # Right-center boiling column
            (268, 131, 10, 11), (271, 118, 8, 9), (274, 107, 6, 7), (276, 99, 4.0, 5),
            # Right sweeping plume arcing high toward the moon!
            (283, 130, 9, 10), (289, 118, 8, 9), (294, 106, 6, 8), (298, 96, 4.5, 6), (301, 88, 3.0, 4.5),
        ]
        m = np.zeros((H, W), dtype=bool)
        for bx, by, rx, ry in back_blobs:
            m |= ell_mask(bx, by, rx, ry)
        m &= (yy <= water_y[None, :] + 1.0) & (~fg_protect)

        # Aerate upper plume edges with crisp pixel gaps so it reads as airy flying spray, NOT a flat wall!
        aero_cut = (yy < 118) & (((xx.astype(int) * 5 + yy.astype(int) * 3) % 7) == 0) & (~ndimage.binary_erosion(m, iterations=2))
        m &= ~aero_cut

        top_1 = m & (~np.roll(m, 1, axis=0))
        r_ed  = m & (~np.roll(m, -1, axis=1))
        sy, sx = np.nonzero(m)
        for y_i, x_i in zip(sy, sx):
            h = float(water_y[x_i]) - y_i
            if top_1[y_i, x_i] or (r_ed[y_i, x_i] and h > 16):
                col = SPOUT_WARM if (x_i >= 248 or h > 28) else SPOUT_HI
            elif h > 22:
                col = SPOUT_LIGHT
            elif h > 12:
                col = SPOUT_MID if ((x_i + y_i) % 3 == 0) else FOAM_MID
            else:
                col = FOAM_MID if ((x_i + y_i) % 2 == 0) else FOAM_SHADE
            canvas[y_i, x_i] = col
    else:
        # Front churning wave-splash bursting across the fluke's lower half (y=118..141)
        # leaving the dark scalloped upper fluke blades (y=98..122) boldly readable!
        front_blobs = [
            (218, 138, 8, 6), (229, 135, 9, 8), (233, 127, 6, 6),
            (243, 136, 9, 8), (253, 134, 11, 9), (254, 125, 7, 6),
            (265, 136, 9, 8), (275, 135, 9, 8), (279, 126, 5.5, 5.5),
            (289, 137, 8, 6),
        ]
        m = np.zeros((H, W), dtype=bool)
        for bx, by, rx, ry in front_blobs:
            m |= ell_mask(bx, by, rx, ry)
        m &= (yy <= water_y[None, :] + 2.0) & (~fg_protect)
        aero_cut = (yy < 130) & (((xx.astype(int) * 3 + yy.astype(int) * 7) % 6) == 0) & (~ndimage.binary_erosion(m))
        m &= ~aero_cut

        top_1 = m & (~np.roll(m, 1, axis=0))
        top_2 = m & (~np.roll(m, 2, axis=0))
        sy, sx = np.nonzero(m)
        for y_i, x_i in zip(sy, sx):
            h = float(water_y[x_i]) - y_i
            if top_1[y_i, x_i]:
                col = SPOUT_WARM if x_i >= 248 else FOAM_HI
            elif top_2[y_i, x_i]:
                col = FOAM_HI
            elif h > 9:
                col = FOAM_MID if ((x_i + y_i) % 3 != 0) else FOAM_HI
            elif h > 4:
                col = FOAM_CYAN if ((x_i + y_i) % 2 == 0) else FOAM_MID
            else:
                col = FOAM_CYAN if ((x_i * 2 + y_i) % 3 != 0) else FOAM_SHADE
            canvas[y_i, x_i] = col

        # Crisp ballistic arcs of flying moonlit & cyan droplets radiating outward!
        arc_specs = [
            (212, 96,  -1.4, -2.0, 8, False),
            (221, 102, -1.2, -2.4, 8, True),
            (233, 100, -0.7, -2.6, 8, False),
            (246, 96,  -0.3, -2.7, 7, True),
            (255, 90,   0.1, -2.7, 7, False),
            (267, 96,   0.6, -2.6, 8, True),
            (281, 98,   1.2, -2.4, 8, False),
            (295, 90,   1.6, -2.1, 8, False),
            (301, 96,   1.5, -1.5, 7, True),
        ]
        for x0, y0, vx, vy, n_st, is_c in arc_specs:
            for k in range(1, n_st + 1):
                t = k * 1.15
                px = int(round(x0 + vx * t))
                py = int(round(y0 + vy * t + 0.25 * t * t))
                if not (204 <= px < W - 1 and 54 <= py < H - 1):
                    continue
                if fg_protect[py, px]:
                    continue
                if k % 2 == 1 or k <= 3:
                    col = SPOUT_WARM if (px >= 250 and k <= 4) else (DRIP_CYAN if is_c else FOAM_HI)
                    put(canvas, px, py, col, fg_protect)
                    if k <= 3:
                        put(canvas, px, py + 1, FOAM_MID if not is_c else GLOW_MID, fg_protect)


# =============================================================================
# SURFACE RIPPLES AROUND THE DIVE SITE
# =============================================================================
def draw_surface_ripples(canvas, frame_idx, fg_protect):
    shift = frame_idx * 2
    ripples = [
        (198, 153, 9,  FOAM_MID),   (214, 156, 12, FOAM_CYAN),  (234, 158, 13, FOAM_MID),
        (254, 159, 14, FOAM_CYAN),  (276, 157, 12, FOAM_MID),   (296, 154, 11, FOAM_CYAN),
        (192, 160, 8,  FOAM_SHADE), (210, 163, 11, GLOW_MID),   (232, 165, 13, FOAM_SHADE),
        (256, 166, 13, GLOW_MID),   (280, 164, 11, FOAM_SHADE), (300, 161, 10, GLOW_MID),
        (218, 171, 9,  GLOW_DARK),  (242, 172, 12, GLOW_MID),   (268, 172, 11, GLOW_DARK),
        (292, 170, 10, GLOW_MID),
    ]
    for rx0, ry0, rlen, rcol in ripples:
        ry_use = ry0 + (1 if (frame_idx == 2 and ry0 < 168) else 0)
        rx_use = rx0 + (shift if rx0 > 255 else -shift)
        for k in range(rlen):
            gx = rx_use + k
            if 0 <= gx < W and 0 <= ry_use < H and not fg_protect[ry_use, gx]:
                if k == 0 or k == rlen - 1:
                    put(canvas, gx, ry_use, FOAM_SHADE if rcol == FOAM_MID else GLOW_DARK, fg_protect)
                else:
                    canvas[ry_use, gx] = rcol


# =============================================================================
# RENDER SINGLE FRAME & CONTACT SHEET
# =============================================================================
def render_frame(bg, fg_protect, frame_idx):
    canvas = bg.copy()

    base_wl = [143.5, 143.5, 140.5][frame_idx]
    wl_xs = [0, 195, 215, 238, 255, 274, 295, 320]
    wl_ys = [base_wl, base_wl, base_wl + 0.5, base_wl + 1.2, base_wl + 1.5, base_wl + 1.0, base_wl + 0.2, base_wl]
    water_y = np.interp(np.arange(W, dtype=np.float32), wl_xs, wl_ys)

    # 1. Plankton road still glowing toward the jetty
    draw_plankton_road(canvas, bg, fg_protect)

    # 2. Underwater bioluminescent glow pool & descending whale shadow
    draw_underwater_dive_glow(canvas, frame_idx, water_y, fg_protect)

    # 3. Back half of the foam ring where Lentera Laut's back went under
    draw_foam_ring(canvas, frame_idx, fg_protect, front=False)

    # 3b. Frame 2 back spray plumes erupting BEHIND the sinking fluke!
    if frame_idx == 2:
        draw_big_splash(canvas, water_y, fg_protect, front=False)

    # 4. Huge silhouetted tail fluke with crisp silver moon rim & glowing underside photophores
    fluke_mask, _ = draw_fluke(canvas, frame_idx, water_y, fg_protect)

    # 5. Organic tapered water sheets pouring off the fluke's trailing edges
    draw_pouring_water_sheets(canvas, frame_idx, fluke_mask, water_y, fg_protect)

    # 6. Frame 2 front bursting splash & flying spray droplets + collar surf
    if frame_idx == 2:
        draw_big_splash(canvas, water_y, fg_protect, front=True)
    draw_collar_surf(canvas, frame_idx, water_y, fg_protect)

    # 7. Front half of the foam ring & broken ocean ripples
    draw_foam_ring(canvas, frame_idx, fg_protect, front=True)
    draw_surface_ripples(canvas, frame_idx, fg_protect)

    # Strict guarantee: jetty, boat, lantern, Arlo & Satria untouched
    canvas[fg_protect] = bg[fg_protect]
    return canvas


def frames():
    bg = np.array(Image.open(BG_PATH).convert("RGB"), dtype=np.uint8)
    fg_protect = build_foreground_mask(bg)
    return [render_frame(bg, fg_protect, i) for i in range(3)]
