"""Writes each of Neon's beats as its bare layer, 320 x 180 RGBA with no base capture under it (layer-<beat>.png).

Neon's two scripts are imported unchanged. The game's port (game/ArtSource/si-gigi-batu.js) is diffed against these
layers pixel by pixel. The pixels Neon took from a base capture (the float, the line, a repainted sea) are expected
to differ, because the game's scene draws those itself.

Run from anywhere: python3 neon_layers.py
"""
import os

from PIL import Image

import neon_beats as nb
import neon_draw_2 as nd

DIR = os.path.dirname(os.path.abspath(__file__))


def main():
    storm = Image.open(os.path.join(DIR, "storm-night.png")).convert("RGBA")
    cloudy = Image.open(os.path.join(DIR, "cloudy-night.png")).convert("RGBA")
    layers = {
        "fin": nb.render_fin(storm),
        "breath": nb.render_breath(cloudy),
        "rise": nd.render_rise(),
        "gaze": nb.render_gaze(membrane_progress=0.0),
        "gaze-lid": nb.render_gaze(membrane_progress=0.41),
        "leave": nb.render_leave(cloudy),
    }
    for name, art in layers.items():
        art.save(os.path.join(DIR, f"layer-{name}.png"))
        print("Saved:", f"layer-{name}.png", art.getbbox())


if __name__ == "__main__":
    main()
