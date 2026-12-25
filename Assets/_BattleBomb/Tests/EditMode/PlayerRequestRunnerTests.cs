using System.Reflection;
using BattleBomb.Core.Items;
using BattleBomb.Core.Stats;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using NUnit.Framework;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>
    /// The one place a request becomes a change. The same runner
    /// serves the couch, now, and a guest, a round trip later, so its refusals are the host's rules:
    /// no open chest, no inventory verbs; a stale sack, no index verbs; closing and the settings always.
    /// <c>PlayerInventory.OnEnable</c> is fired by reflection, as <see cref="SharedStashWiringTests"/> does.
    /// </summary>
    public sealed class PlayerRequestRunnerTests
    {
        private const int PlayerId = 1;

        private GameObject _stashGo;
        private GameObject _playerGo;
        private GameObject _driverGo;
        private PlayerInventory _bag;
        private SimulationDriver _driver;

        private static ItemInstance Helmet(int id) => new ItemInstance(
            new ItemIdentity(id, $"Helm {id}", ItemSlot.Helmet), QualityRank.Shiny,
            new GearContribution(defence: 3f), new AffixRoll[0], requiredLevel: 1);

        [SetUp]
        public void Build()
        {
            _stashGo = new GameObject("Stash");
            _stashGo.AddComponent<SharedStash>();
            _playerGo = new GameObject("Player");
            _bag = _playerGo.AddComponent<PlayerInventory>();
            typeof(PlayerInventory).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_bag, null);
            _driverGo = new GameObject("Driver");
            _driver = _driverGo.AddComponent<SimulationDriver>();
            _bag.Take(Helmet(1));
        }

        [TearDown]
        public void Clear()
        {
            Object.DestroyImmediate(_playerGo);
            Object.DestroyImmediate(_stashGo);
            Object.DestroyImmediate(_driverGo);
        }

        private RequestOutcome Run(PlayerRequest request) =>
            PlayerRequestRunner.Run(request.For(PlayerId).WithRevision(_bag.Inventory.Sack.Revision), _bag, _driver);

        [Test]
        public void A_sale_at_an_open_chest_pays_and_says_how_much()
        {
            _driver.OpenScreen(PlayerId, InteractionKind.Chest);
            int before = _bag.Wallet.Balance;

            RequestOutcome outcome = Run(PlayerRequest.Sell(0));

            Assert.That(outcome.Ok, Is.True);
            Assert.That(outcome.A, Is.GreaterThan(0), "The answer does not say what the sale paid.");
            Assert.That(_bag.Wallet.Balance, Is.EqualTo(before + outcome.A));
            Assert.That(_bag.Inventory.Items.Count, Is.Zero);
        }

        [Test]
        public void With_no_chest_open_an_inventory_verb_does_nothing()
        {
            RequestOutcome outcome = Run(PlayerRequest.Sell(0));

            Assert.That(outcome.Ok, Is.False);
            Assert.That(outcome.Refusal, Is.EqualTo(RequestRefusal.NoScreen));
            Assert.That(_bag.Inventory.Items.Count, Is.EqualTo(1), "A sale ran with no chest open.");
        }

        [Test]
        public void A_request_aimed_at_a_sack_that_moved_is_refused()
        {
            _driver.OpenScreen(PlayerId, InteractionKind.Chest);
            int stale = _bag.Inventory.Sack.Revision;
            _bag.Take(Helmet(2));

            RequestOutcome outcome = PlayerRequestRunner.Run(
                PlayerRequest.Sell(0).For(PlayerId).WithRevision(stale), _bag, _driver);

            Assert.That(outcome.Refusal, Is.EqualTo(RequestRefusal.StaleSack));
            Assert.That(_bag.Inventory.Items.Count, Is.EqualTo(2), "A sale aimed at an old view of the sack still sold.");
        }

        [Test]
        public void Closing_needs_no_revision_and_always_closes()
        {
            _driver.OpenScreen(PlayerId, InteractionKind.Chest);

            RequestOutcome outcome = PlayerRequestRunner.Run(
                PlayerRequest.CloseScreen().For(PlayerId).WithRevision(-99), _bag, _driver);

            Assert.That(outcome.Ok, Is.True);
            Assert.That(_driver.TryGetOpenScreen(PlayerId, out _), Is.False);
        }

        [Test]
        public void The_auto_flags_need_no_chest()
        {
            RequestOutcome outcome = Run(PlayerRequest.SetAutoEquip(true));

            Assert.That(outcome.Ok, Is.True);
            Assert.That(_bag.Inventory.AutoEquip, Is.True);
        }

        [Test]
        public void A_point_is_spent_only_at_a_chest()
        {
            _bag.Earn(5000f);
            Assert.That(Run(PlayerRequest.Allocate(StatId.Strength)).Refusal, Is.EqualTo(RequestRefusal.NoScreen));

            _driver.OpenScreen(PlayerId, InteractionKind.Chest);
            Assert.That(Run(PlayerRequest.Allocate(StatId.Strength)).Ok, Is.True);
            Assert.That(_bag.Ledger.Allocations.Strength, Is.EqualTo(1));
        }

        [Test]
        public void A_prestige_takes_the_pieces_it_names_and_their_own_chest_gives_them_back()
        {
            _driver.OpenScreen(PlayerId, InteractionKind.Chest);
            int helmet = new KeepPlace(KeepFrom.Sack, 0).Code;
            Assert.That(Run(PlayerRequest.Prestige(helmet)).Ok, Is.False, "A knight below the last level prestiged.");
            _bag.Earn(1e12f);
            for (int i = 2; i <= 4; i++)
            {
                _bag.Take(Helmet(i));
            }

            Assert.That(Run(PlayerRequest.Prestige(helmet, helmet + 3, helmet + 6, helmet + 9)).Ok, Is.False, "Four pieces were kept.");
            Assert.That((_bag.Level, _bag.Inventory.Items.Count), Is.EqualTo((99, 4)));
            Assert.That(Run(PlayerRequest.Prestige(helmet)).Ok, Is.True);
            Assert.That((_bag.Level, _bag.Inventory.Kept.Count, _bag.Inventory.Items.Count), Is.EqualTo((1, 1, 3)));

            Assert.That(Run(PlayerRequest.TakeKept(0)).Refusal, Is.EqualTo(RequestRefusal.NoScreen));
            _driver.OpenScreen(PlayerId, InteractionKind.KeptChest);
            Assert.That(Run(PlayerRequest.TakeKept(0)).Ok, Is.True);
            Assert.That(_bag.Inventory.Loadout.Helmet.DefinitionId, Is.EqualTo(1));
        }

        [Test]
        public void A_worn_slot_is_named_by_the_slot_so_a_moved_sack_does_not_matter()
        {
            Assert.That(_bag.RequestEquip(0), Is.True, "The helmet would not go on, so the case proves nothing.");
            _driver.OpenScreen(PlayerId, InteractionKind.Chest);

            RequestOutcome outcome = PlayerRequestRunner.Run(
                PlayerRequest.LockWorn(ItemSlot.Helmet, 0, true).For(PlayerId).WithRevision(-99), _bag, _driver);

            Assert.That(outcome.Ok, Is.True, $"Locking a worn piece was refused: {outcome.Refusal}.");
            Assert.That(_bag.Inventory.Loadout.Worn(ItemSlot.Helmet, 0).Locked, Is.True);
        }

        [Test]
        public void Buying_and_the_junk_sweep_need_the_shopkeeper()
        {
            _driver.OpenScreen(PlayerId, InteractionKind.Chest);

            Assert.That(Run(PlayerRequest.Buy(0)).Refusal, Is.EqualTo(RequestRefusal.NoScreen), "A chest bought from a rack.");
            Assert.That(Run(PlayerRequest.SellJunk(QualityRank.Legendary)).Refusal, Is.EqualTo(RequestRefusal.NoScreen),
                "The junk sweep ran at a chest; it lives on the shopkeeper's counter.");
            Assert.That(_bag.Inventory.Items.Count, Is.EqualTo(1));
        }

        [Test]
        public void At_the_shopkeeper_the_sweep_runs_and_a_slot_that_is_not_there_is_refused()
        {
            // The bare driver here has no catalog, so the rack it rolls is empty.
            _driver.OpenScreen(PlayerId, InteractionKind.Shopkeeper);

            Assert.That(Run(PlayerRequest.Buy(0)).Refusal, Is.EqualTo(RequestRefusal.Refused));
            Assert.That(Run(PlayerRequest.Buy(-1)).Refusal, Is.EqualTo(RequestRefusal.Refused));
            _bag.Take(new ItemInstance(
                new ItemIdentity(3, "Helm 3", ItemSlot.Helmet), QualityRank.Torn,
                new GearContribution(defence: 3f), new AffixRoll[0], requiredLevel: 1));
            Assert.That(Run(PlayerRequest.SellJunk(QualityRank.Legendary)).Ok, Is.True, "The sweep no longer runs at the shopkeeper.");
            Assert.That(_bag.Inventory.Items.Count, Is.EqualTo(1), "The sweep left the Torn piece, or took the Shiny one past Clean (D43).");
            Assert.That(_bag.Inventory.Items[0].Item.Quality, Is.EqualTo(QualityRank.Shiny));
        }
    }
}
