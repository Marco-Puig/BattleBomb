using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Items;
using BattleBomb.Core.Movement;
using BattleBomb.Core.Players;
using BattleBomb.Core.Progression;
using BattleBomb.Core.Saves;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Combat;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World.Markers;
using BattleBomb.UI.Chest;
using BattleBomb.UI.Frontend;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// D45's second tripwire, this one for the chapter's wiring: the front door, the stage stream, the
    /// checkpoint save, the airlock hand-over, the wipe, the resume, and the end of the chapter.
    /// Like its loot-loop sibling it asks exactly one question — is anything completely broken? — and it
    /// is not a feel check and never will be.
    /// </summary>
    /// <remarks>
    /// A green EditMode suite cannot see a break in Gameplay wiring (D45): a move can be dead in the
    /// game while every one of its tests passes.
    /// <para>
    /// Two rules the suite lives by. First, it paces by <see cref="SimulationDriver.Frame"/> and
    /// not by render frames: a test run renders far faster than the fixed 60 Hz step, so a button
    /// set and released across two <c>yield return null</c>s can live and die inside one
    /// simulation step and never be sampled. Second, a screen holding the pause stops the step
    /// clock entirely, so every wait also carries a render-frame ceiling — otherwise the moment
    /// the results screen opens, a five-second check becomes a three-minute spin.
    /// </para>
    /// <para>
    /// The save goes to a <see cref="MemorySaveStore"/> the test owns and the session is destroyed
    /// after every case, so nothing here touches the player's disk or leaks a launch request into
    /// the next suite.
    /// </para>
    /// </remarks>
    public sealed class ChapterLoopSmokeTests : SmokeFixture
    {
        /// <summary>
        /// How far a player who was given no orders at all may be found from where they were
        /// left. Loose enough to absorb the crowding nudge two bodies give each other
        /// in passing, and still more than an order of magnitude under either teleport it exists
        /// to catch — both of which moved a player twelve units or more in a single step.
        /// </summary>
        private const float StoodStillTolerance = 0.5f;

        /// <summary>How far player one stops short of a downed partner to swing at them. Inside
        /// Heavy's authored reach so the swing lands, and wider than two <c>PersonalRadius</c> so
        /// the crowding nudge never touches the body a case is measuring.</summary>
        private const float SwingDistance = 1.4f;

        /// <summary>DefaultKit's Heavy reach, named here so a case that must land a swing can say
        /// out loud what it depends on rather than guessing at a distance.</summary>
        private const float HeavyReach = 2f;

        /// <summary>How far across the depth band player one steps to get out of their partner's
        /// lane. Comfortably wider than two personal radii and comfortably inside the band's
        /// three units, so the walk past never crowds and never hits the depth clamp.</summary>
        private const float LaneOffset = 2f;

        /// <summary>The starter knife — something real to carry through a wipe.</summary>
        private const int KnifeDefinitionId = 7;

        /// <summary>Data/Elements/Fire.asset's authored id — stage two's climate row names it.</summary>
        private const int FireElementId = 1;

        private const string SaveName = "smoke";
        private const string FrontendScene = "Frontend";
        private const string StageOneScene = "FixtureStage1";
        private const string StageTwoScene = "FixtureStage2";

        private GameSession _session;
        private const string DevElement = "BattleBomb/Dev/Element/";
        private CharacterActor _player;
        private PlayerInventory _bag;
        private ScriptedCommandSource _input;

        /// <summary>Player two, on the cases that join one; null on the rest. Given a source of
        /// its own but never a command — its whole job is to stand somewhere and stay there.</summary>
        private CharacterActor _partner;
        private ScriptedCommandSource _partnerInput;

        [UnitySetUp]
        public IEnumerator OpenTheFrontDoor()
        {
            _driver = null;
            _runner = null;
            _player = null;
            _bag = null;
            _input = null;
            _partner = null;
            _partnerInput = null;

            _session = NewSession(SaveName);

            yield return Boot();
        }

        // ── The front door ───────────────────────────────────────────────────────────

        /// <summary>
        /// The whole boot: a title screen with no save offers no Continue, choosing through it
        /// launches the fixture into the machine, the stage geometry streams in, and walking into
        /// the first checkpoint room writes the run to the store (D52).
        /// </summary>
        [UnityTest]
        public IEnumerator The_front_door_launches_the_fixture_and_the_first_checkpoint_saves()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false);

            Assert.That(_runner.Chapter, Is.Not.Null, "The runner launched no chapter at all.");
            Assert.That(_runner.Chapter.Id, Is.EqualTo("fixture"),
                "The machine is not running the chapter the front door asked for.");
            Assert.That(_runner.StageIndex, Is.Zero, "A fresh launch starts on the chapter's first stage.");
            Assert.That(_driver.Characters.Ordered.Count, Is.EqualTo(1),
                "Nobody joined slot two, so the machine must hold exactly one player (D51).");
            Assert.That(SceneManager.GetSceneByName(StageOneScene).isLoaded, Is.True,
                "The stage's geometry scene never streamed in behind the launch (D48).");

            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the first arena's gate never opened");

            CheckpointRoomMarker room = RoomAfter(0);
            yield return WalkToX(room.EntryX + 0.5f, "the first checkpoint room");
            yield return Until(() => _runner.Run.CheckpointArena == 0, "the checkpoint was never reached");

            SaveService saves = Object.FindAnyObjectByType<SaveService>();
            Assert.That(saves, Is.Not.Null, "The machine has no SaveService, so nothing can autosave.");
            Assert.That(saves.Writes, Is.GreaterThan(0), "Reaching a checkpoint wrote nothing (D52).");
            Assert.That(_store.Exists(SaveName), Is.True, "The autosave never reached the store.");

            SaveLoad load = SaveCodec.Decode(Blob());
            Assert.That(load.Ok, Is.True, $"The autosave cannot be read back: {load.Reason}.");
            Assert.That(load.Save.Story.ResumeChapterId, Is.EqualTo("fixture"),
                "The save does not know which chapter the run is in.");
            Assert.That(load.Save.Story.ResumeStageIndex, Is.Zero);
            Assert.That(load.Save.Story.ResumeCheckpointArena, Is.Zero,
                "The save must name the room just entered, or Continue lands somewhere else (D49).");
        }

        /// <summary>
        /// The dev element switch (an editor menu, BattleBomb/Dev/Element) is how each element's cast is seen live with
        /// the roster's one character. It changes the one player it names, and nothing it does reaches the save: the save
        /// files a character under its element, so a Fire hero saved while wearing Earth would be a new Earth hero on disk.
        /// </summary>
        [UnityTest]
        public IEnumerator The_dev_switch_changes_one_players_cast_and_never_reaches_the_save()
        {
#if UNITY_EDITOR
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            SaveService saves = Object.FindAnyObjectByType<SaveService>();
            saves.SaveNow();
            string before = Blob();
            Assert.That(before, Is.Not.Null.And.Not.Empty, "The launch wrote nothing to compare the switch against.");
            ElementId worn = _player.Element;

            Assert.That(UnityEditor.EditorApplication.ExecuteMenuItem(DevElement + "Player 1/Earth"), Is.True,
                "There is no dev switch that puts Player 1 in Earth.");
            Assert.That(_player.Element.Value, Is.EqualTo(3), "The dev switch did not put Player 1 in Earth.");
            Assert.That(_partner.Element, Is.EqualTo(worn), "Switching Player 1 changed Player 2 as well.");

            ParticleSystem rocks = FxOf(_player).transform.Find("Rocks").GetComponent<ParticleSystem>();
            yield return Press(CommandButtons.Magic);
            yield return Until(() => rocks.particleCount > 0, "Player 1 cast after the switch and no earth wall rose");

            Assert.That(UnityEditor.EditorApplication.ExecuteMenuItem(DevElement + "Player 2/Ice"), Is.True,
                "There is no dev switch that puts Player 2 in Ice.");
            Assert.That(_partner.Element.Value, Is.EqualTo(2), "The dev switch did not put Player 2 in Ice.");
            Assert.That(_player.Element.Value, Is.EqualTo(3), "Switching Player 2 changed Player 1 as well.");

            Assert.That(UnityEditor.EditorApplication.ExecuteMenuItem("BattleBomb/Dev/Look/5"), Is.True, "There is no dev switch to look 5.");
            Assert.That(FxOf(_player).LookOf(_player.WeaponRank), Is.EqualTo(5), "The dev switch brought Player 1 another look.");
            Assert.That(FxOf(_partner).LookOf(_partner.WeaponRank), Is.EqualTo(5), "The dev switch brought Player 2 another look.");

            saves.SaveNow();
            Assert.That(Blob(), Is.EqualTo(before),
                "A save after the dev switch reached the store, filing a Fire hero as an Earth one.");

            UnityEditor.EditorApplication.ExecuteMenuItem(DevElement + "Player 1/Fire");
            Assert.That(_player.Element, Is.EqualTo(worn), "Player 1 could not be switched back.");
#else
            Assert.Ignore("The dev element switch is an editor menu.");
            yield break;
#endif
        }

        // ── The airlock ──────────────────────────────────────────────────────────────

        /// <summary>
        /// The milestone's marquee feature (D48), and until now covered only by hand: the last
        /// checkpoint room is a loading airlock, the next stage streams in behind it while the
        /// players stand in it, walking out hands the machine over, and the stage behind them
        /// goes with its scene. Then D49's other half — a wipe with no checkpoint behind it
        /// restarts the stage at its own spawn, and takes none of the loot with it.
        /// </summary>
        [UnityTest]
        public IEnumerator The_airlock_hands_the_machine_over_and_a_wipe_keeps_the_loot()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false);
            yield return ClearInto(theRoomAfterArena: 0);

            ArenaMarker second = Arena(1);
            yield return WalkToX(second.MinX + 1f, "the second arena");
            yield return Until(() => _runner.Run.ArenaIndex == 1, "the second arena never began");
            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the second arena's gate never opened");

            CheckpointRoomMarker last = RoomAfter(1);
            yield return WalkToX(last.EntryX + 0.5f, "the last checkpoint room");
            yield return Until(() => _runner.Run.IsAirlock, "the last room never became the airlock");
            yield return Until(() => SceneManager.GetSceneByName(StageTwoScene).isLoaded,
                "the next stage never streamed in behind the airlock");

            // Something to keep across the wipe, taken through the real command pipe.
            _driver.SpawnDebugDrop(
                _player.Position + new Vector3(0.8f, 0f, 0f),
                _driver.RollDebugItem(KnifeDefinitionId, 2.2f));
            yield return null;
            Assert.That(_driver.Pickups.Count, Is.GreaterThan(0), "The debug drop never landed.");

            int before = _bag.Inventory.SlotsUsed;
            yield return WalkTo(_driver.Pickups[0].Position, "the drop");
            yield return Press(CommandButtons.Light);
            yield return Until(() => _bag.Inventory.SlotsUsed > before, "the grab never landed");
            int kept = _bag.Inventory.SlotsUsed;

            // Out through the exit: the clamp has to reach into the stage that just landed, or
            // this walk stops dead at a door that will not open.
            StageExitMarker door = InStage<StageExitMarker>();
            yield return WalkToX(door.X - 1f, "the stage exit");
            yield return Press(CommandButtons.Magic);
            yield return WalkToX(door.X + 1f, "past the stage exit");
            yield return Until(() => _runner.StageIndex == 1, "the machine never handed over to the next stage");
            Assert.That(Alive(FxOf(_player), "Mark"), Is.Not.Empty, "The cast at the exit left no mark on the floor as the stage changed.");

            // The finished stage stays drawn while the camera still shows it: from the next stage's first
            // arena it does, at the left of the frame. SameStepRemovalSmokeTests holds it to going once passed.
            yield return LeftStage.LoadedOnlyWhileShown(StageOneScene,
                "the finished stage is still loaded though the camera has passed it");
            yield return Until(() => Alive(FxOf(_player), "Mark").Count == 0, "the mark on the floor outlived the stage it was left in");

            // The stage the run is now on is the one the chapter asset names, with its own
            // numbers, and the airlock hand-over has set the driver's encounter to match — this
            // reads driver.Encounter directly rather than re-deriving what the wiring was
            // supposed to produce, which is the only thing that actually proves FinishStage
            // called SetEncounter and not just OnStageReady.
            StageSpec stage = _runner.Run.Spec;
            Assert.That(stage.Id, Is.EqualTo("fixture-2"), "The hand-over kept the old stage's spec.");
            EncounterInputs effective = _driver.Encounter;
            Assert.That(effective.LevelStamp, Is.EqualTo(6), "Stage two's level stamp on Normal (D50).");
            Assert.That(effective.LootProgress, Is.EqualTo(3f), "Stage two's loot progress (D23/D50).");
            Assert.That(effective.Climate.For(new ElementId(FireElementId)), Is.EqualTo(1.25f).Within(0.001f),
                "Stage two's Fire climate multiplier (D41/D50) — the hand-over, not just the first adoption, must set it.");

            // The wipe (D49). Walk away from the spawn first so the reset has somewhere to move
            // the player back from, then take everyone down at once.
            Vector3 home = InStage<PlayerSpawnMarker>().PositionFor(0);
            yield return WalkToX(home.x + 4f, "somewhere past the stage spawn");
            _driver.DebugDownPlayers();
            yield return Until(
                () => !_player.Condition.IsDown && Vector3.Distance(_player.Position, home) < 2f,
                "the wipe never stood the player back up at the stage spawn");

            Assert.That(_bag.Inventory.SlotsUsed, Is.EqualTo(kept),
                "A wipe confiscated loot. D49 keeps it: it was never the run's to take back.");
            Assert.That(_runner.Run.ArenaIndex, Is.Zero,
                "No checkpoint had been reached in this stage, so a wipe restarts it at its first arena.");
        }

        /// <summary>
        /// D49: "you will respawn at your most recent checkpoint or shopkeeper
        /// and have a chance to try to upgrade and equip stuff to go again." A run that came back
        /// <see cref="StagePhase.Fighting"/> in the arena past the room would spend that chance
        /// before the players stood up — its waves spawn while they are still in the room, and the
        /// clamp holding the room open for them holds those enemies in it too. So the wipe lands
        /// standing <em>in</em> the room, with nothing coming.
        /// </summary>
        [UnityTest]
        public IEnumerator A_wipe_stands_the_players_up_in_the_room_with_nothing_spawning()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false);
            yield return ClearInto(theRoomAfterArena: 0);

            CheckpointRoomMarker room = RoomAfter(0);
            Vector3 respawn = room.RespawnPosition;

            // Out of the room and into the fight past it, so the wipe has somewhere to come back from.
            ArenaMarker second = Arena(1);
            yield return WalkToX(second.MinX + 1f, "the second arena");
            yield return Until(() => _runner.Run.ArenaIndex == 1, "the second arena never began");

            _driver.DebugDownPlayers();
            yield return Until(() => !_player.Condition.IsDown, "the wipe never stood the player back up");

            Assert.That(_runner.Run.ArenaIndex, Is.Zero,
                "A wipe goes back to the arena the last checkpoint room follows (D49).");
            Assert.That(_runner.Phase, Is.EqualTo(StagePhase.AtCheckpoint),
                "A wipe comes back standing in the checkpoint room, not fighting in the arena past it (D49).");
            Assert.That(_runner.Run.Alive, Is.Zero,
                "Enemies are alive in the room the players just respawned in (D49).");
            Assert.That(Vector3.Distance(_player.Position, respawn), Is.LessThan(2f),
                "The wipe put the player somewhere other than the room's respawn point.");
        }

        // ── The couch ────────────────────────────────────────────────────────────────

        /// <summary>
        /// Guards a co-op bug. A player standing still in
        /// the arena was flung to the checkpoint room's edge — about fifteen units, the whole
        /// width of the arena plus the doorway — in a single simulation step, the instant their
        /// partner walked into the room without them.
        /// </summary>
        /// <remarks>
        /// The cause is worth stating in full, because the shape of it will come back. The
        /// checkpoint transition fires on <em>any</em> player reaching the room (it has to: a
        /// couch where one player must wait at the door for the other is a couch that deadlocks),
        /// and the version that shipped also raised the clamp's lower bound to the room's edge
        /// when it fired. <c>ArenaBounds.ClampHorizontal</c> is a <c>Mathf.Clamp</c> applied to
        /// every character every step, so raising the floor under someone does not walk them
        /// anywhere — it puts them there, in one step, at no speed. Measured before the fix:
        /// −7.5 to 8.0.
        /// <para>
        /// This is exactly the class of bug D45 exists for. Every rule involved is correct on
        /// paper and the whole EditMode suite is green through it; the break is two correct
        /// pieces of wiring meeting, and it takes a second body in the world to see at all —
        /// which is why nothing in this gate saw it until now.
        /// </para>
        /// </remarks>
        [UnityTest]
        public IEnumerator A_partner_left_in_the_arena_is_not_flung_when_the_other_reaches_the_room()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the first arena's gate never opened");

            // Player two is given no orders for the rest of this test. Everything below is
            // player one walking away from them.
            yield return StepOutOfTheirLane();

            CheckpointRoomMarker room = RoomAfter(0);
            Vector3 stayed = _partner.Position;
            Assert.That(stayed.x, Is.LessThan(room.MinX - 1f),
                "Player two has to still be back in the arena for this to mean anything — the "
                + $"room starts at x={room.MinX:F2} and they are at x={stayed.x:F2}.");

            yield return WalkToX(room.EntryX + 0.5f, "the first checkpoint room");
            yield return Until(() => _runner.Run.CheckpointArena == 0, "the checkpoint was never reached");
            yield return Steps(30);

            float moved = Vector3.Distance(stayed, _partner.Position);
            Assert.That(moved, Is.LessThan(StoodStillTolerance),
                $"Player two was standing still in the arena and moved {moved:F2} units "
                + $"(x {stayed.x:F2} → {_partner.Position.x:F2}) because player one walked into "
                + "the checkpoint room. Reaching a checkpoint must leave the cleared arena open "
                + "behind the players: the clamp is applied every step, so raising its floor to "
                + "the room's edge teleports whoever is behind it rather than walking them (D48).");
        }

        /// <summary>
        /// Guards a second co-op bug. A body on the floor of the checkpoint room
        /// slid out of it on its own — 11.6 to 14.0, through the doorway and into the arena — the
        /// moment the surviving partner walked out, because the check that closes the room behind
        /// them counted only players still standing.
        /// </summary>
        /// <remarks>
        /// D53 exempts a downed body from the horizontal clamp outright, so nothing can drag it
        /// anywhere and the room does not wait for it: <c>_roomBehind</c> counts the living, the room closes
        /// behind the survivor, and the body lies there through it. Were the exemption ever lost,
        /// this case would go red.
        /// <para>
        /// The room only becomes "the room behind" on a wipe or a resume — walking forward
        /// through a checkpoint does not open it — so this case has to come through the wipe to
        /// exist at all. That is also the state a real one happens in: someone goes down, the
        /// other keeps going.
        /// </para>
        /// </remarks>
        [UnityTest]
        public IEnumerator A_downed_partner_is_not_dragged_out_of_the_room_when_the_other_leaves()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            yield return ClearInto(theRoomAfterArena: 0);

            // The wipe, which is what puts the room behind them and stands them both up in it.
            _driver.DebugDownPlayers();
            yield return Until(
                () => !_player.Condition.IsDown && !_partner.Condition.IsDown,
                "the wipe never stood both players back up");
            Assert.That(_runner.Phase, Is.EqualTo(StagePhase.AtCheckpoint),
                "The wipe did not come back standing in the checkpoint room (D49).");

            // Both stood up side by side in the room, and player one has to get past their
            // partner to leave it. Going round rather than through keeps the crowding nudge out
            // of a measurement that is about a body nobody touched.
            yield return StepOutOfTheirLane();
            yield return WalkToX(_partner.Position.x + 2f, "past their partner");

            // Now player two alone goes down. One player still standing means no second wipe:
            // the body simply lies there while its partner walks off.
            _driver.DebugDownPlayer(_partner.PlayerId.Value);
            yield return Steps(15);
            Assert.That(_partner.Condition.IsDown, Is.True,
                "Player two would not stay down, so there is no body to leave behind.");

            ArenaMarker second = Arena(1);
            Vector3 body = _partner.Position;
            Assert.That(body.x, Is.LessThan(second.MinX - 1f),
                "The body has to be inside the room for this to mean anything — the arena past "
                + $"it starts at x={second.MinX:F2} and the body is at x={body.x:F2}.");

            yield return WalkToX(second.MinX + 1f, "the second arena");
            yield return Until(() => _runner.Run.ArenaIndex == 1, "the second arena never began");
            yield return Steps(30);

            float slid = Vector3.Distance(body, _partner.Position);
            Assert.That(slid, Is.LessThan(StoodStillTolerance),
                $"A downed player slid {slid:F2} units out of the checkpoint room on their own "
                + $"(x {body.x:F2} → {_partner.Position.x:F2}) because their partner walked into "
                + "the next arena. A downed body is exempt from the arena clamp (D53), so nothing "
                + "the survivor does by walking away can move it — and before that exemption "
                + "existed, closing the room on the living is what dragged it through the "
                + "doorway (D49).");
        }

        /// <summary>
        /// The hole the first pass at D53 left, and the reason it needed a test of its own: the
        /// clamp exemption pins a body against the arena's floor moving, and answers nothing that
        /// hands the body velocity. A partner's swing did exactly that — <c>CollectCandidates</c>
        /// adds every other player unconditionally, and the partner branch shoved whatever it
        /// found, so a Heavy into a corpse set it moving at the attack's full 9 m/s while it
        /// stayed down. Enough swings in one direction walk a body forward, which is abandoning
        /// your partner made free again, one swing at a time.
        /// </summary>
        /// <remarks>
        /// Every other D53 case measures a body nobody touches. So this one
        /// touches it deliberately, and asserts on both halves — that the swing genuinely landed
        /// (through <see cref="SimulationDriver.HitLanded"/>, so a reach change can never turn
        /// this into a test that passes by missing) and that the body did not move anyway.
        /// <para>
        /// Heavy, not Light: beside a downed partner, Light is the revive channel (D17/D25), so it
        /// is the one button that cannot express this. Heavy also carries the biggest knockback in
        /// the kit, which is what makes the failure unmissable — 9 m/s against a tolerance of half
        /// a unit. The walk stops a comfortable unit and a half away: inside Heavy's reach of 2,
        /// and outside the twice-<c>PersonalRadius</c> crowding nudge, so the only thing that
        /// could move the body is the swing itself.
        /// </para>
        /// </remarks>
        [UnityTest]
        public IEnumerator A_downed_partner_is_not_shoved_by_their_partners_swing()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the first arena's gate never opened");

            _driver.DebugDownPlayer(_partner.PlayerId.Value);
            yield return Steps(15);
            Assert.That(_partner.Condition.IsDown, Is.True,
                "Player two would not stay down, so there is no body to swing at.");

            // Up to the body from the left, and into its lane — a swing is a shape in depth as
            // well as in x, and the couch spawns a lane apart, so a walk that only closed the x
            // gap would swing behind the body and prove nothing.
            Vector3 stand = _partner.Position;
            stand.x -= SwingDistance;
            yield return WalkTo(stand, "swinging range of their downed partner");
            yield return Steps(30);

            float gap = Vector3.Distance(_partner.Position, _player.Position);
            Assert.That(gap, Is.LessThan(HeavyReach),
                $"The swing has to be able to reach the body: it is {gap:F2} units away and Heavy "
                + $"reaches {HeavyReach:F2}.");

            int shovesAtTheBody = 0;
            System.Action<HitEvent> count = e =>
            {
                if (e.IsPartner && ReferenceEquals(e.Target, _partner))
                {
                    shovesAtTheBody++;
                }
            };

            _driver.HitLanded += count;
            Vector3 body = _partner.Position;
            for (int swing = 0; swing < 3; swing++)
            {
                yield return Press(CommandButtons.Heavy);
                yield return Steps(45);
            }

            _driver.HitLanded -= count;

            Assert.That(shovesAtTheBody, Is.GreaterThan(0),
                "No swing ever connected with the downed partner, so this case proves nothing. "
                + "The walk stopped somewhere Heavy cannot reach, or Heavy stopped resolving "
                + "against partners at all.");

            float moved = Vector3.Distance(body, _partner.Position);
            Assert.That(moved, Is.LessThan(StoodStillTolerance),
                $"A downed player was shoved {moved:F2} units by their partner's swing "
                + $"(x {body.x:F2} -> {_partner.Position.x:F2}) across {shovesAtTheBody} landed "
                + "hits. A body on the floor takes neither damage nor knockback (D21/D53): the "
                + "clamp exemption only stops the arena moving a body, so anything that hands it "
                + "velocity walks it forward one swing at a time and D53 is undone.");
        }

        /// <summary>
        /// Guards a co-op bug (D53). A downed
        /// partner was dragged forward one arena at a time — instantly, about an arena's width,
        /// with no walk — as the survivor advanced, because the clamp that is the gate was applied
        /// to every body including the ones on the floor.
        /// </summary>
        /// <remarks>
        /// Same mechanism as the two cases above, pointing the other way: those are about the
        /// clamp reaching <em>back</em> for somebody, this is about it sweeping <em>forward</em>
        /// over a body that should be left where it fell. It walks the whole of D53 in one pass,
        /// because the parts only mean anything together — the body stays put, the room the
        /// survivor walks into alone opens but banks nothing, nobody is stood back up by reaching
        /// it, and the wipe goes back past it. A run where the body stayed put but the room still
        /// banked would look fixed and would still have made abandoning a partner free, which is
        /// the half of the report that is not about the visual glitch.
        /// </remarks>
        [UnityTest]
        public IEnumerator A_downed_partner_is_left_where_they_fell_when_the_survivor_advances()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the first arena's gate never opened");

            // Player two is given no orders for the rest of this test; player one walks away from
            // them. Going round rather than through keeps the crowding nudge out of a measurement
            // that is about a body nobody touched.
            yield return StepOutOfTheirLane();

            // Down where they stand, in the first arena. One player still up means no wipe: the
            // body simply lies there while its partner presses on.
            _driver.DebugDownPlayer(_partner.PlayerId.Value);
            yield return Steps(15);
            Assert.That(_partner.Condition.IsDown, Is.True,
                "Player two would not stay down, so there is no body to leave behind.");

            ArenaMarker second = Arena(1);
            Vector3 body = _partner.Position;
            Assert.That(body.x, Is.LessThan(second.MinX - 1f),
                "The body has to be behind the arena ahead for this to mean anything — that "
                + $"arena starts at x={second.MinX:F2} and the body is at x={body.x:F2}.");

            // Into the checkpoint room alone. It opens — the chest is in it and the stage behind
            // it streams from it — and it banks nothing.
            CheckpointRoomMarker room = RoomAfter(0);
            yield return WalkToX(room.EntryX + 0.5f, "the first checkpoint room");
            yield return Until(() => _runner.Phase == StagePhase.AtCheckpoint,
                "the checkpoint room never opened for the surviving player");
            Assert.That(_runner.Run.CheckpointArena, Is.EqualTo(-1),
                "The room banked itself with a partner on the floor, so a wipe would come back "
                + "here rather than to the last room the couch was whole in (D53).");
            Assert.That(_partner.Condition.IsDown, Is.True,
                "Reaching a checkpoint room stood the downed partner back up. D53 chose the harsh "
                + "reading over that one: press on alone and they are out of the run until a wipe.");

            // And out into the next arena, which is the crossing that moves the clamp past the
            // body — and, before D53, took the body with it.
            yield return WalkToX(second.MinX + 1f, "the second arena");
            yield return Until(() => _runner.Run.ArenaIndex == 1, "the second arena never began");
            yield return Steps(30);

            float dragged = Vector3.Distance(body, _partner.Position);
            Assert.That(dragged, Is.LessThan(StoodStillTolerance),
                $"A downed player was dragged {dragged:F2} units forward "
                + $"(x {body.x:F2} → {_partner.Position.x:F2}) because their partner advanced an "
                + "arena. The arena clamp is a Mathf.Clamp applied to every body every step, so "
                + "moving its floor does not walk a body anywhere — it puts it there. A downed "
                + "player is exempt from it and stays exactly where they fell (D53).");

            // The wipe, which is the only thing that gets the partner back. It goes to the room
            // the run banked — none — and not to the one the survivor walked into alone, so both
            // of them stand up back at the stage's own spawn, behind that room.
            _driver.DebugDownPlayers();
            yield return Until(
                () => !_player.Condition.IsDown && !_partner.Condition.IsDown,
                "the wipe never stood both players back up");

            Assert.That(_runner.Run.ArenaIndex, Is.Zero,
                "The wipe came back past the first arena, so the room the survivor walked into "
                + "alone became the wipe point after all (D53).");
            Assert.That(_player.Position.x, Is.LessThan(room.EntryX),
                "The wipe stood the players up in the room they never banked. The run rewound "
                + $"behind it (the room starts at x={room.EntryX:F2}), and a respawn home that "
                + "moved with the walk-in would leave them somewhere the run does not think they "
                + "are (D53).");
        }

        // ── Continue ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// A save on disk offers Continue, and Continue resumes where the save says — the stage,
        /// its geometry, the checkpoint room inside it, and the couch's one shared wallet
        /// (D51/D52). Resuming into the wrong stage is the failure that costs a player their
        /// evening rather than their attempt.
        /// </summary>
        /// <remarks>
        /// The resume lands <em>at a checkpoint</em> rather than at the stage's plain spawn,
        /// because D49 makes a resume and a wipe the same boundary and the bug behind
        /// <see cref="A_wipe_stands_the_players_up_in_the_room_with_nothing_spawning"/> was
        /// reported as hitting "a wipe or a resume" identically: a run that came back
        /// <see cref="StagePhase.Fighting"/> in the arena past the room spawns its waves while
        /// the players are still standing in it, and the clamp holding the room open for them
        /// holds those enemies in it too. Only the wipe half of that was pinned; this is the
        /// other half, and it is the literal repro from the report.
        /// </remarks>
        [UnityTest]
        public IEnumerator Continue_resumes_the_stage_and_the_wallet_the_save_names()
        {
            // The last stage's only checkpoint room is the one after its final arena — the
            // fixture authors no other, and a room the stage has no marker for would be a
            // resume point nobody could stand in.
            const int ResumeCheckpointArena = 2;

            var progress = new StoryProgress();
            progress.SetResume("fixture", 1, ResumeCheckpointArena);
            SaveGame seeded = SaveMapper.Capture(
                new Sack(), new Wallet(77), new CharacterState[0], progress);
            _store.Write(SaveName, SaveCodec.Encode(seeded));

            yield return Boot();
            yield return LaunchFromTheFrontDoor(expectContinue: true);

            Assert.That(_runner.StageIndex, Is.EqualTo(1), "Continue did not resume at the saved stage.");
            Assert.That(SceneManager.GetSceneByName(StageTwoScene).isLoaded, Is.True,
                "The resumed stage's geometry is not the one that streamed in.");
            Assert.That(_bag.Wallet.Balance, Is.EqualTo(77),
                "The saved wallet never came back into the machine (D51).");

            Assert.That(_runner.Run.CheckpointArena, Is.EqualTo(ResumeCheckpointArena),
                "Continue did not resume at the checkpoint the save names (D49).");
            Assert.That(_runner.Run.ArenaIndex, Is.EqualTo(ResumeCheckpointArena),
                "A resume comes back at the arena its checkpoint room follows (D49).");
            Assert.That(_runner.Phase, Is.EqualTo(StagePhase.AtCheckpoint),
                "A resume comes back standing in the checkpoint room, not fighting in the arena "
                + "past it (D49).");
            Assert.That(_runner.Run.Alive, Is.Zero,
                "Enemies are alive in the room the players just resumed into (D49).");

            CheckpointRoomMarker room = RoomAfter(ResumeCheckpointArena);
            Assert.That(Vector3.Distance(_player.Position, room.RespawnPosition), Is.LessThan(2f),
                "The resume put the player somewhere other than the room's respawn point.");
        }

        // ── The lifecycle two ────────────────────────────────────────────────────────

        /// <summary>
        /// The guard that keeps a save alive, walked end to end (D52). A file this build read and
        /// <em>refused</em> — written by a newer version, or corrupt — is somebody's whole save
        /// sitting on disk in a shape we merely failed to parse, and the session that refused it
        /// starts with an empty stash. Autosaving that emptiness back would destroy the file
        /// within a minute of play, silently, after the player had done nothing but open the game
        /// once with the wrong build. So a refusal stops every write for the run, and the file is
        /// still byte-for-byte what it was when the run reached its first checkpoint.
        /// </summary>
        /// <remarks>
        /// The counterpart — a session with no save at all writing normally — is
        /// <see cref="The_front_door_launches_the_fixture_and_the_first_checkpoint_saves"/>.
        /// Together they are the two sides of <c>SaveService.CanWrite</c>, which had no runtime
        /// coverage at all: a guard that never fires and a guard that always fires look identical
        /// from EditMode.
        /// </remarks>
        [UnityTest]
        public IEnumerator A_refused_save_is_never_written_over()
        {
            string untouchable = SaveCodec.Encode(SaveGame.Fresh().WithVersion(SaveCodec.CurrentVersion + 1));
            _store.Write(SaveName, untouchable);

            yield return Boot();
            yield return LaunchFromTheFrontDoor(expectContinue: false);

            SaveService saves = Object.FindAnyObjectByType<SaveService>();
            Assert.That(saves, Is.Not.Null, "The machine has no SaveService.");
            Assert.That(saves.WritingBlocked, Is.True,
                "A save this build refused did not block writing, so the next checkpoint overwrites it (D52).");

            // The service says so once per run, loudly, and this is the assertion that it does.
            LogAssert.Expect(LogType.Error, new Regex("refusing to autosave"));

            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the first arena's gate never opened");
            CheckpointRoomMarker room = RoomAfter(0);
            yield return WalkToX(room.EntryX + 0.5f, "the first checkpoint room");
            yield return Until(() => _runner.Run.CheckpointArena == 0, "the checkpoint was never reached");

            Assert.That(saves.Writes, Is.Zero, "A refused save was written over at the first checkpoint (D52).");
            Assert.That(Blob(), Is.EqualTo(untouchable), "The refused file on disk was modified.");
        }

        /// <summary>
        /// The chapter ends, and the results screen that ends it never leaks the pause it holds.
        /// This is the only test that walks a whole chapter to its last exit, so it is also the
        /// only proof that a chapter can be finished at all: the final stage has no stage behind
        /// its exit, and that path — preload asked for a stage that does not exist, clamp stopping
        /// exactly on the exit line — exists nowhere else in the suite.
        /// </summary>
        /// <remarks>
        /// The leak is the failure worth pinning: <see cref="ResultsScreen"/> takes a counted hold
        /// on the driver's pause while it is up, and the object may be disabled and never come
        /// back. A hold left behind is a frozen game with no menu on screen — unrecoverable for
        /// the player, invisible to every EditMode test, and exactly the kind of lifecycle gap
        /// this milestone already shipped a bug from.
        /// </remarks>
        [UnityTest]
        public IEnumerator The_chapter_ends_and_the_results_screen_gives_its_pause_back()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false);

            // Stage one, both arenas, out through the airlock.
            yield return ClearInto(theRoomAfterArena: 0);
            yield return WalkToX(Arena(1).MinX + 1f, "the second arena");
            yield return Until(() => _runner.Run.ArenaIndex == 1, "the second arena never began");
            yield return ClearInto(theRoomAfterArena: 1);
            yield return WalkToX(InStage<StageExitMarker>().X + 1f, "past the first stage's exit");
            yield return Until(() => _runner.StageIndex == 1, "the machine never handed over to the second stage");

            // Stage two: three arenas, then its own last room.
            for (int arena = 1; arena < _runner.Run.Spec.ArenaCount; arena++)
            {
                yield return Until(() => _runner.Phase == StagePhase.GateOpen,
                    $"the gate out of arena {arena} never opened");
                yield return WalkToX(Arena(arena).MinX + 1f, $"arena {arena + 1} of the second stage");
                yield return Until(() => _runner.Run.ArenaIndex == arena, $"arena {arena + 1} never began");
            }

            yield return ClearInto(theRoomAfterArena: _runner.Run.Spec.ArenaCount - 1);

            ResultsScreen results = Object.FindAnyObjectByType<ResultsScreen>();
            Assert.That(results, Is.Not.Null, "The machine has no ResultsScreen, so a chapter cannot end.");

            // The last exit has nothing behind it, so the clamp stops on the line exactly and a
            // walk *to* a point past it would never arrive. Steer, and wait for the ending.
            StageExitMarker last = InStage<StageExitMarker>();
            yield return PushToX(last.X + 4f, () => results.IsOpen, "the end of the chapter");

            Assert.That(results.IsOpen, Is.True, "Walking out of the last stage did not end the chapter.");
            Assert.That(_driver.PausedForScreen, Is.True,
                "The results screen is up and the world is still running underneath it.");

            // A pressed the moment the results come up is not a way out: they stay up long enough
            // to be read, so a mashed A cannot skip a NOT SAVED warning.
            yield return TapWhilePaused(CommandButtons.Confirm);
            Assert.That(SceneManager.GetActiveScene().name, Is.Not.EqualTo(FrontendScene),
                "A pressed as the results came up left them before they could be read.");

            results.enabled = false;
            yield return null;
            Assert.That(_driver.PausedForScreen, Is.False,
                "A disabled results screen kept the pause. That is a frozen game with no menu on "
                + "screen, and the player cannot recover from it.");

            results.enabled = true;
            yield return null;
            Assert.That(_driver.PausedForScreen, Is.True,
                "The results screen came back up over a world nobody stopped.");

            // Escape on the results is Back inside a menu (D57): it must not open the settings
            // hidden behind them, where the next A would flip a setting on its way out.
            SettingsMenu settings = Object.FindAnyObjectByType<SettingsMenu>();
            Assert.That(settings, Is.Not.Null, "The machine has no SettingsMenu.");
            yield return TapWhilePaused(CommandButtons.Back | CommandButtons.Pause);
            Assert.That(settings.IsOpen, Is.False, "Escape on the results screen opened the settings under it.");

            // Past the dwell, A leaves once every hand is off the buttons — the only way out on a pad.
            if (_partnerInput != null)
            {
                _partnerInput.Release();
            }

            yield return new WaitForSecondsRealtime(0.8f);
            yield return TapWhilePaused(CommandButtons.Confirm);
            for (int guard = 0; guard < FrameCeiling && SceneManager.GetActiveScene().name != FrontendScene; guard++)
            {
                yield return null;
            }

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(FrontendScene),
                "A on the results screen did not go back to the front door.");
        }

        /// <summary>
        /// The camera is fixed side-on (D15): it pans and pulls back to keep both players in frame, and
        /// never turns. Aiming it at the frame's focus while its position is still damped toward that
        /// frame yawed the whole stage a few degrees every time the players walked.
        /// </summary>
        [UnityTest]
        public IEnumerator The_camera_follows_two_players_without_ever_turning()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the first arena's gate never opened");
            Transform view = Camera.main.transform;
            Quaternion start = view.rotation;
            Vector3 from = view.position;
            float turned = 0f;
            float moved = 0f;
            float pulledBack = 0f;

            var walks = new[]
            {
                (Vector2.right, Vector2.right),
                (Vector2.left, Vector2.left),
                (Vector2.right, Vector2.left),
                (Vector2.left, Vector2.right),
            };
            foreach ((Vector2 one, Vector2 two) in walks)
            {
                _input.Set(one, CommandButtons.None);
                _partnerInput.Set(two, CommandButtons.None);
                int until = _driver.Frame + 100;
                for (int guard = 0; guard < FrameCeiling && _driver.Frame < until; guard++)
                {
                    yield return null;
                    turned = Mathf.Max(turned, Quaternion.Angle(start, view.rotation));
                    Vector3 shift = view.position - from;
                    moved = Mathf.Max(moved, Mathf.Abs(shift.x));
                    pulledBack = Mathf.Max(pulledBack, -shift.z);
                }
            }

            _input.Release();
            _partnerInput.Release();
            Assert.That(moved, Is.GreaterThan(1f), $"The camera only panned {moved:F2} following two walking players.");
            Assert.That(pulledBack, Is.GreaterThan(0.5f), $"The camera only pulled back {pulledBack:F2} as the players walked apart.");
            Assert.That(turned, Is.LessThan(0.01f), $"The camera turned {turned:F2}° as the players walked; it should only pan and zoom.");
        }

        /// <summary>
        /// The first thing a player sees is the start of the first stage, so it must be castle, not
        /// the dark surround behind it: from the spawn, where the camera stops furthest left, every
        /// point it sees lands on the stage's drawn floor, wall or doorway; and the drawn floor lies
        /// under every place a player can stand, from the stage's start to its exit. The strip in
        /// front of the floor's front edge waits on its own art (the floor's lip) and is not judged.
        /// </summary>
        [UnityTest]
        public IEnumerator From_the_spawn_the_camera_sees_the_castle_not_the_void()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            yield return Steps(60);

            Scene stage = SceneManager.GetSceneByName(StageOneScene);
            var drawn = new List<Renderer>();
            foreach (GameObject root in stage.GetRootGameObjects())
            {
                drawn.AddRange(root.GetComponentsInChildren<Renderer>());
            }

            const float FloorFront = -4.05f;
            Camera view = Camera.main;
            var voids = new List<string>();
            for (int i = 0; i <= 16; i++)
            {
                for (int j = 0; j <= 9; j++)
                {
                    Ray ray = view.ViewportPointToRay(new Vector3(i / 16f, j / 9f, 0f));
                    Renderer first = FirstFlatHit(ray, drawn, out Vector3 at);
                    if ((first == null || first.name.StartsWith("surround")) && at.z > FloorFront)
                    {
                        voids.Add($"{(first != null ? first.name : "nothing")} at ({at.x:F1}, {at.y:F1}, {at.z:F1})");
                    }
                }
            }

            Assert.That(voids, Is.Empty, $"From the spawn the camera sees void at {voids.Count} points, first: {string.Join("; ", voids.GetRange(0, Mathf.Min(6, voids.Count)))}");

            var bare = new List<string>();
            for (float x = _driver.Bounds.MinX; x <= 40f; x += 0.5f)
            {
                for (float z = -3f; z <= 3f; z += 1f)
                {
                    Renderer under = FirstFlatHit(new Ray(new Vector3(x, 20f, z), Vector3.down), drawn, out _);
                    if (under == null || under.name.StartsWith("surround"))
                    {
                        bare.Add($"({x:F1}, {z:F0})");
                    }
                }
            }

            Assert.That(bare, Is.Empty, $"No drawn floor under {bare.Count} places a player can stand, first: {string.Join(" ", bare.GetRange(0, Mathf.Min(12, bare.Count)))}");

            // Below the floor's front edge, near and at the camera's widest, there is beam and then its dark.
            var gaps = new List<string>();
            foreach (float back in new[] { 0f, 12f })
            {
                Vector3 eye = view.transform.position - view.transform.forward * back;
                for (float x = _driver.Bounds.MinX - 8f; x < 39.9f; x += 0.5f)
                {
                    for (float y = 0.01f; y > -8f; y -= 0.5f)
                    {
                        Renderer edge = FirstFlatHit(new Ray(eye, new Vector3(x, y, FloorFront) - eye), drawn, out _);
                        if (edge == null || edge.name != (y > -3.45f ? "floor-lip" : "surround-front"))
                        {
                            gaps.Add($"{(edge != null ? edge.name : "nothing")} at ({x:F1}, {y:F1})");
                        }
                    }
                }
            }

            Assert.That(gaps, Is.Empty, $"The floor's edge is open at {gaps.Count} points, first: {string.Join("; ", gaps.GetRange(0, Mathf.Min(6, gaps.Count)))}");

            foreach (string set in new[] { "CastleTavernKit", "CastlePatron1(Clone)", "CastlePatron2(Clone)" })
            {
                foreach (MeshRenderer piece in GameObject.Find(set).GetComponentsInChildren<MeshRenderer>())
                {
                    Assert.That(piece.bounds.max.y < 0.05f || piece.bounds.min.z > 3f, Is.True,
                        $"{piece.name} stands where it can hide a player.");
                }
            }
        }

        [UnityTest]
        public IEnumerator An_emptied_dummy_is_washed_pale_and_never_drawn_dark()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            yield return ClearInto(0);
            yield return Steps(60);

            TrainingDummy dummy = InStage<TrainingDummy>(d => Mathf.Abs(d.Position.x - _player.Position.x) < 8f);
            Renderer body = null;
            foreach (Renderer part in dummy.GetComponentsInChildren<Renderer>())
            {
                if (part.name == "Body")
                {
                    body = part;
                }
            }

            Assert.That(body, Is.Not.Null, "The Room A dummy has no drawn body.");
            Color[] full = Shot();
            body.enabled = false;
            Color[] bare = Shot();
            body.enabled = true;

            typeof(TrainingDummy).GetField("_health", Hidden).SetValue(dummy, Health.FromValues(dummy.Health.Max, 0f));
            typeof(TrainingDummy).GetField("_respawnIn", Hidden).SetValue(dummy, 100000);
            yield return null;
            yield return null;
            Assert.That(dummy.IsDepleted, Is.True, "The dummy did not empty.");
            Color[] emptied = Shot();

            int drawn = 0;
            int darkFull = 0;
            int darkEmptied = 0;
            float lightFull = 0f;
            float lightEmptied = 0f;
            float colourFull = 0f;
            float colourEmptied = 0f;
            for (int i = 0; i < full.Length; i++)
            {
                Color a = full[i];
                Color b = bare[i];
                if (Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b)) < 0.06f)
                {
                    continue;
                }

                Color e = emptied[i];
                drawn++;
                lightFull += a.grayscale;
                lightEmptied += e.grayscale;
                colourFull += a.maxColorComponent - Mathf.Min(a.r, a.g, a.b);
                colourEmptied += e.maxColorComponent - Mathf.Min(e.r, e.g, e.b);
                darkFull += a.grayscale < 0.45f ? 1 : 0;
                darkEmptied += e.grayscale < 0.45f ? 1 : 0;
            }

            Assert.That(drawn, Is.GreaterThan(150), $"The game camera draws only {drawn} pixels of the dummy's body.");
            lightFull /= drawn;
            lightEmptied /= drawn;
            colourFull /= drawn;
            colourEmptied /= drawn;
            Assert.That(lightEmptied, Is.GreaterThanOrEqualTo(lightFull),
                $"An emptied dummy is drawn darker than a full one: {lightEmptied:F2} against {lightFull:F2}.");
            Assert.That(darkEmptied, Is.LessThanOrEqualTo(darkFull),
                $"Emptying the dummy takes {darkEmptied - darkFull} more of its {drawn} pixels below 45%.");
            Assert.That(colourEmptied, Is.LessThan(colourFull * 0.6f),
                $"An emptied dummy keeps its colour ({colourEmptied:F2} against {colourFull:F2}), so it does not read as empty.");
        }

        [UnityTest]
        public IEnumerator A_downed_hero_is_washed_pale_and_sees_stars_until_the_revive()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the first arena's gate never opened");
            int Stars(CharacterActor who) => System.Array.Find(
                who.GetComponentsInChildren<ParticleSystem>(true), system => system.name == "KoStars").particleCount;
            _driver.DebugDownPlayer(_partner.PlayerId.Value);
            yield return Steps(15);
            Assert.That(_partner.Condition.IsDown, Is.True, "Player two would not stay down.");
            Assert.That(new[] { Stars(_player), Stars(_partner) }, Is.EqualTo(new[] { 0, 3 }), "Three stars circle the downed player alone (D64).");

            AssertWashedPale(Tinted(_partner), new MaterialPropertyBlock(), "A downed hero");

            yield return WalkTo(_partner.Position + Vector3.left, "their downed partner");
            for (int press = 0; press < 40 && _partner.Condition.IsDown; press++)
            {
                yield return Press(CommandButtons.Light);
                yield return Steps(15);
            }

            Assert.That(_partner.Condition.IsDown, Is.False, "Player one never revived their partner.");
            Assert.That(Stars(_partner), Is.Zero, "The stars outlasted the revive.");
        }

        [UnityTest]
        public IEnumerator A_dying_enemy_is_washed_pale_and_never_drawn_dark()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the first arena's gate never opened");
            EnemyActor enemy = Spawn("Caster", _player.Position + new Vector3(3f, 0f, 0f));
            yield return Steps(5);

            Beat(enemy);
            yield return null;
            Assert.That(enemy.IsDepleted, Is.True, "The enemy did not die.");

            var rest = new MaterialPropertyBlock();
            rest.SetColor("_BaseColor", _driver.ColorOf(enemy.Spec.Tuning.Element, overDrawing: true));
            rest.SetColor("_EmissionColor", Color.black);
            AssertWashedPale(Tinted(enemy), rest, "A dying enemy");
        }

        /// <summary>The stage's own wave rolls each slime an element (the switch is on its data). Each size is drawn at its
        /// height, in its element's colour, very slightly see-through, facing its way, and swells as it winds up; an elite
        /// shows the item it holds.</summary>
        [UnityTest]
        public IEnumerator A_stages_slimes_are_drawn_in_the_elements_they_rolled()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            typeof(SimulationDriver).GetField("_noElementShare", Hidden).SetValue(_driver, 0f);
            _runner.SpawnsEnabled = true;
            yield return Until(() => Object.FindObjectsByType<EnemyActor>().Length == 3, "the first wave never came");
            Assert.That(Object.FindObjectsByType<EnemyActor>(), Has.All.Matches<EnemyActor>(slime => !slime.Spec.Tuning.Element.IsNone),
                "The wave's element switch never reached the spawner.");

            string[] sizes = { "SlimeGrunt", "SlimeRanged", "SlimeBrute" };
            for (int i = 0; i < sizes.Length; i++)
            {
                EnemyActor slime = Spawn(sizes[i], _partner.Position + new Vector3(4f, 0f, 0f), rollsElement: true);
                const int Boots = 3;
                Hold(slime, i == 2 ? Boots : 0);
                yield return null;

                Renderer card = Tinted(slime)[0];
                var block = new MaterialPropertyBlock();
                card.GetPropertyBlock(block);
                Color shown = block.GetColor("_BaseColor");
                Assert.That(shown.a, Is.InRange(0.93f, 0.98f), $"{sizes[i]} is not very slightly see-through.");
                shown.a = 1f;
                Assert.That(shown == _driver.ColorOf(slime.Spec.Tuning.Element, overDrawing: true), Is.True, $"{sizes[i]} is not its element's colour.");
                Assert.That(card.bounds.size.y, Is.EqualTo(i + 1f).Within(0.01f), $"{sizes[i]} is drawn at the wrong height.");
                Assert.That(PictureIn(slime), Is.EqualTo(i == 2 ? _driver.ItemIcons.For(Boots) : null), "Only an elite shows an item, and it is the one it holds.");

                yield return Until(() => slime.TelegraphFraction > 0.9f, $"{sizes[i]} never wound up");
                Assert.That(card.bounds.size.y, Is.GreaterThan((i + 1f) * 1.2f), $"{sizes[i]} does not swell as it winds up.");
                Assert.That(card.transform.lossyScale.x > 0f, Is.EqualTo(slime.Facing == Facing.Right), $"{sizes[i]} faces the wrong way.");
                Assert.That(_runner.Grow(slime), Is.EqualTo(i < 2), $"{sizes[i]} should have a next size only if there is one.");
                yield return Until(() => i == 2 || slime.SwellFraction > 0.9f, $"{sizes[i]} never grew");
                card.GetPropertyBlock(block);
                Assert.That(i == 2 || (card.bounds.size.y > i + 1.8f && block.GetColor("_BaseColor").g < 0.2f), Is.True, $"{sizes[i]} does not swell to its next size, purple, as it grows.");
            }
        }

        /// <summary>Evasion is jump and depth (D17). Both players stand inside one blow, the jumper nearer, so a blow
        /// that takes only the nearest would take them.</summary>
        [UnityTest]
        public IEnumerator A_jump_clears_an_enemys_blow_and_the_partner_who_stands_takes_it([Values("SlimeGrunt", "SlimeBrute")] string name)
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the first arena's gate never opened");
            yield return Walk(_player, move => _input.Set(move, CommandButtons.None),
                _partner.Position + new Vector3(0.3f, 0f, 1f), 0.15f, "their partner's side");
            EnemyActor enemy = Spawn(name, (_player.Position + _partner.Position) / 2f + new Vector3(1f, 0f, 0f));
            var struck = new List<Component>();
            _driver.HitLanded += hit =>
            {
                if (hit.Attacker == enemy)
                {
                    struck.Add(hit.Target);
                }
            };

            const int StepsBeforeTheBlow = 16;
            yield return Until(() => enemy.Phase == EnemyPhase.Telegraph
                && (1f - enemy.TelegraphFraction) * enemy.Spec.Tuning.Attack.StartupSteps <= StepsBeforeTheBlow, "it never wound up");
            yield return Press(CommandButtons.Jump);
            yield return Until(() => enemy.Phase == EnemyPhase.Recovery, "its blow never came");

            var underTheJump = new Vector3(_player.Position.x, enemy.Position.y, _player.Position.z);
            Assert.That(HitResolver.Resolve(enemy.Position, enemy.Facing, enemy.Spec.Tuning.Attack, new[] { underTheJump }, new List<int>()),
                Is.EqualTo(1), "The jumper was never in the blow's way, so this proves nothing.");
            Assert.That(struck, Is.EqualTo(new[] { _partner }), "One blow should miss the player in the air and hit the one on the ground.");
        }

        /// <summary>A body wider than a player's is struck where its side is, and nobody stands inside it.</summary>
        [UnityTest]
        public IEnumerator A_wide_body_is_hit_at_its_edge_and_is_given_room()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the first arena's gate never opened");
            float reach = UnityEditor.AssetDatabase.LoadAssetAtPath<ElementDefinition>("Assets/_BattleBomb/Data/Elements/Fire.asset")
                .ToRuntime().SignatureCast.Attack.ReachX;
            EnemyActor far = Spawn("SlimeBrute", _player.Position + new Vector3(reach + 0.3f, 0f, 0f));
            float gap = 0f;
            _driver.HitLanded += hit => gap = hit.Target == far && gap == 0f ? far.Position.x - _player.Position.x : gap;
            yield return Press(CommandButtons.Magic);
            yield return Steps(20);
            Assert.That(gap, Is.GreaterThan(reach), "The cast reached its side and missed it.");

            EnemyActor near = Spawn("SlimeBrute", _partner.Position + new Vector3(0.4f, 0f, 0f));
            yield return Steps(40);
            Vector3 between = near.Position - _partner.Position;
            Assert.That(new Vector2(between.x, between.z).magnitude, Is.GreaterThan(1.3f), "The partner was left standing inside it.");
        }

        /// <summary>Everything the one thing that tints this body draws it with, the body itself first.</summary>
        private static List<Renderer> Tinted(Component who)
        {
            var flash = who.GetComponentInChildren<BattleBomb.Presentation.Characters.HitFlash>();
            Assert.That(flash, Is.Not.Null, $"{who.name} has nothing to tint it.");
            var body = new List<Renderer> { (Renderer)flash.GetType().GetField("_renderer", Hidden).GetValue(flash) };
            body.AddRange((Renderer[])flash.GetType().GetField("_parts", Hidden).GetValue(flash));
            return body;
        }

        /// <summary>
        /// Three pictures in one frame, so the pose cannot change between them: the body as drawn, the body
        /// drawn at rest, and no body. The body's pixels must be no darker washed than at rest, put no more
        /// of them below 45%, and lose most of their colour.
        /// </summary>
        private static void AssertWashedPale(List<Renderer> body, MaterialPropertyBlock rest, string what)
        {
            Color[] washed = Shot();
            var drawnWith = new MaterialPropertyBlock[body.Count];
            for (int i = 0; i < body.Count; i++)
            {
                drawnWith[i] = new MaterialPropertyBlock();
                body[i].GetPropertyBlock(drawnWith[i]);
                body[i].SetPropertyBlock(rest);
            }

            Color[] atRest = Shot();
            for (int i = 0; i < body.Count; i++)
            {
                body[i].enabled = false;
            }

            Color[] bare = Shot();
            for (int i = 0; i < body.Count; i++)
            {
                body[i].enabled = true;
                body[i].SetPropertyBlock(drawnWith[i]);
            }

            int drawn = 0;
            int darkRest = 0;
            int darkWashed = 0;
            float lightRest = 0f;
            float lightWashed = 0f;
            float colourRest = 0f;
            float colourWashed = 0f;
            for (int i = 0; i < atRest.Length; i++)
            {
                Color a = atRest[i];
                Color b = bare[i];
                if (Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b)) < 0.06f)
                {
                    continue;
                }

                Color w = washed[i];
                drawn++;
                lightRest += a.grayscale;
                lightWashed += w.grayscale;
                colourRest += a.maxColorComponent - Mathf.Min(a.r, a.g, a.b);
                colourWashed += w.maxColorComponent - Mathf.Min(w.r, w.g, w.b);
                darkRest += a.grayscale < 0.45f ? 1 : 0;
                darkWashed += w.grayscale < 0.45f ? 1 : 0;
            }

            Assert.That(drawn, Is.GreaterThan(150), $"The game camera draws only {drawn} pixels of {what.ToLowerInvariant()}.");
            lightRest /= drawn;
            lightWashed /= drawn;
            colourRest /= drawn;
            colourWashed /= drawn;
            Assert.That(lightWashed, Is.GreaterThanOrEqualTo(lightRest),
                $"{what} is drawn darker than at rest: {lightWashed:F2} against {lightRest:F2}.");
            Assert.That(darkWashed, Is.LessThanOrEqualTo(darkRest),
                $"{what} has {darkWashed - darkRest} more of its {drawn} pixels below 45% than at rest.");
            Assert.That(colourWashed, Is.LessThan(colourRest * 0.6f),
                $"{what} keeps its colour ({colourWashed:F2} against {colourRest:F2}), so it does not read as out.");
        }

        /// <summary>What the game camera draws this frame.</summary>
        private static Color[] Shot()
        {
            const int Width = 480;
            const int Height = 270;
            Camera view = Camera.main;
            RenderTexture target = RenderTexture.GetTemporary(Width, Height, 24);
            RenderTexture before = RenderTexture.active;
            var read = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            view.targetTexture = target;
            view.Render();
            view.targetTexture = null;
            RenderTexture.active = target;
            read.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            read.Apply();
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(target);
            Color[] pixels = read.GetPixels();
            Object.Destroy(read);
            return pixels;
        }

        /// <summary>The nearest flat drawing (a card or a floor) a ray meets inside its bounds.</summary>
        private static Renderer FirstFlatHit(Ray ray, List<Renderer> renderers, out Vector3 at)
        {
            Renderer first = null;
            float nearest = float.MaxValue;
            at = Vector3.zero;
            foreach (Renderer renderer in renderers)
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Bounds bounds = renderer.bounds;
                Vector3 normal = bounds.size.z < 0.01f ? Vector3.back : bounds.size.y < 0.01f ? Vector3.up : Vector3.zero;
                if (normal == Vector3.zero || !new Plane(normal, bounds.center).Raycast(ray, out float distance)
                    || distance >= nearest)
                {
                    continue;
                }

                Vector3 point = ray.GetPoint(distance);
                bounds.Expand(0.01f);
                if (bounds.Contains(point))
                {
                    first = renderer;
                    nearest = distance;
                    at = point;
                }
            }

            return first;
        }

        /// <summary>A press while a menu holds the world paused: the step clock is stopped, so it
        /// is paced in rendered frames, during which the menus still sample every player.</summary>
        private IEnumerator TapWhilePaused(CommandButtons button)
        {
            _input.Set(Vector2.zero, button);
            for (int i = 0; i < 4; i++)
            {
                yield return null;
            }

            _input.Release();
            for (int i = 0; i < 4; i++)
            {
                yield return null;
            }
        }

        // ── The walk in ──────────────────────────────────────────────────────────────

        /// <summary>Loads the front door and checks it came up on the title. Called again by the
        /// cases that seed a save first, because the save is read in the flow's OnEnable.</summary>
        private IEnumerator Boot()
        {
            yield return Load(FrontendScene);

            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            Assert.That(flow, Is.Not.Null, "The Frontend scene has no FrontendFlow.");
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Title),
                "The front door did not come up on the title screen.");
        }

        /// <summary>
        /// Title → characters → chapters → launch, then take the machine over. The screens are
        /// driven through their state machine rather than through the devices: the command pipe
        /// is proven by the loot-loop suite and by every walk below, and what is under test here is the
        /// front door's own logic and the hand-off it makes to the machine.
        /// </summary>
        /// <param name="players">
        /// How many sit on the couch (D51). Two joins through the front door rather than by
        /// waking the machine's second player object by hand, because joining is the only path
        /// that makes the machine two-player everywhere at once: it is what fills the session's
        /// second character slot, which is what stops <see cref="SessionBinder"/> deactivating
        /// that object, which is what puts a second <see cref="CharacterActor"/> in the driver
        /// and a second body in front of every gate. Reaching past it would leave the parts that
        /// count players disagreeing with the parts that hold them.
        /// </param>
        private IEnumerator LaunchFromTheFrontDoor(bool expectContinue, int players = 1)
        {
            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            Assert.That(flow.State.TitleOptions, Is.EqualTo(expectContinue ? 2 : 1),
                expectContinue
                    ? "A readable save exists, so the title must offer Continue."
                    : "No save the build can read, so the title must not offer Continue.");

            flow.State.Confirm(0);
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Characters),
                "Choosing on the title did not reach character select.");

            // Slot two joins with a press at character select, Castle Crashers style (D51), and
            // it has to join before slot one is readied: readying the last slot that is present
            // moves the screen on, and a join arriving after that would land on a screen with no
            // join in it. With a one-character roster both slots hold the same face, which is
            // fine — what these cases are about is two bodies, not two portraits.
            for (int slot = 1; slot < players; slot++)
            {
                flow.State.Confirm(slot);
                Assert.That(flow.State.IsJoined(slot), Is.True,
                    $"A press on device {slot + 1} did not join slot {slot + 1} to the couch (D51).");
            }

            flow.State.Confirm(0);
            for (int slot = 1; slot < players; slot++)
            {
                flow.State.Confirm(slot);
            }

            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Chapters),
                $"Readying all {players} player(s) did not reach chapter select.");
            Assert.That(flow.Selection.CanLaunch, Is.True,
                "The fixture chapter on the first tier must be launchable, or nothing can be played.");
            yield return Launch(flow);
            yield return null;
            yield return null;
            yield return TakeTheMachine();

            IReadOnlyList<CharacterActor> actors = _driver.Characters.Ordered;
            Assert.That(actors.Count, Is.EqualTo(players),
                $"{players} player(s) launched from the front door but the machine holds "
                + $"{actors.Count} (D51). A slot nobody sits in must not wake, and a slot "
                + "somebody does sit in must.");
            _player = actors[0];
            _bag = _player.GetComponent<PlayerInventory>();
            Assert.That(_bag, Is.Not.Null, "Player one has no inventory.");

            DisableDevices();

            _input = Drive(_player);
            if (players > 1)
            {
                _partner = actors[1];
                _partnerInput = Drive(_partner);
                Assert.That(_partner.PlayerId.Value, Is.Not.EqualTo(_player.PlayerId.Value),
                    "Both players answer to the same id, so the couch is one player twice over.");
            }

            yield return null;
        }

        /// <summary>Waits out an arena, then walks into the checkpoint room past it.</summary>
        private IEnumerator ClearInto(int theRoomAfterArena)
        {
            yield return Until(() => _runner.Phase == StagePhase.GateOpen,
                $"the gate out of arena {theRoomAfterArena + 1} never opened");
            CheckpointRoomMarker room = RoomAfter(theRoomAfterArena);
            yield return WalkToX(room.EntryX + 0.5f, $"the room after arena {theRoomAfterArena + 1}");
            yield return Until(() => _runner.Run.CheckpointArena == theRoomAfterArena,
                $"the room after arena {theRoomAfterArena + 1} was never reached");
        }

        // ── Helpers ──────────────────────────────────────────────────────────────────

        private string Blob()
        {
            _store.TryRead(SaveName, out string text);
            return text;
        }

        private ArenaMarker Arena(int index) => InStage<ArenaMarker>(a => a.Index == index);

        private CheckpointRoomMarker RoomAfter(int arena) =>
            InStage<CheckpointRoomMarker>(r => r.AfterArena == arena);

        private T InStage<T>() where T : Component => InStage<T>(_ => true);

        /// <summary>
        /// Markers in the runner's <em>current</em> stage scene only. In the airlock two stages
        /// are loaded at once and both carry a full set of markers, so an unscoped search lets the
        /// stage ahead answer for the one the players are still standing in — and a walk to the
        /// wrong stage's exit is a walk into a wall with no explanation.
        /// </summary>
        private T InStage<T>(System.Func<T, bool> match) where T : Component
        {
            Scene scene = _runner.StageScene;
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True,
                $"No stage scene is loaded, so it cannot be searched for a {typeof(T).Name}.");

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (T marker in root.GetComponentsInChildren<T>(true))
                {
                    if (match(marker))
                    {
                        return marker;
                    }
                }
            }

            Assert.Fail($"The current stage scene has no {typeof(T).Name} matching.");
            return null;
        }

        /// <summary>
        /// Walks player one across the depth band, out of the lane their partner is standing in.
        /// Two bodies inside <c>BodySeparation.PersonalRadius</c> of each other nudge apart every
        /// step, and a nudge is real movement — small, but the two cases above measure
        /// a partner who was told to stand still, and the only honest way to read "they did not
        /// move" is for nothing to have touched them. So player one goes round, not through.
        /// </summary>
        private IEnumerator StepOutOfTheirLane() =>
            WalkTo(
                new Vector3(_player.Position.x, _player.Position.y, _partner.Position.z + LaneOffset),
                "out of their partner's lane");

        private IEnumerator Press(CommandButtons button) => Tap(_input, Vector2.zero, button);

        private IEnumerator WalkToX(float x, string what) =>
            WalkTo(new Vector3(x, _player.Position.y, _player.Position.z), what);

        private IEnumerator WalkTo(Vector3 target, string what) =>
            Walk(_player, move => _input.Set(move, CommandButtons.None), target, 0.45f, what);

        /// <summary>
        /// Steers toward a point and stops when something happens, rather than on arrival. The
        /// chapter's last exit needs this: the clamp stops exactly on the exit line because a
        /// stage lays no floor past its own exit, so a walk *to* anywhere beyond it can never
        /// arrive even when everything works.
        /// </summary>
        private IEnumerator PushToX(float x, System.Func<bool> done, string what)
        {
            int deadline = _driver.Frame + PatienceSteps;
            int paused = 0;
            for (int guard = 0; guard < FrameCeiling; guard++)
            {
                if (done())
                {
                    _input.Release();
                    yield return null;
                    yield break;
                }

                if (_driver.PausedForScreen)
                {
                    if (++paused > PatienceFrames)
                    {
                        break;
                    }
                }
                else if (_driver.Frame >= deadline)
                {
                    break;
                }

                float dx = x - _player.Position.x;
                _input.Set(new Vector2(Mathf.Clamp(dx, -1f, 1f), 0f), CommandButtons.None);
                yield return null;
            }

            _input.Release();
            Assert.Fail($"Steering toward {what} never got there — the player stopped at "
                + $"x={_player.Position.x:F2}, {PatienceSteps} steps in.");
        }
    }
}
