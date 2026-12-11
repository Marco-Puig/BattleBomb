using BattleBomb.Core.Combat;
using UnityEngine;

namespace BattleBomb.Core.Feel
{
    /// <summary>
    /// The path a swing's blade takes round the shoulder, shared by the puppet that poses it and the trail that
    /// draws it (Michael, 2026-12-11). Angles are <see cref="SlashArc"/>'s, measured round a path of the stroke's
    /// squash. A light is a level sweep at chest height seen from the side and a little above: it comes round from
    /// behind, dips a little toward the camera, foreshortening as it does, and ends in front; the chain's three
    /// differ in height. A heavy is a round chop from high behind the head down until the blade meets the floor in
    /// front, and the charge release is the same chop, bigger. The pop rises; the slam points straight down.
    /// The knight is small against the sword (the shoulder sits under half a blade's length off the floor) and the
    /// helmet is as big as the blade, so a chop meets the floor not far below level, a level sweep only dips a
    /// little before it would, and a windup cocks the blade back over the shoulder, where the helmet cannot hide it.
    /// </summary>
    public readonly struct SwingStroke
    {
        /// <summary>Where the windup holds the blade.</summary>
        public readonly float From;

        /// <summary>Where the strike carries it.</summary>
        public readonly float To;

        /// <summary>The path's height over its width: 1 round, below 1 a level sweep.</summary>
        public readonly float Squash;

        /// <summary>
        /// How far along its trail turns solid. A level sweep's crescent is thickest in the middle of its path, where
        /// it comes round toward the camera, so it shows from three tenths; a round chop's tail fades over seven.
        /// </summary>
        public float TrailSolidFrom => Squash < 1f ? 0.3f : 0.7f;

        public SwingStroke(float from, float to, float squash)
        {
            From = from;
            To = to;
            Squash = squash;
        }

        public static SwingStroke For(SwingKind swing, int lightInChain)
        {
            switch (swing)
            {
                case SwingKind.Light:
                    switch (lightInChain % 3)
                    {
                        case 0: return new SwingStroke(-165f, 20f, 0.22f);
                        case 1: return new SwingStroke(-150f, 60f, 0.26f);
                        default: return new SwingStroke(-180f, 10f, 0.26f);
                    }

                case SwingKind.Heavy: return new SwingStroke(145f, -22f, 1f);
                case SwingKind.ChargeRelease: return new SwingStroke(155f, -30f, 1f);
                case SwingKind.Pop: return new SwingStroke(-30f, 100f, 1f);
                case SwingKind.Slam: return new SwingStroke(-90f, -90f, 1f);
                default: return new SwingStroke(0f, 0f, 1f);
            }
        }

        /// <summary>
        /// The blade as drawn at <paramref name="angle"/> along the path: its direction, and as its length the share
        /// of the blade still seen, short where a level sweep points it at the camera.
        /// </summary>
        public Vector2 Blade(float angle)
        {
            float radians = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Squash * Mathf.Sin(radians));
        }
    }
}
