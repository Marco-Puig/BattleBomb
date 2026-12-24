using System;
using System.Collections.Generic;
using BattleBomb.Core.Feel;
using UnityEngine;
using UnityEngine.Audio;

namespace BattleBomb.Gameplay.Data
{
    /// <summary>One sound of the game: what it plays, and how.</summary>
    [Serializable]
    public sealed class SoundSlot
    {
        [SerializeField] private SoundId _id;

        [Tooltip("A clip, or an Audio Random Container of several. Empty: silent. Only a clip can be asked for at another pitch.")]
        [SerializeField] private AudioResource _plays;

        [SerializeField] private SoundBus _bus;
        [SerializeField, Range(0f, 1f)] private float _volume = 1f;

        [Tooltip("The most of it at once. The loudest and nearest are kept.")]
        [SerializeField] private int _most = 3;

        public SoundId Id => _id;
        public AudioResource Plays => _plays;
        public SoundBus Bus => _bus;
        public float Volume => _volume;
        public int Most => _most;
    }

    /// <summary>Every sound in the game. Swapping one is swapping what its slot plays.</summary>
    [CreateAssetMenu(menuName = "BattleBomb/Sound Library", fileName = "SoundLibrary")]
    public sealed class SoundLibrary : ScriptableObject
    {
        [Tooltip("Its groups are named as the buses are, and so are the volumes it exposes.")]
        [SerializeField] private AudioMixer _mixer;

        [SerializeField] private SoundSlot[] _slots = new SoundSlot[0];

        public AudioMixer Mixer => _mixer;

        public IReadOnlyList<SoundSlot> Slots => _slots;

        public AudioMixerGroup GroupOf(SoundBus bus) => _mixer.FindMatchingGroups(bus.ToString())[0];
    }
}
