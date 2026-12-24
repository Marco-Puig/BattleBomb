using BattleBomb.Core.Combat;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Movement;
using BattleBomb.Core.Spatial;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.World;
using UnityEngine;

namespace BattleBomb.Presentation.Enemies
{
    /// <summary>
    /// The brute's ground marker: through its long windup the exact impact box glows on the
    /// ground, heating from ember to hot orange, so the dodge answer — depth or jump — is
    /// readable at real speed even when the body is buried in a crowd. Only the brute earns a
    /// marker: it is the melee hit that must never surprise. The body's own swell and colour are
    /// <see cref="EnemyCard"/>'s; this owns nothing but the marker's pixels.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TelegraphTell : MonoBehaviour
    {
        private static readonly Color EmberColor = new Color(0.3f, 0.06f, 0.02f);
        private static readonly Color HotColor = new Color(1f, 0.55f, 0.1f);

        [Tooltip("Enemy whose telegraph is marked. Leave empty to find one on a parent.")]
        [SerializeField] private EnemyActor _enemy;

        private Transform _marker;
        private MeshRenderer _renderer;

        private void OnEnable()
        {
            if (_enemy == null)
            {
                _enemy = GetComponentInParent<EnemyActor>();
            }

            if (_marker == null)
            {
                // Unparented on purpose: EnemyCard repositions this object's parent in world
                // space every frame, and the marker belongs to the ground, not the body.
                _renderer = PlainShape.Create(PrimitiveType.Cube, "GroundMarker", null);
                _marker = _renderer.transform;
                _marker.gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            if (_marker != null)
            {
                Destroy(_marker.gameObject);
                _marker = null;
            }
        }

        private void LateUpdate()
        {
            if (_enemy == null || _marker == null)
            {
                return;
            }

            bool show = _enemy.IsConfigured
                && !_enemy.IsDepleted
                && _enemy.Spec.Tuning.Archetype == EnemyArchetype.Brute
                && (_enemy.Phase == EnemyPhase.Telegraph || _enemy.Phase == EnemyPhase.Active);
            if (_marker.gameObject.activeSelf != show)
            {
                _marker.gameObject.SetActive(show);
            }

            if (!show)
            {
                return;
            }

            AttackTuning attack = _enemy.Attack;
            float direction = _enemy.Facing == Facing.Right ? 1f : -1f;
            float near = DepthBand.Clamp(_enemy.Position.z - attack.DepthTolerance);
            float far = DepthBand.Clamp(_enemy.Position.z + attack.DepthTolerance);
            _marker.position = new Vector3(_enemy.Position.x + direction * attack.ReachX * 0.5f, _enemy.Position.y + 0.05f, (near + far) * 0.5f);
            _marker.localScale = new Vector3(attack.ReachX, 0.04f, far - near);

            float heat = _enemy.Phase == EnemyPhase.Active ? 1f : _enemy.TelegraphFraction;
            _renderer.Tint(Color.Lerp(EmberColor, HotColor, heat));
        }
    }
}
