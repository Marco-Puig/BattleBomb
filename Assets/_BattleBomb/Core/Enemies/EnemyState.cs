using UnityEngine;

namespace BattleBomb.Core.Enemies
{
    public enum EnemyPhase
    {
        /// <summary>Closing, hovering, or strafing toward attack position.</summary>
        Approach = 0,

        /// <summary>The readable windup (the attack's StartupSteps). The player's cue to answer.</summary>
        Telegraph,

        Active,
        Recovery,

        /// <summary>The authored beat between attacks — peels off and circles, but cannot swing.</summary>
        Cooldown,

        /// <summary>Flinching from a player hit, which a brute never does, or from losing the player inside it.</summary>
        Staggered,

        /// <summary>Swelling into its next size: it stands still and cannot attack, and a hit does not stop it.</summary>
        Growing,

        /// <summary>Walking to its other half and swelling, to join it. It cannot attack, and a hit parts them.</summary>
        Merging,

        /// <summary>With a player inside, whom it sees as its target: it stands still until it has none, and is then staggered.</summary>
        Full,
    }

    /// <summary>
    /// One enemy's brain state between steps. A value, like <c>CombatState</c>: the brain returns a
    /// new one every step, so enemies are replayable and testable (D10). The seed desynchronises a
    /// crowd — two enemies with identical perception still strafe and hop on different beats — and
    /// the age is the deterministic clock those beats run on.
    /// </summary>
    public readonly struct EnemyState
    {
        public readonly EnemyPhase Phase;

        /// <summary>Completed steps in the current phase.</summary>
        public readonly int StepsInPhase;

        /// <summary>While above zero the whole enemy is frozen, exactly like the player's hitstop.</summary>
        public readonly int HitstopSteps;

        /// <summary>Per-spawn variation seed (D28): assigned once, never rolled again.</summary>
        public readonly int Seed;

        /// <summary>Unfrozen steps lived — the clock strafe flips and hop pulses run on.</summary>
        public readonly int AgeSteps;

        /// <summary>Which of its attacks it is at, or makes next.</summary>
        public readonly int Attack;

        public EnemyState(EnemyPhase phase, int stepsInPhase, int hitstopSteps, int seed = 0, int ageSteps = 0, int attack = 0)
        {
            Attack = attack;
            Phase = phase;
            StepsInPhase = stepsInPhase;
            HitstopSteps = hitstopSteps;
            Seed = seed;
            AgeSteps = ageSteps;
        }

        public static EnemyState Fresh => new EnemyState(EnemyPhase.Approach, 0, 0);

        public static EnemyState Seeded(int seed) => new EnemyState(EnemyPhase.Approach, 0, 0, seed, 0);

        public EnemyState WithHitstop(int steps) =>
            new EnemyState(Phase, StepsInPhase, Mathf.Max(HitstopSteps, steps), Seed, AgeSteps, Attack);
    }
}
