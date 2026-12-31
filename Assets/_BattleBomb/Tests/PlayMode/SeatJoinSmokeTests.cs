using System.Collections;
using System.Linq;
using System.Reflection;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Players;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.Gameplay.World.Markers;
using BattleBomb.Platform;
using BattleBomb.UI.Frontend;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// The front door seating a couch from real (virtual) devices (D57). The smoke suites swap the
    /// device sources out by design, so this is the one place the device path runs end to end.
    /// </summary>
    public sealed class SeatJoinSmokeTests : InputTestFixture
    {
        [UnitySetUp]
        public IEnumerator ClearSessions()
        {
            // This runs before the fixture swaps the real input system out. What the last scene left listening to it
            // must let go first, or the next move of the real mouse calls controls that are gone. Run first, the scene is the test runner's own.
            Scene last = SceneManager.GetActiveScene();
            foreach (GameObject left in last.name.StartsWith("InitTestScene") ? new GameObject[0] : last.GetRootGameObjects())
            {
                Object.Destroy(left);
            }

            // A session left by another test would send the front door straight to chapter select.
            foreach (GameSession session in Object.FindObjectsByType<GameSession>())
            {
                Object.Destroy(session.gameObject);
            }

            yield return null;

            // Made before the scene loads, because the front door reads the save in its OnEnable:
            // left to make its own session it would read the player's real save, and a Continue
            // on the title's first row would change what the first A does.
            GameSession.FindOrCreate().Store = new MemorySaveStore();
        }

        [UnityTearDown]
        public IEnumerator DropTheSession()
        {
            Time.captureDeltaTime = 0f;

            // The next suite loads Gameplay, and a session with nobody seated deactivates every player.
            foreach (GameSession session in Object.FindObjectsByType<GameSession>())
            {
                Object.Destroy(session.gameObject);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator Player_two_joins_on_a_second_controller_and_leaves_with_it()
        {
            InputSystem.AddDevice<Keyboard>();
            var first = InputSystem.AddDevice<Gamepad>();
            var second = InputSystem.AddDevice<Gamepad>();

            SceneManager.LoadScene("Frontend", LoadSceneMode.Single);
            yield return null;
            yield return null;

            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            Assert.That(flow, Is.Not.Null, "The Frontend scene has no FrontendFlow.");
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Title));
            PhoneSizes.AssertOn("Frontend Canvas");
            GameSession session = GameSession.Find();
            Assert.That(session, Is.Not.Null, "The front door did not keep the session.");
            Assert.That(session.Store, Is.InstanceOf<MemorySaveStore>(),
                "The front door made a session of its own instead of using the one set up for it.");

            yield return Tap(first.buttonSouth);
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Characters),
                "A on a controller did not start the game from the title.");
            Assert.That(session.Seats.FirstSeatHome, Is.EqualTo(first.deviceId));

            yield return Tap(second.buttonSouth);
            Assert.That(flow.State.IsJoined(1), Is.True, "A on the second controller did not join Player 2.");
            Assert.That(flow.State.IsReady(0), Is.False, "Player 2's join press readied Player 1.");
            Assert.That(session.Seats.SecondSeatDevice, Is.EqualTo(second.deviceId));
            PhoneSizes.AssertOn("Frontend Canvas");

            yield return Tap(second.buttonEast);
            Assert.That(flow.State.IsJoined(1), Is.False, "B on Player 2's controller did not leave.");
            Assert.That(session.Seats.SecondSeatDevice, Is.EqualTo(SeatAssignment.NoDevice));
        }

        [UnityTest]
        public IEnumerator A_solo_player_back_at_character_select_on_another_pad_is_still_player_one()
        {
            InputSystem.AddDevice<Keyboard>();
            var first = InputSystem.AddDevice<Gamepad>();
            var second = InputSystem.AddDevice<Gamepad>();

            SceneManager.LoadScene("Frontend", LoadSceneMode.Single);
            yield return null;
            yield return null;

            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            yield return Tap(first.buttonSouth);
            yield return Tap(first.buttonSouth);
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Chapters), "A alone did not ready Player 1.");
            PhoneSizes.AssertOn("Frontend Canvas");

            // Picked up the other pad at chapter select, and backs out with it.
            yield return Tap(second.buttonEast);
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Characters));

            yield return Tap(second.buttonSouth);
            Assert.That(flow.State.IsJoined(1), Is.False, "Player 1's own pad joined a phantom Player 2.");
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Chapters),
                "A on the pad Player 1 came back on did not ready them.");
        }

        /// <summary>In a chest room a press on a second controller picks from the knights that are left. The next slimes are for two; once
        /// Player 2 stops, the ones after are for one. Whoever is turned down has handed Player 1 a controller.</summary>
        [UnityTest]
        public IEnumerator A_friend_sits_down_at_a_chest_fights_and_gets_up_again()
        {
            var first = InputSystem.AddDevice<Gamepad>();
            var second = InputSystem.AddDevice<Gamepad>();
            SceneManager.LoadScene("Frontend", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Find();
            session.Chapter = session.Chapters[1];
            session.Characters[0] = session.Roster[1];
            session.Characters[1] = null;
            session.ResumeCheckpointArena = 0;
            NetSession net = NetSession.FindOrCreate();
            Time.captureDeltaTime = 1f / 60f;
            session.EnterMatch();
            yield return Until(() => Object.FindAnyObjectByType<StageRunner>() is StageRunner found && found.IsStageLoaded && found.Phase == StagePhase.AtCheckpoint, "the room never loaded");
            var runner = Object.FindAnyObjectByType<StageRunner>();
            var driver = Object.FindAnyObjectByType<SimulationDriver>();
            var join = Object.FindAnyObjectByType<CouchJoin>();
            typeof(SimulationDriver).GetField("_eliteRules", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(driver, default(EliteRules));

            yield return Tap(first.buttonEast);
            Assert.That((join.IsAsking, join.IsInviting), Is.EqualTo((false, true)), "Player 1's own controller asked, or nobody says a friend can sit down.");
            int said = driver.Frame;
            yield return Until(() => !join.IsInviting, "The line that says so never goes");
            Assert.That(driver.Frame - said, Is.InRange(420, 480), "The line is not up for about eight seconds.");
            yield return Tap(second.buttonWest);
            Assert.That((join.IsAsking, driver.PausedForScreen, join.Pick), Is.EqualTo((true, true, 2)), "The second controller was not offered the next knight.");
            PhoneSizes.AssertOn("Join Canvas");
            foreach (int expected in new[] { 3, 0, 2 })
            {
                yield return Tap(second.dpad.right);
                Assert.That(join.Pick, Is.EqualTo(expected), "The knights do not go round past Player 1's.");
            }

            yield return Tap(second.buttonSouth);
            Assert.That((driver.Characters.Ordered.Count, driver.Players.LocalCount, driver.PausedForScreen, net.IsFull, session.Seats.SecondSeatDevice),
                Is.EqualTo((2, 2, false, true, second.deviceId)), "Player 2 is not sitting down.");
            Assert.That(driver.Characters.Ordered[1].Definition, Is.SameAs(session.Roster[2]));
            yield return AssertHealthAt(1, 1.5f);

            yield return Until(() =>
            {
                foreach (EnemyActor enemy in Object.FindObjectsByType<EnemyActor>())
                {
                    typeof(EnemyActor).GetMethod("ApplyStatusDamage", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(enemy, new object[] { 1e6f });
                }

                return runner.Phase == StagePhase.GateOpen;
            }, "the gate never opened");
            CheckpointRoomMarker room = Object.FindObjectsByType<CheckpointRoomMarker>().Single(each => each.AfterArena == 1);
            PlaceAll(room.RespawnPosition);
            yield return Until(() => runner.Phase == StagePhase.AtCheckpoint, "the next room was never reached");
            yield return Tap(first.startButton);
            Assert.That(GameObject.Find("Stop playing"), Is.Null, "Player 1 can send Player 2 away with their controller in their hands.");
            InputSystem.RemoveDevice(second);
            yield return Until(() => GameObject.Find("Stop playing") != null, "A dead controller holds Player 1 at every gate");
            Assert.That(GameObject.Find("Stop playing").GetComponentInChildren<Text>().text, Is.EqualTo("Player 2 stops playing"));
            PhoneSizes.AssertOn("Pause Canvas");
            yield return Tap(first.dpad.up);
            yield return Tap(first.dpad.up);
            yield return Tap(first.buttonSouth);
            second = InputSystem.AddDevice<Gamepad>();
            yield return null;
            Assert.That((driver.Characters.Ordered.Count, net.IsFull, session.Characters[1] == null), Is.EqualTo((1, false, true)), "Their seat is not free again.");

            yield return Tap(second.buttonWest);
            Assert.That(join.IsAsking, Is.True, "They cannot sit down again.");
            yield return Tap(second.buttonEast);
            Assert.That((join.IsAsking, driver.PausedForScreen, driver.Characters.Ordered.Count, session.Seats.Owns(0, second.deviceId)), Is.EqualTo((false, false, 1, true)), "Not now did not give it to Player 1.");
            yield return Until(() => runner.Run.IsAirlock && Object.FindObjectsByType<StageExitMarker>().Length > 1, "the next stage never came");
            PlaceAll(new Vector3(Object.FindObjectsByType<StageExitMarker>().Min(exit => exit.X) + 1f, 0f, 0f));
            yield return Until(() => runner.StageIndex == 1, "Player 1 could not leave alone");
            yield return AssertHealthAt(0, 1f);

            void PlaceAll(Vector3 at)
            {
                foreach (CharacterActor knight in driver.Characters.Ordered)
                {
                    typeof(CharacterActor).GetMethod("PlaceAt", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(knight, new object[] { at });
                }
            }

            IEnumerator AssertHealthAt(int arena, float times)
            {
                PlaceAll(new Vector3(Object.FindObjectsByType<ArenaMarker>().Where(each => each.gameObject.scene == runner.StageScene).Single(each => each.Index == arena).MinX + 1.5f, 0f, 0f));
                yield return Until(() => Object.FindObjectsByType<EnemyActor>().Length > 0, "no enemy came");
                EnemyActor enemy = Object.FindAnyObjectByType<EnemyActor>();
                Assert.That(enemy.Spec.MaxHealth, Is.EqualTo(enemy.Definition.ToRuntime().MaxHealth * times).Within(0.01f), $"An enemy for {driver.Characters.Ordered.Count} has the wrong health.");
            }
        }

        private static IEnumerator Until(System.Func<bool> isSo, string otherwise)
        {
            for (int i = 0; i < 6000 && !isSo(); i++)
            {
                yield return null;
            }

            Assert.That(isSo(), Is.True, otherwise);
        }

        [UnityTest]
        public IEnumerator The_front_doors_buttons_answer_only_to_the_pointer()
        {
            SceneManager.LoadScene("Frontend", LoadSceneMode.Single);
            yield return null;
            yield return null;

            Button[] buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include);
            Assert.That(buttons, Is.Not.Empty, "The front door built no buttons.");
            foreach (Button button in buttons)
            {
                Assert.That(button.navigation.mode, Is.EqualTo(Navigation.Mode.None),
                    $"A click would leave '{button.name}' selected, and every pad's A or Enter would then " +
                    "press it a second time, unseen by the seats (D57).");
            }
        }

        [UnityTest]
        public IEnumerator Start_starts_the_game_on_the_title_and_nowhere_else()
        {
            InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();

            SceneManager.LoadScene("Frontend", LoadSceneMode.Single);
            yield return null;
            yield return null;
            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();

            yield return Tap(pad.startButton);
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Characters),
                "Start did not start the game from the title.");

            yield return Tap(pad.startButton);
            Assert.That(flow.State.IsReady(0), Is.False, "Start readied Player 1 — that is A's job (D57).");

            yield return Tap(pad.buttonSouth);
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Chapters));

            yield return Tap(pad.startButton);
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Chapters), "Start at chapter select launched a run.");
        }

        /// <summary>One at a time: a call-off, a button that cannot be had, one that another action had, and the usual ones again.</summary>
        [UnityTest]
        public IEnumerator A_button_is_chosen_on_the_controls_page_by_pressing_it()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            SceneManager.LoadScene("Frontend", LoadSceneMode.Single);
            yield return null;
            yield return null;
            Click("Settings");
            Click("Controls");
            yield return null;
            PhoneSizes.AssertOn("Frontend Canvas");
            string Chosen(PromptKey key) => MachineButtons.Choices.Of(InputFamily.Gamepad, key);
            bool Says(string text) => Object.FindObjectsByType<Text>().Any(each => each.text == text);

            yield return Tap(pad.buttonSouth);
            Assert.That(Says("Press a button"), Is.True, "A on Light's button did not ask for a new one.");
            PhoneSizes.AssertOn("Frontend Canvas");
            yield return Tap(keyboard.escapeKey);
            Assert.That((Says("Press a button"), GameObject.Find("Controls") != null, Chosen(PromptKey.Light)), Is.EqualTo((false, true, "buttonWest")), "Escape did more than call it off.");

            yield return Tap(pad.buttonSouth);
            yield return Tap(pad.dpad.down);
            Assert.That(Says("Not that one"), Is.True, "The D-pad was not turned down.");
            yield return Tap(pad.buttonSouth);
            Assert.That((Chosen(PromptKey.Light), Chosen(PromptKey.Jump), Says("Press a button")), Is.EqualTo(("buttonSouth", "buttonWest", false)),
                "A was not swapped with Jump's, or the press that chose it pressed the page too.");
            GameSession.Find().LoadFromStore();
            Assert.That(Chosen(PromptKey.Light), Is.EqualTo("buttonSouth"), "The choice was not kept for the next start.");

            Click("Reset all");
            GameSession.Find().LoadFromStore();
            Assert.That(Chosen(PromptKey.Light), Is.EqualTo("buttonWest"), "The usual buttons did not come back.");
            yield return null;
            yield return Tap(pad.buttonEast);
            Assert.That(GameObject.Find("SETTINGS"), Is.Not.Null, "B did not go back one page.");
        }

        private static void Click(string label) => Object.FindObjectsByType<Button>().Single(each => each.GetComponentInChildren<Text>()?.text == label).onClick.Invoke();

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            yield return null;
            Release(button);
            yield return null;
            yield return null;
        }
    }
}
