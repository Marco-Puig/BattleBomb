using System.Collections.Generic;
using BattleBomb.Core.Combat;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.UI.Chest;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Combat
{
    /// <summary>
    /// The downed player's heart and WIPED OUT (D25/D31). See <see cref="ReviveMarker"/>. A friend who is off the picture has an
    /// arrow at its edge in their colour, with the heart beside it if they are down.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ReviveHud : MonoBehaviour
    {
        [Tooltip("Driver whose players are read. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        /// <summary>From the edge of the page to the middle of an arrow, and from there to the middle of a heart.</summary>
        private const float ArrowInset = 60f;
        private const float HeartBeside = 140f;

        private readonly Dictionary<int, ReviveMarker> _markers = new Dictionary<int, ReviveMarker>();
        private readonly Dictionary<int, Image> _arrows = new Dictionary<int, Image>();
        private RectTransform _canvas;
        private StageRunner _runner;
        private GameObject _wiped;
        private Text _wipedLine;

        private void OnEnable() => _driver = SimulationDriver.Find(_driver);

        private void LateUpdate()
        {
            Camera camera = Camera.main;
            if (_driver == null || camera == null)
            {
                return;
            }

            _canvas = _canvas != null ? _canvas : (RectTransform)UiBuild.MenuCanvas("Revive Canvas", transform, 65);
            IReadOnlyList<CharacterActor> knights = _driver.Characters.Ordered;
            for (int i = 0; i < knights.Count; i++)
            {
                Vector2 at = HudPrompt.Over(_canvas, camera, knights[i].Position + Vector3.up * 2f);
                float edge = _canvas.rect.width * 0.5f;
                bool isOff = knights.Count > 1 && Mathf.Abs(at.x) > edge;
                ShowArrow(i, knights[i], isOff && !_driver.MenuPauseHeld, new Vector2(Mathf.Sign(at.x) * (edge - ArrowInset), at.y));
                bool isInside = knights[i].Condition.IsSwallowed;
                bool isShown = (knights[i].Condition.IsDown || isInside) && !_driver.MenuPauseHeld;
                if (!_markers.TryGetValue(i, out ReviveMarker marker))
                {
                    if (!isShown)
                    {
                        continue;
                    }

                    _markers[i] = marker = new ReviveMarker(_canvas);
                }

                marker.Root.gameObject.SetActive(isShown);
                if (!isShown)
                {
                    continue;
                }

                marker.Root.anchoredPosition = isOff ? new Vector2(Mathf.Sign(at.x) * (edge - ArrowInset - HeartBeside), at.y) : at;
                if (isInside)
                {
                    marker.ShowInside(knights[i].Condition.Inside.Fraction, _driver.Players.FamilyOf(knights[i].PlayerId));
                }
                else
                {
                    CharacterActor helper = _driver.CanRise(knights[i]) ? knights[i] : HelperOf(knights, i);
                    marker.ShowDown(helper, helper != null && !isOff && _driver.Players.IsLocal(helper.PlayerId), _driver);
                }
            }

            foreach (KeyValuePair<int, ReviveMarker> one in _markers)
            {
                one.Value.Root.gameObject.SetActive(one.Key < knights.Count && one.Value.Root.gameObject.activeSelf);
            }

            foreach (KeyValuePair<int, Image> one in _arrows)
            {
                one.Value.gameObject.SetActive(one.Key < knights.Count && one.Value.gameObject.activeSelf);
            }

            ShowWiped(_driver.AttemptEnding && !_driver.MenuPauseHeld);
        }

        private void ShowArrow(int seat, CharacterActor knight, bool isShown, Vector2 at)
        {
            if (!_arrows.TryGetValue(seat, out Image arrow))
            {
                if (!isShown)
                {
                    return;
                }

                arrow = _arrows[seat] = UiBuild.Box("Friend", _canvas, UiBuild.Well);
                UiBuild.Box("Colour", arrow.transform, Color.white);
                foreach (Image part in arrow.GetComponentsInChildren<Image>())
                {
                    part.sprite = UiBuild.Arrow;
                    part.rectTransform.anchorMin = part.rectTransform.anchorMax = Vector2.one * 0.5f;
                    part.rectTransform.sizeDelta = Vector2.one * (part == arrow ? 104f : 76f);
                }
            }

            arrow.gameObject.SetActive(isShown);
            if (isShown)
            {
                arrow.rectTransform.anchoredPosition = at;
                arrow.rectTransform.localScale = new Vector3(Mathf.Sign(at.x), 1f, 1f);
                arrow.transform.GetChild(0).GetComponent<Image>().color =
                    knight.Definition != null && knight.Definition.Magic != null ? knight.Definition.Magic.Color : UiBuild.Gold;
            }
        }

        private void ShowWiped(bool isShown)
        {
            if (_wiped == null)
            {
                if (!isShown)
                {
                    return;
                }

                Image board = UiBuild.Framed("Wiped", _canvas, UiBuild.BoardDeep, UiBuild.Down, 24f, 4f);
                _wiped = board.gameObject;
                board.rectTransform.anchorMin = board.rectTransform.anchorMax = Vector2.one * 0.5f;
                board.rectTransform.sizeDelta = new Vector2(1000f, 250f);
                board.rectTransform.anchoredPosition = new Vector2(0f, 80f);
                UiBuild.Label("Title", board.transform, "WIPED OUT", 130, UiBuild.Down, TextAnchor.MiddleCenter, UiBuild.Display).At(0f, 26f, 1000f, 130f);
                _wipedLine = UiBuild.Label("Line", board.transform, string.Empty, 36, UiBuild.Bone, TextAnchor.MiddleCenter, UiBuild.Ui)
                    .At(0f, 172f, 1000f, 44f);
                _runner = FindAnyObjectByType<StageRunner>();
            }

            if (isShown)
            {
                _wipedLine.text = _runner != null && _runner.WakesAtChest
                    ? "Back to the chest. Everything you grabbed is kept."
                    : "Back to the start. Everything you grabbed is kept.";
            }

            _wiped.SetActive(isShown);
            _wiped.transform.SetAsLastSibling();
        }

        /// <summary>Whoever is reviving this player, or else could: the first still standing.</summary>
        private static CharacterActor HelperOf(IReadOnlyList<CharacterActor> knights, int down)
        {
            CharacterActor standing = null;
            for (int i = 0; i < knights.Count; i++)
            {
                if (knights[i].Revive.IsActive && knights[i].Revive.TargetIndex == down)
                {
                    return knights[i];
                }

                standing = standing == null && i != down && !knights[i].Condition.IsDown ? knights[i] : standing;
            }

            return standing;
        }
    }
}
