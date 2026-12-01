using System.Collections.Generic;
using System.Globalization;
using CluckWars.Localization;

namespace CluckWars.UI
{
    /// <summary>
    /// The player-facing words of progression content: the name and description of every weekly goal, daily task,
    /// ramp step and record, and the name of every kit the ramp opens, record group and banner, looked up by the content's stable key.
    /// </summary>
    /// <remarks>
    /// <b>Why this lives in UI.</b> Progression compiles into Gameplay and may not import
    /// <c>CluckWars.Localization</c>, so a goal or record carries only its stable key and, as an editor label and
    /// fallback, an English prose field. The UI resolves the key here, to a <see cref="UiKeys"/> constant, and fills
    /// the template with the numbers the content itself carries (a goal's target, a record's headline value), so a
    /// number is never typed in prose twice (CODE-TEXT-10).
    /// <para>
    /// <b>A key with no row.</b> Content added without a row here still shows its asset prose, and says so once
    /// through <see cref="UiText.ReportProblem"/>; <c>ProgressionTextTests</c> fails the build of any shipped content
    /// that has no row, so the fallback is for a mod or a future asset, not for shipped play.
    /// </para>
    /// Every template is filled with the same three named arguments, <c>{n}</c>, <c>{class}</c> and <c>{bar}</c>; a template uses
    /// the ones it needs. <c>ProgressionTextTests</c> pins that each template needs only these.
    /// </remarks>
    public static class ProgressionText
    {
        private const string NumberArg = "n";
        private const string ClassArg = "class";
        private const string BarArg = "bar";

        /// <summary>Content key to (name row, body row). The body is a description, or an objective for a ramp step.</summary>
        private static readonly Dictionary<string, (string Name, string Body)> Table = new()
        {
            ["goal.bank_total"] = (UiKeys.ProgressionGoalBankTotalName, UiKeys.ProgressionGoalBankTotalDesc),
            ["goal.play_rounds"] = (UiKeys.ProgressionGoalPlayRoundsName, UiKeys.ProgressionGoalPlayRoundsDesc),
            ["goal.use_moves"] = (UiKeys.ProgressionGoalUseMovesName, UiKeys.ProgressionGoalUseMovesDesc),
            ["goal.land_hits"] = (UiKeys.ProgressionGoalLandHitsName, UiKeys.ProgressionGoalLandHitsDesc),
            ["goal.good_rounds"] = (UiKeys.ProgressionGoalGoodRoundsName, UiKeys.ProgressionGoalGoodRoundsDesc),
            ["goal.class_mission"] = (UiKeys.ProgressionGoalClassMissionName, UiKeys.ProgressionGoalClassMissionDesc),

            ["daily.play_a_round"] = (UiKeys.ProgressionDailyPlayARoundName, UiKeys.ProgressionDailyPlayARoundDesc),
            ["daily.bank_5"] = (UiKeys.ProgressionDailyBank5Name, UiKeys.ProgressionDailyBank5Desc),
            ["daily.moves_10"] = (UiKeys.ProgressionDailyMoves10Name, UiKeys.ProgressionDailyMoves10Desc),
            ["daily.hits_3"] = (UiKeys.ProgressionDailyHits3Name, UiKeys.ProgressionDailyHits3Desc),
            ["daily.bank_10"] = (UiKeys.ProgressionDailyBank10Name, UiKeys.ProgressionDailyBank10Desc),

            ["ramp.first_cluck"] = (UiKeys.ProgressionRampFirstCluckName, UiKeys.ProgressionRampFirstCluckObjective),
            ["ramp.getting_robbed"] = (UiKeys.ProgressionRampGettingRobbedName, UiKeys.ProgressionRampGettingRobbedObjective),
            ["ramp.your_loadout"] = (UiKeys.ProgressionRampYourLoadoutName, UiKeys.ProgressionRampYourLoadoutObjective),
            ["ramp.other_chickens"] = (UiKeys.ProgressionRampOtherChickensName, UiKeys.ProgressionRampOtherChickensObjective),

            ["record.full_coop"] = (UiKeys.ProgressionRecordFullCoopName, UiKeys.ProgressionRecordFullCoopDesc),
            ["record.the_unbanked"] = (UiKeys.ProgressionRecordTheUnbankedName, UiKeys.ProgressionRecordTheUnbankedDesc),
            ["record.featherweight_hauler"] = (UiKeys.ProgressionRecordFeatherweightHaulerName, UiKeys.ProgressionRecordFeatherweightHaulerDesc),
            ["record.devoted"] = (UiKeys.ProgressionRecordDevotedName, UiKeys.ProgressionRecordDevotedDesc),
            ["record.whole_flock"] = (UiKeys.ProgressionRecordWholeFlockName, UiKeys.ProgressionRecordWholeFlockDesc),
            ["record.three_time_thief"] = (UiKeys.ProgressionRecordThreeTimeThiefName, UiKeys.ProgressionRecordThreeTimeThiefDesc),
            ["record.highway_hen"] = (UiKeys.ProgressionRecordHighwayHenName, UiKeys.ProgressionRecordHighwayHenDesc),
            ["record.empty_beak"] = (UiKeys.ProgressionRecordEmptyBeakName, UiKeys.ProgressionRecordEmptyBeakDesc),
        };

        /// <summary>Kit (variant) key to its name row. A kit's name is the same word wherever it is shown.</summary>
        private static readonly Dictionary<string, string> Kits = new()
        {
            ["passive.bully"] = UiKeys.ProgressionKitBully,
            ["passive.enforcer"] = UiKeys.ProgressionKitEnforcer,
            ["passive.hoarder"] = UiKeys.ProgressionKitHoarder,
            ["passive.bulwark"] = UiKeys.ProgressionKitBulwark,
            ["passive.slippery"] = UiKeys.ProgressionKitSlippery,
            ["passive.featherfoot"] = UiKeys.ProgressionKitFeatherfoot,
            ["passive.spoiler"] = UiKeys.ProgressionKitSpoiler,
            ["passive.thief"] = UiKeys.ProgressionKitThief,
        };

        /// <summary>Record group (the <c>RecordGroup</c> member's name, as the identity lists it) to its name row: the profile's filter chips and a record's caption.</summary>
        private static readonly Dictionary<string, string> Groups = new()
        {
            ["Foraging"] = UiKeys.ProgressionRecordGroupForaging,
            ["Thievery"] = UiKeys.ProgressionRecordGroupThievery,
            ["Denial"] = UiKeys.ProgressionRecordGroupDenial,
            ["Mastery"] = UiKeys.ProgressionRecordGroupMastery,
        };

        /// <summary>Banner key (<c>banner.*</c>) to its name row.</summary>
        private static readonly Dictionary<string, string> Banners = new()
        {
            ["banner.barnwood"] = UiKeys.ProgressionBannerBarnwood,
            ["banner.harvest"] = UiKeys.ProgressionBannerHarvest,
            ["banner.midnight"] = UiKeys.ProgressionBannerMidnight,
        };

        /// <summary>Every content key this table has rows for.</summary>
        public static IEnumerable<string> ContentKeys => Table.Keys;

        /// <summary>Every kit key this table has a name for.</summary>
        public static IEnumerable<string> KitKeys => Kits.Keys;

        /// <summary>Every record group this table has a name for.</summary>
        public static IEnumerable<string> GroupKeys => Groups.Keys;

        /// <summary>Every banner key this table has a name for.</summary>
        public static IEnumerable<string> BannerKeys => Banners.Keys;

        /// <summary>The two <see cref="UiKeys"/> rows behind a content key, or false when the table has none.</summary>
        public static bool TryGetRows(string contentKey, out string nameRow, out string bodyRow)
        {
            nameRow = bodyRow = null;
            if (string.IsNullOrEmpty(contentKey) || !Table.TryGetValue(contentKey, out var rows)) return false;

            nameRow = rows.Name;
            bodyRow = rows.Body;
            return true;
        }

        /// <summary>The kit's name row, or false when the table has none.</summary>
        public static bool TryGetKitRow(string variantKey, out string nameRow)
        {
            nameRow = null;
            return !string.IsNullOrEmpty(variantKey) && Kits.TryGetValue(variantKey, out nameRow);
        }

        /// <summary>The record group's name row, or false when the table has none.</summary>
        public static bool TryGetGroupRow(string group, out string nameRow)
        {
            nameRow = null;
            return !string.IsNullOrEmpty(group) && Groups.TryGetValue(group, out nameRow);
        }

        /// <summary>The banner's name row, or false when the table has none.</summary>
        public static bool TryGetBannerRow(string bannerKey, out string nameRow)
        {
            nameRow = null;
            return !string.IsNullOrEmpty(bannerKey) && Banners.TryGetValue(bannerKey, out nameRow);
        }

        // ---- Goals ---------------------------------------------------------------------

        /// <param name="target">The goal's target this week (<c>GoalView.Target</c>).</param>
        public static string GoalName(string key, string fallback, float target) => Name(key, fallback, target, null);

        /// <param name="classLabel">The week's class, for a class mission; ignored by every other goal.</param>
        /// <param name="perRoundAtLeast">The goal's per-round bar (<c>GoalTemplateSO.PerRoundAtLeast</c>, "Good Rounds"); 0 and ignored by every other goal.</param>
        public static string GoalDescription(string key, string fallback, float target, string classLabel, float perRoundAtLeast = 0f) =>
            Resolve(key, fallback, target, classLabel, body: true, perRoundAtLeast);

        // ---- Daily task -------------------------------------------------------------------

        /// <param name="target">The number the task asks for (<c>DailyTaskView.Target</c>).</param>
        public static string DailyName(string key, string fallback, float target) => Name(key, fallback, target, null);

        public static string DailyDescription(string key, string fallback, float target) => Body(key, fallback, target, null);

        // ---- Ramp ----------------------------------------------------------------------

        public static string RampName(string key, string fallback) => Name(key, fallback, 0f, null);

        /// <param name="target">The number the step asks for (<c>RampView.Target</c>); unused by the sequential step.</param>
        public static string RampObjective(string key, string fallback, float target) => Body(key, fallback, target, null);

        // ---- Records -------------------------------------------------------------------

        public static string RecordName(string key, string fallback) => Name(key, fallback, 0f, null);

        /// <summary>A record's title is its name: the nameplate shows the same words the record list does.</summary>
        public static string RecordTitle(string key, string fallback) => Name(key, fallback, 0f, null);

        /// <param name="value">The number the description names (<c>RecordView.HeadlineValue</c>).</param>
        public static string RecordDescription(string key, string fallback, float value) => Body(key, fallback, value, null);

        // ---- Kits ----------------------------------------------------------------------

        /// <summary>The kit's name for the player; <paramref name="fallback"/> (its own display name) for a kit with no row.</summary>
        public static string KitName(string variantKey, string fallback)
        {
            if (TryGetKitRow(variantKey, out string row)) return UiText.Get(row);
            return Fallback("kit", variantKey, fallback);
        }

        // ---- Record groups and banners -----------------------------------------------------

        /// <summary>The group's name for the player (callers upper-case it for a chip); the group's own name for one with no row, said once.</summary>
        public static string GroupName(string group)
        {
            if (TryGetGroupRow(group, out string row)) return UiText.Get(row);
            return Fallback("group", group, group);
        }

        /// <summary>The banner's name for the player; <paramref name="fallback"/> (its asset's display name) for a banner with no row.</summary>
        public static string BannerName(string bannerKey, string fallback)
        {
            if (TryGetBannerRow(bannerKey, out string row)) return UiText.Get(row);
            return Fallback("banner", bannerKey, fallback);
        }

        // ---- Shared ----------------------------------------------------------------------

        private static string Name(string key, string fallback, float number, string classLabel) =>
            Resolve(key, fallback, number, classLabel, body: false);

        private static string Body(string key, string fallback, float number, string classLabel) =>
            Resolve(key, fallback, number, classLabel, body: true);

        private static string Resolve(string key, string fallback, float number, string classLabel, bool body, float bar = 0f)
        {
            if (!TryGetRows(key, out string nameRow, out string bodyRow)) return Fallback("content", key, fallback);

            var args = new Dictionary<string, object> { [NumberArg] = Number(number), [BarArg] = Number(bar) };
            if (classLabel != null) args[ClassArg] = classLabel;
            return UiText.Format(body ? bodyRow : nameRow, args);
        }

        /// <summary>
        /// The asset's own prose for content the table does not know. Said once, because a row is missing: shipped
        /// content is pinned by <c>ProgressionTextTests</c>, so this is a wiring gap, not a normal state.
        /// </summary>
        private static string Fallback(string kind, string key, string fallback)
        {
            if (!string.IsNullOrEmpty(key))
            {
                UiText.ReportProblem("progression.text:" + kind + ":" + key,
                    $"ProgressionText has no row for {kind} '{key}', so its asset prose is shown. Add the rows to " +
                    "UiText.csv and the table in ProgressionText.cs.");
            }

            return !string.IsNullOrEmpty(fallback) ? fallback : key ?? string.Empty;
        }

        /// <summary>A number for display. Invariant always: the default would print <c>1,5</c> on an es-ES machine.</summary>
        public static string Number(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);
    }
}
