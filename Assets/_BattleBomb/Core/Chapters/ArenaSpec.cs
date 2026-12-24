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

        /// <summary>How long the players are in the air as the room before throws them in here, or in a stage's first arena
        /// as they jump off what brought them; 0 where they walk in.</summary>
        public readonly int FlightSteps;

        /// <summary>How long the last enemy beaten here is in the air on its way to the gate; 0 where there is no gate to fall on.</summary>
        public readonly int FallSteps;

        public ArenaSpec(WaveSpec[] waves, bool checkpointAfter, bool shopkeeperAfter, BeatSpec[] beats = null, int flightSteps = 0, int fallSteps = 0)
        {
            FallSteps = fallSteps;
            FlightSteps = flightSteps;
            Beats = beats ?? Array.Empty<BeatSpec>();
            Waves = waves ?? Array.Empty<WaveSpec>();
            CheckpointAfter = checkpointAfter || shopkeeperAfter;
            ShopkeeperAfter = shopkeeperAfter;
        }

        public int WaveCount => Waves.Length;
    }
}
