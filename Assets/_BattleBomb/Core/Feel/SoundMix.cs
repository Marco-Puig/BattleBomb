using System.Collections.Generic;
using UnityEngine;

namespace BattleBomb.Core.Feel
{
    /// <summary>How loud a sound is, from which side, and whether there is room for it.</summary>
    public static class SoundMix
    {
        private const float MostPan = 0.6f;
        private const float EdgeLoudness = 0.85f;

        /// <summary>The place in <paramref name="playing"/>, the loudnesses of a slot's sounds, that a new one takes: past the end
        /// while there is room, else over the quietest that is quieter than it, else -1.</summary>
        public static int RoomFor(float loudness, IReadOnlyList<float> playing, int most)
        {
            if (playing.Count < most)
            {
                return playing.Count;
            }

            int quietest = -1;
            for (int i = 0; i < playing.Count; i++)
            {
                if (playing[i] < loudness && (quietest < 0 || playing[i] < playing[quietest]))
                {
                    quietest = i;
                }
            }

            return quietest;
        }

        /// <summary>By how far across the view it is: 0 the middle, 1 and -1 its edges. Past an edge it fades, and is gone a
        /// whole view away.</summary>
        public static float LoudnessAt(float across)
        {
            float far = Mathf.Abs(across);
            return far <= 1f ? Mathf.Lerp(1f, EdgeLoudness, far) : Mathf.Lerp(EdgeLoudness, 0f, (far - 1f) * 0.5f);
        }

        public static float PanAt(float across) => Mathf.Clamp(across, -1f, 1f) * MostPan;

        /// <summary>What a mixer calls a share of 100.</summary>
        public static float Decibels(int percent) => percent <= 0 ? -80f : 20f * Mathf.Log10(percent / 100f);
    }
}
