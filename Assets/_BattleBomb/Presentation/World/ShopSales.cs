using System;
using System.Collections.Generic;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using UnityEngine;

namespace BattleBomb.Presentation.World
{
    /// <summary>
    /// Tells a shop's presentation when a player at its counter buys or sells. A sale is read as
    /// that player's wallet changing while they have this shop open, which works the same for a
    /// couch seat, the host, and a guest, whose wallet arrives with its replicated bag. Two on a couch share one purse, and
    /// the sale is theirs who asked for it. One per shop:
    /// the keeper's cheer and the sale's coins both listen to it. Observes only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShopSales : MonoBehaviour
    {
        [Tooltip("Driver whose players and screens are observed. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        private readonly Dictionary<int, int> _balanceSeen = new Dictionary<int, int>();
        private readonly List<int> _changed = new List<int>();
        private WorldInteractable _shop;

        /// <summary>A player at this counter bought or sold: their id, and how far their balance moved.</summary>
        public event Action<int, int> Sold;

        public SimulationDriver Driver => _driver;

        public WorldInteractable Shop => _shop;

        private void OnEnable()
        {
            _driver = SimulationDriver.Find(_driver);

            _shop = GetComponentInParent<WorldInteractable>();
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

            _balanceSeen.Clear();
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
            if (_driver == null)
            {
                return;
            }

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
                int player = _changed[i];
                int balance = _driver.InventoryOf(player).Wallet.Balance;
                int change = balance - _balanceSeen[player];
                _balanceSeen[player] = balance;
                PlayerInventory asked = _driver.InventoryOf(_driver.LastAsked);
                if (player == _driver.LastAsked || asked == null || asked.Stash != _driver.InventoryOf(player).Stash)
                {
                    Sold?.Invoke(player, change);
                }
            }
        }
    }
}
