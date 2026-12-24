using UnityEngine;

namespace BattleBomb.Core.Chapters
{
    /// <summary>
    /// One difficulty row (D50). The player sees the name and nothing else; the numbers are
    /// a dev overlay. Three rows at launch; a fourth is a row.
    /// </summary>
    public readonly struct TierSpec
    {
        public readonly string Name;
        public readonly float HealthMultiplier;
        public readonly float DamageMultiplier;
        public readonly int LevelBump;
        public readonly float LootMultiplier;
        public readonly float XpMultiplier;

        public TierSpec(string name, float healthMultiplier, float damageMultiplier, int levelBump, float lootMultiplier,
            float xpMultiplier)
        {
            Name = name ?? string.Empty;
            HealthMultiplier = Mathf.Max(0.01f, healthMultiplier);
            DamageMultiplier = Mathf.Max(0.01f, damageMultiplier);
            LevelBump = Mathf.Max(0, levelBump);
            LootMultiplier = Mathf.Max(0.01f, lootMultiplier);
            XpMultiplier = Mathf.Max(0.01f, xpMultiplier);
        }

        public static readonly TierSpec[] Defaults =
        {
            new TierSpec("Normal", 1f, 1f, 0, 1f, 1f),
            new TierSpec("Hard", 5f, 3.5f, 10, 1.25f, 1.5f),
            new TierSpec("Nightmare", 8f, 5.5f, 25, 1.6f, 2.25f),
        };
    }
}
