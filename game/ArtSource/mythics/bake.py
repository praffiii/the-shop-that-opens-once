#!/usr/bin/env python3
"""Bake the later mythics' fishing art into game/Assets/Resources/Art/fish/ (export.py's `mythics` part).

Each mythic's painter (one module per mythic, Gemini Neon's approved drawings for the project-3 mock) paints its beat
over a capture of the fishing scene in its own sky (bg/). What it painted is kept, cut out against that capture:
- <id>_motion.png + .json: his whole met sequence in motion, as approved in the mythics-in-motion mock (motion/): his
  rise from the reel's end, his risen moments before the cut to his eye, and his leaving, each frame only what he adds
  to the scene (him, his spray, his rings, his light), cut tight and packed into one sheet (motion/film.py):
  { w, h, fps, parts: [rise, risen, leave] frame counts, frames: [[sheet x, sheet y, w, h, x, y], ...], lines: [x, y, taut]
  or null (the hook hanging free on a slack line) for each frame, shake: the frame's roll [rows, columns] for each
  frame }. A fog he brings is kept partly opaque, to lie over the game's own scene.
- <id>_gaze.png + .json: his eye filling the frame, a strip of full 320 x 180 frames ({ w, h, frames, x, y }).
- <id>_icon.png: the card's icon, the trace he leaves (icons.py).
- ../book/<id>_plate.png: his gold page's plate, 112 x 90 of his risen still round his head.
And Senandung Senja's (motion/senandung.py), in the open sea at dusk:
- senandung_senja_motion.png + .json: as a mythic's, its parts [come, sing, look, dive]; sing and look are loops.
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

# each mythic: its painter module and his plate's top-left in its frame
MYTHS = {
    "naga_kabut": ("naga_kabut", (134, 8)),
    "si_mata_malam": ("si_mata_malam", (130, 78)),
    "lentera_laut": ("lentera_laut", (190, 58)),
    "penyu_pulau": ("penyu_pulau", (196, 52)),
}


def write(name: str, rgba: np.ndarray, data: dict) -> None:
    Image.fromarray(rgba, "RGBA").save(ART / f"{name}.png")
    (ART / f"{name}.json").write_text(json.dumps(data, separators=(",", ":")))


def plate(myth: str, module: str, at: tuple) -> None:
    canvas, _ = importlib.import_module(module).paint()
    x, y = at
    Image.fromarray(np.asarray(canvas, dtype=np.uint8)[y:y + PLATE[1], x:x + PLATE[0]], "RGB").save(BOOK / f"{myth}_plate.png")


def motion(name: str) -> np.ndarray | None:
    import film
    frames, parts, plate = film.record(name)
    sheet, meta = film.pack(frames)
    write(f"{name}_motion", sheet, {"w": sheet.shape[1], "h": sheet.shape[0], "fps": film.FPS, "parts": parts, "frames": meta, "lines": film.lines(frames),
                                    "shake": [list(f[4]) for f in frames]})
    return plate


def gaze(myth: str) -> None:
    import gazes
    rgb = gazes.strip(myth)
    if rgb is None:
        return
    frames = rgb.shape[1] // W
    rgba = np.dstack([rgb, np.full(rgb.shape[:2], 255, dtype=np.uint8)])
    write(f"{myth}_gaze", rgba, {"w": W, "h": H, "frames": frames, "x": 0, "y": 0})


def main() -> None:
    sys.path.insert(0, str(HERE))
    sys.path.insert(0, str(HERE / "motion"))
    ART.mkdir(parents=True, exist_ok=True)
    import icons
    for myth, (module, at) in MYTHS.items():
        plate(myth, module, at)
        motion(myth)
        gaze(myth)
        Image.fromarray(icons.ICONS[myth](), "RGBA").save(ART / f"{myth}_icon.png")
        print(f"mythics: baked {myth}")
    Image.fromarray(motion("senandung_senja"), "RGB").save(BOOK / "senandung_senja_plate.png")
    print("mythics: baked senandung_senja")


if __name__ == "__main__":
    main()
