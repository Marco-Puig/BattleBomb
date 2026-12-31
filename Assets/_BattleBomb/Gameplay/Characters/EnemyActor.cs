using System.Collections.Generic;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Items;
using BattleBomb.Core.Movement;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Core.Spatial;
using BattleBomb.Gameplay.Data;
using UnityEngine;

namespace BattleBomb.Gameplay.Characters
{
    /// <summary>
    /// One spawned enemy: the Core brain choosing intent, the same motor players use obeying it
    /// (D10), and health in the target registry so player attacks find it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyActor : SimTarget
    {
        private const float TargetSwitchMargin = 1.5f;

        /// <summary>Steps a corpse lingers before despawning — the fade is presentation's.</summary>
        private const int DeathBeatSteps = 45;

        /// <summary>How much deeper than its front a player inside it stands, so that the front is drawn over them.</summary>
        public const float BehindItsFront = 0.1f;

        /// <summary>How far from its side a player it spits out comes down, and how long they are in the air.</summary>
        private const float SpitOutDistance = 2.5f;
        private const int SpitOutSteps = 30;

        [Tooltip("Authored archetype this enemy runs. The spawner assigns it on spawn.")]
        [SerializeField] private EnemyDefinition _definition;

        private EnemySpec _spec;
        private bool _configured;
        private EnemyState _brain = EnemyState.Fresh;
        private int _targetIndex = -1;
        private Vector3 _strikeMomentum;
        private int _depletedSteps;
        private bool _deathReported;
        private bool _hasFallen;
        private MovementTuning? _thrown;
        private bool _isElite;
        private bool _holdsWindups;
        private ItemInstance _carriedDrop;
        private EnemyActor _other;
        private CharacterActor _swallowed;

        public Facing Facing => _state.Facing;
        public bool IsGrounded => _state.IsGrounded;
        public override bool IsDepleted => !_configured || _health.IsDepleted;
        internal override bool CanBeHit => !IsDepleted && _thrown == null;

        /// <summary>In the air on its way into the arena: it does nothing until it has landed, but it can be made to grow.</summary>
        internal bool IsArriving => !IsDepleted && _thrown != null;
        public bool IsConfigured => _configured;
        public EnemySpec Spec => _spec;
        public EnemyDefinition Definition => _definition;

        /// <summary>D22's rare modifier: tougher, and it drops what it holds.</summary>
        public bool IsElite => _isElite;

        /// <summary>It is a piece of one already beaten, whose XP and loot were paid then.</summary>
        internal bool IsPaid { get; set; }

        /// <summary>This enemy's id on the wire: unique for the whole launch and never reused.
        /// Zero for an enemy placed by hand in a scene.</summary>
        public int NetId { get; private set; }

        /// <summary>The stage and roster slot this enemy was spawned from — how the guest finds the
        /// same authored archetype.</summary>
        internal int OriginStage { get; private set; } = -1;

        internal int OriginRoster { get; private set; } = -1;

        internal void SetOrigin(int netId, int stageIndex, int rosterIndex)
        {
            NetId = netId;
            OriginStage = stageIndex;
            OriginRoster = rosterIndex;
        }

        /// <summary>The item inside an elite: Presentation draws it, and the kill hands over exactly this.</summary>
        public ItemInstance CarriedDrop => _carriedDrop;
        public EnemyPhase Phase => _brain.Phase;

        /// <summary>The attack it is at, or makes next, and how that one looks.</summary>
        public AttackTuning Attack => _spec.Tuning.Attacks[_brain.Attack];
        public EnemyAttack AttackLook => _definition.Attacks[_brain.Attack];
        internal bool IsGrabbing => _definition.Swallows && _brain.Attack == 0;

        /// <summary>How far into the telegraph, 0–1 — the tell Presentation ramps on.</summary>
        public float TelegraphFraction => _brain.Phase == EnemyPhase.Telegraph
            && Attack.StartupSteps > 0
                ? Mathf.Clamp01((float)_brain.StepsInPhase / Attack.StartupSteps)
                : 0f;

        /// <summary>How far it has grown toward its next size, alone or with its other half, 0–1.</summary>
        public float SwellFraction => (_brain.Phase == EnemyPhase.Growing || _brain.Phase == EnemyPhase.Merging) && !IsDepleted
            ? Mathf.Clamp01((float)_brain.StepsInPhase / EnemyBrain.GrowSteps)
            : 0f;

        /// <summary>The smallest of its sizes, with nothing in it, that has neither struck nor been struck for this long.</summary>
        internal bool IsLeftAlone(int steps) => _brain.Phase == EnemyPhase.Approach && _brain.StepsInPhase >= steps
            && !IsDepleted && !_isElite && _definition.SplitsInto == null && _definition.GrowsInto != null;

        /// <summary>The one it walks to while both are merging with each other, or none.</summary>
        internal EnemyActor OtherHalf =>
            _other != null && !_other.IsDepleted && _other.Phase == EnemyPhase.Merging && _other._other == this ? _other : null;

        /// <summary>The player it has swallowed, if they are still in the world and in there.</summary>
        private CharacterActor Inside =>
            _swallowed != null && _swallowed.isActiveAndEnabled && _swallowed.Condition.Inside.By == NetId ? _swallowed : null;

        internal Vector3 StrikeMomentum => _strikeMomentum;

        internal override float BodyRadius => _spec.BodyRadius;

        /// <summary>Thrown by a blow: what the next body it meets takes from it, or 0, and whose blow it was.</summary>
        internal float BowlDamage { get; private set; }
        internal CharacterActor BowledBy { get; private set; }

        internal void Bowl(CharacterActor by, float damage) => (BowledBy, BowlDamage) = (by, damage);

        internal void Slow(float keeps) => _state = _state.Knocked(_state.Velocity * keeps, _spec.Movement, 0);

        /// <summary>Resistances plus its own element.</summary>
        internal override ElementalDefence Defence => _spec.Defence;

        /// <summary>The elements currently marking it (D40). Presentation reads; the driver ticks.</summary>
        public override StatusTrack Statuses { get; } = new StatusTrack();
        internal int TargetIndex => _targetIndex;

        /// <summary>A melee turn-taker competes for the per-target attack token (D28).</summary>
        internal bool TakesMeleeTurns =>
            _configured && !_spec.Tuning.FightsAtRange && _spec.Tuning.TakesTurns;

        /// <summary>Holding an attack token right now — mid-telegraph or mid-swing.</summary>
        internal bool IsAttacking =>
            _brain.Phase == EnemyPhase.Telegraph || _brain.Phase == EnemyPhase.Active;

        /// <summary>
        /// The spawner assigns the authored archetype right after instantiating. An elite (D22)
        /// arrives already promoted and already carrying the piece it will drop — the fight
        /// advertises its own reward, so the reward has to exist before the fight does.
        /// </summary>
        internal void Configure(
            EnemyDefinition definition, int seed = 0,
            bool isElite = false, in ItemInstance carriedDrop = default,
            float healthMultiplier = 1f, float damageMultiplier = 1f, ElementId? element = null, bool knowsMore = true,
            bool holdsWindups = false)
        {
            _definition = definition;
            _spec = EnemyScaling.Scale(definition.ToRuntime(knowsMore), healthMultiplier, damageMultiplier);
            _spec = _spec.WithElement(element ?? _spec.Tuning.Element);
            _isElite = isElite;
            _carriedDrop = carriedDrop;
            if (isElite)
            {
                // The tier toughens first, then the elite toughens that (D22 on top of D50).
                _spec = EliteSpec.Promote(_spec, EliteRules.Default);
            }

            _holdsWindups = holdsWindups;
            _spec = holdsWindups ? EnemyScaling.WarnedLonger(_spec) : _spec;
            _health = new Health(_spec.MaxHealth);
            _brain = EnemyState.Seeded(seed);
            _targetIndex = -1;
            _state = MotorState.AtRest(transform.position);
            _previous = _state;
            _configured = true;
        }

        /// <summary>Returns true when a melee attack started this step, so the driver's token
        /// count stays honest within the step (D28).</summary>
        internal bool Step(
            int frame,
            IReadOnlyList<Vector3> playerPositions,
            IReadOnlyList<bool> playerDowned,
            bool mayAttack,
            in ArenaBounds bounds,
            float dt)
        {
            _previous = _state;
            if (!_configured)
            {
                return false;
            }

            if (Inside != null)
            {
                CarryInside(bounds, dt);
            }

            if (IsArriving)
            {
                Drift(frame, new ArenaBounds(bounds.MinX - 100f, bounds.MaxX + 100f, bounds.GroundY), dt);
                _brain = EnemyBrain.Step(_brain, EnemyPerception.NoTarget(_state.Position), _spec.Tuning).State;
                return false;
            }

            if (_health.IsDepleted)
            {
                // The dying beat: still physical, so a killing blow's knockback lands and
                // settles before the driver despawns the corpse and rolls the drop. In the air on its
                // way to a spot that beat waits, and on the spot it lies still.
                _depletedSteps = _thrown != null ? 0 : _depletedSteps + 1;
                Drift(frame, bounds, dt);
                return false;
            }

            bool frozen = _brain.HitstopSteps > 0;
            if (frozen)
            {
                _brain = EnemyBrain.Step(_brain, EnemyPerception.NoTarget(_state.Position), _spec.Tuning).State;
                return false;
            }

            _targetIndex = TargetSelection.Choose(
                _state.Position, playerPositions, playerDowned, _targetIndex, TargetSwitchMargin);
            EnemyActor other = _brain.Phase == EnemyPhase.Merging ? OtherHalf : null;
            EnemyPerception view = _brain.Phase == EnemyPhase.Full ? new EnemyPerception(_state.Position, Inside != null, default)
                : other != null ? new EnemyPerception(_state.Position, true, other.Position)
                : _targetIndex >= 0 && _brain.Phase != EnemyPhase.Merging
                ? new EnemyPerception(_state.Position, true, playerPositions[_targetIndex], mayAttack)
                : EnemyPerception.NoTarget(_state.Position);

            EnemyStepResult result = EnemyBrain.Step(_brain, view, _spec.Tuning);
            _brain = result.State;

            if (result.AttackStarted && _targetIndex >= 0)
            {
                _strikeMomentum = new Vector3(_state.Velocity.x, 0f, _state.Velocity.z);
                Facing facing = playerPositions[_targetIndex].x >= _state.Position.x
                    ? Facing.Right
                    : Facing.Left;
                _state = new MotorState(
                    _state.Position, _state.Velocity, facing, _state.IsGrounded,
                    _state.StepsSinceGrounded, _state.JumpBufferedFor);
            }

            CommandButtons held = result.JumpRequested ? CommandButtons.Jump : CommandButtons.None;
            float slow = Statuses.MoveScale;
            PlayerCommand intent = PlayerCommand.FromState(
                frame, slow < 1f ? result.MoveIntent * slow : result.MoveIntent, held,
                CommandButtons.None);
            _state = CharacterMotor.Step(_state, intent, _spec.Movement, bounds, dt);

            if (result.HitWindowOpened && _driver != null)
            {
                _driver.ResolveEnemyMelee(this, Attack);
            }

            if (result.ProjectileFired && _targetIndex >= 0 && _driver != null)
            {
                _driver.SpawnProjectile(this, playerPositions[_targetIndex]);
            }

            transform.position = _state.Position;
            return result.AttackStarted && !_spec.Tuning.FightsAtRange;
        }

        /// <summary>Its body goes on with nobody steering it.</summary>
        private void Drift(int frame, in ArenaBounds bounds, float dt)
        {
            _state = CharacterMotor.Step(_state, PlayerCommand.Idle(frame), _thrown ?? _spec.Movement, bounds, dt);
            if (_thrown != null && _state.IsGrounded)
            {
                _thrown = null;
                _state = MotorState.AtRest(_state.Position, _state.Facing);
            }

            transform.position = _state.Position;
        }

        /// <summary>A player's landed hit: pipeline damage, knockback, hitstop, and the flinch. It helps out whoever is inside.</summary>
        internal override void ApplyHit(in HitResult hit, bool isLight)
        {
            if (Inside != null)
            {
                Inside.HelpOut(_spec.Tuning.Swallow.HitWorth);
            }

            TakeHit(hit, _spec.Movement);
            _brain = _brain.WithHitstop(hit.HitstopSteps);
            _brain = isLight && _holdsWindups && _brain.Phase == EnemyPhase.Telegraph ? _brain : EnemyBrain.Interrupted(_brain, _spec.Tuning);
        }

        /// <summary>
        /// One status tick (D40): health only. It never flinches the enemy and never interrupts a
        /// telegraph — a burning brute still lands his swing, which is what keeps the mark a
        /// damage source rather than a stunlock.
        /// </summary>
        internal void ApplyStatusDamage(float damage)
        {
            if (damage <= 0f || _health.IsDepleted)
            {
                return;
            }

            _health = _health.Damaged(damage);
            if (_health.IsDepleted)
            {
                Statuses.Clear();
            }
        }

        /// <summary>
        /// A reaction's hold (D41). Unlike a hit's flinch this ignores the brute's uninterruptible
        /// flag — earning a reaction is a deliberate two-element setup, and it should beat the one
        /// enemy who shrugs off everything else.
        /// </summary>
        internal override void ApplyStun(int steps)
        {
            if (steps <= 0 || _health.IsDepleted)
            {
                return;
            }

            _brain = EnemyBrain.Stunned(_brain, _spec.Tuning, steps);
        }

        /// <summary>It takes in whom it has struck, unless that put them down.</summary>
        internal void Swallow(CharacterActor player)
        {
            _swallowed = player;
            player.GoInside(new Swallowed(NetId, _spec.Tuning.Swallow.PressesOut));
            _brain = player.Condition.IsSwallowed ? EnemyBrain.Enter(EnemyPhase.Full, _brain) : _brain;
        }

        /// <summary>
        /// Whoever is inside goes where it goes, until they have struggled enough or time is up, which costs them its blow once
        /// more. Then it spits them out in front of it, or behind it at the arena's edge. Beaten, it drops them where they are.
        /// </summary>
        private void CarryInside(in ArenaBounds bounds, float dt)
        {
            CharacterActor player = _swallowed;
            Swallowed inside = player.Condition.Inside;
            SwallowTuning swallow = _spec.Tuning.Swallow;
            if (_health.IsDepleted)
            {
                player.LetOut(swallow.GraceSteps);
            }
            else if (!inside.IsOver(swallow))
            {
                Vector3 belly = _state.Position + new Vector3(swallow.Inside.x * (int)Facing, swallow.Inside.y, BehindItsFront);
                player.HoldInside(Vector3.Lerp(player.Position, belly, 1f / Mathf.Max(1, swallow.StepsIn - inside.Steps)));
            }
            else
            {
                player.LetOut(0);
                if (!inside.IsFree)
                {
                    _driver.Strike(this, Attack, player);
                }

                Vector3 ahead = new Vector3((BodyRadius + SpitOutDistance) * (int)Facing, 0f, 0f);
                player.LetOut(swallow.GraceSteps);
                player.Throw(_state.Position + (bounds.Contains(_state.Position + ahead) ? ahead : -ahead), SpitOutSteps, dt);
            }
        }

        internal void StartGrowing() => _brain = EnemyBrain.Enter(EnemyPhase.Growing, _brain);

        internal void StartMerging(EnemyActor other)
        {
            _other = other;
            _brain = EnemyBrain.Enter(EnemyPhase.Merging, _brain);
        }

        /// <summary>It comes of these two, or of one given twice, with the share of health they had left. It owes its pay if
        /// either still did.</summary>
        internal void TakeOver(EnemyActor one, EnemyActor two)
        {
            _health = _health.Refilled((one.Health.Current + two.Health.Current) / (one.Health.Max + two.Health.Max));
            _previous = _state = MotorState.AtRest(_state.Position, one.Facing);
            IsPaid = one.IsPaid && two.IsPaid;
        }

        internal void ApplyHitstop(int steps) => _brain = _brain.WithHitstop(steps);

        internal Vector3 Velocity => _state.Velocity;

        /// <summary>The crowding nudge: position only — velocity is never cushioned. Nothing moves one that fell onto its spot.</summary>
        internal void ApplySeparation(Vector3 push, in ArenaBounds bounds)
        {
            _state = _hasFallen ? _state : _state.Nudged(push, bounds);
            transform.position = _state.Position;
        }

        /// <summary>Beaten, it is thrown from where it is onto a spot, once however often this is asked.</summary>
        /// <returns>Whether it lies there.</returns>
        internal bool FallOnto(Vector3 spot, int steps, float dt)
        {
            if (!_hasFallen)
            {
                _hasFallen = true;
                Throw(spot, steps, dt);
            }

            return _thrown == null;
        }

        private void Throw(Vector3 spot, int steps, float dt)
        {
            _thrown = _spec.Movement.Thrown(steps * dt);
            _state = _state.Thrown(spot, _thrown.Value, steps * dt);
        }

        /// <summary>It is thrown in from out there, to land where it was put.</summary>
        internal void ArriveFrom(Vector3 beyond, int steps, float dt)
        {
            Vector3 spot = _state.Position;
            _state = _previous = MotorState.AtRest(beyond, beyond.x > spot.x ? Facing.Left : Facing.Right);
            transform.position = beyond;
            Throw(spot, steps, dt);
        }

        /// <summary>Raised on every PC as its beaten body leaves the world, while it still stands where it fell.</summary>
        public event System.Action Gone;

        internal void RaiseGone() => Gone?.Invoke();

        /// <summary>
        /// True exactly once, when the dying beat has run out — the driver's cue to announce the
        /// death, roll the drop, and despawn.
        /// </summary>
        internal bool ConsumeDeath()
        {
            if (_deathReported || !_configured || !_health.IsDepleted || _depletedSteps < DeathBeatSteps)
            {
                return false;
            }

            _deathReported = true;
            return true;
        }

        internal EnemySnapshot CaptureReplica() => new EnemySnapshot(
            NetId, OriginStage, OriginRoster, _isElite, _carriedDrop.DefinitionId, _spec.Tuning.Element,
            _state, _brain, _health, _targetIndex, _depletedSteps, Statuses.ToArray());

        /// <summary>The guest's copy of this enemy, set to what the host simulated.</summary>
        internal void ApplyReplica(in EnemySnapshot snapshot)
        {
            ApplyReplica(snapshot.Motor, snapshot.Health);
            _brain = snapshot.Brain;
            _targetIndex = snapshot.TargetIndex;
            _depletedSteps = snapshot.DepletedSteps;
            Statuses.Restore(snapshot.Statuses);
        }

        private void Awake()
        {
            if (_definition != null)
            {
                Configure(_definition);
            }
            else
            {
                _state = MotorState.AtRest(transform.position);
                _previous = _state;
            }
        }
    }
}
