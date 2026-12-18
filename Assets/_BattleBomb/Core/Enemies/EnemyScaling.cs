using BattleBomb.Core.Combat;

namespace BattleBomb.Core.Enemies
{
    /// <summary>Health and attack damage scaled, everything else untouched — the one place
    /// elites (D22) and tiers (D50) both go to get tougher, so they cannot drift apart.</summary>
    public static class EnemyScaling
    {
        public static EnemySpec Scale(in EnemySpec spec, float healthMultiplier, float damageMultiplier)
        {
            AttackTuning attack = spec.Tuning.Attack;
            attack = attack.WithPower(attack.Damage * damageMultiplier, attack.ReachX);
            return spec.With(spec.Tuning.With(attack, spec.Tuning.Element), spec.MaxHealth * healthMultiplier);
        }
    }
}
