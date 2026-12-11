using System.Collections.Generic;
using BattleBomb.Core.Feel;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.Presentation.Effects
{
    /// <summary>
    /// The weight of a landed hit (tavern pilot N5): a spark that pops at the target, debris that
    /// falls, dust for a partner shove, a pinprick for a burn's tick, and a short jolt of the view
    /// for heavy hits and crits. Observes <c>HitLanded</c>, which a guest raises too, so both
    /// machines show the same. Runs after the camera rig, so the jolt rides on its framing and is
    /// taken off again before the rig moves next frame.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    [DisallowMultipleComponent]
    public sealed class ImpactFx : MonoBehaviour
    {
        private const int PoolSize = 16;

        [Tooltip("Driver whose hits are observed. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        [Tooltip("Spark drawings in SparkKind order: light, heavy, crit, dust, pinprick.")]
        [SerializeField] private Material[] _sparks = new Material[5];

        [Tooltip("Spark sizes in SparkKind order, in units.")]
        [SerializeField] private float[] _sizes = { 0.9f, 1.3f, 1.6f, 1.0f, 0.35f };

        [SerializeField] private ParticleSystem _debris;

        [Tooltip("How far above a target's feet its spark pops.")]
        [SerializeField] private float _sparkHeight = 1f;

        [SerializeField] private float _shakeAmplitude = 0.08f;
        [SerializeField] private float _shakeSeconds = 0.18f;

        private readonly List<Spark> _live = new List<Spark>();
        private readonly Stack<Transform> _free = new Stack<Transform>();
        private Transform _view;
        private Vector3 _shakeApplied;
        private float _shakeLeft;
        private float _shakeStrength;

        private struct Spark
        {
            public Transform Card;
            public float Age;
            public float Size;
        }

        private void OnEnable()
        {
            if (_driver == null)
            {
                _driver = FindAnyObjectByType<SimulationDriver>();
            }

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

            Unshake();
        }

        private void OnHit(HitEvent hit)
        {
            SparkKind kind = ImpactCurve.SparkFor(hit.HitstopSteps, hit.IsCrit, hit.IsPartner, hit.IsDamageOverTime);
            bool atFeet = kind == SparkKind.Dust;
            Vector3 at = hit.Position + new Vector3(0f, atFeet ? 0.3f : _sparkHeight, -0.4f);
            Pop(kind, at);

            int debris = ImpactCurve.DebrisFor(kind);
            if (debris > 0 && _debris != null && !(hit.Target is TrainingDummy))
            {
                _debris.Emit(new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true }, debris);
            }

            if (ImpactCurve.Jolts(kind))
            {
                float strength = _shakeAmplitude * (kind == SparkKind.Crit ? 1.5f : 1f);
                if (_shakeLeft <= 0f || strength >= _shakeStrength)
                {
                    _shakeStrength = strength;
                    _shakeLeft = _shakeSeconds;
                }
            }
        }

        /// <summary>
        /// A puff of dust where a blade lands on the floor (playtest P3): the heavy's chop and the slam. Not a hit,
        /// so no debris and no jolt; <paramref name="feet"/> is the floor point, and the puff sits where a hit's
        /// dust would.
        /// </summary>
        public void Dust(Vector3 feet, float scale) =>
            Pop(SparkKind.Dust, feet + new Vector3(0f, 0.3f, -0.4f), scale);

        private void Pop(SparkKind kind, Vector3 at, float scale = 1f)
        {
            int index = (int)kind;
            if (index >= _sparks.Length || _sparks[index] == null)
            {
                return;
            }

            Transform card = _free.Count > 0 ? _free.Pop() : NewCard();
            if (card == null)
            {
                return;
            }

            card.gameObject.SetActive(true);
            card.position = at;
            card.rotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
            card.GetComponent<Renderer>().sharedMaterial = _sparks[index];
            float size = (index < _sizes.Length ? _sizes[index] : 1f) * scale;
            card.localScale = Vector3.one * (size * ImpactCurve.Scale(0f));
            _live.Add(new Spark { Card = card, Age = 0f, Size = size });
        }

        private Transform NewCard()
        {
            if (_live.Count >= PoolSize)
            {
                return null;
            }

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(quad.GetComponent<Collider>());
            quad.name = "Spark";
            quad.transform.SetParent(transform, false);
            var renderer = quad.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return quad.transform;
        }

        private void Update() => Unshake();

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                Spark spark = _live[i];
                spark.Age += dt;
                if (spark.Age >= ImpactCurve.LifeSeconds)
                {
                    spark.Card.gameObject.SetActive(false);
                    _free.Push(spark.Card);
                    _live.RemoveAt(i);
                    continue;
                }

                spark.Card.localScale = Vector3.one * (spark.Size * ImpactCurve.Scale(spark.Age));
                _live[i] = spark;
            }

            if (_shakeLeft > 0f)
            {
                if (_view == null && Camera.main != null)
                {
                    _view = Camera.main.transform;
                }

                _shakeLeft -= dt;
                float fade = Mathf.Clamp01(_shakeLeft / _shakeSeconds);
                float t = Time.time * 45f;
                _shakeApplied = new Vector3(
                    Mathf.PerlinNoise(t, 0.3f) * 2f - 1f,
                    Mathf.PerlinNoise(0.7f, t) * 2f - 1f,
                    0f) * (_shakeStrength * fade * fade);
                if (_view != null)
                {
                    _view.position += _shakeApplied;
                }
            }
        }

        private void Unshake()
        {
            if (_view != null)
            {
                _view.position -= _shakeApplied;
            }

            _shakeApplied = Vector3.zero;
        }
    }
}
