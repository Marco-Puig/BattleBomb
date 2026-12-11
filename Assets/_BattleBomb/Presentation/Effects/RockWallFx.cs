using System.Collections.Generic;
using BattleBomb.Core.Combat;
using BattleBomb.Gameplay.Data;
using UnityEngine;

namespace BattleBomb.Presentation.Effects
{
    /// <summary>
    /// An element's signature drawn as a short wall of rocks erupting from the floor (EFFECTS §3 and the
    /// eight beats): chips burst from the hand; rocks erupt out from the caster to the cast's reach,
    /// growing toward it, up to a crest and a spire; smaller rocks fan out in front, leaning; each
    /// eruption kicks up pebbles and a puff of pale dust. Every piece overshoots and shakes as it lands
    /// (the shake is the living-sprite shader's), stands, then crumbles down into the floor, breaking
    /// into pebbles that tumble and fall and dust that swells, drifts and lingers after the wall.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RockWallFx : SignatureFx
    {
        [Tooltip("The element whose signature this draws.")]
        [SerializeField] private ElementDefinition _element;

        [SerializeField] private ParticleSystem _burst;
        [SerializeField] private ParticleSystem _rocks;
        [SerializeField] private ParticleSystem _crest;
        [SerializeField] private ParticleSystem _spire;
        [SerializeField] private ParticleSystem _sideRocks;
        [SerializeField] private ParticleSystem _pebbles;
        [SerializeField] private ParticleSystem _dust;

        [Tooltip("Rocks between the caster and the crest.")]
        [SerializeField] private int _count = 4;

        [Tooltip("How far ahead of the caster the first rock stands.")]
        [SerializeField] private float _inset = 0.65f;

        [Tooltip("How far short of the reach the crest and the spire stand.")]
        [SerializeField] private Vector2 _crestInset = new Vector2(0.35f, 0.1f);

        [Tooltip("A rock's size by the caster and by the crest: the wall grows toward its reach.")]
        [SerializeField] private Vector2 _rockSize = new Vector2(0.9f, 1.3f);

        [Tooltip("The crest's size and the spire's.")]
        [SerializeField] private Vector2 _crestSize = new Vector2(1.9f, 2.1f);

        [Tooltip("Side rocks, their size against the rock beside them, and how far in front of the wall they stand.")]
        [SerializeField] private int _sides = 3;
        [SerializeField] private float _sideScale = 0.5f;
        [SerializeField] private float _sideDepth = 0.45f;

        [Tooltip("Seconds from the first rock to the spire: the wall rises out from the caster almost at once.")]
        [SerializeField] private float _runSeconds = 0.1f;

        [Tooltip("Seconds a rock stands, shortest and longest, from its eruption to the end of its crumble.")]
        [SerializeField] private Vector2 _stands = new Vector2(0.65f, 0.75f);

        [Tooltip("The share of its life after which a piece crumbles.")]
        [SerializeField] private float _crumblesAt = 0.6f;

        [Tooltip("Pebbles each eruption kicks up, and each crumble breaks into.")]
        [SerializeField] private Vector2Int _pebbleCounts = new Vector2Int(2, 3);

        [Tooltip("Dust puffs each crumble leaves.")]
        [SerializeField] private int _dustCrumbled = 1;

        [Tooltip("How far each rock may stray from its even place, along the wall and across it.")]
        [SerializeField] private Vector2 _scatter = new Vector2(0.08f, 0.1f);

        [Tooltip("Where the hand is against the caster's feet, facing right.")]
        [SerializeField] private Vector3 _hand = new Vector3(0.35f, 0.9f, -0.3f);

        [Tooltip("How far toward the camera the wall is drawn, so it reads over the cards it hits.")]
        [SerializeField] private float _forward = 0.3f;

        private readonly List<Rock> _standing = new List<Rock>();

        private struct Rock
        {
            public ParticleSystem System;
            public Vector3 At;
            public float Facing;
            public float Size;
            public float Lean;
            public float Due;
            public float Life;
            public bool Risen;
        }

        public override bool Draws(ElementId element) => _element != null && _element.Id == element;

        public override void Play(Vector3 feet, float facing, float reach)
        {
            float now = Time.time;
            _burst.Emit(new ParticleSystem.EmitParams
            {
                position = feet + new Vector3(facing * _hand.x, _hand.y, _hand.z),
                velocity = new Vector3(facing * 0.8f, 0f, 0f),
                applyShapeToPosition = false,
            }, 1);

            float crest = Mathf.Max(_inset, reach - _crestInset.x);
            float lastRock = Mathf.Max(_inset, crest - 0.2f);
            for (int i = 0; i < _count; i++)
            {
                float t = _count > 1 ? (float)i / (_count - 1) : 0f;
                Raise(_rocks, feet, facing, Mathf.Lerp(_inset, lastRock, t) + Random.Range(-_scatter.x, _scatter.x),
                    Random.Range(-_scatter.y, _scatter.y), Mathf.Lerp(_rockSize.x, _rockSize.y, t), 0f, now + 0.8f * _runSeconds * t, 1f);
            }

            Raise(_crest, feet, facing, crest, 0f, _crestSize.x, 0f, now + 0.85f * _runSeconds, 1.12f);
            Raise(_spire, feet, facing, Mathf.Max(_inset, reach - _crestInset.y), 0.12f, _crestSize.y, 0f, now + _runSeconds, 1.12f);
            for (int s = 0; s < _sides; s++)
            {
                float t = (s + 0.5f) / _sides;
                float lean = (s % 2 == 0 ? 1f : -1f) * Random.Range(8f, 16f);
                Raise(_sideRocks, feet, facing, Mathf.Lerp(_inset, crest, t) + Random.Range(-_scatter.x, _scatter.x),
                    -_sideDepth - Random.Range(0f, _scatter.y), _sideScale * Mathf.Lerp(_rockSize.x, _rockSize.y, t), lean,
                    now + _runSeconds * t + 0.04f, 0.85f);
            }
        }

        /// <summary>Queues one piece: <paramref name="lives"/> scales how long it stands against a rock.</summary>
        private void Raise(ParticleSystem system, Vector3 feet, float facing, float along, float across, float size, float lean,
            float due, float lives) =>
            _standing.Add(new Rock
            {
                System = system,
                At = feet + new Vector3(facing * along, 0f, across - _forward),
                Facing = facing,
                Size = size,
                Lean = lean,
                Due = due,
                Life = Random.Range(_stands.x, _stands.y) * lives,
            });

        private void Update()
        {
            float now = Time.time;
            for (int i = _standing.Count - 1; i >= 0; i--)
            {
                Rock rock = _standing[i];
                if (!rock.Risen)
                {
                    if (rock.Due > now)
                    {
                        continue;
                    }

                    Erupt(rock);
                    rock.Risen = true;
                    _standing[i] = rock;
                }

                if (now < rock.Due + _crumblesAt * rock.Life)
                {
                    continue;
                }

                Crumble(rock);
                _standing.RemoveAt(i);
            }
        }

        private void Erupt(Rock rock)
        {
            rock.System.Emit(new ParticleSystem.EmitParams
            {
                position = rock.At,
                startSize = rock.Size,
                startLifetime = rock.Life,
                rotation = rock.Lean,
                applyShapeToPosition = false,
            }, 1);

            for (int p = 0; p < _pebbleCounts.x; p++)
            {
                Pebble(rock.At + new Vector3(Random.Range(-0.2f, 0.2f), 0.15f, -0.05f),
                    new Vector3(rock.Facing * Random.Range(-0.6f, 1.2f), Random.Range(2.4f, 3.8f), Random.Range(-0.4f, 0.4f)));
            }

            Puff(rock.At + new Vector3(Random.Range(-0.15f, 0.15f), 0.2f, -0.1f), 0.4f * rock.Size, Random.Range(0.5f, 0.7f));
        }

        private void Crumble(Rock rock)
        {
            for (int p = 0; p < _pebbleCounts.y; p++)
            {
                Pebble(rock.At + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.2f, 0.5f) * rock.Size, -0.05f),
                    new Vector3(Random.Range(-1f, 1f), Random.Range(1.2f, 2.4f), Random.Range(-0.3f, 0.3f)));
            }

            for (int d = 0; d < _dustCrumbled; d++)
            {
                Puff(rock.At + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.25f, 0.4f), -0.1f),
                    Random.Range(0.45f, 0.6f) * rock.Size, Random.Range(0.7f, 1f));
            }
        }

        private void Pebble(Vector3 at, Vector3 velocity) =>
            _pebbles.Emit(new ParticleSystem.EmitParams { position = at, velocity = velocity, applyShapeToPosition = false }, 1);

        private void Puff(Vector3 at, float size, float life) =>
            _dust.Emit(new ParticleSystem.EmitParams
            {
                position = at,
                velocity = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.15f, 0.35f), 0f),
                startSize = size,
                startLifetime = life,
                applyShapeToPosition = false,
            }, 1);

        private void OnDisable() => _standing.Clear();
    }
}
