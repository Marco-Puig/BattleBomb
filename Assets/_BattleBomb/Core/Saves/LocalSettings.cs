using System;
using BattleBomb.Core.Loot;
using UnityEngine;

namespace BattleBomb.Core.Saves
{
    /// <summary>
    /// What belongs to this machine and not to a save: how loud, how big the damage numbers are, and which of the
    /// shopkeeper's lines have been said. Kept in a file of its own beside the saves.
    /// </summary>
    [Serializable]
    public sealed class LocalSettings
    {
        public const string FileName = "settings";
        public static readonly string[] DamageNumberSizes = { "Off", "Small", "Medium", "Large" };

        private const int VolumeStep = 10;

        [SerializeField] private int _volume = 80;
        [SerializeField] private int _damageNumbers = 2;
        [SerializeField] private uint _lineSeed;
        [SerializeField] private int _linesSaid;

        /// <summary>0 to 100.</summary>
        public int Volume => Mathf.Clamp(_volume, 0, 100);

        /// <summary>A place in <see cref="DamageNumberSizes"/>.</summary>
        public int DamageNumbers => Mathf.Clamp(_damageNumbers, 0, DamageNumberSizes.Length - 1);

        public void StepVolume(int by) => _volume = Mathf.Clamp(Volume + by * VolumeStep, 0, 100);

        public void StepDamageNumbers(int by) =>
            _damageNumbers = (DamageNumbers + by + DamageNumberSizes.Length) % DamageNumberSizes.Length;

        /// <summary>The next of <paramref name="count"/> lines, in a shuffled order: none comes back until all have been said.
        /// <paramref name="fresh"/> shuffles the next round.</summary>
        public int NextLine(int count, uint fresh)
        {
            if (_lineSeed == 0u || _linesSaid >= count)
            {
                _lineSeed = Math.Max(1u, fresh);
                _linesSaid = 0;
            }

            var order = new int[count];
            var random = new DeterministicRandom(_lineSeed);
            for (int i = 0; i < count; i++)
            {
                random = random.NextIndex(i + 1, out int at);
                order[i] = order[at];
                order[at] = i;
            }

            return order[_linesSaid++];
        }

        public string ToJson() => JsonUtility.ToJson(this);

        /// <summary>Settings nobody can read are the usual ones again: nothing here is worth stopping for.</summary>
        public static LocalSettings FromJson(string text)
        {
            var settings = new LocalSettings();
            try
            {
                JsonUtility.FromJsonOverwrite(text, settings);
            }
            catch (ArgumentException)
            {
                return new LocalSettings();
            }

            return settings;
        }
    }
}
