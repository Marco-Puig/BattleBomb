using System;
using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Items;
using BattleBomb.Core.Loot;
using BattleBomb.Core.Movement;
using BattleBomb.Core.Players;
using BattleBomb.Core.Simulation;
using BattleBomb.Core.Spatial;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Loot;
using BattleBomb.Gameplay.Players;
using BattleBomb.Gameplay.World;
using BattleBomb.Gameplay.World.Markers;
using UnityEngine;

namespace BattleBomb.Gameplay.Simulation
{
    /// <summary>
    /// Pumps the fixed-step simulation. It is the only thing that reads <c>Time</c>: it converts real
    /// time into whole steps, samples every player's command for each step, and announces the step.
    /// Presentation reads <see cref="Alpha"/> to interpolate between them (D10).
    /// </summary>
    /// <remarks>
    /// Not a singleton. A scene has one, and things that need it hold a reference.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class SimulationDriver : MonoBehaviour, IPlayerRegistryHost
    {
        [Tooltip("Simulation steps per second. Changing this changes game feel — it is a design value, not a perf dial.")]
        [SerializeField] private int _stepsPerSecond = SimulationClock.DefaultStepsPerSecond;

        [Tooltip("Steps a single frame may run before time is dropped, so a hitch cannot spiral.")]
        [SerializeField] private int _maxStepsPerFrame = SimulationClock.DefaultMaxStepsPerFrame;

        [Tooltip("Loot seed with no session (the bare scene, the smoke suites). A launch draws its own (F3).")]
        [SerializeField] private int _lootSeed = 1;

        [Tooltip("Combat seed with no session (the bare scene, the smoke suites). A launch draws its own (F3).")]
        [SerializeField] private int _combatSeed = 2;

        [Tooltip("Spawn seed with no session (the bare scene, the smoke suites). A launch draws its own (F3).")]
        [SerializeField] private int _spawnSeed = 3;

        [Tooltip("The authored ladder and drop-kind weights (D33). Empty runs Core's paper defaults.")]
        [SerializeField] private QualityLadder _qualityLadder;

        [Tooltip("Everything the generator may drop (D35). A new item is a new asset here, never code.")]
        [SerializeField] private ItemDefinition[] _itemCatalog;

        [Tooltip("Every element in play (D38). A new element is a new asset here — never code.")]
        [SerializeField] private ElementDefinition[] _elementCatalog;

        [Tooltip("How often an enemy that rolls its element comes up with none. One in five is as often as each of four.")]
        [Range(0f, 1f)]
        [SerializeField] private float _noElementShare = 0.2f;

        private const float ProjectileRadius = 0.6f;
        private const float ProjectileKnockback = 4f;
        private const int ProjectileHitstop = 2;
        private const int ProjectileLifeSteps = 240;
        private const float PlayerShotKnockback = 3f;
        private const int PlayerShotHitstop = 1;
        private const float PlayerShotAimRangeX = 14f;

        /// <summary>D28's turn-taking: melee attackers allowed on one player at once (paper value).
        /// Brutes never wait, so the real ceiling a player faces is this plus the brutes.</summary>
        private const int MaxMeleeAttackersPerTarget = 1;

        /// <summary>Bowling, on trial: how much faster a finisher or a killing blow throws a body, what the body it meets takes for every
        /// point of the thrower's weapon scale, the share of its speed that one takes over, and how slow it no longer bowls.</summary>
        private const float BowlThrow = 1.8f;
        private const float BowlDamage = 4f;
        private const float BowlPasses = 0.6f;
        private const float BowlSlowest = 3f;

        /// <summary>The second wind, on trial: how long a knight alone on the floor has to get up.</summary>
        private const int SecondWindSteps = 360;

        /// <summary>Narrower than nothing: whoever is inside another is in nobody's way.</summary>
        private const float NoRoom = -100f;

        /// <summary>Steps everyone stays down before the sandbox resets (paper value).</summary>
        private const int AttemptResetBeatSteps = 120;

        /// <summary>Planar reach of a grab, and of the drop's inspect panel (D23/D30, paper value).</summary>
        public const float GrabRadius = 0.9f;

        /// <summary>A cast leaves the element's full mark; a weapon infusion is a rolled share of it.</summary>
        private const float CastSourceScale = 1f;

        private readonly PlayerRegistry _players = new PlayerRegistry();
        private readonly Dictionary<int, PlayerCommand> _commands = new Dictionary<int, PlayerCommand>();
        private readonly List<Vector3> _candidatePositions = new List<Vector3>();
        private readonly List<Component> _candidateOwners = new List<Component>();
        private int _enemyCandidates;
        private readonly List<int> _hitIndices = new List<int>();
        private readonly List<Vector3> _playerPositions = new List<Vector3>();
        private readonly List<bool> _playerDowned = new List<bool>();
        private readonly List<bool> _playerOutOfReach = new List<bool>();
        private readonly List<int> _attackTokens = new List<int>();
        private int _windLeft;
        private readonly List<ProjectileState> _projectiles = new List<ProjectileState>();

        /// <summary>Whom each bolt that goes on through bodies has hit. A bolt is known by whose it is and the frame its life ends on.</summary>
        private readonly HashSet<(int Bolt, SimTarget Body)> _struck = new HashSet<(int, SimTarget)>();
        private readonly List<EnemyActor> _dying = new List<EnemyActor>();
        private readonly Dictionary<int, LocalPlayerRequests> _localRequests = new Dictionary<int, LocalPlayerRequests>();
        private readonly List<PlayerRequest> _remoteRequests = new List<PlayerRequest>();
        private readonly List<PlayerRequest> _requestScratch = new List<PlayerRequest>();

        private SimulationClock _clock;

        /// <summary>The guest's driver (D58): it samples and sends its own player's commands and
        /// draws what the host sends, and never runs <see cref="RunStep"/>.</summary>
        private bool _replica;
        private AttemptCountdown _attempt;
        private int _wonAt = -1;
        private DeterministicRandom _lootRng;
        private DeterministicRandom _combatRng;
        private DeterministicRandom _spawnRng;

        /// <summary>The run's seeds when a launch supplied them; null runs the authored constants.
        /// Lost on a mid-play domain reload, like the session's copy (editor only).</summary>
        private RunSeeds? _runSeeds;

        /// <summary>Debug rolls within one frame must differ, or a grant hands out clones.</summary>
        private int _debugRollCounter;
        private readonly List<ItemSpec> _itemSpecs = new List<ItemSpec>();
        private readonly ItemIconLibrary _itemIcons = new ItemIconLibrary();

        /// <summary>Definition id → icon, for the screens. Empty until <c>OnEnable</c> has run.</summary>
        public ItemIconLibrary ItemIcons => _itemIcons;
        private QualityTable _qualityTable;
        private DropWeights _dropWeights;
        private ElementCatalog _elements = ElementCatalog.Empty;

        /// <summary>tier × stage, set by the stage runner (D50). Every loot roll, level stamp,
        /// and climate lookup reads this; nothing on the scene competes with it.</summary>
        private EncounterInputs _encounter = EncounterInputs.Default;
        private bool _encounterSet;
        private bool _warnedMissingEncounter;

        /// <summary>
        /// The tier × stage row every roll in this machine prices against (D50). Falls back to
        /// <see cref="EncounterInputs.Default"/> before a stage has set one, and says so once.
        /// </summary>
        /// <remarks>
        /// The same guard <see cref="Bounds"/> carries, and it is here for the sharper version of
        /// the same reason. A missing arena is at least visible — the players are penned into
        /// somebody else's ten units. A missing encounter is not: the default is a perfectly
        /// plausible level-1 row, so a path that forgot to call <see cref="SetEncounter"/> would
        /// hand back a game that merely rolls the wrong numbers, which is the harder kind of bug
        /// to find. The warning is what makes it the obvious kind.
        /// </remarks>
        public EncounterInputs Encounter
        {
            get
            {
                if (_encounterSet)
                {
                    return _encounter;
                }

                if (!_warnedMissingEncounter)
                {
                    _warnedMissingEncounter = true;
                    Debug.LogWarning(
                        $"{name}: no stage has set an encounter yet — using EncounterInputs.Default.", this);
                }

                return EncounterInputs.Default;
            }
        }

        internal void SetEncounter(in EncounterInputs encounter)
        {
            _encounter = encounter;
            _encounterSet = true;
        }

        /// <summary>D41's pair table. Empty: no pairs are authored yet.</summary>
        private ReactionTable _reactions = ReactionTable.Empty;

        /// <summary>D22's elite modifier, on Core's paper numbers until a chapter authors them.</summary>
        private readonly EliteRules _eliteRules = EliteRules.Default;

        /// <summary>What an elite can be seen to hold, and therefore what it can drop (D22).</summary>
        private static readonly ItemSlot[] EliteItemSlots =
        {
            ItemSlot.Helmet,
            ItemSlot.Chest,
            ItemSlot.Boots,
            ItemSlot.Weapon,
        };
        private readonly List<DropPickup> _pickups = new List<DropPickup>();
        private int _nextPickupId;
        private readonly Dictionary<int, int> _grabCounts = new Dictionary<int, int>();
        private readonly Dictionary<int, ItemInstance> _bestFinds = new Dictionary<int, ItemInstance>();
        private readonly Dictionary<int, RunTally> _tallies = new Dictionary<int, RunTally>();

        /// <summary>Who has taken the boss's own item since it last fell: there is one each.</summary>
        private readonly HashSet<int> _tookSignature = new HashSet<int>();

        /// <summary>Steps a refused grab stays worth showing — long enough to read, short
        /// enough to feel like a rebuke (D43).</summary>
        private const int RefusalFlashSteps = 90;

        /// <summary>Per player, steps left on the "sack full" refusal (D43).</summary>
        private readonly Dictionary<int, int> _refusedGrabs = new Dictionary<int, int>();
        private readonly List<int> _refusalScratch = new List<int>();

        /// <summary>Chests and shopkeepers in the scene (D42), registered like every other actor.</summary>
        private readonly List<WorldInteractable> _interactables = new List<WorldInteractable>();

        /// <summary>What each open screen was opened on, for presentation to frame.</summary>
        private readonly Dictionary<int, WorldInteractable> _openSources =
            new Dictionary<int, WorldInteractable>();

        private readonly Dictionary<int, InteractionKind> _openScreens =
            new Dictionary<int, InteractionKind>();
        private readonly List<int> _screenScratch = new List<int>();
        private readonly List<Vector3> _bodyPositions = new List<Vector3>();
        private readonly List<Vector3> _bodyVelocities = new List<Vector3>();
        private readonly List<float> _bodyRadii = new List<float>();
        private readonly List<Vector3> _bodyPushes = new List<Vector3>();

        /// <summary>Raised once per simulation step, with that step's frame number.</summary>
        public event Action<int> Stepped;

        /// <summary>Raised on a replica driver once per local step, after this machine's commands are
        /// sampled and before <see cref="Stepped"/> — where the guest sends its command and applies
        /// what the host sent.</summary>
        internal event Action<int> ReplicaStepping;

        /// <summary>This machine draws the host's world and simulates none of it (D58). Read from what the scene was
        /// built as, not from the connection: a guest who leaves mid-match still stands in a picture.</summary>
        public bool IsReplica => _replica;

        /// <summary>
        /// Online (D60): a guest is in the world with the host — the host's half sets it while one is bound, the
        /// guest's half for the guest's own machine. Nothing pauses; a menu stands its own player idle instead. A solo
        /// host whose game is open to friends, with nobody joined yet, is not online.
        /// </summary>
        public bool IsOnline { get; internal set; }

        /// <summary>Set by the binder in <c>Awake</c>, before the first frame.</summary>
        internal void EnterReplicaMode() => _replica = true;

        /// <summary>
        /// Online, the host's first step waits until the guest has the launch stage loaded:
        /// nothing is running yet, so waiting costs nobody anything, and it means the
        /// guest never arrives in a fight already under way. The host's menus stay live throughout,
        /// so a guest that never finishes loading cannot trap it.
        /// </summary>
        public bool HoldForPeer { get; internal set; }

        /// <summary>Raised inside the fixed step for every landed hit (D20/D21 feedback).</summary>
        public event Action<HitEvent> HitLanded;

        /// <summary>Raised inside the fixed step when the failed attempt resets the sandbox — the
        /// spawner answers by restarting its encounter.</summary>
        public event Action AttemptReset;

        /// <summary>The attempt-over beat is running: everyone is down, the reset is counting.</summary>
        public bool AttemptEnding => AttemptStepsAllDown > 0;

        /// <summary>Raised inside the fixed step when an enemy's dying beat ends.</summary>
        public event Action<EnemyActor> EnemyDied;

        /// <summary>Raised inside the step when a drop appears — the host sends it, with its item.</summary>
        internal event Action<DropPickup> PickupSpawned;

        /// <summary>Raised inside the step when a drop leaves the world — grabbed, swept, or cleared by a
        /// wipe — so the host can tell the guest it is gone: snapshots carry no drops. The drop may
        /// already be destroyed.</summary>
        internal event Action<DropPickup> PickupRemoved;

        /// <summary>
        /// Where a player's menu actions go on this machine. The guest's
        /// half sets it so its own player's requests cross the wire; null — everywhere else — runs them
        /// here, now.
        /// </summary>
        internal Func<int, IPlayerRequests> RequestRoute { get; set; }

        /// <summary>Raised inside the host's step for every remote request it ran, with what happened.</summary>
        internal event Action<PlayerRequest, RequestOutcome> RemoteRequestAnswered;

        /// <summary>This player's menu actions: run here and now, or — a guest's own player — sent to the host.</summary>
        public IPlayerRequests RequestsFor(int playerIdValue)
        {
            IPlayerRequests routed = RequestRoute?.Invoke(playerIdValue);
            if (routed != null)
            {
                return routed;
            }

            if (!_localRequests.TryGetValue(playerIdValue, out LocalPlayerRequests local))
            {
                local = new LocalPlayerRequests(this, playerIdValue);
                _localRequests[playerIdValue] = local;
            }

            return local;
        }

        /// <summary>
        /// A screen's way out — B, Start, the pointer's close. It closes here at once; on a guest the host is
        /// told as well, because the host's copy of the screen is what keeps the body standing idle (D42).
        /// </summary>
        public void RequestClose(int playerIdValue)
        {
            CloseScreen(playerIdValue);
            if (_replica)
            {
                RequestsFor(playerIdValue).Send(PlayerRequest.CloseScreen(), null);
            }
        }

        /// <summary>This player's bag, or null when nobody by that id is in the world.</summary>
        public PlayerInventory InventoryOf(int playerIdValue)
        {
            CharacterActor actor = Characters.ById(playerIdValue);
            return actor != null ? actor.GetComponent<PlayerInventory>() : null;
        }

        /// <summary>Whose menu acted last on this machine: on a couch two of them share one purse.</summary>
        public int LastAsked { get; internal set; }

        /// <summary>A remote player's request, for the host's next step to run.</summary>
        internal void QueueRemoteRequest(in PlayerRequest request) => _remoteRequests.Add(request);

        /// <summary>The guest left (D61): what they asked for and were never answered leaves with them, never to run on
        /// whoever takes the seat next.</summary>
        internal void DropRemoteRequests() => _remoteRequests.Clear();

        /// <summary>
        /// Debug only: rolls one authored definition at a quality floor, for the test grant to
        /// hand over. It draws from its own stream so testing a weapon never shifts the loot the
        /// fight would have dropped.
        /// </summary>
        public ItemInstance RollDebugItem(int definitionId, float qualityScore)
        {
            _debugRollCounter++;
            var rng = new DeterministicRandom(
                (uint)(Frame * 2654435761u + 17u) + (uint)(_debugRollCounter * 2246822519u));
            ItemGenerator.Roll(rng, Rolling(qualityScore).WithSignature(definitionId, QualityRank.Nothing), out ItemInstance item);
            return item;
        }

        /// <summary>What a roll here and now draws from.</summary>
        private GenerationContext Rolling(float quality) =>
            new GenerationContext(quality, Encounter.LevelStamp, _itemSpecs, _qualityTable, _dropWeights, _elements.Ids);

        /// <summary>The seeds the three streams started from this run — for a bug report, and for tests.</summary>
        public RunSeeds Seeds { get; private set; }

        /// <summary>
        /// Starts the three streams from this run's seeds. The binder passes the session's —
        /// drawn fresh at every launch — and a host passes its own (D58). Without a call the
        /// serialized constants run, which is what keeps the sessionless smoke suites deterministic.
        /// Safe before or after <c>OnEnable</c>.
        /// </summary>
        internal void UseSeeds(in RunSeeds seeds)
        {
            _runSeeds = seeds;
            if (_clock != null)
            {
                SeedStreams();
            }
        }

        private void SeedStreams()
        {
            Seeds = _runSeeds ?? new RunSeeds((uint)_lootSeed, (uint)_combatSeed, (uint)_spawnSeed);
            _lootRng = new DeterministicRandom(Seeds.Loot);
            _combatRng = new DeterministicRandom(Seeds.Combat);
            _spawnRng = new DeterministicRandom(Seeds.Spawn);
        }

        /// <summary>
        /// The spawner's question at spawn time (D22): is this one an elite, and if so what is it
        /// wearing? Rolling the gear now — not at death — is what lets the body advertise its own
        /// reward, and both draws come off the spawn stream so an elite never shifts the loot an
        /// ordinary kill would have produced.
        /// </summary>
        internal bool RollEliteSpawn(bool isSure, out ItemInstance carried)
        {
            carried = default;
            _spawnRng = _eliteRules.Roll(_spawnRng, out bool isElite, Encounter.Twist == Twist.Armoured);
            isElite |= isSure;
            if (!isElite)
            {
                return false;
            }

            _spawnRng = _spawnRng.NextFloat(out float spread);

            // It drops what is seen inside it (D22), so the roll is forced into a slot worth seeing there.
            _spawnRng = _spawnRng.NextIndex(EliteItemSlots.Length, out int slot);

            _spawnRng = ItemGenerator.Roll(_spawnRng, RollingElite(spread, EliteItemSlots[slot]), out carried);
            return true;
        }

        private GenerationContext RollingElite(float spread, ItemSlot slot) =>
            Rolling((DropRoll.SpreadMin + spread) * Encounter.LootProgress * Encounter.LootDifficulty * _eliteRules.QualityBonus).WithForcedSlot(slot);

        /// <summary>The element one enemy takes as it appears, or none. The host rolls it and the guest is told.</summary>
        internal ElementId? RollElement()
        {
            _spawnRng = _elements.Roll(_spawnRng, _noElementShare, out ElementId element);
            return element;
        }

        /// <summary>
        /// D44's gamble, run against the authored catalog. The driver owns the streams and the
        /// catalog, so the reroll is deterministic and the inventory stays a pure rulebook.
        /// </summary>
        internal void RunCombine(
            Inventory inventory, int firstIndex, int secondIndex, out CombineResult result) =>
            _lootRng = inventory.TryCombine(_lootRng, firstIndex, secondIndex, Rolling(0f), out result);

        /// <summary>
        /// The same gamble, taken to the end of the pile. One context and one stream for the whole
        /// run, so a bulk press replays exactly like the presses it stands in for.
        /// </summary>
        internal void RunCombineAll(Inventory inventory, int anchorIndex, out CombineRun run) =>
            _lootRng = inventory.CombineAll(_lootRng, anchorIndex, Rolling(0f), out run);

        /// <summary>Pieces the shopkeeper offers per visit (D43's "3–4 rolled gear pieces").</summary>
        public const int RackSize = 4;

        /// <summary>
        /// Each player's shopkeeper rack while their shop is open (D43):
        /// rolled from the loot stream when the visit opens, emptied slot by slot as it is bought from, gone
        /// when the visit ends. The simulation's, not the screen's — a screen may be rebuilt, and online the
        /// screen is on another machine.
        /// </summary>
        private readonly Dictionary<int, List<ItemInstance>> _racks = new Dictionary<int, List<ItemInstance>>();

        private static readonly List<ItemInstance> NoRack = new List<ItemInstance>();

        /// <summary>A player's rack was rolled, bought from, or cleared.</summary>
        public event Action<int> RackChanged;

        /// <summary>This player's rack for the visit, or empty when no shop is open for them.</summary>
        public IReadOnlyList<ItemInstance> RackFor(int playerIdValue) =>
            _racks.TryGetValue(playerIdValue, out List<ItemInstance> rack) ? rack : NoRack;

        /// <summary>
        /// Buying from the rack (D43): the piece in that slot, at the buyer's own price for it. The sack's
        /// refusal refunds nothing because nothing was taken; the slot empties only once the piece is in.
        /// </summary>
        internal RequestOutcome BuyFromRack(int playerIdValue, int slot, PlayerInventory bag)
        {
            if (bag == null || !_racks.TryGetValue(playerIdValue, out List<ItemInstance> rack)
                || slot < 0 || slot >= rack.Count)
            {
                return RequestOutcome.No(RequestRefusal.Refused);
            }

            ItemInstance piece = rack[slot];
            int price = bag.Inventory.Prices.BuyPrice(piece);
            if (!bag.RequestBuy(piece, price))
            {
                return RequestOutcome.No(RequestRefusal.Refused);
            }

            rack.RemoveAt(slot);
            RackChanged?.Invoke(playerIdValue);
            return RequestOutcome.Done(price);
        }

        /// <summary>
        /// A visit's rack: a handful of generator-rolled pieces at current progress quality, rolled fresh
        /// per visit from the loot stream — exactly the draws the chest screen made before the rack moved
        /// here, at the same moment, which is what keeps the couch's loot sequence unchanged.
        /// </summary>
        private void RollRack(int playerIdValue)
        {
            List<ItemInstance> rack = EmptyRack(playerIdValue);
            for (int i = 0; i < RackSize; i++)
            {
                _lootRng = _lootRng.NextFloat(out float spread);
                float quality = (DropRoll.SpreadMin + spread) * Encounter.LootProgress * Encounter.LootDifficulty;
                _lootRng = ItemGenerator.Roll(_lootRng, Rolling(quality), out ItemInstance rolled);
                if (!rolled.IsEmpty)
                {
                    rack.Add(rolled);
                }
            }

            RackChanged?.Invoke(playerIdValue);
        }

        private List<ItemInstance> EmptyRack(int playerIdValue)
        {
            if (!_racks.TryGetValue(playerIdValue, out List<ItemInstance> rack))
            {
                _racks[playerIdValue] = rack = new List<ItemInstance>(RackSize);
            }

            rack.Clear();
            return rack;
        }

        private void ClearRack(int playerIdValue)
        {
            if (_racks.Remove(playerIdValue))
            {
                RackChanged?.Invoke(playerIdValue);
            }
        }

        /// <summary>Every drop enters the world here, with a launch-unique id, so the host can tell the
        /// guest about it once and name it in every snapshot after.</summary>
        private void SpawnPickup(Vector3 at, in ItemInstance item)
        {
            DropPickup pickup = DropPickup.Spawn(at, item, ++_nextPickupId, _itemIcons);
            _pickups.Add(pickup);
            PickupSpawned?.Invoke(pickup);
        }

        /// <summary>
        /// Debug and tests only: puts a drop on the ground without a kill behind it. The smoke
        /// suite (D45) needs a drop to exist deterministically — a real kill only drops on a
        /// chance roll, and a tripwire that fires at random is not a tripwire.
        /// </summary>
        public void SpawnDebugDrop(Vector3 position, in ItemInstance item)
        {
            if (item.IsEmpty)
            {
                return;
            }

            SpawnPickup(position, item);
        }

        /// <summary>
        /// Tests and debug only: everyone down at once, so the wipe path (D49) can be walked
        /// deterministically. A real wipe needs a fight, and the chapter tripwire (D45) runs with
        /// spawns off on purpose — an encounter underneath it would stagger the player mid-press
        /// and make a stray grunt and a genuine break look like the same red.
        /// </summary>
        public void DebugDownPlayers()
        {
            IReadOnlyList<CharacterActor> actors = Characters.Ordered;
            for (int i = 0; i < actors.Count; i++)
            {
                actors[i].DebugDown();
            }
        }

        /// <summary>
        /// Debug and tests only: one named player goes down while the rest keep playing. Not the
        /// same event as <see cref="DebugDownPlayers"/> at all — everyone down is a wipe, and one
        /// down is a body on the floor with a partner still standing over it, which is the state
        /// half of co-op's rules are about (D49's room, the revive, the XP a downed player does
        /// not earn). The smoke suite (D45) needs to reach it deterministically, and a real one
        /// takes a fight the tripwire deliberately runs without.
        /// </summary>
        public void DebugDownPlayer(int playerIdValue)
        {
            CharacterActor actor = Characters.ById(playerIdValue);
            if (actor == null)
            {
                Debug.LogWarning($"{name}: no player {playerIdValue} to put down.", this);
                return;
            }

            actor.DebugDown();
        }

        /// <summary>Drops this player has grabbed (D23) — the HUD's proof the loop works.</summary>
        public int GrabCountFor(int playerIdValue) =>
            _grabCounts.TryGetValue(playerIdValue, out int count) ? count : 0;

        /// <summary>The best gear this player took up in this run, the latest of equals. A guest hears of it at the chapter's end.</summary>
        public bool TryGetBestFind(int playerIdValue, out ItemInstance find) => _bestFinds.TryGetValue(playerIdValue, out find);

        internal void NoteFind(int playerIdValue, in ItemInstance item)
        {
            if (!item.IsConsumable && (!TryGetBestFind(playerIdValue, out ItemInstance best) || item.Quality >= best.Quality))
            {
                _bestFinds[playerIdValue] = item;
            }
        }

        /// <summary>What this player did in this run. The host counts, and a guest hears of it at the chapter's end.</summary>
        public RunTally TallyOf(int playerIdValue) => _tallies.TryGetValue(playerIdValue, out RunTally tally) ? tally : default;

        internal void ApplyReplicaTally(int playerIdValue, in RunTally tally) => _tallies[playerIdValue] = tally;

        private void Count(CharacterActor actor, int pickedUp = 0, int swallowed = 0, int shoved = 0, float hit = 0f)
        {
            RunTally tally = TallyOf(actor.PlayerId.Value);
            tally.FriendsPickedUp += pickedUp;
            tally.TimesSwallowed += swallowed;
            tally.FriendsShoved += shoved;
            tally.BiggestHit = Mathf.Max(tally.BiggestHit, hit);
            _tallies[actor.PlayerId.Value] = tally;
        }

        /// <summary>True while this player's last grab is still being refused (D43), for the
        /// red X and the cap flash to draw.</summary>
        public bool WasGrabRefused(int playerIdValue) =>
            _refusedGrabs.TryGetValue(playerIdValue, out int steps) && steps > 0;

        internal int RefusedStepsFor(int playerIdValue) =>
            _refusedGrabs.TryGetValue(playerIdValue, out int steps) ? steps : 0;

        internal int AttemptStepsAllDown => IsWonFromTheFloor ? 0 : _attempt.StepsAllDown;

        internal void NoteFightWon() => _wonAt = Frame;

        /// <summary>The last enemy fell in the step the last knight did, or since (D25).</summary>
        private bool IsWonFromTheFloor => _wonAt >= 0 && Frame - _wonAt < _attempt.StepsAllDown;

        /// <summary>Drops waiting on the ground, for the inspect panel to read (D30).</summary>
        public IReadOnlyList<DropPickup> Pickups => _pickups;

        public IReadOnlyList<WorldInteractable> Interactables => _interactables;

        internal void RegisterInteractable(WorldInteractable interactable)
        {
            if (interactable != null && !_interactables.Contains(interactable))
            {
                _interactables.Add(interactable);
            }
        }

        internal void UnregisterInteractable(WorldInteractable interactable) =>
            _interactables.Remove(interactable);

        /// <summary>Somebody in the world said something: the host tells the guest which line.</summary>
        internal event Action<WorldInteractable> Spoke;

        internal void RaiseSpoke(WorldInteractable speaker) => Spoke?.Invoke(speaker);

        /// <summary>The rooms full of water, in every stage that is loaded.</summary>
        internal List<CheckpointRoomMarker> Waters { get; } = new List<CheckpointRoomMarker>();

        /// <summary>Whether there is water at a place, judged by x as arenas and rooms are: one player may be in it and one out.</summary>
        internal bool TryGetWaterAt(float x, out SwimSpec water)
        {
            water = default;
            foreach (CheckpointRoomMarker room in Waters)
            {
                water = x >= room.MinX && x <= room.MaxX ? room.Water : water;
            }

            return water.Height > 0f;
        }

        /// <summary>Raised when a player opens or closes a chest or shop screen (D42) — the UI
        /// listens, builds its half of the display, and never reaches into the simulation.</summary>
        public event Action<int, InteractionKind, bool> ScreenChanged;

        /// <summary>
        /// Raised on frames where a solo pause stopped the simulation but commands were still
        /// sampled. Open screens tick their navigation from this, so a paused menu still moves.
        /// </summary>
        public event Action MenuStepped;

        /// <summary>The screen this player has open, if any (D42).</summary>
        public bool TryGetOpenScreen(int playerIdValue, out InteractionKind kind) =>
            _openScreens.TryGetValue(playerIdValue, out kind);

        /// <summary>
        /// This player's sampled command for the current step. The chest screen navigates from
        /// this rather than from an EventSystem, so the menu obeys rule 3 like everything else:
        /// devices become commands exactly once, in one place, and two controllers driving two
        /// screen halves needs no extra machinery at all.
        /// </summary>
        public PlayerCommand CommandFor(int playerIdValue) =>
            _commands.TryGetValue(playerIdValue, out PlayerCommand command)
                ? command
                : PlayerCommand.Idle(Frame);

        /// <summary>
        /// D42's per-mode rule: alone, opening a chest pauses the world, because there is nobody
        /// left to play it. In couch co-op it never pauses — the partner is still fighting, and
        /// the player at the chest simply stands there taking no orders. Online nothing pauses (D60).
        /// </summary>
        public bool PausedForScreen =>
            !IsOnline && (_menuPauseHolders > 0 || (Characters.Ordered.Count <= 1 && _openScreens.Count > 0));

        private int _menuPauseHolders;

        /// <summary>A global menu has the screen and the pause — for another global menu, the
        /// reason not to open underneath it.</summary>
        public bool MenuPauseHeld => _menuPauseHolders > 0;

        /// <summary>
        /// A global menu (the settings screen) stops the world for everyone, unlike a chest,
        /// which only stops it when there is nobody left to keep playing. Held as a count so two
        /// overlapping menus cannot un-pause each other.
        /// </summary>
        public void HoldMenuPause(bool held)
        {
            _menuPauseHolders = Mathf.Max(0, _menuPauseHolders + (held ? 1 : -1));
        }

        /// <summary>Opens a screen for this player. The UI draws it; the simulation only records
        /// that their hands are busy.</summary>
        public void OpenScreen(int playerIdValue, InteractionKind kind) =>
            OpenScreen(playerIdValue, kind, null);

        /// <summary>
        /// As above, naming the thing that was opened. Presentation needs it to know what to point
        /// the camera at — a shopkeeper's screen frames the shopkeeper, not the player — and the
        /// UI assembly cannot hand it over, so it is recorded here and observed (rule 2).
        /// </summary>
        public void OpenScreen(int playerIdValue, InteractionKind kind, WorldInteractable source)
        {
            _openScreens[playerIdValue] = kind;
            if (source != null)
            {
                _openSources[playerIdValue] = source;
            }
            else
            {
                _openSources.Remove(playerIdValue);
            }

            // Rolled before anyone hears of the screen, so the screen that answers finds its rack waiting.
            // Never on a guest: a replica's racks are the host's (D58), and only the host's events change them.
            if (!_replica)
            {
                if (kind == InteractionKind.Shopkeeper)
                {
                    RollRack(playerIdValue);
                }
                else
                {
                    ClearRack(playerIdValue);
                }
            }

            ScreenChanged?.Invoke(playerIdValue, kind, true);
        }

        /// <summary>What this player has open, when it came from something in the world. False
        /// for a screen opened without one, which is every test and debug route.</summary>
        public bool TryGetOpenInteractable(int playerIdValue, out WorldInteractable interactable) =>
            _openSources.TryGetValue(playerIdValue, out interactable) && interactable != null;

        /// <summary>Closes it again — the UI's back button, or walking away from the chest.</summary>
        public void CloseScreen(int playerIdValue)
        {
            if (!_openScreens.TryGetValue(playerIdValue, out InteractionKind kind))
            {
                return;
            }

            _openScreens.Remove(playerIdValue);
            _openSources.Remove(playerIdValue);
            ClearRack(playerIdValue);
            ScreenChanged?.Invoke(playerIdValue, kind, false);
        }

        /// <summary>Everyone out — the attempt reset cannot leave a menu open over a fresh run.</summary>
        private void CloseAllScreens()
        {
            if (_openScreens.Count == 0)
            {
                return;
            }

            _screenScratch.Clear();
            foreach (KeyValuePair<int, InteractionKind> entry in _openScreens)
            {
                _screenScratch.Add(entry.Key);
            }

            for (int i = 0; i < _screenScratch.Count; i++)
            {
                CloseScreen(_screenScratch[i]);
            }
        }

        /// <summary>Every authored element (D38) — the naming authority for UI and Presentation.</summary>
        public ElementCatalog Elements => _elements;

        /// <summary>This area's climate (D41): it scales elemental damage from every side.</summary>
        public ElementalMultipliers Climate => Encounter.Climate;

        /// <summary>
        /// An element's authored colour, for Presentation to tint with (D38). A new element brings
        /// its own colour, so nothing downstream carries a palette that has to be kept in sync.
        /// It has another for laying over a grey drawing.
        /// </summary>
        public Color ColorOf(ElementId element, bool overDrawing = false)
        {
            ElementDefinition found = DefinitionOf(element);
            return found == null ? Color.white : overDrawing ? found.DrawingColor : found.Color;
        }

        /// <summary>What was authored of an element, or null.</summary>
        public ElementDefinition DefinitionOf(ElementId element)
        {
            for (int i = 0; _elementCatalog != null && i < _elementCatalog.Length; i++)
            {
                if (_elementCatalog[i] != null && _elementCatalog[i].Id == element)
                {
                    return _elementCatalog[i];
                }
            }

            return null;
        }

        public PlayerRegistry Players => _players;

        /// <summary>The authored catalog as runtime specs — what a save restores items
        /// against (D52). Read-only: the driver builds it from the authored assets, and a
        /// loaded item that named a spec nobody authored has to fail loudly, not quietly
        /// extend the catalog.</summary>
        public IReadOnlyList<ItemSpec> ItemSpecs => _itemSpecs;

        public CharacterRegistry Characters { get; } = new CharacterRegistry();

        public TargetRegistry Targets { get; } = new TargetRegistry();

        /// <summary>Bolts in flight, for Presentation to draw. Simulated inside the fixed step.</summary>
        public IReadOnlyList<ProjectileState> Projectiles => _projectiles;

        private ArenaBounds _bounds = ArenaBounds.Default;
        private bool _boundsSet;
        private bool _warnedMissingBounds;

        /// <summary>The arena characters are clamped to. Set by the stage runner per arena and
        /// per gate (D48): widening it is how a gate opens. Falls back to
        /// <see cref="ArenaBounds.Default"/> before any stage has set one.</summary>
        public ArenaBounds Bounds
        {
            get
            {
                if (_boundsSet)
                {
                    return _bounds;
                }

                if (!_warnedMissingBounds)
                {
                    _warnedMissingBounds = true;
                    Debug.LogWarning($"{name}: no stage has set an arena yet — using ArenaBounds.Default.", this);
                }

                return ArenaBounds.Default;
            }
        }

        internal void SetArena(in ArenaBounds bounds)
        {
            _bounds = bounds;
            _boundsSet = true;
        }

        /// <summary>Commands sampled for the most recent step, keyed by <see cref="PlayerId.Value"/>.</summary>
        public IReadOnlyDictionary<int, PlayerCommand> Commands => _commands;

        /// <summary>Fraction into the next step, 0–1. Presentation interpolates by this.</summary>
        public float Alpha => _clock?.Alpha ?? 0f;

        public int Frame => _clock?.Frame ?? 0;

        public float StepDuration => _clock?.StepDuration ?? 1f / Mathf.Max(1, _stepsPerSecond);

        /// <summary>The driver a component was wired to, or the one in the scene when it was wired to none.</summary>
        public static SimulationDriver Find(SimulationDriver wired) =>
            wired != null ? wired : FindAnyObjectByType<SimulationDriver>();

        public bool TryGetCommand(PlayerId playerId, out PlayerCommand command) =>
            _commands.TryGetValue(playerId.Value, out command);

        private void OnEnable()
        {
            // OnEnable rather than Awake: it re-runs after a mid-play domain reload, so a script
            // recompile during Play mode rebuilds the clock instead of leaving it null.
            _clock = new SimulationClock(Mathf.Max(1, _stepsPerSecond), Mathf.Max(1, _maxStepsPerFrame));
            SeedStreams();

            _itemSpecs.Clear();
            if (_itemCatalog != null)
            {
                for (int i = 0; i < _itemCatalog.Length; i++)
                {
                    if (_itemCatalog[i] != null)
                    {
                        _itemSpecs.Add(_itemCatalog[i].ToRuntime());
                    }
                }
            }

            // Icons ride alongside the specs rather than inside them: the simulation gets plain
            // values, presentation looks a face up by definition id.
            _itemIcons.Rebuild(_itemCatalog);

            _qualityTable = _qualityLadder != null ? _qualityLadder.ToTable() : QualityTable.Default;
            _dropWeights = _qualityLadder != null ? _qualityLadder.ToWeights() : DropWeights.Default;
            _elements = ElementDefinition.ToCatalog(_elementCatalog);
        }

        private void Update()
        {
            if (_replica)
            {
                // The guest never pauses its own clock: the world it draws is the host's, and the
                // host decides when that stops (D60). Its steps exist to sample and send its own
                // commands at the simulation's rate, and to pace the picture.
                _clock.Accumulate(Time.deltaTime);
                while (_clock.TryConsumeStep(out int replicaFrame))
                {
                    SampleCommands(replicaFrame);
                    ReplicaStepping?.Invoke(replicaFrame);
                    Stepped?.Invoke(replicaFrame);
                }

                return;
            }

            if (HoldForPeer)
            {
                // Nothing steps, but the menus still answer, as they do when a screen pauses the world.
                SampleCommands(Frame);
                MenuStepped?.Invoke();
                _clock.Reset();
                return;
            }

            if (PausedForScreen)
            {
                // Solo at a chest: the world stops (D42). The accumulator is deliberately not
                // fed, so no time banks up to be spent in a burst the moment the screen closes.
                // Commands are still sampled every frame — the menu is driven by them, and a
                // paused world with frozen input would be a menu nobody could use.
                SampleCommands(Frame);
                MenuStepped?.Invoke();
                return;
            }

            _clock.Accumulate(Time.deltaTime);

            while (_clock.TryConsumeStep(out int frame))
            {
                RunStep(frame);

                // A menu opened inside that step stops the world now, not after the frame's other steps have
                // run under it. What the frame had banked is dropped, as the paused branch drops
                // time: nothing is owed to a world that was stopped.
                if (PausedForScreen || HoldForPeer)
                {
                    _clock.Reset();
                    break;
                }
            }
        }

        /// <summary>
        /// One fixed simulation step, as an ordered list of named phases. The order is the design:
        /// intent is sampled before anything moves, players act before the enemies who react to
        /// them, bodies separate only once every motor has run, and the world's bookkeeping —
        /// flight, death, loot, the attempt — settles before presentation is told the step happened.
        /// Adding a phase means adding a line here, in the place its ordering requires.
        /// </summary>
        private void RunStep(int frame)
        {
            IReadOnlyList<CharacterActor> actors = Characters.Ordered;
            ArenaBounds bounds = Bounds;

            SampleCommands(frame);
            ApplyRemoteRequests();
            StepPlayers(frame, actors, bounds);
            CapturePlayerSnapshot(actors);
            StepEnemies(frame, actors, bounds);
            SeparateBodies(actors, bounds);
            BowlBodies();
            StepProjectiles(actors, StepDuration);
            StepStatuses(actors);
            ResolveDeaths();
            StepPickups();
            StepAttemptFlow(actors);
            Stepped?.Invoke(frame);
        }

        /// <summary>Every player's intent for this step — commands, never polling (D10).</summary>
        private void SampleCommands(int frame) => _players.SampleAll(frame, _commands);

        /// <summary>
        /// What a remote player's menus asked for, run first thing in the host's step — after intent is
        /// sampled and before anything moves — so a sale lands before a grab in the
        /// same step, exactly as the couch's press in the step before would have.
        /// </summary>
        private void ApplyRemoteRequests()
        {
            if (_remoteRequests.Count == 0)
            {
                return;
            }

            _requestScratch.Clear();
            _requestScratch.AddRange(_remoteRequests);
            _remoteRequests.Clear();
            for (int i = 0; i < _requestScratch.Count; i++)
            {
                PlayerRequest request = _requestScratch[i];
                RequestOutcome outcome = PlayerRequestRunner.Run(request, InventoryOf(request.PlayerId), this);
                RemoteRequestAnswered?.Invoke(request, outcome);
            }
        }

        /// <summary>
        /// Each player acts on their command, in registry order (D10). Contextual Light is resolved
        /// here by handing the actor what is in reach — a downed partner, a drop — and applying
        /// what it reports back: one actor never reaches across and rewrites another.
        /// </summary>
        private void StepPlayers(int frame, IReadOnlyList<CharacterActor> actors, in ArenaBounds bounds)
        {
            IsAnyoneAtKeptChest = false;
            for (int i = 0; i < actors.Count; i++)
            {
                CharacterActor actor = actors[i];
                int playerId = actor.PlayerId.Value;
                PlayerCommand command = _commands.TryGetValue(playerId, out PlayerCommand sampled)
                    ? sampled
                    : PlayerCommand.Idle(frame);

                WorldInteractable interactable = NearestInteractable(actor);
                bool screenOpen = _openScreens.ContainsKey(playerId);
                if (screenOpen)
                {
                    // Their hands are on the menu (D42): the body stands there taking no orders,
                    // exactly like a staggered player, while physics still applies.
                    command = PlayerCommand.Idle(frame);

                    // Walking away is impossible while idle, but the chest can vanish — an
                    // attempt reset, a despawn — and a screen with no chest under it would strand
                    // the player in a menu they cannot leave.
                    if (interactable == null)
                    {
                        CloseScreen(playerId);
                        screenOpen = false;
                    }
                }

                if (!screenOpen && IsOnline && _menuPauseHolders > 0 && _players.IsLocal(actor.PlayerId))
                {
                    // Online nothing pauses (D60): a menu on this display stands this display's player idle
                    // instead, exactly as a chest does — the partner on the other machine plays on.
                    command = PlayerCommand.Idle(frame);
                }

                int grabTarget = FindGrabTarget(actor);
                int fallen = CanRise(actor) ? i : FindReviveTarget(actors, i);
                bool isJoined = fallen >= 0 && fallen != i && _commands.TryGetValue(actors[fallen].PlayerId.Value, out PlayerCommand theirs)
                    && theirs.WasPressed(CommandButtons.Light) && !_openScreens.ContainsKey(actors[fallen].PlayerId.Value);
                ActorStepResult result = actor.Step(
                    frame, command, bounds, StepDuration, fallen, grabTarget >= 0,
                    !screenOpen && interactable != null, isJoined: isJoined, isRising: fallen == i);

                if (result.OpenedInteractable && interactable != null && interactable.Kind == InteractionKind.Talk)
                {
                    interactable.SayNext();
                }
                else if (result.OpenedInteractable && interactable != null)
                {
                    OpenScreen(playerId, interactable.Kind, interactable);
                }

                IsAnyoneAtKeptChest |= interactable != null && interactable.Kind == InteractionKind.KeptChest
                    && (_openScreens.ContainsKey(playerId) || InventoryOf(playerId)?.Inventory.Kept.Count > 0);

                if (result.RevivedPartner >= 0 && result.RevivedPartner < actors.Count)
                {
                    actors[result.RevivedPartner].ApplyRevive(result.ReviveFraction);
                    if (result.RevivedPartner == i)
                    {
                        _windLeft = 0;
                    }
                    else
                    {
                        Count(actor, pickedUp: 1);
                    }
                }

                if (result.GrabbedLoot && grabTarget >= 0 && grabTarget < _pickups.Count
                    && _pickups[grabTarget] != null)
                {
                    PlayerInventory bag = actor.GetComponent<PlayerInventory>();
                    bool isFriends = _pickups[grabTarget].IsSignature && IsFriendsSignature(actor);
                    AddResult taken = bag != null && !isFriends ? bag.Take(_pickups[grabTarget].Item, _pickups[grabTarget].IsSignature) : AddResult.Refused;
                    if (taken.Taken)
                    {
                        int id = actor.PlayerId.Value;
                        if (_pickups[grabTarget].IsSignature)
                        {
                            _tookSignature.Add(id);
                        }

                        _grabCounts[id] = GrabCountFor(id) + 1;
                        NoteFind(id, _pickups[grabTarget].Item);
                        PickupRemoved?.Invoke(_pickups[grabTarget]);
                        Destroy(_pickups[grabTarget].gameObject);
                        _pickups.RemoveAt(grabTarget);
                    }
                    else
                    {
                        // A full sack has no overflow valve (D43): the drop stays where it lies
                        // and the refusal becomes presentation's red X.
                        _refusedGrabs[actor.PlayerId.Value] = RefusalFlashSteps;
                    }
                }
            }
        }

        /// <summary>
        /// What the enemies may know this step: player positions, who is down and who is out of reach. Taken once, after
        /// the players have moved, and read by every phase that follows — enemy perception, their
        /// melee resolution, and the attempt countdown all see the same picture of the step.
        /// </summary>
        private void CapturePlayerSnapshot(IReadOnlyList<CharacterActor> actors)
        {
            _playerPositions.Clear();
            _playerDowned.Clear();
            _playerOutOfReach.Clear();
            for (int i = 0; i < actors.Count; i++)
            {
                _playerPositions.Add(actors[i].Position);
                _playerDowned.Add(actors[i].Condition.IsDown);
                _playerOutOfReach.Add(_playerDowned[i] || actors[i].Condition.IsSwallowed);
            }
        }

        /// <summary>
        /// Every enemy acts, under D28's turn-taking: count who already holds each player's melee
        /// attack token, then walk the registry order handing out what is left — melee without a
        /// token hovers and circles instead of queueing up on the player's face. Brutes never wait.
        /// Dummies are stepped here too; they are tuning props on the same clock.
        /// </summary>
        private void StepEnemies(int frame, IReadOnlyList<CharacterActor> actors, in ArenaBounds bounds)
        {
            _attackTokens.Clear();
            for (int i = 0; i < actors.Count; i++)
            {
                _attackTokens.Add(0);
            }

            IReadOnlyList<SimTarget> targets = Targets.Ordered;
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] is EnemyActor holder && !holder.IsDepleted
                    && holder.TakesMeleeTurns && holder.IsAttacking
                    && holder.TargetIndex >= 0 && holder.TargetIndex < _attackTokens.Count)
                {
                    _attackTokens[holder.TargetIndex] += 1;
                }
            }

            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] is EnemyActor enemy)
                {
                    bool mayAttack = true;
                    if (enemy.TakesMeleeTurns && !enemy.IsAttacking)
                    {
                        int target = enemy.TargetIndex;
                        mayAttack = target < 0 || target >= _attackTokens.Count
                            || _attackTokens[target] < MaxMeleeAttackersPerTarget;
                    }

                    bool started = enemy.Step(
                        frame, _playerPositions, _playerOutOfReach, mayAttack, bounds, StepDuration);
                    if (started && enemy.TakesMeleeTurns
                        && enemy.TargetIndex >= 0 && enemy.TargetIndex < _attackTokens.Count)
                    {
                        _attackTokens[enemy.TargetIndex] += 1;
                    }
                }
                else if (targets[i] is TrainingDummy dummy)
                {
                    dummy.Step(frame, bounds, StepDuration);
                }
            }
        }

        /// <summary>A body that a blow has thrown bowls into the first one in its way: that one is hurt, and all but the biggest are thrown on.</summary>
        private void BowlBodies()
        {
            IReadOnlyList<SimTarget> targets = Targets.Ordered;
            for (int i = 0; i < targets.Count; i++)
            {
                if (!(targets[i] is EnemyActor thrown) || thrown.BowlDamage <= 0f)
                {
                    continue;
                }

                Vector3 way = thrown.Velocity;
                way.y = 0f;
                if (way.magnitude < BowlSlowest)
                {
                    thrown.Bowl(null, 0f);
                    continue;
                }

                if (MetBy(thrown, way) is EnemyActor met)
                {
                    LandHit(
                        thrown.BowledBy, met, new HitResult(thrown.BowlDamage, met.Spec.Tuning.Interruptible ? way * BowlPasses : met.Velocity, PlayerShotHitstop),
                        false, 0, ElementId.None, 0f);
                    thrown.Bowl(null, 0f);
                    thrown.Slow(1f - BowlPasses);
                }
            }
        }

        private EnemyActor MetBy(EnemyActor thrown, Vector3 way)
        {
            for (int i = 0; i < Targets.Ordered.Count; i++)
            {
                if (Targets.Ordered[i] is EnemyActor other && other.CanBeHit && other.BowlDamage <= 0f && Meets(thrown, other, way))
                {
                    return other;
                }
            }

            return null;
        }

        private static bool Meets(EnemyActor thrown, EnemyActor other, Vector3 way)
        {
            Vector3 to = other.Position - thrown.Position;
            return other != thrown && Vector3.Dot(way, to) > 0f && Mathf.Abs(to.x) < thrown.BodyRadius + other.BodyRadius
                && Mathf.Abs(to.z) < 2f * BodySeparation.PersonalRadius && Mathf.Abs(to.y) < 2f * thrown.BodyRadius;
        }

        /// <summary>
        /// Every burning thing pays its tick (D40), players and enemies alike. Ticks land before
        /// deaths resolve, so a burn can be the killing blow. They deal damage and nothing else:
        /// no stagger, no interrupt — a status that broke the player's rhythm would be a
        /// punishment the combat model never agreed to.
        /// </summary>
        private void StepStatuses(IReadOnlyList<CharacterActor> actors)
        {
            for (int i = 0; i < actors.Count; i++)
            {
                float damage = actors[i].Statuses.Step();
                if (damage > 0f)
                {
                    float landed = actors[i].ApplyStatusDamage(damage);
                    if (landed > 0f)
                    {
                        HitLanded?.Invoke(new HitEvent(
                            null, actors[i], landed, actors[i].Position, false, false, true));
                    }
                }
            }

            IReadOnlyList<SimTarget> targets = Targets.Ordered;
            for (int i = 0; i < targets.Count; i++)
            {
                if (!(targets[i] is EnemyActor enemy) || enemy.IsDepleted)
                {
                    continue;
                }

                float damage = enemy.Statuses.Step();
                if (damage > 0f)
                {
                    enemy.ApplyStatusDamage(damage);
                    HitLanded?.Invoke(new HitEvent(
                        null, enemy, damage, enemy.Position, false, false, true));
                }
            }
        }

        /// <summary>
        /// The soft crowding pass: players first, then enemies, both in registry order
        /// (D10), nudged apart after every motor has stepped. Never a Rigidbody.
        /// Dummies are tuning props and stay out of it.
        /// </summary>
        private void SeparateBodies(IReadOnlyList<CharacterActor> players, in ArenaBounds bounds)
        {
            if (!ResolveCrowding(players))
            {
                return;
            }

            for (int i = 0; i < players.Count; i++)
            {
                players[i].ApplySeparation(_bodyPushes[i], bounds);
            }

            IReadOnlyList<SimTarget> targets = Targets.Ordered;
            int cursor = players.Count;
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] is EnemyActor enemy)
                {
                    enemy.ApplySeparation(_bodyPushes[cursor], bounds);
                    cursor++;
                }
            }
        }

        /// <summary>Where the crowd would push everybody: the players first, then the enemies. False when nobody is near anybody.</summary>
        private bool ResolveCrowding(IReadOnlyList<CharacterActor> players)
        {
            IReadOnlyList<SimTarget> targets = Targets.Ordered;
            _bodyPositions.Clear();
            _bodyVelocities.Clear();
            _bodyRadii.Clear();
            for (int i = 0; i < players.Count; i++)
            {
                _bodyPositions.Add(players[i].Position);
                _bodyVelocities.Add(players[i].Velocity);
                _bodyRadii.Add(players[i].Condition.IsSwallowed ? NoRoom : BodySeparation.PersonalRadius);
            }

            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] is EnemyActor enemy)
                {
                    _bodyPositions.Add(enemy.Position);
                    _bodyVelocities.Add(enemy.Velocity);
                    _bodyRadii.Add(enemy.IsArriving ? NoRoom : enemy.BodyRadius);
                }
            }

            if (_bodyPositions.Count < 2)
            {
                return false;
            }

            BodySeparation.Resolve(_bodyPositions, _bodyVelocities, _bodyRadii, _bodyPushes);
            return true;
        }

        /// <summary>
        /// Ends each finished dying beat: announce the death, roll D23's drop, spawn the token if
        /// it paid out, despawn the corpse. The dead are collected first and settled after: a
        /// <c>Destroy</c> runs <c>OnDisable</c> at once, which leaves <see cref="Targets"/> — the
        /// very list being walked — so settling mid-walk would skip the enemy behind each corpse to the
        /// next step. Settled in registry order, so the loot stream draws in that order. A piece of one already
        /// beaten pays nothing.
        /// </summary>
        private void ResolveDeaths()
        {
            _dying.Clear();
            IReadOnlyList<SimTarget> targets = Targets.Ordered;
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] is EnemyActor enemy && enemy.ConsumeDeath())
                {
                    _dying.Add(enemy);
                }
            }

            for (int d = 0; d < _dying.Count; d++)
            {
                EnemyActor enemy = _dying[d];
                EnemySpec spec = enemy.Spec;
                EnemyDied?.Invoke(enemy);
                enemy.RaiseGone();
                if (enemy.IsPaid)
                {
                    Destroy(enemy.gameObject);
                    continue;
                }

                // The kill's XP: every living player earns the
                // full reward, times its tier's — co-op never punishes the reviver. Downed players earn nothing.
                IReadOnlyList<CharacterActor> earners = Characters.Ordered;
                for (int p = 0; p < earners.Count; p++)
                {
                    if (earners[p].Condition.IsDown)
                    {
                        continue;
                    }

                    PlayerInventory ledger = earners[p].GetComponent<PlayerInventory>();
                    if (ledger != null)
                    {
                        ledger.Earn(spec.XpReward * Encounter.XpMultiplier);
                    }
                }

                if (enemy.Definition.SignatureDrop != null)
                {
                    QualityRank floor = enemy.Definition.SignatureFloor;
                    if (Encounter.SignatureLuck > 0f)
                    {
                        _lootRng = _lootRng.NextFloat(out float luck);
                        floor = luck < Encounter.SignatureLuck ? QualityRank.Mythical : floor;
                    }

                    GenerationContext signature = Rolling(Encounter.LootProgress * Encounter.LootDifficulty).WithSignature(enemy.Definition.SignatureDrop.Id, floor);
                    _tookSignature.Clear();
                    for (int piece = 0; piece < PiecesFromTheBest; piece++)
                    {
                        _lootRng = ItemGenerator.Roll(_lootRng, signature, out ItemInstance own);
                        SpawnPickup(enemy.Position + Vector3.right * (piece * BesideIt), own);
                    }
                }
                else if (enemy.IsElite && !enemy.CarriedDrop.IsEmpty)
                {
                    // It drops the item seen inside it (D22), which was rolled as it spawned.
                    SpawnPickup(enemy.Position, enemy.CarriedDrop);
                    for (int piece = 1; piece < PiecesFromTheBest; piece++)
                    {
                        _lootRng = _lootRng.NextFloat(out float spread);
                        _lootRng = ItemGenerator.Roll(_lootRng, RollingElite(spread, enemy.CarriedDrop.Slot), out ItemInstance another);
                        SpawnPickup(enemy.Position + Vector3.right * (piece * BesideIt), another);
                    }
                }
                else
                {
                    _lootRng = DropRoll.Roll(_lootRng, spec.Rank, Encounter.LootProgress, Encounter.LootDifficulty, out DropDecision drop);
                    if (drop.Dropped)
                    {
                        _lootRng = ItemGenerator.Roll(_lootRng, Rolling(drop.Quality), out ItemInstance item);
                        if (!item.IsEmpty)
                        {
                            SpawnPickup(enemy.Position, item);
                        }
                    }
                }

                Destroy(enemy.gameObject);
            }

            _dying.Clear();
        }

        /// <summary>The rules on trial in this chapter.</summary>
        internal Trials Trials
        {
            get => _trials;
            set
            {
                _trials = value;
                foreach (CharacterActor knight in Characters.Ordered)
                {
                    knight.RefreshStats();
                }
            }
        }

        private Trials _trials;

        /// <summary>Whether an elite and a boss drop a piece for each player rather than one for both. The chapter says.</summary>
        internal bool PaysEach { get; set; }

        private int PiecesFromTheBest => PaysEach ? Characters.Ordered.Count : 1;

        private const float BesideIt = 1.4f;

        /// <summary>This player has their one of the boss's own, and somebody here still has not.</summary>
        private bool IsFriendsSignature(CharacterActor actor) =>
            PaysEach && _tookSignature.Contains(actor.PlayerId.Value) && Characters.Ordered.Any(other => !_tookSignature.Contains(other.PlayerId.Value));

        /// <summary>The drop this player's Light would take right now, or null.</summary>
        public DropPickup GrabTargetOf(CharacterActor player)
        {
            int index = FindGrabTarget(player);
            return index >= 0 ? _pickups[index] : null;
        }

        /// <summary>
        /// The drop this player's Light would take right now (D30): the nearest one inside the
        /// grab radius, or -1. Grabs resolve per-actor in registry order, so a simultaneous
        /// couch press has one deterministic winner — the loser's press finds nothing left.
        /// </summary>
        private int FindGrabTarget(CharacterActor player)
        {
            int best = -1;
            float bestSq = float.MaxValue;
            const float radiusSq = GrabRadius * GrabRadius;
            for (int i = 0; i < _pickups.Count; i++)
            {
                if (_pickups[i] == null)
                {
                    continue;
                }

                Vector3 to = _pickups[i].Position - player.Position;
                to.y = 0f;
                float sq = to.sqrMagnitude;
                if (sq <= radiusSq && sq < bestSq)
                {
                    best = i;
                    bestSq = sq;
                }
            }

            return best;
        }

        /// <summary>
        /// The chest or shopkeeper this player is standing at (D42), or null. Each carries its own
        /// reach, so a big shop counter can be more welcoming than a small chest. With a kind named, the nearest of it at any distance.
        /// The chest of what was kept stands where the first fight is, and stays shut while there is one.
        /// </summary>
        private WorldInteractable NearestInteractable(CharacterActor player, InteractionKind? kind = null)
        {
            WorldInteractable best = null;
            float bestSq = float.MaxValue;
            for (int i = 0; i < _interactables.Count; i++)
            {
                WorldInteractable candidate = _interactables[i];
                if (candidate == null || (kind != null && candidate.Kind != kind))
                {
                    continue;
                }

                Vector3 to = candidate.Position - player.Position;
                to.y = 0f;
                float sq = to.sqrMagnitude;
                if (sq < bestSq && (kind != null || (sq <= candidate.Radius * candidate.Radius
                    && ((candidate.Kind != InteractionKind.KeptChest && candidate.Kind != InteractionKind.Talk) || !IsAnyFoeUp))))
                {
                    best = candidate;
                    bestSq = sq;
                }
            }

            return best;
        }

        public bool IsAnyFoeUp
        {
            get
            {
                for (int i = 0; i < Targets.Ordered.Count; i++)
                {
                    if (Targets.Ordered[i] is EnemyActor { IsDepleted: false })
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>A knight is taking their gear out of the chest they kept it in, or stands at it with some inside: the next wave waits.</summary>
        internal bool IsAnyoneAtKeptChest { get; private set; }

        /// <summary>Drops whose token was destroyed this step leave the list.</summary>
        private void StepPickups()
        {
            for (int i = _pickups.Count - 1; i >= 0; i--)
            {
                if (_pickups[i] == null)
                {
                    PickupRemoved?.Invoke(_pickups[i]);
                    _pickups.RemoveAt(i);
                }
            }

            if (_refusedGrabs.Count > 0)
            {
                _refusalScratch.Clear();
                foreach (KeyValuePair<int, int> entry in _refusedGrabs)
                {
                    if (entry.Value > 0)
                    {
                        _refusalScratch.Add(entry.Key);
                    }
                }

                for (int i = 0; i < _refusalScratch.Count; i++)
                {
                    _refusedGrabs[_refusalScratch[i]] -= 1;
                }
            }
        }

        /// <summary>
        /// The downed partner this player's Light would revive right now, or -1. Built from live
        /// registry state in registry order, so the answer is deterministic (D10).
        /// </summary>
        private int FindReviveTarget(IReadOnlyList<CharacterActor> actors, int selfIndex)
        {
            if (actors.Count < 2)
            {
                return -1;
            }

            _playerPositions.Clear();
            _playerDowned.Clear();
            for (int i = 0; i < actors.Count; i++)
            {
                _playerPositions.Add(actors[i].Position);
                _playerDowned.Add(actors[i].Condition.IsDown);
            }

            return ReviveChannel.FindTarget(
                actors[selfIndex].Position, _playerPositions, _playerDowned,
                selfIndex, actors[selfIndex].ReviveRange);
        }

        internal void GiveSecondWind() => _windLeft = SecondWindSteps;

        /// <summary>This knight is down and alone, and may still beat their own heart back up.</summary>
        public bool CanRise(CharacterActor knight) =>
            Trials.SecondWind && _windLeft > 0 && Characters.Ordered.Count == 1 && knight.Condition.IsDown;

        /// <summary>
        /// The attempt-over beat: everyone down starts the countdown, anyone standing
        /// back up cancels it, and the trigger resets players, bolts, and the encounter together.
        /// </summary>
        private void StepAttemptFlow(IReadOnlyList<CharacterActor> actors)
        {
            if (actors.Count == 1 && CanRise(actors[0]))
            {
                _windLeft--;
                return;
            }

            _attempt = _attempt.Step(AttemptCountdown.AllDown(_playerDowned));
            if (!_attempt.Triggers(AttemptResetBeatSteps))
            {
                return;
            }

            bool isWon = IsWonFromTheFloor;
            _attempt = default;
            if (isWon)
            {
                foreach (CharacterActor knight in actors)
                {
                    knight.RiseAlone();
                }

                return;
            }

            GiveSecondWind();
            for (int i = 0; i < actors.Count; i++)
            {
                actors[i].ResetForAttempt();
            }

            _projectiles.Clear();
            for (int i = 0; i < _pickups.Count; i++)
            {
                PickupRemoved?.Invoke(_pickups[i]);
                if (_pickups[i] != null)
                {
                    Destroy(_pickups[i].gameObject);
                }
            }

            _pickups.Clear();
            _refusedGrabs.Clear();
            CloseAllScreens();
            AttemptReset?.Invoke();
        }

        /// <summary>
        /// The soft lunge's destination for an attack starting this step, if anything qualifies.
        /// Only enemies — the snap never drags a swing toward the other player,
        /// though a partner naturally in reach is still shoved.
        /// </summary>
        internal bool TryPickLungeTarget(CharacterActor attacker, in AttackTuning attack, out Vector3 target)
        {
            CollectCandidates(attacker.Position, attacker, includePartners: false);
            int index = HitResolver.LungeTarget(attacker.Position, attacker.Facing, attack, _candidatePositions);
            target = index >= 0 ? _candidatePositions[index] : default;
            return index >= 0;
        }

        /// <summary>
        /// Resolves one player attack's hit window: enemies and dummies take the full pipeline
        /// (enemies through their authored resistances, plus the flinch), the other player takes a
        /// shove and nothing else (D21). Runs inside the fixed step; Presentation and UI hear
        /// about it through <see cref="HitLanded"/>.
        /// </summary>
        internal void ResolveHits(CharacterActor attacker, in AttackTuning attack)
        {
            CollectCandidates(attacker.Position, attacker, includePartners: true);
            if (attack.ResolvesOnLanding)
            {
                // The slam bursts radially around the landing point (D14 as the reticle).
                HitResolver.ResolveRadial(attacker.Position, attack, _candidatePositions, _hitIndices, _enemyCandidates);
            }
            else
            {
                HitResolver.Resolve(attacker.Position, attacker.Facing, attack, _candidatePositions, _hitIndices, _enemyCandidates);
            }

            int attackerHitstop = 0;
            for (int i = 0; i < _hitIndices.Count; i++)
            {
                Component owner = _candidateOwners[_hitIndices[i]];
                if (owner is SimTarget target)
                {
                    HitResult hit = RollPlayerHit(
                        attacker, attack, ElementId.None, attacker.DamageScale, target, out bool crit);
                    attackerHitstop = Mathf.Max(attackerHitstop, hit.HitstopSteps);
                    StealLife(attacker, LandHit(attacker, target, hit, crit, attack.StunSteps, attacker.Infusion, attacker.InfusionScale, attacker.IsLightBlow, attacker.IsFinisher));
                    Feed(attacker, target);
                }
                else if (owner is CharacterActor partner)
                {
                    HitResult shove = HitApplication.Apply(
                        attack, attacker.Position, attacker.Facing, attacker.StrikeMomentum,
                        ElementId.None, 1f, TargetKind.Partner, partner.Position,
                        ElementalDefence.None, ElementalMultipliers.Neutral);
                    Shove(attacker, partner, shove.Impulse, shove.HitstopSteps);
                }
            }

            if (attackerHitstop > 0 && attacker.TryBurst())
            {
                Burst(attacker, HeavyBurstShare, HeavyBurstRadius, ElementId.None);
            }

            if (attackerHitstop > 0)
            {
                attacker.ApplyHitstop(attackerHitstop);
            }
        }

        /// <summary>
        /// A cast's hit window (D39). It uses the same reach geometry a swing does — the splash's
        /// line in front, the aura's circle around the caster — but the damage is magic: the cast's
        /// own number plus gear, never the weapon's, and never Strength (D32). The caster's element
        /// rides every hit, so a cast marks and reacts exactly like an infused weapon does.
        /// </summary>
        internal void ResolveCast(CharacterActor caster, in AttackTuning cast, MagicCastKind kind)
        {
            CollectCandidates(caster.Position, caster, includePartners: true);
            if (cast.IsRadial)
            {
                HitResolver.ResolveRadial(caster.Position, cast, _candidatePositions, _hitIndices, _enemyCandidates);
            }
            else
            {
                HitResolver.Resolve(caster.Position, caster.Facing, cast, _candidatePositions, _hitIndices, _enemyCandidates);
            }

            ElementId element = caster.Element;
            int casterHitstop = 0;
            for (int i = 0; i < _hitIndices.Count; i++)
            {
                Component owner = _candidateOwners[_hitIndices[i]];
                if (owner is CharacterActor partner)
                {
                    // D21 holds for magic too: a partner caught in the blast is shoved, never
                    // burned and never hurt. No damage resolves, so no number appears.
                    HitResult shove = HitApplication.Apply(
                        cast, caster.Position, caster.Facing, caster.StrikeMomentum,
                        ElementId.None, 1f, TargetKind.Partner, partner.Position,
                        ElementalDefence.None, ElementalMultipliers.Neutral);
                    Shove(caster, partner, shove.Impulse, 0);
                    continue;
                }

                if (owner is SimTarget target)
                {
                    HitResult hit = RollPlayerHit(caster, cast, element, 1f, target, out bool crit);
                    casterHitstop = Mathf.Max(casterHitstop, hit.HitstopSteps);
                    StealLife(caster, LandHit(caster, target, hit, crit, cast.StunSteps, element, CastSourceScale));
                }
            }

            if (casterHitstop > 0)
            {
                caster.ApplyHitstop(casterHitstop);
            }
        }

        /// <summary>
        /// An equipment active's burst (D37): a radial hit around the wearer whose damage is a
        /// share of their weapon damage — derived, never its own number, so it scales with the
        /// build and can never outgrow it (D19's surviving guard). It carries the item's element,
        /// so it marks and reacts like every other elemental hit.
        /// </summary>
        internal void ResolveEquipmentActive(CharacterActor wearer, in QuickUseResult active) =>
            Burst(wearer, active.ActiveWeaponDamageShare, active.ActiveRadius, active.ActiveElement);

        private const float HeavyBurstShare = 0.4f;
        private const float HeavyBurstRadius = 2.5f;

        private void Burst(CharacterActor wearer, float share, float radius, ElementId element)
        {
            float damage = wearer.Sheet.WeaponDamage * share;
            var burst = new AttackTuning(
                startupSteps: 0, activeSteps: 1, recoverySteps: 0,
                damage: damage, reachX: radius, depthTolerance: radius,
                lungeDistance: 0f, maxTargets: 8, knockbackSpeed: 5f, launchSpeed: 0f,
                hitstopSteps: 2, moveSpeedScale: 1f, resolvesOnLanding: false, isRadial: true);

            CollectCandidates(wearer.Position, wearer, includePartners: false);
            HitResolver.ResolveRadial(wearer.Position, burst, _candidatePositions, _hitIndices);

            for (int i = 0; i < _hitIndices.Count; i++)
            {
                if (_candidateOwners[_hitIndices[i]] is SimTarget target)
                {
                    HitResult hit = HitApplication.Apply(
                        burst, wearer.Position, wearer.Facing, Vector3.zero, element, 1f,
                        TargetKind.Enemy, target.Position, target.Defence, Encounter.Climate);
                    LandHit(wearer, target, hit, false, 0, element, CastSourceScale);
                }
            }
        }

        /// <summary>
        /// One player hit through their build (D32/D35): a swing's weapon damage scale feeds the
        /// pipeline's gear slot (a cast's is 1), the combat stream prices the crit — always drawn, so
        /// the stream never depends on the chance — and knockback affixes scale the shove.
        /// </summary>
        private HitResult RollPlayerHit(
            CharacterActor attacker, in AttackTuning attack, ElementId element, float gear,
            SimTarget target, out bool crit)
        {
            _combatRng = _combatRng.NextFloat(out float critDraw);
            crit = critDraw < attacker.Sheet.CritChance;
            if (crit)
            {
                gear *= attacker.Sheet.CritDamageMultiplier;
            }

            HitResult hit = HitApplication.Apply(
                attack, attacker.Position, attacker.Facing, attacker.StrikeMomentum,
                element, gear, TargetKind.Enemy, target.Position,
                target.Defence, Encounter.Climate);

            float knockback = attacker.Sheet.KnockbackMultiplier;
            return Mathf.Approximately(knockback, 1f)
                ? hit
                : new HitResult(hit.Damage, hit.Impulse * knockback, hit.HitstopSteps);
        }

        /// <summary>A player's hit arrives: the body takes it, everyone watching hears of it, and its element leaves
        /// its mark. Returns the health it really took, without what was left over of the blow.</summary>
        private float LandHit(
            CharacterActor attacker, SimTarget target, in HitResult hit, bool crit, int stunSteps,
            ElementId element, float elementScale, bool isLight = false, bool isFinisher = false)
        {
            float before = target.Health.Current;
            var body = target as EnemyActor;
            bool isThrown = Trials.BodiesBowl && body != null && attacker != null && body.Spec.Tuning.Interruptible
                && (isFinisher || (isLight && hit.Damage >= before));
            target.ApplyHit(
                isThrown ? new HitResult(hit.Damage, Vector3.Scale(hit.Impulse, new Vector3(BowlThrow, 1f, BowlThrow)), hit.HitstopSteps) : hit,
                isLight);
            if (isThrown)
            {
                body.Bowl(attacker, BowlDamage * attacker.DamageScale);
            }

            float taken = before - target.Health.Current;
            target.ApplyStun(stunSteps);
            if (attacker != null)
            {
                Count(attacker, hit: hit.Damage);
                if (before > 0f && target.IsDepleted && attacker.Has(AffixId.KillGivesMana))
                {
                    attacker.GainMana(KillPowerMana);
                }
            }

            HitLanded?.Invoke(new HitEvent(attacker, target, hit.Damage, target.Position, false, crit, false, hit.HitstopSteps));
            ApplyElementalRider(
                element, elementScale, target.Statuses, target.Defence, hit.Damage, target, target.Position);
            return taken;
        }

        private const float KillPowerMana = 4f;
        private const float HitMana = 2f;
        private const float KillMana = 3f;

        /// <summary>A weapon's hit gives mana, on trial. A spell's gives none, so no spell pays for the next.</summary>
        private void Feed(CharacterActor attacker, SimTarget target)
        {
            if (Trials.FightingFeedsMagic && attacker != null)
            {
                attacker.GainMana(HitMana + (target.IsDepleted ? KillMana : 0f));
            }
        }

        private const float FriendThrow = 1.4f;

        private void Shove(CharacterActor by, CharacterActor partner, Vector3 impulse, int hitstop)
        {
            if (Trials.ThrowsFriendsHigh)
            {
                impulse.y *= FriendThrow;
            }

            partner.ApplyImpulse(impulse);
            Count(by, shoved: 1);
            HitLanded?.Invoke(new HitEvent(by, partner, 0f, partner.Position, true, false, false, hitstop));
        }

        private static void StealLife(CharacterActor attacker, float taken)
        {
            if (attacker != null)
            {
                attacker.Heal(taken * attacker.Sheet.LifeSteal);
            }
        }

        /// <summary>
        /// The elemental half of a landed hit (D19/D40/D41): the weapon's infusion, or a cast's
        /// own element, leaves its mark and may set off a reaction with whatever was already
        /// burning. Priced from what actually landed, so a resisted hit leaves a weaker mark.
        /// </summary>
        private void ApplyElementalRider(
            ElementId element, float sourceScale, StatusTrack statuses,
            in ElementalDefence defence, float landedDamage, Component target, Vector3 position)
        {
            if (statuses == null || element.IsNone || sourceScale <= 0f || landedDamage <= 0f
                || !_elements.TryGet(element, out ElementSpec spec))
            {
                return;
            }

            ElementalStrikeResult result = ElementalStrike.Apply(
                statuses, spec, defence.Element, _reactions, landedDamage, sourceScale,
                defence.Resistance.For(element));

            if (!result.Reacted)
            {
                return;
            }

            float burst = 0f;
            if (target is EnemyActor enemy)
            {
                enemy.ApplyStatusDamage(result.BurstDamage);
                enemy.ApplyStun(result.StunSteps);
                burst = result.BurstDamage;
            }
            else if (target is CharacterActor player)
            {
                burst = player.ApplyStatusDamage(result.BurstDamage);
                player.ApplyStun(result.StunSteps);
            }

            if (burst > 0f)
            {
                HitLanded?.Invoke(new HitEvent(null, target, burst, position, false, false, true));
            }
        }

        /// <summary>
        /// An enemy's melee window: the same reach geometry players use (§2.2), resolved against
        /// players and applied through their condition — grace and the downed state swallow hits
        /// entirely, defence shaves what lands (D26), and momentum feeds the shove like every
        /// other hit.
        /// </summary>
        internal void ResolveEnemyMelee(EnemyActor attacker, in AttackTuning attack)
        {
            IReadOnlyList<CharacterActor> players = Characters.Ordered;
            HitResolver.Resolve(attacker.Position, attacker.Facing, attack, _playerPositions, _hitIndices);

            int attackerHitstop = 0;
            for (int i = 0; i < _hitIndices.Count; i++)
            {
                CharacterActor victim = players[_hitIndices[i]];
                if (victim.Condition.IsInvulnerable)
                {
                    continue;
                }

                attackerHitstop = Mathf.Max(attackerHitstop, Strike(attacker, attack, victim));
                if (attacker.IsGrabbing)
                {
                    attacker.Swallow(victim);
                    Count(victim, swallowed: victim.Condition.IsSwallowed ? 1 : 0);
                    break;
                }
            }

            if (attackerHitstop > 0)
            {
                attacker.ApplyHitstop(attackerHitstop);
            }
        }

        /// <returns>The steps the blow freezes them both for.</returns>
        internal int Strike(EnemyActor attacker, in AttackTuning attack, CharacterActor victim)
        {
            HitResult hit = HitApplication.Apply(
                attack, attacker.Position, attacker.Facing, attacker.StrikeMomentum,
                attacker.Spec.Tuning.Element, 1f, TargetKind.Enemy, victim.Position,
                victim.Defence, Encounter.Climate);
            float landed = victim.ApplyEnemyHit(hit);
            victim.ApplyStun(attack.StunSteps);
            HitLanded?.Invoke(new HitEvent(attacker, victim, landed, victim.Position, false, false, false, hit.HitstopSteps));
            ApplyElementalRider(
                attacker.Spec.Tuning.Element, CastSourceScale, victim.Statuses, victim.Defence,
                landed, victim, victim.Position);
            return hit.HitstopSteps;
        }

        /// <summary>A ranged or caster shot leaves the muzzle aimed at the target's position now.</summary>
        internal void SpawnProjectile(EnemyActor shooter, Vector3 target)
        {
            _projectiles.Add(ProjectileState.Fired(
                shooter.Position, target, shooter.Spec.Tuning.ProjectileSpeed,
                shooter.Attack.Damage, shooter.Spec.Tuning.Element, ProjectileLifeSteps));
        }

        /// <summary>
        /// The bow's Light (D34): an arrow aimed at the nearest live target ahead — depth included,
        /// which is the whole ranged identity (§2.2) — or straight ahead when nothing is. Damage
        /// carries the authored attack number; the build's scale, the crit, and the steal price at
        /// impact from the shooter's live sheet.
        /// </summary>
        internal void SpawnPlayerShot(CharacterActor shooter, in AttackTuning attack)
        {
            float sign = shooter.Facing == Facing.Right ? 1f : -1f;
            Vector3 target = shooter.Position + new Vector3(sign * PlayerShotAimRangeX, 0f, 0f);
            float bestSq = float.MaxValue;

            IReadOnlyList<SimTarget> targets = Targets.Ordered;
            for (int i = 0; i < targets.Count; i++)
            {
                if (!targets[i].CanBeHit)
                {
                    continue;
                }

                Vector3 to = targets[i].Position - shooter.Position;
                if (to.x * sign <= 0.1f || Mathf.Abs(to.x) > PlayerShotAimRangeX)
                {
                    continue;
                }

                to.y = 0f;
                float sq = to.sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    target = targets[i].Position;
                }
            }

            _projectiles.Add(ProjectileState.Fired(
                shooter.Position, target, shooter.ShotSpeed, attack.Damage, ElementId.None,
                ProjectileLifeSteps, shooter.PlayerId.Value));
        }

        /// <summary>
        /// A projectile cast's bolt (D46 — Ice): fired straight down the caster's lane, never
        /// aimed across depth, so free depth crossing stays the bow's identity (§2.2), and out to
        /// the cast's reach, the furthest point it can hit. The bolt
        /// carries the caster's element, which is also how impact pricing knows it is magic.
        /// </summary>
        internal void SpawnCastBolt(CharacterActor caster, in AttackTuning cast, float speed)
        {
            float sign = caster.Facing == Facing.Right ? 1f : -1f;
            Vector3 target = caster.Position + new Vector3(sign * PlayerShotAimRangeX, 0f, 0f);
            _projectiles.Add(ProjectileState.Fired(
                caster.Position, target, speed, cast.Damage, caster.Element,
                ProjectileSimulation.LifeSteps(cast.ReachX, ProjectileRadius, speed, StepDuration), caster.PlayerId.Value));
        }

        private void StepProjectiles(IReadOnlyList<CharacterActor> players, float dt)
        {
            if (_projectiles.Count == 0)
            {
                _struck.Clear();
            }

            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                ProjectileState p = ProjectileSimulation.Step(_projectiles[i], dt);
                if (p.IsExpired)
                {
                    _projectiles.RemoveAt(i);
                    continue;
                }

                if (p.FromPlayer)
                {
                    if (ResolvePlayerShot(players, p))
                    {
                        _projectiles.RemoveAt(i);
                        continue;
                    }

                    _projectiles[i] = p;
                    continue;
                }

                int hit = ProjectileSimulation.HitTest(p, _playerPositions, ProjectileRadius);
                if (hit >= 0 && hit < players.Count && !players[hit].Condition.IsInvulnerable)
                {
                    CharacterActor victim = players[hit];
                    float damage = DamageCalculator.Resolve(
                        p.Damage, p.Element, victim.Defence, Encounter.Climate, 1f);
                    Vector3 direction = new Vector3(p.Velocity.x, 0f, p.Velocity.z);
                    direction = direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector3.right;
                    float landed = victim.ApplyEnemyHit(new HitResult(
                        damage, direction * ProjectileKnockback, ProjectileHitstop));
                    HitLanded?.Invoke(new HitEvent(null, victim, landed, victim.Position, false, false, false, ProjectileHitstop));

                    // D40's other direction: a caster's bolt marks the player it lands on.
                    ApplyElementalRider(
                        p.Element, CastSourceScale, victim.Statuses, victim.Defence,
                        landed, victim, victim.Position);
                    _projectiles.RemoveAt(i);
                    continue;
                }

                _projectiles[i] = p;
            }
        }

        /// <summary>
        /// One arrow against the enemy side: the same spherical flight test bolts use,
        /// priced at impact from the shooter's live sheet — scale, crit, steal, knockback — so an
        /// arrow in flight is as honest as a swing. True when the arrow connected.
        /// </summary>
        private bool ResolvePlayerShot(IReadOnlyList<CharacterActor> players, in ProjectileState p)
        {
            bool isCast = !p.Element.IsNone;
            bool pierces = isCast && Trials.BoltsPierce;
            int bolt = pierces ? (Frame + p.LifeSteps) * 4 + p.OwnerPlayerId : -1;
            CollectCandidates(p.Position, null, includePartners: false, bolt);
            int hit = ProjectileSimulation.HitTest(p, _candidatePositions, ProjectileRadius);
            if (hit < 0)
            {
                return false;
            }

            CharacterActor shooter = Characters.ById(p.OwnerPlayerId);

            // A bolt with its own element is a cast (D46): its damage was priced as magic when
            // the kit was built, so the weapon's damage scale never touches it — only the crit.
            float gear = 1f;
            float knockback = 1f;
            bool crit = false;
            if (shooter != null)
            {
                gear = isCast ? 1f : shooter.DamageScale;
                _combatRng = _combatRng.NextFloat(out float critDraw);
                crit = critDraw < shooter.Sheet.CritChance;
                if (crit)
                {
                    gear *= shooter.Sheet.CritDamageMultiplier;
                }

                knockback = shooter.Sheet.KnockbackMultiplier;
            }

            Vector3 direction = new Vector3(p.Velocity.x, 0f, p.Velocity.z);
            direction = direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector3.right;
            Vector3 impulse = direction * (PlayerShotKnockback * knockback);

            if (!(_candidateOwners[hit] is SimTarget target))
            {
                return false;
            }

            float damage = DamageCalculator.Resolve(p.Damage, p.Element, target.Defence, Encounter.Climate, gear);
            ElementId element = p.Element;
            float elementScale = CastSourceScale;
            if (shooter != null && !isCast)
            {
                // An arrow carries the bow's infusion the same way a swing carries a sword's.
                element = shooter.Infusion;
                elementScale = shooter.InfusionScale;
            }

            StealLife(shooter, LandHit(shooter, target, new HitResult(damage, impulse, PlayerShotHitstop), crit, 0, element, elementScale, isLight: !isCast));
            if (!isCast)
            {
                Feed(shooter, target);
            }

            if (pierces)
            {
                _struck.Add((bolt, target));
            }

            return !pierces;
        }

        /// <summary>Everything an attack from here could hit, each at the point of it the attack would meet first.</summary>
        private void CollectCandidates(Vector3 from, CharacterActor except, bool includePartners, int bolt = -1)
        {
            _candidatePositions.Clear();
            _candidateOwners.Clear();

            IReadOnlyList<SimTarget> targets = Targets.Ordered;
            for (int i = 0; i < targets.Count; i++)
            {
                if (!targets[i].CanBeHit || (bolt >= 0 && _struck.Contains((bolt, targets[i]))))
                {
                    continue;
                }

                _candidatePositions.Add(HitResolver.NearestPoint(targets[i].Position, targets[i].BodyRadius, from));
                _candidateOwners.Add(targets[i]);
            }

            _enemyCandidates = _candidateOwners.Count;
            if (!includePartners)
            {
                return;
            }

            IReadOnlyList<CharacterActor> actors = Characters.Ordered;
            for (int i = 0; i < actors.Count; i++)
            {
                if (actors[i] == except || actors[i].Condition.IsSwallowed)
                {
                    continue;
                }

                _candidatePositions.Add(actors[i].Position);
                _candidateOwners.Add(actors[i]);
            }
        }

        // ── Prediction (a guest's own knight, D62): what the host will most likely say, judged from the bodies drawn here ──

        /// <summary>This player's Light would go on a partner, a drop, a chest or a shop, and not on a swing.</summary>
        internal bool IsLightTaken(CharacterActor actor) =>
            FindReviveTarget(Characters.Ordered, IndexOf(actor)) >= 0 || FindGrabTarget(actor) >= 0 || NearestInteractable(actor) != null;

        internal Vector3 CrowdingOn(CharacterActor actor) =>
            ResolveCrowding(Characters.Ordered) ? _bodyPushes[IndexOf(actor)] : Vector3.zero;

        private int IndexOf(CharacterActor actor)
        {
            int index = Characters.Ordered.Count - 1;
            while (Characters.Ordered[index] != actor)
            {
                index--;
            }

            return index;
        }

        // ── Replica (the guest's driver, D58): state set from the host's snapshots ──────────

        /// <summary>The snapshot's per-player numbers. Screens are not among them: they follow the host's
        /// events (<see cref="ApplyReplicaScreen"/>), which are told, never guessed from a snapshot.</summary>
        internal void ApplyReplicaPlayerSide(int playerIdValue, int grabCount, int refusedSteps)
        {
            _grabCounts[playerIdValue] = grabCount;
            _refusedGrabs[playerIdValue] = refusedSteps;
        }

        internal void ApplyReplicaWorld(in ArenaBounds bounds, int attemptStepsAllDown)
        {
            SetArena(bounds);
            _attempt = new AttemptCountdown(attemptStepsAllDown);
        }

        /// <summary>
        /// A screen the host opened or closed (D42), taken as it arrives. The guest's own
        /// chest then opens on the guest's display — the screens listen to <see cref="ScreenChanged"/> — and
        /// what it was opened on is the nearest thing of that kind to the player, which is what the host opened.
        /// </summary>
        internal void ApplyReplicaScreen(int playerIdValue, InteractionKind kind, bool opened)
        {
            if (!opened)
            {
                CloseScreen(playerIdValue);
                return;
            }

            if (_openScreens.TryGetValue(playerIdValue, out InteractionKind current) && current == kind)
            {
                return;
            }

            _openScreens[playerIdValue] = kind;
            CharacterActor actor = Characters.ById(playerIdValue);
            WorldInteractable source = actor != null ? NearestInteractable(actor, kind) : null;
            if (source != null)
            {
                _openSources[playerIdValue] = source;
            }
            else
            {
                _openSources.Remove(playerIdValue);
            }

            ScreenChanged?.Invoke(playerIdValue, kind, true);
        }

        /// <summary>The host's rack for a player, as it now stands (D43). A guest rolls nothing.</summary>
        internal void ApplyReplicaRack(int playerIdValue, ItemInstance[] pieces)
        {
            List<ItemInstance> rack = EmptyRack(playerIdValue);
            if (pieces != null)
            {
                rack.AddRange(pieces);
            }

            RackChanged?.Invoke(playerIdValue);
        }

        /// <summary>Bolts are drawn from the snapshot nearest the picture, carried forward along their
        /// own velocity to the render frame — they have no ids to interpolate between.</summary>
        internal void ApplyReplicaProjectiles(IReadOnlyList<ProjectileState> projectiles, float secondsAhead)
        {
            _projectiles.Clear();
            for (int i = 0; i < projectiles.Count; i++)
            {
                ProjectileState p = projectiles[i];
                _projectiles.Add(new ProjectileState(
                    p.Position + p.Velocity * secondsAhead, p.Velocity, p.Damage, p.Element, p.LifeSteps, p.OwnerPlayerId));
            }
        }

        internal void ApplyReplicaPickup(int netId, Vector3 position, in ItemInstance item)
        {
            for (int i = 0; i < _pickups.Count; i++)
            {
                if (_pickups[i] != null && _pickups[i].NetId == netId)
                {
                    return;
                }
            }

            _pickups.Add(DropPickup.Spawn(position, item, netId, _itemIcons));
        }

        internal void RemoveReplicaPickup(int netId)
        {
            for (int i = _pickups.Count - 1; i >= 0; i--)
            {
                if (_pickups[i] == null || _pickups[i].NetId != netId)
                {
                    continue;
                }

                _pickups[i].gameObject.SetActive(false);
                Destroy(_pickups[i].gameObject);
                _pickups.RemoveAt(i);
            }
        }

        internal void RaiseReplicatedHit(in HitEvent hit) => HitLanded?.Invoke(hit);

        private void OnDisable()
        {
            // Time spent disabled is not time the simulation lived through.
            _clock?.Reset();
        }
    }
}
