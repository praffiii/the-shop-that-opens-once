"""
Penyu Pulau risen, by Gemini Neon (approved for the project-3 mock): the old turtle whose shell is the far island, palms
on its back, risen beside the jetty's end on a clear midday; its neck out of the shell's front, a flipper breaking the
water, its old eye on Satria and Father's brass hook in the corner of its beak. Native 320x180, crisp colour bands, 1px
#2a1b22 ink outline, painted over a capture of the clear midday (bg/clear-midday-clean.png). paint() returns the painted
frame and where the hook sits; bake.py keeps only what it painted. The game draws the line to the hook itself, so none
is painted here.
"""
import math
import os
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
BG_PATH = os.path.join(HERE, "bg", "clear-midday-clean.png")

W, H = 320, 180

# --- Palette: Midday sunlit pastel-sculptural, harmonious with clear-midday-clean.png ---
INK         = (42, 27, 34, 255)      # #2a1b22
PUPIL       = (27, 16, 22, 255)      # #1b1016

# Ancient mossy sea-turtle skin (sunlit sage-olive -> cool sea-teal shadow)
SKIN_DEEP   = (48, 76, 66, 255)      # #304c42
SKIN_DARK   = (70, 108, 84, 255)     # #466c54
SKIN_MID    = (102, 146, 100, 255)   # #669264
SKIN_LIGHT  = (142, 184, 122, 255)   # #8eb87a
SKIN_HI     = (190, 220, 154, 255)   # #bedc9a

# Ventral throat / under-neck / flipper scale trim (pale warm sage-cream)
THROAT_DEEP  = (102, 122, 96, 255)   # #667a60
THROAT_MID   = (154, 170, 130, 255)  # #9aaa82
THROAT_LIGHT = (198, 208, 162, 255)  # #c6d0a2
THROAT_HI    = (232, 234, 196, 255)  # #e8eac4

# Hooked beak & lower jaw (weathered ivory-horn ochre)
BEAK_DEEP   = (112, 94, 74, 255)     # #705e4a
BEAK_DARK   = (154, 132, 100, 255)   # #9a8464
BEAK_MID    = (198, 178, 136, 255)   # #c6b288
BEAK_LIGHT  = (230, 216, 174, 255)   # #e6d8ae
BEAK_HI     = (250, 242, 212, 255)   # #faf2d4

# Eye: warm ancient amber iris
IRIS_DEEP   = (118, 66, 30, 255)     # #76421e
IRIS_MID    = (190, 128, 50, 255)    # #be8032
IRIS_HI     = (244, 198, 98, 255)    # #f4c662
EYE_CATCH   = (255, 250, 234, 255)   # #fffaea

# Domed carapace / tortoiseshell scutes (warm sunlit amber-chestnut, never muddy)
SHELL_SEAM    = (68, 48, 44, 255)    # #44302c
SHELL_DEEP    = (98, 70, 56, 255)    # #624638
SHELL_DARK    = (134, 98, 68, 255)   # #866244
SHELL_MID     = (170, 128, 84, 255)  # #aa8054
SHELL_LIGHT   = (206, 166, 110, 255) # #cea66e
SHELL_HI      = (236, 206, 148, 255) # #ecce94
SHELL_MOSS    = (88, 136, 80, 255)   # #588850
SHELL_MOSS_HI = (132, 180, 104, 255) # #84b468

# Pale golden-cream plastron (under-shell)
PLAST_SHADE = (160, 146, 112, 255)   # #a09270
PLAST_MID   = (208, 192, 144, 255)   # #d0c090
PLAST_HI    = (242, 230, 184, 255)   # #f2e6b8

# Island on the crown: warm sand + bright midday tropical grass + palms
SAND_SHADE  = (192, 160, 112, 255)   # #c0a070
SAND_MID    = (226, 198, 144, 255)   # #e2c690
SAND_HI     = (248, 232, 184, 255)   # #f8e8b8

GRASS_DEEP  = (54, 108, 64, 255)     # #366c40
GRASS_DARK  = (80, 146, 80, 255)     # #509250
GRASS_MID   = (116, 186, 92, 255)    # #74ba5c
GRASS_HI    = (166, 220, 118, 255)   # #a6dc76

TRUNK_DARK  = (112, 80, 56, 255)     # #705038
TRUNK_MID   = (152, 114, 80, 255)    # #987250
TRUNK_HI    = (194, 156, 112, 255)   # #c29c70

# Barnacles
BARN_HI     = (244, 238, 220, 255)   # #f4eedc
BARN_MID    = (202, 194, 172, 255)   # #cac2ac
BARN_SHADE  = (146, 138, 120, 255)   # #928a78
BARN_CORE   = (92, 82, 74, 255)      # #5c524a

# Submerged body & flipper through clear midday sea
SUB_DEEP    = (32, 78, 124, 255)     # #204e7c
SUB_BODY    = (44, 102, 152, 255)    # #2c6698
SUB_FLIP    = (54, 126, 168, 255)    # #367ea8
SUB_FLIP_HI = (82, 160, 194, 255)    # #52a0c2
SUB_PLAST   = (70, 138, 174, 255)    # #468aae

# Water foam, ripples & dripping trails
FOAM_HI     = (248, 252, 255, 255)   # #f8fcff
FOAM_MID    = (196, 230, 248, 255)   # #c4e6f8
FOAM_SHADE  = (120, 180, 220, 255)   # #78b4dc
DRIP_HI     = (238, 250, 255, 255)   # #eefaff
DRIP_MID    = (168, 216, 240, 255)   # #a8d8f0
SEA_GLINT   = (146, 202, 232, 255)   # #92cae8

# Father's brass hook & fishing line
BRASS_HI    = (255, 242, 182, 255)   # #fff2b6
BRASS_MID   = (247, 207, 106, 255)   # #f7cf6a
BRASS_DARK  = (168, 114, 46, 255)    # #a8722e
LINE_COL    = (248, 240, 214, 255)   # #f8f0d6


# --- Geometry helpers ---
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
            t2, t3 = t * t, t * t * t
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
    ImageDraw.Draw(im).polygon([(round(x), round(y)) for x, y in pts], fill=1)
    return np.array(im, dtype=bool)


def ell_mask(cx, cy, rx, ry, rot=0.0):
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    c, s = math.cos(rot), math.sin(rot)
    u = (xx - cx) * c + (yy - cy) * s
    v = -(xx - cx) * s + (yy - cy) * c
    return (u / rx) ** 2 + (v / ry) ** 2 <= 1.0


def put_px(arr, x, y, col):
    xi, yi = int(round(x)), int(round(y))
    if 0 <= xi < W and 0 <= yi < H:
        arr[yi, xi] = col


def draw_bresenham(arr, x0, y0, x1, y1, col, mask=None):
    x0, y0, x1, y1 = int(round(x0)), int(round(y0)), int(round(x1)), int(round(y1))
    dx = abs(x1 - x0)
    dy = -abs(y1 - y0)
    sx = 1 if x0 < x1 else -1
    sy = 1 if y0 < y1 else -1
    err = dx + dy
    while True:
        if 0 <= x0 < W and 0 <= y0 < H:
            if mask is None or mask[y0, x0]:
                arr[y0, x0] = col
        if x0 == x1 and y0 == y1:
            break
        e2 = 2 * err
        if e2 >= dy:
            err += dy
            x0 += sx
        if e2 <= dx:
            err += dx
            y0 += sy


def draw_polyline(arr, pts, col, mask=None):
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        draw_bresenham(arr, x0, y0, x1, y1, col, mask=mask)


def fill_mask(arr, mask, col):
    arr[mask] = col


def outer_edge(mask):
    return ndimage.binary_dilation(mask) & ~mask


def draw_barnacle(arr, cx, cy, size=1, clip_mask=None):
    """Draw a tiny crisp pixel volcano barnacle with sunlit upper-right side and dark crater."""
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
            if clip_mask is None or clip_mask[y, x]:
                arr[y, x] = col


def draw_palm(arr, bx, by, height, lean=3, fronds=None, coconuts=True):
    """Draw a crisp miniature swaying tropical coconut palm perched on the shell's island."""
    tx = bx + lean
    ty = by - height
    mid_x = bx + lean * 0.35
    mid_y = by - height * 0.52
    trunk_pts = catmull_rom([(bx, by), (mid_x, mid_y), (tx, ty)], steps=12)

    # Trunk roots cleanly into grass (drawn AFTER body ink outline so never sliced!)
    for i, (px, py) in enumerate(trunk_pts):
        t = i / max(1, len(trunk_pts) - 1)
        x0, y0 = int(round(px)), int(round(py))
        put_px(arr, x0, y0, TRUNK_MID if (i % 3 != 0) else TRUNK_DARK)
        if t < 0.65:
            put_px(arr, x0 - 1, y0, TRUNK_DARK)
        put_px(arr, x0 + 1, y0, TRUNK_HI if t > 0.2 else TRUNK_MID)

    # Small dark-green root tuft hugging the trunk base on the grass
    put_px(arr, bx - 1, by, GRASS_DEEP)
    put_px(arr, bx + 2, by, GRASS_DARK)

    if coconuts:
        put_px(arr, tx - 1, ty + 1, TRUNK_DARK)
        put_px(arr, tx + 1, ty + 1, TRUNK_MID)
        put_px(arr, tx, ty + 2, TRUNK_DARK)

    if fronds is None:
        fronds = [
            (-5, -3, -9, 1, False),
            (-3, -4, -6, -3, True),
            (0, -5, 2, -6, True),
            (4, -4, 8, -2, True),
            (5, -1, 9, 3, True),
            (-4, 0, -7, 4, False),
        ]
    for mx, my, ex, ey, lit in fronds:
        fpts = catmull_rom([(tx, ty), (tx + mx, ty + my), (tx + ex, ty + ey)], steps=8)
        for j, (fx, fy) in enumerate(fpts):
            tf = j / max(1, len(fpts) - 1)
            x, y = int(round(fx)), int(round(fy))
            if lit:
                col_top = GRASS_HI if tf < 0.85 else GRASS_MID
                col_bot = GRASS_MID if tf < 0.7 else GRASS_DARK
            else:
                col_top = GRASS_MID if tf < 0.8 else GRASS_DARK
                col_bot = GRASS_DARK if tf < 0.7 else GRASS_DEEP
            put_px(arr, x, y, col_top)
            if 0.16 < tf < 0.84:
                put_px(arr, x, y + 1, col_bot)
            if 0.35 < tf < 0.78 and j % 3 == 0:
                put_px(arr, x, y + 2, GRASS_DEEP if not lit else GRASS_DARK)
    put_px(arr, tx, ty, GRASS_HI)
    put_px(arr, tx + 1, ty, GRASS_HI)


def paint(head=0.0, blink=0.0, paddle=0.0, palms=None, chop=0.0):
    """Paint the risen turtle. The defaults are the baked still; the rest pose it for animation:
    head turns the head about the top of the neck in degrees (positive dips the beak), the neck bending with it;
    blink closes the eye (0..1); paddle turns the near flipper's tip in degrees, curling from a still shoulder (positive lifts it);
    palms is a time in seconds that sways each palm on its own beat; chop is the foam's phase."""
    bg_img = Image.open(BG_PATH).convert("RGB")
    bg = np.array(bg_img, dtype=np.uint8)
    out = bg.copy()

    art = np.zeros((H, W, 4), dtype=np.uint8)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)

    PIV = (244.0, 96.0)
    hc, hs = math.cos(math.radians(head)), math.sin(math.radians(head))

    def Hp(p, w=1.0):
        """A head point in its posed place; w < 1 turns it only partly (the neck between head and shell)."""
        if head == 0.0 or w <= 0:
            return p
        c, s_ = (hc, hs) if w >= 1 else (math.cos(math.radians(head * w)), math.sin(math.radians(head * w)))
        dx, dy = p[0] - PIV[0], p[1] - PIV[1]
        return (PIV[0] + dx * c - dy * s_, PIV[1] + dx * s_ + dy * c)

    def Np(p):  # the neck bends: fully with the head at its top, not at all at the shell
        return Hp(p, min(1.0, max(0.0, (258.0 - p[0]) / 30.0)) ** 1.2)

    def rest(x, y):  # where a posed head pixel sat in the still, for its shading
        if head == 0.0:
            return x, y
        dx, dy = x - PIV[0], y - PIV[1]
        return PIV[0] + dx * hc + dy * hs, PIV[1] - dx * hs + dy * hc

    yy_r = rest(xx, yy)[1]
    def Fw(x):  # how much of the stroke a flipper point takes: none at the shoulder, all at the tip
        return min(1.0, max(0.0, (266.0 - x) / 56.0)) ** 1.3

    def Fp(p):  # the flipper curls through its stroke rather than swinging as a board
        if paddle == 0.0:
            return p
        a = math.radians(-paddle * Fw(p[0]))
        dx, dy = p[0] - 262.0, p[1] - 128.0
        return (262.0 + dx * math.cos(a) - dy * math.sin(a), 128.0 + dx * math.sin(a) + dy * math.cos(a))

    # Midday sun upper-right at (255, 15) -> light direction (+0.48, -0.78, +0.40)
    lx, ly, lz = 0.48, -0.78, 0.40
    ll = math.sqrt(lx * lx + ly * ly + lz * lz)
    lx /= ll; ly /= ll; lz /= ll

    # =========================================================================
    # WATERLINE CURVE (y ≈ 132..136, matching the jetty pilings at y=134!)
    # =========================================================================
    wl_xs = [0, 200, 224, 244, 260, 282, 304, 320]
    wl_ys = [135, 135, 136, 135, 136, 133, 132, 131]
    water_y = np.interp(np.arange(W, dtype=np.float32), wl_xs, wl_ys)
    below_water = yy >= water_y[None, :]
    above_water = ~below_water

    # =========================================================================
    # LAYER 0: SUBMERGED BODY, FAR FLIPPER, & WATER SHADOW (CLEAR MIDDAY SEA!)
    # =========================================================================
    def blend_sub(mask, col, alpha):
        c = np.array(col[:3], dtype=np.float32)
        out[mask] = np.clip(out[mask].astype(np.float32) * (1.0 - alpha) + c * alpha, 0, 255).astype(np.uint8)

    # Soft cast shadow of lifted head & thick neck on the sunlit midday sea
    head_sea_shadow = ell_mask(224, 132, 21, 6, 0.04) & (yy >= 123)
    # Massive submerged oval body & lower shell hull visible through clear water
    sub_torso = ell_mask(294, 139, 64, 24, -0.04) & below_water
    sub_plastron = ell_mask(268, 140, 32, 12, 0.08) & below_water
    # Far (right-side) front flipper dimly visible deeper underwater
    far_flip_poly = catmull_rom([
        (246, 137), (231, 145), (217, 154), (212, 158),
        (218, 160), (233, 155), (249, 148), (258, 142)
    ], steps=6)
    far_flip = poly_mask(far_flip_poly) & below_water
    # Giant rear hind-flipper/body trailing toward right edge underwater
    rear_flip_poly = catmull_rom([
        (320, 141), (305, 150), (296, 159), (304, 165), (320, 162)
    ], steps=6)
    rear_flip = poly_mask(rear_flip_poly) & below_water

    blend_sub(head_sea_shadow, SUB_BODY, 0.26)
    blend_sub(far_flip, SUB_DEEP, 0.44)
    blend_sub(rear_flip, SUB_DEEP, 0.50)
    blend_sub(sub_torso, SUB_BODY, 0.56)
    blend_sub(sub_torso & (yy < water_y[None, :] + 10), SUB_DEEP, 0.46)
    blend_sub(sub_plastron & (yy > water_y[None, :] + 3), SUB_PLAST, 0.34)

    # Organic, irregular midday surface ripple glints over the submerged body (NO regular grid!)
    glint_dashes = [
        (228, 143, 5), (246, 145, 4), (264, 142, 6), (284, 141, 7), (306, 142, 6),
        (220, 150, 6), (238, 152, 5), (258, 149, 5), (276, 148, 7), (298, 147, 6), (313, 149, 5),
        (230, 156, 4), (252, 155, 6), (272, 154, 5), (291, 156, 7), (308, 158, 5),
        (262, 160, 5), (282, 161, 6), (302, 163, 5),
    ]
    sub_any = sub_torso | far_flip | rear_flip
    for gx0, gy0, glen in glint_dashes:
        for dx in range(glen):
            gx = gx0 + dx
            if 0 <= gx < W and 0 <= gy0 < H and sub_any[gy0, gx]:
                out[gy0, gx] = SEA_GLINT[:3]

    # =========================================================================
    # LAYER 1: DEEP SHELL COLLAR CAVITY & PALE CREAM PLASTRON UNDER-SHELL
    # =========================================================================
    cavity_pts = catmull_rom([
        (246, 108), (258, 106), (272, 116), (276, 129),
        (264, 135), (246, 134), (241, 124), (246, 108)
    ], steps=8)
    cavity_mask = poly_mask(cavity_pts) & above_water
    fill_mask(art, cavity_mask, SHELL_SEAM)

    # Pale golden-cream curved plastron (under-shell) lip framing bottom of chest/neck!
    plast_pts = catmull_rom([
        (237, 128), (246, 126), (258, 128), (266, 133),
        (257, 136), (242, 136), (236, 132), (237, 128)
    ], steps=8)
    plast_mask = poly_mask(plast_pts) & (yy <= water_y[None, :] + 1)
    fill_mask(art, plast_mask, PLAST_MID)
    fill_mask(art, plast_mask & (yy <= 129), PLAST_HI)
    fill_mask(art, plast_mask & (yy >= 133), PLAST_SHADE)
    draw_bresenham(art, 248, 127, 250, 135, PLAST_SHADE, mask=plast_mask)

    # =========================================================================
    # LAYER 2: THICK, POWERFUL, WRINKLED GREEN NECK (SEAMLESS HEAD-TO-SHELL UNION!)
    # =========================================================================
    # NOTE: neck_top goes RIGHT->LEFT (shell to skull), neck_bot goes LEFT->RIGHT (jaw to chest)
    # so `neck_top + neck_bot` forms one clean, non-self-intersecting thick curved neck!
    neck_top = catmull_rom([Np(p) for p in [
        (262, 112), (253, 104), (248, 95), (245, 86), (241, 79)
    ]], steps=12)
    neck_bot = catmull_rom([Np(p) for p in [
        (218, 99), (221, 109), (228, 120), (237, 128), (250, 131), (264, 128)
    ]], steps=12)
    neck_poly = neck_top + neck_bot
    neck_mask = poly_mask(neck_poly) & above_water

    # Neck centerline spine for cylindrical directional upper-right lighting
    neck_spine = catmull_rom([Np(p) for p in [(256, 120), (243, 112), (235, 102), (231, 90)]], steps=16)
    spine_arr = np.array(neck_spine, dtype=np.float32)
    ny_idx, nx_idx = np.nonzero(neck_mask)

    for y_i, x_i in zip(ny_idx, nx_idx):
        d2 = (spine_arr[:, 0] - x_i) ** 2 + (spine_arr[:, 1] - y_i) ** 2
        idx = int(np.argmin(d2))
        sx, sy = spine_arr[idx]
        p_prev = spine_arr[max(0, idx - 2)]
        p_next = spine_arr[min(len(spine_arr) - 1, idx + 2)]
        tx, ty = p_next[0] - p_prev[0], p_next[1] - p_prev[1]
        tlen = math.hypot(tx, ty) or 1.0
        tx, ty = tx / tlen, ty / tlen
        nx_n, ny_n = -ty, tx
        if nx_n - ny_n < 0:
            nx_n, ny_n = -nx_n, -ny_n
        across = (x_i - sx) * nx_n + (y_i - sy) * ny_n

        # Countershaded pale cream-sage ventral throat vs mossy sunlit green dorsal neck
        if across < -4.5:
            if across < -11.0:
                col = THROAT_DEEP
            elif across < -7.8:
                col = THROAT_MID
            else:
                col = THROAT_LIGHT
        else:
            if across > 8.5:
                col = SKIN_HI
            elif across > 4.2:
                col = SKIN_LIGHT
            elif across > -0.8:
                col = SKIN_MID
            else:
                col = SKIN_DARK
        art[y_i, x_i] = col

    # Deep cast shadow from overhanging anterior carapace rim onto the neck root!
    cara_arch_x = np.interp(yy, [98, 108, 116, 124, 134], [254, 247, 248, 256, 266])
    neck_shell_shadow = neck_mask & (xx >= cara_arch_x - 5.5)
    for y_i, x_i in zip(*np.nonzero(neck_shell_shadow)):
        if xx[y_i, x_i] >= cara_arch_x[y_i, x_i] - 2.2:
            art[y_i, x_i] = SKIN_DEEP
        else:
            cur = tuple(art[y_i, x_i])
            if cur in (SKIN_HI, SKIN_LIGHT):
                art[y_i, x_i] = SKIN_MID
            elif cur == SKIN_MID:
                art[y_i, x_i] = SKIN_DARK
            elif cur == SKIN_DARK:
                art[y_i, x_i] = SKIN_DEEP
            elif cur in (THROAT_LIGHT, THROAT_MID):
                art[y_i, x_i] = THROAT_DEEP

    # Rich, thick ancient curved neck wrinkles & skin folds!
    wrinkle_curves = [
        [(220, 106), (230, 108), (241, 105), (249, 98)],
        [(224, 113), (235, 115), (245, 111), (252, 105)],
        [(230, 120), (240, 121), (248, 117)],
        [(236, 126), (244, 126), (251, 123)],
    ]
    for wpts in wrinkle_curves:
        wc = catmull_rom([Np(p) for p in wpts], steps=8)
        for x, y in wc:
            xi, yi = int(round(x)), int(round(y - 1))
            if 0 <= xi < W and 0 <= yi < H and neck_mask[yi, xi] and not neck_shell_shadow[yi, xi]:
                cur = tuple(art[yi, xi])
                if cur in (THROAT_MID, THROAT_LIGHT):
                    art[yi, xi] = THROAT_HI
                elif cur in (SKIN_DARK, SKIN_MID):
                    art[yi, xi] = SKIN_LIGHT
        for x, y in wc:
            xi, yi = int(round(x)), int(round(y))
            if 0 <= xi < W and 0 <= yi < H and neck_mask[yi, xi]:
                cur = tuple(art[yi, xi])
                if cur in (THROAT_HI, THROAT_LIGHT, THROAT_MID, THROAT_DEEP):
                    art[yi, xi] = THROAT_DEEP
                else:
                    art[yi, xi] = SKIN_DEEP

    # Subtle pebbled scales along sunlit upper back of neck
    neck_scales = [
        [(243, 94), (247, 93), (249, 98), (245, 100)],
        [(246, 101), (250, 100), (252, 105), (248, 107)],
    ]
    for sc in neck_scales:
        sm = poly_mask([Np(p) for p in sc]) & neck_mask & ~neck_shell_shadow
        fill_mask(art, outer_edge(sm) & neck_mask & ~neck_shell_shadow, SKIN_MID)
        fill_mask(art, sm, SKIN_LIGHT)
        ys_s, xs_s = np.nonzero(sm)
        if len(xs_s):
            fill_mask(art, sm & (xx >= xs_s.mean()) & (yy <= ys_s.mean()), SKIN_HI)

    # Trailing wet sea-moss & barnacles on thick lower neck
    draw_polyline(art, [Np(p) for p in [(234, 114), (233, 119), (235, 123)]], SHELL_MOSS, mask=neck_mask)
    draw_polyline(art, [Np(p) for p in [(235, 115), (234, 119)]], SHELL_MOSS_HI, mask=neck_mask)
    draw_barnacle(art, *(int(round(v)) for v in Np((241, 119))), size=1, clip_mask=neck_mask)
    draw_barnacle(art, *(int(round(v)) for v in Np((237, 124))), size=1, clip_mask=neck_mask)

    # =========================================================================
    # LAYER 3: DOMED CARAPACE (SHELL) OVERLAPPING THE NECK ROOT!
    # =========================================================================
    cara_top = catmull_rom([
        (322, 82), (305, 79), (286, 82), (268, 89), (254, 99), (247, 108), (244, 112)
    ], steps=14)
    # Anterior nuchal & axillary arch cleanly overhanging thick neck & front flipper root!
    cara_rim = catmull_rom([
        (244, 112), (249, 118), (258, 124), (271, 128),
        (287, 131), (305, 131), (322, 130)
    ], steps=14)
    cara_poly = cara_top + cara_rim + [(322, 82)]
    cara_mask = poly_mask(cara_poly) & (yy <= water_y[None, :] + 1)

    # Smooth 3D dome ellipsoid normals lit from upper-right sun!
    cx_d, cy_d, rx_d, ry_d = 306.0, 130.0, 74.0, 54.0
    ux = (xx - cx_d) / rx_d
    vy = (yy - cy_d) / ry_d
    nz = np.sqrt(np.clip(1.0 - 0.65 * ux * ux - 0.65 * vy * vy, 0.08, 1.0))
    nx_d = ux * 0.85
    ny_d = vy * 0.95
    nlen = np.sqrt(nx_d * nx_d + ny_d * ny_d + nz * nz)
    nx_d /= nlen; ny_d /= nlen; nz /= nlen
    ndotl = nx_d * lx + ny_d * ly + nz * lz

    # Base directional dome color bands
    c_ys, c_xs = np.nonzero(cara_mask)
    for y_i, x_i in zip(c_ys, c_xs):
        v = ndotl[y_i, x_i]
        if v > 0.68:
            col = SHELL_HI
        elif v > 0.45:
            col = SHELL_LIGHT
        elif v > 0.20:
            col = SHELL_MID
        elif v > -0.04:
            col = SHELL_DARK
        else:
            col = SHELL_DEEP
        art[y_i, x_i] = col

    # --- INTERLOCKING POLYGONAL SCUTES: VERTEBRAL + COSTAL + MARGINAL ---
    rim_upper = [(x + 2.2, y - 6.8) for x, y in cara_rim]
    marginal_band = poly_mask(rim_upper + list(reversed(cara_rim))) & cara_mask

    costal_scutes = [
        # C1: front costal plate curving down behind nuchal lip
        [(251, 103), (266, 95), (276, 106), (273, 121), (257, 117), (248, 111)],
        # C2: broad central 6-sided costal shield
        [(267, 94), (288, 89), (299, 103), (296, 123), (274, 121), (277, 106)],
        # C3: rear costal shield sweeping cleanly off right frame edge
        [(289, 89), (313, 87), (324, 98), (324, 123), (297, 123), (300, 103)],
    ]
    vertebral_scutes = [
        # V1: front vertebral plate emerging from under island's sand edge
        [(252, 101), (265, 91), (279, 86), (283, 90), (267, 94)],
        # V2: second vertebral plate peeking under the island
        [(280, 86), (303, 82), (307, 87), (285, 89)],
    ]

    # Sculpt each scute with POLYGONAL concentric growth-plate contours (ZERO round fried-egg circles!)
    for sc_pts in costal_scutes + vertebral_scutes:
        sm = poly_mask(sc_pts) & cara_mask & ~marginal_band
        if not sm.any():
            continue
        # Polygonal inward distance transform follows the exact hexagonal shape of each scute!
        d_in = ndimage.distance_transform_edt(sm)
        ys_s, xs_s = np.nonzero(sm)
        max_d = float(d_in[sm].max())

        # Inner raised polygonal growth-table mask (concentric hexagonal plateau!)
        inner_plateau = sm & (d_in >= max(3.6, max_d * 0.56))
        # Subtle second polygonal growth ring crease around inner plateau
        mid_ring = sm & (d_in >= max(2.2, max_d * 0.36)) & (d_in < max(3.6, max_d * 0.56))

        for y_i, x_i in zip(ys_s, xs_s):
            v = ndotl[y_i, x_i]
            if inner_plateau[y_i, x_i]:
                # Sunlit raised polygonal center table
                art[y_i, x_i] = SHELL_HI if v > 0.48 else (SHELL_LIGHT if v > 0.14 else SHELL_MID)
            elif mid_ring[y_i, x_i]:
                # Subtle stepped tortoiseshell mid-band
                art[y_i, x_i] = SHELL_LIGHT if v > 0.52 else (SHELL_MID if v > 0.10 else SHELL_DARK)
            else:
                # Outer sloped polygonal flank of the scute
                art[y_i, x_i] = SHELL_MID if v > 0.42 else (SHELL_DARK if v > 0.04 else SHELL_DEEP)

        # Crisp polygonal inner-plateau growth ridge highlight (top-right) & shadow (bottom-left)
        if inner_plateau.any():
            ip_edge = inner_plateau & ~ndimage.binary_erosion(inner_plateau)
            ip_lit = ip_edge & (~np.roll(inner_plateau, 1, 0) | ~np.roll(inner_plateau, -1, 1))
            ip_shd = ip_edge & (~np.roll(inner_plateau, -1, 0) | ~np.roll(inner_plateau, 1, 1))
            fill_mask(art, ip_shd, SHELL_DARK)
            for y_i, x_i in zip(*np.nonzero(ip_lit)):
                art[y_i, x_i] = SHELL_HI if ndotl[y_i, x_i] > 0.22 else SHELL_LIGHT

        # Outer scute bevel: sunlit upper-right rim, shaded lower-left rim
        bevel = sm & ~ndimage.binary_erosion(sm)
        lit_bev = bevel & (~np.roll(sm, 1, 0) | ~np.roll(sm, -1, 1))
        shd_bev = bevel & (~np.roll(sm, -1, 0) | ~np.roll(sm, 1, 1))
        for y_i, x_i in zip(*np.nonzero(shd_bev)):
            art[y_i, x_i] = SHELL_DEEP if ndotl[y_i, x_i] < 0.36 else SHELL_DARK
        for y_i, x_i in zip(*np.nonzero(lit_bev)):
            art[y_i, x_i] = SHELL_HI if ndotl[y_i, x_i] > 0.16 else SHELL_LIGHT

        # Crisp 1px warm-umber seam cleanly separating interlocking hexagonal plates
        seam = outer_edge(sm) & cara_mask & ~marginal_band
        fill_mask(art, seam, SHELL_SEAM)

    # --- FLARED MARGINAL SCUTE SKIRT (UNMISTAKABLE TURTLE SHELL RIM!) ---
    m_ys, m_xs = np.nonzero(marginal_band)
    rim_arr = np.array(cara_rim, dtype=np.float32)
    for y_i, x_i in zip(m_ys, m_xs):
        d2 = (rim_arr[:, 0] - x_i) ** 2 + (rim_arr[:, 1] - y_i) ** 2
        dist_rim = math.sqrt(float(d2.min()))
        if dist_rim < 1.9:
            col = SHELL_DEEP
        elif dist_rim < 3.5:
            col = SHELL_DARK if x_i < 270 else SHELL_MID
        elif dist_rim < 5.3:
            col = SHELL_LIGHT if x_i > 249 else SHELL_MID
        else:
            col = SHELL_HI if x_i > 246 else SHELL_LIGHT
        art[y_i, x_i] = col

    draw_polyline(art, rim_upper, SHELL_SEAM, mask=cara_mask)
    draw_polyline(art, [(x, y + 1.1) for x, y in rim_upper], SHELL_HI, mask=marginal_band)

    n_rim = len(cara_rim)
    for idx in range(10, n_rim - 4, 14):
        p_bot = cara_rim[idx]
        p_top = rim_upper[idx]
        draw_bresenham(art, p_bot[0], p_bot[1], p_top[0], p_top[1], SHELL_SEAM, mask=marginal_band)
        draw_bresenham(art, p_bot[0] + 1, p_bot[1] - 1, p_top[0] + 1, p_top[1] + 1, SHELL_LIGHT, mask=marginal_band)

    # Organic ancient moss tufts tucked naturally into scute corner junctions (NO straight stripes!)
    moss_tufts = [
        [(266, 94), (267, 95), (268, 94), (269, 96)],
        [(288, 89), (289, 90), (290, 89), (291, 91), (287, 90)],
        [(275, 105), (276, 106), (274, 106)],
        [(298, 102), (299, 103), (297, 103)],
        [(256, 117), (257, 118), (259, 117), (260, 118)],
    ]
    for tuft in moss_tufts:
        for j, (mx, my) in enumerate(tuft):
            if 0 <= mx < W and 0 <= my < H and cara_mask[my, mx]:
                art[my, mx] = SHELL_MOSS_HI if j % 2 == 0 else SHELL_MOSS

    # Clustered chalky barnacles clinging to the wet lower marginal & front costal scutes
    for bx, by, bsz in [
        (250, 115, 1), (253, 117, 1), (264, 122, 2), (268, 124, 1),
        (286, 126, 2), (290, 128, 1), (308, 127, 1), (279, 118, 1)
    ]:
        draw_barnacle(art, bx, by, size=bsz, clip_mask=cara_mask)

    # =========================================================================
    # LAYER 4: THE ISLAND SITTING ONLY ON THE CROWN OF THE CARAPACE!
    # =========================================================================
    sand_top = catmull_rom([
        (267, 88), (278, 82), (294, 79), (310, 79), (322, 82)
    ], steps=10)
    sand_bot = catmull_rom([
        (322, 88), (306, 86), (290, 86), (277, 88), (267, 90)
    ], steps=10)
    sand_mask = poly_mask(sand_top + sand_bot) & (cara_mask | (yy < 88))
    fill_mask(art, sand_mask, SAND_MID)
    fill_mask(art, sand_mask & ~np.roll(sand_mask, 1, 0), SAND_HI)
    fill_mask(art, sand_mask & ~np.roll(sand_mask, -1, 0), SAND_SHADE)
    for sx, sy in [(279, 89), (280, 90), (298, 87), (299, 88)]:
        put_px(art, sx, sy, SAND_MID)

    # Organic, softly-sloped tropical grass mound on crown
    grass_top = catmull_rom([
        (270, 86), (277, 80), (286, 76), (298, 74), (310, 75), (322, 79)
    ], steps=14)
    grass_bot = catmull_rom([
        (322, 85), (308, 83), (294, 83), (280, 85), (270, 87)
    ], steps=14)
    grass_mask = poly_mask(grass_top + grass_bot)

    g_ys, g_xs = np.nonzero(grass_mask)
    for y_i, x_i in zip(g_ys, g_xs):
        crown_y = 74.2 + 0.0055 * (x_i - 301) ** 2
        dist_top = y_i - crown_y
        if dist_top < 2.2:
            col = GRASS_HI
        elif dist_top < 5.0:
            col = GRASS_MID
        elif dist_top < 7.8:
            col = GRASS_DARK
        else:
            col = GRASS_DEEP
        if x_i < 279 and col == GRASS_HI:
            col = GRASS_MID
        elif x_i < 274 and col == GRASS_MID:
            col = GRASS_DARK
        art[y_i, x_i] = col

    # =========================================================================
    # LAYER 5: NEAR FRONT FLIPPER (LONG WING-LIKE SEA-TURTLE PADDLE!)
    # =========================================================================
    flip_lead = catmull_rom([Fp(p) for p in [
        (258, 126), (245, 130), (231, 137), (217, 146), (207, 154)
    ]], steps=14)
    flip_trail = catmull_rom([Fp(p) for p in [
        (207, 154), (214, 157), (231, 152), (250, 144), (267, 136), (277, 130)
    ]], steps=14)
    flip_poly = flip_lead + flip_trail + [Fp((258, 126))]
    flip_mask = poly_mask(flip_poly)

    flip_wl = np.interp(np.arange(W, dtype=np.float32), [0, 220, 240, 260, 280, 320], [139, 140, 139, 137, 136, 135])
    flip_above = flip_mask & (yy < flip_wl[None, :])
    flip_below = flip_mask & (yy >= flip_wl[None, :])

    # Base sculpted green flipper blade above water
    fl_ys, fl_xs = np.nonzero(flip_above)
    lead_arr = np.array(flip_lead, dtype=np.float32)
    for y_i, x_i in zip(fl_ys, fl_xs):
        d2 = (lead_arr[:, 0] - x_i) ** 2 + (lead_arr[:, 1] - y_i) ** 2
        d_lead = math.sqrt(float(d2.min()))
        rim_y_here = np.interp(x_i, [244, 258, 271, 282], [114, 124, 128, 130])
        if y_i < rim_y_here + 2.6:
            col = SKIN_DEEP
        elif d_lead < 4.5:
            col = SKIN_LIGHT
        elif d_lead < 8.5:
            col = SKIN_MID
        else:
            col = SKIN_DARK
        art[y_i, x_i] = col

    # Distinct, sculpted oval/trapezoidal leading-edge sea-turtle paddle armor scales!
    flip_scales = [
        (255, 128, 2.8, 1.8, -0.35),
        (249, 130, 2.8, 1.8, -0.40),
        (243, 132, 2.8, 1.8, -0.45),
        (237, 135, 2.8, 1.8, -0.50),
        (231, 138, 2.5, 1.6, -0.55),
    ]
    for fcx, fcy, frx, fry, frot in flip_scales:
        if paddle != 0.0:
            (fcx, fcy), frot = Fp((fcx, fcy)), frot - math.radians(paddle * Fw(fcx))
        sm = ell_mask(fcx, fcy, frx, fry, frot) & flip_above
        fill_mask(art, outer_edge(sm) & flip_above, SKIN_DARK)
        fill_mask(art, sm, THROAT_LIGHT)
        fill_mask(art, sm & (yy <= fcy), THROAT_HI)

    # Submerged wing-paddle blade visible clearly through clear midday sea!
    fb_ys, fb_xs = np.nonzero(flip_below)
    for y_i, x_i in zip(fb_ys, fb_xs):
        d2 = (lead_arr[:, 0] - x_i) ** 2 + (lead_arr[:, 1] - y_i) ** 2
        d_lead = math.sqrt(float(d2.min()))
        depth_w = y_i - flip_wl[x_i]
        if d_lead < 2.8 and depth_w < 14:
            col = SUB_FLIP_HI
        elif depth_w < 11:
            col = SUB_FLIP
        else:
            col = SUB_BODY
        alpha = 0.76 if depth_w < 9 else 0.60
        out[y_i, x_i] = np.clip(
            out[y_i, x_i].astype(np.float32) * (1.0 - alpha) + np.array(col[:3], np.float32) * alpha,
            0, 255
        ).astype(np.uint8)

    # =========================================================================
    # LAYER 6: BIG, CHUNKY, NOBLE SEA-TURTLE HEAD (PROUD BROW & HOOKED BEAK!)
    # =========================================================================
    head_outline = catmull_rom([Hp(p) for p in [
        (246, 80),   # rear occiput flowing seamlessly into thick dorsal neck!
        (238, 72),   # sleek noble parietal crest
        (226, 70),   # broad frontal crown
        (216, 74),   # proud heavy supraocular brow
        (210, 80),   # strong sloping nasal bridge
        (208, 88),   # bold hooked upper beak curve (1px crisp gap from lantern at x=206!)
        (209, 95),   # stronger raptor-like hooked beak tip!
        (213, 95),   # clean tuck behind beak hook
        (212, 98),   # sturdy lower jaw front
        (216, 103),  # rounded ancient chin
        (228, 103),  # solid jawline
        (240, 100),  # broad cheek / jaw hinge
        (247, 91),   # muscular rear cheek blending seamlessly into thick neck
        (246, 80),
    ]], steps=10)
    head_mask = poly_mask(head_outline)

    beak_poly = catmull_rom([Hp(p) for p in [
        (214, 80), (210, 83), (208, 88), (209, 95), (213, 95),
        (212, 98), (216, 103), (225, 103), (226, 97), (221, 93), (217, 89), (214, 80)
    ]], steps=8)
    beak_mask = poly_mask(beak_poly) & head_mask

    cx_h, cy_h, rx_h, ry_h = 228.0, 86.0, 22.0, 17.5
    h_ys, h_xs = np.nonzero(head_mask)
    for y_p, x_p in zip(h_ys, h_xs):
        x_i, y_i = rest(x_p, y_p)
        ux_h = (x_i - cx_h) / rx_h
        vy_h = (y_i - cy_h) / ry_h
        nz_h = math.sqrt(max(0.08, 1.0 - 0.62 * ux_h * ux_h - 0.62 * vy_h * vy_h))
        nl = math.sqrt(ux_h * ux_h + vy_h * vy_h + nz_h * nz_h)
        nd = (ux_h / nl) * lx + (vy_h / nl) * ly + (nz_h / nl) * lz

        if beak_mask[y_p, x_p]:
            if y_i >= 96:
                if y_i <= 97 and x_i < 221:
                    col = BEAK_DEEP
                elif nd > 0.22:
                    col = BEAK_MID
                else:
                    col = BEAK_DARK
            else:
                if nd > 0.44:
                    col = BEAK_HI
                elif nd > 0.20:
                    col = BEAK_LIGHT
                elif nd > -0.02:
                    col = BEAK_MID
                else:
                    col = BEAK_DARK
        else:
            if y_i > 99 and x_i > 224:
                col = THROAT_LIGHT if nd > 0.12 else THROAT_MID
            elif nd > 0.58:
                col = SKIN_HI
            elif nd > 0.34:
                col = SKIN_LIGHT
            elif nd > 0.08:
                col = SKIN_MID
            elif nd > -0.16:
                col = SKIN_DARK
            else:
                col = SKIN_DEEP
        art[y_p, x_p] = col

    # Subtle, painterly polygonal cranial plates
    head_scutes = [
        [(215, 76), (222, 72), (225, 77), (218, 79)],
        [(223, 72), (234, 72), (236, 78), (226, 78)],
        [(235, 73), (243, 77), (244, 84), (236, 82)],
        [(229, 82), (236, 81), (239, 88), (232, 89)],
        [(238, 85), (245, 85), (245, 92), (239, 93)],
        [(230, 90), (238, 90), (240, 97), (232, 97)],
    ]
    for hsc in head_scutes:
        sm = poly_mask([Hp(p) for p in hsc]) & head_mask & ~beak_mask
        if not sm.any():
            continue
        seam = outer_edge(sm) & head_mask & ~beak_mask
        for y_i, x_i in zip(*np.nonzero(seam)):
            cur = tuple(art[y_i, x_i])
            if cur in (SKIN_HI, SKIN_LIGHT):
                art[y_i, x_i] = SKIN_MID
            elif cur == SKIN_MID:
                art[y_i, x_i] = SKIN_DARK
            else:
                art[y_i, x_i] = SKIN_DEEP
        lit_in = sm & (~np.roll(sm, 1, 0) | ~np.roll(sm, -1, 1))
        for y_i, x_i in zip(*np.nonzero(lit_in)):
            if yy_r[y_i, x_i] < 86:
                art[y_i, x_i] = SKIN_HI
            elif yy_r[y_i, x_i] < 94:
                art[y_i, x_i] = SKIN_LIGHT

    # Weathered beak ridge + dark nostril
    draw_polyline(art, [Hp(p) for p in [(213, 83), (216, 88), (219, 92)]], BEAK_DARK, mask=beak_mask)
    draw_polyline(art, [Hp(p) for p in [(209, 86), (211, 84)]], BEAK_HI, mask=beak_mask)
    put_px(art, *Hp((210, 86)), INK)
    put_px(art, *Hp((211, 86)), BEAK_DEEP)

    # Expressive, calm, ancient mouth line curving from hooked beak tip to wise corner
    mouth_pts = catmull_rom([Hp(p) for p in [
        (209, 95), (214, 96), (219, 97), (225, 97), (228, 96)
    ]], steps=8)
    draw_polyline(art, mouth_pts, INK, mask=head_mask)
    for x, y in mouth_pts[4:-2]:
        put_px(art, x, y + 1, BEAK_LIGHT)

    # --- HEAVY-LIDDED, ANCIENT, SOULFUL WET EYE (GAZING GENTLY AT SATRIA!) ---
    ex, ey = 220, 84
    if head != 0.0:
        ex, ey = Hp((ex, ey))
    tilt = math.radians(head)
    eye_socket = ell_mask(ex, ey, 5.4, 3.6, -0.06 + tilt)
    fill_mask(art, eye_socket, SKIN_DEEP)

    iris_mask = ell_mask(ex, ey + 0.3, 4.2, 2.7, -0.05 + tilt)
    fill_mask(art, iris_mask, IRIS_MID)
    fill_mask(art, iris_mask & (yy_r >= 84 + 1), IRIS_HI)
    fill_mask(art, iris_mask & (yy_r <= 84 - 1), IRIS_DEEP)

    pupil_mask = ell_mask(ex - 0.9, ey + 0.5, 2.0, 2.1) & iris_mask
    fill_mask(art, pupil_mask, PUPIL)
    put_px(art, ex + 1, ey, EYE_CATCH)       # crisp sunlit catchlight!
    put_px(art, ex - 2, ey + 1, IRIS_HI)     # warm amber rim glow

    lid_upper = catmull_rom([Hp(p) for p in [(214, 83), (218, 80), (223, 80), (226, 83)]], steps=8)
    draw_polyline(art, [(x, y - 2.1) for x, y in lid_upper[2:-2]], SKIN_HI, mask=head_mask)
    draw_polyline(art, [(x, y - 1.1) for x, y in lid_upper], SKIN_LIGHT, mask=head_mask)
    lid_edge = [Hp(p) for p in [(226, 82 + 5 * blink), (220, 81 + 7 * blink), (214, 82 + 5 * blink)]]
    lid_fill = poly_mask(lid_upper + lid_edge)
    fill_mask(art, lid_fill, SKIN_DARK)
    draw_polyline(art, [Hp(p) for p in [(214, 82 + 5 * blink), (220, 81 + 7 * blink), (226, 83 + 4 * blink)]], INK)

    lid_lower = catmull_rom([Hp(p) for p in [(215, 86), (220, 88), (225, 87)]], steps=6)
    draw_polyline(art, lid_lower, SKIN_DARK, mask=head_mask)
    draw_polyline(art, [(x, y + 1) for x, y in lid_lower], SKIN_LIGHT, mask=head_mask)

    draw_barnacle(art, *(int(round(v)) for v in Hp((239, 96))), size=1, clip_mask=head_mask)

    # =========================================================================
    # LAYER 7: CRISP 1PX #2A1B22 INK OUTLINE (SILHOUETTE + KEY ANATOMICAL OVERLAPS!)
    # =========================================================================
    body_solid = head_mask | neck_mask | cara_mask | sand_mask | grass_mask | plast_mask | flip_above | cavity_mask

    # Clean 1px outer ink outline above water
    body_outline = outer_edge(body_solid) & (yy < water_y[None, :] + 1) & ~flip_below
    fill_mask(art, body_outline, INK)

    # Key internal anatomical overlaps:
    # 1. Overhanging anterior carapace rim overlapping thick neck root & flipper shoulder!
    front_overlap = catmull_rom([
        (244, 112), (249, 118), (258, 124), (271, 128), (280, 130)
    ], steps=12)
    draw_polyline(art, front_overlap, INK)
    # 2. Jawline cleanly overlapping the thick wrinkled throat (not slicing the back of neck!)
    jaw_overlap = catmull_rom([Hp(p) for p in [
        (216, 103), (228, 103), (237, 100)
    ]], steps=10)
    draw_polyline(art, jaw_overlap, INK)
    # 3. Above-water front flipper leading edge crisp ink
    flip_ink = outer_edge(flip_above) & (yy < flip_wl[None, :] - 1) & ~cara_mask
    fill_mask(art, flip_ink, INK)

    # =========================================================================
    # LAYER 7.5: SWAYING PALM TREES & GRASS WISPS (DRAWN AFTER INK SO TRUNKS NEVER BREAK!)
    # =========================================================================
    # Delicate natural grass wisps along crown
    for gx, gy in [(274, 81), (282, 77), (290, 75), (301, 74), (313, 75)]:
        put_px(art, gx, gy - 1, GRASS_HI)

    # Three swaying miniature tropical palms rooted seamlessly into the grassy crown!
    def palm(arr, bx, by, height, lean=3, fronds=None, coconuts=True):
        if palms is not None:
            sway = 1.6 * math.sin(2 * math.pi * palms / 2.6 + bx * 0.09)
            fronds = [(a, b, c + round(sway * 1.3), d, e) for a, b, c, d, e in fronds]
            lean += round(sway)
        draw_palm(arr, bx, by, height, lean, fronds, coconuts)

    palm(art, 278, 80, height=11, lean=-2, coconuts=False, fronds=[
        (-4, -2, -7, 1, False),
        (-2, -3, -4, -3, True),
        (1, -4, 3, -3, True),
        (4, -2, 7, 1, True),
        (-3, 0, -5, 3, False),
    ])
    palm(art, 294, 76, height=19, lean=3, coconuts=True, fronds=[
        (-6, -3, -10, 2, False),
        (-4, -5, -7, -3, True),
        (0, -6, 2, -6, True),
        (5, -5, 9, -2, True),
        (6, -1, 10, 3, True),
        (-4, 0, -8, 4, False),
    ])
    palm(art, 308, 77, height=14, lean=3, coconuts=True, fronds=[
        (-5, -3, -8, 1, False),
        (-3, -4, -5, -3, True),
        (1, -5, 4, -4, True),
        (5, -2, 8, 2, True),
        (-3, 0, -6, 3, False),
    ])

    # =========================================================================
    # LAYER 8: DELICATE WATER DRIPS & POURING STREAMS + CLEAN STEPPED FOAM COLLAR
    # =========================================================================
    # Crisp, broken silver-white rivulets & falling droplets pouring off chin & shell rim!
    drip_specs = [
        # Chin / jaw drips (delicate, gleaming, breaking into droplets!)
        (211, 101, 4, 2, True),
        (217, 104, 6, 2, True),
        (223, 105, 4, 3, False),
        # Water streaming off the overhanging carapace rim into the sea
        (245, 115, 5, 2, True),
        (253, 122, 4, 2, True),
        (264, 127, 4, 2, False),
        (278, 130, 3, 2, False),
        (292, 131, 3, 1, False),
        (308, 131, 3, 1, False),
    ]
    for n_d, (dx, dy0, dlen, gap, extra_drop) in enumerate(drip_specs):
        if n_d < 3 and head != 0.0:
            dx, dy0 = (int(round(v)) for v in Hp((dx, dy0)))
        for k in range(dlen):
            put_px(art, dx, dy0 + k, DRIP_HI if k % 2 == 0 else DRIP_MID)
        put_px(art, dx, dy0 + dlen + gap, DRIP_HI)
        if extra_drop:
            put_px(art, dx, dy0 + dlen + gap + 3, DRIP_MID)

    # Clean, sculpted stepped foam collar along waterline & paddling flipper
    foam_segs = [
        (235, 253, 0),    # chest / plastron waterline foam
        (219, 243, 3),    # paddling flipper splash crest!
        (268, 320, 0),    # lower carapace hull foam
    ]
    for x_start, x_end, y_off in foam_segs:
        for x in range(x_start, x_end):
            wave = int(round(math.sin(x * 0.24 + chop) * 0.9 + math.cos(x * 0.5 - 1.3 * chop) * 0.4))
            yw = int(round(water_y[x])) + y_off + wave
            if 0 <= yw < H:
                put_px(art, x, yw, FOAM_HI)
                if (x + wave) % 3 != 0:
                    put_px(art, x, yw + 1, FOAM_MID)
                if (x * 3 + wave) % 6 == 0:
                    put_px(art, x, yw - 1, FOAM_HI)
                if (x + wave) % 5 == 0:
                    put_px(art, x, yw + 2, FOAM_SHADE)

    # Delicate radiating midday surface ripples around paddling flipper & hull
    ripple_arcs = [
        (210, 143, 8, FOAM_MID),
        (216, 146, 12, FOAM_HI),
        (244, 141, 10, FOAM_MID),
        (275, 137, 14, FOAM_MID),
        (299, 136, 13, FOAM_HI),
    ]
    for rx0, ry0, rlen, rcol in ripple_arcs:
        for dx in range(rlen):
            if dx % 6 != 5:
                put_px(art, rx0 + dx, ry0, rcol)

    # =========================================================================
    # LAYER 9: FATHER'S BRASS HOOK IN BEAK CORNER (the game draws the line)
    # =========================================================================
    hook_x, hook_y = 223, 97
    if head != 0.0:
        hook_x, hook_y = (int(round(v)) for v in Hp((hook_x, hook_y)))

    # Gleaming Father's Brass Hook in the corner of the beak at (223, 97)
    hook_pixels = [
        (hook_x - 1, hook_y + 1, INK),
        (hook_x,     hook_y + 2, INK),
        (hook_x + 1, hook_y + 2, INK),
        (hook_x + 2, hook_y + 1, INK),
        (hook_x - 1, hook_y,     BRASS_MID),
        (hook_x,     hook_y,     BRASS_HI),
        (hook_x,     hook_y + 1, BRASS_MID),
        (hook_x + 1, hook_y + 1, BRASS_HI),
        (hook_x + 2, hook_y,     BRASS_DARK),
        (hook_x + 1, hook_y - 1, BRASS_MID),
    ]
    for hx, hy, hcol in hook_pixels:
        put_px(art, hx, hy, hcol)

    # =========================================================================
    # COMPOSITE RGBA ART OVER BACKDROP & SAVE 4x NEAREST-NEIGHBOR (1280x720)
    # =========================================================================
    alpha_mask = art[:, :, 3] > 0
    out[alpha_mask] = art[alpha_mask, :3]

    # Guarantee area strictly left of x=185 is 100% untouched!
    out[:, :185] = bg[:, :185]

    return out, (hook_x, hook_y)


if __name__ == "__main__":
    paint()
