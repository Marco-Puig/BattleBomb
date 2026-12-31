using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Items;
using BattleBomb.Core.Movement;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Core.Progression;
using BattleBomb.Core.Saves;
using BattleBomb.Core.Stats;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.UI.Chest;
using BattleBomb.UI.Frontend;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// The guest's menus, on a real guest machine fed a hand-built host: the guest's
    /// chest and shop open on its own display over the copy of its bag the host sent, an action becomes a
    /// request that waits for the host, and closing is at once. The host itself is tested from
    /// the other side in <see cref="OnlineMenuSmokeTests"/>.
    /// </summary>
    public sealed class GuestMenuSmokeTests : SmokeFixture
    {
        private const int OpenAt = Start + 20;
        private const int GuestRevision = 41;

        [UnitySetUp]
        public IEnumerator OpenTheFrontDoor() => OpenFrontDoor("guest-menu");

        /// <summary>The guest's chest opens on its own display over the bag the host sent. X asks the host and changes
        /// nothing here; B closes it at once, tells the host, and never reaches it as Magic.</summary>
        [UnityTest]
        public IEnumerator The_guests_chest_is_its_own_and_its_actions_are_the_hosts()
        {
            // The host's own chest opens too: the guest holds it open for the host's body and draws nothing for it.
            List<(int, byte[])> extra = ChestOpens();
            extra.Add((OpenAt, Events(ReplicatedEvent.OfScreen(0, (int)InteractionKind.Chest, true).At(OpenAt))));
            yield return JoinRecording(Recording(extra));
            ScriptedCommandSource hands = TakeTheGuestsHands();
            yield return UntilFrames(() => _driver.TryGetOpenScreen(1, out _), "The host said the guest's chest opened; it never did.");
            Assert.That(_driver.TryGetOpenScreen(0, out _), Is.True, "The host's own chest never opened on the guest, so the case proves nothing.");
            yield return Steps(3);

            Assert.That(GameObject.Find("Chest Screen P2"), Is.Not.Null, "The guest's own chest is not on its display.");
            Assert.That(GameObject.Find("Chest Screen P1"), Is.Null);
            Transform panels = GameObject.Find("Player Canvas").transform.GetChild(0);
            Assert.That((panels.GetChild(0).gameObject.activeSelf, panels.GetChild(1).gameObject.activeSelf), Is.EqualTo((false, true)),
                "The guest's own panel is not the first, which gives way to its chest.");
            PlayerInventory bag = _driver.InventoryOf(1);
            Assert.That(bag.Inventory.Items.Count, Is.EqualTo(2), "The guest's copy of its bag is not the host's.");
            Assert.That(bag.Wallet.Balance, Is.EqualTo(100));
            Assert.That(bag.Inventory.QuickCooldownRemaining, Is.GreaterThan(0), "The guest never heard its quick item is cooling down.");
            Assert.That(bag.Inventory.Sack.Revision, Is.EqualTo(GuestRevision), "The copy did not take the host's revision.");
            Assert.That(_driver.InventoryOf(0).Inventory.Loadout.Weapon.IsEmpty, Is.False,
                "The guest's copy of its partner is not wearing the partner's knife.");

            yield return Tap(hands, Vector2.zero, CommandButtons.Light | CommandButtons.Option);
            List<PlayerRequest> sent = Requests(_playback.Sent);
            Assert.That(sent.Select(request => request.Kind), Is.EqualTo(new[] { PlayerRequestKind.Sell }), "X on the guest's chest did not ask the host for one sale.");
            Assert.That(sent[0].Revision, Is.EqualTo(GuestRevision), "The request does not name the sack the host holds.");
            Assert.That(_driver.RequestsFor(1).Pending, Is.True, "The screen is not waiting for the host's answer.");
            Assert.That(bag.Inventory.Items.Count, Is.EqualTo(2), "The guest changed its own bag; only the host's answer may.");

            // A pad's East is Back in the menu map and Magic in the fight map, and both maps are live at once.
            int sentBefore = _playback.Sent.Count;
            hands.Set(Vector2.zero, CommandButtons.Back | CommandButtons.Magic);
            yield return Steps(4);
            Assert.That(_driver.TryGetOpenScreen(1, out _), Is.False, "B did not close the guest's chest at once.");
            hands.Release();
            yield return Steps(4);
            Assert.That(Requests(_playback.Sent, sentBefore).Select(request => request.Kind),
                Does.Contain(PlayerRequestKind.CloseScreen), "The host was never told the guest closed its chest; the body would stand idle.");
            Assert.That(Commands(_playback.Sent, sentBefore), Has.None.Matches<WireCommand>(command => (command.Held & CommandButtons.Magic) != CommandButtons.None),
                "The B that closed the guest's chest reached the host as Magic.");
        }

        /// <summary>The guest's shop draws the host's rack, which no screen opened on the guest itself empties, and closes
        /// when the host says so.</summary>
        [UnityTest]
        public IEnumerator The_guests_shop_is_the_hosts_to_fill_and_to_close()
        {
            yield return JoinRecording(Recording(new[]
            {
                (OpenAt, Events(
                    ReplicatedEvent.OfRack(1, new[] { Knife(), Knife() }).At(OpenAt),
                    ReplicatedEvent.OfScreen(1, (int)InteractionKind.Shopkeeper, true).At(OpenAt))),
                (OpenAt + 60, Events(ReplicatedEvent.OfScreen(1, (int)InteractionKind.Shopkeeper, false).At(OpenAt + 60))),
            }));
            yield return UntilFrames(() => _driver.TryGetOpenScreen(1, out InteractionKind kind) && kind == InteractionKind.Shopkeeper,
                "The guest's shop never opened.");
            Assert.That(_driver.RackFor(1).Count, Is.EqualTo(2), "The guest's shop does not show the host's rack.");
            Assert.That(GameObject.Find("Chest Screen P2"), Is.Not.Null);

            _driver.OpenScreen(1, InteractionKind.Chest);
            Assert.That(_driver.RackFor(1).Count, Is.EqualTo(2), "A screen opened on the guest wiped a rack only the host may change.");

            yield return UntilFrames(() => !_driver.TryGetOpenScreen(1, out _), "The host closed the guest's screen; the guest's stayed open.");

            // The screen's Destroy lands at the end of the frame the close arrived in.
            yield return null;
            Assert.That(GameObject.Find("Chest Screen P2"), Is.Null);
        }

        [UnityTest]
        public IEnumerator A_sale_the_host_answers_throws_coins_on_the_guests_display_and_leaves_none()
        {
            // The shopkeeper is a prop the launch stage places, so the shop opens once the guest has streamed it.
            const int ShopOpensAt = Start + 100;
            const int SoldAt = ShopOpensAt + 40;
            List<(int, byte[])> extra = Bags();
            extra.Add((Start - LoadMargin, LoadStage(new LoadStageMessage(0, true, 0f, -1))));
            extra.Add((ShopOpensAt, Events(
                ReplicatedEvent.OfSpeech(Vector3.zero, 42).At(ShopOpensAt),
                ReplicatedEvent.OfScreen(1, (int)InteractionKind.Shopkeeper, true).At(ShopOpensAt))));
            extra.Add((SoldAt, GuestBag(1, 160, GuestRevision + 1)));
            yield return JoinRecording(Recording(extra));
            yield return UntilFrames(() => _runner.IsStageLoaded, "The guest never streamed the launch stage.");
            _driver.Interactables.Single(one => one.Kind == InteractionKind.Shopkeeper).transform.position = _driver.Characters.Ordered[0].Position;
            Assert.That(_replica.RenderFrame, Is.LessThan(ShopOpensAt), "The stage arrived after the shop opened, so the case proves nothing.");
            yield return UntilFrames(() => _driver.TryGetOpenScreen(1, out InteractionKind kind) && kind == InteractionKind.Shopkeeper,
                "The guest's shop never opened.");

            Assert.That(_driver.TryGetOpenInteractable(1, out WorldInteractable shop), Is.True, "The guest's shop opened on no shopkeeper.");
            yield return UntilFrames(() => shop.Says == ShopkeeperLines[42], "The guest's shopkeeper never said the host's line.");
            Transform sales = shop.transform.Find("Sales");
            Assert.That(sales, Is.Not.Null, "The guest's shopkeeper throws no coins.");
            ParticleSystem[] coins = sales.GetComponentsInChildren<ParticleSystem>();
            Assert.That(CoinsDrawn(coins), Is.Zero, "Coins flew before anything was sold.");

            yield return UntilFrames(() => _driver.InventoryOf(1).Wallet.Balance == 160, "The host's answer never reached the guest.");
            int most = 0;
            int cheered = 0;
            for (float waited = 0f; waited < 0.6f; waited += Time.deltaTime)
            {
                yield return null;
                most = Mathf.Max(most, CoinsDrawn(coins));
                cheered = Mathf.Max(cheered, Wearing("head-cheer"));
            }

            Assert.That(cheered, Is.EqualTo(TavernFolk), "Not everyone in the guest's tavern cheered the sale.");
            Assert.That(most, Is.GreaterThanOrEqualTo(3), "The host's answer to a sale threw no coins on the guest's display.");
            for (float waited = 0f; waited < 3f && CoinsDrawn(coins) > 0; waited += Time.deltaTime)
            {
                yield return null;
            }

            Assert.That(CoinsDrawn(coins), Is.Zero, "The guest's coins are still lying around after 3 s.");
        }

        /// <summary>Online the world does not pause under the settings (D60), so the chapter can end beneath them: they close,
        /// the results only the host can end open, and the credit goes into the guest's own save (D61).</summary>
        [UnityTest]
        public IEnumerator The_hosts_chapter_end_opens_the_guests_results_over_nothing_and_is_credited_to_it()
        {
            List<(int, byte[])> extra = Bags();
            extra.Add((Start + 150, Message(writer => EventCodec.Write(writer, new[] { ReplicatedEvent.OfBestFind(0, Knife()), ReplicatedEvent.OfBestFind(1, Knife()),
                ReplicatedEvent.OfTally(1, new RunTally { FriendsPickedUp = 7 }) }))));
            extra.Add((Start + 150, Moment(MomentKind.ChapterCompleted)));

            // The guest's own run of this chapter, a stage further on than the host's.
            GameSession.Find().Progress.SetResume("fixture", 1, 0);
            yield return JoinRecording(Recording(extra));
            ScriptedCommandSource hands = TakeTheGuestsHands();
            hands.Family = InputFamily.Gamepad;
            PauseMenu settings = Object.FindAnyObjectByType<PauseMenu>();
            ResultsScreen results = Object.FindAnyObjectByType<ResultsScreen>();
            yield return OpenSettings(hands);
            Assert.That(settings.IsOpen, Is.True, "The guest's settings never opened, so the case proves nothing.");
            Assert.That(results.IsOpen, Is.False, "The results opened before the settings, so the case proves nothing.");

            yield return UntilFrames(() => results.IsOpen, "The host's chapter ended and the guest's results never opened.");
            Assert.That(settings.IsOpen, Is.False, "The results opened over the guest's settings menu, which still listens to A.");
            Assert.That(GameObject.Find("Continue"), Is.Null, "The guest's results offer a Continue only the host may press.");

            PhoneSizes.AssertOn("Results Canvas");
            string[] lines = GameObject.Find("Results Canvas").GetComponentsInChildren<Text>().Select(text => text.text).ToArray();
            Assert.That(lines.Count(line => line.StartsWith("Best find") && line.Contains("Knife")), Is.EqualTo(2), "The host's word on both players' best finds is not on the results.");
            Assert.That(lines.Count(line => line.StartsWith("Friend picked up  7")), Is.EqualTo(1), "The host's count of rescues is not on the results.");
            Assert.That(lines.Count(line => line.EndsWith("to prestige") || line.EndsWith("upgrade")), Is.EqualTo(1), "The guest is told one goal, their own.");
            Assert.That(GameObject.Find("Results Canvas").GetComponentsInChildren<Image>().Select(image => image.sprite != null ? image.sprite.name : null), Has.Member("buttonEast"),
                "The guest holds a controller, and its results name a key.");

            // Past the dwell, then the guest's A.
            yield return RealSeconds(0.8f);
            int sentBefore = _playback.Sent.Count;
            yield return Tap(hands, Vector2.zero, CommandButtons.Confirm | CommandButtons.Jump);
            yield return Steps(10);
            Assert.That(Requests(_playback.Sent, sentBefore), Is.Empty,
                "An A pressed at the results toggled a setting hidden behind them.");
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(NetSession.GameplayScene),
                "The guest's A ended the host's results; only the host's may (D60).");
            Assert.That(results.IsOpen, Is.True);

            SaveGame written = Written();
            Assert.That(SaveMapper.RestoreProgress(written).HighestTierBeaten("fixture"), Is.GreaterThan(0),
                "The chapter the guest finished with the host is not in the guest's own save (D61).");
            CharacterActor own = Object.FindAnyObjectByType<SimulationDriver>().Characters.Ordered[1];
            Assert.That(SaveMapper.RestoreProgress(written).WinnersOf("fixture"), Is.EqualTo(new[] { 1 << own.Element.Value }), "The guest's save remembers another knight than their own.");
            Assert.That(written.Story.ResumeChapterId, Is.EqualTo("fixture"),
                "Finishing the host's run cleared the guest's own resume point in that chapter; only the credit is theirs (D61).");
            Assert.That(written.Story.ResumeStageIndex, Is.EqualTo(1));

            // Its hands cannot end them, but it is never held at them either.
            yield return Tap(hands, Vector2.zero, CommandButtons.Back | CommandButtons.Magic);
            yield return UntilFrames(() => SceneManager.GetActiveScene().name == NetSession.FrontendScene, "The guest had no way out of the host's results.");
            Assert.That(_playback.Sent.Exists(message => message[0] == (byte)NetMessageKind.Bye), Is.True, "The host was never told the guest left.");
        }

        /// <summary>The guest's settings: a flag is the host's to change, and the session row leaves the game, which is the
        /// clean exit that saves (D52).</summary>
        [UnityTest]
        public IEnumerator On_a_guest_a_flag_is_the_hosts_to_change_and_the_session_row_leaves_the_game()
        {
            yield return JoinRecording(Recording(Bags()));
            ScriptedCommandSource hands = TakeTheGuestsHands();
            yield return UntilFrames(() => _driver.InventoryOf(1).Wallet.Balance == 100, "The guest's copy of itself never arrived.");
            yield return OpenSettings(hands);

            // The pause menu's second row, then the settings' first.
            yield return Tap(hands, Vector2.down, CommandButtons.None);
            yield return Tap(hands, Vector2.zero, CommandButtons.Confirm);
            yield return Tap(hands, Vector2.zero, CommandButtons.Confirm);
            Assert.That(Requests(_playback.Sent)
                .Select(request => (request.Kind, request.A)), Is.EqualTo(new[] { (PlayerRequestKind.SetAutoEquip, 1) }),
                "Toggling auto-equip on a guest did not ask the host for it once.");
            Assert.That(_driver.InventoryOf(1).Inventory.AutoEquip, Is.False, "The guest changed its own copy; only the host's answer may.");
            Assert.That(_store.Names(), Is.Empty, "Something saved the guest before it left, so the case proves nothing.");

            // Back to the pause menu, and down to its last row.
            yield return Tap(hands, Vector2.zero, CommandButtons.Back);
            yield return Tap(hands, Vector2.down, CommandButtons.None);
            hands.Set(Vector2.zero, CommandButtons.Confirm);
            yield return UntilFrames(() => SceneManager.GetActiveScene().name == NetSession.FrontendScene,
                "The guest's session row never took it out of the game.");
            Assert.That(GameSession.Find().Net.Role, Is.EqualTo(NetRole.Offline), "The guest left the picture but not the game.");
            Assert.That(_playback.Sent.Exists(message => message[0] == (byte)NetMessageKind.Bye), Is.True, "The host was never told the guest left.");
            Assert.That(Written().Coins, Is.EqualTo(100), "Leaving the game did not save the guest first (D52).");
        }

        private IEnumerator OpenSettings(ScriptedCommandSource hands)
        {
            hands.Set(Vector2.zero, CommandButtons.Pause);
            yield return Steps(1);
            hands.Release();
            yield return UntilFrames(() => _driver.MenuPauseHeld, "Pause never opened the guest's own settings.");
            yield return Steps(2);
        }

        /// <summary>A checkpoint saves the guest from the host's copy of it and keeps its own resume point; one that comes
        /// before any copy writes nothing. A copy of the character alone, which a kill's XP sends, leaves the bag as it was.</summary>
        [UnityTest]
        public IEnumerator The_hosts_checkpoint_saves_the_guests_own_copy_once_it_has_one()
        {
            SaveGame levelSeven = SaveMapper.Participant(new Inventory().Sack, Wallet.Empty,
                new CharacterState(ElementId.None, new XpLedger(7, 0f, 0, BaseStats.Zero, 0), new Inventory()), withSack: false);
            var extra = new[]
            {
                (Start + 20, Moment(MomentKind.CheckpointReached)),
                (Start + 80, GuestBag(2, 100, GuestRevision)),
                (Start + 90, Message(writer => ParticipantCodec.Write(writer, 1, GuestRevision + 5, false, levelSeven))),
                (Start + 100, Moment(MomentKind.CheckpointReached)),
            };

            // The guest's own run of this chapter, a stage further on than the host's.
            GameSession.Find().Progress.SetResume("fixture", 1, 0);
            yield return JoinRecording(Recording(extra));
            StageRunner runner = Object.FindAnyObjectByType<StageRunner>();
            Assert.That(runner.WakesAtChest, Is.False, "A guest at the start of a stage would be told a wipe leads to a chest.");
            yield return UntilFrames(() => _replica.RenderFrame >= Start + 60, "The guest never drew past the first checkpoint.");
            Assert.That(runner.WakesAtChest, Is.True, "Past a chest, the guest would be told a wipe leads to the start of the stage.");
            Assert.That(_store.Names(), Is.Empty,
                "The guest wrote a save before the host had sent it anything of its own — an empty stash over its file.");

            yield return UntilFrames(() => _driver.InventoryOf(1).Level == 7, "The guest's character never arrived.");
            PlayerInventory copy = _driver.InventoryOf(1);
            Assert.That(copy.Inventory.Items.Count, Is.EqualTo(2), "A copy of the character alone emptied the guest's sack.");
            Assert.That(copy.Wallet.Balance, Is.EqualTo(100));
            Assert.That(copy.Inventory.Sack.Revision, Is.EqualTo(GuestRevision), "A copy of the character alone moved the sack's revision.");

            yield return UntilFrames(() => _store.Names().Count > 0, "The host's checkpoint never wrote the guest's save.");
            SaveGame written = Written();
            Assert.That(written.Coins, Is.EqualTo(100), "The guest's save is not its copy from the host.");
            Assert.That(written.Sack.Length, Is.EqualTo(2));
            Assert.That(written.Story.ResumeChapterId, Is.EqualTo("fixture"), "The guest's own resume point was lost.");
            Assert.That(written.Story.ResumeStageIndex, Is.EqualTo(1), "The host's position was written over the guest's own resume point.");
            Assert.That(written.Story.ResumeCheckpointArena, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator A_chest_the_guest_closes_is_saved_again_from_the_copy_the_host_closes_it_behind()
        {
            // The guest closes at once and saves then, before the host has answered the close (and perhaps its last
            // press); the host's close arrives right behind the copy that answer forced, and is saved from.
            const int ClosedAt = OpenAt + 120;
            List<(int, byte[])> extra = ChestOpens();
            extra.Add((ClosedAt, GuestBag(1, 160, GuestRevision + 1)));
            extra.Add((ClosedAt, Events(ReplicatedEvent.OfScreen(1, (int)InteractionKind.Chest, false).At(ClosedAt))));
            yield return JoinRecording(Recording(extra));
            ScriptedCommandSource hands = TakeTheGuestsHands();
            yield return UntilFrames(() => _driver.TryGetOpenScreen(1, out _), "The guest's chest never opened.");
            yield return Steps(3);

            hands.Set(Vector2.zero, CommandButtons.Back);
            yield return Steps(2);
            hands.Release();
            yield return Steps(1);
            Assert.That(_driver.TryGetOpenScreen(1, out _), Is.False, "Back did not close the guest's chest.");
            Assert.That(Written().Coins, Is.EqualTo(100),
                "The host's last copy had already arrived, so the case proves nothing.");

            yield return UntilFrames(() => _driver.InventoryOf(1).Wallet.Balance == 160, "The host's last copy never arrived.");
            yield return Steps(2);
            Assert.That(Written().Coins, Is.EqualTo(160),
                "The guest's save is of the bag from before the host answered it.");
        }

        [UnityTest]
        public IEnumerator When_the_host_ends_the_match_cleanly_the_guest_saves_first()
        {
            // The host's "Return to chapters" is D52's clean exit, and so the guest's moment too (D61).
            List<(int, byte[])> extra = Bags();
            extra.Add((Start + 40, Message(writer => HandshakeCodec.WriteBare(writer, NetMessageKind.SessionEnd))));
            yield return JoinRecording(Recording(extra));
            yield return UntilFrames(() => SceneManager.GetActiveScene().name == NetSession.FrontendScene,
                "The host's end of the match never took the guest back to its front door.");

            Assert.That(Written().Coins, Is.EqualTo(100), "The host ended the match cleanly and the guest saved nothing (D61).");

            // The next match's pick brings what was just saved, re-read by the front door (D61).
            FrontendFlow flow = null;
            yield return UntilFrames(() => (flow = Object.FindAnyObjectByType<FrontendFlow>()) != null && flow.Lobby != null,
                "The guest's front door never became its lobby again.");
            int sentBefore = _playback.Sent.Count;
            flow.Lobby.Confirm();
            yield return null;
            yield return null;
            LobbyPick pick = Read(_playback.Sent, NetMessageKind.LobbyPick, LobbyCodec.ReadPick, sentBefore).Last();
            Assert.That(pick.Ready, Is.True, "The guest's lobby never sent its ready pick.");
            Assert.That(pick.Brought.Coins, Is.EqualTo(100), "The next match would bring an older save than the one just written.");
        }

        /// <summary>The guest's own pad out of the loop, a script in its place, speaking as Player 2.</summary>
        private ScriptedCommandSource TakeTheGuestsHands()
        {
            DisableDevices();
            return Drive(_driver.Characters.Ordered[1]);
        }

        /// <summary>Both players' inventories, then the guest's chest opening.</summary>
        private static List<(int, byte[])> ChestOpens()
        {
            List<(int, byte[])> extra = Bags();
            extra.Add((OpenAt, Events(ReplicatedEvent.OfScreen(1, (int)InteractionKind.Chest, true).At(OpenAt))));
            return extra;
        }

        /// <summary>Both players' inventories: the guest's two knives and 100 coins, the host's knife worn.</summary>
        private static List<(int, byte[])> Bags() => new List<(int, byte[])>
        {
            (Start + 10, GuestBag(2, 100, GuestRevision)),
            (Start + 10, PartnerWearing(Knife())),
        };

        /// <summary>The save the guest wrote.</summary>
        private SaveGame Written()
        {
            Assert.That(_store.TryRead("guest-menu", out string text), Is.True, "The guest saved nothing.");
            return SaveCodec.Decode(text).Save;
        }
    }
}
