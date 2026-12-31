using System.Collections.Generic;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Feel;
using BattleBomb.Core.Movement;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.Presentation.Characters;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BattleBomb.Presentation.Enemies
{
    /// <summary>
    /// An enemy's drawing: flat layers square to the camera, mirrored to the way it faces and as tall as its
    /// definition says. It picks the pose, and works out the one colour laid over the greys of its back and its front:
    /// its element's, pulsing toward a mark's, or the crown's purple while that grows it. It only hands them to each layer's
    /// <see cref="HitFlash"/>, which does all the tinting. One whose wind-up has no body of its own swells and pales
    /// instead. The item an elite drops floats between its back and its front, which is only drawn over it (D22) or over
    /// a player it has swallowed. While it hides a knight the whole of it is see-through, so they can follow their own swing.
    /// A slime breathes as it stands, hops along as it goes and wobbles when it is hit, but not through a wind-up.
    /// One that leaves goo sinks as it dies, into a puddle that stays with the stage.
    /// Reads the simulation, never writes it (rule 2).
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)]
    public sealed class EnemyCard : HitObserver
    {
        /// <summary>The grey every body is drawn in, in linear light. Divided out of the colour laid over it, so that the
        /// body comes out as that colour and its highlight brighter.</summary>
        private const float BodyGrey = 0.552f;

        /// <summary>How much nearer the camera each is drawn than the last, over a few: on one line, the nearer would
        /// otherwise be decided pixel by pixel.</summary>
        private const float Apart = 0.01f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private EnemyActor _enemy;
        [SerializeField] private HitFlash _back;
        [SerializeField] private HitFlash _front;
        [SerializeField] private HitFlash _face;
        [SerializeField] private SpriteRenderer _item;

        [Tooltip("The colour of one with no element.")]
        [SerializeField] private Color _plain = new Color(0.604f, 0.608f, 0.549f);

        [Tooltip("The colour of one that is growing: the crown's.")]
        [SerializeField] private Color _growing = new Color(0.604f, 0.184f, 0.769f);

        [Tooltip("How much bigger it stands at the end of its wind-up.")]
        [SerializeField] private float _swell = 0.35f;

        [Tooltip("How far toward the next size each of two that merge swells as they walk.")]
        [SerializeField] private float _halfSwells = 0.5f;

        [Tooltip("How solid its front is over an item. With none inside, its back is the whole body.")]
        [Range(0f, 1f)]
        [SerializeField] private float _overItem = 0.45f;

        [Tooltip("How solid it is in all, back and front together, while it hides a knight.")]
        [SerializeField] private float _overKnight = 0.6f;

        [Tooltip("How tall the item inside it is drawn, as a share of its canvas.")]
        [SerializeField] private float _itemSize = 0.38f;

        [Tooltip("What one that leaves goo turns into: a grey drawing lying on the ground.")]
        [SerializeField] private MeshRenderer _goo;

        [Tooltip("How long it takes to sink, within its dying beat.")]
        [SerializeField] private float _sinkSeconds = 0.6f;

        [Tooltip("How tall it still is when it has sunk, as a share of its height.")]
        [SerializeField] private float _sunkTo = 0.12f;

        [Header("Slimes; a bigger one does it lower for its size, slower and flatter")]
        [Tooltip("The canvas height these are for: the small one's.")]
        [SerializeField] private float _smallest = 1.42f;

        [Tooltip("How much lower and wider it gets with each breath, and how long one takes.")]
        [SerializeField] private float _breath = 0.035f;
        [SerializeField] private float _breathSeconds = 1.8f;

        [Tooltip("How high it hops, as a share of its height, and how far each hop takes it. Its body stays where it can be hit, so keep it low.")]
        [SerializeField] private float _hop = 0.12f;
        [SerializeField] private float _stride = 1.1f;

        [Tooltip("How much of a hop it spends on the ground, and how much flatter it gets there.")]
        [SerializeField] private float _onGround = 0.35f;
        [SerializeField] private float _landing = 0.12f;

        [Tooltip("How far a hit, a landing or its appearing squashes it, how fast it springs back and how soon it is still.")]
        [SerializeField] private float _wobble = 0.12f;
        [SerializeField] private float _stiffness = 380f;
        [SerializeField] private float _damping = 10f;

        private Transform _view;
        private Spring _jelly = Spring.At(0f);
        private Vector3 _last;
        private float _covered;
        private float _going;
        private float _resting;
        private bool _wasUp;
        private (float Up, float Stretch) _shape;
        private bool _dressed;
        private float _solid = 1f;
        private float _sunk;

        /// <summary>The colour to lay over a body drawn in that grey for it to come out as <paramref name="color"/>.</summary>
        internal static Color OverGrey(Color color) => (color.linear / BodyGrey).gamma;

        protected override void OnEnable()
        {
            base.OnEnable();
            _enemy.Gone += LeaveGoo;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            _enemy.Gone -= LeaveGoo;
        }

        protected override void OnHit(HitEvent hit)
        {
            if (hit.Target == _enemy)
            {
                Wobble();
            }
        }

        private void Wobble() => _jelly = _jelly.Kicked(-_wobble * Mathf.Sqrt(_stiffness));

        /// <summary>How far a slime is off the ground, and how much taller, or flatter, than it stands. The hop goes by the ground
        /// it has covered, so it is the same on both PCs and stops when it does.</summary>
        private (float Up, float Stretch) Jelly(Vector3 at)
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return _shape;
            }

            Vector3 moved = at - _last;
            float covered = new Vector2(moved.x, moved.z).magnitude;
            _last = at;
            EnemyPhase phase = _enemy.Phase;
            if (!_enemy.Definition.IsJelly || _enemy.IsDepleted || phase == EnemyPhase.Telegraph || phase == EnemyPhase.Full)
            {
                (_jelly, _covered, _going, _resting) = (Spring.At(0f), 0f, 0f, 0f);
                return _shape = default;
            }

            if (_wasUp && _enemy.IsGrounded)
            {
                Wobble();
            }

            _wasUp = !_enemy.IsGrounded;
            float size = Mathf.Sqrt(_enemy.Definition.CardHeight / _smallest);
            bool walks = _enemy.IsGrounded && phase is EnemyPhase.Approach or EnemyPhase.Recovery or EnemyPhase.Cooldown or EnemyPhase.Merging;
            _going = Mathf.MoveTowards(_going, walks ? Mathf.Clamp01(covered / dt) : 0f, 8f * dt);
            _resting = Mathf.MoveTowards(_resting, 1f - _going, 2f * dt);
            _covered = _going > 0f ? (_covered + covered / (_stride * size)) % 1f : 0f;
            float stretch = _jelly.Value - _resting * _breath * (0.5f - 0.5f * Mathf.Cos(Time.time * 2f * Mathf.PI / (_breathSeconds * size) + _enemy.NetId * 2.4f));
            _jelly = _jelly.Step(0f, _stiffness / size, _damping, dt);
            float air = (_covered - _onGround) / (1f - _onGround);
            return _shape = air < 0f
                ? (0f, stretch - _going * _landing * Mathf.Sqrt(size) * Mathf.Sin(Mathf.PI * _covered / _onGround))
                : (_going * 4f * air * (1f - air) * _hop / size * _enemy.Definition.CardHeight,
                    stretch + _going * 0.5f * _landing * Mathf.Sin(Mathf.PI * air));
        }

        private void LeaveGoo()
        {
            if (!_enemy.Definition.LeavesGoo)
            {
                return;
            }

            MeshRenderer goo = Instantiate(_goo, _enemy.Position + _goo.transform.position, _goo.transform.rotation);
            var block = new MaterialPropertyBlock();
            Color color = OverGrey(BodyColor);
            color.a = 1f;
            block.SetColor(BaseColor, color);
            goo.SetPropertyBlock(block);
            Scene stage = Object.FindAnyObjectByType<StageRunner>().StageScene;
            if (stage.isLoaded)
            {
                SceneManager.MoveGameObjectToScene(goo.gameObject, stage);
            }
        }

        private Color BodyColor => _enemy.Spec.Tuning.Element.IsNone ? _plain : _driver.ColorOf(_enemy.Spec.Tuning.Element, overDrawing: true);

        private void LateUpdate()
        {
            if (_driver == null || !_enemy.IsConfigured)
            {
                return;
            }

            if (!_dressed)
            {
                Dress();
            }

            EnemyDefinition look = _enemy.Definition;
            bool isHurt = _enemy.IsDepleted || _enemy.Phase == EnemyPhase.Staggered;
            EnemyPose pose = isHurt ? look.Hurt : _enemy.TelegraphFraction > 0f ? _enemy.AttackLook.Windup : look.Rest;
            float windup = isHurt || pose.Back != look.Rest.Back ? 0f : _enemy.TelegraphFraction;
            float tall = look.CardHeight * (1f + _swell * windup);
            float grown = _enemy.SwellFraction;
            bool isCrowned = _enemy.Phase == EnemyPhase.Growing && grown > 0f;
            if (grown > 0f)
            {
                tall = Mathf.Lerp(tall, look.GrowsInto.CardHeight, isCrowned ? grown : _halfSwells * grown);
            }

            Vector3 at = Vector3.Lerp(_enemy.PreviousPosition, _enemy.Position, _driver.Alpha);
            (float up, float stretch) = Jelly(at);
            transform.position = at + Vector3.up * up + Vector3.back * (Apart * (_enemy.NetId % 8));
            float squash = isHurt ? 0f : _enemy.AttackLook.Squash * _enemy.TelegraphFraction;
            _sunk = look.LeavesGoo && _enemy.IsDepleted ? Mathf.MoveTowards(_sunk, 1f, Time.deltaTime / _sinkSeconds) : 0f;
            float wide = tall * (1f + 0.25f * _sunk - 0.8f * stretch);
            transform.localScale = new Vector3(
                _enemy.Facing == Facing.Left ? -wide : wide, tall * (1f - squash + stretch) * Mathf.Lerp(1f, _sunkTo, _sunk * _sunk), tall);

            _view = _view != null ? _view : Camera.main.transform;

            // It hides a standing knight whose eyes, 1.3 up, the camera would see through its body: the middle 0.8 of its canvas, up to 0.7.
            bool hides = false;
            Vector3 camera = transform.InverseTransformPoint(_view.position);
            IReadOnlyList<CharacterActor> knights = _driver.Characters.Ordered;
            for (int i = 0; i < knights.Count; i++)
            {
                CharacterActor knight = knights[i];
                Vector3 eyes = transform.InverseTransformPoint(knight.Position + Vector3.up * 1.3f);
                Vector3 seen = Vector3.Lerp(eyes, camera, eyes.z / (eyes.z - camera.z));
                hides |= eyes.z > 0f && Mathf.Abs(seen.x) < 0.4f && seen.y < 0.7f && !knight.Condition.IsDown && !knight.Condition.IsSwallowed;
            }

            Color color = BodyColor;
            if (!_enemy.IsDepleted && _enemy.Statuses.Count > 0)
            {
                Color mark = _driver.ColorOf(_enemy.Statuses.Active[0].Element);
                color = Color.Lerp(color, mark, 0.45f + 0.2f * Mathf.Sin(Time.time * 9f));
            }

            color = OverGrey(isCrowned ? _growing : Color.Lerp(color, Color.white, windup));
            _front.gameObject.SetActive(_enemy.Phase == EnemyPhase.Full || _item.sprite != null);
            _solid = Mathf.MoveTowards(_solid, hides ? _overKnight : 1f, 2f * Time.deltaTime);
            color.a = _front.gameObject.activeSelf ? 1f - (1f - _solid) / (1f - _overItem) : _solid;
            _back.Show(pose.Back, color);
            color.a = _overItem;
            _front.Show(pose.Front, color);
            _face.Show(pose.Face, Color.white);
        }

        /// <summary>The item inside it, if it is an elite, which never changes while it lives. One that swallows stands around the
        /// player inside it: its back behind them, its front and its face drawn over them.</summary>
        private void Dress()
        {
            _dressed = true;
            _last = _enemy.Position;
            Wobble();
            if (_enemy.Definition.Swallows)
            {
                _back.transform.localPosition += Vector3.forward * (2f * EnemyActor.BehindItsFront / _enemy.Definition.CardHeight);
                _front.GetComponent<Renderer>().sortingOrder = 1;
                _face.GetComponent<Renderer>().sortingOrder = 2;
            }

            _item.sprite = _driver.ItemIcons.For(_enemy.CarriedDrop).Drawing;
            if (_item.sprite != null)
            {
                _item.transform.localScale = Vector3.one * (_itemSize / _item.sprite.bounds.size.y);
            }
        }
    }
}
