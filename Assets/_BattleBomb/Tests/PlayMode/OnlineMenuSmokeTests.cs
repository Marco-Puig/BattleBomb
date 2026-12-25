using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Items;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Core.Progression;
using BattleBomb.Core.Saves;
using BattleBomb.Core.Stats;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.World;
using BattleBomb.Platform.Net;
using BattleBomb.UI.Frontend;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// D45's tripwire for the menus online: the real Gameplay scene hosted, Player 2 a
    /// headless guest over the loopback. The guest's menu actions reach the host as requests, run there,
    /// and are answered. Each test starts with Player 2 standing at the first chest.
    /// </summary>
    public sealed class OnlineMenuSmokeTests : SmokeFixture
    {
        private const int KnifeDefinitionId = 7;

        private HeadlessGuest _guest;
        private WorldInteractable _chest;

        [UnitySetUp]
        public IEnumerator HostWithAGuestAtTheChest()
        {
            yield return OpenFrontDoor("online-menu-smoke");

            NetSession net = HostOverLoopback(out LoopbackTransport guestSide);
            _guest = HeadlessGuest.Join(guestSide);
            _guest.Bring = GuestSave(GameSession.Find().Roster[_guest.Pick].Element);
            yield return UntilFrames(() => net.IsConnected && _guest.IsWelcomed, "the handshake never finished");
            yield return UntilFrames(() => net.GuestBrought != null, "the guest's pick never reached the host");
            yield return LaunchTheHost(players: 2);

            _chest = FirstChest();
            yield return Walk(_guestBody, move => _guest.Move = move, _chest.Position, 0.8f, "the first chest");
        }

        [UnityTest]
        public IEnumerator A_guests_sale_runs_on_the_host_and_its_bag_comes_back_before_the_answer_that_reads_it()
        {
            PlayerInventory bag = _guestBody.GetComponent<PlayerInventory>();
            bag.Take(new ItemInstance(
                new ItemIdentity(13, "Stone", ItemSlot.Equipment), QualityRank.Shiny, default, new AffixRoll[0], 1,
                active: new ActivePayload(0.75f, new ElementId(1), 2.8f, 900)));
            Assert.That(bag.Inventory.TryEquip(bag.Inventory.Items.Count - 1, 99), Is.True, "The guest cannot wear the stone.");
            bag.Take(_driver.RollDebugItem(KnifeDefinitionId, 2.2f));
            _driver.OpenScreen(PlayerId.Two.Value, InteractionKind.Chest);
            yield return Steps(4);
            int items = bag.Inventory.Items.Count;
            int coins = bag.Wallet.Balance;
            int before = _guest.Received.Count;

            _guest.SendRequest(PlayerRequest.Sell(items - 1).WithSequence(7).WithRevision(bag.Inventory.Sack.Revision));
            yield return Until(() => _guest.Results.Count > 0, "the host never answered the guest's sale");

            Assert.That(_guest.Results[0].Sequence, Is.EqualTo(7), "The answer did not name the request it answers.");
            Assert.That(_guest.Results[0].Outcome.Ok, Is.True, $"The sale was refused: {_guest.Results[0].Outcome.Refusal}.");
            Assert.That(bag.Inventory.Items.Count, Is.EqualTo(items - 1), "The host's copy of the guest's bag still has the item.");
            Assert.That(bag.Wallet.Balance, Is.EqualTo(coins + _guest.Results[0].Outcome.A), "The coins the answer names never reached the wallet.");

            int answer = IndexOf(before, m => (NetMessageKind)m[0] == NetMessageKind.RequestResult);
            int copy = LastIndexOf(before, answer, m => IsParticipant(m, PlayerId.Two.Value, full: true));
            Assert.That(copy, Is.GreaterThanOrEqualTo(0), "The answer arrived before the bag it describes.");
            ParticipantMessage sent = ParticipantCodec.Read(Skip(_guest.Received[copy]));
            Assert.That(sent.State.Sack.Length, Is.EqualTo(items - 1), "The copy the guest got still has the sold item.");
            Assert.That(sent.Revision, Is.EqualTo(bag.Inventory.Sack.Revision));

            // And its worn stone goes in its quick slot, on both machines.
            _guest.SendRequest(PlayerRequest.QuickEquipment(0).WithSequence(8).WithRevision(bag.Inventory.Sack.Revision));
            yield return Until(() => _guest.Results.Count > 1, "the host never answered the guest's pick");
            Assert.That((_guest.Results[1].Outcome.Ok, bag.Inventory.QuickKind), Is.EqualTo((true, QuickSlotKind.EquipmentActive)));
            copy = LastIndexOf(answer, _guest.Received.Count, m => IsCopy(m, PlayerId.Two.Value));
            Assert.That(copy, Is.GreaterThanOrEqualTo(0), "The guest's own screen still shows an empty quick slot.");
            Assert.That(ParticipantCodec.Read(Skip(_guest.Received[copy])).State.Characters[0].QuickKind, Is.EqualTo((int)QuickSlotKind.EquipmentActive));

            // A second piece goes beside the stone, and a third over the one the guest chose.
            for (int id = 21; id <= 22; id++)
            {
                bag.Take(new ItemInstance(new ItemIdentity(id, "Charm", ItemSlot.Equipment), QualityRank.Shiny, default, new AffixRoll[0], 1));
                int answers = _guest.Results.Count;
                _guest.SendRequest(PlayerRequest.Equip(bag.Inventory.Items.Count - 1, over: 1).WithSequence(id).WithRevision(bag.Inventory.Sack.Revision));
                yield return Until(() => _guest.Results.Count > answers, "the host never answered the guest's equip");
                Assert.That(new[] { 0, 1 }.Select(place => bag.Inventory.Loadout.Equipment(place).DefinitionId), Is.EqualTo(new[] { 13, id }));
            }

            // It prestiges keeping the stone, and takes it back out: its own copy says so each time.
            bag.Earn(1e12f);
            int stone = new KeepPlace(KeepFrom.Worn, System.Array.IndexOf(Loadout.Places, (ItemSlot.Equipment, 0))).Code;
            foreach ((PlayerRequest ask, int kept) in new[] { (PlayerRequest.Prestige(stone), 1), (PlayerRequest.TakeKept(0), 0) })
            {
                _driver.OpenScreen(PlayerId.Two.Value, kept > 0 ? InteractionKind.Chest : InteractionKind.KeptChest);
                int answers = _guest.Results.Count;
                answer = _guest.Received.Count;
                _guest.SendRequest(ask.WithSequence(30 + kept).WithRevision(bag.Inventory.Sack.Revision));
                yield return Until(() => _guest.Results.Count > answers, "the host never answered the guest's prestige");
                Assert.That((_guest.Results[answers].Outcome.Ok, bag.Level, bag.Inventory.Kept.Count), Is.EqualTo((true, 1, kept)));
                copy = LastIndexOf(answer, _guest.Received.Count, m => IsCopy(m, PlayerId.Two.Value));
                CharacterSave told = ParticipantCodec.Read(Skip(_guest.Received[copy])).State.Characters[0];
                Assert.That((told.Level, told.Kept.Length, told.LeftAt), Is.EqualTo((1, kept, 1)), "The guest would save something else than the host did.");
                _driver.CloseScreen(PlayerId.Two.Value);
            }

            // What it finds now carries its own save's count, not the host's.
            bag.Take(_driver.RollDebugItem(KnifeDefinitionId, 2.2f));
            Assert.That((bag.Inventory.Items.Last().Item.Investment.Age, _host.GetComponent<PlayerInventory>().Inventory.Sack.Age), Is.EqualTo((1, 0)));
        }

        [UnityTest]
        public IEnumerator A_guest_can_only_ever_act_as_itself()
        {
            PlayerInventory guestBag = _guestBody.GetComponent<PlayerInventory>();
            PlayerInventory hostBag = _host.GetComponent<PlayerInventory>();
            guestBag.Earn(5000f);
            hostBag.Earn(5000f);
            _driver.OpenScreen(PlayerId.Two.Value, InteractionKind.Chest);
            yield return Steps(2);

            // Written as Player 1's: the host must stamp the guest's own id over it.
            _guest.SendRequest(PlayerRequest.Allocate(StatId.Strength).For(0).WithSequence(1));
            yield return Until(() => _guest.Results.Count > 0, "the host never answered");

            Assert.That(_guest.Results[0].Outcome.Ok, Is.True, $"The guest's own point was refused: {_guest.Results[0].Outcome.Refusal}.");
            Assert.That(guestBag.Ledger.Allocations.Strength, Is.EqualTo(1), "The guest's point went nowhere.");
            Assert.That(hostBag.Ledger.Allocations.Strength, Is.Zero, "The guest spent the host's point.");
        }

        [UnityTest]
        public IEnumerator A_guests_sale_with_no_chest_open_or_from_an_old_view_of_the_sack_is_refused()
        {
            PlayerInventory bag = _guestBody.GetComponent<PlayerInventory>();
            bag.Take(_driver.RollDebugItem(KnifeDefinitionId, 2.2f));
            int stale = bag.Inventory.Sack.Revision;
            bag.Take(_driver.RollDebugItem(KnifeDefinitionId, 2.2f));
            int items = bag.Inventory.Items.Count;

            _guest.SendRequest(PlayerRequest.Sell(0).WithSequence(3).WithRevision(bag.Inventory.Sack.Revision));
            yield return Until(() => _guest.Results.Count > 0, "the host never answered the sale with no chest open");
            Assert.That(_guest.Results[0].Outcome.Refusal, Is.EqualTo(RequestRefusal.NoScreen));

            _driver.OpenScreen(PlayerId.Two.Value, InteractionKind.Chest);
            yield return Steps(2);
            _guest.SendRequest(PlayerRequest.Sell(0).WithSequence(4).WithRevision(stale));
            yield return Until(() => _guest.Results.Count > 1, "the host never answered the sale from an old view");
            Assert.That(_guest.Results[1].Outcome.Refusal, Is.EqualTo(RequestRefusal.StaleSack));
            Assert.That(bag.Inventory.Items.Count, Is.EqualTo(items), "A refused sale still sold.");
        }

        [UnityTest]
        public IEnumerator The_guests_press_at_the_chest_opens_it_for_the_guest_alone()
        {
            int before = _guest.Received.Count;
            _guest.Held = CommandButtons.Light;
            yield return Steps(3);
            _guest.Held = CommandButtons.None;
            yield return Until(() => _driver.TryGetOpenScreen(PlayerId.Two.Value, out InteractionKind kind) && kind == InteractionKind.Chest,
                "Player 2's Light beside the chest never opened it on the host");
            yield return Steps(4);

            int opened = IndexOf(before, m => IsEvent(m, ReplicatedEventKind.ScreenOpened, PlayerId.Two.Value));
            int bag = IndexOf(before, m => IsCopy(m, PlayerId.Two.Value));
            Assert.That(opened, Is.GreaterThanOrEqualTo(0), "The guest was never told its chest opened.");
            Assert.That(bag, Is.GreaterThanOrEqualTo(0), "The guest's bag never reached it.");
            Assert.That(bag, Is.LessThan(opened), "The chest opened on the guest before its bag arrived.");
            Assert.That(NewestWhole(opened).Revision, Is.EqualTo(_guestBody.GetComponent<PlayerInventory>().Inventory.Sack.Revision),
                "The guest's chest opened over a whole copy of an older sack.");
            Assert.That(NewestWhole(opened).State.Coins, Is.EqualTo(_guestBody.GetComponent<PlayerInventory>().Wallet.Balance));
            Assert.That(GameObject.Find("Chest Screen P2"), Is.Null, "The host drew the guest's chest on the host's display.");
        }

        [UnityTest]
        public IEnumerator The_guest_is_told_what_its_partner_wears()
        {
            PlayerInventory hostBag = _host.GetComponent<PlayerInventory>();
            hostBag.Earn(5000f);
            Assert.That(hostBag.Inventory.Loadout.Weapon.IsEmpty || hostBag.Inventory.Loadout.Weapon.DefinitionId != KnifeDefinitionId,
                Is.True, "The host already wore a knife, so the case proves nothing.");
            hostBag.Take(_driver.RollDebugItem(KnifeDefinitionId, 2.2f));
            Assert.That(hostBag.RequestEquip(hostBag.Inventory.Items.Count - 1), Is.True, "The host could not wear the knife.");
            int before = _guest.Received.Count;
            yield return Steps(NetProtocol.ParticipantMinSteps + 4);

            int copy = LastIndexOf(before, _guest.Received.Count, m => IsParticipant(m, 0, full: false));
            Assert.That(copy, Is.GreaterThanOrEqualTo(0), "The partner's new gear never reached the guest.");
            ParticipantMessage sent = ParticipantCodec.Read(Skip(_guest.Received[copy]));
            Assert.That(sent.State.Sack, Is.Empty, "The host's whole sack crossed the wire; only its gear should.");
            Assert.That(sent.State.Characters[0].Worn.Any(worn => worn.Item.DefinitionId == KnifeDefinitionId), Is.True, "The partner's copy does not wear the knife the host just put on.");
        }

        [UnityTest]
        public IEnumerator A_draught_the_guest_drinks_reaches_its_copy_of_the_bag()
        {
            const int PotionDefinitionId = 9;
            PlayerInventory bag = _guestBody.GetComponent<PlayerInventory>();
            bag.Take(_driver.RollDebugItem(PotionDefinitionId, 2.2f));
            yield return Steps(NetProtocol.ParticipantMinSteps + 4);
            int taken = LastIndexOf(0, _guest.Received.Count, m => IsParticipant(m, PlayerId.Two.Value, full: true));
            Assert.That(ParticipantCodec.Read(Skip(_guest.Received[taken])).State.Characters[0].QuickKind, Is.EqualTo((int)QuickSlotKind.Consumable),
                "The guest's own screen does not show the draught it picked up as ready.");
            int revision = bag.Inventory.Sack.Revision;
            int before = _guest.Received.Count;

            _guestBody.GetType().GetMethod("ApplyHitstop", Hidden).Invoke(_guestBody, new object[] { 15 });
            _guest.Held = CommandButtons.Equipment;
            yield return Steps(3);
            _guest.Held = CommandButtons.None;
            yield return Until(() => bag.Inventory.Sack.Revision != revision, "the guest's quick-use never drank on the host");
            yield return Steps(NetProtocol.ParticipantMinSteps + 4);

            int copy = LastIndexOf(before, _guest.Received.Count, m => IsParticipant(m, PlayerId.Two.Value, full: true));
            Assert.That(copy, Is.GreaterThanOrEqualTo(0), "The drink never reached the guest's copy of its bag.");
            Assert.That(ParticipantCodec.Read(Skip(_guest.Received[copy])).Revision, Is.EqualTo(bag.Inventory.Sack.Revision),
                "The guest's copy is of the bag from before the drink.");
        }

        [UnityTest]
        public IEnumerator Online_the_hosts_menu_stands_the_host_still_and_the_world_runs_on()
        {
            _driver.HoldMenuPause(true);
            try
            {
                int from = _driver.Frame;
                Vector3 host = _host.Position;
                Vector3 guest = _guestBody.Position;
                _hostInput.Set(Vector2.left, CommandButtons.None);
                _guest.Move = Vector2.left;
                // Bounded by render frames generously: the editor may draw several frames per step, and a
                // paused world never reaches from + 40 however long it is given.
                for (int i = 0; i < 600 && _driver.Frame < from + 40; i++)
                {
                    yield return null;
                }

                _guest.Move = Vector2.zero;
                Assert.That(_driver.Frame, Is.GreaterThan(from + 30), "The host's menu paused an online game (D60).");
                Assert.That(_driver.PausedForScreen, Is.False);
                Assert.That(_driver.MenuPauseHeld, Is.True, "The menu count must survive: the guest's gate and the settings menu read it.");
                Assert.That(Vector3.Distance(_host.Position, host), Is.LessThan(0.05f), "The host walked while its own menu was open.");
                Assert.That(Vector3.Distance(_guestBody.Position, guest), Is.GreaterThan(0.5f), "The guest was frozen by the host's menu.");
            }
            finally
            {
                _driver.HoldMenuPause(false);
            }

            Vector3 stood = _host.Position;
            yield return Steps(20);
            _hostInput.Release();
            Assert.That(Vector3.Distance(_host.Position, stood), Is.GreaterThan(0.5f),
                "With its menu closed and the stick still held, the host never walked: nothing was holding it still.");
        }

        [UnityTest]
        public IEnumerator Online_the_camera_frames_the_hosts_own_chest()
        {
            yield return Walk(_host, move => _hostInput.Set(move, CommandButtons.None),
                _chest.Position + new Vector3(-0.5f, 0f, 0f), 0.8f, "the chest");
            _driver.OpenScreen(0, InteractionKind.Chest);
            yield return Steps(3);

            Presentation.Cameras.CameraRig rig = Object.FindAnyObjectByType<Presentation.Cameras.CameraRig>();
            Assert.That(rig, Is.Not.Null);
            Assert.That(rig.FramingOneScreen, Is.True,
                "Online the host is the only player on its display, and its camera must frame its own chest.");
        }

        [UnityTest]
        public IEnumerator Both_walk_the_chapter_to_its_end_the_guest_is_told_and_the_hosts_results_hear_only_the_host([Values] bool guestLeavesFirst)
        {
            // The guest leans on Jump the whole way: a remote Player 2's held buttons must not hold the host's results shut.
            _guest.Held = CommandButtons.Jump;
            yield return PushRight(() => _runner.StageIndex == 1, "stage two, through the airlock", move => _guest.Move = move);
            yield return PushRight(() => _runner.Phase == StagePhase.Complete, "the end of the chapter", move => _guest.Move = move);
            Assert.That(_driver.Characters.Ordered.Count, Is.EqualTo(2), "The chapter ended without both players.");
            Assert.That(_guest.LoadRequests, Is.EqualTo(new[] { 0, 1 }), "The guest was asked to load something other than each stage once.");
            Assert.That(Read(_guest.Received, NetMessageKind.HandOver, StageCodec.ReadStage), Is.EqualTo(new[] { 1 }), "The guest was never told the stage was handed over.");

            ResultsScreen results = Object.FindAnyObjectByType<ResultsScreen>();
            yield return Until(() => results.IsOpen, "the results never opened");
            yield return Steps(4);
            Assert.That(Read(_guest.Received, NetMessageKind.Moment, SessionCodec.ReadMoment), Has.Member(MomentKind.ChapterCompleted), "The guest was never told the chapter ended.");

            if (guestLeavesFirst)
            {
                _guest.Leave();
                yield return UntilFrames(() => _driver.Characters.Ordered.Count == 1, "the guest who left the results stayed in the world");
                Assert.That((results.IsOpen, _driver.PausedForScreen), Is.EqualTo((true, true)), "The guest leaving took the host's results with them.");
            }

            yield return RealSeconds(0.8f);
            _hostInput.Set(Vector2.zero, CommandButtons.Confirm | CommandButtons.Jump);
            for (int i = 0; i < 600 && SceneManager.GetActiveScene().name == "Gameplay"; i++)
            {
                yield return null;
            }

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Frontend"),
                "The host's A never left its results while the guest held its buttons.");
        }

        [UnityTest]
        public IEnumerator A_kills_xp_sends_the_guest_its_character_alone_and_a_sale_its_whole_bag()
        {
            PlayerInventory bag = _guestBody.GetComponent<PlayerInventory>();
            yield return Steps(NetProtocol.ParticipantMinSteps + 4);
            int before = _guest.Received.Count;

            bag.Earn(500f);
            yield return Steps(NetProtocol.ParticipantMinSteps + 4);
            Assert.That(LastIndexOf(before, _guest.Received.Count, m => IsParticipant(m, PlayerId.Two.Value, full: true)),
                Is.LessThan(0), "A kill's XP sent the guest its whole sack again, with nothing in it changed (Task 101a).");
            Assert.That(LastIndexOf(before, _guest.Received.Count, m => IsParticipant(m, PlayerId.Two.Value, full: false)),
                Is.GreaterThanOrEqualTo(0), "The XP never reached the guest.");

            int sale = _guest.Received.Count;
            _driver.OpenScreen(PlayerId.Two.Value, InteractionKind.Chest);
            yield return Steps(4);
            _guest.SendRequest(PlayerRequest.Sell(bag.Inventory.Items.Count - 1).WithSequence(9).WithRevision(bag.Inventory.Sack.Revision));
            yield return Until(() => _guest.Results.Count > 0, "the host never answered");

            Assert.That(LastIndexOf(sale, _guest.Received.Count, m => IsParticipant(m, PlayerId.Two.Value, full: true)),
                Is.GreaterThanOrEqualTo(0), "A sale never sent the guest its whole bag.");
            Assert.That(NewestWhole(_guest.Received.Count).Revision, Is.EqualTo(bag.Inventory.Sack.Revision),
                "The guest's whole copy is of the sack from before the sale.");

            // XP earned a moment before the host ends the run is still in what the guest saves at that end (D61).
            yield return Steps(NetProtocol.ParticipantMinSteps + 4);
            bag.Earn(500f);
            yield return Steps(2);
            bag.Earn(500f);
            int last = _guest.Received.Count;
            NetSession.EndMatch();
            yield return UntilFrames(() => _guest.SessionEnded, "the guest was never told the match ended");
            Assert.That(LastIndexOf(last, _guest.Received.Count, m => IsParticipant(m, PlayerId.Two.Value, full: false)),
                Is.GreaterThanOrEqualTo(0), "The guest's last XP never reached it.");
        }

        [UnityTest]
        public IEnumerator Coins_or_a_flag_that_moved_alone_send_the_guest_its_whole_bag()
        {
            // A worn piece's upgrade spends coins without the sack moving, and a flag is only a flag.
            PlayerInventory bag = _guestBody.GetComponent<PlayerInventory>();
            yield return Steps(NetProtocol.ParticipantMinSteps + 4);

            bag.GrantCoins(50);
            yield return Steps(NetProtocol.ParticipantMinSteps + 4);
            Assert.That(NewestWhole(_guest.Received.Count).State.Coins, Is.EqualTo(bag.Wallet.Balance),
                "Coins that moved alone never reached the guest's whole copy.");

            int revision = bag.Inventory.Sack.Revision;
            _guest.SendRequest(PlayerRequest.SetAutoSell(true).WithSequence(9).WithRevision(revision));
            yield return Until(() => _guest.Results.Count > 0, "the host never answered");
            Assert.That(bag.Inventory.Sack.Revision, Is.EqualTo(revision), "The flag moved the sack too, so the case proves nothing.");
            Assert.That(NewestWhole(_guest.Received.Count).State.AutoSell, Is.True,
                "An auto flag that moved alone never reached the guest's whole copy.");
        }

        /// <summary>A copy of the player's bag, whole or of the character alone.</summary>
        private static bool IsCopy(byte[] message, int playerId) =>
            IsParticipant(message, playerId, full: true) || IsParticipant(message, playerId, full: false);

        /// <summary>The newest whole copy of the guest's bag before <paramref name="end"/>.</summary>
        private ParticipantMessage NewestWhole(int end)
        {
            int at = LastIndexOf(0, end, m => IsParticipant(m, PlayerId.Two.Value, full: true));
            Assert.That(at, Is.GreaterThanOrEqualTo(0), "The guest never had a whole copy of its bag.");
            return ParticipantCodec.Read(Skip(_guest.Received[at]));
        }

        private int IndexOf(int from, System.Predicate<byte[]> match) => _guest.Received.FindIndex(from, match);

        /// <summary>The last match in [<paramref name="from"/>, <paramref name="end"/>), or -1.</summary>
        private int LastIndexOf(int from, int end, System.Predicate<byte[]> match) =>
            end <= from ? -1 : _guest.Received.FindLastIndex(end - 1, end - from, match);

        private static bool IsParticipant(byte[] message, int playerId, bool full)
        {
            var reader = new NetReader(message);
            if ((NetMessageKind)reader.ReadByte() != NetMessageKind.Participant)
            {
                return false;
            }

            return reader.ReadInt() == playerId && ReadFull(reader) == full;
        }

        private static bool ReadFull(NetReader reader)
        {
            reader.ReadInt();
            return reader.ReadBool();
        }

        private static bool IsEvent(byte[] message, ReplicatedEventKind kind, int playerId)
        {
            var reader = new NetReader(message);
            if ((NetMessageKind)reader.ReadByte() != NetMessageKind.Events)
            {
                return false;
            }

            var batch = new List<ReplicatedEvent>();
            EventCodec.Read(reader, null, batch);
            return batch.Any(e => e.Kind == kind && e.Screen.PlayerId == playerId);
        }

        [UnityTest]
        public IEnumerator The_guest_plays_from_the_bag_they_brought_and_the_host_plays_from_and_saves_its_own()
        {
            PlayerInventory guestBag = _guestBody.GetComponent<PlayerInventory>();
            PlayerInventory hostBag = _host.GetComponent<PlayerInventory>();

            Assert.That(guestBag.Stash, Is.Not.SameAs(hostBag.Stash), "Online the guest's sack is the host's (D61).");
            Assert.That(guestBag.Inventory.Items.Count, Is.EqualTo(2), "The guest's own knives never arrived.");
            Assert.That(guestBag.Wallet.Balance, Is.EqualTo(300));
            Assert.That(guestBag.Level, Is.EqualTo(5), "The guest's hero did not come back at the level they brought.");
            Assert.That(guestBag.Inventory.Loadout.Weapon.IsEmpty, Is.False, "The guest's hero came without the knife they wore.");
            Assert.That(guestBag.Inventory.Loadout.Weapon.DefinitionId, Is.EqualTo(KnifeDefinitionId));
            Assert.That(hostBag.Inventory.Loadout.Weapon.IsEmpty || hostBag.Inventory.Loadout.Weapon.DefinitionId != KnifeDefinitionId,
                Is.True, "The guest's worn knife landed on the host's hero.");
            Assert.That(hostBag.Inventory.Items.Count, Is.Zero, "The guest's knives landed in the host's sack.");

            Object.FindAnyObjectByType<SaveService>().SaveNow();
            GameSession session = GameSession.Find();
            Assert.That(session.Store.TryRead(session.SaveName, out string text), Is.True, "The host wrote nothing.");
            SaveGame written = SaveCodec.Decode(text).Save;
            Assert.That(written.Sack, Is.Empty, "The guest's knives went into the host's save.");
            Assert.That(written.Coins, Is.Zero, "The guest's coins went into the host's save.");

            // Both seats picked roster 0 here, so the heroes cannot be told apart by element: the count is the proof.
            Assert.That(written.Characters.Length, Is.EqualTo(1), "The guest's player was captured into the host's save.");
            yield break;
        }

        [UnityTest]
        public IEnumerator A_checkpoint_reaches_the_guest_as_a_moment_after_its_copy()
        {
            // The set-up's walk to the first chest banks no checkpoint: both push on until the run does.
            int checkpoints = 0;
            System.Action<int, int> count = (stage, arena) => checkpoints++;
            _runner.CheckpointReached += count;
            yield return PushRight(() => checkpoints > 0, "a checkpoint room", move => _guest.Move = move);
            _runner.CheckpointReached -= count;
            yield return Steps(2);

            int moment = IndexOf(0, m => (NetMessageKind)m[0] == NetMessageKind.Moment
                && SessionCodec.ReadMoment(Skip(m)) == MomentKind.CheckpointReached);
            Assert.That(moment, Is.GreaterThanOrEqualTo(0), "The run reached a checkpoint and the guest was never told.");
            Assert.That(IsCopy(_guest.Received[moment - 1], PlayerId.Two.Value), Is.True,
                "The moment did not come right behind the guest's latest copy of itself, which its save is taken from.");
            Assert.That(NewestWhole(moment).Revision, Is.EqualTo(_guestBody.GetComponent<PlayerInventory>().Inventory.Sack.Revision),
                "The guest saves from a whole copy of an older sack.");
            Assert.That(NewestWhole(moment).State.Coins, Is.EqualTo(_guestBody.GetComponent<PlayerInventory>().Wallet.Balance));
        }

        private static NetReader Skip(byte[] message)
        {
            var reader = new NetReader(message);
            reader.ReadByte();
            return reader;
        }

        /// <summary>Two knives and three hundred coins, as the guest's own save would carry them, and the seat's
        /// hero at level five wearing a third.</summary>
        private static SaveGame GuestSave(ElementId hero)
        {
            var inventory = new Inventory();
            var worn = new Inventory();
            for (int i = 0; i < 3; i++)
            {
                (i < 2 ? inventory : worn).Add(Knife(), 99);
            }

            worn.TryEquip(0, 99);
            return SaveMapper.Participant(inventory.Sack, new Wallet(300),
                new CharacterState(hero, new XpLedger(5, 0f, 0, BaseStats.Zero, 0), worn), withSack: true);
        }

        private WorldInteractable FirstChest() => Object.FindObjectsByType<WorldInteractable>()
            .Where(each => each.Kind == InteractionKind.Chest && each.gameObject.scene == _runner.StageScene)
            .OrderBy(each => each.Position.x).First();
    }
}
