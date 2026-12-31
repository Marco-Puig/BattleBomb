using BattleBomb.Core.Progression;
using BattleBomb.Core.Stats;
using NUnit.Framework;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>
    /// D24's endless ladder: the curve's price, level-ups with overflow, the wall at
    /// 99, and the prestige reset that banks a permanent point while re-locking everything else.
    /// </summary>
    public sealed class ProgressionTests
    {
        private static readonly XpCurve Curve = XpCurve.Default;

        [Test]
        public void Fresh_starts_at_level_one_with_nothing()
        {
            XpLedger ledger = XpLedger.Fresh;

            Assert.That(ledger.Level, Is.EqualTo(1));
            Assert.That(ledger.XpIntoLevel, Is.Zero);
            Assert.That(ledger.UnspentPoints, Is.Zero);
            Assert.That(ledger.Allocations.Total, Is.Zero);
            Assert.That(ledger.PrestigeCount, Is.Zero);
        }

        [Test]
        public void The_curve_grows_polynomially_and_prices_cycles_up()
        {
            Assert.That((XpLedger.Fresh.Earn(1000f, Curve).Level, XpLedger.Fresh.Earn(2000f, Curve).Level, XpLedger.Fresh.Earn(17000f, Curve).Level), Is.EqualTo((1, 2, 9)),
                "A small slime pays 1000 and the opening 17000: a level for every two at first.");
            Assert.That(Curve.XpToNext(80, 0), Is.EqualTo(Curve.XpToNext(40, 0) * 4.757f).Within(1f), "2^2.25 is 4.76");
            Assert.That(new[] { Curve.XpToNext(40, 1), Curve.XpToNext(40, 2) }, Is.EqualTo(new[] { Curve.XpToNext(40, 0) * 1.5f, Curve.XpToNext(40, 0) * 2.25f }).Within(0.1f),
                "half as much again each cycle");
            Assert.That(Curve.XpToNext(1, 10), Is.EqualTo(Curve.XpToNext(1, 0)), "but a late climb still starts moving at once.");

            // D24's pace: two Normal runs of the story, a Hard one that pays half as much again, then Nightmares.
            float story = 75000f * Curve.BaseXp;
            int After(float runs) => XpLedger.Fresh.Earn(story * runs, Curve).Level;
            Assert.That(new[] { After(1f), After(2f), After(3.5f) }, Is.EqualTo(new[] { 40, 53, 65 }).Within(1));
            Assert.That(After(3.5f + 4 * 2.25f), Is.LessThan(99));
            Assert.That(After(3.5f + 5 * 2.25f), Is.EqualTo(99));
        }

        [TestCase(12, 0, 30, 100, GoalKind.Upgrade, 70)]
        [TestCase(12, 0, 100, 100, GoalKind.Upgrade, 0)]
        [TestCase(12, 0, 3, 100, GoalKind.Prestige, 87)]
        [TestCase(12, 0, 500, 0, GoalKind.Prestige, 87)]
        [TestCase(99, 0, 500, 100, GoalKind.Prestige, 0)]
        [TestCase(33, 1, 50, 100, GoalKind.Badge, 1)]
        [TestCase(34, 1, 50, 100, GoalKind.Upgrade, 50)]
        [TestCase(60, 1, 50, 100, GoalKind.Badge, 7)]
        [TestCase(90, 1, 50, 100, GoalKind.Prestige, 9)]
        public void The_next_goal_is_the_one_with_the_most_of_it_done(int level, int prestige, int coins, int upgradeCost, GoalKind kind, int left)
        {
            NextGoal goal = NextGoal.Of(new XpLedger(level, 0f, 0, BaseStats.Zero, prestige), Curve, coins, upgradeCost);
            Assert.That((goal.Kind, goal.Left), Is.EqualTo((kind, left)));
        }

        [Test]
        public void Earning_exactly_one_level_banks_one_point()
        {
            XpLedger ledger = XpLedger.Fresh.Earn(Curve.XpToNext(1, 0), Curve);

            Assert.That(ledger.Level, Is.EqualTo(2));
            Assert.That(ledger.XpIntoLevel, Is.Zero);
            Assert.That(ledger.UnspentPoints, Is.EqualTo(1));
        }

        [Test]
        public void Overflow_carries_across_multiple_levels()
        {
            float xp = Curve.XpToNext(1, 0) + Curve.XpToNext(2, 0) + 5f;
            XpLedger ledger = XpLedger.Fresh.Earn(xp, Curve);

            Assert.That(ledger.Level, Is.EqualTo(3));
            Assert.That(ledger.XpIntoLevel, Is.EqualTo(5f).Within(1e-3f));
            Assert.That(ledger.UnspentPoints, Is.EqualTo(2));
        }

        [Test]
        public void Ninety_nine_is_a_wall_until_prestige()
        {
            var nearTop = new XpLedger(98, 0f, 0, BaseStats.Zero, 0);
            XpLedger capped = nearTop.Earn(1e9f, Curve);

            Assert.That(capped.Level, Is.EqualTo(99));
            Assert.That(capped.XpIntoLevel, Is.Zero, "XP at the wall is discarded");
            Assert.That(capped.Earn(500f, Curve).XpIntoLevel, Is.Zero);
            Assert.That(capped.CanPrestige(Curve), Is.True);
        }

        [Test]
        public void Prestige_resets_everything_and_banks_the_permanent_pool()
        {
            var atTop = new XpLedger(99, 0f, 3, new BaseStats(50, 30, 10, 5), 0);
            XpLedger first = atTop.Prestige(Curve);

            Assert.That(first.Level, Is.EqualTo(1));
            Assert.That(first.Allocations.Total, Is.Zero, "the allocations reset with the level");
            Assert.That(first.UnspentPoints, Is.EqualTo(1), "one permanent point, re-allocatable");
            Assert.That(first.PrestigeCount, Is.EqualTo(1));

            var secondTop = new XpLedger(99, 0f, 0, new BaseStats(90, 0, 0, 9), 1);
            XpLedger second = secondTop.Prestige(Curve);

            Assert.That(second.UnspentPoints, Is.EqualTo(2), "the pool is the whole badge count");
            Assert.That(second.PrestigeCount, Is.EqualTo(2));
        }

        [TestCase(0, 99, 0, 0, 0)]
        [TestCase(1, 1, 1, 0, 1)]
        [TestCase(10, 33, 10, 0, 1)]
        [TestCase(11, 34, 1, 1, 2)]
        [TestCase(25, 67, 5, 2, 3)]
        public void A_badge_has_an_emblem_for_each_of_ten_and_a_background_for_every_ten(int count, int level, int emblem, int background, int dots)
        {
            var badge = new PrestigeBadge(count, level);
            Assert.That((badge.Emblem, badge.Background, badge.Dots), Is.EqualTo((emblem, background, dots)));
        }

        [Test]
        public void Prestige_below_the_wall_is_a_no_op()
        {
            var midway = new XpLedger(50, 12f, 4, new BaseStats(20, 10, 10, 9), 0);
            XpLedger after = midway.Prestige(Curve);

            Assert.That(after.Level, Is.EqualTo(50));
            Assert.That(after.UnspentPoints, Is.EqualTo(4));
            Assert.That(after.PrestigeCount, Is.Zero);
        }

        [Test]
        public void Spending_moves_points_into_allocations_and_never_overdraws()
        {
            var ledger = new XpLedger(5, 0f, 2, BaseStats.Zero, 0);

            ledger = ledger.Spend(StatId.Strength).Spend(StatId.Speed);
            Assert.That(ledger.Allocations.Strength, Is.EqualTo(1));
            Assert.That(ledger.Allocations.Speed, Is.EqualTo(1));
            Assert.That(ledger.UnspentPoints, Is.Zero);

            XpLedger overdrawn = ledger.Spend(StatId.Hp);
            Assert.That(overdrawn.Allocations.Hp, Is.Zero, "an empty bank spends nothing");
        }

        [Test]
        public void Negative_or_zero_xp_never_moves_the_ledger()
        {
            XpLedger ledger = XpLedger.Fresh.Earn(-50f, Curve).Earn(0f, Curve);

            Assert.That(ledger.Level, Is.EqualTo(1));
            Assert.That(ledger.XpIntoLevel, Is.Zero);
        }
    }
}
