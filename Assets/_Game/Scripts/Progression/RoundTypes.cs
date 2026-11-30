using System;

// Plain data shaped for JsonUtility: [Serializable], public fields, arrays rather than
// dictionaries, no properties, no methods. Anything JsonUtility cannot see would silently
// vanish from the journal.
namespace CluckWars.Progression
{
    /// <summary>The rules a round is played under, captured once when it starts.</summary>
    /// <remarks>
    /// <c>GameManager</c> captures this from <c>MatchConfigSO</c> on the round's Started edge
    /// (<c>FoodTargetToWin</c>, <c>MatchDurationSeconds</c>, <c>MaxPlayers</c>).
    /// </remarks>
    [Serializable]
    public struct RoundRuleset
    {
        /// <summary>Banked total that wins the round outright.</summary>
        public float ResourceTargetToWin;

        /// <summary>Round length in seconds; when it runs out the highest total wins.</summary>
        public float RoundDurationSeconds;

        /// <summary>Most actors the round can hold.</summary>
        public int MaxActors;

        /// <summary>
        /// How the round is hosted, one of the <see cref="ModeSolo"/> / <see cref="ModeSharedHost"/> /
        /// <see cref="ModeSharedGuest"/> / <see cref="ModeOther"/> constants. Taken on the Started edge, so a
        /// host change mid-round does not rewrite it. Null or empty on lines written before it existed (unknown).
        /// </summary>
        public string SessionMode;

        /// <summary>
        /// The live-ops balance hash the round was played under (8 hex characters; the baseline hash when no
        /// delta applied). Null or empty on lines written before it existed, or when the book was not wired.
        /// </summary>
        public string BalanceHash;

        /// <summary>One actor, no network.</summary>
        public const string ModeSolo = "solo";

        /// <summary>A networked round, and this peer is the master.</summary>
        public const string ModeSharedHost = "shared_host";

        /// <summary>A networked round, and this peer is not the master.</summary>
        public const string ModeSharedGuest = "shared_guest";

        /// <summary>Any other hosting.</summary>
        public const string ModeOther = "other";
    }

    /// <summary>One actor's result in a finished round.</summary>
    [Serializable]
    public struct RoundStandingEntry
    {
        /// <summary>
        /// Opaque actor identity, the same value the sink's events carried. May be
        /// <c>MatchActorId.None</c> (0) for a claimed base whose actor left mid-round: such an entry
        /// still ranks by its total, but it is never an actor's bucket.
        /// </summary>
        public int ActorId;

        /// <summary>
        /// The actor's role key from <see cref="UnlockKeyTable"/>, so per-role records need no extra
        /// event. Null when <see cref="ActorId"/> is <c>MatchActorId.None</c>.
        /// </summary>
        public string RoleKey;

        /// <summary>1-based finishing position; tied actors share the better placement.</summary>
        public int Placement;

        /// <summary>The actor's banked total when the round ended.</summary>
        public float ResourceTotal;

        /// <summary>
        /// Progression's word for the actor's kit: the kit's stable key (e.g. <c>passive.thief</c>). Null for an
        /// orphaned base (<see cref="ActorId"/> is <c>MatchActorId.None</c>) or an actor with no kit.
        /// </summary>
        public string VariantKey;

        /// <summary>True when the actor is driven by the game rather than a person. False for an orphaned base (bots never leave).</summary>
        public bool IsAutomated;

        /// <summary>
        /// True when this entry is the round's declared winner (the game's own winner, which may differ from
        /// <see cref="Placement"/> 1: a tie for first can place several actors first, the game names one).
        /// </summary>
        public bool IsGameWinner;
    }

    /// <summary>Every actor's result in a finished round.</summary>
    [Serializable]
    public sealed class RoundStandings
    {
        /// <summary>One entry per actor that took part.</summary>
        public RoundStandingEntry[] Entries;
    }
}
