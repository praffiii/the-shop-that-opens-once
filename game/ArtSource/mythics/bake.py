#!/usr/bin/env python3
"""Bake the later mythics' fishing art into game/Assets/Resources/Art/fish/ (export.py's `mythics` part).

Each mythic's painter (one module per mythic, Gemini Neon's approved drawings for the project-3 mock) paints its beat
over a capture of the fishing scene in its own sky (bg/). What it painted is kept, cut out against that capture:
- <id>_risen.png + .json: him risen beside the jetty, cropped to what was painted, with { w, h, frames, x, y, water,
  hook }: x, y the crop's top-left in the scene, water the sea row he rises out of (rows from it down are the sea's:
  foam and what is under it), hook where the line ends at Father's brass hook.
- <id>_leave.png + .json: when his painter has a <module>_leave module, his leaving as a strip of full 320 x 180 frames,
  each cut out against the capture ({ w, h, frames, x, y }).
- <id>_gaze.png + .json: his eye filling the frame, a strip of full 320 x 180 frames ({ w, h, frames, x, y }).
- <id>_icon.png: the card's icon, the trace he leaves (icons.py).
- ../book/<id>_plate.png: his gold page's plate, 112 x 90 of the risen frame round his head.
And Senandung Senja's (senandung_senja.py), cut out against the clear dusk:
- senandung_rock.png + .json: her rock alone, cropped ({ w, h, frames, x, y }).
- senandung_senja.png + .json: her six frames over the rock, cut out against it, side by side in one crop.
- ../book/senandung_senja_plate.png: her page's plate, 112 x 90 of her singing.
Needs Python 3 with numpy, scipy and Pillow.
"""
import importlib
import json
import pathlib
import sys

import numpy as np
from PIL import Image

HERE = pathlib.Path(__file__).resolve().parent
ART = HERE.parent.parent / "Assets" / "Resources" / "Art" / "fish"
BOOK = ART.parent / "book"
W, H = 320, 180
PLATE = (112, 90)

# each mythic: its painter module, its sky's capture, the sea row he rises out of, and his plate's top-left in the frame
MYTHS = {
    "naga_kabut": ("naga_kabut", "fog-morning.png", 150, (134, 8)),
    "si_mata_malam": ("si_mata_malam", "newmoon-night-clean.png", 134, (130, 78)),
    "lentera_laut": ("lentera_laut", "fullmoon-night-clean.png", 142, (190, 58)),
    "penyu_pulau": ("penyu_pulau", "clear-midday-clean.png", 135, (196, 52)),
}


def write(name: str, rgba: np.ndarray, data: dict) -> None:
    Image.fromarray(rgba, "RGBA").save(ART / f"{name}.png")
    (ART / f"{name}.json").write_text(json.dumps(data, separators=(",", ":")))


def risen(myth: str, module: str, bg_name: str, water: int, plate: tuple) -> None:
    painter = importlib.import_module(module)
    canvas, hook = painter.paint()
    bg = np.array(Image.open(HERE / "bg" / bg_name).convert("RGB"), dtype=np.uint8)
    canvas = np.asarray(canvas, dtype=np.uint8)
    painted = np.any(canvas != bg, axis=2)
    ys, xs = np.nonzero(painted)
    x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
    rgba = np.zeros((y1 - y0, x1 - x0, 4), dtype=np.uint8)
    rgba[..., :3] = canvas[y0:y1, x0:x1]
    rgba[..., 3] = np.where(painted[y0:y1, x0:x1], 255, 0)
    write(f"{myth}_risen", rgba, {"w": int(x1 - x0), "h": int(y1 - y0), "frames": 1, "x": int(x0), "y": int(y0),
                                  "water": water, "hook": [int(round(hook[0])), int(round(hook[1])) + 1]})
    px, py = plate
    Image.fromarray(canvas[py:py + PLATE[1], px:px + PLATE[0]], "RGB").save(BOOK / f"{myth}_plate.png")


def leave(myth: str, module: str, bg_name: str) -> None:
    if not (HERE / f"{module}_leave.py").exists():
        return
    frames = importlib.import_module(f"{module}_leave").frames()
    bg = np.array(Image.open(HERE / "bg" / bg_name).convert("RGB"), dtype=np.uint8)
    strip = []
    for canvas in frames:
        canvas = np.asarray(canvas, dtype=np.uint8)
        painted = np.any(canvas != bg, axis=2)
        strip.append(np.dstack([canvas, np.where(painted, 255, 0).astype(np.uint8)]))
    write(f"{myth}_leave", np.concatenate(strip, axis=1), {"w": W, "h": H, "frames": len(strip), "x": 0, "y": 0})


def gaze(myth: str) -> None:
    import gazes
    rgb = gazes.strip(myth)
    if rgb is None:
        return
    frames = rgb.shape[1] // W
    rgba = np.dstack([rgb, np.full(rgb.shape[:2], 255, dtype=np.uint8)])
    write(f"{myth}_gaze", rgba, {"w": W, "h": H, "frames": frames, "x": 0, "y": 0})


def crop(canvas: np.ndarray, under: np.ndarray) -> tuple:
    """What was painted over `under`, as RGBA, and its box (x0, y0, x1, y1)."""
    painted = np.any(canvas != under, axis=2)
    ys, xs = np.nonzero(painted)
    rgba = np.dstack([canvas, np.where(painted, 255, 0).astype(np.uint8)])
    return rgba, (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)


def senandung() -> None:
    import senandung_senja as m
    bg = np.array(Image.open(HERE / "bg" / "clear-dusk-clean.png").convert("RGB"), dtype=np.uint8)
    rock = m.rock()
    rgba, (x0, y0, x1, y1) = crop(rock, bg)
    write("senandung_rock", rgba[y0:y1, x0:x1], {"w": int(x1 - x0), "h": int(y1 - y0), "frames": 1, "x": int(x0), "y": int(y0)})
    cut = [crop(f, rock) for f in m.frames()]
    x0, y0 = min(b[0] for _, b in cut), min(b[1] for _, b in cut)
    x1, y1 = max(b[2] for _, b in cut), max(b[3] for _, b in cut)
    strip = np.concatenate([rgba[y0:y1, x0:x1] for rgba, _ in cut], axis=1)
    write("senandung_senja", strip, {"w": int(x1 - x0), "h": int(y1 - y0), "frames": len(cut), "x": int(x0), "y": int(y0)})
    first = m.frames()[0]
    Image.fromarray(first[60:60 + PLATE[1], 208:208 + PLATE[0]], "RGB").save(BOOK / "senandung_senja_plate.png")
    print("mythics: baked senandung_senja")


def main() -> None:
    sys.path.insert(0, str(HERE))
    ART.mkdir(parents=True, exist_ok=True)
    import icons
    for myth, (module, bg_name, water, plate) in MYTHS.items():
        risen(myth, module, bg_name, water, plate)
        leave(myth, module, bg_name)
        gaze(myth)
        Image.fromarray(icons.ICONS[myth](), "RGBA").save(ART / f"{myth}_icon.png")
        print(f"mythics: baked {myth}")
    senandung()


if __name__ == "__main__":
    main()
