using System.Collections.Generic;
using System.IO;
using CluckWars.Diagnostics;
using CluckWars.Localization;
using CluckWars.Services;
using CluckWars.Settings;
using CluckWars.UI;
using NUnit.Framework;

namespace CluckWars.Tests
{
    /// <summary>
    /// Couch mode, step A1 (feature/couch-tv): a device is the shared TV SCREEN of an online session, which it hosts or
    /// joins with the code (any online session keeps a seat for one). It is a real session member that plays no chicken
    /// and frames the whole arena. The rules are pure
    /// (<see cref="ScreenSeatRules"/>); the wiring is checked against the source, the repository's pattern for
    /// MonoBehaviour and NetworkBehaviour code that EditMode cannot run.
    /// </summary>
    public sealed class CouchScreenTests
    {
        private static string Read(string rel) =>
            File.ReadAllText(Path.Combine(Path.GetDirectoryName(UnityEngine.Application.dataPath), rel));

        // ---- rules ----------------------------------------------------------------------------------------------

        [Test]
        public void TheScreen_HostsOrJoins_ButNeverPlaysSolo()
        {
            Assert.IsTrue(ScreenSeatRules.IsScreen(SessionMode.Host, tvScreen: true));
            Assert.IsTrue(ScreenSeatRules.IsScreen(SessionMode.Join, tvScreen: true), "a TV can join any online game");
            Assert.IsFalse(ScreenSeatRules.IsScreen(SessionMode.Host, tvScreen: false), "a normal host plays");
            Assert.IsFalse(ScreenSeatRules.IsScreen(SessionMode.Solo, tvScreen: true), "a stale flag never turns a solo player into a screen");
        }

        [Test]
        public void EveryOnlineSession_KeepsOneSeatForAScreen()
        {
            Assert.AreEqual(5, ScreenSeatRules.SessionSeats(4, online: true), "four players plus a screen");
            Assert.AreEqual(4, ScreenSeatRules.SessionSeats(4, online: false), "solo has no seats to share");
        }

        [Test]
        public void OneScreenPerSession_UnlessTheScreenLeft()
        {
            Assert.IsTrue(ScreenSeatRules.AcceptsScreenClaim(hasScreen: false, screenStillHere: false));
            Assert.IsFalse(ScreenSeatRules.AcceptsScreenClaim(hasScreen: true, screenStillHere: true), "a second TV is refused");
            Assert.IsTrue(ScreenSeatRules.AcceptsScreenClaim(hasScreen: true, screenStillHere: false), "a TV can replace one that left");
        }

        [Test]
        public void TheSelectionDefault_IsNoScreen()
        {
            Assert.IsFalse(new SessionSelectionService().TvScreen);
        }

        // ---- wiring ---------------------------------------------------------------------------------------------

        [Test]
        public void TheScreen_SpawnsNoChicken_AndIsNeverWaitedFor()
        {
            string boot = Read("Assets/_Game/Scripts/Gameplay/MatchBootstrapper.cs");
            StringAssert.Contains("ScreenSeatRules.IsScreen(_selection.Mode, _selection.TvScreen)", boot, "the spawn skips the screen");

            string gm = Read("Assets/_Game/Scripts/Gameplay/GameManager.cs");
            StringAssert.Contains("[Networked] public PlayerRef ScreenPlayer", gm);
            StringAssert.Contains("ScreenPlayer = Runner.LocalPlayer", gm, "the hosting screen names itself");
            StringAssert.Contains("if (!HasStateAuthority && LocalIsScreen()) RPC_ClaimScreen();", gm, "a joining screen claims the seat");
            StringAssert.Contains("ScreenSeatRules.AcceptsScreenClaim(hasScreen, stillHere)", gm);
            StringAssert.Contains("player.IsRealPlayer && !IsScreen(player)", gm, "GET READY never waits for the screen's chicken");
            StringAssert.Contains("!player.IsRealPlayer || IsScreen(player)", gm, "the screen claims no base");
        }

        [Test]
        public void EveryHost_OpensOneMoreSessionAndLobbySeat()
        {
            string net = Read("Assets/_Game/Scripts/App/FusionNetworkService.cs");
            StringAssert.Contains("StartAsync(GameMode.Shared, sessionName, hosting: true, visible:", net, "only the host sizes the session");
            StringAssert.Contains("ScreenSeatRules.SessionSeats(maxPlayers, online: mode != GameMode.Single)", net);

            string coop = Read("Assets/_Game/Scripts/UI/MenuUiController.Coop.cs");
            StringAssert.Contains("ScreenSeatRules.SessionSeats(4, online: true)", coop);
        }

        [Test]
        public void TheScreensLobby_SwitchesBetweenHostingAndJoining()
        {
            StringAssert.Contains("name=\"TvSwitchBtn\"", Read("Assets/UI/Lobby.uxml"));
            string coop = Read("Assets/_Game/Scripts/UI/MenuUiController.Coop.cs");
            StringAssert.Contains("\"TvSwitchBtn\", b => b.clicked += ToggleTvSessionMode", coop);
            StringAssert.Contains("UiElements.SetShown(b, IsTvScreen)", coop, "players never see the switch");
            UiText.Reset();
            Assert.AreEqual("JOIN A GAME", UiText.Get(UiKeys.LobbyTvJoinInstead));
            Assert.AreEqual("NEW GAME", UiText.Get(UiKeys.LobbyTvHostInstead));
        }

        [Test]
        public void TheScreenCamera_HoldsTheWholeMap_AndCountsAsSettled()
        {
            string cam = Read("Assets/_Game/Scripts/Visuals/MatchCamera.cs");
            StringAssert.Contains("ArenaWarmupFraming.Compute(MapGenerator.ArenaHalfSize, _screenMargin", cam, "the warm-up's own whole-arena rule");
            StringAssert.Contains("_followSettled = true;", cam, "the arena readiness Camera gate must not wait for a bird the screen does not have");
        }

        [Test]
        public void TheMainMenu_OffersTvScreen()
        {
            StringAssert.Contains("name=\"TvScreenBtn\" text=\"@btn.tvScreen\"", Read("Assets/UI/MainMenu.uxml"));
            StringAssert.Contains("\"TvScreenBtn\", b => b.clicked += ChooseTvScreen", Read("Assets/_Game/Scripts/UI/MenuUiController.cs"));
            UiText.Reset();
            Assert.AreEqual("TV SCREEN", UiText.Get(UiKeys.BtnTvScreen));
            Assert.IsTrue(UiText.HasKey(UiKeys.LobbyStatusTvScreen));
        }

        [Test]
        public void TheScreen_BacksOutHome_NotToGearUp()
        {
            // ChooseTvScreen clears _lobbyViaGearUp: there is no GEAR UP behind the screen's lobby.
            Assert.AreEqual(MenuBackStep.MainMenu, MenuUiController.MenuBackTarget(3, lobbyViaGearUp: false));
            StringAssert.Contains("_lobbyViaGearUp = false;   // its BACK goes home", Read("Assets/_Game/Scripts/UI/MenuUiController.cs"));
        }
        // ---- step A2: the phone as a controller ---------------------------------------------------------------------

        [Test]
        public void ThePadOnlyView_ShowsOnAPlayingPhone_InATvGame_WhenThePlayerWantsIt()
        {
            Assert.IsTrue(CouchPad.ShowsPadOnly(onPhone: true, sessionHasScreen: true, localIsScreen: false, hasLocalBird: true, padOnlyPreferred: true));
            Assert.IsFalse(CouchPad.ShowsPadOnly(true, false, false, true, true), "no TV in the game: the phone keeps its view");
            Assert.IsFalse(CouchPad.ShowsPadOnly(true, true, true, true, true), "the screen itself never");
            Assert.IsFalse(CouchPad.ShowsPadOnly(true, true, false, false, true), "no bird yet: nothing to control");
            Assert.IsFalse(CouchPad.ShowsPadOnly(true, true, false, true, false), "the player chose the close-up view");
            Assert.IsFalse(CouchPad.ShowsPadOnly(false, true, false, true, true), "a PC player has no on-screen pad");
            Assert.IsTrue(CouchPad.ShowsSwitch(true, true, false, true), "the switch shows in both views");
            Assert.IsFalse(CouchPad.ShowsSwitch(true, false, false, true));
        }

        [Test]
        public void ThePadOnlyView_DefaultsOn_AndForcesQuickMoves()
        {
            string key = PlayerPreferences.PadOnlyInTvGamesKey;
            bool hadKey = UnityEngine.PlayerPrefs.HasKey(key);
            int saved = UnityEngine.PlayerPrefs.GetInt(key, 1);
            bool was = CouchPad.PadOnlyActive;
            try
            {
                UnityEngine.PlayerPrefs.DeleteKey(key);
                PlayerPreferences.ResetCache();
                Assert.IsTrue(PlayerPreferences.PadOnlyInTvGames, "controller only by default (Maestro, 2026-12-08)");
                CouchPad.PadOnlyActive = true;
                Assert.IsTrue(CouchPad.QuickMovesInEffect, "no aim preview on the TV: moves fire on the tap");
            }
            finally
            {
                CouchPad.PadOnlyActive = was;
                if (hadKey) UnityEngine.PlayerPrefs.SetInt(key, saved); else UnityEngine.PlayerPrefs.DeleteKey(key);
                PlayerPreferences.ResetCache();
            }
            StringAssert.Contains("CouchPad.QuickMovesInEffect) buttons.Set((int)InputButton.QuickMoves, true)", Read("Assets/_Game/Scripts/App/FusionNetworkService.cs"));
        }

        [Test]
        public void ThePhone_CullsTheWorld_AndOffersTheSwitch()
        {
            string cam = Read("Assets/_Game/Scripts/Visuals/MatchCamera.cs");
            StringAssert.Contains("_camera.cullingMask = 0", cam);
            StringAssert.Contains("CouchPad.Backdrop(PlayerColors.ForCorner(", cam, "the backdrop is the player's colour");
            string uxml = Read("Assets/UI/TouchControls.uxml");
            foreach (var n in new[] { "CouchPadBar", "CouchPadLook", "CouchPadSwitch" }) StringAssert.Contains($"name=\"{n}\"", uxml);
            StringAssert.Contains("PlayerPreferences.PadOnlyInTvGames = !PlayerPreferences.PadOnlyInTvGames", Read("Assets/_Game/Scripts/Input/TouchControlsController.cs"));
            UiText.Reset();
            Assert.AreEqual("LOOK AT THE TV!", UiText.Get(UiKeys.HudCouchLookAtTv));
            Assert.IsTrue(UiText.HasKey(UiKeys.HudCouchShowMyBird));
            Assert.IsTrue(UiText.HasKey(UiKeys.HudCouchPadOnly));
        }
        // ---- step A3: CPU fill and open games -------------------------------------------------------------------------

        [Test]
        public void CpuFill_TakesTheFreeCorners_InTheSessionsOrder()
        {
            CollectionAssert.AreEqual(new[] { 3, 1 }, ScreenSeatRules.BotCorners(new[] { 2, 3, 0, 1 }, occupiedMask: 0b0101, maxBots: 3),
                "corners 0 and 2 have players; the bots take 3 then 1, in the permutation's order");
            CollectionAssert.AreEqual(new[] { 2, 3, 0 }, ScreenSeatRules.BotCorners(new[] { 2, 3, 0, 1 }, 0, 3), "never more than three");
            CollectionAssert.IsEmpty(ScreenSeatRules.BotCorners(new[] { 0, 1, 2, 3 }, 0b1111, 3), "a full game gets no bots");
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, ScreenSeatRules.BotCorners(null, 0b0001, 3), "no permutation: plain order");
        }

        [Test]
        public void CpuFill_RunsOnTheHostsStart_OnlyOnline_AndOnlyWhenAsked()
        {
            StringAssert.Contains("MatchSignals.RaiseHostStarting(_log);", Read("Assets/_Game/Scripts/Gameplay/GameManager.cs"));
            string boot = Read("Assets/_Game/Scripts/Gameplay/MatchBootstrapper.cs");
            StringAssert.Contains("MatchSignals.HostStarting += HandleHostStarting;", boot);
            StringAssert.Contains("MatchSignals.HostStarting -= HandleHostStarting;", boot);
            StringAssert.Contains("if (_selection == null || !_selection.FillWithBots) return;", boot);
            StringAssert.Contains("runner.GameMode == GameMode.Single", boot, "solo keeps its own bots");
            Assert.IsFalse(new SessionSelectionService().FillWithBots, "off by default");
        }

        [Test]
        public void CodeGames_ArePrivate_OpenGamesAndFindAGame_AreVisible()
        {
            string net = Read("Assets/_Game/Scripts/App/FusionNetworkService.cs");
            StringAssert.Contains("StartAsync(GameMode.Shared, sessionName, hosting: true, visible: false)", net, "a code game never takes strangers");
            StringAssert.Contains("StartAsync(GameMode.Shared, sessionName, hosting: true, visible: openToOnline)", net);
            StringAssert.Contains("StartAsync(GameMode.Shared, null, hosting: true, visible: true)", net, "FIND A GAME joins or opens an open game");
            StringAssert.Contains("IsVisible = visible,", net);
            Assert.IsFalse(new SessionSelectionService().OpenToOnline, "friends only by default");
        }

        [Test]
        public void FindAGame_WaitsForTheRoomsName_BeforeTheLocalSpawn()
        {
            string boot = Read("Assets/_Game/Scripts/Gameplay/MatchBootstrapper.cs");
            StringAssert.Contains("case SessionMode.Join when string.IsNullOrEmpty(sessionName):", boot);
            int defer = boot.IndexOf("_deferLocalSpawn = true;", System.StringComparison.Ordinal);
            int join = boot.IndexOf("await _networkService.JoinRandomAsync();", System.StringComparison.Ordinal);
            int finish = boot.IndexOf("FinishRandomJoin(mode);", System.StringComparison.Ordinal);
            Assert.IsTrue(defer >= 0 && defer < join && join < finish, "defer, join, then seed and spawn");
            StringAssert.Contains("InitCornerPermutation(name, mode);", boot, "the real room name seeds the corners, like a code");
        }

        [Test]
        public void TheCoop_OffersCpuFill_OpenToAll_AndFindAGame()
        {
            string uxml = Read("Assets/UI/Lobby.uxml");
            foreach (var n in new[] { "HostOptions", "CpuFillBtn", "OpenOnlineBtn", "FindGameBtn" }) StringAssert.Contains($"name=\"{n}\"", uxml);
            UiText.Reset();
            Assert.AreEqual("CPU FILL: ON", UiText.Get(UiKeys.LobbyCpuFillOn));
            Assert.AreEqual("CPU FILL: OFF", UiText.Get(UiKeys.LobbyCpuFillOff));
            Assert.AreEqual("FRIENDS ONLY", UiText.Get(UiKeys.LobbyFriendsOnly));
            Assert.AreEqual("OPEN TO ALL", UiText.Get(UiKeys.LobbyOpenToAll));
            Assert.AreEqual("FIND A GAME", UiText.Get(UiKeys.LobbyFindGame));
        }

        // ---- A4: Android TV ---------------------------------------------------------------------------------------

        [Test]
        public void AnAndroidTv_IsNotAPhone()
        {
            Assert.IsTrue(TvDevice.IsTelevisionMode(TvDevice.UiModeTypeTelevision));
            Assert.IsFalse(TvDevice.IsTelevisionMode(1), "UI_MODE_TYPE_NORMAL is a phone or tablet");
            Assert.IsTrue(TvDevice.IsPhoneFor(isMobilePlatform: true, isTelevision: false));
            Assert.IsFalse(TvDevice.IsPhoneFor(isMobilePlatform: true, isTelevision: true), "Android TV is a mobile platform but no phone");
            Assert.IsFalse(TvDevice.IsPhoneFor(isMobilePlatform: false, isTelevision: false), "a PC keeps its own view");
            try
            {
                TvDevice.DebugForce = true;
                Assert.IsTrue(TvDevice.IsTelevision);
                Assert.IsFalse(TvDevice.IsPhone);
            }
            finally { TvDevice.DebugForce = null; }
        }

        [Test]
        public void ThePadView_AndTheFocusRing_AskForAPhone_NotAMobilePlatform()
        {
            StringAssert.Contains("CouchPad.ShowsPadOnly(TvDevice.IsPhone,", Read("Assets/_Game/Scripts/Visuals/MatchCamera.cs"));
            StringAssert.Contains("CouchPad.ShowsSwitch(TvDevice.IsPhone,", Read("Assets/_Game/Scripts/Input/TouchControlsController.cs"));
            StringAssert.Contains("SetPointerMode(root, CluckWars.Settings.TvDevice.IsPhone);", Read("Assets/_Game/Scripts/UI/NavFocusRing.cs"));
            StringAssert.Contains("FocusTvScreenOnTv();", Read("Assets/_Game/Scripts/UI/MenuUiController.cs"));
        }

        [Test]
        public void TheAndroidTvBuild_HasItsBanner_AndLeavesTheProjectAsItWas()
        {
            string meta = Read("Assets/_Game/Art/Platform/AndroidTvBanner_320x180.png.meta");
            string guid = meta.Split('\n')[1].Replace("guid:", "").Trim();
            StringAssert.Contains($"banner: {{fileID: 2800000, guid: {guid}, type: 3}}", Read("ProjectSettings/ProjectSettings.asset"));
            string menu = Read("Assets/_Game/Scripts/Editor/CluckWarsBuildMenu.cs");
            StringAssert.Contains("[MenuItem(\"Cluck Wars/Build/Android TV\"", menu);
            StringAssert.Contains("PlayerSettings.Android.androidTVCompatibility = true;", menu);
            StringAssert.Contains("PlayerSettings.Android.androidTVCompatibility = tvWas;", menu, "TV compatibility is on for that build only");
            StringAssert.Contains("AndroidTVCompatibility: 0", Read("ProjectSettings/ProjectSettings.asset"), "the phone build stays a phone build");
        }

        // ---- auto-test keys for a PC run ------------------------------------------------------------------------

        [Test]
        public void TheAutoTest_CanHostOrJoinAsTheTv_AndSetTheHostSwitches()
        {
            var host = AutoTestConfig.FromCommandLine(new[] { "game.exe", "-cw_autohost", "-cw_tv", "-cw_cpufill", "-cw_open", "-cw_autostart", "2" });
            Assert.IsTrue(host.Tv && host.CpuFill && host.OpenToAll, string.Join("; ", host.Problems));
            StringAssert.Contains("tv=1 cpufill=1 open=1", host.Describe());

            var join = AutoTestConfig.FromMap(new Dictionary<string, string> { { "cw_autojoin", "ABC123" }, { "cw_tv", "1" }, { "cw_cpufill", "1" } });
            Assert.IsTrue(join.Tv, "a TV can join a game by its code");
            Assert.IsFalse(join.CpuFill, "only the host sets CPU FILL");

            var alone = AutoTestConfig.FromMap(new Dictionary<string, string> { { "cw_tv", "1" } });
            Assert.IsFalse(alone.Tv, "a TV SCREEN needs a game to host or join");
            Assert.IsNotEmpty(alone.Problems);
        }

        [Test]
        public void TheAutoStart_CountsBirds_NotTheTv()
        {
            string driver = Read("Assets/_Game/Scripts/Diagnostics/AutoTestDriver.cs");
            StringAssert.Contains("owner.IsRealPlayer && !gm.IsScreen(owner)", driver, "counts birds, not ActivePlayers");
            StringAssert.Contains("ChickenController.ActiveControllers", driver);
            StringAssert.Contains("menu.AutoTestChooseTvScreen(join: _cfg.AutoJoin != null)", driver);
        }
    }
}
