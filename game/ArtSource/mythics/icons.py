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


def si_mata_malam() -> np.ndarray:
    """Si Mata Malam's sucker rings: three round marks pressed into a weathered plank of the lantern post."""
    return sprite([
        "KKKKKKKKKKKK",
        "KWWWWWWWWWWK",
        "KWWRRRWWWWWK",
        "KWRSDSRWWWWK",
        "KWRDPDRWWWWK",
        "KWRSDSRRRWWK",
        "KWWRRRRSDRWK",
        "KWWWWWRDPDRK",
        "KWWWWWRSDRWK",
        "KWRRRWWRRWWK",
        "KWRDRWWWWWWK",
        "KWWRWWWWWWWK",
        "KKKKKKKKKKKK",
    ], {"K": INK, "W": (176, 160, 134), "R": (198, 128, 156), "S": (238, 196, 204), "D": (122, 62, 98), "P": (34, 20, 46)})


def lentera_laut() -> np.ndarray:
    """Lentera Laut's jar: a stoppered glass jar of sea water glowing soft cyan, a gold glint in it like its lights."""
    return sprite([
        "....KKKK....",
        "...KBBBBK...",
        "....KCCK....",
        "...KGGGGK...",
        "..KGLLLLGK..",
        ".KGLLHLLLWK.",
        ".KGLHYHLLWK.",
        ".KGLLHLLLWK.",
        ".KGLLLLLLWK.",
        ".KGMLLLLMWK.",
        ".KGMMMMMMWK.",
        "..KGGGGGGK..",
        "...KKKKKK...",
    ], {"K": INK, "B": (150, 104, 66), "C": (196, 150, 98), "G": (122, 168, 196), "W": (214, 236, 246), "L": (112, 226, 222),
        "H": (186, 250, 238), "Y": (252, 232, 150), "M": (58, 150, 170)})


ICONS = {"naga_kabut": naga_kabut, "si_mata_malam": si_mata_malam, "lentera_laut": lentera_laut}
