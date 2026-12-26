using System.Collections.Generic;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Items;
using BattleBomb.Core.Stats;
using UnityEngine;

namespace BattleBomb.UI.Items
{
    /// <summary>One line of an item read against the worn one: what it gives, and how much more or less that is.</summary>
    internal readonly struct CompareRow
    {
        internal readonly string Name;
        internal readonly float Mine;
        internal readonly float Worn;
        private readonly string _format;
        private readonly string _unit;
        private readonly bool _isLowerBetter;
        private readonly bool _isPower;

        internal CompareRow(string name, float mine, float worn, string format, string unit = "", bool isLowerBetter = false)
        {
            float scale = unit.Length > 0 ? 100f : 1f;
            Name = name;
            Mine = mine * scale;
            Worn = worn * scale;
            _format = format;
            _unit = unit;
            _isLowerBetter = isLowerBetter;
            _isPower = false;
        }

        /// <summary>Something a piece does or does not do.</summary>
        internal CompareRow(string name, bool mine, bool worn)
            : this(name, mine ? 1f : 0f, worn ? 1f : 0f, "F0") => _isPower = true;

        internal bool IsEmpty => Mine <= 0f && Worn <= 0f;

        internal bool IsSame => Mathf.Abs(Mine - Worn) < 0.005f;

        internal bool IsBetter => _isLowerBetter ? Mine < Worn : Mine > Worn;

        internal string Value => _isPower ? (Mine > 0f ? "yes" : "no") : Mine.ToString(_format) + _unit;

        internal string Change => IsSame ? "—" : _isPower ? (Mine > Worn ? "▲" : "▼") : (Mine > Worn ? "▲ +" : "▼ ") + (Mine - Worn).ToString(_format) + _unit;
    }

    /// <summary>The lines of an item against the worn one, for the chest's compare panel and a drop's card.</summary>
    internal static class ItemComparison
    {
        /// <summary>Rows every item has. What few items have (magic range, an infusion, a resistance) comes after them, and only
        /// when one of the two has it.</summary>
        internal const int Always = 12;

        internal static void Build(in ItemInstance item, in ItemInstance worn, ElementCatalog elements, List<CompareRow> rows)
        {
            rows.Clear();
            GearContribution mine = item.TotalContribution();
            GearContribution theirs = worn.IsEmpty ? default : worn.TotalContribution();
            rows.Add(new CompareRow("Damage", mine.WeaponDamage, theirs.WeaponDamage, "F0"));
            rows.Add(new CompareRow("Swing speed", mine.SwingSpeedBonus, theirs.SwingSpeedBonus, "F0", "%"));
            rows.Add(new CompareRow("Weight", mine.Weight, theirs.Weight, "F1", isLowerBetter: true));
            rows.Add(new CompareRow("Crit chance", mine.CritChance, theirs.CritChance, "F0", "%"));
            rows.Add(new CompareRow("Crit damage", mine.CritDamageBonus, theirs.CritDamageBonus, "F0", "%"));
            rows.Add(new CompareRow("Life steal", mine.LifeSteal, theirs.LifeSteal, "F0", "%"));
            rows.Add(new CompareRow("Defence", mine.Defence, theirs.Defence, "F0", "%"));
            rows.Add(new CompareRow("Max HP", mine.MaxHealthBonus, theirs.MaxHealthBonus, "F0"));
            rows.Add(new CompareRow("Max mana", mine.MaxManaBonus, theirs.MaxManaBonus, "F0"));
            rows.Add(new CompareRow("Mana regen", mine.ManaRegen, theirs.ManaRegen, "F1"));
            rows.Add(new CompareRow("Knockback", mine.KnockbackBonus, theirs.KnockbackBonus, "F0", "%"));
            rows.Add(new CompareRow("Magic damage", mine.MagicDamage, theirs.MagicDamage, "F0"));
            AddIfAny(rows, new CompareRow("Magic range", mine.MagicRange, theirs.MagicRange, "F1"));
            AddPower(rows, "Heavy bursts", AffixId.HeavyBursts, item, worn);
            AddPower(rows, "Third light shoots", AffixId.ThirdLightShoots, item, worn);
            AddPower(rows, "Kill gives mana", AffixId.KillGivesMana, item, worn);
            foreach (AffixId affix in new[] { AffixId.WeaponInfusion, AffixId.ElementalResistance })
            {
                foreach (ElementSpec element in elements.Specs)
                {
                    string name = $"{element.Name} {(affix == AffixId.WeaponInfusion ? "infusion" : "resistance")}";
                    AddIfAny(rows, new CompareRow(name, item.Rolled(affix, element.Id), worn.Rolled(affix, element.Id), "F0", "%"));
                }
            }
        }

        private static void AddPower(List<CompareRow> rows, string name, AffixId power, in ItemInstance item, in ItemInstance worn) =>
            AddIfAny(rows, new CompareRow(name, item.Rolled(power, ElementId.None) > 0f, worn.Rolled(power, ElementId.None) > 0f));

        private static void AddIfAny(List<CompareRow> rows, in CompareRow row)
        {
            if (!row.IsEmpty)
            {
                rows.Add(row);
            }
        }
    }
}
