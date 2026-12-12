namespace BattleBomb.Core.Feel
{
    public enum NpcFace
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
    public readonly struct NpcMood
    {
        private readonly NpcFace _moment;
        private readonly float _momentLeft;
        private readonly float _untilBlink;

        private NpcMood(NpcFace moment, float momentLeft, float untilBlink)
        {
            _moment = moment;
            _momentLeft = momentLeft;
            _untilBlink = untilBlink;
        }

        public NpcFace Face => _momentLeft > 0f ? _moment : NpcFace.Neutral;

        public bool Waving => Face == NpcFace.Greet;

        public static NpcMood Calm(float untilBlink) => new NpcMood(NpcFace.Neutral, 0f, untilBlink);

        public NpcMood Greeted(float seconds) =>
            Face == NpcFace.Cheer ? this : new NpcMood(NpcFace.Greet, seconds, _untilBlink);

        public NpcMood Sold(float seconds) => new NpcMood(NpcFace.Cheer, seconds, _untilBlink);

        /// <summary>Moves the mood on by <paramref name="dt"/>; <paramref name="nextGap"/> is the wait
        /// before the next blink, used only when a blink ends.</summary>
        public NpcMood Step(float dt, float blinkSeconds, float nextGap)
        {
            if (_momentLeft > 0f)
            {
                float left = _momentLeft - dt;
                if (left > 0f)
                {
                    return new NpcMood(_moment, left, _untilBlink);
                }

                return new NpcMood(NpcFace.Neutral, 0f, _moment == NpcFace.Blink ? nextGap : _untilBlink);
            }

            float until = _untilBlink - dt;
            return until > 0f
                ? new NpcMood(NpcFace.Neutral, 0f, until)
                : new NpcMood(NpcFace.Blink, blinkSeconds, 0f);
        }
    }
}
