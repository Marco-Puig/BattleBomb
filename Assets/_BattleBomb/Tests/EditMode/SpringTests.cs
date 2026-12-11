using BattleBomb.Core.Feel;
using NUnit.Framework;

namespace BattleBomb.Tests.EditMode
{
    public sealed class SpringTests
    {
        private const float Stiffness = 420f;
        private const float Damping = 13f;

        private static Spring Run(Spring spring, float target, float seconds, float frame)
        {
            for (float t = 0f; t < seconds - 1e-5f; t += frame)
            {
                spring = spring.Step(target, Stiffness, Damping, frame);
            }

            return spring;
        }

        [Test]
        public void A_spring_resting_on_its_target_stays_there()
        {
            Spring spring = Run(Spring.At(1f), 1f, 1f, 1f / 60f);

            Assert.That(spring.Value, Is.EqualTo(1f));
            Assert.That(spring.Velocity, Is.EqualTo(0f));
        }

        [Test]
        public void A_kicked_spring_overshoots_then_settles()
        {
            Spring spring = new Spring(0.85f, 5f);
            float peak = spring.Value;
            for (int i = 0; i < 60; i++)
            {
                spring = spring.Step(1f, Stiffness, Damping, 1f / 60f);
                peak = System.Math.Max(peak, spring.Value);
            }

            Assert.That(peak, Is.GreaterThan(1.08f), "The pop never overshot.");
            Assert.That(peak, Is.LessThan(1.2f), "The pop overshot wildly.");
            Assert.That(spring.Value, Is.EqualTo(1f).Within(0.01f), "The pop had not settled after a second.");
        }

        [Test]
        public void It_moves_the_same_at_any_frame_rate()
        {
            Spring kicked = new Spring(0.85f, 5f);

            float at30 = Run(kicked, 1f, 0.2f, 1f / 30f).Value;
            float at60 = Run(kicked, 1f, 0.2f, 1f / 60f).Value;
            float at144 = Run(kicked, 1f, 0.2f, 1f / 144f).Value;

            Assert.That(at30, Is.EqualTo(at60).Within(0.02f));
            Assert.That(at144, Is.EqualTo(at60).Within(0.02f));
        }

        [Test]
        public void A_long_frame_does_not_fling_it()
        {
            Spring spring = new Spring(0.85f, 5f).Step(1f, Stiffness, Damping, 0.5f);

            Assert.That(spring.Value, Is.InRange(0.8f, 1.2f));
        }

        [Test]
        public void A_kick_adds_to_the_velocity_it_already_has()
        {
            Spring spring = new Spring(0f, 2f).Kicked(3f);

            Assert.That(spring.Value, Is.EqualTo(0f));
            Assert.That(spring.Velocity, Is.EqualTo(5f));
        }
    }
}
