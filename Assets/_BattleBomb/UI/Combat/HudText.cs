using BattleBomb.UI.Chest;
using UnityEngine;

namespace BattleBomb.UI.Combat
{
    /// <summary>The combat readouts' text: bold, over a dark shadow.</summary>
    internal static class HudText
    {
        /// <summary>Screen pixels in one pixel of a page 1080 tall, for text that is as big on a phone as on a desk (D5).</summary>
        internal static float Unit => Screen.height / 1080f;

        /// <summary>Sets the size, making the style on first use: a GUI skin exists only while drawing.</summary>
        internal static void Size(ref GUIStyle style, int size, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = anchor, richText = true };
            }

            style.fontSize = Mathf.Max(8, size);
        }

        internal static void Draw(Rect rect, string text, GUIStyle style, Color color, float drop = 1f, float shade = 0.8f)
        {
            style.normal.textColor = new Color(0f, 0f, 0f, shade);
            GUI.Label(new Rect(rect.x + drop, rect.y + drop, rect.width, rect.height), PromptRow.Plain(text), style);
            style.normal.textColor = color;
            GUI.Label(rect, text, style);
        }

        /// <summary>The text in a dark edge of its own all round, for numbers over anything.</summary>
        internal static void DrawEdged(Rect rect, string text, GUIStyle style, Color color, float edge)
        {
            // Eight on top of each other are as faint as the text they fade with.
            style.normal.textColor = new Color(0.1f, 0.1f, 0.09f, 1f - Mathf.Pow(1f - color.a, 0.125f));
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                GUI.Label(new Rect(rect.x + Mathf.Cos(angle) * edge, rect.y + Mathf.Sin(angle) * edge, rect.width, rect.height), text, style);
            }

            style.normal.textColor = color;
            GUI.Label(rect, text, style);
        }
    }
}
