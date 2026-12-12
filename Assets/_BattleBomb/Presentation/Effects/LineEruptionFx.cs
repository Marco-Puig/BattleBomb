using System.Collections.Generic;
using UnityEngine;

namespace BattleBomb.Presentation.Effects
{
    /// <summary>
    /// An element's signature line drawn as flames erupting from the ground (EFFECTS "Fire's cast is
    /// not a fireball"): a burst leaves the hand and the line runs out to its reach as a wave; each
    /// flame rises from nothing, burns alive (its drawings, sway and flicker are the living-sprite
    /// shader's), sends embers up while it burns, and dies down into embers. Which element it draws is
    /// authored on the prefab, so another element's line is data. Played by
    /// <see cref="Characters.CastTell"/>, which reads only replicated state, so a guest draws it too.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LineEruptionFx : SignatureFx
    {
        [SerializeField] private ParticleSystem _beds;
        [SerializeField] private ParticleSystem _tongues;
        [SerializeField] private ParticleSystem _embers;

        [Tooltip("Flames along one line.")]
        [SerializeField] private int _count = 7;

        [Tooltip("How far ahead of the caster the first flame stands, and how far short of the reach the last one does.")]
        [SerializeField] private float _inset = 0.3f;

        [Tooltip("Seconds from the first flame to the last: the line runs out from the caster as a wave.")]
        [SerializeField] private float _runSeconds = 0.28f;

        [Tooltip("Seconds each flame burns, shortest and longest.")]
        [SerializeField] private Vector2 _burns = new Vector2(0.6f, 0.8f);

        [Tooltip("Seconds between the embers a burning flame sends up.")]
        [SerializeField] private float _emberEvery = 0.09f;

        [Tooltip("How far each flame may stray from its even place, along the line and across it, so the row is not a fence.")]
        [SerializeField] private Vector2 _scatter = new Vector2(0.12f, 0.15f);

        [Tooltip("Embers a flame leaves as it dies down.")]
        [SerializeField] private int _embersAtDeath = 3;

        private readonly List<Flame> _flames = new List<Flame>();

        private struct Flame
        {
            public Vector3 At;
            public float Facing;
            public float Due;
            public float Life;
            public bool Lit;
            public float NextEmber;
        }

        public override void Play(Vector3 feet, float facing, float reach)
        {
            float now = Time.time;
            Burst(feet, facing);

            float span = Mathf.Max(0f, reach - 2f * _inset);
            for (int i = 0; i < _count; i++)
            {
                float t = _count > 1 ? (float)i / (_count - 1) : 0f;
                float along = _inset + span * t + Random.Range(-_scatter.x, _scatter.x);
                float across = Random.Range(-_scatter.y, _scatter.y);
                _flames.Add(new Flame
                {
                    At = Ahead(feet, facing, along, 0f, across),
                    Facing = facing,
                    Due = now + _runSeconds * t,
                    Life = Random.Range(_burns.x, _burns.y),
                });
            }
        }

        private void Update()
        {
            float now = Time.time;
            for (int i = _flames.Count - 1; i >= 0; i--)
            {
                Flame flame = _flames[i];
                if (!flame.Lit)
                {
                    if (flame.Due > now)
                    {
                        continue;
                    }

                    Erupt(flame);
                    flame.Lit = true;
                    flame.NextEmber = flame.Due + Random.Range(0.3f, 1f) * _emberEvery;
                }

                float dies = flame.Due + flame.Life;
                while (flame.NextEmber <= Mathf.Min(now, dies))
                {
                    Ember(flame.At + new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.35f, 0.9f), -0.05f),
                        new Vector3(flame.Facing * Random.Range(-0.2f, 0.5f), Random.Range(0.9f, 1.7f), Random.Range(-0.2f, 0.2f)));
                    flame.NextEmber += _emberEvery * Random.Range(0.7f, 1.3f);
                }

                if (now >= dies)
                {
                    for (int e = 0; e < _embersAtDeath; e++)
                    {
                        Ember(flame.At + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.05f, 0.3f), -0.05f),
                            new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.5f, 1.1f), Random.Range(-0.2f, 0.2f)));
                    }

                    _flames.RemoveAt(i);
                    continue;
                }

                _flames[i] = flame;
            }
        }

        private void Erupt(Flame flame)
        {
            var at = new ParticleSystem.EmitParams
            {
                position = flame.At,
                startLifetime = flame.Life,
                applyShapeToPosition = false,
            };
            _beds.Emit(at, 1);
            _tongues.Emit(at, 1);
        }

        private void Ember(Vector3 at, Vector3 velocity) =>
            _embers.Emit(new ParticleSystem.EmitParams { position = at, velocity = velocity, applyShapeToPosition = false }, 1);

        private void OnDisable() => _flames.Clear();
    }
}
