using System.Collections.Generic;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Loot;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.UI.Chest;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Combat
{
    /// <summary>
    /// A drop's card (D30): over the drop a player's Light would take now, read against what that
    /// player wears. Two players over drops have a card each, side by side, and none covers the ring over a fallen friend. A refused grab (D43) flashes a red X over the player,
    /// punishing on purpose, so it is learned the first time; the card says why.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LootHud : MonoBehaviour
    {
        private sealed class Seat
        {
            internal LootCard Card;
            internal GameObject Cross;
        }

        private readonly Dictionary<int, Seat> _seats = new Dictionary<int, Seat>();

        [Tooltip("Driver whose drops are read. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        /// <summary>Clear of the player panels.</summary>
        private const float FromTop = 172f;

        private const float Gap = 16f;

        private RectTransform _canvas;

        private void OnEnable() => _driver = SimulationDriver.Find(_driver);

        private void LateUpdate()
        {
            Camera camera = Camera.main;
            if (_driver == null || camera == null)
            {
                return;
            }

            _canvas = _canvas != null ? _canvas : (RectTransform)UiBuild.MenuCanvas("Loot Canvas", transform, 60);
            foreach (KeyValuePair<int, Seat> one in _seats)
            {
                if (_driver.Characters.ById(one.Key) == null)
                {
                    one.Value.Cross.SetActive(false);
                    one.Value.Card.Root.gameObject.SetActive(false);
                }
            }

            LootCard first = null;
            CharacterActor firstKnight = null;
            IReadOnlyList<CharacterActor> knights = _driver.Characters.Ordered;
            for (int i = 0; i < knights.Count; i++)
            {
                CharacterActor knight = knights[i];
                Seat seat = SeatOf(knight.PlayerId.Value);
                seat.Cross.SetActive(!_driver.MenuPauseHeld && _driver.WasGrabRefused(knight.PlayerId.Value));
                ((RectTransform)seat.Cross.transform).anchoredPosition = HudPrompt.Over(_canvas, camera, knight.Position + Vector3.up * 1.2f);

                bool canTake = !_driver.MenuPauseHeld && _driver.Players.IsLocal(knight.PlayerId) && !knight.Condition.IsDown && !knight.Condition.IsSwallowed
                    && !_driver.TryGetOpenScreen(knight.PlayerId.Value, out _);
                DropPickup drop = canTake ? _driver.GrabTargetOf(knight) : null;
                seat.Card.Show(drop, knight, _driver);
                if (drop == null)
                {
                    continue;
                }

                seat.Card.Root.anchoredPosition = HudPrompt.Over(_canvas, camera, drop.Position + Vector3.up * 2.9f);
                if (CoversARing(seat.Card.Root, knights, camera))
                {
                    seat.Card.Root.gameObject.SetActive(false);
                    continue;
                }

                if (first != null)
                {
                    bool isLeft = knight.Position.x < firstKnight.Position.x;
                    RectTransform left = isLeft ? seat.Card.Root : first.Root;
                    RectTransform right = isLeft ? first.Root : seat.Card.Root;
                    HudPrompt.Part(left, right, Gap);
                    float between = (left.sizeDelta.x + right.sizeDelta.x) * 0.5f + Gap;
                    Keep(right, left.sizeDelta.x + Gap);
                    Keep(left, 0f, right.anchoredPosition.x - between);
                }
                else
                {
                    Keep(seat.Card.Root);
                }

                first = seat.Card;
                firstKnight = knight;
            }
        }

        private bool CoversARing(RectTransform card, IReadOnlyList<CharacterActor> knights, Camera camera)
        {
            for (int i = 0; i < knights.Count; i++)
            {
                if (knights[i].Condition.IsDown && Mathf.Abs(HudPrompt.Over(_canvas, camera, knights[i].Position).x - card.anchoredPosition.x) < (card.sizeDelta.x + ReviveMarker.Size) * 0.5f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whole on the screen, wherever the drop lies, with room for a second card on its left, or left of one.</summary>
        private void Keep(RectTransform card, float roomOnLeft = 0f, float atMost = float.MaxValue)
        {
            Vector2 page = _canvas.rect.size * 0.5f;
            Vector2 at = card.anchoredPosition;
            float side = page.x - card.sizeDelta.x * 0.5f - 12f;
            card.anchoredPosition = new Vector2(Mathf.Min(Mathf.Clamp(at.x, roomOnLeft - side, side), atMost), Mathf.Min(at.y, page.y - card.sizeDelta.y - FromTop));
        }

        private Seat SeatOf(int id)
        {
            if (!_seats.TryGetValue(id, out Seat seat))
            {
                _seats[id] = seat = new Seat { Card = new LootCard(_canvas), Cross = UiBuild.Rect("Refused", _canvas).gameObject };
                foreach (float width in new[] { 40f, 24f })
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Image bar = UiBuild.Round("Bar", seat.Cross.transform, width > 30f ? UiBuild.Well : UiBuild.Down, 12f);
                        bar.rectTransform.anchorMin = bar.rectTransform.anchorMax = Vector2.one * 0.5f;
                        bar.rectTransform.sizeDelta = new Vector2(120f + width, width);
                        bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f * side);
                    }
                }
            }

            return seat;
        }
    }
}
