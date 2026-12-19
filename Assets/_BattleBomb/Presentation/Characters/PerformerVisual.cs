using BattleBomb.Core.Movement;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.Presentation.Characters
{
    /// <summary>Draws one who performs a stage's beats: turned its way, its arm at its pose's angle, and a line to where each shot
    /// lands. Reads and never writes (§3).</summary>
    [DisallowMultipleComponent]
    public sealed class PerformerVisual : MonoBehaviour
    {
        [SerializeField] private StagePerformer _performer;
        [SerializeField] private Transform _arm;

        [Tooltip("Where the arm is in each pose, in degrees.")]
        [SerializeField] private float[] _armAngles = { 0f };

        [Tooltip("Two points in the world: its own place, and where the shot lands.")]
        [SerializeField] private LineRenderer _shot;

        [SerializeField] private float _shotSeconds = 0.15f;

        private SimulationDriver _driver;
        private float _shotLeft;

        private void OnEnable()
        {
            _driver = SimulationDriver.Find(null);
            _performer.Shot += OnShot;
        }

        private void OnDisable() => _performer.Shot -= OnShot;

        private void OnShot(Vector3 at)
        {
            _shotLeft = _shotSeconds;
            _shot.SetPosition(1, at);
        }

        private void LateUpdate()
        {
            transform.SetPositionAndRotation(
                Vector3.Lerp(_performer.PreviousPosition, _performer.Position, _driver.Alpha),
                Quaternion.Euler(0f, _performer.Facing == Facing.Right ? 0f : 180f, 0f));
            _arm.localRotation = Quaternion.Euler(0f, 0f, _armAngles[Mathf.Clamp(_performer.Pose, 0, _armAngles.Length - 1)]);
            _shot.enabled = _shotLeft > 0f;
            _shot.SetPosition(0, _shot.transform.position);
            _shotLeft -= Time.deltaTime;
        }
    }
}
