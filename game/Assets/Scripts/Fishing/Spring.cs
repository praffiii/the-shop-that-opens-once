namespace Shop
{
    /// <summary>A value on a spring, as the mock's spring(): every move goes a little past where it was going and comes back.</summary>
    public struct Spring
    {
        public float Value, Velocity;

        /// <summary>The longest step taken at once: a slow frame (seconds long under the tests' sped-up clock) would throw
        /// a stiff spring past its target further each step until it is no number at all.</summary>
        public const float MaxStep = .05f;

        /// <summary>Semi-implicit: the velocity first, then the value moved by the new velocity.</summary>
        public void Step(float target, float stiff, float damp, float dt)
        {
            dt = UnityEngine.Mathf.Min(dt, MaxStep);
            Velocity += ((target - Value) * stiff - Velocity * damp) * dt;
            Value += Velocity * dt;
        }
    }
}
