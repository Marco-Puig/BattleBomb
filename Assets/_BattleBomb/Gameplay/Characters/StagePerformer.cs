using System;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Movement;
using UnityEngine;

namespace BattleBomb.Gameplay.Characters
{
    /// <summary>Somebody who performs a stage's beats, moved by its cues alone, which are the same on the host and the guest.
    /// Neither a body nor a target: nothing can hit it, push it or aim at it.</summary>
    [DisallowMultipleComponent]
    public sealed class StagePerformer : MonoBehaviour
    {
        private Vector3 _from;
        private Vector3 _to;
        private int _runSteps;
        private int _stepsRun;

        public Vector3 PreviousPosition { get; private set; }

        public Vector3 Position { get; private set; }

        public Facing Facing { get; private set; } = Facing.Left;

        public int Pose { get; private set; }

        /// <summary>Raised as it shoots, with where the shot lands.</summary>
        public event Action<Vector3> Shot;

        internal void Take(in BeatCue cue)
        {
            switch (cue.Kind)
            {
                case BeatCueKind.Appear:
                    PreviousPosition = Position = cue.Place;
                    break;
                case BeatCueKind.Pose:
                    Pose = cue.Value;
                    break;
                case BeatCueKind.Run:
                    (_from, _to, _runSteps, _stepsRun) = (Position, cue.Place, cue.Value, 0);
                    Face(_to.x - _from.x);
                    break;
                case BeatCueKind.Face:
                    Face(cue.Value);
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
            if (_stepsRun < _runSteps)
            {
                Position = Vector3.Lerp(_from, _to, (float)++_stepsRun / _runSteps);
            }
        }

        private void Face(float toward) =>
            Facing = toward == 0f ? Facing : toward < 0f ? Facing.Left : Facing.Right;
    }
}
