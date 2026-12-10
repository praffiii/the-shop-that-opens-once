"""
Senandung Senja whole: Laras alone, lifted off her rock, for the moments she moves as one body (climbing up out of the
sea onto the rock, and diving off it). Her sprite is the risen painter's own frame, painted over two flat colours with
the rock painted alone beside it: what agrees between the two and is not the rock is her. REST is the line of her body
as she sits, from above her antennae down her neck and spine to her fluke, which a mover bends to carry her along any
path.
"""
import numpy as np
from PIL import Image

import senandung_senja as S
from senandung_senja import *  # noqa: F401,F403 - the risen painter's palette and helpers

# her body's line as she sits, head to fluke (screen coordinates)
REST = [(263, 66), (264, 84), (264, 97), (266, 106), (267, 113), (268, 119), (276, 124), (284, 130), (292, 138),
        (299, 147), (306, 153)]
HEAD = (264, 95)


def _flat(col):
    bg = np.zeros((S.H, S.W, 3), np.uint8)
    bg[:] = col
    return bg


def sprite(frame_idx=4):
    """Laras in one of the risen painter's frames, alone: (rgb, mask)."""
    _, _, wl = S._scene()
    none = np.zeros((S.H, S.W), bool)
    outs, rocks = [], []
    for col in ((255, 0, 255), (0, 255, 0)):
        outs.append(S.render_frame(_flat(col), none, wl, frame_idx))
        r = _flat(col)
        S.draw_sculpted_rock(r, wl, none)
        S.draw_rock_foam(r, wl, none)
        rocks.append(r)
    m = (outs[0] == outs[1]).all(-1) & (outs[0] != rocks[0]).any(-1)
    return outs[0], m


def rest_line(step=.25):
    """REST as a dense line (N, 2), head first, with each point's arc length from the head."""
    c = np.array(catmull_rom(REST, steps=24), float)
    seg = np.hypot(*np.diff(c, axis=0).T)
    keep = np.concatenate([[True], seg > 1e-6])
    c = c[keep]
    arc = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(c, axis=0).T))])
    n = int(arc[-1] / step) + 1
    s = np.linspace(0, arc[-1], n)
    return np.stack([np.interp(s, arc, c[:, 0]), np.interp(s, arc, c[:, 1])], 1), s


if __name__ == "__main__":
    rgb, m = sprite(4)
    out = np.zeros((S.H, S.W, 4), np.uint8)
    out[m, :3], out[m, 3] = rgb[m], 255
    Image.fromarray(out).save("senandung_senja_whole.png")
