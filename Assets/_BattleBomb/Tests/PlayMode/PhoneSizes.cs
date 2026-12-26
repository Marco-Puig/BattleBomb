using System;
using System.Linq;
using System.Reflection;
using BattleBomb.UI.Chest;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>D5's sizes for a menu on a phone, measured on what stands on screen: text of 30 or more that shows, all of it at Large too, and
    /// buttons 120 across with their unseen margins, none lying over another or off the page.</summary>
    internal static class PhoneSizes
    {
        private const float CapitalHeight = 0.72f;
        private static readonly Type UiText = typeof(SettingsRows).Assembly.GetType("BattleBomb.UI.Chest.UiText");

        internal static void AssertOn(string canvasName)
        {
            GameObject canvas = GameObject.Find(canvasName);
            Assert.That(canvas, Is.Not.Null, $"There is no {canvasName}.");
            SetLarge(false);
            // The last page is drawn over the others.
            Transform front = canvas.transform.Cast<Transform>().Last(each => each.gameObject.activeSelf);
            Text[] texts = front.GetComponentsInChildren<Text>().Where(each => each.enabled && each.text.Length > 0 && !each.canvasRenderer.cull).ToArray();
            int[] usual = texts.Select(text => text.cachedTextGenerator.vertexCount).ToArray();
            SetLarge(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Assert.That(texts[i].fontSize, Is.GreaterThanOrEqualTo(30), $"'{texts[i].text}' in {canvasName} is too small.");
                Assert.That(usual[i], Is.GreaterThan(0), $"'{texts[i].text}' in {canvasName} does not fit its box, so nothing of it shows.");
                Assert.That(texts[i].cachedTextGenerator.vertexCount, Is.EqualTo(usual[i]), $"Large text cuts '{texts[i].text}' in {canvasName}.");
            }

            Button[] buttons = front.GetComponentsInChildren<Button>();
            Rect page = Area(canvas.transform, (RectTransform)canvas.transform, Vector4.zero);
            for (int i = 0; i < buttons.Length; i++)
            {
                Rect area = AreaOf(canvas.transform, buttons[i]);
                Assert.That(Mathf.Min(area.width, area.height), Is.GreaterThanOrEqualTo(119.9f), $"{buttons[i].name} in {canvasName} is too small to tap.");
                Assert.That(page.Contains(area.min) && page.Contains(area.max), Is.True, $"{buttons[i].name} in {canvasName} is partly off the screen.");
                foreach (Button other in buttons.Skip(i + 1).Where(each => !each.transform.IsChildOf(buttons[i].transform)))
                {
                    Assert.That(area.Overlaps(AreaOf(canvas.transform, other)), Is.False, $"{buttons[i].name} and {other.name} in {canvasName} are under one finger.");
                }
            }
        }

        /// <summary>Valve's rule for the Steam Deck, on a page too full for D5's sizes: at Large, on 1280 across, no letter is under 9 pixels high.</summary>
        internal static void AssertReadable(string canvasName)
        {
            SetLarge(true);
            Text[] texts = GameObject.Find(canvasName).GetComponentsInChildren<Text>()
                .Where(each => each.enabled && each.text.Any(char.IsLetterOrDigit) && !each.canvasRenderer.cull).ToArray();
            Assert.That(texts, Is.Not.Empty);
            foreach (Text text in texts)
            {
                var size = (int)UiText.GetMethod("Fitting", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(text, null);
                Assert.That(size * CapitalHeight * 1280f / 1920f, Is.GreaterThanOrEqualTo(9f), $"'{text.text}' ({text.name} in {canvasName}) is too small on a Steam Deck.");
            }
        }

        private static void SetLarge(bool isLarge)
        {
            UiText.GetProperty("IsLarge", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, isLarge);
            Canvas.ForceUpdateCanvases();
        }

        private static Rect AreaOf(Transform canvas, Button button) => Area(canvas, (RectTransform)button.transform, button.image.raycastPadding);

        private static Rect Area(Transform canvas, RectTransform of, Vector4 padding)
        {
            Rect rect = of.rect;
            Vector2 min = canvas.InverseTransformPoint(of.TransformPoint(rect.min + new Vector2(padding.x, padding.y)));
            Vector2 max = canvas.InverseTransformPoint(of.TransformPoint(rect.max - new Vector2(padding.z, padding.w)));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
