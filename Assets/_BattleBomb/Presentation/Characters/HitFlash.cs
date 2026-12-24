using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.Presentation.Characters
{
    /// <summary>
    /// The one thing that tints a body. It blinks red when the simulation reports a hit on it, and washes a
    /// downed player, an emptied dummy or a dying enemy pale: most of the drawing is traded for a pale glow,
    /// so it reads as out without going dark in the play band (ART_BIBLE §4). The wash needs the
    /// body's materials to have emission on. Observes <c>HitLanded</c>; never writes gameplay state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HitFlash : HitObserver
    {
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [Tooltip("Renderer to tint. Leave empty to use the first one below this object.")]
        [SerializeField] private Renderer _renderer;

        [Tooltip("Further renderers tinted with it: every part of a puppet.")]
        [SerializeField] private Renderer[] _parts = new Renderer[0];

        [SerializeField] private float _flashSeconds = 0.12f;

        [Tooltip("How much of its own drawing a washed body keeps; the rest is the wash.")]
        [Range(0f, 1f)]
        [SerializeField] private float _emptiedKeeps = 0.4f;

        [Tooltip("The pale colour a body is washed toward.")]
        [SerializeField] private Color _emptiedWash = new Color(0.9f, 0.92f, 0.96f);

        private MaterialPropertyBlock _block;
        private Component _body;
        private Color _restColor = Color.white;
        private float _flashUntil;
        private Texture _drawing;
        private (Color Colour, Color Glow)? _worn;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (_renderer == null)
            {
                _renderer = GetComponentInChildren<Renderer>();
            }

            Component body = GetComponentInParent<SimTarget>();
            _body = body != null ? body : GetComponentInParent<CharacterActor>();
            _block = new MaterialPropertyBlock();
            _drawing = null;
            _worn = null;
            if (_renderer != null && _renderer.sharedMaterial != null
                && _renderer.sharedMaterial.HasProperty(BaseColor))
            {
                _restColor = _renderer.sharedMaterial.GetColor(BaseColor);
            }
        }

        /// <summary>The drawing it shows, and the colour laid over it until a flash or the wash takes it.</summary>
        internal void Show(Texture drawing, Color rest)
        {
            if (drawing != _drawing)
            {
                _drawing = drawing;
                _block.SetTexture(BaseMap, drawing);
                _worn = null;
            }

            _restColor = rest;
        }

        protected override void OnHit(HitEvent hit)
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
            if ((_body is SimTarget target && target.IsDepleted)
                || (_body is CharacterActor player && player.Condition.IsDown))
            {
                color = new Color(
                    _restColor.r * _emptiedKeeps, _restColor.g * _emptiedKeeps, _restColor.b * _emptiedKeeps, _restColor.a);
                glow = _emptiedWash * (1f - _emptiedKeeps);
            }

            if (Time.time < _flashUntil)
            {
                color = new Color(1f, 0.25f, 0.2f, _restColor.a);
                glow = Color.black;
            }

            if (_worn is { } worn && worn.Colour == color && worn.Glow == glow)
            {
                return;
            }

            _worn = (color, glow);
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
