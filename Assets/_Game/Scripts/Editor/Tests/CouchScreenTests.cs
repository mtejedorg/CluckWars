using System.IO;
using CluckWars.Localization;
using CluckWars.Services;
using CluckWars.UI;
using NUnit.Framework;

namespace CluckWars.Tests
{
    /// <summary>
    /// Couch mode, step A1 (feature/couch-tv): a device hosts as the shared TV SCREEN. It is a real session member that
    /// plays no chicken, keeps one session seat for itself and frames the whole arena. The rules are pure
    /// (<see cref="ScreenSeatRules"/>); the wiring is checked against the source, the repository's pattern for
    /// MonoBehaviour and NetworkBehaviour code that EditMode cannot run.
    /// </summary>
    public sealed class CouchScreenTests
    {
        private static string Read(string rel) =>
            File.ReadAllText(Path.Combine(Path.GetDirectoryName(UnityEngine.Application.dataPath), rel));

        // ---- rules ----------------------------------------------------------------------------------------------

        [Test]
        public void OnlyAHostCanBeTheScreen()
        {
            Assert.IsTrue(ScreenSeatRules.IsScreen(SessionMode.Host, tvScreen: true));
            Assert.IsFalse(ScreenSeatRules.IsScreen(SessionMode.Host, tvScreen: false), "a normal host plays");
            Assert.IsFalse(ScreenSeatRules.IsScreen(SessionMode.Join, tvScreen: true), "a stale flag never turns a joiner into a screen");
            Assert.IsFalse(ScreenSeatRules.IsScreen(SessionMode.Solo, tvScreen: true), "nor a solo player");
        }

        [Test]
        public void TheScreen_TakesOneSeatOfItsOwn()
        {
            Assert.AreEqual(5, ScreenSeatRules.SessionSeats(4, screen: true), "four players plus the screen");
            Assert.AreEqual(4, ScreenSeatRules.SessionSeats(4, screen: false));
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
            StringAssert.Contains("player.IsRealPlayer && !IsScreen(player)", gm, "GET READY never waits for the screen's chicken");
            StringAssert.Contains("!player.IsRealPlayer || IsScreen(player)", gm, "the screen claims no base");
        }

        [Test]
        public void TheScreenHost_OpensOneMoreSessionAndLobbySeat()
        {
            string net = Read("Assets/_Game/Scripts/App/FusionNetworkService.cs");
            StringAssert.Contains("StartAsync(GameMode.Shared, sessionName, hosting: true)", net, "only the host sizes the session");
            StringAssert.Contains("ScreenSeatRules.SessionSeats(maxPlayers, screen)", net);

            string coop = Read("Assets/_Game/Scripts/UI/MenuUiController.Coop.cs");
            StringAssert.Contains("ScreenSeatRules.SessionSeats(4, IsTvScreen)", coop);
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
    }
}
