using BattleBomb.Core.Feel;
using NUnit.Framework;

namespace BattleBomb.Tests.EditMode
{
    public sealed class NpcMoodTests
    {
        private const float Blink = 0.12f;
        private const float Gap = 3f;

        [Test]
        public void A_calm_barkeep_looks_neutral_until_his_blink_and_blinks_briefly()
        {
            NpcMood mood = NpcMood.Calm(2f).Step(1.9f, Blink, Gap);
            Assert.That(mood.Face, Is.EqualTo(NpcFace.Neutral));

            mood = mood.Step(0.2f, Blink, Gap);
            Assert.That(mood.Face, Is.EqualTo(NpcFace.Blink));

            mood = mood.Step(0.13f, Blink, Gap);
            Assert.That(mood.Face, Is.EqualTo(NpcFace.Neutral));
            Assert.That(mood.Step(Gap - 0.1f, Blink, Gap).Face, Is.EqualTo(NpcFace.Neutral),
                "He blinked again before the gap he was given.");
        }

        [Test]
        public void A_greeting_waves_and_then_passes()
        {
            NpcMood mood = NpcMood.Calm(Gap).Wearing(NpcFace.Greet, 1.2f);
            Assert.That(mood.Face, Is.EqualTo(NpcFace.Greet));
            Assert.That(mood.Waving, Is.True);

            mood = mood.Step(1.3f, Blink, Gap);
            Assert.That(mood.Face, Is.EqualTo(NpcFace.Neutral));
            Assert.That(mood.Waving, Is.False);
        }

        [Test]
        public void A_cheer_stops_the_wave_and_the_latest_of_a_cheer_and_a_boo_shows()
        {
            NpcMood mood = NpcMood.Calm(Gap).Wearing(NpcFace.Greet, 1.2f).Wearing(NpcFace.Cheer, 0.9f);
            Assert.That(mood.Face, Is.EqualTo(NpcFace.Cheer));
            Assert.That(mood.Waving, Is.False);
            mood = mood.Wearing(NpcFace.Boo, 0.9f);
            Assert.That((mood.Face, mood.Wearing(NpcFace.Cheer, 0.9f).Face), Is.EqualTo((NpcFace.Boo, NpcFace.Cheer)));
        }

        [Test]
        public void A_greeting_never_cuts_a_cheer_or_a_boo_short([Values(NpcFace.Cheer, NpcFace.Boo)] NpcFace face)
        {
            NpcMood mood = NpcMood.Calm(Gap).Wearing(face, 0.9f).Step(0.5f, Blink, Gap).Wearing(NpcFace.Greet, 1.2f);
            Assert.That(mood.Face, Is.EqualTo(face));
            Assert.That(mood.Step(0.5f, Blink, Gap).Face, Is.EqualTo(NpcFace.Neutral),
                "It outlasted its own time.");
        }

        [Test]
        public void He_never_blinks_through_a_greeting()
        {
            NpcMood mood = NpcMood.Calm(0.1f).Wearing(NpcFace.Greet, 1.2f).Step(0.5f, Blink, Gap);
            Assert.That(mood.Face, Is.EqualTo(NpcFace.Greet));
        }
    }
}
