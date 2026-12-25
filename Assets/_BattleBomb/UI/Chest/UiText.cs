using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Chest
{
    /// <summary>
    /// Text that is drawn bigger unless the player asks for the normal size, as far as its box has room: never on more lines than it has at the usual
    /// size, never cut. <see cref="Text.fontSize"/> stays the usual size, so whoever lays a screen out thinks of one size only.
    /// </summary>
    internal sealed class UiText : Text
    {
        private const float Bigger = 1.25f;

        /// <summary>The smallest a large text wants to be, on a page 1920 across.</summary>
        private const int Least = 20;

        /// <summary>From the top of a capital to the foot of a g, of the size.</summary>
        private const float LetterHeight = 0.9f;

        /// <summary>Text's own font size dirties the canvas when set, which cannot be done while it is being drawn.</summary>
        private static readonly FieldInfo Font = typeof(Text).GetField("m_FontData", BindingFlags.Instance | BindingFlags.NonPublic);

        private static bool _isLarge;

        internal static bool IsLarge
        {
            get => _isLarge;
            set
            {
                if (_isLarge == value)
                {
                    return;
                }

                _isLarge = value;
                foreach (UiText text in FindObjectsByType<UiText>())
                {
                    text.SetAllDirty();
                }
            }
        }

        /// <summary>What a text of this size wants to be now.</summary>
        internal static int Wanted(int size) => _isLarge ? Mathf.Max(Mathf.RoundToInt(size * Bigger), Least) : size;

        public override float preferredWidth => At(Wanted(fontSize), () => base.preferredWidth);

        public override float preferredHeight => At(Wanted(fontSize), () => base.preferredHeight);

        /// <summary>A single line may stand out of its box: only its letters need the room.</summary>
        protected override void OnPopulateMesh(VertexHelper toFill)
        {
            int size = _isLarge && font != null ? Fitting() : fontSize;
            bool isBigger = size > fontSize;
            At(size, () =>
            {
                var data = (FontData)Font.GetValue(this);
                VerticalWrapMode usual = data.verticalOverflow;
                data.verticalOverflow = isBigger ? VerticalWrapMode.Overflow : usual;
                base.OnPopulateMesh(toFill);
                data.verticalOverflow = usual;
                return 0f;
            });
        }

        private float At(int size, System.Func<float> run)
        {
            var data = (FontData)Font.GetValue(this);
            int usual = data.fontSize;
            data.fontSize = size;
            float result = run();
            data.fontSize = usual;
            return result;
        }

        private int Fitting()
        {
            Vector2 box = rectTransform.rect.size;
            bool isOneLine = Tall(fontSize, text, box.x) < Tall(fontSize, "A", 0f) * 1.5f;
            for (int size = Wanted(fontSize); size > fontSize; size--)
            {
                if (isOneLine ? size * LetterHeight <= box.y && (horizontalOverflow == HorizontalWrapMode.Overflow || Wide(size) <= box.x) : Tall(size, text, box.x) <= box.y)
                {
                    return size;
                }
            }

            return fontSize;
        }

        private float Tall(int size, string of, float width) =>
            At(size, () => cachedTextGeneratorForLayout.GetPreferredHeight(of, GetGenerationSettings(new Vector2(width, 0f))) / pixelsPerUnit);

        /// <summary>With a little air at its ends.</summary>
        private float Wide(int size) =>
            size * 0.3f + At(size, () => cachedTextGeneratorForLayout.GetPreferredWidth(text, GetGenerationSettings(Vector2.zero)) / pixelsPerUnit);
    }
}
