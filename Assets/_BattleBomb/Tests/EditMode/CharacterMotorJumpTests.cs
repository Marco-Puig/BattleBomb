using BattleBomb.Core.Movement;
using BattleBomb.Core.Players;
using BattleBomb.Core.Spatial;
using NUnit.Framework;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    public sealed class CharacterMotorJumpTests
    {
        private const float Dt = 1f / 60f;

        private static readonly MovementTuning Tuning = MovementTuning.Default;
        private static readonly ArenaBounds Arena = new ArenaBounds(-1000f, 1000f);

        private static PlayerCommand Idle => PlayerCommand.Idle(0);

        private static PlayerCommand JumpPress =>
            PlayerCommand.FromState(0, Vector2.zero, CommandButtons.Jump, CommandButtons.None);

        private static PlayerCommand JumpHeld =>
            PlayerCommand.FromState(0, Vector2.zero, CommandButtons.Jump, CommandButtons.Jump);

        private static PlayerCommand JumpRelease =>
            PlayerCommand.FromState(0, Vector2.zero, CommandButtons.None, CommandButtons.Jump);

        private static MotorState Airborne(float height, float verticalSpeed, int stepsSinceGrounded) =>
            new MotorState(new Vector3(0f, height, 0f), new Vector3(0f, verticalSpeed, 0f),
                Facing.Right, false, stepsSinceGrounded, 0);

        [Test]
        public void A_grounded_jump_press_leaves_the_ground()
        {
            MotorState state = MotorState.AtRest(Vector3.zero);

            state = CharacterMotor.Step(state, JumpPress, Tuning, Arena, Dt);

            Assert.That(state.Velocity.y, Is.EqualTo(Tuning.JumpSpeed));
            Assert.That(state.IsGrounded, Is.False);
            Assert.That(state.Position.y, Is.GreaterThan(0f));
        }

        [Test]
        public void A_press_mid_air_does_not_double_jump()
        {
            MotorState state = Airborne(3f, 2f, Tuning.CoyoteSteps + 5);

            state = CharacterMotor.Step(state, JumpPress, Tuning, Arena, Dt);

            Assert.That(state.Velocity.y, Is.EqualTo(2f - Tuning.Gravity * Dt).Within(1e-4f),
                "Only gravity may act — the press must not launch a second jump.");
        }

        [Test]
        public void A_press_inside_the_coyote_window_still_jumps()
        {
            MotorState state = Airborne(2f, 0f, Tuning.CoyoteSteps - 1);

            state = CharacterMotor.Step(state, JumpPress, Tuning, Arena, Dt);

            Assert.That(state.Velocity.y, Is.EqualTo(Tuning.JumpSpeed));
        }

        [Test]
        public void A_press_one_step_past_the_coyote_window_does_not_jump()
        {
            MotorState state = Airborne(2f, 0f, Tuning.CoyoteSteps);

            state = CharacterMotor.Step(state, JumpPress, Tuning, Arena, Dt);

            Assert.That(state.Velocity.y, Is.EqualTo(-Tuning.Gravity * Dt).Within(1e-4f));
        }

        [Test]
        public void A_press_buffered_just_before_landing_fires_on_landing()
        {
            MotorState state = Airborne(0.2f, -10f, 60);

            state = CharacterMotor.Step(state, JumpPress, Tuning, Arena, Dt);
            Assert.That(state.IsGrounded, Is.False, "Still falling on the press step.");

            state = CharacterMotor.Step(state, JumpHeld, Tuning, Arena, Dt);
            Assert.That(state.IsGrounded, Is.True, "This step touches the ground.");

            state = CharacterMotor.Step(state, JumpHeld, Tuning, Arena, Dt);
            Assert.That(state.Velocity.y, Is.EqualTo(Tuning.JumpSpeed),
                "The remembered press fires as soon as the ground allows it.");
            Assert.That(state.IsGrounded, Is.False);
        }

        [Test]
        public void Gravity_accumulates_and_clamps_at_terminal_velocity()
        {
            MotorState state = Airborne(500f, 0f, 100);
            float previous = 0f;

            for (int i = 0; i < 120; i++)
            {
                state = CharacterMotor.Step(state, Idle, Tuning, Arena, Dt);
                Assert.That(state.Velocity.y, Is.LessThanOrEqualTo(previous));
                Assert.That(state.Velocity.y, Is.GreaterThanOrEqualTo(-Tuning.MaxFallSpeed));
                previous = state.Velocity.y;
            }

            Assert.That(state.Velocity.y, Is.EqualTo(-Tuning.MaxFallSpeed));
        }

        [Test]
        public void Landing_snaps_exactly_to_the_ground_with_zero_vertical_velocity()
        {
            MotorState state = Airborne(0.05f, -5f, 30);

            state = CharacterMotor.Step(state, Idle, Tuning, Arena, Dt);

            Assert.That(state.Position.y, Is.EqualTo(Arena.GroundY));
            Assert.That(state.Velocity.y, Is.EqualTo(0f));
            Assert.That(state.IsGrounded, Is.True);
            Assert.That(state.StepsSinceGrounded, Is.EqualTo(0));
        }

        [Test]
        public void Tapped_and_held_jumps_trace_the_identical_arc()
        {
            MotorState held = MotorState.AtRest(Vector3.zero);
            MotorState tapped = MotorState.AtRest(Vector3.zero);

            held = CharacterMotor.Step(held, JumpPress, Tuning, Arena, Dt);
            tapped = CharacterMotor.Step(tapped, JumpPress, Tuning, Arena, Dt);

            held = CharacterMotor.Step(held, JumpHeld, Tuning, Arena, Dt);
            tapped = CharacterMotor.Step(tapped, JumpRelease, Tuning, Arena, Dt);

            for (int i = 0; i < 60; i++)
            {
                held = CharacterMotor.Step(held, JumpHeld, Tuning, Arena, Dt);
                tapped = CharacterMotor.Step(tapped, Idle, Tuning, Arena, Dt);

                Assert.That(tapped.Position.y, Is.EqualTo(held.Position.y),
                    "The standard jump is fixed-height (D18) — releasing early must not change the arc.");
            }
        }

        [Test]
        public void Horizontal_control_still_works_mid_air()
        {
            MotorState state = Airborne(5f, 0f, 10);

            state = CharacterMotor.Step(
                state,
                PlayerCommand.FromState(0, Vector2.right, CommandButtons.None, CommandButtons.None),
                Tuning, Arena, Dt);

            Assert.That(state.Velocity.x, Is.EqualTo(Tuning.Acceleration * Dt).Within(1e-4f));
        }

        [Test]
        public void In_water_a_held_jump_rises_to_the_top_and_letting_go_sinks_slowly_to_the_floor()
        {
            var water = new SwimSpec { Height = 3f, SpeedScale = 0.5f, RiseSpeed = 3.5f, SinkSpeed = 1.2f, Ease = 12f };
            MovementTuning swimming = Tuning.Swimming(water);
            Assert.That(swimming.MaxSpeed, Is.EqualTo(Tuning.MaxSpeed * water.SpeedScale));
            MotorState state = CharacterMotor.Step(MotorState.AtRest(Vector3.zero), JumpPress, swimming, Arena, Dt);
            for (int i = 0; i < 90; i++)
            {
                state = CharacterMotor.Step(state, JumpHeld, swimming, Arena, Dt);
                Assert.That(state.Velocity.y, Is.InRange(0f, water.RiseSpeed), "Nothing but a steady rise.");
            }

            Assert.That((state.Position.y, state.IsGrounded), Is.EqualTo((water.Height, false)), "Held to the top, and held there.");
            int steps = 0;
            for (; !state.IsGrounded && steps < 600; steps++)
            {
                state = CharacterMotor.Step(state, Idle, swimming, Arena, Dt);
                Assert.That(state.Velocity.y, Is.GreaterThanOrEqualTo(-water.SinkSpeed));
            }

            Assert.That(steps * Dt, Is.InRange(water.Height / water.SinkSpeed, 3f), "It took its time to the floor.");
        }

        [Test]
        public void A_thrown_body_comes_down_on_its_spot_on_time_whatever_its_player_does([Values(0f, 2f)] float from)
        {
            const int steps = 84;
            var onto = new Vector3(34f, 0f, -1.5f);
            MovementTuning thrown = Tuning.Thrown(steps * Dt);
            MotorState state = MotorState.AtRest(new Vector3(0f, from, 1f)).Thrown(onto, thrown, steps * Dt);
            var pull = PlayerCommand.FromState(0, Vector2.left * (from * 0.5f), CommandButtons.Jump, CommandButtons.None);
            (int landed, float highest) = (0, 0f);
            for (; !state.IsGrounded && landed < 600; landed++)
            {
                state = CharacterMotor.Step(state, pull, thrown, Arena, Dt);
                highest = Mathf.Max(highest, state.Position.y);
            }

            Assert.That(landed, Is.InRange(steps - 1, steps + 1));
            Assert.That(Vector3.Distance(state.Position, onto), Is.LessThan(0.5f));
            Assert.That(highest, Is.InRange(1f, 3f));
        }

        [Test]
        public void Water_catches_a_fall_and_pulls_nobody_down_from_above_its_top()
        {
            MovementTuning swimming = Tuning.Swimming(new SwimSpec { Height = 3f, SpeedScale = 1f, RiseSpeed = 3.5f, SinkSpeed = 1.2f, Ease = 12f });

            Assert.That(CharacterMotor.Step(Airborne(2f, -20f, 30), Idle, swimming, Arena, Dt).Velocity.y, Is.EqualTo(-1.2f));
            Assert.That(CharacterMotor.Step(Airborne(4f, 9f, 30), JumpHeld, swimming, Arena, Dt).Position.y, Is.EqualTo(4f));
        }
    }
}
