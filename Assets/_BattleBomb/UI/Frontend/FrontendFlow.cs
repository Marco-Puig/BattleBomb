using System.Collections.Generic;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Players;
using BattleBomb.Gameplay.Session;
using BattleBomb.UI.Chest;
using UnityEngine;

namespace BattleBomb.UI.Frontend
{
    /// <summary>
    /// Title → Character select → Chapter select → launch (D51), on the command stream like every menu in the game. Builds or
    /// reuses the <see cref="GameSession"/>, loads the save, and hands the machine a launch request. A pointer gets the big
    /// buttons, so a tap can play (D5); the stick does the rest. Drawn in the other half of this class.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class FrontendFlow : MonoBehaviour
    {
        [Tooltip("Every playable character (D46's roster).")]
        [SerializeField] private CharacterDefinition[] _roster = new CharacterDefinition[0];

        [Tooltip("Every chapter, in order. The fixture until the story lands.")]
        [SerializeField] private ChapterDefinition[] _chapters = new ChapterDefinition[0];

        [Tooltip("Difficulty rows (D50), in order.")]
        [SerializeField] private TierDefinition[] _tiers = new TierDefinition[0];

        [Tooltip("Samples the two devices. Leave empty to find the one in the scene.")]
        [SerializeField] private CommandSampler _input;

        [Tooltip("The same three fonts the chest host loads. The front door comes up first, so it " +
                 "loads them itself; without them it draws in the built-in font.")]
        [SerializeField] private Font _displayFont;

        [SerializeField] private Font _uiFont;

        [SerializeField] private Font _monoFont;

        [Header("Pictures")]
        [SerializeField] private Sprite _titleBackground;
        [SerializeField] private Sprite _logo;

        [Tooltip("Left to right. The two on the right are turned to face the menu.")]
        [SerializeField] private Sprite[] _knights = new Sprite[4];

        [Tooltip("The slime that rides the loading bar, and its face.")]
        [SerializeField] private Texture2D _slime;
        [SerializeField] private Texture2D _slimeFace;

        private readonly Vector2[] _lastMove = new Vector2[FrontendState.Slots];
        private readonly List<ChapterDefinition> _live = new List<ChapterDefinition>();

        private GameSession _session;
        private FrontendState _state;
        private StageSelection _selection;
        private bool _launched;

        /// <summary>This machine is a guest: its front door is a lobby (D59), null otherwise.</summary>
        private GuestLobby _lobby;
        private bool _sentAny;
        private int _sentPick;
        private bool _sentReady;

        public FrontendState State => _state;

        public StageSelection Selection => _selection;

        /// <summary>The lobby while this machine is a guest, or null — read by the smoke suite.</summary>
        public GuestLobby Lobby => _lobby;

        /// <summary>Why the last online game ended here when it was not this machine's choice, or null — said on the title.</summary>
        public string Ending { get; private set; }

        private void OnEnable()
        {
            if (_input == null)
            {
                _input = FindAnyObjectByType<CommandSampler>();
            }

            // Nulls dropped once, here, because ChapterDefinition.ToRuntime skips them: a hole in
            // the authored array would shift every runtime index past it, and the picker would
            // quietly launch the chapter next to the one on the screen.
            _live.Clear();
            for (int i = 0; i < _chapters.Length; i++)
            {
                if (_chapters[i] != null)
                {
                    _live.Add(_chapters[i]);
                }
            }

            _session = GameSession.FindOrCreate();
            _session.Chapters = _live.ToArray();
            _session.Tiers = _tiers;
            _session.Roster = _roster;
            _session.Entering += Cover;

            LoadSave();
            _selection = new StageSelection(
                ChapterDefinition.ToRuntime(_live), TierDefinition.ToRuntime(_tiers), _session.Progress);
            _state = new FrontendState(_roster.Length, canContinue: _session.LoadedSave != null);
            _launched = false;

            // Dropped by the host (D61): the title, with the reason, rather than the chapter select a clean return lands on.
            Ending = _session.Net != null ? _session.Net.TakeEnding() : null;
            if (_session.Chapter != null && Ending == null)
            {
                RejoinTheCouch();
            }

            UiBuild.UseFonts(_displayFont, _uiFont, _monoFont);
            Build();
            Repaint();
        }

        private void OnDisable()
        {
            if (_session != null)
            {
                _session.Entering -= Cover;
            }
        }

        private void Cover() => LoadingScreen.Show(_session.Chapter.DisplayName, FamilyOf(0), _slime, _slimeFace);

        /// <summary>Back from the pause menu: the couch was chosen before the machine booted, so
        /// put it back as it was and land on chapter select. Every present slot joins before
        /// anyone is readied — readying the last present slot moves the screen on, and a join
        /// arriving after that would land on a screen that has no join.</summary>
        private void RejoinTheCouch()
        {
            _state.Confirm(0);

            // Player 1's hero comes back before Player 2 joins, since neither can step onto the other's.
            for (int i = 0; i < FrontendState.Slots; i++)
            {
                if (_session.Characters[i] != null)
                {
                    if (!_state.IsJoined(i))
                    {
                        _state.Confirm(i);
                    }

                    RestorePick(i, IndexInRoster(_session.Characters[i]));
                }
            }

            for (int i = 0; i < FrontendState.Slots; i++)
            {
                if (_session.Characters[i] != null)
                {
                    _state.Confirm(i);
                }
            }
        }

        private int IndexInRoster(CharacterDefinition definition)
        {
            for (int i = 0; i < _roster.Length; i++)
            {
                if (_roster[i] == definition)
                {
                    return i;
                }
            }

            return 0;
        }

        /// <summary>Walks a slot's cursor onto the character it already is. The state machine
        /// only exposes a relative move — the right shape for a player holding a stick, and one
        /// wrap of the roster here.</summary>
        private void RestorePick(int slot, int target)
        {
            for (int guard = 0; guard < _roster.Length && _state.PickOf(slot) != target; guard++)
            {
                _state.MovePick(slot, 1);
            }
        }

        /// <summary>Re-read every time the front door comes up, so returning mid-run picks up
        /// whatever the autosave last wrote. The refusal is recorded on the session, not only
        /// logged: a save this build could not read is a file that must not be written over, and
        /// the autosave is what would.</summary>
        private void LoadSave()
        {
            _session.LoadFromStore();
            if (!_session.LoadedCleanly)
            {
                UnityEngine.Debug.LogWarning(
                    $"{name}: save '{_session.SaveName}' refused: {_session.LoadOutcome}. Starting fresh, " +
                    "and the file will be left alone rather than overwritten.", this);
            }
        }

        private void Update()
        {
            if (_input == null || _state == null || _launched || _session == null)
            {
                return;
            }

            NetSession net = _session.Net;

            // A platform friend's game waits to be joined (D59, Task 111) — an accepted invite, a click on "Join Game". Taken
            // here at the front door, and never from under a guest already playing with this machine.
            if (NetSession.JoinWaitingFriend())
            {
                net = _session.Net;
            }

            if (net != null && net.Role == NetRole.Guest)
            {
                UpdateAsGuest(net);
                return;
            }

            _lobby = null;
            SyncRemote(net);

            for (int slot = 0; slot < FrontendState.Slots; slot++)
            {
                if (_state.IsRemote(slot))
                {
                    // The online guest's seat is driven from their own machine (D59).
                    continue;
                }

                PlayerCommand command = _input.CommandFor(slot);
                MenuPress press = MenuPress.From(command);
                Steer(slot, command);

                // Start starts the game from the title and does nothing else here — anywhere else
                // it would be a second A (D57). Escape backs out.
                if (press.Confirm || (slot == 0 && press.Pause && _state.Screen == FrontendScreen.Title))
                {
                    Confirm(slot);
                }
                else if (press.Back)
                {
                    _state.Back(slot);
                }
            }

            _session.Seats.Follow(
                _state.Screen,
                _state.IsJoined(1) && !_state.IsRemote(1),
                _input.Players.LastDeviceOf(new PlayerId(0)),
                _input.Players.LastDeviceOf(new PlayerId(1)));

            if (_state.Screen == FrontendScreen.Launching)
            {
                LaunchNow();
                return;
            }

            Repaint();
        }

        /// <summary>
        /// The host's side of the lobby (D59): a connected guest sits in Player 2's slot with their own pick; a couch
        /// Player 2 makes the game full; and the guest is told where this front door is.
        /// </summary>
        private void SyncRemote(NetSession net)
        {
            bool guest = net != null && net.Role == NetRole.Host && net.IsConnected;
            _state.SetRemote(1, guest, guest ? Mathf.Max(0, net.GuestPick) : 0, guest && net.GuestReady);
            if (net == null || net.Role != NetRole.Host)
            {
                return;
            }

            net.SetFull(!guest && _state.IsJoined(1));
            net.PublishLobby(new LobbyState(_state.Screen, _state.PickOf(0), _state.IsReady(0), false));
        }

        /// <summary>
        /// The front door while this machine is a guest (D59): pick a hero from this machine's own save, ready, and
        /// wait for the host, who chooses the chapter and launches both. Nothing of this machine's own can launch while
        /// connected. Back un-readies, then leaves the game.
        /// </summary>
        private void UpdateAsGuest(NetSession net)
        {
            if (_lobby == null)
            {
                int start = net.LobbyPick >= 0 ? net.LobbyPick : IndexInRoster(_session.Characters[0]);
                _lobby = new GuestLobby(_roster.Length, start, net.LobbyReady);
                _sentAny = false;
            }

            PlayerCommand command = _input.CommandFor(0);
            MenuPress press = MenuPress.From(command);
            Vector2 move = command.Move;
            bool freshX = Mathf.Abs(move.x) > 0.5f && Mathf.Abs(_lastMove[0].x) <= 0.5f;
            _lastMove[0] = move;
            if (freshX)
            {
                _lobby.MovePick(move.x > 0f ? 1 : -1);
            }

            if (press.Confirm)
            {
                _lobby.Confirm();
            }
            else if (press.Back)
            {
                _lobby.Back();
            }

            if (_lobby.LeaveRequested)
            {
                net.Leave();
                _lobby = null;
                Repaint();
                return;
            }

            net.LobbyPick = _lobby.Pick;
            net.LobbyReady = _lobby.Ready;
            if (net.IsConnected && (!_sentAny || _lobby.Pick != _sentPick || _lobby.Ready != _sentReady))
            {
                // Ready, it brings this machine's own save cut down to the hero (D61), re-read whenever this front
                // door comes up — so after a match it brings what the last autosave wrote.
                net.SendLobbyPick(_lobby.Pick, _lobby.Ready);
                _sentAny = true;
                _sentPick = _lobby.Pick;
                _sentReady = _lobby.Ready;
            }

            Repaint();
        }

        /// <summary>This machine is a guest: its front door is the lobby from the moment it joins (D59).</summary>
        private bool IsGuest() => _session.Net != null && _session.Net.Role == NetRole.Guest;

        private void Steer(int slot, in PlayerCommand command)
        {
            Vector2 move = command.Move;
            bool freshX = Mathf.Abs(move.x) > 0.5f && Mathf.Abs(_lastMove[slot].x) <= 0.5f;
            bool freshY = Mathf.Abs(move.y) > 0.5f && Mathf.Abs(_lastMove[slot].y) <= 0.5f;
            _lastMove[slot] = move;
            int dx = freshX ? (move.x > 0f ? 1 : -1) : 0;
            int dy = freshY ? (move.y > 0f ? 1 : -1) : 0;

            switch (_state.Screen)
            {
                case FrontendScreen.Title:
                    if (slot == 0 && dy != 0)
                    {
                        _state.MoveTitle(-dy);
                    }

                    break;

                case FrontendScreen.Characters:
                    if (dx != 0)
                    {
                        _state.MovePick(slot, dx);
                    }

                    break;

                case FrontendScreen.Chapters:
                    if (slot == 0 && dy != 0)
                    {
                        _selection.MoveChapter(-dy);
                    }
                    else if (slot == 0 && dx != 0)
                    {
                        _selection.MoveTier(dx);
                    }

                    break;
            }
        }

        private void Confirm(int slot)
        {
            if (_state.Screen == FrontendScreen.Chapters)
            {
                if (slot == 0)
                {
                    _state.Launch(_selection.CanLaunch);
                }

                return;
            }

            _state.Confirm(slot);
        }

        private void LaunchNow()
        {
            _launched = true;
            _session.Chapter = _live[_selection.ChapterIndex];
            _session.StageIndex = _selection.LaunchStageIndex;
            _session.ResumeCheckpointArena = _selection.LaunchCheckpointArena;
            _session.TierIndex = _selection.TierIndex;
            for (int i = 0; i < FrontendState.Slots; i++)
            {
                // An online guest's hero is theirs, and never enters this machine's session (the binder seats it).
                _session.Characters[i] = _state.IsJoined(i) && !_state.IsRemote(i) && _roster.Length > 0
                    ? _roster[Mathf.Clamp(_state.PickOf(i), 0, _roster.Length - 1)]
                    : null;
            }

            _session.DrawRunSeeds();

            // D59: a solo game is open to platform friends unless the player closed it; a couch game is full and never is.
            // With no friends transport — a release without Steam — nothing opens, and nothing is created to try.
            NetSession net = _session.Net;
            if (net == null && NetSession.CanOpenToFriends)
            {
                net = NetSession.FindOrCreate();
            }

            if (net != null)
            {
                bool couch = _state.IsJoined(1) && !_state.IsRemote(1);
                net.OpenToFriends(!couch && !_session.ClosedToFriends);
            }

            _session.EnterMatch();
        }
    }
}
