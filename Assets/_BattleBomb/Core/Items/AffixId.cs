namespace BattleBomb.Core.Items
{
    /// <summary>
    /// The D35 affix pool: the weapon and body affixes, then the magic and element ones from 100.
    /// </summary>
    public enum AffixId
    {
        CritChance = 0,
        CritDamage = 1,
        LifeSteal = 2,
        MaxHealth = 3,
        MaxMana = 4,
        ManaRegen = 5,
        ReducedWeight = 6,
        KnockbackPower = 7,

        MagicDamage = 100,
        MagicRange = 101,
        ElementalResistance = 102,
        WeaponInfusion = 103,

        /// <summary>Powers, on trial: what a piece does, rather than a number it adds. A heavy blow that lands bursts around the wearer.</summary>
        HeavyBursts = 104,
        ThirdLightShoots = 105,
        KillGivesMana = 106,
    }
}
