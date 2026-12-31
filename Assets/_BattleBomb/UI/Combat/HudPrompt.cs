using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Players;
using BattleBomb.UI.Chest;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Combat
{
    /// <summary>
    /// One button over the fight, or two in turn, with or without a word, or a word alone, in the middle of the bottom of its place. Drawn again only
    /// when a button, the word or the device changes.
    /// </summary>
    internal sealed class HudPrompt
    {
        private readonly PromptRow _row;
        private readonly Image _plate;
        private (PromptKey?, string, PromptKey?, InputFamily, ButtonChoices, int) _shown;

        internal HudPrompt(Transform parent, bool hasPlate = false)
        {
            Place = UiBuild.Rect("Prompt", parent);
            Place.pivot = new Vector2(0.5f, 0f);
            if (hasPlate)
            {
                _plate = UiBuild.Round("Plate", Place, new Color(UiBuild.Board.r, UiBuild.Board.g, UiBuild.Board.b, 0.8f), 16f);
                UiBuild.Stretch(_plate.rectTransform, -10f);
            }

            _row = new PromptRow(Place, isPage: true, isOverTheFight: true);
            _row.Place(0f, 1f, 0f, 0f, 0f);
        }

        internal RectTransform Place { get; }

        /// <summary><paramref name="first"/> is what comes before the button: Jump, or Move for the stick held down.</summary>
        internal void Show(PromptKey? key, InputFamily family, string caption = "", PromptKey? first = null)
        {
            ButtonChoices choices = MachineButtons.Choices;
            var now = (key, caption, first, family, choices, choices.Changes);
            if (now.Equals(_shown))
            {
                return;
            }

            _shown = now;
            var button = new Prompt(key, caption);
            _row.Show(first is PromptKey before ? new[] { before == PromptKey.Move ? Down(family) : new Prompt(before, "then"), button } : new[] { button }, family);
            if (_plate != null)
            {
                _plate.enabled = caption.Length > 0 || first != null;
            }

            Place.sizeDelta = new Vector2(_row.Width, PromptRow.PageHeight);
        }

        private static Prompt Down(InputFamily family)
        {
            PromptGlyph[] move = MachineButtons.Glyphs(family, PromptKey.Move);
            return new Prompt(move[family == InputFamily.Keyboard ? 2 : 0], "down +");
        }

        /// <summary>Where a place in the world is on a canvas, from the canvas's middle.</summary>
        internal static Vector2 Over(RectTransform canvas, Camera camera, Vector3 world)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, camera.WorldToScreenPoint(world), camera, out Vector2 at);
            return at;
        }

        /// <summary>Moves two things that lie over each other to the sides, each as far, until neither covers the other.</summary>
        internal static void Part(RectTransform left, RectTransform right, float gap)
        {
            Vector2 apart = right.anchoredPosition - left.anchoredPosition;
            Vector2 need = (left.sizeDelta * left.localScale + right.sizeDelta * right.localScale) * 0.5f + Vector2.one * gap;
            if (apart.x < need.x && Mathf.Abs(apart.y) < need.y)
            {
                Vector2 push = new Vector2((need.x - apart.x) * 0.5f, 0f);
                left.anchoredPosition -= push;
                right.anchoredPosition += push;
            }
        }
    }
}
