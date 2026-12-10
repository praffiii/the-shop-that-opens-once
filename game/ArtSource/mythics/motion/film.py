"""Records a mythic's motion for the game: each frame of his film is rendered twice at the same clock, once with him and
once without (the sea, sky and jetty alone), and what differs is kept: him, his spray, his rings and his light on the
sea. The game lays those over its own living scene. The line to Father's hook and the shake of the frame are not
drawn; they are kept as data, so the game draws its own line and shakes its own camera.

record(name) returns (frames, parts, plate): frames a list of (rgba crop, x, y, line, shake), line (x, y, taut) or None
for the hook hanging free on a slack line, shake (dx, dy); parts the frame counts of each part in order.
"""
import importlib
import math
import sys

import numpy as np

# each later mythic's film: rise (from the reel's end), the risen moments before the cut to his eye, and his leaving;
# the clock also runs through the 3 s the eye fills the frame, as in the approved mock
FILMS = {
    "naga_kabut": ("naga", 2.6, 3.4),
    "si_mata_malam": ("squid", 5.4, 5.5),
    "lentera_laut": ("lentera", 5.6, 7.0),
    "penyu_pulau": ("penyu", 5.6, 7.0),
}
IDLE, GAZE, FPS = 1.6, 3.0, 15


class _Np:
    """numpy, but a whole frame rolled (the shake) is noted and left in place."""

    def __init__(self, note):
        self.note = note

    def __getattr__(self, name):
        return getattr(np, name)

    def roll(self, a, shift, axis=None):
        if axis == (0, 1):
            self.note["shake"] = tuple(int(s) for s in shift)
            return a
        return np.roll(a, shift, axis=axis)


def _quiet(module, note):
    """Stop `module` drawing the line and shaking the frame; note where its hook is instead."""
    module.np = _Np(note)
    if hasattr(module, "line"):
        def line(f, x1, y1, taut=True):
            module.np.note["line"] = (int(round(x1)), int(round(y1)), bool(taut))
        module.line = line
    if module.__name__ == "naga":  # the hook is painted in his jaw; the line to it is the game's
        hook = module.mod.draw_brass_hook

        def brass(canvas, hx, hy, *a, **k):
            if not module.S["head_gone"]:  # once his head is under the sea the line keeps where it went in
                module.np.note["line"] = (int(round(hx)), int(round(hy)) + 1, True)
            return hook(canvas, hx, hy, *a, **k)
        module.mod.draw_brass_hook = brass

        def curtain(f, k, T):  # his fog is laid over the game's own scene, not baked into it
            if k > 0:
                module.np.note["veil"] = (module.fog(k, T), np.array(module.mod.FOG_PALE, np.float32))
            return f
        module.curtain = curtain


def _cut(module, frame_fn, T):
    """One frame: what `frame_fn` paints over the bare scene at clock T (rgba; a fog he brings in partly opaque), its
    line and shake. A film that paints its own sky and mist (HIDE) is rendered again with him away for its bare scene."""
    note = {"line": None, "shake": (0, 0)}
    module.np.note = note
    full = frame_fn()
    if hasattr(module, "HIDE"):
        module.np.note, module.HIDE = {"line": None, "shake": (0, 0)}, True
        try:
            bare = frame_fn()
        finally:
            module.np.note, module.HIDE = note, False
    else:
        bare = module.env.finish(module.env.at(T), T, np.zeros(full.shape[:2], bool))
    on = np.any(full != bare, axis=2)
    a = np.where(on, 255, 0).astype(np.uint8)
    rgb = full.astype(np.float32)
    if "veil" in note:
        k, fog = note["veil"]
        rgb = np.where(on[..., None], rgb * (1 - k[..., None]) + fog * k[..., None], fog)
        a = np.where(on, 255, np.round(k * 255)).astype(np.uint8)
    if not a.any():
        return np.zeros((0, 0, 4), np.uint8), 0, 0, note["line"], note["shake"], full
    ys, xs = np.nonzero(a)
    x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
    rgba = np.dstack([np.clip(rgb, 0, 255).astype(np.uint8), a])[y0:y1, x0:x1]
    return rgba, int(x0), int(y0), note["line"], note["shake"], full


def record(name):
    if name == "senandung_senja":
        m = importlib.import_module("senandung")
        _quiet(m, {})
        frames, parts, T, plate = [], [], 0.0, None
        for part, length in m.PARTS:
            n = round(length * FPS)
            for i in range(n):
                cut = _cut(m, lambda: m.part(part, i / FPS, T), T)
                frames.append(cut[:5])
                if part == "sing" and i == 0:
                    plate = cut[5][70:160, 208:320]
                T += 1 / FPS
            parts.append(n)
        return frames, parts, plate
    module_name, rise, leave = FILMS[name]
    m = importlib.import_module(module_name)
    _quiet(m, {})
    frames, parts, T = [], [], 0.0
    for phase, length in (("rise", rise), ("idle", IDLE), ("leave", leave)):
        n = round(length * FPS)
        for i in range(n):
            frames.append(_cut(m, lambda: m.frame(phase, i / FPS, T), T)[:5])
            T += 1 / FPS
        if phase == "idle":
            T += GAZE
        parts.append(n)
    return frames, parts, None


def pack(frames, width=4096):
    """The frames' crops packed into one sheet, row by row, and each one's [sheet x, sheet y, w, h, x, y]."""
    rects, x, y, row = [], 0, 0, 0
    for rgba, *_ in frames:
        h, w = rgba.shape[:2]
        if x + w > width:
            x, y, row = 0, y + row, 0
        rects.append((x, y, w, h))
        x, row = x + w, max(row, h)
    sheet = np.zeros((max(1, y + row), width, 4), np.uint8)
    for (sx, sy, w, h), (rgba, *_) in zip(rects, frames):
        sheet[sy:sy + h, sx:sx + w] = rgba
    used = max((sx + w for sx, _, w, _ in rects), default=1)
    meta = [[sx, sy, w, h, fx, fy] for (sx, sy, w, h), (_, fx, fy, *_) in zip(rects, frames)]
    return sheet[:, :used], meta


def lines(frames):
    """Each frame's line; a frame that drew none keeps the one before it (null till the first)."""
    out, last = [], None
    for _, _, _, line, _ in frames:
        last = line if line is not None else last
        out.append(list(last) if last is not None else None)
    return out


if __name__ == "__main__":
    sys.path.insert(0, ".")
    fr, parts, _ = record(sys.argv[1])
    sheet, meta = pack(fr)
    print(parts, sheet.shape, sum(1 for f in fr if f[4] != (0, 0)), "shaken")
