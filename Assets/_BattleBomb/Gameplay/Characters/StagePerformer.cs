using System;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Movement;
using UnityEngine;

namespace BattleBomb.Gameplay.Characters
{
    /// <summary>Somebody or something that performs a stage's beats, moved by its cues alone, which are the same on the host and the guest.
    /// Neither a body nor a target: nothing can hit it, push it or aim at it.</summary>
    [DisallowMultipleComponent]
    public sealed class StagePerformer : MonoBehaviour
    {
        private Vector3 _from;
        private Vector3 _to;
        private int _runSteps;
        private int _stepsRun;
        private int _quakeSteps;
        private float _sizeFrom;
        private float _sizeTo;
        private int _stepsGrown = EnemyBrain.GrowSteps;

        public Vector3 PreviousPosition { get; private set; }

        public Vector3 Position { get; private set; }

        public Facing Facing { get; private set; } = Facing.Left;

        public int Pose { get; private set; }

        /// <summary>How big it stands, 1 being as drawn.</summary>
        public float Size { get; private set; } = 1f;

        /// <summary>The camera keeps it in the picture with the players.</summary>
        public bool IsWatched { get; private set; }

        /// <summary>The ground shakes with whatever it is doing.</summary>
        public bool IsQuaking => _quakeSteps > 0;

        /// <summary>It has yet to get where it is running.</summary>
        internal bool IsRunning => _stepsRun < _runSteps;

        /// <summary>Raised as it shoots, with where the shot lands.</summary>
        public event Action<Vector3> Shot;

        internal void Take(in BeatCue cue)
        {
            switch (cue.Kind)
            {
                case BeatCueKind.Appear:
                    PreviousPosition = Position = cue.Place;
                    Size = cue.Value / 100f;
                    break;
                case BeatCueKind.Pose:
                    Pose = cue.Value;
                    break;
                case BeatCueKind.Run:
                    (_from, _to, _runSteps, _stepsRun) = (Position, cue.Place, cue.Value, 0);
                    Face(_to.x - _from.x);
                    break;
                case BeatCueKind.Grow:
                    (_sizeFrom, _sizeTo, _stepsGrown) = (Size, cue.Value / 100f, 0);
                    break;
                case BeatCueKind.Face:
                    Face(cue.Value);
                    break;
                case BeatCueKind.Watch:
                    IsWatched = cue.Value > 0;
                    break;
                case BeatCueKind.Quake:
                    _quakeSteps = cue.Value;
                    break;
                case BeatCueKind.Shoot:
                    Face(cue.Value);
                    Shot?.Invoke(cue.Place);
                    break;
            }
        }

        internal void Step()
        {
            PreviousPosition = Position;
            _quakeSteps -= IsQuaking ? 1 : 0;
            if (IsRunning)
            {
                Position = Vector3.Lerp(_from, _to, (float)++_stepsRun / _runSteps);
            }

            if (_stepsGrown < EnemyBrain.GrowSteps)
            {
                Size = Mathf.Lerp(_sizeFrom, _sizeTo, (float)++_stepsGrown / EnemyBrain.GrowSteps);
            }
        }

        private void Face(float toward) =>
            Facing = toward == 0f ? Facing : toward < 0f ? Facing.Left : Facing.Right;
    }
}
