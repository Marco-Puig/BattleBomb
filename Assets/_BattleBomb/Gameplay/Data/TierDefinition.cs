using BattleBomb.Core.Chapters;
using UnityEngine;

namespace BattleBomb.Gameplay.Data
{
    /// <summary>One difficulty row (D50), authored. The player sees the name only.</summary>
    [CreateAssetMenu(menuName = "BattleBomb/Tier Definition", fileName = "Tier")]
    public sealed class TierDefinition : ScriptableObject
    {
        [SerializeField] private string _displayName = "Normal";
        [SerializeField] private float _healthMultiplier = 1f;
        [SerializeField] private float _damageMultiplier = 1f;
        [SerializeField] private int _levelBump;
        [SerializeField] private float _lootMultiplier = 1f;
        [SerializeField] private float _xpMultiplier = 1f;

        [Tooltip("A group that would wait for the one before it to fall arrives with it instead, unless either is already two.")]
        [SerializeField] private bool _groupsTogether;

        [Tooltip("One of every group comes a size bigger.")]
        [SerializeField] private bool _oneBigger;

        [Tooltip("Its enemies also use the attacks marked as learned.")]
        [SerializeField] private bool _knowsMore;

        [Tooltip("How often the boss's own piece is Mythical, from 0 to 1. On trial: 0 everywhere until Michael chooses it.")]
        [SerializeField] private float _signatureLuck;

        public string DisplayName => _displayName;

        public TierSpec ToRuntime() =>
            new TierSpec(_displayName, _healthMultiplier, _damageMultiplier, _levelBump, _lootMultiplier, _xpMultiplier,
                _groupsTogether, _oneBigger, _knowsMore, signatureLuck: _signatureLuck);

        public static TierSpec[] ToRuntime(TierDefinition[] definitions)
        {
            if (definitions == null || definitions.Length == 0)
            {
                return TierSpec.Defaults;
            }

            var specs = new TierSpec[definitions.Length];
            for (int i = 0; i < definitions.Length; i++)
            {
                specs[i] = definitions[i] != null ? definitions[i].ToRuntime() : TierSpec.Defaults[0];
            }

            return specs;
        }
    }
}
