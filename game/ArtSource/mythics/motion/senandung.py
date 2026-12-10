"""Senandung Senja in motion, as Praffi chose from the mock (2026-12-10): no rock. She comes up in the open sea off the
jetty's end and treads water upright while she sings, her tail swaying under the gold water and her fluke now and then
flicked up behind her; the song over, she looks at Satria; then she leaps like a dolphin, one body in one arc, head
first, her tail last, slapping the sea.

Her painter's frames (senandung_senja_whole) are laid on an upright body along a spine (dive.carry). Four parts, each
a function of seconds into it: come (once), sing and look (each a loop that ends where it began, so either can follow
the other), and dive (once).
"""
import math
import sys

from rig import *  # noqa: F403  the dusk sea and its env
from dive import GX, spine_angles, spine_path, spine_at, carry, burst, white_water, dome, clumps

MYTH = "senandung_senja"
mod = painter(MYTH)
LW = painter("senandung_senja_whole")
BG0 = np.array(Image.open(mod.BG_PATH).convert("RGB"))
env = Env(BG0, clouds=[(0, 0, 320, 40, 6)], road=(262, 6), birds=2)
PROTECT = mod.build_foreground_mask(BG0)
_, _, WL = mod._scene()
WATER = 150
ABOVE = YY < WL[None, :]
LINE, SL = LW.rest_line()
SPR = {i: LW.sprite(i) for i in range(6)}
SUB = np.array(mod.SEA_SUB_BODY, float)
WARM = np.array([255, 214, 186], float)
S = GX - 198.0

# the parts' lengths (s); the loops are whole periods of her bob (2.6 s), her song's frames (1.3 s) and her tail's sway
COME, SING, LOOK, DIVE = 2.4, 10.4, 2.6, 4.0
STEP = 1.3 / 4  # one singing frame


def dense(pts, step=.5):
    out = [np.array(pts[0], float)]
    for a, b in zip(pts, pts[1:]):
        a, b = np.array(a, float), np.array(b, float)
        n = max(1, int(np.hypot(*(b - a)) / step))
        out += [a + (b - a) * k / n for k in range(1, n + 1)]
    return np.array(out)


def smooth_pts(pts):
    return dense(mod.catmull_rom(pts, steps=14))


def arclen(p):
    return float(np.hypot(*np.diff(p, axis=0).T).sum())


HIP_I = int(np.argmin(np.hypot(*(LINE - (268, 119)).T)))
HIP_S = float(SL[HIP_I])


def _dive_sprite():
    """Frame 4's face (looking at Satria) with frame 0's reaching arm: how she leaps."""
    r4, m4 = SPR[4]
    r0, m0 = SPR[0]
    arm = m0 & ~m4 & (YY < 104)
    low = (YY >= 100) & (XX < 263) & (YY < 128)
    rgb, m = r4.copy(), m4 | arm
    rgb[arm] = r0[arm]
    rgb[low], m[low] = r0[low], m0[low]
    return rgb, m


DSPR = _dive_sprite()

# upright in the water: her torso as it sits, lowered till her hips are just under the surface, her tail curving down
# and back under the sea
FLOAT_Y = 151.0
HIPW = LINE[HIP_I] + (0, FLOAT_Y - LINE[HIP_I][1])
NEWL = np.concatenate([LINE[:HIP_I] + (0, FLOAT_Y - LINE[HIP_I][1]),
                       smooth_pts([tuple(HIPW), (273, 160), (281, 170), (292, 178), (305, 184), (318, 188)])])
ARC = arclen(NEWL)
TREAD = spine_path(NEWL[::-1].copy(), ARC)
_hd = np.array(spine_at(TREAD, 198.0))
# the leap: on along her line past her head, over in one arc, and down into the sea ahead of her
DIVE_W = np.concatenate([NEWL[::-1], smooth_pts([tuple(_hd), tuple(_hd + (-3, -8)), (250, 84), (238, 92),
                                                  (231, 112), (229, 136), (230, 160), (238, 176), (262, 186)])[1:]])


def relay(X, Y, P):
    """Her spine re-laid from its angles, pinned at her head, so the body stays one piece."""
    return spine_angles(P, 198.0, (np.interp(198.0, GX, X), np.interp(198.0, GX, Y)))


def wave(sp, t, amp, f, lam=90.0):
    """A wave running down her tail from the hip."""
    X, Y, P = sp
    w = np.clip((S - HIP_S + 10) / 45, 0, 1)
    return relay(X, Y, P + np.radians(amp) * w * np.sin(2 * math.pi * (S / lam - f * t)))


def flicked(sp, deg):
    X, Y, P = sp
    return relay(X, Y, P - np.radians(deg) * np.clip((S - (SL[-1] - 34)) / 28, 0, 1))


def tread(t, loop, dy=0.0, flicks=()):
    """Upright in the water `t` into a loop `loop` long: bobbing on the swell, the tail swaying, the fluke flicked up
    behind her at each of `flicks` (start, end)."""
    bob = 1.3 * math.sin(2 * math.pi * t / 2.6)
    sp = wave(TREAD, t, 6, round(loop * .64) / loop)  # a whole number of sways round the loop
    sp = flicked(sp, sum(62 * math.sin(math.pi * smooth(t, a, b)) for a, b in flicks))
    X, Y, P = sp
    return X, Y + dy + bob, P


def whole(f, sp, spr):
    """Her body carried along a spine: clear above the sea, sinking into its lilac below."""
    rgb, m = carry(*spr, LINE, SL, sp)
    m &= ~PROTECT
    out = f.copy()
    above, below = m & ABOVE, m & ~ABOVE
    out[above] = rgb[above]
    depth = (YY - WL[None, :])[below]
    a = (.6 * np.exp(-depth / 24.0))[:, None]
    out[below] = np.clip(out[below] * (1 - a) + (rgb[below] * .45 + SUB * .55) * a, 0, 255).astype(np.uint8)
    return out, above


def warm_spray(f, before):
    """The spray she throws catches the low sun: gold on its lit side, rose in its shade."""
    ch = (f != before).any(-1)
    if ch.any():
        g = f[ch].astype(float)
        L = g.mean(1, keepdims=True) / 255
        f[ch] = np.clip(g * .55 + (WARM * L + np.array([60, 30, 50]) * (1 - L)) * .45, 0, 255).astype(np.uint8)


def settle(f, base, body, t, wet=0.0):
    """Sit her in the dusk: the sky's rose veil over her, the sun's gold on her right edges, wet glints after she comes
    up, and her reflection broken in the gold water under her (its wobble a whole number of times round each loop)."""
    if not body.any():
        return f
    g = f.astype(float)
    sky = base[:, 150:190].astype(float).mean(1)
    veil = g * .9 + sky[:, None, :] * .1
    g[body] = veil[body]
    rim = body & ~np.roll(body, -1, axis=1)
    g[rim] = g[rim] * .55 + WARM * .45
    if wet > 0:
        n = np.sin(XX * 1.9 + YY * .7) * np.sin(XX * .53 - (YY - t * 40) * 1.3)
        gl = body & (n > 1 - .08 * wet)
        g[gl] = g[gl] * .3 + np.array([255, 250, 236]) * .7
    ys, xs = np.nonzero(body & (YY >= WL[None, :] - 40))
    ry = (2 * WL[xs] - ys + 1).astype(int)
    rx = xs + np.round(1.4 * np.sin(ry * .8 + 2 * math.pi * t / 1.3)).astype(int)
    ok = (ry < H) & (rx >= 0) & (rx < W) & ((ry * 3 + int(t / .65 * 4)) % 4 != 0)
    ys, xs, ry, rx = ys[ok], xs[ok], ry[ok], rx[ok]
    ok = ~body[ry, rx] & ~PROTECT[ry, rx]
    ys, xs, ry, rx = ys[ok], xs[ok], ry[ok], rx[ok]
    a = (.34 * np.clip(1 - (ry - WL[xs]) / 26, 0, 1))[:, None]
    g[ry, rx] = g[ry, rx] * (1 - a) + (f[ys, xs].astype(float) * .6 + WARM * .15) * a
    return np.clip(g, 0, 255).astype(np.uint8)


def rings_at(f, body, t, times, x=264):
    for t0 in times:
        for j in range(3):
            age = t - t0 - j * .4
            if 0 <= age < 1.6:
                env.ring(f, x, WATER, 6 + age * 14, 1.5 + age * 2.4, .55 * (1 - age / 1.6), body)


def head_w(t):
    return ARC + 40 * t + 150 * t * t


def cross_w(px):
    for t in np.arange(0, 3, 1 / 120):
        x, y = spine_at(spine_path(DIVE_W, head_w(t)), 198.0 + px)
        if y >= WATER and x < 245:
            return t
    return 1.0


IN_T, FLUKE_T = cross_w(4), cross_w(SL[-1] - 6)  # her head goes in, then her fluke


def part(name, t, T):
    """Her part `name` at `t` seconds into it, over the sea at clock `T`: the frame and what of it is her."""
    base = env.ripple(env.at(T), HORIZON, env.solid, T)
    rings, wet, drips = [], 0.0, ()
    body = np.zeros((H, W), bool)
    f = base.copy()
    if name == "come":  # rings open; her head breaks the surface and she comes up to her waist with a bob
        up0, up1 = .6, 1.7
        rise = 1 - back_out(smooth(t, up0, up1))
        i = 4 if t < up1 + .4 else 3
        f, body = whole(base, tread(t, SING, 48 * rise), SPR[i])
        before = f.copy()
        te = up0 + .35
        burst(f, t - te, 252, 276, WL, PROTECT | body, n=150, power=.8, seed=11, lean=.05, rings=rings)
        white_water(f, t - te, 248, 282, WL, PROTECT, T, life=2.4, seed=3)
        if te < t:
            wet = 1 - smooth(t, up1, COME)
            drips = [(x, y, .6 + (x % 5) * .08, x * .13) for x in range(252, 280, 4)
                     for y in [int(np.argmax(body[:, x])) + 8] if body[:, x].any() and y < WATER - 3]
        warm_spray(f, before)
        rings_at(f, body, t, (.1, up1 - .2))
    elif name in ("sing", "look"):
        loop = SING if name == "sing" else LOOK
        flicks = ((2.0, 2.9), (6.4, 7.2)) if name == "sing" else ()
        i = (0, 1, 2, 3)[int(t / STEP) % 4] if name == "sing" else 4
        f, body = whole(base, tread(t, loop, flicks=flicks), SPR[i])
        before = f.copy()
        for a, _ in flicks:  # the fluke breaks the surface behind her
            burst(f, t - a - .55, 290, 312, WL, PROTECT | body, n=70, power=.55, seed=int(a * 10), lean=-.2, rings=rings)
        warm_spray(f, before)
        rings_at(f, body, t, (1.0, 5.6) if name == "sing" else ())
    else:  # dive: one body over in one arc, head first, the fluke last, flicked and slapped down
        if t < IN_T + 2:
            X, Y, P = wave(spine_path(DIVE_W, head_w(t)), t, 6 + 6 * smooth(t, 0, .3), 2.2)
            flick = 40 * math.sin(math.pi * smooth(t, FLUKE_T - .3, FLUKE_T + .1))
            f, body = whole(base, relay(X, Y, P - np.radians(flick) * np.clip((S - (SL[-1] - 30)) / 25, 0, 1)), DSPR)
        keep = PROTECT | body
        before = f.copy()
        burst(f, t - IN_T, 222, 238, WL, keep, n=160, power=.9, seed=21, lean=.1, rings=rings)
        white_water(f, t - IN_T, 220, 240, WL, PROTECT, T, life=2.4, seed=4)
        tf = FLUKE_T + .05
        burst(f, t - tf, 214, 246, WL, keep, n=360, power=1.5, seed=22, lean=-.3, rings=rings)
        clumps(f, t - tf, 216, 244, WL, keep, n=80, power=1.25, seed=23, lean=-.3, rings=rings)
        dome(f, t - tf, 230, 13, WL, PROTECT, 18, .95, T, seed=5, rag=.6)
        white_water(f, t - tf, 212, 248, WL, PROTECT, T, life=2.8, seed=7)
        wet = 1.0 if t < FLUKE_T + .3 else 0.0
        warm_spray(f, before)
    for x, age in rings:
        env.ring(f, x, WATER, 1 + age * 10, .6 + age * 1.8, .8 * (1 - age / .6), body)
    f = settle(f, base, body, t, wet)
    f = env.finish(f, T, body, WATER, contacts=contacts_of(body, WATER, per=2.6, min_w=4), drips=drips, ripple=False)
    return f


PARTS = (("come", COME), ("sing", SING), ("look", LOOK), ("dive", DIVE))


if __name__ == "__main__":  # a preview film: come, sing, look, dive
    out, T = [], 0.0
    for name, n in PARTS:
        for i in range(round(n * FPS)):
            out.append(part(name, i / FPS, T))
            T += 1 / FPS
    save_strip(MYTH, out)
    print(len(out), "frames in", OUT / MYTH)
