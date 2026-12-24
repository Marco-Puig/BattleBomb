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
