using BattleBomb.Core.Players;
using NUnit.Framework;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    public sealed class PlayerLessonsTests
    {
        private static readonly LessonMoment Standing = new LessonMoment(isGrounded: true, canCast: true, hasQuickItem: true, lootInReach: false, chestInReach: false);

        private static PlayerCommand Press(CommandButtons button) => new PlayerCommand(0, Vector2.zero, button, button, CommandButtons.None);

        [Test]
        public void Each_lesson_is_over_after_twice_and_the_next_one_that_can_be_done_comes_up()
        {
            var lessons = new PlayerLessons(new[] { Lesson.Move, Lesson.Light, Lesson.Magic, Lesson.QuickUse, Lesson.Jump });
            for (int step = 0; step < PlayerLessons.MoveSteps * PlayerLessons.Times; step++)
            {
                Assert.That(lessons.Next(Standing), Is.EqualTo(Lesson.Move));
                lessons.Step(new PlayerCommand(step, Vector2.right, CommandButtons.None, CommandButtons.None, CommandButtons.None), Standing);
            }

            lessons.Step(Press(CommandButtons.Light), Standing);
            Assert.That(lessons.Next(Standing), Is.EqualTo(Lesson.Light), "Once was enough.");
            lessons.Step(Press(CommandButtons.Light), Standing);
            Assert.That(lessons.Next(Standing), Is.EqualTo(Lesson.Magic));

            var spent = new LessonMoment(isGrounded: false, canCast: false, hasQuickItem: false, lootInReach: false, chestInReach: false);
            Assert.That(lessons.Next(spent), Is.EqualTo(Lesson.Jump), "It asked for magic without mana, or for an item nobody has.");
            for (int press = 0; press < PlayerLessons.Times; press++)
            {
                lessons.Step(Press(CommandButtons.Magic | CommandButtons.Equipment | CommandButtons.Jump), spent);
            }

            Assert.That((lessons.Wants(Lesson.Magic), lessons.Wants(Lesson.QuickUse), lessons.Wants(Lesson.Jump)), Is.EqualTo((true, true, true)), "Something that did nothing was counted.");
            for (int press = 0; press < PlayerLessons.Times; press++)
            {
                lessons.Step(Press(CommandButtons.Magic | CommandButtons.Equipment | CommandButtons.Jump), Standing);
            }

            Assert.That(lessons.Next(Standing), Is.Null);
        }

        [Test]
        public void An_aura_is_asked_for_in_a_crowd_and_a_leap_near_an_enemy_and_what_was_done_stays_done_in_the_next_stage()
        {
            LessonMoment Among(int foes, bool isGrounded = true) => new LessonMoment(isGrounded, true, false, false, false, canAura: true, canLeap: true, foes);
            var lessons = new PlayerLessons(new[] { Lesson.Magic, Lesson.Aura });
            var down = new PlayerCommand(0, Vector2.down, CommandButtons.Magic, CommandButtons.Magic, CommandButtons.None);
            for (int press = 0; press < PlayerLessons.Times; press++)
            {
                Assert.That(lessons.Next(Among(PlayerLessons.Crowd)), Is.EqualTo(Lesson.Magic), "An aura counted as the plain cast.");
                lessons.Step(down, Among(0));
                lessons.Step(Press(CommandButtons.Magic), Among(0, isGrounded: false));
            }

            Assert.That((lessons.Wants(Lesson.Magic), lessons.Wants(Lesson.Aura)), Is.EqualTo((true, false)));
            lessons.Teach(new[] { Lesson.Leap, Lesson.Aura });
            Assert.That(lessons.Next(Among(PlayerLessons.Crowd)), Is.Null, "The next stage began the count again.");

            lessons = new PlayerLessons(new[] { Lesson.Leap, Lesson.Aura });
            Assert.That((lessons.Next(Among(0)), lessons.Next(Among(1))), Is.EqualTo(((Lesson?)null, (Lesson?)Lesson.Leap)));
            lessons.Teach(new[] { Lesson.Aura });
            Assert.That((lessons.Next(Among(PlayerLessons.Crowd - 1)), lessons.Next(Among(PlayerLessons.Crowd))), Is.EqualTo(((Lesson?)null, (Lesson?)Lesson.Aura)));
        }

        [Test]
        public void Light_beside_loot_or_a_chest_is_taking_or_opening_and_not_a_swing()
        {
            var lessons = new PlayerLessons(new[] { Lesson.Light, Lesson.TakeLoot, Lesson.OpenChest });
            for (int press = 0; press < PlayerLessons.Times; press++)
            {
                lessons.Step(Press(CommandButtons.Light), new LessonMoment(true, true, false, lootInReach: true, chestInReach: true));
            }

            Assert.That((lessons.Wants(Lesson.TakeLoot), lessons.Wants(Lesson.OpenChest), lessons.Wants(Lesson.Light)), Is.EqualTo((false, true, true)));
            Assert.That(lessons.Wants(Lesson.Heavy), Is.False, "It taught what the stage does not list.");
        }
    }
}
