using System;
using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Feel;
using BattleBomb.Core.Saves;
using BattleBomb.Gameplay.Data;
using UnityEngine;
using UnityEngine.Audio;

namespace BattleBomb.Gameplay.Session
{
    /// <summary>
    /// Plays every sound on this PC, and is what hears them, so it outlives the scenes. Whoever watches the game asks for
    /// one by name; at the end of the frame the loudest asked for are played, as many as each slot has room for.
    /// </summary>
    public sealed class SoundBoard : MonoBehaviour
    {
        private const float CrossfadeSeconds = 1.5f;

        private static readonly SoundBus[] Buses = (SoundBus[])Enum.GetValues(typeof(SoundBus));
        private static SoundBoard _board;

        private readonly Dictionary<SoundId, SoundSlot> _slots = new Dictionary<SoundId, SoundSlot>();
        private readonly List<Request> _asked = new List<Request>();
        private readonly List<Voice> _voices = new List<Voice>();
        private readonly List<Voice> _same = new List<Voice>();
        private readonly List<float> _loudness = new List<float>();
        private readonly Track[] _tracks = new Track[2];
        private readonly int[] _shown = { -1, -1, -1 };
        private AudioMixerGroup[] _groups;
        private AudioMixer _mixer;
        private GameSession _session;
        private Camera _view;
        private int _track;

        private struct Request
        {
            public SoundSlot Slot;
            public float Loudness;
            public float Pan;
            public float Pitch;
        }

        private sealed class Voice
        {
            public AudioSource Source;
            public SoundId Id;
            public float Loudness;
        }

        private struct Track
        {
            public AudioSource Source;
            public float Loudness;
        }

        /// <summary>Raised for every sound asked for, whether or not there is anything to play.</summary>
        public static event Action<SoundId> Asked;

        /// <summary>The music asked for last.</summary>
        public static SoundId Music { get; private set; }

        /// <summary>A sound of no place: a menu's, or one about the whole game.</summary>
        public static void Play(SoundId id, float pitch = 1f) => Board()?.Ask(id, 0f, pitch);

        public static void PlayAt(SoundId id, Vector3 at, float pitch = 1f)
        {
            SoundBoard board = Board();
            if (board != null)
            {
                board.Ask(id, board.Across(at), pitch);
            }
        }

        /// <summary>Fades over to this. One with nothing to play fades to silence.</summary>
        public static void PlayMusic(SoundId id)
        {
            SoundBoard board = Board();
            if (board == null || id == Music)
            {
                return;
            }

            Music = id;
            board._track = 1 - board._track;
            ref Track next = ref board._tracks[board._track];
            next.Loudness = 0f;
            next.Source.Stop();
            if (board._slots.TryGetValue(id, out SoundSlot slot) && slot.Plays != null)
            {
                next.Loudness = slot.Volume;
                next.Source.volume = 0f;
                next.Source.resource = slot.Plays;
                next.Source.Play();
            }
        }

        private static SoundBoard Board()
        {
            if (_board == null && Application.isPlaying)
            {
                Music = SoundId.None;
                var home = new GameObject("Sound Board", typeof(AudioListener));
                DontDestroyOnLoad(home);
                _board = home.AddComponent<SoundBoard>();
            }

            return _board;
        }

        private void Awake()
        {
            var library = Resources.Load<SoundLibrary>(nameof(SoundLibrary));
            _mixer = library.Mixer;
            _groups = Array.ConvertAll(Buses, library.GroupOf);
            foreach (SoundSlot slot in library.Slots)
            {
                _slots[slot.Id] = slot;
            }

            for (int i = 0; i < _tracks.Length; i++)
            {
                _tracks[i].Source = NewSource(SoundBus.Music);
                _tracks[i].Source.loop = true;
                _tracks[i].Source.priority = 0;
            }
        }

        private AudioSource NewSource(SoundBus bus)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = _groups[(int)bus];
            return source;
        }

        private void Ask(SoundId id, float across, float pitch)
        {
            if (id == SoundId.None)
            {
                return;
            }

            Asked?.Invoke(id);
            if (_slots.TryGetValue(id, out SoundSlot slot) && slot.Plays != null)
            {
                _asked.Add(new Request
                {
                    Slot = slot, Loudness = slot.Volume * SoundMix.LoudnessAt(across), Pan = SoundMix.PanAt(across), Pitch = pitch,
                });
            }
        }

        private float Across(Vector3 at)
        {
            _view = _view != null ? _view : Camera.main;
            return _view != null ? _view.WorldToViewportPoint(at).x * 2f - 1f : 0f;
        }

        private void LateUpdate()
        {
            TurnTheVolumes();
            _asked.Sort((one, other) => other.Loudness.CompareTo(one.Loudness));
            foreach (Request request in _asked)
            {
                Sound(request);
            }

            _asked.Clear();
            for (int i = 0; i < _tracks.Length; i++)
            {
                float goal = i == _track ? _tracks[i].Loudness : 0f;
                float step = _tracks[i].Loudness * Time.unscaledDeltaTime / CrossfadeSeconds;
                _tracks[i].Source.volume = Mathf.MoveTowards(_tracks[i].Source.volume, goal, step);
                if (i != _track && _tracks[i].Source.volume <= 0f && _tracks[i].Source.isPlaying)
                {
                    _tracks[i].Source.Stop();
                }
            }
        }

        private void Sound(in Request request)
        {
            SoundId id = request.Slot.Id;
            _same.Clear();
            _same.AddRange(_voices.Where(voice => voice.Id == id && voice.Source.isPlaying));
            _loudness.Clear();
            _loudness.AddRange(_same.Select(voice => voice.Loudness));
            int room = request.Loudness > 0f ? SoundMix.RoomFor(request.Loudness, _loudness, request.Slot.Most) : -1;
            if (room < 0)
            {
                return;
            }

            Voice taken = room < _same.Count ? _same[room] : _voices.Find(voice => !voice.Source.isPlaying);
            if (taken == null)
            {
                taken = new Voice { Source = NewSource(request.Slot.Bus) };
                _voices.Add(taken);
            }

            taken.Id = id;
            taken.Loudness = request.Loudness;
            taken.Source.outputAudioMixerGroup = _groups[(int)request.Slot.Bus];
            taken.Source.resource = request.Slot.Plays;
            taken.Source.volume = request.Loudness;
            taken.Source.panStereo = request.Pan;
            taken.Source.pitch = request.Pitch;
            taken.Source.Play();
        }

        /// <summary>Here and not where a setting changes: a mixer takes no volume before its first frame.</summary>
        private void TurnTheVolumes()
        {
            _session = _session != null ? _session : GameSession.Find();
            LocalSettings settings = GameSession.SettingsOf(_session);
            for (int i = 0; i < Buses.Length; i++)
            {
                int now = settings.VolumeOf(Buses[i]);
                if (now != _shown[i] && _mixer.SetFloat(Buses[i].ToString(), SoundMix.Decibels(now)))
                {
                    _shown[i] = now;
                }
            }
        }
    }
}
