using BattleBomb.Core.Movement;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Presentation.Characters;
using UnityEngine;

namespace BattleBomb.Presentation.Enemies
{
    /// <summary>
    /// An enemy's drawing: a flat card square to the camera, mirrored to the way it faces and as tall as its
    /// definition says. The drawing is greys, and this works out the one colour laid over it: its element's, pulsing
    /// toward a mark's and paling through a wind-up, or the crown's purple while it grows. It only hands that colour to
    /// <see cref="HitFlash"/>, which does all the tinting. The card also swells through the wind-up, so the tell reads
    /// by size on an enemy that is already pale. The item an elite drops is drawn in front of it, faded, as if it
    /// floated inside (D22). Reads the simulation, never writes it (§3).
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)]
    public sealed class EnemyCard : MonoBehaviour
    {
        [SerializeField] private EnemyActor _enemy;
        [SerializeField] private HitFlash _flash;
        [SerializeField] private Renderer _card;
        [SerializeField] private SpriteRenderer _item;

        [Tooltip("The colour of one with no element.")]
        [SerializeField] private Color _plain = new Color(0.604f, 0.608f, 0.549f);

        [Tooltip("The colour of one that is growing: the crown's.")]
        [SerializeField] private Color _growing = new Color(0.604f, 0.184f, 0.769f);

        [Tooltip("How much bigger it stands at the end of its wind-up.")]
        [SerializeField] private float _swell = 0.35f;

        [Tooltip("How solid its drawing is: 1 hides everything behind it.")]
        [Range(0f, 1f)]
        [SerializeField] private float _opacity = 0.95f;

        [Tooltip("How tall the item inside it is drawn, as a share of its own height.")]
        [SerializeField] private float _itemSize = 0.55f;

        private SimulationDriver _driver;
        private bool _dressed;

        private void OnEnable() => _driver = SimulationDriver.Find(_driver);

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

            float windup = _enemy.IsDepleted ? 0f : _enemy.TelegraphFraction;
            float tall = _enemy.Definition.CardHeight * (1f + _swell * windup);
            float grown = _enemy.SwellFraction;
            if (grown > 0f)
            {
                tall = Mathf.Lerp(tall, _enemy.Definition.GrowsInto.CardHeight, grown);
            }

            transform.position = Vector3.Lerp(_enemy.PreviousPosition, _enemy.Position, _driver.Alpha);
            transform.localScale = new Vector3(_enemy.Facing == Facing.Left ? -tall : tall, tall, tall);

            Color color = _enemy.Spec.Tuning.Element.IsNone ? _plain : _driver.ColorOf(_enemy.Spec.Tuning.Element, overDrawing: true);
            if (!_enemy.IsDepleted && _enemy.Statuses.Count > 0)
            {
                Color mark = _driver.ColorOf(_enemy.Statuses.Active[0].Element, overDrawing: true);
                color = Color.Lerp(color, mark, 0.45f + 0.2f * Mathf.Sin(Time.time * 9f));
            }

            color = grown > 0f ? _growing : Color.Lerp(color, Color.white, windup);
            color.a = _opacity;
            _flash.Tint(color);
        }

        /// <summary>What never changes while it lives: its drawing, and the item inside it if it is an elite.</summary>
        private void Dress()
        {
            _dressed = true;
            _card.sharedMaterial = _enemy.Definition.Card;
            _item.sprite = _driver.ItemIcons.For(_enemy.CarriedDrop.DefinitionId);
            if (_item.sprite != null)
            {
                _item.transform.localScale = Vector3.one * (_itemSize / _item.sprite.bounds.size.y);
            }
        }
    }
}
