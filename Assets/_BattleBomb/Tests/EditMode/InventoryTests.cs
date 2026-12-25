using System;
using System.Linq;
using System.Collections.Generic;
using BattleBomb.Core.Items;
using BattleBomb.Core.Stats;
using NUnit.Framework;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>
    /// The whole task-43 inventory surface, pinned: stacking, the equip flow with D36's level
    /// lock, the prestige force-return, D30's auto-equip semantics, and the quick-use slot with
    /// its cooldown (D37). This is the piece 2019 never finished â€” its scope is these tests.
    /// </summary>
    public sealed class InventoryTests
    {
        private const int PotionId = 100;
        private const int QuickCooldown = 180;

        private static ItemInstance Gear(
            int id, ItemSlot slot, QualityRank quality = QualityRank.Rusty, int requiredLevel = 1)
        {
            return new ItemInstance(
                new ItemIdentity(id, ItemNaming.Compose(quality, "Test Piece"), slot),
                quality, new GearContribution(defence: 0.05f), Array.Empty<AffixRoll>(),
                requiredLevel, new ItemInvestment(capacity: 2));
        }

        private static ItemInstance Potion(QualityRank quality = QualityRank.Rusty, float heal = 0.35f) => new ItemInstance(
            new ItemIdentity(PotionId, ItemNaming.Compose(quality, ItemSlot.Consumable, "Health"), ItemSlot.Consumable),
            quality, GearContribution.Zero, Array.Empty<AffixRoll>(),
            requiredLevel: 1, consumable: new RestorePayload(RestoreKind.Health, heal));

        [Test]
        public void Consumables_stack_and_gear_lists_separately()
        {
            var inventory = new Inventory();
            inventory.Add(Potion(), 1);
            inventory.Add(Potion(), 1);
            inventory.Add(Gear(1, ItemSlot.Helmet), 1);
            inventory.Add(Gear(2, ItemSlot.Helmet), 1);

            Assert.That(inventory.Items.Count, Is.EqualTo(3), "one potion stack, two helmets");
            Assert.That(inventory.Items[0].Count, Is.EqualTo(2));
        }

        [Test]
        public void Equipping_moves_bag_to_loadout_and_displaces_back()
        {
            var inventory = new Inventory();
            inventory.Add(Gear(1, ItemSlot.Helmet), 1);

            Assert.That(inventory.TryEquip(0, currentLevel: 1), Is.True);
            Assert.That(inventory.Items, Is.Empty);
            Assert.That(inventory.Loadout.Helmet.DefinitionId, Is.EqualTo(1));

            inventory.Add(Gear(2, ItemSlot.Helmet, QualityRank.Shiny), 1);
            Assert.That(inventory.TryEquip(0, 1), Is.True);
            Assert.That(inventory.Loadout.Helmet.DefinitionId, Is.EqualTo(2));
            Assert.That(inventory.Items[0].Item.DefinitionId, Is.EqualTo(1), "the old helmet came back");
        }

        [Test]
        public void The_level_lock_blocks_and_unblocks()
        {
            var inventory = new Inventory();
            inventory.Add(Gear(1, ItemSlot.Weapon, QualityRank.Godly, requiredLevel: 40), 1);

            Assert.That(inventory.TryEquip(0, currentLevel: 10), Is.False, "the D36 lock holds");
            Assert.That(inventory.Loadout.Weapon.IsEmpty, Is.True);
            Assert.That(inventory.TryEquip(0, currentLevel: 40), Is.True);
        }

        [Test]
        public void Consumables_never_equip()
        {
            var inventory = new Inventory();
            inventory.Add(Potion(), 1);

            Assert.That(inventory.TryEquip(0, 99), Is.False);
        }

        [Test]
        public void Equipment_occupies_two_addressable_slots()
        {
            var inventory = new Inventory();
            inventory.Add(Gear(1, ItemSlot.Equipment), 1);
            inventory.Add(Gear(2, ItemSlot.Equipment), 1);
            inventory.Add(Gear(3, ItemSlot.Equipment), 1);

            Assert.That(inventory.TryEquip(0, 1), Is.True);
            Assert.That(inventory.TryEquip(0, 1), Is.True, "An empty place goes first.");
            Assert.That(inventory.Loadout.Equipment(0).DefinitionId, Is.EqualTo(1));
            Assert.That(inventory.Loadout.Equipment(1).DefinitionId, Is.EqualTo(2));

            Assert.That(inventory.TryEquip(0, 1, equipmentIndex: 1), Is.True);
            Assert.That(inventory.Loadout.Equipment(1).DefinitionId, Is.EqualTo(3));
            Assert.That(inventory.Items[0].Item.DefinitionId, Is.EqualTo(2));
        }

        [Test]
        public void Auto_equip_fills_a_slot_or_betters_the_same_item_and_respects_the_lock()
        {
            var inventory = new Inventory { AutoEquip = true };

            Assert.That(inventory.Add(Gear(1, ItemSlot.Helmet, QualityRank.Torn), 10).Equipped, Is.True,
                "an empty slot fills");
            Assert.That(inventory.Add(Gear(1, ItemSlot.Helmet, QualityRank.Rusty), 10).Equipped, Is.False,
                "a downgrade stays in the bag — Rusty sits below Torn");
            Assert.That(inventory.Loadout.Helmet.Quality, Is.EqualTo(QualityRank.Torn));

            Assert.That(inventory.Add(Gear(3, ItemSlot.Helmet, QualityRank.Godly), 10).Equipped, Is.False, "It swapped a chosen piece for another item.");
            Assert.That(inventory.Add(Gear(1, ItemSlot.Helmet, QualityRank.Shiny), 10).Equipped, Is.True,
                "a strictly better rank replaces");
            Assert.That(inventory.Loadout.Helmet.Quality, Is.EqualTo(QualityRank.Shiny));

            Assert.That(inventory.Add(Gear(1, ItemSlot.Helmet, QualityRank.Godly, requiredLevel: 40), 10).Equipped,
                Is.False, "over-level gear never auto-equips");

            Assert.That((inventory.Add(Gear(5, ItemSlot.Equipment, QualityRank.Shiny), 10).Equipped, inventory.Add(Gear(6, ItemSlot.Equipment, QualityRank.Torn), 10).Equipped),
                Is.EqualTo((true, true)), "The second place stayed empty.");
            Assert.That(inventory.Loadout.WeakestPlace(ItemSlot.Equipment), Is.EqualTo(1), "The loot card compares with the better of the two.");
            Assert.That(inventory.Add(Gear(6, ItemSlot.Equipment, QualityRank.Clean), 10).Equipped, Is.True);
            Assert.That((inventory.Loadout.Equipment(0).DefinitionId, inventory.Loadout.Equipment(1).Quality), Is.EqualTo((5, QualityRank.Clean)));
        }

        [Test]
        public void Off_by_default_everything_lands_in_the_bag()
        {
            var inventory = new Inventory();

            Assert.That(inventory.Add(Gear(1, ItemSlot.Helmet, QualityRank.Godly), 99).Equipped, Is.False);
            Assert.That(inventory.Loadout.Helmet.IsEmpty, Is.True, "D30: inventory by default");
        }

        [Test]
        public void A_prestige_keeps_the_pieces_chosen_and_that_knight_alone_leaves_the_rest()
        {
            var sack = new Sack();
            var knight = new Inventory(sack);
            var partner = new Inventory(sack);
            knight.Add(Gear(1, ItemSlot.Helmet, requiredLevel: 40), 1);
            knight.Add(Gear(2, ItemSlot.Weapon, requiredLevel: 1), 1);
            partner.Add(Gear(3, ItemSlot.Chest), 1);
            knight.TryEquip(0, 99);
            knight.TryEquip(0, 99);
            partner.TryEquip(0, 99);
            knight.Add(Gear(4, ItemSlot.Boots, requiredLevel: 9), 1);
            knight.Add(Gear(5, ItemSlot.Pet), 1);
            knight.Add(Potion(), 1);

            var choices = new System.Collections.Generic.List<KeepPlace>();
            knight.KeepChoices(choices);
            Assert.That(choices.Select(place => knight.At(place).DefinitionId), Is.EqualTo(new[] { 1, 2, 4, 5 }), "A potion was offered, or a piece was not.");
            Assert.That(knight.TryLeaveBehindAllBut(new[] { choices[0], choices[0] }), Is.False, "One piece was kept twice.");
            Assert.That(knight.TryLeaveBehindAllBut(new[] { choices[0], new KeepPlace(KeepFrom.Sack, 2) }), Is.False, "A potion was kept.");
            Assert.That((knight.Loadout.Helmet.IsEmpty, sack.Items.Count, sack.Age), Is.EqualTo((false, 3, 0)), "A refusal changed something.");

            Assert.That(knight.TryLeaveBehindAllBut(choices.Where(place => knight.At(place).DefinitionId is 1 or 4).ToArray()), Is.True);
            Assert.That(knight.Kept.Select(item => item.DefinitionId), Is.EqualTo(new[] { 1, 4 }));
            Assert.That(sack.Items.Select(stack => stack.Item.DefinitionId), Is.EqualTo(new[] { 5, PotionId, 2 }), "Something vanished, or was kept twice.");
            Assert.That(Loadout.Places.All(place => knight.Loadout.Worn(place.Slot, place.Index).IsEmpty), Is.True);

            Assert.That((knight.TryEquip(0, 99), partner.TryEquip(0, 99)), Is.EqualTo((false, true)), "What one knight leaves, only that knight cannot wear.");
            partner.Unequip(ItemSlot.Chest);
            Assert.That(knight.TryEquip(sack.Items.Count - 1, 99), Is.False, "What a partner wore at the time came back through them.");

            Assert.That((knight.TryTakeKept(1, 8), knight.TryTakeKept(1, 9)), Is.EqualTo((false, true)), "A kept piece waits for its level, and no longer.");
            Assert.That((knight.Loadout.Boots.DefinitionId, knight.Kept.Count), Is.EqualTo((4, 1)));
            Assert.That(knight.Unequip(ItemSlot.Boots) && knight.TryEquip(sack.Items.Count - 1, 9), Is.True, "What came out of the chest cannot be worn again.");

            knight.Add(Gear(2, ItemSlot.Weapon), 1);
            int old = sack.Items.ToList().FindIndex(stack => stack.Item.DefinitionId == 2);
            Assert.That(knight.TryEquip(sack.Items.Count - 1, 1), Is.True, "What was found afterwards cannot be worn.");
            knight.Unequip(ItemSlot.Weapon);
            Assert.That(knight.IsLeftBehind(sack.Items[old].Item), Is.True);

            knight.KeepChoices(choices);
            Assert.That(choices.Select(place => (place.From, knight.At(place).DefinitionId)),
                Is.EqualTo(new[] { (KeepFrom.Chest, 1), (KeepFrom.Worn, 4), (KeepFrom.Sack, 2) }), "What was left behind may not be kept the next time.");
            Assert.That(knight.TryLeaveBehindAllBut(new[] { choices[1] }), Is.True);
            Assert.That((knight.Kept.Single().DefinitionId, sack.Items.Any(stack => stack.Item.DefinitionId == 1)), Is.EqualTo((4, true)), "A piece in the chest that is not kept again goes to the sack.");

            // Kept by one knight, taken out, and handed to one who prestiged before them, and after.
            Assert.That(knight.TryTakeKept(0, 9) && knight.Unequip(ItemSlot.Boots) && partner.TryEquip(sack.Items.Count - 1, 9) && partner.Unequip(ItemSlot.Boots), Is.True);
            Assert.That(partner.TryLeaveBehindAllBut(new KeepPlace[0]), Is.True);
            old = sack.Items.ToList().FindIndex(stack => stack.Item.DefinitionId == 4);
            Assert.That((partner.TryEquip(old, 9), knight.TryEquip(old, 9)), Is.EqualTo((false, true)));
        }

        [Test]
        public void The_quick_slot_drinks_cools_down_and_exhausts()
        {
            var inventory = new Inventory();
            inventory.Add(Potion(), 1);
            inventory.Add(Potion(), 1);

            Assert.That(inventory.QuickConsumableId, Is.EqualTo(PotionId), "A potion picked up is not ready to drink.");

            QuickUseResult first = inventory.UseQuickSlot(QuickCooldown);
            Assert.That(first.Used, Is.True);
            Assert.That(first.RestoreFraction, Is.EqualTo(0.35f));
            Assert.That(inventory.Items[0].Count, Is.EqualTo(1));

            Assert.That(inventory.UseQuickSlot(QuickCooldown).Used, Is.False, "the cooldown gates");

            for (int i = 0; i < QuickCooldown; i++)
            {
                inventory.Step();
            }

            QuickUseResult second = inventory.UseQuickSlot(QuickCooldown);
            Assert.That(second.Used, Is.True);
            Assert.That(inventory.Items, Is.Empty, "the stack is gone");
            Assert.That(inventory.QuickKind, Is.EqualTo(QuickSlotKind.Empty), "exhaustion clears the slot");

            inventory.Add(Potion(), 1);
            Assert.That(inventory.QuickKind, Is.EqualTo(QuickSlotKind.Consumable), "The next one found does not fill it again.");
        }

        [TestCase(false, PotionId)]
        [TestCase(true, 101)]
        public void A_health_potion_takes_the_slot_from_a_mana_potion_nobody_chose(bool isChosen, int inTheSlot)
        {
            var inventory = new Inventory();
            inventory.Add(new ItemInstance(new ItemIdentity(101, "Mana", ItemSlot.Consumable), QualityRank.Rusty, GearContribution.Zero, new AffixRoll[0], 1, consumable: new RestorePayload(RestoreKind.Mana, 0.35f)), 1);
            if (isChosen)
            {
                inventory.AssignQuickConsumable(101);
            }

            var loaded = new Inventory(inventory.Sack);
            loaded.RestoreQuickSlot(inventory.QuickKind, inventory.QuickConsumableId, inventory.QuickEquipmentIndex, inventory.QuickWasFound);
            loaded.Add(Potion(), 1);
            Assert.That(loaded.QuickConsumableId, Is.EqualTo(inTheSlot));
        }

        [Test]
        public void Potions_split_stacks_by_quality_and_the_weakest_drinks_first()
        {
            var inventory = new Inventory();
            inventory.Add(Potion(QualityRank.Godly, 0.875f), 1);
            inventory.Add(Potion(QualityRank.Torn, 0.3f), 1);
            inventory.Add(Potion(QualityRank.Torn, 0.3f), 1);

            Assert.That(inventory.Items.Count, Is.EqualTo(2), "a Flask and an Elixir never merge");
            Assert.That(inventory.AssignQuickConsumable(PotionId), Is.True);

            QuickUseResult first = inventory.UseQuickSlot(0);
            Assert.That(first.RestoreFraction, Is.EqualTo(0.3f), "the weakest drinks first");

            QuickUseResult second = inventory.UseQuickSlot(0);
            Assert.That(second.RestoreFraction, Is.EqualTo(0.3f));

            QuickUseResult third = inventory.UseQuickSlot(0);
            Assert.That(third.RestoreFraction, Is.EqualTo(0.875f), "the Elixir waits its turn");
            Assert.That(inventory.Items, Is.Empty);
        }

        [Test]
        public void What_is_not_there_does_not_go_in_the_quick_slot()
        {
            var inventory = new Inventory();
            Assert.That(inventory.AssignQuickConsumable(PotionId), Is.False);
            Assert.That(inventory.AssignQuickEquipment(0), Is.False, "nothing worn there");
            Assert.That(inventory.QuickStack.Item.IsEmpty, Is.True);
        }

        [Test]
        public void The_loadout_collects_every_worn_contribution()
        {
            var inventory = new Inventory();
            inventory.Add(Gear(1, ItemSlot.Helmet), 1);
            inventory.Add(Gear(2, ItemSlot.Chest), 1);
            inventory.TryEquip(0, 1);
            inventory.TryEquip(0, 1);

            var contributions = new List<GearContribution>();
            inventory.Loadout.CollectContributions(contributions);

            Assert.That(contributions.Count, Is.EqualTo(2));
            Assert.That(contributions[0].Defence, Is.EqualTo(0.05f));
        }
    }
}
