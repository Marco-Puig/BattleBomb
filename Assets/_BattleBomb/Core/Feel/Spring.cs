using System;

namespace BattleBomb.Core.Feel
{
    /// <summary>
    /// A damped spring for presentation feel: a value pulled toward a target, overshooting by how
    /// little it is damped. Stepped in short fixed substeps, so it moves the same at any frame rate
    /// and a long frame cannot fling it.
    /// </summary>
    public readonly struct Spring
    {
        public const float MaxSubstep = 1f / 120f;

        public readonly float Value;
        public readonly float Velocity;

        public Spring(float value, float velocity)
        {
            Value = value;
            Velocity = velocity;
        }

        public static Spring At(float value) => new Spring(value, 0f);

        public Spring Kicked(float velocity) => new Spring(Value, Velocity + velocity);

        public Spring Step(float target, float stiffness, float damping, float dt)
        {
            if (dt <= 0f)
            {
                return this;
            }

            int substeps = Math.Max(1, (int)Math.Ceiling(dt / MaxSubstep));
            float h = dt / substeps;
            float value = Value;
            float velocity = Velocity;
            for (int i = 0; i < substeps; i++)
            {
                velocity += ((target - value) * stiffness - velocity * damping) * h;
                value += velocity * h;
            }

            return new Spring(value, velocity);
        }
    }
}
