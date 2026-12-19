using System.Collections.Generic;
using BattleBomb.Core.Movement;
using NUnit.Framework;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>
    /// The soft crowding seam: gentle, capped, planar, deterministic — and never a
    /// cushion against knockback or the launcher.
    /// </summary>
    public sealed class BodySeparationTests
    {
        private static List<Vector3> Resolve(List<Vector3> positions, List<Vector3> velocities, params float[] radii)
        {
            var displacements = new List<Vector3>();
            BodySeparation.Resolve(
                positions, velocities,
                radii.Length > 0 ? radii : positions.ConvertAll(_ => BodySeparation.PersonalRadius).ToArray(), displacements);
            return displacements;
        }

        private static List<Vector3> AtRest(int count)
        {
            var velocities = new List<Vector3>();
            for (int i = 0; i < count; i++)
            {
                velocities.Add(Vector3.zero);
            }

            return velocities;
        }

        [Test]
        public void Overlapping_bodies_push_apart()
        {
            var positions = new List<Vector3> { new Vector3(0f, 0f, 0f), new Vector3(0.4f, 0f, 0f) };

            var displacements = Resolve(positions, AtRest(2));

            Assert.That(displacements[0].x, Is.Negative);
            Assert.That(displacements[1].x, Is.Positive);
        }

        [Test]
        public void A_pile_of_players_parts_by_exactly_the_recorded_steps()
        {
            var positions = new List<Vector3>
            {
                new Vector3(0.1f, 0f, 0.2f), new Vector3(0.96f, 0f, 0.37f), new Vector3(0.5f, 0f, -0.6f), new Vector3(-0.3f, 0f, 0.7f),
            };

            Assert.That(Resolve(positions, AtRest(4)), Is.EqualTo(new[]
            {
                new Vector3(0.00603709463f, 0f, -0.0231987163f), new Vector3(0.0114576416f, 0f, 0.002264883f),
                new Vector3(0.00124611508f, 0f, -0.00249223015f), new Vector3(-0.0187408514f, 0f, 0.0234260634f),
            }), "Recorded while every body was one size: one of that size must still part to the last digit.");
        }

        [Test]
        public void A_wide_body_is_given_more_room_and_a_small_one_less()
        {
            List<Vector3> Apart(float x, float z = 0f) => new List<Vector3> { Vector3.zero, new Vector3(x, 0f, z) };
            Assert.That(Resolve(Apart(1f), AtRest(2), 0.9f, 0.45f)[1].x, Is.Positive);
            Assert.That(Resolve(Apart(0.8f), AtRest(2), 0.3f, 0.45f)[1].x, Is.Zero);
            Assert.That(Resolve(Apart(0f, 0.8f), AtRest(2), 1.7f, 0.45f)[1].z, Is.Positive);
            Assert.That(Resolve(Apart(0f, 0.95f), AtRest(2), 1.7f, 0.45f)[1].z, Is.Zero, "However wide, it is no deeper than a player: the next lane stays open.");
        }

        [Test]
        public void Separated_bodies_stay_put()
        {
            var positions = new List<Vector3> { Vector3.zero, new Vector3(2f, 0f, 0f) };

            var displacements = Resolve(positions, AtRest(2));

            Assert.That(displacements[0], Is.EqualTo(Vector3.zero));
            Assert.That(displacements[1], Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void The_push_never_exceeds_its_cap()
        {
            var positions = new List<Vector3> { Vector3.zero, new Vector3(0.05f, 0f, 0f) };

            var displacements = Resolve(positions, AtRest(2));

            Assert.That(displacements[0].magnitude, Is.LessThanOrEqualTo(BodySeparation.MaxPushPerStep + 1e-5f));
            Assert.That(displacements[1].magnitude, Is.LessThanOrEqualTo(BodySeparation.MaxPushPerStep + 1e-5f));
        }

        [Test]
        public void Height_is_never_touched()
        {
            var positions = new List<Vector3> { new Vector3(0f, 1.5f, 0f), new Vector3(0.3f, 0f, 0.2f) };

            var displacements = Resolve(positions, AtRest(2));

            Assert.That(displacements[0].y, Is.Zero);
            Assert.That(displacements[1].y, Is.Zero);
        }

        [Test]
        public void A_fast_body_receives_no_push_but_still_gives_one()
        {
            var positions = new List<Vector3> { Vector3.zero, new Vector3(0.4f, 0f, 0f) };
            var velocities = new List<Vector3> { new Vector3(8f, 0f, 0f), Vector3.zero };

            var displacements = Resolve(positions, velocities);

            Assert.That(displacements[0], Is.EqualTo(Vector3.zero), "the shoved body is never cushioned");
            Assert.That(displacements[1].x, Is.Positive, "the crowd still parts around it");
        }

        [Test]
        public void A_launched_body_is_also_left_alone()
        {
            var positions = new List<Vector3> { Vector3.zero, new Vector3(0.4f, 0f, 0f) };
            var velocities = new List<Vector3> { new Vector3(0f, 6f, 0f), Vector3.zero };

            var displacements = Resolve(positions, velocities);

            Assert.That(displacements[0], Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void Perfectly_stacked_bodies_split_deterministically()
        {
            var positions = new List<Vector3> { Vector3.zero, Vector3.zero };

            var first = Resolve(positions, AtRest(2));
            var second = Resolve(positions, AtRest(2));

            Assert.That(first[0].x, Is.Negative);
            Assert.That(first[1].x, Is.Positive);
            Assert.That(first[0], Is.EqualTo(second[0]));
            Assert.That(first[1], Is.EqualTo(second[1]));
        }

        [Test]
        public void A_pile_spreads_outward()
        {
            var positions = new List<Vector3>
            {
                new Vector3(-0.3f, 0f, 0f),
                new Vector3(0f, 0f, 0f),
                new Vector3(0.3f, 0f, 0f),
            };

            var displacements = Resolve(positions, AtRest(3));

            Assert.That(displacements[0].x, Is.Negative, "the left edge moves left");
            Assert.That(displacements[2].x, Is.Positive, "the right edge moves right");
            Assert.That(Mathf.Abs(displacements[1].x), Is.LessThan(1e-5f), "the middle is squeezed evenly");
        }
    }
}
