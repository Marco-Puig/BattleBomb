namespace BattleBomb.Core.Stats
{
    /// <summary>
    /// The authored per-point values and caps behind the D32 stat language. Paper defaults live
    /// in <see cref="Default"/>; the authoring asset overrides them, code never does.
    /// </summary>
    public readonly struct StatTuning
    {
        public readonly float BaseMaxHealth;
        public readonly float HealthPerPoint;
        public readonly float BaseMaxMana;
        public readonly float ManaPerPoint;
        public readonly float BaseManaRegen;
        public readonly float UnarmedDamage;
        public readonly float DamagePerStrengthPoint;
        public readonly float MoveSpeedPerPoint;
        public readonly float MoveSpeedCapBonus;
        public readonly float SlowResistPerOverCapPoint;
        public readonly float SlowResistCap;
        public readonly float DefenceCap;
        public readonly float SlowPerWeight;
        public readonly float BaseCritDamageMultiplier;

        /// <summary>The most reach Magic Range can ever add to a cast (D63), in units.</summary>
        public readonly float MagicRangeCeiling;

        /// <summary>How slowly Magic Range nears that ceiling: this much of it buys about 63% of the way.</summary>
        public readonly float MagicRangeScale;

        /// <summary>The most any build resists one element (D40) — never immunity, so a hostile
        /// region always costs you something and gear is an answer rather than an off-switch.</summary>
        public readonly float ElementalResistCap;

        public StatTuning(
            float baseMaxHealth,
            float healthPerPoint,
            float baseMaxMana,
            float manaPerPoint,
            float baseManaRegen,
            float unarmedDamage,
            float damagePerStrengthPoint,
            float moveSpeedPerPoint,
            float moveSpeedCapBonus,
            float slowResistPerOverCapPoint,
            float slowResistCap,
            float defenceCap,
            float slowPerWeight,
            float baseCritDamageMultiplier,
            float magicRangeCeiling,
            float magicRangeScale,
            float elementalResistCap = 0.75f)
        {
            ElementalResistCap = elementalResistCap;
            BaseMaxHealth = baseMaxHealth;
            HealthPerPoint = healthPerPoint;
            BaseMaxMana = baseMaxMana;
            ManaPerPoint = manaPerPoint;
            BaseManaRegen = baseManaRegen;
            UnarmedDamage = unarmedDamage;
            DamagePerStrengthPoint = damagePerStrengthPoint;
            MoveSpeedPerPoint = moveSpeedPerPoint;
            MoveSpeedCapBonus = moveSpeedCapBonus;
            SlowResistPerOverCapPoint = slowResistPerOverCapPoint;
            SlowResistCap = slowResistCap;
            DefenceCap = defenceCap;
            SlowPerWeight = slowPerWeight;
            BaseCritDamageMultiplier = baseCritDamageMultiplier;
            MagicRangeCeiling = magicRangeCeiling;
            MagicRangeScale = magicRangeScale;
        }

        public static StatTuning Default => new StatTuning(
            baseMaxHealth: 100f,
            healthPerPoint: 5f,
            baseMaxMana: 100f,
            manaPerPoint: 5f,
            baseManaRegen: 1f,
            unarmedDamage: 10f,
            damagePerStrengthPoint: 0.01f,
            moveSpeedPerPoint: 0.005f,
            moveSpeedCapBonus: 0.10f,
            slowResistPerOverCapPoint: 0.02f,
            slowResistCap: 0.75f,
            defenceCap: 0.70f,
            slowPerWeight: 0.012f,
            baseCritDamageMultiplier: 1.5f,
            magicRangeCeiling: 3f,
            magicRangeScale: 2.1f,
            elementalResistCap: 0.75f);
    }
}
