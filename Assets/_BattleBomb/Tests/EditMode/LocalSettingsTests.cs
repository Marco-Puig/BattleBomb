using System.Linq;
using BattleBomb.Core.Feel;
using BattleBomb.Core.Players;
using BattleBomb.Core.Saves;
using NUnit.Framework;
using UnityEngine;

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
            settings.StepVolume(SoundBus.Music, -4);
            settings.StepVolume(SoundBus.Menus, 1);
            settings.StepDamageNumbers(-2);
            settings.KeepDisplay(new DisplayChoice(true, 1280, 720));
            settings.SwitchVSync();
            settings.SwitchTextSize();
            settings.StepFrameCap(-1);
            settings.StepScreenShake(-1);
            settings.Buttons.Choose(InputFamily.Keyboard, PromptKey.Magic, "leftShift");
            LocalSettings read = LocalSettings.FromJson(settings.ToJson());
            Assert.That((read.Volume, LocalSettings.DamageNumberSizes[read.DamageNumbers]), Is.EqualTo((50, "Off")));
            Assert.That((read.VolumeOf(SoundBus.Music), read.VolumeOf(SoundBus.Effects), read.VolumeOf(SoundBus.Menus)), Is.EqualTo((60, 100, 100)));
            Assert.That((read.Display, read.IsVSync, read.IsTextLarge, read.FrameCap, read.ShakeShare), Is.EqualTo((new DisplayChoice(true, 1280, 720), false, false, 240, 0.5f)));
            Assert.That(read.Buttons.Of(InputFamily.Keyboard, PromptKey.Magic), Is.EqualTo("leftShift"));
            foreach (string broken in new[] { "[\"j\",\"j\",\"l\",\"i\",\"space\"]", "[\"j\"]", "[\"j\",\"k\",\"escape\",\"i\",\"space\"]", "[\"j\",\"k\",\"no such key\",\"i\",\"space\"]" })
            {
                read = LocalSettings.FromJson("{\"_volume\":50,\"_buttons\":{\"_keys\":" + broken + "}}");
                Assert.That((read.Volume, read.Buttons.Of(InputFamily.Keyboard, PromptKey.Magic)), Is.EqualTo((50, "l")), broken);
            }

            Assert.That(new LocalSettings().Display.IsSet, Is.False, "A new player's screen is left as the machine has it.");
            Assert.That(new LocalSettings().IsTextLarge, Is.True, "Text starts on Large.");

            settings.StepVolume(-9);
            Assert.That(settings.Volume, Is.Zero);
            settings.StepVolume(99);
            Assert.That(settings.Volume, Is.EqualTo(100));
            Assert.That(LocalSettings.FromJson("not json").Volume, Is.EqualTo(new LocalSettings().Volume));
        }

        /// <summary>The screen's own size comes last in the list, whatever its shape.</summary>
        [Test]
        public void A_window_is_always_smaller_than_the_screen_and_sizes_go_round()
        {
            Vector2Int[] sizes = { new Vector2Int(1280, 720), new Vector2Int(1600, 900), new Vector2Int(1920, 800), new Vector2Int(1920, 1080) };
            var whole = new DisplayChoice(false, 1920, 1080);
            DisplayChoice window = whole.Turned(sizes);
            Assert.That(window, Is.EqualTo(new DisplayChoice(true, 1600, 900)));
            Assert.That(window.Resized(1, sizes), Is.EqualTo(new DisplayChoice(true, 1280, 720)), "Past the biggest window comes the smallest.");
            Assert.That(whole.Resized(1, sizes), Is.EqualTo(new DisplayChoice(false, 1280, 720)));
            Assert.That(whole.Resized(-1, sizes), Is.EqualTo(new DisplayChoice(false, 1920, 800)));
            Assert.That(new DisplayChoice(true, 1500, 850).Resized(1, sizes), Is.EqualTo(new DisplayChoice(true, 1600, 900)), "A size that is not in the list goes on from the one below.");
            Assert.That(window.Turned(sizes), Is.EqualTo(whole));
            Assert.That(whole.Turned(new[] { sizes[3] }), Is.EqualTo(new DisplayChoice(true, 1920, 1080)), "A screen with one size has that one.");
        }
    }
}
