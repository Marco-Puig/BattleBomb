using BattleBomb.Core.Combat;
using BattleBomb.Core.Feel;
using NUnit.Framework;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>
    /// Light and heavy swings read differently (Michael, 2026-12-11): a light is a flat sweep from behind round
    /// to in front, a heavy a tall chop from high behind the head to the floor in front.
    /// </summary>
    public sealed class SwingStrokeTests
    {
        private static SlashArc Trail(SwingStroke stroke)
        {
            SlashArc arc = SlashArc.Begin(stroke.From, stroke.Squash);
            for (int i = 1; i <= 64; i++)
            {
                arc = arc.Swept(Mathf.Lerp(stroke.From, stroke.To, i / 64f));
            }

            return arc;
        }

        private static float TallOverWide(SwingStroke stroke)
        {
            SlashArc arc = Trail(stroke);
            Vector2 min = Vector2.positiveInfinity;
            Vector2 max = Vector2.negativeInfinity;
            for (int i = 0; i <= 64; i++)
            {
                Vector2 p = arc.Point(i / 64f, 1f);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }

            return (max.y - min.y) / (max.x - min.x);
        }

        private static float Cos(float degrees) => Mathf.Cos(degrees * Mathf.Deg2Rad);

        private static float Sin(float degrees) => Mathf.Sin(degrees * Mathf.Deg2Rad);

        [Test]
        public void Every_light_in_the_chain_is_a_flat_sweep_from_behind_round_to_in_front()
        {
            for (int position = 0; position < 3; position++)
            {
                SwingStroke light = SwingStroke.For(SwingKind.Light, position);

                Assert.That(Cos(light.From), Is.LessThan(-0.8f), $"Light {position + 1} does not start behind.");
                Assert.That(Trail(light).ForwardShare, Is.EqualTo(1f), $"Light {position + 1} does not come round to in front.");
                Assert.That(TallOverWide(light), Is.LessThan(0.3f), $"Light {position + 1}'s trail is not flat.");
            }
        }

        [Test]
        public void The_lights_in_the_chain_are_not_all_the_same_stroke()
        {
            SwingStroke a = SwingStroke.For(SwingKind.Light, 0);
            SwingStroke b = SwingStroke.For(SwingKind.Light, 1);
            SwingStroke c = SwingStroke.For(SwingKind.Light, 2);

            Assert.That(a.Equals(b) || b.Equals(c) || a.Equals(c), Is.False);
        }

        [TestCase(SwingKind.Heavy)]
        [TestCase(SwingKind.ChargeRelease)]
        public void A_heavy_is_a_tall_chop_from_high_behind_the_head_down_to_the_floor_in_front(SwingKind swing)
        {
            SwingStroke heavy = SwingStroke.For(swing, 0);

            Assert.That(heavy.Squash, Is.EqualTo(1f), "A chop is round, not a level sweep.");
            Assert.That(Sin(heavy.From), Is.GreaterThan(0.4f), "The windup is not raised.");
            Assert.That(Cos(heavy.From), Is.LessThan(0f), "The windup is not behind the head.");
            Assert.That(Sin(heavy.To), Is.LessThan(-0.3f), "The chop does not come down to the floor.");
            Assert.That(Cos(heavy.To), Is.GreaterThan(0.75f), "The chop does not land in front.");
            Assert.That(Trail(heavy).ForwardShare, Is.EqualTo(1f), "The chop does not pass in front.");
            Assert.That(TallOverWide(heavy), Is.GreaterThan(0.7f), "The chop's trail is not tall.");
        }

        [Test]
        public void The_charge_release_is_the_heavy_bigger()
        {
            SwingStroke heavy = SwingStroke.For(SwingKind.Heavy, 0);
            SwingStroke charged = SwingStroke.For(SwingKind.ChargeRelease, 0);

            Assert.That(charged.From, Is.GreaterThan(heavy.From), "It does not wind further back.");
            Assert.That(Mathf.Abs(charged.To - charged.From), Is.GreaterThan(Mathf.Abs(heavy.To - heavy.From)));
        }

        [Test]
        public void The_pop_rises_and_the_slam_points_straight_down()
        {
            SwingStroke pop = SwingStroke.For(SwingKind.Pop, 0);
            SwingStroke slam = SwingStroke.For(SwingKind.Slam, 0);

            Assert.That(Sin(pop.From), Is.LessThan(0f), "The pop starts low.");
            Assert.That(Sin(pop.To), Is.GreaterThan(0.9f), "The pop ends high.");
            Assert.That(pop.To, Is.GreaterThan(pop.From), "The pop goes up, not down.");
            Assert.That(slam.From, Is.EqualTo(-90f));
            Assert.That(slam.To, Is.EqualTo(-90f));
        }

        [Test]
        public void A_level_sweep_shortens_its_blade_as_it_comes_round_toward_the_camera()
        {
            SwingStroke light = SwingStroke.For(SwingKind.Light, 0);
            SwingStroke heavy = SwingStroke.For(SwingKind.Heavy, 0);

            Assert.That(light.Blade(180f).magnitude, Is.EqualTo(1f).Within(1e-5f), "Behind, the blade is side-on.");
            Assert.That(light.Blade(-90f).magnitude, Is.EqualTo(light.Squash).Within(1e-5f));
            Assert.That(light.Blade(-90f).y, Is.LessThan(0f), "Toward the camera the blade is drawn below the hand.");
            Assert.That(light.Blade(0f), Is.EqualTo(Vector2.right));
            Assert.That(heavy.Blade(-90f).magnitude, Is.EqualTo(1f).Within(1e-5f), "A chop never foreshortens.");
        }

        [Test]
        public void A_level_sweeps_crescent_shows_through_its_thick_middle()
        {
            SwingStroke light = SwingStroke.For(SwingKind.Light, 0);
            float middle = Mathf.InverseLerp(light.From, light.To, -90f);

            Assert.That(SlashArc.TailAlpha(middle, light.TrailSolidFrom), Is.EqualTo(1f),
                "Where the blade came round toward the camera the crescent is still faint.");
            Assert.That(SwingStroke.For(SwingKind.Heavy, 0).TrailSolidFrom, Is.EqualTo(0.7f));
        }
    }
}
