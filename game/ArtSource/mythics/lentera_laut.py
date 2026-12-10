"""
Lentera Laut risen, by Gemini Neon (approved for the project-3 mock): the great whale up beside the jetty's end, its calm
eye on Satria, soft lights in rows along its curve, its spout silver under the full moon, the plankton glowing in a road
across the sea, and Father's brass hook in the fold of its lip. Native 320x180, crisp flat colour bands, 1px #2a1b22 ink
outline on air silhouettes, painted over a capture of the full-moon night (bg/fullmoon-night-clean.png). paint() returns
the painted frame and where the hook sits; bake.py keeps only what it painted. The game draws the line to the hook
itself, so none is painted here.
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
# PALETTE — Full-moon night deep indigo, royal blue, teal-cyan, soft gold &
#           moon silver. Harmonious with fullmoon-night-clean.png, NEVER muddy black.
# =============================================================================
INK           = (42, 27, 34)       # #2a1b22 game ink rule

# Whale dorsal & flank skin (deep velvety indigo -> royal blue -> moonlit silver-blue)
WHALE_ABYSS   = (24, 28, 66)       # #181c42 deep shadowed under-flank & crevice
WHALE_DEEP    = (32, 38, 86)       # #202656 rich deep pelagic indigo
WHALE_DARK    = (44, 54, 114)      # #2c3672 noble midnight whale blue
WHALE_MID     = (60, 76, 146)      # #3c4c92 sculpted mid-flank indigo-blue
WHALE_LIGHT   = (88, 108, 180)     # #586cb4 moonlit pastel slate-blue upper flank
WHALE_HI      = (132, 156, 214)    # #849cd6 pale periwinkle moonlit crown
WHALE_RIM     = (204, 222, 248)    # #ccdef8 moon-silver wet dorsal rim
WHALE_SPEC    = (244, 248, 255)    # #f4f8ff crisp wet full-moon catchlight

# Countershaded ventral lower jaw, rorqual throat grooves & pale pectoral leading edge
PLEAT_GROOVE  = (26, 32, 74)       # #1a204a deep crisp throat-pleat crease
THROAT_DEEP   = (50, 64, 114)      # #324072 shadowed lower throat
THROAT_DARK   = (72, 92, 146)      # #485c92 mid-shadowed ventral throat
THROAT_MID    = (104, 128, 182)    # #6880b6 soft slate-blue throat pleat
THROAT_LIGHT  = (146, 172, 218)    # #92acda pale moonlit throat ridge
THROAT_HI     = (196, 216, 244)    # #c4d8f4 silver-blue lip & pleat highlight

# Baleen hint inside lip shadow
BALEEN_DARK   = (42, 44, 82)       # #2a2c52
BALEEN_MID    = (82, 92, 134)      # #525c86
BALEEN_HI     = (136, 148, 188)    # #8894bc

# Ancient chalky barnacles (moonlit cool ivory-slate)
BARN_CORE     = (48, 48, 82)       # #303052
BARN_SHADE    = (104, 112, 152)    # #687098
BARN_MID      = (166, 178, 212)    # #a6b2d4
BARN_HI       = (230, 238, 252)    # #e6eefc

# Bioluminescent lantern-lights, halos, plankton road & underwater glow
GLOW_ABYSS    = (24, 62, 104)      # #183e68 deep submerged cyan-indigo
GLOW_DEEP     = (32, 100, 134)     # #206486 submerged teal-cyan glow pool
GLOW_DARK     = (48, 146, 168)     # #3092a8 outer photophore halo / sea glow
GLOW_MID      = (88, 206, 210)     # #58ced2 bright pastel teal-cyan halo
GLOW_HI       = (162, 246, 234)    # #a2f6ea luminous sea-glass mint inner halo

LAMP_AMBER    = (232, 178, 92)     # #e8b25c warm golden lantern rim
LAMP_GOLD     = (250, 216, 122)    # #fad87a soft boat-lantern gold
LAMP_CORE     = (255, 250, 216)    # #fffad8 incandescent warm ivory-gold heart
LAMP_BOUNCE   = (240, 212, 148)    # #f0d494 warm jetty-lantern bounce on wet snout

# Gentle, serene ancient whale eye
EYE_SOCKET    = (24, 28, 64)       # #181c40 deep gentle orbital crease
EYE_PUPIL     = (22, 18, 38)       # #161226 calm dark pupil
EYE_IRIS_DARK = (42, 78, 112)      # #2a4e70 serene deep sea-teal iris
EYE_IRIS_MID  = (84, 154, 176)     # #549ab0 luminous soft cyan-blue iris
EYE_IRIS_GOLD = (234, 198, 118)    # #eac676 warm lantern reflection in lower iris
EYE_GLINT     = (255, 252, 236)    # #fffcec crisp serene catchlight

# Moonlit spout (blow), water sheets, foam & ripples
SPOUT_SHADOW  = (122, 142, 200)    # #7a8ec8 cool mist underside
SPOUT_MID     = (168, 190, 234)    # #a8beea pastel silver-blue mist
SPOUT_LIGHT   = (216, 230, 252)    # #d8e6fc bright moonlit silver mist
SPOUT_HI      = (246, 250, 255)    # #f6faff moon-silver spray plume
SPOUT_WARM    = (254, 252, 236)    # #fefcec direct full-moon rim glint

FOAM_SHADE    = (106, 132, 190)    # #6a84be
FOAM_MID      = (176, 200, 238)    # #b0c8ee
FOAM_HI       = (238, 246, 255)    # #eef6ff
FOAM_CYAN     = (132, 232, 224)    # #84e8e0 bioluminescent cyan-lit surf underside

DRIP_MID      = (124, 152, 210)    # #7c98d2
DRIP_HI       = (210, 228, 252)    # #d2e4fc
DRIP_CYAN     = (152, 240, 230)    # #98f0e6

# Submerged whale body & pectoral fin underwater
SUB_INDIGO    = (30, 40, 88)       # #1e2858 submerged whale shadow
SUB_TEAL      = (38, 86, 132)      # #265684 submerged backlit flank
SUB_FIN_MID   = (56, 118, 162)     # #3876a2 submerged pectoral blade
SUB_FIN_HI    = (118, 202, 218)    # #76cada pale glowing pectoral leading edge underwater

# Father's brass hook & fishing line
BRASS_HI      = (255, 242, 184)    # #fff2b8
BRASS_MID     = (245, 204, 102)    # #f5cc66
BRASS_DARK    = (166, 112, 46)     # #a6702e
LINE_COL      = (246, 238, 214)    # #f6eed6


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
    """Crisp flat stepped tint over a mask (used for bioluminescent sea & moon mist bands)."""
    m = mask & (~protect) if protect is not None else mask
    if not m.any():
        return
    c = np.array(col, dtype=np.float32)
    canvas[m] = np.clip(canvas[m].astype(np.float32) * (1.0 - alpha) + c * alpha, 0, 255).astype(np.uint8)


# =============================================================================
# FOREGROUND PROTECTION MASK — Keep Jetty, Boat, Arlo, Satria, Crate & Lantern crisp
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
# DETAIL HELPERS: BARNACLES, LANTERN PHOTOPHORES, DRIPS, BRASS HOOK
# =============================================================================
def draw_barnacle(canvas, cx, cy, size=1, clip_mask=None, protect=None):
    """Crisp pixel volcano barnacle lit from upper-right full moon."""
    if size == 1:
        pts = [
            (0, -1, BARN_HI), (1, -1, BARN_HI),
            (-1, 0, BARN_MID), (0, 0, BARN_CORE), (1, 0, BARN_HI),
            (-1, 1, BARN_SHADE), (0, 1, BARN_MID), (1, 1, BARN_SHADE),
        ]
    else:
        pts = [
            (0, -2, BARN_HI), (1, -2, BARN_HI),
            (-1, -1, BARN_MID), (0, -1, BARN_HI), (1, -1, BARN_HI), (2, -1, BARN_HI),
            (-2, 0, BARN_SHADE), (-1, 0, BARN_MID), (0, 0, BARN_CORE), (1, 0, BARN_CORE), (2, 0, BARN_MID),
            (-1, 1, BARN_SHADE), (0, 1, BARN_MID), (1, 1, BARN_SHADE),
        ]
    for dx, dy, col in pts:
        x, y = int(round(cx + dx)), int(round(cy + dy))
        if 0 <= x < W and 0 <= y < H:
            if (clip_mask is None or clip_mask[y, x]) and (protect is None or not protect[y, x]):
                canvas[y, x] = col


def draw_lantern_photophore(canvas, cx, cy, rx, ry, rot, body_mask, protect=None,
                            warm=True, air_glow=False):
    """
    Luminous jewel-like 'boat-lantern' photophore glowing softly along Lentera Laut's curved hide:
      - Clean stepped 3-band pastel teal-cyan halo (zero dark fried-egg ring!)
      - Warm soft-gold boat-lamp core with glowing incandescent ivory center (or pure cyan-mint for small star nodes)
    """
    halo_clip = (~protect) if (air_glow and protect is not None) else (body_mask & (~protect) if protect is not None else body_mask)
    h_outer = ell_mask(cx, cy, rx * 2.65, ry * 2.45, rot) & halo_clip
    h_mid   = ell_mask(cx, cy, rx * 1.80, ry * 1.68, rot) & body_mask
    h_inner = ell_mask(cx, cy, rx * 1.22, ry * 1.15, rot) & body_mask
    if protect is not None:
        h_mid &= ~protect
        h_inner &= ~protect

    blend_flat(canvas, h_outer, GLOW_DEEP, 0.34, protect=protect)
    blend_flat(canvas, h_outer & body_mask, GLOW_DARK, 0.36, protect=protect)
    blend_flat(canvas, h_mid,   GLOW_MID,  0.56, protect=protect)
    blend_flat(canvas, h_inner, GLOW_HI,   0.78, protect=protect)

    if warm:
        gold_m = ell_mask(cx, cy, max(0.85, rx * 0.78), max(0.75, ry * 0.74), rot) & body_mask
        core_m = ell_mask(cx, cy, max(0.50, rx * 0.44), max(0.45, ry * 0.42), rot) & body_mask
        if protect is not None:
            gold_m &= ~protect
            core_m &= ~protect
        canvas[gold_m] = LAMP_GOLD
        canvas[core_m] = LAMP_CORE
        # Subtle warm amber pixel glow right above/below large boat lamps
        if rx >= 2.2:
            put(canvas, cx, cy + ry * 0.95, LAMP_AMBER, protect)
    else:
        # Pure luminous sea-glass cyan-mint star-photophore
        core_m = ell_mask(cx, cy, max(0.55, rx * 0.55), max(0.50, ry * 0.50), rot) & body_mask
        if protect is not None:
            core_m &= ~protect
        canvas[core_m] = LAMP_CORE

    xi, yi = int(round(cx)), int(round(cy))
    if 0 <= xi < W and 0 <= yi < H and body_mask[yi, xi]:
        if protect is None or not protect[yi, xi]:
            canvas[yi, xi] = LAMP_CORE


def draw_brass_hook(canvas, hx, hy, protect=None):
    """Father's gleaming brass J-hook (matches approved neon_squid/turtle/serpent iconography)."""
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


def draw_water_sheet(canvas, pts, clip_mask, cyan_tint=False, protect=None):
    """Organic curved glistening water ribbon sheeting off the whale's curved back."""
    curve = catmull_rom(pts, steps=7)
    n = len(curve)
    for i, (x, y) in enumerate(curve):
        t = i / max(1, n - 1)
        xi, yi = int(round(x)), int(round(y))
        if 0 <= xi < W and 0 <= yi < H and clip_mask[yi, xi]:
            if protect is not None and protect[yi, xi]:
                continue
            # Break naturally into falling droplets near bottom
            if (i == n - 3 or i == n - 5) and n > 9:
                continue
            if cyan_tint and t > 0.35:
                col = DRIP_CYAN if (t > 0.65 or i % 2 == 0) else GLOW_MID
            else:
                col = DRIP_HI if (t < 0.28 or i == n - 1) else DRIP_MID
            canvas[yi, xi] = col


# =============================================================================
# MAIN COMPOSITION: LENTERA LAUT — RISE BEAT
# =============================================================================
def paint(spout=1.0, lean=0.0, fin=0.0, blink=0.0, glow=None, chop=0.0):
    """Paint the risen whale. The defaults are the baked still; the rest pose it for animation:
    spout scales the blow toward the blowhole (0 hides it) and lean bends it sideways; fin turns the
    pectoral fin in degrees at its tip, curling from a still shoulder (positive lifts the tip); blink closes the eye (0..1);
    glow is a time in seconds: a swell of light runs from head to tail once per 3.2 s breath; chop is the foam's phase."""
    bg = np.array(Image.open(BG_PATH).convert("RGB"), dtype=np.uint8)
    canvas = bg.copy()
    fg_protect = build_foreground_mask(bg)

    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)

    # Full moon at (250, 22) -> moonlight direction from upper-right
    MLX, MLY, MLZ = 0.22, -0.88, 0.42
    mll = math.sqrt(MLX * MLX + MLY * MLY + MLZ * MLZ)
    MLX /= mll; MLY /= mll; MLZ /= mll

    LLX, LLY = 204.0, 100.0

    # =========================================================================
    # WATERLINE PROFILE (organic rolling swell hugging the rising leviathan)
    # =========================================================================
    wl_xs = [0, 185, 198, 212, 232, 252, 272, 294, 320]
    wl_ys = [145, 145, 144, 146, 147, 148, 146, 145, 144]
    water_y = np.interp(np.arange(W, dtype=np.float32), wl_xs, wl_ys)
    below_water = yy >= water_y[None, :]

    # =========================================================================
    # LAYER 1: ORGANIC BIOLUMINESCENT PLANKTON ROAD FROM HORIZON TO JETTY
    # =========================================================================
    sea_only = (yy >= 73) & (~fg_protect)
    # Organic meandering sea-current centerline from far horizon (298, 74) -> jetty (176, 174)
    road_cx = (
        298.0
        - (yy - 73.0) * 1.15
        + 16.0 * np.sin((yy - 73.0) * 0.048)
        + 5.0 * np.cos((yy - 73.0) * 0.11)
    )
    road_half_w = 4.5 + (yy - 73.0) * 0.44
    # Feathered wavy edge perturbation so there is ZERO straight geometric border!
    edge_wobble = 0.24 * np.sin(yy * 0.37 + xx * 0.06) + 0.18 * np.cos(yy * 0.71 - xx * 0.09)
    road_dist = np.abs(xx - road_cx) / np.maximum(1.0, road_half_w) + edge_wobble

    moon_glint_bg = (bg[:, :, 0] > 215) & (bg[:, :, 1] > 215) & (bg[:, :, 2] > 200) & (yy < 144)

    # Crisp feathered horizontal sea-wash bands (alternating rows near edge for soft pixel feathering)
    road_outer = sea_only & (road_dist < 1.12) & (~moon_glint_bg) & ((road_dist < 0.88) | ((yy.astype(int) % 2) == 0))
    road_inner = sea_only & (road_dist < 0.60) & (~moon_glint_bg)
    blend_flat(canvas, road_outer, GLOW_DEEP, 0.30, protect=fg_protect)
    blend_flat(canvas, road_inner, GLOW_DARK, 0.38, protect=fg_protect)

    # Horizontal pixel-art bioluminescent wave-crest dashes along the plankton road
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

    # Gentle glowing plankton eddies lapping around the jetty end pilings (x=140..202)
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

    # =========================================================================
    # LAYER 2: COLOSSAL SUBMERGED WHALE BULK & CONTINUOUS UNDERWATER GLOW!
    # =========================================================================
    # Broad organic underwater bioluminescent glow pool beneath Lentera Laut
    sub_wobble = 0.08 * np.sin(yy * 0.42 + xx * 0.06)
    d_aura = np.hypot((xx - 266.0) / 96.0, (yy - 151.0) / 31.0) + sub_wobble
    blend_flat(canvas, below_water & (d_aura < 1.05), GLOW_ABYSS, 0.54, protect=fg_protect)
    blend_flat(canvas, below_water & (d_aura < 0.78), GLOW_DEEP,  0.52, protect=fg_protect)
    blend_flat(canvas, below_water & (d_aura < 0.54), GLOW_DARK,  0.46, protect=fg_protect)

    # Massive submerged whale torso & deep belly descending into the night sea
    sub_body_poly = catmull_rom([
        (194, 144), (205, 154), (226, 163), (258, 170), (294, 174), (324, 175),
        (324, 142), (194, 142),
    ], steps=10)
    sub_body = poly_mask(sub_body_poly) & below_water & (~fg_protect)
    blend_flat(canvas, sub_body, SUB_INDIGO, 0.62, protect=fg_protect)
    blend_flat(canvas, sub_body & (yy < water_y[None, :] + 10), SUB_TEAL, 0.34, protect=fg_protect)

    # Continuous undulating underwater bioluminescent glow ribbon & wave-broken golden shimmers
    # (NO bullseye circles — reads as true underwater light refracted by dark night ripples!)
    glow_band_y = 155.5 + 3.0 * np.sin((xx - 210.0) * 0.032)
    in_ribbon = sub_body & (np.abs(yy - glow_band_y) < 5.5) & (xx >= 216)
    blend_flat(canvas, in_ribbon, GLOW_MID, 0.34, protect=fg_protect)
    in_ribbon_core = sub_body & (np.abs(yy - glow_band_y) < 2.6) & (xx >= 224) & ((yy.astype(int) % 2) == 0)
    blend_flat(canvas, in_ribbon_core, GLOW_HI, 0.38, protect=fg_protect)

    # Soft wave-broken underwater gold & cyan reflections beneath the whale's glowing flank rows
    for y_row in range(150, 173, 2):
        for x_col in range(212, W - 2, 1):
            if not sub_body[y_row, x_col]:
                continue
            wave_p = math.sin(x_col * 0.19 + y_row * 0.7) + 0.6 * math.cos(x_col * 0.08 - y_row * 0.45)
            if wave_p > 1.08 and y_row < 166:
                canvas[y_row, x_col] = GLOW_HI if (y_row < 159) else GLOW_MID
            elif wave_p > 1.32 and x_col > 246 and y_row < 162:
                canvas[y_row, x_col] = LAMP_GOLD

    # =========================================================================
    # LAYER 3: TALL, AIRY, FEATHERED MOONLIT SILVER BLOW (TWIN-PLUME SPOUT!)
    #          Rises from blowhole at (241, 105) up to y≈38, lit by moon (250, 22)
    # =========================================================================
    # Instead of solid mushroom blobs, sculpt a graceful twin-fountain V-spout
    # that shoots taut & silver-bright from the blowhole, then feathers into two
    # translucent arching mist plumes dissolving into moonlit droplets!
    sw = 0.5 + 0.5 * spout

    def S(p):
        if spout == 1.0 and lean == 0.0:
            return p
        y = 105 + (p[1] - 105) * spout
        return (241 + (p[0] - 241) * sw + lean * (105 - y) / 60.0, y)

    def SY(y):
        return y if spout == 1.0 else 105 - (105 - y) * spout

    spout_outer = np.zeros((H, W), dtype=bool)
    spout_mid   = np.zeros((H, W), dtype=bool)
    spout_hi    = np.zeros((H, W), dtype=bool)

    # Twin graceful arcing streams: left plume arcs gently toward (217, 48), right plume toward (247, 46)
    # Kept cleanly left of the background cloud puff at (253, 47)!
    left_jet = catmull_rom([S(p) for p in [
        (240, 105), (239, 91), (236, 76), (232, 62), (225, 51), (217, 49)
    ]], steps=14)
    right_jet = catmull_rom([S(p) for p in [
        (242, 105), (242, 91), (242, 76), (242, 61), (244, 50), (247, 47)
    ]], steps=14)

    for jet, is_right in [(left_jet, False), (right_jet, True)]:
        n_j = len(jet)
        for i, (jx, jy) in enumerate(jet):
            t = i / max(1, n_j - 1)
            # Slender pressurized base widening softly into delicate feathered mist arches
            rx = 1.2 + (t ** 1.45) * 6.8
            ry = 1.8 + (t ** 1.30) * 4.4
            if spout != 1.0:
                rx *= sw
                ry *= sw
            if t > 0.72:
                # Feather & taper out gracefully at the drooping tips!
                fade = 1.0 - (t - 0.72) / 0.35
                rx *= max(0.35, fade)
                ry *= max(0.35, fade)
            spout_outer |= ell_mask(jx, jy, rx, ry)
            spout_mid   |= ell_mask(jx + (0.5 if is_right else 0.2), jy - 0.2, rx * 0.65, ry * 0.62)
            if is_right or t < 0.60:
                spout_hi |= ell_mask(jx + rx * 0.26, jy - 0.3, max(0.7, rx * 0.38), max(0.9, ry * 0.42))

    # Central rising core wisps connecting the V-fork (airy, NOT a thick solid blob)
    center_wisp = catmull_rom([S(p) for p in [(241, 104), (240, 86), (238, 68), (235, 53), (233, 44)]], steps=10)
    for i, (wx, wy) in enumerate(center_wisp):
        t = i / max(1, len(center_wisp) - 1)
        rx = (1.4 + t * 4.8 * (1.0 - 0.35 * t)) * (sw if spout != 1.0 else 1)
        ry = (2.0 + t * 3.4) * (sw if spout != 1.0 else 1)
        spout_outer |= ell_mask(wx, wy, rx, ry)
        if t < 0.78:
            spout_mid |= ell_mask(wx + 0.5, wy, rx * 0.58, ry * 0.55)

    moon_clear = ell_mask(250, 22, 15, 15)
    # Feather the upper outer mist with organic horizontal pixel wisps (zero hard cloud outline!)
    wisp_cut = (yy < SY(64)) & (((xx.astype(int) * 3 + yy.astype(int) * 5) % 7 == 0) & (~spout_mid))
    spout_clip = (yy <= 105) & (~fg_protect) & (~moon_clear) & (spout > 0)
    spout_outer = (spout_outer & spout_clip) & (~wisp_cut)
    spout_mid   = spout_mid & spout_clip
    spout_hi    = spout_hi & spout_clip

    base_dense = yy >= SY(76)
    blend_flat(canvas, spout_outer & (~base_dense), SPOUT_SHADOW, 0.34, protect=fg_protect)
    blend_flat(canvas, spout_outer & base_dense,    SPOUT_MID,    0.58, protect=fg_protect)
    blend_flat(canvas, spout_mid   & (~base_dense), SPOUT_LIGHT,  0.52, protect=fg_protect)
    blend_flat(canvas, spout_mid   & base_dense,    SPOUT_LIGHT,  0.78, protect=fg_protect)
    blend_flat(canvas, spout_hi    & (~base_dense), SPOUT_HI,     0.66, protect=fg_protect)
    blend_flat(canvas, spout_hi    & base_dense,    SPOUT_HI,     0.86, protect=fg_protect)

    # Bright silver-cream moonlit rim highlights on the right side facing the full moon (broken, airy!)
    spout_r_rim = spout_mid & (~np.roll(spout_mid, -1, 1)) & (xx >= 238 + lean * 0.15) & (yy <= SY(96)) & ((yy.astype(int) % 2) == 0)
    canvas[spout_r_rim] = SPOUT_WARM

    # Pressurized twin silver jet core rising directly out of the blowhole
    core_h = int(round(31 * spout))
    for ky in range(105 - core_h, 105):
        t = (105 - ky) / (31.0 * spout)
        bend = 0 if lean == 0.0 else int(round(lean * (105 - ky) / 60.0))
        px_l = int(round(240 - t * 1.4)) + bend
        px_r = int(round(242 + t * 0.4)) + bend
        put(canvas, px_l, ky, SPOUT_LIGHT if ky < SY(84) else SPOUT_HI, fg_protect)
        put(canvas, px_r, ky, SPOUT_WARM if ky > SY(86) else SPOUT_HI, fg_protect)
        if ky > SY(82):
            put(canvas, (px_l + px_r) // 2, ky, SPOUT_HI, fg_protect)

    # Delicate arching silver mist droplets fanning off the twin plume tips
    spray_droplets = [
        (212, 52), (209, 57), (213, 59), (217, 56), (215, 63), (220, 61), (223, 67),
        (220, 45), (226, 42), (232, 40), (238, 41), (243, 42), (247, 44),
        (249, 50), (250, 56), (247, 58), (249, 63), (246, 67),
        (228, 71), (245, 74), (235, 47),
    ]
    for sx, sy in (spray_droplets if spout > 0 else []):
        if spout != 1.0 or lean != 0.0:
            sx, sy = (int(round(v)) for v in S((sx, sy)))
        col = SPOUT_WARM if sx >= 238 else SPOUT_HI
        put(canvas, sx, sy, col, fg_protect)
        if sy < 58 and (sx + sy) % 2 == 0:
            put(canvas, sx, sy + 1, SPOUT_MID, fg_protect)

    # =========================================================================
    # LAYER 4: WHALE MAIN BODY SILHOUETTE — MONUMENTAL ANCIENT BALEEN WHALE
    # =========================================================================
    dorsal_pts = [
        (198, 132),  # noble rounded snout tip (cleanly clears jetty end at x=197!)
        (202, 125),  # sturdy front rostrum curve
        (212, 119),  # graceful gentle convex rostrum arch
        (224, 114),  # mid rostrum / proud brow sweep
        (234, 109),  # forehead rising toward blowhole boss
        (238, 105),  # front ridge of raised splashguard
        (243, 104),  # twin blowhole splashguard crest!
        (248, 106),  # rear slope of splashguard
        (253, 104),  # subtle anatomical nuchal hollow
        (264, 98),   # powerful swelling shoulders
        (278, 91),   # colossal arched whale back
        (296, 86),   # monumental broad mid-back crown
        (313, 85),   # vast back sweeping majestically off right edge
        (324, 87),
    ]
    ventral_pts = [
        (324, 154),
        (270, 154),
        (230, 153),
        (212, 149),
        (203, 144),  # sturdy rounded whale chin
        (198, 139),  # lower jaw front
        (197, 135),  # lower lip tuck beneath snout
        (198, 132),
    ]
    dorsal_curve = catmull_rom(dorsal_pts, steps=12)
    ventral_curve = catmull_rom(ventral_pts, steps=10)
    whale_poly = dorsal_curve + ventral_curve
    whale_mask = poly_mask(whale_poly) & (yy < water_y[None, :] + 1.0) & (~fg_protect)

    d_arr = np.array(dorsal_curve, dtype=np.float32)
    top_y_of_x = np.full(W, 180.0, dtype=np.float32)
    for px_x in range(195, W):
        idx = int(np.argmin(np.abs(d_arr[:, 0] - px_x)))
        top_y_of_x[px_x] = d_arr[idx, 1]

    # Long, gentle smiling baleen mouthline curve
    mouth_pts = [
        (198, 133),
        (207, 133),
        (218, 131),
        (229, 129),
        (239, 131),
        (246, 136),  # serene whale mouth corner right below/in front of eye!
    ]
    mouth_curve = catmull_rom(mouth_pts, steps=12)
    m_arr = np.array(mouth_curve, dtype=np.float32)

    throat_top = mouth_curve + [(254, 139), (262, 143), (267, 149)]
    throat_bot = [(267, 155), (206, 153), (198, 144), (196, 134)]
    throat_mask = poly_mask(throat_top + throat_bot) & whale_mask

    # =========================================================================
    # RICH SCULPTURAL 3D SHADING — DEEP PELAGIC INDIGO FLANK + MOONLIT CROWN!
    # =========================================================================
    wy_idx, wx_idx = np.nonzero(whale_mask)
    for y_i, x_i in zip(wy_idx, wx_idx):
        top_y = float(top_y_of_x[x_i])
        body_span = max(16.0, (water_y[x_i] + 6.0) - top_y)
        # Curvature parameter s in [0 (dorsal top), 1 (waterline flank)]
        s_frac = max(0.0, min(1.0, (y_i - top_y) / body_span))
        # Cylindrical angle theta from top crest (-pi/2) down around the broad vertical flank (+0.35)
        theta = -math.pi * 0.48 + s_frac * (math.pi * 0.62)
        ny = math.sin(theta)
        nz_cyl = math.cos(theta)
        # Slight horizontal taper toward snout on left
        u_head = max(-0.55, min(0.20, (x_i - 275.0) / 130.0))
        nx = u_head * 0.45
        nz = math.sqrt(max(0.06, nz_cyl * nz_cyl - nx * nx * 0.35))
        nlen = math.sqrt(nx * nx + ny * ny + nz * nz)
        nx /= nlen; ny /= nlen; nz /= nlen

        ndotl = nx * MLX + ny * MLY + nz * MLZ
        d_top = y_i - top_y

        if throat_mask[y_i, x_i]:
            # Countershaded silvery-slate ventral jaw & throat pleats (darker lower down!)
            if y_i > water_y[x_i] - 3.5:
                col = THROAT_DEEP
            elif ndotl > 0.32:
                col = THROAT_HI
            elif ndotl > 0.08:
                col = THROAT_LIGHT
            elif ndotl > -0.14:
                col = THROAT_MID
            else:
                col = THROAT_DARK
        else:
            # Rich deep-indigo whale flank with crisp moonlit upper crest so lanterns GLOW!
            if d_top < 1.8 and x_i >= 204:
                col = WHALE_SPEC if (240 <= x_i <= 312 and d_top < 1.05) else WHALE_RIM
            elif d_top < 4.5 and ndotl > 0.56:
                col = WHALE_HI
            elif ndotl > 0.62:
                col = WHALE_LIGHT
            elif ndotl > 0.34:
                col = WHALE_MID
            elif ndotl > 0.04:
                col = WHALE_DARK
            elif ndotl > -0.22:
                col = WHALE_DEEP
            else:
                col = WHALE_ABYSS

            # Subtle natural pelagic whale skin mottling on the mid-upper flank
            if d_top > 5.0 and x_i > 246 and y_i < 134:
                mottle = (math.sin(x_i * 0.13 + y_i * 0.09) *
                          math.cos(x_i * 0.06 - y_i * 0.17))
                if mottle > 0.62 and col == WHALE_DARK:
                    col = WHALE_MID
                elif mottle < -0.68 and col == WHALE_MID:
                    col = WHALE_DARK

        # Subtle warm golden bounce from jetty lantern (204, 100) ONLY on front wet snout rim
        if x_i < 222 and d_top < 2.2:
            ld = math.hypot(x_i - LLX, y_i - LLY)
            if ld < 36.0:
                col = LAMP_BOUNCE if d_top < 1.3 else WHALE_HI

        canvas[y_i, x_i] = col

    # =========================================================================
    # ANATOMICAL HEAD & BODY SCULPTING
    # =========================================================================

    # 1. Blowhole splashguard ridge & dark recessed twin nostril
    draw_polyline(canvas, [(237, 107), (241, 105), (247, 106)], WHALE_DEEP, clip_mask=whale_mask, protect=fg_protect)
    draw_polyline(canvas, [(239, 106), (244, 106)], INK, clip_mask=whale_mask, protect=fg_protect)
    draw_polyline(canvas, [(242, 104), (247, 105), (250, 106)], WHALE_SPEC, clip_mask=whale_mask, protect=fg_protect)
    draw_polyline(canvas, [(236, 108), (241, 107), (247, 108)], WHALE_HI, clip_mask=whale_mask, protect=fg_protect)

    # 2. Rostrum ridge line & sensory humpback tubercle bumps
    rostrum_ridge = catmull_rom([(201, 127), (213, 122), (226, 117), (239, 114), (250, 115)], steps=10)
    draw_polyline(canvas, rostrum_ridge, WHALE_LIGHT, clip_mask=whale_mask, protect=fg_protect)
    draw_polyline(canvas, [(x, y + 1) for x, y in rostrum_ridge], WHALE_DEEP, clip_mask=whale_mask, protect=fg_protect)

    for tx, ty in [(205, 124), (213, 120), (222, 116), (231, 112)]:
        put(canvas, tx, ty, WHALE_RIM, fg_protect)
        put(canvas, tx + 1, ty + 1, WHALE_DEEP, fg_protect)

    # 3. Long smiling baleen mouthline, sculpted lip roll & baleen comb
    draw_polyline(canvas, [(x, y + 1.4) for x, y in mouth_curve], THROAT_HI, clip_mask=whale_mask, protect=fg_protect)
    draw_polyline(canvas, [(x, y + 2.4) for x, y in mouth_curve], THROAT_LIGHT, clip_mask=whale_mask, protect=fg_protect)
    for lx_p, ly_p in mouth_curve[:22]:
        if lx_p < 224:
            put(canvas, lx_p, ly_p + 1, LAMP_BOUNCE, fg_protect)
    draw_polyline(canvas, [(x, y - 1.1) for x, y in mouth_curve], WHALE_ABYSS, clip_mask=whale_mask, protect=fg_protect)
    draw_polyline(canvas, mouth_curve, INK, clip_mask=whale_mask, protect=fg_protect)

    for bx in range(205, 227, 2):
        idx = int(np.argmin(np.abs(m_arr[:, 0] - bx)))
        by = int(round(m_arr[idx, 1]))
        if whale_mask[by, bx]:
            canvas[by, bx] = BALEEN_DARK if (bx % 4 == 0) else BALEEN_MID
            if by - 1 >= 0 and whale_mask[by - 1, bx] and bx % 4 == 0:
                canvas[by - 1, bx] = BALEEN_HI

    # 4. Crisp curved parallel ventral rorqual throat pleats (grooves!)
    pleat_curves = [
        [(200, 136), (211, 136), (225, 134), (238, 135), (249, 139), (258, 144)],
        [(201, 139), (213, 139), (227, 137), (241, 139), (253, 143), (261, 147)],
        [(204, 142), (216, 142), (231, 141), (244, 143), (256, 147)],
        [(208, 145), (222, 145), (236, 145), (248, 147)],
        [(215, 148), (229, 148), (242, 148)],
    ]
    for p_pts in pleat_curves:
        pc = catmull_rom(p_pts, steps=10)
        draw_polyline(canvas, [(x, y - 1) for x, y in pc], THROAT_HI, clip_mask=throat_mask, protect=fg_protect)
        draw_polyline(canvas, pc, PLEAT_GROOVE, clip_mask=throat_mask, protect=fg_protect)

    # 5. Gentle, Serene, Ancient Whale Eye at (244, 125) — hand-sculpted pixel by pixel!
    #    Arched kind upper lid, deep calm cetacean iris looking softly LEFT toward Satria,
    #    subtle warm lantern reflection in lower iris, ONE crisp serene catchlight!
    ex, ey = 244, 125
    # Soft arched supraorbital brow ridge curving gently over the eye (kind, NOT stern!)
    brow_curve = catmull_rom([(239, 124), (242, 121), (246, 121), (249, 123)], steps=8)
    draw_polyline(canvas, [(x, y - 1) for x, y in brow_curve], WHALE_LIGHT, clip_mask=whale_mask, protect=fg_protect)
    draw_polyline(canvas, brow_curve, WHALE_MID, clip_mask=whale_mask, protect=fg_protect)

    # Pixel-sculpted gentle almond whale eye
    eye_pixels = [
        # Upper arched eyelid crease (soft curve)
        (-2, -2, EYE_SOCKET), (-1, -2, EYE_SOCKET), (0, -2, EYE_SOCKET), (1, -2, EYE_SOCKET), (2, -2, EYE_SOCKET),
        # Upper eye row: dark calm pupil shifted slightly left + ONE crisp warm ivory catchlight!
        (-3, -1, EYE_SOCKET), (-2, -1, EYE_IRIS_DARK), (-1, -1, EYE_GLINT), (0, -1, EYE_PUPIL), (1, -1, EYE_IRIS_MID), (2, -1, EYE_IRIS_DARK), (3, -1, EYE_SOCKET),
        # Center eye row: velvety calm dark eye looking gently left toward Satria
        (-3,  0, EYE_SOCKET), (-2,  0, EYE_PUPIL), (-1,  0, EYE_PUPIL), (0,  0, EYE_PUPIL), (1,  0, EYE_IRIS_MID), (2,  0, EYE_IRIS_DARK), (3,  0, EYE_SOCKET),
        # Lower eye row: warm soft lantern-gold glint reflecting Satria's lamp!
        (-2,  1, EYE_SOCKET), (-1,  1, EYE_IRIS_GOLD), (0,  1, EYE_IRIS_GOLD), (1,  1, EYE_IRIS_DARK), (2,  1, EYE_SOCKET),
        # Soft kind lower eyelid highlight & ancient laugh-line crease
        (-2,  2, WHALE_LIGHT), (-1,  2, WHALE_LIGHT), (0,  2, WHALE_LIGHT), (1,  2, WHALE_LIGHT), (2,  2, WHALE_MID), (3,  1, WHALE_LIGHT), (4,  1, WHALE_DARK),
        (-1,  3, WHALE_ABYSS), (0,  3, WHALE_ABYSS), (1,  3, WHALE_ABYSS),
    ]
    lid = -2 + 3.0 * blink
    for dx, dy, ecol in eye_pixels:
        if blink > 0 and -2 <= dy <= 1 and abs(dx) <= 3:
            ecol = EYE_SOCKET if dy == round(lid) else (WHALE_MID if dy < lid else ecol)
        px_i, py_i = ex + dx, ey + dy
        if 0 <= px_i < W and 0 <= py_i < H and whale_mask[py_i, px_i]:
            put(canvas, px_i, py_i, ecol, fg_protect)

    # 6. Subtle weathered ancient sea-scars (delicate, organic, never competing with lights)
    scar_curves = [
        [(266, 104), (272, 102)],
        [(295, 98),  (302, 96)],
        [(290, 118), (297, 116)],
    ]
    for sc in scar_curves:
        c_sc = catmull_rom(sc, steps=5)
        draw_polyline(canvas, c_sc, WHALE_LIGHT, clip_mask=whale_mask, protect=fg_protect)

    # Ancient chalky barnacle clusters on rostrum, chin & upper shoulder
    for bx, by, bsz in [
        (203, 129, 1), (207, 127, 1), (202, 141, 1), (206, 143, 2), (211, 144, 1),
        (235, 110, 1), (261, 102, 1), (264, 104, 1), (292, 92, 1), (313, 90, 1),
    ]:
        draw_barnacle(canvas, bx, by, size=bsz, clip_mask=whale_mask, protect=fg_protect)

    # =========================================================================
    # LAYER 5: ROWS OF LUMINOUS BOAT-LANTERN PHOTOPHORES FOLLOWING CURVATURE!
    #          Clean jewel-like golden hearts in glowing pastel cyan-teal halos!
    # =========================================================================
    # Faint curved bioluminescent meridian trails linking the constellations along the ribcage
    row_paths = [
        [(211, 125), (223, 120), (235, 116), (247, 112), (260, 105), (275, 98), (292, 93), (310, 91), (322, 92)],
        [(255, 118), (271, 113), (288, 109), (305, 107), (320, 108)],
        [(274, 128), (289, 124), (304, 121), (317, 120)],
    ]
    for rp in row_paths:
        rc = catmull_rom(rp, steps=14)
        for i, (rx_p, ry_p) in enumerate(rc):
            if i % 2 == 0:
                xi, yi = int(round(rx_p)), int(round(ry_p))
                if 0 <= xi < W and 0 <= yi < H and whale_mask[yi, xi] and not fg_protect[yi, xi]:
                    blend_flat(canvas, ell_mask(xi, yi, 1.3, 0.9) & whale_mask, GLOW_DARK, 0.24, protect=fg_protect)

    # Hero Row 1 — Upper Dorsal Crest Row (foreshortened gently along curving back!)
    row1_lamps = [
        (256, 106, 1.9, 1.3, -0.35, True),
        (269, 99,  2.1, 1.4, -0.28, True),
        (284, 94,  2.3, 1.5, -0.18, True),
        (300, 91,  2.4, 1.5, -0.06, True),
        (315, 91,  2.2, 1.4,  0.04, True),
    ]
    # Hero Row 2 — Grand Mid-Flank Boat-Lantern Row (bright warm golden boat-lamps!)
    row2_lamps = [
        (257, 118, 2.0, 1.6, -0.22, True),
        (272, 113, 2.4, 1.9, -0.18, True),
        (288, 109, 2.7, 2.1, -0.12, True),
        (305, 107, 2.7, 2.1, -0.04, True),
        (319, 108, 2.4, 1.9,  0.05, True),
    ]
    # Hero Row 3 — Lower Flank Row (curving cleanly behind the pectoral shoulder!)
    row3_lamps = [
        (284, 125, 2.1, 1.7, -0.12, True),
        (300, 121, 2.3, 1.8, -0.05, True),
        (315, 120, 2.1, 1.7,  0.04, True),
        (296, 134, 1.9, 1.5, -0.06, True),
        (312, 133, 2.0, 1.6,  0.02, True),
    ]
    # Delicate Head & Rostrum Guiding Photophores + tiny secondary constellation star-pores
    head_and_stars = [
        (212, 125, 1.2, 0.9, -0.40, True),
        (223, 120, 1.4, 1.0, -0.36, True),
        (234, 116, 1.5, 1.1, -0.30, True),
        (246, 113, 1.6, 1.2, -0.22, True),
        # Tiny sparkling cyan-mint star-pores weaving between the boat-lanterns!
        (263, 102, 0.9, 0.7, -0.30, False),
        (277, 96,  0.9, 0.7, -0.20, False),
        (292, 92,  0.9, 0.7, -0.10, False),
        (264, 115, 1.0, 0.8, -0.20, False),
        (280, 111, 1.0, 0.8, -0.14, False),
        (296, 108, 1.0, 0.8, -0.08, False),
        (312, 107, 1.0, 0.8,  0.00, False),
        (292, 123, 0.9, 0.7, -0.08, False),
        (308, 120, 0.9, 0.7,  0.00, False),
    ]


    def lamp(cv, cx, cy, rx, ry, rot, *a, **k):
        if glow is not None:
            f = 1 + 0.3 * math.sin(2 * math.pi * glow / 3.2 - (cx - 200) * 0.07)
            rx, ry = rx * f, ry * f
        draw_lantern_photophore(cv, cx, cy, rx, ry, rot, *a, **k)

    for cx_l, cy_l, rx_l, ry_l, rot_l, is_w in head_and_stars:
        lamp(canvas, cx_l, cy_l, rx_l, ry_l, rot_l, whale_mask,
                                protect=fg_protect, warm=is_w)
    for cx_l, cy_l, rx_l, ry_l, rot_l, is_w in row1_lamps:
        lamp(canvas, cx_l, cy_l, rx_l, ry_l, rot_l, whale_mask,
                                protect=fg_protect, warm=is_w, air_glow=True)
    for cx_l, cy_l, rx_l, ry_l, rot_l, is_w in row2_lamps:
        lamp(canvas, cx_l, cy_l, rx_l, ry_l, rot_l, whale_mask,
                                protect=fg_protect, warm=is_w)
    for cx_l, cy_l, rx_l, ry_l, rot_l, is_w in row3_lamps:
        lamp(canvas, cx_l, cy_l, rx_l, ry_l, rot_l, whale_mask,
                                protect=fg_protect, warm=is_w)

    # =========================================================================
    # LAYER 6: BOLD, LONG WING-LIKE HUMPBACK PECTORAL FIN AT & THROUGH WATERLINE!
    # =========================================================================
    # Sweeps proudly from the muscular shoulder (272, 129) forward-left ABOVE the foam
    # with unmistakable scalloped moonlit leading-edge knobs & barnacles, slicing
    # gracefully into the bioluminescent sea at x≈236 and gliding underwater to (206, 166)!
    def R(p):  # the fin curls: its shoulder stays on the flank, its blade bends more toward the tip
        if fin == 0.0:
            return p
        a = math.radians(-fin * min(1.0, max(0.0, (280.0 - p[0]) / 70.0)) ** 1.3)
        dx, dy = p[0] - 274, p[1] - 129
        return (274 + dx * math.cos(a) - dy * math.sin(a), 129 + dx * math.sin(a) + dy * math.cos(a))

    pec_lead = catmull_rom([R(p) for p in [
        (274, 129),  # strong pectoral shoulder insertion on flank
        (260, 132),  # raised sweeping proximal leading edge
        (246, 136),  # broad scalloped mid-blade clearly above waterline!
        (233, 142),  # slicing down into the rolling surf
        (219, 152),  # sweeping wing blade underwater
        (206, 164),  # graceful tapered humpback pectoral tip underwater!
    ]], steps=14)
    pec_trail = catmull_rom([R(p) for p in [
        (206, 164),
        (215, 166),
        (234, 159),
        (256, 151),
        (276, 144),
        (289, 138),
    ]], steps=14)
    pec_poly = pec_lead + pec_trail + [(274, 129)]
    pec_mask = poly_mask(pec_poly) & (~fg_protect)

    pec_wl = np.interp(np.arange(W, dtype=np.float32),
                       [0, 224, 240, 256, 276, 320],
                       [148, 148, 148, 147, 146, 145])
    pec_above = pec_mask & (yy < pec_wl[None, :])
    pec_below = pec_mask & (yy >= pec_wl[None, :])

    # Sculpted shoulder shadow recess on the flank right behind/under the fin insertion
    shoulder_shd = ell_mask(272, 132, 13, 5, -0.22) & whale_mask & (~pec_above)
    canvas[shoulder_shd] = WHALE_ABYSS

    # Paint ABOVE-WATER pectoral wing (bright moonlit scalloped leading edge + deep indigo trailing blade!)
    lead_arr = np.array(pec_lead, dtype=np.float32)
    pa_ys, pa_xs = np.nonzero(pec_above)
    for y_i, x_i in zip(pa_ys, pa_xs):
        d2 = (lead_arr[:, 0] - x_i) ** 2 + (lead_arr[:, 1] - y_i) ** 2
        d_lead = math.sqrt(float(d2.min()))
        if d_lead < 1.9:
            col = WHALE_RIM
        elif d_lead < 3.6:
            col = THROAT_HI
        elif d_lead < 6.0:
            col = WHALE_LIGHT
        elif d_lead < 9.0:
            col = WHALE_MID
        elif d_lead < 12.0:
            col = WHALE_DARK
        else:
            col = WHALE_DEEP
        canvas[y_i, x_i] = col

    # Iconic scalloped humpback tubercles & ancient barnacles along the pectoral leading edge!
    for k_x, k_y in [(267, 131), (258, 133), (249, 136), (241, 139), (234, 143)]:
        k_rot = -0.35
        if fin != 0.0:
            k_rot -= math.radians(fin * min(1.0, max(0.0, (280.0 - k_x) / 70.0)) ** 1.3)
            k_x, k_y = (int(round(v)) for v in R((k_x, k_y)))
        km = ell_mask(k_x, k_y, 2.2, 1.4, k_rot) & pec_above
        canvas[km] = WHALE_SPEC
        if k_x >= 241:
            draw_barnacle(canvas, k_x + 1, k_y + 2, size=1, clip_mask=pec_above, protect=fg_protect)

    # Subtle glowing photophore line accenting the pectoral shoulder
    lamp(canvas, *R((264, 137)), 1.4, 1.0, -0.30, pec_above,
                            protect=fg_protect, warm=True)
    lamp(canvas, *R((253, 141)), 1.1, 0.8, -0.35, pec_above,
                            protect=fg_protect, warm=False)

    # Paint SUBMERGED pectoral wing tip cleanly readable as a broad curved whale flipper underwater!
    pb_ys, pb_xs = np.nonzero(pec_below)
    for y_i, x_i in zip(pb_ys, pb_xs):
        d2 = (lead_arr[:, 0] - x_i) ** 2 + (lead_arr[:, 1] - y_i) ** 2
        d_lead = math.sqrt(float(d2.min()))
        depth = y_i - pec_wl[x_i]
        # Subtle scalloped tubercle glints along the submerged leading edge (NOT a rigid thin line!)
        scallop = 0.7 * math.sin(x_i * 0.65)
        if d_lead < (2.4 + scallop) and depth < 17:
            col = SUB_FIN_HI
            alpha = 0.64
        elif d_lead < 5.8 and depth < 19:
            col = SUB_FIN_MID
            alpha = 0.74
        else:
            col = SUB_INDIGO
            alpha = 0.72
        canvas[y_i, x_i] = np.clip(
            canvas[y_i, x_i].astype(np.float32) * (1.0 - alpha) + np.array(col, np.float32) * alpha,
            0, 255
        ).astype(np.uint8)

    # =========================================================================
    # LAYER 7: NATURAL CURVED WATER SHEETS & CRISP 1PX #2a1b22 INK OUTLINE
    # =========================================================================
    # Organic curved water ribbons sheeting BETWEEN the lantern rows (never slicing through gold cores!)
    water_sheets = [
        ([(216, 123), (215, 126), (215, 129)], False),
        ([(231, 114), (230, 118), (230, 121)], False),
        ([(250, 108), (250, 113), (251, 117)], False),
        ([(264, 103), (263, 107), (263, 111)], True),
        ([(278, 95),  (277, 101), (277, 106)], False),
        ([(280, 115), (280, 121), (281, 126)], True),
        ([(293, 90),  (292, 96),  (292, 102)], False),
        ([(295, 114), (295, 120), (296, 126)], True),
        ([(309, 89),  (308, 95),  (308, 101)], False),
        ([(310, 113), (310, 119), (311, 125)], True),
        ([(224, 136), (224, 140), (225, 143)], False),
    ]
    for r_pts, is_cyan in water_sheets:
        draw_water_sheet(canvas, r_pts, whale_mask & (~pec_above), cyan_tint=is_cyan, protect=fg_protect)

    # Crisp 1px #2a1b22 INK outline ONLY on outer air silhouettes (ZERO ink along waterline!)
    air_body = whale_mask | pec_above
    body_ink = outer_edge(air_body) & (yy < water_y[None, :] - 0.5) & (~fg_protect)
    # Crisp ink crease separating the overlapping pectoral fin leading edge from the whale's flank
    pec_top_ink = outer_edge(pec_above) & whale_mask & (yy < pec_wl[None, :] - 1.0) & (~fg_protect)
    pec_top_ink &= (xx <= 274)
    canvas[body_ink] = INK
    canvas[pec_top_ink] = INK

    # =========================================================================
    # LAYER 8: ROLLING WATERLINE FOAM & ORGANIC SURFACE RIPPLES
    # =========================================================================
    for x_i in range(193, W):
        wl = float(water_y[x_i])
        bow_boost = 1.6 * math.exp(-((x_i - 200.0) / 9.0) ** 2)
        pec_boost = 2.1 * math.exp(-((x_i - 235.0) / 13.0) ** 2)
        roll = 0.9 * math.sin(x_i * 0.36 + chop) + 0.6 * math.cos(x_i * 0.74 + 1.1 - 1.3 * chop)
        crest_h = 1.6 + bow_boost + pec_boost + 0.75 * roll
        bot_h   = 2.4 + 0.7 * math.sin(x_i * 0.27 + 0.7 * chop) + pec_boost * 0.5

        if x_i < 199:
            env = (x_i - 193.0) / 6.0
            crest_h *= env
            bot_h *= env

        y0 = max(0, int(round(wl - crest_h)))
        y1 = min(H - 1, int(round(wl + bot_h)))
        for y_i in range(y0, y1 + 1):
            if fg_protect[y_i, x_i]:
                continue
            d = y_i - (wl - crest_h)
            if d < 1.25:
                canvas[y_i, x_i] = FOAM_HI
            elif d < 2.45:
                canvas[y_i, x_i] = FOAM_MID
            elif d < 3.6:
                canvas[y_i, x_i] = FOAM_CYAN if ((x_i + y_i) % 3 != 0) else FOAM_SHADE
            else:
                if (x_i + y_i * 3) % 4 < 2:
                    canvas[y_i, x_i] = GLOW_MID if ((x_i // 2) % 2 == 0) else FOAM_SHADE

    # Crisp surface spray droplets hopping above the bow-wave & pectoral fin break
    for sx, sy, col in [
        (194, 139, FOAM_HI), (196, 137, FOAM_MID), (204, 141, FOAM_HI),
        (229, 142, FOAM_HI), (233, 139, FOAM_CYAN), (239, 141, FOAM_HI),
        (246, 143, FOAM_MID), (225, 145, FOAM_CYAN), (288, 141, FOAM_HI),
    ]:
        put(canvas, sx, sy, col, fg_protect)

    # Organic broken horizontal-curved surface ripples (matching game water language — NO rigid circles!)
    ripple_dashes = [
        (196, 151, 9, FOAM_MID), (210, 152, 11, FOAM_CYAN), (226, 153, 8, FOAM_MID),
        (242, 152, 10, FOAM_CYAN), (258, 151, 12, FOAM_MID), (278, 150, 11, FOAM_CYAN), (298, 149, 13, FOAM_MID),
        (186, 156, 8, FOAM_SHADE), (202, 157, 10, GLOW_MID), (222, 158, 12, FOAM_SHADE),
        (246, 158, 9, GLOW_MID), (266, 157, 11, FOAM_SHADE), (288, 156, 13, GLOW_MID), (308, 156, 9, FOAM_SHADE),
        (194, 163, 7, GLOW_DARK), (216, 165, 10, GLOW_MID), (238, 166, 11, FOAM_SHADE),
        (262, 166, 12, GLOW_MID), (286, 165, 10, FOAM_SHADE), (306, 164, 10, GLOW_DARK),
        (224, 171, 8, GLOW_DARK), (250, 172, 11, GLOW_MID), (276, 172, 10, GLOW_DARK), (300, 171, 9, GLOW_MID),
    ]
    for rx0, ry0, rlen, rcol in ripple_dashes:
        for k in range(rlen):
            gx = rx0 + k
            if 0 <= gx < W and not fg_protect[ry0, gx]:
                if k == 0 or k == rlen - 1:
                    put(canvas, gx, ry0, FOAM_SHADE if rcol == FOAM_MID else GLOW_DARK, fg_protect)
                else:
                    canvas[ry0, gx] = rcol

    # =========================================================================
    # LAYER 9: SATRIA'S FISHING LINE & FATHER'S BRASS HOOK ON WHALE'S LIP FOLD!
    #          Runs from rod tip (206, 101) to brass hook at (222, 130)
    # =========================================================================
    hook_x, hook_y = 222, 130
    draw_brass_hook(canvas, hook_x, hook_y, protect=fg_protect)

    return canvas, (hook_x, hook_y)
