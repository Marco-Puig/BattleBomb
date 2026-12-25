using System;

namespace BattleBomb.Core.Progression
{
    /// <summary>What a hero's prestige shows (D24): an emblem for each of ten, a background for every ten, and a dot more at levels
    /// 34 and 67. None before the first.</summary>
    public readonly struct PrestigeBadge : IEquatable<PrestigeBadge>
    {
        public const int Emblems = 10;
        public const int SecondDot = 34;
        public const int ThirdDot = 67;

        public readonly int Count;
        public readonly int Level;

        public PrestigeBadge(int count, int level)
        {
            Count = Math.Max(0, count);
            Level = Math.Max(1, level);
        }

        public bool IsNone => Count == 0;

        /// <summary>1 to 10.</summary>
        public int Emblem => IsNone ? 0 : (Count - 1) % Emblems + 1;

        public int Background => IsNone ? 0 : (Count - 1) / Emblems;

        public int Dots => IsNone ? 0 : Level >= ThirdDot ? 3 : Level >= SecondDot ? 2 : 1;

        public bool Equals(PrestigeBadge other) => (Count, Level) == (other.Count, other.Level);
    }
}
