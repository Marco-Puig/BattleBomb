using BattleBomb.Core.Feel;
using BattleBomb.Core.Movement;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;
using UnityEngine.Playables;

namespace BattleBomb.Presentation.Characters
{
    /// <summary>Draws one who performs a stage's beats: turned its way, at its size, in its pose, and with a line to where each shot
    /// lands. Reads and never writes (rule 2).</summary>
    [DisallowMultipleComponent]
    public sealed class PerformerVisual : MonoBehaviour
    {
        [SerializeField] private StagePerformer _performer;

        [Tooltip("How big it is drawn where a cue says 100%.")]
        [SerializeField] private float _drawnAt = 1f;

        [Tooltip("The timeline of its walk: played over and over by the ground it covers, and at its first frame while it stands. None: it glides.")]
        [SerializeField] private PlayableDirector _moving;

        [Tooltip("How far it gets while that plays once.")]
        [SerializeField] private float _stride = 1.2f;

        [Tooltip("A timeline played once as it stops. It ends as it begins. None: it only stops.")]
        [SerializeField] private PlayableDirector _stopping;

        [Tooltip("What shows in each pose and in no other. None: it has but one.")]
        [SerializeField] private GameObject[] _poses = new GameObject[0];

        [Tooltip("Two points in the world: its own place, and where the shot lands. None: it never shoots.")]
        [SerializeField] private LineRenderer _shot;

        [SerializeField] private float _shotSeconds = 0.15f;

        private SimulationDriver _driver;
        private float _shotLeft;
        private bool _wasQuaking;
        private Vector3 _setOff;
        private float _stoodFor = float.PositiveInfinity;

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
            SoundBoard.PlayAt(SoundId.AlienShot, transform.position);
        }

        private void LateUpdate()
        {
            float size = _performer.Size * _drawnAt;
            Vector3 at = Vector3.Lerp(_performer.PreviousPosition, _performer.Position, _driver.Alpha);
            if (_performer.IsQuaking && !_wasQuaking)
            {
                SoundBoard.PlayAt(SoundId.Quake, at);
            }

            _wasQuaking = _performer.IsQuaking;
            bool moves = _performer.PreviousPosition != _performer.Position;
            _setOff = moves && _stoodFor > 0f ? _performer.PreviousPosition : _setOff;
            _stoodFor = moves ? 0f : _stoodFor + Time.deltaTime;
            Show(_moving, moves ? Mathf.Repeat(Vector3.Distance(_setOff, at) / _stride, 1f) : 0f);
            Show(_stopping, _stopping != null && _stoodFor < _stopping.duration ? _stoodFor / (float)_stopping.duration : 0f);
            transform.position = at;
            transform.localScale = new Vector3(_performer.Facing == Facing.Right ? size : -size, size, size);
            for (int i = 0; i < _poses.Length; i++)
            {
                _poses[i].SetActive(i == _performer.Pose);
            }

            if (_shot == null)
            {
                return;
            }

            _shot.enabled = _shotLeft > 0f;
            _shot.SetPosition(0, _poses[_performer.Pose].transform.TransformPoint(_shot.transform.localPosition));
            _shotLeft -= Time.deltaTime;
        }

        private static void Show(PlayableDirector timeline, float part)
        {
            if (timeline == null || timeline.time == part * timeline.duration)
            {
                return;
            }

            timeline.time = part * timeline.duration;
            timeline.Evaluate();
        }
    }
}
