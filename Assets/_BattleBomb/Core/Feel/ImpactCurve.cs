using UnityEngine;

namespace BattleBomb.Core.Feel
{
    public enum SparkKind
    {
        Light = 0,
        Heavy = 1,
        Crit = 2,
        Dust = 3,
        Pinprick = 4,
    }

    /// <summary>
    /// How a landed hit looks (tavern pilot N5): which spark it throws, how much debris, whether the
    /// view jolts, and how the spark pops over its short life. Heavier hits freeze longer, so the
    /// hit's hitstop is its weight.
    /// </summary>
    public static class ImpactCurve
    {
        public const int HeavyHitstop = 3;
        public const float PopSeconds = 0.1f;
        public const float HoldUntil = 0.16f;
        public const float LifeSeconds = 0.24f;

        public static SparkKind SparkFor(int hitstop, bool crit, bool partner, bool damageOverTime)
        {
            if (partner)
            {
                return SparkKind.Dust;
            }

            if (damageOverTime)
            {
                return SparkKind.Pinprick;
            }

            if (crit)
            {
                return SparkKind.Crit;
            }

            return hitstop >= HeavyHitstop ? SparkKind.Heavy : SparkKind.Light;
        }

        public static bool Jolts(SparkKind kind) => kind == SparkKind.Heavy || kind == SparkKind.Crit;

        public static int DebrisFor(SparkKind kind)
        {
            switch (kind)
            {
                case SparkKind.Light:
                    return 3;
                case SparkKind.Heavy:
                    return 6;
                case SparkKind.Crit:
                    return 8;
                default:
                    return 0;
            }
        }

        /// <summary>The spark's size over its life: 0.6 to 1.25 and back to 1 inside a tenth of a
        /// second, a held beat, then gone.</summary>
        public static float Scale(float age)
        {
            const float rise = PopSeconds * 0.5f;
            if (age <= 0f)
            {
                return 0.6f;
            }

            if (age < rise)
            {
                return Mathf.Lerp(0.6f, 1.25f, age / rise);
            }

            if (age < PopSeconds)
            {
                return Mathf.Lerp(1.25f, 1f, (age - rise) / rise);
            }

            if (age < HoldUntil)
            {
                return 1f;
            }

            return age < LifeSeconds ? Mathf.Lerp(1f, 0f, (age - HoldUntil) / (LifeSeconds - HoldUntil)) : 0f;
        }
    }
}
