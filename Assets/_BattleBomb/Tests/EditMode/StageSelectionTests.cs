using BattleBomb.Core.Chapters;
using BattleBomb.Core.Combat;
using NUnit.Framework;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>The chapter picker's model: a list now, the LittleBigPlanet map later (D48).</summary>
    public sealed class StageSelectionTests
    {
        private static ChapterSpec[] Three() => new[] { Chapter("c1"), Chapter("c2"), Chapter("c3") };

        private static ChapterSpec Chapter(string id) => new ChapterSpec(id, id, new[]
        {
            new StageSpec(id + "-s1", "One", "Geo", new ArenaSpec[0], 1, 1f, ElementalMultipliers.Neutral),
            new StageSpec(id + "-s2", "Two", "Geo", new ArenaSpec[0], 1, 1f, ElementalMultipliers.Neutral),
        });

        [Test]
        public void Selection_starts_on_the_first_chapter_and_tier_and_clamps_at_the_ends()
        {
            var selection = new StageSelection(Three(), TierSpec.Defaults, new StoryProgress());

            Assert.That(selection.ChapterIndex, Is.Zero);
            Assert.That(selection.TierIndex, Is.Zero);

            selection.MoveChapter(-1);
            Assert.That(selection.ChapterIndex, Is.Zero);
            selection.MoveChapter(1);
            selection.MoveChapter(1);
            selection.MoveChapter(1);
            Assert.That(selection.ChapterIndex, Is.EqualTo(2));
            selection.MoveTier(-1);
            Assert.That(selection.TierIndex, Is.Zero);
        }

        [Test]
        public void Locked_entries_can_be_looked_at_but_not_launched()
        {
            var selection = new StageSelection(Three(), TierSpec.Defaults, new StoryProgress());
            selection.MoveChapter(1);

            Assert.That(selection.IsSelectionUnlocked, Is.False);
            Assert.That(selection.CanLaunch, Is.False);

            selection.MoveChapter(-1);
            selection.MoveTier(1);
            Assert.That(selection.TierIndex, Is.EqualTo(1), "You may point at Hard…");
            Assert.That(selection.CanLaunch, Is.False, "…but not start it.");
        }

        [Test]
        public void A_resume_point_selects_its_chapter_and_launches_at_its_stage()
        {
            var progress = new StoryProgress();
            progress.RecordCompletion("c1", 0);
            progress.SetResume("c2", 1, 0, 1, Twist.BigOnes);
            var selection = new StageSelection(Three(), TierSpec.Defaults, progress);

            Assert.That(selection.ChapterIndex, Is.EqualTo(1), "Continue lands on the chapter in progress.");
            Assert.That(selection.LaunchStageIndex, Is.EqualTo(1));
            Assert.That(selection.LaunchCheckpointArena, Is.EqualTo(0));
            Assert.That(selection.TierIndex, Is.EqualTo(1), "Continue changed the difficulty.");
            Assert.That(selection.LaunchTwist(true, 0f), Is.EqualTo(Twist.BigOnes), "Continue changed the run's twist.");
            Assert.That(selection.LeavesPlace, Is.False);

            selection.MoveTier(-1);
            Assert.That((selection.CanLaunch, selection.LaunchStageIndex, selection.LaunchCheckpointArena, selection.LeavesPlace), Is.EqualTo((true, 0, -1, true)),
                "A place on one difficulty was gone on with on another.");
            progress.SetReplayResume("c2", 1, 1, 0);
            progress.RecordCompletion("c2", 0);
            selection.MoveTier(1);
            Assert.That((selection.IsResuming, selection.LaunchCheckpointArena), Is.EqualTo((true, 0)), "A run on another difficulty took the place, or its end cleared it.");

            selection.MoveChapter(-1);
            Assert.That(selection.LaunchStageIndex, Is.Zero, "Any other chapter starts from its first stage.");
            Assert.That(selection.LaunchCheckpointArena, Is.EqualTo(-1));

            Assert.That(selection.LaunchTwist(true, 0f), Is.EqualTo(Twist.None), "Not beaten there yet.");
            selection.MoveTier(-1);
            Assert.That((selection.LaunchTwist(true, 0f), selection.LaunchTwist(false, 0f)), Is.EqualTo((Twist.Joining, Twist.None)));
        }

        [Test]
        public void A_chapters_opening_is_for_whoever_has_yet_to_beat_it()
        {
            var progress = new StoryProgress();
            var opening = new ChapterSpec("c1", "One", Three()[1].Stages, openingStages: 1);
            var selection = new StageSelection(new[] { opening }, TierSpec.Defaults, progress);
            Assert.That((selection.LaunchStageIndex, selection.StartsTheStory), Is.EqualTo((0, true)));

            progress.SetResume("c1", 0, 0);
            Assert.That((selection.LaunchStageIndex, selection.StartsTheStory), Is.EqualTo((0, false)), "Going on inside it told the story over.");

            progress.ClearResume();
            progress.RecordCompletion("c1", 0);
            Assert.That((selection.LaunchStageIndex, selection.StartsTheStory), Is.EqualTo((1, false)));
        }

        /// <summary>The page opens on the hardest open difficulty whose second stage drops gear the weaker knight could wear: levels 20, 30, 45 and 55 here. Harder
        /// ones stay open and say so, and so does the one they were in the middle of.</summary>
        [Test]
        public void The_page_opens_on_a_difficulty_these_knights_can_play([Values(0, 1, 2, 3)] int beaten, [Values(1, 29, 30, 44, 45, 55)] int level, [Values] bool isInProgress)
        {
            var progress = new StoryProgress();
            for (int tier = 0; tier < beaten; tier++)
            {
                progress.RecordCompletion("c1", tier);
            }

            int open = beaten;
            if (isInProgress)
            {
                progress.SetResume("c1", 1, 0, open);
            }

            StageSpec Stage(int stamp) => new StageSpec("s", "s", "Geo", new ArenaSpec[0], stamp, 1f, ElementalMultipliers.Neutral);
            var stages = new[] { Three()[0].Stages[0], Stage(8), Stage(20), Stage(35) };
            var selection = new StageSelection(new[] { new ChapterSpec("c1", "One", stages, openingStages: 1) }, TierSpec.Defaults, progress);
            selection.Meet(level);
            int plays = level >= 55 ? 3 : level >= 45 ? 2 : level >= 30 ? 1 : 0;
            Assert.That((selection.TierIndex, selection.CanLaunch, selection.IsTooHard), Is.EqualTo((Mathf.Min(open, plays), true, false)));

            selection.MoveTier(open - selection.TierIndex);
            selection.Meet(level);
            Assert.That((selection.TierIndex, selection.CanLaunch, selection.IsTooHard), Is.EqualTo((open, true, open > plays)), "A harder one they chose was taken away, or does not say it is one.");
        }

        /// <summary>Down the list go a chapter, its stages that may be played again, and the next chapter; up it is the same
        /// way back. The opening is there as soon as it is behind the player, the rest once the chapter is beaten.</summary>
        [Test]
        public void What_is_beaten_can_be_picked_to_play_again_and_nothing_else()
        {
            var progress = new StoryProgress();
            var selection = new StageSelection(new[] { new ChapterSpec("c1", "One", Three()[0].Stages, openingStages: 1), Chapter("c2") }, TierSpec.Defaults, progress);
            Assert.That(Rows(1), Is.EqualTo(new[] { (1, -1), (1, -1) }), "A new player was offered a stage to play again.");
            selection.MoveChapter(-1);
            progress.SetResume("c1", 0, 0);
            Assert.That(selection.CanReplay(0), Is.False, "The opening was offered before its end.");

            progress.SetResume("c1", 1, 0);
            Assert.That((selection.CanReplay(0), selection.CanReplay(1)), Is.EqualTo((true, false)));
            selection.Step(1);
            Assert.That((selection.LaunchStageIndex, selection.LaunchCheckpointArena, selection.StartsTheStory), Is.EqualTo((0, -1, true)));
            selection.MoveTier(1);
            Assert.That(selection.ReplayStage, Is.LessThan(0), "A stage stayed picked on a difficulty that is locked.");

            progress.RecordCompletion("c1", 0);
            Assert.That((selection.CanReplay(0), selection.CanReplay(1)), Is.EqualTo((true, false)), "A stage was offered on a difficulty its chapter is not beaten on.");
            selection.MoveTier(-1);
            Assert.That(Rows(1), Is.EqualTo(new[] { (0, 0), (0, 1), (1, -1), (1, -1) }));
            Assert.That(Rows(-1), Is.EqualTo(new[] { (0, 1), (0, 0), (0, -1), (0, -1) }));

            (int, int)[] Rows(int down)
            {
                var seen = new System.Collections.Generic.List<(int, int)>();
                do
                {
                    selection.Step(down);
                    seen.Add((selection.ChapterIndex, selection.ReplayStage));
                }
                while (seen.Count < 2 || seen[seen.Count - 1] != seen[seen.Count - 2]);

                return seen.ToArray();
            }
        }
    }
}
