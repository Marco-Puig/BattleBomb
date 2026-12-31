using System;
using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Feel;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Core.Spatial;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Combat;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World.Markers;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BattleBomb.Gameplay.World
{
    /// <summary>
    /// Runs a chapter through the machine (D48). Streams each stage's geometry scene in
    /// additively, spawns waves when <see cref="StageRun"/> says so, clamps the players to the
    /// current arena and widens the clamp to open a gate, notices the checkpoint room, streams
    /// the next stage in behind the airlock, and sends a wipe back to the last checkpoint (D49).
    /// Every decision is the run's; this only does what it decided.
    /// </summary>
    /// <remarks>
    /// The stage under the players and the stage streaming in behind the airlock are both
    /// <see cref="LoadedStage"/> objects, so a hand-over swaps two references instead of copying
    /// eight fields between two parallel sets of state.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class StageRunner : MonoBehaviour
    {
        /// <summary>
        /// Re-exported from <see cref="LoadedStage"/>, which owns it, so the acceptance suite can
        /// name the convention from outside this assembly — <see cref="LoadedStage"/> is internal
        /// and the tests are not. One declaration, in the type that measures against it.
        /// </summary>
        public const float AuthoredFirstArenaMinX = LoadedStage.AuthoredFirstArenaMinX;

        /// <summary>No enemy comes apart past this many alive at once.</summary>
        public const int MaxAlive = 48;

        [Tooltip("Driver this runner steps with. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        [Tooltip("The spawner that puts waves into the world.")]
        [SerializeField] private EnemySpawner _spawner;

        [Tooltip("Launched when no GameSession brought a chapter — pressing Play in this scene.")]
        [SerializeField] private ChapterDefinition _defaultChapter;

        [Tooltip("Difficulty rows (D50), in order. Empty falls back to TierSpec.Defaults.")]
        [SerializeField] private TierDefinition[] _tiers = new TierDefinition[0];

        [Tooltip("Which of those rows a launch with no session runs at.")]
        [SerializeField] private int _defaultTierIndex;

        [Tooltip("Placed at every checkpoint room the stage asset asks for (D42).")]
        [SerializeField] private GameObject _chestPrefab;

        [Tooltip("Placed at rooms whose arena ends with a shopkeeper (D43).")]
        [SerializeField] private GameObject _shopkeeperPrefab;

        [Tooltip("Something to hit in a checkpoint room while deciding what to wear.")]
        [SerializeField] private GameObject _dummyPrefab;

        /// <summary>How often the players' positions are checked, as a throttle and nothing
        /// more: every transition it guards is one-way, so a check on every step would be
        /// correct too, just twice as much work for a result that changes twenty times a
        /// second at most.</summary>
        private const int PlayerCheckEverySteps = 3;

        /// <summary>How often two that are left alone may start to merge: one pair at a time.</summary>
        private const int MergeEverySteps = 30;

        /// <summary>How far into the next arena the players must be before the fight starts —
        /// far enough that standing on the seam does not flip the gate back and forth.</summary>
        private const float ArenaEntryMargin = 0.5f;

        /// <summary>A room that throws its players on (<see cref="StepStrain"/>): how near its opening they all have to be, for how
        /// long, and how far its last step draws them in. They can swim away from the first half of it, and from no more.</summary>
        private const float OpeningReach = 1.2f;
        private const float KnightsRoom = 3f;
        private const int StrainSteps = 90;
        private const float DrawnIn = 0.3f;
        private const float FloorBehind = 4f;

        private int _strain;

        /// <summary>This long at the way on, and the display says whom it waits for.</summary>
        private const int WaitedSteps = 180;

        private int _waited;
        private CharacterActor _straggler;

        /// <summary>Somebody is being talked to in an arena that is still quiet, and the last arena that is so no longer.</summary>
        private bool _isTalking;
        private int _woken = -1;

        private ChapterDefinition _chapter;
        private int _tierIndex;
        private TierSpec _tier;

        private AsyncOperation _loading;
        private LoadedStage _current;
        private LoadedStage _next;

        /// <summary>The stage the players last walked out of: retired, so nothing in it is the
        /// simulation's, but still drawn until this machine's camera has passed it. Unloaded at the
        /// latest when the next stage is asked for, so it can never pile up behind a player who
        /// idles at a door.</summary>
        private LoadedStage _behind;
        private IStageView _view;

        /// <summary>Bumped by every launch. A scene still in flight from an abandoned launch
        /// finds its generation stale when it lands and unloads itself.</summary>
        private int _generation;

        /// <summary>Where a launch abandoned mid-load by <see cref="OnDisable"/> picks itself
        /// back up. A pause or a backgrounded app is an ordinary lifecycle event on the platforms
        /// this has to stay viable for, so being disabled between asking for a scene and getting
        /// it must be recoverable rather than terminal. -1 means there is nothing to resume.</summary>
        private int _resumeStageIndex = -1;
        private int _resumeCheckpointArena = -1;

        /// <summary>Set once the stage behind the exit has been asked for. Deliberately *not*
        /// released by a wipe (D49): rewinding past the final arena would otherwise unload a
        /// stage that is already standing and stream it in again at the end of the re-fight,
        /// paying for the airlock twice to arrive at the state we were already in. It costs the
        /// memory of one resident stage for the length of one re-fight, and it can never load
        /// the same stage twice. Only a hand-over or a fresh launch clears it.</summary>
        private bool _preloadRequested;

        /// <summary>What a guest has seen of <see cref="WakesAtChest"/>: its own run never moves.</summary>
        private bool _guestWakesAtChest;

        /// <summary>What the clamp was last built for. The run can open a gate on a step this
        /// runner did nothing else on — the arena's last enemy dying — and the clamp *is* the
        /// gate, so it has to follow every phase change, not only the ones caused here.</summary>
        private StagePhase _clampedPhase;
        private int _clampedArena = -1;

        /// <summary>The checkpoint room the players were last stood up in (D49), whether by a
        /// wipe or by resuming there. It stays inside the clamp until they have walked out:
        /// clamping players out of the room they are standing in does not walk them anywhere,
        /// it teleports them.
        /// <para>
        /// It counts the living only. Under D53 a downed body is exempt from the clamp outright, so
        /// counting one would let a corpse hold a room open for the rest of the stage. After a wipe the
        /// players stand up <em>in</em> this room, and the arena
        /// ahead's floor would otherwise take them straight back out of it.
        /// </para>
        /// </summary>
        private CheckpointRoomMarker _roomBehind;

        private StageBeats _beats;

        private bool _warnedBrokenSpawn;

        // Two latches, not one: a scene missing the arena ahead and a scene missing the arena
        // underneath are separate faults with separate fixes, and sharing a latch means the
        // second one a stage hits is never reported.
        private bool _warnedCannotLeaveArena;
        private bool _warnedClampStuck;

        /// <summary>The guest's runner (D58): it streams the stages the host tells it to and runs none of its own.</summary>
        private bool _replica;

        /// <summary>Tests quiet the arena by turning this off: waves are announced and counted
        /// as already cleared, so gates open on schedule without a fight, and no beat plays.</summary>
        public bool SpawnsEnabled { get; set; } = true;

        public StageRun Run => _current?.Run;

        internal LoadedStage Current => _current;

        /// <summary>What prompts teach where <paramref name="x"/> is on this stage.</summary>
        public IReadOnlyList<Lesson> LessonsAt(float x) => _current.Definition.LessonsOf(ArenaAt(x));

        /// <summary>Who is performing in the stage under the players.</summary>
        public Dictionary<byte, StagePerformer>.ValueCollection Performers => _current != null ? _current.Cast.Values : Nobody;

        public static readonly Dictionary<byte, StagePerformer>.ValueCollection Nobody = new Dictionary<byte, StagePerformer>().Values;

        /// <summary>What this stage ends on is still being played, so nobody leaves it yet.</summary>
        private bool IsPlayingOut => SpawnsEnabled && _current.Run.EndsOnItsBeats && !_current.Run.Beats.IsOver;

        internal StageBeats Beats => _beats ??= new StageBeats(this);

        /// <summary>The phase of the stage under the players, or null when none is running —
        /// before the first launch there is no chapter to be part-way through, and saying
        /// "complete" there would be a lie a save could act on.</summary>
        public StagePhase? Phase => _current?.Run.Phase;

        public ChapterDefinition Chapter => _chapter;

        /// <summary>A wipe now stands everyone up at a chest, not where the stage begins.</summary>
        public bool WakesAtChest => _replica ? _guestWakesAtChest : _current != null && _current.Run.CheckpointArena >= 0;

        /// <summary>Where in the chapter the players are, or -1 before a launch.</summary>
        public int StageIndex => _current != null ? _current.StageIndex : -1;

        public int TierIndex => _tierIndex;

        /// <summary>Who has kept a friend waiting for a while at the way on, which opens when everyone standing has crossed. Read
        /// from where they stand, so both PCs know it.</summary>
        public PlayerId? WaitedFor => _waited >= WaitedSteps && _straggler != null ? _straggler.PlayerId : (PlayerId?)null;

        public TierSpec Tier => _tier;

        /// <summary>How much of the stage last asked for is in memory, from 0 to 1.</summary>
        public float LoadProgress => _loading != null ? _loading.progress : 0f;

        public bool IsStageLoaded => _current != null && _current.IsReady;

        /// <summary>The stage can be looked at: it is there, and so is what the players ride in on, with them aboard, or a menu is open over it.</summary>
        public bool IsStageSet => IsStageLoaded && (_current.HasPerformed || !SpawnsEnabled || _driver.MenuPauseHeld
            || _current.Run.Phase != StagePhase.Fighting || _current.Run.ArenaIndex > 0 || _current.Run.Spec.Arenas[0].FlightSteps == 0);

        /// <summary>The stage scene currently under the players, for anything that must live and
        /// die with it.</summary>
        public Scene StageScene => _current != null ? _current.Scene : default;

        /// <summary>The guest's dummy for a host dummy: only one of the stage it names, so a snapshot from across an airlock
        /// cannot move the wrong one.</summary>
        internal TrainingDummy ReplicaDummy(int stageIndex, int propIndex) =>
            (_current?.StageIndex == stageIndex ? _current : _next?.StageIndex == stageIndex ? _next : null)?.DummyAt(propIndex);

        /// <summary>Raised when the players reach a checkpoint room: stage index, and the arena
        /// the run's <em>banked</em> checkpoint follows. The save service autosaves on it (D52).
        /// <para>
        /// The two are the same room whenever the couch is whole. They part under D53: walking in
        /// with a partner down still autosaves — a crash must keep costing exactly what a wipe
        /// costs, and the loot picked up on the way here is the point — but it records the room a
        /// wipe would go back to, which is not this one. A resume and a wipe stay the same
        /// boundary (D49) because they read the same number.
        /// </para>
        /// </summary>
        public event Action<int, int> CheckpointReached;

        /// <summary>Raised when a stage is left behind through its airlock.</summary>
        public event Action<int> StageCompleted;

        /// <summary>Raised when the chapter's last stage is left behind.</summary>
        public event Action ChapterCompleted;

        /// <summary>Raised at each of those three on both PCs, for a display to show. Nothing is decided by it.</summary>
        public event Action<MomentKind> Reached;

        /// <summary>
        /// Raised when this runner asks for a stage scene — a launch (<c>isLaunch</c>, with its resume
        /// point) or the preload behind the airlock (with the x its first arena is shifted to). The
        /// host forwards it so the guest streams the same stage at the same place.
        /// </summary>
        internal event Action<int, bool, float, int> StageLoadRequested;

        /// <summary>Raised when the stage behind the airlock becomes the stage.</summary>
        internal event Action<int> StageHandedOver;

        /// <summary>Online: whether the guest has this stage loaded. Null — offline — is always yes.
        /// The airlock opens only when both machines have the stage behind it.</summary>
        internal Func<int, bool> RemoteStageReady { get; set; }

        /// <summary>The guest's runner: it loads what it is told and reports each stage as ready.</summary>
        internal event Action<int> ReplicaStageReady;

        /// <summary>Starts a chapter at a stage, optionally resuming at a checkpoint room (D49's
        /// respawn rule doubles as the resume rule). Anything already running is unloaded first,
        /// including a scene still in flight.</summary>
        public void Launch(ChapterDefinition chapter, int stageIndex, int tierIndex, int resumeCheckpointArena = -1)
        {
            StageDefinition definition = chapter != null ? chapter.StageAt(stageIndex) : null;
            if (definition == null)
            {
                Debug.LogError($"{name}: nothing to launch — no chapter, or no stage {stageIndex} in it.", this);
                return;
            }

            QuietAgain();
            UnloadEverything();
            if (_spawner != null)
            {
                _spawner.ResetBrood();
            }

            TierSpec[] tiers = TierDefinition.ToRuntime(_tiers);
            _chapter = chapter;
            _driver.PaysEach = chapter.PaysEach;
            _driver.Trials = chapter.Trials;
            _driver.GiveSecondWind();
            _tierIndex = Mathf.Clamp(tierIndex, 0, Mathf.Max(0, tiers.Length - 1));
            _tier = tiers[_tierIndex].With(Twisted);
            _current = new LoadedStage(
                definition,
                new StageRun(definition.ToRuntime(_tier), resumeCheckpointArena, chapter.WonRoomsStayWon),
                stageIndex,
                _generation);
            StageLoadRequested?.Invoke(stageIndex, true, 0f, resumeCheckpointArena);
            BeginLoad(_current, null);
        }

        // ── Loading ──────────────────────────────────────────────────────────────────

        private void BeginLoad(LoadedStage stage, float? firstArenaMinX)
        {
            string sceneName = stage.Definition.ToRuntime().GeometryScene;
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (op == null)
            {
                Debug.LogError($"{name}: stage scene '{sceneName}' is not in the build settings.", this);
                return;
            }

            _loading = op;

            // The handle the load just created, taken now rather than looked up by name when it
            // lands: a chapter may reuse a geometry scene, and GetSceneByName cannot tell two
            // scenes sharing a name apart.
            Scene scene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);

            op.completed += _ =>
            {
                if (this == null)
                {
                    return;
                }

                if (stage.Generation != _generation || (stage != _current && stage != _next))
                {
                    // The launch this belonged to was abandoned while the scene was in flight — or, on a
                    // guest, the same stage was asked for again and a newer plan took its place (the board's
                    // stale-load item). Nothing else knows this scene exists, so it has to clean up after itself.
                    if (scene.IsValid() && scene.isLoaded)
                    {
                        SceneManager.UnloadSceneAsync(scene);
                    }

                    return;
                }

                if (firstArenaMinX.HasValue)
                {
                    stage.AdoptAt(scene, firstArenaMinX.Value);
                }
                else
                {
                    stage.Adopt(scene);
                }

                // As it lands, so nothing in a room appears in front of whoever walks in first.
                stage.SpawnProps(_chestPrefab, _dummyPrefab, _shopkeeperPrefab);
                if (_replica)
                {
                    if (stage == _current)
                    {
                        _driver.SetEncounter(EncounterInputs.From(_tier, _current.Run.Spec));
                    }

                    ReplicaStageReady?.Invoke(stage.StageIndex);
                    return;
                }

                if (stage == _current)
                {
                    OnStageReady();
                }
                else if (stage == _next && _current != null && _current.IsReady)
                {
                    // The airlock is open: the clamp reaches into the stage that just landed.
                    ApplyBounds();
                }
            };
        }

        private void OnStageReady()
        {
            // A resume stands the players up in the room it saved at, and the run comes up
            // AtCheckpoint there (D49's respawn rule doubles as the resume rule). The room is
            // theirs until every one of them has walked into the arena past it.
            _roomBehind = _current.RoomAfter(_current.Run.CheckpointArena);

            IReadOnlyList<CharacterActor> actors = _driver.Characters.Ordered;
            for (int i = 0; i < actors.Count; i++)
            {
                Vector3 at = _roomBehind != null
                    ? _roomBehind.RespawnPosition + PartnerOffset(i)
                    : _current.Spawn != null ? _current.Spawn.PositionFor(i) : FallbackSpawn(i);
                actors[i].PlaceAt(at);
                actors[i].SetSpawnPoint(at);

                // A launch is a beginning, so everyone stands up for it. Moving a downed player
                // to the new spawn and leaving them on the floor would start a chapter with the
                // attempt countdown already running — two of them and it is an instant wipe loop
                // before the first command is read. This is the launch path only: walking into
                // the stage after this one is a hand-over, and must not silently full-heal
                // anybody (that path is FinishStage, which sets homes and nothing else).
                // After SetSpawnPoint, never before: the reset stands them at the spawn point.
                actors[i].ResetForAttempt();
            }

            _driver.SetEncounter(EncounterInputs.From(_tier, _current.Run.Spec));
            ApplyBounds();
        }

        // ── Stepping ─────────────────────────────────────────────────────────────────

        private void OnStepped(int frame)
        {
            Beats.Step(!_replica && SpawnsEnabled && IsStageLoaded ? _current.Run.Beats : null, _driver);
            if (frame % PlayerCheckEverySteps == 0)
            {
                StepWaiting();
            }

            if (_replica)
            {
                return;
            }

            if (_current == null || !_current.IsReady)
            {
                return;
            }

            StageRun run = _current.Run;
            if (run.Phase == StagePhase.Complete || _driver.IsAnyoneAtKeptChest)
            {
                return;
            }

            if (!StaysQuiet(run))
            {
                run.Step();
            }

            while (run.TryNextWave(out WaveSpec wave))
            {
                run.OnEnemiesSpawned(SpawnWave(wave));
            }

            StepArrival(run);
            StepGate(run);
            StepSizes();
            if (frame % MergeEverySteps == 0)
            {
                MergeTheNearest();
            }

            if (run.Phase != _clampedPhase || run.ArenaIndex != _clampedArena)
            {
                ApplyBounds();
            }

            if (!_preloadRequested && ExitIsNext(run))
            {
                _preloadRequested = true;
                PreloadNextStage();
            }

            if (frame % PlayerCheckEverySteps == 0)
            {
                StepPlayerPositions();
            }

            if (run.FlightAhead > 0)
            {
                StepStrain(run);
            }
        }

        /// <summary>Nothing comes for players who are still looking round: not until one of them walks on, or is done talking.</summary>
        private bool StaysQuiet(StageRun run)
        {
            string spot = run.Spec.Arenas[run.ArenaIndex].QuietUntil;
            if (spot.Length == 0 || _woken == run.ArenaIndex)
            {
                return false;
            }

            bool wasTalking = _isTalking;
            _isTalking = _driver.Interactables.Any(one => one.Kind == InteractionKind.Talk && one.Says != null);
            _woken = (wasTalking && !_isTalking) || AnyLivingPlayerPastX(_current.Spot(spot).x) ? run.ArenaIndex : _woken;
            return _woken != run.ArenaIndex;
        }

        /// <summary>Nobody has woken anything, and a talk that was broken off is no talk that ended.</summary>
        private void QuietAgain()
        {
            _woken = -1;
            _isTalking = false;
            foreach (WorldInteractable one in _driver.Interactables.Where(one => one.Kind == InteractionKind.Talk))
            {
                one.Hush();
            }
        }

        /// <summary>A stage that begins on the way somewhere: its first performer drives in with the players aboard, and throws them off
        /// where it stops. Nothing brings them while its beats are off.</summary>
        private void StepArrival(StageRun run)
        {
            int flight = run.Spec.Arenas[0].FlightSteps;
            if (run.HasArrived || flight == 0 || run.ArenaIndex > 0 || run.Phase != StagePhase.Fighting || !_current.Cast.TryGetValue(0, out StagePerformer ride))
            {
                return;
            }

            run.HasArrived = !ride.IsRunning;
            foreach (CharacterActor knight in Living)
            {
                Vector3 seat = Seat(knight);
                if (run.HasArrived)
                {
                    // A wipe before the first chest stands them up here.
                    Vector3 landing = _current.Spot("Landing") + seat;
                    knight.SetSpawnPoint(landing);
                    knight.Throw(landing, flight, _driver.StepDuration);
                }
                else
                {
                    knight.ApplySeparation(ride.Position + seat - knight.Position, _driver.Bounds);
                }
            }
        }

        /// <summary>Where each knight goes among those who are carried or thrown together.</summary>
        private static Vector3 Seat(CharacterActor knight) => new Vector3(1.2f, 0f, 1.8f) * (knight.PlayerId.Value - 0.5f);

        /// <summary>The room strains while all the living are at its opening, drawing them together, and then throws them into the next
        /// arena at once, each in a lane of their own. One who is there before the rest only makes it stir.</summary>
        private void StepStrain(StageRun run)
        {
            Vector3 opening = _current.Spot("Opening");
            bool isWhole = AllLivingPlayersPastX(opening.x - OpeningReach);
            _strain = isWhole ? _strain + 1 : 0;
            bool fires = _strain > StrainSteps;
            Beats.Hold(0, fires || !AnyLivingPlayerPastX(opening.x - OpeningReach) ? -1 : isWhole ? 1 : 0, opening);

            foreach (CharacterActor knight in _driver.Characters.Ordered)
            {
                Vector3 lane = Seat(knight);
                if (fires && !knight.Condition.IsDown)
                {
                    knight.Throw(_current.Spot("Landing") + lane, run.FlightAhead, _driver.StepDuration);
                }
                else if (isWhole && !knight.Condition.IsDown)
                {
                    knight.ApplySeparation(Vector3.MoveTowards(knight.Position, opening + lane, DrawnIn * _strain * _strain / (StrainSteps * StrainSteps)) - knight.Position, _driver.Bounds);
                }
            }

            if (fires)
            {
                _strain = 0;
                _roomBehind = _current.RoomAfter(run.ArenaIndex);
                run.EnterNextArena();
                ApplyBounds();
            }
        }

        /// <summary>The gate stands until the last enemy is beaten and has come down on it, or until the fight is over without one, and
        /// then lies flat, in the room behind it too.</summary>
        private void StepGate(StageRun run)
        {
            if (run.Spec.Arenas[run.ArenaIndex].FallSteps == 0)
            {
                return;
            }

            Vector3 gate = _current.Spot("Gate");
            bool isFlat = run.Phase != StagePhase.Fighting;
            IReadOnlyList<SimTarget> targets = _driver.Targets.Ordered;
            for (int i = 0; i < targets.Count && run.FallAhead > 0; i++)
            {
                isFlat |= targets[i] is EnemyActor last && last.IsDepleted && last.FallOnto(gate, run.FallAhead, _driver.StepDuration);
            }

            Beats.Hold(1, isFlat ? 1 : 0, gate);
        }

        /// <summary>The stage's exit is the next thing ahead of the players: standing in the last
        /// checkpoint room (D48's airlock), or — for a final arena an author gave no room — the
        /// moment its gate opens. Either way the stage after it has to be on its way before
        /// anyone reaches the line, or they walk out of the chapter early.</summary>
        private static bool ExitIsNext(StageRun run) =>
            run.IsAirlock
            || (run.Phase == StagePhase.GateOpen && run.IsFinalArena && !run.NextIsCheckpoint);

        private static Twist Twisted => Session.GameSession.Find()?.Twist ?? Twist.None;

        private float EnemyHealth => _tier.HealthMultiplier * EnemyScaling.HealthFor(_driver.Characters.Ordered.Count);

        private int SpawnWave(in WaveSpec wave)
        {
            if (!SpawnsEnabled)
            {
                // Deliberately quiet (the smoke suites): the wave is announced and counted as
                // cleared, so the gates open on schedule without a fight.
                return 0;
            }

            StageRun run = _current.Run;
            ArenaMarker arena = _current.Arena(run.ArenaIndex);
            EnemyDefinition definition = _current.Definition.EnemyAt(wave.EnemyIndex);
            if (_spawner == null || arena == null || definition == null)
            {
                string cause = _spawner == null ? "no spawner is wired to this runner"
                    : arena == null ? $"the scene has no marker for arena {run.ArenaIndex}"
                    : $"the stage roster has no enemy {wave.EnemyIndex}";
                WarnOnce(ref _warnedBrokenSpawn,
                    $"{name}: nothing can spawn in '{_current.Definition.name}' — {cause}. Its "
                    + "waves count as cleared the moment they are due, so the stage becomes a "
                    + "walking tour rather than failing.");
                return 0;
            }

            return _spawner.SpawnWave(
                definition, wave.CountFor(_driver.Characters.Ordered.Count), ClearOfKnights(arena),
                EnemyHealth, _tier.DamageMultiplier, _current.StageIndex, wave.EnemyIndex,
                wave.RollsElement, wave.Elites, run.Alive);
        }

        /// <summary>Where a wave appears. A point with a knight on it gives way to the one across the arena, unless one is there too.</summary>
        private Vector3[] ClearOfKnights(ArenaMarker arena)
        {
            Vector3[] points = arena.SpawnPoints.ToArray();
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 across = points[i];
                across.x = arena.MinX + arena.MaxX - across.x;
                points[i] = IsNearAKnight(points[i].x) && !IsNearAKnight(across.x) ? across : points[i];
            }

            return points;
        }

        private bool IsNearAKnight(float x) => Living.Any(knight => Mathf.Abs(knight.Position.x - x) < KnightsRoom);

        private void StepPlayerPositions()
        {
            StageRun run = _current.Run;

            // Not before the run has left the room: standing in it, ArenaIndex is the arena the
            // room *follows*, and everyone in the room is trivially past that arena's floor — so
            // asking there would release the room on the first check, while they are still in it.
            if (_roomBehind != null && run.ArenaIndex > _roomBehind.AfterArena)
            {
                ArenaMarker here = _current.Arena(run.ArenaIndex);

                // The living only (D53). A body left behind keeps its own position now — the
                // clamp cannot touch it — so it has no need of the room and no claim on it. Were
                // it still counted, a partner who went down in a checkpoint room would pin the
                // clamp's floor there for as long as the stage lasted.
                if (here != null)
                {
                    _roomBehind = AllLivingPlayersPastX(here.MinX) ? null : _roomBehind;
                    ApplyBounds();
                }
            }

            switch (run.Phase)
            {
                case StagePhase.GateOpen:
                    if (run.NextIsCheckpoint)
                    {
                        CheckpointRoomMarker room = _current.RoomAfter(run.ArenaIndex);
                        if (room != null && AnyLivingPlayerPastX(room.EntryX))
                        {
                            // D53: walking in always works — the phase advances, the chest opens,
                            // the airlock streams the stage behind it — but with a partner on the
                            // floor the room does not become the wipe point. So the respawn home
                            // does not move either: the run rewinds to the room it banked, and
                            // standing the players up anywhere else would put them somewhere the
                            // run does not think they are.
                            bool whole = CouchIsWhole();
                            run.ReachCheckpoint(whole);
                            if (whole)
                            {
                                SetHome(slot => room.RespawnPosition + PartnerOffset(slot));
                                _driver.GiveSecondWind();
                                foreach (CharacterActor knight in _chapter.RestAtChest ? _driver.Characters.Ordered : Array.Empty<CharacterActor>())
                                {
                                    knight.Rest();
                                }
                            }

                            ApplyBounds();
                            CheckpointReached?.Invoke(_current.StageIndex, run.CheckpointArena);
                            RaiseReached(MomentKind.CheckpointReached);
                        }
                    }
                    else if (!run.IsFinalArena)
                    {
                        TryEnterNextArena(run);
                    }
                    else if (!IsPlayingOut)
                    {
                        // Its picture has been seen. A boss's own item left on the ground holds the stage open to the exit.
                        if (SpawnsEnabled && run.EndsOnItsBeats && (_next == null || NextStageReady) && !_driver.Pickups.Any(drop => drop != null && drop.IsSignature))
                        {
                            FinishStage();
                            break;
                        }

                        // A final arena an author gave no room: the exit is the airlock line.
                        ApplyBounds();
                        TryLeaveStage();
                    }

                    break;

                case StagePhase.AtCheckpoint:
                    if (run.IsAirlock)
                    {
                        TryLeaveStage();
                    }
                    else
                    {
                        TryEnterNextArena(run);
                    }

                    break;
            }
        }

        private void StepWaiting()
        {
            _straggler = IsStageLoaded && !_driver.Targets.Ordered.Any(target => target is EnemyActor) ? Straggler() : null;
            _waited = _straggler != null ? _waited + PlayerCheckEverySteps : 0;
        }

        private CharacterActor Straggler()
        {
            float farthest = LivingSpan().First;
            ArenaBounds open = _driver.Bounds;
            float line = _current.Exit != null && open.MaxX >= _current.Exit.X && farthest >= _current.Exit.X ? _current.Exit.X : float.MinValue;
            for (int i = 0; _current.Arena(i) != null; i++)
            {
                float entry = _current.Arena(i).MinX + ArenaEntryMargin;
                line = entry > open.MinX + 2f * ArenaEntryMargin && farthest >= entry ? Mathf.Max(line, entry) : line;
            }

            return Living.FirstOrDefault(knight => knight.Position.x < line);
        }

        private void TryEnterNextArena(StageRun run)
        {
            ArenaMarker next = NextArena();
            if (next == null)
            {
                WarnOnce(ref _warnedCannotLeaveArena,
                    $"{name}: '{_current.Definition.name}' has no marker for arena "
                    + $"{run.ArenaIndex + 1} — the players cannot leave arena {run.ArenaIndex}.");
                return;
            }

            if (AllLivingPlayersPastX(next.MinX + ArenaEntryMargin))
            {
                run.EnterNextArena();
                ApplyBounds();
            }
        }

        private bool NextStageReady =>
            _next != null && _next.IsReady && (RemoteStageReady == null || RemoteStageReady(_next.StageIndex));

        /// <summary>The clamp again, when something outside the runner changed what it depends on — the
        /// guest finishing a load.</summary>
        internal void RefreshBounds()
        {
            if (_current != null && _current.IsReady && !_replica && _current.Run.Phase != StagePhase.Complete)
            {
                ApplyBounds();
            }
        }

        /// <summary>Cross the exit line once the stage behind it is ready — or, on the chapter's
        /// last stage, as soon as everyone is through.</summary>
        private void TryLeaveStage()
        {
            // This can only ever fire because ApplyBounds clamps to this same Exit.X and
            // ArenaBounds.ClampHorizontal has no character-radius inset, so Mathf.Clamp rests a
            // player on the line bit-for-bit. Pad one site and not the other and the clamp stops
            // short of the line this reads: the stage sticks shut at the door, or the overrun
            // this commit removed comes back to make it reachable.
            bool ready = _next == null || NextStageReady;
            if (ready && _current.Exit != null && AllLivingPlayersPastX(_current.Exit.X))
            {
                FinishStage();
            }
        }

        /// <summary>The marker for the next arena the <em>run</em> believes in. A scene carrying
        /// more arena markers than the stage asset has arenas must not out-vote the asset
        /// (rule 2: gameplay lives in stage data, never in the scene).</summary>
        private ArenaMarker NextArena()
        {
            StageRun run = _current.Run;
            return run.ArenaIndex + 1 < run.Spec.ArenaCount ? _current.Arena(run.ArenaIndex + 1) : null;
        }

        private void SetHome(System.Func<int, Vector3> place)
        {
            IReadOnlyList<CharacterActor> actors = _driver.Characters.Ordered;
            for (int i = 0; i < actors.Count; i++)
            {
                actors[i].SetSpawnPoint(place(i));
            }
        }

        /// <summary>The clamp is the gate (D48): fighting holds the arena; an open gate reaches
        /// into the room or the next arena; the airlock reaches into the stage behind it.</summary>
        /// <remarks>
        /// Where nothing is ahead, the clamp stops at the exit line exactly, because that is where
        /// this stage's ground stops — a stage lays no floor past its own exit, so that the next
        /// stage's floor can begin there without two of them fighting over the same plane
        /// (<c>No_stage_scene_lays_ground_past_its_own_exit</c>). Any reach past the line is a walk
        /// onto nothing, and on a chapter's last stage it is permanent: the run goes
        /// <see cref="StagePhase.Complete"/> and the clamp is never revised again.
        /// </remarks>
        private void ApplyBounds()
        {
            StageRun run = _current.Run;
            ArenaMarker arena = _current.Arena(run.ArenaIndex);
            if (arena == null)
            {
                WarnOnce(ref _warnedClampStuck,
                    $"{name}: '{_current.Definition.name}' has no marker for arena "
                    + $"{run.ArenaIndex} — the clamp is stuck wherever it last was.");
                return;
            }

            float minX = arena.MinX;
            float maxX = arena.MaxX;
            ArenaMarker next = NextArena();
            switch (run.Phase)
            {
                case StagePhase.GateOpen:
                    CheckpointRoomMarker ahead = run.NextIsCheckpoint ? _current.RoomAfter(run.ArenaIndex) : null;
                    if (ahead != null)
                    {
                        maxX = ahead.MaxX;
                    }
                    else if (next != null)
                    {
                        maxX = next.MaxX;
                    }
                    else if (_current.Exit != null && !IsPlayingOut)
                    {
                        maxX = _current.Exit.X;
                    }

                    break;

                case StagePhase.AtCheckpoint:
                    // The cleared arena stays open behind them. Raising the floor to the room's
                    // edge would clamp — which is to say teleport — a partner still standing in
                    // that arena, the instant the other player stepped into the room.
                    if (next != null)
                    {
                        maxX = run.FlightAhead > 0 ? _current.RoomAfter(run.ArenaIndex).MaxX : next.MaxX;
                    }
                    else if (_current.Exit != null)
                    {
                        maxX = _current.Exit.X;
                    }

                    break;

                case StagePhase.Fighting:
                    // The arena alone: the fight begins the moment they cross into it.
                    break;
            }

            // The airlock (D48): once the next stage is standing behind the exit line, the clamp
            // reaches into its first arena, and walking out of this stage is simply walking. Its
            // floor is what makes that reach walkable, which is why this is the only thing allowed
            // to move the clamp past the exit — and why the condition is the same
            // ExitIsNext the preload uses, so a final arena an author gave no room hands over as
            // smoothly as one that ends in a checkpoint.
            if (ExitIsNext(run) && NextStageReady)
            {
                ArenaMarker landing = _next.Arena(0);
                if (landing != null)
                {
                    maxX = Mathf.Max(maxX, landing.MaxX);
                }
            }

            if (_roomBehind != null)
            {
                // Thrown out of it, the floor flies with the last of the living, and with it the camera, which lets go of a body left behind.
                minX = Mathf.Min(minX, run.Spec.Arenas[run.ArenaIndex].FlightSteps > 0 ? LivingSpan().Last - FloorBehind : _roomBehind.MinX);
            }

            _clampedPhase = run.Phase;
            _clampedArena = run.ArenaIndex;
            _driver.SetArena(new ArenaBounds(minX, maxX, arena.Bounds.GroundY));
        }

        private IEnumerable<CharacterActor> Living => _driver.Characters.Ordered.Where(knight => !knight.Condition.IsDown);

        /// <summary>Where the last and the first of the living are along the road. With nobody living, neither is past anything.</summary>
        private (float Last, float First) LivingSpan()
        {
            (float last, float first) = (float.MaxValue, float.MinValue);
            for (int i = 0; i < _driver.Characters.Ordered.Count; i++)
            {
                CharacterActor knight = _driver.Characters.Ordered[i];
                last = knight.Condition.IsDown ? last : Mathf.Min(last, knight.Position.x);
                first = knight.Condition.IsDown ? first : Mathf.Max(first, knight.Position.x);
            }

            return (last, first);
        }

        private bool AnyLivingPlayerPastX(float x) => LivingSpan().First >= x;

        private bool AllLivingPlayersPastX(float x) => AnyLivingPlayerPastX(x) && LivingSpan().Last >= x;

        /// <summary>
        /// Whether the couch is whole (D53): every player who is here is on their feet. Solo, it
        /// is the one player, and one player down is a wipe (D25), so this only ever decides
        /// anything with a partner on the couch.
        /// </summary>
        private bool CouchIsWhole() => _driver.Characters.Ordered.All(knight => !knight.Condition.IsDown);

        // ── The airlock ──────────────────────────────────────────────────────────────

        private void PreloadNextStage()
        {
            UnloadBehind();
            StageDefinition next = _chapter != null ? _chapter.StageAt(_current.StageIndex + 1) : null;
            if (next == null)
            {
                // The chapter's last stage: nothing behind the exit but the results screen.
                return;
            }

            if (_current.Exit == null)
            {
                Debug.LogError(
                    $"{name}: '{_current.Definition.name}' has no exit marker, so '{next.name}' "
                    + "has nowhere to begin and the chapter cannot go on.", this);
                return;
            }

            _next = new LoadedStage(
                next, new StageRun(next.ToRuntime(_tier), wonRoomsStayWon: _chapter.WonRoomsStayWon), _current.StageIndex + 1, _generation);
            StageLoadRequested?.Invoke(_next.StageIndex, false, _current.Exit.X, -1);
            BeginLoad(_next, _current.Exit.X);
        }

        private void FinishStage()
        {
            int finished = _current.StageIndex;
            _current.Run.EnterNextArena();
            StageCompleted?.Invoke(finished);
            RaiseReached(MomentKind.StageCompleted);

            if (_next == null)
            {
                StageDefinition ahead = _chapter != null ? _chapter.StageAt(finished + 1) : null;
                if (ahead != null)
                {
                    Debug.LogError(
                        $"{name}: stage {finished} was left behind but '{ahead.name}' never "
                        + "streamed in — the chapter is about to be reported finished with "
                        + "stages still in it.", this);
                }

                // The geometry stays under their feet: there is nowhere else to stand, and the
                // next launch unloads it. What ends here is the chapter, not the scene.
                ChapterCompleted?.Invoke();
                RaiseReached(MomentKind.ChapterCompleted);
                return;
            }

            // Hand over: the stage ahead becomes the stage, and the one behind goes with its
            // props, its markers, and its scene together.
            LoadedStage previous = _current;
            _current = _next;
            _next = null;
            StageHandedOver?.Invoke(_current.StageIndex);
            _preloadRequested = false;
            QuietAgain();
            _roomBehind = null;
            if (_spawner != null)
            {
                _spawner.ResetBrood();
            }

            SetHome(slot => _current.Spawn != null ? _current.Spawn.PositionFor(slot) : FallbackSpawn(slot));
            _driver.SetEncounter(EncounterInputs.From(_tier, _current.Run.Spec));
            ApplyBounds();
            LeaveBehind(previous);
        }

        /// <summary>The stage behind goes once this machine's camera has passed it, so the room the
        /// players just left never vanishes on screen (D48: no loading screen is ever shown).</summary>
        private void LateUpdate()
        {
            if (_behind != null && !_behind.Drawn.Any(ViewShows))
            {
                UnloadBehind();
                if (!_replica)
                {
                    // Out of sight and out of reach: the clamp never lets them back. The step after tells the guest.
                    foreach (Loot.DropPickup drop in _driver.Pickups.Where(drop => drop != null && drop.Position.x < _current.Arena(0).MinX))
                    {
                        Destroy(drop.gameObject);
                    }
                }
            }
        }

        private void LeaveBehind(LoadedStage stage)
        {
            UnloadBehind();
            if (stage == null)
            {
                return;
            }

            stage.Retire();
            _behind = stage;
        }

        private void UnloadBehind()
        {
            _behind?.Unload();
            _behind = null;
        }

        private bool ViewShows(Bounds drawn)
        {
            if (!(_view is UnityEngine.Object alive) || alive == null)
            {
                _view = null;
                foreach (MonoBehaviour candidate in FindObjectsByType<MonoBehaviour>())
                {
                    if (candidate is IStageView view)
                    {
                        _view = view;
                        break;
                    }
                }
            }

            return _view != null && _view.Shows(drawn);
        }

        /// <summary>The guest streams a stage the host asked for, at the same place.</summary>
        internal void ReplicaLoad(in LoadStageMessage load)
        {
            StageDefinition definition = _chapter != null ? _chapter.StageAt(load.StageIndex) : null;
            if (definition == null)
            {
                Debug.LogError($"{name}: the host streamed stage {load.StageIndex}, which this chapter does not have.", this);
                return;
            }

            if (load.IsLaunch)
            {
                _guestWakesAtChest = load.ResumeCheckpointArena >= 0;
                UnloadEverything();
                _current = new LoadedStage(
                    definition, new StageRun(definition.ToRuntime(_tier), load.ResumeCheckpointArena), load.StageIndex, _generation);

                // A late guest's launch stage stands where the host's airlocks slid it.
                BeginLoad(_current, load.Placed ? load.FirstArenaMinX : (float?)null);
                return;
            }

            UnloadBehind();
            _next?.Unload();
            _next = new LoadedStage(definition, new StageRun(definition.ToRuntime(_tier)), load.StageIndex, _generation);
            BeginLoad(_next, load.FirstArenaMinX);
        }

        /// <summary>The host walked through the airlock: the stage behind it becomes the guest's too.</summary>
        /// <returns>False while that stage is still loading here: a guest dropping in can be handed over before its load
        /// lands, and the hand-over waits for it rather than being lost.</returns>
        internal bool ReplicaHandOver(int stageIndex)
        {
            if (_next != null && _next.StageIndex == stageIndex && !_next.IsReady)
            {
                return false;
            }

            if (_next == null || _next.StageIndex != stageIndex)
            {
                Debug.LogWarning($"{name}: the host handed over to stage {stageIndex}, which is not loaded here.", this);
                return true;
            }

            LoadedStage previous = _current;
            _current = _next;
            _next = null;
            _guestWakesAtChest = false;
            _driver.SetEncounter(EncounterInputs.From(_tier, _current.Run.Spec));
            LeaveBehind(previous);
            return true;
        }

        internal void RaiseReached(MomentKind moment)
        {
            _guestWakesAtChest |= moment == MomentKind.CheckpointReached && CouchIsWhole();
            Reached?.Invoke(moment);
        }

        /// <summary>The music where <paramref name="x"/> is on this stage, or none while there is no stage.</summary>
        public SoundId MusicAt(float x)
        {
            if (_current == null || !_current.IsReady)
            {
                return SoundId.None;
            }

            return _current.Definition.MusicOf(ArenaAt(x));
        }

        /// <summary>By place and not by the run, which a guest's never moves.</summary>
        private int ArenaAt(float x)
        {
            int arena = 0;
            for (int i = 1; _current.Arena(i) != null && x >= _current.Arena(i).MinX; i++)
            {
                arena = i;
            }

            return arena;
        }

        /// <summary>The host's chapter ended: the guest's results — and its own save's credit for
        /// the chapter — follow it, through the same event the host's own results and save hear.</summary>
        internal void ReplicaChapterCompleted()
        {
            if (_replica)
            {
                ChapterCompleted?.Invoke();
            }
        }

        /// <summary>
        /// Where a late guest starts (D59): the stage under the players as a launch — placed where
        /// this machine put it, resuming at the room the run is standing in — the stage behind the airlock if one is on
        /// its way, and the room's respawn point for <paramref name="slot"/>. False unless the run is standing in a
        /// checkpoint room: a guest only ever arrives in one.
        /// </summary>
        internal bool TryDescribeForDropIn(
            int slot, out LoadStageMessage current, out LoadStageMessage? next, out Vector3 respawn)
        {
            current = default;
            next = null;
            respawn = default;
            if (_replica || _current == null || !_current.IsReady || _current.Run.Phase != StagePhase.AtCheckpoint)
            {
                return false;
            }

            StageRun run = _current.Run;
            CheckpointRoomMarker room = _current.RoomAfter(run.ArenaIndex);
            ArenaMarker first = _current.Arena(0);
            if (room == null || first == null)
            {
                return false;
            }

            current = new LoadStageMessage(_current.StageIndex, true, first.MinX, run.ArenaIndex, placed: true);
            if (_next != null && _current.Exit != null)
            {
                next = new LoadStageMessage(_next.StageIndex, false, _current.Exit.X, -1);
            }

            respawn = room.RespawnPosition + PartnerOffset(slot);
            return true;
        }

        // ── Wipes ────────────────────────────────────────────────────────────────────

        /// <summary>The driver already stood everyone back up at their spawn point (the last
        /// room's respawn) and the spawner already cleared its brood; the run rewinds and the
        /// clamp follows (D49). A wipe in the airlock leaves the preloaded next stage where it
        /// is — the run has nothing to rewind there and says so by not moving.</summary>
        private void OnAttemptReset()
        {
            if (_current == null || !_current.IsReady || _current.Run.Phase == StagePhase.Complete)
            {
                return;
            }

            int checkpoint = _current.Run.ResetToCheckpoint();
            QuietAgain();
            _roomBehind = _current.RoomAfter(checkpoint);
            ApplyBounds();
        }

        private void OnEnemyDied(EnemyActor beaten)
        {
            if (_current == null)
            {
                return;
            }

            // Counted in before the beaten one is counted out, so the gate never sees an empty arena between them.
            int pieces = SpawnPieces(beaten);
            if (pieces > 0)
            {
                _current.Run.OnEnemiesSpawned(pieces);
            }

            _current.Run.OnEnemyDied();
            if (_current.Run.Phase == StagePhase.GateOpen)
            {
                _driver.NoteFightWon();
            }
        }

        /// <summary>What a beaten enemy comes apart into, as its data says; the one that fell on the gate stays whole. The guest needs no word of it: its
        /// pictures of the arena simply hold the pieces where they held the whole.</summary>
        private int SpawnPieces(EnemyActor beaten)
        {
            int slot = SlotOf(beaten.Definition.SplitsInto);
            return slot < 0 || _current.Run.Alive >= MaxAlive || _current.Run.FallAhead > 0
                ? 0
                : _spawner.Split(beaten, EnemyHealth, _tier.DamageMultiplier, _current.StageIndex, slot);
        }

        /// <summary>Starts an enemy growing into its next size. False if it is dying or growing already, or has no next size
        /// in this stage.</summary>
        public bool Grow(EnemyActor enemy)
        {
            bool starts = CanGrow(enemy);
            if (starts)
            {
                enemy.StartGrowing();
            }

            return starts;
        }

        internal bool CanGrow(EnemyActor enemy) =>
            !_replica && SlotOf(enemy.Definition.GrowsInto) >= 0 && !enemy.IsDepleted && enemy.Phase != EnemyPhase.Growing;

        /// <summary>Swaps one that has finished growing, or two that have met, for the next size, one a step, so the gate's
        /// count and the guest's picture hold the new one where they held the old.</summary>
        private void StepSizes()
        {
            IReadOnlyList<SimTarget> targets = _driver.Targets.Ordered;
            for (int i = 0; i < targets.Count; i++)
            {
                if (!(targets[i] is EnemyActor enemy) || enemy.SwellFraction < 1f || enemy.IsArriving)
                {
                    continue;
                }

                EnemyActor other = enemy.Phase == EnemyPhase.Merging ? enemy.OtherHalf : enemy;
                if (other == null || Vector3.Distance(enemy.Position, other.Position) > 2f * enemy.BodyRadius)
                {
                    continue;
                }

                _spawner.Grow(
                    enemy, other, EnemyHealth, _tier.DamageMultiplier, _current.StageIndex,
                    SlotOf(enemy.Definition.GrowsInto));
                Destroy(enemy.gameObject);
                if (other != enemy)
                {
                    Destroy(other.gameObject);
                    _current.Run.OnEnemyDied();
                }

                return;
            }
        }

        /// <summary>Sets the nearest two of one size that are left alone walking to each other.</summary>
        private void MergeTheNearest()
        {
            EnemyActor one = null;
            EnemyActor two = null;
            float nearest = float.MaxValue;
            int patience = _tier.Twist == Twist.Joining ? EnemyBrain.SoonAloneSteps : EnemyBrain.LeftAloneSteps;
            IReadOnlyList<SimTarget> targets = _driver.Targets.Ordered;
            for (int i = 0; i < targets.Count; i++)
            {
                for (int j = i + 1; j < targets.Count; j++)
                {
                    float apart = Vector3.Distance(targets[i].Position, targets[j].Position);
                    if (apart < nearest && targets[i] is EnemyActor first && targets[j] is EnemyActor second
                        && first.IsLeftAlone(patience) && second.IsLeftAlone(patience) && first.Definition == second.Definition)
                    {
                        (one, two, nearest) = (first, second, apart);
                    }
                }
            }

            if (one != null && SlotOf(one.Definition.GrowsInto) >= 0)
            {
                one.StartMerging(two);
                two.StartMerging(one);
            }
        }

        private int SlotOf(EnemyDefinition size) => size != null && _current != null ? _current.Definition.IndexOf(size) : -1;

        // ── Lifecycle ────────────────────────────────────────────────────────────────

        private void OnEnable()
        {
            _driver = SimulationDriver.Find(_driver);

            if (_spawner == null)
            {
                _spawner = FindAnyObjectByType<EnemySpawner>();
            }

            if (_driver == null)
            {
                Debug.LogError($"{name}: no SimulationDriver — no stage can run.", this);
                return;
            }

            _driver.Stepped += OnStepped;
            _driver.EnemyDied += OnEnemyDied;
            _driver.AttemptReset += OnAttemptReset;

            _replica = NetSession.RoleOf(Session.GameSession.Find()) == NetRole.Guest;
            if (_replica)
            {
                // The guest runs no stage of its own: it takes the chapter and tier the host launched and
                // waits to be told which stage scenes to stream.
                Session.GameSession launched = Session.GameSession.Find();
                TierSpec[] tiers = TierDefinition.ToRuntime(_tiers);
                _chapter = launched != null ? launched.Chapter : null;
                _driver.Trials = _chapter != null ? _chapter.Trials : default;
                _tierIndex = Mathf.Clamp(launched != null ? launched.TierIndex : 0, 0, Mathf.Max(0, tiers.Length - 1));
                _tier = tiers[_tierIndex].With(Twisted);
                return;
            }

            if (_current != null)
            {
                if (_current.IsReady)
                {
                    // A stage the players are standing in the middle of. Relaunching it here
                    // would throw away the fight they are half-way through to fix nothing.
                    return;
                }

                // A plan whose scene never landed and that OnDisable did not get to discard.
                // Take its resume point; the relaunch below unloads the plan on its way past.
                _resumeStageIndex = _current.StageIndex;
                _resumeCheckpointArena = _current.Run.CheckpointArena;
            }

            if (_chapter != null && _resumeStageIndex >= 0)
            {
                // A launch OnDisable abandoned before its scene landed. Resume it where D49 says
                // a lost attempt resumes: the last checkpoint room reached, or the stage's own
                // spawn when there was none. This outranks the session: an interrupted run in
                // this scene is further along than the request that started it.
                Launch(_chapter, _resumeStageIndex, _tierIndex, _resumeCheckpointArena);
                return;
            }

            // Three sources, in order of how much they know. A run already under way (above); the
            // front door's request, which is what a real boot arrives with (D51); and the
            // authored fallback, which is what pressing Play in this scene with no session gets.
            Session.GameSession session = Session.GameSession.Find();
            if (session != null && session.Chapter != null)
            {
                Launch(session.Chapter, session.StageIndex, session.TierIndex, session.ResumeCheckpointArena);
            }
            else if (_defaultChapter != null)
            {
                Launch(_defaultChapter, 0, _defaultTierIndex);
            }
        }

        private void OnDisable()
        {
            if (_driver != null)
            {
                _driver.Stepped -= OnStepped;
                _driver.EnemyDied -= OnEnemyDied;
                _driver.AttemptReset -= OnAttemptReset;
            }

            // Two halves, and the second is what makes the first survivable.
            //
            // The generation moves on so a scene still in flight belongs to nobody and unloads
            // itself when it lands. Destroying the runner was already covered by the null check in
            // BeginLoad; disabling it was not, and a load landing after this point adopted a
            // scene, spawned its props and teleported both players while this was unsubscribed
            // from every step that would have made sense of it.
            _generation++;

            // But abandoning the load does not abandon the plan that asked for it, and a stage
            // that never became ready is a plan with nothing behind it. Left in place it is
            // permanent and silent: a _current that is never ready means IsStageLoaded is false
            // and OnStepped bails every frame with nothing logged, and a _next that is never
            // ready means TryLeaveStage's guard never passes and the players stand at the door
            // of a finished stage forever. So discard them, and let OnEnable relaunch.
            UnloadBehind();

            if (_current != null && !_current.IsReady)
            {
                _resumeStageIndex = _current.StageIndex;
                _resumeCheckpointArena = _current.Run.CheckpointArena;
                _current.Unload();
                _current = null;
            }

            if (_next != null && !_next.IsReady)
            {
                _next.Unload();
                _next = null;

                // Released with it, or the airlock has already spent its one request and can
                // never ask for that stage again.
                _preloadRequested = false;
            }
        }

        private void UnloadEverything()
        {
            // Bumped first: a scene still in flight belongs to the launch being abandoned, and
            // the generation is how its completion learns that.
            _generation++;
            UnloadBehind();
            _next?.Unload();
            _next = null;
            _current?.Unload();
            _current = null;

            _roomBehind = null;
            _preloadRequested = false;
            _resumeStageIndex = -1;
            _resumeCheckpointArena = -1;
            _clampedPhase = default;
            _clampedArena = -1;
            _warnedBrokenSpawn = false;
            _warnedCannotLeaveArena = false;
            _warnedClampStuck = false;
        }

        private void WarnOnce(ref bool alreadyWarned, string message)
        {
            if (alreadyWarned)
            {
                return;
            }

            alreadyWarned = true;
            Debug.LogError(message, this);
        }

        /// <summary>Side by side rather than inside each other, so two players standing up at
        /// one respawn point do not have to push apart first.</summary>
        private static Vector3 PartnerOffset(int slot) => new Vector3(slot * 1.2f - 0.6f, 0f, 0f);

        /// <summary>Where players go in a stage scene that forgot its spawn marker: just inside
        /// the first arena, so at least the stage is playable while someone fixes the scene.</summary>
        private Vector3 FallbackSpawn(int slot) =>
            new Vector3(_current.OffsetX + AuthoredFirstArenaMinX + 3f + slot, 0f, 0f);
    }
}
