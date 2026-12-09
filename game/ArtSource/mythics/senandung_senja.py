"""
Senandung Senja, by Gemini Neon (approved for the project-3 mock): the ant mermaid on her rock off the jetty's end at
dusk. Native 320x180, crisp flat colour bands, 1px #2a1b22 ink outline, painted over a capture of the clear dusk
(bg/clear-dusk-clean.png); the jetty, the boat, the lantern and both ants are never painted over.
- rock(): the sea rock alone, with its wet foam line.
- frames(): her six frames over the rock: four of her singing (her mouth on the note, her raised hand swaying, her
  fluke tip lifting and dipping), the song over (her eyes open on Satria, about to speak), and her leaving (slipped off
  the rock, head and shoulders in the water beside it, looking back at the jetty).
No music notes are painted; the game draws them. bake.py keeps only what was painted.
"""
import math
import os
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

W, H = 320, 180
HERE = os.path.dirname(os.path.abspath(__file__))
BG_PATH = os.path.join(HERE, "bg", "clear-dusk-clean.png")

# =============================================================================
# PALETTE — Identical to neon_mermaid.py (Clear Dusk Bellwood harmonious)
# =============================================================================
INK          = (42, 27, 34)       # #2a1b22 game ink rule

# Setting sun warm rim light (sun at (262, 60) behind & slightly upper-left)
SUN_HI       = (255, 246, 214)    # #fff6d6 bright golden sunset catchlight
SUN_RIM      = (255, 224, 178)    # #ffe0b2 warm peach-gold rim light
SUN_WARM     = (248, 186, 152)    # #f8ba98 warm apricot dusk bounce

# Soft coral ant skin
SKIN_DEEP    = (154, 74, 88)      # #9a4a58 rose-plum coral core shadow
SKIN_DARK    = (192, 102, 104)    # #c06668 dusty coral shadow
SKIN_MID     = (226, 134, 122)    # #e2867a signature soft coral ant colour
SKIN_LIGHT   = (244, 170, 148)    # #f4aa94 sunlit pastel peach-coral
SKIN_HI      = (254, 206, 180)    # #feceb4 focused crown/cheek highlight

CHEEK_BLUSH  = (238, 114, 126)    # #ee727e gentle rosy blush
MOUTH_DEEP   = (104, 38, 60)      # #68263c soft berry-plum mouth
MOUTH_TONGUE = (196, 86, 108)     # #c4566c warm rose inner lip/tongue

# Open eye iris accent (harmonious with her teal tail & dusk sky)
EYE_WHITE    = (255, 250, 244)    # warm luminous sclera
EYE_SHADE    = (222, 212, 228)    # soft lilac-cream shaded sclera
EYE_IRIS     = (44, 104, 118)     # warm deep sea-teal iris accent

# Iridescent mermaid tail (teal & jade catching the low dusk sun)
TAIL_DEEP    = (22, 56, 82)
TAIL_DARK    = (32, 86, 106)
TAIL_MID     = (44, 132, 136)
TAIL_LIGHT   = (76, 178, 164)
TAIL_HI      = (134, 222, 196)
TAIL_SPEC    = (204, 248, 228)
TAIL_OPAL    = (112, 124, 184)
TAIL_RAMP    = [TAIL_DEEP, TAIL_DARK, TAIL_MID, TAIL_LIGHT, TAIL_HI, TAIL_SPEC]

# Sheer blue-lilac fins (fluke, hip frill, dorsal ribbon)
FIN_DEEP     = (90, 96, 166)
FIN_MID      = (132, 142, 212)
FIN_LIGHT    = (176, 182, 240)
FIN_HI       = (222, 224, 252)
FIN_RIM      = (255, 234, 214)

# Pearls & seashell ornaments
PEARL_DEEP   = (146, 124, 172)
PEARL_SHADE  = (184, 168, 208)
PEARL_MID    = (236, 226, 238)
PEARL_HI     = (255, 252, 246)
SHELL_DEEP   = (164, 82, 104)
SHELL_MID    = (226, 138, 146)
SHELL_LIGHT  = (248, 192, 186)
SHELL_HI     = (255, 236, 224)

# Sculpted dark dusk sea rock (twilight basalt with wet highlights & sunset rim)
ROCK_VOID    = (34, 28, 52)
ROCK_DEEP    = (50, 44, 76)
ROCK_DARK    = (70, 64, 102)
ROCK_MID     = (96, 90, 130)
ROCK_LIGHT   = (130, 122, 162)
ROCK_WET     = (184, 178, 218)
ROCK_SUN     = (240, 182, 158)
ROCK_SUN_HI  = (255, 228, 192)

# Wet coastal seaweed & barnacles
WEED_DEEP    = (28, 60, 56)
WEED_MID     = (46, 100, 80)
WEED_HI      = (92, 154, 110)
WEED_WET     = (164, 208, 154)
BARN_SHADE   = (114, 108, 138)
BARN_MID     = (168, 160, 184)
BARN_HI      = (224, 216, 220)

# Submerged fin & crisp dusk surf foam + leaving ripples
SEA_SUB_FIN  = (106, 122, 204)
SEA_SUB_HI   = (156, 168, 232)
SEA_SUB_BODY = (94, 96, 164)
RING_LILAC   = (186, 194, 242)
RING_DIM     = (140, 156, 224)

FOAM_SUN     = (255, 240, 224)
FOAM_HI      = (244, 240, 252)
FOAM_MID     = (194, 196, 236)
FOAM_SHADE   = (132, 144, 208)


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
# FOREGROUND PROTECTION MASK — Identical to neon_mermaid.py
# =============================================================================
def build_foreground_mask(bg):
    fg = np.zeros((H, W), dtype=bool)

    def is_sea_like(r, g, b):
        return (b > r + 14 and b > g + 8) or (abs(r - g) < 18 and b > r + 10)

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
                if not is_sea_like(r, g, b) or (r > 155 and g > 140):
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
                    fg[y, x] = True
                    continue
            if 98 <= x <= 208 and 85 <= y <= 122:
                if not is_sea_like(r, g, b):
                    fg[y, x] = True
                    continue
                if (114 <= x <= 126 or 172 <= x <= 188) and 98 <= y <= 109 and r > 220 and g > 220:
                    fg[y, x] = True
                    continue
    return fg


# =============================================================================
# 1. SCULPTED SEA ROCK & WET FOAM LINE (Identical to neon_mermaid.py)
# =============================================================================
def draw_tiny_barnacle(canvas, cx, cy, clip_mask):
    for dx, dy, col in [(0, 0, BARN_HI), (1, 0, BARN_MID), (0, 1, BARN_SHADE)]:
        x, y = cx + dx, cy + dy
        if 0 <= x < W and 0 <= y < H and clip_mask[y, x]:
            canvas[y, x] = col


def draw_sculpted_rock(canvas, rock_wl_y, protect):
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)

    rock_top = catmull_rom([
        (232, 149),
        (236, 140),
        (243, 136),
        (250, 135),
        (254, 126),
        (261, 120),
        (270, 119),
        (280, 122),
        (289, 128),
        (296, 135),
        (302, 142),
        (304, 149),
    ], steps=10)
    rock_poly = rock_top + [(304, 155), (231, 155)]
    rock_mask = poly_mask(rock_poly) & (yy < rock_wl_y[None, :]) & (~protect)

    canvas[rock_mask] = ROCK_DARK

    f_crown = poly_mask([
        (251, 134), (254, 126), (261, 120), (272, 119),
        (280, 122), (274, 128), (263, 130), (254, 134),
    ]) & rock_mask
    canvas[f_crown] = ROCK_LIGHT

    f_mid_l = poly_mask([
        (236, 140), (243, 136), (252, 134), (262, 130),
        (260, 140), (249, 145), (236, 147),
    ]) & rock_mask
    canvas[f_mid_l] = ROCK_MID

    f_center_step = poly_mask([
        (261, 131), (273, 130), (281, 134), (277, 142),
        (264, 143), (259, 138),
    ]) & rock_mask
    canvas[f_center_step] = ROCK_MID

    f_lower_ledge = poly_mask([
        (263, 140), (275, 139), (283, 142), (280, 147), (262, 147),
    ]) & rock_mask
    canvas[f_lower_ledge] = ROCK_DARK

    f_shadow_r = poly_mask([
        (276, 129), (290, 128), (299, 136), (303, 148),
        (279, 148), (275, 138),
    ]) & rock_mask
    canvas[f_shadow_r] = ROCK_DEEP

    f_under_l = poly_mask([
        (235, 144), (253, 142), (264, 144), (264, 149), (233, 149),
    ]) & rock_mask
    canvas[f_under_l] = ROCK_DEEP

    f_crevice_1 = poly_mask([
        (256, 134), (262, 132), (263, 139), (258, 143), (255, 139),
    ]) & rock_mask
    canvas[f_crevice_1] = ROCK_VOID

    f_crevice_2 = poly_mask([
        (276, 136), (287, 135), (293, 143), (282, 145), (277, 141),
    ]) & rock_mask
    canvas[f_crevice_2] = ROCK_VOID

    crevices = [
        [(254, 134), (259, 138), (261, 146)],
        [(262, 130), (273, 130), (282, 134)],
        [(274, 135), (276, 142), (274, 147)],
        [(245, 139), (249, 143), (248, 147)],
        [(286, 136), (291, 141), (294, 146)],
    ]
    for cr in crevices:
        draw_polyline(canvas, cr, ROCK_VOID, clip_mask=rock_mask, protect=protect)

    wet_glints = [
        [(238, 139), (244, 136), (249, 136)],
        [(256, 128), (262, 126), (267, 127)],
        [(263, 133), (269, 131), (274, 132)],
        [(266, 141), (271, 139), (274, 140)],
        [(240, 143), (244, 142)],
        [(282, 144), (285, 142)],
    ]
    for wg in wet_glints:
        draw_polyline(canvas, wg, ROCK_WET, clip_mask=rock_mask, protect=protect)

    rim_left = rock_mask & (~np.roll(rock_mask, 1, axis=1) | ~np.roll(rock_mask, 1, axis=0))
    ry_l, rx_l = np.nonzero(rim_left)
    for y, x in zip(ry_l, rx_l):
        if x <= 279 and y <= 142:
            if x <= 267 and (y <= 128 or (236 <= x <= 249 and y <= 140)):
                canvas[y, x] = ROCK_SUN_HI
            else:
                canvas[y, x] = ROCK_SUN
        elif x <= 290 and y <= 130:
            canvas[y, x] = ROCK_WET

    seaweed_fronds = [
        [(241, 137), (240, 141), (242, 145), (241, 148)],
        [(244, 138), (245, 141), (244, 145), (246, 148)],
        [(258, 137), (256, 141), (257, 145), (255, 148)],
        [(260, 138), (261, 142), (260, 146)],
        [(287, 141), (289, 144), (288, 147)],
    ]
    for fr in seaweed_fronds:
        curve = catmull_rom(fr, steps=6)
        draw_polyline(canvas, [(x + 1, y) for x, y in curve], WEED_DEEP, clip_mask=rock_mask, protect=protect)
        draw_polyline(canvas, curve, WEED_MID, clip_mask=rock_mask, protect=protect)
        for idx, (fx, fy) in enumerate(curve):
            if idx < len(curve) * 0.55:
                xi, yi = int(round(fx)), int(round(fy))
                if 0 <= xi < W and 0 <= yi < H and rock_mask[yi, xi]:
                    canvas[yi, xi] = WEED_WET if idx < 3 else WEED_HI

    for bx, by in [(248, 142), (251, 144), (249, 145)]:
        draw_tiny_barnacle(canvas, bx, by, rock_mask)

    edge = outer_edge(rock_mask) & (yy < rock_wl_y[None, :] - 0.5) & (~protect)
    canvas[edge] = INK
    return rock_mask


def draw_rock_foam(canvas, rock_wl_y, protect):
    """Exact same wet foam line hugging the irregular rock waterline as neon_mermaid.py."""
    for x in range(229, 307):
        wl = rock_wl_y[x]
        u = (x - 268.0) / 38.0
        if abs(u) > 1.02:
            continue
        env = max(0.0, 1.0 - u * u) ** 0.65
        wave = (1.1 * math.sin(x * 0.27 + 0.5)
                + 0.75 * math.cos(x * 0.61 - 0.8)
                + 0.45 * math.sin(x * 1.05))
        if wave < -1.15 and abs(u) > 0.35:
            continue
        y_top = int(round(wl - 0.5 - env * (0.7 + 0.65 * max(0.0, wave))))
        y_bot = int(round(wl + 0.4 + env * (0.85 + 0.55 * max(-0.5, wave))))
        sunlit = x < 265
        for y in range(max(0, y_top), min(H, y_bot + 1)):
            if protect[y, x]:
                continue
            d = y - y_top
            if d == 0:
                canvas[y, x] = FOAM_SUN if sunlit else FOAM_HI
            elif d == 1:
                canvas[y, x] = FOAM_HI if (sunlit and wave > -0.2) else FOAM_MID
            else:
                canvas[y, x] = FOAM_SHADE


# =============================================================================
# 2. SHEER BLUE-LILAC FIN & IRIDESCENT MERMAID TAIL (with fluke_dy animation!)
# =============================================================================
def draw_sheer_fin(canvas, poly_pts, ray_list, root_pt, water_y_limit=None,
                   submerged_ok=False, backlit_top=True, protect=None):
    fm = poly_mask(poly_pts)
    if protect is not None:
        fm &= ~protect
    if not fm.any():
        return np.zeros((H, W), dtype=bool)

    above = fm.copy()
    below = np.zeros((H, W), dtype=bool)
    if water_y_limit is not None:
        yy = np.mgrid[0:H, 0:W][0].astype(np.float32)
        above = fm & (yy < water_y_limit)
        below = fm & (yy >= water_y_limit)

    ys, xs = np.nonzero(above)
    if len(xs):
        dists = np.hypot(xs - root_pt[0], ys - root_pt[1])
        dmax = max(1.0, float(dists.max()))
        for y, x, d in zip(ys, xs, dists):
            f = d / dmax
            if f < 0.24:
                col = FIN_DEEP
            elif f < 0.54:
                col = FIN_MID
            elif f < 0.80:
                col = FIN_LIGHT
            else:
                col = FIN_HI
            canvas[y, x] = col

    for rpts in ray_list:
        rc = catmull_rom(rpts, steps=8)
        draw_polyline(canvas, [(x, y + 1) for x, y in rc], FIN_DEEP, clip_mask=above, protect=protect)
        draw_polyline(canvas, rc, FIN_HI, clip_mask=above, protect=protect)

    if backlit_top and above.any():
        rim = above & (~np.roll(above, 1, axis=0))
        ry, rx = np.nonzero(rim)
        for y, x in zip(ry, rx):
            d = math.hypot(x - root_pt[0], y - root_pt[1])
            if d > 3.0:
                canvas[y, x] = FIN_RIM

    if submerged_ok and below.any():
        blend_flat(canvas, below, SEA_SUB_FIN, 0.78, protect=protect)
        for rpts in ray_list:
            rc = catmull_rom(rpts, steps=6)
            draw_polyline(canvas, rc, SEA_SUB_HI, clip_mask=below, protect=protect)

    if above.any():
        edge = outer_edge(above)
        if water_y_limit is not None:
            yy = np.mgrid[0:H, 0:W][0].astype(np.float32)
            edge &= (yy < water_y_limit)
        if protect is not None:
            edge &= ~protect
        canvas[edge] = INK

    return above


def draw_mermaid_tail(canvas, rock_mask, rock_wl_y, protect, fluke_dy=0):
    """
    Identical sculpted iridescent tail as neon_mermaid.py, with fluke_dy (-2, 0, +2)
    lifting and dipping the fluke tip gracefully during her singing loop!
    No calm rings drawn around the fluke (only the tiny crisp wet foam touch at water contact).
    """
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)

    tail_pts = [
        (268, 118),
        (275, 125),
        (284, 130),
        (292, 136),
        (298, 143),
        (300, 149),
    ]
    curve = catmull_rom(tail_pts, steps=18)
    cum = curve_lengths(curve)
    total_len = cum[-1]
    n_pts = len(curve)

    cx_arr = np.array([p[0] for p in curve], dtype=np.float32)
    cy_arr = np.array([p[1] for p in curve], dtype=np.float32)
    s_arr = np.array(cum, dtype=np.float32)
    t_arr = s_arr / max(1e-6, total_len)

    def tail_r(t):
        if t < 0.22:
            return 5.0 + 0.65 * math.sin(t / 0.22 * math.pi * 0.5)
        u = (t - 0.22) / 0.78
        return 5.65 * ((1.0 - u) ** 0.86) + 1.80 * u

    r_arr = np.array([tail_r(float(t)) for t in t_arr], dtype=np.float32)

    tx_arr = np.gradient(cx_arr)
    ty_arr = np.gradient(cy_arr)
    tl = np.hypot(tx_arr, ty_arr) + 1e-6
    tx_arr /= tl
    ty_arr /= tl
    nx_arr = -ty_arr
    ny_arr = tx_arr

    # 1. Scalloped sheer blue-lilac dorsal tail-fin ribbon
    dorsal_pts = catmull_rom([
        (276, 120), (283, 120), (287, 124), (293, 125), (297, 130),
        (302, 135), (301, 142), (296, 136), (287, 129), (276, 123),
    ], steps=6)
    dorsal_rays = [
        [(279, 123), (284, 121)],
        [(286, 126), (292, 126)],
        [(292, 131), (297, 131)],
        [(296, 136), (301, 136)],
    ]
    draw_sheer_fin(canvas, dorsal_pts, dorsal_rays, root_pt=(287, 131),
                   water_y_limit=149.5, backlit_top=True, protect=protect)

    # 2. Double-lobed sheer blue-lilac fluke with gentle tip lift/dip (fluke_dy in -2..+2)!
    fdy = float(fluke_dy)
    fdx = -0.35 * fdy  # slight natural curling arc as tip lifts or dips
    fluke_upper = catmull_rom([
        (299, 147),
        (304, 140 + 0.35 * fdy),
        (310 + 0.5 * fdx, 133 + 0.75 * fdy),
        (315 + fdx, 130 + fdy),
        (316 + fdx, 136 + 0.85 * fdy),
        (313 + 0.5 * fdx, 143 + 0.55 * fdy),
        (307, 148 + 0.20 * fdy),
        (300, 149),
    ], steps=8)
    fluke_u_rays = [
        [(300, 147), (307, 139 + 0.45 * fdy), (314 + fdx, 132 + 0.90 * fdy)],
        [(301, 147), (309, 141 + 0.45 * fdy), (314 + fdx, 137 + 0.80 * fdy)],
        [(301, 148), (308, 144 + 0.35 * fdy), (312 + 0.5 * fdx, 142 + 0.55 * fdy)],
    ]
    draw_sheer_fin(canvas, fluke_upper, fluke_u_rays, root_pt=(300, 148),
                   water_y_limit=150.0, submerged_ok=True, backlit_top=True, protect=protect)

    fluke_lower = catmull_rom([
        (299, 148),
        (306, 149 + 0.25 * fdy),
        (313, 152 + 0.55 * fdy),
        (315, 157 + 0.65 * fdy),
        (308, 158 + 0.45 * fdy),
        (302, 155 + 0.25 * fdy),
        (297, 151),
        (298, 148),
    ], steps=8)
    fluke_l_rays = [
        [(300, 149), (307, 151 + 0.30 * fdy), (313, 155 + 0.55 * fdy)],
        [(300, 150), (306, 153 + 0.25 * fdy), (311, 156 + 0.50 * fdy)],
    ]
    draw_sheer_fin(canvas, fluke_lower, fluke_l_rays, root_pt=(300, 148),
                   water_y_limit=150.0, submerged_ok=True, backlit_top=False, protect=protect)

    # 3. Sculpted 3D cylindrical scaled tail mask
    pad = float(np.max(r_arr)) + 5
    x0 = max(0, int(math.floor(np.min(cx_arr) - pad)))
    x1 = min(W, int(math.ceil(np.max(cx_arr) + pad)))
    y0 = max(0, int(math.floor(np.min(cy_arr) - pad)))
    y1 = min(H, int(math.ceil(np.max(cy_arr) + pad)))

    gy, gx = np.mgrid[y0:y1, x0:x1].astype(np.float32)
    best_d2 = np.full(gx.shape, 1e9, dtype=np.float32)
    best_idx = np.zeros(gx.shape, dtype=np.int32)

    for i in range(n_pts):
        dx = gx - cx_arr[i]
        dy = gy - cy_arr[i]
        nd2 = (dx * dx + dy * dy) / (r_arr[i] * r_arr[i] + 1e-4)
        better = nd2 < best_d2
        best_d2[better] = nd2[better]
        best_idx[better] = i

    inside = best_d2 <= 1.0
    tail_mask = np.zeros((H, W), dtype=bool)
    tail_mask[y0:y1, x0:x1] = inside
    tail_mask &= (yy < 150.0) & (~protect)

    tail_shadow = (np.roll(tail_mask, 2, axis=0) | np.roll(tail_mask, 1, axis=0))
    tail_shadow &= rock_mask & (~tail_mask)
    canvas[tail_shadow] = ROCK_VOID

    LX, LY, LZ = -0.52, -0.76, 0.39
    ll = math.sqrt(LX * LX + LY * LY + LZ * LZ)
    LX /= ll; LY /= ll; LZ /= ll

    n_ramp = len(TAIL_RAMP)
    scale_pitch_s = 3.9
    scale_rows = 4.6

    iy_list, ix_list = np.nonzero(tail_mask[y0:y1, x0:x1])
    for iy, ix in zip(iy_list, ix_list):
        px_x = x0 + int(ix)
        px_y = y0 + int(iy)
        idx = int(best_idx[iy, ix])
        s_val = float(s_arr[idx])
        r = max(1.0, float(r_arr[idx]))

        dx = px_x - float(cx_arr[idx])
        dy = px_y - float(cy_arr[idx])
        nx = float(nx_arr[idx])
        ny = float(ny_arr[idx])
        tx = float(tx_arr[idx])
        ty = float(ty_arr[idx])

        u = max(-0.995, min(0.995, (dx * nx + dy * ny) / r))
        s_local = s_val + (dx * tx + dy * ty)
        theta = math.asin(u)
        nz = math.sqrt(max(0.0, 1.0 - u * u))
        snx = nx * u
        sny = ny * u
        snz = nz

        ndotl = snx * LX + sny * LY + snz * LZ
        lit = 0.45 + 0.45 * ndotl + max(0.0, -sny) * 0.14

        sdx, sdy = 262.0 - px_x, 60.0 - px_y
        sl = math.hypot(sdx, sdy) + 1e-4
        sun_face = (snx * sdx + sny * sdy) / sl
        rim_glint = (1.0 - nz) * max(0.0, sun_face)

        row_f = s_local / scale_pitch_s
        row_i = math.floor(row_f)
        frac_s = row_f - row_i

        circum_f = (theta / math.pi) * scale_rows + (0.5 if (row_i % 2 != 0) else 0.0)
        frac_p = circum_f - math.floor(circum_f)
        dp = (frac_p - 0.5) * 2.0
        arch_edge = 0.88 - 0.42 * (dp * dp)

        scale_mod = 0.0
        if abs(frac_s - arch_edge) < 0.15:
            scale_mod = -0.20
        elif frac_s < arch_edge and frac_s > arch_edge - 0.35 and abs(dp) < 0.62:
            scale_mod = +0.15

        val = lit + scale_mod
        band = int(max(0, min(n_ramp - 1, math.floor(val * n_ramp))))
        col = TAIL_RAMP[band]

        if rim_glint > 0.44 and sny < 0.18:
            col = SUN_RIM if rim_glint > 0.60 else TAIL_SPEC
        elif scale_mod > 0.10 and lit > 0.66 and sny < -0.1:
            col = SUN_RIM if lit > 0.82 else TAIL_SPEC
        elif sny > 0.60 and band <= 1 and scale_mod > 0.0:
            col = TAIL_OPAL

        canvas[px_y, px_x] = col

    edge = outer_edge(tail_mask) & (yy < 149.5) & (~protect)
    canvas[edge] = INK

    # Swept sheer blue-lilac waist fin-frills
    waist_fin_l = catmull_rom([
        (266, 117), (262, 120), (259, 123), (263, 123), (268, 121), (270, 118),
    ], steps=6)
    draw_sheer_fin(canvas, waist_fin_l, [[(267, 118), (262, 121)]], root_pt=(268, 118),
                   backlit_top=True, protect=protect)

    waist_fin_r = catmull_rom([
        (270, 117), (275, 118), (281, 121), (278, 123), (273, 121), (269, 119),
    ], steps=6)
    draw_sheer_fin(canvas, waist_fin_r, [[(271, 118), (278, 121)]], root_pt=(270, 118),
                   backlit_top=True, protect=protect)

    # Tiny crisp wet foam touch where the tail wrist meets the water (NO calm rings!)
    for fx, fy in [(297, 149), (298, 149), (300, 149), (301, 149), (303, 149), (305, 149), (307, 150)]:
        put(canvas, fx, fy, FOAM_HI, protect)
    for fx, fy in [(298, 150), (300, 150), (302, 150), (304, 150), (306, 151)]:
        put(canvas, fx, fy, FOAM_MID, protect)

    return tail_mask


# =============================================================================
# 3. LARAS UPPER BODY, HEAD, ANTENNAE, FACE HELPERS (Identical style to neon_mermaid.py)
# =============================================================================
def shade_coral_form(canvas, mask, cx, cy, rx, ry, sun_rim=True, protect=None):
    LX, LY, LZ = -0.58, -0.72, 0.38
    ll = math.sqrt(LX * LX + LY * LY + LZ * LZ)
    LX /= ll; LY /= ll; LZ /= ll

    ys, xs = np.nonzero(mask)
    for y, x in zip(ys, xs):
        if protect is not None and protect[y, x]:
            continue
        ux = (x - cx) / max(1.0, rx)
        vy = (y - cy) / max(1.0, ry)
        nz = math.sqrt(max(0.06, 1.0 - 0.76 * ux * ux - 0.76 * vy * vy))
        nl = math.sqrt(ux * ux + vy * vy + nz * nz)
        nd = (ux / nl) * LX + (vy / nl) * LY + (nz / nl) * LZ
        if nd > 0.74:
            col = SKIN_HI
        elif nd > 0.42:
            col = SKIN_LIGHT
        elif nd > 0.06:
            col = SKIN_MID
        elif nd > -0.26:
            col = SKIN_DARK
        else:
            col = SKIN_DEEP
        canvas[y, x] = col

    if sun_rim and mask.any():
        rim = mask & (~np.roll(mask, 1, axis=1) | ~np.roll(mask, 1, axis=0))
        ry_i, rx_i = np.nonzero(rim)
        for y, x in zip(ry_i, rx_i):
            if protect is not None and protect[y, x]:
                continue
            if (x - cx) * (-0.65) + (y - cy) * (-0.76) > 2.2:
                canvas[y, x] = SUN_HI if (y < cy and x < cx) else SUN_RIM


def draw_sculpted_arm(canvas, pts, r0, r1, protect=None):
    curve = catmull_rom(pts, steps=16)
    n = len(curve)
    mask = np.zeros((H, W), dtype=bool)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)

    for i, (px, py) in enumerate(curve):
        t = i / max(1, n - 1)
        r = r0 * (1.0 - t) + r1 * t
        x0, x1 = max(0, int(px - r - 1)), min(W, int(px + r + 2))
        y0, y1 = max(0, int(py - r - 1)), min(H, int(py + r + 2))
        if x0 < x1 and y0 < y1:
            mask[y0:y1, x0:x1] |= ((xx[y0:y1, x0:x1] - px) ** 2 + (yy[y0:y1, x0:x1] - py) ** 2) <= r * r

    if protect is not None:
        mask &= ~protect

    canvas[mask] = SKIN_MID
    top_edge = mask & ~np.roll(mask, 1, axis=0)
    bot_edge = mask & ~np.roll(mask, -1, axis=0)
    canvas[bot_edge] = SKIN_DARK
    canvas[top_edge] = SKIN_LIGHT
    rim = top_edge & (~np.roll(mask, 1, axis=1))
    canvas[rim] = SUN_RIM

    edge = outer_edge(mask)
    if protect is not None:
        edge &= ~protect
    canvas[edge] = INK
    return mask


def draw_pearl(canvas, cx, cy, tip=False, protect=None):
    xi, yi = int(round(cx)), int(round(cy))
    if tip:
        pm = np.zeros((H, W), dtype=bool)
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                if 0 <= xi + dx < W and 0 <= yi + dy < H:
                    pm[yi + dy, xi + dx] = True
        edge = outer_edge(pm)
        if protect is not None:
            edge &= ~protect
        canvas[edge] = INK
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                if dx == -1 and dy == -1:
                    col = SUN_HI
                elif dx <= 0 and dy <= 0:
                    col = PEARL_HI
                elif dx == 1 and dy == 1:
                    col = PEARL_DEEP
                elif dx == 1 or dy == 1:
                    col = PEARL_SHADE
                else:
                    col = PEARL_MID
                put(canvas, xi + dx, yi + dy, col, protect)
    else:
        put(canvas, xi, yi, PEARL_HI, protect)
        put(canvas, xi + 1, yi, PEARL_MID, protect)
        put(canvas, xi, yi + 1, PEARL_SHADE, protect)
        put(canvas, xi + 1, yi + 1, PEARL_DEEP, protect)


def draw_ear_shell(canvas, cx, cy, head_mask, protect=None):
    shell_pts = [
        (cx - 1, cy + 2),
        (cx - 1, cy - 1),
        (cx + 1, cy - 3),
        (cx + 3, cy - 2),
        (cx + 4, cy + 0),
        (cx + 3, cy + 2),
        (cx + 0, cy + 3),
    ]
    sm = poly_mask(shell_pts)
    if protect is not None:
        sm &= ~protect
    canvas[sm] = SHELL_MID
    for dx, dy, col in [
        (0, -1, SHELL_HI), (1, -2, SHELL_HI), (2, -2, SHELL_LIGHT),
        (1, -1, SHELL_DEEP), (2, -1, SHELL_HI), (3, -1, SHELL_LIGHT),
        (1, 0, SHELL_LIGHT), (2, 0, SHELL_DEEP), (3, 0, SHELL_HI),
        (0, 1, SHELL_DEEP), (1, 1, SHELL_MID), (2, 1, SHELL_LIGHT), (3, 1, SHELL_DEEP),
        (0, 2, PEARL_HI),
    ]:
        x, y = cx + dx, cy + dy
        if 0 <= x < W and 0 <= y < H and sm[y, x]:
            canvas[y, x] = col
    edge = outer_edge(sm) & (~head_mask)
    if protect is not None:
        edge &= ~protect
    canvas[edge] = INK


def draw_open_singing_hand(canvas, wx, wy, angle_up=0, protect=None):
    """Graceful small open singing hand at wrist (wx, wy); angle_up in (-1, 0, +1)."""
    if angle_up > 0:
        # Lifted lyrical fingertips reaching gently higher
        pts = [(wx, wy + 1), (wx - 1, wy - 1), (wx - 1, wy - 3), (wx + 1, wy - 2), (wx + 2, wy - 1), (wx + 1, wy + 1)]
        hi_pts = [(wx - 1, wy - 3, SUN_HI), (wx - 1, wy - 2, SUN_RIM), (wx, wy - 2, SKIN_HI), (wx + 1, wy, SKIN_MID)]
    elif angle_up < 0:
        # Relaxed soft hand descending gently on the cadence
        pts = [(wx, wy + 1), (wx - 2, wy), (wx - 2, wy - 2), (wx, wy - 1), (wx + 1, wy), (wx + 1, wy + 1)]
        hi_pts = [(wx - 2, wy - 2, SUN_HI), (wx - 2, wy - 1, SUN_RIM), (wx - 1, wy - 1, SKIN_HI), (wx, wy + 1, SKIN_MID)]
    else:
        # Exact neutral singing hand from neon_mermaid.py
        pts = [(wx, wy + 1), (wx - 1, wy - 1), (wx - 1, wy - 3), (wx + 1, wy - 2), (wx + 2, wy - 1), (wx + 1, wy + 1)]
        hi_pts = [(wx - 1, wy - 3, SUN_HI), (wx - 1, wy - 2, SUN_RIM), (wx, wy - 2, SKIN_HI), (wx + 1, wy, SKIN_MID)]

    hm = poly_mask(pts) & (~protect)
    canvas[hm] = SKIN_LIGHT
    for hx, hy, hcol in hi_pts:
        put(canvas, hx, hy, hcol, protect)
    hnd_edge = outer_edge(hm) & (~protect)
    for ox, oy in [(wx, wy + 1), (wx + 1, wy + 1), (wx + 1, wy), (wx, wy)]:
        if 0 <= oy < H and 0 <= ox < W:
            hnd_edge[oy, ox] = False
    canvas[hnd_edge] = INK


def draw_face_closed_singing(canvas, dx, dy, mouth_mode, protect):
    """Serene closed eyes with delicate lashes, cheek blush, and animated singing mouth."""
    # Soft upper lid highlights & brow accents
    for ex, ey in [(258, 92), (259, 92), (264, 93), (265, 93), (266, 93)]:
        put(canvas, ex + dx, ey + dy, SKIN_HI, protect)
    put(canvas, 258 + dx, 91 + dy, SKIN_DARK, protect)
    put(canvas, 264 + dx, 92 + dy, SKIN_DARK, protect)
    put(canvas, 265 + dx, 92 + dy, SKIN_DARK, protect)

    # Far (left) closed eye
    for ex, ey in [(256, 93), (257, 94), (258, 94), (259, 94), (260, 93)]:
        put(canvas, ex + dx, ey + dy, INK, protect)
    put(canvas, 255 + dx, 92 + dy, INK, protect)

    # Near (right) closed eye with delicate fanned lashes
    for ex, ey in [(263, 94), (264, 95), (265, 95), (266, 95), (267, 94)]:
        put(canvas, ex + dx, ey + dy, INK, protect)
    put(canvas, 268 + dx, 93 + dy, INK, protect)
    put(canvas, 268 + dx, 95 + dy, SKIN_DEEP, protect)

    # Rosy-coral cheek blush
    for bx, by in [(256, 96), (257, 96), (266, 97), (267, 97), (268, 96)]:
        put(canvas, bx + dx, by + dy, CHEEK_BLUSH, protect)

    # Animated singing mouth: 'full' (frame 0), 'mid' (frame 1), 'closed' (frame 2), 'small' (frame 3)
    if mouth_mode == "full":
        # Expressive open singing "O" / "ah" holding the lyrical note!
        mouth_px = [
            (260, 97, SKIN_DARK), (261, 97, SKIN_DARK),
            (259, 98, MOUTH_DEEP), (260, 98, MOUTH_DEEP), (261, 98, MOUTH_DEEP), (262, 98, SKIN_DARK),
            (259, 99, MOUTH_DEEP), (260, 99, MOUTH_TONGUE), (261, 99, MOUTH_TONGUE), (262, 99, MOUTH_DEEP),
            (260, 100, MOUTH_DEEP), (261, 100, MOUTH_DEEP),
            (260, 101, SKIN_LIGHT), (261, 101, SKIN_MID),
        ]
    elif mouth_mode == "mid":
        # Exact sweet open singing "o" from neon_mermaid.py
        mouth_px = [
            (260, 97, SKIN_DARK), (261, 97, SKIN_DARK),
            (259, 98, SKIN_DARK), (260, 98, MOUTH_DEEP), (261, 98, MOUTH_DEEP), (262, 98, SKIN_DARK),
            (260, 99, MOUTH_TONGUE), (261, 99, MOUTH_DEEP),
            (260, 100, SKIN_LIGHT), (261, 100, SKIN_MID),
        ]
    elif mouth_mode == "small":
        # Gentle small parting "o" drawing into the next note
        mouth_px = [
            (260, 97, SKIN_DARK),
            (259, 98, SKIN_DARK), (260, 98, MOUTH_DEEP), (261, 98, MOUTH_DEEP), (262, 98, SKIN_DARK),
            (260, 99, SKIN_LIGHT), (261, 99, SKIN_MID),
        ]
    else:
        # Softly closed humming serene smile between phrases!
        mouth_px = [
            (259, 98, SKIN_DARK), (260, 98, MOUTH_DEEP), (261, 98, MOUTH_DEEP), (262, 98, SKIN_DARK),
            (260, 99, SKIN_LIGHT), (261, 99, SKIN_LIGHT),
        ]

    for mx, my, col in mouth_px:
        put(canvas, mx + dx, my + dy, col, protect)


def draw_face_open_smile(canvas, dx, dy, protect, glance_back=False):
    """
    Warm, gently arched open eyes looking LEFT toward Satria on the jetty + soft smile!
    Used for Frame 4 (song over, about to speak) and Frame 5 (leaving, looking back).
    """
    # Soft arched eyebrows above open eyes
    for ex, ey in [(257, 89), (258, 89), (264, 90), (265, 90), (266, 90)]:
        put(canvas, ex + dx, ey + dy, SKIN_DARK, protect)

    # Far (left) gently arched open eye looking LEFT toward Satria
    left_eye = [
        # Softly arched upper lash line (kind, wide, NOT flat/suspicious!)
        (256, 92, INK), (257, 91, INK), (258, 91, INK), (259, 92, INK),
        # Warm pupil shifted left toward Satria + bright sclera on right
        (256, 93, INK), (257, 92, INK), (258, 92, EYE_WHITE),
        (257, 93, EYE_IRIS), (258, 93, EYE_WHITE), (259, 93, EYE_SHADE),
        # Subtle catchlight glint + smiling cheek lift beneath
        (257, 94, SKIN_HI), (258, 94, SKIN_LIGHT),
    ]
    for ex, ey, col in left_eye:
        put(canvas, ex + dx, ey + dy, col, protect)

    # Near (right) gently arched open eye looking LEFT toward Satria with sweet upturned lash!
    right_eye = [
        # Arched upper curved lash lid
        (263, 93, INK), (264, 92, INK), (265, 92, INK), (266, 92, INK), (267, 93, INK), (268, 92, INK),
        # Row 1: dark pupil shifted left + crisp warm sclera on right
        (263, 94, INK), (264, 93, INK), (265, 93, EYE_WHITE), (266, 93, EYE_WHITE),
        # Row 2: luminous sea-teal iris hint + bright sclera + soft outer corner
        (264, 94, EYE_IRIS), (265, 94, EYE_WHITE), (266, 94, EYE_SHADE), (267, 94, SKIN_DARK),
        # Soft smiling cheek highlight directly beneath the eye
        (264, 95, SKIN_HI), (265, 95, SKIN_HI), (266, 95, SKIN_LIGHT),
    ]
    for ex, ey, col in right_eye:
        put(canvas, ex + dx, ey + dy, col, protect)

    # Rosy-coral cheek blush
    for bx, by in [(256, 96), (257, 96), (266, 97), (267, 97), (268, 96)]:
        put(canvas, bx + dx, by + dy, CHEEK_BLUSH, protect)

    # Warm, gentle upturned smile (Frame 4: soft smile about to speak; Frame 5: tender farewell glance)
    if glance_back:
        smile_px = [
            (259, 98, MOUTH_DEEP), (260, 99, MOUTH_DEEP), (261, 99, MOUTH_DEEP), (262, 98, MOUTH_DEEP),
            (260, 100, SKIN_LIGHT), (261, 100, SKIN_MID),
        ]
    else:
        smile_px = [
            (259, 98, MOUTH_DEEP), (260, 99, MOUTH_DEEP), (261, 99, MOUTH_TONGUE), (262, 99, MOUTH_DEEP),
            (263, 98, MOUTH_DEEP),
            (260, 100, SKIN_LIGHT), (261, 100, SKIN_MID),
        ]
    for mx, my, col in smile_px:
        put(canvas, mx + dx, my + dy, col, protect)


def draw_laras_seated(canvas, protect, frame_idx):
    """
    Draw Laras seated on her rock for Frames 0-3 (singing loop) and Frame 4 (song over).
    Exact same position, scale, and palette as neon_mermaid.py!
    """
    # =========================================================================
    # A. FAR (LEFT) ARM — Sways UP / MID / DOWN / MID in 0..3; LOWERED TO ROCK in 4!
    # =========================================================================
    if frame_idx == 0:
        # UP
        draw_sculpted_arm(
            canvas,
            pts=[(262, 108), (256, 104), (251, 99), (247, 94)],
            r0=1.35, r1=0.95, protect=protect,
        )
        draw_open_singing_hand(canvas, 247, 94, angle_up=+1, protect=protect)
    elif frame_idx == 1:
        # MID (descending — matches neon_mermaid.py)
        draw_sculpted_arm(
            canvas,
            pts=[(262, 108), (256, 106), (251, 102), (248, 97)],
            r0=1.35, r1=0.95, protect=protect,
        )
        draw_open_singing_hand(canvas, 248, 97, angle_up=0, protect=protect)
    elif frame_idx == 2:
        # DOWN (soft relaxed cadence dip)
        draw_sculpted_arm(
            canvas,
            pts=[(262, 108), (256, 109), (252, 107), (249, 102)],
            r0=1.35, r1=0.95, protect=protect,
        )
        draw_open_singing_hand(canvas, 249, 102, angle_up=-1, protect=protect)
    elif frame_idx == 3:
        # MID (rising back smoothly toward UP)
        draw_sculpted_arm(
            canvas,
            pts=[(262, 108), (257, 105), (252, 101), (249, 96)],
            r0=1.35, r1=0.95, protect=protect,
        )
        draw_open_singing_hand(canvas, 249, 96, angle_up=0, protect=protect)
    else:
        # Frame 4: Song over — left hand lowered gracefully to rest on the basalt rock ridge!
        draw_sculpted_arm(
            canvas,
            pts=[(262, 108), (259, 113), (257, 117), (256, 121)],
            r0=1.35, r1=0.95, protect=protect,
        )
        # Small poised resting hand touching the sunlit upper-left rock ridge at (254..257, 121)
        put(canvas, 254, 121, SUN_RIM, protect)
        put(canvas, 255, 121, SKIN_HI, protect)
        put(canvas, 256, 121, SKIN_LIGHT, protect)
        put(canvas, 257, 121, SKIN_MID, protect)
        put(canvas, 253, 121, INK, protect)
        put(canvas, 254, 122, INK, protect)
        put(canvas, 255, 122, INK, protect)
        put(canvas, 256, 122, INK, protect)
        put(canvas, 257, 122, INK, protect)

    # =========================================================================
    # B. GRACEFUL SMALL ANT THORAX & NECK + PEARL & SHELL NECKLACE
    # =========================================================================
    neck_mask = ell_mask(266.5, 103.0, 2.5, 2.5) & (~protect)
    thorax_mask = ell_mask(267.5, 111.0, 5.0, 6.6, rot=-0.16) & (~protect)
    torso_mask = neck_mask | thorax_mask

    shade_coral_form(canvas, torso_mask, cx=267.0, cy=110.5, rx=5.2, ry=7.0, sun_rim=True, protect=protect)
    head_cast = torso_mask & ell_mask(265.0, 102.8, 4.8, 2.6)
    canvas[head_cast] = SKIN_DARK

    t_edge = outer_edge(torso_mask) & (~protect)
    canvas[t_edge] = INK

    necklace_pearls = [
        (263, 105), (265, 106), (267, 107), (269, 107), (271, 106), (272, 105),
    ]
    for nx, ny in necklace_pearls:
        put(canvas, nx, ny + 1, SKIN_DEEP, protect)
    for i, (nx, ny) in enumerate(necklace_pearls):
        col = SUN_HI if i <= 1 else (PEARL_HI if i % 2 == 0 else PEARL_MID)
        put(canvas, nx, ny, col, protect)
    for dx, dy, col in [
        (0, -1, PEARL_HI),
        (-1, 0, SHELL_HI), (0, 0, SHELL_LIGHT), (1, 0, SHELL_MID),
        (-1, 1, SHELL_MID), (0, 1, SHELL_DEEP), (1, 1, SHELL_DEEP),
    ]:
        put(canvas, 267 + dx, 109 + dy, col, protect)

    # =========================================================================
    # C. NEAR (RIGHT) RESTING ARM — hand resting gently on rock/hip
    # =========================================================================
    draw_sculpted_arm(
        canvas,
        pts=[(271, 109), (274, 113), (277, 117), (279, 121)],
        r0=1.32, r1=0.95, protect=protect,
    )
    put(canvas, 279, 121, SKIN_LIGHT, protect)
    put(canvas, 280, 121, SKIN_MID, protect)
    put(canvas, 280, 122, INK, protect)
    put(canvas, 281, 121, INK, protect)

    # =========================================================================
    # D. GRACEFUL ANT ANTENNAE STRUNG WITH LUMINOUS PEARLS (swaying with head!)
    # =========================================================================
    # Head breath & antenna pearl sway per frame:
    #   0: slight upward lyrical poise (dy=-1), pearls lifted & wide
    #   1: neutral (exact neon_mermaid.py)
    #   2: soft cadence nod (dy=+1), pearls gently dipped inward
    #   3: neutral rising (dy=0), pearls trailing slightly before lifting to 0
    #   4: attentive song-over gaze (dy=0), pearls angled slightly left toward Satria
    head_dy = [-1, 0, 1, 0, 0][frame_idx]
    head_dx = 0

    ant_configs = {
        0: (
            [(260, 85), (257, 78), (253, 72), (248, 70)],
            [(256, 78), (252, 72)], (247, 70),
            [(268, 85), (271, 78), (275, 72), (281, 70)],
            [(270, 78), (275, 72)], (282, 70),
        ),
        1: (
            [(260, 86), (258, 79), (254, 74), (250, 72)],
            [(257, 79), (253, 74)], (249, 72),
            [(268, 86), (270, 79), (274, 74), (280, 72)],
            [(269, 79), (274, 74)], (280, 72),
        ),
        2: (
            [(260, 87), (258, 81), (255, 76), (251, 75)],
            [(257, 81), (254, 76)], (250, 75),
            [(268, 87), (270, 81), (273, 76), (279, 75)],
            [(269, 81), (273, 76)], (279, 75),
        ),
        3: (
            [(260, 86), (258, 80), (254, 75), (250, 73)],
            [(257, 80), (253, 75)], (249, 73),
            [(268, 86), (270, 80), (274, 75), (280, 73)],
            [(269, 80), (274, 75)], (280, 73),
        ),
        4: (
            [(260, 86), (257, 79), (253, 74), (248, 72)],
            [(256, 79), (252, 74)], (247, 72),
            [(268, 86), (270, 79), (273, 74), (279, 73)],
            [(269, 79), (273, 74)], (279, 73),
        ),
    }
    al_pts, al_beads, al_tip, ar_pts, ar_beads, ar_tip = ant_configs[frame_idx]
    draw_polyline(canvas, catmull_rom(al_pts, steps=12), INK, protect=protect)
    draw_polyline(canvas, catmull_rom(ar_pts, steps=12), INK, protect=protect)

    for bx, by in al_beads:
        draw_pearl(canvas, bx, by, tip=False, protect=protect)
    draw_pearl(canvas, al_tip[0], al_tip[1], tip=True, protect=protect)

    for bx, by in ar_beads:
        draw_pearl(canvas, bx, by, tip=False, protect=protect)
    draw_pearl(canvas, ar_tip[0], ar_tip[1], tip=True, protect=protect)

    # =========================================================================
    # E. BIG ROUND BELLWOOD ANT HEAD + EAR SHELL
    # =========================================================================
    head_mask = ell_mask(264.5 + head_dx, 94.0 + head_dy, 9.0, 8.1, rot=-0.08)
    head_mask |= ell_mask(263.0 + head_dx, 96.5 + head_dy, 7.5, 5.7, rot=-0.05)
    head_mask &= ~protect

    shade_coral_form(canvas, head_mask, cx=264.5 + head_dx, cy=94.0 + head_dy,
                     rx=9.2, ry=8.3, sun_rim=True, protect=protect)

    h_edge = outer_edge(head_mask) & (~protect)
    canvas[h_edge] = INK

    draw_ear_shell(canvas, 272 + head_dx, 94 + head_dy, head_mask, protect=protect)

    # =========================================================================
    # F. EXPRESSION (Closed serene singing in 0-3; Open warm smile at Satria in 4!)
    # =========================================================================
    if frame_idx < 4:
        mouth_modes = ["full", "mid", "closed", "small"]
        draw_face_closed_singing(canvas, head_dx, head_dy, mouth_modes[frame_idx], protect)
    else:
        draw_face_open_smile(canvas, head_dx, head_dy, protect, glance_back=False)


# =============================================================================
# 4. FRAME 5 — LEAVING: SLIPPED OFF ROCK, HEAD & SHOULDERS ABOVE WATER BESIDE IT
#    TURNED TO LOOK BACK AT THE JETTY, WITH A RING OF RIPPLES ROUND HER!
# =============================================================================
def draw_laras_leaving_in_water(canvas, protect):
    """
    Laras has slipped off the right slope of her empty rock into the dusk sea (cx=301, wl=154).
    Only her head and shoulders emerge above the water, angled toward the open sea with
    her head turned gracefully back to look left at Satria on the jetty, surrounded by
    a crisp ring of dusk ripples and wet shoulder foam!
    """
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)

    # Offset relative to her seated head center (264.5, 94.0) -> swimming head center (299.5, 139.0)
    dx = 35
    dy = 45
    wl_y = 155.0

    # 1. Subtle submerged silhouette of her shoulders & hint of iridescent teal/lilac underwater
    sub_sh = ell_mask(301.5, 158.5, 7.5, 4.5, rot=0.12) & (yy >= wl_y) & (~protect)
    blend_flat(canvas, sub_sh, SEA_SUB_BODY, 0.56, protect=protect)
    sub_fin = ell_mask(309.0, 159.0, 5.5, 2.8, rot=-0.15) & (yy >= wl_y) & (~protect)
    blend_flat(canvas, sub_fin, SEA_SUB_FIN, 0.50, protect=protect)

    # 2. Back half of the ring of ripples round her (BEHIND her shoulders!)
    def draw_ripple_rings(front_half):
        rcx, rcy = 300.0, wl_y + 0.8
        ring_specs = [
            (12.2, 2.9, FOAM_HI,    FOAM_MID),
            (17.8, 4.6, RING_LILAC, RING_DIM),
        ]
        for rx, ry, col_hi, col_lo in ring_specs:
            steps = 96
            for i in range(steps):
                a = 2.0 * math.pi * i / steps
                sa = math.sin(a)
                if front_half and sa < 0.0:
                    continue
                if (not front_half) and sa >= 0.0:
                    continue
                px = int(round(rcx + math.cos(a) * rx))
                py = int(round(rcy + sa * ry))
                if not (272 <= px < W and 144 <= py < H) or protect[py, px]:
                    continue
                if rx > 14.0 and abs(math.cos(a)) > 0.84 and (i % 4 == 0):
                    continue
                col = col_hi if (front_half and sa > 0.22) else col_lo
                if px < 294 and front_half and rx < 13.5:
                    col = FOAM_SUN if sa > 0.42 else FOAM_HI
                canvas[py, px] = col

    draw_ripple_rings(front_half=False)

    # 3. Shoulders & neck emerging just above the waterline (wl_y = 154)
    neck_m = ell_mask(266.5 + dx, 103.0 + dy, 2.6, 2.6)
    shoulders_m = ell_mask(267.0 + dx, 109.2 + dy, 6.2, 5.4, rot=0.06)
    upper_m = (neck_m | shoulders_m) & (yy < wl_y) & (~protect)

    shade_coral_form(canvas, upper_m, cx=266.8 + dx, cy=108.5 + dy,
                     rx=6.4, ry=5.6, sun_rim=True, protect=protect)
    head_cast = upper_m & ell_mask(265.0 + dx, 102.8 + dy, 4.8, 2.5)
    canvas[head_cast] = SKIN_DARK

    # Crisp 1px ink outline ONLY above water (zero ink along waterline!)
    u_edge = outer_edge(upper_m) & (yy < wl_y - 0.5) & (~protect)
    canvas[u_edge] = INK

    # Dainty pearl necklace curving across her wet collar just above the water!
    necklace_pearls = [
        (263 + dx, 105 + dy), (265 + dx, 106 + dy), (267 + dx, 107 + dy),
        (269 + dx, 107 + dy), (271 + dx, 106 + dy),
    ]
    for nx, ny in necklace_pearls:
        put(canvas, nx, ny + 1, SKIN_DEEP, protect)
    for i, (nx, ny) in enumerate(necklace_pearls):
        col = SUN_HI if i <= 1 else (PEARL_HI if i % 2 == 0 else PEARL_MID)
        put(canvas, nx, ny, col, protect)
    for ox, oy, col in [
        (0, -1, PEARL_HI),
        (-1, 0, SHELL_HI), (0, 0, SHELL_LIGHT), (1, 0, SHELL_MID),
    ]:
        put(canvas, 267 + dx + ox, 109 + dy + oy, col, protect)

    # 4. Pearl-strung antennae (trailing softly as she glides, cleanly inside x < 318!)
    ant_l = catmull_rom([(260 + dx, 86 + dy), (257 + dx, 79 + dy), (253 + dx, 74 + dy), (249 + dx, 73 + dy)], steps=12)
    ant_r = catmull_rom([(268 + dx, 86 + dy), (270 + dx, 79 + dy), (273 + dx, 74 + dy), (278 + dx, 73 + dy)], steps=12)
    draw_polyline(canvas, ant_l, INK, protect=protect)
    draw_polyline(canvas, ant_r, INK, protect=protect)

    draw_pearl(canvas, 256 + dx, 79 + dy, tip=False, protect=protect)
    draw_pearl(canvas, 252 + dx, 74 + dy, tip=False, protect=protect)
    draw_pearl(canvas, 248 + dx, 73 + dy, tip=True,  protect=protect)

    draw_pearl(canvas, 269 + dx, 79 + dy, tip=False, protect=protect)
    draw_pearl(canvas, 273 + dx, 74 + dy, tip=False, protect=protect)
    draw_pearl(canvas, 278 + dx, 73 + dy, tip=True,  protect=protect)

    # 5. Same big round Bellwood ant head turned back to look LEFT at the jetty!
    head_mask = ell_mask(264.5 + dx, 94.0 + dy, 9.0, 8.1, rot=-0.06)
    head_mask |= ell_mask(263.0 + dx, 96.5 + dy, 7.5, 5.7, rot=-0.04)
    head_mask &= ~protect

    shade_coral_form(canvas, head_mask, cx=264.5 + dx, cy=94.0 + dy,
                     rx=9.2, ry=8.3, sun_rim=True, protect=protect)
    h_edge = outer_edge(head_mask) & (~protect)
    canvas[h_edge] = INK

    draw_ear_shell(canvas, 272 + dx, 94 + dy, head_mask, protect=protect)

    # Warm open eyes looking back LEFT toward Satria on the jetty + gentle farewell smile!
    draw_face_open_smile(canvas, dx, dy, protect, glance_back=True)

    # 6. Crisp waterline lap foam hugging her shoulders + front half of the ring of ripples!
    for fx in range(294, 308):
        u = (fx - 300.5) / 7.0
        wy_f = int(round(wl_y + 0.5 * (1.0 - u * u)))
        put(canvas, fx, wy_f, FOAM_SUN if fx < 300 else FOAM_HI, protect)
        if abs(u) < 0.85:
            put(canvas, fx, wy_f + 1, FOAM_MID if (fx % 2 == 0) else FOAM_SHADE, protect)

    draw_ripple_rings(front_half=True)


# =============================================================================
# MAIN PIPELINE — RENDER ALL 6 FRAMES + 4X CONTACT SHEET
# =============================================================================
def render_frame(bg, protect, rock_wl_y, frame_idx):
    canvas = bg.copy()

    # 1. Sculpted twilight sea rock (identical across all 6 frames!)
    rock_mask = draw_sculpted_rock(canvas, rock_wl_y, protect)

    # 2. Wet foam line hugging the rock waterline (identical across all 6 frames!)
    draw_rock_foam(canvas, rock_wl_y, protect)

    if frame_idx < 5:
        # Frames 0-3: Singing loop (fluke tip lifts/dips 1-2px: -2, 0, +2, 0)
        # Frame 4: Song over (neutral resting fluke: 0)
        fluke_dy = [-2, 0, 2, 0, 0][frame_idx]
        draw_mermaid_tail(canvas, rock_mask, rock_wl_y, protect, fluke_dy=fluke_dy)
        draw_laras_seated(canvas, protect, frame_idx)
    else:
        # Frame 5: Leaving — rock is empty, Laras's head & shoulders emerge in water beside it!
        draw_laras_leaving_in_water(canvas, protect)

    # Strict guarantee: jetty, boat, lantern, Arlo & Satria are 100% untouched
    canvas[protect] = bg[protect]
    return canvas


def _scene():
    bg = np.array(Image.open(BG_PATH).convert("RGB"), dtype=np.uint8)
    wl_xs = [0, 228, 241, 257, 273, 289, 304, 320]
    wl_ys = [149.5, 149.5, 148.5, 150.0, 149.2, 148.8, 149.6, 149.5]
    return bg, build_foreground_mask(bg), np.interp(np.arange(W, dtype=np.float32), wl_xs, wl_ys)


def rock():
    bg, protect, rock_wl_y = _scene()
    canvas = bg.copy()
    draw_sculpted_rock(canvas, rock_wl_y, protect)
    draw_rock_foam(canvas, rock_wl_y, protect)
    canvas[protect] = bg[protect]
    return canvas


def frames():
    bg, protect, rock_wl_y = _scene()
    return [render_frame(bg, protect, rock_wl_y, i) for i in range(6)]
