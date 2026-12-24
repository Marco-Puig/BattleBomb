using System.Linq;
using BattleBomb.Core.Players;
using UnityEngine;
using UnityEngine.Events;

namespace BattleBomb.UI.Chest
{
    /// <summary>
    /// Which button does what in a fight (`design/hud-menus/controls.html`); every menu shows its own along its foot. Controller
    /// and keyboard always show side by side, because a couch can hold both. The buttons are <see cref="PromptGlyphs"/>'s, so a
    /// rebound one changes here too.
    /// </summary>
    internal static class ControlsPage
    {
        private const float Row = 92f;
        private const float Column = 300f;
        private const float Inside = 1648f;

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

        internal static GameObject Build(Transform canvas, UnityAction back)
        {
            RectTransform page = UiBuild.Page("Controls", canvas, UiBuild.Bed);
            UiBuild.Heading(page, "CONTROLS");
            RectTransform board = UiBuild.Framed("Board", page, UiBuild.Board, UiBuild.Brass, 20f).rectTransform;
            UiBuild.Pin(board, 100f, 124f, 1720f, 800f);
            for (int i = 0; i < 2; i++)
            {
                UiBuild.Caps("Head", board, i == 0 ? "CONTROLLER" : "KEYBOARD", UiBuild.Brass, TextAnchor.MiddleLeft)
                    .At(36f + Inside - Column * (2 - i), 20f, Column, 40f);
            }

            for (int i = 0; i < Fighting.Length; i++)
            {
                (string name, string note, PromptKey key) = Fighting[i];
                RectTransform row = UiBuild.Round(name, board, UiBuild.BoardDeep, 14f).rectTransform;
                UiBuild.Pin(row, 36f, 72f + i * (Row + 10f), Inside, Row);
                UiBuild.Label("Name", row, name, 36, UiBuild.Bone, TextAnchor.MiddleLeft, UiBuild.Ui)
                    .At(24f, note != null ? 6f : 0f, 900f, note != null ? 42f : Row).fontStyle = FontStyle.Bold;
                if (note != null)
                {
                    UiBuild.Label("Note", row, note, UiBuild.MinText, UiBuild.Muted, TextAnchor.MiddleLeft, UiBuild.Ui).At(24f, 48f, 1000f, 38f);
                }

                Cell(row, Inside - Column * 2f, InputFamily.Gamepad, key);
                Cell(row, Inside - Column, InputFamily.Keyboard, key);
            }

            UiBuild.FootButton(page, "Back", 0, back);
            return page.parent.gameObject;
        }

        /// <summary>One action's buttons on one device: a badge each, where the hint rows squeeze two into one.</summary>
        private static void Cell(RectTransform row, float x, InputFamily family, PromptKey key)
        {
            PromptGlyph glyph = PromptGlyphs.For(family, key);
            bool isMove = key == PromptKey.Move;
            string[] labels = isMove && family == InputFamily.Gamepad ? new[] { "Left stick" } : (isMove ? "WASD/Arrows" : glyph.Label).Split('/');

            RectTransform cell = UiBuild.Rect(family.ToString(), row);
            UiBuild.Pin(cell, x, 0f, Column, Row);
            var badges = new PromptRow(cell, isPage: true);
            badges.Place(0f, 1f, 0f, (Row - PromptRow.PageHeight) * 0.5f, 0f);
            badges.Show(labels.Select(label => new Prompt(new PromptGlyph(label, isMove ? GlyphShape.Square : glyph.Shape, glyph.Tone))).ToArray(), family);
        }
    }
}
