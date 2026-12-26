using System;
using System.Collections.Generic;
using UnityEngine;

namespace BattleBomb.Core.Chapters
{
    /// <summary>What one run on a beaten difficulty is given to make it unlike the last (working labels).</summary>
    public enum Twist
    {
        None = 0,
        Together = 1,
        Joining = 2,
        Armoured = 3,
        BigOnes = 4,
    }

    /// <summary>
    /// One difficulty row (D50). The player sees the name and nothing else; the numbers are
    /// a dev overlay. One more difficulty is one more row.
    /// </summary>
    public readonly struct TierSpec
    {
        private const float TwistPays = 1.1f;

        public readonly string Name;
        public readonly float HealthMultiplier;
        public readonly float DamageMultiplier;
        public readonly int LevelBump;
        public readonly float LootMultiplier;
        public readonly float XpMultiplier;

        /// <summary>A group that would wait for the one before it to fall arrives with it instead, unless either is already two.</summary>
        public readonly bool GroupsTogether;

        /// <summary>One of every group comes a size bigger.</summary>
        public readonly bool OneBigger;

        /// <summary>Its enemies also use the attacks that are marked as learned.</summary>
        public readonly bool KnowsMore;

        public readonly Twist Twist;

        /// <summary>How often the boss's own piece is Mythical, whatever its floor.</summary>
        public readonly float SignatureLuck;

        public TierSpec(string name, float healthMultiplier, float damageMultiplier, int levelBump, float lootMultiplier,
            float xpMultiplier, bool groupsTogether = false, bool oneBigger = false, bool knowsMore = false, Twist twist = Twist.None,
            float signatureLuck = 0f)
        {
            SignatureLuck = Mathf.Clamp01(signatureLuck);
            Name = name ?? string.Empty;
            HealthMultiplier = Mathf.Max(0.01f, healthMultiplier);
            DamageMultiplier = Mathf.Max(0.01f, damageMultiplier);
            LevelBump = Mathf.Max(0, levelBump);
            LootMultiplier = Mathf.Max(0.01f, lootMultiplier);
            XpMultiplier = Mathf.Max(0.01f, xpMultiplier);
            GroupsTogether = groupsTogether;
            OneBigger = oneBigger;
            KnowsMore = knowsMore;
            Twist = twist;
        }

        /// <summary>This difficulty with a run's twist on it, which pays a little better; elites pay for themselves.</summary>
        public TierSpec With(Twist twist) => twist == Twist.None ? this : new TierSpec(
            Name, HealthMultiplier, DamageMultiplier, LevelBump, LootMultiplier * (twist == Twist.Armoured ? 1f : TwistPays), XpMultiplier,
            GroupsTogether || twist == Twist.Together, OneBigger || twist == Twist.BigOnes, KnowsMore, twist, SignatureLuck);

        /// <summary>The twist a draw from 0 to 1 lands on, of those that change this difficulty.</summary>
        public Twist TwistAt(float draw)
        {
            var open = new List<Twist> { Twist.Joining, Twist.Armoured };
            if (!GroupsTogether)
            {
                open.Add(Twist.Together);
            }

            if (!OneBigger)
            {
                open.Add(Twist.BigOnes);
            }

            return open[Mathf.Clamp((int)(draw * open.Count), 0, open.Count - 1)];
        }

        /// <summary>A fight's waves as they come on this difficulty.</summary>
        /// <param name="nextSize">The roster's next size up from an enemy, or -1.</param>
        public WaveSpec[] Arrange(WaveSpec[] waves, Func<int, int> nextSize)
        {
            var arranged = new List<WaveSpec>();
            bool isJoinable = false;
            for (int i = 0; i < waves.Length; i++)
            {
                WaveSpec wave = waves[i];
                bool isAlone = i + 1 >= waves.Length || waves[i + 1].WaitsForPreviousWave;
                bool joins = GroupsTogether && isJoinable && isAlone && wave.WaitsForPreviousWave;
                isJoinable = !joins && isAlone && (wave.WaitsForPreviousWave || i == 0);
                int delay = joins ? 0 : wave.DelaySteps;
                bool waits = !joins && wave.WaitsForPreviousWave;
                int count = Twist == Twist.Joining && nextSize(wave.EnemyIndex) >= 0 ? wave.Count + 1 : wave.Count;
                int bigger = OneBigger && wave.Count > 1 ? nextSize(wave.EnemyIndex) : -1;
                if (bigger >= 0)
                {
                    arranged.Add(new WaveSpec(bigger, 1, delay, waits, wave.RollsElement));
                }

                arranged.Add(new WaveSpec(
                    wave.EnemyIndex, bigger < 0 ? count : count - 1, bigger < 0 ? delay : 0, bigger < 0 && waits,
                    wave.RollsElement, wave.Elites, wave.ExtraForTwo));
            }

            return arranged.ToArray();
        }

        public static readonly TierSpec[] Defaults =
        {
            new TierSpec("Normal", 1f, 1f, 0, 1f, 1f),
            new TierSpec("Hard", 5f, 3.5f, 10, 1.25f, 1.5f),
            new TierSpec("Nightmare", 8f, 5.5f, 25, 1.6f, 2.25f),
            new TierSpec("Nightmare 2", 9f, 7.5f, 35, 1.7f, 2.25f, groupsTogether: true),
            new TierSpec("Nightmare 3", 8.5f, 9f, 45, 1.8f, 1.94f, oneBigger: true),
            new TierSpec("Nightmare 4", 8.5f, 9f, 59, 1.9f, 1.94f, groupsTogether: true, oneBigger: true),
        };
    }
}
