using System.Collections.Generic;
using UnityEngine;

namespace BattleBomb.Gameplay.Data
{
    /// <summary>
    /// Definition id → icon, built from the same authored catalog the driver turns into
    /// <c>ItemSpec</c>s. This exists so presentation can put a face on an item it only knows by
    /// id: an <c>ItemInstance</c> carries its <c>DefinitionId</c> everywhere, including out of a
    /// save, but it can never carry a Sprite (rule 1) — so the id is the join.
    ///
    /// A missing icon is a normal state, not an error. Most items have no art yet, and the sack
    /// draws a deliberately unfinished placeholder plate for those rather than an empty cell.
    /// </summary>
    public sealed class ItemIconLibrary
    {
        private readonly Dictionary<int, ItemDefinition> _items = new Dictionary<int, ItemDefinition>();

        /// <summary>Rebuilds from the authored catalog. The first to claim an id keeps it, as in the element catalog.</summary>
        public void Rebuild(IEnumerable<ItemDefinition> definitions)
        {
            _items.Clear();
            foreach (ItemDefinition definition in definitions ?? System.Array.Empty<ItemDefinition>())
            {
                if (definition != null)
                {
                    _items.TryAdd(definition.Id, definition);
                }
            }
        }

        /// <summary>The item's icon, or null when it has none yet.</summary>
        public Sprite For(int definitionId) => _items.TryGetValue(definitionId, out ItemDefinition item) ? item.Icon : null;

        /// <summary>The weapon as it is held, or null when it has no such drawing.</summary>
        public Sprite HeldFor(int definitionId) => _items.TryGetValue(definitionId, out ItemDefinition item) ? item.Held : null;

        /// <summary>A boss's own (D23), which stands where it drops.</summary>
        public bool IsSignature(int definitionId) => _items.TryGetValue(definitionId, out ItemDefinition item) && item.IsSignature;
    }
}
