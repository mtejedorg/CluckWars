using System;
using System.Collections.Generic;
using System.Globalization;
using CluckWars.Localization;
using CluckWars.Logging;
using CluckWars.Progression;
using UnityEngine;
using UnityEngine.UIElements;

namespace CluckWars.UI
{
    /// <summary>
    /// Binds the profile page: the nameplate and its pickers, every record (earned or not) and the
    /// career. A plain C# object owned by <see cref="MenuUiController"/>, not a MonoBehaviour — the
    /// page is one cloned UXML tree inside the menu's document.
    /// </summary>
    /// <remarks>
    /// <b>It reads, it never derives.</b> Everything shown comes from
    /// <see cref="IProgressionService.Identity"/>, which the service refolds from the journal. This
    /// class decides no truth of its own — including which parts are selectable, which the service
    /// refuses anyway.
    /// <para>
    /// <b>No typed words.</b> Every player-facing string is a <see cref="UiKeys"/> row in <c>UiText.csv</c>; the words of
    /// goals, records and kits are resolved by <see cref="ProgressionText"/> from their stable keys.
    /// </para>
    /// <para>
    /// <b>No free text and no glyphs.</b> There is no <c>TextField</c> here: names are generated and
    /// re-rolled. Rings, pips and locked pickers are USS shapes, because LilitaOne has no check, star,
    /// padlock or arrow to draw them with (see <c>Assets/UI/Styles/Profile.uss</c>).
    /// </para>
    /// </remarks>
    public sealed class ProfileController : IDisposable
    {
        private const string Source = "MenuUI";

        /// <summary>The filter that shows everything. Not a group name, so it cannot collide with one.</summary>
        private const string AllFilter = "";

        private readonly VisualElement _page;
        private readonly IProgressionService _progression;
        private readonly ILogService _log;
        private readonly Func<string, string> _roleLabel;
        private readonly Func<string, Color> _roleTint;

        private VisualElement _content, _plate, _emblem, _titleChoices, _emblemChoices, _bannerChoices;
        private VisualElement _recordFilters, _recordList, _careerGrid, _bestGrid, _recentStrip, _roleList;
        private VisualElement _weekSection, _weekGoals;
        private Label _notReady, _plateName, _plateTitle, _emblemLevel, _recordsEmpty, _recentEmpty, _weekSummary;
        private Button _rerollBtn;

        /// <summary>The USS banner class currently on the plate, so the next one can replace it.</summary>
        private string _plateBannerClass;

        private string _groupFilter = AllFilter;
        private bool _losingOnly;
        private bool _subscribed;

        /// <param name="roleLabel">Turns a role key into the name the player knows it by.</param>
        /// <param name="roleTint">Turns a role key into its class colour, for the emblem ring.</param>
        public ProfileController(VisualElement page, IProgressionService progression, ILogService log,
            Func<string, string> roleLabel, Func<string, Color> roleTint)
        {
            _page = page;
            _progression = progression;
            _log = log;
            _roleLabel = roleLabel ?? (key => key);
            _roleTint = roleTint ?? (_ => UiGfx.TextPrimary);

            Bind();
        }

        private void Bind()
        {
            if (_page == null) return;

            _content = UiElements.Query<VisualElement>(_page, "ProfileContent", _log, Source);
            _notReady = UiElements.Query<Label>(_page, "ProfileNotReady", _log, Source);
            _plate = UiElements.Query<VisualElement>(_page, "PlatePreview", _log, Source);
            _emblem = UiElements.Query<VisualElement>(_page, "PlateEmblem", _log, Source);
            _emblemLevel = UiElements.Query<Label>(_page, "PlateEmblemLevel", _log, Source);
            _plateName = UiElements.Query<Label>(_page, "PlateName", _log, Source);
            _plateTitle = UiElements.Query<Label>(_page, "PlateTitle", _log, Source);
            _titleChoices = UiElements.Query<VisualElement>(_page, "TitleChoices", _log, Source);
            _emblemChoices = UiElements.Query<VisualElement>(_page, "EmblemChoices", _log, Source);
            _bannerChoices = UiElements.Query<VisualElement>(_page, "BannerChoices", _log, Source);
            _recordFilters = UiElements.Query<VisualElement>(_page, "RecordFilters", _log, Source);
            _recordList = UiElements.Query<VisualElement>(_page, "RecordList", _log, Source);
            _recordsEmpty = UiElements.Query<Label>(_page, "RecordsEmpty", _log, Source);
            _careerGrid = UiElements.Query<VisualElement>(_page, "CareerGrid", _log, Source);
            _bestGrid = UiElements.Query<VisualElement>(_page, "BestGrid", _log, Source);
            _recentStrip = UiElements.Query<VisualElement>(_page, "RecentStrip", _log, Source);
            _recentEmpty = UiElements.Query<Label>(_page, "RecentEmpty", _log, Source);
            _roleList = UiElements.Query<VisualElement>(_page, "RoleList", _log, Source);
            _weekSection = UiElements.Query<VisualElement>(_page, "WeekSection", _log, Source);
            _weekGoals = UiElements.Query<VisualElement>(_page, "WeekGoals", _log, Source);
            _weekSummary = UiElements.Query<Label>(_page, "WeekSummary", _log, Source);

            _rerollBtn = UiElements.Query<Button>(_page, "RerollNameBtn", _log, Source);
            if (_rerollBtn != null) _rerollBtn.clicked += RerollName;

            if (_progression == null)
            {
                // IProgressionService is bound project-wide, so a null here is a wiring bug — and the
                // page would silently read as "you have done nothing" rather than "unavailable".
                _log?.Error(Source, "IProgressionService was not injected, so the profile page stays on its " +
                    "unavailable message. Check the ProjectInstaller bindings.");
                Refresh();
                return;
            }

            _progression.OnIdentityChanged += OnIdentityChanged;
            _progression.OnProfileChanged += OnProfileChanged;
            _progression.OnUnlocksChanged += OnUnlocksChanged;
            _subscribed = true;
            Refresh();
        }

        public void Dispose()
        {
            if (_rerollBtn != null) _rerollBtn.clicked -= RerollName;
            if (!_subscribed || _progression == null) return;

            _progression.OnIdentityChanged -= OnIdentityChanged;
            _progression.OnProfileChanged -= OnProfileChanged;
            _progression.OnUnlocksChanged -= OnUnlocksChanged;
            _subscribed = false;
        }

        private void OnIdentityChanged(ProgressionIdentity identity) => Refresh();
        private void OnProfileChanged(ProgressionProfile profile) => Refresh();
        private void OnUnlocksChanged(ProgressionUnlocks unlocks) => Refresh();

        private void RerollName()
        {
            // The service writes the new name to the journal before it changes anything, and raises
            // OnIdentityChanged when it has. A false is already logged there; nothing to do here but
            // leave the old name on screen, which is the truth.
            _progression?.TryRerollName();
        }

        private void Select(NameplateSlot slot, string key)
        {
            _progression?.TrySelectNameplatePart(slot, key);
        }

        // ---- Refresh ---------------------------------------------------------------------

        /// <summary>Redraws the whole page from the current snapshot. Cheap enough to do wholesale.</summary>
        public void Refresh()
        {
            bool ready = _progression != null && _progression.IsReady;
            UiElements.SetShown(_content, ready);
            UiElements.SetShown(_notReady, !ready);
            if (!ready) return;

            var identity = _progression.Identity;
            DrawPlate(identity);
            DrawTitleChoices(identity);
            DrawEmblemChoices(identity);
            DrawBannerChoices(identity);
            DrawWeek(_progression.Unlocks);
            DrawFilters(identity);
            DrawRecords(identity);
            DrawCareer(identity, _progression.Profile);
            DrawRoles(identity);
        }

        private void DrawPlate(ProgressionIdentity identity)
        {
            var plate = identity.Plate;

            if (_plateName != null)
            {
                _plateName.text = plate.Name ?? string.Empty;
                UiElements.SetShown(_plateName, plate.HasName);
            }

            if (_plateTitle != null)
            {
                _plateTitle.text = ProgressionText.RecordTitle(plate.TitleKey, plate.TitleText) ?? string.Empty;
                UiElements.SetShown(_plateTitle, !string.IsNullOrEmpty(plate.TitleText));
            }

            PaintEmblem(_emblem, _emblemLevel, plate.EmblemRoleKey, plate.EmblemMasteryLevel);

            if (_plate == null) return;
            if (!string.IsNullOrEmpty(_plateBannerClass)) _plate.RemoveFromClassList(_plateBannerClass);
            _plateBannerClass = plate.BannerUssClass;
            if (!string.IsNullOrEmpty(_plateBannerClass)) _plate.AddToClassList(_plateBannerClass);
        }

        /// <summary>Tints one emblem ring and writes the mastery level inside it.</summary>
        private void PaintEmblem(VisualElement ring, Label level, string roleKey, int masteryLevel)
        {
            if (ring != null && !string.IsNullOrEmpty(roleKey))
            {
                var tint = _roleTint(roleKey);
                ring.style.borderTopColor = tint;
                ring.style.borderBottomColor = tint;
                ring.style.borderLeftColor = tint;
                ring.style.borderRightColor = tint;
            }

            if (level != null) level.text = masteryLevel.ToString(CultureInfo.InvariantCulture);
        }

        private void DrawTitleChoices(ProgressionIdentity identity)
        {
            if (_titleChoices == null) return;
            _titleChoices.Clear();

            // "No title" first: taking one off has to be as easy as putting one on.
            _titleChoices.Add(Pick(UiText.Get(UiKeys.ProfileTitleNone), owned: true, on: string.IsNullOrEmpty(identity.Plate.TitleKey),
                () => Select(NameplateSlot.Title, string.Empty)));

            foreach (var record in identity.Records)
            {
                if (string.IsNullOrEmpty(record.Title)) continue;

                string key = record.Key;
                _titleChoices.Add(Pick(ProgressionText.RecordTitle(key, record.Title).ToUpperInvariant(), record.Earned,
                    string.Equals(key, identity.Plate.TitleKey, StringComparison.Ordinal),
                    () => Select(NameplateSlot.Title, key)));
            }
        }

        private void DrawEmblemChoices(ProgressionIdentity identity)
        {
            if (_emblemChoices == null) return;
            _emblemChoices.Clear();

            foreach (var role in identity.Roles)
            {
                string key = role.RoleKey;
                string label = UiText.Format(UiKeys.ProfileMasteryLabel,
                    ("class", _roleLabel(key).ToUpperInvariant()), ("level", ProgressionText.Number(role.Level)));
                var pick = Pick(label, role.Playable,
                    string.Equals(key, identity.Plate.EmblemRoleKey, StringComparison.Ordinal),
                    () => Select(NameplateSlot.Emblem, key));

                if (role.Playable) pick.style.color = _roleTint(key);
                _emblemChoices.Add(pick);
            }
        }

        private void DrawBannerChoices(ProgressionIdentity identity)
        {
            if (_bannerChoices == null) return;
            _bannerChoices.Clear();

            foreach (var banner in identity.Banners)
            {
                string key = banner.Key;
                _bannerChoices.Add(Pick(ProgressionText.BannerName(key, banner.DisplayName).ToUpperInvariant(), banner.Owned,
                    string.Equals(key, identity.Plate.BannerKey, StringComparison.Ordinal),
                    () => Select(NameplateSlot.Banner, key)));
            }
        }

        /// <summary>
        /// One picker chip. An unowned one is drawn locked and does nothing when tapped — not disabled,
        /// so it still reads at full contrast: seeing what is not yours yet is the point of showing it.
        /// </summary>
        private Button Pick(string text, bool owned, bool on, Action activate)
        {
            var button = new Button { text = text };
            button.AddToClassList("cw-pick");
            if (!owned) button.AddToClassList("cw-pick--locked");
            else if (on) button.AddToClassList("cw-pick--on");
            if (owned) button.clicked += activate;
            return button;
        }

        // ---- Records ---------------------------------------------------------------------

        private void DrawFilters(ProgressionIdentity identity)
        {
            if (_recordFilters == null) return;
            _recordFilters.Clear();

            _recordFilters.Add(Filter(UiText.Get(UiKeys.ProfileFilterAll), _groupFilter == AllFilter && !_losingOnly, () =>
            {
                _groupFilter = AllFilter;
                _losingOnly = false;
            }));

            // Straight from the enum, so a group added later gets a filter without an edit here.
            foreach (string group in ProgressionIdentity.RecordGroups)
            {
                string chosen = group;
                _recordFilters.Add(Filter(ProgressionText.GroupName(group).ToUpperInvariant(),
                    !_losingOnly && string.Equals(_groupFilter, chosen, StringComparison.Ordinal), () =>
                    {
                        _groupFilter = chosen;
                        _losingOnly = false;
                    }));
            }

            _recordFilters.Add(Filter(UiText.Get(UiKeys.ProfileFilterLosing), _losingOnly, () =>
            {
                _groupFilter = AllFilter;
                _losingOnly = true;
            }));
        }

        private Button Filter(string text, bool on, Action choose)
        {
            var button = new Button { text = text };
            button.AddToClassList("cw-pick");
            if (on) button.AddToClassList("cw-pick--on");
            button.clicked += () =>
            {
                choose();
                Refresh();
            };
            return button;
        }

        private void DrawRecords(ProgressionIdentity identity)
        {
            if (_recordList == null) return;
            _recordList.Clear();

            int shown = 0;
            foreach (var record in identity.Records)
            {
                if (_losingOnly && !record.AchievableWhileLosing) continue;
                if (!_losingOnly && _groupFilter != AllFilter &&
                    !string.Equals(record.Group, _groupFilter, StringComparison.Ordinal))
                {
                    continue;
                }

                _recordList.Add(RecordRow(record));
                shown++;
            }

            if (_recordsEmpty == null) return;
            _recordsEmpty.text = UiText.Get(identity.Records.Count == 0 ? UiKeys.ProfileRecordsNone : UiKeys.ProfileRecordsNoMatch);
            UiElements.SetShown(_recordsEmpty, shown == 0);
        }

        private VisualElement RecordRow(ProgressionIdentity.RecordView record)
        {
            var row = new VisualElement();
            row.AddToClassList("cw-record");
            if (record.Earned) row.AddToClassList("cw-record--earned");

            var head = new VisualElement();
            head.AddToClassList("cw-record__head");

            var name = new Label(ProgressionText.RecordName(record.Key, record.Name ?? record.Key));
            name.AddToClassList("cw-record__name");
            head.Add(name);

            var meta = new Label(MetaFor(record));
            meta.AddToClassList("cw-record__meta");
            head.Add(meta);
            row.Add(head);

            var description = new Label(ProgressionText.RecordDescription(record.Key, record.Description, record.HeadlineValue));
            description.AddToClassList("cw-record__desc");
            row.Add(description);

            if (!string.IsNullOrEmpty(record.Title))
            {
                string title = ProgressionText.RecordTitle(record.Key, record.Title);
                var titleLine = new Label(UiText.Format(UiKeys.ProfileRecordWithTitle, ("title", title)));
                titleLine.AddToClassList("cw-record__desc");
                row.Add(titleLine);
            }

            if (record.HasProgress && !record.Earned) row.Add(ProgressTrack(record.Progress, record.Target));
            return row;
        }

        private static string MetaFor(ProgressionIdentity.RecordView record)
        {
            if (record.Earned)
            {
                return string.IsNullOrEmpty(record.EarnedOnDay)
                    ? UiText.Get(UiKeys.ProfileRecordEarned)
                    : UiText.Format(UiKeys.ProfileRecordEarnedOn, ("day", record.EarnedOnDay));
            }

            return record.HasProgress
                ? UiText.Format(UiKeys.ProfileRecordBest, ("value", ProgressionText.Number(record.Progress)), ("target", ProgressionText.Number(record.Target)))
                : ProgressionText.GroupName(record.Group).ToUpperInvariant();
        }

        private static VisualElement ProgressTrack(float progress, float target)
        {
            var track = new VisualElement();
            track.AddToClassList("cw-record__track");

            var fill = new VisualElement();
            fill.AddToClassList("cw-record__fill");
            float fraction = target > 0f ? Mathf.Clamp01(progress / target) : 0f;
            fill.style.width = Length.Percent(fraction * 100f);
            track.Add(fill);
            return track;
        }

        // ---- This week's goals -----------------------------------------------------------

        /// <summary>
        /// The week's goals above the records: name, reward, progress, a DONE chip once reached, and the class
        /// mission labelled and tinted with its class. Hidden while the ramp runs (the goals are empty then).
        /// </summary>
        private void DrawWeek(ProgressionUnlocks unlocks)
        {
            if (_weekSection == null) return;

            var goals = unlocks.Goals;
            UiElements.SetShown(_weekSection, goals.Count > 0);
            if (goals.Count == 0) return;

            int done = 0;
            foreach (var goal in goals)
            {
                if (goal.Completed) done++;
            }

            if (_weekSummary != null)
            {
                _weekSummary.text = done == goals.Count
                    ? UiText.Get(UiKeys.ProgressionGoalComplete)
                    : UiText.Format(UiKeys.ProgressionWeekSummary, ("done", done), ("total", goals.Count));
            }

            if (_weekGoals == null) return;
            _weekGoals.Clear();
            foreach (var goal in goals) _weekGoals.Add(GoalRow(goal));
        }

        private VisualElement GoalRow(ProgressionUnlocks.GoalView goal)
        {
            var row = new VisualElement();
            row.AddToClassList("cw-record");
            if (goal.Completed) row.AddToClassList("cw-record--earned");

            string classLabel = goal.IsClassMission ? _roleLabel(goal.RoleKey).ToUpperInvariant() : null;
            if (goal.IsClassMission)
            {
                var mission = new Label(UiText.Get(UiKeys.ProgressionGoalClassMissionLabel));
                mission.AddToClassList("cw-goal__mission");
                mission.style.color = _roleTint(goal.RoleKey);
                row.Add(mission);
            }

            var head = new VisualElement();
            head.AddToClassList("cw-record__head");

            var name = new Label(ProgressionText.GoalName(goal.Key, goal.DisplayName, goal.Target));
            name.AddToClassList("cw-record__name");
            head.Add(name);

            // Reached: a DONE chip drawn in USS (the check glyph is not in the font). Otherwise what it pays.
            var reward = new Label(goal.Completed
                ? UiText.Get(UiKeys.ProgressionChipDone)
                : UiText.Format(UiKeys.ProgressionGoalReward, ("n", goal.GrainReward)));
            reward.AddToClassList(goal.Completed ? "cw-done-chip" : "cw-record__meta");
            head.Add(reward);
            row.Add(head);

            float shown = Mathf.Min(goal.Progress, goal.Target);
            string text = goal.IsClassMission
                ? UiText.Format(UiKeys.ProgressionGoalClassMissionLine,
                    ("target", ProgressionText.Number(goal.Target)), ("class", classLabel), ("done", ProgressionText.Number(shown)))
                : ProgressionText.GoalDescription(goal.Key, goal.Description, goal.Target, classLabel, goal.PerRoundAtLeast);
            var description = new Label(text);
            description.AddToClassList("cw-record__desc");
            row.Add(description);

            if (!goal.IsClassMission)
            {
                var line = new Label(UiText.Format(UiKeys.ProgressionGoalLine, ("done", ProgressionText.Number(shown)), ("target", ProgressionText.Number(goal.Target))));
                line.AddToClassList("cw-record__meta");
                row.Add(line);
            }

            row.Add(ProgressTrack(goal.Progress, goal.Target));
            return row;
        }

        // ---- Career ----------------------------------------------------------------------

        private void DrawCareer(ProgressionIdentity identity, ProgressionProfile profile)
        {
            var career = identity.Summary;

            if (_careerGrid != null)
            {
                _careerGrid.Clear();
                _careerGrid.Add(Stat(ProgressionText.Number(career.Rounds), UiKeys.ProfileStatRounds));
                _careerGrid.Add(Stat(ProgressionText.Number(career.Wins), UiKeys.ProfileStatWins));
                // The round Grain and the goal and daily bonus together: the one figure shown as "Grain" everywhere.
                _careerGrid.Add(Stat(ProgressionText.Number(profile.TotalGrain), UiKeys.ProgressionGrainTotal));
                _careerGrid.Add(Stat(ProgressionText.Number(career.Banked), UiKeys.ProfileStatBanked));
                _careerGrid.Add(Stat(ProgressionText.Number(career.Stolen), UiKeys.ProfileStatStolen));
                _careerGrid.Add(Stat(ProgressionText.Number(career.RivalsRobbed), UiKeys.ProfileStatRivalsRobbed));
            }

            if (_bestGrid != null)
            {
                _bestGrid.Clear();
                _bestGrid.Add(Stat(ProgressionText.Number(career.BestBankedInARound), UiKeys.ProfileBestBanked));
                _bestGrid.Add(Stat(ProgressionText.Number(career.BestStolenInARound), UiKeys.ProfileBestStolen));
                _bestGrid.Add(Stat(ProgressionText.Number(career.BestRivalsRobbedInARound), UiKeys.ProfileBestRobbed));
            }

            if (_recentStrip == null) return;
            _recentStrip.Clear();
            foreach (int placement in career.RecentPlacements) _recentStrip.Add(FormPip(placement));
            if (_recentEmpty != null)
                UiElements.SetShown(_recentEmpty, career.RecentPlacements.Count == 0);
        }

        /// <param name="labelKey">The <see cref="UiKeys"/> row of the caption under the number.</param>
        private static VisualElement Stat(string value, string labelKey)
        {
            var cell = new VisualElement();
            cell.AddToClassList("cw-career-stat");

            var big = new Label(value);
            big.AddToClassList("cw-career-stat__value");
            cell.Add(big);

            var caption = new Label(UiText.Get(labelKey));
            caption.AddToClassList("cw-career-stat__label");
            cell.Add(caption);
            return cell;
        }

        /// <summary>One round of recent form: a pip carrying its placement as a digit, no glyph.</summary>
        private static VisualElement FormPip(int placement)
        {
            var pip = new VisualElement();
            pip.AddToClassList("cw-form-pip");
            if (placement == 1) pip.AddToClassList("cw-form-pip--won");

            var label = new Label(placement.ToString(CultureInfo.InvariantCulture));
            label.AddToClassList("cw-form-pip__place");
            pip.Add(label);
            return pip;
        }

        private void DrawRoles(ProgressionIdentity identity)
        {
            if (_roleList == null) return;
            _roleList.Clear();

            foreach (var role in identity.Roles)
            {
                var row = new VisualElement();
                row.AddToClassList("cw-record");

                var head = new VisualElement();
                head.AddToClassList("cw-record__head");

                var name = new Label(UiText.Format(UiKeys.ProfileMasteryName,
                    ("class", _roleLabel(role.RoleKey).ToUpperInvariant()), ("level", ProgressionText.Number(role.Level))));
                name.AddToClassList("cw-record__name");
                name.style.color = _roleTint(role.RoleKey);
                head.Add(name);

                var meta = new Label(UiText.Format(UiKeys.ProfileMasteryMeta,
                    ("rounds", ProgressionText.Number(role.Rounds)), ("wins", ProgressionText.Number(role.Wins))));
                meta.AddToClassList("cw-record__meta");
                head.Add(meta);
                row.Add(head);

                string best = ProgressionText.Number(role.BestBanked);
                var detail = new Label(role.RoundsToNextLevel > 0
                    ? UiText.Format(UiKeys.ProfileMasteryNext,
                        ("best", best), ("more", ProgressionText.Number(role.RoundsToNextLevel)), ("next", ProgressionText.Number(role.Level + 1)))
                    : UiText.Format(UiKeys.ProfileMasteryMax, ("best", best)));
                detail.AddToClassList("cw-record__desc");
                row.Add(detail);

                _roleList.Add(row);
            }
        }
    }
}
