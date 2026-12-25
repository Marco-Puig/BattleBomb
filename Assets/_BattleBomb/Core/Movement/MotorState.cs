using BattleBomb.Core.Spatial;
using UnityEngine;

namespace BattleBomb.Core.Movement
{
    /// <summary>
    /// One character's complete motion state. A plain value so a step is a pure function of it and
    /// determinism is testable by equality (D10).
    /// </summary>
    public readonly struct MotorState
    {
        public readonly Vector3 Position;
        public readonly Vector3 Velocity;
        public readonly Facing Facing;
        public readonly bool IsGrounded;
        public readonly int StepsSinceGrounded;
        public readonly int JumpBufferedFor;

        public MotorState(
            Vector3 position,
            Vector3 velocity,
            Facing facing,
            bool isGrounded,
            int stepsSinceGrounded,
            int jumpBufferedFor)
        {
            Position = position;
            Velocity = velocity;
            Facing = facing;
            IsGrounded = isGrounded;
            StepsSinceGrounded = stepsSinceGrounded;
            JumpBufferedFor = jumpBufferedFor;
        }

        public static MotorState AtRest(Vector3 position, Facing facing = Facing.Right) =>
            new MotorState(position, Vector3.zero, facing, true, 0, 0);

        /// <summary>Moved across the ground and kept inside the arena, its speed untouched. A push too small to see
        /// moves nothing.</summary>
        public MotorState Nudged(Vector3 push, in ArenaBounds bounds) => push.sqrMagnitude < 1e-12f
            ? this
            : new MotorState(
                bounds.ClampHorizontal(Position + push), Velocity, Facing, IsGrounded, StepsSinceGrounded, JumpBufferedFor);

        public MotorState WithJump(int bufferedFor) =>
            new MotorState(Position, Velocity, Facing, IsGrounded, StepsSinceGrounded, bufferedFor);

        /// <summary>Struck: the impulse replaces the velocity, and an upward one takes the body off the ground with no
        /// coyote jump left.</summary>
        public MotorState Knocked(Vector3 impulse, in MovementTuning tuning, int jumpBufferedFor)
        {
            bool launched = impulse.y > 0.01f;
            return new MotorState(
                Position, impulse, Facing, IsGrounded && !launched,
                launched ? tuning.CoyoteSteps + 1 : StepsSinceGrounded, jumpBufferedFor);
        }

        /// <summary>Thrown from where it is, to come down on a spot this much later (<see cref="MovementTuning.Thrown"/>).</summary>
        public MotorState Thrown(Vector3 onto, in MovementTuning thrown, float seconds) => Knocked(
            (onto - Position) / seconds + Vector3.up * (thrown.Gravity * seconds * 0.5f), thrown, 0);
    }
}
