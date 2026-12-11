using BattleBomb.Core.Feel;
using NUnit.Framework;

namespace BattleBomb.Tests.EditMode
{
    public sealed class ImpactCurveTests
    {
        [TestCase(0, SparkKind.Light)]
        [TestCase(2, SparkKind.Light)]
        [TestCase(3, SparkKind.Heavy)]
        [TestCase(8, SparkKind.Heavy)]
        public void The_spark_grows_with_the_hitstop(int hitstop, SparkKind expected)
        {
            Assert.That(ImpactCurve.SparkFor(hitstop, false, false, false), Is.EqualTo(expected));
        }

        [Test]
        public void A_crit_throws_its_own_spark()
        {
            Assert.That(ImpactCurve.SparkFor(1, true, false, false), Is.EqualTo(SparkKind.Crit));
        }

        [Test]
        public void A_shove_raises_dust_and_a_burn_tick_a_pinprick()
        {
            Assert.That(ImpactCurve.SparkFor(4, true, true, false), Is.EqualTo(SparkKind.Dust));
            Assert.That(ImpactCurve.SparkFor(0, false, false, true), Is.EqualTo(SparkKind.Pinprick));
        }

        [Test]
        public void Only_heavy_hits_and_crits_jolt_the_view()
        {
            Assert.That(ImpactCurve.Jolts(SparkKind.Heavy), Is.True);
            Assert.That(ImpactCurve.Jolts(SparkKind.Crit), Is.True);
            Assert.That(ImpactCurve.Jolts(SparkKind.Light), Is.False);
            Assert.That(ImpactCurve.Jolts(SparkKind.Dust), Is.False);
            Assert.That(ImpactCurve.Jolts(SparkKind.Pinprick), Is.False);
        }

        [Test]
        public void Heavier_hits_throw_more_debris()
        {
            Assert.That(ImpactCurve.DebrisFor(SparkKind.Heavy), Is.GreaterThan(ImpactCurve.DebrisFor(SparkKind.Light)));
            Assert.That(ImpactCurve.DebrisFor(SparkKind.Crit), Is.GreaterThan(ImpactCurve.DebrisFor(SparkKind.Heavy)));
            Assert.That(ImpactCurve.DebrisFor(SparkKind.Dust), Is.EqualTo(0));
        }

        [Test]
        public void The_spark_pops_past_full_size_settles_and_is_gone_within_a_quarter_second()
        {
            Assert.That(ImpactCurve.Scale(0f), Is.EqualTo(0.6f));
            Assert.That(ImpactCurve.Scale(ImpactCurve.PopSeconds * 0.5f), Is.EqualTo(1.25f).Within(1e-4f));
            Assert.That(ImpactCurve.Scale(ImpactCurve.PopSeconds), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(ImpactCurve.Scale(ImpactCurve.LifeSeconds), Is.EqualTo(0f));
            Assert.That(ImpactCurve.LifeSeconds, Is.LessThanOrEqualTo(0.25f));
        }
    }
}
