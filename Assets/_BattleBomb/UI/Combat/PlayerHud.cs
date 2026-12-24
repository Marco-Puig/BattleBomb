using System.Collections.Generic;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.UI.Chest;
using UnityEngine;

namespace BattleBomb.UI.Combat
{
    /// <summary>
    /// A panel for each player along the top (`design/hud-menus/hud-couch.html`), each at the start of their half of the screen, so an
    /// open chest takes the place of its own player's only. This display's own player comes first. The bottom corners stay free for thumbs (D5).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerHud : MonoBehaviour
    {
        [Tooltip("Driver whose players are read. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        private readonly List<PlayerPanel> _panels = new List<PlayerPanel>();
        private Canvas _canvas;
        private RectTransform _safe;
        private Rect _area;

        private void OnEnable() => _driver = SimulationDriver.Find(_driver);

        private void LateUpdate()
        {
            if (_driver == null)
            {
                return;
            }

            if (_canvas == null)
            {
                _canvas = UiBuild.MenuCanvas("Player Canvas", transform, 40).GetComponent<Canvas>();
                _safe = UiBuild.Rect("Safe", _canvas.transform);
            }

            _canvas.enabled = !_driver.MenuPauseHeld;
            if (!_canvas.enabled)
            {
                return;
            }

            if (_area != Screen.safeArea)
            {
                _area = Screen.safeArea;
                UiBuild.Place(_safe, _area.xMin / Screen.width, _area.yMin / Screen.height, _area.xMax / Screen.width, _area.yMax / Screen.height);
            }

            IReadOnlyList<CharacterActor> knights = _driver.Characters.Ordered;
            while (_panels.Count < knights.Count)
            {
                _panels.Add(new PlayerPanel(_safe, _panels.Count));
            }

            bool isPartnerFirst = knights.Count == 2 && !_driver.Players.IsLocal(knights[0].PlayerId) && _driver.Players.IsLocal(knights[1].PlayerId);
            for (int i = 0; i < _panels.Count; i++)
            {
                CharacterActor knight = i < knights.Count ? knights[isPartnerFirst ? 1 - i : i] : null;
                bool isShown = knight != null && !(_driver.Players.IsLocal(knight.PlayerId) && _driver.TryGetOpenScreen(knight.PlayerId.Value, out _));
                _panels[i].SetShown(isShown);
                if (isShown)
                {
                    _panels[i].Show(knight, _driver);
                }
            }
        }
    }
}
