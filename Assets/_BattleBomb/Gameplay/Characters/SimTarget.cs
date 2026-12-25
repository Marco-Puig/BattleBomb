using BattleBomb.Core.Combat;
using BattleBomb.Core.Movement;
using BattleBomb.Core.Net;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.Gameplay.Characters
{
    /// <summary>
    /// Something a player's attack can find: a training dummy or an enemy. Both are a body that knockback moves, with
    /// health, in the driver's registry. The registry orders by the body's name (D10), and hit resolution skips whatever
    /// is depleted.
    /// </summary>
    public abstract class SimTarget : MonoBehaviour
    {
        [Tooltip("Driver this registers with. Leave empty to find the one in the scene.")]
        [SerializeField] private protected SimulationDriver _driver;

        private protected MotorState _state;
        private protected MotorState _previous;
        private protected Health _health;

        public Vector3 Position => _state.Position;
        public Vector3 PreviousPosition => _previous.Position;
        public Health Health => _health;
        public virtual bool IsDepleted => _health.IsDepleted;

        internal virtual bool CanBeHit => !IsDepleted;

        /// <summary>The elements currently marking it (D40), or null for a body no element marks.</summary>
        public virtual StatusTrack Statuses => null;

        /// <summary>The room it takes up, and how far from its middle an attack finds it.</summary>
        internal virtual float BodyRadius => BodySeparation.PersonalRadius;

        /// <summary>What every damage resolution asks for (D40).</summary>
        internal virtual ElementalDefence Defence => ElementalDefence.None;

        /// <param name="isLight">Some go on winding up through one of the quick blows.</param>
        internal abstract void ApplyHit(in HitResult hit, bool isLight = false);

        /// <summary>A reaction's hold (D41), for a body with something to interrupt.</summary>
        internal virtual void ApplyStun(int steps)
        {
        }

        private protected void TakeHit(in HitResult hit, in MovementTuning tuning)
        {
            _health = _health.Damaged(hit.Damage);
            _state = _state.Knocked(hit.Impulse, tuning, 0);
        }

        /// <summary>The guest's copy, set to what the host simulated. The visual slides from the previous state, so across
        /// a teleport that state is the new one too.</summary>
        private protected void ApplyReplica(in MotorState motor, in Health health)
        {
            _previous = NetProtocol.IsTeleport(_state.Position, motor.Position) ? motor : _state;
            _state = motor;
            _health = health;
            transform.position = _state.Position;
        }

        private void OnEnable()
        {
            _driver = SimulationDriver.Find(_driver);

            if (_driver == null)
            {
                Debug.LogError($"{name}: no SimulationDriver in the scene — it will neither act nor be hit.", this);
                return;
            }

            _driver.Targets.Register(this);
        }

        private void OnDisable()
        {
            if (_driver != null)
            {
                _driver.Targets.Unregister(this);
            }
        }
    }
}
