using System.Collections.Generic;

namespace CluckWars.Visuals
{
    /// <summary>One bird as the leader crown sees it: who it is and how much food it has banked (<c>ChickenMatchStats.FoodDeposited</c>).</summary>
    public struct LeaderSeat
    {
        /// <summary>The chicken's network id as one number (<see cref="LootFeedback.IdOf"/>); 0 is never a real bird.</summary>
        public long Id;
        public float Banked;
    }

    /// <summary>What one <see cref="LeaderCrownRules.Step"/> decided.</summary>
    public enum LeaderChange
    {
        /// <summary>Nothing changed (or the crown is still held).</summary>
        None,
        /// <summary>One bird took the crown alone (a new leader, or a tie broken by one of the tied birds).</summary>
        NewLeader,
        /// <summary>Several birds share the top and wear it together.</summary>
        Tied,
        /// <summary>The crown went away (nobody at the minimum any more, or the round was reset). Never announced.</summary>
        Cleared,
    }

    /// <summary>
    /// The leader crown's rule (Maestro, 2026-12-04, fun diagnosis H3): the bird with the most food <b>banked</b> wears the crown, from
    /// <see cref="FeedbackTuning.LeaderCrownMinimumBanked"/> up; birds tied at the top all wear it; after every change the crowned set is held
    /// for <see cref="FeedbackTuning.LeaderCrownHoldSeconds"/> and not recomputed until then (a bird that leaves the match still loses it at once).
    /// Pure: no Unity object, so the EditMode suite drives it directly.
    /// </summary>
    /// <remarks>
    /// Presentation only. Every peer runs it on its own copy of the replicated <c>FoodDeposited</c>, so two peers can disagree for the few
    /// ticks a deposit takes to reach them; the hold makes the crown settle the same everywhere.
    /// </remarks>
    public sealed class LeaderCrownRules
    {
        /// <summary>Two banked totals closer than this are a tie (food is whole numbers today; this only absorbs float noise).</summary>
        public const float TieEpsilon = 0.001f;

        private readonly float _minimum;
        private readonly float _holdSeconds;
        private readonly List<long> _crowned = new List<long>(4);
        private readonly List<long> _candidate = new List<long>(4);
        private float _heldUntil = float.NegativeInfinity;

        public LeaderCrownRules(float minimumBanked, float holdSeconds)
        {
            _minimum = minimumBanked;
            _holdSeconds = holdSeconds;
        }

        /// <summary>The shipped rule: <see cref="FeedbackTuning.LeaderCrownMinimumBanked"/> and <see cref="FeedbackTuning.LeaderCrownHoldSeconds"/>.</summary>
        public static LeaderCrownRules Shipped() => new LeaderCrownRules(FeedbackTuning.LeaderCrownMinimumBanked, FeedbackTuning.LeaderCrownHoldSeconds);

        /// <summary>The ids that wear the crown now, in seat order. Empty when nobody does.</summary>
        public IReadOnlyList<long> Crowned => _crowned;

        /// <summary>True while a change is still held (no recompute until <paramref name="now"/> reaches the end of the hold).</summary>
        public bool IsHeld(float now) => now < _heldUntil;

        public bool IsCrowned(long id)
        {
            if (id == 0) return false;
            for (int i = 0; i < _crowned.Count; i++)
                if (_crowned[i] == id) return true;
            return false;
        }

        /// <summary>No crown and no hold: a new round, a scene change, the end of a match.</summary>
        public void Reset()
        {
            _crowned.Clear();
            _heldUntil = float.NegativeInfinity;
        }

        /// <summary>
        /// The birds that would wear the crown right now with no hold: every seat whose banked food equals the top, when the top is at least
        /// <paramref name="minimum"/>; else none. Seat order is kept.
        /// </summary>
        public static void Leaders(IReadOnlyList<LeaderSeat> seats, float minimum, List<long> into)
        {
            into.Clear();
            if (seats == null || seats.Count == 0) return;
            float top = float.NegativeInfinity;
            for (int i = 0; i < seats.Count; i++)
                if (seats[i].Id != 0 && seats[i].Banked > top) top = seats[i].Banked;
            if (top < minimum - TieEpsilon) return;
            for (int i = 0; i < seats.Count; i++)
                if (seats[i].Id != 0 && seats[i].Banked >= top - TieEpsilon) into.Add(seats[i].Id);
        }

        /// <summary>
        /// One frame: drops crowned birds that are no longer in <paramref name="seats"/> (never announced, never restarts the hold); then, if
        /// the hold is over, recomputes the leaders and, when the set differs from the crowned one, adopts it, starts a new hold and reports
        /// the change.
        /// </summary>
        public LeaderChange Step(IReadOnlyList<LeaderSeat> seats, float now)
        {
            DropMissing(seats);
            if (IsHeld(now)) return LeaderChange.None;

            Leaders(seats, _minimum, _candidate);
            if (SameSet(_candidate, _crowned)) return LeaderChange.None;

            _crowned.Clear();
            _crowned.AddRange(_candidate);
            if (_crowned.Count == 0)
            {
                // Nobody at the minimum any more (a round reset zeroed the totals): no hold, the next leader is announced at once.
                _heldUntil = float.NegativeInfinity;
                return LeaderChange.Cleared;
            }
            _heldUntil = now + _holdSeconds;
            return _crowned.Count == 1 ? LeaderChange.NewLeader : LeaderChange.Tied;
        }

        /// <summary>
        /// The pop of a crown or banner that just appeared: from <paramref name="from"/> to 1 over <paramref name="seconds"/>, with an
        /// overshoot (back-out ease, peaking about 10 % over 1) so it lands with a thump. 1 at rest, before the start and under Reduced Motion.
        /// </summary>
        public static float Pop(float secondsSince, float from, float seconds, bool reducedMotion)
        {
            if (reducedMotion || secondsSince < 0f || seconds <= 0f || secondsSince >= seconds) return 1f;
            float t = secondsSince / seconds - 1f;
            const float s = 1.70158f;
            float eased = 1f + (s + 1f) * t * t * t + s * t * t;   // easeOutBack: 0 -> 1, overshoots on the way
            return from + (1f - from) * eased;
        }

        private void DropMissing(IReadOnlyList<LeaderSeat> seats)
        {
            for (int i = _crowned.Count - 1; i >= 0; i--)
            {
                bool present = false;
                if (seats != null)
                    for (int s = 0; s < seats.Count && !present; s++)
                        present = seats[s].Id == _crowned[i];
                if (!present) _crowned.RemoveAt(i);
            }
        }

        private static bool SameSet(List<long> a, List<long> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
                if (!b.Contains(a[i])) return false;
            return true;
        }
    }
}
