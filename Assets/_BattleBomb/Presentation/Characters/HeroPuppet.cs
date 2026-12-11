using BattleBomb.Core.Combat;
using BattleBomb.Core.Feel;
using BattleBomb.Core.Movement;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.Presentation.Characters
{
    /// <summary>
    /// Moves the hero's cut-out parts (HERO_TEMPLATE §3–§6) from what the simulation says the
    /// character is doing: breathing, running, jumping and landing, winding up and striking,
    /// charging, flinching, and lying down. Every joint follows a spring toward the pose of the
    /// moment, so a strike snaps and everything else eases. Reads the actor, never writes it, and
    /// reads only replicated state, so a guest's copy moves the same. It runs after
    /// <see cref="InterpolatedVisual"/>, which turns the whole visual round to face left; the cards
    /// must stay square to the camera, so the puppet undoes that turn and mirrors itself instead.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class HeroPuppet : MonoBehaviour
    {
        private const float WeaponRest = -20f;

        [Tooltip("Character this puppet draws. Leave empty to find one on a parent.")]
        [SerializeField] private CharacterActor _actor;

        [Tooltip("Driver whose hits are observed. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        [SerializeField] private Transform _lean;
        [SerializeField] private Transform _root;
        [SerializeField] private Transform _armFront;
        [SerializeField] private Transform _armBack;
        [SerializeField] private Transform _legFront;
        [SerializeField] private Transform _legBack;
        [SerializeField] private Transform _weapon;
        [SerializeField] private Transform _weaponTip;

        [SerializeField] private Renderer _head;
        [SerializeField] private Renderer _freeHand;

        [Tooltip("Head drawings in HeadLabel order: neutral, attack, hurt, ko.")]
        [SerializeField] private Material[] _heads = new Material[4];

        [Tooltip("Free-hand drawings in HandLabel order: open, fist, grip.")]
        [SerializeField] private Material[] _freeHands = new Material[3];

        [Tooltip("Ground speed at which the run cycle is at full swing.")]
        [SerializeField] private float _fullRunSpeed = 4f;

        [Tooltip("Ground covered by one full stride, both legs.")]
        [SerializeField] private float _strideLength = 1.1f;

        [Tooltip("Degrees a hit tips the hero away from it, as a spin speed.")]
        [SerializeField] private float _recoil = 260f;

        [Tooltip("Size the head is drawn at against its drawing, shrunk about the neck it hangs from so it stays on "
            + "the shoulders. Drawn only: the body the simulation hits is unchanged (Michael, 2026-12-11).")]
        [Range(0.5f, 1f)]
        [SerializeField] private float _headScale = 0.85f;

        private Spring _leanAngle = Spring.At(0f);
        private Spring _armFrontAngle = Spring.At(0f);
        private Spring _armBackAngle = Spring.At(0f);
        private Spring _legFrontAngle = Spring.At(0f);
        private Spring _legBackAngle = Spring.At(0f);
        private Spring _weaponAngle = Spring.At(WeaponRest);
        private Spring _height = Spring.At(1f);
        private Vector3 _rootRest;
        private Vector3 _scaleRest;
        private Vector3 _lastPosition;
        private Vector3 _velocity;
        private float _run;
        private float _stride;
        private float _breath;
        private float _hurtUntil;
        private bool _wasGrounded = true;
        private HeadLabel _headShown = (HeadLabel)(-1);
        private HandLabel _handShown = (HandLabel)(-1);

        /// <summary>The weapon's far end, for trails and impacts to follow.</summary>
        public Transform WeaponTip => _weaponTip;

        /// <summary>Where the weapon is held: a trail reaches down toward it.</summary>
        public Transform WeaponGrip => _weapon;

        /// <summary>The front shoulder the weapon swings round.</summary>
        public Transform Shoulder => _armFront;

        private void Awake()
        {
            _rootRest = _root.localPosition;
            _scaleRest = transform.localScale;
            if (_head != null)
            {
                _head.transform.parent.localScale = new Vector3(_headScale, _headScale, 1f);
            }
        }

        private void OnEnable()
        {
            if (_actor == null)
            {
                _actor = GetComponentInParent<CharacterActor>();
            }

            if (_driver == null)
            {
                _driver = FindAnyObjectByType<SimulationDriver>();
            }

            _lastPosition = transform.position;
            if (_driver != null)
            {
                _driver.HitLanded += OnHit;
            }
        }

        private void OnDisable()
        {
            if (_driver != null)
            {
                _driver.HitLanded -= OnHit;
            }
        }

        private void OnHit(HitEvent hit)
        {
            if (_actor == null || hit.Target != _actor)
            {
                return;
            }

            _hurtUntil = Time.time + 0.3f;
            float from = hit.Attacker != null ? hit.Attacker.transform.position.x : hit.Position.x;
            float facing = _actor.Facing == Facing.Left ? -1f : 1f;
            bool fromFront = (from - _actor.Position.x) * facing >= 0f;
            _leanAngle = _leanAngle.Kicked(fromFront ? _recoil : -_recoil);
            _height = new Spring(1.08f + 0.02f * Mathf.Min(hit.HitstopSteps, 6), 0f);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (_actor == null || dt <= 0f)
            {
                return;
            }

            Vector3 position = transform.position;
            _velocity = Vector3.Lerp(_velocity, (position - _lastPosition) / dt, 1f - Mathf.Exp(-dt * 20f));
            _lastPosition = position;

            bool down = _actor.Condition.IsDown;
            bool grounded = _actor.IsGrounded;
            bool casting = _actor.ActiveCast != MagicCastKind.None;
            bool hurt = _actor.Condition.StaggerSteps > 0 || Time.time < _hurtUntil;
            AttackPhase phase = _actor.CombatPhase;

            float speed = new Vector2(_velocity.x, _velocity.z).magnitude;
            _run = Mathf.MoveTowards(_run, grounded && !down ? Mathf.Clamp01(speed / _fullRunSpeed) : 0f, dt * 6f);
            _stride = (_stride + speed * dt / _strideLength * Mathf.PI * 2f) % (Mathf.PI * 2f);
            _breath = (_breath + dt) % 2.4f;
            float swing = Mathf.Sin(_stride) * _run;

            float lean = -6f * _run;
            float armFront = -25f * swing;
            float armBack = 25f * swing;
            float legFront = 30f * swing;
            float legBack = -30f * swing;
            float weapon = WeaponRest;
            float stiffness = 260f;
            float damping = 22f;

            if (!grounded && !down)
            {
                legFront = 25f;
                legBack = -20f;
                armBack = 35f;
            }

            float crouch = 0f;
            if (phase == AttackPhase.Startup && _actor.CastInHand == MagicCastKind.Splash)
            {
                float windup = _actor.WindupFraction;
                lean = 8f + 16f * windup;
                armBack = -40f - 80f * windup;
                armFront = 20f;
                weapon = WeaponRest;
                legFront = 20f;
                legBack = -25f;
                crouch = 0.07f * windup;
            }
            else if (phase == AttackPhase.Startup || phase == AttackPhase.Charging)
            {
                lean = 8f + (phase == AttackPhase.Charging ? 4f * _actor.ChargeFraction : 0f);
                armFront = -60f;
                weapon = 90f;
                armBack = 25f;
            }
            else if (phase == AttackPhase.Active)
            {
                lean = -12f;
                armFront = casting ? -20f : 100f;
                weapon = casting ? WeaponRest : -180f;
                armBack = casting ? 95f : -35f;
                legFront = 15f;
                legBack = -15f;
                stiffness = 1400f;
                damping = 45f;
            }
            else if (phase == AttackPhase.Recovery)
            {
                lean = -4f;
            }

            if (down)
            {
                lean = 90f;
                armFront = 40f;
                armBack = -40f;
                legFront = 0f;
                legBack = 0f;
                weapon = WeaponRest;
            }

            _leanAngle = _leanAngle.Step(lean, stiffness, damping, dt);
            _armFrontAngle = _armFrontAngle.Step(armFront, stiffness, damping, dt);
            _armBackAngle = _armBackAngle.Step(armBack, stiffness, damping, dt);
            _legFrontAngle = _legFrontAngle.Step(legFront, 260f, 22f, dt);
            _legBackAngle = _legBackAngle.Step(legBack, 260f, 22f, dt);
            _weaponAngle = _weaponAngle.Step(weapon, stiffness, damping, dt);

            if (grounded && !_wasGrounded)
            {
                _height = new Spring(0.82f, 0f);
            }
            else if (!grounded && _wasGrounded && _velocity.y > 0.5f)
            {
                _height = _height.Kicked(3f);
            }

            _wasGrounded = grounded;
            _height = _height.Step(1f - crouch, 500f, 18f, dt);

            float tremble = phase == AttackPhase.Charging ? Mathf.Sin(Time.time * 70f) * 1.5f * _actor.ChargeFraction : 0f;
            float air = grounded ? 1f : 1f + Mathf.Clamp(_velocity.y * 0.03f, -0.08f, 0.12f);
            float breath = 1f + 0.012f * Mathf.Sin(_breath / 2.4f * Mathf.PI * 2f) * (1f - _run);
            float tall = Mathf.Max(0.3f, _height.Value * air * breath);
            float facing = _actor.Facing == Facing.Left ? -1f : 1f;

            transform.rotation = Quaternion.identity;
            transform.localScale = new Vector3(facing * _scaleRest.x / Mathf.Sqrt(tall), _scaleRest.y * tall, _scaleRest.z);
            _lean.localRotation = Quaternion.Euler(0f, 0f, _leanAngle.Value + tremble);
            _root.localPosition = _rootRest + Vector3.up * (Mathf.Abs(Mathf.Cos(_stride)) * 0.05f * _run);
            _armFront.localRotation = Quaternion.Euler(0f, 0f, _armFrontAngle.Value);
            _armBack.localRotation = Quaternion.Euler(0f, 0f, _armBackAngle.Value);
            _legFront.localRotation = Quaternion.Euler(0f, 0f, _legFrontAngle.Value);
            _legBack.localRotation = Quaternion.Euler(0f, 0f, _legBackAngle.Value);
            _weapon.localRotation = Quaternion.Euler(0f, 0f, _weaponAngle.Value);

            Show(HeroExpression.Head(phase, casting, hurt, down), HeroExpression.FreeHand(phase, casting, down));
        }

        private void Show(HeadLabel head, HandLabel hand)
        {
            if (head != _headShown && _head != null && (int)head < _heads.Length && _heads[(int)head] != null)
            {
                _head.sharedMaterial = _heads[(int)head];
                _headShown = head;
            }

            if (hand != _handShown && _freeHand != null && (int)hand < _freeHands.Length && _freeHands[(int)hand] != null)
            {
                _freeHand.sharedMaterial = _freeHands[(int)hand];
                _handShown = hand;
            }
        }
    }
}
