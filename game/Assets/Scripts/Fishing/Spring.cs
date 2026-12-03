namespace Shop
{
    /// <summary>A value on a spring, as the mock's spring(): every move goes a little past where it was going and comes back.</summary>
    public struct Spring
    {
        public float Value, Velocity;

        /// <summary>Semi-implicit: the velocity first, then the value moved by the new velocity.</summary>
        public void Step(float target, float stiff, float damp, float dt)
        {
            Velocity += ((target - Value) * stiff - Velocity * damp) * dt;
            Value += Velocity * dt;
        }
    }
}
