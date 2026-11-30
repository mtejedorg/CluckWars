using System;
using System.Collections.Generic;

namespace CluckWars.Progression
{
    /// <summary>
    /// The ramp's state: pure and total, folded fresh from <see cref="ProgressionLedger.EvaluableRounds"/>
    /// every time — nothing about "which step" or "what is unlocked" is ever stored. A step, once
    /// cleared, stays cleared for the same reason a record, once earned, stays earned: the underlying
    /// sums (banked, stolen) and role-and-kit-played facts are monotonic over the journal's history.
    /// </summary>
    public sealed class RampState
    {
        public static readonly RampState Empty = new RampState(1, false,
            Array.Empty<string>(), Array.Empty<string>());

        public RampState(int stepNumber, bool isComplete, IReadOnlyList<string> unlockedAbilityKeys,
            IReadOnlyList<string> unlockedRoleKeys, IReadOnlyList<string> unlockedVariantKeys = null,
            int completedAtRoundIndex = -1, IReadOnlyList<RampGrant> offeredGrants = null,
            string lastClaimedRoleKey = "", int chainDone = 0, int chainTotal = 0,
            IReadOnlyDictionary<string, string> prerequisiteVariants = null)
        {
            PrerequisiteVariants = prerequisiteVariants ?? EmptyPrerequisites;
            ChainDone = chainDone;
            ChainTotal = chainTotal;
            StepNumber = stepNumber;
            IsComplete = isComplete;
            UnlockedAbilityKeys = unlockedAbilityKeys ?? Array.Empty<string>();
            UnlockedRoleKeys = unlockedRoleKeys ?? Array.Empty<string>();
            UnlockedVariantKeys = unlockedVariantKeys ?? Array.Empty<string>();
            CompletedAtRoundIndex = isComplete ? completedAtRoundIndex : -1;
            OfferedGrants = offeredGrants ?? Array.Empty<RampGrant>();
            LastClaimedRoleKey = lastClaimedRoleKey ?? string.Empty;
        }

        /// <summary>1-based current step, capped at <see cref="RampController.StepCount"/> even once <see cref="IsComplete"/>.</summary>
        public int StepNumber { get; }

        /// <summary>True once the last step's objective has been met — the ramp no longer gates anything.</summary>
        public bool IsComplete { get; }

        public IReadOnlyList<string> UnlockedAbilityKeys { get; }
        public IReadOnlyList<string> UnlockedRoleKeys { get; }

        /// <summary>Kit keys (progression's "variants") the ramp has opened so far. Not meaningful once <see cref="IsComplete"/> (everything is open).</summary>
        public IReadOnlyList<string> UnlockedVariantKeys { get; }

        /// <summary>
        /// Index, in the list given to <see cref="RampController.Fold"/>, of the round that completed the ramp;
        /// -1 while it runs. Goals and daily tasks count only rounds after it.
        /// </summary>
        public int CompletedAtRoundIndex { get; }

        /// <summary>
        /// While the choice step runs (step 4): the grants that are open and not yet claimed, in asset order. These are the
        /// kits marked NEW; playing a round with one claims it. Empty on every other step and once <see cref="IsComplete"/>.
        /// </summary>
        public IReadOnlyList<RampGrant> OfferedGrants { get; }

        /// <summary>
        /// While the choice step runs: the class (role key) of the grant claimed most recently, which the offers hold back
        /// for one round. Empty before the first claim, on every other step and once <see cref="IsComplete"/>.
        /// </summary>
        public string LastClaimedRoleKey { get; }

        /// <summary>While the choice step runs: how many of its grants a round has already claimed. Zero otherwise.</summary>
        public int ChainDone { get; }

        /// <summary>While the choice step runs: how many grants it has in all. Zero otherwise.</summary>
        public int ChainTotal { get; }

        private static readonly IReadOnlyDictionary<string, string> EmptyPrerequisites =
            new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// While the choice step runs: for each unclaimed kit whose predecessor in its class is not claimed yet, the kit key of
        /// the first unclaimed kit of that class, the one a round has to be played as to bring this kit on offer. Empty for
        /// every other kit, on every other step and once <see cref="IsComplete"/>.
        /// </summary>
        public IReadOnlyDictionary<string, string> PrerequisiteVariants { get; }
    }

    /// <summary>
    /// Folds the ramp's four fixed steps over the journal's rounds. See <see cref="RampStepSO"/>'s
    /// remarks for why the advance conditions are hard-coded here rather than data on the asset.
    /// </summary>
    /// <remarks>
    /// <b>Claiming a grant of the choice step (step 4, <see cref="RampStepSO.Sequential"/>).</b> A round claims a grant
    /// when <c>round.RoleKey == grant.RoleKey</c> and either the round carries no kit (a line written before the
    /// journal recorded kits: it claims every kit of its class, so a profile that finished the older ramp stays complete
    /// and nobody is re-locked) or <c>round.VariantKey == grant.VariantKey</c>. A grant that names only a class is
    /// claimed by any round of that class. Claims are order-free, like the sums: "a round exists".
    /// <para>
    /// <b>What is on offer.</b> The first grant of every class is on offer when the step starts. A later grant of a class
    /// is on offer once the grant before it in that class is claimed AND its class is not the class claimed last, unless
    /// no other class has an unclaimed grant on offer. Only this alternation reads order: the class of the grant with the
    /// highest first-match round index (a tie, possible only with a kit-less legacy round, goes to the later grant in asset
    /// order). The player's choice is the journalled round itself; nothing else is stored. A claimed or offered grant is
    /// open, and an open grant never closes: a later grant can only become the last class by being claimed itself.
    /// </para>
    /// <b>Old journals.</b> Within the new rule an open kit never closes. A journal written between batch A (<c>38c2a169</c>)
    /// and the offers change (<c>f80696dd</c>) that was mid-step-4 can lose its pending second kit for one round (dev machines
    /// only; no released build had progression). <c>ProgressionRampGoalsTests</c> pins this difference.
    /// <para>
    /// The ramp is complete when every grant of the step is claimed.
    /// </para>
    /// </remarks>
    public static class RampController
    {
        public const int StepCount = 4;

        private const float Step1BankTarget = 10f;
        private const float Step2BankTarget = 20f;
        private const float Step3StealTarget = 5f;

        /// <summary>
        /// The ramp's state for <paramref name="rounds"/> (the ledger's evaluable rounds, in canonical
        /// order) against the shipped <paramref name="steps"/>. Never throws: fewer than
        /// <see cref="StepCount"/> usable steps caps the ramp at whatever is actually available, and a
        /// null or empty round list is simply step 1, not started.
        /// </summary>
        public static RampState Fold(IReadOnlyList<RoundOutcome> rounds, IReadOnlyList<RampStepSO> steps)
        {
            var usableSteps = UsableSteps(steps);
            if (usableSteps.Count == 0) return RampState.Empty;

            float bankedTotal = 0f;
            float stolenTotal = 0f;
            var played = new PlayedSet();
            int completedAt = -1;

            var choice = ChoiceStep(usableSteps);
            var claimedAt = new int[choice?.Grants.Length ?? 0];
            for (int g = 0; g < claimedAt.Length; g++) claimedAt[g] = -1;

            for (int i = 0; rounds != null && i < rounds.Count; i++)
            {
                var round = rounds[i];
                if (round == null) continue;

                bankedTotal += round.BankedTotal;
                stolenTotal += round.StolenTotal;
                played.Add(round);
                for (int g = 0; g < claimedAt.Length; g++)
                {
                    if (claimedAt[g] < 0 && played.Matches(choice.Grants[g])) claimedAt[g] = i;
                }

                // Every input is monotonic over the rounds, so the first prefix that is complete is the round
                // that completed the ramp.
                if (completedAt < 0 && IsComplete(usableSteps, ReachedStep(usableSteps.Count, bankedTotal, stolenTotal), played))
                    completedAt = i;
            }

            int reachedStep = ReachedStep(usableSteps.Count, bankedTotal, stolenTotal);

            var abilityKeys = new List<string>();
            var roleKeys = new List<string>();
            var variantKeys = new List<string>();
            var offered = new List<RampGrant>();
            string lastClaimedRole = string.Empty;
            int chainDone = 0, chainTotal = 0;
            var prerequisites = new Dictionary<string, string>(StringComparer.Ordinal);

            for (int stepIndex = 0; stepIndex < reachedStep; stepIndex++)
            {
                var step = usableSteps[stepIndex];
                foreach (string key in step.AbilityKeysGranted) if (!string.IsNullOrEmpty(key)) abilityKeys.Add(key);

                if (!ReferenceEquals(step, choice))
                {
                    foreach (var grant in step.Grants) Open(grant, roleKeys, variantKeys);
                    continue;
                }

                // The choice step: a grant is open when a round claimed it or when it is on offer.
                var onOffer = new bool[step.Grants.Length];
                ResolveChoice(step.Grants, claimedAt, onOffer, out lastClaimedRole, out chainDone);
                chainTotal = step.Grants.Length;
                for (int g = 0; g < step.Grants.Length; g++)
                {
                    if (claimedAt[g] >= 0 || onOffer[g]) Open(step.Grants[g], roleKeys, variantKeys);
                    if (onOffer[g]) offered.Add(step.Grants[g]);
                    AddPrerequisite(step.Grants, claimedAt, g, prerequisites);
                }
            }

            bool complete = IsComplete(usableSteps, reachedStep, played);
            return new RampState(Math.Min(reachedStep, StepCount), complete, abilityKeys, roleKeys, variantKeys,
                completedAt, complete ? null : offered, complete ? string.Empty : lastClaimedRole,
                complete ? 0 : chainDone, complete ? 0 : chainTotal, complete ? null : prerequisites);
        }

        /// <summary>
        /// Records, for an unclaimed kit whose predecessor in its class is unclaimed, the first unclaimed kit of the class
        /// (which is on offer, or about to be). Pure function of the claims, nothing stored.
        /// </summary>
        private static void AddPrerequisite(RampGrant[] grants, int[] claimedAt, int index, Dictionary<string, string> into)
        {
            if (claimedAt[index] >= 0 || PredecessorClaimed(grants, claimedAt, index)) return;
            if (string.IsNullOrEmpty(grants[index].VariantKey)) return;

            for (int g = 0; g < index; g++)
            {
                if (claimedAt[g] >= 0 || string.IsNullOrEmpty(grants[g].VariantKey)) continue;
                if (!string.Equals(grants[g].RoleKey, grants[index].RoleKey, StringComparison.Ordinal)) continue;
                into[grants[index].VariantKey] = grants[g].VariantKey;
                return;
            }
        }

        /// <summary>The choice step: the last usable step when it is <see cref="RampStepSO.Sequential"/> and has grants; otherwise none.</summary>
        private static RampStepSO ChoiceStep(List<RampStepSO> usableSteps)
        {
            var last = usableSteps[usableSteps.Count - 1];
            return last.Sequential && last.Grants.Length > 0 ? last : null;
        }

        /// <summary>
        /// The offer rules of the choice step (see the class remarks): which grants are on offer (a claimed grant never is),
        /// the class claimed last and how many grants are claimed. <paramref name="claimedAt"/> holds, per grant, the index
        /// of the first round that claimed it, or -1.
        /// </summary>
        private static void ResolveChoice(RampGrant[] grants, int[] claimedAt, bool[] onOffer, out string lastClaimedRole, out int claimedCount)
        {
            lastClaimedRole = string.Empty;
            claimedCount = 0;
            int latest = -1;
            for (int g = 0; g < grants.Length; g++)
            {
                if (claimedAt[g] < 0) continue;
                claimedCount++;
                if (claimedAt[g] >= latest) { latest = claimedAt[g]; lastClaimedRole = grants[g].RoleKey; }
            }

            for (int g = 0; g < grants.Length; g++)
            {
                if (claimedAt[g] >= 0 || !PredecessorClaimed(grants, claimedAt, g)) continue;

                bool first = PreviousInClass(grants, g) < 0;
                bool held = !first && string.Equals(grants[g].RoleKey, lastClaimedRole, StringComparison.Ordinal)
                            && OtherClassHasOffer(grants, claimedAt, grants[g].RoleKey);
                onOffer[g] = !held;
            }
        }

        private static int PreviousInClass(RampGrant[] grants, int index)
        {
            for (int g = index - 1; g >= 0; g--)
            {
                if (string.Equals(grants[g].RoleKey, grants[index].RoleKey, StringComparison.Ordinal)) return g;
            }

            return -1;
        }

        /// <summary>True for a class's first grant and for a grant whose predecessor in the class is claimed.</summary>
        private static bool PredecessorClaimed(RampGrant[] grants, int[] claimedAt, int index)
        {
            int previous = PreviousInClass(grants, index);
            return previous < 0 || claimedAt[previous] >= 0;
        }

        /// <summary>
        /// True when a class other than <paramref name="role"/> has an unclaimed grant that would be on offer. Called only for
        /// the class claimed last, so every other class passes the "not the last class" test by definition.
        /// </summary>
        private static bool OtherClassHasOffer(RampGrant[] grants, int[] claimedAt, string role)
        {
            for (int g = 0; g < grants.Length; g++)
            {
                if (string.Equals(grants[g].RoleKey, role, StringComparison.Ordinal)) continue;
                if (claimedAt[g] < 0 && PredecessorClaimed(grants, claimedAt, g)) return true;
            }

            return false;
        }

        /// <summary>
        /// The number a step's objective asks for (bank 10, bank 20, steal 5), for the text that names it; zero for
        /// a step with no single number (the choice step). The one home of these figures besides the advance rule.
        /// </summary>
        public static float TargetOfStep(int stepNumber) => stepNumber switch
        {
            1 => Step1BankTarget,
            2 => Step2BankTarget,
            3 => Step3StealTarget,
            _ => 0f,
        };

        /// <summary>
        /// The steps <see cref="Fold"/> actually used, in order: null slots and steps with a
        /// <see cref="RampStepSO.Problem"/> are dropped. Public so <see cref="UnlocksFold"/> can show
        /// the same step's display text it advanced against, rather than re-deriving the filter.
        /// </summary>
        public static List<RampStepSO> UsableSteps(IReadOnlyList<RampStepSO> steps)
        {
            var usable = new List<RampStepSO>();
            if (steps == null) return usable;

            for (int i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                if (step != null && step.Problem() == null) usable.Add(step);
            }

            return usable;
        }

        private static int ReachedStep(int usableCount, float bankedTotal, float stolenTotal)
        {
            bool step1Cleared = bankedTotal >= Step1BankTarget;
            bool step2Cleared = step1Cleared && bankedTotal >= Step2BankTarget;
            bool step3Cleared = step2Cleared && stolenTotal >= Step3StealTarget;

            int reachedStep = 1;
            if (step1Cleared && usableCount >= 2) reachedStep = 2;
            if (step2Cleared && usableCount >= 3) reachedStep = 3;
            if (step3Cleared && usableCount >= 4) reachedStep = 4;
            return reachedStep;
        }

        /// <summary>
        /// The ramp is only ever "complete" by clearing the LAST usable step's choice: every usable step reached and every
        /// grant of that step claimed. A ramp shorter than <see cref="StepCount"/> usable steps, or one whose last step is
        /// not the choice step (a misconfigured build), never claims completion.
        /// </summary>
        private static bool IsComplete(List<RampStepSO> usableSteps, int reachedStep, PlayedSet played)
        {
            if (reachedStep < usableSteps.Count) return false;

            var last = ChoiceStep(usableSteps);
            if (last == null) return false;
            foreach (var grant in last.Grants)
            {
                if (!played.Matches(grant)) return false;
            }

            return true;
        }

        private static void Open(RampGrant grant, List<string> roleKeys, List<string> variantKeys)
        {
            if (!string.IsNullOrEmpty(grant.RoleKey) && !roleKeys.Contains(grant.RoleKey)) roleKeys.Add(grant.RoleKey);
            if (!string.IsNullOrEmpty(grant.VariantKey) && !variantKeys.Contains(grant.VariantKey)) variantKeys.Add(grant.VariantKey);
        }

        /// <summary>The (class, kit) pairs the journal's rounds have been played as, and the classes played with no kit recorded.</summary>
        private sealed class PlayedSet
        {
            private readonly HashSet<string> _anyOfRole = new HashSet<string>(StringComparer.Ordinal);
            private readonly HashSet<string> _roleWithoutKit = new HashSet<string>(StringComparer.Ordinal);
            private readonly HashSet<string> _pairs = new HashSet<string>(StringComparer.Ordinal);

            public void Add(RoundOutcome round)
            {
                if (string.IsNullOrEmpty(round.RoleKey)) return;

                _anyOfRole.Add(round.RoleKey);
                if (string.IsNullOrEmpty(round.VariantKey)) _roleWithoutKit.Add(round.RoleKey);
                else _pairs.Add(PairKey(round.RoleKey, round.VariantKey));
            }

            public bool Matches(RampGrant entry)
            {
                if (string.IsNullOrEmpty(entry.RoleKey)) return false;
                if (string.IsNullOrEmpty(entry.VariantKey)) return _anyOfRole.Contains(entry.RoleKey);
                return _roleWithoutKit.Contains(entry.RoleKey) || _pairs.Contains(PairKey(entry.RoleKey, entry.VariantKey));
            }

            private static string PairKey(string role, string variant) => role + "|" + variant;
        }
    }
}
