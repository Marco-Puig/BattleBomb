namespace BattleBomb.Platform.Net
{
    /// <summary>
    /// A made-up connection, for testing feel on one machine. The round
    /// trip is split evenly each way; jitter is spread either side of it; what is lost on the reliable
    /// channel is sent again and comes late.
    /// </summary>
    public readonly struct LagProfile
    {
        public readonly string Name;
        public readonly float RoundTripMs;
        public readonly float JitterMs;
        public readonly float Loss;

        public LagProfile(string name, float roundTripMs, float jitterMs, float loss)
        {
            Name = name;
            RoundTripMs = roundTripMs > 0f ? roundTripMs : 0f;
            JitterMs = jitterMs > 0f ? jitterMs : 0f;
            Loss = loss < 0f ? 0f : loss > 1f ? 1f : loss;
        }

        public static LagProfile None => new LagProfile("None", 0f, 0f, 0f);

        /// <summary>A decent home connection.</summary>
        public static LagProfile Normal => new LagProfile("Normal", 100f, 10f, 0.005f);

        /// <summary>The one to make feel acceptable.</summary>
        public static LagProfile Bad => new LagProfile("Bad", 200f, 30f, 0.02f);

        public bool IsNone => RoundTripMs <= 0f && JitterMs <= 0f && Loss <= 0f;

        public override string ToString() => $"{Name} ({RoundTripMs:0} ms ±{JitterMs * 0.5f:0}, {Loss:P0} loss)";
    }
}
