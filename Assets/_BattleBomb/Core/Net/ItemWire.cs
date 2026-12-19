using System;
using System.Collections.Generic;
using System.Text;
using BattleBomb.Core.Items;
using BattleBomb.Core.Saves;
using UnityEngine;

namespace BattleBomb.Core.Net
{
    /// <summary>
    /// An item on the wire, as the save already writes it (D52: identity id plus rolled values, never
    /// by name) — the save's own DTO through <c>JsonUtility</c>, so there is no second item format to
    /// keep in step. Drops are rare, so the size does not matter.
    /// </summary>
    public static class ItemWire
    {
        public static void Write(NetWriter w, in ItemInstance item)
        {
            string json = item.IsEmpty ? string.Empty : JsonUtility.ToJson(SaveMapper.ToSave(item));
            if (Encoding.UTF8.GetByteCount(json) > NetProtocol.MaxItemJsonBytes)
            {
                throw new NetFormatException($"An item of {json.Length} characters is too large to send.");
            }

            w.WriteString(json);
        }

        public static ItemInstance Read(NetReader r, IReadOnlyList<ItemSpec> catalog)
        {
            string json = r.ReadString(NetProtocol.MaxItemJsonBytes);
            if (json.Length == 0)
            {
                return default;
            }

            ItemSave save;
            try
            {
                save = JsonUtility.FromJson<ItemSave>(json);
            }
            catch (ArgumentException e)
            {
                throw new NetFormatException($"An item that is not an item: {e.Message}");
            }

            if (save == null)
            {
                throw new NetFormatException("An item that is not an item.");
            }

            return SaveMapper.ToInstance(save, catalog);
        }

        /// <summary>A stand-in that says only which item it is — all the guest needs to draw it inside an
        /// elite (<c>EnemyCard</c>). Not empty, and never grabbed: the real piece drops from the host.</summary>
        public static ItemInstance StandIn(int definitionId) => new ItemInstance(
            new ItemIdentity(definitionId, null, default), default, default, Array.Empty<AffixRoll>(), 1);
    }
}
