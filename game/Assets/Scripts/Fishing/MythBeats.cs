using UnityEngine;

namespace Shop
{
    /// <summary>A later mythic's beats, in the order they come (the mock's pattern): the first sign of him, the held
    /// breath, the bite, the fight on the bar, then once he is reeled in his rise out of the sea, his gaze into Satria's
    /// eyes and his leaving; Away is him getting away, off a hooked line or after a bite nobody answered.</summary>
    public enum MythPhase { Sign, Breath, Bite, Fight, Rise, Gaze, Leave, Away }

    /// <summary>
    /// The beats every later mythic shares (<see cref="Myth"/>), each a function of the phase and the seconds into it.
    /// Up to the fight they move Satria and Arlo as Si Gigi Batu's do (<see cref="GigiBeats"/>); the met sequence is the
    /// mythics' own: he rises (Satria thrown back by a fearsome one, staring at one that fills him with awe), the frame
    /// cuts to his eye, then he leaves, and the card comes.
    /// </summary>
    public static class MythBeats
    {
        /// <summary>The sign's pass before the held breath, the breath, the bite's window, and the getting away.</summary>
        public const float Sign = 6, Breath = 3, Bite = 3, Away = 2.5f;
        /// <summary>The met sequence, each mythic's from his film (<see cref="Myth.Up"/>, <see cref="Myth.Leave"/>): the cut
        /// to his eye fills Eye seconds (dark for Cut at each end of it), then he leaves, and the card comes.</summary>
        public const float Eye = 3, Cut = .12f, CardAfter = .2f;
        /// <summary>Seconds into a fearsome one's rise when his breach throws Satria and Arlo back, in the beats below;
        /// each mythic's breach comes at his own <see cref="Myth.Boom"/>.</summary>
        public const float Breach = .45f;

        public static float GazeIn(Myth m) => m.Up;
        public static float GazeOut(Myth m) => m.Up + Eye;
        public static float Gone(Myth m) => GazeOut(m) + m.Leave;
        public static float Card(Myth m) => Gone(m) + CardAfter;

        /// <summary>The gaze's frames: opening, open, his eye's answer to Satria, its echo, the blink.</summary>
        public const int GazeFrames = 5;

        static float Smooth(float t, float a, float b) { var k = Mathf.Clamp01((t - a) / (b - a)); return k * k * (3 - 2 * k); }

        /// <summary>The met sequence's beat and its seconds, from seconds after the reel's end.</summary>
        public static (MythPhase Phase, float T) Met(Myth m, float tau) =>
            tau < GazeIn(m) ? (MythPhase.Rise, tau) : tau < GazeOut(m) ? (MythPhase.Gaze, tau - GazeIn(m)) : (MythPhase.Leave, tau - GazeOut(m));

        /// <summary>How far he has gone (0 still risen, 1 gone), from seconds into his leaving.</summary>
        public static float Out(Myth m, float t) => Smooth(t, 0, m.Leave);

        /// <summary>The seconds his beats below are timed by: in his rise, shifted so his breach falls at Breach.</summary>
        public static float React(Myth m, MythPhase phase, float t) => phase == MythPhase.Rise ? t - m.Boom + Breach : t;

        /// <summary>The gaze's frame at seconds into it: opening, open, his answer, its echo, a blink, open again.</summary>
        public static int GazeFrame(float g) => g < .35f ? 0 : g < 1.3f ? 1 : g < 2 ? 2 : g < 2.6f ? 3 : g < 2.75f ? 4 : 1;

        // the beats up to the fight move them as Si Gigi Batu's do; his getting away as his Lepas (hooked) or Slack
        static GigiPhase? AsGigi(MythPhase phase, bool hooked) => phase switch
        {
            MythPhase.Sign => GigiPhase.Fin,
            MythPhase.Breath => GigiPhase.Breath,
            MythPhase.Bite => GigiPhase.Bite,
            MythPhase.Fight => GigiPhase.Fight,
            MythPhase.Away => hooked ? GigiPhase.Lepas : GigiPhase.Slack,
            _ => null,
        };

        public static GigiCast Cast(MythPhase phase, float t, float pull, bool awe, bool hooked = true)
        {
            if (AsGigi(phase, hooked) is { } g) return GigiBeats.Cast(g, t, pull);
            var c = new GigiCast { Courier = "idle", Arlo = "idle" };
            switch (phase)
            {
                case MythPhase.Rise when awe: // the line goes soft in his hands; Arlo a step back, then still
                    (c.Courier, c.Strain) = t < .5f ? ("reel", true) : ("idle", false);
                    (c.Arlo, c.ArloFrame) = t < 1.2f ? ("startled", (int?)(t < .5f ? 0 : 1)) : ("idle", 0);
                    break;
                case MythPhase.Rise: // braced, then thrown back onto the planks; Arlo startled
                    if (t < .45f) (c.Courier, c.Strain) = ("reel", true);
                    else if (t < .9f) (c.Courier, c.Frame) = ("slip", t < .65f ? 0 : 1);
                    else (c.Courier, c.Frame) = ("knocked", t < 1.2f ? 0 : 1);
                    (c.Arlo, c.ArloFrame) = ("startled", t < .7f ? 0 : 1);
                    break;
                case MythPhase.Gaze: // unseen: the frame is his eye
                    (c.Courier, c.Frame, c.Arlo, c.ArloFrame) = awe ? ("idle", 0, "idle", 0) : ("knocked", 1, "startled", 1);
                    break;
                case MythPhase.Leave when awe: // watching him go; Arlo says his piece
                    c.Arlo = "talk";
                    break;
                case MythPhase.Leave: // getting up slowly as he goes; Arlo says his piece
                    (c.Courier, c.Frame) = t < .8f ? ("knocked", 1) : t < 1.6f ? ("rise", t < 1.2f ? 0 : 1) : ("tired", (int?)null);
                    c.Arlo = t < .4f ? "startled" : "talk";
                    break;
            }
            return c;
        }

        public static GigiAim Aim(MythPhase phase, float t, float pull, bool awe, bool hooked = true)
        {
            if (AsGigi(phase, hooked) is { } g) return GigiBeats.Aim(g, t, pull);
            const int at = GigiBeats.ArloAt;
            switch (phase)
            {
                case MythPhase.Rise when awe: // leaning back to take him in, the rod slack in his hands
                    return new GigiAim(Mathf.Lerp(3, -2.5f, Smooth(t, 0, 1.4f)) + Mathf.Sin(t * 1.3f) * .3f, 1, Mathf.Lerp(3, -2, Smooth(t, 0, 1.4f)),
                        -1.6f, 1, at - 4, Mathf.Lerp(.9f, .25f, Smooth(t, 0, 1.2f)), -1);
                case MythPhase.Rise:
                    return t < .45f
                        ? new GigiAim(-4.5f + Mathf.Sin(Time.time * 34) * .8f, .9f, 2, -4.5f, .92f, GigiBeats.HaulX + 1, .95f, -1)
                        : new GigiAim(-1.8f + Mathf.Sin(t * 1.8f) * .35f, .98f, -8.5f, -2.4f, .97f, 104, .7f, -1);
                case MythPhase.Gaze:
                    return awe ? new GigiAim(-2, 1, -2, -1.6f, 1, at - 4, .25f, -1) : new GigiAim(-1.8f, .98f, -8.5f, -2.4f, .97f, 104, .7f, -1);
                case MythPhase.Leave when awe:
                    return new GigiAim(-1 + Mathf.Sin(t * 1.2f) * .3f, 1, Mathf.Lerp(-2, 0, Smooth(t, 1, 3)), .5f * Mathf.Sin(t * 4.5f), 1,
                        Mathf.Lerp(at - 4, at, Smooth(t, 1.5f, 3)), 0, Mathf.Lerp(-.9f, -.55f, Smooth(t, 0, 1)));
                case MythPhase.Leave:
                    return new GigiAim(t < .8f ? -1.4f : 1 + Mathf.Sin(t * 1.6f) * .3f, t < 1.6f ? .96f : 1, Mathf.Lerp(-8.5f, -4, Smooth(t, .8f, 2.6f)),
                        .6f * Mathf.Sin(t * 4.5f), 1, Mathf.Lerp(104, at, Smooth(t, .4f, 2.6f)), 0, Mathf.Lerp(-.62f, -.46f, Smooth(t, 0, 1.4f)));
                default:
                    return new GigiAim(0, 1, 0, 0, 1, at, 0, -.55f);
            }
        }

        /// <summary>The shoves of his beats between two of their times (from, to]: Si Gigi Batu's up to the fight and on
        /// getting away; a fearsome one's breach throwing Satria and Arlo back.</summary>
        public static GigiAim Kick(MythPhase phase, float from, float to, bool awe, bool hooked = true)
        {
            if (AsGigi(phase, hooked) is { } g) return GigiBeats.Kick(g, from, to);
            var sum = default(GigiAim);
            void At(float when, GigiAim kick) { if (from < when && when <= to) sum += kick; }
            if (phase == MythPhase.Rise)
                At(Breach, awe ? new GigiAim(-20, 1.2f, -10, -24, -1.2f, -30, 0, 0) : new GigiAim(-85, 2.5f, -95, -55, -1.8f, -125, 4, -1.5f));
            return sum;
        }
    }
}
