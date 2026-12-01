using System;
using System.Collections.Generic;
using System.Globalization;
using CluckWars.Abilities;
using CluckWars.Gameplay;
using CluckWars.Localization;
using CluckWars.Progression;
using UnityEngine;
using UnityEngine.UIElements;

namespace CluckWars.UI
{
    /// <summary>
    /// <see cref="MenuUiController"/>: everything the progression system adds to the menu: the PROFILE
    /// page, the main menu's identity strip, the mastery ring and ramp lock on each class tile, the ramp
    /// lock on each ability card and the lobby's daily-task card.
    /// </summary>
    /// <remarks>
    /// One component, several files (see the note on <see cref="MenuUiController"/>). This file owns the
    /// progression-only state and the helpers; the page files (PICK YOUR BIRD, GEAR UP, THE COOP) call
    /// into it from the build and refresh code they already own. The service is optional in spirit: when it
    /// is not ready (journal not loaded yet) every surface here hides or fails open.
    /// </remarks>
    public sealed partial class MenuUiController
    {
        // ---- Progression surfaces ----------------------------------------------------
        private IProgressionService _progression;
        private VisualElement       _profile;
        private ProfileController   _profileController;
        /// <summary>The main menu's compact nameplate and Grain readout. Hidden until progression loads.</summary>
        private VisualElement _idStrip, _idStripEmblem;
        private Label _idStripEmblemLevel, _idStripName, _idStripTitle, _idStripGrain;
        /// <summary>Per class tile: the mastery ring and its level digit, added at build time.</summary>
        private readonly Dictionary<ChickenClass, (VisualElement Ring, Label Level)> _chipMastery = new();
        /// <summary>Per class tile: the lock badge added by the ramp gate (progression slice 4).</summary>
        private readonly Dictionary<ChickenClass, Label> _tileLocks = new();
        /// <summary>
        /// PICK YOUR BIRD: the ramp objective line under the tiles, and the class-refusal message that lives in it (a
        /// refused class tile says why here, not in GEAR UP's labels).
        /// </summary>
        private VisualElement _rampLine;
        private Label _rampStep, _rampObjective, _rampProgress, _classLockMessage;
        /// <summary>The lobby card's "this week" link; remembered so its click is wired once per built page.</summary>
        private Button _dailyWeekBtn;
        /// <summary>Kits without an unlock key, reported once (they fail open rather than lock the player out).</summary>
        private readonly HashSet<string> _keylessKitsReported = new();

        // ======================================================================
        //  PROFILE
        // ======================================================================

        /// <summary>
        /// Builds the profile page and starts listening for identity changes.
        /// </summary>
        /// <remarks>
        /// The listener lives here rather than only on the page, because two other surfaces move with
        /// the identity: the main menu's strip and the class chips' mastery rings. Both are on pages
        /// the player may be standing on when a round's records land.
        /// </remarks>
        private void BuildProfile()
        {
            _profileController?.Dispose();
            _profileController = new ProfileController(_profile, _progression, _log, RoleLabel, RoleTint);

            Bind<Button>(_profile, "ProfileBackBtn", b => b.clicked += ShowMainMenu);

            if (_progression == null)
            {
                // Bound project-wide, so a null is a wiring bug. Said once, here, rather than by every
                // surface that reads it.
                _log?.Error(Source, "IProgressionService was not injected, so the profile page, the main menu's " +
                    "nameplate strip and the class mastery rings all stay hidden.");
                return;
            }

            // Unsubscribe first: a second BuildAll must not leave two handlers behind when ReleaseProgression removes one.
            _progression.OnIdentityChanged -= OnIdentityChanged;
            _progression.OnUnlocksChanged -= OnUnlocksChanged;
            _progression.OnIdentityChanged += OnIdentityChanged;
            _progression.OnUnlocksChanged += OnUnlocksChanged;
        }

        /// <summary>
        /// Drops the identity subscriptions. Without this the service, which lives for the whole project
        /// across scene loads, would hold a dead menu and its element tree alive and call into it after the
        /// Bootstrap scene is gone. Called from <c>OnDisable</c>.
        /// </summary>
        private void ReleaseProgression()
        {
            if (_progression != null)
            {
                _progression.OnIdentityChanged -= OnIdentityChanged;
                _progression.OnUnlocksChanged -= OnUnlocksChanged;
            }
            _profileController?.Dispose();
            _profileController = null;
        }

        private void ShowProfile()
        {
            // The page shows this week's goals: re-derive them first if midnight passed since the journal loaded (BL-239).
            _progression?.RefreshIfDayChanged();
            SetPage(_profile);
            _profileController?.Refresh();
        }

        /// <summary>
        /// The journal loaded or a ramp step completed: re-mark the class tiles and deck cards. The deck is
        /// built once per class, usually before the journal loads, so its locks are only ever set here and in
        /// RefreshDeck, never at build time.
        /// </summary>
        private void OnUnlocksChanged(ProgressionUnlocks unlocks)
        {
            if (_currentPage == _classSelect) RefreshClassSelect();
            if (_deckCards.Count > 0) RefreshDeck();
        }

        private void OnIdentityChanged(ProgressionIdentity identity)
        {
            RefreshIdentityStrip();
            RefreshClassMastery();
        }

        // ---- Identity strip (main menu) -------------------------------------------
        /// <summary>Queries the strip's elements and makes it the way into PROFILE (no separate row: it overflowed short menus).</summary>
        private void BindIdentityStrip()
        {
            Bind<Button>(_mainMenu, "IdentityStrip", b => b.clicked += ShowProfile);

            _idStrip            = UiElements.Query<VisualElement>(_mainMenu, "IdentityStrip", _log, Source);
            _idStripEmblem      = UiElements.Query<VisualElement>(_mainMenu, "IdentityEmblem", _log, Source);
            _idStripEmblemLevel = UiElements.Query<Label>(_mainMenu, "IdentityEmblemLevel", _log, Source);
            _idStripName        = UiElements.Query<Label>(_mainMenu, "IdentityName", _log, Source);
            _idStripTitle       = UiElements.Query<Label>(_mainMenu, "IdentityTitle", _log, Source);
            _idStripGrain       = UiElements.Query<Label>(_mainMenu, "IdentityGrain", _log, Source);
        }

        /// <summary>The main menu's compact nameplate plus the total Grain (round Grain plus bonus). Hidden until the journal loads.</summary>
        private void RefreshIdentityStrip()
        {
            bool ready = _progression != null && _progression.IsReady;
            UiElements.SetShown(_idStrip, ready);
            if (!ready) return;

            var plate = _progression.Identity.Plate;

            if (_idStripName != null)
            {
                _idStripName.text = plate.Name ?? string.Empty;
                UiElements.SetShown(_idStripName, plate.HasName);
            }

            if (_idStripTitle != null)
            {
                string title = string.IsNullOrEmpty(plate.TitleText)
                    ? string.Empty
                    : ProgressionText.RecordTitle(plate.TitleKey, plate.TitleText);
                _idStripTitle.text = title;
                UiElements.SetShown(_idStripTitle, !string.IsNullOrEmpty(title));
            }

            if (_idStripEmblem != null && !string.IsNullOrEmpty(plate.EmblemRoleKey))
                SetBorder(_idStripEmblem, RoleTint(plate.EmblemRoleKey));
            if (_idStripEmblemLevel != null)
                _idStripEmblemLevel.text = plate.EmblemMasteryLevel.ToString(CultureInfo.InvariantCulture);
            if (_idStripGrain != null)
                _idStripGrain.text = UiText.Format(UiKeys.ProgressionIdentityGrain,
                    ("n", _progression.Profile.TotalGrain.ToString(CultureInfo.InvariantCulture)));
        }

        // ---- Class tiles: mastery ring + ramp lock --------------------------------
        /// <summary>
        /// Adds the progression marks to one PICK YOUR BIRD tile (called from <c>BuildClassSelect</c>): the
        /// ramp lock badge, shown only while the ramp gates this class, and the mastery ring (a USS ring with
        /// the level inside, in the tile's corner), hidden until the journal loads.
        /// </summary>
        private void AddTileProgressionMarks(ChickenClass cls, VisualElement tile, string chipName)
        {
            var lockBadge = new Label(UiText.Get(UiKeys.RampLocked)) { name = chipName + "Lock", pickingMode = PickingMode.Ignore };
            lockBadge.AddToClassList("cw-chip-lock");
            UiElements.SetShown(lockBadge, false);
            tile.Add(lockBadge);
            _tileLocks[cls] = lockBadge;

            var ring = new VisualElement { name = chipName + "Mastery", pickingMode = PickingMode.Ignore };
            ring.AddToClassList("cw-emblem");
            ring.AddToClassList("cw-emblem--small");
            ring.AddToClassList("cw-class-tile__mastery");   // top-left; top-right is the selected check's alone (RampTileRules)
            UiElements.SetShown(ring, false);
            var ringLevel = new Label { name = chipName + "MasteryLevel", pickingMode = PickingMode.Ignore };
            ringLevel.AddToClassList("cw-emblem__level");
            ring.Add(ringLevel);
            tile.Add(ring);
            _chipMastery[cls] = (ring, ringLevel);
        }

        /// <summary>The mastery ring's content on each class chip (tint and level); whether it shows is the corner rule's call.</summary>
        private void RefreshClassMastery()
        {
            bool ready = _progression != null && _progression.IsReady;
            foreach (var pair in _chipMastery)
            {
                var (ring, level) = pair.Value;
                if (ring == null) continue;

                if (ready)
                {
                    SetBorder(ring, TintOf(pair.Key));
                    if (level != null) level.text = MasteryOf(pair.Key).ToString(CultureInfo.InvariantCulture);
                }

                ApplyTileCorner(pair.Key);
            }
        }

        /// <summary>Marks each class tile locked or not, per the ramp, and redraws its top-left corner.</summary>
        private void RefreshClassLocks()
        {
            foreach (var kv in _classTiles)
            {
                kv.Value.EnableInClassList("cw-class-tile--locked", IsClassLocked(kv.Key));
                ApplyTileCorner(kv.Key);
            }
        }

        /// <summary>
        /// The one mark in a class tile's top-left corner (<see cref="RampTileRules.TopLeft"/>): the lock label reads
        /// LOCKED or NEW, or the mastery ring shows. The top-right corner is the selected check's alone.
        /// </summary>
        private void ApplyTileCorner(ChickenClass cls)
        {
            bool ready = _progression != null && _progression.IsReady;
            var mark = RampTileRules.TopLeft(IsClassLocked(cls), IsClassOffered(cls), ready ? MasteryOf(cls) : 0);

            if (_tileLocks.TryGetValue(cls, out var badge) && badge != null)
            {
                bool isNew = mark == TileCornerMark.New;
                badge.text = UiText.Get(isNew ? UiKeys.ProgressionRampNew : UiKeys.RampLocked);
                badge.EnableInClassList("cw-chip-lock--new", isNew);
                bool showBadge = mark == TileCornerMark.Locked || isNew;
                UiElements.SetShown(badge, showBadge);
            }

            if (_chipMastery.TryGetValue(cls, out var mastery) && mastery.Ring != null)
                UiElements.SetShown(mastery.Ring, mark == TileCornerMark.Mastery);
        }

        private int MasteryOf(ChickenClass cls)
        {
            if (_progression == null) return 0;

            string key = UnlockKeyTable.RoleKey(cls);
            foreach (var role in _progression.Identity.Roles)
            {
                if (string.Equals(role.RoleKey, key, StringComparison.Ordinal)) return role.Level;
            }

            return 0;
        }

        /// <summary>The display name of a progression role key (the class table's short name): the menu owns the roster's vocabulary.</summary>
        private static string RoleLabel(string roleKey)
        {
            foreach (var cls in Order)
            {
                if (string.Equals(UnlockKeyTable.RoleKey(cls), roleKey, StringComparison.Ordinal)) return ClassShortName(cls);
            }

            // A key from an older build's roster: shown as it was saved rather than dropped, so play
            // the player actually did stays visible.
            return roleKey;
        }

        private Color RoleTint(string roleKey)
        {
            foreach (var cls in Order)
            {
                if (string.Equals(UnlockKeyTable.RoleKey(cls), roleKey, StringComparison.Ordinal)) return TintOf(cls);
            }

            return UiGfx.TextSecondary;
        }

        // ---- Ramp gating (progression slice 4, kits added 2026-11-30) ---------
        // The ramp hides/shows what already ships: it never changes an ability's numbers or a
        // class's stats. "Not ready" (journal not yet loaded, or no progression bound) fails open:
        // everything reads as unlocked rather than flash-locking the picker before data arrives.

        /// <summary>
        /// Dev-tools only. The test-session harness (<c>AutoTestDriver</c>) picks every card on a fresh
        /// profile; a ramp that locked them would leave its loadout short. The harness sets this before it
        /// drives the menu. It cannot be read from the auto-test arguments here: that type lives in the
        /// Diagnostics assembly, which this one must not reference (ARCH layering). It opens classes and kits alike.
        /// </summary>
        public bool AutoTestBypassRamp { get; set; }

        private bool RampGatesAnything => _progression != null && _progression.IsReady && !_progression.Unlocks.Ramp.IsComplete
                                          && !(DevToolsAvailable && AutoTestBypassRamp);

        private bool IsClassLocked(ChickenClass cls) =>
            RampGatesAnything && !_progression.Unlocks.Ramp.IsRoleUnlocked(UnlockKeyTable.RoleKey(cls));

        // The ramp gates classes and the kits inside them, never abilities (decision 2026-11-30): every shipped ramp
        // step grants no ability keys. A kit with no unlock key cannot be matched to a ramp grant, so it is open
        // (and reported once) rather than a lock nothing can ever lift.
        private bool IsVariantLocked(PassiveAbilitySO passive)
        {
            if (!RampGatesAnything || passive == null) return false;
            if (string.IsNullOrEmpty(passive.UnlockKey))
            {
                if (_keylessKitsReported.Add(passive.name))
                    _log?.Error(Source, $"Kit '{passive.name}' has no unlock key, so the ramp cannot gate it; it is open. Assign the key on the asset.");
                return false;
            }

            return !_progression.Unlocks.Ramp.IsVariantUnlocked(passive.UnlockKey);
        }

        /// <summary>True while a kit of this class is on offer (open, marked NEW). Always false once the ramp stops gating (dev bypass included).</summary>
        private bool IsClassOffered(ChickenClass cls) =>
            RampGatesAnything && _progression.Unlocks.Ramp.IsRoleOffered(UnlockKeyTable.RoleKey(cls));

        /// <summary>True while this kit is on offer: open and not yet played, so it shows NEW instead of nothing. A kit with no unlock key is never offered.</summary>
        private bool IsVariantOffered(PassiveAbilitySO passive) =>
            RampGatesAnything && passive != null && _progression.Unlocks.Ramp.IsVariantOffered(passive.UnlockKey);

        // An ability is never ramp-locked.
        private bool IsAbilityLocked(AbilityBaseSO ab) => false;

        // A class starter is equipped whatever the ramp says, so it never reads as locked (and no ability is ramp-locked at all).
        private bool IsRampLockedCard(AbilityBaseSO ab) => IsAbilityLocked(ab) && !IsPreEquipped(ab);

        private string RampStepText()
        {
            var ramp = _progression.Unlocks.Ramp;
            string name = ProgressionText.RampName(ramp.StepKey, ramp.StepName);
            return string.IsNullOrEmpty(name)
                ? UiText.Format(UiKeys.RampStepFallback, ("n", ramp.StepNumber))
                : name;
        }

        /// <summary>
        /// What the player has to do next: the current step's objective, or, while kits are on offer (step 4), the one line
        /// that points at the NEW marks (no kit names: the marks on the tiles and badges do the pointing).
        /// </summary>
        private string RampObjectiveText()
        {
            var ramp = _progression.Unlocks.Ramp;
            if (ramp.HasOffer)
                return UiText.Get(UiKeys.ProgressionRampOfferObjective);

            return ProgressionText.RampObjective(ramp.StepKey, ramp.ObjectiveText, ramp.Target);
        }

        private string ClassLockedMessage(ChickenClass cls) =>
            UiText.Format(UiKeys.ProgressionLockedClass, ("class", ClassShortName(cls)), ("objective", RampObjectiveText()));

        private string AbilityLockedMessage(AbilityBaseSO ab) =>
            UiText.Format(UiKeys.RampAbilityLocked,
                ("ability", !string.IsNullOrEmpty(ab.DisplayName) ? ab.DisplayName : ab.name),
                ("objective", RampObjectiveText()));

        /// <summary>
        /// Why a kit is locked. While kits are on offer (step 4) a locked kit whose class's earlier kit is still unplayed
        /// names that kit (D11b); one held only because its class was just played is told to wait for a round with a NEW bird;
        /// before step 4, the current step's objective is what opens it.
        /// </summary>
        private string KitLockedMessage(PassiveAbilitySO passive)
        {
            var ramp = _progression.Unlocks.Ramp;
            string kit = ProgressionText.KitName(passive.UnlockKey, passive.DisplayName);
            if (!ramp.HasOffer)
                return UiText.Format(UiKeys.ProgressionLockedKit, ("kit", kit), ("objective", RampObjectiveText()));

            string prerequisite = ramp.PrerequisiteVariantKey(passive.UnlockKey);
            return prerequisite.Length > 0
                ? UiText.Format(UiKeys.ProgressionLockedKitQueue, ("kit", kit), ("prev", ProgressionText.KitName(prerequisite, prerequisite)))
                : UiText.Format(UiKeys.ProgressionLockedKitWait, ("kit", kit));
        }

        /// <summary>
        /// A locked class tile was pressed: say why on the class page's own message line (the ramp line's refusal
        /// label), and shake the tile so the refusal reads as a response to THIS press. Nothing is written into GEAR UP.
        /// </summary>
        private void RefuseLockedClass(VisualElement tile, ChickenClass cls)
        {
            if (_classLockMessage != null)
            {
                _classLockMessage.text = ClassLockedMessage(cls);
                UiElements.SetShown(_classLockMessage, true);
            }
            else
            {
                _log?.Error(Source, "CharacterSelectClass.uxml has no #ClassLockMessage, so a refused class shows no reason.");
            }

            FlashRefusedBorder(tile);
        }

        /// <summary>A locked kit badge was pressed: say why in #PerkDetail, on the page where the kit is chosen.</summary>
        private void RefuseLockedKit(PerkBadgeView view)
        {
            if (_perkDetail != null)
            {
                _perkDetail.text = KitLockedMessage(view.Passive);
                _perkDetail.AddToClassList("cw-perk-detail--refusal");
                UiElements.SetShown(_perkDetail, true);
            }

            FlashRefusedBorder(view.Root);
        }

        /// <summary>
        /// A locked card/chip was pressed: refuse it with visible feedback instead of silently doing
        /// nothing. The shared ability-detail strip carries the message (there is no separate toast in
        /// this UI), and the pressed element flashes a red border so the refusal reads as a response to
        /// THIS press, not a random label change.
        /// </summary>
        private void RefuseLocked(VisualElement pressed, string message)
        {
            if (_abilityDetailName != null)
            {
                _abilityDetailName.text = UiText.Get(UiKeys.RampLocked);
                _abilityDetailName.style.color = UiGfx.TextSecondary;
                UiElements.SetShown(_abilityDetailName, true);
            }
            if (_abilityDetailText != null)
            {
                _abilityDetailText.text = message;
                _abilityDetailText.style.color = UiGfx.TextSecondary;
            }
            if (_abilityDetail != null) SetBorder(_abilityDetail, UiGfx.CardBorder);

            FlashRefusedBorder(pressed);
        }

        /// <summary>How long a refused element keeps its red border (ms): long enough to read as a response to the press.</summary>
        private const long RefusedBorderFlashMs = 220;

        /// <summary>
        /// Flashes the pressed element's border red for <see cref="RefusedBorderFlashMs"/>. The USS class is still
        /// called <c>cw-locked--shake</c> from an earlier idea; it only recolours the border, nothing moves.
        /// </summary>
        private static void FlashRefusedBorder(VisualElement pressed)
        {
            if (pressed == null) return;
            pressed.AddToClassList("cw-locked--shake");
            pressed.schedule.Execute(() => pressed.RemoveFromClassList("cw-locked--shake")).ExecuteLater(RefusedBorderFlashMs);
        }

        /// <summary>
        /// A class whose remembered kit is locked falls back to its signature kit, which the ramp always opens first.
        /// Runs before the page paints, so a kit that was open when it was picked and is not now never stays selected.
        /// </summary>
        private void EnsureSelectedKitOpen()
        {
            var current = _selection?.Passive;
            if (current == null || !IsVariantLocked(current)) return;

            var signature = DefaultPassiveFor(_selection.SelectedClass);
            if (signature == null || signature == current || IsVariantLocked(signature)) return;

            _selection.Passive = signature;
            SeedForcedAbilities();
            SyncSlotModel();
            _slotModel.AutoArmFirstEmpty();
        }

        // ---- PICK YOUR BIRD: the ramp objective line ----------------------------
        private void BindRampLine()
        {
            _rampLine = UiElements.Query<VisualElement>(_classSelect, "RampLine", _log, Source);
            _rampStep = UiElements.Query<Label>(_classSelect, "RampStep", _log, Source);
            _rampObjective = UiElements.Query<Label>(_classSelect, "RampObjective", _log, Source);
            _rampProgress = UiElements.Query<Label>(_classSelect, "RampProgress", _log, Source);
            _classLockMessage = UiElements.Query<Label>(_classSelect, "ClassLockMessage", _log, Source);
            if (_rampLine == null)
                _log?.Error(Source, "CharacterSelectClass.uxml has no #RampLine, so the ramp objective is never shown.");
        }

        /// <summary>
        /// Under the tiles while the ramp gates anything: which step it is and what to do next, with the "birds tried"
        /// count once the last step runs. Hidden once the ramp is complete. Also clears a class refusal: the message
        /// lasts until the page next repaints.
        /// </summary>
        private void RefreshRampLine()
        {
            if (_rampLine == null) return;

            UiElements.SetShown(_classLockMessage, false);
            bool show = RampGatesAnything;
            UiElements.SetShown(_rampLine, show);
            if (!show) return;

            var ramp = _progression.Unlocks.Ramp;
            if (_rampStep != null)
                _rampStep.text = UiText.Format(UiKeys.ProgressionRampStep, ("n", ramp.StepNumber), ("total", ramp.StepCount));
            if (_rampObjective != null)
                _rampObjective.text = UiText.Format(UiKeys.ProgressionRampLine, ("name", RampStepText()), ("objective", RampObjectiveText()));

            bool counting = ramp.ChainTotal > 0;
            UiElements.SetShown(_rampProgress, counting);
            if (counting && _rampProgress != null)
                _rampProgress.text = UiText.Format(UiKeys.ProgressionRampKitProgress, ("done", ramp.ChainDone), ("total", ramp.ChainTotal));
        }

        // ---- Lobby daily task ---------------------------------------------------
        /// <summary>
        /// Shows the day's task (progression slice 4): before the day's first round, open all day, with the Grain it pays
        /// and, under it, how many of this week's goals are done (a tap opens PROFILE, where they are listed).
        /// Hidden entirely while the ramp is still running (the plan's own words), and while
        /// progression has not loaded (fails open: no card rather than a wrong or stale one).
        /// </summary>
        private void RefreshDailyTaskCard()
        {
            // Re-derive today's task and the week if midnight passed since the journal loaded (BL-239).
            _progression?.RefreshIfDayChanged();

            var card = UiElements.Query<VisualElement>(_lobby, "DailyTaskCard", _log, Source);
            if (card == null) return;

            var task = _progression != null && _progression.IsReady ? _progression.Unlocks.TodaysTask : null;
            if (task == null)
            {
                card.AddToClassList("cw-hidden");
                return;
            }

            card.RemoveFromClassList("cw-hidden");
            var name = UiElements.Query<Label>(_lobby, "DailyTaskName", _log, Source);
            var desc = UiElements.Query<Label>(_lobby, "DailyTaskDesc", _log, Source);
            if (name != null)
            {
                string reward = UiText.Format(UiKeys.ProgressionDailyReward, ("n", task.GrainReward));
                string taskName = ProgressionText.DailyName(task.Key, task.DisplayName, task.Target);
                name.text = UiText.Format(UiKeys.ProgressionDailyCard, ("name", taskName), ("reward", reward));
            }
            if (desc != null) desc.text = ProgressionText.DailyDescription(task.Key, task.Description, task.Target);
            UiElements.SetShown(UiElements.Query<Label>(_lobby, "DailyTaskDone", _log, Source), task.Completed);

            RefreshWeekLink(UiElements.Query<Button>(_lobby, "DailyTaskWeek", _log, Source));
        }

        /// <summary>The card's one-line week summary, wired once per built page to open PROFILE. Hidden when no goals are dealt.</summary>
        private void RefreshWeekLink(Button week)
        {
            if (week == null) return;

            if (week != _dailyWeekBtn)
            {
                _dailyWeekBtn = week;
                week.clicked += ShowProfile;
            }

            var goals = _progression.Unlocks.Goals;
            UiElements.SetShown(week, goals.Count > 0);
            if (goals.Count == 0) return;

            int done = 0;
            foreach (var goal in goals)
            {
                if (goal.Completed) done++;
            }

            week.text = done == goals.Count
                ? UiText.Get(UiKeys.ProgressionGoalComplete)
                : UiText.Format(UiKeys.ProgressionWeekSummary, ("done", done), ("total", goals.Count));
        }
    }
}
