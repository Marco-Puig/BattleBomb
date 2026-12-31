using System;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.Gameplay.World
{
    /// <summary>What walking up to a thing and pressing Light opens (D42/D43).</summary>
    public enum InteractionKind
    {
        /// <summary>The chest: inventory access made physical. Every checkpoint room has one.</summary>
        Chest = 0,

        /// <summary>The shopkeeper: buys anything, sells potions and a small rolled rack.</summary>
        Shopkeeper = 1,

        /// <summary>What each knight kept at a prestige, waiting for its level (D24).</summary>
        KeptChest = 2,

        /// <summary>Somebody with nothing to open: each press is another line.</summary>
        Talk = 3,
    }

    /// <summary>
    /// A thing in the world a player can open (D42). Registers with the driver so contextual
    /// Light can find it the same way it finds a downed partner or a drop — the interaction is
    /// simulation state, never a trigger volume firing on a Unity callback.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldInteractable : MonoBehaviour
    {
        [Tooltip("What this opens when a player presses Light beside it.")]
        [SerializeField] private InteractionKind _kind = InteractionKind.Chest;

        [Tooltip("Planar reach, in world units — a little more generous than a loot grab.")]
        [SerializeField] private float _radius = 1.4f;

        [Tooltip("What is said to knights who walk up, one line of the file at a time. Empty for a thing that does not talk.")]
        [SerializeField] private TextAsset _lines;

        [Tooltip("Driver this registers with. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        public InteractionKind Kind => _kind;

        public float Radius => Mathf.Max(0.1f, _radius);

        /// <summary>What is being said to the knights in reach, or null.</summary>
        public string Says { get; private set; }

        /// <summary>The place of <see cref="Says"/> in the file, which is what crosses the wire.</summary>
        internal int Line { get; private set; }

        internal bool Talks => _lines != null;

        private bool _isHeard;

        public Vector3 Position => transform.position;

        private void OnEnable()
        {
            _driver = SimulationDriver.Find(_driver);

            if (_driver != null)
            {
                _driver.RegisterInteractable(this);
                if (Talks)
                {
                    _driver.Stepped += OnStepped;
                }
            }
        }

        private void OnDisable()
        {
            if (_driver != null)
            {
                _driver.UnregisterInteractable(this);
                _driver.Stepped -= OnStepped;
            }
        }

        /// <summary>A line lasts until the last knight leaves. A shopkeeper has one for the first to walk up, and who is there to talk waits to
        /// be asked. A guest's lines are the host's.</summary>
        private void OnStepped(int frame)
        {
            bool wasHeard = _isHeard;
            _isHeard = false;

            // A guest draws the knights a hair off where the host has them, and a line dropped at the edge would not come again.
            float reach = Radius + (_driver.IsReplica ? 0.5f : 0f);
            foreach (CharacterActor knight in _driver.Characters.Ordered)
            {
                Vector3 to = knight.Position - Position;
                to.y = 0f;
                _isHeard |= to.sqrMagnitude <= reach * reach;
            }

            if (!_isHeard)
            {
                Says = null;
            }
            else if (!wasHeard && !_driver.IsReplica && Kind != InteractionKind.Talk)
            {
                SayNext();
            }
        }

        internal void Hush() => Says = null;

        internal void SayNext() => Say(GameSession.NextLine(Lines().Length));

        internal void Say(int line)
        {
            string[] lines = Lines();
            Line = line;
            Says = lines[line % lines.Length];
            _driver.RaiseSpoke(this);
        }

        private string[] Lines() => _lines.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
    }
}
