using System.Collections.Generic;
using BattleBomb.Core.Combat;

namespace BattleBomb.Core.Items
{
    /// <summary>
    /// What one player wears (D34): the five gear slots plus the two worn equipment pieces.
    /// Empty slots hold the empty item. The loadout only stores and enumerates — the equip
    /// rules, level locks included, live in <see cref="Inventory"/>.
    /// </summary>
    public sealed class Loadout
    {
        public const int EquipmentSlots = 2;

        /// <summary>Every place something is worn.</summary>
        public static readonly (ItemSlot Slot, int Index)[] Places =
        {
            (ItemSlot.Helmet, 0), (ItemSlot.Chest, 0), (ItemSlot.Boots, 0), (ItemSlot.Weapon, 0), (ItemSlot.Pet, 0),
            (ItemSlot.Equipment, 0), (ItemSlot.Equipment, 1),
        };

        private ItemInstance _helmet;
        private ItemInstance _chest;
        private ItemInstance _boots;
        private ItemInstance _weapon;
        private ItemInstance _pet;
        private readonly ItemInstance[] _equipment = new ItemInstance[EquipmentSlots];

        public ItemInstance Helmet => _helmet;
        public ItemInstance Chest => _chest;
        public ItemInstance Boots => _boots;
        public ItemInstance Weapon => _weapon;
        public ItemInstance Pet => _pet;

        public ItemInstance Equipment(int index) =>
            index >= 0 && index < EquipmentSlots ? _equipment[index] : default;

        public ItemInstance Worn(ItemSlot slot, int equipmentIndex = 0)
        {
            switch (slot)
            {
                case ItemSlot.Helmet: return _helmet;
                case ItemSlot.Chest: return _chest;
                case ItemSlot.Boots: return _boots;
                case ItemSlot.Weapon: return _weapon;
                case ItemSlot.Pet: return _pet;
                case ItemSlot.Equipment: return Equipment(equipmentIndex);
                default: return default;
            }
        }

        /// <summary>Which place a piece for this slot would take: for equipment an empty one, or else the one chosen.</summary>
        public int PlaceFor(ItemSlot slot, int chosen = 0)
        {
            if (slot != ItemSlot.Equipment)
            {
                return 0;
            }

            for (int i = 0; i < EquipmentSlots; i++)
            {
                if (_equipment[i].IsEmpty)
                {
                    return i;
                }
            }

            return chosen >= 0 && chosen < EquipmentSlots ? chosen : 0;
        }

        /// <summary>Where the weakest piece in this slot is worn, or an empty place. <paramref name="definitionId"/> asks for one item only,
        /// and the answer is then -1 when it is not worn.</summary>
        public int WeakestPlace(ItemSlot slot, int definitionId = 0)
        {
            int weakest = -1;
            for (int i = 0; i < (slot == ItemSlot.Equipment ? EquipmentSlots : 1); i++)
            {
                ItemInstance worn = Worn(slot, i);
                if ((definitionId == 0 || worn.DefinitionId == definitionId)
                    && (weakest < 0 || worn.IsEmpty || (!Worn(slot, weakest).IsEmpty && worn.Quality < Worn(slot, weakest).Quality)))
                {
                    weakest = i;
                }
            }

            return weakest;
        }

        internal ItemInstance Swap(ItemSlot slot, int equipmentIndex, in ItemInstance item)
        {
            ItemInstance previous;
            switch (slot)
            {
                case ItemSlot.Helmet: previous = _helmet; _helmet = item; break;
                case ItemSlot.Chest: previous = _chest; _chest = item; break;
                case ItemSlot.Boots: previous = _boots; _boots = item; break;
                case ItemSlot.Weapon: previous = _weapon; _weapon = item; break;
                case ItemSlot.Pet: previous = _pet; _pet = item; break;
                case ItemSlot.Equipment:
                    int index = equipmentIndex >= 0 && equipmentIndex < EquipmentSlots ? equipmentIndex : 0;
                    previous = _equipment[index];
                    _equipment[index] = item;
                    break;
                default: return default;
            }

            return previous;
        }

        /// <summary>Every worn piece's stat block, for the StatSheet rebuild.</summary>
        public void CollectContributions(List<Stats.GearContribution> into)
        {
            if (!_helmet.IsEmpty) into.Add(_helmet.TotalContribution());
            if (!_chest.IsEmpty) into.Add(_chest.TotalContribution());
            if (!_boots.IsEmpty) into.Add(_boots.TotalContribution());
            if (!_weapon.IsEmpty) into.Add(_weapon.TotalContribution());
            if (!_pet.IsEmpty) into.Add(_pet.TotalContribution());
            for (int i = 0; i < EquipmentSlots; i++)
            {
                if (!_equipment[i].IsEmpty) into.Add(_equipment[i].TotalContribution());
            }
        }

        /// <summary>Whether any worn piece has this power. Two of the same are one.</summary>
        public bool Has(AffixId power)
        {
            foreach (ItemInstance piece in new[] { _helmet, _chest, _boots, _weapon, _pet, _equipment[0], _equipment[1] })
            {
                if (piece.Rolled(power, ElementId.None) > 0f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Every elemental-resistance roll across the loadout, as raw per-element reductions
        /// (D40). They cannot ride in the flat contribution block, so they travel beside it and
        /// the sheet sums and caps them.
        /// </summary>
        public void CollectElementalResistances(List<ElementalMultiplier> into)
        {
            CollectResistance(_helmet, into);
            CollectResistance(_chest, into);
            CollectResistance(_boots, into);
            CollectResistance(_weapon, into);
            CollectResistance(_pet, into);
            for (int i = 0; i < EquipmentSlots; i++)
            {
                CollectResistance(_equipment[i], into);
            }
        }

        private static void CollectResistance(in ItemInstance item, List<ElementalMultiplier> into)
        {
            for (int i = 0; i < item.AffixCount; i++)
            {
                AffixRoll affix = item.Affixes[i];
                if (affix.Id == AffixId.ElementalResistance && !affix.Element.IsNone)
                {
                    into.Add(new ElementalMultiplier(affix.Element, affix.Magnitude));
                }
            }
        }

        /// <summary>
        /// The element the worn weapon infuses into every hit (D19/D35), and how strongly its roll
        /// carries it. None when nothing is infused — the vast majority of weapons.
        /// </summary>
        public bool TryGetInfusion(out ElementId element, out float sourceScale)
        {
            for (int i = 0; i < _weapon.AffixCount; i++)
            {
                AffixRoll affix = _weapon.Affixes[i];
                if (affix.Id == AffixId.WeaponInfusion && !affix.Element.IsNone)
                {
                    element = affix.Element;
                    sourceScale = UnityEngine.Mathf.Clamp01(affix.Magnitude);
                    return true;
                }
            }

            element = ElementId.None;
            sourceScale = 0f;
            return false;
        }
    }
}
