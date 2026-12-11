using BattleBomb.Core.Combat;
using BattleBomb.Core.Players;
using NUnit.Framework;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>
    /// The machine names the move it starts, so the puppet can pose a light, a heavy, a charged release and the
    /// two aerials differently, and a guest, which only has the state, poses the same (Michael, 2026-12-11).
    /// </summary>
    public sealed class SwingKindTests
    {
        private static readonly CombatKit Kit = CombatKit.Default;

        private static PlayerCommand Idle => PlayerCommand.Idle(0);

        private static PlayerCommand Press(CommandButtons button) =>
            PlayerCommand.FromState(0, Vector2.zero, button, CommandButtons.None);

        private static PlayerCommand Hold(CommandButtons button) =>
            PlayerCommand.FromState(0, Vector2.zero, button, button);

        private static CombatStepResult Run(CombatStepResult from, PlayerCommand command, int steps, bool grounded = true)
        {
            CombatStepResult r = from;
            for (int i = 0; i < steps; i++)
            {
                r = CombatMachine.Step(r.State, command, Kit, grounded);
            }

            return r;
        }

        private static CombatStepResult UntilStarted(CombatStepResult r, bool grounded = true)
        {
            for (int i = 0; i < 200 && r.State.Phase != AttackPhase.Startup; i++)
            {
                r = CombatMachine.Step(r.State, Idle, Kit, grounded);
            }

            return r;
        }

        private static CombatStepResult WhenReady(CombatStepResult r)
        {
            for (int i = 0; i < 200 && r.State.Phase != AttackPhase.Ready; i++)
            {
                r = CombatMachine.Step(r.State, Idle, Kit);
            }

            return r;
        }

        private static CombatStepResult NextLight(CombatStepResult r) =>
            CombatMachine.Step(WhenReady(r).State, Press(CommandButtons.Light), Kit);

        [Test]
        public void Nothing_is_in_hand_when_ready()
        {
            Assert.That(CombatState.Ready.Swing, Is.EqualTo(SwingKind.None));
        }

        [Test]
        public void Each_light_in_the_chain_is_a_light_that_knows_its_place()
        {
            Assert.That(Kit.ChainLength, Is.GreaterThanOrEqualTo(3), "The default chain has three lights.");
            CombatStepResult r = new CombatStepResult(CombatState.Ready, false, false, default);
            for (int position = 0; position < Kit.ChainLength; position++)
            {
                r = NextLight(r);
                Assert.That(r.State.Swing, Is.EqualTo(SwingKind.Light), $"Light {position + 1} is not named a light.");
                Assert.That(Kit.ChainPositionOf(r.State), Is.EqualTo(position), $"Light {position + 1} lost its place.");
            }
        }

        [Test]
        public void A_light_keeps_its_name_through_its_hit_its_hitstop_and_its_recovery()
        {
            CombatStepResult r = CombatMachine.Step(CombatState.Ready, Press(CommandButtons.Light), Kit);
            r = Run(r, Idle, Kit.StepAt(0).OnLight.StartupSteps + 1);
            Assert.That(r.State.Phase, Is.EqualTo(AttackPhase.Active));
            Assert.That(r.State.WithHitstop(4).Swing, Is.EqualTo(SwingKind.Light));
            r = CombatMachine.Step(r.State.WithHitstop(4), Idle, Kit);
            Assert.That(r.State.Swing, Is.EqualTo(SwingKind.Light), "Hitstop dropped the name.");
            r = Run(r, Idle, Kit.StepAt(0).OnLight.ActiveSteps + 5);
            Assert.That(r.State.Phase, Is.EqualTo(AttackPhase.Recovery));
            Assert.That(r.State.Swing, Is.EqualTo(SwingKind.Light), "Recovery dropped the name.");
            r = Run(r, Idle, 100);
            Assert.That(r.State.Swing, Is.EqualTo(SwingKind.None), "The name outlived the swing.");
        }

        [Test]
        public void A_tapped_heavy_is_a_heavy()
        {
            CombatStepResult r = CombatMachine.Step(CombatState.Ready, Press(CommandButtons.Heavy), Kit);
            r = UntilStarted(r);
            Assert.That(r.State.Swing, Is.EqualTo(SwingKind.Heavy));
        }

        [Test]
        public void The_chains_heavy_ender_is_a_heavy()
        {
            CombatStepResult r = NextLight(NextLight(new CombatStepResult(CombatState.Ready, false, false, default)));
            r = CombatMachine.Step(WhenReady(r).State, Press(CommandButtons.Heavy), Kit);

            Assert.That(r.AttackStarted, Is.True);
            Assert.That(r.Attack.LaunchSpeed, Is.EqualTo(Kit.StepAt(2).OnHeavy.LaunchSpeed), "Not the ender.");
            Assert.That(r.State.Swing, Is.EqualTo(SwingKind.Heavy));
        }

        [Test]
        public void A_heavy_held_past_the_threshold_is_a_charge_release()
        {
            CombatStepResult r = CombatMachine.Step(CombatState.Ready, Press(CommandButtons.Heavy), Kit);
            r = Run(r, Hold(CommandButtons.Heavy), Kit.ChargeThresholdSteps + 2);
            Assert.That(r.State.Phase, Is.EqualTo(AttackPhase.Charging));
            r = CombatMachine.Step(r.State, Idle, Kit);
            Assert.That(r.State.Swing, Is.EqualTo(SwingKind.ChargeRelease));
        }

        [Test]
        public void A_heavy_let_go_before_the_threshold_is_a_plain_heavy()
        {
            CombatStepResult r = CombatMachine.Step(CombatState.Ready, Press(CommandButtons.Heavy), Kit);
            r = Run(r, Hold(CommandButtons.Heavy), 2);
            r = CombatMachine.Step(r.State, Idle, Kit);
            Assert.That(r.State.Swing, Is.EqualTo(SwingKind.Heavy));
        }

        [Test]
        public void Airborne_light_is_the_pop_and_airborne_heavy_the_slam()
        {
            CombatStepResult pop = CombatMachine.Step(CombatState.Ready, Press(CommandButtons.Light), Kit, isGrounded: false);
            CombatStepResult slam = CombatMachine.Step(CombatState.Ready, Press(CommandButtons.Heavy), Kit, isGrounded: false);
            Assert.That(pop.State.Swing, Is.EqualTo(SwingKind.Pop));
            Assert.That(slam.State.Swing, Is.EqualTo(SwingKind.Slam));
        }
    }
}
