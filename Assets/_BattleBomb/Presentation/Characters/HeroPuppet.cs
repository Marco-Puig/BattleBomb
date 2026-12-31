using BattleBomb.Core.Combat;
using BattleBomb.Core.Feel;
using BattleBomb.Core.Items;
using BattleBomb.Core.Movement;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.Presentation.Characters
{
    /// <summary>
    /// Moves the hero's cut-out parts (HERO_TEMPLATE §3–§6) from what the simulation says the
    /// character is doing: breathing, running, jumping and landing, swimming, winding up and striking,
    /// charging, flinching, and lying down. Every joint follows a spring toward the pose of the
    /// moment, so a strike snaps and everything else eases. Reads the actor, never writes it, and
    /// reads only replicated state, so a guest's copy moves the same. It runs after
    /// <see cref="InterpolatedVisual"/>, which turns the whole visual round to face left; the cards
    /// must stay square to the camera, so the puppet undoes that turn and mirrors itself instead.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class HeroPuppet : HitObserver
    {
        private const float WeaponRest = -20f;
        private const float StarsLift = 0.4f;
        private const float SwimLean = 65f;
        private const float ThrownSpeed = 15f;

        [Tooltip("Character this puppet draws. Leave empty to find one on a parent.")]
        [SerializeField] private CharacterActor _actor;

        [SerializeField] private Transform _lean;
        [SerializeField] private Transform _root;
        [SerializeField] private Transform _armFront;
        [SerializeField] private Transform _armBack;
        [SerializeField] private Transform _legFront;
        [SerializeField] private Transform _legBack;
        [SerializeField] private Transform _weapon;
        [SerializeField] private Transform _weaponTip;
        [SerializeField] private Transform _back;

        [SerializeField] private Renderer _head;
        [SerializeField] private Renderer _freeHand;

        [Tooltip("The weapon's card. It is the plain sword, kept for whatever has no drawing of its own.")]
        [SerializeField] private Renderer _sword;

        [Tooltip("The cards with one drawing each, in HeroDrawing order from the torso on.")]
        [SerializeField] private Renderer[] _body = new Renderer[0];

        [Tooltip("The ring of stars round the head, shown while the player is down (D64).")]
        [SerializeField] private GameObject _koStars;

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
        private Spring _backAngle = Spring.At(0f);
        private Spring _height = Spring.At(1f);
        private Spring _sweep = Spring.At(0f);
        private float _sweepFrom;
        private float _sweepTo;
        private float _foreshorten = 1f;
        private SwingKind _swingShown;
        private int _lightShown;
        private AttackPhase _phaseShown;
        private Vector3 _rootRest;
        private Vector3 _armFrontRest;
        private Vector3 _scaleRest;
        private Vector3 _lastPosition;
        private Vector3 _velocity;
        private float _run;
        private float _level;
        private float _tumble;
        private float _stride;
        private float _breath;
        private float _hurtUntil;
        private bool _wasGrounded = true;
        private CharacterDefinition _worn;
        private HeadLabel _headShown;
        private HandLabel _handShown;
        private (int, QualityRank) _weaponShown;
        private Texture _plainSword;
        private Vector3 _swordRest;
        private Vector3 _swordSize;

        /// <summary>The weapon's far end, for trails and impacts to follow.</summary>
        public Transform WeaponTip => _weaponTip;

        /// <summary>Where the weapon is held: a trail reaches down toward it.</summary>
        public Transform WeaponGrip => _weapon;

        /// <summary>The front shoulder the weapon swings round.</summary>
        public Transform Shoulder => _armFront;

        private void Awake()
        {
            _rootRest = _root.localPosition;
            _armFrontRest = _armFront.localScale;
            _scaleRest = transform.localScale;
            _plainSword = _sword.sharedMaterial.mainTexture;
            _swordRest = _sword.transform.localPosition;
            _swordSize = _sword.transform.localScale;
            if (_head != null)
            {
                _head.transform.parent.localScale = new Vector3(_headScale, _headScale, 1f);
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (_actor == null)
            {
                _actor = GetComponentInParent<CharacterActor>();
            }

            _lastPosition = transform.position;
        }

        protected override void OnHit(HitEvent hit)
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

            if (_worn != _actor.Definition)
            {
                Dress(_actor.Definition);
            }

            if (_weaponShown != (_actor.WeaponId, _actor.WeaponRank))
            {
                Hold(_actor.WeaponId, _actor.WeaponRank);
            }

            bool down = _actor.Condition.IsDown;
            bool grounded = _actor.IsGrounded;
            bool casting = _actor.ActiveCast != MagicCastKind.None;
            bool hurt = _actor.Condition.StaggerSteps > 0 || Time.time < _hurtUntil;
            AttackPhase phase = _actor.CombatPhase;

            float speed = new Vector2(_velocity.x, _velocity.z).magnitude;
            _run = Mathf.MoveTowards(_run, grounded && !down ? Mathf.Clamp01(speed / _fullRunSpeed) : 0f, dt * 6f);
            _stride = (_stride + speed * dt / _strideLength * Mathf.PI * 2f) % (Mathf.PI * 2f);
            _breath = (_breath + dt) % 2.4f;
            bool swimming = _actor.IsSwimming && !down && phase == AttackPhase.Ready;
            _level = Mathf.MoveTowards(_level, swimming ? Mathf.Clamp01(speed / _fullRunSpeed) : 0f, dt * 4f);
            _tumble = !grounded && !down && phase == AttackPhase.Ready && speed > ThrownSpeed
                ? _tumble - (600f - 150f * _actor.PlayerId.Value) * dt
                : Mathf.MoveTowardsAngle(_tumble, 0f, 1200f * dt);
            float swing = Mathf.Sin(_stride) * _run;
            float sway = Mathf.Sin(_breath / 2.4f * Mathf.PI * 2f);

            float lean = -6f * _run;
            float armFront = -25f * swing;
            float armBack = 25f * swing;
            float legFront = 30f * swing;
            float legBack = -30f * swing;
            float weapon = WeaponRest;
            float stiffness = 260f;
            float damping = 22f;

            if (swimming)
            {
                // Treading water upright when still, stretched out level when on the move.
                float paddle = Mathf.Sin(_breath / 2.4f * Mathf.PI * 6f) * Mathf.Lerp(10f, 20f, _level);
                lean = -SwimLean * _level;
                armFront = Mathf.Lerp(40f + 12f * sway, 150f, _level);
                armBack = Mathf.Lerp(-40f - 12f * sway, 165f, _level);
                legFront = paddle;
                legBack = -paddle;
                weapon = Mathf.Lerp(WeaponRest, -165f, _level);
            }
            else if (!grounded && !down)
            {
                legFront = 25f;
                legBack = -20f;
                armBack = 35f;
            }

            float crouch = 0f;
            SwingKind move = down ? SwingKind.None
                : phase == AttackPhase.Charging ? SwingKind.Heavy
                : _actor.IsAiming ? SwingKind.None
                : _actor.SwingInHand;
            int light = _actor.LightInChain;
            SwingStroke stroke = SwingStroke.For(move, light);
            if (move != SwingKind.None)
            {
                StepSweep(move, light, stroke, phase, dt);
            }

            _swingShown = move;
            _lightShown = light;
            _phaseShown = phase;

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
            else if (move != SwingKind.None)
            {
                bool striking = phase == AttackPhase.Active || phase == AttackPhase.Recovery;
                float windup = phase == AttackPhase.Charging ? _actor.ChargeFraction : _actor.WindupFraction;
                Pose(move, light, striking, windup, ref lean, ref armBack, ref legFront, ref legBack, ref crouch);
                if (phase == AttackPhase.Active)
                {
                    stiffness = 1400f;
                    damping = 45f;
                }
                else if (phase == AttackPhase.Recovery)
                {
                    lean *= 0.5f;
                }
            }
            else if (_actor.IsAiming && !down)
            {
                // The bow stands upright at arm's length while the other hand draws the string back and lets it go.
                bool isDrawing = phase == AttackPhase.Startup;
                lean = isDrawing ? 4f : -3f;
                armFront = 88f;
                weapon = -armFront - _leanAngle.Value;
                armBack = isDrawing ? 80f - 70f * _actor.WindupFraction : -25f;
                stiffness = 1400f;
                damping = 60f;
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
                lean = 56f + 4f * sway;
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
            _backAngle = _backAngle.Step(_worn.BackPieceAngle + 30f * _run + 4f * sway, 90f, 9f, dt);

            if (grounded && !_wasGrounded && _velocity.y < -2f)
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
            if (move != SwingKind.None)
            {
                // The arm and blade point down the stroke as one, the arm undoing the body's lean so the blade tip
                // traces the stroke's path whatever the body does, and both shorten as a level sweep comes round
                // toward the camera.
                Vector2 blade = stroke.Blade(_sweep.Value);
                float drawn = Mathf.Atan2(blade.y, blade.x) * Mathf.Rad2Deg;
                _armFrontAngle = Spring.At(Mathf.DeltaAngle(0f, drawn - _leanAngle.Value - tremble + 90f));
                _weaponAngle = Spring.At(-180f);
                _foreshorten = blade.magnitude;
            }
            else
            {
                _foreshorten = Mathf.MoveTowards(_foreshorten, 1f, dt * 8f);
            }

            float air = grounded ? 1f : 1f + Mathf.Clamp(_velocity.y * 0.03f, -0.08f, 0.12f);
            float breath = 1f + 0.012f * sway * (1f - _run);
            float tall = Mathf.Max(0.3f, _height.Value * air * breath);
            float facing = _actor.Facing == Facing.Left ? -1f : 1f;

            transform.rotation = Quaternion.identity;
            transform.localScale = new Vector3(facing * _scaleRest.x / Mathf.Sqrt(tall), _scaleRest.y * tall, _scaleRest.z);
            _lean.localRotation = Quaternion.Euler(0f, 0f, _leanAngle.Value + tremble + _tumble);
            _lean.localPosition = new Vector3(-0.5f, 0.4f, 0f) * _level + (Vector3.up - Quaternion.Euler(0f, 0f, _tumble) * Vector3.up) * 0.9f;
            _head.transform.parent.localRotation = Quaternion.Euler(0f, 0f, SwimLean * _level);
            _root.localPosition = _rootRest + Vector3.up * (Mathf.Abs(Mathf.Cos(_stride)) * 0.05f * _run);
            _armFront.localRotation = Quaternion.Euler(0f, 0f, _armFrontAngle.Value);
            _armFront.localScale = new Vector3(_armFrontRest.x, _armFrontRest.y * _foreshorten, _armFrontRest.z);
            _armBack.localRotation = Quaternion.Euler(0f, 0f, _armBackAngle.Value);
            _legFront.localRotation = Quaternion.Euler(0f, 0f, _legFrontAngle.Value);
            _legBack.localRotation = Quaternion.Euler(0f, 0f, _legBackAngle.Value);
            _weapon.localRotation = Quaternion.Euler(0f, 0f, _weaponAngle.Value);
            _back.localRotation = Quaternion.Euler(0f, 0f, -_backAngle.Value);

            _koStars.transform.position = _head.transform.position + Vector3.up * StarsLift;
            _koStars.SetActive(down);
            Show(HeroExpression.Head(phase, casting, hurt, down), HeroExpression.FreeHand(phase, casting, down));
        }

        /// <summary>
        /// Moves the blade along the stroke: back to where the windup holds it, then through to where the strike
        /// carries it. A new stroke starts from wherever the blade is drawn now, going the short way round to its
        /// windup, so a chain flows from one swing into the next.
        /// </summary>
        private void StepSweep(SwingKind swing, int light, SwingStroke stroke, AttackPhase phase, float dt)
        {
            bool fresh = swing != _swingShown || light != _lightShown
                || (phase == AttackPhase.Startup && _phaseShown != AttackPhase.Startup);
            if (fresh)
            {
                float blade = _leanAngle.Value + _armFrontAngle.Value + _weaponAngle.Value + 90f;
                Vector2 drawn = new Vector2(Mathf.Cos(blade * Mathf.Deg2Rad), Mathf.Sin(blade * Mathf.Deg2Rad));
                float now = SlashArc.AngleOf(drawn, stroke.Squash);
                _sweep = Spring.At(now);
                _sweepFrom = now + Mathf.DeltaAngle(now, stroke.From);
                _sweepTo = _sweepFrom + (stroke.To - stroke.From);
            }

            bool striking = phase == AttackPhase.Active || phase == AttackPhase.Recovery;
            bool heavy = swing == SwingKind.Heavy || swing == SwingKind.ChargeRelease;
            float target = striking ? _sweepTo : _sweepFrom;
            if (phase == AttackPhase.Charging)
            {
                target += (SwingStroke.For(SwingKind.ChargeRelease, 0).From - stroke.From) * _actor.ChargeFraction;
            }

            _sweep = striking || !heavy
                ? _sweep.Step(target, striking && heavy ? 2400f : 1400f, striking && heavy ? 80f : striking ? 45f : 60f, dt)
                : _sweep.Step(target, 260f, 22f, dt);
        }

        /// <summary>The body round the blade: how each move winds up, and how it follows through.</summary>
        private static void Pose(
            SwingKind swing, int light, bool striking, float windup,
            ref float lean, ref float armBack, ref float legFront, ref float legBack, ref float crouch)
        {
            switch (swing)
            {
                case SwingKind.Light:
                    int place = light % 3;
                    lean = striking ? (place == 0 ? -10f : place == 1 ? -2f : -18f) : 6f;
                    armBack = striking ? -45f : 30f;
                    legFront = place == 2 ? 30f : 20f;
                    legBack = place == 2 ? -30f : -20f;
                    crouch = striking ? (place == 1 ? -0.08f : place == 2 ? 0.1f : 0.02f) : 0.03f;
                    break;
                case SwingKind.Heavy:
                case SwingKind.ChargeRelease:
                    bool charged = swing == SwingKind.ChargeRelease;
                    lean = striking ? (charged ? -26f : -20f) : (charged ? 22f : 8f + 12f * windup);
                    armBack = striking ? -40f : 100f;
                    legFront = striking ? 28f : 20f;
                    legBack = striking ? -28f : -25f;
                    crouch = striking ? (charged ? 0.12f : 0.08f) : 0.03f;
                    break;
                case SwingKind.Pop:
                    lean = striking ? 12f : -6f;
                    armBack = striking ? -30f : 20f;
                    break;
                case SwingKind.Slam:
                    lean = striking ? -14f : -8f;
                    armBack = 40f;
                    legFront = striking ? 30f : 35f;
                    legBack = striking ? -30f : -10f;
                    crouch = striking ? 0.14f : 0f;
                    break;
            }
        }

        /// <summary>Puts a hero's drawings on the cards. Whoever seats a player may do it after this object wakes.</summary>
        private void Dress(CharacterDefinition hero)
        {
            _worn = hero;
            _headShown = HeadLabel.Neutral;
            _handShown = HandLabel.Open;
            Draw(_head, HeroDrawing.HeadNeutral);
            Draw(_freeHand, HeroDrawing.FreeHandOpen);
            for (int i = 0; i < _body.Length; i++)
            {
                Draw(_body[i], HeroDrawing.Torso + i);
            }
        }

        /// <summary>Puts the worn weapon in the hand, its pivot on the grip. The tip stays where the plain sword's is: every weapon
        /// reaches as far, and the trail shows how far that is.</summary>
        private void Hold(int weapon, QualityRank rank)
        {
            _weaponShown = (weapon, rank);
            ItemPicture worn = _driver != null ? _driver.ItemIcons.For(weapon, rank, isHeld: true) : default;
            Sprite held = worn.Drawing;
            Vector2 size = held != null ? held.rect.size / held.pixelsPerUnit : (Vector2)_swordSize;
            Vector2 middle = held != null ? (held.rect.size * 0.5f - held.pivot) / held.pixelsPerUnit : (Vector2)_swordRest;
            _sword.material.mainTexture = held != null ? worn.Laid() : _plainSword;
            _sword.transform.localPosition = new Vector3(middle.x, middle.y, _swordRest.z);
            _sword.transform.localScale = new Vector3(size.x, size.y, 1f);
        }

        private void Draw(Renderer card, HeroDrawing part)
        {
            Texture2D drawing = _worn.Drawing(part);
            card.enabled = drawing != null;
            card.material.mainTexture = drawing;
        }

        private void Show(HeadLabel head, HandLabel hand)
        {
            if (head != _headShown)
            {
                Draw(_head, HeroDrawing.HeadNeutral + (int)head);
                _headShown = head;
            }

            if (hand != _handShown)
            {
                Draw(_freeHand, HeroDrawing.FreeHandOpen + (int)hand);
                _handShown = hand;
            }
        }
    }
}
