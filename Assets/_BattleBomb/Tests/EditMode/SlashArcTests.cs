using BattleBomb.Core.Feel;
using NUnit.Framework;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    public sealed class SlashArcTests
    {
        [TestCase(1.6f)]
        [TestCase(2.0f)]
        public void A_swing_through_level_reaches_exactly_as_far_as_the_attack(float reach)
        {
            const float shoulder = 0.19f;
            SlashArc arc = SlashArc.Begin(120f).Swept(60f).Swept(0f).Swept(-60f);

            float shown = shoulder + SlashArc.Outer(reach, shoulder) * arc.ForwardShare;

            Assert.That(shown, Is.EqualTo(reach).Within(1e-4f));
        }

        [Test]
        public void A_swing_that_stops_short_of_level_reaches_only_as_far_as_its_blade()
        {
            SlashArc arc = SlashArc.Begin(150f).Swept(100f);

            Assert.That(arc.ForwardShare, Is.EqualTo(Mathf.Cos(100f * Mathf.Deg2Rad)).Within(1e-5f));
        }

        [Test]
        public void A_blade_that_springs_back_does_not_pull_its_trail_in()
        {
            SlashArc arc = SlashArc.Begin(120f).Swept(30f).Swept(-60f).Swept(-20f);

            Assert.That(arc.HeadAngle, Is.EqualTo(-60f).Within(1e-4f));
        }

        [Test]
        public void A_blade_crossing_behind_the_back_is_followed_the_short_way_round()
        {
            SlashArc arc = SlashArc.Begin(170f).Swept(-170f);

            Assert.That(arc.Sweep, Is.EqualTo(20f).Within(1e-4f));
            Assert.That(arc.ForwardShare, Is.LessThan(0f), "A swing behind the back reaches nothing ahead.");
        }

        [Test]
        public void The_tail_is_clear_and_the_blade_end_is_solid()
        {
            Assert.That(SlashArc.TailAlpha(0f), Is.EqualTo(0f));
            Assert.That(SlashArc.TailAlpha(0.35f), Is.GreaterThan(0f).And.LessThan(1f));
            Assert.That(SlashArc.TailAlpha(0.7f), Is.EqualTo(1f));
            Assert.That(SlashArc.TailAlpha(1f), Is.EqualTo(1f));
        }

        [Test]
        public void The_band_runs_from_the_hilt_out_to_the_reach()
        {
            SlashArc arc = SlashArc.Begin(90f).Swept(-30f);
            float outer = SlashArc.Outer(1.6f, 0.2f);
            float inner = SlashArc.Inner(0.3f, outer);

            Assert.That(arc.Point(0.5f, inner).magnitude, Is.EqualTo(0.3f).Within(1e-5f));
            Assert.That(arc.Point(0.5f, outer).magnitude, Is.EqualTo(1.4f).Within(1e-5f));
            Assert.That(arc.Point(0f, outer).y, Is.EqualTo(1.4f).Within(1e-5f), "The tail is where the swing began.");
        }

        [Test]
        public void A_tail_can_be_asked_to_turn_solid_sooner()
        {
            Assert.That(SlashArc.TailAlpha(0f, 0.3f), Is.EqualTo(0f));
            Assert.That(SlashArc.TailAlpha(0.3f, 0.3f), Is.EqualTo(1f));
            Assert.That(SlashArc.TailAlpha(0.3f), Is.LessThan(1f), "The default still fades over seven tenths.");
        }

        [Test]
        public void An_arc_begun_without_a_squash_is_round()
        {
            Assert.That(SlashArc.Begin(10f).Squash, Is.EqualTo(1f));
        }

        [Test]
        public void A_flattened_swing_is_as_wide_as_a_round_one_and_only_its_squash_as_tall()
        {
            SlashArc arc = SlashArc.Begin(-180f, 0.4f).Swept(-90f).Swept(0f);

            Assert.That(arc.Squash, Is.EqualTo(0.4f), "Sweeping lost the squash.");
            Assert.That(arc.Point(0f, 1f).x, Is.EqualTo(-1f).Within(1e-5f), "The tail is behind the shoulder.");
            Assert.That(arc.Point(1f, 1f).x, Is.EqualTo(1f).Within(1e-5f), "The blade end is in front of it.");
            Assert.That(arc.Point(0.5f, 1f).y, Is.EqualTo(-0.4f).Within(1e-5f), "The middle dips only the squash.");
            Assert.That(arc.ForwardShare, Is.EqualTo(1f), "A flat sweep still reaches all the way ahead.");
        }

        [Test]
        public void A_blade_on_a_flattened_path_is_measured_round_that_path()
        {
            Vector2 thirty = new Vector2(Mathf.Cos(30f * Mathf.Deg2Rad), 0.4f * Mathf.Sin(30f * Mathf.Deg2Rad));

            Assert.That(SlashArc.AngleOf(new Vector2(0f, -0.4f), 0.4f), Is.EqualTo(-90f).Within(1e-4f));
            Assert.That(SlashArc.AngleOf(thirty * 1.3f, 0.4f), Is.EqualTo(30f).Within(1e-3f));
            Assert.That(SlashArc.AngleOf(new Vector2(0f, 1f), 1f), Is.EqualTo(90f).Within(1e-4f));
        }

        [Test]
        public void A_shoulder_already_past_the_reach_still_draws_a_band()
        {
            float outer = SlashArc.Outer(0.1f, 0.3f);
            float inner = SlashArc.Inner(0.3f, outer);

            Assert.That(outer, Is.GreaterThan(inner));
            Assert.That(inner, Is.GreaterThanOrEqualTo(0f));
        }
    }
}
