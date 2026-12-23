using System.Collections.Generic;
using UnityEngine;

namespace CluckWars.Gameplay
{
    /// <summary>
    /// The Restock comeback event (BL-343): only the shared piles get food back, the centre pile more than the contested ones,
    /// the personal piles nothing. The amounts are <see cref="MatchConfigSO"/> data. Pure; <c>GameManager</c>, the match
    /// simulator and the farm simulator all call it.
    /// </summary>
    public static class RestockRules
    {
        /// <summary>Food one pile gets back.</summary>
        public static float AmountFor(bool isCentre, bool isPersonal, float contested, float centre) =>
            isCentre ? centre : isPersonal ? 0f : contested;

        /// <summary>
        /// Marks the personal piles: for each base, the nearest candidate pile by planar distance. A live pile carries no
        /// kind of its own (only the centre one is flagged), and the doorstep pile is the one next to a base by design.
        /// <paramref name="candidates"/> is false for the centre and the event pile, which are never personal.
        /// </summary>
        public static void MarkPersonal(IReadOnlyList<Vector3> piles, IReadOnlyList<bool> candidates, IReadOnlyList<Vector3> bases, bool[] personal)
        {
            for (int p = 0; p < piles.Count; p++) personal[p] = false;
            for (int b = 0; b < bases.Count; b++)
            {
                int nearest = -1;
                float best = float.MaxValue;
                for (int p = 0; p < piles.Count; p++)
                {
                    if (!candidates[p]) continue;
                    Vector3 d = piles[p] - bases[b];
                    float sqr = d.x * d.x + d.z * d.z;
                    if (sqr < best) { best = sqr; nearest = p; }
                }
                if (nearest >= 0) personal[nearest] = true;
            }
        }
    }
}
