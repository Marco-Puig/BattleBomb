using System.Collections.Generic;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Items;
using BattleBomb.Core.Movement;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Core.Spatial;
using BattleBomb.Core.Stats;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Players;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.Gameplay.Characters
{
    /// <summary>
    /// What one player step produced beyond motion: a completed revive (and the health fraction
    /// the reviver's accuracy earned), or a deliberate loot grab (D30). The driver acts on both —
    /// one actor never rewrites another, and only the driver knows which pickup was in reach.
    /// </summary>
    internal readonly struct ActorStepResult
    {
        public readonly int RevivedPartner;
        public readonly float ReviveFraction;
        public readonly bool GrabbedLoot;

        /// <summary>Light landed on a chest or shopkeeper this step (D42) — the driver opens it.</summary>
        public readonly bool OpenedInteractable;

        public ActorStepResult(
            int revivedPartner, float reviveFraction, bool grabbedLoot, bool openedInteractable = false)
        {
            RevivedPartner = revivedPartner;
            ReviveFraction = reviveFraction;
            GrabbedLoot = grabbedLoot;
            OpenedInteractable = openedInteractable;
        }
    }

    /// <summary>
    /// The simulation's view of one character: it owns the motor state and writes the transform.
    /// <see cref="Step"/> is internal on purpose — Presentation and UI reference this assembly, and
    /// internal is the compiler-level guarantee they can observe but never drive it (rule 2).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterActor : MonoBehaviour
    {
        [SerializeField] private CharacterDefinition _definition;

        [Tooltip("Player slot used when no command source sits on this object.")]
        [SerializeField] private int _playerIndex;

        [Tooltip("Driver this character registers with. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        private IPlayerCommandSource _source;
        [System.NonSerialized] private bool _sourceBound;
        private MovementTuning _tuning;
        private CombatKit _kit;
        private MotorState _state;
        private MotorState _previous;
        private CombatState _combat = CombatState.Ready;
        private Vector3 _lungePerStep;
        private int _lungeStepsLeft;
        private bool _attackRooted;
        private bool _quickUseWaits;
        private Vector3 _strikeMomentum;
        private PlayerCondition _condition;
        private int _hitStaggerSteps;
        private int _hitGraceSteps;
        private ReviveChannel _revive = ReviveChannel.Inactive;
        private float _reviveRequiredProgress = 10f;
        private int _reviveBeatSteps = 45;
        private int _reviveRushSteps = 15;
        private int _revivePumpDecaySteps = 60;
        private float _reviveMinHealthFraction = 0.25f;
        private float _reviveMaxHealthFraction = 0.65f;
        private float _reviveRange = 1.8f;
        private int _reviveGraceSteps = 60;
        private Vector3 _spawnPosition;
        private bool _spawnCaptured;
        private StatTuning _statTuning;
        private StatSheet _sheet;
        private CombatKit _activeKit;
        private MovementTuning _activeTuning;
        private ManaPool _mana;
        private float _damageScale = 1f;
        private WeaponClass _weaponClass = WeaponClass.None;
        private ElementId _element = ElementId.None;
        private float _shotSpeed = 12f;
        private int _quickUseCooldownSteps = 180;
        private PlayerInventory _bag;
        private MagicKit _magic;
        private MagicKit _activeMagic;
        private bool _leapAvailable = true;
        private bool _swimming;
        private int _thrownSteps;
        private int _swungAt;
        private int _shownSwing = NotPredicted;
        private AttackPhase _shownPhase;
        private const int NotPredicted = -1;
        private ElementId _infusion = ElementId.None;
        private float _infusionScale;
        private readonly List<GearContribution> _gearScratch = new List<GearContribution>();
        private readonly List<ElementalMultiplier> _resistScratch = new List<ElementalMultiplier>();

        /// <summary>
        /// Read from the command source, whose seat is the player's id (D57); the serialized index
        /// is only the fallback for an actor with no source.
        /// </summary>
        public PlayerId PlayerId => _source != null ? _source.PlayerId : new PlayerId(_playerIndex);

        /// <summary>
        /// Names the source this character answers to, overriding the <c>GetComponent</c> lookup in
        /// <c>OnEnable</c>. Online, a player object can carry both a device source (disabled) and a
        /// <see cref="Net.RemoteCommandSource"/>, and <c>GetComponent</c> would return whichever came
        /// first; the binder decides instead.
        /// </summary>
        internal void BindSource(IPlayerCommandSource source)
        {
            _source = source;
            _sourceBound = source != null;
        }

        public Vector3 Position => _state.Position;
        public Vector3 PreviousPosition => _previous.Position;

        /// <summary>How far from where they are they are still drawn: a guest's own knight, sliding to the host's answer (D62).
        /// Zero for everybody else.</summary>
        public Vector3 CorrectionOffset { get; private set; }

        public Facing Facing => _state.Facing;
        public bool IsGrounded => _state.IsGrounded;

        /// <summary>Off the floor in water. Read from where they are, so a guest's copy knows it too.</summary>
        public bool IsSwimming => !IsGrounded && _driver != null && _driver.TryGetWaterAt(Position.x, out _);


        /// <summary>For drawing. The host's answer can put a predicted knight back into a swing they have been seen to finish, as
        /// when it froze them on a blow that landed: what has been drawn of a swing stays drawn, or it would strike twice.</summary>
        public AttackPhase CombatPhase =>
            _swungAt == _shownSwing && _shownPhase <= AttackPhase.Recovery && _combat.Phase != AttackPhase.Ready && _combat.Phase < _shownPhase
                ? _shownPhase
                : _combat.Phase;

        public AttackTuning CurrentAttack => _combat.CurrentAttack;
        public PlayerCondition Condition => _condition;

        /// <summary>The revive channel this player is running, for the HUD to draw.</summary>
        public ReviveChannel Revive => _revive;

        /// <summary>Channel progress 0–1, for the HUD's bar — it visibly drains in silence.</summary>
        public float ReviveProgress => _revive.IsActive
            ? Mathf.Clamp01(_revive.Progress / _reviveRequiredProgress)
            : 0f;

        /// <summary>How well a press now would meet the heartbeat (D31), 0–1: the pulse to draw.</summary>
        public float ReviveBeat => _revive.IsActive ? ReviveChannel.PressAccuracy(_revive.StepsElapsed + StepsToHost, _reviveBeatSteps) : 0f;

        /// <summary>How many beats of the heart have reached their biggest, or -1 while they revive nobody: the pulse to hear.</summary>
        public int ReviveBeats => _revive.IsActive ? (_revive.StepsElapsed + StepsToHost + _reviveBeatSteps / 2) / _reviveBeatSteps : -1;

        /// <summary>On a guest, how many steps the host will have played before it hears what its own knight presses now. Zero for
        /// everybody else.</summary>
        internal int StepsToHost { get; set; }

        internal float ReviveRange => _reviveRange;
        public float ChargeFraction => _activeKit == null || _activeKit.ChargeThresholdSteps <= 0
            ? 0f
            : Mathf.Clamp01((float)_combat.ChargeSteps / _activeKit.ChargeThresholdSteps);

        /// <summary>The aggregated build (D32/D35): base points plus everything worn.</summary>
        public StatSheet Sheet => _sheet;

        /// <summary>The mana pool the sheet sizes; Magic spends it.</summary>
        public ManaPool Mana => _mana;

        /// <summary>Who this is, for whatever draws them.</summary>
        public CharacterDefinition Definition => _definition;

        /// <summary>The character's own element (D38) — what they cast, and what cannot mark them.</summary>
        public ElementId Element => _element;

        /// <summary>Their element plus the resistance their gear rolled (D40).</summary>
        internal ElementalDefence Defence => new ElementalDefence(_element, _sheet.ElementalResistance);

        /// <summary>The worn weapon's infusion (D19): the element every hit carries, or None.</summary>
        internal ElementId Infusion => _infusion;

        /// <summary>How much of a cast's mark the infusion roll is worth — its rolled magnitude.</summary>
        internal float InfusionScale => _infusionScale;

        /// <summary>The elements currently marking them (D40) — enemies burn players too.</summary>
        public StatusTrack Statuses { get; } = new StatusTrack();

        /// <summary>What the plain Magic press costs right now, for the HUD to mark on the pool.</summary>
        public bool CanCast(MagicCastKind kind) => new MagicContext(_activeMagic, _mana.Current, _leapAvailable).CanCast(kind);

        public float SplashManaCost => _activeMagic.Splash.IsAuthored ? _activeMagic.Splash.ManaCost : 0f;

        /// <summary>The cast currently resolving, for Presentation to draw. None most of the time.</summary>
        public MagicCastKind ActiveCast =>
            CombatPhase == AttackPhase.Active ? _combat.CurrentCast : MagicCastKind.None;

        /// <summary>The cast being wound up or resolving, for Presentation to pose. None outside a cast.</summary>
        public MagicCastKind CastInHand => _combat.IsCasting ? _combat.CurrentCast : MagicCastKind.None;

        /// <summary>The move of the kit being wound up, struck or recovered from, for Presentation to pose. None otherwise.</summary>
        public SwingKind SwingInHand => _combat.Phase == AttackPhase.Ready ? SwingKind.None : _combat.Swing;

        /// <summary>Where in the chain the light in hand sits, 0 for the opener; 0 for any other move.</summary>
        public int LightInChain => _activeKit == null ? 0 : _activeKit.ChainPositionOf(_combat);

        /// <summary>The blow in hand is one of the quick ones.</summary>
        internal bool IsLightBlow => _combat.Swing == SwingKind.Light || _combat.Swing == SwingKind.Pop;

        internal bool Has(AffixId power) => _bag != null && _bag.Inventory.Loadout.Has(power);

        private const float ThirdLightShare = 0.5f;

        private int _burstWait;

        /// <summary>A heavy blow landed: whether the wearer's power bursts with it, at most once a second.</summary>
        internal bool TryBurst()
        {
            if (_burstWait > 0 || IsLightBlow || !Has(AffixId.HeavyBursts))
            {
                return false;
            }

            _burstWait = Core.Simulation.SimulationClock.DefaultStepsPerSecond;
            return true;
        }

        internal void GainMana(float amount) => _mana = _mana.Restored(amount);

        /// <summary>The blow in hand ends a string: the last light, or anything heavy.</summary>
        internal bool IsFinisher => _combat.Swing == SwingKind.Light
            ? LightInChain == _activeKit.ChainLength - 1
            : _combat.Swing != SwingKind.None && !IsLightBlow;

        /// <summary>How far through its windup the attack in hand is: 0 on its first step, 1 at release.</summary>
        public float WindupFraction => _combat.Phase == AttackPhase.Startup && _combat.CurrentAttack.StartupSteps > 0
            ? Mathf.Clamp01((float)_combat.StepsInPhase / _combat.CurrentAttack.StartupSteps)
            : 0f;

        /// <summary>The shape of the cast in flight — reach, radius, depth — as gear made it.</summary>
        public AttackTuning CurrentCastTuning => _combat.CurrentAttack;

        /// <summary>Authored attack damage × this = final base damage; unarmed is exactly 1.</summary>
        internal float DamageScale => _damageScale;

        /// <summary>The worn weapon's class — a bow turns chain Lights into shots (D34).</summary>
        public WeaponClass WeaponClass => _weaponClass;

        /// <summary>Which weapon is in hand: 0 for none.</summary>
        public int WeaponId { get; private set; }

        /// <summary>A bow's Light looses an arrow, so it is aimed and not swung.</summary>
        public bool IsAiming => _weaponClass == WeaponClass.Bow && SwingInHand == SwingKind.Light;

        /// <summary>How good the weapon in hand is: Nothing for none.</summary>
        public QualityRank WeaponRank { get; private set; }

        /// <summary>Arrow flight speed, from the worn bow's roll.</summary>
        internal float ShotSpeed => _shotSpeed;

        /// <summary>
        /// One fixed step. <paramref name="reviveTarget"/> is the downed partner in revive range
        /// this step (or -1), <paramref name="lootInReach"/> whether a drop sits in grab range,
        /// and <paramref name="interactableInReach"/> whether a chest or shopkeeper is beside
        /// them — all computed by the driver, which alone acts on the result. Contextual Light
        /// resolves in priority order: the revive channel first (D25), then the loot grab (D30),
        /// then the chest (D42), then the swing. Loot outranks the chest deliberately: you pick
        /// the drop up, then open the bag to sort it.
        /// <paramref name="isJoined"/> says that partner pressed Light too, and <paramref name="isRising"/> that the one to revive is this very player.
        /// <para>
        /// <paramref name="isPrediction"/> is a guest stepping its own knight ahead of the host's answer (D62): they move, swing
        /// and spend mana, and nothing that is the host's to decide happens — no hit, revive, draught or escape.
        /// </para>
        /// </summary>
        internal ActorStepResult Step(
            int frame, in PlayerCommand command, in ArenaBounds bounds, float dt,
            int reviveTarget, bool lootInReach, bool interactableInReach = false, bool isPrediction = false, bool isJoined = false, bool isRising = false)
        {
            _previous = _state;
            if (_condition.IsSwallowed)
            {
                if (isPrediction)
                {
                    return default;
                }

                // Everything they press is spent in there, so none of it is left over once they are out.
                _condition = _condition.With(_condition.Inside.Step((command.Pressed & NetProtocol.RemoteVerbs) != 0, command.Move.x));
                return new ActorStepResult(-1, 0f, false);
            }

            // Staggered or downed, the player's intent goes nowhere — the body still obeys
            // physics (knockback, gravity), it just takes no orders.
            PlayerCommand effective = _condition.InControl ? command : PlayerCommand.Idle(frame);
            bool frozen = _combat.HitstopSteps > 0;
            if (_combat.Phase != AttackPhase.Ready && (reviveTarget >= 0 || lootInReach || interactableInReach) && !_driver.IsAnyFoeUp)
            {
                // With nobody left to hit, mashing Light must not queue one swing after another: the next press is for what is in reach.
                effective = WithoutLight(effective);
            }

            // The named phases below are the step's contract, in load-bearing order:
            // contextual Light resolves revive before grab before swing; the machine always runs
            // so hitstop counts down; a cast's lift lands after BeginAttack so it is the last
            // word on velocity; hit windows resolve only after the body has moved.
            int completedRevive = PhaseRevive(ref effective, isRising ? command : effective, frozen || isPrediction, _condition.IsDown && !isRising ? -1 : reviveTarget, isJoined, isRising, out float reviveFraction);
            bool grabbedLoot = ClaimLight(ref effective, frozen, lootInReach, completedRevive);
            bool opened = ClaimLight(ref effective, frozen, interactableInReach, completedRevive);
            if (!isPrediction)
            {
                PhaseQuickUse(effective, frozen);
            }

            CombatStepResult combat = PhaseCombatMachine(effective);
            PhaseJump(effective, frozen);
            if (frozen)
            {
                // Hitstop freezes the whole character — the machine above only counted it down.
                return new ActorStepResult(completedRevive, reviveFraction, grabbedLoot, opened);
            }

            PhaseVitals(dt, isPrediction ? null : _bag);
            PhaseCastAndAttack(effective, combat, bounds.GroundY);
            PhaseMovement(effective, ClampFor(bounds), dt);
            if (!isPrediction)
            {
                PhaseHitWindows(combat);
            }

            transform.position = _state.Position;
            return new ActorStepResult(completedRevive, reviveFraction, grabbedLoot, opened);
        }

        /// <summary>
        /// Contextual Light's first claim (D17/D25): beside a downed partner the press channels
        /// instead of swinging, and only from combat-Ready — a swing or charge in flight keeps
        /// its buttons. While the channel runs, attack presses never reach the machine; each
        /// press earns by its heartbeat timing, and accuracy prices the revive (D31).
        /// </summary>
        private int PhaseRevive(
            ref PlayerCommand effective, in PlayerCommand pressed, bool frozen, int reviveTarget, bool isJoined, bool isRising, out float reviveFraction)
        {
            reviveFraction = 0f;
            int completedRevive = -1;
            if (!frozen)
            {
                bool mayChannel = isRising || _condition.InControl && _combat.Phase == AttackPhase.Ready;
                _revive = ReviveChannel.Next(
                    _revive,
                    (pressed.Pressed & CommandButtons.Light) != 0,
                    reviveTarget,
                    mayChannel,
                    _reviveBeatSteps,
                    _reviveRushSteps,
                    _revivePumpDecaySteps);
                _revive = isJoined && _definition != null && _definition.ReviveOwnPress > 0f ? _revive.Joined(_definition.ReviveOwnPress, _reviveBeatSteps) : _revive;
                if (_revive.IsComplete(_reviveRequiredProgress))
                {
                    completedRevive = _revive.TargetIndex;
                    reviveFraction = ReviveChannel.RestoredFraction(
                        _revive.AverageAccuracy,
                        _reviveMinHealthFraction, _reviveMaxHealthFraction);
                    _revive = ReviveChannel.Inactive;
                }
            }

            if (_revive.IsActive)
            {
                effective = WithoutAttacks(effective);
            }

            return completedRevive;
        }

        /// <summary>
        /// Contextual Light's claims before the swing: beside a drop the press takes it (D30), and beside a chest or
        /// shopkeeper it opens it (D42). A claimed press leaves the command, so whichever asks first wins it: you take the
        /// loot, then open the bag to sort it. A downed partner outranks both.
        /// </summary>
        private bool ClaimLight(ref PlayerCommand effective, bool frozen, bool inReach, int completedRevive)
        {
            if (frozen || !inReach || _revive.IsActive || completedRevive >= 0
                || !_condition.InControl || _combat.Phase != AttackPhase.Ready
                || (effective.Pressed & CommandButtons.Light) == 0)
            {
                return false;
            }

            effective = WithoutLight(effective);
            return true;
        }

        /// <summary>
        /// The quick-use press (D37): drinks whatever the slot holds. `effective` is already
        /// idle without control, so the downed and staggered never quaff. A press in a hit pause waits for its end.
        /// </summary>
        private void PhaseQuickUse(in PlayerCommand effective, bool frozen)
        {
            _quickUseWaits |= effective.WasPressed(CommandButtons.Equipment);
            if (frozen || _bag == null || !_quickUseWaits)
            {
                return;
            }

            _quickUseWaits = false;
            QuickUseResult quick = _bag.Inventory.UseQuickSlot(_quickUseCooldownSteps);
            if (quick.Used)
            {
                // The draught left the sack: whoever watches the bag — a partner's open chest, the host's copy for
                // a guest — hears it, as every other change to the sack is heard.
                _bag.Stash.NotifyChanged();
            }

            if (quick.Used && quick.RestoreFraction > 0f)
            {
                if (quick.Restores == RestoreKind.Mana)
                {
                    _mana = _mana.Restored(quick.RestoreFraction * _sheet.MaxMana);
                }
                else
                {
                    _condition = _condition.Healed(quick.RestoreFraction * _sheet.MaxHealth);
                }
            }

            if (quick.FiredActive && _driver != null)
            {
                _driver.ResolveEquipmentActive(this, quick);
            }
        }

        /// <summary>
        /// The combat machine always runs — during hitstop it only counts the freeze down. The
        /// leap restores on ground contact first (D39): once per airborne, never an infinite
        /// mana-priced climb.
        /// </summary>
        private CombatStepResult PhaseCombatMachine(in PlayerCommand effective)
        {
            if (_state.IsGrounded)
            {
                _leapAvailable = true;
            }

            if (effective.WasPressed(CommandButtons.Jump))
            {
                _combat = _combat.WithoutBuffer();
            }

            var magic = new MagicContext(_activeMagic, _mana.Current, _leapAvailable);
            CombatStepResult combat = CombatMachine.Step(
                _combat, effective, _activeKit, magic, _state.IsGrounded);
            _combat = combat.State;
            return combat;
        }

        /// <summary>
        /// Jump always answers: pressed in a swing, a charge or a hit pause, it is remembered as attacks are, and ends what may
        /// be ended (D26). The motor then finds it waiting and jumps.
        /// </summary>
        private void PhaseJump(in PlayerCommand effective, bool frozen)
        {
            bool isBusy = frozen || _combat.Phase != AttackPhase.Ready;
            if (isBusy && effective.WasPressed(CommandButtons.Jump))
            {
                _state = _state.WithJump(_activeKit.InputBufferSteps);
            }

            if (!frozen && _state.JumpBufferedFor > 0 && _state.IsGrounded && _combat.YieldsToAJump)
            {
                _combat = _combat.Ended();
            }
        }

        /// <summary>Grace, stagger, mana regen, and the quick slot's cooldown all tick here.</summary>
        private void PhaseVitals(float dt, PlayerInventory bag)
        {
            _condition = _condition.Step();
            _mana = _mana.Step(_sheet.ManaRegen, dt);
            _burstWait--;
            if (bag != null)
            {
                bag.Inventory.Step();
            }
        }

        /// <summary>
        /// Casts spend and attacks begin. The lift lands *after* BeginAttack, never before:
        /// starting an attack in the air zeroes vertical speed so the swing hangs (the aerial
        /// rule), and a lunge snap zeroes velocity outright — either would eat the climb the leap exists to give.
        /// </summary>
        private void PhaseCastAndAttack(in PlayerCommand effective, in CombatStepResult combat, float ground)
        {
            if (combat.CastStarted)
            {
                // The machine confirmed it was affordable; the pool is ours to spend (D39).
                _mana = _mana.Spent(combat.ManaSpent);
                if (combat.Cast == MagicCastKind.Leap)
                {
                    _leapAvailable = false;
                }
            }

            if (combat.AttackStarted)
            {
                _swungAt = effective.Frame;
                if (combat.Attack.ResolvesOnLanding)
                {
                    _combat = _combat.With(_activeKit.SlamFrom(combat.Attack, _state.Position.y - ground));
                }

                BeginAttack(effective, combat.Attack);
            }

            if (combat.CastStarted && combat.LiftSpeed > 0f)
            {
                _state = WithLift(_state, combat.LiftSpeed);
            }
        }

        /// <summary>
        /// The clamp this body actually obeys. D53: a downed player is exempt from the arena's
        /// horizontal clamp, so the body stays exactly where it fell rather than being dragged an
        /// arena forward the moment their partner advances. The clamp is the gate (D48) and it is
        /// a <c>Mathf.Clamp</c> applied to every body every step, so moving its floor never walks
        /// anyone anywhere — it puts them there, instantly, at no speed, and that is what the
        /// abandoned partner looked like.
        /// <para>
        /// The exemption widens rather than removes: the bounds are stretched just far enough to
        /// contain the body where it already lies, so the arena's floor can neither pull it forward
        /// nor push it further out than it already is. The depth band and the ground plane are
        /// untouched — a body still obeys gravity and still lies inside the playable depth.
        /// </para>
        /// <para>
        /// This answers the clamp, and only the clamp. It is a bound on position, so anything that
        /// hands the body velocity moves it right through the widened box, which then re-centres on
        /// the new position — a partner's swing did exactly that until <see cref="ApplyImpulse"/>
        /// learned to refuse. The two halves are only correct together, and neither is worth much
        /// alone.
        /// </para>
        /// <para>
        /// Reviving is unchanged (D25/D31), so there is a real window to walk back while the arena
        /// is still open; it closes when the survivor crosses into the next arena and the clamp
        /// moves past the body.
        /// </para>
        /// </summary>
        private ArenaBounds ClampFor(in ArenaBounds bounds)
        {
            if (!_condition.IsDown)
            {
                return bounds;
            }

            float x = _state.Position.x;
            return new ArenaBounds(
                Mathf.Min(bounds.MinX, x), Mathf.Max(bounds.MaxX, x), bounds.GroundY);
        }

        /// <summary>The motor step, shaped by the combat phase: free, rooted to a lunge, or swinging.</summary>
        private void PhaseMovement(in PlayerCommand effective, in ArenaBounds bounds, float dt)
        {
            AttackPhase phase = _combat.Phase;
            int jumpWaits = _combat.WillYieldToAJump ? _state.JumpBufferedFor : Mathf.Max(0, _state.JumpBufferedFor - 1);
            MovementTuning stepTuning = _thrownSteps > 0
                ? _tuning.Thrown(_thrownSteps * dt)
                : InWater(SlowedByStatuses(_activeTuning), phase);
            if (phase == AttackPhase.Ready)
            {
                _attackRooted = false;
                _lungeStepsLeft = 0;
                _state = CharacterMotor.Step(_state, effective, stepTuning, bounds, dt);
                jumpWaits = _state.JumpBufferedFor;
            }
            else if (_attackRooted)
            {
                // In lunge range the snap owns the body: scoot toward the target, then hold.
                StepLunge(bounds);
            }
            else
            {
                // Out of range nothing roots: Lights move freely, Heavies
                // and charging at their reduced speed, and an airborne swing hangs — vertical
                // speed stays zeroed through startup and the hit window, recovery falls normally.
                // The slam is the exception: it dives instead of hanging.
                // The leap is the one airborne action that must not hang: its whole point is the
                // climb, so a cast never stalls gravity.
                bool stallGravity = !_state.IsGrounded
                    && (phase == AttackPhase.Startup || phase == AttackPhase.Active)
                    && !_combat.CurrentAttack.ResolvesOnLanding
                    && !_combat.IsCasting;
                MovementTuning tuning = stallGravity ? stepTuning.Scaled(gravity: 0f) : stepTuning;
                _state = CharacterMotor.Step(_state.WithJump(0), CombatMove(effective, phase), tuning, bounds, dt);
                StepLunge(bounds);
            }

            _state = _state.WithJump(jumpWaits);
            _thrownSteps = _state.IsGrounded ? 0 : _thrownSteps;
        }

        /// <summary>The tuning as water changes it where this body is. Coming into it lifts them off the floor, so it shows that they
        /// float. The slam dives through it as through air: its blow waits for the floor.</summary>
        private MovementTuning InWater(in MovementTuning tuning, AttackPhase phase)
        {
            bool wasSwimming = _swimming;
            SwimSpec water = default;
            _swimming = _driver != null && !_condition.IsDown && _driver.TryGetWaterAt(_state.Position.x, out water);
            if (!_swimming || (phase != AttackPhase.Ready && _combat.CurrentAttack.ResolvesOnLanding))
            {
                return tuning;
            }

            if (!wasSwimming)
            {
                _state = WithLift(_state, water.RiseSpeed);
            }

            return tuning.Swimming(water);
        }

        /// <summary>An opened hit window resolves through the driver: cast, arrow, or swing.</summary>
        private void PhaseHitWindows(in CombatStepResult combat)
        {
            if (!combat.HitWindowOpened || _driver == null)
            {
                return;
            }

            if (combat.Cast != MagicCastKind.None)
            {
                MagicCast spell = _activeMagic.For(combat.Cast);
                if (spell.Delivery == CastDelivery.Projectile)
                {
                    // D46: a projectile cast looses a bolt down the lane instead of testing
                    // a shape — Ice's trade for its range.
                    _driver.SpawnCastBolt(this, combat.Attack, spell.ProjectileSpeed);
                }
                else
                {
                    // A cast resolves through the same geometry a swing does — the line in
                    // front, the aura's circle around — but priced as magic, not as a weapon.
                    _driver.ResolveCast(this, combat.Attack, combat.Cast);
                }
            }
            else if (_weaponClass == WeaponClass.Bow && IsChainLight(combat.Attack))
            {
                // The bow's identity (D34/§2.2): a chain Light looses an arrow instead of a
                // melee window; Heavy and the aerials keep their swings even with a bow worn.
                _driver.SpawnPlayerShot(this, combat.Attack);
            }
            else
            {
                _driver.ResolveHits(this, combat.Attack);
                if (combat.Attack.Equals(_activeKit.StepAt(_activeKit.ChainLength - 1).OnLight) && Has(AffixId.ThirdLightShoots))
                {
                    _driver.SpawnPlayerShot(this, combat.Attack.WithPower(_statTuning.UnarmedDamage * ThirdLightShare, 0f));
                }
            }
        }

        internal void ApplyHitstop(int steps) => _combat = _combat.WithHitstop(steps);

        /// <summary>
        /// An enemy's landed hit. Grace and the downed
        /// state swallow it whole; otherwise the defence stat shaves the damage (D26/D35), then
        /// damage, stagger, the shove, and the victim's hitstop land together, and a damaging hit
        /// interrupts whatever swing was in flight. Returns what actually landed, so the number
        /// the couch sees is the number the pool lost.
        /// </summary>
        internal float ApplyEnemyHit(in HitResult hit)
        {
            if (_condition.IsInvulnerable)
            {
                return 0f;
            }

            float damage = hit.Damage * (1f - _sheet.Defence);
            _condition = _condition.Hit(damage, _hitStaggerSteps, _hitGraceSteps);
            if (damage > 0f)
            {
                DropWhatTheyDid();
                _revive = _revive.Struck(_definition != null ? _definition.ReviveLostToHit : 0f);
            }

            ApplyImpulse(hit.Impulse);
            ApplyHitstop(hit.HitstopSteps);
            return damage;
        }

        /// <summary>
        /// One status tick (D40). Defence never shaves it — that stat answers hits, and a burn is
        /// not a hit — and it never staggers, shoves, or interrupts a swing: it only removes
        /// health. Grace does not save you either, because waiting out a burn behind i-frames
        /// would make the mark meaningless. Returns what landed.
        /// </summary>
        internal float ApplyStatusDamage(float damage)
        {
            if (damage <= 0f || _condition.IsDown)
            {
                return 0f;
            }

            _condition = _condition.Drained(damage);
            if (_condition.IsDown)
            {
                Statuses.Clear();
            }

            return damage;
        }

        /// <summary>
        /// A reaction's hold (D41) — the one status effect that does take control away, because a
        /// chain-stun that did not would not be a chain-stun. It grants no grace: the hold is the
        /// point, and the setup that earned it deserves the follow-up.
        /// </summary>
        internal void ApplyStun(int steps)
        {
            if (steps <= 0 || _condition.IsDown)
            {
                return;
            }

            _condition = _condition.Held(steps);
            DropWhatTheyDid();
        }

        private void DropWhatTheyDid()
        {
            _combat = CombatState.Ready;
            _state = _state.WithJump(0);
            _quickUseWaits = false;
        }

        /// <summary>Swallowed: nothing they had in hand goes on, and what burned them is out, so nobody goes down in there.</summary>
        internal void GoInside(in Swallowed inside)
        {
            _condition = _condition.With(inside);
            _combat = CombatState.Ready;
            _revive = ReviveChannel.Inactive;
            Statuses.Clear();
        }

        internal void HoldInside(Vector3 at)
        {
            _state = MotorState.AtRest(at, _state.Facing);
            transform.position = at;
        }

        internal void HelpOut(int presses) => _condition = _condition.With(_condition.Inside.Helped(presses));

        internal void LetOut(int graceSteps) => _condition = _condition.LetOut(graceSteps);

        /// <summary>The stage throws them onto a spot, or an enemy spits them out: out of their player's hands until they come down on it.</summary>
        internal void Throw(Vector3 onto, int steps, float dt)
        {
            ApplyStun(steps);
            _thrownSteps = steps;
            _state = _state.Thrown(onto, _tuning.Thrown(steps * dt), steps * dt);
        }

        /// <summary>Life steal's return (D35): heals never overfill, never stand the downed up.</summary>
        internal void Heal(float amount) => _condition = _condition.Healed(amount);

        /// <summary>Back up with nobody's help, on the least a revive gives.</summary>
        internal void RiseAlone() => ApplyRevive(_reviveMinHealthFraction);

        /// <summary>A completed partner channel stands this player back up (D25); the fraction
        /// is what the reviver's mash pace earned (D29). Grace is this player's own.</summary>
        internal void ApplyRevive(float healthFraction) =>
            _condition = _condition.Revived(healthFraction, _reviveGraceSteps);

        /// <summary>
        /// Who this player is, decided at character select (D51). Before enable it is simply
        /// stored, so the binder can run ahead of everything else and let <c>OnEnable</c> build
        /// from it; after, the kit, stats, and pools rebuild from the new definition on the spot.
        /// </summary>
        internal void SetDefinition(CharacterDefinition definition)
        {
            _definition = definition;
            if (!isActiveAndEnabled || _driver == null)
            {
                return;
            }

            ApplyDefinition();
            _activeKit = _kit;
            _activeMagic = _magic;
            _activeTuning = _tuning;
            _mana = ManaPool.Full(_statTuning.BaseMaxMana);
            _condition = PlayerCondition.Fresh(_definition != null ? _definition.MaxHealth : 100f);
            RefreshStats();
        }

        /// <summary>Everything read straight off the definition. Split out of <c>OnEnable</c> so
        /// a character chosen at the front door can be applied without re-running the rest of
        /// enable — registration, the bag subscription, the captured spawn point.</summary>
        private void ApplyDefinition()
        {
            _tuning = _definition != null ? _definition.ToRuntime() : MovementTuning.Default;
            _kit = _definition != null ? _definition.CombatKitToRuntime() : CombatKit.Default;
            _statTuning = _definition != null ? _definition.ToStatTuning() : StatTuning.Default;
            _magic = _definition != null ? _definition.MagicKitToRuntime() : default;
            _element = _definition != null ? _definition.Element : ElementId.None;
            _hitStaggerSteps = _definition != null ? _definition.HitStaggerSteps : 15;
            _hitGraceSteps = _definition != null ? _definition.HitGraceSteps : 30;
            _reviveRequiredProgress = _definition != null ? _definition.ReviveRequiredProgress : 10f;
            _reviveBeatSteps = _definition != null ? _definition.ReviveBeatSteps : 45;
            _reviveRushSteps = _definition != null ? _definition.ReviveRushSteps : 15;
            _revivePumpDecaySteps = _definition != null ? _definition.RevivePumpDecaySteps : 60;
            _reviveMinHealthFraction = _definition != null ? _definition.ReviveMinHealthFraction : 0.25f;
            _reviveMaxHealthFraction = _definition != null ? _definition.ReviveMaxHealthFraction : 0.65f;
            _reviveRange = _definition != null ? _definition.ReviveRange : 1.8f;
            _reviveGraceSteps = _definition != null ? _definition.ReviveGraceSteps : 60;
            _quickUseCooldownSteps = _definition != null ? _definition.QuickUseCooldownSteps : 180;
        }

        /// <summary>Where the next attempt reset puts this player (D49): the stage's spawn, then
        /// each checkpoint room as it is reached.</summary>
        internal void SetSpawnPoint(Vector3 position)
        {
            _spawnPosition = position;
            _spawnCaptured = true;
        }

        /// <summary>Stands the player somewhere new, at rest, with nothing carried over — a
        /// stage launch or a resume, never a teleport mid-fight.</summary>
        internal void PlaceAt(Vector3 position)
        {
            _state = MotorState.AtRest(position);
            _previous = _state;
            _lungePerStep = Vector3.zero;
            _lungeStepsLeft = 0;
            _attackRooted = false;
            transform.position = position;
        }

        /// <summary>
        /// The attempt-over reset: back to the spawn point, full health, clean combat state.
        /// </summary>
        internal void ResetForAttempt()
        {
            float maxHealth = _sheet.MaxHealth > 0f
                ? _sheet.MaxHealth
                : (_definition != null ? _definition.MaxHealth : 100f);
            _condition = PlayerCondition.Fresh(maxHealth);
            _mana = ManaPool.Full(_sheet.MaxMana);
            _combat = CombatState.Ready;
            _revive = ReviveChannel.Inactive;
            Statuses.Clear();
            _leapAvailable = true;
            _lungePerStep = Vector3.zero;
            _lungeStepsLeft = 0;
            _attackRooted = false;
            _state = MotorState.AtRest(_spawnPosition);
            _previous = _state;
            transform.position = _spawnPosition;
        }

        /// <summary>A chest room reached: health and mana are full again, and nothing else changes.</summary>
        internal void Rest()
        {
            Heal(_sheet.MaxHealth);
            _mana = ManaPool.Full(_sheet.MaxMana);
        }

        /// <summary>
        /// Tests and debug only: this player goes down now, as if a hit had finished them. The
        /// attempt flow (D25) takes it from here, so the wipe path a smoke suite walks is the
        /// same one a real death walks — a real wipe would need a fight, and the tripwire (D45)
        /// deliberately runs with spawns off so a stray grunt can never be the reason it is red.
        /// </summary>
        internal void DebugDown() => _condition = _condition.Drained(_condition.Health.Max + 1f);

        /// <summary>
        /// A partner's shove (D21): replaces velocity, never touches health — and never reaches a
        /// body on the floor (D53).
        /// <para>
        /// The guard lives here rather than at the driver's two partner branches because it is a
        /// property of the body, not of any one thing that swings at it: a downed player is
        /// immovable, and the next caller to find them cannot forget that. Guarding the call sites
        /// instead would rebuild the exact shape of the bug — the enemy path was checked and the
        /// partner path was not — and guarding <c>CollectCandidates</c> would make a downed partner
        /// untargetable outright, which silently forecloses any friendly effect that has to find
        /// them and swallows the contact event with it. The swing still lands and still announces
        /// itself; it simply moves nothing.
        /// </para>
        /// <para>
        /// <see cref="ClampFor"/> alone did not cover this, which is the whole reason the guard
        /// exists: the exemption bounds a body's <em>position</em>, so anything handing it velocity
        /// travels straight through the widened box, and the box re-centres on wherever the body
        /// ended up. Without this guard one Heavy moves a corpse 0.81 units, and enough
        /// swings in one direction walk it forward — abandoning a partner made free again, a swing
        /// at a time.
        /// </para>
        /// <para>
        /// <see cref="PlayerCondition.IsDown"/> and not <see cref="PlayerCondition.IsInvulnerable"/>:
        /// grace is a standing player's i-frames and a partner may still shove them, which is D21's
        /// business and none of D53's. The enemy path never arrives here while down anyway —
        /// <see cref="ApplyEnemyHit"/> swallows a hit whole while invulnerable, and down is
        /// invulnerable.
        /// </para>
        /// </summary>
        internal void ApplyImpulse(Vector3 velocity)
        {
            if (_condition.IsDown)
            {
                return;
            }

            _state = _state.Knocked(velocity, _tuning, _state.JumpBufferedFor);
        }

        /// <summary>
        /// The planar speed carried into the current swing, captured before any lunge zeroes it.
        /// Feeds the momentum-knockback bonus — the scripted snap itself never counts as momentum.
        /// </summary>
        internal Vector3 StrikeMomentum => _strikeMomentum;

        internal Vector3 Velocity => _state.Velocity;

        /// <summary>The crowding nudge: position only — velocity is never cushioned.</summary>
        internal void ApplySeparation(Vector3 push, in ArenaBounds bounds)
        {
            _state = _state.Nudged(push, ClampFor(bounds));
            transform.position = _state.Position;
        }

        private void BeginAttack(in PlayerCommand command, in AttackTuning attack)
        {
            _strikeMomentum = new Vector3(_state.Velocity.x, 0f, _state.Velocity.z);

            // The stick aims (D19). Chosen here; a free-moving whiff may still re-aim by moving.
            Facing facing = command.Move.x > 0.01f ? Facing.Right
                : command.Move.x < -0.01f ? Facing.Left
                : _state.Facing;

            _lungePerStep = Vector3.zero;
            _lungeStepsLeft = 0;
            _attackRooted = false;

            Vector3 velocity = _state.Velocity;
            if (!_state.IsGrounded)
            {
                // The air stall: the swing hangs, and recovery resumes the fall from zero.
                // The slam dives at full fall speed instead — the shadow marks where it ends.
                velocity.y = attack.ResolvesOnLanding ? -_tuning.MaxFallSpeed : 0f;
            }

            // The slam never lunges: its aim is the shadow mark (D14), not magnetism — and a
            // bow's Light is a shot, so it never scoots toward what it can hit from here.
            Vector3 target = default;
            bool hasTarget = !attack.ResolvesOnLanding
                && !(_weaponClass == WeaponClass.Bow && IsChainLight(attack))
                && _driver != null
                && _driver.TryPickLungeTarget(this, attack, out target);
            if (hasTarget)
            {
                Vector3 travel = HitResolver.LungeEnd(_state.Position, attack, target) - _state.Position;
                if (travel.sqrMagnitude >= 1e-4f)
                {
                    int steps = Mathf.Max(1, attack.StartupSteps);
                    _lungePerStep = travel / steps;
                    _lungeStepsLeft = steps;
                }

                // Grounded the snap roots; airborne it sheds carried momentum instead, so the
                // scoot pulls at the grounded rate over the grounded range — consistency over
                // overshoot — while drift-steering and the fall stay live.
                _attackRooted = _state.IsGrounded;
                velocity = Vector3.zero;
            }

            _state = new MotorState(
                _state.Position, velocity, facing, _state.IsGrounded, _state.StepsSinceGrounded,
                _state.JumpBufferedFor);
        }

        /// <summary>
        /// One step of the scoot toward the target. On the ground the lunge owns the body, so it carries no speed; in the
        /// air velocity and stick drift stay live, and the scoot converts the hit without the rooted feel.
        /// </summary>
        private void StepLunge(in ArenaBounds bounds)
        {
            if (_lungeStepsLeft <= 0)
            {
                return;
            }

            _lungeStepsLeft -= 1;
            _state = _state.Nudged(_lungePerStep, bounds);
            if (_attackRooted)
            {
                _state = _state.Knocked(Vector3.zero, _tuning, _state.JumpBufferedFor);
            }
        }

        private static PlayerCommand WithoutAttacks(in PlayerCommand command) => new PlayerCommand(
            command.Frame,
            command.Move,
            command.Held & ~(CommandButtons.Light | CommandButtons.Heavy),
            command.Pressed & ~(CommandButtons.Light | CommandButtons.Heavy),
            command.Released & ~(CommandButtons.Light | CommandButtons.Heavy));

        private static PlayerCommand WithoutLight(in PlayerCommand command) => new PlayerCommand(
            command.Frame,
            command.Move,
            command.Held & ~CommandButtons.Light,
            command.Pressed & ~CommandButtons.Light,
            command.Released & ~CommandButtons.Light);

        private PlayerCommand CombatMove(in PlayerCommand command, AttackPhase phase)
        {
            float scale = phase == AttackPhase.Charging
                ? _kit.Heavy.MoveSpeedScale
                : _combat.CurrentAttack.MoveSpeedScale;
            return new PlayerCommand(
                command.Frame,
                command.Move * scale,
                command.Held & ~CommandButtons.Jump,
                command.Pressed & ~CommandButtons.Jump,
                command.Released & ~CommandButtons.Jump);
        }

        /// <summary>
        /// Rebuilds the cached sheet and everything derived from it — the swing-scaled kit, the
        /// speed-scaled tuning, the resized pools (only on loadout or allocation changes, never per step).
        /// </summary>
        internal void RefreshStats()
        {
            _gearScratch.Clear();
            _resistScratch.Clear();
            _infusion = ElementId.None;
            _infusionScale = 0f;
            BaseStats allocations = BaseStats.Zero;
            if (_bag != null)
            {
                Loadout loadout = _bag.Inventory.Loadout;
                loadout.CollectContributions(_gearScratch);
                loadout.CollectElementalResistances(_resistScratch);
                loadout.TryGetInfusion(out _infusion, out _infusionScale);
                allocations = _bag.Ledger.Allocations;
            }

            // An infused weapon's wielder passive (D46 as amended): Earth's skull crits, Air's
            // knockback — one more contribution in the pile, scaled by the roll like every affix.
            if (!_infusion.IsNone && _driver != null
                && _driver.Elements.TryGet(_infusion, out ElementSpec infused)
                && (infused.InfusionCritChance > 0f || infused.InfusionKnockback > 0f))
            {
                _gearScratch.Add(new GearContribution(
                    critChance: infused.InfusionCritChance * _infusionScale,
                    knockbackBonus: infused.InfusionKnockback * _infusionScale));
            }

            _sheet = StatSheet.Build(allocations, _statTuning, _gearScratch, _resistScratch, _driver != null ? _driver.Trials.MagicPerMana : 0f);
            _damageScale = _statTuning.UnarmedDamage > 0f
                ? _sheet.WeaponDamage / _statTuning.UnarmedDamage
                : 1f;
            ItemInstance weapon = _bag != null ? _bag.Inventory.Loadout.Weapon : default;
            _weaponClass = weapon.IsEmpty ? WeaponClass.None : weapon.WeaponClass;
            WeaponId = weapon.DefinitionId;
            WeaponRank = weapon.Quality;
            _shotSpeed = weapon.ShotSpeed > 0f ? weapon.ShotSpeed : 12f;
            _activeKit = _kit.ScaledBySwingSpeed(_sheet.SwingSpeedMultiplier);
            _activeMagic = _magic.ScaledByGear(_sheet.MagicDamage, _sheet.MagicRange, _sheet.MagicPower);
            _activeTuning = _tuning.Scaled(speed: _sheet.NetMoveSpeedMultiplier);
            _condition = _condition.Resized(_sheet.MaxHealth);
            _mana = _mana.Resized(_sheet.MaxMana);
        }

        private bool IsChainLight(in AttackTuning attack)
        {
            for (int i = 0; i < _activeKit.ChainLength; i++)
            {
                if (_activeKit.StepAt(i).OnLight.Equals(attack))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The leap's boost: vertical speed is replaced rather than added, so the climb is the same
        /// whether it is spent rising or falling — the constant-promise rule D18 set for the base
        /// jump, kept for the layered one.
        /// </summary>
        private static MotorState WithLift(in MotorState state, float liftSpeed) => new MotorState(
            state.Position,
            new Vector3(state.Velocity.x, liftSpeed, state.Velocity.z),
            state.Facing,
            false,
            state.StepsSinceGrounded,
            0);

        /// <summary>
        /// An active chill reshapes this step's tuning (D46); the Speed stat's slow resistance
        /// softens it, capped so slows always matter a little (D35).
        /// </summary>
        private MovementTuning SlowedByStatuses(in MovementTuning tuning)
        {
            float scale = Statuses.MoveScale;
            if (scale >= 1f)
            {
                return tuning;
            }

            return tuning.Scaled(speed: 1f - _sheet.SlowedBy(1f - scale));
        }

        /// <summary>This player as the host simulates them, for the snapshot (D58). The derived stats
        /// never travel — only what they are derived from does.</summary>
        internal PlayerSnapshot CaptureReplica(int openScreen, int grabCount, int refusedSteps) =>
            new PlayerSnapshot(
                PlayerId.Value, _state, _combat, _condition, _revive, _mana, _leapAvailable,
                Statuses.ToArray(), openScreen, grabCount, refusedSteps, _bag != null ? _bag.Inventory.QuickCooldownRemaining : 0,
                new CarriedMotion(_lungePerStep, _lungeStepsLeft, _attackRooted, _swimming, _thrownSteps));

        /// <summary>
        /// The guest's copy of this player, set to what the host simulated (D58).
        /// <c>_previous</c> takes the last applied state, so <c>InterpolatedVisual</c>'s
        /// per-step lerp is exactly as smooth as it is on the host. Never called on a host.
        /// </summary>
        internal void ApplyReplica(in PlayerSnapshot snapshot)
        {
            // The visual slides from the previous state, so across a teleport that state is the new one too.
            _previous = NetProtocol.IsTeleport(_state.Position, snapshot.Motor.Position) ? snapshot.Motor : _state;
            _state = snapshot.Motor;
            _combat = snapshot.Combat;
            _condition = snapshot.Condition;
            _revive = snapshot.Revive;
            _mana = snapshot.Mana;
            _leapAvailable = snapshot.LeapAvailable;
            Statuses.Restore(snapshot.Statuses);
            _lungePerStep = snapshot.Carried.LungePerStep;
            _lungeStepsLeft = snapshot.Carried.LungeSteps;
            _attackRooted = snapshot.Carried.IsRooted;
            _swimming = snapshot.Carried.IsSwimming;
            _thrownSteps = snapshot.Carried.ThrownSteps;
            if (_bag != null)
            {
                _bag.Inventory.QuickCooldownRemaining = snapshot.QuickCooldown;
            }

            transform.position = _state.Position;
        }

        /// <summary>The host's answer has moved them: they stay drawn where they were and slide over. Further than a slide is a
        /// teleport, and drawn as one.</summary>
        internal void SlideFrom(Vector3 drawn)
        {
            Vector3 offset = CorrectionOffset + drawn - Position;
            CorrectionOffset = NetProtocol.IsTeleport(offset, Vector3.zero) ? Vector3.zero : offset;
        }

        /// <summary>A local step begins: they stand where the last one left them, and what is left of a correction shrinks.</summary>
        internal void Settle(bool isPredicted)
        {
            _shownPhase = CombatPhase;
            _shownSwing = isPredicted ? _swungAt : NotPredicted;
            _previous = _state;
            CorrectionOffset *= NetProtocol.CorrectionDecayPerStep;
        }

        private void OnEnable()
        {
            // Built in OnEnable, not Awake, so a domain reload mid-play rebuilds everything —
            // Awake does not re-run after a recompile, which would leave the kit null.
            // SimulationDriver does the same for the same reason.
            if (!_sourceBound)
            {
                _source = GetComponent<IPlayerCommandSource>();
            }
            ApplyDefinition();
            _activeKit = _kit;
            _activeMagic = _magic;
            _activeTuning = _tuning;
            _mana = ManaPool.Full(_statTuning.BaseMaxMana);
            _condition = PlayerCondition.Fresh(_definition != null ? _definition.MaxHealth : 100f);
            _state = MotorState.AtRest(transform.position);
            _previous = _state;

            if (!_spawnCaptured)
            {
                _spawnPosition = transform.position;
                _spawnCaptured = true;
            }

            _driver = SimulationDriver.Find(_driver);

            if (_driver == null)
            {
                Debug.LogError($"{name}: no SimulationDriver in the scene — this character will never move.", this);
                return;
            }

            _bag = GetComponent<PlayerInventory>();
            if (_bag != null)
            {
                // The sheet rebuilds itself whenever the bag moves — no caller anywhere has to remember to ask.
                _bag.Changed += RefreshStats;
            }

            RefreshStats();
            _driver.Characters.Register(this);
        }

        private void OnDisable()
        {
            if (_bag != null)
            {
                _bag.Changed -= RefreshStats;
            }

            if (_driver != null)
            {
                _driver.Characters.Unregister(this);
            }
        }
    }
}
