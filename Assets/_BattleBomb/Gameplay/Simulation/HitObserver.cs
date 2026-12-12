using UnityEngine;

namespace BattleBomb.Gameplay.Simulation
{
    /// <summary>
    /// A display that answers every landed hit. While enabled it listens to <see cref="SimulationDriver.HitLanded"/>;
    /// it observes and never writes gameplay state.
    /// </summary>
    public abstract class HitObserver : MonoBehaviour
    {
        [Tooltip("Driver whose hits are observed. Leave empty to find the one in the scene.")]
        [SerializeField] protected SimulationDriver _driver;

        protected virtual void OnEnable()
        {
            _driver = SimulationDriver.Find(_driver);
            if (_driver != null)
            {
                _driver.HitLanded += OnHit;
            }
        }

        protected virtual void OnDisable()
        {
            if (_driver != null)
            {
                _driver.HitLanded -= OnHit;
            }
        }

        protected abstract void OnHit(HitEvent hit);
    }
}
