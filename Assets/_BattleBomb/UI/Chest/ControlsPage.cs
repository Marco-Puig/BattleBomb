using System.Linq;
using BattleBomb.Core.Players;
using UnityEngine;

namespace BattleBomb.UI.Chest
{
    /// <summary>
    /// Which button does what (`design/hud-menus/controls.html`). Controller and keyboard always show side by side, because
    /// a couch can hold both. The buttons are <see cref="PromptGlyphs"/>'s, so a rebound one changes here too.
    /// </summary>
    internal static class ControlsPage
    {
        private const float Row = 82f;
        private const float Badge = 30f;

        private static readonly (string Name, string Note, PromptKey Key)[] Fighting =
        {
            ("Move", null, PromptKey.Move),
            ("Light attack", "Also takes loot, opens chests and revives a friend", PromptKey.Light),
            ("Heavy attack", "Hold to charge it", PromptKey.Heavy),
            ("Jump", null, PromptKey.Jump),
            ("Magic", "With Down: a burst all round you. In the air: a second jump", PromptKey.Magic),
            ("Quick item", "Drinks the potion, or uses the gear, in your quick slot", PromptKey.QuickUse),
            ("Pause", null, PromptKey.Pause),
        };

        private static readonly (string Name, string Note, PromptKey Key)[] InMenus =
        {
            ("Move", null, PromptKey.Move),
            ("Choose", null, PromptKey.Confirm),
            ("Back", null, PromptKey.Back),
            ("Sell an item", null, PromptKey.Option),
            ("Lock an item", null, PromptKey.Lock),
            ("Change tab", null, PromptKey.Tabs),
        };

        internal static GameObject Build(Transform canvas)
        {
            RectTransform page = UiBuild.Box("Controls", canvas, UiBuild.Bed).rectTransform;
            UiBuild.Heading(page, "CONTROLS");
            Board(page, 100f, 1008f, 230f, "FIGHTING", "CONTROLLER", "KEYBOARD", Fighting);
            Board(page, 1148f, 672f, 150f, "IN MENUS", "PAD", "KEYS", InMenus);

            var back = new PromptRow(page, Badge, toTheRight: true);
            back.Place(0f, 1f, 100f, 44f, 100f);
            back.Show(new[] { new Prompt(PromptGlyphs.For(InputFamily.Gamepad, PromptKey.Back)), new Prompt(PromptKey.Back, "Back") },
                InputFamily.Keyboard);
            return page.gameObject;
        }

        private static void Board(
            Transform page, float x, float width, float column, string title, string pad, string keys,
            (string Name, string Note, PromptKey Key)[] rows)
        {
            RectTransform board = UiBuild.Framed(title, page, UiBuild.Board, UiBuild.Brass, 20f).rectTransform;
            UiBuild.Pin(board, x, 156f, width, 818f);
            float inside = width - 72f;
            float padAt = inside - column * 2f - 20f;
            float keysAt = inside - column - 20f;
            Head(title, 56f);
            Head(pad, 36f + padAt);
            Head(keys, 36f + keysAt);

            for (int i = 0; i < rows.Length; i++)
            {
                RectTransform row = UiBuild.Round(rows[i].Name, board, UiBuild.BoardDeep, 14f).rectTransform;
                UiBuild.Pin(row, 36f, 66f + i * (Row + 8f), inside, Row);
                bool noted = rows[i].Note != null;
                UiBuild.Label("Name", row, rows[i].Name, 22, UiBuild.Bone, TextAnchor.MiddleLeft, UiBuild.Ui)
                    .At(20f, noted ? 12f : 0f, padAt, noted ? 30f : Row).fontStyle = FontStyle.Bold;
                if (noted)
                {
                    UiBuild.Label("Note", row, rows[i].Note, 16, UiBuild.Muted, TextAnchor.MiddleLeft, UiBuild.Ui).At(20f, 44f, padAt - 20f, 24f);
                }

                Cell(row, padAt, column, InputFamily.Gamepad, rows[i].Key, rows == InMenus);
                Cell(row, keysAt, column, InputFamily.Keyboard, rows[i].Key, rows == InMenus);
            }

            void Head(string text, float at) =>
                UiBuild.Caps("Head", board, text, UiBuild.Brass, TextAnchor.MiddleLeft).At(at, 28f, column, 24f);
        }

        /// <summary>One action's buttons on one device: a badge each, where the hint rows squeeze two into one.</summary>
        private static void Cell(RectTransform row, float x, float width, InputFamily family, PromptKey key, bool isMenu)
        {
            PromptGlyph glyph = PromptGlyphs.For(family, key);
            bool pad = family == InputFamily.Gamepad;
            string[] labels = (key == PromptKey.Move ? pad ? "Left stick/D-pad" : "WASD/Arrows" : glyph.Label).Split('/');
            if (key == PromptKey.Move && isMenu)
            {
                labels = new[] { labels[1] };
            }

            GlyphShape shape = key == PromptKey.Move ? GlyphShape.Square : glyph.Shape;

            RectTransform cell = UiBuild.Rect(family.ToString(), row);
            UiBuild.Pin(cell, x, 0f, width + 20f, Row);
            var badges = new PromptRow(cell, Badge);
            badges.Place(0f, 1f, 0f, (Row - Badge) * 0.5f, 0f);
            badges.Show(labels.Select(label => new Prompt(new PromptGlyph(label, shape, glyph.Tone))).ToArray(), family);
        }
    }
}
