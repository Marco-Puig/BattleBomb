using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Players;
using BattleBomb.UI.Chest;
using UnityEngine;

namespace BattleBomb.UI.Combat
{
    /// <summary>
    /// One button over the fight, with or without a word, in the middle of the bottom of its place. Drawn again only when the
    /// button, the word or the device changes.
    /// </summary>
    internal sealed class HudPrompt
    {
        private readonly PromptRow _row;
        private (PromptKey, string, InputFamily, ButtonChoices, int) _shown;

        internal HudPrompt(Transform parent)
        {
            Place = UiBuild.Rect("Prompt", parent);
            Place.pivot = new Vector2(0.5f, 0f);
            _row = new PromptRow(Place, isPage: true);
            _row.Place(0f, 1f, 0f, 0f, 0f);
        }

        internal RectTransform Place { get; }

        internal void Show(PromptKey key, InputFamily family, string caption = "")
        {
            ButtonChoices choices = MachineButtons.Choices;
            var now = (key, caption, family, choices, choices.Changes);
            if (now.Equals(_shown))
            {
                return;
            }

            _shown = now;
            _row.Show(new[] { new Prompt(key, caption) }, family);
            Place.sizeDelta = new Vector2(_row.Width, PromptRow.PageHeight);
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
