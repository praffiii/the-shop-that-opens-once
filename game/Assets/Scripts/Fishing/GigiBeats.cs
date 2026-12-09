using UnityEngine;

namespace Shop
{
    /// <summary>Si Gigi Batu's beats, in the order they come. The coil is the fight's last breath once the bar is won,
    /// before he rises; Lepas is him getting away off a hooked line, Slack after a bite nobody answered.</summary>
    public enum GigiPhase { Fin, Breath, Bite, Fight, Coil, Rise, Lepas, Slack }

    /// <summary>Who stands how: the poses (a frame when the beat picks it, else the clock's), and Satria straining.</summary>
    public struct GigiCast
    {
        public string Courier, Arlo;
        public int? Frame, ArloFrame;
        public bool Strain;
    }

    /// <summary>Where their springs are pulled (or, as a kick, how hard they are shoved): Satria's lean, squash and step,
    /// Arlo's lean, squash and feet x, and the rod's tension (its bend) and angle.</summary>
    public struct GigiAim
    {
        public float Lean, Squash, Step, ArloLean, ArloSquash, ArloX, RodTension, RodAngle;

        internal GigiAim(float lean, float squash, float step, float arloLean, float arloSquash, float arloX, float rodTension, float rodAngle) =>
            (Lean, Squash, Step, ArloLean, ArloSquash, ArloX, RodTension, RodAngle) = (lean, squash, step, arloLean, arloSquash, arloX, rodTension, rodAngle);

        public static GigiAim operator +(GigiAim a, GigiAim b) => new(a.Lean + b.Lean, a.Squash + b.Squash, a.Step + b.Step,
            a.ArloLean + b.ArloLean, a.ArloSquash + b.ArloSquash, a.ArloX + b.ArloX, a.RodTension + b.RodTension, a.RodAngle + b.RodAngle);
    }

    /// <summary>
    /// Si Gigi Batu's beats as the approved mock times them (docs/superpowers/specs/2026-12-05-si-gigi-batu-animated-art/
    /// mock.src.html: castPoses, castTargets, bakeSprings' kicks, swimPhase and the shakes), each a function of the
    /// phase and the seconds into it. The rise counts from the coil's end, Lepas and Slack from the escape. pull (0-1) is
    /// how hard he is dragging Satria, the mock's fightPos pull; the view gives it from the bar.
    /// </summary>
    public static class GigiBeats
    {
        public const float Coil = .8f, Burst = .48f, Up = 2.05f, EyeIn = 3.45f, EyeOut = 6.05f, Brace = 6.25f,
            Snap = 6.45f, SnapEnd = 6.69f, SinkFrom = 7.18f, SinkTo = 8.38f, TailFrom = 8.20f, TailTop = 9.15f,
            TailDown = 9.55f, TailEnd = 10.22f, FadeEnd = 11.25f, Card = 11.35f, Lepas = 2f;
        public const int ArloAt = 116, HaulX = 158;
        /// <summary>The springs' stiffness and damping, as Spring.cs and the mock bake them, and the clamps after each step.</summary>
        public static readonly GigiAim Stiff = new(130, 240, 90, 130, 240, 90, 180, 120), Damp = new(11, 12, 12, 11, 12, 12, 14, 14);
        public const float MinSquash = .76f, MaxSquash = 1.24f, MinStep = -18, MaxStep = 7.5f, MinArloX = 98, MaxArloX = 165;

        const float HookOff = SinkFrom + .42f; // the hook let go, the line slack

        static float Clamp01(float v) => Mathf.Clamp01(v);
        static float Smooth(float t, float a, float b) { var k = Clamp01((t - a) / (b - a)); return k * k * (3 - 2 * k); }
        static float Span(float t, float a, float b) => Clamp01((t - a) / (b - a));
        static float Lerp(float a, float b, float k) => a + (b - a) * k;
        static bool Hard(GigiPhase phase, float pull) => phase == GigiPhase.Coil || pull > .46f;

        public static GigiCast Cast(GigiPhase phase, float t, float pull)
        {
            var c = new GigiCast { Courier = "idle", Arlo = "fish" };
            switch (phase)
            {
                case GigiPhase.Fin: // staring at the fin; Arlo jolted, then held trembling
                    c.Frame = t > .6f ? 0 : null;
                    if (t >= .22f) (c.Arlo, c.ArloFrame) = ("startled", t < .55f ? 0 : 1);
                    break;
                case GigiPhase.Breath: // dead still; Arlo whispers, then holds still
                    c.Frame = 0;
                    (c.Arlo, c.ArloFrame) = t < .2f ? ("startled", (int?)1) : t < 2.8f ? ("talk", null) : ("idle", 0);
                    break;
                case GigiPhase.Bite: // jerked forward; Arlo startled, then to the rod
                    if (t < .14f) c.Frame = 0;
                    else c.Courier = "reel";
                    (c.Arlo, c.ArloFrame) = t < .5f ? ("startled", t < .25f ? 0 : 1) : ("haul", (int?)null);
                    break;
                case GigiPhase.Fight:
                case GigiPhase.Coil:
                    (c.Courier, c.Strain, c.Arlo) = ("reel", Hard(phase, pull), "haul");
                    break;
                case GigiPhase.Rise:
                    Rise(ref c, t);
                    break;
                case GigiPhase.Lepas: // the line jerks off him: thrown back, then panting; Arlo startled, then silent
                    if (t < .42f) (c.Courier, c.Frame) = ("slip", t < .22f ? 0 : 1);
                    else c.Courier = "tired";
                    (c.Arlo, c.ArloFrame) = t < .35f ? ("startled", t < .18f ? 0 : 1) : ("idle", (int?)0);
                    break;
                case GigiPhase.Slack: // nothing was hooked: the rod let down, no recoil; Arlo stops where he is, silent
                    (c.Courier, c.Arlo, c.ArloFrame) = ("tired", "idle", 0);
                    break;
            }
            return c;
        }

        static void Rise(ref GigiCast c, float r)
        {
            bool Jolt(float to) => r < to || r >= SnapEnd && r < SnapEnd + .28f;
            if (r < Burst) (c.Courier, c.Strain, c.Arlo) = ("reel", true, "haul");
            else if (r < 1.05f) (c.Courier, c.Arlo, c.ArloFrame) = ("slip", "startled", 0); // thrown back through the spray
            else if (r < 7.75f) // sprawled back on the planks, jolted again as the jaws slam
            {
                (c.Courier, c.Frame) = ("knocked", Jolt(1.38f) ? 0 : 1);
                (c.Arlo, c.ArloFrame) = r < 7.45f ? ("startled", Jolt(1.25f) ? 0 : 1) : ("talk", (int?)null);
            }
            else if (r < 8.55f) (c.Courier, c.Frame, c.Arlo) = ("rise", r < 8.15f ? 0 : 1, "talk");
            else if (r < TailEnd - .07f) (c.Courier, c.Frame, c.Arlo) = ("idle", 0, "talk");
            else if (r < 11.05f) // the slap's spray: both under their arms
            {
                var sf = r - (TailEnd - .07f);
                var f = sf < .32f ? 0 : (int)Mathf.Floor(sf * 4) % 2;
                (c.Courier, c.Frame, c.Arlo, c.ArloFrame) = ("shield", f, "shield", f);
            }
            else (c.Courier, c.Arlo) = ("tired", r < 12.7f ? "talk" : "idle");
        }

        public static GigiAim Aim(GigiPhase phase, float t, float pull)
        {
            switch (phase)
            {
                case GigiPhase.Fin: // leaning in to stare; Arlo a step back
                {
                    var notice = Smooth(t, .3f, 1.4f);
                    var a = new GigiAim(Lerp(0, 3.6f, notice) + Mathf.Sin(t * 1.4f) * .35f, 1, Lerp(0, 1.8f, Smooth(t, .8f, 2.5f)), 0, 1, ArloAt, Smooth(t, 5.55f, 6) * .08f, Lerp(-.46f, -.52f, notice));
                    if (t >= .22f) (a.ArloX, a.ArloLean) = (ArloAt - 6, -2 + Mathf.Sin(t * 2.2f) * .3f);
                    return a;
                }
                case GigiPhase.Breath: // held still, a little squashed; the float nibbled at the end
                {
                    var nib = t > 2.55f ? Mathf.Sin((t - 2.55f) * 28) * .5f * Smooth(t, 2.55f, 2.85f) : 0;
                    return new GigiAim(2.6f + nib, .94f, 1.8f, t < 2.8f ? -1.4f + Mathf.Sin(t * 4.5f) * .45f : -1, 1, ArloAt - 8,
                        .14f + (t > 2.55f ? .1f * Smooth(t, 2.55f, 2.95f) : 0), -.55f);
                }
                case GigiPhase.Bite: // jerked toward the sea; Arlo back, then at the rod
                    return new GigiAim(Lerp(7.8f, 4.5f, Smooth(t, .3f, .9f)), t < .3f ? .92f : .96f, Lerp(6, 4, Smooth(t, .35f, .95f)),
                        t < .5f ? -5 : 3.2f, 1, t < .5f ? ArloAt - 10 : HaulX + 2, .98f, -1);
                case GigiPhase.Fight:
                case GigiPhase.Coil: // dragged and digging in, harder than Raja Muara; Arlo hauling behind
                {
                    var coil = phase == GigiPhase.Coil ? Smooth(t, 0, Coil) : 0;
                    var hard = pull > .48f || coil > .35f;
                    var tt = Time.time;
                    var step = hard ? Lerp(3.5f, 6.8f, Mathf.Max(pull, coil)) : Lerp(1, 3, pull);
                    return new GigiAim(hard ? 5.4f + Mathf.Sin(tt * 31) * 1.15f - coil * 2.5f : -5.2f - 1.8f * Mathf.Abs(Mathf.Sin(tt * 9)),
                        hard ? .92f : .97f, step, hard ? 3.4f + Mathf.Sin(tt * 27) * .7f : -4.4f - Mathf.Abs(Mathf.Sin(tt * 9)) * .9f,
                        hard ? .94f : .98f, HaulX - 1 + Mathf.Clamp(step, 0, 6.8f) * .45f,
                        Mathf.Clamp(.7f + .3f * Mathf.Max(pull, coil) + .14f * Mathf.Abs(Mathf.Sin(tt * 5.2f)), .55f, 1), -1);
                }
                case GigiPhase.Rise:
                    return RiseAim(t);
                case GigiPhase.Lepas: // recoil, then slumped and panting; Arlo back at his place, still
                    return t < .45f
                        ? new GigiAim(-6.5f, .94f, -1, t < .35f ? -4 : 0, 1, ArloAt, 0, -.95f)
                        : new GigiAim(2.4f + Mathf.Sin(t * 6) * .35f, .96f + Mathf.Sin(t * 6) * .02f, -3, 0, 1, ArloAt, 0, -.4f);
                default: // Slack: the rod let down where he stands, Arlo back to his place
                    return new GigiAim(1.5f, .97f, 0, 0, 1, ArloAt, 0, -.4f);
            }
        }

        static GigiAim RiseAim(float r)
        {
            if (r < Burst) return new GigiAim(-4.5f + Mathf.Sin(Time.time * 34) * .8f, .9f, 2, -4.5f, .92f, HaulX + 1, .95f, -1); // braced at the bulge
            if (r < 1.05f) return new GigiAim(-7.5f, 1.04f, -8.5f, -4.5f, .92f, 104, .88f, -1); // thrown back
            if (r < Brace) return new GigiAim(-1.8f + Mathf.Sin(r * 1.8f) * .35f, .98f, -8.5f, -2 + Mathf.Sin(r * 2.1f) * .3f, .98f, 104, .68f + Mathf.Sin(r * 2) * .06f, -1);
            if (r < SnapEnd) return new GigiAim(-2.4f, .95f, -8.5f, -2.6f, .95f, 104, Lerp(.72f, .96f, Span(r, Brace, SnapEnd)), -1);
            if (r < SinkFrom) // the slam's shudder
            {
                var dt = r - SnapEnd;
                var shud = Mathf.Sin(dt * 58) * Mathf.Exp(-dt * 6.5f);
                return new GigiAim(-3.6f + shud * 3, .94f, -9.5f, -3.6f + shud * 2.4f, .95f, 102, Lerp(.95f, .78f, Span(r, SnapEnd, SinkFrom)), -1);
            }
            if (r < TailEnd - .07f) // he sinks; Satria gets up slowly, Arlo comes forward talking
            {
                var gotUp = Smooth(r, 8.55f, 9.6f);
                return new GigiAim(r < 7.75f ? -1.4f : r < 8.55f ? 1.8f : 1 + Mathf.Sin(r * 1.6f) * .3f, r < 7.75f ? .96f : r < 8.55f ? .95f : 1,
                    r < 7.75f ? -9.5f : r < 8.55f ? -7.5f : Lerp(-7.5f, -5.5f, gotUp),
                    r < 7.55f ? -2.2f : .6f * Mathf.Sin(r * 4.5f), 1, r < 7.55f ? 102 : Lerp(102, 112, Smooth(r, 7.55f, 8.8f)),
                    r < HookOff ? Lerp(.78f, .55f, Span(r, SinkFrom, HookOff)) : 0,
                    r < HookOff ? -1 : Lerp(-.62f, -.46f, Smooth(r, HookOff, 9.2f)));
            }
            if (r < 11.05f) return new GigiAim(-2.8f, .93f, -8.5f, -2.4f, .93f, 106, 0, -.58f); // under their arms in the spray
            var pant = Mathf.Sin(r * 6); // the card: panting; Arlo finishes, then back to his place
            return new GigiAim(2.2f + pant * .4f, .96f + pant * .022f, -8.5f, r < 12.7f ? .5f * Mathf.Sin(r * 4.8f) : 0, 1,
                Lerp(106, ArloAt, Smooth(r, 11.05f, 12.6f)), 0, -.4f);
        }

        /// <summary>The shoves the beat gives the springs' velocities between two of its times (from, to]: the bite's jerk,
        /// the breach, the landing, the slam, the hook let go, getting up, the slap; Lepas' recoil; Arlo's start at the fin.</summary>
        public static GigiAim Kick(GigiPhase phase, float from, float to)
        {
            var sum = default(GigiAim);
            void At(float when, GigiAim kick) { if (from < when && when <= to) sum += kick; }
            switch (phase)
            {
                case GigiPhase.Fin: At(.22f, new GigiAim(0, 0, 0, -24, -1.4f, -18, 0, 0)); break;
                case GigiPhase.Bite: At(0, new GigiAim(50, 2, 34, -32, -1.6f, -16, 9, -2.5f)); break;
                case GigiPhase.Lepas: At(0, new GigiAim(-72, 2.2f, -34, -36, -1.4f, -85, -10, -4.2f)); break;
                case GigiPhase.Rise:
                    At(Burst, new GigiAim(-85, 2.5f, -95, -55, -1.8f, -125, 4, -1.5f));
                    At(1.05f, new GigiAim(-18, -4.2f, -8, 0, 0, 0, 0, 0));
                    At(SnapEnd, new GigiAim(-62, -3.8f, -18, -54, -3.2f, -18, 6, -1.2f));
                    At(HookOff, new GigiAim(0, 0, 0, 0, 0, 0, -7, -2));
                    At(7.75f, new GigiAim(8, -1.5f, 10, 0, 0, 0, 0, 0));
                    At(8.55f, new GigiAim(0, 1.8f, 8, 0, 0, 0, 0, 0));
                    At(TailEnd - .07f, new GigiAim(-58, -3.5f, -30, -52, -3.2f, -28, 0, -2));
                    break;
            }
            return sum;
        }

        /// <summary>How fast his swim's wave runs (radians a second): calm as the fin comes, slower in the held breath, up
        /// to full lunging speed over the bite, slowing again as he coils and rises; getting away, a burst that settles.
        /// The view sums it each frame, so his wave never jumps however long the fight lasts.</summary>
        public static float Speed(GigiPhase phase, float t) => phase switch
        {
            GigiPhase.Fin => 2.4f,
            GigiPhase.Breath => 2,
            GigiPhase.Bite => 2 + 5.6f * Mathf.Clamp01(t),
            GigiPhase.Fight => 7.6f,
            GigiPhase.Coil => 7.6f - 3.4f * Mathf.Clamp01(t / Coil),
            GigiPhase.Rise => 4.2f,
            _ => 3 + 6.4f * Mathf.Exp(-Mathf.Max(0, t) * 1.15f), // Lepas, Slack
        };

        /// <summary>How far the frame shakes (px): the jaws' slam, and the tail's slap on the sea.</summary>
        public static float Shake(GigiPhase phase, float t)
        {
            if (phase != GigiPhase.Rise) return 0;
            if (t >= SnapEnd && t < SnapEnd + .38f) return Mathf.Round(4.2f * Mathf.Exp(-(t - SnapEnd) * 8.5f));
            if (t >= TailEnd - .08f && t < TailEnd + .26f) return Mathf.Round(2.4f * Mathf.Exp(-Mathf.Max(0, t - (TailEnd - .06f)) * 10));
            return 0;
        }
    }
}
