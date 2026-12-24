using System.Collections;
using System.Linq;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Players;
using BattleBomb.Gameplay.Session;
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
