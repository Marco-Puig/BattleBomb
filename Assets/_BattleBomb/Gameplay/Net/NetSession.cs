using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Core.Progression;
using BattleBomb.Core.Saves;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Session;
using BattleBomb.Platform;
using BattleBomb.Platform.Net;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BattleBomb.Gameplay.Net
{
    /// <summary>
    /// The connection, owned by the object that survives every scene:
    /// the role, the transport, the peer, the handshake, keep-alives and the drop timer. Runs
    /// ahead of the driver each frame so a guest's commands are buffered before the host samples
    /// them. It moves bytes and scenes; it decides nothing about the game — that is
    /// <see cref="NetHost"/> and <see cref="NetGuest"/>, which live in the Gameplay scene.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    [DisallowMultipleComponent]
    public sealed class NetSession : MonoBehaviour
    {
        public const string GameplayScene = "Gameplay";
        public const string FrontendScene = "Frontend";

        private readonly NetWriter _writer = new NetWriter(512);
        private INetTransport _transport;
        private double _lastReceived;
        private double _lastSent;
        private bool _welcomed;
        private readonly System.Collections.Generic.List<byte[]> _held = new System.Collections.Generic.List<byte[]>();
        private bool _holding;
        private readonly System.Collections.Generic.List<byte[]> _quietSends = new System.Collections.Generic.List<byte[]>();

        /// <summary>This machine's own couch, held while the host's launch fills the session's seats
        /// and put back when the match ends: the session outlives the match, and the front door would
        /// otherwise seat the host's heroes here as local players.</summary>
        private CharacterDefinition[] _couch;

        /// <summary>Where this machine's own front door stood before the host's launch filled the session — put back
        /// with the couch, so a guest who leaves lands where they came from, not at the host's chapter.</summary>
        private ChapterDefinition _couchChapter;
        private int _couchStage;
        private int _couchTier;
        private int _couchResume = -1;

        /// <summary>This machine's own save, while it plays from <see cref="LocalGuestSave"/>.</summary>
        private string _ownSave;

        private double _refusedAt = -1.0;
        private NetPeer _letGo;
        private bool _lobbyPublished;
        private int _guestAsked = -1;
        private PrestigeBadge _guestBadge;
        private bool _guestSaysReady;
        private LobbyState _lastLobby;

        public NetRole Role { get; private set; }

        public NetPeer Peer { get; private set; }

        /// <summary>The handshake is done: the host has welcomed a guest, or the guest was welcomed.</summary>
        public bool IsConnected => Role != NetRole.Offline && _welcomed && !Peer.IsNone;

        /// <summary>The guest's seat. Fixed while D11 caps the game at two: the host is Player 1.</summary>
        public PlayerId GuestPlayerId => PlayerId.Two;

        /// <summary>One line for the development panel.</summary>
        public string Status { get; private set; } = "Offline";

        /// <summary>Guest: this machine's own knight answers its player at once (D62). The developer panel turns it off to compare.</summary>
        public bool PredictsOwnKnight { get; set; } = true;

        /// <summary>Host: the hero the guest plays, by roster index: the one they asked for, or the next if the host has it.</summary>
        public int GuestPick => GuestLobby.FreePick(
            Mathf.Max(0, _guestAsked), _lastLobby.HostPick, Mathf.Max(1, GetComponent<GameSession>().Roster.Length));

        /// <summary>Host: the prestige of the hero the guest asked for, while they have that one.</summary>
        public PrestigeBadge GuestBadge => _guestAsked == GuestPick ? _guestBadge : default;

        /// <summary>Host: the guest has readied, on a hero they can have.</summary>
        public bool GuestReady => _guestSaysReady && _guestAsked == GuestPick;

        /// <summary>Host: the guest's own save cut down to their hero — what their stash and body are restored from
        /// (D61). Null until they ready. Never written into this machine's save or session.</summary>
        public SaveGame GuestBrought { get; private set; }

        /// <summary>Host: the guest's pick or readiness changed.</summary>
        public event Action GuestLobbyChanged;

        /// <summary>Host: this game takes no guest — a couch pair is playing, or about to (D59). A guest who asks is
        /// turned away with the reason on both screens.</summary>
        public bool IsFull { get; private set; }

        public void SetFull(bool full) => IsFull = full;

        /// <summary>Guest: the host's front door as it last said (D59), for the lobby to show.</summary>
        public LobbyState? HostLobby { get; private set; }

        /// <summary>Guest: this machine's lobby pick and readiness, kept across the host's matches so the lobby comes
        /// back as it was left. -1 before a pick.</summary>
        public int LobbyPick { get; set; } = -1;

        public bool LobbyReady { get; set; }

        /// <summary>Guest: the run this machine loaded was already going (D59) — it arrives at a checkpoint room.</summary>
        public bool JoinedMidRun { get; private set; }

        /// <summary>Host: when a guest who had joined was last lost (unscaled seconds), for the banner. Minus infinity
        /// before any has.</summary>
        public double GuestLeftAt { get; private set; } = double.NegativeInfinity;

        /// <summary>Why the last game ended on this machine, or was never joined, when it was not this machine's choice: for the
        /// front door's title, until its player moves on or joins again.</summary>
        public string Ending { get; private set; }

        public void ForgetEnding() => Ending = null;

        /// <summary>Host: why a friend could not join, for the banner, and when (unscaled seconds).</summary>
        public string TurnedAway { get; private set; }

        public double TurnedAwayAt { get; private set; } = double.NegativeInfinity;

        /// <summary>Where "open to friends" gets its transport (D59): the platform's own network — Steam's (Task 110) — unless
        /// the development panel has put the local socket in its place; nothing in a build with neither, so nothing opens
        /// (rule 6). Set to null, it goes back to the platform's. A factory slot, holding no game state.</summary>
        public static Func<INetTransport> FriendsTransport
        {
            get => _friendsTransport ?? PlatformFriends();
            set => _friendsTransport = value;
        }

        private static Func<INetTransport> _friendsTransport;

        private static Func<INetTransport> PlatformFriends()
        {
            ILobbyService lobby = PlatformRegistry.Current.Lobby;
            return lobby.CanHost ? lobby.CreateTransport : (Func<INetTransport>)null;
        }

        /// <summary>There is somewhere for "open to friends" to open — for the front door and the settings row, which
        /// ask without ever seeing a transport (UI reads Gameplay, never Platform).</summary>
        public static bool CanOpenToFriends => FriendsTransport != null;

        /// <summary>Development: solo games open on this machine's local socket (another editor can drop in), or — switched
        /// off — on the platform's network again.</summary>
        public static void UseLocalFriends(bool on, int lagIndex) =>
            FriendsTransport = on ? () => WrapLocal(new LocalSocketTransport(NetProtocol.DevPort), lagIndex) : (Func<INetTransport>)null;

        /// <summary>Host: new friends are turned away — the player closed the game, or it is a couch game. A guest
        /// already here stays.</summary>
        public bool ClosedToFriends { get; private set; }

        /// <summary>
        /// A game opens to friends, or closes (D59). Opening hosts through <see cref="FriendsTransport"/> when
        /// this machine is offline and there is one; closing turns new friends away and stops listening unless a guest is
        /// already here.
        /// </summary>
        public void OpenToFriends(bool open)
        {
            ClosedToFriends = !open;
            if (open && Role == NetRole.Offline && FriendsTransport != null)
            {
                Host(FriendsTransport());
            }
            else if (!open && Role == NetRole.Host && Peer.IsNone)
            {
                Close();
            }
        }

        /// <summary>Joins a platform friend's game (D59) over the platform's own network, from this machine's own save.</summary>
        public void JoinFriend(string address)
        {
            INetTransport transport = PlatformRegistry.Current.Lobby.CreateTransport();
            if (transport == null)
            {
                Status = NotJoined("There is no online service to join friends through.");
                return;
            }

            Join(transport, address);
        }

        /// <summary>
        /// The front door's hand-off (D59, Task 111): a friend's game that waits to be joined — an accepted invite, a click on
        /// "Join Game" — is joined now, unless this machine is already a guest or has a guest of its own, in which case it keeps
        /// waiting. True when it joined.
        /// </summary>
        public static bool JoinWaitingFriend()
        {
            GameSession session = GameSession.Find();
            NetSession net = session != null ? session.Net : null;
            if (net != null && (net.Role == NetRole.Guest || !net.Peer.IsNone))
            {
                return false;
            }

            if (!PlatformRegistry.Current.Lobby.TryTakeJoinRequest(out string address))
            {
                return false;
            }

            FindOrCreate().JoinFriend(address);
            return true;
        }

        /// <summary>A friend's game waits to be joined — for the banner. Never starts the platform (drawing code asks it).</summary>
        public static bool FriendJoinWaiting
        {
            get
            {
                IPlatformServices platform = PlatformRegistry.Started;
                return platform != null && platform.Lobby.HasJoinRequest;
            }
        }

        /// <summary>Development: who this machine is on the platform — "Name (76561…)" — for the panel, so a friend can be
        /// told the ID to join by; null offline, or before anything has started the platform.</summary>
        public static string PlatformPlayer
        {
            get
            {
                IPlatformServices platform = PlatformRegistry.Started;
                return platform != null && platform.IsAvailable && platform.Identity.IsSignedIn
                    ? $"{platform.Identity.DisplayName} ({platform.Identity.UserId})"
                    : null;
            }
        }

        /// <summary>Host: tells the guest where this machine's front door is, when it changed.</summary>
        public void PublishLobby(in LobbyState state)
        {
            bool isNews = !_lobbyPublished || !_lastLobby.Same(state);
            _lastLobby = state;
            if (Role != NetRole.Host || !IsConnected || !isNews)
            {
                return;
            }

            _lobbyPublished = true;
            _writer.Reset();
            LobbyCodec.WriteLobby(_writer, state);
            Send(NetChannel.Reliable, _writer);
        }

        /// <summary>Nothing heard for a second — the "connection problem" banner's condition.</summary>
        public bool HasProblem => IsConnected && Now - _lastReceived > NetProtocol.ProblemAfterSeconds;

        /// <summary>Every message past the handshake, still positioned after its kind byte.</summary>
        public event Action<NetMessageKind, NetReader> MessageReceived;

        public event Action PeerJoined;

        public event Action PeerLeft;

        private static double Now => Time.unscaledTimeAsDouble;

        public static NetRole RoleOf(GameSession session)
        {
            NetSession net = session != null ? session.Net : null;
            return net != null ? net.Role : NetRole.Offline;
        }

        public static NetSession FindOrCreate()
        {
            GameSession session = GameSession.FindOrCreate();
            NetSession net = session.Net;
            return net != null ? net : session.gameObject.AddComponent<NetSession>();
        }

        public void Host(INetTransport transport)
        {
            Close();
            ClosedToFriends = false;
            if (transport == null)
            {
                throw new ArgumentNullException(nameof(transport));
            }

            string refused = transport.Listen();
            if (refused != null)
            {
                // Nothing is listening — another copy hosts on the port, or the platform said no. The role is committed
                // only once something listens, so this machine stays offline and the panel says why.
                transport.Dispose();
                Status = refused;
                NetTrail.Add($"not hosting: {refused}");
                return;
            }

            _transport = transport;
            Role = NetRole.Host;
            Status = "Hosting — waiting for a guest";
            NetTrail.Add($"hosting, version {Application.version}");
        }

        public void Join(INetTransport transport, string address)
        {
            Close();
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            Role = NetRole.Guest;
            Status = "Joining your friend…";
            ForgetEnding();
            NetTrail.Add($"joining, version {Application.version}");
            _transport.Connect(address);
        }

        /// <summary>The lag profiles the development panel cycles through, by index.</summary>
        public static readonly IReadOnlyList<string> LocalLagNames = Array.AsReadOnly(new[] { "None", "Normal", "Bad" });

        /// <summary>What a friend on another machine pastes to join, one to each network this one is on; none when only this
        /// machine is heard.</summary>
        public IReadOnlyList<string> Invites { get; private set; } = Array.Empty<string>();

        /// <summary>Development: host on the local socket, for another editor here or, if asked, for other machines.</summary>
        public void HostLocal(int lagIndex, bool otherMachines)
        {
            var socket = new LocalSocketTransport(NetProtocol.DevPort, otherMachines ? IPAddress.Any : null);
            Host(WrapLocal(socket, lagIndex));
            if (otherMachines && Role == NetRole.Host)
            {
                Invites = Dns.GetHostAddresses(Dns.GetHostName()).Where(each => each.AddressFamily == AddressFamily.InterNetwork)
                    .Select(each => $"{each}:{NetProtocol.DevPort}#{socket.Code}").ToArray();
            }
        }

        /// <summary>Two editors on one PC share one save folder: the one that joins plays from a save of its own, or its
        /// autosaves would land in the host's file. So does one that joins from another machine.</summary>
        public const string LocalGuestSave = "local-guest";

        /// <summary>The local socket's address on this machine.</summary>
        public static readonly string ThisMachine = $"127.0.0.1:{NetProtocol.DevPort}";

        /// <summary>Development: join a host on the local socket of the machine at this address, from a save of its own.</summary>
        public void JoinLocal(int lagIndex, string address)
        {
            if (SceneManager.GetActiveScene().name != FrontendScene)
            {
                // Mid-run the save in use is this run's: swapping it would land the run's autosaves in the other window's
                // file. A guest joins from its front door.
                Status = "Join from the front door";
                return;
            }

            GameSession session = GetComponent<GameSession>();
            if (session != null && session.SaveName != LocalGuestSave)
            {
                _ownSave = session.SaveName;
                session.SaveName = LocalGuestSave;
                session.LoadFromStore();
            }

            Join(WrapLocal(new LocalSocketTransport(0), lagIndex), address);
        }

        /// <summary>The front door asks as it reads the save, and never sooner: a guest who has left still stands in the host's
        /// world until then, and whatever that writes must not land in this machine's own.</summary>
        public bool TakeBackOwnSave()
        {
            if (Role == NetRole.Guest || _ownSave == null)
            {
                return false;
            }

            GetComponent<GameSession>().SaveName = _ownSave;
            _ownSave = null;
            return true;
        }

        /// <summary>
        /// Guest: tells the host which hero this machine's player picked and whether they are ready. Ready, it brings
        /// their own save cut down to that hero (D61) — the host restores the guest's stash and body from it.
        /// </summary>
        public void SendLobbyPick(int rosterIndex, bool ready)
        {
            if (Role != NetRole.Guest)
            {
                return;
            }

            GameSession session = GetComponent<GameSession>();
            CharacterDefinition hero = session != null && rosterIndex >= 0 && rosterIndex < session.Roster.Length
                ? session.Roster[rosterIndex]
                : null;
            SaveGame brought = ready && hero != null
                ? SaveMapper.ParticipantFrom(session.LoadedSave, hero.Element.Value)
                : null;
            _writer.Reset();
            LobbyCodec.WritePick(_writer, new LobbyPick(rosterIndex, ready && hero != null, brought, session != null ? session.BadgeOf(rosterIndex) : default));
            Send(NetChannel.Reliable, _writer);
        }

        private static INetTransport WrapLocal(INetTransport transport, int lagIndex)
        {
            LagProfile profile = lagIndex == 1 ? LagProfile.Normal : lagIndex == 2 ? LagProfile.Bad : LagProfile.None;
            return profile.IsNone ? transport : new LagSimulator(transport, profile, 1u);
        }

        /// <summary>A clean leave: the other side hears it at once rather than waiting out the drop timer.</summary>
        public void Leave()
        {
            if (!Peer.IsNone)
            {
                _writer.Reset();
                HandshakeCodec.WriteBare(_writer, NetMessageKind.Bye);
                Send(NetChannel.Reliable, _writer);
            }

            Close();
        }

        /// <summary>
        /// Guest: leave the game on purpose, from wherever this machine stands (D61) — a clean exit, so its latest copy of
        /// itself is saved first, as the settings row's "Leave the game" does — and go back to its own front door. A host
        /// stops hosting and plays on alone.
        /// </summary>
        public void LeaveToFrontDoor()
        {
            bool guest = Role == NetRole.Guest;
            NetTrail.Add($"the {Role} left the game by choice");
            if (guest)
            {
                SaveService saves = FindAnyObjectByType<SaveService>();
                if (saves != null)
                {
                    saves.SaveNow();
                }
            }

            Leave();
            if (guest)
            {
                ReturnToFrontend();
            }
        }

        public void Send(NetChannel channel, NetWriter writer)
        {
            if (_transport == null || Peer.IsNone)
            {
                return;
            }

            if (!enabled)
            {
                // Gone quiet (the development panel): neither hears nor says anything, as a pulled cable —
                // which loses nothing a reliable channel carries: that waits, and goes when the session speaks again.
                if (channel == NetChannel.Reliable)
                {
                    _quietSends.Add(writer.ToArray());
                }

                return;
            }

            _transport.Send(Peer, channel, writer.Buffer, writer.Length);
            _lastSent = Now;
        }

        private void Update()
        {
            if (_transport == null)
            {
                return;
            }

            _transport.Update(Now);
            while (_transport != null && _transport.TryReceive(out NetEvent netEvent))
            {
                Handle(netEvent);
            }

            if (_transport == null || Peer.IsNone)
            {
                return;
            }

            if (_refusedAt >= 0.0 && Now - _refusedAt > NetProtocol.RefusalGraceSeconds)
            {
                // The refused guest had its reason and did not close: drop it now.
                _transport.Disconnect(Peer);
                return;
            }

            if (Now - _lastReceived > NetProtocol.DropAfterSeconds)
            {
                // About ten seconds of silence is a drop. Lost here, by name, so the reason is
                // silence and not the "left" the transport's own disconnect would report.
                LetGo("went quiet");
                return;
            }

            if (_welcomed && Now - _lastSent > NetProtocol.KeepAliveSeconds)
            {
                _writer.Reset();
                HandshakeCodec.WriteBare(_writer, NetMessageKind.KeepAlive);
                Send(NetChannel.Unreliable, _writer);
            }
        }

        private void Handle(in NetEvent netEvent)
        {
            switch (netEvent.Kind)
            {
                case NetEventKind.Connected:
                    if (!Peer.IsNone)
                    {
                        // D11: one guest. A second connection is turned away at the door.
                        NetTrail.Add("a second friend was turned away");
                        _transport.Disconnect(netEvent.Peer);
                        return;
                    }

                    Peer = netEvent.Peer;
                    _lastReceived = Now;
                    NetTrail.Add($"connected as the {Role}");
                    if (Role == NetRole.Guest)
                    {
                        _writer.Reset();
                        HandshakeCodec.WriteHello(_writer, new HelloMessage(NetProtocol.Version, Application.version));
                        Send(NetChannel.Reliable, _writer);
                        Status = "Saying hello";
                    }

                    break;

                case NetEventKind.Disconnected when !_letGo.IsNone && netEvent.Peer == _letGo:
                    _letGo = NetPeer.None;
                    break;

                case NetEventKind.Disconnected:
                    if (!Peer.IsNone && netEvent.Peer != Peer)
                    {
                        return;
                    }

                    Lost("left", netEvent.Reason);
                    break;

                case NetEventKind.Data:
                    if (netEvent.Peer != Peer)
                    {
                        return;
                    }

                    _lastReceived = Now;
                    Dispatch(netEvent.Payload);
                    break;
            }
        }

        private void Dispatch(byte[] payload)
        {
            var reader = new NetReader(payload);
            try
            {
                var kind = (NetMessageKind)reader.ReadByte();
                if (Role == NetRole.Host && !_welcomed && kind != NetMessageKind.Hello)
                {
                    throw new NetFormatException("It did not say hello first");
                }

                switch (kind)
                {
                    case NetMessageKind.Hello when Role == NetRole.Host && !_welcomed && _refusedAt < 0.0:
                        Greet(HandshakeCodec.ReadHello(reader));
                        return;

                    case NetMessageKind.Welcome when Role == NetRole.Guest && !_welcomed:
                        HandshakeCodec.ReadWelcome(reader);
                        _welcomed = true;
                        NetTrail.Add("welcomed by the host");
                        Status = "Joined — waiting for the host to launch";
                        PeerJoined?.Invoke();
                        return;

                    case NetMessageKind.Refuse when Role == NetRole.Guest:
                        string refusal = HandshakeCodec.ReadRefuse(reader);
                        Close();
                        Status = NotJoined(refusal);
                        return;

                    case NetMessageKind.LobbyPick when Role == NetRole.Host && _welcomed:
                        LobbyPick pick = LobbyCodec.ReadPick(reader);
                        _guestAsked = pick.RosterIndex;
                        _guestBadge = pick.Badge;
                        _guestSaysReady = pick.Ready;
                        GuestBrought = pick.Brought;
                        GuestLobbyChanged?.Invoke();
                        return;

                    case NetMessageKind.LobbyState when Role == NetRole.Guest && _welcomed:
                        HostLobby = LobbyCodec.ReadLobby(reader);
                        return;

                    case NetMessageKind.KeepAlive:
                        return;

                    case NetMessageKind.Bye:
                        LetGo("left");
                        return;

                    case NetMessageKind.Launch when Role == NetRole.Guest && _welcomed:
                        FollowLaunch(HandshakeCodec.ReadLaunch(reader));
                        return;

                    case NetMessageKind.SessionEnd when Role == NetRole.Guest && _welcomed:
                    {
                        // The host ended the match cleanly: its D52 clean exit, so the guest's moment too (D61). The
                        // save's own gate writes nothing if the host's first copy never arrived.
                        SaveService saves = FindAnyObjectByType<SaveService>();
                        if (saves != null)
                        {
                            saves.SaveNow();
                        }

                        ReturnToFrontend();
                        return;
                    }
                }

                if (!_welcomed)
                {
                    return;
                }

                if (_holding)
                {
                    _held.Add(payload);
                    return;
                }

                MessageReceived?.Invoke(kind, reader);
            }
            catch (NetFormatException e)
            {
                Debug.LogWarning($"{name}: a malformed message — {e.Message}. Dropping the connection.", this);
                NetTrail.Add($"a message made no sense: {e.Message}");
                _transport?.Disconnect(Peer);
            }
        }

        private void Greet(in HelloMessage hello)
        {
            string refusal = HandshakeCodec.CheckHello(hello, Application.version)
                ?? (IsFull ? "The game is full." : null)
                ?? (ClosedToFriends ? "The game is not open to friends." : null);
            if (refusal != null)
            {
                _writer.Reset();
                HandshakeCodec.WriteRefuse(_writer, refusal);
                Send(NetChannel.Reliable, _writer);
                Status = $"Refused a guest: {refusal}";
                TurnAway(refusal);

                // Not dropped here: the guest closes once it has read the reason, and a drop racing the message was how
                // a lagged guest came to read "The host left" instead. The grace ends it if the guest never does.
                _refusedAt = Now;
                return;
            }

            _welcomed = true;
            _lobbyPublished = false;
            _writer.Reset();
            HandshakeCodec.WriteWelcome(_writer, new WelcomeMessage(GuestPlayerId.Value));
            Send(NetChannel.Reliable, _writer);
            Status = "A guest joined";
            NetTrail.Add("a guest joined");
            PeerJoined?.Invoke();
        }

        /// <summary>The guest loads the run the host just launched. The chapter and heroes are found by
        /// id and roster index in what this machine's front door put on the session.</summary>
        private void FollowLaunch(in LaunchMessage launch)
        {
            GameSession session = GetComponent<GameSession>();
            ChapterDefinition chapter = null;
            for (int i = 0; i < session.Chapters.Length; i++)
            {
                if (session.Chapters[i] != null && session.Chapters[i].Id == launch.ChapterId)
                {
                    chapter = session.Chapters[i];
                }
            }

            if (chapter == null)
            {
                Debug.LogError($"{name}: the host launched chapter '{launch.ChapterId}', which this build does not have.", this);
                Leave();
                Status = NotJoined("This version does not have the chapter they are playing.");
                return;
            }

            if (_couch == null)
            {
                _couch = (CharacterDefinition[])session.Characters.Clone();
                _couchChapter = session.Chapter;
                _couchStage = session.StageIndex;
                _couchTier = session.TierIndex;
                _couchResume = session.ResumeCheckpointArena;
            }

            session.Chapter = chapter;
            session.StageIndex = launch.StageIndex;
            session.TierIndex = launch.TierIndex;
            session.Twist = launch.Twist;
            session.ResumeCheckpointArena = launch.ResumeCheckpointArena;
            JoinedMidRun = launch.DropIn;
            for (int i = 0; i < session.Characters.Length; i++)
            {
                int pick = i < launch.RosterPicks.Length ? launch.RosterPicks[i] : -1;
                session.Characters[i] = pick >= 0 && pick < session.Roster.Length ? session.Roster[pick] : null;
            }

            Status = "Playing as the guest";
            _held.Clear();
            _holding = true;
            session.EnterMatch();
        }

        /// <summary>The guest's match is over, however it ended.</summary>
        internal void RestoreCouch()
        {
            if (_couch == null)
            {
                return;
            }

            GameSession session = GetComponent<GameSession>();
            Array.Copy(_couch, session.Characters, Math.Min(_couch.Length, session.Characters.Length));
            session.Chapter = _couchChapter;
            session.StageIndex = _couchStage;
            session.TierIndex = _couchTier;
            session.ResumeCheckpointArena = _couchResume;
            _couch = null;
            _couchChapter = null;
        }

        /// <summary>
        /// Plays back what arrived while the guest's machine was loading. Called by
        /// <see cref="NetGuest"/> in <c>Start</c> — after every object in the new scene has enabled, so
        /// the stage runner a <c>LoadStage</c> reaches is ready to take it.
        /// </summary>
        public void ReleaseHeld()
        {
            _holding = false;
            if (_held.Count == 0)
            {
                return;
            }

            byte[][] held = _held.ToArray();
            _held.Clear();
            for (int i = 0; i < held.Length; i++)
            {
                Dispatch(held[i]);
            }
        }

        /// <summary>Out of a match and back to the front door, by the player whose game it is.</summary>
        public static void EndMatch()
        {
            NetHost host = FindAnyObjectByType<NetHost>();
            if (host != null)
            {
                host.SendLastCopy();
            }

            SceneManager.LoadScene(FrontendScene, LoadSceneMode.Single);
        }

        private void ReturnToFrontend()
        {
            _held.Clear();
            _holding = false;

            // Still at the front door with the couch put aside, the host's run is loading and cannot be called back: the
            // front door is loaded again behind it.
            bool isAway = _couch != null || SceneManager.GetActiveScene().name != FrontendScene;
            RestoreCouch();
            if (isAway)
            {
                SceneManager.LoadScene(FrontendScene, LoadSceneMode.Single);
            }
        }

        private string NotJoined(string why)
        {
            NetTrail.Add($"not joined: {why}");
            return Ending = $"Could not join your friend. {why}";
        }

        private void TurnAway(string why)
        {
            NetTrail.Add($"a friend could not join: {why}");
            TurnedAway = $"A friend could not join. {why}";
            TurnedAwayAt = Now;
        }

        /// <summary>Ends a connection this side has its own reason for: the transport's news of it is then no second loss.</summary>
        private void LetGo(string why)
        {
            _letGo = Peer;
            _transport.Disconnect(Peer);
            Lost(why);
        }

        private void Lost(string why, string reason = null)
        {
            bool wasJoined = _welcomed;
            if (wasJoined)
            {
                NetTrail.Add($"the {(Role == NetRole.Guest ? "host" : "guest")} {why}. {reason}");
            }

            reason = reason ?? (why != "left" ? "The other game went quiet."
                : Role == NetRole.Guest ? "The other game did not answer." : "The connection closed before they said hello.");
            if (!wasJoined && Role == NetRole.Host && _refusedAt < 0.0)
            {
                TurnAway(reason);
            }

            Peer = NetPeer.None;
            _welcomed = false;

            if (Role == NetRole.Guest)
            {
                Close();
                if (!wasJoined)
                {
                    Status = NotJoined(reason);
                }
                else
                {
                    // D61: back to this machine's own title, keeping everything up to its last autosave — what a crash
                    // costs. Nothing is written on the way out.
                    Status = Ending = why == "left" ? "The host left." : "The connection to the host was lost.";
                    PeerLeft?.Invoke();
                    ReturnToFrontend();
                }

                return;
            }

            ForgetGuest();
            _refusedAt = -1.0;
            _lobbyPublished = false;

            // A guest who was never welcomed — refused, or gone before the handshake — changes nothing the panel said.
            if (wasJoined)
            {
                GuestLeftAt = Now;
                Status = $"Hosting — the guest {why}; waiting for another";
                PeerLeft?.Invoke();
            }

            if (ClosedToFriends)
            {
                Close();
            }
        }

        private void Close()
        {
            // A host that stops hosting with a guest still here lets them go as a drop would (D61): their body leaves.
            bool guestHere = Role == NetRole.Host && _welcomed;
            _held.Clear();
            _quietSends.Clear();
            _holding = false;
            _transport?.Dispose();
            _transport = null;
            Role = NetRole.Offline;
            Peer = NetPeer.None;
            _welcomed = false;
            ForgetGuest();
            _refusedAt = -1.0;
            _letGo = NetPeer.None;
            _lobbyPublished = false;
            Invites = Array.Empty<string>();
            HostLobby = null;
            LobbyPick = -1;
            LobbyReady = false;
            Status = "Offline";

            if (guestHere)
            {
                PeerLeft?.Invoke();
            }
        }

        private void ForgetGuest()
        {
            _guestAsked = -1;
            _guestSaysReady = false;
            GuestBrought = null;
        }

        /// <summary>Host: the match ended, so the guest's readiness and what they brought are spent (D61). The next
        /// launch waits for the pick their front door sends again, from the save the match just wrote; the pick itself
        /// stays, so their slot still shows their hero.</summary>
        internal void UnreadyGuest()
        {
            _guestSaysReady = false;
            GuestBrought = null;
        }

        private void OnEnable()
        {
            if (_transport == null || Peer.IsNone)
            {
                _quietSends.Clear();
                return;
            }

            foreach (byte[] message in _quietSends)
            {
                _transport.Send(Peer, NetChannel.Reliable, message, message.Length);
                _lastSent = Now;
            }

            _quietSends.Clear();
        }

        private void OnDestroy()
        {
            // Nobody has left a world that is going too.
            PeerLeft = null;
            Leave();
        }
    }
}
