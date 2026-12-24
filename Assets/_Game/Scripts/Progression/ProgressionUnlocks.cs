using System;
using System.Collections.Generic;

namespace CluckWars.Progression
{
    /// <summary>
    /// What the ramp, the week's three goals and today's task look like, as UI reads them. Immutable
    /// snapshot, rebuilt on every refold — the same shape <see cref="ProgressionIdentity"/> uses.
    /// </summary>
    /// <remarks>
    /// <b>Nested on purpose</b> (decision D5): UI reads progression only through
    /// <see cref="IProgressionService"/>, and the boundary scan denies every top-level progression
    /// type it has not been told about. Nesting every view inside this one type keeps the allowlist
    /// addition to exactly one entry, the same trick slice 3 used for <see cref="ProgressionIdentity"/>.
    /// </remarks>
    public sealed class ProgressionUnlocks
    {
        public static readonly ProgressionUnlocks Empty = new ProgressionUnlocks(RampView.Empty, Array.Empty<GoalView>(), null);

        public ProgressionUnlocks(RampView ramp, IReadOnlyList<GoalView> goals, DailyTaskView todaysTask)
        {
            Ramp = ramp ?? RampView.Empty;
            Goals = goals ?? Array.Empty<GoalView>();
            TodaysTask = todaysTask;
        }

        /// <summary>Where the new-player ramp stands. Never null.</summary>
        public RampView Ramp { get; }

        /// <summary>The week's three goals, in rotation order. Empty while the ramp is active.</summary>
        public IReadOnlyList<GoalView> Goals { get; }

        /// <summary>
        /// Today's task, or null. Null both while the journal has not loaded and, deliberately, while
        /// <see cref="Ramp"/> is still active — the plan hides the daily task until the ramp finishes.
        /// Named <c>TodaysTask</c> rather than <c>DailyTask</c> on purpose: the UI boundary scan denies
        /// the top-level <see cref="Progression.DailyTask"/> type by name, textually, and a
        /// same-named property would trip it on every read even though it is not that type.
        /// </summary>
        public DailyTaskView TodaysTask { get; }

        /// <summary>What the ramp unlocks and whether it is still gating anything.</summary>
        public sealed class RampView
        {
            public static readonly RampView Empty = new RampView(1, false, Array.Empty<string>(), Array.Empty<string>(),
                string.Empty, string.Empty, string.Empty);

            public RampView(int stepNumber, bool isComplete, IReadOnlyList<string> unlockedAbilityKeys,
                IReadOnlyList<string> unlockedRoleKeys, string stepName, string objectiveText, string refreshesOnDay,
                string stepKey = "", IReadOnlyList<string> unlockedVariantKeys = null,
                IReadOnlyList<RampGrant> offeredGrants = null, string lastClaimedRoleKey = "",
                float target = 0f, int chainDone = 0, int chainTotal = 0,
                IReadOnlyDictionary<string, string> prerequisiteVariants = null)
            {
                _prerequisites = prerequisiteVariants;
                Target = target;
                ChainDone = chainDone;
                ChainTotal = chainTotal;
                StepKey = stepKey ?? string.Empty;
                LastClaimedRoleKey = lastClaimedRoleKey ?? string.Empty;
                var offeredVariants = new List<string>();
                _offeredVariantKeys = new HashSet<string>(StringComparer.Ordinal);
                _offeredRoleKeys = new HashSet<string>(StringComparer.Ordinal);
                if (offeredGrants != null)
                {
                    foreach (var grant in offeredGrants)
                    {
                        if (!string.IsNullOrEmpty(grant.VariantKey) && _offeredVariantKeys.Add(grant.VariantKey))
                            offeredVariants.Add(grant.VariantKey);
                        if (!string.IsNullOrEmpty(grant.RoleKey)) _offeredRoleKeys.Add(grant.RoleKey);
                    }
                }
                OfferedVariantKeys = offeredVariants;
                _variantKeys = new HashSet<string>(unlockedVariantKeys ?? Array.Empty<string>(), StringComparer.Ordinal);
                StepNumber = stepNumber;
                IsComplete = isComplete;
                StepName = stepName ?? string.Empty;
                ObjectiveText = objectiveText ?? string.Empty;
                RefreshesOnDay = refreshesOnDay ?? string.Empty;
                _abilityKeys = new HashSet<string>(unlockedAbilityKeys ?? Array.Empty<string>(), StringComparer.Ordinal);
                _roleKeys = new HashSet<string>(unlockedRoleKeys ?? Array.Empty<string>(), StringComparer.Ordinal);
            }

            private readonly HashSet<string> _abilityKeys;
            private readonly HashSet<string> _roleKeys;
            private readonly HashSet<string> _variantKeys;
            private readonly HashSet<string> _offeredVariantKeys;
            private readonly HashSet<string> _offeredRoleKeys;
            private readonly IReadOnlyDictionary<string, string> _prerequisites;

            /// <summary>
            /// For a locked second (or later) kit whose predecessor in its class is not claimed yet: the kit to play a round as
            /// first, which is what brings it on offer. Empty for an offered or claimed kit, a kit held only because its class
            /// was just played, a first kit, null and, once complete, every kit.
            /// </summary>
            public string PrerequisiteVariantKey(string variantKey) =>
                !string.IsNullOrEmpty(variantKey) && _prerequisites != null && _prerequisites.TryGetValue(variantKey, out string prev)
                    ? prev
                    : string.Empty;

            /// <summary>1-based current step, capped at <see cref="RampController.StepCount"/>.</summary>
            public int StepNumber { get; }

            /// <summary>True once the ramp no longer gates anything — every ability and class is available.</summary>
            public bool IsComplete { get; }

            public string StepName { get; }
            public string ObjectiveText { get; }

            /// <summary>
            /// The stable key (<c>ramp.*</c>) of the step being shown, so the UI can look its text up; empty once
            /// <see cref="IsComplete"/>.
            /// </summary>
            public string StepKey { get; }

            /// <summary>
            /// While the choice step runs: the kits on offer (open, not yet played), in asset order. The menu marks them NEW;
            /// a round with one claims it. Empty on every other step and once <see cref="IsComplete"/>.
            /// </summary>
            public IReadOnlyList<string> OfferedVariantKeys { get; }

            /// <summary>
            /// While the choice step runs: the class claimed last, whose next kit is held back for one round. Empty before
            /// the first claim, on every other step and once <see cref="IsComplete"/>.
            /// </summary>
            public string LastClaimedRoleKey { get; }

            /// <summary>
            /// True while the choice step has any grant on offer, a class-only grant included (it has no kit key, so
            /// <see cref="OfferedVariantKeys"/> alone would read it as no offer).
            /// </summary>
            public bool HasOffer => _offeredVariantKeys.Count > 0 || _offeredRoleKeys.Count > 0;

            /// <summary>True while this kit is on offer (open and marked NEW). False for null, claimed, locked and, once complete, every kit.</summary>
            public bool IsVariantOffered(string variantKey) =>
                !string.IsNullOrEmpty(variantKey) && _offeredVariantKeys.Contains(variantKey);

            /// <summary>True while at least one kit of this class is on offer. False for a null key.</summary>
            public bool IsRoleOffered(string roleKey) =>
                !string.IsNullOrEmpty(roleKey) && _offeredRoleKeys.Contains(roleKey);

            /// <summary>The number the current step's objective asks for (see <c>RampController.TargetOfStep</c>); zero when it has none.</summary>
            public float Target { get; }

            /// <summary>The ramp's step count, for "step n of m".</summary>
            public int StepCount => RampController.StepCount;

            /// <summary>While the choice step runs: kits a round has already claimed, out of <see cref="ChainTotal"/>.</summary>
            public int ChainDone { get; }

            /// <summary>While the choice step runs: how many kits it has. Zero otherwise.</summary>
            public int ChainTotal { get; }

            /// <summary>Unused while the ramp runs (there is no weekly rotation yet); kept for symmetry with <see cref="GoalView"/>.</summary>
            public string RefreshesOnDay { get; }

            /// <summary>
            /// True for every ability once <see cref="IsComplete"/>, so a caller never has to check
            /// completion separately before asking "is this locked".
            /// </summary>
            public bool IsAbilityUnlocked(string abilityKey) =>
                IsComplete || (!string.IsNullOrEmpty(abilityKey) && _abilityKeys.Contains(abilityKey));

            /// <summary>True for every kit once <see cref="IsComplete"/>; see <see cref="IsAbilityUnlocked"/>.</summary>
            public bool IsVariantUnlocked(string variantKey) =>
                IsComplete || (!string.IsNullOrEmpty(variantKey) && _variantKeys.Contains(variantKey));

            /// <summary>True for every role once <see cref="IsComplete"/>; see <see cref="IsAbilityUnlocked"/>.</summary>
            public bool IsRoleUnlocked(string roleKey) =>
                IsComplete || (!string.IsNullOrEmpty(roleKey) && _roleKeys.Contains(roleKey));
        }

        /// <summary>One of the week's three goals, and how close the player is to it.</summary>
        public sealed class GoalView
        {
            public GoalView(string key, string displayName, string description, float progress, float target,
                bool completed, int grainReward, string refreshesOnDay, string roleKey = "", bool isClassMission = false,
                float perRoundAtLeast = 0f)
            {
                PerRoundAtLeast = perRoundAtLeast;
                RoleKey = roleKey ?? string.Empty;
                IsClassMission = isClassMission;
                Key = key;
                DisplayName = displayName;
                Description = description;
                Progress = progress;
                Target = target;
                Completed = completed;
                GrainReward = grainReward;
                RefreshesOnDay = refreshesOnDay;
            }

            public string Key { get; }
            public string DisplayName { get; }
            public string Description { get; }

            /// <summary>The week's cumulative progress toward <see cref="Target"/>.</summary>
            public float Progress { get; }
            public float Target { get; }
            public bool Completed { get; }

            /// <summary>Grain this goal has already paid (once) if <see cref="Completed"/>; the reward on offer otherwise.</summary>
            public int GrainReward { get; }

            /// <summary>The local day (<c>yyyy-MM-dd</c>) the week's three goals next rotate — never a ticking countdown.</summary>
            public string RefreshesOnDay { get; }

            /// <summary>For a class mission, the class (role key) it asks the player to play; empty for every other goal.</summary>
            public string RoleKey { get; }

            /// <summary>True for the occasional class mission, so the UI can label it and tint it with the class.</summary>
            public bool IsClassMission { get; }

            /// <summary>The template's per-round bank bar ("Good Rounds"), for the description's {bar}; 0 for every other goal.</summary>
            public float PerRoundAtLeast { get; }
        }

        /// <summary>Today's single-round task.</summary>
        public sealed class DailyTaskView
        {
            public DailyTaskView(string key, string displayName, string description, bool completed, int grainReward,
                float target = 0f)
            {
                Target = target;
                Key = key;
                DisplayName = displayName;
                Description = description;
                Completed = completed;
                GrainReward = grainReward;
            }

            public string Key { get; }
            public string DisplayName { get; }
            public string Description { get; }

            /// <summary>True once any evaluable round today satisfied it — a bad first round never burns it.</summary>
            public bool Completed { get; }
            public int GrainReward { get; }

            /// <summary>The number the task asks for (bank 5, use 10 moves, land 3 hits), for the text that names it; zero when it has none.</summary>
            public float Target { get; }
        }
    }
}
