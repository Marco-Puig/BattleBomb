using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleBomb.Core.Players;
using NUnit.Framework;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>The picture for every prompt (D57; UI Pass 01's hint row), and the buttons a player chose for it.</summary>
    public sealed class PromptGlyphsTests
    {
        private const InputFamily Pad = InputFamily.Gamepad;
        private const InputFamily Keys = InputFamily.Keyboard;

        [Test]
        public void Every_prompt_has_its_label_shape_and_colour()
        {
            var expected = new (PromptKey Key, string Label, GlyphShape Shape, GlyphTone Tone, string Cap)[]
            {
                (PromptKey.Move, "Stick", GlyphShape.Round, GlyphTone.Brass, "W/A/S/D"),
                (PromptKey.Confirm, "A", GlyphShape.Round, GlyphTone.Green, "Enter"),
                (PromptKey.Jump, "A", GlyphShape.Round, GlyphTone.Green, "Space"),
                (PromptKey.Back, "B", GlyphShape.Round, GlyphTone.Red, "Esc"),
                (PromptKey.Magic, "B", GlyphShape.Round, GlyphTone.Red, "L"),
                (PromptKey.Option, "X", GlyphShape.Round, GlyphTone.Blue, "J"),
                (PromptKey.Light, "X", GlyphShape.Round, GlyphTone.Blue, "J"),
                (PromptKey.Lock, "Y", GlyphShape.Round, GlyphTone.Yellow, "K"),
                (PromptKey.Heavy, "Y", GlyphShape.Round, GlyphTone.Yellow, "K"),
                (PromptKey.Tabs, "LB/RB", GlyphShape.Square, GlyphTone.Brass, "Q/E"),
                (PromptKey.QuickUse, "RB", GlyphShape.Square, GlyphTone.Brass, "I"),
                (PromptKey.Pause, "≡", GlyphShape.Square, GlyphTone.Brass, "Esc"),
            };

            Assert.That(expected.Length, Is.EqualTo(Enum.GetValues(typeof(PromptKey)).Length),
                "A prompt was added without a row here.");
            foreach (var row in expected)
            {
                PromptGlyph glyph = PromptGlyphs.For(Pad, row.Key)[0];
                Assert.That((Name(Pad, row.Key), glyph.Shape, glyph.Tone), Is.EqualTo((row.Label, row.Shape, row.Tone)), row.Key.ToString());
                PromptGlyph cap = PromptGlyphs.For(Keys, row.Key)[0];
                Assert.That((Name(Keys, row.Key), cap.Shape, cap.Tone), Is.EqualTo((row.Cap, GlyphShape.Square, GlyphTone.Key)), row.Key.ToString());
            }

            Assert.That((Name(InputFamily.PlayStation, PromptKey.Confirm), Name(InputFamily.PlayStation, PromptKey.Tabs)), Is.EqualTo(("Cross", "L1/R1")));
            PromptGlyph[] french = PromptGlyphs.For(Keys, PromptKey.Tabs, null, key => key == "q" ? "A" : key == "e" ? "É" : null);
            Assert.That(french.Select(each => (each.Label, each.Picture)), Is.EqualTo(new[] { ("A", "Keyboard/a"), ("É", null) }),
                "A key is drawn as what is printed on it, and by name when there is no picture of that.");
        }

        [Test]
        public void Every_picture_is_one_a_prompt_can_show_and_every_pad_button_has_one()
        {
            string[] drawn = Directory.GetFiles("Assets/_BattleBomb/Art/UI/Buttons/Resources/Buttons", "*.png", SearchOption.AllDirectories)
                .Select(file => $"{Path.GetFileName(Path.GetDirectoryName(file))}/{Path.GetFileNameWithoutExtension(file)}").ToArray();
            var shown = new HashSet<string> { "Keyboard/arrows" };
            foreach (InputFamily family in Enum.GetValues(typeof(InputFamily)))
            {
                string[] pressed = drawn.Where(each => each.StartsWith(family + "/")).Select(each => each.Substring(each.IndexOf('/') + 1)).ToArray();
                foreach (PromptKey key in Enum.GetValues(typeof(PromptKey)))
                {
                    shown.UnionWith(PromptGlyphs.For(family, key).Select(each => each.Picture).Where(each => each != null));
                }

                var choices = new ButtonChoices();
                shown.UnionWith(pressed.Where(button => choices.Choose(family, PromptKey.Light, button)).SelectMany(button => PromptGlyphs.For(family, PromptKey.Light, choices)).Select(each => each.Picture));
            }

            Assert.That(drawn, Is.EquivalentTo(shown), "A picture nothing shows, or a button without one.");
            Assert.That(drawn.Count(each => each.StartsWith("Gamepad")), Is.EqualTo(drawn.Count(each => each.StartsWith("PlayStation"))).And.EqualTo(13));
        }

        [Test]
        public void Two_actions_never_share_a_button_and_the_menus_ones_stay()
        {
            var choices = new ButtonChoices();
            Assert.That(choices.Choose(Pad, PromptKey.Light, "buttonSouth"), Is.True);
            Assert.That((Label(choices, PromptKey.Light), Label(choices, PromptKey.Jump), Label(choices, PromptKey.Confirm)), Is.EqualTo(("A", "X", "A")),
                "Jump's button did not swap with Light's, or a menu's changed.");
            Assert.That(choices.Choose(Pad, PromptKey.Heavy, "rightTrigger") && choices.Choose(Pad, PromptKey.Heavy, "rightTrigger"), Is.True);
            Assert.That((Label(choices, PromptKey.Heavy), choices.Of(Keys, PromptKey.Light)), Is.EqualTo(("RT", "j")));

            foreach ((InputFamily family, string button) in new[] { (Pad, "start"), (Pad, "leftStick"), (Pad, "up"), (Keys, "escape"), (Keys, "w"), (Keys, "upArrow"), (Keys, "f8"), (Keys, null) })
            {
                Assert.That(choices.Choose(family, PromptKey.Magic, button), Is.False, $"{button} was given away.");
            }

            Assert.That((choices.Of(Pad, PromptKey.Magic), choices.Of(Keys, PromptKey.Magic)), Is.EqualTo(("buttonEast", "l")));
            choices.Reset();
            Assert.That((Label(choices, PromptKey.Light), Label(choices, PromptKey.Heavy), Label(choices, PromptKey.Jump)), Is.EqualTo(("X", "Y", "A")));
        }

        private static string Label(ButtonChoices choices, PromptKey key) => Name(Pad, key, choices);

        private static string Name(InputFamily family, PromptKey key, ButtonChoices choices = null) =>
            string.Join("/", PromptGlyphs.For(family, key, choices).Select(each => each.Label));
    }
}
