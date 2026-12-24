using System.Linq;
using BattleBomb.Core.Saves;
using NUnit.Framework;

namespace BattleBomb.Tests.EditMode
{
    public sealed class LocalSettingsTests
    {
        [Test]
        public void No_line_comes_back_until_all_are_said_even_over_a_restart()
        {
            var settings = new LocalSettings();
            int[] Round(uint seed) => Enumerable.Range(0, 100).Select(i =>
            {
                settings = LocalSettings.FromJson(settings.ToJson());
                return settings.NextLine(100, seed + (uint)i);
            }).ToArray();

            int[] first = Round(7);
            int[] second = Round(700);
            Assert.That(first, Is.EquivalentTo(Enumerable.Range(0, 100)));
            Assert.That(first, Is.Not.Ordered, "The lines come in the file's order.");
            Assert.That(second, Is.EquivalentTo(first).And.Not.EqualTo(first), "The second round is not a new shuffle of them all.");
        }

        [Test]
        public void Settings_are_kept_stop_at_their_ends_and_fall_back_when_unreadable()
        {
            var settings = new LocalSettings();
            settings.StepVolume(-3);
            settings.StepDamageNumbers(-2);
            LocalSettings read = LocalSettings.FromJson(settings.ToJson());
            Assert.That((read.Volume, LocalSettings.DamageNumberSizes[read.DamageNumbers]), Is.EqualTo((50, "Off")));

            settings.StepVolume(-9);
            Assert.That(settings.Volume, Is.Zero);
            settings.StepVolume(99);
            Assert.That(settings.Volume, Is.EqualTo(100));
            Assert.That(LocalSettings.FromJson("not json").Volume, Is.EqualTo(new LocalSettings().Volume));
        }
    }
}
