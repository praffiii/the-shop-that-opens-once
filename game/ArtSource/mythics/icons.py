"""The later mythics' card icons, the trace each leaves (bake.py writes fish/<id>_icon.png), drawn a pixel at a time in
the palette of his drawing, inked as the game's icons are."""
import numpy as np

INK = (42, 27, 34)


def sprite(rows: list[str], pal: dict) -> np.ndarray:
    out = np.zeros((len(rows), len(rows[0]), 4), dtype=np.uint8)
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch in pal:
                out[y, x] = (*pal[ch], 255)
    return out


def naga_kabut() -> np.ndarray:
    """Naga Kabut's scale: a pearly jade shield of a scale, its ridge lit, the inside of a shell in its sheen."""
    return sprite([
        "...KKKKKK...",
        "..KPPHHMMK..",
        ".KPHHHMMMSK.",
        "KPHHRHMMSSDK",
        "KPHHRMMMSSDK",
        "KHHRMMMSSSDK",
        "KHRRMMSSSDDK",
        ".KRMMSSSDDK.",
        ".KMMSSSDDK..",
        "..KMSSDDK...",
        "...KSDDK....",
        "....KDK.....",
        ".....K......",
    ], {"K": INK, "P": (250, 208, 202), "H": (206, 240, 218), "R": (234, 154, 162), "M": (148, 210, 186), "S": (98, 168, 152), "D": (64, 126, 128)})


ICONS = {"naga_kabut": naga_kabut}
