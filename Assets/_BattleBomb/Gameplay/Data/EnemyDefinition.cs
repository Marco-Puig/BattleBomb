using System;
using System.Collections.Generic;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Feel;
using BattleBomb.Core.Items;
using BattleBomb.Core.Movement;
using UnityEngine;

namespace BattleBomb.Gameplay.Data
{
    /// <summary>
    /// Authoring format for one enemy (D22): archetype behaviour tuning, vitals, resistances, and
    /// the D23 reward inputs — a data asset in, an <see cref="EnemySpec"/> out. A region's roster
    /// is a set of these; a new enemy is never a new class (pillar 3). One creature at several sizes is
    /// one of these each: the slimes are a grunt, a ranged and a brute.
    /// </summary>
    [CreateAssetMenu(menuName = "BattleBomb/Enemy Definition", fileName = "EnemyDefinition")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        [SerializeField] private EnemyArchetype _archetype = EnemyArchetype.Grunt;

        [Tooltip("The region skin's element (D22) — an authored asset, empty for kinetic-only (D38).")]
        [SerializeField] private ElementDefinition _element;

        [Header("Attacks")]
        [Tooltip("It takes them in turn, beginning with the first.")]
        [SerializeField] private EnemyAttack[] _attacks = { new EnemyAttack() };

        [Tooltip("Set, and the first of its attacks swallows the nearest it hits. It is never an elite: the room inside it is theirs.")]
        [SerializeField] private SwallowTuning _swallow;

        [Tooltip("The beat between attacks — the player's opening.")]
        [SerializeField] private int _cooldownSteps = 45;

        [Tooltip("Off for the brute: player hits never flinch him (D26 — dodge, don't interrupt).")]
        [SerializeField] private bool _interruptible = true;

        [Tooltip("Flinch length when a player hit interrupts, or once the player inside it is out.")]
        [SerializeField] private int _staggerSteps = 20;

        [Header("Ranged / Caster")]
        [SerializeField] private float _projectileSpeed = 8f;

        [Tooltip("Retreat when the target is nearer than this on X.")]
        [SerializeField] private float _standoffNearX = 4f;

        [Tooltip("Advance when further than this on X; fire from inside it.")]
        [SerializeField] private float _standoffFarX = 7f;

        [Header("Liveliness (D28)")]
        [Tooltip("Melee circles the target at this X distance while waiting its attack turn.")]
        [SerializeField] private float _hoverDistanceX = 3f;

        [Tooltip("Steps between depth-strafe direction flips while circling. 0 stands still.")]
        [SerializeField] private int _strafePeriodSteps = 90;

        [Tooltip("Steps between possible hops while free to move. 0 never hops.")]
        [SerializeField] private int _hopPulseSteps = 0;

        [Tooltip("Off for the brute: he never waits for an attack token and never peels off.")]
        [SerializeField] private bool _takesTurns = true;

        [Header("Movement")]
        [SerializeField] private float _maxSpeed = 3f;
        [SerializeField] private float _acceleration = 40f;
        [SerializeField] private float _deceleration = 60f;
        [SerializeField] private float _depthSpeedScale = 0.85f;

        [Tooltip("Hop launch speed; only matters when hop pulses are authored. 0 disables jumping.")]
        [SerializeField] private float _jumpSpeed = 0f;

        [Header("Vitals and rewards")]
        [SerializeField] private float _maxHealth = 30f;

        [Tooltip("Half the room it takes up along the road, and how far from its middle it can be hit. A player is 0.45.")]
        [SerializeField] private float _bodyRadius = BodySeparation.PersonalRadius;

        [Tooltip("D22's composition ladder position; feeds D23's drop chance. A number for now.")]
        [SerializeField] private int _rank = 1;

        [Tooltip("D24 payload on the death event; nothing consumes it until M4's ladder.")]
        [SerializeField] private int _xpReward = 10;

        [Header("Drawing")]
        [SerializeField] private EnemyPose _rest;

        [Tooltip("Shown while it flinches and once it is beaten.")]
        [SerializeField] private EnemyPose _hurt;

        [Tooltip("How tall its canvas stands, which its drawing need not fill. A hero is 2.")]
        [SerializeField] private float _cardHeight = 2f;

        [Header("Sound")]
        [SerializeField] private SoundId _hurtSound;
        [SerializeField] private SoundId _deathSound;

        [Header("Size")]
        [Tooltip("What two of stand in its place once it is beaten. Empty: nothing does.")]
        [SerializeField] private EnemyDefinition _splitsInto;

        [Tooltip("The next size up, which it grows into. Empty: it never grows.")]
        [SerializeField] private EnemyDefinition _growsInto;

        [Header("Elemental resistances (§4 — one row per element that is not neutral)")]
        [SerializeField] private ElementMultiplierSpec[] _resistances = new ElementMultiplierSpec[0];

        [Header("Boss")]
        [Tooltip("Set, and its health is drawn along the bottom of the screen, beside this face.")]
        [SerializeField] private Texture2D _barFace;

        [Tooltip("A slime: it breathes as it stands, hops as it goes, and wobbles when it is hit, lands or appears.")]
        [SerializeField] private bool _isJelly;

        [Tooltip("Beaten, it sinks into a puddle that stays where it fell.")]
        [SerializeField] private bool _leavesGoo;

        [Tooltip("What it always drops, once for the party, in place of an ordinary drop (D23). Empty: nothing.")]
        [SerializeField] private ItemDefinition _signatureDrop;

        [Tooltip("The least its signature can be.")]
        [SerializeField] private QualityRank _signatureFloor;

        public EnemyPose Rest => _rest;
        public IReadOnlyList<EnemyAttack> Attacks => _attacks;
        public EnemyPose Hurt => _hurt;
        public float CardHeight => _cardHeight;
        public SoundId HurtSound => _hurtSound;
        public SoundId DeathSound => _deathSound;
        public bool Swallows => _swallow.MostSteps > 0;
        public float BodyRadius => Mathf.Max(0.1f, _bodyRadius);
        public EnemyDefinition SplitsInto => _splitsInto;
        public EnemyDefinition GrowsInto => _growsInto;
        public Texture2D BarFace => _barFace;
        public bool IsJelly => _isJelly;
        public bool LeavesGoo => _leavesGoo;
        public ItemDefinition SignatureDrop => _signatureDrop;
        public QualityRank SignatureFloor => _signatureFloor;

        /// <param name="knowsMore">Whether it also uses the attacks it has learned.</param>
        public EnemySpec ToRuntime(bool knowsMore = true) => new EnemySpec(
            new EnemyTuning(
                _archetype,
                Array.ConvertAll(Array.FindAll(_attacks, attack => knowsMore || !attack.IsLearned), attack => attack.Blow),
                Mathf.Max(1, _cooldownSteps),
                _interruptible,
                Mathf.Max(1, _staggerSteps),
                _element != null ? _element.Id : ElementId.None,
                Mathf.Max(0.1f, _projectileSpeed),
                Mathf.Max(0f, _standoffNearX),
                Mathf.Max(_standoffNearX, _standoffFarX),
                Mathf.Max(0f, _hoverDistanceX),
                Mathf.Max(0, _strafePeriodSteps),
                Mathf.Max(0, _hopPulseSteps),
                _takesTurns,
                _swallow),
            new MovementTuning(
                Mathf.Max(0.1f, _maxSpeed),
                Mathf.Max(1f, _acceleration),
                Mathf.Max(1f, _deceleration),
                Mathf.Clamp01(_depthSpeedScale),
                gravity: 45f,
                jumpSpeed: Mathf.Max(0f, _jumpSpeed),
                maxFallSpeed: 30f,
                coyoteSteps: 1,
                jumpBufferSteps: 1),
            Mathf.Max(1f, _maxHealth),
            ElementMultiplierSpec.ToTable(_resistances),
            Mathf.Max(1, _rank),
            Mathf.Max(0, _xpReward),
            BodyRadius);
    }

    /// <summary>One of an enemy's attacks: the blow, and how it winds up for it.</summary>
    [Serializable]
    public sealed class EnemyAttack
    {
        [Tooltip("StartupSteps IS the telegraph — author it long enough to read (D22).")]
        [SerializeField] private AttackSpec _blow = new AttackSpec();

        [Tooltip("Used only on a difficulty whose enemies know more. After the ones it always has.")]
        [SerializeField] private bool _isLearned;

        [Tooltip("Shown until its blow lands. It swells through a wind-up whose body is the one it rests in.")]
        [SerializeField] private EnemyPose _windup;

        [Tooltip("How much flatter it stands at the end of its wind-up.")]
        [SerializeField] private float _squash;

        [Tooltip("As its wind-up begins: the warning.")]
        [SerializeField] private SoundId _windupSound;

        [Tooltip("As its blow goes out.")]
        [SerializeField] private SoundId _blowSound;

        public AttackTuning Blow => _blow.ToRuntime();
        public bool IsLearned => _isLearned;
        public EnemyPose Windup => _windup;
        public float Squash => _squash;
        public SoundId WindupSound => _windupSound;
        public SoundId BlowSound => _blowSound;
    }

    /// <summary>One pose of an enemy, as three layers on one canvas, back to front. The element's colour is laid over the
    /// first two, which are greys, and never over the face; an item it holds is drawn between them.</summary>
    [Serializable]
    public struct EnemyPose
    {
        [SerializeField] private Texture2D _back;
        [SerializeField] private Texture2D _front;
        [SerializeField] private Texture2D _face;

        public Texture2D Back => _back;
        public Texture2D Front => _front;
        public Texture2D Face => _face;
    }
}
