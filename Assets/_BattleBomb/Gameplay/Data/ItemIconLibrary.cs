using System.Collections.Generic;
using BattleBomb.Core.Items;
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

        /// <summary>The item's icon as its quality leaves it, with no drawing when it has none yet.</summary>
        public ItemPicture For(in ItemInstance item) => For(item.DefinitionId, item.Quality);

        /// <summary>The same by its two numbers, or the weapon as it is held.</summary>
        public ItemPicture For(int definitionId, QualityRank rank, bool isHeld = false) =>
            _items.TryGetValue(definitionId, out ItemDefinition item) ? item.Picture(rank, isHeld) : default;

        /// <summary>A boss's own (D23), which stands where it drops.</summary>
        public bool IsSignature(int definitionId) => _items.TryGetValue(definitionId, out ItemDefinition item) && item.IsSignature;
    }
}
