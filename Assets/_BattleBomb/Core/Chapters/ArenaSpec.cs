using System;
using System.Collections.Generic;

namespace BattleBomb.Core.Chapters
{
    /// <summary>One fight: its waves in order, and whether a checkpoint room (with or without
    /// a shopkeeper, D42/D43) follows it before the next arena.</summary>
    public readonly struct ArenaSpec
    {
        public readonly WaveSpec[] Waves;
        public readonly bool CheckpointAfter;
        public readonly bool ShopkeeperAfter;
        public readonly BeatSpec[] Beats;

        /// <summary>How long the players are in the air as the room before throws them in here; 0 where they walk in.</summary>
        public readonly int FlightSteps;

        public ArenaSpec(WaveSpec[] waves, bool checkpointAfter, bool shopkeeperAfter, BeatSpec[] beats = null, int flightSteps = 0)
        {
            FlightSteps = flightSteps;
            Beats = beats ?? Array.Empty<BeatSpec>();
            Waves = waves ?? Array.Empty<WaveSpec>();
            CheckpointAfter = checkpointAfter || shopkeeperAfter;
            ShopkeeperAfter = shopkeeperAfter;
        }

        public int WaveCount => Waves.Length;
    }
}
