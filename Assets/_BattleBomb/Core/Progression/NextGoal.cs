namespace BattleBomb.Core.Progression
{
    public enum GoalKind { Upgrade, Badge, Prestige }

    /// <summary>The one thing a player is nearest to, for the end of a chapter to point at: whichever has the largest share done.</summary>
    public readonly struct NextGoal
    {
        public readonly GoalKind Kind;

        /// <summary>Coins or levels still to go: 0 when it is there for the taking.</summary>
        public readonly int Left;

        private NextGoal(GoalKind kind, int left)
        {
            Kind = kind;
            Left = left;
        }

        /// <param name="upgradeCost">What the worn weapon's next upgrade costs: 0 when it has none.</param>
        public static NextGoal Of(in XpLedger ledger, in XpCurve curve, int coins, int upgradeCost)
        {
            bool hasBadge = ledger.PrestigeCount > 0 && ledger.Level < PrestigeBadge.ThirdDot;
            int from = ledger.PrestigeCount == 0 || ledger.Level < PrestigeBadge.SecondDot ? 1 : hasBadge ? PrestigeBadge.SecondDot : PrestigeBadge.ThirdDot;
            int to = !hasBadge ? curve.MaxLevel : ledger.Level < PrestigeBadge.SecondDot ? PrestigeBadge.SecondDot : PrestigeBadge.ThirdDot;
            int levels = System.Math.Max(0, to - ledger.Level);
            bool upgrades = upgradeCost > 0 && levels > 0 && (coins >= upgradeCost || (float)coins / upgradeCost > (float)(ledger.Level - from) / (to - from));
            return upgrades ? new NextGoal(GoalKind.Upgrade, System.Math.Max(0, upgradeCost - coins))
                : new NextGoal(hasBadge ? GoalKind.Badge : GoalKind.Prestige, levels);
        }
    }
}
