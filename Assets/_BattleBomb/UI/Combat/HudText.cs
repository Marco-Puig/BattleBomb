using BattleBomb.UI.Chest;
using UnityEngine;

namespace BattleBomb.UI.Combat
{
    /// <summary>The combat readouts' text: bold, over a dark shadow.</summary>
    internal static class HudText
    {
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
    }
}
