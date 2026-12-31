using System.Linq;
using System.Reflection;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Items;
using BattleBomb.Core.Loot;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    public sealed class EnemyDefinitionTests
    {
        [Test]
        public void Authored_values_carry_through_to_the_runtime_spec()
        {
            EnemyDefinition definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            ElementDefinition element = ScriptableObject.CreateInstance<ElementDefinition>();
            try
            {
                SerializedObject authoredElement = new SerializedObject(element);
                authoredElement.FindProperty("_id").intValue = 4;
                authoredElement.FindProperty("_displayName").stringValue = "Cinder";
                authoredElement.ApplyModifiedPropertiesWithoutUndo();

                SerializedObject serialized = new SerializedObject(definition);
                serialized.FindProperty("_archetype").enumValueIndex = (int)EnemyArchetype.Caster;
                serialized.FindProperty("_element").objectReferenceValue = element;
                SerializedProperty resistances = serialized.FindProperty("_resistances");
                resistances.arraySize = 1;
                SerializedProperty row = resistances.GetArrayElementAtIndex(0);
                row.FindPropertyRelative("_element").objectReferenceValue = element;
                row.FindPropertyRelative("_multiplier").floatValue = 0.5f;
                serialized.FindProperty("_attacks.Array.data[0]._blow._startupSteps").intValue = 36;
                serialized.FindProperty("_attacks.Array.data[0]._blow._damage").floatValue = 10f;
                serialized.FindProperty("_cooldownSteps").intValue = 150;
                serialized.FindProperty("_interruptible").boolValue = true;
                serialized.FindProperty("_staggerSteps").intValue = 18;
                serialized.FindProperty("_projectileSpeed").floatValue = 6f;
                serialized.FindProperty("_standoffNearX").floatValue = 4f;
                serialized.FindProperty("_standoffFarX").floatValue = 8f;
                serialized.FindProperty("_maxSpeed").floatValue = 2.2f;
                serialized.FindProperty("_maxHealth").floatValue = 25f;
                serialized.FindProperty("_rank").intValue = 3;
                serialized.FindProperty("_xpReward").intValue = 40;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                EnemySpec spec = definition.ToRuntime();

                Assert.That(spec.Tuning.Archetype, Is.EqualTo(EnemyArchetype.Caster));
                Assert.That(spec.Tuning.Element, Is.EqualTo(element.Id),
                    "D38: the enemy's element is whatever asset it points at.");
                Assert.That(spec.Tuning.Attacks[0].StartupSteps, Is.EqualTo(36), "The telegraph.");
                Assert.That(spec.Tuning.Attacks[0].Damage, Is.EqualTo(10f));
                Assert.That(spec.Tuning.CooldownSteps, Is.EqualTo(150));
                Assert.That(spec.Tuning.StaggerSteps, Is.EqualTo(18));
                Assert.That(spec.Tuning.ProjectileSpeed, Is.EqualTo(6f));
                Assert.That(spec.Tuning.StandoffNearX, Is.EqualTo(4f));
                Assert.That(spec.Tuning.StandoffFarX, Is.EqualTo(8f));
                Assert.That(spec.Movement.MaxSpeed, Is.EqualTo(2.2f));
                Assert.That(spec.Movement.JumpSpeed, Is.EqualTo(0f), "Enemies do not jump.");
                Assert.That(spec.MaxHealth, Is.EqualTo(25f));
                Assert.That(spec.Rank, Is.EqualTo(3));
                Assert.That(spec.XpReward, Is.EqualTo(40));
                Assert.That(spec.Resistances.For(element.Id), Is.EqualTo(0.5f));
                Assert.That(spec.Resistances.For(new ElementId(1)), Is.EqualTo(1f),
                    "Elements the definition never mentions stay neutral.");
            }
            finally
            {
                Object.DestroyImmediate(definition);
                Object.DestroyImmediate(element);
            }
        }

        [Test]
        public void Every_enemy_is_drawn_and_a_slime_is_neutral_to_every_element([Values("SlimeGrunt", "SlimeRanged", "SlimeBrute", "Caster")] string name)
        {
            var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"Assets/_BattleBomb/Data/Enemies/{name}.asset");
            foreach (EnemyPose pose in new[] { definition.Rest, definition.Attacks[0].Windup, definition.Hurt })
            {
                Assert.That(pose.Back != null && pose.Front != null && pose.Face != null, Is.True, "A layer of one of its poses has no drawing.");
            }

            Assert.That(new[] { definition.Attacks[0].Windup.Face, definition.Hurt.Face }, Has.None.EqualTo(definition.Rest.Face), "Its face is its tell.");
            EnemySpec spec = definition.ToRuntime();
            for (int element = 1; name != "Caster" && element <= 4; element++)
            {
                Assert.That(spec.Tuning.Element.IsNone && spec.Resistances.For(new ElementId(element)) == 1f, Is.True,
                    "What a slime rolls must mean the same on every size, so its own data may lean no way.");
            }
        }

        [Test]
        public void A_boss_gives_its_signature_above_what_its_stage_can_drop_and_nothing_else_gives_it()
        {
            const string Data = "Assets/_BattleBomb/Data";
            var champion = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{Data}/Enemies/Champion.asset");
            Assert.That(champion.SignatureDrop.IsSignature && champion.SignatureDrop.Picture(QualityRank.Clean).Drawing != null, Is.True);

            var catalog = AssetDatabase.FindAssets("t:ItemDefinition", new[] { $"{Data}/Items" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid)).ToRuntime()).ToArray();
            Assert.That(catalog.Count(item => item.Id == champion.SignatureDrop.Id), Is.EqualTo(1), "Two items share its id.");
            float Strength(ItemSpec weapon) => weapon.BaseStats.WeaponDamage * (1f + weapon.BaseStats.SwingSpeedBonus);
            Assert.That(catalog.Where(item => item.Slot == ItemSlot.Weapon && !item.SignatureOnly).Max(Strength),
                Is.LessThan(Strength(catalog.Single(item => item.Id == champion.SignatureDrop.Id))), "A common weapon beats the boss's own.");

            QualityTable ladder = AssetDatabase.LoadAssetAtPath<QualityLadder>($"{Data}/Items/QualityLadder.asset").ToTable();
            var stage = AssetDatabase.LoadAssetAtPath<StageDefinition>($"{Data}/Chapters/Chapter1/Chapter1Stage3.asset");
            var context = new GenerationContext(stage.ToRuntime().LootProgress * (DropRoll.SpreadMin + 1f), 1, catalog, ladder, DropWeights.Default);
            var rng = new DeterministicRandom(5u);
            for (int i = 0; i < 2000; i++)
            {
                rng = ItemGenerator.Roll(rng, i % 2 == 0 ? context : context.WithForcedSlot(ItemSlot.Weapon), out ItemInstance item);
                Assert.That(item.DefinitionId, Is.Not.EqualTo(champion.SignatureDrop.Id));
                Assert.That(item.Quality, Is.LessThan(champion.SignatureFloor));
            }
        }

        [Test]
        public void Everything_an_elite_can_hold_has_a_picture_to_show_inside_it()
        {
            var slots = (ItemSlot[])typeof(SimulationDriver).GetField("EliteItemSlots", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            Assert.That(slots, Does.Contain(ItemSlot.Weapon));
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_BattleBomb/Data/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(item.Picture(QualityRank.Clean).Drawing != null || System.Array.IndexOf(slots, item.ToRuntime().Identity.Slot) < 0, Is.True, $"{item.name} has no icon.");
            }
        }

        [Test]
        public void A_fresh_definition_is_playable_without_edits()
        {
            EnemyDefinition definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            try
            {
                EnemySpec spec = definition.ToRuntime();

                Assert.That(spec.MaxHealth, Is.GreaterThan(0f));
                Assert.That(spec.Tuning.Attacks[0].StartupSteps, Is.GreaterThan(0));
                Assert.That(spec.Tuning.CooldownSteps, Is.GreaterThan(0));
                Assert.That(spec.Tuning.StaggerSteps, Is.GreaterThan(0));
                Assert.That(spec.Movement.MaxSpeed, Is.GreaterThan(0f));
                Assert.That(spec.Rank, Is.GreaterThanOrEqualTo(1));
                Assert.That(spec.Tuning.StandoffFarX, Is.GreaterThanOrEqualTo(spec.Tuning.StandoffNearX),
                    "A backwards standoff band would make the ranged archetype oscillate.");
            }
            finally
            {
                Object.DestroyImmediate(definition);
            }
        }
    }
}
