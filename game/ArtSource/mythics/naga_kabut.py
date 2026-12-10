"""
Naga Kabut, the dragon in the morning fog, risen beside the jetty: Gemini Neon's approved drawing for the project-3 mock
(docs/superpowers/specs/2026-12-09-project-3-rest-mock.html), painted in code at the fishing scene's 320 x 180 over a
capture of its foggy morning (bg/fog-morning.png). paint() returns the painted frame and where Father's brass hook sits
in his jaw; bake.py keeps only what it painted. The game draws the line to the hook itself, so none is painted here.
"""
import math
import os
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

W, H = 320, 180
HERE = os.path.dirname(os.path.abspath(__file__))
BG_PATH = os.path.join(HERE, "bg", "fog-morning.png")

# =============================================================================
# PALETTE — Pastel pre-dawn foggy morning harmonious (NEVER muddy or black)
# =============================================================================
INK         = (42, 27, 34)       # #2a1b22 game ink rule
INK_FAR     = (78, 72, 80)       # #4e4850 fog-softened ink for far rising body

# Foreground jade-teal dragon scales (6 crisp sculptural bands)
SCALE_DEEP  = (30, 60, 76)       # #1e3c4c deep sea-slate core shadow
SCALE_DARK  = (44, 88, 100)      # #2c5864 shadowed ocean jade
SCALE_MID   = (64, 126, 128)     # #407e80 rich sea-dragon jade
SCALE_LIGHT = (98, 168, 152)     # #62a898 sunlit pastel verdigris-jade
SCALE_HI    = (148, 210, 186)    # #94d2ba bright morning sea-jade
SCALE_SPEC  = (206, 240, 218)    # #cef0da pale wet seafoam rim catchlight
SCALE_RAMP  = [SCALE_DEEP, SCALE_DARK, SCALE_MID, SCALE_LIGHT, SCALE_HI, SCALE_SPEC]

# Far rising trunk scales (shifted cleanly into the warm ivory pre-dawn fog)
FAR_DEEP    = (78, 104, 116)     # #4e6874
FAR_DARK    = (98, 130, 138)     # #62828a
FAR_MID     = (122, 158, 160)    # #7a9ea0
FAR_LIGHT   = (152, 188, 180)    # #98bcb4
FAR_HI      = (188, 216, 202)    # #bcd8ca
FAR_SPEC    = (220, 236, 224)    # #dcece0
FAR_RAMP    = [FAR_DEEP, FAR_DARK, FAR_MID, FAR_LIGHT, FAR_HI, FAR_SPEC]

# Ridged pale belly scutes (foreground & far)
BELLY_SEAM  = (84, 88, 82)       # #545852 crisp inter-plate crease
BELLY_DEEP  = (142, 136, 108)    # #8e886c shaded plate bevel
BELLY_MID   = (194, 186, 146)    # #c2ba92 warm buff-ivory scute
BELLY_LIGHT = (230, 222, 184)    # #e6deb8 lit pale cream scute
BELLY_HI    = (248, 244, 218)    # #f8f4da bright sunlit scute ridge
BELLY_RAMP  = [BELLY_SEAM, BELLY_DEEP, BELLY_MID, BELLY_LIGHT, BELLY_HI]

FBELLY_SEAM  = (136, 138, 130)
FBELLY_DEEP  = (178, 174, 152)
FBELLY_MID   = (212, 208, 182)
FBELLY_LIGHT = (234, 230, 208)
FBELLY_HI    = (246, 244, 228)
FBELLY_RAMP  = [FBELLY_SEAM, FBELLY_DEEP, FBELLY_MID, FBELLY_LIGHT, FBELLY_HI]

# Rose-coral spiny dorsal frill & cranial crest (foreground & far)
FRILL_DEEP  = (106, 44, 72)      # #6a2c48 deep plum-coral shadow
FRILL_DARK  = (154, 68, 96)      # #9a4460 rich rose-coral
FRILL_MID   = (204, 108, 126)    # #cc6c7e luminous pastel rose
FRILL_LIGHT = (234, 154, 162)    # #ea9aa2 sun-translucent coral web
FRILL_HI    = (250, 208, 202)    # #fad0ca pale backlit coral rim & spine
FRILL_RAMP  = [FRILL_DEEP, FRILL_DARK, FRILL_MID, FRILL_LIGHT, FRILL_HI]

FFRILL_DEEP  = (146, 98, 116)
FFRILL_DARK  = (180, 120, 136)
FFRILL_MID   = (214, 152, 162)
FFRILL_LIGHT = (234, 186, 190)
FFRILL_HI    = (246, 218, 216)
FFRILL_RAMP  = [FFRILL_DEEP, FFRILL_DARK, FFRILL_MID, FFRILL_LIGHT, FFRILL_HI]

# Swept-back ancient antler horns (weathered ivory-bone)
HORN_DEEP   = (100, 88, 78)      # #64584e
HORN_DARK   = (144, 130, 112)    # #908270
HORN_MID    = (194, 182, 154)    # #c2b69a
HORN_LIGHT  = (228, 220, 192)    # #e4dcc0
HORN_HI     = (248, 244, 224)    # #f8f4e0

# Gaping mouth, fleshy gums, forked tongue & lethal fangs
MOUTH_VOID  = (56, 24, 44)       # #38182c deep plum-wine throat (never black!)
MOUTH_DEEP  = (78, 32, 54)       # #4e2036 inner palate shadow
GUM_DARK    = (112, 42, 68)      # #702a44
GUM_MID     = (164, 68, 94)      # #a4445e
GUM_LIGHT   = (210, 112, 130)    # #d27082
GUM_HI      = (238, 162, 170)    # #eea2aa
TONGUE_DARK = (128, 46, 74)
TONGUE_MID  = (186, 84, 108)
TONGUE_HI   = (228, 138, 152)

FANG_DEEP   = (132, 122, 118)    # #847a76 recessed far teeth
FANG_SHADE  = (182, 174, 160)    # #b6aea0 shaded bevel
FANG_MID    = (228, 222, 204)    # #e4decc ivory tooth body
FANG_HI     = (252, 250, 240)    # #fcfaf0 razor highlight

# Glowing amber eye with vertical slit pupil
EYE_SOCKET  = (28, 40, 54)       # #1c2836 shadowed deep orbital recess
EYE_RIM     = (156, 72, 26)      # #9c481a burning copper outer limbus
EYE_MID     = (226, 146, 40)     # #e29228 molten amber
EYE_BRIGHT  = (250, 208, 86)     # #fad056 glowing gold iris
EYE_CORE    = (255, 248, 180)    # #fff8b4 incandescent inner ring
EYE_GLINT   = (255, 253, 240)    # #fffdf0 crisp catchlight

# Pre-dawn fog, sea, submerged mass, foam & streaming water
FOG_WARM    = (237, 234, 227)    # #edeae3 exact horizon fog of fog-morning-clean.png
FOG_PALE    = (246, 244, 238)    # #f6f4ee bright sunlit upper mist
FOG_COOL    = (214, 224, 236)    # #d6e0ec cool sea-mist bank
FOG_BREATH  = (244, 248, 246)    # #f4f8f6 chilled mist wisp from nostril

SUB_DEEP    = (62, 92, 138)      # #3e5c8a submerged body shadow under morning sea
SUB_MID     = (82, 114, 162)     # #5272a2 shallower submerged coil
SEA_GLINT   = (156, 186, 228)    # #9cbae4 calm morning sea surface glint
SEA_SPARKLE = (232, 236, 240)    # #e8ecf0 pale sunlit water dash

FOAM_HI     = (248, 248, 244)    # #f8f8f4
FOAM_MID    = (214, 224, 234)    # #d6e0ea
FOAM_SHADE  = (154, 178, 208)    # #9ab2d0
DRIP_HI     = (240, 248, 248)    # #f0f8f8
DRIP_MID    = (176, 208, 222)    # #b0d0de

# Father's brass hook & fishing line
BRASS_HI    = (255, 244, 186)    # #fff4ba
BRASS_MID   = (247, 207, 106)    # #f7cf6a
BRASS_DARK  = (168, 114, 46)     # #a8722e
LINE_COL    = (248, 240, 214)    # #f8f0d6
LINE_SHADE  = (188, 176, 148)    # #bcb094 subtle line contrast against bright fog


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
    x = curve[lo][0] * (1.0 - f) + curve[hi][0] * f
    y = curve[lo][1] * (1.0 - f) + curve[hi][1] * f
    a = curve[max(0, lo - 2)]
    b = curve[min(len(curve) - 1, hi + 2)]
    tx, ty = b[0] - a[0], b[1] - a[1]
    L = math.hypot(tx, ty) or 1.0
    return x, y, tx / L, ty / L, s / max(1e-6, cum[-1])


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
    """Crisp flat color tint over a mask (used ONLY for stepped mist bands / submerged sea)."""
    m = mask & (~protect) if protect is not None else mask
    if not m.any():
        return
    c = np.array(col, dtype=np.float32)
    canvas[m] = np.clip(canvas[m].astype(np.float32) * (1.0 - alpha) + c * alpha, 0, 255).astype(np.uint8)


# =============================================================================
# FOREGROUND PROTECTION MASK — Keep Jetty, Boat, Ants, Crate, Rod & Lantern crisp
# =============================================================================
def build_foreground_mask(bg):
    fg = np.zeros((H, W), dtype=bool)

    def is_sea_or_fog(r, g, b):
        if b > r + 14 and b > g + 6:
            return True
        if r > 205 and g > 205 and b > 195:
            return True
        if abs(r - g) < 12 and abs(g - b) < 18 and r > 175:
            return True
        return False

    for y in range(H):
        for x in range(W):
            r, g, b = int(bg[y, x, 0]), int(bg[y, x, 1]), int(bg[y, x, 2])
            if x <= 197 and 120 <= y <= 124:
                fg[y, x] = True
                continue
            if 191 <= x <= 197 and 88 <= y <= 124:
                fg[y, x] = True
                continue
            if 197 <= x <= 207 and 91 <= y <= 107:
                if not is_sea_or_fog(r, g, b):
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
                if not is_sea_or_fog(r, g, b):
                    fg[y, x] = True
                    continue
            if 98 <= x <= 192 and 86 <= y <= 121:
                if not is_sea_or_fog(r, g, b):
                    fg[y, x] = True
                    continue
                if (114 <= x <= 126 or 172 <= x <= 188) and 98 <= y <= 109 and r > 230 and g > 230 and b > 225:
                    fg[y, x] = True
                    continue
    return fg


# =============================================================================
# CRISP SCULPTED PRE-DAWN FOG BANKS & BILLOWING MIST TONGUES (Zero blur!)
# =============================================================================
def draw_billowing_mist_ribbon(canvas, puffs, base_y, col_outer, col_core, alpha_outer=0.34, alpha_core=0.46, protect=None):
    """Sculpted pixel-art billowing mist bank (flat bottom, undulating organic cloud-puffs on top)."""
    outer = np.zeros((H, W), dtype=bool)
    core = np.zeros((H, W), dtype=bool)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    for cx, cy, rx, ry in puffs:
        outer |= ell_mask(cx, cy, rx, ry)
        core |= ell_mask(cx, cy + ry * 0.14, rx * 0.72, ry * 0.56)
    wave_bot = base_y + 1.4 * np.sin(xx * 0.08)
    outer &= (yy <= wave_bot)
    core &= (yy <= wave_bot - 1.5)
    blend_flat(canvas, outer & ~core, col_outer, alpha_outer, protect=protect)
    blend_flat(canvas, core, col_core, alpha_core, protect=protect)


# =============================================================================
# CONTINUOUS SPINY WEBBED ROSE-CORAL DORSAL FRILL
# =============================================================================
def draw_dorsal_frill(
    canvas,
    pts,
    r_fn,
    side,
    ramp,
    spine_spacing=11.0,
    spine_len_fn=None,
    sweep_bias=0.65,
    start_t=0.05,
    end_t=0.95,
    waterline_y_fn=None,
    ink_col=INK,
    protect=None,
    body_mask_clip=None,
):
    """Draw a continuous scalloped webbed dorsal fin-frill with curved spine rays."""
    curve = catmull_rom(pts, steps=18)
    cum = curve_lengths(curve)
    total_len = cum[-1]

    if spine_len_fn is None:
        spine_len_fn = lambda t: 11.0

    spines = []
    s = total_len * start_t
    s_end = total_len * end_t
    while s <= s_end:
        x, y, tx, ty, t = sample_arclen(curve, cum, s)
        nx, ny = -ty * side, tx * side
        r = r_fn(t)
        flen = spine_len_fn(t)
        bx = x + nx * (r - 2.4)
        by = y + ny * (r - 2.4)
        mx = x + nx * (r + flen * 0.54) + tx * (flen * sweep_bias * 0.35)
        my = y + ny * (r + flen * 0.54) + ty * (flen * sweep_bias * 0.35)
        ex = x + nx * (r + flen) + tx * (flen * sweep_bias)
        ey = y + ny * (r + flen) + ty * (flen * sweep_bias)
        spines.append((bx, by, mx, my, ex, ey, t, nx, ny))
        s += spine_spacing

    if len(spines) < 2:
        return np.zeros((H, W), dtype=bool)

    frill_mask = np.zeros((H, W), dtype=bool)
    web_outer_band = np.zeros((H, W), dtype=bool)
    web_inner_band = np.zeros((H, W), dtype=bool)
    web_deep_band = np.zeros((H, W), dtype=bool)

    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)

    for i in range(len(spines) - 1):
        b0x, b0y, m0x, m0y, e0x, e0y, t0, nx0, ny0 = spines[i]
        b1x, b1y, m1x, m1y, e1x, e1y, t1, nx1, ny1 = spines[i + 1]

        sc_x = 0.5 * (e0x + e1x) - 0.5 * (nx0 + nx1) * 4.2
        sc_y = 0.5 * (e0y + e1y) - 0.5 * (ny0 + ny1) * 4.2
        scallop = catmull_rom([(e0x, e0y), (sc_x, sc_y), (e1x, e1y)], steps=6)

        panel_pts = [(b0x, b0y), (m0x, m0y)] + scallop + [(m1x, m1y), (b1x, b1y)]
        pm = poly_mask(panel_pts)
        if waterline_y_fn is not None:
            wy = np.array([waterline_y_fn(x_i) for x_i in range(W)], dtype=np.float32)
            pm &= (yy < wy[None, :])
        if protect is not None:
            pm &= ~protect
        if body_mask_clip is not None:
            pm &= ~body_mask_clip

        frill_mask |= pm

        m_mid_x = 0.5 * (m0x + m1x) - 0.5 * (nx0 + nx1) * 1.4
        m_mid_y = 0.5 * (m0y + m1y) - 0.5 * (ny0 + ny1) * 1.4
        inner_pts = [(b0x, b0y), (m0x, m0y), (m_mid_x, m_mid_y), (m1x, m1y), (b1x, b1y)]
        web_inner_band |= (poly_mask(inner_pts) & pm)

        d_mid_x = 0.5 * (b0x + b1x) + 0.5 * (nx0 + nx1) * 3.0
        d_mid_y = 0.5 * (b0y + b1y) + 0.5 * (ny0 + ny1) * 3.0
        deep_pts = [(b0x, b0y), (0.65 * b0x + 0.35 * m0x, 0.65 * b0y + 0.35 * m0y),
                    (d_mid_x, d_mid_y),
                    (0.65 * b1x + 0.35 * m1x, 0.65 * b1y + 0.35 * m1y), (b1x, b1y)]
        web_deep_band |= (poly_mask(deep_pts) & pm)
        web_outer_band |= (pm & ~web_inner_band)

    canvas[frill_mask] = ramp[2]
    canvas[web_outer_band] = ramp[3]
    canvas[web_inner_band] = ramp[1]
    canvas[web_deep_band] = ramp[0]

    outer_px = frill_mask & ~ndimage.binary_erosion(frill_mask)
    canvas[outer_px & web_outer_band] = ramp[4]

    for (bx, by, mx, my, ex, ey, t, nx, ny) in spines:
        ray = catmull_rom([(bx, by), (mx, my), (ex, ey)], steps=8)
        draw_polyline(canvas, [(x, y + 1) for x, y in ray], ramp[0], clip_mask=frill_mask, protect=protect)
        draw_polyline(canvas, ray, ramp[4], clip_mask=frill_mask, protect=protect)
        for px_i, py_i in [(ex, ey), (ex + nx * 1.0, ey + ny * 1.0)]:
            xi, yi = int(round(px_i)), int(round(py_i))
            if 0 <= xi < W and 0 <= yi < H:
                if (protect is None or not protect[yi, xi]) and (waterline_y_fn is None or yi < waterline_y_fn(xi)):
                    canvas[yi, xi] = ramp[4]
                    frill_mask[yi, xi] = True

    edge = outer_edge(frill_mask)
    if body_mask_clip is not None:
        edge &= ~body_mask_clip
    if protect is not None:
        edge &= ~protect
    if waterline_y_fn is not None:
        wy = np.array([waterline_y_fn(x_i) for x_i in range(W)], dtype=np.float32)
        edge &= (yy < wy[None, :])
    canvas[edge] = ink_col
    return frill_mask


# =============================================================================
# 3D SCULPTED COILING DRAGON BODY — CURVED SCALES + RIDGED BELLY SCUTES
# =============================================================================
def draw_serpent_segment(
    canvas,
    pts,
    r_fn,
    twist_fn,
    scale_ramp,
    belly_ramp,
    light_dir=(-0.55, -0.60, 0.58),
    waterline_y_fn=None,
    ink_col=INK,
    scale_pitch_s=5.2,
    scale_rows=9,
    scute_pitch_s=4.4,
    belly_half_ang=0.78,
    protect=None,
    draw_ink=True,
    far=False,
):
    curve = catmull_rom(pts, steps=20)
    cum = curve_lengths(curve)
    total_len = cum[-1]
    n_pts = len(curve)

    cx_arr = np.array([p[0] for p in curve], dtype=np.float32)
    cy_arr = np.array([p[1] for p in curve], dtype=np.float32)
    s_arr = np.array(cum, dtype=np.float32)
    t_arr = s_arr / max(1e-6, total_len)
    r_arr = np.array([r_fn(float(t)) for t in t_arr], dtype=np.float32)

    tx_arr = np.gradient(cx_arr)
    ty_arr = np.gradient(cy_arr)
    tl = np.hypot(tx_arr, ty_arr) + 1e-6
    tx_arr /= tl
    ty_arr /= tl
    nx_arr = -ty_arr
    ny_arr = tx_arr

    pad = float(np.max(r_arr)) + 6
    x0 = max(0, int(math.floor(np.min(cx_arr) - pad)))
    x1 = min(W, int(math.ceil(np.max(cx_arr) + pad)))
    y0 = max(0, int(math.floor(np.min(cy_arr) - pad)))
    y1 = min(H, int(math.ceil(np.max(cy_arr) + pad)))

    LX, LY, LZ = light_dir
    ll = math.sqrt(LX * LX + LY * LY + LZ * LZ)
    LX, LY, LZ = LX / ll, LY / ll, LZ / ll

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

    body_mask = np.zeros((H, W), dtype=bool)
    n_scale = len(scale_ramp)

    for iy, ix in zip(iy_list, ix_list):
        px_x = x0 + int(ix)
        px_y = y0 + int(iy)
        if protect is not None and protect[px_y, px_x]:
            continue
        if waterline_y_fn is not None and px_y >= waterline_y_fn(px_x):
            continue

        idx = int(best_idx[iy, ix])
        t = float(t_arr[idx])
        s_val = float(s_arr[idx])
        r = max(1.0, float(r_arr[idx]))
        dx = px_x - float(cx_arr[idx])
        dy = px_y - float(cy_arr[idx])
        nx = float(nx_arr[idx])
        ny = float(ny_arr[idx])
        tx = float(tx_arr[idx])
        ty = float(ty_arr[idx])

        u = max(-0.996, min(0.996, (dx * nx + dy * ny) / r))
        s_local = s_val + (dx * tx + dy * ty)
        theta = math.asin(u)
        nz = math.sqrt(max(0.0, 1.0 - u * u))
        snx = nx * u
        sny = ny * u
        snz = nz

        tw = twist_fn(t)
        phi = (theta - tw + math.pi) % (2.0 * math.pi) - math.pi
        abs_phi = abs(phi)

        ndotl = snx * LX + sny * LY + snz * LZ
        sky_fill = max(0.0, -sny) * 0.16
        lit = 0.48 + 0.44 * ndotl + sky_fill

        sun_dx = 213.0 - px_x
        sun_dy = 43.0 - px_y
        sun_l = math.hypot(sun_dx, sun_dy) + 1e-4
        sun_facing = (snx * sun_dx + sny * sun_dy) / sun_l
        rim_glint = (1.0 - nz) * max(0.0, sun_facing)

        if abs_phi < belly_half_ang:
            plate_s = s_local - 1.45 * math.cos(phi * (math.pi / belly_half_ang) * 0.5)
            phase = (plate_s / scute_pitch_s) % 1.0

            if phase < 0.21:
                col = belly_ramp[0]
            elif phase < 0.39:
                col = belly_ramp[4] if (lit > 0.46 or rim_glint > 0.24) else belly_ramp[3]
            elif phase < 0.78:
                if lit > 0.65:
                    col = belly_ramp[3]
                elif lit > 0.38:
                    col = belly_ramp[2]
                else:
                    col = belly_ramp[1]
            else:
                col = belly_ramp[1] if lit > 0.32 else belly_ramp[0]

            if abs_phi > belly_half_ang - 0.11:
                col = belly_ramp[0] if phase < 0.45 else belly_ramp[1]
        else:
            if abs_phi < belly_half_ang + 0.14:
                lit += 0.11

            row_f = s_local / scale_pitch_s
            row_i = math.floor(row_f)
            frac_s = row_f - row_i

            circum_f = (phi / (2.0 * math.pi)) * (scale_rows * 2.0) + (0.5 if (row_i % 2 != 0) else 0.0)
            frac_p = circum_f - math.floor(circum_f)

            dp = (frac_p - 0.5) * 2.0
            arch_edge = 0.88 - 0.46 * (dp * dp)

            scale_mod = 0.0
            if abs(frac_s - arch_edge) < 0.15:
                scale_mod = -0.22
            elif frac_s < arch_edge and frac_s > arch_edge - 0.34 and abs(dp) < 0.68:
                scale_mod = +0.14
            elif abs(dp) > 0.84 and frac_s > 0.35:
                scale_mod = -0.10

            if abs_phi > 2.45:
                lit += 0.07

            val = lit + scale_mod
            if rim_glint > 0.44 and not far:
                val = max(val, 0.90)
            elif rim_glint > 0.30:
                val += 0.12

            band = int(max(0, min(n_scale - 1, math.floor(val * n_scale))))
            col = scale_ramp[band]

        canvas[px_y, px_x] = col
        body_mask[px_y, px_x] = True

    if draw_ink:
        edge = outer_edge(body_mask)
        if protect is not None:
            edge &= ~protect
        if waterline_y_fn is not None:
            yy_f = np.mgrid[0:H, 0:W][0].astype(np.float32)
            wy = np.array([waterline_y_fn(x_i) for x_i in range(W)], dtype=np.float32)
            edge &= (yy_f < wy[None, :])
        canvas[edge] = ink_col

    return body_mask


# =============================================================================
# SCULPTED ANCIENT HORN HELPER (Curved tapering ivory antler with growth rings)
# =============================================================================
def draw_dragon_horn(canvas, pts, r0, r1, far=False, protect=None):
    curve = catmull_rom(pts, steps=14)
    cum = curve_lengths(curve)
    total = cum[-1]
    n = len(curve)
    mask = np.zeros((H, W), dtype=bool)

    cx = np.array([p[0] for p in curve], dtype=np.float32)
    cy = np.array([p[1] for p in curve], dtype=np.float32)
    t_arr = np.array(cum, dtype=np.float32) / max(1e-6, total)
    r_arr = r0 * ((1.0 - t_arr) ** 0.82) + r1 * t_arr

    tx = np.gradient(cx)
    ty = np.gradient(cy)
    tl = np.hypot(tx, ty) + 1e-6
    tx /= tl; ty /= tl
    nx = -ty; ny = tx

    pad = r0 + 4
    x0 = max(0, int(math.floor(cx.min() - pad)))
    x1 = min(W, int(math.ceil(cx.max() + pad)))
    y0 = max(0, int(math.floor(cy.min() - pad)))
    y1 = min(H, int(math.ceil(cy.max() + pad)))

    gy, gx = np.mgrid[y0:y1, x0:x1].astype(np.float32)
    best_d2 = np.full(gx.shape, 1e9, dtype=np.float32)
    best_i = np.zeros(gx.shape, dtype=np.int32)
    for i in range(n):
        d2 = ((gx - cx[i]) ** 2 + (gy - cy[i]) ** 2) / (r_arr[i] ** 2 + 1e-4)
        b = d2 < best_d2
        best_d2[b] = d2[b]
        best_i[b] = i

    for iy, ix in zip(*np.nonzero(best_d2 <= 1.0)):
        px_x, px_y = x0 + int(ix), y0 + int(iy)
        if protect is not None and protect[px_y, px_x]:
            continue
        i = int(best_i[iy, ix])
        r = max(0.5, float(r_arr[i]))
        u = ((px_x - cx[i]) * nx[i] + (px_y - cy[i]) * ny[i]) / r
        s_loc = cum[i] + (px_x - cx[i]) * tx[i] + (px_y - cy[i]) * ty[i]
        ring = ((s_loc / 3.4) % 1.0) < 0.28 and (t_arr[i] < 0.72)
        lit_side = (-nx[i] * 0.45 - ny[i] * 0.85) * u
        if far:
            col = HORN_DEEP if (ring or lit_side < -0.15) else (HORN_MID if lit_side > 0.25 else HORN_DARK)
        else:
            if ring:
                col = HORN_DEEP if lit_side < 0.1 else HORN_DARK
            elif lit_side > 0.35 or t_arr[i] > 0.82:
                col = HORN_HI
            elif lit_side > 0.0:
                col = HORN_LIGHT
            elif lit_side > -0.35:
                col = HORN_MID
            else:
                col = HORN_DARK
        canvas[px_y, px_x] = col
        mask[px_y, px_x] = True

    edge = outer_edge(mask)
    if protect is not None:
        edge &= ~protect
    canvas[edge] = INK
    return mask


# =============================================================================
# SLEEK FLOWING DRAGON BARBEL (SILK-LIKE TAPERING WHISKER)
# =============================================================================
def draw_barbel(canvas, pts, far=False, protect=None):
    curve = catmull_rom(pts, steps=18)
    n = len(curve)
    body = set()
    root_edge = set()
    mid_px = []
    hi_px = []
    for i, (x, y) in enumerate(curve):
        t = i / max(1, n - 1)
        xi, yi = int(round(x)), int(round(y))
        body.add((xi, yi))
        hi_px.append((xi, yi, t))
        if t < 0.32:
            body.add((xi, yi + 1))
            mid_px.append((xi, yi + 1))
            root_edge.add((xi, yi + 2))
            if t < 0.14:
                root_edge.add((xi, yi - 1))
        elif t < 0.62:
            root_edge.add((xi, yi + 1))

    ink_c = SCALE_DARK if far else INK
    hi_c  = SCALE_HI if far else SCALE_SPEC
    mid_c = SCALE_MID if far else SCALE_LIGHT
    tip_c = SCALE_LIGHT if far else SCALE_HI

    for (x, y) in root_edge:
        if (x, y) not in body:
            put(canvas, x, y, ink_c, protect)
    for (x, y) in mid_px:
        put(canvas, x, y, mid_c, protect)
    for (x, y, t) in hi_px:
        put(canvas, x, y, hi_c if t < 0.62 else tip_c, protect)


# =============================================================================
# SCULPTED CURVED FANG HELPER (Lethal, beveled ivory dragon fang)
# =============================================================================
def draw_fang(canvas, base_l, base_r, tip, curve_dx=0.0, far=False, outline=True, protect=None):
    mid_l = (0.55 * base_l[0] + 0.45 * tip[0] + curve_dx - 0.35, 0.55 * base_l[1] + 0.45 * tip[1])
    mid_r = (0.55 * base_r[0] + 0.45 * tip[0] + curve_dx + 0.25, 0.55 * base_r[1] + 0.45 * tip[1])
    fm = poly_mask([base_l, mid_l, tip, mid_r, base_r])
    if protect is not None:
        fm &= ~protect
    if not fm.any():
        return fm
    ys, xs = np.nonzero(fm)
    bx = 0.5 * (base_l[0] + base_r[0])
    by = 0.5 * (base_l[1] + base_r[1])
    ux = base_r[0] - base_l[0]
    uy = base_r[1] - base_l[1]
    ul = math.hypot(ux, uy) or 1.0
    ux /= ul; uy /= ul
    for y, x in zip(ys, xs):
        across = (x - bx) * ux + (y - by) * uy
        if far:
            col = FANG_SHADE if across < 0.0 else FANG_DEEP
        else:
            if across < -0.25:
                col = FANG_HI
            elif across < 0.65:
                col = FANG_MID
            else:
                col = FANG_SHADE
        canvas[y, x] = col
    if outline:
        ed = outer_edge(fm)
        if protect is not None:
            ed &= ~protect
        root_dir_x = tip[0] - bx
        root_dir_y = tip[1] - by
        ey, ex = np.nonzero(ed)
        for y, x in zip(ey, ex):
            proj = (x - bx) * root_dir_x + (y - by) * root_dir_y
            if proj > 0.25:
                canvas[y, x] = INK if not far else MOUTH_VOID
    return fm


# =============================================================================
# SCULPTED, MENACING EAST ASIAN SEA-DRAGON HEAD (LOOKING DOWN AT SATRIA)
# =============================================================================
def draw_dragon_head(canvas, neck_mask, protect=None, jaw=0.0):
    """
    jaw: degrees the lower jaw swings open (+) or shut (-) about its hinge; 0 is the painted pose. The swung jaw is
    repainted, not moved: its outline, gums, fangs and tongue are laid at the new angle and its shading is read back
    in the painted pose, so it stays crisp pixel art at any angle.

    Looms directly over Satria (x=163..190, y=92..122), looking down at him with a
    heavy scowling brow ridge, piercing amber vertical-slit eye, flared nostrils,
    swept-back stag-antler horns, sleek rose-coral cheek crest tucked over the jade
    flank (leaving the neck belly scutes 100% continuous into the jaw!), cavernous
    gaping fanged jaws, and clean non-crossing flowing silk barbels.
    Returns (hook_x, hook_y) at the corner of the gaping jaw!
    """
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)

    hinge_x, hinge_y = 215.0, 56.0
    jc, js = math.cos(math.radians(-jaw)), math.sin(math.radians(-jaw))

    def J(p):
        """A point on the lower jaw, swung open by jaw (behind the hinge stays put)."""
        if jaw == 0 or p[0] > hinge_x + 1:
            return p
        dx, dy = p[0] - hinge_x, p[1] - hinge_y
        return (hinge_x + dx * jc - dy * js, hinge_y + dx * js + dy * jc)

    def posed(x, y):
        """A pixel of the swung jaw, back where it sits in the painted pose."""
        if jaw == 0:
            return x, y
        dx, dy = x - hinge_x, y - hinge_y
        return (hinge_x + dx * jc + dy * js, hinge_y - dx * js + dy * jc)

    # -------------------------------------------------------------------------
    # 1. FAR-SIDE ELEMENTS (Behind skull for true 3D depth)
    # -------------------------------------------------------------------------
    draw_dragon_horn(
        canvas,
        pts=[(192, 29), (199, 20), (209, 13), (219, 9)],
        r0=2.5, r1=0.60, far=True, protect=protect,
    )
    draw_dragon_horn(
        canvas,
        pts=[(203, 16), (202, 10), (204, 5)],
        r0=1.35, r1=0.50, far=True, protect=protect,
    )
    # Far barbel emerging cleanly from the FAR underside of the snout (sweeps gracefully left, zero crossing!)
    draw_barbel(
        canvas,
        pts=[(156, 65), (144, 67), (132, 74), (126, 82), (120, 86)],
        far=True, protect=protect,
    )

    # -------------------------------------------------------------------------
    # 2. WIDE, CAVERNOUS GAPING MOUTH INTERIOR (Deep plum-wine throat & tongue)
    # -------------------------------------------------------------------------
    mouth_poly = catmull_rom([
        (161, 66), (173, 61), (189, 57), (204, 54), (213, 57),
        J((210, 65)), J((199, 74)), J((185, 79)), J((175, 78)), J((168, 72)), (161, 66)
    ], steps=8)
    mouth_mask = poly_mask(mouth_poly)
    if protect is not None:
        mouth_mask &= ~protect

    my_i, mx_i = np.nonzero(mouth_mask)
    for y, x in zip(my_i, mx_i):
        d_hinge = math.hypot(x - 205.0, y - 61.0)
        if d_hinge < 19.0 or (y < 66 and x > 180):
            canvas[y, x] = MOUTH_VOID
        else:
            canvas[y, x] = MOUTH_DEEP

    # Curled slender dragon tongue flicking inside the gaping throat!
    tongue_pts = catmull_rom([J(p) for p in [
        (203, 66), (193, 67), (184, 71), (176, 71), (172, 68),
        (176, 73), (185, 75), (196, 72), (206, 67)
    ]], steps=8)
    tongue_mask = poly_mask(tongue_pts) & mouth_mask
    canvas[tongue_mask] = TONGUE_MID
    canvas[tongue_mask & ~np.roll(tongue_mask, 1, 0)] = TONGUE_HI
    canvas[tongue_mask & ~np.roll(tongue_mask, -1, 0)] = TONGUE_DARK

    # Recessed far-side teeth silhouetted inside the shadowy palate
    far_teeth = [
        ((173, 62), (176, 61), (174, 67)),
        ((185, 59), (188, 58), (186, 64)),
        ((196, 57), (199, 56), (197, 61)),
    ]
    for bl, br, tp in far_teeth:
        draw_fang(canvas, bl, br, tp, far=True, outline=False, protect=protect)

    # -------------------------------------------------------------------------
    # 3. SCULPTED LOWER JAW — FLUSH & CONTINUOUS WITH DESCENDING NECK THROAT!
    #    Eliminates any protruding throat bump: the neck's cream belly scutes
    #    sweep unbroken right down around the jawline to the hooked chin!
    # -------------------------------------------------------------------------
    lower_jaw_pts = catmull_rom([J(p) for p in [
        (225, 42),   # tucked flush inside descending neck contour!
        (215, 56),   # corner of mouth / jaw hinge
        (203, 66),   # wide-hinged lower jawline
        (189, 75),
        (177, 77),   # inner hooked chin
        (172, 75),   # fierce hooked upturned chin point!
        (172, 80),   # chin front bevel
        (181, 84),   # armored lower chin (8px clear above Satria's antennae!)
        (196, 82),   # sweeping jawline (6px clear above jetty end-post!)
        (210, 74),   # smooth angular jawbone
        (220, 61),   # curves seamlessly INTO neck's cream belly border (no bump!)
        (226, 48),
        (225, 42),
    ]], steps=10)
    ljaw_mask = poly_mask(lower_jaw_pts)
    if protect is not None:
        ljaw_mask &= ~protect

    # Shade lower jaw: scaly jade upper jawline + unbroken cream throat/chin scutes!
    ly_i, lx_i = np.nonzero(ljaw_mask)
    for y, x in zip(ly_i, lx_i):
        cy, cx = y, x
        x, y = posed(x, y)
        chin_div_y = np.interp(x, [172, 184, 199, 212, 220, 226], [78.0, 79.8, 76.8, 65.5, 51.0, 39.0])
        if y >= chin_div_y:
            # Smoothly curving transverse chin & throat scutes matching neck belly!
            s_plate = (x * 0.72 - y * 0.68)
            phase = (s_plate / 4.2) % 1.0
            if phase < 0.21:
                col = BELLY_SEAM
            elif y > chin_div_y + 3.8 and x < 213:
                col = BELLY_DEEP
            elif phase < 0.42:
                col = BELLY_HI if x > 206 else BELLY_LIGHT
            else:
                col = BELLY_LIGHT if x > 210 else BELLY_MID
        else:
            dist_up = chin_div_y - y
            if dist_up > 3.6 and x < 214:
                col = SCALE_LIGHT if x < 194 else SCALE_MID
            elif dist_up > 1.5:
                col = SCALE_MID if x < 216 else SCALE_DARK
            else:
                col = SCALE_DARK
        canvas[cy, cx] = col

    # Subtle curved jawline scale crease along lower jade lip
    draw_polyline(
        canvas,
        catmull_rom([J(p) for p in [(175, 78), (186, 79), (199, 76), (212, 67)]], steps=6),
        SCALE_DEEP, clip_mask=ljaw_mask, protect=protect,
    )

    # Thick fleshy rose-plum lower gums hugging the top margin of the lower jaw
    lgum_pts = catmull_rom([J(p) for p in [
        (173, 75), (183, 77), (195, 72), (206, 64), (213, 57),
        (215, 60), (206, 68), (194, 76), (182, 79), (173, 77)
    ]], steps=8)
    lgum_mask = poly_mask(lgum_pts) & (ljaw_mask | mouth_mask)
    canvas[lgum_mask] = GUM_MID
    canvas[lgum_mask & ~np.roll(lgum_mask, 1, 0)] = GUM_LIGHT
    canvas[lgum_mask & ~np.roll(lgum_mask, -1, 0)] = GUM_DARK

    # Spaced, fierce upturned lower fangs
    lower_fangs = [
        ((174, 76), (178, 77), (174, 67)),
        ((183, 76), (186, 75), (183, 69)),
        ((193, 72), (196, 71), (193, 66)),
        ((202, 67), (205, 66), (202, 62)),
    ]
    for bl, br, tp in lower_fangs:
        draw_fang(canvas, J(bl), J(br), J(tp), curve_dx=-0.5, far=False, outline=True, protect=protect)

    # -------------------------------------------------------------------------
    # 4. SCULPTED UPPER SKULL, ANGRY OVERHANGING BROW & FLARED SINUOUS SNOUT
    # -------------------------------------------------------------------------
    upper_skull_pts = catmull_rom([
        (221, 21),   # rear occiput merging seamlessly into thick dorsal neck!
        (209, 22),   # broad muscular cranial crown
        (198, 26),   # heavy horn-boss behind brow
        (188, 29),   # PROUD OVERHANGING SUPRAORBITAL BROW RIDGE!
        (183, 35),   # sharp menacing brow corner jutting over eye
        (177, 42),   # deep concave nasal bridge dip
        (169, 47),   # sculpted nasal crest
        (161, 52),   # FLARED UPTURNED NOSTRIL BOSS!
        (155, 58),   # bold hooked snout tip
        (154, 64),   # curling reptilian nose tip
        (160, 67),   # muscular snarling front upper lip
        (170, 64),   # undulating predatory lip arch
        (183, 59),   # raised maxillary snarl exposing deep plum gums!
        (196, 56),   # mid upper lip
        (210, 54),   # jaw corner / hinge fold
        (220, 49),   # heavy armored cheek / masseter muscle
        (225, 39),   # muscular rear cheek blending smoothly into descending neck!
        (224, 28),
        (221, 21),
    ], steps=10)
    uskull_mask = poly_mask(upper_skull_pts)
    if protect is not None:
        uskull_mask &= ~protect

    lx, ly, lz = -0.52, -0.74, 0.42
    ll = math.sqrt(lx * lx + ly * ly + lz * lz)
    lx /= ll; ly /= ll; lz /= ll

    skull_spine = catmull_rom([(221, 34), (205, 39), (186, 46), (169, 55), (157, 62)], steps=14)
    sp_arr = np.array(skull_spine, dtype=np.float32)

    uy_i, ux_i = np.nonzero(uskull_mask)
    for y, x in zip(uy_i, ux_i):
        d2 = (sp_arr[:, 0] - x) ** 2 + (sp_arr[:, 1] - y) ** 2
        idx = int(np.argmin(d2))
        sx, sy = sp_arr[idx]
        p0 = sp_arr[max(0, idx - 2)]
        p1 = sp_arr[min(len(sp_arr) - 1, idx + 2)]
        tx, ty = p1[0] - p0[0], p1[1] - p0[1]
        tl = math.hypot(tx, ty) or 1.0
        tx /= tl; ty /= tl
        nx_s, ny_s = ty, -tx
        if ny_s > 0:
            nx_s, ny_s = -nx_s, -ny_s

        rad = np.interp(x, [154, 166, 180, 196, 212, 226], [6.8, 9.2, 11.8, 14.8, 16.5, 14.5])
        u = max(-0.98, min(0.98, ((x - sx) * nx_s + (y - sy) * ny_s) / rad))
        nz = math.sqrt(max(0.05, 1.0 - u * u))
        snx = nx_s * u
        sny = ny_s * u

        nd = snx * lx + sny * ly + nz * lz
        val = 0.48 + 0.46 * nd

        # Sculpted zygomatic / cheekbone muscle ridge under eye sweeping toward jaw hinge
        cheek_y = 45.5 + (x - 188.0) * 0.14
        if 182 <= x <= 217 and abs(y - cheek_y) < 2.8:
            val += 0.16
        elif 184 <= x <= 215 and 0 < (y - cheek_y) < 6.0:
            val -= 0.18

        # Heavy overhanging supraorbital brow crest + deep orbital shadow beneath
        if 182 <= x <= 205 and 28 <= y <= 38:
            brow_line = 31.5 + 0.18 * (x - 188.0)
            if abs(y - brow_line) < 2.2:
                val += 0.24
            elif y > brow_line + 1.8 and y < brow_line + 6.0:
                val -= 0.34

        # Flared upturned nostril-boss highlight
        if 155 <= x <= 171 and 50 <= y <= 58:
            val += 0.18

        band = int(max(0, min(len(SCALE_RAMP) - 1, math.floor(val * len(SCALE_RAMP)))))
        canvas[y, x] = SCALE_RAMP[band]

    # Organic curved cranial armor ridges & cheek scale crescents
    for ridge_pts, hi_off in [
        ([(164, 52), (171, 47), (177, 45)], (0, -1)),
        ([(173, 47), (180, 42), (185, 41)], (0, -1)),
        ([(184, 49), (192, 47), (201, 47), (210, 46)], (0, -1)),
        ([(199, 51), (205, 50), (211, 51)], (0, -1)),
        ([(204, 32), (212, 31), (218, 34)], (0, -1)),
        ([(206, 39), (214, 38), (220, 41)], (0, -1)),
    ]:
        rc = catmull_rom(ridge_pts, steps=8)
        draw_polyline(canvas, [(x + hi_off[0], y + hi_off[1]) for x, y in rc], SCALE_HI, clip_mask=uskull_mask, protect=protect)
        draw_polyline(canvas, rc, SCALE_DARK, clip_mask=uskull_mask, protect=protect)

    # Heavy overhanging armored brow ridge with fierce scowling angle!
    brow_top = catmull_rom([(182, 36), (188, 30), (197, 29), (205, 33)], steps=8)
    brow_bot = catmull_rom([(205, 37), (196, 35), (188, 36), (182, 40)], steps=8)
    brow_m = poly_mask(brow_top + brow_bot) & uskull_mask
    canvas[brow_m] = SCALE_HI
    canvas[brow_m & ~np.roll(brow_m, 1, 0)] = SCALE_SPEC
    draw_polyline(canvas, brow_bot, INK, clip_mask=uskull_mask, protect=protect)

    # Sculpted flared upturned nostril whorl!
    nostril_rim = catmull_rom([(157, 58), (161, 53), (167, 54), (165, 58)], steps=6)
    draw_polyline(canvas, [(x, y - 1) for x, y in nostril_rim], SCALE_SPEC, clip_mask=uskull_mask, protect=protect)
    draw_polyline(canvas, nostril_rim, SCALE_DEEP, clip_mask=uskull_mask, protect=protect)
    for nx_p, ny_p in [(160, 56), (161, 56), (162, 56), (163, 56), (161, 57), (162, 57)]:
        put(canvas, nx_p, ny_p, INK, protect)
    put(canvas, 164, 55, SCALE_HI, protect)

    # Thick fleshy rose-plum upper gums following the snarling lip arch!
    ugum_pts = catmull_rom([
        (158, 65), (169, 62), (182, 57), (196, 54), (211, 53),
        (213, 56), (197, 58), (183, 61), (170, 66), (160, 68)
    ], steps=8)
    ugum_mask = poly_mask(ugum_pts) & (uskull_mask | mouth_mask)
    canvas[ugum_mask] = GUM_MID
    canvas[ugum_mask & ~np.roll(ugum_mask, 1, 0)] = GUM_DARK
    canvas[ugum_mask & ~np.roll(ugum_mask, -1, 0)] = GUM_LIGHT
    lip_fold = catmull_rom([(158, 64), (169, 61), (182, 56), (196, 53), (211, 52)], steps=8)
    draw_polyline(canvas, lip_fold, SCALE_DEEP, clip_mask=uskull_mask, protect=protect)
    draw_polyline(canvas, [(x, y - 1) for x, y in lip_fold], SCALE_HI, clip_mask=uskull_mask, protect=protect)

    # -------------------------------------------------------------------------
    # 5. PIERCING, DEEP-SET GLOWING AMBER EYE WITH VERTICAL SLIT PUPIL!
    # -------------------------------------------------------------------------
    ex, ey = 193.0, 40.0
    socket_m = ell_mask(ex, ey, 6.4, 4.5, -0.24) & uskull_mask
    canvas[socket_m] = EYE_SOCKET

    eye_poly = catmull_rom([
        (187, 41), (191, 36), (197, 36), (200, 39),
        (197, 44), (191, 44), (187, 41)
    ], steps=6)
    eye_m = poly_mask(eye_poly) & uskull_mask
    lid_cut = yy < (37.5 + 0.28 * (xx - 193.0))
    eye_vis = eye_m & ~lid_cut

    ey_i, ex_i = np.nonzero(eye_vis)
    for y, x in zip(ey_i, ex_i):
        d = math.hypot((x - ex) / 4.8, (y - ey) / 3.5)
        if d < 0.44:
            col = EYE_CORE
        elif d < 0.70:
            col = EYE_BRIGHT
        elif d < 0.88:
            col = EYE_MID
        else:
            col = EYE_RIM
        canvas[y, x] = col

    # Razor-sharp vertical slit pupil focused dead down at Satria!
    for py_s, px_s in [(38, 193), (39, 193), (40, 192), (41, 192), (42, 192), (43, 191)]:
        if eye_vis[py_s, px_s]:
            canvas[py_s, px_s] = INK
    put(canvas, 190, 39, EYE_GLINT, protect)
    put(canvas, 191, 39, EYE_CORE, protect)
    draw_polyline(canvas, [(187, 41), (191, 44), (197, 44), (200, 40)], EYE_SOCKET, protect=protect)
    draw_polyline(canvas, [(190, 44), (194, 45), (197, 45)], SCALE_LIGHT, clip_mask=uskull_mask, protect=protect)

    # -------------------------------------------------------------------------
    # 6. UNIFIED HEAD INK OUTLINE BEFORE OVER-LIP FANGS, HORNS & SLEEK CREST!
    # -------------------------------------------------------------------------
    head_union = uskull_mask | ljaw_mask | mouth_mask | ugum_mask | lgum_mask
    head_edge = outer_edge(head_union) & (~neck_mask)
    if protect is not None:
        head_edge &= ~protect
    canvas[head_edge] = INK

    # -------------------------------------------------------------------------
    # 7. LETHAL, SPACED, CURVED OVER-LIP DRAGON FANGS!
    # -------------------------------------------------------------------------
    upper_fangs = [
        ((161, 63), (166, 62), (161, 75)),   # HUGE primary curved front dragon sabre-fang!
        ((176, 59), (181, 57), (177, 70)),   # MASSIVE mid-snout curving fang!
        ((189, 56), (192, 55), (190, 64)),   # sharp mid-jaw fang
        ((198, 55), (201, 54), (199, 61)),   # receding rear fang
        ((205, 54), (207, 54), (206, 58)),   # corner tooth
    ]
    for bl, br, tp in upper_fangs:
        draw_fang(canvas, bl, br, tp, curve_dx=-0.5, far=False, outline=True, protect=protect)

    # -------------------------------------------------------------------------
    # 8. SLEEK SWEPT-BACK ROSE-CORAL CHEEK CREST (TUCKED ON JADE NECK FLANK —
    #    NEVER COVERS THE CREAM BELLY SCUTES!) & ANCIENT STAG-ANTLER HORNS
    # -------------------------------------------------------------------------
    cheek_frill_spines = [
        [(205, 29), (215, 23), (224, 17)],
        [(209, 35), (219, 31), (227, 26)],
        [(211, 41), (219, 39), (225, 37)],
        [(212, 46), (217, 46), (220, 46)],
    ]
    crest_m = np.zeros((H, W), dtype=bool)
    for i in range(len(cheek_frill_spines) - 1):
        s0 = cheek_frill_spines[i]
        s1 = cheek_frill_spines[i + 1]
        sc_x = 0.5 * (s0[2][0] + s1[2][0]) - 3.6
        sc_y = 0.5 * (s0[2][1] + s1[2][1]) + 0.5
        scallop = catmull_rom([s0[2], (sc_x, sc_y), s1[2]], steps=5)
        pm = poly_mask([s0[0], s0[1]] + scallop + [s1[1], s1[0]])
        if protect is not None:
            pm &= ~protect
        crest_m |= pm

    canvas[crest_m] = FRILL_MID
    canvas[crest_m & (xx >= 218)] = FRILL_LIGHT
    canvas[crest_m & (xx <= 212)] = FRILL_DARK
    canvas[crest_m & ~ndimage.binary_erosion(crest_m) & (xx >= 217)] = FRILL_HI
    for sp in cheek_frill_spines:
        rc = catmull_rom(sp, steps=8)
        draw_polyline(canvas, [(x, y + 1) for x, y in rc], FRILL_DEEP, clip_mask=crest_m, protect=protect)
        draw_polyline(canvas, rc, FRILL_HI, clip_mask=crest_m, protect=protect)
    cr_edge = outer_edge(crest_m) & (xx >= 213)
    if protect is not None:
        cr_edge &= ~protect
    canvas[cr_edge] = INK

    # Near primary ancient swept-back stag/dragon antler horn!
    draw_dragon_horn(
        canvas,
        pts=[(196, 29), (206, 21), (217, 14), (227, 10), (235, 8)],
        r0=3.4, r1=0.65, far=False, protect=protect,
    )
    draw_dragon_horn(
        canvas,
        pts=[(210, 17), (211, 10), (215, 4)],
        r0=1.75, r1=0.55, far=False, protect=protect,
    )
    collar = poly_mask([(192, 30), (197, 26), (202, 28), (197, 33)])
    canvas[collar] = SCALE_HI
    canvas[collar & ~np.roll(collar, -1, 0)] = SCALE_DARK

    # -------------------------------------------------------------------------
    # 9. SLEEK NON-CROSSING FLOWING BARBELS (CLEAR OF CRATE, ANTS & FANGS!)
    # -------------------------------------------------------------------------
    # Hero near barbel: graceful sweeping S-ribbon floating cleanly between snout & crate (zero crossings/tangents!)
    draw_barbel(
        canvas,
        pts=[(169, 58), (156, 59), (144, 62), (139, 70), (145, 80), (143, 89), (137, 94)],
        far=False, protect=protect,
    )
    # Delicate lower-cheek tendril drifting behind the jaw hinge
    draw_barbel(
        canvas,
        pts=[(216, 61), (224, 68), (227, 76), (224, 84)],
        far=False, protect=protect,
    )

    return (211, 56)


# =============================================================================
# WATER INTERACTION: SUBMERGED COIL, CHURNING FOAM COLLAR, DRIPS & BRASS HOOK
# =============================================================================
def draw_surf_collar(canvas, cx, cy, half_w, crest_h=4.6, protect=None, seed=1):
    x0 = max(0, int(cx - half_w - 6))
    x1 = min(W - 1, int(cx + half_w + 6))
    for x in range(x0, x1 + 1):
        u = (x - cx) / max(1.0, half_w)
        if abs(u) > 1.08:
            continue
        env = max(0.0, 1.0 - u * u) ** 0.72
        chop = (0.62 * math.sin(x * 0.36 + seed * 1.9)
                + 0.44 * math.cos(x * 0.74 - seed * 0.8))
        top_y = cy - env * (crest_h + 1.6 * chop)
        bot_y = cy + env * (3.4 + 1.0 * math.sin(x * 0.29 + seed))
        yi0 = max(0, int(round(top_y)))
        yi1 = min(H - 1, int(round(bot_y)))
        for y in range(yi0, yi1 + 1):
            if protect is not None and protect[y, x]:
                continue
            d = y - top_y
            if d < 1.65:
                canvas[y, x] = FOAM_HI
            elif d < 3.4:
                canvas[y, x] = FOAM_MID
            elif d < 5.2:
                canvas[y, x] = FOAM_SHADE
            else:
                if (x + y * 3) % 4 < 2:
                    canvas[y, x] = FOAM_SHADE


def draw_ripple_arc(canvas, cx, cy, rx, ry, col_bright, col_dim, protect=None):
    steps = max(64, int(rx * 8))
    for i in range(steps):
        a = 2.0 * math.pi * i / steps
        if math.sin(a) < -0.05:
            continue
        x = int(round(cx + math.cos(a) * rx))
        y = int(round(cy + math.sin(a) * ry))
        if 0 <= x < W and 0 <= y < H:
            if protect is not None and protect[y, x]:
                continue
            if abs(math.cos(a)) > 0.82 and (i % 3 == 0):
                continue
            canvas[y, x] = col_bright if math.sin(a) > 0.45 else col_dim


def draw_water_stream(canvas, x, y0, length, broken=False, subtle=False, protect=None):
    c_hi = FOAM_MID if subtle else DRIP_HI
    c_mid = FOAM_SHADE if subtle else DRIP_MID
    for k in range(length):
        yi = y0 + k
        if broken and k >= length - 3 and (k % 2 == 1):
            continue
        col = c_hi if (k == 0 or k == length - 1) else c_mid
        put(canvas, x, yi, col, protect)


def draw_brass_hook(canvas, hx, hy, protect=None):
    """Father's gleaming brass J-hook caught in the corner of the dragon's jaw."""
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
# MAIN COMPOSITION: NAGA KABUT — THE RISE BEAT
# =============================================================================
def paint():
    bg = np.array(Image.open(BG_PATH).convert("RGB"), dtype=np.uint8)
    canvas = bg.copy()
    fg_protect = build_foreground_mask(bg)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)

    # =========================================================================
    # 1. THICKENED PRE-DAWN FOG BANK OVER HORIZON (Clean organic billows!)
    # =========================================================================
    draw_billowing_mist_ribbon(
        canvas,
        puffs=[
            (30, 72, 48, 18), (95, 68, 56, 20), (165, 65, 62, 22),
            (235, 62, 68, 24), (298, 66, 52, 22),
        ],
        base_y=92, col_outer=FOG_WARM, col_core=FOG_WARM,
        alpha_outer=0.28, alpha_core=0.44, protect=fg_protect,
    )
    # Soft backlit pre-dawn sun glow behind the dragon's arch & jaw around (213, 43)
    d_sun = np.hypot(xx - 213.0, yy - 43.0)
    blend_flat(canvas, (d_sun < 38.0) & (d_sun >= 22.0), FOG_PALE, 0.22, protect=fg_protect)
    blend_flat(canvas, d_sun < 22.0, FOG_PALE, 0.36, protect=fg_protect)

    # =========================================================================
    # 2. SUBMERGED COLOSSAL SERPENT COIL UNDER THE MORNING SEA (RIGHT SIDE)
    # =========================================================================
    def trunk_wl(x):
        return 152.0 + 1.8 * math.sin(x * 0.14)

    wl_arr = np.array([trunk_wl(x_i) for x_i in range(W)], dtype=np.float32)
    below_wl = yy >= wl_arr[None, :]

    sub_coil_pts = catmull_rom([
        (234, 179), (244, 165), (262, 154), (288, 150), (322, 154), (322, 182), (232, 182)
    ], steps=10)
    sub_coil = poly_mask(sub_coil_pts) & below_wl & (~fg_protect)
    sub_core = ell_mask(286, 164, 34, 14, -0.15) & sub_coil

    blend_flat(canvas, sub_coil, SUB_MID, 0.44, protect=fg_protect)
    blend_flat(canvas, sub_core, SUB_DEEP, 0.50, protect=fg_protect)

    for gx0, gy0, glen, bright in [
        (248, 162, 6, False), (266, 160, 8, True), (288, 161, 7, False), (306, 163, 6, True),
        (242, 169, 7, True), (262, 168, 9, False), (281, 167, 8, True), (301, 170, 7, False),
        (254, 175, 8, False), (278, 174, 9, True), (299, 176, 7, False),
    ]:
        for dx in range(glen):
            gx = gx0 + dx
            if 0 <= gx < W and 0 <= gy0 < H and sub_coil[gy0, gx]:
                canvas[gy0, gx] = SEA_SPARKLE if bright else SEA_GLINT

    # =========================================================================
    # 3. COLOSSAL RISING TRUNK (RIGHT SIDE — GRACEFUL S-COIL + FULL VISIBLE FRILL!)
    #    Positioned so the rose-coral spiny dorsal frill sweeps dramatically
    #    inside the right frame edge (x=305..320) from waterline to top arch,
    #    while keeping a clean glowing 16px+ inverted-U arch gap at y=0!
    # =========================================================================
    trunk_pts = [
        (289, 176),
        (292, 146),
        (295, 112),
        (293, 76),
        (288, 40),
        (281, 8),
        (273, -24),
    ]
    trunk_r = lambda t: 21.8 - 4.2 * t + 1.2 * math.sin(t * math.pi)
    trunk_twist = lambda t: -0.78 - 0.14 * math.sin(t * math.pi)

    # Full continuous rose-coral spiny webbed dorsal frill proudly visible along outer RIGHT spine!
    draw_dorsal_frill(
        canvas,
        pts=trunk_pts,
        r_fn=trunk_r,
        side=+1.0,
        ramp=FFRILL_RAMP,
        spine_spacing=12.0,
        spine_len_fn=lambda t: 12.0 - 1.8 * t,
        sweep_bias=-0.50,
        start_t=0.14,
        end_t=0.96,
        waterline_y_fn=trunk_wl,
        ink_col=INK_FAR,
        protect=fg_protect,
    )

    draw_serpent_segment(
        canvas,
        pts=trunk_pts,
        r_fn=trunk_r,
        twist_fn=trunk_twist,
        scale_ramp=FAR_RAMP,
        belly_ramp=FBELLY_RAMP,
        light_dir=(-0.72, -0.45, 0.52),
        waterline_y_fn=trunk_wl,
        ink_col=INK_FAR,
        scale_pitch_s=5.6,
        scale_rows=9,
        scute_pitch_s=4.6,
        belly_half_ang=0.76,
        protect=fg_protect,
        far=True,
    )

    # Subtle wet water sheets streaming off the massive rising trunk
    for wx, wy0, wlen in [
        (278, 118, 12), (291, 124, 15), (303, 108, 12),
        (284, 86, 9), (296, 76, 8),
    ]:
        draw_water_stream(canvas, wx, wy0, wlen, broken=True, subtle=True, protect=fg_protect)

    # Churning frothy foam collar & radiating ripples where trunk breaks the sea!
    draw_ripple_arc(canvas, 290, 158, 44, 6.4, FOAM_MID, FOAM_SHADE, protect=fg_protect)
    draw_ripple_arc(canvas, 291, 156, 34, 5.0, FOAM_HI, FOAM_MID, protect=fg_protect)
    draw_surf_collar(canvas, 291, 153.5, 29.5, crest_h=4.8, protect=fg_protect, seed=4)
    for sx, sy in [(259, 146), (256, 149), (264, 142), (261, 139), (268, 145), (313, 144), (317, 141)]:
        put(canvas, sx, sy, FOAM_HI, fg_protect)
    for sx, sy in [(258, 148), (263, 144), (267, 147), (312, 146), (316, 143)]:
        put(canvas, sx, sy, FOAM_MID, fg_protect)

    # =========================================================================
    # 4. MID-DEPTH SCULPTED BILLOWING PRE-DAWN FOG BANKS ACROSS THE FAR TRUNK!
    #    Strong, unmistakable layered fog tongues drifting IN FRONT of the far
    #    rising trunk and BEHIND the foreground descending neck & head!
    # =========================================================================
    # Main billowing warm pre-dawn fog bank cutting right across the far trunk (y=52..84)
    draw_billowing_mist_ribbon(
        canvas,
        puffs=[
            (220, 68, 28, 9), (250, 64, 32, 11), (280, 60, 34, 13), (312, 63, 28, 12),
        ],
        base_y=80, col_outer=FOG_WARM, col_core=FOG_PALE,
        alpha_outer=0.48, alpha_core=0.68, protect=fg_protect,
    )
    # Upper mist veil drifting across the unseen top arch exit (y=0..24)
    draw_billowing_mist_ribbon(
        canvas,
        puffs=[
            (238, 6, 26, 13), (272, 9, 32, 14), (306, 10, 26, 13),
        ],
        base_y=24, col_outer=FOG_WARM, col_core=FOG_PALE,
        alpha_outer=0.34, alpha_core=0.50, protect=fg_protect,
    )
    # Cool drifting sea-mist ribbon crossing the lower rising trunk above the surf (y=108..126)
    draw_billowing_mist_ribbon(
        canvas,
        puffs=[
            (246, 116, 24, 7), (276, 113, 30, 8), (308, 115, 26, 7),
        ],
        base_y=124, col_outer=FOG_COOL, col_core=FOG_WARM,
        alpha_outer=0.34, alpha_core=0.46, protect=fg_protect,
    )

    # =========================================================================
    # 5. DESCENDING FOREGROUND NECK (EMERGING OUT OF UPPER FOG — FULL CONTRAST!)
    #    Cleanly separated from rising trunk at y=0 (inverted-U misty arch gap!),
    #    with matching rose-coral dorsal frill on outer-LEFT/TOP and ridged pale
    #    belly scutes on inner-RIGHT/UNDERSIDE flowing right into the lower jaw!
    # =========================================================================
    neck_pts = [
        (246, -26),
        (233, -4),
        (222, 17),
        (213, 35),
        (206, 46),
    ]
    neck_r = lambda t: 17.4 - 2.4 * t
    neck_twist = lambda t: -0.82 - 0.10 * t

    # Prominent rose-coral spiny dorsal frill sweeping boldly along the outer-LEFT/TOP arch!
    draw_dorsal_frill(
        canvas,
        pts=neck_pts,
        r_fn=neck_r,
        side=+1.0,
        ramp=FRILL_RAMP,
        spine_spacing=9.5,
        spine_len_fn=lambda t: 12.5 * (1.0 - 0.20 * t),
        sweep_bias=-0.58,
        start_t=0.04,
        end_t=0.68,
        ink_col=INK,
        protect=fg_protect,
    )

    neck_mask = draw_serpent_segment(
        canvas,
        pts=neck_pts,
        r_fn=neck_r,
        twist_fn=neck_twist,
        scale_ramp=SCALE_RAMP,
        belly_ramp=BELLY_RAMP,
        light_dir=(-0.56, -0.68, 0.48),
        ink_col=INK,
        scale_pitch_s=5.0,
        scale_rows=8,
        scute_pitch_s=4.2,
        belly_half_ang=0.78,
        protect=fg_protect,
        far=False,
    )

    # Soft high dawn-mist kiss ONLY at the very top entry of the neck (y=0..9)
    top_veil = neck_mask & (yy < 9)
    blend_flat(canvas, top_veil & (yy < 4), FOG_PALE, 0.34, protect=fg_protect)
    blend_flat(canvas, top_veil & (yy >= 4), FOG_WARM, 0.16, protect=fg_protect)

    # =========================================================================
    # 6. SCULPTED, TERRIFYING SEA-DRAGON HEAD HANGING OVER SATRIA!
    # =========================================================================
    hook_x, hook_y = draw_dragon_head(canvas, neck_mask=neck_mask, protect=fg_protect)

    # =========================================================================
    # 7. STREAMING WATER & SALIVA DRIPPING OFF THE DRAGON'S JAW & FANGS!
    # =========================================================================
    for dx_w, dy_w, dlen in [
        (161, 76, 9),   # dripping off huge front curved sabre-fang!
        (177, 85, 6),   # dripping off hooked lower chin
        (196, 83, 8),   # streaming off lower jawline
        (218, 69, 9),   # dripping off lower neck throat
    ]:
        draw_water_stream(canvas, dx_w, dy_w, dlen, broken=True, protect=fg_protect)

    # Glistening saliva threads stretching across the wide gaping jaws!
    draw_bresenham(canvas, 177, 69, 179, 75, DRIP_HI, protect=fg_protect)
    draw_bresenham(canvas, 190, 63, 192, 70, DRIP_MID, protect=fg_protect)

    # =========================================================================
    # 8. SATRIA'S FISHING LINE & FATHER'S GLEAMING BRASS HOOK IN JAW CORNER!
    #    Curves cleanly out-right from rod tip (205, 103) past lantern edge ->
    #    100% continuous taut line straight into the brass hook at jaw corner!
    # =========================================================================
    draw_brass_hook(canvas, hook_x, hook_y - 1)

    # =========================================================================
    # 9. FOREGROUND LOW SEA-MIST WISP (RIGHT SIDE ONLY — NEVER OVER SATRIA!)
    # =========================================================================
    draw_billowing_mist_ribbon(
        canvas,
        puffs=[(244, 146, 22, 5), (276, 145, 26, 5), (308, 146, 22, 5)],
        base_y=152, col_outer=FOG_COOL, col_core=FOG_WARM,
        alpha_outer=0.22, alpha_core=0.28, protect=fg_protect,
    )

    return canvas, (hook_x, hook_y)
