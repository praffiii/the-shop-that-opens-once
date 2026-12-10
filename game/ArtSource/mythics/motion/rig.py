"""Mock: brings the four mythics' baked risen paintings to life with a soft-bone warp (no repainting).

Each mythic gets parts (soft masks over its painting) and per-frame poses: rotations about pivots, whose angle can grow
along a part (a bend or a curl), and shifts. A frame samples the painting back through the summed pose (nearest pixel,
so it stays crisp pixel art). Anything moved under the sea row is hidden, so rising and sinking read as water.
"""
import json
import math
import pathlib
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter

ROOT = pathlib.Path(__file__).resolve().parents[3]  # game/
FISH = ROOT / "Assets/Resources/Art/fish"
BG = ROOT / "ArtSource/mythics/bg"
OUT = pathlib.Path(__import__("tempfile").gettempdir()) / "mythic-frames"  # previews only
W, H, FPS = 320, 180, 15
YY, XX = np.mgrid[0:H, 0:W].astype(np.float32)


def load(name):
    meta = json.loads((FISH / f"{name}.json").read_text())
    img = np.array(Image.open(FISH / f"{name}.png").convert("RGBA"))
    return meta, img


def risen_layer(myth):
    meta, img = load(f"{myth}_risen")
    layer = np.zeros((H, W, 4), np.uint8)
    x, y, w, h = meta["x"], meta["y"], meta["w"], meta["h"]
    layer[y:y + h, x:x + w] = img[:, :w]
    return layer, meta


def poly(pts, soft=1.5):
    im = Image.new("L", (W, H), 0)
    ImageDraw.Draw(im).polygon([(float(a), float(b)) for a, b in pts], fill=255)
    m = np.asarray(im, np.float32) / 255
    return np.clip(gaussian_filter(m, soft) * 1.15, 0, 1) if soft else m


def along(a, b):
    """0 at a, 1 at b: each pixel's progress along the segment a-b."""
    (ax, ay), (bx, by) = a, b
    dx, dy = bx - ax, by - ay
    return np.clip(((XX - ax) * dx + (YY - ay) * dy) / (dx * dx + dy * dy), 0, 1)


def smooth(t, a, b):
    k = min(max((t - a) / (b - a), 0), 1)
    return k * k * (3 - 2 * k)


def back_out(k, c=1.4):
    k = min(max(k, 0), 1)
    return 1 + (c + 1) * (k - 1) ** 3 + c * (k - 1) ** 2


class Pose:
    def __init__(self):
        self.dx = np.zeros((H, W), np.float32)
        self.dy = np.zeros((H, W), np.float32)

    def rot(self, w, pivot, deg):
        """Rotates what w covers about pivot by w * deg (deg > 0 turns clockwise on screen)."""
        a = -np.radians(deg) * w  # sample back: the inverse turn
        px, py = pivot
        rx, ry = XX - px, YY - py
        c, s = np.cos(a), np.sin(a)
        self.dx += rx * c - ry * s - rx
        self.dy += rx * s + ry * c - ry
        return self

    def shift(self, w, x, y):
        self.dx -= w * x
        self.dy -= w * y
        return self

    def render(self, layer, water, sea_alpha=1.0, under=None):
        qx = np.rint(XX + self.dx).astype(int)
        qy = np.rint(YY + self.dy).astype(int)
        ok = (qx >= 0) & (qx < W) & (qy >= 0) & (qy < H)
        out = np.zeros_like(layer)
        out[ok] = layer[qy[ok], qx[ok]]
        # the painting's own sea rows (foam, what is under) stay put and come in as he is up
        sea = YY >= water
        moved_down = ok & sea & (qy < water - 1)
        out[moved_down] = 0  # what sank under the sea row is hidden
        out[ok & ~sea & (qy >= water)] = 0  # nor is the sea's own foam lifted up into the air with him
        own = sea & ~moved_down
        src_sea = layer.copy()
        src_sea[:water] = 0
        if sea_alpha < 1:
            src_sea[..., 3] = (src_sea[..., 3] * sea_alpha).astype(np.uint8)
        put = own & (src_sea[..., 3] > 0) & (out[..., 3] == 0)
        out[put] = src_sea[put]
        if under is not None:
            out[under] = 0
        return out


def over(bg, layer):
    a = layer[..., 3:4].astype(np.float32) / 255
    return (bg * (1 - a) + layer[..., :3] * a).astype(np.uint8)


def splash(frame, t, xs, y, n=40, seed=1, life=1.1, colors=((236, 242, 246), (196, 214, 228))):
    """Droplets thrown up off the sea row y between xs, t seconds after he broke it."""
    if t < 0 or t > life + .6:
        return frame
    rng = np.random.default_rng(seed)
    for i in range(n):
        x0 = rng.uniform(*xs)
        vx, vy = rng.uniform(-28, 28), rng.uniform(-95, -45)
        t0 = rng.uniform(0, .5)
        k = t - t0
        if k < 0 or k > life:
            continue
        x, yy = x0 + vx * k, y + vy * k + 120 * k * k
        if yy > y:
            continue
        c = colors[i % len(colors)]
        for ox, oy in ((0, 0), (0, 1)) if i % 3 == 0 else ((0, 0),):
            xi, yi = int(round(x)) + ox, int(round(yy)) + oy
            if 0 <= xi < W and 0 <= yi < H:
                frame[yi, xi] = c
    return frame


def save_strip(name, frames):
    d = OUT / name
    d.mkdir(parents=True, exist_ok=True)
    for f in d.glob("*.png"):
        f.unlink()
    for i, f in enumerate(frames):
        Image.fromarray(f).save(d / f"{i:04d}.png")


def gaze_frames(myth):
    meta, img = load(f"{myth}_gaze")
    return [img[:, i * W:(i + 1) * W, :3] for i in range(meta["frames"])]


def gaze_frame(g):
    return 0 if g < .35 else 1 if g < 1.3 else 2 if g < 2 else 3 if g < 2.6 else 4 if g < 2.75 else 1


def painter(module):
    sys.path.insert(0, str(ROOT / "ArtSource/mythics"))
    import importlib
    return importlib.import_module(module)


def apply_tints(frame, tints, amount):
    """The mist the painter laid as flat tints, each (mask, colour, alpha), scaled by amount."""
    if amount <= 0:
        return frame
    f = frame.astype(np.float32)
    for m, col, a in tints:
        a *= amount
        f[m] = f[m] * (1 - a) + np.array(col, np.float32) * a
    return np.clip(f, 0, 255).astype(np.uint8)


def split_mist(mod, fog_cols, creature_fns):
    """Paints mod once, keeping its fog tints aside: (creature layer RGBA, tints before him, tints after him)."""
    bg = np.array(Image.open(mod.BG_PATH).convert("RGB"), dtype=np.uint8)
    pre, post, started = [], [], [False]
    real = mod.blend_flat

    def blend(canvas, mask, col, alpha, protect=None):
        if tuple(col) in fog_cols:
            m = mask & (~protect) if protect is not None else mask
            (post if started[0] else pre).append((m.copy(), col, alpha))
            return
        real(canvas, mask, col, alpha, protect)

    mod.blend_flat = blend
    for name in creature_fns:
        fn = getattr(mod, name)

        def wrapped(*a, _fn=fn, **k):
            started[0] = True
            return _fn(*a, **k)
        setattr(mod, name, wrapped)
    canvas, hook = mod.paint()
    painted = np.any(canvas != bg, axis=2)
    layer = np.dstack([canvas, np.where(painted, 255, 0).astype(np.uint8)])
    layer[~painted] = 0
    return layer, pre, post, bg


# ---------------------------------------------------------------- the world around him, alive

from scipy.ndimage import label, uniform_filter

HORIZON = 77
JETTY = (XX < 214) & (YY > 86) & (YY < 166)  # the jetty, the boat and the ants sit on the sea here: never rippled


def lum(a):
    return a[..., :3].astype(np.float32) @ np.array([.299, .587, .114], np.float32)


def fill_rows(img, mask):
    """Each masked run filled across from the unmasked pixels left and right of it, row by row."""
    out = img.astype(np.float32).copy()
    xs = np.arange(W)
    for y in np.nonzero(mask.any(axis=1))[0]:
        keep = ~mask[y]
        for ch in range(3):
            out[y, ~keep, ch] = np.interp(xs[~keep], xs[keep], out[y, keep, ch])
    return out.astype(np.uint8)


def mix(a, b, k):
    return (a.astype(np.float32) * (1 - k) + np.asarray(b, np.float32) * k).astype(np.uint8)


class Env:
    """The painted background, moving: sea shimmer and glints, drifting clouds, twinkling stars, the lighthouse turning,
    the jetty lamp flickering, gulls, a falling star, morning mist; and the sea answering him (rings, drips)."""

    def __init__(self, bg, night=False, clouds=(), lamp=None, road=None, birds=0, meteor=None, mist=False,
                 ring_col=(236, 244, 250), startle=None):
        self.bg, self.night, self.lamp, self.road, self.birds, self.meteor, self.mist = bg, night, lamp, road, birds, meteor, mist
        self.ring_col = np.array(ring_col, np.float32)
        L = lum(bg)
        sky = YY < HORIZON
        cloud = np.zeros((H, W), bool)
        for x0, y0, x1, y1, d in clouds:
            box = (XX >= x0) & (XX < x1) & (YY >= y0) & (YY < y1)
            base = np.array([np.median(L[y, (XX[y] < x0) | (XX[y] >= x1)]) for y in range(H)])[:, None]
            cloud |= box & (L > base + d)
        lab, n = label(cloud)
        sizes = np.bincount(lab.ravel())
        cloud &= sizes[lab] >= 6
        self.cloud = cloud
        star = np.zeros((H, W), bool)
        if night:
            star = sky & ~cloud & (L > uniform_filter(L, 5) + 14) & (YY < HORIZON - 6)
            lab, n = label(star)
            star &= np.bincount(lab.ravel())[lab] <= 3
            star &= ~((XX > 85) & (XX < 110) & (YY > 30))  # not the lighthouse
        self.star = star
        self.startle = startle
        self.clean = fill_rows(bg, cloud | star)
        rng = np.random.default_rng(4)
        self.star_ph = rng.uniform(0, 2 * np.pi, (H, W)).astype(np.float32)
        self.star_w = rng.uniform(1.5, 5, (H, W)).astype(np.float32)
        # the lighthouse: its lamp and, at night, the beam it throws to the right
        box = (XX > 88) & (XX < 106) & (YY > 34) & (YY < 58)
        self.lamp_px = box & (L > 205) & night
        base = lum(self.clean)
        self.beam = night & sky & (XX >= 104) & (XX < 200) & (YY > 41) & (YY < 50) & (L > uniform_filter(base, (1, 31)) + 6) & ~cloud & ~star
        open_sea = np.median(bg[:, 230:].astype(np.float32), axis=1)[:, None, :]
        solid = JETTY & (np.abs(bg.astype(np.float32) - open_sea).sum(axis=2) > 70)
        lab, n = label(solid)
        solid &= np.bincount(lab.ravel())[lab] >= 25  # the sea's own specks are not the jetty
        from scipy.ndimage import binary_dilation
        self.solid = binary_dilation(solid) & JETTY
        def box(x0, y0, x1, y1):
            return (XX >= x0) & (XX < x1) & (YY >= y0) & (YY < y1)
        # Satria and his friend (each breathes, and hops when he breaks the sea), and the boat (bobbing)
        self.ants = [solid & box(102, 84, 131, 120), solid & box(162, 84, 192, 120)]
        self.boat = solid & (box(5, 134, 92, 161) | box(46, 97, 52, 116) | box(46, 123, 52, 134))
        self.clean = fill_rows(self.clean, self.boat | self.ants[0] | self.ants[1])

    def ripple(self, img, top, keep, T):
        """Rows from top down shimmer sideways, more toward us; pixels in keep never move or get sampled."""
        out = img.copy()
        for y in range(top, H):
            k = (y - HORIZON) / (H - HORIZON)
            a = .45 + 1.7 * k
            d = a * math.sin(.93 * y + 2.6 * T) + .55 * a * math.sin(.29 * y - 1.7 * T + 1.3)
            d += .4 * math.sin(.05 * y + 0.7 * T)  # a slow swell
            dx = int(round(d))
            if dx == 0:
                continue
            src = np.clip(np.arange(W) + dx, 0, W - 1)
            ok = ~keep[y] & ~keep[y, src]
            out[y, ok] = img[y, src[ok]]
        return out

    def at(self, T):
        f = self.clean.copy()
        # clouds drift right
        if self.cloud.any():
            dx = int(T * 1.3)
            ys, xs = np.nonzero(self.cloud)
            xd = xs + dx
            ok = xd < W
            f[ys[ok], xd[ok]] = self.bg[ys[ok], xs[ok]]
        # stars twinkle, each on its own beat
        if self.night:
            ys, xs = np.nonzero(self.star)
            k = np.clip(.45 + .7 * np.sin(self.star_w[ys, xs] * T + self.star_ph[ys, xs]), 0, 1)
            f[ys, xs] = mix(self.clean[ys, xs], self.bg[ys, xs], k[:, None])
        # the lighthouse turns: its beam sweeps in and out, its lamp brightens as it faces us
        b = .5 + .5 * math.cos(2 * math.pi * T / 4.2)
        if self.beam.any():
            f[self.beam] = mix(self.clean[self.beam], self.bg[self.beam], b)
        f[self.lamp_px] = mix(self.bg[self.lamp_px] * .55, self.bg[self.lamp_px], .3 + .7 * b)
        def put(mask, dy):
            ys, xs = np.nonzero(mask)
            yd = ys + dy
            ok = (yd >= 0) & (yd < H)
            f[yd[ok], xs[ok]] = self.bg[ys[ok], xs[ok]]
        put(self.boat, int(round(.9 * math.sin(2 * math.pi * T / 3.1))))
        for i, ant in enumerate(self.ants):
            dy = -1 if math.sin(2 * math.pi * T / (1.5 + .3 * i) + i * 2) > .55 else 0  # a breath
            if self.startle is not None:
                for n in range(2):  # two startled hops
                    k = (T - self.startle - i * .12 - n * .4) / .32
                    if 0 <= k <= 1:
                        dy = -int(round(5 * (1 - n * .4) * math.sin(math.pi * k)))
            put(ant, dy)
        # the jetty lamp flickers its glow onto the dark
        if self.lamp:
            lx, ly = self.lamp
            fl = .14 + .05 * math.sin(T * 11) + .04 * math.sin(T * 23.7 + 1)
            g = np.exp(-((XX - lx) ** 2 + (YY - ly) ** 2) / (2 * 9 ** 2)) * fl
            f = np.clip(f + g[..., None] * np.array([255, 200, 110]), 0, 255).astype(np.uint8)
        return f

    def finish(self, f, T, body, water=H, contacts=(), drips=(), ripple=True):
        """Over a frame with him in it (body: his pixels): his own sea shimmering, glints, the sea's rings round him,
        drips off him, gulls, a falling star, mist."""
        if ripple:
            f = self.ripple(f, HORIZON, body | self.solid, T)
        # glints come and go across the open sea, thicker on the sun's or moon's road
        rng = np.random.default_rng(int(T * 10))
        for i in range(40):
            if self.road and i < 26:
                rx, rw = self.road
                x = int(rng.normal(rx, rw))
            else:
                x = int(rng.uniform(0, W))
            y = int(HORIZON + 2 + rng.uniform(0, 1) ** 1.6 * (H - HORIZON - 3))
            if 0 <= x < W - 1 and not body[y, x] and not self.solid[y, x]:
                w = 2 if y > 120 else 1
                f[y, x:x + w] = mix(f[y, x:x + w], (250, 252, 255), .75 if not self.night else .55)
        for cx, cy, hw, per in contacts:
            for n in range(2):
                age = (T + n * per / 2 + cx * .37) % per
                self.ring(f, cx, cy, hw + age * 9, 1 + age * 2.2, .7 * (1 - age / per), body)
        for x, y, per, ph in drips:
            age = (T + ph) % per
            yy = y + .5 * 170 * age * age
            if yy < water:
                if 0 <= int(yy) < H and not body[int(yy), int(x)]:
                    f[int(yy), int(x)] = mix(f[int(yy), int(x)], self.ring_col, .9)
            else:
                hit = age - math.sqrt(2 * (water - y) / 170)
                if hit < .7:
                    self.ring(f, x, water, 1 + hit * 9, .6 + hit * 1.6, .8 * (1 - hit / .7), body)
        for i in range(self.birds):
            x = (T * (11 + 3 * i) + 90 * i) % (W + 40) - 20
            y = 14 + 9 * i + 2 * math.sin(T * 1.3 + i)
            up = int(T * 5 + i * 2) % 2 == 0
            pts = [(-2, -1), (2, -1), (-1, 0), (1, 0), (0, 0)] if up else [(-2, 1), (2, 1), (-1, 0), (1, 0), (0, 0)]
            for ox, oy in pts:
                xi, yi = int(x) + ox, int(y) + oy
                if 0 <= xi < W and 0 <= yi < H and not body[yi, xi]:
                    f[yi, xi] = (70, 82, 96)
        if self.meteor:
            t0, x0, y0 = self.meteor
            k = (T - t0) / .55
            if 0 <= k <= 1:
                for j in range(6):
                    xi, yi = int(x0 - 60 * k + j * 2), int(y0 + 22 * k - j * .7)
                    if 0 <= xi < W and 0 <= yi < HORIZON and not body[yi, xi]:
                        f[yi, xi] = mix(f[yi, xi], (240, 244, 255), 1 - j / 6)
        if self.mist:
            n = np.sin(XX * .045 - T * .55 + YY * .31) + 1.2 * np.sin(XX * .017 + T * .23 + YY * .11) + .5 * np.sin(YY * .7)
            a = np.floor(np.clip(n - .9, 0, 1.6) / .55) * .11  # stepped, so it stays pixel strata
            a *= (YY > 48) & (YY < 112)
            f = (f * (1 - a[..., None]) + np.array([238, 236, 230]) * a[..., None]).astype(np.uint8)
        return f

    def ring(self, f, cx, cy, rx, ry, k, body):
        if k <= 0:
            return
        for i in range(int(rx * 6) + 8):
            th = 2 * math.pi * i / (int(rx * 6) + 8)
            x, y = int(round(cx + rx * math.cos(th))), int(round(cy + ry * math.sin(th)))
            if 0 <= x < W and 0 <= y < H and y >= HORIZON and not body[y, x] and ((x + y) % 2 == 0 or k > .4):
                f[y, x] = mix(f[y, x], self.ring_col, min(1, k))

    def compose(self, frame, T, painted, body, **k):
        """painted: what his painting covers (laid over the living background); body: what of it is him, kept still."""
        return self.finish(np.where(painted[..., None], frame, self.at(T)), T, body, **k)


def film(myth, env, frame, rise, idle, leave):
    g = gaze_frames(myth)
    plan = [("rise", i / FPS) for i in range(int(rise * FPS))] + [("idle", i / FPS) for i in range(int(idle * FPS))]
    plan += [("gaze", i / FPS) for i in range(int(3 * FPS))] + [("leave", i / FPS) for i in range(int(leave * FPS))]
    plan += [("empty", i / FPS) for i in range(int(1 * FPS))]
    out = []
    for i, (ph, t) in enumerate(plan):
        T = i / FPS
        if ph == "gaze":
            out.append(g[gaze_frame(t)])
        elif ph == "empty":
            out.append(env.finish(env.at(T), T, np.zeros((H, W), bool)))
        else:
            out.append(frame(ph, t, T))
    save_strip(myth, out)
    print(myth, len(out))
    return out


def contacts_of(body, water, per=2.2, min_w=3):
    """Where his body meets the sea row: (centre x, row, half width, period) for each run of columns."""
    row = body[max(water - 2, 0)] | body[max(water - 1, 0)]
    out, x = [], 0
    while x < W:
        if row[x]:
            s = x
            while x < W and row[x]:
                x += 1
            if x - s >= min_w:
                out.append(((s + x) / 2, water, (x - s) / 2, per))
        x += 1
    return out
