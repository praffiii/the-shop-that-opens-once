"""Naga Kabut v3: a living serpent. His body is repainted every frame by his own painter along a moving centreline, so
his scales slide along him as he moves; his head (painted once) is turned with RotSprite and rides his neck's end.
Rise: a coil skims the sea, the trunk erupts, the neck pours down out of the fog along its own curve. Risen: the trunk
undulates, the neck sways, the head breathes, turns and works its jaw. Leave: he rears, lunges, swerves and dives, his
whole neck pouring into the sea after his head, then the trunk slides under, its tail tip last."""
from rig import *

MYTH = "naga_kabut"
mod = painter(MYTH)
BG0 = np.array(Image.open(mod.BG_PATH).convert("RGB"))
env = Env(BG0, clouds=[(190, 0, 250, 30, 8)], road=(215, 7), startle=1.3)
WATER = 151
S = {"bg": BG0, "after": False}
HIDE = False
real = {n: getattr(mod, n) for n in ["draw_serpent_segment", "draw_dorsal_frill", "draw_dragon_head", "draw_water_stream",
                                      "draw_bresenham", "draw_brass_hook", "draw_surf_collar", "draw_ripple_arc",
                                      "draw_billowing_mist_ribbon"]}


class Shim:  # the painter opens its background through this: it gets the living one
    def __getattr__(self, n):
        return getattr(Image, n)

    def open(self, p):
        return Image.fromarray(S["bg"])


mod.Image = Shim()

# ---------------------------------------------------------------- the head, painted at each jaw angle, cut out
HINGE = (215.0, 56.0)


def jaw_pt(x, y, jaw):
    if x > HINGE[0] + 1:
        return x, y
    c, sn = math.cos(math.radians(-jaw)), math.sin(math.radians(-jaw))
    dx, dy = x - HINGE[0], y - HINGE[1]
    return HINGE[0] + dx * c - dy * sn, HINGE[1] + dx * sn + dy * c


def capture(jaw):
    def head_a(canvas, neck_mask, protect=None):
        hk = real["draw_dragon_head"](canvas, neck_mask, protect, jaw=jaw)
        S["after"] = True
        return hk

    def drip_a(canvas, x, y0, length, *a, **k):  # the drips off his chin ride his jaw
        if S["after"]:
            x, y0 = jaw_pt(x, y0, jaw)
        return real["draw_water_stream"](canvas, int(round(x)), int(round(y0)), length, *a, **k)

    mod.draw_dragon_head, mod.draw_water_stream = head_a, drip_a
    S["after"] = False
    A, _ = mod.paint()

    def head_b(canvas, neck_mask, protect=None):
        hk = real["draw_dragon_head"](canvas.copy(), neck_mask, protect)
        S["after"] = True
        S["hook0"] = hk
        return hk

    gate = lambda fn: (lambda *a, **k: None if S["after"] else fn(*a, **k))
    mod.draw_dragon_head = head_b
    for n in ("draw_water_stream", "draw_bresenham", "draw_brass_hook"):
        setattr(mod, n, gate(real[n]))
    S["after"] = False
    B, _ = mod.paint()
    for n, f in real.items():
        setattr(mod, n, f)
    m = np.any(A != B, axis=2) & (YY < 140) & (XX < 262)
    ys, xs = np.nonzero(m)
    y0, y1, x0, x1 = ys.min() - 3, ys.max() + 4, xs.min() - 3, xs.max() + 4
    crop = np.dstack([A, np.where(m, 255, 0).astype(np.uint8)])[y0:y1, x0:x1].copy()
    return crop, (x0, y0)


JAWS = range(-8, 17)
HEADS = {j: capture(j) for j in JAWS}
J0 = np.array([206.0, 46.0])  # where the neck meets the head


def scale2x(a):
    p = np.pad(a, ((1, 1), (1, 1), (0, 0)), mode="edge")
    B, D, E, F, Hh = p[:-2, 1:-1], p[1:-1, :-2], p[1:-1, 1:-1], p[1:-1, 2:], p[2:, 1:-1]
    eq = lambda x, y: np.all(x == y, axis=2)
    c = ~eq(B, Hh) & ~eq(D, F)
    out = np.empty((a.shape[0] * 2, a.shape[1] * 2, 4), np.uint8)
    out[0::2, 0::2] = np.where((c & eq(D, B))[..., None], D, E)
    out[0::2, 1::2] = np.where((c & eq(B, F))[..., None], F, E)
    out[1::2, 0::2] = np.where((c & eq(D, Hh))[..., None], D, E)
    out[1::2, 1::2] = np.where((c & eq(Hh, F))[..., None], F, E)
    return out


def head_pose(jaw, ang, at):
    """The head with its jaw swung jaw degrees (repainted by the painter), turned ang degrees (clockwise) about the neck joint, the joint put at at:
    RotSprite (Scale2x three times, turned nearest, read back at pixel centres) so it stays clean pixel art."""
    img, HEAD_AT = HEADS[int(round(max(JAWS[0], min(JAWS[-1], jaw))))]
    if abs(ang) < .5:
        out = np.zeros((H, W, 4), np.uint8)
        ox, oy = int(round(at[0] - J0[0])) + HEAD_AT[0], int(round(at[1] - J0[1])) + HEAD_AT[1]
        h, w = img.shape[:2]
        ys, xs = np.mgrid[0:h, 0:w]
        ty, tx = ys + oy, xs + ox
        ok = (ty >= 0) & (ty < H) & (tx >= 0) & (tx < W) & (img[..., 3] > 0)
        out[ty[ok], tx[ok]] = img[ok]
        return out
    big = scale2x(scale2x(scale2x(img)))
    a = math.radians(ang)
    c, s = math.cos(a), math.sin(a)
    rx, ry = XX + .5 - at[0], YY + .5 - at[1]
    sx = c * rx + s * ry + J0[0] - HEAD_AT[0]
    sy = -s * rx + c * ry + J0[1] - HEAD_AT[1]
    qx, qy = np.floor(sx * 8).astype(int), np.floor(sy * 8).astype(int)
    ok = (qx >= 0) & (qx < big.shape[1]) & (qy >= 0) & (qy < big.shape[0])
    out = np.zeros((H, W, 4), np.uint8)
    out[ok] = big[qy[ok], qx[ok]]
    return out


def turn(p, ang, at):
    a = math.radians(ang)
    v = np.array(p, float) - J0
    return at + np.array([math.cos(a) * v[0] - math.sin(a) * v[1], math.sin(a) * v[0] + math.cos(a) * v[1]])


# ---------------------------------------------------------------- the paths his body runs along
class Path:
    def __init__(self, pts):
        self.c = mod.catmull_rom(pts, steps=24)
        self.cum = mod.curve_lengths(self.c)
        self.L = self.cum[-1]

    def at(self, s):
        x, y, tx, ty, _ = mod.sample_arclen(self.c, self.cum, s)
        return np.array([x, y]), np.array([tx, ty])

    def near(self, p):
        d = [math.hypot(x - p[0], y - p[1]) for x, y in self.c]
        return self.cum[int(np.argmin(d))]

    def pts(self, s0, s1, step=12, bend=None):
        n = max(3, int((s1 - s0) / step) + 1)
        out = []
        for i in range(n):
            s = s0 + (s1 - s0) * i / (n - 1)
            p, t = self.at(s)
            if bend is not None:
                p = p + bend(s, p) * np.array([-t[1], t[0]])
            out.append((float(p[0]), float(p[1])))
        return out


T0 = [(289, 176), (292, 146), (295, 112), (293, 76), (288, 40), (281, 8), (273, -24)]
TRUNK = Path([(253, 536), (259, 476), (265, 416), (271, 356), (277, 296), (283, 236), (286, 206)] + T0 +
             [(265, -56), (257, -88), (249, -120), (241, -152)])
TR0, TR1 = TRUNK.near(T0[0]), TRUNK.near(T0[-1])
TL = TR1 - TR0
M_A, M_B = TR0 - 300, TR1 + 80  # the trunk's stretch of body: from under the sea to past the top of the frame

N0 = [(246, -26), (233, -4), (222, 17), (213, 35), (206, 46)]
NECK = Path([(246 + 26 * k, -26 - 44 * k) for k in range(22, 0, -1)] + N0 +
            [(200, 58), (197, 71), (200, 86), (209, 101), (222, 116), (236, 131), (247, 148), (254, 170), (258, 210), (261, 270), (262, 350), (262, 440)])
NJ = NECK.near(N0[-1])  # the head's place on it
NL = NJ - NECK.near(N0[0])
NECK_LEN = 850  # the neck behind the head: always runs back up out of the frame to the arch and the trunk


def angle_of(t):
    return math.degrees(math.atan2(t[1], t[0]))


REST_T = angle_of(NECK.at(NJ)[1])


def taper(m, end, k=90):
    return math.sqrt(min(1.0, max(0.0, (end - m) / k)))


# ---------------------------------------------------------------- the painter, steered
def seen(pts, pad=26):
    return any(-pad < x < W + pad and -pad < y < H + pad for x, y in pts)


def seg(canvas, pts, r_fn, twist_fn, *a, **k):
    if pts[0] == T0[0]:
        u, bend = S["u"], S["trunk_bend"]
        s0, s1 = M_A + u, min(M_B + u, TRUNK.L - 1)
        if S["hump"] is not None:
            real["draw_serpent_segment"](canvas, S["hump"], lambda t: 8 * math.sin(math.pi * (.06 + .88 * t)) ** .5, twist_fn, *a, **k)
        if s1 - s0 < 8 or S["trunk_gone"]:
            return np.zeros((H, W), bool)
        L = s1 - s0
        r = lambda t: mod_trunk_r(min(1, max(0, (s0 + t * L - u - TR0) / TL))) * taper(s0 + t * L - u, M_B)
        tw = lambda t: twist_fn(min(1, max(0, (s0 + t * L - u - TR0) / TL)))
        pts = TRUNK.pts(s0, s1, bend=bend)
        if not seen(pts):
            return np.zeros((H, W), bool)
        return real["draw_serpent_segment"](canvas, pts, r, tw, *a, **k)
    if pts[0] == N0[0]:
        sh = S["sh"]
        if S["gone"]:
            S["neck_mask"] = np.zeros((H, W), bool)
            return S["neck_mask"]
        s0 = sh - NECK_LEN
        L = NECK_LEN
        r = lambda t: (17.4 - 2.4 * min(1, max(0, (s0 + t * L - (NJ - NL)) / NL))) * taper(-(s0 + t * L), -(sh - NECK_LEN) + 0, 1) * (1 if True else 0)
        r2 = lambda t: max(.8, r(t) * min(1.0, (t * L / 95) ** .8))  # a long tail, tapering to a point
        k = dict(k)
        k["waterline_y_fn"] = lambda x: WATER
        pts = NECK.pts(s0, sh, bend=S["neck_bend"])
        m = real["draw_serpent_segment"](canvas, pts, r2, twist_fn, *a, **k) if seen(pts) else np.zeros((H, W), bool)
        S["neck_mask"] = m
        return m
    return real["draw_serpent_segment"](canvas, pts, r_fn, twist_fn, *a, **k)


def frill(canvas, pts, r_fn, side, ramp, *a, **k):
    if pts[0] == T0[0]:
        u = S["u"]
        s0, s1 = M_A + u, min(M_B + u, TRUNK.L - 1)
        if s1 - s0 < 30 or S["trunk_gone"]:
            return
        L = s1 - s0
        k = dict(k)
        k["start_t"] = min(1, max(0, (TR0 + .14 * TL + u - s0) / L))
        k["end_t"] = min(1, max(0, (M_B - 60 + u - s0) / L))
        r = lambda t: mod_trunk_r(min(1, max(0, (s0 + t * L - u - TR0) / TL))) * taper(s0 + t * L - u, M_B)
        pts = TRUNK.pts(s0, s1, bend=S["trunk_bend"])
        return real["draw_dorsal_frill"](canvas, pts, r, side, ramp, *a, **k) if seen(pts) else None
    if pts[0] == N0[0]:
        sh = S["sh"]
        if S["gone"]:
            return
        s0, L = sh - NECK_LEN, NECK_LEN
        k = dict(k)
        k["start_t"] = 70 / L
        k["end_t"] = (L - .32 * NL) / L
        k["waterline_y_fn"] = lambda x: WATER
        r = lambda t: 17.4 - 2.4 * min(1, max(0, (s0 + t * L - (NJ - NL)) / NL))
        pts = NECK.pts(s0, sh, bend=S["neck_bend"])
        return real["draw_dorsal_frill"](canvas, pts, r, side, ramp, *a, **k) if seen(pts) else None
    return real["draw_dorsal_frill"](canvas, pts, r_fn, side, ramp, *a, **k)


def mod_trunk_r(t):
    return 21.8 - 4.2 * t + 1.2 * math.sin(t * math.pi)


def head(canvas, neck_mask, protect=None):
    S["after"] = True
    if S["head_gone"]:
        return 0, 0
    img = head_pose(S["jaw"], S["ang"], S["at"])
    m = img[..., 3] > 0
    m[WATER:] = False
    if protect is not None:
        m &= ~protect
    canvas[m] = img[m, :3]
    S["head_mask"] = m
    if S["entry"] is not None:
        x, k = S["entry"]
        real["draw_surf_collar"](canvas, x, WATER + 1.5, 12 + 10 * k, crest_h=3 + 6 * k, protect=protect, seed=7)
    hx, hy = turn(S.get("hook0", (211, 56)), S["ang"], S["at"])
    return hx, hy


def stream(canvas, x, y0, length, *a, **k):
    if S["after"]:
        return
    if S["u"] != 0 or S["trunk_gone"]:
        return
    return real["draw_water_stream"](canvas, x + S["trunk_dx"](y0), y0, length, *a, **k)


def collar(canvas, cx, cy, half_w, crest_h=4.6, protect=None, seed=1):
    if S["trunk_foam"] <= 0:
        return
    f = S["trunk_foam"]
    return real["draw_surf_collar"](canvas, cx + S["trunk_dx"](150), cy, half_w * min(1, f), crest_h * max(1, f) if f > 1 else crest_h * f, protect, seed)


def ripple(canvas, cx, cy, rx, ry, *a, **k):
    if S["trunk_foam"] <= 0 or cy < 150:
        return real["draw_ripple_arc"](canvas, cx, cy, rx, ry, *a, **k) if cy < 150 else None
    return real["draw_ripple_arc"](canvas, cx + S["trunk_dx"](150), cy, rx * (1 + .1 * math.sin(S["T"] * 3)), ry, *a, **k)


def mist(canvas, puffs, base_y, *a, **k):
    T = S["T"]
    d = 2.6 * T
    pf = [(x + d * (1 + .15 * i), y + .8 * math.sin(T * .9 + i), w * (1 + .08 * math.sin(T * 1.3 + i * 2)), h) for i, (x, y, w, h) in enumerate(puffs)]
    return real["draw_billowing_mist_ribbon"](canvas, pf, base_y, *a, **k)


gate = lambda fn: (lambda *a, **k: None if S["after"] else fn(*a, **k))
mod.draw_serpent_segment, mod.draw_dorsal_frill, mod.draw_dragon_head = seg, frill, head
mod.draw_water_stream, mod.draw_surf_collar, mod.draw_ripple_arc, mod.draw_billowing_mist_ribbon = stream, collar, ripple, mist
mod.draw_bresenham, mod.draw_brass_hook = gate(real["draw_bresenham"]), gate(real["draw_brass_hook"])

# ---------------------------------------------------------------- the choreography
DRIPS = [(118, 104, 1.7, 0), (101, 102, 2.3, .8)]


def pose(phase, t):
    """Sets S for this moment: u (trunk slid along its path, <0 under), sh (head's place on the neck path), bends, the
    head's turn and jaw, the foam."""
    tt = t + {"rise": 0, "idle": 2.6, "leave": 6.6}[phase]
    w = 2 * math.pi * tt / 3.4
    wave = lambda s, p: 3.6 * math.sin(w - .035 * (s - TR0)) * min(1.3, max(0, (176 - p[1]) / 140))
    S["trunk_bend"] = wave
    S["trunk_dx"] = lambda y: 3.6 * math.sin(w - .035 * (176 - y)) * min(1.3, max(0, (176 - y) / 140))
    sway = lambda s: 4.2 * math.sin(w * 1.1 - .03 * (NJ - s) + 1) * min(1, max(0, (s - (NJ - NL - 40)) / (NL + 40))) ** 1.5
    S["neck_bend"] = lambda s, p: sway(s)
    sh = NJ + 2.2 * math.sin(2 * w)  # breathing: the head pushes out and draws back along the neck
    turn_extra = 3.5 * math.sin(w + .6)
    c = tt % 3.4
    jaw = 4 + 5 * math.sin(2 * w)  # the jaw works
    jaw = jaw * (1 - smooth(c, 1.85, 2.0)) - 7 * (smooth(c, 1.85, 2.0) - smooth(c, 2.1, 2.25))  # snaps shut
    jaw += 16 * (smooth(c, 2.1, 2.3) - smooth(c, 2.6, 3.0))  # and roars wide
    u, foam, hump, entry = 0.0, 1.0, None, None
    head_gone, gone = False, False
    S["fog"] = 0
    if phase == "rise":
        # a coil skims the sea first, left to right
        k = smooth(t, 0, 1.0)
        if 0 < k < 1:
            x0, h = 200 + 100 * k, 16 * math.sin(math.pi * k)
            hump = [(x0 - 40, 176), (x0 - 22, 158 - h * .6), (x0, 152 - h), (x0 + 22, 158 - h * .6), (x0 + 40, 176)]
        e = back_out((t - .55) / 1.0, 1.1) if t > .55 else 0
        u = -(M_B - TR0 + 6) * (1 - e)
        foam = 0 if t < .5 else 1 + 1.6 * (1 - smooth(t, .6, 1.8))
        en = back_out((t - 1.1) / 1.4, .7) if t > 1.1 else 0
        sh = NJ - 190 * (1 - en) + (sh - NJ) * en
        jaw = jaw * smooth(t, 1.9, 2.6)
    elif phase == "leave":
        rear = smooth(t, 0, .4) - smooth(t, .4, .7)
        go = smooth(t, .5, 2.6) ** 1.6
        sh = sh - 14 * rear + (NECK.L - NJ - 20) * go
        turn_extra -= 14 * rear
        jaw = jaw * (1 - smooth(t, 0, .25)) + 16 * (smooth(t, 0, .3) - smooth(t, .8, 1.2))  # a last roar
        u = 150 * go  # his trunk feeds up over the arch into the neck pouring down into the sea
        S["fog"] = smooth(t, 1.9, 2.6) - smooth(t, 2.85, 3.4)  # the fog closes over him, and opens on an empty sea
        gone = t >= 2.7
        p_head = NECK.at(sh)[0]
        if p_head[1] > WATER - 30:
            under = (sh - NECK.near((252, 156)))
            entry = (float(NECK.at(NECK.near((250, 150)))[0][0]), max(0, 1 - max(0, under - NECK_LEN) / 60))
        head_gone = p_head[1] > WATER + 90 or gone
        if gone:
            foam, entry = 0, None
    S["gone"] = phase == "leave" and gone
    S["u"], S["sh"], S["hump"], S["trunk_foam"], S["entry"], S["head_gone"] = u, sh, hump, foam, entry, head_gone
    S["trunk_gone"] = M_B + u < TR0 - 2 or S["gone"]
    if HIDE:  # the same moment with him away: the sea, sky and mist alone
        S.update(gone=True, head_gone=True, trunk_gone=True, hump=None, trunk_foam=0, entry=None)
    p, tg = NECK.at(sh)
    ang = angle_of(tg) - REST_T
    ang = (ang + 180) % 360 - 180
    S["ang"] = max(-80, min(80, ang)) * smooth(sh, NJ + 6, NJ + 34)  # turned only when he swerves to dive
    S["at"] = p + sway(sh) * np.array([-tg[1], tg[0]])
    S["jaw"] = jaw


def fog(k, T):
    """How thick a bank of fog rolling over the right of the frame is at each pixel, k its thickness (1 hides him), in
    stepped pixel strata."""
    n = np.sin(XX * .05 - T * 1.8 + YY * .23) + .8 * np.sin(XX * .021 + YY * .09 + T * .7) + .5 * np.sin(YY * .55 + XX * .01)
    base = np.clip((XX - 70) / 150, 0, 1) * .85 + .15
    return np.floor(np.clip(k * 1.3 * base + .18 * n * k, 0, .97) * 7) / 7


def curtain(f, k, T):
    if k <= 0:
        return f
    a = fog(k, T)
    return (f * (1 - a[..., None]) + np.array(mod.FOG_PALE, np.float32) * a[..., None]).astype(np.uint8)


def frame(phase, t, T):
    S["T"] = T
    pose(phase, t)
    base = env.at(T)
    base = env.ripple(base, HORIZON, env.solid, T)
    S["bg"], S["after"] = base, False
    S["head_mask"] = np.zeros((H, W), bool)
    out, _ = mod.paint()
    body = np.abs(out.astype(int) - base.astype(int)).sum(axis=2) > 90
    f = out.copy()
    if phase == "rise":
        splash(f, t - .55, (262, 318), WATER, n=70, seed=3)
        splash(f, t - .2, (220, 300), WATER, n=24, seed=4, life=.8)
    if phase == "leave":
        if S["entry"] is not None:
            t_in = next(tt for tt in np.arange(0, 3.4, 1 / 60) if (pose("leave", tt) or True) and NECK.at(S["sh"])[0][1] > WATER - 30)
            pose(phase, t)
            splash(f, t - t_in - .1, (S["entry"][0] - 30, S["entry"][0] + 30), WATER, n=70, seed=9)

    f = env.finish(f, T, body, WATER, contacts=contacts_of(body & (YY < WATER), WATER),
                   drips=DRIPS if phase == "idle" else (), ripple=False)
    return curtain(f, S["fog"], T)


if __name__ == "__main__":
    import sys
    if len(sys.argv) > 1:  # quick stills: phase:t ...
        ims = []
        for a in sys.argv[1:]:
            ph, t = a.split(":")
            ims.append(frame(ph, float(t), float(t)))
        Image.fromarray(np.hstack(ims)).resize((W * 2 * len(ims), H * 2), Image.NEAREST).save("naga_v3_stills.png")
    else:
        film(MYTH, env, frame, 2.6, 4, 3.4)
