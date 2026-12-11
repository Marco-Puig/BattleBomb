using BattleBomb.Core.Feel;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.Presentation.Characters
{
    /// <summary>
    /// Rocks the dummy away from whoever hit it and lets it wobble back upright, about the
    /// pivot this component sits on, and throws a few bits of straw the same way. Observes
    /// <c>HitLanded</c>; never writes gameplay state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DummyRock : MonoBehaviour
    {
        [Tooltip("Driver whose hits are observed. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        [Tooltip("Degrees per second a hit tips the dummy with: about 160 rocks it 8 degrees.")]
        [SerializeField] private float _kick = 160f;

        [SerializeField] private float _stiffness = 200f;
        [SerializeField] private float _damping = 6f;

        [Tooltip("Emitters of the straw a hit throws off, one per drawing; each bit picks one at random.")]
        [SerializeField] private ParticleSystem[] _straw = new ParticleSystem[0];

        [SerializeField] private int _strawPerHit = 4;

        private TrainingDummy _dummy;
        private Spring _angle = Spring.At(0f);
        private Spring _punch = Spring.At(1f);
        private Quaternion _rest;
        private Vector3 _restScale;

        private void OnEnable()
        {
            if (_driver == null)
            {
                _driver = FindAnyObjectByType<SimulationDriver>();
            }

            _dummy = GetComponentInParent<TrainingDummy>();
            _rest = transform.localRotation;
            _restScale = transform.localScale;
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

            _angle = Spring.At(0f);
            _punch = Spring.At(1f);
            transform.localRotation = _rest;
            transform.localScale = _restScale;
        }

        private void OnHit(HitEvent hit)
        {
            if (_dummy == null || hit.Target != _dummy)
            {
                return;
            }

            float from = hit.Attacker != null ? hit.Attacker.transform.position.x : hit.Position.x;
            float away = _dummy.Position.x >= from ? 1f : -1f;
            _angle = _angle.Kicked(-away * _kick * (1f + 0.35f * hit.HitstopSteps));
            _punch = new Spring(Mathf.Max(0.7f, 0.92f - 0.03f * hit.HitstopSteps), 0f);
            ThrowStraw(away);
        }

        private void ThrowStraw(float away)
        {
            if (_straw.Length == 0)
            {
                return;
            }

            for (int i = 0; i < _strawPerHit; i++)
            {
                var toss = new ParticleSystem.EmitParams
                {
                    velocity = new Vector3(away * Random.Range(0.6f, 2.4f), Random.Range(1.4f, 3f), 0f),
                };
                _straw[Random.Range(0, _straw.Length)].Emit(toss, 1);
            }
        }

        private void LateUpdate()
        {
            _angle = _angle.Step(0f, _stiffness, _damping, Time.deltaTime);
            transform.localRotation = _rest * Quaternion.Euler(0f, 0f, _angle.Value);
            _punch = _punch.Step(1f, 600f, 20f, Time.deltaTime);
            transform.localScale = new Vector3(
                _restScale.x * _punch.Value, _restScale.y / Mathf.Sqrt(_punch.Value), _restScale.z);
        }
    }
}
