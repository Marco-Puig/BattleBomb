using System.Collections.Generic;
using BattleBomb.Core.Feel;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using UnityEngine;

namespace BattleBomb.Presentation.World
{
    /// <summary>
    /// Squashes the chest and lets it spring back taller than it is whenever a player opens or
    /// closes it, and flips its lid up from the hinge while anyone has it open. Watches
    /// <c>ScreenChanged</c>; never writes gameplay state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ChestPop : MonoBehaviour
    {
        [Tooltip("Driver whose screens are observed. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        [Tooltip("Height the chest drops to the moment it pops, as a fraction of its own.")]
        [SerializeField] private float _squash = 0.85f;

        [Tooltip("Upward speed the pop springs back with: about 5 rises to 1.12 before settling.")]
        [SerializeField] private float _kick = 5f;

        [SerializeField] private float _stiffness = 420f;
        [SerializeField] private float _damping = 13f;

        [Tooltip("The hinge the open lid flips up from.")]
        [SerializeField] private Transform _hinge;

        [Tooltip("The open lid, drawn while anyone has the chest open.")]
        [SerializeField] private Renderer _openLid;

        [Tooltip("The closed lid, drawn while nobody has the chest open.")]
        [SerializeField] private Renderer _closedLid;

        [Tooltip("Height the open lid flips up from, as a fraction of its own: 1 swaps it in without the flip.")]
        [SerializeField] private float _lidFrom = 0.2f;

        [Tooltip("Upward speed of the flip: about 4 overshoots to 1.11 and settles in under a third of a second.")]
        [SerializeField] private float _lidKick = 4f;

        [SerializeField] private float _lidStiffness = 550f;
        [SerializeField] private float _lidDamping = 24f;

        private readonly HashSet<int> _openFor = new HashSet<int>();
        private WorldInteractable _chest;
        private Spring _height = Spring.At(1f);
        private Spring _lid = Spring.At(1f);
        private Vector3 _rest;

        private void OnEnable()
        {
            if (_driver == null)
            {
                _driver = FindAnyObjectByType<SimulationDriver>();
            }

            _chest = GetComponentInParent<WorldInteractable>();
            _rest = transform.localScale;
            if (_driver != null)
            {
                _driver.ScreenChanged += OnScreenChanged;
            }
        }

        private void OnDisable()
        {
            if (_driver != null)
            {
                _driver.ScreenChanged -= OnScreenChanged;
            }

            _openFor.Clear();
            _height = Spring.At(1f);
            transform.localScale = _rest;
            ShowLid(false);
        }

        private void OnScreenChanged(int player, InteractionKind kind, bool open)
        {
            if (kind != InteractionKind.Chest)
            {
                return;
            }

            if (open)
            {
                if (_driver.TryGetOpenInteractable(player, out WorldInteractable source) && source == _chest)
                {
                    _openFor.Add(player);
                    Pop();
                    ShowLid(true);
                }
            }
            else if (_openFor.Remove(player))
            {
                Pop();
                if (_openFor.Count == 0)
                {
                    ShowLid(false);
                }
            }
        }

        private void Pop() => _height = new Spring(_squash, _kick);

        private void ShowLid(bool open)
        {
            if (_hinge == null || _openLid == null || _closedLid == null || _openLid.enabled == open)
            {
                return;
            }

            _openLid.enabled = open;
            _closedLid.enabled = !open;
            _lid = open ? new Spring(_lidFrom, _lidKick) : Spring.At(1f);
            _hinge.localScale = new Vector3(1f, _lid.Value, 1f);
        }

        private void LateUpdate()
        {
            _height = _height.Step(1f, _stiffness, _damping, Time.deltaTime);
            float y = Mathf.Max(0.05f, _height.Value);
            transform.localScale = new Vector3(_rest.x / Mathf.Sqrt(y), _rest.y * y, _rest.z);

            if (_hinge != null && _openLid != null && _openLid.enabled)
            {
                _lid = _lid.Step(1f, _lidStiffness, _lidDamping, Time.deltaTime);
                _hinge.localScale = new Vector3(1f, Mathf.Max(0.05f, _lid.Value), 1f);
            }
        }
    }
}
