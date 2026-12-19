using System;
using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Chapters;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.Gameplay.World
{
    /// <summary>Plays the runner's beats: finds each cue that is due its spot or its target, and gives it to the performer, who stays
    /// as long as those beats do. A guest's has no beats of its own and plays the cues its host sends.</summary>
    internal sealed class StageBeats
    {
        private readonly StageRunner _runner;
        private StagePerformer _performer;
        private BeatRun _beats;

        internal StageBeats(StageRunner runner) => _runner = runner;

        /// <summary>Raised for every cue the performer takes: the host forwards it to the guest's.</summary>
        internal event Action<BeatCue> CuePlayed;

        /// <summary>One simulation step, with the beats of the arena the players are in, or null where none play.</summary>
        internal void Step(BeatRun beats, SimulationDriver driver)
        {
            if (_performer != null)
            {
                _performer.Step();
            }

            if (beats != _beats)
            {
                _beats = beats;
                Play(new BeatCue { Kind = BeatCueKind.Leave });
            }

            beats?.Step(NearestPlayer(driver.Characters.Ordered));
            while (beats != null && beats.TryNextCue(out BeatCue cue))
            {
                if (cue.Kind == BeatCueKind.Appear || cue.Kind == BeatCueKind.Run)
                {
                    cue.Place = _runner.Current.Spot(cue.Spot);
                }
                else if (cue.Kind == BeatCueKind.Shoot && _performer != null)
                {
                    Shoot(ref cue, driver.Targets.Ordered);
                }

                Play(cue);
            }
        }

        /// <summary>Gives the performer a cue, and brings them in or sees them off with it.</summary>
        internal void Play(in BeatCue cue)
        {
            StagePerformer prefab = _runner.Current?.Definition.Performer;
            if (_performer == null && prefab != null && cue.Kind == BeatCueKind.Appear)
            {
                _performer = UnityEngine.Object.Instantiate(prefab, _runner.transform);
            }

            if (_performer == null)
            {
                return;
            }

            _performer.Take(cue);
            CuePlayed?.Invoke(cue);
            if (cue.Kind == BeatCueKind.Leave)
            {
                UnityEngine.Object.Destroy(_performer.gameObject);
                _performer = null;
            }
        }

        /// <summary>How far the nearest living player is from the performer, on the ground.</summary>
        private float NearestPlayer(IReadOnlyList<CharacterActor> players)
        {
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < players.Count; i++)
            {
                if (_performer != null && !players[i].Condition.IsDown)
                {
                    nearest = Mathf.Min(nearest, Vector3.ProjectOnPlane(players[i].Position - _performer.Position, Vector3.up).magnitude);
                }
            }

            return nearest;
        }

        /// <summary>The shot lands at once, in the nearest of the smallest that can grow, or in the air when none can.</summary>
        private void Shoot(ref BeatCue cue, IReadOnlyList<SimTarget> targets)
        {
            Vector3 from = _performer.Position;
            EnemyActor target = targets.OfType<EnemyActor>().Where(_runner.CanGrow)
                .OrderBy(each => each.Definition.SplitsInto != null).ThenBy(each => Vector3.Distance(each.Position, from)).FirstOrDefault();
            if (target == null)
            {
                cue.Value = 0;
                cue.Place = from + new Vector3((int)_performer.Facing * 6f, 4f, 0f);
                return;
            }

            _runner.Grow(target);
            cue.Value *= target.Position.x < from.x ? -1 : 1;
            cue.Place = target.Position + Vector3.up * (target.Definition.CardHeight * 0.5f);
        }
    }
}
