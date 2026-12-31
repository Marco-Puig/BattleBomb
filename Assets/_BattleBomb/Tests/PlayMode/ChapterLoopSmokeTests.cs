using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Feel;
using BattleBomb.Core.Items;
using BattleBomb.Core.Movement;
using BattleBomb.Core.Players;
using BattleBomb.Core.Progression;
using BattleBomb.Core.Saves;
using BattleBomb.Core.Stats;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.Gameplay.World.Markers;
using BattleBomb.Presentation.Characters;
using BattleBomb.UI.Combat;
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
    /// checkpoint save, the airlock hand-over, the wipe, the resume, and the end of the chapter. It asks whether anything is
    /// completely broken, never how it feels.
    /// </summary>
    public sealed class ChapterLoopSmokeTests : SmokeFixture
    {
        /// <summary>How far a player given no orders may be found from where they were left: more than two bodies nudge each
        /// other, and far less than a teleport.</summary>
        private const float StoodStillTolerance = 0.5f;

        /// <summary>How far player one stops short of a downed partner to swing at them: inside Heavy's reach, outside the
        /// nudge two bodies give each other.</summary>
        private const float SwingDistance = 1.4f;

        /// <summary>DefaultKit's Heavy reach.</summary>
        private const float HeavyReach = 2f;

        /// <summary>How far across the depth band player one steps to walk past their partner without a nudge.</summary>
        private const float LaneOffset = 2f;

        /// <summary>The starter knife — something real to carry through a wipe.</summary>
        private const int KnifeDefinitionId = 7;

        /// <summary>Data/Elements/Fire.asset's authored id — stage two's climate row names it.</summary>
        private const int FireElementId = 1;

        private const string SaveName = "smoke";
        private const string FrontendScene = "Frontend";
        private const string StageOneScene = "FixtureStage1";
        private const string StageTwoScene = "FixtureStage2";

        private const string DevElement = "BattleBomb/Dev/Element/";
        private CharacterActor _player;
        private PlayerInventory _bag;
        private ScriptedCommandSource _input;

        /// <summary>Player two, on the cases that join one.</summary>
        private CharacterActor _partner;
        private ScriptedCommandSource _partnerInput;

        [UnitySetUp]
        public IEnumerator OpenTheFrontDoor()
        {
            NewSession(SaveName);
            yield return Boot();
        }

        /// <summary>The front door launches the fixture into the machine, its stage streams in, and the first checkpoint room
        /// writes the run to the store (D52). The last room is an airlock: the next stage streams in behind it, walking out
        /// hands the machine over with its own numbers, and the stage behind goes (D48). A wipe with no checkpoint behind it
        /// restarts the stage and takes none of the loot (D49).</summary>
        [UnityTest]
        public IEnumerator The_front_door_launches_the_first_checkpoint_saves_and_the_airlock_hands_over()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false);
            Assert.That(_runner.Chapter.Id, Is.EqualTo("fixture"), "The machine is not running the chapter the front door asked for.");
            Assert.That(_runner.StageIndex, Is.Zero, "A fresh launch starts on the chapter's first stage.");
            Assert.That(SceneLoaded(StageOneScene), Is.True, "The stage's geometry scene never streamed in behind the launch (D48).");

            GameSession.Find().TierIndex = 1;
            var condition = typeof(CharacterActor).GetField("_condition", Hidden);
            condition.SetValue(_player, _player.Condition.Drained(_player.Condition.Health.Max * 0.9f));
            yield return ClearInto(theRoomAfterArena: 0);
            Assert.That(_player.Condition.Health.Current, Is.EqualTo(_player.Condition.Health.Max), "The chest room gave no health back.");
            Assert.That(Object.FindAnyObjectByType<SaveService>().Writes, Is.GreaterThan(0), "Reaching a checkpoint wrote nothing (D52).");
            SaveLoad load = SaveCodec.Decode(Blob());
            Assert.That(load.Ok, Is.True, $"The autosave cannot be read back: {load.Reason}.");
            Assert.That(load.Save.Story.ResumeChapterId, Is.EqualTo("fixture"), "The save does not know which chapter the run is in.");
            Assert.That(load.Save.Story.ResumeStageIndex, Is.Zero);
            Assert.That(load.Save.Story.ResumeCheckpointArena, Is.Zero,
                "The save must name the room just entered, or Continue lands somewhere else (D49).");
            Assert.That(load.Save.Story.ResumeTierIndex, Is.EqualTo(1), "Continue would not come back at the difficulty being played.");

            yield return WalkToX(Arena(1).MinX + 1f, "the second arena");
            yield return Until(() => _runner.Run.ArenaIndex == 1, "the second arena never began");
            yield return ClearInto(theRoomAfterArena: 1);
            yield return Until(() => _runner.Run.IsAirlock, "the last room never became the airlock");
            yield return Until(() => SceneLoaded(StageTwoScene), "the next stage never streamed in behind the airlock");

            // Something to keep across the wipe, taken through the real command pipe.
            _driver.SpawnDebugDrop(_player.Position + new Vector3(0.8f, 0f, 0f), _driver.RollDebugItem(KnifeDefinitionId, 2.2f));
            yield return null;
            int before = _bag.Inventory.SlotsUsed;
            yield return WalkTo(_driver.Pickups[0].Position, "the drop");
            yield return Press(CommandButtons.Light);
            yield return Until(() => _bag.Inventory.SlotsUsed > before, "the grab never landed");
            int kept = _bag.Inventory.SlotsUsed;
            int grabbed = _driver.GrabCountFor(0);

            // A disk that refuses the save made here holds nobody up, and the next save gets through.
            SaveService saves = Object.FindAnyObjectByType<SaveService>();
            int written = saves.Writes;
            _store.IsHeld = true;
            StageExitMarker door = InStage<StageExitMarker>();
            _driver.SpawnDebugDrop(new Vector3(door.X - 6f, 0f, 0f), _driver.RollDebugItem(KnifeDefinitionId, 2.2f));
            var left = _driver.Pickups[0];
            yield return WalkToX(door.X - 1f, "the stage exit");
            yield return Press(CommandButtons.Magic);
            yield return WalkToX(door.X + 1f, "past the stage exit");
            yield return Until(() => _runner.StageIndex == 1, "the machine never handed over to the next stage");
            Assert.That(Alive(FxOf(_player), "Mark"), Is.Not.Empty, "The cast at the exit left no mark on the floor as the stage changed.");

            // From the next stage's first arena the camera still shows the one behind, at the left of the frame.
            yield return LeftStage.LoadedOnlyWhileShown(StageOneScene,
                "the finished stage is still loaded though the camera has passed it");
            Assert.That((saves.LastWriteFailed, saves.Writes), Is.EqualTo((true, written)), "The hand-over saved nothing, or to a disk that refuses.");
            _store.IsHeld = false;
            saves.SaveNow();
            Assert.That((saves.LastWriteFailed, saves.Writes), Is.EqualTo((false, written + 1)));
            yield return Until(() => Alive(FxOf(_player), "Mark").Count == 0, "the mark on the floor outlived the stage it was left in");

            Assert.That(_runner.Run.Spec.Id, Is.EqualTo("fixture-2"), "The hand-over kept the old stage's spec.");
            EncounterInputs effective = _driver.Encounter;
            Assert.That(effective.LevelStamp, Is.EqualTo(6), "Stage two's level stamp on Normal (D50).");
            Assert.That(effective.LootProgress, Is.EqualTo(3f), "Stage two's loot progress (D23/D50).");
            Assert.That(effective.Climate.For(new ElementId(FireElementId)), Is.EqualTo(1.25f).Within(0.001f),
                "Stage two's Fire climate multiplier (D41/D50) — the hand-over, not just the first adoption, must set it.");

            Vector3 home = InStage<PlayerSpawnMarker>().PositionFor(0);
            Assert.That(left != null, Is.True, "A drop still on the screen vanished.");
            yield return WalkToX(Arena(1).MaxX - 1f, "somewhere past the stage spawn");
            yield return Until(() => left == null && _driver.Pickups.Count == 0, "what was left in the stage behind is still kept");
            _driver.DebugDownPlayers();
            yield return Until(() => HudSays("Revive Canvas", "Back to the start. Everything you grabbed is kept."), "it promised a chest that is not behind them");
            yield return Until(
                () => !_player.Condition.IsDown && Vector3.Distance(_player.Position, home) < 2f,
                "the wipe never stood the player back up at the stage spawn");
            Assert.That((_bag.Inventory.SlotsUsed, _driver.GrabCountFor(0)), Is.EqualTo((kept, grabbed)), "A wipe confiscated loot, or forgot it was grabbed. D49 keeps it.");
            Assert.That(_runner.Run.ArenaIndex, Is.Zero,
                "No checkpoint had been reached in this stage, so a wipe restarts it at its first arena.");
        }

        /// <summary>
        /// The dev element switch (an editor menu, BattleBomb/Dev/Element) is how each hero is seen live without going
        /// back to character select. It changes the one player it names, and nothing it does reaches the save: the save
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

            Assert.That(UnityEditor.EditorApplication.ExecuteMenuItem(DevElement + "Player 2/Ice"), Is.True,
                "There is no dev switch that puts Player 2 in Ice.");
            Assert.That(_partner.Element.Value, Is.EqualTo(2), "The dev switch did not put Player 2 in Ice.");
            Assert.That(_player.Element, Is.EqualTo(worn), "Switching Player 2 changed Player 1 as well.");

            Assert.That(UnityEditor.EditorApplication.ExecuteMenuItem(DevElement + "Player 1/Earth"), Is.True,
                "There is no dev switch that puts Player 1 in Earth.");
            Assert.That(_player.Element.Value, Is.EqualTo(3), "The dev switch did not put Player 1 in Earth.");
            Assert.That(_partner.Element.Value, Is.EqualTo(2), "Switching Player 1 changed Player 2 as well.");

            ParticleSystem rocks = FxOf(_player).transform.Find("Rocks").GetComponent<ParticleSystem>();
            yield return Press(CommandButtons.Magic);
            yield return Until(() => rocks.particleCount > 0, "Player 1 cast after the switch and no earth wall rose");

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

        /// <summary>The clamp that is the gate is applied to every body every step, so moving its edge over someone puts them
        /// there at once. A partner standing in the arena stays put as the other reaches the room, and one down in the room
        /// stays put as the other leaves it. A wipe then stands both up in that room with nothing coming: a run that came
        /// back fighting would spawn its waves in on them (D49).</summary>
        [UnityTest]
        public IEnumerator A_partner_is_never_moved_by_the_gate_and_a_wipe_stands_both_up_in_the_room()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the first arena's gate never opened");
            yield return StepOutOfTheirLane();
            CheckpointRoomMarker room = RoomAfter(0);
            Vector3 stood = _partner.Position;
            Assert.That(stood.x, Is.LessThan(room.MinX - 1f), "Player two is not back in the arena, so this proves nothing.");
            yield return ClearInto(theRoomAfterArena: 0);
            yield return Steps(30);
            AssertNotMoved(stood, "Player two, standing in the arena, as player one reached the room");

            // The wipe puts the room behind them, which is what closes it on whoever walks out.
            yield return Wipe();
            yield return StepOutOfTheirLane();
            yield return WalkToX(_partner.Position.x + 2f, "past their partner");
            yield return DownThePartner();
            Vector3 body = _partner.Position;
            Assert.That(body.x, Is.LessThan(Arena(1).MinX - 1f), "The body is not inside the room, so this proves nothing.");
            yield return WalkToX(Arena(1).MinX + 1f, "the second arena");
            yield return Until(() => _runner.Run.ArenaIndex == 1, "the second arena never began");
            yield return Steps(30);
            AssertNotMoved(body, "Player two, down in the room, as player one left it (D53)");

            yield return Wipe();
            Assert.That(_runner.Run.ArenaIndex, Is.Zero, "A wipe goes back to the arena the last checkpoint room follows (D49).");
            Assert.That(_runner.Phase, Is.EqualTo(StagePhase.AtCheckpoint), "A wipe comes back standing in the room, not fighting past it (D49).");
            Assert.That(_runner.Run.Alive, Is.Zero, "Enemies are alive in the room the players just respawned in (D49).");
            Assert.That(Vector3.Distance(_player.Position, room.RespawnPosition), Is.LessThan(2f),
                "The wipe put the player somewhere other than the room's respawn point.");
        }

        /// <summary>A body on the floor takes no knockback from a partner's swing, or it could be walked forward a swing at a
        /// time, and stays where it fell as the survivor advances. The room the survivor enters alone opens, banks nothing
        /// and stands nobody up, so the wipe goes back past it (D53). Heavy, because Light beside a body is the revive, mashed or not.</summary>
        [UnityTest]
        public IEnumerator A_downed_partner_stays_where_they_fell_through_swings_and_the_survivors_advance()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the first arena's gate never opened");
            yield return DownThePartner();
            yield return WalkTo(_partner.Position + Vector3.left * SwingDistance, "swinging range of their downed partner");
            yield return Steps(30);
            Assert.That(Vector3.Distance(_partner.Position, _player.Position), Is.LessThan(HeavyReach), "Heavy cannot reach the body from here.");

            int shoves = 0;
            _driver.HitLanded += hit => shoves += hit.IsPartner && ReferenceEquals(hit.Target, _partner) ? 1 : 0;
            Vector3 body = _partner.Position;
            for (int swing = 0; swing < 3; swing++)
            {
                yield return Press(CommandButtons.Heavy);
                yield return Steps(45);
            }

            Assert.That(shoves, Is.GreaterThan(0), "No swing ever connected with the downed partner, so this proves nothing.");
            AssertNotMoved(body, $"A downed player, hit by {shoves} of their partner's swings");

            _driver.SpawnDebugDrop(_player.Position, _driver.RollDebugItem(KnifeDefinitionId, 2.2f));
            yield return Steps(5);
            Assert.That(HudSays("Loot Canvas", "Take"), Is.False, "A drop's card covers the ring over a fallen friend.");
            yield return Press(CommandButtons.Heavy);
            yield return Until(() =>
            {
                _input.Set(Vector2.zero, _driver.Frame % 10 < 5 ? CommandButtons.Light : CommandButtons.None);
                return !_partner.Condition.IsDown;
            }, "with nobody left to hit, Light mashed out of a swing only swung again");
            _input.Set(Vector2.zero, CommandButtons.None);
            yield return Until(() => HudSays("Loot Canvas", "Take"), "the card never came back once the friend was up");
            yield return Steps(90);
            yield return DownThePartner();

            yield return StepOutOfTheirLane();
            CheckpointRoomMarker room = RoomAfter(0);
            yield return WalkToX(room.EntryX + 0.5f, "the first checkpoint room");
            yield return Until(() => _runner.Phase == StagePhase.AtCheckpoint, "the checkpoint room never opened for the surviving player");
            Assert.That(_runner.Run.CheckpointArena, Is.EqualTo(-1), "The room banked itself with a partner on the floor (D53).");
            Assert.That(_partner.Condition.IsDown, Is.True, "Reaching a checkpoint room stood the downed partner back up (D53).");

            yield return WalkToX(Arena(1).MinX + 1f, "the second arena");
            yield return Until(() => _runner.Run.ArenaIndex == 1, "the second arena never began");
            yield return Steps(30);
            AssertNotMoved(body, "A downed player, as their partner advanced an arena");

            yield return Wipe();
            Assert.That(_runner.Run.ArenaIndex, Is.Zero, "The room the survivor walked into alone became the wipe point (D53).");
            Assert.That(_player.Position.x, Is.LessThan(room.EntryX), "The wipe stood the players up in the room they never banked (D53).");
        }

        /// <summary>Whoever is still behind at the way on is named after a while. Then Player 2 stops playing from their own pause menu: the
        /// road opens for Player 1 alone, slimes come for one, and their knight stays in the save.</summary>
        [UnityTest]
        public IEnumerator Player_two_is_waited_for_and_can_stop_playing()
        {
            yield return ContinueFrom("fixture", 0, 0, players: 2);
            CharacterDefinition theirs = _partner.Definition;
            float line = Arena(1).MinX + 1f;
            PlaceThem(line, line - 6f);
            yield return Until(() => Object.FindAnyObjectByType<UI.Combat.NetBanner>().Line == "Waiting for Player 2.", "nobody said who is waited for");
            Assert.That(_runner.Run.ArenaIndex, Is.Zero, "The fight began without player two.");

            PauseMenu menu = Object.FindAnyObjectByType<PauseMenu>();
            _partnerInput.Set(Vector2.zero, CommandButtons.Pause);
            yield return UntilFrames(() => menu.IsOpen, "player two could not pause");
            _partnerInput.Release();
            yield return RealSeconds(0.1f);
            Assert.That(GameObject.Find("Stop playing"), Is.Not.Null, "Player two is offered no way to stop.");
            foreach ((Vector2 stick, CommandButtons button) in new[] { (Vector2.down, CommandButtons.None), (Vector2.down, CommandButtons.None), (Vector2.zero, CommandButtons.Confirm) })
            {
                _partnerInput.Set(stick, button);
                yield return RealSeconds(0.1f);
                _partnerInput.Release();
                yield return RealSeconds(0.1f);
            }

            Assert.That((menu.IsOpen, _driver.PausedForScreen, _driver.Characters.Ordered.Count), Is.EqualTo((false, false, 1)), "Player two did not leave.");
            Assert.That(SaveCodec.Decode(Blob()).Save.CharacterOf(theirs.Element.Value), Is.Not.Null, "Their knight is not in the save.");
            yield return Until(() => _runner.Run.ArenaIndex == 1, "the road never opened for the one who plays on");
        }

        /// <summary>Two knights make for the sword in the road from both sides, and the big slime has it first and is bigger for
        /// it. A wipe while it grows puts everything back as the stage began.</summary>
        [UnityTest]
        public IEnumerator The_big_slime_takes_the_sword_before_either_knight_and_a_wipe_starts_it_over()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2, ChapterOne);
            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the first arena's gate never opened");
            PlaceThem(9f, 9f);
            yield return Until(() => (_runner.Run.ArenaIndex, _runner.Phase) == (1, StagePhase.GateOpen), "the second arena never began and went quiet");
            _runner.SpawnsEnabled = true;
            yield return Steps(2);
            (StagePerformer slime, StagePerformer sword) = (Performer("BigSlime"), Performer("Gear"));
            (float lay, float was) = (sword.Position.x, slime.Size);
            PlaceThem(lay - 7.1f, lay + 4f);
            _input.Set(Vector2.right, CommandButtons.None);
            _partnerInput.Set(Vector2.left, CommandButtons.None);
            yield return Until(() => sword == null, "the big slime never took the sword");
            Assert.That(new[] { _player, _partner }.Min(knight => Mathf.Abs(knight.Position.x - lay)), Is.GreaterThan(1f), "A knight was at the sword first.");
            yield return Steps(20);
            Assert.That(slime.Size, Is.GreaterThan(was), "It is no bigger for what it took.");
            yield return Wipe();
            yield return Steps(2);
            Assert.That((Performer("Alien") != null, Performer("Gear") == null, Performer("BigSlime").Size < was), Is.EqualTo((true, true, true)),
                "The wipe did not put back who was there as the stage began, at the size they were.");

            // A knight back after a prestige begins beside the chest of what they kept (D24). The first slimes wait for them, and it is shut in a fight.
            _input.Set(Vector2.zero, CommandButtons.None);
            _bag.Earn(1e12f);
            _bag.Take(new ItemInstance(new ItemIdentity(7, "Hunting Knife", ItemSlot.Weapon, WeaponClass.Sword), QualityRank.Godly, default, null, 1));
            _bag.RequestEquip(_bag.Inventory.Items.Count - 1);
            var places = new List<KeepPlace>();
            _bag.Inventory.KeepChoices(places);
            Assert.That(_bag.TryPrestige(places.Take(1).ToArray()), Is.True);
            yield return Wipe();
            yield return Steps(120);
            Assert.That(_runner.Run.Alive, Is.Zero, "The fight began over a knight at their chest.");
            yield return Press(CommandButtons.Light);
            Assert.That(_driver.TryGetOpenScreen(0, out InteractionKind open) && open == InteractionKind.KeptChest, Is.True, "Light did not open the chest beside the spawn.");
            _bag.RequestTakeKept(0);
            Assert.That(_bag.Inventory.Loadout.Weapon.DefinitionId, Is.EqualTo(7));
            _driver.CloseScreen(0);
            yield return Until(() => _runner.Run.Alive > 0, "the fight never began once the chest was empty");
            yield return Press(CommandButtons.Light);
            Assert.That(_driver.TryGetOpenScreen(0, out _), Is.False, "A swing in a fight opened the chest.");
        }

        /// <summary>The carriage brings both knights in and they jump off where it stops. Nothing comes while they look round or talk, and then
        /// one slime does, for two as well, whether they talked or walked on. Each has their own prompts: what one of them has learned is still
        /// shown to the other. The slimes outside the castle are small, and loot is sure to drop.</summary>
        [UnityTest]
        public IEnumerator The_prelude_drives_both_in_and_teaches_each_of_them_apart()
        {
            yield return ContinueFrom("chapter-1", 0, -1, players: 2, ChapterOne);
            LessonHud prompts = Object.FindAnyObjectByType<LessonHud>();
            _runner.SpawnsEnabled = true;
            var cover = new GameObject("Loading Screen").AddComponent(typeof(LessonHud).Assembly.GetType("BattleBomb.UI.Frontend.LoadingScreen"));
            Time.timeScale = 0f;
            _runner.Launch(_runner.Chapter, 0, 0);
            yield return UntilFrames(() => _runner.IsStageLoaded, "the stage never streamed in");
            yield return null;
            yield return null;
            Assert.That(cover != null, Is.True, "The loading screen went before anybody was aboard.");
            _driver.HoldMenuPause(true);
            yield return UntilFrames(() => cover == null, "the loading screen hides an open menu");
            _driver.HoldMenuPause(false);
            Time.timeScale = 1f;
            yield return UntilFrames(() => _runner.IsStageSet, "the stage was never ready to be seen");
            Assert.That(Performer("Carriage") != null && Aboard() < 1.5f, Is.True, "The first picture of the road has nobody aboard a carriage.");
            yield return Until(() => Performer("Carriage").Position.x > -4f, "no carriage came");

            StagePerformer carriage = Performer("Carriage");
            float Aboard() => new[] { _player, _partner }.Max(knight => Mathf.Abs(knight.Position.x - Performer("Carriage").Position.x));
            Assert.That(Aboard(), Is.LessThan(1.5f), "Somebody was not aboard.");
            Assert.That((prompts.Showing(0), prompts.Showing(1)), Is.EqualTo(((Lesson?)null, (Lesson?)null)), "It taught them to walk while they were carried.");
            Transform wheel = carriage.GetComponentsInChildren<Transform>().Single(part => part.name == "Front wheel near");
            Quaternion turned = wheel.rotation;
            yield return Steps(5);
            Assert.That(Quaternion.Angle(turned, wheel.rotation), Is.GreaterThan(1f), "Its wheels slide.");
            yield return Until(() => !_player.IsGrounded && !_partner.IsGrounded, "they never jumped off");
            yield return Until(() => _player.IsGrounded && _partner.IsGrounded, "they never came down");
            yield return Steps(20);
            Assert.That(Mathf.Min(_player.Position.x, _partner.Position.x), Is.GreaterThan(carriage.Position.x + 1.5f), "They did not land clear of the carriage.");
            (float stopped, float landed) = (carriage.Position.x, _player.Position.x);
            turned = wheel.localRotation;
            Assert.That((prompts.Showing(0), prompts.Showing(1)), Is.EqualTo(((Lesson?)Lesson.Move, (Lesson?)Lesson.Move)));
            PlaceThem(_player.Position.x, _player.Position.x);
            yield return Steps(5);
            Assert.That(Quaternion.Angle(turned, wheel.localRotation), Is.Zero, "It stands, and its wheels turn.");
            RectTransform[] badges = GameObject.Find("Lesson Canvas").transform.Cast<RectTransform>().Where(each => each.gameObject.activeSelf).ToArray();
            Assert.That(Mathf.Abs(badges[0].anchoredPosition.x - badges[1].anchoredPosition.x), Is.GreaterThan(badges[0].sizeDelta.x * badges[0].localScale.x),
                "Side by side, one knight's prompt covers the other's.");

            _input.Set(Vector2.right, CommandButtons.None);
            yield return Steps(PlayerLessons.MoveSteps + 5);
            _input.Release();
            yield return Steps(2);
            Assert.That((prompts.Showing(0), prompts.Showing(1)), Is.EqualTo(((Lesson?)Lesson.Jump, (Lesson?)Lesson.Move)), "One player's steps counted for the other, or for nobody.");
            yield return Press(CommandButtons.Jump);
            yield return Until(() => _player.IsGrounded && prompts.Showing(0) == Lesson.Talk, "it never asked them to talk");

            WorldInteractable villager = Object.FindObjectsByType<WorldInteractable>().Single(each => each.Kind == InteractionKind.Talk);
            SpeechBubble bubble = Object.FindAnyObjectByType<SpeechBubble>();
            PlaceThem(villager.Position.x - 1f, 4f);
            yield return Steps(200);
            Assert.That((bubble.Saying, _runner.Run.Alive), Is.EqualTo(((string)null, 0)), "Somebody spoke unasked, or a slime came for players who stood and looked.");
            yield return Press(CommandButtons.Light);
            yield return Steps(100);
            Assert.That((bubble.Saying != null, _driver.TryGetOpenScreen(0, out _), prompts.Showing(0), _runner.Run.Alive), Is.EqualTo((true, false, (Lesson?)null, 0)), "Light did not make them talk, or a slime came while they did.");
            yield return Wipe();
            yield return Steps(5);
            Assert.That(new[] { Performer("Carriage").Position.x, _player.Position.x }, Is.EqualTo(new[] { stopped, landed }).Within(0.5f), "After a wipe they are not where the carriage threw them, with it beside them.");
            Assert.That((Performer("Carriage").Facing, Performer("Carriage").IsWatched), Is.EqualTo((Facing.Right, false)));
            yield return Steps(300);
            Assert.That((villager.Says, _runner.Run.Alive), Is.EqualTo(((string)null, 0)), "A wipe broke the talk off, and it counted as one that ended.");
            PlaceThem(villager.Position.x - 1f, 4f);
            yield return Steps(2);
            yield return Press(CommandButtons.Light);
            yield return Until(() => villager.Says != null, "nobody could talk to them after a wipe");
            PlaceThem(3f, 4f);
            yield return Until(() => _runner.Run.Alive > 0, "nothing came once they had talked");
            yield return Until(() => prompts.Showing(0) == Lesson.Light, "nothing asked them to hit it");
            yield return Wipe();
            yield return Steps(300);
            Assert.That(_runner.Run.Alive, Is.Zero, "After a wipe it did not wait for them.");
            PlaceThem(11f, 4f);
            yield return Until(() => _runner.Run.Alive > 0, "nothing came for one who walked on");
            EnemyActor only = Object.FindObjectsByType<EnemyActor>().Single();
            Assert.That((only.Definition.name, only.IsElite), Is.EqualTo(("SlimeGrunt", false)));
            PlaceThem(villager.Position.x, 4f);
            var moment = (LessonMoment)typeof(LessonHud).GetMethod("MomentOf", Hidden).Invoke(prompts, new object[] { _player });
            Assert.That((moment.SeesTalker, moment.TalkerInReach), Is.EqualTo((false, false)), "A swing at the slime counts as a talk.");
            PlaceThem(3f, 4f);
            yield return Press(CommandButtons.Light);
            yield return Until(() => prompts.Showing(0) == null, "a swing did not count while the slime was up");
            _driver.DebugDownPlayers();
            yield return Until(() => HudSays("Revive Canvas", "WIPED OUT"), "nothing said the attempt was over");
            Vector3 fell = _player.Position;
            Beat(only);
            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the way on never opened");
            Assert.That((_driver.AttemptEnding, _player.Condition.IsDown), Is.EqualTo((false, true)), "It says they are wiped out though the last slime fell.");
            yield return Until(() => !_player.Condition.IsDown && !_partner.Condition.IsDown, "a fight won from the floor never stood them up");
            Assert.That((_runner.Run.Phase, _runner.Run.ArenaIndex, _player.Condition.Health.Current < _player.Condition.Health.Max), Is.EqualTo((StagePhase.GateOpen, 0, true)), "A fight won from the floor was taken back.");
            Assert.That(Vector3.Distance(fell, _player.Position), Is.LessThan(1f), "They did not stand up where they lay.");
            PlaceThem(Arena(1).MinX + 1f, Arena(1).MinX + 1f);

            yield return Until(() => _runner.Run.Alive == 3, "the slimes never came, or no extra one for the partner");
            EnemyActor[] slimes = Object.FindObjectsByType<EnemyActor>();
            Assert.That(slimes.Select(each => each.Definition.name), Is.All.EqualTo("SlimeGrunt"));
            float tougher = slimes[0].Definition.ToRuntime().MaxHealth * 1.5f;
            Assert.That(slimes.Select(each => each.Health.Max), Is.EqualTo(slimes.Select(each => each.IsElite ? tougher * EliteRules.Default.HealthMultiplier : tougher)).Within(0.01f), "They are not tougher for two.");
            WorldInteractable chest = Object.FindObjectsByType<WorldInteractable>().First(each => each.Kind == InteractionKind.Chest);
            PlaceThem(chest.Position.x, chest.Position.x);
            yield return Until(() => _player.Condition.InControl && _player.CombatPhase == AttackPhase.Ready, "they never stood at the chest");
            yield return Press(CommandButtons.Light);
            Assert.That(_driver.TryGetOpenScreen(0, out _), Is.False, "A swing in a fight opened the chest.");
            _driver.OpenScreen(0, InteractionKind.Chest, chest);
            yield return Steps(2);
            Assert.That(_driver.TryGetOpenScreen(0, out _), Is.True, "A fight a friend began shut the chest.");
            _driver.CloseScreen(0);
            foreach (EnemyActor slime in slimes)
            {
                Beat(slime);
            }

            yield return Until(() => _driver.Pickups.Count > 0, "nothing dropped to learn on");
            foreach ((CommandButtons button, Lesson? next) in new[] { (CommandButtons.Heavy, (Lesson?)Lesson.Magic), (CommandButtons.Magic, null) })
            {
                // No more mana than the one cast takes.
                for (int mana = 0; button == CommandButtons.Magic && (mana == 0 || !_player.CanCast(MagicCastKind.Splash)); mana++)
                {
                    typeof(CharacterActor).GetField("_mana", Hidden).SetValue(_player, ManaPool.FromValues(_player.Mana.Max, mana));
                }

                yield return Press(button);
                yield return Until(() => _player.IsGrounded && _player.CombatPhase == AttackPhase.Ready, $"{button} never ended");
                yield return Until(() => prompts.Showing(0) == next, $"{button} was done once, and it asks for {prompts.Showing(0)}");
            }

            typeof(CharacterActor).GetField("_mana", Hidden).SetValue(_player, ManaPool.FromValues(_player.Mana.Max, _player.Mana.Max));
            yield return Steps(5);
            Assert.That(prompts.Showing(0), Is.Null, "The cast that used the last mana was not counted.");

            PlayerInventory bag = _player.GetComponent<PlayerInventory>();
            typeof(PlayerInventory).GetMethod("SetLedger", Hidden).Invoke(bag, new object[] { new XpLedger(4, 0f, 3, bag.Ledger.Allocations, 0) });
            _runner.Launch(_runner.Chapter, 1, 0, 1);
            yield return Until(() => _runner.IsStageLoaded && _runner.Run.CheckpointArena == 1, "they never woke at the chest");
            yield return Until(() => prompts.Showing(0) == Lesson.OpenChest, "nothing asked them to open the chest");
            yield return null;
            Assert.That(Object.FindObjectsByType<UnityEngine.UI.Text>().Any(each => each.text == "+3"), Is.True, "Nothing outside the chest says they have points.");
            chest = InStage<WorldInteractable>(each => each.Kind == InteractionKind.Chest);
            foreach (float away in new[] { chest.Radius + 0.5f, 0f })
            {
                PlaceThem(chest.Position.x - away, chest.Position.x - 40f);
                yield return Steps(2);
                yield return null;
                UnityEngine.UI.Text points = Object.FindObjectsByType<UnityEngine.UI.Text>().Single(each => each.text == "3 points to spend");
                Assert.That(points.transform.parent.GetComponentsInChildren<UnityEngine.UI.Image>().Any(each => each.name == "Badge"), Is.EqualTo(away == 0f), $"The key over a chest {away} away.");
            }

            typeof(PlayerInventory).GetMethod("SetLedger", Hidden).Invoke(bag, new object[] { new XpLedger(bag.Curve.MaxLevel, 0f, 3, bag.Ledger.Allocations, 0) });
            yield return null;
            yield return null;
            Assert.That(Object.FindObjectsByType<UnityEngine.UI.Text>().Any(each => each.text == "A badge is waiting"), Is.True, "At the top level the chest still talks of points.");
        }

        /// <summary>Stage 1's last arena has no room after it. Each knight crosses into the next stage without moving the other, and the
        /// slime they walked into stays behind with its stage. A wipe past it wakes both in the room that stage opens on.</summary>
        [UnityTest]
        public IEnumerator A_last_arena_without_a_room_hands_over_moving_nobody_and_a_wipe_wakes_both_in_the_next_stages_room()
        {
            yield return ContinueFrom("chapter-1", 1, 1, players: 2, ChapterOne);
            foreach (int arena in new[] { 2, 3 })
            {
                PlaceThem(Arena(arena).MinX + 1f, Arena(arena).MinX + 1f);
                yield return Until(() => (_runner.Run.ArenaIndex, _runner.Phase) == (arena, StagePhase.GateOpen), $"arena {arena + 1} never began and went quiet");
            }

            _runner.SpawnsEnabled = true;
            yield return Until(() => SceneLoaded("Chapter1Stage2"), "the next stage never streamed in behind the last arena");
            StagePerformer slime = Performer("BigSlime");
            float line = InStage<StageExitMarker>().X;
            Assert.That(Object.FindObjectsByType<WorldInteractable>().Count(each => each.Position.x > line), Is.EqualTo(4),
                "The chest and shopkeeper of the next stage's two rooms were not there before anyone came in.");
            PlaceThem(line - 1f, line - 3f);
            (Vector3 behind, Vector3 ahead) = (_partner.Position, new Vector3(line + 3f, 0f, 1f));
            yield return WalkTo(ahead, "past the exit, alone");
            yield return Steps(10);
            AssertNotMoved(behind, "Player two, still in the last arena, as player one crossed");

            ahead = _player.Position;
            yield return Walk(_partner, move => _partnerInput.Set(move, CommandButtons.None), new Vector3(line + 1f, 0f, -1f), 0.45f, "past the exit, second");
            yield return Until(() => _runner.StageIndex == 2, "the machine never handed over to the next stage");
            yield return Steps(10);
            AssertNotMoved(ahead, "Player one, as player two crossed after them", _player);
            Assert.That(slime != null && slime.Size > 1.5f, Is.True, "The slime vanished from the road as they walked into it.");

            yield return WalkToX(RoomAfter(0).EntryX + 0.5f, "the room the next stage opens on");
            yield return Until(() => _runner.Run.CheckpointArena == 0, "the next stage's room was never banked");
            yield return Wipe();
            Assert.That((_runner.StageIndex, _runner.Phase) == (2, StagePhase.AtCheckpoint), Is.True, "The wipe did not come back standing in the room.");
            Assert.That(new[] { _player, _partner }.Max(knight => Vector3.Distance(knight.Position, RoomAfter(0).RespawnPosition)), Is.LessThan(2f));
        }

        /// <summary>Inside the big slime is water: a held Jump swims up to its top and letting go sinks slowly, for the knight who is
        /// in it and nobody else. The chest and the shop are used from up there. With the stage behind gone, walking or being
        /// knocked back left ends at the slime's edge, on its floor.</summary>
        [UnityTest]
        public IEnumerator Inside_the_slime_one_knight_swims_to_the_chest_and_the_shop_and_neither_can_leave_by_the_way_in()
        {
            yield return ContinueFrom("chapter-1", 2, 0, players: 2, ChapterOne);
            CheckpointRoomMarker room = RoomAfter(0);
            float top = room.Water.Height;
            foreach (InteractionKind kind in new[] { InteractionKind.Chest, InteractionKind.Shopkeeper })
            {
                PlaceThem(Object.FindObjectsByType<WorldInteractable>().First(each => each.Kind == kind && each.Position.x < room.MaxX).Position.x, room.MinX - 1f);
                yield return Steps(2);
                (Vector3 one, Vector3 two) = (_player.Position, _partner.Position);
                _input.Set(Vector2.zero, CommandButtons.Jump);
                _partnerInput.Set(Vector2.zero, CommandButtons.Jump);
                yield return Until(() => _player.Position.y > top - 0.05f, "a held Jump never swam to the top");
                yield return Steps(60);
                Assert.That((_player.Position.y, _player.IsSwimming), Is.EqualTo((top, true)), "They did not stay at the water's top.");
                Assert.That((_partner.Position.y, _partner.IsSwimming), Is.EqualTo((0f, false)), "Player two, not in the water, swam.");
                AssertNotMoved(one + Vector3.up * top, "Player one, swimming straight up", _player);
                AssertNotMoved(two, "Player two, jumping behind the slime");

                bool isShop = kind == InteractionKind.Shopkeeper;
                SpeechBubble bubble = Object.FindAnyObjectByType<SpeechBubble>();
                Assert.That(!isShop || bubble.Saying != null, Is.True, "The shopkeeper says nothing to a knight in his reach.");
                yield return Press(CommandButtons.Light);
                Assert.That(_driver.TryGetOpenScreen(0, out InteractionKind open) && open == kind, Is.True, $"The {kind} did not open from the water's top.");
                yield return null;
                Assert.That(!isShop || bubble.Saying == null, Is.True, "The shopkeeper went on talking over his open shop.");
                _driver.CloseScreen(0);
                yield return Steps(20);
                Assert.That(_player.Position.y, Is.InRange(top - room.Water.SinkSpeed, top - 0.1f), "Letting go did not sink them slowly.");
            }

            float edge = Arena(0).MinX;
            _input.Set(Vector2.left, CommandButtons.None);
            typeof(CharacterActor).GetMethod("ApplyImpulse", Hidden).Invoke(_partner, new object[] { Vector3.left * 40f });
            yield return Until(() => _player.Position.x <= edge + 0.01f, "player one never reached the way in");
            yield return Steps(60);
            Assert.That(new[] { _player, _partner }.All(knight => knight.Position.x >= edge && knight.IsGrounded), Is.True, "A knight left by the way they came in.");
        }

        /// <summary>The slime's far end stirs for the knight who is there first, squeezes while both are, and starts over when one leaves
        /// in the middle of it. It throws the living at once, in no jump and a lane each, out of the opening however they swim against
        /// it. A wipe past it wakes both inside. A knight on the floor stays, and holds back neither the camera nor the chapter's end.</summary>
        [UnityTest]
        public IEnumerator The_slime_throws_both_out_together_once_both_wait_at_its_end_and_leaves_a_downed_knight_in_it()
        {
            yield return ContinueFrom("chapter-1", 2, 0, players: 2, ChapterOne);
            Vector3 opening = InStage<NpcMarker>(spot => spot.name == "Opening").transform.position;
            _input.Set(Vector2.zero, CommandButtons.Jump);
            _partnerInput.Set(Vector2.down, CommandButtons.None);
            float furthest = 0f;
            Vector3[] last = new Vector3[2];
            _driver.Stepped += _ => furthest = Mathf.Max(furthest, Vector3.Distance(last[0], last[0] = _player.Position), Vector3.Distance(last[1], last[1] = _partner.Position));
            foreach (float away in new[] { 4f, 0f, 4f, 0f })
            {
                PlaceThem(opening.x, opening.x - away);
                (last[0], last[1]) = (_player.Position, _partner.Position);
                yield return Steps(60);
                Assert.That(_runner.Run.ArenaIndex == 0 && Performer("Opening").Pose == (away > 0f ? 0 : 1), Is.True, "It did not stir for one, squeeze for two, or start over.");
            }

            yield return Until(() => _runner.Run.ArenaIndex == 1, "it never threw them out");
            Assert.That(new[] { _player, _partner }.Max(knight => Vector3.Distance(knight.Position, opening)), Is.LessThan(1.6f), "One went out beside the opening.");
            yield return Until(() => _player.IsGrounded || _partner.IsGrounded, "neither came down");
            yield return Steps(2);
            Assert.That(new[] { _player, _partner }.All(knight => knight.IsGrounded && knight.Position.x > Arena(1).MinX), Is.True, "They did not land in the arena together.");
            Assert.That((furthest < 0.6f, Mathf.Abs(_player.Position.z - _partner.Position.z) > 1f), Is.EqualTo((true, true)), $"One went {furthest:F2} in a step, or they share a lane.");

            yield return Wipe();
            Assert.That((_runner.Run.ArenaIndex, _runner.Phase) == (0, StagePhase.AtCheckpoint), Is.True, "The wipe did not wake them inside the slime.");
            PlaceThem(opening.x, opening.x - 4f);
            yield return DownThePartner();
            Vector3 body = _partner.Position;
            yield return Until(() => _runner.Run.ArenaIndex == 1, "one knight standing was never thrown");
            yield return Steps(40);
            AssertNotMoved(body, "A downed player, as their partner was thrown");
            Assert.That(_driver.Bounds.MinX, Is.GreaterThan(body.x), "The body holds the camera back.");
            yield return PushRight(() => Object.FindAnyObjectByType<ResultsScreen>().IsOpen, "the end of the chapter");
            Assert.That(_player.Element != _partner.Element && new[] { _player, _partner }.All(knight => GameSession.Find().Progress.HasWon("chapter-1", 0, knight.Element)), Is.True,
                "Both knights beat the chapter, and not both are remembered for it.");
        }

        /// <summary>The pit's last slime, beaten with nobody near it, flies whole onto the gate, and the way opens once that lies flat.
        /// A knight who stands under it is not hurt, and nobody is past it before. A wipe as it falls stands the gate up again, and
        /// from the room past it it stays flat. The crowd cheers when a knight is hurt and boos when the slime is beaten.</summary>
        [UnityTest]
        public IEnumerator The_last_slime_falls_on_the_gate_and_only_then_lets_both_out()
        {
            yield return ContinueFrom("chapter-1", 2, 0, players: 2, ChapterOne);
            Vector3 opening = InStage<NpcMarker>(spot => spot.name == "Opening").transform.position;
            Vector3 gate = InStage<NpcMarker>(spot => spot.name == "Gate").transform.position;
            _runner.SpawnsEnabled = true;
            EnemyActor slime = null;
            var seen = new List<string>();
            _driver.Stepped += _ => seen.Add(slime == null ? "" : $"{(slime.Position.y > 0.01f ? "in the air" : "down")}, gate {Performer("Gate")?.Pose}, {_runner.Phase}");
            void TellOfAHitOn(Component who) => typeof(SimulationDriver).GetMethod("RaiseReplicatedHit", Hidden).Invoke(_driver, new object[] { new HitEvent(null, who, 1f, gate, false) });
            foreach (bool wipes in new[] { true, false })
            {
                PlaceThem(opening.x, opening.x);
                yield return Until(() => _runner.Run.ArenaIndex == 1, "they were never thrown into the pit");
                typeof(StageRun).GetField("_nextWave", Hidden).SetValue(_runner.Run, _runner.Run.Spec.Arenas[1].WaveCount - 1);
                yield return Until(() => _runner.Run.FallAhead > 0, "the last wave was never one slime alone");
                slime = Object.FindAnyObjectByType<EnemyActor>();
                Place(_player, gate);
                Place(_partner, new Vector3(Arena(1).MaxX - 5f, 0f, -1f));
                TellOfAHitOn(_partner);
                yield return Steps(2);
                Assert.That((Wearing("crowd-") >= 60, Wearing("-cheer")), Is.EqualTo((true, Wearing("crowd-"))), "Not the whole crowd cheered when a knight was hurt.");
                if (wipes)
                {
                    // So late that the countdown ends before the slime is down: what has not landed is not won.
                    _driver.DebugDownPlayers();
                    yield return Steps(95);
                }

                seen.Clear();
                Beat(slime);
                TellOfAHitOn(slime);
                yield return Until(() => slime.Position.y > 1f, "the beaten slime never flew");
                Assert.That(Wearing("-cheer"), Is.Zero, "Not the whole crowd booed when the slime was beaten.");
                if (wipes)
                {
                    yield return Until(() => !_player.Condition.IsDown && !_partner.Condition.IsDown, "the wipe never stood both players back up");
                    yield return Steps(2);
                    Assert.That((_runner.Run.ArenaIndex, slime == null, Performer("Gate") == null), Is.EqualTo((0, true, true)), "The wipe did not put the fight back as it was.");
                }
            }

            yield return PushRight(() => _runner.Phase == StagePhase.GateOpen || _player.Position.x > Arena(1).MaxX, "the open way");
            yield return Steps(2);
            Assert.That(string.Join("; ", seen.Where(line => line != "").Distinct()), Is.EqualTo("down, gate 0, Fighting; in the air, gate 0, Fighting; down, gate 1, Fighting; down, gate 1, GateOpen"));
            Assert.That((Vector3.Distance(slime.Position, gate) < StoodStillTolerance, Object.FindObjectsByType<EnemyActor>().Length), Is.EqualTo((true, 0)), $"It came down at {slime.Position}, or in pieces.");
            Assert.That(new[] { _player, _partner }.All(knight => knight.Condition.Health.Current == knight.Condition.Health.Max), Is.True, "It hurt a knight as it fell.");

            yield return ClearInto(1);
            Assert.That(Performer("Gate").Pose, Is.EqualTo(1), "The gate stood up behind them.");
        }

        private static StagePerformer Performer(string name) =>
            System.Array.Find(Object.FindObjectsByType<StagePerformer>(), each => each.name == $"StandIn{name}(Clone)");

        private void PlaceThem(float one, float two)
        {
            Place(_player, new Vector3(one, 0f, 1f));
            Place(_partner, new Vector3(two, 0f, -1f));
        }

        private void AssertNotMoved(Vector3 from, string who, CharacterActor body = null) => Assert.That(Vector3.Distance(from, (body ?? _partner).Position),
            Is.LessThan(StoodStillTolerance), $"{who}, went from x={from.x:F2} to x={_partner.Position.x:F2}.");

        private IEnumerator DownThePartner()
        {
            _driver.DebugDownPlayer(_partner.PlayerId.Value);
            yield return Steps(15);
            Assert.That(_partner.Condition.IsDown, Is.True, "Player two would not stay down.");
            yield return Until(() => HudSays("Player Canvas", "DOWN") && HudSays("Revive Canvas", "On the beat"), "nothing says they are down and how to help");
            PhoneSizes.AssertOn("Revive Canvas");
        }

        private IEnumerator Wipe()
        {
            _driver.DebugDownPlayers();
            yield return Until(() => HudSays("Revive Canvas", "WIPED OUT"), "nothing said the attempt was over");
            PhoneSizes.AssertOn("Revive Canvas");
            yield return Until(() => !_player.Condition.IsDown && !_partner.Condition.IsDown, "the wipe never stood both players back up");
        }

        /// <summary>Continue resumes at the stage, the checkpoint room and the wallet the save names, with nothing spawning
        /// (D49, D51, D52). Walking out of that last room ends the chapter, and the results screen holds the world paused,
        /// gives the pause back if it is ever switched off, and leaves only for an A pressed after it could be read.</summary>
        [UnityTest]
        public IEnumerator Continue_resumes_where_the_save_says_and_the_results_screen_gives_its_pause_back()
        {
            // The last stage's only checkpoint room is the one after its final arena.
            const int ResumeCheckpointArena = 2;
            yield return ContinueFrom("fixture", 1, ResumeCheckpointArena);

            Assert.That(_runner.StageIndex, Is.EqualTo(1), "Continue did not resume at the saved stage.");
            Assert.That(SceneLoaded(StageTwoScene), Is.True, "The resumed stage's geometry is not the one that streamed in.");
            Assert.That(_bag.Wallet.Balance, Is.EqualTo(77), "The saved wallet never came back into the machine (D51).");
            Assert.That(_runner.Run.CheckpointArena, Is.EqualTo(ResumeCheckpointArena), "Continue did not resume at the checkpoint the save names (D49).");
            Assert.That(_runner.Run.ArenaIndex, Is.EqualTo(ResumeCheckpointArena), "A resume comes back at the arena its checkpoint room follows (D49).");
            Assert.That(_runner.Phase, Is.EqualTo(StagePhase.AtCheckpoint), "A resume comes back standing in the room, not fighting past it (D49).");
            Assert.That(_runner.Run.Alive, Is.Zero, "Enemies are alive in the room the players just resumed into (D49).");
            Assert.That(Vector3.Distance(_player.Position, RoomAfter(ResumeCheckpointArena).RespawnPosition), Is.LessThan(2f),
                "The resume put the player somewhere other than the room's respawn point.");

            ResultsScreen results = Object.FindAnyObjectByType<ResultsScreen>();
            yield return PushRight(() => results.IsOpen, "the end of the chapter");
            Assert.That(_driver.PausedForScreen, Is.True, "The results screen is up and the world is still running underneath it.");
            PhoneSizes.AssertOn("Results Canvas");
            yield return TapWhilePaused(CommandButtons.Confirm);
            Assert.That(SceneManager.GetActiveScene().name, Is.Not.EqualTo(FrontendScene),
                "A pressed as the results came up left them before they could be read.");

            results.enabled = false;
            yield return null;
            Assert.That(_driver.PausedForScreen, Is.False, "A disabled results screen kept the pause: a frozen game with no menu on screen.");
            results.enabled = true;
            yield return null;
            Assert.That(_driver.PausedForScreen, Is.True, "The results screen came back up over a world nobody stopped.");

            // Escape on the results is Back inside a menu (D57): the next A would flip a setting hidden behind them.
            yield return TapWhilePaused(CommandButtons.Back | CommandButtons.Pause);
            Assert.That(Object.FindAnyObjectByType<PauseMenu>().IsOpen, Is.False, "Escape on the results screen opened the settings under it.");

            _input.Set(Vector2.zero, CommandButtons.Light);
            yield return RealSeconds(0.8f);
            yield return TapWhilePaused(CommandButtons.Light | CommandButtons.Confirm);
            yield return UntilFrames(() => SceneManager.GetActiveScene().name == FrontendScene, "A on the results screen did not go back to the front door while another button was stuck down");
        }

        /// <summary>A file this build refused, from a newer version or corrupt, is somebody's whole save, and the session that
        /// refused it starts with an empty stash: nothing is written for the rest of the run (D52).</summary>
        [UnityTest]
        public IEnumerator A_refused_save_is_never_written_over()
        {
            string untouchable = SaveCodec.Encode(SaveGame.Fresh().WithVersion(SaveCodec.CurrentVersion + 1));
            _store.Write(SaveName, untouchable);

            yield return Boot();
            Assert.That(Object.FindAnyObjectByType<FrontendFlow>().Ending, Does.Contain("newer"), "The title says nothing about it.");
            yield return LaunchFromTheFrontDoor(expectContinue: false);

            SaveService saves = Object.FindAnyObjectByType<SaveService>();
            Assert.That(saves.WritingBlocked, Is.True,
                "A save this build refused did not block writing, so the next checkpoint overwrites it (D52).");

            // The service says so once per run, loudly, and this is the assertion that it does.
            LogAssert.Expect(LogType.Error, new Regex("refusing to autosave"));

            yield return ClearInto(theRoomAfterArena: 0);
            Assert.That(saves.Writes, Is.Zero, "A refused save was written over at the first checkpoint (D52).");
            Assert.That(Blob(), Is.EqualTo(untouchable), "The refused file on disk was modified.");
        }

        /// <summary>The camera is fixed side-on (D15): it pans and pulls back to keep both players in frame, and never turns.</summary>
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

        /// <summary>From the spawn, where the camera stops furthest left, every point it sees lands on the stage's drawn floor,
        /// wall or doorway, and the drawn floor lies under every place a player can stand.</summary>
        [UnityTest]
        public IEnumerator From_the_spawn_the_camera_sees_the_castle_not_the_void()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            yield return Steps(60);

            List<Renderer> drawn = _runner.StageScene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Renderer>()).ToList();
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

        /// <summary>A downed hero, a dying enemy and an emptied dummy are washed pale and never drawn dark. Three stars circle
        /// the downed hero alone until the revive (D64), which a partner already in the room ahead can walk back for (D53).</summary>
        [UnityTest]
        public IEnumerator Every_body_that_is_out_is_washed_pale_and_a_downed_hero_sees_stars()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the first arena's gate never opened");
            int Stars(CharacterActor who) => Alive(who, "KoStars").Count;
            List<MaterialPropertyBlock> rest = DrawnWith(_partner);
            yield return DownThePartner();
            Assert.That(new[] { Stars(_player), Stars(_partner) }, Is.EqualTo(new[] { 0, 3 }), "Three stars circle the downed player alone (D64).");
            AssertWashedPale(Tinted(_partner), rest, "A downed hero");

            yield return StepOutOfTheirLane();
            yield return WalkToX(RoomAfter(0).EntryX + 0.5f, "the room ahead");
            yield return Until(() => _runner.Phase == StagePhase.AtCheckpoint, "the room never opened for the surviving player");
            yield return WalkTo(_partner.Position + Vector3.left, "their downed partner");
            for (int press = 0; press < 40 && _partner.Condition.IsDown; press++)
            {
                yield return Press(CommandButtons.Light);
                yield return Steps(15);
            }

            Assert.That(_partner.Condition.IsDown, Is.False, "Player one never revived their partner.");
            Assert.That(Stars(_partner), Is.Zero, "The stars outlasted the revive.");

            EnemyActor enemy = Spawn("Caster", _player.Position + new Vector3(3f, 0f, 0f));
            yield return Steps(5);
            rest = DrawnWith(enemy);
            Beat(enemy);
            yield return null;
            Assert.That(enemy.IsDepleted, Is.True, "The enemy did not die.");
            Assert.That(DrawnWith(enemy).Last().GetTexture("_BaseMap"), Is.EqualTo(enemy.Definition.Hurt.Face), "A beaten slime keeps a straight face.");
            AssertWashedPale(Tinted(enemy), rest, "A dying enemy");

            yield return WalkToX(RoomAfter(0).EntryX + 0.5f, "the room's dummy");
            yield return Steps(60);
            TrainingDummy dummy = InStage<TrainingDummy>(d => Mathf.Abs(d.Position.x - _player.Position.x) < 8f);
            rest = DrawnWith(dummy);
            typeof(TrainingDummy).GetField("_health", Hidden).SetValue(dummy, Health.FromValues(dummy.Health.Max, 0f));
            typeof(TrainingDummy).GetField("_respawnIn", Hidden).SetValue(dummy, 100000);
            yield return null;
            yield return null;
            Assert.That(dummy.IsDepleted, Is.True, "The dummy did not empty.");
            AssertWashedPale(Tinted(dummy), rest, "An emptied dummy");
        }

        /// <summary>What each part of this body is drawn with now.</summary>
        private static List<MaterialPropertyBlock> DrawnWith(Component who) => Tinted(who).ConvertAll(part =>
        {
            var block = new MaterialPropertyBlock();
            part.GetPropertyBlock(block);
            return block;
        });

        /// <summary>The stage's own wave rolls each slime an element (the switch is on its data). Each size stands at its
        /// height, in its element's colour under a face that is never tinted, and faces its way. Its face is its tell, and
        /// only the small one, whose body keeps its shape, swells with it. Only an elite has a front, see-through over its item.</summary>
        [UnityTest]
        public IEnumerator A_stages_slimes_are_drawn_in_the_elements_they_rolled()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            typeof(SimulationDriver).GetField("_noElementShare", Hidden).SetValue(_driver, 0f);
            _runner.SpawnsEnabled = true;
            yield return Until(() => Object.FindObjectsByType<EnemyActor>().Length == 3, "the first wave never came");
            _runner.SpawnsEnabled = false;
            Assert.That(Object.FindObjectsByType<EnemyActor>(), Has.All.Matches<EnemyActor>(slime => !slime.Spec.Tuning.Element.IsNone),
                "The wave's element switch never reached the spawner.");

            string[] sizes = { "SlimeGrunt", "SlimeRanged", "SlimeBrute" };
            float[] filledOfTheCanvas = { 0.703f, 0.656f, 0.702f };
            for (int i = 0; i < sizes.Length; i++)
            {
                foreach (EnemyActor other in Object.FindObjectsByType<EnemyActor>())
                {
                    Beat(other); // Left alive, they sometimes knock out the knight the next one is to hide.
                }

                Place(_partner, new Vector3(_partner.Position.x, 0f, 0f));
                EnemyActor slime = Spawn(sizes[i], _partner.Position + new Vector3(4f, 0f, 0f), rollsElement: true);
                const int Boots = 3;
                if (i == 2)
                {
                    Hold(slime, Boots);
                }

                yield return null;

                List<Renderer> layers = Tinted(slime);
                Renderer card = layers[0];
                Color Laid(int layer) => DrawnWith(slime)[layer].GetColor("_BaseColor");
                Color Body(int layer) => (Laid(layer).linear * 0.552f).gamma;
                Color element = _driver.ColorOf(slime.Spec.Tuning.Element, overDrawing: true);
                float Off(int layer) => ((Vector3)(Vector4)(Body(layer) - element)).magnitude;
                for (int layer = 0; layer < layers.Count - 1; layer++)
                {
                    Assert.That(Off(layer), Is.LessThan(0.01f), $"{sizes[i]} is not its element's colour.");
                }

                Assert.That(layers.Select((_, layer) => Laid(layer).a), Is.EqualTo(i == 2 ? new[] { 1f, 0.45f, 1f } : new[] { 1f, 1f }),
                    $"{sizes[i]} has a front over an item alone, or hides how see-through its back is.");
                Assert.That(Laid(layers.Count - 1), Is.EqualTo(Color.white), $"{sizes[i]} has a tinted face.");
                Assert.That(layers.Skip(1).Prepend(slime.GetComponentInChildren<SpriteRenderer>()).Prepend(card).Select(part => part.sortingOrder),
                    Is.Ordered.And.Unique.And.All.Negative, "Back, item, front, face, and all of it under the effects.");
                Assert.That(layers.Select(part => part.sharedMaterial.GetFloat("_ZWrite")), Has.All.EqualTo(1f), "It must hide what stands behind it.");
                Assert.That(card.bounds.size.y * filledOfTheCanvas[i], Is.EqualTo(i + 1f).Within(0.01f), $"{sizes[i]} is drawn at the wrong height.");
                Assert.That(PictureIn(slime), Is.EqualTo(i == 2 ? _driver.ItemIcons.For(Boots, QualityRank.Clean).Drawing : null), "Only an elite shows an item, and it is the one it holds.");

                foreach (float lane in new[] { 1f, -1f })
                {
                    Place(_partner, slime.Position + new Vector3(0.3f, 0f, lane));
                    yield return Steps(15);
                    Assert.That(Laid(0).a < 0.9f, Is.EqualTo(i > 0 && lane > 0f), $"{sizes[i]} is see-through only while it hides a knight.");
                }

                Place(_partner, slime.Position + Vector3.left * 4f);
                bool OnTheGround() => slime.IsGrounded && slime.PreviousPosition.y == slime.Position.y; // Small ones jump too.
                float Hop() => card.transform.parent.position.y - slime.Position.y;
                yield return Until(() => OnTheGround() && Hop() > 0.02f * slime.Definition.CardHeight, $"{sizes[i]} does not hop as it goes");
                yield return Until(() => slime.TelegraphFraction > 0.1f && OnTheGround(), $"{sizes[i]} never began to wind up");
                Assert.That(Hop(), Is.EqualTo(0f).Within(0.001f), $"{sizes[i]} still hops as it winds up.");
                yield return Until(() => slime.TelegraphFraction > 0.9f, $"{sizes[i]} never wound up");
                Assert.That(DrawnWith(slime).Last().GetTexture("_BaseMap"), Is.EqualTo(slime.AttackLook.Windup.Face), $"{sizes[i]} does not show that it is about to strike.");
                Assert.That(card.bounds.size.y > slime.Definition.CardHeight * 1.2f, Is.EqualTo(i == 0), $"{sizes[i]} swells only if its wind-up has no body of its own.");
                Assert.That(card.transform.lossyScale.x > 0f, Is.EqualTo(slime.Facing == Facing.Right), $"{sizes[i]} faces the wrong way.");
                if (i == 0)
                {
                    slime.GetType().GetMethod("StartMerging", Hidden).Invoke(slime, new object[] { slime });
                    yield return Until(() => slime.SwellFraction > 0.5f, "it never swelled toward its other half");
                    Assert.That((card.bounds.size.y > slime.Definition.CardHeight * 1.1f, Off(0) < 0.01f), Is.EqualTo((true, true)), "One that merges swells in its own colour.");
                }

                Assert.That(_runner.Grow(slime), Is.EqualTo(i < 2), $"{sizes[i]} should have a next size only if there is one.");
                yield return Until(() => i == 2 || slime.SwellFraction > 0.9f, $"{sizes[i]} never grew");
                Assert.That(i == 2 || (card.bounds.size.y > slime.Definition.GrowsInto.CardHeight * 0.9f && Body(0).g < 0.2f), Is.True, $"{sizes[i]} does not swell to its next size, purple, as it grows.");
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
                && (1f - enemy.TelegraphFraction) * enemy.Attack.StartupSteps <= StepsBeforeTheBlow, "it never wound up");
            yield return Press(CommandButtons.Jump);
            yield return Until(() => enemy.Phase == EnemyPhase.Recovery, "its blow never came");

            var underTheJump = new Vector3(_player.Position.x, enemy.Position.y, _player.Position.z);
            Assert.That(HitResolver.Resolve(enemy.Position, enemy.Facing, enemy.Attack, new[] { underTheJump }, new List<int>()),
                Is.EqualTo(1), "The jumper was never in the blow's way, so this proves nothing.");
            Assert.That(struck, Is.EqualTo(new[] { _partner }), "One blow should miss the player in the air and hit the one on the ground.");
        }

        /// <summary>The rules on trial, each alone and all of them off by default: a wave thrown in, a light that no longer
        /// stops a wind-up, a thrown body that bowls, and a knight alone who gets up once.</summary>
        [UnityTest]
        public IEnumerator Each_rule_on_trial_changes_its_own_part_of_a_fight_and_is_off_until_chosen()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false);
            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the first arena's gate never opened");
            PropertyInfo trials = typeof(SimulationDriver).GetProperty("Trials", Hidden);
            Assert.That(trials.GetValue(_driver), Is.EqualTo(default(Trials)), "Nothing on trial may be on until Michael chooses it.");
            Vector3 home = _player.Position;
            Vector3 Beside(float x) => home + new Vector3(x, 0f, 0f);

            trials.SetValue(_driver, new Trials { FallsIn = true });
            float edge = _driver.Bounds.MaxX;
            EnemyActor thrown = Spawn("SlimeGrunt", new Vector3(edge - 1f, home.y, 0f));
            Assert.That(thrown.Position.x, Is.GreaterThan(edge), "It did not start beyond the edge.");
            float highest = 0f;
            yield return Until(() =>
            {
                highest = Mathf.Max(highest, thrown.Position.y - home.y);
                return highest > 1f && thrown.Position.y - home.y < 0.01f;
            }, "it never landed");
            Assert.That(thrown.Position.x, Is.EqualTo(edge - 1f).Within(0.3f), "It did not land where the wave stands.");
            Object.Destroy(thrown.gameObject);

            typeof(SimulationDriver).GetMethod("SetEncounter", Hidden).Invoke(_driver, new object[] { new EncounterInputs(1, 2f, 1f, 5f, 1f, 1f, ElementalMultipliers.Neutral) });
            foreach (WindupsHold holds in new[] { WindupsHold.Nobody, WindupsHold.EveryoneOnHard })
            {
                trials.SetValue(_driver, new Trials { WindupsHold = holds });
                Place(_player, home);
                EnemyActor winding = Spawn("SlimeGrunt", Beside(1f));
                yield return Until(() => winding.Phase == EnemyPhase.Telegraph, "it never wound up");
                float health = winding.Health.Current;
                bool isStopped = false;
                _input.Set(Vector2.zero, CommandButtons.Light);
                yield return Until(() =>
                {
                    isStopped |= winding.Phase == EnemyPhase.Staggered;
                    return winding.Phase != EnemyPhase.Telegraph;
                }, "its wind-up never ended");
                _input.Set(Vector2.zero, CommandButtons.None);
                Assert.That(winding.Health.Current, Is.LessThan(health), "The light missed, so this proves nothing.");
                Assert.That(isStopped, Is.EqualTo(holds == WindupsHold.Nobody), $"A light on a begun wind-up, held by {holds}.");
                Object.Destroy(winding.gameObject);
                yield return Steps(60);
            }

            trials.SetValue(_driver, new Trials { BodiesBowl = true });
            Place(_player, home);
            EnemyActor near = Spawn("SlimeGrunt", Beside(1.2f));
            EnemyActor behind = Spawn("SlimeGrunt", Beside(2.4f));
            float whole = behind.Health.Current;
            float standsAt = 0f;
            _driver.HitLanded += hit => standsAt = hit.Target == behind && standsAt == 0f ? near.Position.x : standsAt;
            Hurt(near, near.Health.Current - 1f);
            yield return Press(CommandButtons.Light);
            yield return Until(() => behind.Health.Current < whole, "the thrown body bowled into nothing");
            Assert.That(standsAt, Is.GreaterThan(home.x + 1.4f), "The one behind was struck by the blow itself.");
            Object.Destroy(behind.gameObject);
            yield return Steps(60);

            object Ask(string method, params object[] with) => typeof(SimulationDriver).GetMethod(method, Hidden).Invoke(_driver, with);
            float given = 0f;
            IEnumerator PunchUntil(EnemyActor body, System.Func<bool> isDone, string what)
            {
                float dry = 0f;
                typeof(CharacterActor).GetField("_mana", Hidden).SetValue(_player, ManaPool.FromValues(100f, 0f));
                yield return Until(() =>
                {
                    given = _player.Mana.Current - dry;
                    dry = _player.Mana.Current;
                    float way = body.Position.x - _player.Position.x;
                    bool isNear = Mathf.Abs(way) < 1.3f;
                    _input.Set(new Vector2(isNear ? Mathf.Sign(way) * 0.1f : Mathf.Sign(way), 0f), isNear && _driver.Frame % 12 < 5 ? CommandButtons.Light : CommandButtons.None);
                    return isDone();
                }, what);
                _input.Set(Vector2.zero, CommandButtons.None);
            }

            foreach (bool isOn in new[] { false, true })
            {
                trials.SetValue(_driver, new Trials { ThrowsFriendsHigh = isOn, BoltsPierce = isOn, FightingFeedsMagic = isOn });
                Place(_player, home);
                Ask("Shove", _player, _player, new Vector3(0f, 11f, 0f), 0);
                float height = 0f;
                yield return Until(() =>
                {
                    float before = height;
                    height = Mathf.Max(height, _player.Position.y - home.y);
                    return height > 0.5f && height == before;
                }, "the friend was not thrown up");
                Assert.That(height, isOn ? Is.GreaterThan(2f) : Is.LessThan(1.6f), "How high a throw of 11 lifts a friend.");
                yield return Until(() => _player.Position.y - home.y < 0.01f, "the friend never came down");

                EnemyActor[] lane = { Spawn("SlimeGrunt", Beside(2f)), Spawn("SlimeGrunt", Beside(3.5f)) };
                var struck = new List<object>();
                void Note(HitEvent hit) => struck.Add(hit.Target);
                _driver.HitLanded += Note;
                Ask("SpawnCastBolt", _player, MagicKit.Default.Splash.Attack.WithPower(1f, 8f), 14f);
                yield return Until(() => _driver.Projectiles.Count == 0, "the bolt never ended");
                _driver.HitLanded -= Note;
                Assert.That(struck.Count(lane.Contains), Is.EqualTo(isOn ? 2 : 1), "How many of the two in its lane a bolt hits, each once.");
                Object.Destroy(lane[1].gameObject);
                Object.Destroy(lane[0].gameObject);

                Place(_player, home);
                EnemyActor unburnt = Spawn("SlimeGrunt", Beside(1.2f));
                yield return PunchUntil(unburnt, () => unburnt.Health.Current < unburnt.Health.Max, "the light missed");
                Assert.That(given, isOn ? Is.GreaterThanOrEqualTo(2f) : Is.LessThan(1f), "What a weapon's hit gives.");
                Object.Destroy(unburnt.gameObject);
                yield return Steps(60);
            }

            trials.SetValue(_driver, default(Trials));
            Loadout worn = _player.GetComponent<PlayerInventory>().Inventory.Loadout;
            ItemInstance plain = worn.Weapon;
            var strong = new ItemInstance(plain.Identity, plain.Quality, plain.CoreStats,
                new[] { new AffixRoll(AffixId.HeavyBursts, 1f), new AffixRoll(AffixId.ThirdLightShoots, 1f), new AffixRoll(AffixId.KillGivesMana, 1f) }, 1);
            foreach (ItemInstance weapon in new[] { plain, strong })
            {
                bool isStrong = weapon.AffixCount == 3;
                typeof(Loadout).GetMethod("Swap", Hidden).Invoke(worn, new object[] { ItemSlot.Weapon, 0, weapon });
                Place(_player, home);
                EnemyActor front = Spawn("SlimeBrute", Beside(1.2f));
                EnemyActor back = Spawn("SlimeBrute", Beside(-1.6f));
                float whole2 = back.Health.Current;
                yield return Press(CommandButtons.Heavy);
                yield return Until(() => front.Health.Current < front.Health.Max, "the heavy missed");
                Assert.That(back.Health.Current < whole2, Is.EqualTo(isStrong), "A heavy bursts behind the wearer only with the power.");
                Object.Destroy(back.gameObject);
                yield return Steps(60);

                Place(_player, front.Position - new Vector3(1.2f, 0f, 0f));
                bool hasShot = false;
                yield return Until(() =>
                {
                    _input.Set(Vector2.zero, _driver.Frame % 12 < 5 ? CommandButtons.Light : CommandButtons.None);
                    hasShot |= _driver.Projectiles.Any(shot => shot.FromPlayer);
                    return _player.LightInChain == 2 && _player.CombatPhase == AttackPhase.Recovery;
                }, "the third light never came");
                _input.Set(Vector2.zero, CommandButtons.None);
                Assert.That(hasShot, Is.EqualTo(isStrong), "The third light shoots only with the power.");
                yield return Steps(60);

                Hurt(front, front.Health.Current - 1f);
                Place(_player, front.Position - new Vector3(1.2f, 0f, 0f));
                yield return PunchUntil(front, () => front.IsDepleted, "the light missed");
                Assert.That(given, isStrong ? Is.GreaterThanOrEqualTo(4f) : Is.LessThan(1f), "What a kill gives.");
                yield return Steps(90);
                foreach (EnemyActor piece in _driver.Targets.Ordered.OfType<EnemyActor>().ToArray())
                {
                    Object.Destroy(piece.gameObject);
                }

                yield return Steps(2);
            }

            trials.SetValue(_driver, new Trials { SecondWind = true });
            Hurt(_player, 1e6f);
            yield return Until(() => _player.Condition.IsDown, "they never fell");
            yield return Until(() =>
            {
                _input.Set(Vector2.zero, _player.Revive.IsActive && _player.ReviveBeat < 0.9f || _driver.Frame % 4 < 2 ? CommandButtons.None : CommandButtons.Light);
                return !_player.Condition.IsDown;
            }, "they never beat their own heart back up");
            _input.Set(Vector2.zero, CommandButtons.None);
            Assert.That(_driver.AttemptEnding, Is.False);
            yield return Steps(5);
            Hurt(_player, 1e6f);
            yield return Until(() => _driver.AttemptEnding, "a second wind came twice before a chest");
        }

        /// <summary>A body wider than a player's is struck where its side is, and nobody stands inside it. Stunned late in its
        /// wind-up, it warns again from the start, and is heard to.</summary>
        [UnityTest]
        public IEnumerator A_wide_body_is_hit_at_its_edge_and_is_given_room()
        {
            yield return LaunchFromTheFrontDoor(expectContinue: false, players: 2);
            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the first arena's gate never opened");
            float reach = UnityEditor.AssetDatabase.LoadAssetAtPath<ElementDefinition>("Assets/_BattleBomb/Data/Elements/Fire.asset")
                .ToRuntime().SignatureCast.Attack.ReachX;
            EnemyActor far = Spawn("SlimeBrute", _player.Position + new Vector3(reach + 1.1f, 0f, 0f));
            float gap = 0f;
            _driver.HitLanded += hit => gap = hit.Target == far && gap == 0f ? far.Position.x - _player.Position.x : gap;
            yield return Press(CommandButtons.Magic);
            yield return Steps(20);
            Assert.That(gap, Is.GreaterThan(reach), "The cast reached its side and missed it.");

            EnemyActor near = Spawn("SlimeBrute", _partner.Position + new Vector3(0.4f, 0f, 0f));
            yield return Steps(40);
            Vector3 between = near.Position - _partner.Position;
            Assert.That(new Vector2(between.x, between.z).magnitude, Is.GreaterThan(1.9f), "The partner was left standing inside it.");

            Object.Destroy(far.gameObject);
            yield return Until(() => near.TelegraphFraction > 0.8f, "it never wound up");
            typeof(EnemyActor).GetMethod("ApplyStun", Hidden).Invoke(near, new object[] { 45 });
            int stunned = _driver.Frame;
            int warnings = 0;
            System.Action<SoundId> hear = id => warnings += id == near.AttackLook.WindupSound ? 1 : 0;
            SoundBoard.Asked += hear;
            yield return Until(() => near.Phase == EnemyPhase.Active, "it never struck");
            SoundBoard.Asked -= hear;
            Assert.That((warnings, _driver.Frame - stunned > 85), Is.EqualTo((1, true)), "After a stun its slam came without a new warning.");
        }

        /// <summary>Everything this body is drawn with that can be tinted: an enemy's back, front and face, in that order.</summary>
        private static List<Renderer> Tinted(Component who)
        {
            var body = new List<Renderer>();
            foreach (HitFlash flash in who.GetComponentsInChildren<HitFlash>())
            {
                body.Add((Renderer)typeof(HitFlash).GetField("_renderer", Hidden).GetValue(flash));
                body.AddRange((Renderer[])typeof(HitFlash).GetField("_parts", Hidden).GetValue(flash));
            }

            Assert.That(body, Is.Not.Empty, $"{who.name} has nothing to tint it.");
            return body;
        }

        /// <summary>
        /// Three pictures in one frame, so the pose cannot change between them: the body as drawn, the body
        /// drawn at rest, and no body. The body's pixels must be no darker washed than at rest, put no more
        /// of them below 45%, and lose most of their colour.
        /// </summary>
        private static void AssertWashedPale(List<Renderer> body, List<MaterialPropertyBlock> rest, string what)
        {
            Color[] washed = Shot();
            var drawnWith = new MaterialPropertyBlock[body.Count];
            for (int i = 0; i < body.Count; i++)
            {
                drawnWith[i] = new MaterialPropertyBlock();
                body[i].GetPropertyBlock(drawnWith[i]);
                body[i].SetPropertyBlock(rest[i]);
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

        /// <summary>Title, characters, chapters, launch, then takes the machine over. The screens are driven through their
        /// state machine, and a second player joins through it too, since that is what wakes the second body (D51).</summary>
        private IEnumerator LaunchFromTheFrontDoor(bool expectContinue, int players = 1, int chapter = Fixture)
        {
            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            Assert.That(flow.State.Chosen, Is.EqualTo(expectContinue ? TitleOption.Continue : TitleOption.Start),
                expectContinue
                    ? "A readable save exists, so the title must offer Continue."
                    : "No save the build can read, so the title must not offer Continue.");

            flow.State.Confirm(0);
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Characters),
                "Choosing on the title did not reach character select.");

            // Joining comes before slot one is readied: readying the last slot present moves the screen on.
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
            yield return Launch(flow, chapter);
            yield return null;
            yield return null;
            yield return TakeTheMachine();
            yield return null;
            Assert.That(GameObject.Find("Loading Screen"), Is.Null, "The loading screen stayed up over a stage that stands.");

            IReadOnlyList<CharacterActor> actors = _driver.Characters.Ordered;
            Assert.That(actors.Count, Is.EqualTo(players), "A slot nobody sits in must not wake, and a slot somebody does sit in must (D51).");
            _player = actors[0];
            _bag = _player.GetComponent<PlayerInventory>();
            DisableDevices();
            _host = _player;
            _input = _hostInput = Drive(_player);
            if (players > 1)
            {
                _partner = actors[1];
                _partnerInput = Drive(_partner);
            }

            yield return null;
        }

        private IEnumerator ContinueFrom(string id, int stage, int room, int players = 1, int chapter = Fixture)
        {
            var progress = new StoryProgress();
            progress.SetResume(id, stage, room);
            _store.Write(SaveName, SaveCodec.Encode(SaveMapper.Capture(new Sack(), new Wallet(77), new CharacterState[0], progress)));
            yield return Boot();
            yield return LaunchFromTheFrontDoor(expectContinue: true, players, chapter);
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

        private string Blob()
        {
            _store.TryRead(SaveName, out string text);
            return text;
        }

        private ArenaMarker Arena(int index) => InStage<ArenaMarker>(a => a.Index == index);

        private CheckpointRoomMarker RoomAfter(int arena) =>
            InStage<CheckpointRoomMarker>(r => r.AfterArena == arena);

        /// <summary>Walks player one across the depth band, out of the lane their partner stands in, so no nudge touches them.</summary>
        private IEnumerator StepOutOfTheirLane() =>
            WalkTo(
                new Vector3(_player.Position.x, _player.Position.y, _partner.Position.z + LaneOffset),
                "out of their partner's lane");

        private IEnumerator Press(CommandButtons button) => Tap(_input, Vector2.zero, button);

        private IEnumerator WalkToX(float x, string what) =>
            WalkTo(new Vector3(x, _player.Position.y, _player.Position.z), what);

        private IEnumerator WalkTo(Vector3 target, string what) =>
            Walk(_player, move => _input.Set(move, CommandButtons.None), target, 0.45f, what);
    }
}
