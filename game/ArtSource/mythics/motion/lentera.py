"""Lentera Laut v3: every frame is repainted by its own painters. Rise: the glow swells under the moon, the whale
surfaces and blows. Risen: it breathes (a blow every few seconds, bending in the wind), its lanterns pulse each on its
own beat, its fin rolls, it blinks, the foam rolls round it. Leave: it waves its fin, rolls forward and sinks, then its
fluke rises out of the sea on its tail stock, holds against the moon, and slides down into a splash."""
from rig import *
from scipy import ndimage
from dive import GX, spine_angles, spine_path, spine_at, lay, bend, bend_point, rotsprite, burst, white_water, dome, clumps

MYTH = "lentera_laut"
BOOM, FALL = 1.7, 2.9  # the rise: it breaks out of the sea on the line, then crashes back
ROD = (207.0, 101.0)  # Satria's rod tip
mod = painter(MYTH)
lv = painter("lentera_laut_leave")
BG0 = np.array(Image.open(mod.BG_PATH).convert("RGB"))
env = Env(BG0, night=True, clouds=[(225, 38, 320, 58, 8)], lamp=(204, 97), road=(250, 5), meteor=(8.4, 190, 10),
          ring_col=(160, 228, 236), startle=BOOM + .05)
S = {"bg": BG0}


class Shim:  # the painters open their background through this: they get the living one
    def __getattr__(self, n):
        return getattr(Image, n)

    def open(self, p):
        return Image.fromarray(S["bg"])


mod.Image = Shim()
PROTECT = lv.build_foreground_mask(BG0)
WL = np.interp(np.arange(W), [0, 185, 198, 212, 232, 252, 272, 294, 320], [145, 145, 144, 146, 147, 148, 146, 145, 144])
WATER = 147
ABOVE = YY < WL[None, :]
FOAM = np.array([mod.FOAM_HI, mod.FOAM_MID, mod.FOAM_CYAN, mod.FOAM_SHADE, mod.GLOW_MID])
BAND = (YY > WL[None, :] - 7) & (YY < WL[None, :] + 5) & (XX >= 192)
DITHER = ((XX * 7 + YY * 13) % 16) / 16.0


def is_foam(img):
    return BAND & (np.abs(img[..., None, :].astype(int) - FOAM[None, None]).sum(-1) < 6).any(-1)


def place(base, out, dy, dx=0, foam=1.0, pool=1.0, air_src=None):
    """The whale moved down by dy (and along by dx) under a still sea: above the water it is cut at the waterline,
    below it is seen through the sea; the foam ring stays where the sea is."""
    diff = np.abs(out.astype(int) - base.astype(int)).sum(axis=2) > 0
    fm = is_foam(out)
    o = out.astype(int)
    glowing = diff & ~ABOVE & (o[..., 1] > o[..., 2] - 15) & (o[..., 1] > o[..., 0] + 30)  # its light in the sea
    who = diff & ~fm & ~glowing
    f = base.copy()
    ys, xs = np.nonzero(who)
    ty, tx = ys + (dy[xs] if np.ndim(dy) else dy), xs + dx
    ok = (ty >= 0) & (ty < H) & (tx >= 0) & (tx < W)
    ys, xs, ty, tx = ys[ok], xs[ok], ty[ok], tx[ok]
    air = ABOVE[ys, xs] if air_src is None else air_src[ys, xs]
    up = ABOVE[ty, tx]
    keep = (air & up) | (~air & ~up)
    f[ty[keep], tx[keep]] = out[ys[keep], xs[keep]]
    sunk = air & ~up  # its back, gone under: seen dim through the water
    f[ty[sunk], tx[sunk]] = mix(f[ty[sunk], tx[sunk]], out[ys[sunk], xs[sunk]], .35)
    show = fm & (DITHER < foam)
    f[show] = out[show]
    lit = glowing & ~(f != base).any(-1)  # the glow stays where the sea is and swells or fades in place
    f[lit] = mix(base[lit], out[lit], pool)
    body = np.zeros((H, W), bool)
    body[ty[keep & up], tx[keep & up]] = True
    return f, body


def fluke(f, k_up, ang, sway, T, at=253.0, sc=.82, ry=146.0):
    """The fluke (the leaving painter's peak frame) repainted on its tail stock, its root at x = at, scaled to the
    body that went under before it: k_up 0 under, 1 fully raised."""
    d = (1 - k_up) * 128 * sc
    a = math.radians(ang + sway)
    ca, sa = math.cos(a) * sc, math.sin(a) * sc
    root = (253.0, 146.0)

    def xf(p):
        x, y = p[0] - root[0], p[1] - root[1]
        return (at + x * ca - y * sa, ry + x * sa + y * ca + d)

    wy = np.interp(np.arange(W), [0, 195, 215, 238, 255, 274, 295, 320],
                   np.array([0, 0, .5, 1.2, 1.5, 1.0, .2, 0]) + 143.5).astype(np.float32)
    canvas = f.copy()
    if k_up > .02:
        lv.draw_foam_ring(canvas, 1, PROTECT, front=False)
    mask, _ = lv.draw_fluke(canvas, 1, wy, PROTECT, xform=xf)
    if k_up > .02:
        lv.draw_collar_surf(canvas, 1, wy, PROTECT)
        lv.draw_foam_ring(canvas, 1, PROTECT, front=True)
    canvas[PROTECT] = f[PROTECT]
    return canvas, mask & (YY < WATER - 1)


LIGHTS = np.array([mod.GLOW_DARK, mod.GLOW_MID, mod.GLOW_HI, mod.LAMP_AMBER, mod.LAMP_GOLD, mod.LAMP_CORE])
WARM = np.array([255, 200, 110], float)
CYAN = np.array([80, 210, 214], float)


def blur(a, r):
    """A soft box blur (two passes each way), for light spilling off the lanterns."""
    for _ in range(2):
        for ax in (0, 1):
            c = np.cumsum(np.pad(a, [(r + 1, r)] if a.ndim == 1 else [(r + 1, r) if i == ax else (0, 0) for i in range(2)]), axis=ax)
            a = (np.take(c, range(2 * r + 1, c.shape[ax]), axis=ax) - np.take(c, range(0, c.shape[ax] - 2 * r - 1), axis=ax)) / (2 * r + 1)
    return a


def settle(f, base, body, T):
    """Sit the whale in its night: graded to the moonlit sea, lit by the jetty lamp, wet where the sea laps its flank,
    mirrored broken in the swell, and its lanterns spilling cyan light onto the water and the air round it."""
    if not body.any():
        return f
    g = f.astype(float)
    lit = body & (np.abs(f[..., None, :].astype(int) - LIGHTS[None, None]).sum(-1) < 40).any(-1)
    skin = body & ~lit
    # how far down its flank each pixel sits (0 at its back, 1 at the sea)
    top = np.where(body.any(0), body.argmax(0), H).astype(float)
    d = np.clip((YY - top[None, :]) / np.maximum(WL[None, :] - top[None, :], 1), 0, 1)
    sea = base[np.clip(WL.astype(int) + 3, 0, H - 1), np.arange(W)].astype(float)  # the sea's own colour at its flank
    # night grade: cooler and darker down the flank, away from the moon; the wet foot takes the sea's colour
    night = g * np.array([.74, .8, .94]) + np.array([4, 8, 22])
    k = (.25 + .55 * d)[..., None]
    gg = g * (1 - k) + night * k
    wet = np.clip(1 - (WL[None, :] - YY) / 5, 0, 1)[..., None] * .55
    gg = gg * (1 - wet) + sea[None, :, :] * wet
    # the same night air lies over it as over the islands: a veil of the sky's colour at each height
    sky = base[:, 150:190].astype(float).mean(1)
    gg = gg * .88 + sky[:, None, :] * .12
    g[skin] = gg[skin]
    # the jetty lamp's warm light on its snout and brow
    fl = .14 + .05 * math.sin(T * 11) + .04 * math.sin(T * 23.7 + 1)
    lamp = np.exp(-((XX - 204) ** 2 + (YY - 97) ** 2) / (2 * 17 ** 2)) * fl * 2.6
    g[skin] += lamp[skin][:, None] * WARM * (1 - .5 * d[skin][:, None])
    # the sea laps its flank: a moving waterline climbs and falls along it
    h = 1.1 * np.sin(XX * .31 + T * 3.1) + .7 * np.sin(XX * .12 - T * 1.7)
    lap = body & (YY >= WL[None, :] - 1.5 + h)
    g[lap] = g[lap] * .35 + sea[np.nonzero(lap)[1]] * .65
    crest = body & ~lap & (YY >= WL[None, :] - 2.5 + h) & (h > .3)
    g[crest] = g[crest] * .4 + np.array([200, 226, 240]) * .6
    # its lanterns' light: a cyan bloom in the air, a stronger pool on the water
    L = blur(lit.astype(float) * (1 + (f.sum(-1) > 560)), 5)
    pool = blur(lit.astype(float), 9)
    water = ~body & (YY >= WL[None, :])
    air = ~body & ~water & ~JETTY
    g[air] += (L[air] * .8)[:, None] * CYAN
    g[water] += (np.clip(pool[water] * 3.2, 0, 1) * .5 * np.clip(1 - (YY[water] - WL[np.nonzero(water)[1]]) / 26, 0, 1))[:, None] * CYAN
    # its reflection, broken by the swell: a dark ghost of the whale, its lanterns as bright streaks
    ys, xs = np.nonzero(body & (YY >= WL[None, :] - 28))
    ry = (2 * WL[xs] - ys + 1).astype(int)
    rx = xs + np.round(1.4 * np.sin(ry * .8 + T * 3.5)).astype(int)
    ok = (ry < H) & (rx >= 0) & (rx < W) & ((ry * 3 + int(T * 8)) % 4 != 0)
    ys, xs, ry, rx = ys[ok], xs[ok], ry[ok], rx[ok]
    ok = ~body[ry, rx] & ~JETTY[ry, rx]
    ys, xs, ry, rx = ys[ok], xs[ok], ry[ok], rx[ok]
    fade = np.clip(1 - (ry - WL[xs]) / 26, 0, 1)
    src = f[ys, xs].astype(float)
    isl = lit[ys, xs]
    a = np.where(isl, .65, .32)[:, None] * fade[:, None]
    tgt = np.where(isl[:, None], src, src * .55)
    g[ry, rx] = g[ry, rx] * (1 - a) + tgt * a
    return np.clip(g, 0, 255).astype(np.uint8)


def mist(f, T, body):
    """Each blow's spray drifts off downwind in the moonlight, falls and pricks the sea."""
    c = (T + .6) % 3.2
    if c < .35:
        return
    rng = np.random.default_rng(int((T + .6) // 3.2) + 40)
    for _ in range(26):
        x0, y0 = 241 + rng.normal(0, 3), 105 - rng.uniform(14, 34)
        vx, age = rng.uniform(-9, -3), c - .35 - rng.uniform(0, .5)
        if age <= 0:
            continue
        x, y = x0 + vx * age + 2 * math.sin(age * 3 + x0), y0 + 20 * age * age
        xi, yi = int(x), int(y)
        if 0 <= xi < W and 0 <= yi < H and not body[yi, xi]:
            if yi < WL[xi]:
                f[yi, xi] = mix(f[yi, xi], (214, 232, 250), .7 * max(0.0, 1 - age / 2.2))
            elif yi < WL[xi] + 2:
                f[yi, xi - 1:xi + 2] = mix(f[yi, xi - 1:xi + 2], (150, 214, 230), .5)


def smooth_a(t, a, b):
    """smooth() over an array of times."""
    k = np.clip((t - a) / (b - a), 0, 1)
    return k * k * (3 - 2 * k)


PIVOT = (338.0, 118.0)  # it pitches about its hidden middle, off the right of the frame
DIVE_END, HIT, FLUKE_AT = 3.0, 1.95, 2.55




def rise_pose(t):
    """(dy, pitch) through the breach: deep, then out nose high, hanging, crashing back, settling."""
    if t < BOOM:
        return int(round(48 + 26 * (1 - smooth(t, 0, BOOM)))), 0.0
    up = back_out(smooth(t, BOOM, BOOM + .3), 1.2)
    fall = smooth(t, FALL - .45, FALL) ** 2
    dy = 45 * (1 - up) - 13 * up * (1 - fall) + 5 * fall
    ang = 30 * back_out(smooth(t, BOOM, BOOM + .4), 1.5) * (1 - fall) - 5 * fall
    if t >= FALL:
        e = math.exp(-(t - FALL) * 3.2)
        dy, ang = 5 * e * math.cos((t - FALL) * 9), -5 * e * math.cos((t - FALL) * 7)
    return int(round(dy)), ang


def leave_pose(t):
    antic = smooth(t, .95, 1.45)
    k = smooth(t, 1.45, DIVE_END) ** 1.5
    return int(round(-3 * antic * (1 - k) + 90 * k ** 1.3)), 4 * antic * (1 - k) - 36 * k


def leave_pose_ang(t):
    return leave_pose(t)[1]


def spine_curve(s_, ang_at, t, L=150.0, lag=.22):
    """The spine's angle s pixels from its hidden middle: the head leads and bends most; the body follows a beat
    behind, bending less toward its middle."""
    sig = np.clip(s_ / L, 0, 1)
    return np.array([ang_at(t - lag * (1 - g)) for g in np.round(sig, 2)]) * (.25 + .75 * sig ** 1.3)


def hooked(ang, dy, dx):
    """Where the hook in its lip is, as it turns and moves."""
    hx, hy = 222.0 - PIVOT[0], 130.0 - PIVOT[1]
    a = math.radians(ang)
    return PIVOT[0] + hx * math.cos(a) - hy * math.sin(a) + dx, PIVOT[1] + hx * math.sin(a) + hy * math.cos(a) + dy


def line(f, x1, y1, taut=True):
    """Satria's line from his rod tip to the hook: drawn straight and humming while it pulls, sagging once it rests."""
    n = int(max(abs(x1 - ROD[0]), abs(y1 - ROD[1]))) + 1
    for i in range(n):
        k = i / max(n - 1, 1)
        sag = 0 if taut else 5 * 4 * k * (1 - k)
        x, y = ROD[0] + (x1 - ROD[0]) * k, ROD[1] + (y1 - ROD[1]) * k + sag
        xi, yi = int(round(x)), int(round(y))
        if 0 <= xi < W and 0 <= yi < H:
            f[yi, xi] = mix(f[yi, xi], (236, 232, 212), .85)


def cascade(f, body, T, k):
    """Water pouring off its lifted body in sheets, from its underside down to the sea."""
    edge = body & ~np.roll(body, -1, axis=0)
    ys, xs = np.nonzero(edge)
    for y, x in zip(ys, xs):
        if (x * 5) % 3 == 0 or y >= WL[x] - 1:
            continue
        for yy in range(y + 1, int(WL[x])):
            if body[yy, x]:
                break
            if (yy - int(T * 70) + x * 3) % 7 < 4 and ((x * 13 + yy) % 11) / 11 < k:
                f[yy, x] = mix(f[yy, x], (226, 240, 252), .75)


def blink_at(T):
    for b in (1.9, 5.3, 7.6):
        if b <= T < b + .22:
            return 1 - abs((T - b) / .11 - 1)
    return 0.0


WH = painter("lentera_laut_whole")
REST = spine_angles(np.zeros_like(GX), 380.0, (380.0, WH.SPINE_Y))
# the rise: hooked, it breaks out at SURF_X, hangs, slides back, swims round under and comes up beside the jetty
APEX, HANG, FALL, UP, SWAP_R = 2.35, 2.7, 3.15, 4.45, 4.45
RISE_LEN = 5.6
SURF_X = 282.0
# the leave: it arches and dives over a hump of its own back, its fluke towering over the plunge, then slamming
_P = [(640, 130), (340, 130), (300, 127), (270, 123), (250, 124), (234, 129), (222, 137), (212, 147), (200, 162),
      (186, 180), (160, 215), (120, 270), (60, 350)]


def _dense(pts, step=.5):
    out = [pts[0]]
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = max(1, int(math.hypot(x1 - x0, y1 - y0) / step))
        out += [(x0 + (x1 - x0) * k / n, y0 + (y1 - y0) * k / n) for k in range(1, n + 1)]
    return np.array(out)


STRAIGHT = _dense([(640, 130), (-400, 130)])
SWAP_L, ARCH0, ARCH1, ROLL0, ROLL1, SLAM = 1.15, 1.35, 2.1, 1.6, 4.4, 5.1


def smooth_path(pts):
    import lentera_laut as LL
    return _dense(LL.catmull_rom(pts, steps=12))


DIVE = smooth_path(_P)
_ARC = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(DIVE, axis=0).T))])
# the fluke turns and rears when its tail stock tops the bend, just before the sea
D_FLUKE = float(_ARC[np.argmax((DIVE[:, 1] > 131) & (DIVE[:, 0] < 300))]) - (442.0 - 346.0)


def blend_path(w):
    n = min(len(DIVE), len(STRAIGHT))
    return STRAIGHT[:n] * (1 - w) + DIVE[:n] * w


def breach_spine(t):
    """The spine through the breach: e is how much of it (from the snout) is out of the sea at SURF_X."""
    if t < BOOM:  # coming up steep out of the deep under the glow
        k = smooth(t, 0, BOOM)
        e = -150 + 140 * k
        phi0 = 58
    elif t < APEX:
        e = 150 * back_out(smooth(t, BOOM, APEX), 1.1)
        phi0 = 62 - 4 * smooth(t, BOOM, APEX)
    elif t < HANG:
        e = 150 - 8 * smooth(t, APEX, HANG)
        phi0 = 58 - 4 * smooth(t, APEX, HANG)
    else:
        k = smooth(t, HANG, FALL) ** 1.6
        e = 142 - 190 * k
        phi0 = 54 - 10 * k
    curl = 9 * np.clip((300 - GX) / 100, 0, 1)  # its head bent back, steeper than its body
    kick = 14 * np.sin(2 * math.pi * 1.9 * t - (GX - 360) / 40) * np.clip((GX - 360) / 160, 0, 1)
    sp = spine_angles(np.radians(phi0 + curl + kick), 198.0 + e, (SURF_X, WL[int(SURF_X)]))
    if t > FALL - .1:  # under the sea it turns and swims round to come up beside the jetty
        u = smooth(t, FALL - .1, UP)
        X, Y, P = (a * (1 - u) + b * u for a, b in zip(sp, REST))
        sp = (X, Y + 46 * math.sin(math.pi * min(1.0, u * 1.15)) * (1 - smooth(t, UP - .5, UP)), P)
    return sp


def leave_spine(t):
    w = smooth(t, ARCH0, ARCH1)
    D = D_FLUKE * smooth(t, ROLL0, ROLL1) ** 1.15 + 70 * smooth(t, SLAM, SLAM + 1.0)
    return spine_path(blend_path(w), 442.0 + D)


def whole(base, T, spine, fin=0.0, blink=0.0, glow=None, fluke_on=True):
    """The whole whale laid on the sea: clear above the waterline, seen fading down through the water below it."""
    tex, _ = WH.paint(fin=fin, blink=blink, glow=glow, fluke=fluke_on)
    rgb, m = lay(tex, spine, WH.SPINE_Y)
    m &= ~PROTECT
    f = base.copy()
    above, below = m & ABOVE, m & ~ABOVE
    f[above] = rgb[above]
    depth = (YY - WL[None, :])[below]
    k = (.55 * np.exp(-depth / 26.0))[:, None]
    tint = rgb[below] * np.array([.45, .66, .86]) + np.array([8, 30, 52])
    f[below] = np.clip(f[below] * (1 - k) + tint * k, 0, 255).astype(np.uint8)
    return f, above


def painted(base, T, dy=0, fin=None, blink=0.0, spout=None, lean=None, foam=1.0, pool=1.0):
    """The risen painter's whale, breathing as it does at rest."""
    c = (T + .6) % 3.2
    th = 2 * math.pi * (c / 3.2 - .05)
    bob = int(round(1.5 - 1.6 * math.cos(th)))
    sp = .3 + .95 * smooth(c, 0, .3) - .45 * smooth(c, .5, 2.4) if spout is None else spout
    ln = -4 * smooth(c, .3, 2.6) + 2 * math.sin(T * .9) if lean is None else lean
    fn = 3 + 8 * math.cos(th - 1.3) if fin is None else fin
    out, _ = mod.paint(spout=sp, lean=ln, fin=fn, blink=blink, glow=T + 1.25, chop=T * 2.2)
    return place(base, out, bob + dy, 0, foam, pool)


def frame(phase, t, T):
    base = env.ripple(env.at(T), HORIZON, env.solid, T)
    S["bg"] = base
    rings, shake, drips = [], (0, 0), ()
    keep0 = PROTECT
    if phase == "idle":
        f, body = painted(base, T, blink=blink_at(T))
    elif phase == "rise":
        sp = breach_spine(t)
        fin = -10 if t < BOOM else 28 * math.sin((t - BOOM) * 7) * math.exp(-(t - BOOM) * .9) + 10 * smooth(t, BOOM, APEX)
        f, body = whole(base, T, sp, fin=fin * (1 - smooth(t, FALL, UP)), glow=T + 1.25)
        if t > SWAP_R - .05:  # it settles into the risen painter's whale, dissolving across
            k = smooth(t, SWAP_R, SWAP_R + .4)
            spout = 0 if t < SWAP_R + .45 else back_out((t - SWAP_R - .45) / .5, 1.6) * 1.15
            fp, bp = painted(base, T, spout=spout, lean=0, foam=smooth(t, SWAP_R - .1, SWAP_R + .4))
            pick = DITHER < k
            f = np.where(pick[..., None], fp, f)
            body = np.where(pick, bp, body)
        keep = PROTECT | body
        hx, hy = spine_at(sp, 222.0, 0.0)
        if t < BOOM:  # the line saws at the sea; it churns where the line goes in; the deep lights up under it
            k = smooth(t, .2, BOOM)
            ex = 236 + 2.5 * k * math.sin(t * 31) + 1.5 * math.sin(t * 13)
            hx, hy = ex, WL[int(ex)]
            white_water(f, .9 - .7 * k, ex - 3 - 6 * k, ex + 3 + 6 * k, WL, PROTECT, T, life=1.0, seed=int(t * 15) % 7)
            glow = np.exp(-((XX - SURF_X) ** 2 / (2 * 30 ** 2) + (YY - 160) ** 2 / (2 * 14 ** 2))) * smooth(t, .4, BOOM) ** 2
            sea = YY >= WL[None, :]
            f[sea] = np.clip(f[sea] + glow[sea][:, None] * np.array([60, 190, 200]), 0, 255).astype(np.uint8)
            if t > BOOM - .5:
                shake = (int(round(math.sin(t * 57))), 0)
        line(f, hx, hy, taut=t < FALL)
        # BOOM: the sea explodes round it as it breaks out
        dome(f, t - BOOM - .02, SURF_X - 6, 40, WL, PROTECT, 34, 1.3, T, seed=4)
        clumps(f, t - BOOM, SURF_X - 50, SURF_X + 40, WL, keep, n=210, power=2.0, seed=71, lean=-.1, rings=rings)
        burst(f, t - BOOM, SURF_X - 56, SURF_X + 46, WL, keep, n=460, power=2.0, seed=72, lean=-.08, rings=rings)
        white_water(f, t - BOOM, SURF_X - 46, SURF_X + 40, WL, PROTECT, T, life=4.0, seed=5)
        if BOOM <= t < FALL:  # sheets of water pour off it
            cascade(f, body, T, 1 - smooth(t, HANG, FALL) * .6)
        # it slides back in: the sea boils round it, then the crash
        dome(f, t - FALL + .25, SURF_X - 10, 46, WL, PROTECT, 26, 1.2, T, seed=6)
        clumps(f, t - FALL + .2, SURF_X - 60, SURF_X + 36, WL, keep, n=170, power=1.6, seed=81, lean=-.2, rings=rings)
        burst(f, t - FALL + .2, SURF_X - 64, SURF_X + 40, WL, keep, n=300, power=1.5, seed=82, lean=-.15, rings=rings)
        # and it comes up beside the jetty, the sea sheeting off its back
        for j, x in enumerate((206, 236, 266, 296)):
            clumps(f, t - UP + .55 - .08 * j, x - 12, x + 12, WL, keep, n=16, power=.6, seed=90 + j, rings=rings)
            white_water(f, t - UP + .55 - .08 * j, x - 14, x + 14, WL, PROTECT, T, life=2.2, seed=j)
        if BOOM <= t < BOOM + .5:
            a = 1 - (t - BOOM) / .5
            shake = (int(round(2.5 * a * math.sin(t * 71))), int(round(2.5 * a * math.cos(t * 53))))
        if FALL - .2 <= t < FALL + .15:
            shake = (int(round(1.5 * math.sin(t * 61))), int(round(math.cos(t * 47))))
    else:  # leave
        fin = 6 + 14 * math.sin(2 * math.pi * min(t, 1.2) / .6) * (1 - smooth(t, 1.0, 1.2))
        spout = .3 * (1 - smooth(t, 0, .5)) + 1.25 * back_out(smooth(t, .8, 1.05), 1.2) * (1 - smooth(t, 1.2, 1.5))
        if t < SWAP_L + .3:
            f, body = painted(base, T, fin=fin, blink=blink_at(T) if t < 1 else 0, spout=spout,
                              pool=1 - smooth(t, 1.9, 3.4))
        if t >= SWAP_L:
            sp = leave_spine(t)
            fl_on = t < ROLL1 - .15
            fw, bw = whole(base, T, sp, fin=-14 * smooth(t, ARCH0, ARCH1), glow=T + 1.25, fluke_on=fl_on)
            if t < SWAP_L + .3:
                pick = DITHER < smooth(t, SWAP_L, SWAP_L + .3)
                f = np.where(pick[..., None], fw, f)
                body = np.where(pick, bw, body)
            else:
                f, body = fw, bw
            keep = PROTECT | body
            px, py = spine_at(sp, 540.0)
            # the head strikes in; the sea sheets off its back as the arch rolls over; white water at the plunge
            clumps(f, t - 1.85, 212, 248, WL, keep, n=80, power=1.2, seed=22, lean=-.2, rings=rings)
            burst(f, t - 1.85, 208, 252, WL, keep, n=200, power=1.2, seed=21, lean=-.15, rings=rings)
            if ARCH1 <= t < ROLL1 + .6:
                cascade(f, body, T, .8)
                white_water(f, .3 + .2 * math.sin(T * 7), 214, 246, WL, PROTECT, T, life=1.2, seed=int(T * 9) % 5)
            if t > ROLL1 - .15:  # its fluke rears over the plunge, face on, dripping; then falls and slams the sea
                u = t - (ROLL1 - .15)
                slam = smooth(t, SLAM, SLAM + .45) ** 2
                k_up = back_out(smooth(u, 0, .45), .6) * (1 - slam)
                ang_f = 6 * (1 - smooth(u, 0, .6)) + 62 * slam
                f, fm = fluke(f, k_up, ang_f, 1.5 * math.sin(u * 3.1) * (1 - slam), T, at=px + 26 * slam,
                              ry=py + 18, sc=.78)
                body = body | fm
                if slam == 0:
                    drips = [(x, 60 + (x * 7) % 40, .7 + (x % 5) * .08, x * .13) for x in range(200, 300, 13)]
                    drips = [(x, y, p_, ph) for x, y, p_, ph in drips if fm[min(int(y), H - 1), x]]
                land = SLAM + .45
                dome(f, t - land + .04, 268, 48, WL, PROTECT | fm, 22, 1.3, T, seed=9)
                clumps(f, t - land, 222, 316, WL, PROTECT | fm, n=170, power=1.65, seed=52, lean=.05, rings=rings)
                burst(f, t - land, 214, 320, WL, PROTECT | fm, n=360, power=1.75, seed=51, lean=.05, rings=rings)
                white_water(f, t - land, 222, 312, WL, PROTECT, T, life=3.4, seed=7)
                if land <= t < land + .3:
                    shake = ((1, -1, 1, 0, -1)[int((t - land) * 15) % 5], (0, 1, -1, 1, 0)[int((t - land) * 15) % 5])
    for x, age in rings:
        env.ring(f, x, WATER, 1 + age * 10, .6 + age * 1.8, .8 * (1 - age / .6), body)
    f = settle(f, base, body, T)
    if phase == "idle" or (phase == "leave" and t < .8):
        mist(f, T, body)
    f = env.finish(f, T, body, WATER, contacts=contacts_of(body, WATER, per=2.6, min_w=6), drips=drips, ripple=False)
    if phase == "rise" and BOOM <= t < BOOM + .2:  # the burst of its light
        f = mix(f, (196, 240, 255), .38 * (1 - (t - BOOM) / .2))
    if shake != (0, 0):
        f = np.roll(f, shake, axis=(0, 1))
    return f


if __name__ == "__main__":
    import sys
    if len(sys.argv) > 1:  # quick stills: phase:t ...
        ims = []
        for a in sys.argv[1:]:
            ph, t = a.split(":")
            ims.append(frame(ph, float(t), float(t)))
        Image.fromarray(np.hstack(ims)).resize((W * 2 * len(ims), H * 2), Image.NEAREST).save("lentera_v3_stills.png")
    else:
        film(MYTH, env, frame, RISE_LEN, 4, 7.0)
