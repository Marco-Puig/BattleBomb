using System.Collections.Generic;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Loot;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.UI.Chest;
using BattleBomb.UI.Items;
using UnityEngine;

namespace BattleBomb.UI.Combat
{
    /// <summary>
    /// The drop's item card (D30): while someone stands over a drop it shows the real thing —
    /// name in its quality colour, core stats, every affix, the level requirement — and names
    /// the grab verb. Judging worth is the player's job; grabbing is a deliberate press, so this
    /// panel is the whole decision surface. With no room in the sack it says so instead. Purely observational.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LootHud : MonoBehaviour
    {
        private readonly List<string> _lines = new List<string>();

        [Tooltip("Driver whose drops are read. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        [Tooltip("Camera used to project drop positions. Leave empty to use the main camera.")]
        [SerializeField] private Camera _camera;

        private static readonly Color Grey = new Color(0.65f, 0.65f, 0.65f);

        private GUIStyle _style;

        private void OnEnable()
        {
            _driver = SimulationDriver.Find(_driver);
            _camera = _camera != null ? _camera : Camera.main;
        }

        private void OnGUI()
        {
            if (_driver == null || _camera == null || _driver.MenuPauseHeld)
            {
                return;
            }

            IReadOnlyList<DropPickup> pickups = _driver.Pickups;
            if (pickups.Count == 0)
            {
                return;
            }

            float unit = HudText.Unit;
            HudText.Size(ref _style, Mathf.RoundToInt(UiBuild.MinText * unit));

            IReadOnlyList<CharacterActor> players = _driver.Characters.Ordered;
            DrawCapRefusals(players);

            for (int i = 0; i < pickups.Count; i++)
            {
                CharacterActor over = pickups[i] != null ? FirstOver(players, pickups[i].Position) : null;
                if (over == null)
                {
                    continue;
                }

                Vector3 screen = _camera.WorldToScreenPoint(pickups[i].Position + Vector3.up * 1.1f);
                if (screen.z <= 0f)
                {
                    continue;
                }

                var item = pickups[i].Item;
                ItemText.BuildLines(item, _lines, _driver.Elements);

                // A guest holds its own sack only (D61): its partner's is the host's.
                PlayerInventory bag = over.GetComponent<PlayerInventory>();
                bool isKnown = bag != null && (!_driver.IsReplica || _driver.Players.IsLocal(over.PlayerId));
                bool isFull = isKnown && !bag.Inventory.HasRoomFor(item);

                float lineHeight = (UiBuild.MinText + 8f) * unit;
                float width = 900f * unit;
                float x = screen.x - width * 0.5f;
                float y = Mathf.Max(0f, Screen.height - screen.y - (_lines.Count + 2) * lineHeight);
                Color name = QualityColors.For(item.Quality);
                name.a = isFull ? 0.55f : 1f;
                Line(item.DisplayName, name);
                if (isFull)
                {
                    Line($"SACK FULL  {bag.Inventory.SlotsUsed} / {bag.Inventory.Rules.Capacity}", UiBuild.Down);
                    Line("Sell or combine at the chest to make room.", UiBuild.Bone);
                    continue;
                }

                for (int line = 0; line < _lines.Count; line++)
                {
                    Line(_lines[line], new Color(0.92f, 0.92f, 0.92f));
                }

                Line($"{PromptRow.Inline(_driver.Players.FamilyOf(over.PlayerId), PromptKey.Light)} to grab", Grey);

                void Line(string text, Color color)
                {
                    HudText.DrawEdged(new Rect(x, y, width, lineHeight), text, _style, color, 2f * unit);
                    y += lineHeight;
                }
            }
        }

        /// <summary>
        /// The refused grab (D43): a red X over the player, flashed once, punishing on purpose, so it is learned the first
        /// time and never allowed to happen again. The drop's card says why.
        /// </summary>
        private void DrawCapRefusals(IReadOnlyList<CharacterActor> players)
        {
            for (int i = 0; i < players.Count; i++)
            {
                Vector3 screen = _camera.WorldToScreenPoint(players[i].Position + Vector3.up * 1.6f);
                if (screen.z > 0f && _driver.WasGrabRefused(players[i].PlayerId.Value))
                {
                    int previous = _style.fontSize;
                    _style.fontSize = previous * 3;
                    float size = previous * 4f;
                    HudText.Draw(new Rect(screen.x - size * 0.5f, Screen.height - screen.y - size, size, size), "✕", _style, UiBuild.Down);
                    _style.fontSize = previous;
                }
            }
        }

        /// <summary>The first standing player close enough to take this drop, or null.</summary>
        private static CharacterActor FirstOver(IReadOnlyList<CharacterActor> players, Vector3 position)
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].Condition.IsDown || players[i].Condition.IsSwallowed)
                {
                    continue;
                }

                Vector3 to = players[i].Position - position;
                to.y = 0f;
                if (to.sqrMagnitude <= SimulationDriver.GrabRadius * SimulationDriver.GrabRadius)
                {
                    return players[i];
                }
            }

            return null;
        }
    }
}
