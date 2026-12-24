using System;
using BattleBomb.Core.Combat;

namespace BattleBomb.Core.Enemies
{
    /// <summary>Health and attack damage scaled, everything else untouched — the one place
    /// elites (D22) and tiers (D50) both go to get tougher, so they cannot drift apart.</summary>
    public static class EnemyScaling
    {
        private const float HealthPerPartner = 0.5f;

        /// <summary>What a second player adds to every enemy's health. Never to its damage: each player already has an attacker
        /// of their own, so a partner has doubled the pressure (D28).</summary>
        public static float HealthFor(int players) => 1f + HealthPerPartner * Math.Max(0, players - 1);

        public static EnemySpec Scale(in EnemySpec spec, float healthMultiplier, float damageMultiplier)
        {
            AttackTuning[] attacks = Array.ConvertAll(spec.Tuning.Attacks, a => a.WithPower(a.Damage * damageMultiplier, a.ReachX));
            return spec.With(spec.Tuning.With(attacks, spec.Tuning.Element), spec.MaxHealth * healthMultiplier);
        }
    }
}
