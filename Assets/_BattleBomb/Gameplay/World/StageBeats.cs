using System;
using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Chapters;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.Gameplay.World
{
    /// <summary>Plays the runner's beats: finds each cue that is due its spot or its target, and gives it to its performer, who stays
    /// as long as those beats do, or stays behind with the stage. A guest's has no beats of its own and plays the cues its host sends.</summary>
    internal sealed class StageBeats
    {
        private readonly StageRunner _runner;
        private BeatRun _beats;

        internal StageBeats(StageRunner runner) => _runner = runner;

        /// <summary>Raised for every cue a performer takes: the host forwards it to the guest's.</summary>
        internal event Action<BeatCue> CuePlayed;

        /// <summary>One simulation step, with the beats of the arena the players are in, or null where none play.</summary>
        internal void Step(BeatRun beats, SimulationDriver driver)
        {
            if (_runner.Current == null)
            {
                return;
            }

            Dictionary<byte, StagePerformer> cast = _runner.Current.Cast;
            foreach (StagePerformer performer in cast.Values)
            {
                performer.Step();
                _runner.Current.HasPerformed = true;
            }

            if (beats != _beats)
            {
                _beats = beats;
                foreach (byte who in cast.Keys.ToArray())
                {
                    Play(new BeatCue { Kind = BeatCueKind.Leave, Who = who });
                }
            }

            beats?.Step(NearestPlayer(beats.Next, driver.Characters.Ordered));
            while (beats != null && beats.TryNextCue(out BeatCue cue))
            {
                if (!string.IsNullOrEmpty(cue.Spot))
                {
                    cue.Place = _runner.Current.Spot(cue.Spot);
                }
                else if (cue.Kind == BeatCueKind.Shoot && cast.TryGetValue(cue.Who, out StagePerformer shooter))
                {
                    Shoot(ref cue, shooter, driver.Targets.Ordered);
                }

                Play(cue);
            }
        }

        /// <summary>Gives a performer their cue, and brings them in or sees them off with it.</summary>
        internal void Play(in BeatCue cue)
        {
            LoadedStage stage = _runner.Current;
            StagePerformer prefab = stage?.Definition.PerformerAt(cue.Who);
            if (prefab == null)
            {
                return;
            }

            if (!stage.Cast.TryGetValue(cue.Who, out StagePerformer performer))
            {
                if (cue.Kind != BeatCueKind.Appear)
                {
                    return;
                }

                performer = stage.Cast[cue.Who] = stage.Place(prefab.gameObject, cue.Place).GetComponent<StagePerformer>();
            }

            performer.Take(cue);
            CuePlayed?.Invoke(cue);
            if (cue.Kind == BeatCueKind.Leave)
            {
                UnityEngine.Object.Destroy(performer.gameObject);
                stage.Cast.Remove(cue.Who);
                stage.HasPerformed = true;
            }
        }

        /// <summary>Has a performer stand at a place in a pose for as long as this is asked each step, or below 0 not be there at all.</summary>
        internal void Hold(byte who, int pose, Vector3 at)
        {
            bool isOn = _runner.Current.Cast.TryGetValue(who, out StagePerformer performer);
            if (isOn == pose < 0)
            {
                Play(new BeatCue { Kind = isOn ? BeatCueKind.Leave : BeatCueKind.Appear, Who = who, Place = at, Value = 100 });
            }

            if (pose >= 0 && (!isOn || performer.Pose != pose))
            {
                Play(new BeatCue { Kind = BeatCueKind.Pose, Who = who, Value = pose });
            }
        }

        /// <summary>Everyone who stands here takes their place and their pose once more, for a guest who was not there to see it.</summary>
        internal void Recall()
        {
            foreach (KeyValuePair<byte, StagePerformer> one in _runner.Current.Cast.ToArray())
            {
                Play(new BeatCue { Kind = BeatCueKind.Appear, Who = one.Key, Place = one.Value.Position, Value = Mathf.RoundToInt(one.Value.Size * 100f) });
                Play(new BeatCue { Kind = BeatCueKind.Pose, Who = one.Key, Value = one.Value.Pose });
            }
        }

        /// <summary>How far the nearest living player is from the spot a beat waits at, on the ground.</summary>
        private float NearestPlayer(in BeatSpec beat, IReadOnlyList<CharacterActor> players)
        {
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < players.Count; i++)
            {
                if (beat.WithinDistance > 0f && !players[i].Condition.IsDown)
                {
                    nearest = Mathf.Min(nearest, Vector3.ProjectOnPlane(players[i].Position - _runner.Current.Spot(beat.FromSpot), Vector3.up).magnitude);
                }
            }

            return nearest;
        }

        /// <summary>The shot lands at once, in the nearest of the smallest that can grow, or in the air when none can.</summary>
        private void Shoot(ref BeatCue cue, StagePerformer shooter, IReadOnlyList<SimTarget> targets)
        {
            Vector3 from = shooter.Position;
            EnemyActor target = targets.OfType<EnemyActor>().Where(_runner.CanGrow)
                .OrderBy(each => each.Definition.SplitsInto != null).ThenBy(each => Vector3.Distance(each.Position, from)).FirstOrDefault();
            if (target == null)
            {
                cue.Value = 0;
                cue.Place = from + new Vector3((int)shooter.Facing * 6f, 4f, 0f);
                return;
            }

            _runner.Grow(target);
            cue.Value *= target.Position.x < from.x ? -1 : 1;
            cue.Place = target.Position + Vector3.up * (target.Definition.CardHeight * 0.5f);
        }
    }
}
