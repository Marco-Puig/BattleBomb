using System.Collections.Generic;
using UnityEngine;

namespace BattleBomb.Core.Chapters
{
    /// <summary>
    /// The chapter picker's truth (D48): which chapter and tier are pointed at, whether they
    /// may launch, and where launching starts. Drawn as a list; the map, not built
    /// yet (D48), is another view over the same object.
    /// </summary>
    public sealed class StageSelection
    {
        private readonly IReadOnlyList<ChapterSpec> _chapters;
        private readonly IReadOnlyList<TierSpec> _tiers;
        private readonly StoryProgress _progress;

        public StageSelection(IReadOnlyList<ChapterSpec> chapters, IReadOnlyList<TierSpec> tiers, StoryProgress progress)
        {
            _chapters = chapters ?? new ChapterSpec[0];
            _tiers = tiers ?? TierSpec.Defaults;
            _progress = progress ?? new StoryProgress();
            ChapterIndex = 0;
            if (_progress.HasResume)
            {
                TierIndex = Mathf.Clamp(_progress.ResumeTierIndex, 0, Mathf.Max(0, _tiers.Count - 1));
                for (int i = 0; i < _chapters.Count; i++)
                {
                    if (_chapters[i].Id == _progress.ResumeChapterId)
                    {
                        ChapterIndex = i;
                        break;
                    }
                }
            }
        }

        public int ChapterIndex { get; private set; }
        public int TierIndex { get; private set; }

        /// <summary>The lower level of the knights about to play.</summary>
        public int KnightLevel { get; private set; }

        /// <summary>The beaten stage picked to play again; below zero, the chapter itself.</summary>
        public int ReplayStage { get; private set; } = -1;

        public ChapterSpec SelectedChapter => _chapters.Count > 0 ? _chapters[ChapterIndex] : default;

        public bool IsUnlocked(int chapterIndex, int tierIndex) =>
            ProgressGate.IsUnlocked(_progress, _chapters, chapterIndex, tierIndex, _tiers.Count);

        public bool IsSelectionUnlocked => IsUnlocked(ChapterIndex, TierIndex);

        public bool CanLaunch => _chapters.Count > 0 && IsSelectionUnlocked && SelectedChapter.StageCount > 0;

        /// <summary>A stage may be played again on a difficulty its chapter is beaten on. The opening may once it is behind the
        /// player, on any difficulty that is open: the rest of the chapter still follows it.</summary>
        public bool CanReplay(int stage)
        {
            int beaten = _progress.HighestTierBeaten(SelectedChapter.Id);
            return stage >= 0 && stage < SelectedChapter.StageCount && IsSelectionUnlocked
                && (beaten > TierIndex
                    || (stage < SelectedChapter.OpeningStages && (beaten > 0 || (IsPlaceHere && _progress.ResumeStageIndex >= SelectedChapter.OpeningStages))));
        }

        private bool IsPlaceHere => _progress.HasResume && SelectedChapter.Id == _progress.ResumeChapterId;

        /// <summary>This leaves the player's place in the story where it is: a beaten stage again, or its chapter on another difficulty.</summary>
        public bool LeavesPlace => ReplayStage >= 0 || (IsPlaceHere && !IsResuming);

        /// <summary>The chapter in progress resumes, on the difficulty it was left on; any other starts from its first stage, or past its opening once beaten.</summary>
        public bool IsResuming => ReplayStage < 0 && IsPlaceHere && TierIndex == _progress.ResumeTierIndex;

        public int LaunchStageIndex => ReplayStage >= 0 ? ReplayStage
            : IsResuming
            ? Mathf.Clamp(_progress.ResumeStageIndex, 0, Mathf.Max(0, SelectedChapter.StageCount - 1))
            : _progress.HighestTierBeaten(SelectedChapter.Id) > 0 ? SelectedChapter.OpeningStages : 0;

        /// <summary>Launching starts the story from its beginning.</summary>
        public bool StartsTheStory => !IsResuming && LaunchStageIndex < SelectedChapter.OpeningStages;

        /// <summary>A run gone on with keeps its twist. A new one on a difficulty already beaten draws one, if the chapter gives them.</summary>
        public Twist LaunchTwist(bool givesTwists, float draw) =>
            IsResuming ? _progress.ResumeTwist
            : givesTwists && _progress.HighestTierBeaten(SelectedChapter.Id) > TierIndex ? _tiers[TierIndex].TwistAt(draw) : Twist.None;

        public int LaunchCheckpointArena => IsResuming ? _progress.ResumeCheckpointArena : -1;

        public void MoveChapter(int delta)
        {
            ChapterIndex = Mathf.Clamp(ChapterIndex + delta, 0, Mathf.Max(0, _chapters.Count - 1));
            ReplayStage = -1;
        }

        /// <summary>Points at the hardest open difficulty knights of this level can play, unless they go on where they left off and can
        /// play that. Knights of the same level again change nothing, so a choice already made stays made.</summary>
        public void Meet(int level)
        {
            if (level == KnightLevel)
            {
                return;
            }

            KnightLevel = level;
            TierIndex = Mathf.Max(0, IsPlaceHere ? Mathf.Min(_progress.ResumeTierIndex, _tiers.Count - 1) : _tiers.Count - 1);
            while (TierIndex > 0 && (!IsSelectionUnlocked || IsTooHard))
            {
                TierIndex--;
            }

            Replay(ReplayStage);
        }

        /// <summary>What drops in the chapter's second real stage on this difficulty is over the knights' level: by then they should wear what they find.</summary>
        public bool IsTooHard => TierIndex > 0 && SelectedChapter.StageCount > 0
            && SelectedChapter.Stages[Mathf.Min(SelectedChapter.OpeningStages + 1, SelectedChapter.StageCount - 1)].LevelStamp + _tiers[TierIndex].LevelBump > KnightLevel;

        public void MoveTier(int delta)
        {
            TierIndex = Mathf.Clamp(TierIndex + delta, 0, Mathf.Max(0, _tiers.Count - 1));
            Replay(ReplayStage);
        }

        public void Replay(int stage) => ReplayStage = CanReplay(stage) ? stage : -1;

        /// <summary>One row up or down the list: a chapter, then its stages that may be played again, then the next chapter.</summary>
        public void Step(int down)
        {
            int stage = ReplayStage;
            do
            {
                stage += down;
            }
            while (stage >= 0 && stage < SelectedChapter.StageCount && !CanReplay(stage));

            if (stage >= 0 && stage < SelectedChapter.StageCount)
            {
                ReplayStage = stage;
            }
            else if (down < 0 && ReplayStage >= 0)
            {
                ReplayStage = -1;
            }
            else if (ChapterIndex + down >= 0 && ChapterIndex + down < _chapters.Count)
            {
                MoveChapter(down);
                for (int last = SelectedChapter.StageCount - 1; down < 0 && ReplayStage < 0 && last >= 0; last--)
                {
                    Replay(last);
                }
            }
        }
    }
}
