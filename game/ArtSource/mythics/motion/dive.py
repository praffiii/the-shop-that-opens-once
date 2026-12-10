"""Tools for a whale that dives as one body: a clean pixel-art rotation (RotSprite: Scale2x three times, rotate,
sample back down) and a splash made of real ballistic water: a crown sheet, spray, mist and white water."""
import math
import numpy as np
from rig import W, H, mix


def scale2x(c):
    p = np.pad(c, 1, mode="edge")
    B, D, F, Hh, E = p[:-2, 1:-1], p[1:-1, :-2], p[1:-1, 2:], p[2:, 1:-1], c
    o = np.empty((c.shape[0] * 2, c.shape[1] * 2), c.dtype)
    o[0::2, 0::2] = np.where((D == B) & (B != F) & (D != Hh), D, E)
    o[0::2, 1::2] = np.where((B == F) & (B != D) & (F != Hh), F, E)
    o[1::2, 0::2] = np.where((D == Hh) & (D != B) & (Hh != F), D, E)
    o[1::2, 1::2] = np.where((Hh == F) & (D != Hh) & (B != F), F, E)
    return o


def rotsprite(img, mask, ang, pivot, ext=40):
    """Rotate the masked sprite by ang degrees about pivot, as pixel art. Its body is carried on past the canvas's
    right edge (mirrored) so turning it never shows a cut. Returns (rgb, mask) on the same canvas."""
    code = np.where(mask, (img[..., 0].astype(np.int64) << 16) | (img[..., 1].astype(np.int64) << 8) | img[..., 2] + 1, 0)
    code = np.concatenate([code, code[:, W - 1:W - 1 - ext:-1]], axis=1)
    hi = scale2x(scale2x(scale2x(code)))
    a = math.radians(ang)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float64) + .5
    dx, dy = xx - pivot[0], yy - pivot[1]
    sx = pivot[0] + dx * math.cos(a) + dy * math.sin(a)
    sy = pivot[1] - dx * math.sin(a) + dy * math.cos(a)
    ix, iy = np.floor(sx * 8).astype(int), np.floor(sy * 8).astype(int)
    ok = (ix >= 0) & (iy >= 0) & (ix < hi.shape[1]) & (iy < hi.shape[0])
    c = np.zeros((H, W), np.int64)
    c[ok] = hi[iy[ok], ix[ok]]
    m = c > 0
    c = c - 1
    rgb = np.stack([(c >> 16) & 255, (c >> 8) & 255, c & 255], -1).astype(np.uint8)
    return rgb, m


def _line(f, x0, y0, x1, y1, col, a, keep):
    n = int(max(abs(x1 - x0), abs(y1 - y0))) + 1
    for i in range(n):
        k = i / max(n - 1, 1)
        x, y = int(round(x0 + (x1 - x0) * k)), int(round(y0 + (y1 - y0) * k))
        if 0 <= x < W and 0 <= y < H and not keep[y, x]:
            f[y, x] = mix(f[y, x], col, a * (.45 + .55 * k))


def burst(f, age, x0, x1, wl, keep, n=200, power=1.0, seed=1, lean=0.0, tint=(150, 220, 230), rings=None):
    """Water thrown up from the sea between x0 and x1 at age seconds: a crown sheet of fast drops streaking up and
    out and falling back, each drop that lands pricking a ring; slow spray; and a hanging mist."""
    if age < 0:
        return
    rng = np.random.default_rng(seed)
    g = 230.0
    for i in range(n):
        x = rng.uniform(x0, x1)
        u = (x - (x0 + x1) / 2) / max((x1 - x0) / 2, 1)
        th = rng.normal(u * .8 + lean, .34)
        v = power * rng.uniform(55, 150) * (1.15 - .4 * abs(u))
        t0 = rng.uniform(0, .18)  # the sheet keeps tearing off for a moment
        a = age - t0
        if a < 0:
            continue
        vx, vy = v * math.sin(th), -v * math.cos(th)
        y0 = wl[int(min(max(x, 0), W - 1))] - 1
        px, py = x + vx * a, y0 + vy * a + .5 * g * a * a
        if py > y0 + 1:  # fallen back: a ring where it lands
            land = (-vy + math.sqrt(vy * vy + 2 * g * 1)) / g
            if rings is not None and a - land < .6 and i % 3 == 0:
                rings.append((x + vx * land, a - land))
            continue
        qa = max(a - (.03 if vy + g * a < 0 else .015), 0)
        qx, qy = x + vx * qa, y0 + vy * qa + .5 * g * qa * qa
        col = (238, 246, 255) if i % 4 else tint
        _line(f, qx, qy, px, py, col, .95 if a < .5 else .75, keep)
        if i % 3 == 0 and a < .5:  # the thick of the sheet, and fat drops at its head
            _line(f, qx + 1, qy, px + 1, py, (214, 232, 246), .75, keep)
            for ox, oy in ((0, 0), (1, 0), (0, 1), (1, 1)):
                xi, yi = int(px) + ox, int(py) + oy
                if 0 <= xi < W and 0 <= yi < H and not keep[yi, xi]:
                    f[yi, xi] = mix(f[yi, xi], (246, 251, 255), .95)
    for i in range(int(n * .6)):  # spray and mist: slow, drifting, hanging in the moonlight
        x = rng.uniform(x0 - 6, x1 + 6)
        v = power * rng.uniform(15, 55)
        th = rng.normal(lean, .7)
        a = age - rng.uniform(0, .3)
        life = rng.uniform(1.2, 2.6)
        if a < 0 or a > life:
            continue
        y0 = wl[int(min(max(x, 0), W - 1))] - 1
        px = x + v * math.sin(th) * a + 6 * a
        py = y0 - v * math.cos(th) * a + .5 * 40 * a * a
        xi, yi = int(px), int(py)
        if 0 <= xi < W and 0 <= yi < H and yi < y0 + 1 and not keep[yi, xi]:
            f[yi, xi] = mix(f[yi, xi], (210, 228, 246), .55 * (1 - a / life))


def white_water(f, age, x0, x1, wl, keep, T, life=2.4, seed=3):
    """A churned patch of white water spreading on the surface and breaking up into lace as it fades."""
    if age < 0 or age > life:
        return
    k = 1 - age / life
    c, hw = (x0 + x1) / 2, (x1 - x0) / 2 + age * 14
    for x in range(int(c - hw), int(c + hw) + 1):
        if not 0 <= x < W:
            continue
        e = max(0.0, 1 - abs(x - c) / hw)
        for dy in range(-2, 5):
            y = int(wl[x]) + dy
            if not 0 <= y < H or keep[y, x]:
                continue
            h = math.sin(x * 1.7 + dy * 2.3 + seed) * math.sin(x * .37 - T * 2 + dy) * .5 + .5
            if h < k * (e ** .5) * (1.1 - abs(dy - 1) * .18):
                f[y, x] = mix(f[y, x], (232, 244, 252) if dy < 2 else (160, 214, 228), .9 * k ** .5)


def dome(f, age, cx, hw, wl, keep, height, dur, T, seed=0, rag=1.0):
    """The mass of the splash: a ragged dome of white water heaved up over the strike, swelling, then slumping back
    and tearing into lace as it falls."""
    if age < 0 or age > dur * 1.5:
        return
    k = age / dur
    hh = height * (math.sin(math.pi * min(k, 1)) ** .6 if k < 1 else 0)
    if k > .5:  # it slumps: lower and wider, full of holes
        hh = height * max(0.0, math.sin(math.pi * min(k, 1)) ** .6)
    width = hw * (1 + .9 * k)
    holes = max(0.0, (k - .45) / 1.05)
    for x in range(int(cx - width) - 1, int(cx + width) + 2):
        if not 0 <= x < W:
            continue
        u = (x - cx) / width
        if abs(u) >= 1:
            continue
        rg = 1 + rag * (.22 * math.sin(x * 1.3 + seed) + .14 * math.sin(x * 3.1 - T * 9 + seed)) + (1 - rag) * .12 * math.sin(x * .21 + seed)
        top = hh * (1 - u * u) ** .55 * rg
        w0 = int(wl[x])
        for y in range(int(w0 - top), w0 + 2):
            if not 0 <= y < H or keep[y, x]:
                continue
            d = (w0 - y) / max(top, 1)  # 1 at its crest, 0 at the sea
            n = (math.sin(x * 2.9 + y * 1.7 + seed) * math.sin(x * .7 - y * 2.3 + T * 5) + 1) / 2
            if n < holes * (1.2 - .5 * d):
                continue
            col = (244, 250, 255) if d > .82 or y <= w0 - top + 1.5 else (206, 230, 246) if d > .35 else (150, 206, 226)
            if abs(u) > .8:
                col = (180, 216, 236)
            f[y, x] = mix(f[y, x], col, .92 - .3 * holes)


def clumps(f, age, x0, x1, wl, keep, n=60, power=1.0, seed=1, lean=0.0, rings=None):
    """The body of the splash: lumps of water heaved up, lit by the moon on their upper left and shadowed below,
    flying out in arcs, tearing smaller as they fly, and dropping back into the sea."""
    if age < 0:
        return
    rng = np.random.default_rng(seed)
    g = 200.0
    items = []
    for i in range(n):
        x = rng.uniform(x0, x1)
        u = (x - (x0 + x1) / 2) / max((x1 - x0) / 2, 1)
        th = rng.normal(u * .75 + lean, .28)
        v = power * rng.uniform(35, 115) * (1.1 - .35 * abs(u))
        r0 = rng.uniform(1.6, 4.6) * (.75 + .35 * power) * (1.2 - .5 * abs(u))
        a = age - rng.uniform(0, .14)
        if a < 0:
            continue
        vx, vy = v * math.sin(th), -v * math.cos(th)
        y0 = wl[int(min(max(x, 0), W - 1))]
        px, py = x + vx * a, y0 + vy * a + .5 * g * a * a
        r = r0 * max(0.0, 1 - a / rng.uniform(1.1, 1.8))
        if py > y0:
            land = -2 * vy / g
            if rings is not None and a - land < .6:
                rings.append((x + vx * land, a - land))
            continue
        if r < .7:
            continue
        sp = math.hypot(vx, vy + g * a)
        items.append((r, px, py, vx / max(sp, 1), (vy + g * a) / max(sp, 1), 1 + min(sp / 70, 1.3)))
    for r, px, py, cx, cy, e in sorted(items, reverse=True):
        ri = int(math.ceil(r * e)) + 1
        for yy in range(int(py) - ri, int(py) + ri + 1):
            for xx in range(int(px) - ri, int(px) + ri + 1):
                if not (0 <= xx < W and 0 <= yy < H) or keep[yy, xx]:
                    continue
                dx, dy = xx + .5 - px, yy + .5 - py
                al = dx * cx + dy * cy
                al = al / e if al < 0 else al / (1 + (e - 1) * .3)  # stretched back along its flight, round at its head
                d = math.hypot(al, -dx * cy + dy * cx)
                if d > r:
                    continue
                s = (dx + dy) / max(r, 1)
                col = (248, 252, 255) if s < -.45 else (150, 198, 224) if s > .5 else (212, 233, 248)
                if d > r - .8 and r > 2:
                    col = (118, 166, 204) if s > -.2 else (196, 222, 242)
                f[yy, xx] = col


def bend(img, mask, theta, pivot, ext=40, box=(30, 170, 150)):
    """Bend the masked sprite along its spine, as pixel art: theta(s) gives the spine's angle in degrees at s pixels
    left of the pivot (positive lifts). Each point keeps its distance from the spine, so the body curves like a body
    instead of turning like a board. Scale2x x3 first, then each fine sample is carried to where the curve puts it and
    the sample nearest each pixel's centre wins."""
    y0, y1, x0 = box
    code = np.where(mask, (img[..., 0].astype(np.int64) << 16) | (img[..., 1].astype(np.int64) << 8) | img[..., 2] + 1, 0)
    code = np.concatenate([code, code[:, W - 1:W - 1 - ext:-1]], axis=1)[y0:y1, x0:]
    hi = scale2x(scale2x(scale2x(code)))
    ys, xs = np.nonzero(hi)
    c = hi[ys, xs]
    sx, sy = x0 + (xs + .5) / 8, y0 + (ys + .5) / 8
    # the spine: integrate its direction leftward from the pivot
    smax = int(pivot[0] - x0) + 2
    grid = np.arange(0, smax * 8 + 1) / 8
    th = np.radians(theta(grid))
    X = pivot[0] - np.concatenate([[0], np.cumsum(np.cos(th[:-1]) / 8)])
    Y = pivot[1] - np.concatenate([[0], np.cumsum(np.sin(th[:-1]) / 8)])
    s = pivot[0] - sx
    i = np.clip(np.round(s * 8).astype(int), 0, len(grid) - 1)
    beyond = s < 0  # right of the pivot: it turns with the spine's root
    t_ = th[i]
    off = sy - pivot[1]
    fx = np.where(beyond, pivot[0] + (sx - pivot[0]) * np.cos(t_) - off * np.sin(t_), X[i] - off * np.sin(t_))
    fy = np.where(beyond, pivot[1] + (sx - pivot[0]) * np.sin(t_) + off * np.cos(t_), Y[i] + off * np.cos(t_))
    ix, iy = np.floor(fx).astype(int), np.floor(fy).astype(int)
    ok = (ix >= 0) & (iy >= 0) & (ix < W) & (iy < H)
    ix, iy, fx, fy, c = ix[ok], iy[ok], fx[ok], fy[ok], c[ok]
    d = (fx - ix - .5) ** 2 + (fy - iy - .5) ** 2
    o = np.argsort(-d)
    out = np.zeros((H, W), np.int64)
    out[iy[o], ix[o]] = c[o]
    m = out > 0
    out = out - 1
    rgb = np.stack([(out >> 16) & 255, (out >> 8) & 255, out & 255], -1).astype(np.uint8)
    return rgb, m


def bend_point(p, theta, pivot):
    """Where bend() carries one point."""
    s = pivot[0] - p[0]
    grid = np.arange(0, max(s, 0) * 8 + 1) / 8
    th = np.radians(theta(grid))
    x = pivot[0] - np.sum(np.cos(th[:-1])) / 8
    y = pivot[1] - np.sum(np.sin(th[:-1])) / 8
    off = p[1] - pivot[1]
    return x - off * math.sin(th[-1]), y + off * math.cos(th[-1])


# --- the whole whale, laid along a spine -------------------------------------------------------------------------
GX = np.arange(-320.0, 640.0, .25)  # whale-space x, along its length


def spine_angles(phi, x_anchor, at):
    """A spine from its angle along the length (radians, the head-to-tail direction; 0 points right, positive turns
    down) pinned so whale x = x_anchor sits at screen point at. Returns X, Y, PHI over GX."""
    c = np.concatenate([[0], np.cumsum(np.cos(phi[:-1]) * .25)])
    d = np.concatenate([[0], np.cumsum(np.sin(phi[:-1]) * .25)])
    i = int(round((x_anchor - GX[0]) * 4))
    return at[0] + c - c[i], at[1] + d - d[i], phi


def spine_path(path, a_head):
    """A spine that follows a path (dense (N, 2) points, listed tail end first, the head travelling along it): the
    head sits a_head along it and each point of the body the same distance behind as along the whale."""
    seg = np.hypot(*np.diff(path, axis=0).T)
    arc = np.concatenate([[0], np.cumsum(seg)])
    a = a_head - (GX - 198.0)
    X = np.interp(a, arc, path[:, 0])
    Y = np.interp(a, arc, path[:, 1])
    tx = np.interp(a, arc[1:], np.diff(path[:, 0]) / np.maximum(seg, 1e-6))
    ty = np.interp(a, arc[1:], np.diff(path[:, 1]) / np.maximum(seg, 1e-6))
    lo, hi = a < 0, a > arc[-1]  # past either end: carry straight on
    X = np.where(lo, path[0, 0] + a * tx, np.where(hi, path[-1, 0] + (a - arc[-1]) * tx, X))
    Y = np.where(lo, path[0, 1] + a * ty, np.where(hi, path[-1, 1] + (a - arc[-1]) * ty, Y))
    return X, Y, np.arctan2(-ty, -tx)


def spine_at(spine, x, off=0.0):
    """Where whale point (x, spine_y + off) lands."""
    X, Y, P = spine
    i = int(np.clip(round((x - GX[0]) * 4), 0, len(GX) - 1))
    return X[i] - off * math.sin(P[i]), Y[i] + off * math.cos(P[i])


def lay(rgba, spine, spine_y):
    """The whole-whale texture laid along a spine, as pixel art: Scale2x twice, then every fine sample carried to its
    place on the curve, the sample nearest each screen pixel's centre winning. Returns (rgb, mask)."""
    m = rgba[..., 3] > 0
    code = np.where(m, (rgba[..., 0].astype(np.int64) << 16) | (rgba[..., 1].astype(np.int64) << 8)
                    | rgba[..., 2] + 1, 0)
    hi = scale2x(scale2x(code))
    ys, xs = np.nonzero(hi)
    c = hi[ys, xs]
    wx, wy = (xs + .5) / 4, (ys + .5) / 4
    X, Y, P = spine
    i = np.clip(np.round((wx - GX[0]) * 4).astype(int), 0, len(GX) - 1)
    o = wy - spine_y
    fx, fy = X[i] - o * np.sin(P[i]), Y[i] + o * np.cos(P[i])
    ix, iy = np.floor(fx).astype(int), np.floor(fy).astype(int)
    ok = (ix >= 0) & (iy >= 0) & (ix < W) & (iy < H)
    ix, iy, fx, fy, c = ix[ok], iy[ok], fx[ok], fy[ok], c[ok]
    o = np.argsort(-((fx - ix - .5) ** 2 + (fy - iy - .5) ** 2))
    out = np.zeros((H, W), np.int64)
    out[iy[o], ix[o]] = c[o]
    mm = out > 0
    out = out - 1
    return np.stack([(out >> 16) & 255, (out >> 8) & 255, out & 255], -1).astype(np.uint8), mm


def carry(rgb, mask, line, s_line, spine):
    """A sprite posed along one line (dense (N, 2) points head first, s_line their arc lengths from the head) carried
    onto a spine over GX (its head at GX = 198), as pixel art: Scale2x twice, each fine sample found by its arc length
    along the line and its offset across it, put down at the same place on the spine, the sample nearest each screen
    pixel's centre winning. Returns (rgb, mask)."""
    from scipy.spatial import cKDTree
    code = np.where(mask, (rgb[..., 0].astype(np.int64) << 16) | (rgb[..., 1].astype(np.int64) << 8) | rgb[..., 2] + 1, 0)
    hi = scale2x(scale2x(code))
    ys, xs = np.nonzero(hi)
    c = hi[ys, xs]
    px, py = (xs + .5) / 4, (ys + .5) / 4
    _, i = cKDTree(line).query(np.stack([px, py], 1))
    d = np.gradient(line, axis=0)
    d /= np.maximum(np.hypot(d[:, 0], d[:, 1]), 1e-9)[:, None]
    rx, ry = px - line[i, 0], py - line[i, 1]
    s = s_line[i] + rx * d[i, 0] + ry * d[i, 1] * ((i == 0) | (i == len(line) - 1))
    s = np.where((i == 0) | (i == len(line) - 1), s, s_line[i])
    o = -rx * d[i, 1] + ry * d[i, 0]
    X, Y, P = spine
    j = np.clip(np.round((198.0 + s - GX[0]) * 4).astype(int), 0, len(GX) - 1)
    fx, fy = X[j] - o * np.sin(P[j]), Y[j] + o * np.cos(P[j])
    ix, iy = np.floor(fx).astype(int), np.floor(fy).astype(int)
    ok = (ix >= 0) & (iy >= 0) & (ix < W) & (iy < H)
    ix, iy, fx, fy, c = ix[ok], iy[ok], fx[ok], fy[ok], c[ok]
    k = np.argsort(-((fx - ix - .5) ** 2 + (fy - iy - .5) ** 2))
    out = np.zeros((H, W), np.int64)
    out[iy[k], ix[k]] = c[k]
    mm = out > 0
    out = out - 1
    return np.stack([(out >> 16) & 255, (out >> 8) & 255, out & 255], -1).astype(np.uint8), mm
