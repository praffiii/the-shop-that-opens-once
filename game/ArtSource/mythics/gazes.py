"""
Pixel art animation strips for the four sea mythics' GAZE beat:
  1. gaze_serpent.png  — Naga Kabut (Sea Dragon, pre-dawn fog, menacing)
  2. gaze_squid.png    — Si Mata Malam (Giant Squid, new-moon night, menacing)
  3. gaze_whale.png    — Lentera Laut (Lantern Whale, full-moon night, awe/gentle)
  4. gaze_turtle.png   — Penyu Pulau (Ancient Island Turtle, clear midday, awe/ancient)

Each is a 5-frame horizontal strip at native 1600x180 (5 x 320x180), fully opaque, which
bake.py writes to fish/<myth>_gaze.png.

Style matches approved neon-gaze.png / neon-gaze-lid.png:
  - Integer pixels, crisp flat colour bands, zero blur, zero smooth gradients, zero noisy dither
  - 1px #2a1b22 ink outline where shapes meet air (and along eyelid rims/seams)
  - Continuous sculptural ribbon folds, anatomical scales/wrinkles, exact rise-still palettes
"""
import math
import os
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

W, H = 320, 180
N_FRAMES = 5

INK = (42, 27, 34)  # #2a1b22 game ink rule

# Precomputed pixel coordinate grids
YY, XX = np.mgrid[0:H, 0:W].astype(np.float32)


# =============================================================================
# SHARED PIXEL-ART GEOMETRY & SCULPTING HELPERS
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
    img = Image.new("L", (W, H), 0)
    ImageDraw.Draw(img).polygon([(float(x), float(y)) for x, y in pts], fill=255)
    return np.array(img) > 127


def offset_toward(pts, w_fn, toward_pt, sign=1.0):
    out = []
    n = len(pts)
    tx_ref, ty_ref = toward_pt
    for i, (x, y) in enumerate(pts):
        p_prev = pts[max(0, i - 1)]
        p_next = pts[min(n - 1, i + 1)]
        dx = p_next[0] - p_prev[0]
        dy = p_next[1] - p_prev[1]
        L = math.hypot(dx, dy) + 1e-9
        nx, ny = -dy / L, dx / L
        if nx * (tx_ref - x) + ny * (ty_ref - y) < 0:
            nx, ny = -nx, -ny
        t = i / max(1, n - 1)
        w = w_fn(t) * sign
        out.append((x + nx * w, y + ny * w))
    return out


def draw_ribbon_fold(canvas, pts, toward_pt, w_top, w_mid, w_bot,
                     col_top, col_mid, col_bot, taper_ends=True, clip_mask=None):
    """Draw a smooth, zero-gap sculpted pixel-art skin fold using filled polygon ribbons."""
    curve = catmull_rom(pts, steps=14)

    def taper(t):
        return (math.sin(t * math.pi) ** 0.65) if taper_ends else 1.0

    if w_top > 0 and col_top is not None:
        c_top = offset_toward(curve, lambda t: w_top * taper(t), toward_pt, -1.0)
        m = poly_mask(c_top + list(reversed(curve)))
        if clip_mask is not None:
            m &= clip_mask
        canvas[m] = col_top

    if w_bot > 0 and col_bot is not None:
        c_bot = offset_toward(curve, lambda t: (w_mid + w_bot) * taper(t), toward_pt, 1.0)
        m = poly_mask(curve + list(reversed(c_bot)))
        if clip_mask is not None:
            m &= clip_mask
        canvas[m] = col_bot

    if w_mid > 0 and col_mid is not None:
        c_mid = offset_toward(curve, lambda t: w_mid * taper(t), toward_pt, 1.0)
        m = poly_mask(curve + list(reversed(c_mid)))
        if clip_mask is not None:
            m &= clip_mask
        canvas[m] = col_mid


def draw_curve(canvas, pts, col, thickness=1, clip_mask=None):
    """Rasterize a smooth integer-pixel curve with zero gaps (Bresenham)."""
    for i in range(len(pts) - 1):
        x0, y0 = int(round(pts[i][0])), int(round(pts[i][1]))
        x1, y1 = int(round(pts[i + 1][0])), int(round(pts[i + 1][1]))
        dx = abs(x1 - x0)
        dy = -abs(y1 - y0)
        sx = 1 if x0 < x1 else -1
        sy = 1 if y0 < y1 else -1
        err = dx + dy
        while True:
            for ty in range(thickness):
                xi, yi = x0, y0 + ty
                if 0 <= xi < W and 0 <= yi < H:
                    if clip_mask is None or clip_mask[yi, xi]:
                        canvas[yi, xi] = col
            if x0 == x1 and y0 == y1:
                break
            e2 = 2 * err
            if e2 >= dy:
                err += dy
                x0 += sx
            if e2 <= dx:
                err += dx
                y0 += sy


def put(canvas, x, y, col, clip_mask=None):
    xi, yi = int(round(x)), int(round(y))
    if 0 <= xi < W and 0 <= yi < H:
        if clip_mask is None or clip_mask[yi, xi]:
            canvas[yi, xi] = col


def add_air_outline(canvas, body_mask, air_mask=None, ink=INK):
    """Add crisp 1px #2a1b22 ink outline strictly on pixels bordering air_mask."""
    struct = np.array([[0, 1, 0], [1, 1, 1], [0, 1, 0]], dtype=bool)
    dil = ndimage.binary_dilation(body_mask, structure=struct) & (~body_mask)
    if air_mask is not None:
        dil &= air_mask
    canvas[dil] = ink


def draw_water_runnels(canvas, runnels, col_hi, col_mid, avoid_mask=None):
    """Draw crisp vertical wet sea-water runnels dripping down curved skin."""
    for (rx, ry, rlen) in runnels:
        for k in range(rlen):
            yi = ry + k
            if 0 <= rx < W and 0 <= yi < H:
                if avoid_mask is not None and avoid_mask[yi, rx]:
                    continue
                canvas[yi, rx] = col_hi if k < 3 else col_mid
        by = ry + rlen
        if 0 <= rx < W and 0 <= by < H:
            if avoid_mask is None or not avoid_mask[by, rx]:
                canvas[by, rx] = col_hi


def draw_barnacle_cluster(canvas, specs, col_core, col_shade, col_mid, col_hi,
                          col_base_shadow, light_dir=(-0.55, -0.70), clip_mask=None):
    """
    Draw a sculptural cluster of craggy volcano-cone sea barnacles with fluted ribs,
    recessed central aperture, and a subtle cast shadow anchoring them to the skin.
    specs: list of (cx, cy, rx, ry)
    """
    lx, ly = light_dir
    # Cast shadow slightly away from light
    for (cx, cy, rx, ry) in specs:
        sx = cx - lx * 1.8
        sy = cy - ly * 1.8
        y0, y1 = max(0, int(sy - ry - 2)), min(H, int(sy + ry + 3))
        x0, x1 = max(0, int(sx - rx - 2)), min(W, int(sx + rx + 3))
        for y in range(y0, y1):
            for x in range(x0, x1):
                if clip_mask is not None and not clip_mask[y, x]:
                    continue
                if math.hypot((x - sx) / (rx * 1.15), (y - sy) / (ry * 1.15)) <= 1.0:
                    canvas[y, x] = col_base_shadow

    # Sculpt each volcano-cone barnacle shell
    for (cx, cy, rx, ry) in specs:
        y0, y1 = max(0, int(cy - ry - 3)), min(H, int(cy + ry + 4))
        x0, x1 = max(0, int(cx - rx - 3)), min(W, int(cx + rx + 4))
        for y in range(y0, y1):
            for x in range(x0, x1):
                if clip_mask is not None and not clip_mask[y, x]:
                    continue
                dx = (x - cx) / max(1.0, rx)
                dy = (y - cy) / max(1.0, ry)
                ang = math.atan2(dy, dx)
                # Craggy 6-plated acorn barnacle silhouette
                flute = 1.0 + 0.09 * math.cos(ang * 6.0 + 0.4)
                d = math.hypot(dx, dy) / flute
                if d > 1.06:
                    continue
                if d > 0.90:
                    canvas[y, x] = INK
                elif d < 0.34:
                    # Deep recessed central crater (shifted slightly toward top for 3D cone height)
                    canvas[y, x] = INK if d < 0.16 else col_core
                else:
                    # Faceted shell wall ribs
                    rib = 0.24 * math.sin(ang * 6.0)
                    lit = (dx * lx + dy * ly) + rib
                    # Top crater lip catches crisp highlight
                    if d < 0.48 and lit > -0.15:
                        canvas[y, x] = col_hi
                    elif lit > 0.26:
                        canvas[y, x] = col_hi
                    elif lit > -0.16:
                        canvas[y, x] = col_mid
                    else:
                        canvas[y, x] = col_shade


def build_lid_curves(x_l, y_l, x_r, y_r,
                     top_arch_pts, bot_arch_pts, seam_pts,
                     open_top, open_bot, smile=0.0):
    """
    Build smooth upper & lower eyelid y(x) arrays spanning x_l..x_r, interpolating
    anatomically from the closed seam_pts to the fully open top_arch_pts / bot_arch_pts.
    Optional smile > 0 lifts the lower lid in a warm gentle convex smile arc.
    """
    top_c = catmull_rom([(x_l, y_l)] + top_arch_pts + [(x_r, y_r)], steps=18)
    bot_c = catmull_rom([(x_l, y_l)] + bot_arch_pts + [(x_r, y_r)], steps=18)
    seam_c = catmull_rom([(x_l, y_l)] + seam_pts + [(x_r, y_r)], steps=18)

    xs = np.arange(W, dtype=np.float32)

    def sample_y(curve):
        arr = np.array(curve, dtype=np.float32)
        order = np.argsort(arr[:, 0])
        return np.interp(xs, arr[order, 0], arr[order, 1])

    y_top_open = sample_y(top_c)
    y_bot_open = sample_y(bot_c)
    y_seam = sample_y(seam_c)

    y_top = y_seam + (y_top_open - y_seam) * open_top
    y_bot = y_seam + (y_bot_open - y_seam) * open_bot

    if smile > 0.0:
        t = np.clip((xs - x_l) / max(1.0, x_r - x_l), 0.0, 1.0)
        lift = (np.maximum(0.0, np.sin(t * math.pi)) ** 1.15) * (17.5 * smile)
        y_bot = y_bot - lift

    y_bot = np.maximum(y_bot, y_top)

    in_x = (XX >= x_l) & (XX <= x_r)
    eye_open = (open_top > 0.02) or (open_bot > 0.02)
    if eye_open:
        eye_mask = in_x & (YY >= y_top[None, :]) & (YY <= y_bot[None, :])
    else:
        eye_mask = np.zeros((H, W), dtype=bool)

    return y_top, y_bot, y_seam, eye_mask


def draw_jetty_ants_reflection(canvas, eye_mask, cx, cy, scale=1.0,
                               lamp_hi=(255, 242, 194), lamp_warm=(244, 206, 144)):
    """
    Draw the iconic curved reflection of the wooden jetty, glowing lantern,
    and two tiny ants (Arlo & Satria) inside a giant dark pupil, scaled cleanly by `scale`.
    """
    def put_r(ox, oy, col):
        x0 = int(round(cx + ox * scale))
        y0 = int(round(cy + oy * scale))
        rad = 1 if scale >= 1.28 else 0
        for dy in range(0, rad + 1):
            for dx in range(0, rad + 1):
                xi, yi = x0 + dx, y0 + dy
                if 0 <= xi < W and 0 <= yi < H and eye_mask[yi, xi]:
                    canvas[yi, xi] = col

    def put_exact(ox, oy, col):
        xi = int(round(cx + ox * scale))
        yi = int(round(cy + oy * scale))
        if 0 <= xi < W and 0 <= yi < H and eye_mask[yi, xi]:
            canvas[yi, xi] = col

    # Soft dark reflected sea glow beneath jetty
    rx_min = max(0, int(cx - 22 * scale))
    rx_max = min(W, int(cx + 22 * scale))
    ry_min = max(0, int(cy + 2 * scale))
    ry_max = min(H, int(cy + 16 * scale))
    for ry in range(ry_min, ry_max):
        for rx in range(rx_min, rx_max):
            if not eye_mask[ry, rx]:
                continue
            d_sea = math.hypot((rx - cx) / (19.0 * scale), (ry - (cy + 7.0 * scale)) / (8.0 * scale))
            if d_sea < 0.92:
                canvas[ry, rx] = (33, 28, 56) if d_sea < 0.58 else (38, 26, 52)

    # Reflected curved wooden jetty deck
    n_deck = int(round(32 * scale))
    for i in range(-n_deck // 2, n_deck // 2 + 1):
        u = i / max(1.0, n_deck / 2.0)
        x_d = int(round(cx + i - 2 * scale))
        y_d = int(round(cy + (4.5 + 1.2 * (u * u)) * scale))
        for dy_t, col in [(0, (162, 158, 180)), (1, (108, 102, 128))]:
            yi = y_d + dy_t
            if 0 <= x_d < W and 0 <= yi < H and eye_mask[yi, x_d]:
                canvas[yi, x_d] = col
        if scale >= 1.25:
            yi = y_d + 2
            if 0 <= x_d < W and 0 <= yi < H and eye_mask[yi, x_d]:
                canvas[yi, x_d] = (74, 70, 96)

    # Reflected pilings dipping into dark water
    for px_off in (-13.0, -5.0, 3.0, 11.0):
        x_p = int(round(cx + px_off * scale))
        u = (px_off + 2.0) / 16.0
        y_top_p = int(round(cy + (6.5 + 1.2 * (u * u)) * scale))
        step = 1 + (1 if scale >= 1.28 else 0)
        for k, col in enumerate([(92, 88, 118), (68, 66, 94), (48, 48, 76)]):
            for dy_s in range(step):
                yi = y_top_p + k * step + dy_s
                if 0 <= x_p < W and 0 <= yi < H and eye_mask[yi, x_p]:
                    canvas[yi, x_p] = col
                if scale >= 1.28 and 0 <= x_p + 1 < W and 0 <= yi < H and eye_mask[yi, x_p + 1]:
                    canvas[yi, x_p + 1] = col

    # Lantern post & bracket
    lx_post = int(round(cx + 11.0 * scale))
    for ly in range(int(round(cy - 6.0 * scale)), int(round(cy + 5.0 * scale))):
        if 0 <= lx_post < W and 0 <= ly < H and eye_mask[ly, lx_post]:
            canvas[ly, lx_post] = (146, 140, 162)
    for bx in range(lx_post, int(round(cx + 13.5 * scale)) + 1):
        by = int(round(cy - 5.5 * scale))
        if 0 <= bx < W and 0 <= by < H and eye_mask[by, bx]:
            canvas[by, bx] = (122, 118, 140)

    # Glowing lantern beacon
    lx_c = int(round(cx + 13.0 * scale))
    ly_c = int(round(cy - 2.0 * scale))
    r_halo = int(round(3.6 * scale))
    for dy in range(-r_halo, r_halo + 1):
        for dx in range(-r_halo, r_halo + 1):
            d = math.hypot(dx, dy) / scale
            xi, yi = lx_c + dx, ly_c + dy
            if not (0 <= xi < W and 0 <= yi < H and eye_mask[yi, xi]):
                continue
            if d <= 0.9:
                canvas[yi, xi] = lamp_hi
            elif d <= 1.75:
                canvas[yi, xi] = lamp_warm
            elif d <= 2.6:
                canvas[yi, xi] = (182, 146, 98)
            elif d <= 3.4:
                canvas[yi, xi] = (112, 86, 80)

    # Shimmering lantern reflection in dark water below jetty
    for oy, col in [(9.0, lamp_warm), (11.2, (168, 134, 92)), (13.4, (110, 86, 78))]:
        put_r(13.0, oy, col)

    # Ant 1: Arlo (yellow hat, orange head, blue jacket, orange abdomen, green legs)
    put_r(-9.5, -1.5, (236, 196, 108))
    put_r(-8.5, -1.5, (236, 196, 108))
    put_r(-9.5, -0.5, (218, 104, 74))
    put_r(-8.5, -0.5, (218, 104, 74))
    put_r(-9.5,  0.6, (82, 136, 186))
    put_r(-10.5, 1.5, (202, 96, 70))
    put_r(-9.5,  1.6, (82, 136, 186))
    put_r(-9.5,  2.6, (98, 134, 88))
    put_r(-8.5,  2.6, (98, 134, 88))

    # Ant 2: Satria (green cap, orange head, green backpack, rod toward lantern)
    put_r(2.0, -1.5, (108, 198, 110))
    put_r(3.0, -1.5, (108, 198, 110))
    put_r(2.0, -0.5, (224, 108, 76))
    put_r(3.0, -0.5, (224, 108, 76))
    put_r(1.0,  0.6, (98, 188, 102))
    put_r(2.0,  0.6, (190, 92, 70))
    put_r(3.0,  1.8, (136, 80, 72))
    put_exact(5.0, 1.4, (204, 168, 118))
    put_exact(7.0, 0.3, (204, 168, 118))
    put_exact(9.0, -0.7, (204, 168, 118))


def draw_pixel_fog_wisp(canvas, x0, x1, y_fn, thick_fn, col_core, col_soft, avoid_mask=None):
    """
    Draw a clean, crisp pixel-art horizontal pre-dawn mist wisp:
    smooth stepped flat mist strata tapering cleanly into 1px horizontal tips
    (ZERO comb-teeth noise, ZERO blur!).
    """
    ix0, ix1 = max(0, int(x0)), min(W - 1, int(x1))
    span = max(1.0, x1 - x0)
    for x in range(ix0, ix1 + 1):
        t = max(0.0, min(1.0, (x - x0) / span))
        env = max(0.0, math.sin(t * math.pi)) ** 0.9
        yc = y_fn(x)
        th = thick_fn(x) * env
        if th < 0.35:
            continue
        y_lo = max(0, int(round(yc - th)))
        y_hi = min(H - 1, int(round(yc + th)))
        for y in range(y_lo, y_hi + 1):
            if avoid_mask is not None and avoid_mask[y, x]:
                continue
            d = abs(y - yc) / max(0.5, th)
            canvas[y, x] = col_core if d < 0.45 else col_soft


# =============================================================================
# 1. NAGA KABUT (SEA DRAGON — PRE-DAWN FOG, MENACING)
# =============================================================================
def render_serpent_frame(frame_idx):
    """
    Frames:
      0: lid half open
      1: fully open with pupil wide
      2: pupil narrowed to a thin slit
      3: pupil narrowest with iris glowing brighter
      4: closed (blink)
    """
    # Exact palette from neon_serpent.py
    SCALE_DEEP  = (30, 60, 76)
    SCALE_DARK  = (44, 88, 100)
    SCALE_MID   = (64, 126, 128)
    SCALE_LIGHT = (98, 168, 152)
    SCALE_HI    = (148, 210, 186)
    SCALE_SPEC  = (206, 240, 218)
    SCALE_RAMP  = [SCALE_DEEP, SCALE_DARK, SCALE_MID, SCALE_LIGHT, SCALE_HI, SCALE_SPEC]

    BELLY_SEAM  = (84, 88, 82)
    BELLY_DEEP  = (142, 136, 108)
    BELLY_MID   = (194, 186, 146)
    BELLY_LIGHT = (230, 222, 184)
    BELLY_HI    = (248, 244, 218)

    FRILL_DEEP  = (106, 44, 72)
    FRILL_DARK  = (154, 68, 96)
    FRILL_MID   = (204, 108, 126)
    FRILL_LIGHT = (234, 154, 162)
    FRILL_HI    = (250, 208, 202)

    HORN_DEEP   = (100, 88, 78)
    HORN_DARK   = (144, 130, 112)
    HORN_MID    = (194, 182, 154)
    HORN_LIGHT  = (228, 220, 192)
    HORN_HI     = (248, 244, 224)

    EYE_SOCKET  = (28, 40, 54)
    EYE_RIM     = (156, 72, 26)
    EYE_MID     = (226, 146, 40)
    EYE_BRIGHT  = (250, 208, 86)
    EYE_CORE    = (255, 248, 180)
    EYE_GLINT   = (255, 253, 240)
    PUPIL_COL   = (22, 14, 20)

    FOG_WARM    = (237, 234, 227)
    FOG_PALE    = (246, 244, 238)
    FOG_COOL    = (214, 224, 236)
    FOG_MIST    = (184, 214, 214)  # pale jade-mist tint where thin fog veils scales

    params = [
        # (open_top, open_bot, pupil_w, glow, brow_furrow, fog_dx)
        (0.42, 0.58, 12.0, 0.00,  0.0,   0.0),  # 0: lid half open
        (1.00, 1.00, 18.0, 0.06, -1.5,   8.0),  # 1: fully open, pupil wide
        (0.92, 0.98,  6.8, 0.24,  2.2,  16.0),  # 2: pupil narrowed to thin slit
        (0.86, 0.96,  2.6, 0.92,  4.2,  24.0),  # 3: pupil narrowest, iris glowing brighter
        (0.00, 0.00,  4.0, 0.00,  1.5,  32.0),  # 4: closed (blink)
    ]
    open_top, open_bot, pupil_w, glow, brow_furrow, fog_dx = params[frame_idx]

    canvas = np.zeros((H, W, 3), dtype=np.uint8)

    # 1. PRE-DAWN MISTY SKY BACKGROUND
    canvas[YY < 26] = FOG_COOL
    canvas[(YY >= 26) & (YY < 48)] = FOG_WARM
    canvas[YY >= 48] = FOG_PALE

    # 2. DRAGON HEAD SILHOUETTE + SWEPT-BACK ROSE-CORAL BROW CREST + ANTLER HORN BASE
    head_top = catmull_rom([
        (-6,  42), (32,  36), (76,  31), (124, 25),
        (174, 20), (222, 16), (268, 18), (326, 28),
    ], steps=12)
    head_mask = poly_mask(head_top + [(326, 186), (-6, 186)])

    # Weathered ancient antler horn base rising dynamically from upper-right temple
    horn_poly = catmull_rom([
        (254, 24), (268, 12), (285, 1), (300, -6),
        (320, -6), (308, 9), (294, 24), (280, 34), (254, 30),
    ], steps=10)
    horn_mask = poly_mask(horn_poly)

    hy_l, hx_l = np.nonzero(horn_mask)
    for y, x in zip(hy_l, hx_l):
        u = ((x - 280.0) * 0.65 + (y - 14.0) * 0.76) / 15.0
        ridge = 0.14 * math.sin((x - y) * 0.45)
        v = u + ridge
        if v < -0.55:
            c = HORN_HI
        elif v < -0.15:
            c = HORN_LIGHT
        elif v < 0.25:
            c = HORN_MID
        elif v < 0.62:
            c = HORN_DARK
        else:
            c = HORN_DEEP
        canvas[y, x] = c

    # FIERCE SWEPT-BACK ROSE-CORAL BROW RIDGE (organic dragon crest curving backward!)
    # Sweeps fiercely from above the snout bridge up and back over the eye socket!
    bf = brow_furrow
    frill_outline = [
        (56, 44 + bf * 0.3),          # tapered front root on snout ridge
        (88, 25 + bf * 0.3),          # swept-back spine 1 tip
        (92, 31 + bf * 0.4),          # concave scalloped web dip
        (132, 13 + bf * 0.4),         # swept-back spine 2 tip
        (136, 22 + bf * 0.5),         # web dip
        (178, 5 + bf * 0.5),          # tallest fierce apex spine 3!
        (182, 16 + bf * 0.5),         # web dip
        (224, 4 + bf * 0.4),          # swept-back spine 4 tip
        (228, 17 + bf * 0.4),         # web dip
        (268, 9 + bf * 0.3),          # swept-back spine 5 tip
        (270, 24 + bf * 0.3),
        (304, 21 + bf * 0.2),         # trailing rear crest tip
        (292, 42 + bf * 0.3),
        (246, 38 + bf * 0.5),         # curved fleshy base hugging the jade brow arch!
        (192, 36 + bf * 0.6),
        (136, 39 + bf * 0.5),
        (88,  44 + bf * 0.4),
        (56,  44 + bf * 0.3),
    ]
    frill_mask = poly_mask(frill_outline)

    # 3. BASE SCULPTED JADE-TEAL DRAGON SCALES
    ecx, ecy = 172.0, 95.0
    dx = XX - ecx
    dy = YY - ecy
    u_orb = (dx * 0.96 - dy * 0.26) / 68.0
    v_orb = (dx * 0.26 + dy * 0.96) / 40.0
    r_orb = np.hypot(u_orb, v_orb)

    brow_y = 48.0 + bf * 0.6 - (XX - 150.0) * 0.08 + 7.0 * np.sin((XX - 110.0) * 0.018)
    dist_brow = YY - brow_y

    base_val = (
        0.58
        - (XX - 120.0) * 0.0017
        - (YY - 80.0) * 0.0023
        + np.exp(-((dist_brow - 4.0) / 14.0) ** 2) * 0.28
        - np.maximum(0.0, 1.38 - r_orb) * 0.50
    )

    # Curved overlapping jade dragon scales radiating organically across cheek & snout
    sc_x = XX * 0.98 + YY * 0.16 + 7.5 * np.sin(YY * 0.04)
    sc_y = YY * 0.98 - XX * 0.16 + 5.0 * np.cos(XX * 0.03)
    sc_w, sc_h = 18.0, 13.0
    row_i = np.floor(sc_y / sc_h)
    u_sc = ((sc_x + (row_i % 2) * (sc_w * 0.5)) % sc_w) / sc_w - 0.5
    v_sc = (sc_y % sc_h) / sc_h - 0.5
    d_scale = np.hypot(u_sc * 1.45, (v_sc + 0.12) * 1.65)
    scale_seam = d_scale > 0.74
    scale_bevel = (d_scale < 0.68) & (v_sc < -0.10) & (u_sc < 0.22)
    scale_shade = (d_scale > 0.52) & (d_scale <= 0.74) & (v_sc > 0.05)

    val_s = base_val.copy()
    val_s[scale_bevel] += 0.15
    val_s[scale_shade] -= 0.14
    val_s[scale_seam] -= 0.30

    band_idx = np.clip(np.floor(val_s * len(SCALE_RAMP)).astype(np.int32), 0, len(SCALE_RAMP) - 1)
    for bi, col in enumerate(SCALE_RAMP):
        canvas[head_mask & (band_idx == bi)] = col

    # 4. LOWER-LEFT PALE IVORY JAW SCUTES
    jaw_top = catmull_rom([(-4, 138), (26, 148), (56, 161), (86, 175), (96, 184)], steps=10)
    jaw_mask = poly_mask([(-4, 184)] + jaw_top + [(96, 184)]) & head_mask
    jy_l, jx_l = np.nonzero(jaw_mask)
    for y, x in zip(jy_l, jx_l):
        seg = (x * 0.85 + y * 0.52)
        seg_pos = (seg % 16.0) / 16.0
        if seg_pos < 0.13:
            c = BELLY_SEAM
        elif seg_pos < 0.30:
            c = BELLY_HI if x < 52 else BELLY_LIGHT
        elif seg_pos < 0.65:
            c = BELLY_LIGHT if x < 60 else BELLY_MID
        else:
            c = BELLY_DEEP
        canvas[y, x] = c
    draw_curve(canvas, jaw_top, SCALE_DEEP, thickness=2, clip_mask=head_mask)

    # 5. PAINT THE SWEPT-BACK ROSE-CORAL BROW CREST (angled backward spine ribs + luminous coral webs!)
    spines = [
        ((88, 25 + bf * 0.3),  (66, 43 + bf * 0.4)),
        ((132, 13 + bf * 0.4), (104, 41 + bf * 0.5)),
        ((178, 5 + bf * 0.5),  (148, 38 + bf * 0.6)),
        ((224, 4 + bf * 0.4),  (194, 37 + bf * 0.6)),
        ((268, 9 + bf * 0.3),  (238, 38 + bf * 0.5)),
        ((304, 21 + bf * 0.2), (274, 41 + bf * 0.4)),
    ]
    fy_l, fx_l = np.nonzero(frill_mask)
    for y, x in zip(fy_l, fx_l):
        t_h = max(0.0, min(1.0, (y - (6.0 + bf * 0.4)) / 36.0))
        min_d = 99.0
        for (x0, y0), (x1, y1) in spines:
            vx, vy = x1 - x0, y1 - y0
            L2 = vx * vx + vy * vy + 1e-6
            proj = max(0.0, min(1.0, ((x - x0) * vx + (y - y0) * vy) / L2))
            d = math.hypot(x - (x0 + proj * vx), y - (y0 + proj * vy))
            if d < min_d:
                min_d = d
        if min_d < 1.8:
            c = FRILL_HI if t_h < 0.50 else FRILL_LIGHT
        elif min_d < 3.0:
            c = FRILL_DARK if t_h > 0.52 else FRILL_MID
        else:
            if t_h < 0.22:
                c = FRILL_HI
            elif t_h < 0.46:
                c = FRILL_LIGHT
            elif t_h < 0.70:
                c = FRILL_MID
            elif t_h < 0.86:
                c = FRILL_DARK
            else:
                c = FRILL_DEEP
        canvas[y, x] = c

    # Crisp dark scale-root seam tucking the rose-coral brow crest organically into the jade brow!
    frill_base = catmull_rom([
        (56, 44 + bf * 0.3), (108, 42 + bf * 0.5), (168, 37 + bf * 0.6),
        (232, 38 + bf * 0.5), (290, 42 + bf * 0.3),
    ], steps=12)
    draw_curve(canvas, frill_base, FRILL_DEEP, thickness=2, clip_mask=head_mask)

    # 6. HEAVY FIERCE SUPRAORBITAL JADE BROW PLATES (furrowing lower in Frames 2 & 3 for menace!)
    draw_ribbon_fold(
        canvas,
        [(46, 56 + bf * 0.4), (98, 49 + bf * 0.7), (156, 44 + bf * 1.05),
         (216, 42 + bf * 0.8), (274, 48 + bf * 0.4)],
        toward_pt=(172, 128),
        w_top=5.8, w_mid=3.8, w_bot=4.2,
        col_top=SCALE_HI, col_mid=SCALE_DEEP, col_bot=SCALE_DARK,
        clip_mask=head_mask,
    )
    # Armored supraorbital scute joints along the fierce overhanging brow ledge
    for sx in (82, 118, 156, 196, 236):
        by_top = 46 - (sx - 150) * 0.06 + bf * 0.85
        draw_curve(canvas, [(sx, by_top - 7), (sx - 4, by_top + 4)], SCALE_DEEP, clip_mask=head_mask)
        draw_curve(canvas, [(sx + 1, by_top - 7), (sx - 3, by_top + 4)], SCALE_SPEC, clip_mask=head_mask)

    # Muscular cheek & snout ridges framing the orbital socket
    draw_ribbon_fold(
        canvas,
        [(84, 134), (138, 146), (198, 142), (248, 124), (284, 102)],
        toward_pt=(172, 70),
        w_top=3.2, w_mid=2.8, w_bot=3.4,
        col_top=SCALE_DARK, col_mid=SCALE_DEEP, col_bot=SCALE_LIGHT,
        clip_mask=head_mask,
    )
    draw_ribbon_fold(
        canvas,
        [(102, 109), (66, 113), (30, 120), (0, 129)],
        toward_pt=(110, 175),
        w_top=2.4, w_mid=2.4, w_bot=2.4,
        col_top=SCALE_LIGHT, col_mid=SCALE_DEEP, col_bot=SCALE_DARK,
        clip_mask=head_mask,
    )
    draw_ribbon_fold(
        canvas,
        [(246, 80), (278, 70), (312, 66)],
        toward_pt=(280, 140),
        w_top=2.4, w_mid=2.4, w_bot=2.2,
        col_top=SCALE_LIGHT, col_mid=SCALE_DEEP, col_bot=SCALE_DARK,
        clip_mask=head_mask,
    )

    # 7. FIERCE REPTILIAN EYE APERTURE + SCULPTED ARMORED EYELIDS
    x_l, y_l = 104.0, 109.0
    x_r, y_r = 244.0, 81.0
    # Brow furrowing presses upper arch slightly flatter/fiercer in Frames 2 & 3
    top_arch = [(134, 68 + bf * 1.1), (174, 58 + bf * 1.2), (214, 62 + bf * 0.7)]
    bot_arch = [(138, 129), (178, 131), (218, 117)]
    seam_pts = [(138, 105), (176, 98), (214, 91)]

    y_top, y_bot, y_seam, eye_mask = build_lid_curves(
        x_l, y_l, x_r, y_r, top_arch, bot_arch, seam_pts, open_top, open_bot
    )
    _, _, _, full_socket = build_lid_curves(
        x_l, y_l, x_r, y_r, top_arch, bot_arch, seam_pts, 1.0, 1.0
    )

    sock_dil_2 = ndimage.binary_dilation(full_socket, iterations=2) & (~full_socket)
    sock_dil_5 = ndimage.binary_dilation(full_socket, iterations=5) & (~sock_dil_2) & (~full_socket)
    canvas[sock_dil_2] = EYE_SOCKET
    sy5, sx5 = np.nonzero(sock_dil_5)
    for y, x in zip(sy5, sx5):
        if y < y_seam[x] - 4:
            canvas[y, x] = SCALE_DEEP
        elif y > y_seam[x] + 10:
            canvas[y, x] = SCALE_LIGHT if x < 205 else SCALE_MID
        else:
            canvas[y, x] = SCALE_DARK

    # Sculpted curved reptilian eyelid folds (smooth domed jade lid — NO brick grid!)
    lid_skin = full_socket & (~eye_mask)
    ly_l, lx_l = np.nonzero(lid_skin)
    for y, x in zip(ly_l, lx_l):
        is_upper = y <= y_top[x] + 0.5
        dx_l = (x - ecx) / 68.0
        dy_l = (y - ecy) / 36.0
        r_b = math.hypot(dx_l, dy_l)
        dist_edge = (y_top[x] - y) if is_upper else (y - y_bot[x])
        dome = 0.58 - 0.24 * dx_l - 0.34 * dy_l - 0.16 * (r_b * r_b)
        if is_upper:
            # Smooth armored reptilian lid rim + sculpted parallel upper lid fold
            if 1.5 <= dist_edge <= 5.0:
                dome += 0.22
            elif 9.0 <= dist_edge <= 12.5:
                dome -= 0.26
            elif 13.5 <= dist_edge <= 19.0:
                dome += 0.14
            elif 22.0 <= dist_edge <= 25.0:
                dome -= 0.20
        else:
            dome += 0.08
            if 1.5 <= dist_edge <= 4.5:
                dome += 0.18
            elif 8.5 <= dist_edge <= 11.5:
                dome -= 0.22
        bi = int(max(0, min(len(SCALE_RAMP) - 1, math.floor(dome * len(SCALE_RAMP)))))
        canvas[y, x] = SCALE_RAMP[bi]

    # 8. GLOWING AMBER IRIS + RAZOR-SHARP VERTICAL SLIT PUPIL
    if np.any(eye_mask):
        ey_l, ex_l = np.nonzero(eye_mask)
        iris_rx, iris_ry = 58.0, 35.0
        slit_h = 28.5 + (2.5 if pupil_w < 5.0 else 0.0)
        cos_a, sin_a = math.cos(-0.19), math.sin(-0.19)

        for y, x in zip(ey_l, ex_l):
            dx_e = x - ecx
            dy_e = y - ecy
            lx = dx_e * cos_a - dy_e * sin_a
            ly = dx_e * sin_a + dy_e * cos_a

            r_iris = math.hypot(lx / iris_rx, ly / iris_ry)
            d_top_lid = y - y_top[x]
            d_bot_lid = y_bot[x] - y

            # Lenticular razor-sharp vertical slit pupil (always crisp dark core!)
            ny_s = abs(ly) / slit_h
            if ny_s < 1.0:
                half_w = (pupil_w * 0.5) * ((1.0 - ny_s * ny_s) ** 0.72)
                if pupil_w < 3.5 and ny_s < 0.72:
                    half_w = max(half_w, 1.05)  # guarantee solid unbroken 2px needle slit!
            else:
                half_w = -1.0

            if half_w > 0.0 and abs(lx) <= half_w:
                canvas[y, x] = PUPIL_COL
                continue

            slit_dist = max(0.0, abs(lx) - max(0.0, half_w)) if ny_s < 1.0 else math.hypot(lx, (abs(ly) - slit_h) * 0.7)
            ang = math.atan2(ly, lx)
            ray = 0.48 * math.sin(ang * 18.0) + 0.30 * math.cos(ang * 11.0 + 0.8)

            # Fiery molten amber depth: glowing incandescent core hugging the slit,
            # rich amber-copper outer limbus retained even at peak glow so it radiates heat!
            inner_fire = math.exp(-(slit_dist / (13.0 + 13.0 * glow)) ** 1.5)
            iris_v = 0.86 - 0.68 * r_iris + 0.36 * inner_fire + 0.14 * ray + 0.24 * glow

            shadow_depth = 6.5 - 2.0 * glow
            if d_top_lid < shadow_depth:
                iris_v -= (0.48 - 0.14 * glow) * (shadow_depth - d_top_lid) / shadow_depth
            if d_bot_lid < 2.2:
                iris_v -= 0.14

            if r_iris > 0.96:
                c = EYE_SOCKET
            elif iris_v > 0.90:
                c = EYE_CORE
            elif iris_v > 0.64:
                c = EYE_BRIGHT
            elif iris_v > 0.36:
                c = EYE_MID
            elif iris_v > 0.15:
                c = EYE_RIM
            else:
                c = EYE_SOCKET
            canvas[y, x] = c

        # Crisp wet corneal catchlights
        for dy_c in range(-5, 6):
            for dx_c in range(-9, 10):
                d_c = math.hypot(dx_c / 8.5, dy_c / 4.2)
                xi, yi = int(ecx - 25 + dx_c), int(ecy - 12 + dy_c)
                if 0 <= xi < W and 0 <= yi < H and eye_mask[yi, xi]:
                    if d_c < 0.68:
                        canvas[yi, xi] = EYE_GLINT
                    elif d_c < 1.0:
                        canvas[yi, xi] = EYE_CORE
        for (gx, gy, gc) in [
            (ecx + 22, ecy + 7, EYE_GLINT),
            (ecx + 23, ecy + 7, EYE_GLINT),
            (ecx + 22, ecy + 8, EYE_CORE),
        ]:
            put(canvas, gx, gy, gc, eye_mask)

    # Crisp #2a1b22 INK eyelid rim & closed seam
    xs_lid = np.arange(int(x_l), int(x_r) + 1)
    top_pts = [(float(x), float(y_top[x])) for x in xs_lid]
    bot_pts = [(float(x), float(y_bot[x])) for x in xs_lid]

    if np.any(eye_mask):
        if glow > 0.5:
            # Blazing amber reflection kissing the inner eyelid margins in Frame 3!
            draw_curve(canvas, [(x, y - 2) for x, y in top_pts[14:-14]], EYE_MID)
            draw_curve(canvas, [(x, y + 2) for x, y in bot_pts[14:-14]], EYE_BRIGHT)
        else:
            draw_curve(canvas, [(x, y + 2) for x, y in bot_pts[12:-12]], SCALE_HI)
        draw_curve(canvas, top_pts, INK, thickness=2)
        draw_curve(canvas, bot_pts, INK, thickness=2)
        crease_pts = [(x, y - 9 - 2 * open_top) for x, y in top_pts[10:-10:4]]
        draw_curve(canvas, crease_pts, SCALE_DEEP)
        draw_curve(canvas, [(x, y - 1) for x, y in crease_pts], SCALE_HI)
    else:
        seam_line = [(float(x), float(y_seam[x])) for x in xs_lid]
        draw_curve(canvas, [(x, y - 2) for x, y in seam_line[10:-10]], SCALE_HI)
        draw_curve(canvas, [(x, y + 2) for x, y in seam_line[10:-10]], SCALE_LIGHT)
        draw_curve(canvas, seam_line, INK, thickness=2)
        crease_pts = [(x, y - 10) for x, y in seam_line[14:-14:4]]
        draw_curve(canvas, crease_pts, SCALE_DEEP)

    # 9. CRISP 1PX #2a1b22 INK OUTLINE STRICTLY WHERE DRAGON MEETS PRE-DAWN AIR
    dragon_solid = head_mask | frill_mask | horn_mask
    add_air_outline(canvas, dragon_solid, air_mask=~dragon_solid, ink=INK)

    # 10. WET MORNING WATER RUNNELS
    draw_water_runnels(
        canvas,
        [(46, 54, 14), (92, 42, 11), (242, 48, 15), (288, 68, 14), (72, 126, 12)],
        SCALE_SPEC, SCALE_HI, avoid_mask=eye_mask,
    )

    # 11. CRISP, GRACEFUL DRIFTING PRE-DAWN FOG WISPS (clean stepped pixel ribbons!)
    #     Drifting smoothly across sky & lower cheek scales — never slicing over the coral crest or eye!
    draw_pixel_fog_wisp(
        canvas,
        x0=-18 + fog_dx, x1=128 + fog_dx,
        y_fn=lambda x: 14.0 + 2.4 * math.sin((x - fog_dx) * 0.038),
        thick_fn=lambda x: 2.2,
        col_core=FOG_PALE, col_soft=FOG_WARM, avoid_mask=eye_mask | frill_mask,
    )
    draw_pixel_fog_wisp(
        canvas,
        x0=-20 + fog_dx * 1.15, x1=158 + fog_dx * 1.15,
        y_fn=lambda x: 149.0 + 3.0 * math.sin((x - fog_dx) * 0.032),
        thick_fn=lambda x: 3.0,
        col_core=FOG_WARM, col_soft=FOG_MIST, avoid_mask=eye_mask,
    )
    draw_pixel_fog_wisp(
        canvas,
        x0=166 + fog_dx * 0.9, x1=336 + fog_dx * 0.9,
        y_fn=lambda x: 164.0 + 2.6 * math.cos((x - fog_dx) * 0.036),
        thick_fn=lambda x: 2.8,
        col_core=FOG_PALE, col_soft=FOG_MIST, avoid_mask=eye_mask,
    )
    draw_pixel_fog_wisp(
        canvas,
        x0=-10 + fog_dx * 1.35, x1=94 + fog_dx * 1.35,
        y_fn=lambda x: 123.0 + 1.8 * math.sin((x - fog_dx) * 0.05),
        thick_fn=lambda x: 1.5,
        col_core=FOG_PALE, col_soft=FOG_MIST, avoid_mask=eye_mask,
    )

    return canvas


# =============================================================================
# 2. SI MATA MALAM (GIANT SQUID — NEW-MOON NIGHT, MENACING)
# =============================================================================
def render_squid_frame(frame_idx):
    """
    Frames:
      0: opening
      1: open
      2: pupil dilated larger with reflection bigger
      3: same with skin folds twitching
      4: closed
    """
    PUPIL        = (24, 14, 26)
    PUPIL_MID    = (40, 26, 54)
    PUPIL_GLOSS  = (78, 70, 118)

    SKIN_DEEP    = (58, 24, 52)
    SKIN_DARK    = (88, 36, 68)
    SKIN_MID     = (128, 52, 88)
    SKIN_ROSE    = (168, 76, 108)
    SKIN_LIGHT   = (208, 114, 138)
    SKIN_HI      = (238, 162, 176)
    SKIN_RAMP    = [SKIN_DEEP, SKIN_DARK, SKIN_MID, SKIN_ROSE, SKIN_LIGHT, SKIN_HI]

    IRID_MID     = (146, 140, 204)
    IRID_HI      = (206, 204, 242)
    LAMP_SKIN    = (234, 166, 146)
    LAMP_WARM    = (244, 206, 144)
    LAMP_HI      = (255, 242, 194)

    SCLERA_HI    = (202, 188, 206)
    SCLERA_MID   = (150, 134, 168)
    SCLERA_SHADE = (96, 78, 120)

    IRIS_DEEP    = (100, 52, 26)
    IRIS_DARK    = (150, 84, 34)
    IRIS_MID     = (208, 136, 46)
    IRIS_LIGHT   = (246, 198, 82)
    IRIS_HI      = (255, 242, 166)

    INK_DEEP     = (27, 21, 52)
    INK_MID      = (36, 30, 72)
    INK_EDGE     = (47, 42, 94)
    INK_PURPLE_1 = (66, 26, 78)
    INK_PURPLE_2 = (94, 38, 104)
    SEA_RIPPLE   = (58, 66, 124)
    FOAM_HI      = (236, 242, 255)
    FOAM_MID     = (172, 188, 230)
    FOAM_SHADE   = (106, 122, 180)
    DRIP_HI      = (204, 216, 246)
    DRIP_MID     = (134, 148, 202)
    SKY_DARK     = (28, 34, 72)
    SKY_MID      = (38, 46, 94)

    params = [
        # (open_top, open_bot, pupil_rx, pupil_ry, refl_scale, twitch, ink_phase)
        (0.42, 0.45, 22.0, 19.0, 0.92, 0.0, 0.0),  # 0: opening
        (1.00, 1.00, 24.5, 21.0, 1.00, 0.0, 1.0),  # 1: open
        (1.00, 1.00, 34.5, 28.5, 1.38, 0.0, 2.0),  # 2: pupil dilated larger, reflection bigger
        (0.95, 0.95, 34.5, 28.5, 1.38, 1.0, 3.0),  # 3: same + skin folds twitching
        (0.00, 0.00, 24.0, 20.0, 1.00, 0.2, 4.0),  # 4: closed
    ]
    open_top, open_bot, pupil_rx, pupil_ry, refl_scale, twitch, ink_phase = params[frame_idx]

    canvas = np.zeros((H, W, 3), dtype=np.uint8)

    # 1. STARRY NEW-MOON NIGHT SKY IN UPPER CORNERS
    canvas[YY < 26] = SKY_DARK
    canvas[YY >= 26] = SKY_MID
    for sx, sy, sc in [(14, 9, FOAM_HI), (34, 16, FOAM_MID), (284, 10, FOAM_HI),
                       (305, 18, FOAM_MID), (266, 6, FOAM_MID), (52, 6, FOAM_MID)]:
        put(canvas, sx, sy, sc)

    # 2. COLOSSAL DOMED GIANT SQUID HEAD RISING OUT OF INK-STAINED WATER
    tw = twitch
    dome_top = catmull_rom([
        (-6, 32 + tw * 1.6), (36, 18 - tw * 1.2), (94, 8 + tw * 0.6),
        (162, 4 - tw * 1.4), (230, 8 + tw * 0.6), (286, 18 - tw * 1.2), (326, 34 + tw * 1.6),
    ], steps=14)
    wl_x = np.arange(W, dtype=np.float32)
    wl_y = (
        151.0
        + 3.5 * np.sin(wl_x * 0.032 + ink_phase * 0.45)
        + 1.8 * np.cos(wl_x * 0.075 - ink_phase * 0.3)
        - 4.5 * np.exp(-((wl_x - 162.0) / 110.0) ** 2)
    )
    dome_poly_mask = poly_mask(dome_top + [(326, 184), (-6, 184)])
    head_mask = dome_poly_mask & (YY < wl_y[None, :])
    air_mask = ~dome_poly_mask

    # Smooth distance below curved dome crest (eliminates ANY hard vertical stripes!)
    d_arr = np.array(dome_top, dtype=np.float32)
    d_ord = np.argsort(d_arr[:, 0])
    dome_y_arr = np.interp(wl_x, d_arr[d_ord, 0], d_arr[d_ord, 1])
    d_dome = YY - dome_y_arr[None, :]

    ecx, ecy = 162.0, 82.0

    # 3. CONTINUOUS SCULPTURAL WET FLESHY SQUID SKIN (smooth curved bands, zero polka dots!)
    u = (XX - ecx) / 145.0
    v = (YY - (ecy + 10.0)) / 86.0
    r_eye = np.hypot((XX - ecx) / 76.0, (YY - ecy) / 52.0)

    sky_l = -0.35 * u - 0.72 * v + 0.32
    ldist = np.hypot(XX - 236.0, YY - 18.0)
    lamp_l = np.clip(1.0 - ldist / 145.0, 0.0, 1.0) ** 1.35

    socket_pit = np.maximum(0.0, 1.32 - r_eye) * 0.50
    brow_boost = np.exp(-((d_dome - 6.0) / 11.0) ** 2) * 0.24
    # Flowing organic flesh ripples (curved along mantle, NOT uniform polka dots!)
    flow = 0.08 * np.sin((XX - ecx) * 0.045 + r_eye * 4.5 + tw * 1.1) * np.cos(YY * 0.04 - tw * 0.6)
    val = 0.42 + 0.32 * sky_l + 0.34 * lamp_l + brow_boost - socket_pit + flow

    band = np.clip(np.floor(val * len(SKIN_RAMP)).astype(np.int32), 0, len(SKIN_RAMP) - 1)
    for bi, col in enumerate(SKIN_RAMP):
        canvas[head_mask & (band == bi)] = col

    # Organic curved wet night-sky iridescent sheen (left upper crest, tapered smoothly!)
    irid_curve = catmull_rom([(12, 27), (52, 16), (98, 9), (138, 7)], steps=14)
    draw_ribbon_fold(
        canvas, irid_curve, toward_pt=(162, 120),
        w_top=0.0, w_mid=2.5, w_bot=3.5,
        col_top=None, col_mid=IRID_HI, col_bot=IRID_MID,
        taper_ends=True, clip_mask=head_mask,
    )
    # Organic curved warm lantern bounce rim (right upper crest, tapered smoothly!)
    lamp_curve = catmull_rom([(184, 7), (226, 10), (268, 17), (306, 29)], steps=14)
    draw_ribbon_fold(
        canvas, lamp_curve, toward_pt=(162, 120),
        w_top=0.0, w_mid=2.8, w_bot=4.2,
        col_top=None, col_mid=LAMP_WARM, col_bot=LAMP_SKIN,
        taper_ends=True, clip_mask=head_mask,
    )

    # 4. THICK CONCENTRIC WET FLESHY FOLDS (visibly bunching, twitching & rippling in Frame 3!)
    t_in = tw * 4.2
    t_w1 = tw * 3.8
    t_w2 = -tw * 3.8

    # Massive overhanging supraorbital mantle fold
    draw_ribbon_fold(
        canvas,
        [(36, 44 + t_w1), (94, 27 + t_in), (162, 21 + t_in * 1.25), (230, 27 + t_in), (288, 44 + t_w2)],
        toward_pt=(162, 115),
        w_top=4.2 + tw * 1.4, w_mid=3.6 + tw * 1.0, w_bot=3.8,
        col_top=SKIN_HI, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
        clip_mask=head_mask,
    )
    draw_curve(
        canvas,
        catmull_rom([(174, 20 + t_in), (214, 23 + t_in), (252, 32 + t_w2 * 0.5)], steps=12),
        LAMP_HI, clip_mask=head_mask,
    )
    draw_curve(
        canvas,
        catmull_rom([(62, 34 + t_w1 * 0.5), (104, 24 + t_in), (144, 20 + t_in)], steps=12),
        IRID_HI, clip_mask=head_mask,
    )

    # Left & right thick fleshy cheek folds (dramatically twitching/buckling in Frame 3!)
    draw_ribbon_fold(
        canvas,
        [(6, 86 + t_w2), (40, 72 + t_w1), (74, 67 + t_in), (94, 71 + t_in)],
        toward_pt=(162, 120),
        w_top=3.2 + tw * 1.2, w_mid=3.0 + tw * 1.0, w_bot=3.0,
        col_top=SKIN_HI if tw > 0.5 else SKIN_LIGHT, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
        clip_mask=head_mask,
    )
    draw_ribbon_fold(
        canvas,
        [(14, 112 - t_w1), (50, 105 + t_w2), (86, 103 - t_in)],
        toward_pt=(162, 145),
        w_top=2.8 + tw, w_mid=2.8 + tw * 1.2, w_bot=2.8,
        col_top=SKIN_LIGHT if tw > 0.5 else SKIN_ROSE, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
        clip_mask=head_mask,
    )
    draw_ribbon_fold(
        canvas,
        [(230, 71 + t_in), (256, 66 + t_w2), (288, 74 + t_w1), (314, 90)],
        toward_pt=(162, 120),
        w_top=3.2 + tw * 1.2, w_mid=3.0 + tw * 1.0, w_bot=3.0,
        col_top=LAMP_WARM if tw > 0.5 else LAMP_SKIN, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
        clip_mask=head_mask,
    )
    draw_ribbon_fold(
        canvas,
        [(238, 103 - t_in), (268, 107 + t_w1), (304, 118 + t_w2)],
        toward_pt=(162, 145),
        w_top=2.8 + tw, w_mid=2.8 + tw * 1.2, w_bot=2.8,
        col_top=SKIN_HI if tw > 0.5 else SKIN_LIGHT, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
        clip_mask=head_mask,
    )
    # Heavy lower under-eye orbital pouch fold
    draw_ribbon_fold(
        canvas,
        [(58, 126 + t_w1), (110, 138 - t_in), (162, 141 - t_in * 1.15), (214, 138 - t_in), (266, 126 + t_w2)],
        toward_pt=(162, 60),
        w_top=3.4, w_mid=3.2 + tw * 1.2, w_bot=3.6,
        col_top=SKIN_DARK, col_mid=SKIN_DEEP, col_bot=SKIN_HI if tw > 0.5 else SKIN_LIGHT,
        clip_mask=head_mask,
    )
    # Frame 3 twitching spasm folds bunching sharply around the eye on BOTH sides!
    if tw > 0.5:
        for tpts, hcol in [
            ([(38, 56), (66, 48), (94, 49)], IRID_HI),
            ([(230, 49), (258, 48), (286, 56)], LAMP_HI),
            ([(22, 132), (52, 120), (82, 119)], SKIN_HI),
            ([(242, 119), (272, 121), (300, 133)], SKIN_HI),
            ([(118, 15), (162, 12), (206, 15)], SKIN_HI),
        ]:
            draw_ribbon_fold(
                canvas, tpts, toward_pt=(162, 85),
                w_top=2.0, w_mid=2.4, w_bot=2.0,
                col_top=hcol, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
                clip_mask=head_mask,
            )

    # 5. HUGE CEPHALOPOD EYE APERTURE + FLESHY CONCENTRIC LIDS
    x_l, y_l = 96.0, 84.0
    x_r, y_r = 228.0, 84.0
    top_arch = [(120, 45 + t_in * 0.5), (162, 37 + t_in * 0.5), (204, 45 + t_in * 0.5)]
    bot_arch = [(120, 122 - t_in * 0.4), (162, 129 - t_in * 0.4), (204, 122 - t_in * 0.4)]
    seam_pts = [(128, 85), (162, 86), (196, 85)]

    y_top, y_bot, y_seam, eye_mask = build_lid_curves(
        x_l, y_l, x_r, y_r, top_arch, bot_arch, seam_pts, open_top, open_bot
    )
    _, _, _, full_socket = build_lid_curves(
        x_l, y_l, x_r, y_r, top_arch, bot_arch, seam_pts, 1.0, 1.0
    )

    sock_d1 = ndimage.binary_dilation(full_socket, iterations=2) & (~full_socket) & head_mask
    sock_d5 = ndimage.binary_dilation(full_socket, iterations=5) & (~sock_d1) & (~full_socket) & head_mask
    canvas[sock_d1] = INK
    sy5, sx5 = np.nonzero(sock_d5)
    for y, x in zip(sy5, sx5):
        if y < ecy - 10:
            if x > 170:
                canvas[y, x] = LAMP_WARM if (y < 47 and x < 214) else LAMP_SKIN
            else:
                canvas[y, x] = SKIN_HI if y < 47 else SKIN_LIGHT
        elif y > ecy + 22:
            canvas[y, x] = SKIN_HI if (126 <= x <= 198) else SKIN_LIGHT
        else:
            canvas[y, x] = SKIN_DEEP

    # Sculpted curved fleshy squid eyelids (smooth domed folds — NO radial sunburst stripes!)
    lid_skin = full_socket & (~eye_mask) & head_mask
    ly_l, lx_l = np.nonzero(lid_skin)
    for y, x in zip(ly_l, lx_l):
        is_upper = y <= y_top[x] + 0.5
        dx_l = (x - ecx) / 66.0
        dy_l = (y - ecy) / 46.0
        r_b = math.hypot(dx_l, dy_l)
        dist_edge = (y_top[x] - y) if is_upper else (y - y_bot[x])
        # Smooth sculpted spherical dome over the giant cephalopod eye
        v_lid = 0.56 - 0.14 * dx_l - 0.38 * dy_l - 0.24 * (r_b * r_b)
        if not is_upper:
            v_lid += 0.14
        # Soft curved wet fold ridge hugging the lid margin
        if 2.0 <= dist_edge <= 6.0:
            v_lid += 0.20
        elif 10.0 <= dist_edge <= 14.0:
            v_lid -= 0.16
        elif 15.0 <= dist_edge <= 20.0:
            v_lid += 0.12
        bi = int(max(0, min(len(SKIN_RAMP) - 1, math.floor(v_lid * len(SKIN_RAMP)))))
        col = SKIN_RAMP[bi]
        # Subtle curved wet lantern sheen on upper-right eyelid dome
        if is_upper and 172 <= x <= 208 and 54 <= y <= 76 and bi >= 4:
            col = LAMP_SKIN
        canvas[y, x] = col

    # 6. COLOSSAL GOLD-RINGED EYE + ABYSSAL BLACK PUPIL + REFLECTED JETTY/LANTERN/ANTS
    if np.any(eye_mask):
        ey_l, ex_l = np.nonzero(eye_mask)
        iris_rx, iris_ry = 56.0, 42.0

        for y, x in zip(ey_l, ex_l):
            dx_e = x - ecx
            dy_e = y - ecy
            d_top = y - y_top[x]

            r_iris = math.hypot(dx_e / iris_rx, dy_e / iris_ry)
            r_pupil = math.hypot(dx_e / pupil_rx, dy_e / pupil_ry)

            if r_pupil <= 1.0:
                c = PUPIL_MID if r_pupil > 0.88 else PUPIL
                sky_d = math.hypot((dx_e + pupil_rx * 0.22) / (pupil_rx * 0.72),
                                   (dy_e + pupil_ry * 0.44) / (pupil_ry * 0.38))
                if sky_d < 0.80 and dy_e < -pupil_ry * 0.12 and r_pupil < 0.90:
                    c = PUPIL_GLOSS if (sky_d < 0.46 and dy_e < -pupil_ry * 0.32) else PUPIL_MID
                canvas[y, x] = c

            elif r_iris <= 1.0:
                ang = math.atan2(dy_e, dx_e)
                rib = 0.48 * math.sin(ang * 22.0) + 0.30 * math.cos(ang * 13.0 + 0.6)
                t_ring = (r_iris - (pupil_rx / iris_rx)) / max(0.12, 1.0 - (pupil_rx / iris_rx))
                g_val = 0.94 - 0.62 * max(0.0, t_ring) + 0.16 * rib + 0.10 * (dx_e / iris_rx) - 0.10 * (dy_e / iris_ry)
                if d_top < 7.0:
                    g_val -= 0.54 * (7.0 - d_top) / 7.0
                if r_iris > 0.94:
                    c = INK if d_top < 9.0 else IRIS_DEEP
                elif g_val > 0.75:
                    c = IRIS_HI
                elif g_val > 0.55:
                    c = IRIS_LIGHT
                elif g_val > 0.36:
                    c = IRIS_MID
                elif g_val > 0.18:
                    c = IRIS_DARK
                else:
                    c = IRIS_DEEP
                canvas[y, x] = c
            else:
                # Tight deeply shadowed wet orbital corners
                if d_top < 9.0 or abs(dx_e) > 61.0:
                    c = SKIN_DEEP
                elif abs(dx_e) > 58.0:
                    c = SCLERA_SHADE
                else:
                    c = SCLERA_MID if dy_e < 6.0 else SCLERA_SHADE
                canvas[y, x] = c

        pupil_mask = eye_mask & (np.hypot((XX - ecx) / (pupil_rx - 1.5), (YY - ecy) / (pupil_ry - 1.5)) <= 1.0)
        draw_jetty_ants_reflection(
            canvas, pupil_mask,
            cx=ecx - 2.0, cy=ecy + 1.5,
            scale=refl_scale,
            lamp_hi=LAMP_HI, lamp_warm=LAMP_WARM,
        )

        # Crisp glossy wet corneal highlight
        for dy_c in range(-3, 4):
            for dx_c in range(-6, 7):
                if math.hypot(dx_c / 5.8, dy_c / 2.8) < 0.95:
                    xi, yi = int(ecx - 26 + dx_c), int(ecy - 20 + dy_c)
                    if 0 <= xi < W and 0 <= yi < H and eye_mask[yi, xi]:
                        canvas[yi, xi] = FOAM_HI if math.hypot(dx_c / 4.0, dy_c / 1.8) < 0.7 else IRID_HI

    # Crisp #2a1b22 INK eyelid rim / closed fleshy seam
    xs_lid = np.arange(int(x_l), int(x_r) + 1)
    top_pts = [(float(x), float(y_top[x])) for x in xs_lid]
    bot_pts = [(float(x), float(y_bot[x])) for x in xs_lid]
    if np.any(eye_mask):
        draw_curve(canvas, [(x, y - 2) for x, y in top_pts[12:-12]], SKIN_HI)
        draw_curve(canvas, [(x, y + 2) for x, y in bot_pts[12:-12]], SKIN_HI)
        draw_curve(canvas, top_pts, INK, thickness=2)
        draw_curve(canvas, bot_pts, INK, thickness=2)
    else:
        seam_line = [(float(x), float(y_seam[x])) for x in xs_lid]
        # Thick fleshy upper & lower lip roll meeting tightly along the closed seam
        draw_ribbon_fold(
            canvas, [(106, 76), (138, 72), (162, 71), (186, 72), (218, 76)],
            toward_pt=(162, 115), w_top=2.2, w_mid=2.2, w_bot=2.0,
            col_top=SKIN_HI, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
            clip_mask=full_socket,
        )
        draw_ribbon_fold(
            canvas, [(112, 97), (140, 101), (162, 102), (184, 101), (212, 97)],
            toward_pt=(162, 55), w_top=2.0, w_mid=2.0, w_bot=2.2,
            col_top=SKIN_DARK, col_mid=SKIN_DEEP, col_bot=SKIN_LIGHT,
            clip_mask=full_socket,
        )
        draw_curve(canvas, [(x, y - 2) for x, y in seam_line[10:-10]], SKIN_HI)
        draw_curve(canvas, [(x, y + 2) for x, y in seam_line[12:-12]], SKIN_LIGHT)
        draw_curve(canvas, seam_line, INK, thickness=2)

    # 7. CRISP 1PX #2a1b22 INK OUTLINE ONLY ON TOP DOME MEETING NIGHT SKY
    add_air_outline(canvas, head_mask, air_mask=air_mask, ink=INK)

    # 8. WET WATER RUNNELS
    draw_water_runnels(
        canvas,
        [(44, 48, 14), (82, 26, 13), (238, 30, 15), (278, 54, 14), (66, 124, 12), (252, 122, 12)],
        DRIP_HI, DRIP_MID, avoid_mask=eye_mask,
    )

    # 9. PURPLE INK STAINING DARK NEW-MOON WATER AT FRAME BOTTOM
    water_mask = YY >= wl_y[None, :]
    wy_l, wx_l = np.nonzero(water_mask)
    ph = ink_phase * 0.55
    for y, x in zip(wy_l, wx_l):
        dw = y - wl_y[x]
        swirl1 = math.sin(x * 0.055 + dw * 0.14 - ph) + 0.65 * math.cos(x * 0.092 - dw * 0.18 + ph * 0.7)
        swirl2 = math.sin(x * 0.032 - dw * 0.08 + ph * 0.5) * math.cos(x * 0.07 + dw * 0.11)
        plume = swirl1 * 0.55 + swirl2 * 0.45 + (0.28 if dw > 5 else -0.15)
        if dw < 2.2:
            c = FOAM_MID if ((x + int(ink_phase * 3)) % 11 < 6) else FOAM_SHADE
        elif plume > 0.62:
            c = INK_PURPLE_2
        elif plume > 0.24:
            c = INK_PURPLE_1
        elif plume > -0.18:
            c = INK_DEEP
        elif plume > -0.52:
            c = INK_MID
        else:
            c = INK_EDGE if (y % 4 == 0 and (x + y * 3) % 13 < 5) else INK_MID
        canvas[y, x] = c

    for (rx0, ry0, rlen, col) in [
        (16 + int(ink_phase * 2), 160, 22, SEA_RIPPLE),
        (78 - int(ink_phase * 2), 167, 28, INK_PURPLE_2),
        (142 + int(ink_phase * 3), 162, 34, FOAM_SHADE),
        (214 - int(ink_phase * 2), 169, 26, INK_PURPLE_2),
        (264 + int(ink_phase * 2), 159, 24, SEA_RIPPLE),
        (114 + int(ink_phase * 2), 174, 30, SEA_RIPPLE),
        (232 - int(ink_phase * 3), 175, 22, FOAM_SHADE),
    ]:
        for k in range(rlen):
            xi = rx0 + k
            if 0 <= xi < W and 0 <= ry0 < H and water_mask[ry0, xi]:
                canvas[ry0, xi] = col

    return canvas


# =============================================================================
# 3. LENTERA LAUT (LANTERN WHALE — FULL-MOON NIGHT, AWE & GENTLE)
# =============================================================================
def draw_photophore(canvas, cx, cy, rx, ry, rot, clip_mask, warm=True, boost=0.0):
    """Draw a jewel-like glowing boat-lantern photophore in crisp stepped cyan-gold bands."""
    c_r, s_r = math.cos(rot), math.sin(rot)
    rad = int(max(rx, ry) * 3.4) + 2
    y0, y1 = max(0, int(cy - rad)), min(H, int(cy + rad + 1))
    x0, x1 = max(0, int(cx - rad)), min(W, int(cx + rad + 1))

    GLOW_ABYSS = (24, 62, 104)
    GLOW_DEEP  = (32, 100, 134)
    GLOW_DARK  = (48, 146, 168)
    GLOW_MID   = (88, 206, 210)
    GLOW_HI    = (162, 246, 234)
    LAMP_AMBER = (232, 178, 92)
    LAMP_GOLD  = (250, 216, 122)
    LAMP_CORE  = (255, 250, 216)

    scale = 1.0 + 0.08 * boost
    for y in range(y0, y1):
        for x in range(x0, x1):
            if not clip_mask[y, x]:
                continue
            dx = x - cx
            dy = y - cy
            u = (dx * c_r + dy * s_r) / (rx * scale)
            v = (-dx * s_r + dy * c_r) / (ry * scale)
            d = math.hypot(u, v)
            if d > 2.55:
                continue
            if warm:
                if d < 0.48:
                    canvas[y, x] = LAMP_CORE
                elif d < 0.85:
                    canvas[y, x] = LAMP_GOLD
                elif d < 1.15:
                    canvas[y, x] = LAMP_AMBER
                elif d < 1.52:
                    canvas[y, x] = GLOW_HI
                elif d < 1.92:
                    canvas[y, x] = GLOW_MID
                elif d < 2.28:
                    canvas[y, x] = GLOW_DARK
                else:
                    canvas[y, x] = GLOW_DEEP
            else:
                if d < 0.65:
                    canvas[y, x] = GLOW_HI
                elif d < 1.25:
                    canvas[y, x] = GLOW_MID
                elif d < 1.95:
                    canvas[y, x] = GLOW_DARK
                else:
                    canvas[y, x] = GLOW_ABYSS


def render_whale_frame(frame_idx):
    """
    Frames:
      0: opening
      1: open
      2: moon's reflection brighter with a soft wet glint
      3: eye softening, lower lid rising a little like a smile
      4: closed
    """
    WHALE_ABYSS   = (24, 28, 66)
    WHALE_DEEP    = (32, 38, 86)
    WHALE_DARK    = (44, 54, 114)
    WHALE_MID     = (60, 76, 146)
    WHALE_LIGHT   = (88, 108, 180)
    WHALE_HI      = (132, 156, 214)
    WHALE_RIM     = (204, 222, 248)
    WHALE_SPEC    = (244, 248, 255)
    WHALE_RAMP    = [WHALE_ABYSS, WHALE_DEEP, WHALE_DARK, WHALE_MID, WHALE_LIGHT, WHALE_HI]

    PLEAT_GROOVE  = (26, 32, 74)
    THROAT_DARK   = (72, 92, 146)
    THROAT_MID    = (104, 128, 182)
    THROAT_LIGHT  = (146, 172, 218)
    THROAT_HI     = (196, 216, 244)

    BARN_CORE     = (48, 48, 82)
    BARN_SHADE    = (104, 112, 152)
    BARN_MID      = (166, 178, 212)
    BARN_HI       = (230, 238, 252)

    EYE_SOCKET    = (24, 28, 64)
    EYE_PUPIL     = (20, 16, 36)
    EYE_PUPIL_HI  = (34, 34, 68)
    EYE_IRIS_DARK = (42, 78, 112)
    EYE_IRIS_MID  = (84, 154, 176)
    EYE_IRIS_HI   = (138, 210, 224)
    EYE_IRIS_GOLD = (234, 198, 118)
    EYE_GLINT     = (255, 252, 236)

    LAMP_GOLD     = (250, 216, 122)
    LAMP_CORE     = (255, 250, 216)
    SPOUT_LIGHT   = (216, 230, 252)
    DRIP_MID      = (124, 152, 210)
    DRIP_HI       = (210, 228, 252)

    SKY_TOP       = (30, 42, 92)
    SKY_LOW       = (44, 60, 118)

    params = [
        # (open_top, open_bot, moon_boost, wet_glint, smile)
        (0.45, 0.58, 0.0, 0.0, 0.0),   # 0: opening
        (1.00, 1.00, 0.0, 0.0, 0.0),   # 1: open
        (1.00, 1.00, 1.0, 1.0, 0.0),   # 2: moon reflection brighter + soft wet glint
        (0.88, 0.70, 0.5, 0.7, 1.0),   # 3: eye softening, lower lid rising like a smile
        (0.00, 0.00, 0.0, 0.0, 0.35),  # 4: closed
    ]
    open_top, open_bot, moon_boost, wet_glint, smile = params[frame_idx]

    canvas = np.zeros((H, W, 3), dtype=np.uint8)

    # 1. CLEAR FULL-MOON NIGHT SKY IN UPPER-LEFT CORNER
    canvas[YY < 28] = SKY_TOP
    canvas[YY >= 28] = SKY_LOW
    for sx, sy, sc in [(14, 10, WHALE_SPEC), (36, 7, SPOUT_LIGHT), (58, 16, WHALE_RIM),
                       (22, 24, SPOUT_LIGHT), (84, 6, WHALE_SPEC)]:
        put(canvas, sx, sy, sc)

    # 2. SWEEPING GENTLE WHALE HEAD MASS
    head_top = catmull_rom([
        (-6, 54), (26, 36), (68, 21), (118, 10), (176, 3), (242, -2), (326, -4),
    ], steps=14)
    head_mask = poly_mask(head_top + [(326, 184), (-6, 184)])
    air_mask = ~head_mask

    top_arr = np.array(head_top, dtype=np.float32)
    top_order = np.argsort(top_arr[:, 0])
    head_top_y = np.interp(np.arange(W, dtype=np.float32), top_arr[top_order, 0], top_arr[top_order, 1])
    d_top = YY - head_top_y[None, :]

    ecx, ecy = 166.0, 94.0

    # 3. SMOOTH VELVETY INDIGO WHALE SKIN
    dx = (XX - ecx) / 150.0
    dy = (YY - (ecy + 10.0)) / 92.0
    r_orb = np.hypot((XX - ecx) / 72.0, (YY - ecy) / 50.0)

    val = (
        0.52
        - 0.24 * dx
        - 0.36 * dy
        + np.exp(-((d_top - 10.0) / 18.0) ** 2) * 0.22
        - np.maximum(0.0, 1.32 - r_orb) * 0.32
    )
    mottle = np.sin(XX * 0.065 + YY * 0.045) * np.cos(XX * 0.035 - YY * 0.075)
    val[mottle > 0.68] += 0.07
    val[mottle < -0.70] -= 0.07

    band = np.clip(np.floor(val * len(WHALE_RAMP)).astype(np.int32), 0, len(WHALE_RAMP) - 1)
    for bi, col in enumerate(WHALE_RAMP):
        canvas[head_mask & (band == bi)] = col

    # Smoothly tapered moon-silver dorsal rim (zero abrupt vertical notch!)
    rim_w = 4.6 * np.clip(1.0 - np.maximum(0.0, XX - 150.0) / 115.0, 0.0, 1.0)
    rim_m = head_mask & (d_top >= 0.0) & (d_top < rim_w)
    canvas[rim_m & (d_top < rim_w * 0.42)] = WHALE_SPEC
    canvas[rim_m & (d_top >= rim_w * 0.42)] = WHALE_RIM

    # Subtle ventral rorqual throat-pleat curve peeking at far bottom-left
    throat_top = catmull_rom([(-4, 148), (34, 155), (78, 166), (118, 184)], steps=10)
    throat_mask = poly_mask([(-4, 184)] + throat_top + [(118, 184)]) & head_mask
    ty_l, tx_l = np.nonzero(throat_mask)
    for y, x in zip(ty_l, tx_l):
        pleat = (y - (148.0 + x * 0.24)) % 8.0
        if pleat < 1.4:
            c = PLEAT_GROOVE
        elif pleat < 3.0:
            c = THROAT_HI if x < 58 else THROAT_LIGHT
        elif pleat < 5.8:
            c = THROAT_LIGHT if x < 72 else THROAT_MID
        else:
            c = THROAT_DARK
        canvas[y, x] = c
    draw_curve(canvas, throat_top, WHALE_ABYSS, thickness=2, clip_mask=head_mask)

    # 4. GENTLE, KIND ORBITAL FOLDS (soft rounded arches, warm smile lift in Frame 3!)
    sm_lift = smile * 7.5
    draw_ribbon_fold(
        canvas,
        [(84, 62), (124, 44), (168, 39), (212, 46), (246, 65)],
        toward_pt=(166, 120),
        w_top=3.6, w_mid=2.6, w_bot=3.0,
        col_top=WHALE_HI, col_mid=WHALE_ABYSS, col_bot=WHALE_DEEP,
        clip_mask=head_mask,
    )
    # Soft cheek cushion beneath eye — swells gently UP in Frame 3 smile!
    draw_ribbon_fold(
        canvas,
        [(94, 134 - sm_lift * 0.4), (138, 146 - sm_lift), (186, 145 - sm_lift), (232, 130 - sm_lift * 0.6)],
        toward_pt=(166, 65),
        w_top=2.8, w_mid=2.4, w_bot=3.4 + smile * 1.2,
        col_top=WHALE_DARK, col_mid=WHALE_ABYSS, col_bot=WHALE_HI if smile > 0.5 else WHALE_LIGHT,
        clip_mask=head_mask,
    )
    # Kind laugh-lines curving gently upward at outer right eye corner
    draw_ribbon_fold(
        canvas,
        [(228, 92 - sm_lift * 0.35), (254, 87 - sm_lift * 0.75), (278, 84 - sm_lift)],
        toward_pt=(260, 150),
        w_top=1.8, w_mid=1.8, w_bot=1.8,
        col_top=WHALE_LIGHT, col_mid=WHALE_ABYSS, col_bot=WHALE_DEEP,
        clip_mask=head_mask,
    )
    draw_ribbon_fold(
        canvas,
        [(224, 105 - sm_lift * 0.45), (250, 106 - sm_lift * 0.85), (276, 109 - sm_lift)],
        toward_pt=(260, 165),
        w_top=1.8, w_mid=1.8, w_bot=1.8,
        col_top=WHALE_LIGHT, col_mid=WHALE_ABYSS, col_bot=WHALE_DEEP,
        clip_mask=head_mask,
    )
    if smile > 0.5:
        draw_ribbon_fold(
            canvas,
            [(220, 115 - sm_lift * 0.5), (242, 119 - sm_lift * 0.8), (264, 125 - sm_lift * 0.7)],
            toward_pt=(248, 172),
            w_top=1.6, w_mid=1.7, w_bot=1.5,
            col_top=WHALE_HI, col_mid=WHALE_ABYSS, col_bot=WHALE_DEEP,
            clip_mask=head_mask,
        )

    # 5. LUMINOUS LANTERN PHOTOPHORES & CRAGGY CHALKY SEA BARNACLES
    photophores = [
        (64,  54, 4.6, 3.3, -0.32, True),
        (114, 27, 4.8, 3.1, -0.18, True),
        (246, 30, 5.2, 3.4,  0.14, True),
        (292, 62, 5.0, 3.6,  0.22, True),
        (64, 122, 4.4, 3.2, -0.14, True),
        (274, 148, 4.6, 3.3,  0.12, True),
        (88,  39, 1.8, 1.4, -0.22, False),
        (194, 18, 2.0, 1.4,  0.00, False),
        (272, 45, 1.9, 1.5,  0.18, False),
        (294, 104, 1.8, 1.5, 0.10, False),
        (42,  94, 1.7, 1.4, -0.18, False),
    ]
    for pcx, pcy, prx, pry, prot, is_w in photophores:
        draw_photophore(canvas, pcx, pcy, prx, pry, prot, head_mask, warm=is_w, boost=moon_boost)

    # Authentic sculpted chalky volcano-cone barnacle clusters!
    draw_barnacle_cluster(
        canvas,
        [(26, 78, 6.2, 5.0), (35, 84, 4.2, 3.4), (19, 86, 3.8, 3.2)],
        BARN_CORE, BARN_SHADE, BARN_MID, BARN_HI, WHALE_ABYSS,
        light_dir=(-0.55, -0.75), clip_mask=head_mask,
    )
    draw_barnacle_cluster(
        canvas,
        [(288, 124, 6.5, 5.2), (298, 132, 4.4, 3.5), (279, 133, 4.0, 3.2)],
        BARN_CORE, BARN_SHADE, BARN_MID, BARN_HI, WHALE_ABYSS,
        light_dir=(-0.55, -0.75), clip_mask=head_mask,
    )

    # 6. LARGE, CALM, KIND CETACEAN EYE + UNMISTAKABLE FULL MOON REFLECTION
    x_l, y_l = 108.0, 96.0
    x_r, y_r = 224.0, 92.0
    top_arch = [(132, 65), (166, 57), (200, 64)]
    bot_arch = [(132, 124), (166, 130), (200, 123)]
    seam_pts = [(136, 98), (166, 99 - smile * 3.5), (198, 95 - smile * 3.5)]

    y_top, y_bot, y_seam, eye_mask = build_lid_curves(
        x_l, y_l, x_r, y_r, top_arch, bot_arch, seam_pts, open_top, open_bot, smile=smile
    )
    _, _, _, full_socket = build_lid_curves(
        x_l, y_l, x_r, y_r, top_arch, bot_arch, seam_pts, 1.0, 1.0, smile=0.0
    )

    # Soft orbital rim shading hugging the open aperture (no leftover dark circle under smiling cheek!)
    if np.any(eye_mask):
        sock_d2 = ndimage.binary_dilation(eye_mask, iterations=2) & (~eye_mask) & head_mask
        canvas[sock_d2] = EYE_SOCKET

    # Smooth velvety indigo eyelid skin
    lid_skin = full_socket & (~eye_mask) & head_mask
    ly_l, lx_l = np.nonzero(lid_skin)
    for y, x in zip(ly_l, lx_l):
        is_upper = y <= y_top[x] + 0.5
        dx_l = (x - ecx) / 58.0
        dy_l = (y - ecy) / 36.0
        r_b = math.hypot(dx_l, dy_l)
        v_lid = 0.50 - 0.16 * dx_l - 0.34 * dy_l - 0.16 * (r_b * r_b)
        if not is_upper:
            v_lid += 0.16 + 0.18 * smile
        bi = int(max(0, min(len(WHALE_RAMP) - 1, math.floor(v_lid * len(WHALE_RAMP)))))
        canvas[y, x] = WHALE_RAMP[bi]

    # Soulful dark sea-teal cetacean eye + serene FULL MOON reflection on glossy cornea!
    if np.any(eye_mask):
        ey_l, ex_l = np.nonzero(eye_mask)
        iris_rx, iris_ry = 51.0, 35.5
        pupil_rx, pupil_ry = 32.0, 25.0  # generous velvety dark whale pupil so moon reflects clearly inside!

        for y, x in zip(ey_l, ex_l):
            dx_e = x - ecx
            dy_e = y - ecy
            d_top = y - y_top[x]
            d_bot = y_bot[x] - y

            r_iris = math.hypot(dx_e / iris_rx, dy_e / iris_ry)
            r_pupil = math.hypot(dx_e / pupil_rx, dy_e / pupil_ry)

            if r_pupil <= 1.0:
                c = EYE_PUPIL_HI if r_pupil > 0.86 else EYE_PUPIL
                # Soft curved moonlit night-sky sheen arching gently across upper dark cornea
                sky_d = math.hypot((dx_e + 6.0) / 26.0, (dy_e + 11.0) / 11.0)
                if sky_d < 0.78 and dy_e < -2.0 and r_pupil < 0.90:
                    c = EYE_PUPIL_HI
                canvas[y, x] = c
            elif r_iris <= 1.0:
                ang = math.atan2(dy_e, dx_e)
                wave = 0.16 * math.sin(ang * 12.0) + 0.10 * math.cos(ang * 7.0)
                # Smooth curved warm golden lantern-bounce crescent strictly hugging lower iris arc!
                in_gold_arc = (dy_e > 0.0) and (abs(ang - math.pi * 0.5) < 0.62) and (0.64 < r_iris < 0.88)
                if d_top < 5.5:
                    c = EYE_SOCKET if d_top < 2.5 else EYE_IRIS_DARK
                elif in_gold_arc:
                    c = EYE_IRIS_GOLD if (abs(ang - math.pi * 0.5) < 0.42 and 0.69 < r_iris < 0.84) else EYE_IRIS_MID
                elif r_iris < 0.76 + wave * 0.08:
                    c = EYE_IRIS_HI if (moon_boost > 0.5 and dy_e < 6.0 and dx_e < 8.0) else EYE_IRIS_MID
                elif r_iris < 0.93:
                    c = EYE_IRIS_DARK
                else:
                    c = EYE_SOCKET
                canvas[y, x] = c
            else:
                canvas[y, x] = EYE_SOCKET if (d_top < 6.0 or abs(dx_e) > 54.0) else WHALE_DEEP

            # Soft wet tear-meniscus glint shimmering along lower lid rim in Frames 2 & 3!
            if wet_glint > 0.3 and 0.5 <= d_bot <= 2.3 and -34.0 <= dx_e <= 30.0:
                if abs(dx_e + 3.0) < 22.0:
                    canvas[y, x] = EYE_GLINT if (abs(dx_e + 3.0) < 11.0 and d_bot <= 1.5) else SPOUT_LIGHT
                else:
                    canvas[y, x] = EYE_IRIS_HI

        # CLEAR, LUMINOUS FULL MOON REFLECTED CLEANLY INSIDE THE GLOSSY DARK CORNEA!
        mcx, mcy = ecx - 8.0, ecy - 6.0
        mr = 9.2 + 1.6 * moon_boost
        halo_r = mr + (5.8 if moon_boost > 0.5 else 2.2)
        my0, my1 = max(0, int(mcy - halo_r - 2)), min(H, int(mcy + halo_r + 3))
        mx0, mx1 = max(0, int(mcx - halo_r - 2)), min(W, int(mcx + halo_r + 3))
        for y in range(my0, my1):
            for x in range(mx0, mx1):
                if not eye_mask[y, x]:
                    continue
                dx_m = x - mcx
                dy_m = y - mcy
                dm = math.hypot(dx_m, dy_m)
                if dm <= mr:
                    # Crisp iconic lunar craters/maria so it reads unmistakably as the FULL MOON!
                    c1 = math.hypot(dx_m - 2.4, dy_m + 2.0) < 3.0
                    c2 = math.hypot(dx_m + 3.0, dy_m - 1.4) < 2.5
                    c3 = math.hypot(dx_m - 0.8, dy_m - 3.2) < 2.0
                    if moon_boost > 0.6:
                        if dm < mr * 0.52 and not c1:
                            canvas[y, x] = WHALE_SPEC
                        elif c1 or c2 or c3:
                            canvas[y, x] = SPOUT_LIGHT
                        else:
                            canvas[y, x] = EYE_GLINT
                    else:
                        if c1 or c2 or c3:
                            canvas[y, x] = WHALE_RIM
                        elif dm > mr * 0.82:
                            canvas[y, x] = LAMP_CORE
                        else:
                            canvas[y, x] = EYE_GLINT
                elif dm <= mr + 1.8:
                    canvas[y, x] = WHALE_RIM if moon_boost > 0.5 else EYE_IRIS_MID
                elif dm <= halo_r and moon_boost > 0.5:
                    canvas[y, x] = EYE_IRIS_HI if dm <= mr + 3.5 else EYE_IRIS_MID

        # Reflected tiny stars & warm distant jetty lantern spark in dark pupil
        for (sx, sy, sc) in [
            (ecx + 14, ecy - 10, SPOUT_LIGHT),
            (ecx + 20, ecy - 4,  WHALE_RIM),
            (ecx + 11, ecy + 8,  LAMP_GOLD),
            (ecx + 12, ecy + 8,  LAMP_CORE),
            (ecx + 11, ecy + 9,  LAMP_GOLD),
        ]:
            put(canvas, sx, sy, sc, eye_mask)

        # Crisp soft wet cross-glint star on moon rim in Frames 2 & 3!
        if wet_glint > 0.3:
            gx, gy = int(mcx - 4), int(mcy - 4)
            for dd in range(-4, 5):
                col_g = WHALE_SPEC if abs(dd) <= 1 else SPOUT_LIGHT
                put(canvas, gx + dd, gy, col_g, eye_mask)
                put(canvas, gx, gy + dd, col_g, eye_mask)

    # Crisp #2a1b22 INK eyelid rim & gentle smiling crease
    xs_lid = np.arange(int(x_l), int(x_r) + 1)
    top_pts = [(float(x), float(y_top[x])) for x in xs_lid]
    bot_pts = [(float(x), float(y_bot[x])) for x in xs_lid]
    if np.any(eye_mask):
        draw_curve(canvas, [(x, y + 2) for x, y in bot_pts[10:-10]], WHALE_HI if smile > 0.5 else WHALE_LIGHT)
        draw_curve(canvas, top_pts, INK, thickness=2)
        draw_curve(canvas, bot_pts, INK, thickness=2)
        crease_pts = [(x, y - 9 - 2 * open_top) for x, y in top_pts[12:-12:4]]
        draw_curve(canvas, crease_pts, WHALE_ABYSS)
    else:
        # Frame 4: Serene, peaceful closed whale eyelid curving softly upward at outer corner!
        seam_line = [(float(x), float(y_seam[x])) for x in xs_lid]
        draw_curve(canvas, [(x, y - 2) for x, y in seam_line[10:-10]], WHALE_LIGHT)
        draw_curve(canvas, [(x, y + 2) for x, y in seam_line[10:-10]], WHALE_LIGHT)
        draw_curve(canvas, seam_line, INK, thickness=2)
        crease_pts = [(x, y - 10) for x, y in seam_line[14:-14:4]]
        draw_curve(canvas, crease_pts, WHALE_ABYSS)

    # 7. CRISP 1PX #2a1b22 INK OUTLINE ONLY WHERE UPPER WHALE BROW MEETS NIGHT SKY
    add_air_outline(canvas, head_mask, air_mask=air_mask, ink=INK)

    # 8. GENTLE MOONLIT WET WATER RUNNELS
    draw_water_runnels(
        canvas,
        [(90, 42, 13), (144, 18, 12), (218, 22, 14), (264, 72, 15), (96, 138, 12)],
        DRIP_HI, DRIP_MID, avoid_mask=eye_mask,
    )

    return canvas


# =============================================================================
# 4. PENYU PULAU (ANCIENT ISLAND TURTLE — CLEAR MIDDAY, AWE & ANCIENT)
# =============================================================================
def precompute_turtle_scute_map():
    """
    Precompute irregular sculpted polygonal sea-turtle head scale plates (scutes)
    curving organically around the orbital socket — exact look of turtle-3-head.png!
    """
    rng = np.random.RandomState(42)
    seeds = []
    for gy in range(-10, H + 25, 22):
        row_off = 11 if ((gy // 22) % 2 == 0) else 0
        for gx in range(-10, W + 25, 24):
            sx = gx + row_off + rng.uniform(-5.5, 5.5)
            sy = gy + rng.uniform(-5.0, 5.0)
            if math.hypot((sx - 166.0) / 72.0, (sy - 92.0) / 48.0) > 0.92:
                seeds.append((sx, sy))
    for k in range(18):
        ang = 2.0 * math.pi * k / 18.0
        sx = 166.0 + math.cos(ang) * 76.0 + rng.uniform(-2.0, 2.0)
        sy = 92.0 + math.sin(ang) * 53.0 + rng.uniform(-2.0, 2.0)
        seeds.append((sx, sy))

    pts = np.array(seeds, dtype=np.float32)
    dx = XX[:, :, None] - pts[None, None, :, 0]
    dy = YY[:, :, None] - pts[None, None, :, 1]
    d2 = dx * dx + dy * dy
    idx1 = np.argmin(d2, axis=2)
    d1 = np.sqrt(np.take_along_axis(d2, idx1[:, :, None], axis=2)[:, :, 0])
    d2_masked = d2.copy()
    np.put_along_axis(d2_masked, idx1[:, :, None], 1e9, axis=2)
    d_second = np.sqrt(np.min(d2_masked, axis=2))

    edge_gap = d_second - d1
    seam = edge_gap < 2.2

    cx_cell = pts[idx1, 0]
    cy_cell = pts[idx1, 1]
    vx = XX - cx_cell
    vy = YY - cy_cell
    sun_dot = (vx * 0.62 - vy * 0.78) / (np.hypot(vx, vy) + 1e-4)
    bevel_hi = (~seam) & (edge_gap < 6.2) & (sun_dot > 0.25)
    bevel_sh = (~seam) & (edge_gap < 5.8) & (sun_dot < -0.25)

    cell_var = ((idx1 * 37) % 11 - 5).astype(np.float32) * 0.016
    return seam, bevel_hi, bevel_sh, cell_var


TURTLE_SCUTES = None


def render_turtle_frame(frame_idx):
    """
    Frames:
      0: half closed
      1: a little more open, looking
      2: same with a wet glint
      3: slow blink halfway
      4: closed
    """
    global TURTLE_SCUTES
    if TURTLE_SCUTES is None:
        TURTLE_SCUTES = precompute_turtle_scute_map()
    sc_seam, sc_hi, sc_sh, sc_var = TURTLE_SCUTES

    PUPIL       = (27, 16, 22)
    SKIN_DEEP   = (48, 76, 66)
    SKIN_DARK   = (70, 108, 84)
    SKIN_MID    = (102, 146, 100)
    SKIN_LIGHT  = (142, 184, 122)
    SKIN_HI     = (190, 220, 154)
    SKIN_RAMP   = [SKIN_DEEP, SKIN_DARK, SKIN_MID, SKIN_LIGHT, SKIN_HI]

    BEAK_DEEP   = (112, 94, 74)
    BEAK_DARK   = (154, 132, 100)
    BEAK_MID    = (198, 178, 136)
    BEAK_LIGHT  = (230, 216, 174)
    BEAK_HI     = (250, 242, 212)

    IRIS_DEEP   = (118, 66, 30)
    IRIS_MID    = (190, 128, 50)
    IRIS_HI     = (244, 198, 98)
    IRIS_WARM   = (254, 228, 146)
    EYE_CATCH   = (255, 250, 234)

    BARN_HI     = (244, 238, 220)
    BARN_MID    = (202, 194, 172)
    BARN_SHADE  = (146, 138, 120)
    BARN_CORE   = (92, 82, 74)

    FOAM_HI     = (248, 252, 255)
    FOAM_MID    = (196, 230, 248)
    SEA_GLINT   = (146, 202, 232)
    SEA_BOUNCE  = (116, 174, 158)  # subtle sunlit turquoise-sage sea bounce on lower chin
    DRIP_HI     = (238, 250, 255)
    DRIP_MID    = (168, 216, 240)
    SKY_TOP     = (152, 204, 242)
    SKY_LOW     = (188, 226, 250)

    params = [
        # (open_top, open_bot, gaze_dx, gaze_dy, wet_glint)
        (0.42, 0.70,  0.0,  0.0, 0.0),  # 0: half closed (wise hooded ancient gaze)
        (0.74, 0.86, -6.5,  1.8, 0.0),  # 1: a little more open, looking at Satria
        (0.74, 0.86, -6.5,  1.8, 1.0),  # 2: same with bright midday wet glint
        (0.22, 0.44, -5.0,  1.2, 0.2),  # 3: slow blink halfway
        (0.00, 0.00,  0.0,  0.0, 0.0),  # 4: closed
    ]
    open_top, open_bot, gaze_dx, gaze_dy, wet_glint = params[frame_idx]

    canvas = np.zeros((H, W, 3), dtype=np.uint8)

    # 1. BRIGHT CLEAR MIDDAY SKY IN UPPER-LEFT CORNER
    canvas[YY < 26] = SKY_TOP
    canvas[YY >= 26] = SKY_LOW

    # 2. ANCIENT DOMED TURTLE HEAD SILHOUETTE
    head_top = catmull_rom([
        (-6, 56), (22, 36), (56, 20), (96, 9), (146, 2), (206, -2), (326, -4),
    ], steps=14)
    head_mask = poly_mask(head_top + [(326, 184), (-6, 184)])
    air_mask = ~head_mask

    ecx, ecy = 166.0, 92.0

    # 3. SCULPTED WRINKLED SCALY SKIN — POLYGONAL TURTLE SCUTES + MIDDAY UPPER-RIGHT SUNLIGHT
    u = (XX - ecx) / 145.0
    v = (YY - ecy) / 92.0
    r_orb = np.hypot((XX - ecx) / 72.0, (YY - ecy) / 48.0)

    val = (
        0.54
        + 0.30 * u
        - 0.34 * v
        - np.maximum(0.0, 1.28 - r_orb) * 0.44
        + sc_var
    )

    plate_zone = head_mask & (r_orb > 1.02)
    val[plate_zone & sc_hi] += 0.22
    val[plate_zone & sc_sh] -= 0.16
    val[plate_zone & sc_seam] -= 0.42

    # Soft concentric leathery orbital wrinkles around eye socket
    wrinkle_zone = head_mask & (r_orb <= 1.08) & (r_orb > 0.72)
    wr = np.sin(r_orb * 32.0 + np.sin(np.arctan2(YY - ecy, XX - ecx) * 4.0) * 0.5)
    val[wrinkle_zone & (wr > 0.48)] += 0.15
    val[wrinkle_zone & (wr < -0.48)] -= 0.20

    band = np.clip(np.floor(val * len(SKIN_RAMP)).astype(np.int32), 0, len(SKIN_RAMP) - 1)
    for bi, col in enumerate(SKIN_RAMP):
        canvas[head_mask & (band == bi)] = col

    # Subtle, natural midday sea-light bounce kissing ONLY the lower bevels of bottom chin scales!
    chin_bounce = head_mask & (YY > 154) & (XX > 68) & sc_sh & (~sc_seam)
    canvas[chin_bounce] = SEA_BOUNCE

    # Weathered ancient ochre-ivory BEAK RIDGE curving at bottom-left edge
    beak_top = catmull_rom([(-4, 134), (24, 145), (50, 160), (74, 184)], steps=10)
    beak_mask = poly_mask([(-4, 184)] + beak_top + [(74, 184)]) & head_mask
    by_l, bx_l = np.nonzero(beak_mask)
    for y, x in zip(by_l, bx_l):
        d_edge = (134.0 + x * 0.62) - y
        stria = 0.10 * math.sin(x * 0.42 + y * 0.12)
        bv = 0.72 + d_edge * 0.015 + stria
        if bv > 0.76:
            c = BEAK_HI
        elif bv > 0.56:
            c = BEAK_LIGHT
        elif bv > 0.36:
            c = BEAK_MID
        elif bv > 0.18:
            c = BEAK_DARK
        else:
            c = BEAK_DEEP
        canvas[y, x] = c
    draw_curve(canvas, beak_top, SKIN_DEEP, thickness=2, clip_mask=head_mask)

    # 4. HEAVY SAGGING WRINKLED FOLDS & ANCIENT EYE BAGS
    draw_ribbon_fold(
        canvas,
        [(66, 56), (112, 42), (168, 38), (222, 46), (264, 62)],
        toward_pt=(166, 125),
        w_top=4.2, w_mid=3.2, w_bot=3.6,
        col_top=SKIN_HI, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
        clip_mask=head_mask,
    )
    # Heavy sagging lower eyelid pouch
    draw_ribbon_fold(
        canvas,
        [(84, 126), (124, 144), (170, 149), (218, 142), (254, 122)],
        toward_pt=(166, 65),
        w_top=3.8, w_mid=3.4, w_bot=4.0,
        col_top=SKIN_DARK, col_mid=SKIN_DEEP, col_bot=SKIN_HI,
        clip_mask=head_mask,
    )
    # Deep secondary sagging jowl wrinkle catching crisp bright midday sea-light rim!
    draw_ribbon_fold(
        canvas,
        [(72, 144), (122, 162), (178, 166), (234, 155), (270, 138)],
        toward_pt=(166, 70),
        w_top=3.0, w_mid=2.8, w_bot=3.0,
        col_top=SKIN_DARK, col_mid=SKIN_DEEP, col_bot=SEA_BOUNCE,
        clip_mask=head_mask,
    )
    draw_curve(
        canvas,
        catmull_rom([(108, 161), (156, 167), (204, 163), (242, 153)], steps=12),
        SEA_GLINT, clip_mask=head_mask,
    )
    # Deep ancient crow's-feet wrinkles fanning back from rear orbital corner
    for cf_pts in [
        [(234, 86), (264, 82), (294, 84)],
        [(232, 99), (262, 102), (294, 110)],
        [(226, 112), (254, 120), (282, 132)],
    ]:
        draw_ribbon_fold(
            canvas, cf_pts, toward_pt=(265, 175),
            w_top=2.2, w_mid=2.2, w_bot=2.2,
            col_top=SKIN_HI, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
            clip_mask=head_mask,
        )
    draw_ribbon_fold(
        canvas,
        [(98, 97), (66, 102), (34, 112)],
        toward_pt=(90, 175),
        w_top=2.2, w_mid=2.2, w_bot=2.2,
        col_top=SKIN_HI, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
        clip_mask=head_mask,
    )

    # Sculpted weathered midday barnacle cluster tucked on lower-right temple scales!
    draw_barnacle_cluster(
        canvas,
        [(285, 146, 6.2, 5.0), (296, 154, 4.4, 3.6), (275, 155, 3.8, 3.2)],
        BARN_CORE, BARN_SHADE, BARN_MID, BARN_HI, SKIN_DEEP,
        light_dir=(0.62, -0.78), clip_mask=head_mask,
    )

    # 5. HEAVY SAGGING ANCIENT LIDS + WISE AMBER EYE
    x_l, y_l = 104.0, 96.0
    x_r, y_r = 228.0, 94.0
    top_arch = [(130, 62), (166, 57), (202, 64)]
    bot_arch = [(130, 125), (166, 132), (202, 124)]
    seam_pts = [(134, 105), (166, 108), (198, 104)]

    y_top, y_bot, y_seam, eye_mask = build_lid_curves(
        x_l, y_l, x_r, y_r, top_arch, bot_arch, seam_pts, open_top, open_bot
    )
    _, _, _, full_socket = build_lid_curves(
        x_l, y_l, x_r, y_r, top_arch, bot_arch, seam_pts, 1.0, 1.0
    )

    sock_d2 = ndimage.binary_dilation(full_socket, iterations=2) & (~full_socket) & head_mask
    canvas[sock_d2] = SKIN_DEEP

    # Heavy sculptural leathery eyelid skin (broad weighted ancient folds — NO zebra stripes!)
    lid_skin = full_socket & (~eye_mask) & head_mask
    ly_l, lx_l = np.nonzero(lid_skin)
    for y, x in zip(ly_l, lx_l):
        is_upper = y <= y_top[x] + 0.5
        dx_l = (x - ecx) / 62.0
        dy_l = (y - ecy) / 38.0
        r_b = math.hypot(dx_l, dy_l)
        dist_edge = (y_top[x] - y) if is_upper else (y - y_bot[x])
        # Broad weighted dome curvature of heavy drooping upper lid over the eyeball
        v_lid = 0.56 + 0.24 * dx_l - 0.30 * dy_l - 0.18 * (r_b * r_b)
        if is_upper:
            # Thick sunlit lip shelf right along the drooping lid edge + ONE deep ancient fold recess!
            if 1.5 <= dist_edge <= 6.0:
                v_lid += 0.24
            elif 11.0 <= dist_edge <= 15.0:
                v_lid -= 0.26
            elif 16.0 <= dist_edge <= 22.0:
                v_lid += 0.16
        else:
            # Heavy sagging lower lid rim
            if 1.5 <= dist_edge <= 5.0:
                v_lid += 0.22
            elif 8.5 <= dist_edge <= 12.0:
                v_lid -= 0.22
        bi = int(max(0, min(len(SKIN_RAMP) - 1, math.floor(v_lid * len(SKIN_RAMP)))))
        canvas[y, x] = SKIN_RAMP[bi]

    # Paint the wise, ancient, sunlit amber-gold eye (crisp radial/concentric bands — zero polka dots!)
    if np.any(eye_mask):
        ey_l, ex_l = np.nonzero(eye_mask)
        icx, icy = ecx + gaze_dx, ecy + 2.0 + gaze_dy
        iris_rx, iris_ry = 46.0, 35.0
        pupil_rx, pupil_ry = 19.5, 17.5

        for y, x in zip(ey_l, ex_l):
            dx_e = x - icx
            dy_e = y - icy
            d_top = y - y_top[x]
            d_bot = y_bot[x] - y

            r_iris = math.hypot(dx_e / iris_rx, dy_e / iris_ry)
            r_pupil = math.hypot(dx_e / pupil_rx, dy_e / pupil_ry)

            if r_pupil <= 1.0:
                c = PUPIL
                # Subtle bright midday sea-sky reflection arc inside calm dark pupil
                sky_d = math.hypot((dx_e - 4.5) / 14.0, (dy_e + 6.5) / 7.0)
                if sky_d < 0.76 and dy_e < -1.5 and r_pupil < 0.88:
                    c = SKIN_DEEP if sky_d > 0.44 else (74, 118, 138)
                canvas[y, x] = c
            elif r_iris <= 1.0:
                ang = math.atan2(dy_e, dx_e)
                # Fine sculptural radial amber iris fibers (clean, luminous, ancient!)
                ray = 0.14 * math.sin(ang * 20.0) + 0.08 * math.cos(ang * 11.0 + 0.4)
                # Normalized radial position from pupil rim (0) to outer limbus (1)
                t_ir = (r_iris - (pupil_rx / iris_rx)) / max(0.15, 1.0 - (pupil_rx / iris_rx))
                v_ir = 0.92 - 0.68 * max(0.0, t_ir) + ray + 0.14 * (dx_e / iris_rx) - 0.10 * (dy_e / iris_ry)
                # Deep overhanging heavy-lid shadow across top of iris
                if d_top < 8.0:
                    v_ir -= 0.56 * (8.0 - d_top) / 8.0
                if r_iris > 0.93:
                    c = SKIN_DEEP
                elif v_ir > 0.78:
                    c = IRIS_WARM
                elif v_ir > 0.56:
                    c = IRIS_HI
                elif v_ir > 0.30:
                    c = IRIS_MID
                else:
                    c = IRIS_DEEP
                canvas[y, x] = c
            else:
                # Tight shadowed ancient olive-ochre eye corners
                if d_top < 7.0 or abs(x - ecx) > 52.0:
                    c = SKIN_DEEP
                else:
                    c = BEAK_DARK if y > ecy + 4 else BEAK_DEEP
                canvas[y, x] = c

            # Bright midday wet tear-meniscus line along sagging lower lid rim!
            if 0.5 <= d_bot <= (2.6 if wet_glint > 0.5 else 1.5) and 126 <= x <= 206:
                if wet_glint > 0.5:
                    canvas[y, x] = FOAM_HI if (140 <= x <= 192 and d_bot <= 1.6) else FOAM_MID
                else:
                    canvas[y, x] = SEA_GLINT if (144 <= x <= 186) else SKIN_HI

        # Bright clear midday sky/sea reflection crescent on upper-right cornea!
        for dy_c in range(-6, 7):
            for dx_c in range(-10, 11):
                d_c = math.hypot(dx_c / 9.2, dy_c / 4.8)
                xi, yi = int(icx + 15 + dx_c), int(icy - 9 + dy_c)
                if 0 <= xi < W and 0 <= yi < H and eye_mask[yi, xi]:
                    if d_c < 0.62:
                        canvas[yi, xi] = EYE_CATCH
                    elif d_c < 0.96:
                        canvas[yi, xi] = FOAM_MID

        # Bright midday sea-light secondary catchlight on lower-left iris
        for (gx, gy, gc) in [
            (icx - 14, icy + 8, FOAM_HI),
            (icx - 13, icy + 8, FOAM_MID),
            (icx - 14, icy + 9, FOAM_MID),
        ]:
            put(canvas, gx, gy, gc, eye_mask)

        # FRAME 2 WET GLINT: Vivid shimmering midday sun-sparkle + glistening lower tear-glint!
        if wet_glint > 0.5:
            gx, gy = int(icx + 13), int(icy - 10)
            for dd in range(-5, 6):
                col_s = FOAM_HI if abs(dd) <= 2 else EYE_CATCH
                put(canvas, gx + dd, gy, col_s, eye_mask)
                put(canvas, gx, gy + dd, col_s, eye_mask)
            for (ddx, ddy) in [(-2, -2), (2, -2), (-2, 2), (2, 2)]:
                put(canvas, gx + ddx, gy + ddy, FOAM_MID, eye_mask)
            tx, ty = int(icx - 10), int(y_bot[int(icx - 10)] - 2)
            for dd in range(-2, 3):
                put(canvas, tx + dd, ty, FOAM_HI, eye_mask)
                put(canvas, tx, ty + dd, FOAM_HI, eye_mask)

    # Crisp #2a1b22 INK eyelid rim & weighted ancient fold creases
    xs_lid = np.arange(int(x_l), int(x_r) + 1)
    top_pts = [(float(x), float(y_top[x])) for x in xs_lid]
    bot_pts = [(float(x), float(y_bot[x])) for x in xs_lid]
    if np.any(eye_mask):
        crease_up = [(x, y - 10 - 2 * open_top) for x, y in top_pts[8:-8:3]]
        draw_curve(canvas, [(x, y - 1) for x, y in crease_up], SKIN_HI)
        draw_curve(canvas, crease_up, SKIN_DEEP, thickness=2)
        draw_curve(canvas, [(x, y + 2) for x, y in bot_pts[10:-10]], SKIN_HI)
        draw_curve(canvas, top_pts, INK, thickness=2)
        draw_curve(canvas, bot_pts, INK, thickness=2)
    else:
        # Frame 4: Heavy sagging ancient lids closed solidly along deep wrinkled seam!
        seam_line = [(float(x), float(y_seam[x])) for x in xs_lid]
        draw_curve(canvas, [(x, y - 3) for x, y in seam_line[8:-8]], SKIN_HI)
        draw_curve(canvas, [(x, y - 2) for x, y in seam_line[8:-8]], SKIN_LIGHT)
        draw_curve(canvas, [(x, y + 2) for x, y in seam_line[8:-8]], SKIN_HI)
        draw_curve(canvas, seam_line, INK, thickness=2)
        # Sculpted heavy fold crease resting over closed eye
        c_l = [(x, y - 13) for x, y in seam_line[10:-10:4]]
        draw_curve(canvas, [(x, y - 1) for x, y in c_l], SKIN_HI)
        draw_curve(canvas, c_l, SKIN_DEEP, thickness=2)

    # 6. CRISP 1PX #2a1b22 INK OUTLINE ONLY WHERE DOMED HEAD MEETS MIDDAY SKY AIR
    add_air_outline(canvas, head_mask, air_mask=air_mask, ink=INK)

    # 7. BRIGHT MIDDAY SEA-WATER DRIPS & SUNLIT DROPLET
    runnels = [(62, 44, 14), (118, 22, 13), (234, 34, 15), (274, 62, 16)]
    if wet_glint > 0.5:
        runnels.append((142, 136, 14))
    draw_water_runnels(canvas, runnels, DRIP_HI, DRIP_MID, avoid_mask=eye_mask)

    return canvas


# =============================================================================
# STRIP ASSEMBLY
# =============================================================================
FRAMES = {
    "naga_kabut": render_serpent_frame,
    "si_mata_malam": render_squid_frame,
    "lentera_laut": render_whale_frame,
    "penyu_pulau": render_turtle_frame,
}


def strip(myth):
    """The myth's gaze as an H x (W * N_FRAMES) x 3 strip, or None when he has none yet."""
    render = FRAMES.get(myth)
    if render is None:
        return None
    return np.concatenate([render(i) for i in range(N_FRAMES)], axis=1).astype(np.uint8)
