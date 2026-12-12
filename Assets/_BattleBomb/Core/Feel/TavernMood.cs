namespace BattleBomb.Core.Feel
{
    public enum TavernFace
    {
        Neutral = 0,
        Blink = 1,
        Greet = 2,
        Cheer = 3,
    }

    /// <summary>
    /// What someone in the tavern is doing (HERO_TEMPLATE §10): greeting whoever comes to their
    /// counter, cheering a sale, and now and then a blink, or a patron's sip, when nothing else is on.
    /// A cheer outranks a greeting, and nobody blinks through either.
    /// </summary>
    public readonly struct TavernMood
    {
        private readonly TavernFace _moment;
        private readonly float _momentLeft;
        private readonly float _untilBlink;

        private TavernMood(TavernFace moment, float momentLeft, float untilBlink)
        {
            _moment = moment;
            _momentLeft = momentLeft;
            _untilBlink = untilBlink;
        }

        public TavernFace Face => _momentLeft > 0f ? _moment : TavernFace.Neutral;

        public bool Waving => Face == TavernFace.Greet;

        public static TavernMood Calm(float untilBlink) => new TavernMood(TavernFace.Neutral, 0f, untilBlink);

        public TavernMood Greeted(float seconds) =>
            Face == TavernFace.Cheer ? this : new TavernMood(TavernFace.Greet, seconds, _untilBlink);

        public TavernMood Sold(float seconds) => new TavernMood(TavernFace.Cheer, seconds, _untilBlink);

        /// <summary>Moves the mood on by <paramref name="dt"/>; <paramref name="nextGap"/> is the wait
        /// before the next blink, used only when a blink ends.</summary>
        public TavernMood Step(float dt, float blinkSeconds, float nextGap)
        {
            if (_momentLeft > 0f)
            {
                float left = _momentLeft - dt;
                if (left > 0f)
                {
                    return new TavernMood(_moment, left, _untilBlink);
                }

                return new TavernMood(TavernFace.Neutral, 0f, _moment == TavernFace.Blink ? nextGap : _untilBlink);
            }

            float until = _untilBlink - dt;
            return until > 0f
                ? new TavernMood(TavernFace.Neutral, 0f, until)
                : new TavernMood(TavernFace.Blink, blinkSeconds, 0f);
        }
    }
}
