using UnityEngine;

namespace Shop
{
    /// <summary>
    /// A fish hanging from the line by its mouth, as the mock's swing: a pendulum pushed by every jerk of the hook, that
    /// fights in bursts, each one throwing the swing about and curling the body hard.
    /// </summary>
    public sealed class Swing
    {
        const float Gravity = 420, Damping = 1.4f, Reach = 13, MaxPush = 2600;

        bool set, fighting;
        Vector2 hook, speed;
        float spin, thrash, phase, clock;

        /// <summary>Radians from straight down.</summary>
        public float Angle { get; private set; } = .9f;

        /// <summary>How far the body is curled at d (0 at the mouth, 1 at the tail), in px across it.</summary>
        public float Curl(float d) => thrash * Mathf.Sin(phase - d * 5) * Mathf.Pow(d, 1.5f);

        /// <param name="kick">0-1: how often it fights in bursts.</param>
        public void Step(Vector2 at, float dt, float kick)
        {
            dt = Mathf.Clamp(dt, 1e-3f, Spring.MaxStep); // a slow frame would swing it off the screen and on to NaN
            if (!set) (set, hook, spin) = (true, at, -2);
            var v = (at - hook) / dt;
            var push = new Vector2(Mathf.Clamp((v.x - speed.x) / dt, -MaxPush, MaxPush), Mathf.Clamp((v.y - speed.y) / dt, -MaxPush, MaxPush));
            (hook, speed) = (at, v);
            for (var i = 0; i < 3; i++)
            {
                var h = dt / 3;
                spin += ((-push.x * Mathf.Cos(Angle) - (Gravity - push.y) * Mathf.Sin(Angle)) / Reach - spin * Damping) * h;
                Angle += spin * h;
            }
            clock += dt;
            var on = Pix.Hash(Mathf.Floor(clock * 3.3f) * 1.7f) < kick;
            if (on && !fighting) spin += (Pix.Hash(clock * 5.3f) < .5f ? -1 : 1) * (5 + 5 * kick);
            fighting = on;
            thrash += ((on ? 4.5f : .9f) - thrash) * (1 - Mathf.Exp(-12 * dt));
            phase += dt * (on ? 26 : 9);
        }
    }
}
