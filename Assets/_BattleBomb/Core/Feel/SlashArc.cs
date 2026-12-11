using UnityEngine;

namespace BattleBomb.Core.Feel
{
    /// <summary>
    /// A sword trail's shape (EFFECTS "Weapon trails"): a band round the swinging shoulder, from where the
    /// blade was when the hit went live to where it is now. Its outer edge is set by the attack's reach, so the
    /// trail shows what the simulation hits with; where the drawing and the hitbox disagree, the hitbox wins.
    /// Angles are degrees in the facing-right frame: 0 straight ahead, 90 straight up.
    /// </summary>
    public readonly struct SlashArc
    {
        private const float Thinnest = 0.1f;

        public readonly float StartAngle;
        public readonly float HeadAngle;

        private SlashArc(float start, float head)
        {
            StartAngle = start;
            HeadAngle = head;
        }

        public float Sweep => HeadAngle - StartAngle;

        public static SlashArc Begin(float angle) => new SlashArc(angle, angle);

        /// <summary>
        /// The blade has moved to <paramref name="angle"/>. The head follows it the short way round, and only
        /// ever further along the swing, so a blade that springs back does not pull its trail in after it.
        /// </summary>
        public SlashArc Swept(float angle)
        {
            float next = Mathf.Clamp(HeadAngle + Mathf.DeltaAngle(HeadAngle, angle) - StartAngle, -360f, 360f);
            return Mathf.Abs(next) > Mathf.Abs(Sweep) ? new SlashArc(StartAngle, StartAngle + next) : this;
        }

        /// <summary>
        /// The outer radius that puts the band's farthest point exactly at the attack's reach, measured from the
        /// attacker's centre, for a shoulder <paramref name="shoulderForward"/> ahead of that centre.
        /// </summary>
        public static float Outer(float reach, float shoulderForward) => Mathf.Max(reach - shoulderForward, Thinnest);

        /// <summary>The inner radius: down toward the hilt, never closer to the edge than the thinnest band.</summary>
        public static float Inner(float hilt, float outer) => Mathf.Clamp(hilt, 0f, outer - Thinnest);

        /// <summary>
        /// How far ahead of the shoulder the band's outer edge reaches, as a share of its radius: 1 when the
        /// swing passes straight ahead, otherwise the nearer of its two ends.
        /// </summary>
        public float ForwardShare
        {
            get
            {
                float low = Mathf.Min(StartAngle, HeadAngle);
                float high = Mathf.Max(StartAngle, HeadAngle);
                if (Mathf.Floor(high / 360f) * 360f >= low)
                {
                    return 1f;
                }

                return Mathf.Max(Mathf.Cos(StartAngle * Mathf.Deg2Rad), Mathf.Cos(HeadAngle * Mathf.Deg2Rad));
            }
        }

        /// <summary>A point on the band: <paramref name="along"/> 0 where the swing began to 1 at the blade.</summary>
        public Vector2 Point(float along, float radius)
        {
            float angle = (StartAngle + Sweep * along) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        /// <summary>The tail fades in: clear where the swing began, solid from seven tenths of the way to the blade.</summary>
        public static float TailAlpha(float along) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(along / 0.7f));
    }
}
