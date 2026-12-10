"""
Si Mata Malam whole: the risen painter's squid split for the moments it moves as a body. Its head is one piece: the
mantle dome, painted on down past the frame's foot so it can heave up out of the sea, the great eye (with a lid that
closes) and Father's hook. Everything else it paints (the arms, their collars, the ink in the sea) is the rest, each arm
moved by its own painter; the hero arm that grows out of the head's shoulder comes apart from the others, to lie over the
head as it does in the still. Both come from the risen painter itself, painted over two flat colours: what agrees
between them is its own paint.
"""
import numpy as np
from PIL import Image
from scipy import ndimage

import si_mata_malam as M
from si_mata_malam import *  # noqa: F401,F403 - the risen painter's palette and helpers

HS = 250  # the head is painted this far down, past the frame's foot
HOOK = (224, 151)
DOME_TOP = [(58, 181), (67, 165), (83, 152), (106, 142), (132, 136), (158, 134), (186, 136), (212, 142), (232, 149),
            (254, 163), (264, 182)]
EYE = [(113, 167), (119, 154), (136, 146), (157, 144), (178, 147), (193, 156), (198, 167), (192, 178), (174, 183),
       (137, 183), (119, 177), (113, 167)]
HERO_SEED = 2


class _Flat:
    def __init__(self, col, h):
        self.col, self.h = col, h

    def __getattr__(self, n):
        return getattr(Image, n)

    def open(self, p):
        return Image.new("RGB", (M.W, self.h), self.col)


def _twin(tall, protect, hero_arm=True):
    """The risen painter's own paint (rgb, solid) and its hero arm's mask, painted tall (down to HS) or not, with or
    without the jetty in front, with or without the hero arm."""
    keep = M.Image, M.H, M.build_foreground_masks, M.draw_squid_arm
    h = HS if tall else keep[1]
    hero = {}

    def arm(canvas, *a, seed=1, **k):
        if seed == HERO_SEED and not hero_arm:
            hero["m"] = np.zeros(canvas.shape[:2], bool)
            return hero["m"]
        m = keep[3](canvas, *a, seed=seed, **k)
        if seed == HERO_SEED:
            hero["m"] = m
        return m

    outs = []
    try:
        M.H, M.draw_squid_arm = h, arm
        if not protect:
            M.build_foreground_masks = lambda bg: (np.zeros((h, M.W), bool),) * 3
        for col in ((255, 0, 255), (0, 255, 0)):
            M.Image = _Flat(col, h)
            outs.append(M.paint()[0])
    finally:
        M.Image, M.H, M.build_foreground_masks, M.draw_squid_arm = keep
    return outs[0], (outs[0] == outs[1]).all(-1), hero["m"]


def _dome(h):
    keep = M.H
    M.H = h
    try:
        dome = make_poly_mask(catmull_rom(DOME_TOP, steps=14) + [(266, h + 4), (56, h + 4)])
        eye = make_poly_mask(catmull_rom(EYE, steps=14)) & dome
    finally:
        M.H = keep
    return dome, eye


def head(blink=0.0):
    """The head on a transparent canvas HS tall: the mantle dome, the eye (blink 0 open .. 1 shut) and the hook.
    Returns (rgba, eye mask)."""
    rgb, solid, _ = _twin(True, False, hero_arm=False)
    dome, eye = _dome(HS)
    yy, xx = np.mgrid[0:HS, 0:M.W]
    chin = (yy < 175) | (np.abs(xx - 161) < 105 * np.sqrt(np.clip(1 - ((yy - 175) / 95.0) ** 2, 0, 1)))
    m = ndimage.binary_dilation(dome & chin) & solid
    out = np.zeros((HS, M.W, 4), np.uint8)
    out[m, :3], out[m, 3] = rgb[m], 255
    keep, M.H = M.H, HS
    for pts, col in (([(84, 196), (120, 190), (160, 189), (200, 192), (236, 200)], SKIN_DEEP),
                     ([(86, 197), (120, 191), (160, 190), (200, 193)], SKIN_ROSE),
                     ([(98, 210), (140, 204), (186, 205), (226, 213)], SKIN_DEEP)):
        draw_curve(out, catmull_rom(pts, steps=14), col + (255,), clip_mask=m & dome)  # folds under the eye
    M.H = keep
    if blink > 0:  # the lid comes down over it from the brow, its rim an ink lash line
        for x in np.nonzero(eye.any(0))[0]:
            ys = np.nonzero(eye[:, x])[0]
            y0, y1 = ys[0], ys[-1]
            cut = y0 + blink * (y1 - y0 + 2)
            for y in range(y0, min(int(cut), y1 + 1)):
                s = (y - y0) / max(y1 - y0, 1)
                out[y, x, :3] = SKIN_ROSE if s < .25 else SKIN_MID if s < .7 else SKIN_DARK
            if y0 <= int(cut) <= y1:
                out[int(cut), x, :3] = INK
            if y0 < cut:
                out[y0, x, :3] = SKIN_LIGHT
    return out, eye


def rest():
    """Everything else the risen painter paints, with the jetty in front as in the still: (rgb, the other arms and the
    sea's ink, the hero arm that grows out of the head's shoulder and lies over it)."""
    rgb, solid, hero = _twin(False, True)
    dome, _ = _dome(M.H)
    hero = ndimage.binary_dilation(hero, iterations=2) & solid
    return rgb, solid & ~ndimage.binary_dilation(dome) & ~hero, hero


if __name__ == "__main__":
    h, _ = head(blink=.6)
    Image.fromarray(h).save("si_mata_malam_whole.png")
