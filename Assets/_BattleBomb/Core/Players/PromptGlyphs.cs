using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleBomb.Core.Players
{
    /// <summary>What a prompt is asking for — a menu role or a fight verb, never a device button. From Light on, a player can
    /// choose the button (<see cref="ButtonChoices"/>).</summary>
    public enum PromptKey
    {
        Move = 0,
        Confirm = 1,
        Back = 2,
        Option = 3,
        Lock = 4,
        Tabs = 5,
        Pause = 6,
        Light = 7,
        Heavy = 8,
        Magic = 9,
        QuickUse = 10,
        Jump = 11,
    }

    /// <summary>Round for a pad's face buttons; square for its system and shoulder buttons and
    /// for every keyboard key — the design's two badge shapes.</summary>
    public enum GlyphShape
    {
        Round = 0,
        Square = 1,
    }

    /// <summary>The badge's fill. Colour itself belongs to the UI; Core only says which.</summary>
    public enum GlyphTone
    {
        Brass = 0,
        Green = 1,
        Red = 2,
        Blue = 3,
        Yellow = 4,
        Key = 5,
    }

    public readonly struct PromptGlyph
    {
        public readonly string Label;
        public readonly GlyphShape Shape;
        public readonly GlyphTone Tone;

        public PromptGlyph(string label, GlyphShape shape, GlyphTone tone)
        {
            Label = label;
            Shape = shape;
            Tone = tone;
        }
    }

    /// <summary>
    /// The picture for each prompt, per device family (D57; UI Pass 01's hint row), in two steps: which buttons an action has,
    /// and what a button looks like. Buttons go by the Input System's names. Xbox letters on every controller. An acceptance test
    /// keeps the buttons in step with the input asset.
    /// </summary>
    public static class PromptGlyphs
    {
        private static readonly ButtonChoices Usual = new ButtonChoices();

        private static readonly Dictionary<PromptKey, string[]> FixedPad = new Dictionary<PromptKey, string[]>
        {
            [PromptKey.Move] = new[] { "leftStick" },
            [PromptKey.Confirm] = new[] { "buttonSouth" },
            [PromptKey.Back] = new[] { "buttonEast" },
            [PromptKey.Option] = new[] { "buttonWest" },
            [PromptKey.Lock] = new[] { "buttonNorth" },
            [PromptKey.Tabs] = new[] { "leftShoulder", "rightShoulder" },
            [PromptKey.Pause] = new[] { "start" },
        };

        private static readonly Dictionary<PromptKey, string[]> FixedKeys = new Dictionary<PromptKey, string[]>
        {
            [PromptKey.Move] = new[] { "w", "a", "s", "d" },
            [PromptKey.Confirm] = new[] { "enter" },
            [PromptKey.Back] = new[] { "escape" },
            [PromptKey.Option] = new[] { "j" },
            [PromptKey.Lock] = new[] { "k" },
            [PromptKey.Tabs] = new[] { "q", "e" },
            [PromptKey.Pause] = new[] { "escape" },
        };

        private static readonly Dictionary<string, PromptGlyph> Pad = new Dictionary<string, PromptGlyph>
        {
            // The design draws the stick as a blank brass disc.
            ["leftStick"] = new PromptGlyph(string.Empty, GlyphShape.Round, GlyphTone.Brass),
            ["buttonSouth"] = new PromptGlyph("A", GlyphShape.Round, GlyphTone.Green),
            ["buttonEast"] = new PromptGlyph("B", GlyphShape.Round, GlyphTone.Red),
            ["buttonWest"] = new PromptGlyph("X", GlyphShape.Round, GlyphTone.Blue),
            ["buttonNorth"] = new PromptGlyph("Y", GlyphShape.Round, GlyphTone.Yellow),
            ["leftShoulder"] = SystemButton("LB"),
            ["rightShoulder"] = SystemButton("RB"),
            ["leftTrigger"] = SystemButton("LT"),
            ["rightTrigger"] = SystemButton("RT"),
            ["leftStickPress"] = SystemButton("LS"),
            ["rightStickPress"] = SystemButton("RS"),
            ["select"] = SystemButton("View"),
            ["start"] = SystemButton("≡"),
        };

        private static readonly Dictionary<string, string> KeyCaps = Letters().Concat(new Dictionary<string, string>
        {
            ["escape"] = "Esc", ["enter"] = "Enter", ["space"] = "Space", ["tab"] = "Tab", ["backspace"] = "Backspace",
            ["leftShift"] = "L Shift", ["rightShift"] = "R Shift", ["leftCtrl"] = "L Ctrl", ["rightCtrl"] = "R Ctrl",
            ["backquote"] = "`", ["minus"] = "-", ["equals"] = "=", ["leftBracket"] = "[", ["rightBracket"] = "]", ["backslash"] = "\\",
            ["semicolon"] = ";", ["quote"] = "'", ["comma"] = ",", ["period"] = ".", ["slash"] = "/",
            ["insert"] = "Ins", ["delete"] = "Del", ["home"] = "Home", ["end"] = "End", ["pageUp"] = "Pg Up", ["pageDown"] = "Pg Dn",
            ["numpadEnter"] = "Num Enter", ["numpadPlus"] = "Num +", ["numpadMinus"] = "Num -", ["numpadMultiply"] = "Num *",
            ["numpadDivide"] = "Num /", ["numpadPeriod"] = "Num .",
        }).ToDictionary(each => each.Key, each => each.Value);

        /// <summary>The buttons an action has. Null <paramref name="choices"/> are the usual ones.</summary>
        public static string[] ButtonsOf(InputFamily family, PromptKey action, ButtonChoices choices = null) =>
            ButtonChoices.CanChange(action)
                ? new[] { (choices ?? Usual).Of(family, action) }
                : (family == InputFamily.Gamepad ? FixedPad : FixedKeys)[action];

        /// <summary>Whether a player may choose this button: one with a picture, that moving and pausing do not need.</summary>
        public static bool IsFree(InputFamily family, string button) =>
            button != null && (family == InputFamily.Gamepad ? Pad.ContainsKey(button) : KeyCaps.ContainsKey(button))
            && !ButtonsOf(family, PromptKey.Move).Contains(button) && !ButtonsOf(family, PromptKey.Pause).Contains(button);

        /// <summary>One button's picture. <paramref name="nameOf"/> says what this keyboard prints on a key, or null.</summary>
        public static PromptGlyph Of(InputFamily family, string button, Func<string, string> nameOf = null) =>
            family == InputFamily.Gamepad
                ? Pad[button]
                : new PromptGlyph((KeyCaps[button].Length == 1 ? nameOf?.Invoke(button) : null) ?? KeyCaps[button], GlyphShape.Square, GlyphTone.Key);

        /// <summary>An action's picture: two buttons or more share one badge.</summary>
        public static PromptGlyph For(InputFamily family, PromptKey action, ButtonChoices choices = null, Func<string, string> nameOf = null)
        {
            string[] buttons = ButtonsOf(family, action, choices);
            PromptGlyph first = Of(family, buttons[0], nameOf);
            return buttons.Length == 1
                ? first
                : new PromptGlyph(string.Join(action == PromptKey.Move ? string.Empty : "/", buttons.Select(each => Of(family, each, nameOf).Label)), first.Shape, first.Tone);
        }

        private static IEnumerable<KeyValuePair<string, string>> Letters()
        {
            foreach (char each in "abcdefghijklmnopqrstuvwxyz0123456789")
            {
                yield return new KeyValuePair<string, string>(each.ToString(), char.ToUpperInvariant(each).ToString());
                if (char.IsDigit(each))
                {
                    yield return new KeyValuePair<string, string>("numpad" + each, "Num " + each);
                }
            }
        }

        private static PromptGlyph SystemButton(string label) => new PromptGlyph(label, GlyphShape.Square, GlyphTone.Brass);
    }
}
