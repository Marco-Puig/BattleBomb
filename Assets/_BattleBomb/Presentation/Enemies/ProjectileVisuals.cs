using System.Collections.Generic;
using BattleBomb.Core.Combat;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.Presentation.Effects;
using UnityEngine;

namespace BattleBomb.Presentation.Enemies
{
    /// <summary>
    /// Placeholder bolts for the simulation's projectiles, each with a grounded shadow blob — a
    /// projectile's depth is combat information (D14), and the blob is where that truth lives on
    /// screen. The bolt itself renders raised to chest height while the simulation flies at foot
    /// height, so jumping still clears what the eye tracks. Bolt size scales with damage, up to a ceiling: the
    /// caster's slow artillery visibly outweighs the archer's poke. A bow's shot is drawn as its arrow, and its shadow is as long and as thin. A player's bolt whose element has a
    /// drawn signature (<see cref="SignatureFx"/>) is left to it, ball and blob both: its row runs on the
    /// ground in the bolt's lane, so it carries the depth itself. Reads the driver's list and owns only
    /// its own pool.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ProjectileVisuals : MonoBehaviour
    {
        private static readonly Color BoltColor = new Color(1f, 0.85f, 0.3f);
        private const float ArrowScale = 1.6f;
        private const float ArrowShadowWidth = 0.14f;
        private const float LargestBolt = 0.9f;
        private static readonly Color BlobColor = new Color(0.1f, 0.1f, 0.1f);

        [Tooltip("Driver whose projectiles are shown. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        [Tooltip("How high above its simulated flight line a bolt renders.")]
        [SerializeField] private float _boltHeight = 1f;

        [Tooltip("The arrow a player's bow looses, drawn flying right.")]
        [SerializeField] private Sprite _arrow;

        private readonly List<MeshRenderer> _bolts = new List<MeshRenderer>();
        private readonly List<MeshRenderer> _blobs = new List<MeshRenderer>();
        private readonly List<SpriteRenderer> _arrows = new List<SpriteRenderer>();
        private SignatureFx[] _signatures;

        private void OnEnable() => _driver = SimulationDriver.Find(_driver);

        private void OnDisable()
        {
            for (int i = 0; i < _bolts.Count; i++)
            {
                if (_bolts[i] != null)
                {
                    Destroy(_bolts[i].gameObject);
                }

                if (_blobs[i] != null)
                {
                    Destroy(_blobs[i].gameObject);
                }
            }

            _bolts.Clear();
            _blobs.Clear();
            _arrows.Clear();
        }

        private void LateUpdate()
        {
            if (_driver == null)
            {
                return;
            }

            IReadOnlyList<ProjectileState> projectiles = _driver.Projectiles;
            _signatures ??= FindObjectsByType<SignatureFx>(FindObjectsInactive.Exclude);
            while (_bolts.Count < projectiles.Count)
            {
                _bolts.Add(CreateBall("Bolt", BoltColor));
                _blobs.Add(CreateBall("BoltShadow", BlobColor));
                SpriteRenderer arrow = new GameObject("Arrow").AddComponent<SpriteRenderer>();
                arrow.sprite = _arrow;
                arrow.transform.SetParent(_bolts[_bolts.Count - 1].transform, false);
                _arrows.Add(arrow);
            }

            // Straight-line flight, so the render position can lead the fixed step exactly.
            float lead = _driver.Alpha * _driver.StepDuration;
            for (int i = 0; i < _bolts.Count; i++)
            {
                bool live = i < projectiles.Count
                    && !(projectiles[i].FromPlayer && SignatureFx.For(_signatures, projectiles[i].Element) != null);
                if (_bolts[i].gameObject.activeSelf != live)
                {
                    _bolts[i].gameObject.SetActive(live);
                    _blobs[i].gameObject.SetActive(live);
                }

                if (!live)
                {
                    continue;
                }

                ProjectileState projectile = projectiles[i];
                Vector3 at = projectile.Position + projectile.Velocity * lead;
                float size = Mathf.Min(LargestBolt, 0.3f + 0.03f * projectile.Damage);
                _bolts[i].transform.position = new Vector3(at.x, at.y + _boltHeight, at.z);
                _bolts[i].transform.localScale = Vector3.one * size;
                _bolts[i].enabled = !projectile.FromPlayer;
                _arrows[i].enabled = projectile.FromPlayer;
                _arrows[i].flipX = projectile.Velocity.x < 0f;
                _arrows[i].transform.localScale = Vector3.one * (ArrowScale / size);
                _blobs[i].transform.position = new Vector3(at.x, 0.03f, at.z);
                _blobs[i].transform.localScale = projectile.FromPlayer
                    ? new Vector3(_arrow.bounds.size.x * ArrowScale, 0.02f, ArrowShadowWidth)
                    : new Vector3(size * 1.2f, 0.02f, size * 1.2f);
            }
        }

        private MeshRenderer CreateBall(string name, Color color)
        {
            MeshRenderer ball = PlainShape.Create(PrimitiveType.Sphere, name, transform);
            ball.Tint(color);
            ball.gameObject.SetActive(false);
            return ball;
        }
    }
}
