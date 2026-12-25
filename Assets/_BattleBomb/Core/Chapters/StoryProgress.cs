using System;
using System.Collections.Generic;
using BattleBomb.Core.Combat;
using UnityEngine;

namespace BattleBomb.Core.Chapters
{
    /// <summary>
    /// Story mode's own progress namespace (D4, D51): per chapter, how many tiers are beaten,
    /// and the one resume point. Mutable and Core — the save mapper copies it in and out.
    /// </summary>
    public sealed class StoryProgress
    {
        private readonly Dictionary<string, int> _tiersBeaten = new Dictionary<string, int>();
        private readonly Dictionary<string, int[]> _winners = new Dictionary<string, int[]>();

        public string ResumeChapterId { get; private set; } = string.Empty;
        public int ResumeStageIndex { get; private set; }
        public int ResumeCheckpointArena { get; private set; } = -1;
        public int ResumeTierIndex { get; private set; }
        public Twist ResumeTwist { get; private set; }

        public bool HasResume => ResumeChapterId.Length > 0;

        public IEnumerable<KeyValuePair<string, int>> TiersBeaten => _tiersBeaten;

        /// <summary>Tiers beaten on this chapter: beating tier index 2 means three.</summary>
        public int HighestTierBeaten(string chapterId) =>
            chapterId != null && _tiersBeaten.TryGetValue(chapterId, out int beaten) ? beaten : 0;

        /// <summary>Per tier, a bit for each knight's element who has beaten the chapter there. Empty for wins from before it was kept.</summary>
        public int[] WinnersOf(string chapterId) =>
            chapterId != null && _winners.TryGetValue(chapterId, out int[] winners) ? winners : Array.Empty<int>();

        public bool HasWon(string chapterId, int tierIndex, ElementId knight)
        {
            int[] winners = WinnersOf(chapterId);
            return tierIndex >= 0 && tierIndex < winners.Length && (winners[tierIndex] & (1 << knight.Value)) != 0;
        }

        public void RecordWinner(string chapterId, int tierIndex, ElementId knight)
        {
            int[] winners = WinnersOf(chapterId);
            Array.Resize(ref winners, Mathf.Max(winners.Length, tierIndex + 1));
            winners[tierIndex] |= 1 << knight.Value;
            _winners[chapterId] = winners;
        }

        public void RecordCompletion(string chapterId, int tierIndex)
        {
            RecordCredit(chapterId, tierIndex);
            if (!string.IsNullOrEmpty(chapterId) && ResumeChapterId == chapterId && ResumeTierIndex == tierIndex)
            {
                ClearResume();
            }
        }

        /// <summary>The tier's credit alone: a guest's finish of the host's run (D61) leaves the guest's own
        /// resume point where their own run left it.</summary>
        public void RecordCredit(string chapterId, int tierIndex)
        {
            if (string.IsNullOrEmpty(chapterId))
            {
                return;
            }

            int beaten = Mathf.Max(0, tierIndex) + 1;
            if (beaten > HighestTierBeaten(chapterId))
            {
                _tiersBeaten[chapterId] = beaten;
            }
        }

        public void SetResume(string chapterId, int stageIndex, int checkpointArena, int tierIndex = 0, Twist twist = Twist.None)
        {
            ResumeChapterId = chapterId ?? string.Empty;
            ResumeStageIndex = Mathf.Max(0, stageIndex);
            ResumeCheckpointArena = Mathf.Max(-1, checkpointArena);
            ResumeTierIndex = Mathf.Max(0, tierIndex);
            ResumeTwist = twist;
        }

        /// <summary>A stage played again never takes the player's place in the story: it is noted only once it is further on in
        /// the same chapter and difficulty, or when there is no place to lose.</summary>
        public void SetReplayResume(string chapterId, int stageIndex, int checkpointArena, int tierIndex, Twist twist = Twist.None)
        {
            bool isSameRun = ResumeChapterId == chapterId && ResumeTierIndex == tierIndex;
            bool isFurther = stageIndex > ResumeStageIndex || (stageIndex == ResumeStageIndex && checkpointArena > ResumeCheckpointArena);
            if (!HasResume || (isSameRun && isFurther))
            {
                SetResume(chapterId, stageIndex, checkpointArena, tierIndex, twist);
            }
        }

        public void ClearResume()
        {
            ResumeChapterId = string.Empty;
            ResumeStageIndex = 0;
            ResumeCheckpointArena = -1;
            ResumeTierIndex = 0;
            ResumeTwist = Twist.None;
        }

        /// <summary>The save mapper's way in: a beaten count and who beat it straight from the file.</summary>
        public void RestoreTiersBeaten(string chapterId, int beaten, int[] winners = null)
        {
            if (!string.IsNullOrEmpty(chapterId) && beaten > 0)
            {
                _tiersBeaten[chapterId] = beaten;
                _winners[chapterId] = winners ?? Array.Empty<int>();
            }
        }
    }
}
