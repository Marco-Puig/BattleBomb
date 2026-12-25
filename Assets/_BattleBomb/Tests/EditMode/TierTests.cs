using BattleBomb.Core.Chapters;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Movement;
using NUnit.Framework;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>D50: a tier is a row of multipliers, applied by one pure function. The paper
    /// rows are pinned here; retuning them is editing <see cref="TierSpec.Defaults"/> and
    /// this file together.</summary>
    public sealed class TierTests
    {
        private static StageSpec Stage(int levelStamp = 10, float lootProgress = 2f) => new StageSpec(
            "s1", "Stage", "FixtureStage1", new ArenaSpec[0], levelStamp, lootProgress,
            ElementalMultipliers.Neutral);

        [Test]
        public void The_first_tier_changes_nothing()
        {
            EncounterInputs inputs = EncounterInputs.From(TierSpec.Defaults[0], Stage());

            Assert.That(inputs.LevelStamp, Is.EqualTo(10));
            Assert.That(inputs.LootProgress, Is.EqualTo(2f));
            Assert.That(inputs.LootDifficulty, Is.EqualTo(1f));
            Assert.That(inputs.HealthMultiplier, Is.EqualTo(1f));
            Assert.That(inputs.DamageMultiplier, Is.EqualTo(1f));
        }

        [Test]
        public void Higher_tiers_bump_the_level_and_multiply_the_rest()
        {
            EncounterInputs hard = EncounterInputs.From(TierSpec.Defaults[1], Stage());
            EncounterInputs nightmare = EncounterInputs.From(TierSpec.Defaults[2], Stage());

            Assert.That(hard.LevelStamp, Is.EqualTo(20), "+10 levels on the paper row.");
            Assert.That(hard.LootDifficulty, Is.EqualTo(1.25f));
            Assert.That(hard.HealthMultiplier, Is.EqualTo(5f));
            Assert.That(hard.XpMultiplier, Is.EqualTo(1.5f));
            Assert.That(nightmare.LevelStamp, Is.EqualTo(35));
            Assert.That(nightmare.LootDifficulty, Is.EqualTo(1.6f));
            Assert.That(nightmare.DamageMultiplier, Is.EqualTo(5.5f));
            Assert.That(nightmare.XpMultiplier, Is.EqualTo(2.25f));
        }

        [Test]
        public void The_stage_supplies_progress_and_climate_and_the_tier_never_touches_them()
        {
            var climate = ElementalMultipliers.From(new[] { new ElementalMultiplier(new ElementId(1), 1.25f) });
            var stage = new StageSpec("s", "S", "Geo", new ArenaSpec[0], 5, 3f, climate);

            EncounterInputs inputs = EncounterInputs.From(TierSpec.Defaults[2], stage);

            Assert.That(inputs.LootProgress, Is.EqualTo(3f), "Progress is the stage's word (D23).");
            Assert.That(inputs.Climate.For(new ElementId(1)), Is.EqualTo(1.25f), "Climate is the stage's word (D41).");
        }

        [Test]
        public void Beyond_Nightmare_groups_come_two_at_a_time_or_with_one_a_size_bigger_or_both()
        {
            WaveSpec[] waves = { new WaveSpec(0, 4, 120, false, elites: 1, extraForTwo: 1), new WaveSpec(0, 6, 60, true), new WaveSpec(0, 3, 60, true), new WaveSpec(1, 2, 0, false), new WaveSpec(1, 4, 60, true), new WaveSpec(2, 1, 90, true) };
            string Come(int tier) => string.Join(" ", System.Array.ConvertAll(TierSpec.Defaults[tier].Arrange(waves, enemy => enemy < 2 ? enemy + 1 : -1),
                wave => $"{wave.Count}x{wave.EnemyIndex}{(wave.WaitsForPreviousWave ? "w" : "@")}{wave.DelaySteps}"));

            Assert.That(Come(2), Is.EqualTo("4x0@120 6x0w60 3x0w60 2x1@0 4x1w60 1x2w90"), "Up to Nightmare they come as authored.");
            Assert.That(Come(3), Is.EqualTo("4x0@120 6x0@0 3x0w60 2x1@0 4x1w60 1x2@0"));
            Assert.That(Come(4), Is.EqualTo("1x1@120 3x0@0 1x1w60 5x0@0 1x1w60 2x0@0 1x2@0 1x1@0 1x2w60 3x1@0 1x2w90"));
            Assert.That(Come(5), Is.EqualTo("1x1@120 3x0@0 1x1@0 5x0@0 1x1w60 2x0@0 1x2@0 1x1@0 1x2w60 3x1@0 1x2@0"));
            Assert.That(TierSpec.Defaults[5].TwistAt(1f), Is.EqualTo(Twist.Armoured), "It drew a twist that changes nothing there.");
            TierSpec joining = TierSpec.Defaults[2].With(Twist.Joining);
            Assert.That(joining.Arrange(waves, enemy => enemy < 2 ? enemy + 1 : -1)[0].Count, Is.EqualTo(5));
            Assert.That((joining.LootMultiplier, TierSpec.Defaults[2].With(Twist.Together).GroupsTogether), Is.EqualTo((1.6f * 1.1f, true)));
            WaveSpec rest = TierSpec.Defaults[4].Arrange(waves, enemy => enemy + 1)[1];
            Assert.That((rest.Elites, rest.CountFor(2)), Is.EqualTo((1, 4)), "Its elite or its extra one for two was lost.");
        }

        [Test]
        public void Enemy_scaling_multiplies_health_and_attack_damage_and_nothing_else()
        {
            EnemySpec spec = Grunt(maxHealth: 30f, damage: 8f).WithElement(new ElementId(3));

            EnemySpec scaled = EnemyScaling.Scale(spec, healthMultiplier: 2f, damageMultiplier: 1.5f);

            Assert.That(scaled.MaxHealth, Is.EqualTo(60f));
            Assert.That(scaled.Tuning.Attacks[0].Damage, Is.EqualTo(12f));
            Assert.That(scaled.Tuning.Attacks[0].ReachX, Is.EqualTo(spec.Tuning.Attacks[0].ReachX), "Reach is not a difficulty dial.");
            Assert.That(scaled.Tuning.Attacks[0].ReachUp, Is.EqualTo(0.8f), "A blow you can jump stays one on every tier (D17).");
            Assert.That(scaled.XpReward, Is.EqualTo(spec.XpReward));
            Assert.That(scaled.Tuning.Element, Is.EqualTo(new ElementId(3)), "What it rolled is what it stays.");
            Assert.That(scaled.Tuning.HoverDistanceX, Is.EqualTo(3f));
            Assert.That(scaled.BodyRadius, Is.EqualTo(0.9f));
        }

        [Test]
        public void Elite_promotion_is_the_same_scaling_with_the_elite_rows()
        {
            EnemySpec spec = Grunt(maxHealth: 30f, damage: 8f);

            EnemySpec elite = EliteSpec.Promote(spec, EliteRules.Default);
            EnemySpec scaled = EnemyScaling.Scale(
                spec, EliteRules.Default.HealthMultiplier, EliteRules.Default.DamageMultiplier);

            Assert.That(elite.MaxHealth, Is.EqualTo(scaled.MaxHealth));
            Assert.That(elite.Tuning.Attacks[0].Damage, Is.EqualTo(scaled.Tuning.Attacks[0].Damage));
        }

        private static EnemySpec Grunt(float maxHealth, float damage)
        {
            var attack = new AttackTuning(
                startupSteps: 20, activeSteps: 6, recoverySteps: 20, damage: damage, reachX: 1.2f,
                depthTolerance: 0.6f, lungeDistance: 0f, maxTargets: 1, knockbackSpeed: 4f,
                launchSpeed: 0f, hitstopSteps: 2, moveSpeedScale: 0f, resolvesOnLanding: false,
                isRadial: false, stunSteps: 0, reachUp: 0.8f);
            var tuning = new EnemyTuning(
                EnemyArchetype.Grunt, new[] { attack }, 45, true, 20, ElementId.None, 8f, 4f, 7f, 3f, 90, 0, true);
            return new EnemySpec(tuning, MovementTuning.Default, maxHealth, ElementalMultipliers.Neutral, 1, 10, 0.9f);
        }
    }
}
