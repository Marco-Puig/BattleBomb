using UnityEngine;

namespace BattleBomb.Core.Chapters
{
    /// <summary>
    /// One spawn wave inside an arena (D48). <see cref="EnemyIndex"/> indexes the stage's
    /// enemy roster — Core never names an enemy asset. A wave either comes on a timer from
    /// the arena's start or waits for the wave before it to die and then counts its delay.
    /// </summary>
    public readonly struct WaveSpec
    {
        public readonly int EnemyIndex;
        public readonly int Count;
        public readonly int DelaySteps;
        public readonly bool WaitsForPreviousWave;

        /// <summary>Each of them rolls an element as it appears, instead of the one it is authored with.</summary>
        public readonly bool RollsElement;

        /// <summary>This many of them are elites, whose item can be seen and is sure to drop (D22). The rest roll for it.</summary>
        public readonly int Elites;

        /// <summary>This many more of them come when two are playing.</summary>
        public readonly int ExtraForTwo;

        public WaveSpec(int enemyIndex, int count, int delaySteps, bool waitsForPreviousWave, bool rollsElement = false, int elites = 0, int extraForTwo = 0)
        {
            ExtraForTwo = Mathf.Max(0, extraForTwo);
            Elites = elites;
            EnemyIndex = Mathf.Max(0, enemyIndex);
            Count = Mathf.Max(1, count);
            DelaySteps = Mathf.Max(0, delaySteps);
            WaitsForPreviousWave = waitsForPreviousWave;
            RollsElement = rollsElement;
        }

        public int CountFor(int players) => players > 1 ? Count + ExtraForTwo : Count;
    }
}
