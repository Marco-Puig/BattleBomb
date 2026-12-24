using System.Collections.Generic;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Core.Spatial;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.Gameplay.Net
{
    /// <summary>
    /// A guest's own knight, a round trip ahead of the host (D62). Every local step plays the command just sent. When the host says
    /// where the knight stood after a command, they are put there and every command since is played again; if that is somewhere
    /// else, they slide over. When the host stops answering they stop too, rather than run
    /// on only to be pulled back; until it first answers, the picture has them, as it has everybody else.
    /// </summary>
    internal sealed class LocalPrediction
    {
        /// <summary>One step the host has not answered for. What was judged from the bodies around is kept with it: they have
        /// moved on by the time it is played again.</summary>
        private readonly struct Step
        {
            internal readonly PlayerCommand Command;
            internal readonly bool IsLightTaken;
            internal readonly Vector3 Push;

            internal Step(in PlayerCommand command, bool isLightTaken, Vector3 push)
            {
                Command = command;
                IsLightTaken = isLightTaken;
                Push = push;
            }
        }

        private readonly SimulationDriver _driver;
        private readonly int _playerId;
        private readonly List<Step> _unanswered = new List<Step>(NetProtocol.PredictionMaxAheadSteps + 1);
        private PlayerSnapshot _answer;
        private ArenaBounds _bounds;
        private int _answeredAt = -1;
        private int _answered = -1;
        private bool _isNews;

        internal LocalPrediction(SimulationDriver driver, int playerId)
        {
            _driver = driver;
            _playerId = playerId;
        }

        internal bool IsActive { get; private set; }

        /// <summary>How often an answer moved the knight, and how far the last time.</summary>
        internal int Corrections { get; private set; }

        internal float LastCorrection { get; private set; }

        /// <summary>How many steps this machine has played that the host has not answered: the way there and back.</summary>
        internal int StepsAhead { get; private set; }

        internal void Hear(WorldSnapshot snapshot)
        {
            if (snapshot.HostFrame > _answeredAt && snapshot.TryGetPlayer(_playerId, out PlayerSnapshot own))
            {
                _answeredAt = snapshot.HostFrame;
                _answered = snapshot.AckGuestFrame;
                _answer = own;
                _bounds = snapshot.Bounds;
                _isNews = true;
            }
        }

        internal void Play(in PlayerCommand command, CharacterActor knight, bool isOn)
        {
            int ahead = command.Frame - _answered;
            StepsAhead = _answered >= 0 ? ahead : 0;
            bool wasActive = IsActive;
            IsActive = isOn && knight != null && _answered >= 0 && ahead > 0 && (wasActive || ahead <= NetProtocol.PredictionMaxAheadSteps);
            _unanswered.RemoveAll(step => step.Command.Frame <= _answered);
            if (_unanswered.Count == _unanswered.Capacity)
            {
                _unanswered.RemoveAt(0);
            }

            if (knight != null)
            {
                knight.Settle(IsActive);
            }

            if (!IsActive || ahead > NetProtocol.PredictionMaxAheadSteps)
            {
                _unanswered.Add(new Step(command, false, Vector3.zero));
                return;
            }

            if (_isNews || !wasActive)
            {
                Reconcile(knight, wasActive);
            }

            bool isLightTaken = _driver.IsLightTaken(knight);
            Advance(knight, new Step(command, isLightTaken, Vector3.zero));
            Vector3 push = _driver.CrowdingOn(knight);
            knight.ApplySeparation(push, _bounds);
            _unanswered.Add(new Step(command, isLightTaken, push));
        }

        private void Reconcile(CharacterActor knight, bool counts)
        {
            _isNews = false;
            Vector3 before = knight.Position;
            knight.ApplyReplica(_answer);
            for (int i = 0; i < _unanswered.Count; i++)
            {
                Advance(knight, _unanswered[i]);
            }

            float moved = Vector3.Distance(before, knight.Position);
            if (counts && moved > NetProtocol.CorrectionWorthCounting)
            {
                Corrections++;
                LastCorrection = moved;
            }

            knight.SlideFrom(before);
        }

        private void Advance(CharacterActor knight, in Step step)
        {
            knight.Step(step.Command.Frame, step.Command, _bounds, _driver.StepDuration, -1, step.IsLightTaken, isPrediction: true);
            knight.ApplySeparation(step.Push, _bounds);
        }
    }
}
