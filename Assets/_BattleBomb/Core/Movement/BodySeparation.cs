using System.Collections.Generic;
using UnityEngine;

namespace BattleBomb.Core.Movement
{
    /// <summary>
    /// Soft crowding: overlapping
    /// bodies push gently apart on X and Z so a group never stacks into one point — never Y, and
    /// never the physics engine. The push is capped low so it reads as crowding, not force, and a
    /// fast-moving body receives no push at all: knockback and the launcher must never feel
    /// cushioned. Pairs resolve in list order, so the caller's deterministic ordering is the
    /// whole determinism story (D10).
    /// </summary>
    public static class BodySeparation
    {
        /// <summary>Personal-space radius of a player, and of any body that does not author its own. Two bodies overlap
        /// when they are nearer than their two radii together. However wide a body is along the road, it is no deeper than
        /// this, so the lanes beside it stay open.</summary>
        public const float PersonalRadius = 0.45f;

        /// <summary>Largest nudge one step may apply — crowding pace, roughly 1.8 units/second.</summary>
        public const float MaxPushPerStep = 0.03f;

        /// <summary>At or above this speed a body is in flight (shove, launch) and receives nothing.</summary>
        public const float FastSpeed = 4.5f;

        /// <summary>
        /// Fills <paramref name="displacements"/> with one planar nudge per body — many are zero.
        /// Fast bodies still push others aside; they just take no push themselves. A perfectly
        /// stacked pair splits along X, lower index left, so even the degenerate case is
        /// deterministic.
        /// </summary>
        public static void Resolve(
            IReadOnlyList<Vector3> positions,
            IReadOnlyList<Vector3> velocities,
            IReadOnlyList<float> radii,
            List<Vector3> displacements)
        {
            displacements.Clear();
            for (int i = 0; i < positions.Count; i++)
            {
                displacements.Add(Vector3.zero);
            }

            for (int i = 0; i < positions.Count; i++)
            {
                for (int j = i + 1; j < positions.Count; j++)
                {
                    float dx = positions[j].x - positions[i].x;
                    float wide = radii[i] + radii[j];
                    float deep = Mathf.Min(radii[i], PersonalRadius) + Mathf.Min(radii[j], PersonalRadius);
                    float dz = (positions[j].z - positions[i].z) * (wide / deep);
                    float distance = Mathf.Sqrt(dx * dx + dz * dz);
                    float overlap = wide - distance;
                    if (overlap <= 0f)
                    {
                        continue;
                    }

                    Vector3 direction = distance > 1e-4f
                        ? new Vector3(dx / distance, 0f, dz / distance)
                        : Vector3.right;
                    float push = Mathf.Min(MaxPushPerStep, overlap * 0.5f);

                    if (velocities[i].magnitude < FastSpeed)
                    {
                        displacements[i] -= direction * push;
                    }

                    if (velocities[j].magnitude < FastSpeed)
                    {
                        displacements[j] += direction * push;
                    }
                }
            }
        }
    }
}
