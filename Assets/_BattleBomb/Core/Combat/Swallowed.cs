using System;
using UnityEngine;

namespace BattleBomb.Core.Combat
{
    /// <summary>How an enemy holds a player it has swallowed. With no <see cref="MostSteps"/> it swallows nobody.</summary>
    [Serializable]
    public struct SwallowTuning
    {
        [Tooltip("Steps from the grab until they are inside. Nobody is out sooner.")] public int StepsIn;
        [Tooltip("How many presses let them out. The stick flicked to the other side counts as one.")] public int PressesOut;
        [Tooltip("How many presses a hit on it by their partner is worth.")] public int HitWorth;
        [Tooltip("Steps until it spits them out by itself, and its blow hurts them once more.")] public int MostSteps;
        [Tooltip("Steps nothing can hit them once they are out.")] public int GraceSteps;
        [Tooltip("Where their feet are inside it, from its own: ahead, and up.")] public Vector2 Inside;
    }

    /// <summary>A player's time inside the enemy that swallowed them: which, by its id on the wire, and 0 for none.</summary>
    public readonly struct Swallowed
    {
        private const float Flicked = 0.5f;

        public readonly int By;
        public readonly int Needed;
        public readonly int Presses;
        public readonly int Steps;

        /// <summary>Where the stick was last held over to: -1 left, 1 right, 0 nowhere yet.</summary>
        public readonly int Side;

        public Swallowed(int by, int needed, int presses = 0, int steps = 0, int side = 0)
        {
            By = by;
            Needed = needed;
            Presses = presses;
            Steps = steps;
            Side = side;
        }

        public Swallowed Step(bool pressed, float stickX)
        {
            int side = stickX > Flicked ? 1 : stickX < -Flicked ? -1 : Side;
            return new Swallowed(By, Needed, Presses + (pressed ? 1 : 0) + (side * Side < 0 ? 1 : 0), Steps + 1, side);
        }

        public Swallowed Helped(int presses) => new Swallowed(By, Needed, Presses + presses, Steps, Side);

        /// <summary>How close they are to getting out by themselves, 0 to 1.</summary>
        public float Fraction => Mathf.Clamp01((float)Presses / Needed);

        public bool IsFree => Presses >= Needed;

        public bool IsOver(in SwallowTuning swallow) => Steps >= (IsFree ? swallow.StepsIn : swallow.MostSteps);
    }
}
