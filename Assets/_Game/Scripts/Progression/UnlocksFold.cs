using System;
using System.Collections.Generic;

namespace CluckWars.Progression
{
    /// <summary>
    /// Builds <see cref="ProgressionUnlocks"/> from the journal: the ramp, this week's three goals and
    /// today's task. Pure and total, in the same style as <see cref="IdentityFold"/> — everything here
    /// is a function of <see cref="ProgressionLedger.EvaluableRounds"/>, never a second canonical walk
    /// of the journal, and nothing it meets throws.
    /// <para>
    /// <b>Goals and dailies count only rounds after the ramp.</b> Both the shown progress and the paid bonus read
    /// the rounds after the one that completed the ramp (<see cref="RampState.CompletedAtRoundIndex"/>), so what the
    /// player sees and what is paid never disagree, and the ramp's own rounds pay no bonus.
    /// </para>
    /// </summary>
    public static class UnlocksFold
    {
        /// <param name="rounds">The ledger's evaluable rounds, in canonical order.</param>
        /// <param name="categoryIndex">Resolves an ability key to its category for the "land N control abilities" goal. Null is tolerated — that metric then contributes nothing, never throws.</param>
        /// <param name="zone">Whose calendar bounds a week/day; null means the device's.</param>
        /// <param name="nowUtc">The instant "this week" / "today" are read relative to.</param>
        public static ProgressionUnlocks Build(IReadOnlyList<RoundOutcome> rounds, ProgressionConfigSO config,
            IAbilityCategoryIndex categoryIndex, TimeZoneInfo zone, DateTime nowUtc, List<string> problems = null)
        {
            if (config == null)
            {
                Report(problems, "There is no progression config, so the ramp, goals and daily task cannot be derived.");
                return ProgressionUnlocks.Empty;
            }

            zone = zone ?? TimeZoneInfo.Local;
            var localNow = ProgressionCalendar.LocalDay(nowUtc, zone);

            var rampState = RampController.Fold(rounds, config.RampSteps);
            var rampView = BuildRampView(rampState, config.RampSteps);

            if (!rampState.IsComplete)
            {
                // Hidden while the ramp runs — the plan's own words.
                return new ProgressionUnlocks(rampView, Array.Empty<ProgressionUnlocks.GoalView>(), null);
            }

            var counted = RoundsAfterRamp(rounds, rampState);
            var goals = BuildGoals(counted, config, categoryIndex, zone, localNow, problems);
            var dailyTask = BuildDailyTask(counted, config, zone, localNow, problems);
            return new ProgressionUnlocks(rampView, goals, dailyTask);
        }

        /// <summary>
        /// The Grain every completed goal-week and daily-task-day has ever paid, lifetime, re-derived
        /// from the same rounds. A separate figure from <see cref="ProgressionLedger.GrainBalance"/>
        /// (decision D6) — nothing about a round's own Grain changes meaning. Pays nothing until the ramp is
        /// complete, and counts only rounds after the one that completed it.
        /// </summary>
        public static long ComputeBonusGrain(IReadOnlyList<RoundOutcome> rounds, ProgressionConfigSO config,
            IAbilityCategoryIndex categoryIndex, TimeZoneInfo zone)
        {
            if (config == null || rounds == null || rounds.Count == 0) return 0;
            zone = zone ?? TimeZoneInfo.Local;

            var ramp = RampController.Fold(rounds, config.RampSteps);
            if (!ramp.IsComplete) return 0;

            var byWeek = new Dictionary<string, WeekBucket>(StringComparer.Ordinal);
            var byDay = new Dictionary<string, List<RoundOutcome>>(StringComparer.Ordinal);
            foreach (var round in RoundsAfterRamp(rounds, ramp))
            {
                if (!TryDayOf(round, zone, out var day)) continue;

                var weekStart = ProgressionCalendar.IsoWeekStart(day);
                string weekKey = ProgressionCalendar.FormatDay(weekStart);
                if (!byWeek.TryGetValue(weekKey, out var week)) byWeek[weekKey] = week = new WeekBucket(weekStart);
                week.Rounds.Add(round);

                string dayKey = ProgressionCalendar.FormatDay(day);
                if (!byDay.TryGetValue(dayKey, out var dayList)) byDay[dayKey] = dayList = new List<RoundOutcome>();
                dayList.Add(round);
            }

            long total = 0;
            foreach (var pair in byWeek)
            {
                foreach (var selection in GoalRotation.ForWeek(pair.Value.Start, config.GoalTemplates, config))
                {
                    var tier = selection.Template.Tiers[selection.TierIndex];
                    float progress = MetricSum(pair.Value.Rounds, selection.Template.Metric, categoryIndex, selection.RoleKey, selection.Template.PerRoundAtLeast);
                    if (progress >= tier.Threshold) total += tier.GrainReward;
                }
            }

            foreach (var pair in byDay)
            {
                var task = DailyTask.ForDay(pair.Key, config);
                if (task == null) continue; // no task was dealt that day (before the catalogue started)

                bool met = false;
                foreach (var round in pair.Value)
                {
                    if (DailyTask.IsSatisfiedBy(task, round)) { met = true; break; }
                }
                if (met) total += Math.Max(0, config.DailyTaskBonus);
            }

            return total;
        }

        private sealed class WeekBucket
        {
            public WeekBucket(DateTime start) { Start = start; }
            public DateTime Start { get; }
            public List<RoundOutcome> Rounds { get; } = new List<RoundOutcome>();
        }

        /// <summary>The rounds after the one that completed the ramp, in order; null entries dropped. Empty while the ramp runs.</summary>
        private static List<RoundOutcome> RoundsAfterRamp(IReadOnlyList<RoundOutcome> rounds, RampState ramp)
        {
            var counted = new List<RoundOutcome>();
            if (rounds == null || !ramp.IsComplete) return counted;

            for (int i = ramp.CompletedAtRoundIndex + 1; i < rounds.Count; i++)
            {
                if (rounds[i] != null) counted.Add(rounds[i]);
            }

            return counted;
        }

        // ---- Ramp -------------------------------------------------------------------------

        private static ProgressionUnlocks.RampView BuildRampView(RampState state, IReadOnlyList<RampStepSO> steps)
        {
            var usable = RampController.UsableSteps(steps);
            string name = string.Empty, objective = string.Empty;
            int displayIndex = state.StepNumber - 1;
            if (!state.IsComplete && displayIndex >= 0 && displayIndex < usable.Count)
            {
                name = usable[displayIndex].DisplayName;
                objective = usable[displayIndex].ObjectiveDescription;
            }

            string stepKey = !state.IsComplete && displayIndex >= 0 && displayIndex < usable.Count ? usable[displayIndex].Key : string.Empty;

            return new ProgressionUnlocks.RampView(state.StepNumber, state.IsComplete,
                state.UnlockedAbilityKeys, state.UnlockedRoleKeys, name, objective, string.Empty,
                stepKey, state.UnlockedVariantKeys, state.OfferedGrants, state.LastClaimedRoleKey,
                state.IsComplete ? 0f : RampController.TargetOfStep(state.StepNumber), state.ChainDone, state.ChainTotal,
                state.PrerequisiteVariants);
        }

        // ---- Goals ------------------------------------------------------------------------

        private static IReadOnlyList<ProgressionUnlocks.GoalView> BuildGoals(IReadOnlyList<RoundOutcome> rounds,
            ProgressionConfigSO config, IAbilityCategoryIndex categoryIndex, TimeZoneInfo zone, DateTime localNow,
            List<string> problems)
        {
            string weekKey = ProgressionCalendar.IsoWeekKey(localNow);
            var weekStart = ProgressionCalendar.IsoWeekStart(localNow);
            string refreshesOn = ProgressionCalendar.FormatDay(weekStart.AddDays(7));

            var thisWeekRounds = new List<RoundOutcome>();
            for (int i = 0; rounds != null && i < rounds.Count; i++)
            {
                var round = rounds[i];
                if (round != null && TryDayOf(round, zone, out var day) && ProgressionCalendar.IsoWeekKey(day) == weekKey)
                {
                    thisWeekRounds.Add(round);
                }
            }

            var selections = GoalRotation.ForWeek(weekStart, config.GoalTemplates, config);
            var views = new List<ProgressionUnlocks.GoalView>(selections.Count);
            foreach (var selection in selections)
            {
                var template = selection.Template;
                var tier = template.Tiers[selection.TierIndex];
                float progress = MetricSum(thisWeekRounds, template.Metric, categoryIndex, selection.RoleKey, template.PerRoundAtLeast);
                bool completed = progress >= tier.Threshold;

                views.Add(new ProgressionUnlocks.GoalView(template.Key, template.NameFor(selection.TierIndex),
                    template.DescriptionFor(selection.TierIndex), progress, tier.Threshold, completed,
                    tier.GrainReward, refreshesOn, selection.RoleKey ?? string.Empty, selection.IsClassMission, template.PerRoundAtLeast));
            }

            if (selections.Count == 0 && config.GoalTemplates != null && config.GoalTemplates.Length > 0)
            {
                Report(problems, "No goal template in ProgressionConfig.GoalTemplates is usable and active this week " +
                    "(each has a Problem() or an ActiveFromDay still in the future), so no weekly goals could be selected.");
            }

            return views;
        }

        // ---- Daily task ---------------------------------------------------------------------

        private static ProgressionUnlocks.DailyTaskView BuildDailyTask(IReadOnlyList<RoundOutcome> rounds,
            ProgressionConfigSO config, TimeZoneInfo zone, DateTime localNow, List<string> problems)
        {
            string dayKey = ProgressionCalendar.FormatDay(localNow);
            var task = DailyTask.ForDay(dayKey, config);
            if (task == null) return null; // nothing is dealt before the catalogue started: no daily, nothing paid

            if (task.BarFromGoodRounds && !(DailyTask.GoodRoundsBar(config) > 0f))
            {
                Report(problems, "Daily task " + task.Key + " takes its bar from the " + DailyTask.GoodRoundsGoalKey +
                    " goal, but the config has no such goal with a positive PerRoundAtLeast, so the task cannot be completed today.");
            }

            bool completed = false;
            for (int i = 0; rounds != null && i < rounds.Count && !completed; i++)
            {
                var round = rounds[i];
                if (round == null || !TryDayOf(round, zone, out var day)) continue;
                if (ProgressionCalendar.FormatDay(day) != dayKey) continue;
                completed = DailyTask.IsSatisfiedBy(task, round);
            }

            float target = task.Conditions.Length > 0 && !float.IsInfinity(task.Conditions[0].Value) ? task.Conditions[0].Value : 0f;
            return new ProgressionUnlocks.DailyTaskView(task.Key, task.DisplayName, task.Description, completed,
                Math.Max(0, config.DailyTaskBonus), target);
        }

        // ---- Helpers ------------------------------------------------------------------------

        private static float MetricSum(IReadOnlyList<RoundOutcome> rounds, GoalMetric metric, IAbilityCategoryIndex categoryIndex,
            string roleKey, float perRoundAtLeast)
        {
            float sum = 0f;
            for (int i = 0; i < rounds.Count; i++)
            {
                var round = rounds[i];
                if (round == null) continue;

                switch (metric)
                {
                    case GoalMetric.BankedTotal:
                        sum += round.BankedTotal;
                        break;
                    case GoalMetric.RivalsRobbed:
                        sum += round.RivalsRobbed;
                        break;
                    case GoalMetric.RoundsStolenExceededBanked:
                        if (round.StolenTotal > round.BankedTotal) sum += 1f;
                        break;
                    case GoalMetric.ControlAbilitiesConnected:
                        sum += ControlConnectedIn(round, categoryIndex);
                        break;
                    case GoalMetric.RoundsPlayed:
                        sum += 1f;
                        break;
                    case GoalMetric.AbilitiesCast:
                        foreach (var tally in round.Abilities ?? Array.Empty<AbilityTally>()) sum += tally.Casts;
                        break;
                    case GoalMetric.AbilitiesConnected:
                        foreach (var tally in round.Abilities ?? Array.Empty<AbilityTally>()) sum += tally.Connected;
                        break;
                    case GoalMetric.RoundsAsRole:
                        // A class mission names its class; with none to name, nothing counts rather than everything.
                        if (!string.IsNullOrEmpty(roleKey) && string.Equals(round.RoleKey, roleKey, StringComparison.Ordinal)) sum += 1f;
                        break;
                    case GoalMetric.RoundsBankedAtLeast:
                        // A missing bar counts nothing rather than every round.
                        if (perRoundAtLeast > 0f && round.BankedTotal >= perRoundAtLeast) sum += 1f;
                        break;
                    default:
                        // A metric added to the enum and not here contributes nothing rather than throwing.
                        break;
                }
            }

            return sum;
        }

        private static float ControlConnectedIn(RoundOutcome round, IAbilityCategoryIndex categoryIndex)
        {
            if (round.Abilities == null || categoryIndex == null) return 0f;

            float sum = 0f;
            foreach (var tally in round.Abilities)
            {
                if (categoryIndex.TryGetCategory(tally.Key, out string categoryKey) &&
                    string.Equals(categoryKey, UnlockKeyTable.CategoryControl, StringComparison.Ordinal))
                {
                    sum += tally.Connected;
                }
            }

            return sum;
        }

        private static bool TryDayOf(RoundOutcome round, TimeZoneInfo zone, out DateTime day)
        {
            day = default;
            if (round == null) return false;
            if (!ProgressionCalendar.TryParseUtc(round.EndedAtUtc, out var utc)) return false;
            day = ProgressionCalendar.DayOfRound(round.LocalDay, utc, zone);
            return true;
        }

        private static void Report(List<string> problems, string message)
        {
            if (message != null) problems?.Add(message);
        }
    }
}
