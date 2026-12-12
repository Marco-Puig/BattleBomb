using BattleBomb.Core.Combat;
using BattleBomb.Core.Players;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>The default kit, the commands a test gives, and stepping the combat machine with them.</summary>
    internal static class CombatSteps
    {
        internal static readonly CombatKit Kit = CombatKit.Default;

        internal static PlayerCommand Idle => PlayerCommand.Idle(0);

        internal static PlayerCommand Press(CommandButtons button) =>
            PlayerCommand.FromState(0, Vector2.zero, button, CommandButtons.None);

        internal static PlayerCommand Hold(CommandButtons button) =>
            PlayerCommand.FromState(0, Vector2.zero, button, button);

        internal static CombatStepResult Run(CombatStepResult from, PlayerCommand command, int steps, bool grounded = true)
        {
            CombatStepResult r = from;
            for (int i = 0; i < steps; i++)
            {
                r = CombatMachine.Step(r.State, command, Kit, grounded);
            }

            return r;
        }
    }
}
