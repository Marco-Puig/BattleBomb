using BattleBomb.Core.Combat;
using BattleBomb.Gameplay.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>
    /// The authored roster (D46): Fire, Ice, Earth, Air as assets, each element's
    /// signature cast pinned at its paper numbers, and the character kit composing the element's
    /// press with its own aura and leap.
    /// </summary>
    public sealed class ElementRosterTests
    {
        private static ElementSpec Load(string name)
        {
            var definition = AssetDatabase.LoadAssetAtPath<ElementDefinition>(
                $"Assets/_BattleBomb/Data/Elements/{name}.asset");
            Assert.That(definition, Is.Not.Null, $"{name}.asset exists");
            return definition.ToRuntime();
        }

        [Test]
        public void The_roster_is_four_distinct_authored_elements()
        {
            ElementSpec fire = Load("Fire");
            ElementSpec ice = Load("Ice");
            ElementSpec earth = Load("Earth");
            ElementSpec air = Load("Air");

            Assert.That(fire.Id.Value, Is.EqualTo(1));
            Assert.That(ice.Id.Value, Is.EqualTo(2));
            Assert.That(earth.Id.Value, Is.EqualTo(3));
            Assert.That(air.Id.Value, Is.EqualTo(4));
            Assert.That(fire.Name, Is.EqualTo("Fire"));
            Assert.That(ice.Name, Is.EqualTo("Ice"));
            Assert.That(earth.Name, Is.EqualTo("Earth"));
            Assert.That(air.Name, Is.EqualTo("Air"));
        }

        [Test]
        public void Fire_keeps_the_line_and_the_burn()
        {
            ElementSpec fire = Load("Fire");

            Assert.That(fire.SignatureCast.IsAuthored, Is.True);
            Assert.That(fire.SignatureCast.Delivery, Is.EqualTo(CastDelivery.Hitbox));
            Assert.That(fire.SignatureCast.Attack.Damage, Is.EqualTo(22f));
            Assert.That(fire.SignatureCast.Attack.ReachX, Is.EqualTo(3.2f));
            Assert.That(fire.SignatureCast.ManaCost, Is.EqualTo(20));
            Assert.That(fire.Status.Name, Is.EqualTo("Burn"));
            Assert.That(fire.Status.DamageShare, Is.EqualTo(0.5f));
            Assert.That(fire.Status.MoveScale, Is.EqualTo(1f), "Burn never slows.");
        }

        [Test]
        public void Ice_fires_a_long_bolt_that_chills()
        {
            ElementSpec ice = Load("Ice");

            Assert.That(ice.SignatureCast.Delivery, Is.EqualTo(CastDelivery.Projectile));
            Assert.That(ice.SignatureCast.ProjectileSpeed, Is.EqualTo(14f));
            Assert.That(ice.SignatureCast.Attack.ReachX, Is.EqualTo(8f));
            Assert.That(ice.SignatureCast.Attack.Damage, Is.EqualTo(10f), "Low on purpose.");
            Assert.That(ice.SignatureCast.ManaCost, Is.EqualTo(15));
            Assert.That(ice.Status.Name, Is.EqualTo("Chill"));
            Assert.That(ice.Status.MoveScale, Is.EqualTo(0.55f).Within(1e-4f));
            Assert.That(ice.Status.DamageShare, Is.EqualTo(0f), "A chill takes speed, not health.");
            Assert.That(ice.Status.DurationSteps, Is.EqualTo(180));
        }

        [Test]
        public void Earth_erupts_a_short_wall_that_stuns()
        {
            ElementSpec earth = Load("Earth");

            Assert.That(earth.SignatureCast.Delivery, Is.EqualTo(CastDelivery.Hitbox));
            Assert.That(earth.SignatureCast.Attack.ReachX, Is.EqualTo(1.6f), "Short on purpose.");
            Assert.That(earth.SignatureCast.Attack.Damage, Is.EqualTo(30f));
            Assert.That(earth.SignatureCast.Attack.StunSteps, Is.EqualTo(45));
            Assert.That(earth.SignatureCast.ManaCost, Is.EqualTo(25));
            Assert.That(earth.Status.IsIdle, Is.True, "Earth marks nothing — its infusion empowers.");
            Assert.That(earth.InfusionCritChance, Is.EqualTo(0.10f).Within(1e-4f),
                "The Castle Crashers skull (D46 as amended), at a perfect roll.");
            Assert.That(earth.InfusionKnockback, Is.EqualTo(0f));
        }

        [Test]
        public void Air_launches_for_the_juggle()
        {
            ElementSpec air = Load("Air");

            Assert.That(air.SignatureCast.Delivery, Is.EqualTo(CastDelivery.Hitbox));
            Assert.That(air.SignatureCast.Attack.LaunchSpeed, Is.EqualTo(11f),
                "The same pop the L-L-H launcher throws.");
            Assert.That(air.SignatureCast.Attack.ReachX, Is.EqualTo(2.4f));
            Assert.That(air.SignatureCast.Attack.StunSteps, Is.EqualTo(0));
            Assert.That(air.Status.IsIdle, Is.True, "Air marks nothing — its infusion empowers.");
            Assert.That(air.InfusionKnockback, Is.EqualTo(0.25f).Within(1e-4f),
                "An Air-infused weapon shoves harder (D46 as amended), at a perfect roll.");
            Assert.That(air.InfusionCritChance, Is.EqualTo(0f));
        }

        [Test]
        public void Fire_and_ice_mark_instead_of_empowering()
        {
            ElementSpec fire = Load("Fire");
            ElementSpec ice = Load("Ice");

            Assert.That(fire.InfusionCritChance + fire.InfusionKnockback, Is.EqualTo(0f));
            Assert.That(ice.InfusionCritChance + ice.InfusionKnockback, Is.EqualTo(0f),
                "The asymmetry is deliberate: Fire and Ice mark the target, Earth and Air empower the wielder.");
        }

        /// <summary>They play alike and look different: apart from name, element and drawings, every number is the same.</summary>
        [TestCase("Ash", "Fire")]
        [TestCase("Quake", "Earth")]
        [TestCase("Frost", "Ice")]
        [TestCase("Gust", "Air")]
        public void Each_hero_casts_their_own_element_wears_their_own_drawings_and_plays_like_the_rest(string name, string element)
        {
            CharacterDefinition hero = LoadHero(name);
            MagicKit kit = hero.MagicKitToRuntime();
            ElementSpec own = Load(element);
            Assert.That((hero.DisplayName, hero.Element), Is.EqualTo((name, own.Id)));
            Assert.That((kit.Splash.Attack.Damage, kit.Splash.ManaCost), Is.EqualTo((own.SignatureCast.Attack.Damage, own.SignatureCast.ManaCost)),
                "The press slot is the element's signature (D46).");
            Assert.That(kit.Aura.IsAuthored && kit.Leap.LiftSpeed > 0f, Is.True, "The aura and the leap stay the character's.");

            foreach (HeroDrawing part in System.Enum.GetValues(typeof(HeroDrawing)))
            {
                Texture2D drawing = hero.Drawing(part);
                Assert.That(drawing != null ? drawing.name.StartsWith(name.ToLowerInvariant() + "-") : part == HeroDrawing.BackPiece, Is.True, $"{name}'s {part}.");
            }

            Assert.That(hero.Portrait != null && AssetDatabase.GetAssetPath(hero.Portrait).ToLowerInvariant().Contains(name.ToLowerInvariant()), Is.True, $"{name}'s portrait.");

            string[] mayDiffer = { "m_Name", "_displayName", "_drawings", "_portrait", "_backPieceAngle", "_element" };
            var theirs = new SerializedObject(LoadHero("Ash"));
            SerializedProperty field = new SerializedObject(hero).GetIterator();
            for (bool more = field.NextVisible(true); more; more = field.NextVisible(false))
            {
                Assert.That(System.Array.IndexOf(mayDiffer, field.name) >= 0 || SerializedProperty.DataEquals(field, theirs.FindProperty(field.propertyPath)), Is.True,
                    $"{name}'s {field.name} is not Ash's.");
            }
        }

        private static CharacterDefinition LoadHero(string name) =>
            AssetDatabase.LoadAssetAtPath<CharacterDefinition>($"Assets/_BattleBomb/Data/Characters/{name}.asset");
    }
}
