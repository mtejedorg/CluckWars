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
            int completedAtRoundIndex = -1, string pendingRoleKey = "", string pendingVariantKey = "",
            int chainDone = 0, int chainTotal = 0)
        {
            ChainDone = chainDone;
            ChainTotal = chainTotal;
            StepNumber = stepNumber;
            IsComplete = isComplete;
            UnlockedAbilityKeys = unlockedAbilityKeys ?? Array.Empty<string>();
            UnlockedRoleKeys = unlockedRoleKeys ?? Array.Empty<string>();
            UnlockedVariantKeys = unlockedVariantKeys ?? Array.Empty<string>();
            CompletedAtRoundIndex = isComplete ? completedAtRoundIndex : -1;
            PendingRoleKey = pendingRoleKey ?? string.Empty;
            PendingVariantKey = pendingVariantKey ?? string.Empty;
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
        /// While the sequential step is running: the class of the kit the player must play a round with to move on
        /// (the first opened entry no round has matched yet). Empty otherwise.
        /// </summary>
        public string PendingRoleKey { get; }

        /// <summary>The kit key paired with <see cref="PendingRoleKey"/>; empty when that entry names only a class, or nothing is pending.</summary>
        public string PendingVariantKey { get; }

        /// <summary>While the sequential step runs: how many of its entries a round has already matched. Zero otherwise.</summary>
        public int ChainDone { get; }

        /// <summary>While the sequential step runs: how many entries it has in all. Zero otherwise.</summary>
        public int ChainTotal { get; }
    }

    /// <summary>
    /// Folds the ramp's four fixed steps over the journal's rounds. See <see cref="RampStepSO"/>'s
    /// remarks for why the advance conditions are hard-coded here rather than data on the asset.
    /// </summary>
    /// <remarks>
    /// <b>Matching a round against a sequential entry.</b> A round satisfies an entry when
    /// <c>round.RoleKey == entry.RoleKey</c> and either the round carries no kit (a line written before the
    /// journal recorded kits: it matches by class alone, so a profile that finished the older ramp stays complete
    /// and nobody is re-locked) or <c>round.VariantKey == entry.VariantKey</c>. An entry that names only a class
    /// is satisfied by any round of that class. Order does not matter: like the sums, "a round exists".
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

            for (int i = 0; rounds != null && i < rounds.Count; i++)
            {
                var round = rounds[i];
                if (round == null) continue;

                bankedTotal += round.BankedTotal;
                stolenTotal += round.StolenTotal;
                played.Add(round);

                // Every input is monotonic over the rounds, so the first prefix that is complete is the round
                // that completed the ramp.
                if (completedAt < 0 && IsComplete(usableSteps, ReachedStep(usableSteps.Count, bankedTotal, stolenTotal), played))
                    completedAt = i;
            }

            int reachedStep = ReachedStep(usableSteps.Count, bankedTotal, stolenTotal);

            var abilityKeys = new List<string>();
            var roleKeys = new List<string>();
            var variantKeys = new List<string>();
            string pendingRole = string.Empty, pendingVariant = string.Empty;
            int chainDone = 0, chainTotal = 0;

            for (int stepIndex = 0; stepIndex < reachedStep; stepIndex++)
            {
                var step = usableSteps[stepIndex];
                foreach (string key in step.AbilityKeysGranted) if (!string.IsNullOrEmpty(key)) abilityKeys.Add(key);

                if (!step.Sequential)
                {
                    foreach (var grant in step.Grants) Open(grant, roleKeys, variantKeys);
                    continue;
                }

                // Sequential grant: Grants[0] the moment the step is active; each next entry only once a round
                // matches the PREVIOUS entry. The first opened entry no round has matched yet is what the player
                // has to play next.
                bool isLastStep = stepIndex == reachedStep - 1;
                for (int j = 0; j < step.Grants.Length; j++)
                {
                    if (j > 0 && !played.Matches(step.Grants[j - 1])) break;
                    Open(step.Grants[j], roleKeys, variantKeys);

                    if (isLastStep)
                    {
                        chainTotal = step.Grants.Length;
                        if (played.Matches(step.Grants[j])) chainDone = j + 1;
                    }

                    if (isLastStep && pendingRole.Length == 0 && !played.Matches(step.Grants[j]))
                    {
                        pendingRole = step.Grants[j].RoleKey ?? string.Empty;
                        pendingVariant = step.Grants[j].VariantKey ?? string.Empty;
                    }
                }
            }

            bool complete = IsComplete(usableSteps, reachedStep, played);
            return new RampState(Math.Min(reachedStep, StepCount), complete, abilityKeys, roleKeys, variantKeys,
                completedAt, complete ? string.Empty : pendingRole, complete ? string.Empty : pendingVariant,
                complete ? 0 : chainDone, complete ? 0 : chainTotal);
        }

        /// <summary>
        /// The number a step's objective asks for (bank 10, bank 20, steal 5), for the text that names it; zero for
        /// a step with no single number (the sequential one). The one home of these figures besides the advance rule.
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
        /// The ramp is only ever "complete" by clearing the LAST usable step's sequential chain: every usable step
        /// reached, and a round matching the chain's last entry. A ramp shorter than <see cref="StepCount"/> usable
        /// steps, or one whose last step is not sequential (a misconfigured build), never claims completion.
        /// </summary>
        private static bool IsComplete(List<RampStepSO> usableSteps, int reachedStep, PlayedSet played)
        {
            if (reachedStep < usableSteps.Count) return false;

            var last = usableSteps[usableSteps.Count - 1];
            if (!last.Sequential || last.Grants.Length == 0) return false;
            return played.Matches(last.Grants[last.Grants.Length - 1]);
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
