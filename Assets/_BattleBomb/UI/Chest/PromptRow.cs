using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Players;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Chest
{
    /// <summary>One entry in a hint row: which button, and what it does here, or with no button the words alone.</summary>
    internal readonly struct Prompt
    {
        internal readonly PromptKey? Key;
        internal readonly string Caption;
        internal readonly bool Gold;

        /// <summary>A button no key here names, or null for those of <see cref="Key"/>.</summary>
        internal readonly PromptGlyph? Picture;

        internal Prompt(PromptGlyph picture, string caption = "")
            : this(PromptKey.Move, caption) => Picture = picture;

        internal Prompt(PromptKey? key, string caption, bool gold = false)
        {
            Key = key;
            Caption = caption;
            Gold = gold;
            Picture = null;
        }
    }

    /// <summary>
    /// The design's hint row (UI Pass 01, ShopPanel): a badge per button with its caption beside it; on a menu page both are as big
    /// as a phone needs (D5). A badge is the button's picture, or its name in a round or square box when it has none. Drawn in the
    /// buttons of the device the player last pressed (D57).
    /// </summary>
    internal sealed class PromptRow
    {
        private readonly bool _isPage;
        private readonly float _height;
        private readonly bool _toTheRight;
        private readonly bool _isOverTheFight;

        internal const float PageHeight = 44f;

        private float Gap => _height * 0.3f;

        private float Spacing => _height * 0.75f;

        private float BadgeGap => _height * 0.1f;

        private static readonly Color CaptionColor = new Color(0.965f, 0.937f, 0.886f, 0.75f);

        /// <summary>How long the row was last drawn.</summary>
        internal float Width { get; private set; }

        private readonly RectTransform _root;
        private readonly Text _flash;
        private readonly List<Entry> _entries = new List<Entry>();
        private readonly HashSet<string> _labels = new HashSet<string>();

        /// <summary>Every picture is a square with a quarter of its button's size round it.</summary>
        private const float PictureSize = 128f / 96f;

        /// <summary>The sticks and shoulder buttons are drawn with small letters, so they stand larger to be read on a Steam Deck.</summary>
        private const float SmallPrint = 1.35f;

        private static readonly Dictionary<string, Sprite> Pictures = new Dictionary<string, Sprite>();

        private sealed class Entry
        {
            internal RectTransform Root;
            internal readonly List<Image> Badges = new List<Image>();
            internal Text Caption;
        }

        internal PromptRow(RectTransform parent, bool isPage = false, bool toTheRight = false, bool isOverTheFight = false)
        {
            _isPage = isPage;
            _height = isPage ? PageHeight : 36f;
            _toTheRight = toTheRight;
            _isOverTheFight = isOverTheFight;
            _root = UiBuild.Rect("Prompts", parent);
            _flash = UiBuild.Label("Flash", _root, string.Empty, 12, UiBuild.Gold,
                TextAnchor.MiddleLeft, UiBuild.Ui);
            UiBuild.StretchX(_flash.rectTransform, 0f);
            _flash.gameObject.SetActive(false);
        }

        /// <summary>Along the bottom of the parent, between two fractions of its width, inset by
        /// pixels. The row is one line, so only its bottom edge and its ends are chosen.</summary>
        internal void Place(float fromX, float toX, float left, float bottom, float right)
        {
            _root.anchorMin = new Vector2(fromX, 0f);
            _root.anchorMax = new Vector2(toX, 0f);
            _root.pivot = Vector2.zero;
            _root.offsetMin = new Vector2(left, bottom);
            _root.offsetMax = new Vector2(-right, bottom + _height);
        }

        /// <summary>The hints at the foot of a menu page, right of its buttons.</summary>
        internal static PromptRow AtFoot(RectTransform page)
        {
            var row = new PromptRow(page, isPage: true, toTheRight: true);
            row.Place(0.38f, 1f, 0f, 52f, 100f);
            return row;
        }

        internal void Show(IReadOnlyList<Prompt> prompts, InputFamily family)
        {
            _flash.gameObject.SetActive(false);
            _labels.Clear();

            float limit = _isOverTheFight ? 0f : _root.rect.width;
            float x = 0f;
            int used = 0;
            for (int i = 0; i < prompts.Count; i++)
            {
                PromptGlyph[] glyphs = prompts[i].Picture is PromptGlyph own ? new[] { own }
                    : prompts[i].Key is PromptKey key ? MachineButtons.Glyphs(family, key) : System.Array.Empty<PromptGlyph>();

                // One button, one badge. On a keyboard Escape is Back and Pause at once, and
                // "Esc Back" beside "Esc Leave" would say two things about one key; the first wins,
                // so a screen lists Back before Pause — inside a menu Escape is a Back (MenuPress).
                if (!_labels.Add(NameOf(glyphs)))
                {
                    continue;
                }

                Entry entry = EntryAt(used);
                float width = Draw(entry, glyphs, prompts[i]);
                if (used > 0 && limit > 0f && x + width > limit)
                {
                    entry.Root.gameObject.SetActive(false);
                    break;
                }

                entry.Root.anchoredPosition = new Vector2(x, 0f);
                x += width + Spacing;
                used++;
            }

            Width = x - Spacing;
            for (int i = 0; _toTheRight && i < used; i++)
            {
                _entries[i].Root.anchorMin = _entries[i].Root.anchorMax = Vector2.one;
                _entries[i].Root.anchoredPosition -= new Vector2(Width, 0f);
            }

            for (int i = used; i < _entries.Count; i++)
            {
                _entries[i].Root.gameObject.SetActive(false);
            }
        }

        /// <summary>A one-line message in place of the badges — what just happened, briefly.</summary>
        internal void ShowText(string text)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                _entries[i].Root.gameObject.SetActive(false);
            }

            _flash.gameObject.SetActive(true);
            _flash.text = text;
        }

        internal static Color ToneColor(GlyphTone tone)
        {
            switch (tone)
            {
                case GlyphTone.Green:
                    return UiBuild.PadGreen;
                case GlyphTone.Red:
                    return UiBuild.PadRed;
                case GlyphTone.Blue:
                    return UiBuild.PadBlue;
                case GlyphTone.Yellow:
                    return UiBuild.PadYellow;
                case GlyphTone.Key:
                    return UiBuild.Bone;
                default:
                    return UiBuild.Brass;
            }
        }

        /// <summary>
        /// A button written into a sentence — "X to grab" — in its badge's colour, for the front door's
        /// blocks of text and the loading screen's tip.
        /// </summary>
        internal static string Inline(InputFamily family, PromptKey key)
        {
            PromptGlyph[] glyphs = MachineButtons.Glyphs(family, key);
            return UiBuild.Tint(NameOf(glyphs), ToneColor(glyphs[0].Tone));
        }

        private static string NameOf(PromptGlyph[] glyphs) => string.Join("/", glyphs.Select(glyph => glyph.Label));

        /// <summary>A button's picture, or null when none was drawn for it.</summary>
        private static Sprite PictureOf(in PromptGlyph glyph)
        {
            if (glyph.Picture == null)
            {
                return null;
            }

            if (!Pictures.TryGetValue(glyph.Picture, out Sprite picture))
            {
                Pictures[glyph.Picture] = picture = Resources.Load<Sprite>("Buttons/" + glyph.Picture);
            }

            return picture;
        }

        private Entry EntryAt(int index)
        {
            while (_entries.Count <= index)
            {
                var entry = new Entry { Root = UiBuild.Rect($"Prompt {_entries.Count}", _root) };
                entry.Caption = UiBuild.Label("Caption", entry.Root, string.Empty, 12, CaptionColor,
                    TextAnchor.MiddleLeft, UiBuild.Ui);
                entry.Caption.horizontalOverflow = HorizontalWrapMode.Overflow;
                if (_isOverTheFight)
                {
                    UiBuild.Legible(entry.Caption);
                }

                _entries.Add(entry);
            }

            return _entries[index];
        }

        private float Draw(Entry entry, PromptGlyph[] glyphs, in Prompt prompt)
        {
            entry.Root.gameObject.SetActive(true);
            float x = 0f;
            for (int i = 0; i < Mathf.Max(glyphs.Length, entry.Badges.Count); i++)
            {
                if (i == entry.Badges.Count)
                {
                    entry.Badges.Add(UiBuild.Box("Badge", entry.Root, UiBuild.Brass));
                    UiBuild.Label("Key", entry.Badges[i].rectTransform, string.Empty, 12, UiBuild.OnBrass, TextAnchor.MiddleCenter, UiBuild.Display);
                }

                entry.Badges[i].gameObject.SetActive(i < glyphs.Length);
                if (i < glyphs.Length)
                {
                    x += (i > 0 ? BadgeGap : 0f) + DrawBadge(entry.Badges[i], glyphs[i], x + (i > 0 ? BadgeGap : 0f));
                }
            }

            entry.Caption.fontSize = _isPage ? UiBuild.MinText : 12;
            entry.Caption.text = prompt.Caption;
            entry.Caption.color = prompt.Gold ? UiBuild.Gold : _isOverTheFight ? UiBuild.Bone : CaptionColor;
            float caption = Mathf.Ceil(entry.Caption.preferredWidth);
            x += caption > 0f && glyphs.Length > 0 ? Gap : 0f;
            UiBuild.Pin(entry.Caption.rectTransform, x, 0f, caption + 2f, _height);

            float width = x + caption;
            UiBuild.Pin(entry.Root, 0f, 0f, width, _height);
            return width;
        }

        /// <summary>One button at a place in its entry. Returns how wide it is.</summary>
        private float DrawBadge(Image badge, in PromptGlyph glyph, float x)
        {
            Text name = badge.GetComponentInChildren<Text>(true);
            Sprite picture = PictureOf(glyph);
            name.gameObject.SetActive(picture == null);
            if (picture != null)
            {
                float size = _height * (glyph.Tone == GlyphTone.Brass && glyph.Label.Length > 1 ? SmallPrint : 1f);
                float margin = size * (PictureSize - 1f) * 0.5f;
                badge.sprite = picture;
                badge.type = Image.Type.Simple;
                badge.color = glyph.Tone == GlyphTone.Key ? ToneColor(glyph.Tone) : Color.white;
                UiBuild.Pin(badge.rectTransform, x - margin, (_height - size) * 0.5f - margin, size * PictureSize, size * PictureSize);
                return size;
            }

            bool round = glyph.Shape == GlyphShape.Round && glyph.Label.Length == 1;
            float width = round ? _height : Mathf.Max(_height, _height * (0.5f + 0.29f * glyph.Label.Length));
            badge.sprite = round ? UiBuild.Disc : UiBuild.RoundedSquare;
            badge.type = round ? Image.Type.Simple : Image.Type.Sliced;
            badge.pixelsPerUnitMultiplier = round ? 1f : UiBuild.RoundedSquareScale;
            badge.color = ToneColor(glyph.Tone);
            UiBuild.Pin(badge.rectTransform, x, 0f, width, _height);

            name.text = glyph.Label;
            name.fontSize = _isPage ? UiBuild.MinText : Mathf.RoundToInt(_height * (glyph.Label.Length > 2 ? 0.46f : 0.5f));
            // Passion One has no ≡; Archivo does, and a font fallback would only save it on Windows.
            // Both are null until a chest host loads them, as on the front door at first boot.
            Font keyFont = glyph.Label == "≡" ? UiBuild.Ui : UiBuild.Display;
            name.font = keyFont != null ? keyFont : UiBuild.Font;
            return width;
        }
    }
}
