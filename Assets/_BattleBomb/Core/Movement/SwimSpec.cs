using System;
using UnityEngine;

namespace BattleBomb.Core.Movement
{
    /// <summary>Water, as a body moves in it. A height of 0 is no water.</summary>
    [Serializable]
    public struct SwimSpec
    {
        [Tooltip("How far above the floor a swimmer may rise. 0: there is no water.")]
        public float Height;

        [Tooltip("Their own speed, times this.")]
        public float SpeedScale;

        public float RiseSpeed;
        public float SinkSpeed;

        [Tooltip("How fast any of it starts, stops and turns, in speed per second.")]
        public float Ease;
    }
}
