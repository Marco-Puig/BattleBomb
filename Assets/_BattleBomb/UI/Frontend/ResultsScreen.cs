using System.Collections.Generic;
using System.Text;
using BattleBomb.Gameplay.Data;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.UI.Chest;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BattleBomb.UI.Frontend
{
    /// <summary>
    /// Chapter complete (D49's end of the line): what each player grabbed and reached, what the
    /// clear just unlocked (D50), and one button back to chapter select. Holds the world paused
    /// while it is up, because the chapter's last stage is still under the players' feet and
    /// nothing else is going to stop them walking around in it. Offline only: online nothing pauses (D60)
    /// and the results stand this display's player still instead.
    /// </summary>
    /// <remarks>
    /// It repaints every step rather than once at open, and that is deliberate: the unlock lines
    /// come from <see cref="SaveService"/>, which fills them in its own handler for the same
    /// <see cref="StageRunner.ChapterCompleted"/> event. Whichever of the two subscribed first
    /// runs first, and subscription order is hierarchy order — a fact that survives exactly
    /// until somebody reorders two roots in the scene. Repainting continuously costs a
    /// StringBuilder per step and makes the question stop mattering.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class ResultsScreen : MonoBehaviour
    {
        [Tooltip("Driver whose players these results are. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        [Tooltip("The runner whose chapter completion opens this. Leave empty to find it.")]
        [SerializeField] private StageRunner _runner;

        private readonly StringBuilder _news = new StringBuilder();
        private readonly List<Prompt> _prompts = new List<Prompt>();

        private PromptRow _promptRow;
        private GameObject _panel;
        private Text _newsText;
        private Text[] _tallies;
        private SaveService _saves;
        private bool _open;
        private bool _holdingPause;
        private bool _leaving;
        private bool _swallowUntilRelease;

        /// <summary>How long the results stay up before A can leave, in real time — offline the world is
        /// paused. Letting go and pressing again takes a blink, so the swallow alone would let a
        /// mashed A skip the lines, a NOT SAVED warning among them.</summary>
        private const float MinimumDwell = 0.75f;

        private float _openedAt;

        public bool IsOpen => _open;

        private void OnEnable()
        {
            _driver = SimulationDriver.Find(_driver);

            if (_runner == null)
            {
                _runner = FindAnyObjectByType<StageRunner>();
            }

            _saves = FindAnyObjectByType<SaveService>();

            if (_runner != null)
            {
                _runner.ChapterCompleted += Open;
            }

            if (_driver != null)
            {
                _driver.MenuStepped += Tick;
                _driver.Stepped += OnStepped;
            }

            // Disabled mid-results and enabled again: the panel is still on screen and the world
            // is running behind it, because OnDisable gave the pause back. Take it again rather
            // than leaving a screen up that nobody can dismiss over a world nobody stopped.
            if (_open && !_leaving)
            {
                HoldPause(true);
            }
        }

        private void OnDisable()
        {
            if (_runner != null)
            {
                _runner.ChapterCompleted -= Open;
            }

            if (_driver != null)
            {
                _driver.MenuStepped -= Tick;
                _driver.Stepped -= OnStepped;
            }

            // The hold is a count on the driver and this object may never come back. Releasing it
            // here is the only thing that keeps a disabled results screen from pausing the game
            // forever; OnEnable takes it again if the screen is still up.
            HoldPause(false);
        }

        private void OnStepped(int frame) => Tick();

        private void Open()
        {
            if (_open || _driver == null)
            {
                return;
            }

            PauseMenu pause = FindAnyObjectByType<PauseMenu>();
            if (pause != null && pause.IsOpen)
            {
                pause.Dismiss();
            }

            Build();
            _open = true;
            _swallowUntilRelease = true;
            _openedAt = Time.unscaledTime;
            _panel.SetActive(true);
            HoldPause(true);
            Repaint();
        }

        private void Tick()
        {
            if (!_open || _leaving)
            {
                return;
            }

            Repaint();

            // A guest's results follow the host's (D60): its hands never end the host's run's last screen. When
            // the host leaves the results the guest's machine follows it to the front door.
            if (_driver.IsReplica)
            {
                return;
            }

            IReadOnlyList<CharacterActor> actors = _driver.Characters.Ordered;

            // A fight can end mid-mash, and A is Jump as well as Confirm: nobody leaves the
            // results until every hand has come off the buttons once.
            if (_swallowUntilRelease)
            {
                for (int i = 0; i < actors.Count; i++)
                {
                    // This display's hands only: a remote player's last buttons stay held on the host while their
                    // own machine shows its own results, and would hold these shut.
                    if (!_driver.Players.IsLocal(actors[i].PlayerId))
                    {
                        continue;
                    }

                    if (MenuPress.AnyHeld(_driver.CommandFor(actors[i].PlayerId.Value)))
                    {
                        return;
                    }
                }

                _swallowUntilRelease = false;
            }

            if (Time.unscaledTime - _openedAt < MinimumDwell)
            {
                return;
            }

            for (int i = 0; i < actors.Count; i++)
            {
                if (_driver.Players.IsLocal(actors[i].PlayerId)
                    && MenuPress.From(_driver.CommandFor(actors[i].PlayerId.Value)).Confirm)
                {
                    Leave();
                    return;
                }
            }
        }

        private void Leave()
        {
            if (_driver != null && _driver.IsReplica)
            {
                return;
            }

            if (_leaving)
            {
                return;
            }

            _leaving = true;
            HoldPause(false);
            SceneManager.LoadScene("Frontend", LoadSceneMode.Single);
        }

        /// <summary>Held as a bool of our own, not inferred: the driver counts holders, so
        /// releasing one we never took would un-pause somebody else's menu.</summary>
        private void HoldPause(bool held)
        {
            if (_driver == null || held == _holdingPause)
            {
                return;
            }

            _holdingPause = held;
            _driver.HoldMenuPause(held);
        }

        private void Build()
        {
            if (_panel != null)
            {
                return;
            }

            Transform canvas = UiBuild.MenuCanvas("Results Canvas", transform, 300, takesPointer: true);
            RectTransform page = UiBuild.Page("Results", canvas, UiBuild.Bed);
            UiBuild.Label("Heading", page, "CHAPTER COMPLETE", 110, UiBuild.Gold, TextAnchor.MiddleCenter, UiBuild.Display).At(100f, 90f, 1720f, 120f);

            IReadOnlyList<CharacterActor> actors = _driver.Characters.Ordered;
            _tallies = new Text[actors.Count];
            float left = (1920f - actors.Count * 740f + 40f) * 0.5f;
            for (int i = 0; i < actors.Count; i++)
            {
                CharacterDefinition hero = actors[i].Definition;
                RectTransform card = UiBuild.Framed("Player", page, UiBuild.Board, UiBuild.Brass, 20f).rectTransform;
                UiBuild.Pin(card, left + i * 740f, 280f, 700f, 260f);
                HeroCard.Ring(card, 36f, 40f, 180f, 4f, UiBuild.Brass, out _).texture = hero != null ? hero.Drawing(HeroDrawing.HeadNeutral) : null;
                UiBuild.Label("Name", card, $"P{i + 1}  {(hero != null ? hero.DisplayName : null)}", 60, UiBuild.Bone, TextAnchor.MiddleLeft, UiBuild.Display)
                    .At(256f, 40f, 420f, 64f);
                _tallies[i] = UiBuild.Label("Tally", card, string.Empty, 36, UiBuild.Muted, TextAnchor.UpperLeft, UiBuild.Ui).At(256f, 120f, 420f, 100f);
            }

            _newsText = UiBuild.Label("News", page, string.Empty, 44, UiBuild.Up, TextAnchor.UpperCenter, UiBuild.Display).At(100f, 600f, 1720f, 200f);
            _promptRow = PromptRow.AtFoot(page);

            // A guest's results follow the host's (D60): there is nothing on them for its hands to press.
            UiBuild.Mark(UiBuild.Button(page, "Continue", 760f, 850f, 400f, 104f, 48, Leave), true);
            page.Find("Continue").gameObject.SetActive(!_driver.IsReplica);
            _panel = page.parent.gameObject;
        }

        private void Repaint()
        {
            if (_newsText == null)
            {
                return;
            }

            _news.Clear();
            IReadOnlyList<CharacterActor> actors = _driver.Characters.Ordered;
            for (int i = 0; i < actors.Count && i < _tallies.Length; i++)
            {
                PlayerInventory bag = actors[i].GetComponent<PlayerInventory>();
                _tallies[i].text = $"Grabbed  {_driver.GrabCountFor(actors[i].PlayerId.Value)}\nLevel  {(bag != null ? bag.Level : 0)}";
            }

            if (_saves == null)
            {
                _saves = FindAnyObjectByType<SaveService>();
            }

            if (_saves != null)
            {
                if (_saves.UnlockedChapter.Length > 0)
                {
                    _news.Append("Unlocked: ").Append(_saves.UnlockedChapter).Append('\n');
                }

                if (_saves.UnlockedTier.Length > 0)
                {
                    _news.Append("Unlocked: ").Append(_saves.UnlockedTier).Append(" difficulty\n");
                }

                if (_saves.WritingBlocked)
                {
                    // The one thing worse than not saving is not saying so on the screen that
                    // exists to tell the player what they just earned.
                    _news.Append(UiBuild.Tint("NOT SAVED: an existing save file could not be read by this build.\n", UiBuild.Worse));
                }
            }

            InputFamily family = actors.Count > 0
                ? _driver.Players.FamilyOf(actors[0].PlayerId)
                : InputFamily.Keyboard;
            _prompts.Clear();
            if (_driver.IsReplica)
            {
                _news.Append(UiBuild.Tint("Waiting for the host.", UiBuild.InkDim));
            }
            else
            {
                _prompts.Add(new Prompt(PromptKey.Confirm, "Back to chapters"));
            }

            _newsText.text = _news.ToString();
            _promptRow.Show(_prompts, family);
        }
    }
}
