using UnityEngine;

namespace BattleBomb.Core.Movement
{
    /// <summary>
    /// Movement feel constants. Authored per character (§5) and consumed by
    /// <see cref="CharacterMotor"/>; the defaults are paper starting values.
    /// </summary>
    public readonly struct MovementTuning
    {
        public readonly float MaxSpeed;
        public readonly float Acceleration;
        public readonly float Deceleration;
        public readonly float DepthSpeedScale;
        public readonly float Gravity;
        public readonly float JumpSpeed;
        public readonly float MaxFallSpeed;
        public readonly int CoyoteSteps;
        public readonly int JumpBufferSteps;

        /// <summary>How far above a straight line to its spot a thrown body rises.</summary>
        private const float ThrownHeight = 1.5f;

        /// <summary>Above 0 the body swims: a held Jump rises at <see cref="JumpSpeed"/>, no further than this above the ground.</summary>
        public readonly float SwimHeight;

        public MovementTuning(
            float maxSpeed,
            float acceleration,
            float deceleration,
            float depthSpeedScale,
            float gravity,
            float jumpSpeed,
            float maxFallSpeed,
            int coyoteSteps,
            int jumpBufferSteps,
            float swimHeight = 0f)
        {
            MaxSpeed = maxSpeed;
            Acceleration = acceleration;
            Deceleration = deceleration;
            DepthSpeedScale = depthSpeedScale;
            Gravity = gravity;
            JumpSpeed = jumpSpeed;
            MaxFallSpeed = maxFallSpeed;
            CoyoteSteps = coyoteSteps;
            JumpBufferSteps = jumpBufferSteps;
            SwimHeight = swimHeight;
        }

        public static MovementTuning Default => new MovementTuning(
            maxSpeed: 6f,
            acceleration: 60f,
            deceleration: 80f,
            depthSpeedScale: 0.85f,
            gravity: 45f,
            jumpSpeed: 12f,
            maxFallSpeed: 30f,
            coyoteSteps: 6,
            jumpBufferSteps: 6);

        /// <summary>The same body, at this share of its speed, which never goes quite to nothing, and of its weight.</summary>
        public MovementTuning Scaled(float speed = 1f, float gravity = 1f) => new MovementTuning(
            MaxSpeed * Mathf.Max(0.05f, speed), Acceleration, Deceleration, DepthSpeedScale, Gravity * gravity, JumpSpeed, MaxFallSpeed,
            CoyoteSteps, JumpBufferSteps, SwimHeight);

        /// <summary>The same body in water.</summary>
        public MovementTuning Swimming(in SwimSpec water) => new MovementTuning(
            MaxSpeed * water.SpeedScale, water.Ease, water.Ease, DepthSpeedScale, water.Ease, water.RiseSpeed, water.SinkSpeed,
            CoyoteSteps, JumpBufferSteps, water.Height);

        /// <summary>The same body thrown through the air for this long: nothing steers it or slows it, and the higher its weight, the
        /// shorter the throw, so that it always rises by <see cref="ThrownHeight"/>.</summary>
        public MovementTuning Thrown(float seconds) => new MovementTuning(
            MaxSpeed, 0f, 0f, DepthSpeedScale, 8f * ThrownHeight / (seconds * seconds), JumpSpeed, MaxFallSpeed, CoyoteSteps, JumpBufferSteps);
    }
}
