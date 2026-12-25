using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Chapters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>The fixture chapter is the machine's proof, so its authoring is checked like
    /// code: two stages, the shapes the smoke suite relies on, and a runtime struct
    /// that carries every field across.</summary>
    public sealed class StageDefinitionTests
    {
        private const string ChapterPath = "Assets/_BattleBomb/Data/Chapters/Fixture/FixtureChapter.asset";
        private const string TierFolder = "Assets/_BattleBomb/Data/Tiers/";

        [Test]
        public void The_fixture_chapter_has_two_stages_with_the_planned_shape()
        {
            var chapter = AssetDatabase.LoadAssetAtPath<ChapterDefinition>(ChapterPath);
            Assert.That(chapter, Is.Not.Null, "No fixture chapter at " + ChapterPath);

            ChapterSpec spec = chapter.ToRuntime();
            Assert.That(spec.Id, Is.EqualTo("fixture"));
            Assert.That(spec.StageCount, Is.EqualTo(2));

            StageSpec one = spec.Stages[0];
            Assert.That(one.GeometryScene, Is.EqualTo("FixtureStage1"));
            Assert.That(one.ArenaCount, Is.EqualTo(2));
            Assert.That(one.Arenas[0].CheckpointAfter, Is.True, "A mid-stage checkpoint after arena one.");
            Assert.That(one.Arenas[0].ShopkeeperAfter, Is.False);
            Assert.That(one.Arenas[1].CheckpointAfter, Is.True, "The stage's end is an airlock room.");
            Assert.That(one.Arenas[1].ShopkeeperAfter, Is.True);
            Assert.That(one.Arenas[0].WaveCount, Is.EqualTo(2));
            Assert.That(one.Arenas[0].Waves[1].WaitsForPreviousWave, Is.True);
            Assert.That(one.Arenas[1].Waves[1].EnemyIndex, Is.EqualTo(1),
                "The fixture's last fight must draw from roster slot 1, or nothing proves the " +
                "runner's index-to-definition mapping works past the trivial case — an off-by-one " +
                "there would spawn the wrong enemy with every test still green.");

            var roster = AssetDatabase.LoadAssetAtPath<StageDefinition>("Assets/_BattleBomb/Data/Chapters/Fixture/FixtureStage1.asset");
            var rolled = new HashSet<string>();
            foreach (ArenaSpec arena in one.Arenas)
            {
                foreach (WaveSpec wave in arena.Waves)
                {
                    rolled.Add(wave.RollsElement ? roster.EnemyAt(wave.EnemyIndex).name : "one with no element");
                }
            }

            Assert.That(rolled, Is.EquivalentTo(new[] { "SlimeGrunt", "SlimeRanged", "SlimeBrute" }),
                "Stage one shows every slime size, each rolling its element; stage two keeps to plain ones.");

            StageSpec two = spec.Stages[1];
            Assert.That(two.GeometryScene, Is.EqualTo("FixtureStage2"));
            Assert.That(two.ArenaCount, Is.EqualTo(3));
            Assert.That(two.LevelStamp, Is.GreaterThan(one.LevelStamp), "Later stage, higher stamp.");
            Assert.That(two.LootProgress, Is.GreaterThan(one.LootProgress));
            Assert.That(two.Arenas[2].CheckpointAfter, Is.True);
        }

        /// <summary>A guest is told which enemy it has by its slot in the stage's roster, so a size left out of the
        /// roster could never appear.</summary>
        [Test]
        public void Whatever_an_enemy_comes_apart_or_grows_into_is_in_its_stage_and_no_fight_outgrows_the_cap()
        {
            int Bodies(EnemyDefinition enemy) => enemy.SplitsInto == null ? 1 : 2 * Bodies(enemy.SplitsInto);
            foreach (StageDefinition stage in AssetDatabase.LoadAssetAtPath<ChapterDefinition>(ChapterPath).Stages)
            {
                foreach (EnemyDefinition enemy in stage.Enemies)
                {
                    Assert.That(enemy.SplitsInto == null || stage.IndexOf(enemy.SplitsInto) >= 0, Is.True, $"{stage.name} has no slot for what {enemy.name} comes apart into.");
                    Assert.That((enemy.GrowsInto == null) == (enemy.name == "SlimeBrute") && (enemy.GrowsInto == null || stage.IndexOf(enemy.GrowsInto) >= 0), Is.True, $"{stage.name} has no slot for what {enemy.name} grows into.");
                    Assert.That(Bodies(enemy), Is.EqualTo(enemy.name == "SlimeBrute" ? 4 : enemy.name == "SlimeRanged" ? 2 : 1), enemy.name);
                }

                foreach (ArenaSpec arena in TierSpec.Defaults.SelectMany(tier => stage.ToRuntime(tier).Arenas))
                {
                    int together = 0;
                    foreach (WaveSpec wave in arena.Waves)
                    {
                        together = (wave.WaitsForPreviousWave ? 0 : together) + wave.Count * Bodies(stage.EnemyAt(wave.EnemyIndex));
                        Assert.That(together, Is.LessThanOrEqualTo(StageRunner.MaxAlive), $"A fight in {stage.name} could not all come apart.");
                    }
                }
            }
        }

        [Test]
        public void Every_stage_names_a_geometry_scene_that_is_in_the_build()
        {
            var chapter = AssetDatabase.LoadAssetAtPath<ChapterDefinition>(ChapterPath);
            foreach (StageSpec stage in chapter.ToRuntime().Stages)
            {
                bool inBuild = false;
                foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
                {
                    if (scene.enabled && scene.path.EndsWith("/" + stage.GeometryScene + ".unity"))
                    {
                        inBuild = true;
                    }
                }

                Assert.That(inBuild, Is.True, $"Stage '{stage.Id}' names scene '{stage.GeometryScene}', which is not an enabled build scene.");
            }
        }

        [Test]
        public void The_tier_assets_match_the_paper_rows()
        {
            for (int i = 0; i < TierSpec.Defaults.Length; i++)
            {
                TierSpec paper = TierSpec.Defaults[i];
                var tier = AssetDatabase.LoadAssetAtPath<TierDefinition>(TierFolder + paper.Name + ".asset");
                Assert.That(tier, Is.Not.Null, "Missing tier asset " + paper.Name);

                TierSpec spec = tier.ToRuntime();
                Assert.That(spec.Name, Is.EqualTo(paper.Name));
                Assert.That(spec.HealthMultiplier, Is.EqualTo(paper.HealthMultiplier).Within(0.001f));
                Assert.That(spec.DamageMultiplier, Is.EqualTo(paper.DamageMultiplier).Within(0.001f));
                Assert.That(spec.LevelBump, Is.EqualTo(paper.LevelBump));
                Assert.That(spec.LootMultiplier, Is.EqualTo(paper.LootMultiplier).Within(0.001f));
                Assert.That(spec.XpMultiplier, Is.EqualTo(paper.XpMultiplier).Within(0.001f));
                Assert.That((spec.GroupsTogether, spec.OneBigger), Is.EqualTo((paper.GroupsTogether, paper.OneBigger)));
            }
        }
    }
}
