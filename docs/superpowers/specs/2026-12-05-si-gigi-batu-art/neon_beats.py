"""
Pixel art for Si Gigi Batu (Megalodon) — Encounter Beats:
  1. neon-fin.png       (base: storm-night.png)  — Swept-back torn dorsal fin (big V-tear) + huge submerged shadow
  2. neon-breath.png    (base: cloudy-night.png) — Held breath: glassy still sea, guttering lantern in art pixels,
                                                   float pulled straight under, colossal shadow under jetty
  3. neon-gaze.png      (full-frame 320x180)     — Eye filling frame, heavy brow, continuous sculptural folds,
                                                   ancient scar, reflected lantern & jetty with two tiny ants
  4. neon-gaze-lid.png  (full-frame 320x180)     — Same eye, nictitating membrane rolling obliquely up ~halfway
  5. neon-leave.png     (base: cloudy-night.png) — Boiling wake, colossal crescent tail upper lobe slipping under
                                                   far right, Father's brass hook gleaming free on the line

Drawn strictly from scratch in code at native 320x180 art resolution, reusing the exact
palette and helpers from the approved neon_draw_2.py (neon-rise-2.png).
Zero text/speech bubbles, zero dithering/noise, crisp 1px #2a1b22 ink on outer air silhouettes
(no ink along waterlines), flat sculptural colour bands, bottom HUD bar kept strictly clear.
"""
import math
import os
import sys
from PIL import Image, ImageDraw

DIR = os.path.dirname(os.path.abspath(__file__))
if DIR not in sys.path:
    sys.path.insert(0, DIR)

import neon_draw_2 as nd
from neon_draw_2 import (
    W, H,
    INK, PUPIL, EYE_RIM,
    SKIN_DEEP, SKIN_DARK, SKIN_MID, SKIN_LIGHT, SKIN_HI,
    BELLY_SHADE, BELLY_MID, BELLY_LIGHT,
    LAMP_WARM, LAMP_HI,
    GUM_HI, GUM_MID, GUM_DARK, THROAT_MID, THROAT_DEEP,
    TOOTH_HI, TOOTH_MID, TOOTH_SHADE, TOOTH_DEEP,
    MEM_LIGHT, MEM_MID,
    BRASS_HI, BRASS_MID, BRASS_DARK, LINE_COL,
    FOAM_HI, FOAM_MID, FOAM_SHADE,
    SEA_MID, SEA_DARK, SUB_DARK,
    make_mask, catmull_rom, curve_lengths, sample_arclen,
    curve_normal, offset_toward, put, draw_line,
)

# Calm/submerged sea tones strictly harmonious with Bellwood storm-night palette
SEA_HORIZ   = (84, 96, 156, 255)
SEA_CALM_1  = (70, 81, 140, 255)
SEA_CALM_2  = (58, 68, 126, 255)
SEA_CALM_3  = (49, 58, 112, 255)
SEA_CALM_4  = (42, 51, 100, 255)
SEA_SHEEN   = (104, 118, 178, 255)
SUB_CORE    = (28, 35, 74, 255)     # deepest submerged indigo-slate (never black)
SUB_EDGE    = (39, 48, 95, 255)

# Guttering lantern art-pixel palette (sputtering dying amber, zero screen-res circle)
LANTERN_METAL = (94, 90, 108, 255)
LANTERN_CAP   = (132, 126, 140, 255)
GLASS_DIM     = (86, 74, 78, 255)
EMBER_DARK    = (178, 102, 54, 255)
EMBER_MID     = (232, 158, 76, 255)
EMBER_CORE    = (255, 232, 148, 255)
EMBER_HALO_1  = (122, 106, 118, 255)
EMBER_HALO_2  = (84, 84, 124, 255)
SMOKE_COL     = (98, 104, 146, 255)

# Eye & nictitating membrane accents (flat bands, zero dithering)
EYE_DEPTH   = (40, 28, 54, 255)
EYE_GLOSS   = (70, 64, 104, 255)
MEM_SHADOW  = (152, 160, 200, 255)
MEM_RIM     = (216, 188, 208, 255)


def in_hud_bar(x, y):
    """Keep bottom HUD key bar clear in art space."""
    return y >= 165 and 66 <= x <= 253


def downsample_base(img_1920):
    """Sample exact 320x180 art grid from a 1920x1080 capture."""
    rgb = img_1920.convert("RGB")
    px = rgb.load()
    small = Image.new("RGB", (W, H))
    spx = small.load()
    for y in range(H):
        for x in range(W):
            spx[x, y] = px[x * 6 + 3, y * 6 + 3]
    return small


def despeckle_mask(px, mask_p, valid_colors, passes=2):
    """Smooth lone stray pixels inside sculpted flat colour bands."""
    for _ in range(passes):
        snap = {}
        for y in range(1, H - 1):
            for x in range(1, W - 1):
                if not mask_p[x, y] or px[x, y] not in valid_colors:
                    continue
                around = [px[x + dx, y + dy] for dx in (-1, 0, 1) for dy in (-1, 0, 1) if dx or dy]
                best = max(set(around), key=around.count)
                if best != px[x, y] and best in valid_colors and around.count(best) >= 5:
                    snap[(x, y)] = best
        for (x, y), c in snap.items():
            px[x, y] = c


def add_air_outline(px, mask_p, waterline_y_fn, x_min=0, x_max=W):
    """Add crisp 1px INK outline ONLY to outer air silhouette (strictly above waterline_y_fn(x))."""
    to_ink = []
    for y in range(0, H):
        for x in range(x_min, x_max):
            if mask_p[x, y]:
                continue
            wl = waterline_y_fn(x)
            if y >= wl:
                continue
            if any(0 <= x + dx < W and 0 <= y + dy < H and mask_p[x + dx, y + dy]
                   and (y + dy) < waterline_y_fn(x + dx)
                   for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                to_ink.append((x, y))
    for x, y in to_ink:
        px[x, y] = INK


def draw_continuous_curve(px, pts, col, thickness=1, clip_mask=None):
    """Rasterize a smooth curve with zero gaps using connected integer line segments."""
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
                    if clip_mask is None or clip_mask[xi, yi]:
                        px[xi, yi] = col
            if x0 == x1 and y0 == y1:
                break
            e2 = 2 * err
            if e2 >= dy:
                err += dy
                x0 += sx
            if e2 <= dx:
                err += dx
                y0 += sy


def draw_ribbon_fold(px, pts, toward_pt, w_top, w_mid, w_bot,
                     col_top, col_mid, col_bot, taper_ends=True):
    """Draw a smooth, zero-gap sculpted pixel-art skin fold using filled polygon ribbons."""
    curve = catmull_rom(pts, steps=16)
    def taper(t):
        return math.sin(t * math.pi) ** 0.65 if taper_ends else 1.0

    if w_top > 0 and col_top is not None:
        c_top = offset_toward(curve, lambda t: w_top * taper(t), toward_pt, -1.0)
        m_top = make_mask(c_top + list(reversed(curve)))
        mp = m_top.load()
        for y in range(H):
            for x in range(W):
                if mp[x, y]:
                    px[x, y] = col_top

    if w_bot > 0 and col_bot is not None:
        c_bot = offset_toward(curve, lambda t: (w_mid + w_bot) * taper(t), toward_pt, 1.0)
        m_bot = make_mask(curve + list(reversed(c_bot)))
        mp = m_bot.load()
        for y in range(H):
            for x in range(W):
                if mp[x, y]:
                    px[x, y] = col_bot

    if w_mid > 0 and col_mid is not None:
        c_mid = offset_toward(curve, lambda t: w_mid * taper(t), toward_pt, 1.0)
        m_mid = make_mask(curve + list(reversed(c_mid)))
        mp = m_mid.load()
        for y in range(H):
            for x in range(W):
                if mp[x, y]:
                    px[x, y] = col_mid


def draw_brass_hook(px, hx, hy):
    """Draw Father's iconic brass hook (clean J-shank, eye, curved bend, sharp barb + 1px ink)."""
    # Shank runs down at hx, curves left-up into barb at (hx-3, hy+3)
    pts_dark = [(hx + 1, hy + 1), (hx + 1, hy + 2), (hx + 1, hy + 3), (hx, hy + 5), (hx - 1, hy + 5)]
    pts_mid  = [(hx, hy + 2), (hx, hy + 3), (hx, hy + 4), (hx - 1, hy + 4),
                (hx - 2, hy + 4), (hx - 3, hy + 3), (hx - 2, hy + 2)]
    pts_hi   = [(hx, hy), (hx, hy + 1), (hx - 1, hy + 4), (hx - 2, hy + 3), (hx - 3, hy + 2)]
    hook_mask = set()
    for (x, y) in pts_dark:
        put(px, x, y, BRASS_DARK); hook_mask.add((x, y))
    for (x, y) in pts_mid:
        put(px, x, y, BRASS_MID); hook_mask.add((x, y))
    for (x, y) in pts_hi:
        put(px, x, y, BRASS_HI); hook_mask.add((x, y))
    # Crisp 1px ink accent strictly on outside edge so brass gleams cleanly over night sea
    for (x, y) in list(hook_mask):
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nb = (x + dx, y + dy)
            if nb not in hook_mask and nb != (hx, hy - 1) and nb != (hx - 1, hy - 1):
                # Keep interior of the J-bend clean open air
                if nb in ((hx - 1, hy + 1), (hx - 1, hy + 2), (hx - 1, hy + 3)):
                    continue
                put(px, nb[0], nb[1], INK)


def restore_hud_pill(out_img, base_img):
    """Restore the exact screen-res bottom HUD key bar pill from base_img so the HUD
    is 100% crisp and untouched, with ZERO leftover choppy water border around it."""
    opx = out_img.load()
    bpx = base_img.load()
    # Exact HUD pill in 1920x1080 sits within x=402..1520, y=990..1055
    x0, y0, x1, y1 = 402, 990, 1520, 1055
    for sy in range(y0, y1 + 1):
        # Find leftmost and rightmost HUD pill pixel on this scanline (cream or dark brown border)
        row_l, row_r = None, None
        for sx in range(x0, x1 + 1):
            r, g, b = bpx[sx, sy][:3]
            is_hud = (r > 200 and g > 180 and b > 140) or (r < 75 and g < 55 and b < 60)
            if is_hud:
                if row_l is None:
                    row_l = sx
                row_r = sx
        if row_l is not None and row_r is not None and (row_r - row_l) > 800:
            for sx in range(row_l, row_r + 1):
                opx[sx, sy] = bpx[sx, sy]


# =============================================================================
# BEAT 1: neon-fin.png (base: storm-night.png)
# Fiercely swept-back torn megalodon dorsal fin with ONE big iconic V-tear,
# huge organic submerged shadow looming underneath the float (NO boxy cutout!),
# curling bow wave & churning trailing wake, NO ink line along the waterline.
# =============================================================================
def render_fin(storm_base):
    small = downsample_base(storm_base)
    spx = small.load()

    art = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    px = art.load()

    # 1. HUGE SUBMERGED SHADOW beneath the storm waves (stretching far ahead of & behind fin)
    sub_body = catmull_rom([
        (212, 137),   # blunt colossal snout shadow gliding toward the jetty!
        (228, 126),
        (258, 121),
        (298, 119),
        (326, 119),
        (326, 163),
        (292, 164),
        (256, 160),
        (226, 152),
        (212, 143),
    ], steps=12)
    sub_pec = catmull_rom([
        (254, 139),
        (232, 150),
        (216, 159),
        (236, 163),
        (268, 158),
        (288, 146),
    ], steps=10)
    sub_m = make_mask(sub_body)
    sub_pm = make_mask(sub_pec)
    sp, spp = sub_m.load(), sub_pm.load()

    for y in range(118, 166):
        for x in range(210, W):
            if in_hud_bar(x, y):
                continue
            if not (sp[x, y] or spp[x, y]):
                continue
            r, g, b = spx[x, y]
            # Preserve ONLY the exact bobber pixels (red/white/ink/cyan ring right on the bobber)
            # and the white fishing line pixels from storm-night.png so the float & line sit
            # seamlessly ON TOP of the huge dark shadow (ZERO square cutout!)
            in_bobber = (259 <= x <= 265 and 142 <= y <= 148) and (
                (r > 165 and g < 115) or (r > 215 and g > 210) or (r < 60 and g < 50 and b < 60)
            )
            in_line = (210 <= x <= 264 and 110 <= y <= 144) and (r > 230 and g > 225 and b > 215)
            # Also keep tiny bright raindrop splash rings on top for natural storm depth
            if in_bobber or in_line:
                continue

            dx = (x - 284.0) / 60.0
            dy = (y - 139.0) / 21.0
            d = math.hypot(dx, dy)
            wave_band = ((y % 5 == 0) and ((x + y * 3) % 13 < 4))
            if wave_band:
                px[x, y] = SEA_DARK if d < 0.78 else SEA_MID
            elif d < 0.58 and sp[x, y]:
                px[x, y] = SUB_CORE
            elif d < 0.88:
                px[x, y] = SUB_DARK
            else:
                px[x, y] = SEA_DARK

    # Subtle crisp cyan-white float bobbing ring right around the preserved bobber (262, 146)
    for (fx, fy, fc) in [
        (258, 147, FOAM_MID), (259, 148, FOAM_HI), (261, 149, FOAM_HI),
        (263, 149, FOAM_HI), (265, 148, FOAM_MID), (266, 147, FOAM_SHADE),
    ]:
        put(px, fx, fy, fc)

    # 2. FIERCELY SWEPT-BACK TORN DORSAL FIN (true falcate megalodon silhouette!)
    #    Leading edge sweeps dramatically back from (250, 133) to a sleek rounded-tapered apex
    #    at (290, 80); concave trailing edge carries ONE BIG ICONIC V-TEAR at (281, 105)!
    fin_lead = catmull_rom([
        (250, 134),   # cutting leading root in bow wave
        (257, 121),
        (266, 106),
        (276,  92),
        (287,  81),   # swept-back high crest
        (292,  80),   # weathered rounded tip
    ], steps=14)

    fin_trail_upper = catmull_rom([
        (292,  80),
        (294,  87),
        (295,  96),   # upper edge of the big V-tear
    ], steps=8)

    # ONE big, unmistakable V-tear notch biting deeply into the trailing edge!
    v_tear = [
        (295,  96),
        (288, 100),
        (280, 105),   # sharp deep V-tear vertex
        (288, 108),
        (297, 112),   # lower lip of V-tear
    ]

    fin_trail_lower = catmull_rom([
        (297, 112),
        (301, 121),
        (309, 131),   # concave swept rear base entering churning wake
    ], steps=8)

    fin_poly = fin_lead + fin_trail_upper + v_tear + fin_trail_lower + [(310, 136), (248, 136)]
    fin_m = make_mask(fin_poly)
    fp = fin_m.load()

    def fin_wl(x):
        return 132.5 - 1.6 * math.sin((x - 248) * 0.11) - (x - 248) * 0.045

    lead_x, right_x = {}, {}
    for y in range(77, 138):
        for x in range(246, 314):
            if fp[x, y]:
                if y not in lead_x:
                    lead_x[y] = x
                right_x[y] = x

    # Sculptural flat curved colour bands matching neon-rise-2.png
    for y in range(77, 137):
        for x in range(246, 314):
            if not fp[x, y] or y > fin_wl(x) + 2:
                continue
            lx = lead_x.get(y, x)
            rx = right_x.get(y, x)
            width = max(1.0, rx - lx)
            frac = (x - lx) / width
            dist_lead = x - lx
            height_t = max(0.0, min(1.0, (y - 80.0) / 52.0))
            shade = frac * 1.15 + height_t * 0.25 - 0.16 * math.sin(height_t * math.pi)

            if dist_lead <= 1.2 and y < 126:
                c = LAMP_WARM if (y > 113 and x < 264) else SKIN_HI
            elif dist_lead <= 4.5 and shade < 0.44:
                c = SKIN_LIGHT
            elif shade < 0.48:
                c = SKIN_LIGHT
            elif shade < 0.78:
                c = SKIN_MID
            elif shade < 1.05:
                c = SKIN_DARK
            else:
                c = SKIN_DEEP

            if y > 112 and rx - x <= 3:
                c = SKIN_DEEP

            px[x, y] = c

    despeckle_mask(px, fp, {SKIN_DEEP, SKIN_DARK, SKIN_MID, SKIN_LIGHT, SKIN_HI}, passes=2)

    # Pale healed scar rim cleanly lining the inside of the big V-tear + 2 continuous healed scars
    tear_rim = [(294, 97), (287, 100), (280, 105), (287, 108), (296, 112)]
    draw_continuous_curve(px, [(x - 1, y) for x, y in tear_rim], SKIN_LIGHT, clip_mask=fp)

    for sc in [
        catmull_rom([(266, 114), (274, 110), (281, 106)], steps=10),
        catmull_rom([(272, 121), (283, 117), (293, 114)], steps=10),
    ]:
        draw_continuous_curve(px, sc, SKIN_LIGHT, clip_mask=fp)
        draw_continuous_curve(px, [(x, y + 1) for x, y in sc], SKIN_DEEP, clip_mask=fp)

    # Vertical wet water runnels streaming off the swept fin
    for (rx, ry, rlen) in [(284, 86, 6), (275, 99, 7), (288, 114, 6)]:
        for k in range(rlen):
            if 0 <= ry + k < H and fp[rx, ry + k] and ry + k < fin_wl(rx) - 2:
                put(px, rx, ry + k, SKIN_HI if k < 2 else SKIN_LIGHT)

    # 3. CRISP 1PX INK OUTLINE ONLY ON OUTER AIR SILHOUETTE — STRICTLY NO INK ALONG WATERLINE!
    add_air_outline(px, fp, lambda x: fin_wl(x) - 1.5, x_min=244, x_max=314)

    # 4. CURLING BOW WAVE COLLAR & CHURNING TRAILING WAKE (no ink at waterline!)
    wake_top = catmull_rom([
        (237, 134),
        (244, 128),   # sharp curling bow wave crest ahead of fin
        (252, 125),
        (261, 130),
        (272, 129),
        (286, 130),
        (301, 127),
        (312, 128),
        (320, 126),
    ], steps=8)
    wake_bot = catmull_rom([
        (320, 140),
        (300, 140),
        (282, 138),
        (264, 138),
        (248, 137),
        (236, 135),
    ], steps=8)
    wm = make_mask(wake_top + wake_bot)
    wmp = wm.load()
    w_top = {}
    for x in range(234, W):
        for y in range(122, 144):
            if wmp[x, y]:
                w_top[x] = y
                break
    for y in range(122, 144):
        for x in range(234, W):
            if not wmp[x, y]:
                continue
            d = y - w_top.get(x, y)
            if d < 2:
                px[x, y] = FOAM_HI
            elif d < 4 + (1 if x < 258 else 0):
                px[x, y] = FOAM_MID
            elif d < 7:
                px[x, y] = FOAM_SHADE
            else:
                px[x, y] = FOAM_SHADE if ((x + y * 3) % 7 < 3) else SEA_MID

    # Trailing V-wake foam ribbons streaming to right border
    for (x0, y0, length, col) in [
        (244, 139, 16, FOAM_MID),
        (270, 141, 24, FOAM_SHADE),
        (294, 143, 26, FOAM_MID),
        (278, 125, 20, FOAM_SHADE),
        (300, 123, 20, FOAM_MID),
        (286, 148, 34, FOAM_SHADE),
    ]:
        for k in range(length):
            if k % 6 != 4:
                put(px, x0 + k, y0 + int(k * 0.05), col)

    # Bow-wave spray droplets flying forward-up from the cutting leading edge
    for (sx, sy, vx, vy, count) in [
        (248, 125, -1.6, -2.1, 5),
        (253, 122, -0.9, -2.5, 4),
        (242, 129, -1.8, -1.3, 4),
    ]:
        for i in range(count):
            t = i * 0.9
            put(px, sx + vx * t, sy + vy * t + 0.25 * t * t, FOAM_HI if i < 2 else FOAM_MID)

    # Rain streaks in front of fin locking it into storm-night.png
    for (rx, ry, rlen) in [(277, 89, 5), (291, 102, 4), (262, 114, 4)]:
        for k in range(rlen):
            put(px, rx - k // 3, ry + k, FOAM_HI if k < 2 else FOAM_MID)

    # 5. RESTORE FOREGROUND FISHING LINE & BOBBER FROM storm-night.png ON TOP OF BOW WAVE
    #    Because the float (y=145) is closer to the camera than the fin (y=132), the taut line
    #    from Satria's rod down to the bobber passes cleanly IN FRONT of the curling bow wave!
    for y in range(118, 147):
        for x in range(224, 266):
            r, g, b = spx[x, y]
            # Exact fishing line path from (224,118) curving down to bobber top (262,143)
            line_y_est = 118.0 + (x - 224.0) * 0.65 + 2.0 * math.sin((x - 224.0) / 38.0 * math.pi)
            if abs(y - line_y_est) <= 3.5 and r > 232 and g > 228 and b > 218:
                px[x, y] = (r, g, b, 255)

    return art


# =============================================================================
# BEAT 2: neon-breath.png (base: cloudy-night.png)
# Rain stopped, glassy mirror-still sea repainted cleanly to horizon & HUD pill,
# guttering lantern drawn in crisp art pixels (ZERO screen-res circle!),
# float pulled straight under, colossal shadow gliding beneath the jetty.
# =============================================================================
def build_cloudy_foreground_mask(small_rgb):
    """Exact mask of foreground sprites in cloudy-night.png that must stay 100% intact."""
    spx = small_rgb.load()
    fg = Image.new("1", (W, H), 0)
    fp = fg.load()

    def is_sea_like(r, g, b):
        if b > r + 18 and b > g + 8:
            return True
        if r > 220 and g > 220 and b > 210:
            return True
        if b > 200 and g > 190 and r > 170:
            return True
        if b >= r - 2 and b > 130 and g > 120 and r < 200:
            return True
        return False

    for y in range(H):
        for x in range(W):
            # Everything above the horizon waterline (y < 73 across whole screen!)
            # Note: small coastal splash rocks right beside lighthouse headland x=104..119, y=71..72 stay above y=73.
            if y < 73:
                fp[x, y] = 1
                continue
            # Solid jetty deck (x=0..198, y=120..124)
            if x <= 198 and 120 <= y <= 124:
                fp[x, y] = 1
                continue
            # Wooden lantern post (x=191..197, y=88..124)
            if 191 <= x <= 197 and 88 <= y <= 124:
                fp[x, y] = 1
                continue
            # Jetty pilings extending cleanly down to y=133
            if 124 <= y <= 133:
                for (px0, px1) in [(16, 20), (38, 41), (47, 49), (60, 63),
                                   (80, 86), (103, 108), (126, 129),
                                   (148, 151), (170, 173), (191, 196)]:
                    if px0 <= x <= px1:
                        fp[x, y] = 1
                        break
                if fp[x, y]:
                    continue

            r, g, b = spx[x, y]

            # Moored boat + sail + mast + ropes + left jetty posts (x=0..93, y=96..158)
            if x <= 93 and 96 <= y <= 158:
                if 7 <= x <= 89 and 138 <= y <= 156:
                    fp[x, y] = 1
                    continue
                # Exclude lone dark storm speck at (23..26, 95..98)
                if 20 <= x <= 28 and 94 <= y <= 100:
                    continue
                # Preserve boat gunwale, mast, sail, ropes, crate on boat, posts
                if not is_sea_like(r, g, b):
                    # Exclude dark grey-blue choppy ripples in open gap between deck & boat
                    if not (125 <= y <= 136 and abs(r - g) < 16 and b > r and r < 115):
                        fp[x, y] = 1
                        continue

            # Arlo + rod + Arlo's vertical line + fish crate + Satria + Satria's rod
            if 94 <= x <= 199 and 86 <= y <= 123:
                if not is_sea_like(r, g, b):
                    fp[x, y] = 1
                    continue
                # Arlo's eye whites (only bright white pixels right inside Arlo's face!)
                if 116 <= x <= 124 and 100 <= y <= 108 and r > 225 and g > 225 and b > 215:
                    fp[x, y] = 1
                    continue
                # Arlo's crisp vertical fishing line (x=134..136, y=97..120)
                if 134 <= x <= 136 and 97 <= y <= 120 and r > 200 and g > 200:
                    fp[x, y] = 1
                    continue
                # Satria's bright white cap glint & eye (strictly bright pixels, never blue sea!)
                if 174 <= x <= 185 and 99 <= y <= 108 and r > 210 and g > 210 and b > 190:
                    fp[x, y] = 1
                    continue
                # Crate top pale lid highlights (strictly bright warm/grey pixels inside crate x=138..151)
                if 138 <= x <= 151 and 108 <= y <= 112 and r > 175 and g > 175:
                    fp[x, y] = 1
                    continue
                # Satria's rod tip extending past the post (x=196..204, y=102..108)
                if 196 <= x <= 204 and 102 <= y <= 108 and r > 170 and b < 165:
                    fp[x, y] = 1
                    continue

    return fg


def render_breath(cloudy_base):
    small = downsample_base(cloudy_base)
    fg = build_cloudy_foreground_mask(small)
    fgp = fg.load()

    art = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    px = art.load()

    # 1. REPAINT ENTIRE SEA GLASSY STILL (from horizon y=73 all the way down to y=179;
    #    exact HUD pill is restored cleanly at 1920x1080 in save_composite!)
    for y in range(73, H):
        for x in range(W):
            if fgp[x, y]:
                continue
            if y < 82:
                c = SEA_HORIZ
            elif y < 96:
                c = SEA_CALM_1
            elif y < 116:
                c = SEA_CALM_2
            elif y < 140:
                c = SEA_CALM_3
            else:
                c = SEA_CALM_4
            px[x, y] = c

    # 2. DEAD-STILL MIRROR REFLECTIONS (hills, distant island, lighthouse, boat hull, pilings)
    # Distant dark hill reflection left (x=0..114, y=73..90)
    for y in range(73, 91):
        for x in range(0, 114):
            if not fgp[x, y] and y < 79 + int(5.5 * math.sin(x * 0.045)):
                if not (95 <= x <= 100):
                    px[x, y] = (64, 73, 126, 255)
    # Subtle reflection of distant center island (x=140..215, y=73..81)
    for y in range(73, 81):
        for x in range(140, 215):
            if not fgp[x, y] and y < 76 + int(3.5 * math.sin((x - 140) * 0.042)):
                px[x, y] = (74, 84, 140, 255)
    # Crisp still lighthouse reflection (x=95..100, y=74..102)
    for y in range(74, 102):
        for x in range(95, 101):
            if not fgp[x, y]:
                band = (y - 74) // 5
                px[x, y] = (118, 76, 98, 255) if band % 2 == 0 else (128, 136, 182, 255)

    # Glassy reflection of moored green boat beneath hull (x=7..90, y=158..179)
    for y in range(158, H):
        for x in range(7, 90):
            if not fgp[x, y]:
                if y < 165:
                    px[x, y] = (46, 90, 106, 255)
                elif y < 172:
                    px[x, y] = (42, 76, 102, 255)
                else:
                    px[x, y] = (39, 60, 98, 255)

    # Calm mirrored vertical piling reflections
    for (px0, px1) in [(104, 107), (126, 129), (148, 151), (170, 173), (192, 195)]:
        for y in range(134, 152):
            for x in range(px0, px1 + 1):
                if not fgp[x, y]:
                    px[x, y] = (43, 47, 90, 255) if y < 144 else (39, 47, 94, 255)

    # Very sparse, dead-flat horizontal mirror sheens (1px thin)
    for (sx, sy, sw) in [
        (16, 86, 24), (132, 82, 34), (218, 84, 44), (274, 89, 30),
        (114, 96, 26), (242, 101, 38), (286, 110, 24),
        (158, 109, 20), (222, 116, 28), (274, 124, 34),
        (12, 168, 22), (276, 166, 28), (292, 174, 20),
    ]:
        for dx in range(sw):
            xi = sx + dx
            if 0 <= xi < W and not fgp[xi, sy]:
                px[xi, sy] = SEA_SHEEN if sy < 105 else SEA_CALM_1

    # 3. COLOSSAL SUBMERGED MEGALODON SHADOW GLIDING DIRECTLY UNDER THE JETTY!
    #    Smooth, unmistakable torpedo-shaped predator silhouette viewed just beneath glassy water:
    #    snout passing under Arlo & Satria's pilings, broad head & shoulders, huge swept pectorals,
    #    immense trunk extending past the right border (the frame cannot hold it!).
    sh_body = catmull_rom([
        (110, 146),   # colossal snout passing beneath jetty pilings!
        (126, 136),
        (156, 128),
        (206, 124),
        (268, 122),
        (326, 121),
        (326, 177),
        (268, 176),
        (202, 170),
        (152, 161),
        (122, 154),
        (110, 149),
    ], steps=14)
    # Smooth swept far-side pectoral fin flaring gracefully up-right behind the lantern post
    sh_pec_top = catmull_rom([
        (184, 128),
        (202, 118),
        (224, 109),
        (246, 106),
        (252, 108),
        (242, 118),
        (232, 128),
    ], steps=12)
    # Smooth swept near-side pectoral fin flaring down-right into foreground depths
    sh_pec_bot = catmull_rom([
        (198, 160),
        (228, 171),
        (268, 179),
        (286, 178),
        (268, 164),
        (252, 156),
    ], steps=12)

    sh_m = make_mask(sh_body)
    sh_pt = make_mask(sh_pec_top)
    sh_pb = make_mask(sh_pec_bot)
    sbp, spt, spb = sh_m.load(), sh_pt.load(), sh_pb.load()

    for y in range(104, H):
        for x in range(106, W):
            if fgp[x, y]:
                continue
            in_body = sbp[x, y]
            in_pec = spt[x, y] or spb[x, y]
            if not (in_body or in_pec):
                continue
            spine_y = 147.0 + (x - 110.0) * 0.015
            dy_spine = abs(y - spine_y)
            if in_body:
                if dy_spine < 11.5 and x > 136:
                    c = SUB_CORE
                elif dy_spine < 19.5 and x > 120:
                    c = SUB_DARK
                else:
                    c = SUB_EDGE
            else:
                c = SUB_DARK if (115 <= y <= 169) else SUB_EDGE
            px[x, y] = c

    # Calm mirror surface sheen lines passing OVER the submerged shadow so it clearly sits underwater
    for (sx, sy, sw) in [
        (134, 138, 22), (186, 133, 30), (248, 130, 38),
        (164, 151, 26), (222, 148, 34), (274, 154, 30),
        (268, 165, 24),
    ]:
        for dx in range(sw):
            xi = sx + dx
            if 0 <= xi < W and not fgp[xi, sy]:
                px[xi, sy] = SEA_CALM_3 if sy > 138 else SEA_CALM_2

    # 4. LANTERN GUTTERING DRAWN STRICTLY IN ART PIXELS (NEVER A SCREEN-RES CIRCLE!)
    for y in range(95, 108):
        put(px, 196, y, (148, 136, 118, 255))
        put(px, 197, y, (72, 60, 58, 255))
    # Iron bracket & hanging ring
    for x in range(198, 206):
        put(px, x, 92, LANTERN_CAP)
        put(px, x, 93, LANTERN_METAL)
    put(px, 204, 94, LANTERN_METAL)
    # Lantern cap & base (dimmed metal)
    for x in range(202, 207):
        put(px, x, 95, LANTERN_METAL)
        put(px, x, 96, LANTERN_CAP if 203 <= x <= 205 else LANTERN_METAL)
        put(px, x, 97, LANTERN_METAL)
        put(px, x, 103, LANTERN_METAL)
        put(px, x, 104, INK)
    # Tiny crisp art-pixel wisp of guttering smoke rising just off the cap
    put(px, 204, 91, SMOKE_COL)
    put(px, 205, 90, SMOKE_COL)
    # Glass chamber & vertical bars
    for y in range(98, 103):
        put(px, 202, y, LANTERN_METAL)
        put(px, 206, y, LANTERN_METAL)
        for x in range(203, 206):
            put(px, x, y, GLASS_DIM)
    # Shrunken sputtering flame leaning slightly right inside the lower glass
    put(px, 205, 99,  EMBER_DARK)
    put(px, 204, 100, EMBER_MID)
    put(px, 205, 100, EMBER_MID)
    put(px, 204, 101, EMBER_CORE)
    put(px, 205, 101, EMBER_MID)
    put(px, 204, 102, EMBER_DARK)
    put(px, 203, 102, EMBER_DARK)
    # Crisp 1px stepped art-pixel ember halo ONLY right next to glass (NO circle!)
    for (hx, hy, hc) in [
        (201, 100, EMBER_HALO_2), (201, 101, EMBER_HALO_1), (201, 102, EMBER_HALO_2),
        (207, 100, EMBER_HALO_2), (207, 101, EMBER_HALO_1), (207, 102, EMBER_HALO_2),
    ]:
        if not fgp[hx, hy]:
            put(px, hx, hy, hc)

    # Dwindling faint amber reflection in glassy water beneath lantern
    for (ry, rw, col) in [
        (134, 3, EMBER_MID), (137, 3, EMBER_DARK),
        (140, 3, (132, 92, 74, 255)), (144, 1, (98, 76, 80, 255)),
    ]:
        for dx in range(-rw // 2, rw // 2 + 1):
            xi = 204 + dx
            if not fgp[xi, ry]:
                put(px, xi, ry, col)

    # Restore Satria's rod tip cleanly beneath lantern
    for (rx, ry, rc) in [
        (197, 107, (196, 152, 98, 255)),
        (198, 106, (196, 152, 98, 255)),
        (199, 105, (212, 166, 108, 255)),
        (200, 105, (184, 138, 88, 255)),
        (201, 104, (212, 166, 108, 255)),
        (202, 104, (212, 166, 108, 255)),
        (203, 103, (224, 178, 116, 255)),
        (204, 103, (224, 178, 116, 255)),
        (205, 102, (236, 194, 128, 255)),
    ]:
        put(px, rx, ry, rc)

    # 5. FLOAT PULLED STRAIGHT UNDER!
    plunge_x, plunge_y = 244, 146
    draw_line(px, 205, 102, plunge_x, plunge_y, LINE_COL)

    # Faint submerged red/white ghost of the float JUST dragged straight beneath the glassy surface
    put(px, plunge_x, plunge_y + 2, (134, 62, 82, 255))
    put(px, plunge_x + 1, plunge_y + 2, (134, 62, 82, 255))
    put(px, plunge_x, plunge_y + 3, (124, 134, 172, 255))
    put(px, plunge_x + 1, plunge_y + 3, (124, 134, 172, 255))

    # Crisp concentric elliptical plunge ripples on the dead-calm sea
    def draw_ripple(cx, cy, rx, ry, col_bright, col_dim):
        steps = max(56, int(rx * 10))
        for i in range(steps):
            a = 2.0 * math.pi * i / steps
            x = int(round(cx + math.cos(a) * rx))
            y = int(round(cy + math.sin(a) * ry))
            if 0 <= x < W and 0 <= y < H and not fgp[x, y]:
                px[x, y] = col_bright if math.sin(a) > 0.1 else col_dim

    for dx in (-2, -1, 0, 1, 2):
        put(px, plunge_x + dx, plunge_y, FOAM_HI if abs(dx) <= 1 else FOAM_MID)
    put(px, plunge_x, plunge_y - 1, FOAM_HI)
    put(px, plunge_x - 1, plunge_y - 2, FOAM_MID)
    put(px, plunge_x + 2, plunge_y - 2, FOAM_MID)
    put(px, plunge_x, plunge_y + 1, FOAM_MID)
    draw_ripple(plunge_x, plunge_y, 7.5, 2.8, FOAM_HI, FOAM_MID)
    draw_ripple(plunge_x, plunge_y, 14.5, 5.2, FOAM_MID, FOAM_SHADE)
    draw_ripple(plunge_x, plunge_y, 22.0, 7.6, FOAM_SHADE, SEA_SHEEN)

    return art


# =============================================================================
# BEAT 3 & 4: neon-gaze.png and neon-gaze-lid.png (Full 320x180 close-up)
# Only the colossal ancient eye fills the frame: off-centre under a massive
# overhanging brow ridge, smooth continuous sculptural skin folds (zero gaps,
# zero dithering!), an iconic diagonal battle scar, a haunting reflection of
# Arlo's lantern + jetty + TWO TINY ANTS inside the dark eye for scale,
# and (in neon-gaze-lid.png) the pale opalescent nictitating membrane rolling
# obliquely up from the lower-front corner halfway across the eye!
# =============================================================================
def render_gaze(membrane_progress=0.0):
    art = Image.new("RGBA", (W, H), SKIN_MID)
    px = art.load()

    # Off-centre eye center (shifted right & slightly down under heavy angled brow)
    ecx, ecy = 186.0, 98.0

    # 1. CONTINUOUS SCULPTURAL MEGALODON HEAD SKIN — SMOOTH FLAT COLOUR BANDS!
    #    No rectangular discontinuities, no isolated blobs, no dithering.
    def brow_crest_y(x):
        return 32.0 + (x - 40.0) * 0.15 + 10.0 * math.sin((x - 95.0) * 0.016)

    def brow_lip_y(x):
        # Smooth overhanging supraorbital lip hugging the top of the eye socket
        return 56.0 + (x - 90.0) * 0.11 + 6.0 * math.sin((x - 135.0) * 0.022)

    for y in range(H):
        for x in range(W):
            br_y = brow_crest_y(x)
            lip_y = brow_lip_y(x)

            # Tilted orbital distance from giant eye center
            dx = x - ecx
            dy = y - ecy
            u = (dx * 0.985 + dy * 0.17) / 56.0
            v = (-dx * 0.17 + dy * 0.985) / 38.0
            r_eye = math.hypot(u, v)

            # Smooth global wrapping curvature (cool storm moonlight from upper-left,
            # massive cranium curving dark toward far right & bottom-right)
            right_wrap = max(0.0, (x - 175.0) * 0.16) + 0.00075 * max(0.0, x - 150.0) ** 2
            top_slope  = max(0.0, (br_y - y - 10.0) * 0.42)

            # Smooth blend weight between brow plane (above lip) and cheek/socket plane (below lip)
            t_below = 1.0 / (1.0 + math.exp(-(y - lip_y) * 0.35))

            # Brow crest lighting: bright storm-lit crown along brow_crest_y, darkening smoothly under lip
            val_brow = 2.0 + abs(y - br_y) * 0.58 + top_slope + right_wrap * 0.65
            # Deep shadow tuck directly beneath the brow overhang lip
            under_tuck = math.exp(-((y - (lip_y + 2.0)) / 7.5) ** 2) * 16.0 * math.exp(-((x - 180.0) / 115.0) ** 2)

            # Cheek & orbital plane: deep concave socket shadow around eye + broad sculpted cheek plane
            cheek_bulge = math.exp(-(((x - 108.0) / 108.0) ** 2 + ((y - 144.0) / 46.0) ** 2)) * 7.8
            socket_pit  = max(0.0, 1.48 - r_eye) * 20.0
            val_cheek = 14.5 + right_wrap * 0.85 + max(0.0, (y - 125.0) * 0.11) + socket_pit - cheek_bulge

            val = val_brow * (1.0 - t_below) + val_cheek * t_below + under_tuck

            if val < 5.2:
                c = SKIN_HI
            elif val < 13.5:
                c = SKIN_LIGHT
            elif val < 22.8:
                c = SKIN_MID
            elif val < 32.5:
                c = SKIN_DARK
            else:
                c = SKIN_DEEP

            px[x, y] = c

    # Subtle curved warm lantern rim-light kissing ONLY the bottom-left cheek fold facing Arlo's lamp
    # (delicate wet bounce rim along the corner — never a big flat yellow wedge!)
    lamp_rim = catmull_rom([(-8, 146), (18, 154), (48, 166), (72, 184)], steps=12)
    lm = make_mask([(-8, 184)] + lamp_rim + [(72, 184)])
    lmp = lm.load()
    lamp_inner = catmull_rom([(-8, 158), (14, 164), (36, 174), (48, 184)], steps=12)
    lmi = make_mask([(-8, 184)] + lamp_inner + [(48, 184)])
    lmip = lmi.load()
    for y in range(144, H):
        for x in range(0, 78):
            if lmip[x, y]:
                px[x, y] = LAMP_WARM if (x + (H - y) < 34) else BELLY_MID
            elif lmp[x, y]:
                px[x, y] = BELLY_SHADE if px[x, y] in (SKIN_MID, SKIN_DARK) else BELLY_MID

    # 2. SMOOTH CONTINUOUS SCULPTURAL SKIN FOLDS (zero dotted lines! Built with smooth filled ribbons!)
    #    Heavy brow furrow, thick overhanging supraorbital fold, deep under-eye pouch,
    #    cheek musculature crease, and radial orbital wrinkles.
    # Heavy upper brow furrow sweeping above the eye
    draw_ribbon_fold(
        px,
        [(46, 36), (112, 34), (178, 39), (242, 50), (298, 65)],
        toward_pt=(186, 120),
        w_top=2.2, w_mid=2.2, w_bot=2.5,
        col_top=SKIN_HI, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
    )
    # Massive overhanging lid ledge directly above the eye socket
    draw_ribbon_fold(
        px,
        [(102, 58), (146, 51), (194, 52), (240, 62), (268, 76)],
        toward_pt=(186, 120),
        w_top=3.0, w_mid=3.2, w_bot=3.0,
        col_top=SKIN_LIGHT, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
    )
    # Crisp thin dark crease inside the deepest overhang lip above the eye
    ov_curve = catmull_rom([(124, 55), (168, 52), (214, 56), (250, 67)], steps=14)
    draw_continuous_curve(px, ov_curve, INK)

    # Heavy under-eye orbital pouch fold cradling the bottom of the eye socket
    draw_ribbon_fold(
        px,
        [(114, 133), (156, 144), (202, 144), (242, 134), (268, 119)],
        toward_pt=(186, 80),
        w_top=2.6, w_mid=2.2, w_bot=2.6,
        col_top=SKIN_DARK, col_mid=SKIN_DEEP, col_bot=SKIN_LIGHT,
    )
    # Broad lower cheek musculature fold sweeping from under-eye down-left
    draw_ribbon_fold(
        px,
        [(62, 148), (116, 160), (176, 165), (236, 157)],
        toward_pt=(186, 80),
        w_top=2.0, w_mid=2.0, w_bot=2.2,
        col_top=SKIN_DARK, col_mid=SKIN_DEEP, col_bot=SKIN_MID,
    )
    # Front snout-side orbital tension fold sweeping left off-frame
    draw_ribbon_fold(
        px,
        [(122, 97), (88, 102), (52, 112), (14, 125)],
        toward_pt=(120, 180),
        w_top=1.8, w_mid=1.8, w_bot=2.0,
        col_top=SKIN_LIGHT, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
    )
    # Rear eye-corner tension creases sweeping back toward gills
    draw_ribbon_fold(
        px,
        [(246, 93), (274, 92), (304, 96)],
        toward_pt=(275, 160),
        w_top=1.6, w_mid=1.8, w_bot=1.8,
        col_top=SKIN_MID, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
    )
    draw_ribbon_fold(
        px,
        [(244, 108), (274, 114), (306, 124)],
        toward_pt=(275, 175),
        w_top=1.6, w_mid=1.8, w_bot=1.8,
        col_top=SKIN_MID, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
    )

    # 3. ICONIC CONTINUOUS ANCIENT BATTLE SCARS (raised pale ridge + deep shadowed cleft)
    #    Primary diagonal battle gouge slashing from upper-left brow down toward the front eye corner!
    draw_ribbon_fold(
        px,
        [(14, 10), (46, 26), (78, 42), (105, 59), (124, 73)],
        toward_pt=(40, 120),
        w_top=2.4, w_mid=2.2, w_bot=1.8,
        col_top=SKIN_HI, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
    )
    # Clean continuous pale highlight along top rim and dark cleft along bottom edge
    sc1 = catmull_rom([(22, 14), (54, 30), (84, 46), (112, 64)], steps=16)
    draw_continuous_curve(px, [(x, y - 1) for x, y in sc1], SKIN_HI)
    draw_continuous_curve(px, [(x, y + 1) for x, y in sc1], SKIN_DEEP)

    # Shorter parallel companion scar just below it
    draw_ribbon_fold(
        px,
        [(26, 28), (56, 43), (85, 59), (108, 73)],
        toward_pt=(40, 130),
        w_top=1.8, w_mid=1.6, w_bot=1.5,
        col_top=SKIN_LIGHT, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
    )
    # Old scar notch on lower-right cheek
    draw_ribbon_fold(
        px,
        [(252, 135), (276, 145), (304, 154)],
        toward_pt=(250, 180),
        w_top=1.8, w_mid=1.6, w_bot=1.4,
        col_top=SKIN_LIGHT, col_mid=SKIN_DEEP, col_bot=SKIN_DARK,
    )

    # 4. COLOSSAL ORBITAL SOCKET & DARK GLOSSY EYE
    eye_outer_pts = catmull_rom([
        (130, 101),   # front (left) tear-duct corner — nictitating membrane emerges here!
        (141,  79),
        (166,  66),
        (196,  64),   # slightly hooded under heavy overhanging brow
        (225,  74),
        (241,  93),   # rear (right) orbital corner
        (233, 115),
        (208, 129),
        (175, 131),
        (146, 121),
        (130, 101),
    ], steps=14)
    eye_m = make_mask(eye_outer_pts)
    ep = eye_m.load()

    # Thick sculpted dark eyelid rim wrapping the colossal eyeball
    for y in range(56, 142):
        for x in range(120, 252):
            if ep[x, y]:
                continue
            min_d2 = 99
            for dy in range(-5, 6):
                for dx in range(-5, 6):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < W and 0 <= ny < H and ep[nx, ny]:
                        d2 = dx * dx + dy * dy
                        if d2 < min_d2:
                            min_d2 = d2
            if min_d2 <= 4:
                px[x, y] = INK
            elif min_d2 <= 22:
                if y < ecy - 8:
                    px[x, y] = SKIN_DEEP
                elif y > ecy + 19 and 140 <= x <= 222:
                    # Wet lower eyelid rim catches soft pale storm light!
                    px[x, y] = SKIN_LIGHT if (min_d2 <= 10 and x < 194) else SKIN_MID
                else:
                    px[x, y] = SKIN_DEEP if min_d2 <= 10 else SKIN_DARK

    # Fill the colossal dark eyeball interior with smooth curved glossy depth (ZERO box corners!)
    for y in range(60, 136):
        for x in range(126, 246):
            if not ep[x, y]:
                continue
            dx = (x - ecx) / 55.0
            dy = (y - ecy) / 34.0
            r = math.hypot(dx, dy)
            if r > 0.85:
                c = EYE_RIM
            elif r > 0.68:
                c = EYE_DEPTH
            else:
                c = PUPIL

            # Smooth curved corneal storm-sky sheen hugging upper-left arc of the spherical eye
            # (purely smooth radial/angular crescent — NO rectangular cutoffs!)
            sky_d = math.hypot((dx + 0.14) / 0.72, (dy + 0.42) / 0.36)
            if sky_d < 0.82 and r < 0.86 and dy < -0.10:
                if sky_d < 0.46 and dy < -0.32:
                    c = EYE_GLOSS
                elif c == PUPIL or c == EYE_DEPTH:
                    c = EYE_RIM

            # Delicate wet tear-meniscus catchlight along bottom edge of cornea
            if dy > 0.74 and -0.45 < dx < 0.35 and ep[x, min(H - 1, y + 1)] and not ep[x, min(H - 1, y + 2)]:
                c = EYE_GLOSS

            px[x, y] = c

    # 5. TINY HAUNTING REFLECTION INSIDE THE DARK EYE FOR SCALE:
    #    Arlo's glowing lantern + curved wooden jetty + TWO TINY ANTS (Arlo & Satria)!
    def put_eye(x, y, c):
        xi, yi = int(round(x)), int(round(y))
        if 0 <= xi < W and 0 <= yi < H and ep[xi, yi]:
            px[xi, yi] = c

    # Soft dark-indigo reflected sea glow beneath the reflected jetty (blended organically, no hard oval!)
    for ry in range(98, 113):
        for rx in range(146, 190):
            if not ep[rx, ry]:
                continue
            d_sea = math.hypot((rx - 168.0) / 22.0, (ry - 102.0) / 9.5)
            if d_sea < 0.92 and px[rx, ry] == PUPIL:
                px[rx, ry] = (31, 29, 54, 255) if d_sea < 0.62 else EYE_DEPTH

    # Reflected curved wooden jetty deck (following spherical cornea distortion!)
    for rx in range(145, 181):
        cy = 99 + int(round(((rx - 164) / 18.0) ** 2 * 1.3))
        put_eye(rx, cy,     (154, 152, 174, 255))
        put_eye(rx, cy + 1, (102, 100, 126, 255))
    # Tiny reflected pilings dipping into dark reflected sea
    for p_x in (151, 161, 171, 179):
        cy = 101 + int(round(((p_x - 164) / 18.0) ** 2 * 1.3))
        put_eye(p_x, cy,     (88, 86, 116, 255))
        put_eye(p_x, cy + 1, (64, 64, 92, 255))
        put_eye(p_x, cy + 2, (46, 48, 76, 255))

    # Tiny reflected lantern post & iron bracket at x=179, y=88..99
    for ly in range(89, 100):
        put_eye(179, ly, (138, 134, 154, 255))
    put_eye(180, 90, (116, 112, 134, 255))
    put_eye(181, 90, (116, 112, 134, 255))

    # ARLO'S GLOWING LANTERN REFLECTION — soft stepped warm golden beacon at (181, 92..94)!
    for dy in range(-3, 4):
        for dx in range(-3, 4):
            d2 = dx * dx + dy * dy
            if 3 <= d2 <= 9:
                put_eye(181 + dx, 93 + dy, (108, 86, 78, 255) if d2 > 5 else (178, 144, 96, 255))
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            put_eye(181 + dx, 93 + dy, LAMP_WARM)
    put_eye(181, 92, LAMP_HI)       # razor-bright vertical lantern flame core!
    put_eye(181, 93, LAMP_HI)
    put_eye(181, 94, LAMP_HI)
    # Tiny shimmering vertical reflection of the lantern on the dark reflected sea
    for sy, sc in [(103, LAMP_WARM), (105, (164, 132, 90, 255)), (107, (108, 86, 76, 255))]:
        put_eye(181, sy, sc)

    # TWO TINY ANTS ON THE REFLECTED JETTY (for chilling monumental scale!):
    # Ant 1: Arlo (yellow hat, orange head, blue shirt, abdomen, legs) at x=156..158, y=93..98
    put_eye(157, 93, (232, 192, 106, 255))   # yellow hat
    put_eye(158, 93, (232, 192, 106, 255))
    put_eye(157, 94, (214, 102, 74, 255))    # orange ant head
    put_eye(158, 94, (214, 102, 74, 255))
    put_eye(157, 95, (80, 132, 180, 255))    # blue jacket
    put_eye(156, 96, (198, 94, 70, 255))     # orange abdomen
    put_eye(157, 96, (80, 132, 180, 255))
    put_eye(157, 97, (96, 130, 86, 255))     # green pants/legs
    put_eye(158, 97, (96, 130, 86, 255))

    # Ant 2: Satria (green cap, orange head, green backpack, sitting near lantern) at x=170..174, y=93..98
    put_eye(171, 93, (106, 194, 108, 255))   # green cap
    put_eye(172, 93, (106, 194, 108, 255))
    put_eye(171, 94, (220, 106, 76, 255))    # orange ant head
    put_eye(172, 94, (220, 106, 76, 255))
    put_eye(170, 95, (98, 186, 100, 255))    # green backpack
    put_eye(171, 95, (186, 90, 68, 255))     # body
    put_eye(172, 96, (132, 78, 70, 255))     # legs
    # Tiny rod glint reaching toward the lantern
    put_eye(174, 96, (192, 158, 110, 255))
    put_eye(176, 95, (192, 158, 110, 255))

    # Distant tiny lighthouse beam spark reflected in upper-left sky of cornea
    put_eye(152, 85, (216, 194, 162, 255))
    for dx in range(1, 5):
        put_eye(152 + dx, 85, (94, 90, 132, 255))

    # 6. NICTITATING MEMBRANE ROLLING OBLIQUELY UP FROM LOWER-FRONT (LOWER-LEFT) CORNER!
    #    Sweeps diagonally from lower-left toward upper-right with a convex curved leading edge
    #    wrapping over the spherical eyeball — at progress=0.41 it covers ~halfway across the eye,
    #    veiling the lower jetty & Arlo while Arlo's glowing golden lantern catchlight STILL peeks
    #    eerily right above the rolling translucent rose-lilac membrane edge!
    if membrane_progress > 0.0:
        nx_m, ny_m = 0.46, -0.888
        cut_base = -42.0 + membrane_progress * 80.0
        for y in range(60, 136):
            for x in range(126, 246):
                if not ep[x, y]:
                    continue
                proj = (x - ecx) * nx_m + (y - ecy) * ny_m
                tang = (x - ecx) * (-ny_m) + (y - ecy) * nx_m
                # Sculpted organic convex curve wrapping around the curved cornea
                bow = 6.8 * math.cos(max(-1.45, min(1.45, tang / 44.0)))
                edge_dist = (cut_base + bow) - proj  # >0 = covered by pale rolling membrane

                if edge_dist >= 0.0:
                    if edge_dist < 1.5:
                        px[x, y] = EYE_RIM
                    elif edge_dist < 4.2:
                        px[x, y] = MEM_RIM
                    elif edge_dist < 15.0:
                        px[x, y] = MEM_LIGHT
                    elif edge_dist < 30.0:
                        px[x, y] = MEM_MID
                    else:
                        px[x, y] = MEM_SHADOW
                elif edge_dist > -2.2:
                    if px[x, y] not in (LAMP_HI, LAMP_WARM):
                        px[x, y] = PUPIL

    # 7. WET SEA-WATER RUNNELS dripping down the freshly risen ancient brow & cheek
    for (rx, ry, rlen, warm) in [
        (78,  18, 15, False),
        (134, 16, 12, False),
        (220, 22, 14, False),
        (276, 46, 17, False),
        (56,  86, 14, False),
        (258, 126, 14, False),
    ]:
        for k in range(rlen):
            yi = ry + k
            if 0 <= yi < H and not ep[rx, yi]:
                put(px, rx, yi, SKIN_HI if k < 4 else SKIN_LIGHT)
                if k == rlen - 1:
                    put(px, rx, yi + 1, SKIN_HI)

    return art


# =============================================================================
# BEAT 5: neon-leave.png (base: cloudy-night.png)
# Leaving: wide boiling swirling wake where the colossal head vanished, huge
# submerged mass gliding deep right, unmistakable CRESCENT (lunate) megalodon
# caudal tail upper lobe sweeping high far right with subterminal notch and
# deep sweeping concave crescent fork slipping under, and Father's brass hook
# completely FREE on the released line gleaming in the lantern light!
# =============================================================================
def render_leave(cloudy_base):
    small = downsample_base(cloudy_base)
    fg = build_cloudy_foreground_mask(small)
    fgp = fg.load()
    spx = small.load()

    art = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    px = art.load()

    # 1. COMPLETELY ERASE OLD FISHING LINE & BOBBER FROM cloudy-night.png!
    #    Trace the exact old line path (206, 102) -> (262, 145) + bobber (255..269, 141..152)
    #    and paint clean matched night-sea pixels over every single pixel of it (zero double line!).
    old_line_pts = [
        (206, 102), (212, 107), (218, 113), (226, 120),
        (236, 128), (248, 135), (262, 141),
    ]
    old_curve = catmull_rom(old_line_pts, steps=10)
    erase_mask = Image.new("1", (W, H), 0)
    ed = ImageDraw.Draw(erase_mask)
    for i in range(len(old_curve) - 1):
        ed.line([old_curve[i], old_curve[i + 1]], fill=1, width=4)
    ed.ellipse((254, 140, 270, 152), fill=1)
    emp = erase_mask.load()

    for y in range(100, 154):
        for x in range(206, 272):
            if not emp[x, y] or fgp[x, y] or in_hud_bar(x, y):
                continue
            r, g, b = spx[x, y]
            # Erase bright white line, red/white bobber, cyan bobber ring, and near-lantern line pixels
            is_old = (
                (r > 180 and g > 175 and b > 175) or
                (r > 155 and g < 120 and b < 125) or
                (g > 195 and b > 205 and x >= 254 and y >= 141) or
                (206 <= x <= 214 and 101 <= y <= 111 and r > 155 and g > 155 and b > 170)
            )
            if is_old:
                # Near the lantern halo (x <= 215, y <= 112), sample 3px directly right to match bloom smoothly!
                if x <= 215 and y <= 112:
                    sx_s, sy_s = min(W - 1, x + 3), max(92, y - 2)
                else:
                    sx_s, sy_s = min(W - 1, x + 7), max(84, y - 5)
                sr, sg, sb = spx[sx_s, sy_s]
                if sr > 185 or (sr > 155 and sg < 120):
                    px[x, y] = SEA_CALM_2 if y < 124 else SEA_DARK
                else:
                    px[x, y] = (sr, sg, sb, 255)

    # 2. COLOSSAL SUBMERGED BODY GLIDING AWAY INTO THE DEEP RIGHT SEA
    sub_mass = catmull_rom([
        (206, 140),
        (224, 132),
        (256, 128),
        (292, 127),
        (326, 126),
        (326, 176),
        (274, 174),
        (258, 163),
        (224, 159),
        (208, 151),
    ], steps=10)
    sub_m = make_mask(sub_mass)
    sp = sub_m.load()
    for y in range(126, H):
        for x in range(204, W):
            if in_hud_bar(x, y) or not sp[x, y]:
                continue
            if y % 4 == 0 and ((x // 4 + y) % 3 == 0):
                px[x, y] = SEA_MID
            elif y % 2 == 0 and x < 258:
                px[x, y] = SEA_DARK
            elif x > 266 and 136 < y < 164:
                px[x, y] = SUB_CORE
            else:
                px[x, y] = SUB_DARK

    # 3. UNMISTAKABLE COLOSSAL CRESCENT (LUNATE) MEGALODON CAUDAL TAIL UPPER LOBE
    #    SWEEPING HIGH ABOVE THE SURFACE FAR RIGHT AS IT SLIPS UNDER!
    #    - Sweeping scythe-curved leading edge leaning dynamically right-and-up from peduncle (260, 134)
    #      to soaring lunate tip at (310, 20)!
    #    - Iconic shark SUBTERMINAL NOTCH just below the tip at (304, 38) -> (309, 43).
    #    - DEEP CONCAVE CRESCENT INNER ARC scooping strongly inward to (291, 84) and then
    #      flaring BACK OUT toward the right border (320, 118) — showing the unmistakable
    #      caudal tail fork where the lower crescent lobe is slipping beneath the foam!
    tail_lead = catmull_rom([
        (260, 136),   # thick muscular caudal peduncle emerging from boiling wake
        (265, 117),
        (271,  95),
        (279,  71),
        (289,  48),
        (300,  29),
        (309,  19),   # soaring crescent upper-lobe apex!
        (314,  21),   # sharp tapered tail tip
    ], steps=14)

    tail_subterm = [
        (314,  21),
        (311,  29),
        (307,  36),
        (303,  38),   # classic lamnid/megalodon subterminal notch!
        (308,  43),   # subterminal lobe flare
    ]

    # Deep sweeping concave crescent inner margin + caudal fork flaring back out at right!
    tail_trail = catmull_rom([
        (308,  43),
        (301,  59),
        (294,  76),
        (291,  93),   # deepest inward sweep of the crescent lunate fork!
        (298, 108),   # caudal fork turning back outward toward the submerged lower lobe!
        (313, 118),   # upper edge of the lower crescent lobe slipping beneath the foam!
        (322, 124),
    ], steps=14)

    tail_poly = tail_lead + tail_subterm + tail_trail + [(322, 140), (258, 140)]
    tail_m = make_mask(tail_poly)
    tp = tail_m.load()

    def tail_wl(x):
        return 131.5 + 2.2 * math.sin((x - 258) * 0.14)

    t_left, t_right = {}, {}
    for y in range(17, 140):
        for x in range(256, W):
            if tp[x, y]:
                if y not in t_left:
                    t_left[y] = x
                t_right[y] = x

    for y in range(17, 138):
        for x in range(256, W):
            if not tp[x, y] or y > tail_wl(x) + 3:
                continue
            lx = t_left.get(y, x)
            rx = t_right.get(y, x)
            w = max(1.0, rx - lx)
            frac = (x - lx) / w
            dist_l = x - lx

            # Sculpted curved caudal blade shading (cool top-left storm light, dark trailing crescent)
            if dist_l <= 1.3 and y < 126:
                c = LAMP_WARM if (y > 98 and x < 274) else SKIN_HI
            elif dist_l <= 4.5 and frac < 0.36:
                c = SKIN_LIGHT
            elif frac < 0.56:
                c = SKIN_MID
            elif frac < 0.78:
                c = SKIN_DARK
            else:
                c = SKIN_DEEP

            # Countershaded ventral belly glimpse low on the muscular peduncle
            if y > 116 and dist_l < 6 and y < tail_wl(x):
                c = BELLY_MID if dist_l < 3 else BELLY_SHADE

            # Subtle deeper tone on the lower tail-fork flare curving down-right into the sea
            if y > 106 and x > 296:
                c = SKIN_DARK if x < 310 else SKIN_DEEP

            px[x, y] = c

    despeckle_mask(px, tp, {SKIN_DEEP, SKIN_DARK, SKIN_MID, SKIN_LIGHT, SKIN_HI}, passes=2)

    # Prominent curved lateral caudal keel ridge (signature great white / megalodon tail anatomy!)
    keel_pts = catmull_rom([(269, 131), (275, 113), (282, 93), (288, 76)], steps=14)
    draw_continuous_curve(px, keel_pts, SKIN_LIGHT, clip_mask=tp)
    draw_continuous_curve(px, [(x + 1, y) for x, y in keel_pts], SKIN_DEEP, clip_mask=tp)

    # Ancient healed battle scar across mid-tail blade
    t_scar = catmull_rom([(277, 82), (285, 78), (293, 75)], steps=10)
    draw_continuous_curve(px, t_scar, SKIN_LIGHT, clip_mask=tp)
    draw_continuous_curve(px, [(x, y + 1) for x, y in t_scar], SKIN_DEEP, clip_mask=tp)

    # Crisp 1px INK outline ONLY on outer air silhouette — STRICTLY NO INK ALONG WATERLINE!
    add_air_outline(px, tp, lambda x: tail_wl(x) - 1.5, x_min=254, x_max=W)

    # 4. WIDE BOILING SWIRLING WAKE WHERE THE HEAD JUST SANK + CHURNING FOAM AROUND TAIL!
    wake_top = catmull_rom([
        (206, 146),
        (214, 139),
        (226, 134),
        (242, 133),
        (256, 128),   # foaming cauldron swelling around the sinking tail peduncle
        (270, 127),
        (286, 130),
        (304, 126),
        (320, 127),
    ], steps=8)
    wake_bot = catmull_rom([
        (320, 155),
        (298, 156),
        (274, 155),
        (248, 157),
        (226, 154),
        (210, 151),
        (204, 148),
    ], steps=8)
    wm = make_mask(wake_top + wake_bot)
    wmp = wm.load()
    w_top = {}
    for x in range(202, W):
        for y in range(122, 159):
            if wmp[x, y]:
                w_top[x] = y
                break
    for y in range(122, 159):
        for x in range(202, W):
            if not wmp[x, y] or in_hud_bar(x, y):
                continue
            d = y - w_top.get(x, y)
            near_lamp = (x < 228 and d < 4)
            boil = int(2.5 * math.sin(x * 0.28 + y * 0.14))
            if d < 2:
                px[x, y] = LAMP_HI if near_lamp else FOAM_HI
            elif d < 5 + max(0, boil):
                px[x, y] = LAMP_WARM if (near_lamp and d == 2) else FOAM_MID
            elif d < 10 + boil:
                px[x, y] = FOAM_SHADE
            else:
                if (y % 2 == 0) and ((x + y * 5) % 8 < 3):
                    px[x, y] = FOAM_SHADE
                elif (y % 3 == 0) and ((x + y * 3) % 10 < 3):
                    px[x, y] = FOAM_MID
                else:
                    px[x, y] = SEA_MID

    # Churning boiling cauldron eddies & whitewater pockets where the massive head sank (x=218..272)
    for (fx, fy, fw) in [
        (222, 139, 8), (238, 136, 10), (252, 140, 9), (232, 146, 11),
        (249, 148, 10), (264, 132, 9), (284, 134, 9), (304, 131, 8),
        (274, 144, 10), (296, 146, 9),
    ]:
        for dx in range(-fw // 2, fw // 2 + 1):
            put(px, fx + dx, fy, FOAM_HI if abs(dx) < fw // 3 else FOAM_MID)
            if abs(dx) < fw // 2:
                put(px, fx + dx, fy + 1, FOAM_MID)

    # Expanding outer foam rings below boiling wake (safely clear of HUD bar!)
    for rx, ry, w_ring in [(214, 155, 16), (246, 159, 22), (284, 159, 22), (274, 166, 18), (304, 169, 16)]:
        if in_hud_bar(rx - w_ring // 2, ry):
            continue
        for dx in range(-w_ring // 2, w_ring // 2 + 1):
            if abs(dx) > w_ring // 2 - 2 or dx % 3 != 0:
                put(px, rx + dx, ry, FOAM_MID if abs(dx) < w_ring // 3 else FOAM_SHADE)

    # Curtains of sparkling water streaming off the slipping crescent tail lobe!
    for (sx, sy, vx, vy, count, warm) in [
        (312,  24,  0.9,  2.3, 6, False),
        (307,  44,  0.6,  2.6, 7, False),
        (294,  82,  0.3,  2.8, 6, False),
        (280,  62, -0.8,  2.4, 5, False),
        (259, 126, -1.6, -2.2, 6, False),
        (264, 122, -0.9, -2.6, 5, False),
        (226, 134, -1.2, -1.8, 4, True),
    ]:
        for i in range(count):
            t = i * 0.85
            col = (LAMP_HI if i < 2 else LAMP_WARM) if warm else (FOAM_HI if i < 3 else FOAM_MID)
            put(px, sx + vx * t, sy + vy * t + 0.25 * t * t, col)

    # 5. FATHER'S BRASS HOOK — COMPLETELY FREE ON THE RELEASED LINE IN THE LANTERN LIGHT!
    hook_x, hook_y = 231, 117
    for i in range(38):
        t = i / 37.0
        lx = 205.0 + (hook_x - 205.0) * t
        ly = 102.0 + (hook_y - 102.0) * t + math.sin(t * math.pi) * 6.5
        put(px, lx, ly, LINE_COL)

    draw_brass_hook(px, hook_x, hook_y)

    # Gleaming lantern glint on the free brass hook + 2 falling sea droplets
    put(px, hook_x - 2, hook_y + 2, LAMP_HI)
    put(px, hook_x - 1, hook_y + 8, FOAM_HI)
    put(px, hook_x - 1, hook_y + 12, FOAM_MID)

    return art


def save_composite(base_name, art, out_name, preserve_hud=False):
    if base_name is None:
        out = art.resize((W * 6, H * 6), Image.NEAREST).convert("RGB")
    else:
        base = Image.open(os.path.join(DIR, base_name)).convert("RGBA")
        orig_copy = base.copy() if preserve_hud else None
        up = art.resize((W * 6, H * 6), Image.NEAREST)
        base.alpha_composite(up)
        if preserve_hud:
            restore_hud_pill(base, orig_copy)
        out = base
    out_path = os.path.join(DIR, out_name)
    out.save(out_path)
    print("Saved:", out_path)
    return out


def main():
    storm = Image.open(os.path.join(DIR, "storm-night.png")).convert("RGBA")
    cloudy = Image.open(os.path.join(DIR, "cloudy-night.png")).convert("RGBA")

    # Beat 1: Torn Fin
    fin_art = render_fin(storm)
    fin_img = save_composite("storm-night.png", fin_art, "neon-fin.png", preserve_hud=True)

    # Beat 2: Held Breath
    breath_art = render_breath(cloudy)
    breath_img = save_composite("cloudy-night.png", breath_art, "neon-breath.png", preserve_hud=True)

    # Beat 3 & 4: Gaze (open + oblique nictitating membrane halfway across)
    gaze_art = render_gaze(membrane_progress=0.0)
    gaze_img = save_composite(None, gaze_art, "neon-gaze.png")

    gaze_lid_art = render_gaze(membrane_progress=0.41)
    gaze_lid_img = save_composite(None, gaze_lid_art, "neon-gaze-lid.png")

    # Beat 5: Leaving (crescent tail slipping under + boiling wake + free brass hook)
    leave_art = render_leave(cloudy)
    leave_img = save_composite("cloudy-night.png", leave_art, "neon-leave.png", preserve_hud=True)

    # Zoom crops for rigorous visual QA
    fin_img.crop((208 * 6, 72 * 6, 320 * 6, 168 * 6)).save(os.path.join(DIR, "z-neon-fin.png"))
    breath_img.crop((160 * 6, 84 * 6, 280 * 6, 176 * 6)).save(os.path.join(DIR, "z-neon-breath.png"))
    gaze_img.crop((118 * 6, 48 * 6, 252 * 6, 140 * 6)).save(os.path.join(DIR, "z-neon-gaze.png"))
    gaze_lid_img.crop((118 * 6, 48 * 6, 252 * 6, 140 * 6)).save(os.path.join(DIR, "z-neon-gaze-lid.png"))
    leave_img.crop((196 * 6, 14 * 6, 320 * 6, 166 * 6)).save(os.path.join(DIR, "z-neon-leave.png"))
    print("Saved zoom inspection crops.")


if __name__ == "__main__":
    main()
