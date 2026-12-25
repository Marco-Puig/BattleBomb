using System.Linq;
using BattleBomb.Core.Items;
using BattleBomb.Core.Stats;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;

namespace BattleBomb.Gameplay.Items
{
    /// <summary>
    /// The one place a menu action becomes a change. Every verb is the
    /// same <see cref="PlayerInventory"/> call the couch makes, behind
    /// the host's checks for a request that may have been sent from a stale screen: an
    /// inventory verb needs this player's chest or shop open, and a verb that names a place in the sack
    /// needs the revision its player was looking at.
    /// </summary>
    public static class PlayerRequestRunner
    {
        public static RequestOutcome Run(in PlayerRequest request, PlayerInventory bag, SimulationDriver driver)
        {
            if (bag == null || driver == null)
            {
                return RequestOutcome.No(RequestRefusal.Refused);
            }

            driver.LastAsked = request.PlayerId;
            switch (request.Kind)
            {
                case PlayerRequestKind.CloseScreen:
                    driver.CloseScreen(request.PlayerId);
                    return RequestOutcome.Done();

                case PlayerRequestKind.SetAutoEquip:
                    bag.SetAutoEquip(request.A != 0);
                    return RequestOutcome.Done();

                case PlayerRequestKind.SetAutoSell:
                    bag.SetAutoSell(request.A != 0);
                    return RequestOutcome.Done();

                case PlayerRequestKind.DebugGrant:
                    return DebugGrant(bag, driver);
            }

            if (!driver.TryGetOpenScreen(request.PlayerId, out InteractionKind screen))
            {
                return RequestOutcome.No(RequestRefusal.NoScreen);
            }

            if (request.NamesASackPlace && request.Revision != bag.Inventory.Sack.Revision)
            {
                return RequestOutcome.No(RequestRefusal.StaleSack);
            }

            switch (request.Kind)
            {
                case PlayerRequestKind.Equip:
                    return RequestOutcome.From(bag.RequestEquip(request.A, request.B));

                case PlayerRequestKind.Unequip:
                    return RequestOutcome.From(bag.RequestUnequip((ItemSlot)request.A, request.B));

                case PlayerRequestKind.Sell:
                    int coins = bag.RequestSell(request.A);
                    return coins > 0 ? RequestOutcome.Done(coins) : RequestOutcome.No(RequestRefusal.Refused);

                case PlayerRequestKind.SellJunk when screen != InteractionKind.Shopkeeper:
                case PlayerRequestKind.Buy when screen != InteractionKind.Shopkeeper:
                    // The sweep and the rack live on the shopkeeper's counter, never at a chest (D43).
                    return RequestOutcome.No(RequestRefusal.NoScreen);

                case PlayerRequestKind.Buy:
                    return driver.BuyFromRack(request.PlayerId, request.A, bag);

                case PlayerRequestKind.SellJunk:
                    JunkSale sale = bag.RequestSellJunk((QualityRank)request.A);
                    return sale.IsEmpty
                        ? RequestOutcome.No(RequestRefusal.Refused)
                        : RequestOutcome.Done(sale.Stacks, sale.Pieces, sale.Coins);

                case PlayerRequestKind.Lock:
                    return RequestOutcome.From(bag.RequestLock(request.A, request.B != 0));

                case PlayerRequestKind.LockWorn:
                    return RequestOutcome.From(bag.RequestLockWorn((ItemSlot)request.A, request.B, request.C != 0));

                case PlayerRequestKind.Upgrade:
                    return Upgrade(bag, request);

                case PlayerRequestKind.UpgradeWorn:
                    return UpgradeWorn(bag, request);

                case PlayerRequestKind.Combine:
                    return bag.RequestCombine(request.A, request.B, out CombineResult combined)
                        ? RequestOutcome.Done(combined.Promoted ? 1 : 0)
                        : RequestOutcome.No(RequestRefusal.Refused);

                case PlayerRequestKind.CombineAll:
                    return bag.RequestCombineAll(request.A, out CombineRun run)
                        ? RequestOutcome.Done(run.Combines, run.Promotions)
                        : RequestOutcome.No(RequestRefusal.Refused);

                case PlayerRequestKind.QuickConsumable:
                    return RequestOutcome.From(bag.RequestQuickConsumable(request.A));

                case PlayerRequestKind.QuickEquipment:
                    return RequestOutcome.From(bag.RequestQuickEquipment(request.A));

                case PlayerRequestKind.Allocate:
                    return screen == InteractionKind.Chest
                        ? RequestOutcome.From(bag.RequestAllocate((StatId)request.A))
                        : RequestOutcome.No(RequestRefusal.NoScreen);

                case PlayerRequestKind.Prestige:
                    return screen == InteractionKind.Chest
                        ? RequestOutcome.From(bag.TryPrestige(
                            new[] { request.A, request.B, request.C, request.D }.Where(code => code > 0).Select(KeepPlace.Of).ToArray()))
                        : RequestOutcome.No(RequestRefusal.NoScreen);

                case PlayerRequestKind.TakeKept:
                    return screen == InteractionKind.KeptChest
                        ? RequestOutcome.From(bag.RequestTakeKept(request.A))
                        : RequestOutcome.No(RequestRefusal.NoScreen);

                default:
                    // Nothing else is a verb a screen can ask for.
                    return RequestOutcome.No(RequestRefusal.Refused);
            }
        }

        private static RequestOutcome Upgrade(PlayerInventory bag, in PlayerRequest request)
        {
            int index = request.A;
            if (index < 0 || index >= bag.Inventory.Items.Count)
            {
                return RequestOutcome.No(RequestRefusal.Refused);
            }

            int price = bag.Inventory.Prices.UpgradeCost(bag.Inventory.Items[index].Item);
            return bag.RequestUpgrade(index, request.Target)
                ? RequestOutcome.Done(price)
                : RequestOutcome.No(RequestRefusal.Refused);
        }

        private static RequestOutcome UpgradeWorn(PlayerInventory bag, in PlayerRequest request)
        {
            var slot = (ItemSlot)request.A;
            ItemInstance worn = bag.Inventory.Loadout.Worn(slot, request.B);
            int price = worn.IsEmpty ? 0 : bag.Inventory.Prices.UpgradeCost(worn);
            return bag.RequestUpgradeWorn(slot, request.B, request.Target)
                ? RequestOutcome.Done(price)
                : RequestOutcome.No(RequestRefusal.Refused);
        }

        /// <summary>
        /// Debug only, and it dies when real content arrives: one of each starter definition twice, spending money
        /// and XP — combining (D44) needs two identical items, which random drops almost never hand you. Here rather
        /// than in the settings menu, because a guest's grant runs on
        /// the host, into the guest's own bag. Compiles out of a release, and a release host refuses it.
        /// </summary>
        private static RequestOutcome DebugGrant(PlayerInventory bag, SimulationDriver driver)
        {
#if DEBUG || UNITY_EDITOR
            int[] definitions = { 7, 8, 9, 12, 13, 1, 2, 3 };
            for (int i = 0; i < definitions.Length; i++)
            {
                for (int copy = 0; copy < 2; copy++)
                {
                    ItemInstance item = driver.RollDebugItem(definitions[i], DebugGrantQuality);
                    if (!item.IsEmpty)
                    {
                        bag.Take(item);
                    }
                }
            }

            // And a Legendary knife, armour and trinket with Magic Damage on each, rolled until they have it.
            foreach (int definition in new[] { 7, 1, 2, 3, 13 })
            {
                ItemInstance item = default;
                for (int tries = 0; tries < 60 && !System.Array.Exists(item.Affixes ?? new AffixRoll[0], affix => affix.Id == AffixId.MagicDamage); tries++)
                {
                    item = driver.RollDebugItem(definition, DebugGrantLegendary);
                }

                bag.Take(item);
            }

            bag.GrantCoins(5000);
            bag.Earn(200000f);
            return RequestOutcome.Done();
#else
            return RequestOutcome.No(RequestRefusal.Refused);
#endif
        }

#if DEBUG || UNITY_EDITOR
        /// <summary>Mid-ladder, so a feel judgement is never about an absurd item.</summary>
        private const float DebugGrantQuality = 2.2f;
        private const float DebugGrantLegendary = 4f;
#endif
    }
}
