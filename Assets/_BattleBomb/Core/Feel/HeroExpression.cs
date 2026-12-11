using BattleBomb.Core.Combat;

namespace BattleBomb.Core.Feel
{
    public enum HeadLabel
    {
        Neutral = 0,
        Attack = 1,
        Hurt = 2,
        Ko = 3,
    }

    public enum HandLabel
    {
        Open = 0,
        Fist = 1,
        Grip = 2,
    }

    /// <summary>
    /// Which drawing a hero's head and free hand show in each state (HERO_TEMPLATE §2). The weapon
    /// hand always grips, so it has no rule here.
    /// </summary>
    public static class HeroExpression
    {
        public static HeadLabel Head(AttackPhase phase, bool casting, bool hurt, bool down)
        {
            if (down)
            {
                return HeadLabel.Ko;
            }

            if (hurt)
            {
                return HeadLabel.Hurt;
            }

            return phase != AttackPhase.Ready || casting ? HeadLabel.Attack : HeadLabel.Neutral;
        }

        public static HandLabel FreeHand(AttackPhase phase, bool casting, bool down)
        {
            if (down || casting)
            {
                return HandLabel.Open;
            }

            return phase != AttackPhase.Ready ? HandLabel.Fist : HandLabel.Open;
        }
    }
}
