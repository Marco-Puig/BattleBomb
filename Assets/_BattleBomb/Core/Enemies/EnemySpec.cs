using BattleBomb.Core.Combat;
using BattleBomb.Core.Movement;

namespace BattleBomb.Core.Enemies
{
    /// <summary>
    /// Everything one authored enemy is, as plain data: the brain's tuning, the motor's tuning,
    /// vitals, resistances (§4), and the reward inputs D23's drop roll reads
    /// (rank and XP). ScriptableObject in, this struct out — a new enemy is data (D22).
    /// </summary>
    public readonly struct EnemySpec
    {
        public readonly EnemyTuning Tuning;
        public readonly MovementTuning Movement;
        public readonly float MaxHealth;
        public readonly ElementalMultipliers Resistances;

        /// <summary>Resistances plus the skin's own element — what the damage pipeline asks for.</summary>
        public ElementalDefence Defence => new ElementalDefence(Tuning.Element, Resistances);
        public readonly int Rank;
        public readonly int XpReward;

        /// <summary>Half the room it takes up along the road, and how far from its middle it can be hit.</summary>
        public readonly float BodyRadius;

        public EnemySpec(
            EnemyTuning tuning,
            MovementTuning movement,
            float maxHealth,
            ElementalMultipliers resistances,
            int rank,
            int xpReward,
            float bodyRadius = BodySeparation.PersonalRadius)
        {
            Tuning = tuning;
            Movement = movement;
            MaxHealth = maxHealth;
            Resistances = resistances;
            Rank = rank;
            XpReward = xpReward;
            BodyRadius = bodyRadius;
        }

        /// <summary>This enemy with other behaviour or health; everything else carries over.</summary>
        public EnemySpec With(in EnemyTuning tuning, float maxHealth) =>
            new EnemySpec(tuning, Movement, maxHealth, Resistances, Rank, XpReward, BodyRadius);

        public EnemySpec WithElement(ElementId element) => With(Tuning.With(Tuning.Attacks, element), MaxHealth);
    }
}
