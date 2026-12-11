using System.Collections.Generic;
using BattleBomb.Core.Feel;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using UnityEngine;

namespace BattleBomb.Presentation.World
{
    /// <summary>
    /// Keeps the barkeep alive behind his bar: he breathes, hops to greet a player who comes
    /// within reach, and bounces when a player at his counter buys or sells. A sale is read as
    /// the wallet changing while that player has this shop open, which works the same for a
    /// couch seat, the host, and a guest. Observes only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BarkeepLife : MonoBehaviour
    {
        [Tooltip("Driver whose players and screens are observed. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        [SerializeField] private float _breathDepth = 0.018f;
        [SerializeField] private float _breathSeconds = 2.8f;

        [Tooltip("Upward speed of the greeting hop: about 1.5 lifts him six hundredths of a unit.")]
        [SerializeField] private float _greetHop = 1.5f;

        [Tooltip("Upward speed of the bounce after a sale.")]
        [SerializeField] private float _saleBounce = 1.8f;

        [Tooltip("Highest he may rise: his drawing is cut off at the waist, and the cut must stay behind the bar.")]
        [SerializeField] private float _maxLift = 0.1f;

        [SerializeField] private float _stiffness = 220f;
        [SerializeField] private float _damping = 10f;

        private readonly HashSet<int> _inReach = new HashSet<int>();
        private readonly Dictionary<int, int> _balanceSeen = new Dictionary<int, int>();
        private readonly List<int> _changed = new List<int>();
        private WorldInteractable _shop;
        private Spring _lift = Spring.At(0f);
        private Vector3 _restPosition;
        private Vector3 _restScale;
        private float _breath;

        private void OnEnable()
        {
            if (_driver == null)
            {
                _driver = FindAnyObjectByType<SimulationDriver>();
            }

            _shop = GetComponentInParent<WorldInteractable>();
            _restPosition = transform.localPosition;
            _restScale = transform.localScale;
            _breath = Random.value * _breathSeconds;
            if (_driver != null)
            {
                _driver.ScreenChanged += OnScreenChanged;
            }
        }

        private void OnDisable()
        {
            if (_driver != null)
            {
                _driver.ScreenChanged -= OnScreenChanged;
            }

            _inReach.Clear();
            _balanceSeen.Clear();
            _lift = Spring.At(0f);
            transform.localPosition = _restPosition;
            transform.localScale = _restScale;
        }

        private void OnScreenChanged(int player, InteractionKind kind, bool open)
        {
            if (kind != InteractionKind.Shopkeeper)
            {
                return;
            }

            if (open && _driver.TryGetOpenInteractable(player, out WorldInteractable source) && source == _shop)
            {
                PlayerInventory inventory = _driver.InventoryOf(player);
                if (inventory != null)
                {
                    _balanceSeen[player] = inventory.Wallet.Balance;
                }
            }
            else if (!open)
            {
                _balanceSeen.Remove(player);
            }
        }

        private void LateUpdate()
        {
            if (_driver == null || _shop == null)
            {
                return;
            }

            WatchReach();
            WatchSales();

            _lift = _lift.Step(0f, _stiffness, _damping, Time.deltaTime);
            _breath = (_breath + Time.deltaTime) % _breathSeconds;
            float breath = Mathf.Sin(_breath / _breathSeconds * Mathf.PI * 2f) * _breathDepth;
            float stretch = 1f + breath + Mathf.Clamp(_lift.Velocity * 0.02f, -0.06f, 0.08f);
            transform.localScale = new Vector3(_restScale.x / Mathf.Sqrt(stretch), _restScale.y * stretch, _restScale.z);
            transform.localPosition = _restPosition + Vector3.up * Mathf.Min(_lift.Value, _maxLift);
        }

        private void WatchReach()
        {
            float radius = _shop.Radius;
            IReadOnlyList<CharacterActor> players = _driver.Characters.Ordered;
            for (int i = 0; i < players.Count; i++)
            {
                Vector3 to = players[i].Position - _shop.Position;
                to.y = 0f;
                int id = players[i].PlayerId.Value;
                if (to.sqrMagnitude <= radius * radius)
                {
                    if (_inReach.Add(id))
                    {
                        _lift = _lift.Kicked(_greetHop);
                    }
                }
                else
                {
                    _inReach.Remove(id);
                }
            }
        }

        private void WatchSales()
        {
            _changed.Clear();
            foreach (KeyValuePair<int, int> seen in _balanceSeen)
            {
                PlayerInventory inventory = _driver.InventoryOf(seen.Key);
                if (inventory != null && inventory.Wallet.Balance != seen.Value)
                {
                    _changed.Add(seen.Key);
                }
            }

            for (int i = 0; i < _changed.Count; i++)
            {
                _balanceSeen[_changed[i]] = _driver.InventoryOf(_changed[i]).Wallet.Balance;
                _lift = _lift.Kicked(_saleBounce);
            }
        }
    }
}
