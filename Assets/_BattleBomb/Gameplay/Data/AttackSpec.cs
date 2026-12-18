using System;
using BattleBomb.Core.Combat;
using UnityEngine;

namespace BattleBomb.Gameplay.Data
{
    /// <summary>
    /// One attack's authored frame data (§5 pattern): serialized fields in, a plain
    /// <see cref="AttackTuning"/> out. Defaults mirror the default kit's first Light.
    /// </summary>
    [Serializable]
    public sealed class AttackSpec
    {
        [SerializeField] private int _startupSteps = 5;
        [SerializeField] private int _activeSteps = 4;
        [SerializeField] private int _recoverySteps = 8;
        [SerializeField] private float _damage = 5f;
        [SerializeField] private float _reachX = 1.6f;
        [SerializeField] private float _depthTolerance = 1f;
        [SerializeField] private float _lungeDistance = 1.2f;
        [SerializeField] private int _maxTargets = 2;
        [SerializeField] private float _knockbackSpeed = 5f;
        [SerializeField] private float _launchSpeed;
        [SerializeField] private int _hitstopSteps = 2;
        [SerializeField] private float _moveSpeedScale = 1f;

        [Tooltip("The slam pattern: startup holds until landing and the hit is radial at the landing point.")]
        [SerializeField] private bool _resolvesOnLanding;

        [Tooltip("Steps of stun the hit inflicts (D46 — Earth's wall). 0 for attacks that merely hit.")]
        [SerializeField] private int _stunSteps;

        [Tooltip("How far above the attacker's feet the hit reaches. A jump peaks at 1.7, so a blow meant to be jumped stays well under that (D17).")]
        [SerializeField] private float _reachUp = HitResolver.VerticalTolerance;

        public static AttackSpec From(in AttackTuning tuning)
        {
            AttackSpec spec = new AttackSpec
            {
                _startupSteps = tuning.StartupSteps,
                _activeSteps = tuning.ActiveSteps,
                _recoverySteps = tuning.RecoverySteps,
                _damage = tuning.Damage,
                _reachX = tuning.ReachX,
                _depthTolerance = tuning.DepthTolerance,
                _lungeDistance = tuning.LungeDistance,
                _maxTargets = tuning.MaxTargets,
                _knockbackSpeed = tuning.KnockbackSpeed,
                _launchSpeed = tuning.LaunchSpeed,
                _hitstopSteps = tuning.HitstopSteps,
                _moveSpeedScale = tuning.MoveSpeedScale,
                _resolvesOnLanding = tuning.ResolvesOnLanding,
                _stunSteps = tuning.StunSteps,
                _reachUp = tuning.ReachUp,
            };
            return spec;
        }

        public AttackTuning ToRuntime() => new AttackTuning(
            _startupSteps,
            _activeSteps,
            _recoverySteps,
            _damage,
            _reachX,
            _depthTolerance,
            _lungeDistance,
            _maxTargets,
            _knockbackSpeed,
            _launchSpeed,
            _hitstopSteps,
            _moveSpeedScale,
            _resolvesOnLanding,
            stunSteps: _stunSteps,
            reachUp: _reachUp);
    }
}
