namespace BattleBomb.Core.Feel
{
    public enum BarkeepFace
    {
        Neutral = 0,
        Blink = 1,
        Greet = 2,
        Cheer = 3,
    }

    /// <summary>
    /// Which face the barkeep wears (HERO_TEMPLATE §10): a greeting for someone who comes to his
    /// counter, a cheer after a sale, and now and then a blink when nothing else is on. A cheer
    /// outranks a greeting, and he never blinks through either.
    /// </summary>
    public readonly struct BarkeepMood
    {
        private readonly BarkeepFace _moment;
        private readonly float _momentLeft;
        private readonly float _untilBlink;

        private BarkeepMood(BarkeepFace moment, float momentLeft, float untilBlink)
        {
            _moment = moment;
            _momentLeft = momentLeft;
            _untilBlink = untilBlink;
        }

        public BarkeepFace Face => _momentLeft > 0f ? _moment : BarkeepFace.Neutral;

        public bool Waving => Face == BarkeepFace.Greet;

        public static BarkeepMood Calm(float untilBlink) => new BarkeepMood(BarkeepFace.Neutral, 0f, untilBlink);

        public BarkeepMood Greeted(float seconds) =>
            Face == BarkeepFace.Cheer ? this : new BarkeepMood(BarkeepFace.Greet, seconds, _untilBlink);

        public BarkeepMood Sold(float seconds) => new BarkeepMood(BarkeepFace.Cheer, seconds, _untilBlink);

        /// <summary>Moves the mood on by <paramref name="dt"/>; <paramref name="nextGap"/> is the wait
        /// before the next blink, used only when a blink ends.</summary>
        public BarkeepMood Step(float dt, float blinkSeconds, float nextGap)
        {
            if (_momentLeft > 0f)
            {
                float left = _momentLeft - dt;
                if (left > 0f)
                {
                    return new BarkeepMood(_moment, left, _untilBlink);
                }

                return new BarkeepMood(BarkeepFace.Neutral, 0f, _moment == BarkeepFace.Blink ? nextGap : _untilBlink);
            }

            float until = _untilBlink - dt;
            return until > 0f
                ? new BarkeepMood(BarkeepFace.Neutral, 0f, until)
                : new BarkeepMood(BarkeepFace.Blink, blinkSeconds, 0f);
        }
    }
}
