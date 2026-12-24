using System.Linq;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.UI.Chest;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Combat
{
    /// <summary>
    /// What somebody in the world says (`design/hud-menus/speech-bubble.html`): over their head while a knight stands in their
    /// reach, and gone while anybody has their shop open. The words are the <see cref="WorldInteractable"/>'s.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpeechBubble : MonoBehaviour
    {
        private const float Width = 560f;
        private const float Line = 5f;

        [Tooltip("Where the tail points, from the speaker's feet.")]
        [SerializeField] private Vector3 _mouth = new Vector3(-0.6f, 2.1f, 0f);

        private SimulationDriver _driver;
        private RectTransform _canvas;
        private RectTransform _bubble;
        private RectTransform _body;
        private Text _text;

        /// <summary>What is being said now, or null. Public for the smoke suite.</summary>
        public string Saying => _bubble != null && _bubble.gameObject.activeSelf ? _text.text : null;

        private void OnEnable() => _driver = SimulationDriver.Find(null);

        private void LateUpdate()
        {
            WorldInteractable speaker = _driver != null ? Speaker() : null;
            Camera camera = Camera.main;
            if (speaker == null || camera == null)
            {
                if (_bubble != null)
                {
                    _bubble.gameObject.SetActive(false);
                }

                return;
            }

            if (_bubble == null)
            {
                Build();
            }

            _bubble.gameObject.SetActive(true);
            _text.text = speaker.Says;
            _body.sizeDelta = new Vector2(Width, _text.preferredHeight + 52f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvas, camera.WorldToScreenPoint(speaker.Position + _mouth), camera, out Vector2 at);
            _bubble.anchoredPosition = at;
        }

        private WorldInteractable Speaker()
        {
            foreach (WorldInteractable one in _driver.Interactables)
            {
                if (one.Says != null && !_driver.Characters.Ordered.Any(
                    knight => _driver.TryGetOpenInteractable(knight.PlayerId.Value, out WorldInteractable open) && open == one))
                {
                    return one;
                }
            }

            return null;
        }

        /// <summary>The ink is drawn whole first and the paper over it, so the body and its tail share one outline.</summary>
        private void Build()
        {
            _canvas = (RectTransform)UiBuild.MenuCanvas("Speech Canvas", transform, 50);
            _bubble = UiBuild.Rect("Bubble", _canvas);
            _bubble.sizeDelta = Vector2.zero;

            Tail(UiBuild.OnBrass, 0f);
            Image ink = UiBuild.Round("Body", _bubble, UiBuild.OnBrass, 28f);
            _body = ink.rectTransform;
            _body.anchorMin = _body.anchorMax = Vector2.zero;
            _body.pivot = new Vector2(0.84f, 0f);
            _body.anchoredPosition = new Vector2(0f, 24f);
            Image paper = UiBuild.Round("Paper", _body, UiBuild.Bone, 28f - Line);
            UiBuild.Stretch(paper.rectTransform, Line);
            Tail(UiBuild.Bone, Line);
            _text = UiBuild.Label("Text", _body, string.Empty, UiBuild.MinText, UiBuild.OnBrass, TextAnchor.MiddleCenter, UiBuild.Ui);
            UiBuild.Stretch(_text.rectTransform, 24f);
            _text.verticalOverflow = VerticalWrapMode.Overflow;
        }

        private void Tail(Color color, float inset)
        {
            RectTransform tail = UiBuild.Box("Tail", _bubble, color).rectTransform;
            tail.anchorMin = tail.anchorMax = Vector2.zero;
            tail.sizeDelta = Vector2.one * (34f - inset * 2f);
            tail.anchoredPosition = new Vector2(0f, 24f + inset * 0.6f);
            tail.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
    }
}
