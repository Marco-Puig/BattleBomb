using BattleBomb.Core.Players;
using NUnit.Framework;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    public sealed class PlayerLessonsTests
    {
        private static readonly LessonMoment Standing = new LessonMoment(isGrounded: true, canCast: true, hasQuickItem: true, lootInReach: false, chestInReach: false, hasFoe: true);

        private static PlayerCommand Press(CommandButtons button) => new PlayerCommand(0, Vector2.zero, button, button, CommandButtons.None);

        [Test]
        public void Each_lesson_is_over_once_done_and_the_next_one_that_can_be_done_comes_up()
        {
            var lessons = new PlayerLessons(new[] { Lesson.Move, Lesson.Light, Lesson.Magic, Lesson.QuickUse, Lesson.Jump });
            for (int step = 0; step < PlayerLessons.MoveSteps; step++)
            {
                Assert.That(lessons.Next(Standing), Is.EqualTo(Lesson.Move));
                lessons.Step(new PlayerCommand(step, Vector2.right, CommandButtons.None, CommandButtons.None, CommandButtons.None), Standing);
            }

            Assert.That(lessons.Next(Standing), Is.EqualTo(Lesson.Light));
            lessons.Step(Press(CommandButtons.Light), Standing);
            Assert.That(lessons.Next(Standing), Is.EqualTo(Lesson.Magic));

            var spent = new LessonMoment(isGrounded: false, canCast: false, hasQuickItem: false, lootInReach: false, chestInReach: false);
            Assert.That(lessons.Next(spent), Is.EqualTo(Lesson.Jump), "It asked for magic without mana, or for an item nobody has.");
            lessons.Step(Press(CommandButtons.Magic | CommandButtons.Equipment | CommandButtons.Jump), spent);
            Assert.That((lessons.Wants(Lesson.Magic), lessons.Wants(Lesson.QuickUse), lessons.Wants(Lesson.Jump)), Is.EqualTo((true, true, true)), "Something that did nothing was counted.");
            lessons.Step(Press(CommandButtons.Magic | CommandButtons.Equipment | CommandButtons.Jump), Standing);
            Assert.That(lessons.Next(Standing), Is.Null);
        }

        [Test]
        public void One_nobody_answers_rests_comes_back_once_and_is_let_go()
        {
            var lessons = new PlayerLessons(new[] { Lesson.Jump });
            int Stands(int most)
            {
                int steps = 0;
                while (steps < most && lessons.Next(Standing) is Lesson shown)
                {
                    lessons.Watch(shown);
                    steps++;
                }

                return steps;
            }

            void Rest(int steps)
            {
                for (int i = 0; i < steps; i++)
                {
                    lessons.Watch(null);
                }
            }

            Assert.That(Stands(9999), Is.EqualTo(PlayerLessons.ShownSteps));
            Rest(PlayerLessons.RestSteps - 1);
            Assert.That(lessons.Next(Standing), Is.Null, "It came straight back.");
            Rest(1);
            Assert.That(Stands(9999), Is.EqualTo(PlayerLessons.ShownSteps), "It did not come back.");
            Rest(2 * PlayerLessons.RestSteps);
            Assert.That(lessons.Next(Standing), Is.Null, "It nags.");
            lessons.Teach(new[] { Lesson.Jump });
            Assert.That(lessons.Next(Standing), Is.EqualTo(Lesson.Jump), "The next stage does not ask.");
        }

        [Test]
        public void An_aura_is_asked_for_in_a_crowd_and_a_leap_near_an_enemy_and_what_was_done_stays_done_in_the_next_stage()
        {
            LessonMoment Among(int foes, bool isGrounded = true) => new LessonMoment(isGrounded, true, false, false, false, canAura: true, canLeap: true, foes);
            var lessons = new PlayerLessons(new[] { Lesson.Magic, Lesson.Aura });
            var down = new PlayerCommand(0, Vector2.down, CommandButtons.Magic, CommandButtons.Magic, CommandButtons.None);
            lessons.Step(down, Among(0));
            lessons.Step(Press(CommandButtons.Magic), Among(0, isGrounded: false));
            Assert.That((lessons.Wants(Lesson.Magic), lessons.Wants(Lesson.Aura)), Is.EqualTo((true, false)));
            lessons.Teach(new[] { Lesson.Leap, Lesson.Aura });
            Assert.That(lessons.Next(Among(PlayerLessons.Crowd)), Is.Null, "The next stage began the count again.");

            lessons = new PlayerLessons(new[] { Lesson.Leap, Lesson.Aura });
            Assert.That((lessons.Next(Among(0)), lessons.Next(Among(1))), Is.EqualTo(((Lesson?)null, (Lesson?)Lesson.Leap)));
            lessons.Teach(new[] { Lesson.Aura });
            Assert.That((lessons.Next(Among(PlayerLessons.Crowd - 1)), lessons.Next(Among(PlayerLessons.Crowd))), Is.EqualTo(((Lesson?)null, (Lesson?)Lesson.Aura)));
        }

        [Test]
        public void Light_beside_loot_a_chest_or_somebody_is_taking_opening_or_talking_and_not_a_swing()
        {
            var lessons = new PlayerLessons(new[] { Lesson.Light, Lesson.Talk });
            var beside = new LessonMoment(true, true, false, false, false, seesTalker: true, talkerInReach: true);
            Assert.That((lessons.Next(beside), lessons.Next(new LessonMoment(true, true, false, false, false))), Is.EqualTo(((Lesson?)Lesson.Talk, (Lesson?)null)), "It asked for a swing at nobody.");
            lessons.Step(Press(CommandButtons.Light), beside);
            Assert.That((lessons.Wants(Lesson.Talk), lessons.Wants(Lesson.Light)), Is.EqualTo((false, true)));

            lessons = new PlayerLessons(new[] { Lesson.Light, Lesson.TakeLoot, Lesson.OpenChest });
            lessons.Step(Press(CommandButtons.Light), new LessonMoment(true, true, false, lootInReach: true, chestInReach: true));
            Assert.That((lessons.Wants(Lesson.TakeLoot), lessons.Wants(Lesson.OpenChest), lessons.Wants(Lesson.Light)), Is.EqualTo((false, true, true)));
            Assert.That(lessons.Wants(Lesson.Heavy), Is.False, "It taught what the stage does not list.");
        }
    }
}
