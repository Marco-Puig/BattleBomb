using System;
using System.Collections.Generic;
using UnityEngine;

namespace BattleBomb.Core.Chapters
{
    /// <summary>What those who perform a stage's beats can be told to do. On the wire and in assets: never renumber, only add.</summary>
    public enum BeatCueKind : byte
    {
        Appear = 1,
        Face = 2,
        Pose = 3,
        Shoot = 4,
        Run = 5,
        Leave = 6,
        Grow = 7,
        Watch = 8,
        Quake = 9,
    }

    /// <summary>One thing one performer does, so many steps into its beat.</summary>
    [Serializable]
    public struct BeatCue
    {
        public BeatCueKind Kind;
        public int AtStep;

        [Tooltip("Whose it is: which of the stage's performers.")]
        public byte Who;

        [Tooltip("Appear, Run: the name of a spot in the stage's scene. Shoot: the spot it hits, or none for the nearest small enemy.")]
        public string Spot;

        [Tooltip("Face: -1 left, 1 right. Pose: which one. Shoot: 1 turns to the enemy it finds, 0 does not look, and at a spot as for Face. Run: how many steps it takes. Appear, Grow: its size, in percent. Watch: 1 keeps it in the picture with the players, 0 lets it go. Quake: how many steps the ground shakes.")]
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

        [Tooltip("Above 0: starts this many steps after the arena's last enemy is beaten instead. In a stage's last arena, nobody leaves until the last cue has played.")]
        public int AfterClear;

        [Tooltip("Above 0: starts when a living player is this near the spot below instead.")]
        public float WithinDistance;

        [Tooltip("The name of a spot in the stage's scene.")]
        public string FromSpot;

        [Tooltip("In the order they happen.")]
        public BeatCue[] Cues;

        /// <summary>What is left of a ride once it is over: it stands where it first ran to, and goes on from there.</summary>
        internal BeatSpec Arrived()
        {
            BeatCue ride = Array.Find(Cues, cue => cue.Kind == BeatCueKind.Run);
            var left = new List<BeatCue>
            {
                new BeatCue { Kind = BeatCueKind.Appear, Who = ride.Who, Spot = ride.Spot, Value = 100 },
                new BeatCue { Kind = BeatCueKind.Face, Who = ride.Who, Value = 1 },
            };
            foreach (BeatCue cue in Cues)
            {
                BeatCue later = cue;
                later.AtStep -= ride.AtStep + ride.Value;
                if (later.AtStep > 0)
                {
                    left.Add(later);
                }
            }

            BeatSpec rest = this;
            rest.Cues = left.ToArray();
            return rest;
        }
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
        private int _stepsSinceClear = -1;

        public BeatRun(BeatSpec[] beats) => _beats = beats;

        /// <summary>The beat that has yet to start, or an empty one after the last.</summary>
        public BeatSpec Next => _beat + 1 < _beats.Length ? _beats[_beat + 1] : default;

        /// <summary>Every cue of every beat has played.</summary>
        public bool IsOver => _beat == _beats.Length - 1 && (_beat < 0 || _cue == _beats[_beat].Cues.Length);

        /// <summary>The arena's last enemy is beaten.</summary>
        internal void Clear() => _stepsSinceClear = 0;

        /// <summary>One simulation step, with how far the nearest living player is from the next beat's spot.</summary>
        public void Step(float nearestPlayer)
        {
            _steps++;
            _stepsInBeat++;
            _stepsSinceClear += _stepsSinceClear < 0 ? 0 : 1;
            if (_beat + 1 < _beats.Length && IsDue(Next, nearestPlayer))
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
            beat.AfterClear > 0 ? _stepsSinceClear >= beat.AfterClear
            : beat.WithinDistance > 0f ? nearestPlayer <= beat.WithinDistance : _steps >= beat.AfterSteps;
    }
}
