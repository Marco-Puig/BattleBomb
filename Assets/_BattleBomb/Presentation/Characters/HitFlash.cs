using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.Presentation.Characters
{
    /// <summary>
    /// Blinks the body red when the simulation reports a hit on it, holds a downed player grey, and
    /// washes an emptied dummy pale until it refills: most of its drawing is traded for a pale glow,
    /// so it reads as drained without going dark in the play band (ART_BIBLE §4). The wash needs the
    /// body's material to have emission on. Observes <c>HitLanded</c>; never writes gameplay state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HitFlash : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [Tooltip("Driver whose hits are observed. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        [Tooltip("Renderer to tint. Leave empty to use the first one below this object.")]
        [SerializeField] private Renderer _renderer;

        [Tooltip("Further renderers tinted with it: every part of a puppet.")]
        [SerializeField] private Renderer[] _parts = new Renderer[0];

        [SerializeField] private float _flashSeconds = 0.12f;

        [Tooltip("How much of its own drawing an emptied dummy keeps; the rest is the wash.")]
        [Range(0f, 1f)]
        [SerializeField] private float _emptiedKeeps = 0.4f;

        [Tooltip("The pale colour an emptied dummy is washed toward.")]
        [SerializeField] private Color _emptiedWash = new Color(0.9f, 0.92f, 0.96f);

        private MaterialPropertyBlock _block;
        private Component _body;
        private Color _restColor = Color.white;
        private float _flashUntil;

        private void OnEnable()
        {
            if (_driver == null)
            {
                _driver = FindAnyObjectByType<SimulationDriver>();
            }

            if (_renderer == null)
            {
                _renderer = GetComponentInChildren<Renderer>();
            }

            Component body = GetComponentInParent<TrainingDummy>();
            _body = body != null ? body : GetComponentInParent<CharacterActor>();
            _block = new MaterialPropertyBlock();
            if (_renderer != null && _renderer.sharedMaterial != null
                && _renderer.sharedMaterial.HasProperty(BaseColor))
            {
                _restColor = _renderer.sharedMaterial.GetColor(BaseColor);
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
        }

        private void OnHit(HitEvent hit)
        {
            if (_body != null && hit.Target == _body)
            {
                _flashUntil = Time.time + _flashSeconds;
            }
        }

        private void LateUpdate()
        {
            if (_renderer == null)
            {
                return;
            }

            Color color = _restColor;
            Color glow = Color.black;
            if (_body is TrainingDummy dummy && dummy.IsDepleted)
            {
                color = new Color(
                    _restColor.r * _emptiedKeeps, _restColor.g * _emptiedKeeps, _restColor.b * _emptiedKeeps, _restColor.a);
                glow = _emptiedWash * (1f - _emptiedKeeps);
            }
            else if (_body is CharacterActor player && player.Condition.IsDown)
            {
                color = new Color(0.32f, 0.32f, 0.32f);
            }

            if (Time.time < _flashUntil)
            {
                color = new Color(1f, 0.25f, 0.2f);
                glow = Color.black;
            }

            _block.SetColor(BaseColor, color);
            _block.SetColor(EmissionColor, glow);
            _renderer.SetPropertyBlock(_block);
            for (int i = 0; i < _parts.Length; i++)
            {
                if (_parts[i] != null)
                {
                    _parts[i].SetPropertyBlock(_block);
                }
            }
        }
    }
}
