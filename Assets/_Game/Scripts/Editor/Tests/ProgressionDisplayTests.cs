using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CluckWars.Gameplay;
using CluckWars.Progression;
using NUnit.Framework;
using UnityEngine;
using static CluckWars.Tests.ProgressionFixtures;

namespace CluckWars.Tests
{
    /// <summary>
    /// What progression puts on screen (plan 2026-11-30 section 4): the one total every screen calls "Grain", the
    /// bonus a round added, the day-change refresh of the lobby and profile, the numbers the read surface now carries
    /// for the text that names them, and the rule that the done marker is a chip, never a glyph LilitaOne lacks.
    /// </summary>
    public sealed class ProgressionDisplayTests
    {
        private const string UiDir = "Assets/_Game/Scripts/UI";
        private const int Local = 1042, Rival = 1040;

        private string _dir;
        private RecordingLogService _log;
        private ProgressionConfigSO _cfg;
        private MatchTracker _tracker;
        private DateTime _now;
        private int _roundIds;
        private readonly List<ProgressionService> _services = new List<ProgressionService>();

        [SetUp]
        public void SetUp()
        {
            _dir = TempJournal.NewDirectory();
            _log = new RecordingLogService();
            _cfg = Config();
            _now = Noon;
            _roundIds = 0;
            _tracker = new MatchTracker(_log, () => _now,
                () => "display-" + (++_roundIds).ToString("D3", CultureInfo.InvariantCulture), TimeZoneInfo.Utc);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var service in _services) service.Dispose();
            _services.Clear();
            TempJournal.Delete(_dir);
        }

        // The clock is injected, so a test moves the day without waiting for it.
        private ProgressionService NewService()
        {
            var service = new ProgressionService(_log, _tracker, _cfg, new JournalStore(_dir), TimeZoneInfo.Utc,
                () => _now, () => Guid.NewGuid().ToString("N"), new System.Random(1));
            _services.Add(service);
            return service;
        }

        /// <summary>Writes the rounds that clear the shipped ramp (every kit tried once) into the journal, starting at <paramref name="start"/>.</summary>
        private void SeedClearedRamp(DateTime start)
        {
            var store = new JournalStore(_dir);
            foreach (var round in RampGoalFixtures.RoundsThatClearTheCanonicalRampWithKits(start))
                Assert.IsTrue(store.Append(round).Succeeded);
        }

        private void PlayRound(int placement = 1, float banked = 10f)
        {
            _tracker.RoundStarted(Ruleset);
            _tracker.RoundEnded(Standings((Local, placement, banked), (Rival, placement == 1 ? 2 : 1, 1f)), Local, 45f);
            foreach (var service in _services) service.Tick();   // the next frame folds the written round (PA-13b)
            _now = _now.AddMinutes(1);
        }

        // ---- TotalGrain ---------------------------------------------------------------------------

        [Test]
        public void TotalGrain_IsTheRoundGrainPlusTheBonus_AndTheEmptyProfileIsZero()
        {
            var profile = new ProgressionProfile(grainBalance: 120, roundsPlayed: 4, wins: 1, totalBanked: 30, totalStolen: 6, bonusGrain: 45);
            Assert.AreEqual(165, profile.TotalGrain);
            Assert.AreEqual(120, profile.GrainBalance, "GrainBalance keeps its meaning.");
            Assert.AreEqual(45, profile.BonusGrain, "BonusGrain keeps its meaning.");
            Assert.AreEqual(0, ProgressionProfile.Empty.TotalGrain);
        }

        [Test]
        public void ARoundAward_DefaultsToNoBonus_AndCarriesOneWhenGiven()
        {
            var plain = new RoundAward("r", 37, rested: true);
            Assert.AreEqual(0, plain.BonusGrain, "Old call sites that name no bonus compile and mean none.");
            Assert.AreEqual(37, plain.Grain);

            var withBonus = new RoundAward("r", 37, true, bonusGrain: 15);
            Assert.AreEqual(15, withBonus.BonusGrain);
        }

        [Test]
        public void AServiceAward_CarriesTheBonusItAdded_AndGrainPlusBonusIsTheChangeInTotalGrain()
        {
            // The first round after the ramp, on a day whose task any round with 10 banked completes: the daily pays.
            DateTime day = FirstDayWithADailyAnyRoundCompletes();
            SeedClearedRamp(day.AddHours(10));
            _now = day.AddHours(15);

            var service = NewService();
            service.Initialize();
            Assert.IsTrue(service.IsReady);
            long before = service.Profile.TotalGrain;
            long bonusBefore = service.Profile.BonusGrain;

            PlayRound();

            Assert.IsTrue(service.LatestAward.HasValue, "The round was recorded and awarded.");
            var award = service.LatestAward.Value;
            Assert.GreaterOrEqual(award.BonusGrain, _cfg.DailyTaskBonus, "The day's task was completed by this round, so its reward is the bonus.");
            Assert.AreEqual(award.Grain + award.BonusGrain, service.Profile.TotalGrain - before,
                "Grain plus bonus is exactly what the displayed total moved by.");
            Assert.AreEqual(award.BonusGrain, service.Profile.BonusGrain - bonusBefore);
            Assert.AreEqual(service.Profile.GrainBalance + service.Profile.BonusGrain, service.Profile.TotalGrain);
        }

        [Test]
        public void ARoundThatCompletesNothing_AwardsNoBonus()
        {
            // A round before the ramp is cleared pays no bonus (the ramp's own rounds never do).
            var service = NewService();
            service.Initialize();

            PlayRound();

            Assert.IsTrue(service.LatestAward.HasValue);
            Assert.AreEqual(0, service.LatestAward.Value.BonusGrain);
        }

        private static DateTime FirstDayWithADailyAnyRoundCompletes()
        {
            // A round that banks 10 satisfies "play a round" and "bank 5", whatever else it did.
            var day = RampGoalFixtures.Shipped.Date;
            for (int i = 0; i < 40; i++, day = day.AddDays(1))
            {
                var task = DailyTask.ForDay(ProgressionCalendar.FormatDay(day));
                if (task != null && (task.Key == "daily.play_a_round" || task.Key == "daily.bank_5"))
                    return DateTime.SpecifyKind(day, DateTimeKind.Utc);
            }

            Assert.Fail("No day in 40 deals a task that a round banking 10 completes; the catalogue changed under this test.");
            return default;
        }

        // ---- RefreshIfDayChanged ------------------------------------------------------------------

        [Test]
        public void RefreshIfDayChanged_RebuildsOnANewDay_RaisesOnce_AndDoesNothingOnTheSameDay()
        {
            SeedClearedRamp(RampGoalFixtures.Shipped);
            _now = RampGoalFixtures.Shipped.AddHours(2);
            var service = NewService();
            service.Initialize();
            Assert.IsNotNull(service.Unlocks.TodaysTask, "The ramp is cleared on a shipped day, so a task is dealt.");

            int raised = 0;
            service.OnUnlocksChanged += _ => raised++;
            var built = service.Unlocks;

            service.RefreshIfDayChanged();
            Assert.AreEqual(0, raised, "Same day: nothing rebuilt, nothing raised.");
            Assert.AreSame(built, service.Unlocks);

            _now = RampGoalFixtures.Shipped.AddDays(1);
            service.RefreshIfDayChanged();
            Assert.AreEqual(1, raised, "A new day rebuilds once and says so.");
            Assert.AreNotSame(built, service.Unlocks);

            service.RefreshIfDayChanged();
            Assert.AreEqual(1, raised, "Asked again on that same new day: nothing more.");
        }

        [Test]
        public void RefreshIfDayChanged_MovesTheWeeksGoalsAcrossAMonday()
        {
            SeedClearedRamp(RampGoalFixtures.Shipped);
            _now = RampGoalFixtures.Shipped.AddHours(2);
            var service = NewService();
            service.Initialize();
            string refreshesBefore = service.Unlocks.Goals[0].RefreshesOnDay;

            // The shipped fixture day is inside the week of Monday 2026-12-07; a week later is the next one.
            _now = RampGoalFixtures.Shipped.AddDays(7);
            service.RefreshIfDayChanged();

            Assert.AreNotEqual(refreshesBefore, service.Unlocks.Goals[0].RefreshesOnDay,
                "A session left running past the weekly rotation shows the new week once the lobby or profile opens.");
        }

        [Test]
        public void RefreshIfDayChanged_BeforeTheJournalLoads_DoesNothing()
        {
            var service = NewService();
            int raised = 0;
            service.OnUnlocksChanged += _ => raised++;

            Assert.DoesNotThrow(() => service.RefreshIfDayChanged());
            Assert.AreEqual(0, raised);
            Assert.IsFalse(service.IsReady);
        }

        // ---- The read surface carries the numbers the text names ----------------------------------------

        [Test]
        public void TheRampView_CarriesTheStepTarget_TheStepCount_AndTheKitsTried()
        {
            var shipped = RampGoalFixtures.Shipped;
            var fresh = UnlocksFold.Build(Array.Empty<RoundOutcome>(), _cfg, null, TimeZoneInfo.Utc, shipped).Ramp;
            Assert.AreEqual(1, fresh.StepNumber);
            Assert.AreEqual(10f, fresh.Target, "Step 1 asks for 10 banked: the number the objective text prints.");
            Assert.AreEqual(RampController.StepCount, fresh.StepCount);
            Assert.AreEqual(0, fresh.ChainTotal, "No sequential step is running yet.");

            var step4 = new List<RoundOutcome>
            {
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 20f, variantKey: RampGoalFixtures.Enforcer),
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, stolen: 5f, variantKey: RampGoalFixtures.Bully),
            };
            var ramp = UnlocksFold.Build(step4, _cfg, null, TimeZoneInfo.Utc, shipped).Ramp;
            Assert.AreEqual(0f, ramp.Target, "The sequential step has no single number.");
            Assert.AreEqual(6, ramp.ChainTotal, "Six kits are played one round each: two Fatty, two Speedy, two Assassin.");
            Assert.AreEqual(0, ramp.ChainDone);
            CollectionAssert.AreEquivalent(new[] { RampGoalFixtures.Hoarder, RampGoalFixtures.Slippery, RampGoalFixtures.Spoiler }, ramp.OfferedVariantKeys);

            step4.Add(RampGoalFixtures.RoundFor(ChickenClass.Fatty, variantKey: RampGoalFixtures.Hoarder));
            ramp = UnlocksFold.Build(step4, _cfg, null, TimeZoneInfo.Utc, shipped).Ramp;
            Assert.AreEqual(1, ramp.ChainDone, "One bird tried.");
            CollectionAssert.AreEquivalent(new[] { RampGoalFixtures.Slippery, RampGoalFixtures.Spoiler }, ramp.OfferedVariantKeys,
                "The Fatty kit just played is no longer offered and the other Fatty kit waits one round.");
            Assert.AreEqual("class.fatty", ramp.LastClaimedRoleKey);
        }

        [Test]
        public void TheDailyTaskView_CarriesItsReward_AndTheNumberItsTextNames()
        {
            var rounds = RampGoalFixtures.RoundsThatClearTheCanonicalRampWithKits(RampGoalFixtures.Shipped);
            var unlocks = UnlocksFold.Build(rounds, _cfg, null, TimeZoneInfo.Utc, RampGoalFixtures.Shipped.AddHours(3));

            var task = unlocks.TodaysTask;
            Assert.IsNotNull(task);
            Assert.AreEqual(_cfg.DailyTaskBonus, task.GrainReward, "The card shows the reward the fold really pays.");

            var template = DailyTask.ForDay(ProgressionCalendar.FormatDay(RampGoalFixtures.Shipped.AddHours(3)));
            float expected = template.Conditions.Length > 0 ? template.Conditions[0].Value : 0f;
            Assert.AreEqual(expected, task.Target);
        }

        [Test]
        public void EveryGoalView_CarriesATargetAndAReward()
        {
            var rounds = RampGoalFixtures.RoundsThatClearTheCanonicalRampWithKits(RampGoalFixtures.Shipped);
            var goals = UnlocksFold.Build(rounds, _cfg, null, TimeZoneInfo.Utc, RampGoalFixtures.Shipped.AddHours(3)).Goals;

            Assert.IsNotEmpty(goals);
            foreach (var goal in goals)
            {
                Assert.Greater(goal.Target, 0f, goal.Key);
                Assert.Greater(goal.GrainReward, 0, goal.Key);
                Assert.AreEqual(goal.IsClassMission, !string.IsNullOrEmpty(goal.RoleKey), $"{goal.Key}: a class mission names its class, no other goal does.");
            }
        }

        // ---- No check glyph, and the total is what is shown -------------------------------------------------

        private static readonly char[] CheckGlyphs = { '✓', '✔', '✅', '☑', '√' };

        private static IEnumerable<string> UiSourceFiles() =>
            Directory.GetFiles(UiDir, "*.cs", SearchOption.AllDirectories);

        [Test]
        public void NoUiCode_UxmlOrWording_DrawsACheckGlyph()
        {
            var files = UiSourceFiles()
                .Concat(Directory.GetFiles("Assets/UI", "*.uxml"))
                .Concat(Directory.GetFiles("Assets/UI/Styles", "*.uss"))
                .Concat(new[] { "Assets/_Game/Resources/Text/UiText.csv" })
                .ToList();
            Assert.Greater(files.Count, 40, "The scan found far too few files; it has gone blind.");

            var offenders = new List<string>();
            foreach (string file in files)
            {
                string text = File.ReadAllText(file);
                foreach (char glyph in CheckGlyphs)
                    if (text.IndexOf(glyph) >= 0) offenders.Add($"{file}: U+{(int)glyph:X4}");
            }

            Assert.IsEmpty(offenders,
                "LilitaOne has no check mark: the done marker is the DONE chip (cw-done-chip, UiKeys.ProgressionChipDone). " +
                string.Join(", ", offenders));
        }

        private static string ReadMenuPartials() =>
            string.Concat(Directory.GetFiles(UiDir, "MenuUiController*.cs").Select(File.ReadAllText));

        [Test]
        public void TheIdentityStripAndTheCareerGrid_ShowTotalGrain_NotTheBareBalance()
        {
            string menu = ReadMenuPartials();
            StringAssert.Contains("Profile.TotalGrain", menu);

            string profile = File.ReadAllText(UiDir + "/ProfileController.cs");
            StringAssert.Contains("profile.TotalGrain", profile);

            foreach (string file in UiSourceFiles())
            {
                StringAssert.DoesNotContain("GrainBalance", File.ReadAllText(file),
                    $"{Path.GetFileName(file)} reads the bare balance; every screen shows ProgressionProfile.TotalGrain.");
            }
        }

        [Test]
        public void TheDayChangeRefresh_IsCalledWhereTheLobbyAndProfileOpen()
        {
            string menu = ReadMenuPartials();
            StringAssert.Contains("RefreshIfDayChanged()", Body(menu, "private void ShowProfile("));
            StringAssert.Contains("RefreshIfDayChanged()", Body(menu, "private void RefreshDailyTaskCard("));
        }

        [Test]
        public void TheResultsLine_HasItsKeys_ForTheResultsPanelToRender()
        {
            // The results file belongs to a later batch; the keys exist so that batch only has to use them.
            Localization.UiText.Reset();
            try
            {
                Assert.AreEqual("+37 Grain", Localization.UiText.Format(Localization.UiKeys.ProgressionResultsGrain, ("n", 37)));
                Assert.AreEqual("+15 bonus", Localization.UiText.Format(Localization.UiKeys.ProgressionResultsBonus, ("n", 15)));
            }
            finally { Localization.UiText.Reset(); }
        }

        private static string Body(string src, string signature)
        {
            int start = src.IndexOf(signature, StringComparison.Ordinal);
            Assert.GreaterOrEqual(start, 0, $"{signature} not found in the MenuUiController partials");
            int open = src.IndexOf('{', start), depth = 0;
            for (int i = open; i < src.Length; i++)
            {
                if (src[i] == '{') depth++;
                else if (src[i] == '}' && --depth == 0) return src.Substring(open, i - open + 1);
            }

            Assert.Fail($"unbalanced braces after {signature}");
            return null;
        }
    }
}
