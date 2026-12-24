using System;
using System.Collections.Generic;

namespace CluckWars.Progression
{
    /// <summary>
    /// Picks the week's weekly goals from the shipped <see cref="GoalTemplateSO"/> catalogue.
    /// Pure and total: the same week and catalogue always produce the same goals, on any device,
    /// with nothing stored — that is what lets the rotation "expose the refresh day, never a ticking
    /// countdown" (the plan's own words): the UI just formats <see cref="ProgressionCalendar.IsoWeekStart"/>
    /// of next week, it never counts down to it.
    /// <para>
    /// <b>The past is never re-dealt.</b> Only templates active that week
    /// (<see cref="GoalTemplateSO.IsActiveForWeek"/>) are dealt, in catalogue order, with the seed the
    /// rotation has always used, so appending a template with a later start leaves every earlier week as it was.
    /// </para>
    /// <para>
    /// <b>Class mission.</b> Every <see cref="ProgressionConfigSO.ClassMissionEveryWeeks"/>-th week
    /// (counted on a week ordinal that is continuous across years) deals two normal goals plus the class
    /// mission template, whose class cycles through every role. With the minimum of 2, two mission weeks are
    /// never adjacent.
    /// </para>
    /// </summary>
    public static class GoalRotation
    {
        public const int GoalsPerWeek = 3;

        /// <summary>Monday 2024-01-01: week 0 of the continuous week ordinal the class mission rhythm counts on.</summary>
        private static readonly DateTime OrdinalEpoch = new DateTime(2024, 1, 1);

        /// <summary>One selected goal for the week: which template, which of its tiers, and for a class mission, which class.</summary>
        public readonly struct Selection
        {
            public Selection(GoalTemplateSO template, int tierIndex, string roleKey = null)
            {
                Template = template;
                TierIndex = tierIndex;
                RoleKey = roleKey;
            }

            public GoalTemplateSO Template { get; }
            public int TierIndex { get; }

            /// <summary>The class a class mission asks for; null for every other goal.</summary>
            public string RoleKey { get; }

            public bool IsClassMission => RoleKey != null;
        }

        /// <summary>
        /// Whole weeks since Monday 2024-01-01 (negative before it). Continuous across year boundaries, unlike the
        /// ISO week number, so an "every Nth week" rhythm has no seam at New Year.
        /// </summary>
        public static int WeekOrdinal(DateTime weekStart) =>
            (int)Math.Floor((ProgressionCalendar.IsoWeekStart(weekStart) - OrdinalEpoch).TotalDays / 7.0);

        /// <summary>True when the week of <paramref name="weekStart"/> carries a class mission. Never when <paramref name="everyWeeks"/> is below 2.</summary>
        public static bool IsMissionWeek(DateTime weekStart, int everyWeeks) =>
            everyWeeks >= 2 && Mod(WeekOrdinal(weekStart), everyWeeks) == 0;

        /// <summary>The class the week's class mission names (cycling through <see cref="UnlockKeyTable.RoleKeys"/>), or null when it is not a mission week.</summary>
        public static string MissionRoleFor(DateTime weekStart, int everyWeeks)
        {
            if (!IsMissionWeek(weekStart, everyWeeks)) return null;
            var roles = UnlockKeyTable.RoleKeys;
            return roles.Count == 0 ? null : roles[Mod(WeekOrdinal(weekStart) / everyWeeks, roles.Count)];
        }

        /// <summary>
        /// Up to <see cref="GoalsPerWeek"/> distinct templates for the week of <paramref name="weekStart"/>
        /// (any day of the week is accepted; its ISO week is used), each with one seeded tier. In a mission week the
        /// last one is the class mission. Fewer than <see cref="GoalsPerWeek"/> only when the active catalogue
        /// itself is smaller. Never throws: a null catalogue, or one where nothing is usable and active that week,
        /// returns an empty list.
        /// </summary>
        /// <param name="config">Supplies <see cref="ProgressionConfigSO.ClassMissionEveryWeeks"/>; null means no class missions.</param>
        public static IReadOnlyList<Selection> ForWeek(DateTime weekStart, IReadOnlyList<GoalTemplateSO> templates,
            ProgressionConfigSO config)
        {
            var monday = ProgressionCalendar.IsoWeekStart(weekStart);
            string weekStartDay = ProgressionCalendar.FormatDay(monday);

            // Catalogue order, so the shuffle is reproducible independent of however the caller's array happens
            // to be ordered in memory.
            var normal = new List<GoalTemplateSO>();
            GoalTemplateSO mission = null;
            if (templates != null)
            {
                foreach (var template in templates)
                {
                    if (template == null || template.Problem() != null || !template.IsActiveForWeek(weekStartDay)) continue;
                    if (!template.IsClassMission) normal.Add(template);
                    else if (mission == null) mission = template;
                }
            }

            string missionRole = mission != null ? MissionRoleFor(monday, config != null ? config.ClassMissionEveryWeeks : 0) : null;
            bool missionWeek = missionRole != null;

            if (normal.Count == 0 && !missionWeek) return Array.Empty<Selection>();

            var rng = new Random(StableHash(ProgressionCalendar.IsoWeekKey(monday)));
            var indices = new List<int>(normal.Count);
            for (int i = 0; i < normal.Count; i++) indices.Add(i);
            for (int i = indices.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (indices[i], indices[j]) = (indices[j], indices[i]);
            }

            int normalCount = Math.Min(missionWeek ? GoalsPerWeek - 1 : GoalsPerWeek, normal.Count);
            var result = new List<Selection>(GoalsPerWeek);
            for (int i = 0; i < normalCount; i++)
            {
                var template = normal[indices[i]];
                result.Add(new Selection(template, rng.Next(template.Tiers.Length)));
            }

            if (missionWeek) result.Add(new Selection(mission, rng.Next(mission.Tiers.Length), missionRole));

            return result;
        }

        private static int Mod(int value, int modulus) => ((value % modulus) + modulus) % modulus;

        /// <summary>Small ordinal string hash — deterministic across runs and platforms, unlike <see cref="string.GetHashCode()"/>.</summary>
        private static int StableHash(string s)
        {
            unchecked
            {
                int hash = 23;
                for (int i = 0; i < s.Length; i++) hash = hash * 31 + s[i];
                return hash;
            }
        }
    }
}
