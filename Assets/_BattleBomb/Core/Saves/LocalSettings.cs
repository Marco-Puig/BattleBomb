using System;
using BattleBomb.Core.Feel;
using BattleBomb.Core.Loot;
using BattleBomb.Core.Players;
using UnityEngine;

namespace BattleBomb.Core.Saves
{
    /// <summary>
    /// What belongs to this machine and not to a save: how loud, how big the damage numbers are, how it draws, the
    /// fight buttons, and which of the shopkeeper's lines have been said. Kept in a file of its own beside the saves.
    /// </summary>
    [Serializable]
    public sealed class LocalSettings
    {
        public const string FileName = "settings";
        public static readonly string[] DamageNumberSizes = { "Off", "Small", "Medium", "Large" };

        public static readonly string[] ScreenShakes = { "Off", "Half", "Full" };

        private const int VolumeStep = 10;
        private static readonly int[] FrameCaps = { 0, 30, 60, 120, 144, 240 };

        [SerializeField] private int _volume = 80;
        [SerializeField] private int _musicVolume = 100;
        [SerializeField] private int _effectsVolume = 100;
        [SerializeField] private int _menusVolume = 100;
        [SerializeField] private int _damageNumbers = 2;
        [SerializeField] private bool _isWindow;
        [SerializeField] private int _width;
        [SerializeField] private int _height;
        [SerializeField] private bool _isVSync = true;
        [SerializeField] private int _frameCap;
        [SerializeField] private int _screenShake = 2;
        [SerializeField] private bool _isTextNormal;
        [SerializeField] private ButtonChoices _buttons = new ButtonChoices();
        [SerializeField] private uint _lineSeed;
        [SerializeField] private int _linesSaid;

        /// <summary>Of everything, 0 to 100.</summary>
        public int Volume => Mathf.Clamp(_volume, 0, 100);

        /// <summary>Of one kind of sound beside the others, 0 to 100.</summary>
        public int VolumeOf(SoundBus bus) => Mathf.Clamp(VolumeIn(bus), 0, 100);

        /// <summary>A place in <see cref="DamageNumberSizes"/>.</summary>
        public int DamageNumbers => Mathf.Clamp(_damageNumbers, 0, DamageNumberSizes.Length - 1);

        public DisplayChoice Display => new DisplayChoice(_isWindow, _width, _height);

        public bool IsVSync => _isVSync;

        /// <summary>The most frames a second, or 0 for as many as it can.</summary>
        public int FrameCap => Mathf.Max(0, _frameCap);

        /// <summary>A place in <see cref="ScreenShakes"/>.</summary>
        public int ScreenShake => Mathf.Clamp(_screenShake, 0, ScreenShakes.Length - 1);

        /// <summary>How much of a shake is drawn, 0 to 1.</summary>
        public float ShakeShare => ScreenShake / (ScreenShakes.Length - 1f);

        public bool IsTextLarge => !_isTextNormal;

        public ButtonChoices Buttons => _buttons;

        public void KeepDisplay(DisplayChoice choice) => (_isWindow, _width, _height) = (choice.IsWindow, choice.Width, choice.Height);

        public void SwitchVSync() => _isVSync = !_isVSync;

        public void SwitchTextSize() => _isTextNormal = !_isTextNormal;

        public void StepFrameCap(int by) =>
            _frameCap = FrameCaps[(Math.Max(0, Array.IndexOf(FrameCaps, _frameCap)) + by + FrameCaps.Length) % FrameCaps.Length];

        public void StepScreenShake(int by) => _screenShake = (ScreenShake + by + ScreenShakes.Length) % ScreenShakes.Length;

        public void StepVolume(int by) => _volume = Stepped(Volume, by);

        public void StepVolume(SoundBus bus, int by) => VolumeIn(bus) = Stepped(VolumeOf(bus), by);

        private static int Stepped(int volume, int by) => Mathf.Clamp(volume + by * VolumeStep, 0, 100);

        private ref int VolumeIn(SoundBus bus)
        {
            switch (bus)
            {
                case SoundBus.Music:
                    return ref _musicVolume;
                case SoundBus.Effects:
                    return ref _effectsVolume;
                default:
                    return ref _menusVolume;
            }
        }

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
                settings._buttons.Mend();
            }
            catch (ArgumentException)
            {
                return new LocalSettings();
            }

            return settings;
        }
    }
}
