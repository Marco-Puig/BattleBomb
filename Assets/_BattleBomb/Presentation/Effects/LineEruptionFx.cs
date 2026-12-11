using System.Collections.Generic;
using BattleBomb.Core.Combat;
using BattleBomb.Gameplay.Data;
using UnityEngine;

namespace BattleBomb.Presentation.Effects
{
    /// <summary>
    /// An element's signature line drawn as flames erupting from the ground (EFFECTS "Fire's cast is
    /// not a fireball"): one after another out to the line's reach, a bed flares, a tongue squashes
    /// and then leaps, stretching as it rises, and embers spray out and fall. Which element it draws
    /// is authored on the prefab, so another element's line is data. Played by
    /// <see cref="Characters.CastTell"/>, which reads only replicated state, so a guest draws it too.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LineEruptionFx : MonoBehaviour
    {
        [Tooltip("The element whose signature line this draws.")]
        [SerializeField] private ElementDefinition _element;

        [SerializeField] private ParticleSystem _beds;
        [SerializeField] private ParticleSystem _tongues;
        [SerializeField] private ParticleSystem _embers;

        [Tooltip("Flames along one line.")]
        [SerializeField] private int _count = 7;

        [Tooltip("How far ahead of the caster the first flame stands, and how far short of the reach the last one does.")]
        [SerializeField] private float _inset = 0.3f;

        [Tooltip("Seconds from the first flame to the last: the line runs out from the caster.")]
        [SerializeField] private float _runSeconds = 0.08f;

        [Tooltip("How far each flame may stray from its even place, along the line and across it, so the row is not a fence.")]
        [SerializeField] private Vector2 _scatter = new Vector2(0.12f, 0.15f);

        [SerializeField] private int _embersPerFlame = 3;

        [Tooltip("How far toward the camera the line is drawn, so it reads over the cards it hits.")]
        [SerializeField] private float _forward = 0.3f;

        private readonly List<Flame> _pending = new List<Flame>();

        private struct Flame
        {
            public Vector3 At;
            public float Facing;
            public float Due;
        }

        public bool Draws(ElementId element) => _element != null && _element.Id == element;

        /// <summary>Starts a line at a caster's feet, running <paramref name="reach"/> units their way.</summary>
        public void Play(Vector3 feet, float facing, float reach)
        {
            float now = Time.time;
            float span = Mathf.Max(0f, reach - 2f * _inset);
            for (int i = 0; i < _count; i++)
            {
                float t = _count > 1 ? (float)i / (_count - 1) : 0f;
                float along = _inset + span * t + Random.Range(-_scatter.x, _scatter.x);
                float across = Random.Range(-_scatter.y, _scatter.y);
                _pending.Add(new Flame
                {
                    At = feet + new Vector3(facing * along, 0f, across - _forward),
                    Facing = facing,
                    Due = now + _runSeconds * t,
                });
            }
        }

        private void Update()
        {
            float now = Time.time;
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                if (_pending[i].Due > now)
                {
                    continue;
                }

                Erupt(_pending[i]);
                _pending.RemoveAt(i);
            }
        }

        private void Erupt(Flame flame)
        {
            var at = new ParticleSystem.EmitParams { position = flame.At, applyShapeToPosition = false };
            _beds.Emit(at, 1);
            _tongues.Emit(at, 1);

            for (int i = 0; i < _embersPerFlame; i++)
            {
                _embers.Emit(new ParticleSystem.EmitParams
                {
                    position = flame.At + Vector3.up * Random.Range(0.3f, 0.7f),
                    velocity = new Vector3(
                        flame.Facing * Random.Range(0.3f, 2.2f), Random.Range(2.5f, 4.5f), Random.Range(-0.6f, 0.6f)),
                    applyShapeToPosition = false,
                }, 1);
            }
        }

        private void OnDisable() => _pending.Clear();
    }
}
