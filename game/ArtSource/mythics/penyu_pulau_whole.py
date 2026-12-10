"""
Penyu Pulau whole: the same turtle as penyu_pulau.py, painted entire, beak to tail, for the moments it leaves the sea (the
breach when it is hooked, the dive when it goes). Its head and neck are the risen painter's own, posed by the same
parameters, so the two meet; behind them runs the rest of the turtle the risen frame never shows: the whole domed
carapace with its scutes and marginal skirt, the island on its crown with all its palms, the pale plastron under it, both
front flippers, both rear flippers and the tail. Sunlit from the upper right in the same bands, 1px ink outline. paint()
returns an RGBA canvas in turtle space (the risen frame's coordinates, carried on to the right and down) and its anchors.
"""
import math

import numpy as np
from PIL import Image
from scipy import ndimage

import penyu_pulau as P
from penyu_pulau import *  # noqa: F401,F403 - the risen painter's palette and helpers

WS, HS = 440, 200
SPINE_Y = 112.0  # the shell's long axis, in turtle space
PIVOT = (310.0, 112.0)  # the shell's middle
HOOK = (223, 97)

CARA_TOP = [(244, 112), (247, 108), (254, 99), (268, 89), (286, 82), (305, 79), (322, 80), (340, 84), (356, 92),
            (368, 102), (377, 113), (382, 122)]
CARA_RIM = [(244, 112), (249, 118), (258, 124), (271, 128), (287, 131), (305, 131), (322, 130), (340, 129), (356, 127),
            (370, 125), (382, 122)]
COSTAL = [
    [(251, 103), (266, 95), (276, 106), (273, 121), (257, 117), (248, 111)],
    [(267, 94), (288, 89), (299, 103), (296, 123), (274, 121), (277, 106)],
    [(289, 89), (313, 87), (324, 98), (324, 123), (297, 123), (300, 103)],
    [(313, 87), (336, 89), (348, 101), (347, 123), (324, 123), (324, 98)],
    [(336, 89), (355, 96), (368, 108), (370, 121), (347, 123), (348, 101)],
]
VERTEBRAL = [
    [(252, 101), (265, 91), (279, 86), (283, 90), (267, 94)],
    [(280, 86), (303, 82), (307, 87), (285, 89)],
    [(303, 82), (326, 83), (330, 88), (307, 87)],
    [(326, 83), (346, 88), (350, 94), (330, 88)],
]
FLIP_LEAD = [(258, 126), (245, 130), (231, 137), (217, 146), (207, 154)]
FLIP_TRAIL = [(207, 154), (214, 157), (231, 152), (250, 144), (267, 136), (277, 130)]
REAR_LEAD = [(350, 131), (362, 136), (375, 143), (388, 151), (395, 157)]
REAR_TRAIL = [(395, 157), (388, 159), (374, 153), (360, 146), (348, 139)]
PALMS = [  # (x, y, height, lean, coconuts, fronds): the risen three, then two more on the island's far end
    (278, 80, 11, -2, False, [(-4, -2, -7, 1, False), (-2, -3, -4, -3, True), (1, -4, 3, -3, True),
                              (4, -2, 7, 1, True), (-3, 0, -5, 3, False)]),
    (294, 76, 19, 3, True, [(-6, -3, -10, 2, False), (-4, -5, -7, -3, True), (0, -6, 2, -6, True),
                            (5, -5, 9, -2, True), (6, -1, 10, 3, True), (-4, 0, -8, 4, False)]),
    (308, 77, 14, 3, True, [(-5, -3, -8, 1, False), (-3, -4, -5, -3, True), (1, -5, 4, -4, True),
                            (5, -2, 8, 2, True), (-3, 0, -6, 3, False)]),
    (329, 80, 16, 4, True, [(-5, -3, -9, 1, False), (-3, -5, -6, -3, True), (1, -5, 3, -5, True),
                            (5, -3, 9, 0, True), (-4, 0, -7, 3, False)]),
    (345, 86, 9, 2, False, [(-4, -2, -6, 1, False), (-1, -3, -3, -3, True), (3, -3, 6, -1, True),
                            (-3, 0, -5, 2, False)]),
]
_FOAM = np.array([FOAM_HI, FOAM_MID, FOAM_SHADE, DRIP_HI, DRIP_MID])[:, :3].astype(int)


def _rot(p, piv, deg, w=1.0):
    a = math.radians(deg * w)
    dx, dy = p[0] - piv[0], p[1] - piv[1]
    return (piv[0] + dx * math.cos(a) - dy * math.sin(a), piv[1] + dx * math.sin(a) + dy * math.cos(a))


class _Flat:
    """The risen painter opens its background through this: a flat colour, so its own paint can be told apart."""
    def __init__(self, col):
        self.col = col

    def __getattr__(self, n):
        return getattr(Image, n)

    def open(self, p):
        return Image.new("RGB", (P.W, P.H), self.col)


def _head(head, blink, paddle):
    """The risen painter's head and neck at this pose: painted over two flat colours, its own paint is what agrees."""
    keep = P.Image
    try:
        P.Image = _Flat((255, 0, 255))
        a, hook = P.paint(head=head, blink=blink, paddle=paddle)
        P.Image = _Flat((0, 255, 0))
        b, _ = P.paint(head=head, blink=blink, paddle=paddle)
    finally:
        P.Image = keep
    solid = (a == b).all(-1)
    solid &= ~(np.abs(a[..., None, :].astype(int) - _FOAM[None, None]).sum(-1) < 4).any(-1)
    return a, solid, hook


def paint(head=0.0, blink=0.0, paddle=0.0, far=0.0, kick=0.0, belly=0.0, palms=None):
    """The whole turtle on a transparent canvas. head, blink and paddle pose it as the risen painter does (head turns
    the head about the top of the neck, positive dips the beak; paddle curls the near front flipper, positive lifts it);
    far does the same for the far front flipper, kick for both rear flippers; belly (0..1) shows more of the plastron, as
    when it rears toward Satria; palms sways the palms. Returns (rgba, anchors)."""
    keep_w, keep_h = P.W, P.H
    hd, hd_solid, hook = _head(head, blink, paddle)
    P.W, P.H = WS, HS
    try:
        return _paint(head, blink, paddle, far, kick, belly, palms, hd, hd_solid, hook)
    finally:
        P.W, P.H = keep_w, keep_h


def _flipper(art, yy, lead, trail, piv, deg, wfun, dark=False, scales=()):
    """A flipper curled through its stroke about its shoulder piv, shaded from its leading edge; dark for a far one."""
    F = lambda p: _rot(p, piv, -deg, wfun(p[0]))  # noqa: E731
    lead_c = catmull_rom([F(p) for p in lead], steps=14)
    trail_c = catmull_rom([F(p) for p in trail], steps=14)
    m = poly_mask(lead_c + trail_c + [lead_c[0]])
    la = np.array(lead_c, np.float32)
    bands = (SKIN_DARK, SKIN_DEEP, SKIN_DEEP) if dark else (SKIN_LIGHT, SKIN_MID, SKIN_DARK)
    for y_i, x_i in zip(*np.nonzero(m)):
        d = math.sqrt(float(((la[:, 0] - x_i) ** 2 + (la[:, 1] - y_i) ** 2).min()))
        art[y_i, x_i] = bands[0] if d < 4.5 else bands[1] if d < 8.5 else bands[2]
    for fcx, fcy, frx, fry, frot in scales:
        (cx, cy), r = F((fcx, fcy)), frot - math.radians(deg * wfun(fcx))
        sm = ell_mask(cx, cy, frx, fry, r) & m
        fill_mask(art, outer_edge(sm) & m, SKIN_DARK)
        fill_mask(art, sm, THROAT_LIGHT)
        fill_mask(art, sm & (yy <= cy), THROAT_HI)
    return m


def _paint(head, blink, paddle, far, kick, belly, palms, hd, hd_solid, hook):
    art = np.zeros((HS, WS, 4), np.uint8)
    yy, xx = np.mgrid[0:HS, 0:WS].astype(np.float32)
    lx, ly, lz = 0.48, -0.78, 0.40
    ll = math.sqrt(lx * lx + ly * ly + lz * lz)
    lx, ly, lz = lx / ll, ly / ll, lz / ll
    front_w = lambda x: min(1.0, max(0.0, (266.0 - x) / 56.0)) ** 1.3  # noqa: E731
    rear_w = lambda x: min(1.0, max(0.0, (x - 352.0) / 42.0)) ** 1.3  # noqa: E731

    # the far limbs and the tail, behind the body, in its shadow
    far_m = _flipper(art, yy, [(p[0] + 9, p[1] - 3) for p in FLIP_LEAD], [(p[0] + 9, p[1] - 3) for p in FLIP_TRAIL],
                     (268.0, 125.0), far, lambda x: min(1.0, max(0.0, (275.0 - x) / 56.0)) ** 1.3, dark=True)
    farr_m = _flipper(art, yy, [(p[0] - 10, p[1] - 4) for p in REAR_LEAD], [(p[0] - 10, p[1] - 4) for p in REAR_TRAIL],
                      (344.0, 130.0), -kick * .8, lambda x: min(1.0, max(0.0, (x - 342.0) / 42.0)) ** 1.3, dark=True)
    tail = poly_mask(catmull_rom([(374, 124), (386, 127), (396, 133), (384, 134), (372, 131)], steps=8))
    fill_mask(art, tail, SKIN_DARK)
    fill_mask(art, tail & (yy < 129), SKIN_MID)

    # the head and neck, the risen painter's own
    h0, w0 = hd_solid.shape
    xs_ = np.arange(w0)
    cara0 = poly_mask(catmull_rom(CARA_TOP[:7], steps=14) + catmull_rom(CARA_RIM[:7], steps=14))[:h0, :w0]
    near0 = poly_mask(catmull_rom([_rot(p, (262.0, 128.0), -paddle, front_w(p[0])) for p in FLIP_LEAD], steps=14)
                      + catmull_rom([_rot(p, (262.0, 128.0), -paddle, front_w(p[0])) for p in FLIP_TRAIL], steps=14)
                      )[:h0, :w0]
    take = hd_solid & (xs_[None, :] < 266) & ~cara0 & ~near0
    lab, n = ndimage.label(take)
    take = lab == 1 + int(np.argmax(ndimage.sum(take, lab, range(1, n + 1))))  # the head and neck, not stray foam
    neck_m = np.zeros((HS, WS), bool)
    neck_m[:h0, :w0] = take
    art[:h0, :w0][take] = np.concatenate([hd[take], np.full((int(take.sum()), 1), 255, np.uint8)], 1)

    # the plastron: a pale keel of plates under the shell's rim, more of it showing as it rears
    rim_c = catmull_rom(CARA_RIM, steps=14)
    drop = .45 + 1.25 * belly
    bot = [(372, 126), (358, 131 + 7 * drop), (332, 133 + 11 * drop), (304, 134 + 11 * drop), (276, 132 + 9 * drop),
           (254, 130 + 6 * drop), (240, 131 + 2 * drop), (236, 129)]
    plast = poly_mask([(237, 128), (246, 126)] + [(x, y - 2) for x, y in rim_c if x > 250] + catmull_rom(bot, steps=10))
    plast &= ~neck_m | (yy > 126)
    py_top = np.interp(xx, [p[0] for p in rim_c], [p[1] for p in rim_c])
    bot_c = catmull_rom(bot, steps=10)
    o = np.argsort([p[0] for p in bot_c])
    py_bot = np.interp(xx, np.array([p[0] for p in bot_c])[o], np.array([p[1] for p in bot_c])[o])
    s = np.clip((yy - py_top) / np.maximum(py_bot - py_top, 2), 0, 1)
    for y_i, x_i in zip(*np.nonzero(plast)):
        v = s[y_i, x_i]
        art[y_i, x_i] = PLAST_SHADE if v < .12 else PLAST_HI if v < .42 else PLAST_MID if v < .8 else PLAST_SHADE
    for sx in (262, 284, 308, 332, 352):  # the seams between its plates
        draw_bresenham(art, sx, int(py_top[0, sx]), sx - 3, int(py_bot[0, sx]), PLAST_SHADE, mask=plast)
    draw_polyline(art, [(x, y + 1) for x, y in rim_c if x > 250], SKIN_DEEP, mask=plast)

    # the carapace: a lit dome of interlocking scutes, its marginal skirt flaring round the rim
    top_c = catmull_rom(CARA_TOP, steps=14)
    cara = poly_mask(top_c + list(reversed(rim_c)))
    ux, vy = (xx - 306.0) / 74.0, (yy - 130.0) / 54.0
    nz = np.sqrt(np.clip(1.0 - 0.65 * ux * ux - 0.65 * vy * vy, 0.08, 1.0))
    nx_d, ny_d = ux * 0.85, vy * 0.95
    nl = np.sqrt(nx_d * nx_d + ny_d * ny_d + nz * nz)
    ndotl = (nx_d * lx + ny_d * ly + nz * lz) / nl
    for y_i, x_i in zip(*np.nonzero(cara)):
        v = ndotl[y_i, x_i]
        art[y_i, x_i] = SHELL_HI if v > .68 else SHELL_LIGHT if v > .45 else SHELL_MID if v > .2 else \
            SHELL_DARK if v > -.04 else SHELL_DEEP
    rim_up = [(x + 2.2, y - 6.8) for x, y in rim_c]
    marginal = poly_mask(rim_up + list(reversed(rim_c))) & cara
    for pts in COSTAL + VERTEBRAL:
        sm = poly_mask(pts) & cara & ~marginal
        if not sm.any():
            continue
        d_in = ndimage.distance_transform_edt(sm)
        md = float(d_in[sm].max())
        plateau = sm & (d_in >= max(3.6, md * .56))
        ring = sm & (d_in >= max(2.2, md * .36)) & ~plateau
        for y_i, x_i in zip(*np.nonzero(sm)):
            v = ndotl[y_i, x_i]
            if plateau[y_i, x_i]:
                art[y_i, x_i] = SHELL_HI if v > .48 else SHELL_LIGHT if v > .14 else SHELL_MID
            elif ring[y_i, x_i]:
                art[y_i, x_i] = SHELL_LIGHT if v > .52 else SHELL_MID if v > .10 else SHELL_DARK
            else:
                art[y_i, x_i] = SHELL_MID if v > .42 else SHELL_DARK if v > .04 else SHELL_DEEP
        if plateau.any():
            e = plateau & ~ndimage.binary_erosion(plateau)
            fill_mask(art, e & (~np.roll(plateau, -1, 0) | ~np.roll(plateau, 1, 1)), SHELL_DARK)
            for y_i, x_i in zip(*np.nonzero(e & (~np.roll(plateau, 1, 0) | ~np.roll(plateau, -1, 1)))):
                art[y_i, x_i] = SHELL_HI if ndotl[y_i, x_i] > .22 else SHELL_LIGHT
        bev = sm & ~ndimage.binary_erosion(sm)
        for y_i, x_i in zip(*np.nonzero(bev & (~np.roll(sm, -1, 0) | ~np.roll(sm, 1, 1)))):
            art[y_i, x_i] = SHELL_DEEP if ndotl[y_i, x_i] < .36 else SHELL_DARK
        for y_i, x_i in zip(*np.nonzero(bev & (~np.roll(sm, 1, 0) | ~np.roll(sm, -1, 1)))):
            art[y_i, x_i] = SHELL_HI if ndotl[y_i, x_i] > .16 else SHELL_LIGHT
        fill_mask(art, outer_edge(sm) & cara & ~marginal, SHELL_SEAM)
    ra = np.array(rim_c, np.float32)
    for y_i, x_i in zip(*np.nonzero(marginal)):
        d = math.sqrt(float(((ra[:, 0] - x_i) ** 2 + (ra[:, 1] - y_i) ** 2).min()))
        art[y_i, x_i] = SHELL_DEEP if d < 1.9 else (SHELL_DARK if x_i < 270 else SHELL_MID) if d < 3.5 else \
            (SHELL_LIGHT if x_i > 249 else SHELL_MID) if d < 5.3 else (SHELL_HI if x_i > 246 else SHELL_LIGHT)
    draw_polyline(art, rim_up, SHELL_SEAM, mask=cara)
    draw_polyline(art, [(x, y + 1.1) for x, y in rim_up], SHELL_HI, mask=marginal)
    for i in range(10, len(rim_c) - 4, 14):
        (bx, by), (tx, ty) = rim_c[i], rim_up[i]
        draw_bresenham(art, bx, by, tx, ty, SHELL_SEAM, mask=marginal)
        draw_bresenham(art, bx + 1, by - 1, tx + 1, ty + 1, SHELL_LIGHT, mask=marginal)
    for tuft in ([(266, 94), (267, 95), (268, 94), (269, 96)], [(288, 89), (289, 90), (290, 89), (291, 91)],
                 [(275, 105), (276, 106), (274, 106)], [(298, 102), (299, 103), (297, 103)],
                 [(256, 117), (257, 118), (259, 117)], [(336, 104), (337, 105), (335, 105)],
                 [(358, 110), (359, 111), (357, 111), (360, 112)]):
        for j, (mx, my) in enumerate(tuft):
            if cara[my, mx]:
                art[my, mx] = SHELL_MOSS_HI if j % 2 == 0 else SHELL_MOSS
    for bx, by, bs in ((250, 115, 1), (253, 117, 1), (264, 122, 2), (268, 124, 1), (286, 126, 2), (290, 128, 1),
                       (308, 127, 1), (279, 118, 1), (330, 126, 2), (346, 124, 1), (362, 121, 2), (372, 118, 1)):
        draw_barnacle(art, bx, by, size=bs, clip_mask=cara)

    # the island on its crown: a sand rim under a mound of grass
    sand = poly_mask(catmull_rom([(267, 88), (278, 82), (294, 79), (310, 79), (326, 80), (342, 85), (356, 93)], 10)
                     + catmull_rom([(356, 96), (342, 90), (324, 87), (306, 86), (290, 86), (277, 88), (267, 90)], 10))
    sand &= cara | (yy < 88)
    fill_mask(art, sand, SAND_MID)
    fill_mask(art, sand & ~np.roll(sand, 1, 0), SAND_HI)
    fill_mask(art, sand & ~np.roll(sand, -1, 0), SAND_SHADE)
    grass = poly_mask(catmull_rom([(270, 86), (277, 80), (286, 76), (298, 74), (310, 75), (324, 77), (338, 82),
                                   (350, 89)], 14)
                      + catmull_rom([(350, 92), (336, 86), (322, 84), (308, 83), (294, 83), (280, 85), (270, 87)], 14))
    for y_i, x_i in zip(*np.nonzero(grass)):
        crown = 74.2 + 0.0055 * (x_i - 301) ** 2 if x_i < 318 else 75.8 + 0.009 * (x_i - 318) ** 2 + .1 * (x_i - 318)
        d = y_i - crown
        col = GRASS_HI if d < 2.2 else GRASS_MID if d < 5 else GRASS_DARK if d < 7.8 else GRASS_DEEP
        if x_i < 279 and col == GRASS_HI:
            col = GRASS_MID
        elif x_i < 274 and col == GRASS_MID:
            col = GRASS_DARK
        art[y_i, x_i] = col

    # the near limbs, over the body
    near_r = _flipper(art, yy, REAR_LEAD, REAR_TRAIL, (352.0, 133.0), -kick, rear_w,
                      scales=((360, 136, 2.4, 1.5, .45), (368, 140, 2.4, 1.5, .5)))
    near_f = _flipper(art, yy, FLIP_LEAD, FLIP_TRAIL, (262.0, 128.0), paddle, front_w,
                      scales=((255, 128, 2.8, 1.8, -.35), (249, 130, 2.8, 1.8, -.40), (243, 132, 2.8, 1.8, -.45),
                              (237, 135, 2.8, 1.8, -.50), (231, 138, 2.5, 1.6, -.55)))
    rim_y = np.interp(xx, [244, 258, 271, 282], [114, 124, 128, 130])
    fill_mask(art, near_f & (yy < rim_y + 2.6) & (xx < 282), SKIN_DEEP)  # in the shadow of the rim

    # 1px ink round the whole of it, and along the shell's front rim where it overhangs the neck
    solid = art[..., 3] > 0
    fill_mask(art, outer_edge(solid) & ~ndimage.binary_dilation(neck_m, iterations=2), INK)  # the head has its own
    draw_polyline(art, catmull_rom([(244, 112), (249, 118), (258, 124), (271, 128), (280, 130)], steps=12), INK)
    fill_mask(art, outer_edge(near_f) & ~cara, INK)
    fill_mask(art, outer_edge(near_r) & ~cara & ~plast, INK)
    draw_polyline(art, [(x, y) for x, y in bot_c], INK, mask=~near_f & ~near_r)

    # the palms, after the ink so their trunks are never cut, swaying each on its own beat
    for gx, gy in ((274, 81), (282, 77), (290, 75), (301, 74), (313, 75), (322, 77), (336, 81), (344, 85)):
        put_px(art, gx, gy - 1, GRASS_HI)
    for bx, by, h, lean, coco, fronds in PALMS:
        if palms is not None:
            sway = 1.6 * math.sin(2 * math.pi * palms / 2.6 + bx * 0.09)
            fronds = [(a, b, c + round(sway * 1.3), d, e) for a, b, c, d, e in fronds]
            lean += round(sway)
        draw_palm(art, bx, by, h, lean, fronds, coco)

    return art, {"hook": hook, "pivot": PIVOT, "spine_y": SPINE_Y}


if __name__ == "__main__":
    rgba, _ = paint()
    Image.fromarray(rgba).save("penyu_pulau_whole.png")
