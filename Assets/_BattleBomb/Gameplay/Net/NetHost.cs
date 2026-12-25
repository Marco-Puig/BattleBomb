using System;
using System.Collections.Generic;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Items;
using BattleBomb.Core.Net;
using BattleBomb.Core.Saves;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Loot;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.Platform.Net;
using UnityEngine;

namespace BattleBomb.Gameplay.Net
{
    /// <summary>
    /// The host's half of a match, in the Gameplay scene: tells the guest which run to load, feeds the
    /// guest's commands into their <see cref="RemoteCommandSource"/>, and sends the world back — a
    /// snapshot every second step and the step's events on the reliable channel (D58). Added by the
    /// binder whenever the machine boots as a host — with a guest connected, or open to one who drops in
    /// later. It reads the simulation after each step and never writes to it, apart from
    /// queueing the guest's menu requests for the step's first phase, binding a late guest
    /// and, while a guest is in the world, the launch hold and the airlock's wait for them.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NetHost : MonoBehaviour
    {
        private readonly NetWriter _writer = new NetWriter(4096);
        private readonly NetWriter _scratch = new NetWriter(4096);
        private readonly NetWriter _answer = new NetWriter(64);
        private readonly NetWriter _participant = new NetWriter(16 * 1024);
        private readonly NetWriter _moment = new NetWriter(16);
        private readonly List<(int Sequence, RequestOutcome Outcome)> _answers = new List<(int Sequence, RequestOutcome Outcome)>();
        private readonly Dictionary<int, Watched> _watched = new Dictionary<int, Watched>();
        private readonly List<int> _unwatch = new List<int>();

        /// <summary>A player whose inventory the guest keeps a copy of.</summary>
        private sealed class Watched
        {
            internal CharacterActor Actor;
            internal PlayerInventory Bag;
            internal Action Handler;
            internal bool Dirty;
            internal bool Forced;
            internal int SentAt;
            internal bool HasWhole;
            internal (int Revision, int Coins, bool AutoEquip, bool AutoSell) WholePrint;
        }
        private readonly List<WireCommand> _commands = new List<WireCommand>(NetProtocol.CommandRedundancy);
        private readonly List<ReplicatedEvent> _pending = new List<ReplicatedEvent>();
        private readonly List<ReplicatedEvent> _stamped = new List<ReplicatedEvent>();
        private readonly WorldSnapshot _snapshot = new WorldSnapshot();
        private readonly HashSet<int> _guestReady = new HashSet<int>();
        private NetSession _net;
        private GameSession _session;
        private SimulationDriver _driver;
        private StageRunner _runner;
        private RemoteCommandSource _remote;
        private SessionBinder _binder;

        /// <summary>A guest is in the world — bound at the launch, or late at a checkpoint room.</summary>
        private bool _bound;

        /// <summary>The guest has been sent a run to load. Until then it hears only the lobby.</summary>
        private bool _launchSent;

        /// <summary>The hero the guest was sent it with, which their machine is loading.</summary>
        private int _launchedPick;
        private Action<NetWriter> _sendReliable;

        internal void Begin(
            NetSession net, GameSession session, SimulationDriver driver, StageRunner runner, RemoteCommandSource remote,
            SessionBinder binder)
        {
            _net = net;
            _session = session;
            _driver = driver;
            _runner = runner;
            _remote = remote;
            _binder = binder;
            _bound = remote != null;
            _sendReliable = w => _net.Send(NetChannel.Reliable, w);
            _net.MessageReceived += OnMessage;
            _net.PeerLeft += OnPeerLeft;
            _driver.Stepped += OnStepped;
            _driver.HitLanded += OnHit;
            _driver.PickupSpawned += OnPickup;
            _driver.PickupRemoved += OnPickupRemoved;
            _driver.RemoteRequestAnswered += OnRequestAnswered;
            _driver.ScreenChanged += OnScreenChanged;
            _driver.Spoke += OnSpoke;
            _driver.RackChanged += OnRackChanged;
            _driver.IsOnline = _bound;
            _driver.MenuStepped += OnMenuStepped;
            _net.PeerJoined += OnPeerJoined;
            if (_runner != null)
            {
                _runner.StageLoadRequested += OnStageLoadRequested;
                _runner.StageHandedOver += OnStageHandedOver;
                _runner.Beats.CuePlayed += OnCuePlayed;
                // Only a guest who is in the world holds the airlock shut: one still in their lobby, or loading to drop
                // in, has no body at the exit line (the board's "rejoin deadlocks the airlock" item).
                _runner.RemoteStageReady = stage => !_bound || _guestReady.Contains(stage);
                _runner.ChapterCompleted += OnChapterCompleted;
                _runner.CheckpointReached += OnCheckpointReached;
                _runner.StageCompleted += OnStageCompleted;
            }

            if (_bound)
            {
                SendLaunch(_session.Chapter != null ? _session.Chapter.Id : string.Empty,
                    _session.StageIndex, _session.TierIndex, _session.ResumeCheckpointArena, false);
            }

            // The guest's lobby shows a host at play — which is what a guest who joins mid-run sees too.
            OnPeerJoined();
        }

        private void SendLaunch(string chapterId, int stage, int tier, int resume, bool dropIn)
        {
            var picks = new int[_session.Characters.Length];
            for (int i = 0; i < picks.Length; i++)
            {
                picks[i] = i == _net.GuestPlayerId.Value ? _net.GuestPick : IndexInRoster(_session.Characters[i]);
            }

            _writer.Reset();
            HandshakeCodec.WriteLaunch(_writer, new LaunchMessage(
                chapterId, stage, tier, resume, picks, _net.GuestPlayerId.Value, dropIn, _session.Twist));
            _net.Send(NetChannel.Reliable, _writer);
            _launchSent = true;
            _launchedPick = _net.GuestPick;
        }

        private void OnPeerJoined()
        {
            int pick = IndexInRoster(_session.Characters[0]);
            _net.PublishLobby(new LobbyState(FrontendScreen.Launching, pick, true, true, _session.BadgeOf(pick)));
        }

        private void OnMenuStepped()
        {
            if (_net.IsConnected)
            {
                Admit();
            }
        }

        /// <summary>
        /// A guest dropping in (D59). Once they are ready, the first checkpoint room the run
        /// stands in sends them the run to load — the stage under the players and the one behind the airlock. Once
        /// they have loaded both, and the run is still in a checkpoint room, they stand up there; if the run walked
        /// on meanwhile, the stages it streams reach them as they would a bound guest, and the next room binds them.
        /// Runs after a step or on a paused frame, never inside one.
        /// </summary>
        private void Admit()
        {
            if (!_bound && _launchSent && (!_net.GuestReady || _net.GuestPick != _launchedPick))
            {
                // The guest took their ready back as the run went out to them (D59), and with it what they brought, or
                // readied on another hero: they cannot be bound, so they go back to their lobby to ready again rather than wait unseen for the whole run.
                _writer.Reset();
                HandshakeCodec.WriteBare(_writer, NetMessageKind.SessionEnd);
                _net.Send(NetChannel.Reliable, _writer);
                _launchSent = false;
                _guestReady.Clear();
                return;
            }

            if (_bound || !_net.GuestReady || _runner == null
                || !_runner.TryDescribeForDropIn(
                    _net.GuestPlayerId.Value, out LoadStageMessage current, out LoadStageMessage? next, out Vector3 respawn))
            {
                return;
            }

            if (!_launchSent)
            {
                SendLaunch(_runner.Chapter != null ? _runner.Chapter.Id : string.Empty,
                    current.StageIndex, _runner.TierIndex, current.ResumeCheckpointArena, true);
                _guestReady.Clear();
                SendLoad(current);
                if (next.HasValue)
                {
                    SendLoad(next.Value);
                }

                return;
            }

            if (!_guestReady.Contains(current.StageIndex) || (next.HasValue && !_guestReady.Contains(next.Value.StageIndex)))
            {
                return;
            }

            Bind(respawn);
        }

        private void SendLoad(in LoadStageMessage load)
        {
            _writer.Reset();
            StageCodec.WriteLoad(_writer, load);
            _net.Send(NetChannel.Reliable, _writer);
        }

        /// <summary>
        /// The guest stands up in the room, and is told everything a snapshot never carries before the first
        /// snapshot with them in it: every drop on the ground, who performs there, every open screen and its rack, and — forced — both
        /// players' inventories.
        /// </summary>
        private void Bind(Vector3 respawn)
        {
            _remote = _binder != null ? _binder.BindLate(_net, respawn) : null;
            if (_remote == null)
            {
                return;
            }

            _bound = true;
            _driver.IsOnline = true;
            _remote.Stream.Release();

            IReadOnlyList<DropPickup> pickups = _driver.Pickups;
            for (int i = 0; i < pickups.Count; i++)
            {
                if (pickups[i] != null)
                {
                    _pending.Add(ReplicatedEvent.OfDrop(new DropRecord(pickups[i].NetId, pickups[i].Position, pickups[i].Item)));
                }
            }

            _runner.Beats.Recall();
            foreach (WorldInteractable speaker in _driver.Interactables)
            {
                if (speaker.Says != null)
                {
                    OnSpoke(speaker);
                }
            }

            IReadOnlyList<CharacterActor> actors = _driver.Characters.Ordered;
            for (int i = 0; i < actors.Count; i++)
            {
                int id = actors[i].PlayerId.Value;
                if (_driver.TryGetOpenScreen(id, out InteractionKind kind))
                {
                    if (kind == InteractionKind.Shopkeeper)
                    {
                        OnRackChanged(id);
                    }

                    _pending.Add(ReplicatedEvent.OfScreen(id, (int)kind, true));
                }
            }

            foreach (KeyValuePair<int, Watched> entry in _watched)
            {
                entry.Value.Forced = true;
            }

            _runner?.RefreshBounds();
        }

        private int IndexInRoster(CharacterDefinition definition)
        {
            if (definition == null)
            {
                return -1;
            }

            for (int i = 0; i < _session.Roster.Length; i++)
            {
                if (_session.Roster[i] == definition)
                {
                    return i;
                }
            }

            return -1;
        }

        private void OnMessage(NetMessageKind kind, NetReader reader)
        {
            if (kind == NetMessageKind.StageReady)
            {
                OnGuestStageReady(StageCodec.ReadStage(reader));
                return;
            }

            if (kind == NetMessageKind.Request)
            {
                // A guest can only ever act as itself, whatever id it wrote. Run in
                // the next step's first phase, never here: this is the session's pump, outside the step.
                _driver.QueueRemoteRequest(RequestCodec.ReadRequest(reader).For(_net.GuestPlayerId.Value));
                return;
            }

            if (kind != NetMessageKind.Commands || _remote == null)
            {
                return;
            }

            CommandCodec.Read(reader, _commands);
            for (int i = 0; i < _commands.Count; i++)
            {
                // The fight's verbs only: the guest's Start and menu buttons are for the guest's own
                // screens, never the host's (NetProtocol.RemoteVerbs).
                WireCommand command = _commands[i];
                _remote.Stream.Receive(new WireCommand(command.Frame, command.Move, command.Held & NetProtocol.RemoteVerbs));
            }
        }

        private void OnHit(HitEvent hit) =>
            _pending.Add(ReplicatedEvent.OfHit(new HitRecord(
                RefOf(hit.Attacker), RefOf(hit.Target), hit.Damage, hit.Position,
                hit.IsPartner, hit.IsCrit, hit.IsDamageOverTime, hit.HitstopSteps)));

        private void OnSpoke(WorldInteractable speaker) => _pending.Add(ReplicatedEvent.OfSpeech(speaker.Position, speaker.Line));

        private void OnCuePlayed(BeatCue cue) => _pending.Add(ReplicatedEvent.OfCue(cue));

        private void OnPickup(DropPickup pickup) =>
            _pending.Add(ReplicatedEvent.OfDrop(new DropRecord(pickup.NetId, pickup.Position, pickup.Item)));

        private void OnPickupRemoved(DropPickup pickup)
        {
            // A swept or wiped drop is already destroyed: read its id past Unity's null.
            if (!(pickup is null))
            {
                _pending.Add(ReplicatedEvent.OfDropRemoved(pickup.NetId));
            }
        }

        /// <summary>The answer waits for the end of the step: the guest must have the bag the request changed —
        /// and the rack it bought from — before it hears the answer (all three on the one ordered channel).</summary>
        private void OnRequestAnswered(PlayerRequest request, RequestOutcome outcome)
        {
            if (!_net.IsConnected || request.PlayerId != _net.GuestPlayerId.Value)
            {
                return;
            }

            _answers.Add((request.Sequence, outcome));
            Force(request.PlayerId);
        }

        private void OnScreenChanged(int playerId, InteractionKind kind, bool opened)
        {
            _pending.Add(ReplicatedEvent.OfScreen(playerId, (int)kind, opened));
            if (opened && playerId == _net.GuestPlayerId.Value)
            {
                // The guest's chest opens over the bag as it is now, not as it was a quarter-second ago.
                Force(playerId);
            }
        }

        private void OnRackChanged(int playerId)
        {
            IReadOnlyList<Core.Items.ItemInstance> rack = _driver.RackFor(playerId);
            var pieces = new Core.Items.ItemInstance[rack.Count];
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i] = rack[i];
            }

            _pending.Add(ReplicatedEvent.OfRack(playerId, pieces));
        }

        private void Force(int playerId)
        {
            if (_watched.TryGetValue(playerId, out Watched watched))
            {
                watched.Forced = true;
            }
        }

        /// <summary>Every player in the world gets a watcher the first step they are there — the binder brings the
        /// host up before any player object has enabled — and loses it when they leave.</summary>
        private void WatchParticipants()
        {
            IReadOnlyList<CharacterActor> actors = _driver.Characters.Ordered;
            for (int i = 0; i < actors.Count; i++)
            {
                int id = actors[i].PlayerId.Value;
                if (_watched.ContainsKey(id))
                {
                    continue;
                }

                PlayerInventory bag = actors[i].GetComponent<PlayerInventory>();
                if (bag == null)
                {
                    continue;
                }

                var watched = new Watched { Actor = actors[i], Bag = bag, Dirty = true, Forced = true };
                watched.Handler = () => watched.Dirty = true;
                bag.Changed += watched.Handler;
                _watched[id] = watched;
            }

            _unwatch.Clear();
            foreach (KeyValuePair<int, Watched> entry in _watched)
            {
                if (entry.Value.Actor == null || !entry.Value.Actor.isActiveAndEnabled)
                {
                    _unwatch.Add(entry.Key);
                }
            }

            for (int i = 0; i < _unwatch.Count; i++)
            {
                Unwatch(_unwatch[i]);
            }
        }

        private void Unwatch(int playerId)
        {
            if (!_watched.TryGetValue(playerId, out Watched watched))
            {
                return;
            }

            if (watched.Bag != null)
            {
                watched.Bag.Changed -= watched.Handler;
            }

            _watched.Remove(playerId);
        }

        /// <summary>The guest's whole bag when its sack, coin or auto flags moved since the last whole one, its
        /// character alone otherwise; the partner's worn gear only. Sent when forced, or when changed and
        /// not sent for <see cref="NetProtocol.ParticipantMinSteps"/>.</summary>
        private void FlushParticipants(int frame)
        {
            foreach (KeyValuePair<int, Watched> entry in _watched)
            {
                Watched watched = entry.Value;
                bool due = watched.Forced || (watched.Dirty && frame - watched.SentAt >= NetProtocol.ParticipantMinSteps);
                if (!due)
                {
                    continue;
                }

                SendParticipant(entry.Key, watched);
                watched.Dirty = false;
                watched.Forced = false;
                watched.SentAt = frame;
            }
        }

        private void SendParticipant(int playerId, Watched watched)
        {
            PlayerInventory bag = watched.Bag;
            Sack sack = bag.Inventory.Sack;
            (int, int, bool, bool) print = (sack.Revision, bag.Wallet.Balance, sack.AutoEquip, sack.AutoSell);

            // The whole sack travels only when it moved since the last whole copy: a kill's XP sends the
            // character alone. A new watcher's first copy is always whole.
            bool full = playerId == _net.GuestPlayerId.Value && (!watched.HasWhole || watched.WholePrint != print);
            if (full)
            {
                watched.HasWhole = true;
                watched.WholePrint = print;
            }

            var character = new CharacterState(watched.Actor.Element, bag.Ledger, bag.Inventory);
            SaveGame state = SaveMapper.Participant(sack, bag.Wallet, character, full);
            _participant.Reset();
            ParticipantCodec.Write(_participant, playerId, sack.Revision, full, state);
            _net.Send(NetChannel.Reliable, _participant);
        }

        /// <summary>What the guest saves as the match ends is its copy (D61): whatever that is still owed goes now. Never as the
        /// scene comes down, when the bag it is read from may have gone first.</summary>
        internal void SendLastCopy()
        {
            if (_bound && _watched.TryGetValue(_net.GuestPlayerId.Value, out Watched guest) && guest.Dirty)
            {
                SendParticipant(_net.GuestPlayerId.Value, guest);
                guest.Dirty = false;
            }
        }

        private void SendAnswers()
        {
            for (int i = 0; i < _answers.Count; i++)
            {
                _answer.Reset();
                RequestCodec.WriteResult(_answer, _answers[i].Sequence, _answers[i].Outcome);
                _net.Send(NetChannel.Reliable, _answer);
            }

            _answers.Clear();
        }

        private void OnChapterCompleted()
        {
            foreach (CharacterActor actor in _driver.Characters.Ordered)
            {
                _pending.Add(ReplicatedEvent.OfTally(actor.PlayerId.Value, _driver.TallyOf(actor.PlayerId.Value)));
                if (_driver.TryGetBestFind(actor.PlayerId.Value, out Core.Items.ItemInstance find))
                {
                    _pending.Add(ReplicatedEvent.OfBestFind(actor.PlayerId.Value, find));
                }
            }

            SendMoment(MomentKind.ChapterCompleted);
        }

        private void OnCheckpointReached(int stage, int arena) => SendMoment(MomentKind.CheckpointReached);

        private void OnStageCompleted(int stage) => SendMoment(MomentKind.StageCompleted);

        /// <summary>
        /// A moment in the host's run reaches the guest at once, after the guest's latest copy of itself (D61): at
        /// the chapter's end its results open and its own save records the credit; at the others its own save writes.
        /// The resume point never travels — it is the host's alone.
        /// </summary>
        private void SendMoment(MomentKind moment)
        {
            // Only a guest in the world is in the run's moments (D61): one still in their lobby, or loading to drop in, is
            // not in the chapter this host finishes and takes no credit for it.
            if (!_net.IsConnected || !_bound)
            {
                return;
            }

            if (_watched.TryGetValue(_net.GuestPlayerId.Value, out Watched guest))
            {
                SendParticipant(_net.GuestPlayerId.Value, guest);
                guest.Dirty = false;
                guest.Forced = false;
                guest.SentAt = _driver.Frame;
            }

            _moment.Reset();
            SessionCodec.WriteMoment(_moment, moment);
            _net.Send(NetChannel.Reliable, _moment);
        }

        /// <summary>After every host step: this step's events, then — every second step — the world.</summary>
        private void OnStepped(int frame)
        {
            if (!_net.IsConnected)
            {
                _pending.Clear();
                _answers.Clear();
                return;
            }

            Admit();
            if (!_launchSent)
            {
                // A guest still in their lobby hears only the lobby — nothing of a world they are not yet loading.
                _pending.Clear();
                return;
            }

            // Bag first, then what happened, then the answers that read them: one ordered channel.
            WatchParticipants();
            FlushParticipants(frame);

            if (_pending.Count > 0)
            {
                _stamped.Clear();
                for (int i = 0; i < _pending.Count; i++)
                {
                    _stamped.Add(_pending[i].At(frame));
                }

                _pending.Clear();
                EventCodec.WriteBatches(_stamped, _writer, _scratch, _sendReliable);
            }

            SendAnswers();

            if (frame % NetProtocol.SnapshotEverySteps != 0)
            {
                return;
            }

            Capture(frame);
            _writer.Reset();
            SnapshotCodec.Write(_writer, _snapshot);
            _net.Send(NetChannel.Unreliable, _writer);
        }

        /// <summary>The world as the guest needs it, capped at what one snapshot may carry: past a bound the
        /// rest are left out of this snapshot rather than the host throwing inside its own step.</summary>
        private void Capture(int frame)
        {
            _snapshot.Clear();
            _snapshot.HostFrame = frame;
            _snapshot.AckGuestFrame = _remote != null ? _remote.Stream.LastConsumedFrame : -1;
            _snapshot.Bounds = _driver.Bounds;
            _snapshot.AttemptStepsAllDown = _driver.AttemptStepsAllDown;

            IReadOnlyList<CharacterActor> actors = _driver.Characters.Ordered;
            for (int i = 0; i < actors.Count && _snapshot.Players.Count < SnapshotCodec.MaxPlayers; i++)
            {
                int id = actors[i].PlayerId.Value;
                int open = _driver.TryGetOpenScreen(id, out InteractionKind kind) ? (int)kind : -1;
                _snapshot.Players.Add(actors[i].CaptureReplica(open, _driver.GrabCountFor(id), _driver.RefusedStepsFor(id)));
            }

            IReadOnlyList<SimTarget> targets = _driver.Targets.Ordered;
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] is EnemyActor enemy && enemy.IsConfigured)
                {
                    if (_snapshot.Enemies.Count < NetProtocol.MaxEntities)
                    {
                        _snapshot.Enemies.Add(enemy.CaptureReplica());
                    }
                }
                else if (targets[i] is TrainingDummy dummy && dummy.PropIndex >= 0)
                {
                    if (_snapshot.Dummies.Count < NetProtocol.MaxEntities)
                    {
                        _snapshot.Dummies.Add(dummy.CaptureReplica());
                    }
                }
            }

            IReadOnlyList<ProjectileState> bolts = _driver.Projectiles;
            for (int i = 0; i < bolts.Count && _snapshot.Projectiles.Count < NetProtocol.MaxEntities; i++)
            {
                _snapshot.Projectiles.Add(bolts[i]);
            }
        }

        private EntityRef RefOf(Component component)
        {
            switch (component)
            {
                case CharacterActor player:
                    return EntityRef.Player(player.PlayerId.Value);
                case EnemyActor enemy:
                    return EntityRef.Enemy(enemy.NetId);
                case TrainingDummy dummy:
                    return EntityRef.Dummy(dummy.StageIndex, dummy.PropIndex);
                default:
                    return EntityRef.None;
            }
        }

        private void OnStageLoadRequested(int stage, bool isLaunch, float firstArenaMinX, int resumeCheckpointArena)
        {
            if (!_launchSent)
            {
                return;
            }

            if (isLaunch)
            {
                _guestReady.Clear();
                _driver.HoldForPeer = _bound;
            }
            else
            {
                // A stage asked for again is not ready again until the guest says so.
                _guestReady.Remove(stage);
            }

            _writer.Reset();
            StageCodec.WriteLoad(_writer, new LoadStageMessage(stage, isLaunch, firstArenaMinX, resumeCheckpointArena));
            _net.Send(NetChannel.Reliable, _writer);
        }

        private void OnStageHandedOver(int stage)
        {
            if (!_launchSent)
            {
                return;
            }

            _writer.Reset();

            // Raised inside the step that crossed, and the clock has already counted past it.
            StageCodec.WriteHandOver(_writer, stage, _driver.Frame - 1);
            _net.Send(NetChannel.Reliable, _writer);
        }

        private void OnGuestStageReady(int stage)
        {
            _guestReady.Add(stage);
            if (_driver.HoldForPeer && _runner != null && stage == _runner.StageIndex)
            {
                _driver.HoldForPeer = false;

                // What the guest sent while the host waited was pressed at a world that was not running
                // — start from what they send next, not from a second of replay.
                if (_remote != null)
                {
                    _remote.Stream.Release();
                }
            }

            _runner?.RefreshBounds();
        }

        /// <summary>
        /// The guest is gone (D61): their body leaves the world with them and the host carries on solo, under solo's rules
        /// again. The host keeps listening, so a friend — the same one or another — can drop in at the next room.
        /// </summary>
        private void OnPeerLeft()
        {
            if (_remote != null)
            {
                _remote.Stream.Release();
            }

            if (_bound && _binder != null)
            {
                _binder.Unbind(_net);
            }

            Unwatch(_net.GuestPlayerId.Value);
            _remote = null;
            _bound = false;
            _launchSent = false;
            _guestReady.Clear();
            _pending.Clear();
            _answers.Clear();
            _driver.DropRemoteRequests();
            _driver.HoldForPeer = false;
            _driver.IsOnline = false;
            _runner?.RefreshBounds();
        }

        private void OnDestroy()
        {
            if (_driver != null)
            {
                _driver.Stepped -= OnStepped;
                _driver.HitLanded -= OnHit;
                _driver.PickupSpawned -= OnPickup;
                _driver.PickupRemoved -= OnPickupRemoved;
                _driver.RemoteRequestAnswered -= OnRequestAnswered;
                _driver.ScreenChanged -= OnScreenChanged;
                _driver.Spoke -= OnSpoke;
                _driver.RackChanged -= OnRackChanged;
                _driver.HoldForPeer = false;
                _driver.IsOnline = false;
                _driver.MenuStepped -= OnMenuStepped;
            }

            if (_runner != null)
            {
                _runner.StageLoadRequested -= OnStageLoadRequested;
                _runner.StageHandedOver -= OnStageHandedOver;
                _runner.Beats.CuePlayed -= OnCuePlayed;
                _runner.RemoteStageReady = null;
                _runner.ChapterCompleted -= OnChapterCompleted;
                _runner.CheckpointReached -= OnCheckpointReached;
                _runner.StageCompleted -= OnStageCompleted;
            }

            foreach (int id in new List<int>(_watched.Keys))
            {
                Unwatch(id);
            }

            if (_net == null)
            {
                return;
            }

            _net.MessageReceived -= OnMessage;
            _net.PeerLeft -= OnPeerLeft;
            _net.PeerJoined -= OnPeerJoined;

            // The machine is being torn down — results, or return to chapter select. The guest's copy
            // goes back to the front door with it and stays connected for the next launch.
            if (_net.IsConnected)
            {
                _writer.Reset();
                HandshakeCodec.WriteBare(_writer, NetMessageKind.SessionEnd);
                _net.Send(NetChannel.Reliable, _writer);

                // What a guest who played brought is spent: the next launch waits for the pick its front door sends
                // again, re-read from the save this match just wrote (D61). One still in their lobby spent nothing.
                if (_bound)
                {
                    _net.UnreadyGuest();
                }
            }
        }
    }
}
