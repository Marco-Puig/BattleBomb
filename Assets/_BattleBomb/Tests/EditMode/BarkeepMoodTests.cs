using BattleBomb.Core.Feel;
using NUnit.Framework;

namespace BattleBomb.Tests.EditMode
{
    public sealed class BarkeepMoodTests
    {
        private const float Blink = 0.12f;
        private const float Gap = 3f;

        [Test]
        public void A_calm_barkeep_looks_neutral_until_his_blink_and_blinks_briefly()
        {
            BarkeepMood mood = BarkeepMood.Calm(2f).Step(1.9f, Blink, Gap);
            Assert.That(mood.Face, Is.EqualTo(BarkeepFace.Neutral));

            mood = mood.Step(0.2f, Blink, Gap);
            Assert.That(mood.Face, Is.EqualTo(BarkeepFace.Blink));

            mood = mood.Step(0.13f, Blink, Gap);
            Assert.That(mood.Face, Is.EqualTo(BarkeepFace.Neutral));
            Assert.That(mood.Step(Gap - 0.1f, Blink, Gap).Face, Is.EqualTo(BarkeepFace.Neutral),
                "He blinked again before the gap he was given.");
        }

        [Test]
        public void A_greeting_waves_and_then_passes()
        {
            BarkeepMood mood = BarkeepMood.Calm(Gap).Greeted(1.2f);
            Assert.That(mood.Face, Is.EqualTo(BarkeepFace.Greet));
            Assert.That(mood.Waving, Is.True);

            mood = mood.Step(1.3f, Blink, Gap);
            Assert.That(mood.Face, Is.EqualTo(BarkeepFace.Neutral));
            Assert.That(mood.Waving, Is.False);
        }

        [Test]
        public void A_sale_cheers_over_a_greeting_and_stops_the_wave()
        {
            BarkeepMood mood = BarkeepMood.Calm(Gap).Greeted(1.2f).Sold(0.9f);
            Assert.That(mood.Face, Is.EqualTo(BarkeepFace.Cheer));
            Assert.That(mood.Waving, Is.False);
        }

        [Test]
        public void A_greeting_never_cuts_a_cheer_short()
        {
            BarkeepMood mood = BarkeepMood.Calm(Gap).Sold(0.9f).Step(0.5f, Blink, Gap).Greeted(1.2f);
            Assert.That(mood.Face, Is.EqualTo(BarkeepFace.Cheer));
            Assert.That(mood.Step(0.5f, Blink, Gap).Face, Is.EqualTo(BarkeepFace.Neutral),
                "The cheer outlasted its own time.");
        }

        [Test]
        public void He_never_blinks_through_a_greeting()
        {
            BarkeepMood mood = BarkeepMood.Calm(0.1f).Greeted(1.2f).Step(0.5f, Blink, Gap);
            Assert.That(mood.Face, Is.EqualTo(BarkeepFace.Greet));
        }
    }
}
