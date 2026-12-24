using System;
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
                (PromptKey.Move, "", GlyphShape.Round, GlyphTone.Brass, "WASD"),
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
                PromptGlyph glyph = PromptGlyphs.For(Pad, row.Key);
                Assert.That((glyph.Label, glyph.Shape, glyph.Tone), Is.EqualTo((row.Label, row.Shape, row.Tone)), row.Key.ToString());
                PromptGlyph cap = PromptGlyphs.For(Keys, row.Key);
                Assert.That((cap.Label, cap.Shape, cap.Tone), Is.EqualTo((row.Cap, GlyphShape.Square, GlyphTone.Key)), row.Key.ToString());
            }

            Assert.That(PromptGlyphs.For(Keys, PromptKey.Tabs, null, key => key == "q" ? "A" : null).Label, Is.EqualTo("A/E"),
                "A French keyboard prints A where ours has Q.");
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

        private static string Label(ButtonChoices choices, PromptKey key) => PromptGlyphs.For(Pad, key, choices).Label;
    }
}
