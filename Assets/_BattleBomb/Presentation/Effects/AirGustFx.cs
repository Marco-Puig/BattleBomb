using UnityEngine;

namespace BattleBomb.Presentation.Effects
{
    /// <summary>
    /// An element's signature drawn as a curling gust (EFFECTS §3 and the eight beats): wind bursts from the hand;
    /// swooshes set off from the caster within a beat and sweep out along the lane to the cast's reach, each later
    /// one bigger, slowing and curling up as they go, then stretching thin as they fade; speed lines streak past in
    /// front; at the reach a spiral and a crescent rise skyward, the lift; leaves are kicked up under the gust and
    /// flutter down after it. Every drawing faces the caster's way: a left-facing piece is drawn at negative width.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AirGustFx : SignatureFx
    {
        [SerializeField] private ParticleSystem _swooshes;
        [SerializeField] private ParticleSystem _lines;
        [SerializeField] private ParticleSystem _spiral;
        [SerializeField] private ParticleSystem _crescent;
        [SerializeField] private ParticleSystem _leaves;

        [Tooltip("Swooshes in the gust.")]
        [SerializeField] private int _count = 4;

        [Tooltip("How far ahead of the caster the swooshes set off.")]
        [SerializeField] private float _start = 0.6f;

        [Tooltip("Where the first swoosh comes to rest, and how far short of the reach the last does.")]
        [SerializeField] private Vector2 _rests = new Vector2(1.2f, 0.35f);

        [Tooltip("A swoosh's size, first and last: the gust grows toward its reach.")]
        [SerializeField] private Vector2 _size = new Vector2(1.05f, 1.7f);

        [Tooltip("How high the swooshes ride, lowest and highest.")]
        [SerializeField] private Vector2 _heights = new Vector2(0.45f, 0.95f);

        [Tooltip("Seconds between the first swoosh and the last.")]
        [SerializeField] private float _stagger = 0.09f;

        [Tooltip("How fast a swoosh's nose turns up as it goes, degrees a second.")]
        [SerializeField] private float _curl = 45f;

        [Tooltip("Speed lines streaking past in front of the gust, and how fast.")]
        [SerializeField] private int _lineCount = 3;
        [SerializeField] private Vector2 _lineSpeed = new Vector2(11f, 14f);

        [Tooltip("Seconds after the cast that the lift rises at the reach, as the swooshes arrive.")]
        [SerializeField] private float _liftAt = 0.12f;

        [Tooltip("Leaves kicked up under each swoosh, and lifted with the spiral.")]
        [SerializeField] private Vector2Int _leafCounts = new Vector2Int(1, 3);

        private float _travel = -1f;

        public override void Play(Vector3 feet, float facing, float reach)
        {
            Vector3 At(float along, float up, float across) => Ahead(feet, facing, along, up, across);
            Burst(feet, facing);

            float life = _swooshes.main.startLifetime.constant;
            for (int i = 0; i < _count; i++)
            {
                float t = _count > 1 ? (float)i / (_count - 1) : 0f;
                float rest = Mathf.Max(_start + 0.5f, Mathf.Lerp(_rests.x, reach - _rests.y, t));
                float speed = (rest - _start) / (Travel() * life);
                float size = Mathf.Lerp(_size.x, _size.y, t);
                Blow(_swooshes, At(_start, Mathf.Lerp(_heights.x, _heights.y, Random.value), Random.Range(-0.1f, 0.1f)),
                    new Vector3(facing * speed, 0.3f, 0f), _stagger * t, facing * size, size, -facing * _curl);
                for (int leaf = 0; leaf < _leafCounts.x; leaf++)
                {
                    Blow(_leaves, At(Mathf.Lerp(_start, rest, Random.Range(0.4f, 0.8f)), 0.05f, Random.Range(-0.2f, 0.2f)),
                        new Vector3(facing * Random.Range(1.5f, 3f), Random.Range(2.4f, 3.4f), Random.Range(-0.3f, 0.3f)),
                        _stagger * t + 0.06f);
                }
            }

            for (int i = 0; i < _lineCount; i++)
            {
                Blow(_lines, At(Random.Range(0.2f, 0.5f), Random.Range(0.25f, 1.1f), -0.35f),
                    new Vector3(facing * Random.Range(_lineSpeed.x, _lineSpeed.y), 0f, 0f), 0.025f * i, facing * 1.4f, 0.7f);
            }

            Blow(_spiral, At(reach - 0.3f, 0.35f, 0f), new Vector3(0f, 2.6f, 0f), _liftAt, facing, 1f, -facing * 270f);
            Blow(_crescent, At(reach - 0.1f, 0.5f, 0.05f), new Vector3(facing * 0.4f, 3.5f, 0f), _liftAt + 0.03f, facing * 0.9f, 1.4f);
            for (int leaf = 0; leaf < _leafCounts.y; leaf++)
            {
                Blow(_leaves, At(reach - Random.Range(0.1f, 0.6f), 0.1f, Random.Range(-0.2f, 0.2f)),
                    new Vector3(facing * Random.Range(-0.5f, 1f), Random.Range(3.5f, 4.8f), Random.Range(-0.3f, 0.3f)), _liftAt);
            }
        }

        /// <summary>The share of its starting speed a swoosh keeps over its life, read off its speed curve, so a
        /// swoosh launched at <c>distance / (share × life)</c> comes to rest that far out.</summary>
        private float Travel()
        {
            if (_travel > 0f)
            {
                return _travel;
            }

            ParticleSystem.VelocityOverLifetimeModule velocity = _swooshes.velocityOverLifetime;
            if (!velocity.enabled)
            {
                return _travel = 1f;
            }

            const int Samples = 64;
            float sum = 0f;
            for (int i = 0; i < Samples; i++)
            {
                sum += velocity.speedModifier.Evaluate((i + 0.5f) / Samples);
            }

            return _travel = Mathf.Max(0.05f, sum / Samples);
        }

        /// <summary>One piece of the gust, after <paramref name="delay"/> seconds: a zero <paramref name="width"/>
        /// leaves it its system's own size.</summary>
        private void Blow(ParticleSystem system, Vector3 at, Vector3 velocity, float delay, float width = 0f, float height = 0f,
            float spin = 0f)
        {
            var emit = new ParticleSystem.EmitParams { position = at, velocity = velocity, applyShapeToPosition = false };
            if (width != 0f)
            {
                emit.startSize3D = new Vector3(width, height, 1f);
                emit.angularVelocity = spin;
            }

            Later(system, emit, delay);
        }
    }
}
