"""Si Mata Malam v4: the squid as one body. Rise: Satria's line saws into the black sea before the jetty; a gold eye
glows up through the water; two arm tips whip up and slap down; BOOM, the head heaves up out of the sea to the jetty's
deck in front of the ants, every arm bursting up round it at once, sheets of sea pouring off its brow; its eye opens on
Satria; it drops back with a crash that throws the sea over the jetty, and rocks still. Risen: it breathes, one swell
running out from its head along every arm. Leave: its eye closes, its arms whip up and slap down under one by one, and
the head sinks, the sea closing over it in a heap and boiling with its breath."""
from rig import *
from dive import burst, white_water, dome, clumps

MYTH = "si_mata_malam"
ROD = (206.0, 101.0)
mod = painter(MYTH)
SW = painter("si_mata_malam_whole")
BG0 = np.array(Image.open(mod.BG_PATH).convert("RGB"), dtype=np.uint8)
env = Env(BG0, night=True, clouds=[(210, 25, 320, 60, 8)], lamp=(204, 97), meteor=(4.2, 210, 8), ring_col=(170, 186, 236),
          startle=1.45)
_, _, FG = mod.build_foreground_masks(BG0)
BOAT = FG & (XX < 92)
WLH = np.full(W, 177.0)  # the foreground sea at the head's foot
HEADC = (156.0, 168.0)
DITHER = ((XX * 7 + YY * 13) % 16) / 16.0
S = {"bg": BG0}


class Shim:  # the risen painter, when it paints the frame itself, opens the living sea
    def __getattr__(self, n):
        return getattr(Image, n)

    def open(self, p):
        return Image.fromarray(S["bg"])


# seed: curl amplitude (deg), root, the surface its collar sits on (x, y, half width), how far it sinks
ARMS = {
    7: (16, (77, 104), (77, 103.5, 9), 52),
    11: (13, (267, 107), (267, 107.0, 11), 56),
    3: (22, (64, 110), (64, 112.0, 8), 62),
    5: (0, (144, 136), (144, 136.0, 12), 14),
    17: (11, (295, 135), (295, 135.0, 17), 90),
    2: (6, (236, 188), (257, 173.5, 14), 150),
}
BOOM, APEX, HANG, FALL, SWAP_R, RISE_LEN = 1.45, 2.05, 2.6, 2.95, 4.1, 5.4
SINK = {3: 1.0, 5: 1.15, 17: 1.35, 11: 1.6, 7: 1.85}  # when each arm goes under as it leaves
BREATH = 3.2
state = {"phase": "idle", "t": 0.0, "T": 0.0, "dy": 0.0}


def sunk(seed):
    """How far an arm is pulled down under the sea now."""
    depth = ARMS[seed][3]
    t, ph = state["t"], state["phase"]
    if seed == 2 and not (ph == "rise" and t < BOOM + .6):  # the hero arm grows out of the head: it goes with it
        if ph == "rise":
            k = back_out(smooth(t, BOOM, BOOM + .6), 1.8)
            return (1 - k) * depth + state["dy"]
        return max(0.0, state["dy"]) * 2.2
    if ph == "rise":
        whip = {7: .45, 17: .85}.get(seed)
        if t < BOOM:
            d = depth
            if whip is not None and whip <= t < whip + .5:  # a tip whips up and slaps down
                d = depth * (1 - .55 * math.sin(math.pi * (t - whip) / .5))
            return d
        k = back_out(smooth(t, BOOM + .03 * (seed % 5), BOOM + .5 + .03 * (seed % 5)), 1.8)
        return (1 - k) * depth
    if ph == "leave" and seed in SINK:
        s0 = SINK[seed]
        lift = -6 * math.sin(math.pi * smooth(t, s0 - .35, s0))  # it rears, then plunges
        return lift + smooth(t, s0, s0 + .7) ** 1.6 * depth * 1.2
    return 0.0


def curl(pts, seed):
    """One breath runs out from the head along every arm, reaching each arm's tip later than its root."""
    amp, root, *_ = ARMS[seed]
    t = state["T"]
    lag = math.hypot(root[0] - HEADC[0], root[1] - HEADC[1]) / 90
    settle_k = 1.0
    if state["phase"] == "rise" and state["t"] >= BOOM:  # the arms overshoot as they burst up, then settle
        settle_k += 1.6 * math.exp(-(state["t"] - BOOM) * 1.5)
    n = len(pts)
    out = [pts[0]]
    for i in range(1, n):
        u = i / (n - 1)
        th = math.radians(amp * settle_k * math.sin(2 * math.pi * t / BREATH - lag - 1.6 * u) * u)
        vx, vy = pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]
        c, s = math.cos(th), math.sin(th)
        px, py = out[-1]
        out.append((px + vx * c - vy * s, py + vx * s + vy * c))
    d = sunk(seed)
    return [(x, y + d) for x, y in out]


real_arm, real_collar, real_ripple = mod.draw_squid_arm, mod.draw_surf_collar, mod.draw_ripple_arc


def arm(canvas, pts, *a, seed=1, **k):
    c = curl(pts, seed)
    if min(y for _, y in c) > canvas.shape[0] - 2:  # wholly under the frame's foot
        return np.zeros(canvas.shape[:2], bool)
    return real_arm(canvas, c, *a, seed=seed, **k)


def collar(canvas, cx, cy, half_w, *a, seed=1, **k):
    if seed in ARMS and sunk(seed) > ARMS[seed][3] * .6:
        return
    return real_collar(canvas, cx, cy, half_w, *a, seed=seed, **k)


RIPPLES = {77: 7, 267: 11, 296: 17, 63: 21, 257: 2}


def ripple(canvas, cx, cy, *a, **k):
    seed = RIPPLES.get(int(cx))
    if seed in ARMS and sunk(seed) > ARMS[seed][3] * .6:
        return
    return real_ripple(canvas, cx, cy, *a, **k)


mod.draw_squid_arm, mod.draw_surf_collar, mod.draw_ripple_arc = arm, collar, ripple


def risen(base):
    """The risen painter's whole frame over the living sea."""
    state["dy"] = 0.0
    keep = mod.Image
    mod.Image = Shim()
    try:
        out, _ = mod.paint()
    finally:
        mod.Image = keep
    return out, np.any(out != base, axis=2)


def layered(base, T, dy, blink, wet=0.0, sub=0.0):
    """The rest of it where it lies, and the head (with its hero arm) dy below its place: clear above the sea at its
    foot, sunk into it below, its gold eye glowing up through the water; sub (0..1) sinks all of it just under."""
    state["dy"] = dy
    rrgb, rsolid, hero = SW.rest()
    f = base.copy()
    f[rsolid] = rrgb[rsolid]
    hd, eye = SW.head(blink)
    m = hd[..., 3] > 0
    ys, xs = np.nonzero(m)
    ty = ys + int(round(dy))
    ok = (ty >= 0) & (ty < H)
    ys, xs, ty = ys[ok], xs[ok], ty[ok]
    ok = ~BOAT[ty, xs]
    ys, xs, ty = ys[ok], xs[ok], ty[ok]
    rgb = hd[ys, xs, :3].astype(float)
    air = (ty < WLH[xs]) & (sub < .5)
    depth = np.maximum(ty - WLH[xs], 0) + 10 * sub
    e = eye[ys, xs]
    a = np.where(e, .9 * np.exp(-depth / 60), .7 * np.exp(-depth / 22))
    tint = np.where(e[:, None], rgb * np.array([1.0, .8, .45]) + np.array([30, 10, 0]),
                    rgb * np.array([.4, .45, .8]) + np.array([4, 6, 30]))
    clear = (ty < WLH[xs]) * (1 - sub)
    a = (a * (1 - clear) + clear)[:, None]
    tint = tint * (1 - clear[:, None]) + rgb * clear[:, None]
    f[ty, xs] = np.clip(f[ty, xs] * (1 - a) + tint * a, 0, 255).astype(np.uint8)
    body = np.zeros((H, W), bool)
    body[ty[air], xs[air]] = True
    if wet > 0:  # sheets of sea running down its brow
        for x in range(62, 264, 7):
            col = body[:, x]
            if not col.any():
                continue
            y0 = int(np.argmax(col))
            for k in range(2):
                y = y0 + int((T * 50 + x * 3.1 + k * 19) % 38)
                if y + 3 < H and body[y:y + 3, x].all():
                    f[y:y + 3, x] = mix(f[y:y + 3, x], (214, 226, 250), .6 * wet)
    f[hero] = rrgb[hero]  # the hero arm lies over the head's shoulder
    body |= hero & (YY < WLH[None, :])
    return f, body


def line(f, x1, y1, taut=True):
    n = int(max(abs(x1 - ROD[0]), abs(y1 - ROD[1]))) + 1
    for i in range(n):
        k = i / max(n - 1, 1)
        x, y = ROD[0] + (x1 - ROD[0]) * k, ROD[1] + (y1 - ROD[1]) * k + (0 if taut else 10 * k * (1 - k))
        xi, yi = int(round(x)), int(round(y))
        if 0 <= xi < W and 0 <= yi < H:
            f[yi, xi] = mix(f[yi, xi], (226, 222, 236), .75)


WARM = np.array([255, 196, 96], float)
GOLD = np.array([255, 190, 70], float)


def settle(f, base, body, T, eye_glow, dy):
    """Sit it in the moonless night: the night air veiling it, cooler and darker down its flanks; its gold eye's light
    on the sea round its foot; the jetty lamp's flicker on whatever of it is near."""
    g = f.astype(float)
    if body.any():
        sky = base[:, 150:190].astype(float).mean(1)
        veil = g * .9 + sky[:, None, :] * .1
        g[body] = veil[body]
        fl = .14 + .05 * math.sin(T * 11) + .04 * math.sin(T * 23.7 + 1)
        lamp = np.exp(-((XX - 204) ** 2 + (YY - 97) ** 2) / (2 * 22 ** 2)) * fl * 2.2
        g[body] += lamp[body][:, None] * WARM
    if eye_glow > 0:  # the eye's gold on the water just under and round it
        cy = HEADC[1] + dy + 14
        gl = np.exp(-((XX - HEADC[0]) ** 2 / (2 * 46 ** 2) + (YY - cy) ** 2 / (2 * 9 ** 2))) * eye_glow
        sea = ~body & ~FG & (YY >= 136)
        flick = .8 + .2 * np.sin(XX * .7 + YY * 1.3 + T * 4)
        g[sea] += (gl[sea] * flick[sea] * .32)[:, None] * GOLD
    return np.clip(g, 0, 255).astype(np.uint8)


def frame(phase, t, T):
    state["phase"], state["t"], state["T"] = phase, t, T
    base = env.ripple(env.at(T), HORIZON, env.solid, T)
    S["bg"] = base
    rings, shake = [], (0, 0)
    bob = 1.2 * math.sin(2 * math.pi * T / BREATH + .4)
    eye_glow = 1.0
    keep_fx = FG
    if phase == "idle":
        f, body = risen(base)
        dy = 0
    elif phase == "rise":
        sub = 1 - smooth(t, BOOM, BOOM + .12)
        if t < BOOM:  # just under the black water, coming up under the line, its eye a gold slit
            dy = 64 - 58 * smooth(t, .1, BOOM - .1) ** 1.3
            blink = 1 - .65 * smooth(t, .5, 1.1)
        elif t < FALL:
            up = back_out(smooth(t, BOOM, APEX), 1.1)
            fall = smooth(t, HANG, FALL) ** 2
            dy = (20 - 42 * up) * (1 - fall) + 12 * fall + 1.5 * math.sin((t - APEX) * 5) * (t > APEX) * (1 - fall)
            blink = .4 + .6 * smooth(t, BOOM, BOOM + .15) - smooth(t, APEX + .05, APEX + .3) * (1 - fall)
            blink = min(1.0, max(0.0, blink))
        else:
            e = math.exp(-(t - FALL) * 2.8)
            dy = 12 * e * math.cos((t - FALL) * 7) + bob * (1 - e)
            blink = 0.0
        eye_glow = smooth(t, .6, 1.3)
        f, body = layered(base, T, dy, blink, wet=1.0 if BOOM <= t < FALL + 1.2 else 0.0, sub=sub)
        if t > SWAP_R - .05:
            fr, br = risen(base)
            pick = DITHER < smooth(t, SWAP_R, SWAP_R + .4)
            f = np.where(pick[..., None], fr, f)
            body = np.where(pick, br, body)
        keep = FG | body
        hx, hy = SW.HOOK[0], SW.HOOK[1] + dy
        if t < BOOM:  # the line saws at the sea where it goes in; the sea churns round it; tips whip and slap
            ex = 226 + 2.5 * math.sin(t * 29) + 1.5 * math.sin(t * 11)
            hx, hy = ex, 147.0
            white_water(f, .6 - .3 * smooth(t, 0, BOOM), ex - 4, ex + 4, np.full(W, 147.0), FG, T, life=1.0,
                        seed=int(t * 15) % 7)
            for s_, t0 in ((7, .95), (17, 1.35)):
                x, y, hw = ARMS[s_][2]
                burst(f, t - t0, x - hw, x + hw, np.full(W, y), keep, n=60, power=.7, seed=s_, rings=rings)
            if t > 1.0:
                u = smooth(t, 1.0, BOOM)
                dome(f, u * .3, 160, 80, WLH, FG, 4 + 8 * u, 2.0, T, seed=3, rag=.25)
                shake = (int(round(1.2 * u * math.sin(t * 57))), 0)
        line(f, hx, hy, taut=t < FALL + .3)
        # BOOM: the sea bursts off its rising head, and every arm throws the sea up as it breaks out
        dome(f, t - BOOM, 160, 100, WLH, FG, 34, 1.2, T, seed=4, rag=.25)
        clumps(f, t - BOOM, 64, 262, WLH, keep, n=260, power=1.9, seed=71, rings=rings)
        burst(f, t - BOOM, 56, 270, WLH, keep, n=620, power=2.1, seed=72, rings=rings)
        white_water(f, t - BOOM, 60, 262, WLH, FG, T, life=3.2, seed=5)
        for s_ in (7, 11, 3, 5, 17):
            x, y, hw = ARMS[s_][2]
            a = t - BOOM - .03 * (s_ % 5)
            burst(f, a, x - hw, x + hw, np.full(W, y), keep, n=120, power=1.1 * (y / 136), seed=40 + s_, rings=rings)
            white_water(f, a, x - hw, x + hw, np.full(W, y), FG, T, life=2.0, seed=s_)
        # the crash: its head slams back and the sea is thrown up over the jetty
        dome(f, t - FALL + .03, 160, 110, WLH, FG, 44, 1.3, T, seed=6, rag=.25)
        clumps(f, t - FALL, 52, 270, WLH, body, n=280, power=2.2, seed=81, rings=rings)
        burst(f, t - FALL, 46, 276, WLH, body, n=700, power=2.4, seed=82, rings=rings)
        white_water(f, t - FALL, 50, 270, WLH, FG, T, life=3.4, seed=9)
        if BOOM <= t < BOOM + .5:
            a = 1 - (t - BOOM) / .5
            shake = (int(round(3 * a * math.sin(t * 71))), int(round(2.5 * a * math.cos(t * 53))))
        if FALL <= t < FALL + .4:
            a = 1 - (t - FALL) / .4
            shake = (int(round(3.5 * a * math.sin(t * 61))), int(round(2 * a * math.cos(t * 47))))
    else:  # leave
        sink = smooth(t, 2.35, 3.7)
        dy = bob * smooth(t, .3, .8) - 5 * math.sin(math.pi * smooth(t, 1.9, 2.35)) + 84 * sink ** 1.7
        blink = smooth(t, .4, 1.6) * .75 + .25 * smooth(t, 2.0, 2.4)
        eye_glow = 1 - smooth(t, 2.6, 3.8)
        if t < .3:
            fr, br = risen(base)
        f, body = layered(base, T, dy, blink)
        if t < .3:
            pick = DITHER < smooth(t, 0, .3)
            f = np.where(pick[..., None], f, fr)
            body = np.where(pick, body, br)
        keep = FG | body
        for s_, s0 in SINK.items():  # each arm slaps the sea as it goes under
            x, y, hw = ARMS[s_][2]
            burst(f, t - s0 - .1, x - hw - 4, x + hw + 4, np.full(W, y), keep, n=150, power=1.0 * (y / 136) + .3,
                  seed=60 + s_, rings=rings)
            clumps(f, t - s0 - .1, x - hw, x + hw, np.full(W, y), keep, n=40, power=.8 * (y / 136) + .2, seed=s_,
                   rings=rings)
            white_water(f, t - s0 - .1, x - hw, x + hw, np.full(W, y), FG, T, life=2.2, seed=s_)
        # the sea closes over its head in a heap, then boils with its breath
        under = 2.35 + 1.35 * (1 - (1 - 42 / 84) ** (1 / 1.7))
        dome(f, t - 3.05, 160, 96, WLH, FG, 30, 1.4, T, seed=9, rag=.25)
        clumps(f, t - 3.05, 70, 250, WLH, keep, n=200, power=1.5, seed=52, rings=rings)
        burst(f, t - 3.05, 64, 256, WLH, keep, n=420, power=1.6, seed=51, rings=rings)
        white_water(f, t - 3.05, 66, 254, WLH, FG, T, life=3.6, seed=7)
        if t > 3.5:
            rng = np.random.default_rng(int(T * 6))
            for _ in range(int(10 * (1 - smooth(t, 3.5, 6.0)))):
                bx = int(rng.normal(160, 40))
                if 0 < bx < W - 2:
                    env.ring(f, bx, 177, 1 + rng.uniform(0, 4), .8, .7, body)
        if 3.05 <= t < 3.35:
            shake = (int(round(2 * (1 - (t - 3.05) / .3) * math.sin(t * 61))), 0)
    for x, age in rings:
        env.ring(f, x, 177 if x > 40 else 140, 1 + age * 10, .6 + age * 1.8, .8 * (1 - age / .6), body)
    f = settle(f, base, body, T, eye_glow * (1 - smooth(dy, 30, 60)), dy)
    f = env.finish(f, T, body, 177, contacts=(), ripple=False)
    if phase == "rise" and BOOM <= t < BOOM + .15:
        f = mix(f, (236, 226, 255), .3 * (1 - (t - BOOM) / .15))
    if shake != (0, 0):
        f = np.roll(f, shake, axis=(0, 1))
    return f


if __name__ == "__main__":
    import sys
    if len(sys.argv) > 1:
        ims = [frame(ph, float(t), float(t)) for ph, t in (a.split(":") for a in sys.argv[1:])]
        rows = [np.hstack(ims[i:i + 4] + [np.zeros_like(ims[0])] * (-len(ims[i:i + 4]) % 4)) for i in range(0, len(ims), 4)]
        Image.fromarray(np.vstack(rows)).resize((W * 4 * 2, H * 2 * len(rows)), Image.NEAREST).save("squid_v4_stills.png")
    else:
        film(MYTH, env, frame, RISE_LEN, 4, 5.5)
