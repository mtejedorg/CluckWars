using System;
using System.Collections.Generic;

namespace CluckWars.Progression
{
    /// <summary>
    /// The one single-round objective offered for the local day: shown before the day's first round,
    /// <b>open all day</b> — a bad first round never burns it, because completion is "any evaluable
    /// round today satisfied it", not "the first round did". Hidden entirely while the ramp runs
    /// (<see cref="ProgressionUnlocks.DailyTask"/> is null then).
    /// </summary>
    /// <remarks>
    /// Reuses <see cref="RecordCondition"/>/<see cref="RecordMetric"/> rather than inventing a second
    /// per-round predicate shape: a daily task and a single-round record ask the exact same kind of
    /// question ("did one round's facts satisfy this"), so <see cref="RecordEngine.MetricOf"/> is the
    /// one place that reads a <see cref="RoundOutcome"/> into a number. Unlike
    /// <see cref="GoalTemplateSO"/>, there is no asset catalogue for these: the pool is small, fixed
    /// for this pitch milestone, and not designer-authored per the plan, so it is a plain in-code
    /// table rather than a folder of near-identical assets.
    /// <para>
    /// <b>Append-only, kit-neutral.</b> A day is dealt only over the templates active that day
    /// (<see cref="Template.ActiveFromDay"/> / <see cref="Template.RetiredFromDay"/>), in catalogue order, so
    /// appending a template with a later start never re-deals a past day (<c>ProgressionCatalogueTests</c> pins
    /// the shipped entries against a committed snapshot; retire by date, never delete). Every template must be
    /// reachable by every kit (<c>ARCH-PRG-07</c>, <c>ProgressionKitReachTests</c>): only banking, finishing a
    /// round and moves used qualify (hits landed are kit-bound: the Hoarder lands about one a round, the Enforcer about seven).
    /// </para>
    /// </remarks>
    public static class DailyTask
    {
        /// <summary>One candidate daily task: a stable key, display text and the conditions a round must meet.</summary>
        public sealed class Template
        {
            public Template(string key, string displayName, string description, RecordCondition[] conditions,
                string activeFromDay = "", string retiredFromDay = "", bool barFromGoodRounds = false)
            {
                BarFromGoodRounds = barFromGoodRounds;
                Key = key;
                DisplayName = displayName;
                Description = description;
                Conditions = conditions ?? Array.Empty<RecordCondition>();
                ActiveFromDay = activeFromDay ?? string.Empty;
                RetiredFromDay = retiredFromDay ?? string.Empty;
            }

            public string Key { get; }

            /// <summary>
            /// True when this task's banked bar is not written here but read from the Good Rounds goal
            /// (<see cref="GoodRoundsBar"/>), so the two never diverge (PA-17a). Such a template holds an
            /// unreachable placeholder until <see cref="Resolve"/> fills the bar in.
            /// </summary>
            public bool BarFromGoodRounds { get; }

            public string DisplayName { get; }
            public string Description { get; }

            /// <summary>Every condition must hold on the same round. Empty means "finish any round".</summary>
            public RecordCondition[] Conditions { get; }

            /// <summary>The first local day (<c>yyyy-MM-dd</c>) this template is dealt. Empty means "always" (test fixtures only).</summary>
            public string ActiveFromDay { get; }

            /// <summary>The first local day (<c>yyyy-MM-dd</c>) this template is no longer dealt. Empty means never retired.</summary>
            public string RetiredFromDay { get; }

            /// <summary><c>yyyy-MM-dd</c> sorts as text, so the comparison is ordinal.</summary>
            public bool IsActiveOn(string dayKey) =>
                !string.IsNullOrEmpty(dayKey) &&
                string.CompareOrdinal(dayKey, ActiveFromDay) >= 0 &&
                (RetiredFromDay.Length == 0 || string.CompareOrdinal(dayKey, RetiredFromDay) < 0);
        }

        /// <summary>The stable key of the Good Rounds goal asset, the one home of the "bank this much in a round" bar.</summary>
        public const string GoodRoundsGoalKey = "goal.good_rounds";

        /// <summary>
        /// The Good Rounds goal's per-round bar from <paramref name="config"/>, or 0 when the config has no
        /// such goal (or no positive bar). Not date-filtered: the bar is a property of the goal, not of a week.
        /// </summary>
        public static float GoodRoundsBar(ProgressionConfigSO config)
        {
            var goals = config != null ? config.GoalTemplates : null;
            if (goals == null) return 0f;

            for (int i = 0; i < goals.Length; i++)
            {
                var goal = goals[i];
                if (goal == null || goal.Metric != GoalMetric.RoundsBankedAtLeast) continue;
                if (!string.Equals(goal.Key, GoodRoundsGoalKey, StringComparison.Ordinal)) continue;
                return goal.PerRoundAtLeast > 0f ? goal.PerRoundAtLeast : 0f;
            }

            return 0f;
        }

        /// <summary>
        /// <paramref name="template"/> with its bar read from <paramref name="config"/>: the same instance for a
        /// template that carries its own numbers, a copy for one that takes the Good Rounds bar. With no bar in
        /// the config the placeholder stays, so the task can never be met (and shows no number) rather than
        /// being met by every round.
        /// </summary>
        public static Template Resolve(Template template, ProgressionConfigSO config)
        {
            if (template == null || !template.BarFromGoodRounds) return template;

            float bar = GoodRoundsBar(config);
            if (!(bar > 0f)) return template;

            var conditions = new RecordCondition[template.Conditions.Length];
            for (int i = 0; i < conditions.Length; i++)
            {
                conditions[i] = template.Conditions[i];
                if (conditions[i].Metric == RecordMetric.BankedTotal) conditions[i].Value = bar;
            }

            return new Template(template.Key, template.DisplayName, template.Description, conditions,
                template.ActiveFromDay, template.RetiredFromDay, barFromGoodRounds: true);
        }

        /// <summary>The day's task with its bar resolved from <paramref name="config"/>. What play and the fold use.</summary>
        public static Template ForDay(string dayKey, ProgressionConfigSO config) => Resolve(ForDay(dayKey), config);

        /// <summary>The Monday the shipped catalogue was re-baselined on: nothing is dealt, counted or paid before it.</summary>
        public const string ShippedFromDay = "2026-11-30";

        /// <summary>
        /// The fixed daily-task catalogue, append-only. Every one is completable while losing (Maestro's ruling,
        /// restated for slice 4): none of these conditions touch <see cref="RecordMetric.Placement"/>. Every one is
        /// reachable by every kit: none asks for a steal, a disable or a control hit.
        /// </summary>
        public static readonly IReadOnlyList<Template> Templates = new[]
        {
            new Template("daily.play_a_round", "Play a Round", "Finish one round — any placement.",
                Array.Empty<RecordCondition>(), ShippedFromDay),
            new Template("daily.bank_5", "Bank 5", "Bank at least 5 in one round.",
                new[] { new RecordCondition { Metric = RecordMetric.BankedTotal, Comparison = RecordComparison.AtLeast, Value = 5f } },
                ShippedFromDay),
            new Template("daily.moves_10", "Use 10 Moves", "Use your moves 10 times in one round.",
                new[] { new RecordCondition { Metric = RecordMetric.AbilityCasts, Comparison = RecordComparison.AtLeast, Value = 10f } },
                ShippedFromDay),
            new Template("daily.hits_3", "Land 3 Hits", "Land 3 hits with any move in one round.",
                new[] { new RecordCondition { Metric = RecordMetric.AbilitiesConnected, Comparison = RecordComparison.AtLeast, Value = 3f } },
                ShippedFromDay, retiredFromDay: "2026-11-30"),
            // The bar is the Good Rounds goal's (GoodRoundsBar), not a literal here: the key keeps its "10" for the
            // saved id and the text rows, the number comes from the asset.
            new Template("daily.bank_10", "Bank 10", "Bank at least 10 in one round.",
                new[] { new RecordCondition { Metric = RecordMetric.BankedTotal, Comparison = RecordComparison.AtLeast, Value = float.PositiveInfinity } },
                ShippedFromDay, barFromGoodRounds: true),
        };

        /// <summary>
        /// The day's task, seeded by <paramref name="dayKey"/> (<see cref="ProgressionCalendar.FormatDay"/>
        /// shape) so every device and every reload picks the same one without storing a choice. Dealt over the
        /// templates active that day, in catalogue order. Null when none is active that day (before the catalogue
        /// started): the day has no task and pays nothing. Never throws: an empty or unrecognised key still
        /// resolves, to null or a real template.
        /// </summary>
        public static Template ForDay(string dayKey) => ForDay(dayKey, Templates);

        /// <summary><see cref="ForDay(string)"/> over an explicit catalogue (the shipped one in play, a synthetic one in tests).</summary>
        public static Template ForDay(string dayKey, IReadOnlyList<Template> templates)
        {
            if (templates == null) return null;

            int active = 0;
            for (int i = 0; i < templates.Count; i++)
                if (templates[i].IsActiveOn(dayKey)) active++;
            if (active == 0) return null;

            int pick = (int)((uint)StableHash(dayKey ?? string.Empty) % (uint)active);
            for (int i = 0; i < templates.Count; i++)
            {
                if (!templates[i].IsActiveOn(dayKey)) continue;
                if (pick-- == 0) return templates[i];
            }

            return null; // unreachable: pick < active
        }

        /// <summary>True when every condition of <paramref name="template"/> holds on <paramref name="round"/>. Total: a null template or round is not satisfied.</summary>
        public static bool IsSatisfiedBy(Template template, RoundOutcome round)
        {
            if (template == null || round == null) return false;
            for (int i = 0; i < template.Conditions.Length; i++)
            {
                var condition = template.Conditions[i];
                float actual = RecordEngine.MetricOf(round, condition.Metric);
                if (!condition.Holds(actual)) return false;
            }

            return true;
        }

        /// <summary>Same small ordinal string hash <see cref="GoalRotation"/> uses, kept independent so neither's shuffle depends on the other's seed derivation.</summary>
        private static int StableHash(string s)
        {
            unchecked
            {
                int hash = 17;
                for (int i = 0; i < s.Length; i++) hash = hash * 31 + s[i];
                return hash;
            }
        }
    }
}
