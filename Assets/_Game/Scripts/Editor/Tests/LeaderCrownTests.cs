using System.Collections.Generic;
using System.IO;
using CluckWars.Audio;
using CluckWars.Localization;
using CluckWars.Visuals;
using NUnit.Framework;

namespace CluckWars.Tests
{
    /// <summary>
    /// The leader crown (Maestro, 2026-12-04, fun diagnosis H3): the pure rule (food banked, the minimum, ties, the hold after a change),
    /// the pop, the words, the sound slot, the UXML and USS the HUD binds, and source guards for what only a live match runs (presentation
    /// only, created with the other mark adapters, every peer sees it). The thresholds are Maestro's: they are asserted once, here.
    /// </summary>
    public sealed class LeaderCrownTests
    {
        private const string Scripts = "Assets/_Game/Scripts/";
        private const long A = 11, B = 22, C = 33, D = 44;

        private static List<LeaderSeat> Seats(params (long id, float banked)[] s)
        {
            var list = new List<LeaderSeat>();
            foreach (var (id, banked) in s) list.Add(new LeaderSeat { Id = id, Banked = banked });
            return list;
        }

        private static LeaderCrownRules Rules() => new LeaderCrownRules(10f, 5f);

        // ---- Maestro's numbers ---------------------------------------------------------------------------------------------------

        [Test]
        public void TheShippedRule_IsMinimumTenBanked_AndAFiveSecondHold()
        {
            Assert.AreEqual(10f, FeedbackTuning.LeaderCrownMinimumBanked, "Maestro 2026-12-04: \"mínimo 10\"");
            Assert.AreEqual(5f, FeedbackTuning.LeaderCrownHoldSeconds, "Maestro 2026-12-04: \"5s sin cambios\"");
        }

        // ---- The rule --------------------------------------------------------------------------------------------------------------

        [Test]
        public void BelowTheMinimum_NobodyWearsIt()
        {
            var r = Rules();
            Assert.AreEqual(LeaderChange.None, r.Step(Seats((A, 9f), (B, 0f), (C, 3f), (D, 0f)), 0f));
            Assert.AreEqual(0, r.Crowned.Count);
        }

        [Test]
        public void TheFirstBirdToReachTheMinimum_TakesIt_AndIsAnnounced()
        {
            var r = Rules();
            Assert.AreEqual(LeaderChange.NewLeader, r.Step(Seats((A, 10f), (B, 4f), (C, 0f), (D, 0f)), 1f));
            CollectionAssert.AreEqual(new[] { A }, r.Crowned);
            Assert.IsTrue(r.IsCrowned(A));
            Assert.IsFalse(r.IsCrowned(B));
        }

        [Test]
        public void ItIsTheBankedFood_TheSeatsCarry_NotAnythingElse()
        {
            // The adapter fills Banked from ChickenMatchStats.FoodDeposited; carried food never enters the rule.
            string src = File.ReadAllText(Scripts + "Visuals/LeaderFeedback.cs");
            StringAssert.Contains("Banked = stats.FoodDeposited", src);
        }

        [Test]
        public void ATieAtTheTop_CrownsEveryTiedBird()
        {
            var r = Rules();
            Assert.AreEqual(LeaderChange.Tied, r.Step(Seats((A, 12f), (B, 12f), (C, 5f), (D, 12f)), 0f));
            CollectionAssert.AreEquivalent(new[] { A, B, D }, r.Crowned);
        }

        [Test]
        public void AfterAChange_TheCrownIsHeld_ForTheHoldSeconds_ThenRecomputed()
        {
            var r = Rules();
            r.Step(Seats((A, 10f), (B, 0f)), 0f);
            // B overtakes 1 s later: nothing moves while the hold runs.
            Assert.AreEqual(LeaderChange.None, r.Step(Seats((A, 10f), (B, 20f)), 1f));
            Assert.AreEqual(LeaderChange.None, r.Step(Seats((A, 10f), (B, 20f)), 4.99f));
            CollectionAssert.AreEqual(new[] { A }, r.Crowned);
            Assert.IsTrue(r.IsHeld(4.99f));
            // At 5 s the hold ends and B takes it, which starts a new hold.
            Assert.AreEqual(LeaderChange.NewLeader, r.Step(Seats((A, 10f), (B, 20f)), 5f));
            CollectionAssert.AreEqual(new[] { B }, r.Crowned);
            Assert.AreEqual(LeaderChange.None, r.Step(Seats((A, 30f), (B, 20f)), 9.9f));
            Assert.AreEqual(LeaderChange.NewLeader, r.Step(Seats((A, 30f), (B, 20f)), 10f));
        }

        [Test]
        public void ATieBrokenByOneOfTheTied_IsANewLeader()
        {
            var r = Rules();
            r.Step(Seats((A, 12f), (B, 12f)), 0f);
            Assert.AreEqual(LeaderChange.NewLeader, r.Step(Seats((A, 15f), (B, 12f)), 6f));
            CollectionAssert.AreEqual(new[] { A }, r.Crowned);
        }

        [Test]
        public void TheSameLeaderPullingFurtherAhead_ChangesNothing()
        {
            var r = Rules();
            r.Step(Seats((A, 10f), (B, 0f)), 0f);
            Assert.AreEqual(LeaderChange.None, r.Step(Seats((A, 30f), (B, 0f)), 20f));
            Assert.IsFalse(r.IsHeld(20f), "no change, no new hold");
        }

        [Test]
        public void ABirdThatLeftTheMatch_LosesTheCrownAtOnce_EvenWhileHeld()
        {
            var r = Rules();
            r.Step(Seats((A, 12f), (B, 12f)), 0f);
            Assert.AreEqual(LeaderChange.None, r.Step(Seats((B, 12f)), 1f));
            CollectionAssert.AreEqual(new[] { B }, r.Crowned);
        }

        [Test]
        public void TotalsBackToZero_ClearTheCrown_WithNoHold()
        {
            var r = Rules();
            r.Step(Seats((A, 10f)), 0f);
            Assert.AreEqual(LeaderChange.Cleared, r.Step(Seats((A, 0f), (B, 0f)), 6f));
            Assert.AreEqual(0, r.Crowned.Count);
            Assert.IsFalse(r.IsHeld(6f));
            Assert.AreEqual(LeaderChange.NewLeader, r.Step(Seats((A, 0f), (B, 11f)), 6.1f), "the next leader is announced at once");
        }

        [Test]
        public void Reset_DropsTheCrownAndTheHold()
        {
            var r = Rules();
            r.Step(Seats((A, 10f)), 0f);
            r.Reset();
            Assert.AreEqual(0, r.Crowned.Count);
            Assert.IsFalse(r.IsHeld(1f));
        }

        [Test]
        public void IdZero_IsNeverABird()
        {
            var r = Rules();
            Assert.AreEqual(LeaderChange.None, r.Step(Seats((0, 25f), (A, 3f)), 0f));
            Assert.IsFalse(r.IsCrowned(0));
        }

        // ---- The pop ---------------------------------------------------------------------------------------------------------------

        [Test]
        public void Pop_StartsSmall_Overshoots_AndRestsAtOne()
        {
            Assert.AreEqual(0.3f, LeaderCrownRules.Pop(0f, 0.3f, 0.35f, false), 1e-4f);
            float peak = 0f;
            for (float t = 0f; t < 0.35f; t += 0.005f) peak = System.Math.Max(peak, LeaderCrownRules.Pop(t, 0.3f, 0.35f, false));
            Assert.Greater(peak, 1.02f, "it lands with a thump, past full size");
            Assert.AreEqual(1f, LeaderCrownRules.Pop(0.35f, 0.3f, 0.35f, false));
            Assert.AreEqual(1f, LeaderCrownRules.Pop(float.PositiveInfinity, 0.3f, 0.35f, false));
            Assert.AreEqual(1f, LeaderCrownRules.Pop(0.1f, 0.3f, 0.35f, true), "Reduced Motion: no pop");
        }

        // ---- Words and sound --------------------------------------------------------------------------------------------------------

        [Test]
        public void TheBannerWords_AreInTheDictionary()
        {
            Assert.AreEqual("NEW LEADER!", UiText.Get(UiKeys.HudBannerLeaderNew));
            Assert.AreEqual("TIED FOR THE LEAD!", UiText.Get(UiKeys.HudBannerLeaderTied));
            Assert.AreEqual("You & P2", UiText.Format(UiKeys.HudBannerLeaderPair, ("a", "You"), ("b", "P2")));
        }

        [Test]
        public void TheLeaderSting_HasARegistrySlot_AndTheShippedRegistryFillsIt()
        {
            var f = typeof(AudioRegistrySO).GetField("LeaderChange");
            Assert.IsNotNull(f, "AudioRegistrySO.LeaderChange is missing");
            Assert.AreEqual(typeof(UnityEngine.AudioClip), f.FieldType);
            var reg = TestAssets.Load<AudioRegistrySO>(TestAssets.AudioRegistryPath);
            Assert.IsNotNull(reg.LeaderChange, "AudioRegistry.asset must point LeaderChange at Assets/_Game/Audio/Hud/leader_change.wav");
        }

        // ---- The UXML and USS -------------------------------------------------------------------------------------------------------

        [Test]
        public void EveryElementTheLeaderHudBinds_IsInTheUxml_AndEveryClassHasARule()
        {
            string uxml = File.ReadAllText("Assets/UI/MarkHud.uxml");
            string uss = File.ReadAllText("Assets/UI/Styles/MarkHud.uss");
            for (int i = 0; i < 4; i++)
            {
                StringAssert.Contains($"name=\"LeaderCrown{i}\"", uxml);
                StringAssert.Contains($"name=\"LeaderArrowCrown{i}\"", uxml);
            }
            foreach (var n in new[] { "LeaderBanner", "LeaderBannerPlate", "LeaderBannerHeader", "LeaderBannerNames" })
                StringAssert.Contains($"name=\"{n}\"", uxml, n);
            foreach (var cls in new[] { "cw-leader-crown", "cw-leader-arrowcrown", "cw-leader-banner", "cw-leader-banner__plate", "cw-leader-banner__crown",
                                        "cw-leader-banner__header", "cw-leader-banner__names" })
            {
                StringAssert.Contains("." + cls, uss, cls + " has a rule");
                StringAssert.Contains(cls, uxml, cls + " is used by the UXML");
            }
            Assert.Less(uxml.IndexOf("name=\"LeaderBanner\"", System.StringComparison.Ordinal), uxml.IndexOf("name=\"WarriorOwe\"", System.StringComparison.Ordinal),
                "the local player's YOU OWE cue stays last in the file (CODE-UI-09)");
        }

        // ---- Source guards ----------------------------------------------------------------------------------------------------------

        [Test]
        public void TheAdapter_IsCreatedWithTheOtherMarkAdapters_AndIsPresentationOnly()
        {
            StringAssert.Contains("LeaderFeedback.EnsureForMatch();", File.ReadAllText(Scripts + "Visuals/RivalIndicator.cs"));
            string src = File.ReadAllText(Scripts + "Visuals/LeaderFeedback.cs");
            StringAssert.DoesNotContain("[Networked]", src);
            StringAssert.DoesNotContain("[Rpc", src);
            StringAssert.Contains("gm.IsMatchRunning", src, "no crown outside a running match");
        }

        [Test]
        public void TheHud_ShowsTheLocalPlayersOwnCrown_AndDrawsTheBannerForEveryone()
        {
            string src = File.ReadAllText(Scripts + "UI/MarkHudController.Leader.cs");
            StringAssert.Contains("if (heads < LeaderSlots && PlaceHeadCrown(", src, "the head crown is drawn for every crowned bird, the local one included");
            StringAssert.Contains("if (c != local && arrows < LeaderSlots", src, "only rivals have floor arrows");
            string main = File.ReadAllText(Scripts + "UI/MarkHudController.cs");
            StringAssert.Contains("BindLeader(root);", main);
            StringAssert.Contains("UpdateLeader(cam, panel);", main);
            StringAssert.Contains("HideLeader();", main);
        }
    }
}
