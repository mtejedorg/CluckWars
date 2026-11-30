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
        private readonly Dictionary<ChickenClass, VisualElement> _tileLocks = new();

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

        private void ShowProfile() { SetPage(_profile); _profileController?.Refresh(); }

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

            _idStrip            = _mainMenu.Q<VisualElement>("IdentityStrip");
            _idStripEmblem      = _mainMenu.Q<VisualElement>("IdentityEmblem");
            _idStripEmblemLevel = _mainMenu.Q<Label>("IdentityEmblemLevel");
            _idStripName        = _mainMenu.Q<Label>("IdentityName");
            _idStripTitle       = _mainMenu.Q<Label>("IdentityTitle");
            _idStripGrain       = _mainMenu.Q<Label>("IdentityGrain");
        }

        /// <summary>The main menu's compact nameplate plus the Grain balance. Hidden until the journal loads.</summary>
        private void RefreshIdentityStrip()
        {
            bool ready = _progression != null && _progression.IsReady;
            if (_idStrip != null) _idStrip.style.display = ready ? DisplayStyle.Flex : DisplayStyle.None;
            if (!ready) return;

            var plate = _progression.Identity.Plate;

            if (_idStripName != null)
            {
                _idStripName.text = plate.Name ?? string.Empty;
                _idStripName.style.display = plate.HasName ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (_idStripTitle != null)
            {
                _idStripTitle.text = plate.TitleText ?? string.Empty;
                _idStripTitle.style.display = string.IsNullOrEmpty(plate.TitleText) ? DisplayStyle.None : DisplayStyle.Flex;
            }

            if (_idStripEmblem != null && !string.IsNullOrEmpty(plate.EmblemRoleKey))
                SetBorder(_idStripEmblem, RoleTint(plate.EmblemRoleKey));
            if (_idStripEmblemLevel != null)
                _idStripEmblemLevel.text = plate.EmblemMasteryLevel.ToString(CultureInfo.InvariantCulture);
            if (_idStripGrain != null)
                _idStripGrain.text = _progression.Profile.GrainBalance.ToString(CultureInfo.InvariantCulture) + " GRAIN";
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
            lockBadge.style.display = DisplayStyle.None;
            tile.Add(lockBadge);
            _tileLocks[cls] = lockBadge;

            var ring = new VisualElement { name = chipName + "Mastery", pickingMode = PickingMode.Ignore };
            ring.AddToClassList("cw-emblem");
            ring.AddToClassList("cw-emblem--small");
            ring.style.position = Position.Absolute;
            ring.style.right = 6;
            ring.style.top = 6;
            ring.style.display = DisplayStyle.None;
            var ringLevel = new Label { name = chipName + "MasteryLevel", pickingMode = PickingMode.Ignore };
            ringLevel.AddToClassList("cw-emblem__level");
            ring.Add(ringLevel);
            tile.Add(ring);
            _chipMastery[cls] = (ring, ringLevel);
        }

        /// <summary>The mastery ring on each class chip. Hidden until the journal loads.</summary>
        private void RefreshClassMastery()
        {
            bool ready = _progression != null && _progression.IsReady;
            foreach (var pair in _chipMastery)
            {
                var (ring, level) = pair.Value;
                if (ring == null) continue;

                ring.style.display = ready ? DisplayStyle.Flex : DisplayStyle.None;
                if (!ready) continue;

                SetBorder(ring, TintOf(pair.Key));
                if (level != null) level.text = MasteryOf(pair.Key).ToString(CultureInfo.InvariantCulture);
            }
        }

        /// <summary>Marks each class tile locked or not, per the ramp.</summary>
        private void RefreshClassLocks()
        {
            foreach (var kv in _classTiles)
            {
                bool locked = IsClassLocked(kv.Key);
                kv.Value.EnableInClassList("cw-class-tile--locked", locked);
                if (_tileLocks.TryGetValue(kv.Key, out var badge) && badge != null)
                    badge.style.display = locked ? DisplayStyle.Flex : DisplayStyle.None;
            }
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

        /// <summary>The display name of a progression role key: the menu owns the roster's vocabulary.</summary>
        private static string RoleLabel(string roleKey)
        {
            foreach (var cls in Order)
            {
                if (string.Equals(UnlockKeyTable.RoleKey(cls), roleKey, StringComparison.Ordinal)) return cls.ToString();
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

        // ---- Ramp gating (progression slice 4) --------------------------------
        // The ramp hides/shows what already ships: it never changes an ability's numbers or a
        // class's stats. "Not ready" (journal not yet loaded, or no progression bound) fails open:
        // everything reads as unlocked rather than flash-locking the picker before data arrives.

        /// <summary>
        /// Dev-tools only. The test-session harness (<c>AutoTestDriver</c>) picks every card on a fresh
        /// profile; a ramp that locked them would leave its loadout short. The harness sets this before it
        /// drives the menu. It cannot be read from the auto-test arguments here: that type lives in the
        /// Diagnostics assembly, which this one must not reference (ARCH layering).
        /// </summary>
        public bool AutoTestBypassRamp { get; set; }

        private bool RampGatesAnything => _progression != null && _progression.IsReady && !_progression.Unlocks.Ramp.IsComplete
                                          && !(DevToolsAvailable && AutoTestBypassRamp);

        private bool IsClassLocked(ChickenClass cls) =>
            RampGatesAnything && !_progression.Unlocks.Ramp.IsRoleUnlocked(UnlockKeyTable.RoleKey(cls));

        // The ramp gates CLASSES only (decision 2026-11-30): every shipped ramp step grants no ability keys, so
        // under free picking a fresh profile would have every card locked. An ability is never ramp-locked.
        private bool IsAbilityLocked(AbilityBaseSO ab) => false;

        // A class starter is equipped whatever the ramp says, so it never reads as locked (and no ability is ramp-locked at all).
        private bool IsRampLockedCard(AbilityBaseSO ab) => IsAbilityLocked(ab) && !IsPreEquipped(ab);

        private string RampStepText()
        {
            var ramp = _progression.Unlocks.Ramp;
            return string.IsNullOrEmpty(ramp.StepName)
                ? UiText.Format(UiKeys.RampStepFallback, ("n", ramp.StepNumber))
                : ramp.StepName;
        }

        private string ClassLockedMessage(ChickenClass cls) =>
            UiText.Format(UiKeys.RampClassLocked, ("cls", cls.ToString()), ("step", RampStepText()),
                ("objective", _progression.Unlocks.Ramp.ObjectiveText));

        private string AbilityLockedMessage(AbilityBaseSO ab) =>
            UiText.Format(UiKeys.RampAbilityLocked,
                ("ability", !string.IsNullOrEmpty(ab.DisplayName) ? ab.DisplayName : ab.name),
                ("step", RampStepText()), ("objective", _progression.Unlocks.Ramp.ObjectiveText));

        /// <summary>
        /// A locked card/chip was pressed: refuse it with visible feedback instead of silently doing
        /// nothing. The shared ability-detail strip carries the message (there is no separate toast in
        /// this UI), and the pressed element gets a brief shake so the refusal reads as a response to
        /// THIS press, not a random label change.
        /// </summary>
        private void RefuseLocked(VisualElement pressed, string message)
        {
            if (_abilityDetailName != null)
            {
                _abilityDetailName.text = UiText.Get(UiKeys.RampLocked);
                _abilityDetailName.style.color = UiGfx.TextSecondary;
                _abilityDetailName.style.display = DisplayStyle.Flex;
            }
            if (_abilityDetailText != null)
            {
                _abilityDetailText.text = message;
                _abilityDetailText.style.color = UiGfx.TextSecondary;
            }
            if (_abilityDetail != null) SetBorder(_abilityDetail, UiGfx.CardBorder);

            if (pressed == null) return;
            pressed.AddToClassList("cw-locked--shake");
            pressed.schedule.Execute(() => pressed.RemoveFromClassList("cw-locked--shake")).ExecuteLater(220);
        }

        // ---- Lobby daily task ---------------------------------------------------
        /// <summary>
        /// Shows the day's task (progression slice 4): before the day's first round, open all day.
        /// Hidden entirely while the ramp is still running (the plan's own words), and while
        /// progression has not loaded (fails open: no card rather than a wrong or stale one).
        /// </summary>
        private void RefreshDailyTaskCard()
        {
            var card = _lobby.Q<VisualElement>("DailyTaskCard");
            if (card == null) return;

            var task = _progression != null && _progression.IsReady ? _progression.Unlocks.TodaysTask : null;
            if (task == null)
            {
                card.AddToClassList("cw-hidden");
                return;
            }

            card.RemoveFromClassList("cw-hidden");
            var name = _lobby.Q<Label>("DailyTaskName");
            var desc = _lobby.Q<Label>("DailyTaskDesc");
            if (name != null)
            {
                name.text = task.Completed ? $"✓ {task.DisplayName}" : task.DisplayName;
                name.style.color = task.Completed ? UiGfx.GreenTop : UiGfx.TextPrimary;
            }
            if (desc != null) desc.text = task.Description;
        }
    }
}
