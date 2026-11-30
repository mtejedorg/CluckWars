using System;
using System.Collections.Generic;

namespace CluckWars.Gameplay
{
    /// <summary>
    /// The picking rules behind <c>GameManager</c>'s round-end snapshot: which actor owns each
    /// claimed base, and which actor is the local human. Plain tuples in, so the rules are tested
    /// without a runner; <c>GameManager.CaptureEndSnapshot</c> only gathers the live values.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    ///   <item><b>One row per claimed base</b>, in input order, whatever the chickens are doing.</item>
    ///   <item><b>Decoys never own a base and are never the local actor.</b> A Doppelganger decoy
    ///   can stand at its caster's corner and shares its caster's input authority (the
    ///   <c>MatchCamera.FindLocalChicken</c> rule), so without <c>!isDecoy</c> either pick could land
    ///   on the decoy — depending only on list order.</item>
    ///   <item><b>An orphaned base keeps its row</b> with <see cref="MatchActorId.None"/> and a null
    ///   role: a player who left mid-round still banked that total, and everyone else's placement
    ///   has to count it. Such a row is never an actor's bucket.</item>
    ///   <item><b>Kit, automation and winner ride on the row.</b> A row's kit and automation come from the
    ///   chicken that owns the base; its winner flag is "the base's corner is the game's winner corner".
    ///   An orphaned row has no kit and is not automated.</item>
    ///   <item><b>No local actor</b> (the human left, or none exists on this peer) gives
    ///   <see cref="MatchActorId.None"/>.</item>
    /// </list>
    /// </remarks>
    public static class RoundSnapshotSelector
    {
        /// <param name="claimedBases">Every claimed base: its corner and its banked total.</param>
        /// <param name="liveChickens">Every spawned chicken, decoys included: home corner, decoy flag,
        /// whether this peer has input authority over it, its actor id, its role key, its kit key and
        /// whether the game (not a person) drives it.</param>
        /// <param name="winnerCorner">The corner the game declared the winner (<c>GameManager.WinnerCorner</c>),
        /// or a negative value when it named none. The winner is a fact of the GameManager, written in the same
        /// tick as the state, so it is read as given, never derived from the totals.</param>
        /// <returns>The rows for <see cref="RoundStandingsBuilder"/> and the local human's actor id.</returns>
        public static (List<(int actorId, string roleKey, float total, string variantKey, bool isAutomated, bool isGameWinner)> rows, int localActorId) Select(
            IReadOnlyList<(int corner, float total)> claimedBases,
            IReadOnlyList<(int corner, bool isDecoy, bool isLocal, int actorId, string roleKey, string variantKey, bool isAutomated)> liveChickens,
            int winnerCorner)
        {
            if (claimedBases == null) throw new ArgumentNullException(nameof(claimedBases));
            if (liveChickens == null) throw new ArgumentNullException(nameof(liveChickens));

            var rows = new List<(int actorId, string roleKey, float total, string variantKey, bool isAutomated, bool isGameWinner)>(claimedBases.Count);
            for (int i = 0; i < claimedBases.Count; i++)
            {
                var (corner, total) = claimedBases[i];
                int actorId = MatchActorId.None;
                string roleKey = null;
                string variantKey = null;
                bool isAutomated = false; // an orphaned base was a person who left: bots never leave

                for (int j = 0; j < liveChickens.Count; j++)
                {
                    var chicken = liveChickens[j];
                    if (chicken.isDecoy || chicken.corner != corner) continue;
                    actorId = chicken.actorId;
                    roleKey = chicken.roleKey;
                    variantKey = chicken.variantKey;
                    isAutomated = chicken.isAutomated;
                    break;
                }

                // The winner is the base the game named, orphaned or not.
                rows.Add((actorId, roleKey, total, variantKey, isAutomated, winnerCorner >= 0 && corner == winnerCorner));
            }

            int localActorId = MatchActorId.None;
            for (int j = 0; j < liveChickens.Count; j++)
            {
                var chicken = liveChickens[j];
                if (!chicken.isLocal || chicken.isDecoy) continue;
                localActorId = chicken.actorId;
                break;
            }

            return (rows, localActorId);
        }
    }
}
