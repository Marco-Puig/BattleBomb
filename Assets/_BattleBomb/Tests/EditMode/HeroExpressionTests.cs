using BattleBomb.Core.Combat;
using BattleBomb.Core.Feel;
using NUnit.Framework;

namespace BattleBomb.Tests.EditMode
{
    public sealed class HeroExpressionTests
    {
        [Test]
        public void A_hero_at_ease_looks_neutral_with_an_open_hand()
        {
            Assert.That(HeroExpression.Head(AttackPhase.Ready, false, false, false), Is.EqualTo(HeadLabel.Neutral));
            Assert.That(HeroExpression.FreeHand(AttackPhase.Ready, false, false), Is.EqualTo(HandLabel.Open));
        }

        [TestCase(AttackPhase.Startup)]
        [TestCase(AttackPhase.Active)]
        [TestCase(AttackPhase.Recovery)]
        [TestCase(AttackPhase.Charging)]
        public void Every_part_of_an_attack_wears_the_attack_face_and_a_fist(AttackPhase phase)
        {
            Assert.That(HeroExpression.Head(phase, false, false, false), Is.EqualTo(HeadLabel.Attack));
            Assert.That(HeroExpression.FreeHand(phase, false, false), Is.EqualTo(HandLabel.Fist));
        }

        [Test]
        public void A_cast_opens_the_free_hand()
        {
            Assert.That(HeroExpression.Head(AttackPhase.Active, true, false, false), Is.EqualTo(HeadLabel.Attack));
            Assert.That(HeroExpression.FreeHand(AttackPhase.Active, true, false), Is.EqualTo(HandLabel.Open));
        }

        [Test]
        public void Being_hurt_shows_over_an_attack()
        {
            Assert.That(HeroExpression.Head(AttackPhase.Startup, false, true, false), Is.EqualTo(HeadLabel.Hurt));
        }

        [Test]
        public void A_downed_hero_is_knocked_out_whatever_else_is_true()
        {
            Assert.That(HeroExpression.Head(AttackPhase.Active, true, true, true), Is.EqualTo(HeadLabel.Ko));
            Assert.That(HeroExpression.FreeHand(AttackPhase.Active, false, true), Is.EqualTo(HandLabel.Open));
        }
    }
}
