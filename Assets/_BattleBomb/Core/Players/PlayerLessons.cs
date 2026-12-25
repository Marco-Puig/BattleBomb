using System;
using System.Collections.Generic;
using BattleBomb.Core.Combat;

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
        Aura = 8,
        Leap = 9,
    }

    /// <summary>What one player could do this step.</summary>
    public readonly struct LessonMoment
    {
        public readonly bool IsGrounded;
        public readonly bool CanCast;
        public readonly bool HasQuickItem;
        public readonly bool LootInReach;
        public readonly bool ChestInReach;
        public readonly bool CanAura;
        public readonly bool CanLeap;

        /// <summary>How many enemies are as close as an aura reaches.</summary>
        public readonly int Foes;

        public LessonMoment(bool isGrounded, bool canCast, bool hasQuickItem, bool lootInReach, bool chestInReach, bool canAura = false, bool canLeap = false, int foes = 0)
        {
            CanAura = canAura;
            CanLeap = canLeap;
            Foes = foes;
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

        /// <summary>An aura is taught in a crowd of this many.</summary>
        public const int Crowd = 3;

        private IReadOnlyList<Lesson> _lessons;
        private readonly int[] _done = new int[Enum.GetValues(typeof(Lesson)).Length];
        private int _stepsMoved;

        public PlayerLessons(IReadOnlyList<Lesson> lessons) => Teach(lessons);

        /// <summary>Another stage teaches other things. What they have done stays done.</summary>
        public void Teach(IReadOnlyList<Lesson> lessons) => _lessons = lessons;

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
                if (IsTheMoment(lesson, moment) && Wants(lesson))
                {
                    return lesson;
                }
            }

            return null;
        }

        private static bool IsTheMoment(Lesson lesson, in LessonMoment moment)
        {
            switch (lesson)
            {
                case Lesson.Magic:
                    return moment.CanCast;
                case Lesson.QuickUse:
                    return moment.HasQuickItem;
                case Lesson.TakeLoot:
                case Lesson.OpenChest:
                    return false;
                case Lesson.Aura:
                    return moment.CanAura && moment.Foes >= Crowd;
                case Lesson.Leap:
                    return moment.CanLeap && moment.Foes > 0;
                default:
                    return true;
            }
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
            bool casts = command.WasPressed(CommandButtons.Magic);
            MagicCastKind cast = MagicKit.Choose(command.Move, moment.IsGrounded);
            Count(Lesson.Magic, casts && cast == MagicCastKind.Splash && moment.CanCast);
            Count(Lesson.Aura, casts && cast == MagicCastKind.Aura && moment.CanAura);
            Count(Lesson.Leap, casts && cast == MagicCastKind.Leap && moment.CanLeap);
            Count(Lesson.QuickUse, command.WasPressed(CommandButtons.Equipment) && moment.HasQuickItem);
            Count(
                moment.LootInReach ? Lesson.TakeLoot : moment.ChestInReach ? Lesson.OpenChest : Lesson.Light,
                command.WasPressed(CommandButtons.Light));
        }

        private void Count(Lesson lesson, bool isDone) => _done[(int)lesson] += isDone ? 1 : 0;
    }
}
