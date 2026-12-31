using System.Collections.Generic;
using BattleBomb.Core.Feel;
using BattleBomb.Core.Items;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Chest
{
    /// <summary>
    /// The pause menu: resume, the settings, or leave the run; on the couch, Player 2 can also stop playing, and Player 1 can say so for them once their controller is gone.
    /// Any player opens it with Pause and is the one who steers it; anybody else on this display can close it with theirs. The settings
    /// that belong to a run are switched here, one each for the whole machine, since a couch shares one save (D51).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PauseMenu : MonoBehaviour
    {
        [Tooltip("Driver whose players this pauses. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        private readonly List<PlayerInventory> _bags = new List<PlayerInventory>();
        private readonly List<int> _bagOwners = new List<int>();
        private readonly List<Prompt> _prompts = new List<Prompt>();
        private const int Resume = 0;
        private const int Settings = 1;
        private const int Stop = 2;

        private readonly Button[] _choices = new Button[4];
        private readonly HashSet<int> _busy = new HashSet<int>();
        private readonly HashSet<int> _busyBefore = new HashSet<int>();

        private PromptRow _promptRow;
        private SettingsPage _settings;
        private GameObject _page;
        private RectTransform _panel;
        private Text _seat;
        private MenuStick _stick;
        private bool _open;
        private int _cursor;
        private int _owner = -1;

        /// <summary>Open right now — the driver asks, because an open menu pauses a solo game.</summary>
        public bool IsOpen => _open;

        private void OnEnable()
        {
            _driver = SimulationDriver.Find(_driver);

            if (_driver == null)
            {
                UnityEngine.Debug.LogError($"{name}: no SimulationDriver — settings cannot open.", this);
                return;
            }

            _driver.Stepped += OnTick;
            _driver.MenuStepped += OnMenuTick;
        }

        private void OnDisable()
        {
            if (_driver != null)
            {
                Close();
                _driver.Stepped -= OnTick;
                _driver.MenuStepped -= OnMenuTick;
            }
        }

        private void OnTick(int frame) => Tick();

        private void OnMenuTick() => Tick();

        private void Tick()
        {
            IReadOnlyList<CharacterActor> actors = _driver.Characters.Ordered;

            // A player at a chest is busy, and so is one who was at it a step ago: Escape backs
            // out of the chest's top level, and the press that closed it must not also open this
            // (D57). Kept current while this menu is open too, so closing it cannot forget a
            // player still standing at a chest.
            _busyBefore.Clear();
            _busyBefore.UnionWith(_busy);
            _busy.Clear();
            for (int i = 0; i < actors.Count; i++)
            {
                int id = actors[i].PlayerId.Value;
                if (_driver.TryGetOpenScreen(id, out _))
                {
                    _busy.Add(id);
                }
            }

            if (!_open)
            {
                // Another global menu — the results — already has the screen and the pause.
                // Opened under it this would be hidden, and the next A would reach both.
                if (_driver.MenuPauseHeld)
                {
                    return;
                }

                for (int i = 0; i < actors.Count; i++)
                {
                    int id = actors[i].PlayerId.Value;
                    if (_busy.Contains(id) || _busyBefore.Contains(id))
                    {
                        continue;
                    }

                    // The raw flag, not MenuPress: outside a menu Escape carries Back too, and
                    // Back means nothing here. Escape is the keyboard's pause.
                    if (_driver.CommandFor(id).WasPressed(CommandButtons.Pause))
                    {
                        Open(id);
                        break;
                    }
                }

                return;
            }

            for (int i = 0; i < actors.Count; i++)
            {
                PlayerId other = actors[i].PlayerId;
                if (other.Value != _owner && _driver.Players.IsLocal(other) && !_busy.Contains(other.Value)
                    && !_busyBefore.Contains(other.Value) && _driver.CommandFor(other.Value).WasPressed(CommandButtons.Pause))
                {
                    Close();
                    return;
                }
            }

            PlayerCommand command = _driver.CommandFor(_owner);
            InputFamily family = _driver.Players.FamilyOf(new PlayerId(_owner));
            if (_settings.IsOpen)
            {
                _settings.Step(command, family);
                _page.SetActive(!_settings.IsOpen);
                return;
            }

            MenuPress press = MenuPress.From(command);
            Vector2Int step = _stick.Step(command.Move);
            _cursor = SettingsRows.Step(_cursor, step.y, _choices.Length);
            if (_cursor == Stop && !CanStop)
            {
                _cursor = SettingsRows.Step(_cursor, step.y, _choices.Length);
            }

            if (!press.Back && !press.Pause)
            {
                MenuSounds.Hear(press, new Vector2Int(0, step.y));
            }

            if (press.Back || press.Pause)
            {
                Close();
            }
            else if (press.Confirm)
            {
                Choose(_cursor);
            }

            if (_open)
            {
                Paint(family);
            }
        }

        private void Choose(int choice)
        {
            if (choice == Resume)
            {
                Close();
            }
            else if (choice == Settings)
            {
                _settings.Open();
            }
            else if (choice == Stop)
            {
                Close();
                SessionBinder binder = FindAnyObjectByType<SessionBinder>();
                if (binder != null)
                {
                    binder.StopPlaying(PlayerId.Two);
                }
            }
            else
            {
                Leave();
            }
        }

        private bool CanStop => !_driver.IsReplica && _driver.Players.LocalCount > 1 && (_owner > 0 || _driver.Players.IsWithoutDevice(PlayerId.Two));

        private GameSession _session;

        /// <summary>Found once: the menu repaints every step while it is open.</summary>
        private GameSession Session => _session != null ? _session : _session = GameSession.Find();

        private bool IsOn(SettingsRow row)
        {
            CollectBags();
            switch (row)
            {
                case SettingsRow.AutoEquip:
                    return _bags.Count > 0 && _bags[0].Inventory.AutoEquip;
                case SettingsRow.AutoSell:
                    return _bags.Count > 0 && _bags[0].Inventory.AutoSell;
                case SettingsRow.OpenToFriends:
                    return Session == null || !Session.ClosedToFriends;
#if DEBUG || UNITY_EDITOR
                case SettingsRow.TierOverlay:
                    return Overlay != null && Overlay.Visible;
#endif
                default:
                    return false;
            }
        }

        private void Toggle(SettingsRow row)
        {
            switch (row)
            {
                case SettingsRow.OpenToFriends:
                    ToggleOpenToFriends();
                    break;

                case SettingsRow.AutoEquip:
                case SettingsRow.AutoSell:
                    ToggleSetting(row == SettingsRow.AutoSell);
                    break;

#if DEBUG || UNITY_EDITOR
                case SettingsRow.GrantTestLoot:
                    CollectBags();
                    GrantTestLoot();
                    break;

                case SettingsRow.TierOverlay:
                    if (Overlay != null)
                    {
                        Overlay.Visible = !Overlay.Visible;
                    }

                    break;
#endif
            }
        }

        private void ToggleSetting(bool autoSell)
        {
            CollectBags();
            if (_bags.Count == 0)
            {
                return;
            }

            bool current = autoSell ? _bags[0].Inventory.AutoSell : _bags[0].Inventory.AutoEquip;
            for (int i = 0; i < _bags.Count; i++)
            {
                // Through each player's requests: on the couch it lands now; on a
                // guest the host changes the setting in the guest's own save, and the copy comes back.
                _driver.RequestsFor(_bagOwners[i]).Send(
                    autoSell ? PlayerRequest.SetAutoSell(!current) : PlayerRequest.SetAutoEquip(!current), null);
            }
        }

#if DEBUG || UNITY_EDITOR
        /// <summary>
        /// Debug only: every player on this display is handed test loot — the grant itself is the request runner's,
        /// so a guest's runs on the host, into its own bag.
        /// </summary>
        private void GrantTestLoot()
        {
            for (int b = 0; b < _bagOwners.Count; b++)
            {
                _driver.RequestsFor(_bagOwners[b]).Send(PlayerRequest.DebugGrant(), null);
            }
        }

        private Debug.TierOverlay _overlay;

        /// <summary>Found on demand and kept, because the menu repaints every step while it is
        /// open and a scene-wide search per step is a search per step.</summary>
        private Debug.TierOverlay Overlay =>
            _overlay != null ? _overlay : _overlay = FindAnyObjectByType<Debug.TierOverlay>();
#endif

        /// <summary>
        /// Back to the front door, saving on the way out (D52): leaving deliberately must never cost the run. The session stays, so a
        /// host or a couch lands on chapter select (D51). A guest leaves the game instead: the session's moments are the
        /// host's (D60), who hears it at once and carries on alone (D61).
        /// </summary>
        private void Leave()
        {
            Close();
            NetSession net = Session != null ? Session.Net : null;
            if (net != null && net.Role == NetRole.Guest)
            {
                net.LeaveToFrontDoor();
                return;
            }

            SaveService saves = FindAnyObjectByType<SaveService>();
            if (saves != null)
            {
                saves.SaveNow();
            }

            NetSession.EndMatch();
        }

        /// <summary>
        /// D59: solo games are open to platform friends unless this says otherwise. On a solo host it takes effect at once —
        /// a guest already here stays — and it is written with the save at the next autosave. A couch game never opens,
        /// and a guest's machine has no game of its own to open.
        /// </summary>
        private void ToggleOpenToFriends()
        {
            GameSession session = Session;
            if (session == null || _driver.IsReplica)
            {
                return;
            }

            session.ClosedToFriends = !session.ClosedToFriends;
            if (_driver.Players.LocalCount <= 1 && (session.Net != null || NetSession.CanOpenToFriends))
            {
                NetSession.FindOrCreate().OpenToFriends(!session.ClosedToFriends);
            }
        }

        private void CollectBags()
        {
            _bags.Clear();
            _bagOwners.Clear();
            IReadOnlyList<CharacterActor> actors = _driver.Characters.Ordered;
            for (int i = 0; i < actors.Count; i++)
            {
                // This display's players only: online, the partner's settings are
                // on their own machine and in their own save.
                if (!_driver.Players.IsLocal(actors[i].PlayerId))
                {
                    continue;
                }

                PlayerInventory bag = actors[i].GetComponent<PlayerInventory>();
                if (bag != null)
                {
                    _bags.Add(bag);
                    _bagOwners.Add(actors[i].PlayerId.Value);
                }
            }
        }

        private void Open(int playerId)
        {
            _owner = playerId;
            _open = true;
            _cursor = 0;
            Build();
            _seat.text = "P" + (playerId + 1);
            _page.SetActive(true);
            SoundBoard.Play(SoundId.PauseIn);
            _driver.HoldMenuPause(true);
            Paint(_driver.Players.FamilyOf(new PlayerId(playerId)));
        }

        /// <summary>The results take the screen: online the chapter can end under an open menu, which no
        /// longer pauses the world (D60), so it closes first and no press reaches a menu hidden behind them.</summary>
        internal void Dismiss() => Close();

        private void Close()
        {
            if (!_open)
            {
                return;
            }

            _open = false;
            _owner = -1;
            SoundBoard.Play(SoundId.PauseOut);
            if (_page != null)
            {
                _page.SetActive(false);
                _settings.Close();
            }

            _driver.HoldMenuPause(false);
        }

        private void Build()
        {
            if (_page != null)
            {
                return;
            }

            Transform canvas = UiBuild.MenuCanvas("Pause Canvas", transform, 200, takesPointer: true);
            Color dim = UiBuild.Bed;
            dim.a = 0.74f;
            RectTransform page = UiBuild.Page("Pause", canvas, dim);
            _page = page.parent.gameObject;
            RectTransform panel = UiBuild.Framed("Panel", page, UiBuild.Board, UiBuild.Brass, 22f).rectTransform;
            _panel = panel;
            UiBuild.Label("Heading", panel, "PAUSED", 72, UiBuild.Gold, TextAnchor.MiddleLeft, UiBuild.Display).At(44f, 34f, 400f, 72f);
            Image tag = UiBuild.Round("Seat", panel, UiBuild.Brass, 8f);
            UiBuild.Pin(tag.rectTransform, 586f, 48f, 70f, 44f);
            _seat = UiBuild.Caps("Text", tag.transform, string.Empty, UiBuild.OnBrass, TextAnchor.MiddleCenter);

            string[] names = { "Resume", "Settings", "Stop playing", _driver.IsReplica ? "Leave the game" : "Return to chapter select" };
            for (int i = 0; i < names.Length; i++)
            {
                int choice = i;
                _choices[i] = UiBuild.Button(panel, names[i], 44f, 0f, 612f, 104f, 44, () => Choose(choice));
            }

            _promptRow = PromptRow.AtFoot(page);
            _settings = new SettingsPage(canvas, Session, SettingsRows.Current, IsOn, Toggle);
        }

        private void Paint(InputFamily family)
        {
            int rows = 0;
            for (int i = 0; i < _choices.Length; i++)
            {
                _choices[i].gameObject.SetActive(i != Stop || CanStop);
                _choices[i].GetComponentInChildren<Text>(true).text = i == Stop && _owner == 0 ? "Player 2 stops playing" : _choices[i].name;
                UiBuild.Pin((RectTransform)_choices[i].transform, 44f, 142f + rows * 130f, 612f, 104f);
                rows += i != Stop || CanStop ? 1 : 0;
                UiBuild.Mark(_choices[i], i == _cursor);
            }

            UiBuild.Pin(_panel, 610f, 240f, 700f, 170f + rows * 130f);

            _prompts.Clear();
            _prompts.Add(new Prompt(PromptKey.Move, "Move"));
            _prompts.Add(new Prompt(PromptKey.Confirm, "Choose"));
            _prompts.Add(new Prompt(PromptKey.Back, "Resume"));
            _promptRow.Show(_prompts, family);
        }
    }
}
