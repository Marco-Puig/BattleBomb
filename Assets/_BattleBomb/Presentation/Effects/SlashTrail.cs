using BattleBomb.Core.Combat;
using BattleBomb.Core.Feel;
using BattleBomb.Core.Movement;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Presentation.Characters;
using UnityEngine;

namespace BattleBomb.Presentation.Effects
{
    /// <summary>
    /// The sword trail (EFFECTS "Weapon trails", tavern pilot N6). While a swing's hit is live it traces the
    /// puppet's blade round the shoulder and draws a band from the hilt out to the attack's reach, clear at the
    /// tail and solid at the blade, then fades. A light's band is the flat crescent of a level sweep, a heavy's a
    /// tall half-moon (playtest P3), and where a heavy's blade or a slam lands on the floor it kicks up dust. It
    /// reads only the actor's replicated state, so an online guest draws the same trail the host does.
    /// </summary>
    [DefaultExecutionOrder(110)]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SlashTrail : MonoBehaviour
    {
        private const int Segments = 24;

        [SerializeField] private HeroPuppet _puppet;

        [Tooltip("How far down toward the hilt the band reaches, as a share of the shoulder-to-hilt distance.")]
        [SerializeField] private float _hiltShare = 1.15f;

        [SerializeField] private float _fadeSeconds = 0.1f;

        [Tooltip("How far in front of the hero's cards the band is drawn, toward the camera.")]
        [SerializeField] private float _towardCamera = 0.08f;

        [Tooltip("The strip drawing's width over its height, so it tiles at its own proportions.")]
        [SerializeField] private float _stripAspect = 4f;

        [Tooltip("Dust puffs, where a heavy's blade or a slam lands. Leave empty to find the one in the scene.")]
        [SerializeField] private ImpactFx _dust;

        private readonly Vector3[] _vertices = new Vector3[(Segments + 1) * 2];
        private readonly Vector4[] _uvs = new Vector4[(Segments + 1) * 2];
        private readonly Color[] _colors = new Color[(Segments + 1) * 2];
        private CharacterActor _actor;
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private SlashArc _arc;
        private float _reach;
        private float _facing = 1f;
        private float _shown;
        private float _lastAngle;
        private bool _hasLast;
        private bool _wasLive;
        private SwingKind _swing;
        private float _solidFrom = 0.7f;
        private bool _dusted;

        /// <summary>Whether a trail is on screen.</summary>
        public bool Showing => _renderer != null && _renderer.enabled;

        /// <summary>How far ahead of the hero's centre the trail's outer edge reached, to hold against the hit's reach.</summary>
        public float ShownReach { get; private set; }

        private void Awake()
        {
            _renderer = GetComponent<MeshRenderer>();
            _mesh = new Mesh { name = "SlashTrail" };
            _mesh.MarkDynamic();
            _mesh.SetVertices(_vertices);
            var triangles = new int[Segments * 6];
            for (int i = 0; i < Segments; i++)
            {
                int v = i * 2;
                triangles[i * 6] = v;
                triangles[i * 6 + 1] = v + 1;
                triangles[i * 6 + 2] = v + 3;
                triangles[i * 6 + 3] = v;
                triangles[i * 6 + 4] = v + 3;
                triangles[i * 6 + 5] = v + 2;
            }

            _mesh.SetTriangles(triangles, 0);
            GetComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer.enabled = false;
        }

        private void OnEnable()
        {
            if (_actor == null)
            {
                _actor = GetComponentInParent<CharacterActor>();
            }

            if (_dust == null)
            {
                _dust = FindAnyObjectByType<ImpactFx>();
            }

            _hasLast = false;
            _wasLive = false;
            _shown = 0f;
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                Destroy(_mesh);
            }
        }

        private void LateUpdate()
        {
            if (_actor == null || _puppet == null)
            {
                return;
            }

            Vector3 shoulder = _puppet.Shoulder.position;
            bool live = _actor.CombatPhase == AttackPhase.Active && _actor.ActiveCast == MagicCastKind.None
                && !_actor.Condition.IsDown;
            if (_shown <= 0f && !live)
            {
                _facing = _actor.Facing == Facing.Left ? -1f : 1f;
            }

            SwingKind swing = _actor.SwingInHand;
            SwingStroke stroke = SwingStroke.For(swing, _actor.LightInChain);
            float squash = swing == SwingKind.None ? 1f : stroke.Squash;
            float angle = AngleOf(_puppet.WeaponTip.position - shoulder, squash);
            if (live && !_wasLive)
            {
                // The hit goes live between frames: the trail starts where the blade was a frame ago, so even
                // at a low frame rate it covers the whole stroke rather than the part after the first frame.
                _facing = _actor.Facing == Facing.Left ? -1f : 1f;
                angle = AngleOf(_puppet.WeaponTip.position - shoulder, squash);
                _reach = _actor.CurrentAttack.ReachX;
                _arc = SlashArc.Begin(_hasLast ? _lastAngle : angle, squash);
                _swing = swing;
                _solidFrom = stroke.TrailSolidFrom;
                _dusted = false;
            }

            if (live || _shown > 0f)
            {
                // Through the fade the blade's follow-through still lengthens the trail; its spring back does not.
                _arc = _arc.Swept(angle);
                if (!_dusted && _dust != null && Lands())
                {
                    _dusted = true;
                    Vector3 tip = _puppet.WeaponTip.position;
                    _dust.Dust(new Vector3(tip.x, _actor.Position.y, _actor.Position.z),
                        _swing == SwingKind.ChargeRelease ? 1.5f : _swing == SwingKind.Slam ? 1.3f : 1f);
                }
            }

            _shown = live ? 1f : Mathf.MoveTowards(_shown, 0f, Time.deltaTime / Mathf.Max(_fadeSeconds, 0.001f));
            _wasLive = live;
            _lastAngle = angle;
            _hasLast = true;

            _renderer.enabled = _shown > 0f && Mathf.Abs(_arc.Sweep) > 1f;
            if (_renderer.enabled)
            {
                Draw(shoulder);
            }
        }

        private float AngleOf(Vector3 offset, float squash) =>
            SlashArc.AngleOf(new Vector2(offset.x * _facing, offset.y), squash);

        /// <summary>A heavy lands once its blade has come down past the floor's side of level; a slam as it lands.</summary>
        private bool Lands() => _swing == SwingKind.Slam
            || ((_swing == SwingKind.Heavy || _swing == SwingKind.ChargeRelease)
                && Mathf.Sin(_arc.HeadAngle * Mathf.Deg2Rad) < -0.15f);

        private void Draw(Vector3 shoulder)
        {
            transform.SetPositionAndRotation(shoulder + Vector3.back * _towardCamera, Quaternion.identity);
            float shoulderForward = (shoulder.x - _actor.Position.x) * _facing;
            float outer = SlashArc.Outer(_reach, shoulderForward);
            float inner = SlashArc.Inner(Vector3.Distance(_puppet.WeaponGrip.position, shoulder) * _hiltShare, outer);
            ShownReach = shoulderForward + outer * _arc.ForwardShare;

            float middle = (inner + outer) * 0.5f;
            float length = 0f;
            for (int i = 1; i <= Segments; i++)
            {
                length += (_arc.Point((float)i / Segments, middle) - _arc.Point((float)(i - 1) / Segments, middle)).magnitude;
            }

            float tiles = length / Mathf.Max(_stripAspect * (outer - inner), 0.01f);
            for (int i = 0; i <= Segments; i++)
            {
                float along = (float)i / Segments;
                Vector2 near = _arc.Point(along, inner);
                Vector2 far = _arc.Point(along, outer);
                _vertices[i * 2] = new Vector3(near.x * _facing, near.y, 0f);
                _vertices[i * 2 + 1] = new Vector3(far.x * _facing, far.y, 0f);
                _uvs[i * 2] = new Vector4(along * tiles, 0f, along, 0f);
                _uvs[i * 2 + 1] = new Vector4(along * tiles, 1f, along, 0f);
                var tint = new Color(1f, 1f, 1f, SlashArc.TailAlpha(along, _solidFrom) * _shown);
                _colors[i * 2] = tint;
                _colors[i * 2 + 1] = tint;
            }

            _mesh.SetVertices(_vertices);
            _mesh.RecalculateBounds();
            _mesh.SetUVs(0, _uvs);
            _mesh.SetColors(_colors);
        }
    }
}
