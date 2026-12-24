using BattleBomb.Core.Enemies;
using BattleBomb.Core.Movement;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Presentation.Characters;
using UnityEngine;

namespace BattleBomb.Presentation.Enemies
{
    /// <summary>
    /// An enemy's drawing: flat layers square to the camera, mirrored to the way it faces and as tall as its
    /// definition says. It picks the pose, and works out the one colour laid over the greys of its back and its front:
    /// its element's, pulsing toward a mark's, or the crown's purple while that grows it. It only hands them to each layer's
    /// <see cref="HitFlash"/>, which does all the tinting. One whose wind-up has no body of its own swells and pales
    /// instead. The item an elite drops floats between its back and its front, which is only drawn over it (D22) or over
    /// a player it has swallowed. While it hides a knight the whole of it is see-through, so they can follow their own swing.
    /// Reads the simulation, never writes it (rule 2).
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)]
    public sealed class EnemyCard : MonoBehaviour
    {
        /// <summary>The grey every body is drawn in, in linear light. Divided out of the colour laid over it, so that the
        /// body comes out as that colour and its highlight brighter.</summary>
        private const float BodyGrey = 0.552f;

        /// <summary>How much nearer the camera each is drawn than the last, over a few: on one line, the nearer would
        /// otherwise be decided pixel by pixel.</summary>
        private const float Apart = 0.01f;

        [SerializeField] private EnemyActor _enemy;
        [SerializeField] private HitFlash _back;
        [SerializeField] private HitFlash _front;
        [SerializeField] private HitFlash _face;
        [SerializeField] private SpriteRenderer _item;

        [Tooltip("The colour of one with no element.")]
        [SerializeField] private Color _plain = new Color(0.604f, 0.608f, 0.549f);

        [Tooltip("The colour of one that is growing: the crown's.")]
        [SerializeField] private Color _growing = new Color(0.604f, 0.184f, 0.769f);

        [Tooltip("How much bigger it stands at the end of its wind-up.")]
        [SerializeField] private float _swell = 0.35f;

        [Tooltip("How far toward the next size each of two that merge swells as they walk.")]
        [SerializeField] private float _halfSwells = 0.5f;

        [Tooltip("How solid its front is over an item. With none inside, its back is the whole body.")]
        [Range(0f, 1f)]
        [SerializeField] private float _overItem = 0.45f;

        [Tooltip("How solid it is in all, back and front together, while it hides a knight.")]
        [SerializeField] private float _overKnight = 0.6f;

        [Tooltip("How tall the item inside it is drawn, as a share of its canvas.")]
        [SerializeField] private float _itemSize = 0.38f;

        private SimulationDriver _driver;
        private bool _dressed;
        private float _solid = 1f;

        /// <summary>The colour to lay over a body drawn in that grey for it to come out as <paramref name="color"/>.</summary>
        internal static Color OverGrey(Color color) => (color.linear / BodyGrey).gamma;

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

            EnemyDefinition look = _enemy.Definition;
            bool isHurt = _enemy.IsDepleted || _enemy.Phase == EnemyPhase.Staggered;
            EnemyPose pose = isHurt ? look.Hurt : _enemy.TelegraphFraction > 0f ? _enemy.AttackLook.Windup : look.Rest;
            float windup = isHurt || pose.Back != look.Rest.Back ? 0f : _enemy.TelegraphFraction;
            float tall = look.CardHeight * (1f + _swell * windup);
            float grown = _enemy.SwellFraction;
            bool isCrowned = _enemy.Phase == EnemyPhase.Growing && grown > 0f;
            if (grown > 0f)
            {
                tall = Mathf.Lerp(tall, look.GrowsInto.CardHeight, isCrowned ? grown : _halfSwells * grown);
            }

            transform.position = Vector3.Lerp(_enemy.PreviousPosition, _enemy.Position, _driver.Alpha)
                + Vector3.back * (Apart * (_enemy.NetId % 8));
            float squash = isHurt ? 0f : _enemy.AttackLook.Squash * _enemy.TelegraphFraction;
            transform.localScale = new Vector3(_enemy.Facing == Facing.Left ? -tall : tall, tall * (1f - squash), tall);

            // It hides a standing knight whose eyes, 1.3 up, the camera would see through its body: the middle 0.8 of its canvas, up to 0.7.
            bool hides = false;
            Vector3 camera = transform.InverseTransformPoint(Camera.main.transform.position);
            foreach (CharacterActor knight in _driver.Characters.Ordered)
            {
                Vector3 eyes = transform.InverseTransformPoint(knight.Position + Vector3.up * 1.3f);
                Vector3 seen = Vector3.Lerp(eyes, camera, eyes.z / (eyes.z - camera.z));
                hides |= eyes.z > 0f && Mathf.Abs(seen.x) < 0.4f && seen.y < 0.7f && !knight.Condition.IsDown && !knight.Condition.IsSwallowed;
            }

            Color color = _enemy.Spec.Tuning.Element.IsNone ? _plain : _driver.ColorOf(_enemy.Spec.Tuning.Element, overDrawing: true);
            if (!_enemy.IsDepleted && _enemy.Statuses.Count > 0)
            {
                Color mark = _driver.ColorOf(_enemy.Statuses.Active[0].Element, overDrawing: true);
                color = Color.Lerp(color, mark, 0.45f + 0.2f * Mathf.Sin(Time.time * 9f));
            }

            color = OverGrey(isCrowned ? _growing : Color.Lerp(color, Color.white, windup));
            _front.gameObject.SetActive(_enemy.Phase == EnemyPhase.Full || _item.sprite != null);
            _solid = Mathf.MoveTowards(_solid, hides ? _overKnight : 1f, 2f * Time.deltaTime);
            color.a = _front.gameObject.activeSelf ? 1f - (1f - _solid) / (1f - _overItem) : _solid;
            _back.Show(pose.Back, color);
            color.a = _overItem;
            _front.Show(pose.Front, color);
            _face.Show(pose.Face, Color.white);
        }

        /// <summary>The item inside it, if it is an elite, which never changes while it lives. One that swallows stands around the
        /// player inside it: its back behind them, its front and its face drawn over them.</summary>
        private void Dress()
        {
            _dressed = true;
            if (_enemy.Definition.Swallows)
            {
                _back.transform.localPosition += Vector3.forward * (2f * EnemyActor.BehindItsFront / _enemy.Definition.CardHeight);
                _front.GetComponent<Renderer>().sortingOrder = 1;
                _face.GetComponent<Renderer>().sortingOrder = 2;
            }

            _item.sprite = _driver.ItemIcons.For(_enemy.CarriedDrop.DefinitionId);
            if (_item.sprite != null)
            {
                _item.transform.localScale = Vector3.one * (_itemSize / _item.sprite.bounds.size.y);
            }
        }
    }
}
