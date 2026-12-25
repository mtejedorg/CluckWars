namespace CluckWars.Localization
{
    /// <summary>
    /// Compile-time handles for every key in <c>Resources/Text/UiText.csv</c>. Code never
    /// passes a key literal to <see cref="UiText"/>; it names one of these, so a typo is a
    /// compile error and "which strings exist" is greppable.
    /// </summary>
    /// <remarks>
    /// <b>To add a string:</b> add the row to the CSV, add a constant here (named by
    /// PascalCasing the dotted key), and, if the template has <c>{placeholders}</c>, list
    /// them in <see cref="UiArgsAttribute"/> - that attribute is the contract between the
    /// template and every call site. <c>UiTextTests</c> fails if a CSV row has no constant,
    /// a constant has no row, or the attribute and the template disagree. UXML text keys
    /// (<c>text="@key"</c>) are literal strings in the UXML and checked against the CSV by
    /// the same suite.
    /// </remarks>
    public static class UiKeys
    {
        // ---- Main menu ----
        public const string MainTitle = "main.title";
        [UiArgs("players")] public const string MainSubtitle = "main.subtitle";
        [UiArgs("cpu")] public const string MainSoloHint = "main.soloHint";
        [UiArgs("version")] public const string MainBuild = "main.build";
        /// <summary>Dev-tools builds only: the full version at the bottom of every screen (<c>DevBuildStamp</c>).</summary>
        [UiArgs("version", "build")] public const string DevBuildStamp = "dev.buildStamp";
        public const string BtnPlaySolo = "btn.playSolo";
        public const string BtnHost = "btn.host";
        public const string BtnJoin = "btn.join";
        /// <summary>Main menu: couch mode, this device hosts as the shared TV screen (feature/couch-tv).</summary>
        public const string BtnTvScreen = "btn.tvScreen";
        public const string BtnAbilityLab = "btn.abilityLab";
        public const string BtnPlayAgain = "btn.playAgain";
        [UiArgs("cls", "role")] public const string BtnPlayAgainSub = "btn.playAgain.sub";
        public const string BtnBackToLobby = "btn.backToLobby";
        public const string BtnBackToBarn = "btn.backToBarn";

        // ---- Navigation and screen titles ----
        public const string NavHome = "nav.home";
        public const string NavBack = "nav.back";
        public const string ScreenClassTitle = "screen.class.title";
        public const string ScreenLoadoutTitle = "screen.loadout.title";
        public const string ScreenLobbyTitle = "screen.lobby.title";

        // ---- Primary buttons ----
        public const string BtnNext = "btn.next";
        public const string BtnReady = "btn.ready";
        public const string BtnPickMoreOne = "btn.pickMore.one";
        [UiArgs("n")] public const string BtnPickMoreMany = "btn.pickMore.many";
        public const string BtnStart = "btn.start";
        public const string BtnJoinMatch = "btn.joinMatch";
        public const string BtnShare = "btn.share";
        public const string BtnCopy = "btn.copy";

        // ---- Labels ----
        public const string LabelPerk = "label.perk";
        public const string LabelStarters = "label.starters";
        public const string LabelStarter = "label.starter";
        public const string LabelYou = "label.you";

        // ---- Classes: name (cast band, tiles, hero), role ----
        public const string ClassWarriorShort = "class.warrior.short";
        public const string ClassSpeedyShort = "class.speedy.short";
        public const string ClassFattyShort = "class.fatty.short";
        public const string ClassAssassinShort = "class.assassin.short";
        public const string RoleWarrior = "role.warrior";
        public const string RoleSpeedy = "role.speedy";
        public const string RoleFatty = "role.fatty";
        public const string RoleAssassin = "role.assassin";
        [UiArgs("quote")] public const string ClassQuote = "class.quote";

        // ---- Class callouts ----
        public const string CalloutWarriorStrong = "callout.warrior.strong";
        public const string CalloutWarriorWeak = "callout.warrior.weak";
        public const string CalloutSpeedyStrong = "callout.speedy.strong";
        public const string CalloutSpeedyWeak = "callout.speedy.weak";
        public const string CalloutFattyStrong = "callout.fatty.strong";
        public const string CalloutFattyWeak = "callout.fatty.weak";
        public const string CalloutAssassinStrong = "callout.assassin.strong";
        public const string CalloutAssassinWeak = "callout.assassin.weak";
        public const string GlyphPlus = "glyph.plus";
        public const string GlyphMinus = "glyph.minus";

        // ---- Active-ability descriptions (templated from each ability's own fields; see AbilityBaseSO.DescriptionText) ----
        [UiArgs("r", "secs")] public const string AbilityAmbushDesc = "ability.ambush.desc";
        [UiArgs("r", "secs")] public const string AbilityWingSlamDesc = "ability.wingslam.desc";
        [UiArgs("r", "secs")] public const string AbilityBellyFlopDesc = "ability.bellyflop.desc";
        [UiArgs("r")] public const string AbilityCluckShockDesc = "ability.cluckshock.desc";
        [UiArgs("n")] public const string AbilityDiveBombDesc = "ability.divebomb.desc";
        [UiArgs("secs")] public const string AbilityDoppelgangerDesc = "ability.doppelganger.desc";
        [UiArgs("r", "pct", "secs")] public const string AbilityDustKickDesc = "ability.dustkick.desc";
        [UiArgs("secs")] public const string AbilityEggShellDesc = "ability.eggshell.desc";
        [UiArgs("r", "pct", "secs")] public const string AbilityFeatherAuraDesc = "ability.featheraura.desc";
        [UiArgs("r", "pct", "secs")] public const string AbilityFeatherAuraZoneDesc = "ability.featheraura.zone.desc";
        [UiArgs("r", "pct", "secs")] public const string AbilitySlowDesc = "ability.slow.desc";
        [UiArgs("secs", "pct")] public const string AbilityFeatherTrapDesc = "ability.feathertrap.desc";
        public const string AbilityFeintDesc = "ability.feint.desc";
        [UiArgs("r", "secs")] public const string AbilityGroundQuakeDesc = "ability.groundquake.desc";
        [UiArgs("r", "secs")] public const string AbilityHeadbuttDesc = "ability.headbutt.desc";
        [UiArgs("secs")] public const string AbilityImmovableDesc = "ability.immovable.desc";
        [UiArgs("secs")] public const string AbilityInvisibilityDesc = "ability.invisibility.desc";
        [UiArgs("window", "live", "r")] public const string AbilityMarkKillDesc = "ability.markkill.desc";
        public const string AbilityPeckDesc = "ability.peck.desc";
        [UiArgs("mult", "secs")] public const string AbilityQuickDropDesc = "ability.quickdrop.desc";
        [UiArgs("mult", "secs")] public const string AbilityRollPushDesc = "ability.rollpush.desc";
        [UiArgs("secs")] public const string AbilityRootEggDesc = "ability.rootegg.desc";
        [UiArgs("mult", "secs")] public const string AbilityRuffleDesc = "ability.ruffle.desc";
        [UiArgs("n", "r")] public const string AbilityScrapDesc = "ability.scrap.desc";
        public const string AbilityShadowstepDesc = "ability.shadowstep.desc";
        [UiArgs("r", "secs", "pct")] public const string AbilitySmokeRoostDesc = "ability.smokeroost.desc";
        [UiArgs("n", "r")] public const string AbilitySnatchDesc = "ability.snatch.desc";
        [UiArgs("n", "r", "secs")] public const string AbilitySneakyStealDesc = "ability.sneakysteal.desc";
        [UiArgs("secs", "mult")] public const string AbilitySpeedBurstDesc = "ability.speedburst.desc";
        [UiArgs("secs", "n")] public const string AbilitySpineCoatDesc = "ability.spinecoat.desc";
        [UiArgs("walk", "egg")] public const string AbilityTurtleModeDesc = "ability.turtlemode.desc";

        // ---- Perks (templated from each passive's own fields) ----
        [UiArgs("out")] public const string PerkRelentlessLine = "perk.relentless.line";
        [UiArgs("out", "in")] public const string PerkRelentlessDetail = "perk.relentless.detail";
        [UiArgs("pct", "peck", "stun", "shove")] public const string PerkBullyLine = "perk.bully.line";
        [UiArgs("pct", "peck", "stun", "shove", "lock")] public const string PerkBullyDetail = "perk.bully.detail";
        [UiArgs("steal")] public const string PerkEnforcerLine = "perk.enforcer.line";
        [UiArgs("fresh", "steal", "cap", "secs", "peck")] public const string PerkEnforcerDetail = "perk.enforcer.detail";
        [UiArgs("bounty", "prize", "cap")] public const string PerkThiefLine = "perk.thief.line";
        [UiArgs("bounty", "prize", "goal", "cap")] public const string PerkThiefDetail = "perk.thief.detail";
        [UiArgs("pct")] public const string PerkSlipperyLine = "perk.slippery.line";
        public const string PerkSlipperyDetail = "perk.slippery.detail";
        public const string PerkBulwarkLine = "perk.bulwark.line";
        [UiArgs("kb", "cc")] public const string PerkBulwarkDetail = "perk.bulwark.detail";
        [UiArgs("cap")] public const string PerkHoarderLine = "perk.hoarder.line";
        [UiArgs("cap")] public const string PerkHoarderDetail = "perk.hoarder.detail";
        [UiArgs("pct")] public const string PerkFeatherfootLine = "perk.featherfoot.line";
        [UiArgs("pct")] public const string PerkFeatherfootDetail = "perk.featherfoot.detail";
        [UiArgs("x", "cap")] public const string PerkSpoilerLine = "perk.spoiler.line";
        [UiArgs("x", "cap")] public const string PerkSpoilerDetail = "perk.spoiler.detail";

        // ---- Loadout ----
        public const string LoadoutRowShared = "loadout.row.shared";
        [UiArgs("cls")] public const string LoadoutRowClass = "loadout.row.class";
        public const string LoadoutDetailEmpty = "loadout.detail.empty";
        [UiArgs("perk")] public const string LoadoutKitTitle = "loadout.kit.title";
        public const string MarkHexKill = "mark.hex.kill";
        public const string HudBackIn = "hud.backin";
        public const string HudAutoPeckTag = "hud.autoPeck.tag";
        public const string MarkToast = "mark.toast";
        [UiArgs("secs")] public const string MarkClock = "mark.clock";
        [UiArgs("secs")] public const string MarkClockArming = "mark.clock.arming";
        [UiArgs("m")] public const string MarkDistance = "mark.distance";
        public const string LoadoutNext = "loadout.next";
        public const string LoadoutRegistryMissing = "loadout.registryMissing";
        public const string SlotEmpty = "slot.empty";
        public const string HintConsole = "hint.console";
        public const string CategorySteal = "category.steal";
        public const string CategoryControl = "category.control";
        public const string CategoryDefense = "category.defense";
        public const string CategoryUtility = "category.utility";
        public const string CooldownShort = "cooldown.short";
        public const string CooldownMed = "cooldown.med";

        // ---- Settings ----
        public const string SettingsTitle = "settings.title";
        public const string LobbyDailyTaskHead = "lobby.dailyTask.head";
        public const string RampLocked = "ramp.locked";
        [UiArgs("n")] public const string RampStepFallback = "ramp.step.fallback";
        [UiArgs("cls", "objective")] public const string RampClassLocked = "ramp.class.locked";
        public const string SettingsClose = "settings.close";
        public const string SettingsRangeGuides = "settings.rangeGuides";
        public const string SettingsRangeGuidesDesc = "settings.rangeGuides.desc";
        public const string SettingsDevMode = "settings.devMode";
        public const string SettingsDevModeDesc = "settings.devMode.desc";
        public const string SettingsMapChoice = "settings.mapChoice";
        public const string SettingsMapChoiceDesc = "settings.mapChoice.desc";
        public const string SettingsPerformance = "settings.performance";
        public const string SettingsPerformanceDesc = "settings.performance.desc";
        public const string SettingsReducedMotion = "settings.reducedMotion";
        public const string SettingsReducedMotionDesc = "settings.reducedMotion.desc";
        public const string SettingsAutoPeck = "settings.autoPeck";
        public const string SettingsAutoPeckDesc = "settings.autoPeck.desc";
        public const string SettingsQuickMoves = "settings.quickMoves";
        public const string SettingsQuickMovesDesc = "settings.quickMoves.desc";
        public const string SettingsKeyboard = "settings.keyboard";
        public const string SettingsKeyboardDesc = "settings.keyboard.desc";
        public const string SettingsKeyboardWasd = "settings.keyboard.wasd";
        public const string SettingsKeyboardQwer = "settings.keyboard.qwer";
        public const string SettingsBuzzWhenHit = "settings.buzzWhenHit";
        public const string SettingsBuzzWhenHitDesc = "settings.buzzWhenHit.desc";
        public const string SettingsMusicVolume = "settings.musicVolume";
        public const string SettingsSfxVolume = "settings.sfxVolume";

        // ---- Lobby ----
        public const string LobbyRules = "lobby.rules";
        public const string LobbyInviteLabel = "lobby.invite.label";
        public const string LobbyJoinLabel = "lobby.join.label";
        public const string LobbySettingArena = "lobby.setting.arena";
        public const string LobbySettingTime = "lobby.setting.time";
        public const string LobbySettingGoal = "lobby.setting.goal";
        public const string LobbySettingMode = "lobby.setting.mode";
        public const string LobbyValueArena = "lobby.value.arena";
        [UiArgs("name")] public const string LobbyValueArenaPick = "lobby.value.arenaPick";
        public const string LobbyValueMode = "lobby.value.mode";
        [UiArgs("n")] public const string LobbyValueGoal = "lobby.value.goal";
        [UiArgs("n", "max")] public const string LobbyCount = "lobby.count";
        [UiArgs("cpu")] public const string LobbyStatusSolo = "lobby.status.solo";
        public const string LobbyStatusWaiting = "lobby.status.waiting";
        /// <summary>THE COOP status pill when this device is the couch-mode TV screen.</summary>
        public const string LobbyStatusTvScreen = "lobby.status.tvScreen";
        /// <summary>THE COOP, TV SCREEN only: switch from hosting to joining a game with its code.</summary>
        public const string LobbyTvJoinInstead = "lobby.tv.joinInstead";
        /// <summary>THE COOP, TV SCREEN only: switch from joining back to hosting a new game.</summary>
        public const string LobbyTvHostInstead = "lobby.tv.hostInstead";
        /// <summary>THE COOP, hosts: CPU birds fill the empty corners at START (on / off).</summary>
        public const string LobbyCpuFillOn = "lobby.cpuFill.on";
        public const string LobbyCpuFillOff = "lobby.cpuFill.off";
        /// <summary>THE COOP, hosts: only people with the code join / FIND A GAME can also bring online players.</summary>
        public const string LobbyFriendsOnly = "lobby.online.friendsOnly";
        public const string LobbyOpenToAll = "lobby.online.openToAll";
        /// <summary>THE COOP, join: no code, join any open game.</summary>
        public const string LobbyFindGame = "lobby.findGame";
        /// <summary>Phone in a game with a TV SCREEN, controller-only view: where to look.</summary>
        public const string HudCouchLookAtTv = "hud.couch.lookAtTv";
        /// <summary>Phone in a TV game, controller-only view: the switch to the close-up view of its own bird.</summary>
        public const string HudCouchShowMyBird = "hud.couch.showMyBird";
        /// <summary>Phone in a TV game, close-up view: the switch back to the controller only.</summary>
        public const string HudCouchPadOnly = "hud.couch.padOnly";
        [UiArgs("cpu")] public const string LobbyHintSolo = "lobby.hint.solo";
        public const string LobbyStatusEnterCode = "lobby.status.enterCode";
        [UiArgs("n")] public const string LobbyWaitingFor = "lobby.waitingFor";
        /// <summary>An open seat whose corner is not known yet (a guest before joining).</summary>
        public const string LobbyWaitingForPlayer = "lobby.waitingForPlayer";
        [UiArgs("n")] public const string LobbyPlayerTag = "lobby.playerTag";
        [UiArgs("cls", "role")] public const string LobbyClassLine = "lobby.classLine";
        public const string LobbyCodePlaceholder = "lobby.codePlaceholder";
        [UiArgs("code")] public const string LobbyCopied = "lobby.copied";
        public const string LobbyErrCreate = "lobby.err.create";
        public const string LobbyErrNoCode = "lobby.err.noCode";
        public const string LobbyErrJoin = "lobby.err.join";
        public const string LobbyErrLoad = "lobby.err.load";
        public const string LobbyJoining = "lobby.joining";
        public const string TagHost = "tag.host";
        public const string TagCpu = "tag.cpu";
        public const string StateReady = "state.ready";
        public const string StatePicking = "state.picking";
        public const string LobbyAllReady = "lobby.allReady";
        public const string CountdownGo = "countdown.go";
        public const string LobbyBot1 = "lobby.bot.1";
        public const string LobbyBot2 = "lobby.bot.2";
        public const string LobbyBot3 = "lobby.bot.3";
        public const string LobbyBot4 = "lobby.bot.4";

        // ---- Post-match overlay ----
        public const string PostmatchStandings = "postmatch.standings";
        [UiArgs("name")] public const string PostmatchWins = "postmatch.wins";
        public const string PostmatchEnded = "postmatch.ended";
        [UiArgs("n")] public const string PostmatchTargetReached = "postmatch.target.reached";
        [UiArgs("n")] public const string PostmatchTargetTimeout = "postmatch.target.timeout";
        public const string PostmatchHostOnly = "postmatch.hostOnly";
        [UiArgs("n")] public const string PostmatchKosOne = "postmatch.kos.one";
        [UiArgs("n")] public const string PostmatchKosMany = "postmatch.kos.many";
        [UiArgs("cls")] public const string PostmatchWinSub = "postmatch.winSub";
        public const string PostmatchNoWinner = "postmatch.noWinner";

        // ---- Phase 4 overlays (in-match lobby, session end, intro, HUD goal) ----
        public const string PostmatchYouWin = "postmatch.youWin";
        public const string PostmatchDraw = "postmatch.draw";
        [UiArgs("you", "place")] public const string PostmatchYouPlace = "postmatch.youPlace";
        [UiArgs("you", "place")] public const string PostmatchYouPlaceTied = "postmatch.youPlaceTied";
        public const string PostmatchTiedKos = "postmatch.tiedKos";
        public const string PostmatchTied = "postmatch.tied";
        public const string PostmatchTiedTop = "postmatch.tiedTop";
        public const string LobbyHintHost = "lobby.hint.host";
        public const string LobbyHintGuest = "lobby.hint.guest";
        public const string SessionEnded = "session.ended";
        [UiArgs("n")] public const string SessionReturning = "session.returning";
        public const string CountdownGetReady = "countdown.getReady";
        [UiArgs("n")] public const string HudGoal = "hud.goal";
        public const string HudGoalUnknown = "hud.goal.unknown";

        // ---- Phase 4 menu (GEAR UP caret, join status) ----
        public const string LoadoutSwap = "loadout.swap";
        public const string LobbyStatusCodeReady = "lobby.status.codeReady";

        // ---- Phase 4 HUD (re-audit item 4: top-bar timer + ranks, final-minute event banner) ----
        public const string HudTimerNone = "hud.timer.none";
        public const string HudTimerWait = "hud.timer.wait";
        public const string HudTimerEnded = "hud.timer.ended";
        public const string HudRank1 = "hud.rank.1";
        public const string HudRank2 = "hud.rank.2";
        public const string HudRank3 = "hud.rank.3";
        public const string HudRank4 = "hud.rank.4";
        [UiArgs("n")] public const string HudEventHeader = "hud.event.header";
        public const string HudEventGoldenPile = "hud.event.goldenPile";
        public const string HudEventUnderdogSurge = "hud.event.underdogSurge";
        public const string HudEventRestock = "hud.event.restock";
        /// <summary>The top-centre banner when one bird takes the leader crown (LeaderFeedback; Maestro 2026-12-04).</summary>
        public const string HudBannerLeaderNew = "hud.banner.leaderNew";
        /// <summary>The same banner when several birds share the top and all wear the crown.</summary>
        public const string HudBannerLeaderTied = "hud.banner.leaderTied";
        /// <summary>Joins two names on the tied-leaders line ("You & DashFox"); folded left for three or four.</summary>
        [UiArgs("a", "b")] public const string HudBannerLeaderPair = "hud.banner.leaderPair";
        /// <summary>Grey floating pop over a victim whose steal was refused by the steal-proof state.</summary>
        public const string HudPopSafe = "hud.pop.safe";
        public const string HudPopStun = "hud.pop.stun";
        /// <summary>The one kid word for root / pin (Maestro, round 4 decision 8).</summary>
        public const string HudPopStuck = "hud.pop.stuck";
        public const string HudPopSlow = "hud.pop.slow";
        public const string HudPopImmune = "hud.pop.immune";
        public const string HudPopFull = "hud.pop.full";
        /// <summary>The hunter's own pop as its Hunt (Death Mark) kill goes live; local player only (spec D5b / D7b).</summary>
        public const string HudPopHunt = "hud.pop.hunt";
        /// <summary>The hunter's own pop when its mark ends without a pounce and not behind a wall or egg (K6); local Assassin only.</summary>
        public const string HudPopMissed = "hud.pop.missed";
        /// <summary>Self-pops (spec D7b): drawn on the local bird's own screen only, via <c>FloatingCombatText.SpawnSelfPop</c>.</summary>
        public const string HudPopWaddle = "hud.pop.waddle";
        public const string HudPopEgg = "hud.pop.egg";
        public const string HudPopHatch = "hud.pop.hatch";
        public const string HudPopPoof = "hud.pop.poof";
        public const string HudPopFast = "hud.pop.fast";
        public const string HudPopHop = "hud.pop.hop";
        [UiArgs("n")] public const string HudPopRobbed = "hud.pop.robbed";
        [UiArgs("n")] public const string HudPopGrabbed = "hud.pop.grabbed";
        /// <summary>The knockback victim's pop, on every peer like STUN (spec section 5).</summary>
        public const string HudPopPush = "hud.pop.push";
        /// <summary>The marked rival's warning when the Thief's loot mark lands on it (a self-pop). Working word: the narrative designer owns the final one.</summary>
        public const string HudPopMarked = "hud.pop.marked";
        /// <summary>The Thief's reward pop when a marked steal pays: the bounty that fitted, from the event.</summary>
        [UiArgs("n")] public const string HudPopLootTake = "hud.pop.lootTake";
        /// <summary>The Bully's own pop when a hit took food: the amount the hit credited, from the event (BL-227).</summary>
        [UiArgs("n")] public const string HudPopHitTake = "hud.pop.hitTake";
        /// <summary>The Enforcer's pop over a rival it just put a debt on: the debts it now holds there.</summary>
        [UiArgs("n")] public const string HudPopDebt = "hud.pop.debt";
        /// <summary>The Enforcer's pop over a rival whose fresh state its hit spent (the extra debt it stacked). No number: a cash in the same moment can already have spent the count.</summary>
        public const string HudPopFresh = "hud.pop.fresh";
        /// <summary>The Enforcer's pop when a Steal cashed debts: the food the debts added.</summary>
        [UiArgs("n")] public const string HudPopDebtCash = "hud.pop.debtCash";
        public const string HudStatusStun = "hud.status.stun";
        public const string HudStatusStuck = "hud.status.stuck";
        public const string HudStatusSlow = "hud.status.slow";
        /// <summary>World-space status badge words (feedback batch C3). Separate from the self-pop keys: those are only for the self-pop path.</summary>
        public const string HudBadgeWaddle = "hud.badge.waddle";
        public const string HudBadgeEgg = "hud.badge.egg";
        public const string HudBadgeHidden = "hud.badge.hidden";
        public const string HudBadgeFast = "hud.badge.fast";
        /// <summary>The coin-bag badge the marked rival wears on its own screen.</summary>
        public const string HudBadgeLoot = "hud.badge.loot";
        /// <summary>The word on the pill a rival of the local Enforcer wears while it is fresh (only the Enforcer sees it).</summary>
        public const string HudBadgeFresh = "hud.badge.fresh";
        /// <summary>The local player's own cue while an Enforcer holds debts on it: the count.</summary>
        [UiArgs("n")] public const string HudBadgeOwe = "hud.badge.owe";
        /// <summary>The number on the Enforcer's Steal hex: the food the next Steal would take from the nearest carrier in reach.</summary>
        [UiArgs("n")] public const string HudHexStealAmount = "hud.hex.stealAmount";
        public const string HudHintHoldTouch = "hud.hint.hold.touch";
        public const string HudHintHoldPad = "hud.hint.hold.pad";
        public const string HudHintHoldKeys = "hud.hint.hold.keys";

        // ---- Phase 5 (round-2 findings 11 + 13: GET READY waiting line, host-left notice) ----
        [UiArgs("name")] public const string CountdownWaitingFor = "countdown.waitingFor";
        public const string CountdownWaitingSomeone = "countdown.waitingSomeone";
        public const string SessionHostLeft = "session.hostLeft";

        // ---- Phase 6 chunk 7b (round-3 finding 4: leaving a running match) ----
        public const string LeaveTitle = "leave.title";
        public const string LeaveBodySolo = "leave.body.solo";
        public const string LeaveBodyMp = "leave.body.mp";
        public const string LeaveKeep = "leave.keep";

        // ---- Phase 5 chunk 2 (round-2 findings 2 + 12: in-match waiting room, session end) ----
        public const string NavLeave = "nav.leave";
        public const string BtnChangeBird = "btn.changeBird";
        public const string SessionClosed = "session.closed";
        public const string SessionReasonSignal = "session.reason.signal";
        public const string SessionReasonClosed = "session.reason.closed";
        public const string SessionReasonFull = "session.reason.full";
        public const string SessionReasonBusy = "session.reason.busy";
        public const string SessionReasonNotFound = "session.reason.notFound";
        public const string SessionReasonAuth = "session.reason.auth";
        public const string SessionReasonVersion = "session.reason.version";
        public const string SessionReasonGeneric = "session.reason.generic";

        // ---- Phase 5 chunk 5 (round-2 finding 10: join pill for a half-typed code) ----
        public const string LobbyStatusKeepTyping = "lobby.status.keepTyping";

        // ---- CW-218 (lost connection: "You were disconnected" + REJOIN on the main menu) ----
        public const string DisconnectTitle = "disconnect.title";
        public const string DisconnectRejoining = "disconnect.rejoining";
        public const string DisconnectRejoinFailed = "disconnect.rejoinFailed";
        public const string BtnRejoin = "btn.rejoin";
        public const string BtnBackToMenu = "btn.backToMenu";

        // ---- Dev-tools balance editor (Diagnostics DevBalanceEditor; opened from the Developer Mode row of the main menu) ----
        public const string BtnBalanceEditor = "btn.balanceEditor";
        public const string DevBalanceTitle = "dev.balance.title";
        public const string DevBalanceClose = "dev.balance.close";
        public const string DevBalanceFilter = "dev.balance.filter";
        [UiArgs("hash", "origin", "window")] public const string DevBalanceState = "dev.balance.state";
        public const string DevBalanceWindowOpen = "dev.balance.window.open";
        public const string DevBalanceWindowClosed = "dev.balance.window.closed";
        public const string DevBalanceColField = "dev.balance.colField";
        public const string DevBalanceColShipped = "dev.balance.colShipped";
        public const string DevBalanceColNow = "dev.balance.colNow";
        public const string DevBalanceColNew = "dev.balance.colNew";
        [UiArgs("asset", "group")] public const string DevBalanceGroup = "dev.balance.group";
        public const string DevBalanceGroupClass = "dev.balance.group.class";
        public const string DevBalanceGroupSpecialization = "dev.balance.group.specialization";
        public const string DevBalanceGroupAbility = "dev.balance.group.ability";
        public const string DevBalanceGroupMatch = "dev.balance.group.match";
        public const string DevBalanceCheck = "dev.balance.check";
        public const string DevBalanceApply = "dev.balance.apply";
        public const string DevBalanceApplyLater = "dev.balance.applyLater";
        public const string DevBalanceReset = "dev.balance.reset";
        public const string DevBalanceCopy = "dev.balance.copy";
        public const string DevBalanceDeltaTitle = "dev.balance.deltaTitle";
        public const string DevBalanceStatusIdle = "dev.balance.status.idle";
        [UiArgs("list")] public const string DevBalanceStatusProblems = "dev.balance.status.problems";
        [UiArgs("reason")] public const string DevBalanceStatusRefused = "dev.balance.status.refused";
        public const string DevBalanceStatusNoChange = "dev.balance.status.noChange";
        [UiArgs("count", "list")] public const string DevBalanceStatusChanges = "dev.balance.status.changes";
        [UiArgs("list")] public const string DevBalanceStatusIgnored = "dev.balance.status.ignored";
        public const string DevBalanceOracleHeader = "dev.balance.oracle.header";
        [UiArgs("reason")] public const string DevBalanceOracleSkipped = "dev.balance.oracle.skipped";
        [UiArgs("reason")] public const string DevBalanceOracleUnavailable = "dev.balance.oracle.unavailable";
        [UiArgs("label", "before", "after", "change")] public const string DevBalanceOracleLine = "dev.balance.oracle.line";
        public const string DevBalanceOracleNotModelled = "dev.balance.oracle.notModelled";
        [UiArgs("item")] public const string DevBalanceOracleNotModelledItem = "dev.balance.oracle.notModelledItem";
        [UiArgs("hash")] public const string DevBalanceResultApplied = "dev.balance.result.applied";
        [UiArgs("hash")] public const string DevBalanceResultStored = "dev.balance.result.stored";
        [UiArgs("reason")] public const string DevBalanceResultRefused = "dev.balance.result.refused";
        public const string DevBalanceResultNotAllowed = "dev.balance.result.notAllowed";
        [UiArgs("hash", "origin")] public const string DevBalanceResultCleared = "dev.balance.result.cleared";
        [UiArgs("hash")] public const string DevBalanceResultClearedLater = "dev.balance.result.clearedLater";
        [UiArgs("hash")] public const string DevBalanceCopied = "dev.balance.copied";
        public const string DevBalanceCopyFailed = "dev.balance.copyFailed";
        public const string DevBalanceStatusStale = "dev.balance.status.stale";
        [UiArgs("hash")] public const string DevBalancePending = "dev.balance.pending";
        [UiArgs("reason")] public const string DevBalanceUnavailable = "dev.balance.unavailable";

        // ---- Progression text: Profile page ----
        public const string ProfileTitle = "profile.title";
        public const string ProfileBack = "profile.back";
        public const string ProfileNotReady = "profile.notReady";
        public const string ProfileReroll = "profile.reroll";
        public const string ProfileRerollHint = "profile.reroll.hint";
        public const string ProfileCaptionTitle = "profile.caption.title";
        public const string ProfileCaptionEmblem = "profile.caption.emblem";
        public const string ProfileCaptionBanner = "profile.caption.banner";
        public const string ProfileCaptionRecords = "profile.caption.records";
        public const string ProfileCaptionCareer = "profile.caption.career";
        public const string ProfileCaptionRecent = "profile.caption.recent";
        public const string ProfileCaptionBests = "profile.caption.bests";
        public const string ProfileCaptionByClass = "profile.caption.byClass";
        public const string ProfileRecentEmpty = "profile.recent.empty";
        // ---- Progression text: Profile page ----
        public const string ProfileTitleNone = "profile.title.none";
        public const string ProfileFilterAll = "profile.filter.all";
        public const string ProfileFilterLosing = "profile.filter.losing";
        public const string ProfileRecordsNone = "profile.records.none";
        public const string ProfileRecordsNoMatch = "profile.records.noMatch";
        public const string ProfileRecordEarned = "profile.record.earned";
        [UiArgs("day")] public const string ProfileRecordEarnedOn = "profile.record.earnedOn";
        [UiArgs("value", "target")] public const string ProfileRecordBest = "profile.record.best";
        [UiArgs("title")] public const string ProfileRecordWithTitle = "profile.record.withTitle";
        public const string ProfileStatRounds = "profile.stat.rounds";
        public const string ProfileStatWins = "profile.stat.wins";
        public const string ProfileStatGrain = "profile.stat.grain";
        public const string ProfileStatBanked = "profile.stat.banked";
        public const string ProfileStatStolen = "profile.stat.stolen";
        public const string ProfileStatRivalsRobbed = "profile.stat.rivalsRobbed";
        public const string ProfileBestBanked = "profile.best.banked";
        public const string ProfileBestStolen = "profile.best.stolen";
        public const string ProfileBestRobbed = "profile.best.robbed";
        [UiArgs("class", "level")] public const string ProfileMasteryName = "profile.mastery.name";
        [UiArgs("rounds", "wins")] public const string ProfileMasteryMeta = "profile.mastery.meta";
        [UiArgs("best", "more", "next")] public const string ProfileMasteryNext = "profile.mastery.next";
        [UiArgs("best")] public const string ProfileMasteryMax = "profile.mastery.max";
        [UiArgs("class", "level")] public const string ProfileMasteryLabel = "profile.mastery.label";
        // ---- Progression text: Menu and ramp ----
        [UiArgs("n")] public const string ProgressionGrainBalance = "progression.grain.balance";
        // ---- Progression text: Match end ----
        [UiArgs("n")] public const string ProgressionResultsGrain = "progression.results.grain";
        [UiArgs("n", "bonus")] public const string ProgressionResultsGrainBonus = "progression.results.grainBonus";
        [UiArgs("n")] public const string ProgressionResultsBonus = "progression.results.bonus";
        // ---- Progression text: Daily task catalogue ----
        public const string ProgressionDailyPlayARoundName = "progression.daily.play_a_round.name";
        public const string ProgressionDailyPlayARoundDesc = "progression.daily.play_a_round.desc";
        [UiArgs("n")] public const string ProgressionDailyBank5Name = "progression.daily.bank_5.name";
        [UiArgs("n")] public const string ProgressionDailyBank5Desc = "progression.daily.bank_5.desc";
        [UiArgs("n")] public const string ProgressionDailyMoves10Name = "progression.daily.moves_10.name";
        [UiArgs("n")] public const string ProgressionDailyMoves10Desc = "progression.daily.moves_10.desc";
        [UiArgs("n")] public const string ProgressionDailyHits3Name = "progression.daily.hits_3.name";
        [UiArgs("n")] public const string ProgressionDailyHits3Desc = "progression.daily.hits_3.desc";
        [UiArgs("n")] public const string ProgressionDailyBank10Name = "progression.daily.bank_10.name";
        [UiArgs("n")] public const string ProgressionDailyBank10Desc = "progression.daily.bank_10.desc";
        // ---- Progression text: Goals ----
        [UiArgs("n")] public const string ProgressionGoalBankTotalName = "progression.goal.bank_total.name";
        [UiArgs("n")] public const string ProgressionGoalBankTotalDesc = "progression.goal.bank_total.desc";
        [UiArgs("n")] public const string ProgressionGoalPlayRoundsName = "progression.goal.play_rounds.name";
        [UiArgs("n")] public const string ProgressionGoalPlayRoundsDesc = "progression.goal.play_rounds.desc";
        [UiArgs("n")] public const string ProgressionGoalUseMovesName = "progression.goal.use_moves.name";
        [UiArgs("n")] public const string ProgressionGoalUseMovesDesc = "progression.goal.use_moves.desc";
        [UiArgs("n")] public const string ProgressionGoalLandHitsName = "progression.goal.land_hits.name";
        [UiArgs("n")] public const string ProgressionGoalLandHitsDesc = "progression.goal.land_hits.desc";
        [UiArgs("n")] public const string ProgressionGoalGoodRoundsName = "progression.goal.good_rounds.name";
        [UiArgs("n", "bar")] public const string ProgressionGoalGoodRoundsDesc = "progression.goal.good_rounds.desc";
        public const string ProgressionGoalClassMissionName = "progression.goal.class_mission.name";
        [UiArgs("n", "class")] public const string ProgressionGoalClassMissionDesc = "progression.goal.class_mission.desc";
        // ---- Progression text: Ramp steps ----
        public const string ProgressionRampFirstCluckName = "progression.ramp.first_cluck.name";
        [UiArgs("n")] public const string ProgressionRampFirstCluckObjective = "progression.ramp.first_cluck.objective";
        public const string ProgressionRampGettingRobbedName = "progression.ramp.getting_robbed.name";
        [UiArgs("n")] public const string ProgressionRampGettingRobbedObjective = "progression.ramp.getting_robbed.objective";
        public const string ProgressionRampYourLoadoutName = "progression.ramp.your_loadout.name";
        [UiArgs("n")] public const string ProgressionRampYourLoadoutObjective = "progression.ramp.your_loadout.objective";
        public const string ProgressionRampOtherChickensName = "progression.ramp.other_chickens.name";
        public const string ProgressionRampOtherChickensObjective = "progression.ramp.other_chickens.objective";
        // ---- Progression text: Records ----
        public const string ProgressionRecordFullCoopName = "progression.record.full_coop.name";
        [UiArgs("n")] public const string ProgressionRecordFullCoopDesc = "progression.record.full_coop.desc";
        public const string ProgressionRecordTheUnbankedName = "progression.record.the_unbanked.name";
        [UiArgs("n")] public const string ProgressionRecordTheUnbankedDesc = "progression.record.the_unbanked.desc";
        public const string ProgressionRecordFeatherweightHaulerName = "progression.record.featherweight_hauler.name";
        [UiArgs("n")] public const string ProgressionRecordFeatherweightHaulerDesc = "progression.record.featherweight_hauler.desc";
        public const string ProgressionRecordDevotedName = "progression.record.devoted.name";
        [UiArgs("n")] public const string ProgressionRecordDevotedDesc = "progression.record.devoted.desc";
        public const string ProgressionRecordWholeFlockName = "progression.record.whole_flock.name";
        public const string ProgressionRecordWholeFlockDesc = "progression.record.whole_flock.desc";
        public const string ProgressionRecordThreeTimeThiefName = "progression.record.three_time_thief.name";
        [UiArgs("n")] public const string ProgressionRecordThreeTimeThiefDesc = "progression.record.three_time_thief.desc";
        public const string ProgressionRecordHighwayHenName = "progression.record.highway_hen.name";
        [UiArgs("n")] public const string ProgressionRecordHighwayHenDesc = "progression.record.highway_hen.desc";
        public const string ProgressionRecordEmptyBeakName = "progression.record.empty_beak.name";
        public const string ProgressionRecordEmptyBeakDesc = "progression.record.empty_beak.desc";
        public const string ProgressionRecordGroupForaging = "progression.record.group.foraging";
        public const string ProgressionRecordGroupThievery = "progression.record.group.thievery";
        public const string ProgressionRecordGroupDenial = "progression.record.group.denial";
        public const string ProgressionRecordGroupMastery = "progression.record.group.mastery";
        public const string ProgressionBannerBarnwood = "progression.banner.barnwood";
        public const string ProgressionBannerHarvest = "progression.banner.harvest";
        public const string ProgressionBannerMidnight = "progression.banner.midnight";
        // ---- Progression text: ramp objective on PICK YOUR BIRD ----
        public const string ProgressionRampHead = "progression.ramp.head";
        [UiArgs("n", "total")] public const string ProgressionRampStep = "progression.ramp.step";
        [UiArgs("name", "objective")] public const string ProgressionRampLine = "progression.ramp.line";
        public const string ProgressionRampDone = "progression.ramp.done";
        public const string ProgressionRampOfferObjective = "progression.ramp.offer.objective";
        public const string ProgressionRampNew = "progression.ramp.new";
        [UiArgs("done", "total")] public const string ProgressionRampKitProgress = "progression.ramp.kit.progress";
        // ---- Progression text: kit names ----
        public const string ProgressionKitBully = "progression.kit.bully";
        public const string ProgressionKitEnforcer = "progression.kit.enforcer";
        public const string ProgressionKitHoarder = "progression.kit.hoarder";
        public const string ProgressionKitBulwark = "progression.kit.bulwark";
        public const string ProgressionKitSlippery = "progression.kit.slippery";
        public const string ProgressionKitFeatherfoot = "progression.kit.featherfoot";
        public const string ProgressionKitSpoiler = "progression.kit.spoiler";
        public const string ProgressionKitThief = "progression.kit.thief";
        // ---- Progression text: locked refusals ----
        [UiArgs("kit", "objective")] public const string ProgressionLockedKit = "progression.locked.kit";
        [UiArgs("kit")] public const string ProgressionLockedKitWait = "progression.locked.kit.wait";
        [UiArgs("kit", "prev")] public const string ProgressionLockedKitQueue = "progression.locked.kit.queue";
        [UiArgs("class", "objective")] public const string ProgressionLockedClass = "progression.locked.class";
        // ---- Progression text: weekly goals block ----
        public const string ProgressionWeekHead = "progression.week.head";
        [UiArgs("done", "target")] public const string ProgressionGoalLine = "progression.goal.line";
        [UiArgs("n")] public const string ProgressionGoalReward = "progression.goal.reward";
        [UiArgs("tier", "target")] public const string ProgressionGoalTierReached = "progression.goal.tier.reached";
        public const string ProgressionGoalComplete = "progression.goal.complete";
        public const string ProgressionGoalClassMissionLabel = "progression.goal.classMission.label";
        [UiArgs("target", "class", "done")] public const string ProgressionGoalClassMissionLine = "progression.goal.classMission.line";
        [UiArgs("done", "total")] public const string ProgressionWeekSummary = "progression.week.summary";
        // ---- Progression text: done chip, daily card, identity ----
        public const string ProgressionChipDone = "progression.chip.done";
        [UiArgs("n")] public const string ProgressionDailyReward = "progression.daily.reward";
        [UiArgs("name", "reward")] public const string ProgressionDailyCard = "progression.daily.card";
        [UiArgs("n")] public const string ProgressionIdentityGrain = "progression.identity.grain";
        public const string ProgressionGrainTotal = "progression.grain.total";

    }
}
