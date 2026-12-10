"""
Lentera Laut whole: the same whale as lentera_laut.py, painted entire, snout to fluke, back and belly, for the moments it
leaves the sea (the breach when it is hooked, the dive when it goes). Its head keeps the risen painter's geometry (snout,
blowhole, mouth, pleats, eye, hook) so the two meet; behind it runs the rest of the whale the risen frame never shows: the
long pale throat pleats down to the navel, the deep belly, the long white pectoral fin, the hump, the tail stock and the
fluke seen edge on, with its lanterns in rows along the whole length. Moonlit from the upper right in the same bands,
1px ink outline. paint() returns an RGBA canvas in whale space (the risen frame's coordinates, carried on to the right and
down) and the anchors a mover needs.
"""
import math

import numpy as np

import lentera_laut as L
from lentera_laut import *  # noqa: F401,F403 - the risen painter's palette and helpers

WS, HS = 620, 210
SPINE_Y = 130.0  # the body's centreline at rest, in whale space
HOOK = (222, 130)
BLOWHOLE = (241, 105)
PEDUNCLE = (544.0, 136.0)  # where the tail stock meets the fluke

DORSAL = [
    (198, 132), (202, 125), (212, 119), (224, 114), (234, 109), (238, 105), (243, 104), (248, 106), (253, 104),
    (264, 98), (278, 91), (296, 86), (313, 85), (332, 85), (352, 87), (372, 90), (392, 94), (404, 95),
    (410, 91), (416, 90), (422, 94), (434, 99), (452, 105), (474, 113), (496, 120), (516, 126), (532, 130), (544, 132),
]
VENTRAL = [
    (544, 140), (530, 143), (510, 147), (486, 152), (458, 158), (428, 164), (396, 168), (362, 171), (328, 172),
    (296, 171), (270, 167), (248, 162), (230, 157), (216, 152), (207, 147), (201, 141), (198, 137), (197, 135),
    (198, 132),
]
MOUTH = [(198, 133), (207, 133), (218, 131), (229, 129), (239, 131), (246, 136)]


def _curve_y(curve, xs):
    a = np.array(curve, dtype=np.float32)
    o = np.argsort(a[:, 0])
    return np.interp(xs, a[o, 0], a[o, 1])


def paint(fin=0.0, blink=0.0, glow=None, fluke=True):
    """The whole whale on a transparent canvas. fin lifts the pectoral fin's tip in degrees, curling from its shoulder;
    blink closes the eye (0..1); glow is a time in seconds that runs a swell of light head to tail; fluke=False leaves
    the fluke off (a face-on fluke is drawn in its place when it rears). Returns (rgba, anchors)."""
    keep_w, keep_h = L.W, L.H
    L.W, L.H = WS, HS
    try:
        return _paint(fin, blink, glow, fluke)
    finally:
        L.W, L.H = keep_w, keep_h


def _paint(fin, blink, glow, fluke):
    canvas = np.zeros((HS, WS, 3), np.uint8)
    yy, xx = np.mgrid[0:HS, 0:WS].astype(np.float32)
    mx, my, mz = 0.22, -0.88, 0.42
    ml = math.sqrt(mx * mx + my * my + mz * mz)
    mx, my, mz = mx / ml, my / ml, mz / ml

    dorsal = catmull_rom(DORSAL, steps=12)
    ventral = catmull_rom(VENTRAL, steps=10)
    body = poly_mask(dorsal + ventral)
    xs = np.arange(WS, dtype=np.float32)
    top = _curve_y(dorsal, xs)
    bot = _curve_y(ventral, xs)

    mouth = catmull_rom(MOUTH, steps=12)
    m_arr = np.array(mouth, dtype=np.float32)
    throat = poly_mask(mouth + [(254, 139), (266, 145), (290, 155), (318, 162), (346, 168), (352, 174), (300, 173),
                                (250, 164), (210, 152), (198, 144), (196, 134)]) & body

    # the body: a lit cylinder, crowned silver by the moon, its throat pale and pleated, its belly falling into shadow
    # and picking up the sea's cyan from below
    ys_, xs_ = np.nonzero(body)
    for y_i, x_i in zip(ys_, xs_):
        t_, b_ = float(top[x_i]), float(bot[x_i])
        s = min(1.0, max(0.0, (y_i - t_) / max(b_ - t_, 4.0)))
        th = -math.pi / 2 + s * math.pi
        ny, nz = math.sin(th), math.cos(th)
        nx = max(-0.55, min(0.2, (x_i - 275.0) / 130.0)) * 0.45 - max(0.0, (x_i - 470.0) / 160.0) * 0.3
        n = math.sqrt(nx * nx + ny * ny + nz * nz)
        d = (nx * mx + ny * my + nz * mz) / n
        d_top = y_i - t_
        if throat[y_i, x_i]:
            col = (THROAT_HI if d > .32 else THROAT_LIGHT if d > .08 else THROAT_MID if d > -.3
                   else THROAT_DARK if d > -.75 else THROAT_DEEP)
        elif d_top < 1.8 and x_i >= 204:
            col = WHALE_SPEC if (240 <= x_i <= 312 and d_top < 1.05) else WHALE_RIM
        elif d_top < 4.5 and d > .56:
            col = WHALE_HI
        elif s > .52:  # its underside, turned from the moon, lit faintly from below by the glowing sea
            dz = ((x_i + y_i) % 2) * .025  # dither the band edges
            col = (WHALE_DARK if s < .6 + dz else WHALE_DEEP if s < .72 + dz else SUB_INDIGO if s < .84 + dz
                   else SUB_TEAL)
        else:
            col = (WHALE_LIGHT if d > .62 else WHALE_MID if d > .34 else WHALE_DARK if d > .04
                   else WHALE_DEEP if d > -.22 else WHALE_ABYSS)
            if d_top > 5.0 and x_i > 246 and s < .5:
                mot = math.sin(x_i * 0.13 + y_i * 0.09) * math.cos(x_i * 0.06 - y_i * 0.17)
                if mot > .62 and col == WHALE_DARK:
                    col = WHALE_MID
                elif mot < -.68 and col == WHALE_MID:
                    col = WHALE_DARK
        if b_ - y_i < 2.2 and x_i > 206:  # the sea's light on its underside
            col = GLOW_DEEP if b_ - y_i < 1.1 else (SUB_TEAL if col in (WHALE_ABYSS, WHALE_DEEP, THROAT_DEEP) else col)
        canvas[y_i, x_i] = col

    # its throat pleats run back from the chin to the navel, following the belly
    for k in range(1, 8):
        pts = []
        for x in range(203, 352, 3):
            yb = float(bot[x]) - 2.6 * k - (0 if x > 230 else (230 - x) * 0.09 * k)
            pts.append((x, yb))
        draw_polyline(canvas, [(x, y - 1) for x, y in pts], THROAT_HI, clip_mask=throat)
        draw_polyline(canvas, pts, PLEAT_GROOVE, clip_mask=throat)

    # the head, as the risen painter has it
    draw_polyline(canvas, [(237, 107), (241, 105), (247, 106)], WHALE_DEEP, clip_mask=body)
    draw_polyline(canvas, [(239, 106), (244, 106)], INK, clip_mask=body)
    draw_polyline(canvas, [(242, 104), (247, 105), (250, 106)], WHALE_SPEC, clip_mask=body)
    draw_polyline(canvas, [(236, 108), (241, 107), (247, 108)], WHALE_HI, clip_mask=body)
    ridge = catmull_rom([(201, 127), (213, 122), (226, 117), (239, 114), (250, 115)], steps=10)
    draw_polyline(canvas, ridge, WHALE_LIGHT, clip_mask=body)
    draw_polyline(canvas, [(x, y + 1) for x, y in ridge], WHALE_DEEP, clip_mask=body)
    for tx, ty in [(205, 124), (213, 120), (222, 116), (231, 112)]:
        put(canvas, tx, ty, WHALE_RIM)
        put(canvas, tx + 1, ty + 1, WHALE_DEEP)
    draw_polyline(canvas, [(x, y + 1.4) for x, y in mouth], THROAT_HI, clip_mask=body)
    draw_polyline(canvas, [(x, y + 2.4) for x, y in mouth], THROAT_LIGHT, clip_mask=body)
    draw_polyline(canvas, [(x, y - 1.1) for x, y in mouth], WHALE_ABYSS, clip_mask=body)
    draw_polyline(canvas, mouth, INK, clip_mask=body)
    for bx in range(205, 227, 2):
        by = int(round(m_arr[int(np.argmin(np.abs(m_arr[:, 0] - bx))), 1]))
        canvas[by, bx] = BALEEN_DARK if bx % 4 == 0 else BALEEN_MID
    ex, ey = 244, 125
    brow = catmull_rom([(239, 124), (242, 121), (246, 121), (249, 123)], steps=8)
    draw_polyline(canvas, [(x, y - 1) for x, y in brow], WHALE_LIGHT, clip_mask=body)
    draw_polyline(canvas, brow, WHALE_MID, clip_mask=body)
    eye = [
        (-2, -2, EYE_SOCKET), (-1, -2, EYE_SOCKET), (0, -2, EYE_SOCKET), (1, -2, EYE_SOCKET), (2, -2, EYE_SOCKET),
        (-3, -1, EYE_SOCKET), (-2, -1, EYE_IRIS_DARK), (-1, -1, EYE_GLINT), (0, -1, EYE_PUPIL), (1, -1, EYE_IRIS_MID),
        (2, -1, EYE_IRIS_DARK), (3, -1, EYE_SOCKET),
        (-3, 0, EYE_SOCKET), (-2, 0, EYE_PUPIL), (-1, 0, EYE_PUPIL), (0, 0, EYE_PUPIL), (1, 0, EYE_IRIS_MID),
        (2, 0, EYE_IRIS_DARK), (3, 0, EYE_SOCKET),
        (-2, 1, EYE_SOCKET), (-1, 1, EYE_IRIS_GOLD), (0, 1, EYE_IRIS_GOLD), (1, 1, EYE_IRIS_DARK), (2, 1, EYE_SOCKET),
        (-2, 2, WHALE_LIGHT), (-1, 2, WHALE_LIGHT), (0, 2, WHALE_LIGHT), (1, 2, WHALE_LIGHT), (2, 2, WHALE_MID),
        (3, 1, WHALE_LIGHT), (4, 1, WHALE_DARK), (-1, 3, WHALE_ABYSS), (0, 3, WHALE_ABYSS), (1, 3, WHALE_ABYSS),
    ]
    lid = -2 + 3.0 * blink
    for dx, dy, c in eye:
        if blink > 0 and -2 <= dy <= 1 and abs(dx) <= 3:
            c = EYE_SOCKET if dy == round(lid) else (WHALE_MID if dy < lid else c)
        put(canvas, ex + dx, ey + dy, c)
    for sc in ([(266, 104), (272, 102)], [(295, 98), (302, 96)], [(290, 118), (297, 116)], [(352, 100), (361, 99)],
               [(440, 112), (449, 115)], [(380, 140), (390, 139)]):
        draw_polyline(canvas, catmull_rom(sc, steps=5), WHALE_LIGHT, clip_mask=body)

    # the fluke, edge on: two lobes off the tail stock, the near one lit along its leading edge
    shape = body.copy()
    if fluke:
        up = catmull_rom([(540, 131), (552, 128), (566, 124), (580, 119), (588, 117), (583, 123), (572, 130),
                          (563, 136)], steps=8)
        lo = catmull_rom([(563, 136), (574, 141), (588, 148), (592, 151), (580, 149), (562, 144), (540, 141)], steps=8)
        fl = poly_mask(up + lo) & ~body
        fys, fxs = np.nonzero(fl)
        for y_i, x_i in zip(fys, fxs):
            lower = y_i >= 136 + (x_i - 540) * 0.05
            canvas[y_i, x_i] = (THROAT_MID if lower else WHALE_DARK) if (x_i + y_i) % 7 else WHALE_DEEP
        draw_polyline(canvas, catmull_rom([(541, 131), (566, 124), (588, 117)], steps=8), WHALE_RIM, clip_mask=fl)
        draw_polyline(canvas, catmull_rom([(563, 136), (580, 141), (591, 150)], steps=8), THROAT_LIGHT, clip_mask=fl)
        shape |= fl

    # the long pectoral fin, white beneath like a humpback's, its leading edge knobbed with tubercles; it curls from
    # the shoulder as fin lifts it
    def R(p):
        if fin == 0.0:
            return p
        a = math.radians(-fin * min(1.0, max(0.0, (280.0 - p[0]) / 70.0)) ** 1.3)
        dx, dy = p[0] - 274, p[1] - 129
        return (274 + dx * math.cos(a) - dy * math.sin(a), 129 + dx * math.sin(a) + dy * math.cos(a))

    lead = catmull_rom([R(p) for p in [(274, 129), (260, 132), (246, 136), (233, 142), (219, 152), (206, 164)]], 14)
    trail = catmull_rom([R(p) for p in [(206, 164), (215, 166), (234, 159), (256, 151), (276, 144), (289, 138)]], 14)
    pec = poly_mask(lead + trail + [(274, 129)])
    la = np.array(lead, dtype=np.float32)
    pys, pxs = np.nonzero(pec)
    for y_i, x_i in zip(pys, pxs):
        dl = float(np.min(np.hypot(la[:, 0] - x_i, la[:, 1] - y_i)))
        root = x_i > 266
        col = (THROAT_DARK if root and dl > 3 else THROAT_HI if dl < 1.3 else THROAT_LIGHT if dl < 3.2
               else THROAT_MID if dl < 5.5 else THROAT_DARK)
        canvas[y_i, x_i] = col
    for kx, ky in [(267, 131), (258, 133), (249, 136), (241, 139), (234, 143), (226, 148), (218, 154)]:
        kx2, ky2 = (int(round(v)) for v in R((kx, ky)))
        put(canvas, kx2, ky2, WHALE_SPEC)
        put(canvas, kx2 + 1, ky2 + 1, THROAT_MID)
    shape |= pec

    # barnacles on rostrum, chin, shoulder, fin and hump
    for bx, by, bs in [(203, 129, 1), (207, 127, 1), (202, 141, 1), (206, 143, 2), (211, 144, 1), (235, 110, 1),
                       (261, 102, 1), (264, 104, 1), (292, 92, 1), (313, 90, 1), (412, 93, 1), (417, 94, 2),
                       (210, 160, 1), (226, 151, 1), (360, 176, 1)]:
        draw_barnacle(canvas, bx, by, size=bs, clip_mask=shape)

    # lanterns in rows along its whole length, a swell of light running head to tail with glow
    def lamp(cx, cy, rx, ry, rot, warm, clip):
        if glow is not None:
            f = 1 + 0.3 * math.sin(2 * math.pi * glow / 3.2 - (cx - 200) * 0.07)
            rx, ry = rx * f, ry * f
        draw_lantern_photophore(canvas, cx, cy, rx, ry, rot, clip, warm=warm)

    def row(frac, x0, x1, step, size, warm=True):
        for x in range(x0, x1, step):
            t_, b_ = float(top[x]), float(bot[x])
            th = b_ - t_
            k = min(1.0, th / 70.0)
            slope = math.atan2(float(top[min(x + 4, WS - 1)] - top[max(x - 4, 0)]), 8.0)
            lamp(x, t_ + frac * th, size * (.6 + .4 * k) * 1.15, size * (.6 + .4 * k) * .85, slope, warm, body)

    for cx, cy, rx, ry, rot in [(212, 125, 1.2, .9, -.4), (223, 120, 1.4, 1.0, -.36), (234, 116, 1.5, 1.1, -.3),
                                (246, 113, 1.6, 1.2, -.22)]:
        lamp(cx, cy, rx, ry, rot, True, body)
    row(.13, 256, 520, 17, 2.2)
    row(.33, 264, 470, 19, 2.5)
    row(.5, 300, 420, 24, 1.8)
    row(.22, 272, 500, 19, 0.9, warm=False)
    row(.7, 330, 470, 18, 0.8, warm=False)
    lamp(*R((264, 137)), 1.4, 1.0, -0.30, True, pec)
    lamp(*R((240, 146)), 1.2, 0.9, -0.40, False, pec)
    lamp(*R((222, 155)), 1.1, 0.8, -0.50, True, pec)
    if fluke:
        lamp(566, 127, 1.2, .8, -.3, True, shape)
        lamp(576, 143, 1.0, .7, .3, False, shape)

    draw_brass_hook(canvas, *HOOK)
    hook = np.zeros((HS, WS), bool)
    hook[HOOK[1] - 1:HOOK[1] + 7, HOOK[0] - 4:HOOK[0] + 3] = True
    shape |= hook & (canvas.sum(-1) > 0)

    # 1px ink outline round it, and the pleat/fin seams inked where the fin crosses the body
    edge = outer_edge(shape)
    canvas[edge] = INK
    draw_polyline(canvas, lead, INK, clip_mask=body)
    shape |= edge
    rgba = np.zeros((HS, WS, 4), np.uint8)
    rgba[..., :3] = canvas
    rgba[..., 3] = shape * 255
    return rgba, {"hook": HOOK, "blowhole": BLOWHOLE, "peduncle": PEDUNCLE, "spine_y": SPINE_Y}


if __name__ == "__main__":
    from PIL import Image
    im, _ = paint(glow=0.0)
    Image.fromarray(im).resize((WS * 3, HS * 3), Image.NEAREST).save("/tmp/lentera_laut_whole.png")
