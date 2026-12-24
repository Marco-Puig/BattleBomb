using BattleBomb.Core.Combat;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.UI.Chest;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Combat
{
    /// <summary>
    /// What stands over a downed player: a heart in a ring. The ring fills as they are revived, and the heart is at its biggest exactly
    /// when a press earns the most (D31), read off the clock the simulation prices with. A press on the beat throws rays; a rushed one
    /// only greys the ring. A player inside an enemy has their own button in the ring, which fills as they struggle out.
    /// </summary>
    internal sealed class ReviveMarker
    {
        private const float Size = 150f;
        private const float FlashSeconds = 0.35f;

        /// <summary>From this much of a perfect press on, it was on the beat.</summary>
        private const float GoodPress = 0.5f;

        private readonly CanvasGroup _ring;
        private readonly Image _arc;
        private readonly Transform _heart;
        private readonly GameObject _rays;
        private readonly GameObject _tag;
        private readonly HudPrompt _struggle;
        private readonly Image _board;
        private readonly HudPrompt _ask;

        private float _progress;
        private float _flashUntil;
        private bool _isGood;

        internal ReviveMarker(Transform parent)
        {
            Root = UiBuild.Rect("Down", parent);
            Root.sizeDelta = Vector2.zero;

            _ring = UiBuild.Rect("Ring", Root).gameObject.AddComponent<CanvasGroup>();
            var ring = (RectTransform)_ring.transform;
            ring.sizeDelta = Vector2.one * Size;
            ring.anchoredPosition = new Vector2(0f, Size * 0.5f);
            _rays = UiBuild.Rect("Rays", ring).gameObject;
            for (int i = 0; i < 8; i++)
            {
                RectTransform ray = UiBuild.Round("Ray", _rays.transform, UiBuild.Gold, 4f).rectTransform;
                ray.anchorMin = ray.anchorMax = Vector2.one * 0.5f;
                ray.sizeDelta = new Vector2(9f, 24f);
                ray.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
                ray.anchoredPosition = ray.localRotation * new Vector3(0f, Size * 0.62f);
            }

            Disc("Well", ring, UiBuild.Well, 0f);
            _arc = Disc("Progress", ring, UiBuild.Gold, 3f);
            _arc.type = Image.Type.Filled;
            _arc.fillMethod = Image.FillMethod.Radial360;
            _arc.fillOrigin = (int)Image.Origin360.Top;
            Disc("Face", ring, UiBuild.BoardDeep, 16f);

            _heart = UiBuild.Rect("Heart", ring);
            foreach (float size in new[] { 84f, 70f })
            {
                Image heart = UiBuild.Box("Shape", _heart, size > 80f ? UiBuild.Well : UiBuild.Down);
                heart.sprite = UiBuild.Heart;
                heart.rectTransform.anchorMin = heart.rectTransform.anchorMax = Vector2.one * 0.5f;
                heart.rectTransform.sizeDelta = Vector2.one * size;
            }

            _struggle = new HudPrompt(ring);
            _struggle.Place.anchoredPosition = new Vector2(0f, PromptRow.PageHeight * -0.8f);
            _struggle.Place.localScale = Vector3.one * 1.6f;

            Image tag = UiBuild.Round("Tag", Root, UiBuild.Down, 12f);
            _tag = tag.gameObject;
            Under(tag.rectTransform, 116f);
            UiBuild.Caps("Text", tag.transform, "DOWN", UiBuild.OnBrass, TextAnchor.MiddleCenter);

            _board = UiBuild.Framed("Ask", Root, UiBuild.Board, UiBuild.Brass, 20f, 3f);
            _ask = new HudPrompt(_board.transform);
            _ask.Place.anchorMin = _ask.Place.anchorMax = new Vector2(0.5f, 0f);
            _ask.Place.anchoredPosition = new Vector2(0f, 8f);
        }

        internal RectTransform Root { get; }

        internal void ShowInside(float freed, InputFamily family)
        {
            Set(isInside: true, canHelp: false, isWaiting: false);
            _struggle.Show(PromptKey.Light, family);
            _arc.fillAmount = freed;
            _arc.color = UiBuild.Gold;
            _progress = 0f;
        }

        /// <summary>The helper is whoever revives or could, or null when nobody is left to.</summary>
        internal void ShowDown(CharacterActor helper, bool isHelperHere, SimulationDriver driver)
        {
            bool isHelped = helper != null && helper.Revive.IsActive;
            Set(isInside: false, isHelperHere, isWaiting: !isHelped);
            if (isHelperHere)
            {
                _ask.Show(PromptKey.Light, driver.Players.FamilyOf(helper.PlayerId), "On the beat");
                Under(_board.rectTransform, _ask.Place.sizeDelta.x + 44f, 60f);
            }

            float now = isHelped ? helper.Revive.Progress : 0f;
            float earned = now - _progress;
            if (_progress > 0f && earned > ReviveChannel.SloppyPumpProgress * 0.9f)
            {
                _isGood = Mathf.InverseLerp(ReviveChannel.SloppyPumpProgress, ReviveChannel.PerfectPumpProgress, earned) > GoodPress;
                _flashUntil = Time.time + FlashSeconds;
            }

            _progress = now;
            bool isFlashing = isHelped && Time.time < _flashUntil;
            _rays.SetActive(isFlashing && _isGood);
            _arc.fillAmount = isHelped ? helper.ReviveProgress : 0f;
            _arc.color = isFlashing && !_isGood ? UiBuild.InkDim : UiBuild.Gold;
            float beat = isHelped ? ReviveChannel.PressAccuracy(helper.Revive.StepsElapsed, helper.ReviveBeatSteps) : 0f;
            _heart.localScale = Vector3.one * (0.8f + 0.45f * beat);
        }

        private void Set(bool isInside, bool canHelp, bool isWaiting)
        {
            _heart.gameObject.SetActive(!isInside);
            _struggle.Place.gameObject.SetActive(isInside);
            _tag.SetActive(!isInside && !canHelp);
            _board.gameObject.SetActive(canHelp);
            _rays.SetActive(false);
            _ring.alpha = isWaiting ? 0.7f : 1f;
        }

        private static void Under(RectTransform rect, float width, float height = 44f)
        {
            rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(0f, -8f);
        }

        private static Image Disc(string name, Transform parent, Color color, float inset)
        {
            Image disc = UiBuild.Box(name, parent, color);
            disc.sprite = UiBuild.Disc;
            UiBuild.Stretch(disc.rectTransform, inset);
            return disc;
        }
    }
}
