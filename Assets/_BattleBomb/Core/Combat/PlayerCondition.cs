namespace BattleBomb.Core.Combat
{
    /// <summary>
    /// A player's hurt state: health, the stagger that briefly takes control, and the
    /// post-hit grace that stops a crowd from stunlocking anyone to death — players get grace,
    /// enemies never do. Depleted health is the downed state (D25): nothing lands, nothing acts,
    /// until a partner revives or the attempt ends. A value, like <c>MotorState</c>.
    /// </summary>
    public readonly struct PlayerCondition
    {
        public readonly Health Health;

        /// <summary>Steps of lost control remaining; the actor feeds the motor nothing meanwhile.</summary>
        public readonly int StaggerSteps;

        /// <summary>Steps of post-hit invulnerability remaining. Authored to outlast the stagger.</summary>
        public readonly int GraceSteps;

        /// <summary>The enemy they are inside, if one has swallowed them: out of everyone's reach, with no orders to give.</summary>
        public readonly Swallowed Inside;

        public PlayerCondition(Health health, int staggerSteps, int graceSteps, Swallowed inside = default)
        {
            Health = health;
            Inside = health.IsDepleted ? default : inside;
            StaggerSteps = staggerSteps > 0 ? staggerSteps : 0;
            GraceSteps = graceSteps > 0 ? graceSteps : 0;
        }

        public bool IsDown => Health.IsDepleted;

        public bool IsSwallowed => Inside.By != 0;

        public bool InControl => !IsDown && !IsSwallowed && StaggerSteps <= 0;

        /// <summary>Down, swallowed or in grace: hits pass through entirely — no damage, no shove, no stagger.</summary>
        public bool IsInvulnerable => IsDown || IsSwallowed || GraceSteps > 0;

        public static PlayerCondition Fresh(float maxHealth) =>
            new PlayerCondition(new Health(maxHealth), 0, 0);

        /// <summary>One simulation step: both timers count down. Hitstop pauses this with everything else.</summary>
        public PlayerCondition Step() =>
            new PlayerCondition(Health, StaggerSteps - 1, GraceSteps - 1, Inside);

        public PlayerCondition With(in Swallowed inside) => new PlayerCondition(Health, StaggerSteps, GraceSteps, inside);

        public PlayerCondition LetOut(int graceSteps) => new PlayerCondition(Health, StaggerSteps, graceSteps);

        /// <summary>
        /// A landed enemy hit. While invulnerable nothing changes; otherwise damage lands, and a
        /// survivor is staggered and granted grace. Depletion downs the player — the stagger is
        /// irrelevant past that point.
        /// </summary>
        /// <summary>
        /// D25's completion: back on their feet at a fraction of max health, with a grace so the
        /// crowd that downed them cannot instantly re-down them.
        /// </summary>
        public PlayerCondition Revived(float healthFraction, int graceSteps) =>
            new PlayerCondition(Health.Refilled(healthFraction), 0, graceSteps);

        /// <summary>Life steal and potions: a heal touches nothing but the pool — and never
        /// stands the downed up; the revive is the only way back (D25).</summary>
        public PlayerCondition Healed(float amount) =>
            IsDown ? this : new PlayerCondition(Health.Healed(amount), StaggerSteps, GraceSteps, Inside);

        /// <summary>
        /// A status tick (D40): health only. No stagger, no grace check, no interrupt — a burn is
        /// not a hit, so neither the defence stat nor i-frames answer it, and it never takes
        /// control away. Depletion still downs the player, so a mark can be what finishes them.
        /// </summary>
        public PlayerCondition Drained(float amount) =>
            IsDown ? this : new PlayerCondition(Health.Damaged(amount), StaggerSteps, GraceSteps, Inside);

        /// <summary>
        /// A reaction's hold (D41): control is taken for a while, health untouched. The longer of
        /// the two stagger sources wins, so a hold is never cut short by an ordinary flinch.
        /// </summary>
        public PlayerCondition Held(int steps) =>
            IsDown ? this : new PlayerCondition(
                Health, StaggerSteps > steps ? StaggerSteps : steps, GraceSteps, Inside);

        /// <summary>The stat sheet resized the pool (D32/D35); timers and the downed state stand.</summary>
        public PlayerCondition Resized(float newMax) =>
            new PlayerCondition(Health.Resized(newMax), StaggerSteps, GraceSteps, Inside);

        public PlayerCondition Hit(float damage, int staggerSteps, int graceSteps)
        {
            if (IsInvulnerable)
            {
                return this;
            }

            Health damaged = Health.Damaged(damage);
            if (damaged.IsDepleted)
            {
                return new PlayerCondition(damaged, 0, 0);
            }

            return new PlayerCondition(damaged, staggerSteps, graceSteps);
        }
    }
}
