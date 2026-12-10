"""Penyu Pulau v4: the whole turtle. Rise: Satria's line saws at the sea as the island's palm tops cut in toward the
jetty; they sink; the sea heaves; BOOM, the turtle bursts out on the line and rears up over the jetty on its hind
flippers, belly to Satria, flippers flung wide, sea pouring off its island; it crashes forward flat on the sea, rocks,
shakes its head and settles. Risen: the painter's turtle, breathing. Leave: it nods, heaves up for breath and dives
head first, its shell tipping up until its hind flippers kick in the air, its island going under last."""
from rig import *
from scipy import ndimage
from dive import GX, spine_angles, spine_at, lay, burst, white_water, dome, clumps

MYTH = "penyu_pulau"
ROD = (207.0, 101.0)
mod = painter(MYTH)
WH = painter("penyu_pulau_whole")
lv = painter("lentera_laut_leave")
BG0 = np.array(Image.open(mod.BG_PATH).convert("RGB"))
env = Env(BG0, clouds=[(190, 0, 244, 45, 6)], road=(252, 7), birds=3, startle=1.65)
S = {"bg": BG0}


class Shim:  # the painter opens its background through this: it gets the living one
    def __getattr__(self, n):
        return getattr(Image, n)

    def open(self, p):
        return Image.fromarray(S["bg"])


mod.Image = Shim()
WL = np.interp(np.arange(W), [0, 200, 224, 244, 260, 282, 304, 320], [135, 135, 136, 135, 136, 133, 132, 131])
WATER = 135
ABOVE = YY < WL[None, :]
FOAM = np.array([mod.FOAM_HI, mod.FOAM_MID, mod.FOAM_SHADE])[:, :3]
BAND = (YY > WL[None, :] - 3) & (YY < WL[None, :] + 12)
DITHER = ((XX * 7 + YY * 13) % 16) / 16.0
LAMP = (XX >= 203) & (XX <= 213) & (YY >= 90) & (YY <= 106) & (np.abs(BG0.astype(int) - BG0[96, 216].astype(int)).sum(-1) > 40)
PROTECT = (lv.build_foreground_mask(BG0) & (XX > 120)) | LAMP

BOOM, APEX, HANG, FALL, SWAP_R, RISE_LEN = 1.6, 2.2, 2.55, 3.0, 4.3, 5.6
SWAP_L = 1.1


def place(base, out, dx, dy):
    """The painter's turtle moved by (dx, dy) under a still sea."""
    diff = np.abs(out.astype(int) - base.astype(int)).sum(axis=2) > 0
    fm = diff & BAND & (np.abs(out[..., None, :].astype(int) - FOAM[None, None]).sum(-1) < 6).any(-1)
    f = base.copy()
    body = np.zeros((H, W), bool)
    for m, ddy in ((diff & ~fm, dy), (fm, 0)):
        ys, xs = np.nonzero(m)
        ty, tx = ys + ddy, xs + dx
        ok = (ty >= 0) & (ty < H) & (tx >= 0) & (tx < W)
        ys, xs, ty, tx = ys[ok], xs[ok], ty[ok], tx[ok]
        if ddy == 0:
            f[ty, tx] = out[ys, xs]
            body[ty[ABOVE[ty, tx]], tx[ABOVE[ty, tx]]] = m is not fm
            continue
        air, up = ABOVE[ys, xs], ABOVE[ty, tx]
        keep = air == up
        f[ty[keep], tx[keep]] = out[ys[keep], xs[keep]]
        sunk = air & ~up
        f[ty[sunk], tx[sunk]] = mix(f[ty[sunk], tx[sunk]], out[ys[sunk], xs[sunk]], .45)
        body[ty[keep & up], tx[keep & up]] = True
    body &= ~fm
    return f, body


def stroke(th, amp):
    return int(round(1 - amp * math.cos(th - math.pi - .5)))


def blink_at(T):
    for b in (2.2, 5.6, 8.9):
        if b <= T < b + .24:
            return 1 - abs((T - b) / .12 - 1)
    return 0.0


def painted(base, T, head=None, dy=0, blink=None, paddle=None):
    """The risen painter's turtle, breathing: one flipper stroke heaves the body and nods the heavy head."""
    th = 2 * math.pi * T / 2.4
    hd = -3 + 6 * math.sin(th / 2) + 2.2 * math.cos(th - math.pi - 1.5) if head is None else head
    pd = 10 * math.sin(th) if paddle is None else paddle
    out, _ = mod.paint(head=hd, blink=blink_at(T) if blink is None else blink, paddle=pd, palms=T, chop=T * 2.0)
    return place(base, out, 0, stroke(th, 1.3) + dy)


def pose(cx, cy, phi, neck=0.0):
    """The turtle's spine: its shell held rigid at pitch phi (degrees, positive rears its head up) with its middle at
    (cx, cy); its neck bends a further neck degrees toward the head."""
    w = np.clip((262 - GX) / 40, 0, 1) ** 1.2
    return spine_angles(np.radians(phi + neck * w), 310.0, (cx, cy))


def whole(base, T, sp, **k):
    """The whole turtle laid on the sea: clear above the waterline, fading down into the clear midday sea below it."""
    tex, anc = WH.paint(palms=T, **k)
    rgb, m = lay(tex, sp, WH.SPINE_Y)
    m &= ~PROTECT
    f = base.copy()
    above, below = m & ABOVE, m & ~ABOVE
    f[above] = rgb[above]
    depth = (YY - WL[None, :])[below]
    a = (.62 * np.exp(-depth / 30.0))[:, None]
    tint = rgb[below] * np.array([.5, .72, .86]) + np.array([14, 44, 70])
    f[below] = np.clip(f[below] * (1 - a) + tint * a, 0, 255).astype(np.uint8)
    hx, hy = spine_at(sp, anc["hook"][0], anc["hook"][1] - WH.SPINE_Y)
    return f, above, (hx, hy)


def line(f, x1, y1, taut=True):
    """Satria's line from his rod tip to the hook: straight and humming while it pulls, sagging once it rests."""
    n = int(max(abs(x1 - ROD[0]), abs(y1 - ROD[1]))) + 1
    for i in range(n):
        k = i / max(n - 1, 1)
        x, y = ROD[0] + (x1 - ROD[0]) * k, ROD[1] + (y1 - ROD[1]) * k + (0 if taut else 16 * k * (1 - k))
        xi, yi = int(round(x)), int(round(y))
        if 0 <= xi < W and 0 <= yi < H:
            f[yi, xi] = mix(f[yi, xi], (252, 250, 240), .8 if ABOVE[yi, xi] else .3)


def cascade(f, body, T, k):
    """Sea pouring off its lifted shell and island in broken sheets, down to the sea."""
    edge = body & ~np.roll(body, -1, axis=0)
    for y, x in zip(*np.nonzero(edge)):
        if (x * 5) % 3 == 0 or y >= WL[x] - 1:
            continue
        for yy in range(y + 1, int(WL[x])):
            if body[yy, x]:
                break
            if (yy - int(T * 80) + x * 3) % 7 < 4 and ((x * 13 + yy) % 11) / 11 < k:
                f[yy, x] = mix(f[yy, x], (236, 246, 255), .8)


SUN = np.array([255, 246, 222], float)


def settle(f, base, body, T, wet=0.0):
    """Sit the turtle in its noon: lit warm from the sun above, the sea's blue thrown up under its rims, wet and
    glinting after it comes up, lapped by the sea along its flank, its shadow and its broken reflection on the water."""
    if not body.any():
        return f
    g = f.astype(float)
    top = np.where(body.any(0), body.argmax(0), H).astype(float)
    d = np.clip((YY - top[None, :]) / np.maximum(WL[None, :] - top[None, :], 1), 0, 1)
    sea = base[np.clip(WL.astype(int) + 4, 0, H - 1), np.arange(W)].astype(float)
    lit = body & ~np.roll(body, 1, axis=0)  # its sunlit top edges
    g[lit] = g[lit] * .7 + SUN * .3
    k = (.22 * d ** 1.5)[..., None]  # the sea's blue bounced up under it
    gg = g * (1 - k) + sea[None, :, :] * k
    sky = base[:, 150:190].astype(float).mean(1)
    gg = gg * .94 + sky[:, None, :] * .06
    g[body] = gg[body]
    if wet > 0:  # streaming wet: glints that run down it
        n = (np.sin(XX * 1.9 + YY * .7) * np.sin(XX * .53 - (YY - T * 40) * 1.3))
        gl = body & (n > 1 - .06 * wet) & (d < .8)
        g[gl] = g[gl] * .3 + np.array([255, 255, 255]) * .7
    h = 1.1 * np.sin(XX * .31 + T * 3.1) + .7 * np.sin(XX * .12 - T * 1.7)
    lap = body & (YY >= WL[None, :] - 1.5 + h)
    g[lap] = g[lap] * .4 + sea[np.nonzero(lap)[1]] * .6
    crest = body & ~lap & (YY >= WL[None, :] - 2.5 + h) & (h > .3)
    g[crest] = g[crest] * .3 + np.array([240, 250, 255]) * .7
    # its shadow on the water, cast down and to the left by the high sun
    sh = np.roll(np.roll(body, 3, axis=0), -5, axis=1) & ~body & (YY >= WL[None, :]) & (YY < WL[None, :] + 9) & ~JETTY
    g[sh] *= .78
    # its reflection, broken by the swell
    ys, xs = np.nonzero(body & (YY >= WL[None, :] - 30))
    ry = (2 * WL[xs] - ys + 1).astype(int)
    rx = xs + np.round(1.5 * np.sin(ry * .8 + T * 3.5)).astype(int)
    ok = (ry < H) & (rx >= 0) & (rx < W) & ((ry * 3 + int(T * 8)) % 4 != 0)
    ys, xs, ry, rx = ys[ok], xs[ok], ry[ok], rx[ok]
    ok = ~body[ry, rx] & ~JETTY[ry, rx]
    ys, xs, ry, rx = ys[ok], xs[ok], ry[ok], rx[ok]
    a = (.3 * np.clip(1 - (ry - WL[xs]) / 24, 0, 1))[:, None]
    g[ry, rx] = g[ry, rx] * (1 - a) + f[ys, xs].astype(float) * .7 * a
    return np.clip(g, 0, 255).astype(np.uint8)


def lerp_keys(t, keys):
    """Smoothly through keyframes [(t, value), ...]."""
    if t <= keys[0][0]:
        return keys[0][1]
    for (t0, v0), (t1, v1) in zip(keys, keys[1:]):
        if t <= t1:
            return v0 + (v1 - v0) * smooth(t, t0, t1)
    return keys[-1][1]


def rise_pose(t):
    """(cx, cy, phi, neck, belly, paddle, far, kick, head) through the catch."""
    th = 2 * math.pi * t / .5
    if t < BOOM:  # it swims in deep, palm tops cutting the sea, then sounds under the line
        k = smooth(t, 0, 1.3)
        return (385 - 95 * k, 184 + 18 * smooth(t, 1.25, BOOM), 2, 0, 0, 30 * math.sin(th), -30 * math.sin(th),
                20 * math.sin(th + 1), -6)
    if t < FALL:
        up = back_out(smooth(t, BOOM, APEX), 1.0)
        fall = smooth(t, HANG, FALL) ** 1.8
        cy = (200 - 116 * up) * (1 - fall) + 128 * fall
        phi = (14 + 18 * smooth(t, BOOM, APEX)) * (1 - fall) - 7 * fall
        flap = math.sin(2 * math.pi * (t - BOOM) / .55)
        return (290 - 6 * smooth(t, BOOM, APEX) + 14 * fall, cy, phi, -14 * (1 - fall) + 6 * fall,
                1 - smooth(t, HANG, FALL), 34 + 16 * flap, -26 - 14 * flap, 26 * math.sin(2 * math.pi * (t - BOOM) / .4),
                -12 * (1 - fall) + 8 * fall)
    e = math.exp(-(t - FALL) * 2.6)
    c = math.cos((t - FALL) * 6.5)
    shake = 9 * math.sin((t - FALL - .5) * 26) * smooth(t, FALL + .5, FALL + .65) * (1 - smooth(t, FALL + 1.1, FALL + 1.3))
    return (310 - 2 * e * c, 112 + 16 * e * c, -7 * e * c, 6 * e * c, 0, 10 * math.sin(2 * math.pi * t / 2.4) - 8 * e,
            0, 8 * e * math.sin(t * 9), shake + 6 * e * c)


def leave_pose(t):
    """(cx, cy, phi, neck, paddle, far, kick, head) through the dive."""
    th = 2 * math.pi * t / .7
    cx = lerp_keys(t, [(SWAP_L, 310), (1.65, 312), (2.4, 270), (3.2, 248), (4.6, 222)])
    cy = lerp_keys(t, [(SWAP_L, 112), (1.65, 104), (2.4, 128), (3.2, 150), (4.6, 262)])
    phi = lerp_keys(t, [(SWAP_L, 0), (1.65, 5), (2.4, -35), (3.2, -70), (4.6, -80)])
    neck = lerp_keys(t, [(SWAP_L, 0), (1.65, -6), (2.3, 12)])
    sw = smooth(t, 1.6, 1.9)
    return (cx, cy, phi, neck, 36 * math.sin(th) * sw, -36 * math.sin(th) * sw, 34 * math.sin(th * 1.3 + 1) * sw,
            8 * smooth(t, 1.5, 2.0))


def frame(phase, t, T):
    base = env.ripple(env.at(T), HORIZON, env.solid, T)
    S["bg"] = base
    rings, shake, drips, wet = [], (0, 0), (), 0.0
    if phase == "idle":
        f, body = painted(base, T)
    elif phase == "rise":
        cx, cy, phi, neck, belly, paddle, far, kick, head = rise_pose(t)
        f, body, (hx, hy) = whole(base, T, pose(cx, cy, phi, neck), head=head, paddle=paddle, far=far, kick=kick,
                                  belly=belly)
        if t > SWAP_R - .05:  # it settles into the risen painter's turtle, dissolving across
            fp, bp = painted(base, T)
            pick = DITHER < smooth(t, SWAP_R, SWAP_R + .4)
            f = np.where(pick[..., None], fp, f)
            body = np.where(pick, bp, body)
        keep = PROTECT | body
        if t < BOOM:  # the palm tops cut in: a wake behind each, the line sawing at the sea ahead of them
            for j, x in enumerate(np.nonzero(body.any(0))[0][::6]):
                white_water(f, .35 + .15 * math.sin(T * 9 + j), x - 4, x + 6, WL, keep, T, life=1.0, seed=j)
                for s in range(1, 5):
                    xs, ys = int(x + 3 + s * 4), int(WL[min(int(x), W - 1)] + s * .7)
                    if xs < W and not keep[ys, xs] and (s + int(T * 15)) % 2:
                        f[ys, xs] = mix(f[ys, xs], (240, 250, 255), .8 - s * .12)
            ex = max(hx, 216) + 2.5 * math.sin(t * 31)
            white_water(f, .5, ex - 3, ex + 3, WL, PROTECT, T, life=1.0, seed=int(t * 15) % 7)
            hx, hy = ex, WL[int(ex)]
            if t > 1.25:  # the sea heaves over it before it bursts
                u = smooth(t, 1.25, BOOM)
                dome(f, u * .3, 280, 44, WL, PROTECT, 5 + 9 * u, 2.0, T, seed=3)
                shake = (int(round(1.2 * u * math.sin(t * 57))), 0)
        line(f, hx, hy, taut=t < FALL + .3)
        # BOOM: the sea explodes as it breaks out
        dome(f, t - BOOM, 280, 46, WL, PROTECT, 40, 1.2, T, seed=4)
        clumps(f, t - BOOM, 232, 330, WL, keep, n=230, power=2.0, seed=71, lean=-.1, rings=rings)
        burst(f, t - BOOM, 226, 336, WL, keep, n=520, power=2.1, seed=72, lean=-.08, rings=rings)
        white_water(f, t - BOOM, 236, 326, WL, PROTECT, T, life=3.0, seed=5)
        if BOOM <= t < FALL + .2:
            cascade(f, body, T, 1 - .5 * smooth(t, APEX, FALL))
            wet = 1.0
        # the crash: it lands flat and the sea slams out from under it on both sides
        dome(f, t - FALL + .03, 214, 30, WL, PROTECT, 26, 1.0, T, seed=6)
        dome(f, t - FALL + .03, 330, 40, WL, PROTECT, 30, 1.1, T, seed=8)
        clumps(f, t - FALL, 196, 340, WL, keep, n=220, power=1.7, seed=81, lean=0, rings=rings)
        burst(f, t - FALL, 190, 346, WL, keep, n=460, power=1.8, seed=82, lean=0, rings=rings)
        white_water(f, t - FALL, 200, 330, WL, PROTECT, T, life=3.2, seed=9)
        if t >= FALL:
            wet = max(wet, 1 - smooth(t, FALL, RISE_LEN))
        if BOOM <= t < BOOM + .5:
            a = 1 - (t - BOOM) / .5
            shake = (int(round(2.5 * a * math.sin(t * 71))), int(round(2.5 * a * math.cos(t * 53))))
        if FALL <= t < FALL + .35:
            a = 1 - (t - FALL) / .35
            shake = (int(round(3 * a * math.sin(t * 61))), int(round(1.5 * a * math.cos(t * 47))))
    else:  # leave
        if t < SWAP_L + .3:
            nods = 9 * max(0.0, math.sin(2 * math.pi * min(t, 1.1) / .55)) * (1 - smooth(t, .95, 1.1))
            f, body = painted(base, T, head=nods, blink=blink_at(T) if t < .45 else (1 - abs((t - .62) / .14 - 1) if .48 < t < .76 else 0))
        if t >= SWAP_L:
            cx, cy, phi, neck, paddle, far, kick, head = leave_pose(t)
            fw, bw, _ = whole(base, T, pose(cx, cy, phi, neck), head=head, paddle=paddle, far=far, kick=kick)
            if t < SWAP_L + .3:
                pick = DITHER < smooth(t, SWAP_L, SWAP_L + .3)
                f = np.where(pick[..., None], fw, f)
                body = np.where(pick, bw, body)
            else:
                f, body = fw, bw
            keep = PROTECT | body
            # its head strikes in; the sea sheets off its tipping shell; its hind flippers thrash the surface
            clumps(f, t - 2.05, 206, 246, WL, keep, n=90, power=1.2, seed=22, lean=-.25, rings=rings)
            burst(f, t - 2.05, 202, 250, WL, keep, n=220, power=1.3, seed=21, lean=-.2, rings=rings)
            white_water(f, t - 2.05, 206, 250, WL, PROTECT, T, life=3.0, seed=2)
            if 2.1 <= t < 3.9:
                cascade(f, body, T, .85)
                wet = 1.0
                for j in range(3):  # each kick of the hind flippers throws the sea up off the surface
                    age = (t - 2.4 - j * .45)
                    if 0 <= age < 1.2:
                        burst(f, age, 292 + 8 * j, 320, WL, keep, n=90, power=1.1, seed=30 + j, lean=.25, rings=rings)
            # its island goes under last: the sea closes over it in a heap and churns
            dome(f, t - 3.8, 262, 40, WL, PROTECT, 22, 1.3, T, seed=9)
            clumps(f, t - 3.8, 222, 300, WL, keep, n=150, power=1.4, seed=52, lean=-.1, rings=rings)
            burst(f, t - 3.8, 216, 306, WL, keep, n=300, power=1.5, seed=51, lean=-.1, rings=rings)
            white_water(f, t - 3.8, 220, 304, WL, PROTECT, T, life=3.4, seed=7)
            if 3.8 <= t < 4.05:
                a = 1 - (t - 3.8) / .25
                shake = (int(round(1.5 * a * math.sin(t * 61))), 0)
    for x, age in rings:
        env.ring(f, x, WATER, 1 + age * 10, .6 + age * 1.8, .8 * (1 - age / .6), body)
    f = settle(f, base, body, T, wet)
    f = env.finish(f, T, body, WATER, contacts=contacts_of(body, WATER, per=2.4, min_w=6), drips=drips, ripple=False)
    if phase == "rise" and BOOM <= t < BOOM + .15:
        f = mix(f, (255, 255, 250), .3 * (1 - (t - BOOM) / .15))
    if shake != (0, 0):
        f = np.roll(f, shake, axis=(0, 1))
    return f


if __name__ == "__main__":
    import sys
    if len(sys.argv) > 1:  # quick stills: phase:t ...
        ims = [frame(ph, float(t), float(t)) for ph, t in (a.split(":") for a in sys.argv[1:])]
        rows = [np.hstack(ims[i:i + 4] + [np.zeros_like(ims[0])] * (-len(ims[i:i + 4]) % 4)) for i in range(0, len(ims), 4)]
        Image.fromarray(np.vstack(rows)).resize((W * 4 * 2, H * 2 * len(rows)), Image.NEAREST).save("penyu_v4_stills.png")
    else:
        film(MYTH, env, frame, RISE_LEN, 4, 7.0)
