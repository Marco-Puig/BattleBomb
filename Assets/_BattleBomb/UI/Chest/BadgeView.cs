using BattleBomb.Core.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Chest
{
    /// <summary>
    /// A hero's prestige badge. Its emblem is the drawing <c>Badges/1</c> to <c>Badges/10</c> in a Resources folder; until there is
    /// one, its number.
    /// </summary>
    internal sealed class BadgeView
    {
        private readonly Image _edge;
        private readonly Image _back;
        private readonly Image _emblem;
        private readonly Text _number;
        private readonly Image[] _dots = new Image[3];
        private PrestigeBadge _shown;

        internal BadgeView(Transform parent, float x, float y, float size)
        {
            _edge = Disc("Badge", parent, UiBuild.Gold, x, y, size, size);
            _back = Disc("Back", _edge.transform, Color.clear, 0f, 0f, size, size);
            UiBuild.Stretch(_back.rectTransform, size * 0.06f);
            _emblem = UiBuild.Box("Emblem", _back.transform, Color.white);
            _emblem.preserveAspect = true;
            UiBuild.Place(_emblem.rectTransform, 0.12f, 0.2f, 0.88f, 0.96f);
            _number = UiBuild.Label("Number", _back.transform, string.Empty, Mathf.Max(30, Mathf.RoundToInt(size * 0.6f)), UiBuild.Bone, TextAnchor.MiddleCenter, UiBuild.Display);
            UiBuild.Place(_number.rectTransform, 0f, 0.12f, 1f, 1f);
            _number.verticalOverflow = VerticalWrapMode.Overflow;
            _number.horizontalOverflow = HorizontalWrapMode.Overflow;
            for (int i = 0; i < _dots.Length; i++)
            {
                _dots[i] = Disc("Dot", _edge.transform, UiBuild.OnBrass, 0f, 0f, size * 0.24f, size * 0.24f);
                UiBuild.Stretch(Disc("Light", _dots[i].transform, UiBuild.Gold, 0f, 0f, 1f, 1f).rectTransform, size * 0.03f);
            }

            _edge.gameObject.SetActive(false);
        }

        internal void Show(in PrestigeBadge badge)
        {
            if (badge.Equals(_shown))
            {
                return;
            }

            _shown = badge;
            _edge.gameObject.SetActive(!badge.IsNone);
            if (badge.IsNone)
            {
                return;
            }

            // A new colour every ten, and none like the last few.
            _back.color = Color.HSVToRGB(Mathf.Repeat(0.76f + badge.Background * 0.618f, 1f), 0.55f, 0.5f);
            _emblem.sprite = Resources.Load<Sprite>("Badges/" + badge.Emblem);
            _emblem.enabled = _emblem.sprite != null;
            _number.text = _emblem.enabled ? string.Empty : badge.Emblem.ToString();
            float size = _edge.rectTransform.sizeDelta.x;
            for (int i = 0; i < _dots.Length; i++)
            {
                _dots[i].gameObject.SetActive(i < badge.Dots);
                _dots[i].rectTransform.anchoredPosition = new Vector2(size * (0.38f + (i - (badge.Dots - 1) * 0.5f) * 0.27f), -size * 0.8f);
            }
        }

        private static Image Disc(string name, Transform parent, Color color, float x, float y, float width, float height)
        {
            Image disc = UiBuild.Box(name, parent, color);
            disc.sprite = UiBuild.Disc;
            UiBuild.Pin(disc.rectTransform, x, y, width, height);
            return disc;
        }
    }
}
