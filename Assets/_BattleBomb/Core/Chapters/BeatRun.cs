using System;
using UnityEngine;

namespace BattleBomb.Core.Chapters
{
    /// <summary>What the one who performs a stage's beats can be told to do. On the wire and in assets: never renumber, only add.</summary>
    public enum BeatCueKind : byte
    {
        Appear = 1,
        Face = 2,
        Pose = 3,
        Shoot = 4,
        Run = 5,
        Leave = 6,
    }

    /// <summary>One thing the performer does, so many steps into its beat.</summary>
    [Serializable]
    public struct BeatCue
    {
        public BeatCueKind Kind;
        public int AtStep;

        [Tooltip("Appear, Run: the name of a spot in the stage's scene.")]
        public string Spot;

        [Tooltip("Face: -1 left, 1 right. Pose: which one. Shoot: 1 turns to its target, 0 does not look. Run: how many steps it takes.")]
        public int Value;

        /// <summary>Where the spot is, or where the shot landed: found by the host as the cue fires.</summary>
        [NonSerialized] public Vector3 Place;
    }

    /// <summary>A short list of cues and what starts it.</summary>
    [Serializable]
    public struct BeatSpec
    {
        [Tooltip("Starts this many steps into the arena.")]
        public int AfterSteps;

        [Tooltip("Above 0: starts when a living player is this near the performer instead.")]
        public float WithinDistance;

        [Tooltip("In the order they happen.")]
        public BeatCue[] Cues;
    }

    /// <summary>One arena's beats while the players are in it, each started once and in order. One that is due cuts the beat
    /// before it short.</summary>
    public sealed class BeatRun
    {
        private readonly BeatSpec[] _beats;
        private int _beat = -1;
        private int _cue;
        private int _steps;
        private int _stepsInBeat;

        public BeatRun(BeatSpec[] beats) => _beats = beats;

        /// <summary>One simulation step, with how far the nearest living player is from the performer.</summary>
        public void Step(float nearestPlayer)
        {
            _steps++;
            _stepsInBeat++;
            if (_beat + 1 < _beats.Length && IsDue(_beats[_beat + 1], nearestPlayer))
            {
                _beat++;
                _cue = 0;
                _stepsInBeat = 0;
            }
        }

        /// <summary>The next cue that is due by now. Call until it says no, after every <see cref="Step"/>.</summary>
        public bool TryNextCue(out BeatCue cue)
        {
            BeatCue[] cues = _beat < 0 ? Array.Empty<BeatCue>() : _beats[_beat].Cues;
            bool isDue = _cue < cues.Length && cues[_cue].AtStep <= _stepsInBeat;
            cue = isDue ? cues[_cue++] : default;
            return isDue;
        }

        private bool IsDue(in BeatSpec beat, float nearestPlayer) =>
            beat.WithinDistance > 0f ? _beat >= 0 && nearestPlayer <= beat.WithinDistance : _steps >= beat.AfterSteps;
    }
}
