using UnityEngine;

namespace BattleBomb.Gameplay.Simulation
{
    /// <summary>
    /// One enemy's death, announced inside the fixed step (task 36).
    /// </summary>
    public readonly struct EnemyDeath
    {
        public readonly int Rank;
        public readonly bool IsElite;
        public readonly Vector3 Position;

        public EnemyDeath(int rank, bool isElite, Vector3 position)
        {
            Rank = rank;
            IsElite = isElite;
            Position = position;
        }
    }
}
