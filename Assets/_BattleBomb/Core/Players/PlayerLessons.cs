using System;
using System.Collections.Generic;

namespace BattleBomb.Core.Players
{
    /// <summary>What a prompt teaches. In stage assets: never renumber, only add.</summary>
    public enum Lesson
    {
        Move = 0,
        Jump = 1,
        Light = 2,
        Heavy = 3,
        Magic = 4,
        QuickUse = 5,
        TakeLoot = 6,
        OpenChest = 7,
    }

    /// <summary>What one player could do this step.</summary>
    public readonly struct LessonMoment
    {
        public readonly bool IsGrounded;
        public readonly bool CanCast;
        public readonly bool HasQuickItem;
        public readonly bool LootInReach;
        public readonly bool ChestInReach;

        public LessonMoment(bool isGrounded, bool canCast, bool hasQuickItem, bool lootInReach, bool chestInReach)
        {
            IsGrounded = isGrounded;
            CanCast = canCast;
            HasQuickItem = hasQuickItem;
            LootInReach = lootInReach;
            ChestInReach = chestInReach;
        }
    }

    /// <summary>What one player has still to be shown: a lesson is over once they have done the thing twice themselves.</summary>
    public sealed class PlayerLessons
    {
        public const int Times = 2;

        /// <summary>This long on the move counts as having moved once.</summary>
        public const int MoveSteps = 45;

        private readonly IReadOnlyList<Lesson> _lessons;
        private readonly int[] _done = new int[Enum.GetValues(typeof(Lesson)).Length];
        private int _stepsMoved;

        public PlayerLessons(IReadOnlyList<Lesson> lessons) => _lessons = lessons;

        /// <summary>This is taught here and has yet to be done twice.</summary>
        public bool Wants(Lesson lesson)
        {
            for (int i = 0; i < _lessons.Count; i++)
            {
                if (_lessons[i] == lesson)
                {
                    return _done[(int)lesson] < Times;
                }
            }

            return false;
        }

        /// <summary>The first of the lessons still wanted that takes nothing but the player themselves, or null.</summary>
        public Lesson? Next(in LessonMoment moment)
        {
            for (int i = 0; i < _lessons.Count; i++)
            {
                Lesson lesson = _lessons[i];
                bool isPossible = lesson < Lesson.Magic || (lesson == Lesson.Magic && moment.CanCast) || (lesson == Lesson.QuickUse && moment.HasQuickItem);
                if (isPossible && Wants(lesson))
                {
                    return lesson;
                }
            }

            return null;
        }

        /// <summary>One step of theirs. Light beside loot or a chest is taking or opening, as it is in the game.</summary>
        public void Step(in PlayerCommand command, in LessonMoment moment)
        {
            if (command.Move.sqrMagnitude > 0.25f && ++_stepsMoved % MoveSteps == 0)
            {
                _done[(int)Lesson.Move]++;
            }

            Count(Lesson.Jump, command.WasPressed(CommandButtons.Jump) && moment.IsGrounded);
            Count(Lesson.Heavy, command.WasPressed(CommandButtons.Heavy));
            Count(Lesson.Magic, command.WasPressed(CommandButtons.Magic) && moment.CanCast);
            Count(Lesson.QuickUse, command.WasPressed(CommandButtons.Equipment) && moment.HasQuickItem);
            Count(
                moment.LootInReach ? Lesson.TakeLoot : moment.ChestInReach ? Lesson.OpenChest : Lesson.Light,
                command.WasPressed(CommandButtons.Light));
        }

        private void Count(Lesson lesson, bool isDone) => _done[(int)lesson] += isDone ? 1 : 0;
    }
}
