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
        Talk = 10,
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

        /// <summary>There is an enemy to hit, near or far.</summary>
        public readonly bool HasFoe;

        /// <summary>Somebody to talk to is in sight, and near enough to answer.</summary>
        public readonly bool SeesTalker;
        public readonly bool TalkerInReach;

        /// <summary>How many enemies are as close as an aura reaches.</summary>
        public readonly int Foes;

        public LessonMoment(bool isGrounded, bool canCast, bool hasQuickItem, bool lootInReach, bool chestInReach, bool canAura = false, bool canLeap = false, int foes = 0, bool hasFoe = false,
            bool seesTalker = false, bool talkerInReach = false)
        {
            HasFoe = hasFoe;
            SeesTalker = seesTalker;
            TalkerInReach = talkerInReach;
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

    /// <summary>What one player has still to be shown: a lesson is over once they have done the thing themselves.
    /// One nobody answers rests, comes back once, and is then let go.</summary>
    public sealed class PlayerLessons
    {
        /// <summary>A prompt stands this long unanswered.</summary>
        public const int ShownSteps = 480;

        /// <summary>And stays away this long before its second and last time.</summary>
        public const int RestSteps = 2400;

        /// <summary>This long on the move counts as having moved.</summary>
        public const int MoveSteps = 45;

        /// <summary>An aura is taught in a crowd of this many.</summary>
        public const int Crowd = 3;

        private IReadOnlyList<Lesson> _lessons;
        private readonly bool[] _done = new bool[Enum.GetValues(typeof(Lesson)).Length];
        private readonly int[] _shown = new int[Enum.GetValues(typeof(Lesson)).Length];
        private readonly int[] _rested = new int[Enum.GetValues(typeof(Lesson)).Length];
        private int _stepsMoved;

        public PlayerLessons(IReadOnlyList<Lesson> lessons) => Teach(lessons);

        /// <summary>Another stage teaches other things. What they have done stays done, and what they have not is asked for anew.</summary>
        public void Teach(IReadOnlyList<Lesson> lessons)
        {
            _lessons = lessons;
            Array.Clear(_shown, 0, _shown.Length);
            Array.Clear(_rested, 0, _rested.Length);
        }

        /// <summary>This is taught here, has yet to be done, and is not resting.</summary>
        public bool Wants(Lesson lesson)
        {
            for (int i = 0; i < _lessons.Count; i++)
            {
                if (_lessons[i] == lesson)
                {
                    int shown = _shown[(int)lesson];
                    return !_done[(int)lesson] && (shown < ShownSteps || (_rested[(int)lesson] >= RestSteps && shown < 2 * ShownSteps));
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
                case Lesson.Light:
                    return moment.HasFoe;
                case Lesson.Talk:
                    return moment.SeesTalker;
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

        /// <summary>One more step with this prompt before them, or with none.</summary>
        public void Watch(Lesson? shown)
        {
            for (int i = 0; i < _shown.Length; i++)
            {
                _rested[i] += _shown[i] == ShownSteps ? 1 : 0;
            }

            if (shown is Lesson lesson)
            {
                _shown[(int)lesson]++;
            }
        }

        /// <summary>One step of theirs, judged by how they stood before it: a jump leaves the ground, and a last potion is gone. Light beside loot, a chest or somebody is taking, opening or talking, as it is in the game.</summary>
        public void Step(in PlayerCommand command, in LessonMoment moment)
        {
            Count(Lesson.Move, command.Move.sqrMagnitude > 0.25f && ++_stepsMoved >= MoveSteps);
            Count(Lesson.Jump, command.WasPressed(CommandButtons.Jump) && moment.IsGrounded);
            Count(Lesson.Heavy, command.WasPressed(CommandButtons.Heavy));
            bool casts = command.WasPressed(CommandButtons.Magic);
            MagicCastKind cast = MagicKit.Choose(command.Move, moment.IsGrounded);
            Count(Lesson.Magic, casts && cast == MagicCastKind.Splash && moment.CanCast);
            Count(Lesson.Aura, casts && cast == MagicCastKind.Aura && moment.CanAura);
            Count(Lesson.Leap, casts && cast == MagicCastKind.Leap && moment.CanLeap);
            Count(Lesson.QuickUse, command.WasPressed(CommandButtons.Equipment) && moment.HasQuickItem);
            Count(
                moment.LootInReach ? Lesson.TakeLoot : moment.ChestInReach ? Lesson.OpenChest : moment.TalkerInReach ? Lesson.Talk : Lesson.Light,
                command.WasPressed(CommandButtons.Light));
        }

        private void Count(Lesson lesson, bool isDone) => _done[(int)lesson] |= isDone;
    }
}
