namespace BattleBomb.Core.Feel
{
    public enum NpcFace
    {
        Neutral = 0,
        Blink = 1,
        Greet = 2,
        Cheer = 3,
        Boo = 4,
    }

    /// <summary>
    /// What somebody who does not fight is doing (HERO_TEMPLATE §10): greeting, cheering or booing for a
    /// while, and now and then a blink, or a patron's sip, when nothing else is on. A greeting never cuts
    /// a cheer or a boo short, and nobody blinks through any of them.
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

        public NpcMood Wearing(NpcFace face, float seconds) =>
            face == NpcFace.Greet && Face > NpcFace.Greet ? this : new NpcMood(face, seconds, _untilBlink);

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
